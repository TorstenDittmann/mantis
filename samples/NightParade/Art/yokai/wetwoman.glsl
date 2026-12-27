//= HAND vec4(1.3, 3.2, .6, .22) HOLD .22
// All of the wet woman, in few large colours: a pale robe, blue-black hair, a snake of dark water green. The only red is what she holds, and her tongue.
// Color w says what it is: 0 her long body, .25 her hair, .4 her robe, .6 the tongue, .8 the child in its cloth, .95 its hand.
//   her body: color x the angle from the belly in turns, y metres below the throat, z how thick it is there
//   her robe: color x the same angle, y metres below the throat (10 and more: along a sleeve), z how deep in a fold
//   the child: color xyz where the point was when it was made; instance x how much of it is stone, y how wet it is
float cloud(vec2 p) { return .62 * noise2(p) + .38 * noise2(p * 2.13 + 7.1); }
float cloud3(vec3 p) { return .5 * (cloud(p.xz) + cloud(p.xy + p.z + 9.1)); }
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.color.a, open = 1., rough = .6; vec3 n = normalize(i.normal), c;
    if (kind < .2) {
        float a = i.color.x - .5, y = i.color.y, side = abs(a) * 2., broad = cloud(vec2(a * 6., y * 2.5)); // side: 1 at the belly, 0 on the back
        // Large saddles with a pale rim, left and right in turn.
        float spot = abs(fract(y / .82 + .25 * sign(a)) - .5) * .82, ring = length(vec2(spot, (side - .30) * .56)) + .05 * (broad - .5);
        c = mix(vec3(.026, .072, .066), vec3(.075, .130, .070), smoothstep(.10, .60, side)); c = mix(vec3(.012, .026, .046), c, smoothstep(.170, .185, ring)); c = mix(c, vec3(.36, .33, .19), smoothstep(.036, .020, abs(ring - .200)));
        c = mix(c, vec3(.012, .026, .046), smoothstep(.07, .03, side)); float plate = smoothstep(.70, .74, side); c = mix(c, mix(vec3(.12, .10, .08), vec3(.40, .35, .23), smoothstep(.06, .14, abs(fract(y / .10) - .5))), plate); open = mix(1., .6, smoothstep(.75, 1., side)); rough = .38;
        // Where she begins she is still a woman, and it is hard to say where that ends.
        float skin = smoothstep(.95, .70, y + .5 * (broad - .5)); c = mix(c, vec3(.34, .30, .27), skin); s.scatter = vec3(.10, .05, .03) * skin;
    } else if (kind < .3) {
        // Each lock has one tone, and the cold light lies on it in one long stroke.
        float one = i.color.r, along = i.uv.y, across = abs(i.uv.x * 2. - 1.); c = mix(vec3(.010, .016, .036), vec3(.030, .044, .082), one); float light = smoothstep(.62, .25, abs(i.uv.x - .30) * 5.) * smoothstep(.05, .18, along) * smoothstep(.62 + .3 * one, .40, along) * step(.35, one); c = mix(c, vec3(.17, .25, .36), light * .8);
        rough = .42; open = mix(.6, 1., 1. - across * across); if (dot(n, i.view) < 0.) n = -n;
    } else if (kind < .5) {
        // A robe that has never been dry: pale where it is stretched, blue in the folds, and at the hem the pond has come up in it.
        float sleeve = step(5., i.color.y), y = i.color.y - 10. * sleeve, fold = clamp(i.color.z, 0., 1.), broad = cloud(vec2(i.color.x * 5., y * 4.)); c = mix(vec3(.34, .335, .31), vec3(.235, .255, .285), broad); c = mix(c, vec3(.065, .090, .160), smoothstep(.35, .85, fold) * mix(.85, .45, sleeve));
        float stain = mix(smoothstep(.95, 1.60, y + .5 * (broad - .5)), smoothstep(.55, 1.05, fold + .35 * (broad - .5)), sleeve); c = mix(c, vec3(.040, .062, .060), stain * .85); if (i.uv.x > 2.) c = vec3(.035, .050, .105); open = mix(1., .6, fold); s.translucency = vec3(.07, .07, .06) * sleeve; if (dot(n, i.view) < 0.) { n = -n; c *= .6; }
    } else if (kind < .7) { c = mix(vec3(.55, .035, .050), vec3(.20, .012, .035), smoothstep(.2, .9, i.uv.y)); rough = .3; s.scatter = vec3(.10, .015, .012); }
    else if (kind > .9) { float turned = smoothstep(-.12, .12, i.instance.x * 1.24 - .12 - cloud3(i.color.xyz * 90.)); c = mix(vec3(.40, .29, .25), vec3(.09, .097, .10), turned); s.scatter = vec3(.10, .04, .03) * (1. - turned); }
    else {
        // It was cloth, and with every step more of it is stone. The folds stay where they were.
        vec3 p = i.color.xyz; float broad = cloud3(p * 14.), turned = smoothstep(-.05, .05, i.instance.x * 1.14 - .07 - broad); open = clamp(i.uv.x, 0., 1.);
        float turn = p.x * 21. + atan(p.z, p.y) + .5 * sin(atan(p.z, p.y) * 2. + p.x * 9.), one = hash21(vec2(floor(turn / 6.2832), 5.)); vec3 cloth = mix(vec3(.36, .016, .022), vec3(.52, .050, .030), broad); cloth = mix(cloth, vec3(.20, .010, .030), step(.55, one) * .8); // One long strip, and some of its turns are darker.
        vec3 rock = mix(vec3(.050, .060, .075), vec3(.115, .118, .115), broad); rock = mix(rock, vec3(.045, .070, .020), smoothstep(.50, .62, cloud3(p * 20. + 8.)) * smoothstep(0., .6, n.y) * smoothstep(.7, 1., i.instance.x)); c = mix(cloth, rock, turned);
        // Inside the hood lie two more edges of linen, and behind them there is nothing.
        vec3 q = p - vec3(.172, .080, .018); float round_ = length(vec2(q.x * 1.095, q.z)), inner = smoothstep(.052, .049, round_) * smoothstep(-.040, -.030, q.y + .3 * q.z) * step(0., p.y), hood = smoothstep(.029, .024, round_) * step(.03, p.y) + (1. - smoothstep(-.050, -.036, q.y + .3 * q.z)) * smoothstep(.045, .040, round_) * step(.0, p.y); hood = clamp(hood, 0., 1.);
        c = mix(c, vec3(.40, .36, .29), inner * (1. - turned)); c = mix(c, vec3(.004), hood * (1. - .4 * turned)); open = mix(open, 0., hood);
    }
    s.normal = n; s.baseColor = c; s.metallic = 0.; s.roughness = rough; s.alpha = 1.; s.occlusion = open;
}
