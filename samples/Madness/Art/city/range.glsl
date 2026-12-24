// The mountains and the snow around them, from an arm's length to sixty kilometres. The uv hold how open a place is and how much it lies above its surroundings.
float wave(vec3 p) { return noise2(p.xz + p.y * vec2(.37, .73)); }

// One photograph, projected from three sides. Red is how light the stone is, green and blue are how it leans.
vec3 leaning(vec3 a, vec3 b, vec3 c, vec3 w) {
    vec2 u = a.gb * 2. - 1., v = b.gb * 2. - 1., t = c.gb * 2. - 1.;
    return vec3(0., u.y, u.x) * w.x + vec3(v.x, 0., v.y) * w.y + vec3(t.x, t.y, 0.) * w.z;
}
#define AROUND(map, at, tone, much) { vec3 o_ = at, a_ = texture(map, o_.zy).rgb, b_ = texture(map, o_.xz).rgb, c_ = texture(map, o_.xy).rgb; lean += (much) * leaning(a_, b_, c_, w); tone = dot(vec3(a_.r, b_.r, c_.r), w); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position + cdhome.xyz, n = i.normal; float away = distance(i.position, cameraPosition()), open = i.uv.x, over = i.uv.y;
    vec3 w = n * n; w *= w; w /= w.x + w.y + w.z; vec3 q = p + 9. * vec3(wave(p / 37.), wave(p / 41. + 7.), wave(p / 43. + 3.));
    // The same rock at the two sizes that fit the distance.
    float step = clamp(log2(max(away, 30.) / 60.) / 2.3, 0., 3.), low = floor(step), t = smoothstep(.25, .75, step - low); float size = 17. * pow(4.9, low); vec3 lean = vec3(0.);
    float tone, next, huge; AROUND(cdcliff, q / size, tone, (1. - t) * .9) AROUND(cdcliff, q / (size * 4.9) + .37, next, t * .9) AROUND(cdcliff, p / (size * 31.) + .11, huge, .35)
    tone = mix(mix(tone, next, t), huge, .35);
    // Beds of slate, schist and lighter quartzite, tilted and folded.
    float fold = p.y + p.x * .05 + 620. * noise2(p.xz / 2600.) + 90. * noise2(p.xz / 430.) + p.z * .11, bed = noise2(vec2(fold / 74. + 2.6 * noise2(p.xz / 900. + p.y / 1100.), 1.)) * .5 * (.4 + noise2(p.xz / 1300. + p.y / 700.)) + noise2(vec2(fold / 17., 4.)) * .3 + noise2(vec2(fold / 5.3, 9.)) * .15;
    vec3 rock = mix(vec3(.013, .016, .022), vec3(.036, .040, .049), smoothstep(.25, .8, bed)); rock = mix(rock, vec3(.062, .065, .072), .4 * smoothstep(.72, .86, noise2(vec2(fold / 120., 20.)) * .7 + noise2(p.xz / 700.) * .3));
    rock *= (tone * tone * 3.6 + .12) * vec3(.62, .68, .78);

    // Snow lies where it is flat, sheltered and not too high. The wind has polished the glaciers down to blue ice.
    float height = p.y, broad = noise2(p.xz / 190.) * .6 + noise2(p.xz / 47.) * .4, fine = noise2(p.xz / 9.) * .5 + tone * .5, flatness = n.y + (tone - .5) * .22;
    float line = 1. - smoothstep(-260., 260., height - cdhome.w + (broad - .5) * 700. - open * 60.); float hold = mix(.93, .62, line) + .10 * clamp(over, -1., 1.) - .07 * (broad - .5);
    float cover = smoothstep(hold - .05, hold + .06, flatness + (fine - .5) * .10); cover = max(cover, smoothstep(.90, .955, n.y + (tone - .5) * .05));
    vec2 along_ = vec2(dot(p.xz, vec2(.94, .34)) / 5.5, dot(p.xz, vec2(-.34, .94))); float ice = smoothstep(.50, .80, noise2(along_ / 34. + 4.) * .45 + noise2(along_ / 11.) * .35 + noise2(p.xz / 700.) * .3) * smoothstep(.90, .97, n.y) * smoothstep(300., 900., height) * .8;
    vec3 white = mix(vec3(.86, .85, .82), vec3(.91, .89, .86), broad), drift = texture(cdsnow, p.xz / 3.1).rgb, drifts = texture(cdsnow, p.zx / 41.).rgb; white *= mix(1., .55 + drift.r * .9, exp(-away / 60.)); white = mix(white, vec3(.46, .56, .62), ice);
    vec3 roll = vec3(drifts.g - .5, 0., drifts.b - .5) * .5 + vec3(drift.g - .5, 0., drift.b - .5) * .8 * exp(-away / 60.);

    s.baseColor = mix(rock, white, cover); s.roughness = mix(.82 - .25 * tone, mix(.75, .28, ice), cover); s.metallic = 0.; s.specular = mix(.7, .6, cover);
    float combed = smoothstep(.35, .75, noise2(p.xz / 330. + 12.)); roll += vec3(-.34, 0., .94) * ((noise2(along_ / 9. + 31.) - noise2(along_ / 9. + vec2(31., 31.4))) * .16 + (noise2(p.xz / 38.) - noise2(p.xz / 38. + vec2(.1, .35))) * .35) * combed * smoothstep(40., 400., away);
    s.normal = normalize(n + lean * (1. - cover) * vec3(1., 1., 1.) + roll * cover); s.occlusion = clamp(open, 0., 1.) * mix(clamp(tone * 1.7, .35, 1.), 1., max(cover, t * .5));
}
