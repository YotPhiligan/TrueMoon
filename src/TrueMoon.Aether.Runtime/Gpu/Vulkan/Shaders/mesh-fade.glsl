// Same screen-space pattern on every layer so overlapping masks keep the same openings.
void applyMeshFade(float fade) {
    if (fade <= 0.0) return;
    const int bayer[16] = int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
    ivec2 cell = ivec2(gl_FragCoord.xy) & 3;
    if (fade * 16.0 > float(bayer[cell.x + 4 * cell.y]) + 0.5) discard;
}
