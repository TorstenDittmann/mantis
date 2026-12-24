// A wet ball in the shade of the lids.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor = texture(ball, i.uv).rgb * mix(vec3(.62, .55, .52), vec3(.95), smoothstep(0., .35, i.color.r));
    s.roughness = .07;
    s.metallic = 0.;
    s.occlusion = mix(.4, 1., smoothstep(0., .4, i.color.r));
}
