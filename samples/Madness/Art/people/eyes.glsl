// A wet ball in the shade of the lids. look.x is how bloodshot it is.
void surface(inout Surface s, SurfaceInput i) {
    vec3 c = texture(ball, i.uv).rgb; float white = smoothstep(.45, .75, min(c.r, min(c.g, c.b)) / max(c.r, .01)) * smoothstep(.2, .5, c.r);
    c = mix(c, c * vec3(1., .72, .68), white * look.x);
    s.baseColor = c * mix(vec3(.40, .33, .31), vec3(.80), smoothstep(0., .45, i.color.r));
    s.roughness = .06;
    s.metallic = 0.;
    s.occlusion = mix(.3, 1., smoothstep(0., .5, i.color.r));
}
