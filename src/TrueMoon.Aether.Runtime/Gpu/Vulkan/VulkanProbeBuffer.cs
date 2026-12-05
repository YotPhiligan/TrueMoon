using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// The frame slot rewrites the host-coherent buffer only after its prior Vulkan fence.
internal sealed unsafe class VulkanProbeBuffer(Vk vk, PhysicalDevice physical, Device device) : IDisposable
{
    private DescriptorSetLayout _layout;
    private DescriptorPool _pool;
    private DescriptorSet _set;
    private Buffer _buffer;
    private DeviceMemory _memory;
    private void* _mapping;
    private ulong _capacity;

    internal DescriptorSetLayout Layout => _layout;
    internal DescriptorSet Set => _set;

    internal void Initialize()
    {
        var bindings = stackalloc DescriptorSetLayoutBinding[3];
        bindings[0] = new() { DescriptorCount = 1, DescriptorType = DescriptorType.StorageBuffer,
            StageFlags = ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit | ShaderStageFlags.ComputeBit };
        bindings[1] = new() { Binding = 1, DescriptorCount = 1, DescriptorType = DescriptorType.CombinedImageSampler,
            StageFlags = ShaderStageFlags.FragmentBit };
        bindings[2] = bindings[1] with { Binding = 2 };
        var layout = new DescriptorSetLayoutCreateInfo { SType = StructureType.DescriptorSetLayoutCreateInfo, BindingCount = 3, PBindings = bindings };
        VulkanRenderResourceBackend.Check(vk.CreateDescriptorSetLayout(device, in layout, null, out _layout), "CreatePixelGiSetLayout");
        var sizes = stackalloc DescriptorPoolSize[2] { new(DescriptorType.StorageBuffer, 1), new(DescriptorType.CombinedImageSampler, 2) };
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

    internal void Upload(ReadOnlySpan<uint> words)
    {
        var bytes = (ulong)words.Length * sizeof(uint);
        if (bytes > _capacity)
        {
            vk.GetPhysicalDeviceProperties(physical, out var properties);
            if (bytes > properties.Limits.MaxStorageBufferRange) throw new NotSupportedException("Pixel GI exceeds the device storage-buffer limit.");
            ReleaseStorage();
            var info = new BufferCreateInfo { SType = StructureType.BufferCreateInfo, Size = bytes, Usage = BufferUsageFlags.StorageBufferBit };
            VulkanRenderResourceBackend.Check(vk.CreateBuffer(device, in info, null, out _buffer), "CreatePixelGiBuffer");
            vk.GetBufferMemoryRequirements(device, _buffer, out var requirements);
            vk.GetPhysicalDeviceMemoryProperties(physical, out var memory);
            var memoryIndex = 0u;
            const MemoryPropertyFlags host = MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit;
            while (memoryIndex < memory.MemoryTypeCount && ((requirements.MemoryTypeBits & (1u << (int)memoryIndex)) == 0 ||
                (memory.MemoryTypes[(int)memoryIndex].PropertyFlags & host) != host)) memoryIndex++;
            if (memoryIndex == memory.MemoryTypeCount) throw new NotSupportedException("Pixel GI requires host-coherent storage.");
            var allocate = new MemoryAllocateInfo { SType = StructureType.MemoryAllocateInfo, AllocationSize = requirements.Size, MemoryTypeIndex = memoryIndex };
            VulkanRenderResourceBackend.Check(vk.AllocateMemory(device, in allocate, null, out _memory), "AllocatePixelGiBuffer");
            VulkanRenderResourceBackend.Check(vk.BindBufferMemory(device, _buffer, _memory, 0), "BindPixelGiBuffer");
            void* mapping = null;
            VulkanRenderResourceBackend.Check(vk.MapMemory(device, _memory, 0, bytes, 0, &mapping), "MapPixelGiBuffer");
            _mapping = mapping;
            var descriptor = new DescriptorBufferInfo { Buffer = _buffer, Range = bytes };
            var write = new WriteDescriptorSet { SType = StructureType.WriteDescriptorSet, DstSet = _set,
                DescriptorType = DescriptorType.StorageBuffer, DescriptorCount = 1, PBufferInfo = &descriptor };
            vk.UpdateDescriptorSets(device, 1, &write, 0, null);
            _capacity = bytes;
        }
        words.CopyTo(new Span<uint>(_mapping, words.Length));
    }

    private void ReleaseStorage()
    {
        if (_mapping != null) vk.UnmapMemory(device, _memory);
        if (_buffer.Handle != 0) vk.DestroyBuffer(device, _buffer, null);
        if (_memory.Handle != 0) vk.FreeMemory(device, _memory, null);
        _mapping = null;
        _buffer = default;
        _memory = default;
        _capacity = 0;
    }

    public void Dispose()
    {
        if (_pool.Handle != 0) vk.DestroyDescriptorPool(device, _pool, null);
        if (_layout.Handle != 0) vk.DestroyDescriptorSetLayout(device, _layout, null);
        _pool = default;
        _layout = default;
        ReleaseStorage();
    }
}
