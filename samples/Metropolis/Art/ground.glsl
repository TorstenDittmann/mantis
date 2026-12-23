// Streets. color.x picks the ground: 0 asphalt, 1 paving, 2 kerb stone, 3 white paint, 4 yellow tactile paving, 5 concrete.
// It has rained: water still stands in the hollows and along the kerbs, and lights the road up at dusk.
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.x + .5);
    vec2 p = abs(i.normal.y) > .5 ? i.position.xz : vec2(i.position.x + i.position.z, i.position.y);
    bool road = kind == 0. || kind == 3.;
    vec2 at = road ? p / 4.2 : p / 2.4;
    // A second, turned layer at another scale hides the repeat.
    vec2 far = vec2(at.y * .83 + at.x * .31, at.x * .83 - at.y * .31) * .37;
    vec3 base, more;
    vec3 d;
    if (road) { base = texture(asphalt, at).rgb; more = texture(asphalt, far).rgb; d = texture(asphaltdetail, at).rgb; }
    else { base = texture(paving, at).rgb; more = texture(paving, at * .125).rgb; d = texture(pavingdetail, at).rgb; }
    float broad = noise2(p * .21), stain = noise2(p * .83 + 5.), spot = noise2(p * 4.7), fine = noise2(p * 23.);
    base *= .62 + .5 * (more.r + more.g + more.b) / max(.2, road ? .42 : 1.05);
    vec2 slope = (d.xy * 2. - 1.) * (road ? .8 : 1.);
    float rough = d.b;
    // Oil and tyre marks on the road, gum and spills on the pavement.
    if (road) {
        base = mix(base, base * vec3(.55, .53, .5), smoothstep(.45, .8, stain) * .6);
        base *= .82 + .3 * broad;
    } else {
        float gum = smoothstep(.9, .93, noise2(p * 7.3 + 11.));
        base = mix(base, vec3(.06, .058, .055), gum * .7 * step(kind, 1.5));
        base *= mix(1., .6, smoothstep(.5, .85, stain));
    }
    if (kind == 2.) base = mix(base, vec3(.36, .35, .33), .55) * (.7 + .4 * spot);
    if (kind == 5.) { base = mix(base, vec3(dot(base, vec3(.33))), .6); slope *= .25; }
    if (kind == 3.) {
        // Thermoplastic paint, cracked and worn off by tyres.
        float wear = smoothstep(.38, .62, .55 * spot + .35 * fine + .3 * stain - .05 + (1. - d.b) * .25);
        base = mix(vec3(.66, .65, .6) * (.75 + .3 * broad), base, wear * .85);
        rough = mix(.6, rough, wear);
        slope *= .35 + .65 * wear;
    }
    if (kind == 4.) {
        vec2 q = fract(p / .3) - .5, dome = fract(p / .06) - .5;
        float raised = smoothstep(.38, .28, length(dome)), seam = smoothstep(.47, .49, max(abs(q.x), abs(q.y)));
        base = mix(vec3(.56, .36, .03), vec3(.3, .2, .05), smoothstep(.4, .9, stain * .6 + spot * .5)) * (1. - .5 * seam) * (.75 + .3 * raised);
        slope = dome * raised * 1.4;
        rough = .72;
    }
    float moist = damp.x * smoothstep(.3, .72, broad * .75 + stain * .35);
    float pool = abs(i.normal.y) > .5 ? damp.x * smoothstep(.79, .86, broad * .62 + stain * .3 + spot * .07 + i.color.y * .22 + (road ? .03 : -.05)) : 0.;
    base *= 1. - .45 * max(moist, pool);
    rough = mix(mix(rough, rough * .62, moist), .035, pool);
    slope *= 1. - .95 * pool;
    s.baseColor = base;
    s.roughness = clamp(rough, .04, 1.);
    s.metallic = 0.;
    float dist = distance(i.position, cameraPosition());
    slope *= 1. - smoothstep(25., 90., dist);
    if (abs(i.normal.y) > .5) s.normal = normalize(vec3(slope.x, 1., -slope.y) * vec3(1., sign(i.normal.y), 1.));
}
