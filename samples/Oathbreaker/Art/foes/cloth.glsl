// Linen, sackcloth, wool and rope. The vertex color carries metres across and along the weave, the height on the unposed
// body, and in its last number four times the part's number plus how sharp the fold is. UV holds the light that reaches
// the point and how much blood was painted there.
//   thread  rgb of the yarn, roughness
//   dirt    rgb of the dirt, amount
//   blood   rgb of dried blood, amount
//   span    tiles of 32 threads per metre, depth of the weave, fuzz, how much the yarn varies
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
    float holes = clamp((gone - .3) / .7, 0., 1.) * 1.03, heat = gone * 1.3; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .30, heat, n), rim = exp((holes - n) * 22.) * step(.001, holes), vein = exp(-abs(n - heat * .72) * 70.);
    s.baseColor *= 1. - .93 * black; s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black; s.emissive += vec3(7., 1.15, .07) * (rim + .45 * vein);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 m = i.color.xy; float high = i.color.z, part = floor(i.color.w / 4. + .001), bend = i.color.w - part * 4.;
    float open = clamp(i.uv.x, 0., 1.), paint = clamp(i.uv.y, 0., 1.);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position); vec2 mx = dFdx(m), my = dFdy(m);
    vec3 q = vec3(m, part * 3.7);
    vec4 w = texture(weave, m * span.x + part * vec2(.37, .73)), g = texture(weave, m * 2.3 + part * vec2(.17, .43));
    float broad = cloud(q * 7.), fine = cloud(q * 60.);
    float ridge = clamp((bend - .53) * 5., 0., 1.), fold = clamp((.48 - bend) * 5., 0., 1.);

    vec3 color = thread.rgb * (.72 + .50 * w.b) * (1. - span.w * .5 + span.w * .5 * (noise3(vec3(m.x * 210., m.y * 6., part)) + noise3(vec3(m.x * 6., m.y * 210., part + 9.)))) * (.82 + .36 * broad);
    // Dirt climbs from the hem, sits in the folds and rubs off the ridges.
    float foul = clamp(.95 * (1. - open) + .5 * fold - .35 * ridge + .75 * (g.a - .5) + .85 * smoothstep(.75, .05, high) + .30 * (broad - .5), 0., 1.);
    color = mix(color, dirt.rgb * (.7 + .6 * fine), dirt.a * smoothstep(.12, .95, foul));
    color *= mix(1., .55, (1. - w.b) * .6);
    float stain = smoothstep(.36, .62, paint * .95 + .42 * (broad - .5) + .20 * (g.a - .5)), rim = stain * (1. - smoothstep(.6, 1., stain));
    color = mix(color, blood.rgb * (.6 + .8 * fine), blood.a * stain); color = mix(color, blood.rgb * .4, .5 * rim);
    float rough = thread.w - .18 * stain * blood.a;
    // Loose fibre catches the light at the edge of the form.
    float edge = pow(1. - clamp(dot(n, i.view), 0., 1.), 3.); color += thread.rgb * edge * span.z * open * (1. - .7 * stain);
    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = clamp(rough, .3, 1.); s.occlusion = mix(1., open, .95); s.translucency = vec3(.16, .13, .09) * (1. - stain);

    vec2 slope = ((w.xy * 2. - 1.) * 1.3 + .5 * vec2(noise3(q * 260.) - .5, noise3(q * 260. + 9.) - .5)) * .42 * span.y;
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, mx) + r2 * dot(slope, my)) * sign(det) / max(abs(det), 1e-14);
    float steep = length(lift); lift *= min(1., .8 / max(steep, 1e-6)); s.normal = normalize(n - lift);
    ashes(s, 1. - i.instance.w, vec3(m, part * 3.7));
}
