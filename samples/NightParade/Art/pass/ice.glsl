// Ice that has grown drop by drop: clear at the tip, white inside, with rings where it stopped for a night. color R is how white it is.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float ring = noise2(vec2(p.y * 46., p.x * 3. + p.z * 3.)), milk = clamp(i.color.r * (.45 + .8 * noise2(p.xy * 17. + p.z * 13.)), 0., 1.), rim = pow(1. - abs(dot(n, i.view)), 2.5);
    s.baseColor = mix(vec3(.16, .23, .27), vec3(.74, .81, .86), clamp(milk + .45 * rim, 0., 1.)); s.normal = normalize(n + vec3(0., (ring - .5) * .5, 0.)); s.roughness = mix(.05, .40, milk); s.metallic = 0.; s.alpha = 1.;
    s.translucency = vec3(.42, .56, .64) * (1. - .5 * milk); s.specular = 1.;
}
