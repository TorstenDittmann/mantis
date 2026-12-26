// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Water that falls from the dish: clear in the middle, bright at the edges, torn into strings on its way down. UV: around, along.
//   instance: x how torn, y 1 for a wet patch on the ground, z how much of the patch there is
void detailed(inout Surface s, SurfaceInput i) {
    s.metallic = 0.; s.roughness = .04; s.occlusion = 1.; vec3 p = i.position;
    if (i.instance.y > .5) { vec2 q = i.uv * 2. - 1.; float edge = length(q) + .38 * (soften(p.xz * 9.) - .5) + .16 * (soften(p.xz * 31.) - .5), in_ = smoothstep(i.instance.z, i.instance.z - .16, edge); s.baseColor = vec3(.006, .007, .007); s.alpha = in_ * .72; s.roughness = mix(.45, .05, smoothstep(.2, .9, in_)); s.normal = normalize(i.normal); return; }
    float a = i.uv.x * 6.2832, down = p.y * 9. + i.time * 17.; vec2 g = vec2(soften(vec2(sin(a) * 1.7 + 3., down)) - .5, soften(vec2(cos(a) * 1.7 + 7., down * 2.3)) - .5);
    vec3 n = normalize(normalize(i.normal) + vec3(g.x, .5 * (g.x + g.y), g.y) * 1.3); float face = abs(dot(n, i.view)), rim = pow(1. - face, 2.2); float tear = smoothstep(i.instance.x - .12, i.instance.x + .12, soften(vec2(sin(a) * 1.2 + cos(a) * .9 + 5., p.y * 14. + i.time * 26.)) + .25);
    s.normal = n; s.baseColor = mix(vec3(.05, .065, .058), vec3(.34, .38, .37), rim); s.alpha = (.08 + .72 * rim) * tear;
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
