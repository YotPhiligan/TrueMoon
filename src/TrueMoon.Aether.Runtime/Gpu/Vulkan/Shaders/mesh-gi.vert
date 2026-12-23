#version 450
#extension GL_GOOGLE_include_directive : require
#include "mesh-uv.glsl"

layout(location=0) in vec3 position;
layout(location=0) out vec3 worldPosition;
#ifdef AETHER_TEXTURED
layout(location=1) in vec2 uv0;
layout(location=1) out vec2 uv;
layout(location=2) out vec3 vertexTint;
#endif
layout(std430, set=0, binding=0) readonly buffer TraceBuffer { uint words[]; } data;
layout(push_constant) uniform Scene { mat4 model; vec4 color; vec4 uvTransform; } scene;

vec4 readColumn(uint offset) {
    return uintBitsToFloat(uvec4(data.words[offset], data.words[offset + 1], data.words[offset + 2], data.words[offset + 3]));
}

void main() {
    uint config = data.words[11];
    mat4 viewProjection = mat4(readColumn(config), readColumn(config + 4), readColumn(config + 8), readColumn(config + 12));
    vec3 local = position;
#ifdef AETHER_TEXTURED
    vertexTint = vec3(1);
#endif
    uint offset = uint(gl_InstanceIndex);
    uint header = offset == 0u ? 0u : data.words[offset];
    uint vertex = uint(gl_VertexIndex);
    if ((header & 0x80000000u) != 0u) {
        uint stride = (header >> 16) & 32767u;
        if (vertex % stride >= stride - (header & 65535u)) {
            float scale = uintBitsToFloat(data.words[offset + 1u]);
            uint p = data.words[offset + 2u + vertex / stride];
            vec3 pivot = (vec3(p & 1023u, (p >> 10) & 4095u, p >> 22) - vec3(512,2048,512))
                * vec3(.01,.005,.01);
            local = local * scale + pivot * (1.0 - scale);
        }
    } else if (vertex < header) {
        uint word = data.words[offset + 1u + uint(gl_VertexIndex)];
        local.y += float(int(word) >> 24) / 1024.0;
#ifdef AETHER_TEXTURED
        vertexTint = vec3(uvec3(word,word >> 8,word >> 16) & 255u) / 128.0;
#endif
    }
    vec4 world = scene.model * vec4(local, 1);
    worldPosition = world.xyz;
    gl_Position = viewProjection * world;
#ifdef AETHER_TEXTURED
    uv = scene.uvTransform.z < 0.0 ? position.xz : instanceUv(uv0, scene.uvTransform);
#endif
}
