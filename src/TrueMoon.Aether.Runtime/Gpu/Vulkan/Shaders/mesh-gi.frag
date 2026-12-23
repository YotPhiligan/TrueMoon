#version 450
#extension GL_GOOGLE_include_directive : require


#ifdef AETHER_SKY_EARLY
// For opaque draws only. Discarding cutaways must not update depth early.
layout(early_fragment_tests) in;
#endif
layout(location=0) in vec3 worldPosition;
#ifdef AETHER_VISIBILITY_WRITE
layout(location=0) out uint outputId;
#else
layout(location=0) out vec4 outputColor;
#endif
#ifdef AETHER_VISIBILITY_RESOLVE
layout(set=0, binding=1) uniform usampler2D visibleTriangle;
#endif
layout(std430, set=0, binding=0) readonly buffer TraceBuffer { uint words[]; } data;
#ifdef AETHER_RESIDENT
#include "resident.glsl"
#endif
#ifdef AETHER_SHADOW_HISTORY
layout(set=0, binding=1) uniform usampler2D previousShadows;
layout(set=0, binding=2) uniform usampler2D previousReceiver;
layout(location=1) out uvec4 outputShadows;
layout(location=2) out uvec4 outputReceiver;
#endif
layout(push_constant) uniform Scene { mat4 model; vec4 color; vec4 uvTransform; vec4 surface; vec4 emission; } scene;
#ifdef AETHER_TEXTURED
layout(location=1) in vec2 uv;
layout(location=2) in vec3 vertexTint;
layout(set=1, binding=0) uniform sampler2D baseColor;
layout(set=2, binding=0) uniform sampler2D normalMap;
layout(set=3, binding=0) uniform sampler2D surfaceMap;
#include "terrain.glsl"

// Reconstruct the triangle's UV frame in world space, including mirrored islands.
// Called in uniform control flow before any per-pixel visibility branches.
vec3 surfaceNormal(vec3 n) {
    if (mod(scene.color.w, 4.0) < 2.0) return n;
    vec3 dx = dFdx(worldPosition), dy = dFdy(worldPosition);
    vec2 du = dFdx(uv), dv = dFdy(uv);
    vec3 texel = texture(normalMap, uv).rgb;
    float det = du.x * dv.y - du.y * dv.x;
    vec3 tangent = (dx * dv.y - dy * du.y) * sign(det);
    vec3 bitangent = (dy * du.x - dx * dv.x) * sign(det);
    tangent -= n * dot(tangent, n);
    if (abs(det) < 1e-12 || dot(tangent,tangent) < 1e-20) return n;
    tangent = normalize(tangent);
    vec3 b = cross(n, tangent);
    b *= sign(dot(b, bitangent));
    vec3 local = max((texel * 255.0 - 128.0) / 127.0, vec3(-1));
    if (local.z <= 0.0) return n;
    return normalize(mat3(tangent, b, n) * local);
}
#endif

#include "dda-grid.glsl"
#include "directional-shadow.glsl"

const uint probeWords = 21;
const uint probeConfigWords = 35;
const uint lightWords = 8;
const uint neighborhoodHeaderWords = 8;
const float rayBias = 0.002;
const float inversePi = 0.3183098861837907;
// Paired, stratified disk samples. The pattern is fixed in world space over time.
const vec2 diskSamples[8] = vec2[8](
    vec2(0.3535534, 0), vec2(-0.3535534, 0),
    vec2(-0.4515444, 0.4136516), vec2(0.4515444, -0.4136516),
    vec2(0.0691161, -0.7875424), vec2(-0.0691161, 0.7875424),
    vec2(0.5691424, 0.7423455), vec2(-0.5691424, -0.7423455));
#ifdef AETHER_SHADOW_HISTORY
// Each frame traces one antipodal pair. A complete window covers the disk once.
const vec2 diskPairs[8] = vec2[8](
    vec2(-0.0567519, -0.7478497), vec2(0.0620488, 0.2421775),
    vec2(-0.9013251, -0.0106324), vec2(0.5515818, -0.0908707),
    vec2(0.7216195, -0.6455736), vec2(-0.4086082, 0.520134),
    vec2(0.6047449, 0.5672598), vec2(-0.3625899, -0.2367035));
#endif

void accumulateProbe(uint offset, vec3 position, vec3 origin, vec3 normal, vec3 normalWeights,
        float radius, inout vec3 result, inout float weightSum) {
    vec3 probePosition = readVector(offset);
    float distanceSquared = dot(probePosition - position, probePosition - position);
    if (distanceSquared >= radius * radius) return;
    vec3 segment = probePosition - origin;
    float lengthToProbe = length(segment);
    if (lengthToProbe > 0.0 && traceRay(origin, segment / lengthToProbe, 0.0, lengthToProbe, true).index != noTriangle)
        return;
    float support = 1.0 - sqrt(distanceSquared) / radius;
    float weight = support * support / max(0.0001, distanceSquared);
    vec3 x = readVector(offset + (normal.x < 0.0 ? 6u : 3u));
    vec3 y = readVector(offset + (normal.y < 0.0 ? 12u : 9u));
    vec3 z = readVector(offset + (normal.z < 0.0 ? 18u : 15u));
    result += (x * normalWeights.x + y * normalWeights.y + z * normalWeights.z) * weight;
    weightSum += weight;
}

vec3 receiverNormal(uint config, vec3 position, vec3 geometricNormal) {
    float normalLengthSquared = dot(geometricNormal, geometricNormal);
    if (normalLengthSquared <= 0.0) return vec3(0);
    vec3 viewer = readVector(config + 16);
    if (data.words[config + 19] != 0u) viewer -= position;
    vec3 normal = geometricNormal * inversesqrt(normalLengthSquared);
    return dot(normal, viewer) < 0.0 ? -normal : normal;
}

bool visibleLightSample(vec3 origin, vec3 target) {
    vec3 segment = target - origin;
    float distance = length(segment);
    return distance > 0.0 && traceRay(origin, segment / distance, 0.0, distance, true).index == noTriangle;
}

mat2x3 diskFrame(vec3 axis) {
    // Orthonormal frame for a disk perpendicular to the direction to the light.
    float side = axis.y < 0.0 ? -1.0 : 1.0;
    float scale = 1.0 / (1.0 + abs(axis.y));
    vec3 tangent = vec3(1.0 - axis.x * axis.x * scale, -side * axis.x, -axis.x * axis.z * scale);
    return mat2x3(tangent, cross(axis, tangent));
}

#ifndef AETHER_SHADOW_HISTORY
float diskVisibility(vec3 origin, vec3 center, vec3 axis, float radius) {
    mat2x3 basis = diskFrame(axis);
    float visible = 0.0;
    for (int sampleIndex = 0; sampleIndex < diskSamples.length(); ++sampleIndex) {
        vec2 sampleOffset = diskSamples[sampleIndex] * radius;
        vec3 target = center + basis[0] * sampleOffset.x + basis[1] * sampleOffset.y;
        visible += visibleLightSample(origin, target) ? 1.0 : 0.0;
    }
    return visible / float(diskSamples.length());
}
#endif

#ifdef AETHER_SHADOW_HISTORY
mat4 readMatrix(uint offset) {
    mat4 matrix;
    for (uint column = 0u; column < 4u; ++column) {
        uint word = offset + 4u * column;
        matrix[column] = uintBitsToFloat(uvec4(data.words[word], data.words[word+1], data.words[word+2], data.words[word+3]));
    }
    return matrix;
}

bool receiverPlaneMatches(uint offset, ivec2 pixel, ivec2 extent, float depth, vec3 position, vec3 normal) {
    // Compare along the normal so neighboring samples can lie on a sloping plane.
    vec2 ndc = (vec2(pixel) + 0.5) * 2.0 / vec2(extent) - 1.0;
    vec4 prior = readMatrix(offset + 16u) * vec4(ndc, depth, 1.0);
    return prior.w != 0.0 && abs(dot(prior.xyz / prior.w - position, normal)) <= 0.025;
}

uint reproject(uint offset, bool movingCamera, vec3 position, vec3 normal, out ivec2 pixel, out uint ages) {
    ages = 0u;
    ivec2 extent = textureSize(previousReceiver, 0);
    pixel = ivec2(gl_FragCoord.xy);
    float depth = gl_FragCoord.z;
    if (movingCamera) {
        vec4 clip = readMatrix(offset) * vec4(position, 1.0);
        if (clip.w <= 0.0) return 3u;
        vec3 ndc = clip.xyz / clip.w;
        if (abs(ndc.x) >= 1.0 || abs(ndc.y) >= 1.0 || ndc.z < 0.0 || ndc.z > 1.0) return 3u;
        pixel = ivec2((ndc.xy * 0.5 + 0.5) * vec2(extent));
        if (any(greaterThanEqual(pixel, extent))) return 3u;
        depth = ndc.z;
    }
    uvec4 receiver = texelFetch(previousReceiver, pixel, 0);
    if (receiver.w == 0u) return 6u;
    if (dot(unpackSnorm4x8(receiver.y).xyz, normal) < 0.98) return 4u;
    float storedDepth = uintBitsToFloat(receiver.x);
    if (abs(storedDepth - depth) > 0.000001 && !receiverPlaneMatches(offset, pixel, extent, storedDepth, position, normal))
        return 5u;
    ages = receiver.z;
    return 2u;
}

bool maskHasPenumbra(uint bits, uint age) {
    return bits != 0u && bits < (1u << (age * 2u)) - 1u;
}

bool neighborsHadPenumbra(uint offset, ivec2 pixel, vec3 position, vec3 normal, uint light, uint radius) {
    // Visit the inner ring before searching the outer ring.
    const ivec2 neighbors[120] = ivec2[120](
        ivec2(-1, 0), ivec2(1, 0), ivec2(0, -1), ivec2(0, 1),
        ivec2(-1, -1), ivec2(1, -1), ivec2(-1, 1), ivec2(1, 1),
        ivec2(-2, 0), ivec2(2, 0), ivec2(0, -2), ivec2(0, 2),
        ivec2(-2, -1), ivec2(2, -1), ivec2(-2, 1), ivec2(2, 1),
        ivec2(-1, -2), ivec2(1, -2), ivec2(-1, 2), ivec2(1, 2),
        ivec2(-2, -2), ivec2(2, -2), ivec2(-2, 2), ivec2(2, 2),
        ivec2(-3, 0), ivec2(3, 0), ivec2(0, -3), ivec2(0, 3),
        ivec2(-3, -1), ivec2(3, -1), ivec2(-3, 1), ivec2(3, 1),
        ivec2(-1, -3), ivec2(1, -3), ivec2(-1, 3), ivec2(1, 3),
        ivec2(-3, -2), ivec2(3, -2), ivec2(-3, 2), ivec2(3, 2),
        ivec2(-2, -3), ivec2(2, -3), ivec2(-2, 3), ivec2(2, 3),
        ivec2(-3, -3), ivec2(3, -3), ivec2(-3, 3), ivec2(3, 3),
        ivec2(-4, 0), ivec2(4, 0), ivec2(0, -4), ivec2(0, 4),
        ivec2(-4, -1), ivec2(4, -1), ivec2(-4, 1), ivec2(4, 1),
        ivec2(-1, -4), ivec2(1, -4), ivec2(-1, 4), ivec2(1, 4),
        ivec2(-4, -2), ivec2(4, -2), ivec2(-4, 2), ivec2(4, 2),
        ivec2(-2, -4), ivec2(2, -4), ivec2(-2, 4), ivec2(2, 4),
        ivec2(-4, -3), ivec2(4, -3), ivec2(-4, 3), ivec2(4, 3),
        ivec2(-3, -4), ivec2(3, -4), ivec2(-3, 4), ivec2(3, 4),
        ivec2(-4, -4), ivec2(4, -4), ivec2(-4, 4), ivec2(4, 4),
        ivec2(-5, 0), ivec2(5, 0), ivec2(0, -5), ivec2(0, 5),
        ivec2(-5, -1), ivec2(5, -1), ivec2(-5, 1), ivec2(5, 1),
        ivec2(-1, -5), ivec2(1, -5), ivec2(-1, 5), ivec2(1, 5),
        ivec2(-5, -2), ivec2(5, -2), ivec2(-5, 2), ivec2(5, 2),
        ivec2(-2, -5), ivec2(2, -5), ivec2(-2, 5), ivec2(2, 5),
        ivec2(-5, -3), ivec2(5, -3), ivec2(-5, 3), ivec2(5, 3),
        ivec2(-3, -5), ivec2(3, -5), ivec2(-3, 5), ivec2(3, 5),
        ivec2(-5, -4), ivec2(5, -4), ivec2(-5, 4), ivec2(5, 4),
        ivec2(-4, -5), ivec2(4, -5), ivec2(-4, 5), ivec2(4, 5),
        ivec2(-5, -5), ivec2(5, -5), ivec2(-5, 5), ivec2(5, 5));
    // The (2r + 1)-square excludes its center.
    int count = int(4u * radius * (radius + 1u));
    ivec2 extent = textureSize(previousReceiver, 0);
    for (int i = 0; i < count; ++i) {
        ivec2 neighbor = pixel + neighbors[i];
        if (any(lessThan(neighbor, ivec2(0))) || any(greaterThanEqual(neighbor, extent))) continue;
        uvec4 receiver = texelFetch(previousReceiver, neighbor, 0);
        uint age = (receiver.z >> (light * 4u)) & 15u;
        if (receiver.w == 0u || age == 0u || dot(unpackSnorm4x8(receiver.y).xyz, normal) < 0.98) continue;
        uvec4 masks = texelFetch(previousShadows, neighbor, 0);
        uint bits = (masks[light / 2u] >> ((light & 1u) * 16u)) & 65535u;
        if (maskHasPenumbra(bits, age) &&
            receiverPlaneMatches(offset, neighbor, extent, uintBitsToFloat(receiver.x), position, normal))
            return true;
    }
    return false;
}

bool shadowDirty(uint offset, vec3 origin, vec3 light, float radius) {
    uint count = data.words[offset + 32u];
    // Every disk sample segment stays within radius of the segment to the center.
    vec3 pad = vec3(radius + rayBias);
    for (uint index = 0u; index < count; ++index) {
        uint bound = offset + 33u + index * 6u;
        float start = 0.0, end = 1.0;
        if (clipGrid(origin, light - origin, readVector(bound) - pad, readVector(bound + 3u) + pad, start, end)) return true;
    }
    return false;
}

uint traceDiskPair(vec3 origin, vec3 light, vec3 delta) {
    uint positive = visibleLightSample(origin, light + delta) ? 1u : 0u;
    uint negative = visibleLightSample(origin, light - delta) ? 2u : 0u;
    return positive | negative;
}
#endif

// The existing light integrators already include the Lambert 1/pi normalization.
// Layouts 1 and 2 accumulate irradiance first and multiply by base color at the end.
struct Response {
    vec3 diffuse;
    vec3 f0;
    vec3 eye;
    float roughness;
    float ao;
};

vec3 fresnel(vec3 f0, float cosine) {
    return mix(f0, vec3(1), pow(1.0 - clamp(cosine, 0.0, 1.0), 5.0));
}

vec3 directResponse(Response m, vec3 n, vec3 l, out vec3 reflection) {
    reflection = vec3(0);
    if (scene.surface.w == 0.0) return vec3(1);
    float nl = max(dot(n,l), 0.0);
    float nv = max(dot(n,m.eye), 0.001);
    vec3 h = l + m.eye;
    h *= inversesqrt(max(dot(h,h), 1e-8));
    float nh = clamp(dot(n,h), 0.0, 1.0);
    vec3 f = fresnel(m.f0, dot(m.eye,h));
    // GGX distribution and height-correlated Smith visibility.
    float a = m.roughness * m.roughness;
    float a2 = a*a;
    float d = 1.0 - nh*nh*(1.0 - a2);
    float v = nl * sqrt(nv*nv*(1.0-a2)+a2) + nv * sqrt(nl*nl*(1.0-a2)+a2);
    reflection = f * (a2/(d*d)) * (0.5/max(v, 1e-5));
    return (1.0-f)*m.diffuse + reflection;
}

vec3 directResponse(Response m, vec3 n, vec3 l) {
    vec3 reflection;
    return directResponse(m,n,l,reflection);
}

vec3 skyResponse(Response m, vec3 n) {
    if (scene.surface.w == 0.0) return vec3(1);
    // Approximate a blurred sky hemisphere without an environment cube or screen reflections.
    vec3 f = fresnel(m.f0, dot(n, m.eye));
    float horizon = smoothstep(-0.15, 0.35, reflect(-m.eye, n).y);
    float specular = mix(horizon, 0.45, m.roughness);
    return m.ao * ((1.0-f)*m.diffuse + f*specular);
}

#ifdef AETHER_LIGHT_LIST_READ_ONLY
vec3 lightListChecksum(uint config) {
#else
vec3 sampleDirect(uint config, vec3 position, vec3 normal, vec3 shading, Response m) {
#endif
    uint count = data.words[config + 22];
    uint lights = data.words[config + 23];
#ifdef AETHER_COMPACT_LIGHT_LISTS
    uint table = data.words[config + 28u];
    uint columns = data.words[table];
    uint tileCount = columns * data.words[table + 1u];
    uint ranges = table + 7u + tileCount * data.words[table + 5u];
    uvec2 tile = uvec2(gl_FragCoord.xy) >> 4u;
    uint range = ranges + 2u * (tile.x + columns * tile.y);
    uint compactIndices = ranges + 2u * tileCount + data.words[range];
    count = data.words[range + 1u];
#else
    uint tileOffset = data.words[config + 27];
    uint gpuListOffset = data.words[config + 28];
    uint maskOffset = 0u;
    uint masksPerCell = 0u;
    if (gpuListOffset != 0u) {
        uvec2 tile = uvec2(gl_FragCoord.xy) >> 4u;
        uint columns = data.words[gpuListOffset];
        uint rows = data.words[gpuListOffset + 1u];
        uint slices = data.words[gpuListOffset + 2u];
        uint slice = min(uint(gl_FragCoord.z * float(slices)), slices - 1u);
        uint cell = tile.x + columns * (tile.y + rows * slice);
        masksPerCell = data.words[gpuListOffset + 5u];
        maskOffset = gpuListOffset + 6u + masksPerCell * cell;
    } else if (tileOffset != 0u) {
        uvec2 tile = uvec2(gl_FragCoord.xy) >> 4u;
        masksPerCell = 1u;
        maskOffset = tileOffset + 1u + tile.x + data.words[tileOffset] * tile.y;
    }
#endif
#ifdef AETHER_LIGHT_LIST_READ_ONLY
    uint checksum = 2166136261u;
#else
    vec3 origin = position + normal * rayBias;
    vec3 result = vec3(0);
#endif
#ifdef AETHER_SHADOW_HISTORY
    uint phase = data.words[config + 25];
    bool movingCamera = (phase & (1u << 16u)) != 0u;
    bool refreshMovingPenumbra = movingCamera && (phase & (1u << 24u)) != 0u;
    uint neighborRadius = min((phase >> 21u) & 7u, 5u);
    uint historyOffset = data.words[config + 26];
    uint previousAges = 0u;
    ivec2 previousPixel;
    uint reprojection = historyOffset == 0u ? 1u : reproject(historyOffset, movingCamera, position, normal, previousPixel, previousAges);
    uvec4 history = reprojection == 2u ? texelFetch(previousShadows, previousPixel, 0) : uvec4(0);
    outputReceiver = uvec4(floatBitsToUint(gl_FragCoord.z), packSnorm4x8(vec4(normal, 0.0)), 0u, reprojection);
#endif
#ifndef AETHER_COMPACT_LIGHT_LISTS
    uint maskIndex = 0u;
    uint candidates = masksPerCell != 0u ? data.words[maskOffset] : 0u;
#endif
#ifdef AETHER_COMPACT_WORD_REUSE
    uint packedIndices = 0u;
#endif
    for (uint candidate = 0u; candidate < count; ++candidate) {
#ifdef AETHER_COMPACT_LIGHT_LISTS
#ifdef AETHER_COMPACT_WORD_REUSE
        if ((candidate & 3u) == 0u)
            packedIndices = data.words[compactIndices + (candidate >> 2u)];
#else
        uint packedIndices = data.words[compactIndices + (candidate >> 2u)];
#endif
        uint light = bitfieldExtract(packedIndices, int((candidate & 3u) * 8u), 8);
#else
        uint light = candidate;
        if (masksPerCell != 0u) {
            while (candidates == 0u && maskIndex + 1u < masksPerCell) {
                ++maskIndex;
                candidates = data.words[maskOffset + maskIndex];
            }
            if (candidates == 0u) break;
            light = maskIndex * 32u + uint(findLSB(candidates));
            candidates &= candidates - 1u;
        }
#endif
#ifdef AETHER_LIGHT_LIST_READ_ONLY
        checksum = (checksum ^ light) * 16777619u;
#else
        uint offset = lights + light * lightWords;
        vec3 lightPosition = readVector(offset);
        vec3 toLight = lightPosition - position;
        float squaredDistance = dot(toLight, toLight);
        float rangeSquared = uintBitsToFloat(data.words[offset + 7]);
        if (squaredDistance <= rayBias * rayBias || (rangeSquared > 0.0 && squaredDistance > rangeSquared)) continue;
        float inverseDistance = inversesqrt(squaredDistance);
        if (dot(normal, toLight) <= 0.0) continue;
        float incidence = dot(shading, toLight) * inverseDistance;
        if (incidence <= 0.0) continue;
#ifndef AETHER_DIRECT_NO_DDA
        float radius = uintBitsToFloat(data.words[offset + 6]);
        float visibility = 1.0;
        if (radius > 0.0) {
#ifdef AETHER_SHADOW_HISTORY
            uint pair = (phase >> 8u) & 7u;
            mat2x3 basis = diskFrame(toLight * inverseDistance);
            uint bits = traceDiskPair(origin, lightPosition, basis * (radius * diskPairs[pair]));
            uint component = light / 2u;
            uint shift = (light & 1u) * 16u;
            uint ageShift = light * 4u;
            uint previousAge = (previousAges >> ageShift) & 15u;
            uint previousBits = (history[component] >> shift) & 65535u;
            uint age = previousAge;
            if (age != 0u && shadowDirty(historyOffset, origin, lightPosition, radius)) age = 0u;
            if (age != 0u) {
                if (refreshMovingPenumbra && (bits == 1u || bits == 2u || maskHasPenumbra(previousBits, previousAge))) {
                    // Refresh the preceding phase in place so the rolling window still holds unique pairs.
                    uint refreshed = traceDiskPair(origin, lightPosition, basis * (radius * diskPairs[(pair + 7u) & 7u]));
                    previousBits = (previousBits & ~3u) | refreshed;
                }
                bits = ((previousBits << 2u) | bits) & 65535u;
            } else if ((phase & (1u << 17u)) != 0u ||
                       ((phase & (1u << 20u)) != 0u && reprojection >= 3u) ||
                       ((phase & (1u << 18u)) != 0u && (bits == 1u || bits == 2u)) ||
                       // The old mask only selects the budget. Both pairs use the current geometry.
                       ((phase & (1u << 19u)) != 0u && maskHasPenumbra(previousBits, previousAge)) ||
                       (neighborRadius != 0u && previousAge != 0u &&
                        neighborsHadPenumbra(historyOffset, previousPixel, position, normal, light, neighborRadius))) {
                // Seed the slot preceding this frame's pair so the rolling window still follows the same cycle.
                uint extra = traceDiskPair(origin, lightPosition, basis * (radius * diskPairs[(pair + 7u) & 7u]));
                bits |= extra << 2u;
                age = 1u;
            }
            age = min(8u, age + 1u);
            outputReceiver.z |= age << ageShift;
            outputShadows[component] |= bits << shift;
            visibility = float(bitCount(bits)) / float(age * 2u);
#else
            visibility = diskVisibility(origin, lightPosition, toLight * inverseDistance, radius);
#endif
        }
        else if (!visibleLightSample(origin, lightPosition))
            continue;
#else
        float visibility = 1.0;
#endif
        result += readVector(offset + 3) * (inversePi * incidence / squaredDistance) * visibility
            * directResponse(m, shading, toLight * inverseDistance);
#endif
    }
#ifdef AETHER_LIGHT_LIST_READ_ONLY
    return vec3(uvec3(checksum, checksum >> 8u, checksum >> 16u) & 255u) / 255.0;
#else
    return result;
#endif
}

vec3 sampleGi(uint config, vec3 position, vec3 normal, vec3 geometry) {
    vec3 normalWeights = normal * normal;
    float radius = uintBitsToFloat(data.words[config + 20]);
    uint neighborhood = data.words[config + 21];
    vec3 origin = position + geometry * rayBias;
    vec3 result = vec3(0);
    float weightSum = 0.0;
    if (neighborhood == 0u || mod(scene.color.w, 2.0) == 0.0) {
        for (uint probe = 0; probe < data.words[10]; ++probe)
            accumulateProbe(config + probeConfigWords + probe * probeWords, position, origin, normal, normalWeights, radius, result, weightSum);
    } else {
        float inverseCellSize = uintBitsToFloat(data.words[neighborhood + 6]);
        ivec3 cell = ivec3(floor(position * inverseCellSize)) - ivec3(readVector(neighborhood));
        ivec3 size = ivec3(data.words[neighborhood + 3], data.words[neighborhood + 4], data.words[neighborhood + 5]);
        if (any(lessThan(cell, ivec3(0))) || any(greaterThanEqual(cell, size))) return vec3(0);
        uint index = uint((cell.z * size.y + cell.y) * size.x + cell.x);
        uint wordsPerCell = data.words[neighborhood + 7];
        uint offset = neighborhood + neighborhoodHeaderWords + index * wordsPerCell;
        for (uint word = 0; word < wordsPerCell; ++word) {
            uint bits = data.words[offset + word];
            while (bits != 0u) {
                uint probe = word * 32u + uint(findLSB(bits));
                accumulateProbe(config + probeConfigWords + probe * probeWords, position, origin, normal, normalWeights, radius, result, weightSum);
                bits &= bits - 1u;
            }
        }
    }
    return weightSum > 0.0 ? result / weightSum : vec3(0);
}

#ifdef AETHER_MASK_LIGHT
// VulkanMaskProfiles.FastLightBits. Keep all controls in a single paired shader.
const uint skipSkyOccluders = 64u, skipSkyFallback = 128u, skipGrid = 256u;
const uint flatUpperTransmission = 512u, skipTransmission = 1024u;
bool lightControl(uint flag) {
    return (data.words[data.words[8] + 4u] & flag) != 0u;
}
#endif

// Rays leave the finite world grid, independently of the camera's cutaway layers.
float openRay(vec3 origin, vec3 direction) {
#ifdef AETHER_MASK_LIGHT
    if (lightControl(skipGrid)) return 1.0;
#endif
    return traceRay(origin, direction, 0.0, 1e20, true).index == noTriangle ? 1.0 : 0.0;
}

#ifdef AETHER_SKY_BOUNDS
#include "sky-bounds.glsl"

#ifdef AETHER_SKY_COUNTERS
uint skyVisited, skyUnmasked, skyRejected, skyTested;
uint skyFragmentBase(uint ray) {
    return skyCounterBase(ray,uint(gl_FragCoord.x) + 17u*uint(gl_FragCoord.y));
}
#endif

#ifdef AETHER_SKY_READS
// PlayerProbe only. Specialization removes unused stages at pipeline creation.
// 1: list headers, 2: entries and coverage mask, 3: fetch all three vertices,
// 4: exact intersections without early termination. Keep reads observable via
// color, never via atomics. Only stage 4 has production visibility semantics.
layout(constant_id = 0) const uint skyReadStage = 1u;
#endif

// A tile contains every potential blocker along this projection. Test the same
// triangles with the scalar DDA shear. Only existence of a forward hit matters.
float skyTileVisibility(uint tile, uint count, uint bit, uint heightKey, vec3 origin, vec3 direction) {
    int z = dominantAxis(direction);
    ivec3 axes = ivec3((z+1)%3,(z+2)%3,z);
    vec3 shear = vec3(direction[axes.x],direction[axes.y],1.0)/direction[z];
#ifdef AETHER_SKY_READS
    if (skyReadStage == 1u) return float(count);
    float value = 0.0;
#endif
    for (uint i=0u; i<count; ++i) {
        uint entry = depthMap.pixels[tile+1u+i];
#ifdef AETHER_SKY_COUNTERS
        ++skyVisited;
        if ((entry & bit) == 0u) continue;
        ++skyUnmasked;
        if (entry < heightKey) { ++skyRejected; continue; }
#else
        if ((entry & bit) == 0u || entry < heightKey) continue;
#endif
#ifdef AETHER_SKY_READS
        if (skyReadStage == 2u) { value += 1.0; continue; }
#endif
#ifdef AETHER_RESIDENT
        vec3 a,b,c;
        residentTriangle(entry & skyIndexMask,a,b,c);
#else
        uint tri = data.words[7] + (entry & skyIndexMask)*triangleWords;
        vec3 a = readVector(tri), b = readVector(tri+3u), c = readVector(tri+6u);
#endif
        if (max(a.y,max(b.y,c.y)) < origin.y) continue;
#ifdef AETHER_SKY_COUNTERS
        ++skyTested;
#endif
#ifdef AETHER_SKY_READS
        if (skyReadStage == 3u) {
            // Include x and z as well as y, even on triangles missing this ray.
            value += float(dot(a+b+c,vec3(1.0)) >= origin.y);
            continue;
        }
#endif
        float distance;
#ifdef AETHER_SKY_READS
        value += float(triangleHit(a,b,c,origin,axes,shear,distance) && distance >= 0.0);
    }
    return value;
#else
        if (triangleHit(a,b,c,origin,axes,shear,distance) && distance >= 0.0) return 0.0;
    }
    return 1.0;
#endif
}

// A zero key means no caster. Never use a truncated list to declare open sky.
float skyVisibility(vec3 origin, vec3 direction, uint ray, float margin, uint probe) {
    uint h = data.words[9], side = data.words[h+18u];
#ifdef AETHER_TEXTURED
    vec2 receiverUV = uv;
#endif
    vec2 uv = skyProject(origin-readVector(h+19u),ray,side);
#ifdef AETHER_SKY_COUNTERS
    uint stats = skyFragmentBase(ray);
    uint fallback = 20u; // outside map
    uint overflowBin = 0u;
#endif
    if (all(greaterThanEqual(uv,vec2(0))) && all(lessThan(uv,vec2(side)))) {
        uint at = skyAddress(h,ray,side,uvec2(uv));
        if (skyKey(origin.y - margin) > depthMap.pixels[at]) {
#ifdef AETHER_SKY_COUNTERS
            skyAdd(stats,12u,1u);
#endif
            return 1.0;
        }
#ifdef AETHER_TEXTURED
        // Preserve actual gaps above the map. Only directions with an entirely
        // foliage/air footprint can bypass opaque geometry classification.
        if ((probe & 64u) != 0u && (uint(scene.emission.x) & (1u << (15u+ray))) != 0u) {
            uvec4 packed = uvec4(uvec3(scene.emission.xyz), probe >> 7u);
            vec4 t = vec4((packed >> (3u*ray)) & 7u) / 7.0;
            vec2 p = clamp(receiverUV, 0.0, 1.0);
#ifdef AETHER_SKY_COUNTERS
            skyAdd(stats,47u,1u);
#endif
            return mix(mix(t.x,t.y,p.x), mix(t.z,t.w,p.x), p.y);
        }
#endif
        if (skyKey(origin.y + margin) < depthMap.pixels[at+1u]) {
#ifdef AETHER_SKY_COUNTERS
            skyAdd(stats,13u,1u);
#endif
            return 0.0;
        }
        uint capacity = data.words[h+22u];
        if (capacity != 0u) {
            uint tile = skyTile(h,ray,side,uvec2(uv),capacity);
            uint count = depthMap.pixels[tile];
            uint bit = 1u << (skyMaskShift + 2u*(uint(uv.y) & 3u) + ((uint(uv.x) >> 1u) & 1u));
            uint page = 0u;
#ifndef AETHER_SKY_SPARSE
            bool split = (count & splitTag) != 0u;
            if (split) {
                uint child = (uint(uv.y) & 2u) | ((uint(uv.x) >> 1u) & 1u);
                tile = (count & ~splitTag) + child*childWords;
                count = depthMap.pixels[tile];
                // Reuse both existing loops on the contiguous child. Incomplete
                // children cannot be used, even if a prefix would give a hit.
                if (count == 0u) count = childWords;
                if (count > capacity && count < childWords) page = tile+capacity;
            } else
#endif
            if (count > capacity && count <= 2u*capacity && data.words[h+23u] != 0u)
                page = depthMap.pixels[skyDirectoryEntry(h,side,tile,capacity)];
            if (count > 0u && (count <= capacity || page != 0u)) {
#ifdef AETHER_SKY_COUNTERS
                skyVisited = skyUnmasked = skyRejected = skyTested = 0u;
#endif
                uint heightKey = skyHeightKey(origin.y,uintBitsToFloat(data.words[h+20u]));
                float visible = skyTileVisibility(tile,min(count,capacity),bit,heightKey,origin,direction);
#ifdef AETHER_SKY_READS
                if (page != 0u)
                    visible += skyTileVisibility(page,count-capacity,bit,heightKey,origin,direction);
                visible = skyReadStage == 4u ? float(visible == 0.0) : visible / 96.0;
#else
                if (page != 0u && visible != 0.0)
                    visible = skyTileVisibility(page,count-capacity,bit,heightKey,origin,direction);
#endif
#ifdef AETHER_SKY_COUNTERS
                if (split) {
                    skyAdd(stats,43u,1u);
                    skyAdd(stats,44u,skyTested);
                } else if (page != 0u) skyAdd(stats,38u,1u);
                skyAdd(stats,14u,1u);
                skyAdd(stats,15u,skyVisited);
                skyAdd(stats,16u,skyUnmasked);
                skyAdd(stats,46u,skyRejected);
                skyAdd(stats,17u,skyTested);
                skyAdd(stats,18u,uint(visible == 0.0));
#endif
                return visible;
            }
#ifdef AETHER_SKY_COUNTERS
            fallback = count > capacity ? 19u : 21u;
            if (count > capacity) {
                overflowBin = count <= 64u ? 0u : count <= 96u ? 1u : 2u;
                skyAdd(stats,26u+overflowBin,1u);
                if (split) skyAdd(stats,45u,1u);
            }
#endif
        }
    }
#ifdef AETHER_SKY_COUNTERS
    skyGridTests = skyGridCells = 0u;
    float visible = openRay(origin,direction);
    skyAdd(stats,fallback,1u);
    skyAdd(stats,fallback == 19u ? 22u : 23u,skyGridTests);
    skyAdd(stats,24u,uint(visible == 0.0));
    skyAdd(stats,25u,skyGridCells);
    if (fallback == 19u) {
        skyAdd(stats,29u,skyGridCells);
        skyAdd(stats,33u+overflowBin,skyGridTests);
        skyAdd(stats,30u,uint(visible == 0.0));
    }
    return visible;
#else
#ifdef AETHER_MASK_LIGHT
    if (lightControl(skipSkyFallback)) return 1.0;
#endif
    return openRay(origin,direction);
#endif
}
#endif

#ifdef AETHER_ADAPTIVE_SUN
#include "adaptive-sun.glsl"
#endif
#ifdef AETHER_SUN_PACKET
#include "sun-packet.glsl"
#endif

#include "forward-volume.glsl"

vec3 environmentLight(uint env, vec3 position, vec3 normal, vec3 shading, Response m) {
    vec3 origin = position + normal * rayBias;
    vec3 result = vec3(0);
    vec3 sky = readVector(env);
    if (any(greaterThan(sky, vec3(0)))) {
        // Y-up. Normalize the projected weights for an unobstructed horizontal receiver.
        const vec3 directions[5] = vec3[5](vec3(0,1,0), vec3(.8,.6,0), vec3(-.8,.6,0),
                                           vec3(0,.6,.8), vec3(0,.6,-.8));
        float visibility = 0.0;
        float openSky = 0.0;
        // Only flat upper faces can use the unit-square classification.
        // Leave the normal map, occlusion, direct light and all other faces intact.
        uint probe = normal.y > .99999 ? uint(max(0.0, -scene.emission.w)) : 0u;
        uint skyline = data.words[9] == 0u ? 0u : data.words[data.words[9]+17u];
        ivec2 column = ivec2(floor(origin.xz) - readVector(0).xz);
        ivec2 size = ivec2(data.words[3], data.words[5]);
        if (any(lessThan(column,ivec2(0))) || any(greaterThanEqual(column,size))) skyline = 0u;
        uint offset = skyline + 5u * uint(column.y * size.x + column.x);
        float margin = max(.0001, max(abs(origin.x), max(abs(origin.y),abs(origin.z))) * 1e-6);
        for (int i = 0; i < 5; ++i) {
            if (dot(normal, directions[i]) <= 0.0) continue;
            float cosine = dot(shading, directions[i]);
            if (cosine > 0.0) {
                openSky += cosine;
#ifdef AETHER_MASK_LIGHT
                if (lightControl(skipSkyOccluders)) {
                    visibility += cosine;
                    continue;
                }
#endif
                if (i == 0 && (probe & 32u) != 0u) continue;
                bool clear = (probe & (1u << i)) != 0u ||
                    (skyline != 0u && origin.y - margin > uintBitsToFloat(data.words[offset + uint(i)]));
#ifdef AETHER_SKY_BOUNDS
#ifdef AETHER_SKY_COUNTERS
                uint stats = skyFragmentBase(uint(i));
                skyAdd(stats,10u,1u);
#ifndef AETHER_SKY_EARLY
                skyAdd(stats,32u,1u);
#endif
                if (clear) skyAdd(stats,11u,1u);
#endif
                visibility += clear ? cosine : cosine * skyVisibility(origin, directions[i], uint(i), margin, probe);
#else
                visibility += clear ? cosine : cosine * openRay(origin, directions[i]);
#endif
            }
        }
        // emission.w is the receiver's sky visibility floor. Preserve directionality and ambient occlusion.
        // Do not count the same occluder twice or affect directional light.
        if ((data.words[env+4u] & 2u) != 0u)
            visibility = min(visibility, openSky * localOcclusion(env-12u,origin,normal));
        visibility = max(visibility, openSky * max(0.0, scene.emission.w));
        result += sky * (visibility / 3.4) * skyResponse(m, shading);
    }
    uint count = data.words[env + 6u];
    for (uint i = 0u; i < count; ++i) {
        uint at = env + 7u * (i + 1u);
        vec3 axis = readVector(at);
        float radius = uintBitsToFloat(data.words[at + 6u]);
        float cosine = dot(normal, axis);
        // Thin-surface diffuse transmission. Test occlusion on the light-facing
        // side, leaving the visible normal and front-side BRDF unchanged.
        float transmission = 2.0 * fract(scene.surface.w);
#ifdef AETHER_MASK_LIGHT
        if (lightControl(skipTransmission)) transmission = 0.0;
#endif
        if (cosine < 0.0 && transmission > 0.0) {
            float back = max(0.0, -dot(shading, axis));
            if (back > 0.0) {
                float light = -1.0;
                if (i == 0u && data.words[9] != 0u) {
#ifdef AETHER_MASK_LIGHT
                    uint backStage = (data.words[env+4u] >> 4u) & 3u;
                    light = directionalVisibility(data.words[9], position, -normal, backStage == 2u ? 0.0 : radius);
                    if (backStage != 0u && light < 0.0) light = 1.0;
#else
                    light = directionalVisibility(data.words[9], position, -normal, radius);
#endif
                }
#ifdef AETHER_SUN_COUNTERS
                sunRequest(sunReceiver(),sunResult);
                sunAdd(sunReceiver(),sunBack,1u);
                if (light < 0.0) sunAdd(sunReceiver(),sunRays,1u);
#endif
                if (light < 0.0) light = openRay(position - normal * rayBias, axis);
                result += readVector(at + 3u) * m.diffuse * (transmission * back * light);
            }
            continue;
        }
        if (cosine <= -radius) continue;
        vec3 reflection;
        vec3 response = directResponse(m, shading, axis, reflection);
        float factor = 0.0;
        float mapWeight = 0.0;
        float visibility = -1.0;
        if (i == 0u && data.words[9] != 0u) {
            uint stage = (data.words[env+4u] >> 4u) & 3u;
            // A bright specular lobe amplifies even a small coverage error.
            // Trace the disk before filtering: the minimum filter footprint can
            // leak light and the maximum can miss a partially visible disk.
            // Only the GGX term drives refinement. Bright diffuse receivers
            // should not pay for a disk trace when the specular lobe is weak.
            float gain = max(reflection.r,max(reflection.g,reflection.b)) * max(dot(shading,axis),0.0);
            const float fullDisk = 1.5;
            const float mixedStart = 0.55, mixedEnd = 0.65;
            bool specular = stage == 0u && radius > 0.0 && transmission == 0.0 && gain > mixedStart;
            if (stage == 1u) visibility = 1.0;
            else if (specular && gain >= fullDisk) {
#ifdef AETHER_SUN_COUNTERS
                sunResult = forceSunRay() ? sunForced : (cosine < .08 ? sunGrazing : sunSpecular);
#endif
                visibility = -1.0;
            } else {
                visibility = directionalVisibility(data.words[9],position,normal,stage == 2u ? 0.0 : radius);
                // Map-only controls leave out-of-map and grazing receivers lit.
                if (stage != 0u) {
                    if (visibility < 0.0) visibility = 1.0;
                } else if (radius > 0.0 && cosine < 0.4 && abs(normal.y) < 0.25 &&
                           visibility > 0.0 && visibility < 1.0) {
#ifdef AETHER_SUN_COUNTERS
                    sunResult = sunEdge;
#endif
                    // A texel stretches on steep receivers. Refine just the transition.
                    visibility = -1.0;
                } else if (specular && visibility >= 0.0) {
                    // Mixed coverage amplifies disagreement near the edges of
                    // a blocker. Reserve refinement of uniform areas for the
                    // strongest highlights, including completely missed light.
                    float mixedGain = gain * (4.0 * visibility * (1.0 - visibility));
                    float strong = smoothstep(1.0, fullDisk, gain);
                    float mixed = smoothstep(mixedStart, mixedEnd, mixedGain);
                    float rayWeight = max(strong, mixed);
                    if (rayWeight > 0.0) {
                        mapWeight = 1.0 - rayWeight;
                        if (rayWeight == 1.0) visibility = -1.0;
#ifdef AETHER_SUN_COUNTERS
                        sunResult = sunSpecular;
#endif
                    }
                }
            }
        }
#ifdef AETHER_SUN_COUNTERS
        sunRequest(sunReceiver(),sunResult);
#endif
#ifdef AETHER_ADAPTIVE_SUN
        // Adaptive profiles require one soft source, direct lighting and active cascades.
        if (visibility < 0.0 || mapWeight > 0.0) selectSunSamples(cosine, dot(shading,axis), radius, transmission);
#endif
        if (visibility >= 0.0 && mapWeight == 0.0) {
            factor = max(dot(shading,axis),0.0) * visibility;
        } else if (radius == 0.0) {
            factor = max(dot(shading, axis), 0.0) * openRay(origin, axis);
#ifdef AETHER_SUN_PACKET
        } else if (i == 0u) {
            factor = sunDiskFactor(origin,axis,radius,normal,shading);
#endif
        } else {
            mat2x3 basis = diskFrame(axis);
            for (int j = 0; j < diskSamples.length(); ++j) {
#ifdef AETHER_ADAPTIVE_SUN
                if ((adaptiveSunMask & (1u << j)) == 0u) continue;
#endif
                vec3 ray = normalize(axis + basis * (radius * diskSamples[j]));
                if (dot(normal, ray) <= 0.0) continue;
                float incidence = dot(shading, ray);
#ifdef AETHER_SUN_COUNTERS
                if (incidence > 0.0) sunAdd(sunReceiver(),sunRays,1u);
#endif
#ifdef AETHER_SMOOTH_SUN
                incidence *= sunPairWeight[j >> 1];
#endif
                if (incidence > 0.0) factor += incidence * openRay(origin, ray);
            }
#ifdef AETHER_SMOOTH_SUN
            // Pair weights already include normalization.
#elif defined(AETHER_ADAPTIVE_SUN)
            factor /= float(bitCount(adaptiveSunMask));
#else
            factor /= float(diskSamples.length());
#endif
        }
        if (mapWeight > 0.0)
            factor = mix(factor, max(dot(shading,axis),0.0) * visibility, mapWeight);
        result += readVector(at + 3u) * factor * response;
    }
    return result;
}

// Keep shadows linear. Above the knee compress peak RGB with one scale to preserve hue.
vec3 mapHighlights(vec3 color) {
    float peak = max(color.r, max(color.g, color.b));
    const float knee = 0.6;
    if (peak <= knee) return color;
    float excess = peak - knee;
    return color * ((knee + excess / (1.0 + excess / (1.0 - knee))) / peak);
}

#include "mesh-fade.glsl"
// Measure distance from the viewing ray to the projected Y segment.
// Only a foreground fragment can open the mask. Shared screen noise keeps layers aligned.
// The faces of a unit box have flat normals. Only shade the border next to
// a back-facing neighbour, leaving the shared ridge of two visible faces alone.
vec3 boxRim(uint config, uint env, float strength) {
    vec3 eye = readVector(config + 16);
    if (data.words[config + 19] != 0u) eye -= worldPosition;
    mat3 axes = mat3(scene.model);
    if (abs(determinant(axes)) < 1e-10) return vec3(0);
    mat3 dual = transpose(inverse(axes));
    vec3 local = (worldPosition - scene.model[3].xyz) * dual;
    vec3 facing = sign(eye * dual);
    vec3 gap = .5 + local * facing;
    vec3 edge = 1.0 - smoothstep(vec3(0), vec3(.115), gap);
    float weight = max(max(edge.x, edge.y), edge.z);
    if (weight <= 0.0) return vec3(0);

    // Use the outward direction of the hidden face. Blend at corners rather
    // than adding three highlights. This is a stylized fill, not a new emitter.
    mat3 normals = mat3(normalize(dual[0]), normalize(dual[1]), normalize(dual[2]));
    vec3 side = normalize(normals * (-facing * edge));
    vec3 light = readVector(env) * (.8 + .5 * side.y);
    uint count = data.words[env + 6u];
    for (uint i = 0u; i < count; ++i) {
        uint at = env + 7u * (i + 1u);
        light += .18 * max(0.0, dot(side, readVector(at))) * readVector(at + 3u);
    }
    float peak = max(light.r, max(light.g, light.b));
    return light * (weight * strength / (1.0 + 4.0 * peak));
}

// Correlate neighbouring fragments on a surface. No per-frame seed or screen grid.
float cutawayHash(vec3 cell) {
    vec3 p = fract(cell * vec3(.1031,.1030,.0973));
    p += dot(p,p.yzx + 33.33);
    return fract((p.x+p.y)*p.z);
}

float cutawayNoise(vec3 position) {
    vec3 i = floor(position);
    vec3 t = smoothstep(vec3(0),vec3(1),fract(position));
    vec3 x = vec3(1,0,0), y = vec3(0,1,0), z = vec3(0,0,1);
    return mix(mix(mix(cutawayHash(i),cutawayHash(i+x),t.x),
                   mix(cutawayHash(i+y),cutawayHash(i+y+x),t.x),t.y),
               mix(mix(cutawayHash(i+z),cutawayHash(i+z+x),t.x),
                   mix(cutawayHash(i+z+y),cutawayHash(i+z+y+x),t.x),t.y),t.z);
}

void applyCameraCutaway(uint config) {
    vec3 ray = readVector(config + 16);
    if (data.words[config + 19] != 0u) ray = normalize(ray - worldPosition);
    vec3 delta = worldPosition - readVector(config + 29);
    vec3 shape = readVector(config + 32); // segment half length, clear radius, feather
    float y = (delta.y - dot(delta, ray) * ray.y) / max(1.0 - ray.y * ray.y, 1e-6);
    delta.y -= clamp(y, -shape.x, shape.x);
    float depth = dot(delta, ray);
    if (depth <= 0.0) return;
    float distanceToAxis = length(delta - ray * depth);
    if (shape.z < 0.0) {
        float outer = shape.y - shape.z;
        if (distanceToAxis >= outer) return;
        if (distanceToAxis <= shape.y) discard;
        float coverage = smoothstep(shape.y, outer, distanceToAxis);
        float n = mix(cutawayNoise(worldPosition * 8.0), cutawayNoise(worldPosition * 26.0), .35);
        if (coverage <= clamp(.5 + (n-.5)*1.95, .01, .99)) discard;
        return;
    }
    if (distanceToAxis >= shape.y + shape.z) return;
    float coverage = smoothstep(shape.y, shape.y + shape.z, distanceToAxis);
    float threshold = fract(52.9829189 * fract(dot(floor(gl_FragCoord.xy), vec2(.06711056, .00583715))));
    if (coverage <= threshold) discard;
}

void main() {
#ifdef AETHER_MASK_FAST
    // Take derivatives in uniform flow. Transparent texels never need the camera cutaway.
    if (texture(baseColor, uv).a < 0.5) discard;
#endif
#ifndef AETHER_VISIBILITY_RESOLVE
    if (scene.uvTransform.w < 0.0) {
        applyCameraCutaway(data.words[11]);
        applyMeshFade(-1.0 - scene.uvTransform.w);
    }
    else applyMeshFade(scene.uvTransform.w);
#endif
#ifdef AETHER_VISIBILITY_WRITE
    if (texture(baseColor, uv).a < 0.5) discard;
    outputId = uint(scene.color.x) + uint(gl_PrimitiveID);
#elif defined(AETHER_MASK_DEPTH)
#ifndef AETHER_MASK_FAST
    // Reference path samples alpha after the cutaway.
    if (texture(baseColor, uv).a < 0.5) discard;
#endif
    outputColor = vec4(0);
#elif defined(AETHER_LIGHT_LIST_READ_ONLY)
    outputColor = vec4(lightListChecksum(data.words[11]), 1);
#else
#ifdef AETHER_SHADOW_HISTORY
    outputShadows = uvec4(0);
    outputReceiver = uvec4(0);
#endif
    vec3 geometricNormal = cross(dFdx(worldPosition), dFdy(worldPosition));
    vec3 base = scene.color.rgb;
    uint config = data.words[11];
    uint view = data.words[config + 24];
    vec3 normal = receiverNormal(config, worldPosition, geometricNormal);
#ifdef AETHER_TEXTURED
    base *= vertexTint;
    vec3 shading;
    vec4 mask = vec4(1);
    if (scene.uvTransform.z < 0.0) {
        vec3 terrain;
        terrainSurface(normal, terrain, shading, mask);
        base *= terrain;
    } else {
        vec4 albedo = texture(baseColor, uv);
        base *= albedo.rgb;
        shading = surfaceNormal(normal);
        if (scene.surface.w >= 2.0) mask = texture(surfaceMap, uv);
#ifdef AETHER_VISIBILITY_RESOLVE
        // Hardware interpolation preserves derivatives. Only the winning primitive pays for lighting.
        if (texelFetch(visibleTriangle, ivec2(gl_FragCoord.xy), 0).r !=
            uint(scene.uvTransform.w) + uint(gl_PrimitiveID)) discard;
#elif !defined(AETHER_SKY_EARLY)
        // Sample all derivative-dependent maps before divergent coverage.
        if (albedo.a < 0.5) discard;
#endif
    }
#else
    vec3 shading = normal;
#endif
    Response m = Response(vec3(1), vec3(0), normal, 1.0, 1.0);
    vec3 emission = vec3(0);
#ifdef AETHER_TEXTURED
    if (scene.surface.w != 0.0) {
        vec3 orm = scene.surface.xyz * mask.rgb;
        vec3 eye = readVector(config + 16);
        if (data.words[config + 19] != 0u) eye -= worldPosition;
        eye *= inversesqrt(max(dot(eye,eye), 1e-8));
        m = Response(base * (1.0-orm.b), mix(vec3(0.04), base, orm.b), eye, max(orm.g,0.12), orm.r);
        if (scene.emission.w > -64.0) emission = scene.emission.rgb * mask.a;
        base = vec3(1);
    }
#endif
    uint env = data.words[8];
    vec3 lighting = env == 0u || data.words[env + 5u] != 0u ? m.diffuse * m.ao : vec3(0);
#if defined(AETHER_MASK_LIGHT) && defined(AETHER_TEXTURED)
    // Select a transmitting atlas region after sampling all maps and testing coverage.
    // Keep the receiver's albedo, emission, exposure and atmospheric compositing.
    if (lightControl(flatUpperTransmission) && scene.uvTransform.z >= 0.0 &&
        fract(scene.surface.w) > 0.0 && uv.y >= 0.5)
        lighting = m.diffuse * m.ao;
    else
#endif
    if (dot(normal, normal) > 0.0) {
        if (env != 0u && view != 2u) lighting += environmentLight(env, worldPosition, normal, shading, m);
        if (view != 2u) lighting += sampleDirect(config, worldPosition, normal, shading, m);
#ifndef AETHER_DIRECT_NO_DDA
        if (view < 3u && view != 1u) lighting += sampleGi(config, worldPosition, shading, normal) * m.diffuse * m.ao;
#endif
    }
#ifdef AETHER_SHADOW_HISTORY
    if (view == 3u) {
        outputColor = vec4(float(outputReceiver.z & 15u) / 8.0, float((outputReceiver.z >> 4u) & 15u) / 8.0,
            float(outputReceiver.w) / 8.0, 1.0);
        return;
    }
#endif
    vec3 linear = base * lighting + emission;
    if (env != 0u) {
        if (scene.color.w >= 4.0 && view <= 1u)
            linear += boxRim(config, env, floor(scene.color.w / 4.0) / 255.0);
        if (view <= 1u && (data.words[env + 4u] & 2u) != 0u)
            linear = localScattering(config,env,linear);
        linear *= uintBitsToFloat(data.words[env + 3u]);
        if ((data.words[env + 4u] & 1u) != 0u) linear = mapHighlights(linear);
    }
    linear = clamp(linear, 0, 1);
    vec3 encoded = mix(1.055*pow(linear,vec3(1.0/2.4))-0.055,12.92*linear,lessThanEqual(linear,vec3(0.0031308)));
    outputColor = vec4(encoded, 1);
#endif
}
