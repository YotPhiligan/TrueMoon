using System.Diagnostics;
using System.Numerics;
using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanRenderResourceBackend;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaDispatchMeasurement(uint Invocations, ulong BufferBytes, ulong AllocationBytes,
    double GpuMilliseconds, double SubmitWaitMilliseconds);

internal enum DdaProbeKernel { Workgroup, Serial }

// Standalone compute entry for ray comparisons and probe irradiance readback.
internal static unsafe class VulkanDdaRayTracer
{
    private const uint WorkgroupSize = 64;

    internal static DdaHit?[] Trace(VulkanRenderResourceBackend backend, VulkanDdaGrid grid, ReadOnlySpan<DdaRay> rays,
        List<DdaDispatchMeasurement>? measurements = null)
    {
        if (rays.IsEmpty) return [];
        var words = grid.Pack(rays, out var outputOffset);
        Run(backend, words, (uint)rays.Length, measurements);
        return VulkanDdaGrid.ReadHits(words.AsSpan(outputOffset), rays.Length);
    }

    internal static DdaProbeIrradiance[] SampleOneBounce(VulkanRenderResourceBackend backend, VulkanDdaGrid grid,
        DdaProbeLattice lattice, ReadOnlySpan<Vector3> linearAlbedos, DdaPointLight lamp, int samples, float rayDistance) =>
        SampleOneBounce(backend, grid, VulkanDdaProbes.Positions(lattice), linearAlbedos, lamp, samples, rayDistance);

    internal static DdaProbeIrradiance[] SampleOneBounce(VulkanRenderResourceBackend backend, VulkanDdaGrid grid,
        ReadOnlySpan<Vector3> positions, ReadOnlySpan<Vector3> linearAlbedos, DdaPointLight lamp, int samples, float rayDistance,
        List<DdaDispatchMeasurement>? measurements = null, DdaProbeKernel kernel = DdaProbeKernel.Workgroup)
        => SampleSceneBounce(backend, grid, positions, linearAlbedos, new ReadOnlySpan<DdaPointLight>(in lamp),
            samples, rayDistance, measurements, kernel);

    internal static DdaProbeIrradiance[] SampleSceneBounce(VulkanRenderResourceBackend backend, VulkanDdaGrid grid,
        ReadOnlySpan<Vector3> positions, ReadOnlySpan<Vector3> linearAlbedos, ReadOnlySpan<DdaPointLight> lights,
        int samples, float rayDistance, List<DdaDispatchMeasurement>? measurements = null, DdaProbeKernel kernel = DdaProbeKernel.Workgroup,
        ReadOnlySpan<uint> lightMasks = default)
    {
        if (positions.IsEmpty) return [];
        var words = VulkanDdaProbes.Pack(grid, positions, linearAlbedos, lights, samples, rayDistance, out var outputOffset, lightMasks);
        Run(backend, words, (uint)positions.Length, measurements, workgroupPerProbe: kernel == DdaProbeKernel.Workgroup);
        return VulkanDdaProbes.Read(words.AsSpan(outputOffset), positions.Length);
    }

    internal static DdaHit?[] TraceBatches(VulkanRenderResourceBackend backend, VulkanDdaGrid grid, ReadOnlySpan<DdaRay> rays,
        List<DdaDispatchMeasurement>? measurements = null)
    {
        if (rays.Length <= VulkanDdaGrid.MaximumRays) return Trace(backend, grid, rays, measurements);
        var results = new DdaHit?[rays.Length];
        for (var offset = 0; offset < rays.Length; offset += VulkanDdaGrid.MaximumRays)
        {
            var count = Math.Min(VulkanDdaGrid.MaximumRays, rays.Length - offset);
            Trace(backend, grid, rays.Slice(offset, count), measurements).CopyTo(results, offset);
        }

        return results;
    }

    private static void Run(VulkanRenderResourceBackend backend, uint[] words, uint resultCount, List<DdaDispatchMeasurement>? measurements,
        bool workgroupPerProbe = false)
    {
        var byteCount = (ulong)words.Length * sizeof(uint);
        backend.NativeGate.Wait();
        try
        {
            ObjectDisposedException.ThrowIf(backend.IsReleased, backend);
            backend.EnsureContext();
            Dispatch(backend, words, byteCount, resultCount, measurements ?? backend.DdaMeasurements, workgroupPerProbe);
        }
        finally { backend.NativeGate.Release(); }
    }

    private static void Dispatch(VulkanRenderResourceBackend backend, uint[] words, ulong byteCount, uint resultCount,
        List<DdaDispatchMeasurement>? measurements, bool workgroupPerProbe)
    {
        var vk = backend.Api!;
        var device = backend.Device;
        vk.GetPhysicalDeviceProperties(backend.Physical, out var properties);
        if (byteCount > properties.Limits.MaxStorageBufferRange) throw new NotSupportedException("DDA buffer exceeds the device limit.");

        Buffer buffer = default;
        DeviceMemory memory = default;
        void* mapping = null;
        DescriptorSetLayout setLayout = default;
        DescriptorPool descriptorPool = default;
        PipelineLayout layout = default;
        ShaderModule module = default;
        Pipeline pipeline = default;
        CommandBuffer command = default;
        Fence fence = default;
        var timestamps = measurements == null ? null : new VulkanTimestampQuery(vk, device, backend.TimestampValidBits, properties.Limits.TimestampPeriod);
        var submitted = false;
        try
        {
            var bufferInfo = new BufferCreateInfo { SType = StructureType.BufferCreateInfo, Size = byteCount, Usage = BufferUsageFlags.StorageBufferBit };
            Check(vk.CreateBuffer(device, in bufferInfo, null, out buffer), "CreateDdaBuffer");
            Interlocked.Increment(ref backend.BuffersCreated);
            vk.GetBufferMemoryRequirements(device, buffer, out var requirements);
            var memoryInfo = new MemoryAllocateInfo
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = requirements.Size,
                MemoryTypeIndex = backend.MemoryType(requirements.MemoryTypeBits, MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit)
            };
            Check(vk.AllocateMemory(device, in memoryInfo, null, out memory), "AllocateDdaBuffer");
            Interlocked.Increment(ref backend.AllocationsCreated);
            Check(vk.BindBufferMemory(device, buffer, memory, 0), "BindDdaBuffer");
            Check(vk.MapMemory(device, memory, 0, byteCount, 0, &mapping), "MapDdaBuffer");
            var mappedWords = new Span<uint>(mapping, words.Length);
            words.AsSpan().CopyTo(mappedWords);

            var binding = new DescriptorSetLayoutBinding { DescriptorCount = 1, DescriptorType = DescriptorType.StorageBuffer, StageFlags = ShaderStageFlags.ComputeBit };
            var setInfo = new DescriptorSetLayoutCreateInfo { SType = StructureType.DescriptorSetLayoutCreateInfo, BindingCount = 1, PBindings = &binding };
            Check(vk.CreateDescriptorSetLayout(device, in setInfo, null, out setLayout), "CreateDdaSetLayout");
            var poolSize = new DescriptorPoolSize { Type = DescriptorType.StorageBuffer, DescriptorCount = 1 };
            var poolInfo = new DescriptorPoolCreateInfo { SType = StructureType.DescriptorPoolCreateInfo, MaxSets = 1, PoolSizeCount = 1, PPoolSizes = &poolSize };
            Check(vk.CreateDescriptorPool(device, in poolInfo, null, out descriptorPool), "CreateDdaDescriptorPool");
            var setAllocate = new DescriptorSetAllocateInfo
            {
                SType = StructureType.DescriptorSetAllocateInfo, DescriptorPool = descriptorPool, DescriptorSetCount = 1, PSetLayouts = &setLayout
            };
            DescriptorSet set;
            Check(vk.AllocateDescriptorSets(device, in setAllocate, &set), "AllocateDdaSet");
            var descriptorBuffer = new DescriptorBufferInfo { Buffer = buffer, Range = byteCount };
            var write = new WriteDescriptorSet
            {
                SType = StructureType.WriteDescriptorSet, DstSet = set, DescriptorCount = 1,
                DescriptorType = DescriptorType.StorageBuffer, PBufferInfo = &descriptorBuffer
            };
            vk.UpdateDescriptorSets(device, 1, &write, 0, null);

            var layoutInfo = new PipelineLayoutCreateInfo { SType = StructureType.PipelineLayoutCreateInfo, SetLayoutCount = 1, PSetLayouts = &setLayout };
            Check(vk.CreatePipelineLayout(device, in layoutInfo, null, out layout), "CreateDdaPipelineLayout");
            module = LoadShader(vk, device, workgroupPerProbe ? "dda-probe-workgroup.comp.spv" : "dda-rays.comp.spv");
            var entry = stackalloc byte[5];
            "main\0"u8.CopyTo(new Span<byte>(entry, 5));
            var pipelineInfo = new ComputePipelineCreateInfo
            {
                SType = StructureType.ComputePipelineCreateInfo, Layout = layout, BasePipelineIndex = -1,
                Stage = new() { SType = StructureType.PipelineShaderStageCreateInfo, Stage = ShaderStageFlags.ComputeBit, Module = module, PName = entry }
            };
            Check(vk.CreateComputePipelines(device, default, 1, &pipelineInfo, null, &pipeline), "CreateDdaComputePipeline");

            var allocate = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo, CommandPool = backend.Pool, CommandBufferCount = 1, Level = CommandBufferLevel.Primary
            };
            Check(vk.AllocateCommandBuffers(device, in allocate, &command), "AllocateDdaCommand");
            var begin = new CommandBufferBeginInfo { SType = StructureType.CommandBufferBeginInfo, Flags = CommandBufferUsageFlags.OneTimeSubmitBit };
            Check(vk.BeginCommandBuffer(command, in begin), "BeginDdaCommand");
            vk.CmdBindPipeline(command, PipelineBindPoint.Compute, pipeline);
            vk.CmdBindDescriptorSets(command, PipelineBindPoint.Compute, layout, 0, 1, &set, 0, null);
            timestamps?.Begin(command);
            var groups = workgroupPerProbe ? resultCount : (resultCount + WorkgroupSize - 1) / WorkgroupSize;
            vk.CmdDispatch(command, groups, 1, 1);
            var host = new MemoryBarrier { SType = StructureType.MemoryBarrier, SrcAccessMask = AccessFlags.ShaderWriteBit, DstAccessMask = AccessFlags.HostReadBit };
            vk.CmdPipelineBarrier(command, PipelineStageFlags.ComputeShaderBit, PipelineStageFlags.HostBit, 0, 1, &host, 0, null, 0, null);
            timestamps?.End(command, PipelineStageFlags.ComputeShaderBit);
            Check(vk.EndCommandBuffer(command), "EndDdaCommand");

            var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
            Check(vk.CreateFence(device, in fenceInfo, null, out fence), "CreateDdaFence");
            var submit = new SubmitInfo { SType = StructureType.SubmitInfo, CommandBufferCount = 1, PCommandBuffers = &command };
            var submitBegin = measurements != null ? Stopwatch.GetTimestamp() : 0;
            Check(vk.QueueSubmit(backend.Queue, 1, &submit, fence), "SubmitDdaRays");
            submitted = true;
            Check(vk.WaitForFences(device, 1, &fence, true, 10_000_000_000), "WaitForDdaRays");
            submitted = false;
            if (measurements != null)
            {
                var submitWait = Stopwatch.GetElapsedTime(submitBegin).TotalMilliseconds;
                measurements.Add(new(resultCount, byteCount, requirements.Size, timestamps!.ReadMilliseconds(), submitWait));
            }

            mappedWords.CopyTo(words);
        }
        finally
        {
            if (submitted) vk.QueueWaitIdle(backend.Queue);
            if (fence.Handle != 0) vk.DestroyFence(device, fence, null);
            if (command.Handle != 0) vk.FreeCommandBuffers(device, backend.Pool, 1, &command);
            timestamps?.Dispose();
            if (pipeline.Handle != 0) vk.DestroyPipeline(device, pipeline, null);
            if (module.Handle != 0) vk.DestroyShaderModule(device, module, null);
            if (layout.Handle != 0) vk.DestroyPipelineLayout(device, layout, null);
            if (descriptorPool.Handle != 0) vk.DestroyDescriptorPool(device, descriptorPool, null);
            if (setLayout.Handle != 0) vk.DestroyDescriptorSetLayout(device, setLayout, null);
            if (mapping != null) vk.UnmapMemory(device, memory);
            if (buffer.Handle != 0)
            {
                vk.DestroyBuffer(device, buffer, null);
                Interlocked.Increment(ref backend.BuffersReleased);
            }
            if (memory.Handle != 0)
            {
                vk.FreeMemory(device, memory, null);
                Interlocked.Increment(ref backend.AllocationsReleased);
            }
        }
    }

    private static ShaderModule LoadShader(Vk vk, Device device, string name)
    {
        using var stream = typeof(VulkanDdaRayTracer).Assembly.GetManifestResourceStream("TrueMoon.Aether.Runtime.Gpu.Vulkan.Shaders." + name)
            ?? throw new InvalidOperationException("Missing embedded Vulkan DDA shader: " + name);
        var binary = new byte[checked((int)stream.Length)];
        stream.ReadExactly(binary);
        fixed (byte* bytes = binary)
        {
            var info = new ShaderModuleCreateInfo { SType = StructureType.ShaderModuleCreateInfo, CodeSize = (nuint)binary.Length, PCode = (uint*)bytes };
            Check(vk.CreateShaderModule(device, in info, null, out var module), "CreateDdaShader");
            return module;
        }
    }
}
