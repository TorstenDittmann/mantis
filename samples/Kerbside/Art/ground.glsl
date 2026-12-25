// The street an hour after rain. color.x picks the ground: 0 asphalt, 1 paving, 2 kerb stone, 3 white paint. color.y is how much water stands there. Only hollows and the gutter hold water. The rest has
// dried to a dull film, so the street is not a mirror.
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.x + .5);
    bool top = abs(i.normal.y) > .5;
    vec2 p = top ? i.position.xz : vec2(i.position.x, i.position.y);
    float broad = noise2(p * .31 + 3.), stain = noise2(p * .83 + 5.), spot = noise2(p * 4.7), fine = noise2(p * 23.);
    float away = 1. - smoothstep(14., 60., distance(i.position, cameraPosition()));
    s.metallic = 0.;
    bool road = kind == 0. || kind == 3.;
    vec2 at = road ? p / 3. : p / 1.8, far = vec2(at.y * .83 + at.x * .31, at.x * .83 - at.y * .31) * .37;
    vec3 base, more, d;
    if (road) { base = texture(asphalt, at).rgb; more = texture(asphalt, far).rgb; d = texture(asphaltdetail, at).rgb; }
    else { base = texture(paving, at).rgb; more = texture(paving, at * .125).rgb; d = texture(pavingdetail, at).rgb; }
    base *= .62 + .5 * (more.r + more.g + more.b) / max(.2, road ? .42 : 1.05);
    vec2 slope = (d.xy * 2. - 1.) * (road ? .8 : 1.);
    float rough = d.b;
    if (road) base = mix(base, base * vec3(.55, .53, .5), smoothstep(.45, .8, stain) * .5);
    if (kind == 2.) base = mix(base, vec3(.36, .35, .33), .55) * (.7 + .4 * spot);
    if (kind == 3.) {
        float wear = smoothstep(.62, .95, .3 * fine + .25 * spot + .25 * stain + (1. - d.b) * .7);
        base = mix(vec3(.66, .65, .6) * (.75 + .3 * broad), base, wear * .8);
        rough = mix(.6, rough, wear);
        slope *= .35 + .65 * wear;
    }
    // Water: the edge follows the stones, because the highest ones stay dry.
    // The road has sunk in front of the hotel, where every car stops.
    vec2 dip = (p - vec2(-.3, .62)) / vec2(4.4, 1.25);
    float hollow = road ? .5 * smoothstep(1.25, .35, length(dip)) : 0.;
    float level = i.color.y + hollow + .55 * (broad - .5) + .3 * (stain - .5) + .06 * (spot - .5) + .12 * (.6 - d.b);
    float moist = smoothstep(.22, .5, level), pool = top ? smoothstep(.56, .62, level) : 0.;
    base *= 1. - .45 * max(moist, pool);
    rough = mix(mix(rough, .34 + .4 * rough, moist), .045, pool);
    slope *= (1. - .3 * moist) * (1. - pool) * away;
    // A breath of wind.
    vec2 wind = vec2(noise2(p * 5. + i.time * vec2(.5, .3)), noise2(p * 5. + 17. - i.time * vec2(.4, .5))) - .5;
    slope += wind * .006 * pool * away;
    s.baseColor = base;
    s.roughness = clamp(rough, .04, 1.);
    if (top) s.normal = normalize(vec3(slope.x, 1., -slope.y));
}
