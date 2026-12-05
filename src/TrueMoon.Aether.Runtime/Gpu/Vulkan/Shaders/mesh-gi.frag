#version 450
#extension GL_GOOGLE_include_directive : require

layout(early_fragment_tests) in;
layout(location=0) in vec3 worldPosition;
layout(location=0) out vec4 outputColor;
layout(std430, set=0, binding=0) readonly buffer TraceBuffer { uint words[]; } data;
#ifdef AETHER_SHADOW_HISTORY
layout(set=0, binding=1) uniform usampler2D previousShadows;
layout(set=0, binding=2) uniform usampler2D previousReceiver;
layout(location=1) out uvec4 outputShadows;
layout(location=2) out uvec4 outputReceiver;
#endif
layout(push_constant) uniform Scene { mat4 model; vec4 color; } scene;
#ifdef AETHER_TEXTURED
layout(location=1) in vec2 uv;
layout(set=1, binding=0) uniform sampler2D baseColor;
#endif

#include "dda-grid.glsl"

const uint probeWords = 21;
const uint probeConfigWords = 29;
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

#ifdef AETHER_LIGHT_LIST_READ_ONLY
vec3 lightListChecksum(uint config) {
#else
vec3 sampleDirect(uint config, vec3 position, vec3 normal) {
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
        float incidence = dot(normal, toLight) * inverseDistance;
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
        result += readVector(offset + 3) * (inversePi * incidence / squaredDistance) * visibility;
#endif
    }
#ifdef AETHER_LIGHT_LIST_READ_ONLY
    return vec3(uvec3(checksum, checksum >> 8u, checksum >> 16u) & 255u) / 255.0;
#else
    return result;
#endif
}

vec3 sampleGi(uint config, vec3 position, vec3 normal) {
    vec3 normalWeights = normal * normal;
    float radius = uintBitsToFloat(data.words[config + 20]);
    uint neighborhood = data.words[config + 21];
    vec3 origin = position + normal * rayBias;
    vec3 result = vec3(0);
    float weightSum = 0.0;
    if (neighborhood == 0u || scene.color.w == 0.0) {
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

void main() {
#ifdef AETHER_LIGHT_LIST_READ_ONLY
    outputColor = vec4(lightListChecksum(data.words[11]), 1);
#else
#ifdef AETHER_SHADOW_HISTORY
    outputShadows = uvec4(0);
    outputReceiver = uvec4(0);
#endif
    vec3 geometricNormal = cross(dFdx(worldPosition), dFdy(worldPosition));
    vec3 base = scene.color.rgb;
#ifdef AETHER_TEXTURED
    base *= texture(baseColor, uv).rgb;
#endif
    uint config = data.words[11];
    uint view = data.words[config + 24];
    vec3 normal = receiverNormal(config, worldPosition, geometricNormal);
    vec3 lighting = vec3(1);
    if (dot(normal, normal) > 0.0) {
        if (view != 2u) lighting += sampleDirect(config, worldPosition, normal);
#ifndef AETHER_DIRECT_NO_DDA
        if (view < 3u && view != 1u) lighting += sampleGi(config, worldPosition, normal);
#endif
    }
#ifdef AETHER_SHADOW_HISTORY
    if (view == 3u) {
        outputColor = vec4(float(outputReceiver.z & 15u) / 8.0, float((outputReceiver.z >> 4u) & 15u) / 8.0,
            float(outputReceiver.w) / 8.0, 1.0);
        return;
    }
#endif
    vec3 linear = clamp(base * lighting, 0, 1);
    vec3 encoded = mix(1.055*pow(linear,vec3(1.0/2.4))-0.055,12.92*linear,lessThanEqual(linear,vec3(0.0031308)));
    outputColor = vec4(encoded, 1);
#endif
}
