//+ lib.glsl
// The land beyond the close one.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); s.baseColor = distant(i.color.rgb, p, n, SIDES(rock, p, n, 19.), SIDES(rock, p, n, 83.)); s.roughness = .92; s.metallic = 0.; s.specular = .3; s.alpha = 1.;
}
