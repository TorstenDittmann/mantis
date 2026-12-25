// The rock beside a plane in the pass. The vertex color holds: how light the stone is, snow, and how open the place is. The uv are metres along the wall and up through its beds.
vec3 clifflean(vec4 a, vec4 b, vec4 c, vec3 w) { vec2 u = a.rg * 2. - 1., v = b.rg * 2. - 1., t = c.rg * 2. - 1.; return vec3(0., u.y, u.x) * w.x + vec3(v.x, 0., -v.y) * w.y + vec3(t.x, t.y, 0.) * w.z; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float away = distance(p, cameraPosition()); vec4 look = i.color; vec3 w = n * n; w *= w; w /= w.x + w.y + w.z; vec2 at = i.uv;
    // Rock breaks into flat pieces, snow is round.
    vec3 flat_ = normalize(cross(dFdx(p), dFdy(p))); if (dot(flat_, n) < 0.) flat_ = -flat_; n = normalize(mix(flat_, n, max(.25, smoothstep(.1, .5, look.g))));
    // The grain of the slate close by, and beds and cracks from afar. A big picture of small stones would look like a wall of bricks.
    vec3 q = p * vec3(1., -1., 1.) / 4.7; vec4 a = texture(cliff, q.zy), b = texture(cliff, q.xz), c = texture(cliff, q.xy); float near = 1. - smoothstep(60., 260., away), tone = mix(.62, clamp(dot(vec3(a.a, b.a, c.a), w) * 1.6 - .68, 0., 1.), near);
    vec2 bent = at + vec2(6. * noise2(at / 21.), 3. * noise2(at / 33. + 5.)); float beds = noise2(vec2(bent.x / 34., bent.y / 2.3)) * .5 + noise2(vec2(bent.x / 9., bent.y / .9)) * .3 + noise2(vec2(bent.x / 160., bent.y / 5.3)) * .4 - .1, chips = noise2(bent / vec2(3.1, 2.3)) * .6 + noise2(bent / vec2(1.3, 1.)) * .4, broad = noise2(at / vec2(140., 60.));
    float stain = noise2(vec2(bent.x / 5.2, at.y / 75.)) * .6 + noise2(vec2(bent.x / 1.9, at.y / 40.)) * .4;
    vec3 rock = mix(vec3(.050, .056, .066), vec3(.215, .210, .200), smoothstep(.15, 1.1, look.r * .75 + (beds - .5) * .6 + (broad - .5) * .5)); rock *= (.55 + .6 * tone) * (.55 + .9 * chips) * mix(1., .6, smoothstep(.52, .75, stain)); rock = mix(rock, rock * vec3(1.30, 1.03, .78), .4 * smoothstep(.55, .75, noise2(at / vec2(90., 37.) + 4.)));
    // Rime sits in the grain. Snow lies on whatever leans back, and clings under the ledges in streaks.
    float grain = noise2(at / vec2(2.6, 1.7)) * .5 + noise2(at / vec2(9., 5.)) * .5, rime = smoothstep(.55, .85, grain * .8 + (beds - .5) * .5 + n.y * .6 - .05) * .5; float cover = max(smoothstep(.25, .55, look.g + (grain - .5) * .4), smoothstep(.62, .80, n.y + (grain - .5) * .35 + (tone - .6) * .3));
    vec3 cups = vec3(texture(bank, p.xz / 7.3).rg - .5, 0.), white = mix(vec3(.80, .82, .85), vec3(.90, .89, .87), broad); float ripple = noise2(vec2(at.x / 4., p.y / 3.));
    s.baseColor = mix(mix(rock, white, rime), white * (.9 + .15 * ripple), cover); s.roughness = mix(.80 - .2 * tone, .72, cover); s.metallic = 0.; s.specular = .6;
    s.normal = normalize(n + clifflean(a, b, c, w) * .8 * near * (1. - cover) + vec3(0., (beds - .5) * .5, 0.) * (1. - cover) + vec3(cups.x, 0., cups.y) * .6 * cover * near); s.occlusion = look.b * mix(clamp(tone * 1.5, .4, 1.), 1., max(cover, 1. - near));
    // In the shade the snow below throws a cold light on whatever stands above it, as on the walls of the city.
    s.emissive = rock * (1. - cover) * skylight.rgb * vec3(.80, .95, 1.15) * .80 * (.65 - .35 * n.y) * s.occlusion;
}
