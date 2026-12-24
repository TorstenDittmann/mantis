// Bubbles, for flesh.glsl and body.glsl.
// The skin is the union of bubbles that lie in a jittered grid. Behind the front they keep to the wall, so the body slides past inside its own skin.
// On the front they well up from a focus behind it, grow while they run outward, and burst. Each octave becomes the next one, so it never ends.
vec3 hash33(vec3 p) {
    p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx) * p.zyx);
}
// The grid stands askew to every wall, so that no rows show.
const mat3 askew = mat3(.8138, .4698, -.3420, -.5438, .8232, -.1632, .2049, .3188, .9254);
struct Foam { float sum; vec3 way; float best; vec3 centre; float radius; vec3 id; float age; };
// One layer of bubbles around q. The hull point is q - n * high. Heights in the vertex function, distances in the fragment.
void layer(inout Foam f, vec3 q, vec3 n, float high, vec3 origin, float size, float seed, float full, float soft, float time, bool heights) {
    if (full < .02) return;
    vec3 g = askew * (q - origin) / size, base = floor(g - .5);
    for (int i = 0; i < 8; i++) {
        vec3 cell = base + vec3(i & 1, (i >> 1) & 1, i >> 2), h = hash33(mod(cell, 289.) + seed);
        vec3 c = origin + (cell + .5 + (h - .5) * .44) * askew * size;
        float beat = .5 + .5 * sin(time * (.6 + 1.8 * h.y) + h.z * 40.);
        float r = size * (.40 + .30 * h.x * h.x + .06 * beat) * full, up = dot(c - q, n) + high;
        // It bursts when it has come out too far.
        r *= 1. - smoothstep(.02, .62, up / size);
        if (r < .01) continue;
        // It never leaves the skin, or it would stand on a stalk.
        float drop = max(up - .55 * r, 0.); c -= n * drop; up -= drop;
        vec3 d = q - c; float value;
        if (heights) { float flat2 = max(dot(d, d) - (up - high) * (up - high), 0.) / (r * r); value = up + r * (sqrt(max(1. - flat2, 0.)) - 2.5 * max(flat2 - 1., 0.)); }
        else value = r - length(d);
        float w = exp(clamp(value / soft, -30., 30.)); f.sum += w;
        if (!heights) { f.way += normalize(d) * w; if (value > f.best) { f.best = value; f.centre = c; f.radius = r; f.id = h; f.age = beat; } }
    }
}
Foam foam(vec3 q, vec3 n, float high, vec3 focus, float flow, float front, float scale, vec3 stick, float time, bool heights) {
    float soft = .035 * scale; Foam f = Foam(heights ? 1. : exp(clamp(-high / soft, -30., 30.)), vec3(0.), -1e3, vec3(0.), 0., vec3(0.), 0.); f.way = n * f.sum;
    if (front < .99) { float w = 1. - front; layer(f, q, n, high, stick, .74 * scale, 3., w, soft, time, heights); layer(f, q, n, high, stick, .31 * scale, 17., w, soft, time, heights); }
    if (front > .01) {
        float turn = floor(flow), part = flow - turn;
        for (int k = 0; k < 3; k++) { float full = k == 0 ? smoothstep(0., .8, part) : k == 2 ? 1. - smoothstep(.35, 1., part) : 1.; layer(f, q, n, high, focus, .2 * scale * exp2(part + float(k)), mod(turn - float(k), 97.) * 7. + 31., full * front, soft, time, heights); }
    }
    return f;
}
