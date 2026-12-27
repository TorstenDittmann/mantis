//= HAND vec4(.55, 3., .4, .08) HOLD .10
// One window of old paper between the bars of a door, and what looks out of it, painted with a broad brush: ink for the lids, old gold for the iris. UV is metres from the middle of the window, x to the right and y up.
//   instance: x how far the eyes are open, y and z where they look from -1 to 1, w its number, plus 1000 torn, 2000 cut, 3000 pasted over
const vec2 HALF = vec2(.106, .117);
float number(float a, float b) { return fract(sin(a * 12.9898 + b * 78.233) * 43758.5453); }
void surface(inout Surface s, SurfaceInput i) {
    float state = floor(i.instance.w / 1000. + .001), own = mod(i.instance.w, 1000.), open = clamp(i.instance.x, 0., 1.); vec2 p = i.uv, q = p + own * vec2(.217, .131); vec3 n = normalize(i.normal); s.alpha = 1.; s.metallic = 0.; s.occlusion = 1.; s.translucency = vec3(0.);
    // Every window has its own tone, and the corners are brown with age.
    float cloud = .65 * noise2(q * 14.) + .35 * noise2(q * 37. + 3.); vec2 edge = HALF - abs(p); float rim = min(edge.x, edge.y); vec3 paper = mix(vec3(.40, .29, .155), vec3(.55, .44, .27), .5 * cloud + .5 * number(own, 9.)); paper = mix(paper, vec3(.22, .125, .055), smoothstep(.034, .006, rim + .030 * (cloud - .5)) * .7);
    // Where it is torn a flap hangs down from the lower edge, and behind it is nothing.
    if (state > .5 && state < 2.5) {
        vec2 o = p - vec2((number(own, 3.) - .5) * .07, .02 + (number(own, 4.) - .5) * .05); float a = atan(o.y, o.x), rag = .030 * (noise2(vec2(cos(a), sin(a)) * 2.6 + own) - .5) * 2.;
        float hole = state < 1.5 ? length(o * vec2(1., .85)) - .062 - rag : abs(p.x + p.y * .42 - .012 * sin(p.y * 40. + own)) - .021 - .5 * rag; if (hole < 0.) discard;
        paper = mix(paper, vec3(.66, .56, .40), smoothstep(.016, .006, hole)); open = 0.;
    }
    if (state > 2.5) paper = mix(vec3(.60, .56, .46), vec3(.70, .66, .56), cloud); // New paper.
    vec3 c = paper; float pair = step(.72, number(own, 1.)), tilt = (number(own, 2.) - .5) * .34, size = mix(.88, 1.06, number(own, 5.));
    for (int k = 0; k < 2; k++) {
        if (k == 1 && pair < .5) break; float side = pair < .5 ? 0. : k == 0 ? -1. : 1., wide = (pair < .5 ? .088 : .046) * size; vec2 o = p - vec2(side * .051, (number(own, 6.) - .5) * .024); float t = tilt - side * .16; o = mat2(cos(t), -sin(t), sin(t), cos(t)) * o;
        // The upper lid is a high arch, the lower one hangs. Shut, both lie on one line that sags.
        float x = o.x / wide, arch = max(0., 1. - x * x), sag = wide * .20 * (1. - open) * arch, up = wide * (.03 + .72 * open) * pow(arch, .65) - sag, low = -wide * .50 * open * arch - sag, inside = min(up - o.y, o.y - low), awake = state > 2.5 ? .16 : mix(.55, 1., smoothstep(0., .25, open));
        // One stroke of ink over the eye, thick in the middle, a thin one below, and a fold above it.
        float thick = wide * (.050 + .110 * pow(arch, .8)), above = o.y - up, lid = smoothstep(thick, thick * .72, abs(above - thick * .5)) * step(abs(x), 1.10), under = smoothstep(wide * .050, wide * .030, abs(low - o.y)) * step(abs(x), .92), fold = smoothstep(wide * .055, wide * .030, abs(above - wide * (.30 + .10 * open) * (.4 + .6 * arch))) * step(abs(x), .86);
        if (inside > 0. && abs(x) < 1. && open > .03 && state < .5) {
            vec2 look = clamp(i.instance.yz, -1., 1.) * vec2(.44, .20) * wide, e = o - look - vec2(0., wide * .08); float r = length(e) / (wide * .47), pupil = .46 - .14 * open;
            vec3 white = mix(vec3(.66, .58, .42), vec3(.50, .17, .085), smoothstep(.55, .95, abs(x))), gold = mix(vec3(.80, .42, .045), vec3(.34, .090, .012), smoothstep(.55, .92, r)); vec3 ball = mix(gold, white, smoothstep(.98, 1.04, r)); ball = mix(ball, vec3(.030, .010, .006), smoothstep(.10, .06, abs(r - .98))); float black = smoothstep(pupil + .03, pupil - .03, r); ball = mix(ball, vec3(.004, .002, .002), black);
            // The lid throws its shadow on the ball, and one dab of light sits on it.
            ball *= mix(.35, 1., smoothstep(wide * .04, wide * .16, up - o.y)); float dab = smoothstep(.17, .12, length(e / (wide * .47) - vec2(-.30, .36))); c = mix(ball, vec3(.90, .82, .62), dab); s.emissive = gold * (1. - smoothstep(.90, .98, r)) * (1. - black) * .060 * open; s.roughness = .35; 
            c = mix(c, vec3(.040, .016, .010), max(lid, under) * awake); s.baseColor = c; s.normal = n; return;
        }
        if (state < .5 || state > 2.5) { c = mix(c, c * vec3(.42, .28, .20), fold * awake * .85); c = mix(c, vec3(.040, .016, .010), max(lid, under * smoothstep(0., .2, open)) * awake); }
    }
    s.normal = n; s.baseColor = c; s.roughness = .9;
}
