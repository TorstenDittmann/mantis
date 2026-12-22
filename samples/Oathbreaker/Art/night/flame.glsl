// Fire without particles. instance: seed, kind (0 candle, 1 open fire), cold (0 gold, 1 blue), strength.
// uv.x runs from -1 to 1 across the sheet, uv.y from 0 at the root to 1 at the top.
vec3 heatColor(float k, float cold) {
    vec3 gold = mix(vec3(.55, .035, .003), vec3(2.6, .52, .045), smoothstep(.0, .42, k)); gold = mix(gold, vec3(6.2, 2.9, .72), smoothstep(.36, .74, k)); gold = mix(gold, vec3(9., 6.6, 3.2), smoothstep(.70, 1., k));
    vec3 blue = mix(vec3(.030, .020, .30), vec3(.05, .34, 1.9), smoothstep(.0, .42, k)); blue = mix(blue, vec3(.32, 1.7, 3.9), smoothstep(.36, .74, k)); blue = mix(blue, vec3(2.3, 4.8, 6.2), smoothstep(.70, 1., k));
    return mix(gold, blue, cold);
}

void unlit(inout Unlit u, SurfaceInput i) {
    float seed = i.instance.x * 71.3, kind = i.instance.y, cold = i.instance.z, lit = i.instance.w, t = i.time * mix(1., .55, cold);
    vec2 p = i.uv; vec3 light = vec3(0.); float cover = 0.;
    if (kind < .5) {
        // A candle: a drop of light on a wick, blue at the root and dark around the wick.
        float breath = noise2(vec2(t * 3.1, seed)) * .16 + noise2(vec2(t * 9.7, seed + 9.)) * .05, tall = .80 + breath, y = p.y / tall;
        float wide = .52 * pow(clamp(y * 1.45 + .04, 0., 1.), .55) * pow(clamp(1. - y, 0., 1.), .72) * 1.35;
        float d = abs(p.x) / max(wide, 1e-3), body = 1. - smoothstep(.55, 1.05, d);
        body *= smoothstep(0., .04, y) * step(y, 1.);
        float core = (1. - smoothstep(.0, .9, d)) * smoothstep(.12, .42, y);
        light = heatColor(.40 + .58 * core * (1. - .35 * y), cold) * body * mix(.30, 1., smoothstep(.10, .38, y));
        light += vec3(.03, .10, .62) * body * (1. - smoothstep(.05, .30, y)) * 1.2;
        // Its halo in the air.
        float halo = exp(-9. * dot(p - vec2(0., .42 * tall), p - vec2(0., .42 * tall)));
        light += mix(vec3(.42, .17, .04), vec3(.04, .16, .42), cold) * halo * .35;
        cover = body * .5;
    } else {
        // An open fire: tongues that climb, tear off and thin out. Two layers at different speeds give depth.
        for (int layer = 0; layer < 2; layer++) {
            float f = float(layer), speed = 1.9 + .8 * f; vec2 q = vec2(p.x * (1.05 + .25 * f) + .13 * f, p.y);
            float curl = noise2(vec2(q.x * 1.7 + seed + f * 9., q.y * 2.1 - t * speed)) - .5;
            q.x += curl * (.12 + .62 * q.y);
            float n = noise2(vec2(q.x * 2.7 + seed, q.y * 2.0 - t * speed * 1.25)) * .55 + noise2(vec2(q.x * 6.1 - seed, q.y * 4.3 - t * speed * 1.9)) * .30 + noise2(vec2(q.x * 13. + seed, q.y * 9. - t * speed * 2.6)) * .15;
            float base = 1. - pow(abs(q.x) / (.80 - .46 * q.y), 2.2);
            float k = base * (1.18 - .10 * f) - q.y * 1.28 + (n - .5) * (.75 + 1.45 * q.y) + .05;
            float body = smoothstep(.0, .22, k) * smoothstep(.0, .13, p.y - .20 * p.x * p.x - .05 * n) * smoothstep(1., .72, p.y) * smoothstep(1., .82, abs(p.x));
            float hot = clamp(k * 1.05 - .12 * f, 0., 1.) * (1. - .25 * p.y);
            light += heatColor(hot, cold) * body * (.46 - .10 * f); cover = max(cover, body * .35);
        }
        float halo = exp(-3.4 * dot(p - vec2(0., .34), p - vec2(0., .34))) * smoothstep(1., .6, max(abs(p.x), p.y));
        light += mix(vec3(.40, .12, .02), vec3(.02, .10, .40), cold) * halo * .22;
    }
    u.color = light * lit * glow.x; u.alpha = clamp(cover * lit, 0., 1.);
}
