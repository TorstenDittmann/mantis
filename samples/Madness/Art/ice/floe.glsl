// Sea ice: snow on top, white ice full of air below it, clear ice at the waterline and under it. Everything is made here or in FloeShape.cs.
//   color.r  1 snow, .5 ice on which snow stays where it faces up, 0 bare ice that the waves wash    color.g  how much clear blue ice the light has crossed
//   color.b  how thin the ice is, so how much sun comes through it               color.a  shade
//   instance.xy  the way that the X axis of a floe points on X and Z    instance.z  1 and the height of the swell beside it for a floe, whose texture coordinates are its own X and Z in
//            metres, 0 for a small piece with coordinates of its own
//   within   broken planes, clouds of air, cups of melting, bubbles, see FloeShape.Inside
//   tone.x   metres of that picture    tone.y  height of the sea    tone.z  strength of the light from within
//   rift     a crack that opens: the way across it as an angle, where it lies, where it began, and how far it is, from 0 to 1
struct Skin { vec4 a, tiny, one, two, three, fine, broad, steps, loose, grains; vec2 cup; };

// Everything that is read from pictures, as seen along one axis. slant is the way of the view across the surface.
Skin skinOf(vec2 uv, vec2 dx, vec2 dy, vec2 slant) {
    Skin k; float w = 1. / tone.x; vec2 q = uv * w, x = dx * w, y = dy * w; k.tiny = textureGrad(within, q * 4.3 + slant * .02 * w * 4.3 + .77, x * 4.3, y * 4.3);
    k.a = textureGrad(within, q, x, y); k.one = textureGrad(within, q * 1.37 + slant * .05 * w + .31, x * 1.37, y * 1.37); k.two = textureGrad(within, q * .83 + slant * .16 * w + .67, x * .83, y * .83); k.three = textureGrad(within, q * .47 + slant * .45 * w + .13, x * .47, y * .47);
    k.cup = vec2(textureGrad(within, q + vec2(.004, 0.), x, y).b - textureGrad(within, q - vec2(.004, 0.), x, y).b, textureGrad(within, q + vec2(0., .004), x, y).b - textureGrad(within, q - vec2(0., .004), x, y).b);
    vec2 r = q * 3.1 + .4; k.cup += .5 * vec2(textureGrad(within, r + vec2(.008, 0.), x * 3.1, y * 3.1).b - textureGrad(within, r - vec2(.008, 0.), x * 3.1, y * 3.1).b, textureGrad(within, r + vec2(0., .008), x * 3.1, y * 3.1).b - textureGrad(within, r - vec2(0., .008), x * 3.1, y * 3.1).b);
    k.fine = textureGrad(crust, uv * .9, dx * .9, dy * .9); k.broad = textureGrad(crust, uv * vec2(.07, .17) + .2, dx * vec2(.07, .17), dy * vec2(.07, .17)); mat2 turn = mat2(.288, .486, -.216, .648); k.steps = textureGrad(crust, turn * uv + k.broad.b * .2, turn * dx, turn * dy);
    k.loose = textureGrad(crust, uv * .043 + 3.7, dx * .043, dy * .043); k.grains = textureGrad(crust, uv * 2.7, dx * 2.7, dy * 2.7); return k;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float away = distance(p, cameraPosition()), high = p.y - tone.y - (i.instance.z > .5 ? i.instance.z - 1. : 0.); vec2 uv = i.uv;
    vec3 T, B, T2, B2; vec2 uv2, dx, dy, dx2, dy2; float other = 0.;
    if (i.instance.z > .5) {
        // Two of the three axes of the floe, the one that the surface faces most and the next.
        vec3 ax = vec3(i.instance.x, 0., i.instance.y), az = vec3(-i.instance.y, 0., i.instance.x), ay = vec3(0., 1., 0.), at = vec3(i.uv.x, high, i.uv.y), gx = vec3(dFdx(i.uv).x, dFdx(p.y), dFdx(i.uv).y), gy = vec3(dFdy(i.uv).x, dFdy(p.y), dFdy(i.uv).y);
        vec3 face = vec3(dot(n, ax), n.y, dot(n, az)), m = abs(face); m.y *= 1.05;
        if (m.y >= m.x && m.y >= m.z) { uv = at.xz; dx = gx.xz; dy = gy.xz; T = ax; B = az; if (m.x > m.z) { uv2 = at.zy; dx2 = gx.zy; dy2 = gy.zy; T2 = az; B2 = ay; other = m.x / m.y; } else { uv2 = at.xy; dx2 = gx.xy; dy2 = gy.xy; T2 = ax; B2 = ay; other = m.z / m.y; } }
        else if (m.x >= m.z) { uv = at.zy; dx = gx.zy; dy = gy.zy; T = az; B = ay; if (m.y > m.z) { uv2 = at.xz; dx2 = gx.xz; dy2 = gy.xz; T2 = ax; B2 = az; other = m.y / m.x; } else { uv2 = at.xy; dx2 = gx.xy; dy2 = gy.xy; T2 = ax; B2 = ay; other = m.z / m.x; } }
        else { uv = at.xy; dx = gx.xy; dy = gy.xy; T = ax; B = ay; if (m.y > m.x) { uv2 = at.xz; dx2 = gx.xz; dy2 = gy.xz; T2 = ax; B2 = az; other = m.y / m.z; } else { uv2 = at.zy; dx2 = gx.zy; dy2 = gy.zy; T2 = az; B2 = ay; other = m.x / m.z; } }
        other = .5 * smoothstep(.55, 1., other);
    } else {
        vec3 px = dFdx(p), py = dFdy(p), b = cross(py, n), a = cross(n, px); dx = dFdx(uv); dy = dFdy(uv); T = b * dx.x + a * dy.x; B = b * dx.y + a * dy.y; float big = max(dot(T, T), dot(B, B)); T = big > 0. ? T * inversesqrt(big) : vec3(1., 0., 0.); B = big > 0. ? B * inversesqrt(big) : vec3(0., 0., 1.); T2 = T; B2 = B; uv2 = uv; dx2 = dx; dy2 = dy;
    }
    float near = 1. - smoothstep(4., 16., away), mid = 1. - smoothstep(30., 110., away), down = max(dot(n, i.view), .12) * 1.31 + .35;

    // ---- What the ice is like inside. Planes and bubbles lie at three depths, so they move against each other as one passes.
    Skin k = skinOf(uv, dx, dy, -vec2(dot(i.view, T), dot(i.view, B)) / down), l = skinOf(uv2, dx2, dy2, -vec2(dot(i.view, T2), dot(i.view, B2)) / down);
    vec3 cups = mix(T * k.cup.x + B * k.cup.y, T2 * l.cup.x + B2 * l.cup.y, other), pits = mix(T * (k.fine.r - .5) + B * (k.fine.g - .5), T2 * (l.fine.r - .5) + B2 * (l.fine.g - .5), other);
    vec4 skin = mix(k.a, l.a, other), tiny = mix(k.tiny, l.tiny, other), one = mix(k.one, l.one, other), two = mix(k.two, l.two, other), three = mix(k.three, l.three, other), broad = mix(k.broad, l.broad, other), steps = mix(k.steps, l.steps, other), loose = mix(k.loose, l.loose, other), grains = mix(k.grains, l.grains, other);
    float broken = one.r * .75 + two.r * .6 * near + three.r * .5 + tiny.r * .55 * near, air = one.g * .45 + two.g * .55 + (tiny.g - .5) * .5 * near, dots = (one.a * .5 + two.a * .3 + tiny.a * .5) * near;

    // ---- The waterline
    float under = smoothstep(.015, -.03, high), lap = high + (skin.g - .5) * .09 + (three.g - .5) * .07, wash = max(smoothstep(.20, .07, lap), smoothstep(.09, .0, i.color.r + (skin.g - .5) * .06));
    float up = smoothstep(.38, .68, n.y + (skin.g - .5) * .35), snowy = clamp(max(smoothstep(.55, .85, i.color.r), up * smoothstep(.1, .45, i.color.r)) - wash * 1.6, 0., 1.);

    // ---- Ice
    float blue = clamp(i.color.g + (.55 - air) * .85 + under * .12 + wash * .15, 0., 1.);
    vec3 ice = mix(vec3(.80, .855, .88), vec3(.50, .665, .725), smoothstep(.1, .62, blue)); ice = mix(ice, vec3(.17, .345, .43), smoothstep(.55, 1.05, blue)); ice = mix(ice, vec3(.86, .92, .94), clamp(broken * .75 + dots * .35, 0., .85) * (1. - .5 * under));
    float soaked = wash * (1. - under); ice *= mix(vec3(1.), vec3(.20, .33, .40), soaked) * mix(mix(.6, 1., i.color.a), 1., under);
    vec3 ni = normalize(n - cups * mix(1.1, 1.7, wash) * mid - pits * .8 * near * (1. - .7 * wash)); float ri = mix(.44, .13, wash); ri = mix(ri, .62, broken * (1. - wash));

    // ---- Snow, cut by the wind
    vec2 cut = (k.broad.rg - .5) * .85 * mid + (k.steps.rg - .5) * 1.55 * mid * mix(.35, 1.1, smoothstep(.25, .7, loose.a)) + (k.grains.rg - .5) * .42 * near, cut2 = (l.broad.rg - .5) * .85 * mid + (l.steps.rg - .5) * 1.55 * mid * .6 + (l.grains.rg - .5) * .42 * near;
    vec3 ns = normalize(n - mix(T * cut.x + B * cut.y, T2 * cut2.x + B2 * cut2.y, other) * mix(.55, 1., up));
    float old = clamp(.35 + (loose.a - .5) * .9 + i.color.g * .9, 0., 1.); vec3 white = mix(vec3(.90, .915, .935), vec3(.735, .80, .87), old) * mix(.94, 1.03, grains.b * near + .5 * (1. - near)); float rs = mix(.90, .66, old), gleam = .4;
    float size = .0035 * exp2(floor(log2(max(away, 1.) * .8))); vec2 cell = floor(uv / size); if (hash21(cell) > .968 && away < 60.) { vec2 turn = vec2(hash21(cell + 17.3), hash21(cell + 41.9)) - .5; float grain = smoothstep(.5, .25, length(fract(uv / size) - .5)) * (1. - smoothstep(25., 60., away)); vec3 face = normalize(ns + (T * turn.x + B * turn.y) * 1.5); grain *= smoothstep(.90, .985, dot(face, normalize(sunward.xyz + i.view))); ns = normalize(mix(ns, face, grain)); rs = mix(rs, .16, grain); gleam = mix(gleam, 1., grain); }

    // Snow ends in grains and soaks up the sea where it touches it.
    float cover = smoothstep(.40, .60, snowy + (steps.b - .5) * .35 * near + (grains.a - .5) * .25 * near), slush = cover * smoothstep(.24, .05, lap); white = mix(white, vec3(.50, .63, .70), slush * .8); rs = mix(rs, .3, slush);
    s.baseColor = mix(ice, white, cover); s.normal = normalize(mix(ni, ns, cover)); s.roughness = mix(ri, rs, cover); s.specular = mix(.5, gleam, cover); s.metallic = 0.;
    // The engine takes the last part of a vertex color for transparency, here it is the shade.
    s.alpha = 1.;

    // ---- A crack that runs through the floe before it breaks. The snow sinks into it first, then one sees down into the blue.
    if (rift.w > 0.) {
        vec2 across = vec2(cos(rift.x), sin(rift.x)); float off = dot(i.uv, across) - rift.y, along = dot(i.uv, vec2(-across.y, across.x)) - rift.z;
        off += .16 * sin(along * 1.9 + rift.y) + .07 * sin(along * 5.3 + rift.x * 9.) + (steps.b - .5) * .10 + (grains.b - .5) * .03; float ran = rift.w * rift.w * 9. + .3, there = smoothstep(ran, ran * .8, abs(along)), wide = (.006 + .034 * rift.w) * there * (1. - .6 * smoothstep(ran * .3, ran, abs(along)));
        float gap = smoothstep(wide + .004, wide * .5, abs(off)) * there, rim = smoothstep(wide * 3.2 + .03, wide, abs(off)) * there; s.baseColor = mix(s.baseColor * mix(vec3(1.), vec3(.66, .80, .88), rim), vec3(.02, .07, .085), gap); s.roughness = mix(s.roughness, .5, gap); s.specular *= 1. - gap; s.scatter *= 1. - gap;
    }

    // ---- Light that comes through. It is strongest against the sun, where the ice is thin, and just below the water.
    float against = pow(clamp(dot(-i.view, sunward.xyz) * .5 + .5, 0., 1.), 3.), thin = i.color.b * (.35 + .65 * air); vec3 glow = mix(vec3(.15, .33, .38), vec3(.42, .56, .62), cover * .8) * thin * (.25 + .75 * against) * tone.z * mix(1., .35, cover) * mix(1., .25, under);
    s.emissive = (sunshine.rgb * sunward.w * .22 + skylight.rgb * .5) * glow;
    // The sea takes the light away on its way down, the red first. There is no sky to mirror below the surface.
    vec3 lost = vec3(.62, .60, .56) * exp(-vec3(2.3, 1.35, 1.6) * max(-high, 0.)); s.baseColor *= mix(vec3(1.), lost, under); s.emissive *= mix(vec3(1.), lost, under); s.specular *= 1. - under; s.roughness = mix(s.roughness, 1., under);
    s.occlusion = i.color.a * mix(1., mix(.75, 1., steps.b), cover * mid);
    s.scatter *= mix(.35, .6, cover);
    // Wet ice that leans over the sea mirrors dark water. The sky below the horizon, which the engine would show there, is as bright as snow.
    float dark = wash * (1. - cover) * smoothstep(.25, -.15, reflect(-i.view, s.normal).y); s.occlusion *= mix(1., .12, dark); s.roughness = mix(s.roughness, max(s.roughness, .5), dark); s.specular *= 1. - dark;
}
