// A mushroom that shines from below. Vertex red is 1 on the hat and 0 on the stem, green is the way from the middle to the rim.
// The instance has the color of the light and, in alpha, how awake it is.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    float hat = i.color.r, out1 = i.color.g, under = smoothstep(.1, -.35, n.y) * hat, seed = fract(i.instance.a), awake = i.instance.a;
    float rim = pow(1. - abs(dot(n, normalize(i.view))), 2.);
    float gills = .55 + .45 * sin(i.uv.x * 6.2832 * 44.);
    float spots = smoothstep(.62, .72, noise2(i.uv * vec2(26., 9.))) * hat * (1. - under);
    vec3 tint = i.instance.rgb;
    vec3 skin = mix(vec3(.24, .22, .18), mix(vec3(.055, .020, .014), vec3(.010, .034, .034), out1) * (.7 + .5 * noise2(vec2(i.uv.x * 60., i.uv.y * 3.))), hat);
    s.baseColor = mix(skin, vec3(.09, .14, .13), spots * .6) * (.8 + .4 * noise2(i.position.xz * 21. + i.position.y * 17.));
    s.roughness = mix(.5, .8, under);
    s.metallic = 0.;
    float breath = .85 + .15 * sin(i.time * 1.1 + i.position.x * 1.7 + i.position.z);
    s.emissive = tint * breath * awake * (under * (.12 + .8 * gills * out1) + hat * (1. - under) * (.006 + .06 * pow(out1, 9.) + .10 * spots) + (1. - hat) * .10 * i.uv.y + .10 * rim * hat);
    s.alpha = 1.;
}
