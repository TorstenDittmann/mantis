// The shoggoth's hull. A mesh says only where on the body a vertex is: x and y a direction around it, z how far along. Its instance says what that piece of the
// body is: colour = (bend right, bend up, width at its start, width at its end), for the front the first two say which side swings ahead. Kind 4 is an eye on an arm: a ball, whose flow says how far it is open, data = (kind, length, flow, size of its bubbles); for an arm flow is how much of it lies before this piece. Kinds: 0 front, 1 body, 2 arm, 3 tip of an arm.
//+ foam.glsl
float swell3(vec3 p) {
    vec3 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f); float r = 0.;
    for (int i = 0; i < 8; i++) { vec3 o = vec3(i & 1, (i >> 1) & 1, i >> 2), w = mix(1. - f, f, o); r += hash33(mod(c + o, 289.)).x * w.x * w.y * w.z; }
    return r;
}
// Where the three big eyes sit on the front, in metres from its middle, and how wide they are. ShoggothFlesh.Stares puts them there with the same numbers.
vec3 stare(int k, float phase) { vec3 e = k == 0 ? vec3(-.52, .62, .52) : k == 1 ? vec3(.78, .20, .42) : vec3(-.02, -.66, .36); return e + vec3(.20 * sin(phase * .51 + float(k) * 2.), .15 * sin(phase * .37 + float(k) * 4.), 0.); }
// How far the flesh has drawn away from one of them. Three numbers of seven bits lie in slip.w.
float bare(int k) { return mod(floor(slip.w / (k == 0 ? 1. : k == 1 ? 128. : 16384.)), 128.) / 127.; }
// How near a point of the front is to a big eye, from 0 to 1. No bubbles rise there, or they would cover it.
float calm(vec2 way, float a, VertexInput i) {
    if (a > 1.) return 0.; float n = bulk.z, near = 0.; vec2 at = way * pow(pow(abs(way.x), n) + pow(abs(way.y), n), -1. / n) * bulk.xy * sin(a * 1.5708);
    for (int k = 0; k < 3; k++) { vec3 eye = stare(k, i.instance.w); near = max(near, 1. - smoothstep(.55, 1.25 + .45 * bare(k), length(at - eye.xy) / eye.z)); }
    return near;
}
// Metres right, up and ahead of the start of the piece, before it is bent.
vec3 hull(vec2 way, float a, VertexInput i) {
    float kind = i.data.x, flow = i.data.z; vec4 c = i.instance;
    if (kind > 3.5) { float z = a * 2. - 1.; return vec3(way * sqrt(max(1. - z * z, 0.)), z) * c.z; }
    if (kind > 1.5) {
        // Muscle: cords that wind around it, and swellings that run through it to the tip. They go on from piece to piece, so flow says how much of the arm lies before this one.
        float on = flow + a * i.data.y, wide = mix(c.z, c.w, a) * (kind > 2.5 ? sqrt(max(1. - pow(a, 9.), 0.)) : 1.), turn = atan(way.y, way.x);
        wide *= (1. + .05 * sin(turn * 3. + on * 5.) + .42 * pow(.5 + .5 * sin(on * 5.2 - i.time * 5.), 4.)) * (.70 + .62 * swell3(vec3(way * 1.3, on * 3.)));
        return vec3(way * wide, a * i.data.y);
    }
    // A tunnel is a square with round corners. The body fills it.
    float n = bulk.z, k = pow(pow(abs(way.x), n) + pow(abs(way.y), n), -1. / n); vec2 rim = way * k * bulk.xy;
    if (kind > .5) { float wide = mix(c.z, c.w, a), z = a * i.data.y; vec3 at = i.origin + vec3(rim * .5, z); return vec3(rim * (wide - .10 * swell3((i.origin + mat3(i.transform) * vec3(rim, z)) * .9 - slip.xyz * .9)), z); }
    // The front: a dome that heaves, and tongues that run ahead of it along the walls.
    float deep = i.data.y, s = sin(min(a, 1.) * 1.5708), z = a < 1. ? deep * cos(a * 1.5708) : -(a - 1.) * 1.6; vec2 flat2 = rim * mix(s, 1. - pow(1. - min(s, 1.), 2.2), .55) * mix(1., c.z, max(a - 1., 0.));
    // It is wider than its tunnel, and nowhere the same. The rock cuts it off, so that no edge of its own is ever seen.
    flat2 *= mix(1., 1.16 + .40 * (swell3(vec3(way * 1.7 + 7., i.time * .13 + flow * .2)) - .5), smoothstep(.55, 1., s) * (1. - max(a - 1., 0.)));
    float grow = exp2(fract(flow)); vec3 p = vec3(rim * s, 0.) / grow; float e = smoothstep(0., 1., fract(flow));
    float heave = mix(swell3(p * 1.1 + floor(flow) * 5.3), swell3(p * 2.2 + floor(flow) * 5.3 + 5.3), e), slow = swell3(vec3(rim * s * .55, i.time * .35 + i.data.w * 7.));
    // Light and fire make the middle of it shrink back and boil.
    z -= look.z * (1.1 + .5 * swell3(vec3(rim * s * 1.7, i.time * 3.))) * (1. - s * s) * step(a, 1.);
    float edge = smoothstep(.45, .95, s) * (1. - smoothstep(1., 1.6, a)), low = .5 - .5 * way.y;
    z += (heave - .45) * 1.7 * s * (1. - max(a - 1., 0.)) + (slow - .5) * 2.2 * (1. - max(a - 1., 0.)); 
    // It runs ahead along the floor and the ceiling in thick flaps, and its middle lags behind them.
    z += edge * bulk.w * (.35 + 2.3 * (.45 + .55 * abs(low * 2. - 1.)) * smoothstep(.34, .72, swell3(vec3(way * 1.9, flow * .4 + i.time * .17))));
    // Round a big eye the skin is stretched and calm.
    for (int k = 0; k < 3; k++) { vec3 eye = stare(k, c.w); vec2 off = (rim * s - eye.xy) / (eye.z * 1.25); z = mix(z, deep * cos(min(a, 1.) * 1.5708) - look.z * 1.35 * (1. - s * s), exp(-dot(off, off)) * step(a, 1.)); z -= .55 * bare(k) * exp(-dot(off, off) * .30) * (1. - smoothstep(.95, 1., a)); }
    // In a bend the outer side has further to go. It is thrown ahead and piles up on the rock, and the inner side hangs on the corner.
    float lean = dot(rim / bulk.xy * s, c.xy); z += (lean > 0. ? 1.3 * lean + 2.6 * lean * lean : 1.0 * lean) * (1. - max(a - 1., 0.));
    float loose = swell3(vec3(way * 1.4 + 3., i.time * .3 + flow * .4)); return vec3(flat2 * (1. - (.005 + .15 * loose * smoothstep(.98, .5, a)) * s), z);
}
vec3 bend(vec3 p, VertexInput i) {
    vec2 k = i.instance.xy; float curve = length(k); if (curve < 1e-4 || i.data.x < .5) return p;
    vec2 to = k / curve; float turn = curve * p.z, side = dot(p.xy, to); vec2 rest = p.xy - to * side; float r = 1. / curve - side;
    return vec3(rest + to * (1. / curve - r * cos(turn)), r * sin(turn));
}
void vertex(inout Vertex v, VertexInput i) {
    vec2 way = i.local.xy; float a = i.local.z, e = .012; bool tip = i.data.x > 2.5, front = i.data.x < .5;
    vec3 p = bend(hull(way, a, i), i); vec2 side = vec2(-way.y, way.x);
    vec3 round = bend(hull(normalize(way + side * e), a, i), i) - p; float step = a > e * 1.5 ? -e : e; vec3 along = (bend(hull(way, a + step, i), i) - p) / step;
    vec3 n = cross(round, along) * (front ? -1. : 1.);
    if (front && a < .02 || tip && a > .985) n = vec3(0., 0., 1.);
    mat3 m = mat3(i.transform); p = i.origin + m * p; n = normalize(m * n);
    vec3 focus = i.origin - m[2] * 1.1; float fore = front ? 1. - smoothstep(.95, 1.7, a) : 0., soft = softness * i.data.w, flesh = (tissue(p, focus, fore, i.data.z, slip.xyz) * .10 + (i.data.x > 1.5 ? sinew : 0.)) * i.data.w;
    Foam f = foam(p, n, 0., flesh, focus, i.data.z, fore, i.data.w, slip.xyz, i.time, true); float high = soft * log(f.sum) * (front ? 1. : 1.);
    if (front) high *= (1. - smoothstep(1.7, 2., a) * .3) * (1. - .9 * calm(way, a, i));
    p += n * high;
    // The rock presses the bubbles at the rim flat.
    if (front) { vec3 at = transpose(m) * (p - i.origin); vec2 on = abs(at.xy) / bulk.xy; float far = pow(pow(on.x, bulk.z) + pow(on.y, bulk.z), 1. / bulk.z), most = 1.36; if (far > 1.1) at.xy *= (1.1 + (most - 1.1) * (1. - exp(-(far - 1.1) / (most - 1.1)))) / far; p = i.origin + m * at; }
    if (i.data.x > 3.5) { p = i.origin + m * hull(way, a, i); n = normalize(p - i.origin); high = 0.; focus = i.origin; }
    v.position = p; v.normal = n; v.color = vec4(focus, high);
}
