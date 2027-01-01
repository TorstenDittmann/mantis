// What the hunter wears and is: skin, indigo hemp with white stitches, pale linen, one vermilion cord, black iron and sandalwood. Only colours and large shapes: the brush of Art/look/after.glsl does the rest.
// A vertex keeps the place where it was sculpted, so that patterns stay on it when the arm bends: x and z in the UV, y in the alpha of the color.
// One surface for all of it, because every surface of its own costs a slow computer up to a second at the start. Its kind: 0 skin, 1 quilted cloth, 2 the coat over it, 3 cord, 4 beads, 5 iron.
// Red is how open it is, green how it bends, blue what the sculptor painted.   instance: x blood, y wet, z how cold a hand is, w 1 for the left arm
float broadly(vec3 p) { return (noise2(p.xz) + noise2(p.yz + 3.7) + noise2(p.xy + 9.1)) / 3.; }

// How far a point is from a line, and how far along it.
vec2 seam(vec2 p, vec2 a, vec2 b) { vec2 d = b - a; float l = length(d); d /= l; float t = clamp(dot(p - a, d), 0., l); return vec2(length(p - a - d * t), dot(p - a, d)); }
// One running stitch: a thread that dives under the cloth and comes up again. Returns how much of it lies here.
float stitch(vec2 s, float pitch, float wide, float pixel) {
    float f = abs(fract(s.y / pitch) - .5) * pitch, long_ = pitch * .33;
    float dist = length(vec2(s.x, max(f - long_ + wide * .6, 0.)));
    float feather = max(wide * .225, pixel * .5);
    return (1. - smoothstep(wide * .775 - feather, wide * .775 + feather, dist)) * (1. - smoothstep(wide, pitch * .6, pixel));
}
// The hemp leaf, sewn in white on blue since long ago: triangles, and three lines from each corner to the middle.
vec2 leaf(vec2 p, float size) {
    vec2 g = vec2(1., 1.7320508) * size, best = vec2(9.); p = mod(p, g); 
    vec2 q = p; if (q.y > g.y * .5) { q.y -= g.y * .5; q.x -= size * .5; } q.x = mod(q.x, size); float h = g.y * .5; vec2 a = vec2(0.), b = vec2(size, 0.), c = vec2(size * .5, h);
    if (q.x * 1.7320508 < q.y) { a = vec2(-size * .5, h); b = vec2(0.); c = vec2(size * .5, h); } else if ((size - q.x) * 1.7320508 < q.y) { a = vec2(size * .5, h); b = vec2(size, 0.); c = vec2(size * 1.5, h); }
    vec2 m = (a + b + c) / 3.; vec2 s = seam(q, a, b), t = seam(q, b, c); if (t.x < s.x) s = t; t = seam(q, c, a); if (t.x < s.x) s = t; t = seam(q, a, m); if (t.x < s.x) s = t; t = seam(q, b, m); if (t.x < s.x) s = t; t = seam(q, c, m); if (t.x < s.x) s = t; return s;
}

void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; vec3 n = normalize(i.normal), p = vec3(i.uv.x, i.color.a - .5, i.uv.y), color; float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b, rough = .85;
    float broad = broadly(p * 30.), edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.), cold = clamp(i.instance.z, 0., 1.), blood = clamp(i.instance.x, 0., 1.), wet = clamp(i.instance.y, 0., 1.); s.metallic = 0.;
    vec3 shade = vec3(.62, .52, .80);
    float pixel = length(fwidth(p));
    if (stuff.x < .5) {
    // Skin: ochre on the planes, red where the knuckles and tips are, violet between the fingers.
    bool nail = paint > .5; float red = nail ? 0. : paint / .45; color = mix(vec3(.275, .128, .064), vec3(.250, .066, .036), clamp(red * .85 + .35 * (broad - .5) + .3 * cold, 0., 1.)); color = mix(color, vec3(.40, .215, .115), edge * .5); color = mix(color, vec3(.190, .075, .072), smoothstep(.25, .9, hollow) * .6);
    color = mix(vec3(.085, .026, .034), color, smoothstep(.06, .55, open));
    if (nail) color = mix(vec3(.60, .36, .27), vec3(.70, .58, .44), step(.88, paint)); color = mix(color, vec3(.52, .20, .22), cold * .45 * (.4 + red)); rough = .7;
    } else if (stuff.x < 1.5 && paint > .8) {
    // Linen, pale and warm, grey blue where one turn lies under the next.
    color = mix(vec3(.32, .275, .205), vec3(.47, .42, .32), clamp(edge + broad - .3, 0., 1.)); color = mix(color, vec3(.26, .22, .21), smoothstep(.35, .9, hollow) * .6);
    } else if (stuff.x < 1.5) {
    // Indigo with hemp leaves in large white stitches, seven around the arm.
    color = mix(vec3(.014, .024, .062), vec3(.042, .072, .145), clamp(.25 + .9 * edge + .7 * (broad - .5), 0., 1.)); color = mix(color, vec3(.010, .009, .030), hollow * .8);
    float turn = atan(p.x, p.y / .87) / 6.2831853, sewn = stitch(leaf(vec2(turn * 7. * .046, p.z + .43), .046), .0140, .0016, pixel) * smoothstep(-.478, -.470, p.z); color = mix(color, vec3(.50, .49, .44) * mix(1., .55, hollow), sewn);
    } else if (stuff.x < 2.5) {
    // The coat over it: brown from the juice of green persimmons and faded where the sun fell on it, woven in stripes that run down the arm, or from here it looks like a bare one. Folds go around it at a slant.
    float turn = atan(p.x, p.y), hem = 1. - step(.034, p.z), fold = noise2(vec2(turn * 1.1 + p.z * 13., p.z * 24.)); color = mix(vec3(.070, .026, .024), vec3(.235, .108, .042), clamp(.12 + .75 * edge + .9 * (fold - .28), 0., 1.)); color = mix(color, vec3(.036, .016, .044), max(hollow * .85, .7 * smoothstep(.40, .24, fold)));
    float lane = turn * 2.0690, side = abs(fract(lane) - .5), even = step(.5, fract(floor(lane) * .5 + .25)); color = mix(color, mix(vec3(.030, .050, .110), vec3(.43, .31, .16), even) * mix(.55, 1.25, fold), 1. - smoothstep(.07, .10, side));
    // Where it wore through at the elbow a piece of another coat is sewn on, with small white crosses.
    vec2 q = vec2(turn * .075 - .035, p.z - .165) / vec2(.050, .062), cell = abs(fract(vec2(q.x * 3.5, q.y * 4.3)) - .5); float patch_ = step(max(abs(q.x), abs(q.y)), 1. + .06 * (broad - .5)); color = mix(color, mix(vec3(.018, .034, .080), vec3(.050, .092, .170), fold), patch_); color = mix(color, vec3(.52, .50, .44), patch_ * step(min(cell.x, cell.y), .075) * step(max(cell.x, cell.y), .27));
    color = mix(color, mix(vec3(.016, .024, .055), vec3(.045, .070, .130), clamp(edge + fold - .2, 0., 1.)), hem);
    float around_ = turn * .075;
    color = mix(color, vec3(.66, .62, .52), max(stitch(vec2(abs(p.z - .044), around_), .0170, .0019, pixel),
                                                  stitch(vec2(abs(p.z - .018), around_ + .008), .0170, .0017, pixel)));
    } else if (stuff.x < 3.5) {
    // The cord is the only red that the hunter wears.
    color = mix(vec3(.150, .012, .012), vec3(.33, .034, .022), clamp(.3 + edge + .6 * (broad - .5), 0., 1.)); color = mix(color, vec3(.11, .004, .020), clamp(hollow + .6 * (1. - open), 0., 1.) * .8);
    } else if (stuff.x < 4.5) {
    color = mix(vec3(.20, .070, .026), vec3(.44, .190, .070), clamp(.35 + .9 * (broad - .5) + .5 * n.y, 0., 1.)); color *= mix(shade, vec3(1.), smoothstep(.1, .8, open)); rough = .45;
    } else {
    // Black lacquer that has worn to warm steel wherever an edge stands out.
    color = mix(vec3(.022, .022, .034), vec3(.060, .062, .085), broad); color = mix(color, vec3(.50, .44, .36), smoothstep(.30, .70, edge + .3 * (broad - .5))); color = mix(color, vec3(.012, .009, .020), hollow * .8); rough = .42; s.metallic = .15;
    }
    // Snow and rime on whatever looks up. On skin they melt.
    float lies = smoothstep(.25, .85, cold) * smoothstep(.45, .75, .7 * clamp(n.y, 0., 1.) + .5 * edge + .5 * (broad - .5)); color = mix(color, vec3(.62, .69, .80), lies * (stuff.x < .5 ? .15 : .8));
    if (blood > 0.) { float drops = smoothstep(1.02 - blood * .60, 1.07 - blood * .60, broadly(p * 55. + 2.) * .75 + broad * .4); color = mix(color, vec3(.26, .008, .010), drops * .92); rough = mix(rough, .3, drops); }
    color *= 1. - .35 * wet; rough = mix(rough, .35, wet * .6);
    s.scatter = vec3(0.); s.translucency = vec3(0.); s.snow = 0.; s.baseColor = color * mix(shade, vec3(1.), smoothstep(0., .5, open)); s.roughness = rough; s.normal = n; s.occlusion = mix(.35, 1., smoothstep(0., .85, open)); s.specular = mix(.35, 1., open);
}
