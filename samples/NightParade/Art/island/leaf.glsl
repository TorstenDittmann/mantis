//+ white.glsl
//+ snow.glsl
// Everything on the sheet of leaves. The vertex color says how open a place is to the sky. The metal of the picture is how thin the leaf is.
void surface(inout Surface s, SurfaceInput i) {
    // Only blossoms are this pale. Light goes from petal to petal inside such a crown, and stays white on its way.
    float open = max(i.color.r, .05), thin = s.metallic, bloom = smoothstep(.5, .7, i.instance.b);
    s.baseColor *= i.instance.rgb * mix(mix(.72, 1.02, bloom), 1.22, open) / open; s.occlusion *= mix(mix(.30, .72, bloom), 1., open);
    s.translucency = s.baseColor * mix(vec3(1.5, 1.35, .9), vec3(1.55, 1.42, 1.50), bloom) * thin * mix(open, 1., .5 * bloom);
    s.metallic = 0.; s.specular = .22; s.roughness = max(s.roughness, .62); s.alpha = 1.;
    // Far away a wet leaf is smaller than a pixel, and its glint would only flicker.
    s.wet *= 1. - .75 * smoothstep(12., 42., distance(i.position, cameraPosition()));
    // Snow lies on some leaves and not on others, and rarely on half of one.
    if (night.y > .01 && night.y < .97) { vec3 p = i.position * 1.6; snowed(s, i.position, vec3(i.normal.x, abs(i.normal.y), i.normal.z), .22 + .95 * noise2(p.xz * 6.3 + p.y * 4.1) + .30 * (1. - open), .05); }
}
