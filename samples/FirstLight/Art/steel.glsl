// Hammered plate steel (mode 0) and brass trim (mode 1). UV is plate space, the vertex
// colour carries the rim and dent masks from Wear.cs. Rust, scuffs, pits and scratches
// are authored in plate space so they stay on the armour as it moves.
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
    vec3 n = s.normal;
    // UV1 is plate space for the metal plate scan; UV carries the rim and dent masks.
    vec3 scan = s.baseColor;
    float scanRough = s.roughness, scanOcclusion = s.occlusion;
    vec4 m = vec4(i.uv1 / 2.56, i.uv);
    vec2 a = i.uv1;
    float plate = fb(a * 3.1);
    float patina = fb(a * 6.7 + 1.14 * scan.r);
    float oxide = fb(a * 32.);
    float pits = smoothstep(.779, .908, noise2(a * 82. + patina * 2.9));
    float temper = clamp(dot(scan, vec3(.4, .43, .17)) * 1.6, 0., 1.);
    float micro = noise2(a * 147.);
    float scuff = smoothstep(.49, .77, .51 * patina + .31 * oxide + .29 * micro);
    float edge = clamp(m.z * 1.34 + .37 * m.w, 0., 1.);
    float wear = smoothstep(.65, 1.03, edge * .56 + oxide * .46 + micro * .16);
    float rust = smoothstep(.6, .76, .49 * patina + .38 * oxide + .21 * micro + .19 * m.w + .065 * (1. - edge)) * (1. - wear);
    vec2 g = a * vec2(8., 12.);
    vec2 scar = vec2(0.);
    for (int l = 0; l < 4; l++) {
        vec2 h = g * vec2(.54, 3.7);
        vec2 cell = floor(h), q = fract(h) - .5;
        float k0 = hash21(cell + float(l) * 4.);
        float d = q.y + (k0 - .5) * q.x * .48 + .044 * (noise2(a * 74.) - .5);
        float line = 1. - smoothstep(.009, .086, abs(d));
        float cut = line * smoothstep(.49, .11, abs(q.x)) * smoothstep(.707, .92, k0) * (.59 + .47 * micro);
        scar.x = max(scar.x, cut); scar.y += sign(d) * cut;
        g = vec2(dot(g, vec2(.763, -.716)), dot(g, vec2(.716, .763))) + 8.09;
    }
    float gouge = 0., lip = 0.;
    if (m.x > 1.1 && pick.x < .5) {
        bool brow = m.x > 1.96;
        vec2 q = m.xy - (brow ? vec2(2.04, 1.62) + vec2(.006, 1.794) : vec2(1.02, .81) + vec2(.389, 1.489));
        vec2 blade = brow ? vec2(.79, -.61) : vec2(.94, .34);
        float along = dot(q, blade);
        float across = dot(q, vec2(-blade.y, blade.x)) + .004 * sin(19. * along) + .0013 * (micro - .5);
        float depth = (1. - smoothstep(.028, brow ? .064 : .105, abs(along))) * (.73 + .27 * micro);
        float d = min(abs(across), .0013 + abs(across - .009 + .041 * along));
        gouge = depth * (1. - smoothstep(.001, .004, d));
        lip = depth * (1. - smoothstep(.0003, .0018, abs(d - .004)));
    }
    bool brass = pick.x > .5;
    vec3 metal = brass ? vec3(.99, .63, .26) : vec3(.56, .6, .64);
    vec3 polished = brass ? vec3(1., .78, .42) : vec3(.85, .92, 1.);
    vec3 oxidation = brass ? vec3(.029, .129, .103) : vec3(.162, .061, .021);
    metal = mix(metal, polished, .7 * wear + .4 * lip + .15 * scar.x);
    metal *= (.72 + .5 * temper) * (1. - .72 * pits) * (1. - .32 * m.w) * (1. - .36 * scuff) * (1. - .78 * gouge);
    s.baseColor = mix(metal, oxidation * 1.6, rust * .84);
    s.metallic = 1. - .9 * rust;
    s.roughness = clamp(.06 + .3 * scanRough + .1 * plate + .25 * rust + .125 * scuff + .21 * m.w + .16 * pits - .16 * wear - .095 * temper, .06, .73);
    vec2 slope = vec2(.021, -.026) * scar.y + .018 * (micro - .5) + .065 * pits + vec2(.031, -.021) * (oxide - .5);
    s.normal = detail(n, slope, vec3(.8, .07, .6));
    s.occlusion = scanOcclusion * (1. - .3 * m.w);
}
