// The skin of Sarugami and of its monkeys, painted: a face like red lacquer with black in its folds, and dark leather on hands and feet. Vertex color: x how red, y how open to the light, z what it is, w how much hair grows over it, or below 0 the wet inside of the lips.
//   0 skin, 1 nail, 2 eye, 3 tooth, 5 tongue
//   instance: y how much its eyes glow
//= HAND vec4(.6, 3., .45, .12) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), open = clamp(i.color.y, 0., 1.), up = smoothstep(-.5, .9, normalize(i.normal).y), big = noise2(i.uv * 15.); vec3 c; float rough = .6; s.metallic = 0.; s.scatter = vec3(0.);
    if (kind > 4.5) { c = mix(vec3(.120, .026, .034), vec3(.330, .090, .090), i.color.y); rough = .3; open = 1.; }
    else if (kind > 2.5) { c = mix(vec3(.170, .090, .040), vec3(.780, .680, .480), smoothstep(.02, .5, i.color.x)); rough = .3; open = 1.; }
    else if (kind > 1.5) {
        // Gold in black, and a small tired pupil.
        vec2 e = i.color.xy * 2. - 1.; float r = i.color.w < 0. ? 1. : length(e), ring = 1. - smoothstep(.62, .70, r), hole = 1. - smoothstep(.17, .21, r); vec3 gold = mix(vec3(1., .66, .14), vec3(.74, .26, .03), smoothstep(.26, .64, r)); c = mix(vec3(.012, .008, .010), gold, ring); c = mix(c, vec3(.004), hole); s.emissive += gold * ring * (1. - hole) * (.10 + 1.1 * i.instance.y); rough = .10; open = 1.;
    } else if (kind > .5) { c = mix(vec3(.024, .018, .022), vec3(.140, .110, .090), i.color.x * .5 + .4 * up); rough = .32; }
    else {
        vec3 leather = mix(vec3(.046, .034, .046), vec3(.215, .140, .120), .30 * big + .75 * up * open), lac = mix(mix(vec3(.052, .006, .016), vec3(.205, .014, .018), smoothstep(.18, .62, open)), vec3(.400, .062, .034), smoothstep(.62, 1., open) * up * .9);
        c = mix(leather, lac, smoothstep(.46, .60, i.color.x)); c = mix(vec3(.016, .010, .016), c, smoothstep(.06, .24, i.color.x)); c = mix(c, vec3(.075, .054, .058), clamp(i.color.w, 0., 1.)); float wet = smoothstep(.15, .7, -i.color.w); c = mix(c, vec3(.170, .032, .044) * mix(.25, 1., open), wet); rough = mix(mix(.62, .40, smoothstep(.46, .60, i.color.x)), .28, wet);
    }
    s.baseColor = c * (kind < .5 ? mix(vec3(.42, .36, .50), vec3(1.), smoothstep(0., .6, open)) : vec3(1.)); s.roughness = rough; s.occlusion = mix(.42, 1., open); s.snow = 0.; s.alpha = 1.;
}
