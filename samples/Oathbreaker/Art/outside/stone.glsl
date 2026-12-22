// Dressed stone, for walls, floors, copings and carvings, outside and inside. The relief comes from the tile "ashlar",
// laid on from the sides in world space, so a mesh needs no texture coordinates of its own.
//   vertex color    x light that reaches the point, y sharpness of the edge (.5 is flat), z a number for the stone, w how open it lies to the sky
//   instance color  x is added to the number of the stone, y scales the light, z is 1 where dry and 0 where wet, w scales the openness to the sky
//   uv              x how much water runs over it, y soot. With COURSES: metres along the wall and up, and the joints are painted
//   tone   rgb of the stone, roughness
//   other  rgb of the second stone in the wall, how much the stones differ
//   coat   snow, moss, frost, dirt
//   span   metres that one tile covers, strength of the relief, with COURSES: height and length of a stone
// A number that is the same all over a stone still wavers in its last digit from pixel to pixel, and a hash would turn that into noise.
float steady(float n) { return floor(n * 4093. + .5) / 4093.; }
float seedOf(float n) { return fract(sin(n * 91.345 + 4.1) * 4375.85); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float open = clamp(i.color.x * i.instance.y, 0., 1.), edge = i.color.y, stone = fract(steady(i.color.z + i.instance.x)), sky = i.color.w * i.instance.w, wet = 1. - i.instance.z;
    float away = distance(p, cameraPosition());
#ifdef MATERIAL_COURSES
    // Far walls are plain faces. Their joints are painted, and fade out before they are thinner than a pixel.
    float row = floor(i.uv.y / span.z), part = fract(i.uv.y / span.z), shift = seedOf(row) * 7.;
    float along = i.uv.x / span.w + shift, column = floor(along), side = fract(along), cut = .30 + .4 * seedOf(column + row * 17.);
    float which = side < cut ? 0. : 1.; stone = seedOf(column * 2. + which + row * 31. + steady(i.color.z) * 9.);
    float across = min(min(abs(side - cut), side), 1. - side) * span.w, up = min(part, 1. - part) * span.z, blur = max(fwidth(i.uv.y), fwidth(i.uv.x)) + 1e-5;
    float joint = (1. - smoothstep(.010, .022 + blur, min(across, up))) * clamp(.06 / blur, 0., 1.);
    open *= 1. - .62 * joint; edge = .5; float streak = .45, soot = 0.;
#else
    float streak = i.uv.x, soot = i.uv.y;
#endif
    float a = seedOf(stone * 13. + .7), b = seedOf(stone * 29. + 3.1), c = seedOf(stone * 47. + 9.7);

    // The tile, turned and shifted from stone to stone.
    vec3 q = p / span.x + vec3(a, b, c) * 5.; vec3 dx = dFdx(p) / span.x, dy = dFdy(p) / span.x;
    vec3 w = abs(n); w = w * w * w * w; w /= w.x + w.y + w.z; w = max(w - .06, 0.); w /= w.x + w.y + w.z;
    vec4 t = vec4(0.); vec3 slope = vec3(0.), broad = vec3(0.); float flip = a < .5 ? 1. : -1.; vec4 o = vec4(0.);
    if (w.x > 0.) { vec4 g = textureGrad(ashlar, vec2(q.z * flip, q.y), vec2(dx.z * flip, dx.y), vec2(dy.z * flip, dy.y)); vec4 h = textureGrad(ashlar, q.yz * .23, dx.yz * .23, dy.yz * .23);
        t += w.x * g; o += w.x * h; slope += w.x * vec3(0., g.y * 2. - 1., (g.x * 2. - 1.) * flip); broad += w.x * vec3(0., h.x * 2. - 1., h.y * 2. - 1.); }
    if (w.y > 0.) { vec4 g = textureGrad(ashlar, q.xz, dx.xz, dy.xz); vec4 h = textureGrad(ashlar, q.zx * .23, dx.zx * .23, dy.zx * .23);
        t += w.y * g; o += w.y * h; slope += w.y * vec3(g.x * 2. - 1., 0., g.y * 2. - 1.); broad += w.y * vec3(h.y * 2. - 1., 0., h.x * 2. - 1.); }
    if (w.z > 0.) { vec4 g = textureGrad(ashlar, vec2(q.x * flip, q.y), vec2(dx.x * flip, dx.y), vec2(dy.x * flip, dy.y)); vec4 h = textureGrad(ashlar, q.yx * .23, dx.yx * .23, dy.yx * .23);
        t += w.z * g; o += w.z * h; slope += w.z * vec3((g.x * 2. - 1.) * flip, g.y * 2. - 1., 0.); broad += w.z * vec3(h.y * 2. - 1., h.x * 2. - 1., 0.); }
    float high = t.b, tint = t.a, cloud = o.a, low = o.b;
    vec3 m = normalize(n - span.y * (.62 * slope + .5 * broad));

    // The stone itself: two quarries, patches, a dark skin that wear and flakes open.
    float worn = clamp((edge - .55) * 3., 0., 1.), hollow = clamp((.45 - edge) * 3., 0., 1.);
    vec3 color = mix(tone.rgb, other.rgb, clamp((b - .5) * 2. * other.w + .5 * other.w + .5 * (cloud - .5), 0., 1.));
    color *= 1. + other.w * .72 * (c - .5); color *= .74 + .27 * tint + .20 * low + .12 * high;
    // Whole reaches of a wall have weathered darker or paler, and a few stones never matched.
    vec2 wall = vec2(p.x + p.z * 1.13, p.y); float reach = noise2(wall * vec2(.21, .27) + 3.) * .65 + noise2(wall * vec2(.63, .71) + 9.) * .35;
    color *= mix(1., mix(.58, 1.34, smoothstep(.22, .78, reach)), .35 + .65 * clamp(sky, 0., 1.)); color *= a > .95 ? .60 : a < .04 ? 1.32 : 1.;
    float rub = smoothstep(.45, .8, worn * (.6 + .7 * high));
    color = mix(color, color * 1.45 + .012, .65 * rub);
    float rough = tone.w + .12 * (tint - .5);

    // Dirt lies where a brush of rain cannot reach. Water leaves dark tongues below every ledge.
    float dirt = coat.w * clamp((1. - open) * .9 + .26 * smoothstep(.46, .12, high) + .5 * hollow, 0., 1.);
    color *= mix(vec3(1.), vec3(.30, .28, .27), clamp(dirt, 0., .92));
    float upright = 1. - abs(n.y);
    float tongue = smoothstep(.46, .78, noise2(vec2(wall.x * 2.9, wall.y * .16)) * .62 + noise2(vec2(wall.x * 9.7, wall.y * .43 + 7.)) * .38 + .16 * (cloud - .5));
    float gully = smoothstep(.56, .80, noise2(vec2(wall.x * .47, wall.y * .035 + 2.)) * .62 + noise2(vec2(wall.x * 1.9, wall.y * .06 + 5.)) * .38) * clamp(sky, 0., 1.) * coat.w;
    float run = clamp(max(streak, gully) * upright * (.35 + tongue), 0., 1.);
    color *= mix(vec3(1.), vec3(.34, .345, .36), .8 * run); rough = mix(rough, rough * .72, run * .6);
    // Lichen makes pale crusts on the open faces, moss sits in the joints and on the damp side.
    float crust = smoothstep(.60, .66, noise2(p.xz * 3.1 + p.y * vec2(2.3, 2.9)) * .55 + noise2(p.xz * 11. + p.y * vec2(9.1, 7.7)) * .3 + .2 * tint) * sky * coat.y;
    color = mix(color, mix(vec3(.30, .31, .25), vec3(.34, .25, .10), step(.83, b)), .55 * crust);
    float moss = coat.y * smoothstep(.55, .95, .55 * wet + .5 * (1. - high) + .45 * (cloud - .3) + .35 * hollow + .18 * m.y + .25 * run - .1);
    color = mix(color, vec3(.028, .040, .014) * (.6 + .9 * high), moss); rough = mix(rough, .95, moss);
    color *= mix(1., .16, clamp(soot, 0., 1.) * (.6 + .5 * cloud));
    color *= 1. - .42 * wet * (1. - moss); rough = mix(rough, .30 + .3 * high, .7 * wet * (1. - moss));

    // Snow lies on what faces up, frost whitens every little ledge of the relief.
    float facing = m.y * .72 + n.y * .28, drift = .30 * (noise2(p.xz * 1.9 + p.y * vec2(1.3, -1.7)) - .5) + .22 * (low - .5) + .16 * (high - .5);
    float snow = sky * coat.x * smoothstep(.52, .70, facing + drift + .10 * coat.x);
    float rime = sky * coat.z * smoothstep(.10, .55, m.y - .55 * n.y * step(n.y, 0.) + .5 * (cloud - .42) + .18 * (noise2(p.xz * 5. + p.y * vec2(3.1, -4.3)) - .5)) * (.35 + .65 * smoothstep(.35, .75, high));
    float white = clamp(max(snow, .62 * rime), 0., 1.);
    color = mix(color, vec3(.72, .77, .84), white); rough = mix(rough, .82, white);
    m = normalize(mix(m, n - .10 * broad, .75 * snow));

    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = clamp(rough, .16, 1.); s.normal = m;
    s.occlusion = open * mix(.72 + .5 * high, 1., max(snow, smoothstep(10., 40., away)));
}
