// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
// The directions on the surface in which a picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
// Round the crater the rock once ran. It cooled in lobes that hang down a slope in bows, and the skin of each lobe lies in ropes. RGB, and in alpha how a bow bends the light up or down.
float molten(vec3 p) { return 1. - smoothstep(95., 150., length(p.xz - vec2(-787., 90.))); }
vec4 lava(vec3 p, float grain, float away) {
    vec2 q = vec2(dot(p.xz, vec2(.8, -.6)), p.y); q += vec2(3., 5.) * (vec2(cloud(q * .11 + 3.), cloud(q * .13 + 19.)) - .5);
    float lobe = cloud(q * vec2(.16, .09)), bow = q.y * .30 + 1.6 * lobe + .55 * cos(q.x * .42 + 6. * lobe), big = fract(bow), rope = fract(bow * 7. + .8 * cos(q.x * 1.9 + floor(bow) * 2.) + 1.2 * cloud(q * .9)), near = 1. - smoothstep(18., 60., away);
    // A lobe is lit on its back and black under its lip, where the next one came out. Only here and there its skin is wrinkled. Everywhere else it is broken and rough.
    float skin = near * smoothstep(.46, .62, cloud(q * .33 + 71.)), chip = cloud(q * 2.6 + 13.), bit = cloud(q * 9.7 + 5.), back = smoothstep(0., .30, big + .22 * (chip - .5)) * (1. - .45 * big), fold = mix(.80, .45 + 2.4 * rope * (1. - rope), skin), crack = 1. - smoothstep(.0, .03, abs(cloud(q * .55 + 7.) + .10 * (bit - .5) - .5)), rust = smoothstep(.60, .76, cloud(q * vec2(.55, .10) + 50.) + .12 * (bit - .5));
    vec3 c = vec3(.108, .103, .098) * (.26 + 1.0 * back) * fold * (.35 + 1.1 * grain) * mix(1., .55 + .9 * bit, near) * (.55 + .9 * chip) * (1. - .55 * crack) * mix(.35, 1., smoothstep(46., 54., length(p.xz - vec2(-787., 90.)))); return vec4(mix(c, c * vec3(2.5, 1.15, .55), .6 * rust), .6 * (.45 - big) + near * (.35 * skin * (.5 - rope) + .9 * (chip - .5) + .7 * (bit - .5)));
}
vec3 chance(vec2 p) { vec3 q = fract(p.xyx * vec3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return fract((q.xxy + q.yzz) * q.zyx); }
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
// The next round thing: which way its side looks here, how high it is, and its own number. What is smaller than a pixel turns into its average.
vec4 tuft(vec2 p, float cell, float pixel) {
    float seen = 1. - smoothstep(.12, .40, pixel / cell); if (seen <= 0.) return vec4(0., 0., .42, .5);
    vec2 q = p / cell - .5, id = floor(q); vec4 best = vec4(0., 0., 0., .5);
    for (int k = 0; k < 4; k++) { vec2 c = id + vec2(float(k & 1), float(k >> 1)); vec3 own = chance(c + 17.); vec2 f = q - c - .86 * (own.xy - .5); float r = .28 + .40 * own.z * own.z, dome = 1. - dot(f, f) / (r * r) * (.8 + .4 * own.x); if (dome > best.z) best = vec4(f / r, dome, own.z); }
    return vec4(best.xy * seen, mix(.42, best.z, seen), best.w);
}
// How far the ground stands out of its hollows at this point, for the snow.
float raised = .5;
// Land that is too far away for blades and needles, and still close enough for everything larger: tussocks and heath, earth where nothing holds, the paths of animals along a slope, stones, and rock where it is steep.
// Grown is 1 where things grow and 0 on roads and fields.
void distant(inout Surface s, vec3 one, vec3 p, vec3 n, float grown, vec3 stone, vec3 wide) {
    float away = distance(p, cameraPosition()), pixel = away * .0011, broad = cloud(p.xz * .021), mid = cloud(p.xz * .093 + 3.1), lean = 1. - n.y, snow = smoothstep(.20, .26, one.b), grit = .6 + 2.2 * stone.g;
    vec4 low = tuft(p.xz, 1.45, pixel), tall = tuft(turned(p.xz) + 5.3, 4.3, pixel); float heath = smoothstep(.44, .58, cloud(p.xz * .037 + 21.)), rise = mix(low.z, max(low.z * .8, tall.z), heath);
    vec2 side = mix(low.xy * .55, tall.xy * .60 + low.xy * .25, heath) * grown;
    // Grass is green where water stays and bleached where it runs off or the wind goes over it. No two tussocks have the same colour.
    float dry = smoothstep(.40, .72, .55 * broad + .45 * mid + .9 * lean + .22 * (mix(low.w, tall.w, heath) - .5)); float light = dot(one, vec3(.35, .55, .10));
    vec3 fresh = one * mix(.70, 1.12, broad), straw = light * vec3(1.62, 1.24, .60), dark = one * vec3(.62, .60, .66); vec3 c = mix(fresh, straw, (.60 - .34 * smoothstep(1.02, 1.35, one.g / max(one.r, .01))) * dry); c = mix(c, dark, .65 * heath * tall.z * (1. - .5 * dry)); c *= mix(.58, 1.20, rise) * mix(.80, 1.20, low.w);
    // In the autumn country the leaves of many maples have blown into the hollows.
    c = mix(c, vec3(.36, .150, .052) * (.55 + .75 * low.w) * mix(.75, 1.1, mid), .62 * smoothstep(1.28, 1.45, one.r / max(one.g, .01)) * smoothstep(.42, .60, cloud(p.xz * .057 + 90.) + .22 * (.4 - rise)));
    // Out of the snow only the tips stand.
    c = mix(c, mix(one * mix(.86, 1.04, broad), vec3(.20, .165, .11) * (.7 + .6 * low.w), smoothstep(.55, .95, rise) * step(.55, low.w) * .75), snow);
    // Earth lies open where nothing holds it, and its edge follows the tussocks.
    float open = smoothstep(.64, .73, mid + .55 * lean + .10 * (broad - .5) - .17 * (rise - .4));
    // Animals go along a slope and not up it, always on the same few lines, and now and then across.
    float slope = sqrt(max(0., 1. - n.y * n.y)) / max(n.y, .2), step_ = 6.1, at = p.y / step_ + 3.4 * broad + .9 * mid, line = fract(at), width = max(.42, pixel * 1.3) * slope / step_;
    float path = (1. - smoothstep(width * .5, width, abs(line - .5))) * smoothstep(.16, .30, slope) * smoothstep(.46, .56, cloud(p.xz * .043 + 47. + 11. * floor(at))) * min(1., .42 / (pixel * 1.3));
    float cross_ = abs(soften(p.xz * .024 + 63.) - .5) + abs(.10 * (mid - .5)); path = max(path, (1. - smoothstep(.006, .014, cross_)) * (1. - smoothstep(.35, .55, slope)) * .8);
    open = max(open, path * (1. - .55 * rise)) * grown * (1. - .65 * snow);
    vec3 soil = mix(vec3(.150, .108, .070), one, .28) * grit * mix(.75, 1.15, mid); c = mix(c, soil, open);
    c = mix(one * mix(.80, 1.15, mid) * grit, c, grown);
    // Stones lie where the earth is open, and more of them the steeper it is.
    vec2 q = p.xz / 2.3 + 9., id = floor(q); vec3 own = chance(id + 51.); vec2 f = q - id - .5 - .5 * (own.xy - .5); float r = (.07 + .15 * own.x * own.y) * (1. + .22 * sin(3. * atan(f.y, f.x) + own.z * 40.)), there = step(.90 - .42 * open - .9 * lean, own.z) * grown * (1. - smoothstep(.10, .35, pixel / 2.3 / .16)), body = 1. - smoothstep(r * .82, r, length(f)), foot = 1. - smoothstep(r, r * 1.9, length(f));
    vec3 grey = mix(stone, wide, .4) * vec3(1.05, 1., .94) * (.8 + .5 * own.y); c *= 1. - .55 * foot * there; c = mix(c, grey, body * there); side = mix(side, f / max(r, .01) * .9, body * there);
    // Where it is steep the ground has broken off. Layers stand out of it, with black cracks between them and grass on their edges.
    float ledge = cloud(vec2((p.x + p.z) * .05, p.y * .34 + 2.6 * broad)), steep = smoothstep(.79, .69, n.y + .12 * (broad - .5) + .14 * (ledge - .5) + .05 * (rise - .5));
    if (steep > 0.) {
        float crack = smoothstep(.40, .47, ledge) * (.65 + .35 * smoothstep(.30, .42, soften(vec2((p.x - p.z) * .42 + 5. * broad, p.y * .22)))); vec3 crag = mix(stone, wide, .5) * vec3(1.0, .95, .88) * mix(.30, 1.20, crack) * mix(vec3(1.), min(one * 5., vec3(1.3)), .6); float flat_ = p.x - p.z, chip = mix(.5, .6 * soften(vec2(flat_ * 1.7 + 2. * ledge, p.y * 1.1)) + .4 * soften(vec2(flat_ * 4.3, p.y * 3.1 + flat_)), 1. - smoothstep(.10, .45, pixel)); crag *= mix(.66, 1.06, smoothstep(.28, .60, cloud(vec2(flat_ * .75 + 5. * mid, p.y * .09)) + .3 * (chip - .5))) * mix(.72, 1.15, cloud(p.xz * .33 + p.y * .4)) * mix(.62, 1.38, chip); steep *= 1. - .85 * smoothstep(.50, .60, cloud(vec2((p.x + p.z) * .16, p.y * .5) + 80.) + .5 * (n.y - .66)); float melt = molten(p); if (melt > 0.) { vec4 v = lava(p, 1.5 * stone.g, 200.); crag = mix(crag, v.rgb * 1.2, melt); }
        c = mix(c, crag, steep); side *= 1. - steep; s.occlusion *= mix(1., mix(.5, 1., crack), steep);
    }
    raised = rise; s.baseColor = c; s.normal = normalize(n + vec3(side.x, 0., side.y)); s.occlusion *= mix(.62, 1., max(rise, 1. - grown)); s.roughness = .92; s.metallic = 0.; s.specular = .3;
}
#define SIDES(map, p, n, size) (softly(map, (p).zy / (size)).rgb * abs((n).x) + softly(map, (p).xz / (size)).rgb * abs((n).y) + softly(map, (p).xy / (size)).rgb * abs((n).z))

// Bark of cedar. Moss climbs from the ground on the side that stays wet. Vertex color: light that reaches the place, how near the ground is, height in the tree.
void detailed(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float who = fract(dot(i.instance.rgb, vec3(7.3, 3.1, 5.7))); vec2 at = i.uv + vec2(0., who * 7.); vec4 c = softly(picture, at), d = softly(facts, at); mat3 to = frame(n, dFdx(p), dFdy(p), dFdx(i.uv), dFdy(i.uv));
    vec2 slope = d.xy * 2. - 1.; vec3 tilt = to[0] * slope.x - to[1] * slope.y; 
    // Whoever stands close sees single fibres. They are the same picture, five times as fine, and lie across the grain of the large one a little.
    float away = distance(p, cameraPosition()), near = 1. - smoothstep(1.2, 5., away), ply = .5;
    if (near > 0.) {
        vec2 fibre = vec2(at.x * 5.3 + at.y * .31, at.y * 2.3); vec4 e = textureLod(facts, fibre, log2(max(away, .3)) * 1.1 + .4); vec2 thin = e.xy * 2. - 1.; float open = smoothstep(.25, .75, d.a);
        tilt += near * open * .85 * (to[0] * thin.x - to[1] * thin.y); ply = mix(.5, textureLod(picture, fibre, log2(max(away, .3)) * 1.1 + .4).a, near * open);
    }
    float calm = mix(.42, 1., smoothstep(.6, 3., away)), wide = cloud(vec2(i.uv.x * 1.7 + who * 9., i.uv.y * .8)), high = i.color.b;
    vec3 color = mix(c.rgb, textureLod(picture, at, 5.).rgb, .95 * (1. - calm)) * mix(1. - .38 * calm, 1. + .38 * calm, ply) * mix(.70, 1.30, wide) * mix(vec3(1.), vec3(1.12, .96, .86), who); color = mix(color, vec3(dot(color, vec3(.35, .5, .15))) * vec3(1., .98, .95), .35 * smoothstep(.35, .75, wide));
    // The weather comes from the west and bleaches that side, in long streaks.
    float worn = smoothstep(.35, .95, .5 - .5 * n.x + .7 * (cloud(vec2(at.x * 5., at.y * .5)) - .5)); color = mix(color, vec3(dot(color, vec3(.4, .5, .3))) * vec3(1.12, 1.10, 1.06), .62 * worn);
    color = mix(color, vec3(dot(color, vec3(.35, .5, .3))), wood.w) * wood.rgb;
    float rough = d.b, light = mix(1., d.a, .4 + .6 * calm) * i.color.r;
    // The wet side looks north and to the ground.
    float wet = i.color.g * (.75 + .55 * dot(n, normalize(vec3(.35, .5, -.8)))) + .5 * (cloud(p.xz * 2.1 + p.y * 1.3) - .5) + .25 * (c.a - .5);
    float grown = smoothstep(.42, .66, wet);
    if (grown > 0.) { vec4 m = softly(mossy, i.uv * vec2(1.1, 2.2)); grown = clamp(grown + (m.a - .5) * grown * (1. - grown) * 3., 0., 1.); color = mix(color, m.rgb * .8, grown); rough = mix(rough, .95, grown); tilt *= 1. - .6 * grown; light = mix(light, i.color.r * (.5 + .5 * m.a), grown); }
    s.baseColor = color * mix(.58, 1., smoothstep(.45, 2.2, away)); s.roughness = rough; s.metallic = 0.; s.occlusion *= light; // A lamp in the hand shines along the bark. With its full relief every rib would be a bright stripe beside a black one.
    s.normal = normalize(n + tilt * mix(.36, 1.15, smoothstep(.7, 4., away))); s.specular = mix(.7, .3, grown); s.alpha = 1.;
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
