//+ lib.glsl
// Boulders. The picture comes from three sides, moss lies on what looks up. Vertex color: light that reaches the place.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), w = abs(n); w *= w; w *= w; w /= w.x + w.y + w.z; const float r = 1. / 1.5; vec4 c = vec4(0.), d = vec4(0.), e; vec3 bend = vec3(0.);
    e = texture(facts, p.zy * r); c += texture(picture, p.zy * r) * w.x; d += e * w.x; e.xy = e.xy * 2. - 1.; bend += w.x * vec3(0., -e.y, e.x);
    e = texture(facts, p.xz * r); c += texture(picture, p.xz * r) * w.y; d += e * w.y; e.xy = e.xy * 2. - 1.; bend += w.y * vec3(e.x, 0., -e.y);
    e = texture(facts, p.xy * r); c += texture(picture, p.xy * r) * w.z; d += e * w.z; e.xy = e.xy * 2. - 1.; bend += w.z * vec3(e.x, -e.y, 0.);
    float wide = cloud(p.xz * .9 + p.y * .7); vec3 color = c.rgb * mix(.55, 1.15, wide) * i.instance.rgb * vec3(.92, .84, .70); float rough = d.b, light = i.color.r * d.a;
    float lies = smoothstep(.34, .60, n.y * .80 + .55 * (cloud(p.xz * 2.6 + p.y) - .5) + .18 * (.5 - c.a) + .06);
    if (lies > 0.) { vec4 m = texture(mossy, p.xz / .8 + p.y * .3); lies = clamp(lies + (m.a - .5) * lies * (1. - lies) * 3., 0., 1.); color = mix(color, m.rgb * mix(.65, 1., wide), lies); rough = mix(rough, .95, lies); bend *= 1. - .5 * lies; light = mix(light, i.color.r * (.45 + .55 * m.a), lies); }
    s.baseColor = color; s.roughness = rough; s.metallic = 0.; s.occlusion *= light; s.normal = normalize(n + bend); s.specular = mix(1., .3, lies); s.alpha = 1.;
}
