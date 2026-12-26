//+ lib.glsl
//+ snow.glsl
// The floor of the forest. The weights hold the shares of litter, moss, path and shingle. Each picture carries its height in alpha, so stones stand out of what lies between them.
// A second, turned and larger copy takes over with distance and hides that a picture repeats. A macro, because a function cannot take a texture on every backend.
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 3.7)), .22 + .5 * far)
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
    float high_ = p.y + 12., beach = max(smoothstep(430., 445., p.z), 1. - smoothstep(-260., -240., p.z)) * step(.004, share.w) * (1. - smoothstep(6., 9., high_)); vec3 sort = vec3(1., 0., 0.); vec2 pa = p.xz + .5 * vec2(cloud(p.xz * .37), cloud(p.xz * .37 + 7.)), pb = turned(pa) + 3.1, pc = turned(pb) + 8.7;
    if (beach > 0.) {
        float back = high_ + 1.5 * (cloud(p.xz * .21 + 3.) - .5) + .8 * (cloud(p.xz * .9 + 13.) - .5) + .30 * sin(high_ * 5.5); vec4 g0 = mix(texture(shingle, pa / .62), texture(shingle, pb / 2.9), .55 * far), g1 = mix(texture(shingle, pb / 1.7), texture(shingle, pc / 6.1), .45 * far), g2 = texture(shingle, pc / 4.3);
        sort = vec3(1. - smoothstep(.35, 1.1, back), 0., smoothstep(1.5, 2.6, back)); sort.y = max(1. - sort.x - sort.z, 0.); vec3 lift = (sort + .7 * vec3(g0.a, g1.a, g2.a)) * step(.004, sort); sort = max(lift - max(lift.x, max(lift.y, lift.z)) + .14, 0.); sort /= sort.x + sort.y + sort.z;
        vec4 g = g0 * sort.x + g1 * sort.y + g2 * sort.z; g.rgb *= mix(.78, 1.22, cloud(p.xz * .13 + 21.)) * mix(vec3(1.), vec3(1.10, 1.02, .90), cloud(p.xz * .055 + 5.)); d = mix(d, g, beach);
    }
    // The maples stand in the north. South of the mountain the leaves of the oak lie here, and in the white valley what the cherries have dropped.
    vec2 off = p.xz - vec2(-774., 99.); float south = smoothstep(-40., 40., off.y), white = south * smoothstep(40., -40., off.x) * smoothstep(300., 400., length(off)), redA = south * smoothstep(.02, .08, a.r - 1.35 * a.g), redB = south * smoothstep(.02, .08, b.r - 1.15 * b.g); vec3 dropped = mix(vec3(.17, .125, .06), vec3(.40, .30, .30), white);
    a.rgb = mix(a.rgb, dropped * (.6 + .8 * a.a), redA); b.rgb = mix(b.rgb, dropped * (.5 + .5 * b.a), redB);
    // The weight of the path is a ramp up to the middle of the way, so the shader knows where the wheels went. The edge frays where needles and moss lie high.
    float way = share.z / max(1. - share.w, .02), grain = mix(.5 * (noise2(p.xz * 34.) + noise2(p.xz * 91.)), .5, far), damp = smoothstep(.35, .70, cloud(p.xz * .31 + 5.));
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
        vec3 at = vec3(texture(litter, p.xz / 1.25).a, texture(mossy, p.xz / 1.1).a, texture(shingle, p.xz / 1.8).a), ax = vec3(texture(litter, (p.xz + x) / 1.25).a, texture(mossy, (p.xz + x) / 1.1).a, texture(shingle, (p.xz + x) / 1.8).a), az = vec3(texture(litter, (p.xz + z) / 1.25).a, texture(mossy, (p.xz + z) / 1.1).a, texture(shingle, (p.xz + z) / 1.8).a);
        if (beach > 0.) {
            #define SORTED(o) dot(sort, vec3(texture(shingle, (pa + (o)) / .62).a, texture(shingle, (pb + turned(o)) / 1.7).a, texture(shingle, (pc + turned(turned(o))) / 4.3).a) * vec3(.42, 1., 2.1))
            vec3 lie = vec3(SORTED(vec2(0.)), SORTED(x), SORTED(z)); at.z = mix(at.z, lie.x, beach); ax.z = mix(ax.z, lie.y, beach); az.z = mix(az.z, lie.z, beach);
        }
        vec3 deep = vec3(.0045 * (blend.x + .3 * blend.z), .009 * blend.y, .045 * blend.w) / q; vec2 dent = vec2(0.);
        if (way > .6) {
            vec2 st = i.instance.zw + p.xz * i.instance.xy; const float r = .30; vec4 sx = texture(weights, st + vec2(r, 0.) * i.instance.xy), sz = texture(weights, st + vec2(0., r) * i.instance.xy);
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
    // By the sea no moss and no pebble holds on a slope: what one sees from a boat is rock.
    float cliff = smoothstep(430., 445., p.z) * (1. - smoothstep(5., 14., high_)); float steep = smoothstep(.80, .66, i.normal.y - .11 * cliff + .20 * (wide - .5) + .10 * (fine - .5));
    if (steep > 0.) {
        vec3 w = abs(i.normal); w.y *= .4; w /= w.x + w.y + w.z; vec4 r = texture(rock, p.zy / 3.4) * w.x + texture(rock, p.xz / 3.4) * w.y + texture(rock, p.xy / 3.4) * w.z; r.rgb *= vec3(.80, .72, .60) * mix(.55, 1.2, cloud(vec2(p.x + p.z, p.y * .35) * .35)) * mix(vec3(1.), vec3(.36, .39, .42), ash);
        float melt = molten(p); if (melt > 0.) { vec4 v = lava(p, r.a, away); r.rgb = mix(r.rgb, v.rgb, melt); s.normal = normalize(s.normal + vec3(0., melt * steep * v.w, 0.)); }
        steep = clamp(steep + (r.a - high) * steep * (1. - steep) * 3., 0., 1.); s.baseColor = mix(s.baseColor, mix(r.rgb, b.rgb * .8, smoothstep(.45, .7, fine * .6 + (1. - r.a) * .5) * (1. - .85 * melt) * (1. - .8 * cliff)), steep); high = mix(high, r.a, steep);
        // The relief of what lies on level ground would stand on a cliff like scales. There the rock has its own.
        if (cliff > 0.) { vec3 n = normalize(i.normal), px = dFdx(p), py = dFdy(p), ax_ = cross(py, n), ay_ = cross(n, px); float area = dot(px, ax_); vec3 slope = sign(area) * (dFdx(r.a) * ax_ + dFdy(r.a) * ay_); s.normal = normalize(mix(s.normal, normalize(abs(area) * n - .22 * (1. - far) * slope), min(1., steep * 1.4) * cliff)); }
    }
    // From afar the ground is one colour, the same that the far land has, and another season colours it from close by.
    vec3 one = i.color.rgb; float light = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = mix(s.baseColor, one * clamp(light / .06, .45, 1.4), i.color.a * .8 * (1. - blend.w) * (1. - blend.z)); s.baseColor = mix(s.baseColor, laid, hides * (1. - steep));
    raised = high; s.occlusion *= mix(mix(.58, 1., high), .8, far); s.roughness = dot(blend, vec4(.88, .96, mix(.93, .40, smoothstep(.1, .6, wet) * film), .55)); s.roughness = mix(s.roughness, .34, soaked * smoothstep(-1.1, -.9, high_) * (1. - far)); s.specular = mix(.4, 1., blend.w); s.metallic = 0.;
    // Below the water nothing glitters.
    if (beach > 0.) { float under = 1. - smoothstep(-1.2, -.9, high_); s.specular *= 1. - .9 * under; s.roughness = mix(s.roughness, 1., under); }
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()); vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy); float trod = smoothstep(.10, .46, share.z / max(1. - share.w, .02));
    // Needles and blades end where the grass itself ends, here earlier and there later. Beyond that nobody asks for them.
    float gone = clamp((away - 36. + 26. * (cloud(p.xz * .13) - .5) - 14. * trod) / 38., 0., 1.); if (gone < 1.) near(s, i, share, away);
    if (gone > 0.) { Surface t = s; t.occlusion = 1.; vec3 n = normalize(i.normal); distant(t, i.color.rgb, p, n, clamp((1. - trod) * (1. - share.w), 0., 1.), SIDES(rock, p, n, 19.), texture(rock, p.xz / 83.).rgb); if (gone < 1.) { t.baseColor = mix(s.baseColor, t.baseColor, gone); t.normal = normalize(mix(s.normal, t.normal, gone)); t.occlusion = mix(s.occlusion, t.occlusion, gone); t.roughness = mix(s.roughness, t.roughness, gone); t.specular = mix(s.specular, t.specular, gone); t.metallic = 0.; } s = t; }
    s.alpha = 1.;
    // Water runs off a slope. It stands only where the ground is almost level.
    s.puddles *= smoothstep(.975, .997, normalize(i.normal).y);
    // Seen from a distance the grass stands in front of the water between it. Only a trodden way shows it still.
    s.puddles *= 1. - .9 * smoothstep(10., 38., away) * (1. - .7 * trod);
    // Far away the wet bends of the ground are too small to see, and a whole slope would mirror the sky like a pane.
    s.wet *= 1. - .7 * max(1. - smoothstep(.94, .99, normalize(i.normal).y), smoothstep(18., 70., away));
    snowed(s, p, normalize(i.normal), raised, .035 + .0006 * away);
}
