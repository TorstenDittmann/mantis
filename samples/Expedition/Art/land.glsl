// Mountains far away: rock, and snow on what is not too steep.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float wide = noise2(p.xz * .006) * .6 + noise2(p.xz * .019 + 7.) * .4;
    float middle = noise2(p.xz * .05 + p.y * .03) * .6 + noise2(p.xy * .13 + p.z * .07) * .4;
    float steep = 1. - i.normal.y;
    float snow = smoothstep(.0, .22, (p.y + 20.) * .0022 + .42 - steep * 1.7 + (wide - .5) * .5 + (middle - .5) * .6);
    vec3 stone = mix(vec3(.07, .072, .08), vec3(.19, .175, .16), middle);
    s.baseColor = mix(stone, vec3(.68, .73, .81), snow);
    s.roughness = .92;
    s.metallic = 0.;
}
