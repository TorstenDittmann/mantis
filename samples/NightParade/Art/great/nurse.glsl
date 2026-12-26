// She who lies in the hall of roots, painted. Vertex color: x how much a place was eaten and has closed again, how near an edge, or how dark a root is, y how open to the light, z how far it is wood, how brown the cloth is, or how far along a root, w what it is: 1 skin, 2 cloth, 3 root, 4 the sash, 5 a young leaf. The coordinates are metres, along first.
//   instance: x how bright the sap runs in her, y how far she has dried out, z how far the wall holds her
//= HAND vec4(.9, 5., .7, .14) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w + .5), open = clamp(i.color.y, 0., 1.), at = i.color.z, up = smoothstep(-.4, .9, normalize(i.normal).y), big = noise2(i.uv * vec2(3., 9.)), long_ = noise2(vec2(i.uv.x * 4., i.uv.y * 70.)), glow = i.instance.x, rough = .85, crack = 0.; vec3 c;
    vec3 bark = mix(vec3(.036, .024, .030), vec3(.255, .150, .100), .45 * long_ + .60 * up); crack = smoothstep(.34, .24, long_);
    if (kind < 1.5) {
        // Old skin as pale as a mushroom. Toward hands and feet it is bark, and in its cracks the sap runs. Where people have eaten it has closed again, smooth and round.
        float wood = smoothstep(.34, .52, at + .16 * (long_ - .5)), eaten = smoothstep(.25, .6, i.color.x); vec3 skin = mix(vec3(.330, .235, .220), vec3(.640, .515, .400), .35 * big + .70 * up); c = mix(skin, bark, wood); c = mix(c, mix(vec3(.420, .160, .060), vec3(.780, .590, .400), smoothstep(.45, .80, i.color.x)), eaten); crack *= wood * (1. - eaten); rough = .7;
    } else if (kind > 4.5) { c = mix(vec3(.070, .110, .044), vec3(.400, .440, .130), .3 * i.color.x + .4 * at + .4 * up); crack = 0.; s.translucency = vec3(.20, .24, .05); }
    else if (kind > 2.5 && kind < 3.5) { c = mix(bark, bark * vec3(1.7, 1.6, 1.4), 1. - i.color.x); c = mix(c, vec3(.560, .440, .300), smoothstep(.80, .98, at)); crack *= smoothstep(.35, .7, i.color.x); }
    else {
        // The white for one night, worn for forty years. The sap has risen in it from the ground, with a dark line where it stopped.
        c = mix(vec3(.420, .380, .420), vec3(.780, .720, .600), clamp(.30 * big + .85 * smoothstep(-.75, .35, normalize(i.normal).y) * open, 0., 1.)); if (kind > 3.5) c = mix(vec3(.150, .070, .040), vec3(.620, .360, .130), .4 * big + .6 * up); float brown = at + .22 * (big - .5) * smoothstep(0., .2, at); c = mix(c, mix(vec3(.130, .072, .060), vec3(.400, .235, .130), .4 * big + .6 * up), smoothstep(.36, .44, brown)); c = mix(c, vec3(.052, .032, .036), smoothstep(.74, .86, brown)); c *= 1. - .45 * smoothstep(.05, .02, abs(brown - .40)); c = mix(c, c * vec3(.55, .46, .46), i.color.x * .7); crack = 0.;
    }
    // While the wall holds her she is of its colour. Only her breast and her face are pale.
    float wall = i.instance.z; if (wall > 0. && kind > 1.5) { float side = abs(i.position.x + 1194.), high = i.position.y + 3.62, edge = max(smoothstep(.20, .44, side + .16 * (big - .5)), smoothstep(1.35, .55, high + .5 * (big - .5))) * wall; c = mix(c, bark, edge * .93); crack = max(crack, smoothstep(.34, .24, long_) * edge); }
    float dry = i.instance.y; c = mix(c, vec3(dot(c, vec3(.35, .45, .20))) * vec3(1.02, .95, .92), dry * .8); s.emissive += vec3(1.10, .38, .070) * crack * (.10 + glow) * (1. - dry) * .8;
    s.baseColor = c * mix(vec3(.40, .33, .46), vec3(1.), smoothstep(0., .75, open)); s.roughness = mix(rough, .95, dry); s.metallic = 0.; s.occlusion = mix(.35, 1., open); s.snow = 0.; s.alpha = 1.;
}
