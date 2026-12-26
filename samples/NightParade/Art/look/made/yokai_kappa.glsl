// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The kappa: skin of a toad, plates of a turtle, beak, eyes and webs. The vertex color holds where a point was when the body was built, and w what it
// is made of: 0 skin to 1 plates of the belly, 2 shell, 3 beak, 3.5 claws, 4 eye, 5 mouth, 6 web. UV: how open to the light, how thin.
//   instance: x how wet, y how much life is left in it (its water), z algae, w a number of its own
//   hide: slope in RG, how shiny in B, height in A. A tile is 16 cm.
const float TILE = 6.25;
vec4 tri(vec3 p, vec3 w, out vec3 slope) {
    vec4 a = texture(hide, p.zy), b = texture(hide, p.xz + .37), c = texture(hide, p.xy + .71); vec2 A = a.xy * 2. - 1., B = b.xy * 2. - 1., C = c.xy * 2. - 1.;
    slope = w.x * vec3(0., A.y, A.x) + w.y * vec3(B.x, 0., B.y) + w.z * vec3(C.x, C.y, 0.); return a * w.x + b * w.y + c * w.z;
}
float cloud3(vec3 p) { return .5 * (soften(p.xy + p.z * 1.7) + soften(p.zy * 1.1 + p.x * 1.3 + 9.)); }
// The seams of the shell, as KappaBody.Plates has them.
vec3 plates(vec3 q) {
    float x = abs(q.x), one = 9., two = 9., r = length(vec2(x / .196, q.y / .262));
    for (int i = 0; i < 9; i++) { bool mid = i < 5; vec2 at = mid ? vec2(0., (float(i) - 2.) * .098) : vec2(.112, -.150 + float(i - 5) * .098); vec2 o = vec2(x, q.y) - at; float d = length(vec2(o.x * (mid ? .9487 : 1.), o.y)); if (d < one) { two = one; one = d; } else two = min(two, d); }
    float around = atan(x / .196, q.y / .262) / 3.14159 * 12., side = abs(fract(around) - .5), rim = r - .82; return rim > 0. ? vec3(min(rim * .20, (.5 - side) * .058), one, rim) : vec3(min((two - one) * .5, -rim * .20), one, rim);
}
// Mud that has dried: plates with gaps between them. 1 in the gap.
float cells(vec2 p) { vec2 c = floor(p); float a = 9., b = 9.; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { vec2 o = c + vec2(i, j); vec2 h = fract(sin(vec2(dot(o, vec2(127.1, 311.7)), dot(o, vec2(269.5, 183.3)))) * 4375.5); float d = length(o + .1 + .8 * h - p); if (d < a) { b = a; a = d; } else b = min(b, d); } return 1. - smoothstep(.02, .13, b - a); }
float clay(vec3 p, vec3 w, float often) { p *= often; p += .35 * soften(p.xy * 2. + p.z); return w.x > max(w.y, w.z) ? cells(p.zy) : w.y > w.z ? cells(p.xz) : cells(p.xy); }
float mud(vec3 p, vec3 w) { vec3 q = p + .006 * vec3(soften(p.yz * 60.), soften(p.zx * 60.), soften(p.xy * 60.)); return max(clay(q, w, 48.) * smoothstep(.25, .5, soften(p.xy * 31. + p.z * 23.)), .7 * clay(q + .3, w, 125.)); }
void detailed(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; s.metallic = 0.; vec3 p = i.color.xyz; float kind = i.color.w, open = clamp(i.uv.x, 0., 1.), thin = clamp(i.uv.y, 0., 1.), life = i.instance.y, wet = clamp(i.instance.x, 0., 1.);
    vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n;
    if (kind > 3.7 && kind < 4.3) {
        // A toad's eye: gold with black veins, and a pupil that lies.
        vec2 e = p.xy; float ahead = p.z, r = length(e), a = atan(e.y, e.x); float net = soften(vec2(a * 9., r * 14.)) * .6 + soften(vec2(a * 26., r * 30.)) * .4;
        vec3 gold = mix(vec3(.36, .150, .016), vec3(.72, .43, .085), smoothstep(.25, .7, net)); gold = mix(gold, vec3(.05, .022, .008), smoothstep(.52, .70, soften(vec2(a * 17. + 3., r * 9.)) * .6 + .5 * smoothstep(.35, .75, r)));
        float slit = length(vec2(e.x * .80, e.y * (1.9 + 1.2 * abs(e.x)))), pupil = 1. - smoothstep(.30, .345, slit); vec3 c = mix(gold, vec3(.98, .72, .22), (1. - smoothstep(.02, .06, abs(slit - .37))) * .8);
        c = mix(c, vec3(.002), pupil); c = mix(c, vec3(.035, .018, .010), smoothstep(.70, .80, r) + step(ahead, 0.)); s.baseColor = mix(c, vec3(dot(c, vec3(.33))) * .5 + .06, (1. - life) * .6); s.roughness = .04; s.normal = n; s.occlusion = 1.; s.scatter = vec3(0.);
        s.emissive = gold * (1. - pupil) * smoothstep(.8, .5, r) * step(0., ahead) * .03 * life; return;
    }
    vec3 px = dFdx(p), py = dFdy(p), flat_ = normalize(cross(px, py) + 1e-12), w = pow(abs(flat_), vec3(4.)); w /= w.x + w.y + w.z;
    vec3 g1, g2; vec4 t1 = tri(p * TILE, w, g1), t2 = tri(p.zxy * TILE * 2.7 + .19, w.zxy, g2); g2 = g2.yzx; float high = .62 * t1.a + .38 * t2.a, broad = cloud3(p * 9.), blot = cloud3(p * 23. + 4.), fine = cloud3(p * 70.);
    vec3 slope = g1 * .75 + g2 * .5, c, scatter = vec3(.20, .16, .06), through = vec3(0.); float rough = .5, spec = 1.;
    if (kind < 1.7) {
        // Skin: nearly black olive above, moss on the flanks, sulphur below, with blots like ink in water.
        float under = smoothstep(.15, -.75, n.y * .0 + flat_.y * 0. + dot(normalize(vec3(p.x * .6, p.y - .62, p.z + .02)), vec3(0., -.35, -.94)) * -1. ); under = 0.;
        float front = smoothstep(.02, -.09, p.z + .045 * (broad - .5)) * smoothstep(.13, .07, abs(p.x)) * step(p.y, .80) * smoothstep(.33, .42, p.y), throat = smoothstep(.862, .822, p.y + .02 * (broad - .5)) * smoothstep(-.06, -.12, p.z) * smoothstep(.70, .74, p.y); under = clamp(max(front, throat), 0., 1.);
        vec3 dark = vec3(.020, .024, .018), moss = vec3(.072, .080, .036), sulphur = vec3(.33, .275, .125);
        c = mix(dark, moss, smoothstep(.36, .62, broad * .6 + blot * .4)); c = mix(c, vec3(.125, .118, .055), smoothstep(.52, .80, high) * .55); c = mix(c, sulphur * mix(.65, 1.1, high), under * (.90 - .35 * smoothstep(.55, .7, blot)));
        c = mix(c, dark * .8, smoothstep(.56, .64, blot + .25 * (fine - .5)) * smoothstep(.40, .62, broad) * .85);
        // Hands, feet, lids and the skin around the beak are flushed with old blood.
        float hand = smoothstep(.34, .42, abs(p.x)) * smoothstep(.42, .30, p.y), foot = smoothstep(.06, .02, p.y), face = smoothstep(.06, .0, abs(length(vec2(p.y - .872, p.z + .19)) - .085)) * smoothstep(-.12, -.18, p.z) * step(.8, p.y);
        c = mix(c, vec3(.215, .070, .034) * (.55 + .8 * high), clamp(.55 * hand + .45 * foot + .14 * face, 0., 1.) * (.6 + .4 * blot)); rough = mix(.62, .44, t1.b); scatter = mix(vec3(.16, .15, .05), vec3(.34, .22, .08), under);
        // The plates of the belly: horn that was once yellow.
        float plate = smoothstep(.35, .65, kind); if (plate > 0.) {
            float row = p.y / .058 - 9. * p.x * p.x / .058 * .35 + .22 * (blot - .5), seam = min(abs(fract(row) - .5) * .058, abs(p.x + .010 * (broad - .5)) + .001), line = 1. - smoothstep(.0008, .0060, seam + .003 * (fine - .5)); vec3 horn = mix(vec3(.34, .235, .085), vec3(.115, .068, .026), smoothstep(.42, .70, broad)) * (.65 + .5 * high); horn *= 1. - .10 * sin(seam * 1900.) * (1. - line);
            c = mix(c, mix(horn, vec3(.022, .017, .010), line), plate); slope = mix(slope, slope * .35, plate); rough = mix(rough, .42, plate); scatter = mix(scatter, vec3(.10, .06, .02), plate);
        }
        // The dish is bare bone inside, stained by all the water it has held.
        float dish = length(p.xz - vec2(0., -.082)), bone = smoothstep(.0905, .084, dish + .004 * (fine - .5)) * smoothstep(.93, .945, p.y); if (bone > 0.) { vec3 b = mix(vec3(.46, .40, .27), vec3(.105, .105, .055), smoothstep(.077, .040, dish) * .8 + .3 * blot); c = mix(c, b * (.75 + .4 * high), bone); slope = mix(slope, slope * .4, bone); rough = mix(rough, .40, bone); }
        // Dark bars across arms and legs, as on a frog, with a pale line along their edges. Where it squats and leans, the skin is worn to grey horn.
        float limb = max(smoothstep(.16, .20, abs(p.x)), smoothstep(.37, .32, p.y)); if (limb > 0.) { float along = p.y < .42 && abs(p.x) < .30 ? length(p - vec3(sign(p.x) * .10, .39, .04)) : length(p - vec3(sign(p.x) * .148, .695, -.03)); float bar = sin(along * 74. + 3.2 * broad + 1.6 * blot); c = mix(c, dark * .9, smoothstep(.15, .60, bar) * .80 * limb * (1. - .6 * hand)); c = mix(c, vec3(.205, .185, .085), smoothstep(.22, .0, abs(bar - .02)) * .42 * limb * smoothstep(.35, .7, fine)); float worn = max(smoothstep(.052, .020, length(p - vec3(sign(p.x) * .315, .515, .060))), max(smoothstep(.055, .020, length(p - vec3(sign(p.x) * .208, .285, -.150))), smoothstep(.045, .015, length(p - vec3(sign(p.x) * .172, .030, .068))))); c = mix(c, vec3(.150, .135, .100) * (.6 + .7 * high), worn * .75); rough = mix(rough, .75, worn * .6); }
        slope *= 1. + .55 * limb; c = mix(c, vec3(.17, .16, .075), smoothstep(.66, .86, t1.a) * .35);
        c *= mix(.30, 1., smoothstep(.0, .55, open)) * (.62 + .62 * high); through = vec3(.60, .24, .07) * thin * mix(.4, 1.1, clamp(hand + foot, 0., 1.));
    } else if (kind < 2.5) {
        // The shell: horn in rings, a ring for each year, with green slime in the seams.
        vec3 q = p - vec3(0., .585, .060); float ca = cos(.20), sa = sin(.20); q = vec3(q.x, ca * q.y - sa * q.z, sa * q.y + ca * q.z); vec3 pl = plates(q); float ring = sin((pl.y + .0022 * (blot - .5)) * 1150.) * .5 + .5, seam = 1. - smoothstep(.0015, .0060, pl.x), old = smoothstep(.45, .75, broad);
        c = mix(vec3(.034, .030, .018), vec3(.120, .092, .042), smoothstep(.030, .0, pl.x) * .5 + .5 * blot); float ray = soften(vec2(atan(q.x, q.y) * 14., pl.y * 20.)); c = mix(c, vec3(.21, .165, .070), smoothstep(.62, .80, ray) * .55); c *= .86 + .20 * ring * (1. - old) + .25 * (high - .5); c = mix(c, vec3(.018, .016, .010), seam * .85);
        c = mix(c, vec3(.225, .205, .150), smoothstep(.66, .84, high) * smoothstep(.5, .72, fine) * .5 * open); rough = mix(.38, .62, old); slope = slope * .55; slope += .25 * cos((pl.y + .0022 * (blot - .5)) * 1150.) * (1. - old) * (1. - seam) * normalize(vec3(q.xy, 0.) + 1e-5) * .4; scatter = vec3(.04, .025, .01);
        float algae = clamp(i.instance.z, 0., 1.) * smoothstep(.50, .66, broad * .55 + .45 * (1. - high) + .35 * seam + .18 * (fine - .5)) * smoothstep(-.35, .3, flat_.y + .4 + n.y * .0); c = mix(c, mix(vec3(.030, .060, .010), vec3(.110, .150, .022), fine), algae * .9); rough = mix(rough, .75, algae); c *= mix(.35, 1., smoothstep(.0, .5, open));
    } else if (kind < 3.7) {
        // Horn of beak and claws: dark at the root, pale and worn at the edge, with streaks of growth.
        float claw = step(3.25, kind), streak = soften(vec2(p.x * 160. + 30. * p.y, p.z * 14.)) * .6 + .4 * soften(vec2(p.x * 420., p.z * 30.)); float edge = claw > .5 ? 0. : smoothstep(.022, .0, abs(p.y - .858)) ; c = mix(vec3(.040, .032, .022), vec3(.120, .086, .042), smoothstep(.30, .80, streak) * .8); c = mix(c, vec3(.42, .325, .165), edge * (.45 + .4 * streak)); c = mix(c, vec3(.018, .014, .010), smoothstep(.55, .72, broad) * .6); if (claw < .5) c = mix(c, vec3(.016, .013, .010), smoothstep(-.245, -.300, p.z + .012 * (streak - .5)) * .92);
        if (claw > .5) c = mix(vec3(.030, .024, .018), vec3(.20, .15, .08), streak * .6); slope *= .30; rough = .30 + .22 * streak; scatter = vec3(.12, .07, .025); c *= mix(.45, 1., open); if (back && claw < .5) c *= vec3(.55, .25, .2);
    } else if (kind < 5.5) { c = mix(vec3(.16, .020, .022), vec3(.34, .075, .060), high); rough = .16; slope *= .5; scatter = vec3(.4, .12, .08); c *= mix(.25, 1., open); }
    else {
        // Webs: thin, with branching veins, and red when a light stands behind them.
        float vein = 1. - smoothstep(.0, .12, abs(soften(vec2(p.x * 95. + p.z * 30., p.y * 60. + p.z * 95.)) - .5)); c = mix(vec3(.170, .110, .038), vec3(.10, .028, .016), .55 * vein + .3 * (1. - thin)); rough = .30; slope *= .55; through = vec3(.75, .22, .07) * (1. - .7 * vein); scatter = vec3(.35, .14, .05); c *= mix(.6, 1., open);
    }
    // It is never dry: water fills the pores and runs together in the folds. Without its water it turns to chalk and cracks.
    float film = wet * clamp(.30 + .9 * smoothstep(.62, .35, high) + .6 * (1. - open) + .8 * smoothstep(.50, .68, broad), 0., 1.); rough = mix(rough, .20, film * .75); c *= 1. - .30 * film; slope *= 1. - .45 * film;
    float dry = clamp(1. - life, 0., 1.) * step(kind, 1.7); if (dry > 0.) {
        // Dried mud: scales that curl at their edges. One sees them by their height, hardly by their colour, and not everywhere.
        float patchy = smoothstep(.30, .62, broad * .6 + .4 * blot), crack = mud(p, w); const float e = .0009; vec3 rise = vec3(mud(p + vec3(e, 0., 0.), w), mud(p + vec3(0., e, 0.), w), mud(p + vec3(0., 0., e), w)) - crack; slope = slope * .7 - rise * 1.15 * patchy * dry * smoothstep(.0030, .0009, length(px) + length(py));
        c = mix(c, vec3(dot(c, vec3(.35, .5, .15))) * vec3(1.35, 1.25, 1.0) + .035 + .03 * fine, dry * .72); c *= 1. - (.10 + .22 * patchy) * crack * dry; rough = mix(rough, .85, dry); }
    // The slopes of the skin, turned from the body as it was built to the body as it stands.
    vec3 dx = dFdx(i.position), dy = dFdy(i.position); float hx = dot(slope, px), hy = dot(slope, py); vec3 r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1), size = length(px) + length(py), melt = smoothstep(.0008, .0060, size);
    if (abs(det) > 1e-14) n = normalize(abs(det) * n - sign(det) * (hx * r1 + hy * r2) * (1. - .7 * melt)); rough = sqrt(rough * rough + .10 * melt * dot(slope, slope));
    s.baseColor = c; s.roughness = clamp(rough, .06, .95); s.normal = n; s.occlusion = mix(.30, 1., open); s.specular = spec * mix(.35, 1., open); s.scatter = scatter; s.translucency = through * (1. - dry);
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
