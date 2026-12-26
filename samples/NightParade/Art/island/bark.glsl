//+ lib.glsl
// Bark in long plates, as a flat brush would pull them down the trunk. Each plate has one tone. Moss climbs from the ground on the side that stays wet. Vertex color: light that reaches the place, how near the ground is, height in the tree.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float who = fract(dot(i.instance.rgb, vec3(7.3, 3.1, 5.7))), wide = cloud(vec2(i.uv.x * 1.7 + who * 9., i.uv.y * .8));
    vec2 q = vec2(i.uv.x * 7. + .9 * (cloud(vec2(i.uv.x * 3., i.uv.y * 2.2) + who * 5.) - .5), i.uv.y * 1.6); float row = floor(q.x); q.y += 7. * chance(vec2(row, who * 31.)).x; vec3 own = chance(vec2(row, floor(q.y)) + 5.); float groove = smoothstep(.0, .16, fract(q.x)) * smoothstep(.0, .05, fract(q.y));
    vec3 color = mix(vec3(.066, .040, .036), vec3(.158, .092, .060), smoothstep(.15, .75, own.x)); color = mix(color, vec3(.235, .155, .108), smoothstep(.80, .84, own.y)) * mix(.80, 1.18, smoothstep(.40, .60, wide)) * mix(vec3(1.), vec3(1.12, .96, .86), who) * mix(.55, 1., groove);
    // The weather comes from the west and bleaches that side.
    float worn = smoothstep(.45, .75, .5 - .5 * n.x + .6 * (wide - .5)); color = mix(color, vec3(dot(color, vec3(.4, .5, .3))) * vec3(1.16, 1.10, 1.04), .55 * worn);
    color = mix(color, vec3(dot(color, vec3(.35, .5, .3))), wood.w) * wood.rgb;
    float wet = i.color.g * (.75 + .55 * dot(n, normalize(vec3(.35, .5, -.8)))) + .5 * (cloud(p.xz * 1.6 + p.y * 1.1) - .5), grown = smoothstep(.50, .57, wet); color = mix(color, mix(vec3(.040, .070, .026), vec3(.100, .138, .040), smoothstep(.40, .60, cloud(p.xz * 2.3 + p.y))), grown);
    s.baseColor = color * mix(vec3(.62, .60, .74), vec3(1.), i.color.r); s.roughness = .9; s.metallic = 0.; s.occlusion *= i.color.r; s.specular = .3; s.alpha = 1.;
}
