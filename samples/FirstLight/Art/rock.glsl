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
    vec3 p = i.position, n = i.normal;
    vec2 st = p.xz + p.y * vec2(.57, .93);
    float f = fb(st * 2.6);
    vec3 w = pow(abs(n), vec3(3.)); w /= max(.001, w.x + w.y + w.z);
    if (pick.x < .5) {
        vec3 q = p * 1.9;
        float tone = tri3(q, w), fine = tri3(q * 4.1, w);
        vec3 rock = mix(vec3(.16, .16, .15), vec3(.42, .41, .38), tone) * (.75 + .5 * fine);
        float moss = smoothstep(.48, .84, f + .31 * n.y + .072 * noise2(st * 48.)) * smoothstep(.35, 1.4, abs(p.x));
        s.baseColor = rock * mix(vec3(.67, .71, .75), vec3(.68, .99, .41) * .6, moss) * (.32 + i.instance.r * .56) * 1.5;
        vec3 chip = vec3(0., bump(q.zy * 3.).yx) * w.x + vec3(bump(q.xz * 3.), 0.).xzy * w.y + vec3(bump(q.xy * 3.), 0.) * w.z;
        s.normal = normalize(n + chip * .8);
        float wet = .62 - .43 * moss;
        s.roughness = mix(.9, .45, wet);
        s.metallic = 0.;
        return;
    }
    vec3 w4 = pow(abs(n), vec3(3.65)); w4 /= max(.001, w4.x + w4.y + w4.z);
    vec2 bed = vec2(p.x, -p.y - .108 * p.x + .31 * sin(.48 * p.x) + .09 * sin(1.2 * p.x + .34 * p.y));
    vec2 side = vec2(p.z, -p.y - .108 * p.z + .31 * sin(.48 * p.z) + .09 * sin(1.2 * p.z + .34 * p.y));
    float strata = fb(bed * vec2(.5, 1.3)) * w4.z + fb(side * vec2(.5, 1.3)) * w4.x + fb(p.xz * .9) * w4.y;
    vec2 grainUv = p.xz * .043 + p.y * vec2(.031, .027);
    vec3 grain = vec3(fb3(grainUv * 9.), fb3(grainUv * 9. + 5.3), fb3(grainUv * 9. + 11.1));
    vec3 fleck = vec3(fb3(p.xy * .34 * 4.), fb3(p.zy * .34 * 4. + 2.), fb3(p.xz * 1.3));
    float minerals = .14 + .22 * strata;
    float cavity = i.instance.r > 1.6 ? clamp(i.uv.x, .06, 1.) : .58;
    vec2 drainage = vec2(p.x + .51 * p.z, -p.y);
    float streak = fb(drainage * vec2(1.44, .074) + grain.xy * .57);
    float runoff = smoothstep(.38, .82, streak + .24 * grain.z + .12 * f);
    float rough = .55 + .3 * strata;
    float wet = clamp(.59 * runoff + .62 * smoothstep(1., -28., p.y) + .27 * (1. - rough), 0., 1.);
    float moss = smoothstep(.57, .84, .45 * grain.x + .38 * fleck.y + .32 * n.y + .12 * f + .12 * runoff) * smoothstep(-31., -5., p.y);
    vec3 shale = mix(vec3(.334, .386, .405), vec3(.569, .409, .289), grain.y * .76);
    vec3 stone = shale * (.021 + 2.19 * minerals) * (.6 + .5 * fleck.x);
    stone *= mix(.78, 1.32, smoothstep(.31, .69, grain.z)) * (1. - .68 * wet);
    vec3 cover = mix(vec3(.009, .026, .012), vec3(.084, .126, .033), fleck.x) * (.27 + 1.48 * f);
    s.baseColor = mix(stone, cover * 1.6, moss);
    vec3 micro = vec3(bump(bed * vec2(1.1, 1.6)), 0.) * w4.z + vec3(0., bump(side * vec2(1.1, 1.6))).zyx * w4.x
        + vec3(bump(p.xz * .9), 0.).xzy * w4.y;
    s.normal = normalize(n + 1.1 * micro + .18 * (fleck - .5));
    s.roughness = mix(rough, .18, wet * (1. - moss));
    s.metallic = 0.;
    s.occlusion = (.18 + .9 * cavity) * (.75 + .25 * strata);
}
