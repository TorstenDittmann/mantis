// Weathered copper. Verdigris collects on upward faces and runs down in streaks.
// patina.x sets the coverage of a material instance. Instance.Color.x scales it per draw.
// grain.x is the noise frequency in world units and grain.y the brushed roughness spread.
void surface(inout Surface s, SurfaceInput i) {
    float amount = clamp(patina.x * i.instance.x, 0., 1.);
    vec3 p = i.position * grain.x;
    float cloud = .55 * noise2(p.xz + p.y * .7) + .3 * noise2(p.zy * 2.3 + 4.1) + .15 * noise2(p.xy * 5.9);
    float streak = noise2(vec2(p.x * 2.6 + p.z * 1.9, p.y * .22));
    float up = clamp(i.normal.y * .5 + .5, 0., 1.);
    float exposure = .5 * cloud + .32 * up + .28 * streak;
    // Raise the waterline of the exposure field as coverage grows. Zero leaves bare metal.
    float level = mix(1.05, .22, amount);
    float mask = amount > 0. ? smoothstep(level - .04, level + .04, exposure) : 0.;
    float tarnish = amount > 0. ? smoothstep(level - .2, level - .02, exposure) * (1. - mask) : 0.;
    vec3 verdigris = mix(vec3(.07, .25, .19), vec3(.36, .6, .49), smoothstep(.3, .75, cloud));
    s.baseColor = mix(s.baseColor, vec3(.52, .27, .19), .7 * tarnish);
    s.baseColor = mix(s.baseColor, verdigris, mask);
    s.metallic = mix(s.metallic, 0., mask);
    // Fine brushing on bare metal, a chalky crust on the patina.
    float brushed = s.roughness * (1. + grain.y * (noise2(vec2(p.y * 24., p.x + p.z)) - .5));
    s.roughness = mix(brushed + .25 * tarnish, .74 + .16 * cloud, mask);
    s.occlusion *= 1. - .3 * mask * (1. - cloud);
}
