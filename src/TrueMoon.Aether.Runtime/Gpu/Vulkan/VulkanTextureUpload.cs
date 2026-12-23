using Silk.NET.Vulkan;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Kept by the counted device cache, including after partial preparation or an unconfirmed queue outcome.
internal sealed class VulkanTextureUpload(VulkanRenderResourceBackend backend, RenderTextureUploadRequest request) : IRenderTextureUpload
{
    private readonly Lock _gate = new();
    private Task? _job;
    private VulkanTextureImage? _image, _optionalMipImage;
    private const int SamplerCount = 5;
    private readonly Sampler[] _samplers = new Sampler[SamplerCount];
    private readonly DescriptorSet[] _descriptors = new DescriptorSet[SamplerCount];
    private bool _linearFilterSupported;
    private DescriptorSetLayout _setLayout;
    private DescriptorPool _descriptorPool;
    public bool IsReady { get; private set; }
    public bool IsReleased { get; private set; }
    internal VulkanRenderResourceBackend Backend => backend;
    internal DescriptorSet Descriptor(RenderTextureSampler sampler)
    {
        var index = SamplerIndex(sampler);
        return IsReady && !IsReleased && _descriptors[index].Handle != 0
            ? _descriptors[index]
            : throw new InvalidOperationException("The texture sampler binding is not live.");
    }

    private static int SamplerIndex(RenderTextureSampler sampler) => sampler switch
    {
        RenderTextureSampler.NearestClamp => 0,
        RenderTextureSampler.LinearClamp => 1,
        RenderTextureSampler.NearestRepeat => 2,
        RenderTextureSampler.LinearClampMip => 3,
        RenderTextureSampler.LinearRepeat => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(sampler))
    };

    public Task PrepareAsync(CancellationToken cancellationToken)
    {
        lock (_gate) return _job ??= PrepareCoreAsync(cancellationToken);
    }

    public async Task PrepareSamplerAsync(RenderTextureSampler sampler, CancellationToken cancellationToken)
    {
        var index = SamplerIndex(sampler);
        await backend.NativeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!IsReady || IsReleased) throw new InvalidOperationException("Texture upload is not live.");
            if (_descriptors[index].Handle != 0) return;
            var linear = sampler is RenderTextureSampler.LinearRepeat or RenderTextureSampler.LinearClamp or RenderTextureSampler.LinearClampMip;
            if (linear && !_linearFilterSupported)
                throw new NotSupportedException("Vulkan RGBA8 linear filtering is required.");
            var mipmapped = sampler == RenderTextureSampler.LinearClampMip;
            var image = _image!;
            if (mipmapped && image.LevelCount == 1 && !request.GenerateMips)
                image = await PrepareMipImageAsync(cancellationToken).ConfigureAwait(false);
            CreateSamplerBinding(sampler, index, image, linear, mipmapped);
        }
        finally { backend.NativeGate.Release(); }
    }

    private async Task PrepareCoreAsync(CancellationToken token)
    {
        await backend.NativeGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                backend.EnsureContext();
                Upload(token);
            }, CancellationToken.None).ConfigureAwait(false);
        }
        finally { backend.NativeGate.Release(); }
    }

    private void Upload(CancellationToken token)
    {
        backend.Api!.GetPhysicalDeviceFormatProperties(backend.Physical, VulkanTextureImage.FormatOf(request.Texture.Definition), out var properties);
        const FormatFeatureFlags required = FormatFeatureFlags.SampledImageBit | FormatFeatureFlags.TransferDstBit;
        if ((properties.OptimalTilingFeatures & required) != required)
            throw new NotSupportedException("Vulkan optimal RGBA8 sampling and transfer destination support is required.");
        _linearFilterSupported = (properties.OptimalTilingFeatures & FormatFeatureFlags.SampledImageFilterLinearBit) != 0;
        if (request.GenerateMips && !_linearFilterSupported)
            throw new NotSupportedException("Vulkan RGBA8 linear filtering is required for LinearClampMip.");

        _image = new(backend, request, request.GenerateMips);
        _image.Upload(token);
        token.ThrowIfCancellationRequested();
        CreateBindingPool();
        token.ThrowIfCancellationRequested();
        backend.TextureUploaded(request.Texture.Key);
        IsReady = true;
    }

    private async Task<VulkanTextureImage> PrepareMipImageAsync(CancellationToken token)
    {
        if (_optionalMipImage is { } existing)
        {
            ResourceGuard.Require(existing.View.Handle != 0, RenderResourceError.UnknownOutcome, "Mip upload completion is unconfirmed.");
            return existing;
        }
        var texture = (RgbaTextureDefinition)request.Texture.Definition;
        if (texture.Width == 1 && texture.Height == 1) return _image!;

        // A previous preparation may still hold descriptors for the original image.
        var image = new VulkanTextureImage(backend, request, generateMips: true);
        _optionalMipImage = image;
        try
        {
            await Task.Run(() => image.Upload(token), CancellationToken.None).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return image;
        }
        catch (Exception error) when (error is not RenderResourceException { Error: RenderResourceError.UnknownOutcome })
        {
            image.ReleaseNative();
            _optionalMipImage = null;
            throw;
        }
    }

    internal static unsafe DescriptorSetLayout CreateLayout(Vk vk, Device device)
    {
        var binding = new DescriptorSetLayoutBinding { Binding = 0, DescriptorType = DescriptorType.CombinedImageSampler,
            DescriptorCount = 1, StageFlags = ShaderStageFlags.FragmentBit };
        var layout = new DescriptorSetLayoutCreateInfo { SType = StructureType.DescriptorSetLayoutCreateInfo, BindingCount = 1, PBindings = &binding };
        VulkanRenderResourceBackend.Check(vk.CreateDescriptorSetLayout(device, in layout, null, out var result), "CreateBaseColorDescriptorLayout");
        return result;
    }

    private unsafe void CreateBindingPool()
    {
        var vk = backend.Api!;
        var device = backend.Device;
        _setLayout = CreateLayout(vk, device);
        var size = new DescriptorPoolSize(DescriptorType.CombinedImageSampler, SamplerCount);
        var pool = new DescriptorPoolCreateInfo { SType = StructureType.DescriptorPoolCreateInfo, MaxSets = SamplerCount, PoolSizeCount = 1, PPoolSizes = &size };
        VulkanRenderResourceBackend.Check(vk.CreateDescriptorPool(device, in pool, null, out _descriptorPool), "CreateBaseColorDescriptorPool");
    }

    private unsafe void CreateSamplerBinding(RenderTextureSampler policy, int index, VulkanTextureImage texture, bool linear, bool mipmapped)
    {
        var vk = backend.Api!;
        var device = backend.Device;
        var filter = linear ? Filter.Linear : Filter.Nearest;
        var address = policy is RenderTextureSampler.NearestRepeat or RenderTextureSampler.LinearRepeat ? SamplerAddressMode.Repeat : SamplerAddressMode.ClampToEdge;
        var samplerInfo = new SamplerCreateInfo
        {
            SType = StructureType.SamplerCreateInfo, MinFilter = filter, MagFilter = filter,
            MipmapMode = mipmapped ? SamplerMipmapMode.Linear : SamplerMipmapMode.Nearest, AddressModeU = address,
            AddressModeV = address, AddressModeW = address, MinLod = 0, MaxLod = mipmapped ? texture.LevelCount - 1 : 0
        };
        VulkanRenderResourceBackend.Check(vk.CreateSampler(device, in samplerInfo, null, out var sampler), "CreateBaseColorSampler");
        Interlocked.Increment(ref backend.TextureSamplersCreated);
        var setLayout = _setLayout;
        var set = new DescriptorSetAllocateInfo { SType = StructureType.DescriptorSetAllocateInfo, DescriptorPool = _descriptorPool,
            DescriptorSetCount = 1, PSetLayouts = &setLayout };
        DescriptorSet descriptor;
        try { VulkanRenderResourceBackend.Check(vk.AllocateDescriptorSets(device, in set, &descriptor), "AllocateBaseColorDescriptor"); }
        catch
        {
            vk.DestroySampler(device, sampler, null);
            Interlocked.Increment(ref backend.TextureSamplersReleased);
            throw;
        }
        var image = new DescriptorImageInfo(sampler, texture.View, ImageLayout.ShaderReadOnlyOptimal);
        var write = new WriteDescriptorSet { SType = StructureType.WriteDescriptorSet, DstSet = descriptor, DstBinding = 0,
            DescriptorCount = 1, DescriptorType = DescriptorType.CombinedImageSampler, PImageInfo = &image };
        vk.UpdateDescriptorSets(device, 1, &write, 0, null);
        _samplers[index] = sampler;
        _descriptors[index] = descriptor;
    }

    public async ValueTask DisposeAsync()
    {
        Task? job;
        lock (_gate) job = _job;
        if (job != null) { try { await job.ConfigureAwait(false); } catch { /* The owner still retains partial preparation. */ } }
        await backend.NativeGate.WaitAsync().ConfigureAwait(false);
        try { if (!IsReleased) ReleaseNative(); }
        finally { backend.NativeGate.Release(); }
    }

    private unsafe void ReleaseNative()
    {
        if (backend.Api is { } vk && backend.Device.Handle != 0)
        {
            var device = backend.Device;
            _optionalMipImage?.ConfirmIdle();
            _image?.ConfirmIdle();
            if (_descriptorPool.Handle != 0) vk.DestroyDescriptorPool(device, _descriptorPool, null);
            if (_setLayout.Handle != 0) vk.DestroyDescriptorSetLayout(device, _setLayout, null);
            foreach (var sampler in _samplers)
                if (sampler.Handle != 0) { vk.DestroySampler(device, sampler, null); Interlocked.Increment(ref backend.TextureSamplersReleased); }
            _optionalMipImage?.ReleaseNative();
            _image?.ReleaseNative();
        }
        IsReady = false;
        IsReleased = true;
        backend.Released(this);
    }
}
