// A lump that an Old One has broken out of the ice and throws. Vertex colour: the place in the lump from -1 to 1, stored from 0 to 1, because the lump turns while it flies.
float hash31(vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float grit(vec3 p) {
    vec3 a = floor(p), f = p - a; f = f * f * (3. - 2. * f); vec2 e = vec2(0., 1.);
    return mix(mix(mix(hash31(a), hash31(a + e.yxx), f.x), mix(hash31(a + e.xyx), hash31(a + e.yyx), f.x), f.y),
               mix(mix(hash31(a + e.xxy), hash31(a + e.yxy), f.x), mix(hash31(a + e.xyy), hash31(a + e.yyy), f.x), f.y), f.z);
}
vec3 bump(vec3 n, vec3 at, float height) {
    vec3 dx = dFdx(at), dy = dFdy(at), a = cross(dy, n), b = cross(n, dx); float d = dot(dx, a);
    return normalize(max(abs(d), 1e-12) * n - sign(d) * (dFdx(height) * a + dFdy(height) * b));
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.rgb * 2. - 1., n = normalize(i.normal); float big = grit(p * 2.3 + 11.), mid = grit(p * 7.), small = grit(p * 23.);
    // One side of it was the surface: old snow, pressed and dirty. The others are fresh breaks, dark and clear, with white cracks inside.
    float snowy = smoothstep(.30, .52, p.y + .5 * (big - .5) + .22 * (mid - .5)), split = 0.;
    vec3 inner = p - .18 * refract(-i.view, n, .76); for (int k = 0; k < 3; k++) { vec3 way = normalize(vec3(k == 0 ? 1. : .3, k == 1 ? 1. : -.2, k == 2 ? 1. : .4)); float off = abs(dot(inner, way) + .25 * (grit(inner * 2. + float(k) * 7.) - .5) - .15 * float(k) + .1); split = max(split, smoothstep(.020, .003, off) + .35 * smoothstep(.16, .0, off) * big); }
    float milky = clamp(.75 * split + .55 * smoothstep(.55, .8, big) + .35 * smoothstep(.72, .9, small), 0., 1.);
    vec3 color = mix(vec3(.030, .064, .076), vec3(.32, .42, .47), milky); color = mix(color, vec3(.58, .62, .66) * (.80 + .25 * mid), snowy);
    s.baseColor = color; s.roughness = mix(mix(.10, .42, milky), .92, snowy); s.metallic = 0.; s.alpha = 1.; s.occlusion = 1.; s.emissive = vec3(0.);
    s.normal = bump(n, i.position, mix((mid - .5) * .0025 + (small - .5) * .0006, (mid - .5) * .010 + (small - .5) * .004, snowy));
}
