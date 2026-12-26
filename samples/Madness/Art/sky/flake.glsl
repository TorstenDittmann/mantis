// A flake lets light through, so it is lit from every side. Dust glows most when one looks toward the light.
void surface(inout Surface s, SurfaceInput i) {
    float r = dot(i.uv, i.uv), dust = i.color.y, toward = max(-dot(i.view, sunward.xyz), 0.); s.baseColor = mix(vec3(.90, .93, .97), vec3(.9, .86, .8), dust); s.metallic = 0.; s.roughness = 1.; s.specular = 0.;
    s.normal = normalize(mix(sunward.xyz * .8 + i.view * .5, i.view, dust) + vec3(0., .25, 0.)); s.emissive = (sunshine.rgb * .35 * toward * toward * toward + skylight.rgb * .55 * windborne.w) * (1. - dust) + (skylight.rgb * .8 + sunshine.rgb * .25) * max(i.color.z - 1., 0.); s.alpha = clamp(i.color.x * mix(1.1, .8, dust), 0., 1.) * smoothstep(1., .05, r);
}
