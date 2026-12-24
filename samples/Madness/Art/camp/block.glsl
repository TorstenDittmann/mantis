// Hard snow cut with a saw: walls, blocks, mounds and banks. UV is in metres, the alpha of the vertex colour 1 on edges.
//   cut   how deep the marks of the saw are, grains that sparkle, how blue the hollows shine, how dirty
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
vec3 slopes(vec3 p, vec3 n, float size, out vec4 seen) {
    vec3 w = abs(n); w = w * w * w; w /= w.x + w.y + w.z; vec3 q = p / size;
    vec4 cx = texture(grain, q.zy), cy = texture(grain, q.xz), cz = texture(grain, q.xy);
    vec4 dx = texture(graindata, q.zy), dy = texture(graindata, q.xz), dz = texture(graindata, q.xy);
    seen = cx * w.x + cy * w.y + cz * w.z;
    return w.x * vec3(0., dx.yx * 2. - 1.) + w.y * vec3(dy.x * 2. - 1., 0., 1. - dy.y * 2.) + w.z * vec3(dz.xy * 2. - 1., 0.);
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = i.position; vec4 a, b;
    if (dot(n, i.view) < 0.) n = -n;
    vec3 bump = slopes(p, n, 1.3, a) * .9 + slopes(p, n, .31, b) * .55;
    // The saw left strokes, slightly slanted and never quite parallel.
    float side = 1. - smoothstep(.5, .85, abs(n.y));
    float along = dot(p, normalize(vec3(-n.z, .22, n.x) + .001)), across = p.y + .16 * along;
    float stroke = noise2(vec2(across * 46., along * 1.6)) - noise2(vec2(across * 46. + .6, along * 1.6));
    bump.y += stroke * cut.x * side;
    float high = a.a * .6 + b.a * .4, hollow = smoothstep(.55, .2, high) + .5 * smoothstep(.0, .4, stroke) * side * cut.x;
    vec3 color = mix(vec3(.84, .875, .91), vec3(.62, .73, .84), clamp(hollow * .6 * cut.z, 0., 1.));
    color *= .93 + .12 * cloud(p.xz * 1.1 + p.y * .7);
    color = mix(color, vec3(.45, .40, .34), cut.w * smoothstep(.55, .85, cloud(p.xz * 3. + p.y * 2.)) * .5);
    vec3 cell = floor(p * 260.); float spark = hash21(cell.xy + cell.z * 17.3);
    vec3 turn = normalize(vec3(hash21(cell.yz + 3.1), hash21(cell.zx + 5.7), hash21(cell.xy + 9.2)) * 2. - 1.);
    float far = distance(p, cameraPosition());
    s.baseColor = color;
    s.normal = normalize(n + bump * .75);
    s.roughness = .78;
    if (spark > .985 && far < 7.) { s.normal = normalize(n + turn * .9); s.roughness = .12; s.specular = 1.; }
    s.scatter = vec3(.35, .55, .8) * cut.z;
    s.occlusion *= mix(.75, 1., high);
    s.metallic = 0.;
    s.alpha = 1.;
}
