// The joints of a raven. A sitting one turns its head, a flying one beats its wings.
//   vertex color     y 0 for the body, up to 1 for the head, 2 for the wings, which are modelled spread out along X
//   instance color   for a head: x turn, y nod. For wings: x lift of the arm, y lift of the hand against it, z how far the wing is folded
const float SHOULDER = .05, ARM = .22;
void vertex(inout Vertex v, VertexInput i) {
    vec3 p = i.local, n = i.localNormal; float part = i.color.y;
    if (part > 1.5) {
        float side = p.x < 0. ? -1. : 1.; vec2 q = vec2(abs(p.x) - SHOULDER, p.z);
        // Folding swings the hand back at the wrist and the arm a little at the shoulder.
        vec2 wrist = vec2(ARM, .085); float hand = smoothstep(ARM - .02, ARM + .03, q.x), a = -1.75 * i.instance.z * hand, b = -.45 * i.instance.z;
        vec2 h = q - wrist; q = wrist + vec2(h.x * cos(a) - h.y * sin(a), h.x * sin(a) + h.y * cos(a)); q = vec2(q.x * cos(b) - q.y * sin(b), q.x * sin(b) + q.y * cos(b));
        float arm = clamp(q.x, 0., ARM), out_ = max(q.x - ARM, 0.), lift = i.instance.x, both = lift + i.instance.y * (1. - .5 * i.instance.z);
        vec3 r = vec3(min(q.x, 0.) + arm * cos(lift) + out_ * cos(both), p.y + arm * sin(lift) + out_ * sin(both), q.y);
        float turn = mix(lift, both, smoothstep(ARM - .03, ARM + .03, q.x)) * smoothstep(-.01, .03, q.x); vec3 m = vec3(n.x * side, n.y, n.z);
        p = vec3((SHOULDER + r.x) * side, r.y, r.z); n = vec3((m.x * cos(turn) - m.y * sin(turn)) * side, m.x * sin(turn) + m.y * cos(turn), m.z);
    } else if (part > 0.) {
        vec3 neck = vec3(0., .215, .080), d = p - neck; float a = i.instance.x * part, b = i.instance.y * part;
        d.yz = vec2(d.y * cos(b) - d.z * sin(b), d.y * sin(b) + d.z * cos(b)); n.yz = vec2(n.y * cos(b) - n.z * sin(b), n.y * sin(b) + n.z * cos(b));
        d.xz = vec2(d.x * cos(a) + d.z * sin(a), d.z * cos(a) - d.x * sin(a)); n.xz = vec2(n.x * cos(a) + n.z * sin(a), n.z * cos(a) - n.x * sin(a)); p = neck + d;
    }
    v.position = (i.transform * vec4(p, 1.)).xyz; v.normal = mat3(i.transform) * n;
}
