// The land. Vertex color: snow in R, how hard it is in G, ice in B. Without snow it is dark, frost-broken rock and gravel.
//+ sky/snow.lib.glsl
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()), near = 1. - smoothstep(6., 22., away); vec3 side = i.normal * i.normal; side *= side; side /= side.x + side.y + side.z;
    vec4 stone = texture(crust, p.zy * .31) * side.x + texture(crust, p.xz * .31) * side.y + texture(crust, p.xy * .31) * side.z, small = texture(crust, p.xz * 1.9);
    vec3 rock = mix(vec3(.13, .125, .12), vec3(.42, .39, .36), stone.b * .55 + small.a * .45); float ice = i.color.b;
    s.normal = normalize(i.normal - vec3(stone.r - .5, 0., stone.g - .5) * .8 * (1. - smoothstep(20., 90., away)) - vec3(small.r - .5, 0., small.g - .5) * 1.1 * near); s.roughness = .9; s.metallic = 0.; s.occlusion = mix(.6, 1., small.b); s.specular = .4;
    // Old ice: deep blue, with white cracks and a polish by the wind.
    if (ice > .01) {
        float crack = smoothstep(.035, .0, abs(texture(crust, p.xz * .11).a - .5)) + .5 * smoothstep(.02, 0., abs(texture(crust, p.xz * .37 + 5.).a - .5));
        vec3 deep = mix(vec3(.10, .27, .37), vec3(.36, .57, .66), stone.a); rock = mix(rock, mix(deep, vec3(.72, .82, .88), clamp(crack, 0., 1.) * .7), ice);
        s.normal = normalize(mix(s.normal, normalize(i.normal - vec3(stone.r - .5, 0., stone.g - .5) * .5), ice)); s.roughness = mix(s.roughness, .16 + .3 * stone.a, ice);
    }
    s.baseColor = rock; float steep = smoothstep(.52, .70, i.normal.y + (stone.b - .5) * .2);
    // Between stones some snow always stays.
    snow(s, i, max(i.color.r, .36 * (1. - ice)) * steep, i.color.g * .8);
}
