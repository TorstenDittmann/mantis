// The hair of Sarugami and of its monkeys, painted. Vertex color: x from brown (0) to white (1), y a number of the lock, z how open to the light, w the way along the lock, and 2 more where the end is gilded.
//= HAND vec4(.8, 5., .7, .12) HOLD .35
void surface(inout Surface s, SurfaceInput i) {
    float tone = clamp(i.color.x, 0., 1.), dice = i.color.y, gilded = step(1.5, i.color.w), along = clamp(i.color.w - 2. * gilded, 0., 1.), open = clamp(i.color.z, 0., 1.), big = noise2(i.uv * vec2(6., 14.) + dice * 31.), up = smoothstep(-.4, .9, normalize(i.normal).y);
    vec3 dark = mix(vec3(.036, .026, .034), vec3(.150, .100, .078), .4 * big + .6 * up), fawn = mix(vec3(.150, .110, .100), vec3(.440, .330, .230), .4 * big + .6 * up), white = mix(vec3(.420, .390, .400), vec3(.900, .850, .730), .35 * big + .65 * up), c = tone < .45 ? mix(dark, fawn, tone / .45) : mix(fawn, white, smoothstep(.45, .85, tone));
    float hair = noise2(vec2(i.uv.x * 4. + dice * 9., i.uv.y * 150.)); c *= mix(vec3(.60, .56, .64), vec3(1.06), smoothstep(.30, .56, hair + .25 * (big - .5)));
    c *= mix(vec3(.26, .20, .30), vec3(1.), smoothstep(.02, .45, along)); float gold = gilded * smoothstep(.52, .60, along + .10 * (big - .5)); c = mix(c, mix(vec3(.300, .130, .020), vec3(.980, .640, .170), .35 * big + .75 * up), gold); c *= mix(vec3(.45, .40, .54), vec3(1.), open);
    s.baseColor = c; s.roughness = mix(.85, .42, gold); s.metallic = 0.; s.specular = mix(.3, .7, gold); s.occlusion = mix(.45, 1., open * smoothstep(0., .4, along)); s.translucency = vec3(0.); s.alpha = 1.;
}
