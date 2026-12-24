// A round instrument with a needle. The vertex color holds its number. The instance holds the first four values, from -1 to 1, and the data two more and the power.
void unlit(inout Unlit u, SurfaceInput i) {
    float number = floor(i.color.r * 8.);
    float value = number < 4. ? i.instance[int(number)] : i.data[int(number) - 4];
    vec2 p = i.uv * 2. - 1.;
    float r = length(p), turn = atan(p.x, -p.y), wide = fwidth(p.x) * 1.2;
    const float SPAN = 2.2;
    vec3 c = vec3(.0035, .0040, .0045);
    // Marks around the rim, red at the ends of the scale.
    float inside = step(abs(turn), SPAN + .02);
    float small = abs(fract(turn / SPAN * 10. + .5) - .5) / 10. * SPAN * r, big = abs(fract(turn / SPAN * 2. + .5) - .5) / 2. * SPAN * r;
    float mark = smoothstep(.012 + wide, .012, small) * step(.80, r) * step(r, .92);
    mark = max(mark, smoothstep(.02 + wide, .02, big) * step(.70, r) * step(r, .92));
    float ends = smoothstep(.72, .74, abs(turn) / SPAN) * smoothstep(.02, .0, abs(r - .955) - .015) * inside;
    vec3 ink = vec3(.36, .30, .19);
    c += ink * mark * inside + vec3(.6, .05, .02) * ends;
    float a = clamp(value, -1.05, 1.05) * SPAN;
    vec2 way = vec2(sin(a), -cos(a));
    float along = dot(p, way), across = abs(dot(p, vec2(way.y, -way.x)));
    float needle = smoothstep(wide, 0., across - .028 * (1. - along * .75)) * step(-.18, along) * step(along, .80);
    c = mix(c, vec3(.95, .42, .10), needle);
    c = mix(c, vec3(.02), smoothstep(.10 + wide, .10, r));
    // The lamp in the case lights the lower half more.
    c *= (.55 + .45 * smoothstep(-1., 1., p.y)) * i.data.w;
    u.color = c + vec3(.05, .055, .06) * pow(1. - abs(dot(i.normal, i.view)), 4.);
    u.alpha = 1.;
}
