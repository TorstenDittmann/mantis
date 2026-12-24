void surface(inout Surface s, SurfaceInput i) {
    float r = dot(i.uv, i.uv);
    s.alpha = (1. - smoothstep(.2, 1., r)) * i.color.a;
    s.baseColor = vec3(.95);
    s.normal = normalize(sunward.xyz + vec3(0., .3, 0.) + i.view * .3);
    s.roughness = .6;
    s.metallic = 0.;
}
