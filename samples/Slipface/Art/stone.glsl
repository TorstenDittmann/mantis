// Boulders. Sand lies around their feet and snow on their backs.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, side = i.normal * i.normal;
    side *= side;
    side /= side.x + side.y + side.z;
    vec4 a = texture(rock, p.zy / 2.3) * side.x + texture(rock, p.xz / 2.3) * side.y + texture(rock, p.xy / 2.3) * side.z;
    float broad = noise2(p.xz * .7 + p.y) * .6 + noise2(p.zy * 1.9) * .4;
    vec3 u = dFdx(p), v = dFdy(p), ru = cross(v, i.normal), rv = cross(i.normal, u);
    float area = dot(u, ru), relief = a.a * .10;
    s.normal = normalize(abs(area) * i.normal - clamp(sign(area) * (dFdx(relief) * ru + dFdy(relief) * rv), -.8 * abs(area), .8 * abs(area)));
    vec3 color = mix(vec3(.17, .13, .105), vec3(.37, .29, .225), broad) * a.rgb * 2. * i.instance.rgb;
    float up = i.normal.y + (broad - .5) * .7 + (a.a - .5) * .4;
    color = mix(color, vec3(.52, .37, .23), smoothstep(.55, .95, up) * .55 * (1. - i.instance.a));
    float cap = smoothstep(.42, .60, up) * i.instance.a;
    s.baseColor = mix(color, vec3(.80, .84, .90), cap);
    s.normal = normalize(mix(s.normal, i.normal, cap * .7));
    s.roughness = mix(.88, .75, cap);
    s.occlusion *= mix(.55, 1., a.a);
    s.metallic = 0.;
    s.alpha = 1.;
}
