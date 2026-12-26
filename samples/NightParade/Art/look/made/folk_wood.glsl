// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Boxwood that hands and hair have oiled for years. The coordinates run along the comb and up its teeth.
void detailed(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    float grain = soften(uv * vec2(90., 1400.)) * .6 + soften(uv * vec2(260., 3900.)) * .4, warm = soften(uv * 70.);
    s.baseColor = tone.rgb * (.72 + .42 * grain) * mix(vec3(1.), vec3(.62, .46, .34), smoothstep(.45, .9, warm) * .7) * mix(.35, 1., i.color.r);
    s.roughness = tone.w + .14 * (grain - .5);
    s.metallic = 0.;
    s.occlusion = i.color.r;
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
