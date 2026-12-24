// The country beyond the resident ground: woods that are only a color, meadows between them, and rock and old snow on the
// mountains. color holds the shares of wood, evergreens, rock and snow.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), fine = 1. - smoothstep(250., 700., away);
    float crowns = mix(.5, noise2(p.xz * .23) * .6 + noise2(p.xz * .51) * .4, fine);
    float middle = noise2(p.xz * .05) * .6 + noise2(p.xz * .13) * .4;
    vec3 meadow = vec3(.075, .105, .028) * turf.rgb * (.8 + .4 * middle);
    // The trees of a wood turn on different days, and some of them never.
    vec3 broad = woods.rgb * mix(vec3(.75, .85, 1.), vec3(1.3, 1.1, .8), middle);
    vec3 forest = mix(broad, vec3(.022, .045, .024), smoothstep(-.12, .12, i.color.g - .5 + (middle - .5) * .7)) * (.55 + .8 * crowns);
    s.baseColor = mix(meadow, forest, smoothstep(.35, .65, i.color.r + (middle - .5) * .5));
    s.baseColor = mix(s.baseColor, mix(vec3(.13, .125, .12), vec3(.27, .26, .245), middle), smoothstep(.3, .7, i.color.b + (middle - .5) * .4));
    s.baseColor = mix(s.baseColor, vec3(.62, .66, .72), smoothstep(.35, .65, i.color.a + (middle - .5) * .6));
    s.roughness = .95;
    s.metallic = 0.;
    s.alpha = 1.;
}
