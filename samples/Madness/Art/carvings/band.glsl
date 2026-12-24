// A course of relief on a flat wall. The wall is a plane, and the depth is found here: the eye's ray goes down into the cut until it meets stone, and
// from there another ray climbs toward each torch, so that figures throw shadows on the ground that they stand on.
// UV is in metres, U to the right as you look at the wall, V up from the lower edge of the course.
//   course  first row, metres to shift by, how many rows follow each other, how deep a cut may be compared to two inches
//   finish  1 with the photographed stone, metres of its repeat, how much paint is left, how much is imitation
// The sheet has eight rows of 8 x 1 courses. Its first picture holds slopes, its second height, openness and paint.
// Globals: stirs is a place where the carving wakes and how much, swing moves the torches for the shadows alone, and carries the time.
const float COURSE = .9144, DEEP = .055;

// Where a point of the wall lies on the sheet.
vec2 at(vec2 p) {
    float u = p.x / COURSE + course.y, run = floor(u / 8.), row = course.x + mod(run, course.z);
    return vec2(fract(u / 8.), (row + 1. - clamp(p.y / COURSE, .004, .996)) / 8.);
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
    for (int k = 0; k < 14; k++) {
        float t = (float(k) + jitter) / 14.;
        float over = high(uv + way * t, gx, gy) - (h + (1. - h) * t);
        open = min(open, 1. - smoothstep(.0, .05 + .16 * t, over - .015));
    }
    return vec2(power, power * open);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), side = normalize(cross(vec3(0., 1., 0.), n)), up = cross(n, side);
    mat3 wall = mat3(side, up, n);
    vec2 uv = i.uv, sheet = vec2(1. / (8. * COURSE), -1. / (8. * COURSE)), gx = dFdx(uv) * sheet, gy = dFdy(uv) * sheet;
    vec3 eye = i.view * wall; float far = distance(cameraPosition(), i.position), woken = stirs.w * (1. - smoothstep(.3, 1.9, distance(stirs.xyz, i.position))), deep = DEEP * course.w * (1. + 1.4 * woken);
    float jitter = hash21(gl_FragCoord.xy);

    // Down the ray in steps, more of them the flatter it comes, then two cuts between the last two.
    uv += woken * .030 * vec2(sin(i.uv.y * 8. + swing.w * 2.1) + .5 * sin(i.uv.x * 5. - swing.w * 1.3), .7 * sin(i.uv.x * 6.5 + swing.w * 1.7));
    vec2 p = uv; float h = 1.;
    if (far < 26.) {
        vec2 way = -eye.xy / max(eye.z, .10) * deep; float count = floor(mix(44., 14., clamp(eye.z, 0., 1.)) * (far < 9. ? 1. : .5)), last = 0., before = 0.;
        for (float k = 1.; k <= count; k += 1.) {
            float t = k / count, gap = (1. - t) - high(uv + way * t, gx, gy);
            if (gap <= 0.) { float a = last, b = t; for (int j = 0; j < 4; j++) { float m = .5 * (a + b); if ((1. - m) - high(uv + way * m, gx, gy) > 0.) a = m; else b = m; } last = .5 * (a + b); break; }
            last = t;
        }
        p = uv + way * last; h = 1. - last;
    }
    vec2 q = at(p); vec2 tilt = textureGrad(cutface, q, gx, gy).rg * 2. - 1.; vec4 data = textureGrad(cutdeep, q, gx, gy);

    // The stone itself, with the marks of the chisel in the ground of the pictures and sand in the pores.
    vec3 tone = s.baseColor; vec2 grit = vec2(0.); float close = 1. - smoothstep(2., 7., far);
    if (finish.x > .5) {
        vec2 r = p / finish.y; vec2 rx = dFdx(uv) / finish.y, ry = dFdy(uv) / finish.y;
        tone *= textureGrad(rockhue, r, rx, ry).rgb; grit = (textureGrad(rockgrit, r, rx, ry).rg * 2. - 1.) * .8;
    } else {
        float a = noise2(p * 3.1), b = noise2(p * 23.), c = noise2(p * 170.);
        tone *= .72 + .30 * a + .16 * b + .10 * c * close; float e = .004; grit = vec2(noise2(p * 170. + vec2(e * 170., 0.)) - c, noise2(p * 170. + vec2(0., e * 170.)) - c) * .5 * close;
    }
    float low = 1. - smoothstep(.02, .30, data.r);
    vec2 peck = p * 118.; vec2 cell = floor(peck), f = fract(peck) - .5 - .3 * (vec2(hash21(cell), hash21(cell + 7.)) - .5); float pit = 1. - smoothstep(.10, .42, length(f)); grit += f * pit * low * close * .85;
    vec3 bump = normalize(vec3(tilt * (.6 + .4 * course.w) + grit, sqrt(max(.04, 1. - dot(tilt, tilt)))));
    s.normal = normalize(wall * bump);

    // Dust of ages lies light on what looks up, dirt stays in the cuts.
    float open = data.g; tone *= mix(.42, 1.06, open); tone = mix(tone, tone * vec3(1.16, 1.13, 1.08) + .012, smoothstep(.25, .8, bump.y) * .55);

    vec3 point = i.position - i.view * 0. + side * (p.x - uv.x) + up * (p.y - uv.y) - n * deep * (1. - h);
    vec2 a = reach(vec4(lampone.xyz + swing.xyz * woken, lampone.w), point, p, h, wall, s.normal, gx, gy, jitter, deep), b = reach(vec4(lamptwo.xyz + swing.xyz * woken, lamptwo.w), point, p, h, wall, s.normal, gx, gy, jitter, deep);
    // Old paint comes back into the stone.
    if (woken > 0.) { float hue = noise2(uv * 2.2 + 5.); vec3 paint = mix(vec3(.62, .20, .10), mix(vec3(.13, .34, .30), vec3(.66, .46, .14), smoothstep(.5, .7, hue)), smoothstep(.3, .5, hue)); tone = mix(tone, paint * (.35 + dot(tone, vec3(1.4))), woken * .75 * smoothstep(.12, .5, data.r)); }
    float all = a.x + b.x; if (all > 0.) { float lit = (a.y + b.y + all * .015) / all; tone *= lit; s.specular *= lit; }

    s.baseColor = tone; s.roughness = mix(.92, .74, smoothstep(.55, .95, data.r) * open); s.occlusion = open; s.specular *= .6;
}
