// A 3x3 palette of periodic maps. Each tile has a one-texel wrap gutter.
// First and second each store five nibbles (NW..SE followed by substrate).
int terrainLayer(int index) {
    uint packed = uint(index < 5 ? scene.uvTransform.x : scene.uvTransform.y);
    return int((packed >> uint(4 * (index % 5))) & 15u);
}

struct TerrainSample { vec3 base; vec2 slope; vec4 mask; };

TerrainSample terrainTap(int layer, vec2 p) {
    vec2 size = vec2(textureSize(baseColor, 0));
    vec2 slot = vec2(layer % 3, layer / 3);
    vec2 st = (slot * (size / 3.0) + 1.5 + fract(p) * (size / 3.0 - 2.0)) / size;
    // Explicit level for the divergent material and projection branches.
    vec3 n = textureLod(normalMap, st, 0).rgb * 255.0 - 128.0;
    return TerrainSample(textureLod(baseColor, st, 0).rgb, n.xy / max(n.z, 1.0), textureLod(surfaceMap, st, 0));
}

TerrainSample terrainMix(TerrainSample a, TerrainSample b, float t) {
    return TerrainSample(mix(a.base,b.base,t), mix(a.slope,b.slope,t), mix(a.mask,b.mask,t));
}

// A smooth deterministic warp removes the unit-cell period without moving
// phase at a tile or material boundary. Transform relief by its Jacobian.
TerrainSample terrainPlane(vec2 p, ivec4 layers, vec2 w) {
    vec2 a = mat2(1.13,-1.47,1.71,0.83) * p;
    vec2 b = mat2(0.57,0.31,-0.43,0.71) * p;
    vec2 st = p + 0.083*sin(a) + 0.19*sin(b);
    TerrainSample s = terrainTap(layers.x, st);
    if (w.x > 0.0 && layers.y != layers.x)
        s = terrainMix(s, terrainTap(layers.y, st), w.x);
    if (w.y > 0.0 && (layers.z != layers.x || layers.w != layers.y)) {
        TerrainSample t = terrainTap(layers.z, st);
        if (w.x > 0.0 && layers.w != layers.z)
            t = terrainMix(t, terrainTap(layers.w, st), w.x);
        s = terrainMix(s, t, w.y);
    }
    s.slope += 0.083 * (s.slope * cos(a)) * mat2(1.13,-1.47,1.71,0.83)
             + 0.19 * (s.slope * cos(b)) * mat2(0.57,0.31,-0.43,0.71);
    return s;
}

void terrainSurface(vec3 n, out vec3 albedo, out vec3 shading, out vec4 mask) {
    vec3 p = worldPosition * -scene.uvTransform.z;
    vec2 dir = step(vec2(0.5), uv);
    int dx = dir.x > 0.0 ? 1 : -1;
    int dz = dir.y > 0.0 ? 3 : -3;
    ivec4 layers = ivec4(terrainLayer(4), terrainLayer(4+dx), terrainLayer(4+dz), terrainLayer(4+dx+dz));
    // Both sides evaluate the same width, including at a four-way corner.
    float width = 0.21 + 0.065 * sin(p.x*3.1 + p.z*4.6) * sin(p.z*6.7 - p.x*5.1);
    vec2 w = 0.5 * (1.0 - smoothstep(vec2(0.0), vec2(width), abs(uv-dir)));
    if (n.y < 0.01) {
        layers = ivec4(terrainLayer(9));
        w = vec2(0);
    }
    vec3 weights = n*n;
    weights /= max(dot(weights, vec3(1)), 1e-8);
    vec3 gradient = vec3(0);
    albedo = vec3(0);
    mask = vec4(0);
    if (weights.y > 0.00001) {
        TerrainSample s = terrainPlane(p.xz, layers, w);
        albedo += weights.y * s.base;
        mask += weights.y * s.mask;
        gradient.xz += weights.y * s.slope;
    }
    if (weights.x > 0.00001) {
        TerrainSample s = terrainPlane(vec2(p.z,-p.y), layers, w);
        albedo += weights.x * s.base;
        mask += weights.x * s.mask;
        gradient.zy += weights.x * vec2(s.slope.x,-s.slope.y);
    }
    if (weights.z > 0.00001) {
        TerrainSample s = terrainPlane(vec2(p.x,-p.y), layers, w);
        albedo += weights.z * s.base;
        mask += weights.z * s.mask;
        gradient.xy += weights.z * vec2(s.slope.x,-s.slope.y);
    }
    shading = n + gradient - n * dot(n, gradient);
    shading *= inversesqrt(max(dot(shading, shading), 1e-8));
}
