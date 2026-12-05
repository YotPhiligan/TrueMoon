#version 450

layout(location=0) in vec3 position;
layout(location=0) out vec3 worldPosition;
#ifdef AETHER_TEXTURED
layout(location=1) in vec2 uv0;
layout(location=1) out vec2 uv;
#endif
layout(std430, set=0, binding=0) readonly buffer TraceBuffer { uint words[]; } data;
layout(push_constant) uniform Scene { mat4 model; vec4 color; } scene;

vec4 readColumn(uint offset) {
    return uintBitsToFloat(uvec4(data.words[offset], data.words[offset + 1], data.words[offset + 2], data.words[offset + 3]));
}

void main() {
    uint config = data.words[11];
    mat4 viewProjection = mat4(readColumn(config), readColumn(config + 4), readColumn(config + 8), readColumn(config + 12));
    vec4 world = scene.model * vec4(position, 1);
    worldPosition = world.xyz;
    gl_Position = viewProjection * world;
#ifdef AETHER_TEXTURED
    uv = uv0;
#endif
}
