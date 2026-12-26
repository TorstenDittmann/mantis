// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// All of the wet woman. Color w says what it is: 0 her long body, .25 her hair, .4 her robe, .6 the tongue, .8 the child in its cloth.
//   her body: color x the angle from the belly in turns, y metres below the throat, z how thick it is there; uv the same angle and metres
//   her robe: color x the same angle, y metres below the throat, z how deep in a fold
//   the child: color xyz where the point was when it was made; instance x how much of it is stone, y how wet it is
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (cloud(p.xz) + cloud(p.yz + 3.7) + cloud(p.xy + 9.1)) / 3.; }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = i.color.a, high = 0., deep = .001; vec3 n = normalize(i.normal), c = vec3(.3); float rough = .5, open = 1., px = max(length(dFdx(i.position)), length(dFdy(i.position)));
    if (kind < .2) {
        // Scales lie in slanting rows on her back, with a keel on each, and wide plates below.
        float a = i.color.x - .5, y = i.color.y, r = i.color.z, side = abs(a) * 2.; // side: 1 at the belly, 0 on the back
        float rows = 15., long_ = max(.012, 6.2832 * r / rows * 1.35); vec2 q = vec2(a * rows, y / .036); vec2 d = vec2(q.x + q.y * .5, q.x - q.y * .5), f = fract(d) - .5, id = floor(d);
        float edge = .5 - max(abs(f.x), abs(f.y)), across = f.x + f.y, along = f.x - f.y, near = smoothstep(.0085, .0018, px), one = hash21(id);
        float plate = smoothstep(.69, .76, side), row = y / .046, pf = fract(row);
        float back = smoothstep(0., .17, edge) + .34 * exp(-across * across * 60.) + .30 * along, belly = smoothstep(0., .10, pf) * smoothstep(1., .82, pf) + .5 * pf; high = mix(back, belly, plate) * near; deep = mix(.0021, .0028, plate);
        // Dark saddles with a pale rim, left and right in turn, as on a pit viper.
        float turn = sign(a), spot = abs(fract(y / .46 + .25 * turn) - .5) * .46, broad = cloud(vec2(a * 7., y * 5.)), ring = length(vec2(spot * 1.0, (side - .30) * .30)) + .022 * (broad - .5);
        vec3 ground = mix(vec3(.060, .066, .046), vec3(.150, .145, .095), smoothstep(.15, .62, side) * (.5 + broad)); c = mix(vec3(.013, .016, .013), ground, smoothstep(.085, .105, ring)); c = mix(c, vec3(.27, .255, .175), smoothstep(.020, .004, abs(ring - .108)) * .8);
        c = mix(c, vec3(.020, .024, .020), smoothstep(.07, .0, side) * .7); c *= mix(1., .72 + .5 * one, near);
        vec3 under = mix(vec3(.33, .32, .25), vec3(.030, .034, .030), step(.60, hash21(vec2(floor(row), floor(a * 9.)))) * .8); c = mix(c, under * (.8 + .3 * broad), plate);
        c *= mix(.72, 1., smoothstep(0., .12, mix(edge, min(pf, 1. - pf), plate))) * .5 + .5; rough = mix(.24, .15, broad); open = mix(1., .55, smoothstep(.75, 1., side));
        // Where she begins she is still a woman, and it is hard to say where that ends.
        float skin = smoothstep(.80, .50, y + .12 * (broad - .5) + .05 * one); c = mix(c, vec3(.50, .47, .41), skin); high *= 1. - skin; rough = mix(rough, .38, skin);
        s.scatter = vec3(.06, .03, .02) * skin;
    } else if (kind < .3) {
        // Wet hair: a lock is many hairs that water has glued together, black, with a cold light along it.
        float one = i.color.r * 311., along = i.uv.y, x = i.uv.x + .05 * sin(along * 11. + one) * along; const float Many = 16.; float cell = floor(x * Many), f = fract(x * Many) * 2. - 1., mine = hash21(vec2(cell, one)), fine = smoothstep(.0030, .0008, px), whole = smoothstep(.006, .001, px);
        c = mix(vec3(.0060, .0068, .0072), vec3(.017, .018, .018), mine); high = (1. - f * f) * (.5 + .5 * mine) * fine * .55 + 1.6 * (1. - pow(abs(i.uv.x * 2. - 1.), 2.)) * whole; deep = .0016; rough = mix(.30, .20 + .16 * mine, fine); open = mix(.55, 1., mine * .5 + .5 * (1. - abs(i.uv.x * 2. - 1.))); if (dot(n, cameraPosition() - i.position) < 0.) n = -n;
    } else if (kind < .5) {
        // A robe that has never been dry: grey, heavy, glued to what is under it, and on the arms so thin that the arm shows through.
        float sleeve = step(5., i.color.y), a = i.color.x, y = mix(i.color.y, (i.color.y - 10.) * .6, sleeve), fold = mix(i.color.z, .35, sleeve), low = i.color.z * sleeve; vec2 p = vec2(a * mix(1.1, .42, sleeve), y); float broad = cloud(p * 9.), stain = smoothstep(.55, .95, y + .35 * (cloud(p * 5.) - .5)) * (1. - sleeve), clings = smoothstep(.36, .60, cloud(p * vec2(9., 6.) + 3.));
        // Where it has let go of the skin there is a blister of air, and round it small sharp creases.
        vec2 bend = p + .02 * vec2(soften(p * 23.), soften(p * 23. + 9.)); float ridge = 1. - abs(soften(bend * vec2(34., 17.)) * 2. - 1.), small = 1. - abs(soften(bend * vec2(85., 46.) + 5.) * 2. - 1.), crease = pow(ridge, 5.) + .5 * pow(small, 5.);
        c = mix(vec3(.300, .298, .275), vec3(.185, .185, .165), broad); c = mix(c, vec3(.36, .355, .325), crease * .5); c = mix(c, vec3(.075, .072, .046), stain * .85); c = mix(c, vec3(.33, .245, .205), clings * sleeve * (1. - low) * .75 * (1. - .7 * min(crease, 1.))); c = mix(c, c * .72, clings * (1. - sleeve)); c *= mix(1., .55, low * broad); if (i.uv.x > 2.) c = mix(vec3(.030, .038, .035), vec3(.06, .066, .06), broad);
        float thread = sin(p.x * 2400.) * sin(p.y * 2400.), run = pow(soften(vec2(p.x * 95., p.y * 5. - i.time * .9)), 6.); high = .10 * thread * smoothstep(.0016, .0004, px) + 1.5 * crease * smoothstep(.012, .002, px) + .5 * cloud(p * vec2(60., 14.)) + .5 * run; deep = .0021; rough = mix(.66, .40, clings); rough = mix(rough, .14, smoothstep(.10, .35, run)); open = mix(1., .42, fold); c *= mix(1., .62, fold);
        s.translucency = vec3(.05, .045, .035) * (clings + low);
    } else if (kind < .7) {
        vec2 p = i.uv; float fine = cloud(p * vec2(30., 300.)); c = mix(vec3(.20, .030, .045), vec3(.045, .010, .022), smoothstep(.1, .9, p.y) * .8); c *= .8 + .4 * fine; high = fine; deep = .0006; rough = .14; s.scatter = vec3(.10, .015, .012);
    } else if (kind > .9) {
        // The small hand: skin that has lain in water too long, and then stone.
        vec3 p = i.color.xyz; float stone = i.instance.x, broad = cloud3(p * 90.), fine = cloud3(p * 420.), turned = smoothstep(-.12, .12, stone * 1.24 - .12 - broad); c = mix(mix(vec3(.50, .36, .31), vec3(.40, .33, .34), broad), mix(vec3(.115, .118, .112), vec3(.235, .235, .220), broad) * (.7 + .6 * fine), turned); high = fine * mix(.4, 1., turned); deep = .0007; rough = mix(.36, .7, turned); s.scatter = vec3(.10, .04, .03) * (1. - turned);
    } else {
        // It was cloth, and with every step more of it is stone. The folds stay where they were.
        vec3 p = i.color.xyz; float stone = i.instance.x, wet = i.instance.y, broad = cloud3(p * 14.), mid = cloud3(p * 55. + 3.), fine = cloud3(p * 230.), turned = smoothstep(-.12, .12, stone * 1.24 - .12 - (.65 * broad + .35 * mid));
        vec2 w = vec2(p.x, atan(p.z, p.y) * .08) + .006 * vec2(soften(p.xz * 40.), soften(p.xy * 40. + 5.)); vec2 g = abs(fract(w * 34.) - .5); float dots = smoothstep(.17, .11, length(g)), patch_ = step(.84, hash21(floor(w * vec2(13., 15.) + 3.)));
        vec3 cloth = mix(vec3(.205, .036, .028), vec3(.34, .10, .07), broad); cloth = mix(cloth, vec3(.36, .27, .20), dots * .6); cloth = mix(cloth, mix(vec3(.045, .060, .095), vec3(.085, .105, .14), mid), patch_ * .9); cloth *= .75 + .5 * fine;
        vec3 rock = mix(vec3(.115, .118, .112), vec3(.235, .235, .220), .6 * broad + .5 * mid); rock = mix(rock, vec3(.065, .085, .045), smoothstep(.56, .74, cloud3(p * 22. + 8.)) * smoothstep(-.1, .7, n.y) * smoothstep(.7, 1., stone)); rock = mix(rock, vec3(.36, .37, .33), smoothstep(.68, .74, cloud3(p * 38. + 17.)) * .5 * smoothstep(.7, 1., stone));
        c = mix(cloth, rock * (.7 + .6 * fine), turned); high = mix(.6 * fine + .7 * mid + .09 * sin(w.x * 1900.) * sin(w.y * 1900.) * smoothstep(.0015, .0004, px), 1.2 * mid + .9 * fine, turned); deep = mix(.0012, .0016, turned); rough = mix(mix(.88, .60, wet), mix(.90, .42, wet), turned); c *= mix(1., .66, wet); open = clamp(i.uv.x, 0., 1.);
        // Inside the hood lie two more edges of linen, and behind them there is nothing.
        vec3 q = p - vec3(.172, .080, .018); float round_ = length(vec2(q.x * 1.095, q.z)), inner = smoothstep(.052, .049, round_) * smoothstep(-.040, -.030, q.y + .3 * q.z) * step(0., p.y), hood = smoothstep(.029, .024, round_) * step(.03, p.y) + (1. - smoothstep(-.050, -.036, q.y + .3 * q.z)) * smoothstep(.045, .040, round_) * step(.0, p.y); hood = clamp(hood, 0., 1.);
        c = mix(c, vec3(.52, .49, .42) * (.8 + .3 * fine) * mix(1., .7, wet), inner * (1. - turned)); c = mix(c, vec3(.003), hood * (1. - .4 * turned)); rough = mix(rough, 1., hood); open = mix(open, 0., hood);
    }
    vec3 dx = dFdx(i.position), dy = dFdy(i.position); float d = dot(cross(dx, dy), n); vec3 b = dFdx(high) * cross(dy, n) + dFdy(high) * cross(n, dx); s.normal = normalize(n - b * deep * sign(d) / max(abs(d), 1e-10));
    s.baseColor = c; s.metallic = 0.; s.roughness = clamp(rough, .1, .95); s.alpha = 1.; s.occlusion = open; s.specular = mix(.3, .6, open);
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
