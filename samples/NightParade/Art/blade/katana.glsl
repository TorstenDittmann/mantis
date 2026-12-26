// The katana. The blade carries metres from the edge and height in its UV. Everything else keeps the place where it was sculpted: x and z in the UV, y in
// the alpha of the color. Red is how open it is, green how it bends, blue what the sculptor painted.   instance: x blood on the blade, y wet, z how bright the charm on it glows
// One surface for all of it, because every surface of its own costs a slow computer up to a second at the start. Its kind: 0 steel, 1 brass, 2 the iron of the guard, 3 the wrapped grip, 4 lacquer, 5 horn, 6 the stroke of a brush in the air.
// Where the clay ended in the fire: waves large enough to be read from the hand to the point.
// Single hairs of a brush, each with its own way through the stroke. They may be finer than a pixel, so they do not use the noise that is softened.
float bristle(float x, float y) { float a = hash21(vec2(floor(x), 3.)), b = hash21(vec2(floor(x), 7. + floor(y + a * 5.))), c = hash21(vec2(floor(x), 8. + floor(y + a * 5.))), f = fract(y + a * 5.); return .55 * a + .45 * mix(b, c, f * f * (3. - 2. * f)); }
float temper(float y) { float k = smoothstep(.07, .16, y), w = sin(y * 96. + 1.7 * sin(y * 31.)); return .0125 + k * .0042 * w * abs(w) * (.7 + .5 * sin(y * 23.)); }

void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; vec3 n = normalize(i.normal), p = vec3(i.uv.x, i.color.a - .5, i.uv.y), color; float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b, rough = .5, edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.), blood = clamp(i.instance.x, 0., 1.), wet = clamp(i.instance.y, 0., 1.);
    float broad = (noise2(p.xz * 60.) + noise2(p.yz * 60. + 3.7)) * .5; s.metallic = 0.; s.scatter = vec3(0.);
    if (stuff.x < .5) {
    // Three bands from the back to the edge: dark blue, grey blue, and the hard edge, nearly white.
    float d = i.uv.x, y = i.uv.y, line = temper(y), back = step(.8, paint), hard = smoothstep(line + .0006, line - .0006, d) * (1. - back), sky = clamp(.5 + .5 * n.y + .35 * dot(n, i.view), 0., 1.);
    vec3 body = mix(vec3(.085, .092, .115), vec3(.27, .29, .32), clamp(sky + .5 * (noise2(vec2(y * 16., 2.)) - .5), 0., 1.)); color = mix(body, vec3(.70, .70, .66), hard); color = mix(color, vec3(.040, .042, .062), back); color = mix(color, vec3(1.), smoothstep(.0026, .0014, d)); rough = .34; s.metallic = .22;
    if (blood > 0.) { float lies = smoothstep(1. - blood * .74, 1.05 - blood * .74, noise2(vec2(y * 13., d * 60.)) * .55 + .36 * smoothstep(.12, .80, y) + .22 * smoothstep(.016, .0, d)); color = mix(color, vec3(.30, .008, .012), lies * .94); rough = mix(rough, .25, lies); }
    float glow = i.instance.z; s.emissive += glow * vec3(1., .30, .06) * (exp(-abs(d - line) * 420.) + .30 * hard);
    } else if (stuff.x < 1.5) {
    color = mix(vec3(.17, .080, .030), vec3(.44, .265, .085), clamp(.35 + edge + .8 * (broad - .5) + .3 * n.y, 0., 1.)); color = mix(color, vec3(.12, .045, .030), hollow); rough = .4; s.metallic = .25;
    } else if (stuff.x < 2.5) {
    // Old iron, dark and warm, bright along its rim.
    color = mix(vec3(.040, .032, .040), vec3(.105, .080, .080), broad); color = mix(color, vec3(.30, .245, .19), smoothstep(.0425, .0440, length(p.xz)) * .8); color = mix(color, vec3(.014, .008, .016), hollow * .7); s.metallic = .2;
    } else if (stuff.x < 3.5) {
    // Dark indigo ribbon over pale ray skin: large diamonds.
    float silk = smoothstep(.35, .50, paint); color = mix(vec3(.70, .62, .46), mix(vec3(.018, .024, .058), vec3(.070, .095, .170), clamp(edge + .7 * (broad - .4), 0., 1.)), silk); color *= mix(vec3(.45, .38, .52), vec3(1.), smoothstep(.1, .8, open)); rough = .7;
    } else if (stuff.x < 4.5) {
    // Lacquer with one spray of gold like sparks over a fire, large near the mouth and small toward the end.
    vec2 c = vec2(atan(p.x, p.z) * 5., p.y * 48.), f = fract(c) - .5; float h = hash21(floor(c)), dot_ = smoothstep(.34, .28, length(f) / max(.25, 1.2 * h)) * step(.45 + p.y * .9, h); color = mix(mix(vec3(.022, .012, .020), vec3(.085, .030, .030), broad), vec3(.86, .58, .20), dot_ * .95); rough = .28;
    } else if (stuff.x < 5.5) { color = mix(vec3(.030, .022, .026), vec3(.120, .080, .055), broad);
    } else {
    // Red is how wet the brush still is, green how near to the point of the blade, blue how near to the steel. A pale body with a rim of ink, and a few broad gaps where the brush ran dry, more and more from its beginning.
    // Four bundles of hair, and single hairs in them. Where a bundle ran dry there is a gap, long at the beginning of the stroke, and at the end too as soon as the steel has left it.
    float across = i.color.g, along = i.color.b, dry = 1. - i.color.r, wave = .22 * sin(i.uv.y * 2.3), one = bristle(across * 4.6 + wave + 3., i.uv.y * .8), fine = bristle(across * 24. + wave * 3., i.uv.y * 2.6), hair = smoothstep(.18, .80, .66 * one + .34 * fine);
    float full = .93 * smoothstep(-.12, .72, along) * smoothstep(-.10, .34, across) * smoothstep(1.03, .86 - .5 * dry, along + .10 * (one - .5)) - .95 * dry * (1.2 - .5 * along), left = full - .92 * hair; if (left < 0.) discard;
    float ink = smoothstep(.15, .06, left) + smoothstep(.86, .90, across + .14 * (one - .5)), wet = smoothstep(.25, .75, one) * .55 + .45 * smoothstep(.3, .7, fine);
    color = mix(vec3(.50, .48, .42), vec3(.10, .17, .28), clamp(wet * 1.5 - .35 * across + .08, 0., 1.)); color = mix(color, vec3(.022, .030, .075), clamp(ink, 0., 1.)); open = 1.; rough = .9; n = i.view; s.emissive = color * .04;
    }
    s.baseColor = color; s.roughness = mix(rough, .25, wet * .5); s.normal = n; s.occlusion = mix(.35, 1., smoothstep(0., .85, open)); s.specular = mix(.35, 1., open);
}
