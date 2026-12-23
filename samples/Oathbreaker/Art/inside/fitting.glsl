// Furniture and everything small: the part number in the vertex color says what it is made of. Oak, iron, gold leaf, wax, bone, velvet,
// leather, paper, embers and plain stone. UV is how open the point lies and how sharp the edge is there.
//   i.instance  x seed, y burnt, z dust, w lit: candles glow under their flames and coals burn
//   dye    rgb of the velvet, w how worn it is
//   aged   x grime, y rubbed edges, z depth of the relief, w wear of the gilding
float rnd(float n) { return fract(sin(n * 127.1) * 43758.5453); }
// Where snow has come through the hole in the chapel's roof: x and z of its middle, and how far it reaches along both. ChapelSnow.cs says the same.
const vec4 fallen = vec4(2.6, -24., 5.4, 5.2);
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float part = floor(i.color.w + .5), seed = part * 3.7 + i.instance.x * 17.3, open = clamp(i.uv.x, 0., 1.), bend = i.uv.y, burnt = i.instance.y, lit = i.instance.w;
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), bx = dFdx(p), by = dFdy(p), face = abs(cross(bx, by));
    // The relief is read along the axis that the face looks along. For oak the picture's V always follows the grain.
    float along = part < 30. ? 1. : part < 60. ? 0. : part < 90. ? 2. : 1.; int look = face.x > face.y && face.x > face.z ? 0 : face.y > face.z ? 1 : 2;
    vec3 a, b; if (look == 0) { a = vec3(0., 0., 1.); b = vec3(0., 1., 0.); } else if (look == 1) { a = vec3(1., 0., 0.); b = vec3(0., 0., 1.); } else { a = vec3(1., 0., 0.); b = vec3(0., 1., 0.); }
    if (part < 90.) { vec3 g = along < .5 ? vec3(1., 0., 0.) : along < 1.5 ? vec3(0., 1., 0.) : vec3(0., 0., 1.); if (abs(dot(a, g)) > .5) { vec3 t = a; a = b; b = t; } }
    float size = part < 90. ? 1.35 : part < 105. ? 2.6 : part < 120. ? 3. : part < 140. ? 2.4 : part < 160. ? 4. : 1.3;
    vec2 uv = vec2(dot(p, a), dot(p, b)) * size + vec2(rnd(seed), rnd(seed + 5.)), dx = vec2(dot(bx, a), dot(bx, b)) * size, dy = vec2(dot(by, a), dot(by, b)) * size;
    vec3 t = part < 90. ? textureGrad(oak, uv, dx, dy).rgb : part < 105. ? textureGrad(iron, uv, dx, dy).rgb : part < 140. || part > 164. ? textureGrad(relief, uv, dx, dy).rgb : textureGrad(cloth, uv, dx, dy).rgb;
    vec3 broad = textureGrad(relief, uv * .21 / size * 1.4 + .3, dx * .3 / size, dy * .3 / size).rgb; float cloud = broad.b, own = rnd(seed + 1.) - .5, hollow = clamp((.48 - bend) * 4., 0., 1.), edge = smoothstep(.58, .82, bend + .12 * (t.b - .5)), depth = 1.;
    vec3 c; float rough, metal = 0.; vec3 glow = vec3(0.);
    if (part < 90.) {
        // Oak: black with age and polish, pale only where hands have worn it.
        c = mix(vec3(.050, .026, .014), vec3(.150, .080, .038), smoothstep(.25, .8, t.b + .3 * own)) * (1. + .5 * own) * (.7 + .6 * cloud); rough = .52 - .12 * t.b + .12 * cloud; c = mix(c, vec3(.27, .155, .075), edge * aged.y * .7); rough -= .10 * edge; depth = 1.1;
    } else if (part > 94. && part < 100.) {
        // Organ pipes: tin that was once bright, clouded and streaked, with a rub of silver on every lip.
        float dull = smoothstep(.30, .75, cloud + .25 * (t.b - .5) + .15 * own); c = mix(vec3(.52, .49, .44), vec3(.20, .175, .145), dull) + .15 * edge; metal = .95; rough = .30 + .26 * dull; depth = .35;
    } else if (part < 100.) {
        float rust = smoothstep(.42, .72, cloud + .30 * hollow + .25 * (t.b - .5) - .25 * edge); c = mix(vec3(.105, .10, .098), vec3(.32, .31, .30), edge * .7); metal = 1. - rust; rough = mix(.46 + .2 * (1. - t.b), .92, rust); c = mix(c, vec3(.115, .044, .018) * (.6 + .8 * t.b), rust); depth = .8;
    } else if (part < 105.) {
        // Gold leaf over red bole.
        float gone = smoothstep(.62, .80, cloud * .55 + .5 * edge * aged.w + .25 * (1. - t.b) * aged.w); c = mix(vec3(.95, .62, .24), vec3(.16, .030, .016), gone); metal = 1. - gone; rough = mix(.27 + .18 * cloud, .8, gone); depth = .35;
    } else if (part < 120.) {
        c = vec3(.47, .385, .25) * (.82 + .2 * cloud) * (.9 + .15 * own); rough = .36 + .12 * cloud; depth = .12; float thin = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.); glow = vec3(.62, .235, .055) * lit * (.16 + .5 * thin) * open;
    } else if (part < 140.) {
        c = mix(vec3(.24, .17, .10), vec3(.50, .41, .28), smoothstep(.2, .7, cloud + .3 * (t.b - .5) + .3 * edge)); rough = .62; depth = .5;
    } else if (part < 150.) {
        float rub = clamp(dye.w * smoothstep(.5, .85, cloud + .35 * edge), 0., 1.), rim = pow(1. - clamp(dot(n, i.view), 0., 1.), 3.); c = dye.rgb * (.55 + .7 * t.b) * (1. - .45 * rub) + dye.rgb * rim * 2.2 + rub * .03; rough = .93; depth = .5;
    } else if (part < 155.) { c = vec3(.075, .034, .018) * (.6 + .8 * cloud) + edge * .05; rough = .55; depth = .6; }
    else if (part < 160.) { c = vec3(.52, .43, .28) * (.65 + .5 * cloud); rough = .85; depth = .25; }
    else if (part < 165.) {
        float heat = lit * smoothstep(.30, .75, 1. - open + .55 * (cloud - .3) + .25 * hollow); c = mix(vec3(.030, .027, .026), vec3(.20, .19, .185), smoothstep(.5, .9, open) * t.b * .6); rough = .95; glow = vec3(5.4, .95, .075) * heat * heat; depth = .7;
    } else { c = vec3(.40, .375, .335) * (.75 + .3 * t.b) * (.8 + .4 * cloud); rough = .82; }
    if (part < 160.) {
        float grime = aged.x * smoothstep(.25, .9, (1. - open) + .5 * hollow + .4 * (cloud - .5)) * (part >= 105. && part < 120. ? .35 : 1.); c *= 1. - .72 * grime; rough = mix(rough, .9, grime * .7); metal *= 1. - .5 * grime;
        float lying = i.instance.z * smoothstep(.60, .95, n.y + .12 * (t.b - .5)) * (.35 + .65 * open); c = mix(c, vec3(.27, .255, .235), lying * .75); rough = mix(rough, .96, lying); metal *= 1. - lying * .8;
    }
    if (burnt > 0.) { float char_ = clamp(burnt * 1.6 - cloud * .8 + .25 * edge, 0., 1.); c = mix(c, vec3(.011, .010, .010) + .05 * edge, char_); rough = mix(rough, .88, char_); metal *= 1. - char_; depth += char_; }
    // Snow on everything below the hole but on wax.
    float snow = part >= 105. && part < 120. ? 0. : smoothstep(-.16, .20, 1. - length((i.position.xz - fallen.xy) / fallen.zw) + .8 * (cloud - .5) + .3 * (t.b - .5)) * smoothstep(.05, .62, n.y + .12 * (t.b - .5)) * step(-.3, i.position.y) * (i.position.y < 7.4 ? smoothstep(7.2, 6.7, abs(i.position.x)) : 1.);
    c = mix(c, vec3(.68, .80, .96) * (.86 + .2 * t.b), snow * .95); rough = mix(rough, .80, snow); metal *= 1. - snow; glow *= 1. - snow; depth *= 1. - .5 * snow; open = mix(open, 1., .8 * snow);
    s.baseColor = c; s.emissive = glow; s.alpha = 1.; s.metallic = metal; s.roughness = clamp(rough, .14, .98); s.occlusion = mix(1., open, .9);
    vec3 slope = (a * (t.r * 2. - 1.) + b * (t.g * 2. - 1.)) * aged.z * depth, r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1); vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14); float steep = length(lift); lift *= min(1., .8 / max(steep, 1e-6)); s.normal = normalize(n - lift);
}
