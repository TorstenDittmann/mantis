// Prints and blood on the ground. UV: metres from the middle of the mark, V ahead. Vertex color: x what it is, y a number of its own, z how clear or how wet it is, w 0 beside the water and 1 on dry earth.
//   0 foot of the great ape, 1 its knuckles, 2 paw of a dog, 3 hoof of a deer, 4 straw sandal, 5 scuffed earth, 6 drops of blood, 7 smeared blood, 8 pool of blood, 9 bare foot, 10 wooden sandal
float rod(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a, q = p - a; float t = clamp(dot(q, d) / dot(d, d), 0., 1.); return length(q - d * t) - mix(ra, rb, t); }
float egg(vec2 p, vec2 at, vec2 r) { vec2 q = (p - at) / r; float l = length(q); return l < 1e-4 ? -min(r.x, r.y) : l * (l - 1.) / length(q / r); }
float join(float a, float b, float k) { float h = max(k - abs(a - b), 0.) / k; return min(a, b) - h * h * k * .25; }
float dice(float a, float b) { return hash21(vec2(floor(a * 97.) + b * 3.7, b * 11.3 + 5.)); }

// How far a point is outside of the shape.
float shape(vec2 p, float kind, float own) {
    p += (vec2(noise2(p * 55. + own * 40.), noise2(p * 55. + own * 40. + 31.)) - .5) * .009;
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
    if (kind < 5.5) return egg(p, vec2(0.), vec2(.17, .24)) + (noise2(p * 26. + own * 9.) - .5) * .12;
    float d = join(egg(p, vec2(0., -.075), vec2(.027, .033)), egg(p, vec2(.004, .045), vec2(.042, .036)), .05); d = join(d, rod(p, vec2(.018, -.06), vec2(.024, .03), .020, .024), .02);
    d = min(d, egg(p, vec2(-.028, .098), vec2(.013, .016))); for (int k = 0; k < 4; k++) { float s = float(k); d = min(d, egg(p, vec2(-.006 + s * .0155, .101 - s * s * .0035), vec2(.0082 - s * .0006, .0098))); } return d;
}
// Blood: a thick drop, its splash ahead of it, and small ones that flew on.
float blood(vec2 p, float kind, float own) {
    float d; vec2 q = p + (vec2(noise2(p * 38. + own * 70.), noise2(p * 38. + own * 70. + 17.)) - .5) * .020;
    if (kind < 6.5) {
        d = egg(q, vec2(0.), vec2(.030 + .014 * dice(own, 1.), .040 + .020 * dice(own, 2.)));
        for (int k = 0; k < 7; k++) { float f = float(k), way = (dice(own, f + 3.) - .5) * 1.9, far = .045 + .13 * dice(own, f + 13.) * dice(own, f + 33.), r = .0035 + .011 * dice(own, f + 23.) * (1. - far * 4.); vec2 to = vec2(sin(way), cos(way)); d = join(d, rod(q, to * far, to * (far + r * 1.8), max(r, .002), max(r * .35, .001)), .010); }
    }
    else if (kind < 7.5) { d = 1.; for (int k = 0; k < 5; k++) { float f = float(k); d = join(d, rod(q, vec2(-.07 + f * .034, -.10 + .05 * dice(own, f)), vec2(-.075 + f * .040, .10 + .09 * dice(own, f + 9.)), .016, .004), .014); } d += (noise2(p * vec2(140., 16.) + own * 9.) - .45) * .018; }
    else { d = egg(q, vec2(0.), vec2(.17, .20)) + (noise2(p * 13. + own * 31.) - .5) * .13; for (int k = 0; k < 6; k++) { float f = float(k), way = dice(own, f) * 6.28; d = join(d, length(q - vec2(sin(way), cos(way)) * (.18 + .09 * dice(own, f + 8.))) - .010 - .022 * dice(own, f + 5.), .022); } }
    return d;
}
// A dead leaf that the foot pressed in, or that came to lie at its edge: how far outside, and where along it.
vec3 leaf(vec2 p, float own, float n) {
    float a = dice(own, n) * 6.28; vec2 at = vec2(dice(own, n + 1.) - .5, dice(own, n + 2.) - .5) * vec2(.20, .34), q = p - at; q = vec2(cos(a) * q.x + sin(a) * q.y, cos(a) * q.y - sin(a) * q.x);
    float l = .034 + .022 * dice(own, n + 3.), t = clamp(q.y / l * .5 + .5, 0., 1.), w = l * .52 * sin(3.1416 * pow(t, .8)) * (1. + .10 * sin(q.y * 520.)); return vec3(max(abs(q.x) - w, abs(q.y) - l), q);
}
float leaves(vec2 p, float kind, float own, out vec3 near, out float which) {
    near = vec3(1.); which = 0.; if (kind > 5.5 && kind < 8.5 || kind > 1.5 && kind < 3.5) return 1.;
    for (int k = 0; k < 4; k++) { float n = float(k) * 5. + 40.; if (dice(own, n + 4.) > .62) continue; vec3 d = leaf(p, own, n); if (d.x < near.x) { near = d; which = dice(own, n + 5.); } } return near.x;
}
// The weight goes over the print from the heel to the toes, and more to one side.
float weight(vec2 p, float kind, float own) {
    float side = (dice(own, 60.) - .5) * 5.; if (kind < .5 || kind > 8.5) return clamp(.78 + .55 * exp(-pow((p.y + .16) / .075, 2.)) + .75 * smoothstep(.02, .10, p.y) * dice(own, 61.) + p.x * side, .45, 1.8);
    if (kind < 1.5) return clamp(1.1 + p.y * 9. + p.x * side, .5, 1.8); return clamp(1. + (p.y * (dice(own, 62.) - .3) * 9. + p.x * side), .5, 1.6);
}
float high(vec2 p, float kind, float own) {
    if (kind > 5.5 && kind < 8.5) { float d = blood(p, kind, own); return .0022 * smoothstep(.0010, -.012, d) * (.6 + .4 * noise2(p * 60. + own * 9.)); }
    float d = shape(p, kind, own), big = kind < 1.5 ? 1. : kind < 3.5 ? .45 : kind < 4.5 ? .6 : kind < 5.5 ? .9 : .6, floor0 = smoothstep(.001, -.010 * big, d), press = weight(p, kind, own);
    float crumb = noise2(p * 210. + own * 13.) * .6 + noise2(p * 90. + own * 7.) * .7, clod = noise2(p * 38. + own * 17.);
    // The earth gives way to one side, so the rim is high there and torn, and nearly nothing across from it.
    float turn = dice(own, 63.) * 6.28, lean = .5 + .5 * dot(normalize(p + vec2(1e-4)), vec2(cos(turn), sin(turn))); lean *= lean;
    float h = -.026 * big * press * smoothstep(.005 * big, -.015 * big, d) + .019 * big * lean * exp(-pow(max(d, 0.) / (.013 * big) - .7, 2.) * 1.3) * smoothstep(.10, .85, clod * .8 + crumb * .35);
    // Under the foot the earth is smooth and has fine cracks. Outside it is loose.
    h += .0028 * crumb * smoothstep(.05, 0., d) * (1. - .88 * floor0) + .0035 * clod * floor0 - .0016 * floor0 * smoothstep(.09, .0, abs(noise2(p * 34. + own * 3.) - .5));
    if (kind > 3.5 && kind < 4.5) h += .0022 * sin(p.y * 520. + sin(p.x * 130.)) * smoothstep(0., -.01, d);
    if (kind > 4.5 && kind < 5.5) h += .016 * (crumb - .6);
    vec3 l; float w; float f = leaves(p, kind, own, l, w); if (f < .004) h += .0022 * smoothstep(.0008, -.0012, f) - .0008 * smoothstep(.0014, 0., abs(l.y)) * smoothstep(0., -.002, f);
    return h;
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv), p = i.uv;
    float kind = floor(i.color.x * 10. + .5), own = i.color.y, clear = i.color.z, damp = 1. - i.color.w, det = ux.x * uy.y - ux.y * uy.x; det = abs(det) < 1e-12 ? 1e-12 : det;
    vec3 across = (px * uy.y - py * ux.y) / det, along = (py * ux.x - px * uy.x) / det;
    float e = max(.0010, .5 * max(length(ux), length(uy))), h = high(p, kind, own), pond = 0.;
    vec3 n = normalize(i.normal); vec3 up = n; n = normalize(n - (across * (high(p + vec2(e, 0.), kind, own) - h) + along * (high(p + vec2(0., e), kind, own) - h)) / e * smoothstep(.02, .003, e));
    float grain = noise2(p * 300. + own * 50.);
    if (kind > 5.5 && kind < 8.5) {
        // Blood sinks into the earth and leaves a dark stain. Only where it is thick and new it stands wet.
        float d = blood(p, kind, own), wet = smoothstep(.25, .9, clear) * smoothstep(-.004, -.012, d) * smoothstep(.25, .5, noise2(p * 46. + own * 21.) + clear * .35), soak = smoothstep(.016, -.002, d + .010 * noise2(p * 120.));
        s.baseColor = mix(vec3(.050, .012, .007), mix(vec3(.020, .0040, .0026), vec3(.022, .0014, .0010), clear), smoothstep(.001, -.004, d)) * (.75 + .5 * grain); s.roughness = mix(.88, .10, wet); s.alpha = max(soak * .50, smoothstep(.0012, -.0010, d) * .95);
    }
    else {
        float d = shape(p, kind, own), deep = smoothstep(.003, -.010, d), rim = smoothstep(.034, .004, d), lift = smoothstep(.001, .010, h);
        s.baseColor = mix(vec3(.082, .056, .036), vec3(.030, .020, .013), deep) * (.65 + .7 * grain) * mix(1., .72, damp); s.roughness = mix(.95, mix(.74, .42, damp), deep); s.alpha = clear * max(deep * .94, rim * max(lift * .9, rim * (.08 + .35 * grain * grain)));
        if (kind > 4.5 && kind < 5.5) s.alpha = clear * .62 * smoothstep(.01, -.075, d) * smoothstep(.15, .75, noise2(p * 24. + own * 5.) + .35 * grain);
        vec3 l; float w, f = leaves(p, kind, own, l, w), on = smoothstep(.0008, -.0008, f) * step(d, .035);
        s.baseColor = mix(s.baseColor, mix(vec3(.135, .052, .016), vec3(.075, .044, .022), w) * (.6 + .5 * noise2(p * 160.)) * mix(1., .55, deep), on); s.roughness = mix(s.roughness, .62, on); s.alpha = max(s.alpha, on * smoothstep(.1, .4, clear));
        // Beside the stream the ground water comes up and fills what is deepest.
        pond = smoothstep(.55, .95, damp) * smoothstep(-.0185, -.0215, h) * clear; s.baseColor = mix(s.baseColor, vec3(.006, .007, .007), pond); s.roughness = mix(s.roughness, .035, pond); s.alpha = max(s.alpha, pond); n = normalize(mix(n, up, pond));
        s.occlusion = mix(mix(1., .45, smoothstep(.002, -.008, d)), 1., pond);
    }
    s.normal = n; s.metallic = 0.;
}
