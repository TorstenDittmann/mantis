// Hard snow cut with a saw: walls, blocks, mounds and banks. UV is in metres, so the grain stays on a block that is carried. The alpha of the vertex colour is 1 on edges.
//   cut   how deep the marks of the saw are, grains that sparkle, how blue the joints shine, how dirty
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); vec2 q = i.uv;
    if (dot(n, i.view) < 0.) n = -n;
    float far = distance(i.position, cameraPosition()), near = 1. - smoothstep(4., 14., far), edge = clamp(i.color.a, 0., 1.);
    vec3 right = normalize(abs(n.y) > .9 ? cross(n, vec3(0., 0., 1.)) : cross(vec3(0., 1., 0.), n)), up = cross(n, right);
    // Packed grains, and shallow pits where some of them fell out.
    vec4 broad = texture(crust, q * .37);
    vec2 slope = (broad.rg - .5) * .9; const vec2 e = vec2(.35, 0.); vec2 g = q * 150., h = q * 47.;
    slope += (vec2(noise2(g + e) - noise2(g - e), noise2(g + e.yx) - noise2(g - e.yx)) * .30 + vec2(noise2(h + e) - noise2(h - e), noise2(h + e.yx) - noise2(h - e.yx)) * .34) * near;
    float grain = noise2(g) * .5 + noise2(h) * .5, pit = smoothstep(.66, .86, noise2(mat2(.80, .60, -.60, .80) * q * 31. + 4.1 + (noise2(q * 73.) - .5) * 1.4) * .5 + noise2(mat2(.34, -.94, .94, .34) * q * 67. + 1.7) * .5) * near * .6;
    // The saw left long strokes on the sides, slightly slanted and never quite parallel.
    float side = 1. - smoothstep(.5, .85, abs(n.y)), across = q.y + .10 * q.x, k = 62.;
    float stroke = noise2(vec2(across * k, q.x * .45)) - noise2(vec2(across * k + .7, q.x * .45));
    slope.y += stroke * cut.x * 1.1 * side * (1. - smoothstep(8., 26., far));
    // White. Light that went through the snow comes back blue only from the joints and from the bottom of a cut.
    float deep = clamp(edge * edge * .75 + smoothstep(.1, .7, stroke) * side * cut.x * .35 + pit * .25, 0., 1.) * cut.z;
    vec3 color = vec3(.875, .89, .905) * (.955 + .06 * cloud(q * 3.1) + .05 * (grain - .5) * near);
    color = mix(color, vec3(.60, .725, .84), deep * .62);
    color = mix(color, vec3(.45, .40, .34), cut.w * smoothstep(.55, .85, cloud(q * 3.)) * .5);
    vec2 cell = floor(q * 420.); float spark = hash21(cell + floor(n.xz * 3.) * 17.3);
    vec3 turn = normalize(vec3(hash21(cell + 3.1), hash21(cell.yx + 5.7), hash21(cell + 9.2)) * 2. - 1.);
    s.baseColor = color;
    s.normal = normalize(n + right * slope.x * .55 + up * slope.y * .55);
    s.roughness = .82;
    if (spark > .988 && far < 6.) { s.normal = normalize(n + turn * .9); s.roughness = .12; s.specular = 1.; }
    s.scatter = vec3(.30, .42, .55) * cut.z;
    s.occlusion *= mix(1., .72, max(edge * .8, pit));
    s.metallic = 0.;
    s.alpha = 1.;
}
