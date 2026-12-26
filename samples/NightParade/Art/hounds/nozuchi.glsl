//= HAND vec4(1.0, 4., .55, .14) HOLD .45
// The Nozuchi, painted. UV in metres: along it and round it. Vertex color x: 0 skin, .25 a lock of its thatch, .5 the mouth, 1 a tooth.
//   y: how high it lies on the skin, how far along the lock, how deep in the mouth, how far from the root of the tooth. z: the number of the lock, or how near the lip is.
//   instance: x is 8, y how wet it is, z blood, w how far the mouth is open
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.color.x, far = i.color.y, own = i.color.z, wet = i.instance.y; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float part = noise2(i.uv * vec2(3.2, 5.5) + 3.), rough = .7, open = 1.; vec3 c;
    if (kind < .12) {
        // An old root with violet shade, and below the pale rings of a snake.
        c = mix(vec3(.070, .048, .062), vec3(.150, .100, .078), smoothstep(.42, .56, part)); float ring = smoothstep(.16, .26, abs(fract(i.uv.x * 5.5) - .5)), belly = smoothstep(.34, .22, far + .08 * (part - .5));
        c = mix(c, mix(vec3(.24, .150, .105), vec3(.52, .40, .235), ring), belly); c = mix(c, vec3(.25, .060, .062), own);
    } else if (kind < .38) {
        // Wet thatch: umber at the root, straw at the point, and one in five has moss on it.
        float pale = smoothstep(.20, .85, far + .35 * (own - .5)); c = mix(vec3(.098, .058, .056), mix(vec3(.215, .122, .074), vec3(.330, .215, .110), step(.5, own)), smoothstep(.15, .40, pale)); c = mix(c, vec3(.47, .345, .185), smoothstep(.78, .92, pale)); c = mix(c, vec3(.098, .118, .058), step(.80, own) * smoothstep(.62, .45, far + .3 * (part - .5)));
        c *= mix(vec3(.74, .68, .80), vec3(1.), smoothstep(.40, .50, part)); open = mix(.55, 1., smoothstep(0., .25, far));
    } else if (kind < .75) {
        // Crimson folds that run into the dark. This is the only red on it, and closed it shows none of it.
        float fold = smoothstep(.10, .30, abs(fract(i.uv.y * 7.5 + .25 * part) - .5)); c = mix(vec3(.42, .042, .046), vec3(.200, .018, .038), fold); c = mix(c, vec3(.60, .20, .15), smoothstep(.10, .0, far) * .8); c = mix(c, vec3(.022, .006, .016), smoothstep(.35, .80, far)); rough = .28; open = 1. - .8 * smoothstep(.3, .9, far); c = mix(vec3(.105, .066, .068), c, smoothstep(.05, .30, i.instance.w));
    } else { c = mix(vec3(.30, .180, .110), vec3(.80, .70, .50), smoothstep(.05, .45, far)); rough = .3; }
    if (kind < .38) { c *= mix(1., .70, wet); rough = mix(.8, .42, wet); }
    s.baseColor = mix(c, vec3(.150, .010, .012), i.instance.z * smoothstep(.50, .58, part) * .85); s.roughness = rough; s.metallic = 0.; s.emissive = vec3(0.); s.normal = n; s.alpha = 1.; s.occlusion = open; s.snow = 0.;
}
