// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
// The directions on the surface in which a picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
// Round the crater the rock once ran. It cooled in lobes that hang down a slope in bows, and the skin of each lobe lies in ropes. RGB, and in alpha how a bow bends the light up or down.
float molten(vec3 p) { return 1. - smoothstep(95., 150., length(p.xz - vec2(-787., 90.))); }
vec4 lava(vec3 p, float grain, float away) {
    vec2 q = vec2(dot(p.xz, vec2(.8, -.6)), p.y); q += vec2(3., 5.) * (vec2(cloud(q * .11 + 3.), cloud(q * .13 + 19.)) - .5);
    float lobe = cloud(q * vec2(.16, .09)), bow = q.y * .30 + 1.6 * lobe + .55 * cos(q.x * .42 + 6. * lobe), big = fract(bow), rope = fract(bow * 7. + .8 * cos(q.x * 1.9 + floor(bow) * 2.) + 1.2 * cloud(q * .9)), near = 1. - smoothstep(18., 60., away);
    // A lobe is lit on its back and black under its lip, where the next one came out. Only here and there its skin is wrinkled. Everywhere else it is broken and rough.
    float skin = near * smoothstep(.46, .62, cloud(q * .33 + 71.)), chip = cloud(q * 2.6 + 13.), bit = cloud(q * 9.7 + 5.), back = smoothstep(0., .30, big + .22 * (chip - .5)) * (1. - .45 * big), fold = mix(.80, .45 + 2.4 * rope * (1. - rope), skin), crack = 1. - smoothstep(.0, .03, abs(cloud(q * .55 + 7.) + .10 * (bit - .5) - .5)), rust = smoothstep(.60, .76, cloud(q * vec2(.55, .10) + 50.) + .12 * (bit - .5));
    vec3 c = vec3(.108, .103, .098) * (.26 + 1.0 * back) * fold * (.35 + 1.1 * grain) * mix(1., .55 + .9 * bit, near) * (.55 + .9 * chip) * (1. - .55 * crack) * mix(.35, 1., smoothstep(46., 54., length(p.xz - vec2(-787., 90.)))); return vec4(mix(c, c * vec3(2.5, 1.15, .55), .6 * rust), .6 * (.45 - big) + near * (.35 * skin * (.5 - rope) + .9 * (chip - .5) + .7 * (bit - .5)));
}
vec3 chance(vec2 p) { vec3 q = fract(p.xyx * vec3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return fract((q.xxy + q.yzz) * q.zyx); }
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
// The next round thing: which way its side looks here, how high it is, and its own number. What is smaller than a pixel turns into its average.
vec4 tuft(vec2 p, float cell, float pixel) {
    float seen = 1. - smoothstep(.12, .40, pixel / cell); if (seen <= 0.) return vec4(0., 0., .42, .5);
    vec2 q = p / cell - .5, id = floor(q); vec4 best = vec4(0., 0., 0., .5);
    for (int k = 0; k < 4; k++) { vec2 c = id + vec2(float(k & 1), float(k >> 1)); vec3 own = chance(c + 17.); vec2 f = q - c - .86 * (own.xy - .5); float r = .28 + .40 * own.z * own.z, dome = 1. - dot(f, f) / (r * r) * (.8 + .4 * own.x); if (dome > best.z) best = vec4(f / r, dome, own.z); }
    return vec4(best.xy * seen, mix(.42, best.z, seen), best.w);
}
// How far the ground stands out of its hollows at this point, for the snow.
float raised = .5;
// Land that is too far away for blades and needles, and still close enough for everything larger: tussocks and heath, earth where nothing holds, the paths of animals along a slope, stones, and rock where it is steep.
// Grown is 1 where things grow and 0 on roads and fields.
void distant(inout Surface s, vec3 one, vec3 p, vec3 n, float grown, vec3 stone, vec3 wide) {
    float away = distance(p, cameraPosition()), pixel = away * .0011, broad = cloud(p.xz * .021), mid = cloud(p.xz * .093 + 3.1), lean = 1. - n.y, snow = smoothstep(.20, .26, one.b), grit = .6 + 2.2 * stone.g;
    vec4 low = tuft(p.xz, 1.45, pixel), tall = tuft(turned(p.xz) + 5.3, 4.3, pixel); float heath = smoothstep(.44, .58, cloud(p.xz * .037 + 21.)), rise = mix(low.z, max(low.z * .8, tall.z), heath);
    vec2 side = mix(low.xy * .55, tall.xy * .60 + low.xy * .25, heath) * grown;
    // Grass is green where water stays and bleached where it runs off or the wind goes over it. No two tussocks have the same colour.
    float dry = smoothstep(.40, .72, .55 * broad + .45 * mid + .9 * lean + .22 * (mix(low.w, tall.w, heath) - .5)); float light = dot(one, vec3(.35, .55, .10));
    vec3 fresh = one * mix(.70, 1.12, broad), straw = light * vec3(1.62, 1.24, .60), dark = one * vec3(.62, .60, .66); vec3 c = mix(fresh, straw, (.60 - .34 * smoothstep(1.02, 1.35, one.g / max(one.r, .01))) * dry); c = mix(c, dark, .65 * heath * tall.z * (1. - .5 * dry)); c *= mix(.58, 1.20, rise) * mix(.80, 1.20, low.w);
    // In the autumn country the leaves of many maples have blown into the hollows.
    c = mix(c, vec3(.36, .150, .052) * (.55 + .75 * low.w) * mix(.75, 1.1, mid), .62 * smoothstep(1.28, 1.45, one.r / max(one.g, .01)) * smoothstep(.42, .60, cloud(p.xz * .057 + 90.) + .22 * (.4 - rise)));
    // Out of the snow only the tips stand.
    c = mix(c, mix(one * mix(.86, 1.04, broad), vec3(.20, .165, .11) * (.7 + .6 * low.w), smoothstep(.55, .95, rise) * step(.55, low.w) * .75), snow);
    // Earth lies open where nothing holds it, and its edge follows the tussocks.
    float open = smoothstep(.64, .73, mid + .55 * lean + .10 * (broad - .5) - .17 * (rise - .4));
    // Animals go along a slope and not up it, always on the same few lines, and now and then across.
    float slope = sqrt(max(0., 1. - n.y * n.y)) / max(n.y, .2), step_ = 6.1, at = p.y / step_ + 3.4 * broad + .9 * mid, line = fract(at), width = max(.42, pixel * 1.3) * slope / step_;
    float path = (1. - smoothstep(width * .5, width, abs(line - .5))) * smoothstep(.16, .30, slope) * smoothstep(.46, .56, cloud(p.xz * .043 + 47. + 11. * floor(at))) * min(1., .42 / (pixel * 1.3));
    float cross_ = abs(soften(p.xz * .024 + 63.) - .5) + abs(.10 * (mid - .5)); path = max(path, (1. - smoothstep(.006, .014, cross_)) * (1. - smoothstep(.35, .55, slope)) * .8);
    open = max(open, path * (1. - .55 * rise)) * grown * (1. - .65 * snow);
    vec3 soil = mix(vec3(.150, .108, .070), one, .28) * grit * mix(.75, 1.15, mid); c = mix(c, soil, open);
    c = mix(one * mix(.80, 1.15, mid) * grit, c, grown);
    // Stones lie where the earth is open, and more of them the steeper it is.
    vec2 q = p.xz / 2.3 + 9., id = floor(q); vec3 own = chance(id + 51.); vec2 f = q - id - .5 - .5 * (own.xy - .5); float r = (.07 + .15 * own.x * own.y) * (1. + .22 * sin(3. * atan(f.y, f.x) + own.z * 40.)), there = step(.90 - .42 * open - .9 * lean, own.z) * grown * (1. - smoothstep(.10, .35, pixel / 2.3 / .16)), body = 1. - smoothstep(r * .82, r, length(f)), foot = 1. - smoothstep(r, r * 1.9, length(f));
    vec3 grey = mix(stone, wide, .4) * vec3(1.05, 1., .94) * (.8 + .5 * own.y); c *= 1. - .55 * foot * there; c = mix(c, grey, body * there); side = mix(side, f / max(r, .01) * .9, body * there);
    // Where it is steep the ground has broken off. Layers stand out of it, with black cracks between them and grass on their edges.
    float ledge = cloud(vec2((p.x + p.z) * .05, p.y * .34 + 2.6 * broad)), steep = smoothstep(.79, .69, n.y + .12 * (broad - .5) + .14 * (ledge - .5) + .05 * (rise - .5));
    if (steep > 0.) {
        float crack = smoothstep(.40, .47, ledge) * (.65 + .35 * smoothstep(.30, .42, soften(vec2((p.x - p.z) * .42 + 5. * broad, p.y * .22)))); vec3 crag = mix(stone, wide, .5) * vec3(1.0, .95, .88) * mix(.30, 1.20, crack) * mix(vec3(1.), min(one * 5., vec3(1.3)), .6); float flat_ = p.x - p.z, chip = mix(.5, .6 * soften(vec2(flat_ * 1.7 + 2. * ledge, p.y * 1.1)) + .4 * soften(vec2(flat_ * 4.3, p.y * 3.1 + flat_)), 1. - smoothstep(.10, .45, pixel)); crag *= mix(.66, 1.06, smoothstep(.28, .60, cloud(vec2(flat_ * .75 + 5. * mid, p.y * .09)) + .3 * (chip - .5))) * mix(.72, 1.15, cloud(p.xz * .33 + p.y * .4)) * mix(.62, 1.38, chip); steep *= 1. - .85 * smoothstep(.50, .60, cloud(vec2((p.x + p.z) * .16, p.y * .5) + 80.) + .5 * (n.y - .66)); float melt = molten(p); if (melt > 0.) { vec4 v = lava(p, 1.5 * stone.g, 200.); crag = mix(crag, v.rgb * 1.2, melt); }
        c = mix(c, crag, steep); side *= 1. - steep; s.occlusion *= mix(1., mix(.5, 1., crack), steep);
    }
    raised = rise; s.baseColor = c; s.normal = normalize(n + vec3(side.x, 0., side.y)); s.occlusion *= mix(.62, 1., max(rise, 1. - grown)); s.roughness = .92; s.metallic = 0.; s.specular = .3;
}
#define SIDES(map, p, n, size) (softly(map, (p).zy / (size)).rgb * abs((n).x) + softly(map, (p).xz / (size)).rgb * abs((n).y) + softly(map, (p).xy / (size)).rgb * abs((n).z))

// Snow that has only begun to lie. The engine lays it in soft spots, so here it goes where wind and shape would put it: low first, along the wind, with an edge. Rise is 0 in a hollow and 1 on what stands out.
void snowed(inout Surface s, vec3 p, vec3 n, float rise, float edge) {
    float cover = night.y; if (cover <= .01 || cover >= .97) return;
    s.snow = 0.; float level = smoothstep(.35, .72, n.y); if (level <= 0.) return;
    vec2 w = vec2(p.x * .8 + p.z * .6, p.z * .8 - p.x * .6); float drift = .50 * soften(w * vec2(.42, 1.25)) + .30 * soften(w * vec2(1.7, 3.9) + 3.) + .20 * soften(w * 9.7 + p.y * 3.);
    float deep = .5 + (cover - .5) * .74 - (1. - level) * .25 - .60 * drift - .40 * rise, lies = smoothstep(0., edge, deep); if (deep < -.06) return; lies *= 1. - snowShelter(p);
    vec3 track = snowTrack(p); lies *= 1. - smoothstep(.75, 1., track.z);
    s.baseColor *= 1. - .30 * smoothstep(-.06, 0., deep) * (1. - lies); s.baseColor = mix(s.baseColor, mix(vec3(.66, .71, .78), vec3(.88, .90, .93), smoothstep(0., .10, deep)) * (1. - .2 * track.z), lies);
    s.normal = normalize(mix(s.normal, n + .10 * vec3(track.x, 0., track.y), lies * .85)); s.roughness = mix(s.roughness, .7, lies); s.specular = mix(s.specular, 1., lies); s.occlusion = mix(s.occlusion, 1. - .45 * track.z, lies * .8); s.wet *= 1. - lies; s.puddles *= 1. - lies;
}

// The floor of the forest. The weights hold the shares of litter, moss, path and shingle. Each picture carries its height in alpha, so stones stand out of what lies between them.
// A second, turned and larger copy takes over with distance and hides that a picture repeats. A macro, because a function cannot take a texture on every backend.
#define TILE(map, p, size) mix(softly(map, (p) / size), softly(map, turned(p) / (size * 3.7)), .22 + .5 * far)
// What lies on the floor, one piece in each cell: the slope of its surface, how much it covers, and its own number.
vec4 needle(vec2 p, float cell, float blur) {
    vec2 q = p / cell, id = floor(q); vec3 own = chance(id); vec2 f = q - id - .5 - .16 * (own.yz - .5); float turn = own.x * 6.283; vec2 to = vec2(cos(turn), sin(turn)); float along = dot(f, to), off = dot(f, vec2(-to.y, to.x)) + (own.y - .5) * 1.3 * along * along, wide = .030 + blur / cell;
    float cover = (1. - smoothstep(wide * .55, wide, abs(off))) * (1. - smoothstep(.36, .42, abs(along))) * step(.22, own.z) * min(1., .030 / wide * 1.4); return vec4(vec2(-to.y, to.x) * clamp(off / wide, -1., 1.) * .9, cover, own.y);
}
vec4 leaf(vec2 p, float cell, float blur) {
    vec2 q = p / cell, id = floor(q); vec3 own = chance(id + 71.); vec2 f = q - id - .5 - .24 * (own.yz - .5); float turn = atan(f.y, f.x) + own.x * 6.283, r = length(f), lobe = .21 * (.45 + .55 * abs(cos(turn * 2.5))) * (1. + .28 * cos(turn)) * mix(.8, 1.25, own.z), soft = .012 + blur / cell;
    float vein = 1. - smoothstep(.0, .10, abs(sin(turn * 2.5))) , cover = (1. - smoothstep(lobe - soft, lobe + soft, r)) * step(.45, own.y); return vec4((own.xz - .5) * .9 + f * 1.6 + .25 * vein * vec2(-f.y, f.x), cover, own.z);
}
// Petals of a cherry, one in each cell: round, with a notch at the tip.
vec3 petal(vec2 p, float cell, float blur) {
    vec2 q = p / cell, id = floor(q); vec3 own = chance(id + 137.); vec2 f = q - id - .5 - .5 * (own.yz - .5); float turn = own.x * 6.283; vec2 to = vec2(cos(turn), sin(turn)); f = vec2(dot(f, to), dot(f, vec2(-to.y, to.x)) * 1.35);
    float soft = .03 + blur / cell, r = length(f) + .07 * exp(-f.y * f.y * 220.) * step(0., f.x); return vec3((1. - smoothstep(.20 - soft, .20 + soft, r)) * min(1., .16 / soft), own.y, f.x * 2.);
}
void near(inout Surface s, SurfaceInput i, vec4 share, float away) {
    vec3 p = i.position; float far = smoothstep(6., 45., away);
    vec4 a = TILE(litter, p.xz, 1.25), b = TILE(mossy, p.xz, 1.1), d = TILE(shingle, p.xz, 1.8); float wide = cloud(p.xz * .23), fine = cloud(p.xz * 3.1);
    // The sea sorts its pebbles: fine ones at the water, larger ones the further back it had to throw them, in long low walls. Every size lies turned another way, so no row goes on.
    float high_ = p.y + 12., beach = smoothstep(430., 445., p.z) * step(.004, share.w) * (1. - smoothstep(6., 9., high_)); vec3 sort = vec3(1., 0., 0.); vec2 pa = p.xz + .5 * vec2(cloud(p.xz * .37), cloud(p.xz * .37 + 7.)), pb = turned(pa) + 3.1, pc = turned(pb) + 8.7;
    if (beach > 0.) {
        float back = high_ + 1.5 * (cloud(p.xz * .21 + 3.) - .5) + .8 * (cloud(p.xz * .9 + 13.) - .5) + .30 * sin(high_ * 5.5); vec4 g0 = mix(softly(shingle, pa / .62), softly(shingle, pb / 2.9), .55 * far), g1 = mix(softly(shingle, pb / 1.7), softly(shingle, pc / 6.1), .45 * far), g2 = softly(shingle, pc / 4.3);
        sort = vec3(1. - smoothstep(.35, 1.1, back), 0., smoothstep(1.5, 2.6, back)); sort.y = max(1. - sort.x - sort.z, 0.); vec3 lift = (sort + .7 * vec3(g0.a, g1.a, g2.a)) * step(.004, sort); sort = max(lift - max(lift.x, max(lift.y, lift.z)) + .14, 0.); sort /= sort.x + sort.y + sort.z;
        vec4 g = g0 * sort.x + g1 * sort.y + g2 * sort.z; g.rgb *= mix(.78, 1.22, cloud(p.xz * .13 + 21.)) * mix(vec3(1.), vec3(1.10, 1.02, .90), cloud(p.xz * .055 + 5.)); d = mix(d, g, beach);
    }
    // The maples stand in the north. South of the mountain the leaves of the oak lie here, and in the white valley what the cherries have dropped.
    vec2 off = p.xz - vec2(-774., 99.); float south = smoothstep(-40., 40., off.y), white = south * smoothstep(40., -40., off.x) * smoothstep(300., 400., length(off)), redA = south * smoothstep(.02, .08, a.r - 1.35 * a.g), redB = south * smoothstep(.02, .08, b.r - 1.15 * b.g); vec3 dropped = mix(vec3(.17, .125, .06), vec3(.40, .30, .30), white);
    a.rgb = mix(a.rgb, dropped * (.6 + .8 * a.a), redA); b.rgb = mix(b.rgb, dropped * (.5 + .5 * b.a), redB);
    // The weight of the path is a ramp up to the middle of the way, so the shader knows where the wheels went. The edge frays where needles and moss lie high.
    float way = share.z / max(1. - share.w, .02), grain = mix(.5 * (soften(p.xz * 34.) + soften(p.xz * 91.)), .5, far), damp = smoothstep(.35, .70, cloud(p.xz * .31 + 5.));
    float trod = smoothstep(.10, .46, way + .34 * (cloud(p.xz * .8) - .5) + .16 * (fine - .5) - .22 * (a.a - .4)), rest = (1. - trod) * (1. - share.w) / max(share.x + share.y, .001); share.xy *= rest; share.z = trod * (1. - share.w);
    float side = (way - .80 + .012 * (cloud(p.xz * .5) - .5)) / .050, rut = exp(-side * side) * smoothstep(.15, .45, cloud(p.xz * .17 + 9.) + .2), ridge = smoothstep(.87, .96, way);
    float pebble = smoothstep(.62, .78, d.a) * smoothstep(.50, .72, cloud(p.xz * 1.9 + 3.)) * (1. - rut), wet = damp * (.35 + .65 * rut);
    // Water stands only in the bottom of a rut, and grit breaks it into short pieces. Everything around it is damp and dull.
    float film = exp(-3. * side * side) * smoothstep(.40, .56, cloud(p.xz * 1.7 + 17.)) * smoothstep(.32, .52, cloud(p.xz * 6.3 + 29.));
    // Moss creeps out of its beds in small tongues, and climbs where the litter lies low.
    float creep = smoothstep(.42, .60, cloud(p.xz * 1.15 + 3.7) + .20 * (fine - .5) - .30 * (a.a - .4)) * smoothstep(.26, .50, cloud(p.xz * .19 + 2.1)); creep *= .85 * share.x; share.x -= creep; share.y += creep;
    vec4 e = vec4(mix(vec3(.138, .086, .048), vec3(.240, .166, .102), .45 * wide + .55 * grain) * (.82 + .36 * fine), .38 + .22 * grain - .20 * rut); e.rgb = mix(e.rgb, d.rgb * vec3(1., .92, .80), .8 * pebble); e.a += .25 * pebble; e.rgb *= (1. - .52 * wet) * mix(.40, 1., i.color.a);
    // What the wind has blown on it, most of all between the wheels and at the edges.
    e = mix(e, vec4(a.rgb * .85, a.a), smoothstep(.52, .80, a.a + .5 * (wide - .5) + .22 * ridge - .3 * rut + .2 * (1. - trod)) * .75);
    vec4 rise = (vec4(a.a, b.a * .9 + .1, e.a, d.a) * .6 + share) * step(.004, share); float top = max(max(rise.x, rise.y), max(rise.z, rise.w)); vec4 blend = max(rise - top + mix(.16, .5, far), 0.); blend /= blend.x + blend.y + blend.z + blend.w;
    a.rgb = mix(vec3(dot(a.rgb, vec3(.35, .5, .15))) * vec3(1.35, .98, .66), a.rgb, .55); a.rgb *= mix(vec3(.95, .90, .86), vec3(1.75, 1.55, 1.35), wide); // What fell this year is rust, what fell before it is black earth, and the wind sorts both.
    float fresh = smoothstep(.42, .66, cloud(p.xz * .62 + 11.)), humus = smoothstep(.56, .74, cloud(p.xz * .47 + 23.)); a.rgb *= mix(vec3(1.), vec3(1.28, 1.05, .84), fresh) * (1. - .22 * humus * (1. - fresh));
    b.rgb *= mix(vec3(.62, .72, .55), vec3(1.10, 1.05, .72), fine);
    // On the dark mountain no maple grows and nothing turns red: its earth is ash, and the needles on it are grey.
    float ash = (1. - smoothstep(.028, .046, max(i.color.r, max(i.color.g, i.color.b)) - min(i.color.r, min(i.color.g, i.color.b)))) * i.color.a;
    s.baseColor = a.rgb * blend.x + b.rgb * blend.y + e.rgb * blend.z + d.rgb * blend.w;
    float high = dot(blend, vec4(a.a, b.a, .55 + e.a, d.a));
    vec3 laid = vec3(0.); float hides = 0.;
    // The slope of the heights bends the light. A few steps beside the place are smoother than the difference between two pixels.
    if (far < .99) {
        const float q = .0045; vec2 x = vec2(q, 0.), z = vec2(0., q);
        vec3 at = vec3(softly(litter, p.xz / 1.25).a, softly(mossy, p.xz / 1.1).a, softly(shingle, p.xz / 1.8).a), ax = vec3(softly(litter, (p.xz + x) / 1.25).a, softly(mossy, (p.xz + x) / 1.1).a, softly(shingle, (p.xz + x) / 1.8).a), az = vec3(softly(litter, (p.xz + z) / 1.25).a, softly(mossy, (p.xz + z) / 1.1).a, softly(shingle, (p.xz + z) / 1.8).a);
        if (beach > 0.) {
            #define SORTED(o) dot(sort, vec3(softly(shingle, (pa + (o)) / .62).a, softly(shingle, (pb + turned(o)) / 1.7).a, softly(shingle, (pc + turned(turned(o))) / 4.3).a) * vec3(.42, 1., 2.1))
            vec3 lie = vec3(SORTED(vec2(0.)), SORTED(x), SORTED(z)); at.z = mix(at.z, lie.x, beach); ax.z = mix(ax.z, lie.y, beach); az.z = mix(az.z, lie.z, beach);
        }
        vec3 deep = vec3(.0045 * (blend.x + .3 * blend.z), .009 * blend.y, .045 * blend.w) / q; vec2 dent = vec2(0.);
        if (way > .6) {
            vec2 st = i.instance.zw + p.xz * i.instance.xy; const float r = .30; vec4 sx = softly(weights, st + vec2(r, 0.) * i.instance.xy), sz = softly(weights, st + vec2(0., r) * i.instance.xy);
            dent = .055 * 2. * side / .050 * rut * vec2(sx.z - way, sz.z - way) / r;
        }
        // The floor rises and sinks a hand high from step to step. That is what the low sun finds, and not every crumb.
        float bare = (1. - blend.w) * (1. - .7 * blend.z), lies = cloud(p.xz * 1.15 + 31.); vec2 swell = .062 * bare * vec2(cloud((p.xz + vec2(.12, 0.)) * 1.15 + 31.) - lies, cloud((p.xz + vec2(0., .12)) * 1.15 + 31.) - lies) / .12;
        vec2 lean = vec2(dot(ax - at, deep), dot(az - at, deep)); high = mix(high, .35 + .9 * lies, .35 * bare);
        float close_ = 1. - smoothstep(6., 15., away), floor_ = smoothstep(.10, .45, blend.x + .45 * blend.z + .42 * blend.y) * (1. - blend.w) * close_ * (1. - smoothstep(.22, .45, dot(i.color.rgb, vec3(.33))));
        if (floor_ > .01) {
            float blur = away * .0011, heap = smoothstep(.30, .62, cloud(p.xz * .9 + 41.) + .25 * (fine - .5)); vec2 g = p.xz, k = turned(g) + 3.7;
            // Needles in three layers, the lower ones darker, and here and there a leaf of last year over them.
            vec4 n1 = needle(g, .058, blur), n2 = needle(k, .047, blur), n3 = needle(turned(k) + 9.1, .066, blur), l1 = leaf(k * 1. + 1.3, .155, blur), l2 = leaf(turned(k) + 5.2, .21, blur); l1.z *= 1. - ash; l2.z *= 1. - ash;
            float thick = floor_ * mix(.55, 1., heap); vec3 old = mix(vec3(.105, .050, .022), vec3(.36, .185, .078), n1.w);
            float c3 = n3.z * thick * .75, c2 = n2.z * thick * .9, c1 = n1.z * thick; laid = mix(vec3(.060, .030, .015), mix(vec3(.12, .055, .022), vec3(.27, .135, .055), n2.w), c2); laid = mix(laid, old, c1); hides = 1. - (1. - c3) * (1. - c2) * (1. - c1);
            lean = mix(mix(lean, n2.xy * .5, c2), n1.xy * .6, c1);
            float o = l1.z * floor_ * smoothstep(.42, .60, cloud(p.xz * .7 + 13.)), u = l2.z * floor_ * smoothstep(.46, .62, cloud(p.xz * .55 + 29.)); laid = mix(laid, mix(vec3(.085, .032, .014), vec3(.30, .105, .035), l1.w) * (.8 + .4 * grain), o); laid = mix(laid, mix(vec3(.11, .060, .030), vec3(.22, .115, .045), l2.w) * (.8 + .4 * grain), u); hides = 1. - (1. - hides) * (1. - o) * (1. - u);
            lean = mix(mix(lean, l1.xy * .55, o), l2.xy * .55, u); high = mix(high, .85, max(max(c1, o), u) * .7);
        }
        laid = mix(laid, mix(dot(laid, vec3(.5, .4, .1)) * vec3(1.35, 1.05, .62), vec3(.115, .098, .07) + .2 * laid, white), south); hides *= 1. - .6 * white;
        laid = mix(laid, vec3(dot(laid, vec3(.4, .5, .1))) * vec3(1.02, 1., .90), .75 * ash);
        s.normal = normalize(i.normal - (1. - far) * vec3(lean.x + swell.x + dent.x * blend.z, 0., lean.y + swell.y + dent.y * blend.z));
    }
    if (white > .01) {
        // They lie thick where the wind lets them down, and thin everywhere else. From some steps away they are only a paler ground.
        float drift = smoothstep(.46, .74, cloud(p.xz * .33 + 53.) + .35 * (fine - .5) + .25 * (cloud(p.xz * 1.3 + 61.) - .5)), blur = away * .0011, near = 1. - smoothstep(7., 18., away), lies = (.05 + .85 * drift) * (1. - .8 * trod) * white * (1. - smoothstep(.3, .6, share.w)); vec3 t1 = petal(p.xz, .047, blur), t2 = petal(turned(p.xz) + 2.9, .036, blur);
        float c1 = t1.x * step(t1.y, lies * .95), c2 = t2.x * step(t2.y, lies * .8), c = max(c1, c2) * near; vec3 pale = mix(vec3(.60, .42, .45), vec3(.74, .64, .65), c1 > c2 ? t1.y / max(lies, .05) : t2.z * .5 + .5);
        s.baseColor = mix(s.baseColor, pale, max(c, .30 * lies * (1. - near))); high = mix(high, .95, c); hides *= 1. - c;
    }
    // Whatever the sea reaches is dark. Where the last wave ended lie weed and shells, and higher up a line from the last storm that has dried.
    float soaked = 0.;
    if (beach > 0.) {
        float ragged = .20 * (cloud(p.xz * .42 + 2.) - .5) + .07 * (cloud(p.xz * 2.3 + 8.) - .5), h = high_ + ragged; soaked = beach * blend.w * (1. - smoothstep(.16, .34, h)); s.baseColor *= mix(1., .40, soaked);
        float near = 1. - smoothstep(14., 40., away), blur = away * .0011, fresh_ = exp(-pow((h - .42) / .075, 2.)), storm = exp(-pow((h - 1.35 - ragged) / .11, 2.)) * smoothstep(.35, .6, cloud(p.xz * .3 + 41.)), line = beach * blend.w * max(fresh_, .8 * storm), heap = smoothstep(.34, .62, cloud(p.xz * 1.7 + 15.) + .30 * line - .12);
        vec4 w1 = needle(p.xz, .17, blur), w2 = needle(turned(p.xz) + 5.3, .12, blur), w3 = needle(turned(turned(p.xz)) + 1.9, .21, blur); float weed = max(max(w1.z, w2.z), w3.z) * near, c = line * heap; vec3 kelp = mix(mix(vec3(.050, .040, .014), vec3(.115, .080, .026), w1.w), vec3(.16, .135, .10), storm * (1. - fresh_));
        s.baseColor = mix(s.baseColor, kelp * (.7 + .5 * fine), c * mix(.62, max(weed, .35), near)); vec3 shell = petal(p.xz + 2.2, .085, blur), small_ = petal(turned(p.xz) + 6.1, .052, blur); float lies = beach * blend.w * (.05 + .30 * max(line, .4 * exp(-pow((h - .50) / .22, 2.))));
        float white_ = max(shell.x * step(shell.y, lies), small_.x * step(small_.y, lies * 1.2)) * near; s.baseColor = mix(s.baseColor, mix(vec3(.42, .37, .31), vec3(.62, .57, .50), fract(shell.y * 31.)) * (.75 + .25 * shell.z), white_); high = mix(high, .95, max(white_, c * weed));
    }
    // Steep ground is bare rock, with moss in its hollows.
    float steep = smoothstep(.80, .66, i.normal.y + .20 * (wide - .5) + .10 * (fine - .5));
    if (steep > 0.) {
        vec3 w = abs(i.normal); w.y *= .4; w /= w.x + w.y + w.z; vec4 r = softly(rock, p.zy / 3.4) * w.x + softly(rock, p.xz / 3.4) * w.y + softly(rock, p.xy / 3.4) * w.z; r.rgb *= vec3(.80, .72, .60) * mix(.55, 1.2, cloud(vec2(p.x + p.z, p.y * .35) * .35)) * mix(vec3(1.), vec3(.36, .39, .42), ash);
        float melt = molten(p); if (melt > 0.) { vec4 v = lava(p, r.a, away); r.rgb = mix(r.rgb, v.rgb, melt); s.normal = normalize(s.normal + vec3(0., melt * steep * v.w, 0.)); }
        steep = clamp(steep + (r.a - high) * steep * (1. - steep) * 3., 0., 1.); s.baseColor = mix(s.baseColor, mix(r.rgb, b.rgb * .8, smoothstep(.45, .7, fine * .6 + (1. - r.a) * .5) * (1. - .85 * melt)), steep); high = mix(high, r.a, steep);
    }
    // From afar the ground is one colour, the same that the far land has, and another season colours it from close by.
    vec3 one = i.color.rgb; float light = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = mix(s.baseColor, one * clamp(light / .06, .45, 1.4), i.color.a * .8 * (1. - blend.w) * (1. - blend.z)); s.baseColor = mix(s.baseColor, laid, hides * (1. - steep));
    raised = high; s.occlusion *= mix(mix(.58, 1., high), .8, far); s.roughness = dot(blend, vec4(.88, .96, mix(.93, .40, smoothstep(.1, .6, wet) * film), .55)); s.roughness = mix(s.roughness, .34, soaked * smoothstep(-1.1, -.9, high_) * (1. - far)); s.specular = mix(.4, 1., blend.w); s.metallic = 0.;
    // Below the water nothing glitters.
    if (beach > 0.) { float under = 1. - smoothstep(-1.2, -.9, high_); s.specular *= 1. - .9 * under; s.roughness = mix(s.roughness, 1., under); }
}
void detailed(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()); vec4 share = softly(weights, i.instance.zw + p.xz * i.instance.xy); float trod = smoothstep(.10, .46, share.z / max(1. - share.w, .02));
    // Needles and blades end where the grass itself ends, here earlier and there later. Beyond that nobody asks for them.
    float gone = clamp((away - 36. + 26. * (cloud(p.xz * .13) - .5) - 14. * trod) / 38., 0., 1.); if (gone < 1.) near(s, i, share, away);
    if (gone > 0.) { Surface t = s; t.occlusion = 1.; vec3 n = normalize(i.normal); distant(t, i.color.rgb, p, n, clamp((1. - trod) * (1. - share.w), 0., 1.), SIDES(rock, p, n, 19.), softly(rock, p.xz / 83.).rgb); if (gone < 1.) { t.baseColor = mix(s.baseColor, t.baseColor, gone); t.normal = normalize(mix(s.normal, t.normal, gone)); t.occlusion = mix(s.occlusion, t.occlusion, gone); t.roughness = mix(s.roughness, t.roughness, gone); t.specular = mix(s.specular, t.specular, gone); t.metallic = 0.; } s = t; }
    s.alpha = 1.;
    // Water runs off a slope. It stands only where the ground is almost level.
    s.puddles *= smoothstep(.975, .997, normalize(i.normal).y);
    // Seen from a distance the grass stands in front of the water between it. Only a trodden way shows it still.
    s.puddles *= 1. - .9 * smoothstep(10., 38., away) * (1. - .7 * trod);
    // Far away the wet bends of the ground are too small to see, and a whole slope would mirror the sky like a pane.
    s.wet *= 1. - .7 * max(1. - smoothstep(.94, .99, normalize(i.normal).y), smoothstep(18., 70., away));
    snowed(s, p, normalize(i.normal), raised, .035 + .0006 * away);
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
