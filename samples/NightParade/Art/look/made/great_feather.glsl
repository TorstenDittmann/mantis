// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The feathers of the abbot. Vertex color: x which torn edge, and across the feather by its fraction, y how open to the light, z how far out along it, w 1 long, 2 short, 3 skin, and by its fraction how old it is. The coordinates are metres: across from the quill, and along it.
float barbs(vec2 p, float many) { return soften(vec2(p.y * many, p.x * many * .045)); }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w), age = fract(i.color.w), along = clamp(i.color.z, 0., 1.), open = clamp(i.color.y, 0., 1.), edge = abs(fract(i.color.x) - .5) / .45; vec2 uv = i.uv; float pixel = length(dFdx(uv)) + length(dFdy(uv)), near = 1. - smoothstep(.0008, .0040, pixel), close = 1. - smoothstep(.0003, .0011, pixel);
    vec3 n = normalize(i.normal); bool under = dot(n, i.view) < 0.; if (under) n = -n; float toward = clamp(dot(n, i.view), 0., 1.); s.translucency = vec3(0.); s.metallic = 0.; vec3 c; float rough = .42; vec2 slope = vec2(0.);
    if (kind > 2.5) { c = vec3(.030, .026, .027) * (.7 + .6 * soften(uv * 90.)); rough = .7; }
    else {
        // Barbs leave the quill at an angle and lie side by side. They hold together in strands, and each strand takes the light a little differently.
        float slant = kind < 1.5 ? 1.15 : .95; vec2 p = vec2(uv.x, uv.y - abs(uv.x) * slant); float strand = barbs(p + age * 7., 95.), hair = barbs(p + age * 3., 620.), wide = soften(vec2(p.y * 21. + age * 40., p.x * 3.));
        float white = smoothstep(.93, .94, age); vec3 black = mix(vec3(.0065, .0065, .0085), vec3(.016, .0145, .017), strand * .6 + .4 * wide);
        // What the sun has done to old ones: brown at the ends and on the edges.
        float worn = smoothstep(.45, 1.15, age * .75 + .45 * smoothstep(.55, 1., along) + .38 * smoothstep(.55, 1., edge) * (.4 + .6 * wide) - .15); black = mix(black, mix(vec3(.050, .031, .019), vec3(.115, .076, .046), strand), worn * .75 * (1. - .6 * white));
        c = mix(black, mix(vec3(.070, .066, .062), vec3(.155, .148, .138), strand), white); c *= .72 + .50 * hair * near + .28 * (1. - near);
        // Barred with a shadow of itself, seen only from the side, as on every big black bird.
        c *= 1. - .16 * smoothstep(.45, .75, soften(vec2(p.y * 46., 2.))) * (kind < 1.5 ? 1. : 0.);
        // The colours of oil: violet where one looks straight at it, then blue, then green.
        float film = toward + .25 * (wide - .5) + .12 * (strand - .5); vec3 oil = mix(vec3(.05, .30, .21), mix(vec3(.05, .15, .42), vec3(.24, .08, .36), smoothstep(.55, .95, film)), smoothstep(.15, .60, film)); float shines = (under ? .20 : .95) * (1. - .85 * worn) * (1. - white) * smoothstep(.0, .35, open); c += oil * .040 * shines; s.metallic = .45 * shines; rough = mix(.36, .60, worn) + .10 * (strand - .5) + (under ? .22 : 0.) + (kind > 1.5 ? .12 : 0.); s.specular = under ? .25 : .5;
        slope = vec2((strand - .5) * .75 + (wide - .5) * .35, (strand - .5) * -.55) * near + (hair - .5) * .5 * close; slope.x *= sign(uv.x);
        // The quill: pale horn at the root, black toward the end.
        float r = (kind < 1.5 ? .0042 : .0017) * (1. - .80 * along), quill = (1. - smoothstep(r * .8, r * 1.1 + pixel * .5, abs(uv.x))) * (1. - white * step(1.5, kind)); vec3 horn = mix(vec3(.16, .125, .090), vec3(.020, .017, .016), smoothstep(.05, .45, along)); if (under) horn = mix(horn, vec3(.20, .165, .125), .6 * (1. - along)); c = mix(c, horn, quill); rough = mix(rough, .30, quill); s.metallic *= 1. - quill * (1. - white); slope = mix(slope, vec2(clamp(uv.x / r, -1., 1.) * .8, 0.), quill * near);
        if (under) c = mix(c, vec3(dot(c, vec3(.4))) * 1.25 + .004, .5);
        s.translucency = c * (.5 + 1.2 * worn) * smoothstep(.2, .8, along) * (1. - quill) * (kind < 1.5 ? 1. : .25);
    }
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y) * .55); s.baseColor = c * mix(.35, 1., open); s.roughness = clamp(rough, .15, 1.); s.occlusion = mix(.25, 1., open); s.snow = 0.; s.alpha = 1.;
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
