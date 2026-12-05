using Silk.NET.Vulkan;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanRenderResourceBackend;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// The shared device owns two pairs of visibility and receiver images. Only a completed draw swaps them.
internal sealed unsafe class VulkanShadowHistory(Vk vk, PhysicalDevice physical, Device device, int width, int height) : IDisposable
{
    internal const Format ImageFormat = Format.R32G32B32A32Uint;
    private readonly Image[] _images = new Image[4];
    private readonly ImageView[] _views = new ImageView[4];
    private readonly DeviceMemory[] _memory = new DeviceMemory[4];
    private Sampler _sampler;
    private bool _initialized;
    internal int WriteIndex { get; private set; }
    internal ImageView View(int index) => _views[index];
    internal ImageView ReceiverView(int index) => _views[2 + index];
    internal DescriptorImageInfo Previous => new(_sampler, View(1 - WriteIndex), ImageLayout.ShaderReadOnlyOptimal);
    internal DescriptorImageInfo PreviousReceiver => new(_sampler, ReceiverView(1 - WriteIndex), ImageLayout.ShaderReadOnlyOptimal);

    internal void Initialize()
    {
        vk.GetPhysicalDeviceFormatProperties(physical, ImageFormat, out var properties);
        const FormatFeatureFlags required = FormatFeatureFlags.ColorAttachmentBit | FormatFeatureFlags.SampledImageBit;
        if ((properties.OptimalTilingFeatures & required) != required)
            throw new NotSupportedException("Temporal shadows require a sampleable integer color attachment.");
        for (var index = 0; index < _images.Length; index++)
        {
            var image = new ImageCreateInfo { SType = StructureType.ImageCreateInfo, ImageType = ImageType.Type2D, Format = ImageFormat,
                Extent = new((uint)width, (uint)height, 1), MipLevels = 1, ArrayLayers = 1, Samples = SampleCountFlags.Count1Bit,
                Tiling = ImageTiling.Optimal, Usage = ImageUsageFlags.ColorAttachmentBit | ImageUsageFlags.SampledBit };
            Check(vk.CreateImage(device, in image, null, out _images[index]), "CreateShadowHistory");
            vk.GetImageMemoryRequirements(device, _images[index], out var requirements);
            vk.GetPhysicalDeviceMemoryProperties(physical, out var memory);
            uint type = 0;
            while (type < memory.MemoryTypeCount && ((requirements.MemoryTypeBits & (1u << (int)type)) == 0 ||
                (memory.MemoryTypes[(int)type].PropertyFlags & MemoryPropertyFlags.DeviceLocalBit) == 0)) type++;
            if (type == memory.MemoryTypeCount) throw new NotSupportedException("Shadow history requires device-local memory.");
            var allocation = new MemoryAllocateInfo { SType = StructureType.MemoryAllocateInfo, AllocationSize = requirements.Size, MemoryTypeIndex = type };
            Check(vk.AllocateMemory(device, in allocation, null, out _memory[index]), "AllocateShadowHistory");
            Check(vk.BindImageMemory(device, _images[index], _memory[index], 0), "BindShadowHistory");
            var view = new ImageViewCreateInfo { SType = StructureType.ImageViewCreateInfo, Image = _images[index], ViewType = ImageViewType.Type2D,
                Format = ImageFormat, SubresourceRange = new(ImageAspectFlags.ColorBit, 0, 1, 0, 1) };
            Check(vk.CreateImageView(device, in view, null, out _views[index]), "CreateShadowHistoryView");
        }
        var sampler = new SamplerCreateInfo { SType = StructureType.SamplerCreateInfo, MagFilter = Filter.Nearest, MinFilter = Filter.Nearest,
            AddressModeU = SamplerAddressMode.ClampToEdge, AddressModeV = SamplerAddressMode.ClampToEdge, AddressModeW = SamplerAddressMode.ClampToEdge };
        Check(vk.CreateSampler(device, in sampler, null, out _sampler), "CreateShadowHistorySampler");
    }

    internal void Prepare(CommandBuffer command)
    {
        var barriers = stackalloc ImageMemoryBarrier[4];
        for (var index = 0; index < _images.Length; index++)
        {
            var writing = index % 2 == WriteIndex;
            barriers[index] = new() { SType = StructureType.ImageMemoryBarrier, Image = _images[index],
                SubresourceRange = new(ImageAspectFlags.ColorBit, 0, 1, 0, 1), SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                OldLayout = _initialized ? ImageLayout.ShaderReadOnlyOptimal : ImageLayout.Undefined,
                NewLayout = writing ? ImageLayout.ColorAttachmentOptimal : ImageLayout.ShaderReadOnlyOptimal,
                SrcAccessMask = _initialized ? AccessFlags.ColorAttachmentWriteBit | AccessFlags.ShaderReadBit : 0,
                DstAccessMask = writing ? AccessFlags.ColorAttachmentWriteBit : AccessFlags.ShaderReadBit };
        }
        vk.CmdPipelineBarrier(command, PipelineStageFlags.ColorAttachmentOutputBit | PipelineStageFlags.FragmentShaderBit,
            PipelineStageFlags.FragmentShaderBit | PipelineStageFlags.ColorAttachmentOutputBit, 0, 0, null, 0, null, 4, barriers);
    }

    internal void Published()
    {
        _initialized = true;
        WriteIndex = 1 - WriteIndex;
    }

    public void Dispose()
    {
        if (_sampler.Handle != 0) vk.DestroySampler(device, _sampler, null);
        for (var index = 0; index < _images.Length; index++)
        {
            if (_views[index].Handle != 0) vk.DestroyImageView(device, _views[index], null);
            if (_images[index].Handle != 0) vk.DestroyImage(device, _images[index], null);
            if (_memory[index].Handle != 0) vk.FreeMemory(device, _memory[index], null);
        }
    }
}
