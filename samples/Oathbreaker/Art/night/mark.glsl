// Marks that lie on whatever solid the box holds: blood, boot prints, ash and scars. Each pixel looks up the world behind it.
// i.instance: kind plus seed, opacity and one more where snow soaks it up, start in seconds, width by length. i.data: the center and the depth.
float markCell(vec2 p, float seed, float thick) {
    // Drops of their own around the splash, fewer and smaller farther out.
    vec2 g = p * 6., c = floor(g); float best = 0.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
        vec2 k = c + vec2(float(x), float(y)); float h = hash21(k + seed * 91.), far = length((k + .5) / 6.);
        vec2 at = k + .5 + (vec2(hash21(k + seed * 17. + 3.), hash21(k * 1.7 + seed * 53.)) - .5) * .8;
        float size = max((.10 + .34 * h) * (1.15 - far) * thick, .02), keep = step(far, min(h + .12, .92));
        best = max(best, keep * smoothstep(size, size * .35, length((g - at) * vec2(1., .72))));
    }
    return best;
}
// Thickness of the blood, from 0 at the rim to 1.
float markBlood(vec2 p, float seed, float grown) {
    float turn = atan(p.x, p.y), r = length(p);
    float rim = .30 + .20 * noise2(vec2(turn * 1.6 + 9., seed * 80.)) + .16 * pow(noise2(vec2(turn * 5. + 30., seed * 40.)), 3.) * (1.2 + sign(p.y));
    rim *= grown; float pool = smoothstep(rim, rim * .55, r * (1. + .3 * noise2(p * 7. + seed * 31.)));
    return max(pool, markCell(p, seed, grown) * .7);
}
// Depth of a boot print: the ball of the foot, the heel and the ridge the snow makes around them.
float markSole(vec2 p, float side) {
    p.x *= side; p.x += .10 * p.y * p.y;
    float ball = length((p - vec2(-.04, .30)) / vec2(.50, .56)), heel = length((p - vec2(.0, -.60)) / vec2(.38, .32)), waist = length((p - vec2(.05, -.2)) / vec2(.32, .5));
    float d = min(min(ball, heel), waist);
    return -smoothstep(1.02, .80, d) + .42 * smoothstep(1.5, 1.12, d) * smoothstep(.95, 1.08, d);
}
float markHeight(int kind, vec2 p, float seed) {
    if (kind == 1) return markSole(p, -1.);
    if (kind == 2) return markSole(p, 1.);
    float r = length(p) * (1. + .5 * (noise2(p * 3. + seed * 50.) - .5));
    return -.8 * smoothstep(.8, .45, r) * (.6 + .8 * noise2(p * 6. + seed * 20.)) + .4 * smoothstep(1., .85, r) * smoothstep(.65, .85, r);
}

// One stroke between two points, as thick as the pen at the middle and thin at its ends.
float markStroke(vec2 q, vec2 a, vec2 b, float pen) {
    vec2 w = b - a; float t = clamp(dot(q - a, w) / dot(w, w), 0., 1.); return smoothstep(pen, pen * .35, length(q - a - w * t) + pen * .55 * pow(abs(2. * t - 1.), 4.));
}
// Days in bundles of five, nine in a row. There are two hundred and fifteen.
float markDays(vec2 p, float wide, float seed) {
    vec2 g = (p * .5 + .5) * vec2(9., 5.), c = floor(g), q = (g - c - .5) * vec2(wide * 5. / 9., 1.); if (c.y > 3.5 && c.x > 6.5) return 0.;
    float best = 0., h = hash21(c + seed * 90.);
    for (int k = 0; k < 4; k++) {
        float n = hash21(c * 3.1 + float(k) * 7.7 + seed * 40.), x = (float(k) - 1.5) * .16 + (n - .5) * .05, lean = (hash21(c + float(k) * 3.3) - .5) * .09;
        best = max(best, markStroke(q, vec2(x - lean, -.33 - .08 * n), vec2(x + lean, .30 + .10 * h), .030 + .012 * n) * (.65 + .35 * n));
    }
    return max(best, markStroke(q, vec2(-.36, .22 + .1 * h), vec2(.36, -.20 - .1 * h), .034));
}
// The pen's height along a line: small loops, now and then a long letter.
float markPen(float t, float w, float n, float row) {
    float tall = pow(noise2(vec2(t * 2.3 + 7., row * 3. + n)), 4.) * 2.6;
    return .115 * sin(t * w + 1.5 * sin(t * w * .31 + n * 20.)) * (.65 + .7 * noise2(vec2(t * 2.7, row * 5.))) + tall * .30 * sin(t * w * .5 + n * 9.);
}
// Lines that nobody can read from here. Every line is as long as it happens to be, and differs a little in its hand.
float markWords(vec2 p, float wide, float seed, float lines, float pen, float least) {
    float at = (p.y * .5 + .5) * lines, row = floor(at), v = fract(at) - .5, n = hash21(vec2(row + 2., seed * 70.)); if (row < 0. || row >= lines) return 0.;
    float x = (p.x + 1.) * wide * lines * .5 - v * (.55 * n - .15), full = wide * lines, w = 13. + 7. * fract(n * 13.7);
    if (x < .12 || x > full * mix(least, .97, fract(n * 7.3))) return 0.;
    float gap = smoothstep(.10, .20, abs(fract(x * (.42 + .16 * fract(n * 3.1)) + n * 5.) - .5) * 2.4), y = markPen(x, w, n, row), slope = (markPen(x + .01, w, n, row) - y) / .01;
    return gap * smoothstep(pen, pen * .3, abs(v - y) / sqrt(1. + slope * slope));
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 at = cameraPosition() - i.view * sceneDistance(i.screen), up = i.normal, ahead = i.color.xyz, side = cross(up, ahead);
    vec3 fx = dFdx(at), fy = dFdy(at); float scale = 1. / max(i.color.w, 1e-3), wide = max(i.instance.w, .05);
    vec3 d = at - i.data.xyz; vec2 p = vec2(dot(d, side) * scale / wide, dot(d, ahead) * scale); float h = dot(d, up) / max(i.data.w, 1e-3);
    int kind = int(floor(i.instance.x)); float seed = fract(i.instance.x), age = max(i.time - i.instance.z, 0.);
    vec3 flat_ = cross(fx, fy); float slope = length(flat_) > 0. ? abs(dot(flat_ / length(flat_), up)) : 1.;
    float soaked = step(1.5, i.instance.y), cover = (i.instance.y - soaked) * smoothstep(1., .55, abs(h)) * smoothstep(.25, .6, slope) * step(max(abs(p.x), abs(p.y)), 1.);
    s.metallic = 0.; s.emissive = vec3(0.); s.occlusion = 1.; s.normal = up; s.alpha = 0.;
    if (cover <= .002) return;
    if (kind == 0) {
        float grown = 1. - .75 * exp(-age * 5.), t = markBlood(p, seed, grown), e = .035;
        vec2 g = vec2(markBlood(p + vec2(e, 0.), seed, grown), markBlood(p + vec2(0., e), seed, grown)) - t;
        s.baseColor = mix(vec3(.44, .016, .012), vec3(.150, .0055, .0045), smoothstep(.15, .8, t));
        s.roughness = mix(.32, .50, 1. - exp(-age * .03));
        s.normal = normalize(up - (side * g.x + ahead * g.y) * 1.1 * (1. - soaked));
        s.alpha = cover * smoothstep(.04, .30, t) * .96;
        // Snow drinks it: matt, dark in the middle and pink where it runs out.
        if (soaked > 0.) { s.baseColor = mix(vec3(.66, .19, .18), vec3(.140, .0050, .0045), smoothstep(.10, .62, t)); s.roughness = .92; s.alpha = cover * smoothstep(.0, .34, t) * .97; }
    } else if (kind <= 3) {
        // A print presses down what is there, snow or wet stone, so it only shades the picture behind it.
        float t = markHeight(kind, p, seed), e = .06;
        vec2 g = vec2(markHeight(kind, p + vec2(e, 0.), seed), markHeight(kind, p + vec2(0., e), seed)) - t;
        float relief = clamp(-1.7 * dot(side * g.x / wide + ahead * g.y, sun.xyz), -.35, .30);
        s.baseColor = vec3(0.); s.roughness = 1.; s.occlusion = 0.; s.alpha = cover * smoothstep(.03, .22, abs(t));
        s.emissive = sceneColor(i.screen) * vec3(.94, .97, 1.) * clamp(1. + .46 * min(t, 0.) + .10 * max(t, 0.) + relief, .3, 1.35);
    } else if (kind == 4) {
        // Ash where a vampire burned away, with a few coals that still glow.
        float r = length(p), cloud = noise2(p * 3.5 + seed * 40.) * .6 + noise2(p * 11. + seed * 7.) * .4, t = smoothstep(.95, .25, r + (cloud - .5) * .9);
        s.baseColor = mix(vec3(.012, .011, .011), vec3(.17, .165, .16), smoothstep(.45, .75, noise2(p * 22. + seed)) * .6); s.roughness = .95;
        float coal = smoothstep(.80, .90, noise2(p * 31. + seed * 90.)) * t * t * exp(-age * .45) * (.7 + .3 * sin(i.time * 5. + p.x * 20.));
        s.emissive = vec3(5., .95, .10) * coal; s.alpha = cover * t * .93;
    } else if (kind > 5) {
        float t, worn = noise2(p * vec2(wide, 1.) * 34. + seed * 50.);
        if (kind == 6) t = markDays(p, wide, seed) * (.55 + .45 * worn);
        else if (kind == 7) t = markWords(p, wide, seed, 3., .060, .70) * smoothstep(.16, .55, worn);
        else if (kind == 8) t = markWords(p, wide, seed, 6., .055, .45);
        else if (kind == 9) { t = markWords(p, wide, seed, 12., .062, .50); vec2 q = vec2(p.x * wide, p.y); t = max(t, markStroke(q, vec2(-.98 * wide, .940), vec2(.72 * wide, .895), .017)); }
        else t = markWords(p, wide, seed, 3., .080, .75);
        s.baseColor = kind == 7 ? vec3(.62, .60, .55) : kind == 6 ? vec3(.40, .39, .37) : kind == 10 ? vec3(.03) : vec3(.030, .016, .010);
        s.roughness = kind == 8 || kind == 9 ? .6 : .95; s.alpha = cover * t * .92;
    } else {
        // A scar in stone: a pale chipped middle and cracks that run out of it.
        float r = length(p), turn = atan(p.x, p.y), chip = smoothstep(.34, .22, r * (1. + .7 * (noise2(p * 8. + seed * 30.) - .5)));
        float arm = turn * 1.114 + (noise2(vec2(r * 4., seed * 60.)) - .5) * 1.1 + seed * 7., crack = smoothstep(.10 * (1. - r) + .012, 0., abs(fract(arm) - .5) * r) * smoothstep(1., .5, r);
        s.baseColor = mix(vec3(.025), vec3(.30, .29, .28), chip) ; s.roughness = .95; s.occlusion = 1. - .5 * crack;
        s.normal = normalize(up + (side * p.x + ahead * p.y) * chip * -.9); s.alpha = cover * max(chip * .85, crack * .9);
    }
}
