// Leaves, blossoms and rice. A crown is lit as one soft body, darker inside, and the sun shines through from behind.
void surface(inout Surface s, SurfaceInput i) {
    float deep = i.color.a, roll = i.uv.y;
    vec3 c = s.baseColor * i.instance.rgb;
    if (c.g > c.r * .8 && c.g > c.b) {
        // Young leaves at the rim are lighter and warmer than the old ones inside.
        float patchy = noise2(i.position.xz * .8 + i.position.y * .6);
        c *= mix(vec3(.62, .74, .8), vec3(1.3, 1.14, .72), clamp(deep * 1.15 - .35 + .5 * (roll - .5) + .5 * (patchy - .5), 0., 1.));
        s.translucency = vec3(.5, .58, .16) * deep;
    } else s.translucency = vec3(.4);
    s.baseColor = c * (.78 + .4 * roll) * (.38 + .62 * deep);
    s.occlusion *= deep * deep;
    s.roughness = .58;
    s.metallic = 0.;
    s.alpha = 1.;
    if (i.instance.a < .99) s.emissive = (i.instance.a > .4 ? vec3(.12, .08, .02) : vec3(.5, .05, .02)) * mood.w;
}
