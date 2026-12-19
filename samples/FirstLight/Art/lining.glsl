// Mail, leather, waxed welts, straps, garnet enamel and blackened slits. The vertex
// colour's red channel selects the finish; UV is the part's plate space.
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
    // UV1 tiles the brown leather scan; UV carries the finish and the height in the part.
    float hide = s.baseColor.r;
    vec4 m = vec4(i.uv1 / 2.62, i.uv);
    float rim = pow(clamp(1. - abs(dot(n, i.view)), 0., 1.), 3.);
    s.emissive = vec3(0.);
    if (m.z < 1.5) {
        vec2 mail = m.xy * vec2(95., 137.);
        float shine = 0., occlude = 0.;
        for (int j = 0; j < 2; j++) {
            vec2 w = mail + float(j) * vec2(.5, .5);
            vec2 d = fract(w) - .5; d.y += (j == 1 ? .27 : -.27) * d.x;
            float dst = length(d * vec2(1.16, 1.)) - .356;
            float wire = smoothstep(.109, .035, abs(dst));
            shine = mix(shine, (.028 + .34 * pow(clamp(.5 + d.y - d.x * .54, 0., 1.), 3.)) * (1. - 7. * abs(dst)), wire);
            occlude = max(occlude, wire);
        }
        float link = 1. - smoothstep(.0, 1., length(fwidth(mail)));
        s.baseColor = mix(vec3(.3, .32, .35), vec3(.5, .54, .6) * (.6 + shine), link * occlude) * mix(.55, 1., mix(.6, occlude, link));
        s.metallic = .9;
        s.roughness = mix(.55, .32, link);
        s.occlusion = mix(.6, .35 + .65 * occlude, link);
    } else if (m.z < 4.5 || m.z > 6.5) {
        float pores = fb(m.xy * 107.);
        float crease = fb(m.xy * vec2(19., 89.) + pores * .48);
        float polish = smoothstep(.44, .77, pores * .43 + .57 * crease);
        float dust = smoothstep(.07, .013, m.w + .018 * (pores - .5));
        vec3 stain = m.z < 2.5 ? vec3(.024, .014, .011) : (m.z < 3.5 ? vec3(.43, .194, .066) : vec3(.137, .043, .018));
        if (m.z > 6.5) stain = vec3(.073, .023, .012);
        float lay = m.z < 3.5 ? .76 + .23 * cos(1220. * m.w) : .72 + .49 * crease;
        vec3 base = stain * lay * (.49 + 3.43 * hide) * (.79 + .63 * polish);
        if (m.z > 2.5 && m.z < 3.5) base *= .42 + .58 * smoothstep(.25, .34, abs(fract(121. * m.x) - .5));
        float spatter = smoothstep(.52, .81, noise2(m.xy * 99.) + .21 * pores) * smoothstep(.159, .014, m.w);
        base = mix(base, vec3(.089, .054, .021) * (.44 + .75 * pores), clamp(dust * .42 + spatter * .71, 0., 1.));
        s.baseColor = base;
        s.metallic = 0.;
        s.roughness = .62 - .3 * polish;
        s.normal = detail(normalize(i.normal + 1.31 * (n - i.normal)), vec2(.047 * (pores - .5)), vec3(.24, .09, 1.));
        s.emissive = vec3(.194, .156, .127) * (.3 + polish) * rim * .12;
    } else if (m.z < 5.5) {
        s.baseColor = vec3(.19, .002, .007);
        s.metallic = 0.;
        s.roughness = .08;
        s.emissive = vec3(.65, .012, .009) * (.04 + .69 * pow(clamp(-n.y + .12, 0., 1.), 3.)) + rim * vec3(.17, .02, .02);
    } else {
        s.baseColor = vec3(.005, .003, .002);
        s.metallic = 0.;
        s.roughness = .5;
    }
}
