// Bare skin with pores, creases and uneven blood. The vertex color holds the tone.
// Texture coordinates follow the head, so nothing swims when it turns.
float creases(vec2 p) {
    float a = noise2(p * vec2(1., 2.6)), b = noise2(p.yx * vec2(1.7, 3.1) + 7.3);
    return .6 * abs(a - .5) + .4 * abs(b - .5);
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv * 520.;
    float height = .00022 * creases(p * .45) + .00009 * noise2(p * 1.9);
    // The slope of a height over the surface, from its change between pixels.
    vec3 dx = dFdx(i.position), dy = dFdy(i.position);
    vec3 r1 = cross(dy, i.normal), r2 = cross(i.normal, dx);
    float area = dot(dx, r1);
    vec3 slope = (dFdx(height) * r1 + dFdy(height) * r2) * sign(area);
    // Pores smaller than a pixel only make the skin duller.
    float near = 1. - smoothstep(.0006, .0025, length(dx) + length(dy));
    s.normal = normalize(abs(area) * i.normal - near * slope);
    float blood = noise2(p * .06) * .6 + noise2(p * .17 + 3.7) * .4;
    s.baseColor *= mix(vec3(1.12, .95, .93), vec3(.88, 1.05, 1.06), blood);
    s.roughness = clamp(s.roughness + .16 * (noise2(p * .8) - .5) + .08 * (1. - near), .2, 1.);
}
