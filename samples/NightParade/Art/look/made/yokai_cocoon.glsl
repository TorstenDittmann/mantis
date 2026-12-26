// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Silk that has been wound round something for years: a felt of threads that cross, with gaps in which it is darker, and dust on what looks up. UV is metres round and up.
float lines(vec2 p, float turn, float fine, float seed, float px) {
    float c = cos(turn), o = sin(turn); vec2 q = vec2(p.x * c + p.y * o, p.y * c - p.x * o); q.y += .012 * soften(vec2(q.x * 3. + seed, q.y * 4.)) ; float n = soften(vec2(q.x * 3.2 + seed * 7., q.y * fine + seed * 31.)), one = smoothstep(.42, .80, n);
    return mix(one, .22, smoothstep(.25, .9, px * fine));
}
float felt(vec2 p, float px) {
    float h = .40 * lines(p, .06, 900., 1., px); h = max(h, .55 * lines(p, -.10, 700., 2., px)); h = max(h, .65 * lines(p, .34, 620., 3., px)); h = max(h, .74 * lines(p, -.42, 520., 4., px)); h = max(h, .84 * lines(p, .16, 380., 5., px)); return max(h, lines(p, -.24, 240., 6., px) * .95);
}
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; vec3 n = normalize(i.normal); float px = max(length(dFdx(p)), length(dFdy(p))), h = felt(p, px), broad = soften(p * vec2(4., 6.)), stain = soften(p * vec2(2.3, 1.4) + 9.), dust = smoothstep(.15, .9, n.y) * .5;
    vec3 deep = vec3(.27, .245, .205), silk = mix(vec3(.62, .61, .565), vec3(.74, .735, .69), broad); vec3 color = mix(deep, silk, smoothstep(.02, .62, h)); color *= mix(1., .74, smoothstep(.55, .85, stain)); color = mix(color, vec3(.33, .30, .25), dust);
    vec3 dx = dFdx(i.position), dy = dFdy(i.position); float d = dot(cross(dx, dy), n); vec3 b = dFdx(h) * cross(dy, n) + dFdy(h) * cross(n, dx); float near = 1. - smoothstep(.0012, .006, px); s.normal = normalize(n - b * .0011 * near * sign(d) / max(abs(d), 1e-10));
    s.baseColor = color * i.color.rgb; s.alpha = 1.; s.metallic = 0.; s.snow = 0.; s.roughness = mix(.86, .44, smoothstep(.3, .9, h)); s.specular = .6; s.occlusion = mix(.55, 1., smoothstep(0., .5, h)); s.translucency = vec3(.17, .145, .105); s.scatter = vec3(.03, .025, .018);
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
