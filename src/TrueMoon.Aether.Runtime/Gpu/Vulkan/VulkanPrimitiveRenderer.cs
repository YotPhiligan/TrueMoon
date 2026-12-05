using System.Collections.Immutable;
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
    private Image _depth;
    private DeviceMemory _depthMemory;
    private ImageView _colorView, _depthView;
    private RenderPass _pass;
    private Framebuffer _framebuffer;
    private RenderPass _shadowPass;
    private readonly Framebuffer[] _shadowFramebuffers = new Framebuffer[2];
    private Pipeline _shadowPipeline, _shadowTexturedPipeline;
    private PipelineLayout _layout;
    private Pipeline _pipeline;
    private Pipeline _overlayPipeline;
    private DescriptorSetLayout _texturedSetLayout;
    private PipelineLayout _texturedLayout;
    private Pipeline _texturedPipeline;
    private VulkanProbeBuffer? _probeBuffer;
    private PipelineLayout _probeLayout, _probeTexturedLayout;
    private Pipeline _probePipeline, _probeTexturedPipeline, _lightListPipeline;
    private Pipeline _compactProbePipeline, _compactTexturedPipeline, _lightCompactionPipeline;
    private Pipeline[]? _lightListDiagnosticPipelines;
    internal bool MeshProfile { get; init; }

    internal void Initialize()
    {
        vk.GetPhysicalDeviceFormatProperties(physical, Format.D32Sfloat, out var format);
        if ((format.OptimalTilingFeatures & FormatFeatureFlags.DepthStencilAttachmentBit) == 0)
            throw new NotSupportedException("D32 depth attachment is unavailable.");
        var image = new ImageCreateInfo { SType = StructureType.ImageCreateInfo, ImageType = ImageType.Type2D, Format = Format.D32Sfloat,
            Extent = new((uint)width, (uint)height, 1), MipLevels = 1, ArrayLayers = 1, Samples = SampleCountFlags.Count1Bit,
            Tiling = ImageTiling.Optimal, Usage = ImageUsageFlags.DepthStencilAttachmentBit, SharingMode = SharingMode.Exclusive };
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

    private void CreatePass(bool history, out RenderPass renderPass)
    {
        var attachments = stackalloc AttachmentDescription[4];
        attachments[0] = new() { Format = Format.R8G8B8A8Unorm, Samples = SampleCountFlags.Count1Bit, LoadOp = AttachmentLoadOp.Clear,
            StoreOp = AttachmentStoreOp.Store, StencilLoadOp = AttachmentLoadOp.DontCare, StencilStoreOp = AttachmentStoreOp.DontCare,
            InitialLayout = ImageLayout.ColorAttachmentOptimal, FinalLayout = ImageLayout.ColorAttachmentOptimal };
        attachments[1] = new() { Format = Format.D32Sfloat, Samples = SampleCountFlags.Count1Bit, LoadOp = AttachmentLoadOp.Clear,
            StoreOp = AttachmentStoreOp.DontCare, StencilLoadOp = AttachmentLoadOp.DontCare, StencilStoreOp = AttachmentStoreOp.DontCare,
            InitialLayout = ImageLayout.Undefined, FinalLayout = ImageLayout.DepthStencilAttachmentOptimal };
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
        var pass = new RenderPassCreateInfo { SType = StructureType.RenderPassCreateInfo, AttachmentCount = history ? 4u : 2u, PAttachments = attachments,
            SubpassCount = 1, PSubpasses = &subpass, DependencyCount = history ? 2u : 1u, PDependencies = dependencies };
        Check(vk.CreateRenderPass(device, in pass, null, out renderPass), "CreatePrimitivePass");
    }

    private void CreateFramebuffer(RenderPass pass, ImageView history, ImageView receiver, out Framebuffer result)
    {
        var views = stackalloc ImageView[4] { _colorView, _depthView, history, receiver };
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
        var push = new PushConstantRange(ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit, 0, 80);
        var sets = stackalloc DescriptorSetLayout[2] { setLayout, second };
        var layout = new PipelineLayoutCreateInfo { SType = StructureType.PipelineLayoutCreateInfo, PushConstantRangeCount = 1, PPushConstantRanges = &push,
            SetLayoutCount = setLayout.Handle == 0 ? 0u : second.Handle == 0 ? 1u : 2u, PSetLayouts = sets };
        Check(vk.CreatePipelineLayout(device, in layout, null, out target), "CreatePrimitiveLayout");
    }

    private void CreatePipeline(string shader, bool vertexInput, bool textured, PipelineLayout layout, ref Pipeline target,
        RenderPass historyPass = default, string fragmentVariant = "")
    {
        ShaderModule vertex = default, fragment = default;
        try
        {
            var history = historyPass.Handle != 0;
            vertex = Shader(shader + ".vert.spv");
            fragment = Shader(shader + (history ? "-history" : fragmentVariant) + ".frag.spv");
            var name = stackalloc byte[5] { (byte)'m', (byte)'a', (byte)'i', (byte)'n', 0 };
            var stages = stackalloc PipelineShaderStageCreateInfo[2];
            stages[0] = new() { SType = StructureType.PipelineShaderStageCreateInfo, Stage = ShaderStageFlags.VertexBit, Module = vertex, PName = name };
            stages[1] = new() { SType = StructureType.PipelineShaderStageCreateInfo, Stage = ShaderStageFlags.FragmentBit, Module = fragment, PName = name };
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
            var colorBlends = stackalloc PipelineColorBlendAttachmentState[3] { colorBlend, colorBlend, colorBlend };
            var blend = new PipelineColorBlendStateCreateInfo { SType = StructureType.PipelineColorBlendStateCreateInfo,
                AttachmentCount = history ? 3u : 1u, PAttachments = colorBlends };
            var pipeline = new GraphicsPipelineCreateInfo { SType = StructureType.GraphicsPipelineCreateInfo, StageCount = 2, PStages = stages,
                PVertexInputState = &input, PInputAssemblyState = &assembly, PViewportState = &viewportState, PRasterizationState = &raster,
                PMultisampleState = &multisample, PDepthStencilState = &depth, PColorBlendState = &blend, Layout = layout,
                RenderPass = history ? historyPass : _pass, BasePipelineIndex = -1 };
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
            vk.CmdPushConstants(command, _layout, ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit, 0, 80, &constants);
            vk.CmdDraw(command, 36, 1, 0, 0);
        }
    }

    internal void DrawSnapshot(CommandBuffer command, RenderSnapshotData snapshot, RenderSnapshotResources resources,
        ImmutableArray<RenderPrimitive> overlay, VulkanProbeLightingData? lighting, VulkanTimestampQuery? timestamps = null,
        VulkanShadowHistory? shadowHistory = null)
    {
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
        if (reuseWord || diagnostic != DdaLightListDiagnostic.None)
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
        if (temporal && (pixelWords == null || pixelMask != null || !overlay.IsDefaultOrEmpty))
            throw new InvalidDataException("Shadow history requires the pixel lighting pass for every receiver.");
        if (pixelWords != null)
        {
            if (_probeBuffer == null)
            {
                _probeBuffer = new(vk, physical, device);
                _probeBuffer.Initialize();
                CreateLayout(_probeBuffer.Layout, out _probeLayout);
            }
            if (probePipeline.Handle == 0)
                CreatePipeline("mesh-gi", true, false, _probeLayout, ref probePipeline, fragmentVariant: fragmentVariant);
            _probeBuffer.Upload(pixelWords);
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
        for (var index = 0; index < snapshot.Draws.Length; index++)
        {
            var draw = snapshot.Draws[index];
            var mesh = ResolveMesh(draw);
            if (ResolveTexture(draw).Handle != 0)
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
        var clears = stackalloc ClearValue[4];
        clears[0].Color = new ClearColorValue(snapshot.ClearColorSrgb.X, snapshot.ClearColorSrgb.Y, snapshot.ClearColorSrgb.Z, 1);
        clears[1].DepthStencil = new ClearDepthStencilValue(1, 0);
        clears[2] = default;
        clears[3] = default;
        var begin = new RenderPassBeginInfo { SType = StructureType.RenderPassBeginInfo, RenderPass = temporal ? _shadowPass : _pass,
            Framebuffer = shadowHistory != null ? _shadowFramebuffers[shadowHistory.WriteIndex] : _framebuffer,
            RenderArea = new(default, new((uint)width, (uint)height)), ClearValueCount = temporal ? 4u : 2u, PClearValues = clears };
        timestamps?.Begin(command);
        var splitTiming = lighting?.SplitGpuTiming == true ? timestamps : null;
        if (lighting is { GpuLightGroups: > 0 })
            BuildLightLists(command, (uint)lighting.GpuLightGroups, (uint)lighting.CompactLightGroups, splitTiming);
        else
            splitTiming?.Write(command, VulkanTimestampQuery.LightListEnd, PipelineStageFlags.TopOfPipeBit);
        shadowHistory?.Prepare(command);
        // Use the same render-pass boundary in both benchmark modes without changing the shader barrier.
        splitTiming?.Write(command, VulkanTimestampQuery.RenderPassStart, PipelineStageFlags.BottomOfPipeBit);
        vk.CmdBeginRenderPass(command, in begin, SubpassContents.Inline);
        if (!cubes.IsEmpty) DrawCubes(command, _overlayPipeline, cubes);
        Pipeline boundPipeline = default;
        var buffers = stackalloc Silk.NET.Vulkan.Buffer[2];
        var offsets = stackalloc ulong[2];
        offsets[0] = 0;
        var drawIndex = 0;
        foreach (var draw in snapshot.Draws)
        {
            var upload = ResolveMesh(draw);
            var texture = ResolveTexture(draw);
            var textured = texture.Handle != 0;
            var pixel = UsesPixelGi(drawIndex);
            var pipeline = temporal ? (textured ? _shadowTexturedPipeline : _shadowPipeline) :
                pixel ? (textured ? probeTextured : probePipeline) : (textured ? _texturedPipeline : _pipeline);
            var layout = pixel ? (textured ? _probeTexturedLayout : _probeLayout) : (textured ? _texturedLayout : _layout);
            if (pipeline.Handle != boundPipeline.Handle)
            {
                vk.CmdBindPipeline(command, PipelineBindPoint.Graphics, pipeline);
                if (pixel)
                {
                    var probes = _probeBuffer!.Set;
                    vk.CmdBindDescriptorSets(command, PipelineBindPoint.Graphics, layout, 0, 1, &probes, 0, null);
                }
                boundPipeline = pipeline;
            }
            buffers[0] = upload.Geometry;
            if (textured)
            {
                buffers[1] = upload.Geometry;
                offsets[1] = upload.Uv0Offset;
                var descriptor = texture;
                vk.CmdBindDescriptorSets(command, PipelineBindPoint.Graphics, layout, pixel ? 1u : 0u, 1, &descriptor, 0, null);
            }
            vk.CmdBindVertexBuffers(command, 0, textured ? 2u : 1u, buffers, offsets);
            vk.CmdBindIndexBuffer(command, upload.Geometry, upload.IndexOffset, IndexType.Uint32);
            var color = probeColors != null && drawIndex < probeColors.Length ? probeColors[drawIndex] : draw.ColorLinear;
            // The opaque GI shader uses the spare color component as a draw-uniform lookup selector.
            var colorW = pixel && fullScanMask?[drawIndex] == true ? 0f : 1f;
            drawIndex++;
            var constants = new Constants(pixel ? draw.World : draw.World * snapshot.ViewProjection, new(color, colorW));
            RenderPrimitive.ValidateMatrix(constants.Transform);
            vk.CmdPushConstants(command, layout, ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit, 0, 80, &constants);
            vk.CmdDrawIndexed(command, checked((uint)draw.Slot.IndexCount), 1, checked((uint)draw.Slot.FirstIndex), 0, 0);
        }
        vk.CmdEndRenderPass(command);
        if (splitTiming != null)
            splitTiming.Write(command, VulkanTimestampQuery.RenderPassEnd, PipelineStageFlags.ColorAttachmentOutputBit);
        else
            timestamps?.End(command, PipelineStageFlags.ColorAttachmentOutputBit);

        bool UsesPixelGi(int index) => pixelWords != null && (pixelMask == null || pixelMask[index]);

        VulkanMeshUpload ResolveMesh(RenderDrawRange draw)
        {
            if (owner.ValidateHandle(draw.Handle) != draw.Mesh || owner.BorrowUpload(draw.Handle) is not VulkanMeshUpload upload ||
                upload.Backend.Device.Handle != device.Handle || !ReferenceEquals(upload.Backend.Api, vk))
                throw new InvalidDataException("Mesh is not retained on this surface device.");
            return upload;
        }

        DescriptorSet ResolveTexture(RenderDrawRange draw)
        {
            if (!resources.HasBaseColorTextures ||
                resources.Manifest.Resolve(draw.Material).Definition is not OpaqueUnlitMaterialDefinition
                    { BaseColorTexture: { } key, Sampler: { } sampler })
                return default;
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
        if (_shadowPipeline.Handle != 0) vk.DestroyPipeline(device, _shadowPipeline, null); _shadowPipeline = default;
        if (_shadowTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _shadowTexturedPipeline, null); _shadowTexturedPipeline = default;
        for (var index = 0; index < _shadowFramebuffers.Length; index++)
        {
            if (_shadowFramebuffers[index].Handle != 0) vk.DestroyFramebuffer(device, _shadowFramebuffers[index], null);
            _shadowFramebuffers[index] = default;
        }
        if (_shadowPass.Handle != 0) vk.DestroyRenderPass(device, _shadowPass, null); _shadowPass = default;
        if (_probeTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _probeTexturedPipeline, null); _probeTexturedPipeline = default;
        if (_compactTexturedPipeline.Handle != 0) vk.DestroyPipeline(device, _compactTexturedPipeline, null); _compactTexturedPipeline = default;
        if (_compactProbePipeline.Handle != 0) vk.DestroyPipeline(device, _compactProbePipeline, null); _compactProbePipeline = default;
        if (_lightListDiagnosticPipelines != null)
        {
            foreach (var pipeline in _lightListDiagnosticPipelines)
                if (pipeline.Handle != 0) vk.DestroyPipeline(device, pipeline, null);
            _lightListDiagnosticPipelines = null;
        }
        if (_lightListPipeline.Handle != 0) vk.DestroyPipeline(device, _lightListPipeline, null); _lightListPipeline = default;
        if (_lightCompactionPipeline.Handle != 0) vk.DestroyPipeline(device, _lightCompactionPipeline, null); _lightCompactionPipeline = default;
        if (_probePipeline.Handle != 0) vk.DestroyPipeline(device, _probePipeline, null); _probePipeline = default;
        if (_probeTexturedLayout.Handle != 0) vk.DestroyPipelineLayout(device, _probeTexturedLayout, null); _probeTexturedLayout = default;
        if (_probeLayout.Handle != 0) vk.DestroyPipelineLayout(device, _probeLayout, null); _probeLayout = default;
        _probeBuffer?.Dispose(); _probeBuffer = null;
        ReleaseTexturedPipeline();
        if (_overlayPipeline.Handle != 0) vk.DestroyPipeline(device, _overlayPipeline, null); _overlayPipeline = default;
        if (_pipeline.Handle != 0) vk.DestroyPipeline(device, _pipeline, null); _pipeline = default;
        if (_layout.Handle != 0) vk.DestroyPipelineLayout(device, _layout, null); _layout = default;
        if (_framebuffer.Handle != 0) vk.DestroyFramebuffer(device, _framebuffer, null); _framebuffer = default;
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
    private readonly record struct Constants(Matrix4x4 Transform, Vector4 Color);
}
