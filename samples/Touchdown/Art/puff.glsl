// A small cloud of dust or spray on a card. Noise from the storm's own volume eats its rim as it ages.
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = i.uv * 2. - 1.; float r = length(p);
    float c = cos(i.data.x), s = sin(i.data.x); vec2 q = mat2(c, s, -s, c) * p;
    vec4 a = textureLod(gas, vec3(q * .22 + i.data.y, i.data.y * 3. + i.data.z * .15), 0.);
    vec4 b = textureLod(gas, vec3(q * .55 - i.data.y, i.data.y * 5. + i.data.z * .3), 0.);
    float shape = 1. - r + (a.r - .5) * 1.1 + (b.g - .5) * .45 - .18;
    float mass = smoothstep(0., .75, shape) * i.instance.a;
    // Lit from above and from the sun's side: the noise serves as height.
    float relief = clamp(.62 + (a.r - .5) * 1.3 + (b.g - .5) * .5 - p.y * .28, .2, 1.3);
    vec3 light = hazecolor.rgb * 1.15 + suncolor.rgb * .35;
    vec3 col = i.instance.rgb * light * relief * sunward.w * 1.45;
    col += i.instance.rgb * vec3(.6, .74, 1.) * bolt.w * .4;
    float away = distance(i.position, cameraPosition()), air = 1. - exp(-away * hazecolor.w * 1.0);
    col = mix(col, hazecolor.rgb * sunward.w, air);
    u.color = col * mass; u.alpha = mass;
}
