// Leaves, grasses, rushes and sorrel. UV is the blade's own XY and the instance colour
// carries the tint and age. Thin blades let the low sun glow through them.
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
    vec3 p = i.position, n = i.normal;
    vec4 m = vec4(i.uv, i.instance.rg);
    vec2 st = p.xz + p.y * vec2(.57, .93);
    float f = fb(st * 2.6);
    float valley = abs(m.x - .016 * m.y);
    float midrib = smoothstep(.009, .001, valley);
    float rib = abs(fract((m.y - valley * 1.14 + valley * valley * 2.) * 10.) - .5);
    float vein = midrib + .64 * smoothstep(.067, .009, rib);
    float spots = noise2(m.xy * 21. + m.z * 5.);
    float age = clamp(.53 * m.z + .69 * spots - .29, 0., 1.);
    vec3 base = mix(vec3(.013, .059, .015), vec3(.112, .184, .033), age) * vec3(.76 + .31 * m.z, m.w, .8);
    base *= .44 + .23 * f + .31 * vein + .62 * m.y;
    s.baseColor = base * glow.y;
    s.roughness = .52;
    s.metallic = 0.;
    vec3 toSun = normalize(sun.xyz);
    // Light through the blade toward the camera.
    float through = pow(max(dot(-i.view, toSun), 0.), 4.);
    s.emissive = base * glow.x * (.18 + 1.06 * through) * max(toSun.y + .15, 0.);
}
