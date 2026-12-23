// The far shore. uv is in metres along and up the face; color.r is the tower's seed, color.g its style.
void surface(inout Surface s, SurfaceInput i) {
    float seed = floor(i.color.r * 255. + .5), style = floor(i.color.g * 4. + .5);
    vec2 bay = style < 1. ? vec2(1.5, 3.4) : style < 2. ? vec2(2.7, 2.9) : style < 3. ? vec2(4.8, 3.6) : vec2(2.1, 3.1);
    vec2 p = i.uv / bay, cell = floor(p), q = fract(p), w = max(fwidth(p), vec2(1e-4));
    float near = 1. - smoothstep(.25, .8, max(w.x, w.y));
    vec2 size = style < 1. ? vec2(.46, .36) : style < 2. ? vec2(.27, .24) : style < 3. ? vec2(.47, .3) : vec2(.36, .33);
    vec2 edge = smoothstep(size + w * .6, size - w * .6, abs(q - .5));
    float glass = mix(size.x * size.y * 4., edge.x * edge.y, near) * step(abs(i.normal.y), .5);
    float room = hash21(cell + seed * 1.7), storey = hash21(vec2(cell.y, seed)), wing = hash21(floor(cell * vec2(.2, .34)) + seed);
    float share = .14 + .5 * hash21(vec2(seed, 5.));
    float lit = smoothstep(1. - share * dusk.x - .02, 1. - share * dusk.x + .06, room * .5 + storey * .25 + wing * .25);
    // Far away single rooms melt into the mean of their floors.
    lit = mix(share * dusk.x * (.35 + .8 * wing) * .8, lit, near);
    vec3 warm = mix(vec3(1., .62, .28), vec3(1., .86, .62), storey), cool = vec3(.72, .87, 1.);
    vec3 light = mix(warm, cool, step(style < 1. || style == 2. ? .45 : .82, hash21(vec2(seed, cell.y * .13))));
    vec3 shell = mix(vec3(.17, .165, .16), vec3(.36, .33, .29), hash21(vec2(seed, 2.)));
    float run = noise2(vec2(i.uv.x * .7, i.uv.y * .05) + seed);
    shell *= .6 + .55 * run;
    s.baseColor = mix(shell, vec3(.03, .04, .05), glass);
    s.roughness = mix(.82, .14, glass);
    s.metallic = 0.;
    s.emissive = light * glass * lit * (.15 + 1.5 * room * room) * dusk.w;
    // Red lamps warn aircraft from the corners of the roofs.
    if (i.color.b > .5) s.emissive = vec3(3.5, .06, .03) * dusk.w * dusk.x * (.35 + .65 * step(.4, fract(i.time * .5 + seed * .13)));
}
