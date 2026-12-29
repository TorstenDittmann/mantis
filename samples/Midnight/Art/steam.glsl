// Sample a closed orbit through the flow field, with two rising layers of vapor.
void unlit(inout Unlit u, SurfaceInput i) {
    float a = i.time * .523598776;
    vec2 p = vec2((i.uv.x - .5) * 2., i.uv.y);
    vec3 flow = vgpuCurlNoise(vec3(p * vec2(1.8, 2.4), 1.2 * sin(3. * a)), 2. * cos(3. * a), 27u);
    p += flow.xy * (.019 + .073 * p.y);
    p.x -= .34 * p.y * p.y;
    float vapor = 0.;
    for (int j = 0; j < 2; ++j) {
        float t = fract(i.time * .5 + .5 * float(j));
        vapor += sin(3.14159265 * t) * noise2(p * vec2(6., 4.) - vec2(0., 5. * t + 12. * float(j)));
    }
    float edge = 1. - smoothstep(.03, .21 + .62 * i.uv.y, abs(p.x));
    u.color = i.color.rgb * exposure.x;
    u.alpha = edge * (.13 + .76 * vapor) * (1. - smoothstep(.06, 1., i.uv.y));
}
