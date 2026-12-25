// The living rock below the city, projected from three sides. The vertex colour says what has happened to it: red where something has polished it,
// green for litter that lies on it, blue for a fresh break.
//   look    frost, damp that runs down, dust that lies, how warm and wet the air is
//   gain    how much brighter the two pictures become
//   grain   metres of one repeat, relief, brightness, nothing
#define FACE(name, uv, k) textureGrad(name, uv, dx.k * scale, dy.k * scale)
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (noise2(p.xy + p.z * .7) + noise2(p.yz * 1.1 + p.x * .6 + 5.) + noise2(p.zx * .9 + p.y * .8 + 11.)) / 3.; }

// The picture on up to three sides: its colour, how the surface leans, and its height.
void photograph(vec3 p, vec3 dx, vec3 dy, vec3 w, float scale, out vec3 c, out vec3 b, out float h) {
    vec3 q = p * scale;
    c = vec3(0.);
    b = vec3(0.);
    h = 0.;
    if (w.x > 0.) { vec2 uv = vec2(q.z, -q.y); vec4 e = FACE(rock, uv, zy), d = FACE(rockdata, uv, zy); c += w.x * e.rgb * gain.x; b += w.x * vec3(0., d.yx * 2. - 1.); h += w.x * e.a; }
    if (w.y > 0.) { vec2 uv = q.xz; vec4 e = FACE(rock, uv, xz), d = FACE(rockdata, uv, xz); c += w.y * e.rgb * gain.x; b += w.y * vec3(d.x * 2. - 1., 0., 1. - d.y * 2.); h += w.y * e.a; }
    if (w.z > 0.) { vec2 uv = vec2(q.x, -q.y); vec4 e = FACE(rock, uv, xy), d = FACE(rockdata, uv, xy); c += w.z * e.rgb * gain.x; b += w.z * vec3(d.xy * 2. - 1., 0.); h += w.z * e.a; }
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), dx = clamp(dFdx(p), -4., 4.), dy = clamp(dFdy(p), -4., 4.);
    float away = distance(p, cameraPosition()), close = 1. - smoothstep(2., 7., away);
    vec3 w = abs(n);
    // Most points take one direction, and only a bend takes two.
    w *= w; w *= w;
    w = max(w - .3 * max(w.x, max(w.y, w.z)), vec3(0.));
    w /= w.x + w.y + w.z;
    float macro = cloud3(p * .23), fine = cloud3(p * 1.7 + 3.);
    float polish = smoothstep(.15, .85, i.color.r + .5 * (macro - .5)), litter = i.color.g, fresh = i.color.b;

    // Large forms first, then the grain that one sees close by.
    vec3 a, bump, c, b;
    float high, h;
    photograph(p, dx, dy, w, 1. / grain.x, a, bump, high);
    if (close > .01) {
        photograph(p + .37 * grain.x, dx, dy, w, 4.1 / grain.x, c, b, h);
        a *= mix(vec3(1.), .35 + c * 2.1, .55 * close);
        bump += b * .55 * close;
    }
    a = mix(a, vec3(dot(a, vec3(.3, .55, .15))), .6);
    // Beds of slightly different stone, tilted a little.
    float bed = noise2(vec2((p.y * .8 + p.x * .11 - p.z * .07 + macro * 1.3) * 1.7, macro * 2.));
    vec3 color = a * mix(vec3(.52, .56, .60), vec3(.74, .72, .68), smoothstep(.3, .75, bed)) * mix(.65, 1.2, macro) * grain.z;
    color *= mix(.55, 1.1, high);
    float rough = .92 - .12 * high, level = smoothstep(.6, .88, n.y);

    // It is not the same stone everywhere. In places it has split along one smooth sheet, elsewhere it is crushed and rusty, and a white vein crosses both.
    float sort = cloud3(p * .19 + 70.), sheet = smoothstep(.485, .535, sort + .05 * (fine - .5)), rust = smoothstep(.45, .37, sort) * smoothstep(.35, .65, fine);
    color = mix(color, vec3(.040, .046, .050) * mix(.8, 1.35, macro) * (.92 + .16 * high), sheet * .9);
    bump *= 1. - .72 * sheet;
    rough = mix(rough, .50 + .1 * fine, sheet);
    color = mix(color, color * vec3(1.25, .80, .52), rust * .7);
    bump *= 1. + .5 * rust;
    float seam = abs(noise2(vec2(p.y * .55 + p.x * .22, p.z * .27 + p.x * .11) + .10 * fine) - .5), vein = smoothstep(.004 + .040 * fine, .012 * fine, seam) * mix(.35, 1., high) * smoothstep(.40, .55, cloud3(p * .31 + 9.));
    color = mix(color, vec3(.27, .265, .245) * mix(.65, 1.1, high), vein * .8);

    // Litter: grit and splinters.
    float lies = level * smoothstep(.35, .65, litter + .35 * (fine - .5));
    if (lies > .01) {
        float scale = .5;
        vec3 q = p * scale, g = FACE(over, q.xz, xz).rgb * gain.y, e = FACE(overdata, q.xz, xz).rgb;
        color = mix(color, g * .34, lies);
        bump = mix(bump, vec3(e.x * 2. - 1., 0., 1. - e.y * 2.) * 1.2, lies);
        rough = mix(rough, .95, lies);
    }
    float dust = look.z * level * smoothstep(.3, .7, cloud(p.xz * 1.9 + 11.)) * (1. - polish);
    color = mix(color, vec3(.15, .145, .135), dust * .7);

    // Warm, wet air settles on the stone and runs down it.
    float run = smoothstep(.54, .8, noise2(vec2(p.x + p.z, p.x - p.z) * .9 + p.y * .05) * .7 + .35 * noise2(vec2((p.x + p.z) * 5., p.y * .4))) * (1. - level);
    float damp = look.y * clamp(run + .6 * smoothstep(.45, .7, cloud3(p * .5 + 30.)), 0., 1.) * (1. - lies);
    color *= 1. - .5 * damp;
    rough = mix(rough, .24 + .35 * high, damp * .85);

    // Smooth as a sill that ten thousand sleeves have rubbed, with long scars along the way it goes.
    float scar = noise2(vec2(p.x * 7. + macro * 4., p.z * .35)) * noise2(vec2(p.x * 23., p.z * .8));
    polish *= 1. - lies;
    color = mix(color, color * .55 + vec3(.012, .015, .016), polish);
    rough = mix(rough, .13 + .10 * high + .30 * scar + .12 * fine, polish);
    bump *= 1. - .82 * polish;

    color = mix(color, vec3(.33, .33, .32) * mix(.6, 1.2, high), smoothstep(.3, .7, fresh));

    s.baseColor = color;
    s.normal = normalize(n + bump * grain.y);
    s.roughness = clamp(rough, .07, 1.);
    s.metallic = 0.;
    s.specular = mix(.6, 1., max(damp, polish));
    s.occlusion = mix(.55, 1., smoothstep(0., .5, high));
    s.alpha = 1.;
}
