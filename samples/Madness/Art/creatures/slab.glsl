// Clear ice that somebody has stood on end. uv: metres on its face, color.x: 1 on the two faces, 0 on the narrow sides. extent: half as wide, how high.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float rag = .12 * noise2(p * 3.) + .05 * noise2(p * 13.), edge = min(min(extent.x - abs(p.x), extent.y - p.y), p.y + .25) - rag; float thick = 1. - smoothstep(0., .26 + .3 * noise2(p * 1.9 + 2.), edge), plain = i.color.x;
    // A few long cracks go down through it, bubbles stand in lines.
    float line = abs(p.x * .8 - 1.02 + .22 * p.y + .10 * (noise2(p * 2.3) - .5) * 2.), other = abs(p.x * .5 + .47 + .06 * p.y + .07 * (noise2(p * 4. + 9.) - .5) * 2.), crack = max(1. - smoothstep(.0, .012, line), .7 * (1. - smoothstep(0., .008, other))), veil = .30 * (1. - smoothstep(0., .22, line)) * noise2(p * vec2(9., 3.));
    vec2 cell = floor(p * vec2(26., 9.)), in_ = fract(p * vec2(26., 9.)) - .5; float bubble = step(.86, hash21(cell)) * (1. - smoothstep(.10, .24, length(in_ * vec2(1., 2.9)))); float frost = smoothstep(.52, .80, noise2(p * 1.7 + 4.) * .6 + noise2(p * 8.) * .3 + thick * .5) * (1. - smoothstep(.18, .60, edge));
    float much = clamp(max(max(thick, crack), max(veil, max(.45 * bubble, .75 * frost))), 0., 1.); much = mix(.62 + .3 * noise2(p * 7.), much, plain);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 bump = vec3(noise2(p * 5.) - .5, noise2(p * 5. + 7.) - .5, noise2(p * 5. + 3.) - .5); s.normal = normalize(n + bump * (.05 + .35 * much));
    float glance = pow(1. - clamp(dot(n, i.view), 0., 1.), 4.); s.baseColor = mix(vec3(.035, .085, .10), vec3(.66, .77, .81), smoothstep(.05, .75, much)); s.roughness = mix(.06, .55, much); s.metallic = 0.; s.occlusion = 1.; s.emissive = vec3(0.); s.alpha = clamp(.76 + .10 * noise2(p * vec2(1.1, 3.)) + .42 * much + .3 * glance, 0., 1.);
}
