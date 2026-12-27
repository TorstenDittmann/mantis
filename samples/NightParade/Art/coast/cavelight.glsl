// Light that is seen itself, in the cave of the diving women.   instance: x how strong it is
//   color.a below .75: a plane of one colour. Else the net that the water throws at the roof: cells with thick soft edges, in two tones, as with a wide brush.
vec2 spot(vec2 c) { return .5 + .42 * sin(vec2(dot(c, vec2(127.1, 311.7)), dot(c, vec2(269.5, 183.3))) * 1.7 + vec2(0., 2.)); }
void unlit(inout Unlit u, SurfaceInput i) {
    u.alpha = 1.; if (i.color.a < .75) { u.color = i.color.rgb * i.instance.x; return; }
    vec2 q = i.uv * .62; q += .07 * (vec2(noise2(i.uv * vec2(2.2, 5.)), noise2(i.uv * vec2(5., 2.2) + 7.)) - .5) + .30 * (vec2(noise2(i.uv * .7 + i.time * .11), noise2(i.uv * .7 + 9. - i.time * .09)) - .5);
    float a = 9., b = 9.; vec2 cell = floor(q); for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 c = cell + vec2(float(x), float(y)); vec2 s = spot(c); s += .22 * sin(i.time * (.35 + .3 * s.yx) + 6.3 * s); float d = length(c + s - q); if (d < a) { b = a; a = d; } else if (d < b) b = d; }
    // Laid with a wide brush: thick here, thin there, and lifted from the wall in between.
    float edge = b - a, big = smoothstep(.30, .72, noise2(i.uv * .21 + vec2(i.time * .05, 3.))), press = noise2(i.uv * .55 + vec2(4., i.time * .06)), dry = noise2(i.uv * vec2(1.1, 5.5) + 11.), lifts = smoothstep(.40, .66, noise2(i.uv * .85 + vec2(-i.time * .07, 21.)) + .22 * (dry - .5));
    float broad = mix(.20, .52, press), wide = smoothstep(broad, 0., edge + .05 * dry) * mix(.35, 1., lifts), core = smoothstep(broad * .62, broad * .06, edge + .045 * dry) * lifts;
    u.color = (vec3(.034, .150, .155) * wide + vec3(.085, .20, .185) * core * big) * (.25 + .75 * big) * i.color.rgb * i.instance.x;
}
