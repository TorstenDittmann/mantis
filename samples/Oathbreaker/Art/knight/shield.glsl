// The painted board of a shield. The vertex color carries the point on the unposed suit in metres, UV the light that reaches it.
//   frame   x and y of the picture's upper middle, then its width and height in metres
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float open = clamp(i.uv.x, 0., 1.); vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec2 metre = vec2(p.x - frame.x, frame.y - p.y); vec2 at = vec2(metre.x / frame.z + .5, metre.y / frame.w);
    vec4 color = texture(paint, at), cut = texture(relief, at);
    // The back is rough hide over the boards. The front looks along +Z of the unposed suit.
    vec3 bx = dFdx(p), by = dFdy(p), wx = dFdx(i.position), wy = dFdy(i.position); float front = step(.0, cross(bx, by).z * dot(cross(wx, wy), n));
    float hide = noise2(p.xy * 260.) * .5 + noise2(p.xy * 41.) * .5;
    vec3 tint = pow(color.rgb, vec3(2.2)); float grime = clamp(1.2 - open * 1.25 + .5 * (noise2(p.xy * 23.) - .5), 0., 1.);
    s.baseColor = mix(vec3(.052, .031, .020) * (.55 + .9 * hide), mix(tint, tint * vec3(.24, .21, .19), grime * .8), front); s.alpha = 1.;
    s.metallic = front * cut.b * (1. - .4 * grime); s.roughness = mix(.78, clamp(color.a + .15 * grime, .2, .95), front); s.occlusion = open;
    vec2 slope = mix(vec2(noise2(p.xy * 260. + vec2(.35, 0.)) - noise2(p.xy * 260.), noise2(p.xy * 260. + vec2(0., .35)) - noise2(p.xy * 260.)) * .5, (cut.rg * 2. - 1.) * 1.1, front);
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1); vec2 mx = dFdx(metre), my = dFdy(metre);
    vec3 lift = (r1 * dot(slope, mx) + r2 * dot(slope, my)) * sign(det) / max(abs(det), 1e-14); lift *= min(1., 1.2 / max(length(lift), 1e-6)); s.normal = normalize(n - lift);
}
