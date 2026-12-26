// The hands of the lady of the silk house. They have not seen the sun, and they are smooth and dry, with nails that are a little too long. The vertices are those of drowned.glsl.
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (cloud(p.xz) + cloud(p.yz + 3.7) + cloud(p.xy + 9.1)) / 3.; }
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b, broad = cloud3(p * 15.), fine = cloud3(p * 120. + 5.), edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.);
    vec3 color = mix(vec3(.40, .31, .27), vec3(.46, .37, .32), broad); color = mix(color, vec3(.42, .20, .17), .30 * edge + .18 * hollow); color *= mix(.90, 1.04, fine); float rough = mix(.50, .42, broad), high = cloud3(p * 240.) * .5;
    if (paint > .55) { float t = (paint - .55) / .45; color = mix(vec3(.36, .22, .19), vec3(.55, .48, .40), smoothstep(.70, .95, t)); rough = .22; }
    s.alpha = 1.; s.metallic = 0.; s.snow = 0.; s.scatter = vec3(.12, .045, .028); s.translucency = vec3(.05, .016, .010) * edge;
    vec3 dx = dFdx(i.position), dy = dFdy(i.position); float d = dot(cross(dx, dy), n); vec3 b = dFdx(high) * cross(dy, n) + dFdy(high) * cross(n, dx); s.normal = normalize(n - b * .0005 * sign(d) / max(abs(d), 1e-10));
    s.baseColor = color; s.roughness = rough; s.occlusion = mix(.3, 1., smoothstep(0., .85, open)); s.specular = mix(.5, 1., open);
}
