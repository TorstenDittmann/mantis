// Plate and mail that nobody has looked after for a hundred winters. The vertex color carries the point on the unposed armour in
// metres and a number for the plate, UV the light that reaches it and the sharpness of its edge.
//   bare   rgb of what is left of the metal, roughness
//   rust   rgb of the deep rust, amount
//   years    soot, rime, candle wax, bright edges
//   sort   0 plate, 1 riveted mail, 2 a lump of wax or ice, whose UV holds how near a flame is; how far down the wax reaches; embers that still glow under the soot
float hash31(vec3 p) { p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
    vec3 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash31(c), hash31(c + vec3(1, 0, 0)), f.x), mix(hash31(c + vec3(0, 1, 0)), hash31(c + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash31(c + vec3(0, 0, 1)), hash31(c + vec3(1, 0, 1)), f.x), mix(hash31(c + vec3(0, 1, 1)), hash31(c + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float cloud(vec3 p) { return .55 * noise3(p) + .29 * noise3(p * 2.03 + 7.1) + .16 * noise3(p * 4.1 + 3.7); }
// Wax ran down from the head and the shoulders in tongues. Positive where it lies, in units of its thickness.
float wax(vec3 p, float top) {
    float tongue = noise3(vec3(p.x, p.y * .055, p.z) * 78.) + .35 * noise3(vec3(p.x, p.y * .10, p.z) * 170. + 5.), low = sort.y + .10 * noise3(p * 21.);
    return tongue * .95 + .34 * top - 1.13 + .72 * smoothstep(low - .16, low + .12, p.y);
}
float speck(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
// Four-in-one mail in cells: every ring leans over its neighbours in the next row.
vec2 rings(vec2 p) {
    float best = 0., lit = 0.;
    for (int row = -1; row <= 1; row++) for (int col = -1; col <= 1; col++) {
        float r = floor(p.y) + float(row); vec2 c = vec2(floor(p.x - .5 * mod(r, 2.)) + float(col) + .5 + .5 * mod(r, 2.), r + .5);
        vec2 d = p - c; float ring = 1. - abs(length(d * vec2(1., .82)) - .60) / .155; if (ring <= 0.) continue;
        float h = sqrt(ring) * .55 + .45 * (.5 + d.y * (mod(r, 2.) < 1. ? .75 : -.75)); if (h > best) { best = h; lit = speck(c); }
    }
    return vec2(best, lit);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float plate = i.color.w, open = clamp(i.uv.x, 0., 1.), bend = i.uv.y; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), bx = dFdx(p), by = dFdy(p), flat_ = cross(bx, by) + 1e-14; vec3 m = normalize(flat_) * (dot(cross(wx, wy), n) < 0. ? -1. : 1.);
    vec3 q = p + plate * vec3(.37, .73, .19); bool mail = sort.x > .5;
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1), grip = sign(det) / max(abs(det), 1e-14), pixel = max(length(bx), length(by));

    if (sort.x > 1.5) {
        // Light goes into it and comes out again, most of all where it is thin and close to the flame.
        float cloudy = noise3(q * 95.), rim = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.), heat = clamp(bend, 0., 1.);
        s.baseColor = bare.rgb * (.74 + .42 * cloudy) * mix(.55, 1., open); s.alpha = 1.; s.metallic = 0.; s.roughness = clamp(bare.w + .16 * (cloudy - .5), .06, .95); s.occlusion = mix(1., open, .7);
        s.emissive = rust.rgb * (heat * heat * (1. + .8 * rim)) * rust.a;
        vec3 h = q * 140.; float h0 = noise3(h); s.normal = normalize(n - years.x * (vec3(noise3(h + vec3(.2, 0, 0)), noise3(h + vec3(0, .2, 0)), noise3(h + vec3(0, 0, .2))) - h0)); return;
    }
    float broad = cloud(q * 9.5), mid = cloud(q * 41.), fine = noise3(q * 260.), run = cloud(q * vec3(75., 7., 75.));
    float convex = clamp((bend - .56) * 4.2, 0., 1.), hollow = clamp((.47 - bend) * 5., 0., 1.), closed = 1. - open;
    float rub = mail ? 0. : smoothstep(.36, .76, convex * (.55 + .8 * mid)) * smoothstep(.12, .5, open) * years.w;

    // Mail: which ring, and how high it stands.
    float up = 1., tone = .5; vec2 ringSlope = vec2(0.); vec3 tu = vec3(0.), tv = vec3(0.); float near = 0.;
    if (mail) {
        vec2 axis = p.y < .93 && abs(p.x) < .19 ? vec2(sign(p.x) * .1, 0.) : abs(p.x) > .148 && p.y < 1.47 ? vec2(sign(p.x) * .195, -.01) : vec2(0.); float wrap = axis.x == 0. ? .150 : abs(axis.x) > .15 ? .046 : .075;
        vec2 at = vec2(atan(p.x - axis.x, p.z - axis.y) * wrap, p.y); if (abs(m.y) > .72) at = p.xz; at /= .0058; float e = max(.035, length(fwidth(p)) * 120.);
        vec2 ring = rings(at); ringSlope = (vec2(rings(at + vec2(e, 0.)).x, rings(at + vec2(0., e)).x) - ring.x) * .30 / e; near = 1. - smoothstep(.35, 1.1, length(fwidth(p)) / .0058);
        vec2 qx = dFdx(at), qy = dFdy(at); float d = qx.x * qy.y - qx.y * qy.x; if (abs(d) > 1e-14) { tu = normalize((wx * qy.y - wy * qx.y) / d + 1e-9); tv = normalize((wy * qx.x - wx * qy.x) / d + 1e-9); }
        up = mix(.55, clamp(ring.x * 1.2, 0., 1.), near); tone = ring.y;
    }

    // A thin brown film first, then a crust that eats from the hollows and runs down the plates.
    float eaten = .50 * broad + .26 * mid + .30 * run + .30 * closed + .26 * hollow + .10 * (tone - .5) + .62 * (rust.a - .5) - .30 * rub;
    float film = smoothstep(.36, .60, eaten), crust = smoothstep(.56, .70, eaten);
    vec3 color = bare.rgb * (.62 + .55 * mid) * (mail ? .45 + .9 * up * up * (.6 + .8 * tone) : 1.); color = mix(color, bare.rgb * 2.1, rub);
    vec3 thin = rust.rgb * (.45 + .5 * fine), deep = mix(rust.rgb * .55, rust.rgb * vec3(2.6, 2.1, 1.5), smoothstep(.30, .85, .6 * noise3(q * 330.) + .5 * noise3(q * 88.)));
    color = mix(color, mix(color * .35, thin, .72), film * .85); color = mix(color, deep, crust);
    float metal = 1. - .62 * film - .36 * crust, rough = bare.w + .16 * (mid - .5) + .24 * film; rough = mix(rough, .90, crust) - .10 * rub; if (mail) { metal *= .4 + .6 * up; rough += .12; color *= .35 + .65 * up; }

    // Smoke settles on everything and gets rubbed off where he moves.
    float smoke = years.x * smoothstep(.22, .72, .50 * broad + .35 * run + .55 * closed + .30 * smoothstep(-.2, .9, -m.y) + .12) * (1. - .85 * rub);
    color = mix(color, vec3(.010, .0092, .0088) * (.7 + .6 * fine), smoke * .93); rough = mix(rough, .78 - .22 * fine, smoke); metal *= 1. - .85 * smoke;

    // Small relief: hammer marks where there is still metal, blisters where there is rust.
    vec3 slope = vec3(0.); float calm = smoothstep(.0032, .0007, pixel), e = .0009;
    if (calm > 0. && !mail) {
        vec3 a = q * 190., b = q * 470.; float g0 = noise3(a) + .5 * noise3(b), k = e * 190., l = e * 470.;
        slope = vec3(noise3(a + vec3(k, 0, 0)) + .5 * noise3(b + vec3(l, 0, 0)), noise3(a + vec3(0, k, 0)) + .5 * noise3(b + vec3(0, l, 0)), noise3(a + vec3(0, 0, k)) + .5 * noise3(b + vec3(0, 0, l))) - g0;
        slope *= (.10 + .75 * crust + .22 * film) * calm;
    }
    if (!mail) { vec3 h = q * 58.; float h0 = noise3(h); slope -= .085 * (1. - crust) * (vec3(noise3(h + vec3(.13, 0, 0)), noise3(h + vec3(0, .13, 0)), noise3(h + vec3(0, 0, .13))) - h0); }

    float top = clamp(m.y, -1., 1.);
    if (years.y > 0.) {
        // Rime grows on every edge and lies on whatever looks at the sky.
        float sky = .62 * n.y + .38 * top, ice = years.y * smoothstep(.70, .94, .50 * sky + .36 * broad + .36 * mid + .34 * convex * (mail ? 0. : 1.) + .12 * open - .12 * (mail ? 1. - up : 0.)), needle = noise3(q * vec3(560., 210., 560.));
        color = mix(color, mix(vec3(.24, .29, .35), vec3(.50, .56, .62), ice * (.4 + .8 * needle)), ice); metal *= 1. - ice; rough = mix(rough, .52 + .35 * needle, ice);
        // A thin breath of frost over the rest.
        float breath = years.y * .34 * smoothstep(.35, .8, mid + .25 * run); color = mix(color, vec3(.34, .39, .45), breath * (1. - ice)); rough = mix(rough, .66, breath);
        slope += ice * calm * .85 * (vec3(noise3(q * 420.), noise3(q * 420. + 11.), noise3(q * 420. + 23.)) - .5);
    }
    if (years.z > 0.) {
        float w = wax(p, top), lies = smoothstep(.0, .09, w * years.z); float d = .0014; vec3 lean = vec3(wax(p + vec3(d, 0, 0), top), wax(p + vec3(0, d, 0), top), wax(p + vec3(0, 0, d), top)) - w;
        // The rim of a tongue is round, its middle is flat, and dust lies on the old layers.
        float rim = 1. - smoothstep(.05, .34, w); vec3 tallow = mix(vec3(.60, .47, .29), vec3(.34, .25, .15), smoothstep(.35, .75, .6 * mid + .4 * broad)) * (.80 + .20 * smoothstep(.0, .3, w)); tallow = mix(tallow, tallow * vec3(.34, .31, .29), years.x * .7 * smoothstep(.42, .75, broad + .25 * closed));
        color = mix(color, tallow, lies); metal *= 1. - lies; rough = mix(rough, .36 + .22 * mid, lies); slope = mix(slope, -lean * 7.5 * rim, lies);
        s.emissive = tallow * lies * .0;
    }
    if (sort.z > 0.) {
        // The fire never went out. It creeps in cracks where the plates overlap, and breathes as he moves.
        float crack = 1. - abs(cloud(q * 27.) - .5) * 13., bed = clamp(.95 * closed + .55 * hollow + .75 * (broad - .42) - .45 * rub, 0., 1.), heat = sort.z * smoothstep(.16, .56, bed) * smoothstep(.0, .9, crack + .55 * (fine - .5)), breath = .55 + .75 * noise3(i.position * 4.5);
        color = mix(color, vec3(.012), smoothstep(.0, .5, heat)); metal *= 1. - heat; s.emissive = mix(vec3(1.5, .11, .008), vec3(5.2, 1.15, .14), heat * heat) * heat * breath;
    }
    s.baseColor = color; s.alpha = 1.; s.metallic = clamp(metal, 0., 1.); s.roughness = clamp(rough, .16, .96); s.occlusion = mix(1., open, .92) * (mail ? mix(.3, 1., up) : 1.);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * grip; lift *= min(1., .95 / max(length(lift), 1e-6));
    s.normal = normalize(n - lift - (tu * ringSlope.x + tv * ringSlope.y) * near);
}
