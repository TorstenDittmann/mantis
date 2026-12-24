// The top of a sea of clouds. The vertex function raises the large billows, and this gives them their small ones and lets the
// light through where they are thin.
float puff(vec2 p) {
    float a = 0., k = .5;
    for (int n = 0; n < 5; n++) {
        float v = 1. - abs(noise2(p) * 2. - 1.);
        a += k * v * v;
        p = vec2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 5.3;
        k *= .5;
    }
    return a;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(500., 3500., away);
    vec2 q = p.xz * .0125 + i.time * vec2(.0030, .0011);
    q += .35 * vec2(noise2(q * .8 + 3.), noise2(q * .8 + 17.));
    float e = mix(.03, .16, far), h = puff(q);
    vec2 grade = vec2(puff(q + vec2(e, 0.)) - h, puff(q + vec2(0., e)) - h) / e;
    vec3 n = normalize(i.normal - vec3(grade.x, 0., grade.y) * mix(.34, .10, far));
    s.normal = n;
    // Vapor glows where the sun is behind it, and its hollows only see the sky.
    float toward = max(dot(-i.view, sunward.xyz), 0.), thin = smoothstep(.15, .7, h);
    s.baseColor = vec3(.87, .89, .93) * mix(.72, 1.02, thin);
    s.scatter = vec3(.5, .46, .42) * (.5 + .5 * thin) * (1. + pow(toward, 6.));
    s.occlusion = mix(.5, 1., smoothstep(.05, .7, h));
    s.roughness = 1.;
    s.metallic = 0.;
}
