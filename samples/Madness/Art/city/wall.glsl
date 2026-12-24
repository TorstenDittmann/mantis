// The stones of the city. The uv count blocks along the wall and courses up it, the colour holds shade, kind (0 wall, .5 opening, 1 ledge or floor) and a number for the storey.
float mason(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
// A surface of the foundry, projected from three sides. Its facts hold how it slopes to the right and up, and in alpha how much light reaches a place.
vec3 leaning(vec4 a, vec4 b, vec4 c, vec3 w) {
    vec2 u = a.rg * 2. - 1., v = b.rg * 2. - 1., t = c.rg * 2. - 1.;
    return vec3(0., u.y, u.x) * w.x + vec3(v.x, 0., -v.y) * w.y + vec3(t.x, t.y, 0.) * w.z;
}
// How light the snow is, and how it leans along x and z.
vec3 cups(vec2 at) { vec4 a = texture(cdsnow, at); return vec3(clamp(.5 + (a.a - .86) * 3., 0., 1.), a.r, 1. - a.g); }
#define AROUND(map, mid, gain, at, tone, much) { vec3 o_ = (at) * vec3(1., -1., 1.); vec4 a_ = texture(map, o_.zy), b_ = texture(map, o_.xz), c_ = texture(map, o_.xy); lean += (much) * leaning(a_, b_, c_, w); tone = clamp(.5 + (dot(vec3(a_.a, b_.a, c_.a), w) - (mid)) * (gain), 0., 1.); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position + cdhome.xyz, n = i.normal; float away = distance(i.position, cameraPosition()), shade = i.color.r, kind = i.color.g;
    vec3 w = n * n; w *= w; w /= w.x + w.y + w.z; vec3 lean = vec3(0.); float close, broad, huge;
    // Each block has its own tone and lies a little differently in its bed.
    vec2 b = i.uv, id = floor(b), in_ = fract(b), wide = max(fwidth(b), vec2(1e-4)); float seen = 1. - smoothstep(.35, 1.1, max(wide.x, wide.y)), one = mason(id + i.color.b * 91.), two = mason(id.yx + 17. + i.color.b * 53.);
    vec3 q = p + (one - .5) * 9.; float near = 1. - smoothstep(40., 160., away); AROUND(cdslab, .88, 1.5, q / 2.6, close, near * .9) AROUND(cdgrit, .74, 1., q / 11., broad, .8) AROUND(cdgrit, .74, 1., p / 73., huge, .35)
    float tone = mix(broad, close, near * .6);
    vec3 stone = mix(vec3(.040, .044, .050), vec3(.062, .064, .067), one); stone = mix(stone, vec3(.082, .070, .058), .22 * smoothstep(.7, 1., two)); stone = mix(vec3(.050, .053, .058), stone, .35 + .65 * seen); stone *= .25 + 1.7 * tone; stone *= .5 + 1. * huge; stone *= mix(1., .55 + .9 * noise2(p.xz / 19. + p.y / 23.), .6);
    // Joints are dark from afar and real up close.
    vec2 gap = min(in_, 1. - in_) * vec2(2.6, 1.5), soft = wide * vec2(2.6, 1.5); float joint = 1. - min(smoothstep(.02, .07 + soft.x, gap.x), smoothstep(.02, .07 + soft.y, gap.y)); joint *= seen * step(kind, .3) * mix(1., .35, near) * (1. - smoothstep(60., 240., away)); seen *= 1. - .8 * smoothstep(90., 500., away); stone *= 1. - .75 * joint * mix(1., .30, smoothstep(60., 420., away));
    // Streaks run down where water once came from the crest.
    float bed = noise2(vec2((p.y + 9. * noise2(p.xz / 90.)) / 13., 3.)) * .6 + noise2(vec2(p.y / 4.1, p.x / 400.)) * .4; stone *= .45 + 1.1 * bed;
    float streak = noise2(vec2(dot(p.xz, vec2(.71, .69)) / .9, p.y / 26.)) * .6 + noise2(vec2(dot(p.xz, vec2(-.66, .75)) / 2.7, p.y / 40.)) * .4; stone *= mix(1., .55 + .9 * streak, .7 * (1. - abs(n.y)));
    float openness = shade; if (kind > .3 && kind < .7) { stone *= .05; }

    // Snow on whatever is level, rime on the side of the wind, ice in the joints.
    float drift = noise2(p.xz / 7.) * .5 + noise2(p.xz / 1.7) * .3 + tone * .4; float cover = smoothstep(.62, .80, n.y + (drift - .6) * .35); cover *= mix(1., .35 + .65 * smoothstep(.35, .6, noise2(p.xz / 260. + 9.)), smoothstep(300., 1800., away)); cover *= mix(1., .0, step(.3, kind) * step(kind, .7));
    float rime = smoothstep(.55, .95, dot(n, normalize(vec3(-.8, .25, -.45))) * .6 + (noise2(vec2(dot(p.xz, vec2(.8, .6)) / 6., p.y / 9.)) * .6 + noise2(vec2(dot(p.xz, vec2(-.6, .8)) / 2.1, p.y / 2.7)) * .4) * .45 + (1. - tone) * .25) * .55; // Around the mouths of the pass frost grows on every side, out of the breath that comes from them.
if (i.color.b >= 2.) { float thick = i.color.b - 2.; rime = max(rime * .5, .85 * smoothstep(.80 - .62 * thick, 1.05 - .55 * thick, noise2(vec2(dot(p.xz, vec2(.8, .6)) / 7., p.y / 9.)) * .5 + noise2(vec2(dot(p.xz, vec2(-.6, .8)) / 1.9, p.y / 2.3)) * .3 + (1. - tone) * .25)); stone *= 2.; }
    rime *= 1. - step(.3, kind);
    vec3 fall = cups(p.xz / 3.1); vec3 white = mix(vec3(.86, .85, .82), vec3(.91, .89, .86), drift); white *= mix(1., .55 + fall.r * .9, near);
    float all_ = max(cover, rime * (1. - cover)); s.baseColor = mix(stone, white, all_); s.roughness = mix(.86 - .22 * tone, .72, all_); s.metallic = 0.; s.specular = .6;
    s.normal = normalize(n + lean * (1. - all_) + vec3(fall.g - .5, 0., fall.b - .5) * .7 * cover * near); s.occlusion = clamp(openness, 0., 1.) * mix(clamp(tone * 1.6, .4, 1.), 1., all_) * (1. - .6 * joint);
}
