// Things made of snow: walls of cut blocks, drifts, mounds, what lies on a crate. Instance color: how hard in R, how dirty in G, blood in B.
//+ sky/snow.lib.glsl
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; vec3 side = i.normal * i.normal; side *= side; side /= side.x + side.y + side.z;
    vec4 cut = texture(crust, p.zy * .8) * side.x + texture(crust, p.xz * .8) * side.y + texture(crust, p.xy * .8) * side.z; vec2 g = (cut.rg - .5) * 1.1;
    vec3 n = normalize(i.normal + vec3(0., g.y, g.x) * side.x + vec3(g.x, 0., g.y) * side.y + vec3(g.x, g.y, 0.) * side.z); float hard = clamp(i.instance.r, 0., 1.);
    s.baseColor = mix(vec3(.89, .905, .93), vec3(.73, .80, .875), hard * .7 + .3 * (1. - cut.b)); s.normal = n; s.roughness = mix(.9, .6, hard); s.metallic = 0.; s.specular = .5; s.occlusion = mix(.7, 1., cut.b);
    snow(s, i, snowLies(i.normal), hard);
    s.baseColor *= mix(vec3(1.), vec3(.55, .48, .40), i.instance.g * smoothstep(.35, .7, cut.a)); s.baseColor = mix(s.baseColor, vec3(.20, .012, .010), i.instance.b * smoothstep(.5, .7, cut.a + i.instance.b * .3));
}
