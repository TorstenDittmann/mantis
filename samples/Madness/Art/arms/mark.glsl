// What a bullet leaves on a wall: a hole, the chipped ring around it and cracks. instance.x is the kind, 0 for stone, 1 for wood, 2 for metal and 3 for ice,
// and instance.y tells one mark from the next. UV runs from 0 to 1.
float speck2(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float cloudy2(vec2 p) { vec2 a = floor(p), f = p - a; f = f * f * (3. - 2. * f); return mix(mix(speck2(a), speck2(a + vec2(1., 0.)), f.x), mix(speck2(a + vec2(0., 1.)), speck2(a + 1.), f.x), f.y); }
// Soot of an explosion, thrown out in rays, and the hollow where it lay: 4 on stone, 5 on ice and snow.
void burnt(inout Surface s, vec2 p, float r, float seed, bool pale) {
    vec2 to = r > .001 ? p / r : vec2(1., 0.); float rays = cloudy2(to * 4.1 + seed) * .55 + cloudy2(to * 11. + seed * 2.) * .30 + cloudy2(to * 27. + seed) * .15, fine = cloudy2(p * 21. + seed), rough = cloudy2(p * 6. + seed);
    float reach = .34 + .62 * rays, soot = pow(clamp(1. - r / reach, 0., 1.), .85) * (.72 + .5 * fine), hollow = smoothstep(.23, .12, r + .08 * (rough - .5)), rim = smoothstep(.05, .0, abs(r - .22 - .05 * (rough - .5)));
    vec3 ice = mix(vec3(.30, .38, .44), vec3(.52, .60, .66), fine), stone = mix(vec3(.12, .117, .11), vec3(.21, .20, .19), fine);
    vec3 color = vec3(.014, .013, .013); color = mix(color, (pale ? ice : stone) * (.55 + .4 * rough), hollow * .55); color = mix(color, (pale ? vec3(.72, .77, .82) : stone * 1.3), rim * .55 * fine);
    s.baseColor = color; s.metallic = 0.; s.roughness = mix(.95, pale ? .35 : .9, hollow); s.alpha = max(clamp(soot * 1.35, 0., .94), max(hollow * .92, rim * .6)) * (1. - smoothstep(.90, 1., r)); s.occlusion *= mix(1., .55, hollow);
}
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.instance.x, seed = i.instance.y * 91.7;
    vec2 p = (i.uv - .5) * 2.; float r = length(p), way = atan(p.y, p.x);
    if (kind > 3.5) { burnt(s, p, r, seed, kind > 4.5); return; }
    bool wood = abs(kind - 1.) < .5, metal = abs(kind - 2.) < .5, ice = kind > 2.5;
    // The rim breaks out in shells, each as wide as it likes.
    float shell = cloudy2(vec2(cos(way), sin(way)) * 2.3 + seed), fine = cloudy2(p * 14. + seed), rough = cloudy2(p * 5. + seed);
    float ring = metal ? .26 : .30 + .34 * shell + .10 * (rough - .5);
    if (wood) { ring = .24 + .12 * shell + .5 * pow(abs(cos(way)), 9.) * (.4 + shell); }
    float chipped = 1. - smoothstep(ring - .05, ring + .02, r), hole = 1. - smoothstep(.105, .15, r + .03 * (fine - .5));
    // Cracks run out from the ring and thin away.
    float crack = 0.;
    for (int k = 0; k < 6; k++) {
        float at = (float(k) + speck2(vec2(float(k), seed))) * 1.047 + .35 * (cloudy2(vec2(r * 4., float(k) + seed)) - .5), off = abs(mod(way - at + 3.14159, 6.28318) - 3.14159) * r, reach = .45 + .55 * speck2(vec2(seed, float(k)));
        crack = max(crack, (1. - smoothstep(.004, .016, off)) * smoothstep(reach, .3, r));
    }
    if (wood || metal) crack = 0.;
    // How deep it is here, as a slope that light falls on.
    float bowl = chipped * smoothstep(0., ring, r); vec2 out2 = r > .001 ? p / r : vec2(0.);
    vec3 color; float rough2 = .9, alpha;
    if (wood) { color = mix(vec3(.34, .22, .12), vec3(.16, .09, .045), fine); alpha = chipped; s.metallic = 0.; }
    else if (metal) { color = mix(vec3(.50, .49, .47), vec3(.20, .19, .18), smoothstep(.12, .26, r)); alpha = chipped; rough2 = .35; s.metallic = 1.; }
    else if (ice) { color = vec3(.80, .88, .93) * (.8 + .3 * fine); alpha = max(chipped * .85, crack * .7); rough2 = .5; s.metallic = 0.; }
    else { color = mix(vec3(.30, .29, .28), vec3(.17, .165, .16), rough) * (.75 + .5 * fine); alpha = max(chipped, crack * .85); if (chipped < .5) color = vec3(.03); s.metallic = 0.; }
    // Dust and lead smear around it.
    float smear = (1. - smoothstep(.2, 1., r + .25 * (rough - .5))) * .35 * (1. - chipped);
    if (!ice) { color = mix(color, vec3(.05, .05, .055), smear > alpha ? 1. : 0.); alpha = max(alpha, smear); }
    color = mix(color, vec3(.006), hole); rough2 = mix(rough2, 1., hole); s.metallic *= 1. - hole; alpha = max(alpha, hole);
    // The bowl looks inward, so light from above strikes its lower lip.
    vec3 n = normalize(i.normal), tx = normalize(dFdx(i.position) - n * dot(n, dFdx(i.position))), ty = cross(n, tx); vec2 du = vec2(dFdx(i.uv.x), dFdx(i.uv.y)); vec2 e = normalize(du + 1e-9);
    vec2 local = vec2(dot(out2, e), dot(out2, vec2(-e.y, e.x))); float tilt = (chipped * (.9 - .5 * bowl) + .5 * (rough - .5) * chipped) * (metal ? .5 : 1.);
    s.normal = normalize(n - (tx * local.x + ty * local.y) * tilt);
    s.baseColor = color; s.roughness = rough2; s.alpha = alpha * (1. - smoothstep(.92, 1., r)); s.occlusion *= mix(1., .45, chipped);
}
