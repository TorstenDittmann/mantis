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
        // Water stands along the kerb, in the tracks and in shallow dips.
        float dip = mid.a * .55 + wide.a * .5 + i.color.a * .35 + (fine.a - .5) * .12 - .25 * texture(fronts, ua).g;
        water = smoothstep(1.20 - sort.y * .55, 1.215 - sort.y * .55, dip) * min(soaked.y, 1.);
    } else {
        base *= mix(.75, 1.15, fine.g);
        water = smoothstep(1. - sort.y * .5, 1.05 - sort.y * .5, mid.a * .6 + wide.a * .5) * soaked.y;
    }
    base *= mix(1., .50, soaked.x);
    rough = mix(rough, mix(.72, .42, smoothstep(.3, .7, mid.a)) + (nr.b - .7) * .4, soaked.x * (sort.x < 2.5 ? .9 : .35));
    base = mix(base, base * .30 + vec3(.004, .0035, .003), water);
    rough = mix(rough, .045, water);
    slope *= 1. - water;
    if (away < 14.) slope += rings(p, i.time).xy * .22 * soaked.z * mix(.05, 1., water) * smoothstep(14., 4., away);
    // Wind ruffles the puddles.
    slope += water * .035 * (vec2(noise2(p * 5. + i.time * 3.), noise2(p * 5.3 - i.time * 2.7)) - .5);
    s.normal = normalize(n + vec3(slope.x, 0., -slope.y));
    s.baseColor = base;
    s.roughness = clamp(rough, .04, 1.);
    s.metallic = 0.;
    // Houses and cars hide most of the low sky from rough ground. Still water shows them itself.
    s.occlusion = mix(sort.x < 1.5 ? .34 : .5, 1., water);
    s.alpha = 1.;
}
