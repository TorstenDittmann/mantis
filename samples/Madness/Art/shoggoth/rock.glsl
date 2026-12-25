// The rock of the burrows. A body fifteen feet wide has slid through them for a hundred million years, so it is as smooth as glass, and wet.
// Vertex colour: r how polished it is. Kind of the instance: 0 rock, 2 slime that an arm has left, 1 a slab with a sign, whose instance colour is (points of its star, seed).
// In the burrows green is how warm a mouth is, with fresh slime, and blue how much hoarfrost lies there.
//   dots   where on a wall something has written with slime, and how far that reaches
//   trail  where the shoggoth is, and how much slime lies there
// The grid of the noise stands askew to the walls, or it would show as a weave.
const mat3 askew = mat3(.8138, .4698, -.3420, -.5438, .8232, -.1632, .2049, .3188, .9254);
float lumps(vec3 p) { p = askew * p; return .5 * (noise2(p.xy + p.z * .73) + noise2(p.yz * 1.03 - p.x * .61 + 17.)); }
// Where it is polished it shows the slate of the tunnel, Art/deep/slate.cs, from three sides of the world.
#define SLATE(name, uv, k) textureGrad(name, (uv) / 4., gx.k / 4., gy.k / 4.).rgb
// Metres that the surface stands out.
float relief(vec3 p, float polish) {
    float soft = lumps(p * .9) * .16 + lumps(p * 2.3 + 5.) * .035;
    if (polish > .99) return soft + lumps(p * 9.) * .0016;
    float edge = abs(lumps(p * 1.7 + 3.) - .5) * 2., crack = smoothstep(.05, 0., abs(lumps(p * 1.1 + 40.) - .5));
    float raw = lumps(p * 1.3) * .22 + (1. - edge) * .12 + lumps(p * 6.1) * .05 + lumps(p * 17.) * .018 + lumps(p * 43.) * .007 - crack * .06;
    return mix(raw, soft, polish);
}
vec3 thin(float t) { return .5 + .5 * cos(6.2832 * (t * vec3(1., 1.22, 1.48) + vec3(0., .02, .08))); }
// A star with this many points: the distance to its outline, in units of its radius.
float star(vec2 p, float points) {
    float part = 6.28319 / points, a = mod(atan(p.x, p.y) + part * .5, part) - part * .5; vec2 q = length(p) * vec2(abs(sin(a)), cos(a)), tip = vec2(0., 1.), dent = .42 * vec2(sin(part * .5), cos(part * .5)), way = dent - tip, to = q - tip;
    float along = clamp(dot(to, way) / dot(way, way), 0., 1.); return length(to - way * along);
}
// How deep a mason has cut here, from 0 to 1: the star, a dot before each of its points, and a shallow border.
float carved(vec2 p, vec4 sign) {
    float line = 1. - smoothstep(.0, .105, star(p / .50, sign.x) - .012), part = 6.28319 / sign.x, a = mod(atan(p.x, p.y) + part * .5, part) - part * .5; vec2 q = length(p) * vec2(sin(a), cos(a)) - vec2(0., .60);
    vec2 e = abs(p) - vec2(.665, .725); float frame = .35 * (1. - smoothstep(.0, .026, abs(max(e.x, e.y)))); return max(max(line, 1. - smoothstep(.022, .056, length(q))), frame);
}
// Slime that was pushed together: long folds, bent and turned so that no two run alike, with small ones across them.
float folds(vec3 p) {
    vec3 w = p * .8 + 1.1 * vec3(lumps(p * .7 + 3.), lumps(p * .8 + 17.), lumps(p * .75 + 29.)); mat3 t = mat3(.36, .48, -.80, -.80, .60, 0., .48, .64, .60);
    // The ridges are round, or a hair of light would run along each of them.
    float a = 2. * lumps(t * w * 2.1) - 1., b = 2. * lumps(t * t * w * 4.7 + 5.) - 1., c = lumps(t * w * 13. + 9.); a = 1.05 - sqrt(a * a + .02); b = 1.05 - sqrt(b * b + .03); return a * a * .58 + b * .27 * (.4 + a) + c * .10;
}
void surface(inout Surface s, SurfaceInput i) {
    if (i.data.x > 2.5) {
        // The band that a whole one leaves where it has gone, see Passed.cs: x across from -1 to 1, y metres along. Thick in ropes that were drawn out along its way, thin enough between them to see the wet stone.
        vec2 u = i.uv; vec3 a = i.position, n = normalize(i.normal), along = normalize(cross(n, vec3(.31, .2, .93))), over = cross(n, along); float near = 1. - smoothstep(4., 14., distance(a, cameraPosition()));
        const float e = .012; float h = folds(a), hx = folds(a + along * e), hy = folds(a + over * e); vec3 slope = (along * (hx - h) + over * (hy - h)) / e; float thick = smoothstep(.24, .46, h + .30 * smoothstep(.62, .92, abs(u.x)));
        // Bubbles that came up while it cooled, some of them burst.
        float cell = lumps(a * 22. + 3.), pop = smoothstep(.66, .74, cell) * near * thick; vec3 up = normalize(n - slope * (.05 + .17 * thick)); float edge = 1. - max(dot(up, i.view), 0.);
        vec3 slab0 = vec3(.040, .038, .030) * (.4 + 1.1 * lumps(a * 5.) * lumps(a * 17.) * 2.), jelly = mix(vec3(.009, .014, .008), vec3(.020, .013, .009), lumps(a * 1.7 + 31.)); s.baseColor = mix(slab0, jelly, thick) * (1. - .25 * pop) + thin(.5 + edge * 1.4 + h * 1.6) * .009 * edge * thick;
        s.metallic = .10; s.roughness = mix(.26, .13, thick) + .06 * lumps(a * 31.); s.specular = 1.; s.normal = up; s.occlusion = mix(.7, 1., smoothstep(.3, .6, h));
        // It is still alive in places. The light runs through its veins, and gets less.
        float vein = smoothstep(.10, .0, abs(lumps(a * 3.1 + vec3(0., i.time * .05, 0.)) - .5)) * thick; s.emissive = vec3(.10, .34, .12) * vein * i.data.y * (.6 + .4 * sin(i.time * 1.3 + u.y * 2.)); return;
    }
    if (i.data.x > 1.5) {
        // Black slime with a skin of colours, still running.
        vec3 a = i.position, up = normalize(i.normal); vec3 wave = vec3(lumps(a * 9. + vec3(0., i.time * .12, 0.)), lumps(a * 11. + 7.), lumps(a * 10. + 13.)) - .5; up = normalize(up + wave * .5); float edge = 1. - max(dot(up, i.view), 0.);
        s.baseColor = vec3(.007, .010, .007) + thin(.5 + edge * 1.4 + lumps(a * 3.) * .9) * .030 * edge; s.metallic = .2; s.roughness = .07 + .08 * lumps(a * 30.); s.specular = 1.; s.normal = up; s.emissive = vec3(0.); s.occlusion = 1.; return;
    }
    vec3 p = i.position, n = normalize(i.normal); bool slab = i.data.x > .5; float polish = slab ? .80 : i.color.r, e = .012 + .004 * distance(p, cameraPosition());
    vec3 q = p + (slab ? i.instance.y * 7. : 0.); float h = relief(q, polish); vec3 slope = vec3(relief(q + vec3(e, 0., 0.), polish), relief(q + vec3(0., e, 0.), polish), relief(q + vec3(0., 0., e), polish)) - h; slope /= e;
    // Layers of slate, bent by the weight of the land, with veins of quartz.
    float bent = p.y * 1.3 + p.x * .21 + lumps(p * .31) * 3.4 + lumps(p * 1.9) * .35, layer = noise2(vec2(bent * 2.7, 3.)) * .6 + noise2(vec2(bent * 9.1, 8.)) * .4, grain = lumps(p * 23.);
    float vein = smoothstep(.028, .0, abs(lumps(p * .47 + 60.) - .5 + (lumps(p * 3.1) - .5) * .11)) * smoothstep(.45, .6, lumps(p * .8 + 9.));
    vec3 color = mix(vec3(.040, .047, .049), vec3(.125, .128, .115), layer * layer * 1.5) * (.75 + .5 * grain); color = mix(color, vec3(.33, .34, .30), vein * .75); color *= mix(1.25, .8, polish);
    float rough = mix(.88 - .2 * layer, .17 + .20 * lumps(p * 1.3 + 30.) + .15 * layer, polish);
    if (polish > .01) {
        vec3 gx = clamp(dFdx(p), -4., 4.), gy = clamp(dFdy(p), -4., 4.), w = abs(n); w *= w; w *= w; w = max(w - .3 * max(w.x, max(w.y, w.z)), vec3(0.)); w /= w.x + w.y + w.z; vec3 c = vec3(0.), bend = vec3(0.), d; float r = 0., high = 0.;
        if (w.x > 0.) { c += w.x * SLATE(stone, p.zy, zy); d = SLATE(stonedata, p.zy, zy); bend += w.x * vec3(0., d.y - .5, d.x - .5); high += w.x * d.z; r += w.x * SLATE(worn, p.zy, zy).r; }
        if (w.y > 0.) { vec2 at = p.zx + 1.7; c += w.y * SLATE(stone, at, zx); d = SLATE(stonedata, at, zx); bend += w.y * vec3(d.y - .5, 0., d.x - .5); high += w.y * d.z; r += w.y * SLATE(worn, at, zx).r; }
        if (w.z > 0.) { vec2 at = p.xy + 2.9; c += w.z * SLATE(stone, at, xy); d = SLATE(stonedata, at, xy); bend += w.z * vec3(d.x - .5, d.y - .5, 0.); high += w.z * d.z; r += w.z * SLATE(worn, at, xy).r; }
        // As in the tunnel: grey-black, nearly a mirror, with light and dark over metres.
        float shade = dot(c, vec3(.3, .6, .1)), wide = lumps(p * .37 + 12.); c = mix(vec3(shade), c, .30) * mix(vec3(.31, .32, .35), vec3(.40, .39, .38), smoothstep(.03, .16, shade)) * (.95 + .9 * wide);
        color = mix(color, c, polish); rough = mix(rough, clamp(r * .60 + .10 * (lumps(p * 1.3 + 30.) - .4), .08, 1.), polish); slope = mix(slope, slope * .8 + bend * 2.6, polish);
    }
    // Slime: a thin skin that lies in pools on the floor, hangs from the roof and shimmers like oil.
    float wet = lumps(p * 1.1 + 80.) + .22 * (lumps(p * 2.7 + 11.) - .5) + .10 * abs(n.y), film = smoothstep(.44, .70, wet) * polish * (slab ? .3 : 1.), fresh = trail.w * smoothstep(9., 2., distance(p, trail.xyz)); film = max(film, fresh * smoothstep(.22, .58, wet));
    float warm = slab ? 0. : i.color.g, cold = slab ? 0. : i.color.b; film = max(film, smoothstep(.34, .44, wet) * warm) * (1. - cold);
    float rim = 1. - max(dot(n, i.view), 0.); vec3 shine = thin(.7 + rim * 1.6 + wet * 2.6);
    color = mix(color, color * .55 + mix(vec3(.5), shine, .45) * vec3(.030, .040, .034), film); rough = mix(rough, .07 + .05 * grain, film); s.metallic = .35 * film; slope *= 1. - .45 * film;
    float ooze = lumps(p * 2.3 + vec3(0., i.time * .06, 0.)), lace = smoothstep(.13, .0, abs(ooze - .5)) * smoothstep(.25, .75, lumps(p * 5.7 + ooze * 4.));
    vec3 glow = mix(vec3(.16, .30, .13), vec3(.24, .46, .20), lace) * film * warm * (.8 + .4 * sin(i.time * .9 + p.x + p.z)) * (.010 + .16 * lace);
    if (cold > .01) {
        // Hoarfrost, in ferns that end in a ragged line.
        float near2 = 1. - smoothstep(3., 9., distance(p, cameraPosition())), fern = lumps(p * 2.1 + 3.) * .5 + lumps(p * 7.3) * .3 + mix(.5, lumps(p * 29.), near2) * .2, ice = smoothstep(.0, .14 + .2 * (1. - near2), cold * 1.05 - fern * .95);
        color = mix(color, vec3(.27, .33, .38) * (.25 + 1.1 * smoothstep(.3, .75, fern + .25 * (lumps(p * 3.7 + 7.) - .5))) * (.6 + .8 * mix(.5, lumps(p * 41.), near2)), ice * .93); rough = mix(rough, .55, ice); s.metallic *= 1. - ice; slope += ice * near2 * .55 * vec3(lumps(p * 60.) - .5, lumps(p * 60. + 9.) - .5, lumps(p * 60. + 21.) - .5);
    }
    if (slab) {
        // Cut a thumb deep. Its upper edge throws a shadow into it, and frost has settled on the slope that looks up.
        vec2 at = i.uv; vec3 right = normalize(cross(vec3(0., 1., 0.), n)); bool face = abs(at.x) < .75 && i.color.g > .5; color *= vec3(.62, .56, .56) * (.8 + .5 * lumps(p * 5.));
        if (face) {
            at += (vec2(lumps(p * 31.), lumps(p * 31. + 9.)) - .5) * .014; float line = carved(at, i.instance), px = .008; vec2 side = vec2(carved(at + vec2(px, 0.), i.instance), carved(at + vec2(0., px), i.instance)) - line; side /= px;
            float worn2 = smoothstep(.12, .42, lumps(p * 5.3 + i.instance.y * 3.)), cut = line * worn2, looks = clamp(.5 + side.y * .06, 0., 1.), rime = smoothstep(.25, .75, line) * mix(.03, 1., smoothstep(.35, .8, looks)) * smoothstep(.22, .50, lumps(p * 19.) * .6 + lumps(p * 47.) * .4) * worn2;
            color *= 1. - .80 * smoothstep(.05, .5, cut); color = mix(color, vec3(.44, .47, .49) * (.6 + .7 * grain), rime * .85); rough = mix(rough, .85, smoothstep(.1, .5, cut)); film *= 1. - cut; slope += (right * side.x + vec3(0., side.y, 0.)) * -.085 * worn2; s.metallic *= 1. - cut;
        }
    } else if (dots.w > 0.) {
        // Groups of dots, as the Old Ones write them. These run.
        vec3 to = p - dots.xyz; vec2 at = vec2(abs(n.x) > abs(n.z) ? to.z : to.x, to.y); float near = 1. - smoothstep(dots.w * .8, dots.w, abs(at.x)); near *= 1. - smoothstep(dots.w * .42, dots.w * .5, abs(at.y));
        vec2 unit = vec2(.30, .27), cell = floor(at / unit), in2 = fract(at / unit) - .5; float seed = hash21(cell + 3.), count = 2. + floor(seed * 4.), mark = 0.;
        for (int k = 0; k < 5; k++) if (float(k) < count) { float a = float(k) * 6.2832 / count + seed * 9.; vec2 c = vec2(sin(a), cos(a)) * .25, d = (in2 - c) * unit; float r = .021 + .009 * hash21(cell + float(k) * 7.), run = d.y < 0. ? max(length(d) - r, 0.) : length(d) - r; mark = max(mark, smoothstep(.006, -.004, length(d) - r)); float long2 = .16 * hash21(cell * 1.7 + float(k)); mark = max(mark, smoothstep(.0045, .001, abs(d.x + .003 * sin(p.y * 40.))) * step(-long2, d.y) * step(d.y, 0.)); }
        mark *= near * step(.12, seed); color = mix(color, vec3(.012, .020, .012) + shine * .06, mark); rough = mix(rough, .05, mark); s.metallic = mix(s.metallic, .5, mark); glow += vec3(.10, .42, .13) * mark * (.10 + .08 * sin(i.time * 1.7 + seed * 20.));
    }
    // Edges that water has worn show the pale inside of the stone.
    if (!slab && i.color.a < .99) { float worn2 = (1. - i.color.a) * (.55 + .7 * lumps(p * 6.3 + 21.)); color = mix(color, vec3(.21, .245, .205) * (.7 + .6 * grain), clamp(worn2, 0., 1.) * .85); rough = mix(rough, .42, worn2); }
    s.alpha = 1.;
    s.emissive = glow; s.baseColor = color; s.roughness = clamp(rough, .05, 1.); s.specular = 1.; s.normal = normalize(n - (slope - n * dot(slope, n)) * mix(.95, .55, polish)); s.occlusion = mix(clamp(.45 + h * 1.6, .3, 1.), 1., polish);
}
