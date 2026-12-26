// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// One window of old paper between the bars of a door, and what looks out of it. UV is metres from the middle of the window, x to the right and y up.
//   instance: x how far the eyes are open, y and z where they look from -1 to 1, w its number, plus 1000 torn, 2000 cut, 3000 pasted over
const vec2 HALF = vec2(.106, .117);
float number(float a, float b) { return fract(sin(a * 12.9898 + b * 78.233) * 43758.5453); }
void detailed(inout Surface s, SurfaceInput i) {
    float state = floor(i.instance.w / 1000. + .001), own = mod(i.instance.w, 1000.), open = clamp(i.instance.x, 0., 1.); vec2 p = i.uv, q = p + own * vec2(.217, .131); vec3 n = normalize(i.normal); s.alpha = 1.; s.metallic = 0.; s.occlusion = 1.;
    float fibre = .5 * soften(q * vec2(38., 90.)) + .3 * soften(q * vec2(170., 60.) + 4.) + .2 * soften(q * 420.), cloud = .6 * soften(q * 9.) + .4 * soften(q * 27. + 3.);
    vec2 edge = HALF - abs(p); float rim = min(edge.x, edge.y), dirt = smoothstep(.030, .0, rim + .012 * (cloud - .5)), tide = smoothstep(.035, .0, abs(soften(q * 6. + 9.) - .5)) * .5;
    float high = .35 * fibre + .55 * soften(q * 46.) + .7 * soften(q * vec2(14., 11.)), step_ = .0011; vec3 paper = mix(vec3(.36, .275, .165), vec3(.52, .435, .305), cloud * .65 + fibre * .35); paper = mix(paper, vec3(.17, .105, .050), dirt * .60 + tide * .45); float rough = .88;
    // Where it is torn a flap hangs down from the lower edge, and behind it is nothing.
    if (state > .5 && state < 2.5) {
        vec2 o = p - vec2((number(own, 3.) - .5) * .07, .02 + (number(own, 4.) - .5) * .05); float a = atan(o.y, o.x), rag = .022 * (soften(vec2(cos(a), sin(a)) * 2.6 + own) - .5) * 2. + .012 * (soften(q * vec2(60., 90.)) - .5) + .006 * (soften(q * 260.) - .5);
        float hole = state < 1.5 ? length(o * vec2(1., .85)) - .062 - rag : abs(p.x + p.y * .42 - .012 * sin(p.y * 40. + own)) - .021 - .5 * rag - .025 * soften(vec2(p.y * 24. + own, 1.)); if (hole < 0.) discard;
        float curl = smoothstep(.016, .0, hole); paper = mix(paper, vec3(.60, .52, .39), curl * .55); high += curl * 3.; open = 0.;
    }
    if (state > 2.5) {
        // New paper, still a little loose where the glue has dried, and under it something that does not lie flat.
        paper = mix(vec3(.66, .62, .53), vec3(.74, .70, .61), fibre); high = .25 * fibre + .5 * soften(q * vec2(9., 7.)) + .5 * smoothstep(.02, .0, rim); dirt = 0.;
    }
    vec3 c = paper; float pair = step(.42, number(own, 1.)), tilt = (number(own, 2.) - .5) * .30, size = mix(.92, 1.08, number(own, 5.)); vec3 wet = vec3(0.);
    for (int k = 0; k < 2; k++) {
        if (k == 1 && pair < .5) break; float side = pair < .5 ? 0. : k == 0 ? -1. : 1.; float wide = (pair < .5 ? .066 : .0385) * size; vec2 o = p - vec2(side * .049, (number(own, 6.) - .5) * .03); float t = tilt + side * -.10; o = mat2(cos(t), -sin(t), sin(t), cos(t)) * o;
        float x = o.x / wide, arch = max(0., 1. - x * x), up = wide * (.02 + .60 * open) * pow(arch, .75) - wide * .16 * (1. - open) * arch, low = -wide * (.36 * open) * pow(arch, .85) - wide * .16 * (1. - open) * arch; float above = o.y - up, below = low - o.y, out_ = max(above, below); float near = smoothstep(1.55, .9, abs(x));
        // The lids are paper as well: folds run round them, and the closest one lies in its own shadow.
        float d = max(out_, (abs(x) - 1.) * wide), fold = exp(-pow((above - wide * (.20 + .10 * open)) / (wide * .055), 2.)) * near * step(-.5 * wide, o.y) * smoothstep(1.3, .5, abs(x)), pouch = exp(-pow((below - wide * .24) / (wide * .06), 2.)) * smoothstep(1.1, .4, abs(x)), lash = exp(-max(0., d) / (wide * .055)) * near; float awake = mix(state > 2.5 ? .10 : .42, 1., smoothstep(0., .25, open));
        float swell = exp(-dot(o, o) / (wide * wide * 1.1)); high += swell * 9. * awake - (fold * 3.2 + pouch * 1.7) * awake; if (state < .5) { c = mix(c, c * vec3(.40, .30, .24), clamp(fold * .8 + pouch * .45, 0., 1.) * awake); c = mix(c, vec3(.045, .022, .012), lash * .85 * awake); float crow = smoothstep(.055, .0, abs(fract((o.y / wide + .6 * abs(x) * sign(o.y)) * 3.2) - .5) * .5) * smoothstep(1.0, 1.25, abs(x)) * smoothstep(1.75, 1.3, abs(x)); c *= 1. - .45 * crow * awake; high -= crow * 1.5 * awake; }
        if (out_ < 0. && abs(x) < 1. && open > .03 && state < .5) {
            // A ball that is wet and does not belong to anybody.
            vec2 look = clamp(i.instance.yz, -1., 1.) * vec2(.50, .30) * wide, e = o - look - vec2(0., wide * .05); float r = length(e) / (wide * .50), pupil = .40 - .10 * open + .02 * sin(i.time * 1.7 + own), a = atan(e.y, e.x); vec2 b = o / (wide * 1.12);
            float vein = smoothstep(.05, .0, abs(soften(vec2(a * 3. + own, length(o) / wide * 3.)) - .5)) * smoothstep(.45, 1.1, length(o * vec2(1., 1.5)) / wide); vec3 white = mix(vec3(.60, .545, .43), vec3(.50, .20, .12), vein * .55 + .30 * smoothstep(.6, 1., abs(x))); white *= .82 + .18 * fibre;
            float ray = .5 * soften(vec2(a * 9., r * 2.5 + own)) + .5 * soften(vec2(a * 26., r * 1.2)); vec3 iris = mix(vec3(.085, .036, .010), vec3(.42, .215, .055), ray * smoothstep(pupil, .85, r)); iris = mix(iris, vec3(.016, .008, .004), smoothstep(.80, 1., r)); iris = mix(iris, vec3(.0015), smoothstep(pupil + .05, pupil - .03, r));
            vec3 ball = mix(iris, white, smoothstep(.97, 1.06, r)); float inside = -out_, shade = smoothstep(0., wide * .30, up - o.y) * .75 + .25; shade *= smoothstep(-.02 * wide, wide * .10, inside) * .5 + .5; c = ball * shade; rough = r < 1. ? .055 : .13; s.occlusion = shade;
            vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); float det = ux.x * uy.y - ux.y * uy.x; vec3 tx = normalize(px * uy.y - py * ux.y) * sign(det), ty = normalize(py * ux.x - px * uy.x) * sign(det); vec2 slope = b * .85 + (r < 1. ? e / (wide * .5) * .30 : vec2(0.));
            s.baseColor = c; s.roughness = rough; s.normal = normalize(n + tx * slope.x + ty * slope.y); s.specular = 1.; s.scatter = vec3(.05, .02, .01); return;
        }
    }
    // The paper lies in folds, and the height of them bends the light.
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec3 g = cross(py, n) * dFdx(high) + cross(n, px) * dFdy(high); float det = dot(px, cross(py, n)); s.normal = normalize(n * abs(det) - sign(det) * g * step_); s.baseColor = c; s.roughness = rough; s.translucency = vec3(0.);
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
