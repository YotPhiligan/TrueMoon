#if defined(AETHER_SKY_COUNTERS) || defined(AETHER_SUN_COUNTERS)
layout(std430, set=0, binding=3) buffer ShadowDepth { uint pixels[]; } depthMap;
#include "sky-counters.glsl"
#ifdef AETHER_SUN_COUNTERS
#include "sun-counters.glsl"
#endif
#else
layout(std430, set=0, binding=3) readonly buffer ShadowDepth { uint pixels[]; } depthMap;
#endif

// Zero is the clear value. Other keys reverse the ordering in directional-depth.comp.
float blocker(uint offset, int side, ivec2 tap) {
    uint bits = depthMap.pixels[offset+uint(tap.x+tap.y*side)];
    if (bits == 0u) return -1e30;
    return uintBitsToFloat((bits & 0x80000000u) != 0u ? bits ^ 0x80000000u : ~bits);
}

float filteredShadow(uint offset, int side, vec2 st, float z, vec2 slope, float pitch, float radius) {
    ivec2 center = ivec2(floor(st + 0.5));
    float bias = max(0.001, pitch*0.055);
    if (radius == 0.0)
        return float(blocker(offset,side,center) <= z + dot(slope,vec2(center)-st) + bias);
    // Compare each depth against the receiver plane at that texel, not against
    // a constant centre depth. Search a small area for the nearest occluder.
    float separation = 0.0;
    uint litTaps = 0u;
    for (int j=-1; j<=1; ++j)
    for (int i=-1; i<=1; ++i) {
        ivec2 tap = center + ivec2(i,j);
        float depth = blocker(offset,side,tap);
        float dz = dot(slope,vec2(tap)-st);
        separation = max(separation, depth - z - dz);
        // Keep the original receiver-plane comparison, including its rounding.
        litTaps = (litTaps << 1u) | uint(depth <= z + dz + bias);
    }
    // A clear 3x3 neighbourhood produces the minimum radius (span one).
    // No texel outside it can contribute, and all its weights would be lit.
    if (separation == 0.0) return 1.0;
    // Estimate penumbra in texels using the source half-angle and blocker distance.
    float r = clamp(separation*radius/pitch, 0.95, 3.0);
    // A one-texel kernel needs only the nine comparisons already made.
    // Reuse them in row order, including for a fully occluded footprint.
    if (r <= 1.0) {
        if (litTaps == 0u) return 0.0;
        if (litTaps == 0x1ffu) return 1.0;
        float light = 0.0, weight = 0.0;
        for (int j=-1; j<=1; ++j)
        for (int i=-1; i<=1; ++i) {
            vec2 delta = vec2(center + ivec2(i,j))-st;
            float w = clamp(r+0.5-length(delta),0.0,1.0);
            light += w * float((litTaps >> 8u) & 1u);
            weight += w;
            litTaps <<= 1u;
        }
        return light/max(weight,1e-6);
    }
    int span = int(ceil(r));
    float lit = 0.0, sum = 0.0;
    for (int j=-span; j<=span; ++j)
    for (int i=-span; i<=span; ++i) {
        ivec2 tap = center + ivec2(i,j);
        vec2 delta = vec2(tap)-st;
        float w = clamp(r+0.5-length(delta),0.0,1.0);
        lit += w * float(blocker(offset,side,tap) <= z + dot(slope,delta) + bias);
        sum += w;
    }
    return lit/max(sum,1e-6);
}

// Map-based cascade selection. The two levels overlap for a smooth change
// of pitch. Return a negative value when the caller must trace the source.
float directionalVisibility(uint h, vec3 position, vec3 normal, float radius) {
#ifdef AETHER_SUN_DIRECT
    return -1.0;
#endif
    mat3 basis = transpose(mat3(readVector(h+2),readVector(h+5),readVector(h+8)));
    vec3 p = basis * position, n = basis * normal;
#ifdef AETHER_SUN_COUNTERS
    if (forceSunRay()) { sunResult = sunForced; return -1.0; }
    sunResult = n.z < 0.08 ? sunGrazing : sunOutside;
#endif
    if (n.z < 0.08) return -1.0;
    int side = int(data.words[h+1]);
    uint levels = data.words[h];
    float mixWeight = 0.0, inner = 0.0;
    for (uint level=0u; level<levels; ++level) {
        vec3 grid = readVector(h+11+3*level);
        vec2 d = p.xy/grid.z - grid.xy;
        float edge = max(abs(d.x),abs(d.y)) / (float(side)*0.5);
        if (edge >= 0.98) continue;
        vec2 st = d + vec2(float(side)*0.5-0.5);
        float value = filteredShadow(level*uint(side*side),side,st,p.z,-grid.z*n.xy/n.z,grid.z,radius);
#ifdef AETHER_SUN_COUNTERS
        // Attribute a blend to the final level. The inner tap alone answers only inside .85.
        if (level+1u == levels || edge <= 0.85) sunResult = level == 0u ? sunInner : sunOuter;
#endif
        if (level+1u == levels) return mix(value,inner,mixWeight);
        if (edge <= 0.85) return value;
        mixWeight = 1.0 - smoothstep(0.85,0.98,edge);
        inner = value;
    }
    return -1.0;
}
