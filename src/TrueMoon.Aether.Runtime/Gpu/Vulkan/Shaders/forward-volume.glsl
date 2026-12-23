// Optional box immediately before the environment, selected by flag 2.
// All positions, extinction and contact distances use the same world units as DDA.
float volumeWeight(vec3 relative, vec3 extent) {
    vec3 q = abs(relative) / extent;
    return 1.0 - smoothstep(.72, 1.0, max(q.x, max(q.y,q.z)));
}

// Screen-space horizon integration for an orthographic view. Positive z points
// toward the viewer. Keep the four slice planes stable across frames.
float gtaoHorizon(uint base, ivec2 size, ivec2 stepPx, float pitch, float dzScale,
                  float radius, float tangentCos) {
    float horizon = tangentCos;
    int previous = 0;
    for (int j=0; j<6; ++j) {
        float t = float(j)/6.0;
        int offset = max(previous+1, int(round(1.0+t*t*radius/pitch)));
        float along = pitch*float(offset);
        if (along >= radius) break;
        previous = offset;
        ivec2 p = ivec2(gl_FragCoord.xy) + offset*stepPx;
        if (any(lessThan(p,ivec2(0))) || any(greaterThanEqual(p,size))) break;
        float z = uintBitsToFloat(depthMap.pixels[base+uint(p.y*size.x+p.x)]);
        if (z >= 1.0) continue;
        float dz = (z-gl_FragCoord.z)*dzScale;
        float d = length(vec2(along,dz));
        // Reject unrelated foreground layers. A small slope bias avoids flat-face acne.
        float weight = 1.0-smoothstep(.35*radius,radius,d);
        horizon = max(horizon,mix(tangentCos,dz/d-.005,weight));
    }
    return acos(clamp(horizon,-1.0,1.0));
}

float screenGtao(uint box, vec3 n, float radius) {
    ivec2 size = ivec2(data.words[box-3u],data.words[box-2u]);
    uint base = data.words[box-1u], c = data.words[11];
    mat3 rows = transpose(mat3(readVector(c),readVector(c+4u),readVector(c+8u)));
    vec3 eye = normalize(readVector(c+16u));
    float dzScale = 1.0/dot(rows[2],eye);
    vec3 px = rows[0]*(2.0/(float(size.x)*dot(rows[0],rows[0])));
    vec3 py = rows[1]*(2.0/(float(size.y)*dot(rows[1],rows[1])));
    const ivec2 steps[4] = ivec2[4](ivec2(1,0),ivec2(1,1),ivec2(0,1),ivec2(-1,1));
    float lit = 0.0, openSum = 0.0;
    for (int i=0; i<4; ++i) {
        ivec2 stepPx = steps[i];
        vec3 axis = px*float(stepPx.x)+py*float(stepPx.y);
        float pitch = length(axis);
        vec2 projected = vec2(max(0.0,dot(n,eye)),dot(n,axis)/pitch);
        float len = length(projected);
        if (len < 1e-5) continue;
        float a = atan(projected.y,projected.x);
        float sinA = projected.y/len;
        float hi = gtaoHorizon(base,size,stepPx,pitch,dzScale,radius,-sinA);
        float lo = -gtaoHorizon(base,size,-stepPx,pitch,dzScale,radius,sinA);
        // Analytic cosine integral over the two visible arcs, normalized by
        // the unobstructed integral of the same projected normal.
        lit += .25*(2.0*(projected.x+(hi+lo)*projected.y)-len*(cos(2.0*hi-a)+cos(2.0*lo-a)));
        openSum += projected.x+a*projected.y;
    }
    return openSum > 0.0 ? clamp(lit/openSum,0.0,1.0) : 1.0;
}

float localOcclusion(uint box, vec3 origin, vec3 n) {
    float amount = uintBitsToFloat(data.words[box+10u]);
    if (amount <= 0.0) return 1.0;
    amount *= volumeWeight(origin-readVector(box),readVector(box+3u));
    if (amount <= 0.0) return 1.0;
    float radius = uintBitsToFloat(data.words[box+11u]);
    if ((data.words[box+16u]&4u) != 0u) return mix(1.0,screenGtao(box,n,radius),amount);
    vec3 u = normalize(cross(n,abs(n.y) < .9 ? vec3(0,1,0) : vec3(0,0,1)));
    vec3 v = cross(n,u);
    float sum = 0.0;
    for (int i=0; i<4; ++i) {
        vec3 axis = i<2 ? u : v;
        vec3 dir = .28*n + ((i&1)==0 ? .96 : -.96)*axis;
        RayHit hit = traceRay(origin,dir,0.0,radius,false);
        if (hit.index != noTriangle) sum += 1.0-smoothstep(0.0,radius,hit.distance);
    }
    return 1.0 - .25 * amount * sum;
}

// Compare before interpolating to avoid drawing a band between a leaf and
// the ground. Clamp the footprint even on small diagnostic cascade maps.
float volumeFilter(uint offset, int side, vec2 st, float z) {
    ivec2 at = ivec2(floor(st));
    vec2 f = fract(st);
    ivec2 a = clamp(at,ivec2(0),ivec2(side-1));
    ivec2 b = clamp(at+1,ivec2(0),ivec2(side-1));
    vec4 lit = step(vec4(blocker(offset,side,a),blocker(offset,side,ivec2(b.x,a.y)),
                         blocker(offset,side,ivec2(a.x,b.y)),blocker(offset,side,b)),vec4(z+.002));
    return mix(mix(lit.x,lit.y,f.x),mix(lit.z,lit.w,f.x),f.y);
}

// A scattering sample has no receiver plane. Keep the two cascades and
// their overlap in the same world basis as shaded surfaces.
float volumeSun(vec3 point, vec3 toward, bool filtered) {
#ifdef AETHER_SUN_DIRECT
    return openRay(point,toward);
#endif
    uint h = data.words[9];
#ifdef AETHER_SUN_COUNTERS
    if (forceSunRay()) {
        sunRequest(sunVolume,sunForced);
        sunAdd(sunVolume,sunRays,1u);
        return openRay(point,toward);
    }
#endif
    if (h != 0u) {
        vec3 p = transpose(mat3(readVector(h+2),readVector(h+5),readVector(h+8))) * point;
        int side = int(data.words[h+1]);
        float weight = 0.0, inner = 0.0;
        for (uint level=0u; level<data.words[h]; ++level) {
            vec3 grid = readVector(h+11u+3u*level);
            vec2 d = p.xy/grid.z - grid.xy;
            float edge = max(abs(d.x),abs(d.y)) / (float(side)*.5);
            if (edge >= .98) continue;
            ivec2 pixel = ivec2(d + vec2(float(side)*.5));
            uint offset = level*uint(side*side);
            float visible = filtered ? volumeFilter(offset,side,d+vec2(float(side)*.5-.5),p.z)
                                     : float(blocker(offset,side,pixel) <= p.z+.002);
            if (level+1u==data.words[h] || edge<=.85) {
#ifdef AETHER_SUN_COUNTERS
                sunRequest(sunVolume,level==0u ? sunInner : sunOuter);
#endif
                return mix(visible,inner,weight);
            }
            weight = 1.0 - smoothstep(.85,.98,edge);
            inner = visible;
        }
    }
#ifdef AETHER_SUN_COUNTERS
    sunRequest(sunVolume,sunOutside);
    sunAdd(sunVolume,sunRays,1u);
#endif
    return openRay(point,toward);
}

vec3 localScattering(uint config, uint env, vec3 surface) {
    uint box = env-12u;
    float density = uintBitsToFloat(data.words[box+9u]);
    if (density <= 0.0) return surface;
    vec3 center = readVector(box), extent = readVector(box+3u);
    vec3 ray = readVector(config+16u);
    bool perspective = data.words[config+19u] != 0u;
    if (perspective) ray -= worldPosition;
    float start = 0.0, end = perspective ? length(ray) : 1e20;
    ray = normalize(ray);
    if (!clipGrid(worldPosition,ray,center-extent,center+extent,start,end) || end<=start) return surface;
    bool sun = data.words[env+6u] > 0u;
    vec3 axis = sun ? readVector(env+7u) : vec3(0);
    vec3 beam = sun ? readVector(env+10u) : vec3(0);
    vec3 sky = readVector(env)*.38;
    vec3 tint = readVector(box+6u);
    uint flags = data.words[env+4u];
    bool shafts = (flags & 8u) != 0u;
    vec3 air = vec3(.46,0,1);
    if (shafts) {
        air = readVector(box-3u-((flags & 4u) != 0u ? 3u : 0u));
        // Mild forward scattering. Incoming sunlight travels opposite to axis.
        const float g = .24;
        float denom = 1.0+g*g+2.0*g*clamp(dot(axis,ray),-1.0,1.0);
        beam *= (1.0-g*g)/(denom*sqrt(denom));
        sky *= .5;
    }
    int steps = shafts ? 24 : 12;
    float ds = (end-start)/float(steps);
    // Back-to-front compositing from the actual opaque fragment to the eye.
    for (int i=0; i<steps; ++i) {
        vec3 p = worldPosition + ray*(start+(float(i)+.5)*ds);
        float sigma = density*volumeWeight(p-center,extent);
        if (sigma<=0.0) continue;
        vec3 light = sky;
        if (shafts) sigma *= exp(-air.y*max(0.0,p.y-center.y+extent.y));
        if (sun && air.x>0.0) {
            float visible = 1.0;
            if (air.z>0.0) visible = volumeSun(p,axis,shafts);
            light += beam*air.x*mix(1.0,visible,air.z);
        }
        surface = mix(tint*light,surface,exp(-sigma*ds));
    }
    return surface;
}
