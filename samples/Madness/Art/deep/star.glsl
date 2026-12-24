// A star in the roof of the round vault: a piece of clear stone, cut with a ridge along every ray. It drinks light and gives it back for a while.
// Colour of the instance: the tone of its glow, and how brightly it glows now.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); float cloudy = noise2(i.position.xz * 31. + i.position.y * 17.), lit = i.instance.a;
    s.baseColor = vec3(.42, .47, .50) * (.6 + .5 * cloudy); s.metallic = 0.; s.roughness = .12 + .25 * cloudy; s.specular = 1.;
    // The middle holds the light longest.
    s.emissive = i.instance.rgb * lit * (.35 + 1.4 * pow(clamp(1. - i.color.r, 0., 1.), 1.6)) * (.75 + .5 * cloudy);
    s.normal = n; s.occlusion = 1.; s.alpha = 1.;
}
