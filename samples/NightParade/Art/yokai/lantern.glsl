//= HAND vec4(.9, 3.2, .5, .16) HOLD .20 STROKE_WOUND .94
// An old paper lantern that is alive, painted. Vertex color: x the angle from the mouth in turns, y the height in metres, z how far between two hoops, w what it is made of:
// 0 paper, 1 bamboo, 2 lacquer, 3 iron, 5 splinters, 5.5 candle, 6 coal. UV: x how much is torn free (1 none), y how far to a burnt rim (2 on a lantern that one can buy, 3 on one far away, whose eyes are painted).
//   instance: x the flame, y where the shadow looks in radians, z how clear the shadow is plus 2 x its reach in hundredths, w how awake the coals are plus 2 x its own number
float bar(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a; float t = clamp(dot(p - a, d) / dot(d, d), 0., 1.); return length(p - a - d * t) - mix(ra, rb, t); }
// Who sits in there: a bent neck, a head without a face, long fingers on the paper. In metres on the paper, x around and y up.
float shadow(vec2 p, float reach) {
    float d = min(bar(p, vec2(.0, .05), vec2(.012, .215), .062, .036), length((p - vec2(-.010, .305)) * vec2(1.12, .92)) - .044); d = min(d, bar(p, vec2(.012, .215), vec2(-.004, .265), .020, .018));
    p.x = abs(p.x); vec2 el = vec2(.105 + .02 * reach, .150 + .02 * reach), w = mix(vec2(.070, .085), vec2(.100, .285), reach); d = min(d, min(bar(p, vec2(.045, .205), el, .017, .011), bar(p, el, w, .011, .009)));
    for (int f = -1; f < 2; f++) d = min(d, bar(p, w, w + vec2(sin(float(f) * .5 + .12), cos(float(f) * .5) * mix(-1., 1., reach)) * (.070 + .03 * reach), .0065, .0020)); return d;
}
const float LIGHT = .0125;
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.color.w, a = i.color.x * 6.2831853, y = i.color.y, gap = i.color.z, fire = i.instance.x, awake = mod(i.instance.w, 2.), own = floor(i.instance.w / 2.) * .01, clear = mod(i.instance.z, 2.), reach = floor(i.instance.z / 2.) * .01;
    vec3 n = normalize(i.normal), warm = vec3(1., .40, .10); bool inside = kind < .5 && dot(n, i.view) > 0.; if (dot(n, i.view) < 0.) n = -n; s.normal = n; s.alpha = 1.; s.metallic = 0.; s.occlusion = 1.; s.roughness = .75;
    float near = 1. / (1. + pow(length(vec2(.045, y - .135)) / .125, 2.2));
    if (kind < .5) {
        // Two colours with an edge between them, and the smoke of forty winters under the lid.
        vec2 p = vec2(a * .15, y); bool far = i.uv.y > 2.5; float cloud = noise2(p * 13. + own * 40.), soot = smoothstep(-.012, .012, y - .435 + .12 * (cloud - .5)), eye = i.uv.y * .04;
        vec2 great = (p - vec2(.0705, .369)) / vec2(.058, .047), small = (p - vec2(-.0705, .335)) * vec2(1., 1.); small.y -= .42 * (-small.x); if (far) eye = min(eye, .013 + .05 * min(length(great) - 1., length(small / vec2(.046, .015)) - 1.));
        float gold = far ? max(smoothstep(.62, .54, length(great)) * step(.13, length(great * vec2(1., .3))), smoothstep(.45, .35, length(small / vec2(.030, .030)))) * awake : 0., burnt = max(smoothstep(.45, .75, 1. - i.uv.x + .4 * (cloud - .5)), smoothstep(.013, .007, eye)), ink = 0.; vec2 crest = vec2((abs(a) - 1.95) * .15, y - .32);
        ink = min(abs(length(crest) - .064) - .0085, min(bar(crest, vec2(-.052, .008), vec2(.050, .016), .010, .006), bar(crest, vec2(.004, .052), vec2(-.006, -.050), .011, .006)));
        // Brows as with a full brush: the one over the great eye is up, the other one is not amused.
        if (i.uv.y < 1.5 || far) ink = min(ink, min(bar(p, vec2(.010, .422), vec2(.150, .446), .015, .004), bar(p, vec2(-.018, .357), vec2(-.140, .408), .013, .004))); ink = smoothstep(.0025, -.0025, ink);
        vec3 c = mix(vec3(.52, .30, .115), vec3(.72, .53, .28), smoothstep(.40, .55, cloud)) * (fract(y / .052) < .5 ? .88 : 1.); c = mix(c, vec3(.135, .085, .120), soot * .85); c = mix(c, vec3(.016, .011, .020), max(ink, burnt));
        // The candle shines through the paper, not through ink, soot and whoever sits in there.
        float turn = a - i.instance.y; turn -= 6.2831853 * floor(turn / 6.2831853 + .5); float through = (.72 + .5 * cloud) * (1. - .75 * soot) * (1. - .96 * max(ink, burnt));
        if (!inside && abs(turn) < 1.5) { float soft = mix(.050, .005, clear); through *= 1. - .92 * clamp(clear * 2.2, 0., 1.) * smoothstep(soft, -soft * .6, shadow(vec2(turn * .158, y - .02 - .006 * sin(i.time * 1.3)), reach)); }
        float glow = fire * near * (inside ? .62 : 1.); s.baseColor = c; s.emissive = (mix(vec3(1., .17, .02), vec3(1., .50, .14), clamp(glow * through - .1, 0., 1.)) * glow * through * 1.7 + vec3(1., .15, .015) * smoothstep(.018, .012, eye) * smoothstep(.006, .010, eye) * awake * min(fire, 1.) * (far ? 0. : 1.6) + vec3(1., .42, .05) * gold * clamp(fire * 3., 0., 1.) * 3.5) * LIGHT; return;
    }
    if (kind < 1.5) { s.baseColor = mix(vec3(.15, .070, .035), vec3(.040, .022, .030), smoothstep(.38, .44, y)); s.emissive = warm * fire * near * .02 * LIGHT; return; }
    if (kind < 2.5) { s.baseColor = mix(vec3(.018, .014, .026), vec3(.105, .040, .030), smoothstep(.60, .64, noise2(vec2(a * 1.2 + own * 30., y * 8.)))); s.roughness = .4; return; }
    if (kind < 2.9) { s.baseColor = vec3(.006, .004, .008); s.roughness = 1.; s.occlusion = .15; return; }
    if (kind < 3.5) { s.baseColor = vec3(.055, .042, .050); s.roughness = .5; return; }
    if (kind < 5.3) { s.baseColor = mix(vec3(.60, .42, .20), vec3(.80, .68, .44), step(.4, i.color.x)) * (1. - .75 * smoothstep(.62, .80, i.color.y)); s.emissive = warm * s.baseColor * fire * near * LIGHT; return; }
    if (kind < 5.8) { s.baseColor = vec3(.62, .50, .33); s.emissive = vec3(1., .45, .14) * min(fire, 1.4) * .9 * LIGHT * smoothstep(-.01, .045, y); return; }
    // An eye of embers: a red rim, a ring of gold, and one long crack in it that looks at you.
    vec2 o = i.color.xy; float r = length(o) + .06 * sin(atan(o.y, o.x) * 5. + own * 20.), slit = step(length(vec2(o.x, o.y * .30)), .17) * step(gap, 0.), beat = .85 + .15 * sin(i.time * 2.1 + own * 40.);
    vec3 c = mix(vec3(1., .62, .10), vec3(1., .20, .02), smoothstep(.42, .50, r)); c = mix(c, vec3(.10, .012, .010), smoothstep(.80, .88, r)); s.baseColor = c * (1. - .97 * slit) * .6; s.roughness = .9; s.emissive = c * (1. - .97 * slit) * beat * awake * clamp(fire * 3., 0., 1.) * LIGHT * 4.5;
}
