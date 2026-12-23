// The top of a sea of clouds. The vertex function raises the large billows, and this gives them their small ones.
float puff(vec2 p) {
    float a = 0., k = .5;
    for (int n = 0; n < 4; n++) {
        float v = noise2(p);
        a += k * (1. - abs(v * 2. - 1.)) * (1. - abs(v * 2. - 1.));
        p = vec2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 5.3;
        k *= .5;
    }
    return a;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(400., 2600., away);
    vec2 q = p.xz * .021 + i.time * vec2(.004, .0015);
    float e = mix(.05, .22, far), h = puff(q);
    vec2 grade = vec2(puff(q + vec2(e, 0.)) - h, puff(q + vec2(0., e)) - h) / e;
    s.normal = normalize(i.normal - vec3(grade.x, 0., grade.y) * mix(.62, .15, far));
    s.baseColor = vec3(.86, .88, .92) * mix(.82, 1.02, h);
    s.occlusion = mix(.62, 1., smoothstep(.1, .75, h));
    s.roughness = 1.;
    s.metallic = 0.;
}
