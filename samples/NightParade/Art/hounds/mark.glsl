// Prints and blood on the ground. UV: metres from the middle of the mark, V ahead. Vertex color: x what it is, y a number of its own, z how clear it is, w 1.
//   0 foot of the great ape, 1 its knuckles, 2 paw of a dog, 3 hoof of a deer, 4 straw sandal, 5 scuffed earth, 6 drops of blood, 7 smeared blood, 8 pool of blood, 9 bare foot
float rod(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a, q = p - a; float t = clamp(dot(q, d) / dot(d, d), 0., 1.); return length(q - d * t) - mix(ra, rb, t); }
float egg(vec2 p, vec2 at, vec2 r) { vec2 q = (p - at) / r; float l = length(q); return l < 1e-4 ? -min(r.x, r.y) : l * (l - 1.) / length(q / r); }
float join(float a, float b, float k) { float h = max(k - abs(a - b), 0.) / k; return min(a, b) - h * h * k * .25; }
float dice(float a, float b) { return hash21(vec2(floor(a * 97.) + b * 3.7, b * 11.3 + 5.)); }

// How far a point is outside of the shape.
float shape(vec2 p, float kind, float own) {
    p += (vec2(noise2(p * 55. + own * 40.), noise2(p * 55. + own * 40. + 31.)) - .5) * .009;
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
float high(vec2 p, float kind, float own) {
    if (kind > 5.5 && kind < 8.5) { float d = blood(p, kind, own); return .0035 * smoothstep(.0015, -.009, d); }
    float d = shape(p, kind, own), big = kind < 1.5 ? 1. : kind < 3.5 ? .45 : kind < 4.5 ? .6 : kind < 5.5 ? .9 : .6;
    float crumb = noise2(p * 210. + own * 13.) * .6 + noise2(p * 90. + own * 7.) * .7;
    // A floor pressed smooth, a steep wall, and earth pushed up around it.
    float h = -.021 * big * smoothstep(.004 * big, -.013 * big, d) + .0085 * big * exp(-pow(max(d, 0.) / (.011 * big) - .6, 2.) * 1.6) * (.45 + .8 * crumb);
    if (kind > 3.5 && kind < 4.5) h += .0022 * sin(p.y * 520. + sin(p.x * 130.)) * smoothstep(0., -.01, d);
    if (kind > 4.5 && kind < 5.5) h += .016 * (crumb - .6);
    return h + .0012 * crumb * smoothstep(.05, 0., d) * mix(.45, 1., smoothstep(-.012, .004, d));
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv), p = i.uv;
    float kind = floor(i.color.x * 10. + .5), own = i.color.y, clear = i.color.z, det = ux.x * uy.y - ux.y * uy.x; det = abs(det) < 1e-12 ? 1e-12 : det;
    vec3 across = (px * uy.y - py * ux.y) / det, along = (py * ux.x - px * uy.x) / det;
    float e = max(.0012, .5 * max(length(ux), length(uy))), h = high(p, kind, own);
    vec3 n = normalize(i.normal); n = normalize(n - (across * (high(p + vec2(e, 0.), kind, own) - h) + along * (high(p + vec2(0., e), kind, own) - h)) / e * smoothstep(.02, .003, e));
    float grain = noise2(p * 300. + own * 50.), edge;
    if (kind > 5.5 && kind < 8.5) {
        // Blood is thick and nearly black in the middle, and dries from its edge.
        float d = blood(p, kind, own), wet = smoothstep(-.001, -.007, d) * clear; edge = smoothstep(.0012, -.0008, d);
        s.baseColor = mix(vec3(.105, .010, .006), vec3(.052, .003, .002), smoothstep(0., -.014, d)) * (.8 + .4 * grain); s.roughness = mix(.62, .09, wet); s.alpha = edge * mix(.82, .97, wet);
    }
    else {
        float d = shape(p, kind, own), deep = smoothstep(.003, -.010, d), rim = smoothstep(.030, .006, d);
        s.baseColor = mix(vec3(.100, .070, .045), vec3(.030, .020, .013), deep) * (.65 + .7 * grain); s.roughness = mix(.95, .62, deep); s.alpha = clear * max(deep * .94, rim * rim * (.10 + .45 * grain * grain));
        if (kind > 4.5 && kind < 5.5) s.alpha *= .8;
    }
    s.normal = n; s.metallic = 0.; s.occlusion = kind > 5.5 && kind < 8.5 ? 1. : mix(1., .45, smoothstep(.002, -.008, shape(p, kind, own)));
}
