//+ ../sky/snow.lib.glsl
// Any surface of the foundry. MATERIAL_ROUND lays the picture from three sides of the world, for things that stand still and have no UV. Otherwise UV is in metres.
// MATERIAL_SNOW lets the snow of the sky lie on it. The vertex colour tints, and its alpha is how open the place is: 0 deep in a joint, 1 on the face.
//   weave  metres of one tile along U and V, relief, and 1 to hide that the picture repeats
//   state  dirt in the hollows, wear on edges, frost, wet, each from 0 to 1
//   upon   how much snow, how hard it is, how much of it is metal, how much light and dark change over metres
//   hue   colour to multiply, and how much the picture keeps its own colour
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (noise2(p.xy + p.z * .7) + noise2(p.yz * 1.1 + p.x * .6 + 5.) + noise2(p.zx * .9 + p.y * .8 + 11.)) / 3.; }

// The picture at a place. Two copies of it lie shifted over each other and change every few tiles, the higher one on top, so that nothing repeats.
void sheet(vec2 uv, vec2 dx, vec2 dy, out vec4 c, out vec4 d) {
    if (weave.w < .5) { c = textureGrad(picture, uv, dx, dy); d = textureGrad(facts, uv, dx, dy); return; }
    float k = noise2(uv * .83 + 3.1) * 7., f = fract(k); vec2 a = fract(vec2(.3719, .7213) * floor(k)), b = fract(vec2(.3719, .7213) * floor(k + 1.));
    vec4 ca = textureGrad(picture, uv + a, dx, dy), cb = textureGrad(picture, uv + b, dx, dy);
    f = smoothstep(.3, .7, f + .5 * (cb.a - ca.a) * (1. - abs(2. * f - 1.)));
    c = mix(ca, cb, f); d = mix(textureGrad(facts, uv + a, dx, dy), textureGrad(facts, uv + b, dx, dy), f);
}
// The directions on the surface in which the picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}

void surface(inout Surface s, SurfaceInput i) {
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
    vec2 r = 1. / weave.xy, ux = dFdx(i.uv), uy = dFdy(i.uv); mat3 to = frame(n, px, py, ux, uy); sheet(i.uv * r, ux * r, uy * r, c, d); slope = d.xy * 2. - 1.; bend = to[0] * slope.x - to[1] * slope.y;
    // From close by, large stones show their weave a second time, smaller.
    if (near > .01 && weave.x > .9) { e = texture(picture, i.uv * r * 5.3 + .37); g = texture(facts, i.uv * r * 5.3 + .37); c.rgb *= mix(1., .55 + .9 * e.a, near); slope = g.xy * 2. - 1.; bend += (to[0] * slope.x - to[1] * slope.y) * .45 * near; }
    vec3 at = vec3(i.uv.x, 0., i.uv.y); float wide = cloud(i.uv * .47 + 2.);
#endif
    float open = i.color.a, high = c.a, hollow = d.a * mix(.35, 1., open), rough = d.b;
    vec3 own = mix(vec3(dot(c.rgb, vec3(.3, .55, .15))), c.rgb, hue.w), color = own * hue.rgb * i.color.rgb * i.instance.rgb;
    color *= mix(1., .55 + .9 * wide, upon.w); rough = clamp(rough + .16 * (wide - .5) * upon.w, 0., 1.);

    // How sharply the shape bends here. Hands and wind take the edge first.
    vec3 nx = dFdx(n), ny = dFdy(n); // An edge that turns within a pixel or two would only be a dashed line that flickers, so it loses its shine and its snow in time.
    float calm = 1. - smoothstep(.12, .42, max(length(nx), length(ny))); float edge = clamp((dot(nx, px) + dot(ny, py)) / max(dot(px, px) + dot(py, py), 1e-9) * .010, 0., 1.);
    float worn = state.y * smoothstep(.25, .75, edge + .45 * (high - .5) + .35 * (cloud(at.xz * 7. + at.y * 5.) - .5)) * step(.02, edge + state.y - .6) * calm;
    color = mix(color, color * 1.55 + .02, worn); rough = mix(rough, upon.z > .5 ? .30 : rough * .85, worn);
    // Dirt and soot sit where nobody wipes.
    float dirt = state.x * clamp(1.25 * (1. - hollow) + .55 * smoothstep(.45, .8, cloud(at.xz * 2.3 + at.y * 3. + 40.)), 0., 1.);
    color = mix(color, vec3(.030, .025, .019), dirt * .8); rough = mix(rough, .9, dirt * .8);
    float metal = upon.z * (1. - smoothstep(.55, .85, rough)) * (1. - dirt);
    // Water darkens what drinks it and upon on top as a film.
    float film = state.w * smoothstep(.15, .6, state.w + .5 * (wide - .5) + .35 * (1. - high)); color *= 1. - .5 * film * (1. - metal); rough = mix(rough, .07 + .12 * high, film * .92); bend *= 1. - .6 * film * (1. - high);
    // Frost begins on edges and in hollows and grows in ferns.
    float fern = cloud(at.xz * 13. + at.y * 9.) * .6 + .4 * cloud(at.xz * 41. + at.y * 23.), frost = state.z * smoothstep(.95 - .65 * state.z, 1.20 - .65 * state.z, fern + .30 * edge * calm + .25 * (1. - hollow) + .12 * (.5 - high));
    color = mix(color, vec3(.66, .72, .78) * (.8 + .35 * fern), frost * .85); rough = mix(rough, .62, frost); metal *= 1. - frost;

    s.baseColor = color; s.metallic = metal; s.roughness = clamp(rough, .05, 1.); s.occlusion *= hollow; s.normal = normalize(n + bend * weave.z * (1. - .5 * frost)); s.alpha = 1.; s.specular *= mix(.15, 1., calm);
    // After sunset the last of the sky lies on every edge that looks up, and nothing else tells one stone from the next.
    if (starlit.x > 0.) { float lip = smoothstep(.05, .45, open) * (1. - smoothstep(.70, 1., open)) * smoothstep(-.05, .30, n.y) * (1. - smoothstep(25., 90., away)); s.emissive += (s.baseColor + .05) * skylight.rgb * vec3(.75, .95, 1.35) * starlit.x * (3.8 * lip * (.4 + 1.2 * wide) + 1.5 * hollow * calm * smoothstep(.12, .75, n.y) * (1. - smoothstep(.80, .97, n.y))); }
#ifdef MATERIAL_SNOW
    snow(s, i, clamp(upon.x * snowLies(normalize(n + bend * .35)) + .35 * upon.x * smoothstep(.75, .35, hollow) * smoothstep(-.2, .3, n.y), 0., 1.) * calm, upon.y);
#endif
}
