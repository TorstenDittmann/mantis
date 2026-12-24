//+ lib.glsl
// Bark of cedar. Moss climbs from the ground on the side that stays wet. Vertex color: light that reaches the place, how near the ground is, height in the tree.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); vec4 c = texture(picture, i.uv), d = texture(facts, i.uv); mat3 to = frame(n, dFdx(p), dFdy(p), dFdx(i.uv), dFdy(i.uv));
    vec2 slope = d.xy * 2. - 1.; vec3 tilt = to[0] * slope.x - to[1] * slope.y; float who = fract(dot(i.instance.rgb, vec3(7.3, 3.1, 5.7)));
    float wide = cloud(vec2(i.uv.x * 1.7 + who * 9., i.uv.y * .8)), high = i.color.b;
    vec3 color = c.rgb * mix(.70, 1.30, wide) * mix(vec3(1.), vec3(1.12, .96, .86), who); color = mix(color, vec3(dot(color, vec3(.35, .5, .15))) * vec3(1., .98, .95), .35 * smoothstep(.35, .75, wide));
    float rough = d.b, light = d.a * i.color.r;
    // The wet side looks north and to the ground.
    float wet = i.color.g * (.75 + .55 * dot(n, normalize(vec3(.35, .5, -.8)))) + .5 * (cloud(p.xz * 2.1 + p.y * 1.3) - .5) + .25 * (c.a - .5);
    float grown = smoothstep(.42, .66, wet);
    if (grown > 0.) { vec4 m = texture(mossy, i.uv * vec2(1.1, 2.2)); grown = clamp(grown + (m.a - .5) * grown * (1. - grown) * 3., 0., 1.); color = mix(color, m.rgb * .8, grown); rough = mix(rough, .95, grown); tilt *= 1. - .6 * grown; light = mix(light, i.color.r * (.5 + .5 * m.a), grown); }
    s.baseColor = color; s.roughness = rough; s.metallic = 0.; s.occlusion *= light; s.normal = normalize(n + tilt * 1.15); s.specular = mix(.7, .3, grown); s.alpha = 1.;
}
