// The sky at seventy degrees south, the same light as Firmament.cs with clouds, the sun's disc, and what ice in the air does to it: a ring at 22
// degrees with two mock suns on it, and a pillar. glow.w is how much ice there is, zenith.w the clouds, horizon.w how open the sky is, below.w
// how much of a roof of slate cloud hangs over everything. It ends far out toward the sun.
float bank(vec2 p) {
    vec4 warp = texture(vapour, p * .31); vec2 q = p + (warp.ba - .5) * .34;
    return texture(vapour, q * .17).r * .60 + texture(vapour, q * .62 + windborne.xz * 4e-5).g * .30 + texture(vapour, q * 2.3 + windborne.xz * 1e-4).b * .14;
}
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 d = normalize(i.position - cameraPosition()), sun = sunward.xyz; float h = max(d.y, 0.), near = max(dot(d, sun), 0.), open = horizon.w, cloud = zenith.w;
    vec3 c = mix(horizon.rgb, zenith.rgb, 1. - exp(-4.2 * h));
    c += glow.rgb * (.34 * pow(near, 7.) * exp(-4.2 * h) + .42 * pow(near, 60.) + 1.8 * pow(near, 700.));
    // The shadow of the earth and the rosy belt above it stand opposite a low sun.
    vec2 round_ = normalize(d.xz + 1e-5), to = normalize(sun.xz + 1e-5); float across = dot(round_, to), low = 1. - smoothstep(.06, .30, sun.y);
    c += vec3(.16, .055, .06) * low * open * smoothstep(.1, -.9, across) * exp(-pow((h - .10) * 11., 2.)); c *= 1. - .25 * low * open * smoothstep(.1, -.9, across) * exp(-h * 22.);
    float seen = smoothstep(-.02, .05, d.y);
    // Under the horizon lies the land that nobody draws. It begins in the colour of the air before it, and only farther down one sees snow, with the long
    // shades of its waves. So there is no edge where the two meet, also not from a plane that looks down on the horizon.
    float down = max(-d.y, 0.); vec2 plain = d.xz / (down + .03); float wave = texture(vapour, plain * vec2(.021, .047)).r * .6 + texture(vapour, plain * vec2(.11, .19) + .3).g * .4;
    vec3 land = mix(c, below.rgb * (.90 + .30 * (wave - .5)), 1. - exp(-11. * down));
    if (d.y > -.02) {
        // High ice cloud, combed by the wind (a clear sky would only keep its thickest bits, as short white dashes), and torn banks below it that the sun lights from behind.
        vec2 plane = d.xz / (h + .13); vec2 along = vec2(dot(plane, breeze.xy), dot(plane, vec2(-breeze.y, breeze.x)));
        float veil = texture(vapour, along * vec2(.035, .19) + windborne.xz * 1.5e-5).r * .7 + texture(vapour, along * vec2(.12, .74) + .4).b * .5; veil = smoothstep(.62 - .25 * cloud, 1.02, veil) * smoothstep(.02, .25, h) * smoothstep(.04, .22, cloud);
        vec3 lit = sunshine.rgb * .16 + glow.rgb * 1.3 * pow(near, 8.) + horizon.rgb * .5; c = mix(c, lit, veil * .65 * open * seen);
        float cover = 1. - (.12 + .62 * cloud), dense = smoothstep(cover - .04, cover + .22, bank(along * vec2(.5, .8) + 1.7)), ahead = smoothstep(cover - .04, cover + .22, bank((along + vec2(dot(to, breeze.xy), dot(to, vec2(-breeze.y, breeze.x))) * .16) * vec2(.5, .8) + 1.7));
        float face = clamp(.5 + 1.6 * (dense - ahead), 0., 1.); vec3 grey = mix(horizon.rgb, zenith.rgb, .5); vec3 body = mix(grey * .62, sunshine.rgb * .27 + horizon.rgb * .55, face * open) + glow.rgb * pow(near, 10.) * 2.2 * dense * exp(-2.6 * dense);
        body = mix(grey * mix(.80, 1.12, face), body, open); c = mix(c, body, dense * seen * smoothstep(.02, .14, h) * smoothstep(.03, .2, cloud) * .92);
        float hide = 1. - dense * smoothstep(.03, .2, cloud);
        // Ice in the air.
        float angle = acos(clamp(dot(d, sun), -1., 1.)) * 57.2958, ice = glow.w * open;
        float ring = smoothstep(21.2, 22.2, angle) * exp(-max(angle - 22.2, 0.) * .32); vec3 hue = mix(vec3(1.15, .72, .45), vec3(.82, .95, 1.1), smoothstep(21.3, 23.6, angle));
        float level = (asin(clamp(d.y, -1., 1.)) - asin(clamp(sun.y, -1., 1.))) * 57.2958; float dogs = .24 * exp(-pow(level / (1.4 + .16 * max(angle - 22., 0.)), 2.)) * smoothstep(19.8, 23.6, angle) * exp(-max(angle - 23., 0.) * .28) + .035 * exp(-pow(level / .9, 2.)) * smoothstep(19.5, 25., angle) * exp(-(angle - 22.) * .06);
        float turn = across < .5 ? 9. : acos(clamp(across, -1., 1.)) * 57.2958, pillar = exp(-pow(turn / .55, 2.)) * exp(-abs(level) * .16);
        c += (sunshine.rgb * .5 + glow.rgb * .5) * hue * (ring * .10 + dogs * 2.4) * ice * hide * seen; c += glow.rgb * pillar * .8 * ice * hide;
        // The roof, seen from below: it runs to the horizon behind one's back, and before the sun it breaks off in rags that the sun lights from under.
        if (below.w > .001) {
            vec2 deck = d.xz / max(h, .006); vec2 lay = vec2(dot(deck, to), dot(deck, vec2(-to.y, to.x))); float calm = smoothstep(.02, .16, h);
            float big = bank(lay * vec2(.22, .10) + 3.1), rib = bank(lay * vec2(1.1, .28) + 7.7), toward = bank(lay * vec2(1.1, .28) + 7.7 + vec2(.22, 0.));
            float rim = 6.6 + 4. * (big - .45) + 3. * (rib - .45), in_ = rim - lay.x, roof = smoothstep(-.35, .9, in_) * below.w; float bulge = clamp(.5 + 2.4 * (rib - toward), 0., 1.);
            vec3 slate = zenith.rgb * mix(1., mix(.36 + .60 * (big - .35) + .10 * (rib - .5), .55 + .5 * big + .75 * (rib - .5) + .35 * bulge, open), calm); slate = mix(horizon.rgb * mix(.80, .55, open), slate, 1. - exp(-9. * h));
            slate += glow.rgb * (.30 * exp(-max(in_, 0.) * .42) * mix(.6, bulge * 1.5, calm) + .035 * exp(-max(in_, 0.) * .10)) * (.25 + .75 * pow(near, 3.));
            c = mix(c, slate, roof); hide *= 1. - roof;
        }
        // The disc.
        float px = length(fwidth(d)) * 28.; c += sunshine.rgb * 26. * smoothstep(.27 + px, .27 - px, angle) * hide * hide * seen;
    }
    // Stars, when the sun has gone. Low over the land the air hides them.
    if (starlit.x > 0. && d.y > .01) {
        vec3 a = abs(d); vec2 at = a.y > max(a.x, a.z) ? d.xz / a.y : a.x > a.z ? d.yz / a.x + 7. : d.xy / a.z + 13.; float wide = max(length(fwidth(d)) * .55, 5e-4);
        for (int k = 0; k < 2; k++) {
            float grid = k == 0 ? 19. : 52.; vec2 q = at * grid + float(k) * 31., cell = floor(q); vec3 r = fract(sin(vec3(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)), dot(cell, vec2(419.2, 371.9)))) * 43758.5453);
            float off = length(fract(q) - .2 - .6 * r.xy) / grid, much = pow(r.z, k == 0 ? 46. : 34.) * smoothstep(.22, .72, noise2(at * 2.3 + 11.) * .6 + noise2(at * 6.1) * .4), beat = 1. + .3 * sin(i.time * (2. + 5. * r.x) + r.y * 40.);
            c += mix(vec3(.75, .86, 1.), vec3(1., .86, .68), r.x * r.x) * much * beat * starlit.x * (k == 0 ? 1.9 : .9) * exp(-off * off / (wide * wide)) * smoothstep(.02, .30, d.y) * seen;
        }
    }
    u.color = mix(land, c, seen); u.alpha = 1.;
}
