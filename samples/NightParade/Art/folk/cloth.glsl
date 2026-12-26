// What people wear. The coordinates are metres on the flat cloth, so threads, patches and stains go along with every fold.
// Red of the vertex says how open a place is, green how near to the ground it hangs, blue which panel it was cut from.

// The hemp leaf, woven into the silk: lines of a net of triangles, each cut in three.
float leaf(vec2 p) {
    p *= vec2(1., 1.1547);
    vec2 a = vec2(p.x - .5 * p.y, p.y), c = floor(a), f = fract(a);
    float up = step(f.x + f.y, 1.);
    vec3 w = up > .5 ? vec3(1. - f.x - f.y, f.x, f.y) : vec3(f.x + f.y - 1., 1. - f.x, 1. - f.y);
    float edge = min(w.x, min(w.y, w.z));
    float inner = min(abs(w.x - w.y) + step(w.z, min(w.x, w.y)) * 0. + step(max(w.x, w.y), w.z), min(abs(w.y - w.z) + step(max(w.y, w.z), w.x), abs(w.x - w.z) + step(max(w.x, w.z), w.y)));
    return 1. - smoothstep(.02, .055, min(edge, inner * .6));
}
// A piece of other cloth sewn on by hand: how much of it is here, and its edge.
vec2 patch_(vec2 uv, vec2 at, vec2 half_, float turn) {
    vec2 d = uv - at;
    d = vec2(d.x * cos(turn) + d.y * sin(turn), d.y * cos(turn) - d.x * sin(turn));
    vec2 e = half_ - abs(d); float in_ = min(e.x, e.y);
    return vec2(smoothstep(-.0004, .0004, in_), smoothstep(.007, .003, abs(in_)));
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    float open = i.color.r, low = i.color.g, panel = floor(i.color.b * 5. + .5);
    vec3 c = tone.rgb;
    float rough = tone.w, big = noise2(uv * 6. + panel * 13.);
#ifdef MATERIAL_SILK
    // It was white once. Forty years in a chest and three in a den have made it the colour of straw.
    c *= mix(vec3(.88, .78, .60), vec3(1.05, 1.02, .96), step(.5, big));
    // Mended: hemp, a piece of somebody's blue, a piece of the lining.
    vec2 p = vec2(0.), q = vec2(0.), r = vec2(0.);
    if (panel == 2.) { p = patch_(uv, vec2(.115, .660), vec2(.046, .038), .06); q = patch_(uv, vec2(.205, .775), vec2(.030, .042), -.10); }
    if (panel == 1.) { p = patch_(uv, vec2(-.150, .640), vec2(.040, .050), -.05); }
    if (panel == 4.) { r = patch_(uv, vec2(.505, .305), vec2(.040, .032), .08); q = patch_(uv, vec2(-.520, .245), vec2(.034, .027), -.12); }
    if (panel == 0.) { p = patch_(uv, vec2(.100, .520), vec2(.050, .036), .04); q = patch_(uv, vec2(-.130, .880), vec2(.038, .048), -.06); }
    c = mix(c, vec3(.300, .215, .110), p.x); c = mix(c, vec3(.045, .080, .190), q.x); c = mix(c, vec3(.26, .085, .065), r.x);
    c *= 1. - .35 * (p.y + q.y + r.y);
    // The hem has walked through mud, and washing took out most of it.
    c = mix(c, vec3(.190, .125, .070), .70 * smoothstep(.72, .80, low + .35 * (big - .5)));
#endif
#ifdef MATERIAL_ROBE
    // Everyday clothes. cut.x chooses the pattern: 0 plain, 1 stripes, 2 checks, 3 hemp leaves, 4 small splashes, as they come out when the yarn is tied before dyeing.
    // cut.y is its size in metres, cut.z how worn the cloth is, and cut.w shows the leaves only as a shine.
    float much = 0.;
    if (cut.x > .5 && cut.x < 1.5) { float w = abs(fract(uv.x / cut.y) - .5); much = smoothstep(.17, .13, w) * .75 + smoothstep(.035, .02, abs(w - .30)); }
    if (cut.x > 1.5 && cut.x < 2.5) { vec2 w = step(.5, fract(uv / cut.y)); much = .5 * (w.x + w.y); }
    if (cut.x > 2.5 && cut.x < 3.5) much = leaf(uv / cut.y);
    if (cut.x > 3.5) { vec2 q = uv / cut.y; q.x += .5 * mod(floor(q.y), 2.); vec2 f = fract(q) - .5; f *= 1. + .8 * (hash21(floor(q)) - .5); much = max(smoothstep(.16, .06, abs(f.x)) * smoothstep(.34, .22, abs(f.y)), smoothstep(.16, .06, abs(f.y)) * smoothstep(.34, .22, abs(f.x))); }
    // A pattern finer than the dots of the picture becomes one colour.
    float foot = (length(dFdx(uv)) + length(dFdy(uv))) / max(cut.y, .001);
    much = mix(much, cut.x < 1.5 ? .30 : cut.x < 2.5 ? .5 : .22, smoothstep(.30, .95, foot) * step(.5, cut.x));
    c = mix(c, other.rgb, much * (1. - cut.w));
    // Washed a hundred times: paler where it rubs, and earth at the hem.
    c = mix(c, vec3(dot(c, vec3(.33))) * 1.6 + .035, .22 * step(.62, big + .2 * open) * cut.z);
    c = mix(c, vec3(.110, .075, .045), .6 * smoothstep(.80, .88, low + .35 * (big - .5)) * cut.z);
#endif
#ifdef MATERIAL_BELT
    // Indigo cotton, with a pale line along both edges.
    c *= mix(.9, 1.25, step(.5, noise2(uv * vec2(9., 40.)))); c = mix(c, vec3(.36, .33, .27), .75 * smoothstep(.0016, .0008, abs(abs(uv.y - .057) - .034)));
#endif
#ifdef MATERIAL_CORD
    c *= .9 + .35 * step(0., sin((uv.x * 2. + uv.y) * 500.));
#endif
#ifdef MATERIAL_COTTON
    // The collar below the collar lies in long folds.
    if (panel > 4.5) { c = (c * 1.5 + .035) * vec3(.80, .70, .56) * mix(.70, 1., step(-.2, sin(uv.x * 34. + fract(uv.y) * 46.))); open *= .85; }
    c = mix(c, vec3(.19, .135, .085), .6 * smoothstep(.75, .85, low + .5 * (big - .5)));
#endif
#if defined(MATERIAL_ROBE) || defined(MATERIAL_SILK)
    // The collar is a band of its own.
    if (panel > 4.5) c *= 1. - .35 * smoothstep(.0045, .0020, abs(fract(uv.y) - .0075));
#endif
    // Folds are strokes, not clouds: light, a middle tone, and the violet shade in the valley, each with an edge.
    float shade = .42 * smoothstep(.60, .54, open) + .58 * smoothstep(.34, .28, open);
    s.baseColor = c * mix(vec3(1.06, 1.03, .97), vec3(.33, .31, .48), shade);
    // One sees both sides of cloth.
    s.normal = dot(i.normal, cameraPosition() - i.position) < 0. ? -i.normal : i.normal;
    s.roughness = clamp(rough, .5, 1.); s.metallic = 0.; s.occlusion = mix(.45, 1., open);
}
