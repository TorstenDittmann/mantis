// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of a snow monkey: a pink face that the hot water makes red, dark hands and feet, amber eyes. Vertex color: x how red, y how open to the light, z what it is, w how much hair grows over it.
//   instance.x: how wet it is     instance.y: how much its eyes give back
float cloudy(vec2 p) { mat2 r = mat2(.8, .6, -.6, .8); return .5 * soften(p) + .3 * soften(r * p * 2.03 + 3.1) + .2 * soften(r * r * p * 4.1 + 7.7); }
float creases(vec2 p) { return .55 * abs(soften(p * vec2(1., 2.6)) - .5) + .45 * abs(soften(p.yx * vec2(1.6, 2.9) + 7.3) - .5); }
// p is in millimetres.
float relief(float kind, vec2 p) { return kind > .5 ? 0. : .0006 * creases(p * .16) + .0004 * creases(p * .52) + .00012 * soften(p * 1.6); }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), wet = clamp(i.instance.x, 0., 1.); vec2 p = i.uv * 1000.; vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n;
    vec3 c; s.metallic = 0.; float rough = .55, open = clamp(i.color.y, 0., 1.); s.scatter = vec3(.42, .13, .08);
    if (kind > 1.5 && kind < 2.5) {
        // Amber nearly all over with a dark rim, a round pupil, and a white that one sees only when it looks aside
        vec2 e = i.color.xy * 2. - 1.; float r = i.color.w < 0. ? 1. : length(e), a = atan(e.y, e.x), ray = soften(vec2(a * 14., r * 5.)) * .6 + .4 * soften(vec2(a * 37., r * 11.));
        vec3 iris = mix(vec3(.34, .150, .035), vec3(.115, .040, .010), smoothstep(.26, .60, r)) * (.55 + .85 * ray); c = mix(iris, vec3(.018, .010, .007), smoothstep(.56, .66, r)); c = mix(c, vec3(.20, .135, .095), smoothstep(.76, .90, r));
        c = mix(vec3(.0025), c, smoothstep(.22, .27, r)); rough = .06; s.scatter = vec3(.05); s.specular = 1.; s.emissive += vec3(1., .45, .10) * i.instance.y * (1. - smoothstep(.40, .60, r)) * .4;
    } else {
        float red = clamp(i.color.x + .08 * wet * step(.3, i.color.x) + i.instance.z * step(.3, i.color.x), 0., 1.), cloud = cloudy(p * .045), under = clamp(i.color.w, 0., 1.);
        vec3 leather = mix(vec3(.060, .040, .034), vec3(.120, .084, .070), cloud), pale = mix(vec3(.42, .215, .165), vec3(.50, .270, .205), cloud), rose = mix(vec3(.37, .062, .045), vec3(.50, .120, .085), cloud);
        c = mix(leather, mix(pale, rose, smoothstep(.36, .74, red + .18 * (cloud - .5))), smoothstep(.18, .32, red));
        // Freckles of old frost, and small veins where the skin is thin
        c *= 1. - .22 * smoothstep(.66, .80, soften(p * .42)) * smoothstep(.3, .6, red); c = mix(c, vec3(.36, .040, .034), .28 * smoothstep(.05, .0, abs(soften(p * .20 + 3. * soften(p * .07)) - .5)) * smoothstep(.5, .9, red));
        c *= mix(vec3(.36, .20, .18), vec3(1.), smoothstep(0., .55, open)); c = mix(c, vec3(.150, .118, .086) * mix(.55, 1., open) * mix(1., .5, wet), smoothstep(.12, .85, under)); rough = mix(.46, .58, cloud) + .2 * under; c = mix(c, c * vec3(.82, .66, .64), wet * (1. - under)); rough = mix(rough, .22, wet * (1. - under) * (.6 + .4 * cloud));
        if (kind > .5) { c = vec3(.10, .05, .04); rough = .4; }
    }
    if (back) s.scatter = vec3(.05);
    s.snow = 0.; // It is warm.
    float height = relief(kind, p), near = clamp(1.5 - length(fwidth(p)) * .8, 0., 1.); vec3 dx = dFdx(i.position), dy = dFdy(i.position), r1 = cross(dy, n), r2 = cross(n, dx); float area = dot(dx, r1); vec3 slope = ((relief(kind, p + dFdx(p)) - height) * r1 + (relief(kind, p + dFdy(p)) - height) * r2) * sign(area);
    s.normal = normalize(abs(area) * n - near * slope); s.baseColor = c; s.roughness = clamp(rough + .06 * (1. - near), .05, 1.); s.occlusion = mix(.42, 1., open); s.alpha = 1.;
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
