// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of the Nozuchi under its hair, and the inside of its mouth. UV: along and around. Vertex color x: 0 skin, .5 mouth, 1 tooth. y: how deep, or how far from the root. z: where hair grows.
//   instance: x how far it is open, y how wet it is, z blood
void detailed(inout Surface s, SurfaceInput i) {
    float kind = i.color.x, deep = i.color.y; vec2 p = i.uv; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 c; float rough, shade = 1.; s.emissive = vec3(0.); s.metallic = 0.;
    float big = soften(p * vec2(9., 5.)), fine = soften(p * vec2(90., 60.));
    if (kind < .25) {
        // Skin like an old root: grey brown, in folds, with mud in them.
        float fold = soften(p * vec2(44., 9.) + 3.); c = mix(vec3(.050, .040, .030), vec3(.125, .100, .074), fold * .6 + big * .4); c = mix(c, vec3(.045, .055, .020), smoothstep(.55, .8, big) * .5); c *= .75 + .4 * fine; rough = mix(.62, .30, i.instance.y); shade = .55 + .45 * smoothstep(.2, .6, fold);
        c = mix(c, vec3(.030, .024, .020) * (.7 + .8 * fine), i.color.z); rough = mix(rough, .34, i.color.z);
    } else if (kind < .75) {
        // Pale plates run from the lip into the dark, as under a mushroom. Between them it is damp and grey.
        float bent = soften(p * vec2(23., 5.)) - .5, plate = abs(sin(p.x * 3.14159 * 74. + 3.4 * bent + p.y * 4.)), between = abs(sin(p.x * 3.14159 * 148. + 5. * bent + 1.)) * smoothstep(.42, .30, p.y + .16 * bent), edge = max(smoothstep(.45, 1., plate), .6 * smoothstep(.7, 1., between)); c = mix(vec3(.060, .046, .036), vec3(.200, .158, .108), edge * (.35 + .65 * big)); c = mix(c, vec3(.105, .075, .055), smoothstep(.0, .35, deep) * .55); c *= .8 + .4 * fine;
        c *= mix(1., .015, smoothstep(.30, .85, deep)); rough = mix(.24, .55, edge); shade = (1. - .9 * smoothstep(.2, .8, deep)) * mix(.45, 1., edge);
    } else {
        c = mix(vec3(.12, .08, .045), vec3(.50, .43, .30), smoothstep(0., .5, deep)) * (.8 + .3 * fine); rough = .28;
    }
    c = mix(c, vec3(.09, .006, .004), i.instance.z * smoothstep(.45, .7, big) * .8); s.baseColor = c; s.roughness = rough; s.normal = n; s.alpha = 1.; s.occlusion = clamp(shade, 0., 1.); s.snow = 0.;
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
