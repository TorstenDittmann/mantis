// Velvet that hung in the same window for decades: faded on the folds, moth-eaten and dusty. The
// alpha of the vertex color is 1 on the ridge of a fold. UV is in meters.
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
    vec3 n = normalize(i.normal);
    if (dot(n, i.view) < 0.) n = -n;
    vec2 uv = i.uv;
    mat3 to = frame(n, i.position, uv);
    vec4 a = texture(pile, uv * 1.3), d = texture(piledata, uv * 1.3);
    float ridge = i.color.a, old = cloud(uv * vec2(3., .8) + 9.);
    float eaten = smoothstep(.72, .95, cloud(uv * vec2(7., 5.)) + .25 * noise2(uv * 40.));
    vec3 color = s.baseColor * (.45 + .8 * a.r) * (.6 + .6 * old);
    color = mix(color, color * 1.9 + vec3(.018, .014, .01), smoothstep(.55, 1., ridge) * (.4 + .5 * old));
    color *= 1. - .6 * eaten;
    float glow = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.5);
    s.baseColor = color * (1. + 2.2 * glow);
    vec2 bump = (d.xy * 2. - 1.) * .7;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= .35 + .65 * ridge;
    s.roughness = .9;
    s.translucency = s.baseColor * .12;
    // The vertex keeps its wear there, and a solid surface leaves no hole in a saved picture.
    s.alpha = 1.;
}
