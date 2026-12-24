// The far shore. uv is in metres along and up the face; color.r is the tower's seed and color.g its style: 0 to 3 are photographed
// fronts, 4 and 5 drawn ones, 6 bare concrete and 7 a crown with a lamp behind it. color.b marks trees, street lamps and
// the red lamps on the roofs.
void surface(inout Surface s, SurfaceInput i) {
    float seed = floor(i.color.r * 255. + .5), style = floor(i.color.g * 8. + .5);
    s.metallic = 0.;
    s.emissive = vec3(0.);
    if (i.color.b > .9) { s.baseColor = vec3(.05); s.emissive = vec3(3.5, .06, .03) * dusk.w * dusk.x * (.35 + .65 * step(.4, fract(i.time * .5 + seed * .13))); return; }
    if (i.color.b > .5) { s.baseColor = vec3(.05); s.emissive = vec3(1., .72, .42) * 5. * dusk.w * dusk.x; return; }
    if (i.color.b > .2) { s.baseColor = vec3(.018, .024, .012) * (.6 + .8 * noise2(i.position.xz + i.position.y)); s.roughness = .95; return; }
    bool side = abs(i.normal.y) < .5;
    float run = noise2(vec2(i.uv.x * .7, i.uv.y * .05) + seed);
    vec3 tint = mix(vec3(.75, .8, .88), vec3(1.15, 1.02, .86), hash21(vec2(seed, 2.))) * (.7 + .5 * run);
    s.roughness = .8;
    if (style == 7. && side) { s.baseColor = vec3(.3); s.emissive = mix(vec3(1., .5, .2), vec3(.3, .65, 1.), step(.6, hash21(vec2(seed, 11.)))) * .9 * dusk.w * dusk.x; return; }
    if (style > 5.5 || !side) { s.baseColor = vec3(.19, .185, .18) * tint; return; }
    float share = .25 + .6 * hash21(vec2(seed, 5.));
    if (style < 3.5) {
        // Each tile of the photograph is shifted by whole windows, so that no two floors repeat.
        float size = style < 1.5 ? 21. : 38.;
        vec2 p = i.uv / size + vec2(floor(hash21(vec2(seed, 1.)) * 6.) / 6., 0.), lot = floor(p), q = fract(p);
        float far = clamp(log2(max(length(dFdx(p)), length(dFdy(p))) * 1024.), 0., 6.), edge = .5 / 1024. * exp2(far);
        vec2 at = (clamp(q, vec2(edge), vec2(1. - edge)) + vec2(mod(style, 2.), floor(style / 2.))) * .5;
        vec3 shell = textureLod(facade, at, far).rgb, lamps = textureLod(night, at, far).rgb;
        float pick = hash21(floor(i.uv / vec2(style < 1.5 ? 7. : 5.4, 3.5)) + seed * 3.1), wing = hash21(lot + seed);
        float glass = smoothstep(.16, .03, dot(shell, vec3(.333)));
        s.baseColor = shell * tint * 1.1;
        s.roughness = mix(.8, .2, glass);
        s.emissive = lamps * (.35 + 1.9 * mix(pick * pick, .33, smoothstep(1., 3., far))) * smoothstep(1. - share - .1, 1. - share + .1, .8 * wing + .2 * pick) * (.2 + 1.5 * dusk.x) * dusk.w;
        // Rooms whose lamps are not in the photograph.
        if (style > 1.5) s.emissive += glass * (1. - smoothstep(.6, 1.8, far)) * step(.62, pick) * mix(vec3(1., .66, .34), vec3(.8, .9, 1.), step(.5, wing)) * .5 * share * dusk.x * dusk.w;
        return;
    }
    vec2 bay = style < 4.5 ? vec2(1.5, 3.7) : vec2(3., 3.6), p = i.uv / bay, cell = floor(p), q = fract(p), w = max(fwidth(p), vec2(1e-4));
    float near = 1. - smoothstep(.25, .8, max(w.x, w.y));
    vec2 size = style < 4.5 ? vec2(.46, .37) : vec2(.48, .28), edge = smoothstep(size + w * .6, size - w * .6, abs(q - .5));
    float glass = mix(size.x * size.y * 4., edge.x * edge.y, near);
    // Offices are let by the floor and by the wing.
    float room = hash21(floor(cell * vec2(.34, 1.)) + seed * 1.7), storey = hash21(vec2(cell.y, seed)), wing = hash21(floor(cell * vec2(.09, .3)) + seed);
    float lit = smoothstep(1. - share * dusk.x - .02, 1. - share * dusk.x + .06, room * .4 + storey * .3 + wing * .3);
    lit = mix(share * dusk.x * (.35 + .8 * wing) * .8, lit, near);
    vec3 light = mix(mix(vec3(1., .66, .34), vec3(1., .86, .62), storey), vec3(.76, .88, 1.), step(.5, hash21(vec2(seed, 3.))));
    // Ceiling lamps make the upper part of a window brighter.
    s.baseColor = mix(vec3(.16, .165, .17) * tint, vec3(.02, .03, .04), glass);
    s.roughness = mix(.6, .12, glass);
    s.emissive = light * glass * lit * (.25 + 1.3 * room * room) * mix(1., .45 + 1.1 * q.y, near) * dusk.w;
}
