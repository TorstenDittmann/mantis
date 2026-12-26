// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Blood that a stream takes along. UV in metres: u down the stream from where it began, v across. Vertex color: w how much of it there is.
float thread(vec2 p, float seed) {
    // Long wisps that the water pulls and folds.
    p.y += .16 * (soften(vec2(p.x * .9, seed)) - .5) + .07 * (soften(p * vec2(2.3, 3.1) + seed) - .5);
    float n = soften(p * vec2(.75, 5.5) + seed * 3.) * .62 + soften(p * vec2(2.1, 15.) + seed) * .38;
    return smoothstep(.035, .0, abs(n - .5)) * smoothstep(.40, .62, soften(p * vec2(.42, 1.7) + seed * 7.));
}
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float share = i.color.a, t = i.time * .62;
    float a = thread(p - vec2(t, 0.), 3.) + .7 * thread(p * 1.4 - vec2(t * 1.25, 0.), 11.), cloud = smoothstep(.50, .85, soften(p * vec2(.55, 1.8) - vec2(t * .55, 0.)));
    s.baseColor = mix(vec3(.33, .010, .006), vec3(.13, .005, .004), cloud * .6); s.roughness = .42; s.metallic = 0.;
    s.alpha = clamp((a * 1.05 + cloud * .30) * share, 0., .92);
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
