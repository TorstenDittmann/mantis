// Clear old ice, black where it is deep. A lamp has to come close before one sees into it. White sheets of old breaks stand in it, strings of
// air rise through it, and its skin is dull with frost where nobody has touched it.
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
// A few long breaks, each a leaning sheet that shows only here and there, feathered to one side.
float sheets(vec2 q, float seed) {
    float white = 0.;
    for (int k = 0; k < 4; k++) {
        float r = hash21(vec2(float(k) + seed, 3.7)), lean = (r - .5) * 2.4, across = q.x * cos(lean) + q.y * sin(lean) + .16 * cloud(q * 1.7 + r * 30.) + .02 * noise2(q * 19.), along = q.y * cos(lean) - q.x * sin(lean);
        float d = fract(across * .42 + r * 7.) / .42, there = smoothstep(.50, .68, cloud(vec2(along * 1.1, floor(across * .42 + r * 7.) * 9. + r * 50.)));
        float feather = smoothstep(.30, .0, d) * (.25 + .75 * noise2(vec2(along * 34. + d * 16., d * 7.)));
        white += there * (smoothstep(.012, .0, d) * .8 + feather * .30);
    }
    return white;
}
float inside(vec3 p, float seed) {
    vec2 q = vec2(p.x * .4 + p.z, p.y) + seed;
    vec2 cell = floor(q * vec2(26., 9.)), f = fract(q * vec2(26., 9.)); float line_ = hash21(vec2(cell.x, seed)), r = hash21(cell + seed);
    float bubble = step(.80, line_) * step(.35, r) * smoothstep(.20, .10, length((f - vec2(.5, .3 + .4 * r)) * vec2(1., 2.2)));
    float veil = smoothstep(.55, 1., cloud(q * vec2(.9, 1.6) + 40.));
    return clamp(sheets(q, seed) + veil * .45 + bubble * .55, 0., 1.);
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), into = normalize(p - cameraPosition());
    float away = distance(p, cameraPosition()), white = 0., left = 1.;
    for (int k = 0; k < 3; k++) { float here = inside(p + into * (.02 + float(k) * .17), float(k) * 7.3); white += left * here * .55; left *= 1. - here * .55; }
    float rim = pow(1. - abs(dot(n, into)), 4.), fine = noise2(p.zy * 61. + p.x * 40.), frost = smoothstep(.50, .74, cloud(vec2(p.z + p.x, p.y) * 1.9 + 80.) + .10 * fine), far = smoothstep(4., 10., away);
    vec3 deep = vec3(.012, .030, .036), pale = vec3(.40, .46, .47);
    s.baseColor = mix(deep, pale, clamp(white * .8 + frost * (.35 + .35 * fine), 0., 1.));
    vec3 u = normalize(cross(vec3(0., 1., 0.), n) + 1e-4), v = cross(n, u);
    // It has thawed and frozen again in shallow cups.
    vec2 c = p.zy * 3.3 + p.x; float e = .06, h = cloud(c);
    s.normal = normalize(n + .75 * (u * (cloud(c + vec2(e, 0.)) - h) + v * (cloud(c + vec2(0., e)) - h)) / e * .22 + .22 * frost * u * (fine - .5));
    s.roughness = mix(.06, .62, max(frost, white * .5));
    s.metallic = 0.;
    s.alpha = clamp(.34 + .62 * white + .50 * frost + .4 * rim + .55 * far, 0., .97) * mix(.72, 1., i.instance.a);
}
