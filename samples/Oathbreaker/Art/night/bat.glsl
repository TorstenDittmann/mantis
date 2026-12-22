// Skin so thin that the moon shows through it.
void surface(inout Surface s, SurfaceInput i) {
    float skin = smoothstep(.08, .2, abs(i.uv.x)); if (dot(i.normal, i.view) < 0.) s.normal = -i.normal;
    s.baseColor = mix(vec3(.030, .024, .022), vec3(.018, .012, .012), skin); s.roughness = .7; s.metallic = 0.; s.translucency = vec3(.09, .035, .03) * skin;
}
