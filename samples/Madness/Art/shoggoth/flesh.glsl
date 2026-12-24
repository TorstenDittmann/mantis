// The shoggoth's skin: black, wet and iridescent. Every bubble is a clear blister, and some of them are eyes for a while.
//+ foam.glsl
float speck(vec3 p) { vec3 c = floor(p), f = fract(p) - .5; vec3 h = hash33(mod(c, 289.)); return smoothstep(.34, .10, length(f - (h - .5) * .5)) * step(.45, h.x); }
// Light that a thin film sends back, by its thickness in half waves.
vec3 film(float t) { return .5 + .5 * cos(6.2832 * (t * vec3(1., 1.22, 1.48) + vec3(0., .02, .08))); }
void surface(inout Surface s, SurfaceInput i) {
    float front = i.data.x < .5 ? 1. - smoothstep(.95, 1.7, i.uv.x) : 0., high = i.color.w; vec3 q = i.position, n = normalize(i.normal);
    Foam f = foam(q, n, high, i.color.xyz, i.data.z, front, i.data.w, slip.xyz, i.time, false);
    vec3 skin = normalize(f.way), view = i.view; float facing = max(dot(skin, view), 0.), rim = 1. - facing;
    // Folds between the bubbles are dark. The top of a bubble is bare to the light.
    float inside = clamp(f.best / max(.035 * i.data.w, .01) * .5 + .75, 0., 1.), top = clamp(dot(skin, n) * .5 + .5, 0., 1.), open = mix(.12, 1., top * top) * mix(.35, 1., inside);
    // Small blisters and slime over everything.
    vec3 fine = q * 34. / i.data.w; vec3 h = hash33(floor(fine)); vec3 wet = vec3(noise2(q.xy * 21. + q.z * 9.), noise2(q.yz * 23. - q.x * 7.), noise2(q.zx * 22. + i.time * .6)) - .5;
    vec3 pore = vec3(noise2(q.xy * 71. - q.z * 33.), noise2(q.yz * 67. + q.x * 29.), noise2(q.zx * 73.)) - .5; vec3 bump = normalize(skin + wet * .26 + pore * .13);
    vec3 dir = f.radius > 0. ? normalize(q - f.centre) : n; float r = max(f.radius, .001);
    // Into the bubble: the ray bends at the skin, passes what swims inside and meets the far side.
    vec3 into = refract(-view, bump, 1. / 1.35); float through = 2. * r * max(-dot(into, dir), 0.); vec3 far = q + into * through;
    float murk = exp(-through * 9. / i.data.w), grain = speck(far * 30. / i.data.w) * .6 + speck((q + into * through * .45) * 41. / i.data.w + 7.);
    float pulse = .5 + .5 * sin(i.time * 1.3 + f.id.x * 30. + dot(f.centre, vec3(.8, .5, .7)) * 2.);
    vec3 green = mix(vec3(.10, .55, .16), vec3(.42, .62, .10), f.id.y);
    vec3 glow = green * (murk * .05 + grain * .05 * (.3 + .7 * pulse) + rim * rim * .016) * inside * look.y;
    // What burns inside it shows between the bubbles.
    glow += green * .045 * look.y * (1. - top) * (.4 + .6 * pulse) * (1. - .7 * inside);
    // Waves of light run over it from the middle outward. They give the black its shape from far away.
    float wave = noise2(q.xy * .55 + vec2(0., i.time * .5)) * .6 + noise2(q.zy * .9 - i.time * .35) * .4; wave = smoothstep(.42, .75, wave);
    glow += green * look.y * (.010 + .075 * wave * wave) * (.35 + .65 * inside) * (.4 + .6 * facing);
    vec3 tint = film(.55 + rim * 1.5 + noise2(q.xy * 2.1 + q.z) * .9 + f.id.z * .8);
    // Black that is wet: a dark body under a film of slime, in which every lamp breaks into colours.
    vec3 jelly = mix(vec3(.105, .125, .090), vec3(.235, .185, .125), noise2(q.xz * 3.1 + q.y * 2.3));
    s.baseColor = mix(jelly, tint * vec3(.30, .34, .36), .22 + .6 * rim); s.metallic = .12 + .45 * rim; s.roughness = mix(.16, .42, noise2(q.xz * 6. + q.y * 5.)); s.specular = 1.;
    s.occlusion = open; s.baseColor *= mix(.35, 1., open); s.normal = bump;
    // An eye. It opens, looks for you, and is gone.
    float eye = step(f.id.y, look.x) * step(.055 * i.data.w, r) * step(.0, f.best + .03), wake = smoothstep(.30, .55, f.age) * smoothstep(-.35, .1, dot(f.centre - (q - n * high), n) / r + .3);
    if (eye * wake > .01) {
        vec3 to = normalize(gaze.xyz - f.centre), stray = (hash33(floor(vec3(i.time * (.7 + f.id.x) + f.id.z * 9., f.id.xy * 60.))) - .5); to = normalize(to + stray * (1. - gaze.w) * 1.6 + stray * .10);
        // The lids are part of the skin and draw back.
        float off = acos(clamp(dot(dir, normalize(to + n * .35)), -1., 1.)), lid = wake * mix(.45, 1.05, fract(f.id.z * 5.1)), bare; lid *= 1. - .7 * look.z * (1. - look.w) * smoothstep(.15, .6, fract(f.id.x * 17.)); lid = mix(lid, 1.25, look.w); bare = (1. - smoothstep(lid - .10, lid, off)) * smoothstep(.02, .2, lid);
        // The ball behind the clear skin.
        float br = r * .80; vec3 o = q - f.centre; float b = dot(o, into), c = dot(o, o) - br * br, d = b * b - c; vec3 e = d > 0. ? normalize(o + into * (-b - sqrt(d))) : dir;
        float a = acos(clamp(dot(e, to), -1., 1.)); vec3 u = normalize(cross(to, vec3(.12, 1., .07))), w = cross(u, to); vec2 on = vec2(dot(e, u), dot(e, w)); float angle = atan(on.y, on.x);
        float wide = mix(.34, .74, fract(f.id.x * 5.3)), kind = fract(f.id.z * 7.), size = mix(.10, .30, fract(f.id.z * 3.7)) * (1. - .35 * gaze.w), pupil = kind < .45 ? length(on) : kind < .8 ? length(on * vec2(2.6, .8)) : length(on) * (1. - .35 * cos(angle * 5.));
        float fibre = noise2(vec2(angle * 9.5, a * 5. + f.id.x * 9.)) * .6 + noise2(vec2(angle * 25., a * 14.)) * .4, iris = 1. - smoothstep(wide - .06, wide, a);
        vec3 ball = mix(vec3(.030, .042, .020), vec3(.10, .035, .02), smoothstep(.62, .8, noise2(vec2(angle * 6., a * 7.)))) * (1.2 - .5 * a);
        vec3 warm = mix(vec3(.75, .85, .28), vec3(.62, .30, .06), step(.72, fract(f.id.y * 9.1 + f.id.x * 3.))); vec3 bright = mix(green * .7, warm, smoothstep(wide, size, a)) * (.12 + 1.1 * fibre * fibre) * mix(.35, 1.2, fract(f.id.x * 11.)) * smoothstep(wide + .02, wide - .16, a);
        float hole = smoothstep(size - .015, size + .03, pupil); vec3 light = bright * hole * iris;
        glow = mix(glow, light * .55 * look.y * wake + ball * .02, bare); s.baseColor = mix(s.baseColor, mix(ball, bright * .3 * hole, iris), bare); s.metallic = mix(s.metallic, 0., bare); s.roughness = mix(s.roughness, .05, bare); s.normal = mix(s.normal, dir, bare); s.occlusion = mix(s.occlusion, 1., bare * .7);
        float white = smoothstep(.5, 1., look.w); glow += bare * (look.w * (light * 4. + ball * .6) + white * vec3(.9, 1., .55) * (.25 + 1.6 * iris * hole));
        // A bright, wet edge where the lid ends.
        glow += green * .05 * look.y * smoothstep(.09, 0., abs(off - lid)) * wake;
    }
    s.emissive = glow * mix(.3, 1., open) * (1. + look.z * .8);
}
