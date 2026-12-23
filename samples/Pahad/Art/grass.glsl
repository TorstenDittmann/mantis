// Blades take the color of the ground below them and are lit like it, so near grass melts into far ground.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float broad = noise2(p.xz * .11), mid = noise2(p.xz * .9 + 5.);
    vec3 grass = mix(vec3(.08, .155, .035), vec3(.205, .235, .07), smoothstep(.2, .85, broad * .7 + mid * .4));
    float tip = i.color.a;
    s.baseColor = i.uv.x > .5 ? i.color.rgb : grass * mix(.62, 1.5, tip) * i.instance.rgb;
    s.normal = normalize(mix(i.normal, vec3(0., 1., 0.), .85));
    s.occlusion *= .5 + .5 * tip;
    s.translucency = vec3(.45, .5, .2);
    s.roughness = .9;
    s.metallic = 0.;
    s.alpha = 1.;
}
