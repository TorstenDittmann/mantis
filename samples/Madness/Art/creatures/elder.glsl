// The skin of an Old One. What a point is made of comes in the vertex color: x is the tissue, y how open it is to the light, z how thin it
// is and w how worn, or how far along a limb. UV is in metres along the skin.
//   instance: x frost, y how wet, z 1 for the glow of anger in the eyes, w what is left of it when it fades
// Noise from slopes, so that creases do not follow a grid.
vec2 slope2(vec2 c) { float a = 6.2832 * hash21(c); return vec2(cos(a), sin(a)); }
float wave2(vec2 p) { vec2 c = floor(p), f = p - c, u = f * f * f * (f * (f * 6. - 15.) + 10.); return .5 + .7 * mix(mix(dot(slope2(c), f), dot(slope2(c + vec2(1., 0.)), f - vec2(1., 0.)), u.x), mix(dot(slope2(c + vec2(0., 1.)), f - vec2(0., 1.)), dot(slope2(c + 1.), f - 1.), u.x), u.y); }
float cloud2(vec2 p) { return .5 * noise2(p) + .27 * noise2(p * 2.07 + 7.3) + .15 * noise2(p * 4.3 + 1.9) + .08 * noise2(p * 8.9 + 4.1); }
float folds2(vec2 p) { return min(1., abs(2. * wave2(p) - 1.) * 2.4); }

void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; float t = floor(i.color.x + .5), open = clamp(i.color.y, 0., 1.), thin = i.color.z, worn = i.color.w; vec2 uv = i.uv;
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    if (t > 5.5 && t < 6.5) {
        // A glassy globe with a red iris. y holds how far a point looks ahead, z the angle around.
        float ahead = i.color.y * 2. - 1., r = acos(clamp(ahead, -1., 1.)), a = i.color.z * 6.2832; vec3 v = i.view;
        float fibre = .55 * noise2(vec2(a * 12., r * 5.)) + .45 * noise2(vec2(a * 31. + 3., r * 9.)), iris = 1. - smoothstep(1.02, 1.12, r), ring = smoothstep(.78, 1.05, r) * iris;
        // Five slits meet in the pupil.
        float slit = pow(abs(cos(a * 2.5)), 3.), pupil = 1. - smoothstep(.20 + .34 * slit, .25 + .36 * slit, r), gold = exp(-pow((r - .42 - .25 * slit) / .10, 2.));
        vec3 red = mix(vec3(.085, .002, .002), vec3(.30, .014, .008), fibre) + gold * vec3(.16, .040, .006) * fibre, white = mix(vec3(.060, .028, .014), vec3(.050, .004, .003), clamp(smoothstep(.55, .8, noise2(vec2(a * 6., r * 11.))) + smoothstep(1.5, 1.1, r) * .5, 0., 1.));
        vec3 c = mix(white, red * (1. - .75 * ring), iris); c = mix(c, vec3(.004, .001, .001), pupil);
        float shine = pow(clamp(dot(n, v), 0., 1.), 5.); s.baseColor = c; s.roughness = .035; s.metallic = 0.; s.normal = n; s.scatter = vec3(.2, .02, .01); s.translucency = vec3(0.);
        s.emissive = red * iris * (1. - pupil) * (.02 + .10 * shine + 2.0 * i.instance.z * (.4 + shine)) + vec3(.9, .10, .02) * pupil * shine * i.instance.z * .8; s.occlusion = 1.;
        return;
    }
    // ---- Which leather it is
    float grain = 3.4, deep = 1.; vec3 dark, light; float rough = .56; vec3 through = vec3(0.); vec2 q = uv;
    if (t < .5) { dark = vec3(.030, .034, .036); light = vec3(.118, .122, .120); }                                    // The dark grey hide
    else if (t < 1.5) { dark = vec3(.050, .050, .046); light = vec3(.205, .196, .176); float grown = smoothstep(.05, .55, worn); dark = mix(vec3(.030, .034, .036), dark, grown); light = mix(vec3(.118, .122, .120), light, grown); grain = 7.; deep = 1.; rough = .52; }   // Lighter grey: neck, arms, rods
    else if (t < 2.5) { dark = vec3(.070, .048, .022); light = vec3(.255, .205, .105); grain = 7.; deep = 1.; dark = mix(dark, vec3(.03, .006, .005), clamp(worn, 0., 1.)); light = mix(light, vec3(.12, .03, .025), clamp(worn, 0., 1.)); rough = .46; through = vec3(.30, .16, .04); }  // The yellowish star
    else if (t < 3.5) { dark = vec3(.030, .038, .026); light = vec3(.128, .142, .094); grain = 4.2; rough = .50; through = vec3(.10, .22, .08); }     // The greenish foot
    else if (t < 4.5) { dark = vec3(.075, .016, .012); light = vec3(.235, .068, .046); grain = 9.; deep = .6; rough = .36; through = vec3(.45, .07, .04); }  // Reddish tubes
    else if (t < 5.5) { dark = vec3(.050, .052, .052); light = vec3(.150, .145, .132); grain = 5.; deep = .75; rough = .52; }    // Sails
    else if (t < 7.5) { dark = vec3(.080, .050, .026); light = vec3(.250, .180, .095); grain = 20.; deep = .4; rough = .34; through = vec3(.35, .14, .05); dark = mix(dark, vec3(.055, .008, .008), worn); light = mix(light, vec3(.20, .035, .028), worn); rough = mix(rough, .13, worn); }  // Lids, and w is their raw wet rim
    else if (t < 8.5) { dark = vec3(.060, .004, .004); light = vec3(.300, .035, .028); grain = 20.; deep = .3; rough = .22; if (worn > .5) { dark = light = vec3(.62, .58, .48); deep = 0.; } }  // The inside of a mouth, and its teeth
    else { float slit = smoothstep(.15, .6, worn); dark = mix(vec3(.050, .049, .044), vec3(.012, .003, .003), slit); light = mix(vec3(.200, .190, .166), vec3(.050, .012, .010), slit); grain = 6.; rough = mix(.5, .25, slit); }   // The neck, and w is a gill
    // ---- Real leather at two sizes, drawn along the limb
    vec3 one = texture(hide, q * grain).xyz * 2. - 1., two = texture(hide, q.yx * grain * .31 + .37).xyz * 2. - 1.; vec3 d1 = texture(hidedata, q * grain).rgb, d2 = texture(hidedata, q.yx * grain * .31 + .37).rgb;
    float broad = cloud2(q * vec2(5., 3.) + t * 3.1), fine = cloud2(q * 21. + 5.), crease = folds2(q * vec2(9., 26.) + broad * 2.);
    float high = .45 * d1.r + .30 * d2.r + .25 * crease, hollow = clamp((1. - open) * .9 + .55 * (.5 - high), 0., 1.);
    vec3 c = mix(dark, light, clamp(.18 + .75 * high * open + .55 * (broad - .5), 0., 1.));
    // Stains as old as the rock, a mineral bloom on what is worn, and dirt in the depth.
    c = mix(c, c * vec3(1.18, .96, .72), smoothstep(.45, .75, broad) * .6); c = mix(c, c * vec3(.62, .80, .84), smoothstep(.52, .30, fine) * .5); float bloom = smoothstep(.60, .85, high) * smoothstep(.48, .72, cloud2(q * 3.1 + 11.)) * open; c += bloom * vec3(.060, .062, .055) * step(t, 5.5) * step(t, 3.5);
    c *= mix(1., .42, hollow);
    if (t > .5 && t < 1.5 && worn > 1.) c = mix(c, vec3(.34, .20, .15) * (.6 + .6 * high), smoothstep(1.35, 2., worn) * .55);
    rough += .30 * (d1.g - .5) + .14 * (d2.g - .5) - .06 * bloom;
    if (t > 4.5 && t < 5.5) {
        // Veins branch through a sail from its rods, and light shines through between them.
        float across = min(worn, 1. - worn), v1 = folds2(vec2(uv.x * 26. + 2. * noise2(uv * 9.), uv.y * 4.)), v2 = folds2(uv * vec2(44., 26.) + 9.); float vein = max(1. - smoothstep(.0, .16, v1), .6 * (1. - smoothstep(0., .14, v2))); vein = max(vein, 1. - smoothstep(0., .07, across));
        c = mix(c, vec3(.030, .020, .018), vein * .55); high += .25 * vein; through = vec3(.42, .22, .12) * (1. - .8 * vein) * (.5 + .5 * d2.r); deep = .75;
    }
    if (t > 1.5 && t < 2.5) {
        // The star: ochre and olive in patches, raw at the edge, with a net of veins that starts in the middle of each point and gets finer outward.
        float side = abs(fract(uv.x / .9 * 5. + .5) - .5) * 2., out_ = clamp(uv.y / .45 / .54, 0., 2.); vec2 net = vec2(uv.x * (30. - 10. * min(out_, 1.)), uv.y * 15.) + 1.1 * vec2(noise2(uv * 23.), noise2(uv * 23. + 7.));
        float thick = 1. - smoothstep(.0, .17, folds2(net)), hair = 1. - smoothstep(.0, .20, folds2(net * 2.9 + 4.)), stem = exp(-pow((side + .10 * (noise2(uv * 31.) - .5)) / (.050 * (1.25 - .5 * min(out_, 1.))), 2.)) * smoothstep(.15, .4, out_); float vein = clamp(max(max(stem, thick * .85), hair * .45 * smoothstep(.3, .9, out_)), 0., 1.) * (1. - worn);
        c = mix(c, c * vec3(.58, .72, .55), smoothstep(.42, .66, cloud2(uv * 13. + 2.)) * .8); c = mix(c, c * vec3(1.25, .74, .48), smoothstep(.45, .7, cloud2(uv * 8. + 17.)) * .75); c = mix(c, vec3(.17, .055, .036) * (.6 + .7 * high), smoothstep(.45, 1., thin) * .55);
        c = mix(c, vec3(.075, .022, .030), vein * .62); high += .3 * vein; rough -= .08 * vein; through = vec3(.62, .20, .07) * (1. - .85 * vein) * (.55 + .6 * d2.r); deep = .75;
        // Small warts stand on it, each with a pale head.
        vec2 cell = floor(uv * 150.), at = fract(uv * 150.) - .5 - .5 * (vec2(hash21(cell), hash21(cell + 9.)) - .5); float wart = (1. - smoothstep(.10, .26, length(at))) * step(.62, hash21(cell + 31.)) * (1. - thin); c += wart * vec3(.10, .085, .050);
    }
    // Slime gathers in the depth and runs down from there in streaks. It is darker, and it shines.
    float wet = clamp(i.instance.y, 0., 1.), film = 0.; if (wet > 0.) { film = clamp(wet * (.25 + 1.3 * smoothstep(.62, .42, d1.r) + .9 * smoothstep(.45, .70, cloud2(q * vec2(17., 2.6) + 3.)) + .8 * hollow - .3), 0., 1.); rough = mix(rough, .20, film); c *= 1. - .38 * film; }
    // ---- The slopes of the leather, along the directions in which the texture grows
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(uv), uy = dFdy(uv); float det = ux.x * uy.y - ux.y * uy.x;
    if (abs(det) > 1e-14) {
        vec3 tu = (px * uy.y - py * ux.y) / det, tv = (py * ux.x - px * uy.x) / det; tu = normalize(tu - n * dot(n, tu) + 1e-9); tv = normalize(tv - n * dot(n, tv) + 1e-9);
        vec2 g = one.xy * 1.05 + two.yx * vec2(.85, .85); float e = .05; vec2 w = vec2(9., 26.); g -= .22 * vec2(folds2((q + vec2(e / w.x, 0.)) * w + broad * 2.) - crease, folds2((q + vec2(0., e / w.y)) * w + broad * 2.) - crease) / e * .16;
        // Slime fills the pores. Far away the scales melt together and make the hide duller instead of glittering.
        float px1 = max(length(ux), length(uy)) * grain, melt = smoothstep(.0012, .008, px1); g *= deep * (1. - .55 * film) * (1. - .55 * melt); n = normalize(n + tu * g.x + tv * g.y); rough = sqrt(rough * rough + .055 * film + .10 * melt);
    }
    // ---- Holes in the hide, with blood that runs down from them. It is dark green and thick.
    if (t < .5) for (int w = 0; w < 4; w++) {
        float hole = i.data[w]; if (hole < 1.) continue; float around = uv.x / 3. - (floor(hole) - 1.) / 254.; around -= floor(around + .5); vec2 off = vec2(around * 2.6, uv.y - fract(hole) * 2.); if (abs(off.x) > .16 || off.y > .12) continue;
        float a = atan(off.y, off.x), torn = .75 + .55 * noise2(vec2(a * 2.2 + hole, 3.)) + .25 * noise2(vec2(a * 7., hole)), r = length(off) / (.021 * torn), inside = 1. - smoothstep(.75, 1., r), rim = exp(-pow((r - 1.25) / .30, 2.));
        // Three streams of different lengths, that wander along the creases.
        float runs = 0.; for (int k = 0; k < 3; k++) { float seed = hole * 3.7 + float(k) * 5.1, far = .16 + .50 * hash21(vec2(floor(seed), 2.)), x = off.x - (float(k) - 1.) * .016 - .022 * (noise2(vec2(uv.y * 9., seed)) - .5) - .012 * (noise2(vec2(uv.y * 31., seed)) - .5), wide = mix(.0095, .0035, clamp(-off.y / far, 0., 1.)); runs = max(runs, (1. - smoothstep(wide * .6, wide, abs(x))) * step(off.y, 0.) * (1. - smoothstep(far * .93, far, -off.y))); }
        float smear = (1. - smoothstep(1., 3.4, r + 1.2 * noise2(uv * 60.))) * .8, blood = max(max(runs, smear), rim * .7); c = mix(c, vec3(.010, .042, .016) * (.7 + .6 * d1.r), blood); rough = mix(rough, .13, blood); c = mix(c, vec3(.004, .014, .007), inside); rough = mix(rough, .10, inside); c += rim * (1. - inside) * vec3(.035, .040, .030) * d1.r; through *= 1. - blood;
    }
    // ---- Frost settles on what looks up, and in the pores
    float ice = clamp(i.instance.x, 0., 1.); if (ice > 0.) { float lies = smoothstep(1.16 - ice * .55, 1.42 - ice * .55, .55 * fine + .38 * (n.y * .5 + .5) + .30 * d1.r + .25 * broad); c = mix(c, vec3(.52, .58, .63) * (.7 + .5 * d1.r), lies * .85); rough = mix(rough, .62, lies); through *= 1. - lies; }
    // ---- Snow: it sticks where the wind drives it, on what looks up and in the furrows. w holds how much, above 1.
    float caught = clamp(i.instance.w - 1., 0., 1.); if (caught > 0. && t < 5.5) {
        vec3 face = normalize(i.normal); if (dot(face, i.view) < 0.) face = -face; float wind = dot(face.xz, -breeze.xy), grain_ = noise2(q * 210.), at = .10 * step(1.5, t) * step(t, 2.5) + .62 * clamp(face.y, 0., 1.) + .42 * clamp(wind, 0., 1.) + .42 * hollow + .34 * (broad - .5) + .22 * (fine - .5) + .16 * (grain_ - .5), cover = smoothstep(1.02 - .80 * caught, 1.14 - .80 * caught, at);
        c = mix(c, vec3(.80, .84, .89) * (.90 + .12 * grain_), cover * .95); rough = mix(rough, .88, cover); n = normalize(mix(n, face, cover * .7)); through *= 1. - cover; hollow *= 1. - cover;
    }
    s.baseColor = c; s.normal = n; s.roughness = clamp(rough, .12, .95); s.metallic = 0.; s.occlusion = mix(.25, 1., open) * (1. - .35 * hollow); s.specular = mix(1., .45, hollow);
    s.translucency = through * thin; s.scatter = t < .5 ? vec3(.06, .05, .04) : t > 4.5 && t < 5.5 ? vec3(.05) : vec3(.34, .17, .10);
}
