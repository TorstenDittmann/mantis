// The plumage of a raven: black, with a blue sheen where the light grazes it.
//   vertex color  x light that reaches the point, z a number for the feather, above .95 for beak and claws
//   uv            across a feather from -1 to 1, and along it
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float graze = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.5), horn = step(.95, i.color.z), away = distance(i.position, cameraPosition()), close = smoothstep(9., 2., away);
    float shaft = smoothstep(.10, .02, abs(i.uv.x)) * step(.001, i.uv.y), barbs = noise2(vec2(i.uv.y * 90. + abs(i.uv.x) * 14., i.uv.x * 3. + i.color.z * 17.)) * step(.001, i.uv.y);
    vec3 color = plume.rgb * (.65 + .7 * i.color.z) * (1. + close * (.5 * barbs - .25 + .8 * shaft)) + lustre.rgb * graze * (1. - horn);
    s.baseColor = mix(color, vec3(.013, .012, .013), horn); s.alpha = 1.; s.metallic = 0.; s.roughness = mix(plume.w + .18 * barbs * close, lustre.w, horn); s.normal = n; s.occlusion = i.color.x;
}
