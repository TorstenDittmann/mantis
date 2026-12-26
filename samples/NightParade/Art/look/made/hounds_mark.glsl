// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Prints and blood on the ground. UV: metres from the middle of the mark, V ahead. Vertex color: x what it is and the share of path, y a number of its own and the share of moss, z how clear or how wet it is, w 0 beside the water, 1 on dry earth and below 0 where rain stands in it.
//   0 foot of the great ape, 1 its knuckles, 2 paw of a dog, 3 hoof of a deer, 4 straw sandal, 5 scuffed earth, 6 drops of blood, 7 smeared blood, 8 pool of blood, 9 bare foot, 10 wooden sandal
float rod(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a, q = p - a; float t = clamp(dot(q, d) / dot(d, d), 0., 1.); return length(q - d * t) - mix(ra, rb, t); }
float egg(vec2 p, vec2 at, vec2 r) { vec2 q = (p - at) / r; float l = length(q); return l < 1e-4 ? -min(r.x, r.y) : l * (l - 1.) / length(q / r); }
float join(float a, float b, float k) { float h = max(k - abs(a - b), 0.) / k; return min(a, b) - h * h * k * .25; }
float dice(float a, float b) { return hash21(vec2(floor(a * 97.) + b * 3.7, b * 11.3 + 5.)); }

// How far a point is outside of the shape.
float shape(vec2 p, float kind, float own) {
    p += (vec2(soften(p * 55. + own * 40.), soften(p * 55. + own * 40. + 31.)) - .5) * .009;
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
    if (kind < 5.5) return egg(p, vec2(0.), vec2(.17, .24)) + (soften(p * 26. + own * 9.) - .5) * .12;
    float d = join(egg(p, vec2(0., -.075), vec2(.027, .033)), egg(p, vec2(.004, .045), vec2(.042, .036)), .05); d = join(d, rod(p, vec2(.018, -.06), vec2(.024, .03), .020, .024), .02);
    d = min(d, egg(p, vec2(-.028, .098), vec2(.013, .016))); for (int k = 0; k < 4; k++) { float s = float(k); d = min(d, egg(p, vec2(-.006 + s * .0155, .101 - s * s * .0035), vec2(.0082 - s * .0006, .0098))); } return d;
}
// Blood: a thick drop, its splash ahead of it, and small ones that flew on. Down is the way the ground falls, as long as it is steep.
float blood(vec2 p, float kind, float own, vec2 down) {
    float d; vec2 q = p + (vec2(soften(p * 38. + own * 70.), soften(p * 38. + own * 70. + 17.)) - .5) * .020;
    if (kind < 6.5) {
        d = egg(q, vec2(0.), vec2(.030 + .014 * dice(own, 1.), .040 + .020 * dice(own, 2.)));
        for (int k = 0; k < 7; k++) { float f = float(k), way = (dice(own, f + 3.) - .5) * 1.9, far = .045 + .13 * dice(own, f + 13.) * dice(own, f + 33.), r = .0035 + .011 * dice(own, f + 23.) * (1. - far * 4.); vec2 to = vec2(sin(way), cos(way)); d = join(d, rod(q, to * far, to * (far + r * 1.8), max(r, .002), max(r * .35, .001)), .010); }
    }
    else if (kind < 7.5) { d = 1.; for (int k = 0; k < 5; k++) { float f = float(k); d = join(d, rod(q, vec2(-.07 + f * .034, -.10 + .05 * dice(own, f)), vec2(-.075 + f * .040, .10 + .09 * dice(own, f + 9.)), .016, .004), .014); } d += (soften(p * vec2(140., 16.) + own * 9.) - .45) * .018; }
    else { d = egg(q, vec2(0.), vec2(.15, .18)) + (soften(p * 13. + own * 31.) - .5) * .13; for (int k = 0; k < 6; k++) { float f = float(k), way = dice(own, f) * 6.28; d = join(d, length(q - vec2(sin(way), cos(way)) * (.18 + .09 * dice(own, f + 8.))) - .010 - .022 * dice(own, f + 5.), .022); } }
    // On a slope it runs: threads that wander round what lies in their way, and a heavy drop at the end of each.
    float steep = length(down); if (steep > .03) {
        vec2 to = down / steep; float t = dot(p, to), x = dot(p, vec2(to.y, -to.x)), big = kind > 7.5 ? 1. : kind > 6.5 ? .55 : .42;
        for (int k = 0; k < 4; k++) {
            float f = float(k), from = (f - 1.5) * .060 * big + (dice(own, f + 70.) - .5) * .05 * big, far = big * (.16 + .30 * dice(own, f + 75.)) * smoothstep(.03, .28, steep) + .05 * big; if (dice(own, f + 80.) > .8) continue;
            float bend = x - from - (soften(vec2(t * 24., own * 50. + f * 7.)) - .5) * .055 * smoothstep(0., .12, t) - (soften(vec2(t * 85., own * 30. + f * 3.)) - .5) * .014, along = clamp(t / far, 0., 1.), thick = mix(.019, .009, along) * sqrt(big) + .011 * sqrt(big) * smoothstep(.84, .97, along);
            d = join(d, max(length(vec2(bend, max(t - far, 0.))) - thick, -t - .02), .016);
        }
    }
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
    float d = shape(p, kind, own), big = kind < 1.5 ? 1. : kind < 3.5 ? .45 : kind < 4.5 ? .6 : kind < 5.5 ? .9 : .6, floor0 = smoothstep(.001, -.010 * big, d), press = weight(p, kind, own);
    float crumb = soften(p * 210. + own * 13.) * .6 + soften(p * 90. + own * 7.) * .7, clod = soften(p * 38. + own * 17.);
    // The earth gives way to one side, so the rim is high there and torn, and nearly nothing across from it.
    float turn = dice(own, 63.) * 6.28, lean = .5 + .5 * dot(normalize(p + vec2(1e-4)), vec2(cos(turn), sin(turn))); lean *= lean;
    float h = -.026 * big * press * smoothstep(.005 * big, -.015 * big, d) + .019 * big * lean * exp(-pow(max(d, 0.) / (.013 * big) - .7, 2.) * 1.3) * smoothstep(.10, .85, clod * .8 + crumb * .35);
    // Under the foot the earth is smooth and has fine cracks. Outside it is loose.
    h += .0028 * crumb * smoothstep(.05, 0., d) * (1. - .88 * floor0) + .0035 * clod * floor0 - .0016 * floor0 * smoothstep(.09, .0, abs(soften(p * 34. + own * 3.) - .5));
    if (kind > 3.5 && kind < 4.5) h += .0022 * sin(p.y * 520. + sin(p.x * 130.)) * smoothstep(0., -.01, d);
    if (kind > 4.5 && kind < 5.5) h += .016 * (crumb - .6);
    vec3 l; float w; float f = leaves(p, kind, own, l, w); if (f < .004) h += .0022 * smoothstep(.0008, -.0012, f) - .0008 * smoothstep(.0014, 0., abs(l.y)) * smoothstep(0., -.002, f);
    return h;
}
// The floor of the forest at a place, as Island draws it: the color, and the height of what lies there. A macro, because a function cannot take a texture on every backend.
#define FLOOR(at, into) { vec4 a0 = texture(litter, (at) / 1.25), b0 = texture(mossy, (at) / 1.1); float fine = cloud((at) * 3.1), wide = cloud((at) * .23), crumbs = texture(shingle, (at).yx / .9).a; vec4 e0 = vec4(mix(vec3(.050, .034, .022), vec3(.095, .068, .045), fine) * (.75 + .5 * crumbs), .30 + .25 * crumbs); e0 = mix(e0, vec4(a0.rgb * .8, a0.a), smoothstep(.55, .85, a0.a + .5 * (wide - .5)) * .8); a0.rgb *= mix(vec3(.62, .60, .60), vec3(1.15, 1.05, .95), wide); b0.rgb *= mix(vec3(.45, .52, .42), vec3(.82, .76, .55), fine); vec3 r0 = vec3(a0.a, b0.a * .9 + .1, e0.a) * .6 + share; r0 *= step(vec3(.004), share); float t0 = max(r0.x, max(r0.y, r0.z)); r0 = max(r0 - t0 + .16, 0.); r0 /= r0.x + r0.y + r0.z; into = a0 * r0.x + b0 * r0.y + e0 * r0.z; }
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
void detailed(inout Surface s, SurfaceInput i) {
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv), p = i.uv, ground = i.position.xz;
    float what = i.color.x * 11. + .001, kind = floor(what), mine = i.color.y * 64. + .001, own = (floor(mine) + .5) / 64., heavy = max(i.color.z - 1., 0.), clear = min(i.color.z, 1.), flood = step(i.color.w, -.01), damp = 1. - max(i.color.w, 0.), det = ux.x * uy.y - ux.y * uy.x; det = abs(det) < 1e-12 ? 1e-12 : det;
    vec3 across = (px * uy.y - py * ux.y) / det, along = (py * ux.x - px * uy.x) / det, up = normalize(i.normal);
    float path = fract(what), moss = fract(mine) * (1. - path); vec3 share = vec3(max(0., 1. - path - moss), moss, path); float e = max(.0010, .5 * max(length(ux), length(uy))), near = smoothstep(.02, .003, e), grain = soften(p * 300. + own * 50.);
    vec4 here; FLOOR(ground, here);
    if (kind > 5.5 && kind < 8.5) {
        // It fills what is low between needles and leaves first, and what stands out of it stays dry. Around it the ground has drunk.
        vec3 fall = vec3(up.x, 0., up.z) / max(up.y, .2); vec2 down = vec2(dot(fall, across), dot(fall, along)); float d = blood(p, kind, own, down), fill = max(d, -.045) + (here.a - .45) * mix(.050, .085, smoothstep(-.012, -.030, d)), k = max(e, .0012);
        float film = smoothstep(k, -k, fill), thick = smoothstep(-.004, -.034, fill), soak = smoothstep(.030, -.004, d + .016 * soften(p * 90.) + (here.a - .4) * .02), wet = smoothstep(.2, .8, clear);
        vec3 c = here.rgb * mix(vec3(1.), vec3(.62, .36, .30), soak), red = mix(vec3(.050, .011, .006), vec3(.066, .0030, .0014), clear); c = mix(c, mix(here.rgb * vec3(.55, .09, .06) + red * .35, red * mix(1., .55, thick), .35 + .65 * thick), film);
        float d1 = blood(p + vec2(e, 0.), kind, own, down) - d, d2 = blood(p + vec2(0., e), kind, own, down) - d;
        // Thick blood has a round edge and lies level.
        s.normal = normalize(up + (across * d1 + along * d2) / e * film * (1. - thick) * .22 * near); s.baseColor = c * (.85 + .3 * grain * (1. - thick)); s.roughness = mix(mix(.92, .74, soak), mix(.66, mix(.44, .11, thick), wet), film);
        s.alpha = max(soak * .92, film); s.occlusion = mix(mix(.55, 1., here.a), 1., film); s.metallic = 0.; return;
    }
    float h = high(p, kind, own); vec2 slope = vec2(high(p + vec2(e, 0.), kind, own) - h, high(p + vec2(0., e), kind, own) - h) / e;
    // Whoever carries something heavy goes in deeper, and more earth comes up beside it.
    h *= mix(1., .5, flood); slope *= mix(1., .6, flood); h *= 1. + 1.3 * heavy; slope *= 1. + 1.3 * heavy;
    float d = shape(p, kind, own), big = kind < 1.5 ? 1. : kind < 3.5 ? .45 : .7, deep = smoothstep(.003 * big, -.011 * big, d), rim = smoothstep(.040 * big, .004 * big, d) * (1. - deep), scuffed = step(4.5, kind) * step(kind, 5.5);
    // The needles went aside with the foot, so the picture is drawn out over the rim and lies on its side there.
    vec2 pushed = ground - (across.xz * slope.x + along.xz * slope.y) * .012 * rim * near; vec4 beside; FLOOR(pushed, beside);
    // What the foot held is pressed flat into dark damp earth. Where the weight was, the earth itself shows.
    float bare = smoothstep(.35, .75, weight(p, kind, own) * .55 + soften(p * 42. + own * 12.) * .55 - here.a * .35 + damp * .25), clod = soften(p * 120. + own * 5.); vec3 mud = mix(vec3(.046, .028, .016), vec3(.086, .053, .029), clod * .6 + grain * .4) * mix(1., .68, damp);
    vec3 flat_ = mix(here.rgb * vec3(.58, .50, .45), mud, bare * mix(.55, .80, path)), c = mix(beside.rgb * mix(1., 1.22, rim), flat_, deep);
    // Earth that came up lies in crumbs on the rim.
    float up_ = smoothstep(.002, .010, h) * smoothstep(.42, .62, clod * .6 + grain * .5); c = mix(c, mud * 1.25, up_ * .55);
    if (scuffed > .5) { deep = smoothstep(.01, -.09, d) * smoothstep(.2, .6, soften(p * 24. + own * 5.) + .3 * grain); c = mix(beside.rgb, mud, deep * .85); }
    vec3 l; float w, f = leaves(p, kind, own, l, w), on = smoothstep(.0008, -.0008, f) * step(d, .035);
    c = mix(c, mix(vec3(.135, .052, .016), vec3(.075, .044, .022), w) * (.6 + .5 * soften(p * 160.)) * mix(1., .55, deep), on);
    // The heights of the needles bend the light beside the print, and hardly any more under it.
    const float q = .0045; vec4 hx, hz; FLOOR(pushed + vec2(q, 0.), hx); FLOOR(pushed + vec2(0., q), hz); float relief = .022 * mix(1.2, .30, deep) / q * near;
    vec3 n = normalize(up - (across * slope.x + along * slope.y) * near - relief * vec3(hx.a - beside.a, 0., hz.a - beside.a));
    s.baseColor = c; s.roughness = mix(mix(.90, mix(.80, .46, max(damp, bare * .45)), deep), .62, on); s.occlusion = mix(mix(.45, 1., beside.a), mix(.55, .85, smoothstep(-.030, -.012, h)), deep);
    s.alpha = clear * max(max(deep, rim), up_ * .9); if (scuffed > .5) s.alpha = clear * smoothstep(.03, -.06, d); s.alpha = max(s.alpha, on * smoothstep(.1, .4, clear));
    if (flood > .5) {
        // Shallow and full to the brim: the water lies level, takes the light of the sky and lets the mud through at its edge.
        float wet = smoothstep(.0035, -.0035, d + (clod - .5) * .010) * clear, lap = smoothstep(.012, -.012, d); vec2 stir = vec2(soften(p * 34. + own * 9.), soften(p * 34. + own * 9. + 21.)) - .5;
        s.baseColor = mix(s.baseColor * mix(1., .70, smoothstep(.030, .0, d)), mix(vec3(.13, .115, .095), vec3(.31, .325, .335), lap), wet); s.metallic = .85 * wet; s.roughness = mix(s.roughness, .07, wet); s.alpha = max(s.alpha, wet); s.normal = normalize(mix(n, up + (across * stir.x + along * stir.y) * .05, wet)); s.occlusion = mix(s.occlusion, 1., wet); return;
    }
    // Beside the stream the ground water comes up and fills what is deepest.
    float pond = smoothstep(.55, .95, damp) * smoothstep(-.0185, -.0215, h) * clear; s.baseColor = mix(s.baseColor, vec3(.012, .012, .010), pond); s.roughness = mix(s.roughness, .035, pond); s.alpha = max(s.alpha, pond); s.normal = normalize(mix(n, up, pond)); s.occlusion = mix(s.occlusion, 1., pond); s.metallic = 0.;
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
