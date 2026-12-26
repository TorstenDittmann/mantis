// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Snow that has only begun to lie. The engine lays it in soft spots, so here it goes where wind and shape would put it: low first, along the wind, with an edge. Rise is 0 in a hollow and 1 on what stands out.
void snowed(inout Surface s, vec3 p, vec3 n, float rise, float edge) {
    float cover = night.y; if (cover <= .01 || cover >= .97) return;
    s.snow = 0.; float level = smoothstep(.35, .72, n.y); if (level <= 0.) return;
    vec2 w = vec2(p.x * .8 + p.z * .6, p.z * .8 - p.x * .6); float drift = .50 * soften(w * vec2(.42, 1.25)) + .30 * soften(w * vec2(1.7, 3.9) + 3.) + .20 * soften(w * 9.7 + p.y * 3.);
    float deep = .5 + (cover - .5) * .74 - (1. - level) * .25 - .60 * drift - .40 * rise, lies = smoothstep(0., edge, deep); if (deep < -.06) return; lies *= 1. - snowShelter(p);
    vec3 track = snowTrack(p); lies *= 1. - smoothstep(.75, 1., track.z);
    s.baseColor *= 1. - .30 * smoothstep(-.06, 0., deep) * (1. - lies); s.baseColor = mix(s.baseColor, mix(vec3(.66, .71, .78), vec3(.88, .90, .93), smoothstep(0., .10, deep)) * (1. - .2 * track.z), lies);
    s.normal = normalize(mix(s.normal, n + .10 * vec3(track.x, 0., track.y), lies * .85)); s.roughness = mix(s.roughness, .7, lies); s.specular = mix(s.specular, 1., lies); s.occlusion = mix(s.occlusion, 1. - .45 * track.z, lies * .8); s.wet *= 1. - lies; s.puddles *= 1. - lies;
}

// Everything on the sheet of leaves. The vertex color says how open a place is to the sky. The metal of the picture is how thin the leaf is.
void detailed(inout Surface s, SurfaceInput i) {
    float open = max(i.color.r, .05), thin = s.metallic;
    // Only blossoms are this pale. Light goes from petal to petal inside such a crown, and stays white on its way.
    float bloom = smoothstep(.5, .7, i.instance.b);
    s.baseColor *= i.instance.rgb * mix(mix(.72, 1.02, bloom), 1.22, open) / open;
    vec3 n = faceforward(s.normal, -i.view, s.normal);
    s.normal = normalize(n * .75 + i.normal * .65);
    // A leaf seen from below or along its edge must not turn its back on the eye, or its gloss grows without end and it burns white.
    float faces = dot(s.normal, i.view); if (faces < .22) s.normal = normalize(s.normal + i.view * (.22 - faces) * 1.05);
    s.occlusion *= mix(mix(.30, .72, bloom), 1., open);
    s.translucency = s.baseColor * mix(vec3(1.5, 1.35, .9), vec3(1.55, 1.42, 1.50), bloom) * thin * mix(open, 1., .5 * bloom);
    s.metallic = 0.; s.specular = .22; s.roughness = max(s.roughness, .62); s.alpha = 1.;
    // Far away a wet leaf is smaller than a pixel, and its glint would only flicker.
    s.wet *= 1. - .75 * smoothstep(12., 42., distance(i.position, cameraPosition()));
    // On leaves it lies on some and not on others, and rarely on half of one.
    if (night.y > .01 && night.y < .97) { vec3 p = i.position * 1.6; snowed(s, i.position, vec3(n.x, abs(i.normal.y), n.z), .22 + .95 * soften(p.xz * 6.3 + p.y * 4.1) + .30 * (1. - open), .05); }
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
