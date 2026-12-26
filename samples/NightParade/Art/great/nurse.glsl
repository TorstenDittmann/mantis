// She who lies in the hall of roots. Vertex color: x how much a place was eaten and has closed again, or how near an edge, y how open to the light, z how far it is wood, how brown the cloth is, or how far along a root, w what it is: 1 skin, 2 cloth, 3 root, 4 the sash.
//   instance: x how bright the sap runs in her, y how far she has dried out
float cloud(vec2 p) { return .52 * noise2(p) + .27 * noise2(p * 2.1 + 7.) + .13 * noise2(p * 4.3 + 19.) + .08 * noise2(p * 8.9 + 31.); }
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.w + .5), open = clamp(i.color.y, 0., 1.), at = i.color.z; vec2 uv = i.uv; float pixel = length(dFdx(uv)) + length(dFdy(uv)), near = 1. - smoothstep(.0020, .0080, pixel), close = 1. - smoothstep(.0005, .0020, pixel);
    vec3 n = normalize(i.normal); bool under = dot(n, i.view) < 0.; if (under) n = -n; float big = cloud(uv * 5.), mid = cloud(uv * 26.), fine = noise2(uv * 420.); vec3 c; float rough = .6; vec2 slope = vec2(0.); s.translucency = vec3(0.); float glow = i.instance.x;
    if (kind < 1.5) {
        // Thin old skin over sinews, with brown spots. Toward hands and feet it has become the bark of a root, first in long cracks.
        vec3 skin = mix(vec3(.330, .225, .160), vec3(.455, .335, .245), mid); skin = mix(skin, vec3(.215, .120, .075), .55 * smoothstep(.62, .74, cloud(uv * 38. + 5.))); skin = mix(skin, vec3(.24, .22, .165), .38 * smoothstep(.55, .72, cloud(vec2(uv.x * 55., uv.y * 9.) + 11.)));
        float grain = cloud(vec2(uv.x * 95. + 3. * noise2(uv * vec2(20., 6.)), uv.y * 7.)), crack = smoothstep(.40, .26, grain), wood = smoothstep(.38, .62, at + .42 * (grain - .5)); vec3 bark = mix(vec3(.060, .034, .022), vec3(.235, .150, .098), grain); bark = mix(bark, vec3(.30, .225, .165), .5 * smoothstep(.6, .8, grain));
        c = mix(skin, bark, wood); rough = mix(.52, .74, wood); float pore = noise2(uv * vec2(900., 700.)), wrinkle = cloud(vec2(uv.x * 40., uv.y * 210.)); slope = mix(vec2(pore - .5, 1.6 * (wrinkle - .5)) * .35, vec2((noise2(vec2(uv.x * 180., uv.y * 10.)) - .5) * 1.5, 0.), wood) * near;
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
        float ring = noise2(vec2(2., at * 90. + 40. * i.color.x)), old = i.color.x; c = mix(mix(vec3(.42, .33, .245), vec3(.095, .056, .036), smoothstep(.1, .8, old)), vec3(.50, .43, .33), .65 * smoothstep(.72, 1., at)); c *= .72 + .5 * ring; rough = .66; slope = vec2(0., (ring - .5) * .8 * near); s.translucency = vec3(.10, .045, .02); s.emissive += vec3(1.05, .34, .070) * glow * smoothstep(.62, .85, ring) * smoothstep(.45, .85, old) * .10;
    }
    float dry = i.instance.y; c = mix(c, vec3(dot(c, vec3(.35, .45, .20))) * vec3(1.02, .95, .86), dry * .75); rough = mix(rough, .92, dry);
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(uv), f = dFdy(uv); vec3 u = cross(b, n) * e.x + cross(n, a) * f.x, v = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y) * .7); s.baseColor = c * mix(vec3(.42, .33, .27), vec3(1.), smoothstep(0., .75, open)) * (under ? .6 : 1.); s.roughness = clamp(rough + .06 * (fine - .5), .15, 1.); s.metallic = 0.; s.occlusion = mix(.25, 1., open); s.snow = 0.; s.alpha = 1.;
}
