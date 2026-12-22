// Needles, bark and dead twigs from one picture. The vertex color holds how open a place is to the sky.
void surface(inout Surface s, SurfaceInput i) {
    float open = max(i.color.r, .05);
    s.baseColor /= open;
    bool needle = i.uv.x < .5 && i.uv.y < .5;
    if (needle) {
        s.baseColor *= i.instance.rgb * mix(.8, 1.25, open);
        // Light both faces of a needle card from the side that the eye sees.
        s.normal = normalize(faceforward(i.normal, -i.view, i.normal) + i.normal * .6);
        s.roughness = .62;
        s.translucency *= open;
    } else {
        s.translucency = vec3(0.);
        s.baseColor *= .82;
    }
    s.occlusion *= mix(.35, 1., open);
    s.metallic = 0.;
}
