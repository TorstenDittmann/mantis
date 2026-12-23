// Dead skin, claws and teeth. The vertex color carries the point on the unposed body in metres, and in its last number
// four times the part's number plus how sharp the edge is. UV holds the light that reaches the point and what was painted
// there: below one half the flesh has died off, above it is bloody.
//   pale   rgb of the skin, roughness
//   dead   rgb of what has died off and of the hollows, amount
//   blood  rgb of the blood, its roughness
//   look   strength of the pores, veins, soft light through the skin, 1 for horn and 9 for eyes. For eyes the first is how much more they glow.
float hash31(vec3 p) { p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
    vec3 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash31(c), hash31(c + vec3(1, 0, 0)), f.x), mix(hash31(c + vec3(0, 1, 0)), hash31(c + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash31(c + vec3(0, 0, 1)), hash31(c + vec3(1, 0, 1)), f.x), mix(hash31(c + vec3(0, 1, 1)), hash31(c + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float cloud(vec3 p) { return .55 * noise3(p) + .29 * noise3(p * 2.03 + 7.1) + .16 * noise3(p * 4.1 + 3.7); }

// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .40) / .60, 0., 1.) * 1.03, heat = gone * 3.; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .32, heat, n), rim = exp((holes - n) * 26.) * step(.001, holes), front = exp(-abs(n - heat + .16) * 24.);
    float grain = noise2(p.xy * 43. + p.z * 31.), crack = smoothstep(.075, .0, abs(grain - .5)) * black * smoothstep(1.1, .3, gone), flake = smoothstep(.52, .78, noise2(p.zy * 61. + p.x * 37.)) * smoothstep(.15, .7, gone);
    s.baseColor = mix(s.baseColor, mix(vec3(.011, .010, .010), vec3(.17, .16, .155), flake), black); s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black;
    s.emissive = s.emissive * (1. - black) + vec3(7., 1.15, .07) * (rim + .75 * front * step(heat, 1.5) + .30 * crack);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float part = floor(i.color.w / 4. + .001), bend = i.color.w - part * 4.;
    float open = clamp(i.uv.x, 0., 1.), paint = clamp(i.uv.y, 0., 1.);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), bx = dFdx(p), by = dFdy(p);
    vec3 blend = pow(abs(normalize(cross(bx, by) + 1e-12)), vec3(5.)); blend /= blend.x + blend.y + blend.z;
    vec3 q = p + part * vec3(.37, .73, .19) * look.w;
    vec4 tx = texture(hide, q.zy * 7.), ty = texture(hide, q.xz * 7.), tz = texture(hide, q.xy * 7.);
    vec4 fx = texture(hide, q.yz * 19.), fy = texture(hide, q.zx * 19.), fz = texture(hide, q.yx * 19.);
    vec4 t = tx * blend.x + ty * blend.y + tz * blend.z, f = fx * blend.x + fy * blend.y + fz * blend.z;
    vec2 ax = tx.xy * 2. - 1., ay = ty.xy * 2. - 1., az = tz.xy * 2. - 1., cx = fx.xy * 2. - 1., cy = fy.xy * 2. - 1., cz = fz.xy * 2. - 1.;
    vec3 slope = .55 * (blend.x * vec3(0., ax.y, ax.x) + blend.y * vec3(ay.x, 0., ay.y) + blend.z * vec3(az.x, az.y, 0.));
    slope += .75 * (blend.x * vec3(0., cx.x, cx.y) + blend.y * vec3(cy.y, 0., cy.x) + blend.z * vec3(cz.y, cz.x, 0.));

    float broad = cloud(q * 11.), fine = cloud(q * 70.);
    float ridge = clamp((bend - .54) * 5., 0., 1.), hollow = clamp((.47 - bend) * 5., 0., 1.);
    // Skin lies thin and yellow over bone, and the blood that is left has sunk into the hollows.
    float sunk = clamp((1. - open) * 1.15 + hollow * .55 + .55 * (broad - .5), 0., 1.);
    vec3 color = pale.rgb * (.80 + .42 * t.a) * mix(vec3(1.), vec3(1.10, 1.0, .82), ridge * .8);
    color = mix(color, color * vec3(.70, .52, .60), smoothstep(.42, .72, broad) * .75 * look.y * 1.8);
    color = mix(color, vec3(.085, .095, .085), smoothstep(.25, .9, t.b) * look.y * (1. - .5 * ridge) * smoothstep(.30, .62, noise3(q * 9. + 4.)));
    color = mix(color, dead.rgb, dead.a * smoothstep(.22, .95, sunk));
    float black = smoothstep(.0, .42, .5 - paint); color = mix(color, dead.rgb * .55, black * .94);
    float rough = pale.w + .16 * (t.a - .5) + .12 * sunk - .08 * ridge - .10 * black;
    // Blood runs, pools and dries at its edge.
    float wet = smoothstep(.10, .34, (paint - .5) * 1.15 + .30 * (fine - .5) + .22 * (t.a - .5)), rim = wet * (1. - smoothstep(.55, .95, wet));
    color = mix(color, blood.rgb * (.55 + .9 * fine), wet * .96); color = mix(color, blood.rgb * .35, rim * .6); rough = mix(rough, blood.w + .30 * rim + .18 * fine, wet);
    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = clamp(rough, .16, .95); s.occlusion = mix(1., open, .95);
    s.translucency = look.z * vec3(.55, .16, .10) * (1. - wet) * (1. - black);

    // Eyes throw light back, as a wolf's do. What was painted holds how far the point looks forward.
    if (look.w > 8.) {
        float ahead = paint * 2. - 1., r = sqrt(max(0., 1. - ahead * ahead)) + (ahead < 0. ? 1. : 0.), glint = pow(clamp(dot(n, i.view), 0., 1.), 10.);
        float pupil = 1. - smoothstep(.15, .21, r), iris = 1. - smoothstep(.50, .58, r), rays = .35 + .65 * noise3(p * 900.), vein = smoothstep(.62, .80, noise3(p * vec3(700., 260., 700.))) * smoothstep(.55, 1., r);
        vec3 white = mix(vec3(.20, .15, .085), vec3(.13, .008, .005), clamp(vein + smoothstep(.75, 1.1, r) * .8, 0., 1.)); s.baseColor = mix(mix(white, pale.rgb * (4. + 8. * rays), iris), vec3(.002), pupil);
        s.roughness = .05; s.translucency = vec3(0.); s.emissive = (1. + look.x) * vec3(1.25, .20, .035) * (iris * (.35 + .9 * rays) * (1. - pupil) * (.25 + glint) + .10 * glint * (1. - iris)); s.normal = n; ashes(s, 1. - i.instance.w, p); return;
    }

    slope *= .62 * look.x * (1. - .72 * wet);
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14);
    float steep = length(lift); lift *= min(1., .85 / max(steep, 1e-6)); s.normal = normalize(n - lift);
    ashes(s, 1. - i.instance.w, p);
}
