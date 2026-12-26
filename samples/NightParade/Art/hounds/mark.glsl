//= HAND vec4(.45, 3., .35, .06) HOLD .10
// Prints and blood on the ground. UV: metres from the middle of the mark, V ahead. Vertex color: x what it is and the share of path, y a number of its own and the share of moss, z how clear or how wet it is, w 0 beside the water, 1 on dry earth and below 0 where rain stands in it.
//   0 foot of the great ape, 1 its knuckles, 2 paw of a dog, 3 hoof of a deer, 4 straw sandal, 5 scuffed earth, 6 drops of blood, 7 smeared blood, 8 pool of blood, 9 bare foot, 10 wooden sandal
// It is painted: a dark flat shape, a light rim on the side to which the earth gave way, and nothing else. A trail must be read from ten steps away.
float rod(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a, q = p - a; float t = clamp(dot(q, d) / dot(d, d), 0., 1.); return length(q - d * t) - mix(ra, rb, t); }
float egg(vec2 p, vec2 at, vec2 r) { vec2 q = (p - at) / r; float l = length(q); return l < 1e-4 ? -min(r.x, r.y) : l * (l - 1.) / length(q / r); }
float join(float a, float b, float k) { float h = max(k - abs(a - b), 0.) / k; return min(a, b) - h * h * k * .25; }
float dice(float a, float b) { return hash21(vec2(floor(a * 97.) + b * 3.7, b * 11.3 + 5.)); }

// How far a point is outside of the shape.
float shape(vec2 p, float kind, float own) {
    // Two teeth of a wooden sandal, the front one deeper.
    if (kind > 9.5) { vec2 q = abs(p - vec2(0., .050)) - vec2(.043, .0095), r = abs(p - vec2(0., -.052)) - vec2(.041, .0085); return min(max(q.x, q.y), max(r.x, r.y)) - .003; }
    if (kind < .5) {
        // A long flat foot whose great toe stands off like a thumb.
        float d = join(rod(p, vec2(.010, -.165), vec2(.018, -.010), .050, .050), rod(p, vec2(.030, -.02), vec2(.012, .050), .044, .058), .05);
        d = join(d, rod(p, vec2(-.030, .000), vec2(-.098, .085), .026, .023), .020);
        d = join(d, rod(p, vec2(-.030, .095), vec2(-.036, .135), .018, .018), .008); d = join(d, rod(p, vec2(.002, .100), vec2(.004, .148), .018, .018), .008);
        d = join(d, rod(p, vec2(.034, .092), vec2(.042, .136), .017, .017), .008); return join(d, rod(p, vec2(.060, .068), vec2(.076, .108), .016, .015), .008);
    }
    if (kind < 1.5) {
        float d = 1.; for (int k = 0; k < 4; k++) { float x = -.066 + float(k) * .044; d = min(d, egg(p, vec2(x, .030 - 14. * (x - .01) * (x - .01) * .5), vec2(.020, .029))); }
        return min(d, rod(p, vec2(-.095, -.035), vec2(-.118, .005), .015, .013));
    }
    if (kind < 2.5) {
        float d = join(egg(p, vec2(0., -.012), vec2(.017, .013)), egg(p, vec2(0., -.019), vec2(.021, .009)), .008);
        for (int k = 0; k < 4; k++) { float s = float(k) - 1.5, m = step(abs(s), 1.); vec2 at = vec2(s * mix(.0155, .0170, m), mix(.008, .021, m)); d = min(d, egg(p, at, vec2(.0070, .0105))); d = min(d, rod(p, at + vec2(0., .0125), at + vec2(0., .0165), .0016, .0008)); }
        return d;
    }
    if (kind < 3.5) { p.x = abs(p.x); float d = rod(p, vec2(.013, -.022), vec2(.010, .012), .0105, .0070); return min(join(d, rod(p, vec2(.010, .012), vec2(.0055, .032), .0070, .0022), .006), egg(p, vec2(.013, -.050), vec2(.005, .006))); }
    if (kind < 4.5) return join(egg(p, vec2(0., .055), vec2(.050, .085)), egg(p, vec2(0., -.070), vec2(.040, .060)), .06);
    if (kind < 5.5) { float d = 1.; for (int k = 0; k < 4; k++) { float f = float(k); d = min(d, rod(p, vec2(-.115 + f * .075, -.10 - .10 * dice(own, f)), vec2(-.095 + f * .068, .04 + .15 * dice(own, f + 9.)), .040, .016)); } return d; }
    float d = join(egg(p, vec2(0., -.075), vec2(.027, .033)), egg(p, vec2(.004, .045), vec2(.042, .036)), .05); d = join(d, rod(p, vec2(.018, -.06), vec2(.024, .03), .020, .024), .02);
    d = min(d, egg(p, vec2(-.028, .098), vec2(.013, .016))); for (int k = 0; k < 4; k++) { float s = float(k); d = min(d, egg(p, vec2(-.006 + s * .0155, .101 - s * s * .0035), vec2(.0082 - s * .0006, .0098))); } return d;
}
// Blood: a thick drop, its splash ahead of it, and small ones that flew on. Down is the way the ground falls, and there it runs.
float blood(vec2 q, float kind, float own, vec2 down) {
    float d;
    if (kind < 6.5) { d = egg(q, vec2(0.), vec2(.030 + .014 * dice(own, 1.), .040 + .020 * dice(own, 2.))); for (int k = 0; k < 4; k++) { float f = float(k), way = (dice(own, f + 3.) - .5) * 1.9, far = .05 + .12 * dice(own, f + 13.), r = .005 + .010 * dice(own, f + 23.); vec2 to = vec2(sin(way), cos(way)); d = join(d, rod(q, to * far, to * (far + r * 1.8), r, r * .35), .010); } }
    else if (kind < 7.5) { d = 1.; for (int k = 0; k < 4; k++) { float f = float(k); d = join(d, rod(q, vec2(-.07 + f * .042, -.10 + .05 * dice(own, f)), vec2(-.075 + f * .050, .10 + .09 * dice(own, f + 9.)), .017, .004), .014); } }
    else { d = egg(q, vec2(0.), vec2(.15, .18)); for (int k = 0; k < 4; k++) { float f = float(k), way = dice(own, f) * 6.28; d = join(d, length(q - vec2(sin(way), cos(way)) * (.18 + .09 * dice(own, f + 8.))) - .012 - .022 * dice(own, f + 5.), .022); } }
    float steep = length(down); if (steep < .03) return d; vec2 to = down / steep; float big = kind > 7.5 ? 1. : .5;
    for (int k = 0; k < 2; k++) { float f = float(k), far = big * (.18 + .28 * dice(own, f + 75.)) * smoothstep(.03, .28, steep) + .04; vec2 from = vec2(to.y, -to.x) * (f - .5 + .5 * (dice(own, f + 70.) - .5)) * .09 * big; d = join(d, rod(q, from, from + to * far, .009, .014 * sqrt(big)), .016); }
    return d;
}
void surface(inout Surface s, SurfaceInput i) {
    float what = i.color.x * 11. + .001, kind = floor(what), mine = i.color.y * 64. + .001, own = (floor(mine) + .5) / 64., heavy = clamp(i.color.z - 1., 0., 1.), clear = min(i.color.z, 1.), damp = 1. - max(i.color.w, 0.), path = fract(what), moss = fract(mine) * (1. - path);
    // One slow look bends the outline as a hand would, the other makes the few flat patches inside.
    vec3 up = normalize(i.normal); float bent = noise2(i.uv * 42. + own * 40.) - .5, part = noise2(i.uv * mix(vec2(23.), vec2(34., 6.), step(4.5, kind) * step(kind, 5.5)) + own * 90.); vec2 p = i.uv + vec2(bent, -bent) * .009; float e = max(.0012, fwidth(i.uv.y));
    s.metallic = 0.; s.occlusion = 1.; s.normal = up;
    if (kind > 5.5 && kind < 8.5) {
        // Fresh blood is bright with one light in it, old blood brown and dull. Around it the ground has drunk.
        vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); float det = ux.x * uy.y - ux.y * uy.x; det = abs(det) < 1e-12 ? 1e-12 : det; vec3 fall = vec3(up.x, 0., up.z) / max(up.y, .2);
        float d = blood(p + bent * (kind > 7.5 ? .07 : .016), kind, own, vec2(dot(fall, px * uy.y - py * ux.y), dot(fall, py * ux.x - px * uy.x)) / det), film = smoothstep(e, -e, d), thick = smoothstep(.45, .55, part + smoothstep(0., -.03, d) * .4);
        s.baseColor = mix(vec3(.090, .040, .048), mix(vec3(.105, .026, .022), vec3(.150, .012, .014), clear) * mix(1.3, .75, thick), film); s.roughness = mix(.9, mix(.7, .22, clear), film); s.alpha = max(film, .45 * step(d, .014 * step(.45, part))); return;
    }
    float big = kind < 1.5 ? 1. : kind < 3.5 ? .45 : .7, scuffed = step(4.5, kind) * step(kind, 5.5), d = shape(p, kind, own) + scuffed * (part - .45) * .05, deep = smoothstep(e, -e, d + .001), turn = dice(own, 63.) * 6.28;
    // Earth that came up lies on one side only, broad there and thin at its ends. A heavy step throws up more.
    float lean = dot(normalize(p + vec2(1e-4)), vec2(cos(turn), sin(turn))), wide = big * (.016 + .012 * heavy) * smoothstep(-.35, .75, lean + bent), rim = smoothstep(wide, wide - 2. * e, d) * step(.001, wide) * (1. - deep) * (1. - scuffed);
    // Three grounds: leaves and earth, moss, and the trodden way. The print is their shade, a little violet, darker where the weight was.
    vec3 earth = mix(mix(vec3(.105, .060, .046), vec3(.052, .070, .040), smoothstep(.3, .6, moss)), vec3(.125, .080, .060), path); float press = smoothstep(.40, .52, part + .25 * (p.y / big) * (dice(own, 62.) - .3) * 8. + .2 * heavy);
    s.baseColor = mix(earth * vec3(1.75, 1.6, 1.35), earth * mix(vec3(.62, .54, .66), vec3(.36, .30, .44), press) * mix(1., .72, damp), deep); s.roughness = mix(.92, mix(.85, .5, damp), deep); s.alpha = clear * max(deep * mix(.94, .7, scuffed), rim * .85);
    // Beside the stream, and where rain has stood, water lies in it: level, and full of sky.
    float pond = max(step(i.color.w, -.01) * smoothstep(e, -e, d - .003), step(.75, damp) * press * smoothstep(-.006, -.010, d)) * clear;
    s.baseColor = mix(s.baseColor, vec3(.075, .092, .110), pond); s.roughness = mix(s.roughness, .08, pond); s.alpha = max(s.alpha, pond);
}
