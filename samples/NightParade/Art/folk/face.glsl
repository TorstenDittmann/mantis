// A face of our own, see Skin.cs. The facts hold the slope along both ways of the picture, and the roughness. The vertex's red says how open a place is, green how
// thickly hair grows there. The fourth number of the flesh says how many years the sun has had. The instance says what the hour has done to it: how dry it is (1 is
// out of the rain), how much of the sweat is wiped off (1 is all of it), and what lies on it from the work, see Likeness.Trade: 1 is nothing, 2 soot, 3 flour, 4 the dust of the road, 5 freckles, 6 a mole that nobody else has,
// and behind the point a number of its own.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    return normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y));
}
// The last soft brush over the picture wipes out what is thinner than itself, and that would be every brow and lid across a table. So what is dark on a face gets
// broader with the distance, by about that brush, as somebody would paint it: the darkest of a few places round this one.
vec3 firm(vec2 uv, float away, vec3 here) {
    vec2 grows = clamp(2.3 * (abs(dFdx(uv)) + abs(dFdy(uv))) * vec2(.367, .320), vec2(min(.0045, .0014 * away)), vec2(min(.0048, .0038 * away))) / vec2(.367, .320);
    // From across a street lid and brow would run into one dark hollow, so there the lids stay thin and only the brow speaks.
    float street = smoothstep(2., 3.6, away); grows *= 1. - street * mix(.35, 1., smoothstep(.318, .330, uv.y) * smoothstep(.41, .40, uv.y)); vec3 best = here; float least = dot(here, vec3(.333));
    for (int k = 0; k < 6; k++) { float a = float(k) * 1.0472; vec3 c = textureLod(portrait, uv + grows * vec2(.7 * cos(a), .7 * sin(a)), 0.).rgb; float l = dot(c, vec3(.333)); if (l < least) { least = l; best = c; } }
    // Only ink, lids and lips do it. The large soft shades stay where they are.
    return mix(here, best, smoothstep(.10, .22, dot(here, vec3(.333)) - least) * smoothstep(.8, 1.3, away));
}
float cloud(vec2 p) { return .54 * noise2(p) + .29 * noise2(p * 2.1 + 7.) + .17 * noise2(p * 4.3 + 19.); }
// One round mark in each cell of a grid: which way its middle lies, how far away that is, and a number of its own.
vec4 mark(vec2 p) {
    vec2 c = floor(p), d = fract(p) - .5 - .42 * (vec2(hash21(c + .37), hash21(c + 57.3)) - .5);
    return vec4(d, length(d), hash21(c + 113.1));
}
// Skin is a net of small diamonds, as on a hand.
float net(vec2 p) {
    p += .4 * vec2(noise2(p * .6), noise2(p * .6 + 5.));
    vec2 a = vec2(p.x + p.y, p.x - p.y) * .7, f = abs(fract(a + .4 * noise2(p * 1.3)) - .5);
    return smoothstep(.0, .22, min(.5 - f.x, .5 - f.y));
}

void surface(inout Surface s, SurfaceInput i) {
    s.snow = 0.; // Skin is warm. Hers is not, but on a face it would only look like dirt.
    vec2 uv = i.uv;
    // The skin is one calm colour. Only what is drawn on it, lips, brows and ears, keeps its edge.
    vec3 drawn = texture(portrait, uv).rgb, color = textureLod(portrait, uv, 6.5).rgb, shape = textureLod(facts, uv, 2.).rgb;
    color = mix(color, drawn, max(smoothstep(.02, .06, (drawn.r - drawn.g) - (color.r - color.g)), smoothstep(.10, .22, dot(color - drawn, vec3(.333)))));
    float open = i.color.r, hair = i.color.g, years = flesh.w;
    // A painted face, see Bold.cs: the picture has said everything, and only what the hour does to it comes here.
    if (look.w < .05) {
        float away = distance(i.position, cameraPosition()); if (away > .8 && away < 14. && uv.y > .25 && uv.y < .62 && abs(uv.x - .5) < .16) drawn = firm(uv, away, textureLod(portrait, uv, 0.).rgb); if (away > 2.) { float lids = smoothstep(.326, .336, uv.y) * smoothstep(.40, .39, uv.y); drawn = mix(drawn, max(drawn, textureLod(portrait, uv, 5.).rgb * .72), lids * smoothstep(2., 3.6, away)); }
        color = mix(drawn * look.rgb, flesh.rgb * vec3(.80, .74, .74), smoothstep(.80, .85, uv.y));
        float shorn = step(scalp.w, .6); color = mix(color, scalp.rgb * mix(.6, 1., shorn), mix(.9, .58, shorn) * smoothstep(mix(.35, .15, shorn), .75, hair) * step(moist.z, .5)); // What is shaved lets the skin through.
        // What somebody feels goes into the face in two or three broad strokes: red on cheeks, nose and brow, or the blood goes out of them and leaves them blue.
        float mood = i.instance.w > .55 ? (1. - i.instance.w) * 2.5 : (i.instance.w - .5) * 2.2; if (abs(mood) > .02) {
            vec2 mm = vec2(abs(uv.x - .5) * 367., (.362 - uv.y) * 320.); float slant = .30 * (mm.x - 35.), stroke = 2.2 * sin(mm.x * .55 + mm.y * .21) + 1.3 * sin(mm.x * 1.3);
            float cheek = smoothstep(1.12, .80, length(vec2((mm.x - 36.) / 21., (mm.y + 33. - slant + stroke * .6) / 12.5))), nose = smoothstep(1.1, .7, length(vec2(mm.x / 10., (mm.y + 37.) / 9.))), brow = smoothstep(1.1, .75, length(vec2(mm.x / 46., (mm.y - 41. + stroke * .5) / 15.)));
            float where = mood > 0. ? max(cheek, max(.75 * nose, .55 * brow * smoothstep(.55, .85, mood))) : max(.85 * cheek, .75 * brow); where *= 1. - .9 * hair;
            color *= mix(vec3(1.), mood > 0. ? vec3(1.10, .66, .58) : vec3(.70, .84, 1.06), min(1., 1.1 * abs(mood)) * where); if (mood < 0.) color = mix(color, vec3(dot(color, vec3(.33))) * vec3(.94, 1., 1.10), .40 * -mood * (1. - hair));
        }
        s.baseColor = color * mix(vec3(.50, .36, .38), vec3(1.), smoothstep(.0, .62, open)) * mix(1., .80, 1. - i.instance.x);
        s.normal = i.normal; s.roughness = mix(.90, .40, max(1. - i.instance.x, .5 * moist.x)); s.metallic = 0.; s.occlusion = mix(.35, 1., open); s.scatter = vec3(.44, .17, .10); s.wet = 0.;
        return;
    }
    float rain = 1. - i.instance.x, sweat = 1. - i.instance.y, trade = floor(i.instance.z + .001), own = fract(i.instance.z) * 37.;
    // Below the chin the picture turns a corner, and nothing may be read from the slope there.
    float corner = smoothstep(.016, .004, abs(uv.y - .711));
    open = max(open, .7 * max(corner, smoothstep(.705, .725, uv.y)));
    // The dip above the lips is shallow, and what the bake takes for a hole there is only the shade of the nose.
    { vec2 dip = vec2((uv.x - .5) * 367., (.362 - uv.y) * 320. + 59.5); dip.x = exp(-(dip.x * dip.x / 40. + dip.y * dip.y / 14.)); open = max(open, .85 * dip.x); color *= mix(vec3(1.), vec3(1.42, 1.06, .84), dip.x); }
    color *= look.rgb;
    // The neck ends in the collar bones without a line: its last centimetre takes on the colour of the throat below.
    color = mix(color, flesh.rgb, smoothstep(.785, .838, uv.y + .02 * (noise2(uv * 900.) - .5)));

    // Where on the face it is, in millimetres from between the eyes: to one side, and up.
    vec2 mm = vec2(abs(uv.x - .5) * 367., (.362 - uv.y) * 320.);
    float nose = exp(-(mm.x * mm.x / 190. + (mm.y + 36.) * (mm.y + 36.) / 170.));
    float cheek = exp(-((mm.x - 35.) * (mm.x - 35.) / 420. + (mm.y + 31.) * (mm.y + 31.) / 330.));
    float brow = smoothstep(17., 34., mm.y) * smoothstep(66., 40., mm.x), jaw = smoothstep(-58., -88., mm.y);
    float lips = exp(-pow(mm.x / 27., 4.) - pow((mm.y + 66.) / 10., 4.)), ear = smoothstep(96., 106., mm.x) * smoothstep(-52., -36., mm.y) * smoothstep(26., 12., mm.y);
    open = max(open, .17 * lips); // lips that touch are never quite black between them
    float lid = exp(-pow(length(vec2((mm.x - 30.5) / 17., (mm.y - 1.) / 9.)), 4.)), temple = smoothstep(38., 54., mm.x) * smoothstep(-14., 6., mm.y);
    float bare = (1. - lips) * (1. - .85 * lid) * (1. - hair);

    // Who works with coal, flour or earth is never quite clean, and others are.
    const float clean = 0.;
    // No two places have the same colour. Blood comes and goes under it, and where the bone is near it is yellow.
    const float broad = 0., patch_ = 0., fine = 0.;
    color *= 1. + clean * (.12 * patch_ + .09 * fine) * (.45 + .55 * years) * bare;
    color *= mix(vec3(1.), vec3(1.08, .945, .90), clean * bare * clamp(1.5 * patch_ + .9 * broad, -.25, 1.));
    color *= mix(vec3(1.), vec3(1.035, 1.03, .93), .8 * brow);
    color *= mix(vec3(1.), vec3(1.02, 1.035, .90), cheek * bare);
    color *= mix(vec3(1.), vec3(.95, .99, .98), .7 * jaw * bare);
    // Where it is thin a face turns red with the years: the nose with its wings, and the ears. What cold and rice wine do lies in the picture, see Skin.cs.
    color *= mix(vec3(1.), vec3(1.15, .75, .68), clamp((.40 * nose * (.6 + 1.1 * (patch_ + .5)) + .12 * cheek + .50 * ear) * (.12 + .60 * years), 0., 1.) * (1. - lips));
    // Under the cheekbone the light comes back from the face itself, and the shade there is warm.
    color *= mix(vec3(1.), vec3(1.10, .97, .92), bare * exp(-pow((mm.x - 36.) / 22., 2.) - pow((mm.y + 20.) / 15., 2.)));
    color.b *= .97; // much of the light in the open is blue, and skin takes most of it in
    // The throat lies in the shadow of the chin, where skin looks more orange than it is.
    color *= mix(vec3(1.), vec3(.99, 1.06, 1.09), smoothstep(.66, .74, uv.y));

    // What the sun leaves: brown spots with an edge, on temples, cheekbones and brow.
    float sun = max(max(brow, temple), smoothstep(16., 34., mm.x) * smoothstep(-66., -40., mm.y)) * bare;
    vec4 spot = mark(uv * vec2(54., 47.) + own), small = mark(uv * vec2(132., 115.) + own);
    float ragged = .24 * (noise2(uv * vec2(420., 366.)) - .5);
    float brown = .75 * step(1. - .25 * years, spot.w) * smoothstep(.07 + .22 * spot.w * fract(spot.w * 17.), .02, spot.z + ragged - .06) + .5 * step(1. - .13 * years, small.w) * smoothstep(.24, .10, small.z + ragged);
    color *= mix(vec3(1.), vec3(.60, .47, .37), 0. * brown * sun);
    // Freckles, of somebody young who is outside all day.
    vec4 freck = mark(uv * vec2(170., 148.) + 3.);
    float freckled = step(4.5, trade) * step(trade, 5.5) * exp(-(mm.y + 24.) * (mm.y + 24.) / 330.) * smoothstep(58., 40., mm.x);
    color *= mix(vec3(1.), vec3(.74, .60, .48), .8 * freckled * step(.45, freck.w) * smoothstep(.10 + .20 * freck.w, .05, freck.z + ragged * .6));
    // A mole that nobody else has.
    vec2 at = vec2((uv.x - .5) * 367., mm.y) - vec2(mix(-1., 1., step(.5, fract(own * 3.7))) * mix(15., 44., fract(own * 7.3)), mix(-14., -56., fract(own * 5.1)));
    float mole = smoothstep(1.5, .8, length(at) + ragged * 2.) * step(5.5, trade);
    color = mix(color, vec3(.095, .045, .028), .82 * mole);

    // The head below the hair is dark with roots.
    // Single roots, where the hair is parted.
    float root = smoothstep(.55, .35, length(fract(uv * vec2(420., 330.) + .4 * noise2(uv * 900.)) - .5) * 1.3);
    // The first hairs come one by one, finer than those behind them, and each lies as the comb has laid it.
    float comb = uv.x * 1250. + 3.2 * noise2(uv * vec2(90., 50.)) + 20. * (uv.y - .2) * (uv.x - .5), first = smoothstep(.50, .66, noise2(vec2(comb, uv.y * 46.))) * smoothstep(.005, .09, hair + .05 * (noise2(vec2(comb * .7, 3.)) - .5));
    color = mix(color, scalp.rgb, scalp.w * clamp(smoothstep(.12, .72, hair + .16 * (noise2(uv * vec2(700., 160.)) - .5)) + .6 * root * smoothstep(.05, .2, hair), 0., 1.));
    color = mix(color, scalp.rgb * .55, .62 * first * smoothstep(.42, .30, uv.y) * step(scalp.w, .9));

    // From two metres on nobody has single hairs in the brows any more, and there they are painted, on the same bow as in Mane.Bristles.
    float off_ = smoothstep(1.6, 2.1, distance(i.position, cameraPosition()));
    if (off_ > 0.) {
        float t = (mm.x - 14.5) / 32.5, bow = (mm.y - 12.8 - 7. * sin(clamp(t, 0., 1.) * 2.1) + 2. * t) / mix(4., 1.8, clamp(t, 0., 1.));
        color = mix(color, scalp.w > .9 ? scalp.rgb * .8 : vec3(.045, .032, .025), .78 * (1. - .35 * years) * off_ * smoothstep(-.1, .14, t) * smoothstep(1.04, .72, t) * exp(-bow * bow * 1.3));
    }

    // Pores, widest beside the nose, and the net of lines that all skin has. They are wide open there, and hold the shade.
    const float near = 0.;
    vec2 relief = vec2(0.); float gloss = 0., film = 0.;
    if (near > .01) {
        float wide = bare * clamp(.30 + .85 * nose + .60 * cheek * smoothstep(48., 22., mm.x) + .25 * brow, 0., 1.) * (.62 + .38 * years);
        vec4 pore = mark(uv * vec2(345., 300.));
        float size = .16 + .22 * pore.w, pit = smoothstep(size, .03, pore.z) * wide;
        relief += pore.xy / max(pore.z, .03) * smoothstep(size + .06, size * .5, pore.z) * smoothstep(.0, .10, pore.z) * wide * .30;
        color *= 1. - .26 * pit * near; gloss += .12 * pit;
        const float e = .00034;
        vec2 grain = vec2(300., 262.);
        float h = net(uv * grain), hx = net((uv + vec2(e, 0.)) * grain), hy = net((uv + vec2(0., e)) * grain);
        relief += vec2(hx - h, hy - h) * (.15 + .24 * years) * bare;
        gloss += .05 * (1. - h) * bare;
        float t = noise2(uv * 2100.);
        relief += (vec2(noise2((uv + vec2(.00022, 0.)) * 2100.), noise2((uv + vec2(0., .00022)) * 2100.)) - t) * .05;
        relief *= near;
        relief += -at / 1.5 * mole * .5;
    }

    // Skin is oily where it is red, and dull on the cheeks. The shine breaks up in patches.
    float rough = shape.b + .05 + gloss - (.17 * nose + .13 * brow + .05 * cheek) * (.75 + 1.1 * patch_) - .06 * lid;

    // What the work leaves. It lies in the lines, and is thinnest where a sleeve goes over the brow.
    float low = clamp(length((shape.rg - .5) * 2.) * 2.2, 0., 1.);
    float wiped = smoothstep(.40, .66, cloud(uv * vec2(9., 64.) + own + 3.)), lies = smoothstep(.40, .68, cloud(uv * vec2(24., 27.) + own) + .10 * patch_);
    if (trade > 1.5 && trade < 4.5) {
        float much = (.24 + .76 * lies) * mix(1., .35 + .65 * wiped, brow) * (1. - .8 * lid) * (1. - .75 * lips);
        much *= trade < 2.5 ? clamp(.25 + .55 * brow + .65 * temple + .5 * jaw + .5 * nose + .3 * cheek, 0., 1.) : trade < 3.5 ? clamp(.35 + .6 * brow + .5 * cheek + .3 * nose, 0., 1.) : clamp(.3 + .3 * brow + .4 * temple + .5 * jaw, 0., 1.);
        float speck = smoothstep(.62, .80, noise2(uv * vec2(700., 610.))) * lies;
        vec3 stuff = trade < 2.5 ? vec3(.040, .033, .029) : trade < 3.5 ? vec3(.66, .61, .52) : vec3(.27, .19, .125);
        much = clamp(much * (trade < 2.5 ? .34 : trade < 3.5 ? .34 : .34) + .22 * low * much + (trade < 2.5 ? .10 : .22) * speck, 0., .85) * (1. - .6 * rain) * smoothstep(.0, .4, open);
        // Drops have run through it.
        float ran = smoothstep(.20, .05, abs(fract(uv.x * 23. + .30 * noise2(vec2(uv.x * 40., uv.y * 21.)) + own) - .5)) * step(.45, hash21(vec2(floor(uv.x * 23. + own), 4.))) * (sweat + rain) * smoothstep(30., 6., mm.y);
        much *= 1. - .75 * ran;
        color = mix(color, stuff, much); rough = mix(rough, trade < 2.5 ? .62 : .88, much);
    }

    // Sweat shines on brow, nose and lip, with a few drops at the temples. Rain is on all of it: first a film, then drops, and some of them run.
    float wet = max(sweat * clamp(1.1 * brow + nose + .8 * temple + .5 * jaw + .35 * exp(-(mm.x * mm.x / 400. + (mm.y + 55.) * (mm.y + 55.) / 30.)), 0., 1.), rain) * (1. - hair) * smoothstep(.15, .6, open);
    if (wet > .01) {
        film = wet * smoothstep(.30, .75, cloud(uv * vec2(40., 34.) + 5.) + .35 * wet);
        for (int k = 0; k < 2; k++) {
            vec4 drop = mark(uv * (k == 0 ? vec2(58., 50.) : vec2(128., 112.)) + float(k) * 7.);
            float size = (.13 + .24 * fract(drop.w * 13.)) * (k == 0 ? .8 : 1.), there = step(1. - (k == 0 ? .30 : .36) * max(rain, .22 * wet * (temple + .3)) , drop.w), round_ = there * smoothstep(size, size * .82, drop.z) * mix(near, 1., .3);
            relief = mix(relief, -drop.xy / size * .95, round_); film = max(film, round_);
            // A drop is a lens: the sky stands in it upside down, bright below and dark above.
            color *= 1. + round_ * (clamp(drop.y / size, -1., 1.) * .55 - .06);
        }
        // The way of a drop goes down the face, never quite straight.
        float way = uv.x * 31. + own + .55 * noise2(vec2(uv.x * 26., uv.y * 17.)) + .12 * noise2(uv * vec2(80., 90.)), lane = floor(way), across = fract(way) - .5;
        float runs = step(1. - .62 * max(rain, .5 * wet), hash21(vec2(lane, 9.))) * smoothstep(.13, .07, abs(across)) * smoothstep(.0, .06, uv.y - .20 - .2 * hash21(vec2(lane, 2.))) * smoothstep(.08, .4, wet);
        relief += vec2(-across * 7.5 * runs, 0.) * near; film = max(film, runs);
        color *= 1. + runs * (.24 * smoothstep(-.02, .06, across) - .13) * near;
        rough = mix(mix(rough, .34, .7 * wet), .10 + .16 * (1. - rain), .9 * film); color *= mix(vec3(1.), vec3(.86, .82, .80), wet);
    }
    // Whoever stands under a wide sky is used to its blue, and sees skin that lies towards it as skin.
    color *= mix(vec3(1.), vec3(1.20, 1.0, .82), clamp(i.normal.y * 1.6 + .25, 0., 1.) * (1. - hair));
    // In the collar there is little light.
    color *= mix(1., .74, smoothstep(.735, .84, uv.y));
    s.normal = bent(i.normal, i.position, uv, (shape.rg - .5) * 2. * look.w * (1. - corner) * 1.15 * (1. - .5 * film) + relief);
    // Deep in the folds light has been red several times.
    s.baseColor = color * mix(vec3(.84, .71, .65), vec3(1.), smoothstep(.0, .75, open)) * mix(mix(vec3(.06), vec3(.42, .15, .11), lips), vec3(1.), smoothstep(.02, .30, open)); // where lips meet the shade is their own colour
    s.roughness = clamp(rough + hair * .2, .12, 1.);
    // Red goes far below the skin and blue does not, so the edge of a shade is warm. Where there is only gristle it goes through.
    s.scatter = mix(vec3(.44, .17, .10), vec3(.62, .20, .11), clamp(nose + ear, 0., 1.));
    // Steam settles on a face, most on brow, nose and cheeks.
    s.roughness = mix(s.roughness, .33 + .16 * noise2(uv * 60.), moist.x * smoothstep(.2, .7, open) * (1. - .7 * hair));
    // Whoever has burnt for a long time: soot that has eaten into the skin, thin where the bone is, and cracks in which it is still a little warm.
    if (moist.z > 0.) {
        float n = (noise2(uv * 11.) + .5 * noise2(uv * 29.) + .25 * noise2(uv * 71.)) / 1.75, thick = smoothstep(.34, .60, n + .22 * (1. - open));
        float a = abs(noise2(uv * 13. + 1.8 * noise2(uv * 7.)) - .5), b = abs(noise2(uv * 27. + 9. + 1.5 * noise2(uv * 15.)) - .5), crack = max(smoothstep(.020, .004, a), .6 * smoothstep(.024, .006, b)) * smoothstep(.30, .55, n);
        s.baseColor = mix(s.baseColor * vec3(.62, .56, .54), vec3(.020, .016, .014) * (1. + .8 * (fine + .5)), moist.z * (.30 + .62 * thick)) * (1. - .85 * crack);
        s.roughness = mix(s.roughness, .82, .8 * thick); s.emissive += moist.w * crack * thick * vec3(1., .10, .012);
    }
    s.metallic = 0.;
    // Behind the teeth it is dark: no sky shines there.
    float deep = smoothstep(.22, .04, open);
    s.roughness = mix(s.roughness, 1., deep);
    s.occlusion = mix(.12, 1., open) * (1. - deep);
    s.wet = 0.; // The rain is drawn above, drop by drop.
}
