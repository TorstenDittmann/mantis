// The ground: two scans mixed by the vertex colour, puddles that fill the low places, and rings of raindrops.
// sort: 1 road with markings, 2 pavement, 3 grass, 4 gravel; y: puddles; z: relief.
vec3 rings(vec2 p, float t) {
    vec3 sum = vec3(0.);
    for (int k = 0; k < 2; k++) {
        vec2 g = p * (k == 0 ? 7.1 : 10.7) + float(k) * 7.3, c = floor(g), f = fract(g) - .5;
        float seed = hash21(c + float(k) * 31.), life = fract(t * 1.1 + seed * 9.);
        vec2 q = f - (vec2(hash21(c + 5.), hash21(c + 9.)) - .5) * .5;
        float r = length(q), w = sin((r - life * .42) * 40.) * exp(-pow((r - life * .42) * 15., 2.)) * (1. - life);
        sum.xy += q / max(r, .01) * w;
    }
    return sum;
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    float away = distance(i.position, cameraPosition());
    vec4 wide = texture(grunge, p * .017), mid = texture(grunge, p * .083 + .37), fine = texture(grunge, p * .41);
    vec2 ua = p / skina.w, ub = p.yx / skinb.w + .21;
    // A second, larger copy of the picture hides the repeats far away.
    vec3 a = texture(fronts, ua).rgb * skina.rgb, a2 = texture(fronts, ua.yx * .23 + .4).rgb * skina.rgb;
    float swap = smoothstep(8., 60., away) * .6;
    a = mix(a, a2, swap);
    vec3 an = texture(frontn, ua).rgb;
    vec3 b = texture(backs, ub).rgb * skinb.rgb, bn = texture(backn, ub).rgb;
    float mixing = clamp(i.color.r + (mid.r - .5) * 1.1 * step(.01, i.color.r) + (fine.r - .5) * .5 * step(.01, i.color.r), 0., 1.);
    mixing = smoothstep(.35, .65, mixing);
    vec3 base = mix(a, b, mixing), nr = mix(an, bn, mixing);
    base *= mix(.72, 1.22, wide.r) * mix(.88, 1.1, mid.b);
    float rough = nr.b, gloss = 0.;

    if (sort.x == 1.) {
        // uv: metres across and along the street. Tyres polish two tracks in each lane; oil drips between them.
        float x = i.uv.x, lane = abs(abs(x) - 1.75), track = smoothstep(.42, .0, abs(lane - .78));
        base *= 1. - .16 * track; base *= 1. - .3 * smoothstep(.35, 0., lane) * smoothstep(.45, .8, mid.r);
        // Patches of newer asphalt.
        vec2 cell = floor(vec2(x * .28, i.uv.y * .11)); float patchy = step(.82, hash21(cell + 3.));
        base *= mix(1., .66, patchy * smoothstep(.0, .06, fine.r));
        float rub = smoothstep(.30, .62, fine.r * .6 + mid.r * .45 + .14 * texture(fronts, ua * 2.).g);
        float centre = (step(abs(abs(x) - .14), .055)) * step(.5, i.color.b);
        float side = step(abs(abs(x) - 3.55), .055) * step(.5, i.color.b);
        float walk = step(.5, i.color.g) * step(fract(x * .8), .5);
        base = mix(base, vec3(.62, .42, .06), centre * rub * .85);
        base = mix(base, vec3(.62), max(side, walk) * rub * .8);
        rough = mix(rough, .6, max(max(centre, side), walk) * rub);
    }
    vec3 n = normalize(i.normal);
    vec2 slope = (nr.rg * 2. - 1.) * sort.z * exp(-away * .012);
    float water = 0.;
    if (sort.x < 2.5) {
        // Water stands along the kerb, in the tracks and in shallow dips. It gets deep slowly, so it has no hard rim.
        float dip = mid.a * .55 + wide.a * .5 + i.color.a * .35 + (fine.a - .5) * .16 - .3 * texture(fronts, ua).g;
        water = smoothstep(1.30 - sort.y * .5, 1.52 - sort.y * .5, dip) * min(soaked.y, 1.);
    } else {
        base *= mix(.75, 1.15, fine.g);
        water = smoothstep(1.06 - sort.y * .5, 1.28 - sort.y * .5, mid.a * .6 + wide.a * .5) * soaked.y;
    }
    base *= mix(1., .60, soaked.x);
    rough = mix(rough, mix(.82, .60, smoothstep(.3, .7, mid.a)) + (nr.b - .7) * .4, soaked.x * (sort.x < 2.5 ? .9 : .35));
    // Rain water is brown with dirt: the ground shows through where it is shallow and is gone where it is deep.
    float film = smoothstep(0., .25, water), deep = smoothstep(.15, 1., water);
    vec3 silt = vec3(.052, .045, .034) * mix(.75, 1.25, mid.b);
    base = mix(base * mix(1., .62, film), silt, deep * .8);
    rough = mix(rough, mix(.34, .24, deep), film);
    slope *= 1. - .85 * film;
    // Gusts drive short waves over it, and the rain keeps the surface broken.
    float near = exp(-away * .035);
    vec2 blow = vec2(p.x * .8 + p.y * .6, p.y * .8 - p.x * .6);
    vec2 wave = vec2(noise2(blow * vec2(2.2, 6.) + vec2(0., -i.time * 5.)), noise2(blow * vec2(2.9, 5.1) + vec2(7., -i.time * 4.1))) - .5;
    vec2 chop = vec2(noise2(blow * vec2(9., 21.) + vec2(3., -i.time * 11.)), noise2(blow * vec2(11., 17.) - vec2(5., i.time * 9.))) - .5;
    slope += film * (wave * .16 + chop * .20 * near);
    if (sort.x < 1.5) rough += film * .10;
    if (away < 22.) slope += (rings(p, i.time).xy * .5 + rings(p * 1.7 + 3.1, i.time * 1.2).xy * .35) * soaked.z * mix(.04, 1., film) * smoothstep(22., 5., away);
    // Far away the waves are smaller than a pixel. They make the water duller instead.
    rough += film * .16 * (1. - near);
    s.normal = normalize(n + vec3(slope.x, 0., -slope.y));
    s.baseColor = base;
    s.roughness = clamp(rough, .2, 1.);
    s.metallic = 0.;
    // Houses and cars hide most of the low sky from the ground.
    s.occlusion = mix(sort.x < 1.5 ? .34 : .5, .62, film);
    s.alpha = 1.;
}
