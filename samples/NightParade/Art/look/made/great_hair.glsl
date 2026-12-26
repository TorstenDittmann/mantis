// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The coat of the giant beasts. The map cuts out the hairs and varies them. Vertex color: x from charcoal (.1) to white (1), y a number of the tuft, z what it belongs to, w the way along it.
//   instance and data: a cut in the world. The part of w below one is how wide it is, the whole part how far the blood has run (40 is all the way)
// How much a place is gash (x) and blood that ran down (y), for a cut in the world.
vec2 cutAt(vec3 at, vec4 cut, float dice) {
    if (cut.w <= 0.) return vec2(0.);
    float wide = fract(cut.w), run = floor(cut.w) / 40.; vec3 d = at - cut.xyz; float lean = fract(wide * 977.);
    // The gash is long in one direction and narrow in the others.
    vec3 line = normalize(vec3(cos(lean * 6.28), .55, sin(lean * 6.28))); float l = dot(d, line); vec3 off = d - line * l; float gash = length(vec3(off.xz, off.y * 1.2)) / (wide * .42) + abs(l) / (wide * 1.5);
    float rough = soften(at.xz * 90. + at.y * 40.); float x = 1. - smoothstep(.75, 1.25, gash + .5 * (rough - .5));
    // Streams of their own length below it, thinner the further they get.
    float side = length(d.xz), down = -d.y, stream = soften(vec2(atan(d.z, d.x) * 5. + lean * 9., 3.)) * .6 + soften(at.xz * 45. + 7.) * .4, far = wide * (1. + run * 7. * stream * stream * 1.8);
    float y = smoothstep(-wide * .8, 0., down) * (1. - smoothstep(far * .7, far, down)) * (1. - smoothstep(wide * .75, wide * 1.5, side + .35 * wide * down / max(far, .001))) * smoothstep(.22, .42, stream + .25 * (dice - .5));
    float soaked = 1. - smoothstep(.9, 1.7, gash + .7 * (rough - .5)); return vec2(x, max(y, soaked * .8));
}

void detailed(inout Surface s, SurfaceInput i) {
    float one = s.baseColor.r, along = clamp(i.color.w, 0., 1.), dice = i.color.y, tone = (i.color.x - .1) / .9, part = floor(i.color.z), deep = fract(i.color.z) / .9;
    one = clamp(one / i.color.x, 0., 1.);
    vec3 black = mix(vec3(.006, .005, .0045), vec3(.022, .014, .010), one), grey = mix(vec3(.075, .066, .058), vec3(.21, .19, .165), one), white = mix(vec3(.20, .172, .135), vec3(.56, .51, .43), one);
    vec3 c = tone < .5 ? mix(black, grey, tone * 2.) : mix(grey, white, tone * 2. - 1.);
    // Darker and warmer at the root, bleached at the tip.
    c *= mix(vec3(.16, .12, .095), vec3(1.10, 1.07, 1.02), smoothstep(.02, .70, along)); c *= (.62 + .62 * dice) * mix(.30, 1.12, deep);
    // Mud dries in the tips on legs and fists.
    float mud = part > 2.5 ? smoothstep(.45, .8, along + .35 * dice - .15) * step(fract(dice * 5.3), .55) : 0.; c = mix(c, vec3(.052, .037, .026) * (.7 + .5 * one), mud * .75);
    // Blood clots the hair where the blade went in, and runs down from there.
    vec2 cut = max(cutAt(i.position, i.instance, dice), cutAt(i.position, i.data, dice)); float bled = clamp(max(cut.x, cut.y), 0., 1.);
    c = mix(c, mix(vec3(.085, .0045, .0035), vec3(.020, .0015, .0014), cut.x) * (.55 + .8 * one), bled * .96);
    s.baseColor = c; s.roughness = mix(mix(.50, .36, tone), .19, bled); s.metallic = 0.; s.specular = mix(mix(.10, .80, tone), .75, bled); s.occlusion = mix(.22, 1., smoothstep(0., .60, along)) * mix(.45, 1., deep);
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
