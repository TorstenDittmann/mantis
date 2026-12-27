// Face, hands and feet of the giant ape, painted. Vertex color: x how red (below 0: the pale palm of a hand), y how open to the light, z what it is, w how much hair grows over it, or below 0 the wet side of the lip.
//= HAND vec4(.6, 3., .45, .12) HOLD .12
//   0 skin, 1 horn, 2 eye, 3 tooth, 4 gum, 5 tongue, 6 silk, 7 maple leaf, 8 lacquer, 9 straw
//   instance: x how angry the eyes burn, y how much they throw the lantern back; data: a cut in the world, see cut.glsl
//+ cut.glsl
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), open = clamp(i.color.y, 0., 1.), up = smoothstep(-.5, .9, normalize(i.normal).y), big = noise2(i.uv * 21.); vec3 c; float rough = .65; s.metallic = 0.; s.scatter = vec3(0.);
    if (kind < .5) {
        // Violet grey, and over it the red mask with a clear edge. It is wine in the folds and nearly orange on what stands out.
        vec3 dark = mix(vec3(.040, .032, .046), vec3(.150, .110, .115), .30 * big + .75 * up * open), red = mix(mix(vec3(.100, .006, .022), vec3(.400, .022, .016), smoothstep(.10, .60, open)), vec3(.600, .075, .024), smoothstep(.55, 1., open) * up * .8);
        dark = mix(dark, mix(vec3(.170, .090, .085), vec3(.560, .400, .330), .25 * big + .75 * open), smoothstep(-.15, -.75, i.color.x + .25 * (big - .5))); float mask = smoothstep(.40, .60, i.color.x); c = mix(dark, red, mask); c = mix(c, vec3(.022, .012, .020), (1. - abs(2. * smoothstep(.12, .88, i.color.x) - 1.)) * .7 * step(.02, i.color.x)); c = mix(c, vec3(.100, .066, .056), clamp(i.color.w, 0., 1.));
        float wet = smoothstep(.15, .7, -i.color.w); c = mix(c, vec3(.200, .040, .055) * mix(.25, 1., open), wet); rough = mix(.62, .28, wet);
    } else if (kind < 1.5) { c = mix(vec3(.018, .015, .022), vec3(.110, .090, .095), i.color.x * .5 + .4 * up); rough = .32; }
    else if (kind < 2.5) {
        // Black around a broad gold ring, and a small pupil.
        vec2 e = i.color.xy * 2. - 1.; float r = i.color.w < 0. ? 1. : length(e), ring = 1. - smoothstep(.70, .76, r), hole = 1. - smoothstep(.20, .24, r); vec3 gold = mix(vec3(1., .62, .08), vec3(.80, .22, .02), smoothstep(.30, .72, r)); c = mix(vec3(.012, .008, .010), gold, ring); c = mix(c, vec3(.004), hole); rough = .10;
        s.emissive += gold * ring * (1. - hole) * (.12 + 1.1 * i.instance.x) + vec3(1., .42, .08) * i.instance.y * .16 * (.10 * ring + 1.6 * (1. - smoothstep(.12, .24, r))); open = 1.;
    } else if (kind < 3.5) { c = mix(vec3(.260, .150, .070), vec3(.820, .730, .550), smoothstep(.05, .45, i.color.x + .2 * big)); rough = .32; open = max(open, .8); }
    else if (kind < 4.5) { c = mix(vec3(.140, .022, .036), vec3(.340, .085, .085), open); rough = .28; }
    else if (kind < 5.5) { c = mix(vec3(.150, .028, .036), vec3(.420, .105, .100), i.color.y * smoothstep(0., .5, i.color.x)); rough = .30; }
    else if (kind < 6.5) { c = mix(vec3(.420, .018, .016), vec3(.240, .020, .024), step(.5, fract(i.uv.x * 14. + i.uv.y * 22.))); rough = .7; }
    else if (kind < 7.5) { c = mix(vec3(.520, .060, .014), vec3(.560, .180, .022), smoothstep(.45, .75, i.color.x)); c = mix(c, c * vec3(.5, .35, .4), smoothstep(.7, 1., i.color.w)); }
    else if (kind < 8.5) { c = mix(vec3(.014, .010, .012), vec3(.62, .40, .12), smoothstep(.30, .34, i.color.w) * smoothstep(.62, .58, i.color.w)); rough = .25; open = 1.; }
    else { c = mix(vec3(.300, .235, .175), vec3(.760, .660, .470), .4 * big + .6 * up) * mix(.45, 1., smoothstep(0., .3, i.color.w)); rough = .85; }
    vec2 cut = kind < .5 || kind > 2.5 && kind < 5.5 ? cutAt(i.position, i.data, .5) : vec2(0.); float blood = clamp(max(cut.x, cut.y), 0., 1.); c = mix(c, mix(vec3(.170, .008, .008), vec3(.040, .002, .004), cut.x), blood * .95); rough = mix(rough, .3, blood);
    s.baseColor = c * (kind < .5 ? mix(vec3(.42, .36, .50), vec3(1.), smoothstep(0., .6, open)) : vec3(1.)); s.roughness = rough; s.occlusion = mix(.40, 1., open); s.alpha = 1.;
}
