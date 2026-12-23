// Everything built by hand. The whole part of uv.x says what it is made of, uv.y is a random number for each part.
// The instance's color tints it. An alpha under one is a piece that is still in the hand.

// How much a grain of this size rises toward the two directions of a face.
vec2 rise(vec2 p) {
    float h = noise2(p);
    return vec2(noise2(p + vec2(.35, 0.)) - h, noise2(p + vec2(0., .35)) - h);
}

void surface(inout Surface s, SurfaceInput i) {
    int stuff = int(floor(i.uv.x));
    float roll = i.uv.y;
    vec3 p = i.position, n = abs(i.normal);
    vec2 flat2 = n.y > .7 ? p.xz : n.x > n.z ? p.zy : p.xy;
    // What somebody carries close to the eye has no grain of its own, or it would swim through the world's.
    bool carried = i.instance.a > 1.5;
    if (carried) flat2 = vec2(roll * 31., roll * 17.);
    float grain = noise2(flat2 * 9. + roll * 40.), soft = noise2(flat2 * 1.6 + roll * 17.);
    float rough = .85, metal = 0., tint = 1.;
    vec3 glow = vec3(0.);
    vec2 bump = vec2(0.);
    float close = 1. - smoothstep(18., 48., distance(p, cameraPosition()));
    if (stuff == 0) {
        // Plaster, washed by the rain.
        // Rain has washed it from above, and the ground has splashed it from below.
        float streak = noise2(vec2(flat2.x * 5. + roll * 9., flat2.y * .7));
        s.baseColor *= .8 + .18 * soft + .07 * grain + .1 * streak;
        s.baseColor = mix(s.baseColor, s.baseColor * vec3(.72, .6, .46), .5 * smoothstep(.62, .85, streak * .5 + soft * .5));
        bump = rise(flat2 * 11.) * .3 + rise(flat2 * 3.) * .22;
        rough = .9;
    } else if (stuff == 1) {
        s.baseColor *= .72 + .5 * noise2(vec2(flat2.x * 14. + roll * 50., flat2.y * 14. + roll * 9.) * vec2(1., .22));
        bump = rise(flat2 * vec2(16., 3.) + roll * 30.) * .4;
        rough = .68;
    } else if (stuff == 2) {
        s.baseColor *= .76 + .28 * grain + .2 * soft;
        // Lichen in gray and ochre, and moss where rain stays.
        float patch_ = noise2(p.xz * .55 + p.y * .4), spot = noise2(flat2 * 4.3 + 11.);
        s.baseColor = mix(s.baseColor, vec3(.4, .4, .35), .45 * smoothstep(.62, .75, spot));
        s.baseColor = mix(s.baseColor, vec3(.3, .22, .08), .35 * smoothstep(.7, .8, noise2(flat2 * 3.1 + 40.)));
        s.baseColor = mix(s.baseColor, vec3(.05, .085, .02), .85 * smoothstep(.5, .8, patch_ * .6 + soft * .25 + .22 * i.normal.y + .1 * (grain - .5)));
        bump = rise(flat2 * 9. + roll * 40.) * .75 + rise(flat2 * 24.) * .4;
        rough = .9;
    } else if (stuff == 3) {
        s.baseColor *= .6 + .75 * noise2(vec2(flat2.x * 34. + roll * 90., flat2.y * 4.));
        bump = rise(vec2(flat2.x * 30. + roll * 90., flat2.y * 4.)) * .8;
        rough = .97;
    } else if (stuff == 4) {
        s.baseColor *= .66 + .3 * grain + .22 * soft + .16 * roll;
        s.baseColor = mix(s.baseColor, vec3(.2, .2, .12), .3 * smoothstep(.6, .8, noise2(p.xz * 1.3 + p.y)));
        bump = rise(flat2 * 8. + roll * 40.) * .45;
        rough = .5 + .25 * grain;
    } else if (stuff == 5) {
        s.baseColor *= .88 + .2 * noise2(flat2 * 40.);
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
        glow = s.baseColor * vec3(1.5, .8, .32) * lit * flicker * 1.15;
        s.baseColor = mix(vec3(.055, .04, .03), s.baseColor, .25 + .4 * lit);
        rough = .3;
        tint = 0.;
    } else if (stuff == 9) {
        s.baseColor *= .66 + .4 * grain + .16 * roll;
        bump = rise(flat2 * 14. + roll * 20.) * .5;
        rough = .86;
    } else if (stuff == 10) {
        rough = .75;
        tint = 0.;
    } else if (stuff == 11) {
        glow = s.baseColor * vec3(3., 1.45, .45) * (.8 + .2 * sin(i.time * 11. + i.position.x * 7. + i.position.z * 5.));
        tint = 0.;
    } else if (stuff == 12) {
        vec2 q = p.xz * 2.2;
        float w = noise2(q + i.time * vec2(.24, .1)) - noise2(q + vec2(.18, 0.) + i.time * vec2(.24, .1));
        float v = noise2(q + 7. - i.time * vec2(.1, .2)) - noise2(q + vec2(7., 7.18) - i.time * vec2(.1, .2));
        if (i.normal.y > .7) s.normal = normalize(vec3(w * .3, 1., v * .3));
        // Still water holds the sky.
        s.baseColor *= .45;
        rough = .045;
        tint = 0.;
    } else {
        s.baseColor *= .7 + .5 * grain;
        rough = .97;
    }
    if (close > 0. && stuff != 12 && !carried) {
        vec3 u = n.y > .7 ? vec3(1., 0., 0.) : n.x > n.z ? vec3(0., 0., 1.) : vec3(1., 0., 0.), v = n.y > .7 ? vec3(0., 0., 1.) : vec3(0., 1., 0.);
        s.normal = normalize(s.normal - (u * bump.x + v * bump.y) * close);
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
