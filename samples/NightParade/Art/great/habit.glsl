// The habit of the abbot, painted: red-brown wool, a pale one below, a sash of old gold and a red cord. Vertex color: x which cloth (tenths, see TenguRobe), y how open to the light, z how near an edge that frays (1 at the edge), w 1 cloth, 2 cord. The coordinates are metres.
//= HAND vec4(1., 4., .7, .16) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float layer = floor(i.color.x * 10.), kind = floor(i.color.w - .5), open = clamp(i.color.y, 0., 1.), up = smoothstep(-.5, .9, normalize(i.normal).y), big = .6 * noise2(i.uv * 2.3 + layer * 7.) + .4 * noise2(i.uv * 6. + 3.); vec3 c;
    if (kind > .5) c = mix(vec3(.200, .014, .022), vec3(.420, .030, .024), step(.5, fract(i.uv.x * 30. + i.uv.y * 24.)));
    else if (layer < 3.5) c = mix(vec3(.260, .150, .040), vec3(.660, .440, .130), .5 * big + .5 * up);
    else if (layer < 4.5) c = mix(vec3(.220, .180, .160), vec3(.500, .430, .340), .6 * big + .4 * up);
    else {
        c = mix(vec3(.060, .030, .030), vec3(.200, .105, .070), .7 * big + .35 * up);
        // Mended in a few places with blue, and one row of large stitches round each.
        vec2 cell = floor(i.uv / .62 + .3), at = abs(fract(i.uv / .62 + .3) - .5); float pick = hash21(cell + 4.), in_ = max(at.x / .34, at.y / .26); if (pick > .72) { c = mix(c, mix(vec3(.040, .060, .100), vec3(.105, .145, .200), big + .3 * up), smoothstep(1.02, .98, in_)); c = mix(c, vec3(.56, .50, .42), smoothstep(.05, .03, abs(in_ - .88)) * step(.45, fract((i.uv.x + i.uv.y) * 26.))); }
    }
    // The hem is dark from three hundred years of wet grass.
    c = mix(c, vec3(.045, .032, .036), .7 * smoothstep(.2, 1., i.color.z) * step(kind, .5)); if (dot(normalize(i.normal), i.view) < 0.) c *= vec3(.42, .38, .50);
    s.baseColor = c * mix(vec3(.40, .34, .48), vec3(1.), smoothstep(0., .8, open)); s.roughness = .85; s.metallic = 0.; s.translucency = c * .08; s.occlusion = mix(.45, 1., open); s.snow = 0.; s.alpha = 1.;
}
