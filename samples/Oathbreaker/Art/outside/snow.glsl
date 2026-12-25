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

// Single crystals that face the light and the eye. Each lies in a cell of a few millimetres and flashes in one direction only.
float glint(vec2 p, vec3 view, float away) {
    float size = exp2(floor(log2(max(away, .8)))) * .0040; vec2 g = p / size, k = floor(g); if (hash21(k) < .72) return 0.;
    vec2 way = vec2(hash21(k + 31.7), hash21(k + 77.1)) * 2. - 1.; return smoothstep(.20, .0, length(way - view.xz)) * smoothstep(.46, .24, length(fract(g) - .5)) * smoothstep(15., 5., away);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float open = i.color.x, deep = i.color.y, paved = i.color.z, sky = i.color.w, away = distance(p, cameraPosition()), close = smoothstep(30., 8., away);
    vec4 a = texture(cliff, p.xz / 2.3), b = texture(ashlar, p.zx / .8);
    // Setts lie in rows across the way, each a little out of line.
    // The rows sag and differ in width, the stones differ in length, and their corners are worn round.
    vec2 q = (p.xz + .13 * (vec2(noise2(p.xz * .7), noise2(p.zx * .7 + 5.)) - .5)) / setts.xy, size = setts.xy; size.y /= 1. + .37 * cos(q.y * 2.3); q.y += .16 * sin(q.y * 2.3);
    float row = floor(q.y); q.x += .5 * mod(row, 2.) + .21 * sin(row * 7.3); size.x /= 1. + .40 * cos(q.x * 1.9 + row * 4.1); q.x += .21 * sin(q.x * 1.9 + row * 4.1); vec2 cell = vec2(floor(q.x), row), f = fract(q) - .5;
    float h1 = hash21(cell), h2 = hash21(cell + 17.3), worn = .05 + .03 * h2; vec2 d = max(worn - (.5 - abs(f)) * size, 0.); float rim = worn - length(d) - .012 * noise2(p.xz * 23.);
    float stone = paved * smoothstep(.006, .035, rim), crown = clamp(rim / worn, 0., 1.);
    vec3 lean = vec3((h1 - .5) * .16 + f.x * .22 * (1. - crown), 0., (h2 - .5) * .16 + f.y * .22 * (1. - crown)) * stone;
    float relief = mix(a.b, .30 + .35 * crown + .35 * b.b + .22 * (h1 - .5), paved);
    vec3 color = earth.rgb * (.45 + .8 * a.a) * (.55 + .7 * relief); color = mix(color, vec3(.13, .128, .125) * (.65 + .7 * h2) * (.6 + .6 * b.b), stone); color *= mix(1., .45, paved * (1. - stone));
    vec3 slope = mix(vec3(a.x * 2. - 1., 0., a.y * 2. - 1.) * .8, vec3(b.x * 2. - 1., 0., b.y * 2. - 1.) * .55 - lean * 1.6, paved);

    // What has walked and fallen here tonight, see Night/Prints.cs. The edge crumbles, and a deep print in thin snow reaches the ground.
    vec2 crumbs = vec2(noise2(p.xz * 37.) - .5, noise2(p.zx * 37. + 9.) - .5) + .6 * vec2(noise2(p.xz * 83.) - .5, noise2(p.zx * 83. + 4.) - .5);
    vec3 fresh = snowTrack(p + vec3(crumbs.x, 0., crumbs.y) * .022); deep = max(deep - .30 * fresh.z, 0.);

    // Snow fills what lies low first. Its edge runs aslant to the rows.
    vec2 aslant = vec2(.8 * p.x + .6 * p.z, .8 * p.z - .6 * p.x); aslant += .22 * vec2(noise2(aslant * 2.9), noise2(aslant.yx * 2.9 + 3.));
    float cover = sky * smoothstep(.0, .24, deep * 1.25 - .62 * relief * (1. - .6 * smoothstep(.55, .9, deep)) + .34 * (noise2(aslant * 1.7) - .5) + .20 * (noise2(aslant * 6.1) - .5));
    float drift = noise2(p.xz * vec2(.55, 1.6) + 3.) * .6 + noise2(p.xz * vec2(1.9, 5.3)) * .4; const float e = .06;
    // The wind has drawn ripples in some places and left a crust of grains and crumbs everywhere.
    vec2 at = p.xz + .30 * vec2(noise2(p.xz * .9), noise2(p.zx * .9 + 7.)), long_ = vec2(2.3, 6.1); float drawn = smoothstep(.42, .72, noise2(p.xz * .37 + 2.)) * .55, r0 = 1.3 * noise2(at * .9) + drawn * noise2(at * long_ + 5.);
    vec2 ripple = vec2(1.3 * noise2((at + vec2(e, 0.)) * .9) + drawn * noise2((at + vec2(e, 0.)) * long_ + 5.) - r0, 1.3 * noise2((at + vec2(0., e)) * .9) + drawn * noise2((at + vec2(0., e)) * long_ + 5.) - r0) / e;
    vec4 grain = texture(ashlar, p.xz / .37), crumb = texture(ashlar, (p.zx + p.xz * vec2(.5, -.5)) / 1.3); float near_ = smoothstep(14., 3., away);
    vec3 crust = vec3(ripple.x, 0., ripple.y) * .024 * white.w * (.35 + .65 * close) + .22 * close * vec3(crumb.x * 2. - 1., 0., crumb.y * 2. - 1.) + .38 * near_ * vec3(grain.x * 2. - 1., 0., grain.y * 2. - 1.);
    // Boots and wheels. Far away only their shade is left.
    float hollow = 0.; if (i.uv.y > .5 && abs(i.uv.x) < 1.6) {
        float keep = smoothstep(26., 12., away) * cover, wheels = smoothstep(trail.y - 1.5, trail.y + 1.5, p.z); hollow = pressed(i.uv, wheels); const float g = .012;
        vec2 fall = vec2(pressed(i.uv + vec2(g, 0.), wheels) - hollow, pressed(i.uv + vec2(0., g), wheels) - hollow) * trail.w / g; crust += clamp(vec3(fall.x, 0., -fall.y) * -1., -1.4, 1.4) * keep; hollow = max(hollow, 0.) * cover * smoothstep(60., 14., away);
    }
    // The snow that a boot pushes aside stands up around it as a rim.
    crust -= clamp(vec3(fresh.x, 0., fresh.y) * .085 * mix(-.45, 1., smoothstep(.03, .16, fresh.z)), -1.5, 1.5); hollow = max(hollow, .9 * smoothstep(.12, .8, fresh.z));
    vec3 snow = white.rgb * (.90 + .14 * drift) * (1. - .22 * close * (1. - crumb.b) - .20 * near_ * (1. - grain.b)) * (1. - .30 * hollow); snow = mix(snow, earth.rgb * 2.2 + .10, setts.w * smoothstep(.75, .2, deep) * (.4 + .5 * a.a));
    snow *= 1. + 5. * glint(p.xz, i.view, away) * smoothstep(.5, .9, cover);
    s.baseColor = mix(color, snow, cover); s.alpha = 1.; s.metallic = 0.;
    s.roughness = mix(mix(earth.w, .55 + .3 * b.b, stone), .78, cover);
    s.normal = normalize(n - mix(slope * (1. - .5 * cover), crust, cover));
    s.occlusion = open * mix(.5 + .6 * relief, 1., cover) * (1. - .45 * hollow);
}
