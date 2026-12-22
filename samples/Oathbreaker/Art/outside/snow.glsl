// Ground under snow: frozen earth or setts, and snow that lies deep, thin or trodden.
//   vertex color  x light that reaches the point, y how deep the snow lies (0 bare, 1 deep), z 0 for earth and 1 for paving, w how open it lies to the sky
//   earth  rgb of the ground, roughness
//   white  rgb of the snow, strength of its ripples
//   setts  length and width of a paving stone in metres, how much the joints show, how muddy the thin snow is
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float open = i.color.x, deep = i.color.y, paved = i.color.z, sky = i.color.w, away = distance(p, cameraPosition()), close = smoothstep(30., 8., away);
    vec4 a = texture(cliff, p.xz / 2.3), b = texture(ashlar, p.zx / .8), c = texture(cliff, p.zx / 11.);
    // Setts lie in rows across the way, each a little out of line.
    vec2 q = vec2(p.x / setts.x, p.z / setts.y); float row = floor(q.y); q.x += .5 * mod(row, 2.) + .21 * sin(row * 7.3); vec2 cell = vec2(floor(q.x), row), f = fract(q) - .5;
    float h1 = hash21(cell), h2 = hash21(cell + 17.3); vec2 d = .5 - abs(f); float rim = min(d.x * setts.x, d.y * setts.y) - .012 * noise2(p.xz * 23.);
    float stone = paved * smoothstep(.006, .035, rim), crown = clamp(rim / .09, 0., 1.);
    vec3 lean = vec3((h1 - .5) * .16 + f.x * .22 * (1. - crown), 0., (h2 - .5) * .16 + f.y * .22 * (1. - crown)) * stone;
    float relief = mix(a.b, .30 + .35 * crown + .35 * b.b + .22 * (h1 - .5), paved);
    vec3 color = earth.rgb * (.45 + .8 * a.a) * (.55 + .7 * relief); color = mix(color, vec3(.13, .128, .125) * (.65 + .7 * h2) * (.6 + .6 * b.b), stone); color *= mix(1., .45, paved * (1. - stone));
    vec3 slope = mix(vec3(a.x * 2. - 1., 0., a.y * 2. - 1.) * .8, vec3(b.x * 2. - 1., 0., b.y * 2. - 1.) * .55 - lean * 1.6, paved);

    // Snow fills what lies low first.
    float cover = sky * smoothstep(.0, .24, deep * 1.25 - .62 * relief * (1. - .6 * smoothstep(.55, .9, deep)) + .34 * (noise2(p.xz * 1.7) - .5) + .20 * (noise2(p.xz * 6.1) - .5));
    float drift = noise2(p.xz * vec2(.55, 1.6) + 3.) * .6 + noise2(p.xz * vec2(1.9, 5.3)) * .4; const float e = .06;
    vec2 at = p.xz; float r0 = noise2(at * vec2(1.1, 2.3)) + .5 * noise2(at * 13.);
    vec2 ripple = vec2(noise2((at + vec2(e, 0.)) * vec2(1.1, 2.3)) + .5 * noise2((at + vec2(e, 0.)) * 13.) - r0, noise2((at + vec2(0., e)) * vec2(1.1, 2.3)) + .5 * noise2((at + vec2(0., e)) * 13.) - r0) / e;
    vec3 crust = vec3(ripple.x, 0., ripple.y) * .017 * white.w * (.25 + .75 * close) + .10 * vec3(c.x * 2. - 1., 0., c.y * 2. - 1.) + .05 * close * vec3(b.x * 2. - 1., 0., b.y * 2. - 1.);
    vec3 snow = white.rgb * (.90 + .14 * drift); snow = mix(snow, earth.rgb * 2.2 + .10, setts.w * smoothstep(.75, .2, deep) * (.4 + .5 * a.a));
    s.baseColor = mix(color, snow, cover); s.alpha = 1.; s.metallic = 0.;
    s.roughness = mix(mix(earth.w, .55 + .3 * b.b, stone), .78, cover);
    s.normal = normalize(n - mix(slope * (1. - .5 * cover), crust, cover));
    s.occlusion = open * mix(.5 + .6 * relief, 1., cover);
}
