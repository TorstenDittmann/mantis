// Ground under snow: frozen earth or setts, and snow that lies deep, thin or trodden.
//   vertex color  x light that reaches the point, y how deep the snow lies (0 bare, 1 deep), z 0 for earth and 1 for paving, w how open it lies to the sky
//   earth  rgb of the ground, roughness
//   white  rgb of the snow, strength of its ripples
//   uv     metres from the middle of the trodden way and along it, zero where nobody walked
//   trail  half the gauge of the wheels, the Z beyond which they ran, length of a stride, depth of a boot print in metres
//   setts  length and width of a paving stone in metres, how much the joints show, how muddy the thin snow is
// How deep a boot or a wheel has pressed the snow, 0 to 1. The rim that it pushed up is negative.
float boot(vec2 q) {
    float sole = length(q * vec2(1., .42) - vec2(0., .022)) - .047, heel = length(q * vec2(1., .92) + vec2(0., .098)) - .038, d = min(sole, heel);
    return smoothstep(.012, -.026, d) - .10 * smoothstep(.055, .0, abs(d - .030));
}
float walker(vec2 u, float shift, float stride, float way) {
    float k = floor(u.y / stride), side = mod(k, 2.) * 2. - 1., h = hash21(vec2(k, shift)); if (h > .93) return 0.;
    vec2 q = vec2(u.x - shift - .34 * (noise2(vec2(k * .13, shift * 9.)) - .5) - side * .115, (u.y - (k + .5 + .16 * (h - .5)) * stride) * way); float turn = (side * .16 + .3 * (h - .5)) * way; q = vec2(q.x * cos(turn) - q.y * sin(turn), q.x * sin(turn) + q.y * cos(turn));
    return boot(q + .010 * vec2(noise2(u * 31.) - .5, noise2(u.yx * 27.) - .5)) * (.35 + .75 * hash21(vec2(k, shift + 3.)));
}
float pressed(vec2 u, float wheels) {
    float print = walker(u, -.18, trail.z, 1.); float other = walker(u + vec2(0., 31.), .36, trail.z * .91, -1.), third = walker(u + vec2(0., 57.), -.62, trail.z * 1.12, 1.);
    float d = print; if (abs(other) > abs(d)) d = other; if (abs(third) > abs(d)) d = third;
    float off = abs(u.x - .26 * (noise2(vec2(u.y * .31, 4.)) - .5) - .07 * (noise2(vec2(u.y * 1.3, 9.)) - .5)) - trail.x, rut = smoothstep(.090, .020, abs(off) + .035 * (noise2(u * vec2(9., 5.)) - .5)) - .10 * smoothstep(.06, .0, abs(abs(off) - .12)); rut *= wheels * smoothstep(.22, .62, noise2(vec2(u.y * .55, sign(u.x) * 5.))) * .8;
    return abs(rut) > abs(d) ? rut : d;
}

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
    // Boots and wheels. Far away only their shade is left.
    float hollow = 0.; if (i.uv.y > .5 && abs(i.uv.x) < 1.6) {
        float keep = smoothstep(26., 12., away) * cover, wheels = smoothstep(trail.y - 1.5, trail.y + 1.5, p.z); hollow = pressed(i.uv, wheels); const float g = .012;
        vec2 fall = vec2(pressed(i.uv + vec2(g, 0.), wheels) - hollow, pressed(i.uv + vec2(0., g), wheels) - hollow) * trail.w / g; crust += clamp(vec3(fall.x, 0., -fall.y) * -1., -1.4, 1.4) * keep; hollow = max(hollow, 0.) * cover * smoothstep(60., 14., away);
    }
    vec3 snow = white.rgb * (.90 + .14 * drift) * (1. - .30 * hollow); snow = mix(snow, earth.rgb * 2.2 + .10, setts.w * smoothstep(.75, .2, deep) * (.4 + .5 * a.a));
    s.baseColor = mix(color, snow, cover); s.alpha = 1.; s.metallic = 0.;
    s.roughness = mix(mix(earth.w, .55 + .3 * b.b, stone), .78, cover);
    s.normal = normalize(n - mix(slope * (1. - .5 * cover), crust, cover));
    s.occlusion = open * mix(.5 + .6 * relief, 1., cover) * (1. - .45 * hollow);
}
