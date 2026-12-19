// Bluebells (mode 0) and bracket fungus (mode 1). UV and the vertex colour's red channel
// hold the model position of each flower or shelf.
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
    vec4 m = vec4(i.uv, i.instance.r, i.color.r);
    vec3 p = i.position;
    vec2 st = p.xz + p.y * vec2(.57, .93);
    s.metallic = 0.;
    if (pick.x < .5) {
        float petal = smoothstep(.73, .82, m.y);
        float angle = atan(-m.w, m.x - .128);
        float filaments = pow(clamp(.5 + .5 * cos(angle * 15. + m.y * 9.), 0., 1.), 7.);
        float throat = smoothstep(.96, 1., m.y) * smoothstep(.07, .03, length(vec2(m.x - .128, m.w)));
        vec3 bell = mix(vec3(.077, .058, .267), vec3(.59, .534, .849), m.z * smoothstep(.77, 1., m.y));
        bell *= .82 + .33 * filaments + .19 * cos(angle * 5.);
        vec3 base = mix(vec3(.048, .119, .018), mix(bell, vec3(.79, .419, .063), throat), petal);
        s.baseColor = base;
        s.roughness = .55;
        s.emissive = base * .08 * petal;
        return;
    }
    float ring = length(vec2(m.x, m.w + .094));
    float ray = atan(m.x, m.w + .094);
    float grain = fb(st * 63.);
    float band = sin(ring * 145. + grain * 2. + cos(ray * 5.));
    float crust = smoothstep(.15, .18, m.y);
    float pores = sin(ray * 69. + ring * 47.);
    vec3 base = mix(vec3(.64, .449, .231) * (.67 + .15 * pores), mix(vec3(.163, .042, .007), vec3(.489, .19, .042), .55 + .42 * band), crust) * (.57 + .67 * grain);
    s.baseColor = mix(base, vec3(.68, .512, .271), smoothstep(.309, .356, ring + .031 * grain));
    s.roughness = .75;
}
