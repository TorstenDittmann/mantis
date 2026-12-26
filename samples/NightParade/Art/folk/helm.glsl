// Hair as a few large locks, see Bold.cs. Red is a number for the lock, green how open a place is, blue how far it is from the root. Along the first coordinate the lock runs.
void surface(inout Surface s, SurfaceInput i) {
    float one = i.color.r, open = i.color.g, from = i.color.b;
    vec3 c = tone.rgb * mix(1.5, 3.1, fract(one * 7.7)) + vec3(.004, .004, .007);
    // Some locks have gone grey, and none of them all the way.
    float old = clamp(grey.w * 1.1 + .55 * (fract(one * 13.1) - .5), 0., 1.) * mix(mix(.55, 1., grey.w), 1., from);
    c = mix(c, grey.rgb * mix(.70, 1.15, fract(one * 5.3)), old);
    // The back of a lock takes the light in one broad band, and what lies between two of them is dark.
    float sheen = smoothstep(.55, .95, i.normal.y * .5 + .5) * smoothstep(.45, .9, open);
    c = mix(c * mix(vec3(.34, .32, .40), vec3(.56, .57, .68), old), c, smoothstep(.12, .72, open)); c += sheen * mix(vec3(.030, .034, .046), grey.rgb * .10, old);
    s.baseColor = c; s.roughness = mix(.58, .85, old); s.occlusion = mix(.25, 1., open); s.metallic = 0.; s.specular = .6;
}
