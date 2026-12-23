// Matte leaves. Grass is lit like the ground below it, and leaves inside a plant are darker. The sun shines through from behind.
void surface(inout Surface s, SurfaceInput i) {
    // Tints are for leaves. Bark keeps its color and lets no light through.
    bool wood = i.uv.x < -1.5;
    if (wood) s.translucency = vec3(0.);
    else s.baseColor *= i.instance.rgb;
    // Light both faces of a leaf from the side that the eye sees.
    if (leaf.x > 0. && !wood) s.normal = normalize(mix(faceforward(i.normal, -i.view, i.normal), vec3(0., 1., 0.), leaf.x));
    s.occlusion *= mix(1., i.color.a, leaf.y);
    s.metallic = 0.;
    s.alpha = 1.;
}
