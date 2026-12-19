// Shale and sandstone. Mode 0 is a loose stone, 1 the cliff and ledges, with drainage
// streaks, wet faces near the pool and moss on the upper faces.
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
float tri3(vec3 p, vec3 w) { return fb3(p.zy) * w.x + fb3(p.xz) * w.y + fb3(p.xy) * w.z; }
void surface(inout Surface s, SurfaceInput i) {
    // UV1 projects the mossy rock (mode 0) or cliff face (mode 1) scan onto each face's plane.
    vec3 p = i.position, n = i.normal;
    vec3 rock = s.baseColor, mapped = s.normal;
    float rough = s.roughness, ao = s.occlusion;
    vec2 st = p.xz + p.y * vec2(.57, .93);
    float f = fb(st * 2.6);
    if (pick.x < .5) {
        float moss = smoothstep(.48, .84, f + .31 * n.y + .072 * noise2(st * 48.)) * smoothstep(.35, 1.4, abs(p.x));
        s.baseColor = rock * mix(vec3(.67, .71, .75), vec3(.68, .99, .41), moss) * (.32 + i.instance.r * .56) * 1.3;
        s.normal = normalize(n + 1.12 * (mapped - n));
        float wet = .62 - .43 * moss;
        s.roughness = mix(rough, .45, .5 * wet);
        s.metallic = 0.;
        return;
    }
    vec2 grainUv = p.xz * .043 + p.y * vec2(.031, .027);
    vec3 grain = vec3(fb3(grainUv * 9.), fb3(grainUv * 9. + 5.3), fb3(grainUv * 9. + 11.1));
    vec3 fleck = vec3(fb3(p.xy * .34 * 4.), fb3(p.zy * .34 * 4. + 2.), fb3(p.xz * 1.3));
    float minerals = dot(rock, vec3(.32, .51, .17));
    float cavity = i.instance.r > 1.6 ? clamp(i.uv.x, .06, 1.) : .58;
    vec2 drainage = vec2(p.x + .51 * p.z, -p.y);
    float streak = fb(drainage * vec2(1.44, .074) + grain.xy * .57);
    float runoff = smoothstep(.38, .82, streak + .24 * grain.z + .12 * f);
    float wet = clamp(.59 * runoff + .62 * smoothstep(1., -28., p.y) + .27 * (1. - rough), 0., 1.);
    float moss = smoothstep(.57, .84, .45 * grain.x + .38 * fleck.y + .32 * n.y + .12 * f + .12 * runoff) * smoothstep(-31., -5., p.y);
    vec3 shale = mix(vec3(.334, .386, .405), vec3(.569, .409, .289), grain.y * .76);
    float detailRock = .78 + .3 * fleck.z + .16 * fleck.x;
    vec3 stone = shale * (.021 + 2.19 * minerals) * detailRock;
    stone *= mix(.78, 1.32, smoothstep(.31, .69, grain.z)) * (1. - .68 * wet);
    vec3 cover = mix(vec3(.009, .026, .012), vec3(.084, .126, .033), fleck.x) * (.27 + 1.48 * f);
    s.baseColor = mix(stone * .85, cover, moss);
    s.normal = normalize(n + 1.41 * (mapped - n) + .18 * (fleck - .5));
    s.roughness = mix(rough, .3, .7 * wet * (1. - moss));
    s.metallic = 0.;
    s.occlusion = ao * (.18 + .9 * cavity);
    // The film lit the gorge walls with an extra cool skylight that leaves the undersides dark.
    float skylight = clamp(.22 + .73 * s.normal.y + .16 * grain.y, 0., 1.);
    s.emissive = s.baseColor * vec3(.29, .43, .56) * (.26 + .82 * skylight) * s.occlusion * .6;
}
