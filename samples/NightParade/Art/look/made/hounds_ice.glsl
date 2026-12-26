// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The ice of a small lake: black where the wind has swept it, with white cracks that go down into it, strings of bubbles that froze on their way up, and snow lying in tongues.
//   color R how far it is to the shore. UV: metres from the middle.
//   instance: x y where it opens, z how far it has come from 0 to 1, w 1 when it is open
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
vec2 cell(vec2 p) { return vec2(hash21(p + 1.7), hash21(p + 9.2)); }
// How far it is to the border between two plates.
float seam(vec2 p) {
    vec2 o = floor(p), f = p - o, near = vec2(0.); float best = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; float l = dot(d, d); if (l < best) { best = l; near = d; } }
    float far = 9.; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; if (dot(d - near, d - near) > 1e-4) far = min(far, dot(.5 * (d + near), normalize(d - near))); } return far;
}
// Which plate a point belongs to.
vec2 plate(vec2 p) { vec2 o = floor(p), f = p - o, near = o; float best = 9.; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; float l = dot(d, d); if (l < best) { best = l; near = o + k; } } return near; }
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; vec3 v = i.view; float away = distance(i.position, cameraPosition()), fine = 1. - smoothstep(5., 18., away); vec2 under = -v.xz / max(v.y, .25);
    vec3 n = vec3(0., 1., 0.); vec2 bend = p + .55 * vec2(soften(p * 1.3), soften(p * 1.3 + 9.)) + .10 * vec2(soften(p * 7.), soften(p * 7. + 5.));
    // Old cracks, white sheets that lean into the depth.
    float old = seam(bend * .23), leans = seam((bend + under * .05) * .23), w = max(fwidth(old) * .7, .0016), line = smoothstep(w * 2.2, 0., old) + .35 * smoothstep(.022, 0., leans) * fine; float hair = smoothstep(max(fwidth(old) * 2., .006), 0., seam(bend * .9 + 3.)) * step(.55, soften(p * .5 + 20.)) * .45 * fine;
    // Bubbles, one above the other.
    float air = 0.; for (int k = 1; k < 4; k++) { vec2 q = (p + under * .035 * float(k)) * 5.5, o = floor(q); vec2 c = cell(o); float r = .10 + .22 * hash21(o + 4.4); if (hash21(o + 13.) > .80 && soften(o * .17) > .5) air += smoothstep(r, r * .75, distance(q - o, .3 + .4 * c)) * (.55 - .13 * float(k)); }
    float edge = smoothstep(.35, .02, i.color.r), milk = cloud(p * .7 + 11.); vec3 deep = mix(vec3(.010, .020, .026), vec3(.05, .085, .10), .35 * milk + .5 * edge);
    float white = clamp(line * .8 + hair + air * fine, 0., 1.); vec3 c = mix(deep, vec3(.52, .62, .68), white); float rough = mix(.07 + .10 * milk, .35, white);
    // Where the wind has left it. It lies in long tongues, and all along the shore.
    float drift = cloud(vec2(p.x * .22 + p.y * .10, p.y * .55 - p.x * .16) + 4.), grain = fine * (.075 * (soften(p * 21.) - .5) + .11 * (1. - smoothstep(2., 8., away)) * (soften(p * 83.) - .5)), snow = smoothstep(mix(.47, .505, fine), mix(.60, .565, fine), drift + .45 * edge + .05 * soften(p * 9.) + grain);

    // It opens: first lines that run out from under the feet, then rings, then water with plates in it.
    vec2 d = p - i.instance.xy; float r = length(d), come = i.instance.z, open = i.instance.w, a = atan(d.y, d.x);
    if (come > .10) {
        float reach = mix(.5, 5.2, smoothstep(.10, 1., come)), rays = 9., wob = a + .30 * (soften(vec2(r * 2.1, floor((a + 3.1416) / 6.2832 * rays) * 3.7)) - .5) + .05 * (soften(d * 9.) - .5), g = abs(fract((wob + 3.1416) / 6.2832 * rays) - .5) / rays * 6.2832 * r;
        float own = hash21(vec2(floor((wob + 3.1416) / 6.2832 * rays), 3.)), ray = smoothstep(max(.012, fwidth(r) * 1.2), 0., g) * smoothstep(reach * (.45 + .55 * own), reach * (.45 + .55 * own) * .8, r);
        float ring = 0.; if (come > .5) for (int k = 1; k < 4; k++) { vec2 to = d / max(r, .01); float m = float(k), bent = .55 * m + .50 * m * .5 * (soften(to * 1.9 + m * 5.) - .5) + .10 * (soften(to * 7. + m * 3.) - .5) + .03 * (soften(d * 14.) - .5); ring = max(ring, smoothstep(max(.012, fwidth(r)), 0., abs(r - bent)) * smoothstep(.36, .46, soften(to * 2.3 + m * 9.)) * smoothstep(.45 + .13 * m, .55 + .13 * m, come)); }
        float fresh = max(ray, ring); c = mix(c, vec3(.74, .82, .87), fresh); rough = mix(rough, .4, fresh); snow *= 1. - .85 * fresh; snow *= smoothstep(0., .5, r / 1.2 + 1. - come);
    }
    if (open > .5) {
        float hole = r - 1.05 - .28 * (soften(d / max(r, .01) * 1.4 + 6.) - .5) - .14 * (soften(d * 6.) - .5), in_ = smoothstep(.015, -.015, hole), rim = smoothstep(.09, .0, abs(hole + .02));
        vec2 q = d + .05 * vec2(sin(i.time * .7), cos(i.time * .6)); float plates = seam(q * 1.5 + 2.), floe = smoothstep(.10, .14, plates) * step(.52, hash21(plate(q * 1.5 + 2.) + 3.1)) * (.75 + .5 * soften(q * 6.));
        vec2 wave = vec2(soften(q * 5. + i.time * .8) - .5, soften(q * 5. - i.time * .7 + 8.) - .5); vec3 water = mix(vec3(.003, .006, .008), vec3(.20, .28, .32), floe);
        c = mix(c, water, in_); rough = mix(rough, mix(.03, .25, floe), in_); n = normalize(mix(n, vec3(wave.x * .35 * (1. - floe), 1., wave.y * .35 * (1. - floe)), in_)); snow *= 1. - max(in_, smoothstep(.55, .10, hole)); c = mix(c, vec3(.66, .75, .80), rim * .7);
    }
    n = normalize(n + vec3(soften(p * 2.) - .5, 0., soften(p * 2. + 6.) - .5) * .035); s.baseColor = c; s.roughness = rough; s.metallic = 0.; s.normal = n; s.alpha = 1.; s.occlusion = 1.; s.specular = 1.; s.snow = snow; s.puddles = 0.;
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
