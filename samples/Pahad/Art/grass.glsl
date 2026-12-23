// The color of grass at a place. grass.glsl and ground.glsl share it, so blades melt into the ground.
vec3 meadow(vec2 p) {
    float broad = noise2(p * .07), mid = noise2(p * .43 + 5.), small = noise2(p * 1.9);
    vec3 lush = vec3(.052, .122, .026), sunny = vec3(.15, .19, .045), dry = vec3(.235, .195, .075);
    vec3 c = mix(lush, sunny, smoothstep(.25, .8, broad * .5 + mid * .5));
    return mix(c, dry, .55 * smoothstep(.6, .9, mid * .55 + small * .45 + .2 * (broad - .5))) * (.8 + .36 * small);
}

// Blades take the color of the ground below them and are lit like it, so near grass melts into far ground.
void surface(inout Surface s, SurfaceInput i) {
    float tip = i.color.a;
    s.baseColor = i.uv.x > .5 ? i.color.rgb : meadow(i.position.xz) * mix(vec3(.5, .55, .5), vec3(1.75, 1.6, 1.35), tip * tip) * i.instance.rgb;
    s.normal = normalize(mix(i.normal, vec3(0., 1., 0.), .7));
    s.occlusion *= .35 + .65 * tip;
    s.translucency = vec3(.5, .55, .2);
    s.roughness = .75;
    s.metallic = 0.;
    s.alpha = 1.;
}
