float hill(vec2 p) {
    float a = 0., k = .55;
    for (int n = 0; n < 4; n++) {
        float v = noise2(p);
        v = v * v * (3. - 2. * v);
        a += k * v;
        p = vec2(p.x * 1.7 - p.y * 1.1, p.x * 1.1 + p.y * 1.7) + 9.1;
        k *= .48;
    }
    return a;
}
void vertex(inout Vertex v, VertexInput i) {
    // Broad swells reach far, and the billows on them fade out before the mesh gets too coarse for them.
    float r = length(i.local.xz), keep = 1. - smoothstep(900., 4200., r);
    vec2 p = i.local.xz * .0052 + i.time * vec2(.0011, .0005), b = i.local.xz * .0011 + i.time * .0002;
    const float e = .09;
    float size = 30. * keep * smoothstep(10., 120., r) + 6.;
    float h = hill(p), g = hill(b);
    vec2 grade = vec2(hill(p + vec2(e, 0.)) - h, hill(p + vec2(0., e)) - h) / e * .0052 * size;
    vec2 broad = vec2(hill(b + vec2(e, 0.)) - g, hill(b + vec2(0., e)) - g) / e * .0011 * 46.;
    v.position.y += (h - .52) * size + (g - .56) * 46. * smoothstep(80., 700., r);
    v.normal = normalize(vec3(-grade.x - broad.x, 1., -grade.y - broad.y));
}
