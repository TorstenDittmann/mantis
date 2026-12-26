// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The paper that the lady of the silk house sits behind, and what her lamp shows on it. UV is metres on the paper, from the place of the lamp and the floor.
//   instance: x how bright the lamp is, y how far the reel has turned, z what the shadow does: 0 nobody, 1 reels, 2 unwraps something, w how quick she is
float cap(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a; float t = clamp(dot(p - a, d) / dot(d, d), 0., 1.); return length(p - a - d * t) - mix(ra, rb, t); }
float two(vec2 p, vec2 a, vec2 b, vec2 c, float ra, float rb, float rc) { return min(cap(p, a, b, ra, rb), cap(p, b, c, rb, rc)); }
float melt(float a, float b, float k) { float h = clamp(.5 + .5 * (b - a) / k, 0., 1.); return mix(b, a, h) - k * h * (1. - h); }
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float phase = i.instance.y, does = i.instance.z, quick = i.instance.w; s.alpha = 1.; s.metallic = 0.; s.roughness = .92; s.snow = 0.;
    // Where the post went through it nothing is left, and the edge is torn along the fibres.
    if (i.color.a < .75) { vec2 e = p - vec2(0., .87); float a = atan(e.y, e.x), r = length(e * vec2(1.16, .79)), rag = .10 * (soften(vec2(cos(a), sin(a)) * 3. + 4.) * 2. - 1.) + .09 * (soften(p * vec2(9., 14.)) - .5) + .035 * (soften(p * vec2(46., 70.)) - .5) + .012 * (soften(p * 210.) - .5); if (r < .72 + rag) discard; }
    float fibre = .5 * soften(p * vec2(38., 90.)) + .3 * soften(p * vec2(170., 60.) + 4.) + .2 * soften(p * 420.), cloudy = soften(p * 5. + 2.); s.baseColor = vec3(.60, .53, .41) * mix(.78, 1.08, fibre) * mix(.86, 1., cloudy) * mix(1., .45, clamp(i.instance.x * 2., 0., 1.)); s.translucency = vec3(0.);
    // The lamp stands on the floor a little behind her, so the light is widest above it.
    float flick = 1. + .05 * sin(i.time * 9.) * sin(i.time * 3.1) + .03 * sin(i.time * 23.); vec2 q = (p - vec2(.18, .52)) * vec2(.72, .85); float lamp = (.06 + .94 * exp(-dot(q, q) * 1.5)) * flick;
    float d = 9., breath = .008 * sin(i.time * 1.3);
    if (does > .5 && does < 1.5) {
        // She kneels, her hair is up, and her head is a little to one side.
        vec2 h = vec2(-.02 + .010 * sin(i.time * .7), 1.03 + breath); d = length((p - h) * vec2(1.12, .92)) - .098; d = melt(d, length((p - h - vec2(.055, .105)) * vec2(.85, 1.15)) - .062, .035); d = min(d, cap(p, h + vec2(-.06, .13), h + vec2(.19, .085), .005, .004));
        d = melt(d, cap(p, h - vec2(0., .10), vec2(0., .82 + breath), .036, .046), .04); float body = cap(p, vec2(-.115, .74 + breath), vec2(.115, .74 + breath), .068, .068); body = melt(body, cap(p, vec2(0., .66), vec2(0., .10), .135, .235), .09); d = melt(d, body, .05);
        float c = cos(phase), o = sin(phase); d = min(d, two(p, vec2(.16, .74), vec2(.33, .50), vec2(.28 + .05 * o, .30 + .05 * c), .050, .042, .020)); d = min(d, two(p, vec2(-.16, .74), vec2(-.34, .52), vec2(-.25 + .02 * o, .33), .050, .042, .020));
        // Two more hands hold up what is torn, and draw a thread through it.
        float sew = i.time * (.9 + quick), pull = .5 + .5 * sin(sew); vec2 cloth = vec2(-.42, .98 + .01 * sin(i.time)), needle = vec2(-.38 + .52 * pull * pull, 1.04 + .34 * pull);
        d = min(d, two(p, vec2(-.13, .70), vec2(-.50, .74), cloth, .036, .028, .015)); d = min(d, two(p, vec2(.13, .70), vec2(.47, .92 + .10 * pull), needle, .036, .027, .012)); d = min(d, cap(p, cloth + vec2(.04, .02), needle, .0022, .0018)); d = min(d, max(abs(p.x - cloth.x + .02) - .055 - .02 * sin(p.y * 17.), abs(p.y - cloth.y + .15) - .17));
    } else if (does >= 1.5) {
        // Larger, bent over what she has got, and nobody counts how many arms go round it.
        vec2 b = vec2(.20 + .03 * sin(i.time * 1.7), .72), h = vec2(-.12 + .03 * sin(i.time * 2.3), 1.06 + .02 * sin(i.time * 3.1)); d = length((p - h) * vec2(1.05, .92)) - .105; d = melt(d, length((p - h - vec2(.085, .085)) * vec2(.9, 1.1)) - .060, .03); d = melt(d, cap(p, h + vec2(.05, -.08), b + vec2(-.05, .16), .045, .10), .05); d = melt(d, cap(p, b + vec2(-.02, .12), b + vec2(.32, -.42), .17, .27), .10);
        vec2 load = vec2(-.62, .30); d = min(d, cap(p, load + vec2(-.42, -.10), load + vec2(.34, .10), .10, .13) + .012 * sin(p.x * 40. + p.y * 23.));
        for (int k = 0; k < 7; k++) { float n = float(k), t = i.time * (2.1 + .4 * quick) + n * 2.4, up = max(0., sin(t)); vec2 from = b + vec2(-.10 + .045 * n, .16 - .05 * n), to = load + vec2(-.36 + .115 * n + .08 * cos(t), .10 + .46 * up), knee = mix(from, to, .5) + vec2(-.05 + .02 * n, .30 + .10 * sin(t * .5 + n)); d = min(d, two(p, from, knee, to, .032, .022, .009)); }
    }
    // Close to the paper a shadow is sharp, and it is softer the further away its owner is.
    float soft = does >= 1.5 ? .020 + .014 * cloudy : .013 + .020 * smoothstep(.9, .1, p.y), shade = does < .5 ? 0. : 1. - smoothstep(-soft, soft, d); float light = lamp * mix(1., .045, shade);
    vec3 warm = mix(vec3(1., .36, .10), vec3(1., .62, .30), clamp(lamp * 1.1, 0., 1.)); s.emissive = warm * light * i.instance.x * mix(.74, 1.10, fibre) * mix(.88, 1.04, cloudy);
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
