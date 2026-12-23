#version 450
#extension GL_GOOGLE_include_directive : require
layout(push_constant) uniform Scene { mat4 transform; vec4 color; vec4 uvTransform; } scene;
layout(location=0) out vec4 outputColor;
#include "mesh-fade.glsl"
void main() {
    applyMeshFade(scene.uvTransform.w);
    vec3 linear = clamp(scene.color.rgb,0,1);
    vec3 encoded = mix(1.055*pow(linear,vec3(1.0/2.4))-0.055,12.92*linear,lessThanEqual(linear,vec3(0.0031308)));
    outputColor = vec4(encoded,1);
}
