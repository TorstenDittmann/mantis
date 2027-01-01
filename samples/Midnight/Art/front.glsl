// The shopfront, brickwork, signs and lamps share one program.
// finish.x selects plain, brick, brushed steel, neon, tungsten or paving.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    float grit = noise2(p * 44.), cloud = noise2(p * 1.7);
    vec3 base = i.color.rgb * (.65 + .38 * grit + .2 * cloud);
    s.roughness = .52;
    if (finish.x == 1. || finish.x == 5.) {
        vec2 q = p * (finish.x == 1. ? vec2(3., 7.) : vec2(1., 1.6));
        q.x += .5 * mod(floor(q.y), 2.);
        vec2 gap = abs(fract(q) - .5);
        float edge = smoothstep(.44, .5, max(gap.x, gap.y));
        base *= (.72 + .34 * hash21(floor(q))) * (1. - .55 * edge);
        s.roughness = finish.x == 1. ? .74 : .19 + .22 * grit + .34 * edge;
    } else if (finish.x == 2.) {
        vec4 grain = vgpuBrushedGrain(vec3(p, .11), vec2(1., 0.), vec3(48., 48., 2.), 41u);
        float fade = 1. - smoothstep(.009, .04, fwidth(p.y));
        base = i.color.rgb * (.85 + .36 * grain.w * fade);
        s.normal = normalize(i.normal + vec3(0., .055 * grain.y * fade, 0.));
        s.metallic = .78;
        s.roughness = .28 + .14 * grain.w * fade;
    } else if (finish.x == 3.) {
        s.emissive = i.color.rgb * exposure.x * (3.1 + 2.5 * abs(dot(i.view, i.normal)));
    } else if (finish.x == 4.) {
        s.emissive = vgpuBlackbodyColor(i.color.r) * (5. * exposure.x);
        base = vec3(.1);
    }
    s.baseColor = base;
}
