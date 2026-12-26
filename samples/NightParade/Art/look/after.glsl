// Everything is painted. A place takes its colour and its light from the middle of the brush stroke that covers it, so the stroke lies on the thing itself and goes along with it.
// STROKE_FLAT: the coordinates are metres on the thing, for whatever moves. STROKE_REST: the color holds, in metres, where each point was in the resting body. Otherwise the strokes lie on three sides of the world.   HAND x how wide a stroke is, y how long, z how much they differ, w how much each tilts the light. HOLD is how far a stroke carries its one colour: near 1 patterns dissolve into strokes, near 0 they stay as they are drawn.
struct Stroke { vec2 middle; float one, across, along, over; };
Stroke strokeOf(vec2 p, vec2 size, float turned) {
    Stroke r; r.over = -1.; r.one = .5; r.across = 0.; r.along = 0.; r.middle = p; vec2 g = p / (size * vec2(1.15, .85)), c = floor(g - .5);
    // Strokes are short enough that only the four nearest can cover a point.
    for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) {
        vec2 cell = c + vec2(float(x), float(y)); float a = hash21(cell + 3.7), b = hash21(cell * 1.7 + 91.3), order = hash21(cell + 517.1);
        vec2 m = (cell + .5 + (vec2(a, b) - .5) * .5) * size * vec2(1.15, .85), d = p - m; float t = (hash21(cell + 41.) - .5) * turned, cs = cos(t), sn = sin(t); d = vec2(cs * d.x + sn * d.y, cs * d.y - sn * d.x) / size;
        // Both ends run out in single bristles.
        float end = .86 - .26 * noise2(vec2(d.y * 9. + a * 40., b * 20.));
        if (abs(d.y) < .68 && abs(d.x) < end && order > r.over) { r.over = order; r.middle = m; r.one = a; r.across = d.y; r.along = d.x; }
    }
    return r;
}
void surface(inout Surface s, SurfaceInput i) {
    float kindOf = i.color.w; vec3 shape = normalize(i.normal); float away = distance(i.position, cameraPosition()); vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); vec4 cx = dFdx(i.color), cy = dFdy(i.color); vec3 nx = dFdx(i.normal), ny = dFdy(i.normal);
#ifdef STROKE_REST
    // The vertex color is where a point was before anything bent.
    vec3 rx = cx.xyz, ry = cy.xyz, q = abs(cross(rx, ry)); vec2 p, dx, dy;
    if (q.y > max(q.x, q.z)) { p = i.color.xz; dx = rx.xz; dy = ry.xz; } else if (q.x > q.z) { p = i.color.yz; dx = rx.yz; dy = ry.yz; } else { p = i.color.yx; dx = rx.yx; dy = ry.yx; }
#elif defined(STROKE_ON)
    // The same sum of UV and alpha for the place and for its two steps on the picture.
    vec2 p = STROKE_ON(i.uv, i.color.a), dx = STROKE_ON(ux, cx.a), dy = STROKE_ON(uy, cy.a);
#elif defined(STROKE_FLAT)
    vec2 p = i.uv * STROKE_FLAT, dx = ux * STROKE_FLAT, dy = uy * STROKE_FLAT;
#else
    vec3 q = abs(shape); vec2 p, dx, dy;
    if (q.y > max(q.x, q.z) * 1.1) { p = i.position.xz; dx = px.xz; dy = py.xz; } else if (q.x > q.z) { p = i.position.yz; dx = px.yz; dy = py.yz; } else { p = i.position.yx; dx = px.yx; dy = py.yx; }
#endif
    // A stroke is about as wide on the picture wherever it lies: the brush doubles with the distance, stroke by stroke.
    float wide = max(away * .0125, .004) * HAND.x, step_ = log2(wide), whole = floor(step_), part = step_ - whole; vec2 size = exp2(whole) * vec2(HAND.y, 1.);
#ifdef STROKE_SMALL
    // Leaves, blades and hairs are strokes already: each piece only takes one tone.
    vec2 cell = floor(p / size / 2.); Stroke k; k.one = hash21(cell); k.over = 1.; k.across = 0.; k.along = 0.; k.middle = (cell + .5) * size * 2.;
#else
    Stroke k = strokeOf(p, size * 2., 1.1); if (k.one > part * 1.1 || k.over < 0.) { k = strokeOf(p + 7.3, size, 1.1); k.middle -= 7.3; }
#endif
    vec2 to = k.middle - p; float det = dx.x * dy.y - dx.y * dy.x; vec2 go = abs(det) > 1e-14 ? vec2(to.x * dy.y - to.y * dy.x, dx.x * to.y - dx.y * to.x) / det : vec2(0.); go *= HOLD * min(1., 60. / max(length(go), 1e-3));
    vec3 view = i.view;
    i.position += px * go.x + py * go.y; i.uv += ux * go.x + uy * go.y; i.color = clamp(i.color + clamp(cx * go.x + cy * go.y, -.25, .25), min(i.color, 0.), max(i.color, 1.)); vec3 bow = nx * go.x + ny * go.y; shape = normalize(shape + bow * min(1., .5 / max(length(bow), 1e-3)));
#ifdef STROKE_REST
    i.color.w = kindOf;
#endif
    vec3 was = i.normal; i.normal = shape; detailed(s, i);
    float two = fract(k.one * 37.7), three = fract(k.one * 91.3);
    // Each stroke catches the light a little differently, and stands up along its sides.
    vec3 aside = normalize(vec3(k.one, two, three) * 2. - 1.); shape = normalize(shape + aside * HAND.w + normalize(cross(shape, vec3(.31, .9, .2))) * k.across * HAND.w * .5);
    s.normal = dot(was, view) < 0. ? -shape : shape;
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic); s.specular *= .5;
    float hair = noise2(vec2(k.across * 11. + k.one * 50., k.along * 1.3 + two * 9.)) - .5; vec3 c = s.baseColor; float l = dot(c, vec3(.3, .55, .15));
    c = mix(vec3(l), c, 1.25 + .3 * (three - .5) * HAND.z);
    c *= 1. + HAND.z * (.36 * (two - .5) + .26 * hair); c *= mix(vec3(1.), three > .5 ? vec3(1.10, 1., .86) : vec3(.90, 1., 1.14), abs(three - .5) * 1.6 * HAND.z);
    s.baseColor = clamp(c, 0., 1.);
}
