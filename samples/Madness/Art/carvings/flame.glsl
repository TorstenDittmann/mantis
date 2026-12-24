// A flame as a carver sees it: leaves with a rib and cut edges, that burn from inside. UV: around and along in metres.
//   instance  x how hot, y how far the wind bends it, z its number
void surface(inout Surface s, SurfaceInput i) {
    float up = clamp(i.uv.y / 1.2, 0., 1.), face = max(dot(normalize(i.normal), i.view), 0.), t = i.time + i.instance.z * 9.; float band = noise2(vec2(i.uv.y * 9. - t * 2.6, i.color.r * 40.)), rib = smoothstep(.35, .5, abs(fract((i.uv.y - t * .55) * 7. + i.color.r * 5.) - .5));
    vec3 hot = mix(vec3(1., .50, .12), vec3(.9, .13, .015), clamp(up * 1.15 + .25 * band - .3 * i.color.g, 0., 1.)); float light = (.35 + 1.5 * pow(face, 1.6)) * (1.15 - .75 * up) * (.35 + 1.1 * band) * (1. - .18 * rib);
    s.baseColor = vec3(.10, .03, .01); s.roughness = .5; s.emissive = hot * light * 1.15 * i.instance.x; s.occlusion = 1.;
}
