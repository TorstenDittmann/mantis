// Penguins. What a point is made of comes in the vertex color: x is 0 feathers, 1 horn, 2 eye, -1 foot, 4 the inside of the bill, 5 a loose feather.
//   Feathers: y how bare the place is, z 0 on the breast and 1 on the back, w how open it is to the light. Eye: y and z across it.
//   instance: x 0 for the white ones of the deep and 1 for the small ones of the shore, y blood, z wet, w a number of its own
vec3 plume(vec2 uv, float size) {
    // Rows of small stiff feathers like shingles. xy is the slope and z the height.
    vec2 p = uv / vec2(size, size * 1.35); p += vec2(.9, 1.7) * (vec2(noise2(uv * 21.), noise2(uv * 17. + 9.)) - .5) + vec2(0., .55) * (noise2(uv * 60.) - .5); float row = floor(p.y); p.x += .5 * mod(row, 2.) + .18 * (hash21(vec2(row, 3.)) - .5); vec2 c = vec2(floor(p.x), row), f = vec2(fract(p.x) - .5, fract(p.y)); float own = hash21(c);
    // The tip hangs over the row below, round, and a shaft runs down its middle.
    float edge = f.y + 1.5 * f.x * f.x, tip = smoothstep(.02, .34, edge - .22 * own), high = tip * (1. - .55 * f.y) + .12 * (own - .5); float barb = sin((f.x * 9. + f.y * 7. * sign(f.x)) * 6.2832) * .05, shaft = exp(-pow(f.x / .07, 2.)) * .20;
    return vec3(-f.x * 1.1 * tip + barb * 3., (1. - tip) * 1.5 - .45, high + shaft + barb);
}
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.color.x, bare = i.color.y, back = i.color.z, open = i.color.w, small = step(.5, i.instance.x), own = i.instance.w; vec2 uv = i.uv; float wing = step(bare, -.5); bare = max(bare, 0.); vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    s.metallic = 0.; s.emissive = vec3(0.); s.occlusion = 1.; s.scatter = vec3(.10, .07, .05); s.translucency = vec3(0.); s.alpha = 1.;
    float broad = .6 * noise2(uv * vec2(7., 4.) + own * 40.) + .4 * noise2(uv * vec2(19., 11.) + own * 17.), fine = noise2(uv * 95.);
    if (kind > 1.5 && kind < 2.5) {
        vec2 e = (i.color.yz - .5) * 2.; float r = length(e);
        // The blind: a pink swollen lid that has grown together, with a wet seam. The others: a black eye with a white ring.
        float seam = exp(-pow((e.y + .16 * e.x * e.x - .05) / .085, 2.)) * (1. - smoothstep(.70, .92, abs(e.x))), folds = .5 + .5 * sin((abs(e.y) * 15. + e.x * 2.) + 3. * noise2(e * 4.));
        vec3 lid = mix(vec3(.36, .17, .14), vec3(.56, .35, .29), folds) * mix(.75, 1.1, noise2(e * 9.)); lid = mix(lid, vec3(.030, .008, .008), seam); vec3 ball = r < .66 ? mix(vec3(.004), vec3(.045, .022, .012), smoothstep(.40, .48, r)) : r < .90 ? vec3(.62, .62, .60) : vec3(.03); s.baseColor = mix(lid, ball, small); s.roughness = mix(mix(.46, .10, max(seam, smoothstep(.5, 0., abs(e.y + .1)) * .5)), r < .66 ? .05 : .6, small); s.normal = n; s.scatter = vec3(.05, .03, .02); return;
    }
    if (kind > .5 && kind < 1.5 || kind > 3.5 && kind < 4.5) {
        // Horn in layers, cracked and stained. In the deep it has no colour left.
        float layers = noise2(vec2(uv.x * 60., uv.y * 420.)), crack = 1. - smoothstep(.0, .06, abs(noise2(uv * vec2(90., 190.)) - .5)); vec3 c = mix(vec3(.34, .24, .18), vec3(.60, .49, .38), layers * .6 + .4 * broad); c = mix(c, mix(vec3(.115, .042, .028), vec3(.022, .016, .015), smoothstep(.35, .7, layers + .3 * broad)), small * .95); c *= 1. - .45 * crack; if (kind > 3.5) c = vec3(.38, .10, .09) * (.7 + .5 * fine); if (back > .9) c = mix(c, vec3(.08, .06, .05), .6);
        s.baseColor = c; s.roughness = kind > 3.5 ? .22 : .40 + .2 * crack; s.normal = normalize(n + .05 * vec3(layers - .5, fine - .5, 0.)); s.scatter = vec3(.28, .16, .10); return;
    }
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(uv), uy = dFdy(uv); float det = ux.x * uy.y - ux.y * uy.x; vec2 slope = vec2(0.); float wet = clamp(i.instance.z, 0., 1.);
    if (kind < -.5) {
        // Feet: scales on the toes, thick webs, old skin.
        // Scales are raised pebbles that differ in size, on the web they are only wrinkles.
        vec2 q = uv * vec2(80., 105.), cell = floor(q); q.x += .5 * mod(cell.y, 2.); cell = floor(q); vec2 f = fract(q) - .5 - .34 * (vec2(hash21(cell), hash21(cell + 7.)) - .5); float r = length(f * vec2(1., 1.15)) / mix(.40, .56, hash21(cell + 3.)), plate = smoothstep(1.05, .55, r); vec3 c = mix(vec3(.30, .17, .13), vec3(.58, .39, .31), plate * (.6 + .4 * hash21(cell))); c = mix(c, vec3(.42, .24, .20) * (.6 + .5 * plate), small * .5); c *= mix(.45, 1., smoothstep(.0, .06, uv.y + .03 * broad)); s.baseColor = c * mix(.6, 1.1, broad); s.roughness = mix(.62, .38, plate); float dome = plate - .5 * fine; vec3 a = cross(py, n), b = cross(n, px); float area = dot(px, a); vec3 grad = (dFdx(dome) * a + dFdy(dome) * b) * sign(area); s.normal = normalize(abs(area) * n - .0016 * grad); s.occlusion = mix(.6, 1., plate); s.scatter = vec3(.34, .14, .10); return;
    }
    float high = kind > 4.5 ? 2. : wing > .5 ? 1. : uv.y;
    float size = mix(.0135, .0092, small) * (1. - .4 * wing), away = max(length(ux), length(uy)) / size, melt = smoothstep(.10, .42, away); vec3 f = kind > 4.5 ? vec3(0., 0., .40 + .35 * open) : plume(uv, size); f = mix(f, vec3(0., 0., .5), melt);
    // White is not white: old ivory, yellow with oil on the breast, grey with dust where the walls rub it, brown where it lies down.
    vec3 white = mix(vec3(.53, .50, .44), vec3(.66, .64, .59), clamp(.25 + .75 * f.z, 0., 1.)); white = mix(white, vec3(.60, .47, .29), smoothstep(.40, .75, broad) * .6 * (1. - .5 * back)); white = mix(white, vec3(.34, .31, .27), smoothstep(.50, .85, noise2(uv * vec2(5., 9.) + own * 9.)) * .40 * back); white = mix(white, vec3(.25, .20, .15), smoothstep(.62, .12, high + .30 * broad) * .75); white *= .42;
    vec3 dark = mix(vec3(.018, .022, .030), vec3(.055, .062, .075), clamp(f.z, 0., 1.)), breast = mix(vec3(.50, .50, .485), vec3(.68, .68, .665), clamp(f.z, 0., 1.)); float jag = .10 * (noise2(uv * vec2(9., 30.)) - .5) + .07 * (fine - .5); float cap = back; vec3 c = mix(white, mix(breast, dark, smoothstep(.36, .62, cap + .5 * jag)), small); bare *= 1. - small;
    // Bare skin: pink, thin, with bumps where feathers were, and scratched.
    vec2 pit = uv * 85.; vec2 at = fract(pit) - .5; float bump = smoothstep(.30, .05, length(at + .3 * (vec2(hash21(floor(pit)), hash21(floor(pit) + 5.)) - .5))), naked = smoothstep(.36, .66, bare + .50 * (fine - .5) + .3 * (noise2(uv * 34.) - .5) + .10 * (f.z - .5)); vec3 skin = mix(vec3(.44, .235, .19), vec3(.62, .42, .35), broad) * (.85 + .25 * bump); skin = mix(skin, vec3(.30, .07, .055), smoothstep(.68, .80, noise2(uv * vec2(120., 16.))) * .6);
    c = mix(c, skin, naked); if (kind > 4.5) c = mix(c, c * vec3(1.05, 1.02, .96), .5); slope = mix(f.xy * .55, vec2(at) * -bump * .9, naked); float rough = mix(.72, .48, naked);
    // Blood dries brown at its edge.
    float blood = smoothstep(1.05 - .75 * i.instance.y, 1.15 - .75 * i.instance.y, broad + .25 * fine) * step(.01, i.instance.y); c = mix(c, vec3(.13, .010, .008), blood * .9); rough = mix(rough, .28, blood); c *= mix(1., .62, wet); rough = mix(rough, .30, wet * .7);
    if (abs(det) > 1e-14 && kind < 1.) { vec3 tu = (px * uy.y - py * ux.y) / det, tv = (py * ux.x - px * uy.x) / det; tu = normalize(tu - n * dot(n, tu) + 1e-9); tv = normalize(tv - n * dot(n, tv) + 1e-9); n = normalize(n - tu * slope.x * (1. - melt) + tv * slope.y * (1. - melt)); }
    s.baseColor = c; s.normal = n; s.roughness = rough; s.occlusion = mix(.35, 1., open) * mix(.72, 1., clamp(f.z + .3, 0., 1.)); if (kind > 4.5) s.occlusion = mix(.72, 1., open); s.scatter = mix(vec3(.16, .12, .08), vec3(.42, .15, .10), naked);
}
