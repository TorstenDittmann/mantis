// Flood water: brown with soil, white where it breaks, and see-through where it is only a film.
// colour: foam, depth. uv: speed.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz, v = i.uv; float foam = i.color.r, depth = i.color.g, fast = length(v), away = distance(i.position, cameraPosition());
    // Down a steep front the patterns run with the height.
    p += vec2(.9, 1.2) * i.position.y * smoothstep(.95, .6, i.normal.y);
    // Two copies of every pattern take turns to ride along with the current, so that it never stretches out.
    float k = i.time * 2.2 + noise2(p * .7) * 1.0, a = fract(k), b = fract(k + .5), mixing = abs(a * 2. - 1.);
    vec2 pa = p - v * (a - .5) * .45 + floor(k) * 3.7, pb = p - v * (b - .5) * .45 + floor(k + .5) * 5.3 + 9.;
    vec4 wa = texture(grunge, pa * .23), wb = texture(grunge, pb * .23), fa = texture(grunge, pa * .9), fb = texture(grunge, pb * .9);
    vec4 wide = mix(wa, wb, mixing), fine = mix(fa, fb, mixing);
    float bubbles = mix(texture(grunge, pa * 3.7).g, texture(grunge, pb * 3.7).g, mixing) * smoothstep(45., 10., away) + .45 * smoothstep(10., 45., away);
    vec2 wave = vec2(0.); float amp = .5;
    for (int o = 0; o < 4; o++) {
        float f = 1.7 * pow(2.1, float(o)); if (o == 3 && away > 60.) break;
        vec2 da = vec2(noise2(pa * f) - noise2(pa * f + vec2(.35, 0.)), noise2(pa * f) - noise2(pa * f + vec2(0., .35)));
        vec2 db = vec2(noise2(pb * f) - noise2(pb * f + vec2(.35, 0.)), noise2(pb * f) - noise2(pb * f + vec2(0., .35)));
        wave += mix(da, db, mixing) * amp; amp *= .72;
    }
    float rough = clamp(.18 + fast * .10 + foam * .35, 0., 1.1);
    vec3 n = normalize(normalize(i.normal) + vec3(wave.x, 0., wave.y) * rough * 1.25);
    // Foam is lace: dense at the bore, then holes, then lines.
    float lace = wide.r * .40 + fine.r * .36 + bubbles * .24, cover = smoothstep(1.06 - foam * .62, 1.24 - foam * .50, lace + .22);
    vec3 mud = mix(vec3(.105, .083, .058), vec3(.060, .046, .031), clamp(depth * 1.6, 0., 1.));
    s.baseColor = mix(mud, vec3(.27, .245, .205) * mix(.45, 1.15, fine.g * .5 + bubbles * .5), cover);
    s.roughness = mix(.20, .75, cover); s.metallic = 0.; s.normal = n; s.occlusion = .75;
    float film = depth - (fine.a - .35) * .05;
    s.alpha = smoothstep(.004, .035, film) * mix(1. - exp(-depth * 26.), 1., cover * .9);
}
