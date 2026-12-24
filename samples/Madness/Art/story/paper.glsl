// A leaf of a field notebook: old squared paper with what is written on it. The ink texture holds pencil, print and red pencil,
// and in alpha when each mark is set. written.x is how far the hand has come, written.y whether the last marks are there.
float fibres(vec2 p) { return noise2(p * vec2(1., 5.)) * .5 + noise2(p * vec2(6., 1.3) + 7.) * .5; }
float hash2(vec2 p) { return fract(sin(dot(mod(p, 289.), vec2(12.9898, 78.233))) * 43758.5453); }
float k_spot(vec2 p, float seed) { return smoothstep(.30, .75, noise2(p * .33 + seed * 5.)); }
float blot(vec2 p, vec2 at, float size) { vec2 d = p - at; float a = noise2(p * 26. + at * 9.) * .3 + noise2(p * 80.) * .08; return (length(d) / size + a - .17); }
// The line under what is chosen, drawn twice in a hurry.
float line(vec2 p) {
    if (pick.w == 0.) return 0.; vec4 k = pick * 1200.; float t = (p.x - k.x) / (k.y - k.x); if (t < -.01 || t > 1.02) return 0.; float a = abs(p.y - k.z - 5. * sin(t * 3.) - 3. * noise2(vec2(p.x * .02, 1.)) + t * 6.), b = abs(p.y - k.z - 9. + 9. * t - 4. * noise2(vec2(p.x * .025, 9.)));
    return max(smoothstep(4.2, 1.6, a), .8 * smoothstep(3.6, 1.2, b) * step(.12, t) * step(t, .93));
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv, cm = uv * vec2(12.5, 18.75); float seed = leaf.x;
    vec4 ink = texture(marks, uv);
    // Paper: fibres, a warm middle, brown edges, a few spots of age.
    float tooth = noise2(cm * 62.) * .6 + noise2(cm * 145. + 3.) * .4, grain = fibres(cm * 9. + seed);
    vec3 paper = mix(vec3(.63, .535, .385), vec3(.72, .635, .48), noise2(cm * .35 + seed * 3.) * .6 + grain * .4);
    vec2 edge = min(uv, 1. - uv) * vec2(12.5, 18.75); float rim = min(edge.x + (uv.x < .5 ? 0. : 9.) * leaf.w + (uv.x > .5 ? 0. : 9.) * (1. - leaf.w), edge.y) + noise2(cm * 1.7 + seed) * .7;
    paper *= mix(vec3(.62, .49, .33), vec3(1.), smoothstep(-.1, 1.1, rim + .5 * (noise2(cm * 6.) - .5)));
    // Spots of age: many small ones with a hard heart and a soft rim.
    float spot = 0.; for (int k = 0; k < 2; k++) { vec2 q = cm * (k == 0 ? 1.1 : 3.7) + seed * 7., cell = floor(q), r = vec2(hash2(cell), hash2(cell + 31.7)); float size = .04 + .22 * r.x * r.y; float d = length(fract(q) - .3 - .4 * r) + .10 * (noise2(q * 9.) - .5); spot += step(.62, hash2(cell + 5.3)) * (smoothstep(size, size * .3, d) * .6 + smoothstep(size * 2.2, 0., d) * .35); } paper *= 1. - min(spot, 1.) * vec3(.10, .20, .32) * (k_spot(cm, seed));
    // Threads and splinters in the pulp, thumbed corners, and lead that somebody has rubbed over the page with a sleeve.
    float splinter = smoothstep(.80, .92, noise2(vec2(cm.x * 3. + noise2(cm * 2.) * 4., cm.y * 26.) + seed)) * .5 + smoothstep(.82, .94, noise2(vec2(cm.x * 31., cm.y * 3.5 + noise2(cm * 1.7) * 4.) + seed * 2.)) * .5; paper *= 1. - .10 * splinter * vec3(.8, 1., 1.2);
    float outer = leaf.w > .5 ? uv.x : 1. - uv.x, thumb = smoothstep(.30, .0, length(vec2(outer * .67, 1. - uv.y - .06)) + .10 * noise2(cm * 1.3)); paper *= 1. - .22 * thumb * (.6 + .5 * noise2(cm * 9.));
    float rubbed = texture(marks, uv + vec2(.004, .002) * noise2(cm), 4.5).r * .6 + texture(marks, uv + vec2(.012, .004), 6.).r * .6; paper *= 1. - .30 * min(rubbed, 1.) * min(written.x, 1.) * (.5 + .7 * noise2(vec2(cm.x * .8, cm.y * 4.)));
    // What stands on the other side of the leaf shows through a little.
    paper *= 1. - .07 * texture(marks, vec2(1. - uv.x, uv.y), 1.5).r * min(written.x, 1.);
    // Squares of half a centimetre, printed pale blue.
    vec2 g = abs(fract(cm * 2. + .5) - .5), w = fwidth(cm * 2.); vec2 l = 1. - smoothstep(w * .5 + .012, w * 1.5 + .014, g); float grid = max(l.x, l.y) * (.55 + .45 * noise2(cm * 3.)) * smoothstep(.45, .6, edge.x) * smoothstep(1.1, 1.2, uv.y * 18.75) * smoothstep(.45, .6, edge.y);
    paper = mix(paper, paper * vec3(.74, .83, .90), grid * .55);
    // Water that dried: a pale field with a dark line around it.
    if (leaf.y > 0.) { float b = blot(cm / 12.5, vec2(fract(seed * .37) * .9, .25 + fract(seed * .71) * 1.1), .22 + .16 * fract(seed * .53)); paper *= 1. - leaf.y * (.16 * smoothstep(.10, .0, abs(b - 1.)) * vec3(.6, .8, 1.) + .07 * step(b, 1.) * vec3(.5, .8, 1.)); }
    // What is written so far.
    float when = ink.a * 255., there = when < .5 ? 1. : when > 253.5 ? written.y : 1. - smoothstep(written.x * 254. - 1.5, written.x * 254. + .5, when);
    vec3 m = ink.rgb * there; m.r = max(m.r, line(uv * vec2(1200., 1800.)) );
    float lead = clamp(m.r * 2.1 - (1. - m.r) * (tooth - .40) * .8 * step(.01, m.r), 0., 1.), red = clamp(m.b * 1.1 - tooth * .35 * step(.01, m.b), 0., 1.);
    paper = mix(paper, paper * vec3(.50, .43, .38), m.g * .85 * (.8 + .3 * noise2(cm * 40.)));
    paper = mix(paper, vec3(.040, .039, .043), lead * .95); paper = mix(paper, vec3(.36, .035, .02), red * .85);
    // Frost that grows in from the corners.
    float ice = 0.; if (leaf.z > 0.) { float reach = min(edge.x, edge.y) + 1.8 * noise2(cm * .8 + seed) + .5 * noise2(cm * 5.) + .25 * noise2(cm * 17.); ice = smoothstep(leaf.z * 3.4, leaf.z * 3.4 - .9, reach); paper = mix(paper, vec3(.80, .85, .90), ice * (.35 + .5 * noise2(cm * 55.))); }
    // Held up in the open, the pencil throws a shadow that no shadow map is fine enough for.
    if (written.w > 0.) { bool hand = written.z > 5.; float turn = hand ? 1.38 : 1.60, high = hand ? .35 : .15; vec2 way = vec2(sin(turn), cos(turn)), d = cm - (vec2(written.z - (hand ? 10. : 0.), written.w) * vec2(12.5, 18.75) + vec2(-.04, .20) * (1. + high)); float t = dot(d, way), off = abs(d.x * way.y - d.y * way.x), wide = .12 + min(t, 1.8) * .14, soft = .10 + max(t, 0.) * .035 + high * .4; paper *= 1. - .52 * smoothstep(-.1, .5, t) * smoothstep(wide + soft, wide - soft, off); }
    s.baseColor = paper * i.instance.rgb; s.roughness = mix(mix(.86, .48, lead * .8), .35, ice * .6); s.specular = mix(.45, .8, max(lead, ice));
    // The tooth of the paper, the dents of the pencil and slow waves of damp.
    float h = tooth * .0000022 - lead * .000007 + noise2(cm * 1.1 + seed) * .00012 + ice * noise2(cm * 38.) * .00003;
    // Millimetres disappear in the coordinates of a wide land, so the slope comes from the place on the page and from how the book is turned.
    vec3 across = vec3(1., 0., 0.) + 2. * cross(lies.xyz, cross(lies.xyz, vec3(1., 0., 0.)) + lies.w * vec3(1., 0., 0.)), along = vec3(0., 0., 1.) + 2. * cross(lies.xyz, cross(lies.xyz, vec3(0., 0., 1.)) + lies.w * vec3(0., 0., 1.)); vec2 ux = dFdx(uv), uy = dFdy(uv);
    vec3 dx = across * ux.x * .125 + along * ux.y * .1875, dy = across * uy.x * .125 + along * uy.y * .1875, n = i.normal, r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1); vec3 slope = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); s.normal = normalize(abs(det) * n - slope);
}
