// The snow of the whole game. Put the line "//+ ../sky/snow.lib.glsl" at the top of a surface function and call
//     snow(s, i, amount, hard);
// amount: how much of it lies here, 0 to 1. It gathers in hollows and thins out to grains at its edge. Use snowLies(normal) times what the place
//         wants, so that it stays on what looks up. hard: 0 is fresh and soft, 1 is packed by wind or boots.
// The material needs the factors of Snow.cs, or at least Scatter (.10, .13, .17) with ScatterDepth .012, or shaded snow looks like plaster.
// Read these anywhere (globals): sunward xyz the way to the sun, w how open the sky is. sunshine rgb. skylight rgb, w frost from 0 to 1.
//     windborne xz metres that the wind has gone, y drift, w falling snow. breeze xy its direction on X and Z, z metres a second, w the gust now.
//     crust: slope of wind-cut snow in RG, height in B, loose noise in A. tread: tracks around the eye.
float snowLies(vec3 n) { return smoothstep(.35, .72, n.y); }

// Along the wind in x and across it in y.
vec2 snowWind(vec2 p) { return vec2(dot(p, breeze.xy), dot(p, vec2(-breeze.y, breeze.x))); }
vec2 snowBack(vec2 g) { return breeze.xy * g.x + vec2(-breeze.y, breeze.x) * g.y; }

// Depth of a track, what was pushed aside, blood, and how much of all this can be seen here.
vec4 snowTread(vec3 p) {
    vec2 off = abs(p.xz - treadat.zw) * treadat.x; float seen = 1. - smoothstep(.40, .48, max(off.x, off.y));
    if (seen <= 0.) return vec4(0.);
    return vec4(textureLod(tread, p.xz * treadat.x, 0.).rgb, seen);
}
// Whoever knows that no track is anywhere near sets this to 0 before the call, and saves the search for its walls and its shadow.
float snowTrodden = 1.;
float snowDent(vec2 p) { vec2 t = textureLod(tread, p * treadat.x, 0.).rg; return t.y * .035 - t.x * .13; }

void snow(inout Surface s, SurfaceInput i, float amount, float hard) {
    if (amount <= .003) return;
    vec3 p = i.position; float away = distance(p, cameraPosition()), near = 1. - smoothstep(4., 26., away), mid = 1. - smoothstep(25., 120., away);
    // Three sizes of what the wind cuts: long low waves, steps the size of a hand, and grains. Each fades before it gets smaller than a pixel.
    vec2 w = snowWind(p.xz); mat2 a = mat2(.052, 0., 0., .125), b = mat2(.29, 0., 0., .62);
    vec4 broad = texture(crust, a * w), steps = texture(crust, b * w + broad.b * .22), loose = texture(crust, p.xz * .021 + 3.7);
    vec2 slope = snowBack(a * (broad.rg - .5) * 64. * .30 * (1. - smoothstep(150., 900., away)) + b * (steps.rg - .5) * 64. * .030 * mid * mix(.45, 1.25, hard) * smoothstep(.25, .7, loose.a));
    vec4 fine = texture(crust, p.xz * 2.7); slope += (fine.rg - .5) * 64. * 2.7 * .0011 * near;
    // Grains as large as sugar, for whoever kneels down.
    float close = 1. - smoothstep(.8, 3.2, away); if (close > 0.) { vec4 loose_ = texture(crust, p.xz * .43 + 1.7); vec2 g = p.xz / .0032; vec2 c = floor(g), f = fract(g); f = f * f * (3. - 2. * f); vec2 q = vec2(hash21(c), hash21(c + 31.7)), r = vec2(hash21(c + vec2(1., 0.)), hash21(c + vec2(32.7, 31.7))), m = vec2(hash21(c + vec2(0., 1.)), hash21(c + vec2(31.7, 32.7))), o = vec2(hash21(c + 1.), hash21(c + 32.7)); slope += (mix(mix(q, r, f.x), mix(m, o, f.x), f.y) - .5) * mix(.42, .16, hard) * close * smoothstep(.25, .75, loose_.a) ; vec4 crumb = texture(crust, p.xz * 11.); slope += (crumb.rg - .5) * (.55 + .9 * loose_.a) * close; }
    float hollow = 1. - .6 * steps.b - .4 * broad.b;

    // Tracks. Their walls are steep, their floor is hard and blue, and the low sun does not reach into them.
    vec4 t = snowTread(p); float shade = 0.;
    if (t.w > 0. && snowTrodden > .002) {
        const float e = .005; float h = snowDent(p.xz);
        slope = mix(slope, slope * (1. - .8 * t.x), t.w) + vec2(snowDent(p.xz + vec2(e, 0.)) - snowDent(p.xz - vec2(e, 0.)), snowDent(p.xz + vec2(0., e)) - snowDent(p.xz - vec2(0., e))) / (2. * e) * t.w * .75;
        float flat_ = max(length(sunward.xz), .05); vec2 way = sunward.xz / flat_; float rise = max(sunward.y, .03) / flat_;
        for (int k = 1; k < 7; k++) { float l = .018 * float(k); shade = max(shade, smoothstep(.004, .022, snowDent(p.xz + way * l) - h - rise * l)); }
        shade *= t.w; t.xyz *= t.w;
    }
    slope = clamp(slope, -1.6, 1.6); vec3 n = normalize(i.normal - vec3(slope.x, 0., slope.y) * i.normal.y);

    // Fresh snow is white. Old, hard snow lets light deeper in and sends more of the blue back.
    float old = clamp(hard * .7 + .5 * (loose.a - .5) + .5 * t.x, 0., 1.);
    vec3 c = mix(vec3(.90, .915, .935), vec3(.785, .82, .86), old) * mix(.93, 1.03, mix(.32, fine.b, near));
    c *= mix(vec3(1.), vec3(.76, .84, .92), .8 * t.x); c = mix(c, c * vec3(.50, .58, .70), shade * sunward.w * .8);
    // Under a closed sky no sun shapes the snow. What stands up then catches a little more of the grey, and what lies low or turns from the wind gets less.
    float shut = (1. - sunward.w) * (1. - sunshine.w), rise_ = .55 * broad.b + .45 * steps.b, lee = dot(slope, breeze.xy); c *= mix(1., clamp(.52 + .80 * smoothstep(.25, .75, rise_) - .55 * lee, .38, 1.12), shut * .85);
    // Loose snow creeps over the hard crust in threads.
    float creep = windborne.y * smoothstep(.52, .8, texture(crust, vec2(w.x * .06 - dot(windborne.xz, breeze.xy) * .06, w.y * .34)).a) * mid; c = mix(c, vec3(.90, .92, .945), creep * .6); n = normalize(mix(n, i.normal, creep * .5));
    float rough = mix(.92, .58, hard * (1. - creep)), gleam = mix(.35, .8, hard);

    // Crystals: a few cells of each size look some way of their own, as smooth as glass. One flashes when it happens to mirror the sun.
    // Far off only larger ones can be seen. One size gives way to the next bit by bit, or rings of glitter would go along with the eye.
    if (away < 60.) {
        float far = log2(max(away, 1.) * .8), next = smoothstep(.25, .75, fract(far)); vec3 glance = normalize(sunward.xyz + i.view), plain = n;
        for (int k = 0; k < 2; k++) {
            float size = .0035 * exp2(floor(far) + float(k)), share = k == 0 ? 1. - next : next; vec2 cell = floor(p.xz / size); if (share <= 0. || hash21(cell) <= .965) continue;
            vec2 turn = vec2(hash21(cell + 17.3), hash21(cell + 41.9)) - .5; vec2 in_ = fract(p.xz / size) - .5; float grain = smoothstep(.5, .25, length(in_)) * (1. - creep) * (1. - shade) * (1. - smoothstep(25., 60., away)) * share;
            vec3 face = normalize(plain + vec3(turn.x, 0., turn.y) * 1.5); grain *= smoothstep(.90, .985, dot(face, glance)); n = normalize(mix(n, face, grain)); rough = mix(rough, .16, grain); gleam = mix(gleam, 1., grain);
        }
    }
    // Blood sinks in, darkest where most of it fell, and freezes to a dull gloss.
    // Men and beasts bleed red. An Old One bleeds dark green, and thick.
    // What is thin lets the snow shine through it, pink first and then red. Where it is thick it is nearly brown, and no grain of snow is seen in it.
    if (t.z > .004) {
        float ichor = smoothstep(.2, .8, textureLod(tread, p.xz * treadat.x, 0.).a), wick = clamp(t.z * mix(1., .62 + .76 * fine.a, near) * (.80 + .4 * loose.a), 0., 1.), deep = wick * wick * 8.5 + wick * .35;
        vec3 red = c * exp(-deep * vec3(.60, 1.30, 1.22)) + vec3(.040, .016, .011) * smoothstep(.45, .9, wick), green = c * exp(-deep * vec3(1.30, .92, 1.22)) + vec3(.009, .017, .011) * smoothstep(.45, .9, wick);
        c = mix(red, green, ichor); rough = mix(rough, mix(.74, .42, ichor), smoothstep(.4, .9, wick)); gleam = mix(gleam, .22, smoothstep(.3, .8, wick) * (1. - ichor));
    }

    // Where little lies, it lies in the hollows of what is below.
    float cover = amount >= .995 ? 1. : smoothstep(.42, .60, amount + (loose.a - .5) * .34 + (fine.a - .5) * .22 * near + (hollow - .5) * .2);
    s.baseColor = mix(s.baseColor, c, cover); s.normal = normalize(mix(s.normal, n, cover)); s.roughness = mix(s.roughness, rough, cover); s.metallic *= 1. - cover; s.specular = mix(s.specular, gleam, cover);
    s.occlusion = mix(s.occlusion, mix(1., .42, t.x) * mix(.86, 1., steps.b), cover); s.scatter *= cover * (1. - .8 * smoothstep(.1, .6, t.z)); s.emissive *= 1. - cover;
}
// Old snow that a storm has swept and polished: blue-grey and glazed, cut into low steps along the wind, with thin veils of new snow behind each. swept: 0 to 1.
void snowGlaze(inout Surface s, SurfaceInput i, float swept) {
    if (swept <= .01) return;
    vec3 p = i.position; float away = distance(p, cameraPosition()), mid = 1. - smoothstep(20., 90., away), near = 1. - smoothstep(5., 18., away);
    vec2 w = snowWind(p.xz); vec4 lanes = texture(crust, w * vec2(.045, .24) + 5.3), steps = texture(crust, w * vec2(.21, .83) + lanes.b * .3), fine = texture(crust, w * vec2(.9, 3.3));
    float bare = smoothstep(.30, .70, swept + .75 * (lanes.b - .5) + .45 * (steps.b - .5) * mid + .3 * (fine.b - .5) * near);
    vec2 cut = vec2(.21, .83) * (steps.rg - .5) * 64. * .020 * mid + vec2(.9, 3.3) * (fine.rg - .5) * 64. * .0022 * near; vec3 n = normalize(i.normal - vec3(snowBack(cut).x, 0., snowBack(cut).y) * i.normal.y);
    vec3 c = mix(vec3(.20, .33, .47), vec3(.50, .62, .73), smoothstep(.25, .75, .6 * steps.b + .4 * lanes.a)); c = mix(c, c * vec3(.72, .84, .95), smoothstep(.60, .80, fine.a) * near * .6);
    s.baseColor = mix(s.baseColor, c, bare * .85); s.roughness = mix(s.roughness, .30 + .22 * steps.a, bare); s.specular = mix(s.specular, .75, bare); s.normal = normalize(mix(s.normal, n, bare * .85));
}
