// Red wool of the scarf (mode 0) and the embroidered cape (mode 1). The cape's UV spans
// the cloth from collar to hem.
float fb(vec2 p) {
    float sum = 0., a = .51;
    for (int k = 0; k < 6; k++) { sum += a * noise2(p); p = vec2(1.68 * p.x + 1.23 * p.y, 1.68 * p.y - 1.23 * p.x) + 3.1; a *= .51; }
    return sum;
}
float fb3(vec2 p) { return .57 * noise2(p) + .29 * noise2(p * 2.07 + 3.1) + .14 * noise2(p * 4.13 + 7.7); }
// Slope of a band-limited height field, standing in for a scanned normal map.
vec2 bump(vec2 p) {
    float c = fb3(p);
    return vec2(fb3(p + vec2(.11, 0.)) - c, fb3(p + vec2(0., .11)) - c) * 9.;
}
vec3 detail(vec3 n, vec2 xy, vec3 tangent) {
    vec3 b = normalize(cross(n, tangent) + vec3(.0001));
    return normalize(n + cross(b, n) * xy.x + b * xy.y);
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 m = i.uv;
    vec3 n = s.normal;
    vec2 weave = m * vec2(4., 5.) * 9.;
    float yarn = .5 + .5 * sin(weave.x * 6.283) * sin(weave.y * 6.283);
    float fuzz = fb(m * vec2(60., 75.));
    vec3 base = vec3(.391, .014, .023) * (.23 + 1.57 * (.35 + .3 * fuzz + .1 * yarn)) * (.75 + .2 * yarn);
    vec3 emit = vec3(0.);
    if (pick.x > .5) {
        float u = min(m.x, 1. - m.x);
        float soil = smoothstep(.69, .99, m.y + .21 * (fb(m * 19.) - .4));
        base = mix(base, vec3(.091, .044, .028), soil * .91);
        base *= .74 + .38 * fb(m * 48.);
        vec3 gold = vec3(0.);
        float thread = 0.;
        if (abs(u - .034) < .004 && fract(m.y * 117.) < .68) { gold = vec3(.64, .32, .09); thread = 1.; }
        if (abs(u - .043) < .005 || abs(m.y - .967) < .006 || abs(u - .02) < .003) { gold = vec3(.84, .41, .094); thread = 1.; }
        vec2 sig = (m - vec2(.5, .38)) * vec2(1., 1.32);
        float r = length(sig), ang = atan(sig.x, sig.y);
        if (abs(r - .154 - .016 * cos(16. * ang)) < .003 || abs(r - .165 - .016 * cos(16. * ang)) < .002 || abs(u - .072 - .008 * sin(m.y * 147.)) < .002) { gold = vec3(.76, .325, .047); thread = 1.; }
        if (abs(r - .122) < .004 || r < .044 || abs(r - .071) < .003 || r < .198 && r > .08 && abs(sin(ang * 8.)) < .11 * (.198 - r) * 10.) { gold = vec3(.93, .524, .132); thread = 1.; }
        float chain = abs(u - .057 - .0075 * sin(m.y * 133.));
        float stitch = smoothstep(.0037, .0005, chain) * (.61 + .39 * sin(m.y * 677.));
        if (thread > 0.) { base = gold; s.metallic = .55; s.roughness = .38; }
        else { s.metallic = 0.; s.roughness = .92; }
        emit += vec3(.39, .187, .045) * stitch * .3;
    } else {
        s.metallic = 0.;
        s.roughness = .92;
    }
    float fuzzLight = pow(clamp(1. - abs(dot(n, i.view)), 0., 1.), 3.);
    s.baseColor = base * (.68 + .66 * fb(m * 38.));
    s.emissive = emit + (base * .38 + vec3(.039, .023, .016)) * fuzzLight * .5 * nap.x;
    s.normal = detail(n, bump(m * vec2(40., 50.)) * .35, vec3(.99, .01, .1));
}
