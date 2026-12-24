// Water that is thrown into the air: by the bow when it digs in, by a container that falls, by a wave at the rail. One
// pane before the eye covers the burst, and a march through it finds the water.
//
// Every bit of water flies on its own path from the place of the blow, so a place in the air and the time since the blow
// give the speed that the water there had at the start. The noise lives in those speeds, and it opens like the burst.
//
// Instance: the place of the blow and the seconds since. Data: the way it flies along X and Z, half its length across that
// way or 0 for a ring, and how fast it is.
float burst(vec3 p, vec3 from, float t, float flown, vec4 how, float seed, out float fine) {
    vec3 q = p - from;
    // The wind takes it along more and more.
    q.xz -= vec2(-5.5, 1.2) * t * t / (1.2 + t);
    float up = (q.y + 4.4 * t * t * mix(1., .75, t / 4.)) / flown, along, off, edge;
    if (how.z > 0.) {
        along = dot(q.xz, vec2(-how.y, how.x));
        off = dot(q.xz, how.xy) / flown;
        edge = 1. - smoothstep(.45, 1.15, abs(along) / (how.z + 1.5 * t));
    } else {
        off = length(q.xz) / flown;
        along = atan(q.z, q.x) * 3.4;
        edge = 1.;
    }
    if (edge <= 0.) return 0.;
    float s = how.w;
    vec4 big = texture(billows, vec3(along * .021 + seed, seed * 1.7, .5));
    vec4 jets = texture(billows, vec3(along * .083 + seed, seed * 3.1, .2));
    float top = s * (6. + 17. * big.r + 9. * jets.g * jets.r) * (.45 + .55 * edge);
    float level = up / top;
    float middle = .42 * up + 1.2 * s, wide = (1.6 + .10 * max(up, 0.)) * s + .14 * max(up, 0.) + .6;
    float d = (off - middle) / wide;
    float sheet = exp(-d * d) * smoothstep(1.08, .35, level) * smoothstep(-.35, .05, level) * edge;
    if (sheet < .02) return 0.;
    vec3 n = vec3(along * .030, up * .030 / s, off * .055 / s) + seed;
    vec4 a = texture(billows, n), b = texture(billows, n * vec3(3.3, 2.4, 3.) + .3), c = texture(billows, n * vec3(9.7, 6.1, 8.) + .6);
    float grain = a.r * .46 + b.g * .32 + c.g * .22;
    fine = c.r;
    // It tears into veils and drops with time.
    float wear = mix(.16, .60, smoothstep(0., 3.3, t) + .25 * clamp(level, 0., 1.));
    return smoothstep(wear, wear + .30, grain * (.35 + .75 * sheet) + .22 * (sheet - .5)) * smoothstep(0., .25, sheet);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 eye = cameraPosition(), d = -i.view, from = i.instance.xyz;
    vec4 how = i.data;
    float t = i.instance.w, flown = (1. - exp(-.34 * t)) / .34 + .02, seed = fract(from.x * .137 + from.z * .291);
    float s = how.w;
    // A ball that holds all of it.
    float reach = how.z * 1.1 + s * (6. + 13. * flown);
    vec3 middle = from + vec3(-5.5, 0., 1.2) * t * t / (1.2 + t) + vec3(how.x, 0., how.y) * step(.01, how.z) * 5. * s * flown + vec3(0., 7. * s * flown - 2.2 * t * t * .8, 0.);
    vec3 to = eye - middle;
    float b = dot(to, d), root = b * b - dot(to, to) + reach * reach;
    if (root <= 0.) discard;
    root = sqrt(root);
    float t0 = max(-b - root, .3), t1 = min(-b + root, sceneDistance(i.screen));
    if (t1 <= t0) discard;
    const int STEPS = 22;
    float leap = (t1 - t0) / float(STEPS);
    float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + i.time * 7.31);
    vec3 way = vec3(cos(dawn.w), 0., sin(dawn.w));
    float ahead = dot(normalize(d.xz + 1e-4), way.xz);
    vec3 round = mix(vec3(.075, .094, .100), vec3(.0165, .0215, .0240), mood.x);
    vec3 haze = mix(vec3(.060, .078, .084), vec3(.020, .027, .031), mood.x) * (.75 + .35 * ahead) + dawn.rgb * (.13 * smoothstep(.35, 1., ahead) + .20 * pow(max(ahead, 0.), 24.));
    round = mix(round, haze, .35);
    // Water lets the light behind it through.
    float glare = .10 + .55 * pow(max(ahead, 0.), 4.);
    float fade = smoothstep(4.2, 2.4, t);
    float left = 1.;
    vec3 sum = vec3(0.);
    for (int n = 0; n < STEPS && left > .02; n++) {
        float at = t0 + (float(n) + jitter) * leap;
        vec3 p = eye + d * at;
        float fine = .5, other;
        float dense = burst(p, from, t, flown, how, seed, fine) * fade;
        if (dense < .003) continue;
        float open = exp(-dense * leap * .75 / (.35 + .65 * s));
        float shade = exp(-burst(p + vec3(0., 3., 0.) + way * 2., from, t, flown, how, seed, other) * 1.3);
        vec3 lit = vec3(.84, .89, .90) * round * (.75 + 1.55 * shade) * (.8 + .5 * fine) + dawn.rgb * glare * (.35 + .65 * shade);
        for (int k = 0; k < 2; k++) {
            vec4 strike = k == 0 ? bolt : bolt2;
            if (strike.w > 0.) lit += strike.w * vec3(.62, .74, 1.) * .22 * (.4 + .6 * shade);
        }
        // Lamps on deck, the searchlight and the blaze.
        vec3 ship = p - vec3(hull.x, p.y, hull.y), lamp = p - search.xyz;
        lit += flood.x * vec3(1., .74, .45) * .5 * shade * exp(-max(length(ship.xz) - 60., 0.) / 45.);
        float far = length(lamp);
        lit += search.w * vec3(1., .97, .90) * .5 * smoothstep(searchway.w, 1. - (1. - searchway.w) * .3, dot(lamp / far, searchway.xyz)) / (1. + far * far * 2.2e-5);
        if (fire.w > 0.) lit += fire.w * vec3(1., .38, .10) * .5 * shade / (1. + dot(p - fire.xyz, p - fire.xyz) * 9e-5);
        lit = mix(lit, haze, 1. - exp(-at * .0006 * (1. + mood.y)));
        sum += left * (1. - open) * lit;
        left *= open;
    }
    u.color = sum;
    u.alpha = 1. - left;
}
