// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin, eyes, nose, mouth and collar of a dog. Vertex color: x red of the coat, y black tips, z what it is, w 0 at the dark rim of eyes and lips.
//   instance: x 0 a dog and 1 a deer, y how wet it is, z blood, w the bristling back
//   A cat has x 2 for three colors, 3 for bars and 4 for black, and a fox 5, z how wide its pupils are. Its colors are x from white to the coat and y black.
void detailed(inout Surface s, SurfaceInput i) {
    float wild = i.instance.x; if (wild > 5.5) i.instance.x = wild > 6.5 ? 1. : 0.; // A wolf has 6 and a serow 7.
    float cat = i.instance.x; bool feline = cat > 1.5; if (feline) i.instance.x = 0.;
    float t = floor(i.color.z + .5); vec3 n = normalize(i.normal);
    if (dot(n, i.view) < 0.) n = -n;
    vec3 c = mix(vec3(.46, .405, .325), mix(vec3(.28, .125, .046), vec3(.165, .112, .071), i.instance.x), clamp(i.color.x, 0., 1.)); float rough = .8;
    if (wild > 9.5) c = mix(mix(vec3(.38, .32, .235), vec3(.125, .092, .060), clamp(i.color.x, 0., 1.)), vec3(.009, .009, .010), smoothstep(.3, .7, i.color.y)); else if (wild > 8.5) c = mix(vec3(.40, .30, .18), vec3(.115, .062, .028), clamp(i.color.x, 0., 1.)); else if (wild > 6.5) c = mix(vec3(.38, .355, .32), vec3(.060, .053, .047), clamp(i.color.x, 0., 1.)); else if (wild > 5.5) c = mix(vec3(.38, .34, .28), vec3(.125, .098, .072), clamp(i.color.x, 0., 1.));
    if (feline) c = mix(mix(vec3(.60, .54, .47), cat > 2.5 ? vec3(.150, .095, .054) : vec3(.34, .150, .050), smoothstep(.3, .7, i.color.x)), vec3(.010, .008, .008), smoothstep(.3, .7, i.color.y));
    // A fox has x 5: from white to red, and dark skin around eyes and lips.
    bool fox = cat > 4.5; if (fox) c = mix(mix(vec3(.80, .80, .80), vec3(.36, .150, .046), i.color.x), vec3(.016, .013, .012), i.color.y);
    float rim = clamp(i.color.w, 0., 1.);
    c = mix(vec3(.010, .008, .008), c, smoothstep(.15, .85, rim)); rough = mix(mix(.30, .64, i.instance.x * i.instance.y), .8, rim);
    c *= mix(1., .20, i.instance.x * i.instance.y);
    s.scatter = vec3(0.);
    if (t > 8.5) {
        // The shell of an ear is thin: skin with veins, and the light behind it comes through.
        float vein = smoothstep(.10, .02, abs(soften(i.uv * vec2(7., 9.) + 3.) - .5)); c = mix(c, vec3(.30, .16, .11), .45 * (1. - rim * .5)); if (wild > 9.5) { c = vec3(.060, .048, .040); vein *= .2; } if (fox) { vein *= .25; c = vec3(.50, .40, .34); } c *= 1. - .22 * vein; s.scatter = mix(vec3(.62, .20, .10), vec3(.40, .10, .05), vein) * (fox ? .30 : wild > 9.5 ? .12 : 1.); rough = .7;
    }
    else if (t > 7.5) {
        // A strip of cedar with a circle of ink on it.
        vec2 e = i.color.xy; c = vec3(.36, .22, .115) * (.75 + .4 * soften(e * vec2(26., 3.))); rough = .6;
        vec2 o = (e - .5) * vec2(1., 1.6); float around = atan(o.y, o.x) / 6.2832 + .5, ink = smoothstep(.10 - .05 * around, .05 - .04 * around, abs(length(o) - .32)) * step(.06, around);
        c = mix(c, vec3(.012), clamp(ink, 0., 1.) * .9);
    }
    else if (t > 6.5) { c = vec3(.40, .022, .012) * (.65 + .5 * soften(i.uv * vec2(9., 2100.))); rough = .75; }
    else if (t > 5.5) { c = vec3(.035, .026, .022); rough = .38; }
    else if (t > 4.5) { c = vec3(.085, .022, .022); rough = .30; }
    else if (t > 3.5) { c = vec3(.66, .61, .50); rough = .22; }
    else if (t > 2.5) { c = vec3(.40, .115, .105) * (.85 + .3 * soften(i.uv * vec2(60., 90.))); rough = .30; s.scatter = vec3(.35, .1, .08); }
    else if (t > 1.5) {
        // A large brown iris that lets the light in from the side, a round pupil and a dark rim. White is only where it looks away from you.
        vec2 e = i.color.xy * 2. - 1.; float r = length(e), way = atan(e.y, e.x);
        vec3 iris = mix(vec3(.088, .037, .013), vec3(.036, .014, .006), smoothstep(.34, .86, r)) * (.6 + .8 * soften(vec2(way * 11., r * 4.)));
        c = mix(vec3(.0015), iris, smoothstep(.34, .39, r)); c = mix(c, vec3(.008, .005, .004), smoothstep(.84, .92, r)); c = mix(c, vec3(.060, .045, .036), smoothstep(.985, 1., r));
        // The eye of a deer is brown to its rim.
        c = mix(c, mix(vec3(.0022, .0018, .0020), vec3(.012, .006, .004), smoothstep(.30, .62, r) * (.7 + .5 * soften(vec2(way * 9., r * 3.)))), i.instance.x);
        if (feline) {
            // Amber that is green around the pupil, and a pupil that is a slit by day. At night it gives your lantern back.
            float open = mix(.10, .74, i.instance.z), slit = length(vec2(e.x / open, e.y / mix(.80, .82, i.instance.z))), fiber = .65 + .7 * soften(vec2(way * 14., r * 3.));
            vec3 amber = cat > 3.5 ? vec3(.42, .20, .025) : cat > 2.5 ? vec3(.17, .19, .045) : vec3(.33, .19, .035);
            if (fox) amber = vec3(.30, .135, .022);
            c = mix(fox ? vec3(.20, .080, .012) : vec3(.10, .15, .040), amber, smoothstep(.35, .78, r)) * fiber; c = mix(c, vec3(.010, .007, .005), smoothstep(.84, .96, r));
            vec3 shine = vec3(.07, .24, .11) * smoothstep(.55, .95, i.instance.z) * pow(clamp(dot(n, i.view), 0., 1.), 5.); c = mix(shine + vec3(.0015), c, smoothstep(.90, 1.06, slit));
        }
        // The eyes of a wolf are light, and that is what one remembers.
        if (wild > 5.5 && wild < 6.5) { c = mix(vec3(.0015), vec3(.33, .19, .040) * (.65 + .7 * soften(vec2(way * 12., r * 3.))), smoothstep(.27, .32, r)); c = mix(c, vec3(.007, .005, .004), smoothstep(.76, .84, r)); }
        // The sky stands in every living eye, as a small light above the pupil.
        if (cat < .5) { vec3 to = i.view + vec3(0., .85, 0.), side = normalize(cross(vec3(0., 1., 0.), i.view)); c = mix(c * 1.35, vec3(.80, .84, .90), smoothstep(.978, .992, dot(n, normalize(to + side * .35))) * .85); }
        if (i.color.w < .5) c = vec3(.1, .02, .02);
        rough = .045;
    }
    else if (t > .5) {
        // Leather of small round pebbles with a wet film in the grooves.
        vec2 a = i.uv * 1500., f = fract(a) - .5, o = floor(a); float near = 1.; vec2 way = vec2(0.);
        for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y); vec2 d = k + .7 * (vec2(soften((o + k) * 17.3), soften((o + k) * 23.9 + 7.)) - .5) - f; float l = length(d); if (l < near) { near = l; way = d; } }
        c = mix(vec3(.020, .017, .017), vec3(.006, .005, .005), smoothstep(.25, .6, near)); if (feline && cat < 3.5) c = (cat > 2.5 ? vec3(.15, .060, .048) : vec3(.36, .185, .155)) * mix(1., .7, smoothstep(.25, .6, near)); rough = mix(.50, .34, smoothstep(.3, .6, near));
        n = normalize(n + vec3(-way.x, -way.y, 0.) * .30 * smoothstep(.1, .5, near));
    }
    s.alpha = 1.; s.baseColor = c; s.roughness = rough; s.metallic = 0.; s.normal = n; s.occlusion = mix(1., mix(.25, 1., rim), i.instance.x * i.instance.y * step(t, .5));
    s.snow = 0.; // It is warm.
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
