#version 450
#extension GL_GOOGLE_include_directive : require
#include "mesh-uv.glsl"
layout(location=0) in vec3 position;
layout(location=1) in vec2 uv0;
layout(location=0) out vec2 uv;
layout(push_constant) uniform Scene { mat4 transform; vec4 color; vec4 uvTransform; } scene;

void main() {
    // The unlit preview has no world matrix. Keep its top layer readable.
    if (scene.uvTransform.z < 0.0) {
        int layer = int(scene.uvTransform.x) >> 16;
        uv = (vec2(layer % 3, layer / 3) + position.xz) / 3.0;
    } else uv = instanceUv(uv0, scene.uvTransform);
    gl_Position = scene.transform * vec4(position, 1);
}
