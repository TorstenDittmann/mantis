// Ice that has grown drop by drop: dark and clear in its heart, pale where it is thin, with white plumes and cracks that lie inside and move against the surface as one walks past.
//   color R how white it is, G how fast water runs down over it, or is all there is, B 1 where it lies and does not hang, alpha below 1 where it gives light of its own, so much, times how bright whoever draws it says
//= HAND vec4(1.7, 4.5, .40, .08) HOLD .85
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), eye = normalize(cameraPosition() - p), side = normalize(vec3(n.z, 0., -n.x) + 1e-5); float runs = i.color.g, white = i.color.r, falls = runs * 5.5 * i.time, house = runs > 0. && runs < .01 ? 1. : 0.;
    // What lies has its rows along the ground, and what is as large as a house has large flutes and plumes.
    p.y += step(.5, i.color.b) * 1.3 * dot(p.xz, vec2(-.56, .83)); float size = mix(1., .36, house); p *= size;
    // Where one looks to inside: the ray bends at the surface and goes on for a hand's breadth.
    vec3 into = size * refract(-eye, n, .76), q = p + into * .07, r = p + into * .20; vec2 way = vec2(.83, .56); float turn = .4 * dot(n.xz, vec2(.56, -.83)), a = dot(q.xz, way) + turn * .7, b = dot(r.xz, way) + turn * .4;
    // Every picture bends the next one, so that no grid of squares shows in anything as smooth as this.
    float one = noise2(vec2(a * 5.5 + q.y * .5, q.y * 1.1 + 3.)), two = noise2(vec2(b * 3.1 + .6 * one, r.y * .8 + 17. - b * .4)), grown = noise2(vec2((dot(p.xz, way) + turn) * 10. + .8 * two, (p.y + falls) * 2.1 + 9.)), bend = noise2(vec2(b * 2.1 + r.y * .7, r.y * .5 + 31.)) - .5;
    float facing = clamp(dot(n, eye), 0., 1.), thin = pow(1. - facing, 1.7), plume = smoothstep(.45, .85, one), deep = smoothstep(.40, .86, two), crack = (smoothstep(.040, .0, abs(bend)) + .30 * smoothstep(.16, .0, bend) * step(0., bend)) * smoothstep(.45, .65, one) * (1. - step(.01, runs)) * white;
    float milk = clamp(white * (.10 + .62 * plume + .50 * deep) + .85 * thin + .50 * crack, 0., 1.);
    s.baseColor = mix(vec3(.030, .090, .120), vec3(.70, .79, .85), milk); s.normal = normalize(n + side * (grown - .5) * (.30 + .5 * runs)); s.roughness = mix(.05, .30, plume * white); s.metallic = 0.; s.alpha = 1.;
    s.translucency = vec3(.30, .52, .62) * (.35 + .65 * milk); s.specular = 1.; if (runs > 0.) s.snow = 0.;
    // Grey and white by day, and blue only where one looks deep into it.
    if (house > 0. && i.color.a < .99) s.emissive = mix(vec3(.40, .47, .52), vec3(.10, .30, .46), 1. - smoothstep(.12, .62, milk)) * i.instance.r * i.color.a * (.22 + .75 * milk) * mix(.6, 1.15, two);
}
