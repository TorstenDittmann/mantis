// Paints a container. The instance color is its paint. The picture says where the paint is gone and where letters are.
void surface(inout Surface s, SurfaceInput i) {
    float steel = s.baseColor.r, rust = s.baseColor.g, letters = s.baseColor.b;
    vec3 paint = mix(i.instance.rgb, vec3(.62, .62, .58), letters);
    vec3 iron = mix(vec3(.105, .040, .016), vec3(.20, .085, .032), clamp(steel * 1.6, 0., 1.));
    s.baseColor = mix(paint * steel * 2.1, iron, rust);
    s.metallic = 0.;
}
