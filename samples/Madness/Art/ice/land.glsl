// The ground: black volcanic gravel, wind-packed snow and rock, by the colour of the vertices (r is snow).
//   span  metres of one photograph of stones, metres of the coarse and the fine snow, height of the relief
//   tone  colour of the stones, and how wet the shore is
vec3 raised(vec3 n, vec3 p, float across, float down) {
    vec3 dx = dFdx(p), dy = dFdy(p), a = cross(dy, n), b = cross(n, dx);
    float det = dot(dx, a);
    return normalize(abs(det) * n - sign(det) * (across * a + down * b));
}
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define SNOW(p) (texture(grain, (p) / span.y).g * .22 + texture(grain, turned(p) / span.z).r * .04)
#define STONE(p) (texture(rock, (p) / span.x).a * .09)

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz, across = dFdx(p), down = dFdy(p);
    float pixel = max(length(across), length(down)), near = 1. - smoothstep(.03, .35, pixel);
    vec4 stone = texture(rock, p / span.x), far = texture(rock, turned(p) / (span.x * 6.1));
    vec4 drift = texture(grain, p / span.y), fine = texture(grain, turned(p) / span.z);
    float patchy = noise2(p * .13) * .55 + noise2(p * .61) * .45;
    // Snow stays between the stones first.
    float snow = smoothstep(.42, .60, i.color.r + (patchy - .5) * .7 * step(.03, i.color.r) * step(i.color.r, .97) - (stone.a - .5) * .5 * (1. - i.color.r));

    float hs = SNOW(p), hr = STONE(p);
    float dx = mix(STONE(p + across) - hr, SNOW(p + across) - hs, snow), dy = mix(STONE(p + down) - hr, SNOW(p + down) - hs, snow);
    vec3 n = raised(i.normal, i.position, dx * span.w, dy * span.w);

    vec3 mixed = mix(stone.rgb, far.rgb, .45);
    vec3 pebbles = mix(vec3(dot(mixed, vec3(.3, .6, .1))), mixed, .25) * tone.rgb * (.55 + .9 * patchy);
    float wet = tone.a * (1. - smoothstep(.1, .9, i.position.y + patchy * .4));
    pebbles *= 1. - .55 * wet;
    vec3 white = vec3(.86, .885, .925) * (.94 + .08 * patchy) * mix(1., .92 + .1 * fine.b, near);
    s.baseColor = mix(pebbles, white, snow);
    s.roughness = mix(mix(.88, .28, wet), .84, snow);
    vec2 cell = floor(p * 260.);
    float spark = step(.9975, hash21(cell)) * snow * (1. - smoothstep(.0015, .006, pixel));
    n = normalize(n + spark * (vec3(hash21(cell + 7.), hash21(cell + 19.), hash21(cell + 31.)) - .5) * 1.4);
    s.roughness = mix(s.roughness, .12, spark);
    s.normal = n;
    s.occlusion *= mix(mix(1., .45 + .55 * stone.a, near), .88 + .12 * drift.g, snow);
    s.metallic = 0.;
}
