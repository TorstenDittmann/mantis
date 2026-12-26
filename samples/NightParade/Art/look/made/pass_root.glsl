// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The roots of the hall below the white valley: the bark of an old cedar, but alive. Between its ribs it is thin and warm like skin, and light that falls on it goes a little way in.
//   color  R how much light reaches the place, G how much moss grows there, B 1 where it lies in the weather, alpha 1 on the root and 0 on the earth beside it
//   sap    how bright the sap is, for the whole hall; it runs deep in the cracks
//   flesh  how much of the skin one sees
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20)); return mat3(t * size, d * size, n);
}
// The earth between them, laid on from three sides, and grass on it where it lies outside.
void earth(vec3 p, vec3 n, float near, float wild, float grown, out vec3 color, out vec3 normal, out float rough, out float high) {
    vec3 w = abs(n); w *= w; w *= w; w /= w.x + w.y + w.z; vec4 c = vec4(0.), d = vec4(0.); vec3 bend = vec3(0.); vec2 q, k; vec4 a, b; float r = 1. / 2.4;
    if (w.x > .02) { q = vec2(p.z, -p.y) * r; a = softly(loamcolor, q); b = softly(loamfacts, q); c += a * w.x; d += b * w.x; k = b.xy * 2. - 1.; bend += w.x * vec3(0., k.y, k.x); }
    if (w.y > .02) { q = p.xz * r + .13 * cloud(p.xz * .5); a = softly(loamcolor, q); b = softly(loamfacts, q); c += a * w.y; d += b * w.y; k = b.xy * 2. - 1.; bend += w.y * vec3(k.x, 0., -k.y); }
    if (w.z > .02) { q = vec2(p.x, -p.y) * r; a = softly(loamcolor, q); b = softly(loamfacts, q); c += a * w.z; d += b * w.z; k = b.xy * 2. - 1.; bend += w.z * vec3(k.x, k.y, 0.); }
    float wide = cloud(p.xz * .55 + p.y * .7), blade = soften(p.xz * vec2(46., 41.) + p.y * 30.); color = c.rgb / max(w.x + w.y + w.z, .001) * mix(vec3(.66, .47, .37), vec3(.74, .72, .70), wild) * mix(.72, 1.24, wide); high = c.a; rough = mix(d.b, .92, .5); vec3 green = mix(vec3(.150, .172, .078), vec3(.310, .335, .170), .55 * blade + .45 * wide); green = mix(green, vec3(.300, .262, .140) * mix(.7, 1.2, blade), .75 * smoothstep(.48, .74, cloud(p.xz * .21 + 9.)));
    float grass = wild * smoothstep(.40, .62, grown * smoothstep(.35, .85, n.y) + .80 * (wide - .5) + .30 * (blade - .5)); color = mix(color, green, grass); normal = normalize(n + bend * mix(.5, 1., near) * (1. - .7 * grass) + grass * .22 * vec3(blade - .5, 0., soften(p.zx * 44.) - .5));
}
void detailed(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); vec2 at = i.uv + .05 * vec2(soften(i.uv * vec2(2., 3.)), 0.); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); vec4 c = textureGrad(picture, at, ux, uy), d = textureGrad(facts, at, ux, uy); mat3 to = frame(n, dFdx(p), dFdy(p), ux, uy);
    vec2 slope = d.xy * 2. - 1.; vec3 tilt = to[0] * slope.x - to[1] * slope.y; float away = distance(p, cameraPosition()), near = 1. - smoothstep(1.2, 5., away), ply = .5, open = smoothstep(.25, .75, d.a);
    if (near > 0.) { vec2 fibre = vec2(at.x * 5.3 + at.y * .31, at.y * 2.3); vec4 e = textureLod(facts, fibre, log2(max(away, .3)) * 1.1 + .4); vec2 thin = e.xy * 2. - 1.; tilt += near * open * .7 * (to[0] * thin.x - to[1] * thin.y); ply = mix(.5, textureLod(picture, fibre, log2(max(away, .3)) * 1.1 + .4).a, near * open); }
    float wide = cloud(vec2(i.uv.x * 1.7, i.uv.y * .8)), calm = mix(.45, 1., smoothstep(.6, 3., away)), wild = i.color.b; vec3 color = mix(c.rgb, textureLod(picture, at, 5.).rgb, .8 * (1. - calm)) * mix(.75, 1.25, ply) * mix(.70, 1.30, wide);
    // Alive: where a rib has burst one sees what is below it.
    float rib = smoothstep(.62, .20, c.a + .55 * (wide - .5)), skin = flesh.x * (1. - wild) * (.35 + .65 * rib); color = mix(color, vec3(.36, .150, .085) * mix(.7, 1.25, cloud(at * vec2(9., 2.6))), skin * .72);
    // Dead: the sun has bleached the ridges, and moss lies in the shade.
    float worn = wild * smoothstep(.40, .85, open * .6 + .5 * cloud(vec2(at.x * 5., at.y * .5))); color = mix(color, vec3(dot(color, vec3(.4, .5, .3))) * vec3(1.25, 1.20, 1.10), .60 * worn);
    float grown = smoothstep(.46, .66, i.color.g * (.55 + .55 * n.y) + .55 * (cloud(p.xz * 1.9 + p.y * 1.3) - .5) + .30 * (.5 - c.a)); color = mix(color, mix(vec3(.045, .066, .017), vec3(.115, .140, .038), cloud(p.xz * 23. + p.y * 17.)), grown * .9);
    float light = mix(1., d.a, .35 + .55 * calm) * i.color.r; color *= mix(vec3(1.10, .80, .62), vec3(1.), wild) * mix(.75, 1., smoothstep(.45, 2.2, away)); vec3 upon = normalize(n + tilt * (1. - .6 * grown) * mix(.45, 1.0, smoothstep(.7, 4., away))); float rough = mix(mix(d.b, .42, skin * .8), .95, grown);
    // Earth lies against the root, first in its furrows.
    float root = i.color.a; if (root < .999) { vec3 ground, turned; float dull, high; earth(p, n, near, wild, i.color.g, ground, turned, dull, high); root = smoothstep(.36, .64, root + (c.a - high) * .45 * root * (1. - root) * 4.); color = mix(ground, color, root); upon = normalize(mix(turned, upon, root)); rough = mix(dull, rough, root); light = mix(i.color.r, light, root); skin *= root; }
    // The sap. It runs in a few strands, and one sees it only where the bark has opened: narrow and hot in the depth, and a little red round it.
    float run = i.uv.x + .55 * (soften(vec2(i.uv.y * .8, 3.)) - .5) + .22 * (soften(vec2(i.uv.y * 2.7, 8.)) - .5), off = abs(fract(run) - .5), strand = exp(-off * off * 170.), gate = smoothstep(.40, .66, soften(p.xz * .42 + p.y * .37 + floor(run) * 5.3) + .35 * (soften(vec2(i.uv.y * 1.9, floor(run) * 7.)) - .5));
    float crack = smoothstep(.50, .12, c.a + .25 * (ply - .5)), toward = exp(-distance(p, vec3(-1194., p.y, 705.)) / 7.5), hot = strand * gate * crack * (.18 + 1.1 * toward) * i.color.a * (1. - wild) * step(i.color.g, .25);
    s.emissive = (vec3(1.05, .34, .070) * hot + vec3(1.3, .80, .34) * hot * hot * hot + vec3(.30, .070, .014) * strand * gate * (.10 + toward) * .22 * i.color.a * (1. - wild) * step(i.color.g, .25)) * sap.x * 1.5;
    s.baseColor = color; s.roughness = rough; s.metallic = 0.; s.occlusion *= light; s.normal = upon; s.specular = mix(.4, mix(.6, .3, grown), root); s.alpha = 1.; s.translucency = vec3(.15, .052, .024) * skin; s.scatter = vec3(.10, .030, .014) * skin;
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
