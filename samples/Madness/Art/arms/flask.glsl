// A bottle of petrol. RAG is the strip of cloth in its neck, UV in metres across and along; LABEL is what is left of the paper on the glass, UV in metres around and up.
// Vertex colour: along the strip from 0 to 1, or how near the torn edge is (R), and how open the place is (G).
// instance.x is frost, and instance.y is how much the cloth burns.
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
    vec3 n = normalize(i.normal), color; if (dot(n, i.view) < 0.) n = -n; float height, rough; vec2 p = i.uv * 1000.; float big = grit(vec3(p * .09, 2.)), mid = grit(vec3(p * .35, 5.)), small = grit(vec3(p * 1.7, 8.)); s.alpha = 1.; s.metallic = 0.;
#ifdef MATERIAL_RAG
    // A piece of a shirt, woven coarsely, with one blue stripe.
    vec2 w = p * 1.5; float fine = smoothstep(.55, .18, length(fwidth(w))); vec2 c = abs(fract(w) - .5) * 2.; float over = mod(floor(w.x) + floor(w.y), 2.), thread = mix(1. - c.x * c.x, 1. - c.y * c.y, over);
    color = mix(vec3(.50, .45, .36), vec3(.62, .57, .48), big); float stripe = smoothstep(.8, .5, abs(mod(p.x, 13.) - 6.5)); color = mix(color, vec3(.10, .14, .22), stripe * .8); color *= mix(.82, mix(.45, 1.1, thread), fine) * (.85 + .3 * small);
    // Petrol has climbed up in it, and it is darker there and shines.
    float t = i.color.r, wet = smoothstep(.86, .60, t + .22 * (big - .5) + .1 * (mid - .5)); color *= mix(vec3(1.), vec3(.74, .66, .54), wet); rough = mix(.95, .78, wet); height = thread * .10 * fine + (mid - .5) * .4;
    float line = t + .16 * (mid - .5) + .06 * (small - .5), burnt = i.instance.y * smoothstep(.70, .84, line), ember = i.instance.y * smoothstep(.70, .76, line) * smoothstep(.86, .78, line) + i.instance.y * smoothstep(.95, 1., line) * small;
    color = mix(color, vec3(.013, .011, .010), burnt); rough = mix(rough, 1., burnt); s.emissive = vec3(2.6, .50, .05) * ember * (.35 + .65 * mid);
#else
    // Yellowed paper with a printed border and lines that cannot be read any more.
    float torn = smoothstep(.80, 1., i.color.r + .12 * (small - .5)); color = mix(vec3(.40, .33, .21), vec3(.56, .49, .36), mid * .5 + big * .5); vec2 q = vec2(p.x - 60., p.y + 78.); float border = max(smoothstep(.45, .2, abs(q.y - 5.)), smoothstep(.9, .6, abs(q.y - 7.5)));
    float row = floor(q.y / 7.), word = step(.32, hash31(vec3(floor(q.x / 1.9), row, 3.))) * step(.12, hash31(vec3(floor(q.x / 7.), row, 9.))), print = word * smoothstep(1.8, 1.4, abs(mod(q.y, 7.) - 3.5)) * step(12., q.y) * step(.35, fract(q.x / .95) * .7 + small * .5);
    color = mix(color, vec3(.045, .035, .05), max(border, print) * smoothstep(.30, .55, mid + .25) * .85); color = mix(color, color * vec3(.45, .34, .22), smoothstep(.52, .75, big + .15 * small)); color = mix(color, vec3(.62, .57, .47), torn); rough = .82; height = (small - .5) * .05 + (mid - .5) * .10; s.emissive = vec3(0.);
#endif
    float frost = i.instance.x; if (frost > .01) { float lies = smoothstep(.85 - .3 * frost, 1.05 - .3 * frost, mid * .6 + big * .4 + .2 * n.y); color = mix(color, vec3(.62, .67, .73), lies * .6 * (1. - i.instance.y)); }
    s.baseColor = color; s.roughness = rough; s.occlusion *= i.color.g; s.normal = bump(n, i.position, height * .001);
}
