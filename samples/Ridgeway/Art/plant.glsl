// Matte leaves. Grass is lit like the ground below it, and leaves inside a plant are darker. The sun shines through from
// behind. leaf.x bends the lighting towards that of the ground, leaf.y is how much the vertex alpha darkens, and leaf.z
// marks bark, which keeps its own color.
void surface(inout Surface s, SurfaceInput i) {
    if (leaf.z < .5) {
        s.baseColor *= i.instance.rgb;
        // Light both faces of a leaf from the side that the eye sees.
        if (leaf.x > 0.) s.normal = normalize(mix(faceforward(i.normal, -i.view, i.normal), vec3(0., 1., 0.), leaf.x));
    }
    s.occlusion *= mix(1., i.color.a, leaf.y);
    s.metallic = 0.;
    // Water runs off leaves instead of standing on them.
    s.puddles = 0.;
    s.alpha = 1.;
}
