// Snow that the wind drives along the ground, walked through ray by ray. plot: middle and width of the picture of the land. span: its lowest point,
// its range, how much snow flies and the speed of the wind. waves: the strength of the gust 90 and 30 metres up the wind and down the wind.
float landAt(vec2 p) { vec2 q = textureLod(heights, (p - plot.xy) / plot.z + .5, 0.).rg; return span.x + (q.x * 65280. + q.y * 255.) / 65535. * span.y; }
float gustAt(vec2 p) { float a = dot(p - cameraPosition().xz, breeze.xy); return a < -30. ? mix(waves.x, waves.y, clamp((a + 90.) / 60., 0., 1.)) : a < 30. ? mix(waves.y, waves.z, (a + 30.) / 60.) : mix(waves.z, waves.w, clamp((a - 30.) / 60., 0., 1.)); }
float streamAt(vec3 p) {
    float up = p.y - landAt(p.xz), g = clamp(gustAt(p.xz), .2, 1.8), tall = mix(.10, .85, span.z * span.z) * g; if (up > tall * 6.) return 0.;
    vec2 q = p.xz - gale.xz; vec2 w = vec2(dot(q, breeze.xy), dot(q, vec2(-breeze.y, breeze.x)));
    // Long threads that wander, in waves that come and go, with torn tops.
    float slow = noise2(w * vec2(.045, .10)), thread = noise2(vec2(w.x * .22, w.y * 1.25 + slow * 5.)), fine = noise2(vec2(w.x * .85 + slow * 3., w.y * 3.6 + up * 2.));
    float d = smoothstep(.36, .92, slow * .42 + thread * .40 + fine * .26 + .16 * (g - 1.)); return d * exp(-max(up, 0.) / tall) * g * smoothstep(-.6, -.05, up);
}
void unlit(inout Unlit u, SurfaceInput i) {
    u.color = vec3(0.); u.alpha = 0.; vec3 from = cameraPosition(), way = -i.view; float end = min(sceneDistance(i.screen), 95.), high = span.x + span.y + 5.;
    float start = .5; if (from.y > high) { if (way.y > -1e-3) return; start = (high - from.y) / way.y; } else if (way.y > 1e-3) end = min(end, (high - from.y) / way.y); if (way.y > .35 || start >= end) return;
    const int N = 16; float jump = fract(52.9829189 * fract(dot(floor(i.screen * vec2(1920., 1080.)), vec2(.06711056, .00583715))) + fract(i.time * 7.77)), clear = 1.; float ratio = pow(end / start, 1. / float(N)), at = start;
    for (int k = 0; k < N; k++) { float next = at * ratio, l = next - at; vec3 p = from + way * (at + l * jump); clear *= exp(-streamAt(p) * span.z * .55 * l); at = next; }
    float toward = max(dot(way, sunward.xyz), 0.), haze = 1. - smoothstep(60., 95., end) * .6; u.alpha = (1. - clear) * .94;
    u.color = (skylight.rgb * .92 + sunshine.rgb * (.20 + .75 * pow(toward, 5.) + .8 * pow(toward, 24.))) * u.alpha;
}
