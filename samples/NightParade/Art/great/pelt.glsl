// The coat of the giant ape, painted: dark umber that is violet in the shade, and straw. Vertex color: x from umber (0) to straw (1), y a number of the lock, z the region of the body and by its fraction how open it lies, w the way along the lock, 1 on the short pelt.
//= HAND vec4(.8, 5., .7, .12) HOLD .35
//   instance and data: a cut in the world, see cut.glsl
//+ cut.glsl
void surface(inout Surface s, SurfaceInput i) {
    float tone = clamp(i.color.x, 0., 1.), dice = i.color.y, along = clamp(i.color.w, 0., 1.), open = clamp(fract(i.color.z) / .9, 0., 1.), big = noise2(i.uv * vec2(3., 7.) + dice * 31.), up = smoothstep(-.4, .9, normalize(i.normal).y);
    vec3 umber = mix(vec3(.020, .015, .024), vec3(.066, .044, .040), .55 * big + .55 * up), brown = mix(vec3(.070, .046, .044), vec3(.190, .125, .085), .5 * big + .6 * up), straw = mix(vec3(.300, .235, .175), vec3(.760, .660, .470), .4 * big + .7 * up);
    vec3 c = tone < .45 ? mix(umber, brown, tone / .45) : mix(brown, straw, smoothstep(.45, .85, tone));
    // Dry bristles run along it, with the shade showing between them.
    float hair = noise2(vec2(i.uv.x * 2.2 + dice * 9., i.uv.y * 95.)); c *= mix(vec3(.46, .42, .52), vec3(1.10), smoothstep(.30, .56, hair + .25 * (big - .5)));
    // The root lies in the violet shade of the lock above it, and the point is bleached.
    c *= mix(vec3(.20, .17, .26), vec3(1.), smoothstep(.04, .50, along)); c = mix(c, c * vec3(1.35, 1.28, 1.12), smoothstep(.62, 1., along) * step(along, .999)); c *= mix(vec3(.30, .27, .40), vec3(1.), smoothstep(.05, .8, open));
    vec2 cut = max(cutAt(i.position, i.instance, dice), cutAt(i.position, i.data, dice)); float bled = clamp(max(cut.x, cut.y), 0., 1.); c = mix(c, mix(vec3(.170, .008, .008), vec3(.040, .002, .004), cut.x), bled * .96);
    s.baseColor = c; s.roughness = mix(.82, .32, bled); s.metallic = 0.; s.specular = mix(.25, .7, bled); s.occlusion = mix(.45, 1., open * smoothstep(0., .4, along)); s.alpha = 1.;
}
