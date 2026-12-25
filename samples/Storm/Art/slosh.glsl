// Water in the hold. The mesh is one meter wide and lies over 25 by 18 meters of floor from x 28, z -9. The instance holds the
// place of the surge, the depth, and how the water leans. Below.cs has the same heights for what floats.
float bilgeAt(vec2 p, vec4 w, float t) {
    float behind = p.x - w.x, back = 56. - w.x;
    float h = w.y + w.z * (p.x - 40.5) + w.w * p.y + .035 * sin(p.x * 1.3 + t * 2.1) + .03 * sin(p.y * 1.7 - t * 2.6 + p.x * .4);
    h += .95 * smoothstep(-.9, .3, behind) * exp(-max(behind, 0.) / 2.6);
    if (w.x < 28.) h += .42 * exp(-abs(p.x - back) / 2.4) * smoothstep(6., 28., w.x);
    return h;
}

void vertex(inout Vertex v, VertexInput i) {
    vec2 p = vec2(28., -9.) + i.local.xz * vec2(25., 18.);
    float h = bilgeAt(p, i.instance, i.time), e = .15;
    vec3 up = normalize(i.transform[1].xyz);
    v.position += up * h;
    vec2 slope = vec2(bilgeAt(p + vec2(e, 0.), i.instance, i.time) - h, bilgeAt(p + vec2(0., e), i.instance, i.time) - h) / e;
    v.normal = normalize(up - normalize(i.transform[0].xyz) * slope.x - normalize(i.transform[2].xyz) * slope.y);
    float behind = p.x - i.instance.x;
    v.color = vec4(p, smoothstep(-1., -.1, behind) * exp(-max(behind, 0.) / 3.4), 1.);
}
