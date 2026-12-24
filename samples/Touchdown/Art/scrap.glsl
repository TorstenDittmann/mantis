// Leaves, paper and splinters.
void surface(inout Surface s, SurfaceInput i) {
    vec4 g = texture(grunge, i.uv * .35 + i.data.x * 7.);
    s.baseColor = i.instance.rgb * (.35 + 1.1 * g.r) * mix(1., .55, smoothstep(.5, .8, g.g));
    s.roughness = mix(.9, .4, soaked.x);
    s.translucency = i.instance.rgb * .3;
}
