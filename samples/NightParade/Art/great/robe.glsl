// The robes of Sarugami, painted: red silk with large shells of gold, a pale one below it and an old blue one. Vertex color: x which one (tenths), y how open to the light, z how near the edge (1 at the edge), w 1 cloth, 2 straw rope, 3 paper. The coordinates are metres, down the cloth first.
//= HAND vec4(1.1, 4., .7, .16) HOLD .12
// Six-sided shells with a flower in each. 0 to 1.
float shells(vec2 p) {
    vec2 a = vec2(1., 1.7320508), h = a * .5, u = mod(p, a) - h, v = mod(p + h, a) - h; vec2 g = dot(u, u) < dot(v, v) ? u : v; vec2 q = abs(g); float edge = max(dot(q, normalize(a)), q.x), r = length(g), w = atan(g.y, g.x);
    return max(smoothstep(.055, .040, abs(edge - .43)), smoothstep(.03, .0, r - .17 - .08 * abs(cos(w * 3.))) - smoothstep(.07, .05, r));
}
void surface(inout Surface s, SurfaceInput i) {
    float layer = floor(i.color.x * 10.), kind = floor(i.color.w - .5), open = clamp(i.color.y, 0., 1.), up = smoothstep(-.4, .9, normalize(i.normal).y), big = noise2(i.uv * vec2(1.3, 3.1) + layer * 7.); vec3 c; float rough = .85;
    if (kind > 1.5) c = mix(vec3(.560, .540, .560), vec3(.920, .890, .800), .5 * big + .5 * up);
    else if (kind > .5) { float halm = noise2(vec2(i.uv.x * 3., i.uv.y * 60.)); c = mix(vec3(.200, .130, .060), vec3(.700, .530, .260), .5 * up + .5 * halm); }
    else if (layer < .5) {
        c = mix(vec3(.105, .010, .022), vec3(.360, .038, .026), .55 * big + .55 * up); float worn = smoothstep(.22, .40, noise2(i.uv * .9 + 21.)), gold = shells(i.uv.yx / .46 + .03 * vec2(noise2(i.uv * 3.), noise2(i.uv * 3. + 9.))) * worn * (1. - smoothstep(.1, .6, i.color.z)); c = mix(c, mix(vec3(.330, .160, .030), vec3(.820, .520, .130), .4 * big + .7 * up), gold); rough = mix(.85, .5, gold);
        // Mended in a few places with blue, and one row of large stitches round each.
        vec2 cell = floor(i.uv / 1.05 + .3), at = abs(fract(i.uv / 1.05 + .3) - .5); float pick = hash21(cell + 11.), in_ = max(at.x / .30, at.y / .24); if (pick > .80) { c = mix(c, mix(vec3(.036, .054, .098), vec3(.100, .145, .220), big + .3 * up), smoothstep(1.02, .98, in_)); c = mix(c, vec3(.66, .59, .47), smoothstep(.05, .03, abs(in_ - .87)) * step(.45, fract((i.uv.x + i.uv.y) * 13.))); }
    } else if (layer < 1.5) c = mix(vec3(.300, .250, .230), vec3(.700, .610, .460), .5 * big + .5 * up);
    else c = mix(vec3(.026, .036, .070), vec3(.085, .125, .200), .5 * big + .5 * up);
    // The hem is dark from three hundred years of wet leaves.
    c = mix(c, vec3(.040, .028, .034), .65 * smoothstep(.25, 1., i.color.z) * step(kind, .5)); if (dot(normalize(i.normal), i.view) < 0.) c *= vec3(.40, .36, .50);
    s.baseColor = c * mix(vec3(.38, .30, .46), vec3(1.), smoothstep(0., .8, open)); s.roughness = rough; s.metallic = 0.; s.translucency = c * .08; s.occlusion = mix(.45, 1., open); s.snow = 0.; s.alpha = 1.;
}
