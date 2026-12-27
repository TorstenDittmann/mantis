//= HAND vec4(1.3, 3.2, .6, .22) HOLD .22 STROKE_REST
// The kappa, in few large colours. The vertex color holds where a point was when the body was built, and w what it is made of:
// 0 skin to 1 plates of the belly, 2 shell, 3 beak, 3.5 claws, 4 eye, 5 mouth, 6 web. UV: how open to the light, how thin.
//   instance: x how wet, y how much life is left in it (its water), z algae, w a number of its own
// Water green and rust are its two colours, and what glows is the eye.
float cloud3(vec3 p) { return .5 * (noise2(p.xy + p.z * 1.7) + noise2(p.zy * 1.1 + p.x * 1.3 + 9.)); }
// The seams of the shell, as KappaBody.Plates has them.
vec3 plates(vec3 q) {
    q.xy /= vec2(1.3367, 1.2786); float x = abs(q.x), one = 9., two = 9., r = length(vec2(x / .196, q.y / .262));
    for (int i = 0; i < 9; i++) { bool mid = i < 5; vec2 at = mid ? vec2(0., (float(i) - 2.) * .098) : vec2(.112, -.150 + float(i - 5) * .098); vec2 o = vec2(x, q.y) - at; float d = length(vec2(o.x * (mid ? .9487 : 1.), o.y)); if (d < one) { two = one; one = d; } else two = min(two, d); }
    float around = atan(x / .196, q.y / .262) / 3.14159 * 12., side = abs(fract(around) - .5), rim = r - .82; return rim > 0. ? vec3(min(rim * .20, (.5 - side) * .058), one, rim) : vec3(min((two - one) * .5, -rim * .20), one, rim);
}
void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; s.metallic = 0.; s.translucency = vec3(0.); vec3 p = i.color.xyz; float kind = i.color.w, open = clamp(i.uv.x, 0., 1.), thin = clamp(i.uv.y, 0., 1.), life = i.instance.y, wet = clamp(i.instance.x, 0., 1.);
    vec3 n = normalize(i.normal); bool back = dot(n, i.view) < 0.; if (back) n = -n; s.normal = n;
    if (kind > 3.7 && kind < 4.3) {
        // A toad's eye: gold, a dark ring, and a pupil that lies.
        vec2 e = p.xy; float r = length(e), slit = length(vec2(e.x * .72, e.y * 1.9)); vec3 gold = mix(vec3(1., .62, .08), vec3(.85, .22, .02), smoothstep(.25, .7, r)) * mix(.25, 1., life);
        float pupil = 1. - smoothstep(.30, .36, slit), ring = max(smoothstep(.74, .80, r), step(p.z, 0.)); s.baseColor = mix(mix(gold, vec3(.004), pupil), vec3(.02, .012, .02), ring); s.roughness = .2; s.occlusion = 1.; s.scatter = vec3(0.); s.emissive = gold * (1. - pupil) * (1. - ring) * .16 * life; return;
    }
    float broad = cloud3(p * 7.), blot = cloud3(p * 17. + 4.); vec3 c, scatter = vec3(.10, .12, .05);
    if (kind < 1.7) {
        // Dark water green above, lighter on the flanks, ochre below.
        vec3 deep = vec3(.018, .062, .058), green = vec3(.070, .165, .070), ochre = vec3(.40, .285, .125); float height = p.y + .5 * p.z;
        c = mix(deep, green, smoothstep(.42, .60, .6 * broad + .4 * blot)); float throat = smoothstep(.862, .828, p.y) * smoothstep(-.06, -.12, p.z) * smoothstep(.70, .74, p.y), inside = smoothstep(.0, -.06, p.z) * smoothstep(.10, .05, abs(p.x)) * smoothstep(.36, .42, p.y) * step(p.y, .8); c = mix(c, ochre, clamp(max(throat, inside), 0., 1.));
        // Broad dark bars across arms and legs.
        float limb = max(smoothstep(.16, .20, abs(p.x)), smoothstep(.36, .31, p.y)); float along = p.y < .42 && abs(p.x) < .30 ? length(p - vec3(sign(p.x) * .10, .39, .04)) : length(p - vec3(sign(p.x) * .148, .695, -.03)); c = mix(c, deep * .55, smoothstep(.1, .5, sin(along * 52. + 2. * broad)) * limb);
        // Hands and feet are red, as if they had been dipped into something.
        float hand = smoothstep(.36, .41, abs(p.x)) * smoothstep(.44, .34, p.y), foot = smoothstep(.085, .045, p.y); c = mix(c, mix(vec3(.30, .070, .030), vec3(.42, .135, .045), blot), clamp(hand + foot, 0., 1.));
        float plate = smoothstep(.35, .65, kind); if (plate > 0.) { float row = p.y / .066 - 1.6 * p.x * p.x / .066 * .35, seam = min(abs(fract(row) - .5) * .066, abs(p.x) + .001); vec3 horn = mix(vec3(.47, .33, .145), vec3(.31, .185, .075), smoothstep(.40, .68, broad)); c = mix(c, mix(horn, vec3(.085, .050, .030), 1. - smoothstep(.0030, .0075, seam)), plate); }
        // Around the eyes it is dark, and the dish is pale bone.
        c = mix(c, deep * .4, smoothstep(.050, .036, length(vec3(abs(p.x), p.yz) - vec3(.080, .930, -.150)))); float bone = smoothstep(.1200, .1140, length(p.xz - vec2(0., -.082))) * smoothstep(.963, .972, p.y); c = mix(c, mix(vec3(.80, .70, .48), vec3(.30, .32, .20), smoothstep(.095, .060, length(p.xz - vec2(0., -.082)))), bone);
        s.translucency = vec3(.60, .20, .05) * thin * .6;
    } else if (kind < 2.5) {
        // The shell: plates of rust, light at their peaks, deep seams, and moss where rain would lie.
        vec3 q = p - vec3(0., .632, .092); float ca = cos(.20), sa = sin(.20); q = vec3(q.x, ca * q.y - sa * q.z, sa * q.y + ca * q.z); vec3 pl = plates(q);
        c = mix(vec3(.30, .150, .055), vec3(.105, .040, .030), smoothstep(.010, .050, pl.y)); c = mix(c, vec3(.20, .092, .040), step(0., pl.z) * .8); c = mix(c, vec3(.034, .022, .030), 1. - smoothstep(.0015, .0060, pl.x));
        float moss = clamp(i.instance.z, 0., 1.) * smoothstep(.46, .58, broad * .7 + .3 * blot + .55 * (q.y - .10)) * step(0., q.z); c = mix(c, mix(vec3(.045, .095, .020), vec3(.115, .175, .030), blot), moss);
    } else if (kind < 3.7) {
        // Beak and claws: yellow horn with a black tip.
        float claw = step(3.25, kind); c = claw > .5 ? vec3(.055, .040, .038) : mix(vec3(.44, .27, .085), vec3(.045, .030, .034), smoothstep(-.262, -.292, p.z + .02 * (blot - .5))); if (back && claw < .5) c = vec3(.30, .035, .040);
    } else if (kind < 5.5) c = vec3(.46, .060, .050);
    else { c = mix(vec3(.46, .185, .050), vec3(.30, .070, .030), smoothstep(.4, .6, blot)); s.translucency = vec3(.85, .28, .07); scatter = vec3(.35, .14, .05); }
    // Without its water it turns to chalk.
    float dry = clamp(1. - life, 0., 1.) * step(kind, 1.7); c = mix(c, vec3(dot(c, vec3(.35, .5, .15))) * .6 + vec3(.30, .28, .23), dry * .75);
    s.baseColor = c * mix(vec3(.38, .40, .55), vec3(1.), smoothstep(.0, .55, open)); s.roughness = mix(.7, .45, wet); s.occlusion = mix(.35, 1., open); s.scatter = scatter;
    // By night a wet light runs along the edge of the shell and stands in the bowl, so that one knows it from far away.
    float edge = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.5), bowl = step(kind, .3) * smoothstep(.1200, .1140, length(p.xz - vec2(0., -.082))) * smoothstep(.963, .972, p.y); s.emissive += vec3(.30, .46, .62) * (.050 * edge * step(1.7, kind) * step(kind, 2.5) + .018 * edge * step(kind, 1.7) + .035 * bowl) * smoothstep(.45, .75, wet);
}
