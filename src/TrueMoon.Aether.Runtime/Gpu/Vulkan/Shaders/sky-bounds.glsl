// The projection is constant along one of the five sky rays (Y rises by 3/4).
// Keep the horizontal axis when looking straight up. Use texel centres at n + 0.5.
vec2 skyProject(vec3 p, uint ray, uint side) {
    vec2 uv = p.xz;
    if (ray == 1u) uv.x = .75*p.x - p.y;
    if (ray == 2u) uv.x = .75*p.x + p.y;
    if (ray == 3u) uv.y = .75*p.z - p.y;
    if (ray == 4u) uv.y = .75*p.z + p.y;
    return uv * 16.0 + vec2(float(side) * .5);
}

uint skyAddress(uint layoutOffset, uint ray, uint side, uvec2 cell) {
    uint pitch = data.words[layoutOffset + 1u];
    return data.words[layoutOffset] * pitch * pitch +
        2u * ((ray * side + cell.y) * side + cell.x);
}

// Each 32-bit reference packs [height:3 | 2x1 coverage:8 | triangle:21].
// VulkanDdaGrid bounds the triangle count by the 2^21 CSR reference limit.
const uint skyMaskShift = 21u;
const uint skyIndexMask = (1u << skyMaskShift) - 1u;

// Use the same monotone key for maxY and the ray origin. Round absolute
// heights before subtracting the integral focus. Codes 0..6 end at the
// seven unit planes from focus-5 to focus+1. Code 7 has no upper bound.
// A strictly smaller key proves maxY < origin.y even at either clamp.
// High bits allow one unsigned comparison with the entire packed entry.
uint skyHeightKey(float y, float focusY) {
    return uint(clamp(ceil(y) - focusY + 5.0, 0.0, 7.0)) << 29u;
}

// Five independent 4x4-texel grids follow the five pairs of height maps.
uint skyTile(uint h, uint ray, uint side, uvec2 cell, uint capacity) {
    uint start = skyAddress(h,5u,side,uvec2(0));
    uint width = side / 4u;
    uvec2 tile = cell / 4u;
    return start + (capacity+1u) * ((ray*width + tile.y)*width + tile.x);
}

// The per-tile directory follows the unchanged base lists. Zero means no page.
uint skyDirectory(uint h, uint side, uint capacity) {
    return skyAddress(h,5u,side,uvec2(0)) + (capacity+1u)*5u*(side/4u)*(side/4u);
}

uint skyDirectoryEntry(uint h, uint side, uint tile, uint capacity) {
    return skyDirectory(h,side,capacity) + (tile-skyAddress(h,5u,side,uvec2(0)))/(capacity+1u);
}

// An untagged count is bounded by the 2^21 CSR budget. A tagged count
// addresses four contiguous (count + 96 entries) lists, in row-major order.
const uint splitTag = 0x80000000u;
const uint childWords = 97u;
const uint splitWords = 1u + 4u*childWords;
const uint splitInputLimit = 256u;
uint skySplitStart(uint h, uint side, uint capacity) {
    return skyDirectory(h,side,capacity) + 5u*(side/4u)*(side/4u) + data.words[h+23u]*(capacity+1u);
}

uint skyKey(float height) {
    uint bits = floatBitsToUint(height);
    return (bits & 0x80000000u) != 0u ? ~bits : bits ^ 0x80000000u;
}
