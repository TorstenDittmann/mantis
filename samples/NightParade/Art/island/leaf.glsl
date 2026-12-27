//+ white.glsl
//+ snow.glsl
// Everything on the sheet of leaves. The vertex color says how open a place is to the sky. The metal of the picture is how thin the leaf is.
void surface(inout Surface s, SurfaceInput i) {
    // Only blossoms are this pale. Needles are pale too, but greener than red, and must not shine like petals: they stay a deep, cool green in the sun. Light goes from petal to petal inside such a crown, and stays white on its way.
    float open = max(i.color.r, .05), thin = s.metallic, pale = smoothstep(.5, .7, i.instance.b), bloom = pale * smoothstep(-.10, -.03, i.instance.r - i.instance.g), needle = pale - bloom;
    s.baseColor *= i.instance.rgb * mix(mix(.72, 1.02, bloom), 1.22, open) / open; s.occlusion *= mix(mix(.30, .72, bloom), 1., open);
    s.baseColor = mix(s.baseColor, vec3(dot(s.baseColor, vec3(.3, .6, .1))) * vec3(.80, .98, .92), .34 * needle); thin *= 1. - .55 * needle;
    s.translucency = s.baseColor * mix(vec3(1.5, 1.35, .9), vec3(1.55, 1.42, 1.50), bloom) * thin * mix(open, 1., .5 * bloom);
    s.metallic = 0.; s.specular = .22; s.roughness = max(s.roughness, .62); s.alpha = 1.;
    // Far away a wet leaf is smaller than a pixel, and its glint would only flicker. Close by a whole bush against the sun must not turn white either.
    s.wet *= .5 - .3 * smoothstep(12., 42., distance(i.position, cameraPosition()));
    // Snow lies on some plants and not on others. In deep snow every third one has bent and let its load slide off, and what carries one lets no light through. A brush stroke has one place for all of it, so finer spots than a plant would show its edges.
    if (night.y > .01) {
        vec3 p = i.position; float load = .55 * fract(dot(i.instance.rgb, vec3(317., 211., 97.))) + .45 * noise2(p.xz * 1.3 + p.y * vec2(1.7, 1.1)), kept = max(smoothstep(.38, .42, load), smoothstep(.8, .6, night.y));
        if (night.y < .97) { if (kept > .5) snowed(s, p, vec3(i.normal.x, abs(i.normal.y), i.normal.z), .22 + .95 * load + .30 * (1. - open), .05); else s.snow = 0.; s.translucency *= 1. - .85 * snowLies; }
        // Close by a load is a few heaps along the twig with green between them. A whole white leaf would show the comb of its needles.
        else { float near = 1. - smoothstep(5., 11., distance(p, cameraPosition())); if (near > 0.) kept *= mix(1., smoothstep(.50, .56, noise2(p.xz * 3.3 + p.y * vec2(3.1, 2.3))), near); s.snow *= kept; s.translucency *= 1. - .85 * kept; }
    }
}
