// What the weapons are made of. The colour of a vertex tells how exposed an edge is (R), how open the place is (G), where it lies across the weapon (B)
// and where the wood is cut into diamonds (A). UV is ahead and up in metres.
//   wear   how much of the finish is gone, dirt in the corners, not used, not used
//   instance.x is frost and instance.y the heat of a barrel that has fired much.
float hash31(vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float grit(vec3 p) {
    vec3 a = floor(p), f = p - a;
    f = f * f * (3. - 2. * f);
    vec2 e = vec2(0., 1.);
    return mix(mix(mix(hash31(a), hash31(a + e.yxx), f.x), mix(hash31(a + e.xyx), hash31(a + e.yyx), f.x), f.y),
               mix(mix(hash31(a + e.xxy), hash31(a + e.yxy), f.x), mix(hash31(a + e.xyy), hash31(a + e.yyy), f.x), f.y), f.z);
}
float cloud(vec3 p) { return .5 * grit(p) + .3 * grit(p * 2.1 + 5.3) + .2 * grit(p * 4.3 + 1.7); }
// Tilt a normal by a height in metres, however the surface is turned.
vec3 bump(vec3 n, vec3 at, float height) {
    vec3 dx = dFdx(at), dy = dFdy(at), a = cross(dy, n), b = cross(n, dx);
    float d = dot(dx, a);
    vec3 slope = sign(d) * (dFdx(height) * a + dFdy(height) * b);
    return normalize(max(abs(d), 1e-12) * n - slope);
}
void surface(inout Surface s, SurfaceInput i) {
    float edge = i.color.r, open = i.color.g, mask = i.color.a;
    vec3 p = vec3(i.uv, (i.color.b - .5) * .2) * 1000.;
    vec3 n = normalize(i.normal);
    // Fade what is finer than a pixel.
    float pixel = length(fwidth(p)), fine = smoothstep(.5, .12, pixel);
    float big = cloud(p * .045 + 3.), mid = cloud(p * .22), small = grit(p * 1.7);
    float corner = smoothstep(.92, .45, open + .18 * (mid - .5));
    s.alpha = 1.;
#if defined(MATERIAL_STEEL) || defined(MATERIAL_WORN) || defined(MATERIAL_BRIGHT)
    // Blued steel. The blue goes first where the holster and the hand rub.
    vec3 blue = mix(vec3(.052, .064, .098), vec3(.088, .084, .094), big), bare = vec3(.46, .45, .43);
    float rub = smoothstep(.62, 1.45, edge * 1.15 + (big - .5) * 1.3 + (mid - .5) * .8 + (small - .5) * .3 * fine);
    float smear = smoothstep(.35, .95, big * .8 + .2 * mid) * .16;
#ifdef MATERIAL_WORN
    blue = mix(blue, bare * .55, .62);
#endif
#ifdef MATERIAL_BRIGHT
    // The bolt was never blued. Oil has browned it a little.
    bare *= vec3(.60, .575, .54); blue = mix(bare * vec3(.80, .74, .64), bare, big);
#endif
    float scratch = smoothstep(.80, .86, grit(vec3(p.x * .09 + p.y * .12, p.y * 2.3 - p.x * .22, p.z * 1.9))) * smoothstep(.45, .7, mid) * fine;
    float gone = clamp(rub * wear.x * 1.35 + smear * wear.x + scratch * .5 * wear.x, 0., 1.);
    vec3 color = mix(blue, bare, gone);
    float rough = mix(.30 + .16 * mid, .24 + .14 * small, gone);
#ifdef MATERIAL_BRIGHT
    // Cold breath and grease keep it dull, it never shines like chrome.
    rough = .46 + .20 * mid + .08 * (big - .5);
#endif
    // The strokes of the file and of the polishing wheel run along the barrel.
    float strokes = grit(vec3(p.x * .15, p.y * 5.1, p.z * 5.1));
    rough += (strokes - .5) * .10 * fine;
    float pits = smoothstep(.72, .80, grit(p * .9 + 11.)) * smoothstep(.5, .68, big);
    float rust = clamp(corner * smoothstep(.42, .66, mid + .25 * big) * wear.y + pits * .35 * wear.y, 0., 1.);
    color = mix(color, mix(vec3(.10, .045, .022), vec3(.19, .085, .035), small), rust * .8);
    s.metallic = 1. - rust * .85;
    rough = mix(rough, .82, rust);
    float height = ((strokes - .5) * .008 - scratch * .018 - pits * .05) * fine;
    // Hot steel straws and then glows.
    color = mix(color, vec3(.34, .19, .07), clamp(i.instance.y * 1.4, 0., .5) * smoothstep(.10, .20, i.uv.x));
#elif defined(MATERIAL_BRASS)
    float rub = smoothstep(.10, .55, edge * 1.4 + (mid - .5) * .6 + .2);
    vec3 dull = mix(vec3(.30, .185, .070), vec3(.20, .135, .062), big), bright = vec3(.80, .57, .25);
    float gone = clamp(rub * wear.x * 1.2 + smoothstep(.5, .75, big) * .25, 0., 1.);
    vec3 color = mix(dull, bright, gone);
    float rough = mix(.46 + .12 * mid, .20 + .12 * small, gone);
    float strokes = grit(vec3(p.x * .2, p.y * 4.3, p.z * 4.3));
    float green = corner * smoothstep(.45, .7, mid) * wear.y;
    color = mix(color, vec3(.10, .16, .11), green * .7);
    s.metallic = 1. - green * .8;
    rough = mix(rough + (strokes - .5) * .12 * fine, .8, green);
    float spots = smoothstep(.66, .8, grit(p * .55 + 2.7));
    color *= 1. - .35 * spots * (1. - gone);
    float height = ((strokes - .5) * .008) * fine;
#elif defined(MATERIAL_WOOD)
    // Walnut, whose rings run along the grip, oiled by the hand.
#ifdef MATERIAL_STOCK
    // The grain of a stock runs with the wrist, a little upward to the butt.
    vec3 q = vec3(p.y * .995 + p.x * .10, p.x * .995 - p.y * .10, p.z);
#else
    vec3 q = vec3(p.x * .94 + p.y * .34, p.y * .94 - p.x * .34, p.z);
#endif
    // Rings of a tree that never grew evenly: they drift, crowd together and open, and a slow figure lies across them.
    float drift = cloud(vec3(q.x * .030, q.y * .0055, q.z * .034)), crowd = cloud(vec3(q.x * .11 + 9., q.y * .008, q.z * .11));
    float ring = q.x * .27 + q.z * .19 + 7. * drift + 1.3 * crowd;
    float grain = fract(ring); grain = smoothstep(0., .72, grain) * smoothstep(1., .90, grain);
    float hair = grit(vec3(q.x * 2.3, q.y * .045, q.z * 2.3)), pore = smoothstep(.66, .84, grit(vec3(q.x * 2.9, q.y * .16, q.z * 2.9)));
    float figure = grit(vec3(q.x * .05, q.y * .11, q.z * .05) + 4.);
    vec3 color = mix(vec3(.086, .043, .023), vec3(.050, .024, .013), clamp(grain * .6 + (hair - .5) * .7, 0., 1.));
    color *= .82 + .36 * figure;
    color = mix(color, color * vec3(1.35, 1.16, .92), smoothstep(.45, .75, big) * .6);
    color *= 1. - .28 * pore * fine;
    // Two families of grooves make diamonds, with a bright worn point in each.
    vec2 cut = vec2(q.x * .82 + q.y * .5, q.x * .82 - q.y * .5) / 1.5;
    vec2 tri = abs(fract(cut) - .5) * 2.;
    float diamond = min(tri.x, tri.y), far = smoothstep(.55, .2, pixel);
    float cutin = smoothstep(.35, .65, mask);
    float height = (-pore * .012 - hair * .008) * fine + cutin * diamond * .42 * far * mix(1., .55, smoothstep(.5, .7, big));
    color *= mix(1., mix(.42, 1.12, smoothstep(.05, .75, diamond)), cutin * far);
    color *= mix(1., .72, cutin * (1. - far));
    float hand = smoothstep(.45, .7, big) * .5 + smoothstep(.1, .5, edge) * .5;
    color = mix(color, color * 1.25 + .004, smoothstep(.12, .5, edge) * wear.x);
    float rough = mix(.58, .44, hand) + .06 * pore + .1 * cutin;
    color *= mix(1., .45, corner);
    s.metallic = 0.;
#elif defined(MATERIAL_PAPER)
    float fibre = grit(vec3(p.x * .8, p.y * 3., p.z * 3.));
    vec3 color = mix(vec3(.42, .026, .018), vec3(.52, .05, .03), mid);
    // A printed band, and creases where a glove has held it.
    float band = smoothstep(.4, .1, abs(p.x - 24.)) + smoothstep(.4, .1, abs(p.x - 27.));
    color = mix(color, vec3(.02), clamp(band, 0., 1.) * smoothstep(.2, .45, mid));
    float crease = smoothstep(.05, .0, abs(grit(p * .16 + 7.) - .5)) * .6 + smoothstep(.1, .5, edge) * .7;
    color = mix(color, vec3(.62, .40, .33), clamp(crease, 0., 1.) * .45);
    color *= mix(1., .55, corner);
    float rough = .72 + .12 * fibre, height = ((fibre - .5) * .05 - crease * .06) * fine;
    s.metallic = 0.;
#elif defined(MATERIAL_COPPER)
    vec3 color = mix(vec3(.62, .33, .20), vec3(.42, .20, .12), mid);
    float rough = .28 + .2 * mid, height = (small - .5) * .01 * fine;
    s.metallic = 1.;
#else
    vec3 color = mix(vec3(.20, .20, .21), vec3(.33, .33, .34), mid);
    float rough = .46 + .2 * mid, height = (small - .5) * .05 * fine;
    s.metallic = 1.;
#endif
    // Rime: it settles on what lies upward and in the corners, in drifts with a feathered edge, and the hand has rubbed it off the grip and the bolt.
    float frost = i.instance.x;
    if (frost > .01) {
        float held = smoothstep(150., 40., abs(p.x)) + smoothstep(90., 50., abs(p.x - 360.)) * smoothstep(74., 60., p.y);
        float drift2 = .62 * cloud(p * vec3(.020, .05, .05) + 21.) + .38 * cloud(p * .13 + 4.);
        float feather = (small - .5) * .16 * fine + (grit(p * 4.7) - .5) * .10 * smoothstep(.22, .06, pixel);
        float settle = drift2 + .22 * n.y + .10 * (1. - open) + feather - .28 * clamp(held, 0., 1.);
        float lies = smoothstep(.86 - .5 * frost, 1.04 - .5 * frost, settle), veil = smoothstep(.62 - .5 * frost, .98 - .5 * frost, settle);
        color = mix(color, mix(color, vec3(.42, .47, .54), .35), veil);
        rough = mix(rough, .60, veil * .8);
        color = mix(color, vec3(.66, .71, .77), lies * .9);
        s.metallic *= 1. - max(lies, veil * .45);
        rough = mix(rough, .82, lies);
        height += lies * (.10 + (small - .5) * .10) * fine;
    }
    s.baseColor = color;
    s.roughness = clamp(rough, .08, 1.);
    s.occlusion *= mix(.35, 1., open);
    s.normal = bump(n, i.position, height * .001);
}
