// The roots that she sends over the floor, and those that hold her in the wall, painted: dark bark, pale where it grows, with the sap close under it.
//   color    R how much light reaches the place, G how thin and pale it is, B 1 for the old wood of the hollow
//   instance x how bright the sap runs, y how far it has dried out, z where along the root this piece lies, w 1 at the tip
//= HAND vec4(1., 5., .7, .14) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = vec2(i.uv.x + i.instance.z, i.uv.y); float dry = i.instance.y, tip = max(i.instance.w, i.color.g), old = i.color.b, up = smoothstep(-.4, .9, normalize(i.normal).y), long_ = noise2(vec2(uv.x * 2.2, uv.y * mix(24., 13., old))), big = noise2(uv * vec2(1.4, 4.));
    vec3 c = mix(mix(vec3(.034, .022, .030), vec3(.270, .150, .095), .45 * long_ + .60 * up), mix(vec3(.060, .030, .034), vec3(.350, .180, .110), .55 * long_ + .45 * big), old); c = mix(c, mix(vec3(.420, .310, .230), vec3(.740, .620, .440), up), smoothstep(.25, .60, tip + .25 * (big - .5)));
    // The bark opens in long cracks, and in them it runs.
    float crack = smoothstep(.33, .23, long_) * (1. - tip), hot = max(crack * (.55 + .45 * big), .05 * tip) * i.instance.x * (1. - dry); s.emissive = vec3(1., .33, .055) * hot + vec3(.9, .50, .18) * hot * hot * hot * .7;
    c = mix(c, vec3(dot(c, vec3(.4, .45, .15))) * vec3(1.12, 1.02, .96), dry * .85); s.baseColor = c * mix(vec3(.42, .34, .46), vec3(1.), i.color.r); s.roughness = mix(.75, .92, dry); s.metallic = 0.; s.occlusion = mix(.4, 1., i.color.r); s.translucency = vec3(0.); s.snow = 0.; s.alpha = 1.;
}
