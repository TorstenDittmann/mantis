// The hillside: grass on the terraces, dry stone and earth on their banks, trodden paths and wet ground by the stream.
// lay holds what the village changes: red the mist of new land, green the paths, blue the water, alpha where grass gives way.

float stones(vec2 p, out float roll) {
    float row = floor(p.y);
    vec2 cell = vec2(p.x + .5 * mod(row, 2.) + .35 * hash21(vec2(row, 7.)), p.y);
    vec2 id = floor(cell), f = fract(cell) - .5;
    roll = hash21(id + 3.7);
    f += .1 * (vec2(hash21(id), hash21(id + 9.)) - .5);
    vec2 d = abs(f) - (.36 + .1 * roll);
    return 1. - smoothstep(-.06, .12, max(d.x, d.y));
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = i.normal;
    vec4 m = texture(lay, p.xz / 144. + .5);
    float far = smoothstep(25., 80., distance(p, cameraPosition()));
    float broad = noise2(p.xz * .11), mid = noise2(p.xz * .9 + 5.), fine = noise2(p.xz * 7.);

    vec3 grass = mix(vec3(.08, .155, .035), vec3(.205, .235, .07), smoothstep(.2, .85, broad * .7 + mid * .4));
    grass *= .74 + .32 * mix(fine, .5, far) + .22 * mid;
    float rough = .96;

    // Banks between the terraces are old walls, half lost to earth.
    float steep = smoothstep(.1, .28, 1. - n.y + .07 * (mid - .5));
    float a, b, ra, rb, bend = 1.4 * noise2(p.xz * .8) + .5 * noise2(vec2(p.x + p.z, p.y) * 2.6);
    a = stones(vec2(p.x * 1.7 + bend, p.y * 3.9 + bend * .35), ra);
    b = stones(vec2(p.z * 1.7 + bend, p.y * 3.9 + bend * .35), rb);
    float side = smoothstep(.35, .65, abs(n.x) / (abs(n.x) + abs(n.z) + .001));
    float stone = mix(a, b, side), roll = mix(ra, rb, side);
    vec3 earth = mix(vec3(.17, .105, .055), vec3(.25, .165, .09), mid);
    vec3 bank = mix(earth, mix(vec3(.17, .15, .125), vec3(.33, .295, .24), roll) * (.8 + .4 * fine), stone * smoothstep(.12, .4, broad + .3 * mid));
    // Grass hangs over the edge.
    bank = mix(bank, grass * .8, smoothstep(.55, .8, mid + .25 * fine) * .75);
    vec3 color = mix(grass, bank, steep);
    s.occlusion *= mix(1., .55 + .45 * stone, steep * (1. - far));

    // Paths, trodden bare in the middle.
    float path = smoothstep(.28, .62, m.g + .22 * (mid - .5) + .14 * (fine - .5));
    vec3 dirt = mix(vec3(.36, .255, .15), vec3(.47, .35, .22), mid) * (.8 + .35 * fine);
    color = mix(color, dirt, path * (1. - .6 * steep));

    // Wet sand and pebbles beside the water.
    float wet = smoothstep(.3, .75, m.b + .2 * (mid - .5));
    float pebble = smoothstep(.45, .8, noise2(p.xz * 5.));
    color = mix(color, mix(vec3(.12, .09, .06), vec3(.33, .31, .28), pebble * hash21(floor(p.xz * 4.))) , wet);
    rough = mix(rough, .5, wet);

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
