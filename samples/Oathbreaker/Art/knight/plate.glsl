// Forged plate. The vertex color carries the point on the unposed armour in metres and a number for the plate,
// UV the light that reaches it and the sharpness of its edge, both measured by armory.cs.
//   bare    rgb of the clean metal, roughness
//   patina  rgb of the oxide that nobody can polish out of the hollows, amount
//   wear    bright edges, rust, soot
//   battle  how much of the scars that weapons left, mud from below, stains, how much one plate differs from the next
float hash31(vec3 p) { p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
    vec3 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash31(c), hash31(c + vec3(1, 0, 0)), f.x), mix(hash31(c + vec3(0, 1, 0)), hash31(c + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash31(c + vec3(0, 0, 1)), hash31(c + vec3(1, 0, 1)), f.x), mix(hash31(c + vec3(0, 1, 1)), hash31(c + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float cloud(vec3 p) { return .52 * noise3(p) + .27 * noise3(p * 2.03 + 7.1) + .14 * noise3(p * 4.1 + 3.7) + .07 * noise3(p * 8.3); }

// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .3) / .7, 0., 1.) * 1.03, heat = gone * 1.3; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .30, heat, n), rim = exp((holes - n) * 22.) * step(.001, holes), vein = exp(-abs(n - heat * .72) * 70.);
    s.baseColor *= 1. - .93 * black; s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black; s.emissive += vec3(7., 1.15, .07) * (rim + .45 * vein);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float plate = i.color.w;
    float open = clamp(i.uv.x, 0., 1.), bend = i.uv.y;
    vec3 n = normalize(i.normal);
    if (dot(n, i.view) < 0.) n = -n;

    // The same surface seen from the posed world and from the bench, one step right and one step down the screen.
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), bx = dFdx(p), by = dFdy(p);
    vec3 face = abs(normalize(cross(bx, by) + 1e-12));
    vec3 blend = pow(face, vec3(6.)); blend /= blend.x + blend.y + blend.z;
    vec3 q = p + plate * vec3(.37, .73, .19);

    // Scratches, pits and hammer marks from three sides. RG is a slope, B the depth of a scratch, A grime.
    vec4 gx = texture(grain, q.zy * 6.1), gy = texture(grain, q.xz * 6.1), gz = texture(grain, q.xy * 6.1);
    vec4 fx = texture(grain, q.yz * 17.3), fy = texture(grain, q.zx * 17.3), fz = texture(grain, q.yx * 17.3);
    vec4 g = gx * blend.x + gy * blend.y + gz * blend.z, f = fx * blend.x + fy * blend.y + fz * blend.z;
    vec2 ax = gx.xy * 2. - 1., ay = gy.xy * 2. - 1., az = gz.xy * 2. - 1.;
    vec2 cx = fx.xy * 2. - 1., cy = fy.xy * 2. - 1., cz = fz.xy * 2. - 1.;
    vec3 slope = blend.x * vec3(0., ax.y, ax.x) + blend.y * vec3(ay.x, 0., ay.y) + blend.z * vec3(az.x, az.y, 0.);
    slope += .55 * (blend.x * vec3(0., cx.x, cx.y) + blend.y * vec3(cy.y, 0., cy.x) + blend.z * vec3(cz.y, cz.x, 0.));
    // Planished by hand: the sheet is never quite true, and that is what makes its reflections swim.
    float e = .0022; vec3 h = q * 62.;
    float h0 = noise3(h) + .45 * noise3(h * 2.3);
    vec3 planish = vec3(noise3(h + vec3(e * 62., 0, 0)) + .45 * noise3(h * 2.3 + vec3(e * 142.6, 0, 0)),
                        noise3(h + vec3(0, e * 62., 0)) + .45 * noise3(h * 2.3 + vec3(0, e * 142.6, 0)),
                        noise3(h + vec3(0, 0, e * 62.)) + .45 * noise3(h * 2.3 + vec3(0, 0, e * 142.6))) - h0;

    // What weapons did to it, from three sides on a tile of half a metre. RG is a slope, B an open cut, A where the oil is rubbed off.
    vec4 sx = texture(scars, q.zy * 1.9), sy = texture(scars, q.xz * 1.9), sz = texture(scars, q.xy * 1.9), hurt = (sx * blend.x + sy * blend.y + sz * blend.z) * battle.x;
    vec2 dx = sx.xy * 2. - 1., dy = sy.xy * 2. - 1., dz = sz.xy * 2. - 1.;
    vec3 blow = battle.x * (blend.x * vec3(0., dx.y, dx.x) + blend.y * vec3(dy.x, 0., dy.y) + blend.z * vec3(dz.x, dz.y, 0.));
    float cut = smoothstep(.12, .75, hurt.b);

    float broad = cloud(q * 19.), fine = cloud(q * 95.);
    float convex = clamp((bend - .56) * 4.2, 0., 1.), hollow = clamp((.47 - bend) * 5., 0., 1.);
    float closed = 1. - open, mott = mix(broad, .38 * broad + .62 * fine, battle.w);
    // Handled edges and high spots rub bright. Grime and oxide stay where a cloth cannot reach.
    float rub = smoothstep(.34, .74, convex * (.62 + .75 * fine) + .10 * (broad - .5)) * smoothstep(.12, .5, open);
    float dirt = smoothstep(.38, .92, closed * 1.05 + hollow * .55 + mix(.62, .44, battle.w) * (mott - .5) + .35 * (g.a - .5));
    float scratch = max(g.b, .7 * f.b) * smoothstep(.2, .6, broad + .2);

    // No two plates come out of the fire alike, and years of rain and hands left them blotched.
    float kin = fract(plate * 7.31 + .17) - .5, blot = noise3(q * 23. + 3.) * .6 + noise3(q * 57.) * .4, stain = battle.z * smoothstep(.46, .74, .62 * blot + .38 * fine + .16 * (g.a - .5));
    float run = noise3(vec3(q.x * 330., q.y * 26., q.z * 330.)); dirt = clamp(dirt + battle.z * .30 * smoothstep(.62, .85, run) * smoothstep(.95, .45, open + .3 * (blot - .5)), 0., 1.);
    // Oil and smoke have blackened the sheet. Wear takes it back to white metal from the edges inwards.
    float polish = clamp(smoothstep(.30, .72, mott + .30 * (open - .75) + .35 * (g.a - .5)) * .55 + rub, 0., 1.);
    polish = clamp(polish * (1. - .55 * stain) + kin * .7 * battle.w + .55 * hurt.a, 0., 1.);
    polish = max(polish, scratch * (.55 + .45 * open) * (1. - dirt)) * (1. - .85 * dirt);
    vec3 dark = mix(bare.rgb * mix(.34, .60, battle.w), patina.rgb, patina.w * mix(.55, .16, battle.w)); polish = mix(polish, .38 + .36 * polish, .9 * battle.w * (1. - rub));
    vec3 color = mix(dark, bare.rgb * (.92 + .22 * fine), polish);
    color = mix(color, bare.rgb * mix(1.5, 1.75, battle.w), wear.x * rub);
    color = mix(color, color * vec3(.74, .67, .59), stain * (1. - rub)) * (1. + kin * .30 * battle.w);
    color = mix(color, patina.rgb, patina.w * dirt);
    float rough = bare.w + .19 * (1. - polish) + .10 * (fine - .5) + .26 * dirt - .09 * wear.x * rub + .07 * (g.a - .5);
    rough += .16 * stain + kin * .14 * battle.w + .08 * hurt.a;
    float metallic = 1. - .55 * dirt * patina.w;
    // Rust blooms out of the hollows and along rivets and creases.
    float bloom = wear.y * smoothstep(.60, .80, .52 * dirt + .42 * fine + .32 * broad) * (1. - rub);
    // Where plates slide over each other the oil keeps it dark, so that nothing flashes when they part.
    vec3 rust = mix(vec3(.050, .026, .016), vec3(.125, .056, .026), smoothstep(.35, .75, noise3(q * 310.)));
    color = mix(color, rust, bloom); metallic = mix(metallic, 0., bloom); rough = mix(rough, .88, bloom);

    // A cut goes through oil, stain and rust down to white metal.
    color = mix(color, bare.rgb * 2.1, cut * .9); metallic = mix(metallic, 1., cut); rough = mix(rough, bare.w - .04, cut * .8);
    // The road: dried mud on the feet, spatter up to the knees.
    float mud = battle.y * smoothstep(.34, .05, p.y + .30 * (broad - .45)) * smoothstep(.28, .62, .25 + .55 * closed + .45 * broad + .3 * fine + .4 * hollow), spat = battle.y * smoothstep(.72, .50, p.y) * smoothstep(.735, .79, noise3(q * 130.) * .7 + noise3(q * 47.) * .3 + .10 * smoothstep(.5, .1, p.y));
    mud = max(mud, spat) * (1. - .7 * rub); color = mix(color, vec3(.052, .041, .031) * (.75 + .6 * fine), .9 * mud); metallic *= 1. - .95 * mud; rough = mix(rough, .92, mud); bloom = max(bloom, .7 * mud);

    s.baseColor = color; s.alpha = 1.; s.metallic = metallic; s.roughness = clamp(rough, .12, .95);
    s.occlusion = mix(1., open, .92);

    slope = slope * (.42 + .10 * dirt) - planish * (.085 + .045 * battle.x) * (1. - .4 * dirt) + blow * 1.25 * (1. - .6 * mud);
    // Filter the finest pitting on the moving gauntlets and plates. At a
    // distance the unresolved pits broaden the reflection.
    float pits = 1. - smoothstep(.3, 1., max(length(bx), length(by)) * 800.);
    slope += bloom * pits * .5 * vec3(noise3(q * 800.) - .5, noise3(q * 800. + 9.) - .5, noise3(q * 800. + 21.) - .5);
    s.roughness = min(.95, s.roughness + .045 * (1. - pits) * bloom);
    // Carry the slope from the bench to the world. Two screen steps fix the turn between them.
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14);
    float steep = length(lift); lift *= min(1., .9 / max(steep, 1e-6));
    s.normal = normalize(n - lift);
    ashes(s, 1. - i.instance.w, p);
}
