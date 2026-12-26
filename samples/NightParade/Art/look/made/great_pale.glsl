// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of Satori: old, thin and pale, with blood where the cold bites. Vertex color: x how much blood, y how open to the light, z what it is, w how much hair grows over it (below 0: wet).
float cloudy(vec2 p) { mat2 r = mat2(.8, .6, -.6, .8); return .5 * soften(p) + .3 * soften(r * p * 2.03 + 3.1) + .2 * soften(r * r * p * 4.1 + 7.7); }
float fields(vec2 p) {
    vec2 cell = floor(p), f = fract(p); float a = 9., b = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)); vec2 h = fract(sin(vec2(dot(cell + o, vec2(127.1, 311.7)), dot(cell + o, vec2(269.5, 183.3)))) * 43758.5453); float d = length(o + .1 + .8 * h - f); if (d < a) { b = a; a = d; } else b = min(b, d); }
    return smoothstep(-.1, .42, b - a);
}
float creases(vec2 p) { return .55 * abs(soften(p * vec2(1., 2.6)) - .5) + .45 * abs(soften(p.yx * vec2(1.6, 2.9) + 7.3) - .5); }
// p is in millimetres.
float relief(float kind, vec2 p) { if (kind > .5) return 0.; return .00032 * creases(p * .22) + .00020 * creases(p * .62) + .00007 * fields(p * vec2(.85, 1.15) + 1.2 * soften(p * .3)); }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5); vec2 p = i.uv * 1000.; vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n;
    vec3 c; s.metallic = 0.; float rough = .55, open = clamp(i.color.y, 0., 1.); s.scatter = vec3(.45, .22, .16);
    if (kind > 5.5) {
        // Moss
        c = mix(vec3(.030, .045, .012), vec3(.16, .22, .055), i.color.x) * (.6 + .8 * i.color.y); rough = .85; s.scatter = vec3(.10, .16, .03);
    } else if (kind > 4.5) { c = mix(vec3(.15, .040, .040), vec3(.34, .13, .125), i.color.y); rough = .30; }
    else if (kind > 2.5) {
        // Teeth, brown and worn
        float up = i.color.x; c = mix(vec3(.17, .095, .045), vec3(.50, .42, .29), smoothstep(.02, .6, up + .25 * soften(p * .9) - .1)) * (.7 + .5 * i.color.w); rough = .33; s.scatter = vec3(.1);
    } else if (kind > 1.5) {
        // Eyes that a white veil has closed. One sees that there was an iris once.
        vec2 e = i.color.xy * 2. - 1.; float r = length(e); if (i.color.w < 0.) r = 1.; float a = atan(e.y, e.x);
        float vein = smoothstep(.10, .0, abs(soften(vec2(a * 5., r * 9.)) - .5)) * smoothstep(.62, .95, r); vec3 white = mix(vec3(.42, .37, .30), vec3(.38, .10, .07), vein * .7 + .25 * smoothstep(.75, 1., r));
        vec3 iris = mix(vec3(.25, .30, .32), vec3(.38, .42, .42), soften(vec2(a * 9., r * 5.))) * mix(1., .55, smoothstep(.42, .53, r)); c = mix(iris, white, smoothstep(.51, .57, r)); float pupil = 1. - smoothstep(.13, .26, r); c = mix(c, vec3(.50, .54, .54), pupil * .75 * (.6 + .4 * soften(e * 9.)));
        rough = .07; s.scatter = vec3(.35, .30, .26);
    } else if (kind > .5) {
        c = mix(vec3(.21, .155, .095), vec3(.38, .31, .20), i.color.x) * (.75 + .5 * soften(vec2(p.x * .9, p.y * .08))); rough = .40; s.scatter = vec3(.12, .08, .04);
    } else {
        float blood = clamp(i.color.x, 0., 1.), cloud = cloudy(p * .055), under = clamp(i.color.w, 0., 1.);
        c = mix(vec3(.31, .225, .180), vec3(.42, .325, .265), cloud); c = mix(c, vec3(.46, .155, .115), smoothstep(.12, 1., blood + .25 * (cloudy(p * .16 + 9.) - .5)) * .85);
        // Blue under the skin, and the brown spots of age.
        c = mix(c, vec3(.25, .27, .30), .55 * smoothstep(.055, .0, abs(cloudy(p * vec2(.045, .030) + 40.) - .5)) * (1. - blood)); float spot = smoothstep(.60, .86, soften(p * .085 + 21.) + .16 * (soften(p * .55) - .5)); c = mix(c, vec3(.20, .115, .070), spot * .55);
        c *= .88 + .15 * fields(p * vec2(.85, 1.15) + 1.2 * soften(p * .3)); c *= mix(vec3(.38, .22, .19), vec3(1.), smoothstep(0., .75, open)); c = mix(c, vec3(.33, .295, .255), under * .85);
        float wet = smoothstep(.15, .85, -i.color.w + .25 * (soften(p * .5) - .5)); c = mix(c, vec3(.13, .030, .030) * mix(.15, 1., open), wet); rough = mix(.50, .66, cloud) + .12 * under; rough = mix(rough, .26, wet);
    }
    if (back) s.scatter = vec3(.05); // The engine lets red light run round the other side of a sheet, and only green and blue would be left here.
    s.snow = 0.; // It is warm.
    float height = relief(kind, p); vec3 dx = dFdx(i.position), dy = dFdy(i.position); vec3 r1 = cross(dy, n), r2 = cross(n, dx); float area = dot(dx, r1); vec3 slope = ((relief(kind, p + dFdx(p)) - height) * r1 + (relief(kind, p + dFdy(p)) - height) * r2) * sign(area); float near = 1. - smoothstep(.0003, .0014, length(dx) + length(dy));
    s.normal = normalize(abs(area) * n - near * slope); s.baseColor = c; s.roughness = clamp(rough + .06 * (1. - near), .05, 1.); s.occlusion = mix(.25, 1., open); s.alpha = 1.;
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
