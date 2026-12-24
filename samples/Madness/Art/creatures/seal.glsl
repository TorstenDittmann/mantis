// A Weddell seal. The vertex color is where the point lies on the resting body in metres (nose at z = -1.33), and what it is:
//   0 fur, 1 a flipper, 2 a claw, 3 the eye (x, y, z on a ball of one), 4 a whisker. instance: x blood, y how far the lids are closed, z wet, w its own number.
float spots(vec2 p, float size, float full) {
    // Rings and drops of light hair, longer along the body than across, some grown together.
    vec2 q = p / vec2(size * 1.7, size) + 1.3 * vec2(noise2(p * 4.), noise2(p * 4. + 7.)); vec2 cell = floor(q), f = fract(q); float d = 9.; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)), c = cell + o; float big = hash21(c + 3.); if (big > full) continue; vec2 at = o + .2 + .6 * vec2(hash21(c), hash21(c + 11.)); d = min(d, length(f - at) - .16 - .26 * big / full); }
    return smoothstep(.10, -.08, d + .22 * (noise2(p * 60.) - .5));
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float kind = floor(i.color.w + .5); vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float own = i.instance.w, wet = i.instance.z, side = abs(p.x);
    s.alpha = 1.; s.metallic = 0.; s.occlusion = 1.; s.scatter = vec3(0.); s.emissive = vec3(0.);
    if (kind == 3.) {
        // Nearly all of it is pupil, wet and black. The lid comes from above and from below.
        float lid = smoothstep(-.02, .04, abs(p.y + .15) - (1. - i.instance.y) * .92 + .02); vec3 skin = vec3(.045, .040, .038); s.baseColor = mix(vec3(.006, .004, .003), skin, lid); s.roughness = mix(.035, .42, lid); s.normal = n; return;
    }
    if (kind == 4.) { s.baseColor = vec3(.42, .38, .30); s.roughness = .4; s.normal = n; return; }
    if (kind == 2.) { s.baseColor = vec3(.030, .026, .022); s.roughness = .3; s.normal = n; return; }
    // Hair lies backward, an inch long, in locks that are wet at the root. Along z it changes slowly, across the body quickly.
    vec2 flat_ = vec2(p.z, atan(p.x, p.y - mix(.22, .085, smoothstep(.35, 1.12, p.z))) * .34); if (kind == 1.) flat_ = vec2(p.y * 2., p.z * .4 + p.x); float strand = noise2(vec2(p.z * 26. + 3. * noise2(flat_ * 30.), flat_.y * 620.)), lock = noise2(vec2(p.z * 13., flat_.y * 95. + 2. * noise2(flat_ * 11.))), broad = noise2(flat_ * 3.4 + own * 30.), fine = noise2(flat_ * 210.);
    float belly = smoothstep(.30, .10, p.y + .07 * (noise2(flat_ * 9. + own * 7.) - .5)) * smoothstep(-1.30, -1.15, p.z), face = smoothstep(-1.02, -1.16, p.z);
    vec3 dark = mix(vec3(.060, .058, .058), vec3(.115, .105, .095), broad), light = mix(vec3(.30, .275, .235), vec3(.44, .41, .35), broad); vec3 back = mix(dark, light * .62, spots(flat_ + own * 5., .042, .42) * (1. - .7 * face)); vec3 under = mix(light, dark * 1.3, spots(flat_ * 1.1 + own * 9., .055, .42) * .85); vec3 c = mix(back, under, belly);
    // Around the mouth it is pale, above the eyes there are two pale crescents, and the edge of the lids is black.
    vec3 q = vec3(side, p.yz); float muzzle = smoothstep(.075, .035, length((q - vec3(.030, .285, -1.31)) * vec3(1., 1., .9))); c = mix(c, light * .95, muzzle * .75); c = mix(c, light, smoothstep(.016, .006, abs(length(q - vec3(.070, .365, -1.205)) - .042)) * smoothstep(.375, .395, p.y) * .55); float rim = smoothstep(.034, .023, length(q - vec3(.086, .358, -1.212))); c = mix(c, vec3(.018), rim * .85);
    // A wet nose with two slits that shut like a valve, the line of the mouth, and dots from which the whiskers grow.
    float nose = smoothstep(.030, .020, length((q - vec3(0., .328, -1.332)) * vec3(.75, 1., .6))), slit = smoothstep(.0045, .0015, abs(side - .011 - .45 * (p.y - .322))) * smoothstep(.017, .011, abs(p.y - .326)) * step(p.z, -1.29); float mouth = smoothstep(.0050, .0012, abs(p.y - .252 + .05 * smoothstep(0., .05, side) - .16 * max(0., p.z + 1.27) + .10 * smoothstep(-1.25, -1.20, p.z) * 0.)) * smoothstep(-1.195, -1.21, p.z); float split = smoothstep(.0035, .001, side) * smoothstep(.245, .255, p.y) * smoothstep(.315, .305, p.y) * step(p.z, -1.28);
    c = mix(c, vec3(.022, .020, .020), nose * .9); c = mix(c, vec3(.006), max(max(slit, mouth), split * .8)); vec2 dot_ = fract(vec2(p.z * 90., p.y * 90. + .5 * floor(p.z * 90.))) - .5; c *= 1. - .6 * muzzle * smoothstep(.22, .12, length(dot_)) * step(side, .06) * step(.02, side);
    float rough = .46; if (kind == 1.) { c = mix(vec3(.045, .042, .042), vec3(.10, .092, .085), broad) * (.8 + .4 * lock); rough = .40; }
    // Old scars from the ice holes and from other males.
    for (int k = 0; k < 6; k++) { float h = hash21(vec2(float(k), own * 13.)), g = hash21(vec2(float(k) + 5., own * 29.)); vec2 a = vec2(mix(-.9, .8, h), mix(-.35, .35, g)), w = vec2(.10 + .1 * g, .07 * (h - .5)); vec2 d = flat_ - a; float t = clamp(dot(d, w) / dot(w, w), 0., 1.); c = mix(c, light * 1.1, smoothstep(.0035, .001, length(d - w * t) + .002 * fine) * .7); }
    c *= .70 + .38 * strand + .22 * lock; c *= mix(1., .55, wet * (.5 + .5 * broad)); rough = mix(rough, .24, wet * .6 + .2 * nose);
    // Snow sticks to it from below and lies in the folds.
    float snow = smoothstep(.78, 1.05, noise2(p.zx * 31. + p.y * 23. + own * 3.) * .55 + .35 * fine + .45 * smoothstep(.13, .01, p.y)) * (1. - face) * step(kind, .5) * .8; c = mix(c, vec3(.80, .83, .86), snow); rough = mix(rough, .7, snow);
    float shot = i.instance.x, wound = shot * smoothstep(.34, .02, length((p - vec3(.24, .36, -.42)) * vec3(1., .55, 1.3)) + .16 * (lock - .5) + .10 * (broad - .5)) ; c = mix(c, vec3(.16, .006, .004), smoothstep(.25, .5, wound)); rough = mix(rough, .16, smoothstep(.25, .5, wound));
    vec3 across = normalize(cross(n, vec3(0., 0., 1.)) + 1e-4); n = normalize(n + across * (strand - .5) * .38 + across * (lock - .5) * .30 + vec3(0., 0., 1.) * (fine - .5) * .10);
    s.baseColor = c; s.roughness = rough; s.normal = n; s.occlusion = mix(.55, 1., smoothstep(0., .14, p.y)) * mix(1., .4, max(mouth, slit)); s.scatter = vec3(.03, .02, .015);
}
