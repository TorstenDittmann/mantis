// A propeller that turns too fast to see: a grey veil, two broad ghosts of the blades that creep around, and painted ends that make a ring.
void surface(inout Surface s, SurfaceInput i) {
    float r = length(i.uv), a = atan(i.uv.y, i.uv.x), ghost = pow(abs(cos(a)), 7.) + .45 * pow(abs(cos(a * 1. + 1.1)), 12.), blade = smoothstep(.05, .20, r) * smoothstep(1., .94, r) * (1.15 - .75 * r);
    float ring = smoothstep(.90, .93, r) * smoothstep(.99, .97, r);
    s.baseColor = mix(vec3(.16, .165, .175), vec3(.55, .20, .06), ring); s.roughness = .45; s.metallic = 0.; s.specular = .5;
    s.alpha = clamp(blade * mix(.6, .10 + .22 * ghost, i.instance.x) + ring * .10, 0., 1.) + smoothstep(.075, .06, r);
}
