// How one of the Old Ones sees: one clear picture where all five eyes agree, and round it five petals, one for each eye, that show a little more of the side they look at.
// look: grain, corners, how far the last eye is closed. lids: how far four eyes are open. mind: the fifth one, how much it hurts, how strange the colours are.
// warmth0 to 4: where a warm body is on the screen, how big it looks and how warm it is.
vec3 heat(vec4 w, vec2 at, float t, float light) {
    if (w.w < .004) return vec3(0.); vec2 o = (at - w.xy) / max(w.z, .004); o.y *= .62; float r = length(o); if (r > 3.2) return vec3(0.);
    float a = atan(o.y, o.x), flame = noise2(vec2(a * 2.2 + 4., r * 2.4 - t * 1.6)) * .55 + noise2(vec2(a * 5.1, r * 5. - t * 2.7)) * .3; float core = exp(-r * r * 1.7), veil = exp(-r * 1.55) * (.35 + flame);
    // What is warm is brightest where the light itself says nothing.
    return w.w * (core * mix(vec3(1.15, .42, .10), vec3(1.25, .95, .45), core * (.4 + light)) * .60 + veil * vec3(.62, .10, .50) * .55);
}
void screen(inout vec3 color, ScreenInput i) {
    float wide = i.size.x / i.size.y; vec2 p = (i.uv - .5) * vec2(wide, 1.); float r = length(p * vec2(.72, 1.)), a = atan(p.x, -p.y) + 3.14159265; // 0 points down
    float part = 6.2831853 / 5., k = floor(a / part), mid = (k + .5) * part, off = (a - mid) / part; // off runs from -.5 to .5 over one petal
    vec2 out_ = -vec2(sin(mid), -cos(mid)); float edge = .40 - .055 * cos(off * 6.2831853) + .006 * sin(i.time * .7 + k * 2.1), petal = smoothstep(edge - .006, edge + .030, r);
    float own = k < .5 ? lids.x : k < 1.5 ? lids.y : k < 2.5 ? lids.z : k < 3.5 ? lids.w : mind.x;
    if (petal > .001) {
        // The petal is a lens: it squeezes a wider piece of its side, and its rim breaks the light.
        float deep = (r - edge) / .55; vec2 from = p - out_ * (.085 + .16 * deep) + p * .10 * deep; vec2 uv = clamp(from / vec2(wide, 1.) + .5, .002, .998), split = out_ * (.0022 + .010 * deep) / vec2(wide, 1.);
        vec3 seen = vec3(screenColor(uv - split).r, screenColor(uv).g, screenColor(uv + split).b); vec2 soft = vec2(.0016, .0024) * (1. + 3. * deep); seen = seen * .4 + .15 * (screenColor(uv + soft) + screenColor(uv - soft) + screenColor(uv + vec2(soft.x, -soft.y)) + screenColor(uv - vec2(soft.x, -soft.y)));
        color = mix(color, seen, petal);
    }
    float light = dot(color, vec3(.2126, .7152, .0722));
    // Colours that men do not see. Cold blue goes to a green like deep water, what is brown and red turns to violet, and the light parts keep their paper.
    float cold = clamp((color.b - color.r) * 3.2 + .32, 0., 1.), dark = 1. - smoothstep(.05, .75, light); vec3 sea = light * vec3(.62, 1.10, 1.04) + vec3(.0, .012, .018) * dark, dusk = light * vec3(1.16, .80, 1.24) + vec3(.022, .0, .030) * dark;
    vec3 strange = mix(dusk, sea, cold); strange = mix(strange, vec3(light) * vec3(1.02, 1.05, .93), smoothstep(.55, .95, light) * .7); color = mix(color, strange, .74 * mind.z);
    color += (heat(warmth0, p, i.time, light) + heat(warmth1, p, i.time, light) + heat(warmth2, p, i.time, light) + heat(warmth3, p, i.time, light) + heat(warmth4, p, i.time, light)) * (1. - .55 * light);
    // Between two petals lies a thin wet fold, and each lid closes by itself from the rim.
    float seam = petal * (1. - smoothstep(.0, .030 + .030 * r, (.5 - abs(off)) * r)), rim = smoothstep(edge - .012, edge + .004, r) * (1. - smoothstep(edge + .004, edge + .030, r)); color *= 1. - .62 * seam - .22 * rim; color += vec3(.050, .018, .030) * seam * (.3 + light);
    float lid = petal * smoothstep(-.03, .03, r - edge - own * .72 + .05 * cos(off * 6.28)); color = mix(color, vec3(.050, .016, .020) * (.4 + .6 * noise2(p * 40. + k * 9.)), lid * step(own, .97));
    // Pain runs in from the rim.
    float hurt = mind.y * smoothstep(.18, .75, r + .06 * noise2(vec2(a * 6., i.time * 6.))); color = mix(color, color * vec3(.55, 1.05, .35) + vec3(.02, .10, .0), hurt);
    if (look.z > .001) { float open = (1. - look.z) * .52; color *= 1. - smoothstep(open - .10, open + .03, r + .05 * cos(a * 5.)) * step(.001, look.z); color *= 1. - smoothstep(.75, 1., look.z); }
    color *= 1. - look.y * smoothstep(.36, .92, r); float luma = dot(color, vec3(.2126, .7152, .0722)), grain = hash21(i.pixel + fract(i.time * 7.13) * 91.7) + hash21(i.pixel * 1.3 + fract(i.time * 5.31) * 57.1) - 1.; color += grain * look.x * (1. - abs(2. * luma - .8) * .6);
}
