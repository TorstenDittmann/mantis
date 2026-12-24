// How much a place is gash (x) and blood that ran down (y), for a cut in the world.
vec2 cutAt(vec3 at, vec4 cut, float dice) {
    if (cut.w <= 0.) return vec2(0.);
    float wide = fract(cut.w), run = floor(cut.w) / 40.; vec3 d = at - cut.xyz; float lean = fract(wide * 977.);
    // The gash is long in one direction and narrow in the others.
    vec3 line = normalize(vec3(cos(lean * 6.28), .55, sin(lean * 6.28))); float l = dot(d, line); vec3 off = d - line * l; float gash = length(vec3(off.xz, off.y * 1.2)) / (wide * .42) + abs(l) / (wide * 1.5);
    float rough = noise2(at.xz * 90. + at.y * 40.); float x = 1. - smoothstep(.75, 1.25, gash + .5 * (rough - .5));
    // Streams of their own length below it, thinner the further they get.
    float side = length(d.xz), down = -d.y, stream = noise2(vec2(atan(d.z, d.x) * 5. + lean * 9., 3.)) * .6 + noise2(at.xz * 45. + 7.) * .4, far = wide * (1. + run * 7. * stream * stream * 1.8);
    float y = smoothstep(-wide * .8, 0., down) * (1. - smoothstep(far * .7, far, down)) * (1. - smoothstep(wide * .75, wide * 1.5, side + .35 * wide * down / max(far, .001))) * smoothstep(.22, .42, stream + .25 * (dice - .5));
    float soaked = 1. - smoothstep(.9, 1.7, gash + .7 * (rough - .5)); return vec2(x, max(y, soaked * .8));
}
