// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Skin of a neck that has grown far too long. Vertex color: x the angle from the throat in turns, y metres along the piece, z how much of a tendon it is.
//   instance: x where the piece begins, in metres from the head, y how long the whole neck is, z how far it is stretched, w how cold it is, and above 1 how little blood is left in it
float cloud(vec2 p) { return .5 * soften(p) + .27 * soften(p * 2.1 + 7.) + .15 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
// Fine lines run round a neck, never quite to the end, and a few deep ones between them.
float lines(vec2 p, float far) {
    float bend = .022 * soften(vec2(p.x * 13., p.y * 9.)) + .004 * soften(p * 60.), y = p.y + bend, deep = 0.;
    for (int k = 0; k < 2; k++) { float often = k == 0 ? 15. : 90., row = y * often + float(k) * .37, id = floor(row), at = .5 + .5 * (hash21(vec2(id * 1.7, float(k) * 9.)) - .5), long_ = soften(vec2(p.x * 26. + id * 3.1, id * 5.3)); deep += (k == 0 ? .8 : .22) * smoothstep(k == 0 ? .045 : .11, 0., abs(fract(row) - at)) * smoothstep(.42, .70, long_); }
    return deep * far;
}
float high(vec2 p, float stretch, float cold, float ring) {
    float goose = soften(p * vec2(330., 330.)); goose = smoothstep(.62, .90, goose);
    return .55 * goose * cold - 1.5 * lines(p, 1. - .45 * stretch) + ring + .16 * soften(p * 900.) + .22 * soften(p * 210.);
}
void detailed(inout Surface s, SurfaceInput i) {
    float a = i.color.x * 6.2831853, along = i.instance.x + i.color.y, total = i.instance.y, stretch = i.instance.z, cold = min(1., i.instance.w), pale = clamp(i.instance.w - 1., 0., 1.); vec2 p = vec2(a * .05, along);
    float end = min(along, total - along), middle = smoothstep(.10, 1.2, end), pull = stretch * middle;
    float front = smoothstep(.55, .15, abs(a)), big = cloud(p * 16.), mid = cloud(p * 70. + 3.);
    // The windpipe shows its rings where the skin is drawn tight.
    float ring = front * pull * .75 * smoothstep(.15, .85, .5 + .5 * sin(along * 370. + 1.2 * soften(p * 40.)));
    vec3 c = tone.rgb * (.86 + .28 * big) * (.95 + .10 * mid);
    c = mix(c, c * vec3(1.02, .90, .86), front * .3); c = mix(c, tone.rgb * vec3(.93, 1.02, 1.10), .35 * pull); // drawn thin and cold it has less blood
    float vein = smoothstep(.045, .0, abs(soften(vec2(p.x * 24., p.y * 5.5) + 2.) - .5)) * (.35 + .55 * pull); c = mix(c, c * vec3(.50, .72, .86), vein * .9);
    c = mix(c, c * vec3(1.06, .74, .66), .55 * smoothstep(.52, .80, cloud(p * 9. + 11.)) * (1. - .6 * pull));
    vec2 cell = floor(p * 22.), f = fract(p * 22.); float mole = step(.965, hash21(cell)) * smoothstep(.055, .03, length(f - .3 - .4 * vec2(hash21(cell + 3.), hash21(cell + 8.)))); c = mix(c, vec3(.10, .045, .025), mole * .8);
    float deep = lines(p, 1. - .45 * stretch); c = mix(c, c * vec3(.74, .60, .56), .6 * clamp(1. - i.color.z, 0., 1.) * smoothstep(1.7, .7, abs(a)) * smoothstep(.0, .5, abs(a) - .2) * (.4 + .6 * pull)); c *= mix(vec3(1.), vec3(.80, .62, .55), clamp(deep, 0., 1.) * .55);
    vec3 n = normalize(i.normal), px = dFdx(i.position), py = dFdy(i.position); float size = max(length(px), length(py)), near = smoothstep(.0060, .0010, size), h = high(p, stretch, cold, ring) * near; vec3 r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1);
    vec3 g = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2) * .00085; s.normal = normalize(abs(det) * n - g);
    c *= mix(vec3(.46, .37, .33), vec3(.84, .75, .70), smoothstep(1.3, .0, along)); // the moon bleaches skin, and what is far from the face has not been washed and powdered
    c = mix(c, vec3(dot(c, vec3(.35, .5, .15))) * vec3(1.02, .98, .90) * 1.15 * (1. - .30 * vein), .78 * pale);
    c.b += .33 * max(0., c.g - c.b); // as folk_face
    s.baseColor = c; s.metallic = 0.; s.roughness = clamp(.62 + .10 * (mid - .5) - .08 * pull + .1 * clamp(deep, 0., 1.), .3, .8); s.alpha = 1.; s.occlusion = 1. - .35 * clamp(deep, 0., 1.);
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
