// The stone of the histories: the dark, dense stone of the best band, but fresh from the chisel, with the paint still on it.
//   up    how far a place stands out, 1 where hands have rubbed it until it shone
//   open  how much light reaches it, 0 deep in a cut
struct Work { vec3 tone; float sheen; vec2 slope; };
Work stonework(vec2 p, float up, float open, float close) {
    Work w; vec2 bent = p + .10 * vec2(noise2(p * 2.3 + 3.), noise2(p * 2.3 + 9.)); float cloud = noise2(bent * vec2(1.6, 4.)) * .6 + noise2(bent * vec2(5., 13.)) * .4, speck = noise2(p * 210.);
    w.tone = mix(vec3(.105, .118, .118), vec3(.235, .222, .185), cloud) * (.84 + .32 * speck * close);
    float vein = abs(noise2(bent * 3.1 + 20.) + .35 * noise2(bent * 9. + 4.) - .68); w.tone = mix(w.tone, vec3(.40, .38, .33), .45 * smoothstep(.012, .002, vein) * smoothstep(.45, .65, noise2(p * 1.3 + 60.)));
    float rust = smoothstep(.52, .80, noise2(p * .9 + 40.) * .7 + noise2(p * 7. + 2.) * .3); w.tone *= mix(vec3(1.), vec3(1.35, .92, .60), rust * .7);
    // The point chisel went over everything in short strokes, each patch in its own direction.
    float turn = 6.2832 * floor(noise2(p * 1.7 + 11.) * 7.) / 7.; vec2 a = vec2(cos(turn), sin(turn)), b = vec2(-a.y, a.x); vec2 s = vec2(dot(p, a) * 7., dot(p, b) * 62.); float e = .35, here = noise2(s), next = noise2(s + vec2(0., e)); float cut = (1. - .85 * up) * close;
    w.slope = b * (next - here) / e * .75 * cut + (vec2(noise2(p * 210. + vec2(.8, 0.)), noise2(p * 210. + vec2(0., .8))) - speck) * .18 * close * (1. - .7 * up); w.tone *= 1. - .22 * cut * (1. - here);
    w.sheen = up * (.55 + .45 * noise2(p * 6. + 30.)); w.tone *= mix(.45, 1.12, open) * mix(.85, 1.12, up); return w;
}
// Red earth, verdigris and ochre, thin enough for the stone to show through, worn off where hands and water passed.
const vec3 RED = vec3(.29, .046, .022), GREEN = vec3(.040, .150, .125), OCHRE = vec3(.40, .215, .045), BONE = vec3(.46, .42, .33);
void painted(inout Work w, vec3 color, float much, vec2 p, float worn) {
    float left = noise2(p * 5. + 70.) * .5 + noise2(p * 21. + 5.) * .3 + noise2(p * 90.) * .2; much *= smoothstep(worn * .62, worn * .62 + .16, left + .02); w.tone = mix(w.tone, color * (.55 + 2.2 * dot(w.tone, vec3(.6))), much); w.sheen *= 1. - .6 * much;
}
// The skin's own two directions, from how its UV runs over the picture.
vec3 tilted(vec3 n, vec3 at, vec2 uv, vec2 slope) {
    vec3 x = dFdx(at), y = dFdy(at); vec2 u = dFdx(uv), v = dFdy(uv); float d = u.x * v.y - u.y * v.x; if (abs(d) < 1e-12) return n;
    vec3 t = (x * v.y - y * u.y) / d, b = (y * u.x - x * v.x) / d; t = normalize(t - n * dot(t, n) + 1e-6); b = normalize(b - n * dot(b, n) + 1e-6); return normalize(n - t * slope.x - b * slope.y);
}
