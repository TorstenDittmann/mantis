// A stick of dynamite. CHARGE is its waxed paper, UV is around and up in metres; CORD is the twine and the fuse, UV is around from 0 to 1 and along in radii.
// Vertex colour: edge (R), how open the place is (G), and for paper how folded it is, for cord how close to the end that burns (B).
// instance.x is frost, and instance.y is 1 while the fuse burns.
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
#ifdef MATERIAL_CHARGE
// EXPLOSIVE and DANGER, five by five to a letter.
int letter(int row, int k) {
    if (row == 0) { int w[9] = int[9](33061407, 18157905, 32045584, 17318431, 15255086, 16267326, 14815374, 18400580, 33061407); return k < 9 ? w[k] : 0; }
    int d[6] = int[6](32032318, 15269425, 18667121, 16272943, 33061407, 32045649); return k < 6 ? d[k] : 0;
}
float dotAt(int glyph, ivec2 c) { if (c.x < 0 || c.x > 4 || c.y < 0 || c.y > 4) return 0.; return float((glyph >> ((4 - c.y) * 5 + 4 - c.x)) & 1); }
// The ink ran a little, so that a letter has round corners.
float inked(vec2 p, int row, int count) {
    float k = floor(p.x / 6.); if (k < 0. || k >= float(count) || p.y < -.6 || p.y > 5.6) return 0.;
    int glyph = letter(row, int(k)); vec2 q = vec2(p.x - k * 6., p.y) - .5; ivec2 c = ivec2(floor(q)); vec2 f = fract(q); f = f * f * (3. - 2. * f);
    float a = mix(mix(dotAt(glyph, c), dotAt(glyph, c + ivec2(1, 0)), f.x), mix(dotAt(glyph, c + ivec2(0, 1)), dotAt(glyph, c + ivec2(1, 1)), f.x), f.y);
    return smoothstep(.36, .56, a);
}
#endif
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); float height = 0., rough; vec3 color; s.alpha = 1.; s.metallic = 0.;
#ifdef MATERIAL_CHARGE
    vec2 p = i.uv * 1000.; float fold = i.color.b, pixel = length(fwidth(p)), fine = smoothstep(.6, .15, pixel); vec3 q = vec3(p, fold * 9.);
    float big = grit(q * .045 + 3.), mid = grit(q * .16 + 7.), small = grit(q * .9), fibre = grit(vec3(p.x * 2.2, p.y * .35, 1.));
    color = mix(vec3(.150, .030, .020), vec3(.225, .058, .034), mid * .6 + big * .4);
    color *= .88 + .24 * fibre * fine;
    // The sheet was rolled around the stick at a slant, and its edge stands out.
    float lap = fract((p.y + p.x * .42) / 58.) * 58.; float line = smoothstep(.9, .0, lap);
    height += smoothstep(0., .5, lap) * .10 * smoothstep(9., .5, lap); color *= 1. - .45 * line; color = mix(color, color * 1.25, smoothstep(2.4, .9, lap) * (1. - line) * .6);
    // The wax has cracked white where the paper was bent, and is dark where what is inside has sweated through.
    float veins = min(abs(grit(q * .13 + 21.) - .5), abs(grit(q * .31 + 4.) - .5) * 1.6), crease = smoothstep(.020, .004, veins) * smoothstep(.56, .78, big + .25 * i.color.r) * .7;
    float sweat = smoothstep(.50, .86, .55 * grit(q * .05 + 40.) + .30 * grit(q * .13 + 3.) + .15 * small + .10 * mid + .16 * smoothstep(86., 122., abs(p.y - 22.)));
    // The stamp was put on by hand: too little ink on one side.
    vec2 on = vec2((p.y - 26.) * 1.22, (p.x - 15.5) * 1.10); on += (vec2(grit(q * .5), grit(q * .5 + 9.)) - .5) * .5;
    float ink = max(inked(vec2(on.x / 1.62 - 1.5, 5. - (on.y - 12.) / 1.75), 0, 9), inked(vec2(on.x / 1.62 - 10.5, 5. - (on.y - .5) / 1.45), 1, 6));
    vec2 box = abs(on - vec2(46., 10.8)) - vec2(47.5, 13.4); float rim = max(box.x, box.y); ink = max(ink, smoothstep(.55, .35, abs(rim)));
    ink *= smoothstep(.22, .50, grit(q * .10 + 13.) * .7 + small * .45); color = mix(color, vec3(.018, .014, .015), ink * .88);
    color = mix(color, vec3(.36, .20, .14), clamp(crease * .55 + i.color.r * smoothstep(.45, .7, mid) * .5, 0., 1.));
    color = mix(color, color * vec3(.42, .36, .32), sweat * .75); color *= mix(1., .55, fold * smoothstep(.3, .8, grit(q * .3)));
    rough = mix(.56 + .16 * small, .30, sweat); height += ((fibre - .5) * .035 - crease * .06 + (mid - .5) * .22) * mix(.4, 1., fine);
#else
    // Strands lie around each other.
    float a = i.uv.x, l = i.uv.y, twist = fract(a * 3. + l * .28), strand = sin(twist * 3.14159), fine = smoothstep(.5, .15, fwidth(l * .28)); vec3 q = vec3(a * 9., l * .9, 2.);
    float hair = grit(q * vec3(4., 1.2, 1.)), stain = grit(vec3(a * 2., l * .12, 5.));
    color = mix(vec3(.23, .185, .125), vec3(.36, .31, .23), stain) * mix(.80, mix(.45, 1.12, strand), fine) * (.8 + .4 * hair);
    rough = .92; height = strand * .30 * fine + (hair - .5) * .05 * fine;
    // Where it burned it is black, and the last bit glows.
    float burnt = i.instance.y * smoothstep(.30, .80, i.color.b + .25 * (hair - .5)), glows = i.instance.y * smoothstep(.80, 1., i.color.b);
    color = mix(color, vec3(.012, .011, .011), burnt); s.emissive = vec3(20., 5.2, .9) * glows;
#endif
    float frost = i.instance.x; if (frost > .01) { float lies = smoothstep(.80 - .3 * frost, 1.0 - .3 * frost, grit(vec3(i.uv * 1000. * .09, 3.)) + .22 * n.y); color = mix(color, vec3(.62, .67, .73), lies * .7 * (1. - i.instance.y * .6)); rough = mix(rough, .8, lies); }
    s.baseColor = color; s.roughness = rough; s.occlusion *= i.color.g; s.normal = bump(n, i.position, height * .001);
}
