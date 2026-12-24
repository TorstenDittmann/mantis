// Water that is thrown into the air: by the bow when it digs in, by the first stack that stops a wave on deck, by a wave
// at the side or at the rail, and by a container that falls. One pane before the eye covers the burst, and a march
// through it finds the water.
//
// Every bit of water flies on its own path from the place of the blow, so a place in the air and the time since the blow
// give the speed that the water there had at the start. The noise lives in those speeds: it is drawn out along the way
// of the water and opens like the burst.
//
// Instance: the place of the blow and the seconds since. Data: the way it flies along X and Z, as long as it leans out for
// each meter up; its form; and how fast it is. Forms: half the length of a line across that way, 0 for a ring, -1 for the
// bow, where the way points ahead and the water leaves both sides, -2 for the veil that the gale carries to the bridge.
const vec2 GALE = vec2(-9., 2.);

float burst(vec3 p, vec3 from, float t, vec4 how, float seed, bool all, out float fine) {
    fine = .5;
    vec3 q = p - from;
    float s = how.w, lean = length(how.xy), l, o, c, edge, late;
    vec2 w = how.xy / max(lean, .0001);
    // The wind takes it along more and more, and most of all high up.
    q.xz -= GALE * (t * t / (1.3 + t) * (.5 + .022 * clamp(q.y, 0., 40.)));
    if (how.z < 0.) {
        // The bow is a wedge. Water leaves it at right angles, at the stem first.
        float ahead = dot(q.xz, w), side = dot(q.xz, vec2(-w.y, w.x));
        l = dot(vec2(ahead, abs(side)), vec2(-.917, .398));
        o = dot(vec2(ahead, abs(side)), vec2(.398, .917));
        o = l < 0. ? length(vec2(l, max(o, 0.))) : o;
        c = side * 1.5 - ahead * .4;
        edge = smoothstep(-18., 2., l) * (1. - smoothstep(18., 44., l));
        late = max(l, 0.) * .013;
    } else if (how.z > 0.) {
        l = dot(q.xz, vec2(-w.y, w.x));
        o = dot(q.xz, w);
        c = l;
        edge = 1. - smoothstep(.40, 1.15, abs(l) / (how.z + 1.5 * t));
        late = .16 + .16 * sin(l * .21 + seed * 40.);
    } else {
        o = length(q.xz);
        c = atan(q.z, q.x) * 3.8;
        edge = 1.;
        late = 0.;
    }
    float age = t - late;
    if (age <= .01 || edge <= 0.) return 0.;
    float flown = (1. - exp(-.30 * age)) / .30 + .03;
    float up = (q.y + 4.3 * age * age) / flown, off = o / flown;
    vec4 big = texture(billows, vec3(c * .008 + seed, seed * 1.7, .1)), jets = texture(billows, vec3(c * .021 + seed, up * .004, .6));
    float top = s * (7. + 17. * big.r + 15. * jets.g * (.3 + big.g)) * (.35 + .65 * edge);
    float level = up / top;
    if (level > 1.15 || level < -.5) return 0.;
    float rise = max(up, 0.);
    float middle = lean * rise + s * (.6 + 3.4 * (jets.r - .4)), wide = s * 1.5 + .13 * rise + .5;
    float d = (off - middle) / wide;
    float body = exp(-d * d) * smoothstep(1.12, .30, level) * smoothstep(-.45, .05, level) * edge;
    if (body < .015) return 0.;
    vec3 n = vec3(c * .043, up * .036 / s, off * .052 / s) + seed;
    float grain = texture(billows, n).r * .44 + texture(billows, n * vec3(2.7, 3.3, 2.9) + .3).g * .34;
    if (all) {
        vec4 small = texture(billows, n * vec3(8.3, 7.1, 7.9) + .6);
        grain += small.g * .22;
        fine = small.r;
    } else grain *= 1.28;
    // It tears into fingers, veils and drops with time and height.
    float wear = mix(.10, .62, smoothstep(.1, 2.8, age)) + .34 * clamp(level, 0., 1.) * smoothstep(0., .8, age);
    float water = smoothstep(wear, wear + .22, grain * (.55 + .65 * body) + .34 * (body - .35)) * smoothstep(0., .25, body);
    // Between them hangs mist.
    return water + .035 * grain * smoothstep(0., .5, body) * smoothstep(.1, 1., age);
}

// Fine water on its way aft over the whole ship.
float veil(vec3 p, vec3 from, float t, vec4 how, float seed) {
    vec3 q = p - from;
    float gone = -dot(q.xz, how.xy), front = 60. * max(t - .25, 0.);
    float k = max(gone, 0.) / max(front, 1.);
    if (k > 1. || gone < -12.) return 0.;
    float side = dot(q.xz, vec2(-how.y, how.x)), high = q.y - (11. + 9. * k);
    float shape = exp(-high * high / (70. + 90. * k) - side * side / (240. + 260. * k)) * smoothstep(1., .82, k) * smoothstep(-12., 6., gone);
    if (shape < .02) return 0.;
    float rush = gone - 62. * t;
    float a = texture(billows, vec3(rush * .0065, p.y * .030, side * .030) + seed).r, b = texture(billows, vec3(rush * .021, p.y * .11, side * .11) - seed).g;
    return shape * smoothstep(.34, .95, a * .62 + b * .5) * .050 * how.w * smoothstep(8., 70., front) * exp(-max(t - 2.8, 0.) * 1.5);
}

// The light that water in the air gets at a place, without the lightning.
vec3 lamps(vec3 p, float shade) {
    vec3 light = vec3(0.);
    if (flood.x > 0.) {
        // Lamps under the bridge shine forward over the stacks, and one at the foremast on the bow.
        vec2 off = p.xz - hull.xy, fore = off - hull.zw * 86.;
        float along = dot(off, hull.zw);
        vec3 mast = vec3(fore.x, p.y - hulltop.x - hulltop.y * 86. - 15., fore.y);
        light += flood.x * vec3(1., .93, .82) * 4.6 / (1. + dot(mast, mast) / 260.) * (.45 + .55 * shade);
        light += flood.x * vec3(1., .82, .60) * .95 * smoothstep(-66., -40., along) * smoothstep(210., 40., along) * shade;
    }
    if (flood.y > 0.) {
        // Without power there is only the torch.
        vec3 to = p - cameraPosition();
        float far = length(to);
        light += flood.y * vec3(1., .93, .80) * smoothstep(.86, .99, dot(to / far, searchway.xyz)) / (1. + far * far * .035);
    }
    vec3 lamp = p - search.xyz;
    float far = length(lamp);
    if (search.w > 0.) light += search.w * vec3(1., .97, .90) * .8 * smoothstep(searchway.w, 1. - (1. - searchway.w) * .3, dot(lamp / far, searchway.xyz)) / (1. + far * far * 2.2e-5);
    if (fire.w > 0.) light += fire.w * vec3(1., .38, .10) * .6 * shade / (1. + dot(p - fire.xyz, p - fire.xyz) * 9e-5);
    return light;
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 eye = cameraPosition(), d = -i.view, from = i.instance.xyz;
    vec4 how = i.data;
    float t = i.instance.w, seed = fract(from.x * .137 + from.z * .291);
    float t0, t1, end = sceneDistance(i.screen);
    bool thin = how.z < -1.5;
    if (thin) {
        t0 = .4;
        t1 = min(end, 220.);
        // Only from the front of the veil back to the bow.
        float at = -dot(eye.xz - from.xz, how.xy), run = -dot(d.xz, how.xy), front = 60. * max(t - .25, 0.);
        if (abs(run) > .001) {
            float ka = (front - at) / run, kb = (-12. - at) / run;
            t0 = max(t0, min(ka, kb));
            t1 = min(t1, max(ka, kb));
        } else if (at > front) discard;
    } else {
        // A ball that holds all of it. Effects.cs has the same one.
        float s = how.w, flown = (1. - exp(-.30 * t)) / .30 + .03, reach = (how.z < 0. ? 30. : how.z * 1.15 + 1.5 * t) + s * (4. + 15. * flown), blown = t * t / (1.3 + t) * .8;
        vec3 middle = from + vec3(GALE.x * blown, 9. * s * flown - 2.2 * t * t, GALE.y * blown) + vec3(how.x, 0., how.y) * (how.z < 0. ? -14. : 7. * s * flown);
        vec3 to = eye - middle;
        float b = dot(to, d), root = b * b - dot(to, to) + reach * reach;
        if (root <= 0.) discard;
        root = sqrt(root);
        t0 = max(-b - root, .25);
        t1 = min(-b + root, end);
        // Nothing falls below the place of the blow for long.
        float floor0 = from.y - 7. - eye.y;
        if (abs(d.y) > .001) { float k = floor0 / d.y; if (d.y < 0. && k > 0.) t1 = min(t1, k); else if (d.y > 0. && k > 0.) t0 = max(t0, k); }
    }
    if (t1 <= t0) discard;
    int steps = thin ? 12 : how.z > 0. ? 22 : 28;
    float leap = (t1 - t0) / float(steps);
    float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + i.time * 7.31);
    vec3 way = vec3(cos(dawn.w), 0., sin(dawn.w));
    float ahead = dot(normalize(d.xz + 1e-4), way.xz);
    vec3 round = mix(vec3(.075, .094, .100), vec3(.0175, .0225, .0250), mood.x);
    vec3 haze = mix(vec3(.060, .078, .084), vec3(.020, .027, .031), mood.x) * (.75 + .35 * ahead) + dawn.rgb * (.13 * smoothstep(.35, 1., ahead) + .20 * pow(max(ahead, 0.), 24.));
    // Water lets the light behind it through.
    vec3 behind = dawn.rgb * (.10 + .55 * pow(max(ahead, 0.), 4.));
    vec3 strike = (bolt.w + bolt2.w) * vec3(.62, .74, 1.) * .34;
    float fade = smoothstep(4.6, 2.6, t), left = 1.;
    vec3 sum = vec3(0.);
    bool met = thin;
    for (int n = 0; n < steps && left > .02; n++) {
        float at = t0 + (float(n) + jitter) * leap;
        vec3 p = eye + d * at;
        float fine = .5, other, dense, shade;
        if (thin) {
            dense = veil(p, from, t, how, seed);
            shade = .8;
        } else {
            dense = burst(p, from, t, how, seed, true, fine) * fade;
            if (!met && dense > .30) {
                // Find the face of the water between the last step and this one, so its edges are sharp.
                met = true;
                float near = max(at - leap, t0), far = at;
                for (int k = 0; k < 4; k++) {
                    float half0 = (near + far) * .5, f0 = .5;
                    float there = burst(eye + d * half0, from, t, how, seed, true, f0) * fade;
                    if (there > .30) { far = half0; dense = there; fine = f0; } else near = half0;
                }
                at = far;
                p = eye + d * at;
            }
        }
        if (dense < .0015) continue;
        if (!thin) {
            dense *= 1.3 / (.4 + .6 * how.w);
            shade = exp(-2.4 * burst(p + vec3(0., 3.0, 0.) - d * 2., from, t, how, seed, false, other));
        }
        float open = exp(-dense * leap);
        vec3 lit = round * (.7 + 1.7 * shade) + behind * (.35 + .65 * shade) + strike * (.35 + .65 * shade) + lamps(p, shade) * (.30 + .70 * shade);
        lit *= vec3(.86, .91, .92) * (.50 + 1.0 * fine);
        lit = mix(lit, haze, 1. - exp(-at * .0006 * (1. + mood.y)));
        sum += left * (1. - open) * lit;
        left *= open;
    }
    if (left > .997) discard;
    u.color = sum;
    u.alpha = 1. - left;
}
