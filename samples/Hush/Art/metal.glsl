// Iron and brass that nobody polished. UV is in meters. The alpha of the vertex color is 1 on an edge.
//   chips  how much rust or tarnish there is, scratches, dust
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
    vec2 uv = i.uv * 2.;
    mat3 to = frame(normalize(i.normal), i.position, i.uv);
    vec4 a = texture(rust, uv), d = texture(rustdata, uv);
    float edge = i.color.a, k = smoothstep(.5, .7, cloud(i.uv * 13. + 5.) + .35 * (a.a - .5) + chips.x - .35 * edge);
    s.baseColor = mix(s.baseColor * (.75 + .5 * cloud(i.uv * 31.)), a.rgb * .5, k);
    s.metallic = mix(s.metallic, .15, k);
    s.roughness = clamp(mix(s.roughness + .25 * cloud(i.uv * 47.) - .1 * edge, .92, k), .12, 1.);
    vec2 bump = (d.xy * 2. - 1.) * (.25 + .8 * k);
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= mix(1., d.w, k);
    // The vertex keeps its wear there, and a solid surface leaves no hole in a saved picture.
    s.alpha = 1.;
}
