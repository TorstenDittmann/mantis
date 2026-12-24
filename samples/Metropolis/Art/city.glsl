// Scanned-looking dirt over the buildings' own pictures, and lamps that come on with the evening.
// instance.rgb shifts a building's color a little, instance.w is its seed.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    bool wall = abs(n.y) < .5;
    float along = abs(n.x) > abs(n.z) ? i.position.z : i.position.x, up = i.position.y, seed = i.instance.w * 37.;
    float glow = max(max(s.emissive.r, s.emissive.g), s.emissive.b);
    float cloud = noise2(vec2(along, up) * .23 + seed), patches = noise2(vec2(along, up) * 1.3 + seed), fine = noise2(vec2(along, up) * 9.);
    vec3 base = s.baseColor * i.instance.rgb;
    if (wall) {
        // Rain draws soot down from every ledge.
        float run = noise2(vec2(along * 5.3 + seed, up * .16)) * noise2(vec2(along * 1.1, up * .4 + seed));
        float streak = smoothstep(.22, .6, run) * (.45 + .55 * cloud);
        float foot = 1. - smoothstep(0., 2.2 + 1.5 * cloud, up);
        float dirt = clamp(.75 * streak + .45 * foot * (.4 + patches) + .3 * smoothstep(.55, .85, patches), 0., 1.) * grime.x;
        base = mix(base, base * vec3(.42, .38, .33) + vec3(.012, .01, .008), dirt * (1. - s.metallic * .5));
        base *= .9 + .2 * fine;
        s.roughness = mix(s.roughness, .85, dirt * .7);
    } else {
        base *= .65 + .35 * patches;
    }
    // Windows mirror the sky only. Traced reflections flicker on so many small upright panes.
    if (wall) s.roughness = max(s.roughness, .34);
    s.baseColor = base;
    // Floodlights at the foot of the broadcast tower.
    if (grime.w < 0.) {
        s.emissive = base * dusk.x * dusk.w * grime.z;
        return;
    }
    // Windows light up one after another. Signs are always on, and shine by night.
    vec2 cell = floor(vec2(along * .4, up * .31) + seed);
    float when = hash21(cell), lit = smoothstep(when * .75, when * .75 + .2, dusk.x);
    s.emissive *= dusk.w * mix(grime.y, grime.z, dusk.x) * mix(1., .25 + 1.1 * lit, step(5., up) * grime.w);
}
