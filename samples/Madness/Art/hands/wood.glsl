// The ash shaft of a tool: long grain with open pores, dark and smooth where mittens hold it, grey where only weather was.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float held = smoothstep(.45, .8, i.color.b); vec2 across = p.xz + .0035 * vec2(noise2(vec2(p.y * 7., 1.)), noise2(vec2(p.y * 6., 8.)));
    // The rings of the tree cut the shaft at a flat angle, so that they run along it as long flames.
    float rings = fract(across.x * 330. + across.y * 90. + .9 * noise2(vec2(p.y * 5., across.x * 60.))), late = smoothstep(.55, .95, rings) * smoothstep(1., .96, rings);
    float around = atan(p.x, p.z), fibre = noise2(vec2(around * 26., p.y * 38.)) * .6 + noise2(vec2(around * 60., p.y * 90.)) * .4, pore = smoothstep(.66, .80, noise2(vec2(around * 44., p.y * 60. + 3.))) * late, broad = noise2(vec2(around * 1.5, p.y * 11.));
    vec3 wood = mix(vec3(.42, .285, .155), vec3(.255, .150, .070), late * .8) * mix(.86, 1.12, fibre); wood = mix(wood, vec3(.27, .245, .21) * mix(.8, 1.15, fibre), (1. - held) * smoothstep(.35, .75, broad) * .55); wood = mix(wood, wood * vec3(.52, .44, .38), held * .75); wood *= 1. - .6 * pore;
    // Knocks from rock, and dirt in them.
    float knock = smoothstep(.76, .84, noise2(vec2(around * 5., p.y * 46. + 11.))) * (1. - held); wood *= 1. - .45 * knock;
    s.baseColor = wood; s.metallic = 0.; s.roughness = clamp(mix(.68, .42, held) + .12 * (fibre - .5) + .15 * pore, .2, .95); s.occlusion = i.color.r;
    float frost = i.instance.x, lies = smoothstep(1.1 - frost * .55, 1.4 - frost * .55, .5 * broad + .45 * (i.normal.y * .5 + .5) + .35 * fibre); s.baseColor = mix(s.baseColor, vec3(.7, .76, .82), lies * .8); s.roughness = mix(s.roughness, .7, lies);
}
