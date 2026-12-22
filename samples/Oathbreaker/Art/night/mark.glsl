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
    } else {
        // A scar in stone: a pale chipped middle and cracks that run out of it.
        float r = length(p), turn = atan(p.x, p.y), chip = smoothstep(.34, .22, r * (1. + .7 * (noise2(p * 8. + seed * 30.) - .5)));
        float arm = turn * 1.114 + (noise2(vec2(r * 4., seed * 60.)) - .5) * 1.1 + seed * 7., crack = smoothstep(.10 * (1. - r) + .012, 0., abs(fract(arm) - .5) * r) * smoothstep(1., .5, r);
        s.baseColor = mix(vec3(.025), vec3(.30, .29, .28), chip) ; s.roughness = .95; s.occlusion = 1. - .5 * crack;
        s.normal = normalize(up + (side * p.x + ahead * p.y) * chip * -.9); s.alpha = cover * max(chip * .85, crack * .9);
    }
}
