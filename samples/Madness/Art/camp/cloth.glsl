// Canvas of tents and tarpaulins, seen from both sides. UV is in metres. Vertex colour: tint, and in alpha how loose the cloth is.
//   look   how much light comes through, snow and frost on it, dirt, how often the weave repeats in a metre
//   even   one over the mean colour of the weave, and its contrast
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    bool inside = dot(n, i.view) < 0.;
    if (inside) n = -n;
    if (abs(n.y) > .15) inside = n.y < 0.; // A roof shows its lower side to those who are in it, whichever way it was sewn.
    vec2 uv = i.uv * look.w;
    mat3 to = frame(n, i.position, i.uv);
    vec4 a = texture(weave, uv); a.r = .6 * pow(clamp(a.r * even.r, .05, 3.), even.w); vec4 d = texture(weavedata, uv);
    float old = cloud(i.uv * vec2(1.1, .8) + 3.), stain = smoothstep(.55, .8, cloud(i.uv * vec2(2.3, .7) + 11.));
    // Creases run away from where the cloth is held.
    vec2 q = i.uv * vec2(2.6, .55) + 1.4 * vec2(cloud(i.uv * .9), cloud(i.uv * .7 + 5.));
    float crease = noise2(q) + .5 * noise2(q * 2.7 + 4.) + .25 * noise2(q * 6.1);
    float e = .03;
    vec2 slope = vec2(noise2(q + vec2(e, 0.)) + .5 * noise2((q + vec2(e, 0.)) * 2.7 + 4.) + .25 * noise2((q + vec2(e, 0.)) * 6.1) - crease,
                      noise2(q + vec2(0., e)) + .5 * noise2((q + vec2(0., e)) * 2.7 + 4.) + .25 * noise2((q + vec2(0., e)) * 6.1) - crease) / e;
    vec3 color = s.baseColor * (.62 + .6 * a.r) * (.78 + .38 * old);
    // Sun and salt wind have bleached the side that is outside. A low sun is yellow enough by itself.
    if (!inside) color = mix(color, dot(color, vec3(.2126, .7152, .0722)) * vec3(.87, .86, .85), .72);
    color = mix(color, color * vec3(.62, .55, .45), (stain * .55 + .25 * smoothstep(.6, 1., old)) * look.z);
    // Widths of cloth are sewn together with two rows of thread, and the seam pulls.
    float across = fract(i.uv.x / .74) * .74 - .37, seam = abs(across), wide = max(fwidth(i.uv.x), 1e-4);
    float felled = 1. - smoothstep(.011, .011 + wide * 1.5, seam), row = min(abs(seam - .008), 1.);
    float stitch = (1. - smoothstep(.0008, .0008 + wide, row)) * step(.35, fract(i.uv.y / .0065)) * clamp(1.4 - wide / .0016, 0., 1.);
    float pull = smoothstep(.09, .012, seam) * (noise2(vec2(i.uv.y * 26., floor(i.uv.x / .74) * 7.)) - .5);
    color *= mix(1., .86, felled) * (1. + .22 * pull);
    color = mix(color, color * .35 + vec3(.05, .042, .03), stitch * .8);
    // After a storm (snow of more than one on it) the hem has drunk from the drift, and melting snow has run down from the roof in tongues.
    float wet = 0.;
    if (look.y > 1.) color = mix(vec3(dot(color, vec3(.3, .5, .2))), color, .62); // A summer of sun and frost has bleached it.
    if (!inside && look.y > 1.) {
        float foot = i.position.y - .35 + .55 * (cloud(i.uv * vec2(1.9, .5) + 21.) - .5), run = noise2(vec2(i.uv.x * 5.3, 3.)) * .65 + noise2(vec2(i.uv.x * 17., 8.)) * .35;
        wet = max(smoothstep(.42, .0, foot), smoothstep(.50, .70, run) * smoothstep(.35 + 1.2 * run, 1.75, i.position.y) * step(n.y, .3) * .8);
        wet = max(wet, .55 * smoothstep(.56, .74, cloud(i.uv * vec2(.8, .6) + 31.)));
        color *= mix(vec3(1.), vec3(.50, .47, .44), wet);
    }
    // Smoke and breath: dark under the ridge, and rime near the ground that glitters.
    float rime = 0.;
    if (inside) {
        float low = i.position.y + .5 * (cloud(i.uv * vec2(1.7, 1.1)) - .5) + .12 * (noise2(i.uv * 31.) - .5);
        color *= mix(1., .55, smoothstep(1.9, 2.95, low) * look.z);
        // Fine crystals, which run together into a grey bloom from farther off, and fern out along the weave.
        float grain = clamp(1.3 - wide / .0012, 0., 1.), patchy = cloud(i.uv * 5.3 + 9.), clump = noise2(i.uv * 58.) * .6 + noise2(i.uv * 133.) * .4;
        float fine = mix(.5, .5 * noise2(i.uv * 610.) + .5 * noise2(i.uv.yx * 1130.), grain), reach = smoothstep(.95, .1, low + .9 * (patchy - .5));
        rime = reach * (.45 + .55 * smoothstep(.25, .8, fine + .7 * (clump - .5) + .3 * reach));
    }
    vec2 bump = (d.xy * 2. - 1.) * .8 - slope * (inside ? vec2(.095, .035) : vec2(.16, .05));
    bump.x += sign(across) * .55 * felled * smoothstep(.004, .011, seam) + .5 * pull;
    vec3 normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    float lies = 0.;
    if (!inside) {
        float up = n.y + .5 * (cloud(i.position.xz * 2.3 + i.position.y) - .5) + .35 * (crease - .85);
        lies = max(smoothstep(.66, .92, up), .55 * smoothstep(.62, .2, crease * .55 + .3 * a.a)) * look.y;
    }
    lies = max(lies, rime * .8 * look.y);
    // On the roof of Lake's tent, where nobody can reach: something with five arms has leaned on it from outside, and the cloth is wet there.
    float damp = 0.;
    if (inside && i.instance.a < .75) {
        vec2 q = vec2(i.position.z + 20.95, (i.position.x + 15.3) * 1.18);
        float r = length(q), a = atan(q.y, q.x) + .22 + .25 * r, part = 6.2831853 / 5.;
        float k = floor(a / part + .5), far = .27 + .15 * noise2(vec2(k * 3.7 + 9., 1.5));
        a = a - part * k + .5 * (noise2(vec2(k * 5.1 + 20., r * 5.)) - .5) * smoothstep(.05, .3, r);
        vec2 arm = r * vec2(cos(a), sin(a));
        float ragged = .012 * (noise2(q * 47.) - .5) + .02 * (noise2(q * 13.) - .5), hub = r - .085;
        float bone = abs(arm.y) - mix(.034, .017, clamp(arm.x / .26, 0., 1.)) + step(.27, arm.x);
        float split = max(arm.x - .2, 0.), finger = abs(abs(abs(arm.y) - split * .42) - split * .21) - mix(.012, .004, clamp(split / .2, 0., 1.)) + step(arm.x, .2) + step(.41, arm.x);
        float near = min(min(hub, bone), finger) + ragged;
        damp = smoothstep(.016, -.016, near) * smoothstep(far, far * .62, r) * (.75 + .5 * noise2(q * 23.));
        // Water has run down the slope from it.
        float lane = noise2(vec2(q.x * 38., 2.)), run = smoothstep(.62, .72, lane) * step(abs(q.x), .3) * smoothstep(-.05, -.12, q.y) * smoothstep(-.32 - .5 * lane, -.2, q.y);
        damp = max(damp, .7 * run);
        damp = max(damp, .35 * smoothstep(.07, .0, near));
        color *= mix(vec3(1.), vec3(.30, .32, .27), damp);
    }
    s.baseColor = mix(color, vec3(.80, .84, .89), lies);
    s.roughness = mix(mix(mix(.93, .66, wet), .82, lies), .38, damp);
    s.normal = normalize(mix(normal, n, lies * .5));
    s.translucency = color * look.x * (1. - .75 * lies) * (1. - .5 * wet) * (.7 + .5 * a.r);
    s.occlusion *= mix(1., d.w, .6);
    s.metallic = 0.;
    s.alpha = 1.;
}
