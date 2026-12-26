// The lord of the castle in the ice, painted: black armour that is blue in the light, red where one shall look, gold on the horns, and pale ice. Vertex color: x a tone, y how open to the light, z a place on the piece (0 its upper edge, 1 its lower), w what it is, and by its fraction how much rime lies there. The coordinates are metres.
//   1 plate, 2 iron, 3 cloth, 4 gilt, 5 cord, 6 hair, 7 ice, 8 black leather and bearskin, 9 eyes, 10 the blade
//   instance: x how far his eyes burn, y light of its own, z how far he has thawed
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w), rime = fract(i.color.w), tone = i.color.x, open = clamp(i.color.y, 0., 1.), at = i.color.z, thaw = i.instance.z, up = smoothstep(-.3, .9, normalize(i.normal).y), big = noise2(i.uv * 5. + tone * 31.); vec3 c; float rough = .7; s.translucency = vec3(0.); s.metallic = 0.;
    vec3 lacquer = mix(vec3(.014, .017, .034), vec3(.044, .056, .098), up * .75 + .45 * big), red = mix(vec3(.10, .008, .016), vec3(.30, .026, .022), .35 * up + .75 * big);
    if (kind < 1.5) {
        // Dark lacquer, and along the foot of each plate a broad binding: dull red, and white on the last row.
        c = lacquer; rough = .45; float foot = smoothstep(.66, .69, at) * smoothstep(.985, .965, at) * step(.1, tone); c = mix(c, tone > .5 ? mix(vec3(.26, .26, .29), vec3(.46, .45, .44), big) : red * .72, foot); rough = mix(rough, .85, foot);
    } else if (kind < 2.5) { c = tone > .85 ? red * 1.15 : lacquer; rough = tone > .85 ? .42 : .45; if (tone > .85) s.emissive += c * vec3(.13, .08, .06) * open; }
    else if (kind < 3.5) { c = tone > .6 ? mix(vec3(.40, .38, .36), vec3(.72, .69, .62), at) : mix(vec3(.030, .036, .070), vec3(.075, .088, .150), big); rough = .9; }
    else if (kind < 4.5) { c = mix(vec3(.24, .115, .030), vec3(.66, .40, .12), .5 * up + .6 * big); s.metallic = .35; rough = .42; }
    else if (kind < 5.5) { float turn = abs(fract(i.uv.y * 11.) - .5); c = mix(vec3(.46, .42, .36), vec3(.030, .030, .045), smoothstep(.16, .22, turn)); rough = .85; }
    else if (kind < 6.5) { c = mix(vec3(.36, .40, .48), vec3(.80, .82, .82), clamp(.25 + .5 * at + .4 * big, 0., 1.)); rough = .6; s.translucency = c * .25; }
    else if (kind < 7.5) {
        // Each side of a crystal has one tone. It is deep and blue at the root, and white at the point.
        c = mix(vec3(.070, .115, .190), vec3(.300, .420, .530), clamp(.15 + .55 * tone + .45 * at, 0., 1.)); c = mix(c, vec3(.72, .84, .88), smoothstep(.72, 1., at) * .8 + .35 * up * tone); rough = .28; s.specular = .8; s.translucency = vec3(.08, .14, .20); s.emissive += c * vec3(.020, .032, .045);
    }
    else if (kind < 8.5) { c = mix(vec3(.030, .026, .032), vec3(.085, .070, .075), big); rough = .85; }
    else if (kind < 9.5) { c = vec3(.40, .42, .43); rough = .10; s.emissive += vec3(.42, .72, 1.) * (.4 + 6. * i.instance.x); open = 1.; }
    else if (kind < 10.5) { c = mix(vec3(.16, .19, .25), vec3(.68, .74, .80), smoothstep(.50, .62, at)); s.metallic = .6; rough = .28; }
    else c = vec3(.25, .20, .18);
    // Snow lies in large patches on whatever looks up. It goes when he thaws, and leaves him wet.
    float frost = smoothstep(.40, .52, rime * (.35 + .75 * up) + .30 * (big - .5) - thaw * 1.2) * (kind < 5.5 || (kind > 7.5 && kind < 8.5) ? 1. : 0.); c = mix(c * mix(1., .7, clamp(thaw, 0., 1.)), vec3(.50, .62, .72), frost); rough = mix(mix(rough, .3, clamp(thaw, 0., 1.) * .6), .8, frost); s.metallic *= 1. - frost;
    // Shade is violet, never black.
    s.baseColor = c * mix(vec3(.34, .32, .46), vec3(1.), open); s.roughness = rough; s.occlusion = mix(.35, 1., open); s.emissive += c * i.instance.y; s.normal = normalize(i.normal); s.snow = 0.; s.alpha = 1.;
}
