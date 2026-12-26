//= HAND vec4(1.2, 4., .5, .12) HOLD .10 PAPER 1.
// The paper that the lady of the silk house sits behind, and what her lamp shows on it. UV is metres on the paper, from the place of the lamp and the floor.
//   instance: x how bright the lamp is, y how far the reel has turned, z what the shadow does: 0 nobody, 1 reels, 2 unwraps something, w how quick she is
float cap(vec2 p, vec2 a, vec2 b, float ra, float rb) { vec2 d = b - a; float t = clamp(dot(p - a, d) / dot(d, d), 0., 1.); return length(p - a - d * t) - mix(ra, rb, t); }
float two(vec2 p, vec2 a, vec2 b, vec2 c, float ra, float rb, float rc) { return min(cap(p, a, b, ra, rb), cap(p, b, c, rb, rc)); }
float melt(float a, float b, float k) { float h = clamp(.5 + .5 * (b - a) / k, 0., 1.); return mix(b, a, h) - k * h * (1. - h); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float phase = i.instance.y, does = i.instance.z, quick = i.instance.w; s.alpha = 1.; s.metallic = 0.; s.roughness = .92; s.snow = 0.;
    // Where the post went through it nothing is left, and the edge is torn along the fibres.
    if (i.color.a < .75) { vec2 e = p - vec2(0., .87); float a = atan(e.y, e.x), r = length(e * vec2(1.16, .79)), rag = .10 * (noise2(vec2(cos(a), sin(a)) * 3. + 4.) * 2. - 1.) + .09 * (noise2(p * vec2(9., 14.)) - .5) + .035 * (noise2(p * vec2(46., 70.)) - .5) + .012 * (noise2(p * 210.) - .5); if (r < .72 + rag) discard; }
    float cloudy = smoothstep(.44, .56, noise2(p * vec2(3.2, 4.4) + 2.)); s.baseColor = mix(vec3(.50, .41, .31), vec3(.62, .55, .42), cloudy) * mix(1., .45, clamp(i.instance.x * 2., 0., 1.)); s.translucency = vec3(0.);
    // The lamp stands on the floor a little behind her, so the light is widest above it.
    float flick = 1. + .05 * sin(i.time * 9.) * sin(i.time * 3.1) + .03 * sin(i.time * 23.); vec2 q = (p - vec2(.18, .52)) * vec2(.72, .85); float lamp = (.06 + .94 * exp(-dot(q, q) * 1.5)) * flick;
    p *= .80; // Her shadow is larger than she is.
    float d = 9., breath = .008 * sin(i.time * 1.3);
    if (does > .5 && does < 1.5) {
        // She kneels, her hair is up, and her head is a little to one side.
        vec2 h = vec2(-.02 + .010 * sin(i.time * .7), 1.03 + breath); d = length((p - h) * vec2(1.12, .92)) - .098; d = melt(d, length((p - h - vec2(.060, .125)) * vec2(.80, 1.10)) - .088, .03); d = melt(d, length((p - h - vec2(.125, .02)) * vec2(1., .9)) - .050, .02); d = min(d, min(cap(p, h + vec2(-.10, .20), h + vec2(.27, .10), .009, .005), cap(p, h + vec2(-.04, .27), h + vec2(.23, .02), .008, .005)));
        d = melt(d, cap(p, h - vec2(0., .10), vec2(0., .82 + breath), .030, .036), .03); float body = cap(p, vec2(-.115, .74 + breath), vec2(.115, .74 + breath), .068, .068); body = melt(body, cap(p, vec2(0., .66), vec2(0., .10), .095, .265), .06); d = melt(d, body, .05);
        float c = cos(phase), o = sin(phase); d = min(d, two(p, vec2(.16, .74), vec2(.33, .50), vec2(.28 + .05 * o, .30 + .05 * c), .050, .042, .020)); d = min(d, two(p, vec2(-.16, .74), vec2(-.34, .52), vec2(-.25 + .02 * o, .33), .050, .042, .020));
        // Two more hands hold up what is torn, and draw a thread through it.
        float sew = i.time * (.9 + quick), pull = .5 + .5 * sin(sew); vec2 cloth = vec2(-.42, .98 + .01 * sin(i.time)), needle = vec2(-.38 + .52 * pull * pull, 1.04 + .34 * pull);
        d = min(d, two(p, vec2(-.13, .70), vec2(-.60, 1.02), cloth, .034, .024, .012)); d = min(d, two(p, vec2(.13, .70), vec2(.58, 1.10 + .10 * pull), needle, .034, .024, .010)); d = min(d, cap(p, cloth + vec2(.04, .02), needle, .0045, .0035)); d = min(d, max(abs(p.x - cloth.x + .02) - .055 - .02 * sin(p.y * 17.), abs(p.y - cloth.y + .15) - .17));
    } else if (does >= 1.5) {
        // Larger, bent over what she has got, and nobody counts how many arms go round it.
        vec2 b = vec2(.20 + .03 * sin(i.time * 1.7), .72), h = vec2(-.12 + .03 * sin(i.time * 2.3), 1.06 + .02 * sin(i.time * 3.1)); d = length((p - h) * vec2(1.05, .92)) - .105; d = melt(d, length((p - h - vec2(.085, .085)) * vec2(.9, 1.1)) - .060, .03); d = melt(d, cap(p, h + vec2(.05, -.08), b + vec2(-.05, .16), .045, .10), .05); d = melt(d, cap(p, b + vec2(-.02, .12), b + vec2(.32, -.42), .17, .27), .10);
        vec2 load = vec2(-.62, .30); d = min(d, cap(p, load + vec2(-.42, -.10), load + vec2(.34, .10), .10, .13) + .012 * sin(p.x * 40. + p.y * 23.));
        for (int k = 0; k < 7; k++) { float n = float(k), t = i.time * (2.1 + .4 * quick) + n * 2.4, up = max(0., sin(t)); vec2 from = b + vec2(-.10 + .045 * n, .16 - .05 * n), to = load + vec2(-.36 + .115 * n + .08 * cos(t), .10 + .46 * up), knee = mix(from, to, .5) + vec2(-.05 + .02 * n, .46 + .12 * sin(t * .5 + n)); d = min(d, two(p, from, knee, to, .036, .022, .007)); }
    }
    // A shadow is one shape with one edge, the darkest thing in the picture and never black.
    float soft = does >= 1.5 ? .007 : .005 + .012 * smoothstep(.6, .05, p.y), shade = does < .5 ? 0. : 1. - smoothstep(-soft, soft, d);
    vec3 warm = mix(vec3(1., .30, .07), vec3(1., .62, .28), clamp(lamp * 1.1, 0., 1.)); s.emissive = mix(warm * lamp * mix(.86, 1.06, cloudy), vec3(.055, .012, .040), shade) * i.instance.x; s.baseColor *= 1. - .78 * shade;
}
