# Vulkan surface shaders

`cube.vert` emits a unit cube (36 triangle vertices, no vertex buffer), centered at
world (0,1,0) by `PrimitiveScene.CreateTransform`. The camera uses a right-handed
world, +Y up, -Z forward, Vulkan depth [0,1]. The CPU row-vector matrix is uploaded
as the equivalent column-major GLSL matrix. The projection flips Y for top-left
stored image coordinates. The shared target remains opaque RGBA8 stored-sRGB.

The simple material is RGB times a fixed face intensity; it is not a PBR or
linear-light pipeline. Front faces are submitted before the darker back faces,
so the native proof's center-color assertion also detects missing depth testing.
Push constants contain one mat4 and vec4 (80 bytes, vertex and fragment stages).

`mesh.vert` consumes packed position float3 vertices and UInt32 indices from the
surface resource backend. Its push matrix is world * viewProjection. `mesh.frag`
encodes the already linear material-times-instance tint to sRGB exactly once;
the shared attachment is RGBA8 UNORM, not an automatic sRGB target. The opaque
profile uses depth Less/write, no blending and no culling. It does not alter the
legacy primitive pipeline above.

`dda-rays.comp` traces finite world-space rays against triangles in a unit-cell
grid. `VulkanDdaGrid` packs its cell offsets, triangle IDs, geometry, rays and
results into one storage buffer. The standalone compute probe compares the GPU
results with the CPU BVH on all 37 control rays.
[Probe and results](../../../../docs/engine/HISTORY.md#arch1f8-vulkan-dda-2026-12-03).

The probe mode uses the same traversal to find a surface and test its visibility
to a point light. It integrates one Lambertian bounce into linear RGB irradiance
for six axis normals at each probe. `dda-probe-workgroup.comp.spv` compiles the
same source with `AETHER_PROBE_WORKGROUP` for one 64-invocation group per probe.
Lanes split the direction indices and reduce their six sums in shared memory.
The original serial loop in `dda-rays.comp.spv` remains available for comparison.
[Two-room probe check](../../../../docs/engine/HISTORY.md#arch1f8-one-bounce-2026-12-03).

`mesh-gi.vert` reads the view-projection matrix from the frame's probe buffer
and interpolates world position across the triangle. `mesh-gi.frag` derives a
geometric normal, visits either the full probe array or the receiver cell's
probe mask, rejects occluded probes with finite segments through
`dda-grid.glsl`, and blends the visible six-axis irradiance in linear RGB
before the final sRGB encode. The same shaders build a textured variant
with `AETHER_TEXTURED`. The draw's push constants still occupy 80 bytes.
In the opaque GI shaders, `color.w` selects the lookup for the whole draw.
Zero requests a full scan. One uses the cell table when the frame provides it.
Each Vulkan slot owns and reuses its probe buffer after the previous fence.
The mask includes every probe whose support AABB intersects the cell.
The pixel's exact distance and visibility determine its contribution.

For scene lighting, the frame packs up to eight point lights with a shadow
radius for each light. A zero radius uses one finite segment to the center.
A positive radius uses eight fixed samples on a receiver-facing disk. The
fraction of unoccluded segments scales the Lambertian contribution evaluated
at the center with inverse-square falloff. The shader adds direct and probe
lighting in linear RGB before encoding to sRGB. Probe updates use center
visibility and a separate ray budget.
[Soft shadow results](../../../../docs/engine/HISTORY.md#arch1f8-dda-soft-shadows-2026-12-03).

The direct-light benchmark accepts up to 128 lights. `dda-light-lists.comp`
dispatches one workgroup per light and writes its bit into conservative screen
tiles of 16×16 pixels. Each tile uses one 32-bit mask word per group of up to
32 lights. The cluster profile subdivides each tile into 32 uniform
projected depth slices. A compute-to-fragment memory barrier makes the written
masks available to the draws. The fragment shader keeps the Forward radius test,
DDA visibility and light accumulation order. The GPU draw timestamp includes
list building in both GPU list profiles.
[Vulkan synchronization examples](https://docs.vulkan.org/guide/latest/synchronization_examples.html) ·
[Tales 26 GPU Forward+ results](../../../../docs/engine/HISTORY.md#arch1f8-tales26-gpu-forward-plus-2026-12-04).

`dda-light-compact.comp` consumes the masks in a second compute dispatch.
It appends ascending light indices to a shared array, four indices per word,
and records an offset and count per tile. The compact fragment variant reads
the indices and shares the radius test and direct light evaluation with Forward.
GPU list-build timing includes both dispatches and the dependency between them.
The diagnostic fragment variants keep each format's candidate loop.
`AETHER_LIGHT_LIST_READ_ONLY` encodes an ordered index checksum in RGB.
`AETHER_DIRECT_NO_DDA` evaluates direct light with visibility fixed at one.
`AETHER_COMPACT_WORD_REUSE` loads the packed word at the first index of each
group of four, then extracts bytes from that local value.

The optional `AETHER_SHADOW_HISTORY` variants use two disk samples per light
and an eight-frame rolling window. Four uints pack a 16-bit visibility mask
for each of the eight lights. A second integer attachment records depth,
normal and per-light age. Both pairs belong to the shared surface device.
The shader projects the current surface into the prior frame and validates
its depth and normal before reading masks. It rejects a light's mask when
the segment to the light center meets a changed occluder bound expanded by
the light radius.
The optional four-ray seed evaluates the previous disk pair again on the
current geometry and places it before the current pair in the history mask.
The mixed-visibility reset mode adds that pair only when exactly one ray
in the current pair reaches the light. The decision is per pixel and light.
The penumbra reset mode also adds the pair when the reprojected mask passes
the receiver tests and contains both lit and blocked samples before a local
reset. The mask selects the sample count, and the new mask uses fresh rays.
During a local reset the optional neighbor check searches successive square
rings around the reprojected pixel. Radii one through five cover 8, 24, 48,
80, and 120 neighbors, respectively. A neighbor must match the receiver normal
and plane. Its mask only selects the ray count.
An independent option adds the pair when reprojection rejects the receiver.
It covers an out-of-bounds pixel, a normal or depth mismatch, and a missing
prior surface. A frame-wide history reset uses the selected reset mode.
Valid history receives one pair per frame. The camera-motion experiment
also retraces the preceding pair when the current pair disagrees or the
reprojected mask contains both lit and blocked samples. The retraced pair
replaces its slot in the rolling window.

When a range moves within the same grid extent, the CPU replaces its exact
triangles in place and edits the cell lists where their membership changes.
Each list keeps the original triangle order. The packed offsets are adjusted
when a list changes length. Both shaders still receive the complete packed
geometry for the current snapshot.

The checked-in `.spv` files are embedded in TrueMoon.Aether.Runtime. Build, pack and
publish require no shader compiler or new runtime dependency. After editing GLSL,
compile and validate all modules from `src`:

```powershell
./TrueMoon.Aether.Runtime/Gpu/Vulkan/Shaders/CompileShaders.ps1 `
  -GlslangValidator (Resolve-Path TestResults/VulkanInterop/tools/shaders-1.4.363.0/Bin/glslangValidator.exe) `
  -SpirvValidator (Resolve-Path TestResults/VulkanInterop/tools/shaders-1.4.363.0/Bin/spirv-val.exe)
```

Alternatively pass the tools from a local Vulkan SDK; target environment is
Vulkan1.1. Source and SPIR-V fingerprints are included in RunProbe.ps1 evidence.
Native rules: [attachment layouts](https://docs.vulkan.org/refpages/latest/refpages/source/VkAttachmentDescription.html),
[push constants](https://docs.vulkan.org/refpages/latest/refpages/source/vkCmdPushConstants.html),
[image barriers / external queue ownership](https://docs.vulkan.org/refpages/latest/refpages/source/VkImageMemoryBarrier.html).
