// Rain on a window at night. Drops sit still and now and then one runs down. UV is in meters with V down.
//   tempest time, how bright the sky behind is now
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
    vec2 uv = i.uv;
    mat3 to = frame(normalize(i.normal), i.position, uv);
    vec2 slope = vec2(0.);
    float wet = 0.;
    for (int layer = 0; layer < 2; layer++) {
        float cells = layer == 0 ? 42. : 90.;
        vec2 q = uv * cells, id = floor(q), f = fract(q) - .5;
        float own = hash21(id + float(layer) * 31.), size = .12 + .3 * own * own;
        f -= .25 * (vec2(hash21(id + 5.), hash21(id + 8.)) - .5);
        float inside = smoothstep(size, size * .6, length(f)) * step(.45, own);
        slope += f / max(size, .01) * inside;
        wet = max(wet, inside);
    }
    // Runs follow each other down a crooked way.
    float lane = floor(uv.x * 26.), own = hash21(vec2(lane, 3.)), x = fract(uv.x * 26.) - .5 + .22 * sin(uv.y * 21. + own * 40.) + .1 * sin(uv.y * 53. + own * 9.);
    float y = fract(uv.y * .55 - tempest.x * (.06 + .16 * own) + own * 7.), trail = smoothstep(.16, .05, abs(x)) * smoothstep(.0, .12, y) * smoothstep(1., .82, y) * step(.35, own);
    slope.x += x * 5. * trail;
    wet = max(wet, trail * .8);
    float grime = cloud(uv * 3.) * .5 + .5 * smoothstep(.55, 1., noise2(uv * 11.));
    s.baseColor = vec3(.03, .035, .04);
    s.alpha = .10 + .28 * wet + .16 * grime * grime;
    s.roughness = mix(.06 + .3 * grime, .04, wet);
    s.metallic = 0.;
    s.normal = normalize(to * vec3(slope.x * .7, -slope.y * .7, 1.));
    s.emissive = vec3(.55, .68, 1.) * tempest.y * (.012 + .05 * wet * (.5 - .5 * clamp(slope.y, -1., 1.)) + .02 * grime);
}
