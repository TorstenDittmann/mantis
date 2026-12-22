// Matte leaves. Grass is lit like the ground below it, and leaves inside a plant are darker. The sun shines through from behind.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor *= i.instance.rgb;
    // Light both faces of a leaf from the side that the eye sees.
    if (leaf.x > 0.) s.normal = normalize(mix(faceforward(i.normal, -i.view, i.normal), vec3(0., 1., 0.), leaf.x));
    s.occlusion *= mix(1., i.color.a, leaf.y);
    // Bark lets no light through.
    if (i.color.r > i.color.g) s.translucency = vec3(0.);
    s.metallic = 0.;
    s.alpha = 1.;
}
