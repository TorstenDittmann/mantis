// An orca. The vertex color is where the point lies on the resting body in metres (nose at z = -3.7, tail at 3.8), and what it is:
//   0 skin, 1 inside the mouth, 2 a tooth (y along it), 3 the eye (x, y, z on a ball of one), 4 a flipper, 5 a fluke. instance.w is a number of its own,
//   instance.y how wet it is and instance.z the seconds that move the water.
float line2(vec2 p, vec2 a, vec2 b) { vec2 d = b - a; float t = clamp(dot(p - a, d) / dot(d, d), 0., 1.); return length(p - a - d * t); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float t = i.color.w, kind = floor(t + .5); vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float own = i.instance.w;
    s.alpha = 1.; s.metallic = 0.; s.occlusion = 1.; s.scatter = vec3(0.); s.emissive = vec3(0.);
    float broad = noise2(p.zy * 2.3 + own * 9. + p.x), fine = noise2(vec2(p.z * 23., p.y * 19. + p.x * 17.)), grain = noise2(vec2(p.z * 140., p.y * 90. + p.x * 110.));
    if (kind == 3.) { float ring = length(p.yz); s.baseColor = mix(vec3(.003), vec3(.030, .022, .018), smoothstep(.42, .55, ring)); s.roughness = .04; s.normal = n; return; }
    if (kind == 2.) { s.baseColor = mix(vec3(.34, .27, .17), vec3(.66, .60, .48), smoothstep(0., .7, p.y)) * (.8 + .3 * fine); s.roughness = .25; s.normal = n; s.scatter = vec3(.1, .07, .04); return; }
    vec3 black = mix(vec3(.010, .011, .013), vec3(.024, .024, .026), broad), white = mix(vec3(.62, .62, .58), vec3(.74, .75, .73), broad); white = mix(white, vec3(.52, .47, .32), smoothstep(.55, .85, noise2(p.zy * 3.1 + 7.)) * .45);
    // The white: chin and throat, a narrow band between the flippers, the belly, and a lobe that runs up the flank toward the tail.
    float z = p.z, wave = .035 * (noise2(vec2(z * 5., own * 9.)) - .5);
    float low = mix(.02, -.52, smoothstep(-2.75, -1.9, z)); low = mix(low, -.70, smoothstep(-1.9, -1.3, z)); low = mix(low, -.50, smoothstep(-.6, .5, z)); low = mix(low, -1.2, smoothstep(2.1, 2.9, z));
    float lobe = smoothstep(.62, 0., length(vec2((z - 1.55 - (p.y + .35) * .9) / .85, (p.y + .22) / .58))) ; float belly = max(smoothstep(.012, -.012, p.y - low - wave), smoothstep(.02, .06, lobe - .05 + wave));
    // The patch behind the eye, and the grey saddle behind the fin.
    // It is round in front, lies aslant, lower towards the nose, and runs out to a point behind.
    vec2 e = vec2(z + 2.42, p.y - .33); e = vec2(e.x * .93 + e.y * .37, e.y * .93 - e.x * .37); float back = clamp(e.x / .46, 0., 1.); float patch2 = smoothstep(1.05, .97, length(e / vec2(e.x > 0. ? .46 : .22, .125 * (1. - .62 * back) + .02)) + wave * 1.6) * step(.12, abs(p.x));
    float saddle = smoothstep(1.05, .75, length(vec2((z - 1.12 + .5 * abs(p.x)) / .62, (p.y - .82) / .42)) + .25 * (broad - .5)) * step(kind, .5) * smoothstep(1.02, .92, p.y);
    float under = kind == 5. ? smoothstep(.0, -.4, i.normal.y) : 0.; float pale = kind == 4. ? 0. : kind == 5. ? under * smoothstep(1.12, .95, abs(p.x)) : max(belly, patch2);
    vec3 c = mix(mix(black, vec3(.13, .135, .14), saddle), white, pale);
    // Teeth of others have drawn lines over it, three or four beside each other.
    float marks = 0.; for (int k = 0; k < 7; k++) { float h = hash21(vec2(float(k), own * 17.)), g = hash21(vec2(float(k) + 9., own * 31.)); vec2 at = vec2(mix(-2.6, 2.4, h), mix(-.3, .75, g)), way = vec2(.45 + .5 * g, .28 * (h - .5)), side = vec2(-way.y, way.x) / length(way) * .045; for (int r = 0; r < 4; r++) { vec2 o = side * float(r); float wig = .010 * sin(z * 5. + h * 30.) + .02 * (z - at.x) * (float(r) - 1.5); marks = max(marks, smoothstep(.0085, .002, line2(vec2(z, p.y + wig), at + o, at + way * (.7 + .3 * hash21(vec2(float(r), h))) + o)) * (.4 + .6 * fine)); } }
    c = mix(c, mix(vec3(.10, .10, .105), vec3(.40, .33, .30), pale), marks * (kind == 0. ? .8 : 0.));
    c *= .86 + .28 * grain; float rough = mix(.16, .30, fine * .6 + marks * .4);
    if (kind == 1.) { c = mix(vec3(.30, .10, .09), vec3(.46, .20, .17), broad) * (.75 + .5 * fine); rough = .14; s.scatter = vec3(.35, .10, .07); }
    else {
        // Skin like wet rubber: nearly smooth, with shallow creases across the body and water that runs off.
        vec2 q = vec2(z * 9., p.y * 2.6 + p.x * 2.6); vec3 bump = vec3(noise2(q), noise2(q + 31.), noise2(q.yx * 1.7 + 11.)) - .5; vec3 drops = vec3(noise2(p.zy * 47. + p.x * 31.), noise2(p.yz * 53. + 9.), noise2(p.zy * 41. - p.x * 37.)) - .5; n = normalize(n + bump * .07 + drops * .045 - marks * .05);
        // Sheets that slide down the flanks, and between them threads that wander.
        float wet = i.instance.y, down = p.y + i.instance.z * 1.5, bend = z + .05 * sin(down * 5. + z * 3.); float a = noise2(vec2(bend * 15., down * 1.3)), b = noise2(vec2(bend * 38. + 5., down * 2.6 + z)); float run = smoothstep(.70 - .30 * wet, .92 - .25 * wet, a) * .7 + smoothstep(.72 - .2 * wet, .85, b) * .6; run = min(1., run) * wet;
        n = normalize(n + vec3(0., 0., 1.) * (a - .5) * run * .5 + vec3(1., 0., 0.) * (b - .5) * run * .4); rough = mix(rough, .05, run); c = mix(c, c + vec3(.045, .055, .062), run * smoothstep(.45, .9, b));
    }
    s.baseColor = c; s.roughness = rough; s.specular = 1.; s.normal = n;
}
