// The print of a boot. The uv run across and along the sole in meters, the heel at the bottom. The instance carries how much
// snow lies there, how fresh the print is, and a number of its own.
float sole(vec2 p) {
    // Ball and heel, joined by a narrow arch. Less than zero is inside.
    p.x -= .006 * smoothstep(-.05, .1, p.y);
    float wide = mix(.030, .046, smoothstep(-.06, .055, p.y)) - .008 * smoothstep(.07, .14, p.y) - .009 * smoothstep(.055, .0, abs(p.y + .035));
    vec2 q = vec2(p.x, p.y - clamp(p.y, -.112 + wide * .8, .135 - wide));
    return length(q) - wide;
}

float dent(vec2 p, float own) {
    float ragged = (noise2(p * 95. + own * 40.) - .5) * .009 + (noise2(p * 260. + own * 70.) - .5) * .004;
    float d = sole(p) + ragged;
    float inside = smoothstep(.007, -.007, d);
    // Lugs of the sole press the floor of the print into bars.
    float bars = smoothstep(-.3, .3, sin(p.y * 330. + cos(p.x * 50.) * 1.2)) * smoothstep(-.006, -.014, d) * (1. - smoothstep(.0018, .006, fwidth(p.y)));
    float heel = smoothstep(.004, -.004, abs(p.y + .052) - .003);
    // What was pushed aside lies around it.
    float rim = exp(-pow((d - .013) / .011, 2.)) * (.45 + .9 * noise2(p * 60. + own * 13.));
    return -inside * (.030 - .0045 * bars * (1. - heel)) + rim * .009;
}

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
    return normalize(n - (u * slope.x + v * slope.y) * size);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    float snow = i.instance.r, fresh = i.instance.g, own = i.instance.b;
    const float e = .0022;
    float h = dent(p, own);
    vec2 slope = vec2(dent(p + vec2(e, 0.), own) - h, dent(p + vec2(0., e), own) - h) / e;
    s.normal = bent(i.normal, i.position, i.uv, clamp(slope, -2.2, 2.2) * mix(.25, 1., snow));
    float deep = smoothstep(.002, -.024, h), high = smoothstep(.0, .008, h);
    // The low sun does not reach into the print. Look along its way over the ground for a rim that stands higher.
    vec3 a = dFdx(i.position), b = dFdy(i.position);
    vec2 c = dFdx(i.uv), d = dFdy(i.uv);
    float turn = c.x * d.y - c.y * d.x;
    vec3 along = normalize((a * d.y - b * c.y) * sign(turn)), ahead = normalize((b * c.x - a * d.x) * sign(turn));
    vec3 sun = vec3(dot(sunward.xyz, along), dot(sunward.xyz, ahead), max(dot(sunward.xyz, i.normal), .02));
    float rise = sun.z / max(length(sun.xy), .001), shade = 0.;
    vec2 way = normalize(sun.xy + vec2(1e-5, 0.));
    for (int k = 1; k < 8; k++) {
        float l = .0055 * float(k);
        shade = max(shade, smoothstep(.0, .006, dent(p + way * l, own) - h - rise * l));
    }
    vec3 cold = mix(vec3(.74, .79, .87), vec3(.38, .47, .64), deep), earth = vec3(.075, .062, .052);
    s.baseColor = mix(earth, cold, snow) * mix(vec3(1.), vec3(.30, .38, .54), shade);
    s.occlusion = mix(1., .24, deep);
    s.roughness = mix(.95, .72, snow);
    s.metallic = 0.;
    float edge = smoothstep(.040, .012, sole(p));
    s.alpha = max(max(deep, high * .7), shade * .8) * edge * fresh * mix(.42, .92, snow);
}
