// An orca. The vertex color is where the point lies on the resting body in metres (nose at z = -3.72, tail at 3.9), and what it is:
//   0 skin, 1 inside the mouth, 2 a tooth (y along it), 3 the eye (x, y, z on a ball of one, x outward), 4 a flipper, 5 a fluke, 6 the fin, 7 the tongue.
//   instance.y is how wet it is, instance.z the seconds that move the water, instance.w a number of its own.
// Scratches beside each other, as the teeth of another one leave them. Only one cell is asked, so it costs little.
float rakes(vec2 p, float wide, float own) {
    float blur = length(fwidth(p)) / wide; vec2 q = p / wide + own * 7.3, cell = floor(q), f = fract(q) - .5; float h = hash21(cell), g = hash21(cell + 17.); if (h > .15) return 0.; h *= 2.2;
    float a = (g - .5) * 1.5, c = cos(a), d = sin(a); f = vec2(c * f.x + d * f.y, c * f.y - d * f.x); f.y += .10 * f.x * f.x * (h * 8. - 1.); float ends = smoothstep(.40, .22, abs(f.x)) , near = abs(fract(f.y * 13. + .5) - .5) / 13.; return smoothstep(.0085 + blur, .0025, near * (.6 + h)) / (1. + 90. * blur) * ends * step(abs(f.y), .155);
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float kind = floor(i.color.w + .5); vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float own = i.instance.w;
    s.alpha = 1.; s.metallic = 0.; s.occlusion = 1.; s.scatter = vec3(0.); s.emissive = vec3(0.); s.specular = 1.;
    if (kind == 3.) {
        // Brown, with a dark slit that lies flat, and at the rim the white that shows when it looks sideways.
        float ring = length(p.yz), pupil = smoothstep(.02, -.04, length(vec2(p.z * .75, p.y * 1.5)) - .30), iris = smoothstep(.62, .56, ring); vec3 brown = mix(vec3(.050, .026, .014), vec3(.13, .070, .035), noise2(vec2(atan(p.y, p.z) * 9., ring * 3.)));
        s.baseColor = mix(mix(vec3(.30, .26, .24), vec3(.20, .06, .05), smoothstep(.70, .95, ring)), mix(brown, vec3(.002), pupil), iris) * smoothstep(1.25, .75, abs(p.y) * 1.5); s.roughness = .03; s.normal = n; return;
    }
    float broad = noise2(p.zy * 2.3 + own * 9. + p.x), fine = noise2(vec2(p.z * 23., p.y * 19. + p.x * 17.));
    if (kind == 2.) { s.baseColor = mix(vec3(.36, .25, .13), vec3(.68, .61, .47), smoothstep(-.1, .55, p.y)) * (.75 + .35 * fine) * smoothstep(-.2, .15, p.y); s.roughness = .20; s.normal = n; s.scatter = vec3(.1, .07, .04); return; }
    if (kind == 1. || kind == 7.) {
        // Gums, palate with folds across, and a tongue like wet rubber. It gets dark toward the throat.
        float deep = smoothstep(-3.3, -2.35, p.z); vec3 c = mix(vec3(.40, .17, .15), vec3(.20, .09, .085), smoothstep(.45, .7, noise2(p.zx * 7. + own * 5.))); if (kind == 7.) c = mix(vec3(.44, .20, .19), vec3(.30, .15, .15), fine); float fold = sin(p.z * 95. + 3. * noise2(p.xz * 11.)) * (kind == 1. ? 1. : .25);
        n = normalize(n + vec3(0., .1, 1.) * fold * .10 + (vec3(noise2(p.xz * 60.), noise2(p.xz * 67. + 5.), noise2(p.zx * 71. + 9.)) - .5) * .25); s.baseColor = c * (.8 + .3 * fine) * mix(1., .10, deep); s.occlusion = mix(1., .25, deep); s.roughness = .13; s.scatter = vec3(.20, .05, .04) * (1. - deep); s.normal = n; return;
    }
    float z = p.z, side = abs(p.x), skin = step(kind, .5), wave = .030 * (noise2(vec2(z * 4., own * 9.)) - .5) + .010 * (noise2(vec2(z * 19., p.y * 9.)) - .5);
    // The white: the whole lower jaw up to the lip, the throat, a narrow band between the flippers, the belly, and a lobe that runs up the flank.
    float t = clamp((z + 3.72) / .98, 0., 1.4), lips = -.098 - .115 * sin(min(t, 1.) * 1.948) + .045 * smoothstep(.72, 1.05, t);
    float low = mix(lips - .012, -.40, smoothstep(-2.78, -2.2, z)); low = mix(low, -.755, smoothstep(-2.25, -1.55, z)); low = mix(low, -.60, smoothstep(-1.1, .3, z)); low = mix(low, -.95, smoothstep(1.75, 2.35, z)); float belly = smoothstep(.007, -.007, p.y - low - wave);
    vec2 e = vec2(z - 1.32, p.y + .30); e = vec2(e.x * .84 + e.y * .54, e.y * .84 - e.x * .54); float lobe = smoothstep(.012, -.012, (length(vec2(e.x / (e.x > 0. ? .92 : .75), e.y / (.205 - .07 * e.x))) - 1.) * .2 + wave * .8);
    // The patch behind the eye: round in front, lying aslant, running out behind. And the grey saddle behind the fin.
    vec2 k = vec2(z + 1.98, p.y - .235); k = vec2(k.x * .975 + k.y * .22, k.y * .975 - k.x * .22); float eye = smoothstep(.009, -.009, (length(vec2(k.x / (k.x > 0. ? .56 : .36), k.y / (.150 - .085 * smoothstep(0., .56, k.x)))) - 1.) * .15 + wave * .5) * step(.1, side);
    float saddle = smoothstep(.10, -.16, length(vec2((z - 1.02 + .55 * side) / .78, (p.y - .84) / .50)) - 1. + .5 * (broad - .5) + .25 * (fine - .5)) * smoothstep(.0, .12, side + .10 * smoothstep(.9, 1.3, z)) * skin;
    float under = kind == 5. ? smoothstep(.12, -.12, i.normal.y) * smoothstep(1.06, .98, side + 1.1 * max(0., p.z - 3.62 - .25 * side)) * smoothstep(3.0, 3.06, p.z - .35 * side) : 0.; float pale = max(skin * max(max(belly, lobe), eye), under);
    // Black that is never flat: brown where the light goes in, blotches, old scars from ice and squid, rakes from teeth.
    vec3 black = mix(vec3(.0080, .0085, .0100), vec3(.0125, .0122, .0124), smoothstep(.3, .8, broad * .7 + fine * .3)), white = mix(vec3(.60, .605, .57), vec3(.74, .75, .73), broad); white = mix(white, vec3(.50, .42, .24), smoothstep(.40, .85, noise2(p.zy * 2.1 + 7.) * .6 + noise2(p.zy * 9.) * .4) * .55 * smoothstep(-.1, -.5, p.y + .2 * step(.5, eye)));
    vec2 flat_ = vec2(z, p.y + sign(p.x) * 3.7 + (kind == 6. ? 9. : 0.)); float marks = max(rakes(flat_, .62, own), rakes(flat_ + 3.31, .37, own + 1.) * .8) * (.35 + .65 * fine) * mix(1., smoothstep(.03, .16, abs(p.x)), step(kind, .5)); vec2 pit = flat_ * 7. + own * 3., home = floor(pit); float dot_ = hash21(home + 5.); marks = max(marks, smoothstep(.10, .06, length(fract(pit) - .3 - .4 * vec2(hash21(home), hash21(home + 9.)))) * step(.955, dot_));
    vec3 c = mix(mix(black, vec3(.105, .108, .110) * (.7 + .6 * fine), saddle), white, pale); c = mix(c, mix(vec3(.085, .083, .084), vec3(.36, .27, .24), pale), marks * .75);
    // The groove between the lips, folds around the eye and behind the corner of the mouth, and the blowhole, a crescent a little left of the middle.
    float lip = skin * smoothstep(.014, .002, abs(p.y - lips)) * smoothstep(-2.70, -2.76, z), er = length(vec2(z + 2.565, p.y + .030)), lid = skin * step(.3, side) * smoothstep(.050, .036, er), fold = skin * step(.3, side) * smoothstep(.20, .07, er) * sin(er * 260. + 2. * noise2(p.zy * 20.)); vec2 bh = vec2(p.x + .03, z + 2.42); float hole = skin * step(.4, p.y) * smoothstep(.016, .004, abs(length(bh * vec2(1., 1.15)) - .070)) * smoothstep(.02, -.02, bh.y);
    c *= 1. - .85 * max(max(lip, lid), hole); s.occlusion = 1. - .8 * max(max(lip, lid), hole);
    float rough = mix(.20, .33, fine * .55 + marks * .5 + saddle * .3); rough = mix(rough, .30, pale);
    // Skin like wet rubber: broad soft unevenness of the flesh under it, and creases where the neck bends.
    vec2 q = vec2(z * 5., (p.y + p.x) * 2.2); vec3 flesh = vec3(noise2(q), noise2(q + 31.), noise2(q.yx * 1.7 + 11.)) - .5, pore = vec3(noise2(p.zy * 97. + p.x * 61.), noise2(p.yz * 89. + 9.), noise2(p.zy * 83. - p.x * 71.)) - .5; float neck = skin * sin(z * 52. + 6. * noise2(p.zy * vec2(3., 6.))) * smoothstep(-2.6, -2.2, z) * smoothstep(-1.2, -1.7, z);
    n = normalize(n + flesh * .06 + pore * .018 + vec3(0., 0., 1.) * (neck * .012 + fold * .05) - marks * .06);
    // A film of water that runs off: sheets that slide down, threads that wander between them, and drops that stay. Down is down in the world, however it lies.
    float wet = i.instance.y, sec = i.instance.z, fall = i.position.y; vec2 w = vec2(z * 1.0 + (p.x + p.y) * .6, fall + sec * .9); float wander = .06 * sin(fall * 4.3 + z * 5.), a = noise2(vec2((w.x + wander) * 11., w.y * 1.6)), b = noise2(vec2((w.x + wander * 1.6) * 34., w.y * 3.1 + sec * .8)); float sheet = smoothstep(.80 - .45 * wet, .95 - .30 * wet, a) * wet, thread = smoothstep(.80 - .25 * wet, .92 - .10 * wet, b) * wet;
    float film = clamp(sheet * .8 + thread, 0., 1.); vec3 across = normalize(cross(n, vec3(0., 1., 0.)) + 1e-4); n = normalize(n + across * ((a - .5) * sheet * .05 + (b - .5) * thread * .12) + vec3(0., 1., 0.) * (noise2(vec2(w.x * 26., w.y * 9.)) - .5) * film * .05);
    rough = mix(rough, .27, max(film * .5, wet * .8)); c *= mix(1., .85, wet);
    // Deep in dark water nothing of it shines: the white gets as dim as the sea, and the sea adds its own blue.
    float under_ = clamp((i.instance.x - i.position.y) * .8, 0., 1.); c *= mix(vec3(1.), vec3(.42, .20, .17), under_ * pale);
    s.baseColor = c; s.roughness = rough; s.normal = n; s.specular = .75;
}
