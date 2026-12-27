// Snow that has only begun to lie. The engine lays it in soft spots, so here it goes where wind and shape would put it: low first, along the wind, with an edge. Rise is 0 in a hollow and 1 on what stands out.
float snowLies = 0.; vec3 snowPrint = vec3(1.);
void snowed(inout Surface s, vec3 p, vec3 n, float rise, float edge) {
    float cover = night.y; if (cover <= .01) return;
    s.snow = 0.; float level = smoothstep(.35, .72, n.y); if (level <= 0.) return;
    vec2 w = vec2(p.x * .8 + p.z * .6, p.z * .8 - p.x * .6); float drift = .50 * noise2(w * vec2(.42, 1.25)) + .30 * noise2(w * vec2(1.7, 3.9) + 3.) + .20 * noise2(w * 9.7 + p.y * 3.);
    float deep = .5 + (cover - .5) * .74 - (1. - level) * .25 - .60 * drift - .40 * rise + smoothstep(.85, .97, cover), lies; if (deep < -.06) return;
    // What a roof keeps off is taken from the depth, so the wind tears that border as it tears every other.
    deep -= 2.1 * snowShelter(p); lies = smoothstep(0., edge, deep); if (deep < -.06) return;
    vec3 track = snowTrack(p); lies *= 1. - smoothstep(.75, 1., track.z); snowPrint = mix(vec3(1.), vec3(.40, .54, .76), smoothstep(.10, .34, track.z));
    s.baseColor *= 1. - .30 * smoothstep(-.06, 0., deep) * (1. - lies); s.baseColor = mix(s.baseColor, mix(vec3(.66, .71, .78), whiteOf(p), smoothstep(0., .10, deep)) * snowPrint, lies);
    // A print is one flat blue shape, as those of the wolves are (Pass/WhiteRoads.cs): a trail must be read from ten steps away, by night and in a storm.
    s.normal = normalize(mix(s.normal, n + .10 * vec3(track.x, 0., track.y), lies * .85)); s.roughness = mix(s.roughness, .7, lies); s.specular = mix(s.specular, 1., lies); s.occlusion = mix(s.occlusion, 1. - .45 * track.z, lies * .8); s.wet *= 1. - lies; s.puddles *= 1. - lies; snowLies = lies;
}
// Where feet and runners go the snow is pressed: a pale way with a blue bank on either side, so that one sees at night where it leads. Way is 0 beside it and 1 in its middle.
void snowWay(inout Surface s, vec3 p, float way) {
    if (snowLies <= .01 || way <= .02) return; float torn = .16 * (noise2(p.xz * .9 + 21.) - .5) + .10 * (noise2(p.xz * 2.6 + 5.) - .5), w = way + torn, band = smoothstep(.34, .44, w), bank = smoothstep(.14, .30, w) * (1. - band), rut = smoothstep(.05, .025, abs(w - .80)) * smoothstep(.35, .5, noise2(p.xz * .21 + 9.));
    // The long road over the pass has runners and prints of its own (Pass/WhiteRoads.cs).
    if (p.x < -905. && p.z < -262.) rut = 0.;
    vec3 pale = mix(vec3(.90, .86, .82), vec3(.90, .92, 1.), night.x) * (.93 + .14 * noise2(p.xz * vec2(1.3, .7)));
    s.baseColor = mix(s.baseColor, s.baseColor * mix(vec3(.72, .81, .96), vec3(.58, .69, .90), night.x), bank * snowLies); s.baseColor = mix(s.baseColor, pale * snowPrint * mix(vec3(1.), vec3(.70, .78, .92), rut), band * snowLies * .92);
}
