// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The roots that she sends over the floor, and those that hold her in the wall: young bark, wet and brown, pale where it grows, with the sap close under it.
//   color    R how much light reaches the place, G how thin and pale it is, B 1 for the old wood of the hollow
//   instance x how bright the sap runs, y how far it has dried out, z where along the root this piece lies, w 1 at the tip
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
void detailed(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = i.position; vec2 uv = i.uv.yx + vec2(0., i.instance.z); // a tube counts its length first
     float dry = i.instance.y, tip = max(i.instance.w, i.color.g), away = distance(p, cameraPosition()), near = 1. - smoothstep(1.5, 7., away);
    float old = i.color.b; vec2 q = vec2(uv.x * mix(26., 19., old) + 1.6 * soften(uv * vec2(9., 6.)), uv.y * mix(2.6, 1.1, old)); float grain = cloud(q), fine = soften(vec2(uv.x * 120., uv.y * 11.)), ring = cloud(vec2(uv.y * 26., uv.x * 5. + 3.)), big = cloud(uv * vec2(3., 1.3));
    vec3 c = mix(vec3(.040, .022, .014), vec3(.215, .118, .068), smoothstep(.22, .75, grain)); c = mix(c, vec3(.30, .19, .115), .45 * smoothstep(.55, .78, ring)); c = mix(c, mix(vec3(.46, .36, .25), vec3(.60, .50, .37), ring), smoothstep(.15, .75, tip + .35 * (cloud(uv * vec2(14., 5.)) - .5))); c = mix(c, mix(vec3(.075, .034, .021), vec3(.335, .165, .098), smoothstep(.22, .74, grain)), old); c *= mix(.7, 1.25, big);
    // The bark opens in long cracks, and in them it runs. In the thin end one sees it through the skin.
    float crack = smoothstep(.31, .22, grain) * (1. - tip), runs = .55 + .45 * soften(vec2(uv.y * 2.3 - i.instance.z * .1, 4.)), hot = max(crack * runs, .05 * tip) * i.instance.x * (1. - dry);
    s.emissive = vec3(.80, .24, .045) * hot + vec3(.9, .50, .18) * hot * hot * hot * .7;
    c = mix(c, vec3(dot(c, vec3(.4, .45, .15))) * vec3(1.08, .98, .86) * 1.15, dry * .85);
    vec2 slope = vec2(soften(q + vec2(.35, 0.)) - soften(q - vec2(.35, 0.)), .5 * (soften(vec2(uv.y * 26. + .4, uv.x * 5.)) - soften(vec2(uv.y * 26. - .4, uv.x * 5.)))) * mix(.45, 1., near) + vec2(fine - .5, 0.) * .5 * near;
    vec3 a = dFdx(p), b = dFdy(p); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y) * .75); s.baseColor = c * mix(.45, 1., i.color.r); s.roughness = mix(mix(mix(.48, .72, grain), .22, tip), .92, dry); s.metallic = 0.; s.occlusion = mix(.35, 1., i.color.r) * mix(.6, 1., smoothstep(.2, .5, grain)); s.specular = .45; s.translucency = vec3(.15, .052, .024) * (.4 + .6 * max(tip, .7 * old)) * (1. - dry); s.snow = 0.; s.alpha = 1.;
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
