// A window of the bridge in the rain. Drops bend what lies behind them. The wipers of the middle windows push them
// aside, and new ones land until the next stroke. After a wave has hit the ship, water runs down in a sheet.
//
// UV spans one pane. The color of the vertices holds the pane's number and whether it has a wiper.
// Instance: how hard it rains, seconds for a stroke there and back (0 for off), how much of a sheet runs, a crack.
// Data: the light of the room, and 1 when the pane is the eye of somebody who stands in the rain.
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

void unlit(inout Unlit u, SurfaceInput i) {
    const vec2 SIZE = vec2(1.74, 1.88);
    vec2 p = i.uv * SIZE;
    float t = i.time, pane = floor(i.color.r * 32. + .5), fresh = 30.;
    float smear = 0.;
    if (i.color.g > .5 && i.instance.y > 0.) {
        // The blade swings from side to side. It passed this place at two moments of its stroke.
        float turn = t / i.instance.y * 6.2831853, at = acos(clamp(1. - 2. * i.uv.x, -1., 1.));
        fresh = min(mod(turn - at, 6.2831853), mod(turn + at, 6.2831853)) * i.instance.y / 6.2831853;
        smear = exp(-fresh * 7.) * (.35 + .65 * noise2(vec2(i.uv.y * 90., 3.)));
    }
    const float E = .0016;
    bool eye = i.data.w > .5;
    vec2 here = standing(p, t, fresh, pane, i.instance.x, eye);
    float hx = standing(p + vec2(E, 0.), t, fresh, pane, i.instance.x, eye).x, hy = standing(p + vec2(0., E), t, fresh, pane, i.instance.x, eye).x;
    vec2 bend = vec2(hx - here.x, hy - here.x) / E;
    float drop = here.y;
    // A sheet of water after a hit: thick folds that run down.
    float sheet = i.instance.z * smoothstep(0., .35, fresh + .05);
    vec2 fold = vec2(p.x * 3.1 + .35 * sin(p.y * 2.7 + t), p.y * .75 - t * 1.35);
    float s0 = noise2(fold * 2.1) + .5 * noise2(fold * vec2(6.3, 4.1)), s1 = noise2((fold + vec2(.03, 0.)) * 2.1) + .5 * noise2((fold + vec2(.03, 0.)) * vec2(6.3, 4.1));
    float s2 = noise2((fold + vec2(0., .03)) * 2.1) + .5 * noise2((fold + vec2(0., .03)) * vec2(6.3, 4.1));
    bend = bend * 1.0 + vec2(s1 - s0, s2 - s0) * 5. * sheet + vec2(0., .15) * smear * (noise2(vec2(p.y * 160., 1.)) - .5);
    float cover = clamp(max(max(drop, sheet * .95), smear * .5), 0., 1.);

    vec2 look = i.screen + vec2(-bend.x, bend.y) * vec2(.05, .08);
    vec3 behind = sceneColor(clamp(look, vec2(.002), vec2(.998)));
    // The upper rim of a drop is dark and the lower one bright, because a drop turns the picture upside down.
    float rim = clamp(-bend.y * .35, -.5, 1.);
    vec3 c = behind * (1. - .06 * drop * clamp(length(bend), 0., 1.)) + behind * rim * .3 * drop + vec3(.012, .015, .016) * (drop * .5 + sheet * .9);
    float a = cover;
    // White water in the sheet.
    float froth = sheet * smoothstep(.95, 1.3, s0);
    c += froth * vec3(.05, .058, .06);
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
