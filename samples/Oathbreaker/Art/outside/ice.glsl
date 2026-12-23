// Icicles: clear at the tip, white with trapped air at the root. There is no real transparency, so light from behind is added.
//   vertex color  x light that reaches the point, z a number for the icicle, w 0 at the root and 1 at the tip
//   ice    rgb of thick ice, roughness
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float tip = i.color.w, facing = clamp(dot(n, i.view), 0., 1.), rings = noise2(vec2(p.y * 46., i.color.z * 40.)), air = smoothstep(.35, .8, noise2(p.xy * 60. + p.z * 31.)) * (1. - tip);
    vec3 color = mix(ice.rgb, vec3(.70, .77, .84), .55 * air + .30 * (1. - tip)); color *= .55 + .6 * pow(1. - facing, 1.5);
    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = ice.w + .30 * air; s.occlusion = i.color.x; s.normal = normalize(n + vec3(0., (rings - .5) * .7, 0.) + .15 * (vec3(noise2(p.yz * 90.), 0., noise2(p.yx * 90.)) - .5));
    s.emissive = color * .035 * i.color.x * (.4 + pow(1. - facing, 2.));
}
