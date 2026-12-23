// The yard: grass and moss beside a trodden path of soil and gravel.
#define GROUND 1.7
#define SOIL 1.3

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
    vec2 uv = p.xz, dx = dFdx(uv), dy = dFdy(uv);
    mat3 to = frame(normalize(i.normal), p, uv);
    float near = 1. - smoothstep(4., 9., distance(p, cameraPosition()));
    float path = abs(p.x - .45 - .35 * sin(p.z * .7)), trodden = 1. - smoothstep(.3, .95, path + .7 * (cloud(uv * 1.6) - .5));
    trodden = max(trodden, 1. - smoothstep(.25, .9, abs(p.z + 3.) + .5 * cloud(uv * 2.)));
    vec3 v = vec3(dot(i.view, to[0]), dot(i.view, to[1]), max(dot(i.view, to[2]), .3));
    vec2 at = uv, slide = -v.xy / v.z * .004 * near;
    float level = 1., k = 0.;
    for (int n = 0; n < 6; n++) {
        float ha = textureGrad(ground, at / GROUND, dx / GROUND, dy / GROUND).a, hb = textureGrad(soil, at / SOIL, dx / SOIL, dy / SOIL).a;
        k = smoothstep(.4, .6, trodden + (hb - ha) * .35);
        if (mix(ha, hb, k) >= level) break;
        level -= 1. / 6.;
        at += slide;
    }
    vec4 a = textureGrad(ground, at / GROUND, dx / GROUND, dy / GROUND), da = textureGrad(grounddata, at / GROUND, dx / GROUND, dy / GROUND);
    vec4 b = textureGrad(soil, at / SOIL, dx / SOIL, dy / SOIL), db = textureGrad(soildata, at / SOIL, dx / SOIL, dy / SOIL);
    float green = smoothstep(.3, .65, cloud(uv * 1.15 + 8.) + .25 * (a.a - .5));
    a.rgb = mix(a.rgb * vec3(.75, .72, .6), dot(a.rgb, vec3(.3, .6, .1)) * vec3(.62, .85, .28), green * .85);
    vec3 color = mix(a.rgb, b.rgb * vec3(.85, .78, .66), k) * (.7 + .5 * cloud(uv * .7 + 3.));
    vec4 data = mix(da, db, k);
    vec2 bump = (data.xy * 2. - 1.) * 1.4;
    s.baseColor = color;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= data.w;
    s.roughness = clamp(data.z + .1, .6, 1.);
}
