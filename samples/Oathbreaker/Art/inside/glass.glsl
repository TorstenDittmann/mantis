// Painted glass between its leads, seen from inside. The base color map holds what the panes let through, and its alpha the panes that are gone.
//   outer     rgb of the light behind the window, w scales it
//   shaft  direction to the moon or the sun, w how much brighter the glass is in front of it
void surface(inout Surface s, SurfaceInput i) {
    vec3 through = s.baseColor; float glass = smoothstep(.006, .02, max(through.r, max(through.g, through.b)));
    // Hand-blown panes are uneven, so what stands behind them wavers.
    vec2 p = i.uv * vec2(11., 37.); float wave = sin(p.x * 3.1 + sin(p.y * 2.3)) * sin(p.y * 2.7 + sin(p.x * 1.9));
    float ahead = max(dot(-i.view, normalize(shaft.xyz)), 0.); vec3 behind = outer.rgb * outer.w * (1. + .22 * wave + shaft.w * (.35 * pow(ahead, 6.) + pow(ahead, 90.)));
    s.emissive = through * behind * glass; s.baseColor = mix(vec3(.022, .023, .026), through * .05 + .006, glass); s.metallic = 0.; s.roughness = mix(.62, .10 + .05 * wave * wave, glass); s.alpha = 1.;
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 side = normalize(cross(vec3(0., 1., 0.), n)); s.normal = normalize(n + glass * .035 * (side * cos(p.x * 3.1 + sin(p.y * 2.3)) + vec3(0., 1., 0.) * cos(p.y * 2.7 + sin(p.x * 1.9))));
}
