// Dressed blocks for the places of the histories, laid from the world itself, so any box will do. The vertex color tints, its alpha is 1 for blocks and less for a piece
// by itself: .3 painted with ochre, .2 with verdigris, 0 almost bare.
//   alive  x how much of the paint has come back, y how wet the floor is, z the level that the silt reaches
//+ stonework.glsl
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), q = i.position, m = abs(n); float flat2 = step(max(m.x, m.z), m.y), loose = 1. - step(.5, i.color.a); vec2 p = loose > .5 ? i.uv : flat2 > .5 ? q.xz : m.x > m.z ? vec2(q.z, q.y) : vec2(q.x, q.y);
    float close = 1. - smoothstep(4., 16., distance(cameraPosition(), q)); vec2 size = flat2 > .5 ? vec2(2.4, 2.4) : vec2(2.7, .9144 * 1.5); vec2 g = p / size; float row = floor(g.y); g.x += .5 * mod(row, 2.) + .23 * hash21(vec2(row, 3.)) * (1. - flat2); vec2 cell = floor(g), f = fract(g);
    vec2 to = min(f, 1. - f) * size, side = sign(f - .5); to += .010 * (noise2(p * 9.) - .5); float j = min(to.x, to.y), wide = .012 + .010 * hash21(cell), joint = smoothstep(wide * 2.6, wide * .4, j) * (1. - loose), bevel = smoothstep(.075, .015, j) * (1. - loose);
    float up = flat2 > .5 && n.y > 0. ? .75 * smoothstep(.35, .7, noise2(p * .8)) : .25; Work w = stonework(p + 7.3 * hash21(cell), up * (1. - joint), 1. - .75 * joint - .2 * bevel, close); w.tone *= (.72 + .5 * hash21(cell + 5.)) * i.color.rgb;
    w.slope += (to.x < to.y ? vec2(side.x, 0.) : vec2(0., side.y)) * bevel * .5; w.slope += (vec2(noise2(p * 1.9 + 1.), noise2(p * 1.9 + 31.)) - .5) * .25;
    if (flat2 < .5) {
        // Water has stood here and left its lines, and soot of lamps hangs under the roof.
        float tide = noise2(vec2(p.x * .7, 4.)) * .12 + alive.z; w.tone *= mix(vec3(1.), vec3(.62, .72, .66), smoothstep(tide + .35, tide - .15, q.y)); w.tone = mix(w.tone, vec3(.30, .29, .24), .35 * smoothstep(.05, .0, abs(q.y - tide - .3)) * noise2(p * 13.));
        painted(w, mix(RED, OCHRE, step(.5, hash21(cell + 21.))), alive.x * .34 * step(.72, hash21(cell + 9.)) * (1. - joint) * (1. - loose), p, .85); if (loose > .5) painted(w, i.color.a > .25 ? OCHRE : i.color.a > .1 ? GREEN : RED, alive.x * (i.color.a > .1 ? .72 : .22), p, i.color.a > .1 ? .62 : .95);
    }
    float wet = flat2 * step(0., n.y) * alive.y * smoothstep(.38, .62, noise2(p * .55 + 3.) * .7 + noise2(p * 2.7) * .3 + joint * .25); w.tone *= 1. - .55 * wet; w.slope *= 1. - .9 * wet;
    vec2 k = w.slope; vec3 t = flat2 > .5 ? vec3(1., 0., 0.) : m.x > m.z ? vec3(0., 0., 1.) : vec3(1., 0., 0.), b = flat2 > .5 ? vec3(0., 0., 1.) : vec3(0., 1., 0.);
    s.normal = loose > .5 ? tilted(n, q, i.uv, k) : normalize(n - t * k.x - b * k.y); s.baseColor = w.tone; s.roughness = mix(mix(.90, .42, w.sheen), .07, wet); s.occlusion = 1. - .5 * joint; s.specular = mix(mix(.5, 1., w.sheen), 1., wet);
}
