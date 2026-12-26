// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// A strip of mulberry paper with a name on it. The UV runs over the paper from its lower left corner. Red in the vertex is ink, green the vermilion of the seal.
//   instance: x how far it has burned, y how bright the name glows
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv * vec2(.075, .23); float ink = step(.5, i.color.r), seal = step(.5, i.color.g), fibre = 0.;
    // Long fibres lie across each other in the sheet.
    for (int k = 0; k < 3; k++) { float a = float(k) * 1.1 + .4; vec2 q = mat2(cos(a), -sin(a), sin(a), cos(a)) * p; fibre += smoothstep(.80, .95, soften(vec2(q.x * 90. + 9. * float(k), q.y * 2400.))) * .33; }
    float thick = cloud(p * 160.); vec3 color = vec3(.66, .59, .44) * mix(.86, 1.06, thick) + .10 * fibre;
    // Handled for years: the corners are brown, and it was folded once.
    vec2 rim = min(i.uv, 1. - i.uv) * vec2(.075, .23); color *= mix(.72, 1., smoothstep(0., .012, min(rim.x, rim.y) + .006 * soften(p * 300.))); color *= 1. - .22 * smoothstep(.0012, 0., abs(p.y - .108));
    // The brush was dry at the end of a stroke.
    float dry = smoothstep(.66, .90, soften(vec2(p.x * 1900., p.y * 170.))); color = mix(color, mix(vec3(.010, .009, .010), color * .5, dry * .55), ink); color = mix(color, vec3(.42, .035, .018) * mix(.7, 1.1, thick), seal);
    float glow = clamp(i.instance.y, 0., 4.); s.emissive = glow * mix(vec3(.05, .012, .002), vec3(2.6, .85, .16) * (1. - .5 * dry), ink);
    // It burns from its lower edge. In front of the fire it turns black.
    float fire = i.instance.x * 1.45 - i.uv.y - .30 * cloud(p * 70.) - .06 * soften(p * 420.); if (i.instance.x > 0. && fire > .05) discard;
    if (i.instance.x > 0.) { color *= 1. - .96 * smoothstep(-.20, -.02, fire); s.emissive += vec3(5., 1.25, .16) * smoothstep(-.035, .03, fire); }
    s.baseColor = color; s.roughness = mix(.86, .55, ink); s.metallic = 0.; s.translucency = vec3(.30, .22, .12) * (1. - .8 * ink);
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
