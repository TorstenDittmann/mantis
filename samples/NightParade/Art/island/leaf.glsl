//+ snow.glsl
// Everything on the sheet of leaves. The vertex color says how open a place is to the sky. The metal of the picture is how thin the leaf is.
void surface(inout Surface s, SurfaceInput i) {
    float open = max(i.color.r, .05), thin = s.metallic;
    // Only blossoms are this pale. Light goes from petal to petal inside such a crown, and stays white on its way.
    float bloom = smoothstep(.5, .7, i.instance.b);
    s.baseColor *= i.instance.rgb * mix(mix(.72, 1.02, bloom), 1.22, open) / open;
    vec3 n = faceforward(s.normal, -i.view, s.normal);
    s.normal = normalize(n * .75 + i.normal * .65);
    // A leaf seen from below or along its edge must not turn its back on the eye, or its gloss grows without end and it burns white.
    float faces = dot(s.normal, i.view); if (faces < .22) s.normal = normalize(s.normal + i.view * (.22 - faces) * 1.05);
    s.occlusion *= mix(mix(.30, .72, bloom), 1., open);
    s.translucency = s.baseColor * mix(vec3(1.5, 1.35, .9), vec3(1.55, 1.42, 1.50), bloom) * thin * mix(open, 1., .5 * bloom);
    s.metallic = 0.; s.specular = .22; s.roughness = max(s.roughness, .62); s.alpha = 1.;
    // Far away a wet leaf is smaller than a pixel, and its glint would only flicker.
    s.wet *= 1. - .75 * smoothstep(12., 42., distance(i.position, cameraPosition()));
    // On leaves it lies on some and not on others, and rarely on half of one.
    if (night.y > .01 && night.y < .97) { vec3 p = i.position * 1.6; snowed(s, i.position, vec3(n.x, abs(i.normal.y), n.z), .22 + .95 * noise2(p.xz * 6.3 + p.y * 4.1) + .30 * (1. - open), .05); }
}
