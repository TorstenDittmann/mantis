// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// An old paper lantern that is alive. Vertex color: x the angle from the mouth in turns, y the height in metres, z how far between two hoops, w what it is made of:
// 0 paper, 1 bamboo, 2 lacquer, 3 iron, 4 tongue, 5 splinters, 5.5 candle, 6 coal. UV: x how much is torn free (1 none), y how far to the torn rim.
//   instance: x the flame, y where the shadow looks in radians, z how clear the shadow is plus 2 x its reach in hundredths, w how awake the coals are plus 2 x its own number
const float HIGH = .52, FIRE = .085;
float fibre(vec2 p) { vec2 q = p + .02 * vec2(soften(p * 40.), soften(p * 40. + 7.)); float a = soften(q * vec2(55., 420.)), b = soften(vec2(q.x * .8 + q.y * .6, q.y * .8 - q.x * .6) * vec2(420., 60.)), c = soften(vec2(q.x * .7 - q.y * .7, q.y * .7 + q.x * .7) * vec2(500., 50.)); return smoothstep(.70, .92, a) + smoothstep(.72, .93, b) + smoothstep(.74, .94, c); }
float bar(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a; float t = clamp(dot(p - a, d) / dot(d, d), 0., 1.); return length(p - a - d * t) - mix(ra, rb, t); }
// One stroke of a wide brush: dry at its end, wet at its beginning.
float stroke(vec2 p, vec2 a, vec2 b, float r) { vec2 d = b - a; float t = clamp(dot(p - a, d) / dot(d, d), 0., 1.), off = dot(p - a, normalize(vec2(-d.y, d.x))), n = soften(p * 90.); float e = length(p - a - d * t) - r * (1. - .35 * t) * (.86 + .3 * n); float dry = smoothstep(.45, 1., t) * smoothstep(.35, .7, soften(vec2(off * 900., t * 5.))); return smoothstep(.0022, -.0012, e) * (1. - .85 * dry); }
// Who sits in there: a bent neck, a head without a face, long fingers on the paper. In metres on the paper, x around and y up.
float shadow(vec2 p, float reach) {
    float d = bar(p, vec2(.0, .05), vec2(.012, .215), .062, .036); d = min(d, bar(p, vec2(.012, .215), vec2(-.004, .265), .020, .018)); d = min(d, length((p - vec2(-.010, .305)) * vec2(1.12, .92)) - .040);
    for (int s = -1; s <= 1; s += 2) {
        float o = float(s); vec2 el = vec2(o * (.105 + .02 * reach), .150 + .02 * reach), w = mix(vec2(o * .070, .085), vec2(o * .100, .285), reach); d = min(d, min(bar(p, vec2(o * .045, .205), el, .016, .010), bar(p, el, w, .010, .008)));
        for (int f = 0; f < 5; f++) { float a = (float(f) - 2.) * .30 + o * .12; vec2 way = vec2(sin(a), cos(a) * mix(-1., 1., reach)); float l = (.045 - .006 * abs(float(f) - 1.8)) * (1. + .5 * reach); vec2 k = w + way * l * .55; d = min(d, min(bar(p, w, k, .0055, .0042), bar(p, k, k + normalize(way + vec2(-o * .25, 0.)) * l * .6, .0042, .0018))); }
    }
    return d;
}
const float LIGHT = .0125;
void detailed(inout Surface s, SurfaceInput i) {
    float kind = i.color.w, a = i.color.x * 6.2831853, y = i.color.y, gap = i.color.z, fire = i.instance.x, awake = mod(i.instance.w, 2.), own = floor(i.instance.w / 2.) * .01, clear = mod(i.instance.z, 2.), reach = floor(i.instance.z / 2.) * .01;
    s.alpha = 1.; s.metallic = 0.; vec3 n = normalize(i.normal); bool inside = kind < .5 && dot(n, i.view) > 0.; if (dot(n, i.view) < 0.) n = -n; float r = .150, near = 1. / (1. + pow(length(vec2(r * .30, y - FIRE - .05)) / .125, 2.2)); s.occlusion = 1.; vec3 warm = vec3(1., .40, .10);
    if (kind < .5) {
        vec2 p = vec2(a * r, y), q = p + own * 3.; float eye = i.uv.y * .04;
        float fib = fibre(q), cloud = .6 * soften(q * 14.) + .4 * soften(q * 37.), spot = soften(q * 9. + 30.), soot = smoothstep(.30, .52, y + .10 * (cloud - .5)) * .8, damp = smoothstep(.10, -.02, y + .08 * (spot - .5)), tide = smoothstep(.03, .0, abs(soften(q * 7. + 3.) - .52)) * .5, rib = smoothstep(.16, .0, min(gap, 1. - gap));
        float torn = i.uv.x, rim = (1. - torn), char_ = max(smoothstep(.62, 1., rim + .25 * (soften(q * 160.) - .5)), smoothstep(.010, .0, eye + .005 * (soften(q * 210.) - .5)) * step(abs(a), 1.3));
        // On both cheeks the crest of a house that is gone: a wheel of brush strokes. And its name below it, washed out.
        float ink = 0.; for (int k = -1; k <= 1; k += 2) { vec2 o = vec2((a - float(k) * 1.95) * r, y - .30); if (abs(o.x) < .1 && abs(o.y) < .1) { float w = abs(length(o) - .058) - .0075 * (.8 + .5 * soften(o * 60. + 4.)); ink = max(ink, smoothstep(.002, -.001, w) * smoothstep(-.1, .5, soften(vec2(atan(o.y, o.x) * 2., 2.)) + .35)); ink = max(ink, stroke(o, vec2(-.050, .012), vec2(.046, .020), .0070)); ink = max(ink, stroke(o, vec2(.004, .050), vec2(-.006, -.046), .0080)); ink = max(ink, stroke(o, vec2(-.004, -.006), vec2(.034, -.036), .0065)); } }
        ink *= .92 * smoothstep(.15, .4, cloud + .1);
        vec3 c = mix(vec3(.50, .40, .25), vec3(.36, .255, .135), cloud); c = mix(c, vec3(.58, .49, .34), clamp(fib, 0., 1.) * .45); c = mix(c, vec3(.21, .135, .060), tide * .8 + damp * .6); c = mix(c, vec3(.045, .035, .028), soot * .75); c = mix(c, vec3(.010, .009, .010), ink); c = mix(c, vec3(.007, .005, .004), char_);
        // The candle shines through the paper, not through ink, soot and whoever sits in there.
        float through = (.62 + .55 * cloud + .25 * clamp(fib, 0., 1.) * -1. + .16) * (1. - .55 * tide) * (1. - .80 * soot) * (1. - .93 * ink) * (1. - .97 * char_) * (1. - .45 * rib) * (1. - .35 * damp);
        float turn = a - i.instance.y; turn -= 6.2831853 * floor(turn / 6.2831853 + .5); vec2 at = vec2(turn * r * 1.05, y - .02 - .006 * sin(i.time * 1.3)); at.x += .004 * sin(i.time * 9. + y * 20.) * (1. - clear); float who = shadow(at, reach), soft = mix(.050, .007, clear); if (!inside && abs(turn) < 1.5) through *= 1. - (.90 * clamp(clear * 2.2, 0., 1.)) * smoothstep(soft, -soft * .6, who);
        float glow = fire * near * (inside ? .62 : 1.); s.baseColor = c; s.roughness = mix(.78, .42, ink * .6); s.scatter = vec3(.10, .07, .03);
        float hot = smoothstep(.0045, .0, eye) * step(abs(a), 1.3) * (.35 + .65 * soften(q * 90. + i.time * 1.5)); // the rim of the holes still glows
        s.emissive = mix(vec3(1., .20, .025), vec3(1., .50, .16), clamp(glow * .95 * through - .1, 0., 1.)) * glow * through * 1.55 * LIGHT + vec3(1., .16, .02) * hot * awake * min(fire, 1.) * 1.8 * LIGHT;
        vec3 px = dFdx(i.position), py = dFdy(i.position); float h = .35 * clamp(fib, 0., 1.) + .8 * soften(q * 55.) + .5 * soften(q * 130.); vec3 g = (cross(py, n) * dFdx(h) + cross(n, px) * dFdy(h)); float det = dot(px, cross(py, n)); n = normalize(n * abs(det) - sign(det) * g * .0006); s.normal = n; return;
    }
    if (kind < 1.5) { float split = soften(vec2(a * 5., gap * 9. + y * 300.)), node = smoothstep(.05, .0, abs(fract(a * 1.1 + y * 17.) - .5)); vec3 c = mix(vec3(.20, .125, .050), vec3(.36, .25, .11), split); c = mix(c, vec3(.05, .03, .015), max(node * .7, smoothstep(.25, .5, y) * .6)); s.baseColor = c; s.roughness = .55; s.normal = n; s.emissive = warm * fire * near * .10 * c * LIGHT; return; }
    if (kind < 2.5) {
        // Lacquer: black over red, and where hands and years rubbed it the red comes through, and then the wood.
        vec2 q = vec2(a * .1, y + gap); float wear = .55 * soften(q * vec2(40., 90.) + own * 9.) + .45 * soften(q * vec2(160., 240.)), edge = smoothstep(.0985, .1012, gap) * .26 + .5 * smoothstep(.62, .80, soften(vec2(a * 1.6 + own * 30., q.y * 40.))) * smoothstep(.55, .75, soften(vec2(a * 3., q.y * 900.))) - .12, crack = smoothstep(.02, .0, abs(soften(vec2(a * 9., 1.7)) - .5)) * step(.8, soften(vec2(a * 2., y * 50.)) + .2); float red = smoothstep(.70, .77, wear + edge), wood = smoothstep(.84, .90, wear + edge);
        vec3 c = mix(vec3(.0065, .0055, .0060), vec3(.16, .013, .008), red); c = mix(c, vec3(.10, .060, .028), wood); s.baseColor = c * (1. - .8 * crack); s.roughness = mix(.13 + .22 * soften(q * 60.), .6, max(wood, .4 * red)) + .10 * soften(q * 300.); s.normal = n; s.emissive = inside ? vec3(0.) : warm * fire * .02 * near * LIGHT * step(gap, .085); return;
    }
    if (kind < 2.9) { s.baseColor = vec3(.0045, .0035, .0030); s.roughness = 1.; s.occlusion = .15; s.normal = n; return; }
    if (kind < 3.5) { float rust = soften(vec2(gap * 60., i.color.x * 30.) + i.position.xy * 40.); s.baseColor = mix(vec3(.10, .095, .09), vec3(.16, .055, .018), smoothstep(.4, .75, rust)); s.metallic = 1. - .8 * smoothstep(.4, .75, rust); s.roughness = mix(.38, .8, rust); s.normal = n; return; }
    if (kind < 4.5) {
        // The tongue. x across, y along, z above or below.
        float across = i.color.x, along = i.color.y; vec2 q = vec2(across * .036, along * .36); float buds = .55 * soften(q * 1500.) + .45 * soften(q * 900. + 5.), big = soften(q * 150.), vein = smoothstep(.06, .0, abs(soften(vec2(across * 4., along * 9.)) - .5)); float top = step(0., i.color.z), mid = exp(-across * across * 30.);
        vec3 c = mix(vec3(.20, .016, .014), vec3(.36, .055, .040), big * .7 + .3 * buds); c = mix(c, vec3(.40, .15, .11), smoothstep(.55, .85, buds) * top * .28); c = mix(c, vec3(.10, .008, .016), (1. - top) * (.4 + .5 * vein) + mid * .5 * top); c = mix(c, vec3(.018, .008, .008), smoothstep(.10, .0, along)); s.baseColor = c; s.roughness = mix(.16, .34, buds); s.scatter = vec3(.35, .06, .04);
        vec3 px = dFdx(i.position), py = dFdy(i.position); float h = .7 * buds + big; vec3 g = (cross(py, n) * dFdx(h) + cross(n, px) * dFdy(h)); float det = dot(px, cross(py, n)); s.normal = normalize(n * abs(det) - sign(det) * g * .0007); s.emissive = vec3(1., .13, .035) * fire * .9 * LIGHT * exp(-along * 5.); return;
    }
    if (kind < 5.3) { float t = i.color.y, g = soften(vec2(i.color.x * 40. + a, t * 3.)); s.baseColor = mix(vec3(.30, .20, .085), vec3(.56, .43, .24), g * .5 + t * .4); s.baseColor = mix(s.baseColor, vec3(.02, .013, .010), smoothstep(.75, 1., t) * .7); s.roughness = .5; s.normal = n; s.emissive = warm * s.baseColor * fire * near * LIGHT; return; }
    if (kind < 5.8) { s.baseColor = vec3(.62, .50, .33); s.roughness = .45; s.normal = n; s.scatter = vec3(.5, .3, .12); s.emissive = vec3(1., .45, .14) * min(fire, 1.4) * .9 * LIGHT * smoothstep(-.01, .045, y); return; }
    // A coal: ash with cracks in which it still burns, and one long crack is the pupil.
    vec3 o = vec3(i.color.x * 6.2831853, y, gap) * vec3(1., 1., 1.); o = vec3(i.color.x, y, gap); float net = abs(soften(o.xy * 4.5 + own * 20.) - .5) + .5 * abs(soften(o.xy * 11. + 3.) - .5), live = smoothstep(.22, .02, net), slit = smoothstep(.20, .10, length(vec2(o.x * 1.0, o.y * .26))) * step(o.z, 0.);
    float beat = .75 + .25 * sin(i.time * 2.1 + own * 40.) + .3 * (soften(vec2(i.time * 3., 1.)) - .5), on = awake * clamp(fire * 3., 0., 1.); s.baseColor = mix(vec3(.10, .085, .075), vec3(.012), live) * (1. - slit); s.roughness = .9; s.normal = n; s.emissive = (vec3(1., .22, .02) * (.35 + 2.2 * live) + vec3(1., .6, .15) * smoothstep(.55, .30, length(o.xy)) * 1.3) * beat * on * LIGHT * 1.6 * (1. - .97 * slit);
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
