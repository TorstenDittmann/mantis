// The three displays on the bridge: a radar, a chart and the numbers of the ship. Each is a flag of this file.
// Data: the place on the map, then the heading as a direction. Instance: speed in knots, rudder, wind, power.
vec3 lit(vec3 c, SurfaceInput i) {
    // Pixels up close, and a dull shine on the glass.
    vec2 cell = fract(i.uv * 360.);
    float near = clamp(1. - length(fwidth(i.uv)) * 430., 0., 1.);
    c *= 1. - .3 * near * step(.78, max(cell.x, cell.y));
    return c * i.instance.w + vec3(.0018, .0021, .0022) + vec3(.03, .035, .036) * pow(1. - abs(dot(i.normal, i.view)), 3.);
}
float ring(float r, float at, float wide) { return smoothstep(wide, 0., abs(r - at)); }

// Seven bars make a digit. A blank is 10.
float digit(vec2 p, int n) {
    if (n > 9 || p.x < 0. || p.x > 1. || p.y < 0. || p.y > 1.8) return 0.;
    int bars[10] = int[10](119, 18, 93, 91, 58, 107, 111, 82, 127, 123);
    int on = bars[n];
    float d = 0.;
    vec2 q = p - vec2(.5, 0.);
    float side = abs(q.x);
    float flat0 = step(side, .30);
    if ((on & 64) != 0) d = max(d, flat0 * smoothstep(.11, .07, abs(p.y - .1)));
    if ((on & 8) != 0) d = max(d, flat0 * smoothstep(.11, .07, abs(p.y - .9)));
    if ((on & 1) != 0) d = max(d, flat0 * smoothstep(.11, .07, abs(p.y - 1.7)));
    float up = step(.16, p.y) * step(p.y, .84), down = step(.96, p.y) * step(p.y, 1.64);
    if ((on & 32) != 0) d = max(d, up * smoothstep(.11, .07, abs(p.x - .1)));
    if ((on & 16) != 0) d = max(d, up * smoothstep(.11, .07, abs(p.x - .9)));
    if ((on & 4) != 0) d = max(d, down * smoothstep(.11, .07, abs(p.x - .1)));
    if ((on & 2) != 0) d = max(d, down * smoothstep(.11, .07, abs(p.x - .9)));
    return d;
}
float number(vec2 p, float value, int places) {
    int v = int(abs(value) + .5), i = places - 1 - int(floor(p.x / 1.35));
    if (i < 0 || i >= places) return 0.;
    int q = v;
    for (int k = 0; k < i; k++) q /= 10;
    return digit(vec2(mod(p.x, 1.35), p.y), i > 0 && q == 0 ? 10 : q % 10);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 c = vec3(0.);
    float px = max(fwidth(i.uv.x), .001);
#ifdef MATERIAL_RADAR
    // The bow points up. The echo picture holds what the antenna sees, already turned that way.
    vec2 p = (i.uv - .5) * 2.08;
    float r = length(p), turn = atan(p.x, -p.y);
    c = vec3(.0012, .0045, .0035);
    if (r < 1.) {
        float beam = mod(i.time * 2.4, 6.2831853), age = mod(beam - turn + 6.2831853, 6.2831853) / 6.2831853;
        float fade = exp(-age * 2.1);
        vec2 at = p * .5 + .5;
        float back = texture(echo, at).r;
        // Rain and wave crests near the ship return a little too.
        float noise = hash21(floor(p * 90.) + floor((i.time * 2.4 - turn) / 6.2831853) * 7.);
        float sea0 = step(.93 - .10 * exp(-r * 3.) * mood.z, noise) * smoothstep(1., .1, r);
        c += vec3(.10, .75, .36) * fade * (back * (.7 + .6 * noise) * 1.35 + sea0 * .28);
        c += vec3(.02, .10, .06) * exp(-age * 26.);
        for (int k = 1; k < 5; k++) c += vec3(.015, .085, .055) * ring(r, float(k) * .25, px * 3.);
        c += vec3(.10, .10, .04) * smoothstep(px * 2.5, 0., abs(p.x)) * step(p.y, 0.);
        c += vec3(.5, .28, .06) * smoothstep(px * 3., 0., abs(dot(p, vec2(cos(i.instance.y), sin(i.instance.y))))) * step(0., dot(p, vec2(sin(i.instance.y), -cos(i.instance.y)))) * step(fract(r * 14.), .5);
        // The ship itself.
        c += vec3(.5, .5, .4) * step(abs(p.x), .012) * step(abs(p.y), .05);
    } else {
        c += vec3(.01, .06, .04) * ring(r, 1.015, px * 4.);
        float mark = abs(fract(turn / 6.2831853 * 36. + .5) - .5) / 36. * 6.2831853;
        c += vec3(.05, .20, .12) * smoothstep(px * 3., 0., mark) * step(r, 1.05);
    }
    // Range at the top.
    c += vec3(.12, .5, .3) * number((i.uv - vec2(.03, .03)) * vec2(34., 34.), 16., 2);
#endif
#ifdef MATERIAL_CHART
    // The chart moves under the ship, with the way ahead to the right.
    vec2 p = (i.uv - vec2(.28, .5)) * 1500.;
    vec2 at = i.data.xy + p;
    vec2 uv = (at - vec2(-400., -1400.)) / vec2(5600., 2800.);
    vec3 sheet = texture(picture, clamp(uv, 0., 1.)).rgb;
    c = sheet * .16;
    vec2 cell = abs(fract(at / 500. + .5) - .5) * 500.;
    c += vec3(.012, .02, .022) * smoothstep(5., 1., min(cell.x, cell.y));
    vec2 q = vec2(dot(p, i.data.zw), dot(p, vec2(-i.data.w, i.data.z)));
    float hull0 = step(abs(q.y), 16. * clamp((110. - q.x) / 60., 0., 1.)) * step(-104., q.x) * step(q.x, 104.);
    c = mix(c, vec3(.75, .20, .06), hull0);
    c += vec3(.5, .18, .05) * smoothstep(4., 1., abs(q.y)) * step(104., q.x) * step(q.x, 420.);
#endif
#ifdef MATERIAL_CONNING
    vec2 p = i.uv * vec2(2., 1.);
    c = vec3(.0016, .0022, .0030);
    float heading = mod(degrees(atan(i.data.w, i.data.z)) + 450., 360.);
    vec3 ink = vec3(.18, .62, .85);
    c += ink * number((p - vec2(.10, .16)) * 6.6, heading, 3);
    c += ink * number((p - vec2(1.22, .16)) * 6.6, i.instance.x, 2);
    c += vec3(.03, .06, .07) * (smoothstep(.006, .002, abs(p.y - .56)) + smoothstep(.006, .002, abs(p.x - 1.)) * step(p.y, .56));
    // The rudder as a bar from the middle, green to starboard and red to port.
    vec2 b = p - vec2(1., .77);
    float span = .82;
    c += vec3(.03, .05, .06) * step(abs(b.x), span) * step(abs(b.y), .085);
    c += (i.instance.y > 0. ? vec3(.08, .6, .2) : vec3(.7, .07, .04)) * step(0., b.x * sign(i.instance.y)) * step(abs(b.x), abs(i.instance.y) * span) * step(abs(b.y), .07);
    c += vec3(.4) * smoothstep(.008, .003, abs(fract(b.x / span * 2. + .5) - .5) / 2. * span) * step(abs(b.x), span + .01) * step(abs(b.y), .11);
#endif
    u.color = lit(c, i);
    u.alpha = 1.;
}
