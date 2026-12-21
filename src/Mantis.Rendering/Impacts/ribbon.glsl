// Trails and ribbons of Mantis.Rendering.ImpactEffects. The CPU writes a camera-facing strip each frame.
// The vertex color holds the linear color, which may exceed 1, and the opacity. uv.x runs across the
// strip from 0 to 1, so the strip is soft at both edges and brightest along its spine.
void unlit(inout Unlit u, SurfaceInput i) {
    float across = i.uv.x * 2. - 1.;
    float edge = clamp(1. - across * across, 0., 1.);
    u.color = i.color.rgb;
    u.alpha = clamp(i.color.a, 0., 1.) * edge;
}
