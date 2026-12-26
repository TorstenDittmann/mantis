// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The coat of Satori, white as rime. The map cuts out the hairs and varies them. Vertex color: x how white (.1 to 1), y a number of the tuft, the part of z after the point how open to the light, w the way along the hair.
void detailed(inout Surface s, SurfaceInput i) {
    float one = clamp(s.baseColor.r / i.color.x, 0., 1.), along = clamp(i.color.w, 0., 1.), dice = i.color.y, tone = (i.color.x - .1) / .9, deep = fract(i.color.z) / .9;
    vec3 c = mix(mix(vec3(.060, .050, .042), vec3(.150, .125, .100), one), mix(vec3(.250, .232, .205), vec3(.450, .432, .400), one), tone);
    c *= mix(vec3(.42, .34, .28), vec3(1.05), smoothstep(.0, .65, along)); c *= (.78 + .36 * dice) * mix(.45, 1.08, deep);
    // Old ends turn yellow, some locks more than others.
    c *= mix(vec3(1.), vec3(.97, .84, .62), smoothstep(.55, 1., along) * (.15 + .85 * fract(dice * 7.3)));
    s.baseColor = c; s.roughness = mix(.46, .36, tone); s.metallic = 0.; s.specular = .7; s.occlusion = mix(.35, 1., smoothstep(0., .55, along)) * mix(.55, 1., deep);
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
