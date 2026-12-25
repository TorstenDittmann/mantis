// The shoggoth's skin: black, wet and iridescent. Every bubble is a clear blister, and some of them are eyes for a while.
//+ foam.glsl
float speck(vec3 p) { vec3 c = floor(p), f = fract(p) - .5; vec3 h = hash33(mod(c, 289.)); return smoothstep(.34, .10, length(f - (h - .5) * .5)) * step(.45, h.x); }
// Light that a thin film sends back, by its thickness in half waves.
vec3 film(float t) { return .5 + .5 * cos(6.2832 * (t * vec3(1., 1.22, 1.48) + vec3(0., .02, .08))); }
// Thin lines that branch, 1 in their middle: the borders of warped cells, thick near a few of them and gone elsewhere.
float vessels(vec2 p, float wide) {
    p += (vec2(noise2(p * 1.3), noise2(p * 1.3 + 19.)) - .5) * 1.3 + (vec2(noise2(p * 4.1 + 3.), noise2(p * 4.1 + 23.)) - .5) * .35; vec2 c = floor(p), f = p - c; float a = 9., b2 = 9.;
    for (int k = 0; k < 9; k++) { vec2 g = vec2(k % 3, k / 3) - 1., o = g + vec2(hash21(c + g), hash21(c + g + 57.)) - f; float d = dot(o, o); if (d < a) { b2 = a; a = d; } else b2 = min(b2, d); }
    float thick = wide * smoothstep(.30, .75, noise2(p * .7 + 5.)); return thick < .004 ? 0. : 1. - smoothstep(thick * .2, thick, sqrt(b2) - sqrt(a));
}
void surface(inout Surface s, SurfaceInput i) {
    float front = i.data.x < .5 ? 1. - smoothstep(.95, 1.7, i.uv.x) : 0., high = i.color.w, size1 = i.data.w; vec3 q = i.position, n = normalize(i.normal), hull = q - n * high;
    bool arm = i.data.x > 1.5 && i.data.x < 3.5, bulb = i.data.x > 3.5; const float amount = .10; float thick = amount * size1, flesh = tissue(hull, i.color.xyz, front, i.data.z, slip.xyz), e = .012 + .003 * distance(q, cameraPosition());
    Foam f = foam(q, n, high, flesh * thick + (arm ? sinew * size1 : 0.), i.color.xyz, i.data.z, front, i.data.w, slip.xyz, i.time, false);
    // An eye that an arm has made for itself. It is one bubble and nothing else.
    if (bulb) { f.sum = 1.; f.way = normalize(q - i.color.xyz); f.best = softness * size1; f.second = -1.; f.centre = i.color.xyz; f.radius = i.data.y; f.id = vec3(fract(i.data.y * 9.7), look.x * .5, .37); f.age = .3 + .4 * min(i.data.z, 1.); f.tone = .4; f.lamp = 0.; }
    vec3 pull = vec3(tissue(hull + vec3(e, 0., 0.), i.color.xyz, front, i.data.z, slip.xyz), tissue(hull + vec3(0., e, 0.), i.color.xyz, front, i.data.z, slip.xyz), tissue(hull + vec3(0., 0., e), i.color.xyz, front, i.data.z, slip.xyz)) - flesh; pull *= thick / e;
    // How much of a bubble this is, and how much the flesh between them.
    float inside = smoothstep(-softness * 1.3, softness * .3, f.best / size1);
    vec3 skin = normalize(normalize(f.way) - (pull - n * dot(pull, n)) * (1. - inside) * 1.3), view = i.view; float facing = max(dot(skin, view), 0.), rim = 1. - facing, top = clamp(dot(skin, n) * .5 + .5, 0., 1.), open = mix(.35, 1., max(top * top * inside, .8 * flesh * (1. - inside)));
    // Pores, small blisters and slime over everything.
    vec3 wet = vec3(noise2(q.xy * 21. + q.z * 9.), noise2(q.yz * 23. - q.x * 7.), noise2(q.zx * 22. + i.time * .6)) - .5, pore = vec3(noise2(q.xy * 71. - q.z * 33.), noise2(q.yz * 67. + q.x * 29.), noise2(q.zx * 73.)) - .5;
    // What is finer than a pixel is no shape any more but roughness, or the highlights would break into grains.
    float dot2 = .0011 * distance(q, cameraPosition()) / max(facing, .25), fine = 1. - smoothstep(.10, .45, dot2 * 72.), finer = 1. - smoothstep(.10, .45, dot2 * 150.), big = inside * smoothstep(.12, .30, max(f.radius, 0.) / size1);
    // A big bubble is stretched tight: one smooth wet film lies over its grain.
    float crease = 1. - inside; vec3 bump = normalize(skin + wet * mix(mix(.10, .035, big), arm ? .12 : .42, crease) + pore * mix(mix(.05, .008, big), arm ? .10 : .26, crease) * fine);
    // Skin has a grain. It is only there when one is close enough to see it.
    float close2 = 1. - smoothstep(2., 6., distance(q, cameraPosition())); close2 *= finer * mix(1., .10, big); if (close2 > 0.) { vec3 a2 = askew * q * 150., b2 = askew * askew * q.yzx * 83.; bump = normalize(bump + ((vec3(noise2(a2.xy + a2.z * .31), noise2(a2.yz + 7. - a2.x * .27), noise2(a2.zx + 13. + a2.y * .29)) - .5) * .13 + (vec3(noise2(b2.xy - b2.z * .37), noise2(b2.yz + 3. + b2.x * .33), noise2(b2.zx + 19. - b2.y * .35)) - .5) * .13) * close2); }
    vec3 dir = f.radius > 0. ? normalize(q - f.centre) : n; float r = max(f.radius, .001);
    // Into the bubble: the ray bends at the skin, passes what swims inside and meets the far side.
    vec3 into = refract(-view, bump, 1. / 1.35); float through = 2. * r * max(-dot(into, dir), 0.); vec3 far = q + into * through;
    float murk = exp(-through * 9. / size1), grain = speck(far * 30. / size1) * .6 + speck((q + into * through * .45) * 41. / size1 + 7.);
    float pulse = .5 + .5 * sin(i.time * 1.3 + f.id.x * 30. + dot(f.centre, vec3(.8, .5, .7)) * 2.);
    // Where two bubbles grow together, neither may show what is only its own, or a line would run between them.
    float own = smoothstep(0., softness * 1.6, (f.best - f.second) / size1), tone = f.tone / f.sum;
    vec3 green = mix(vec3(.10, .55, .16), vec3(.42, .62, .10), mix(tone, f.id.y, own));
    // Some of the bubbles are pustules of greenish light. It hangs in their middle like the yolk in an egg.
    float lit = pustule(f.id, f.age); vec3 heart = f.centre - q; float yolk = r * .62, near = dot(heart, into), aside = max(dot(heart, heart) - near * near, 0.) / (yolk * yolk);
    vec3 glow = green * inside * own * look.y * (murk * .03 + grain * .03 * (.3 + .7 * pulse) + lit * (.55 * exp(-aside * 2.2) + .05) * (.35 + .65 * pulse) * (.6 + .8 * noise2(far.xy * 23. / size1 + far.z * 17.)));
    // It shines through the thin places of the flesh around them.
    glow += green * look.y * crease * (.004 + .045 * f.lamp) * (1. - .6 * flesh);
    // Waves of light run over it from the middle outward. They give the black its shape from far away.
    float wave = noise2(q.xy * .55 + vec2(0., i.time * .5)) * .6 + noise2(q.zy * .9 - i.time * .35) * .4; wave = smoothstep(.42, .75, wave); glow += green * look.y * (.004 + .030 * wave * wave) * (.35 + .65 * inside) * (.3 + .7 * rim);
    // Black, like oil on water: the body swallows the light, and only the wet skin breaks it into colours.
    vec3 tint = film(.55 + rim * 1.3 + noise2(q.xy * 2.1 + q.z) * 1.1 + tone * .5), jelly = mix(vec3(.060, .072, .052), vec3(.165, .105, .080), noise2(q.xz * 3.1 + q.y * 2.3)) * mix(1., 1.6 + 2.2 * flesh, crease);
    s.metallic = mix(.30, .06, crease); s.baseColor = mix(jelly, mix(vec3(.42), tint, .38) * vec3(.36, .42, .40), mix(.30, .08, crease) + .30 * rim); s.roughness = mix(mix(mix(.17, .34, noise2(q.xz * 6. + q.y * 5.)), .15, big * .8), arm ? .17 : .30, crease); s.roughness = sqrt(s.roughness * s.roughness + (1. - fine) * mix(.012, .05, crease) + (1. - finer) * .010 * (1. - big)); s.specular = 1.;
    if (arm) {
        // The skin of an arm is drawn tight over the cords. It has folds across it, and vessels run along it.
        float on = i.data.z + i.uv.x * i.data.y; vec2 at = vec2(i.uv.y * 4., on * 2.6); float run = max(vessels(at + 3., .12), .6 * vessels(at * 2.7, .14)), fold = noise2(vec2(on * 26. + noise2(at * 3.) * 3., i.uv.y * 9.));
        s.baseColor = mix(s.baseColor * (.4 + .6 * fold), mix(vec3(.38), tint, .28) * vec3(.22, .26, .24), .25 + .45 * rim) * crease + s.baseColor * inside; s.baseColor = mix(s.baseColor, vec3(.045, .010, .012), run * .55 * crease) * .5; s.metallic = mix(s.metallic, .28, crease); s.roughness = mix(s.roughness, .20 + .16 * fold, crease);
        glow += green * look.y * crease * .010 * smoothstep(.55, .8, noise2(at * 1.3 + 9.)) * (1. - run);
        // Bubbles run along inside it, from the body to the tip, and press against the skin.
        for (int k = 0; k < 2; k++) {
            float many = k == 0 ? 3. : 5.; vec2 c = vec2(i.uv.y * many, on * (k == 0 ? 3.1 : 5.7) - i.time * (k == 0 ? 1.3 : 2.1)), cell = floor(c), h = vec2(hash21(vec2(mod(cell.x, many), cell.y) + 3.), hash21(vec2(mod(cell.x, many), cell.y) + 41.)); vec2 off = fract(c) - .5 - (h - .5) * .4; float r2 = mix(.16, .34, h.y), d = length(off) / r2;
            if (d < 1. && h.x > .30) { float ball = sqrt(1. - d * d), edge = smoothstep(.62, .96, d); s.baseColor = mix(s.baseColor, mix(vec3(.012, .016, .011), mix(vec3(.4), tint, .3) * vec3(.24, .28, .25), edge), .75 * crease); glow += green * look.y * crease * (h.x > .78 ? .085 * ball * ball * ball : .006 * edge); vec2 push = off / r2 * (.55 * d); vec3 along2 = normalize(cross(n, vec3(.31, .87, .39))); bump = normalize(bump + (along2 * push.x + cross(n, along2) * push.y) * .5 * crease); s.roughness = mix(s.roughness, .13, crease * (1. - edge)); }
        }
    }
    // Vessels under the skin of the bigger bubbles.
    vec2 on2 = vec2(dot(dir, vec3(.79, .41, .45)), dot(dir, vec3(-.38, .87, -.31))) * r / size1; float vein = max(vessels(on2 * 7. + f.id.xy * 20., .13), .55 * vessels(on2 * 19. + f.id.yz * 20., .15)) * inside * smoothstep(.10, .28, r / size1) * (.35 + .65 * noise2(on2 * 5. + f.id.zx * 9.)) * (own);
    s.baseColor = mix(s.baseColor, vec3(.050, .012, .014), vein * .6); glow *= 1. - .7 * vein; s.baseColor *= .30 + .55 * noise2(q.yz * 5. + q.x * 3.);
    // One looks into the middle of it, and there is nothing there but black and what looks back.
    float abyss = front * (1. - smoothstep(.10, .92, i.uv.x + .35 * (noise2(q.xy * 1.1 + q.z) - .5)));  s.baseColor *= 1. - .76 * abyss * (1. - .5 * look.w); glow *= 1. - .5 * abyss * crease;
    s.occlusion = open; s.baseColor *= mix(.45, 1., open); s.normal = bump;
    // It is not wet everywhere. Whole folds of the front take no light at all, and from further away its small relief is dull, or a torch would make glitter of it.
    float away = smoothstep(2.5, 9., distance(q, cameraPosition())), dull = front * (1. - smoothstep(.29, .43, noise2(hull.xy * .85 + hull.z * .4 + 5.) * .7 + noise2(hull.xy * 2.1 - hull.z * .7) * .3)); if (bulb) dull = 0.;
    float small = 1. - inside * smoothstep(.18, .42, f.radius / size1); s.normal = normalize(mix(bump, normalize(mix(skin, n, .12 * small)), .40 * away * front));
    s.roughness = mix(s.roughness, .62, dull); s.roughness = sqrt(s.roughness * s.roughness + .012 * away * small * front); s.specular *= 1. - .93 * dull; s.specular *= 1. - .1 * away * small * front; s.metallic *= 1. - .9 * dull; s.baseColor *= 1. - .55 * dull;
    // Whatever light falls on it stays in it. Only the wet film gives some of it back.
    s.baseColor *= arm ? .16 : .20;
    // An eye. It opens, looks for you, and is gone.
    float eye = inside * step(f.id.y, look.x) * step(.055 * i.data.w, r) * step(.0, f.best + .03), wake = smoothstep(.30, .55, f.age) * (bulb ? 1. : smoothstep(-.35, .1, dot(f.centre - (q - n * high), n) / r + .3));
    // On the front most of them stay shut. The small ones open in two groups beside the way it looks, and here and there one is about to.
    if (front > .5 && !bulb) {
        vec3 fore = normalize(gaze.xyz - i.color.xyz), beside = normalize(cross(fore, vec3(0., 1., 0.))), over = cross(beside, fore), out_ = normalize(f.centre - i.color.xyz);
        float group = max(smoothstep(.90, .97, dot(out_, normalize(fore + beside * .62 + over * .62))), smoothstep(.92, .98, dot(out_, normalize(fore - beside * .72 - over * .40))));
        wake *= max(group * step(f.radius, .24) * step(f.id.y, look.x * .75), .45 * step(f.id.y, look.x * .16));
    }
    if (eye * wake > .01) {
        vec3 to = normalize(gaze.xyz - f.centre), stray = (hash33(floor(vec3(i.time * (.7 + f.id.x) + f.id.z * 9., f.id.xy * 60.))) - .5); to = normalize(to + stray * (1. - gaze.w) * 1.6 + stray * .10);
        // The lids are part of the skin and draw back.
        // On an eye that stands out they close from above and below, so that it is an eye and not a ball.
        vec3 middle = normalize(to + n * (bulb ? 0. : .35)); float off = acos(clamp(dot(dir, middle), -1., 1.)); if (bulb) { vec3 out_ = dir - middle * dot(dir, middle); off *= 1. + .75 * abs(out_.y) / (length(out_) + .001); }
        float lid = wake * mix(.45, 1.05, fract(f.id.z * 5.1)), bare; lid *= 1. - .7 * look.z * (1. - look.w) * smoothstep(.15, .6, fract(f.id.x * 17.)); lid = mix(lid, 1.25, look.w); if (bulb) lid = 1.15 * min(i.data.z, 1.);
        // Found by a beam it starts wide open, and the back of the eye throws the light back like a cat's.
        float cat = bulb ? max(i.data.z - 1., 0.) : 0.; lid = mix(lid, 1.6, cat); bare = (1. - smoothstep(lid - .10, lid, off)) * smoothstep(.02, .2, lid);
        // The ball behind the clear skin.
        float br = r * .80; vec3 o = q - f.centre; float b = dot(o, into), c = dot(o, o) - br * br, d = b * b - c; vec3 e = d > 0. ? normalize(o + into * (-b - sqrt(d))) : dir;
        float a = acos(clamp(dot(e, to), -1., 1.)); vec3 u = normalize(cross(to, vec3(.12, 1., .07))), w = cross(u, to); vec2 on = vec2(dot(e, u), dot(e, w)); float angle = atan(on.y, on.x);
        float wide = mix(.34, .74, fract(f.id.x * 5.3)), kind = fract(f.id.z * 7.), size = mix(.10, .30, fract(f.id.z * 3.7)) * (1. - .35 * gaze.w), pupil = kind < .45 ? length(on) : kind < .8 ? length(on * vec2(2.6, .8)) : length(on) * (1. - .35 * cos(angle * 5.));
        // Behind the clear front lies the iris: fibres that run to the pupil, a ruff around it, and a dark edge.
        float in01 = clamp((a - size) / max(wide - size, .01), 0., 1.), fibre = noise2(vec2(angle * 14.3, a * 2.5 + f.id.x * 9.)) * .5 + noise2(vec2(angle * 38., a * 6.)) * .5, iris = 1. - smoothstep(wide - .035, wide + .02, a), hole = smoothstep(size - .012, size + .02, pupil);
        vec3 deep = mix(vec3(.10, .16, .035), vec3(.20, .055, .015), step(.72, fract(f.id.y * 9.1 + f.id.x * 3.))), ruff = mix(vec3(.62, .60, .16), vec3(.78, .36, .06), step(.72, fract(f.id.y * 9.1 + f.id.x * 3.)));
        vec3 bright = mix(ruff, deep, smoothstep(.12, .55, in01 + (fibre - .5) * .45)) * (.35 + 1.3 * fibre * fibre) * mix(1., .10, smoothstep(.62, 1., in01)) * mix(.5, 1.2, fract(f.id.x * 11.));
        vec3 light = bright * hole * iris;
        // Yellowed white, with blood in it, in the shadow of the lids.
        vec2 white2 = on * 3.; float blood = max(vessels(white2 * 1.4 + f.id.xy * 30., .10), .7 * vessels(white2 * 3.6 + f.id.yz * 30., .12)) * smoothstep(wide, wide + .5, a); vec3 ball = mix(vec3(.30, .28, .17), vec3(.16, .15, .07), noise2(white2 * 1.3 + 40.)) * mix(1., .45, smoothstep(wide + .2, 1.4, a)); ball = mix(ball, vec3(.26, .02, .015), blood * .85);
        float shade = mix(.22, 1., smoothstep(0., .30, lid - off)); glow = mix(glow, light * .07 * look.y * wake * shade, bare); s.baseColor = mix(s.baseColor, mix(ball, light * .9 + .004, iris) * shade, bare); s.metallic = mix(s.metallic, 0., bare); s.roughness = mix(s.roughness, .06, bare); s.normal = mix(s.normal, normalize(dir + (e - dir) * .2), bare); s.occlusion = mix(s.occlusion, 1., bare * .8);
        float white = smoothstep(.5, 1., look.w); glow += bare * (look.w * (light * 1.6 + ball * .05) + white * vec3(.9, 1., .55) * (.25 + 1.6 * iris * hole));
        glow += bare * cat * (vec3(.75, 1., .38) * (2.6 * (1. - hole) + .75 * iris * (.6 + .8 * fibre)) + ball * .25);
        // A bright, wet edge where the lid ends.
        glow += green * .05 * look.y * smoothstep(.09, 0., abs(off - lid)) * wake;
    }
    // A mouth. It has no use for it. It opens because something that it ate once had one.
    float gape = smoothstep(.35, .75, f.age) * own * inside * (1. - step(f.id.y, look.x)) * smoothstep(.06, .08, r / size1) * smoothstep(.30, .23, r / size1) * step(fract(f.id.z * 3.3), .30);
    if (gape > .02) {
        vec3 to = normalize(n + (hash33(f.id.zxy * 50.) - .5) * .9), u = normalize(cross(to, f.id - .5)), w = cross(u, to); vec2 at = vec2(dot(dir, u), dot(dir, w)); float up2 = dot(dir, to), turn = atan(at.y, at.x);
        vec2 wide = vec2(.30 + .20 * gape, .04 + .38 * gape) * (1. + .10 * (noise2(vec2(turn * 2.2, f.id.x * 40.)) - .5)); float m = length(at / wide), fold = noise2(vec2(turn * 13., f.id.y * 30.)), bite = m + .10 * (fold - .5);
        if (up2 > 0. && bite < 1.45) {
            float lip = smoothstep(1.45, 1.05, bite), hole = smoothstep(1.02, .92, bite), many = 15. + floor(f.id.x * 9.), part = turn / 6.2832 * many, which = floor(part), long2 = .22 + .34 * hash21(vec2(which, f.id.z * 91.)), across = abs(fract(part) - .5) * 2.;
            // Teeth stand on the inside of the lips, point to the middle, and no two are alike.
            float from = 1. - m, tooth = hole * smoothstep(.10, -.06, across - (1. - from / long2) * .85) * step(from, long2) * step(.16, hash21(vec2(which + 4., f.id.y * 77.)));
            // The throat goes down in rings, wet and dark.
            float deep = clamp(from, 0., 1.), ring = noise2(vec2(deep * 9. - i.time * .7, turn * 1.5)); vec3 gullet = mix(vec3(.075, .016, .014), vec3(.010, .004, .004), smoothstep(.0, .65, deep)) * (.6 + .8 * ring);
            vec3 bone = mix(vec3(.30, .26, .15), vec3(.10, .06, .03), smoothstep(.45, .0, from / long2)) * (.7 + .5 * across);
            vec3 rimmed = mix(s.baseColor, vec3(.060, .020, .021) * (.5 + fold), lip * .75 * (1. - hole)); s.baseColor = mix(rimmed, mix(gullet, bone, tooth), hole); glow *= 1. - hole; s.metallic *= 1. - lip; s.roughness = mix(s.roughness, mix(.10, .28, tooth), hole);
            vec3 out2 = normalize(u * at.x + w * at.y); s.normal = normalize(s.normal + lip * (1. - hole) * out2 * .3 * gape * sign(bite - 1.2) + u * (fold - .5) * lip * .7 * (1. - hole) - hole * (1. - tooth) * out2 * 1.2 + tooth * (u * (fract(part) - .5) * 1.1)); s.occlusion = mix(s.occlusion, mix(.25, .9, tooth), hole); wave *= 1. - hole;
        }
    }
    s.emissive = glow * mix(.3, 1., open) * (1. + look.z * .8);
    // The vertex colour carries how high the skin stands, which is no transparency.
    s.alpha = 1.;
}
