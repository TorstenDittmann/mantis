// The polished tunnels: slate that a body fifteen feet wide has slid over for a hundred million years, and what it leaves behind.
// UV is in metres: along the tunnel, and around it from the middle of the floor, 16 m to the middle of the roof and back. The vertex colour has the
// polish in red, the height over the floor in green (of 5 m), how far a mouth or a corner shelters it in blue, and light in alpha.
//   soak    how much water stands on the floor, hangs on the walls, how much old slime there is, how much lies the ghost of the masons' work
//   dots   where on a wall something has written with slime, and how far that reaches
//   trail  where the shoggoth is, and how much fresh slime lies there
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
vec3 film(float t) { return .5 + .5 * cos(6.2832 * (t * vec3(1., 1.22, 1.48) + vec3(0., .02, .08))); }

// Beads of water: their slope and how much of the point they cover.
vec3 beads(vec2 p, float share, float seed) {
    vec2 cell = floor(p), q = fract(p) - .5;
    float k = hash21(cell + seed), size = mix(.12, .40, k * k);
    vec2 at = (vec2(hash21(cell + seed + 31.7), hash21(cell + seed + 73.1)) - .5) * (.9 - 2. * size), d = q - at;
    d.x *= 1. + .35 * k;
    float r = length(d) / size, on = step(1. - share, hash21(cell * 1.31 + seed + 5.)) * step(r, 1.);
    return vec3(d / size * smoothstep(1., .55, r) * 1.3, 1.) * on;
}

// One hand of the writing: how thick the slime lies, its slope, and where it has touched the wall at all. Every cell holds a group of two to six dots, pressed in by one
// finger, and a few of them run. The page is that many metres wide to each side of the middle, and goes that far down and up.
vec4 writing(vec2 at, vec2 unit, float seed, vec3 page) {
    vec4 best = vec4(0.);
    // No edge of it is round.
    at += (vec2(noise2(at * 34. + seed), noise2(at * 34. + seed + 50.)) - .5) * .014;
    for (int above = 0; above < 2; above++) {
        vec2 cell = floor(at / unit) + vec2(0., float(above)), q = at - (cell + .5) * unit;
        vec2 middle = (cell + .5) * unit;
        float k0 = hash21(cell + seed), reach = max(abs(middle.x) / page.x, middle.y > 0. ? middle.y / page.z : -middle.y / page.y);
        // It is a page: whole groups are there or not, and nothing hangs over its edge.
        if (k0 < .08 || reach > 1.) continue;
        float count = 2. + floor(hash21(cell + seed + 17.) * 5.), lean = k0 * 9., big = mix(.80, 1.12, hash21(cell + seed + 29.));
        for (int k = 0; k < 6; k++) {
            if (float(k) >= count) break;
            float h = hash21(cell * 1.7 + seed + float(k) * 7.), turn = float(k) * 6.2832 / max(count - 1., 2.) + lean, r = .034 * big * (.95 + .1 * h);
            // The first one lies in the middle, and the others around it, as in a flower.
            vec2 c = k == 0 && count > 3. ? vec2(0.) : vec2(sin(turn), cos(turn)) * unit * .245 * (.95 + .1 * h), d = q - c;
            d.y *= d.y < 0. ? .82 : 1.;
            float x = length(d) / r;
            best.w = max(best.w, step(x, 1.5));
            if (x < 1.) { float high = sqrt(1. - x * x); if (high > best.x) best.xyz = vec3(high * mix(.45, 1., smoothstep(.1, .75, x)), d / r * mix(1.1, -min(1. / (high + .25), 1.9), smoothstep(.45, .72, x))); }
            float run = step(.78, h) * (.05 + .30 * h * h * hash21(cell + float(k) + seed + 3.));
            if (d.y < 0. && d.y > -run - .02) {
                float along = -d.y / max(run, .01), wide = mix(.012, .0055, clamp(along * 1.6, 0., 1.)) + .0065 * smoothstep(.12, .0, abs(along - .97)), side = (q.x - c.x + .004 * sin(at.y * 37. + h * 9.)) / wide;
                best.w = max(best.w, step(abs(side), 1.8));
                if (abs(side) < 1. && along < 1.03) { float high = .55 * sqrt(1. - side * side); if (high > best.x) best.xyz = vec3(high, -side * 1.1, 0.); }
            }
        }
    }
    return best;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal);
    float away = distance(p, cameraPosition()), close = 1. - smoothstep(1.2, 5., away), nearer = 1. - smoothstep(.5, 2.2, away);
    vec2 uv = i.uv;
    // Along the tunnel and around it, on the surface.
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    vec3 t = normalize(a * ux.x + b * uy.x + vec3(1e-9)), v = normalize(a * ux.y + b * uy.y + vec3(1e-9));

    // The two ways round meet in the middle of the roof. Stains take a place that is the same from both sides there, and nowhere else.
    float about = sin(uv.y * .392699);
    vec2 o = vec2(uv.x + 1.7 * about, abs(uv.y) + .8 * about);
    // One tile is four metres. The next one is turned round, so that nobody finds the same crack twice in a row.
    vec2 m = uv / 4.;
    float other = smoothstep(.42, .58, cloud(o * .31 + 40.));
    vec2 m2 = vec2(1. - m.x, m.y) * vec2(1., 1.) + vec2(.37, .53);
    vec3 color = mix(texture(stone, m).rgb, texture(stone, m2).rgb, other);
    vec3 d = texture(stonedata, m).rgb, d2 = texture(stonedata, m2).rgb;
    d2.x = 1. - d2.x;
    d = mix(d, d2, other);
    vec3 w = mix(texture(worn, m).rgb, texture(worn, m2).rgb, other);
    vec3 f = texture(fine, uv * 2.).rgb;
    float high = d.z * 40., rough = w.r * .82 - .02, cavity = w.g / .8, raw = w.b, polish = i.color.r * (1. - raw);
    vec2 slope = (d.xy - .5) * 2.5 * mix(1.3, 1., polish);
    float up = i.color.g * 5., round = abs(uv.y), level = smoothstep(.75, .95, n.y);

    // The masons who cut this tunnel lined it with great blocks. Joint and stone have been rubbed down together until only a line is left.
    float course = 1.18, row = floor((round + .59) / course), shift = hash21(vec2(row, step(0., uv.y) * 3. + 9.));
    float block = 2.1 + .9 * shift, along = uv.x / block + shift * 7., wobble = (cloud(o * 2.7) - .5) * .05 + (noise2(uv * 21.) - .5) * .006;
    vec2 e = vec2(abs(fract(along) - .5) * block - block * .5, abs(fract((round + .59) / course) - .5) * course - course * .5) + wobble;
    float seam = max(e.x, e.y), ghost = soak.w * smoothstep(.40, .62, cloud(o * .23 + 11.));
    float joint = smoothstep(-.009, -.002, seam) * ghost * smoothstep(.36, .6, cloud(o * 1.1 + 33.)), tone = hash21(vec2(floor(along), row + step(0., uv.y) * 31.));
    color *= mix(1., .80 + .45 * tone, ghost * .8);
    color = mix(color, vec3(.115, .118, .108) * (.6 + .5 * f.z), joint * .6);
    rough = mix(rough, .62, joint * .7);
    slope += joint * .25 * vec2(sign(fract(along) - .5) * step(e.y, e.x), sign(fract((round + .59) / course) - .5) * step(e.x, e.y));

    // In every bay an arch of paler, harder stone, cut from wedges, which has kept a soft ridge. No two have come down to us alike.
    float number = floor(uv.x / 2.7 + .5), hand = step(0., uv.y);
    float fray = (cloud(vec2(o.y * 1.3, number * 9.)) - .5) * .10 + (noise2(uv * 11.) - .5) * .022, bay = abs(fract(uv.x / 2.7 + .5) - .5) * 2.7 + fray;
    float kept = smoothstep(.16, .42, cloud(vec2(o.y * .55, number * 5.3 + 2.)) + .10 * (d.z - .45) + .12 * (hash21(vec2(number, 4.)) - .3));
    kept *= smoothstep(.30, .56, cloud(o * vec2(2.6, 1.5) + 61.) + .22 * (d.z - .4) + .16 * smoothstep(.6, 2., up));
    float arch = smoothstep(.340, .270, bay + .05 * (f.z - .5)) * kept * mix(.45, 1., smoothstep(.15, 1.1, up)) * step(.001, soak.w), part = round / (.62 + .25 * hash21(vec2(number, 8.))) + .5 + number * .37;
    float wedge = abs(fract(part) - .5) * .74, cut = max(smoothstep(.009, .001, wedge + (noise2(uv * 17.) - .5) * .010), .7 * smoothstep(.014, .002, abs(bay - .325)) * step(.8, up)) * arch * smoothstep(.30, .55, cloud(o * 1.7 + 3.));
    vec2 stone_ = vec2(floor(part), number + 31. * hand);
    vec3 hard = vec3(.088, .094, .088) * (.55 + 1.0 * d.z) * (.82 + .3 * hash21(stone_)) * (.65 + .7 * cloud(o * vec2(2.1, 3.7) + hash21(stone_) * 40.));
    // Soot-dark water has run over it from the roof, and rust has bled out of the joints.
    hard *= mix(1., .45, smoothstep(.45, .75, noise2(vec2(uv.x * 7., up * .5 + number)) * smoothstep(.3, 3., up)));
    hard = mix(hard, vec3(.075, .046, .026), .45 * smoothstep(.10, .0, wedge) * smoothstep(.45, .7, cloud(o * 3.1 + 17.)));
    color = mix(color, hard * mix(1., min(dot(color, vec3(7.)), 1.6), .6), arch * .8);
    color *= 1. - .7 * cut;
    rough = mix(rough + .10 * arch, .8, cut);
    slope += arch * smoothstep(.04, .0, wedge) * .10 * vec2(0., sign(fract(part) - .5) * (hash21(stone_) - .4));

    // Grain and hairlines that only a face close to the wall sees.
    slope += (f.xy - .5) * 1.25 * close * mix(1.2, .8, polish);
    rough += (f.z - .5) * .16 * mix(.4, 1., close);
    color *= 1. + (f.z - .5) * .35 * close;

    // A breath of milk in the polish: calcite that the water leaves.
    float lime = smoothstep(.52, .78, cloud(vec2(o.x * .9, o.y * .35) + 71.)) * smoothstep(.5, 3.2, up) * (1. - level);
    color = mix(color, vec3(.21, .215, .20), lime * .35 * (.6 + .6 * f.z));
    rough += lime * .14;

    // Wet slate is nearly black. What one sees of it is what it mirrors, so the light keeps to the edges and the ripples.
    float shade = dot(color, vec3(.3, .6, .1));
    color = mix(vec3(shade), color, 1.15) * mix(vec3(.84, .94, .84), vec3(1.02, 1.04, .97), smoothstep(.03, .16, shade));
    rough = mix(rough, rough * .72, polish);

    // Water. It stands in the hollows of the floor, hangs in beads on the walls, and runs down in threads.
    float stand = level * soak.x * smoothstep(3.5, -2.5, high - mix(13., 27., smoothstep(.30, .66, cloud(o * .42 + 3.))));
    float rill = level * soak.x * smoothstep(.62, .40, abs(uv.y - 1.1 * (cloud(vec2(uv.x * .35, 5.)) - .5)) + .5 * (cloud(o * 2.3 + 81.) - .5) + .010 * (high - 12.));
    stand = max(stand, rill);
    float thread = smoothstep(.70, .80, noise2(vec2(uv.x * 9. + (cloud(vec2(o.x * 2., up * 1.3)) - .5) * 2.4, up * .22 + 9.))) * (1. - level) * smoothstep(.1, .8, up) * soak.y;
    float skin = clamp(max(thread, soak.y * smoothstep(.42, .66, cloud(o * .7 + 23.)) * .75), 0., 1.) * (1. - level * .5);
    vec2 bead = vec2(0.);
    float drops = 0.;
    if (close > .02) {
        float share = (.01 + .40 * smoothstep(.45, .7, cloud(o * 1.3 + 57.))) * soak.y * (1. - thread) * (1. - stand);
        vec3 one = beads(uv * 46., share, 1.), two = beads(uv * 105. + 7.7, share * 1.2, 9.);
        drops = clamp(one.z + two.z, 0., 1.) * close;
        bead = (one.xy + two.xy * (1. - one.z)) * close;
    }
    color *= 1. - .55 * max(max(skin, stand), drops * .12);
    rough = mix(rough, .10, max(skin * .8, stand));
    slope *= 1. - .55 * skin;
    slope = mix(slope, (vec2(noise2(uv * vec2(5., 2.4) + i.time * .13), noise2(uv * vec2(4.2, 6.) - i.time * .11)) - .5) * vec2(.055, .030), stand);

    // Old slime has dried where nothing rubs it away: a dark varnish with a torn rim and the colours of oil on it.
    float place = smoothstep(.15, .9, i.color.b) + .55 * smoothstep(.55, .8, cloud(vec2(o.x * .45, o.y * 1.1) + 90.));
    float edge = cloud(vec2(o.x * 1.1, o.y * 3.4) + 130.) + .10 * (cavity - 1.) + .05 * f.z;
    // How deep it lies: nothing at the rim, and thick in the middle, where it bulges and hides the stone.
    float fresh = trail.w * smoothstep(9., 1.5, distance(p, trail.xyz)), deep = soak.z * place * .75 + fresh * .7 - edge * .8;
    float slime = smoothstep(-.03, .10, deep), body = smoothstep(.02, .34, deep), rim = 1. - max(dot(n, i.view), 0.);
    // It has run down and wrinkled as it dried.
    vec2 fold = vec2(noise2(vec2(uv.x * 26. + 2. * cloud(o * 3.), up * 5.)), noise2(vec2(uv.x * 9. + 40., up * 17.))) - .5;
    vec3 oil = film(.5 + rim * 1.5 + 2.2 * cloud(o * vec2(1.4, 4.) + 7.) + .3 * f.z), tar = mix(vec3(.030, .032, .017), vec3(.006, .008, .005), body) * (.6 + .8 * cloud(o * vec2(3., 11.)));
    color = mix(color, color * mix(vec3(.62, .60, .42), vec3(.10), body) + tar * body + mix(vec3(dot(oil, vec3(.33))), oil, .3) * vec3(.012, .014, .010) * rim * body, slime);
    rough = mix(rough, mix(mix(.34, .15, body) + .14 * f.z, .06, fresh), slime);
    slope = mix(slope, slope * mix(.8, .15, body) + fold * vec2(.55, .35) * body, slime);

    // It has a light of its own, so weak that only the dark shows it. It wakes when the one that left it is near.
    float wake = trail.w * smoothstep(26., 4., distance(p, trail.xyz));
    vec3 glow = vec3(.10, .42, .13) * slime * (.25 + .75 * body) * smoothstep(.35, .75, cloud(o * vec2(5., 9.) + vec2(0., i.time * .05))) * (.010 + wake * (.09 + .05 * sin(i.time * 2.1 + o.x * 1.7)));
    if (dots.w > 0. && uv.y > 0. && distance(p, dots.xyz) < 6.) {
        // Something has copied the writing of the Old Ones with its own slime, and did not understand it: too many groups, over each other, up the wall and round the
        // corner of the roof. Its middle is 82 m down the path and a metre and a half over the floor, which is 3.27 m around.
        vec2 at = vec2(uv.x - 82., uv.y - 3.27);
        if (abs(at.x) < 2. && at.y > -1.4 && at.y < 3.) {
            // Written twice, the second time across the first and only over a part of it.
            vec4 best = writing(at, vec2(.31, .29), 3., vec3(1.30, .78, 2.05)), more = writing(at + vec2(.14, .10), vec2(.31, .29), 41., vec3(.80, .45, 1.10));
            if (more.x > best.x) best = more;
            float thick_ = best.x, mark = smoothstep(.02, .16, thick_), skin_ = cloud(uv * 31.);
            // Black, and only where the light strikes it flat there is colour in it, as in oil.
            vec3 bent = normalize(n - t * best.y - v * best.z);
            float flat_ = pow(1. - clamp(dot(bent, i.view), 0., 1.), 1.6);
            color = mix(color, vec3(.0035, .0045, .004) + film(.35 + 1.4 * flat_ + .5 * skin_) * vec3(.030, .040, .036) * flat_, mark);
            rough = mix(rough, .09 + .10 * skin_, mark);
            slope = mix(slope, best.yz + (vec2(noise2(uv * 47.), noise2(uv * 47. + 9.)) - .5) * .15, mark);
            drops *= 1. - mark;
            // Around it the wall is wet with it.
            color *= 1. - .35 * smoothstep(.0, .02, best.w) * (1. - mark);
            glow += vec3(.10, .42, .13) * mark * (.003 + .010 * flat_ * (.5 + .5 * sin(i.time * 1.3 + at.x * 2.7 + at.y * 1.9)) + wake * .04 * (.3 + flat_));
        }
    }

    // Beads lie on top of everything, and each has its own highlight.
    // A drop is a lens: its lower side is bright, its upper side dark.
    color *= 1. + drops * clamp(bead.y * sign(uv.y) * -.9 + .25, -.4, 1.4);
    slope = mix(slope, -bead * .9, drops);
    rough = mix(rough, .05, drops);

    s.baseColor = color;
    s.emissive = glow;
    s.normal = normalize(n - t * slope.x - v * slope.y);
    s.roughness = clamp(rough, .05, 1.);
    s.metallic = 0.;
    s.specular = mix(.75, 1., max(max(skin, stand), max(slime, drops)));
    s.occlusion = clamp(cavity, .3, 1.) * i.color.a;
    s.alpha = 1.;
}
