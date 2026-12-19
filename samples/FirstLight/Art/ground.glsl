// Forest floor: a trampled path, leaf litter along the banks and the boot prints.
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
    vec2 soil = p.xz * .53;
    float edge = abs(p.x) + .68 * (f - .5) + .26 * (noise2(st * 7.) - .5);
    float trodden = smoothstep(.13, .93, edge + .18 * fb(soil * 2.));
    float grit = fb(soil * 9.), litter = fb(vec2(p.z + p.x * .53, p.x - p.z * .53) * 3.1);
    vec3 earth = vec3(.2, .145, .095) * (.55 + .9 * grit);
    float leafy = smoothstep(.42, .62, litter);
    vec3 mulch = mix(vec3(.11, .075, .025), vec3(.2, .1, .03), leafy) * (.6 + .8 * fb(st * 11.));
    float mixSoil = clamp(trodden * .84 + .27 * noise2(st * 1.62), 0., 1.);
    s.baseColor = mix(earth * vec3(.86, .709, .54), mulch * vec3(.84, 1.04, .71), mixSoil) * (.63 + .63 * f) * 1.6;
    vec2 xy = mix(bump(soil * 6.), bump(st * 3.4), mixSoil);
    s.normal = detail(n, xy * .9, vec3(1., 0., 0.));
    float wet = clamp(1.27 - (.55 + .3 * grit) - .31 * trodden + .38 * noise2(p.xz * 4.), 0., 1.) * .63;
    s.roughness = mix(.95, .42, wet);
    s.metallic = 0.;
    float occ = 1.;
    if (distance(p.xz, feet.xy) < 1.16) {
        occ *= .53 + .47 * smoothstep(.15, .69, length(p.xz - feet.xy));
        for (int foot = 0; foot < 2; foot++) {
            vec4 sole = foot == 1 ? right : left;
            vec2 axis = vec2(sin(sole.w), -cos(sole.w));
            vec2 delta = p.xz - sole.xz;
            vec2 shoe = vec2(dot(delta, vec2(-axis.y, axis.x)), dot(delta, axis) - .051);
            shoe /= vec2(.112, .211) + .68 * sole.y;
            occ *= 1. - .91 * exp(-dot(shoe, shoe) * 1.11 - sole.y * 21.);
        }
    }
    s.occlusion = occ;
}
