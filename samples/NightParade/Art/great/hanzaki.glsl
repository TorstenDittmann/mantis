// The giant salamander from under the bell, painted: slate and river brown with large black pools above, pale as a mushroom below, and red where it breathes. Vertex color: x how far to the tip, or on the skin the dark stripe through the eyes, y how open to the light, z how pale, w what it is: 1 skin, 2 the inside of the mouth, 3 teeth, 4 eyes, 5 rope, 6 gills. The coordinates are metres, along the body first.
//   instance: x height of the water over the bottom of the world, y how angry it is
//= HAND vec4(.8, 4., .65, .12) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w + .5), open = clamp(i.color.y, 0., 1.), pale = clamp(i.color.z, 0., 1.), x = clamp(i.color.x, 0., 1.), angry = i.instance.y, up = smoothstep(-.5, .9, normalize(i.normal).y); vec2 uv = i.uv; float big = noise2(uv * vec2(1.1, 1.6) + 3.), mid = noise2(uv * vec2(3.2, 5.) + 9.); vec3 c; float rough = .45; s.translucency = vec3(0.); s.scatter = vec3(0.); s.specular = .5;
    if (kind < 1.5) {
        // Large pools of black with a brown shore, as if somebody had dropped ink on wet paper.
        float pool = .62 * noise2(uv * vec2(1.7, 2.5) + 17.) + .38 * noise2(uv * vec2(4.1, 5.3) + 5.), ink = smoothstep(.55, .59, pool), shore = smoothstep(.47, .54, pool) * (1. - ink);
        vec3 back = mix(vec3(.040, .044, .056), vec3(.128, .122, .088), .75 * up + .25 * mid); back = mix(back, vec3(.215, .140, .085), .55 * smoothstep(.45, .75, big) * up); back = mix(back, vec3(.250, .175, .110), .6 * shore); back = mix(back, mix(vec3(.013, .012, .020), vec3(.036, .036, .050), up), max(ink, smoothstep(.35, .6, x)));
        vec3 under = mix(vec3(.190, .080, .105), vec3(.360, .185, .175), .55 * up + .45 * big); under = mix(under, vec3(.200, .185, .185), .55 * smoothstep(.50, .62, mid)); under *= mix(vec3(1.), vec3(.55, .42, .52), .8 * smoothstep(.50, .60, pool)); c = mix(back, under, smoothstep(.42, .58, pale + .16 * (mid - .5))); rough = mix(.30, .42, pale); s.specular = .6;
    } else if (kind < 2.5) { c = mix(vec3(.035, .006, .012), mix(vec3(.300, .045, .045), vec3(.560, .200, .165), x), smoothstep(.05, .7, open)); rough = .28; }
    else if (kind < 3.5) { c = mix(vec3(.300, .215, .130), vec3(.780, .720, .560), smoothstep(0., .5, x)); rough = .35; }
    else if (kind < 4.5) { float ring = 1. - smoothstep(.46, .56, x); vec3 light = mix(mix(vec3(1., .93, .66), vec3(.80, .62, .22), smoothstep(.1, .5, x)), vec3(1., .26, .06), clamp(angry, 0., 1.)); c = mix(vec3(.010, .009, .013), light, ring); s.emissive += light * ring * max(0., .7 + 1.3 * angry); rough = .12; }
    else if (kind < 5.5) { float strand = noise2(vec2(uv.x * 3., uv.y * 60.)); c = mix(vec3(.170, .125, .070), vec3(.560, .440, .240), .5 * up + .5 * strand); c = mix(c, vec3(.110, .150, .055), .7 * smoothstep(.55, .7, big)); rough = .8; }
    else { vec3 deep = mix(vec3(.095, .008, .022), vec3(.430, .026, .034), .5 * up + .5 * x); c = mix(deep, vec3(.780, .220, .130), smoothstep(.70, 1., x) * .8); s.emissive += vec3(.55, .030, .020) * x * max(0., .05 + .75 * angry); s.translucency = vec3(.30, .03, .03); rough = .35; }
    s.baseColor = c * mix(vec3(.40, .34, .50), vec3(1.), smoothstep(0., .8, open)); s.roughness = rough; s.metallic = 0.; s.occlusion = mix(.35, 1., open); s.snow = 0.; s.alpha = 1.;
}
