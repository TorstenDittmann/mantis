// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// She who lies in the hall of roots. Vertex color: x how much a place was eaten and has closed again, or how near an edge, y how open to the light, z how far it is wood, how brown the cloth is, or how far along a root, w what it is: 1 skin, 2 cloth, 3 root, 4 the sash.
//   instance: x how bright the sap runs in her, y how far she has dried out
float cloud(vec2 p) { return .52 * soften(p) + .27 * soften(p * 2.1 + 7.) + .13 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w + .5), open = clamp(i.color.y, 0., 1.), at = i.color.z; vec2 uv = i.uv; float pixel = length(dFdx(uv)) + length(dFdy(uv)), near = 1. - smoothstep(.0020, .0080, pixel), close = 1. - smoothstep(.0005, .0020, pixel);
    vec3 n = normalize(i.normal); bool under = dot(n, i.view) < 0.; if (under) n = -n; float big = cloud(uv * 5.), mid = cloud(uv * 26.), fine = soften(uv * 420.); vec3 c; float rough = .6; vec2 slope = vec2(0.); s.translucency = vec3(0.); float glow = i.instance.x;
    if (kind < 1.5) {
        // Thin old skin over sinews, with brown spots. Toward hands and feet it has become the bark of a root, first in long cracks.
        vec3 skin = mix(vec3(.330, .225, .160), vec3(.455, .335, .245), mid); skin = mix(skin, vec3(.215, .120, .075), .55 * smoothstep(.62, .74, cloud(uv * 38. + 5.))); skin = mix(skin, vec3(.24, .22, .165), .38 * smoothstep(.55, .72, cloud(vec2(uv.x * 55., uv.y * 9.) + 11.)));
        float grain = cloud(vec2(uv.x * 95. + 3. * soften(uv * vec2(20., 6.)), uv.y * 7.)), crack = smoothstep(.40, .26, grain), wood = smoothstep(.38, .62, at + .42 * (grain - .5)); vec3 bark = mix(vec3(.060, .034, .022), vec3(.235, .150, .098), grain); bark = mix(bark, vec3(.30, .225, .165), .5 * smoothstep(.6, .8, grain));
        c = mix(skin, bark, wood); rough = mix(.52, .74, wood); float pore = soften(uv * vec2(900., 700.)), wrinkle = cloud(vec2(uv.x * 40., uv.y * 210.)); slope = mix(vec2(pore - .5, 1.6 * (wrinkle - .5)) * .35, vec2((soften(vec2(uv.x * 180., uv.y * 10.)) - .5) * 1.5, 0.), wood) * near;
        // Where they have eaten: smooth and pale, and round it a ring as on a sawn branch.
        float eaten = smoothstep(.15, .85, i.color.x), ring = .5 + .5 * sin(i.color.x * 34.); c = mix(c, mix(vec3(.47, .335, .225), vec3(.60, .47, .34), .4 * ring + .6 * mid), eaten * .92); rough = mix(rough, .34, eaten); slope *= 1. - .85 * eaten;
        s.translucency = vec3(.16, .055, .022) * (1. - .7 * wood); s.emissive += vec3(1.05, .34, .070) * glow * crack * wood * (.55 + .45 * mid) * .55 * (1. - eaten) + vec3(.9, .30, .07) * glow * eaten * .035;
    } else if (kind < 2.5 || kind > 3.5) {
        // White cloth for one night, that has now been worn for forty years.
        bool sash = kind > 3.5; vec2 q = uv * 620.; float over = mod(floor(q.x) + floor(q.y), 2.); vec2 f = fract(q) - .5; c = mix(vec3(.40, .365, .300), vec3(.560, .530, .460), .55 * mid + .45 * big); float brown = at + .30 * (cloud(uv * 7. + 3.) - .5) * smoothstep(.0, .2, at), line = smoothstep(.05, .0, abs(brown - .42)) + .6 * smoothstep(.04, .0, abs(brown - .70));
        c = mix(c, vec3(.235, .140, .072), smoothstep(.18, .80, brown) * .86); c = mix(c, vec3(.120, .064, .032), smoothstep(.72, 1.05, brown) * .85); c *= 1. - .30 * line; c = mix(c, vec3(.33, .24, .15), .35 * smoothstep(.60, .76, cloud(uv * 3.3 + 17.)));
        float crease = smoothstep(.0035, .0, abs(fract(uv.x / .38 + .1) - .5) * .38) + smoothstep(.0035, .0, abs(fract(uv.y / .44 + .3) - .5) * .44); c *= 1. - .14 * crease * near; slope = (over > .5 ? vec2(-f.x, .3 * f.y) : vec2(.3 * f.x, -f.y)) * .5 * close + crease * .16 * near + (vec2(cloud(uv * 17.), cloud(uv * 17. + 9.)) - .5) * .5 * near; c *= mix(1., .82 + .22 * over, close); c *= mix(vec3(1.), vec3(.55, .46, .38), i.color.x * .6);
        rough = mix(.88, .60, smoothstep(.5, 1., brown)); s.translucency = c * .16;
    } else {
        // Roots: brown skin with pale rings, white where they grow.
        float ring = soften(vec2(2., at * 90. + 40. * i.color.x)), old = i.color.x; c = mix(mix(vec3(.42, .33, .245), vec3(.095, .056, .036), smoothstep(.1, .8, old)), vec3(.50, .43, .33), .65 * smoothstep(.72, 1., at)); c *= .72 + .5 * ring; rough = .66; slope = vec2(0., (ring - .5) * .8 * near); s.translucency = vec3(.10, .045, .02); s.emissive += vec3(1.05, .34, .070) * glow * smoothstep(.62, .85, ring) * smoothstep(.45, .85, old) * .10;
    }
    // While the wall holds her she is of its colour: brown to the knees with sap, and bark at her edges. Only her breast and her face are pale.
    float wall = i.instance.z; if (wall > 0.) { vec2 q = i.position.xz - vec2(-1194., 702.95); float side = abs(q.x), high = i.position.y - (-3.62), edge = max(smoothstep(.16, .52, side + .16 * (big - .5)), smoothstep(1.55, .35, high + .5 * (big - .5))) * wall; float grain = cloud(vec2(i.position.x * 24. + 2. * soften(i.position.xy * vec2(3., 1.5)), i.position.y * 2.2)), split = smoothstep(.40, .27, grain); vec3 bark = mix(vec3(.050, .026, .016), vec3(.245, .125, .070), smoothstep(.2, .75, grain)); if (kind > 1.5) { c = mix(c, bark, edge * .93); c = mix(c, c * vec3(.80, .56, .38), wall * .75); rough = mix(rough, .70, edge); s.translucency *= 1. - edge; slope = mix(slope, vec2(0.), edge * .6); s.emissive += vec3(.80, .24, .045) * glow * split * edge * .55; } }
    float dry = i.instance.y; c = mix(c, vec3(dot(c, vec3(.35, .45, .20))) * vec3(1.02, .95, .86), dry * .75); rough = mix(rough, .92, dry);
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y) * .7); s.baseColor = c * mix(vec3(.42, .33, .27), vec3(1.), smoothstep(0., .75, open)) * (under ? .6 : 1.); s.roughness = clamp(rough + .06 * (fine - .5), .15, 1.); s.metallic = 0.; s.occlusion = mix(.25, 1., open); s.snow = 0.; s.alpha = 1.;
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
