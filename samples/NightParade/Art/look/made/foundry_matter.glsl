// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Any surface of the foundry. MATERIAL_ROUND lays the picture from three sides of the world, for things that stand still and have no UV. Otherwise UV is in metres.
// MATERIAL_TABLE is for many looks in one mesh: "looks" holds the four values below for each of them, and UV is in tiles, with 64 more for the next look and 32 looks in a row, in 32 rows.
// With MATERIAL_SHEET all surfaces lie on one picture as well, and each look has room for 512 tiles. See Homes/Sheet.cs.
// The vertex colour tints, and its alpha is how open the place is: 0 deep in a joint, 1 on the face.
//   weave  metres of one tile along U and V, relief, and 1 to hide that the picture repeats
//   state  dirt in the hollows, wear on edges, moss, wet, each from 0 to 1
//   upon   1 for cloth that light comes through, 2 for paper, -1 for white plaster, how bright a lamp behind it is (the vertex colour says where), how much of it is metal, how much light and dark change over metres
//   hue   colour to multiply, and how much the picture keeps its own colour
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (soften(p.xy + p.z * .7) + soften(p.yz * 1.1 + p.x * .6 + 5.) + soften(p.zx * .9 + p.y * .8 + 11.)) / 3.; }

#ifdef MATERIAL_TABLE
vec4 weave, state, upon, hue; vec3 thin;
#endif
#ifdef MATERIAL_SHEET
// Where the tile lies on the sheet and how large it is, in pixels. A rim goes on with it, which would run out beyond four halvings.
vec4 cell; const vec2 sheetSize = vec2(4096., 1536.);
vec2 lay(vec2 uv, inout vec2 dx, inout vec2 dy) { dx *= cell.zw * 40.; dy *= cell.zw * 40.; float k = min(1., 16. / max(max(length(dx), length(dy)), 1e-6)); dx *= k / sheetSize; dy *= k / sheetSize; return (cell.xy + fract(uv) * cell.zw) / sheetSize; }
vec4 pictureAt(vec2 uv, vec2 dx, vec2 dy) { vec2 at = lay(uv, dx, dy); return textureGrad(picture, at, dx, dy); }
vec4 factsAt(vec2 uv, vec2 dx, vec2 dy) { vec2 at = lay(uv, dx, dy); return textureGrad(facts, at, dx, dy); }
#else
#define pictureAt(uv, dx, dy) textureGrad(picture, uv, (dx) * 40., (dy) * 40.)
#define factsAt(uv, dx, dy) textureGrad(facts, uv, (dx) * 40., (dy) * 40.)
#endif
// The picture at a place. Two copies of it lie shifted over each other and change every few tiles, the higher one on top, so that nothing repeats.
void sheet(vec2 uv, vec2 dx, vec2 dy, out vec4 c, out vec4 d) {
    if (weave.w < .5) { c = pictureAt(uv, dx, dy); d = factsAt(uv, dx, dy); return; }
    float k = soften(uv * .83 + 3.1) * 7., f = fract(k); vec2 a = fract(vec2(.3719, .7213) * floor(k)), b = fract(vec2(.3719, .7213) * floor(k + 1.));
    vec4 ca = pictureAt(uv + a, dx, dy), cb = pictureAt(uv + b, dx, dy);
    f = smoothstep(.3, .7, f + .5 * (cb.a - ca.a) * (1. - abs(2. * f - 1.)));
    c = mix(ca, cb, f); d = mix(factsAt(uv + a, dx, dy), factsAt(uv + b, dx, dy), f);
}
// The directions on the surface in which the picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}

void detailed(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), px = dFdx(p), py = dFdy(p); float away = distance(p, cameraPosition()), near = 1. - smoothstep(1.2, 4., away);
    vec4 c, d, e, g; vec3 bend = vec3(0.); vec2 slope;
#ifdef MATERIAL_ROUND
    vec3 dx = clamp(px, -4., 4.), dy = clamp(py, -4., 4.), w = abs(n); w *= w; w *= w; w = max(w - .3 * max(w.x, max(w.y, w.z)), vec3(0.)); w /= w.x + w.y + w.z; c = d = vec4(0.);
    vec2 r = 1. / weave.xy;
    if (w.x > 0.) { sheet(vec2(p.z, -p.y) * r, vec2(dx.z, -dx.y) * r, vec2(dy.z, -dy.y) * r, e, g); c += e * w.x; d += g * w.x; slope = g.xy * 2. - 1.; bend += w.x * vec3(0., slope.y, slope.x); }
    if (w.y > 0.) { sheet(p.xz * r, dx.xz * r, dy.xz * r, e, g); c += e * w.y; d += g * w.y; slope = g.xy * 2. - 1.; bend += w.y * vec3(slope.x, 0., -slope.y); }
    if (w.z > 0.) { sheet(vec2(p.x, -p.y) * r, vec2(dx.x, -dx.y) * r, vec2(dy.x, -dy.y) * r, e, g); c += e * w.z; d += g * w.z; slope = g.xy * 2. - 1.; bend += w.z * vec3(slope.x, slope.y, 0.); }
    vec3 at = p; float wide = cloud3(p * .31 + 2.);
#else
#ifdef MATERIAL_TABLE
#ifdef MATERIAL_SHEET
    const float room = 512.;
#else
    const float room = 64.;
#endif
    vec2 id = floor(i.uv / room + .5), uv = i.uv - id * room; int look = int(id.x + 16. + (id.y + 16.) * 32. + .5); // see Most in Homes/Sheet.cs
    vec4 more = texelFetch(looks, ivec2(look, 3), 0);
    state = texelFetch(looks, ivec2(look, 0), 0); upon = texelFetch(looks, ivec2(look, 1), 0); hue = texelFetch(looks, ivec2(look, 2), 0); hue.rgb *= hue.rgb * 4.; thin = texelFetch(looks, ivec2(look, 5), 0).rgb; thin *= thin * 4.;
    weave = vec4(texelFetch(looks, ivec2(look, 4), 0).xy * 4., upon.w * 2., more.y); upon = vec4(upon.x * 3. - 1., more.w, upon.y, upon.z);
#ifdef MATERIAL_SHEET
    float index = floor(more.x * 255. + .5); cell = index < 15.5 ? vec4(mod(index, 8.) * 512., floor(index / 8.) * 512., 512., 512.) : vec4(mod(index, 8.) * 512., 1024. + floor((index - 16.) / 8.) * 256., 512., 256.); cell += vec4(32., 32., -64., -64.);
#endif
    vec2 r = vec2(1.), ux = dFdx(uv), uy = dFdy(uv); vec3 at = vec3(uv.x * weave.x, 0., uv.y * weave.y);
#else
    vec2 uv = i.uv, r = 1. / weave.xy, ux = dFdx(uv), uy = dFdy(uv); vec3 at = vec3(uv.x, 0., uv.y);
#endif
    mat3 to = frame(n, px, py, ux, uy); sheet(uv * r, ux * r, uy * r, c, d); slope = d.xy * 2. - 1.; bend = to[0] * slope.x - to[1] * slope.y;
    // From close by, large stones show their weave a second time, smaller.
    if (near > .01 && weave.x > .9) { e = pictureAt(uv * r * 5.3 + .37, ux * r * 5.3, uy * r * 5.3); g = factsAt(uv * r * 5.3 + .37, ux * r * 5.3, uy * r * 5.3); c.rgb *= mix(1., .55 + .9 * e.a, near); slope = g.xy * 2. - 1.; bend += (to[0] * slope.x - to[1] * slope.y) * .45 * near; }
    float wide = cloud(at.xz * .47 + 2.);
#ifdef MATERIAL_TABLE
    d.b *= more.z;
#endif
#endif
    float open = i.color.a, high = c.a, hollow = d.a * mix(.35, 1., open), rough = d.b;
    vec3 own = mix(vec3(dot(c.rgb, vec3(.3, .55, .15))), c.rgb, hue.w), color = own * hue.rgb * i.color.rgb * i.instance.rgb;
    color *= mix(1., .55 + .9 * wide, upon.w); rough = clamp(rough + .16 * (wide - .5) * upon.w, 0., 1.);

    // How sharply the shape bends here. Hands and wind take the edge first.
    vec3 nx = dFdx(n), ny = dFdy(n); float edge = clamp((dot(nx, px) + dot(ny, py)) / max(dot(px, px) + dot(py, py), 1e-9) * .010, 0., 1.);
    float worn = state.y * smoothstep(.25, .75, edge + .45 * (high - .5) + .35 * (cloud(at.xz * 7. + at.y * 5.) - .5)
        // Close to the eye a worn place frays: small chips along its rim, in directions of their own.
        + .30 * near * (cloud(mat2(.80, .60, -.60, .80) * at.xz * 46. + at.y * 37.) - .5) + .14 * near * (soften(mat2(.45, .89, -.89, .45) * at.xz * 210. + at.y * 170.) - .5)) * step(.02, edge + state.y - .6);
    float rim = worn / max(state.y, .01); rim = 4. * rim * (1. - rim) * near; color = mix(color, color * 1.55 + .02, worn); color *= 1. + .22 * rim; rough = mix(rough, upon.z > .5 ? .30 : rough * .85, worn);
    // Dirt and soot sit where nobody wipes.
    float dirt = state.x * clamp(1.25 * (1. - hollow) + .55 * smoothstep(.45, .8, cloud(at.xz * 2.3 + at.y * 3. + 40.)), 0., 1.);
    color = mix(color, vec3(.030, .025, .019), dirt * .8); rough = mix(rough, .9, dirt * .8);
    float metal = upon.z * (1. - smoothstep(.55, .85, rough)) * (1. - dirt);
    // Water darkens what drinks it and upon on top as a film.
    float film = state.w * smoothstep(.15, .6, state.w + .5 * (wide - .5) + .35 * (1. - high)); color *= 1. - .5 * film * (1. - metal); rough = mix(rough, .07 + .12 * high, film * .92); bend *= 1. - .6 * film * (1. - high);
    // Moss begins in hollows of what looks up and stays damp, and grows into cushions.
    float moss = 0.;
    if (state.z > 0.) {
        float lump = cloud(at.xz * 3.7 + at.y * 2.9 + 9.), fine = cloud(at.xz * 17. + at.y * 13.), tuft = soften(at.xz * 260. + at.y * 190.) * .6 + soften(at.xz * 90. + at.y * 70.) * .4;
        float damp = clamp(state.z * (.30 + 1.25 * cloud(at.xz * .55 + at.y * .4 + 31.)) * (1.7 - 1.05 * open), 0., 1.), top = n.y * .5 + .5;
        float where_ = .52 * lump + .30 * fine + .30 * (1. - hollow) + .22 * top + .12 * tuft; moss = smoothstep(1.06 - .72 * damp, 1.34 - .72 * damp, where_);
        vec3 green = mix(vec3(.030, .036, .010), mix(vec3(.105, .115, .030), vec3(.135, .120, .045), fine), tuft * (.45 + .8 * lump));
        color = mix(color, green, moss * .92); rough = mix(rough, .95, moss); metal *= 1. - moss; s.specular = 1. - .7 * moss;
        bend = mix(bend, vec3(tuft - .5, 0., soften(at.zx * 230. + at.y * 210.) - .5) * 1.1, moss * .8);
    }

    // A round edge thinner than a pixel would sparkle in dots. Its shine is spread over the pixel instead.
    float turns = min(.5 * (dot(nx, nx) + dot(ny, ny)), .22); rough = sqrt(sqrt(rough * rough * rough * rough + turns));
    // Rain stands in the pores and runs off the grain, so a wet surface is dark with small sharp lights and not a mirror.
    if (upon.x < .5) s.wet *= mix(.20, 1., 1. - smoothstep(.28, .70, high + .30 * (wide - .5)));
    s.baseColor = color; s.metallic = metal; s.roughness = clamp(rough, .05, 1.); s.occlusion *= hollow; s.normal = normalize(n + bend * weave.z); s.alpha = 1.;
    // Thick clouds and long fibres of paper let less light through.
    if (upon.y > 0.) s.emissive = i.color.rgb * i.instance.rgb * hue.rgb * upon.y * mix(1.03, .68, smoothstep(.15, .95, high)) * mix(1., .55, dirt);
#ifdef MATERIAL_TABLE
    s.translucency *= thin;
#endif
    if (upon.x > .5) s.translucency *= mix(1.25, .30, smoothstep(.15, .95, high)) * mix(1., .8, dirt);
    // Paper and white plaster hang under eaves and see little of the sky. By night they must not shine brighter than a window with a lamp behind it.
    if (upon.x > 1.5) s.occlusion *= mix(1., .14, night.x); else if (upon.x < -.5) s.occlusion *= mix(1., .35, night.x);
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
