// The ground of the crossing. The weights hold the shares of sand, mud, snow and rock. The vertex color tells what the wheels did to it:
// how far it is pressed together, how much lies loose on top, and in blue how high it stands over or under the untouched ground.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 2.7)), .3 + .4 * far)
#define SIDES(map, size) (texture(map, p.zy / size) * side.x + texture(map, p.xz / size) * side.y + texture(map, p.xy / size) * side.z)

// Ripples across the wind. Their steep side looks away from it, they end in forks, and now and then one runs into the next.
float ripple(vec2 p, float size) {
    vec2 q = p / size;
    float bend = noise2(q * vec2(.11, .16)) * 2.6 + noise2(q * vec2(.36, .30) + 7.) * .9;
    float f = fract(q.y + bend + q.x * .06);
    return f < .7 ? smoothstep(0., .7, f) : 1. - smoothstep(.7, 1., f);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(10., 70., away);
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    float pressed = clamp(i.color.r, 0., 1.), loosened = clamp(i.color.g, 0., 1.), deep = (i.color.b - .5) * 2.;
    float broad = noise2(p.xz * .19) * .55 + noise2(p.xz * .61 + 4.) * .45, wide = noise2(p.xz * .021) * .6 + noise2(p.xz * .057 + 3.) * .4;
    float fine = noise2(p.xz * 3.3) * .6 + noise2(p.xz * 9.1) * .4;
    vec3 side = i.normal * i.normal;
    side *= side;
    side /= side.x + side.y + side.z;
    float torn = max(pressed, loosened);

    vec4 grain = TILE(sand, p.xz, 1.6), plates = TILE(crust, p.xz, 2.4), sludge = TILE(mire, p.xz, 1.9), stone = mix(SIDES(rock, 3.1), SIDES(rock, 11.), .4), flakes = TILE(firn, p.xz, 2.2);

    // Dust from the dunes lies on the edge of the lake, and snow lies in patches at its border.
    vec4 rise = share + vec4(grain.a * .25, plates.a * .4, .12 + (broad - .5) * .8 + (fine - .5) * .2, stone.a * .7) * vec4(1., 1., 1., .9);
    rise *= step(.004, share);
    float top = max(max(rise.x, rise.y), max(rise.z, rise.w));
    vec4 blend = max(rise - top + mix(.10, .35, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    // ---- Sand: ripples on the back of a dune, streaks on the face where it slides.
    float lee = smoothstep(.34, .50, i.normal.z * 1.05), calm = (1. - lee) * (1. - smoothstep(.02, .35, torn)) * smoothstep(.18, .42, broad + .12);
    float near = 1. - smoothstep(9., 34., away), nearer = 1. - smoothstep(34., 130., away);
    const float e = .008;
    vec2 g = vec2(0.);
    float h = 0.;
    if (blend.x > .01) {
        float a = ripple(p.xz, .17), b = ripple(p.xz * .93 + 31., 1.1);
        h = a;
        g += vec2(ripple(p.xz + vec2(e, 0.), .17) - a, ripple(p.xz + vec2(0., e), .17) - a) / e * .010 * calm * near;
        const float w = .06;
        g += vec2(ripple(p.xz * .93 + 31. + vec2(w, 0.), 1.1) - b, ripple(p.xz * .93 + 31. + vec2(0., w), 1.1) - b) / w * .017 * calm * nearer;
        // Tongues of sand that slid down.
        vec2 q = vec2(p.x * 1.9 + noise2(p.xz * .4) * 2., p.z * .22);
        float tongue = noise2(q);
        g.x += (noise2(q + vec2(.12, 0.)) - tongue) * 1.3 * lee * nearer;
    }
    vec3 dune = mix(vec3(.52, .345, .195), vec3(.67, .50, .325), wide) * mix(.93, 1.06, broad);
    // Coarse, dark grains gather on the crests of the ripples.
    dune *= mix(1., mix(1.05, .86, h), calm * near * .8) * mix(vec3(1.), grain.rgb * 2., .55);
    // Fresh sand from below is damp, and a rut holds shade.
    dune *= mix(vec3(1.), vec3(.66, .62, .58), clamp(loosened * .55 + pressed * .75, 0., .85));

    // ---- Mud: a pale crust in plates, dark and wet where it broke.
    float broke = smoothstep(.04, .3, torn + (plates.a - .5) * .06);
    float damp = clamp(smoothstep(.52, .70, noise2(p.xz * .083 + 11.) * .6 + broad * .4) + broke, 0., 1.);
    vec3 pan = mix(vec3(.40, .315, .235), vec3(.50, .41, .32), wide) * mix(vec3(1.), plates.rgb * 2., .9) * mix(.35, 1.05, smoothstep(.05, .45, plates.a));
    vec3 bog = vec3(.115, .083, .058) * mix(vec3(1.), sludge.rgb * 2., .8);
    pan = mix(pan, bog, max(broke, damp * .55));

    // ---- Snow: drifts, blue in the depth, gray where the mud of the tires stayed.
    vec3 drift = mix(vec3(.74, .79, .87), vec3(.86, .88, .91), broad) * mix(vec3(1.), flakes.rgb * 2., .5);
    drift = mix(drift, vec3(.50, .58, .68), clamp(pressed * .75, 0., .7));
    drift *= mix(1., .93, loosened);

    // ---- Rock.
    vec3 cliff = mix(vec3(.20, .165, .14), vec3(.36, .30, .25), wide) * stone.rgb * 2.;
    float dusted = smoothstep(.62, .86, i.normal.y + (broad - .5) * .3) * .6;
    cliff = mix(cliff, mix(vec3(.46, .33, .21), vec3(.80, .84, .90), step(.5, share.z + .4 * share.w)), dusted);

    s.baseColor = dune * blend.x + pan * blend.y + drift * blend.z + cliff * blend.w;

    // Sand and snow stream over the ground in long threads.
    vec2 f = vec2(p.x * 2.1 - blown.x * .55 + noise2(p.xz * .33) * 2., p.z * .42 - blown.z * .42);
    float threads = smoothstep(.58, .88, noise2(f) * .6 + noise2(f * vec2(2.3, 1.9) + 7.) * .4) * smoothstep(.42, .66, noise2(p.xz * .11 - blown.xz * .10));
    threads *= blown.w * smoothstep(2., 7., away) * (blend.x + blend.z);
    s.baseColor = mix(s.baseColor, mix(vec3(.70, .50, .31), vec3(.86, .89, .94), blend.z), threads * .55);

    // The slope of the scanned detail stands in for a normal map.
    const float d = .004;
    vec2 x = p.xz + vec2(d, 0.), z = p.xz + vec2(0., d);
    float here = texture(sand, p.xz / 1.6).a * .10, cracks = texture(crust, p.xz / 2.4).a, lumps = texture(mire, p.xz / 1.9).a, flaky = texture(firn, p.xz / 2.2).a;
    vec2 gs = vec2(texture(sand, x / 1.6).a, texture(sand, z / 1.6).a) * .10 - here;
    vec2 gc = vec2(texture(crust, x / 2.4).a, texture(crust, z / 2.4).a) - cracks;
    vec2 gm = vec2(texture(mire, x / 1.9).a, texture(mire, z / 1.9).a) - lumps;
    vec2 gw = vec2(texture(firn, x / 2.2).a, texture(firn, z / 2.2).a) - flaky;
    vec2 scan = gs * blend.x * (1. + 5. * torn) + (gc * .5 * (1. - broke) + gm * (.25 + broke)) * blend.y + gw * .28 * blend.z * (1. + 1.6 * torn);
    g = g * blend.x + clamp(scan / d * .035, -1.4, 1.4) * (1. - far);
    // Lumps where a wheel threw it.
    if (loosened > .02 && away < 30.) {
        vec2 q = p.xz * 9.;
        float lump = noise2(q) + .5 * noise2(q * 2.3);
        g += vec2(noise2(q + vec2(.15, 0.)) + .5 * noise2((q + vec2(.15, 0.)) * 2.3) - lump, noise2(q + vec2(0., .15)) + .5 * noise2((q + vec2(0., .15)) * 2.3) - lump) / .15 * .30 * loosened * (1. - .6 * pressed) * (1. - smoothstep(12., 30., away));
    }
    s.normal = normalize(i.normal - vec3(g.x, 0., g.y) * (1. - .6 * threads));
    if (blend.w > .3) {
        // Rock takes its relief from the picture, seen from any side.
        vec3 a = dFdx(p), b = dFdy(p), u = cross(b, i.normal), v = cross(i.normal, a);
        float area = dot(a, u), relief = stone.a * .5;
        vec3 n = abs(area) * i.normal - clamp(sign(area) * (dFdx(relief) * u + dFdy(relief) * v), -.8 * abs(area), .8 * abs(area));
        s.normal = normalize(mix(s.normal, normalize(n), blend.w * (1. - .8 * far)));
    }

    float wet = blend.y * max(broke * .9, damp * .45);
    // Water stands in the deepest ruts of the lake.
    float pool = blend.y * smoothstep(.12, .24, -deep + (lumps - .5) * .10) * smoothstep(.2, .5, broke);
    s.normal = normalize(mix(s.normal, vec3(0., 1., 0.), pool * .92));
    s.baseColor = mix(s.baseColor, vec3(.035, .028, .021), pool * .8);
    float glitter = step(.955, noise2(p.xz * 390.)) * (1. - smoothstep(2., 16., away));
    s.roughness = mix(dot(blend, vec4(.94, .92, .72, .86)) - blend.z * glitter * .34 - blend.x * glitter * .2, mix(.34, .62, lumps), wet);
    s.roughness = mix(s.roughness, .06, pool);
    s.specular = mix(.55, 1., max(wet, blend.z));
    float hollow = clamp(-deep * 1.4, 0., .55);
    s.occlusion *= (1. - hollow * .7) * mix(1., .55 + .45 * dot(blend, vec4(1., plates.a, 1., stone.a)), 1. - .7 * far);
    s.metallic = 0.;
    s.alpha = 1.;
}
