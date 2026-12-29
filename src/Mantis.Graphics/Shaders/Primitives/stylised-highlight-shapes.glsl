// Adapted from https://vgpu.sh/primitives/stylised-highlight-shapes (MIT).
vec3 mantisProjectHighlight(vec3 h, vec2 xy) {
    vec3 v = vec3(xy, h.z);
    return dot(v, v) < 1e-12 ? h : normalize(v);
}

// Return the shaped N.H in a tangent frame. Rotation back about Z leaves the result unchanged.
float mantisHighlightDot(vec3 n, vec3 tangent, vec3 l, vec3 v, vec2 shift, vec2 scale,
                         vec2 split, float angle, float square) {
    if (dot(l + v, l + v) < 1e-12) return -1.;
    vec3 u = tangent - n * dot(n, tangent);
    if (dot(u, u) < 1e-12) u = cross(abs(n.y) > .98 ? vec3(1,0,0) : vec3(0,1,0), n);
    u = normalize(u);
    vec3 h = normalize(l + v);
    h = vec3(dot(h, u), dot(h, cross(n, u)), dot(h, n));
    h = mantisProjectHighlight(h, h.xy + shift);
    vec2 r = vec2(cos(angle), sin(angle));
    h.xy = h.x * r + h.y * vec2(-r.y, r.x);
    h = mantisProjectHighlight(h, h.xy * (1. - scale));
    h = mantisProjectHighlight(h, h.xy - mix(-split, split, step(vec2(0.), h.xy)));
    float m = max(h.x * h.x, h.y * h.y);
    return mantisProjectHighlight(h, h.xy * (1. - 4. * square * m * (1. - m))).z;
}

float vgpuStylisedHighlight(vec3 n, vec3 tangent, vec3 l, vec3 v, vec2 shift, vec2 scale,
                            vec2 split, float angle, float square, float size, float width) {
    float d = mantisHighlightDot(n, tangent, l, v, shift, scale, split, angle, square) - (1. - size);
    return width > 0. ? clamp(.5 + d / width, 0., 1.) : float(d > 0.);
}

#ifndef VERTEX
float vgpuStylisedHighlight(vec3 n, vec3 tangent, vec3 l, vec3 v, vec2 shift, vec2 scale,
                            vec2 split, float angle, float square, float size) {
    float d = mantisHighlightDot(n, tangent, l, v, shift, scale, split, angle, square) - (1. - size);
    float width = fwidth(d);
    return width > 0. ? clamp(.5 + d / width, 0., 1.) : float(d > 0.);
}
#endif
