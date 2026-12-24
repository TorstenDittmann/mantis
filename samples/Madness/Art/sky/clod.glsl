// A broken lump of snow: grains, and light that comes through.
void surface(inout Surface s, SurfaceInput i) {
    vec2 g = i.position.xz * 310. + i.position.y * 190.; vec3 n = vec3(noise2(g), noise2(g + 17.), noise2(g + 43.)) - .5; s.normal = normalize(i.normal + n * .7); s.baseColor = vec3(.86, .885, .92); s.metallic = 0.; s.roughness = .85; s.specular = .4; s.occlusion = mix(.45, 1., smoothstep(-.7, .5, i.normal.y));
}
