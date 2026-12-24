// Window glass with a room behind it. The view ray goes on into a box, so the room shifts as the camera moves.
// room: width, height, depth of one room in metres; w: 1 for a shop.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), d = -i.view;
    if (dot(n, i.view) < 0.) n = -n;
    vec3 across = normalize(cross(vec3(0., 1., 0.), n));
    vec3 ray = vec3(dot(d, across), d.y, max(-dot(d, n), .02));
    vec2 at = i.color.xy + i.data.xy;
    if (dot(across, vec3(1.)) < 0.) { at.x = -at.x; }
    vec2 cell = floor(at / room.xy); float seed = hash21(cell + floor(i.data.w * 91.));
    vec3 o = vec3(at - cell * room.xy, 0.);
    // The ray ends on a wall, the floor or the ceiling of the room. A photograph, taken from the window, is projected on all of them.
    vec3 wall = (vec3(ray.x > 0. ? room.x : 0., ray.y > 0. ? room.y : 0., room.z) - o) / (abs(ray) + 1e-4) * sign(ray + 1e-6);
    vec3 e = o + ray * min(abs(wall.x), min(abs(wall.y), wall.z));
    vec2 h = .5 + (e.xy - room.xy * .5) / (e.z * .5 + room.xy * .5) * .5;
    h = clamp(vec2(h.x, 1. - h.y), .012, .988);
    float pick = room.w < .5 ? 6. + floor(seed * 2.) : floor(seed * 6.);
    vec3 inside = textureLod(goods, (vec2(mod(pick, 4.), floor(pick / 4.)) + h) / vec2(4., 2.), room.w < .5 ? 1. : 0.).rgb;
    float lit = i.instance.x * soaked.w;
    // Some lamps die later than others.
    lit *= step(fract(seed * 13.7), i.instance.y);
    vec3 warm = mix(vec3(1., .74, .46), vec3(.86, .94, 1.), i.instance.z);
    // Without a lamp there is still the daylight that falls in through the windows.
    vec3 day = hazecolor.rgb * sunward.w * (room.w < .5 ? .62 : .40);
    vec3 glow = inside * (warm * lit + day);
    // Blinds or a curtain in some of the upper windows.
    if (room.w < .5) {
        float drawn = fract(seed * 5.3), blind = step(o.y / room.y, 1.) * step(1. - drawn * .8, fract(at.y / room.y));
        vec3 cloth = vec3(.34, .32, .28) * (.75 + .25 * sin(at.x * 60.));
        glow = mix(glow, cloth * (lit * .5 + day * 1.1), blind * step(.35, drawn));
        s.baseColor = mix(s.baseColor, cloth * .35, blind * step(.35, drawn));
    }
    vec4 dirt = texture(grunge, at * .37 + i.data.w), run = texture(grunge, vec2(at.x * .9, at.y * .08));
    float film = smoothstep(.45, .95, dirt.r) * .5 + smoothstep(.5, .9, run.g) * .4;
    s.baseColor = mix(s.baseColor, vec3(.09, .08, .065), film * .5);
    float fresnel = .04 + .96 * pow(1. - abs(dot(n, i.view)), 5.);
    glow = mix(vec3(dot(glow, vec3(.3, .6, .1))), glow, .72);
    s.emissive = glow * (1. - fresnel) * (1. - film * .5) * .52;
    s.roughness = .04 + film * .35;
    s.metallic = 0.;
    // Old glass is never quite flat.
    s.normal = normalize(n + across * (noise2(at * 1.7 + i.data.w * 9.) - .5) * .035 + vec3(0., 1., 0.) * (noise2(at * 1.3 + 4.) - .5) * .03);
    s.alpha = 1.;
}
