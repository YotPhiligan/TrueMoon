using Silk.NET.Vulkan;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using VkBuffer = Silk.NET.Vulkan.Buffer;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Access is serialized by the owning texture upload and its backend's native gate.
internal sealed class VulkanTextureImage(VulkanRenderResourceBackend backend, RenderTextureUploadRequest request, bool generateMips)
{
    internal static Format FormatOf(RenderAssetDefinition definition) =>
        definition is NormalTextureDefinition or SurfaceTextureDefinition ? Format.R8G8B8A8Unorm : Format.R8G8B8A8Srgb;
    private Image _image;
    private DeviceMemory _imageMemory, _stagingMemory;
    private VkBuffer _staging;
    private CommandBuffer _command;
    private Fence _fence;
    private bool _submitted;
    private RenderAllocationReservation? _imageReservation, _stagingReservation;
    private long _deviceBytes;

    internal ImageView View { get; private set; }
    internal uint LevelCount { get; private set; }

    internal unsafe void Upload(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var vk = backend.Api!;
        var device = backend.Device;
        var texture = (RgbaTextureDefinition)request.Texture.Definition;
        var pixelFormat = FormatOf(texture);
        if (generateMips && texture is NormalTextureDefinition or SurfaceTextureDefinition)
            throw new NotSupportedException("Only base color supports mip generation.");
        var mips = new RenderTextureMips(texture.Width, texture.Height, generateMips);
        LevelCount = (uint)mips.Levels.Length;
        var extent = new Extent3D((uint)texture.Width, (uint)texture.Height, 1);
        var image = new ImageCreateInfo
        {
            SType = StructureType.ImageCreateInfo, ImageType = ImageType.Type2D, Format = pixelFormat, Extent = extent,
            MipLevels = LevelCount, ArrayLayers = 1, Samples = SampleCountFlags.Count1Bit, Tiling = ImageTiling.Optimal,
            Usage = ImageUsageFlags.TransferDstBit | ImageUsageFlags.SampledBit, SharingMode = SharingMode.Exclusive
        };
        VulkanRenderResourceBackend.Check(vk.CreateImage(device, in image, null, out _image), "CreateBaseColorImage");
        Interlocked.Increment(ref backend.TextureImagesCreated);
        vk.GetImageMemoryRequirements(device, _image, out var imageMemory);
        _imageReservation = request.Budget.Reserve(checked((long)imageMemory.Size), 0, 0);
        var allocate = new MemoryAllocateInfo
        {
            SType = StructureType.MemoryAllocateInfo, AllocationSize = imageMemory.Size,
            MemoryTypeIndex = backend.MemoryType(imageMemory.MemoryTypeBits, MemoryPropertyFlags.DeviceLocalBit)
        };
        VulkanRenderResourceBackend.Check(vk.AllocateMemory(device, in allocate, null, out _imageMemory), "AllocateBaseColorImage");
        Interlocked.Increment(ref backend.AllocationsCreated);
        _deviceBytes = checked((long)imageMemory.Size);
        Interlocked.Add(ref backend.TextureDeviceBytesAllocated, _deviceBytes);
        VulkanRenderResourceBackend.Check(vk.BindImageMemory(device, _image, _imageMemory, 0), "BindBaseColorImage");

        var length = (ulong)mips.ByteCount;
        var staging = new BufferCreateInfo { SType = StructureType.BufferCreateInfo, Size = length,
            Usage = BufferUsageFlags.TransferSrcBit, SharingMode = SharingMode.Exclusive };
        VulkanRenderResourceBackend.Check(vk.CreateBuffer(device, in staging, null, out _staging), "CreateTextureStaging");
        Interlocked.Increment(ref backend.BuffersCreated);
        vk.GetBufferMemoryRequirements(device, _staging, out var stagingMemory);
        _stagingReservation = request.Budget.Reserve(0, checked((long)stagingMemory.Size), 0);
        allocate.AllocationSize = stagingMemory.Size;
        allocate.MemoryTypeIndex = backend.MemoryType(stagingMemory.MemoryTypeBits,
            MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit);
        VulkanRenderResourceBackend.Check(vk.AllocateMemory(device, in allocate, null, out _stagingMemory), "AllocateTextureStaging");
        Interlocked.Increment(ref backend.AllocationsCreated);
        VulkanRenderResourceBackend.Check(vk.BindBufferMemory(device, _staging, _stagingMemory, 0), "BindTextureStaging");
        void* mapped = null;
        VulkanRenderResourceBackend.Check(vk.MapMemory(device, _stagingMemory, 0, length, 0, &mapped), "MapTextureStaging");
        try
        {
            var destination = new Span<byte>(mapped, mips.ByteCount);
            texture.Pixels.AsSpan().CopyTo(destination);
            if (LevelCount > 1)
            {
                var target = destination[texture.Pixels.Length..];
                using var cpu = request.Budget.Reserve(0, 0, target.Length);
                var tail = new byte[target.Length];
                mips.WriteTail(texture.Pixels.AsSpan(), tail, token,
                    preserveCoverage: texture is BaseColorTextureDefinition { AlphaCutout: true });
                tail.CopyTo(target);
            }
        }
        finally { vk.UnmapMemory(device, _stagingMemory); }

        token.ThrowIfCancellationRequested();
        CopyToImage(mips.Levels);
        ReleaseStaging();
        token.ThrowIfCancellationRequested();
        var view = new ImageViewCreateInfo { SType = StructureType.ImageViewCreateInfo, Image = _image, Format = pixelFormat,
            ViewType = ImageViewType.Type2D, SubresourceRange = new(ImageAspectFlags.ColorBit, 0, LevelCount, 0, 1) };
        VulkanRenderResourceBackend.Check(vk.CreateImageView(device, in view, null, out var imageView), "CreateBaseColorView");
        View = imageView;
        if (LevelCount > 1) Interlocked.Add(ref backend.TextureMipLevelsUploaded, (int)LevelCount);
    }

    private unsafe void CopyToImage(RenderTextureMipLevel[] levels)
    {
        var vk = backend.Api!;
        var device = backend.Device;
        var allocate = new CommandBufferAllocateInfo { SType = StructureType.CommandBufferAllocateInfo, CommandPool = backend.Pool,
            Level = CommandBufferLevel.Primary, CommandBufferCount = 1 };
        fixed (CommandBuffer* target = &_command)
            VulkanRenderResourceBackend.Check(vk.AllocateCommandBuffers(device, in allocate, target), "AllocateTextureCommand");
        var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
        VulkanRenderResourceBackend.Check(vk.CreateFence(device, in fenceInfo, null, out _fence), "CreateTextureFence");
        var begin = new CommandBufferBeginInfo { SType = StructureType.CommandBufferBeginInfo, Flags = CommandBufferUsageFlags.OneTimeSubmitBit };
        VulkanRenderResourceBackend.Check(vk.BeginCommandBuffer(_command, in begin), "BeginTextureCommand");
        var transition = new ImageMemoryBarrier
        {
            SType = StructureType.ImageMemoryBarrier, Image = _image, SubresourceRange = new(ImageAspectFlags.ColorBit, 0, LevelCount, 0, 1),
            OldLayout = ImageLayout.Undefined, NewLayout = ImageLayout.TransferDstOptimal, DstAccessMask = AccessFlags.TransferWriteBit,
            SrcQueueFamilyIndex = Vk.QueueFamilyIgnored, DstQueueFamilyIndex = Vk.QueueFamilyIgnored
        };
        vk.CmdPipelineBarrier(_command, PipelineStageFlags.TopOfPipeBit, PipelineStageFlags.TransferBit, 0, 0, null, 0, null, 1, &transition);
        var copies = stackalloc BufferImageCopy[levels.Length];
        for (var i = 0; i < levels.Length; i++)
        {
            var level = levels[i];
            copies[i] = new()
            {
                BufferOffset = (ulong)level.Offset,
                ImageSubresource = new(ImageAspectFlags.ColorBit, (uint)i, 0, 1),
                ImageExtent = new((uint)level.Width, (uint)level.Height, 1)
            };
        }
        vk.CmdCopyBufferToImage(_command, _staging, _image, ImageLayout.TransferDstOptimal, LevelCount, copies);
        transition.OldLayout = ImageLayout.TransferDstOptimal;
        transition.NewLayout = ImageLayout.ShaderReadOnlyOptimal;
        transition.SrcAccessMask = AccessFlags.TransferWriteBit;
        transition.DstAccessMask = AccessFlags.ShaderReadBit;
        vk.CmdPipelineBarrier(_command, PipelineStageFlags.TransferBit, PipelineStageFlags.FragmentShaderBit, 0, 0, null, 0, null, 1, &transition);
        VulkanRenderResourceBackend.Check(vk.EndCommandBuffer(_command), "EndTextureCommand");
        _submitted = true;
        var result = backend.Submit(_command, _fence);
        ResourceGuard.Require(result == Result.Success, RenderResourceError.UnknownOutcome, "Texture submission outcome is unconfirmed: " + result);
        var fence = _fence;
        result = vk.WaitForFences(device, 1, &fence, true, 5_000_000_000);
        ResourceGuard.Require(result == Result.Success, RenderResourceError.UnknownOutcome, "Texture upload completion is unconfirmed: " + result);
        _submitted = false;
    }

    private unsafe void ReleaseStaging()
    {
        var vk = backend.Api!;
        var device = backend.Device;
        if (_command.Handle != 0) { var command = _command; vk.FreeCommandBuffers(device, backend.Pool, 1, &command); _command = default; }
        if (_fence.Handle != 0) { vk.DestroyFence(device, _fence, null); _fence = default; }
        if (_staging.Handle != 0) { vk.DestroyBuffer(device, _staging, null); _staging = default; Interlocked.Increment(ref backend.BuffersReleased); }
        if (_stagingMemory.Handle != 0) { vk.FreeMemory(device, _stagingMemory, null); _stagingMemory = default; Interlocked.Increment(ref backend.AllocationsReleased); }
        _stagingReservation?.Dispose();
        _stagingReservation = null;
    }

    internal void ConfirmIdle()
    {
        if (!_submitted) return;
        var idle = backend.Api!.DeviceWaitIdle(backend.Device);
        ResourceGuard.Require(idle is Result.Success or Result.ErrorDeviceLost, RenderResourceError.UnknownOutcome, "Texture upload is still owned: " + idle);
        _submitted = false;
    }

    internal unsafe void ReleaseNative()
    {
        var vk = backend.Api!;
        var device = backend.Device;
        ReleaseStaging();
        if (View.Handle != 0) vk.DestroyImageView(device, View, null);
        if (_image.Handle != 0)
        {
            vk.DestroyImage(device, _image, null);
            Interlocked.Increment(ref backend.TextureImagesReleased);
        }
        if (_imageMemory.Handle != 0)
        {
            vk.FreeMemory(device, _imageMemory, null);
            Interlocked.Increment(ref backend.AllocationsReleased);
            Interlocked.Add(ref backend.TextureDeviceBytesFreed, _deviceBytes);
        }
        _imageReservation?.Dispose();
        _imageReservation = null;
    }
}
