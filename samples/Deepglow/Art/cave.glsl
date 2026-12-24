// The rock of the cave, projected from three sides. The vertex color says what the ground is made of: red for loose stones,
// green for a fresh cut, blue for a glowing vein, and no alpha for the hard shell.
//   lake  the height of the lake, the height above which nothing is wet
//   life   strength of the glow-worms, of the lichen, of the veins, and of the veins' pulse
// Each picture pair: brightness, height and occlusion, then the slopes and the roughness.
#define FACE(name, uv, k) textureGrad(name, uv, dx.k * scale, dy.k * scale)

float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (noise2(p.xy + p.z * .7) + noise2(p.yz * 1.1 + p.x * .6 + 5.) + noise2(p.zx * .9 + p.y * .8 + 11.)) / 3.; }

// A light at the end of a thread. Far away it stays as wide as a pixel and gets dimmer instead.
float worm(vec2 q, float size, float far, float t) {
    vec2 cell = floor(q);
    float chance = hash21(cell + 3.7), k = hash21(cell + 19.1);
    vec2 at = vec2(.22) + .56 * vec2(hash21(cell + 41.3), hash21(cell + 77.7));
    float d = distance(fract(q), at), wide = max(size, far * .0022);
    float twinkle = .72 + .28 * sin(t * (.4 + k) + k * 40.);
    return chance > .5 ? smoothstep(wide, wide * .2, d) * (size * size) / (wide * wide) * twinkle * (.35 + k) : 0.;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), dx = dFdx(p), dy = dFdy(p);
    float far = distance(p, cameraPosition());
    vec3 w = abs(n);
    w = max(w * w * w * w - .02, vec3(0.));
    w /= w.x + w.y + w.z;

    float rubble = smoothstep(.25, .7, i.color.r), cut = i.color.g, vein = i.color.b, hard = 1. - i.color.a;
    float macro = cloud3(p * .21), fine = cloud3(p * 1.7 + 3.);
    // Gravel gathers where the ground is level.
    float level = smoothstep(.62, .86, n.y + .22 * (macro - .5) + .12 * (fine - .5)) * (1. - smoothstep(.3, .6, cut + vein + hard));
    float loose = max(level, rubble);

    vec3 a = vec3(0.), bump = vec3(0.);
    float rough = 0.;
    if (loose < .99) {
        float scale = mix(.29, .62, smoothstep(.3, .6, cut));
        vec3 q = p * scale;
        if (w.x > 0.) { a += w.x * FACE(rock, vec2(q.z, -q.y), zy).rgb; vec3 d = FACE(rockdata, vec2(q.z, -q.y), zy).rgb; bump += w.x * vec3(0., d.yx * 2. - 1.); rough += w.x * d.z; }
        if (w.y > 0.) { a += w.y * FACE(rock, q.xz, xz).rgb; vec3 d = FACE(rockdata, q.xz, xz).rgb; bump += w.y * vec3(d.x * 2. - 1., 0., 1. - d.y * 2.); rough += w.y * d.z; }
        if (w.z > 0.) { a += w.z * FACE(rock, vec2(q.x, -q.y), xy).rgb; vec3 d = FACE(rockdata, vec2(q.x, -q.y), xy).rgb; bump += w.z * vec3(d.xy * 2. - 1., 0.); rough += w.z * d.z; }
    }
    if (loose > .01) {
        float scale = .42;
        vec3 q = p * scale, f, d;
        if (w.y >= w.x && w.y >= w.z || rubble < .3) { f = FACE(ground, q.xz, xz).rgb; d = FACE(grounddata, q.xz, xz).rgb; d = vec3(d.x * 2. - 1., 0., 1. - d.y * 2.) + vec3(0., d.z, 0.); }
        else if (w.x > w.z) { f = FACE(ground, vec2(q.z, -q.y), zy).rgb; d = FACE(grounddata, vec2(q.z, -q.y), zy).rgb; d = vec3(0., d.yx * 2. - 1.) + vec3(d.z, 0., 0.); }
        else { f = FACE(ground, vec2(q.x, -q.y), xy).rgb; d = FACE(grounddata, vec2(q.x, -q.y), xy).rgb; d = vec3(d.xy * 2. - 1., d.z); }
        // The higher stones come through first.
        float mask = clamp((loose - .5) * 3. + .5 + (sqrt(f.g) - .5) * 1.4 - (sqrt(max(a.g, 0.)) - .5) * .8, 0., 1.);
        mask = loose > .99 ? 1. : loose < .01 ? 0. : mask;
        a = mix(a, f, mask);
        bump = mix(bump, d * 1.25, mask);
        rough = mix(rough, .92, mask);
        loose = mask;
    }
    float light = a.r / .3, high = sqrt(a.g), nook = a.b;

    // Layers of slate and brown stone, the same ones that stick out of the walls.
    float t = p.y * .62 + p.x * .06 - p.z * .045 + .8 * (noise2(p.xz / 11.) * 2. - 1.) * .7;
    float band = noise2(vec2(t * 1.9, macro * 2.)), thin = noise2(vec2(t * 9., p.x * .3 + p.z * .3));
    vec3 stone = mix(vec3(.085, .105, .135), vec3(.205, .155, .112), smoothstep(.34, .72, band));
    stone = mix(stone, vec3(.21, .19, .165), smoothstep(.72, .9, thin) * .55);
    vec3 color = stone * mix(.62, 1.25, macro) * mix(1., light * light * .5 + light * .55, .9) * mix(.6, 1.1, high);
    color = mix(color, vec3(.135, .115, .095) * light * mix(.7, 1.2, fine), loose * .8);
    // Lime runs down the walls in pale sheets.
    float run = smoothstep(.55, .8, noise2(vec2(p.x + p.z, p.x - p.z) * .9 + p.y * .05) * .8 + .3 * noise2(vec2((p.x + p.z) * 4., p.y * .35))) * (1. - abs(n.y)) * (1. - loose);
    color = mix(color, vec3(.33, .30, .25) * mix(.8, 1.15, light * .7), run * .5);

    float damp = smoothstep(.44, .66, cloud(p.xz * .23 + p.y * .1)) * .8;
    damp = max(damp, smoothstep(.9, .1, p.y - lake.x));
    damp = max(damp, run * .8) * (1. - .8 * cut) * smoothstep(lake.y, lake.y - 4., p.y);
    float film = damp * smoothstep(.75, .25, high + .3 * (fine - .5));
    color *= 1. - .42 * damp;
    rough = mix(max(rough, .55), .17, clamp(film * 1.15, 0., 1.));

    // Broken stone is pale and dull, with dark cracks.
    float chip = smoothstep(.2, .65, cut + .25 * (high - .5));
    vec3 pale = mix(vec3(.30, .285, .27), vec3(.40, .355, .30), fine) * mix(.45, 1.25, high) * mix(.8, 1.1, light);
    color = mix(color, pale, chip);
    rough = mix(rough, .95, chip);
    vec3 glow = vec3(0.);

    // The veins: cracks full of light, and warm stone around them.
    if (vein > .01) {
        float share = smoothstep(.18, .5, vein + .3 * (high - .5));
        float web = abs(noise2(p.xy * 3.1 + p.z * 2.3) + noise2(p.zy * 2.7 + p.x * 3.) - 1.);
        float line = smoothstep(.22, .0, web), heart = smoothstep(.075, .0, web);
        float wave = .5 + .5 * sin(dot(p, vec3(.9, .5, .8)) - i.time * 2.1);
        float power = life.z * (.55 + life.w * wave * wave * wave);
        color = mix(color, vec3(.20, .085, .03) * mix(.5, 1.2, high), share);
        rough = mix(rough, .35, share);
        glow += share * power * (vec3(1., .30, .045) * (.10 + 1.1 * line * line) + vec3(1., .62, .22) * 3.4 * heart);
    }
    if (hard > .01) {
        float share = smoothstep(.35, .6, hard);
        float seam = smoothstep(.05, .0, abs(noise2(p.xy * 1.9 + p.z) + noise2(p.zy * 1.7 + p.x) - 1.));
        color = mix(color, vec3(.05, .04, .075) * mix(.6, 1.3, light), share);
        rough = mix(rough, .22 + .3 * (1. - high), share);
        glow += share * seam * vec3(.42, .12, 1.) * .5 * (.7 + .3 * sin(i.time * .9 + p.y * 2.));
    }

    // Lichen shines on damp stone, and threads with a drop of light hang from the roof.
    float whole = (1. - chip) * (1. - vein) * (1. - hard);
    float patches = smoothstep(.60, .74, cloud3(p * .33 + 40.) + .16 * (fine - .5)) * whole * (1. - loose * .9) * smoothstep(-.5, .1, n.y);
    vec2 seat = (w.y > w.x && w.y > w.z ? p.xz : w.x > w.z ? p.zy : p.xy) * 9.;
    float dots = worm(seat, .13, far * 9., i.time * .6) + .7 * worm(seat * 2.3 + 5., .15, far * 20., i.time * .8);
    color = mix(color, vec3(.045, .10, .075) * light, patches * .55);
    glow += life.y * patches * (.012 + dots * 1.3) * vec3(.06, .75, .50);
    if (n.y < -.3) {
        float many = smoothstep(.40, .62, cloud(p.xz * .16 + 9.)) * smoothstep(-.3, -.62, n.y) * whole;
        float lights = worm(p.xz * 2.3, .055, far * 2.3, i.time) + worm(p.xz * 3.7 + 13., .06, far * 3.7, i.time * 1.2);
        glow += life.x * many * lights * vec3(.16, .72, 1.) * 5.;
    }

    s.baseColor = color;
    s.normal = normalize(n + bump * mix(1.5, .6, film));
    s.occlusion = nook * mix(.55, 1., smoothstep(.0, .55, high));
    s.roughness = clamp(rough, .1, 1.);
    s.metallic = 0.;
    s.emissive = glow;
    s.alpha = 1.;
}
