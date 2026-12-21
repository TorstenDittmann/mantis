// Shock rings of Mantis.Rendering.ImpactEffects. The CPU turns a quad toward the camera each frame and
// writes one instance color: x is the ring radius and z its width, both as fractions of the quad's half
// size, y is the largest bend in screen units and w the remaining strength from 1 to 0. The ring pushes
// the opaque world behind it outward. Away from the ring the coverage falls to zero, so other
// transparent layers behind the quad stay visible.
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 o = i.uv * 2. - 1.;
    float r = length(o);
    float d = (r - i.instance.x) / max(i.instance.z, 1e-3);
    float wave = exp(-4. * d * d) * clamp((1. - r) * 8., 0., 1.);
    vec2 direction = r > 1e-4 ? o / r : vec2(0.);
    // Leading compression and trailing rarefaction: the bend changes sign across the ring.
    vec2 bend = direction * (i.instance.y * i.instance.w * wave * clamp(-d * 1.5, -1., 1.));
    u.color = sceneColor(i.screen + bend);
    u.alpha = clamp(wave * i.instance.w * 3., 0., 1.);
}
