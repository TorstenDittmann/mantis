// The hillside: grass on the terraces, earth and roots on their banks, trodden paths and wet gravel by the stream.
// lay holds what the village changes: red the mist of new land, green the paths, blue the water, alpha where grass gives way.

// The color of grass at a place. grass.glsl and ground.glsl share it, so blades melt into the ground.
vec3 meadow(vec2 p) {
    float broad = noise2(p * .07), mid = noise2(p * .43 + 5.), small = noise2(p * 1.9);
    vec3 lush = vec3(.052, .122, .026), sunny = vec3(.15, .19, .045), dry = vec3(.235, .195, .075);
    vec3 c = mix(lush, sunny, smoothstep(.25, .8, broad * .5 + mid * .5));
    return mix(c, dry, .55 * smoothstep(.6, .9, mid * .55 + small * .45 + .2 * (broad - .5))) * (.8 + .36 * small);
}

// Round stones of many sizes lying side by side: how high, and a number for each.
vec2 gravel(vec2 p) {
    vec2 id = floor(p), f = fract(p);
    float near = 9., next = 9., roll = 0.;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            vec2 c = vec2(float(x), float(y));
            float h = hash21(id + c), d = length(c + vec2(h, hash21(id + c + 31.7)) * .8 + .1 - f);
            if (d < near) { next = near; near = d; roll = h; }
            else next = min(next, d);
        }
    return vec2(smoothstep(0., .38, next - near), roll);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = i.normal;
    vec4 m = texture(lay, p.xz / 144. + .5);
    float close = 1. - smoothstep(22., 62., distance(p, cameraPosition()));
    float broad = noise2(p.xz * .11), mid = noise2(p.xz * .9 + 5.), fine = noise2(p.xz * 7.), tiny = noise2(p.xz * vec2(23., 19.));

    vec3 grass = meadow(p.xz);
    // Between the blades it is dark.
    grass *= .6 + close * (.34 * fine + .3 * tiny) + (1. - close) * .34;
    float rough = .96;
    vec2 slope = close * (.5 * vec2(fine - noise2(p.xz * 7. + vec2(.7, 0.)), fine - noise2(p.xz * 7. + vec2(0., .7))) + .35 * vec2(tiny - .5));

    // Banks between the terraces: earth, roots and moss behind the stones.
    float steep = smoothstep(.2, .42, 1. - n.y + .12 * (mid - .5));
    vec3 q = p * vec3(3.1, 6.5, 3.1);
    float clod = noise2(vec2(q.x + q.z, q.y)), crumb = noise2(vec2(p.x + p.z, p.y) * 17.);
    vec3 bank = mix(vec3(.052, .034, .019), vec3(.16, .108, .062), clod * .7 + crumb * .3);
    bank = mix(bank, meadow(p.xz) * (.45 + .4 * crumb), smoothstep(.42, .72, mid + .4 * (clod - .5) + .3 * smoothstep(.5, .8, n.y)));
    // The cliff at the head of the valley is bare rock in leaning layers.
    float cliff = smoothstep(-44., -46.5, p.z + 2. * (mid - .5)) * smoothstep(.25, .5, 1. - n.y);
    if (cliff > 0.) {
        float lean = p.y + p.x * .16 + 1.2 * noise2(vec2(p.x * .3, p.y * .3));
        float ledge = noise2(vec2(lean * 1.5, 3.)), seam = noise2(vec2(lean * 5., p.x * .4)), split = smoothstep(.12, .5, noise2(vec2(p.x * 1.1 + .4 * noise2(p.xy * .7), p.y * .12)));
        vec3 rock = mix(vec3(.075, .07, .066), vec3(.29, .265, .235), ledge * .5 + seam * .35 + .15 * crumb) * (.45 + .55 * split);
        rock = mix(rock, vec3(.05, .085, .025), smoothstep(.55, .75, noise2(p.xy * .55)) * smoothstep(.35, .7, seam) * .8);
        bank = mix(bank, rock, cliff);
        slope += cliff * vec2(noise2(vec2(p.x * 1.1, p.y * .3)) - .5, seam - .5) * 1.5;
        rough = mix(rough, .8, cliff);
    }
    vec3 color = mix(grass, bank, steep);
    s.occlusion *= mix(1., .55 + .45 * clod, steep * (1. - cliff));

    // Paths, trodden bare in the middle, with small stones in them.
    float path = smoothstep(.28, .62, m.g + .26 * (mid - .5) + .2 * (fine - .5));
    vec2 grit = gravel(p.xz * 5.);
    float bits = grit.x * step(.62, grit.y) * close;
    vec3 dirt = mix(vec3(.2, .135, .08), vec3(.35, .25, .155), mid * .6 + fine * .4) * (.82 + .3 * tiny);
    dirt = mix(dirt, vec3(.34, .31, .27) * (.7 + .5 * grit.y), bits * .75);
    color = mix(color, dirt, path * (1. - .6 * steep));

    // Wet gravel beside and under the water.
    float wet = smoothstep(.32, .7, m.b + .3 * (mid - .5) + .14 * (fine - .5));
    vec2 big = gravel(p.xz * 2.1 + mid), small = gravel(p.xz * 5.3);
    vec2 bed = big.y > .55 ? big : small;
    vec3 pebble = mix(vec3(.1, .095, .085), mix(vec3(.3, .255, .2), vec3(.25, .27, .27), bed.y), fract(bed.y * 7.3)) * (.75 + .4 * fine);
    color = mix(color, mix(vec3(.035, .028, .02), pebble, bed.x), wet);
    slope = mix(slope, vec2(noise2(p.xz * 5.) - .5, noise2(p.xz * 5. + 9.) - .5) * .9 * close, wet);
    rough = mix(rough, .38, wet * (.5 + .5 * bed.x));
    s.normal = normalize(n + vec3(slope.x, 0., slope.y) * (1. - .5 * steep));

    // Where the piece in the hand would stand.
    if (mark.z > 0.) {
        float d = distance(p.xz, mark.xy);
        float ring = smoothstep(.16, .05, abs(d - mark.z)) * (.6 + .4 * step(.5, fract(atan(p.z - mark.y, p.x - mark.x) * 4.7746 + mood.y * .25)));
        float inside = .16 * smoothstep(mark.z, mark.z - .8, d);
        vec3 tint = mark.w > 0. ? vec3(1., .62, .16) : vec3(1., .13, .06);
        color = mix(color, tint, inside + ring * .7);
        s.emissive += tint * ring * .8 * mood.w;
    }
    s.baseColor = color;
    s.roughness = rough;
    s.metallic = 0.;
}
