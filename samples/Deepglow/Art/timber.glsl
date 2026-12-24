// Old boards. UV runs in meters, U along the grain.
//   wood  length of a repeat, how dark it is, how damp, relief
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv.yx / wood.x;
    vec3 a = texture(grain, uv).rgb, d = texture(graindata, uv).rgb;
    mat3 to = frame(normalize(i.normal), i.position, uv);
    float dirt = noise2(i.uv * 1.3 + 4.) * .6 + noise2(i.uv * 5.) * .4;
    vec3 tone = mix(vec3(.21, .135, .078), vec3(.17, .15, .125), smoothstep(.3, .7, dirt)) * i.color.rgb;
    s.baseColor = tone * a.r / .3 * wood.y * mix(.7, 1.1, dirt);
    s.roughness = mix(clamp(d.z, .55, 1.), .3, wood.z * smoothstep(.5, .75, dirt));
    s.normal = normalize(to * vec3((d.x * 2. - 1.) * wood.w, (1. - d.y * 2.) * wood.w, 1.));
    s.occlusion *= a.b;
    s.alpha = 1.;
}
