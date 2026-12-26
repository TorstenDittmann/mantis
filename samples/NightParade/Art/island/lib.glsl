float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
// The directions on the surface in which a picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
// Round the crater the rock once ran. It cooled in lobes that hang down a slope in bows, and the skin of each lobe lies in ropes. RGB, and in alpha how a bow bends the light up or down.
float molten(vec3 p) { return 1. - smoothstep(95., 150., length(p.xz - vec2(-787., 90.))); }
vec4 lava(vec3 p, float grain, float away) {
    vec2 q = vec2(dot(p.xz, vec2(.8, -.6)), p.y); q += vec2(3., 5.) * (vec2(cloud(q * .11 + 3.), cloud(q * .13 + 19.)) - .5);
    float lobe = cloud(q * vec2(.16, .09)), bow = q.y * .30 + 1.6 * lobe + .55 * cos(q.x * .42 + 6. * lobe), big = fract(bow), rope = fract(bow * 7. + .8 * cos(q.x * 1.9 + floor(bow) * 2.) + 1.2 * cloud(q * .9)), near = 1. - smoothstep(18., 60., away);
    // A lobe is lit on its back and black under its lip, where the next one came out. Only here and there its skin is wrinkled. Everywhere else it is broken and rough.
    float skin = near * smoothstep(.46, .62, cloud(q * .33 + 71.)), chip = cloud(q * 2.6 + 13.), bit = cloud(q * 9.7 + 5.), back = smoothstep(0., .30, big + .22 * (chip - .5)) * (1. - .45 * big), fold = mix(.80, .45 + 2.4 * rope * (1. - rope), skin), crack = 1. - smoothstep(.0, .03, abs(cloud(q * .55 + 7.) + .10 * (bit - .5) - .5)), rust = smoothstep(.60, .76, cloud(q * vec2(.55, .10) + 50.) + .12 * (bit - .5));
    vec3 c = vec3(.045, .048, .055) * (.26 + 1.0 * back) * fold * (.35 + 1.1 * grain) * mix(1., .55 + .9 * bit, near) * (.55 + .9 * chip) * (1. - .55 * crack) * mix(.35, 1., smoothstep(46., 54., length(p.xz - vec2(-787., 90.)))); return vec4(mix(c, c * vec3(2.5, 1.15, .55), .6 * rust), .6 * (.45 - big) + near * (.35 * skin * (.5 - rope) + .9 * (chip - .5) + .7 * (bit - .5)));
}
// Land from afar: one colour, broken by patches, and bare rock with ledges where it is steep. Round the crater that rock is black.
vec3 distant(vec3 one, vec3 p, vec3 n, vec3 stone, vec3 wide) {
    float patches = cloud(p.xz * .021), ledge = cloud(vec2((p.x + p.z) * .03, p.y * .16 + 2. * patches)); float steep = smoothstep(.90, .74, n.y + .14 * (patches - .5) + .10 * (ledge - .5));
    vec3 crag = mix(stone, wide, .5) * vec3(1.0, .93, .84) * mix(.45, 1.25, ledge) * mix(vec3(1.), min(one * 5., vec3(1.3)), .85); crag = mix(crag, lava(p, 1.5 * stone.g, 200.).rgb * 1.2, molten(p)); return mix(one * mix(.72, 1.22, patches) * (.7 + 2.4 * stone.g), crag, steep);
}
#define SIDES(map, p, n, size) (texture(map, (p).zy / (size)).rgb * abs((n).x) + texture(map, (p).xz / (size)).rgb * abs((n).y) + texture(map, (p).xy / (size)).rgb * abs((n).z))
