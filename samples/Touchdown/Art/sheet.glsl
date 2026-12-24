// A sheet of thrown water: whole at first, then torn into strands and drops along its path.
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = i.uv * 2. - 1.; float seed = i.data.x, age = i.data.y;
    vec2 q = vec2(i.uv.x * i.data.z, i.uv.y * i.data.w * .55);
    float a = textureLod(gas, vec3(q * .34 + seed * 7., seed * 3. + age * .10), 0.).r;
    float b = textureLod(gas, vec3(q * 1.1 - seed * 5., seed * 5. + age * .2), 0.).g;
    float c = textureLod(gas, vec3(q * 3.1 + seed * 11., seed), 0.).r;
    float shape = 1. - dot(p, p) * .95 + (a - .5) * 1.5 + (b - .5) * 1.0;
    float torn = shape - .30 - age * 1.0 + (c - .5) * (.7 + age * 1.6);
    float mass = smoothstep(0., .22, torn) * smoothstep(1., .75, age) * i.instance.a;
    float thick = clamp(torn * 1.1, 0., 1.) * i.instance.r;
    // Bright where light comes through a thin edge, brown and darker in the thick of it.
    float relief = clamp(.70 + (b - .5) * 1.3 + (c - .5) * .7 - p.y * .12, .25, 1.35);
    vec3 light = hazecolor.rgb * 1.25 + suncolor.rgb * .45;
    vec3 col = mix(mix(vec3(.58, .61, .62), vec3(.40, .36, .295), i.instance.g), mix(vec3(.40, .40, .37), vec3(.25, .205, .15), i.instance.g), thick) * light * relief * sunward.w * 1.35;
    float away = distance(i.position, cameraPosition()); col = mix(col, hazecolor.rgb * sunward.w, 1. - exp(-away * hazecolor.w));
    float dense = mass * mix(.42, .95, thick);
    u.color = col * dense; u.alpha = dense;
}
