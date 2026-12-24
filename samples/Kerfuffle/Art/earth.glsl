// Gravel, crumbs of soil and mown lawn, all without a picture. Grain holds how many pebbles, crumbs and blades there are.
float cell(vec2 p, out vec2 stone) {
    vec2 at = floor(p), inside = p - at;
    float near = 9.;
    stone = at;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            vec2 c = vec2(float(x), float(y));
            vec2 d = c + .15 + .7 * vec2(hash21(at + c), hash21(at + c + 71.3)) - inside;
            float far = dot(d, d);
            if (far < near) { near = far; stone = at + c; }
        }
    return sqrt(near);
}

float relief(vec2 p, vec4 kind) {
    vec2 stone;
    float d = cell(p * 2.3, stone);
    float here = step(hash21(stone + 5.), kind.x);
    float pebbles = here * sqrt(max(0., .16 - d * d)) * 2.;
    float crumbs = noise2(p * 5.1) * .5 + noise2(p * 12.7) * .3;
    float blades = noise2(p * vec2(17., 3.)) * .5 + noise2(p * vec2(4., 21.)) * .5;
    return pebbles * .11 + crumbs * kind.y * .1 + blades * kind.z * .1;
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    float far = smoothstep(14., 75., distance(i.position, cameraPosition()));
    // Vertex alpha turns path or soil into lawn.
    vec4 mixed = mix(grain, vec4(0., .2, 1., 0.), 1. - i.color.a);
    vec2 stone;
    float d = cell(p * 2.3, stone);
    float here = step(hash21(stone + 5.), mixed.x) * smoothstep(.42, .36, d);
    float tone = noise2(p * .35) * .5 + noise2(p * 1.7) * .3 + noise2(p * 6.) * .2;
    s.baseColor *= .68 + .64 * tone;
    vec3 pebble = mix(vec3(.5, .42, .33), vec3(.3, .27, .25), hash21(stone + 9.)) * (.75 + .5 * hash21(stone + 2.));
    s.baseColor = mix(s.baseColor, pebble, here * (1. - .6 * far));
    s.baseColor *= mix(1., .7 + .6 * noise2(p * vec2(17., 3.)), mixed.z * (1. - far));
    if (far < 1.) {
        const float e = .03;
        float h = relief(p, mixed);
        vec2 slope = vec2(relief(p + vec2(e, 0.), mixed) - h, relief(p + vec2(0., e), mixed) - h) / e;
        s.normal = normalize(i.normal - vec3(slope.x, 0., slope.y) * .8 * (1. - far));
    }
    s.roughness = mix(.94, .7, here);
    s.metallic = 0.;
    s.alpha = 1.;
}
