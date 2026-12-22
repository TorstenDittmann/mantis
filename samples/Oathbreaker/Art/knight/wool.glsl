// Heavy wool that has been through the winter. The vertex color carries metres across from the middle, metres down from the
// pins, metres to the nearest long edge and metres to the hem.
//   dye     rgb of the wool, roughness
//   thread  rgb of the embroidered border, how much of it is left
//   lining  rgb of the side toward the body, roughness
//   rags    how torn it is, a seed, its length
// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .3) / .7, 0., 1.) * 1.03, heat = gone * 1.3; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .30, heat, n), rim = exp((holes - n) * 22.) * step(.001, holes), vein = exp(-abs(n - heat * .72) * 70.);
    s.baseColor *= 1. - .93 * black; s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black; s.emissive += vec3(7., 1.15, .07) * (rim + .45 * vein);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.color.xy; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float broad = noise2(p * 7. + rags.y) * .6 + noise2(p * 19. + rags.y) * .4, fine = mix(.5, noise2(p * 130.), 1. - smoothstep(.3, .9, length(fwidth(p)) * 130.));
    // A twill weave: ribs that climb at forty-five degrees.
    float cell = length(fwidth(p)) * 900., fade = 1. - smoothstep(.3, 1.1, cell); float rib = sin((p.x + p.y) * 2600.) * .5 + .5, nap = mix(.5, noise2(p * vec2(700., 240.)), 1. - smoothstep(.25, .7, length(fwidth(p)) * 700.));
    vec2 sx = dFdx(p), sy = dFdy(p); bool within = sx.x * sy.y - sx.y * sy.x > 0.; vec4 yarn = within ? lining : dye;
    vec3 wool = yarn.rgb * (.55 + .75 * broad) * mix(1., .72 + .5 * rib, fade * .6) * (.85 + .3 * nap);
    // Rain, road and ash climb from the hem.
    float mud = smoothstep(.42, 0., i.color.w + .22 * (broad - .5)) * clamp(rags.x * 1.5 - .1, 0., 1.); wool = mix(wool, vec3(.040, .031, .024) * (.6 + .8 * fine), mud * .85);
    float faded = smoothstep(.55, .9, noise2(p * 3.1 + 5.)); wool = mix(wool, vec3(dot(wool, vec3(.4))) + vec3(.012, .006, .004), .45 * faded);
    // Two lines of couched thread with a running twist between them.
    float edge = i.color.z; float line = max(1. - abs(edge - .030) / .0035, 1. - abs(edge - .072) / .0035); float vine = 1. - abs(edge - .051 - .012 * sin(p.y * 92.)) / .0030;
    float leaf = 1. - length(vec2(edge - .051 + .011 * sin(p.y * 92.) * 1., (fract(p.y * 29.28 + .25) - .5) * .021)) / .0065; float gold = (within ? 0. : 1.) * clamp(max(max(line, vine), leaf) * 1.6, 0., 1.) * smoothstep(1.02 - thread.w, .80 - thread.w * .5, noise2(p * 11. + 3.) * .7 + .3 * fine + mud * .5);
    float stitch = .6 + .4 * sin(p.y * 2400. + edge * 1800.); wool = mix(wool, thread.rgb * stitch, gold);
    float h0 = noise2(p * 42.), hx = noise2(p * 42. + vec2(.12, 0.)), hy = noise2(p * 42. + vec2(0., .12)); vec2 slope = vec2(hx - h0, hy - h0) * .55 + vec2(cos((p.x + p.y) * 2600.)) * .16 * fade;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1); vec2 mx = dFdx(p), my = dFdy(p);
    vec3 lift = (r1 * dot(slope, mx) + r2 * dot(slope, my)) * sign(det) / max(abs(det), 1e-14); lift *= min(1., .8 / max(length(lift), 1e-6)); s.normal = normalize(n - lift);
    // The nap stands off the cloth and catches light along every edge.
    float down = pow(1. - clamp(abs(dot(n, i.view)), 0., 1.), 3.); wool += (wool * 2.5 + vec3(.012)) * down * (1. - gold);
    s.baseColor = wool; s.alpha = 1.; s.metallic = gold * .7; s.roughness = mix(yarn.w, .42, gold); s.occlusion = mix(.75, 1., broad);
    ashes(s, 1. - i.instance.w, vec3(p, 0.));
}
