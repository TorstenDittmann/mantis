// The mountains and the snow around them, from an arm's length to sixty kilometres. The uv hold how open a place is and how much it lies above its surroundings.
float wave(vec3 p) { return noise2(p.xz + p.y * vec2(.37, .73)); }

// A surface of the foundry, projected from three sides. Its facts hold how it slopes to the right and up, and in alpha how much light reaches a place.
vec3 leaning(vec4 a, vec4 b, vec4 c, vec3 w) {
    vec2 u = a.rg * 2. - 1., v = b.rg * 2. - 1., t = c.rg * 2. - 1.;
    return vec3(0., u.y, u.x) * w.x + vec3(v.x, 0., -v.y) * w.y + vec3(t.x, t.y, 0.) * w.z;
}
// How light the snow is, and how it leans along x and z.
// Two pictures of it, one turned and larger, take turns, so that no eye finds the same place twice.
vec3 cups(vec2 at) {
    const mat2 turn = mat2(.788, -.616, .616, .788); vec2 to = at + .22 * vec2(noise2(at * .63), noise2(at * .63 + 9.)); vec4 a = texture(cdsnow, to), b = texture(cdsnow, turn * to * .61 + .37); float which = smoothstep(.40, .60, noise2(at * .47 + 3.));
    vec2 one = vec2(a.r, 1. - a.g) - .5, two = (vec2(b.r, 1. - b.g) - .5) * turn; return vec3(clamp(.5 + (mix(a.a, b.a, which) - .86) * 3., 0., 1.), mix(one, two, which) + .5);
}
#define AROUND(map, mid, gain, at, tone, much) { vec3 o_ = (at) * vec3(1., -1., 1.); vec4 a_ = texture(map, o_.zy), b_ = texture(map, o_.xz), c_ = texture(map, o_.xy); lean += (much) * leaning(a_, b_, c_, w); tone = clamp(.5 + (dot(vec3(a_.a, b_.a, c_.a), w) - (mid)) * (gain), 0., 1.); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position + cdhome.xyz, n = i.normal; float away = distance(i.position, cameraPosition()), open = i.uv.x, over = i.uv.y;
    vec3 w = n * n; w *= w; w /= w.x + w.y + w.z; vec3 q = p + 9. * vec3(wave(p / 37.), wave(p / 41. + 7.), wave(p / 43. + 3.));
    // The same rock at the two sizes that fit the distance.
    float step = clamp(log2(max(away, 30.) / 60.) / 2.3, 0., 3.), low = floor(step), t = smoothstep(.25, .75, step - low); float size = 17. * pow(4.9, low); vec3 lean = vec3(0.);
    float tone, next, huge; AROUND(cdcliff, .74, 1., q / size, tone, (1. - t) * .9) AROUND(cdcliff, .74, 1., q / (size * 4.9) + .37, next, t * .9) AROUND(cdcliff, .74, 1., p / (size * 31.) + .11, huge, .35)
    tone = mix(mix(tone, next, t), huge, .35);
    // Beds of slate, schist and lighter quartzite, tilted and folded.
    float fold = p.y + p.x * .05 + 620. * noise2(p.xz / 2600.) + 90. * noise2(p.xz / 430.) + p.z * .11, bed = noise2(vec2(fold / 74. + 2.6 * noise2(p.xz / 900. + p.y / 1100.), 1.)) * .5 * (.4 + noise2(p.xz / 1300. + p.y / 700.)) + noise2(vec2(fold / 17., 4.)) * .3 + noise2(vec2(fold / 5.3, 9.)) * .15;
    vec3 rock = mix(vec3(.013, .016, .022), vec3(.036, .040, .049), smoothstep(.25, .8, bed)); rock = mix(rock, vec3(.062, .065, .072), .4 * smoothstep(.72, .86, noise2(vec2(fold / 120., 20.)) * .7 + noise2(p.xz / 700.) * .3));
    rock *= (tone * tone * 3.6 + .12) * vec3(.70, .69, .69);

    // Snow lies where it is flat, sheltered and not too high. The wind has polished the glaciers down to blue ice.
    float height = p.y, broad = noise2(p.xz / 190.) * .6 + noise2(p.xz / 47.) * .4, fine = noise2(p.xz / 9.) * .5 + tone * .5, flatness = n.y + (tone - .5) * .22;
    float line = 1. - smoothstep(-260., 260., height - cdhome.w + (broad - .5) * 700. - open * 60.); float hold = mix(.93, .62, line) + .10 * clamp(over, -1., 1.) - .07 * (broad - .5);
    float cover = smoothstep(hold - .05, hold + .06, flatness + (fine - .5) * .10); cover = max(cover, smoothstep(.90, .955, n.y + (tone - .5) * .05)); cover = max(cover, smoothstep(.76, .84, n.y + (tone - .5) * .04) * smoothstep(2650., 2950., height) * smoothstep(3900., 3700., height));
    vec2 along_ = vec2(dot(p.xz, vec2(.94, .34)) / 5.5, dot(p.xz, vec2(-.34, .94))); float ice = smoothstep(.50, .80, noise2(along_ / 34. + 4.) * .45 + noise2(along_ / 11.) * .35 + noise2(p.xz / 700.) * .3) * smoothstep(.90, .97, n.y) * smoothstep(300., 900., height) * .8;
    vec3 white = mix(vec3(.86, .85, .82), vec3(.91, .89, .86), broad), drift = cups(p.xz / 3.1), drifts = cups(p.zx / 41.); float calm = mix(.25, 1., smoothstep(.35, .65, noise2(p.xz / 26. + 40.))); drift = mix(vec3(.5), drift, calm); white *= mix(1., .55 + drift.r * .9, exp(-away / 60.)); white = mix(white, vec3(.46, .56, .62), ice);
    vec3 roll = vec3(drifts.g - .5, 0., drifts.b - .5) * .5 + vec3(drift.g - .5, 0., drift.b - .5) * .8 * exp(-away / 60.);

    // The glacier in the pass: great cups that the wind has cut, bands of old dirt along the flow, and crevasses across it.
    float old = smoothstep(2650., 2950., height) * smoothstep(.86, .95, n.y) * cover; if (old > 0.) {
        vec2 f = vec2(p.x + 60. * noise2(p.xz / 340.), p.z + 45. * noise2(p.xz / 210. + 5.)); vec3 wide = cups(p.xz / 23.), vast = cups(p.zx / 117. + .3); roll += old * (vec3(wide.g - .5, 0., wide.b - .5) * 1.5 + vec3(vast.g - .5, 0., vast.b - .5) * 1.1);
        float band = noise2(vec2(f.x / 13., f.y / 420.)) * .6 + noise2(vec2(f.x / 47., f.y / 900.)) * .4; white *= mix(1., .62 + .38 * smoothstep(.25, .62, band) + (wide.r - .5) * .35, old);
        // Crevasses run right across the flow in long arcs, one behind the other, and taper at both ends.
        float arc = (f.y + .00045 * (p.x - 2400.) * (p.x - 2400.) + 22. * noise2(p.xz / 70.) + 3. * noise2(p.xz / 9.)) / 44., row = floor(arc), gap_ = abs(arc - row - .5) * 44., wide_ = 1.9 * smoothstep(.50, .78, noise2(vec2(p.x / 85. + row * 7.31, row * 3.17))) * smoothstep(.38, .62, noise2(p.xz / 380. + 60.)), rim = max(fwidth(arc) * 44., .15);
        float crevasse = (1. - smoothstep(wide_ - rim * .5, wide_ + rim * .5, gap_)) * smoothstep(.0, .3, wide_) * min(1., wide_ * 1.6 / rim) * old; white = mix(white, vec3(.05, .11, .15), crevasse * .8); ice = max(ice, .5 * old * smoothstep(.4, .7, wide.r));
    }
    s.baseColor = mix(rock, white, cover); s.roughness = mix(.82 - .25 * tone, mix(.75, .28, ice), cover); s.metallic = 0.; s.specular = mix(.7, .6, cover);
    float combed = smoothstep(.35, .75, noise2(p.xz / 330. + 12.)); roll += vec3(-.34, 0., .94) * ((noise2(along_ / 9. + 31.) - noise2(along_ / 9. + vec2(31., 31.4))) * .16 + (noise2(p.xz / 38.) - noise2(p.xz / 38. + vec2(.1, .35))) * .35) * combed * smoothstep(40., 400., away);
    s.normal = normalize(n + lean * (1. - cover) * vec3(1., 1., 1.) + roll * cover); s.occlusion = clamp(open, 0., 1.) * mix(clamp(tone * 1.7, .35, 1.), 1., max(cover, t * .5));
}
