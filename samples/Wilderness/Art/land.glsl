// The country beyond the resident ground: forest that is only a color, rock and scree above it, and snow on the peaks.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), fine = 1. - smoothstep(300., 900., away);
    // Averages of several sizes. The finest fade out before they would shimmer.
    float wide = noise2(p.xz * .006) * .6 + noise2(p.xz * .017 + 7.) * .4;
    float middle = noise2(p.xz * .045 + p.y * .03) * .6 + noise2(p.xz * .11) * .4;
    float crowns = mix(.5, noise2(p.xz * .21) * .6 + noise2(p.xz * .47) * .4, fine);
    float steep = 1. - i.normal.y;
    float bare = smoothstep(.0, .3, (p.y - 150.) * .005 + steep * .9 - .2 + (wide - .5) * .5 + (middle - .5) * .25);
    float snow = smoothstep(.0, .25, (p.y - 285.) * .007 - steep * 1.5 + (wide - .5) * .35 + (middle - .5) * .3);
    vec3 forest = mix(vec3(.012, .024, .012), vec3(.045, .07, .026), crowns * .7 + wide * .3);
    vec3 stone = mix(vec3(.1, .098, .095), vec3(.21, .2, .185), middle);
    s.baseColor = mix(mix(forest, stone, bare), vec3(.5, .54, .6), snow);
    s.occlusion = mix(.6 + .4 * crowns, .9, bare);
    s.roughness = .95;
    s.metallic = 0.;
}
