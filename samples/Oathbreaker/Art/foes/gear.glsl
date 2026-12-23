// What the thralls carry: hammered iron, split wood, hide and glowing pitch. The vertex color carries the point on the
// unposed body in metres, and in its last number four times the part's number plus how sharp the edge is. UV holds the
// light that reaches the point and what was painted there: above one half it is painted or bloody, below it is black.
//   tone   rgb of the clean material, roughness
//   other  rgb of its rust, its grain or its dirt, amount
//   paint  rgb of the paint or the blood, roughness
//   look   0 metal, 1 wood, 2 hide, 3 ember; the axis of the grain (0 Z, 1 Y); depth of the relief; shine of worn edges
float hash31(vec3 p) { p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
    vec3 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash31(c), hash31(c + vec3(1, 0, 0)), f.x), mix(hash31(c + vec3(0, 1, 0)), hash31(c + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash31(c + vec3(0, 0, 1)), hash31(c + vec3(1, 0, 1)), f.x), mix(hash31(c + vec3(0, 1, 1)), hash31(c + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float cloud(vec3 p) { return .55 * noise3(p) + .29 * noise3(p * 2.03 + 7.1) + .16 * noise3(p * 4.1 + 3.7); }
// The height of the material at a point, in units of about a millimetre.
float relief(vec3 q) {
    if (look.x < .5) return .9 * cloud(q * 90.) + .5 * noise3(q * 420.) + 1.1 * smoothstep(.55, .8, noise3(q * 150. + 5.));
    if (look.x < 1.5) { vec3 g = look.y > .5 ? q.xzy : q; float wave = noise3(g * vec3(26., 26., 5.)); return .9 * noise3(g * vec3(520., 520., 11.)) + .8 * noise3(g * vec3(190., 190., 6.) + wave * 3.); }
    if (look.x < 2.5) return .8 * cloud(q * 130.) + .5 * noise3(q * 620.);
    return 1.6 * cloud(q * 110.) + .6 * noise3(q * 500.);
}

// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .40) / .60, 0., 1.) * 1.03, heat = gone * 3.; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .32, heat, n), rim = exp((holes - n) * 26.) * step(.001, holes), front = exp(-abs(n - heat + .16) * 24.);
    float grain = noise2(p.xy * 43. + p.z * 31.), crack = smoothstep(.075, .0, abs(grain - .5)) * black * smoothstep(1.1, .3, gone), flake = smoothstep(.52, .78, noise2(p.zy * 61. + p.x * 37.)) * smoothstep(.15, .7, gone);
    s.baseColor = mix(s.baseColor, mix(vec3(.011, .010, .010), vec3(.17, .16, .155), flake), black); s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black;
    s.emissive = s.emissive * (1. - black) + vec3(7., 1.15, .07) * (rim + .75 * front * step(heat, 1.5) + .30 * crack);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float part = floor(i.color.w / 4. + .001), bend = i.color.w - part * 4.;
    float open = clamp(i.uv.x, 0., 1.), daub = clamp(i.uv.y, 0., 1.);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), bx = dFdx(p), by = dFdy(p), q = p + part * vec3(.37, .73, .19);
    float broad = cloud(q * 13.), fine = cloud(q * 85.), ridge = clamp((bend - .54) * 4., 0., 1.), hollow = clamp((.47 - bend) * 5., 0., 1.);

    vec3 color; float rough, metal = 0.;
    if (look.x < .5) {
        // Rust eats from the hollows outward, and use polishes the edges.
        float rust = smoothstep(.30, .72, .55 * broad + .35 * fine + .45 * hollow + .30 * (1. - open) - .55 * ridge * look.w + .25 * (other.a - .5));
        color = mix(tone.rgb * (.75 + .5 * fine), other.rgb * (.45 + 1.1 * noise3(q * 240.)), rust * other.a); rough = mix(tone.a + .22 * (fine - .5), .92, rust); metal = 1. - .92 * rust;
        color = mix(color, tone.rgb * 2.6, ridge * look.w * (1. - rust)); rough = mix(rough, .28, ridge * look.w * .7);
    } else if (look.x < 1.5) {
        vec3 g = look.y > .5 ? q.xzy : q; float wave = noise3(g * vec3(26., 26., 5.)), line = noise3(g * vec3(190., 190., 6.) + wave * 3.), pore = noise3(g * vec3(520., 520., 11.));
        color = mix(tone.rgb, other.rgb, clamp(other.a * (.75 * smoothstep(.35, .75, line) + .35 * smoothstep(.55, .8, pore) + .5 * (broad - .4)), 0., 1.)); rough = tone.a + .15 * (pore - .5) - .22 * ridge * look.w; color *= 1. + .55 * ridge * look.w;
        color = mix(color, other.rgb * .5, smoothstep(.35, .95, (1. - open) + .6 * hollow) * .75);
    } else if (look.x < 2.5) {
        color = tone.rgb * (.65 + .7 * broad) * (1. + .9 * ridge * look.w); color = mix(color, other.rgb, other.a * smoothstep(.25, .95, (1. - open) + .7 * hollow + .5 * (fine - .5) + .7 * smoothstep(.55, .1, p.y))); rough = tone.a + .25 * (fine - .5) - .12 * ridge;
    } else { color = tone.rgb * (.5 + fine); rough = .95; }

    // Paint flakes off along the grain, soot goes everywhere.
    float mark = smoothstep(.06, .30, (daub - .5) * 1.1 + .22 * (fine - .5)), black = smoothstep(.05, .46, .5 - daub + .12 * (fine - .5));
    if (look.x < 2.5) { color = mix(color, paint.rgb * (.6 + .8 * fine), mark * .94); rough = mix(rough, paint.a + .2 * (fine - .5), mark); metal *= 1. - mark; color = mix(color, vec3(.010, .009, .008), black * .92); rough = mix(rough, .93, black * .8); }
    s.baseColor = color; s.alpha = 1.; s.metallic = metal; s.roughness = clamp(rough, .16, .97); s.occlusion = mix(1., open, .95);
    if (look.x > 2.5) { float glow = smoothstep(.42, .66, cloud(q * 58.) + .28 * daub - .18 * (1. - open)); s.emissive = mix(vec3(1.1, .10, .008), vec3(5.5, 1.35, .16), glow * glow) * glow * daub * 1.6; }

    float e = .0006, h = relief(q); vec3 slope = (vec3(relief(q + vec3(e, 0, 0)), relief(q + vec3(0, e, 0)), relief(q + vec3(0, 0, e))) - h) / e * .00055 * look.z * (1. - .6 * mark);
    // Far away the relief is finer than a pixel and must not sparkle.
    slope *= smoothstep(.0030, .0008, max(length(bx), length(by)));
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14);
    float steep = length(lift); lift *= min(1., .8 / max(steep, 1e-6)); s.normal = normalize(n - lift);
    ashes(s, 1. - i.instance.w, p);
}
