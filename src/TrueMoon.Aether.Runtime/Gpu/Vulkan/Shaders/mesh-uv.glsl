// The same interpolated UV drives color, normal and the derivative-based tangent frame.
vec2 instanceUv(vec2 p, vec4 transform) {
    int turns = int(transform.z);
    if (turns == 1) p = vec2(1.0 - p.y, p.x);
    if (turns == 2) p = 1.0 - p;
    if (turns == 3) p = vec2(p.y, 1.0 - p.x);
    return p + transform.xy;
}
