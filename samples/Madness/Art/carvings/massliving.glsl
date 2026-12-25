// The same body while its story goes on: the skin of the shoggoth in the tunnel, in the light of the carvers. Clear blisters over dark jelly, wet everywhere, with vessels
// under them. While it obeys it is pale and murky, like a jellyfish. The less it obeys the blacker it becomes, and the more it shines like oil.
vec3 film(float t) { return .5 + .5 * cos(6.2832 * (t * vec3(1., 1.22, 1.48) + vec3(0., .02, .08))); }
float mote(vec3 p) { vec3 c = floor(p), f = fract(p) - .5; vec3 h = hash33(mod(c, 289.)); return smoothstep(.34, .10, length(f - (h - .5) * .5)) * step(.45, h.x); }
float vessels(vec2 p, float wide) {
    p += (vec2(noise2(p * 1.3), noise2(p * 1.3 + 19.)) - .5) * 1.3; vec2 c = floor(p), f = p - c; float a = 9., b2 = 9.;
    for (int k = 0; k < 9; k++) { vec2 g = vec2(k % 3, k / 3) - 1., o = g + vec2(hash21(c + g), hash21(c + g + 57.)) - f; float d = dot(o, o); if (d < a) { b2 = a; a = d; } else b2 = min(b2, d); }
    float thick = wide * smoothstep(.30, .75, noise2(p * .7 + 5.)); return thick < .004 ? 0. : 1. - smoothstep(thick * .2, thick, sqrt(b2) - sqrt(a));
}
struct Wet { vec3 tone; float rough; float metal; vec3 normal; vec3 glow; float open; };
Wet living(vec3 q, vec3 n, vec3 view, vec3 stick, Foam f, float scale, float on, float time, vec4 life, float far) {
    Wet w; float inside = smoothstep(-softness * 1.3, softness * .3, f.best / scale), crease = 1. - inside, wild = smoothstep(.2, 2.7, on) * (1. - life.w); vec3 skin2 = normalize(f.way), local = q - stick;
    float facing = max(dot(skin2, view), 0.), rim = 1. - facing, top = clamp(dot(skin2, n) * .5 + .5, 0., 1.), dot2 = .0011 * far / max(facing, .25), fine = 1. - smoothstep(.10, .45, dot2 * 72.), big = inside * smoothstep(.10, .26, max(f.radius, 0.) / scale); w.open = mix(.35, 1., top * top * inside);
    // Slime that runs, and pores.
    vec3 slime = vec3(noise2(local.xy * 13. + vec2(local.z * 9., time * .5)), noise2(local.yz * 14. + vec2(time * .5, -local.x * 7.)), noise2(local.zx * 13. + time * .3)) - .5, pore = vec3(noise2(local.xy * 71. - local.z * 33.), noise2(local.yz * 67. + local.x * 29.), noise2(local.zx * 73.)) - .5;
    w.normal = normalize(skin2 + slime * mix(mix(.16, .07, big), .42, crease) + pore * mix(mix(.06, .012, big), .22, crease) * fine);
    // One sees into a blister: the ray bends at the skin and passes what swims inside.
    vec3 dir = f.radius > 0. ? normalize(q - f.centre) : n; float r = max(f.radius, .001); vec3 into = refract(-view, w.normal, 1. / 1.35); float through = 2. * r * max(-dot(into, dir), 0.); vec3 deep = local + into * through; float murk = exp(-through * 5. / scale), grain = mote(deep * 22. / scale) * .6 + mote((local + into * through * .45) * 31. / scale + 7.);
    float own = smoothstep(0., softness * 1.6, (f.best - f.second) / scale), tone = f.tone / f.sum; vec2 at = vec2(dot(dir, vec3(.79, .41, .45)), dot(dir, vec3(-.38, .87, -.31))) * r / scale; float vein = max(vessels(at * 7. + f.id.xy * 20., .13), .5 * vessels(at * 17. + f.id.yz * 20., .15)) * big * own;
    vec3 pale = mix(vec3(.150, .185, .150), vec3(.300, .285, .215), noise2(local.xz * 2.1 + local.y * 1.7)) * mix(1., .42, crease), dark = mix(vec3(.020, .026, .019), vec3(.050, .032, .025), noise2(local.xz * 3.1 + local.y * 2.3)) * mix(1., 1.9, crease);
    if (life.y > .5) { pale = vec3(.055, .120, .085); dark = mix(vec3(.022, .060, .042), vec3(.060, .075, .030), noise2(local.xz * 1.1 + local.y * .8)) * mix(1., 1.6, crease); }
    if (life.w > .5) pale = pale * 1.25 + vec3(.05, .055, .04);
    // The wet film breaks the light into colours, at the edges most of all.
    vec3 tint = film(.55 + rim * 1.3 + noise2(local.xy * 2.1 + local.z) * 1.1 + tone * .5); float oil = (mix(.10, .30, wild) * inside + .32 * rim) * mix(.55, 1., wild);
    tint = mix(tint, vec3(dot(tint, vec3(.33))), .45); w.tone = mix(mix(pale, dark, wild), tint * mix(vec3(.30, .32, .29), vec3(.11, .14, .13), wild), oil); w.tone = mix(w.tone, mix(vec3(.17, .065, .05), vec3(.055, .012, .014), wild), vein * .55); w.tone *= mix(.55, 1., w.open) * (1. + .5 * grain * inside * (1. - .5 * wild));
    w.metal = mix(.05, .26, wild) * inside; w.rough = mix(mix(.15, .26, noise2(local.xz * 6. + local.y * 5.)), .27, crease); w.rough = sqrt(w.rough * w.rough + (1. - fine) * mix(.010, .04, crease));
    // Light hangs in some of the blisters like the yolk in an egg, and the thin ones let it through.
    float pulse = .5 + .5 * sin(time * 1.3 + f.id.x * 30.), lit = pustule(f.id, f.age) * smoothstep(.8, 2.6, on) * (1. - life.w); vec3 heart = f.centre - q; float near = dot(heart, into), aside = max(dot(heart, heart) - near * near, 0.) / (r * r * .38); vec3 green = mix(vec3(.10, .55, .16), vec3(.42, .62, .10), mix(tone, f.id.y, own));
    w.glow = green * inside * own * (lit * (.42 * exp(-aside * 2.2) + .03) * (.35 + .65 * pulse) + murk * .012 + grain * .010 * pulse) * (1. - .7 * vein) + mix(vec3(.030, .036, .024), green * .012, wild) * rim * inside; return w;
}
