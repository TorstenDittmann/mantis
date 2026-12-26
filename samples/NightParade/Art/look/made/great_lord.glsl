// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The lord of the castle in the ice. Vertex color: x a tone, y how open to the light, z a place on the piece (0 its upper edge, 1 its lower), w what it is, and by its fraction how much rime lies there. The coordinates are metres.
//   1 laced plate, 2 iron, 3 cloth, 4 gilt, 5 cord, 6 hair, 7 ice, 8 black leather and bearskin, 9 eyes, 10 the blade, 11 skin
//   instance: x how far his eyes burn, y light of its own, z how far he has thawed
float cloud(vec2 p) { return .52 * soften(p) + .27 * soften(p * 2.1 + 7.) + .13 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
vec2 cell(vec2 p) { return vec2(hash21(p + 1.7), hash21(p + 9.2)); }
// How far it is to the nearest crack between two plates.
float seam(vec2 p) {
    vec2 o = floor(p), f = p - o, near = vec2(0.); float best = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; float l = dot(d, d); if (l < best) { best = l; near = d; } }
    float far = 9.; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; if (dot(d - near, d - near) > 1e-4) far = min(far, dot(.5 * (d + near), normalize(d - near))); } return far;
}
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w), rime = fract(i.color.w), tone = i.color.x, open = clamp(i.color.y, 0., 1.), at = i.color.z; vec2 uv = i.uv; float pixel = length(dFdx(uv)) + length(dFdy(uv)), near = 1. - smoothstep(.0020, .0080, pixel), close = 1. - smoothstep(.0005, .0020, pixel);
    vec3 n = normalize(i.normal); bool under = dot(n, i.view) < 0.; if (under) n = -n; float big = cloud(uv * 4.3 + tone * 37. + kind * 9.), mid = cloud(uv * 23. + tone * 11.), fine = soften(uv * 310.); vec3 c; float rough = .5, metal = 0.; vec2 slope = vec2(0.); s.translucency = vec3(0.); float thaw = i.instance.z, wet = 0.;
    if (kind < 1.5) {
        // Scales side by side, each over half of the next, black lacquer that has cracked and lost its shine. Red cord runs up through them in pairs and lies over the upper half of each.
        float wide = .021, k = uv.x / wide, one = fract(k), which = floor(k), side = one - .5; float seam = smoothstep(.10, .02, one) + .5 * smoothstep(.96, 1., one); float chip = smoothstep(.62, .66, cloud(uv * 31. + which * 3.1) + .22 * smoothstep(.75, 1., at) + .05 * soften(vec2(which, 3.)));
        vec3 lacquer = mix(vec3(.010, .0095, .0105), vec3(.026, .020, .020), mid); c = mix(lacquer, mix(vec3(.060, .034, .022), vec3(.13, .070, .038), fine), chip); float hair_ = smoothstep(.72, .90, soften(vec2(uv.x * 90. + uv.y * 700., uv.y * 60. - uv.x * 40.))) * .6 + smoothstep(.76, .92, soften(vec2(uv.x * 640. - uv.y * 210., uv.y * 50. + 13.))) * .5, dust = clamp((1. - open) * 1.3 + .8 * smoothstep(.45, .7, big) - .25, 0., 1.); rough = mix(.50 + .16 * big + .20 * hair_ * near + .16 * dust, .84, chip); c = mix(c, vec3(.060, .056, .050), .42 * dust * (1. - chip)) + .020 * hair_ * near; slope.x = (side * .55 - .8 * seam * near) * near; c *= 1. - .55 * seam * near;
        float cord = smoothstep(.17, .13, abs(abs(side) - .21)) * smoothstep(.70, .64, at + .04 * soften(vec2(which, 7.))) * smoothstep(-.01, .02, at), twist = fract(uv.y * 190. + abs(side) * 9.); float row = mod(floor(tone * 10. + .5), 10.); vec3 thread = row < 2.5 && row > 1.5 ? vec3(.46, .43, .38) : mix(vec3(.17, .017, .015), vec3(.31, .045, .030), mid); float gone = step(.93, soften(vec2(which * 3.7, tone * 91.)));
        cord *= 1. - gone; thread *= (.55 + .6 * smoothstep(0., .45, twist) * smoothstep(1., .6, twist)) * (.8 + .4 * fine); c = mix(c, mix(thread, vec3(.22, .16, .125), .35 * smoothstep(.5, .75, big)), cord); rough = mix(rough, .82, cord); slope = mix(slope, vec2((abs(side) - .21) * sign(side) * 4., (twist - .5) * .9 * close), cord * near);
        // A cord lies across at the foot of each row, white and red.
        float foot = smoothstep(.045, .03, abs(at - .80)); c = mix(c, thread * (.5 + .7 * step(.5, fract(uv.x * 150.))), foot * near * .9); rough = mix(rough, .8, foot);
    } else if (kind < 2.5) {
        // Black iron, brown where the lacquer has gone.
        float rust = smoothstep(.50, .68, cloud(uv * 13. + 3.) + .10 * (fine - .5)); vec3 red = tone > .85 ? mix(vec3(.060, .013, .011), vec3(.120, .028, .020), mid) : mix(vec3(.020, .019, .020), vec3(.046, .042, .042), mid); c = mix(red, mix(vec3(.050, .024, .013), vec3(.150, .075, .036), fine), rust * .8); metal = mix(.75, .1, rust) * (tone > .85 ? .25 : 1.); rough = mix(.54 + .14 * big, .86, rust);
        // Old lacquer: scratches in every direction, dust in the folds, bare where a hand or a strap has rubbed.
        float scratch = smoothstep(.74, .92, soften(vec2(uv.x * 60. + uv.y * 520., uv.y * 45. - uv.x * 30.))) + .8 * smoothstep(.78, .93, soften(vec2(uv.x * 480. - uv.y * 160., uv.y * 40. + uv.x * 60.))), dust = clamp((1. - open) * 1.6 + .5 * smoothstep(.5, .72, big) - .2, 0., 1.), rubbed = smoothstep(.80, .97, open) * smoothstep(.42, .62, mid);
        c = mix(c, vec3(.070, .064, .056), .50 * dust); c += (tone > .85 ? vec3(.055, .022, .015) : vec3(.030)) * scratch * near; c = mix(c, vec3(.090, .066, .048), .45 * rubbed); rough = clamp(rough + .14 * dust + .12 * scratch * near - .10 * rubbed, .3, .92); metal *= 1. - .7 * dust; slope = (vec2(soften(uv * 70.), soften(uv * 70. + 9.)) - .5) * .5 * near + (scratch - .3) * .10 * near;
    } else if (kind < 3.5) {
        vec2 q = uv * 620.; float t = mod(floor(q.x) + floor(q.y), 2.); vec3 dark = mix(vec3(.018, .024, .040), vec3(.036, .046, .070), mid), white = mix(vec3(.38, .36, .32), vec3(.55, .53, .48), mid); vec2 a = vec2(.074, .128), h = a * .5, g = mod(uv, a) - h, g2 = mod(uv + h, a) - h; if (dot(g2, g2) < dot(g, g)) g = g2; float r = length(g), w = atan(g.y, g.x), sign_ = smoothstep(.0015, .0, abs(r - .0235)) + smoothstep(.001, -.001, r - .008 - .010 * abs(cos(w * 1.5)));
        c = tone > .6 ? white : mix(dark, vec3(.24, .20, .13), clamp(sign_, 0., 1.) * .55 * smoothstep(.35, .55, big)); c *= mix(1., .78 + .3 * t, close); c = mix(c, c * vec3(.5, .42, .34), smoothstep(.55, .8, big) * .6); rough = .88; s.translucency = c * .06;
    } else if (kind < 4.5) { float bare = smoothstep(.52, .62, cloud(uv * 19. + 8.) + .08 * (fine - .5)); c = mix(vec3(.62, .38, .115), mix(vec3(.055, .050, .035), vec3(.10, .135, .095), mid), bare); metal = mix(.92, .25, bare); rough = mix(.34, .72, bare); slope = (vec2(soften(uv * 90.), soften(uv * 90. + 9.)) - .5) * .35 * near; }
    else if (kind < 5.5) { float turn = tone < .3 ? abs(fract(uv.x * 15. + uv.y * 21.) - .5) + abs(fract(uv.x * 15. - uv.y * 21.) - .5) : fract(uv.x * 40. + uv.y * 60.); vec3 thread = tone < .3 ? mix(vec3(.012), vec3(.040, .037, .036), fine) : mix(vec3(.15, .016, .014), vec3(.30, .045, .030), mid); c = thread * (.55 + .8 * smoothstep(.1, .6, turn)); if (tone < .3 && turn < .22) c = vec3(.38, .36, .32) * (.7 + .5 * fine); rough = .82; slope = vec2(turn - .5, .5 - turn) * .8 * near; }
    else if (kind < 6.5) { float strand = soften(vec2(uv.x * 1500., uv.y * 9.)), wisp = soften(vec2(uv.x * 420., uv.y * 5. + 9.)); c = mix(vec3(.30, .29, .28), vec3(.74, .74, .74), .55 * strand + .45 * wisp); rough = .55; slope.x = (strand - .5) * 1.4 * near; s.translucency = c * .30; }
    else if (kind < 7.5) {
        // Grey ice with white in it: cracks, bubbles in strings, and blue only where it is thick and dark.
        vec2 p = uv + .15 * tone; float milk = cloud(p * 7.), crack = smoothstep(.030, .0, seam(p * 7. + .3 * milk)) + .5 * smoothstep(.04, .0, seam(p * 19. + milk)) * smoothstep(.5, .7, milk), rim = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.5), deep = clamp(1. - .9 * milk - .5 * rim, 0., 1.);
        c = mix(vec3(.33, .39, .42), vec3(.030, .050, .062), deep); c = mix(c, vec3(.72, .78, .82), clamp(crack * .55 + rime * .55 * smoothstep(.35, .65, mid), 0., 1.)); c = mix(c, vec3(.60, .68, .73), rim * .35); rough = mix(.06 + .16 * mid, .55, rime * smoothstep(.4, .7, mid)); slope = (vec2(soften(uv * 34.), soften(uv * 34. + 9.)) - .5) * .7; s.translucency = vec3(.16, .23, .27) * (.35 + .65 * milk); s.specular = .8; rime = 0.;
    }
    else if (kind < 8.5) { bool fur = at > .15 && i.color.y > -1. && tone > .2; float hair = soften(vec2(uv.x * 700., uv.y * 60. + 20. * soften(uv * 20.))); c = tone > .2 ? mix(vec3(.018, .012, .009), vec3(.085, .055, .036), hair) : mix(vec3(.016, .014, .013), vec3(.040, .034, .030), mid) * (.8 + .4 * fine); rough = tone > .2 ? .9 : .55; slope = tone > .2 ? vec2(hair - .5, 0.) * 1.5 * near : (vec2(soften(uv * 210.), soften(uv * 210. + 9.)) - .5) * .5 * near; }
    else if (kind < 9.5) { float r = length(cross(normalize(i.normal), vec3(0., 0., 1.))); c = vec3(.40, .42, .43); rough = .10; s.emissive += vec3(.42, .72, 1.) * (.25 + 5. * i.instance.x) * smoothstep(-.2, .9, dot(normalize(i.normal), i.view)); rime = 0.; }
    else if (kind < 10.5) {
        // The blade: a dark back, a bright edge with a cloudy line between, and rime that grows from the point.
        float wave = .62 + .14 * (soften(vec2(uv.y * 14., 2.)) - .5) + .06 * (soften(vec2(uv.y * 60., 5.)) - .5), edge = smoothstep(wave - .05, wave + .05, at); c = mix(vec3(.30, .31, .33) * (.85 + .3 * mid), vec3(.66, .68, .70), edge); metal = .95; rough = mix(.20, .30, edge) + .10 * smoothstep(.55, .75, big); }
    else { c = mix(vec3(.20, .165, .150), vec3(.34, .29, .265), mid); c *= .75 + .4 * cloud(uv * 60.); rough = .62; s.translucency = vec3(.06, .02, .015); slope = (vec2(soften(uv * vec2(80., 260.)), soften(uv * vec2(80., 260.) + 9.)) - .5) * .8 * near; }
    // Rime: needles of frost on whatever looks up, and wherever water has run. It goes when he thaws, and leaves him wet.
    float crystal = cloud(uv * 41. + 5.), cover = rime * 1.15 * (.55 + .45 * smoothstep(-.2, .8, n.y)) - thaw * 1.4, frost = smoothstep(.02, .16, cover - .62 * crystal - .20 * (1. - fine * near)) * (kind < 6.5 || kind > 7.5 ? 1. : 0.); wet = clamp(thaw * 1.3, 0., 1.);
    vec3 white = vec3(.62, .67, .71) * (.72 + .40 * soften(uv * 900.) * close + .28 * (1. - close)); c = mix(c * mix(1., .62, wet), white, frost * .88); rough = mix(mix(rough, .24, wet * (.12 + .78 * smoothstep(.60, .80, cloud(vec2(uv.x * 34., uv.y * 5.) + tone * 13.))) * (kind > 3.5 && kind < 4.5 ? 0. : 1.)), .70, frost); metal *= 1. - frost; slope = mix(slope, (vec2(soften(uv * 330.), soften(uv * 330. + 9.)) - .5) * 1.1 * near, frost);
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y) * .6); s.baseColor = c * mix(.35, 1., open) * (under && kind < 6.5 ? .6 : 1.); s.roughness = clamp(rough, .08, 1.); s.metallic = metal; s.occlusion = mix(.25, 1., open); s.emissive += c * i.instance.y; s.snow = 0.; s.alpha = 1.;
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
