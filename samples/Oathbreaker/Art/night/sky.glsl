// The night over the pass, painted on a cube around the eye: a huge low moon, torn clouds that it lights from behind, a smear
// of blood on the horizon and three ridges of the mountains. rise.w turns it into the dawn of the last scene.
// The cloud image holds four noises made in Skies.cs: broad banks, torn edges, wisps and a warp.
float bank(vec2 p, float t) {
    vec4 warp = texture(vapour, p * .31 + vec2(.0011, .0004) * t);
    vec2 q = p + (warp.ba - .5) * .34;
    float broad = texture(vapour, q * .17 + vec2(.0006, .0002) * t).r;
    float torn = texture(vapour, q * .62 + vec2(.0021, .0007) * t).g;
    float wisp = texture(vapour, q * 2.3 + vec2(.0052, .0011) * t).b;
    return broad * .60 + torn * .30 + wisp * .14;
}

float crest(float turn, float seed, float base, float tall, float rough) {
    float a = texture(vapour, vec2(turn * .19 + seed, seed * 3.1)).r, b = texture(vapour, vec2(turn * .93 + seed * 7., seed)).g;
    float c = texture(vapour, vec2(turn * 5.1 - seed, seed * 5.)).b;
    return base + tall * (a - .32) + rough * (b - .5) + rough * .22 * (c - .5);
}

// Height of a mountain's flank: sharp spurs with smaller ones on their sides.
float spur(vec2 p) { return texture(vapour, p).g * .60 + texture(vapour, p * 2.3 + .31).g * .30 + texture(vapour, p * 5.9 + .73).g * .10; }

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 d = normalize(i.position - cameraPosition());
    float t = i.time, dawn = rise.w, h = max(d.y, 0.);
    vec3 m = moon.xyz, sunward = rise.xyz;
    float near = max(dot(d, m), 0.), away = length(d - m);

    // The clear air: blue black overhead, cold slate low down, and red where the lord's day went under.
    vec3 c = mix(vec3(.030, .041, .070), vec3(.0030, .0048, .0120), 1. - exp(-3.4 * h));
    float north = .5 - .5 * d.z / max(length(d.xz), 1e-4);
    float smear = exp(-13. * abs(h - .045)) * smoothstep(.45, .98, north);
    vec3 blood = vec3(.30, .018, .012) * tide.x;
    c += blood * smear * (1. - dawn);
    c += vec3(.085, .105, .150) * (.55 * exp(-5.5 * away) + 1.1 * exp(-17. * away)) * (1. - .8 * dawn);
    // Dawn climbs from ember to gold to a pale green blue.
    float east = max(dot(normalize(vec3(d.x, 0., d.z)), normalize(vec3(sunward.x, 0., sunward.z))), 0.);
    vec3 morning = mix(vec3(1.5, .46, .12), vec3(.62, .30, .24), smoothstep(.02, .20, h));
    morning = mix(morning, vec3(.14, .19, .30), smoothstep(.12, .55, h));
    float bare = distance(d, sunward);
    morning = morning * (.35 + .65 * pow(east, 3.)) + vec3(2.6, 1.25, .42) * exp(-6. * bare) + vec3(9., 5.6, 2.6) * exp(-26. * bare);
    c = mix(c, morning, dawn);

    // Stars, a few and small, thinned out near the moon and the horizon.
    vec3 a = abs(d); float axis = max(a.x, max(a.y, a.z));
    vec2 st = (a.x == axis ? d.yz : a.y == axis ? d.zx : d.xy) / axis * 62.; vec2 cell = floor(st);
    float seed = hash21(cell + 31. * (a.x == axis ? 1. : a.y == axis ? 2. : 3.) + 7. * sign(d.x + d.z));
    float pixelSize = max(length(dFdx(d)), length(dFdy(d))), wide = max(.055, 1.1 * pixelSize * 62.);
    vec2 off = st - cell - .2 - .6 * vec2(hash21(cell + 17.3), hash21(cell + 41.9));
    float star = seed > .30 ? 0. : (.10 + pow(hash21(cell + 5.1), 9.) * 2.2) * min(1., .004 / (wide * wide)) * exp(-2. * dot(off, off) / (wide * wide));
    c += vec3(.75, .85, 1.) * star * tide.z * smoothstep(.06, .4, h) * smoothstep(.12, .5, away) * (1. - dawn);

    // The moon's face.
    float r = moon.w;
    vec3 side = normalize(cross(vec3(0., 1., 0.), m)), over = cross(m, side);
    vec2 on = vec2(dot(d, side), dot(d, over)) / r;
    float rim = length(on), disc = near > .5 ? 1. - smoothstep(1. - 1.5 * pixelSize / r, 1. + .5 * pixelSize / r, rim) : 0.;
    if (disc > 0.) {
        vec3 look = texture(lunar, on * .485 + .5).rgb;
        vec3 bone = mix(vec3(1.10, .74, .50), vec3(1.05, .97, .84), smoothstep(-1.1, .75, on.y));
        c = mix(c, bone * look * .98 * (1. - .30 * pow(rim, 6.)) + c * .4, disc * (1. - .75 * dawn));
    }

    // Two decks of torn cloud. Light comes through where they are thin and catches the edges that face the moon.
    if (d.y > -.02) {
        float flat_ = 1. / (h + .115);
        vec2 p = d.xz * flat_ * vec2(.62, 1.) + 3.7, toMoon = normalize(m.xz * vec2(.62, 1.));
        float low = bank(p, t), ahead = bank(p + toMoon * .09, t);
        float cover = 1. - tide.y;
        // The wind keeps a hole open around the moon, so that only threads cross its face.
        cover += .17 * exp(-24. * away * away);
        float dense = smoothstep(cover - .055, cover + .20, low), facing = clamp(.5 + 3.2 * (low - ahead), 0., 1.);
        float through = exp(-4.6 * dense), lining = dense * exp(-3.2 * dense) * 2.6;
        float glow = .10 + 1.9 * pow(near, 26.) + .55 * pow(near, 5.);
        vec3 moonlit = vec3(.150, .185, .255) * glow * (lining * 1.35 + .28 * facing * dense);
        vec3 body = mix(vec3(.0085, .0105, .0190), vec3(.020, .023, .036), facing);
        vec3 under = blood * .75 * exp(-7. * h) * smoothstep(.2, .95, north) * (.35 + .9 * lining);
        vec3 night = moonlit + body * dense + under * dense;
        vec3 lit = vec3(1.9, .62, .20) * (lining * 1.2 + .5 * facing * dense) * (.25 + pow(east, 4.)) * exp(-2.2 * h) + vec3(.16, .11, .13) * dense;
        // Cirrus above them, drawn out by the wind.
        float veil = texture(vapour, d.xz * flat_ * vec2(.09, .36) + vec2(.0008 * t, .3)).r * texture(vapour, d.xz * flat_ * vec2(.33, .8) + .0013 * t).b;
        c += mix(vec3(.075, .095, .135) * (.15 + 1.6 * pow(near, 9.)), vec3(.9, .42, .24) * pow(east, 2.), dawn) * smoothstep(.24, .62, veil) * smoothstep(.02, .3, h) * .7;
        float seen = smoothstep(-.02, .05, d.y);
        c = mix(c, c * through + mix(night, lit, dawn), seen);
    }

    // Ridges, each nearer one darker, all of them standing in the mist that fills the valleys.
    float turn = atan(d.x, -d.z), moonTurn = atan(m.x, -m.z), north6 = pow(max(north, 0.), 6.);
    for (int j = 0; j < 3; j++) {
        float f = float(j);
        float top = crest(turn, .17 + .29 * f, .105 - .045 * f, .24 - .02 * f, .056 - .006 * f) * (.55 + .45 * smoothstep(.0, .7, abs(turn + .1)));
        float inside = smoothstep(-.6 * pixelSize, .6 * pixelSize, top - d.y);
        if (inside <= 0.) continue;
        float down = max(top - d.y, 0.), scale = 2.7 - .55 * f;
        // Spurs hang from the crest and part on their way down. Snow keeps to their broad backs, bare rock shows where they break off.
        vec2 face_ = vec2(turn * scale + .37 * f, (d.y - .7 * top) * scale * .50 + .23 * f), way = vec2(moonTurn > turn ? .012 : -.012, .008);
        face_ += .040 * (texture(vapour, face_ * 1.7).ba - .5);
        float lift = spur(face_), lit = clamp(.42 + 3.4 * (lift - spur(face_ + way)), 0., 1.);
        float snow = smoothstep(.34, .62, .55 * lit + .45 * lift) * smoothstep(.0, .006, down + .004 * lift);
        vec3 stone = mix(vec3(.0040, .0050, .0085), vec3(.0300, .0375, .0560) * (.30 + 1.0 * lit * lit) * (.75 + .9 * exp(-2. * away)), snow);
        vec3 haze = vec3(.0200, .0250, .0385) + blood * .07 * north6 + vec3(.020, .025, .036) * exp(-5. * away);
        float pool = clamp(.40 - .15 * f + (8.5 - 2. * f) * down * smoothstep(.0, .04, down) - .30 * (lift - .4), 0., 1.);
        vec3 night = mix(stone, haze, pool);
        vec3 day = mix(vec3(.055, .036, .036) + vec3(.16, .095, .075) * snow * (.4 + lit), vec3(.42, .20, .13), pool);
        c = mix(c, mix(night, day, dawn), inside);
    }
    // Below the ridges lies mist.
    vec3 mist = mix(vec3(.0180, .0225, .0345), vec3(.34, .20, .15), dawn);
    c = mix(c, mist, smoothstep(.02, -.10, d.y));
    u.color = c * tide.w;
    u.alpha = 1.;
}
