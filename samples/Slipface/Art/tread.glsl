// The print of a tire in the rut: lugs pressed deeper than the rest. The color holds how fresh and firm it is, and where it runs.
void surface(inout Surface s, SurfaceInput i) {
    float x = i.uv.x, y = i.uv.y, side = abs(x);
    float f = fract(y * 5.2 + side * side * .8 + (x > 0. ? .5 : 0.)), lug = smoothstep(.08, .18, f) * (1. - smoothstep(.55, .66, f)) * smoothstep(.03, .09, side);
    float edge = 1. - smoothstep(.78, 1., side + (noise2(i.position.xz * 7.) - .5) * .35);
    float near = 1. - smoothstep(10., 34., distance(i.position, cameraPosition()));
    float hold = i.instance.a * i.color.a * edge * near * smoothstep(.16, .42, noise2(i.position.xz * 1.7) + .15);
    // The flanks of a lug lean towards and away from the way of the wheel.
    float slope = (smoothstep(.08, .13, f) - smoothstep(.13, .18, f)) - (smoothstep(.55, .605, f) - smoothstep(.605, .66, f));
    vec3 along = normalize(vec3(i.color.r * 2. - 1., 0., i.color.g * 2. - 1.));
    vec3 tone = i.color.b < .2 ? vec3(.40, .255, .14) : i.color.b < .5 ? vec3(.10, .074, .052) : vec3(.56, .62, .70);
    s.baseColor = tone * mix(1.12, .62, lug);
    s.normal = normalize(i.normal + along * slope * .8);
    s.roughness = .9;
    s.metallic = 0.;
    s.alpha = hold * mix(.35, .75, max(lug, abs(slope)));
}
