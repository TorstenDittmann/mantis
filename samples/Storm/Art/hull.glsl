// The ship's side: red plates with weld seams, a dark bottom, weed and salt at the waterline and rust under every opening.
// Lamps under the rail light it. UV is meters along the ship and above the waterline.
float line(float x, float every, float wide) { return 1. - smoothstep(wide * .5, wide, abs(fract(x / every + .5) - .5) * every); }

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    vec2 plate = floor(p / vec2(9.4, 2.35));
    float tone = hash21(plate + 3.7);
    float broad = noise2(p * vec2(.11, .25)) * .6 + noise2(p * vec2(.47, .9) + 9.) * .4;
    vec3 top = vec3(.36, .040, .014), bottom = vec3(.022, .026, .030);
    float wear = smoothstep(-.4, .3, p.y - .35 - .5 * noise2(vec2(p.x * .3, 1.)));
    vec3 c = mix(bottom, top, wear) * (.75 + .3 * tone + .35 * broad);
    // A white band below the rail, and three broad ones that lean aft behind the bow.
    float stripe = smoothstep(.06, .0, abs(p.y - 9.3) - .34);
    stripe = max(stripe, smoothstep(.2, -.2, abs(abs(p.x - .55 * p.y - 53.) - 5.5) - 1.6) * step(0., p.y));
    stripe = max(stripe, smoothstep(.2, -.2, abs(p.x - .55 * p.y - 53.) - 1.6) * step(0., p.y));
    c = mix(c, vec3(.50, .50, .47) * (.7 + .3 * broad), stripe);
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
    // The frames stand across the ship, so the plates lean toward her bow and her stern.
    vec3 along = normalize(vec3(hull.z, hulltop.y, hull.w));
    s.normal = normalize(i.normal + along * (.035 * cos(p.x * 6.2831853 / .78) * dent * smoothstep(9., 4., p.y)));
    float pool = .45 + .55 * pow(.5 + .5 * cos((p.x - 5.2) * 6.2831853 / 14.2), 2.);
    s.emissive = c * vec3(1., .80, .56) * (flood.x * 11. * pool * exp(-max(10.5 - p.y, 0.) / 6.));
}
