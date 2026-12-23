using System.Collections.Immutable;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// One slot owns its framebuffer/depth/pipeline. The surface serializes the shared device queue.
internal sealed unsafe class VulkanPrimitiveRenderer(Vk vk, PhysicalDevice physical, Device device, Image color, int width, int height) : IDisposable
{
    internal static Vector4 PackSky(Vector3 emission, float minimum, VoxelSkyProbe probe, bool terrain)
    {
        if (minimum > 0) return new(emission, minimum);
        int bits = probe.Open | (probe.Roof ? 32 : 0);
        // Non-emissive terrain has four free channels. All packed integers
        // fit in FP32, with bit 6 distinguishing the extended representation.
        if (!terrain || emission != Vector3.Zero || probe.Filtered == 0) return new(emission, -bits);
        var p = probe.PackedTransmission;
        return new(p.X + (probe.Filtered << 15), p.Y, p.Z, -(bits | 64 | ((int)p.W << 7)));
    }

    // Exact integer in color.w. Bits 0 and 1 retain the GI lookup and normal-map selectors.
    internal static float PackDrawFlags(bool fullScan, bool normal, float rim) =>
        (fullScan ? 0 : 1) | (normal ? 2 : 0) | ((int)MathF.Round(rim * 255f) << 2);

    // Inverting a rotated rigid camera can round homogeneous W by a few ULPs.
    // Reject perspective and edge-on planes without losing valid orbit headings.
    internal static bool SupportsPrecipitation(Matrix4x4 vp) =>
        MathF.Abs(vp.M44 - 1) < 1e-5f &&
        MathF.Abs(vp.M14) + MathF.Abs(vp.M24) + MathF.Abs(vp.M34) < 1e-6f &&
        MathF.Abs(vp.M11 * vp.M32 - vp.M12 * vp.M31) > 1e-8f;

    private Image _depth;
    private DeviceMemory _depthMemory;
    private ImageView _colorView, _depthView;
    private RenderPass _pass, _screenDepthPass, _screenColorPass;
    private bool _canCopyDepth;
    private Framebuffer _framebuffer;
    private RenderPass _shadowPass;
    private readonly Framebuffer[] _shadowFramebuffers = new Framebuffer[2];
    private Pipeline _shadowPipeline, _shadowTexturedPipeline;
    private PipelineLayout _layout;
    private Pipeline _pipeline;
    private Pipeline _overlayPipeline;
    private Pipeline _precipitationPipeline;
    private DescriptorSetLayout _texturedSetLayout;
    private PipelineLayout _texturedLayout;
    private Pipeline _texturedPipeline;
    private VulkanProbeBuffer? _probeBuffer;
    private uint[] _vertexWords = [];
    private uint[] _vertexOffsets = [];
    private PipelineLayout _probeLayout, _probeTexturedLayout;
    private Pipeline _boundsPipeline, _boundsTexturedPipeline;
    private Pipeline _probePipeline, _probeTexturedPipeline, _lightListPipeline;
    private Pipeline _directionalDepthPipeline, _skyBoundsPipeline, _skySplitPipeline;
    private Pipeline _skyPipeline, _skyTexturedPipeline, _boundsSkyPipeline, _boundsSkyTexturedPipeline;
    private Pipeline _opaqueDepthPipeline, _maskDepthPipeline;
    private VulkanMaskOrder? _maskOrder;
    private VulkanMaskQueries? _maskQueries;
    private VulkanVisibilityBuffer? _visibility;
    private RenderPass _visibilityPass;
    private Framebuffer _visibilityFramebuffer;
    private Pipeline[]? _resolvePipelines;
    private uint[] _visibilityBases = [];
    internal ulong VisibilityBytes => _visibility?.Bytes ?? 0;
    internal MaskFragmentCounters? ReadMaskCounters() => _maskQueries?.ReadAfterFence();
    internal (int Count, int Moved, int Depth) MaskStats { get; private set; }
    private VulkanSecondaryCommands? _secondary;
    private ResolvedDraw[] _resolved = [];
    private readonly record struct ResolvedDraw(Silk.NET.Vulkan.Buffer Geometry, ulong Uv0Offset,
        ulong IndexOffset, DescriptorSet Color, DescriptorSet Normal, DescriptorSet Packed, bool Masked);
    private Pipeline _compactProbePipeline, _compactTexturedPipeline, _lightCompactionPipeline;
    private Pipeline[]? _lightListDiagnosticPipelines;
    private Pipeline[]? _sunPipelines;
    internal bool MeshProfile { get; init; }
    private Pipeline[]? _earlySkyPipelines;
    internal bool CountSky { get; init; }
    // A renderer and all its cached pipelines belong to one profiling session.
    internal EnvironmentProfile SkyProfile { get; init; }
    internal static uint SkyReadStage(EnvironmentProfile profile) => profile switch
    {
        EnvironmentProfile.SkyHeaders => 1,
        EnvironmentProfile.SkyEntries => 2,
        EnvironmentProfile.SkyVertices => 3,
        EnvironmentProfile.SkyScan => 4,
        _ => 0
    };
    internal ProbeUploadStats? UploadStats => _probeBuffer?.UploadStats;
    internal ulong DepthAllocationBytes => _probeBuffer?.DepthAllocationBytes ?? 0;
    internal VulkanSunCounters[] ReadSunCounters() => _probeBuffer!.ReadSunCounters();
    internal VulkanSkyCounters[] ReadSkyCounters() => _probeBuffer!.ReadSkyCounters();

    internal void Initialize()
    {
        vk.GetPhysicalDeviceFormatProperties(physical, Format.D32Sfloat, out var format);
        if ((format.OptimalTilingFeatures & FormatFeatureFlags.DepthStencilAttachmentBit) == 0)
            throw new NotSupportedException("D32 depth attachment is unavailable.");
        _canCopyDepth = (format.OptimalTilingFeatures & FormatFeatureFlags.TransferSrcBit) != 0;
        var image = new ImageCreateInfo { SType = StructureType.ImageCreateInfo, ImageType = ImageType.Type2D, Format = Format.D32Sfloat,
            Extent = new((uint)width, (uint)height, 1), MipLevels = 1, ArrayLayers = 1, Samples = SampleCountFlags.Count1Bit,
            Tiling = ImageTiling.Optimal, Usage = ImageUsageFlags.DepthStencilAttachmentBit | (_canCopyDepth ? ImageUsageFlags.TransferSrcBit : 0), SharingMode = SharingMode.Exclusive };
        Check(vk.CreateImage(device, in image, null, out _depth), "CreateDepth");
        vk.GetImageMemoryRequirements(device, _depth, out var requirements);
        vk.GetPhysicalDeviceMemoryProperties(physical, out var memory);
        uint? type = null;
        for (var i = 0; i < memory.MemoryTypeCount; i++)
            if ((requirements.MemoryTypeBits & (1u << i)) != 0 && (memory.MemoryTypes[i].PropertyFlags & MemoryPropertyFlags.DeviceLocalBit) != 0) { type = (uint)i; break; }
        var allocation = new MemoryAllocateInfo { SType = StructureType.MemoryAllocateInfo, AllocationSize = requirements.Size,
            MemoryTypeIndex = type ?? throw new NotSupportedException("No device-local depth memory.") };
        Check(vk.AllocateMemory(device, in allocation, null, out _depthMemory), "AllocateDepth");
        Check(vk.BindImageMemory(device, _depth, _depthMemory, 0), "BindDepth");
        _colorView = View(color, Format.R8G8B8A8Unorm, ImageAspectFlags.ColorBit);
        _depthView = View(_depth, Format.D32Sfloat, ImageAspectFlags.DepthBit);
        CreatePass(false, out _pass);
        CreateFramebuffer(_pass, default, default, out _framebuffer);
        CreateLayout(default, out _layout);
        CreatePipeline(MeshProfile ? "mesh" : "cube", MeshProfile, false, _layout, ref _pipeline);
    }

    private void CreatePass(bool history, out RenderPass renderPass, bool saveDepth = false, bool loadDepth = false, bool visibility = false)
    {
        var attachments = stackalloc AttachmentDescription[4];
        attachments[0] = new() { Format = Format.R8G8B8A8Unorm, Samples = SampleCountFlags.Count1Bit, LoadOp = AttachmentLoadOp.Clear,
            StoreOp = AttachmentStoreOp.Store, StencilLoadOp = AttachmentLoadOp.DontCare, StencilStoreOp = AttachmentStoreOp.DontCare,
            InitialLayout = ImageLayout.ColorAttachmentOptimal, FinalLayout = ImageLayout.ColorAttachmentOptimal };
        attachments[1] = new() { Format = Format.D32Sfloat, Samples = SampleCountFlags.Count1Bit, LoadOp = AttachmentLoadOp.Clear,
            StoreOp = AttachmentStoreOp.DontCare, StencilLoadOp = AttachmentLoadOp.DontCare, StencilStoreOp = AttachmentStoreOp.DontCare,
            InitialLayout = ImageLayout.Undefined, FinalLayout = ImageLayout.DepthStencilAttachmentOptimal };
        if (saveDepth)
        {
            attachments[0].LoadOp = AttachmentLoadOp.DontCare;
            attachments[0].StoreOp = AttachmentStoreOp.DontCare;
            attachments[1].StoreOp = AttachmentStoreOp.Store;
        }
        if (loadDepth)
        {
            attachments[1].LoadOp = AttachmentLoadOp.Load;
            attachments[1].InitialLayout = ImageLayout.DepthStencilAttachmentOptimal;
        }
        attachments[2] = new() { Format = VulkanShadowHistory.ImageFormat, Samples = SampleCountFlags.Count1Bit,
            LoadOp = AttachmentLoadOp.Clear, StoreOp = AttachmentStoreOp.Store, StencilLoadOp = AttachmentLoadOp.DontCare,
            StencilStoreOp = AttachmentStoreOp.DontCare, InitialLayout = ImageLayout.ColorAttachmentOptimal,
            FinalLayout = ImageLayout.ShaderReadOnlyOptimal };
        attachments[3] = attachments[2];
        var colorRefs = stackalloc AttachmentReference[3] { new(0, ImageLayout.ColorAttachmentOptimal),
            new(2, ImageLayout.ColorAttachmentOptimal), new(3, ImageLayout.ColorAttachmentOptimal) };
        var depthRef = new AttachmentReference(1, ImageLayout.DepthStencilAttachmentOptimal);
        var subpass = new SubpassDescription { PipelineBindPoint = PipelineBindPoint.Graphics, ColorAttachmentCount = history ? 3u : 1u,
            PColorAttachments = colorRefs, PDepthStencilAttachment = &depthRef };
        // Also serializes reuse of the slot-local depth attachment after its preceding draw.
        var dependencies = stackalloc SubpassDependency[2];
        dependencies[0] = new() { SrcSubpass = Vk.SubpassExternal, DstSubpass = 0,
            SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit | PipelineStageFlags.LateFragmentTestsBit,
            DstStageMask = PipelineStageFlags.ColorAttachmentOutputBit | PipelineStageFlags.EarlyFragmentTestsBit,
            SrcAccessMask = AccessFlags.ColorAttachmentWriteBit | AccessFlags.DepthStencilAttachmentWriteBit,
            DstAccessMask = AccessFlags.ColorAttachmentWriteBit | AccessFlags.DepthStencilAttachmentWriteBit };
        dependencies[1] = new() { SrcSubpass = 0, DstSubpass = Vk.SubpassExternal,
            SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit, DstStageMask = PipelineStageFlags.FragmentShaderBit,
            SrcAccessMask = AccessFlags.ColorAttachmentWriteBit, DstAccessMask = AccessFlags.ShaderReadBit };
        if (visibility)
        {
            attachments[0].Format = VulkanVisibilityBuffer.ImageFormat;
            attachments[0].InitialLayout = ImageLayout.Undefined;
            attachments[0].FinalLayout = ImageLayout.ShaderReadOnlyOptimal;
            attachments[1].StoreOp = AttachmentStoreOp.Store;
            const PipelineStageFlags tests = PipelineStageFlags.EarlyFragmentTestsBit | PipelineStageFlags.LateFragmentTestsBit;
            dependencies[0].SrcStageMask |= tests;
            dependencies[0].DstStageMask |= tests;
            dependencies[0].DstAccessMask |= AccessFlags.DepthStencilAttachmentReadBit;
            dependencies[1].SrcStageMask |= tests;
            dependencies[1].DstStageMask |= tests;
            dependencies[1].SrcAccessMask |= AccessFlags.DepthStencilAttachmentWriteBit;
            dependencies[1].DstAccessMask |= AccessFlags.DepthStencilAttachmentReadBit | AccessFlags.DepthStencilAttachmentWriteBit;
        }
        var pass = new RenderPassCreateInfo { SType = StructureType.RenderPassCreateInfo, AttachmentCount = history ? 4u : 2u, PAttachments = attachments,
            SubpassCount = 1, PSubpasses = &subpass, DependencyCount = history || visibility ? 2u : 1u, PDependencies = dependencies };
        Check(vk.CreateRenderPass(device, in pass, null, out renderPass), "CreatePrimitivePass");
    }

    private void CreateFramebuffer(RenderPass pass, ImageView history, ImageView receiver, out Framebuffer result, ImageView ids = default)
    {
        var views = stackalloc ImageView[4] { ids.Handle == 0 ? _colorView : ids, _depthView, history, receiver };
        var framebuffer = new FramebufferCreateInfo { SType = StructureType.FramebufferCreateInfo, RenderPass = pass,
            AttachmentCount = history.Handle != 0 ? 4u : 2u, PAttachments = views, Width = (uint)width, Height = (uint)height, Layers = 1 };
        Check(vk.CreateFramebuffer(device, in framebuffer, null, out result), "CreatePrimitiveFramebuffer");
    }

    private void EnsureTexturedPipeline()
    {
        if (_texturedPipeline.Handle != 0) return;
        _texturedSetLayout = VulkanTextureUpload.CreateLayout(vk, device);
        try
        {
            CreateLayout(_texturedSetLayout, out _texturedLayout);
            CreatePipeline("mesh-textured", true, true, _texturedLayout, ref _texturedPipeline);
        }
        catch
        {
            ReleaseTexturedPipeline();
            throw;
        }
    }

    private void CreateLayout(DescriptorSetLayout setLayout, out PipelineLayout target, DescriptorSetLayout second = default)
    {
        var push = new PushConstantRange(ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit, 0, (uint)sizeof(Constants));
        var sets = stackalloc DescriptorSetLayout[4] { setLayout, second, second, second };
        var layout = new PipelineLayoutCreateInfo { SType = StructureType.PipelineLayoutCreateInfo, PushConstantRangeCount = 1, PPushConstantRanges = &push,
            SetLayoutCount = setLayout.Handle == 0 ? 0u : second.Handle == 0 ? 1u : 4u, PSetLayouts = sets };
        Check(vk.CreatePipelineLayout(device, in layout, null, out target), "CreatePrimitiveLayout");
    }

    private void CreatePipeline(string shader, bool vertexInput, bool textured, PipelineLayout layout, ref Pipeline target,
        RenderPass historyPass = default, string fragmentVariant = "", bool depthOnly = false, bool precipitation = false,
        bool visibilityWrite = false, bool visibilityResolve = false)
    {
        ShaderModule vertex = default, fragment = default;
        try
        {
            var history = historyPass.Handle != 0;
            vertex = Shader(shader + ".vert.spv");
            if (!depthOnly || visibilityWrite || fragmentVariant is "-mask-depth" or "-mask-fast") fragment = Shader(shader + (history ? "-history" : fragmentVariant) + ".frag.spv");
            var name = stackalloc byte[5] { (byte)'m', (byte)'a', (byte)'i', (byte)'n', 0 };
            var stages = stackalloc PipelineShaderStageCreateInfo[2];
            stages[0] = new() { SType = StructureType.PipelineShaderStageCreateInfo, Stage = ShaderStageFlags.VertexBit, Module = vertex, PName = name };
            stages[1] = new() { SType = StructureType.PipelineShaderStageCreateInfo, Stage = ShaderStageFlags.FragmentBit, Module = fragment, PName = name };
            bool packetProbe = fragmentVariant.EndsWith("-packet", StringComparison.Ordinal);
            uint stage = packetProbe ? SkyProfile.PacketStage() : SkyReadStage(SkyProfile);
            var entry = new SpecializationMapEntry { ConstantID = 0, Size = sizeof(uint) };
            var specialization = new SpecializationInfo
            {
                MapEntryCount = 1, PMapEntries = &entry, DataSize = sizeof(uint), PData = &stage
            };
            if (stage != 0 && !depthOnly && (packetProbe || fragmentVariant.EndsWith("-reads", StringComparison.Ordinal)))
                stages[1].PSpecializationInfo = &specialization;
            var input = new PipelineVertexInputStateCreateInfo { SType = StructureType.PipelineVertexInputStateCreateInfo };
            var bindings = stackalloc VertexInputBindingDescription[2]
                { new(0, 12, VertexInputRate.Vertex), new(1, 8, VertexInputRate.Vertex) };
            var attributes = stackalloc VertexInputAttributeDescription[2]
                { new(0, 0, Format.R32G32B32Sfloat, 0), new(1, 1, Format.R32G32Sfloat, 0) };
            if (vertexInput)
            {
                input.VertexBindingDescriptionCount = textured ? 2u : 1u; input.PVertexBindingDescriptions = bindings;
                input.VertexAttributeDescriptionCount = textured ? 2u : 1u; input.PVertexAttributeDescriptions = attributes;
            }
            var assembly = new PipelineInputAssemblyStateCreateInfo { SType = StructureType.PipelineInputAssemblyStateCreateInfo, Topology = PrimitiveTopology.TriangleList };
            var viewport = new Viewport(0, 0, width, height, 0, 1); var scissor = new Rect2D(default, new((uint)width, (uint)height));
            var viewportState = new PipelineViewportStateCreateInfo { SType = StructureType.PipelineViewportStateCreateInfo,
                ViewportCount = 1, PViewports = &viewport, ScissorCount = 1, PScissors = &scissor };
            var raster = new PipelineRasterizationStateCreateInfo { SType = StructureType.PipelineRasterizationStateCreateInfo,
                PolygonMode = PolygonMode.Fill, CullMode = CullModeFlags.None, FrontFace = FrontFace.CounterClockwise, LineWidth = 1 };
            var multisample = new PipelineMultisampleStateCreateInfo { SType = StructureType.PipelineMultisampleStateCreateInfo, RasterizationSamples = SampleCountFlags.Count1Bit };
            var depth = new PipelineDepthStencilStateCreateInfo { SType = StructureType.PipelineDepthStencilStateCreateInfo,
                DepthTestEnable = true, DepthWriteEnable = true, DepthCompareOp = CompareOp.Less };
            var colorBlend = new PipelineColorBlendAttachmentState { ColorWriteMask = ColorComponentFlags.RBit | ColorComponentFlags.GBit | ColorComponentFlags.BBit | ColorComponentFlags.ABit };
            if (precipitation)
            {
                depth.DepthWriteEnable = false;
                colorBlend.BlendEnable = true;
                colorBlend.SrcColorBlendFactor = BlendFactor.SrcAlpha;
                colorBlend.DstColorBlendFactor = BlendFactor.OneMinusSrcAlpha;
                colorBlend.SrcAlphaBlendFactor = BlendFactor.Zero;
                colorBlend.DstAlphaBlendFactor = BlendFactor.One;
            }
            if (visibilityResolve)
            {
                depth.DepthCompareOp = CompareOp.Equal;
                depth.DepthWriteEnable = false;
            }
            if (depthOnly)
            {
                // Keep the colour pass's strict LESS and original tie ordering.
                raster.DepthBiasEnable = true;
                raster.DepthBiasConstantFactor = 32;
                raster.DepthBiasSlopeFactor = 0.01f;
                // The two ID controls share the biased depth, R32_UINT target and shader.
                // Neither samples the result. Only the attachment write mask changes.
                colorBlend.ColorWriteMask = visibilityWrite && SkyProfile == EnvironmentProfile.MaskIdOn
                    ? ColorComponentFlags.RBit : 0;
            }
            var colorBlends = stackalloc PipelineColorBlendAttachmentState[3] { colorBlend, colorBlend, colorBlend };
            var blend = new PipelineColorBlendStateCreateInfo { SType = StructureType.PipelineColorBlendStateCreateInfo,
                AttachmentCount = history ? 3u : 1u, PAttachments = colorBlends };
            var pipeline = new GraphicsPipelineCreateInfo { SType = StructureType.GraphicsPipelineCreateInfo, StageCount = depthOnly && fragment.Handle == 0 ? 1u : 2u, PStages = stages,
                PVertexInputState = &input, PInputAssemblyState = &assembly, PViewportState = &viewportState, PRasterizationState = &raster,
                PMultisampleState = &multisample, PDepthStencilState = &depth, PColorBlendState = &blend, Layout = layout,
                RenderPass = visibilityWrite ? _visibilityPass : history ? historyPass : _pass, BasePipelineIndex = -1 };
            // Even a failed create may return a handle; retain it for owner cleanup.
            fixed (Pipeline* output = &target) Check(vk.CreateGraphicsPipelines(device, default, 1, &pipeline, null, output), "CreatePrimitivePipeline");
        }
        finally
        {
            if (fragment.Handle != 0) vk.DestroyShaderModule(device, fragment, null);
            if (vertex.Handle != 0) vk.DestroyShaderModule(device, vertex, null);
        }
    }

    internal void Draw(CommandBuffer command, PrimitiveScene scene)
    {
        var primitives = scene.Primitives;
        Span<Constants> draws = stackalloc Constants[primitives.Length];
        PrepareCubes(primitives.AsSpan(), scene.CreateViewProjection(width, height), draws);
        var clears = stackalloc ClearValue[2];
        clears[0].Color = new ClearColorValue(0.04f, 0.06f, 0.10f, 1);
        clears[1].DepthStencil = new ClearDepthStencilValue(1, 0);
        var begin = new RenderPassBeginInfo { SType = StructureType.RenderPassBeginInfo, RenderPass = _pass, Framebuffer = _framebuffer,
            RenderArea = new(default, new((uint)width, (uint)height)), ClearValueCount = 2, PClearValues = clears };
        vk.CmdBeginRenderPass(command, in begin, SubpassContents.Inline);
        DrawCubes(command, _pipeline, draws);
        vk.CmdEndRenderPass(command);
    }

    private static void PrepareCubes(ReadOnlySpan<RenderPrimitive> primitives, Matrix4x4 viewProjection, Span<Constants> draws)
    {
        for (var i = 0; i < primitives.Length; i++)
        {
            var transform = primitives[i].World * viewProjection;
            RenderPrimitive.ValidateMatrix(transform);
            draws[i] = new(transform, new(primitives[i].Color, 1));
        }
    }

    private void DrawCubes(CommandBuffer command, Pipeline pipeline, ReadOnlySpan<Constants> draws)
    {
        vk.CmdBindPipeline(command, PipelineBindPoint.Graphics, pipeline);
        foreach (var draw in draws)
        {
            var constants = draw;
            vk.CmdPushConstants(command, _layout, ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit, 0, (uint)sizeof(Constants), &constants);
            vk.CmdDraw(command, 36, 1, 0, 0);
        }
    }

    internal void DrawSnapshot(CommandBuffer command, RenderSnapshotData snapshot, RenderSnapshotResources resources,
        ImmutableArray<RenderPrimitive> overlay, VulkanProbeLightingData? lighting, VulkanTimestampQuery? timestamps = null,
        VulkanShadowHistory? shadowHistory = null, Execution.AetherWorkers? workers = null, uint family = 0,
        Surfaces.GpuFrameWork? timing = null)
    {
        var trace = timing?.Recording;
        if (trace != null) trace.Snapshot = Stopwatch.GetTimestamp();
        var owner = resources.Device;
        if (!MeshProfile || snapshot.DeviceGeneration != owner.Generation || snapshot.Identity != owner.Identity ||
            snapshot.BindingRevision != resources.BindingRevision || snapshot.ManifestDigest != resources.Manifest.Digest ||
            snapshot.Configuration.Width != width || snapshot.Configuration.Height != height)
            throw new InvalidDataException("Mesh snapshot/device/target mismatch.");
        Span<Constants> cubes = stackalloc Constants[overlay.IsDefaultOrEmpty ? 0 : overlay.Length];
        if (!cubes.IsEmpty)
        {
            PrepareCubes(overlay.AsSpan(), snapshot.ViewProjection, cubes);
            if (_overlayPipeline.Handle == 0)
                CreatePipeline("cube", false, false, _layout, ref _overlayPipeline);
        }
        // Resolve every non-owning handle before recording; the accepted snapshot
        // submission owns the retained uploads until its actual GPU fence completes.
        var pixelWords = lighting?.PixelWords;
        var pixelMask = lighting?.PixelDraws;
        var fullScanMask = lighting?.FullScanPixelDraws;
        var probeColors = lighting?.MeshColors;
        var compact = lighting is { CompactLightGroups: > 0 };
        ref var probePipeline = ref (compact ? ref _compactProbePipeline : ref _probePipeline);
        ref var probeTextured = ref (compact ? ref _compactTexturedPipeline : ref _probeTexturedPipeline);
        var fragmentVariant = compact ? "-compact" : "";
        var diagnostic = lighting?.LightListDiagnostic ?? DdaLightListDiagnostic.None;
        var reuseWord = lighting?.ReuseCompactLightWord == true;
        var skyBounds = pixelWords != null && pixelWords[9] != 0 &&
            pixelWords[pixelWords[9] + DirectionalShadowLayout.SkyOffset] != 0;
        if (skyBounds || lighting?.RayBounds == true || lighting?.SunPacket == true)
        {
            if (compact || reuseWord || diagnostic != DdaLightListDiagnostic.None || shadowHistory != null)
                throw new InvalidDataException("Tagged ray lists require the direct bounds shader.");
            if (lighting?.SunPacket == true)
            {
                _sunPipelines ??= new Pipeline[8];
                var variant = (lighting.RayBounds ? 2 : 0) + (skyBounds ? 4 : 0);
                probePipeline = ref _sunPipelines[variant];
                probeTextured = ref _sunPipelines[variant + 1];
                fragmentVariant = variant switch { 0 => "-sun", 2 => "-bounds-sun", 4 => "-sky-sun", _ => "-bounds-sky-sun" };
            }
            else if (skyBounds)
            {
                bool boxed = lighting?.RayBounds == true;
                probePipeline = ref (boxed ? ref _boundsSkyPipeline : ref _skyPipeline);
                probeTextured = ref (boxed ? ref _boundsSkyTexturedPipeline : ref _skyTexturedPipeline);
                fragmentVariant = boxed ? "-bounds-sky" : "-sky";
            }
            else
            {
                probePipeline = ref _boundsPipeline;
                probeTextured = ref _boundsTexturedPipeline;
                fragmentVariant = "-bounds";
            }
        }
        else if (reuseWord || diagnostic != DdaLightListDiagnostic.None)
        {
            _lightListDiagnosticPipelines ??= new Pipeline[12];
            var read = diagnostic == DdaLightListDiagnostic.Read;
            var index = reuseWord ? (read ? 8 : 10) : (read ? 0 : 4) + (compact ? 2 : 0);
            probePipeline = ref _lightListDiagnosticPipelines[index];
            probeTextured = ref _lightListDiagnosticPipelines[index + 1];
            fragmentVariant = reuseWord ? (read ? "-compact-word-read" : "-compact-word")
                : (compact ? "-compact" : "-mask") + (read ? "-read" : "-no-dda");
        }
        var temporal = shadowHistory != null;
        bool screen = false;
        if (temporal && (pixelWords == null || pixelMask != null || !overlay.IsDefaultOrEmpty))
            throw new InvalidDataException("Shadow history requires the pixel lighting pass for every receiver.");
        if (pixelWords != null)
        {
            if (_probeBuffer == null)
            {
                _probeBuffer = new(vk, physical, device, CountSky, SkyProfile);
                _probeBuffer.Initialize();
                CreateLayout(_probeBuffer.Layout, out _probeLayout);
            }
            if (SkyProfile == EnvironmentProfile.SkySparse || SkyReadStage(SkyProfile) != 0)
            {
                if (!skyBounds || CountSky ||
                    pixelWords[pixelWords[9] + DirectionalShadowLayout.TileCapacityOffset] != DirectionalShadowLayout.TileCapacity)
                    throw new InvalidOperationException("List profiling requires active sky tiles without counters.");
                if (SkyProfile == EnvironmentProfile.SkySparse &&
                    pixelWords[pixelWords[9] + DirectionalShadowLayout.SplitBlocksOffset] != 0)
                    throw new InvalidOperationException("Sparse lookup cannot consume split lists.");
                fragmentVariant += SkyProfile == EnvironmentProfile.SkySparse ? "-sparse" : "-reads";
            }
            if (SkyProfile.FastLight())
            {
                if (lighting?.RayBounds != true || CountSky)
                    throw new InvalidOperationException("Mask light controls require ray bounds without counters.");
                fragmentVariant += "-light";
            }
            if (SkyProfile.PacketStage() != 0)
            {
                if (lighting is not { SunPacket: true, RayBounds: true } || CountSky)
                    throw new InvalidOperationException("Packet profiling requires a bounded solar packet without counters.");
                fragmentVariant += "-packet";
            }
            else if (SkyProfile.AdaptiveSun())
            {
                if (lighting?.RayBounds != true)
                    throw new InvalidOperationException("Adaptive solar profiles require ray bounds.");
                fragmentVariant += SkyProfile switch
                {
                    EnvironmentProfile.MaskSunFour => "-four",
                    EnvironmentProfile.MaskSunSmooth => "-smooth",
                    EnvironmentProfile.MaskSunBlend => "-blend",
                    EnvironmentProfile.MaskSunThin => "-thin",
                    EnvironmentProfile.MaskSunResident => "-resident",
                    EnvironmentProfile.MaskSunUnified => "-unified",
                    EnvironmentProfile.MaskSunAddress or EnvironmentProfile.MaskSunPacked => "-address",
                    EnvironmentProfile.MaskSunCull or EnvironmentProfile.MaskSunCullCount or EnvironmentProfile.MaskSunStream => "-cull",
                    _ => "-adaptive"
                };
            }
            else if (SkyProfile == EnvironmentProfile.MaskSunDirect)
                fragmentVariant += "-direct";
            if (SkyProfile.SunCounters())
            {
                if (!CountSky || lighting?.RayBounds != true)
                    throw new InvalidOperationException("Solar counters require a sharded diagnostic buffer and ray bounds.");
                fragmentVariant += "-solar";
            }
            else if (CountSky) fragmentVariant += "-count";
            if (probePipeline.Handle == 0)
                CreatePipeline("mesh-gi", true, false, _probeLayout, ref probePipeline, fragmentVariant: fragmentVariant);
            // The slot owns this storage until the fence. firstInstance is the absolute
            // word address, zero for conventional draws. Both recording paths only read it.
            if (trace != null) trace.PackVertices = Stopwatch.GetTimestamp();
            int used = 0;
            if (_vertexOffsets.Length < snapshot.Draws.Length) _vertexOffsets = new uint[snapshot.Draws.Length];
            for (int i = 0; i < snapshot.Draws.Length; i++)
            {
                var vertices = snapshot.Vertices(snapshot.Draws[i]);
                _vertexOffsets[i] = 0;
                if (vertices.Count == 0) continue;
                if (!UsesPixelGi(i)) throw new NotSupportedException("Vertex overrides require pixel-lit Forward.");
                int required = used + vertices.Count + (vertices.GroupSize > 0 ? 2 : 1);
                if (_vertexWords.Length < required)
                    Array.Resize(ref _vertexWords, Math.Max(256, required * 2));
                _vertexOffsets[i] = checked((uint)(pixelWords.Length + used));
                if (vertices.GroupSize > 0)
                {
                    _vertexWords[used++] = 0x80000000u | ((uint)vertices.GroupSize << 16) | vertices.ScaledTail;
                    _vertexWords[used++] = BitConverter.SingleToUInt32Bits(vertices.GroupScale);
                }
                else _vertexWords[used++] = (uint)vertices.Count;
                for (int j = 0; j < vertices.Count; j++) _vertexWords[used++] = vertices.Packed(j);
            }
            if (trace != null) trace.Upload = Stopwatch.GetTimestamp();
            screen = _probeBuffer.Upload(pixelWords, _vertexWords.AsSpan(0, used), width, height,
                partialGeometry: SkyProfile == EnvironmentProfile.MaskSunStream, measure: SkyProfile.PacketCull(),
                grid: lighting?.ResidentGrid);
            if (trace != null) trace.Uploaded = Stopwatch.GetTimestamp();
            if (screen && (!_canCopyDepth || temporal || pixelWords[9] == 0))
                throw new NotSupportedException("GTAO requires transferable D32 and an opaque depth prepass.");
            if (shadowHistory != null)
            {
                if (_shadowPass.Handle == 0) CreatePass(true, out _shadowPass);
                for (var index = 0; index < _shadowFramebuffers.Length; index++)
                    if (_shadowFramebuffers[index].Handle == 0)
                        CreateFramebuffer(_shadowPass, shadowHistory.View(index), shadowHistory.ReceiverView(index), out _shadowFramebuffers[index]);
                if (_shadowPipeline.Handle == 0)
                    CreatePipeline("mesh-gi", true, false, _probeLayout, ref _shadowPipeline, _shadowPass);
                _probeBuffer.BindHistory(shadowHistory.Previous, shadowHistory.PreviousReceiver);
            }
        }
        bool front = !temporal && SkyProfile is EnvironmentProfile.MaskFront or EnvironmentProfile.MaskBoth;
        bool sortDepth = SkyProfile.SortDepthOnly();
        bool prepass = !temporal && (sortDepth || SkyProfile is EnvironmentProfile.MaskDepth or EnvironmentProfile.MaskBoth
            or EnvironmentProfile.MaskDepthCount or EnvironmentProfile.MaskDepthDark);
        bool visibility = SkyProfile.Visibility();
        bool idPass = visibility || SkyProfile.IdControl();
        if ((sortDepth || SkyProfile == EnvironmentProfile.MaskDepthDark) && (!screen || temporal))
            throw new NotSupportedException("Mask depth experiments require direct lighting with opaque screen depth.");
        if (idPass && (!screen || temporal || compact || reuseWord || diagnostic != DdaLightListDiagnostic.None))
            throw new NotSupportedException("Mask visibility requires direct pixel lighting with opaque screen depth.");
        if (SkyProfile.MeasureMasks() && temporal)
            throw new NotSupportedException("Mask counters require non-temporal lighting.");
        if (idPass && _visibilityBases.Length < snapshot.Draws.Length)
            _visibilityBases = new uint[snapshot.Draws.Length];
        uint nextBase = 1;
        var order = front || sortDepth ? (_maskOrder ??= new VulkanMaskOrder()) : null;
        order?.Begin(snapshot.Draws.Length);
        int maskedDraws = 0;
        if (trace != null) trace.Resolve = Stopwatch.GetTimestamp();
        if (_resolved.Length < snapshot.Draws.Length) _resolved = new ResolvedDraw[snapshot.Draws.Length];
        for (var index = 0; index < snapshot.Draws.Length; index++)
        {
            var draw = snapshot.Draws[index];
            var mesh = ResolveMesh(draw);
            var material = Material(draw);
            var texture = ResolveColor(material);
            var pixel = UsesPixelGi(index);
            var normal = pixel && material?.NormalTexture is { } n ? ResolveTexture(n, material.Sampler!.Value) : default;
            var packed = pixel && material?.Surface?.Texture is { } map ? ResolveTexture(map, material.Sampler!.Value) : texture;
            var masked = material?.BaseColorTexture is { } colorKey &&
                resources.Manifest.Resolve(colorKey).Definition is BaseColorTextureDefinition { AlphaCutout: true };
            if (masked && pixel && !temporal && draw.Terrain.Frequency <= 0 && texture.Handle != 0)
            {
                if (idPass)
                {
                    _visibilityBases[index] = nextBase;
                    nextBase = VulkanVisibilityBuffer.NextBase(nextBase, checked((int)draw.Slot.IndexCount));
                }
                maskedDraws++;
                order?.Add(index, draw.Bounds, snapshot.ViewProjection);
            }
            _resolved[index] = new(mesh.Geometry, mesh.Uv0Offset, mesh.IndexOffset, texture, normal, packed, masked);
            if (texture.Handle != 0)
            {
                if (mesh.IndexOffset == mesh.Uv0Offset)
                    throw new InvalidDataException("Textured mesh has no UV0 stream.");
                EnsureTexturedPipeline();
                if (UsesPixelGi(index) && probeTextured.Handle == 0)
                {
                    if (_probeTexturedLayout.Handle == 0)
                        CreateLayout(_probeBuffer!.Layout, out _probeTexturedLayout, _texturedSetLayout);
                    CreatePipeline("mesh-gi-textured", true, true, _probeTexturedLayout, ref probeTextured, fragmentVariant: fragmentVariant);
                }
                if (temporal && _shadowTexturedPipeline.Handle == 0)
                    CreatePipeline("mesh-gi-textured", true, true, _probeTexturedLayout, ref _shadowTexturedPipeline, _shadowPass);
            }
        }
        if (trace != null) trace.Resolved = Stopwatch.GetTimestamp();
        prepass &= maskedDraws != 0;
        MaskStats = (maskedDraws, order?.Sort() ?? 0, prepass || idPass ? maskedDraws : 0);
        Pipeline resolvePipeline = default;
        if (idPass && maskedDraws > 0)
        {
            if (_visibility == null)
            {
                _visibility = new(vk, physical, device, width, height);
                _visibility.Initialize();
                CreatePass(false, out _visibilityPass, loadDepth: true, visibility: true);
                CreateFramebuffer(_visibilityPass, default, default, out _visibilityFramebuffer, _visibility.View);
                CreatePipeline("mesh-gi-textured", true, true, _probeTexturedLayout, ref _maskDepthPipeline,
                    fragmentVariant: "-visibility", depthOnly: !visibility, visibilityWrite: true);
            }
        }
        if (visibility && maskedDraws > 0)
        {
            // The non-temporal profile reuses the otherwise dormant integer history bindings.
            _probeBuffer!.BindHistory(_visibility!.Descriptor, _visibility.Descriptor);
            _resolvePipelines ??= new Pipeline[8];
            int variant = (lighting?.RayBounds == true ? 1 : 0) | (skyBounds ? 2 : 0) | (lighting?.SunPacket == true ? 4 : 0);
            if (_resolvePipelines[variant].Handle == 0)
                CreatePipeline("mesh-gi-textured", true, true, _probeTexturedLayout, ref _resolvePipelines[variant],
                    fragmentVariant: "-resolve" + fragmentVariant, visibilityResolve: true);
            resolvePipeline = _resolvePipelines[variant];
        }
        if (SkyProfile.MeasureMasks())
        {
            _maskQueries ??= new(vk, device);
            _maskQueries.Reset(command, maskedDraws, prepass || idPass);
        }
        if (prepass && _maskDepthPipeline.Handle == 0)
            CreatePipeline("mesh-gi-textured", true, true, _probeTexturedLayout, ref _maskDepthPipeline,
                fragmentVariant: SkyProfile.FastDepth() ? "-mask-fast" : "-mask-depth", depthOnly: true);
        var clears = stackalloc ClearValue[4];
        clears[0].Color = new ClearColorValue(snapshot.ClearColorSrgb.X, snapshot.ClearColorSrgb.Y, snapshot.ClearColorSrgb.Z, 1);
        clears[1].DepthStencil = new ClearDepthStencilValue(1, 0);
        clears[2] = default;
        clears[3] = default;
        var begin = new RenderPassBeginInfo { SType = StructureType.RenderPassBeginInfo, RenderPass = temporal ? _shadowPass : _pass,
            Framebuffer = shadowHistory != null ? _shadowFramebuffers[shadowHistory.WriteIndex] : _framebuffer,
            RenderArea = new(default, new((uint)width, (uint)height)), ClearValueCount = temporal ? 4u : 2u, PClearValues = clears };
        if (trace != null) trace.LightCommands = Stopwatch.GetTimestamp();
        timestamps?.Begin(command);
        var splitTiming = lighting?.SplitGpuTiming == true ? timestamps : null;
        if (pixelWords != null && pixelWords[9] != 0)
            BuildDirectionalDepth(command, (pixelWords[11] - pixelWords[7]) / (SkyProfile.Resident() ? 2u : 10u), pixelWords[pixelWords[9]], skyBounds,
                pixelWords[pixelWords[9] + DirectionalShadowLayout.SplitBlocksOffset], splitTiming);
        if (lighting is { GpuLightGroups: > 0 })
            BuildLightLists(command, (uint)lighting.GpuLightGroups, (uint)lighting.CompactLightGroups, splitTiming);
        else if (!skyBounds)
            splitTiming?.Write(command, VulkanTimestampQuery.LightListEnd, PipelineStageFlags.TopOfPipeBit);
        shadowHistory?.Prepare(command);
        // Use the same render-pass boundary in both benchmark modes without changing the shader barrier.
        splitTiming?.Write(command, VulkanTimestampQuery.RenderPassStart, PipelineStageFlags.BottomOfPipeBit);
        bool depthFirst = pixelWords != null && pixelWords[9] != 0 && !temporal;
        if (depthFirst && _opaqueDepthPipeline.Handle == 0)
            CreatePipeline("mesh-gi", true, false, _probeLayout, ref _opaqueDepthPipeline, depthOnly: true);
        // Fragment atomics can disable implicit early depth rejection. Force
        // early tests only on the fully opaque draws covered by RecordDepth.
        Pipeline earlyPlain = default, earlyTextured = default;
        if (CountSky)
        {
            _earlySkyPipelines ??= new Pipeline[16];
            int at = (lighting!.RayBounds ? 2 : 0) + (lighting.SunPacket ? 4 : 0) + (skyBounds ? 8 : 0);
            if (_earlySkyPipelines[at].Handle == 0)
                CreatePipeline("mesh-gi", true, false, _probeLayout, ref _earlySkyPipelines[at],
                    fragmentVariant: fragmentVariant + "-early");
            if (probeTextured.Handle != 0 && _earlySkyPipelines[at + 1].Handle == 0)
                CreatePipeline("mesh-gi-textured", true, true, _probeTexturedLayout, ref _earlySkyPipelines[at + 1],
                    fragmentVariant: fragmentVariant + "-early");
            earlyPlain = _earlySkyPipelines[at];
            earlyTextured = _earlySkyPipelines[at + 1];
        }
        var pixelPipeline = probePipeline;
        var texturedPixelPipeline = probeTextured;
        // Prepare once on the primary thread. The last colour range also owns the
        // screen pass when recording secondary command buffers.
        Constants? weather = null;
        var vp = snapshot.ViewProjection;
        if (!temporal && snapshot.Environment?.Precipitation is { } rain && SupportsPrecipitation(vp))
        {
            if (_precipitationPipeline.Handle == 0)
                CreatePipeline("precipitation", false, false, _layout, ref _precipitationPipeline, precipitation: true);
            weather = new Constants(vp, new(width, height, BitConverter.UInt32BitsToSingle(unchecked((uint)snapshot.Tick)),
                BitConverter.UInt32BitsToSingle(rain.Seed)), new(rain.Center, rain.HalfExtent, rain.InnerExtent),
                // Signed size carries the type. Two half floats keep wind within the 128-byte push constant budget.
                rain.Shelter, new(rain.Roof, rain.Snow ? rain.Size : -rain.Size, rain.Bottom,
                    BitConverter.UInt32BitsToSingle(BitConverter.HalfToUInt16Bits((Half)rain.Wind.X) |
                        ((uint)BitConverter.HalfToUInt16Bits((Half)rain.Wind.Y) << 16))));
        }
        var count = snapshot.Draws.Length;
        bool secondary = _maskQueries == null && workers is { WorkerCount: >= 2, Vulkan.ParallelRecording: true } && cubes.IsEmpty && count >= 2;
        var bindings = !secondary && trace is { MeasureBindings: true } ? trace : null;
        if (trace != null)
        {
            trace.Secondary = secondary;
            trace.Passes = Stopwatch.GetTimestamp();
        }
        // Timestamps bracket whole phases, not individual draws. Leave secondary recording intact.
        var maskTiming = screen && !secondary && (prepass || idPass) ? splitTiming : null;
        if (screen)
        {
            if (_screenDepthPass.Handle == 0) CreatePass(false, out _screenDepthPass, saveDepth: true);
            if (_screenColorPass.Handle == 0) CreatePass(false, out _screenColorPass, loadDepth: true);
            begin.RenderPass = _screenDepthPass;
            vk.CmdBeginRenderPass(command, in begin, SubpassContents.Inline);
            RecordDepth(command);
            vk.CmdEndRenderPass(command);
            maskTiming?.Write(command, VulkanTimestampQuery.OpaqueEnd, PipelineStageFlags.BottomOfPipeBit);
            _probeBuffer!.CaptureDepth(command, _depth, width, height);
            maskTiming?.Write(command, VulkanTimestampQuery.CaptureEnd, PipelineStageFlags.BottomOfPipeBit);
            if (trace != null) trace.DepthEnd = Stopwatch.GetTimestamp();
            if (idPass && maskedDraws > 0)
            {
                var ids = begin;
                ids.RenderPass = _visibilityPass;
                ids.Framebuffer = _visibilityFramebuffer;
                var background = clears[0];
                clears[0] = default;
                vk.CmdBeginRenderPass(command, in ids, SubpassContents.Inline);
                RecordColor(command, 0, snapshot.Draws.Length, maskOnly: true);
                vk.CmdEndRenderPass(command);
                clears[0] = background;
            }
            if (idPass) maskTiming?.MarkMaskEnd(command);
            begin.RenderPass = _screenColorPass;
            depthFirst = false;
        }
        if (secondary)
        {
            // The primary owns compute, barriers and timestamps. Secondary buffers inherit
            // this exact framebuffer and bind their own complete graphics state.
            _secondary ??= new(vk, device, family);
            // The first secondary always executes before any colour work in the second.
            int split = depthFirst ? 0 : count / 2;
            _secondary.Record(workers!, begin.RenderPass, begin.Framebuffer,
                buffer =>
                {
                    if (depthFirst) RecordDepth(buffer);
                    if (prepass) RecordColor(buffer, 0, count, maskOnly: true);
                    if (!depthFirst) RecordColor(buffer, 0, split);
                },
                buffer => RecordColor(buffer, split, count), timing);
            vk.CmdBeginRenderPass(command, in begin, SubpassContents.SecondaryCommandBuffers);
            _secondary.Execute(command);
        }
        else
        {
            vk.CmdBeginRenderPass(command, in begin, SubpassContents.Inline);
            if (!cubes.IsEmpty) DrawCubes(command, _overlayPipeline, cubes);
            if (depthFirst) RecordDepth(command);
            if (!screen && trace != null) trace.DepthEnd = Stopwatch.GetTimestamp();
            // After CaptureDepth: foliage must not enter the opaque GTAO depth texture.
            if (prepass)
            {
                RecordColor(command, 0, count, maskOnly: true);
                maskTiming?.MarkMaskEnd(command);
            }
            if (trace != null) trace.MaskEnd = Stopwatch.GetTimestamp();
            RecordColor(command, 0, count);
        }
        vk.CmdEndRenderPass(command);
        if (trace != null) trace.ColorEnd = Stopwatch.GetTimestamp();
        if (CountSky) _probeBuffer!.CopySkyCounters(command);
        if (splitTiming != null)
            splitTiming.Write(command, VulkanTimestampQuery.RenderPassEnd, maskTiming == null
                ? PipelineStageFlags.ColorAttachmentOutputBit : PipelineStageFlags.BottomOfPipeBit);
        else
            timestamps?.End(command, PipelineStageFlags.ColorAttachmentOutputBit);

        void RecordDepth(CommandBuffer command)
        {
            vk.CmdBindPipeline(command, PipelineBindPoint.Graphics, _opaqueDepthPipeline);
            var set = _probeBuffer!.Set;
            vk.CmdBindDescriptorSets(command, PipelineBindPoint.Graphics, _probeLayout, 0, 1, &set, 0, null);
            ulong offset = 0;
            ResolvedDraw previous = default;
            for (int i = 0; i < snapshot.Draws.Length; i++)
            {
                var draw = snapshot.Draws[i];
                if (!UsesPixelGi(i) || draw.Fade > 0 || draw.UseCameraCutaway || _resolved[i].Masked) continue;
                ref readonly var mesh = ref _resolved[i];
                var geometry = mesh.Geometry;
                long start = bindings != null ? Stopwatch.GetTimestamp() : 0;
                bool reuse = previous.Geometry.Handle == geometry.Handle && previous.IndexOffset == mesh.IndexOffset;
                if (!reuse)
                {
                    vk.CmdBindVertexBuffers(command, 0, 1, &geometry, &offset);
                    vk.CmdBindIndexBuffer(command, geometry, mesh.IndexOffset, IndexType.Uint32);
                }
                previous = mesh;
                if (bindings != null)
                {
                    bindings.BindingTicks += Stopwatch.GetTimestamp() - start;
                    bindings.IndexedDraws++;
                    if (reuse) bindings.RepeatedGeometry++;
                }
                var transform = draw.World;
                vk.CmdPushConstants(command, _probeLayout, ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit,
                    0, (uint)sizeof(Matrix4x4), &transform);
                vk.CmdDrawIndexed(command, checked((uint)draw.Slot.IndexCount), 1, checked((uint)draw.Slot.FirstIndex), 0, _vertexOffsets[i]);
            }
        }

        void RecordColor(CommandBuffer command, int first, int end, bool maskOnly = false)
        {
            // Binding state belongs to this pass and command buffer, including each secondary.
            Pipeline boundPipeline = default;
            PipelineLayout boundLayout = default;
            ResolvedDraw previous = default;
            var buffers = stackalloc Silk.NET.Vulkan.Buffer[2];
            var offsets = stackalloc ulong[2];
            offsets[0] = 0;
            var maps = stackalloc DescriptorSet[3];
            for (int slot = first; slot < end; slot++)
            {
                int drawIndex = order == null || (sortDepth && !maskOnly) ? slot : order[slot];
                var draw = snapshot.Draws[drawIndex];
                ref readonly var upload = ref _resolved[drawIndex];
                var texture = upload.Color;
                var textured = texture.Handle != 0;
                var pixel = UsesPixelGi(drawIndex);
                bool eligible = upload.Masked && pixel && textured && !temporal && draw.Terrain.Frequency <= 0;
                if (maskOnly && !eligible) continue;
                var surface = pixel ? Material(draw)?.Surface : null;
                var normal = upload.Normal;
                var pipeline = temporal ? (textured ? _shadowTexturedPipeline : _shadowPipeline) :
                    pixel ? (textured ? texturedPixelPipeline : pixelPipeline) : (textured ? _texturedPipeline : _pipeline);
                if (maskOnly) pipeline = _maskDepthPipeline;
                else if (visibility && eligible) pipeline = resolvePipeline;
                else if (CountSky && pixel && draw.Fade == 0 && !draw.UseCameraCutaway && !upload.Masked)
                    pipeline = textured ? earlyTextured : earlyPlain;
                var layout = pixel ? (textured ? _probeTexturedLayout : _probeLayout) : (textured ? _texturedLayout : _layout);
                long start = bindings != null ? Stopwatch.GetTimestamp() : 0;
                bool changed = pipeline.Handle != boundPipeline.Handle || layout.Handle != boundLayout.Handle;
                bool reuseGeometry = !changed && previous.Geometry.Handle == upload.Geometry.Handle &&
                    previous.IndexOffset == upload.IndexOffset && previous.Uv0Offset == upload.Uv0Offset;
                bool reuseMaterial = !changed && textured && previous.Color.Handle == texture.Handle &&
                    previous.Normal.Handle == normal.Handle && previous.Packed.Handle == upload.Packed.Handle;
                if (changed)
                {
                    vk.CmdBindPipeline(command, PipelineBindPoint.Graphics, pipeline);
                    if (pixel)
                    {
                        var probes = _probeBuffer!.Set;
                        vk.CmdBindDescriptorSets(command, PipelineBindPoint.Graphics, layout, 0, 1, &probes, 0, null);
                    }
                    boundPipeline = pipeline;
                    boundLayout = layout;
                }
                if (textured && !reuseMaterial)
                {
                    maps[0] = texture;
                    // Vulkan requires a valid binding even when the draw skips an optional map.
                    maps[1] = normal.Handle == 0 ? texture : normal;
                    maps[2] = upload.Packed;
                    vk.CmdBindDescriptorSets(command, PipelineBindPoint.Graphics, layout, pixel ? 1u : 0u, pixel ? 3u : 1u, maps, 0, null);
                }
                if (!reuseGeometry)
                {
                    buffers[0] = buffers[1] = upload.Geometry;
                    offsets[1] = upload.Uv0Offset;
                    vk.CmdBindVertexBuffers(command, 0, textured ? 2u : 1u, buffers, offsets);
                    vk.CmdBindIndexBuffer(command, upload.Geometry, upload.IndexOffset, IndexType.Uint32);
                }
                previous = upload;
                if (bindings != null)
                {
                    bindings.BindingTicks += Stopwatch.GetTimestamp() - start;
                    bindings.IndexedDraws++;
                    if (reuseGeometry) bindings.RepeatedGeometry++;
                    if (reuseMaterial) bindings.RepeatedMaterials++;
                }
                var color = probeColors != null && drawIndex < probeColors.Length ? probeColors[drawIndex] : draw.ColorLinear;
                var colorW = PackDrawFlags(pixel && fullScanMask?[drawIndex] == true, normal.Handle != 0,
                    pixel ? draw.BoxRimStrength : 0f);
                var uv = draw.TextureTransform;
                // A negative mask selects the camera cutaway in the pixel-lighting shader only.
                var fade = pixel && draw.UseCameraCutaway && snapshot.Cutaway.HasValue ? -1f - (upload.Masked ? draw.Fade : 0f) : draw.Fade;
                if (idPass && eligible && (maskOnly || visibility))
                {
                    // Coverage (including fade and cutaway) is evaluated exactly once in the ID pass.
                    if (maskOnly) color.X = _visibilityBases[drawIndex];
                    else fade = _visibilityBases[drawIndex];
                }
                var constants = new Constants(pixel ? draw.World : draw.World * snapshot.ViewProjection, new(color, colorW),
                    draw.Terrain.Frequency > 0 ? new(draw.Terrain.Payload, fade) : new(uv.Offset, uv.QuarterTurns, fade),
                    surface == null ? default : new(surface.AmbientOcclusion, surface.Roughness, surface.Metallic,
                        // Preserve the integer map selector. The fraction encodes 0..1 transmission.
                        (surface.Texture.HasValue ? 2 : 1) + .5f * surface.Transmission),
                    PackSky(surface?.Emissive ?? Vector3.Zero, draw.MinimumSkyVisibility, draw.SkyProbe,
                        pixel && textured && draw.Terrain.Frequency > 0));
                RenderPrimitive.ValidateMatrix(constants.Transform);
                vk.CmdPushConstants(command, layout, ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit, 0, (uint)sizeof(Constants), &constants);
                if (eligible) _maskQueries?.Begin(command);
                vk.CmdDrawIndexed(command, checked((uint)draw.Slot.IndexCount), 1, checked((uint)draw.Slot.FirstIndex), 0, pixel ? _vertexOffsets[drawIndex] : 0);
                if (eligible) _maskQueries?.End(command);
            }
            if (!maskOnly && end == count && weather is { } layer)
            {
                vk.CmdBindPipeline(command, PipelineBindPoint.Graphics, _precipitationPipeline);
                vk.CmdPushConstants(command, _layout, ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit,
                    0, (uint)sizeof(Constants), &layer);
                vk.CmdDraw(command, 3, 4, 0, 0);
            }
        }

        bool UsesPixelGi(int index) => pixelWords != null && (pixelMask == null || pixelMask[index]);

        VulkanMeshUpload ResolveMesh(RenderDrawRange draw)
        {
            if (owner.ValidateHandle(draw.Handle) != draw.Mesh || owner.BorrowUpload(draw.Handle) is not VulkanMeshUpload upload ||
                upload.Backend.Device.Handle != device.Handle || !ReferenceEquals(upload.Backend.Api, vk))
                throw new InvalidDataException("Mesh is not retained on this surface device.");
            return upload;
        }

        OpaqueMaterialDefinition? Material(RenderDrawRange draw) => resources.HasBaseColorTextures
            ? resources.Manifest.Resolve(draw.Material).Definition as OpaqueMaterialDefinition : null;

        DescriptorSet ResolveColor(OpaqueMaterialDefinition? material) =>
            material is { BaseColorTexture: { } key, Sampler: { } sampler } ? ResolveTexture(key, sampler) : default;

        DescriptorSet ResolveTexture(RenderAssetKey key, RenderTextureSampler sampler)
        {
            if (owner.BorrowTextureUpload(resources.Handle(key)) is not VulkanTextureUpload upload ||
                upload.Backend.Device.Handle != device.Handle || !ReferenceEquals(upload.Backend.Api, vk))
                throw new InvalidDataException("Texture is not retained on this surface device.");
            return upload.Descriptor(sampler);
        }
    }

    private ImageView View(Image image, Format format, ImageAspectFlags aspect)
    {
        var info = new ImageViewCreateInfo { SType = StructureType.ImageViewCreateInfo, Image = image, ViewType = ImageViewType.Type2D,
            Format = format, SubresourceRange = new(aspect, 0, 1, 0, 1) };
        Check(vk.CreateImageView(device, in info, null, out var view), "CreatePrimitiveView"); return view;
    }
    // Each 8x4 slice of sky-bounds.comp handles one triangle. Both the
    // regular and instrumented shader have four such slices per group.
    internal static (uint Columns, uint Rows) SkyDispatch(uint triangles)
    {
        const uint perGroup = 4, maxColumns = 32768;
        var groups = (triangles + perGroup - 1) / perGroup;
        return (Math.Min(groups, maxColumns), (groups + maxColumns - 1) / maxColumns);
    }

    private void BuildDirectionalDepth(CommandBuffer command, uint triangles, uint cascades, bool skyBounds, uint splitBlocks, VulkanTimestampQuery? timing)
    {
        EnsureLightListPipeline(SkyProfile == EnvironmentProfile.MaskSunUnified ? "directional-depth-unified.comp.spv" :
            SkyProfile.Resident() ? "directional-depth-resident.comp.spv" : "directional-depth.comp.spv", ref _directionalDepthPipeline);
        _probeBuffer!.ClearDepth(command);
        var set = _probeBuffer.Set;
        vk.CmdBindPipeline(command, PipelineBindPoint.Compute, _directionalDepthPipeline);
        vk.CmdBindDescriptorSets(command, PipelineBindPoint.Compute, _probeLayout, 0, 1, &set, 0, null);
        // Match directional-depth.comp: 32768 triangles per row, at most 64 rows under the CSR budget.
        // Skip only the rasterization dispatch. Clear, sky, GTAO and timestamps remain identical.
        if (SkyProfile != EnvironmentProfile.SunSkip)
            vk.CmdDispatch(command, Math.Min(triangles, 32768u), (triangles + 32767) / 32768, cascades);
        if (skyBounds)
        {
            // The direct pass has no light-list dispatch. Reuse its timestamp for the sky pass.
            timing?.Write(command, VulkanTimestampQuery.LightListEnd, PipelineStageFlags.ComputeShaderBit);
            EnsureLightListPipeline(CountSky && !SkyProfile.SunCounters() ? "sky-count.comp.spv" :
                SkyProfile == EnvironmentProfile.MaskSunUnified ? "sky-bounds-unified.comp.spv" :
                SkyProfile.Resident() ? "sky-bounds-resident.comp.spv" : "sky-bounds.comp.spv", ref _skyBoundsPipeline);
            vk.CmdBindPipeline(command, PipelineBindPoint.Compute, _skyBoundsPipeline);
            var (columns, rows) = SkyDispatch(triangles);
            vk.CmdDispatch(command, columns, rows, 5);
            if (splitBlocks != 0)
            {
                EnsureLightListPipeline(CountSky && !SkyProfile.SunCounters() ? "sky-split-count.comp.spv" : "sky-split.comp.spv", ref _skySplitPipeline);
                var ready = new MemoryBarrier { SType = StructureType.MemoryBarrier,
                    SrcAccessMask = AccessFlags.ShaderWriteBit, DstAccessMask = AccessFlags.ShaderReadBit | AccessFlags.ShaderWriteBit };
                vk.CmdPipelineBarrier(command, PipelineStageFlags.ComputeShaderBit, PipelineStageFlags.ComputeShaderBit,
                    0, 1, &ready, 0, null, 0, null);
                vk.CmdBindPipeline(command, PipelineBindPoint.Compute, _skySplitPipeline);
                vk.CmdDispatch(command, splitBlocks, 1, 1);
            }
        }
        var barrier = new MemoryBarrier { SType = StructureType.MemoryBarrier,
            SrcAccessMask = AccessFlags.ShaderWriteBit,
            DstAccessMask = AccessFlags.ShaderReadBit | (CountSky ? AccessFlags.ShaderWriteBit : 0) };
        vk.CmdPipelineBarrier(command, PipelineStageFlags.ComputeShaderBit, PipelineStageFlags.FragmentShaderBit,
            0, 1, &barrier, 0, null, 0, null);
    }

    private void BuildLightLists(CommandBuffer command, uint groups, uint compactGroups, VulkanTimestampQuery? splitTiming)
    {
        EnsureLightListPipeline("dda-light-lists.comp.spv", ref _lightListPipeline);
        if (compactGroups != 0)
            EnsureLightListPipeline("dda-light-compact.comp.spv", ref _lightCompactionPipeline);
        var set = _probeBuffer!.Set;
        vk.CmdBindPipeline(command, PipelineBindPoint.Compute, _lightListPipeline);
        vk.CmdBindDescriptorSets(command, PipelineBindPoint.Compute, _probeLayout, 0, 1, &set, 0, null);
        vk.CmdDispatch(command, groups, 1, 1);
        if (compactGroups != 0)
        {
            var masks = new MemoryBarrier { SType = StructureType.MemoryBarrier, SrcAccessMask = AccessFlags.ShaderWriteBit,
                DstAccessMask = AccessFlags.ShaderReadBit | AccessFlags.ShaderWriteBit };
            vk.CmdPipelineBarrier(command, PipelineStageFlags.ComputeShaderBit, PipelineStageFlags.ComputeShaderBit,
                0, 1, &masks, 0, null, 0, null);
            vk.CmdBindPipeline(command, PipelineBindPoint.Compute, _lightCompactionPipeline);
            vk.CmdDispatch(command, compactGroups, 1, 1);
        }
        splitTiming?.Write(command, VulkanTimestampQuery.LightListEnd, PipelineStageFlags.ComputeShaderBit);
        var visibility = new MemoryBarrier { SType = StructureType.MemoryBarrier,
            SrcAccessMask = AccessFlags.ShaderWriteBit, DstAccessMask = AccessFlags.ShaderReadBit };
        vk.CmdPipelineBarrier(command, PipelineStageFlags.ComputeShaderBit, PipelineStageFlags.FragmentShaderBit,
            0, 1, &visibility, 0, null, 0, null);
    }

    private void EnsureLightListPipeline(string shaderName, ref Pipeline pipeline)
    {
        if (pipeline.Handle != 0) return;
        var shader = Shader(shaderName);
        try
        {
            var name = stackalloc byte[5] { (byte)'m', (byte)'a', (byte)'i', (byte)'n', 0 };
            var info = new ComputePipelineCreateInfo
            {
                SType = StructureType.ComputePipelineCreateInfo, Layout = _probeLayout, BasePipelineIndex = -1,
                Stage = new() { SType = StructureType.PipelineShaderStageCreateInfo, Stage = ShaderStageFlags.ComputeBit,
                    Module = shader, PName = name }
            };
            fixed (Pipeline* output = &pipeline)
                Check(vk.CreateComputePipelines(device, default, 1, &info, null, output), "CreateDdaLightListPipeline");
        }
        finally { vk.DestroyShaderModule(device, shader, null); }
    }

    private ShaderModule Shader(string name)
    {
        using var stream = typeof(VulkanPrimitiveRenderer).Assembly.GetManifestResourceStream("TrueMoon.Aether.Runtime.Gpu.Vulkan.Shaders." + name)
            ?? throw new InvalidDataException("Missing embedded shader: " + name);
        var code = new byte[checked((int)stream.Length)]; stream.ReadExactly(code);
        fixed (byte* data = code)
        {
            var info = new ShaderModuleCreateInfo { SType = StructureType.ShaderModuleCreateInfo, CodeSize = (nuint)code.Length, PCode = (uint*)data };
            Check(vk.CreateShaderModule(device, in info, null, out var shader), "CreatePrimitiveShader"); return shader;
        }
    }
    public void Dispose()
    {
        _secondary?.Dispose(); _secondary = null;
        if (_shadowPipeline.Handle != 0) vk.DestroyPipeline(device, _shadowPipeline, null); _shadowPipeline = default;
        if (_shadowTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _shadowTexturedPipeline, null); _shadowTexturedPipeline = default;
        for (var index = 0; index < _shadowFramebuffers.Length; index++)
        {
            if (_shadowFramebuffers[index].Handle != 0) vk.DestroyFramebuffer(device, _shadowFramebuffers[index], null);
            _shadowFramebuffers[index] = default;
        }
        if (_shadowPass.Handle != 0) vk.DestroyRenderPass(device, _shadowPass, null); _shadowPass = default;
        if (_skySplitPipeline.Handle != 0) vk.DestroyPipeline(device, _skySplitPipeline, null); _skySplitPipeline = default;
        if (_skyBoundsPipeline.Handle != 0) vk.DestroyPipeline(device, _skyBoundsPipeline, null); _skyBoundsPipeline = default;
        if (_skyPipeline.Handle != 0) vk.DestroyPipeline(device, _skyPipeline, null); _skyPipeline = default;
        if (_skyTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _skyTexturedPipeline, null); _skyTexturedPipeline = default;
        if (_boundsSkyPipeline.Handle != 0) vk.DestroyPipeline(device, _boundsSkyPipeline, null); _boundsSkyPipeline = default;
        if (_boundsSkyTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _boundsSkyTexturedPipeline, null); _boundsSkyTexturedPipeline = default;
        if (_boundsPipeline.Handle != 0) vk.DestroyPipeline(device, _boundsPipeline, null); _boundsPipeline = default;
        if (_boundsTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _boundsTexturedPipeline, null); _boundsTexturedPipeline = default;
        if (_probeTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _probeTexturedPipeline, null); _probeTexturedPipeline = default;
        if (_compactTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _compactTexturedPipeline, null); _compactTexturedPipeline = default;
        if (_compactProbePipeline.Handle != 0) vk.DestroyPipeline(device, _compactProbePipeline, null); _compactProbePipeline = default;
        _maskQueries?.Dispose(); _maskQueries = null;
        if (_resolvePipelines != null)
        {
            foreach (var pipeline in _resolvePipelines)
                if (pipeline.Handle != 0) vk.DestroyPipeline(device, pipeline, null);
            _resolvePipelines = null;
        }
        if (_visibilityFramebuffer.Handle != 0) vk.DestroyFramebuffer(device, _visibilityFramebuffer, null);
        _visibilityFramebuffer = default;
        if (_visibilityPass.Handle != 0) vk.DestroyRenderPass(device, _visibilityPass, null);
        _visibilityPass = default;
        _visibility?.Dispose(); _visibility = null;
        if (_earlySkyPipelines != null)
        {
            foreach (var pipeline in _earlySkyPipelines)
                if (pipeline.Handle != 0) vk.DestroyPipeline(device, pipeline, null);
            _earlySkyPipelines = null;
        }
        if (_sunPipelines != null)
        {
            foreach (var pipeline in _sunPipelines)
                if (pipeline.Handle != 0) vk.DestroyPipeline(device, pipeline, null);
            _sunPipelines = null;
        }
        if (_lightListDiagnosticPipelines != null)
        {
            foreach (var pipeline in _lightListDiagnosticPipelines)
                if (pipeline.Handle != 0) vk.DestroyPipeline(device, pipeline, null);
            _lightListDiagnosticPipelines = null;
        }
        if (_lightListPipeline.Handle != 0) vk.DestroyPipeline(device, _lightListPipeline, null); _lightListPipeline = default;
        if (_directionalDepthPipeline.Handle != 0) vk.DestroyPipeline(device, _directionalDepthPipeline, null);
        if (_opaqueDepthPipeline.Handle != 0) vk.DestroyPipeline(device, _opaqueDepthPipeline, null);
        _opaqueDepthPipeline = default;
        if (_maskDepthPipeline.Handle != 0) vk.DestroyPipeline(device, _maskDepthPipeline, null);
        _maskDepthPipeline = default;
        _directionalDepthPipeline = default;
        if (_lightCompactionPipeline.Handle != 0) vk.DestroyPipeline(device, _lightCompactionPipeline, null); _lightCompactionPipeline = default;
        if (_probePipeline.Handle != 0) vk.DestroyPipeline(device, _probePipeline, null); _probePipeline = default;
        if (_probeTexturedLayout.Handle != 0) vk.DestroyPipelineLayout(device, _probeTexturedLayout, null); _probeTexturedLayout = default;
        if (_probeLayout.Handle != 0) vk.DestroyPipelineLayout(device, _probeLayout, null); _probeLayout = default;
        _probeBuffer?.Dispose(); _probeBuffer = null;
        ReleaseTexturedPipeline();
        if (_precipitationPipeline.Handle != 0) vk.DestroyPipeline(device, _precipitationPipeline, null);
        _precipitationPipeline = default;
        if (_overlayPipeline.Handle != 0) vk.DestroyPipeline(device, _overlayPipeline, null); _overlayPipeline = default;
        if (_pipeline.Handle != 0) vk.DestroyPipeline(device, _pipeline, null); _pipeline = default;
        if (_layout.Handle != 0) vk.DestroyPipelineLayout(device, _layout, null); _layout = default;
        if (_framebuffer.Handle != 0) vk.DestroyFramebuffer(device, _framebuffer, null); _framebuffer = default;
        if (_screenDepthPass.Handle != 0) vk.DestroyRenderPass(device, _screenDepthPass, null); _screenDepthPass = default;
        if (_screenColorPass.Handle != 0) vk.DestroyRenderPass(device, _screenColorPass, null); _screenColorPass = default;
        if (_pass.Handle != 0) vk.DestroyRenderPass(device, _pass, null); _pass = default;
        if (_depthView.Handle != 0) vk.DestroyImageView(device, _depthView, null); _depthView = default;
        if (_colorView.Handle != 0) vk.DestroyImageView(device, _colorView, null); _colorView = default;
        if (_depth.Handle != 0) vk.DestroyImage(device, _depth, null); _depth = default;
        if (_depthMemory.Handle != 0) vk.FreeMemory(device, _depthMemory, null); _depthMemory = default;
    }

    private void ReleaseTexturedPipeline()
    {
        if (_texturedPipeline.Handle != 0) vk.DestroyPipeline(device, _texturedPipeline, null); _texturedPipeline = default;
        if (_texturedLayout.Handle != 0) vk.DestroyPipelineLayout(device, _texturedLayout, null); _texturedLayout = default;
        if (_texturedSetLayout.Handle != 0) vk.DestroyDescriptorSetLayout(device, _texturedSetLayout, null); _texturedSetLayout = default;
    }
    private static void Check(Result result, string operation) { if (result != Result.Success) throw new IOException(operation + ": " + result); }
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Constants(Matrix4x4 Transform, Vector4 Color, Vector4 Uv = default,
        Vector4 Surface = default, Vector4 Emission = default);
}
