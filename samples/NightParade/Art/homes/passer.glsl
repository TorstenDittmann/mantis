// The shadow of somebody who walks past the lamp, on a window of paper. It is as soft as such a shadow is, and larger than whoever throws it.
//= HAND vec4(.45, 3., .3, .04) HOLD .10
//   UV: metres across the window and up from its sill.   Instance: x where he is across it, in the same metres over 8, y who it is (0 man, .5 woman, 1 child), z which way he goes (0 left, 1 right)
float blob(vec2 p, vec2 at, vec2 r) { vec2 d = (p - at) / r; return (length(d) - 1.) * min(r.x, r.y); }
float limb(vec2 p, vec2 a, vec2 b, float r) { vec2 d = b - a; return length(p - a - d * clamp(dot(p - a, d) / dot(d, d), 0., 1.)) - r; }
void surface(inout Surface s, SurfaceInput i) {
    float way = i.instance.b > .5 ? 1. : -1., child = step(.75, i.instance.g), woman = step(.25, i.instance.g) * (1. - child), size = mix(1.48, 1.12, child), step_ = i.time * mix(5.2, 8., child);
    vec2 p = vec2((i.uv.x - i.instance.r * 8.) * way, i.uv.y - .018 * abs(sin(step_)) + .22 * child) / size;
    // A back that leans a little into the way, the sleeve that swings, a head with its hair.
    float body = min(limb(p, vec2(-.02, -.5), vec2(.0, .36), .17), blob(p, vec2(-.01, .40), vec2(.19, .15)));
    body = min(body, limb(p, vec2(.0, .42), vec2(.10 + .13 * sin(step_), .06), .065)); body = min(body, limb(p, vec2(.01, .5), vec2(.03, .62), .055));
    body = min(body, blob(p, vec2(.045, .72), vec2(.095, .125))); body = min(body, limb(p, vec2(.12, .70), vec2(.145, .685), .018));
    float hair = child > .5 ? limb(p, vec2(.0, .84), vec2(-.05, .90), .030) : woman > .5 ? min(blob(p, vec2(-.07, .78), vec2(.10, .085)), limb(p, vec2(-.02, .87), vec2(-.10, .93), .022)) : limb(p, vec2(-.05, .83), vec2(.03, .87), .026);
    body = min(body, hair);
    // She carries a tray before her, and he has something over the shoulder.
    if (woman > .5) body = min(body, min(limb(p, vec2(.05, .30), vec2(.36, .27), .035), blob(p, vec2(.33, .35), vec2(.055, .05))));
    s.alpha = .86 * smoothstep(.035, -.03, body); s.baseColor = vec3(.030, .012, .005); s.metallic = 0.; s.roughness = 1.; s.specular = 0.;
}
