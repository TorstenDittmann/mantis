// The ice of a small lake: black where the wind has swept it, with a few broad white cracks, and snow lying in tongues.
//   color R how far it is to the shore. UV: metres from the middle.
//+ ../island/white.glsl
//= HAND vec4(1.6, 4., .45, .06) HOLD .12
//   instance: x y where it opens, z how far it has come from 0 to 1, w 1 when it is open
vec2 cell(vec2 p) { return vec2(hash21(p + 1.7), hash21(p + 9.2)); }
// How far it is to the border between two plates.
float seam(vec2 p) {
    vec2 o = floor(p), f = p - o, near = vec2(0.); float best = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; float l = dot(d, d); if (l < best) { best = l; near = d; } }
    float far = 9.; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; if (dot(d - near, d - near) > 1e-4) far = min(far, dot(.5 * (d + near), normalize(d - near))); } return far;
}
// Which plate a point belongs to.
vec2 plate(vec2 p) { vec2 o = floor(p), f = p - o, near = o; float best = 9.; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; float l = dot(d, d); if (l < best) { best = l; near = o + k; } } return near; }
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    // Old cracks, broad in one place and lost in the next.
    float torn = noise2(p * .5 + 20.), old = seam((p + .7 * vec2(noise2(p * 1.1), noise2(p * 1.1 + 9.))) * .23), w = max(fwidth(old) * .7, .0016), line = smoothstep(w * 2.2 + .016 * torn * torn, 0., old) * smoothstep(.12, .45, torn);
    float edge = smoothstep(.35, .02, i.color.r), milk = noise2(p * .7 + 11.); 
    // Three tones of slate in broad patches: night blue where it is clear, and lighter where it has frozen twice.
    float tone = .62 * noise2(p * .115 + 31.) + .28 * noise2(p * vec2(.31, .47) + 5.) + .10 * milk + .22 * edge; vec3 deep = mix(mix(vec3(.013, .024, .040), vec3(.040, .068, .098), smoothstep(.44, .47, tone)), vec3(.095, .140, .175), smoothstep(.58, .61, tone)) * (.85 + .3 * milk);
    float white = clamp(line * .8, 0., 1.); vec3 c = mix(deep, vec3(.52, .62, .68), white); float rough = mix(.07 + .10 * milk, .35, white);
    vec3 n = vec3(0., 1., 0.);
    // Where the wind has left it. It lies in long tongues, and all along the shore.
    float drift = .72 * noise2(vec2(p.x * .24 + p.y * .11, p.y * .60 - p.x * .17) + 4.) + .22 * noise2(p * .9 + 2.) + .06 * noise2(p * 3.1 + 7.), snow = smoothstep(.53, .57, drift + .45 * edge);

    // It opens: first lines that run out from under the feet, then rings, then water with plates in it.
    vec2 d = p - i.instance.xy; float r = length(d), come = i.instance.z, open = i.instance.w, a = atan(d.y, d.x);
    if (come > .10) {
        float reach = mix(.5, 5.2, smoothstep(.10, 1., come)), rays = 9., wob = a + .30 * (noise2(vec2(r * 2.1, floor((a + 3.1416) / 6.2832 * rays) * 3.7)) - .5) + .05 * (noise2(d * 9.) - .5), g = abs(fract((wob + 3.1416) / 6.2832 * rays) - .5) / rays * 6.2832 * r;
        float own = hash21(vec2(floor((wob + 3.1416) / 6.2832 * rays), 3.)), ray = smoothstep(max(.012, fwidth(r) * 1.2), 0., g) * smoothstep(reach * (.45 + .55 * own), reach * (.45 + .55 * own) * .8, r);
        float ring = 0.; if (come > .5) for (int k = 1; k < 4; k++) { vec2 to = d / max(r, .01); float m = float(k), bent = .55 * m + .50 * m * .5 * (noise2(to * 1.9 + m * 5.) - .5) + .10 * (noise2(to * 7. + m * 3.) - .5) + .03 * (noise2(d * 14.) - .5); ring = max(ring, smoothstep(max(.012, fwidth(r)), 0., abs(r - bent)) * smoothstep(.36, .46, noise2(to * 2.3 + m * 9.)) * smoothstep(.45 + .13 * m, .55 + .13 * m, come)); }
        float fresh = max(ray, ring); c = mix(c, vec3(.74, .82, .87), fresh); rough = mix(rough, .4, fresh); snow *= 1. - .85 * fresh; snow *= smoothstep(0., .5, r / 1.2 + 1. - come);
    }
    if (open > .5) {
        float hole = r - 1.05 - .28 * (noise2(d / max(r, .01) * 1.4 + 6.) - .5) - .14 * (noise2(d * 6.) - .5), in_ = smoothstep(.015, -.015, hole), rim = smoothstep(.09, .0, abs(hole + .02));
        vec2 q = d + .05 * vec2(sin(i.time * .7), cos(i.time * .6)); float plates = seam(q * 1.5 + 2.), floe = smoothstep(.10, .14, plates) * step(.52, hash21(plate(q * 1.5 + 2.) + 3.1)) * (.75 + .5 * noise2(q * 6.));
        vec2 wave = vec2(noise2(q * 5. + i.time * .8) - .5, noise2(q * 5. - i.time * .7 + 8.) - .5); vec3 water = mix(vec3(.003, .006, .008), vec3(.20, .28, .32), floe);
        c = mix(c, water, in_); rough = mix(rough, mix(.03, .25, floe), in_); n = normalize(mix(n, vec3(wave.x * .35 * (1. - floe), 1., wave.y * .35 * (1. - floe)), in_)); snow *= 1. - max(in_, smoothstep(.55, .10, hole)); c = mix(c, vec3(.66, .75, .80), rim * .7);
    }
    // The snow on it has the white of all other snow, and keeps the prints.
    vec3 track = snowTrack(i.position); snow *= smoothstep(.25, .75, night.y) * (1. - smoothstep(.75, 1., track.z)); c = mix(c, whiteOf(i.position) * (1. - .2 * track.z), snow); rough = mix(rough, .7, snow); n = normalize(n + snow * .10 * vec3(track.x, 0., track.y));
    s.baseColor = c; s.roughness = rough; s.metallic = 0.; s.normal = n; s.alpha = 1.; s.occlusion = 1.; s.specular = 1.; s.snow = 0.; s.puddles = 0.;
}
