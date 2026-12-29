// What the arms of the player are made of: windproof cloth, leather, knitted wool and skin. A vertex keeps the place where it was sculpted, so that
// patterns stay on it when the arm bends: x and z in the UV, y in the alpha of the color. Red is how open it is, green how it bends, blue what the sculptor painted.
//   instance: x frost and snow, y wet, z how frozen a bare hand is, or below 0 how much a glove lies in the man's own shadow, w blood
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 a = cross(dFdy(p), n), b = cross(n, dFdx(p)); vec2 ux = dFdx(uv), uy = dFdy(uv); float turn = dot(dFdx(p), a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-24)); return mat3(t * size, d * size, n);
}
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (cloud(p.xz) + cloud(p.yz + 3.7) + cloud(p.xy + 9.1)) / 3.; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); vec3 p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b;
    vec3 flat_ = abs(normalize(cross(dFdx(p), dFdy(p)) + 1e-12)); vec3 w = pow(flat_, vec3(3.)); w /= w.x + w.y + w.z;
#ifdef MATERIAL_KNIT
    float size = 16., deep = 1.1;
#elif defined(MATERIAL_CLOTH)
    float size = 23., deep = .75;
#elif defined(MATERIAL_SKIN)
    float size = 26., deep = .40;
#else
    float size = 19., deep = .8;
#endif
    vec2 ua = p.xz * size, ub = p.yz * size, uc = p.xy * size; vec3 fa = texture(relief, ua).rgb, fb = texture(relief, ub).rgb, fc = texture(relief, uc).rgb, form = fa * w.y + fb * w.x + fc * w.z;
    vec3 thread = texture(weave, ua).rgb * w.y + texture(weave, ub).rgb * w.x + texture(weave, uc).rgb * w.z; float light = dot(thread, vec3(.33)) / .32;
    vec3 ga = frame(n, i.position, ua) * vec3((fa.rg * 2. - 1.) * vec2(1., -1.) * deep, 1.), gb = frame(n, i.position, ub) * vec3((fb.rg * 2. - 1.) * vec2(1., -1.) * deep, 1.), gc = frame(n, i.position, uc) * vec3((fc.rg * 2. - 1.) * vec2(1., -1.) * deep, 1.);
    vec3 bumped = normalize(ga * w.y + gb * w.x + gc * w.z); float broad = cloud3(p * 14.), fine = cloud3(p * 70. + 5.), edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.); float facing = clamp(dot(n, i.view), 0., 1.);
    vec3 color; float rough; s.metallic = 0.; s.scatter = vec3(0.); s.translucency = vec3(0.);
#ifdef MATERIAL_CLOTH
    // Gabardine, once the color of sand, with grease on the forearm and salt in the folds. Inside the sleeve it is dark wool.
    color = vec3(.205, .150, .086) * mix(.72, 1.22, broad) * mix(.55, 1.25, light * .5) * mix(.72, 1.06, form.b); color = mix(color, color * vec3(.52, .47, .42), smoothstep(.50, .72, cloud3(p * 9. + 2.)) * .6); color = mix(color, color * 1.35 + vec3(.035, .030, .024), smoothstep(.15, .7, edge + (fine - .5) * .5) * .55); color *= mix(1., .55, hollow);
    rough = .88 - .12 * edge; color *= 1. + .35 * pow(1. - facing, 3.);
#elif defined(MATERIAL_KNIT)
    color = vec3(.085, .090, .098) * mix(.65, 1.3, light * .5) * mix(.45, 1.1, form.b) * mix(.8, 1.2, broad); rough = .95; color *= 1. + .9 * pow(1. - facing, 3.);
#elif defined(MATERIAL_THREAD)
    // Waxed linen, dark from hands.
    color = mix(vec3(.21, .145, .085), vec3(.11, .075, .045), clamp(broad * .9 + (1. - open) * .5, 0., 1.)) * mix(.7, 1.15, fine); rough = .62; bumped = n;
#elif defined(MATERIAL_SKIN)
    // Red knuckles, pale hollows, and in the cold first red and then white and blue.
    hollow *= .45; float ice = clamp(i.instance.z, 0., 1.), nail = step(.5, paint), red = nail > .5 ? .25 : paint / .45; vec3 pale = vec3(.520, .335, .250), warm = vec3(.500, .225, .165);
    color = mix(pale, warm, clamp(red * (.42 + .5 * smoothstep(0., .4, ice)) + (broad - .5) * .5 + .18 * smoothstep(.0, .5, ice), 0., 1.)); color = mix(color, vec3(.50, .36, .335), smoothstep(.35, .9, ice) * .55); color = mix(color, vec3(.30, .20, .27), smoothstep(.55, 1., ice) * clamp(red * .8 + (fine - .5), 0., 1.) * .8);
    color *= mix(.86, 1.10, fine) * mix(1., .52, hollow) * mix(.90, 1.06, form.b); color = mix(color, color * vec3(.42, .36, .32), smoothstep(.58, .80, fine * .5 + broad * .3 + hollow * .55) * .45);
    rough = .50 + .14 * (1. - form.b) - .10 * i.instance.y; s.scatter = vec3(.060, .054, .050); s.translucency = vec3(.010, .004, .003) * (.3 + .7 * edge);
    if (years.x > 0.) {
        // Old skin is thin and dry: folds across the back and the joints, veins that shine through and lift it, tendons, and brown spots of the sun.
        float back_ = smoothstep(-.35, .55, normalize(i.normal).y) * (1. - nail), crease = 0.; vec2 q = p.xz * 260.; q += 1.6 * vec2(cloud(p.xz * 90.), cloud(p.xz * 90. + 5.)); vec2 r = mat2(.8, .6, -.6, .8) * q * vec2(1.7, .8);
        crease = (1. - smoothstep(0., .20, abs(noise2(q * vec2(.55, 1.5)) - .5))) * .6 + (1. - smoothstep(0., .16, abs(noise2(r) - .5))) * .4; crease *= smoothstep(.30, .62, cloud(p.xz * 55. + 4.));
        float vein = (1. - smoothstep(0., .085, abs(noise2(p.xz * vec2(62., 13.) + 1.2 * cloud(p.xz * 26.)) - .5))) * back_ * smoothstep(-.650, -.615, p.z) * smoothstep(.35, .55, cloud(p.xz * 19. + 2.));
        vec2 cell = floor(p.xz * 130.), at = fract(p.xz * 130.) - .5 - .55 * (vec2(hash21(cell + 3.), hash21(cell + 8.)) - .5); float big = .16 + .20 * hash21(cell + 31.), spot = (1. - smoothstep(big * .45, big, length(at) + .42 * (fine - .5))) * step(.86, hash21(cell + 17.)) * back_ * (.45 + .55 * hash21(cell + 23.));
        color = mix(color, vec3(dot(color, vec3(.33))) * vec3(1.22, .98, .84), .38 * years.x); color *= 1. - .13 * crease * years.x; color = mix(color, color * vec3(.62, .74, .88), vein * .75 * years.x); color = mix(color, vec3(.20, .105, .060), spot * .62 * years.x);
        vec3 lift = vec3(dFdx(vein * .0008 - crease * .00007), dFdy(vein * .0008 - crease * .00007), 0.); vec3 ax = dFdx(i.position), ay = dFdy(i.position), rx = cross(ay, n), ry = cross(n, ax); float det = dot(ax, rx); bumped = normalize(bumped * max(abs(det), 1e-12) - sign(det) * (lift.x * rx + lift.y * ry) * years.x); rough = mix(rough, .62, years.x * .7);
    }
    if (nail > .5) { float t = (paint - .55) / .45; color = mix(vec3(.62, .36, .30), vec3(.66, .56, .46), smoothstep(.80, .92, t)); color = mix(color, vec3(.40, .27, .36), ice * .6); color *= mix(.8, 1., fine); rough = .30; bumped = normalize(mix(bumped, n, .8)); }
#else
    // Oiled leather, black in its folds, worn to the hide on the palm and along the seams.
    float worn = clamp(paint * (.35 + .9 * smoothstep(.35, .7, fine * .5 + broad * .5)) + smoothstep(.2, .8, edge + (fine - .5) * .6) * .75, 0., 1.); color = mix(vec3(.050, .024, .013), vec3(.096, .045, .023), broad) * mix(.55, 1.25, light * .45); color = mix(color, vec3(.140, .070, .037) * mix(.7, 1.15, form.b), worn * .75); color *= mix(1., .42, hollow) * mix(.70, 1.08, form.b);
    rough = mix(.68, .84, worn) + .20 * (.5 - form.b) + .14 * (fine - .5);
#endif
    color *= dye.rgb * (1. + clamp(i.instance.z, -1., 0.));
    float blood = clamp(i.instance.w, 0., 1.); if (blood > 0.) { float lies = smoothstep(1.02 - blood * .75, 1.08 - blood * .75, broad * .55 + fine * .55 + .15 * paint); color = mix(color, vec3(.075, .004, .003), lies * .9); rough = mix(rough, .30, lies * .8); }
    float wet = clamp(i.instance.y, 0., 1.); color *= 1. - .4 * wet; rough = mix(rough, .30, wet * .6);
    // Snow sticks to the weave and packs into folds, thickest on what looks up.
    float frost = clamp(i.instance.x, 0., 1.);
    // Keep the banks of snow, but lose individual crystals once a pixel
    // covers several of them. Use the rest position so folds don't swim.
    float crystals = 1. - smoothstep(.35, 1.35, length(fwidth(p)) * 420.);
#ifdef MATERIAL_SKIN
    frost *= .35;
#endif
    if (frost > 0.) {
        // Crusts lie in the folds and on what looks up, crumbs cling around them, and the wool of the seams holds the rest.
        float up = n.y * .5 + .5, lumps = cloud3(p * 95. + 11.);
        float grit_ = mix(.5, cloud3(p * 420. + 3.), crystals);
        float lying = .46 * up + .30 * broad + .26 * lumps + .40 * hollow + .10 * form.b + .10 * (1. - open);
        float edgeOf = 1.14 - frost * .60, packed = smoothstep(edgeOf, edgeOf + .10, lying + (grit_ - .5) * .10), strewn = smoothstep(edgeOf - .16, edgeOf + .02, lying) * smoothstep(.60, .70, grit_) * .85, lies = max(packed, strewn);
        color = mix(color * (1. - .25 * smoothstep(edgeOf - .22, edgeOf, lying)), vec3(.76, .80, .85) * mix(.80, 1., grit_), lies); rough = mix(rough, .78, lies); bumped = normalize(mix(bumped, n + (vec3(grit_, lumps, broad) - .5) * .7, lies * .7)); s.scatter = mix(s.scatter, vec3(.25, .30, .35), packed);
    }
    s.baseColor = color; s.roughness = clamp(rough, .2, 1.); s.normal = bumped; s.occlusion = mix(.18, 1., smoothstep(0., .85, open)) * mix(.7, 1., form.b); s.specular = mix(.35, 1., open);
#if !defined(MATERIAL_SKIN) && !defined(MATERIAL_KNIT) && !defined(MATERIAL_CLOTH) && !defined(MATERIAL_THREAD)
    // Dry leather scatters what falls along it. With the full shine of a smooth thing a low sun burns the edge of a glove white.
    s.specular *= mix(.30, 1., max(wet, .5 * smoothstep(.2, .8, facing)));
#endif
}
