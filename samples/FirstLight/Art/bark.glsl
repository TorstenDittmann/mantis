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
    // The map gives the willow bark scan in UV1. Moss and lichen grow over it.
    vec3 p = i.position, n = i.normal;
    vec3 wood = s.baseColor, woodNormal = s.normal;
    float woodRough = s.roughness;
    // Grow moss in the plane of each face. A projection sheared by height stretched it into
    // long diagonal streaks down the steep trunks.
    vec2 side = normalize(n.xz + vec2(1e-4, 0.));
    vec2 st = abs(n.y) > .75 ? p.xz : vec2(dot(p.xz, vec2(-side.y, side.x)), p.y);
    float f = fb(st * 2.6);
    float coverTone = fb(st * 3.1);
    vec3 cover = mix(vec3(.05, .08, .025), vec3(.14, .19, .06), coverTone) * 1.2;
    float moss = smoothstep(.49, .83, f + .3 * n.y - .079 * p.y + .25 * cover.g + .076 * noise2(st * 48.));
    vec3 base = mix(wood * vec3(.84, .77, .68), cover * vec3(.51, .72, .25), moss) * (.45 + .98 * f);
    float crack = fb(vec2(i.uv.x * 22., i.uv.y * 7.4) + .19 * (woodNormal.xz - n.xz));
    float bloom = smoothstep(.61, .83, fb(st * 4.9) + .12 * noise2(st * 38.)) * smoothstep(6., 1., p.y);
    base = mix(base * (.46 + .95 * crack), vec3(.21, .263, .11) * (.27 + crack), bloom * .59);
    vec3 axis = normalize(vec3(n.z, .001, -n.x));
    s.normal = normalize(mix(n + 1.38 * (woodNormal - n), detail(n, bump(st * 4.), axis), moss));
    s.baseColor = base;
    s.roughness = mix(woodRough, .95, moss);
    s.metallic = 0.;
    s.occlusion *= .58 + .42 * smoothstep(0., 1.7, p.y);
}
