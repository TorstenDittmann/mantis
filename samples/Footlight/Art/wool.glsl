// Knitted wool: columns of small V-shaped stitches. knit holds the columns, the rows and the depth.
float stitch(vec2 p) {
    float side = fract(p.x) - .5, lean = p.y - abs(side) * 1.25;
    float thread = 1. - pow(abs(fract(lean) - .5) * 2., 2.4), across = 1. - pow(abs(abs(side) - .25) * 4., 2.2);
    float ply = .5 + .5 * sin((lean * 2.6 + side * sign(side) * 5.) * 6.2831);
    return max(0., thread) * max(0., across) * (.88 + .12 * ply);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv * knit.xy;
    float h = stitch(p), near = 1. - smoothstep(.5, 1.6, length(fwidth(p)) * 1.8);
    const float e = .04;
    vec2 slope = vec2(stitch(p + vec2(e, 0.)) - h, stitch(p + vec2(0., e)) - h) / e * knit.xy;
    vec3 a = dFdx(i.position), b = dFdy(i.position);
    vec2 c = dFdx(i.uv), d = dFdy(i.uv);
    float area = c.x * d.y - c.y * d.x;
    vec3 u = (a * d.y - b * c.y) / (abs(area) > 1e-14 ? area : 1e-14), v = (b * c.x - a * d.x) / (abs(area) > 1e-14 ? area : 1e-14);
    vec3 n = normalize(i.normal);
    float deep = .0011 * knit.z * near;
    s.normal = normalize(n - deep * (u * slope.x / max(dot(u, u), 1e-12) + v * slope.y / max(dot(v, v), 1e-12)));
    float fuzz = noise2(i.uv * knit.xy * 5.) * .5 + noise2(i.uv * knit.xy * 13.) * .5, patch_ = noise2(i.uv * knit.xy * .11);
    float graze = pow(1. - max(0., dot(n, i.view)), 3.);
    s.baseColor = yarn.rgb * mix(.8, mix(.34, 1.1, h), near) * (.8 + .4 * fuzz) * (.85 + .3 * patch_) + yarn.rgb * graze * .5 * yarn.w;
    s.roughness = .95;
    s.specular = .35;
    s.occlusion *= mix(1., mix(.45, 1., h), near);
}
