// Painted glass between its leads, seen from inside. The base color map holds what the panes let through, and its alpha the panes that are gone.
//   outer     rgb of the light behind the window, w scales it
//   panelight  y how much of a flash of lightning there is
//   shaft  direction to the moon or the sun, w how much brighter the glass is in front of it
void surface(inout Surface s, SurfaceInput i) {
    vec3 through = s.baseColor; float glass = smoothstep(.006, .02, max(through.r, max(through.g, through.b)));
    // Hand-blown panes are uneven, so what stands behind them wavers.
    vec2 p = i.uv * vec2(11., 37.); float wave = sin(p.x * 3.1 + sin(p.y * 2.3)) * sin(p.y * 2.7 + sin(p.x * 1.9));
    // In the morning the sky turns pale, and the sun sets fire to the panes that it shines on.
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 to = normalize(mix(shaft.xyz, beam.xyz, step(i.position.z, -47.))); float up = beam.w * step(i.position.z, -47.), ahead = max(dot(-i.view, to), 0.), struck = max(dot(-n, to), 0.);
    vec3 sky = mix(outer.rgb * outer.w, vec3(.95, .90, .98), smoothstep(0., .7, up)), sun = vec3(4.6, 2.35, 1.0) * smoothstep(.02, .45, up);
    vec3 behind = sky * (1. + .22 * wave + shaft.w * (.35 * pow(ahead, 6.) + pow(ahead, 90.))) + sun * (struck * (.65 + .2 * wave) + .8 * pow(ahead, 8.) * struck);
    // Lightning stands white behind them.
    behind += vec3(2.4, 2.8, 3.8) * panelight.y;
    s.emissive = through * behind * glass; s.baseColor = mix(vec3(.022, .023, .026), through * .05 + .006, glass); s.metallic = 0.; s.roughness = mix(.62, .10 + .05 * wave * wave, glass); s.alpha = 1.;
    vec3 side = normalize(cross(vec3(0., 1., 0.), n)); s.normal = normalize(n + glass * .035 * (side * cos(p.x * 3.1 + sin(p.y * 2.3)) + vec3(0., 1., 0.) * cos(p.y * 2.7 + sin(p.x * 1.9))));
}
