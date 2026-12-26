// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// What people wear. The coordinates are metres on the flat cloth, so threads, patches and stains go along with every fold.
// Red of the vertex says how open a place is, green how near to the ground it hangs, blue which panel it was cut from.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    return normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y));
}
float cloud(vec2 p) { return .5 * soften(p) + .27 * soften(p * 2.1 + 7.) + .15 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
// Threads over and under each other: how high, and the slope both ways.
vec3 weave(vec2 uv, float many, float slub) {
    vec2 q = uv * many + slub * vec2(soften(uv * vec2(many * .06, many * .5)), soften(uv * vec2(many * .5, many * .06)));
    vec2 f = fract(q) - .5;
    float over = mod(floor(q.x) + floor(q.y), 2.) * 2. - 1.;
    vec2 round_ = 1. - 4. * f * f;
    return vec3(mix(round_.y, round_.x, step(0., over)), over > 0. ? -f.x * 1.6 : f.x * .4, over > 0. ? f.y * .4 : -f.y * 1.6);
}
// The hemp leaf, woven into the silk: lines of a net of triangles, each cut in three.
float leaf(vec2 p) {
    p *= vec2(1., 1.1547);
    vec2 a = vec2(p.x - .5 * p.y, p.y), c = floor(a), f = fract(a);
    float up = step(f.x + f.y, 1.);
    vec3 w = up > .5 ? vec3(1. - f.x - f.y, f.x, f.y) : vec3(f.x + f.y - 1., 1. - f.x, 1. - f.y);
    float edge = min(w.x, min(w.y, w.z));
    float inner = min(abs(w.x - w.y) + step(w.z, min(w.x, w.y)) * 0. + step(max(w.x, w.y), w.z), min(abs(w.y - w.z) + step(max(w.y, w.z), w.x), abs(w.x - w.z) + step(max(w.x, w.z), w.y)));
    return 1. - smoothstep(.02, .055, min(edge, inner * .6));
}
// A piece of other cloth sewn on by hand. Returns how much of it is here, how near its edge, and a stitch.
vec3 patch_(vec2 uv, vec2 at, vec2 half_, float turn) {
    vec2 d = uv - at;
    d = vec2(d.x * cos(turn) + d.y * sin(turn), d.y * cos(turn) - d.x * sin(turn));
    d += .0022 * (vec2(soften(uv * 60.), soften(uv * 60. + 9.)) - .5);
    vec2 e = half_ - abs(d);
    float in_ = min(e.x, e.y), run = e.x < e.y ? d.y : d.x;
    float dash = smoothstep(.0009, .0004, abs(in_ - .0045)) * step(.42, fract(run / .0062));
    // Rows of small stitches hold it all over.
    float row = smoothstep(.0008, .0004, abs(fract(d.y / .0105) - .5) * .0105) * step(.45, fract(d.x / .0068 + .5 * floor(d.y / .0105))) * step(.009, in_);
    return vec3(smoothstep(-.0004, .0004, in_), smoothstep(.006, 0., abs(in_)), max(dash, row));
}

void detailed(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    float open = i.color.r, low = i.color.g, panel = floor(i.color.b * 5. + .5);
    float far = distance(i.position, cameraPosition()), near = 1. - smoothstep(.5, 2.2, far), close = 1. - smoothstep(.25, .9, far);
    float big = cloud(uv * 5. + panel * 13.), mid = cloud(uv * 23. + panel * 5.), fine = soften(uv * 420.);
    vec3 c = tone.rgb;
    float rough = tone.w;
    vec2 slope = vec2(0.);
#ifdef MATERIAL_SILK
    // It was white once. Forty years in a chest and three in a den have made it the colour of old teeth.
    c *= mix(vec3(.80, .70, .53), vec3(1.06, 1.05, 1.03), smoothstep(.25, .68, big));
    c *= .93 + .14 * mid;
    float leaves = leaf(uv / .036);
    rough = mix(tone.w, tone.w - .17, leaves);
    c *= 1. + .055 * leaves;
    vec3 t = weave(uv, 1500., .8);
    slope += t.yz * .16 * close + leaves * near * vec2(.05, -.04);
    // Water has stood in it and left rims.
    float stain = cloud(uv * 7.3 + 41. + panel * 3.), rim = smoothstep(.035, .0, abs(stain - .60)), pool = smoothstep(.60, .66, stain);
    c = mix(c, c * vec3(.74, .60, .42), .55 * rim + .28 * pool);
    // Mended: hemp, a piece of somebody's blue, a piece of the lining.
    vec3 p = vec3(0.), q = vec3(0.), r = vec3(0.);
    if (panel == 2.) { p = patch_(uv, vec2(.115, .660), vec2(.046, .038), .06); q = patch_(uv, vec2(.205, .775), vec2(.030, .042), -.10); }
    if (panel == 1.) { p = patch_(uv, vec2(-.150, .640), vec2(.040, .050), -.05); }
    if (panel == 4.) { r = patch_(uv, vec2(.505, .305), vec2(.040, .032), .08); q = patch_(uv, vec2(-.520, .245), vec2(.034, .027), -.12); }
    if (panel == 0.) { p = patch_(uv, vec2(.100, .520), vec2(.050, .036), .04); q = patch_(uv, vec2(-.130, .880), vec2(.038, .048), -.06); }
    vec3 hemp = vec3(.335, .262, .165) * (.80 + .4 * mid), blue = vec3(.040, .062, .115) * (.6 + 1.1 * mid), lining = vec3(.26, .085, .065) * (.7 + .5 * mid);
    float all = max(p.x, max(q.x, r.x));
    vec3 coarse = weave(uv, 620., 1.2);
    c = mix(c, hemp * (.75 + .4 * coarse.x * near + .3 * (1. - near)), p.x);
    c = mix(c, blue * (.75 + .4 * coarse.x * near + .3 * (1. - near)), q.x);
    c = mix(c, lining, r.x);
    slope += coarse.yz * .30 * near * max(p.x, q.x);
    rough = mix(rough, .86, max(p.x, q.x));
    vec3 edges = p + q + r;
    c *= 1. - .35 * edges.y;
    c = mix(c, vec3(.52, .46, .36), edges.z * .85 * all);
    slope += vec2(.35, .35) * edges.y * near * (soften(uv * 300.) - .3);
    // The hem has walked through mud, and washing took out most of it.
    float mud = smoothstep(.52, 1.05, low + .5 * (big - .45) + .22 * (mid - .5));
    c = mix(c, vec3(.150, .098, .055) * (.7 + .6 * mid), mud * .82);
    rough = mix(rough, .92, mud);
#endif
#ifdef MATERIAL_ROBE
    // Everyday clothes. cut.x chooses the pattern: 0 plain, 1 stripes, 2 checks, 3 hemp leaves, 4 small splashes, as they come out when the yarn is tied before dyeing.
    // cut.y is its size in metres, cut.z how worn the cloth is, and cut.w shows the leaves only as a shine.
    float worn_ = cut.z, much = 0.;
    vec2 at_ = uv + .0006 * vec2(soften(uv * 220.), soften(uv * 220. + 5.));
    if (cut.x > .5 && cut.x < 1.5) { float w = abs(fract(at_.x / cut.y) - .5); much = smoothstep(.17, .13, w) * .75 + smoothstep(.035, .02, abs(w - .30)); }
    if (cut.x > 1.5 && cut.x < 2.5) { vec2 w = step(.5, fract(at_ / cut.y)); much = .5 * (w.x + w.y); }
    if (cut.x > 2.5 && cut.x < 3.5) much = leaf(at_ / cut.y);
    if (cut.x > 3.5) { vec2 q = at_ / cut.y; q.x += .5 * mod(floor(q.y), 2.); vec2 f = fract(q) - .5; f *= 1. + .8 * (soften(floor(q) * 7.3) - .5); much = max(smoothstep(.16, .06, abs(f.x)) * smoothstep(.34, .22, abs(f.y)), smoothstep(.16, .06, abs(f.y)) * smoothstep(.34, .22, abs(f.x))) * (.6 + .5 * soften(uv * 900.)); }
    // A pattern finer than the dots of the picture becomes one colour.
    float foot = (length(dFdx(at_)) + length(dFdy(at_))) / max(cut.y, .001);
    much = mix(much, cut.x < 1.5 ? .30 : cut.x < 2.5 ? .5 : .22, smoothstep(.30, .95, foot) * step(.5, cut.x));
    c = mix(c, other.rgb, much * (1. - cut.w));
    rough = mix(rough, rough - .17, much * cut.w);
    c *= .84 + .32 * mid;
    // Washed a hundred times: paler where it rubs, on shoulders, knees and hems.
    float rub = smoothstep(.42, .75, big + .35 * open - .2) * worn_;
    c = mix(c, vec3(dot(c, vec3(.33))) * 1.6 + .035, .5 * rub);
    vec3 t = weave(uv, 760., 1.1);
    slope += t.yz * .26 * close;
    c *= mix(1., .86 + .18 * t.x, near);
    float mud = smoothstep(.62, 1.05, low + .5 * (big - .45) + .22 * (mid - .5)) * worn_;
    c = mix(c, vec3(.110, .075, .045), mud * .7);
#endif
#ifdef MATERIAL_BELT
    // Indigo cotton with a woven rib, pale where it was folded for years.
    vec3 t = weave(uv, 900., .8);
    float rib = sin(uv.y * 1500.);
    slope += t.yz * .22 * close + vec2(0., rib * .10 * near);
    c *= .62 + .75 * mid + .10 * rib * near;
    float stripe = smoothstep(.0012, .0006, abs(abs(uv.y - .057) - .034));
    c = mix(c, vec3(.36, .33, .27), stripe * .75);
    c = mix(c, vec3(.13, .15, .19), .55 * smoothstep(.52, .75, cloud(uv * vec2(9., 60.))));
#endif
#ifdef MATERIAL_CORD
    // Silk braided flat.
    float turn = sin((uv.x * 2. + uv.y) * 900.) * sin((uv.x * 2. - uv.y) * 900.);
    slope += vec2(turn * .25 * near);
    c *= .75 + .35 * turn * near + .3 * mid;
#endif
#ifdef MATERIAL_COTTON
    vec3 t = weave(uv, 800., 1.);
    if (panel > 4.5) {
        // The collar below the collar: soft cloth laid double, pulled into long folds, and in the shade of what lies over it.
        float run = uv.x * 34. + fract(uv.y) * 46. + 1.6 * soften(uv * vec2(17., 40.)), fold = sin(run) + .5 * sin(run * 2.3 + 1.);
        slope += vec2(cos(run) + .6 * cos(run * 2.3 + 1.), .5 * cos(run)) * .30;
        c = (c * 1.5 + .035) * vec3(.80, .70, .56) * (.78 + .18 * fold);
        open *= .80;
    }
    slope += t.yz * .22 * near;
    c *= .90 + .20 * mid;
    c = mix(c, vec3(.19, .135, .085), .75 * smoothstep(.55, .95, low + .7 * (big - .4)));
#endif
#if defined(MATERIAL_ROBE) || defined(MATERIAL_SILK)
    // Creases that stay where an arm bends, deep on the sleeves and faint elsewhere.
    float crease = panel > 2.5 && panel < 4.5 ? 1. : panel > 4.5 ? 0. : .35;
    if (crease > 0.) {
        const float e = .0025;
        vec3 h;
        for (int k = 0; k < 3; k++) {
            vec2 q = uv + vec2(k == 1 ? e : 0., k == 2 ? e : 0.);
            q += .05 * vec2(soften(q * 7. + panel), soften(q * 7. + 5.));
            float f = soften(vec2(q.x * 26., q.y * 8.) + panel * 3.) * .7 + .3 * soften(vec2(q.x * 55. + 3., q.y * 17.));
            f = 1. - abs(2. * f - 1.);
            h[k] = f * f * f;
        }
        crease *= smoothstep(.35, .62, cloud(uv * 6. + panel * 7.));
        slope += (h.yz - h.x) / e * .0042 * crease;
        c *= 1. - .16 * crease * (1. - h.x) * .8;
    }
    // The collar is a band of its own: a seam along both edges, and doubled cloth between them.
    if (panel > 4.5) {
        float run = fract(uv.y) * 1.;
        float seam = smoothstep(.0035, .0010, abs(run - .0075));
        c *= 1. - .30 * seam;
        slope += vec2(0., .35 * seam * near);
    }
#endif
    // Light goes in between the folds and comes out warmer.
    s.baseColor = c * mix(vec3(.60, .50, .42), vec3(1.), smoothstep(0., .7, open));
    // One sees both sides of cloth.
    vec3 n = dot(i.normal, cameraPosition() - i.position) < 0. ? -i.normal : i.normal;
    s.normal = bent(n, i.position, uv, slope);
    s.roughness = clamp(rough + .06 * (fine - .5), .2, 1.);
    s.metallic = 0.;
    s.occlusion = mix(.10, 1., open);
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
