using System.Diagnostics;
using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct ProbeUploadStats(int PayloadBytes, int GeometryBytes, int WrittenBytes,
    int Runs, int RetainedBytes, double CopyMilliseconds, ResidentStats? Resident = null, ulong CapacityBytes = 0);

// The frame slot rewrites the host-coherent buffer only after its prior Vulkan fence.
internal sealed unsafe class VulkanProbeBuffer(Vk vk, PhysicalDevice physical, Device device, bool countSky = false,
    EnvironmentProfile profile = EnvironmentProfile.Full) : IDisposable
{
    private readonly bool _resident = profile.Resident();
    private readonly bool _unified = profile == EnvironmentProfile.MaskSunUnified;
    private readonly bool _address = profile.CellAddresses();
    private readonly bool _packed = profile == EnvironmentProfile.MaskSunPacked;
    private int _stableWords, _liveWords;
    private DescriptorSetLayout _layout;
    private DescriptorPool _pool;
    private DescriptorSet _set;
    private readonly Storage _packet = new(vk, physical, device, 0, countSky);
    private readonly Storage? _stable = profile.Resident() ? new(vk, physical, device, 4) : null;
    private readonly Storage? _live = profile.Resident() && profile != EnvironmentProfile.MaskSunUnified ? new(vk, physical, device, 5) : null;
    private readonly VulkanResidentGeometry? _arena = profile.Resident() ? new() : null;
    private uint[]? _previous;
    internal ProbeUploadStats? UploadStats { get; private set; }
    private Buffer _depth;
    private DeviceMemory _depthMemory;
    private ulong _depthCapacity;
    private ulong _mapBytes;
    private readonly ulong _counterBytes = countSky ? VulkanSkyCounters.Bytes : 0;

    internal DescriptorSetLayout Layout => _layout;
    internal DescriptorSet Set => _set;

    internal void Initialize()
    {
        var bindings = stackalloc DescriptorSetLayoutBinding[6];
        bindings[0] = new() { DescriptorCount = 1, DescriptorType = DescriptorType.StorageBuffer,
            StageFlags = ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit | ShaderStageFlags.ComputeBit };
        bindings[1] = new() { Binding = 1, DescriptorCount = 1, DescriptorType = DescriptorType.CombinedImageSampler,
            StageFlags = ShaderStageFlags.FragmentBit };
        bindings[2] = bindings[1] with { Binding = 2 };
        bindings[3] = bindings[0] with { Binding = 3, StageFlags = ShaderStageFlags.FragmentBit | ShaderStageFlags.ComputeBit };
        bindings[4] = bindings[3] with { Binding = 4 };
        bindings[5] = bindings[3] with { Binding = 5 };
        var layout = new DescriptorSetLayoutCreateInfo { SType = StructureType.DescriptorSetLayoutCreateInfo, BindingCount = _unified ? 5u : _resident ? 6u : 4u, PBindings = bindings };
        VulkanRenderResourceBackend.Check(vk.CreateDescriptorSetLayout(device, in layout, null, out _layout), "CreatePixelGiSetLayout");
        var sizes = stackalloc DescriptorPoolSize[2] { new(DescriptorType.StorageBuffer, _unified ? 3u : _resident ? 4u : 2u), new(DescriptorType.CombinedImageSampler, 2) };
        var pool = new DescriptorPoolCreateInfo { SType = StructureType.DescriptorPoolCreateInfo, MaxSets = 1, PoolSizeCount = 2, PPoolSizes = sizes };
        VulkanRenderResourceBackend.Check(vk.CreateDescriptorPool(device, in pool, null, out _pool), "CreatePixelGiPool");
        var setLayout = _layout;
        var allocate = new DescriptorSetAllocateInfo { SType = StructureType.DescriptorSetAllocateInfo, DescriptorPool = _pool,
            DescriptorSetCount = 1, PSetLayouts = &setLayout };
        fixed (DescriptorSet* target = &_set)
            VulkanRenderResourceBackend.Check(vk.AllocateDescriptorSets(device, in allocate, target), "AllocatePixelGiSet");
    }

    internal void BindHistory(DescriptorImageInfo visibility, DescriptorImageInfo receiver)
    {
        var writes = stackalloc WriteDescriptorSet[2];
        writes[0] = new() { SType = StructureType.WriteDescriptorSet, DstSet = _set, DstBinding = 1,
            DescriptorCount = 1, DescriptorType = DescriptorType.CombinedImageSampler, PImageInfo = &visibility };
        writes[1] = writes[0] with { DstBinding = 2, PImageInfo = &receiver };
        vk.UpdateDescriptorSets(device, 2, writes, 0, null);
    }

    // Compare against the immutable CPU packet of this slot, never read
    // write-combined device memory. Coalesce consecutive changed 1 KiB blocks.
    internal static (int Written, int Runs) CopyGeometry(ReadOnlySpan<uint> current,
        ReadOnlySpan<uint> previous, Span<uint> destination)
    {
        const int block = 256;
        int written = 0, runs = 0, start = 0;
        int common = Math.Min(current.Length, previous.Length);
        for (int i = 0; i + block <= common; i += block)
        {
            if (!current.Slice(i, block).SequenceEqual(previous.Slice(i, block))) continue;
            if (i > start)
            {
                current[start..i].CopyTo(destination[start..]);
                written += i - start;
                runs++;
            }
            start = i + block;
        }
        if (start < current.Length)
        {
            current[start..].CopyTo(destination[start..]);
            written += current.Length - start;
            runs++;
        }
        return (written, runs);
    }

    internal bool Upload(uint[] words, ReadOnlySpan<uint> vertexData, int width, int height,
        bool partialGeometry = false, bool measure = false, VulkanDdaGrid? grid = null)
    {
        var bytes = (ulong)checked(words.Length + vertexData.Length) * sizeof(uint) + _counterBytes;
        if (_packet.Ensure(_set, bytes)) _previous = null;
        if (_resident != (grid != null) || (_resident && (partialGeometry || countSky)))
            throw new InvalidOperationException("Incompatible geometry profile.");
        var payload = new Span<uint>(_packet.Mapping, words.Length);
        int geometry = checked((int)words[11]);
        int written = geometry, runs = geometry == 0 ? 0 : 1;
        long start = measure ? Stopwatch.GetTimestamp() : 0;
        ResidentStats? split = null;
        int extra = 0;
        if (grid != null)
        {
            int fixedCount = VulkanResidentGeometry.StaticCount(grid.Tokens, grid.Ends);
            int dynamicCount = grid.Geometry.Length - fixedCount;
            const int stride = VulkanResidentGeometry.Stride;
            // Keep space for incoming sections, bounded by two full grids.
            _stableWords = Math.Max(_stableWords, Math.Max(1, fixedCount * 2) * stride);
            _liveWords = Math.Max(_liveWords, Math.Max(1, dynamicCount) * stride);
            bool grew = _stable!.Ensure(_set, (ulong)(_stableWords + (_unified ? _liveWords : 0)) * sizeof(uint));
            _live?.Ensure(_set, (ulong)_liveWords * sizeof(uint));
            var stable = _stable.Words[.._stableWords];
            var live = _unified ? _stable.Words[_stableWords..] : _live!.Words;
            // Keep the entire active arena representable in 21 bits even if the
            // live prefix grew since this slot last ran. Write repacks if needed.
            if (_address)
                stable = stable[..Math.Min(stable.Length, (VulkanResidentGeometry.AddressLimit - dynamicCount) * stride)];
            var stats = _arena!.Write(grid.Geometry, grid.Tokens, grid.Ends,
                words.AsSpan((int)words[7], geometry - (int)words[7]), stable, live, grew, _unified, _packed);
            split = stats with { CapacityBytes = (_stableWords + _liveWords) * sizeof(uint) };
            extra = grid.Geometry.Length * stride;
            written += extra - stats.ReusedTriangles * stride;
            runs += stats.Writes;
        }
        if (_address)
        {
            long patch = Stopwatch.GetTimestamp();
            var stats = split!.Value;
            int count = _packed
                ? _arena!.CopyPacked(words, payload, grid!.RayBoxes, stats.DynamicTriangles)
                : VulkanResidentGeometry.CopyAddressed(words, payload, grid!.RayBoxes, stats.DynamicTriangles);
            split = stats with { AddressedReferences = count, AddressMilliseconds = Stopwatch.GetElapsedTime(patch).TotalMilliseconds };
        }
        else if (partialGeometry && _previous != null)
        {
            // The camera, GPU light lists and vertex overrides can change in
            // place. Only the read-only prefix up to config is reusable.
            (written, runs) = CopyGeometry(words.AsSpan(0, geometry),
                _previous.AsSpan(0, checked((int)_previous[11])), payload);
            words.AsSpan(geometry).CopyTo(payload[geometry..]);
        }
        else words.AsSpan().CopyTo(payload);
        vertexData.CopyTo(new Span<uint>((uint*)_packet.Mapping + words.Length, vertexData.Length));
        _previous = partialGeometry ? words : null;
        int total = words.Length + vertexData.Length;
        UploadStats = measure ? new((total + extra) * 4, (geometry + extra) * 4, (total - geometry + written) * 4,
            runs, (_previous?.Length ?? 0) * 4, Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            split, _packet.Capacity + (ulong)(split?.CapacityBytes ?? 0)) : null;
        int header = checked((int)words[9]);
        int env = checked((int)words[8]);
        bool screen = env != 0 && (words[env + 4] & 4u) != 0;
        if (header != 0)
        {
            _mapBytes = DirectionalShadowLayout.DepthBytes(words, header);
            ulong screenBytes = screen ? checked((ulong)width * (ulong)height * sizeof(float)) : 0;
            EnsureDepth(checked(_mapBytes + screenBytes + _counterBytes));
            if (screen)
            {
                payload[env - 15] = (uint)width;
                payload[env - 14] = (uint)height;
                payload[env - 13] = checked((uint)(_mapBytes / sizeof(float)));
            }
        }
        // A statically referenced descriptor must also be valid in ray mode.
        var depth = new DescriptorBufferInfo { Buffer = header == 0 ? _packet.Buffer : _depth,
            Range = header == 0 ? 4ul : _depthCapacity };
        var depthWrite = new WriteDescriptorSet { SType = StructureType.WriteDescriptorSet, DstSet = _set,
            DstBinding = 3, DescriptorType = DescriptorType.StorageBuffer, DescriptorCount = 1, PBufferInfo = &depth };
        vk.UpdateDescriptorSets(device, 1, &depthWrite, 0, null);
        return screen;
    }

    internal ulong DepthAllocationBytes { get; private set; }

    private void EnsureDepth(ulong bytes)
    {
        if (_depthCapacity >= bytes) return;
        vk.GetPhysicalDeviceProperties(physical, out var properties);
        if (bytes > properties.Limits.MaxStorageBufferRange) throw new NotSupportedException("Shadow maps exceed the device storage-buffer limit.");
        ReleaseDepth();
        var info = new BufferCreateInfo { SType = StructureType.BufferCreateInfo, Size = bytes,
            Usage = BufferUsageFlags.StorageBufferBit | BufferUsageFlags.TransferDstBit |
                (countSky ? BufferUsageFlags.TransferSrcBit : 0) };
        VulkanRenderResourceBackend.Check(vk.CreateBuffer(device, in info, null, out _depth), "CreateDirectionalDepth");
        vk.GetBufferMemoryRequirements(device, _depth, out var requirements);
        vk.GetPhysicalDeviceMemoryProperties(physical, out var memory);
        uint index = 0;
        while (index < memory.MemoryTypeCount && ((requirements.MemoryTypeBits & (1u << (int)index)) == 0 ||
            (memory.MemoryTypes[(int)index].PropertyFlags & MemoryPropertyFlags.DeviceLocalBit) == 0)) index++;
        if (index == memory.MemoryTypeCount) throw new NotSupportedException("No local directional depth storage.");
        var allocate = new MemoryAllocateInfo { SType = StructureType.MemoryAllocateInfo,
            AllocationSize = requirements.Size, MemoryTypeIndex = index };
        VulkanRenderResourceBackend.Check(vk.AllocateMemory(device, in allocate, null, out _depthMemory), "AllocateDirectionalDepth");
        VulkanRenderResourceBackend.Check(vk.BindBufferMemory(device, _depth, _depthMemory, 0), "BindDirectionalDepth");
        _depthCapacity = bytes;
        DepthAllocationBytes = requirements.Size;
    }

    internal void ClearDepth(CommandBuffer command)
    {
        vk.CmdFillBuffer(command, _depth, 0, _mapBytes, 0);
        if (countSky) vk.CmdFillBuffer(command, _depth, _depthCapacity - _counterBytes, _counterBytes, 0);
        var barrier = new MemoryBarrier { SType = StructureType.MemoryBarrier, SrcAccessMask = AccessFlags.TransferWriteBit,
            DstAccessMask = AccessFlags.ShaderReadBit | AccessFlags.ShaderWriteBit };
        vk.CmdPipelineBarrier(command, PipelineStageFlags.TransferBit, PipelineStageFlags.ComputeShaderBit | PipelineStageFlags.FragmentShaderBit,
            0, 1, &barrier, 0, null, 0, null);
    }

    // Snapshot the opaque D32 surface between compatible passes. Binding 3 holds maps,
    // then this tightly packed image, then optional diagnostics at the end of the allocation.
    internal void CaptureDepth(CommandBuffer command, Image image, int width, int height)
    {
        const PipelineStageFlags tests = PipelineStageFlags.EarlyFragmentTestsBit | PipelineStageFlags.LateFragmentTestsBit;
        var transition = new ImageMemoryBarrier
        {
            SType = StructureType.ImageMemoryBarrier, Image = image,
            SrcQueueFamilyIndex = Vk.QueueFamilyIgnored, DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
            SubresourceRange = new(ImageAspectFlags.DepthBit, 0, 1, 0, 1),
            OldLayout = ImageLayout.DepthStencilAttachmentOptimal, NewLayout = ImageLayout.TransferSrcOptimal,
            SrcAccessMask = AccessFlags.DepthStencilAttachmentWriteBit, DstAccessMask = AccessFlags.TransferReadBit
        };
        vk.CmdPipelineBarrier(command, tests, PipelineStageFlags.TransferBit, 0, 0, null, 0, null, 1, &transition);
        var copy = new BufferImageCopy
        {
            BufferOffset = _mapBytes, ImageSubresource = new(ImageAspectFlags.DepthBit, 0, 0, 1),
            ImageExtent = new((uint)width, (uint)height, 1)
        };
        vk.CmdCopyImageToBuffer(command, image, ImageLayout.TransferSrcOptimal, _depth, 1, &copy);
        transition.OldLayout = ImageLayout.TransferSrcOptimal;
        transition.NewLayout = ImageLayout.DepthStencilAttachmentOptimal;
        transition.SrcAccessMask = AccessFlags.TransferReadBit;
        transition.DstAccessMask = AccessFlags.DepthStencilAttachmentReadBit | AccessFlags.DepthStencilAttachmentWriteBit;
        var visible = new MemoryBarrier { SType = StructureType.MemoryBarrier,
            SrcAccessMask = AccessFlags.TransferWriteBit, DstAccessMask = AccessFlags.ShaderReadBit };
        vk.CmdPipelineBarrier(command, PipelineStageFlags.TransferBit, tests | PipelineStageFlags.FragmentShaderBit,
            0, 1, &visible, 0, null, 1, &transition);
    }

    // The descriptor spans the allocation. The diagnostic shaders address the
    // last VulkanSkyCounters.Bytes even when the slot reuses a larger buffer from a prior frame.
    internal void CopySkyCounters(CommandBuffer command)
    {
        const PipelineStageFlags shaders = PipelineStageFlags.VertexShaderBit | PipelineStageFlags.ComputeShaderBit |
            PipelineStageFlags.FragmentShaderBit;
        var ready = new MemoryBarrier { SType = StructureType.MemoryBarrier,
            SrcAccessMask = AccessFlags.ShaderWriteBit | AccessFlags.TransferWriteBit,
            DstAccessMask = AccessFlags.TransferReadBit | AccessFlags.TransferWriteBit };
        vk.CmdPipelineBarrier(command, shaders | PipelineStageFlags.TransferBit, PipelineStageFlags.TransferBit,
            0, 1, &ready, 0, null, 0, null);
        var copy = new BufferCopy(_depthCapacity - _counterBytes, _packet.Capacity - _counterBytes, _counterBytes);
        vk.CmdCopyBuffer(command, _depth, _packet.Buffer, 1, in copy);
        var host = new MemoryBarrier { SType = StructureType.MemoryBarrier, SrcAccessMask = AccessFlags.TransferWriteBit,
            DstAccessMask = AccessFlags.HostReadBit };
        vk.CmdPipelineBarrier(command, PipelineStageFlags.TransferBit, PipelineStageFlags.HostBit,
            0, 1, &host, 0, null, 0, null);
    }

    // Only after the slot fence. Decode into a detached sample before reusing the slot.
    internal VulkanSunCounters[] ReadSunCounters() => VulkanSunCounters.Decode(
        new ReadOnlySpan<uint>((byte*)_packet.Mapping + (_packet.Capacity - _counterBytes), VulkanSkyCounters.Words));

    internal VulkanSkyCounters[] ReadSkyCounters() => VulkanSkyCounters.Decode(
        new ReadOnlySpan<uint>((byte*)_packet.Mapping + (_packet.Capacity - _counterBytes), VulkanSkyCounters.Words));

    private void ReleaseDepth()
    {
        if (_depth.Handle != 0) vk.DestroyBuffer(device, _depth, null);
        if (_depthMemory.Handle != 0) vk.FreeMemory(device, _depthMemory, null);
        _depth = default;
        _depthMemory = default;
        _depthCapacity = 0;
        DepthAllocationBytes = 0;
    }

    private sealed class Storage(Vk vk, PhysicalDevice physical, Device device, uint binding, bool countSky = false) : IDisposable
    {
        internal Buffer Buffer;
        private DeviceMemory _memory;
        internal void* Mapping;
        internal ulong Capacity;
        internal Span<uint> Words => new(Mapping, checked((int)(Capacity / sizeof(uint))));

        internal bool Ensure(DescriptorSet set, ulong bytes)
        {
            if (bytes <= Capacity) return false;
            vk.GetPhysicalDeviceProperties(physical, out var properties);
            if (bytes > properties.Limits.MaxStorageBufferRange) throw new NotSupportedException("Pixel GI exceeds the device storage-buffer limit.");
            Dispose();
            var info = new BufferCreateInfo { SType = StructureType.BufferCreateInfo, Size = bytes, Usage = BufferUsageFlags.StorageBufferBit | (countSky ? BufferUsageFlags.TransferDstBit : 0) };
            VulkanRenderResourceBackend.Check(vk.CreateBuffer(device, in info, null, out Buffer), "CreatePixelGiBuffer");
            vk.GetBufferMemoryRequirements(device, Buffer, out var requirements);
            vk.GetPhysicalDeviceMemoryProperties(physical, out var memory);
            var memoryIndex = 0u;
            const MemoryPropertyFlags host = MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit;
            while (memoryIndex < memory.MemoryTypeCount && ((requirements.MemoryTypeBits & (1u << (int)memoryIndex)) == 0 ||
                (memory.MemoryTypes[(int)memoryIndex].PropertyFlags & host) != host)) memoryIndex++;
            if (memoryIndex == memory.MemoryTypeCount) throw new NotSupportedException("Pixel GI requires host-coherent storage.");
            var allocate = new MemoryAllocateInfo { SType = StructureType.MemoryAllocateInfo, AllocationSize = requirements.Size, MemoryTypeIndex = memoryIndex };
            VulkanRenderResourceBackend.Check(vk.AllocateMemory(device, in allocate, null, out _memory), "AllocatePixelGiBuffer");
            VulkanRenderResourceBackend.Check(vk.BindBufferMemory(device, Buffer, _memory, 0), "BindPixelGiBuffer");
            void* mapping = null;
            VulkanRenderResourceBackend.Check(vk.MapMemory(device, _memory, 0, bytes, 0, &mapping), "MapPixelGiBuffer");
            Mapping = mapping;
            var descriptor = new DescriptorBufferInfo { Buffer = Buffer, Range = bytes };
            var write = new WriteDescriptorSet { SType = StructureType.WriteDescriptorSet, DstSet = set, DstBinding = binding,
                DescriptorType = DescriptorType.StorageBuffer, DescriptorCount = 1, PBufferInfo = &descriptor };
            vk.UpdateDescriptorSets(device, 1, &write, 0, null);
            Capacity = bytes;
            return true;
        }

        public void Dispose()
        {
            if (Mapping != null) vk.UnmapMemory(device, _memory);
            if (Buffer.Handle != 0) vk.DestroyBuffer(device, Buffer, null);
            if (_memory.Handle != 0) vk.FreeMemory(device, _memory, null);
            Mapping = null;
            Buffer = default;
            _memory = default;
            Capacity = 0;
        }
    }

    public void Dispose()
    {
        if (_pool.Handle != 0) vk.DestroyDescriptorPool(device, _pool, null);
        if (_layout.Handle != 0) vk.DestroyDescriptorSetLayout(device, _layout, null);
        _pool = default;
        _layout = default;
        ReleaseDepth();
        _packet.Dispose();
        _stable?.Dispose();
        _live?.Dispose();
        _previous = null;
    }
}
