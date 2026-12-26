// Everything is painted. A place takes its colour and its light from the middle of the brush stroke that covers it, so the stroke lies on the thing itself and goes along with it.
// STROKE_FLAT: the coordinates are metres on the thing, for whatever moves. Otherwise the strokes lie on three sides of the world.   HAND x how wide a stroke is, y how long, z how much they differ, w how much each tilts the light. HOLD is how far a stroke carries its one colour: near 1 patterns dissolve into strokes, near 0 they stay as they are drawn.
// PAPER: how much of the place is paper, from 0 to 1. Paper is what one reads and what shadows fall on, so its strokes are faint and every outline on it stays.
// STROKE_REST: the color holds, in metres, where each point was in the resting body.
#ifndef PAPER
#define PAPER 0.
#endif
// SHAPE: the way the place looks, for a surface whose vertex normal says something else.
#ifndef SHAPE
#define SHAPE normalize(i.normal)
#endif
struct Stroke { vec2 middle; float one, across, along, over; };
Stroke strokeOf(vec2 p, vec2 size, float turned) {
    Stroke r; r.over = -1.; r.one = .5; r.across = 0.; r.along = 0.; r.middle = p; vec2 g = p / (size * vec2(1.15, .85)), c = floor(g - .5);
    // Strokes are short enough that only the four nearest can cover a point.
    for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) {
        vec2 cell = c + vec2(float(x), float(y)); float order = hash21(cell + 517.1), a = fract(order * 37.7), b = fract(order * 291.3);
        vec2 m = (cell + .5 + (vec2(a, b) - .5) * .5) * size * vec2(1.15, .85), d = p - m; float t = (fract(order * 1713.7) - .5) * turned, cs = cos(t), sn = sin(t); d = vec2(cs * d.x + sn * d.y, cs * d.y - sn * d.x) / size;
        // Both ends run out in single bristles.
        float end = .73 - .065 * (sin(d.y * 29. + a * 40.) + sin(d.y * 53. + b * 20.));
        if (abs(d.y) < .68 && abs(d.x) < end && order > r.over) { r.over = order; r.middle = m; r.one = a; r.across = d.y; r.along = d.x; }
    }
    return r;
}
void surface(inout Surface s, SurfaceInput i) {
    float paper = PAPER, hold = mix(HOLD, .08, paper); vec4 hand = mix(HAND, vec4(HAND.xy, .30, .05), paper);
    vec3 shape = SHAPE; float away = distance(i.position, cameraPosition()); vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); vec4 cx = dFdx(i.color), cy = dFdy(i.color); vec3 nx = dFdx(shape), ny = dFdy(shape);
#ifdef STROKE_REST
    float kindOf = i.color.w; // The vertex color is where a point was before anything bent.
    vec3 rx = cx.xyz, ry = cy.xyz, q = abs(cross(rx, ry)); vec2 p, dx, dy;
    if (q.y > max(q.x, q.z)) { p = i.color.xz; dx = rx.xz; dy = ry.xz; } else if (q.x > q.z) { p = i.color.yz; dx = rx.yz; dy = ry.yz; } else { p = i.color.yx; dx = rx.yx; dy = ry.yx; }
#elif defined(STROKE_ON)
    // The same sum of UV and alpha for the place and for its two steps on the picture.
    vec2 p = STROKE_ON(i.uv, i.color.a), dx = STROKE_ON(ux, cx.a), dy = STROKE_ON(uy, cy.a);
#elif defined(STROKE_WOUND)
    // The color holds the turns round the thing and its height in metres.
    vec2 to_ = vec2(STROKE_WOUND, 1.), p = i.color.xy * to_, dx = cx.xy * to_, dy = cy.xy * to_;
#elif defined(STROKE_FLAT)
    vec2 p = i.uv * STROKE_FLAT, dx = ux * STROKE_FLAT, dy = uy * STROKE_FLAT;
#else
    vec3 q = abs(shape); vec2 p, dx, dy;
    if (q.y > max(q.x, q.z) * 1.1) { p = i.position.xz; dx = px.xz; dy = py.xz; } else if (q.x > q.z) { p = i.position.yz; dx = px.yz; dy = py.yz; } else { p = i.position.yx; dx = px.yx; dy = py.yx; }
#endif
#ifdef STROKE_ALONG
    // Where alpha says that the thing has a grain, the strokes run along it. The coordinates go round the thing and along it, and STROKE_ALONG says how many metres one of them is: along, round.
    if (i.color.a > .5) { p = i.uv.yx * STROKE_ALONG; dx = ux.yx * STROKE_ALONG; dy = uy.yx * STROKE_ALONG; }
#endif
#ifdef STROKE_WOOD
    // Wood is painted along its grain, board by board, and a floor takes low light calmly.
    vec2 tile = STROKE_WOOD(i.uv); float level = 0.; if (tile.x > 0.) { level = smoothstep(.7, .95, shape.y); p = (i.uv - floor(i.uv / ROOM + .5) * ROOM) * tile; dx = ux * tile; dy = uy * tile; hand.w *= 1. - .85 * level; }
#endif
    // A stroke is about as wide on the picture wherever it lies: the brush doubles with the distance, stroke by stroke.
    float wide = max(away * .0125, .004) * hand.x, step_ = log2(wide), whole = floor(step_), part = step_ - whole; vec2 size = exp2(whole) * vec2(hand.y, 1.);
#ifdef STROKE_SMALL
    // Leaves, blades and hairs are strokes already: each piece only takes one tone.
    vec2 cell = floor(p / size / 2.); Stroke k; k.one = hash21(cell); k.over = 1.; k.across = 0.; k.along = 0.; k.middle = (cell + .5) * size * 2.;
#else
    Stroke k = strokeOf(p, size * 2., 1.1); if (k.one > part * 1.1 || k.over < 0.) { k = strokeOf(p + 7.3, size, 1.1); k.middle -= 7.3; }
#endif
    vec2 to = k.middle - p; float det = dx.x * dy.y - dx.y * dy.x; vec2 go = abs(det) > 1e-14 ? vec2(to.x * dy.y - to.y * dy.x, dx.x * to.y - dx.y * to.x) / det : vec2(0.); go *= hold * min(1., 60. / max(length(go), 1e-3));
    vec3 view = i.view;
    i.position += px * go.x + py * go.y; i.uv += ux * go.x + uy * go.y; i.color = clamp(i.color + clamp(cx * go.x + cy * go.y, -.25, .25), min(i.color, 0.), max(i.color, 1.)); vec3 bow = nx * go.x + ny * go.y; shape = normalize(shape + bow * min(1., .5 / max(length(bow), 1e-3)));
#ifdef STROKE_REST
    i.color.w = kindOf;
#endif
    vec3 was = SHAPE; i.normal = shape; detailed(s, i);
    float two = fract(k.one * 37.7), three = fract(k.one * 91.3);
    // Each stroke catches the light a little differently, and stands up along its sides.
    vec3 aside = normalize(vec3(k.one, two, three) * 2. - 1.); shape = normalize(shape + aside * hand.w + normalize(cross(shape, vec3(.31, .9, .2))) * k.across * hand.w * .5);
    s.normal = dot(was, view) < 0. ? -shape : shape;
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic); s.specular *= .5;
#ifdef STROKE_WOOD
    s.roughness = mix(s.roughness, max(s.roughness, .88), level * (1. - s.metallic)); s.specular *= 1. - .5 * level;
#endif
    float hair = noise2(vec2(k.across * 11. + k.one * 50., k.along * 1.3 + two * 9.)) - .5; vec3 c = s.baseColor; float l = dot(c, vec3(.3, .55, .15));
    c = mix(vec3(l), c, mix(1.25, 1.04, paper) + .3 * (three - .5) * hand.z);
    c *= 1. + hand.z * (.36 * (two - .5) + .26 * hair); c *= mix(vec3(1.), three > .5 ? vec3(1.10, 1., .86) : vec3(.90, 1., 1.14), abs(three - .5) * 1.6 * hand.z);
    s.baseColor = clamp(c, 0., 1.);
}
