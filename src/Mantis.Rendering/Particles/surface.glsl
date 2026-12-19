// The soft round footprint of a particle, glowing or lit. The vertex function hands over the
// color premultiplied by opacity. drift.w mixes from glowing (0) to lit by the scene (1).
void surface(inout Surface s, SurfaceInput i) {
    vec2 o = i.uv * 2. - 1.;
    float r = clamp(1. - dot(o, o), 0., 1.);
    float a = i.color.a;
    vec3 color = a > 1e-5 ? i.color.rgb / a : vec3(0.);
    s.alpha = a * r * r;
    s.baseColor = clamp(color, 0., 1.) * drift.w;
    s.emissive = color * (1. - drift.w);
    s.metallic = 0.;
    s.roughness = 1.;
}
