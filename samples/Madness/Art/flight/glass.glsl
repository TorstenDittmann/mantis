// The glass of the planes. UV runs from 0 to 1 over each pane, and the vertex color says how wide and high it is in metres (r, g) and whether it is one of the pilot's (b): 1 before the pilot, .9 before the guest.
//   frost   how far it has crept in from the edges, breath on it, scratches by ice, how wide the pilot has rubbed it clear, or below 0 the guest
float cloud(vec2 p) { return .5 * noise2(p) + .3 * noise2(p * 2.1 + 7.1) + .2 * noise2(p * 4.4 + 2.3); }
float chance(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
// Feathers of ice: a bent spine in each cell with barbs of uneven length, and where two meet the later one lies on top.
float feathers(vec2 p, float k) {
    float pixel = max(length(dFdx(p)), length(dFdy(p))), best = 0.;
    p += .55 * (vec2(noise2(p * .9 + k), noise2(p * .9 + vec2(4., 9. + k))) - .5) + .10 * (vec2(noise2(p * 4. + k), noise2(p * 4. + vec2(5., k))) - .5); vec2 cell = floor(p);
    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) {
        vec2 c = cell + vec2(float(a), float(b)), o = p - c - vec2(chance(vec3(c, 1. + k)), chance(vec3(c, 2. + k))); float turn = noise2(c * .4 + k) * 9. + chance(vec3(c, 3. + k)) * 1.3;
        float u = dot(o, vec2(cos(turn), sin(turn))) + .6, across = dot(o, vec2(-sin(turn), cos(turn))), v = abs(across), side = step(0., across);
        if (u < 0. || u > 1.25 || v > .5) continue;
        float q = (u - v * .75) * 24. + chance(vec3(c, 5. + k)) * 7. + side * .5, n = floor(q), r = chance(vec3(n, side * 3. + c.x, c.y + k)), d = 1. - abs(q - n - .5) * 2.;
        float wide = (1.25 - u) * smoothstep(0., .3, u) * (.20 + .30 * r), t = clamp(v / max(wide, .0001), 0., 1.), inside = step(v, wide) * smoothstep(1.25, .85, u);
        float soft = clamp(pixel * 24., 0., .5), barb = smoothstep(.25 + .6 * t - soft, .75 + .35 * t + soft, d) * (1. - .55 * t) * (.55 + .45 * r), hair = (u + v * 1.5) * 90.; hair = mix(1. - abs(fract(hair) - .5) * 2., .5, clamp(pixel * 140., 0., 1.));
        float thick = .011 * (1.15 - u) + pixel, spine = (1. - smoothstep(.001, thick, v)) * smoothstep(1.15, .9, u) * smoothstep(0., .05, u);
        best = max(best * (1. - .55 * inside * (1. - t)), max(spine * .9, inside * (barb * (.7 + .3 * hair) + .20 * (1. - t) * (.6 + .4 * hair))));
    }
    return best;
}
float fern(vec2 p) { return clamp(max(max(feathers(p * 1.5, 0.), .8 * feathers(p * 3.2 + 3., 11.)), .5 * feathers(p * 7.5 + 5., 23.)), 0., 1.); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = i.uv, m = i.color.rg * 2.; vec2 at = q * m; float edge = min(min(q.x, 1. - q.x) * m.x, min(q.y, 1. - q.y) * m.y), low = q.y * m.y;
    float grown = frost.x * .42, reach = edge + .05 * (cloud(at * 9.) - .5) + .10 * (cloud(at * 3.) - .5) + .10 * low, ice = smoothstep(grown, grown * .35 - .012, reach); float leaf = fern(at * 2.6 + i.color.b * 7.);
    float white = ice * mix(mix(.22, .80, smoothstep(.6, 0., reach / max(grown, .001))), 1., leaf) + smoothstep(grown * 1.5 + .02, grown * .8, reach) * leaf * leaf * .55 * step(.01, frost.x);
    // Late it closes over the middle too, in single flowers that grow together.
    float film = smoothstep(.36, .92, frost.x) * i.color.b, flower = smoothstep(.98 - 1.02 * film, 1.10 - .84 * film, cloud(at * 5. + 3.) + .45 * leaf); white = max(white, flower * mix(.34 + .28 * film, 1., leaf) * step(.01, film));
    // What the mitten has rubbed clear: arcs of an arm, with what it smears along.
    float hole = abs(frost.w);
    if (hole > .02 && (frost.w > 0. ? i.color.b > .95 : i.color.b > .85 && i.color.b < .95)) {
        vec2 o = (q - vec2(.60, .46)) * m * vec2(1., 1.25); float far = length(o), arc = length((q - vec2(.36, -.25)) * m), size = .10 + .26 * hole, ragged = far + .035 * (cloud(at * 11.) - .5) + .03 * (noise2(vec2(arc * 60., 3.)) - .5);
        float open = smoothstep(size, size * .72, ragged), smear = smoothstep(.55, .95, noise2(vec2(arc * 170., atan(o.y, o.x) * 1.5))) * .30; white *= mix(1., smear, open); white += .35 * smoothstep(.045, 0., abs(ragged - size * 1.02)) * step(.05, white);
    }
    float mist = frost.y * i.color.b * smoothstep(.36, .05, length((q - vec2(.42, .40)) * m)) * (.7 + .3 * cloud(at * 14.));
    float scratch = frost.z * smoothstep(.985, 1., noise2(vec2(at.x * 260. + at.y * 90., at.y * 9.))) * .35, dust = .02 + .05 * cloud(at * 5.) * (1. - edge);
    float cover = clamp(white * .93 + mist * .55 + scratch + dust, 0., 1.);
    s.baseColor = mix(vec3(.55, .60, .62), vec3(.86, .90, .95), clamp(white + mist, 0., 1.)); s.roughness = mix(.05, .75, clamp(white * 1.4 + mist, 0., 1.)); s.metallic = 0.; s.translucency = vec3(.75, .82, .9) * clamp(white + mist, 0., 1.);
    float slope = max(1. - abs(dot(normalize(i.normal), i.view)), 0.); s.alpha = clamp(cover + .10 * slope * slope * slope, 0., 1.); s.normal = normalize(i.normal);
}
