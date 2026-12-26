// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Ice that has grown drop by drop: dark and clear in its heart, pale where it is thin, with white plumes, bubbles and cracks that lie inside and move against the surface as one walks past.
//   color R how white it is, G how fast water runs down over it, or is all there is, B 1 where it lies and does not hang, alpha below 1 where it gives light of its own, so much, times how bright whoever draws it says
// The noise is asked at turned and bent places, because a grid of squares shows in anything as smooth as ice.
float cloud(vec2 p) { p = vec2(.80 * p.x - .60 * p.y, .60 * p.x + .80 * p.y); p += .45 * vec2(soften(p * 1.3 + 4.), soften(p.yx * 1.3 + 11.)); return .52 * soften(p) + .28 * soften(p.yx * 2.17 + 7.1) + .20 * soften(p * 4.63 + 2.3); }
// Air that has frozen in: long drops in rows, each in a cell of its own.
float bubbles(vec2 p, float size) { p /= size; p.y *= .42; vec2 c = floor(p), f = fract(p) - .5; float dice = hash21(c), r = .10 + .26 * hash21(c + 5.3); vec2 off = (vec2(hash21(c + 1.7), hash21(c + 9.1)) - .5) * .4; float d = length(f - off) / r; return dice > .70 ? smoothstep(1., .82, d) * (.6 + .4 * smoothstep(.35, .95, d)) : 0.; }
void detailed(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), eye = normalize(cameraPosition() - p), side = normalize(vec3(n.z, 0., -n.x) + 1e-5); float away = distance(p, cameraPosition()), close = 1. - smoothstep(5., 20., away), near = 1. - smoothstep(1.5, 6., away), runs = i.color.g, white = i.color.r, y = p.y + runs * 5.5 * i.time, lies = step(.5, i.color.b), glows = step(i.color.a, .99);
    // What lies has its rows along the ground.
    p.y += lies * 1.3 * dot(p.xz, vec2(-.56, .83)); y += lies * 1.3 * dot(p.xz, vec2(-.56, .83));
    // What is as large as a house has large flutes and plumes.
    float size = runs > 0. && runs < .01 ? .36 : 1.; p *= size;
    // Where one looks to inside: the ray bends at the surface and goes on for a hand's breadth.
    vec3 into = size * refract(-eye, n, .76); float turn = .4 * dot(n.xz, vec2(.56, -.83)), along = dot(p.xz, vec2(.83, .56)) + turn; vec3 q = p + into * .07, r = p + into * .20; float a = dot(q.xz, vec2(.83, .56)) + turn * .7, b = dot(r.xz, vec2(.83, .56)) + turn * .4;
    float facing = clamp(dot(n, eye), 0., 1.), thin = pow(1. - facing, 1.7);
    float grown = cloud(vec2(along * 15., y * 2.6 + 9.)), ring = cloud(vec2(p.y * 21., along * 1.7)), plume = smoothstep(.46, .78, cloud(vec2(a * 7., q.y * 1.3 + 3.))), deep = smoothstep(.42, .80, cloud(vec2(b * 4., r.y * .8 + 17.)));
    float air = close * (1. - runs) * white * (.8 * bubbles(vec2(a, q.y), .014) * near * smoothstep(.52, .66, cloud(vec2(a * 2.9, q.y * 1.1 + 23.))) + .6 * bubbles(vec2(b + 3., r.y), .030) * smoothstep(.54, .68, cloud(vec2(b * 1.9, r.y * .7 + 5.))));
    // A crack is a face inside the ice. It shines where it is seen from its side.
    float bend = soften(vec2(b * 2.1 + r.y * .7, r.y * .5 + 31.)) - .5, crack = (smoothstep(.030, .0, abs(bend)) + .30 * smoothstep(.16, .0, bend) * step(0., bend)) * smoothstep(.40, .62, cloud(vec2(a * 1.3, q.y * .5 + 40.))) * close * (1. - runs) * white;
    float milk = clamp(white * (.10 + .62 * plume + .50 * deep) + .85 * thin + .55 * air + .50 * crack, 0., 1.);
    s.baseColor = mix(vec3(.030, .090, .120), vec3(.70, .79, .85), milk); s.normal = normalize(n + vec3(0., (ring - .5) * .40 * (1. - runs), 0.) + side * (grown - .5) * (.35 + .5 * runs) * close); s.roughness = mix(.05, .30, plume * white); s.metallic = 0.; s.alpha = 1.;
    s.translucency = vec3(.30, .52, .62) * (.35 + .65 * milk); s.specular = 1.; if (runs > 0.) s.snow = 0.;
    if (runs > 0. && runs < .01 && glows > 0.) { float clear = 1. - smoothstep(.12, .62, milk); s.emissive = mix(vec3(.40, .47, .52), vec3(.10, .30, .46), clear) * i.instance.r * i.color.a * (.22 + .75 * milk) * mix(.6, 1.15, cloud(vec2(a * 2.3, q.y * .6 + 51.))); } // Grey and white by day, and blue only where one looks deep into it.
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
