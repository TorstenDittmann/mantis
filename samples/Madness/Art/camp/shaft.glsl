// A hole in the ground, drawn on a flat lid over it: each eye ray goes on below the lid until it meets the wall of the shaft, and what lies deeper is darker.
// UV is the place on the lid in metres from its middle. The shaft is a metre wide to each side.
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float wide(float a, float y) { vec2 c = vec2(cos(a), sin(a)); return .98 + .16 * (cloud(c * 1.9 + vec2(0., y * .7)) - .5) + .09 * (cloud(c * 5. + vec2(y * 2.6, 3.)) - .5); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 d = normalize(i.position - cameraPosition()); vec2 q = i.uv; float flat_ = max(length(d.xz), 1e-4), t = 0., r = .98; vec2 h = q;
    for (int k = 0; k < 4; k++) { float b = dot(q, d.xz), c = dot(q, q) - r * r, e = b * b - flat_ * flat_ * c; t = (-b + sqrt(max(e, 0.))) / (flat_ * flat_); h = q + d.xz * t; r = wide(atan(h.y, h.x), d.y * t); }
    float y = d.y * t, a = atan(h.y, h.x); vec2 n = -h / max(length(h), .001);
    float beds = noise2(vec2(y * 7. + .6 * cloud(vec2(a * 2., y)), 3.)), grain = noise2(vec2(a * 34., y * 34.)), deep = exp(y * .62), lime = smoothstep(-.7, -1.0, y + .15 * cloud(vec2(a * 3., 7.)));
    vec3 color = mix(vec3(.30, .20, .11), vec3(.34, .32, .27), lime) * (.45 + .6 * beds) * (.7 + .5 * grain);
    float e = .12; vec3 side = vec3(-n.y, 0., n.x), into = vec3(n.x, 0., n.y);
    s.normal = normalize(into + vec3(0., .55, 0.) + side * (cloud(vec2(a * 5. + e, y * 4.)) - cloud(vec2(a * 5., y * 4.))) * 3.);
    // The rope hangs down the middle.
    float near = abs(dot(q, vec2(-d.z, d.x) / flat_)), at = -dot(q, d.xz) / (flat_ * flat_);
    float rope = i.instance.a > .5 && at > 0. && at < t ? smoothstep(.017, .013, near) : 0.;
    color = mix(color, vec3(.42, .33, .20) * (.7 + .3 * sin(d.y * at * 190. + near * 120.)), rope); deep = mix(deep, exp(d.y * at * .62), rope);
    s.baseColor = color * deep * .8; s.occlusion *= deep; s.roughness = .95; s.metallic = 0.; s.alpha = 1.;
}
