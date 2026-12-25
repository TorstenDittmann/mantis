// Old bone and shell. UV is in metres. The instance colour holds no colour: how pale it is, how much earth lies on it, and a number of its own.
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal);
    float pale = i.instance.r, dust = i.instance.g, id = i.instance.b * 97., away = distance(p, cameraPosition()), close = 1. - smoothstep(1.2, 4., away);
    vec2 uv = p.xz * 1.3 + p.y * vec2(.7, 1.1) + id;
    float macro = cloud(uv * 7.), fine = noise2(uv * 90.), pore = noise2(uv * 260.);
    // Cracks run along it, and dark earth sits in them.
    float crack = smoothstep(.05, .0, abs(cloud(uv * vec2(4., 22.)) - .5)) * smoothstep(.4, .7, macro + .15);
    vec3 color = mix(vec3(.13, .085, .045), vec3(.36, .30, .21), clamp(pale * .8 + .5 * (macro - .4) + .12 * fine, 0., 1.));
    color = mix(color, vec3(.03, .02, .012), crack * .8);
    color *= mix(1., .75 + .4 * pore, close);
    // Lime has dripped on what looks up, and earth clings to what looks down.
    float lies = dust * smoothstep(.25, .9, n.y + .5 * (macro - .5)), below = smoothstep(-.1, -.8, n.y + .3 * (macro - .5));
    color = mix(color, vec3(.27, .25, .21) * (.7 + .4 * fine), lies * .7);
    color = mix(color, vec3(.05, .035, .02), below * .75);
    s.baseColor = color * mix(.30, 1., smoothstep(.5, 5., away));
    vec3 u = abs(n.y) > .8 ? vec3(1., 0., 0.) : normalize(cross(vec3(0., 1., 0.), n)), v = cross(n, u);
    float e = .003, k = .22 * close;
    s.normal = normalize(n + k * (u * (noise2((uv + vec2(e, 0.)) * 90.) - fine) + v * (noise2((uv + vec2(0., e)) * 90.) - fine)) - .25 * crack * u * close);
    s.roughness = clamp(mix(.38 + .35 * fine, .9, max(lies, below)), .2, 1.);
    s.metallic = 0.;
    s.occlusion *= 1. - .5 * below;
    s.alpha = 1.;
}
