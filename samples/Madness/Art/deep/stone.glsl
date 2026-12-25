// Dressed stone, floors and living rock of the halls below the ice. UV is in metres. The vertex colour is the tone of the stone, and its alpha is how
// much light reaches the point: low in a joint, 1 on the open face.
//   look    frost on edges and high places, damp that runs down, dust that lies, ice that covers the ground
//   gain    how much brighter the two pictures become
//   grain   metres of one repeat, relief, how much of the second picture lies on level places, how smooth something has polished it
// The directions on the surface in which the picture runs right and down, from the change between two pixels.
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal);
    vec2 uv = i.uv / grain.x;
    float away = distance(p, cameraPosition()), near = 1. - smoothstep(2.5, 7., away), light = i.color.a;
    // The foundry keeps the height beside the colour. Its stones are as dark as real ones, and the tone of a wall comes from its vertices, so they are lifted.
    vec4 aa = texture(stone, uv), aa2 = texture(stone, uv * 4.3 + .37);
    vec3 a = aa.rgb * gain.x, a2 = aa2.rgb * gain.x, d = vec3(texture(stonedata, uv).xy, aa.a), d2 = texture(stonedata, uv * 4.3 + .37).rgb;
    // Stone that has never seen the sun is greyer than this.
    a = mix(a, vec3(dot(a, vec3(.3, .55, .15))), .75);
    vec3 tone = i.color.rgb * i.instance.rgb;
    vec3 color = tone * a * mix(vec3(1.), .35 + a2 * 2.1, .55 * near);
    vec2 bump = (d.xy * 2. - 1.) * grain.y + (d2.xy * 2. - 1.) * .6 * near * grain.y;
    float high = d.z, rough = .9 - .1 * high;

    // Where a thing is worn, the stone is lighter, and dirt sits in the joints.
    float edge = smoothstep(.5, .8, light) * (1. - smoothstep(.88, .99, light));
    // From afar the worn line is thinner than a pixel and would be drawn as dashes, so it goes.
    edge *= 1. - smoothstep(.12, .45, fwidth(light));
    color *= 1. + .3 * edge * high;
    color *= mix(.3, 1., smoothstep(.15, .85, light + .2 * (high - .5)));

    // What lies on level places: grit that gathers in low spots and along the walls.
    vec2 g = p.xz / 2.;
    float level = smoothstep(.55, .85, n.y), wide = cloud(p.xz * .55 + 3.);
    vec4 bb = texture(over, g);
    vec3 b = bb.rgb * gain.y, e = vec3(texture(overdata, g).xy, bb.a);
    float lies = level * clamp(smoothstep(.62 - .5 * grain.z, .82 - .5 * grain.z, wide + .3 * (e.z - .5) + .35 * (1. - light)), 0., 1.) * step(.001, grain.z);
    color = mix(color, vec3(.30, .30, .29) * b * 1.15, lies);
    rough = mix(rough, .95, lies);
    // Fine dust, half a million years of it.
    float dust = look.z * smoothstep(.2, .8, n.y) * smoothstep(.2, .7, cloud(p.xz * 1.9 + 11.) + .25 * (.6 - high));
    color = mix(color, vec3(.15, .145, .135), clamp(dust, 0., 1.) * .75);

    // Water came through the joints once, and runs down the wall as a dark, smooth stain.
    vec2 w = vec2(dot(p.xz, vec2(.83, .56)), p.y);
    float run = smoothstep(.56, .78, noise2(w * vec2(2.3, .22)) * .7 + .35 * noise2(w * vec2(9., .6))) * (1. - level);
    float damp = look.y * max(run, .75 * level * smoothstep(.5, .7, cloud(p.xz * .8 + 60.)));
    color *= 1. - .5 * damp;
    rough = mix(rough, .3 + .3 * high, damp * .85);

    // Frost grows out of joints and corners, where the damp comes through, and creeps a hand's breadth over the stone. The open face stays bare.
    float grit = hash21(floor(i.uv * 900.)), joint = smoothstep(.985, .60, light), feather = noise2(w * 63. + p.z * 11.) * .6 + noise2(w * 171. + p.z * 29.) * .4;
    float grow = cloud(w * 1.4 + p.x * .3) * .50 + .20 * noise2(w * 13.) + .62 * joint;
    float frost = look.x > 0. ? smoothstep(1.02 - .46 * look.x, 1.20 - .40 * look.x, grow) : 0.;
    color = mix(color, vec3(.30, .335, .36) * (.75 + .35 * feather * near), frost * .55);
    rough = mix(rough, .62 + .3 * grit, frost);
    // Needles that stand up from the stone catch the light on one side.
    bump += frost * near * .5 * (vec2(noise2(i.uv * 95.), noise2(i.uv * 95. + 31.)) - .5);

    // Ice on the ground: black, clear, with cracks and white where air is in it.
    float pool = look.w > 0. ? level * smoothstep(1.02 - look.w, 1.06 - look.w, wide * .9 + .22 * (1. - high) + .2 * (1. - light)) : 0.;
    float crack = smoothstep(.022, .0, abs(cloud(p.xz * 1.1 + 5.) - .5)) + .6 * smoothstep(.02, .0, abs(cloud(p.xz * 2.7 + 21.) - .47));
    float air = smoothstep(.55, .8, cloud(p.xz * 3.1 + 40.));
    vec3 ice = mix(color * vec3(.35, .45, .5), vec3(.34, .43, .48), clamp(.10 + .5 * crack + .45 * air, 0., 1.));
    color = mix(color, ice, pool * .92);
    rough = mix(rough, .10 + .30 * air + .25 * crack, pool);
    bump *= 1. - .9 * pool;

    // Something slides over it, again and again.
    rough = mix(rough, .16 + .12 * high, grain.w);
    bump *= 1. - .75 * grain.w;
    color *= 1. - .25 * grain.w;

    s.baseColor = color;
    s.normal = normalize(frame(n, p, i.uv) * vec3(bump.x, -bump.y, 1.));
    s.roughness = clamp(rough, .06, 1.);
    s.metallic = 0.;
    s.specular = mix(.7, 1., max(damp, pool));
    s.occlusion *= light;
    s.alpha = 1.;
}
