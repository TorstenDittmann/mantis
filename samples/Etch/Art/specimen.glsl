// A wash of colour runs out from the pivots along the etched lines. The UVs stay
// attached to each part, including when the cranks turn and the wings change pitch.
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    if (dot(n, i.view) < 0.) n = -n;
    vec3 lamp = normalize(vec3(-.53 + .32 * sin(i.time * 2.), .62, .84));
    float facing = clamp(dot(n, i.view), 0., 1.);
    float light = .5 + .5 * dot(n, lamp);
    float tone = vgpuToneRamp(light, facing * facing,
        vec3(.28, .48, .73), vec4(.04, .22, .43, .95),
        vec3(.35, .68, .83), vec4(.10, .38, .66, .93));
    vec2 uv = i.uv * .98;
    float glass = i.instance.w;
    vec3 dye = u.color * i.instance.rgb;
    float density = clamp(.65 - .38 * tone + .08 * glass - .23 * dye.g, .05, .98);
    float lines = vgpuTonalHatching(density, texture(fineInk, uv).rgb, texture(crossInk, uv).rgb);
    float paper = mix(.14 + .48 * dye.r, 1., glass) * (.1 + .9 * lines) * (.72 + .28 * tone);
    vec3 drawing = mix(vec3(.015, .012, .01), vec3(.87, .68, .42), paper * paper);
    vec3 h = normalize(lamp + i.view);
    float spec = vgpuStylisedHighlight(n, vec3(1,0,0), lamp, i.view,
        vec2(.025, -.04), vec2(.35, -.14), vec2(.055, .015), .67, .34, .006, .007);
    vec3 r = reflect(-i.view, n);
    float band = pow(max(0., 1. - abs(r.y - .47)), 11.) + .65 * pow(max(0., 1. - abs(r.x + .64)), 16.);
    // Dark lacquer and a pair of narrow strip lights reflected in the metal.
    float chrome = smoothstep(.67, .83, dye.b) * smoothstep(.53, .77, dye.r);
    vec3 brass = dye * dye * vec3(.94, .87, .59);
    vec3 metal = mix(brass, vec3(.006, .019, .033), chrome);
    vec3 live = mix(metal, dye * vec3(.68, .81, .92), glass) * (.07 + .72 * tone);
    live += mix(metal + vec3(.18, .10, .032), vec3(.27, .41, .62), chrome) * band * (1. - .82 * glass);
    live += (vec3(.024, .018, .01) + .45 * dye) * pow(1. - facing, 3.);
    live += vec3(.36, .27, .16) * pow(max(0., dot(n, h)), 170.) + vec3(1., .79, .48) * spec * mix(1.3, .11, glass);
    vec2 strip = abs(r.xy - vec2(-.31, .46));
    live += vec3(1.7, 1.64, 1.43) * chrome * (1. - smoothstep(.1, .16, max(strip.x, .49 * strip.y)));
    float wave = flight.x * 5.3 - length(i.position.xy - flight.zw) - .52 + .12 * noise2(uv * 8.);
    float t = smoothstep(-.31, .31, wave);
    vec3 color = vgpuOklabMix(drawing, live, t);
    u.color = color + vec3(1.28, .63, .15) * (1. - smoothstep(0., .14, abs(wave)));
}
