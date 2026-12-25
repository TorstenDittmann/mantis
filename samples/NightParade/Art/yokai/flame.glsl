// The flame of a candle: a blue root, a dark wick, a body of gold that leans and tears at the tip.   instance: x how strong, y a number of its own
void unlit(inout Unlit u, SurfaceInput i) {
    float t = i.time * 1.9 + i.instance.y * 7., y = i.uv.y, strong = clamp(i.instance.x, 0., 3.);
    float x = (i.uv.x - .5) * 2. + (noise2(vec2(y * 2.2 - t * 1.6, t * .7)) - .5) * .9 * y * y + (noise2(vec2(y * 6. - t * 5., 3.)) - .5) * .35 * y * y * strong;
    float wide = .62 * sqrt(clamp(y * 1.25 + .02, 0., 1.)) * pow(clamp(1. - y, 0., 1.), .62) * 1.35, body = 1. - smoothstep(wide * .55, wide + .02, abs(x)), core = 1. - smoothstep(0., wide * .75 + .01, abs(x));
    float tongue = step(9., i.instance.y), wick = (1. - tongue) * smoothstep(.30, .02, length(vec2(x * 1.6, (y - .10) * 2.2))); vec3 c = mix(vec3(1.0, .24, .03), vec3(1., .62, .20), core) * (.7 + 1.5 * core * smoothstep(.95, .25, y));
    if (tongue > .5) {
        // Fire that licks out of the tear: strands that climb over each other, open between them, red where they are thin.
        // Widest where it is out in the open, and torn into points at the end.
        wide = .95 * smoothstep(-.10, .45, y) * pow(clamp(1. - y, 0., 1.), .55) + .05;
        float a = noise2(vec2(x * 2.6 + 3., y * 5. - t * 3.4)), b = noise2(vec2(x * 6.5 - 1., y * 11. - t * 6.)), strand = smoothstep(.20 + .16 * y, .56 + .16 * y, a * .7 + b * .45 + .22 * (1. - abs(x) / (wide + .05)));
        float edge = 1. - smoothstep(wide * .25, wide * .95 + .02, abs(x) + .30 * (b - .5) * (.4 + y)), hot = strand * edge * (1. - .45 * y) * smoothstep(.75, .1, abs(x) / (wide + .05));
        u.color = mix(vec3(.85, .10, .012), vec3(1., .52, .13), smoothstep(.15, .75, hot)) * (.020 + .060 * hot * hot) * (.7 + .3 * strong); u.alpha = strand * edge * smoothstep(0., .10, y) * smoothstep(1., .90, y); return;
    }
    c = mix(c, vec3(.05, .10, .45), smoothstep(.16, .0, y) * .8 * (1. - tongue)) * (1. - .75 * wick); u.color = c * (.20 + .06 * strong); u.alpha = body * smoothstep(0., .05, y);
}
