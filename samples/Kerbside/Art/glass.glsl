// A pane before a room. The view goes on through the glass into a box and looks up what it meets in a panorama of a real
// room. uv is the place on the pane in metres from the room's corner. color holds the room's picture, a seed and its size:
// twenty times the width before the point and a tenth of the height behind it.
vec3 look(float room, vec3 way, float far) {
    vec2 at = vec2(atan(way.x, way.z) / 6.2831853 + .5, acos(clamp(way.y, -1., 1.)) / 3.1415927);
    at = clamp(at, vec2(.004, .006), vec2(.996, .994));
    vec2 cell = vec2(mod(room, 2.), floor(room / 2.));
    return textureLod(rooms, (cell + at) / vec2(2., 8.), far).rgb;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), across = normalize(cross(vec3(0., 1., 0.), n));
    float room = floor(i.color.r * 32.), seed = fract(i.color.g), wide = floor(i.color.b) / 20., high = fract(i.color.b) * 10.;
    bool shop = i.color.g >= 1.5;
    float deep = shop ? 7.5 : 4.6, dist = distance(i.position, cameraPosition());
    vec3 to = -i.view, d = vec3(dot(to, across), to.y, max(.02, -dot(to, n))), from = vec3(i.uv, 0.);
    // The nearest of the walls, the floor or the ceiling, and the back.
    vec3 size = vec3(wide, high, deep), wallAt = mix(vec3(0.), size, step(vec3(0.), d)), t = (wallAt - from) / (abs(d) + 1e-4) * sign(d + 1e-6);
    float hit = min(min(abs(t.x), abs(t.y)), t.z);
    vec3 place = from + d * hit, eye = vec3(size.x * .5, min(1.6, high * .55), deep * .42);
    vec3 way = normalize((place - eye) * vec3(clamp(5. / wide, .5, 1.4), 1., 1.));
    float turned = shop ? 0. : 3.1415927 * floor(seed * 7.99) / 4., c = cos(turned), q = sin(turned);
    way = vec3(way.x * c + way.z * q, way.y, way.z * c - way.x * q);
    vec3 inside = look(room, way, clamp(log2(dist * .16), 0., 5.));
    // Lamps in bars are warm, but the photographs make them orange.
    inside = mix(inside, vec3(dot(inside, vec3(.3, .5, .2))) * vec3(1.08, .98, .82), .55 * smoothstep(.35, .8, (inside.r - inside.b) / (inside.r + .02)));
    inside *= inside * .55 + .55;
    // Homes and offices are lit one after another. Shops are open.
    float when = hash21(vec2(seed * 71., room)), lit = shop ? 1. : smoothstep(when * 1.5 - .35, when * 1.5 - .25, dusk.x + .32);
    float falls = 1. / (1. + .035 * place.z * place.z);
    vec3 light = inside * (shop ? 1.25 : .75 + .5 * when) * falls * mix(.045, 1., lit);
    if (!shop) {
        // Curtains and blinds hang behind most of the panes and glow when a lamp is on.
        float cover = hash21(vec2(seed * 13., 3.)), fold = .5 + .5 * sin(i.uv.x * 38. + 3. * sin(i.uv.x * 7.));
        bool blind = room > 14.5 || room < 8.5;
        float drawn = blind ? step(high * (.35 + .75 * cover), i.uv.y) : step(abs(i.uv.x / wide - .5) * 2., 1.01) * step(cover * 1.25, abs(i.uv.x / wide - .5) * 2.);
        float slat = blind ? .55 + .45 * smoothstep(.15, .4, abs(fract(i.uv.y * 14.) - .5)) : .55 + .45 * fold;
        vec3 cloth = mix(vec3(.62, .5, .34), vec3(.6, .62, .62), hash21(vec2(seed * 5., 9.))) * slat;
        light = mix(light, cloth * mix(.02, .42 + .3 * when, lit), drawn * .93);
        s.baseColor = mix(vec3(.012, .015, .017), cloth * .35, drawn);
    } else s.baseColor = vec3(.012, .015, .017);
    // Fingerprints, dust in the corners and what the rain has left.
    float smear = noise2(i.uv * vec2(2.3, 1.1) + seed * 30.) * noise2(i.uv * vec2(17., 5.));
    s.emissive = light * dusk.w * (1. - .35 * smear);
    s.baseColor += vec3(.05, .048, .042) * smear;
    s.metallic = 0.;
    s.roughness = .34;
    s.normal = normalize(n + across * .012 * (noise2(i.position.xy * .9 + i.position.z) - .5) + vec3(0., .012, 0.) * (noise2(i.position.zy * .8) - .5));
}
