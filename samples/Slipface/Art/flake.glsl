// Grains of sand that become flakes of snow.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor = mix(vec3(.75, .54, .34), vec3(.88, .90, .94), cold.x);
    s.normal = normalize(i.view + sunward.xyz);
    s.roughness = 1.;
    s.metallic = 0.;
    s.alpha = i.color.a;
}
