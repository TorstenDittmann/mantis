// Boxwood that hands and hair have oiled for years. The coordinates run along the comb and up its teeth.
void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    float grain = noise2(uv * vec2(90., 1400.)) * .6 + noise2(uv * vec2(260., 3900.)) * .4, warm = noise2(uv * 70.);
    s.baseColor = tone.rgb * (.72 + .42 * grain) * mix(vec3(1.), vec3(.62, .46, .34), smoothstep(.45, .9, warm) * .7) * mix(.35, 1., i.color.r);
    s.roughness = tone.w + .14 * (grain - .5);
    s.metallic = 0.;
    s.occlusion = i.color.r;
}
