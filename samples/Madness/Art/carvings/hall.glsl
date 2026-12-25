// Dressed blocks for the places of the histories, laid from the world itself, so any box will do. The vertex color tints, its alpha is 1 for blocks and less for a piece
// by itself: .3 painted with ochre, .2 with verdigris, 0 almost bare.
//   alive  x how much of the paint has come back, or less than nothing for what is not there and only black, y how wet the floor is, z the level that the silt reaches, w how much snow lies
//   crude  x 1 where nobody finished the work: raw faces, and the red lines of the carver; y 1 for the bed of a sea before anybody built on it
//+ stonework.glsl
float drifts(vec2 p) { p = mat2(.86, .51, -.51, .86) * p; p += .9 * vec2(noise2(p * .31), noise2(p * .27 + 9.)); vec2 q = mat2(.54, .84, -.84, .54) * p; return noise2(p * vec2(.35, .9)) * .55 + noise2(q * vec2(1.1, 2.1)) * .25 + noise2(p * vec2(2.9, 4.7) + 3.) * .13 + noise2(q * 11.) * .07; }
void surface(inout Surface s, SurfaceInput i) {
    if (alive.x < 0.) { s.baseColor = vec3(0.); s.roughness = 1.; s.specular = 0.; return; }
    vec3 n = normalize(i.normal), q = i.position, m = abs(n); float flat2 = step(max(m.x, m.z), m.y), loose = 1. - step(.5, i.color.a); vec2 p = loose > .5 ? i.uv : flat2 > .5 ? q.xz : m.x > m.z ? vec2(q.z, q.y) : vec2(q.x, q.y);
    float close = 1. - smoothstep(4., 16., distance(cameraPosition(), q)); vec2 size = flat2 > .5 ? vec2(2.4, 2.4) : vec2(2.7, .9144 * 1.5); vec2 g = p / size; float row = floor(g.y); g.x += .5 * mod(row, 2.) + .23 * hash21(vec2(row, 3.)) * (1. - flat2); vec2 cell = floor(g), f = fract(g);
    vec2 to = min(f, 1. - f) * size, side = sign(f - .5); to += .010 * (noise2(p * 9.) - .5); float j = min(to.x, to.y), wide = .012 + .010 * hash21(cell), joint = smoothstep(wide * 2.6, wide * .4, j) * (1. - loose), bevel = smoothstep(.075, .015, j) * (1. - loose), bed = crude.y; joint *= 1. - bed; bevel *= 1. - bed; cell *= 1. - bed;
    float up = flat2 > .5 && n.y > 0. ? .75 * smoothstep(.35, .7, noise2(p * .8)) : .25; Work w = stonework(p + 7.3 * hash21(cell), up * (1. - joint), 1. - .75 * joint - .2 * bevel, close); w.tone *= (.72 + .5 * hash21(cell + 5.)) * i.color.rgb;
    w.slope += (to.x < to.y ? vec2(side.x, 0.) : vec2(0., side.y)) * bevel * .5; w.slope += (vec2(noise2(p * 1.9 + 1.), noise2(p * 1.9 + 31.)) - .5) * .25;
    if (flat2 < .5) {
        // Water has stood here and left its lines, and soot of lamps hangs under the roof.
        float tide = noise2(vec2(p.x * .7, 4.)) * .12 + alive.z; w.tone *= mix(vec3(1.), vec3(.62, .72, .66), smoothstep(tide + .35, tide - .15, q.y)); w.tone = mix(w.tone, vec3(.30, .29, .24), .35 * smoothstep(.05, .0, abs(q.y - tide - .3)) * noise2(p * 13.));
        painted(w, mix(RED, OCHRE, step(.5, hash21(cell + 21.))), alive.x * .34 * step(.72, hash21(cell + 9.)) * (1. - joint) * (1. - loose), p, .85); if (loose > .5) painted(w, i.color.a > .25 ? OCHRE : i.color.a > .1 ? GREEN : RED, alive.x * (i.color.a > .1 ? .72 : .22), p, i.color.a > .1 ? .62 : .95);
    }
    float wet = flat2 * step(0., n.y) * alive.y * smoothstep(.38, .62, noise2(p * .55 + 3.) * .7 + noise2(p * 2.7) * .3 + joint * .25); w.tone *= 1. - .55 * wet; w.slope *= 1. - .9 * wet;
    if (bed > 0.) {
        // The bed of the sea as they carved water: long rows of waves that part and meet again, with ochre left in the cuts.
        vec2 c = p + 2.2 * vec2(noise2(p * .10 + 3.), noise2(p * .10 + 17.)) + .35 * vec2(noise2(p * .6), noise2(p * .6 + 9.)); // Rock that stands up lies in layers instead.
        if (flat2 < .5) c = vec2(c.x * .5, c.y * .62 + .5 * noise2(p * vec2(.18, .05))); float row2 = c.y * 1.15 + .55 * sin(c.x * .55 + 2.5 * noise2(p * .07)), w1 = fract(row2), seen = 1. - smoothstep(.22, .7, fwidth(row2)), rise = smoothstep(0., .80, w1) * smoothstep(1., .86, w1), cut2 = smoothstep(.90, .98, w1) + smoothstep(.05, 0., w1);
        cut2 = mix(.18, cut2, seen); rise = mix(.5, rise, seen); w.slope.y += (w1 < .82 ? -.42 : 1.5) * smoothstep(0., .06, w1) * seen; w.tone *= (.62 + .6 * rise) * (1. - .45 * clamp(cut2, 0., 1.)); w.sheen = max(w.sheen, .7 * smoothstep(.55, .85, rise)); painted(w, mix(GREEN, OCHRE, step(.62, noise2(p * .16 + 30.))), alive.x * clamp(cut2 + .25, 0., 1.) * .75, p, .7);
        float shell = noise2(p * 3.1 + 70.); w.tone = mix(w.tone, BONE * .8, smoothstep(.80, .84, shell) * .6);
    }
    if (crude.x > 0.) {
        float raw = noise2(p * .9 + 40.) * .6 + noise2(p * 3.7) * .4; w.slope = w.slope * 1.5 + (vec2(noise2(p * 2.6 + 11.), noise2(p * 2.6 + 51.)) - .5) * .7 * (1. - flat2); w.tone *= 1.25 * (.75 + .5 * raw);
        vec2 grid = abs(fract(p / .9144 + .5) - .5) * .9144; float ruled = smoothstep(.016, .006, min(grid.x, grid.y)) * smoothstep(.45, .55, noise2(p * .6 + 9.) + .25 * noise2(p * 7.)) * (1. - flat2); w.tone = mix(w.tone, vec3(.24, .045, .024), ruled * .8);
    }
    if (alive.w > 0.) {
        // Snow lies on what looks up, in long drifts, and blows against the foot of the walls.
        float drift = drifts(p), lies = alive.w * smoothstep(.55, .85, n.y + .5 * (drift - .5)), next = drifts(p + vec2(.07, 0.)) - drift, side2 = drifts(p + vec2(0., .07)) - drift;
        w.tone = mix(w.tone, vec3(.56, .60, .65) * (.80 + .3 * drift), lies); w.slope = mix(w.slope, vec2(next, side2) * 2.6 + (vec2(noise2(p * 160.), noise2(p * 160. + 7.)) - .5) * .25 * close, lies); w.sheen *= 1. - lies;
        float hoar = (1. - lies) * smoothstep(.62, .9, noise2(p * vec2(2., 1.1) + 77.) + .3 * noise2(p * 31.)); w.tone = mix(w.tone, vec3(.40, .43, .46), hoar * .25 * alive.w);
    }
    vec2 k = w.slope; vec3 t = flat2 > .5 ? vec3(1., 0., 0.) : m.x > m.z ? vec3(0., 0., 1.) : vec3(1., 0., 0.), b = flat2 > .5 ? vec3(0., 0., 1.) : vec3(0., 1., 0.);
    s.normal = loose > .5 ? tilted(n, q, i.uv, k) : normalize(n - t * k.x - b * k.y); s.baseColor = w.tone; s.roughness = mix(mix(.90, .42, w.sheen), .07, wet); s.occlusion = 1. - .5 * joint; s.specular = mix(mix(.5, 1., w.sheen), 1., wet);
}
