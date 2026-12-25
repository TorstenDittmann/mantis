float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
// The directions on the surface in which a picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
// Land from afar: one colour, broken by patches, and bare rock with ledges where it is steep.
vec3 distant(vec3 one, vec3 p, vec3 n, vec3 stone, vec3 wide) {
    float patches = cloud(p.xz * .021), ledge = cloud(vec2((p.x + p.z) * .03, p.y * .16 + 2. * patches)); float steep = smoothstep(.90, .74, n.y + .14 * (patches - .5) + .10 * (ledge - .5));
    vec3 crag = mix(stone, wide, .5) * vec3(1.0, .93, .84) * mix(.45, 1.25, ledge) * mix(vec3(1.), min(one * 5., vec3(1.3)), .85); return mix(one * mix(.72, 1.22, patches) * (.7 + 2.4 * stone.g), crag, steep);
}
#define SIDES(map, p, n, size) (texture(map, (p).zy / (size)).rgb * abs((n).x) + texture(map, (p).xz / (size)).rgb * abs((n).y) + texture(map, (p).xy / (size)).rgb * abs((n).z))
