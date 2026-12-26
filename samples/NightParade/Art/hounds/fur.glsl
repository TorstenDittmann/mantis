// The coat of a dog. Vertex color: x how red, y how many black tips, z a number of the lock or the hair.
//   instance: x 0 a dog and 1 a deer, y how wet it is, z blood, w the bristling back
//   A cat has x 2 for three colors, 3 for bars and 4 for black, and a fox 5: then x of the color goes from white to the coat, and y is black.
//   A wolf has 6, a serow 7 and the Nozuchi and a boar 8, a young boar 9 and a tanuki 10. They wear the coats of a dog and of a deer in other colors.
vec3 coat(vec3 m, float along, float dice, float deer, float wild) {
    vec3 ivory = mix(vec3(.45, .375, .275), vec3(.54, .49, .41), deer), red = mix(vec3(.335, .128, .042), vec3(.180, .122, .077), deer), tip = vec3(.030, .020, .016);
    if (wild > 9.5) { ivory = vec3(.44, .375, .275); red = vec3(.150, .112, .072); tip = vec3(.0085, .0092, .0105); } else if (wild > 8.5) { ivory = vec3(.46, .345, .200); red = vec3(.125, .066, .028); tip = vec3(.040, .024, .014); } else if (wild > 7.5) { ivory = vec3(.235, .185, .120); red = vec3(.092, .065, .039); tip = vec3(.024, .019, .014); } else if (wild > 6.5) { ivory = vec3(.40, .375, .335); red = vec3(.066, .058, .051); tip = vec3(.014, .012, .011); } else if (wild > 5.5) { ivory = vec3(.40, .355, .29); red = vec3(.165, .128, .092); tip = vec3(.018, .015, .013); }
    // The coat of this dog is clean: two colors, and few hairs of the one stand in the other.
    bool own = wild < .5 && deer < .5; if (own) { ivory = vec3(.60, .515, .400); red = vec3(.385, .132, .034); }
    vec3 c = mix(ivory, red, own ? smoothstep(.30, .70, m.x + (dice - .5) * .22) : smoothstep(.12, .88, m.x + (dice - .5) * .35));
    // Wool below is paler and duller than the hairs above it.
    c = mix(mix(vec3(dot(c, vec3(.3, .5, .2))), c, .7) * .8, c, smoothstep(.1, .7, along));
    // The mask and the legs of a tanuki are black down to the skin, and every other hair on its back has a dark tip.
    if (wild > 9.5) return mix(mix(c, tip, smoothstep(.5, .9, along) * step(.62, dice) * smoothstep(.3, .7, m.x) * .8), tip * mix(.55, 1., along), smoothstep(.30, .70, m.y + (dice - .5) * .30));
    return mix(c, tip, smoothstep(.55, .9, along) * step(1. - m.y * .62, dice) * .9);
}
void surface(inout Surface s, SurfaceInput i) {
    float wild = i.instance.x; if (wild > 5.5) i.instance.x = wild > 6.5 && wild < 7.5 ? 1. : 0.;
    float cat = i.instance.x; bool feline = cat > 1.5; if (feline) { i.instance.x = 0.; i.instance.z = 0.; }
#ifdef MATERIAL_SHELL
    // The height of a shell is in the alpha of the vertex, the shade of a hair in the map.
    float along = clamp(-.5 * log2(max(i.color.a, .0625)) , 0., 1.), tone = s.baseColor.r / max(i.color.r, .001);
    if (i.color.r < .002) tone = s.baseColor.b / max(i.color.b, .001);
    float dice = fract(tone * 23.7);
#else
    float along = clamp(i.uv.y, 0., 1.), dice = i.color.z, tone = .80 + .35 * fract(dice * 5.1);
#ifdef MATERIAL_LOCK
    // Many hairs in one lock: the map varies them, and the lock itself only a little.
    float one = i.color.r > .002 ? s.baseColor.r / i.color.r : i.color.b > .002 ? s.baseColor.b / i.color.b : .8; tone = mix(.66, 1.08, one) * (.93 + .14 * fract(dice * 5.1)); dice = fract(dice + one * 7.3);
#endif
#endif
    float shade = mix(.62, 1., smoothstep(0., .7, along));
    float tips = i.color.y, face = 0.;
#ifdef MATERIAL_SHELL
    // On the face, where the hair is as short as on a brush, there is hardly any dark between the hairs.
    if (i.color.z > 1.5) { face = 1.; i.color.z -= 2.; tone = mix(1., tone, .30); shade = mix(.84, .93, along); }
    // Legs, throat and belly of the own dog are ivory, and dark roots between pale hairs would stand there like pepper.
    else if (wild < .5 && cat < .5) { float pale = 1. - smoothstep(.15, .60, i.color.x); tone = mix(tone, mix(1., tone, .38), pale); shade = mix(shade, mix(.76, .92, along), pale); face = pale * .7; }
#endif
#ifdef MATERIAL_PLUSH
    // Here the second number says how dry and clean the hair is, and nothing has a black tip.
    float clean = tips; tips = 0.; face = 1.;
#endif
#ifdef MATERIAL_LOCK
    tips *= .35; shade = mix(.66, .84, smoothstep(0., .7, along)); // A lock lies in the light, over the wool that does not.
#ifdef MATERIAL_PLUSH
    tone = mix(1., tone, .62); shade = mix(.80, .92, along);
#endif
#elif defined(MATERIAL_SHELL)
    shade *= 1.12;
#endif
    vec3 c = coat(vec3(i.color.x, tips, i.color.z), along, dice, i.instance.x, wild) * tone * shade;
#ifdef MATERIAL_LOCK
    c *= mix(vec3(1.), vec3(.84, .88, .98), clamp(i.color.x, 0., 1.));
    if (wild > 5.5 && wild < 6.5) c *= .76; // A wolf has no white face.
#endif
#ifdef MATERIAL_PLUSH
    c *= mix(vec3(.16, .125, .11), vec3(1.), clamp(clean, 0., 1.)); if (wild > 5.5 && wild < 6.5) c *= .92;
#endif
    if (feline) {
        shade = mix(.82, 1., smoothstep(0., .7, along));
        vec3 warm = cat > 2.5 ? mix(vec3(.30, .205, .120), vec3(.195, .122, .066), along) : mix(vec3(.50, .255, .105), vec3(.46, .165, .040), along), pale = vec3(.57, .54, .49);
        if (cat > 4.5) {
            // A fox: wool like smoke at the roots, and no hard borders between its colors.
            warm = mix(vec3(.42, .185, .070), vec3(.50, .185, .042), along); pale = vec3(.79, .81, .84); shade = mix(.93, 1., along); tone = mix(tone, 1., .55);
            c = mix(mix(pale, warm, clamp(i.color.x + (dice - .5) * .30 * step(.02, i.color.x), 0., 1.)), vec3(.014, .012, .011), clamp(i.color.y + (dice - .5) * .25 * step(.02, i.color.y), 0., 1.)) * tone * shade;
        } else
        c = mix(mix(pale, warm, smoothstep(.36, .64, i.color.x + (dice - .5) * .22)), vec3(.0085, .0070, .0068), smoothstep(.36, .64, i.color.y + (dice - .5) * .22)) * tone * shade;
    }
#ifdef MATERIAL_SHELL
    // On a shell the third number says how dry and clean the hair is.
    c *= mix(vec3(.30, .25, .22), vec3(1.), clamp(i.color.z, 0., 1.));
#endif
#if !defined(MATERIAL_SHELL) && !defined(MATERIAL_LOCK)
    // Single hairs stand in the light above the coat. As bright as the coat they would glitter there like salt.
    c *= cat > 4.5 ? mix(.92, .55, i.color.x) : mix(.52, .66, i.instance.x);
#endif
    float wet = i.instance.y; c *= mix(1., .35, wet);
#ifdef MATERIAL_LOCK
    c *= mix(1., .45 + .95 * smoothstep(.25, .85, one), wet); // The hairs of a wet lock lie together, with dark between them.
#endif
    // An otter is always wet: deep brown, and only the tips of its locks shine.
    float river = wet * i.instance.x; c = mix(c, pow(c, vec3(1.22, 1.30, 1.36)) * .74, river);
#ifndef MATERIAL_SHELL
    c *= 1. - .35 * river;
#endif
    c = mix(c, vec3(.10, .006, .004), i.instance.z * step(.4, fract(dice * 7.7)) * .8);
    s.baseColor = c; s.roughness = mix(.52, mix(.24, .46, i.instance.x), wet); s.metallic = 0.;
#ifdef MATERIAL_LOCK
    s.roughness = mix(s.roughness, mix(.62, .36, smoothstep(.5, .95, one)), wet); s.specular = mix(s.specular, .35, wet);
#endif
    s.occlusion = mix(mix(.40, .86, face), 1., smoothstep(0., .7, along));
    if (feline) s.occlusion = mix(.72, 1., smoothstep(0., .7, along));
    // White hair passes light on from one to the next, so there is hardly any dark in it.
    if (cat > 4.5) s.occlusion = mix(.92, 1., along);
    s.snow = 0.; // It is warm.
    // Light from behind comes through the rim of a white coat, and through nothing else of it.
    if (cat > 4.5) s.translucency = vec3(.34, .25, .19) * smoothstep(.3, 1., along);
}
