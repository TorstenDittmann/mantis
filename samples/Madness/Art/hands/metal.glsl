// Nickel plate that has seen an expedition: scratched along its ribs, with brass where hands have worn it through and dirt between.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float open = i.color.r, bend = i.color.g * 2. - 1., turn = atan(p.x, p.y), fine = noise2(vec2(turn * 40., p.z * 900.)), broad = noise2(vec2(turn * 3., p.z * 40.)) * .6 + noise2(vec2(turn * 9., p.z * 130.) + 4.) * .4;
    float worn = smoothstep(.72, .92, broad * .75 + bend * .7), dirt = smoothstep(.45, .15, open + .25 * bend + .3 * (broad - .5)); vec3 metal = mix(vec3(.62, .60, .56), vec3(.70, .47, .20), worn); metal *= mix(.82, 1.05, fine);
    // Lamps are of brass that was never polished: soot on top, a dull shine below.
    if (i.instance.y > 0.) { float soot = smoothstep(-.17, -.08, p.y) * .75 + .25 * broad; metal = mix(metal, mix(vec3(.30, .205, .085), vec3(.42, .29, .12), fine) * mix(1., .30, soot), i.instance.y); }
    s.baseColor = mix(metal, vec3(.035, .028, .020), dirt * .85); s.metallic = 1. - dirt * .8; s.roughness = clamp(.20 + .16 * i.instance.y + .22 * broad + .14 * fine + dirt * .4 + .1 * i.instance.x, .1, .9); s.occlusion = open;
    float frost = i.instance.x, lies = smoothstep(1.1 - frost * .55, 1.4 - frost * .55, .5 * broad + .45 * (i.normal.y * .5 + .5) + .35 * fine); s.baseColor = mix(s.baseColor, vec3(.7, .76, .82), lies * .8); s.metallic *= 1. - lies * .9; s.roughness = mix(s.roughness, .7, lies);
}
