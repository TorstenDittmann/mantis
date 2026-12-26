// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The abbot where nothing covers him: grey old skin, the horn of the beak, eyes, claws and the scales of his shanks. Vertex color: x how much blood is near the skin (or how far along horn and claw), y how open to the light, z what it is, w how near an edge that is worn, or for scales how much it is the front.
float cloudy(vec2 p) { mat2 r = mat2(.8, .6, -.6, .8); return .5 * soften(p) + .3 * soften(r * p * 2.03 + 3.1) + .2 * soften(r * r * p * 4.1 + 7.7); }
float fields(vec2 p) {
    vec2 cell = floor(p), f = fract(p); float a = 9., b = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)); vec2 h = fract(sin(vec2(dot(cell + o, vec2(127.1, 311.7)), dot(cell + o, vec2(269.5, 183.3)))) * 43758.5453); float d = length(o + .1 + .8 * h - f); if (d < a) { b = a; a = d; } else b = min(b, d); }
    return smoothstep(-.1, .42, b - a);
}
float creases(vec2 p) { return .55 * abs(soften(p * vec2(1., 2.6)) - .5) + .45 * abs(soften(p.yx * vec2(1.6, 2.9) + 7.3) - .5); }
// p is in millimetres.
float relief(float kind, vec2 p, float front) {
    if (kind > 3.5 && kind < 4.5) { float plate = abs(fract(p.y / 13. + .12 * soften(p * .05)) - .5); return mix(.0009 * fields(p * .22), .0012 * smoothstep(.5, .36, plate), smoothstep(.4, .7, front)); }
    if (kind > .5) return kind < 1.5 ? .00035 * soften(vec2(p.x * .9, p.y * .05)) : 0.; return .0011 * creases(p * .12) + .0006 * creases(p * .42) + .00024 * fields(p * vec2(.55, .75) + 1.2 * soften(p * .2));
}
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), open = clamp(i.color.y, 0., 1.), x = clamp(i.color.x, 0., 1.), w = clamp(i.color.w, 0., 1.); vec2 p = i.uv * 1000.; vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n; vec3 c; float rough = .5; s.metallic = 0.; s.scatter = vec3(.30, .10, .07);
    if (kind > 4.5) { c = mix(vec3(.060, .030, .034), vec3(.20, .085, .085), open); rough = .25; }
    else if (kind > 3.5) { float plate = smoothstep(.5, .34, abs(fract(p.y / 13. + .12 * soften(p * .05)) - .5)), net = fields(p * .22), over = mix(net, plate, smoothstep(.4, .7, w)); c = mix(vec3(.018, .016, .017), vec3(.085, .076, .072), over * (.55 + .6 * cloudy(p * .06))); c = mix(c, vec3(.13, .10, .075), smoothstep(.6, .8, cloudy(p * .03 + 5.)) * .5); rough = mix(.62, .38, over); s.scatter = vec3(.03); }
    else if (kind > 2.5) { c = mix(vec3(.075, .060, .048), vec3(.016, .014, .013), smoothstep(.0, .55, x)) * (.7 + .6 * soften(vec2(p.x * .7, p.y * .05))); rough = .30; s.scatter = vec3(.02); }
    else if (kind > 1.5) {
        // Eyes of a man, brown and very wide awake, with a white that has yellowed.
        vec2 e = i.color.xy * 2. - 1.; float r = length(e); if (i.color.w < 0.) r = 1.; float a = atan(e.y, e.x), ray = soften(vec2(a * 14., r * 5.)) * .6 + .4 * soften(vec2(a * 37., r * 11.)); vec3 iris = mix(vec3(.30, .135, .030), vec3(.085, .032, .010), smoothstep(.20, .44, r)) * (.5 + .9 * ray); c = mix(iris, vec3(.018, .010, .007), smoothstep(.41, .47, r)); vec3 ball = mix(vec3(.50, .43, .33), vec3(.40, .17, .11), smoothstep(.55, 1., r) * (.5 + .5 * smoothstep(.5, .7, soften(vec2(a * 9., r * 3.))))); c = mix(c, ball, smoothstep(.47, .53, r));
        float pupil = 1. - smoothstep(.15, .18, r); c = mix(c, vec3(.002), pupil); rough = .045; s.scatter = vec3(.10, .03, .02); c *= mix(1., .28, smoothstep(.05, .75, e.y)); s.emissive += vec3(.9, .55, .25) * i.instance.y * (1. - smoothstep(.36, .48, r)) * (.25 + pupil);
    } else if (kind > .5) {
        // Dark horn, layered like slate, pale where it is chipped, scratched along its length.
        float layer = soften(vec2(p.x * .10 + 2., p.y * .030)), fine = soften(vec2(p.x * .9, p.y * .045)), cloud = cloudy(p * .045), scratch = smoothstep(.045, .0, abs(soften(vec2(p.x * .13 + p.y * .035, p.y * .010 + 3.)) - .5)) * smoothstep(.45, .7, cloudy(p * .02 + 9.)); c = mix(vec3(.012, .0110, .0115), vec3(.052, .046, .042), layer * .6 + .4 * cloud) * (.75 + .5 * fine); c = mix(c, vec3(.105, .082, .058), (1. - smoothstep(.10, .30, x)) * .7); float chip = smoothstep(.35, .95, w + .55 * (cloudy(p * .16) - .5)); c = mix(c, vec3(.20, .165, .125) * (.7 + .5 * fine), chip * .65); c = mix(c, vec3(.14, .125, .11), scratch * .5); rough = mix(.27, .55, chip * .7 + .3 * scratch) + .10 * (cloud - .5); s.scatter = vec3(.03, .02, .012);
    } else {
        // Skin like that of an old man who has never been in the sun: grey, blue in the hollows, red where it is thin, and spotted.
        float cloud = cloudy(p * .030), spots = smoothstep(.63, .72, cloudy(p * .10 + 11.)) * smoothstep(.40, .60, cloudy(p * .021 + 4.)); vec3 grey = mix(vec3(.075, .060, .056), vec3(.190, .152, .132), cloud), red = mix(vec3(.15, .046, .038), vec3(.29, .110, .085), cloud); c = mix(grey, red, smoothstep(.25, .95, x) * .85); c = mix(c, vec3(.085, .052, .038), spots * .55); float vein = smoothstep(.03, .0, abs(soften(p * .036 + 2.5 * soften(p * .012)) - .5)) * smoothstep(.45, .6, cloudy(p * .015 + 8.)); c = mix(c, c * vec3(.62, .72, .92), vein * .55);
        c *= .84 + .20 * fields(p * vec2(.55, .75) + 1.2 * soften(p * .2)); c *= mix(vec3(.44, .30, .29), vec3(1.), smoothstep(0., .60, open)); rough = mix(.42, .58, cloud) + .08 * spots;
    }
    if (back) s.scatter = vec3(.05); s.snow = 0.;
    float height = relief(kind, p, w); vec3 dx = dFdx(i.position), dy = dFdy(i.position); vec3 r1 = cross(dy, n), r2 = cross(n, dx); float area = dot(dx, r1); vec3 slope = ((relief(kind, p + dFdx(p), w) - height) * r1 + (relief(kind, p + dFdy(p), w) - height) * r2) * sign(area); float near = 1. - smoothstep(.0006, .0030, length(dx) + length(dy));
    s.normal = normalize(abs(area) * n - near * slope); s.baseColor = c; s.roughness = clamp(rough + .06 * (1. - near), .05, 1.); s.occlusion = mix(.40, 1., open); s.alpha = 1.;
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
