// Wood, steel, rope and tin that stand in the snow. UV is in metres. The vertex colour tints the picture, and its alpha is 1 on an edge that wears.
//   span   metres that the picture covers along its U and V, and 1 when the grain of the thing runs along V
//   even   one over the mean colour of the picture, and its contrast
//   coat   nothing, how much of the picture shows, snow on what looks up, frost
//   gale   the way the wind blows on X and Z, how far it has polished what faces it, how dark and wet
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
    vec3 n = normalize(i.normal), p = i.position;
    vec2 metres = span.z > .5 ? i.uv.yx : i.uv, uv = metres / span.xy;
    mat3 to = frame(n, p, metres);
    vec4 a = texture(skin, uv), d = texture(skindata, uv);
    float edge = i.color.a, high = a.a;
    vec3 tint = s.baseColor * i.instance.rgb;
    vec3 color = tint * mix(vec3(1.), pow(clamp(a.rgb * even.rgb, vec3(.02), vec3(4.)), vec3(even.w)), coat.y);
    float rough = mix(s.roughness, d.z, .6), metal = s.metallic;
    color *= mix(1., .72 + .5 * cloud(metres * 1.9 + 3.), .7);
    color = mix(color, color * 1.7 + .03, smoothstep(.55, 1., edge + .4 * (high - .5)) * .5);
    // Ice for sand: the side toward the wind loses its paint and shines.
    float facing = clamp(dot(n.xz, -gale.xy), 0., 1.) * gale.z;
    float bare = smoothstep(.25, .6, facing + .35 * (cloud(i.uv * vec2(9., 2.)) - .5));
    color = mix(color, metal > .5 ? vec3(.72, .73, .74) : color * 1.8 + vec3(.10, .085, .065), bare * .85);
    rough = mix(rough, metal > .5 ? .16 : .8, bare);
    color *= 1. - .45 * gale.w;
    rough *= 1. - .5 * gale.w;
    vec2 bump = (d.xy * 2. - 1.) * coat.y * (1. - .8 * bare * metal);
    vec3 normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    // Rime in every hollow, and snow on whatever looks up.
    float rime = coat.w * smoothstep(.62, .25, high + .45 * (cloud(i.uv * 23.) - .5) + .25 * edge) * (1. - bare);
    float lies = smoothstep(.42, .7, n.y + .38 * (cloud(p.xz * 5. + p.y) - .5) + .3 * (normal.y - n.y)) * coat.z;
    lies = max(lies * step(.02, coat.z), rime * .7);
    color = mix(color, vec3(.80, .84, .89), lies);
    rough = mix(rough, .82, lies);
    s.baseColor = color;
    s.roughness = clamp(rough, .1, 1.);
    s.metallic = mix(metal, 0., lies);
    s.normal = normalize(mix(normal, n, lies * .7));
    s.occlusion *= mix(d.w, 1., lies);
    s.alpha = 1.;
}
