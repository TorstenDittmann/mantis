// Every surface of the castle, drawn from its position in the world. The color of the instance is its paint.

// Rows of blocks: a tone for each block in x, its joints in y and a slope at its edges in zw.
vec4 blocks(vec2 p, vec2 size, float joint) {
    float row = floor(p.y / size.y);
    p.x += size.x * (.5 * mod(row, 2.) + .2 * hash21(vec2(row, 3.)));
    vec2 cell = floor(p / size), at = p - (cell + .5) * size, edge = .5 * size - abs(at);
    float blur = max(fwidth(p.x), fwidth(p.y)), line = 1. - smoothstep(joint, joint + .03 + blur, min(edge.x, edge.y));
    float near = 1. - smoothstep(.05, .22, blur);
    vec2 slope = sign(at) * (1. - smoothstep(vec2(0.), vec2(joint + .05), edge));
    return vec4(hash21(cell + 7.), line * mix(.45, 1., near), slope * near);
}

vec2 flatten(vec3 p, vec3 n) {
    n = abs(n);
    return n.y > .75 ? p.xz : vec2(n.x > n.z ? p.z : p.x, p.y);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = i.normal, paint = i.instance.rgb;
    vec2 q = flatten(p, n);
    float cloud = noise2(q * .9) * .6 + noise2(q * 3.7) * .4, grain = noise2(q * 14.);
    vec3 along = abs(n.y) > .75 ? vec3(1., 0., 0.) : normalize(vec3(-n.z, 0., n.x)), up = cross(n, along);
#ifdef MATERIAL_MASONRY
#ifdef MATERIAL_ROUND
    q = vec2(i.uv.x * 12., p.y);
#endif
    bool top = n.y > .75;
    vec4 b = blocks(q, top ? vec2(1., .8) : vec2(.95, .42), .012);
    float moss = smoothstep(.55, .9, cloud + .5 * (1. - smoothstep(0., 1.6, p.y))) * .5;
    s.baseColor = paint * .8 * (.78 + .34 * b.x) * (.86 + .28 * cloud) * (.92 + .16 * grain);
    s.baseColor = mix(s.baseColor, paint * vec3(.62, .72, .42), moss);
    s.baseColor *= 1. - .5 * b.y;
    s.normal = normalize(n + (along * b.z * sign(dot(along, vec3(1.))) + up * b.w * sign(dot(up, vec3(1.)))) * .22);
    s.roughness = .92;
    s.occlusion *= 1. - .35 * b.y;
#endif
#ifdef MATERIAL_PLANKS
    vec4 b = blocks(q.yx * vec2(1., 1.), vec2(2.6, .24), .006);
    float fibre = noise2(vec2(q.y * 2., q.x * 34.));
    s.baseColor = paint * (.72 + .4 * b.x) * (.82 + .3 * fibre) * (1. - .55 * b.y);
    s.roughness = .75;
#endif
#ifdef MATERIAL_TILES
    float down = p.y * 1.35;
    vec2 t = vec2(abs(n.x) > abs(n.z) ? p.z : p.x, down);
#ifdef MATERIAL_ROUND
    t.x = i.uv.x * 14.;
#endif
    vec4 b = blocks(t, vec2(.34, .3), .008);
    float lap = fract(down / .3), seen = 1. - smoothstep(.08, .3, fwidth(down));
    s.baseColor = paint * (.7 + .5 * b.x) * (.85 + .25 * cloud) * (1. - .4 * b.y) * mix(.85, .62 + .5 * lap, seen);
    s.roughness = .7;
#endif
#ifdef MATERIAL_PLASTER
    s.baseColor = paint * .85 * (.86 + .2 * cloud) * (.95 + .1 * grain) * mix(.72, 1., smoothstep(0., .9, p.y));
    s.roughness = .95;
#endif
#ifdef MATERIAL_GRASS
    float broad = noise2(p.xz * .06) * .6 + noise2(p.xz * .21) * .4, tuft = noise2(p.xz * 2.3), blade = noise2(p.xz * 9.);
    s.baseColor = mix(vec3(.075, .13, .028), vec3(.17, .2, .06), smoothstep(.25, .8, broad)) * (.72 + .34 * tuft + .26 * blade);
    s.baseColor *= i.color.rgb;
    s.roughness = 1.;
#endif
#ifdef MATERIAL_DIRT
    float pebble = smoothstep(.72, .8, noise2(p.xz * 7.)), worn = noise2(p.xz * .5) * .6 + noise2(p.xz * 1.9) * .4;
    s.baseColor = paint * (.68 + .5 * worn) * (.9 + .2 * grain) * (1. + .35 * pebble);
    s.roughness = 1.;
#endif
#ifdef MATERIAL_COBBLES
    vec4 b = blocks(p.xz + .12 * vec2(noise2(p.xz * 1.7), noise2(p.zx * 1.3 + 4.)), vec2(.52, .4), .02);
    s.baseColor = paint * (.66 + .5 * b.x) * (.85 + .3 * cloud) * (1. - .55 * b.y);
    s.normal = normalize(n + (vec3(b.z, 0., b.w)) * .3);
    s.roughness = .88;
#endif
}
