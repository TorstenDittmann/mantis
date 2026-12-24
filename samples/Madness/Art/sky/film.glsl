// The last touch on the picture: grain, darker corners, and frost that grows in from the rim of the goggles. look: grain, corners, frost.
float rime(vec2 p, float grown) {
    // Ferns of ice: ridges of a warped noise, finer toward the middle.
    vec2 q = p * 7. + 1.3 * vec2(noise2(p * 5.), noise2(p * 5. + 9.)); float a = 1. - abs(2. * noise2(q) - 1.), b = 1. - abs(2. * noise2(q * 2.7 + 4.) - 1.), c = 1. - abs(2. * noise2(q * 7.1 + 1.) - 1.);
    return clamp((a * a * .5 + b * b * .32 + c * c * .25) * 1.2 * grown + grown * grown * .7 - .18, 0., 1.);
}
void screen(inout vec3 color, ScreenInput i) {
    vec2 q = (i.uv - .5) * vec2(min(i.size.x / i.size.y / 1.7778, 1.25), 1.); float r2 = dot(q, q);
    if (look.z > .01) {
        vec2 at = i.uv * vec2(i.size.x / i.size.y, 1.); float grown = smoothstep(.86 - .30 * look.z, 1.16 - .24 * look.z, sqrt(r2) * 1.42 + (noise2(at * 3.1) - .5) * .20), ice = rime(at, grown) * smoothstep(0., .2, grown);
        if (ice > .004) {
            float e = .003; vec2 bend = vec2(rime(at + vec2(e, 0.), grown) - ice, rime(at + vec2(0., e), grown) - ice) * .035; vec3 behind = (screenColor(i.uv + bend) + screenColor(i.uv - bend * 1.7) + screenColor(i.uv + bend.yx * 2.4)) / 3.;
            float light = dot(behind, vec3(.3, .5, .2)); color = mix(color, mix(behind, vec3(light) * vec3(.90, .97, 1.05) + .05, .45), min(1., ice * 1.6)); color += vec3(.10, .115, .13) * ice * (.35 + light);
        }
    }
    color *= 1. - look.y * smoothstep(.10, .62, r2); float luma = dot(color, vec3(.2126, .7152, .0722)), grain = hash21(i.pixel + fract(i.time * 7.13) * 91.7) + hash21(i.pixel * 1.3 + fract(i.time * 5.31) * 57.1) - 1.;
    color += grain * look.x * (1. - abs(2. * luma - .8) * .6);
}
