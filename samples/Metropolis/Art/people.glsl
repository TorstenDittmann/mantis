// The cloth's own tint is in the vertex color, which the engine has applied to the base map. Hair and lashes have gaps in
// their base map, and their cards are seen from both sides.
void surface(inout Surface s, SurfaceInput i) {
    s.metallic = 0.;
    s.roughness = clamp(s.roughness, .2, 1.);
}
