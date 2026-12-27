// Any surface of the foundry. MATERIAL_ROUND lays the picture from three sides of the world, for things that stand still and have no UV. Otherwise UV is in metres.
// MATERIAL_TABLE is for many looks in one mesh: "looks" holds the four values below for each of them, and UV is in tiles, with 64 more for the next look and 32 looks in a row, in 32 rows.
// With MATERIAL_SHEET all surfaces lie on one picture as well, and each look has room for 512 tiles. See Homes/Sheet.cs.
// The vertex colour tints, and its alpha is how open the place is: 0 deep in a joint, 1 on the face.
//   weave  metres of one tile along U and V, relief (no longer used), and 1 to hide that the picture repeats
//   state  dirt in the hollows, wear on edges, moss, wet, each from 0 to 1
//   upon   1 for cloth that light comes through, 2 for paper, -1 for white plaster, how bright a lamp behind it is (the vertex colour says where), how much of it is metal, how much light and dark change over metres
//   hue   colour to multiply, and how much the picture keeps its own colour
// The brush lies over all of this, see look/after.glsl: here are only the large things that it can carry. One look at each picture, one noise, no grain, no pores.

//+ ../island/white.glsl
//+ ../island/snow.glsl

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

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), px = dFdx(p), py = dFdy(p);
#ifdef MATERIAL_ROUND
    // The side that looks at us most. Where two sides meet a stroke hides the seam.
    vec3 q = abs(n), dx = clamp(px, -4., 4.), dy = clamp(py, -4., 4.), at = p; vec2 uv, ux, uy, r = 1. / weave.xy;
    if (q.y > max(q.x, q.z)) { uv = p.xz; ux = dx.xz; uy = dy.xz; } else if (q.x > q.z) { uv = vec2(p.z, -p.y); ux = vec2(dx.z, -dx.y); uy = vec2(dy.z, -dy.y); } else { uv = vec2(p.x, -p.y); ux = vec2(dx.x, -dx.y); uy = vec2(dy.x, -dy.y); }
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
#ifdef MATERIAL_TABLE
    float dull = more.z;
#endif
#endif
    float wide = noise2(at.xz * .61 + at.y * .4 + 2.); uv *= r; if (weave.w > .5) uv += .35 * vec2(wide, noise2(uv * .37 + 9.)); // bent a little, so that one does not see it repeat
    vec4 c = pictureAt(uv, ux * r, uy * r), d = factsAt(uv, ux * r, uy * r);
#ifdef MATERIAL_TABLE
    d.b *= dull;
#endif
    // Paper is laid on in broad washes, a warm one beside a pale one. The fibres of the picture would only be grey spots under the brush.
    if (upon.x > 1.5) {
        vec2 g = at.xz / vec2(.13, .46); g += vec2(.30 * sin(at.z * 7. + 1.7 * sin(at.x * 5.)), .22 * sin(at.x * 13. + 2.)); g.y += .37 * floor(g.x);
        float wash = hash21(floor(g) + 31.5); c = vec4(mix(vec3(.60, .49, .31), vec3(.82, .76, .61), wash), .22 + .42 * wash); d.a = 1.;
    }
    float open = i.color.a, high = c.a, hollow = d.a * mix(.35, 1., open), rough = d.b;
    vec3 own = mix(vec3(dot(c.rgb, vec3(.3, .55, .15))), c.rgb, hue.w), color = own * hue.rgb * i.color.rgb * i.instance.rgb;
    color *= mix(1., .55 + .9 * wide, upon.w); rough = clamp(rough + .16 * (wide - .5) * upon.w, 0., 1.);
    // How sharply the shape bends here. Hands and wind take the edge first, and it stands light against the rest.
    vec3 nx = dFdx(n), ny = dFdy(n); float edge = clamp((dot(nx, px) + dot(ny, py)) / max(dot(px, px) + dot(py, py), 1e-9) * .010, 0., 1.);
    float worn = state.y * smoothstep(.30, .70, edge + .45 * (high - .5) + .25 * (wide - .5)) * step(.02, edge + state.y - .6); color = mix(color, color * 1.55 + .02, worn); rough = mix(rough, upon.z > .5 ? .30 : rough * .85, worn);
    // Dirt and soot sit where nobody wipes.
    float dirt = state.x * clamp(1.25 * (1. - hollow) + .45 * smoothstep(.55, .85, wide), 0., 1.); color = mix(color, vec3(.030, .025, .019), dirt * .8); rough = mix(rough, .9, dirt * .8);
    float metal = upon.z * (1. - smoothstep(.55, .85, rough)) * (1. - dirt);
    // Water darkens what drinks it and lies on top as a film.
    float film = state.w * smoothstep(.15, .6, state.w + .5 * (wide - .5) + .35 * (1. - high)); color *= 1. - .5 * film * (1. - metal); rough = mix(rough, .07 + .12 * high, film * .92);
    // Moss begins in hollows of what looks up, and lies there in cushions.
    if (state.z > 0.) {
        float lump = noise2(at.xz * 3.7 + at.y * 2.9 + 9.), damp = clamp(state.z * (.30 + 1.25 * wide) * (1.7 - 1.05 * open), 0., 1.);
        float moss = smoothstep(1.06 - .72 * damp, 1.30 - .72 * damp, .70 * lump + .30 * (1. - hollow) + .22 * (n.y * .5 + .5) + .20);
        color = mix(color, mix(vec3(.045, .052, .014), vec3(.125, .125, .036), lump) * 1.1, moss * .92); rough = mix(rough, .95, moss); metal *= 1. - moss; s.specular = 1. - .7 * moss;
    }
    // A round edge thinner than a pixel would sparkle in dots. Its shine is spread over the pixel instead.
    float turns = min(.5 * (dot(nx, nx) + dot(ny, ny)), .22); rough = sqrt(sqrt(rough * rough * rough * rough + turns));
    if (upon.x < .5) s.wet *= mix(.20, 1., 1. - smoothstep(.28, .70, high + .30 * (wide - .5)));
    s.baseColor = color; s.metallic = metal; s.roughness = clamp(rough, .05, 1.); s.occlusion *= hollow; s.normal = n; s.alpha = 1.;
    // Thick clouds and long fibres of paper let less light through.
    if (upon.y > 0.) s.emissive = i.color.rgb * i.instance.rgb * hue.rgb * upon.y * mix(1.03, .68, smoothstep(.15, .95, high)) * mix(1., .55, dirt);
#ifdef MATERIAL_TABLE
    s.translucency *= thin;
#endif
    if (upon.x > .5) s.translucency *= mix(1.25, .30, smoothstep(.15, .95, high)) * mix(1., .8, dirt);
    // Paper and white plaster hang under eaves and see little of the sky. By night they must not shine brighter than a window with a lamp behind it.
    if (upon.x > 1.5) s.occlusion *= mix(1., .14, night.x); else if (upon.x < -.5) s.occlusion *= mix(1., .35, night.x);
    // On roofs, stones and gravel the snow lies as on the ground beside them, in drifts of the wind and first in the grooves.
    snowed(s, p, n, .22 + .50 * high * open, .05); s.metallic *= 1. - snowLies; s.translucency *= 1. - snowLies;
}
