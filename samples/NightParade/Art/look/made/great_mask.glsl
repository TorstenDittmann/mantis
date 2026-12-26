// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of Sarugami: a face as red as old lacquer that three hundred years of hands have polished, and dark leather on hands and feet. Vertex color: x how red, y how open to the light, z what it is, w how much hair grows over it (below 0: wet).
float cloudy(vec2 p) { mat2 r = mat2(.8, .6, -.6, .8); return .5 * soften(p) + .3 * soften(r * p * 2.03 + 3.1) + .2 * soften(r * r * p * 4.1 + 7.7); }
float fields(vec2 p) {
    vec2 cell = floor(p), f = fract(p); float a = 9., b = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)); vec2 h = fract(sin(vec2(dot(cell + o, vec2(127.1, 311.7)), dot(cell + o, vec2(269.5, 183.3)))) * 43758.5453); float d = length(o + .1 + .8 * h - f); if (d < a) { b = a; a = d; } else b = min(b, d); }
    return smoothstep(-.1, .42, b - a);
}
float creases(vec2 p) { return .55 * abs(soften(p * vec2(1., 2.6)) - .5) + .45 * abs(soften(p.yx * vec2(1.6, 2.9) + 7.3) - .5); }
// p is in millimetres.
float relief(float kind, vec2 p) { if (kind > .5) return 0.; return .0011 * creases(p * .11) + .0006 * creases(p * .40) + .00022 * fields(p * vec2(.55, .75) + 1.2 * soften(p * .2)); }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5); vec2 p = i.uv * 1000.; vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n;
    vec3 c; s.metallic = 0.; float rough = .55, open = clamp(i.color.y, 0., 1.); s.scatter = vec3(.42, .12, .07);
    if (kind > 4.5) { c = mix(vec3(.13, .032, .034), vec3(.31, .10, .10), i.color.y); rough = .28; }
    else if (kind > 2.5) {
        // Teeth, brown at the root, and the edge of the long ones worn blank
        float up = i.color.x, crack = smoothstep(.06, .0, abs(soften(vec2(i.uv.x * 900., i.uv.y * 60.)) - .5)); c = mix(vec3(.15, .080, .036), vec3(.58, .49, .34), smoothstep(.02, .60, up + .25 * soften(p * .30) - .1)) * (.75 + .4 * i.color.w); c = mix(c, c * vec3(.6, .48, .36), crack * .5); rough = .26; s.scatter = vec3(.06);
    } else if (kind > 1.5) {
        // Eyes of an ape: amber nearly all over, brown at the rim, and a small tired pupil
        vec2 e = i.color.xy * 2. - 1.; float r = length(e); if (i.color.w < 0.) r = 1.; float a = atan(e.y, e.x), ray = soften(vec2(a * 14., r * 5.)) * .6 + .4 * soften(vec2(a * 37., r * 11.));
        vec3 iris = mix(vec3(.44, .20, .032), vec3(.19, .060, .010), smoothstep(.24, .56, r)) * (.45 + .95 * ray); c = mix(iris, vec3(.028, .014, .009), smoothstep(.53, .62, r)); c = mix(c, vec3(.17, .10, .065), smoothstep(.68, .80, r)); float pupil = 1. - smoothstep(.17, .20, r); c = mix(c, vec3(.002), pupil); rough = .045; s.scatter = vec3(.02); c *= .82 * mix(1., .10, smoothstep(-.12, .55, e.y)); float tear = smoothstep(.10, .03, abs(e.y + .50 - .22 * e.x * e.x)); c = mix(c, vec3(.30, .16, .13), .55 * tear); rough = mix(rough, .02, tear);
        s.emissive += vec3(1., .45, .10) * i.instance.y * (1. - smoothstep(.40, .60, r)) * (.25 + pupil);
    } else if (kind > .5) { c = mix(vec3(.040, .028, .021), vec3(.13, .095, .062), i.color.x) * (.7 + .6 * soften(vec2(p.x * .7, p.y * .05))); rough = .33; s.scatter = vec3(.02); }
    else {
        float red = clamp(i.color.x, 0., 1.), cloud = cloudy(p * .030), under = clamp(i.color.w, 0., 1.), high = smoothstep(.45, 1., open + .3 * (cloudy(p * .07 + 2.) - .5));
        vec3 leather = mix(vec3(.105, .062, .050), vec3(.215, .130, .100), cloud), lac = mix(mix(vec3(.085, .008, .010), vec3(.215, .022, .017), smoothstep(0., .6, high)), vec3(.320, .058, .036), smoothstep(.6, 1., high) * (.25 + .75 * cloud));
        // The red has worn through where hands have touched it, and small scales have come off.
        float worn = smoothstep(.56, .74, cloudy(p * .040 + 31.)), scale = smoothstep(.70, .74, soften(p * .09 + 3. * soften(p * .03)) + .10 * (soften(p * .8) - .5)) * smoothstep(.55, .85, red); c = mix(leather, lac, smoothstep(.40, .74, red + .16 * (cloud - .5)) * (1. - .35 * worn)); c = mix(c, c * vec3(.62, .75, .80) + vec3(.035, .022, .018), scale * .5);
        c *= .86 + .18 * fields(p * vec2(.55, .75) + 1.2 * soften(p * .2)); c *= mix(vec3(.42, .24, .22), vec3(1.), smoothstep(0., .60, open)); c = mix(c, vec3(.075, .056, .042), under * .9);
        float wet = smoothstep(.15, .85, -i.color.w + .25 * (soften(p * .3) - .5)); c = mix(c, vec3(.12, .024, .026) * mix(.15, 1., open), wet); rough = mix(.44, .60, cloud) + .16 * under + .10 * scale - .10 * smoothstep(.6, 1., high) * red; rough = mix(rough, .24, wet);
    }
    if (back) s.scatter = vec3(.05);
    s.snow = 0.; // It is warm.
    float height = relief(kind, p); vec3 dx = dFdx(i.position), dy = dFdy(i.position); vec3 r1 = cross(dy, n), r2 = cross(n, dx); float area = dot(dx, r1); vec3 slope = ((relief(kind, p + dFdx(p)) - height) * r1 + (relief(kind, p + dFdy(p)) - height) * r2) * sign(area); float near = 1. - smoothstep(.0006, .0030, length(dx) + length(dy));
    s.normal = normalize(abs(area) * n - near * slope); s.baseColor = c; s.roughness = clamp(rough + .06 * (1. - near), .05, 1.); s.occlusion = mix(.42, 1., open); s.alpha = 1.;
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
