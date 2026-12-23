float hill(vec2 p) {
    float v = noise2(p), w = noise2(p * 2.3 + 11.);
    return (1. - abs(v * 2. - 1.)) * .7 + (1. - abs(w * 2. - 1.)) * .3;
}
void vertex(inout Vertex v, VertexInput i) {
    vec2 p = i.local.xz * .0068 + i.time * vec2(.0011, .0005);
    const float e = .06;
    float h = hill(p), size = 15.;
    vec2 grade = vec2(hill(p + vec2(e, 0.)) - h, hill(p + vec2(0., e)) - h) / e * .0068 * size;
    v.position.y += (h - .5) * size;
    v.normal = normalize(vec3(-grade.x, 1., -grade.y));
}
