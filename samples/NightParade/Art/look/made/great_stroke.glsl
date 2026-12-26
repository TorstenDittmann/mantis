// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// A stroke that hangs in the air: ice as thin as paper, in the form of the way that the blade has gone. Vertex color: x how far along the stroke, y from the shoulder to the point.
//   instance: x how much of it has been struck, y how soon it lands (1 now, above 1 it lands), z how far it has melted, w a number of its own
float cloud(vec2 p) { return .52 * soften(p) + .27 * soften(p * 2.1 + 7.) + .13 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
vec2 cell(vec2 p) { return vec2(hash21(p + 1.7), hash21(p + 9.2)); }
// How far it is to the nearest crack between two plates.
float seam(vec2 p) {
    vec2 o = floor(p), f = p - o, near = vec2(0.); float best = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; float l = dot(d, d); if (l < best) { best = l; near = d; } }
    float far = 9.; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 k = vec2(x, y), d = k + cell(o + k) - f; if (dot(d - near, d - near) > 1e-4) far = min(far, dot(.5 * (d + near), normalize(d - near))); } return far;
}
void detailed(inout Surface s, SurfaceInput i) {
    float u = i.color.x, v = i.color.y, made = i.instance.x, soon = clamp(i.instance.y, 0., 1.), lands = clamp(i.instance.y - 1., 0., 1.), melt = i.instance.z; vec2 p = i.uv + i.instance.w * 31.; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    if (u > made + .001) discard;
    // Lines along the way of the blade, as it scraped the cold out of the air, and feathers of frost that grow back from its edge.
    float line = soften(vec2(p.x * 1.3, v * 90.)), fine = soften(vec2(p.x * 4., v * 330.)), feather = soften(vec2((p.x + v * .55) * 26., v * 5.)) * soften(vec2((p.x + v * .3) * 71., v * 11. + 4.)), big = cloud(p * 1.7), crack = max(smoothstep(.030, .0, seam(p * vec2(1.5, 1.1) + .16 * vec2(big, line))), .55 * smoothstep(.035, .0, seam(p * vec2(4.6, 3.1) + .2 * big)) * smoothstep(.45, .65, big));
    float edge = smoothstep(.90, .985, v), foot = smoothstep(.0, .22, v), ends = smoothstep(.0, .05, u) * smoothstep(1., .95, u), torn = smoothstep(.0, .34, v - .06 - .13 * soften(vec2(p.x * 5., 3.)) - .05 * soften(vec2(p.x * 23., 8.))); torn *= mix(.55 + .45 * line, 1., torn); float fresh = smoothstep(.035, .0, made - u) * step(made, .999), rim = pow(max(0., 1. - abs(dot(n, i.view))), 3.);
    float white = clamp(.14 + .34 * smoothstep(.45, .75, line) + .30 * feather * 2.2 * smoothstep(.15, .9, v) + .20 * big + .55 * edge + .45 * crack * (.3 + .7 * soon) + .35 * rim, 0., 1.);
    float gone = smoothstep(melt * 1.25 - .12, melt * 1.25, cloud(p * 3.1 + 9.) * .75 + .30 * v); if (melt > .001) white = mix(white * .55, white, 1. - melt);
    // Nothing that hangs in the air may hide who stands behind it: a bright edge, scratches, and between them only a breath. Close to the eye even less.
    float close = smoothstep(.7, 3.2, distance(cameraPosition(), i.position)); float a = (.035 + .20 * white * white + .10 * smoothstep(.62, .80, line) + .52 * edge + .30 * crack * (.25 + .75 * soon)) * mix(.45 + .35 * edge, 1., close) * mix(.0, 1., torn * foot) * mix(.35, 1., ends) * (melt > .001 ? gone : 1.) * mix(.30, 1., smoothstep(.02, .38, v)); if (a < .012) discard;
    s.baseColor = mix(vec3(.34, .46, .54), vec3(.78, .86, .90), white); s.roughness = mix(.06, .5, white); s.metallic = 0.; s.specular = .9; s.translucency = vec3(.35, .48, .56) * (1. - .5 * white);
    // Before it lands there is a light in the cracks, from the edge inwards.
    float wakes = smoothstep(1. - soon * 1.15, 1.05 - soon * .4, v + .15 * (big - .5)) * soon; s.emissive += vec3(.30, .62, .95) * ((.05 + .22 * white) * .22 + wakes * (.18 + 1.9 * crack + 1.3 * edge + .7 * fine * feather) * .55 + lands * 1.6 * white + fresh * 1.6 * (.2 + .8 * edge));
    s.normal = normalize(n + (vec3(line, feather, fine) - .5) * .35); s.alpha = clamp(a * (1. + .5 * lands) + (.10 * lands + .45 * fresh) * (.25 + .75 * edge), 0., .92); s.occlusion = 1.; s.snow = 0.;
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
