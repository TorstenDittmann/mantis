// Heavy cloth, close up. Its color, relief, sheen and dirt come painted from the loom. This adds the weave, the nap and the other side.
//   ells    half its width at the pins and at the hem, its length, how much light shines through
//   lining  rgb of the side toward the body, roughness
// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .3) / .7, 0., 1.) * 1.03, heat = gone * 1.3; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .30, heat, n), rim = exp((holes - n) * 22.) * step(.001, holes), vein = exp(-abs(n - heat * .72) * 70.);
    s.baseColor *= 1. - .93 * black; s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black; s.emissive += vec3(7., 1.15, .07) * (rim + .45 * vein);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = vec2((2. * i.uv.x - 1.) * mix(ells.x, ells.y, pow(max(i.uv.y, 0.), .8)), i.uv.y * ells.z); vec3 n = normalize(s.normal); float dirt = 1. - s.occlusion;
    vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); vec3 wx = dFdx(i.position), wy = dFdy(i.position);
    // Which side this is: the outer one has U and V run around the normal the same way as on the loom.
    bool within = dot(cross(wx, wy), i.view) * (ux.x * uy.y - ux.y * uy.x) < 0.;
    // A twill: ribs of two millimetres that climb at forty-five degrees, and the fuzz over them.
    float grain = length(fwidth(p)), near = 1. - smoothstep(.00035, .0011, grain); float ribs = sin((p.x + p.y) * 2600.), rib = mix(.5, ribs * .5 + .5, near), nap = mix(.5, noise2(p * vec2(700., 240.)), 1. - smoothstep(.0004, .0012, grain)), felt = mix(.5, noise2(p * 150.), 1. - smoothstep(.002, .006, grain));
    vec3 cloth = s.baseColor; float metal = s.metallic, rough = s.roughness;
    // Light finds the veins in a thin lining, as in the wing of a bat: one along each fold, and branches that leave it upward.
    float vein = 1.;
    if (ells.w > 0.) {
        float wide = 2. * mix(ells.x, ells.y, i.uv.y) / 9., away = abs(fract(i.uv.x * 9. + .5) - .5) * wide, wander = noise2(p * 7.) * .11 + noise2(p * 23.) * .025, along = (p.y + away * 1.25 + wander) * 7.5, twig = abs(fract(along) - .5) / 7.5, fork = abs(fract(along * 2.6 + .3) - .5) / 19.5;
        float thick = .0045 * clamp(1.2 - 1.6 * away / wide, .15, 1.);
        vein = (.22 + .78 * smoothstep(.003, .013, away + .006 * (noise2(p * 40.) - .5))) * (.45 + .55 * smoothstep(thick * .5, thick * 1.6, twig)) * (.74 + .26 * smoothstep(thick * .25, thick, fork)) * (.62 + .7 * noise2(p * 3.1 + 2.));
    }
    if (within) { cloth = mix(lining.rgb * vein * (.7 + .5 * noise2(p * vec2(23., 3.))), vec3(.045, .033, .024), dirt * .7); metal = 0.; rough = mix(lining.w, .95, dirt); }
    cloth *= mix(.72 + .56 * rib, 1., clamp(metal * 1.4, 0., 1.) * .5) * (.80 + .40 * nap) * (.86 + .28 * felt);
    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1); vec2 mx = dFdx(p), my = dFdy(p), slope = vec2(cos((p.x + p.y) * 2600.)) * .20 * near + (vec2(noise2(p * 150. + vec2(.3, 0.)), noise2(p * 150. + vec2(0., .3))) - noise2(p * 150.)) * .35 * (1. - smoothstep(.002, .006, grain));
    vec3 lift = (r1 * dot(slope, mx) + r2 * dot(slope, my)) * sign(det) / max(abs(det), 1e-14); lift *= min(1., .6 / max(length(lift), 1e-6)); n = normalize(n - lift);
    // The nap stands off the cloth and catches light along every edge.
    float down = pow(1. - clamp(abs(dot(n, i.view)), 0., 1.), 4.); cloth += (cloth * 1.4 + vec3(.0025)) * down * (1. - metal);
    s.normal = n; s.baseColor = cloth; s.metallic = metal; s.roughness = rough; s.occlusion = 1. - .35 * dirt; s.translucency = lining.rgb * ells.w * vein * (.7 + .6 * felt) * (1. - metal);
    ashes(s, 1. - i.instance.w, vec3(p, 0.));
}
