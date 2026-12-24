// Polished and worn wood for panels, stairs and doors. UV is in meters with the grain along V. The alpha of the vertex
// color is 1 on an edge.
//   look  how much varnish is gone, its gloss, dust, how strong the relief is
// The directions on the surface in which the picture runs right and down, from the change between two pixels.
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    vec2 uv = i.uv;
    mat3 to = frame(normalize(i.normal), p, uv);
    float near = 1. - smoothstep(3., 7., distance(p, cameraPosition()));
    // The grain of the picture runs along its width.
    vec2 q = vec2(uv.y, -uv.x) / .8;
    vec4 a = texture(grain, q), d = texture(graindata, q);
    float blot = cloud(uv * vec2(3.1, .9) + 13.), edge = i.color.a;
    float worn = smoothstep(.55, .95, edge * .8 + .5 * noise2(uv * vec2(23., 9.)) - .1);
    float bare = smoothstep(.5, .62, cloud(uv * vec2(6., 1.6) + 31.) + .25 * (a.a - .5) + .3 * worn + look.x - .3);
    vec3 veins = mix(vec3(dot(a.rgb, vec3(.3, .6, .1))), a.rgb, .3);
    vec3 color = s.baseColor * veins * (.45 + veins) * 1.15 * (.75 + .45 * blot) * mix(.7, 1., smoothstep(.08, .45, a.a));
    color = mix(color, color * 1.5 + vec3(.004, .003, .002), max(bare * .5, worn * .4));
    vec2 bump = vec2(-(d.y * 2. - 1.), d.x * 2. - 1.) * look.w;
    float rough = mix(look.y + .22 * (1. - blot) + .25 * (d.z - .6), .72, bare);
    // Scratches catch the light, and dust lies on whatever looks up.
    float scratch = smoothstep(.83, .93, noise2(mat2(.94, .34, -.34, .94) * uv * vec2(170., 6.))) * near;
    rough += .2 * scratch;
    float dust = smoothstep(.75, .98, i.normal.y) * look.z * (.55 + .6 * cloud(p.xz * 6.)) * (1. - .75 * worn);
    color = mix(color, vec3(.2, .18, .15), clamp(dust, 0., 1.) * .6);
    rough = mix(rough, .95, clamp(dust, 0., 1.) * .8);
    s.baseColor = color;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= mix(1., d.w, .8);
    s.roughness = clamp(rough, .14, 1.);
    // The vertex keeps its wear there, and a solid surface leaves no hole in a saved picture.
    s.alpha = 1.;
}
