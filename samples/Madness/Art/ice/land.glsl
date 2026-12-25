// The ground: black volcanic gravel, wind-packed snow and rock, by the colour of the vertices (r is snow, g is ice that the wind has swept).
//   span  metres of the picture of stones, metres of the coarse and the fine snow, height of the relief
//   tone  colour of the stones, and how wet the shore is
vec3 raised(vec3 n, vec3 p, float across, float down) {
    vec3 dx = dFdx(p), dy = dFdy(p), a = cross(dy, n), b = cross(n, dx);
    float det = dot(dx, a);
    return normalize(abs(det) * n - sign(det) * (across * a + down * b));
}
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define SNOW(p) (texture(crust, (p) / span.y).b * .20 + texture(crust, turned(p) / span.z).b * .035)
#define STONE(p) (texture(rock, (p) / span.x).a * .09)

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz, across = dFdx(p), down = dFdy(p);
    float pixel = max(length(across), length(down)), near = 1. - smoothstep(.03, .35, pixel);
    vec4 stone = texture(rock, p / span.x), far = texture(rock, turned(p) / (span.x * 6.1));
    vec4 drift = texture(crust, p / span.y), fine = texture(crust, turned(p) / span.z);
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
    s.occlusion *= mix(mix(1., .45 + .55 * stone.a, near), .88 + .12 * drift.b, snow);
    s.metallic = 0.;
    // Ice that the wind has swept: one looks into it, on sheets of old cracks, and grains of snow lie in streaks on it.
    if (i.color.g > .02) {
        float streak = noise2(vec2(p.x * 1.9 + noise2(p * .5) * 2., p.y * .22)), bare = smoothstep(.30, .55, i.color.g + (patchy - .5) * .45 + (drift.b - .5) * .5) * (1. - .8 * smoothstep(.62, .80, streak));
        vec2 slant = i.view.xz / max(.25, i.view.y); vec4 top = texture(within, p / 5.3), low = texture(within, (turned(p) - slant * .35) / 3.7), deep = texture(within, (p - slant * 1.1) / 9.1);
        vec3 ice = mix(vec3(.035, .115, .19), vec3(.10, .25, .36), low.g * .6 + deep.g * .5); ice = mix(ice, vec3(.50, .66, .74), clamp(top.r * .85 + low.r * .45 + deep.r * .25, 0., 1.)); ice += vec3(.16, .20, .22) * low.a * .5;
        s.baseColor = mix(s.baseColor, ice, bare); s.roughness = mix(s.roughness, .10 + .22 * top.g + .3 * top.r, bare); s.occlusion = mix(s.occlusion, 1., bare); s.specular = .5;
        s.normal = normalize(mix(n, normalize(i.normal + vec3(top.b - .4, 0., low.b - .4) * .10), bare));
    }
}
