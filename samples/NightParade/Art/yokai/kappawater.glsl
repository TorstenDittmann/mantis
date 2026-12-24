// The water in the dish: dark, still, and deeper than the bone below it. The place in the dish is in UV, from -1 to 1.
//   instance: x how full, y how much it trembles, z a number of its own
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = i.uv; float r = length(q), t = i.time; float shake = i.instance.y; vec2 g = vec2(0.);
    for (int k = 0; k < 4; k++) { float a = float(k) * 1.9 + i.instance.z, f = 9. + float(k) * 5.; vec2 d = vec2(cos(a), sin(a)); g += d * cos(dot(q, d) * f + t * (5. + float(k) * 2.3)) * (.006 + .11 * shake) / (1. + float(k)); }
    g += q / max(r, .05) * cos(r * 26. - t * 11.) * .09 * shake;
    // It climbs a little where it touches the bone.
    g += q * smoothstep(.86, 1., r) * .55; vec3 n = normalize(vec3(-g.x, 1., -g.y)); s.normal = normalize(i.normal + vec3(n.x, 0., n.z)); float deep = 1. - r * r; s.baseColor = mix(vec3(.085, .088, .045), vec3(.006, .013, .011), smoothstep(0., .7, deep * i.instance.x)); s.roughness = .03; s.metallic = 0.; s.alpha = 1.; s.occlusion = 1.;
}
