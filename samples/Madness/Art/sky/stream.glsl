// Snow that the wind drives along the ground, walked through ray by ray. plot: middle and width of the picture of the land and how hard it snows. span: its lowest
// point, its range, how much snow flies and the steps along a ray, with the night as the part behind the point. waves: the strength of the gust 60 metres up the wind and 40
// metres down the wind, how far the front of a squall has passed the eye (negative while it comes) and how deep the squall is,
// with its direction behind the point, as a part of a turn.
float landAt(vec2 p) { vec2 q = textureLod(heights, (p - plot.xy) / plot.z + .5, 0.).rg; return span.x + (q.x * 65280. + q.y * 255.) / 65535. * span.y; }
// The front of a squall is a wall that rolls: round lumps with deep folds between them, higher and lower along its length, that lean over what lies before
// them. Before it the wind holds its breath. x: strength of the wind, y: how near its skin is, z: how much of the squall is here, w: how close to its crest.
float lumps(vec2 p) { float x = 2. * noise2(p) - 1.; return min(sqrt(x * x + .035) * 1.7 - .2, 1.); }
vec4 gustAt(vec2 p, float up) {
    vec2 r = p - cameraPosition().xz; float g = mix(waves.x, waves.y, clamp((dot(r, breeze.xy) + 60.) / 100., 0., 1.)); if (waves.w <= 0.) return vec4(clamp(g, .2, 1.8), 0., 0., 0.);
    float turn = (fract(waves.w) - .5) * 6.2831853; vec2 to = vec2(cos(turn), sin(turn)); float c = dot(p, vec2(-to.y, to.x)), far = smoothstep(2., 20., length(r)), rolls = waves.z * .045;
    float crest = 14. + 19. * noise2(vec2(c * .021, 3.)) + 5. * lumps(vec2(c * .085, rolls * .6)), high = up / crest;
    float bulge = (noise2(vec2(c * .022, rolls * .4)) - .5) * 12. + (lumps(vec2(c * .075, up * .10 + rolls)) - .5) * 9. + (lumps(vec2(c * .21 + 7., up * .27 + rolls * 2.2)) - .5) * 3.5 + 3. * sin(min(high, 1.) * 3.14) - 7. * high * high;
    float behind = waves.z - dot(r, to) + bulge * far, on = behind > 0. ? smoothstep(0., 7., behind) * (1. - smoothstep(0., 26., behind - floor(waves.w))) * mix(1., smoothstep(1.4, .55, high), far) : 0.;
    return vec4(clamp(behind > 0. ? mix(g, 1.8, on) : mix(g, min(g, .06), smoothstep(-60., -35., behind)), .05, 1.8), on * exp(-max(behind, 0.) / 5.) * smoothstep(3., 14., length(r)), on, smoothstep(.35, 1.05, high));
}
// How much of a layer that thins out upward lies between two heights above the ground.
float between(float a, float b, float tall) { float x = max(a, 0.) / tall, y = max(b, 0.) / tall, d = y - x; float e = exp(-min(x, y)); return abs(d) < .01 ? e : (exp(-x) - exp(-y)) / d; }
// Long threads that wander, in waves that come and go, with torn tops. Threads finer than a step can hold melt into their mean.
float threads(vec2 w, float g, float up, float far) {
    float slow = noise2(w * vec2(.045, .10)), thread = mix(noise2(vec2(w.x * .22, w.y * 1.25 + slow * 5.)), .5, smoothstep(25., 75., far)), fine = mix(noise2(vec2(w.x * .85 + slow * 3., w.y * 3.6 + up * 2.)), .5, smoothstep(8., 26., far));
    return smoothstep(.36, .92, slow * .42 + thread * .40 + fine * .26 + .16 * (g - 1.));
}
// Falling snow comes in curtains that walk past, leaning with the wind. About 1 in the mean. They are long, or the light would flicker when a storm drives them
// past, and the snow right before the eye is even.
float curtain(vec2 w, float up, float far) { float a = noise2(vec2(w.x - up * .8, w.y) * vec2(.034, .07)), b = noise2(vec2(w.x - up * 1.1, w.y + a * 9.) * vec2(.07, .14) + 40.), c = noise2(vec2(w.x - up * 1.4, w.y + b * 3.) * vec2(.24, .36)); return mix(1., .10 + 3.6 * smoothstep(.42, .76, a * .52 + b * .32 + c * .16), exp(-up / 30.) * smoothstep(1., 16., far)); }
// Snow that rushes past the eye in torn streaks. They lie on a pipe around the way of the wind, so they all fan out from the point where it comes from.
// far: how wide the pipe is. all: how far one sees here. From -.5 to .5.
float rush(vec3 way, float far, float all) {
    float ahead = dot(way.xz, breeze.xy); vec2 across = vec2(dot(way.xz, vec2(-breeze.y, breeze.x)), way.y + ahead * .04); float wide = max(length(across), 1e-3), turn = atan(across.x, across.y) * far, along = ahead / wide * far - dot(windborne.xz, breeze.xy);
    float slow = noise2(vec2(along * .055, turn * .30) + far), body = noise2(vec2(along * .10 + slow * 1.5, turn * .95 + slow * 1.2) + far * 3.1), hair = noise2(vec2(along * .22 + body, turn * 3.1 + slow * 2.) + far * 7.7);
    return (smoothstep(.18, .84, slow * .46 + body * .36 + hair * .18) - .5) * mix(.0, 1., smoothstep(.12, .85, wide)) * smoothstep(.6, 1.4, all * wide / far);
}
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 pixel = floor(i.screen / vec2(abs(dFdx(i.screen.x)), abs(dFdy(i.screen.y))));
    u.color = vec3(0.); u.alpha = 0.; float fog = plot.w; bool storm = fog > 0.; vec3 from = cameraPosition(), way = -i.view; float all = sceneDistance(i.screen), end = min(all, 95.), high = span.x + span.y + 5., start = storm ? .3 : .5;
    if (!storm) { if (from.y > high) { if (way.y > -1e-3) return; start = (high - from.y) / way.y; } else if (way.y > 1e-3) end = min(end, (high - from.y) / way.y); if (way.y > .35 || start >= end) return; }
    // Most of the drift hugs the ground, so the steps go to the end of a ray that meets it.
    float low = mix(.10, .85, span.z * span.z); if (!storm && way.y < -.004 && end < 94.) start = max(start, end - low * 7. / -way.y);
    int N = int(span.w); float night = fract(span.w); float jump = fract(52.9829189 * fract(dot(pixel, vec2(.06711056, .00583715))) + fract(i.time * 7.77)), clear = 1.; float mild = max(start, end * .04), ratio = pow(end / mild, 1. / float(N)), at = start;
    float toward = max(dot(way, sunward.xyz), 0.), gold = .20 + .75 * pow(toward, 5.) + .8 * pow(toward, 24.), sun = 1., before = from.y + way.y * at - landAt(from.xz + way.xz * at); vec3 light = vec3(0.), sky = skylight.rgb * (storm ? mix(1.02, .66, smoothstep(-.05, .8, way.y)) : mix(.80, 1.02, smoothstep(-.2, .7, way.y)));
    // Three sheets of it, near and far, each before the light of the next. What stands close hides the farther ones.
    if (storm) { float hard = smoothstep(.02, .12, fog) * (.14 + .46 * smoothstep(.3, 1.7, breeze.w)); sky *= max(1. + hard * (.42 * rush(way, 4., all) + .55 * rush(way, 11., all) + .62 * rush(way, 28., all)), .2); }
    for (int k = 0; k < N; k++) {
        float next = max(at, mild) * ratio, l = next - at, here = at + l * jump; vec3 p = from + way * here, q = from + way * next; float after = q.y - landAt(q.xz), up = max(mix(before, after, jump), 0.);
        vec4 blown = gustAt(p.xz, up); float g = blown.x, tall = low * g; vec2 r = p.xz - windborne.xz, w = vec2(dot(r, breeze.xy), dot(r, vec2(-breeze.y, breeze.x)));
        float near = between(before, after, tall), thick = near < .004 ? 0. : threads(w, g, up, here) * near * g * span.z * .55, veil = storm ? mix(curtain(w, up, here), 1.15, blown.z) : 0.;
        if (k % 5 == 1 || k < 2) sun = cascadedVisibility(p, vec3(0.), vec3(0.), vec3(0.));
        // A thick curtain keeps the light from its own heart.
        float falling = fog * veil * (.15 * smoothstep(0., .3, g) + .80 * g * g) * (1. + 3. * blown.y * smoothstep(1., .2, up / (9. + 9. * noise2(w * .11)))), lost = 1. - exp(-(thick + falling) * l); vec3 lit = storm ? sky * mix(1.28, .52, clamp(veil * .32, 0., 1.)) : skylight.rgb * .92;
        // By day such a wall shines. At night it swallows what light there is, and only its crest and the snow it tears up at its foot keep some of it.
        lit *= mix(1. + 1.1 * blown.y * exp(-up / 12.), mix(1., .16 + blown.y * (.35 * blown.w * blown.w + .4 * exp(-up / 1.5)), min(blown.z * 40., 1.)), min(night * 1.6, 1.));
        light += clear * lost * (lit + sunshine.rgb * gold * sun); clear *= 1. - lost; at = next; before = after;
    }
    if (storm && all > end) { float lost = 1. - exp(-fog * min(all - end, 4000.)); light += clear * lost * (sky + sunshine.rgb * gold); clear *= 1. - lost; }
    float most = storm ? 1. : .94; u.alpha = (1. - clear) * most; u.color = light * most;
}
