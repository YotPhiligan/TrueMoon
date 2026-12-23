#version 450
layout(push_constant) uniform Weather {
    mat4 vp;
    vec2 resolution;
    uint tick;
    uint seed;
    vec4 extent;
    vec4 shelter;
    vec4 settings;
} w;
layout(early_fragment_tests) in;
layout(location=0) in vec2 ground;
layout(location=1) flat in vec3 layer;
layout(location=0) out vec4 result;

uint hash(uvec2 p) {
    uint h = p.x * 1597334677u ^ p.y * 3812015801u ^ uint(layer.z) * 2246822519u ^ w.seed;
    h ^= h >> 16;
    h *= 0x7feb352du;
    h ^= h >> 15;
    h *= 0x846ca68bu;
    return h ^ (h >> 16);
}

void main() {
    bool snow = w.settings.y > 0.0;
    float width = abs(w.settings.y);
    vec2 wind = unpackHalf2x16(floatBitsToUint(w.settings.w));
    // Keep cells fixed in the world. The viewport samples the pattern again
    // as the camera rotates, without sliding an image across the HUD.
    vec2 drift = snow ? vec2(0.35, 0.18) * sin(13.0 * layer.y + mod(layer.z, 4.0)) : vec2(0);
    drift += wind * (w.settings.z + 6.0 - layer.x);
    const float pitch = 1.53;
    vec2 grid = (ground - drift) / pitch;
    uint h = hash(uvec2(ivec2(floor(grid))));
    vec2 noise = vec2(h & 1023u, (h >> 10) & 1023u) / 1023.0;
    vec2 delta = (fract(grid) - mix(vec2(0.19), vec2(0.81), noise)) * pitch;
    if (max(abs(delta.x), abs(delta.y)) > (snow ? 0.10 * width : 0.28)) discard;

    vec2 center = ground - delta;
    vec2 d = abs(center - w.extent.xy);
    float radial = max(d.x, d.y);
    if (radial >= w.extent.z || radial < w.extent.w) discard;
    if (layer.x < w.settings.x && all(greaterThanEqual(center, w.shelter.xy)) &&
        all(lessThan(center, w.shelter.zw))) discard;

    vec2 pixel = (w.vp[0].xy * delta.x + w.vp[2].xy * delta.y) * w.resolution * 0.5;
    float scale = length(w.vp[1].xy * w.resolution) * 0.5;
    float size = float(h >> 20) / 4095.0;
    float alpha;
    if (snow) {
        float r = clamp(scale * width * (0.021 + 0.022 * size), 1.2, 5.0);
        alpha = 1.0 - smoothstep(r * 0.69, r + 0.40, length(pixel));
    } else {
        vec2 projected = (w.vp[1].xy - wind.x * w.vp[0].xy - wind.y * w.vp[2].xy) * w.resolution;
        vec2 axis = normalize(projected + vec2(1e-8));
        float halfLength = clamp(length(projected) * 0.5 * (0.105 + 0.045 * size), 4.0, 20.0);
        float lateral = abs(dot(pixel, vec2(axis.y, -axis.x)));
        alpha = (1.0 - smoothstep(0.52, 1.04, lateral / width)) *
            (1.0 - smoothstep(0.70, 1.0, abs(dot(pixel, axis)) / halfLength));
    }
    alpha *= smoothstep(0.0, 0.06, min(layer.y, 1.0-layer.y));
    if (alpha < 0.004) discard;
    result = snow ? vec4(0.94, 0.97, 1.0, 0.94 * alpha) : vec4(0.71, 0.84, 0.98, 0.94 * alpha);
}
