// The face of the barrier: old ice that broke off in planes. WallShape.cs gives the slabs, this gives what is smaller than half a metre and the colours.
//   color.r  snow that stays on ledges and lies on the rim    color.g  how old and clear the ice is    color.a  how much of the sky a place sees
//   color.b  how much of the light is lost on its way down into a crack, 0 for none
//   pictures are laid on in metres of the world
//   grain   a height in A, cups that the wind has cut         within   broken planes, clouds of air, cups, bubbles, see FloeShape.Inside
//   instance.x  0 for a piece that moves, which has pictures of its own coordinates, 1 for the wall    instance.y  how much snow lies on such a piece
//   glow.x  strength of the light from within
#define CALMED(t, p, dx, dy) (textureGrad(t, p, dx, dy) * .6 + textureGrad(t, (p).yx * .37 + .31, (dx).yx * .37, (dy).yx * .37) * .4)

void surface(inout Surface s, SurfaceInput i) {
    // Pictures are laid on from the side that a face looks to, so nothing is drawn out where a slab turns away.
    vec3 p = i.position, n = normalize(i.normal), px = dFdx(p), py = dFdy(p); float away = distance(p, cameraPosition()), near = 1. - smoothstep(12., 55., away), mid = 1. - smoothstep(90., 420., away);
    vec3 m = abs(n) * vec3(1., .9, 1.) + (noise2(p.xy * .9 + p.z) - .5) * .12 * vec3(1., 0., -1.); vec3 T, B; vec2 uv, dx, dy;
    if (m.y > max(m.x, m.z)) { uv = p.xz; dx = px.xz; dy = py.xz; T = vec3(1., 0., 0.); B = vec3(0., 0., 1.); } else if (m.x > m.z) { uv = p.zy + 31.; dx = px.zy; dy = py.zy; T = vec3(0., 0., 1.); B = vec3(0., 1., 0.); } else { uv = p.xy; dx = px.xy; dy = py.xy; T = vec3(1., 0., 0.); B = vec3(0., 1., 0.); }

    // A piece that falls takes its pictures along.
    if (i.instance.x < .5) { uv = i.uv; dx = dFdx(uv); dy = dFdy(uv); vec3 b = cross(py, n), a = cross(n, px); T = normalize(b * dx.x + a * dy.x + 1e-6); B = normalize(b * dx.y + a * dy.y + 1e-6); p = vec3(uv, 0.); }

    // Three sizes of broken skin. A plane that leans has its own picture, so the size of the pieces changes from slab to slab.
    vec2 bent = uv + vec2(noise2(uv * .11), noise2(uv * .13 + 7.)) * 3.;
    vec4 large = CALMED(within, bent / 23., dx / 23., dy / 23.), some = CALMED(within, bent / 7.3, dx / 7.3, dy / 7.3), tiny = CALMED(within, uv / 1.9, dx / 1.9, dy / 1.9); float cup = CALMED(grain, uv / 3.1, dx / 3.1, dy / 3.1).a;
    vec2 e = vec2(.012, 0.); vec2 slope = vec2(textureGrad(within, bent / 7.3 + e.xy, dx / 7.3, dy / 7.3).b - textureGrad(within, bent / 7.3 - e.xy, dx / 7.3, dy / 7.3).b, textureGrad(within, bent / 7.3 + e.yx, dx / 7.3, dy / 7.3).b - textureGrad(within, bent / 7.3 - e.yx, dx / 7.3, dy / 7.3).b) * mid * .5 * smoothstep(.25, .75, noise2(p.xy * .13 + p.z * .11));
    slope += 1.3 * near * smoothstep(.2, .8, noise2(p.zy * .31 + p.x * .23)) * vec2(textureGrad(grain, uv / 2.5 + e.xy * .4, dx / 2.5, dy / 2.5).a - textureGrad(grain, uv / 2.5 - e.xy * .4, dx / 2.5, dy / 2.5).a, textureGrad(grain, uv / 2.5 + e.yx * .4, dx / 2.5, dy / 2.5).a - textureGrad(grain, uv / 2.5 - e.yx * .4, dx / 2.5, dy / 2.5).a);

    // Years: soft grey lines, close together near the top. Between them the ice is one mass.
    vec2 on = vec2(p.x + p.z, p.y); float bend = p.y + 2.2 * noise2(on * vec2(.017, .03)) + .3 * noise2(on * vec2(.19, .4)), high = smoothstep(18., 52., p.y), year = noise2(vec2(bend * 1.25, on.x * .011)) * .6 + noise2(vec2(bend * 4.1, on.x * .04)) * .4, line = smoothstep(.56, .74, year) * mix(.25, 1., high);

    float old = clamp(i.color.g + (some.g - .5) * .30 + (large.g - .5) * .34 + line * .10, 0., 1.), broken = clamp(some.r * .55 + large.r * .5 + tiny.r * .5 * near, 0., 1.);
    vec3 ice = mix(vec3(.44, .49, .535), vec3(.37, .485, .56), smoothstep(.10, .45, old)); ice = mix(ice, vec3(.19, .335, .47), smoothstep(.42, .78, old)); ice = mix(ice, vec3(.07, .18, .30), smoothstep(.75, 1., old));
    ice = mix(ice, vec3(.64, .71, .75), broken * .55 * smoothstep(.15, .6, old)); ice *= 1. - .16 * line - .16 * broken * (1. - smoothstep(.2, .6, old)); ice *= .93 + .12 * mix(.5, cup, near);

    float up = smoothstep(.30, .62, n.y + (some.g - .5) * .3 + (cup - .5) * .25 * near), snow = clamp(smoothstep(.45, .75, i.color.r + (some.b - .5) * .3) + up * smoothstep(.05, .4, i.color.r + .15), 0., 1.);
    // On a piece that has come to rest the snow lies on whatever looks up, thick on the flat and in streaks where it leans.
    if (i.instance.x < .5 && i.instance.y > 0.) snow = max(snow, i.instance.y * smoothstep(.34, .62, n.y + (some.g - .5) * .34 + (large.g - .5) * .22 + (cup - .5) * .2 * near));
    vec3 white = vec3(.76, .785, .82) * mix(1., .92 + .16 * texture(crust, uv * .8).b, near);
    // Snow that nobody walks on, out of the wind: grains, and a crust that sank here and there.
    if (i.color.b > 0. && i.color.b < .5) { vec2 g = vec2(.004, 0.); vec2 soft = vec2(texture(crust, uv * .8 + g.xy).b - texture(crust, uv * .8 - g.xy).b, texture(crust, uv * .8 + g.yx).b - texture(crust, uv * .8 - g.yx).b); slope = mix(slope, slope * .8 + soft * 3.2 * near, snow); white *= .86 + .24 * texture(crust, uv * 2.7).b; }
    s.baseColor = mix(ice, white, snow); s.normal = normalize(n - (T * slope.x + B * slope.y) * mix(2.6, i.color.b > 0. ? 1.2 : .5, snow)); s.roughness = mix(mix(.62, .24, smoothstep(.3, .8, old)), .9, snow); s.specular = .5; s.metallic = 0.; s.alpha = 1.;
    // The sea throws a wet edge and spray at the foot, which freeze.
    float wet = smoothstep(1.6, .2, p.y + (some.g - .5) * 1.2); s.roughness = mix(s.roughness, .16, wet * (1. - snow)); s.baseColor *= mix(1., .72, wet);
    s.occlusion = i.color.a * (1. - .35 * some.r * mid);
    // Deep in a cleft or a cave the light comes through the ice itself, and only the blue of it arrives.
    float lost = 1. - i.color.a; s.emissive = (sunshine.rgb * sunward.w * .05 + skylight.rgb * .30) * vec3(.03, .20, .34) * glow.x * lost * smoothstep(.3, .8, old);
    float day = (1. - i.color.b) * (1. - i.color.b); s.emissive *= day; s.baseColor *= day; s.specular *= day; s.occlusion *= day;
    // Snow down there is lit by the walls more than by the strip of sky, so it stays pale.
    if (i.color.b > 0.) { float lies = dot(s.normal, normalize(vec3(.35, 1., .25))) * .5 + .5; s.emissive += (sunshine.rgb * sunward.w * .045) * vec3(.68, .84, 1.) * white * snow * day * i.color.a * i.color.a * lies * lies * mix(1., .55 + .9 * cup, near); }
}
