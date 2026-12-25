// The last touch on the picture: grain, darker corners, and frost that grows in from the rim of the goggles. look: grain, corners, frost.
// And what the body does to the eyes. body: frozen, hurt, out of breath, and the beat of the heart from 1 down to 0.
float rime(vec2 p, float grown) {
    // Ferns of ice: ridges of a warped noise, finer toward the middle.
    vec2 q = p * 7. + 1.3 * vec2(noise2(p * 5.), noise2(p * 5. + 9.)); float a = 1. - abs(2. * noise2(q) - 1.), b = 1. - abs(2. * noise2(q * 2.7 + 4.) - 1.), c = 1. - abs(2. * noise2(q * 7.1 + 1.) - 1.);
    return clamp((a * a * .5 + b * b * .32 + c * c * .25) * 1.2 * grown + grown * grown * .7 - .18, 0., 1.);
}
void screen(inout vec3 color, ScreenInput i) {
    vec2 q = (i.uv - .5) * vec2(min(i.size.x / i.size.y / 1.7778, 1.25), 1.); float r2 = dot(q, q);
    if (look.z > .01) {
        vec2 at = i.uv * vec2(i.size.x / i.size.y, 1.); float grown = smoothstep(.86 - .34 * look.z, 1.16 - .26 * look.z, sqrt(r2) * 1.42 + (noise2(at * 3.1) - .5) * .20), ice = rime(at, grown) * smoothstep(0., .2, grown);
        if (ice > .004 || body.x * grown > .01) {
            float e = .003; vec2 bend = vec2(rime(at + vec2(e, 0.), grown) - ice, rime(at + vec2(0., e), grown) - ice) * .035; vec3 behind = (screenColor(i.uv + bend) + screenColor(i.uv - bend * 1.7) + screenColor(i.uv + bend.yx * 2.4)) / 3.;
            float light = dot(behind, vec3(.3, .5, .2)); color = mix(color, mix(behind, vec3(light) * vec3(.90, .97, 1.05) + .05, .45), min(1., ice * 1.6)); color += vec3(.10, .115, .13) * ice * (.35 + light);
            // On bright snow the ferns only show against the dark water between them.
            color *= mix(vec3(1.), vec3(.40, .52, .64), body.x * grown * (1. - ice) * .85);
        }
    }
    if (body.x + body.y + body.z > .01) {
        float away = sqrt(r2), rim = smoothstep(.12, .66, away), beat = body.w;
        // Hurt: the picture swims apart at each beat, most at the rim, and the blood leaves it. The middle stays sharp, for one has to fight on.
        float swims = (body.y * (.35 + .65 * beat) * .020 + body.z * .008 + body.x * body.x * .006) * rim; vec2 out2 = q / max(away, .001) * swims, side = vec2(swims * .9, 0.);
        if (swims > .0004) { vec3 soft = screenColor(i.uv + out2) + screenColor(i.uv - out2) + screenColor(i.uv + side) + screenColor(i.uv - side) + screenColor(i.uv + out2 * .5 - side * .5) + screenColor(i.uv - out2 * .5 + side * .5); color = mix(color, soft / 6., min(1., swims * 160.)); }
        float gray = dot(color, vec3(.2126, .7152, .0722)); color = mix(color, vec3(gray), min(.85, body.y * (.35 + .55 * rim) + body.x * .35)); color = mix(color, color * vec3(.80, .94, 1.12), body.x * .55);
        // The sight closes from outside: dark red while it hurts, black when the breath is gone.
        float edge = noise2(q * 6. + 3.) * .10, shut = smoothstep(.80 - .46 * body.y - .05 * beat * body.y, 1.02 - .22 * body.y, away * 1.25 + edge) * min(1., body.y * 1.7);
        color = mix(color, vec3(gray * .13 + .010, gray * .022, gray * .020), shut * .96); color *= 1. - body.z * .75 * smoothstep(.30 - .05 * beat, .85, away * 1.2 + edge * .5);
    }
    color *= 1. - look.y * smoothstep(.10, .62, r2); float luma = dot(color, vec3(.2126, .7152, .0722)), grain = hash21(i.pixel + fract(i.time * 7.13) * 91.7) + hash21(i.pixel * 1.3 + fract(i.time * 5.31) * 57.1) - 1.;
    color += grain * look.x * (1. - abs(2. * luma - .8) * .6);
}
