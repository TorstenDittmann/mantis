// The sky and the sea of the storm. Both are one light: the sea mirrors the sky that this file draws, a bolt inside a
// cloud shows on the water, and both fade into the same haze, so there is no line where they meet.
//
// Globals. dawn.rgb is the pale gap under the clouds in the direction of dawn.w, a compass angle. mood is how dark the
// clouds are, how thick the air is, how hard it rains and how strong the wind blows. bolt and bolt2 are lights inside
// the clouds: a place and a brightness. search is the searchlight of the ship and searchway where it points, with the cosine of
// its cone. fire is the burning tanker. flood is how bright the lamps on deck are.

vec3 horizonWay() { return vec3(cos(dawn.w), 0., sin(dawn.w)); }

// A blaze behind the rain colors the air around it.
vec3 fireLight(vec3 d) {
    if (fire.w <= 0.) return vec3(0.);
    vec3 to = fire.xyz - cameraPosition();
    float far = length(to), near = clamp(dot(normalize(d), to / far), 0., 1.);
    return vec3(1., .36, .085) * fire.w * (.020 * pow(near, 5.) + .085 * pow(near, 60.) + .11 * pow(near, 700.)) / (1. + far * .0011);
}

// Light along the horizon, without clouds. Haze has this color.
vec3 hazeLight(vec3 d) {
    float ahead = dot(normalize(d.xz + 1e-4), horizonWay().xz);
    float wide = smoothstep(.35, 1., ahead);
    vec3 dull = mix(vec3(.060, .078, .084), vec3(.020, .027, .031), mood.x);
    return dull * (.75 + .35 * ahead) + dawn.rgb * (.13 * wide + .20 * pow(max(ahead, 0.), 24.)) + fireLight(d);
}

// What the clouds and the rain do to the light of a strike.
vec3 strikeLight(vec3 d, float inside) {
    vec3 c = vec3(0.);
    for (int b = 0; b < 2; b++) {
        vec4 s = b == 0 ? bolt : bolt2;
        if (s.w <= 0.) continue;
        vec3 to = s.xyz - cameraPosition();
        float near = max(0., dot(d, normalize(to)));
        c += s.w * vec3(.60, .72, 1.) * (.055 * pow(near, 7.) + .10 * pow(near, 40.) + .55 * pow(near, 60.) * inside + .006);
    }
    return c;
}

// A cheap sky for reflections: no clouds, but the same light.
vec3 mirrorSky(vec3 d, float rough) {
    float up = max(d.y, 0.);
    vec3 roof = mix(vec3(.075, .094, .100), vec3(.0165, .0215, .0240), mood.x);
    float ahead = dot(normalize(d.xz + 1e-4), horizonWay().xz);
    // Small waves smear the gap over many directions.
    float high = .030 + .05 * max(ahead, 0.), smeared = high + rough;
    float gap = exp(-pow(up / smeared, 1.3)) * high / smeared * smoothstep(.3, 1., ahead);
    vec3 c = mix(hazeLight(d), roof, smoothstep(.0, .22, up));
    c += dawn.rgb * gap * 1.3;
    return c + strikeLight(d, .4) * (1. - .5 * up);
}

#ifdef MATERIAL_SKY
// How much cloud there is at a place, 0 to 1. The floor of the clouds hangs down in bags.
float cloudAt(vec3 p, float t) {
    vec3 q = vec3(p.x, p.y * 1.6, p.z);
    float broad = texture(billows, q.xzy * .000135 + vec3(.013, .004, .0) * t * .05).a;
    vec4 n = texture(billows, q.xzy * .00040 + vec3(.05, .012, .008) * t * .08);
    vec4 m = texture(billows, q.xzy * .0017 + vec3(.09, .02, .03) * t * .08);
    float shape = n.r * .74 + n.g * .22 + m.r * .26 + (m.b - .5) * .16;
    float h = clamp((p.y - 420.) / 900., 0., 1.);
    float cover = mix(.36, .20, mood.x) - .26 * (broad - .5) + (h < .28 ? (.28 - h) * 1.55 : 0.);
    return clamp((shape - cover - .24) * 2.9, 0., 1.);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 d = normalize(i.position - cameraPosition());
    float t = i.time;
    vec3 haze = hazeLight(d);
    vec3 way = horizonWay();
    float ahead = dot(normalize(d.xz + 1e-4), way.xz);
    float up = max(d.y, 0.);
    // Clear air far away under the clouds.
    vec3 behind = haze + dawn.rgb * exp(-pow(up / .085, 1.4)) * smoothstep(-.1, 1., ahead) * 2.6;
    behind = mix(behind, dawn.rgb * .05 + haze, smoothstep(.02, .3, up) * .5);
    vec3 c = behind;
    if (d.y > -.02) {
        // The clouds bend down with the earth, so their floor meets the horizon.
        float rise = max(d.y, 0.) + .022;
        float near = 420. / rise, far = 1320. / rise;
        const int STEPS = 22;
        float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + t * 7.31);
        float left = 1.;
        vec3 sum = vec3(0.);
        float step = (far - near) / float(STEPS);
        for (int n = 0; n < STEPS && left > .03; n++) {
            float at = near + (float(n) + jitter) * step;
            vec3 p = vec3(d.x * at + cameraPosition().x * .6, 420. + (at - near) / (far - near) * 900., d.z * at + cameraPosition().z * .6);
            float dense = cloudAt(p, t);
            if (dense <= .001) continue;
            float open = exp(-dense * .0085 * min(step, 160.) * 2.2);
            // Light from the gap comes in low and catches the bags from the side. From above there is little.
            float toGap = cloudAt(p + vec3(way.x * 90., -40., way.z * 90.), t);
            float side = exp(-toGap * 3.4);
            float h = clamp((p.y - 420.) / 900., 0., 1.);
            vec3 lit = mix(vec3(.050, .063, .069), vec3(.0085, .0112, .0128), mood.x) * (.55 + 1.6 * h);
            lit += dawn.rgb * side * (.30 * smoothstep(-.2, 1., ahead) + .03) * (1.25 - h) * (.10 + .9 * smoothstep(900., 11000., at));
            float flash = 0.;
            for (int b = 0; b < 2; b++) {
                vec4 s = b == 0 ? bolt : bolt2;
                if (s.w <= 0.) continue;
                float r = length((p - s.xyz) * vec3(1., 1.5, 1.));
                flash += s.w * (1.7 * exp(-r / 210.) + .22 * exp(-r / 800.));
            }
            // An eye closes a little in the light of a close one, so its clouds keep their shape.
            lit += vec3(.60, .72, 1.) * flash / (1. + 2.4 * flash) * (.10 + .90 * exp(-dense * 2.2)) * (.45 + 1.1 * h);
            if (fire.w > 0.) lit += vec3(1., .36, .085) * fire.w * .075 * exp(-length((p - fire.xyz) * vec3(1., .7, 1.)) / 420.) * (1.2 - h);
            float fogged = 1. - exp(-at * .00011 * (1. + mood.y));
            lit = mix(lit, behind, fogged * .85);
            sum += left * (1. - open) * lit;
            left *= open;
        }
        c = sum + left * behind;
    }
    // Curtains of rain hang from the clouds into the bright gap.
    float turn = atan(d.z, d.x);
    float curtain = noise2(vec2(turn * 9. + t * .01, up * 2.)) * .6 + noise2(vec2(turn * 31. + up * 5. - t * .02, up * 3.)) * .4;
    float fall = smoothstep(.36, .75, curtain) * smoothstep(.26, .02, up);
    c = mix(c, haze * .85, fall * .72 * clamp(mood.z, 0., 1.));
    // Low haze over the sea.
    c = mix(c, haze, exp(-up * mix(38., 15., mood.y)) * .9);
    c += strikeLight(d, 0.) * .5;
    if (d.y < 0.) c = mix(c, haze * .6, clamp(-d.y * 6., 0., 1.));
    u.color = c;
    u.alpha = 1.;
}
#endif

#ifdef MATERIAL_SEA
vec2 turned(vec2 p, float a) { float s = sin(a), c = cos(a); return vec2(c * p.x + s * p.y, c * p.y - s * p.x); }

// How white the water is that the ship has thrown aside, from Swash.cs.
float thrownAt(vec2 at, vec4 field) {
    ivec2 size = textureSize(swash, 0);
    vec2 cell = (at - field.xy) * field.z - .5;
    float rim = min(min(cell.x, cell.y), min(float(size.x) - 1. - cell.x, float(size.y) - 1. - cell.y));
    if (field.w <= 0. || rim < 1.) return 0.;
    ivec2 first = ivec2(floor(cell));
    vec2 f = fract(cell);
    f = f * f * (3. - 2. * f);
    float near = mix(texelFetch(swash, first, 0).b, texelFetch(swash, first + ivec2(1, 0), 0).b, f.x);
    float next = mix(texelFetch(swash, first + ivec2(0, 1), 0).b, texelFetch(swash, first + ivec2(1, 1), 0).b, f.x);
    return mix(near, next, f.y) * 1.2 * smoothstep(1., 14., rim);
}

void unlit(inout Unlit u, SurfaceInput i) {
    float broken = i.color.x, height = i.color.z;
    // The place this water comes back to. Foam and small waves ride on it.
    vec2 rest = i.position.xz - i.color.yw;
    float beat = i.time;
    if (hulltop.w > 0.) {
        // Water on deck goes along with the ship. It only sloshes to the side that is lower, and drains slowly aft.
        vec2 off = i.position.xz - hull.xy, aboard = vec2(dot(off, hull.zw), dot(off, vec2(-hull.w, hull.z)));
        float deck = hulltop.x + hulltop.y * aboard.x + hulltop.z * aboard.y + 3.2 * step(77., aboard.x);
        float beam = 16.2 * pow(max(1. - pow(clamp((aboard.x - 40.) / 62., 0., 1.), 2.2), 0.), .8);
        if (abs(aboard.y) < beam && abs(aboard.x) < 102. && i.position.y > deck - .5) {
            rest = aboard + 9. * hulltop.yz + vec2(.3 * i.time, 0.);
            beat *= .3;
        }
    }
    vec3 v = i.view;
    vec3 path = i.position - cameraPosition();
    float dist = length(path);
    vec3 n = normalize(i.normal);
    float grazing = max(dot(n, v), .03);
    float wide = dist * .0011;
    float calm = mix(1., sea.w, smoothstep(sea.y, sea.z, i.position.x)) * sea.x;

    // Small waves in two sizes. The wind blows along their first axis.
    const float WIND = 3.2;
    vec2 a = turned(rest, WIND) / 64., b = turned(rest, WIND + .55) / 17.3;
    vec4 ra = texture(chop, vec3(a, beat / 16.));
    vec4 rb = texture(chop, vec3(b, beat / 8.32));
    vec4 rc = texture(chop, vec3(turned(rest, WIND - .4) / 171., beat / 26.));
    float pixel = wide / sqrt(grazing);
    float ka = 1. - smoothstep(.15, 1.2, pixel), kb = 1. - smoothstep(.05, .36, pixel), kc = 1. - smoothstep(.5, 4., pixel);
    vec2 slope = turned((ra.xy - .5) * 2.4, -WIND) * ka * 1.0 + turned((rb.xy - .5) * 2.4, -WIND - .55) * kb * .62
        + turned((rc.xy - .5) * 2.4, -WIND + .4) * kc * .85;
    slope *= mix(.3, 1., calm);
    vec3 fine = normalize(n + vec3(-slope.x, 0., -slope.y) * n.y);
    // Only slopes that face the eye are in view.
    float faces = dot(fine, v);
    fine = normalize(fine + v * (.5 * (sqrt(faces * faces + .05) - faces)));
    // Slopes too small to see make the mirror rough.
    float rough = clamp(.10 + .22 * (1. - ka) + .12 * (1. - kb) + .08 * (1. - kc), 0., .5);

    // Foam
    float crest = smoothstep(.0, .9, broken);
    float small = max(ra.a * ka * ka, max(rc.a * kc * kc, rb.a * kb * kb * .5));
    vec2 stream = turned(rest, WIND);
    // The wind draws foam out along its way, and slow eddies bend the lines.
    vec4 fc = texture(foam, stream / vec2(520., 210.)), fe = texture(foam, stream.yx / vec2(910., 1270.) + .13);
    stream += (vec2(fc.b, fe.a) - .5) * vec2(90., 46.) + (vec2(fe.b, fc.a) - .5) * vec2(30., 26.);
    vec4 fa = texture(foam, stream / vec2(118., 52.)), fb = texture(foam, turned(rest, WIND + .3) / vec2(31., 17.) + .37);
    vec4 fd = texture(foam, turned(rest, .7) / 5.3);
    float patches = fc.a;
    // The ship leaves torn edges and strands, not a clean band. What is fresh covers the water, and what is old lies on it in lace.
    float thrown = thrownAt(i.position.xz + (vec2(fa.a, fb.a) - .5) * 13. + (vec2(fd.a, fa.g) - .5) * 3., i.data);
    float fresh = smoothstep(.55, .95, thrown + (fb.a - .5) * .35);
    // Old foam lies on the water in lace and long lines. New foam covers it.
    float lines = texture(foam, stream / vec2(620., 150.) + .21).b;
    float storm = smoothstep(.2, .8, calm);
    float old = storm * (.06 + .40 * smoothstep(.25, .85, patches) * lines + .26 * smoothstep(.6, 1., lines) * smoothstep(.3, .7, fe.a));
    float cover = clamp(old + 1.3 * crest + thrown * (.60 + 1.1 * fresh) * (.60 + .9 * fa.a) + .5 * small * storm * smoothstep(.1, .7, patches + crest), 0., 1.3);
    float lace = fa.r * .5 + fb.r * .5;
    lace = mix(lace, lace * .7 + .3 * fd.r, 1. - smoothstep(.02, .2, pixel));
    float white = smoothstep(1. - cover - .22, 1. - cover + .26, lace);
    float thick = smoothstep(.5, 1.15, cover);
    white *= .34 + .66 * max(thick, white * white * .6);
    white = clamp(max(white, smoothstep(.9, 1.25, cover) * (.82 + .18 * fd.g)), 0., 1.);
    // Close to the eye foam is made of threads and bubbles, and water shows between them.
    float close = 1. - smoothstep(5., 26., dist);
    if (close > 0.) {
        float threads = texture(foam, turned(rest, 1.9) / 2.1 + .02 * slope).r * .55 + texture(foam, turned(rest, .3) / .62).g * .45;
        white *= 1. - close * .85 * smoothstep(.68, .22, threads);
    }

    // Water
    vec3 r = reflect(-v, fine);
    // A mirror that looks down sees the next wave.
    float seen = smoothstep(-.16, .10, r.y);
    r = normalize(vec3(r.x, max(r.y, 0.) + .03, r.z));
    vec3 roof = mirrorSky(vec3(0., 1., 0.), .1), round = mix(roof, hazeLight(-v), .35);
    vec3 sky = mix(round * .45, mirrorSky(r, .05 + rough * .5), seen);
    float ndv = max(dot(fine, v), 0.);
    float mirror = .02 + .98 * pow(1. - ndv, 5.) / (1. + 5. * rough);
    vec3 way = horizonWay();
    vec3 deep = vec3(.05, .115, .125) * round;
    // Thin crests let the light of the gap through.
    float lift = clamp(height / 14. + .2, 0., 1.5);
    float through = pow(clamp(dot(normalize(-v + vec3(0., .25, 0.)), way) * .5 + .5, 0., 1.), 5.) * pow(clamp(.62 - .5 * dot(fine, way), 0., 1.), 2.);
    vec3 glow = vec3(.040, .150, .125) * dawn.rgb * (through * lift * lift * lift * .9 + .01 * lift);
    glow += vec3(.03, .085, .085) * round * lift;
    glow *= 1. + 2.2 * crest;
    // Bubbles under the surface around fresh foam.
    vec3 milk = vec3(.10, .27, .27) * (round * 1.5 + dawn.rgb * .10) * clamp(crest * 1.1 + thrown * 1.2 + small * .3 + .25 * old, 0., 1.) * (.4 + .6 * fa.a);
    vec3 water = mix(deep + glow + milk, sky, mirror);

    // Light on foam comes from the whole sky and, weakly, from the gap.
    vec3 bump = normalize(fine + vec3(fa.r - fb.r, 0., fd.g - .5) * .35);
    // Water that tumbles is full of hollows.
    float hollow = mix(1., .42 + .95 * (.30 * fa.r + .25 * fb.r + .45 * fd.r), clamp(thrown * 1.3, 0., 1.));
    vec3 onFoam = round * (1.35 + .5 * bump.y + 1.1 * fresh) + dawn.rgb * (.30 * max(dot(bump, normalize(way + vec3(0., .35, 0.))), 0.) + .06);
    for (int s = 0; s < 2; s++) {
        vec4 strike = s == 0 ? bolt : bolt2;
        if (strike.w <= 0.) continue;
        vec3 to = strike.xyz - i.position;
        float far = length(to);
        vec3 l = to / far;
        float power = strike.w * .55 / (1. + far * far * 2.5e-7);
        onFoam += power * vec3(.62, .74, 1.) * (.25 + .75 * max(dot(bump, l), 0.));
        vec3 half1 = normalize(l + v);
        float spread = max(rough * rough, .012);
        float e = max(dot(fine, half1), 0.);
        water += power * vec3(.62, .74, 1.) * (.05 + .16 * exp((e * e - 1.) / (spread * e * e + 1e-4)) / (spread * 12.));
    }
    // The searchlight, the blaze and the lamps on deck.
    for (int s = 0; s < 2; s++) {
        vec4 lamp = s == 0 ? search : fire;
        if (lamp.w <= 0.) continue;
        vec3 to = lamp.xyz - i.position;
        float far = length(to);
        vec3 l = to / far, tint = s == 0 ? vec3(1., .97, .90) : vec3(1., .31, .06);
        float power = s == 0 ? lamp.w * .62 * smoothstep(searchway.w, 1. - (1. - searchway.w) * .3, dot(-l, searchway.xyz)) / (1. + far * far * 2.0e-5) : lamp.w * 1.5 / (1. + far * far * 9e-5);
        if (power < .0004) continue;
        onFoam += power * tint * (.18 + .82 * max(dot(bump, l), 0.));
        float e = max(dot(fine, normalize(l + v)), 0.), spread = max(rough * rough, .012);
        water += power * tint * (.022 + .10 * exp((e * e - 1.) / (spread * e * e + 1e-4)) / (spread * 12.));
    }
    if (flood.x > 0.) {
        vec2 off = i.position.xz - hull.xy;
        float along = dot(off, hull.zw), beside = abs(dot(off, vec2(-hull.w, hull.z)));
        float near = length(vec2(max(abs(along + 5.) - 70., 0.), max(beside - 15., 0.)));
        float spill = flood.x * exp(-near / 17.);
        // They hang under the stacks, so the water that leans on the ship catches them and the rest lies in shade.
        vec3 inward = normalize(vec3(hull.w, .45, -hull.z) * vec3(sign(dot(off, vec2(-hull.w, hull.z))), 1., sign(dot(off, vec2(-hull.w, hull.z)))));
        onFoam += spill * vec3(1., .72, .42) * (.16 + .60 * max(dot(bump, inward), 0.)) * (.55 + .75 * fd.r * fa.a);
        water += spill * vec3(.05, .048, .034);
    }
    vec3 c = mix(water, vec3(.80, .85, .86) * onFoam * hollow, white);

    // Air
    float thickAir = dist * mix(.00016, .00074, mood.y);
    // Spray hangs over the troughs, less over the crests.
    float air = 1. - exp(-thickAir * (1. + .5 * exp(-max(i.position.y + 6., 0.) * .12)) - pow(thickAir * .8, 2.));
    c = mix(c, hazeLight(path) * mix(1., 1.15, crest) + strikeLight(normalize(path), 0.) * .4, air);
    u.color = c;
    u.alpha = 1.;
}
#endif
