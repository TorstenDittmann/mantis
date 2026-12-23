// Forested foothills below, snow above. Snow stays where the rock is not too steep.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float rag = noise2(p.xz * .035) * .6 + noise2(p.xz * .11) * .4;
    // Ribs and gullies that the mesh is too coarse for.
    float d = 2.5, h = noise2(p.xz * .06);
    vec2 slope = vec2(noise2((p.xz + vec2(d, 0.)) * .06) - h, noise2((p.xz + vec2(0., d)) * .06) - h);
    s.normal = normalize(i.normal - vec3(slope.x, 0., slope.y) * 2.2 * smoothstep(20., 70., p.y));
    float up = s.normal.y;
    vec3 wood = mix(vec3(.035, .07, .03), vec3(.09, .12, .04), rag) * (.7 + .6 * noise2(p.xz * .7));
    vec3 rock = mix(vec3(.13, .12, .125), vec3(.27, .25, .25), rag);
    float bare = smoothstep(48., 92., p.y + 40. * (rag - .5));
    float snow = smoothstep(105., 150., p.y + 60. * (rag - .5)) * smoothstep(.3, .52, up + .25 * (rag - .5));
    s.baseColor = mix(mix(wood, rock, bare), vec3(.86, .89, .95), snow);
    s.roughness = mix(.95, .6, snow);
    s.metallic = 0.;
}
