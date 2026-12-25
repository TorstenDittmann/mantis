// The channel beside the street of Momiji: clear water over dark stones in the morning, red in long threads when the dyers rinse.
//   UV: metres along the channel, 0 to 1 across
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = vec2(i.uv.x, i.uv.y * .62); float t = i.time, edge = min(i.uv.y, 1. - i.uv.y), run = .55 * (1. - pow(1. - min(edge * 2.6, 1.), 3.)) + .10;
    vec2 a = vec2(q.x * 2.2 + t * run * 2.2, q.y * 9.), b = vec2(q.x * 5.1 + t * run * 6.3, q.y * 17. + 4.);
    float e = .02, h = noise2(a) + .4 * noise2(b), hx = noise2(a + vec2(e * 2.2, 0.)) + .4 * noise2(b + vec2(e * 5.1, 0.)), hy = noise2(a + vec2(0., e * 9.)) + .4 * noise2(b + vec2(0., e * 17.));
    vec3 n = normalize(vec3((h - hx) * .55, 1., (h - hy) * .20));
    // The dye runs in threads that wind and fray.
    float wind = q.y * 11. + 1.6 * noise2(vec2(q.x * .55 + t * .28, q.y * 1.5)) + .7 * noise2(vec2(q.x * 1.9 + t * .7, q.y * 5.)), thread = smoothstep(.25, .85, noise2(vec2(wind, q.x * .23 + t * .10)) + .30 * noise2(vec2(wind * 3.1, q.x * .8 + t * .4)));
    // Only below the dyers' yard, and gone before the gate. Above it the water is clear.
    thread *= smoothstep(21.5, 19.8, i.uv.x) * smoothstep(5.5, 15., i.uv.x);
    float stone = .55 + .75 * noise2(q * 7.) * noise2(q * 19. + 3.); vec3 bed = vec3(.020, .013, .010) * stone;
    s.baseColor = mix(bed, vec3(.052, .003, .003), thread * .62); s.metallic = 0.; s.roughness = .10; s.specular = .16; s.occlusion = .30 * mix(.45, 1., smoothstep(0., .16, edge)); s.normal = n; s.alpha = 1.;
}
