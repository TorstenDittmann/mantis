// Imported models: their own maps, with road dirt, rain and paint of the game's choice. Instance: tint, a: dirt.
void surface(inout Surface s, SurfaceInput i) {
    vec3 q = i.position * .35;
    vec4 a = texture(grunge, i.data.xy + (abs(i.normal.y) > .6 ? q.xz : q.xy + q.zy));
    vec4 b = texture(grunge, i.data.xy + (abs(i.normal.y) > .6 ? q.xz : q.xy + q.zy) * 4.3);
    vec3 base = s.baseColor * mix(vec3(1.), i.instance.rgb, sort.x);
    float low = exp(-max(i.color.y - sort.z, 0.) * 2.6);
    float dirt = clamp(i.instance.a * (low * (.35 + a.r) + .38 * smoothstep(.45, .85, a.r) + .22 * smoothstep(.5, .9, b.b)), 0., 1.);
    base = mix(base, vec3(.105, .080, .055) * (.6 + .8 * b.r), dirt * .85);
    s.roughness = mix(s.roughness, .85, dirt);
    s.metallic *= 1. - dirt;
    vec3 n = normalize(s.normal);
    float level = clamp(n.y, 0., 1.);
    base *= mix(1., mix(.62, .9, clamp(1. - s.roughness, 0., 1.)), soaked.x * sort.y);
    // Beads and runs of water.
    float bead = smoothstep(.62, .8, b.a) * soaked.x;
    s.roughness = mix(s.roughness, mix(.32, .10, max(level * .7, bead)), soaked.x * sort.y);
    s.baseColor = base;
    s.normal = n;
}
