// The newest panels, on a piece of rock that something has made smooth. The wall is a plane, and the depth is found here, as in band.glsl: the eye's ray goes
// down into the cut, and from there another one climbs toward each torch.
// UV is in metres from the lower left corner of the picture. Outside of 2.4 by 1.5 metres there is only the smooth rock.
//   panel   which of the three, how fresh its stone is, 1 for the dust that lies on the ground, metres of a repeat of the rock
// cutface holds slopes. cutdeep holds height, openness, and where the stone is newly broken.
const vec2 SIZE = vec2(2.4, 1.5);
const float DEEP = .06, WALL = .9412;

vec2 at(vec2 p) { vec2 q = clamp(p / SIZE, vec2(.004), vec2(.996)); return vec2(q.x, (panel.x + 1. - q.y) / 3.); }
float within(vec2 p) { vec2 q = step(vec2(.012), p) * step(p, SIZE - .012); return q.x * q.y; }
float high(vec2 p, vec2 gx, vec2 gy) { return mix(WALL, textureGrad(cutdeep, at(p), gx, gy).r, within(p)); }

float reach(vec4 lamp, vec3 p, vec2 uv, float h, mat3 wall, vec2 gx, vec2 gy, float jitter) {
    vec3 l = normalize(lamp.xyz - p) * wall;
    if (l.z <= .01) return 0.;
    vec2 way = l.xy / max(l.z, .08) * DEEP * (1. - h);
    float open = 1.;
    for (int k = 0; k < 16; k++) { float t = (float(k) + jitter) / 16.; open = min(open, 1. - smoothstep(0., .06 + .14 * t, high(uv + way * t, gx, gy) - (h + (1. - h) * t) - .015)); }
    return open;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), side = normalize(cross(vec3(0., 1., 0.), n)), up = cross(n, side);
    mat3 wall = mat3(side, up, n);
    vec2 uv = i.uv;
    float far = distance(cameraPosition(), i.position), close = 1. - smoothstep(2., 7., far), jitter = hash21(gl_FragCoord.xy);
    if (panel.z > .5) {
        // What has fallen out of the cuts: flour, with splinters in it. It thins out over the floor, and the grain of the stone comes through it.
        float c = noise2(uv * 210.), d = noise2(uv * 9.) * .6 + noise2(uv * 31.) * .4, chip = smoothstep(.80, .90, noise2(uv * 70. + 9.)) * smoothstep(.35, .7, noise2(uv * 13. + 3.));
        s.baseColor = mix(vec3(.118, .124, .124), vec3(.050, .055, .058), chip * .6) * (.66 + .18 * c + .50 * d);
        float thick = i.color.r + (noise2(uv * 11.) - .5) * .30 * (1. - i.color.r) + (noise2(uv * 170.) - .5) * .26 * (1. - i.color.r) - .10; s.alpha = smoothstep(.06, .50, thick) * step(.004, i.color.r); s.roughness = .96; s.specular *= .4;
        s.normal = normalize(n + (side * (noise2(uv * 210. + vec2(.7, 0.)) - c) + up * (noise2(uv * 210. + vec2(0., .7)) - c)) * .38 * close);
        return;
    }
    vec2 gx = dFdx(uv) / SIZE * vec2(1., -1. / 3.), gy = dFdy(uv) / SIZE * vec2(1., -1. / 3.);
    vec3 eye = i.view * wall;
    vec2 p = uv; float h = WALL;
    if (far < 22.) {
        vec2 way = -eye.xy / max(eye.z, .12) * DEEP; float count = floor(mix(48., 14., clamp(eye.z, 0., 1.))), last = 0.;
        for (float k = 1.; k <= count; k += 1.) {
            float t = k / count, gap = (1. - t) - high(uv + way * t, gx, gy);
            if (gap <= 0.) { float a = last, b = t; for (int j = 0; j < 4; j++) { float m = .5 * (a + b); if ((1. - m) - high(uv + way * m, gx, gy) > 0.) a = m; else b = m; } last = .5 * (a + b); break; }
            last = t;
        }
        p = uv + way * last; h = 1. - last;
    }
    float in_ = within(p); vec2 q = at(p); vec2 tilt = (textureGrad(cutface, q, gx, gy).rg * 2. - 1.) * in_; vec4 data = mix(vec4(WALL, 1., 0., 1.), textureGrad(cutdeep, q, gx, gy), in_);

    // The rock, rubbed flat. A few of its beds still show.
    vec2 r = p / panel.w, rx = dFdx(uv) / panel.w, ry = dFdy(uv) / panel.w; vec3 rock = textureGrad(stone, r, rx, ry).rgb * 6.; vec2 grit = textureGrad(stonedata, r, rx, ry).rg * 2. - 1.;
    float big = noise2(p * 1.3 + 4.), c = noise2(p * 210.);
    rock = mix(vec3(dot(rock, vec3(.3, .55, .15))), rock, .35); vec3 tone = mix(vec3(.058, .064, .066), rock * .50, .26) * (.55 + .6 * big) * (.86 + .28 * noise2(p * vec2(9., 70.)));
    float bruise = data.b * panel.y;

    // Flour runs down from every cut and stays wherever the stone is rough.
    float fall = 0.; for (int k = 1; k <= 5; k++) { float d = float(k) * .055 - .03 * jitter; fall = max(fall, textureGrad(cutdeep, at(p + vec2(0., d)), gx, gy).b * within(p + vec2(0., d)) * (1. - d / .32)); }
    fall *= smoothstep(.42, .78, noise2(vec2(p.x * 46., p.y * 1.6)) * .75 + .3 * noise2(p * 60.)) * panel.y * (1. - .6 * data.b);
    vec3 bump = normalize(vec3(tilt * 1.05 + grit * .12 * (1. - data.b * .5) + vec2(noise2(p * 210. + vec2(.8, 0.)) - c, noise2(p * 210. + vec2(0., .8)) - c) * mix(.12, .5, data.b) * close, 1.));
    float lies = smoothstep(.25, .75, bump.y) * bruise;
    vec3 white = vec3(.255, .268, .268) * (.78 + .32 * c + .12 * noise2(p * 40.));
    tone = mix(tone, white, clamp(bruise * .86 + lies * .3 + fall * .38, 0., 1.));
    s.normal = normalize(wall * bump);
    vec3 point = i.position + side * (p.x - uv.x) + up * (p.y - uv.y) - n * DEEP * (1. - h);
    float all = 0., got = 0.; for (int k = 0; k < 2; k++) { vec4 lamp = k == 0 ? lampone : lamptwo; vec3 to = lamp.xyz - point; float power = lamp.w * max(dot(s.normal, normalize(to)), 0.) / max(dot(to, to), .05); if (power > 0.) { all += power; got += power * reach(lamp, point, p, h, wall, gx, gy, jitter); } }
    float lit = all > 0. ? (got + all * .06 * data.g) / all : 1.;
    s.baseColor = tone * lit * mix(.45, 1., data.g); s.roughness = mix(.52 + .2 * big, .95, clamp(bruise + fall, 0., 1.)); s.specular *= lit * mix(1., .35, bruise); s.occlusion = data.g;
}
