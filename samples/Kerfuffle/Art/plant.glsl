// Leaves and petals. Instance colors tint them, vertex alpha is how open a place is to the sky.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor *= i.instance.rgb;
    vec3 seen = faceforward(i.normal, -i.view, i.normal);
    // Blades of grass are lit like the lawn below them, so that a meadow does not flicker.
    s.normal = normalize(mix(seen, vec3(0., 1., 0.), leaf.x));
    float fine = noise2(i.uv * vec2(38., 9.)) * .5 + noise2(i.uv * vec2(9., 60.)) * .5;
    s.baseColor *= mix(1., .72 + .56 * fine, leaf.z);
    s.occlusion *= mix(1., i.color.a, leaf.y);
    s.metallic = 0.;
    s.alpha = 1.;
}
