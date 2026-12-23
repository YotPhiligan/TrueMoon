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
layout(location=0) out vec2 ground;
layout(location=1) flat out vec3 layer;
void main() {
    // One screen triangle per stratum. Interpolate the actual Vulkan depth
    // of the horizontal plane so opaque geometry clips the effect.
    vec2 ndc = vec2((gl_VertexIndex << 1) & 2, gl_VertexIndex & 2) * 2.0 - 1.0;
    uint i = uint(gl_InstanceIndex);
    bool snow = w.settings.y > 0.0;
    uint period = snow ? 512u : 76u;
    uint time = w.tick + period * i / 4u;
    float phase = float(time % period) / float(period);
    float y = w.settings.z + 12.0 * (1.0 - phase);
    mat2 xz = mat2(w.vp[0].xy, w.vp[2].xy);
    ground = inverse(xz) * (ndc - w.vp[3].xy - y * w.vp[1].xy);
    vec4 clip = w.vp * vec4(ground.x, y, ground.y, 1);
    gl_Position = vec4(ndc, clip.z, 1);
    layer = vec3(y, phase, float(i + 4u * (time / period)));
}
