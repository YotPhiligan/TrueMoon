// Mutually exclusive with the sky diagnostics. Reuse the same five sharded
// rows at the end of the depth allocation. See VulkanSunCounters.Decode.
const uint sunInner=1u, sunOuter=2u, sunOutside=3u, sunGrazing=4u;
const uint sunEdge=5u, sunForced=6u, sunRays=7u, sunBack=8u, sunSpecular=11u, sunVolume=4u;
uint sunResult;
bool forceSunRay() { return (data.words[data.words[8]+4u] & 2048u) != 0u; }
uint sunReceiver() {
#ifdef AETHER_TEXTURED
    if (scene.uvTransform.z < 0.0) return 0u;
    if (fract(scene.surface.w)>0.0) return uv.y >= .5 ? 1u : 2u;
#endif
    return 3u;
}
void sunAdd(uint row, uint field, uint value) {
    uint shard = uint(gl_FragCoord.x) + 17u*uint(gl_FragCoord.y);
    skyAdd(skyCounterBase(row,shard),field,value);
}
void sunRequest(uint row, uint result) {
    sunAdd(row,0u,1u);
    sunAdd(row,result,1u);
}
