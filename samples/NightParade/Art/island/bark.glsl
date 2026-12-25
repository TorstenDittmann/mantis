//+ lib.glsl
// Bark of cedar. Moss climbs from the ground on the side that stays wet. Vertex color: light that reaches the place, how near the ground is, height in the tree.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float who = fract(dot(i.instance.rgb, vec3(7.3, 3.1, 5.7))); vec2 at = i.uv + vec2(0., who * 7.); vec4 c = texture(picture, at), d = texture(facts, at); mat3 to = frame(n, dFdx(p), dFdy(p), dFdx(i.uv), dFdy(i.uv));
    vec2 slope = d.xy * 2. - 1.; vec3 tilt = to[0] * slope.x - to[1] * slope.y; 
    // Whoever stands close sees single fibres. They are the same picture, five times as fine, and lie across the grain of the large one a little.
    float away = distance(p, cameraPosition()), near = 1. - smoothstep(1.2, 5., away), ply = .5;
    if (near > 0.) {
        vec2 fibre = vec2(at.x * 5.3 + at.y * .31, at.y * 2.3); vec4 e = textureLod(facts, fibre, log2(max(away, .3)) * 1.1 + .4); vec2 thin = e.xy * 2. - 1.; float open = smoothstep(.25, .75, d.a);
        tilt += near * open * .85 * (to[0] * thin.x - to[1] * thin.y); ply = mix(.5, textureLod(picture, fibre, log2(max(away, .3)) * 1.1 + .4).a, near * open);
    }
    float calm = mix(.42, 1., smoothstep(.6, 3., away)), wide = cloud(vec2(i.uv.x * 1.7 + who * 9., i.uv.y * .8)), high = i.color.b;
    vec3 color = mix(c.rgb, textureLod(picture, at, 5.).rgb, .95 * (1. - calm)) * mix(1. - .38 * calm, 1. + .38 * calm, ply) * mix(.70, 1.30, wide) * mix(vec3(1.), vec3(1.12, .96, .86), who); color = mix(color, vec3(dot(color, vec3(.35, .5, .15))) * vec3(1., .98, .95), .35 * smoothstep(.35, .75, wide));
    // The weather comes from the west and bleaches that side, in long streaks.
    float worn = smoothstep(.35, .95, .5 - .5 * n.x + .7 * (cloud(vec2(at.x * 5., at.y * .5)) - .5)); color = mix(color, vec3(dot(color, vec3(.4, .5, .3))) * vec3(1.12, 1.10, 1.06), .62 * worn);
    color = mix(color, vec3(dot(color, vec3(.35, .5, .3))), wood.w) * wood.rgb;
    float rough = d.b, light = mix(1., d.a, .4 + .6 * calm) * i.color.r;
    // The wet side looks north and to the ground.
    float wet = i.color.g * (.75 + .55 * dot(n, normalize(vec3(.35, .5, -.8)))) + .5 * (cloud(p.xz * 2.1 + p.y * 1.3) - .5) + .25 * (c.a - .5);
    float grown = smoothstep(.42, .66, wet);
    if (grown > 0.) { vec4 m = texture(mossy, i.uv * vec2(1.1, 2.2)); grown = clamp(grown + (m.a - .5) * grown * (1. - grown) * 3., 0., 1.); color = mix(color, m.rgb * .8, grown); rough = mix(rough, .95, grown); tilt *= 1. - .6 * grown; light = mix(light, i.color.r * (.5 + .5 * m.a), grown); }
    s.baseColor = color * mix(.58, 1., smoothstep(.45, 2.2, away)); s.roughness = rough; s.metallic = 0.; s.occlusion *= light; // A lamp in the hand shines along the bark. With its full relief every rib would be a bright stripe beside a black one.
    s.normal = normalize(n + tilt * mix(.36, 1.15, smoothstep(.7, 4., away))); s.specular = mix(.7, .3, grown); s.alpha = 1.;
}
