// The plunge pool (mode 0) and the streams above the falls (mode 1). Pool vertices carry
// the mean strike direction, energy and distance from Water.cs, and the delayed waves of
// the impacts as a sine and cosine pair in UV.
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
    vec3 p = i.position;
    vec2 q = p.xz;
    float t = i.time * .435;
    bool pool = pick.x < .5;
    vec2 drift = pool ? vec2(.22, -.82) : vec2(-.37, -3.46);
    vec2 a = q + t * drift;
    vec3 current = vec3(fb3(a * .24 + t * .05), fb3(a * .24 + 4.1 - t * .04), fb3(a * .24 + 9.3)) - .5;
    vec3 eddies = vec3(fb3(a * 1.07 + .24 * current.xy), fb3(a * 1.07 + 3.3 - t * .2), fb3(a * 1.07 + 7.1)) - .5;
    vec2 wave = q + current.xy * .71 + eddies.yz * .19;
    vec2 capillary = vec2(noise2(wave * vec2(4.6, 9.1) + drift * t * 3.8), noise2(wave * vec2(4.6, 9.1) * 1.3 + 17.)) - .5;
    vec3 normal = normalize(vec3(.31 * capillary.x + .18 * eddies.x + .08 * current.x, 1., .42 * capillary.y + .31 * eddies.z + .12 * current.z));
    float white = 0.;
    vec3 tint;
    if (pool) {
        vec4 m = i.color;
        float boil = m.z, radius = m.w;
        float crest = dot(i.uv, vec2(sin(t * 3.36), -cos(t * 3.36)));
        float tide = sin(2.25 * radius - 4.84 * t + 1.17 * sin(.84 * p.z + .51 * p.x));
        normal = normalize(normal + vec3(m.x, 0., m.y) * (tide * .29 + .26 * boil) + boil * (capillary.xyx + eddies));
        float phase = fract(.44 * t);
        vec2 flow = m.xy * 5.41 + vec2(current.y, -current.x) * 3.17 + vec2(-.39, 1.41);
        vec2 baseUV = q + .49 * eddies.xy + current.xy * 1.3;
        float frothA = fb3((baseUV - flow * phase) * 1.53), frothB = fb3((baseUV - flow * fract(phase + .5)) * 1.53);
        float frothy = mix(frothA, frothB, abs(phase * 2. - 1.)) - .5;
        float churn = clamp(boil * 1.6 + .35 * smoothstep(9., 2., radius) * boil, 0., 1.);
        float network = 1. - smoothstep(.003, .055, abs(frothy + .6 * eddies.y + .21 * capillary.x));
        float froth = clamp(.48 + 1.41 * frothy + .49 * capillary.y + .22 * tide * boil, 0., 1.);
        white = smoothstep(.29, .93, churn * (.76 + .31 * eddies.y) + .53 * froth - .27);
        white += network * (.042 + .73 * churn) * (.47 + .73 * froth) * .6;
        white += smoothstep(.53, 1.24, tide + .64 * frothy + .31 * eddies.z) * (.26 + .87 * boil) * smoothstep(13., 4., radius);
        white += smoothstep(.59, .85, froth + .27 * current.z) * (.26 + .57 * churn) * .5;
        white += crest * boil * .3;
        float depth = clamp(.48 + .39 * current.y + .39 * churn, 0., 1.);
        tint = mix(vec3(.001, .016, .026), vec3(.004, .135, .129), depth) + .071 * churn;
    } else {
        float creek = smoothstep(-9., -10., p.y);
        float brink = max(smoothstep(.28, .0, i.uv.y), creek);
        float foam = fb(a * 1.28 + eddies.xy * .48 + current.xy * 1.5);
        float rapids = smoothstep(.57, .83, foam + .31 * eddies.z + .12 * brink);
        white = rapids * (.39 + .61 * brink) + .29 * brink * foam + .18 * creek;
        tint = vec3(.012, .035, .03) * (.67 + .51 * brink);
    }
    white = clamp(white, 0., 1.);
    s.normal = normalize(mix(normal, vec3(0., 1., 0.), white * .6));
    s.baseColor = mix(tint, vec3(.48, .71, .76) * .9, white);
    s.metallic = 0.;
    s.roughness = mix(.04, .7, white);
    s.occlusion = 1.;
}
