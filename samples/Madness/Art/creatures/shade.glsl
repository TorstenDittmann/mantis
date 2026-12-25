// One of them made of nothing but light. instance: how much of it is there, a number of its own.
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 n = normalize(i.normal); float facing = abs(dot(n, i.view)), rim = pow(1. - facing, 2.2), t = cameraPosition().x * 0. + i.instance.y; vec2 q = i.uv * 9.;
    float veil = noise2(q + vec2(0., i.position.y * 2.3)) * .6 + noise2(i.uv * 31. + t) * .4, lines = smoothstep(.72, .98, abs(2. * noise2(i.uv * 17. + 3.) - 1.)), foot = smoothstep(-.2, .7, veil - .2);
    float much = i.instance.x * (rim * 1.15 + .10 + .16 * lines) * (.55 + .6 * foot); vec3 hue = mix(vec3(.42, 1., .66), vec3(.80, .62, 1.15), rim * .6 + veil * .2); u.color = hue * much * .62; u.alpha = much * .10;
}
