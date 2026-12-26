// A snow monkey: a pink face that the hot water makes red, dark hands and feet, amber eyes, and a coat in three colours.
// Vertex color: x how red, y how open to the light, z what it is, w 1 where hair grows, and there y is the colour of the coat from dark over tawny to pale.
//   instance.x: how wet it is     instance.y: how much its eyes give back
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), wet = clamp(i.instance.x, 0., 1.); vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n;
    vec3 c; s.metallic = 0.; float rough = .6, hair = smoothstep(.40, .60, i.color.w), open = mix(clamp(i.color.y, 0., 1.), 1., hair); s.scatter = vec3(0.);
    if (kind > 1.5 && kind < 2.5) {
        // Three clear rings: a wide pupil, amber, and a dark rim. The white is seen only when it looks aside.
        float r = i.color.w < 0. ? 1. : length(i.color.xy * 2. - 1.); c = mix(vec3(.40, .165, .030), vec3(.16, .055, .012), step(.42, r)); c = mix(c, vec3(.020, .012, .016), smoothstep(.56, .62, r)); c = mix(c, vec3(.22, .16, .13), smoothstep(.78, .86, r));
        c = mix(vec3(.004, .003, .006), c, smoothstep(.24, .27, r)); rough = .08; s.specular = 1.; s.emissive += vec3(1., .45, .10) * i.instance.y * (1. - smoothstep(.40, .60, r)) * .4;
    } else {
        // Bare skin in three tones: violet brown leather on hands and feet, rose on the face, red where the water has warmed it.
        float part = noise2(i.uv * 26.), red = clamp(i.color.x + (.08 * wet + i.instance.z) * step(.3, i.color.x), 0., 1.), face = smoothstep(.18, .30, red);
        vec3 leather = mix(vec3(.058, .036, .040), vec3(.128, .080, .064), smoothstep(.40, .56, part)), rose = mix(vec3(.50, .23, .185), vec3(.43, .135, .100), smoothstep(.46, .58, red + .14 * (part - .5)));
        c = mix(leather, rose, face); s.scatter = vec3(.30, .09, .07) * face;
        // Violet shade in the folds, never black.
        c *= mix(vec3(.46, .34, .50), vec3(1.), smoothstep(.05, .5, open)); c = mix(c, c * vec3(.80, .66, .70), wet); rough = mix(.6, .34, wet);
        vec3 coat = mix(vec3(.082, .052, .058), vec3(.27, .172, .092), smoothstep(.22, .30, i.color.y)); coat = mix(coat, vec3(.60, .51, .40), smoothstep(.66, .76, i.color.y));
        c = mix(c, coat * mix(1., .5, wet), hair); s.scatter *= 1. - hair; if (kind > .5) { c = vec3(.10, .045, .055); rough = .4; }
    }
    if (back) s.scatter = vec3(0.);
    s.snow = 0.; // It is warm.
    s.normal = n; s.baseColor = c; s.roughness = rough; s.occlusion = mix(.5, 1., open); s.alpha = 1.;
}
