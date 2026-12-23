// Leaves, blossoms and rice. A crown is lit as one soft body, darker inside, and the sun shines through from behind.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor *= i.instance.rgb * (.82 + .36 * i.uv.y);
    s.translucency = s.baseColor.g > s.baseColor.b ? vec3(.55, .6, .3) : vec3(.4);
    s.occlusion *= i.color.a;
    s.baseColor *= .55 + .45 * i.color.a;
    s.roughness = .82;
    s.metallic = 0.;
    s.alpha = 1.;
    if (i.instance.a < .99) s.emissive = (i.instance.a > .4 ? vec3(.12, .08, .02) : vec3(.5, .05, .02)) * mood.w;
}
