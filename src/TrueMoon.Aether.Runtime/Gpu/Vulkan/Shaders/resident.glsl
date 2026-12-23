// Logical triangle IDs are shared by the DDA, sky lists and both cascades.
layout(std430, set=0, binding=4) readonly buffer FixedStorage { uint words[]; } fixedGeometry;
#ifndef AETHER_UNIFIED
layout(std430, set=0, binding=5) readonly buffer LiveStorage { uint words[]; } liveGeometry;
#endif

#define READ_POSITION(src,i) uintBitsToFloat(uvec3(src.words[i],src.words[i+1u],src.words[i+2u]))
void residentTriangle(uint id, out vec3 a, out vec3 b, out vec3 c) {
    uint address = data.words[data.words[7] + id*2u];
#ifdef AETHER_UNIFIED
    a = READ_POSITION(fixedGeometry,address);
    b = READ_POSITION(fixedGeometry,address+3u);
    c = READ_POSITION(fixedGeometry,address+6u);
#else
    uint p = address & 0x7fffffffu;
    if ((address & 0x80000000u) != 0u) {
        a = READ_POSITION(fixedGeometry,p);
        b = READ_POSITION(fixedGeometry,p+3u);
        c = READ_POSITION(fixedGeometry,p+6u);
    } else {
        a = READ_POSITION(liveGeometry,p);
        b = READ_POSITION(liveGeometry,p+3u);
        c = READ_POSITION(liveGeometry,p+6u);
    }
#endif
}

#ifdef AETHER_CELL_ADDRESS
// The low 21 bits now identify a physical triangle. The split point is
// uniform for the draw. Sky lists and cascades still use residentTriangle.
void cellTriangle(uint id, out vec3 a, out vec3 b, out vec3 c) {
    uint split = data.words[data.words[7]-1u];
    if (id >= split) {
        uint p = (id-split)*10u;
        a = READ_POSITION(fixedGeometry,p);
        b = READ_POSITION(fixedGeometry,p+3u);
        c = READ_POSITION(fixedGeometry,p+6u);
    } else {
        uint p = id*10u;
        a = READ_POSITION(liveGeometry,p);
        b = READ_POSITION(liveGeometry,p+3u);
        c = READ_POSITION(liveGeometry,p+6u);
    }
}
#else
#define cellTriangle residentTriangle
#endif
#undef READ_POSITION
