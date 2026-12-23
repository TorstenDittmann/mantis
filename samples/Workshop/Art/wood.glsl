// Boards, beams and benches. A planed picture and a weathered one share the relief, wear follows the edges, and each
// use adds its own marks. UV is in meters with the grain along V. The alpha of the vertex color is 1 on an edge.
#define ROUGH .72
#define PLANED .8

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

#ifdef MATERIAL_BENCH
// A short stroke in each cell of a turned grid: the cuts of knives and saws.
float strokes(vec2 p, float cells, float amount, float width) {
    vec2 id = floor(p * cells), q = fract(p * cells) - .5;
    float turn = hash21(id + 3.) * 6.28, c = cos(turn), d = sin(turn);
    q = mat2(c, -d, d, c) * (q - .25 * (vec2(hash21(id), hash21(id + 9.)) - .5));
    float w = width * cells, soft = fwidth(p.x + p.y) * cells;
    return step(1. - amount, hash21(id + 17.)) * (1. - smoothstep(w, w + soft, abs(q.x))) * (1. - smoothstep(.1, .3, abs(q.y))) * min(1., w / soft * 2.);
}
#endif

#if defined(MATERIAL_BENCH) || defined(MATERIAL_FLOOR)
// Drops of paint and glue of different sizes, with a color each.
vec4 drops(vec2 p, float cells, float amount) {
    vec2 id = floor(p * cells), q = fract(p * cells) - .5;
    float r = hash21(id + 31.), size = .05 + .2 * r * r;
    q -= (.5 - size * 1.3) * (vec2(hash21(id + 5.), hash21(id + 8.)) * 2. - 1.);
    float edge = size * (.8 + .4 * noise2(q * 9. / size * .3 + id));
    float soft = fwidth(p.x + p.y) * cells;
    float on = step(1. - amount, hash21(id)) * (1. - smoothstep(edge - soft, edge + soft, length(q)));
    float kind = hash21(id + 77.);
    vec3 color = kind < .4 ? vec3(.62, .58, .5) : kind < .6 ? vec3(.06, .14, .1) : kind < .8 ? vec3(.28, .07, .04) : vec3(.05, .045, .04);
    return vec4(color, on);
}
#endif

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    vec2 uv = i.uv, dx = dFdx(uv), dy = dFdy(uv);
    mat3 to = frame(normalize(i.normal), p, uv);
    float near = 1. - smoothstep(2.5, 5., distance(p, cameraPosition()));

    // The cracks of the weathered picture are deep enough to look into.
    vec3 v = vec3(dot(i.view, to[0]), dot(i.view, to[1]), max(dot(i.view, to[2]), .3));
    vec2 at = uv;
    float share = look.x + (cloud(uv * vec2(9., 1.3)) - .5) * .9;
    if (near > 0. && look.y > 0.) {
        const float steps = 8.;
        vec2 slide = -v.xy / v.z * look.y * near / steps;
        float level = 1.;
        for (float n = 0.; n < steps; n++) {
            float h = mix(.9, textureGrad(rough, at / ROUGH, dx / ROUGH, dy / ROUGH).a, smoothstep(.4, .6, share));
            if (h >= level) break;
            level -= 1. / steps;
            at += slide;
        }
    }
    vec4 a = textureGrad(rough, at / ROUGH, dx / ROUGH, dy / ROUGH), da = textureGrad(roughdata, at / ROUGH, dx / ROUGH, dy / ROUGH);
    // Another part of the picture takes over in places, so its big cracks do not repeat along a beam.
    float other = smoothstep(.42, .58, noise2(uv * vec2(4., 1.6) + 3.));
    vec2 there = vec2(at.x * -1. + .31, at.y + .47) / (ROUGH * 1.27), tx = vec2(-dx.x, dx.y) / (ROUGH * 1.27), ty = vec2(-dy.x, dy.y) / (ROUGH * 1.27);
    vec4 a2 = textureGrad(rough, there, tx, ty), d2 = textureGrad(roughdata, there, tx, ty);
    d2.x = 1. - d2.x;
    a = mix(a, a2, other);
    da = mix(da, d2, other);
    // The grain of the planed picture runs along its width.
    vec2 q = vec2(at.y, -at.x) / PLANED, qx = vec2(dx.y, -dx.x) / PLANED, qy = vec2(dy.y, -dy.x) / PLANED;
    vec4 b = textureGrad(planed, q, qx, qy), db = textureGrad(planeddata, q, qx, qy);
    float k = smoothstep(.42, .58, share + (.5 - b.a) * .25);
    vec3 color = mix(b.rgb, a.rgb, k);
    float high = mix(.55 + .45 * b.a, a.a, k), rough01 = mix(db.z, da.z, k), shade = mix(db.w, da.w, k);
    vec2 ba = da.xy * 2. - 1., bb = db.xy * 2. - 1.;
    // In the frame of the picture: right, and up along the grain.
    vec2 bump = mix(vec2(bb.y, -bb.x) * 1.6, ba * vec2(1., 1.) * 1.3, k);

    float edge = i.color.a, blot = cloud(uv * vec2(3.1, .9) + 13.);
    // Dirt sits in the cracks and hands polished the edges.
    color *= mix(.38, 1., smoothstep(.12, .55, high)) * (.72 + .5 * blot);
    float worn = smoothstep(.55, .95, edge * .8 + .5 * noise2(uv * vec2(23., 9.)) - .1);
    color = mix(color, color * 1.28 + .05, worn * .7);
    rough01 = clamp(rough01 * look.z, .2, 1.) * mix(1., .82, worn);
    vec3 base = s.baseColor * color * 1.45;

#ifdef MATERIAL_PAINT
    // Paint that lifts in flakes along the grain, first at the edges.
    float hold = coat.w + .55 * (cloud(uv * vec2(11., 2.3) + 31.) - .5) + .3 * (high - .6) - .38 * worn - .25 * exp(-max(p.y, 0.) / .25);
    float film = smoothstep(.44, .47, hold), lift = film * (1. - smoothstep(.47, .53, hold));
    vec3 paint = coat.rgb * (.75 + .45 * blot) * (.86 + .14 * b.a);
    base = mix(base * .9, paint * (1. + .35 * lift), film);
    base *= 1. - .5 * smoothstep(.41, .44, hold) * (1. - film);
    rough01 = mix(rough01, .42 + .25 * blot, film);
    bump *= mix(1., .45, film);
#endif

#ifdef MATERIAL_FLOOR
    // Steps from the door to the wall and along the bench polished the boards.
    float lane = max(exp(-pow((p.x - .4) / .55, 2.)), exp(-pow((p.x + 1.75) / .35, 2.)) * smoothstep(1.6, .4, abs(p.z + .3)));
    lane *= .55 + .7 * cloud(p.xz * 1.7);
    base = mix(base * .82, base * 1.12, clamp(lane, 0., 1.));
    rough01 *= 1. - .3 * clamp(lane, 0., 1.);
    // Dust lies along the walls and in the joints.
    float rim = min(min(p.x + 3.1, 3.1 - p.x), min(p.z + 2.5, 2.5 - p.z)), dust = exp(-max(rim, 0.) / .22) * (.4 + .8 * cloud(p.xz * 5.));
    dust = max(dust, .45 * smoothstep(.55, .8, cloud(p.xz * 1.1 + 40.)));
    base = mix(base, vec3(.27, .23, .18), clamp(dust, 0., 1.) * .5);
    rough01 = mix(rough01, .95, clamp(dust, 0., 1.) * .7);
    // Oil, paint and the grit under forty years of boots.
    float oil = smoothstep(.63, .72, cloud(p.xz * 1.35 + 5.) + .1 * noise2(p.xz * 14.));
    base *= 1. - .62 * oil;
    rough01 = mix(rough01, .34, oil * .75);
    vec4 spot = drops(p.xz, 6., .16 + .3 * exp(-dot(p.xz - vec2(-1.7, .3), p.xz - vec2(-1.7, .3))));
    vec4 dot2 = drops(p.xz * mat2(.8, .6, -.6, .8) + 9., 19., .13);
    base = mix(base, dot2.rgb, dot2.a * .75);
    base = mix(base, spot.rgb, spot.a * (.55 + .4 * high));
    rough01 = mix(rough01, .5, max(spot.a, dot2.a) * .8);
    float scuff = smoothstep(.8, .92, noise2(mat2(.94, .34, -.34, .94) * p.xz * vec2(210., 5.))) + smoothstep(.82, .93, noise2(mat2(.5, .87, -.87, .5) * p.xz * vec2(190., 7.)));
    base = mix(base, base * 1.5 + .03, clamp(scuff, 0., 1.) * .35 * near * smoothstep(.4, .65, cloud(p.xz * 2.3 + 3.)));
#endif

#ifdef MATERIAL_BENCH
    float top = step(.7, i.normal.y);
    float cut = max(strokes(p.xz, 7., .5, .0007), max(strokes(p.xz + 4.3, 13., .45, .0005), strokes(p.xz * mat2(.7, .7, -.7, .7), 4., .35, .0011)));
    base *= 1. - .7 * cut * top;
    shade *= 1. - .5 * cut * top;
    // Rings of tins, drops of glue and paint, and a dark hand-worn front.
    vec2 id = floor(p.xz * 2.6), c = (id + .3 + .4 * vec2(hash21(id), hash21(id + 4.))) / 2.6;
    float ring = abs(length(p.xz - c) - .043 - .02 * hash21(id + 6.));
    ring = (1. - smoothstep(.0012, .004, ring)) * smoothstep(.35, .6, noise2(p.xz * 31.)) * step(.35, hash21(id + 11.));
    base *= 1. - .55 * ring * top;
    vec4 drop = drops(p.xz, 9., .3), fine = drops(p.xz + 2.7, 27., .2);
    base = mix(base, mix(fine.rgb, vec3(.4, .24, .09), .5), fine.a * top * .7);
    base = mix(base, mix(drop.rgb, vec3(.45, .27, .1), .65), drop.a * top * .7);
    rough01 = mix(rough01, .25, max(drop.a, fine.a) * top * .8);
    float grime = smoothstep(.5, .75, cloud(p.xz * 2.1 + 17.));
    base *= 1. - .4 * grime;
#endif

    s.baseColor = base;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= shade * mix(.5, 1., smoothstep(.1, .5, high));
    s.roughness = clamp(rough01, .12, 1.);
}
