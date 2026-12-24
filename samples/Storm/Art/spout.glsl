// A waterspout. One picture before the eye covers the whole column, and a march through the air finds its walls, its
// loose skirt of spray at the foot, and the funnel that opens into the clouds.
// Instance: the place on the map, a number that turns its shape, strength.
const float TOP = 430., WIDE = 140.;

// The column leans and snakes. It stands still at the water, where the ship meets it.
vec2 axis(float h, float t, float seed) {
    return vec2(sin(h * 9.2 + t * .55 + seed) - sin(t * .55 + seed), cos(h * 7.4 - t * .43 + seed * 2.) - cos(-t * .43 + seed * 2.)) * (9. + 26. * h);
}

// How thick the column is (x), how thick the spray around its foot is (y), and how far a rope stands out (z). q is the way from the axis.
vec3 air(vec3 p, vec2 q, float h, float wall, float t, float seed) {
    float r = length(q), turn = atan(q.y, q.x) / 6.2831853;
    // The walls turn quickly and rise. Ropes of cloud wind up around them.
    vec4 n = texture(billows, vec3(turn * 2. - t * .30 + p.y * .007, p.y * .0052 - t * .10, .3 + seed * .1));
    vec4 m = texture(billows, vec3(turn * 5. - t * .62 + p.y * .021, p.y * .013 - t * .25, .7 + r * .004));
    float edge = r / (wall * (.72 + .56 * n.r));
    float tube = smoothstep(1.12, .74, edge) * (.45 + 1.5 * n.g * m.r) + .22 * smoothstep(2.3, .9, edge) * m.r * m.r;
    tube *= smoothstep(1., .62, h + .08 * n.b);
    // Spray at the foot, torn off the water and thrown up in rings.
    vec4 s = texture(billows, vec3(turn * 3. - t * .34 + r * .012, p.y * .011 - t * .20, r * .016 + seed));
    float low = max(p.y, 0.) / (11. + 34. * s.r * s.r * s.r + 16. * m.g * smoothstep(44., 14., r));
    float skirt = exp(-low * low) * smoothstep(70., 20., r + 40. * s.g - 12.) * smoothstep(.32, .90, s.b + .45 * m.r);
    return vec3(tube * .24, skirt * (.07 + .09 * smoothstep(48., 18., r)), clamp(n.g * 1.1 + m.r * .9 - .45, 0., 1.));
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
    // The steps are short where the ray passes the axis and long far from it.
    float middle = -b / a;
    middle = -dot(from - axis(clamp((eye.y + d.y * middle) / TOP, 0., 1.), t, seed), d.xz) / a;
    middle = clamp(middle, t0, t1);
    const int STEPS = 30;
    float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + t * 7.31);
    vec2 way = vec2(cos(dawn.w), sin(dawn.w));
    float ahead = dot(normalize(d.xz), way);
    vec3 dull = mix(vec3(.060, .078, .084), vec3(.020, .027, .031), mood.x) * (.75 + .35 * ahead) + dawn.rgb * (.13 * smoothstep(.35, 1., ahead) + .20 * pow(max(ahead, 0.), 24.));
    float left = 1.;
    vec3 sum = vec3(0.);
    for (int n = 0; n < STEPS && left > .02; n++) {
        float k = (float(n) + jitter) / float(STEPS) * 2. - 1., span = k < 0. ? middle - t0 : t1 - middle;
        float at = middle + span * k * (.2 + .8 * abs(k)), leap = span * (.2 + 1.6 * abs(k)) * 2. / float(STEPS);
        vec3 p = eye + d * at;
        float h = clamp(p.y / TOP, 0., 1.), wall = 13. + 10. * h + 95. * pow(h, 4.) + 10. * exp(-max(p.y, 0.) / 14.);
        vec2 q = p.xz - i.instance.xy - axis(h, t, seed);
        if (dot(q, q) > (wall * 3. + 80.) * (wall * 3. + 80.)) continue;
        vec3 thick = air(p, q, h, wall, t, seed) * vec3(i.instance.w, i.instance.w, 1.);
        float dense = thick.x + thick.y;
        if (dense < .0004) continue;
        float open = exp(-dense * leap), spray = thick.y / dense;
        // The side toward the pale gap is lit. The heart is dark.
        float side = dot(q, way) / wall, shade = smoothstep(-.6, 1.5, side);
        vec3 lit = mix(dull * (.02 + .17 * thick.z), dull * .62 + dawn.rgb * .035, spray) + dawn.rgb * shade * mix(.010 + .050 * thick.z, .17, spray);
        for (int k = 0; k < 2; k++) {
            vec4 strike = k == 0 ? bolt : bolt2;
            if (strike.w > 0.) lit += strike.w * vec3(.62, .74, 1.) * (.03 + .06 * shade);
        }
        vec3 lamp = p - search.xyz;
        float far = length(lamp);
        lit += search.w * vec3(1., .97, .90) * (.05 + .10 * thick.z + .2 * spray) * smoothstep(searchway.w, 1. - (1. - searchway.w) * .3, dot(lamp / far, searchway.xyz)) / (1. + far * far * 1.1e-5);
        // Up under the clouds it is as dark as they are.
        float up = smoothstep(.25, .8, p.y / TOP);
        lit *= mix(1., .42, up);
        lit = mix(lit, dull * mix(1., .55, up), 1. - exp(-at * .00030 * (1. + mood.y)));
        sum += left * (1. - open) * lit;
        left *= open;
    }
    u.color = sum;
    u.alpha = 1. - left;
}
