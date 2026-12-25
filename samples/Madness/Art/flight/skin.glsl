// Everything that a plane is made of, from one mesh. The vertex color says which material (r), how worn an edge is (g) and which kind of it (b).
// UV is in metres. For ribbed metal U runs across the ribs.
//   cold    rime on it, snow on what looks up, ice for sand that has polished it, how much light the dials have of their own
//   storm   the way the wind blew on X and Z, oil and soot, dark as from water
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float line(float x, float w, float f) { return smoothstep(w + f, w - f * .3, abs(x)); }
// Marks around a dial: how many, from which radius to which, how thick.
float marks(vec2 p, float many, float from, float to, float wide, float f) {
    float a = atan(p.x, p.y), r = length(p), step1 = 6.2831853 / many, off = (a - floor(a / step1 + .5) * step1) * r;
    return line(off, wide, f) * smoothstep(from - f, from + f, r) * smoothstep(to + f, to - f, r);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = i.position, color = vec3(.5), bump = vec3(0., 0., 1.);
    vec2 uv = i.uv;
    int kind = int(floor(i.color.r * 16.));
    float worn = i.color.g, tone = i.color.b, rough = .5, metal = 0., glow = 0., lump = cloud(uv * 3.1 + tone * 9.), fine = cloud(uv * 41.), f = max(length(fwidth(uv)), 1e-5), hollow = 0.;
    vec3 bare = vec3(.60, .615, .63);
    if (kind == 0) {
        // Ribs of duralumin, 34 mm apart, seams with rivets. Tone 1 has painted ends that can be found again in snow.
        float w = 6.2831853 / .034, seen = clamp(1. - f / .012, 0., 1.), wave = cos(uv.x * w); bump.x = sin(uv.x * w) * .62 * seen; hollow = (.5 - .5 * wave) * seen;
        float seam = abs(fract(uv.y / 1.22 + .5) - .5) * 1.22, rivet = seen * smoothstep(.0065, .004, length(vec2(seam - .016, (fract(uv.x / .034) - .5) * .034)));
        color = bare * (.80 + .3 * lump) * mix(1., .60, hollow * .7); rough = .34 + .22 * fine; metal = 1.;
        float paint = tone > .5 ? smoothstep(9.05, 9.0, abs(uv.x) < 9. ? 9.2 : 0.) : smoothstep(5.55, 5.5, uv.y) * smoothstep(4.4, 4.45, uv.y);
        paint *= smoothstep(.30, .36, lump + .25 * fine - .25 * worn - .30 * cold.z);
        color = mix(color, vec3(.62, .115, .02) * (.75 + .5 * lump), paint); rough = mix(rough, .55, paint); metal *= 1. - paint;
        color *= 1. - .55 * line(seam, .0015, f); color = mix(color, color * 1.25, rivet); bump.y += rivet * .4;
    } else if (kind == 1) {
        // Sheet: tone 0 bare, about .5 worn cast metal, 2 dark green paint that is scratched to the metal.
        float scratch = smoothstep(.70, .76, cloud(uv * vec2(150., 60.)) * .55 + .3 * noise2(uv * vec2(420., 26.)) + .15 * lump + .36 * worn - .10); color = bare * (.85 + .25 * lump); rough = .30 + .3 * fine; metal = 1.;
        if (tone > 1.5) { float paint = 1. - scratch; color = mix(color * .62, vec3(.055, .075, .065) * (.8 + .5 * lump), paint); rough = mix(rough, .48, paint); metal = 1. - paint; } else color *= 1. - .3 * tone;
        vec2 cell = vec2(abs(fract(uv.x / .5) - .5) * .5, (fract(uv.y / .04) - .5) * .04); float rivet = smoothstep(.0055, .003, length(vec2(cell.x - .008, cell.y))) * clamp(1. - f / .004, 0., 1.); if (tone < .3) { color *= 1. - .3 * line(cell.x, .001, f); color *= 1. + .2 * rivet; bump.y += rivet * .3; }
    } else if (kind == 2) { color = mix(vec3(.10, .10, .105), vec3(.42, .41, .40), clamp(worn * .7 * smoothstep(.35, .75, fine + worn * .4), 0., 1.)) * (.7 + .5 * lump); rough = .42 + .3 * fine; metal = .9; }
    else if (kind == 3) { color = mix(vec3(.30, .20, .09), vec3(.78, .55, .25), clamp(worn + .8 * lump - .3, 0., 1.)); rough = .28 + .35 * fine; metal = 1.; }
    else if (kind == 4) {
        // Leather that has been sat on for years: dark in its creases, pale and shiny where hands and coats rub.
        float crease = cloud(uv * vec2(14., 19.) + 3. * lump), grain = noise2(uv * 420.) * clamp(1. - f / .003, 0., 1.); color = mix(vec3(.042, .024, .016), vec3(.150, .083, .048), clamp(crease * 1.1 - .2 + worn * .5, 0., 1.)) * (1. - .7 * tone); rough = mix(.62, .33, clamp(worn + lump - .4, 0., 1.)); bump.xy += (vec2(grain, noise2(uv * 420. + 9.)) - .5) * .35; bump.x += (crease - .5) * .5; color *= .75 + .5 * smoothstep(.2, .45, crease);
    } else if (kind == 5) { float ring = cloud(vec2(uv.x * 38. + 2. * lump, uv.y * 2.2)); color = mix(vec3(.13, .062, .026), vec3(.42, .25, .115), ring) * (1. - .45 * tone); color = mix(color, vec3(.44, .36, .27), worn * smoothstep(.45, .8, fine + .3 * lump) * .7); rough = mix(.35, .8, worn); bump.x += (ring - .5) * .3; }
    else if (kind == 6) {
        // Black crackle enamel, or with a tone the olive of cabin walls. Metal shows on every edge.
        float crack = noise2(uv * 900.) * clamp(1. - f / .0016, 0., 1.); color = mix(vec3(.022), vec3(.125, .135, .105), tone) * (.8 + .5 * lump); rough = .52; float chip = smoothstep(.62, .70, worn * .75 + .5 * fine - .06); color = mix(color, bare * .7, chip); metal = chip; rough = mix(rough, .35, chip); bump.xy += (vec2(crack, noise2(uv * 900. + 5.)) - .5) * .5 * (1. - chip);
    } else if (kind == 7) {
        // Felt behind canvas, quilted with buttons.
        vec2 q = fract(uv / .24) - .5; float seam = min(abs(q.x + q.y), abs(q.x - q.y)), puff = smoothstep(0., .22, seam); color = mix(vec3(.20, .185, .145), vec3(.13, .13, .11), tone) * (.65 + .5 * puff) * (.8 + .45 * lump); rough = .93; bump.xy += vec2(q.x, q.y) * (1. - puff) * 1.2; bump.xy += (vec2(noise2(uv * 700.), noise2(uv * 700. + 4.)) - .5) * .5 * clamp(1. - f / .002, 0., 1.); s.specular = .3;
    } else if (kind == 8) {
        // The face of a dial: UV runs from -1 to 1. Tone chooses its marks.
        float r = length(uv); color = vec3(.012); rough = .45; float m = 0.; int face = int(floor(tone * 8. + .5)); f *= .8;
        if (face == 0) m = max(marks(uv, 60., .84, .94, .008, f), marks(uv, 12., .74, .94, .020, f)); else if (face == 1) m = max(marks(uv, 50., .84, .94, .008, f), marks(uv, 10., .72, .94, .022, f)); else if (face == 2) m = max(marks(uv, 36., .86, .94, .010, f), marks(uv, 4., .70, .94, .028, f));
        else if (face == 3) m = max(line(abs(uv.x) - .09, .010, f) * step(abs(uv.y + .58), .10), marks(uv, 8., .78, .94, .020, f) * step(0., uv.y)); else if (face == 4) { m = max(marks(uv, 36., .80, .94, .010, f), marks(uv, 12., .72, .94, .022, f)); }
        color = mix(color, vec3(.80, .80, .66), m); glow = m; if (face == 1) { float red = marks(uv, 10., .86, .96, .035, f) * step(.55, uv.x) * step(uv.y, .1) * 0.; color = mix(color, vec3(.6, .04, .02), red); }
    } else if (kind == 9) { color = tone > .5 ? vec3(.055, .055, .06) : vec3(.80, .80, .66); rough = .6; glow = 1. - tone; color = mix(color, bare, tone * smoothstep(.55, .7, lump * .6 + fine * .5 + cold.z * .35 - .05)); }
    else if (kind == 10) { color = mix(vec3(.030, .026, .026), vec3(.105, .058, .042), lump * lump * 1.4) * (.6 + .7 * fine); rough = .72; metal = .55; }
    else if (kind == 11) { float knit = sin(uv.x * 900.) * sin(uv.y * 700.) * clamp(1. - f / .002, 0., 1.); color = mix(vec3(.16, .13, .10), vec3(.055, .06, .075), tone) * (.75 + .5 * lump); rough = .95; bump.xy += knit * .3; s.specular = .3; }
    else if (kind == 12) {
        // A photograph that has been in a coat: a porch, a woman, a dog that did not hold still.
        vec2 q = uv; float edge = min(min(q.x, 1. - q.x), min(q.y, 1. - q.y)), g = .62 - .25 * q.y; g = mix(g, .30, step(q.y, .34)); float house = step(.12, q.x) * step(q.x, .88) * step(.30, q.y) * step(q.y, .80 - .5 * abs(q.x - .5)); g = mix(g, .50, house); g = mix(g, .20, house * step(abs(q.x - .32), .06) * step(abs(q.y - .52), .09)); g = mix(g, .16, house * step(abs(q.x - .70), .07) * step(q.y, .60));
        float body = smoothstep(.09, .07, length((q - vec2(.52, .34)) * vec2(1.5, .62))), head = smoothstep(.045, .03, length((q - vec2(.52, .53)) * vec2(1.1, 1.))); g = mix(g, .84, body); g = mix(g, .74, head); g = mix(g, .15, smoothstep(.055, .03, length((q - vec2(.52, .555)) * vec2(1., 1.5))) * step(.55, q.y)); g = mix(g, .22, smoothstep(.09, .02, length((q - vec2(.36, .20)) * vec2(.8, 1.5))) * .8);
        g += (fine - .5) * .12 + (noise2(q * 160.) - .5) * .08; color = vec3(.86, .68, .47) * g; color = mix(color, vec3(.72, .66, .54), smoothstep(.055, .05, edge)); color *= 1. - .35 * smoothstep(.02, 0., abs(q.x + .3 * q.y - .95)); color *= .8 + .4 * lump; rough = .4;
    } else if (kind == 13) { color = vec3(.30, .27, .19) * (.7 + .5 * noise2(vec2(uv.x * 300., uv.y * 1200.))); rough = .9; }
    else if (kind == 14) { color = vec3(.82, .86, .92); rough = .85; }
    else { color = vec3(.02) * (.8 + .6 * lump); rough = .75; }

    // Oil and soot behind the engines, then ice for sand on the side that faced the wind.
    float soot = storm.z * smoothstep(.35, .75, cloud(uv * vec2(6., .8) + 4.)); if (kind < 3) { color *= 1. - .75 * soot; rough = mix(rough, .3, soot * .5); }
    float facing = clamp(dot(n.xz, -storm.xy), 0., 1.) * cold.z, sand = smoothstep(.22, .5, facing + .3 * (cloud(uv * vec2(9., 2.)) - .5)); if (kind < 3 || kind == 6) { color = mix(color, vec3(.80, .81, .82), sand * .9); rough = mix(rough, .12, sand); metal = mix(metal, 1., sand); bump.xy *= 1. - .5 * sand; }
    color *= 1. - .4 * storm.w;
    vec3 to = normalize(frame(n, p, i.uv) * vec3(-bump.x, -bump.y, 1.));
    float rime = cold.x * smoothstep(.42, .95, .55 * fine + .45 * hollow + .5 * cloud(uv * vec2(5., 1.6)) + .3 * cold.x * cold.x - .25 * worn) * (1. - sand); if (kind == 8 || kind == 9) rime *= .25;
    float lies = smoothstep(.45, .75, n.y + .4 * (cloud(uv * 2.3) - .5) + .25 * hollow) * smoothstep(0., .15, cold.y) * step(.35 - .35 * cold.y, n.y + .3 * lump); if (kind == 5 && cold.y < .5) lies *= .25; lies = max(lies, rime * .75);
    color = mix(color, vec3(.80, .84, .90), lies); rough = mix(rough, .8, lies); metal *= 1. - lies;
    s.baseColor = color; s.roughness = clamp(rough, .08, 1.); s.metallic = metal; s.normal = normalize(mix(to, n, lies * .6)); s.emissive = vec3(.36, .55, .30) * glow * cold.w; s.alpha = 1.;
}
