// Light that is seen itself, in the cave of the diving women.   instance: x how strong it is
//   color.a below .75: a plane of one colour. Else the net that the water throws at the roof: cells with thick soft edges, in two tones, as with a wide brush.
vec2 spot(vec2 c) { return .5 + .42 * sin(vec2(dot(c, vec2(127.1, 311.7)), dot(c, vec2(269.5, 183.3))) * 1.7 + vec2(0., 2.)); }
void unlit(inout Unlit u, SurfaceInput i) {
    u.alpha = 1.; if (i.color.a < .75) { u.color = i.color.rgb * i.instance.x; return; }
    vec2 q = i.uv * .62; q += .07 * (vec2(noise2(i.uv * vec2(2.2, 5.)), noise2(i.uv * vec2(5., 2.2) + 7.)) - .5) + .30 * (vec2(noise2(i.uv * .7 + i.time * .11), noise2(i.uv * .7 + 9. - i.time * .09)) - .5);
    float a = 9., b = 9.; vec2 cell = floor(q); for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 c = cell + vec2(float(x), float(y)); vec2 s = spot(c); s += .22 * sin(i.time * (.35 + .3 * s.yx) + 6.3 * s); float d = length(c + s - q); if (d < a) { b = a; a = d; } else if (d < b) b = d; }
    float edge = b - a, big = smoothstep(.30, .72, noise2(i.uv * .21 + vec2(i.time * .05, 3.))), wide = smoothstep(.24, .15, edge), core = smoothstep(.085, .045, edge);
    u.color = (vec3(.030, .145, .150) * wide + vec3(.20, .42, .36) * core * big) * (.25 + .75 * big) * i.color.rgb * i.instance.x;
}
