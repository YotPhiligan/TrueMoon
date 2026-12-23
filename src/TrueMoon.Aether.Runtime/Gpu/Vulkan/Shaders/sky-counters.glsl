// Diagnostic variants only. Five directions, 48 fields, 64 shards per field.
// The frame slot clears this tail with the maps and copies it after graphics.
// The layout is mirrored in VulkanSkyCounters.cs. Field 31 flags counter wrap.
uint skyCounterBase(uint ray, uint shard) {
    return uint(depthMap.pixels.length()) - 5u*48u*64u + ray*48u*64u + (shard & 63u);
}

void skyAdd(uint base, uint field, uint value) {
    if (value == 0u) return;
    uint old = atomicAdd(depthMap.pixels[base+64u*field],value);
    if (old > 0xffffffffu-value) atomicOr(depthMap.pixels[base+64u*31u],1u);
}
