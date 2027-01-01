// The abbot where nothing covers him, painted. Vertex color: x how black the mask is round eyes and beak (or how far along horn and claw), y how open to the light, z what it is, w the hidden side of the eye below 0.
//   0 skin, 1 beak, 2 eye, 3 claw, 4 scales of the shanks, 5 tongue
//   instance: y how much his eyes glow
//= HAND vec4(.6, 3., .45, .12) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), open = clamp(i.color.y, 0., 1.), x = clamp(i.color.x, 0., 1.), up = smoothstep(-.5, .9, normalize(i.normal).y), big = noise2(i.uv * 14.); vec3 c; float rough = .65; s.metallic = 0.; s.scatter = vec3(0.);
    if (kind > 4.5) { c = mix(vec3(.080, .026, .034), vec3(.320, .090, .090), open); rough = .3; }
    else if (kind > 3.5) { float ring = smoothstep(.30, .42, abs(fract(i.uv.y * 17.) - .5)); c = mix(vec3(.030, .028, .040), vec3(.130, .115, .120), .5 * up + .4 * big) * mix(1., .55, ring); rough = .5; }
    else if (kind > 2.5) { c = mix(vec3(.100, .085, .080), vec3(.016, .014, .020), smoothstep(0., .45, x)); rough = .30; }
    else if (kind > 1.5) {
        // Gold in black, and a small pupil that misses nothing.
        vec2 e = i.color.xy * 2. - 1.; float r = i.color.w < 0. ? 1. : length(e), ring = 1. - smoothstep(.72, .78, r), hole = 1. - smoothstep(.20, .25, r); vec3 gold = mix(vec3(1., .66, .16), vec3(.72, .26, .03), smoothstep(.28, .74, r)); c = mix(vec3(.010, .008, .012), gold, ring); c = mix(c, vec3(.004), hole); rough = .10; s.emissive += gold * ring * (1. - hole) * (.18 + .9 * i.instance.y); open = 1.;
    } else if (kind > .5) {
        // Black horn. The ridge is worn to a grey line, and the point to the colour of bone.
        c = mix(vec3(.012, .012, .020), vec3(.085, .085, .110), smoothstep(.45, 1., up) * .8 + .25 * big); c = mix(c, vec3(.420, .330, .220), smoothstep(.72, .98, x) * .75); rough = .32; open = mix(.4, 1., open);
    } else {
        // Old skin, burnt by wind and sun so that it stands out from the pale sand below him, violet in the folds. Round eyes and beak it is as black as his feathers.
        c = mix(mix(vec3(.130, .070, .085), vec3(.215, .125, .105), smoothstep(.1, .7, open)), vec3(.245, .135, .098), up * .75 * open + .15 * (big - .5)); c = mix(c, mix(vec3(.018, .015, .026), vec3(.060, .050, .072), up), smoothstep(.40, .60, x));
    }
    s.baseColor = c * mix(vec3(.45, .38, .52), vec3(1.), smoothstep(0., .6, open)); s.roughness = rough; s.occlusion = mix(.40, 1., open); s.snow = 0.; s.alpha = 1.;
}
