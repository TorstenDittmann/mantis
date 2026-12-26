// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// What the hunter wears and is: skin, indigo hemp with white stitches, vermilion cord, lacquered iron and sandalwood. It grew out of the arms of Madness.
// A vertex keeps the place where it was sculpted, so that patterns stay on it when the arm bends: x and z in the UV, y in the alpha of the color.
// One surface for all of it, because every surface of its own costs a slow computer up to a second at the start. Its kind: 0 skin, 1 quilted cloth, 2 the coat over it, 3 cord, 4 beads, 5 iron.
// Red is how open it is, green how it bends, blue what the sculptor painted.   instance: x blood, y wet, z how cold a hand is, w 1 for the left arm
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 a = cross(dFdy(p), n), b = cross(n, dFdx(p)); vec2 ux = dFdx(uv), uy = dFdy(uv); float turn = dot(dFdx(p), a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-24)); return mat3(t * size, d * size, n);
}
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (cloud(p.xz) + cloud(p.yz + 3.7) + cloud(p.xy + 9.1)) / 3.; }

// How far a point is from a line, and how far along it.
vec2 seam(vec2 p, vec2 a, vec2 b) { vec2 d = b - a; float l = length(d); d /= l; float t = clamp(dot(p - a, d), 0., l); return vec2(length(p - a - d * t), dot(p - a, d)); }
// One running stitch: a thread that dives under the cloth and comes up again. Returns how much of it lies here.
float stitch(vec2 s, float pitch, float wide) { float f = abs(fract(s.y / pitch) - .5) * pitch, long_ = pitch * .33; return smoothstep(wide, wide * .55, length(vec2(s.x, max(f - long_ + wide * .6, 0.)))); }
// The hemp leaf, sewn in white on blue since long ago: triangles, and three lines from each corner to the middle.
vec2 leaf(vec2 p, float size) {
    vec2 g = vec2(1., 1.7320508) * size, best = vec2(9.); p = mod(p, g); 
    vec2 q = p; if (q.y > g.y * .5) { q.y -= g.y * .5; q.x -= size * .5; } q.x = mod(q.x, size); float h = g.y * .5; vec2 a = vec2(0.), b = vec2(size, 0.), c = vec2(size * .5, h);
    if (q.x * 1.7320508 < q.y) { a = vec2(-size * .5, h); b = vec2(0.); c = vec2(size * .5, h); } else if ((size - q.x) * 1.7320508 < q.y) { a = vec2(size * .5, h); b = vec2(size, 0.); c = vec2(size * 1.5, h); }
    vec2 m = (a + b + c) / 3.; vec2 s = seam(q, a, b), t = seam(q, b, c); if (t.x < s.x) s = t; t = seam(q, c, a); if (t.x < s.x) s = t; t = seam(q, a, m); if (t.x < s.x) s = t; t = seam(q, b, m); if (t.x < s.x) s = t; t = seam(q, c, m); if (t.x < s.x) s = t; return s;
}
float sewn(vec3 p, float paint) {
    float turn = atan(p.x, p.y / .87);
    // Hemp leaves around the forearm between two bands of plain rows, and rows alone over the hand.
    if (paint > .4) { float row = p.z / .0052; float d = abs(fract(row) - .5) * .0052; return stitch(vec2(d, p.x + floor(row) * .0021), .0042, .00052); }
    float along = p.z + .43, r = .040, rows = abs(fract(p.z / .0050) - .5) * .0050; if (abs(along) > .066) return along < 0. ? stitch(vec2(rows, turn * r + floor(p.z / .0050) * .0019), .0042, .00050) : p.z < -.20 ? stitch(vec2(abs(fract(p.z / .0085) - .5) * .0085, turn * r * 1.3), .0046, .00050) : 0.;
    // Fourteen leaves fit around.
    return max(stitch(leaf(vec2(turn / 6.2831853 * 14. * .0180, along), .0180), .0036, .00052), stitch(vec2(abs(abs(along) - .0635), turn * r), .0040, .00055));
}

void detailed(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; bool skin = stuff.x < .5, cloth = stuff.x > .5 && stuff.x < 2.5, coat = stuff.x > 1.5 && stuff.x < 2.5;
    vec3 n = normalize(i.normal); vec3 p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b;
    float broad = cloud3(p * 14.), fine = cloud3(p * 70. + 5.), edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.), facing = clamp(dot(n, i.view), 0., 1.), height = 1.; vec3 bumped = n, color; float rough; s.metallic = 0.; s.scatter = vec3(0.); s.translucency = vec3(0.);
    vec3 form = vec3(.5, .5, 1.); float light = 1., red = 0.;
    if (skin || cloth) {
    vec3 w = pow(abs(normalize(cross(dFdx(p), dFdy(p)) + 1e-12)), vec3(3.)); w /= w.x + w.y + w.z;
    float size = cloth ? 15. : 26., deep = cloth ? .95 : 1.30;
    vec2 ua = p.xz * size, ub = p.yz * size, uc = p.xy * size; vec3 fa = texture(relief, ua).rgb, fb = texture(relief, ub).rgb, fc = texture(relief, uc).rgb; form = fa * w.y + fb * w.x + fc * w.z;
    vec3 thread = texture(weave, ua).rgb * w.y + texture(weave, ub).rgb * w.x + texture(weave, uc).rgb * w.z; light = dot(thread, vec3(.33)) / .32;
    vec3 ga = frame(n, i.position, ua) * vec3((fa.rg * 2. - 1.) * vec2(1., -1.) * deep, 1.), gb = frame(n, i.position, ub) * vec3((fb.rg * 2. - 1.) * vec2(1., -1.) * deep, 1.), gc = frame(n, i.position, uc) * vec3((fc.rg * 2. - 1.) * vec2(1., -1.) * deep, 1.);
    bumped = normalize(ga * w.y + gb * w.x + gc * w.z); height = form.b;
    }
    if (cloth) {
    // Dyed twelve times and washed a hundred: nearly black in the folds, and pale where it rubs.
    float faded = clamp(.30 * broad + .22 * fine + .75 * edge + .10 * paint - .12, 0., 1.); color = mix(vec3(.0050, .0088, .0205), vec3(.034, .056, .098), faded) * mix(.62, 1.30, light * .5) * mix(.55, 1.12, form.b); color *= mix(1., .45, hollow); color *= 1. + .55 * pow(1. - facing, 3.); rough = .90; float e;
    if (coat) {
    // The coat over it: brown from the juice of green persimmons, which also keeps out the rain. It is worn pale at the hem, and there two rows of thread run around.
    float old = smoothstep(.05, .0, p.z) * .35, dye = clamp(.42 * broad + .30 * fine + .45 * edge + old - .10, 0., 1.); color = mix(vec3(.0150, .0098, .0062), vec3(.094, .058, .032), dye) * mix(.60, 1.32, light * .5) * mix(.55, 1.12, form.b); color *= mix(1., .55, hollow); color *= 1. + .45 * pow(1. - facing, 3.); s.translucency = vec3(.016, .008, .004);
    float around_ = atan(p.x, p.y) * .075; e = max(stitch(vec2(abs(p.z - .010), around_), .0068, .00062), stitch(vec2(abs(p.z - .0165), around_ + .0034), .0068, .00062)) * .9;
    } else e = sewn(p, paint);
    vec3 cotton = vec3(.56, .53, .46) * mix(.72, 1.05, fine) * mix(1., .62, smoothstep(.55, .8, broad)) * mix(.75, 1., open); color = mix(color * (1. - .25 * e), cotton, smoothstep(.35, .75, e) * .92);
    bumped = normalize(bumped - (dFdx(e) * cross(dFdy(i.position), n) + dFdy(e) * cross(n, dFdx(i.position))) * .00035 / max(abs(dot(cross(dFdx(i.position), dFdy(i.position)), n)), 1e-12) * sign(dot(cross(dFdx(i.position), dFdy(i.position)), n)));
    } else if (!skin && stuff.x < 3.5) {
    // Silk cord, dyed with safflower and madder. It is the only red the hunter wears.
    color = vec3(.30, .022, .012) * mix(.55, 1.18, fine) * mix(.75, 1.1, broad) * mix(.38, 1., open) * mix(.8, 1.35, edge); rough = .58; color *= 1. + .8 * pow(1. - facing, 3.);
    } else if (!skin && stuff.x < 4.5) {
    // Turned from sandalwood, dark and smooth from years of a thumb.
    float grain = soften(vec2(p.x * 260. + 2. * broad, p.z * 1600. + 6. * soften(p.xz * 700.))); color = mix(vec3(.085, .032, .014), vec3(.215, .095, .042), grain) * mix(.6, 1.1, broad) * mix(.45, 1., open); rough = .30 + .16 * grain;
    } else if (!skin) {
    // Black lacquer over iron. On edges and rivets it has worn through to brown rust and bare metal.
    float worn = smoothstep(.42, .78, edge * .85 + .50 * (fine - .5) + .30 * (broad - .5) + .10 * paint), bare_ = smoothstep(.70, 1.05, edge * .95 + .55 * (fine - .5) + .25 * broad), chips = smoothstep(.70, .735, cloud3(p * 230.) * .72 + .28 * broad + .22 * edge);
    float under = max(worn, chips * .85); vec3 lacquer = vec3(.0125, .0105, .0100) * mix(.8, 1.3, broad), rust = mix(vec3(.085, .036, .018), vec3(.034, .024, .020), fine), steel = vec3(.40, .385, .37); color = mix(lacquer, rust, under); color = mix(color, steel, bare_ * worn * .85); s.metallic = bare_ * worn * .9; rough = mix(.24 + .22 * fine + .14 * hollow, .68, under); rough = mix(rough, .36, bare_ * worn); color *= mix(1., .5, hollow);
    bumped = normalize(n + (vec3(soften(p.xz * 900.), soften(p.yz * 900. + 3.), soften(p.xy * 900. + 7.)) - .5) * (.06 + .35 * under)); 
    } else {
    // Skin: red knuckles, pale hollows, dirt in the lines of a hand that sleeps outside.
    hollow *= .95; float ice = clamp(i.instance.z, 0., 1.); float nail = step(.5, paint); red = nail > .5 ? .25 : paint / .45; vec3 pale = vec3(.290, .180, .118), warm = vec3(.235, .082, .056);
    color = mix(pale, warm, clamp(red * (1.15 + .5 * smoothstep(0., .4, ice)) + (broad - .5) * .5 + .18 * smoothstep(.0, .5, ice), 0., 1.)); color *= mix(.86, 1.10, fine) * mix(1., .52, hollow) * mix(.70, 1.10, form.b);
    float vein = 1. - abs(2. * soften(p.xz * vec2(95., 34.) + 1.6 * soften(p.xz * 60.)) - 1.); color = mix(color, color * vec3(.74, .86, .92), smoothstep(.80, 1., vein) * smoothstep(.2, .8, n.y) * step(-.65, p.z) * .85); float cut1 = length(vec2(dot(p.xz - vec2(.006, -.590), vec2(.86, .51)) * step(abs(dot(p.xz - vec2(.006, -.590), vec2(-.51, .86))), .017), max(abs(dot(p.xz - vec2(.006, -.590), vec2(-.51, .86))) - .012, 0.) * 2.)) + step(.017, abs(dot(p.xz - vec2(.006, -.590), vec2(-.51, .86)))), cut2 = length(vec2(dot(p.xz - vec2(-.020, -.655), vec2(.30, .95)), max(abs(dot(p.xz - vec2(-.020, -.655), vec2(-.95, .30))) - .007, 0.) * 2.)); float scar = smoothstep(.0014, .0005, min(cut1, cut2)) * step(0., n.y); color = mix(color, vec3(.43, .27, .20), scar * .8); color *= mix(1., .62, smoothstep(.06, .30, hollow)); float freckle = smoothstep(.80, .88, soften(p.xz * 420.)) * smoothstep(.45, .7, broad); color *= mix(vec3(1.), vec3(.70, .58, .50), freckle * .6); float dirt = smoothstep(.55, .80, fine * .5 + broad * .3 + hollow * .6); color = mix(color, color * vec3(.40, .33, .28), dirt * .85); color *= .80 + .42 * cloud(p.xz * 46.); // The skin over a joint is creased across the finger, dry in the creases and shiny on the folds between them.
    float joint_ = smoothstep(.12, .40, paint) * step(paint, .5) * smoothstep(.0, .5, n.y), fold = soften(vec2(p.x * 70. + 9., p.z * 620. + 1.6 * soften(p.xz * 130.))) * .65 + soften(vec2(p.x * 160., p.z * 1500.)) * .35, crease = smoothstep(.46, .30, fold) * joint_;
    color *= 1. - .52 * crease; 
    // The lines that every hand has, crossing each other at a slant. Dirt of the road stays in them.
    vec2 q = p.xz * mat2(.80, .60, -.60, .80); float net = max(1. - abs(2. * soften(q * vec2(150., 420.) + 1.3 * soften(p.xz * 90.)) - 1.), 1. - abs(2. * soften(q.yx * vec2(130., 390.) + 7. + 1.3 * soften(p.zx * 90.)) - 1.)), line_ = smoothstep(.62, .99, net) * smoothstep(.0, .4, n.y + .3) * (.45 + .55 * broad);
    color *= mix(vec3(1.), vec3(.66, .58, .52), line_ * .34); crease = max(crease, line_ * .22);
    // Tendons and veins stand out on the back of the hand.
    float raised = smoothstep(.72, 1., vein) * smoothstep(.2, .8, n.y) * step(-.65, p.z); color *= 1. + .10 * raised;
    // Blood under it, uneven, and a little blue at the wrist.
    float mottled = cloud3(p * 38. + 2.); color *= mix(vec3(1.10, .95, .92), vec3(.90, 1.02, 1.05), smoothstep(.30, .70, mottled));
    bumped = normalize(bumped - (dFdx(crease) * cross(dFdy(i.position), n) + dFdy(crease) * cross(n, dFdx(i.position))) * .00045 / max(abs(dot(cross(dFdx(i.position), dFdy(i.position)), n)), 1e-12) * -sign(dot(cross(dFdx(i.position), dFdy(i.position)), n)));
    // Dry, with sweat only on what stands out.
    rough = .66 - .20 * smoothstep(.35, .75, fine * .5 + edge * .6 + .2 * form.b) + .12 * (1. - form.b) + .10 * crease - .10 * i.instance.y; s.scatter = vec3(.018, .010, .008); s.translucency = vec3(.005, .0018, .0012) * (.3 + .7 * edge);
    if (nail > .5) { float t = (paint - .55) / .45; color = mix(vec3(.40, .215, .165), vec3(.44, .36, .28), smoothstep(.80, .92, t)); color *= mix(.72, 1., fine) * mix(1., .55, smoothstep(.90, .99, t)); rough = .32; bumped = normalize(mix(bumped, n, .8)); }
    }
    // Rime on whatever looks up: first on the edges of the weave, then on the hairs of the hand.
    float cold = clamp(i.instance.z, 0., 1.); if (cold > .0) { float grain_ = cloud3(p * 210.) * .6 + cloud3(p * 95. + 4.) * .4, sits = .34 * clamp(n.y, 0., 1.) + .42 * edge + .55 * (broad - .5) + .80 * (grain_ - .5) + .10 * height; float lies = smoothstep(.72 - .30 * cold, 1.02 - .28 * cold, sits) * smoothstep(.25, .85, cold) * .85;
        if (skin) { lies *= .16; color = mix(color, vec3(.285, .066, .062) * mix(.7, 1.15, fine), cold * clamp(.20 + 1.3 * edge + .55 * red, 0., 1.) * .62); }
        color = mix(color, vec3(.50, .56, .64), lies * .80); rough = mix(rough, .82, lies); s.metallic *= 1. - lies; }
    float blood = clamp(i.instance.x, 0., 1.); if (blood > 0.) { float drops = smoothstep(.62, .66, cloud3(p * 160.) * .7 + .4 * blood * broad), lies = max(smoothstep(1.02 - blood * .60, 1.08 - blood * .60, broad * .55 + fine * .55), drops * smoothstep(0., .25, blood)); color = mix(color, vec3(.070, .004, .003), lies * .92); rough = mix(rough, .28, lies * .8); s.metallic *= 1. - lies; }
    float wet = clamp(i.instance.y, 0., 1.); color *= 1. - .4 * wet; rough = mix(rough, .28, wet * .6);
    s.snow = 0.; // Warm hands, and they never keep still.
    s.baseColor = color; s.roughness = clamp(rough, .2, 1.); s.normal = bumped; s.occlusion = mix(.18, 1., smoothstep(0., .85, open)) * mix(.7, 1., height); s.specular = mix(.35, 1., open);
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
