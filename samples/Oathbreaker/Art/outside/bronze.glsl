// Bell bronze: cast brown metal, bright where the clapper and many hands have rubbed it, green where water ran over it.
// Everything is laid on around the bell and not in the world, because it swings.
//   vertex color    x light that reaches the point, y sharpness of the edge (.5 is flat), z how far verdigris has eaten it
//   instance color  y scales the light
//   uv       once around, and from the lip up to the crown, 10 more on the inside
//   bare     rgb of the clean metal, roughness
//   green    rgb of the verdigris, how much of it there is
//   girdle   height where the writing begins and ends, how high the letters stand in metres, 1 for the bell that fell: it is cracked, and scratched
//   legend   slopes from texel to texel in RG, raised letters in B, scratches in A
float crackAt(vec2 u) {
    float line = .137 + .010 * (noise2(vec2(u.y * 9., 3.)) - .5) + .005 * (noise2(vec2(u.y * 37., 8.)) - .5);
    return girdle.w * smoothstep(.0030 * (1. - u.y / .60) + .0004, .0, abs(u.x - line)) * step(u.y, .60);
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float open = clamp(i.color.x * i.instance.y, 0., 1.), edge = i.color.y, outside = step(i.uv.y, 5.), away = distance(p, cameraPosition());
    vec2 u = i.uv - vec2(0., 10. * (1. - outside)); float turn = u.x * 6.2831853; vec2 c = vec2(cos(turn), sin(turn));
    // Two circles of noise in place of a seam.
    float cloud = noise2(c * 1.7 + u.y * vec2(3.1, -2.3) + 5.) * .6 + noise2(c * 4.6 + u.y * vec2(-7.9, 8.7) + 11.) * .4;
    float grit = noise2(c * 19. + u.y * vec2(41., -37.)) * .55 + noise2(c * 47. + u.y * vec2(-97., 89.) + 3.) * .45;
    float runs = noise2(c * 11. + u.y * vec2(.9, -.7) + 2.) * .6 + noise2(c * 29. + u.y * vec2(2.1, 1.7) + 7.) * .4;
    vec4 cut = vec4(.5, .5, 0., 0.); float inBand = step(girdle.x, u.y) * step(u.y, girdle.y) * outside; vec2 at = vec2(u.x, (girdle.y - u.y) / (girdle.y - girdle.x));
    vec2 ax = vec2(dFdx(u.x), -dFdx(u.y) / (girdle.y - girdle.x)), ay = vec2(dFdy(u.x), -dFdy(u.y) / (girdle.y - girdle.x));
    if (inBand > 0.) cut = textureGrad(legend, at, ax, ay); cut.a *= girdle.w;
    float crack = crackAt(u) * smoothstep(20., 8., away);

    // Relief: the letters, the skin of the mould and the pits that verdigris has eaten.
    float worn = clamp((edge - .55) * 3., 0., 1.) + .6 * cut.b, eaten = green.w * i.color.z;
    float wet = smoothstep(.40, .66, .62 * runs + .38 * cloud + .22 * (eaten - .5) - .10 * worn);
    float crust = clamp(wet * (.55 + .75 * smoothstep(.35, .7, grit)), 0., 1.) * mix(.45, 1., outside);
    vec3 color = mix(bare.rgb * vec3(.40, .34, .28), bare.rgb * .85, clamp(.30 + .55 * cloud + .25 * (grit - .5), 0., 1.));
    // Hands and the clapper keep the lip and the letters bright.
    float rub = clamp(worn * (.55 + .6 * cloud) + .55 * smoothstep(.10, .02, u.y) * (1. - outside * .4), 0., 1.) * (1. - .7 * crust);
    color = mix(color, bare.rgb * 1.55, .75 * rub);
    vec3 rind = green.rgb * mix(vec3(.55, .62, .60), vec3(1.25, 1.18, 1.10), smoothstep(.3, .75, grit)); color = mix(color, rind, .92 * crust * (1. - .6 * cut.b));
    // Soot stays between the letters. The scratches are younger than the green.
    float field = inBand * smoothstep(.565, .60, (u.y - girdle.x) / (girdle.y - girdle.x)); color *= mix(1., .42, field * (1. - cut.b)); color = mix(color, bare.rgb * 1.5, .55 * cut.b * (.5 + .7 * cloud)); color = mix(color, bare.rgb * 2.1, cut.a); crust *= 1. - max(cut.a, .6 * cut.b);
    float grime = clamp((1. - open) * .8 + .5 * smoothstep(.55, .40, edge), 0., .9); color *= mix(vec3(1.), vec3(.30, .28, .26), grime);
    color = mix(color, vec3(.006, .005, .004), crack);
    float metal = clamp(.92 - .92 * crust - .5 * grime - crack, 0., 1.);

    vec3 wx = dFdx(p), wy = dFdy(p); vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1); vec2 slope = (cut.rg - .5) * vec2(2304., -192.) * girdle.z * inBand;
    float near = smoothstep(9., 3., away), h = .0011 * grit - .0008 * crust * grit, hx = dFdx(h), hy = dFdy(h);
    vec3 lift = (r1 * (dot(slope, ax) + near * hx) + r2 * (dot(slope, ay) + near * hy)) * sign(det) / max(abs(det), 1e-12);
    lift *= min(1., 1.1 / max(length(lift), 1e-6));
    s.baseColor = color; s.alpha = 1.; s.metallic = metal; s.roughness = clamp(mix(bare.w + .16 * (grit - .5) - .10 * rub, .93, crust) + .3 * grime, .16, 1.); s.normal = normalize(n - lift); s.occlusion = open * (1. - .8 * crack);
}
