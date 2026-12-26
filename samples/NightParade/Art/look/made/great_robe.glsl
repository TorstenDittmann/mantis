// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The robes of Sarugami, five of them, one over the other, the youngest on top. Vertex color: x which one (tenths), y how open to the light, z how near an edge that frays (1 at the edge), w 1 cloth, 2 straw rope, 3 paper. The coordinates are metres.
float cloud(vec2 p) { return .5 * soften(p) + .27 * soften(p * 2.1 + 7.) + .15 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
// Threads over and under each other: how high, and the slope both ways.
vec3 weave(vec2 uv, float many) {
    vec2 q = uv * many + .9 * vec2(soften(uv * vec2(many * .06, many * .5)), soften(uv * vec2(many * .5, many * .06))), f = fract(q) - .5; float over = mod(floor(q.x) + floor(q.y), 2.) * 2. - 1.; vec2 bow = 1. - 4. * f * f; return vec3(mix(bow.y, bow.x, step(0., over)), over > 0. ? -f.x * 1.6 : f.x * .4, over > 0. ? f.y * .4 : -f.y * 1.6);
}
// Six-sided shells with a flower in each, woven with gold. 0 to 1.
float shells(vec2 p) {
    vec2 a = vec2(1., 1.7320508), h = a * .5, u = mod(p, a) - h, v = mod(p + h, a) - h; vec2 g = dot(u, u) < dot(v, v) ? u : v; vec2 q = abs(g); float edge = max(dot(q, normalize(a)), q.x), r = length(g), w = atan(g.y, g.x);
    float line = smoothstep(.035, .020, abs(edge - .44)) + .8 * smoothstep(.025, .012, abs(edge - .38)), flower = smoothstep(.03, .0, r - .17 - .09 * abs(cos(w * 3.))) - smoothstep(.05, .03, r); return clamp(line + flower * (.65 + .35 * cos(w * 18.)), 0., 1.);
}
float stripes(vec2 p) { return smoothstep(.12, .08, abs(fract(p.x) - .5)) * .8 + smoothstep(.03, .02, abs(abs(fract(p.x) - .5) - .24)); }
void detailed(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv; float open = clamp(i.color.y, 0., 1.), edge = i.color.z, layer = floor(i.color.x * 10.), kind = floor(i.color.w - .5), pixel = length(dFdx(uv)) + length(dFdy(uv)), close = 1. - smoothstep(.0006, .0024, pixel), near = 1. - smoothstep(.003, .012, pixel);
    float big = cloud(uv * 3.1 + layer * 13.), mid = cloud(uv * 14. + layer * 5.), fine = soften(uv * 260.); vec3 c = s.baseColor; float rough = .8, metal = 0.; vec2 slope = vec2(0.); s.translucency = vec3(0.);
    if (kind > 1.5) { c = vec3(.60, .57, .49) * (.80 + .25 * mid); c = mix(c, vec3(.36, .27, .16), smoothstep(.55, .75, big) * .6); rough = .85; s.translucency = vec3(.22, .18, .12); }
    else if (kind > .5 && i.color.x > .5) { float twist = soften(vec2(uv.x * 40. + uv.y * 260., uv.y * 9.)); c = mix(vec3(.10, .010, .008), vec3(.36, .040, .026), twist) * (.7 + .5 * mid); c = mix(c, vec3(.20, .13, .10), .35 * smoothstep(.55, .8, big)); rough = .74; slope = vec2(twist - .5, .5 - twist) * .8 * near; }
    else if (kind > .5) {
        float halm = soften(vec2(uv.x * 16. + uv.y * 3., uv.y * 420.)), dark = soften(vec2(uv.x * 7., uv.y * 130.)); c = mix(vec3(.11, .075, .036), vec3(.46, .36, .19), halm * .75 + .25 * mid) * (.6 + .5 * dark); rough = .78; slope = vec2(0., (halm - .5) * 1.2 * near);
    } else {
        float gold = 0.; vec3 t = weave(uv, layer < .5 ? 700. : 460.);
        if (layer < .5) { c = mix(vec3(.150, .021, .014), vec3(.300, .060, .030), mid); c = mix(c, vec3(.190, .066, .036), .70 * smoothstep(.42, .70, big + .10 * mid)); c = mix(c, vec3(.075, .012, .013), .65 * smoothstep(.55, .30, big)); gold = shells(uv / .125 + .02 * vec2(soften(uv * 30.), soften(uv * 30. + 5.))) * smoothstep(.36, .56, cloud(uv * 6. + 3.) + .16 * (soften(uv * 170.) - .5)); }
        else if (layer < 1.5) { c = mix(vec3(.40, .345, .250), vec3(.56, .51, .41), mid); }
        else if (layer < 2.5) { c = mix(vec3(.022, .040, .075), vec3(.060, .098, .150), mid); c = mix(c, vec3(.30, .32, .32), .8 * stripes(uv / .055) * near + .25 * (1. - near)); }
        else if (layer < 3.5) { c = mix(vec3(.085, .095, .035), vec3(.170, .165, .070), mid); }
        else if (layer < 4.5) { c = mix(vec3(.14, .105, .075), vec3(.25, .20, .15), mid); }
        else { c = mix(vec3(.050, .030, .019), vec3(.105, .066, .042), mid); }
        // Washed out by rain on what stands up, and brown in the folds, where nobody has washed it.
        float rub = smoothstep(.45, .80, big + .30 * open - .10); c = mix(c, vec3(dot(c, vec3(.30))) * .85 + c * .25 + .014, rub * .55); gold *= 1. - .75 * rub; float stain = cloud(uv * 4.3 + 21. + layer * 3.), rim = smoothstep(.030, .0, abs(stain - .61)); c *= 1. - .34 * rim - .30 * smoothstep(.61, .68, stain); c = mix(c, c * vec3(.42, .33, .25), smoothstep(.4, 1., edge) * .8); if (kind < .5) { float mud = smoothstep(.05, .85, edge + .55 * (mid - .5)); c = mix(c, vec3(.040, .028, .019) * (.7 + .6 * fine), .62 * mud); gold *= 1. - .9 * mud; }
        // Mended wherever it was torn: rows of small stitches in white thread.
        vec2 square = floor(uv / .31 + layer * .37), in_ = fract(uv / .31 + layer * .37) - .5; float pick = soften(square * 7.1 + 3.); vec2 half_ = vec2(.16 + .16 * soften(square * 3.3), .13 + .14 * soften(square * 5.7 + 9.)); vec2 d = half_ - abs(in_ + .012 * (vec2(soften(uv * 40.), soften(uv * 40. + 9.)) - .5)); float piece = pick > .60 ? smoothstep(-.002, .002, min(d.x, d.y)) : 0.;
        if (piece > 0.) { vec3 other = pick > .74 ? vec3(.045, .070, .115) : pick > .67 ? vec3(.30, .245, .16) : vec3(.20, .055, .035); c = mix(c, other * (.7 + .6 * mid), piece); gold *= 1. - piece; float row = smoothstep(.0011, .0005, abs(fract(uv.y / .017) - .5) * .017) * step(.42, fract(uv.x / .013 + .5 * floor(uv.y / .017))); c = mix(c, vec3(.52, .48, .40), row * piece * near * .8); c *= 1. - .4 * piece * smoothstep(.02, .0, min(d.x, d.y)); slope += vec2(.3) * piece * smoothstep(.02, .0, min(d.x, d.y)) * near; }
        c = mix(c, vec3(.55, .345, .105), gold * .9); metal = gold * .85; rough = mix(layer < .5 ? .62 : .86, .36, gold); slope += t.yz * .28 * close + vec2(gold * .10 * near); c *= mix(1., .80 + .26 * t.x, close); s.translucency = c * .10;
        // Creases where it was folded away for years.
        float crease = smoothstep(.0035, .0, abs(fract(uv.x / .42 + .1) - .5) * .42) + smoothstep(.0035, .0, abs(fract(uv.y / .36 + .3) - .5) * .36); c *= 1. - .16 * crease * near; slope += crease * .18 * near;
    }
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) { n = -n; c *= .55; }
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y)); s.baseColor = c * mix(vec3(.55, .45, .38), vec3(1.), smoothstep(0., .7, open)); s.roughness = clamp(rough + .06 * (fine - .5), .2, 1.); s.metallic = metal; s.occlusion = mix(.25, 1., open); s.snow = 0.; s.alpha = 1.;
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
