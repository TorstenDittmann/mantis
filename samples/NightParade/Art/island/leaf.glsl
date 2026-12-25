// Everything on the sheet of leaves. The vertex color says how open a place is to the sky. The metal of the picture is how thin the leaf is.
void surface(inout Surface s, SurfaceInput i) {
    float open = max(i.color.r, .05), thin = s.metallic;
    s.baseColor *= i.instance.rgb * mix(.72, 1.22, open) / open;
    vec3 n = faceforward(s.normal, -i.view, s.normal);
    s.normal = normalize(n * .75 + i.normal * .65);
    s.occlusion *= mix(.30, 1., open);
    s.translucency = s.baseColor * vec3(1.5, 1.35, .9) * thin * open;
    s.metallic = 0.; s.specular = .22; s.roughness = max(s.roughness, .62); s.alpha = 1.;
    // Far away a wet leaf is smaller than a pixel, and its glint would only flicker.
    s.wet *= 1. - .75 * smoothstep(12., 42., distance(i.position, cameraPosition()));
}
