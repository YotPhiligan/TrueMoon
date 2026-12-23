// Word layout shared with VulkanDdaGrid. The cell-offset table starts at word 12.
const uint cellOffsets = 12;
const uint triangleWords = 10;
const uint noTriangle = 0xffffffffu;

struct RayHit {
    uint index;
    float distance;
    vec3 normal;
    uint material;
};

vec3 readVector(uint offset) {
    return uintBitsToFloat(uvec3(data.words[offset], data.words[offset + 1], data.words[offset + 2]));
}

uint orderedFloat(uint bits) {
    if ((bits & 0x7fffffffu) == 0u) return 0x80000000u;
    return (bits & 0x80000000u) != 0u ? ~bits : (bits ^ 0x80000000u);
}

bool clipGrid(vec3 origin, vec3 direction, vec3 lower, vec3 upper,
              inout float start, inout float end) {
    for (int axis = 0; axis < 3; ++axis) {
        if (direction[axis] == 0.0) {
            // Some devices flush FP32 subnormals during arithmetic. Preserve the sign and
            // order of the stored coordinate for a parallel ray's inclusive slab test.
            uint coordinate = orderedFloat(floatBitsToUint(origin[axis]));
            if (coordinate < orderedFloat(floatBitsToUint(lower[axis])) ||
                coordinate > orderedFloat(floatBitsToUint(upper[axis]))) return false;
            continue;
        }
        float a = (lower[axis] - origin[axis]) / direction[axis];
        float b = (upper[axis] - origin[axis]) / direction[axis];
        start = max(start, min(a, b));
        end = min(end, max(a, b));
        if (start > end) return false;
    }
    return true;
}

int dominantAxis(vec3 direction) {
    vec3 magnitude = abs(direction);
    if (magnitude.x >= magnitude.y && magnitude.x >= magnitude.z) return 0;
    return magnitude.y >= magnitude.z ? 1 : 2;
}

vec3 projectVertex(vec3 point, vec3 origin, ivec3 axes, vec3 shear) {
    vec3 vertex = point - origin;
    precise float x = vertex[axes.x] - shear.x * vertex[axes.z];
    precise float y = vertex[axes.y] - shear.y * vertex[axes.z];
    return vec3(x, y, vertex[axes.z] * shear.z);
}

bool triangleHit(vec3 a, vec3 b, vec3 c, vec3 origin, ivec3 axes, vec3 shear, out float distance) {
    a = projectVertex(a, origin, axes, shear);
    b = projectVertex(b, origin, axes, shear);
    c = projectVertex(c, origin, axes, shear);
    // Keep each shared edge antisymmetric even on hardware that contracts multiply-add.
    precise float e0 = b.x * c.y - b.y * c.x;
    precise float e1 = c.x * a.y - c.y * a.x;
    precise float e2 = a.x * b.y - a.y * b.x;
    if ((e0 < 0.0 || e1 < 0.0 || e2 < 0.0) && (e0 > 0.0 || e1 > 0.0 || e2 > 0.0)) return false;
    float area = e0 + e1 + e2;
    if (area == 0.0) return false;
    distance = (e0 * a.z + e1 * b.z + e2 * c.z) / area;
    return true;
}

vec3 nextBoundaries(ivec3 cell, ivec3 stepAxis, vec3 lower, vec3 origin, vec3 direction) {
    vec3 next = vec3(uintBitsToFloat(0x7f800000u));
    for (int axis = 0; axis < 3; ++axis) {
        if (stepAxis[axis] != 0) {
            float plane = lower[axis] + float(cell[axis] + (stepAxis[axis] > 0 ? 1 : 0));
            next[axis] = (plane - origin[axis]) / direction[axis];
        }
    }
    return next;
}

// This pad is for cell boundaries only. Final ray endpoints and distance ties are exact.
float cellRoundoff(float distance) {
    return max(1.0, abs(distance)) * 4.76837158203125e-7;
}

#ifdef AETHER_SKY_COUNTERS
// Invocation-private scratch, reset and consumed only around a sky fallback.
uint skyGridTests = 0u, skyGridCells = 0u;
#endif
RayHit traceRay(vec3 origin, vec3 direction, float minimum, float maximum, bool anyHit) {
    vec3 lower = readVector(0);
    ivec3 size = ivec3(data.words[3], data.words[4], data.words[5]);
    RayHit hit = RayHit(noTriangle, maximum, vec3(0), 0);
    float start = minimum;
    float end = maximum;
    if (start > end || !clipGrid(origin, direction, lower, lower + vec3(size), start, end)) return hit;

    ivec3 cell = ivec3(clamp(floor(origin + direction * start - lower), vec3(0), vec3(size - 1)));
    ivec3 stepAxis = ivec3(sign(direction));
    int zAxis = dominantAxis(direction);
    ivec3 axes = ivec3((zAxis + 1) % 3, (zAxis + 2) % 3, zAxis);
    vec3 shear = vec3(direction[axes.x], direction[axes.y], 1.0) / direction[axes.z];
    float enter = start;

    for (int visited = 0; visited < size.x + size.y + size.z; ++visited) {
#ifdef AETHER_SKY_COUNTERS
        ++skyGridCells;
#endif
        vec3 next = nextBoundaries(cell, stepAxis, lower, origin, direction);
        float crossing = min(next.x, min(next.y, next.z));
        float leave = min(end, crossing);
        uint cellIndex = uint((cell.z * size.y + cell.y) * size.x + cell.x);
        uint first = data.words[6] + data.words[cellOffsets + cellIndex];
        uint last = data.words[6] + data.words[cellOffsets + cellIndex + 1];
        for (uint reference = first; reference < last; ++reference) {
            uint index = data.words[reference];
#ifdef AETHER_RAY_BOUNDS
            if ((index & 0x80000000u) != 0u) {
                uint box = index & 0x7fffffffu;
                // Project the whole box onto the same two axes used by triangleHit.
                // Include parallel directions and grazing rays. A hit only enables exact tests.
                vec3 lo = readVector(box + 2u) - origin;
                vec3 hi = readVector(box + 5u) - origin;
                vec2 p = shear.xy * lo[axes.z];
                vec2 q = shear.xy * hi[axes.z];
                vec2 pad = max(vec2(1e-5), max(abs(p), abs(q)) * 1e-6);
                if (any(greaterThan(vec2(lo[axes.x], lo[axes.y]), max(p,q) + pad)) ||
                    any(lessThan(vec2(hi[axes.x], hi[axes.y]), min(p,q) - pad))) {
                    reference += data.words[box + 1u] - 1u;
                    continue;
                }
                index = data.words[box];
            }
#endif
#ifdef AETHER_PACKET_CULL
            // Scalar rays still clip to each cell. Ignore packet ownership bits.
            index &= 0x1fffffu;
#endif
#ifdef AETHER_RESIDENT
#ifndef AETHER_CELL_ADDRESS
            uint materialOffset = data.words[7] + index*2u + 1u;
#endif
            vec3 a,b,c;
            cellTriangle(index,a,b,c);
#else
            uint triangle = data.words[7] + index * triangleWords;
            vec3 a = readVector(triangle);
            vec3 b = readVector(triangle + 3);
            vec3 c = readVector(triangle + 6);
            uint materialOffset = triangle + 9u;
#endif
            float distance;
#ifdef AETHER_SKY_COUNTERS
            ++skyGridTests;
#endif
            if (!triangleHit(a, b, c, origin, axes, shear, distance) || distance < minimum || distance > hit.distance ||
                distance < enter - cellRoundoff(enter) || distance > leave + cellRoundoff(leave) ||
                (distance == hit.distance && index >= hit.index)) continue;
            if (anyHit) return RayHit(index, distance, vec3(0), 0);
#ifdef AETHER_CELL_ADDRESS
            // Only visibility and AO distance are queried by this profile.
            // A physical address must never index the logical material table.
            hit = RayHit(index, distance, vec3(0), 0);
#else
            vec3 geometricNormal = cross(b - a, c - a);
            if (dot(geometricNormal, geometricNormal) == 0.0) continue;
            hit = RayHit(index, distance, normalize(geometricNormal), data.words[materialOffset]);
#endif
        }

        if (crossing > end || (hit.index != noTriangle && crossing > hit.distance + cellRoundoff(hit.distance))) break;
        // All cells touching a shared plane/edge already contain its triangle references.
        for (int axis = 0; axis < 3; ++axis)
            if (next[axis] == crossing) cell[axis] += stepAxis[axis];
        if (any(lessThan(cell, ivec3(0))) || any(greaterThanEqual(cell, size))) break;
        enter = crossing;
    }

    return hit;
}
