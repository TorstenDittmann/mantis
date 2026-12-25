// Blue silk. Light falls through it.
void surface(inout Surface s, SurfaceInput i) {
    float fold = noise2(vec2(i.color.r * 9. - i.time * 2.6, i.color.g * 30.));
    s.baseColor = mix(vec3(.035, .16, .50), vec3(.10, .34, .78), i.color.g * .7 + fold * .4);
    s.normal = faceforward(i.normal, -i.view, i.normal);
    s.roughness = .55;
    s.metallic = 0.;
    s.alpha = 1.;
}
