// Mist on the floors of the deep, walked through ray by ray. still: how thick it lies in R, the height of the floor in G and B, floor or wall in A.
// body: how thick, how tall, the lowest floor, the width of the picture. lampat: the torch of the hero and whether it burns. lampway: where it points, and the time. friend: another lamp, one if it burns, plus twice the steps along a ray.
float stillAt(vec3 p, out float up) {
    vec4 t = textureLod(still, p.xz / body.w, 0.); up = p.y - (body.z + (t.g * 65280. + t.b * 255.) / 65535. * 40.); if (t.a < .02 || up < -.4) return 0.;
    float thick = t.r * 2.008, tall = body.y * (.55 + .45 * thick), time = lampway.w; if (up > tall * 2.4) return 0.;
    // Slow banks, with threads that turn over at the top.
    vec2 q = p.xz * .42 + vec2(time * .035, time * .05); float slow = noise2(q), roll = noise2(q * 2.6 + slow * 2.2 + vec2(up * .9, -time * .11)), wisp = noise2(q * 7.3 + roll * 2.6 + vec2(-time * .16, up * 2.6));
    float x = max(up, 0.) / tall, bank = slow * .40 + roll * .34 + wisp * .26; return thick * t.a * 1.35 * smoothstep(x * .60 + .24, x * .60 + .56, bank) * exp(-x * .9);
}
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 pixel = floor(i.screen / vec2(abs(dFdx(i.screen.x)), abs(dFdy(i.screen.y)))); vec3 from = cameraPosition(), way = -i.view; float end = min(sceneDistance(i.screen), body.w * .47); u.color = vec3(0.); u.alpha = 0.; if (way.y > .45) return;
    int N = int(friend.w * .5); float jump = fract(52.9829189 * fract(dot(pixel, vec2(.06711056, .00583715))) + fract(i.time * 7.77)), clear = 1., at = .25; vec3 light = vec3(0.); float ratio = pow(max(end, .5) / .4, 1. / float(N));
    vec3 warm = vec3(1., .80, .56);
    for (int k = 0; k < N; k++) {
        float next = max(at, .4) * ratio, l = next - at; vec3 p = from + way * (at + l * jump); at = next; float up, d = stillAt(p, up) * (1. - smoothstep(.72, 1., length(p.xz - from.xz) / (body.w * .47))); if (d <= .001) continue;
        // Right beside the lamp the beam is thinner than a step. It starts softly there, or single pixels that hit it would stand out as dots.
        vec3 to = p - lampat.xyz; float far2 = max(dot(to, to), .5), far = sqrt(far2), aim = dot(to, lampway.xyz) / far;
        float beam = lampat.w * (520. * smoothstep(.943, 1., aim) + 60. * smoothstep(.58, 1., aim)) * smoothstep(.3, 1.6, far) / (far2 + .6);
        vec3 there = p - friend.xyz; beam += mod(friend.w, 2.) * 26. / max(dot(there, there), .4);
        // What lies deep in the mist gets less of the light.
        vec3 lit = warm * beam * .055 * mix(.45, 1., smoothstep(-.1, 1., up / body.y)) + skylight.rgb * .25 + vec3(.0009, .0012, .0012);
        float lost = 1. - exp(-d * body.x * l); light += clear * lost * lit; clear *= 1. - lost;
    }
    u.color = light; u.alpha = 1. - clear;
}
