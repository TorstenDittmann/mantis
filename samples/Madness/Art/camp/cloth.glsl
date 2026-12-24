// Canvas of tents and tarpaulins, seen from both sides. UV is in metres. Vertex colour: tint, and in alpha how loose the cloth is.
//   look   how much light comes through, snow and frost on it, dirt, how torn its lower edge is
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
    vec3 n = normalize(i.normal);
    bool inside = dot(n, i.view) < 0.;
    if (inside) n = -n;
    vec2 uv = i.uv * 1.6;
    mat3 to = frame(n, i.position, i.uv);
    vec4 a = texture(weave, uv), d = texture(weavedata, uv);
    float old = cloud(i.uv * vec2(1.1, .8) + 3.), stain = smoothstep(.55, .8, cloud(i.uv * vec2(2.3, .7) + 11.));
    // Creases run away from where the cloth is held.
    vec2 q = i.uv * vec2(2.6, .55) + 1.4 * vec2(cloud(i.uv * .9), cloud(i.uv * .7 + 5.));
    float crease = noise2(q) + .5 * noise2(q * 2.7 + 4.) + .25 * noise2(q * 6.1);
    float e = .03;
    vec2 slope = vec2(noise2(q + vec2(e, 0.)) + .5 * noise2((q + vec2(e, 0.)) * 2.7 + 4.) + .25 * noise2((q + vec2(e, 0.)) * 6.1) - crease,
                      noise2(q + vec2(0., e)) + .5 * noise2((q + vec2(0., e)) * 2.7 + 4.) + .25 * noise2((q + vec2(0., e)) * 6.1) - crease) / e;
    vec3 color = s.baseColor * (.62 + .6 * a.r) * (.78 + .38 * old);
    color = mix(color, color * vec3(.62, .55, .45), (stain * .55 + .25 * smoothstep(.6, 1., old)) * look.z);
    vec2 bump = (d.xy * 2. - 1.) * .8 - slope * vec2(.16, .05);
    vec3 normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    float lies = 0.;
    if (!inside) {
        float up = n.y + .5 * (cloud(i.position.xz * 2.3 + i.position.y) - .5) + .35 * (crease - .85);
        lies = max(smoothstep(.66, .92, up), .55 * smoothstep(.62, .2, crease * .55 + .3 * a.a)) * look.y;
    }
    s.baseColor = mix(color, vec3(.80, .84, .89), lies);
    s.roughness = mix(.93, .82, lies);
    s.normal = normalize(mix(normal, n, lies * .5));
    s.translucency = color * look.x * (1. - .75 * lies) * (.7 + .5 * a.r);
    s.occlusion *= mix(1., d.w, .6);
    s.metallic = 0.;
    s.alpha = 1.;
}
