// The air before the ship at night: the shaft of the searchlight in the rain, and the rain itself where a lamp or a
// strike shows it. One pane before the eye covers the whole view.
//
// Instance: the way the rain flies past the ship in meters a second, and how much of it there is. On deck the engine
// draws the rain, so there it is 0. Data: how bright the lamps under the bridge are, and the light of strikes.

// How much of the searchlight arrives at a place.
float shaft(vec3 p) {
    vec3 to = p - search.xyz;
    float along = dot(to, searchway.xyz);
    if (along <= 0.) return 0.;
    float off = length(to - searchway.xyz * along) / (along * sqrt(1. - searchway.w * searchway.w) / searchway.w);
    return search.w * smoothstep(1., .25, off) / (.012 + along * along * 3.2e-5);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 eye = cameraPosition(), d = -i.view;
    float end = sceneDistance(i.screen), t = i.time;
    vec3 sum = vec3(0.);
    float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + t * 7.31);
    if (search.w > 0.) {
        // Where the ray is inside of the cone.
        vec3 e = eye - search.xyz;
        float cc = searchway.w * searchway.w, dw = dot(d, searchway.xyz), ew = dot(e, searchway.xyz);
        float a = dw * dw - cc, b = dw * ew - cc * dot(d, e), c = ew * ew - cc * dot(e, e), root = b * b - a * c;
        if (root > 0. && abs(a) > 1e-7) {
            root = sqrt(root);
            float r0 = (-b - root) / a, r1 = (-b + root) / a, t0 = min(r0, r1), t1 = max(r0, r1);
            // Along the axis the ray stays inside: from its way in on, or, against the light, up to the lamp.
            if (a > 0. && dw > 0.) { t0 = t1; t1 = 1400.; }
            else if (a > 0.) { t1 = t0; t0 = 0.; }
            t0 = max(t0, 0.); t1 = min(t1, min(end, 1400.));
            if (t1 > t0 && ew + dw * (t0 + t1) * .5 > 0.) {
                const int STEPS = 12;
                float before = t0;
                for (int n = 0; n < STEPS; n++) {
                    // Short steps near the eye.
                    float k = (float(n) + 1.) / float(STEPS), next = t0 + (t1 - t0) * k * k, at = mix(before, next, .3 + .4 * jitter);
                    vec3 p = eye + d * at;
                    float curtain = texture(billows, (p + vec3(9., 6., -2.) * t) * vec3(.011, .006, .011)).r * .7 + texture(billows, (p + vec3(14., 9., -3.) * t) * vec3(.05, .021, .05)).g * .6;
                    sum += vec3(.96, .97, 1.) * shaft(p) * (.12 + 2.2 * curtain * curtain) * (next - before) * exp(-at * .0055) * .00026;
                    before = next;
                }
            }
        }
    }
    float speed = length(i.instance.xyz);
    if (i.instance.w > 0. && speed > 1.) {
        // All drops fly along one way, so their streaks meet in one point ahead. Each layer is a tube around that way.
        vec3 from = -i.instance.xyz / speed, side = normalize(cross(from, vec3(0., 1., 0.))), over = cross(side, from);
        float ca = dot(d, from), sa = max(sqrt(max(1. - ca * ca, 0.)), .02), turn = atan(dot(d, side), dot(d, over));
        float radius = 3.6;
        for (int k = 0; k < 5; k++) {
            float at = radius / sa, cells = floor(radius * 9.), across = turn / 6.2831853 * cells + float(k) * 3.7, lane = floor(across);
            vec2 r = vec2(hash21(vec2(lane, float(k) * 13.1)), hash21(vec2(lane, float(k) * 7.7 + 40.)));
            float along = at * ca + speed * t * (.9 + .2 * r.x) + r.y * 31., span = 4.6, row = floor(along / span);
            float there = hash21(vec2(row * 1.7 + lane, float(k) + r.x * 9.));
            vec3 p = eye + d * at;
            // Not in the room, and not behind the ship.
            vec2 ship = p.xz - hull.xy;
            float ahead = dot(ship, hull.zw), beside = dot(ship, vec2(-hull.w, hull.z));
            bool room = ahead < -61. && ahead > -77. && abs(beside) < 16.;
            if (at < end && !room && there < i.instance.w) {
                float width = max(.0034 / at, .00075), off = abs(fract(across) - .5 - (r.x - .5) * .6) / cells * 6.2831853 * sa;
                float line = smoothstep(width * 1.6, width * .3, off) * min(.0034 / at / .00075 + .12, 1.);
                float f = fract(along / span), streak = smoothstep(0., .05, f) * smoothstep(.10 + .16 * r.y, .06, f);
                float lamps = i.data.x * smoothstep(-70., -56., ahead) * exp(-max(ahead + 58., 0.) * .035) * smoothstep(26., 12., abs(beside));
                vec3 light = vec3(1., .74, .45) * lamps + vec3(.96, .97, 1.) * min(shaft(p), 3.) * .35 + vec3(.62, .74, 1.) * i.data.y + vec3(.006, .008, .010);
                sum += light * line * streak;
            }
            radius *= 1.75;
        }
    }
    u.color = sum;
    u.alpha = 0.;
}
