// The skin of old hands, and of a throat. Red of the vertex says how open a place is, green is a nail above one half and how red the skin is below it.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    return normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y));
}
float cloud(vec2 p) { return .5 * noise2(p) + .27 * noise2(p * 2.1 + 7.) + .15 * noise2(p * 4.3 + 19.) + .08 * noise2(p * 8.9 + 31.); }
// Skin is a net of small diamonds, drawn long where it is thin.
float net(vec2 p) {
    p += .35 * vec2(noise2(p * .7), noise2(p * .7 + 5.));
    vec2 a = vec2(p.x + p.y, p.x - p.y) * .7, f = abs(fract(a + .35 * noise2(p * 1.7)) - .5);
    return smoothstep(.0, .16, min(.5 - f.x, .5 - f.y));
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    float open = i.color.r, mark = i.color.g, nail = smoothstep(.50, .58, mark), red = (1. - nail) * clamp(mark * 2.2, 0., 1.);
    float near = 1. - smoothstep(.35, 1.4, distance(i.position, cameraPosition()));
    float big = cloud(uv * 38.), mid = cloud(uv * 160.);
    vec3 c = tone.rgb * mix(1., .78 + .44 * big, .35 + .65 * tone.w) * (.93 + .14 * mid);
    c = mix(c, vec3(.52, .195, .135), red * mix(.30, .42, smoothstep(.1, .8, tone.w)));
    // Spots from the sun. A throat has seen less of it than a hand, and the fourth number of the tone says so.
    float spot = smoothstep(.62, .68, cloud(uv * 95. + 3.)) * (1. - red);
    c = mix(c, vec3(.235, .118, .060), .55 * spot * tone.w);
    // Veins shine through bluish.
    c = mix(c, vec3(.32, .25, .23), mix(.10, .35, tone.w) * smoothstep(.05, .0, abs(noise2(uv * vec2(75., 30.) + 2.) - .5)) * (1. - red));
    const float e = .00009;
    float h = net(uv * 900.), hx = net((uv + vec2(e, 0.)) * 900.), hy = net((uv + vec2(0., e)) * 900.);
    c *= mix(1., .86 + .14 * h, near);
    vec2 slope = vec2(hx - h, hy - h) * .85 * near * (1. - nail);
    // Nails are ridged, thick and a little yellow, with earth below the edge.
    float ridge = sin(uv.x * 5200.);
    vec3 horn = mix(vec3(.50, .335, .235), vec3(.60, .50, .34), smoothstep(.62, .90, mark));
    horn = mix(horn, vec3(.075, .048, .030), smoothstep(.955, .985, mark) * .8);
    c = mix(c, horn, nail);
    slope += vec2(ridge * .06 * near * nail, 0.);
    c.b += .33 * max(0., c.g - c.b); // the bake is too yellow in the sun
    s.baseColor = c * mix(vec3(.80, .67, .61), vec3(1.), smoothstep(0., .75, open));
    s.normal = bent(i.normal, i.position, uv, slope);
    s.roughness = mix(.56 - .10 * red + .10 * (mid - .5), .30, nail);
    s.metallic = 0.; s.snow = 0.; // It melts on them.
    s.occlusion = mix(.12, 1., open) * smoothstep(.02, .45, open);
    s.roughness = mix(.95, s.roughness, smoothstep(.02, .30, open));
}
