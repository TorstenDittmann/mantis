// The painted body of every animal: coat, eyes, nose, mouth and collar. Vertex color: x how much of its colour, y the dark places, z what it is, w 0 at the dark rim of eyes and lips.
//   instance x, which animal: 0 dog, 1 hind, 2 cat of three colours, 3 barred, 4 black, 5 fox, 6 wolf, 7 serow, 8 sow, 9 her young, 10 tanuki, 11 otter, 12 goat.   y how wet it is, z blood, or how wide the pupils of cats and foxes are, w the bristling back
//   z of the color: 0 coat, 1 nose, 2 eye, 3 tongue, 4 tooth, 5 gums, 6 claw, 7 cord, 8 tag, 9 ear
void surface(inout Surface s, SurfaceInput i) {
    float who = floor(i.instance.x + .5), t = floor(i.color.z + .5), wet = i.instance.y, wide = i.instance.z, rim = clamp(i.color.w, 0., 1.), rough = .8; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    bool feline = who > 1.5 && who < 5.5, fox = who > 4.5 && who < 5.5; s.scatter = vec3(0.);
    // Three colours for each, pale, its own, and dark, with borders as sharp as a brush makes them.
    vec3 pale = vec3(.60, .53, .43), own = vec3(.265, .098, .036), dark = vec3(.145, .050, .024);
    bool goat = who > 11.5; if (goat) { pale = vec3(.66, .62, .55); own = vec3(.235, .118, .055); dark = vec3(.060, .038, .030); }
    else if (who > 10.5) { pale = vec3(.36, .285, .205); own = vec3(.082, .046, .029); dark = vec3(.034, .022, .018); rough = .34; wet = 0.; }
    else if (who > 9.5) { pale = vec3(.47, .385, .265); own = vec3(.150, .098, .058); dark = vec3(.030, .025, .027); }
    else if (who > 8.5) { pale = vec3(.52, .40, .24); own = vec3(.190, .088, .036); dark = vec3(.075, .036, .022); }
    else if (who > 7.5) { pale = vec3(.42, .345, .27); own = vec3(.120, .064, .038); dark = vec3(.030, .023, .025); }
    else if (who > 6.5) { pale = vec3(.52, .48, .42); own = vec3(.140, .112, .098); dark = vec3(.032, .027, .031); }
    else if (who > 5.5) { pale = vec3(.50, .455, .385); own = vec3(.172, .152, .136); dark = vec3(.040, .033, .032); }
    else if (fox) { pale = vec3(.68, .65, .60); own = vec3(.330, .118, .034); dark = vec3(.030, .023, .024); }
    else if (feline) { pale = vec3(.60, .54, .47); own = who > 2.5 ? vec3(.150, .095, .054) : vec3(.34, .150, .050); dark = vec3(.011, .009, .011); }
    else if (who > .5) { pale = vec3(.58, .49, .38); own = vec3(.178, .094, .048); dark = vec3(.070, .036, .024); }
    vec2 edge = fox ? vec2(.10, .90) : vec2(.38, .62); float red = smoothstep(edge.x, edge.y, i.color.x); vec3 c = mix(pale, own, red);
    if (who < .5) { c = mix(c, dark, smoothstep(.25, .95, i.color.y) * red * .75); c = mix(c, vec3(.43, .25, .14), smoothstep(.22, .40, i.color.x) * (1. - red) * .7); } else c = mix(c, dark, smoothstep(edge.x, edge.y, i.color.y)); // Where the red of the dog begins, it is rosy.
    if (!feline) { c = mix(c, vec3(.10, .006, .004), wide * .5); c *= 1. - .55 * wet; }
    c = mix(vec3(.013, .010, .014), c, smoothstep(.15, .85, rim)); rough = mix(.36, rough - .16 * wet, rim);
    if (t > 8.5) { c = mix(c, goat ? vec3(.52, .30, .25) : fox ? vec3(.50, .40, .34) : vec3(.30, .16, .11), goat ? .8 : who > 9.5 ? 0. : fox ? 1. : .45 * (1. - rim * .5)); s.scatter = vec3(.55, .17, .09) * (fox ? .30 : who > 9.5 ? .12 : 1.); } // The shell of an ear is thin, and the light behind it comes through.
    else if (t > 7.5) {
        // A strip of cedar with a circle of ink on it.
        vec2 o = (i.color.xy - .5) * vec2(1., 1.6); float around = atan(o.y, o.x) / 6.2832 + .5; c = mix(vec3(.38, .23, .12), vec3(.014, .012, .018), .9 * smoothstep(.10 - .05 * around, .05 - .04 * around, abs(length(o) - .32)) * step(.06, around)); rough = .6;
    }
    else if (t > 6.5) { c = vec3(.40, .022, .012) * mix(.62, 1., step(.45, fract((i.uv.x + i.uv.y) * 90.))); rough = .75; }
    else if (t > 5.5) { c = vec3(.040, .030, .032); rough = .38; }
    else if (t > 4.5) { c = vec3(.085, .022, .028); rough = .30; }
    else if (t > 3.5) { c = vec3(.68, .62, .50); rough = .22; }
    else if (t > 2.5) { c = vec3(.42, .125, .120); rough = .30; s.scatter = vec3(.35, .1, .08); }
    else if (t > 1.5) {
        // Clear rings: a pupil, one or two tones of the iris, a dark rim, and white only where it looks away from you.
        vec2 e = i.color.xy * 2. - 1.; float r = length(e), pupil = .47, light = 1.; vec3 inner = vec3(.055, .022, .009), outer = vec3(.022, .010, .006);
        if (goat) { inner = vec3(.62, .36, .07); outer = vec3(.36, .17, .03); }
        else if (who > 9.5) { inner = vec3(.95, .52, .07); outer = vec3(.50, .16, .02); pupil = .39; s.emissive = inner * .05 * smoothstep(.36, .42, r) * (1. - smoothstep(.88, .95, r)); }
        else if (who > 6.5 || who > .5 && who < 1.5) { inner = vec3(.0025, .002, .003); outer = vec3(.013, .007, .005); pupil = .1; }
        else if (who > 5.5) { inner = vec3(.23, .125, .026); outer = vec3(.10, .050, .014); pupil = .29; }
        else if (feline) { inner = fox ? vec3(.20, .080, .012) : vec3(.10, .15, .040); outer = fox ? vec3(.30, .135, .022) : who > 3.5 ? vec3(.42, .20, .025) : who > 2.5 ? vec3(.17, .19, .045) : vec3(.33, .19, .035); }
        c = mix(mix(inner, outer, smoothstep(.52, .58, r)), vec3(.010, .007, .007), smoothstep(.84, .92, r)); if (!feline) c = mix(c, vec3(.060, .045, .036), smoothstep(.985, 1., r));
        // The pupil of a cat is a slit by day. At night it is round and gives your lantern back.
        if (feline) { float slit = length(vec2(e.x / mix(.10, .74, wide), e.y / .81)); c = mix(vec3(.0015) + vec3(.07, .24, .11) * smoothstep(.55, .95, wide) * pow(clamp(dot(n, i.view), 0., 1.), 5.), c, smoothstep(.90, 1.06, slit)); }
        else if (goat) c = mix(vec3(.0015), c, smoothstep(.90, 1.08, length(e / vec2(.66, .24)))); // Hers lies level, like a slot for coins.
        else c = mix(vec3(.0015), c, smoothstep(pupil - .03, pupil + .03, r));
        // The sky stands in every living eye, as a small light above the pupil.
        vec3 side = normalize(cross(vec3(0., 1., 0.), i.view)); c = mix(c, vec3(.80, .84, .90), smoothstep(.978, .992, dot(n, normalize(i.view + vec3(0., .85, 0.) + side * .35))) * .85); if (i.color.w < .5) c = vec3(.1, .02, .02); rough = .045;
    }
    else if (t > .5) { c = goat ? vec3(.30, .165, .145) : who > 7.5 && who < 9.5 ? vec3(.20, .088, .074) : feline && who < 2.5 ? vec3(.36, .185, .155) : feline && who < 3.5 ? vec3(.15, .060, .048) : vec3(.017, .014, .019); rough = .34; }
    s.alpha = 1.; s.baseColor = c; s.roughness = rough; s.metallic = 0.; s.normal = n; s.occlusion = 1.; s.snow = 0.; // It is warm.
}
