// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The giant salamander from under the bell. Vertex color: x how rough with warts a place is, or how far to the tip, y how open to the light, z how pale, w what it is: 1 skin, 2 the inside of the mouth, 3 teeth, 4 eyes, 5 rope.
//   instance: x height of the water over the bottom of the world, y how angry it is
float cloud(vec2 p) { return .52 * soften(p) + .27 * soften(p * 2.1 + 7.) + .13 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
float skin(vec2 p) { vec2 q = p * 34. + .8 * vec2(soften(p * 9.), soften(p * 9. + 5.)); return .55 * soften(q) + .30 * soften(q * 2.7 + 3.) + .15 * soften(q * 6.1 + 9.); }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w + .5), open = clamp(i.color.y, 0., 1.), pale = clamp(i.color.z, 0., 1.); vec2 uv = i.uv; float pixel = length(dFdx(uv)) + length(dFdy(uv)), near = 1. - smoothstep(.006, .030, pixel), close = 1. - smoothstep(.0015, .006, pixel);
    vec3 n = normalize(i.normal); float big = cloud(uv * 1.3), mid = cloud(uv * 5.5 + 3.), fine = soften(uv * 160.); vec3 c; float rough = .3; vec2 slope = vec2(0.); s.translucency = vec3(0.);
    if (kind < 1.5) {
        // Brown as the bottom of a river, with black clouds in it. Below it is pale as something that never saw the sun.
        vec2 run = uv + .10 * vec2(cloud(uv * 3.1), cloud(uv * 3.1 + 40.)); float black = .62 * smoothstep(.36, .72, .60 * cloud(run * 4.3 + 3.) + .40 * cloud(run * 11.)) + .38 * smoothstep(.46, .64, cloud(run * 8. + 17.)), rust = smoothstep(.45, .75, cloud(uv * 2.6 + 13.)); c = mix(vec3(.150, .098, .062), vec3(.235, .150, .085), rust); c = mix(c, vec3(.080, .074, .048), smoothstep(.5, .8, big)); c = mix(c, vec3(.030, .025, .020), black * .80); c *= .46;
        vec3 under = mix(vec3(.34, .27, .215), vec3(.47, .36, .29), mid); under = mix(under, vec3(.17, .12, .10), .45 * black); c = mix(c, under * .34, pale); float a = skin(uv), e = .006; slope = vec2(skin(uv + vec2(e, 0.)) - skin(uv - vec2(e, 0.)), skin(uv + vec2(0., e)) - skin(uv - vec2(0., e))) * (.45 + .6 * i.color.x) * near; c *= mix(1., .62 + .72 * a, near);
        // Slime over everything, thicker in the furrows, and here and there it has dried dull.
        float slime = smoothstep(.22, .55, cloud(uv * vec2(3.1, 1.6) + vec2(21., i.time * .035))); slope += slime * .30 * vec2(soften(uv * 15. + i.time * .13) - .5, soften(uv * 15. + 30. - i.time * .11) - .5); rough = mix(.36, .11, slime) + .16 * (1. - open) * 0.; rough = mix(rough, rough + .14 * (a - .4), near); s.specular = .75; s.translucency = mix(vec3(.045, .016, .008), vec3(.20, .075, .050), pale);
    } else if (kind < 2.5) {
        // The roof of its mouth and the tongue: pale rose, with veins, wet.
        float vein = smoothstep(.035, .0, abs(cloud(uv * 6.) - .5)); c = mix(vec3(.16, .050, .045), vec3(.22, .080, .066), mid); c = mix(c, vec3(.46, .33, .27), smoothstep(.35, .8, i.color.x)); c = mix(c, vec3(.24, .075, .085), vein * .6); c *= mix(.06, 1., open); float e = .01; slope = vec2(cloud(uv * 11. + vec2(e, 0.)) - cloud(uv * 11.), cloud(uv * 11. + vec2(0., e)) - cloud(uv * 11.)) * 18. * near; rough = .15; s.specular = .6; s.translucency = vec3(.28, .085, .070);
    } else if (kind < 3.5) { c = mix(vec3(.40, .33, .22), vec3(.62, .57, .46), i.color.x); rough = .28; }
    else if (kind < 4.5) { c = mix(vec3(.34, .37, .34), vec3(.20, .23, .22), smoothstep(.4, .8, soften(uv * 30.))); rough = .06; s.specular = .7; }
    else { float strand = soften(vec2(uv.x * 90., uv.y * 9.)); c = mix(vec3(.050, .040, .024), vec3(.205, .165, .095), strand); c = mix(c, vec3(.045, .075, .025), .65 * smoothstep(.5, .7, cloud(uv * 3.))); slope = vec2(strand - .5, 0.) * 1.4 * near; rough = .7; }
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y) * .8); s.baseColor = c * mix(vec3(.45, .38, .34), vec3(1.), smoothstep(0., .8, open)); s.roughness = clamp(rough + .05 * (fine - .5) * close, .06, 1.); s.metallic = 0.; s.occlusion = mix(.3, 1., open); s.snow = 0.; s.alpha = 1.;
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
