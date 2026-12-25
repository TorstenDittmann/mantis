// Traffic without pictures. The whole part of uv.x is four times the kind of part plus its metalness in thirds, the rest
// its roughness. uv.y packs the part's color in 565 bits. The vertex color is the place on the vehicle, uv1.x the baked shade.
// instance.rgb paints the body and instance.w switches lamps: 1 brake, 2 left, 4 right, 8 lights on, 16 as delivered.
void surface(inout Surface s, SurfaceInput i) {
    float code = floor(i.uv.x), kind = floor(code / 4.), metal = (code - kind * 4.) / 3.;
    float rough = i.uv.x - code, packed = floor(i.uv.y * 65536. + .5);
    vec3 base = vec3(floor(packed / 2048.) / 31., mod(floor(packed / 32.), 64.) / 63., mod(packed, 32.) / 31.);
    base *= base;
    vec3 at = i.color.xyz;
    float lamps = floor(i.instance.w + .5), brake = mod(lamps, 2.), left = mod(floor(lamps / 2.), 2.), right = mod(floor(lamps / 4.), 2.);
    float on = mod(floor(lamps / 8.), 2.), own = floor(lamps / 16.);
    vec3 glow = vec3(0.);
    float cloth = 0.;
    if (kind == 1. && own < .5) base = i.instance.rgb;
    if (kind == 3.) glow = vec3(1., .93, .8) * (.25 + 7. * on);
    if (kind == 4.) glow = vec3(1., .035, .02) * (.04 + .8 * on + 4.5 * brake);
    if (kind == 5. || kind == 7.) {
        float blink = (kind == 5. ? left : right) * step(.5, fract(i.time * 1.4));
        glow = vec3(1., .33, .02) * blink * 5.;
    }
    if (kind == 6.) glow = base * (.5 + 2.5 * on);
    // Road dirt: a film that thickens towards the sills and behind the wheels, runs down the panels and dulls the paint.
    float seed = hash21(i.instance.rg * 91.7 + i.instance.b), low = 1. - smoothstep(.12, .95 + .3 * seed, at.y);
    vec2 side = abs(i.normal.y) > .7 ? at.xz : vec2(at.x + at.z, at.y);
    float speck = noise2(side * vec2(38., 31.)), cloud = noise2(side * vec2(3.1, 2.3) + seed * 9.), run = noise2(vec2(side.x * 26., side.y * 1.7));
    float film = clamp(low * (.35 + .9 * cloud) + .14 * cloud + .22 * run * smoothstep(.35, .75, cloud), 0., 1.) * (.35 + .65 * seed);
    // The rain has washed the cars.
    film *= kind == 2. ? .12 : .22;
    vec3 dust = mix(vec3(.11, .1, .088), vec3(.2, .185, .16), speck);
    float chip = kind == 1. ? smoothstep(.93, .97, noise2(side * 57. + 3.)) * low : 0.;
    base = mix(base, vec3(.05), chip);
    s.baseColor = mix(base, dust, film * .72);
    s.roughness = mix(rough, .78, film * .85) + .05 * speck;
    s.metallic = metal * (1. - film * .8);
    s.occlusion = i.uv1.x;
    s.baseColor *= .45 + .55 * i.uv1.x;
    // Inside a wheel arch nothing shines, and behind the glass it is dark, with the seats as a shadow.
    float shade = smoothstep(.75, .35, i.uv1.x);
    s.metallic *= 1. - shade;
    s.roughness = mix(s.roughness, .9, shade);
    if (kind == 2.) {
        float seats = smoothstep(.02, -.1, at.y - (.98 + .14 * sin(at.z * 6.3)));
        s.baseColor = mix(vec3(.012, .015, .017), vec3(.03, .028, .026), seats) + dust * film * .12;
        s.metallic = 0.;
        s.roughness = .07 + .3 * film;
    }
    s.emissive = dusk.w * glow * (1. - film * .5);
}
