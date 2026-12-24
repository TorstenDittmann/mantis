// The young earth as they carved it: rings of waves around the pole that one falls to, raw land with red edges, and a rim that catches the first light.
//   alive  x how much of the paint has come back
//+ stonework.glsl
void surface(inout Surface s, SurfaceInput i) {
    // The closer one comes, the finer it is cut.
    vec3 n = normalize(i.normal); vec2 p = i.uv; float far = length(p), zoom = exp2(floor(clamp(log2(.05 / max(max(length(dFdx(p)), length(dFdy(p))) * 46., 1e-6)), 0., 5.))), a = atan(p.y, p.x); float land = noise2(p * 2.1 + 5.) * .6 + noise2(p * 5.3 + 1.) * .28 + noise2(p * 13.) * .12 - .30 * smoothstep(.22, .02, far), shore = land - .60; float is = smoothstep(-.004, .004, shore), edge = smoothstep(.012, .003, abs(shore) * sqrt(zoom));
    Work w = stonework(p * 9. * zoom, .4 + .4 * is, 1. - .6 * edge, 1.); float rows = far * 46. * zoom + 1.6 * noise2(p * 3. * zoom) - 7. * smoothstep(.16, 0., -shore) * (1. - is), w1 = fract(rows), seen = 1. - smoothstep(.25, .8, fwidth(rows)), cut = mix(.35, smoothstep(.72, .95, w1), seen) * (1. - is); vec2 out2 = far > .001 ? p / far : vec2(0.);
    w.slope += out2 * (w1 < .8 ? -.35 : 1.3) * (1. - is) * seen; w.tone *= mix(1. - .5 * cut, 1.35, is); painted(w, GREEN * .8, alive.x * (1. - is) * .85, p * 9. * zoom, .45); painted(w, OCHRE, alive.x * is * .75, p * 9. * zoom, .55); painted(w, RED, alive.x * edge, p * 9. * zoom, .3);
    float strokes = smoothstep(.55, .9, sin(a * 60. + 9. * noise2(p * 7.))) * is; w.tone *= 1. - .4 * strokes; vec3 x = normalize(cross(n, vec3(.31, .12, .94))), y = cross(n, x);
    s.normal = normalize(n - x * w.slope.x * .8 - y * w.slope.y * .8); s.baseColor = w.tone; s.roughness = mix(.8, .35, w.sheen); s.occlusion = 1. - .5 * edge; s.emissive = vec3(1., .52, .18) * .05 * pow(1. - max(dot(n, i.view), 0.), 3.);
}
