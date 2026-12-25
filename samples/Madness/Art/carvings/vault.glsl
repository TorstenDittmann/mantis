// What stands behind a picture: a vault of stone with a low sun cut into it, or the depth of a sea. It gives its own light, for nothing else can reach it.
// The vertex color is the way from the middle.
//   alive  x how much air there is, y 1 for the sea
//+ stonework.glsl
void surface(inout Surface s, SurfaceInput i) {
    vec3 d = normalize(i.color.rgb * 2. - 1.); vec2 q = vec2(atan(d.z, d.x) * 4., d.y * 6.); Work w = stonework(q * 1.6, .35, 1., .6); float grain = dot(w.tone, vec3(1.7)); vec3 tone;
    if (alive.y > .5) {
        float rows = d.y * 26. + 1.4 * noise2(d.xz * 4. + d.y * 3.) + .5 * sin(q.x * 2.), w1 = fract(rows), cut = smoothstep(.80, .96, w1) * smoothstep(1., .97, w1); tone = mix(vec3(.006, .016, .019), vec3(.040, .115, .100), smoothstep(-.1, .9, d.y)) * (.75 + .6 * grain) * (1. - .30 * cut);
    } else {
        // Rays go out from the sun, cut by cut, and between them the paint of the evening is left.
        vec3 sun = normalize(vec3(-.80, .22, .40)), x = normalize(cross(vec3(0., 1., 0.), sun)), y = cross(sun, x); float near = acos(clamp(dot(d, sun), -1., 1.)), a = atan(dot(d, y), dot(d, x)); float ray = abs(fract(a * 11.4592 + .12 * noise2(vec2(near * 9., a * 3.))) - .5) * 2., cut = smoothstep(.86, .97, ray) * smoothstep(.20, .34, near);
        float bands = fract(near * 7. + .25 * noise2(d.xz * 5.)), arc = smoothstep(.93, .97, bands) * smoothstep(1., .985, bands) * smoothstep(.95, .55, near) * step(.26, near); vec3 low = mix(vec3(.62, .30, .075), vec3(.27, .072, .030), smoothstep(.15, .9, near)), high = vec3(.030, .036, .046); tone = mix(low, high, smoothstep(.45, 2.0, near + .55 * max(d.y, 0.)));
        tone *= (.62 + .75 * grain) * (1. - .42 * cut) * (1. - .45 * arc); float disc = smoothstep(.172, .168, near), ring = abs(fract(near * 40.) - .5) * 2.; tone = mix(tone, vec3(1.9, 1.05, .34) * (.72 + .28 * smoothstep(.1, .3, ring)), disc); tone *= mix(1., .35, smoothstep(.0, .012, abs(near - .178)) < .5 ? 1. : 0.);
        tone = mix(vec3(.004, .005, .009) * (.6 + grain), tone, alive.x);
    }
    s.baseColor = vec3(0.); s.roughness = 1.; s.specular = 0.; s.emissive = tone;
}
