// Everything built by hand. The whole part of uv.x says what it is made of, uv.y is a random number for each part.
// The instance's color tints it. An alpha under one is a piece that is still in the hand.

void surface(inout Surface s, SurfaceInput i) {
    int stuff = int(floor(i.uv.x));
    float roll = i.uv.y;
    vec3 p = i.position, n = abs(i.normal);
    vec2 flat2 = n.y > .7 ? p.xz : n.x > n.z ? p.zy : p.xy;
    float grain = noise2(flat2 * 9. + roll * 40.), soft = noise2(flat2 * 1.6 + roll * 17.);
    float rough = .85, metal = 0., tint = 1.;
    vec3 glow = vec3(0.);
    if (stuff == 0) {
        // Plaster, washed by the rain.
        s.baseColor *= .86 + .2 * soft + .07 * grain;
        rough = .9;
    } else if (stuff == 1) {
        s.baseColor *= .72 + .5 * noise2(vec2(flat2.x * 14. + roll * 50., flat2.y * 14. + roll * 9.) * vec2(1., .22));
        rough = .72;
    } else if (stuff == 2) {
        s.baseColor *= .76 + .28 * grain + .2 * soft;
        s.baseColor = mix(s.baseColor, vec3(.12, .15, .05), .4 * smoothstep(.62, .85, soft) * smoothstep(.2, .8, i.normal.y + .4));
        rough = .92;
    } else if (stuff == 3) {
        s.baseColor *= .6 + .75 * noise2(vec2(flat2.x * 34. + roll * 90., flat2.y * 4.));
        rough = .97;
    } else if (stuff == 4) {
        s.baseColor *= .74 + .3 * grain + .22 * soft;
        rough = .62;
    } else if (stuff == 5) {
        rough = .95;
    } else if (stuff == 6) {
        metal = .85;
        rough = .34;
    } else if (stuff == 7) {
        rough = .8;
        s.translucency = vec3(.25);
    } else if (stuff == 8) {
        // Window paper and lamp glass: dark by day, warm at night, each house on its own time.
        float lit = smoothstep(.15 + .5 * roll, .3 + .55 * roll, mood.x);
        float flicker = .9 + .1 * sin(i.time * (5. + 4. * roll) + roll * 30.);
        glow = s.baseColor * vec3(1.5, .8, .32) * lit * flicker * 1.7;
        s.baseColor = mix(vec3(.055, .04, .03), s.baseColor, .25 + .4 * lit);
        rough = .3;
        tint = 0.;
    } else if (stuff == 9) {
        s.baseColor *= .74 + .4 * grain;
        rough = .86;
    } else if (stuff == 10) {
        rough = .75;
        tint = 0.;
    } else if (stuff == 11) {
        glow = s.baseColor * vec3(4.5, 2.1, .6) * (.8 + .2 * sin(i.time * 11. + i.position.x * 7. + i.position.z * 5.));
        tint = 0.;
    } else if (stuff == 12) {
        vec2 q = p.xz * 2.2;
        float w = noise2(q + i.time * vec2(.24, .1)) - noise2(q + vec2(.18, 0.) + i.time * vec2(.24, .1));
        float v = noise2(q + 7. - i.time * vec2(.1, .2)) - noise2(q + vec2(7., 7.18) - i.time * vec2(.1, .2));
        if (i.normal.y > .7) s.normal = normalize(vec3(w * .5, 1., v * .5));
        rough = .07;
        tint = 0.;
    } else {
        s.baseColor *= .7 + .5 * grain;
        rough = .97;
    }
    s.baseColor *= mix(vec3(1.), i.instance.rgb, tint);
    s.occlusion *= i.color.a;
    if (i.instance.a < .99) {
        float rim = pow(1. - abs(dot(i.normal, i.view)), 2.);
        vec3 light = i.instance.a > .4 ? vec3(1., .7, .28) : vec3(1., .12, .05);
        s.baseColor = mix(s.baseColor, light, i.instance.a > .4 ? .12 : .6);
        glow += light * (.05 + .35 * rim) * mood.w;
    }
    s.emissive = glow;
    s.roughness = rough;
    s.metallic = metal;
    s.alpha = 1.;
}
