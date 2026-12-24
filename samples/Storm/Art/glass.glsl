// A window of the bridge in the rain. Drops bend what lies behind them. The wipers of the middle windows push them
// aside, and new ones land until the next stroke. When the sea hits the glass it bursts white, runs down as a thick
// film that bends the view, and tears into streams.
//
// UV spans one pane. The color of the vertices holds the pane's number and whether it has a wiper.
// Instance: how hard it rains, seconds for a stroke there and back (0 for off), how hard the sea hit, a crack.
// Data: the light of the room, and the seconds since the sea hit. The pane that is the eye of somebody on deck adds 100.
vec2 rand2(vec2 p) { return vec2(hash21(p), hash21(p + 71.7)); }

// How much water stands on the glass at a place: its height, and how much of the place is a drop. fresh is the seconds
// since the wiper passed.
vec2 water(vec2 p, float t, float fresh, float pane, float rain) {
    vec2 best = vec2(0.);
    // Drops that sit still, in three sizes. Each lands some time after the wiper has passed.
    for (int k = 0; k < 3; k++) {
        float size = k == 0 ? .105 : k == 1 ? .058 : .029;
        vec2 q = p / size + float(k) * 17.3 + pane * 5.1, cell = floor(q);
        vec2 r = rand2(cell);
        float beat = 2.6 + 3. * r.y, age = fract(t / beat + r.x) * beat;
        float there = step(r.y, (k == 0 ? .10 : k == 1 ? .20 : .30) * rain) * smoothstep(0., .1, min(age, fresh - 2.6 * fract(r.x * 7.3))) * smoothstep(beat, beat * .6, age);
        vec2 off = q - cell - .5 - (r - .5) * .5;
        off.x += .05 * sin(off.y * 6. + r.x * 40.);
        float radius = (.16 + .20 * fract(r.x * 31.7)) * there;
        float full = max(1. - (off.x * off.x + off.y * off.y * .75) / max(radius * radius, 1e-5), 0.);
        best = max(best, vec2(full * radius * size * .62, smoothstep(0., .30, full)));
    }
    // Drops that run. They wander, stop and leave a trail of beads.
    vec2 lane = vec2(.085, .62);
    float col = floor(p.x / lane.x);
    float shift = hash21(vec2(col, pane + 3.)), speed = .22 + .5 * hash21(vec2(col, pane + 9.));
    float y = p.y / lane.y - t * speed - shift * 9.;
    float row = floor(y), f = fract(y);
    vec2 r = rand2(vec2(col, row) + pane);
    if (r.x < .25 + .4 * rain) {
        float x = (r.y - .5) * .5 + .17 * sin(p.y * 13. + r.x * 40.) + .06 * sin(p.y * 37. + r.y * 9.);
        float dx = (fract(p.x / lane.x) - .5 - x) * lane.x;
        float stick = .55 + .125 * sin(t * 2.3 + r.x * 30.);
        float dy = (f - stick) * lane.y;
        float head = max(1. - (dx * dx + dy * dy * (dy < 0. ? .16 : 1.)) / .00016, 0.);
        float beads = step(dy, 0.) * max(1. - dx * dx / .000012, 0.) * smoothstep(-.4, -.02, dy) * max(.45 + .55 * sin(p.y * 160. + r.x * 60.), 0.);
        best = max(best, vec2(head * .0075 + beads * .0020, max(smoothstep(0., .3, head), smoothstep(0., .5, beads))) * smoothstep(.15, .5, fresh));
    }
    return best;
}

// A few big drops, too near for the eye to see them sharply. They land, stay for a moment and slide off.
vec2 blurred(vec2 p, float t, float rain) {
    vec2 best = vec2(0.);
    for (int k = 0; k < 2; k++) {
        float size = k == 0 ? .52 : .30;
        vec2 q = p / size + float(k) * 7.7;
        float beat = 2.2 + float(k), age = t / beat + hash21(floor(q) + 3.);
        vec2 cell = floor(q), r = rand2(cell + floor(age) * 13.);
        float old = fract(age), there = step(r.y, .22 * rain) * smoothstep(0., .04, old) * smoothstep(1., .35, old);
        vec2 off = q - cell - .5 - (r - .5) * .4;
        off.y -= .22 * old * old;
        float radius = .10 + .16 * fract(r.x * 31.7), full = max(1. - dot(off * vec2(1., .82), off * vec2(1., .82)) / (radius * radius), 0.);
        best = max(best, vec2(full * full * radius * size * .30, smoothstep(0., .9, full) * .8) * there);
    }
    return best;
}

vec2 standing(vec2 p, float t, float fresh, float pane, float rain, bool eye) {
    return eye ? blurred(p, t, rain) : water(p, t, fresh, pane, rain);
}

// Where on the glass the sea lands: heavy gouts, each with a rim that runs outward and rays. 1 is solid white.
float gouts(vec2 p, float age, float pane, float size) {
    float white = 0.;
    for (int k = 0; k < 4; k++) {
        vec2 r = rand2(vec2(pane * 3.1 + float(k), 5.7)), q = p / size - vec2(1.74, 1.88) * (vec2(.05) + .9 * r);
        float late = .11 * float(k) * r.x, since = age - late;
        if (since <= 0.) continue;
        float turn = atan(q.y, q.x), far = length(q * vec2(1., since > .12 ? .8 : 1.));
        float ray = noise2(vec2(turn * 5.1 + r.y * 40., 3. + float(k))) * .55 + noise2(vec2(turn * 16. + r.x * 20., 7.)) * .45;
        float reach = (.26 + .62 * ray) * (1. - exp(-since * 11.)) * (1.1 - .5 * r.x);
        white = max(white, smoothstep(reach, reach * .55, far) * exp(-since * 3.4));
        // Drops fly along the rays.
        float bead = noise2(vec2(turn * 23., far * 14. - since * 26.));
        white = max(white, smoothstep(.72, .86, bead) * smoothstep(reach * 1.9, reach, far) * exp(-since * 6.));
    }
    return white;
}

// The film that runs down after that: how thick it is. The streaks of the foam picture run along its first axis.
float film(vec2 p, float age, float pane) {
    // It falls fast at first and clings later.
    float fallen = 2.9 * age / (1. + .42 * age);
    vec2 q = vec2(p.y + fallen, p.x + .04 * sin(p.y * 4.3 + pane * 2.));
    float broad = texture(foam, q * vec2(.13, .26) + pane * .37).a, rope = texture(foam, q * vec2(.060, .17) + pane * .21).b, fine = texture(foam, q * vec2(.36, .80) + .3).a;
    // Streams stay in their beds while the film between them drains.
    float bed = texture(foam, vec2(p.y * .045 + .02 * age, p.x * .13 + .012 * sin(p.y * 3.1 + pane) + pane * .43)).b;
    float need = smoothstep(.1, 2.3, age);
    float sum = mix(broad * .56 + rope * .24 + fine * .20, bed * .70 + rope * .14 + fine * .16, smoothstep(.3, 1.8, age));
    return max(sum - mix(-.30, .92, need) - .10 * smoothstep(.6, 1.9, p.y) * need, 0.);
}

void unlit(inout Unlit u, SurfaceInput i) {
    const vec2 SIZE = vec2(1.74, 1.88);
    bool eye = i.data.w > 99.;
    vec2 p = i.uv * (eye ? vec2(2.4) : SIZE);
    float t = i.time, pane = floor(i.color.r * 32. + .5), fresh = 30.;
    float smear = 0.;
    if (i.color.g > .5 && i.instance.y > 0.) {
        // The blade swings from side to side. It passed this place at two moments of its stroke.
        float turn = t / i.instance.y * 6.2831853, at = acos(clamp(1. - 2. * i.uv.x, -1., 1.));
        fresh = min(mod(turn - at, 6.2831853), mod(turn + at, 6.2831853)) * i.instance.y / 6.2831853;
        smear = exp(-fresh * 7.) * (.35 + .65 * noise2(vec2(i.uv.y * 90., 3.)));
    }
    const float E = .0016;
    float age = eye ? i.data.w - 100. : i.data.w, power = i.instance.z;
    vec2 here = standing(p, t, fresh, pane, i.instance.x, eye);
    float hx = standing(p + vec2(E, 0.), t, fresh, pane, i.instance.x, eye).x, hy = standing(p + vec2(0., E), t, fresh, pane, i.instance.x, eye).x;
    vec2 bend = vec2(hx - here.x, hy - here.x) / E;
    float drop = here.y;
    // The sea on the glass. For the eye it is one big pane.
    float sheet = 0., white = 0.;
    if (power > .01) {
        const float F = .014;
        float size = eye ? .62 : 1.;
        vec2 g = p * size;
        float gone = age * (eye ? 1.35 : 1.) + (1. - power) * .9;
        float thick = film(g, gone, pane), side = film(g + vec2(F, 0.), gone, pane), over = film(g + vec2(0., F), gone, pane);
        // A blade clears more and more of it.
        float wiped = eye ? 1. : smoothstep(0., .12 + .55 * age, fresh);
        sheet = smoothstep(.0, .05, thick) * wiped;
        vec2 lean = vec2(side - thick, over - thick) / F;
        bend = mix(bend, vec2(0.), sheet) + lean * (eye ? .85 : .55) * sheet;
        // White water: the blow itself, then froth that the film carries down in ropes.
        vec2 q = vec2(g.x, g.y + 3.1 * gone / (1. + .42 * gone));
        float froth = texture(foam, q.yx * vec2(.34, .80) + pane * .17).r * .5 + texture(foam, q.yx * vec2(1.1, 2.1) + .4).r * .3 + texture(foam, q.yx * vec2(2.9, 4.3)).g * .2;
        float whole = eye ? smoothstep(.42, .06, age) * (.55 + .6 * texture(foam, g * vec2(.21, .17) + age * .3).a) : smoothstep(.34, .0, age) * .8;
        white = max(gouts(g, age, pane, size) * power, max(whole * power, smoothstep(.56 + .26 * smoothstep(0., 1.8, gone), .98, froth + .36 * exp(-gone * 2.4)) * sheet * exp(-gone * .8)));
        white *= .40 + .85 * froth;
    }
    bend += vec2(0., .15) * smear * (noise2(vec2(p.y * 160., 1.)) - .5);
    float cover = clamp(max(max(drop, sheet), max(smear * .5, white)), 0., 1.);
    // The picture behind has no water in the air, so before the eye that water has to show through.
    if (eye) cover *= mix(.42, 1., clamp(white, 0., 1.));

    vec2 look = i.screen + vec2(-bend.x, bend.y) * vec2(.05, .08);
    vec3 behind = sceneColor(clamp(look, vec2(.002), vec2(.998)));
    if (sheet > .01) {
        // Thick water blurs what is behind it.
        vec2 wide = vec2(.004, .010) * sheet * (eye ? 2.6 : 1.);
        behind = behind * .4 + .15 * (sceneColor(clamp(look + wide, vec2(.002), vec2(.998))) + sceneColor(clamp(look - wide, vec2(.002), vec2(.998)))
            + sceneColor(clamp(look + wide * vec2(-1., 1.), vec2(.002), vec2(.998))) + sceneColor(clamp(look + wide * vec2(1., -1.), vec2(.002), vec2(.998))));
    }
    // The upper rim of a drop is dark and the lower one bright, because a drop turns the picture upside down.
    float rim = clamp(-bend.y * .35, -.5, 1.);
    vec3 c = behind * (1. - .06 * drop * clamp(length(bend), 0., 1.)) + behind * rim * .3 * max(drop, sheet) + vec3(.012, .015, .016) * (drop * .5 + sheet * .35);
    // Lamps outside, or the torch, light the white water.
    vec3 lit = vec3(.030, .037, .040) + flood.x * vec3(1., .88, .70) * 1.1 + flood.y * vec3(.30, .30, .28) + (bolt.w + bolt2.w) * vec3(.62, .74, 1.) * .11;
    c = mix(c, lit, clamp(white, 0., 1.));
    float a = cover;
    // Glass on its own: a breath of grime at the edges, and the lamps of the room mirrored in it.
    float edge = min(min(i.uv.x, 1. - i.uv.x) * SIZE.x, min(i.uv.y, 1. - i.uv.y) * SIZE.y);
    float grime = eye ? 0. : .10 * exp(-edge / .05) + .015 * noise2(p * 5.);
    float facing = eye ? 0. : pow(1. - abs(dot(i.normal, i.view)), 4.);
    c = c * a + (vec3(.02, .023, .024) * grime * 3. + i.data.rgb * (.35 * facing + .02)) * (1. - a);
    a = max(a, grime + .25 * facing);
    if (i.instance.w > 0. && pane == floor(i.instance.w)) {
        // A star of cracks.
        vec2 q = p - vec2(.7, .8);
        float r = length(q), turn = atan(q.y, q.x) * 11. / 6.2831853;
        float ray = abs(fract(turn + .4 * noise2(vec2(floor(turn), r * 3.))) - .5) / 11. * 6.28 * r;
        float ring = abs(fract(r * 5.5 + noise2(vec2(floor(turn) * 3., 1.))) - .5) / 5.5;
        float line = max(smoothstep(.006, .001, .5 / 11. * 6.28 * r - ray), smoothstep(.004, .001, ring) * step(.45, noise2(vec2(floor(turn), floor(r * 5.5)) * 7.)) * smoothstep(.9, .2, r));
        c = mix(c, behind * 1.5 + .03, line * .6);
        a = max(a, line * .6);
    }
    u.color = c;
    u.alpha = a;
}
