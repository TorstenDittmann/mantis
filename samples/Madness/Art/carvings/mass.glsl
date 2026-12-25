// The stone of a shoggoth that a carver made: every blister a turned disc, some of them with an eye cut in like a rosette, and dark, painted creases.
// While its story goes on it is no stone at all but living flesh, see massliving.glsl. The stone comes over it from many places when the light cuts it, or when the story ends.
//   alive  x how much it lives; y 1 for what came from outside: all verdigris, with dark creases; z how much gold shines out of its wounds; w 1 for matter that is still young and pale
//+ ../shoggoth/foam.glsl
//+ massfoam.glsl
//+ stonework.glsl
//+ massliving.glsl
void surface(inout Surface s, SurfaceInput i) {
    vec3 q = i.position, n = normalize(i.normal), stick = i.color.xyz; float high = i.color.w, scale = i.data.w, close = 1. - smoothstep(4., 13., distance(cameraPosition(), q)); Foam f = skin(q, n, high, stick, i.uv, i.data, i.instance, false);
    float own = smoothstep(0., softness * 1.2, (f.best - f.second) / scale), inside = smoothstep(-softness * 1.0, softness * .5, f.best / scale), crease = 1. - inside * mix(.35, 1., own); vec3 face = normalize(f.way), to = q - f.centre; vec3 x = normalize(cross(n, vec3(.31, .12, .94))), y = cross(n, x); vec2 on = vec2(dot(to, x), dot(to, y)) / max(f.radius, .01); float r = length(on), a = atan(on.y, on.x);
    // What nobody ever carved. It has no colour and no shape. Only the wet on it throws back what light there is.
    if (alive.x < 0.) { vec3 run = vec3(noise2(q.xy * 2.6 + q.z), noise2(q.yz * 2.6 - i.data.y * .4), noise2(q.zx * 2.6)) - .5; float ball = inside * own * smoothstep(.12, .30, f.radius / scale); s.baseColor = vec3(.0015); s.normal = normalize(mix(n, normalize(f.way), .8) + run * .35); s.roughness = mix(.40, .24, ball); s.specular = .8 * ball; s.occlusion = clamp(ball, .1, 1.); return; }
    vec2 p = vec2(dot(q - stick, vec3(.79, .41, .45)), dot(q - stick, vec3(-.38, .87, -.31)));
    // Discs: flattened, with a turned rim. One in four has a rosette: a knob, a ring, and cuts between them.
    float big = smoothstep(.10, .17, f.radius) * inside, rose = step(f.id.y, .30) * big, slope = 0., around = 0., dark = 0.;
    float rim = (r - .80) / .055; slope += -1.6 * rim * exp(-rim * rim) * big; dark += .5 * exp(-rim * rim) * big;
    float ring = (r - .56) / .05; slope += -1.8 * ring * exp(-ring * ring) * rose; dark += .75 * exp(-ring * ring) * rose; float knob = (r - .20) / .05; slope += -1.8 * knob * exp(-knob * knob) * rose; dark += .75 * exp(-knob * knob) * rose;
    float count = 5. + floor(f.id.x * 3.) * 2., cut = cos(a * count), spokes = smoothstep(.80, .97, cut) * smoothstep(.22, .28, r) * smoothstep(.54, .48, r) * rose; dark += .8 * spokes; around = -sin(a * count) * smoothstep(.6, .97, cut) * (1. - spokes) * rose * smoothstep(.22, .28, r) * smoothstep(.54, .48, r);
    face = normalize(mix(face, normalize(face + n * 1.5), big)); vec3 out2 = r > .01 ? (x * on.x + y * on.y) / r : x, turn = cross(n, out2);
    float up = clamp(inside * (1. - dark) * smoothstep(.0, .5, dot(face, n)), 0., 1.); Work w = stonework(p, up, clamp(1. - .85 * crease, .1, 1.), close); w.tone *= (1. - .7 * clamp(dark, 0., 1.)) * mix(1., .55, smoothstep(.5, 1., crease)); w.slope *= mix(1., .45, crease);
    painted(w, mix(RED * .55, vec3(.012, .030, .030), alive.y), alive.x * smoothstep(.45, .95, crease) * mix(.12, .75, alive.y), p, .62); painted(w, mix(GREEN, OCHRE, step(.55 + .37 * alive.y, f.id.z)), alive.x * .72 * step(.45 * (1. - alive.y), f.id.x) * big * smoothstep(.98, .85, r), p, .80); painted(w, BONE, alive.x * rose * step(r, .56) * .5, p, .6);
    face = normalize(face - out2 * slope * .55 * close - turn * around * .7 * close - x * w.slope.x - y * w.slope.y);
    w.tone = mix(w.tone, w.tone * 1.9 + vec3(.050, .062, .046) * inside, alive.w);
    float edge = pow(1. - max(dot(normalize(f.way), i.view), 0.), 4.); w.tone *= 1. - .5 * edge; s.baseColor = w.tone; s.normal = face; s.roughness = mix(.88, .32, w.sheen); s.occlusion = clamp(1. - .75 * crease - .4 * dark, .1, 1.); s.specular = mix(.5, 1.2, w.sheen);
    s.emissive = vec3(1., .48, .10) * alive.z * smoothstep(.050, .010, abs(noise2(p * 1.5 + 3.) + .45 * noise2(p * 4.7) - .72)) * 2.4;
    // Stone where it does not live. The border creeps from blister to blister, with a wet edge.
    float lives = smoothstep(-.16, .16, alive.x * 1.36 - .18 - (noise2(p * 1.1 + 30.) * .75 + noise2(p * 5. + 8.) * .25)); if (lives < .002) return;
    Wet w2 = living(q, n, i.view, stick, f, scale, stage(i.data), i.data.y, alive, distance(cameraPosition(), q)); s.baseColor = mix(s.baseColor, w2.tone, lives); s.normal = normalize(mix(s.normal, w2.normal, lives)); s.roughness = mix(s.roughness, w2.rough, lives); s.metallic = w2.metal * lives; s.specular = mix(s.specular, 1., lives); s.occlusion = mix(s.occlusion, w2.open, lives); s.emissive += w2.glow * lives;
}
