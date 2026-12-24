// Floors that nobody waxed for thirty years: a photographed pattern, a path of footsteps, dust along the walls and water
// below the windows. UV is in meters.
//   look   length of the picture's repeat in meters, gloss of what is polished, dust, relief
//   marble 1 for slabs that lie diagonally, how deep the color of the picture is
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
    vec3 p = i.position;
    vec2 uv = i.uv;
    mat3 to = frame(normalize(i.normal), p, uv);
    float near = 1. - smoothstep(4., 9., distance(p, cameraPosition()));
    vec2 q = uv / look.x;
    if (marble.x > .5) q = mat2(.7071, .7071, -.7071, .7071) * q;
    vec4 a = texture(laid, q), d = texture(laiddata, q);
    vec3 color = s.baseColor * mix(vec3(dot(a.rgb, vec3(.3, .6, .1))), a.rgb, marble.y);
    color = mix(color, color * a.rgb * 1.7, .3);
    vec2 bump = (d.xy * 2. - 1.) * look.w;
    if (marble.x > .5) bump = bump * mat2(.7071, .7071, -.7071, .7071);
    float rough = clamp(look.y + (d.z - .5) * .7, .1, 1.), high = a.a;
    // Dirt sits in the joints and steps polished the middle.
    float dull = cloud(uv * .8 + 4.), dirt = smoothstep(.45, .1, high);
    color *= mix(1., .5, dirt) * (.72 + .5 * dull);
    float dust = look.z * smoothstep(.35, .75, cloud(uv * 1.3 + 40.) + .25 * noise2(uv * 9.) - .1);
    color = mix(color, vec3(.17, .155, .13), clamp(dust, 0., 1.) * .5);
    rough = mix(rough, .93, clamp(dust, 0., 1.) * .8);
    // Old water: dark rims, and a few puddles that never dried.
    float pool = cloud(uv * vec2(.55, .6) + 11.), rim = smoothstep(.03, .0, abs(pool - .64));
    color *= 1. - .25 * smoothstep(.6, .7, pool) - .2 * rim;
    float scuff = smoothstep(.8, .92, noise2(mat2(.94, .34, -.34, .94) * uv * vec2(150., 5.))) + smoothstep(.82, .93, noise2(mat2(.5, .87, -.87, .5) * uv * vec2(140., 7.)));
    rough += .14 * scuff * near * (1. - dirt);
    s.baseColor = color;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= d.w;
    s.roughness = clamp(rough, .09, 1.);
    // The vertex keeps its wear there, and a solid surface leaves no hole in a saved picture.
    s.alpha = 1.;
}
