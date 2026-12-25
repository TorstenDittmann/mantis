// White water in the air. SPLASH moves the pieces of a simulated splash and lights and draws each one. VEIL draws the fine
// water that the gale carries from the bow to the bridge: one pane before the eye, and a march through the air behind it.

// The light that water in the air gets at a place, without the lightning.
vec3 lamps(vec3 p, vec3 eye, float shade) {
    vec3 light = vec3(0.);
    if (flood.x > 0.) {
        // Lamps under the bridge shine forward over the stacks, and one at the foremast on the bow.
        vec2 off = p.xz - hull.xy, fore = off - hull.zw * 86.;
        float along = dot(off, hull.zw);
        vec3 mast = vec3(fore.x, p.y - hulltop.x - hulltop.y * 86. - 15., fore.y);
        light += flood.x * vec3(1., .93, .82) * 4.6 / (1. + dot(mast, mast) / 260.) * (.45 + .55 * shade);
        // A row of lamps on both sides lights the walk under the stacks and the water that comes over the rail.
        float across = abs(dot(off, vec2(-hull.w, hull.z))) - 13.4, high = p.y - hulltop.x - hulltop.y * along - hulltop.z * dot(off, vec2(-hull.w, hull.z)) - 2.1;
        float near = across * across + high * high;
        light += flood.x * vec3(1., .82, .60) * (3.4 / (1. + near * .32) + .95 / (1. + near * .035)) * smoothstep(-64., -56., along) * smoothstep(72., 60., along);
        light += flood.x * vec3(1., .82, .60) * .95 * smoothstep(-66., -40., along) * smoothstep(210., 40., along) * shade;
    }
    if (flood.y > 0.) {
        // Without power there is only the torch.
        vec3 to = p - eye;
        float far = length(to);
        light += flood.y * vec3(1., .93, .80) * smoothstep(.86, .99, dot(to / far, searchway.xyz)) / (1. + far * far * .035);
    }
    vec3 lamp = p - search.xyz;
    float far = length(lamp);
    if (search.w > 0.) light += search.w * vec3(1., .97, .90) * .34 * smoothstep(searchway.w, 1. - (1. - searchway.w) * .3, dot(lamp / far, searchway.xyz)) / (1. + far * far * 2.2e-5);
    if (fire.w > 0.) light += fire.w * vec3(1., .31, .06) * .6 * shade / (1. + dot(p - fire.xyz, p - fire.xyz) * 9e-5);
    return light;
}

// What the sky, the dawn and a stroke of lightning give.
void weather(vec3 d, out vec3 round, out vec3 haze, out vec3 behind, out vec3 strike) {
    float ahead = dot(normalize(d.xz + 1e-4), vec2(cos(dawn.w), sin(dawn.w)));
    round = mix(vec3(.075, .094, .100), vec3(.0175, .0225, .0250), mood.x);
    haze = mix(vec3(.060, .078, .084), vec3(.020, .027, .031), mood.x) * (.75 + .35 * ahead) + dawn.rgb * (.13 * smoothstep(.35, 1., ahead) + .20 * pow(max(ahead, 0.), 24.));
    // Water lets the light behind it through.
    behind = dawn.rgb * (.10 + .55 * pow(max(ahead, 0.), 4.));
    strike = (bolt.w + bolt2.w) * vec3(.62, .74, 1.) * .34;
}

#ifdef MATERIAL_SPLASH
#ifdef UNLIT
void unlit(inout Unlit u, SurfaceInput i) {
    float code = floor(i.color.w + .5), seed = floor(code / 4096.), show = floor((code - seed * 4096.) / 64.), closed = (code - seed * 4096. - show * 64.) / 63.;
    bool mist = closed < .005, turned = fract(seed * .5) > .25;
    float away = distance(i.position, cameraPosition()), column = fract(seed * .125) * 4.;
    column = floor(column);
    // Close to the eye a wall of water is only ropes and drops that fly by.
    closed *= mist ? 1. : smoothstep(.5, 7.5, away);
    vec4 water;
    if (mist) {
        float soft = max(1. - length(i.uv * 2. - 1.), 0.);
        water = vec4(.5, .5, .67, soft * soft * .075);
    } else {
        // From one row of the picture to the next as the water tears.
        float level = clamp((1. - closed) * 4.4 - .9 + (seed / 255. - .5) * .8, 0., 3.), row = min(floor(level), 2.), part = smoothstep(.25, .75, level - row);
        vec2 at = clamp(turned ? vec2(1. - i.uv.x, i.uv.y) : i.uv, .004, .996), dx = dFdx(i.uv) * .14, dy = dFdy(i.uv) * .14;
        water = mix(textureGrad(clumps, (vec2(column, row) + at) * .25, dx, dy), textureGrad(clumps, (vec2(column, row + 1.) + at) * .25, dx, dy), part);
    }
    // It fades before the eye, and softly where it meets the ship and the sea.
    float near = mist ? smoothstep(4., 14., away) : smoothstep(.9, 4.2, away), deep = clamp((sceneDistance(i.screen) - away) / (mist ? 2.5 : .45), 0., 1.);
    float alpha = water.a * show / 63. * near * deep;
    if (alpha < .004) discard;
    vec3 along = normalize(i.normal), across = cross(along, i.view);
    vec2 lean = water.xy * 2. - 1.;
    if (turned) lean.x = -lean.x;
    vec3 n = across * lean.x + along * lean.y + i.view * sqrt(max(1. - dot(lean, lean), .04));
    // Most light comes from above.
    u.color = i.color.rgb * (mist ? 1. : (.62 + .48 * n.y) * (.55 + .75 * water.z)) * alpha;
    u.alpha = alpha;
}
#else
// The vertex function moves the pieces of water along the paths that Art/splash.cpp computed. Splash.cs has the same numbers.
// Position: a corner of a square and the number of the piece. Instance: seconds since the hit, how big a piece is, a number
// of its own for each splash, and how much of it is left.
// Picture: a column for each piece and a row for each tenth of a second. The upper half has the high bytes of the place and
// how closed the water is there, the lower half has the low bytes and the light from above.
const float WIDE = 2048., KEYS = 46., BLOCKS = 12.;

void vertex(inout Vertex v, VertexInput i) {
    float n = floor(i.local.z + .5), block = floor(n / WIDE), x = (n - block * WIDE + .5) / WIDE;
    float k = clamp(i.instance.x * 10., 0., KEYS - 1.01), first = floor(k), part = k - first;
    float rows = BLOCKS * KEYS * 2., y = block * KEYS + first + .5, half0 = BLOCKS * KEYS;
    vec4 a = textureLod(paths, vec2(x, y / rows), 0.), b = textureLod(paths, vec2(x, (y + 1.) / rows), 0.);
    vec4 c = textureLod(paths, vec2(x, (y + half0) / rows), 0.), d = textureLod(paths, vec2(x, (y + 1. + half0) / rows), 0.);
    vec3 from = (a.xyz * 255. * 256. + c.xyz * 255.) / 65536. * 128. - vec3(64., 20., 64.), to = (b.xyz * 255. * 256. + d.xyz * 255.) / 65536. * 128. - vec3(64., 20., 64.);
    float closed = mix(a.w, b.w, part), light = mix(c.w, d.w, part);
    vec3 middle = (i.transform * vec4(mix(from, to, part), 1.)).xyz, speed = mat3(i.transform) * (to - from) * 10.;
    float big = length(i.transform[1].xyz), h1 = hash21(vec2(n * .137, 3.7)), h2 = hash21(vec2(n * .271, 9.1)), h3 = hash21(vec2(n * .093, i.instance.z + 5.3));
    vec3 view = i.eye - middle;
    float far = length(view);
    view /= max(far, .001);
    // It lies along its way over the picture. Slow water lies anyhow.
    vec3 side = normalize(cross(view, vec3(0., 1., .02))), up = cross(side, view);
    float turn = h3 * 6.2831853;
    vec3 way = speed - view * dot(speed, view);
    float fast = length(way);
    vec3 along = normalize(way + (side * cos(turn) + up * sin(turn)) * 2.5), across = cross(along, view);
    // Closed water hides what is behind it, thin water spreads out, and a few pieces are mist.
    float mist = step(.94, h1) * smoothstep(.72, .55, closed) * step(.16, closed);
    float size = mix(mix(.62, 1.15, smoothstep(.05, .45, closed)) * (.70 + .75 * h2) * mix(1., i.instance.y, smoothstep(.1, .5, closed)), 6.5, mist) * big;
    float pull = 1. + min(fast * .065, 1.7) * (1. - closed * .6) * (1. - mist);
    float show = smoothstep(.02, .10, closed) * i.instance.w;
    // Water right before the eye would hide everything, so only a few drops of it fly by.
    if (show <= .004 || fract(h2 * 7.13 + h1) > smoothstep(1., 10., far) * .92 + .08) size = 0.;
    v.position = middle + (across * i.local.x + along * (i.local.y * pull)) * size;
    v.normal = along;
    if (size <= 0.) {
        v.color = vec4(0.);
        return;
    }
    // The simulation knows how much light gets there. Each piece differs a little, so that a wall of water has a face.
    float open = clamp((light * light * .5 + light * .5) * (.72 + .56 * h2), 0., 1.);
    vec3 round, haze, behind, strike;
    weather(-view, round, haze, behind, strike);
    vec3 lit = round * (.50 + 2.6 * open) + behind * (.30 + .70 * open) + strike * (.14 + .95 * open) + lamps(middle, i.eye, .25 + .75 * open) * (.24 + .76 * open);
    // Closed water is green inside, and air makes it white.
    lit *= mix(vec3(.52, .68, .68), vec3(.94, .98, 1.), clamp(.25 + open * .9 + (1. - closed) * .5, 0., 1.));
    lit = mix(lit, haze, 1. - exp(-far * .0006 * (1. + mood.y)));
    // How closed it is, how much of it is left and which picture it gets share one number.
    v.color = vec4(lit, floor((mist > .5 ? 0. : .02 + .98 * closed) * 63. + .5) + floor(show * 63. + .5) * 64. + floor(h3 * 255.) * 4096.);
}
#endif
#endif

#ifdef MATERIAL_VEIL
// Instance: the place of the blow and the seconds since. Data: the way the ship goes along X and Z, nothing, and how strong it is.
// Fine water on its way aft over the whole ship.
float veil(vec3 p, vec3 from, float t, vec4 how, float seed) {
    vec3 q = p - from;
    float gone = -dot(q.xz, how.xy), front = 60. * max(t - .25, 0.);
    float k = max(gone, 0.) / max(front, 1.);
    if (k > 1. || gone < -12.) return 0.;
    float side = dot(q.xz, vec2(-how.y, how.x)), high = q.y - (11. + 9. * k);
    float shape = exp(-high * high / (70. + 90. * k) - side * side / (240. + 260. * k)) * smoothstep(1., .82, k) * smoothstep(-12., 6., gone);
    if (shape < .02) return 0.;
    float rush = gone - 62. * t;
    float a = texture(billows, vec3(rush * .0065, p.y * .030, side * .030) + seed).r, b = texture(billows, vec3(rush * .021, p.y * .11, side * .11) - seed).g;
    return shape * smoothstep(.34, .95, a * .62 + b * .5) * .050 * how.w * smoothstep(8., 70., front) * exp(-max(t - 2.8, 0.) * 1.5);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 eye = cameraPosition(), d = -i.view, from = i.instance.xyz;
    vec4 how = i.data;
    float t = i.instance.w, seed = fract(from.x * .137 + from.z * .291);
    // Only from the front of the veil back to the bow.
    float t0 = .4, t1 = min(sceneDistance(i.screen), 220.), at0 = -dot(eye.xz - from.xz, how.xy), run = -dot(d.xz, how.xy), front = 60. * max(t - .25, 0.);
    if (abs(run) > .001) {
        float ka = (front - at0) / run, kb = (-12. - at0) / run;
        t0 = max(t0, min(ka, kb));
        t1 = min(t1, max(ka, kb));
    } else if (at0 > front) discard;
    if (t1 <= t0) discard;
    const int STEPS = 14;
    float leap = (t1 - t0) / float(STEPS), left = 1.;
    float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + i.time * 7.31);
    vec3 round, haze, behind, strike, sum = vec3(0.);
    weather(d, round, haze, behind, strike);
    for (int n = 0; n < STEPS && left > .02; n++) {
        float at = t0 + (float(n) + .25 + .5 * jitter) * leap;
        vec3 p = eye + d * at;
        float dense = veil(p, from, t, how, seed);
        if (dense < .0015) continue;
        float open = exp(-dense * leap);
        vec3 lit = (round * 2.06 + behind * .87 + strike * .87 + lamps(p, eye, .8) * .86) * vec3(.86, .91, .92);
        lit = mix(lit, haze, 1. - exp(-at * .0006 * (1. + mood.y)));
        sum += left * (1. - open) * lit;
        left *= open;
    }
    if (left > .997) discard;
    u.color = sum;
    u.alpha = 1. - left;
}
#endif
