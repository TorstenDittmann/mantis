// The flame of a candle: a blue root, a dark wick, a body of gold that leans and tears at the tip.   instance: x how strong, y a number of its own
void unlit(inout Unlit u, SurfaceInput i) {
    float t = i.time * 1.9 + i.instance.y * 7., y = i.uv.y, strong = clamp(i.instance.x, 0., 3.);
    float x = (i.uv.x - .5) * 2. + (noise2(vec2(y * 2.2 - t * 1.6, t * .7)) - .5) * .9 * y * y + (noise2(vec2(y * 6. - t * 5., 3.)) - .5) * .35 * y * y * strong;
    float wide = .62 * sqrt(clamp(y * 1.25 + .02, 0., 1.)) * pow(clamp(1. - y, 0., 1.), .62) * 1.35, body = 1. - smoothstep(wide * .55, wide + .02, abs(x)), core = 1. - smoothstep(0., wide * .75 + .01, abs(x));
    float wick = smoothstep(.30, .02, length(vec2(x * 1.6, (y - .10) * 2.2))); vec3 c = mix(vec3(1.0, .24, .03), vec3(1., .62, .20), core) * (.7 + 1.5 * core * smoothstep(.95, .25, y));
    c = mix(c, vec3(.05, .10, .45), smoothstep(.16, .0, y) * .8) * (1. - .75 * wick); u.color = c * (.20 + .06 * strong); u.alpha = body * smoothstep(0., .05, y);
}
