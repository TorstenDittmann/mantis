// A shoggoth as the best carvers saw it: a heap of discs and folds that heaves. The mesh says only where on it a vertex is.
//   data  x 0 for the heap, 1 for an arm, and .25 more for the smooth body inside it that throws its shadow; y the time of its own; z its number; w how large its discs are
//   heap  colour = how wide, how high, how far its skirt runs, how much it leans; the transform turns it
//   arm   colour = width at the root and at the tip. Its transform holds a curve: the origin is the first point, the columns are the ways to the other three.
//+ ../shoggoth/foam.glsl
float lump(vec2 p) { return noise2(p) * .65 + noise2(p * 2.3 + 7.) * .35; }
vec3 heap(vec2 way, float a, VertexInput i) {
    vec4 c = i.instance; float t = i.data.y, k = i.data.z * 7.3, angle = atan(way.y, way.x), up = a * 1.5708;
    float folds = .5 + .5 * sin(angle * 5. + k + .6 * sin(angle * 2. + t * .4)), beat = lump(way * 1.6 + vec2(k, a * 2.5 - t * .22)), foot = pow(a, 4.) * c.z * (.35 + .55 * folds * folds + .35 * beat);
    float r = c.x * (pow(sin(up), .72) * (.76 + .30 * beat) + foot), y = c.y * cos(up) * (.90 + .20 * lump(way * 1.1 + vec2(t * .3, k)));
    return vec3(way.x * r, y, way.y * r + c.w * y * .3);
}
vec3 arm(vec2 way, float a, VertexInput i) {
    mat3 m = mat3(i.transform); float b = 1. - a; vec3 at = m[0] * (3. * b * b * a) + m[1] * (3. * b * a * a) + m[2] * (a * a * a), along = normalize(m[0] * (3. * b * b - 6. * a * b) + m[1] * (6. * a * b - 3. * a * a) + m[2] * (3. * a * a) + vec3(1e-5));
    vec3 side = normalize(cross(along, vec3(.31, .12, .94))), up = cross(along, side); float wide = mix(i.instance.x, i.instance.y, pow(a, .8)) * (.88 + .3 * lump(way * .8 + vec2(a * 4. - i.data.y * .3, i.data.z))) * sqrt(max(0., 1. - pow(a, 9.)));
    return at + (side * way.x + up * way.y) * wide;
}
vec3 hull(vec2 way, float a, VertexInput i) { return i.data.x > .5 ? arm(way, a, i) : mat3(i.transform) * heap(way, a, i); }
void vertex(inout Vertex v, VertexInput i) {
    vec2 way = i.local.xy; float a = i.local.z, e = .015; vec3 p = hull(way, a, i), round = hull(normalize(way + vec2(-way.y, way.x) * e), a, i) - p; float step = a > .5 ? -e : e; vec3 along = (hull(way, a + step, i) - p) / step;
    vec3 n = cross(round, along); if (dot(n, n) < 1e-14) n = i.data.x > .5 ? along : vec3(0., 1., 0.); n = normalize(n); if (i.data.x < .5 && a < .02) n = vec3(0., 1., 0.);
    vec3 stick = i.origin; p += i.origin; if (fract(i.data.x) > .1) { v.position = p; v.normal = n; return; } Foam f = foam(p, n, 0., (i.data.x > .5 ? .13 : .03) * i.data.w, stick, 0., 0., i.data.w, stick, i.data.y, true); float high = softness * i.data.w * log(f.sum); p += n * high; v.position = p; v.normal = n; v.color = vec4(stick, high);
}
