// A knotted carpet: a field of small figures, a medallion and three borders, drawn from the place on the carpet. UV runs in
// meters from its middle. The vertex color is its ground.
//   halves half its width and length in meters, 1 for a runner without a medallion
//   figuresrgb of the figures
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

float petal(vec2 p, float n, float r) { float a = atan(p.y, p.x), l = length(p); return smoothstep(.012, -.012, l - r * (.62 + .38 * cos(a * n))); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    vec2 uv = i.uv;
    mat3 to = frame(normalize(i.normal), p, uv);
    float near = 1. - smoothstep(2.5, 6., distance(p, cameraPosition()));
    // Knots make every line a little ragged.
    vec2 k = uv + .004 * (vec2(noise2(uv * 90.), noise2(uv * 90. + 5.)) - .5);
    vec2 rim = halves.xy - abs(k);
    float inside = min(rim.x, rim.y), along = rim.x < rim.y ? k.y : k.x;
    vec3 ground = s.baseColor, figure = figures.rgb, dark = ground * .28 + vec3(.004), gold = vec3(.33, .2, .07);
    // The field: a trellis with a flower at every crossing.
    vec2 cell = vec2(.34, .34), g = fract(k / cell + .5) - .5, h = fract(k / cell) - .5;
    vec3 color = ground;
    float vine = smoothstep(.035, .02, abs(abs(g.x) + abs(g.y) - .5));
    color = mix(color, dark, vine * .8);
    color = mix(color, figure, petal(g * cell, 6., .062));
    color = mix(color, gold, petal(g * cell, 4., .03));
    color = mix(color, gold * .8, petal(h * cell, 4., .05));
    color = mix(color, dark, petal(h * cell, 8., .022));
    if (halves.z < .5) {
        vec2 m = k / min(halves.x, halves.y);
        float a = atan(m.y, m.x), r = length(m * vec2(1., .8)), star = r - .52 * (1. + .09 * cos(a * 16.));
        color = mix(color, mix(dark, figure, petal(fract(m * 5.) - .5, 5., .32)), smoothstep(.01, -.01, star));
        color = mix(color, gold, smoothstep(.018, .008, abs(star + .03)));
        color = mix(color, ground * 1.25, smoothstep(.01, -.01, r - .3 * (1. + .12 * cos(a * 8.))));
        color = mix(color, gold, petal(m * .7, 8., .16));
    }
    // Two narrow borders and a wide one with leaves.
    float wide = halves.z < .5 ? .34 : .2;
    if (inside < wide) {
        float t = inside / wide, f = fract(along / .17) - .5;
        color = mix(dark, figure, petal(vec2(f * .17, (t - .5) * wide * .9), 5., .06));
        color = mix(color, gold, petal(vec2((fract(along / .17 + .5) - .5) * .17, (t - .5) * wide * .9), 4., .035));
        color = mix(color, gold * .9, step(abs(t - .16), .035) + step(abs(t - .84), .035));
        color = mix(color, ground, step(t, .1) + step(.9, t));
    }
    vec4 a = texture(pile, uv * 1.6), d = texture(piledata, uv * 1.6);
    float worn = smoothstep(.5, .78, cloud(uv * 1.1 + 3.) + .3 * (noise2(uv * 14.) - .5)), old = cloud(uv * .6 + 21.);
    color *= (.6 + .65 * a.r) * (.7 + .5 * old);
    color = mix(color, vec3(.16, .13, .1) * a.rgb * 1.3, worn * .65);
    float knots = .8 + .2 * sin(uv.x * 900.) * sin(uv.y * 900.);
    color *= mix(1., knots, near * .5);
    s.baseColor = color;
    vec2 bump = (d.xy * 2. - 1.) * 1.2;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    // Wool glows a little at its edges.
    float glow = pow(1. - clamp(dot(normalize(i.normal), i.view), 0., 1.), 3.);
    s.baseColor += color * glow * .8;
    s.occlusion *= .5 + .5 * d.w;
    s.roughness = .96;
    // The vertex keeps its wear there, and a solid surface leaves no hole in a saved picture.
    s.alpha = 1.;
}
