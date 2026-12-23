// An engraved latten border. UV is metres along the strip and 0 to 1 across it. The vertex color carries the light that
// reaches the point, the sharpness of its edge and its depth in a crevice, measured by armory.cs.
//   bare  rgb of the clean brass, roughness
//   tall  height of the strip in metres, where the lettering starts
void surface(inout Surface s, SurfaceInput i) {
    float open = i.color.x, bend = i.color.y, plate = i.color.w * 255.;
    vec2 at = vec2((i.uv.x - tall.y) / (tall.x * 22.) + .5, 1. - i.uv.y);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec4 cut = texture(oath, at); vec4 g = texture(grain, vec2(i.uv.x, i.uv.y * tall.x) * 9. + plate * .13);
    float line = cut.b, hack = cut.a;
    float cloud = noise2(vec2(i.uv.x * 90., i.uv.y * 1.6) + plate) * .6 + noise2(vec2(i.uv.x * 330., i.uv.y * 5.)) * .4;
    float convex = clamp((bend - .56) * 4., 0., 1.);
    float grime = clamp(smoothstep(.35, .95, 1. - open + .55 * (cloud - .3)) + .5 * smoothstep(.1, 0., min(i.uv.y, 1. - i.uv.y)), 0., 1.);
    float rub = max(convex, .5 * smoothstep(.45, .75, cloud)) * (1. - line);
    vec3 color = mix(bare.rgb * .62, bare.rgb * 1.12, clamp(rub + .35 * g.b, 0., 1.));
    color = mix(color, vec3(.050, .036, .020), .8 * grime);
    // Black niello fills the letters. A chisel went through some of them later and shows clean metal.
    color = mix(color, vec3(.010, .009, .008), line * (1. - hack));
    color = mix(color, bare.rgb * 1.35, hack * .8);
    s.baseColor = color; s.alpha = 1.;
    s.metallic = 1. - .85 * line * (1. - hack) - .4 * grime;
    s.roughness = clamp(bare.w + .26 * grime + .22 * line * (1. - hack) + .12 * (cloud - .5) - .06 * rub, .16, .9);
    s.occlusion = open;
    vec2 slope = (cut.rg * 2. - 1.) * 1.5 + (g.rg * 2. - 1.) * .4;
    vec2 metre = vec2(i.uv.x, i.uv.y * tall.x);
    vec3 wx = dFdx(i.position), wy = dFdy(i.position); vec2 bx = dFdx(metre), by = dFdy(metre);
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14);
    lift *= min(1., 1.2 / max(length(lift), 1e-6));
    s.normal = normalize(n - lift);
}
