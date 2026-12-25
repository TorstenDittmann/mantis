// The path of sparks that a low sun lays on the sea. Every small wave is a mirror that tips to and fro, and flashes when it throws the sun into the eye.
// boata, boatb: middle and direction of a boat, inside which there is no water.
float dry(vec2 p, vec4 boat) { vec2 d = p - boat.xy; d = vec2(dot(d, boat.zw), dot(d, vec2(-boat.w, boat.z))) / vec2(4.6, 1.25); return smoothstep(.9, 1.15, length(d)); }
float sparks(vec2 p, float size, vec2 need, float wide, float seconds, float own) {
    vec2 q = p / size, cell = floor(q), in_ = fract(q) - .5; float a = hash21(cell + own), b = hash21(cell + own + 41.7), c = hash21(cell + own + 83.1);
    vec2 tip = wide * 2.4 * vec2(sin(seconds * (2.1 + 2.6 * b) + a * 40.) * sin(seconds * 1.3 + c * 40.), sin(seconds * (1.7 + 2.9 * a) + b * 40.) * sin(seconds * 1.1 + c * 90.)); vec2 off = tip - need;
    return exp(-dot(off, off) / (2. * .024 * .024)) * smoothstep(.5, .12, length(in_ - (vec2(b, c) - .5) * .3));
}
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 p = i.position, to = i.view, sun = normalize(sunward.xyz), h = normalize(to + sun); float dist = distance(p, cameraPosition()), foot = max(length(fwidth(p.xz)) * .5, .002);
    // Which way a wave has to lean here to be seen as the sun, and how many do.
    vec2 need = -h.xz / max(h.y, .05); float calm = smoothstep(.2, .8, noise2(p.xz * vec2(.035, .05) + i.time * .03)), wide = mix(.11, .21, calm), many = exp(-dot(need, need) / (2. * wide * wide));
    u.color = vec3(0.); u.alpha = 0.; if (many < .002) return;
    float grain_ = max(dist * .0045, .035), l = log2(grain_ / .035), step_ = floor(l), size = .035 * exp2(step_), next = l - step_;
    float lights = mix(sparks(p.xz, size, need, wide, i.time, step_ * 7.), sparks(p.xz, size * 2., need, wide, i.time, step_ * 7. + 7.), next);
    // Where many lie in one pixel one sees their mean.
    // It is torn into short bright lines, since the waves hide each other.
    vec2 ahead = normalize(to.xz + 1e-5), row = vec2(dot(p.xz, ahead), dot(p.xz, vec2(-ahead.y, ahead.x))); float far = max(dist * .02, .4), torn = noise2(vec2(row.x / (far * 3.2), row.y / far) + i.time * vec2(.5, .2)) * noise2(vec2(row.x / (far * 7.), row.y / (far * 2.3)) - i.time * vec2(.21, .13));
    float blend = smoothstep(2.5, 9., foot / size), mean = many * .10 * smoothstep(.24, .46, torn); lights = mix(lights * 1.2, mean, blend);
    float mirror = .02 + .98 * pow(1. - max(dot(to, h), 0.), 5.); mirror = min(mirror, .30); float edge = smoothstep(420., 200., dist) * smoothstep(1.2, 3., dist);
    u.color = sunshine.rgb * sunward.w * lights * mirror * 90. * edge * dry(p.xz, boata) * dry(p.xz, boatb);
}
