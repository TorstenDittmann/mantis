// Grass, flowers and ferns. leaf.x bends the lighting towards that of the ground, so a meadow is as bright as the slope it
// grows on. leaf.y is how much the vertex alpha, which holds how open a place is, darkens the roots.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor *= i.instance.rgb;
    s.normal = normalize(mix(faceforward(i.normal, -i.view, i.normal), vec3(0., 1., 0.), leaf.x));
    s.occlusion *= mix(1., i.color.a, leaf.y);
    s.metallic = 0.;
    s.alpha = 1.;
}
