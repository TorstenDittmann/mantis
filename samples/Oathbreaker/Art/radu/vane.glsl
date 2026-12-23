// A feather of forged steel. UV is metres along it and 0 to 1 across it. The vertex color carries the light that reaches the
// point, the sharpness of its edge, its depth in a crevice and a number for the feather, measured by armory.cs.
//   bare  rgb of the clean metal, roughness
//   deep  rgb of the black in the cuts, amount
//   bright  worn edges, temper colours, how bright the metal under the black is
// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .3) / .7, 0., 1.) * 1.03, heat = gone * 1.3; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .30, heat, n), rim = exp((holes - n) * 22.) * step(.001, holes), vein = exp(-abs(n - heat * .72) * 70.);
    s.baseColor *= 1. - .93 * black; s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black; s.emissive += vec3(7., 1.15, .07) * (rim + .45 * vein);
}

void surface(inout Surface s, SurfaceInput i) {
    float open = clamp(i.color.x, 0., 1.), bend = i.color.y, plate = i.color.w * 255.;
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float across = i.uv.y * 2. - 1., half_ = .021, away = abs(across), metre = i.uv.x + .11;
    // The barbs were cut one by one with a graver: they run from the shaft to the edge and lean toward the point.
    float wobble = noise2(vec2(metre * 60., across * 3. + plate)) - .5;
    float t = metre * 330. - away * 5.2 + wobble * .7 + plate * .37, turn = 6.2831853;
    float width = fwidth(t), seen = 1. - smoothstep(.28, .62, width), side = smoothstep(.13, .22, away) * smoothstep(1.02, .93, away);
    float wave = .5 + .5 * cos(t * turn), cut_ = pow(wave, 3.);
    float dcut = -3. * wave * wave * .5 * sin(t * turn) * turn;
    float soft = noise2(vec2(floor(t) * .71 + plate, across * 2.));
    // A groove runs down both sides of the shaft.
    float groove = exp(-pow((away - .17) / .035, 2.));
    vec4 g = texture(grain, vec2(metre, across * half_) * 9. + plate * .131), f = texture(grain, vec2(metre, across * half_).yx * 23. + plate * .077);
    float cloud_ = noise2(vec2(metre * 45., across * 1.7 + plate * 3.1)) * .6 + noise2(vec2(metre * 170., across * 5. + plate)) * .4;
    float convex = clamp((bend - .56) * 4.2, 0., 1.), closed = 1. - open;
    float dirt = clamp(smoothstep(.35, .95, closed + .5 * (cloud_ - .5)), 0., 1.);
    float dark = clamp(max(cut_ * side * mix(.35, 1., seen), groove) * (.75 + .25 * soft), 0., 1.);
    float rub = clamp(max(.55 * smoothstep(.45, .95, convex * (.7 + .6 * cloud_)), smoothstep(.955, 1., away) * .8), 0., 1.) * smoothstep(.1, .5, open);
    float scratch = max(g.b, .6 * f.b);
    // Temper colours: every feather left the fire a little different, from raven blue to violet black.
    vec3 temper = mix(vec3(.72, .86, 1.28), vec3(1.05, .82, 1.12), fract(plate * .618)); temper = mix(vec3(1.), temper, .8 * bright.y * (1. - rub));
    vec3 color = bare.rgb * temper * (.16 + .22 * cloud_ + .12 * soft * side);
    color = mix(color, deep.rgb, deep.w * dark); color = mix(color, bare.rgb * bright.z + .02, bright.x * rub + .16 * scratch * (1. - dirt) * (1. - dark));
    color = mix(color, deep.rgb, .8 * dirt);
    s.baseColor = color; s.alpha = 1.; s.metallic = 1. - .5 * dirt - .35 * dark;
    s.roughness = clamp(bare.w + .10 * cloud_ - .07 + .22 * dirt + .20 * dark + .10 * (1. - seen) * side - .08 * rub, .14, .9);
    s.occlusion = mix(1., open, .92) * (1. - .25 * dark);
    vec2 at = vec2(i.uv.x, i.uv.y * 2. * half_);
    float deepness = .00034 * side * seen; vec2 slope = deepness * dcut * vec2(330., -sign(across) * 5.2 / half_) * -1.;
    slope += .30 * (g.rg * 2. - 1.) + .18 * (f.gr * 2. - 1.);
    vec3 wx = dFdx(i.position), wy = dFdy(i.position); vec2 bx = dFdx(at), by = dFdy(at);
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14);
    lift *= min(1., .9 / max(length(lift), 1e-6)); s.normal = normalize(n - lift);
    ashes(s, 1. - i.instance.w, vec3(metre, across * half_, plate * .37));
}
