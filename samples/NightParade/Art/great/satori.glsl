// The skin of Satori, painted: a face red from the cold, and dark hands and shins. Vertex color: x how much blood stands in it (below 0: no face, but hands and feet, and below -1 the pale palms), y how open to the light, z what it is, w how much hair grows over it, or below 0 the wet inside of the lips.
//   0 skin, 1 nail, 2 blind eye, 3 tooth, 5 tongue, 6 moss
//= HAND vec4(.6, 3., .45, .12) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), open = clamp(i.color.y, 0., 1.), up = smoothstep(-.5, .9, normalize(i.normal).y), big = noise2(i.uv * 38.); vec3 c; float rough = .65; s.metallic = 0.; s.scatter = vec3(0.);
    if (kind > 5.5) { c = mix(vec3(.022, .050, .012), vec3(.210, .330, .070), .6 * i.color.x + .4 * i.color.y); rough = .9; open = 1.; }
    else if (kind > 4.5) { c = mix(vec3(.120, .030, .040), vec3(.340, .110, .105), i.color.y); rough = .3; }
    else if (kind > 2.5) { c = mix(vec3(.170, .095, .045), vec3(.680, .580, .390), smoothstep(.02, .6, i.color.x)); rough = .33; open = 1.; }
    else if (kind > 1.5) {
        // A veil lies over the eyes. They have no pupil and are a little lighter than the evening.
        vec2 e = i.color.xy * 2. - 1.; float r = i.color.w < 0. ? 1. : length(e), veil = 1. - smoothstep(.60, .70, r); vec3 light = mix(vec3(.86, .93, .90), vec3(.42, .56, .60), smoothstep(.1, .6, r)); c = mix(vec3(.030, .020, .030), light, veil); s.emissive += light * veil * .22; rough = .10; open = 1.;
    } else if (kind > .5) { c = mix(vec3(.060, .050, .058), vec3(.190, .160, .145), i.color.x * .5 + .4 * up); rough = .35; }
    else {
        vec3 dark = mix(vec3(.052, .040, .058), vec3(.225, .165, .170), .30 * big + .75 * up * open), red = mix(mix(vec3(.050, .010, .036), vec3(.200, .038, .050), smoothstep(.10, .62, open)), vec3(.470, .185, .125), smoothstep(.52, 1., open) * up);
        // Painted on top, in metres of the face: violet hollows for the eyes, folds under them and from the nose to the mouth, a dry light on brow and cheeks.
        vec2 f = vec2(abs(i.uv.x), i.uv.y); float brush = noise2(i.uv * vec2(260., 90.)), face = step(0., i.color.x) * (1. - clamp(i.color.w, 0., 1.));
        float hollow = 1. - smoothstep(.55, 1.15, length((f - vec2(.034, .012)) / vec2(.021, .015)) + .5 * (brush - .5)); red = mix(red, vec3(.070, .014, .052), .85 * hollow);
        for (int k = 0; k < 3; k++) { float y = -.008 - .0075 * float(k) - 5. * (f.x - .036) * (f.x - .036) * (1. + float(k)); red = mix(red, vec3(.090, .012, .036), .75 * (1. - smoothstep(.0006, .0021, abs(f.y - y + .003 * (brush - .5)))) * smoothstep(.012, .022, f.x) * (1. - smoothstep(.050, .062, f.x))); }
        float fold = abs(f.x - .017 - .42 * (-.026 - f.y)); red = mix(red, vec3(.080, .010, .034), .8 * (1. - smoothstep(.0010, .0034, fold)) * smoothstep(-.066, -.056, f.y) * (1. - smoothstep(-.030, -.022, f.y)));
        red = mix(red, vec3(.560, .270, .185), .55 * smoothstep(.50, .72, brush) * up * open * (1. - hollow) * smoothstep(-.03, .0, f.y + .4 * f.x)); red = mix(red, vec3(.330, .070, .075), 1. - face);
        // Hands and feet are black from the coal, and only the knuckles are rubbed clean.
        vec3 coal = mix(vec3(.014, .012, .018), vec3(.075, .058, .060), .5 * big + .6 * up * open); vec3 palm = mix(vec3(.150, .070, .080), vec3(.560, .380, .340), .25 * big + .75 * open); dark = mix(dark, coal, smoothstep(-.95, -.66, i.color.x + .12 * (big - .5)) * (1. - smoothstep(-.42, -.32, i.color.x + .10 * (big - .5))));
        dark = mix(dark, palm, smoothstep(-1.15, -1.45, i.color.x + .2 * (big - .5)));
        red = mix(red, vec3(.360, .040, .040), .8 * smoothstep(.45, .85, i.color.x) * open); c = mix(red, dark, smoothstep(.0, -.2, i.color.x)); c = mix(c, mix(vec3(.130, .120, .165), vec3(.420, .410, .450), up * open), clamp(i.color.w, 0., 1.));
        float wet = smoothstep(.15, .7, -i.color.w); c = mix(c, vec3(.180, .040, .055) * mix(.25, 1., open), wet); rough = mix(.62, .30, wet);
    }
    s.baseColor = c * (kind < .5 ? mix(vec3(.42, .36, .50), vec3(1.), smoothstep(0., .6, open)) : vec3(1.)); s.roughness = rough; s.occlusion = mix(.40, 1., open); s.snow = 0.; s.alpha = 1.;
}
