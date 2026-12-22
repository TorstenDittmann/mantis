// A flake lets light through, so it is lit from every side. Dust glows most when one looks toward the light.
void surface(inout Surface s, SurfaceInput i) {
    float r = dot(i.uv, i.uv); float dust = i.color.y, toward = max(-dot(i.view, sun.xyz), 0.); s.baseColor = mix(vec3(.86, .90, .97), vec3(.95, .90, .82) * (.35 + 2.4 * toward * toward * toward), dust); s.metallic = 0.; s.roughness = 1.; s.occlusion = 1.; s.emissive = vec3(0.);
    s.normal = normalize(sun.xyz * .8 + i.view * .5 + vec3(0., .25, 0.)); s.alpha = clamp(i.color.x * 1.15, 0., 1.) * smoothstep(1., .25, r);
}
