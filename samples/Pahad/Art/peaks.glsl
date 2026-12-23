// Forested foothills below, rock and snow above. The mesh has the crests, and this adds gullies, ledges and trees.
float folds(vec2 p) {
    float h = 0., size = .5;
    for (int k = 0; k < 6; k++) {
        h += noise2(p) * size;
        p = mat2(1.7, 1.15, -1.15, 1.7) * p + 3.1;
        size *= .52;
    }
    return h;
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), rag = noise2(p.xz * .035) * .6 + noise2(p.xz * .11) * .4;
    float high = smoothstep(20., 80., p.y + 30. * (rag - .5));
    float step_ = max(.6, away * .0018), scale = mix(.03, .019, high);
    vec2 q = p.xz;
    float h = folds(q * scale);
    vec2 slope = vec2(folds((q + vec2(step_, 0.)) * scale) - h, folds((q + vec2(0., step_)) * scale) - h) / step_;
    vec3 n = normalize(i.normal - vec3(slope.x, 0., slope.y) * mix(3., 17., high));
    // Below the tree line every crown catches the light.
    float crowns = noise2(p.xz * .55) * .6 + noise2(p.xz * 1.3) * .4;
    n = normalize(n + vec3(noise2(p.xz * .55 + 3.) - .5, 0., noise2(p.xz * .55 + 9.) - .5) * 1.5 * (1. - high));
    vec3 wood = mix(vec3(.018, .042, .018), vec3(.05, .085, .026), crowns * .75 + .35 * (rag - .3));
    wood = mix(wood, vec3(.08, .1, .035), smoothstep(.62, .78, noise2(p.xz * .02 + 4.)) * .7);
    // Layers of rock tilt through the range.
    float ledge = noise2(vec2((p.y + p.x * .3 + 12. * rag) * .22, p.z * .012)), crack = smoothstep(.2, .7, h);
    vec3 rock = mix(vec3(.075, .07, .078), vec3(.25, .225, .21), ledge * .55 + rag * .25 + crack * .25);
    float bare = smoothstep(44., 78., p.y + 46. * (rag - .5) + 26. * (h - .5));
    float snow = smoothstep(66., 108., p.y + 56. * (rag - .5) + 34. * (h - .5)) * smoothstep(.42, .62, n.y + .28 * (h - .45) + .1 * (ledge - .5));
    s.baseColor = mix(mix(wood, rock, bare), vec3(.84, .88, .95), snow);
    s.normal = normalize(mix(n, i.normal, .3 * snow));
    s.occlusion = mix(.55 + .45 * crowns, .6 + .4 * crack, bare);
    s.roughness = mix(.95, .55, snow);
    s.metallic = 0.;
    // Air lies in front of what is far away, thickest in the valleys.
    float air = 1. - exp(-max(away - 90., 0.) * .0011 * mix(1.35, .75, smoothstep(0., 190., p.y)));
    s.emissive = vapor.rgb * vec3(.66, .78, 1.) * .8 * air;
    s.baseColor *= 1. - air;
    s.roughness = 1.;
}
