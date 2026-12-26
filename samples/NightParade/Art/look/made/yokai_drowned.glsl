// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of somebody who has been in the sea for nine years: wax, grey and a little green, blue lines under it, and water that runs down and does not dry.
// A vertex keeps the place where it was sculpted: x and z in the UV, y in the alpha of the color. Red is how open it is, green how it bends, blue what the sculptor painted: how much blood ran there, .5 for weed, more for a nail.
//   instance: x which of them it is, y how high above the water the hand is, from 0 to 1
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (cloud(p.xz) + cloud(p.yz + 3.7) + cloud(p.xy + 9.1)) / 3.; }
void detailed(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b, who = i.instance.x * 3.7;
    float broad = cloud3(p * 13. + who), fine = cloud3(p * 75. + 5.), edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.);
    s.alpha = 1.; s.metallic = 0.; s.snow = 0.; vec3 color; float rough, high;
    if (paint > .47 && paint < .53) { color = mix(vec3(.010, .014, .006), vec3(.034, .036, .012), fine) * mix(.6, 1.2, broad); rough = .22; high = cloud3(p * 260.); s.scatter = vec3(0.); s.translucency = vec3(.004, .007, .002); }
    else {
        vec3 wax = mix(vec3(.205, .218, .196), vec3(.128, .150, .142), smoothstep(.30, .72, broad)); wax = mix(wax, vec3(.094, .106, .122), .30 * fract(i.instance.x * .37));
        // Where blood once was it has gone dark. The veins are drawn under the wax as on marble.
        float dark = paint < .47 ? paint / .45 : 0.; color = mix(wax, vec3(.074, .076, .092), clamp(dark * .75 + .30 * smoothstep(.6, .8, broad), 0., 1.));
        vec2 q = vec2(atan(p.x, p.y) * .036, p.z); float vein = 1. - abs(2. * soften(q * vec2(58., 19.) + 1.1 * soften(q * 70. + who) + who) - 1.); color = mix(color, vec3(.060, .082, .098), smoothstep(.90, 1., vein) * smoothstep(.35, .65, cloud(q * 24. + 3.)) * .50);
        float slime = smoothstep(.56, .70, cloud3(p * 27. + 11. + who)) * .5 + .5 * hollow; color = mix(color, vec3(.030, .040, .022), slime * .55); color *= mix(.70, 1.12, fine) * mix(1., .50, hollow);
        rough = mix(.36, .24, broad) + .12 * fine; high = cloud3(p * 190.) * .7 + .3 * fine; s.scatter = vec3(.010, .013, .012); s.translucency = vec3(.004, .006, .006) * edge;
        if (paint > .53) { float t = (paint - .55) / .45; color = mix(vec3(.085, .088, .072), vec3(.20, .19, .14), smoothstep(.70, .95, t)) * mix(.6, 1., fine); rough = .22; }
    }
    // Water runs toward the elbow in thin threads and stands on the skin in drops.
    float turn = atan(p.x, p.y) * 5., run = smoothstep(.66, .86, soften(vec2(turn * 2.4 + 1.2 * soften(vec2(p.z * 22., who)), p.z * 7. - i.time * .55 + who))) * i.instance.y, bead = smoothstep(.66, .80, cloud3(p * 118. + who)) * smoothstep(.45, .65, broad);
    high += .9 * run + .5 * bead; rough = mix(rough, .07, clamp(run + .8 * bead, 0., 1.)); color *= 1. - .22 * run;
    vec3 dx = dFdx(i.position), dy = dFdy(i.position); float d = dot(cross(dx, dy), n); vec3 b = dFdx(high) * cross(dy, n) + dFdy(high) * cross(n, dx); s.normal = normalize(n - b * .0011 * sign(d) / max(abs(d), 1e-10));
    s.baseColor = color; s.roughness = rough; s.occlusion = mix(.2, 1., smoothstep(0., .85, open)); s.specular = mix(.4, 1., open);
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
