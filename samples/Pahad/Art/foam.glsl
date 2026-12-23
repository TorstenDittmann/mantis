// Foam that a fall pushes out over its pool. uv holds meters across and down the stream from where the water lands.
float bubbles(vec2 p) {
    float web = abs(noise2(p * 2.1) - .5) * 1.3 + abs(noise2(p * 4.7 + 4.) - .5) * .9 + abs(noise2(p * 10.) - .5) * .4;
    return 1. - web;
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = i.uv;
    float far = length(q * vec2(.95, q.y < 0. ? 1.6 : .55));
    vec2 way = normalize(q + vec2(.0001, .5));
    // Two copies drift outward for a while and swap while the other cannot be seen.
    float t = i.time * .62, one = fract(t), two = fract(t + .5);
    float drift = mix(bubbles(q - way * two * 1.5 + 11.), bubbles(q - way * one * 1.5), 1. - abs(one * 2. - 1.));
    float cover = smoothstep(2.3, .1, far);
    float foam = smoothstep(1.02 - .95 * cover, 1.22 - .75 * cover, drift + .1);
    s.baseColor = vec3(.76, .82, .84);
    s.normal = normalize(vec3(drift - .5, 2., .5 - drift));
    s.roughness = .7;
    s.metallic = 0.;
    s.alpha = foam * smoothstep(0., .35, cover) * i.color.a;
}
