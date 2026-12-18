// Fallen and drifting beech leaves. Mode 1 is lit in the air, 0 lies on the ground.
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
    vec3 m = vec3(i.uv, i.instance.r);
    float speck = fb(m.xy * 27. + m.z);
    float vein = smoothstep(.011, .001, abs(m.x));
    vec3 base = mix(vec3(.087, .024, .005), vec3(.43, .179, .026), m.z) * (.34 + .87 * speck + .21 * vein);
    s.baseColor = base;
    s.roughness = .7;
    s.metallic = 0.;
    s.emissive = base * pick.x;
}
