// A ring that a step sends over dark water, seen by the light from below. A flat sheet from -1 to 1 in uv.
//   instance: x how wide it is in metres, y how strong it still is, z whose it is (0 yours, 1 its own), w how much brighter it flares when it arrives
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float outer = i.instance.x * 1.04, wide = (outer - .25) / 1.04, r = length(p) * outer, a = atan(p.y, p.x);
    // One crest, and two thinner ones that follow it. Water is never quite round.
    float bend = .05 * sin(a * 3. + wide) + .03 * sin(a * 7. - wide * 2.), d = r - wide + bend * smoothstep(.3, 2., wide), w = .035 + .0055 * wide;
    float crest = exp(-d * d / (w * w)), second = .5 * exp(-pow(d + .22, 2.) / (w * w * .8)), third = .25 * exp(-pow(d + .42, 2.) / (w * w * .7)), broken = .55 + .45 * noise2(vec2(a * 9., wide * 1.5)) + .25 * noise2(vec2(a * 31., wide));
    float h = (crest + second * smoothstep(.3, .6, wide) + third * smoothstep(.6, .9, wide)) * broken * i.instance.y; if (h < .012) discard;
    vec2 out_ = normalize(p + 1e-5); float slope = -2. * d / w * crest * .30; s.normal = normalize(vec3(0., 1., 0.) + vec3(out_.x, 0., out_.y) * slope);
    vec3 yours = vec3(.42, .95, .82), own = vec3(.95, .62, .34); vec3 c = mix(yours, own, i.instance.z); s.baseColor = c * .25; s.metallic = 0.; s.roughness = .12; s.specular = .5; s.emissive = c * h * (.006 + .034 * i.instance.w); s.alpha = clamp(h * (.42 + .5 * i.instance.w), 0., .9); s.occlusion = 1.; s.snow = 0.; s.translucency = vec3(0.);
}
