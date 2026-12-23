# Vulkan surface shaders

The PlayerProbe `sky-counters` variants append 5 × 47 × 64 uints to
the depth buffer, cleared with the maps. Keep `sky-counters.glsl` and
`VulkanSkyCounters.Decode` in sync. The compute pass counts all insertions,
including excess entries. Fragment variants count sky paths and actual
triangle tests up to the first hit. Opaque draws force early depth tests
to avoid counting occluded layers due to atomic side effects. Draws with
discard for fades or cutaways keep late tests and mark their rays separately.
Use the normal variants for timings.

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

PlayerProbe builds separate `-sparse` and `-reads` sky fragment modules for
both mesh families, including ray-box and sun-packet combinations. Sparse
requires a zero split block budget. It keeps both 48-entry segments and
the exact fallback. The compute shader is shared with the unsplit control.

Only `-reads` uses fragment specialization constant 0. Keep it synchronized
with VulkanPrimitiveRenderer.SkyReadStage. Stages 1 through 3 expose the
list length, coverage count and vertex checksum through synthetic lighting.
Stage 4 scans every eligible triangle and returns exact visibility. Compare
render pass times in separate runs. No counter writes or extra GPU memory
are required for these stages. Pipeline caches belong to one profiling
session with a fixed stage.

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

In direct Forward, MeshRenderer.UseRayBounds opts a slot into conservative
boxes for pixel rays. VulkanDdaGrid.PackRayBoxes groups 12–32 consecutive
cell references from one slot. Bit 31 of a run's first reference tags an
absolute word address. Each box holds the original first triangle ID, the run
length and two XYZ corners. Boxes are rebuilt from current world triangles
on packing. If the reference budget has no spare room, lists remain exact.
Only the -bounds fragment variants accept tags. They project each box
along the ray onto the two triangle-test axes and skip a run on separation.
A box can never block light on its own. Compute rays, history and probe
lighting keep plain lists. Directional depth reads the full triangle array
at word offset words[7] in all cases.

Direct Forward with orthographic cascades and sky lighting can append five
512 x 512 pairs of height bounds to binding 3 (10 MiB per active frame slot).
The first 18 words of DirectionalShadowLayout keep their offsets. Word 18
contains the sky side or zero. Words 19 through 21 hold the rounded focus.
sky-bounds.comp processes every caster, including off-screen triangles,
after directional depth. Side rays leave x * 0.75 +/- y or z * 0.75 +/- y
constant. sky-bounds.glsl shares this projection with the fragment stage.
The maps cover 32 units per axis in projected space.

For any triangle touching the expanded texel, atomicMax stores its greatest
world Y in the upper channel. Only a triangle covering the entire expanded
texel can contribute its least Y to the lower channel. Both channels use
ordered float keys with zero for empty. A receiver strictly above the upper
bound sees open sky. One strictly below the lower bound is occluded. Near
a boundary or outside the map, the original triangle test remains decisive.
The skyline shortcut runs first. The 0.05 texel guard is for local coordinates
within 128 units of focus and absolute coordinates within 1024. Larger scenes,
history, indirect probes and profiles without maps keep the old traversal.
CompileShaders.ps1 builds the sky and bounds-sky variants with and without
textures. The older fragment programs remain available for the fallback.

Words 19–21 hold the shared sky origin. In direct Forward the CPU centers
the five linear projections on the midpoint of the world bounds of the draw
list after culling. It snaps to whole units (12 or 16 texels per axis) and
clamps to the existing local caster precision envelope. With no draw list or
no valid snapped placement, the original optical-axis focus remains in use.
Neither the two solar cascades nor the set of submitted casters moves with
this adjustment. Outside-map queries retain the exact grid traversal.

For exact sky visibility queries, word 22 holds the base number of
references per 4 x 4 tile, or zero to keep grid traversal. With 512 x 512
maps and a capacity of 48, the five lists require 5 * 128 * 128 * 49 words
(15.3125 MiB per active frame slot) after the height bounds in binding 3.
They use the existing clear and compute-to-fragment barrier. The first
invocation in each clipped tile appends one reference per triangle. The
first word counts all candidates even on overflow. Bits 0..20 contain the triangle ID within
the grid's 2^21 reference budget. Bits 21..28 indicate potential coverage
of horizontal pairs of texels with the same guard as the height bounds.
Bits 29..31 store the clamped key of the highest vertex. The split pass
copies the entire word. Apply the same nondecreasing ceil and saturation
to maxY and the ray origin, relative to the integer sky focus. A smaller
packed reference than the origin key proves the triangle lies strictly
below the ray. Ties require the normal vertex loads and exact test.
A saturated high key never rejects a candidate. The index, coverage mask
and height share a single uint across base, reserve and child lists.
Diagnostic field 46 counts height rejections after coverage. VertexLoads
is the remaining number of logical fetches of vertex triplets.

Word 23 holds the number of shared reserve pages, zero in sky-fixed.
For a nonzero pool, a directory of one uint per tile follows the base lists,
then 8192 pages of one owner and 48 references each (1.84375 MiB extra per
slot at 512²). The first 48 references keep their old addresses. For entries
49 through 96, compute invocations claim the same page via a bounded sequence
of atomic compare-and-swap operations. The stride is odd and the page count
is a power of two. Owners persist until the next clear. No thread spins on
another writer. Only entry 49 publishes the page address, consumed after
a compute barrier. Even an oversized tile may own a page.

Word 24 is the number of dense-tile blocks (zero in sky-unsplit). Each
block holds an owner and four 97-word children. Slots 97 through 256 are
staged in child storage by sky-bounds.comp. A compute barrier precedes
sky-split.comp. One workgroup reads all three segments for a complete tile
and bins references using the existing horizontal-pair mask. A reference
can occur once in each overlapping quadrant. Only after a workgroup barrier
does the group overwrite staging storage with the four 2 x 2 lists. It tags
the original count with bit 31 and the address of the first child. Ordinary
counts cannot set that bit under the CSR budget. The compute-to-fragment
barrier covers the entire build. SkyBoundsGpuMilliseconds includes both
dispatches and their transition.

Only uncertain height queries read the lists. Order is irrelevant for
any-hit rays. Each candidate uses the original triangle intersection test
and the same receiver offset. Outside the maps, for empty lists, a missing
required page, over 256 parent entries, an unallocated split for an oversized
parent, over 96 entries in the selected child or PlayerProbe’s sky-grid control,
the full grid is traversed. Incomplete lists never decide visibility.
The sky-dda control bypasses both the height maps and tile lists.

In direct Forward, the -sun variants share the grid traversal across the
eight samples of the first directional light when the shadow maps request
ray refinement. sun-packet.glsl projects the active disk onto XZ at each
Y layer. A conservative rectangle enumerates candidate cells. Projected
group and triangle bounds can only discard misses. Every remaining sample
uses the scalar triangleHit test with Z,X,Y shear and its own hit bit.
The rays have no finite endpoint inside the scene, so a hit anywhere ahead
can clear its bit even for a triangle referenced in several cells. Surviving
samples contribute in disk order. No new frame buffer storage is needed.

VulkanDdaSnapshotLighting.UseSunPacket requires the entire disk to share
positive Y as its dominant axis, a radius in (0, 0.14] radians, absolute
bounds within 1024 and extents at most 256. Other lights, low angles,
temporal history, larger scenes and profiles without cascades keep scalar
traversal. The sun suffix combines independently with bounds, sky and
textured variants. PlayerProbe can force scalar traversal with
`--profile-light=sun-dda` while keeping the cascades and sky maps.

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
