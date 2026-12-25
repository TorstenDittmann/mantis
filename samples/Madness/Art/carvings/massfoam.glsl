// How the bubbles of a slave lie, for mass.glsl and massbody.glsl. Whoever still obeys keeps them in rows, all of one size, and they breathe one row after the other.
// As it stops obeying, the rows melt, and the wild bubbles of a shoggoth come up between them.
//   data.z  its number, and behind the point its stage: 0 obeys, .8 is what comes through the tunnel
float stage(vec4 data) { return clamp(fract(data.z + .0005) * 5., 0., 4.); }
// A heap that is told to make a block becomes one first. The instance then holds how far it is one, below zero in z, and how deep it is for its width in w.
float block(vec4 heap) { return clamp(-heap.z, 0., 1.); }
float aspect(vec4 heap) { return heap.z < 0. ? max(heap.w, .05) : 1.; }
// How far a round thing reaches in this direction once it has become square.
float square(vec2 way, float much) { float e = mix(2., 9., much); vec2 w = max(abs(way), vec2(1e-4)); return pow(pow(w.x, e) + pow(w.y, e), -1. / e); }
// The outline of a heap in its simplest form: how far out and how high, a from 0 at the top to 1 on the floor.
vec2 outline(vec4 heap, float a) { float up = a * 1.5708, much = block(heap); vec2 w = vec2(max(sin(up), 0.), max(cos(up), 0.)), k = w * square(w, much); return vec2(heap.x * .91 * mix(pow(w.x, .72), k.x, much), heap.y * .97 * mix(w.y, k.y, much)); }
// How far round a row this angle is, from 0 to 1, by the length of the way, and how long the row is for one metre of width.
float along(float round, vec4 heap) {
    float much = block(heap), q = aspect(heap); if (much < .01 && abs(q - 1.) < .01) return round; float s = sin(round * 6.2832), c = cos(round * 6.2832), big = max(abs(s), abs(c)), u = c / big, v = s / big, d;
    if (abs(c) >= abs(s)) d = c > 0. ? (v >= 0. ? v * q : 4. + 4. * q + v * q) : 2. + 2. * q - v * q; else d = s > 0. ? q + 1. - u : 3. * q + 3. + u;
    return mix(round, d / (4. + 4. * q), much);
}
void tidy(inout Foam f, vec3 q, vec3 n, float high, vec3 stick, vec2 uv, vec4 heap, float size, float full, float soft, float time, bool heights) {
    // How far down the side this place lies, in metres of skin, and how far out the two rows beside it are.
    const float steps = 18.; float here = 0., walked = 0., deep = aspect(heap), much = block(heap); vec2 last = outline(heap, 0.), row, at = vec2(0.);
    for (float k = 1.; k <= steps; k++) { vec2 next = outline(heap, k / steps); here += distance(last, next) * clamp(uv.y * steps - k + 1., 0., 1.); last = next; }
    float first = floor(here / size); row = vec2(first, first + 1.); last = outline(heap, 0.);
    for (float k = 1.; k <= steps; k++) { vec2 next = outline(heap, k / steps); float far = max(distance(last, next), 1e-4); vec2 part = clamp((row * size - walked) / far, 0., 1.); at += part * (next.x - last.x); walked += far; last = next; }
    // Round the row runs the skin itself. The body stands turned, and how much the place itself tells.
    float a = uv.x * 6.2832, wide = outline(heap, uv.y).x, e = .02; vec2 w1 = vec2(cos(a), sin(a)), w2 = vec2(cos(a + e), sin(a + e)), p1 = w1 * square(w1, much) * vec2(1., deep), p2 = w2 * square(w2, much) * vec2(1., deep), t = normalize(p2 - p1), off = normalize(q.xz - stick.xz + 1e-4), l = normalize(p1); vec2 turned = vec2(dot(l, off), l.x * off.y - l.y * off.x);
    vec3 around = normalize(vec3(turned.x * t.x - turned.y * t.y, 0., turned.y * t.x + turned.x * t.y)), down = normalize(cross(around, n)); if (down.y > 0.) down = -down; float way = along(uv.x, heap), length2 = mix(6.2832 * mix(1., deep, .5), 4. + 4. * deep, much);
    for (int j = 0; j < 2; j++) {
        float line = row[j], many = max(1., floor(length2 * at[j] / size + .5)), turn = way * many + .5 * mod(line, 2.) * (1. - much), base = floor(turn);
        for (float k = 0.; k < 2.; k++) {
            float slot = base + k, cell = mod(slot, many); vec3 h = hash33(vec3(cell, line, 5.)); float beat = .5 + .5 * sin(time * 2.2 - line * .8), r = size * (.55 + .035 * beat) * full, sunk = r * .22;
            float x = (turn - slot) * length2 / many * mix(wide, at[j], .5), y = here - line * size; if (line < .5) { x = 0.; y = here; } if (r < .01) continue;
            vec3 d = around * x + down * y + n * (high + sunk); float value; if (heights) { float flat2 = (x * x + y * y) / (r * r); value = -sunk + r * (sqrt(max(1. - flat2, 0.)) - 2.5 * max(flat2 - 1., 0.)); } else value = r - length(d);
            float w = exp(clamp(value / soft, -30., 30.)); f.sum += w; if (heights) continue;
            // One size and one kind: none of them is an eye or a light.
            f.way += normalize(d) * w; f.tone += .35 * w; if (value <= f.best) f.second = max(f.second, value); else { f.second = f.best; f.best = value; f.centre = q - d; f.radius = r; f.id = vec3(.5, .9, .1 + .1 * h.z); f.age = beat; }
        }
    }
}
Foam skin(vec3 q, vec3 n, float high, vec3 stick, vec2 uv, vec4 data, vec4 instance, bool heights) {
    bool arm = data.x > .5; float scale = data.w, soft = softness * scale, on = stage(data), rows = arm ? 0. : 1. - smoothstep(.3, 1.4, on), wild = arm ? 1. : smoothstep(.2, 1.3, on), base = (arm ? .13 : .03) * scale;
    Foam f = Foam(exp(clamp((base - (heights ? 0. : high)) / soft, -30., 30.)), vec3(0.), -1e3, vec3(0.), 0., vec3(0.), 0., -1e3, 0., 0.); f.way = n * f.sum;
    if (wild > .02) { layer(f, q, n, high, stick, .74 * scale, 3., wild, soft, data.y, heights); layer(f, q, n, high, stick, .31 * scale, 17., wild, soft, data.y, heights); }
    if (rows > .02) tidy(f, q, n, high, stick, uv, instance, .52 * scale, rows, soft, data.y, heights);
    return f;
}
