// A waterspout. One picture before the eye covers the whole column, and a march through the air finds its walls, its
// loose skirt of spray at the foot, and the funnel that opens into the clouds.
// Instance: the place on the map, a number that turns its shape, strength.
const float TOP = 430., WIDE = 105.;

vec2 axis(float h, float t, float seed) {
    return vec2(sin(h * 4.6 + t * .42 + seed) - sin(t * .42 + seed), cos(h * 3.7 - t * .33 + seed * 2.) - cos(-t * .33 + seed * 2.)) * (34. * h);
}

float air(vec3 p, float t, float seed, out float skirt) {
    float h = clamp(p.y / TOP, 0., 1.);
    vec2 q = p.xz - axis(h, t, seed);
    float r = length(q), turn = atan(q.y, q.x) / 6.2831853;
    float wall = 8. + 9. * h + 95. * pow(h, 4.5) + 5. * exp(-p.y / 30.);
    // The walls turn quickly and rise. Noise winds up around them.
    vec4 n = texture(billows, vec3(turn * 2. - t * .30 + p.y * .004, p.y * .0042 - t * .10, .3 + seed * .1));
    vec4 m = texture(billows, vec3(turn * 5. - t * .62 + p.y * .011, p.y * .013 - t * .25, .7 + r * .004));
    float edge = (r - wall * (.86 + .34 * n.r)) / (wall * .34);
    float shell = exp(-edge * edge * 1.6) * (.35 + 1.1 * n.g * m.r * 1.6) + .22 * smoothstep(1., .2, r / wall);
    shell *= mix(1., .7, h) * smoothstep(1., .62, h + .08 * n.b);
    // Spray at the foot, thrown out in rings.
    vec4 s = texture(billows, vec3(q * .011 + vec2(t * .06, seed), p.y * .012 - t * .16));
    float low = p.y / (15. + 13. * s.r);
    skirt = exp(-low * low) * smoothstep(62., 14., r + 30. * s.g - 12.) * (.25 + 1.5 * s.b);
    return shell * .085 + skirt * .085;
}

void unlit(inout Unlit u, SurfaceInput i) {
    float t = i.time, seed = i.instance.z;
    vec3 eye = cameraPosition(), d = -i.view;
    vec2 from = eye.xz - i.instance.xy;
    // Enter and leave a wide cylinder around the axis.
    float a = dot(d.xz, d.xz), b = dot(from, d.xz), c0 = dot(from, from) - WIDE * WIDE, root = b * b - a * c0;
    if (root <= 0.) discard;
    root = sqrt(root);
    float t0 = max((-b - root) / a, .5), t1 = (-b + root) / a;
    // Between the water and the clouds.
    if (abs(d.y) > 1e-4) {
        float low = (-14. - eye.y) / d.y, high = (TOP - eye.y) / d.y;
        t0 = max(t0, min(low, high));
        t1 = min(t1, max(low, high));
    }
    t1 = min(t1, sceneDistance(i.screen));
    if (t1 <= t0) discard;
    const int STEPS = 26;
    float leap = (t1 - t0) / float(STEPS);
    float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + t * 7.31);
    vec3 way = vec3(cos(dawn.w), 0., sin(dawn.w));
    float ahead = dot(normalize(d.xz), way.xz);
    vec3 dull = mix(vec3(.060, .078, .084), vec3(.020, .027, .031), mood.x) * (.75 + .35 * ahead) + dawn.rgb * (.30 * smoothstep(.35, 1., ahead) + .22 * pow(max(ahead, 0.), 24.));
    float left = 1.;
    vec3 sum = vec3(0.);
    for (int n = 0; n < STEPS && left > .02; n++) {
        float at = t0 + (float(n) + jitter) * leap;
        vec3 p = eye + d * at;
        p.xz -= i.instance.xy;
        float skirt, other;
        float dense = air(p, t, seed, skirt) * i.instance.w;
        if (dense < .0004) continue;
        float open = exp(-dense * leap);
        // The side toward the pale gap is lit, and the thin edges let light through.
        float shade = exp(-air(p + way * 9., t, seed, other) * 26.);
        vec3 lit = mix(vec3(.006, .008, .009), vec3(.060, .072, .075), skirt) + dawn.rgb * shade * (.05 + .20 * pow(max(ahead, 0.), 3.)) + dull * mix(.12, .5, skirt);
        for (int k = 0; k < 2; k++) {
            vec4 strike = k == 0 ? bolt : bolt2;
            if (strike.w > 0.) lit += strike.w * vec3(.62, .74, 1.) * .06 * shade;
        }
        // Up under the clouds it is as dark as they are.
        lit *= mix(1., .42, smoothstep(.25, .8, p.y / TOP));
        lit = mix(lit, dull * mix(1., .55, smoothstep(.25, .8, p.y / TOP)), 1. - exp(-at * .0006 * (1. + mood.y)));
        sum += left * (1. - open) * lit;
        left *= open;
    }
    u.color = sum;
    u.alpha = 1. - left;
}
