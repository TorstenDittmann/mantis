// Limestone that an old sea left, and what water has made of it since. The vertex colour says what a place is: red for dripstone, green for a bed of
// bones and shells, blue for a fresh break, and nothing for the bare rock with the beasts that turned to stone in it.
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (noise2(p.xy + p.z * .7) + noise2(p.yz * 1.1 + p.x * .6 + 5.) + noise2(p.zx * .9 + p.y * .8 + 11.)) / 3.; }
vec2 two(vec2 p) { return vec2(hash21(p), hash21(p + 71.3)); }

// Shells, stems of sea lilies and splinters of bone in stone, as heights. Each cell holds one thing.
float fossils(vec2 p) {
    vec2 c = floor(p), f = p - c;
    float high = 0.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
        vec2 g = vec2(float(x), float(y)), r = two(c + g), d = g + r * .8 + .1 - f;
        float kind = hash21(c + g + 13.7), turn = r.x * 6.28 + r.y * 9.;
        d = mat2(cos(turn), -sin(turn), sin(turn), cos(turn)) * d;
        float h = 0.;
        if (kind < .30) { // The ring of a stem.
            float a = length(d) / (.13 + .10 * r.y);
            h = smoothstep(1., .85, a) * (.6 + .4 * smoothstep(.2, .35, a) * (.75 + .25 * cos(atan(d.y, d.x) * 22.)));
        } else if (kind < .62) { // A shell with ribs that run from its hinge.
            vec2 q = d / (.20 + .14 * r.y); q.y += .55;
            float fan = atan(q.x, q.y), a = length(q) / (1.15 - .35 * abs(fan));
            h = smoothstep(1., .8, a) * step(abs(fan), 1.35) * (.55 + .45 * abs(sin(fan * 13.))) * (.6 + .5 * a);
        } else if (kind < .72) { // A coiled one.
            float a = length(d) / (.24 + .14 * r.y), coil = fract(a * 3.1 - atan(d.y, d.x) / 6.2832);
            h = smoothstep(1., .9, a) * (.35 + .65 * sin(coil * 3.1416)) * (.85 + .15 * sin(atan(d.y, d.x) * 34.));
        } else if (kind < .9) { // A splinter.
            float a = length(vec2(max(abs(d.x) - .24, 0.), d.y)) / (.035 + .04 * r.y);
            h = sqrt(max(0., 1. - a * a)) * .8;
        }
        high = max(high, h);
    }
    return high;
}
// A bed of small bones and shells that lie over each other: the height, and a number for each.
vec2 bed(vec2 p) {
    vec2 best = vec2(-1., 0.);
    for (int layer = 0; layer < 2; layer++) {
        vec2 q = p * (layer == 0 ? 1. : 1.9) + float(layer) * 17.3, c = floor(q), f = q - c;
        for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
            vec2 g = vec2(float(x), float(y)), r = two(c + g + 3.1), d = g + r - f;
            float id = hash21(c + g + 29.), turn = id * 40., lift = .55 * hash21(c + g + 5.) - .5 * float(layer);
            d = mat2(cos(turn), -sin(turn), sin(turn), cos(turn)) * d;
            float h;
            // A third of all places holds nothing but earth.
            if (id < .34) h = -1.;
            else if (id < .78) { // A bone with two knobs.
                float reach = .28 + .42 * r.y, thick = .06 + .06 * r.x, end = smoothstep(.65, 1., abs(d.x) / reach);
                float a = length(vec2(max(abs(d.x) - reach, 0.), d.y)) / (thick * (1. + (.15 + .7 * r.x) * end * step(.45, id)));
                h = a < 1. ? lift + sqrt(1. - a * a) * .55 : -1.;
            } else { // A shell.
                float a = length(d * vec2(1., 1.25)) / (.20 + .24 * r.y);
                h = a < 1. ? lift + (1. - a * a) * .5 + .04 * sin(a * 40.) : -1.;
            }
            if (h > best.x) best = vec2(h, id);
        }
    }
    return best;
}
vec2 side(vec3 p, vec3 w) { return w.y > w.x && w.y > w.z ? p.xz : w.x > w.z ? vec2(p.z, p.y) : p.xy; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), w = abs(n);
    float away = distance(p, cameraPosition()), close = 1. - smoothstep(3., 9., away);
    float macro = cloud3(p * .35), fine = cloud3(p * 3.1 + 3.), edge = .5 * (fine - .5);
    float drip = smoothstep(.35, .65, i.color.r + edge), bones = smoothstep(.35, .6, i.color.g + edge * .8) * smoothstep(.45, .7, n.y), fresh = i.color.b;
    vec3 u = abs(n.y) > .8 ? vec3(1., 0., 0.) : normalize(cross(vec3(0., 1., 0.), n)), v = cross(n, u);

    // The bare rock: grey, bedded, and full of what lived in it.
    vec2 at = side(p, w);
    vec3 t = pow(w, vec3(6.)); t /= t.x + t.y + t.z; float sure = smoothstep(.45, .85, max(t.x, max(t.y, t.z)));
    vec4 a = texture(grit, p.zy / 1.7) * t.x + texture(grit, p.xz / 1.7) * t.y + texture(grit, p.xy / 1.7) * t.z, d = texture(gritdata, p.zy / 1.7) * t.x + texture(gritdata, p.xz / 1.7) * t.y + texture(gritdata, p.xy / 1.7) * t.z;
    float beds = noise2(vec2(p.y * 5.5 + macro * 2., macro * 3.));
    vec3 color = mix(vec3(.24, .235, .21), vec3(.42, .385, .31), smoothstep(.25, .8, macro * .6 + beds * .4)) * (.55 + 1.7 * a.a * a.a);
    float rough = .86, step_ = .004 + away * .0012;
    vec3 bump = vec3(0.);
    if (close > .01 && drip < .99 && bones < .99) {
        vec2 q = at * 9.;
        float k = sure * smoothstep(.42, .62, cloud3(p * .9 + 31.)), h = fossils(q), hx = fossils(q + vec2(step_ * 9., 0.)), hy = fossils(q + vec2(0., step_ * 9.));
        vec3 px = w.y > w.x && w.y > w.z ? vec3(1., 0., 0.) : w.x > w.z ? vec3(0., 0., 1.) : vec3(1., 0., 0.), py = w.y > w.x && w.y > w.z ? vec3(0., 0., 1.) : vec3(0., 1., 0.);
        bump -= (px * (hx - h) + py * (hy - h)) / step_ * .016 * k * close;
        color = mix(color, vec3(.56, .50, .39) * (.7 + .5 * h), k * close * smoothstep(.05, .4, h) * .75);
    }
    bump += (u * (d.x * 2. - 1.) + v * (d.y * 2. - 1.)) * .55;

    // Dripstone: water has run down it for longer than there are men. It is white where it still runs, and rust and honey where it does not.
    if (drip > .01) {
        float around = dot(p.xz, vec2(.77, .64)) + .5 * dot(p.xz, vec2(-.64, .77)), turnY = p.y * .55;
        vec2 run = vec2(around * 9. + macro * 3., turnY);
        float flute = noise2(run), thin = noise2(run * vec2(3.7, 1.6) + 9.), ripple = sin((p.y + .04 * noise2(run * 2.)) * 95.) * .5 + .5;
        float level = smoothstep(.35, .8, n.y), hangs = smoothstep(.55, .9, w.y);
        // Where a roof or a floor lies level nothing can run, and it grows in warts and pools.
        flute = mix(flute, cloud(p.xz * 2.6 + 3.), hangs); thin = mix(thin, noise2(p.xz * 13. + 9.), hangs);
        vec3 white = vec3(.80, .75, .64), honey = vec3(.60, .47, .29), rust = vec3(.36, .22, .12);
        float stain = smoothstep(.40, 1.05, mix(noise2(run * vec2(1.7, .5) + 40.), cloud(p.xz * .8 + 40.), hangs) * .55 + thin * .2 + macro * .45);
        vec3 c = mix(white, honey, stain * .75); c = mix(c, rust, smoothstep(.72, .95, stain + .3 * thin) * .6); c *= .72 + .4 * flute; c = mix(c, c * vec3(.62, .60, .56), smoothstep(.5, .8, cloud3(p * .8 + 20.)) * .7);
        vec3 b = (u * ((noise2(run + vec2(.09, 0.)) - flute) * 6. + (noise2(run * vec2(3.7, 1.6) + 9. + vec2(.2, 0.)) - thin) * 1.6 * close)) * (1. - hangs);
        if (hangs > .01) { float cup = cloud(p.xz * 6.); b += vec3(cloud(p.xz * 6. + vec2(.1, 0.)) - cup, 0., cloud(p.xz * 6. + vec2(0., .1)) - cup) * 9. * hangs * sign(n.y); }
        b += v * cos((p.y + .04 * noise2(run * 2.)) * 95.) * .16 * close * (.4 + level);
        float wet = smoothstep(.35, .7, cloud3(p * vec3(1.1, .25, 1.1) + 50.) + .15);
        // Close by one sees the crystals of it, and the dirt of one bad summer in ten thousand.
        float crystal = noise2(vec2(around, p.y) * 170. + 3.), line_ = smoothstep(.62, .8, noise2(vec2(around * 2.5, p.y * 31. + 2. * flute)));
        c *= 1. - .22 * line_ * close; c *= 1. + .35 * (crystal - .5) * close; b += (u * (noise2(vec2(around, p.y) * 170. + vec2(3.4, 3.)) - crystal) + v * (noise2(vec2(around, p.y) * 170. + vec2(3., 3.4)) - crystal)) * .55 * close;
        color = mix(color, c * (1. - .18 * wet), drip); rough = mix(rough, mix(.62, .17 + .10 * thin, wet), drip); bump = mix(bump, b * .5, drip); s.specular = mix(.6, 1., drip * wet);
    }
    // A bed of bones and shells, brown as tea in the hollows and pale on top.
    if (bones > .01) {
        vec2 q = p.xz * 13.; vec2 h = bed(q);
        if (close > .01) { float e = step_ * 13., hx = bed(q + vec2(e, 0.)).x, hz = bed(q + vec2(0., e)).x; bump = mix(bump, -vec3(hx - h.x, 0., hz - h.x) / e * .75 * close, bones); }
        float deep = smoothstep(-.45, .95, h.x), earth = smoothstep(-.55, -.95, h.x);
        vec4 g = texture(grit, p.xz * 1.9);
        vec3 c = mix(vec3(.62, .54, .40), vec3(.38, .27, .15), hash21(vec2(h.y * 91., 3.))) * mix(.03, .95, deep * deep) * (.75 + .5 * noise2(q * 6.));
        // Between them lies what the rest has become: brown earth and lime.
        c = mix(c * .8, vec3(.17, .125, .08) * (.35 + 1.5 * g.a * g.a) * (.7 + .6 * cloud(p.xz * 2.3)), earth);
        color = mix(color, c, bones); rough = mix(rough, .62 - .2 * hash21(vec2(h.y * 17., 1.)), bones); s.occlusion *= mix(1., mix(.5, 1., max(deep, earth)), bones);
    }
    color = mix(color, vec3(.62, .60, .55) * (.7 + .5 * fine), smoothstep(.3, .7, fresh));
    // Eyes get used to a lamp that shines on something close.
    s.baseColor = color * mix(.42, 1., smoothstep(.6, 4.5, away)) * mix(.42, .27, drip) * i.instance.rgb;
    s.normal = normalize(n + bump);
    s.roughness = clamp(rough, .08, 1.);
    s.metallic = 0.;
    s.alpha = 1.;
}
