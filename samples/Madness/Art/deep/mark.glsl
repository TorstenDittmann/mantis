// What somebody has left on the floor: instance.x is the kind, 0 for the scrapes of two runners, 1 for a place where something burnt, 2 for spilt petrol, 3 for
// the soot of a lamp that has long burnt before a wall, 4 for frost that grows out of a corner, with V as the way from it,
// and instance.y tells one mark from the next. UV is in metres from the middle, or from the start of the way along V. The vertex colour says how strong it is.
float cloudy(vec2 p) { return .6 * noise2(p) + .28 * noise2(p * 2.3 + 9.1) + .12 * noise2(p * 5.1 + 3.7); }
// How thick the frost is: closed in the corner, then feathers that reach out from it, each a little to one side.
float hoar(vec2 p, float seed) {
    float reach = .16 + .80 * smoothstep(.28, .8, cloudy(vec2(p.x * .9 + seed, seed)));
    float feather = noise2(vec2(p.x * 26. + 5. * noise2(p * 7.) + seed, p.y * 6.)) * .6 + noise2(vec2((p.x + p.y * .6) * 74., (p.y - p.x * .4) * 21.)) * .4;
    return clamp(1.15 - p.y / reach + 1.1 * (feather - .5), 0., 1.) * (.55 + .45 * noise2(p * 120.));
}
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.instance.x, seed = i.instance.y * 37.3; vec2 p = i.uv; vec3 color; float alpha, rough;
    if (kind < .5) {
        // Two runners, with grit under them that cuts long thin lines. Dust is pushed up beside them, and what hung down between them has swept the stone.
        float off = abs(p.x) - .29, side = p.x < 0. ? 3.1 : 8.7;
        float skip = smoothstep(.46, .74, cloudy(vec2(side + seed, p.y * .8)) + .35 * noise2(vec2(side + p.x * 30., p.y * 5.)));
        float line = smoothstep(.35, .75, noise2(vec2(p.x * 210. + side, p.y * .55 + seed)) * .75 + .35 * noise2(vec2(p.x * 520., p.y * 1.7)));
        float under = (1. - smoothstep(.024, .034, abs(off + .006 * (noise2(vec2(side, p.y * 1.4)) - .5)))) * skip;
        float ridge = exp(-pow((abs(off) - .052) * 55., 2.)) * cloudy(vec2(p.x * 40., p.y * 9.));
        float swept = (1. - smoothstep(.17, .24, abs(p.x) + .05 * cloudy(vec2(p.x * 9., p.y * 2.)))) * smoothstep(.45, .7, noise2(vec2(p.x * 60. + seed, p.y * .35)));
        color = mix(vec3(.10, .095, .088), vec3(.40, .385, .35), under * (.35 + .65 * line)); color = mix(color, vec3(.24, .23, .21), ridge * (1. - under));
        alpha = max(under * (.15 + .75 * line), max(ridge * .6, swept * .38)); rough = .92;
    } else if (kind < 1.5) {
        // Soot, thick in the middle, and pale ash where it was hottest.
        float r = length(p) + .16 * (cloudy(p * 5. + seed) - .5), ash = smoothstep(.17, .05, r + .10 * (noise2(p * 31.) - .5)), fleck = smoothstep(.72, .80, noise2(p * 95. + seed));
        color = mix(vec3(.010, .009, .009), vec3(.30, .29, .28) * (.55 + .7 * noise2(p * 60.)), ash * .8); color = mix(color, vec3(.42, .41, .40), fleck * smoothstep(.5, .15, r) * .7);
        alpha = (1. - smoothstep(.16, .58, r)) * (.80 + .3 * noise2(p * 24.)); rough = .97;
    } else if (kind > 3.5) {
        float h = hoar(p, seed); alpha = smoothstep(.10, .42, h) * .94; color = mix(vec3(.17, .195, .215), vec3(.42, .455, .48), h); rough = .88;
        // It stands up from the stone, so the light catches one side of every feather.
        vec3 n = normalize(i.normal), px = dFdx(i.position), py = dFdy(i.position), r1 = cross(py, n), r2 = cross(n, px); float area = dot(px, r1);
        if (abs(area) > 1e-9) s.normal = normalize(n - .012 * sign(area) * (dFdx(h) * r1 + dFdy(h) * r2) / max(abs(area), 1e-7));
    } else if (kind > 2.5) {
        // It rises from the lamp, widens, and ends in wisps. V is the height.
        float h = p.y + .9, wide = .10 + .24 * h, side = p.x + .05 * sin(h * 3.1 + seed) + .10 * (cloudy(vec2(p.x * 3., h * 1.1) + seed) - .5);
        alpha = exp(-pow(side / wide, 2.) * 1.6) * smoothstep(0., .35, h) * (1. - smoothstep(.7, 1.8, h + .5 * (cloudy(p * 2.7 + seed) - .5))); alpha *= .62 * (.75 + .4 * noise2(p * 21.)); color = vec3(.012, .010, .009); rough = .98;
    } else {
        // It ran along the joints, and it has not dried.
        float r = length(p * vec2(1., .72)) + .34 * (cloudy(p * 2.6 + seed) - .5); alpha = 1. - smoothstep(.42, .50, r); float deep = 1. - smoothstep(.20, .46, r);
        color = vec3(.035, .030, .024); alpha *= mix(.55, .78, deep); rough = mix(.38, .09, deep);
        // The thin skin on it shows colours where the light falls flat.
        vec3 eye = normalize(cameraPosition() - i.position); float film = 5. * cloudy(p * 3.4 + seed) + 3. * dot(eye, vec3(0., 1., 0.)); color += deep * .035 * (.5 + .5 * cos(6.283 * (film + vec3(0., .33, .67))));
    }
    s.baseColor = color; s.roughness = rough; s.metallic = 0.; s.alpha = clamp(alpha, 0., 1.) * i.color.r;
}
