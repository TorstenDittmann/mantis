// A course of relief on a flat wall. The wall is a plane, and the depth is found here: the eye's ray goes down into the cut until it meets stone, and
// from there another ray climbs toward each torch, so that figures throw shadows on the ground that they stand on.
// UV is in metres, U to the right as you look at the wall, V up from the lower edge of the course.
//   course  first row, metres to shift by, how many rows follow each other, how deep a cut may be compared to two inches
//   finish  1 with the photographed stone, metres of its repeat, how much paint is left, how much is imitation
//   sheetsize  how many courses a row of the sheet is long, how many rows it has, and the margins at the sides and above and below, in courses
// The sheet has rows of courses, eight of eight if nothing else is said. Its first picture holds slopes, its second height, openness and paint.
// Globals: stirs is a place where the carving wakes and how much, swing moves the torches for the shadows alone, and carries the time.
const float COURSE = .9144, DEEP = .055;

// Where a point of the wall lies on the sheet.
vec2 at(vec2 p) {
    // A wall may be several courses high. Each one tells something else.
    float k = max(0., floor(p.y / COURSE - .0005)); p.y -= k * COURSE;
    float u = p.x / COURSE + course.y + k * 2.6, run = floor(u / sheetsize.x), row = course.x + mod(run + k, course.z);
    return vec2((fract(u / sheetsize.x) * sheetsize.x + sheetsize.z) / (sheetsize.x + 2. * sheetsize.z), (row + (1. - clamp(p.y / COURSE, .004, .996) + sheetsize.w) / (1. + 2. * sheetsize.w)) / sheetsize.y);
}
float high(vec2 p, vec2 gx, vec2 gy) { return textureGrad(cutdeep, at(p), gx, gy).r; }

// How much of a lamp arrives at a point in the cut, and how strongly it would shine there.
vec2 reach(vec4 lamp, vec3 p, vec2 uv, float h, mat3 wall, vec3 n, vec2 gx, vec2 gy, float jitter, float deep) {
    vec3 to = lamp.xyz - p; float far = length(to); to /= max(far, .01);
    float power = lamp.w * max(dot(n, to), 0.) / max(far * far, .05);
    vec3 l = to * wall;
    if (lamp.w <= 0. || l.z <= .01) return vec2(0.);
    // From the point up to where the ray leaves the wall.
    vec2 way = l.xy / max(l.z, .06) * deep * (1. - h);
    float open = 1.;
    int steps = sheetsize.z > 0. ? 26 : 14;
    for (int k = 0; k < steps; k++) {
        float t = (float(k) + jitter) / float(steps);
        float over = high(uv + way * t, gx, gy) - (h + (1. - h) * t);
        open = min(open, 1. - smoothstep(.0, .05 + .16 * t, over - .015));
    }
    return vec2(power, power * open);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), side = normalize(cross(vec3(0., 1., 0.), n)), up = cross(n, side);
    mat3 wall = mat3(side, up, n);
    vec2 uv = i.uv, sheet = vec2(1. / (sheetsize.x + 2. * sheetsize.z), -1. / (sheetsize.y * (1. + 2. * sheetsize.w))) / COURSE, gx = dFdx(uv) * sheet, gy = dFdy(uv) * sheet;
    vec3 eye = i.view * wall; float far = distance(cameraPosition(), i.position), woken = stirs.w * (1. - smoothstep(.3, 1.9, distance(stirs.xyz, i.position))), deep = DEEP * course.w * (1. + 1.4 * woken) * mix(1., 1.03 * mix(.45, 1., smoothstep(.12, .75, eye.z)), step(.0001, sheetsize.z));
    float jitter = hash21(gl_FragCoord.xy);

    // Down the ray in steps, more of them the flatter it comes, then two cuts between the last two.
    uv += woken * .030 * vec2(sin(i.uv.y * 8. + swing.w * 2.1) + .5 * sin(i.uv.x * 5. - swing.w * 1.3), .7 * sin(i.uv.x * 6.5 + swing.w * 1.7));
    vec2 p = uv; float h = 1.;
    if (far < 26.) {
        vec2 way = -eye.xy / max(eye.z, .10) * deep; float count = floor(mix(sheetsize.z > 0. ? 72. : 44., 14., clamp(eye.z, 0., 1.)) * (far < 9. ? 1. : .5)), last = 0., before = 0.;
        for (float k = 1.; k <= count; k += 1.) {
            float t = k / count, gap = (1. - t) - high(uv + way * t, gx, gy);
            if (gap <= 0.) { float a = last, b = t; for (int j = 0; j < 4; j++) { float m = .5 * (a + b); if ((1. - m) - high(uv + way * m, gx, gy) > 0.) a = m; else b = m; } last = .5 * (a + b); break; }
            last = t;
        }
        p = uv + way * last; h = 1. - last;
    }
    vec2 q = at(p); vec2 tilt = textureGrad(cutface, q, gx, gy).rg * 2. - 1.; vec4 data = textureGrad(cutdeep, q, gx, gy);

    // The stone itself, with the marks of the chisel in the ground of the pictures and sand in the pores.
    vec3 tone = s.baseColor; vec2 grit = vec2(0.); float close = 1. - smoothstep(2., 7., far), fine = step(.0001, sheetsize.z), sheen = 0.;
    if (fine > .5) {
        // The one band that bears to be seen from close by: dark, dense stone with veins and shells in it. Its figures were rubbed until they shone,
        // and hands or worse have passed over them since; water ran down from the rim and left lime; in the cuts there is still a little of the paint.
        vec2 bent = p + .10 * vec2(noise2(p * 2.3 + 3.), noise2(p * 2.3 + 9.)); float cloud = noise2(bent * vec2(1.6, 4.)) * .6 + noise2(bent * vec2(5., 13.)) * .4, speck = noise2(p * 240.), up = smoothstep(.25, .9, data.r);
        tone *= mix(vec3(.20, .245, .25), vec3(.44, .42, .35), cloud) * (.86 + .28 * speck * close);
        float vein = abs(noise2(bent * 3.7 + 20.) + .35 * noise2(bent * 11. + 4.) - .68); tone = mix(tone, s.baseColor * vec3(1.15, 1.10, .98), .40 * smoothstep(.012, .002, vein) * smoothstep(.45, .65, noise2(p * 1.3 + 60.)));
        vec2 shell = p * 31., home = floor(shell), off = fract(shell) - .5 - .5 * (vec2(hash21(home), hash21(home + 3.)) - .5); float curl = length(off * vec2(1., 1.7)); tone = mix(tone, s.baseColor * 1.15, step(.93, hash21(home + 11.)) * smoothstep(.20, .16, curl) * (.35 + .4 * smoothstep(.03, .0, abs(curl - .10))));
        sheen = up * (.55 + .45 * noise2(p * 6. + 30.)); tone *= mix(.72, 1.18, up); float rust = smoothstep(.52, .80, noise2(p * 1.1 + 40.) * .7 + noise2(p * 9. + 2.) * .3); tone = mix(tone, tone * vec3(1.35, .92, .58), rust * .8);
       
        float run = noise2(vec2((p.x + .012 * noise2(p * 9.)) * 74., p.y * .7 + 4.)) * .75 * smoothstep(.45, .75, noise2(vec2(p.x * 4. + 9., 2.))); run = smoothstep(.36, .60, run + .20 * p.y / COURSE - .06); tone = mix(tone, vec3(.52, .50, .44) * (.8 + .4 * speck), run * .26 * (.6 + .4 * noise2(p * 14.)) * (1. - .5 * up)); sheen *= 1. - run;
        float hue = noise2(uv * 1.5 + 5.), keep = data.b * (1. - run); tone = mix(tone, mix(vec3(.17, .030, .018), mix(vec3(.026, .080, .072), vec3(.25, .14, .030), smoothstep(.54, .56, hue)), smoothstep(.39, .41, hue)) * (.5 + speck), keep * .8); sheen *= 1. - keep * .8;
        grit = vec2(noise2(p * 240. + vec2(.8, 0.)) - speck, noise2(p * 240. + vec2(0., .8)) - speck) * .16 * close * (1. - .8 * sheen);
    } else if (finish.x > .5) {
        vec2 r = p / finish.y; vec2 rx = dFdx(uv) / finish.y, ry = dFdy(uv) / finish.y;
        tone *= textureGrad(rockhue, r, rx, ry).rgb; grit = (textureGrad(rockgrit, r, rx, ry).rg * 2. - 1.) * .8;
    } else {
        float a = noise2(p * 3.1), b = noise2(p * 23.), c = noise2(p * 170.);
        tone *= .34 + .16 * a + .09 * b + .05 * c * close; float e = .004; grit = vec2(noise2(p * 170. + vec2(e * 170., 0.)) - c, noise2(p * 170. + vec2(0., e * 170.)) - c) * .5 * close;
    }
    float low = 1. - smoothstep(.02, .30, data.r);
    vec2 peck = p * 118.; vec2 cell = floor(peck), f = fract(peck) - .5 - .3 * (vec2(hash21(cell), hash21(cell + 7.)) - .5); float pit = 1. - smoothstep(.10, .42, length(f)); grit += f * pit * low * close * .85 * (1. - fine);
    vec3 bump = normalize(vec3(tilt * (.6 + .4 * course.w) + grit, sqrt(max(.04, 1. - dot(tilt, tilt)))));
    s.normal = normalize(wall * bump);

    // Dust of ages lies light on what looks up, dirt stays in the cuts.
    float open = data.g; tone *= mix(.42, 1.06, open); tone = mix(tone, tone * vec3(1.16, 1.13, 1.08) + .012, smoothstep(.25, .8, bump.y) * .55);

    vec3 point = i.position - i.view * 0. + side * (p.x - uv.x) + up * (p.y - uv.y) - n * deep * (1. - h);
    vec2 a = reach(vec4(lampone.xyz + swing.xyz * woken, lampone.w), point, p, h, wall, s.normal, gx, gy, jitter, deep), b = reach(vec4(lamptwo.xyz + swing.xyz * woken, lamptwo.w), point, p, h, wall, s.normal, gx, gy, jitter, deep);
    // Old paint comes back into the stone.
    if (woken > 0.) { float hue = noise2(uv * 2.2 + 5.); vec3 paint = mix(vec3(.62, .20, .10), mix(vec3(.13, .34, .30), vec3(.66, .46, .14), smoothstep(.5, .7, hue)), smoothstep(.3, .5, hue)); tone = mix(tone, paint * (.35 + dot(tone, vec3(1.4))), woken * .75 * smoothstep(.12, .5, data.r)); }
    float all = a.x + b.x; if (all > 0.) { float lit = (a.y + b.y + all * mix(.015, .055 * open, fine)) / all; tone *= lit; s.specular *= lit; }

    s.baseColor = tone; s.roughness = mix(.92, .74, smoothstep(.55, .95, data.r) * open); if (fine > .5) s.roughness = mix(.88, .36, sheen); s.occlusion = open; s.specular *= mix(.6, 1.3, sheen);

    // The alpha of the vertex says how much light comes down into the joint around a stone. It is not a hole: without the last line the sky shone through.
    float joint = smoothstep(.15, .95, i.color.a); s.baseColor *= mix(.25, 1., joint); s.specular *= joint; s.occlusion *= joint;
    s.alpha = 1.;
}
