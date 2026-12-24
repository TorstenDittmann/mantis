// The ship's side: plates with weld seams, a red bottom, weed and salt at the waterline, rust under every opening, and
// the name at the bow and the stern. UV is meters along the ship and above the waterline.
float line(float x, float every, float wide) { return 1. - smoothstep(wide * .5, wide, abs(fract(x / every + .5) - .5) * every); }

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    vec2 plate = floor(p / vec2(9.4, 2.35));
    float tone = hash21(plate + 3.7);
    float broad = noise2(p * vec2(.11, .25)) * .6 + noise2(p * vec2(.47, .9) + 9.) * .4;
    vec3 top = vec3(.018, .034, .052), bottom = vec3(.115, .018, .012);
    float wear = smoothstep(-.4, .3, p.y - .35 - .5 * noise2(vec2(p.x * .3, 1.)));
    vec3 c = mix(bottom, top, wear) * (.75 + .3 * tone + .35 * broad);
    // Two white bands along the side.
    c = mix(c, vec3(.42, .43, .41) * (.7 + .3 * broad), smoothstep(.04, .0, abs(p.y - 9.55) - .14));
    float seam = max(line(p.x, 9.4, .05), line(p.y, 2.35, .045));
    // Frames show through the plates where the sea has pushed them in.
    float dent = sin(p.x * 6.2831853 / .78);
    // Rust runs down from the scuppers and from the seams.
    float run = noise2(vec2(p.x * 2.1, p.y * .16)) * noise2(vec2(p.x * 9., p.y * .5 + 4.));
    float from = smoothstep(.93, .99, noise2(vec2(floor(p.x / 2.2) * 7.7, 2.))) + .5;
    float rust = smoothstep(.34, .72, run * (1. + .5 * from) + .22 * seam * noise2(p * 3.) + .12 * smoothstep(3., .0, abs(p.y - .5)));
    vec3 iron = mix(vec3(.12, .045, .018), vec3(.24, .11, .045), noise2(p * vec2(7., 3.)));
    c = mix(c, iron, rust * .8);
    float weed = smoothstep(.9, -.6, p.y + .8 * noise2(vec2(p.x * 1.7, 0.)));
    c = mix(c, vec3(.022, .030, .014), weed * .55 * noise2(p * vec2(2.3, .8)));
    s.baseColor = c;
    s.roughness = mix(.42 + .25 * broad, .85, rust);
    vec3 along = normalize(dFdx(i.position) * dFdy(p.y) - dFdy(i.position) * dFdx(p.y) + 1e-9);
    s.normal = normalize(i.normal + along * (.035 * cos(p.x * 6.2831853 / .78) * dent * smoothstep(9., 4., p.y)));
}
