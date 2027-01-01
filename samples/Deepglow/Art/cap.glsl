// A mushroom that shines from below. Vertex red is 1 on the hat and 0 on the stem, green is the way from the middle to the rim.
// The instance has the color of the light and, in alpha, a phase for the markings and pulse.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    float hat = i.color.r, out1 = i.color.g, under = (1. - smoothstep(-.35, .1, n.y)) * hat;
    float rim = pow(max(0., 1. - abs(dot(n, normalize(i.view)))), 2.);
    // Polar coordinates keep the markings continuous at the seam and the crown.
    // Each stalk has its own pattern and pulse, fixed to the mesh as the eye moves.
    float a = i.uv.x * 6.2831853, seed = i.instance.a;
    vec2 ray = vec2(cos(a), sin(a)), uv = ray * out1;
    float mottling = noise2(uv * 3.5 + seed);
    float grain = noise2(uv * 36. + seed);
    float gills = .48 + .36 * sin(44. * a + 4. * mottling) + .16 * sin(88. * a + grain);
    float streak = noise2(ray * 29. + out1 * 1.7 + seed) * out1;
    float flecks = noise2(uv * 14. + seed + .36 * mottling) + .18 * grain;
    float spots = smoothstep(.73, .92, flecks) * hat * (1. - under);
    vec3 tint = i.instance.rgb;
    vec3 skin = mix(vec3(.24, .22, .18), mix(vec3(.086, .032, .026), vec3(.013, .058, .046), out1) * (.42 + .61 * mottling + .56 * grain), hat);
    s.baseColor = mix(skin, vec3(.14, .22, .18), spots * .7);
    s.roughness = mix(.34 + .3 * grain, .8, under);
    s.metallic = 0.;
    float breath = .95 + .15 * sin(i.time * 1.1 + seed);
    float glow = .003 + .018 * mottling + .05 * streak * streak + .046 * pow(out1, 8.) + .105 * spots;
    s.emissive = tint * breath * (under * (.085 + .68 * gills * out1) + hat * (1. - under) * glow + (1. - hat) * .10 * i.uv.y + .064 * rim * hat);
    s.alpha = 1.;
}
