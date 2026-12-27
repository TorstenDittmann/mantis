//+ lib.glsl
// Where a fall lands: water that is beaten white, foam that drifts away from it and tears, and rings that run out to the walls. The texture coordinate is the way from the foot in metres, down the stream is +y. The instance's red is the time.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; float t = i.instance.r, r = length(p * vec2(.72, 1.)), pixel = distance(i.position, cameraPosition()) * .0011; vec2 away = p / max(length(p), .05);
    // Foam is carried off. Two copies of the pattern take turns, so that neither is ever pulled apart.
    vec2 flow = away * 1.1 * exp(-r * .30) + vec2(0., .45); float a = fract(t * .42), b = fract(t * .42 + .5), turn = abs(2. * a - 1.);
    vec2 q = p - flow * a * 2.4, k = p - flow * b * 2.4 + 31.7; float big = mix(cloud(q * 1.25), cloud(k * 1.25), turn), web = mix(abs(noise2(q * 3.7) - .5) + .5 * abs(noise2(q * 8.3) - .5), abs(noise2(k * 3.7) - .5) + .5 * abs(noise2(k * 8.3) - .5), turn) * 1.4;
    float boil = noise2(p * 5. + vec2(t * 5.3, -t * 4.1)) * .6 + noise2(p * 11. - vec2(t * 7.7, t * 6.9)) * .4, near = 1. - smoothstep(.35, 1.9, r), out_ = 1. - smoothstep(3.4, 6., r);
    // Bubbles thin out into a net, and the net into threads.
    float thick = near * (.75 + .7 * boil) + smoothstep(.36, .66, big + .30 * (1. - smoothstep(1., 4., r)) - .12) * (1. - smoothstep(.02, .34, web * smoothstep(1., 3.6, r) + .04)) * out_;
    float beat = r * 7.4 - t * 6.2 + 1.8 * cloud(p * .6 + 5.), ring = sin(beat) * smoothstep(.8, 1.6, r) * out_ * exp(-r * .22) * (1. - smoothstep(.1, .3, pixel)), foam = clamp(thick, 0., 1.);
    s.normal = normalize(vec3(0., 1., 0.) - vec3(away.x, 0., away.y) * .42 * cos(beat) * out_ * exp(-r * .22) + (1. - foam) * .10 * vec3(big - .5, 0., web - .3) + foam * .6 * vec3(boil - .5, 0., big - .5));
    s.baseColor = mix(vec3(.030, .050, .055) + vec3(.10, .12, .13) * max(ring, 0.) * max(ring, 0.), vec3(.80, .85, .87) * (.78 + .3 * boil), foam); s.roughness = mix(.08, .75, foam); s.metallic = 0.; s.specular = 1.; s.occlusion = 1.; s.wet = 0.; s.puddles = 0.; s.snow = 0.;
    s.alpha = clamp(max(foam * .96, (.34 + .62 * max(ring, 0.)) * out_ * smoothstep(.8, 1.4, r)), 0., 1.);
}
