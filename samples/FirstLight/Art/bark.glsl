// Willow bark with moss on the upper faces and lichen near the ground.
// UV holds the angle around the trunk and the height in the model.
float fb(vec2 p) {
    float sum = 0., a = .51;
    for (int k = 0; k < 6; k++) { sum += a * noise2(p); p = vec2(1.68 * p.x + 1.23 * p.y, 1.68 * p.y - 1.23 * p.x) + 3.1; a *= .51; }
    return sum;
}
float fb3(vec2 p) { return .57 * noise2(p) + .29 * noise2(p * 2.07 + 3.1) + .14 * noise2(p * 4.13 + 7.7); }
// Slope of a band-limited height field, standing in for a scanned normal map.
vec2 bump(vec2 p) {
    float c = fb3(p);
    return vec2(fb3(p + vec2(.11, 0.)) - c, fb3(p + vec2(0., .11)) - c) * 9.;
}
vec3 detail(vec3 n, vec2 xy, vec3 tangent) {
    vec3 b = normalize(cross(n, tangent) + vec3(.0001));
    return normalize(n + cross(b, n) * xy.x + b * xy.y);
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = i.normal;
    vec2 st = p.xz + p.y * vec2(.57, .93);
    float f = fb(st * 2.6);
    vec2 bark = i.uv * vec2(1., 1.) + vec2(.036, .029) * fb(p.xy + 2.1 * p.z);
    vec2 coord = bark * vec2(3.2, 2.4);
    // Deep vertical furrows broken into plates.
    vec2 furrowUv = vec2(coord.x * 7., coord.y * .45 + .3 * noise2(coord * 3.));
    float ridge = fb(furrowUv);
    float furrow = smoothstep(.32, .62, ridge);
    vec3 wood = mix(vec3(.05, .04, .03), vec3(.34, .29, .23), furrow) * (.8 + .4 * noise2(coord * vec2(9., 2.)));
    float coverTone = fb(st * 3.1);
    vec3 cover = mix(vec3(.05, .08, .025), vec3(.14, .19, .06), coverTone);
    float moss = smoothstep(.49, .83, f + .3 * n.y - .079 * p.y + .25 * coverTone * .4 + .076 * noise2(st * 48.));
    vec3 base = mix(wood * vec3(.84, .77, .68), cover * vec3(.51, .72, .25) * 1.2, moss) * (.45 + .98 * f);
    float crack = fb(vec2(bark.x * 14., bark.y * 4.) + ridge * .19);
    float bloom = smoothstep(.61, .83, fb(st * 4.9) + .12 * noise2(st * 38.)) * smoothstep(6., 1., p.y);
    base = mix(base * (.46 + .95 * crack), vec3(.21, .263, .11) * (.27 + crack), bloom * .59);
    vec3 axis = normalize(vec3(n.z, .001, -n.x));
    vec2 xy = mix(bump(furrowUv) * 2.2, bump(st * 4.), moss);
    s.normal = detail(n, xy, axis);
    s.baseColor = base;
    s.roughness = mix(.82, .95, moss);
    s.metallic = 0.;
    s.occlusion = .58 + .42 * smoothstep(0., 1.7, p.y);
}
