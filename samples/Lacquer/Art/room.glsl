// The garage and everything in it that is not paint. i.color.rgb is the color. i.color.a picks the surface: 0 even, 1 sealed
// concrete floor, 2 painted blocks, 3 raw concrete, 4 worn metal, 5 a lamp that glows with glow.w. i.uv is roughness and metal.
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.a + .5);
    vec3 n = normalize(i.normal), p = i.position;
    vec2 at = abs(n.y) > .5 ? p.xz : abs(n.x) > .5 ? p.zy : p.xy;
    float broad = noise2(at * .7 + 5.), spot = noise2(at * 3.1), fine = noise2(at * 41.), grain = noise2(at * 190.);
    vec3 base = i.color.rgb;
    s.roughness = i.uv.x;
    s.metallic = i.uv.y;
    if (kind == 1.) {
        // Two tire marks lead out of the gate, and oil has dripped where the engine stands.
        float track = smoothstep(.15, .05, abs(abs(p.x) - .66) - .02) * smoothstep(1.2, 3.5, p.z) * (.5 + .5 * noise2(at * vec2(9., 1.7)));
        float oil = smoothstep(.5, .7, noise2(at * 2.3 + 40.) + .25 * noise2(at * 9.)) * smoothstep(2.6, .6, length(p.xz - vec2(.4, 1.2)));
        vec2 slab = abs(fract(p.xz / 3.) - .5) * 3.;
        vec2 wide = fwidth(p.xz);
        float joint = max(1. - smoothstep(.0, .006 + wide.x, 1.5 - slab.x), 1. - smoothstep(.0, .006 + wide.y, 1.5 - slab.y));
        base *= .75 + .35 * broad + .18 * (spot - .5) + .12 * (fine - .5);
        base *= 1. - .45 * track - .55 * oil - .7 * joint;
        s.roughness = clamp(.1 + .2 * broad * spot + .07 * fine + .22 * track - .08 * oil + .4 * joint, .06, 1.);
    } else if (kind == 2.) {
        vec2 block = vec2(at.x / .4, at.y / .2);
        block.x += .5 * mod(floor(block.y), 2.);
        vec2 inside = (.5 - abs(fract(block) - .5)) * vec2(.4, .2);
        float edge = min(inside.x, inside.y), soft = max(fwidth(at.x), fwidth(at.y));
        float mortar = 1. - smoothstep(.003, .009 + soft, edge);
        // Dark green up to the line, and dusty white above it.
        float line = smoothstep(-soft, soft, p.y - 1.25);
        base = mix(vec3(.035, .07, .06), base, line);
        base *= .82 + .22 * broad + .1 * (spot - .5) + .08 * (hash21(floor(block)) - .5);
        base *= 1. - .35 * mortar - .3 * smoothstep(.35, .0, p.y) * spot;
        s.roughness = mix(.45, .8, line) + .1 * (fine - .5);
        if (abs(n.y) < .5) s.normal = normalize(n + .12 * vec3(grain - .5, fine - .5, grain - .5) * (1. - smoothstep(.002, .01, soft)));
    } else if (kind == 3.) {
        base *= .7 + .4 * broad + .25 * (spot - .5) + .2 * (fine - .5);
    } else if (kind == 4.) {
        float worn = smoothstep(.62, .8, spot * .6 + fine * .5);
        base = mix(base, vec3(.35, .34, .32), .35 * worn);
        s.roughness = clamp(s.roughness + .12 * (broad - .5) + .2 * (fine - .5) * worn, .05, 1.);
    } else if (kind == 5.) {
        s.emissive = base * glow.w;
        base *= .2;
    }
    s.baseColor = clamp(base, 0., 1.);
    // The fourth part of the vertex color is no opacity here.
    s.alpha = 1.;
}
