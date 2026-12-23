using Silk.NET.Vulkan;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanRenderResourceBackend;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// One unsigned primitive ID per pixel, zero is background. Every frame slot owns its image.
internal sealed unsafe class VulkanVisibilityBuffer(Vk vk, PhysicalDevice physical, Device device, int width, int height) : IDisposable
{
    internal const Format ImageFormat = Format.R32Uint;
    private Image _image;
    private DeviceMemory _memory;
    private ImageView _view;
    private Sampler _sampler;
    internal ImageView View => _view;
    internal ulong Bytes { get; private set; }
    internal DescriptorImageInfo Descriptor => new(_sampler, _view, ImageLayout.ShaderReadOnlyOptimal);

    // The per-draw base travels in a spare float push constant. Primitive offsets are added as uint.
    internal static uint NextBase(uint first, int indexCount)
    {
        if (first is 0 or > 1u << 24 || indexCount <= 0 || indexCount % 3 != 0)
            throw new InvalidDataException("Visibility requires complete triangles and exact nonzero base IDs.");
        return checked(first + (uint)(indexCount / 3));
    }

    internal void Initialize()
    {
        vk.GetPhysicalDeviceFormatProperties(physical, ImageFormat, out var properties);
        const FormatFeatureFlags required = FormatFeatureFlags.ColorAttachmentBit | FormatFeatureFlags.SampledImageBit;
        if ((properties.OptimalTilingFeatures & required) != required)
            throw new NotSupportedException("Visibility needs a sampleable R32_UINT color attachment.");
        var image = new ImageCreateInfo { SType = StructureType.ImageCreateInfo, ImageType = ImageType.Type2D, Format = ImageFormat,
            Extent = new((uint)width, (uint)height, 1), MipLevels = 1, ArrayLayers = 1, Samples = SampleCountFlags.Count1Bit,
            Tiling = ImageTiling.Optimal, Usage = ImageUsageFlags.ColorAttachmentBit | ImageUsageFlags.SampledBit };
        Check(vk.CreateImage(device, in image, null, out _image), "CreateVisibility");
        vk.GetImageMemoryRequirements(device, _image, out var requirements);
        vk.GetPhysicalDeviceMemoryProperties(physical, out var memory);
        uint type = 0;
        while (type < memory.MemoryTypeCount && ((requirements.MemoryTypeBits & (1u << (int)type)) == 0 ||
            (memory.MemoryTypes[(int)type].PropertyFlags & MemoryPropertyFlags.DeviceLocalBit) == 0)) type++;
        if (type == memory.MemoryTypeCount) throw new NotSupportedException("Visibility requires device-local memory.");
        var allocation = new MemoryAllocateInfo { SType = StructureType.MemoryAllocateInfo, AllocationSize = requirements.Size, MemoryTypeIndex = type };
        Check(vk.AllocateMemory(device, in allocation, null, out _memory), "AllocateVisibility");
        Bytes = requirements.Size;
        Check(vk.BindImageMemory(device, _image, _memory, 0), "BindVisibility");
        var view = new ImageViewCreateInfo { SType = StructureType.ImageViewCreateInfo, Image = _image, ViewType = ImageViewType.Type2D,
            Format = ImageFormat, SubresourceRange = new(ImageAspectFlags.ColorBit, 0, 1, 0, 1) };
        Check(vk.CreateImageView(device, in view, null, out _view), "CreateVisibilityView");
        var sampler = new SamplerCreateInfo { SType = StructureType.SamplerCreateInfo, MagFilter = Filter.Nearest, MinFilter = Filter.Nearest,
            AddressModeU = SamplerAddressMode.ClampToEdge, AddressModeV = SamplerAddressMode.ClampToEdge, AddressModeW = SamplerAddressMode.ClampToEdge };
        Check(vk.CreateSampler(device, in sampler, null, out _sampler), "CreateVisibilitySampler");
    }

    public void Dispose()
    {
        if (_sampler.Handle != 0) vk.DestroySampler(device, _sampler, null);
        if (_view.Handle != 0) vk.DestroyImageView(device, _view, null);
        if (_image.Handle != 0) vk.DestroyImage(device, _image, null);
        if (_memory.Handle != 0) vk.FreeMemory(device, _memory, null);
        _sampler = default;
        _view = default;
        _image = default;
        _memory = default;
        Bytes = 0;
    }
}
