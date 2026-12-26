// The feathers of the abbot, painted: blue-black, violet where they turn away, and white where they have grown again. Vertex color: x how far across the feather, from .05 to .95, y how open to the light, z how far along it, w 1 long, 2 short, 3 skin, and by its fraction how old it is. The coordinates are metres, along the quill first.
//= HAND vec4(.8, 5., .7, .12) HOLD .35
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w), age = fract(i.color.w), along = clamp(i.color.z, 0., 1.), open = clamp(i.color.y, 0., 1.), edge = abs(fract(i.color.x) - .5) / .45, up = smoothstep(-.4, .9, normalize(i.normal).y), big = noise2(i.uv * vec2(4., 9.) + age * 31.), white = smoothstep(.93, .94, age);
    vec3 black = mix(vec3(.010, .010, .020), vec3(.021, .023, .040), .5 * big + .6 * up); black = mix(black, age > .5 ? vec3(.016, .042, .060) : vec3(.040, .022, .056), .5 * smoothstep(.35, .75, big) * up);
    // A pale line along each edge keeps the feathers apart, and old ones are brown at the end.
    black += vec3(.026, .031, .042) * smoothstep(.70, .95, edge) * open; black = mix(black, vec3(.100, .066, .050), .55 * smoothstep(.75, 1., along) * smoothstep(.55, .85, age));
    float hair = noise2(vec2(i.uv.x * 2.2 + age * 9., i.uv.y * 95.)); vec3 pale = mix(vec3(.330, .310, .330), vec3(.860, .820, .740), .4 * big + .7 * up) * mix(vec3(.62, .60, .70), vec3(1.05), smoothstep(.30, .56, hair));
    vec3 c = kind > 2.5 ? vec3(.030, .026, .034) : mix(black, pale, white);
    s.baseColor = c * mix(vec3(.38, .34, .50), vec3(1.), open); s.roughness = mix(.55, .85, white); s.metallic = 0.; s.specular = .4; s.translucency = vec3(0.); s.occlusion = mix(.40, 1., open); s.snow = 0.; s.alpha = 1.;
}
