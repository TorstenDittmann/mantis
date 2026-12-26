// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// A ring that a step sends over dark water, seen by the light from below. A flat sheet from -1 to 1 in uv.
//   instance: x how wide it is in metres, y how strong it still is, z whose it is (0 yours, 1 its own), w how much brighter it flares when it arrives
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float outer = i.instance.x * 1.04, wide = (outer - .25) / 1.04, r = length(p) * outer, a = atan(p.y, p.x);
    // A swell that lifts: its back is dark, its brow holds a thin and broken shine. Two lower ones follow it. Water is never quite round.
    float bend = .06 * sin(a * 3. + wide) + .035 * sin(a * 7. - wide * 2.), d = r - wide + bend * smoothstep(.3, 2., wide), w = .10 + .006 * wide, left = i.instance.y;
    float two = smoothstep(.4, .9, wide), three = smoothstep(.9, 1.5, wide), lift = 0., back = 0.;
    for (int k = 0; k < 3; k++) { float at = d + float(k) * .40, much = k == 0 ? 1. : k == 1 ? .5 * two : .25 * three; lift += much * exp(-pow((at - .05) / (w * .32), 2.)); back += much * exp(-pow((at + w * .75) / (w * .85), 2.)); }
    float broken = smoothstep(.22, .78, .65 * soften(vec2(a * (3. + wide * 1.6), wide * 1.1)) + .35 * soften(vec2(a * (9. + wide * 5.), wide * 2.3))); lift *= .15 + .85 * broken; float shine = lift * left, dark = back * left * .55; if (shine + dark < .012) discard;
    vec2 out_ = normalize(p + 1e-5); s.normal = normalize(vec3(0., 1., 0.) + vec3(out_.x, 0., out_.y) * (.35 * lift - .25 * back));
    vec3 yours = vec3(.42, .95, .82), own = vec3(.95, .62, .34); vec3 c = mix(yours, own, i.instance.z); float share = shine / (shine + dark + 1e-4), flare = i.instance.w, mine = 1. - .55 * i.instance.z;
    s.baseColor = mix(vec3(.004, .012, .012), c * .22, share); s.metallic = 0.; s.roughness = .10; s.specular = .5; s.emissive = c * shine * (.0024 + .012 * flare) * mine; s.alpha = clamp(shine * (.30 + .4 * flare) * mine + dark * .42, 0., .8); s.occlusion = 1.; s.snow = 0.; s.translucency = vec3(0.);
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
