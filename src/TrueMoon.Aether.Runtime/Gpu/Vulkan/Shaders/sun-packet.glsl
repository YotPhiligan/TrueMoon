// A narrow upward disk shares a dominant axis. Trace the union one Y layer
// at a time, independently of the projection used by the exact hit test.
// The enclosing rectangle can admit extra triangles but never decides a hit.
bool outsideSunBundle(vec3 lo, vec3 hi, vec2 slope, vec2 spread) {
    if (hi.y < -0.0001) return true;
    vec2 a = slope * lo.y, b = slope * hi.y;
    vec2 pad = spread * max(abs(lo.y),abs(hi.y)) + vec2(.0001);
    return any(greaterThan(lo.xz, max(a,b)+pad)) || any(lessThan(hi.xz, min(a,b)-pad));
}

#if defined(AETHER_PACKET_CULL) && defined(AETHER_SUN_COUNTERS)
// Check the previous cell *after* its own group test. A previous group
// rejection proves a miss but does not constitute a repeated vertex load.
bool packetVisited(uint cell, uint target, vec3 origin, vec2 slope, vec2 spread) {
    uint stop = data.words[6]+data.words[cell+1u];
    for (uint i=data.words[6]+data.words[cell]; i<stop; ++i) {
        uint entry = data.words[i];
        if ((entry & 0x80000000u) != 0u) {
            uint box = entry & 0x7fffffffu;
            if (outsideSunBundle(readVector(box+2u)-origin,readVector(box+5u)-origin,slope,spread)) {
                i += data.words[box+1u]-1u;
                continue;
            }
            entry = data.words[box];
        }
        uint id = entry & 0x1fffffu;
        if (id >= target) return id == target;
    }
    return false;
}

void packetStats(uvec4 counts, uint repeats) {
    uint row = sunReceiver();
    for (uint i=0u; i<4u; ++i) sunAdd(row,12u+i,counts[i]);
    sunAdd(row,16u,repeats);
}
#endif

#ifdef AETHER_PACKET_PROBE
// PlayerProbe only. Stages 1..6 accumulate observable work without a
// data-dependent return. Stage 7 replays the original projection and exits.
layout(constant_id = 0) const uint packetStage = 1u;
#endif

// All directions of an eligible disk have the same dominant axis. Move
// only the translation and permutation out of the per-direction test.
vec3 packetVertex(vec3 point, vec3 origin, int dominant) {
    vec3 local = point - origin;
    return dominant == 0 ? local.yzx : (dominant == 1 ? local.zxy : local);
}

float sunDiskFactor(vec3 origin, vec3 axis, float radius, vec3 normal, vec3 shading) {
    mat2x3 basis = diskFrame(axis);
    int k = dominantAxis(axis);
    ivec3 axes = ivec3((k+1)%3,(k+2)%3,k);
    uint live = 0u;
#ifdef AETHER_PACKET_PROBE
    uint checksum = 0u;
#endif
    vec2 low = vec2(1e20), high = vec2(-1e20);
    for (int j=0; j<diskSamples.length(); ++j) {
#ifdef AETHER_ADAPTIVE_SUN
        if ((adaptiveSunMask & (1u << j)) == 0u) continue;
#endif
        vec3 ray = normalize(axis + basis * (radius * diskSamples[j]));
        if (dot(normal,ray) <= 0.0 || dot(shading,ray) <= 0.0) continue;
        live |= 1u << j;
        vec2 s = ray.xz / ray.y;
        low = min(low,s);
        high = max(high,s);
    }
#ifdef AETHER_SUN_COUNTERS
    sunAdd(sunReceiver(),sunRays,uint(bitCount(live)));
#endif
    if (live == 0u) return 0.0;
    vec2 slope = .5*(high+low);
    vec2 spread = .5*(high-low) + vec2(.000002);
    vec3 lower = readVector(0);
    ivec3 size = ivec3(data.words[3],data.words[4],data.words[5]);
    vec3 local = origin-lower;
#if defined(AETHER_PACKET_CULL) && defined(AETHER_SUN_COUNTERS)
    uvec4 counts = uvec4(0);
    uint repeats = 0u;
#endif
#ifdef AETHER_MASK_LIGHT
    // Keep the solar disk samples and their cosine weights, bypass the cell walk only.
    if (!lightControl(skipGrid))
#endif
    for (int y=max(0,int(floor(local.y))); y<size.y; ++y) {
        float bottom = float(y)-local.y;
        vec2 a = slope * max(0.0,bottom), b = slope * (bottom+1.0);
        vec2 pad = spread * (bottom+1.0) + vec2(.0001);
        ivec2 first = max(ivec2(0),ivec2(floor(local.xz+min(a,b)-pad)));
        ivec2 last = min(size.xz-1,ivec2(floor(local.xz+max(a,b)+pad)));
        // X neighbours occupy consecutive reference ranges. The bundle tests
        // use the whole ray, so cell boundaries need no separate clipping.
        // Reject a row wholly outside the grid before indexing its endpoints.
        if (first.x > last.x) continue;
        for (int z=first.y; z<=last.y; ++z) {
            uint row = cellOffsets + uint((z*size.y+y)*size.x);
            uint start = data.words[6]+data.words[row+uint(first.x)];
            uint end = data.words[6]+data.words[row+uint(last.x)+1u];
#ifdef AETHER_PACKET_CULL
            uint nextX = data.words[6]+data.words[row+uint(first.x)+1u];
#endif
            for (uint refId=start; refId<end; ++refId) {
                uint index = data.words[refId];
#ifdef AETHER_PACKET_PROBE
                if (packetStage <= 6u) checksum += index;
#endif
#ifdef AETHER_RAY_BOUNDS
                if ((index & 0x80000000u) != 0u) {
                    uint box = index & 0x7fffffffu;
#ifdef AETHER_PACKET_PROBE
                    // Both controls visit just the group headers and ungrouped references.
                    if (packetStage <= 2u) {
                        if (packetStage == 2u)
                            checksum += uint(outsideSunBundle(readVector(box+2u)-origin,readVector(box+5u)-origin,slope,spread));
                        refId += data.words[box+1u]-1u;
                        continue;
                    }
#endif
                    if (outsideSunBundle(readVector(box+2u)-origin,readVector(box+5u)-origin,slope,spread)) {
                        refId += data.words[box+1u]-1u;
                        continue;
                    }
                    index = data.words[box];
                }
#endif
#ifdef AETHER_PACKET_PROBE
                if (packetStage >= 3u && packetStage <= 6u) checksum += index;
                if (packetStage <= 3u) continue;
#endif
#ifdef AETHER_PACKET_CULL
                // The row spans the same X interval for every Z in this layer.
                // A prior cell either rejected a containing box or tested the
                // entire ray bundle. The set of live directions can only shrink.
                bool priorX = refId >= nextX && (index & (1u<<21)) != 0u;
                bool priorZ = z > first.y && (index & (1u<<22)) != 0u;
                uint top = index >> 23;
                bool below = top != 255u && lower.y + float(top)*.125 - origin.y < -.0001;
                index &= 0x1fffffu;
#ifdef AETHER_SUN_COUNTERS
                ++counts.x;
                if (priorX || priorZ) {
                    uint x = uint(first.x);
                    while (x<uint(last.x) && refId>=data.words[6]+data.words[row+x+1u]) ++x;
                    if ((priorX && packetVisited(row+x-1u,index,origin,slope,spread)) ||
                        (priorZ && packetVisited(row+x-uint(size.x*size.y),index,origin,slope,spread)))
                        ++repeats;
                    if (priorX) ++counts.y;
                    else ++counts.z;
                } else if (below) ++counts.w;
#endif
                if (priorX || priorZ || below) continue;
#endif
#ifdef AETHER_RESIDENT
                vec3 p,q,r;
                cellTriangle(index,p,q,r);
#else
                uint tri = data.words[7]+index*triangleWords;
                vec3 p = readVector(tri), q = readVector(tri+3u), r = readVector(tri+6u);
#endif
#ifdef AETHER_PACKET_PROBE
                // Keep all nine inputs live, including rejected triangles.
                if (packetStage <= 6u) checksum += floatBitsToUint(dot(p+q+r,vec3(1)));
                if (packetStage == 4u) continue;
#endif
                if (outsideSunBundle(min(p,min(q,r))-origin,max(p,max(q,r))-origin,slope,spread)) continue;
#ifdef AETHER_PACKET_PROBE
                if (packetStage <= 6u) checksum += 1u;
                if (packetStage == 5u) continue;
#endif
                vec3 a0 = packetVertex(p,origin,k);
                vec3 b0 = packetVertex(q,origin,k);
                vec3 c0 = packetVertex(r,origin,k);
                // Any hit in front of this receiver blocks the sample, even if the
                // triangle spans several cells. Match the scalar projection and sign.
                for (uint bits=live; bits!=0u; bits &= bits-1u) {
                    int j = findLSB(bits);
                    vec3 ray = normalize(axis + basis * (radius * diskSamples[j]));
                    float distance;
                    vec3 shear = vec3(ray[axes.x],ray[axes.y],1.0)/ray[k];
#ifdef AETHER_PACKET_PROBE
                    if (packetStage == 7u) {
                        if (triangleHit(p,q,r,origin,axes,shear,distance) && distance>=0.0)
                            live &= ~(1u<<j);
                        continue;
                    }
#endif
                    bool hit = triangleHit(a0,b0,c0,vec3(0),ivec3(0,1,2),shear,distance) && distance>=0.0;
#ifdef AETHER_PACKET_PROBE
                    // Full candidate scan. Preserve the same live mask as the bounds control.
                    checksum += uint(hit);
#else
                    if (hit) live &= ~(1u<<j);
#endif
                }
                if (live==0u) {
#if defined(AETHER_PACKET_CULL) && defined(AETHER_SUN_COUNTERS)
                    packetStats(counts,repeats);
#endif
                    return 0.0;
                }
            }
        }
    }
#ifdef AETHER_PACKET_PROBE
    if (packetStage <= 6u) {
        checksum ^= checksum >> 16u;
        return float(checksum & 255u) / 255.0;
    }
#endif
#if defined(AETHER_PACKET_CULL) && defined(AETHER_SUN_COUNTERS)
    packetStats(counts,repeats);
#endif
    float factor = 0.0;
    for (int j=0; j<diskSamples.length(); ++j) {
        if ((live & (1u<<j)) == 0u) continue;
        vec3 ray = normalize(axis + basis * (radius * diskSamples[j]));
#ifdef AETHER_SMOOTH_SUN
        factor += sunPairWeight[j >> 1] * dot(shading,ray);
#else
        factor += dot(shading,ray);
#endif
    }
#ifdef AETHER_SMOOTH_SUN
    return factor;
#elif defined(AETHER_ADAPTIVE_SUN)
    return factor / float(bitCount(adaptiveSunMask));
#else
    return factor / float(diskSamples.length());
#endif
}
