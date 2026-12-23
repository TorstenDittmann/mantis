// Dark water with slow rings around the bather and small waves from the wind.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    vec2 slope = vec2(0.);
    for (int k = 0; k < 4; k++) {
        float f = float(k), size = 7. * pow(1.9, f);
        vec2 way = vec2(cos(f * 2.4 + .6), sin(f * 2.4 + .6));
        slope += way * cos(dot(p, way) * size + i.time * sqrt(9.8 * size) * .35 + 5. * noise2(p * 2. + f)) * .02;
    }
    float r = length(p);
    slope += p / max(r, .05) * .05 * sin(r * 70. - i.time * 3.) * exp(-abs(r - .22) * 9.);
    float calm = 1. / (1. + .12 * dot(cameraPosition() - i.position, cameraPosition() - i.position));
    // The woods hide most of the sky that the water would mirror.
    s.occlusion = .3;
    s.normal = normalize(vec3(-slope.x * calm, 1., -slope.y * calm));
}
