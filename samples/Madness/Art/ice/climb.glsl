// Ice in front of the nose of somebody who climbs it. See Ice/IceFace.cs.
//   instance.x  1 for the wall, 0 for holes and chips, which bring a colour of their own
//   marks    R how rotten, G and B two sets of cracks, A bands of white ice, over the whole wall
//   within   broken planes, clouds of air, cups of melting, bubbles, see FloeShape.Inside
//   span.xy  metres of the wall    span.z  metres from the top in which most of the daylight is lost, 0 for a wall in the open
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = i.position; s.metallic = 0.;
    if (i.instance.x < .5) { float dust = textureLod(within, i.uv * 9., 0.).g; s.baseColor = i.color.rgb * (.82 + .3 * dust); s.normal = n; s.roughness = .55; s.alpha = 1.; s.occlusion = 1.; return; }
    vec2 uv = i.uv * span.xy, dx = dFdx(uv), dy = dFdy(uv); vec3 px = dFdx(p), py = dFdy(p), b = cross(py, n), a = cross(n, px); vec3 T = b * dx.x + a * dy.x, B = b * dx.y + a * dy.y; float big = max(max(dot(T, T), dot(B, B)), 1e-14); T *= inversesqrt(big); B *= inversesqrt(big);
    vec4 mark = texture(marks, i.uv), skin = textureGrad(within, uv / 1.1, dx / 1.1, dy / 1.1), tiny = textureGrad(within, uv / .23 + .3, dx / .23, dy / .23), mist = textureGrad(within, uv / 2.9 + .6, dx / 2.9, dy / 2.9);

    // Rotten ice is a crust of white grains. Its edge is ragged.
    float bad = smoothstep(.40, .56, mark.r + (skin.g - .5) * .16 + (tiny.g - .5) * .10), band = clamp(mark.a * (.55 + .8 * mist.g) , 0., 1.) * .85, milky = max(band, bad);

    // The way of the view into the ice. What lies deeper moves less, and the red of the light is gone first.
    float down = max(dot(n, i.view), .16) * 1.31 + .35; vec2 slant = -vec2(dot(i.view, T), dot(i.view, B)) / down; vec3 seen = vec3(0.); float left = 1.;
    // Where air was caught while it froze. Elsewhere the ice is as clear as water.
    float airy = smoothstep(.50, .78, noise2(uv * vec2(1.1, 2.3) + 3.7) * .6 + mist.g * .5), grain = hash21(floor(gl_FragCoord.xy)) - .5;
    for (int k = 0; k < 11; k++) {
        float t = clamp((float(k) + .5 + grain * .6) / 11., 0., 1.), d = .60 * t * t; vec2 q = uv + slant * d; vec3 water = exp(-d * vec3(8., 2.9, 2.0));
        vec4 far = textureLod(marks, (q + vec2(.45, .16) * d) / span.xy, 1. + 3. * t), other = textureLod(marks, (q + vec2(-.30, .42) * d) / span.xy, 1. + 3. * t), cell = textureLod(within, q / (1.1 + .5 * t) + t * .37, 1. + 3. * t);
        // Sheets of cracks that lean into the depth, clouds of air, bubbles that rose while it froze.
        float sheet = (far.g + other.b * .8) * .42, veil = smoothstep(.60, .98, cell.g) * .13 + cell.r * .16 * (1. - .5 * t), bubble = cell.a * .30 * airy * (1. - t); float here = clamp(sheet + veil + bubble + far.a * .09, 0., 1.) * (1. - .45 * t);
        seen += left * here * water * vec3(.62, .73, .78); left *= 1. - here * .8;
    }
    seen += left * vec3(.004, .030, .052);
    vec3 white = mix(vec3(.40, .50, .56), vec3(.68, .72, .75), bad) * (.80 + .3 * tiny.g) * (.9 + .2 * skin.b); vec3 ice = mix(seen, white, milky * mix(.72, .97, bad)); float line = clamp(mark.g + mark.b * .8, 0., 1.); line = smoothstep(.12, .75, line * (.55 + .9 * tiny.g)) * .8 + line * .15;
    ice = mix(ice, vec3(.72, .80, .84), clamp(line + skin.r * .30 + tiny.r * .22 + tiny.a * .35 * airy, 0., .9) * (1. - bad));
    vec2 e = vec2(.006, 0.); vec2 cup = vec2(textureGrad(within, uv / 1.1 + e.xy, dx / 1.1, dy / 1.1).b - textureGrad(within, uv / 1.1 - e.xy, dx / 1.1, dy / 1.1).b, textureGrad(within, uv / 1.1 + e.yx, dx / 1.1, dy / 1.1).b - textureGrad(within, uv / 1.1 - e.yx, dx / 1.1, dy / 1.1).b);
    vec2 grit = vec2(textureGrad(within, uv / .23 + .3 + e.xy * 2., dx / .23, dy / .23).g - textureGrad(within, uv / .23 + .3 - e.xy * 2., dx / .23, dy / .23).g, textureGrad(within, uv / .23 + .3 + e.yx * 2., dx / .23, dy / .23).g - textureGrad(within, uv / .23 + .3 - e.yx * 2., dx / .23, dy / .23).g);
    vec2 slope = cup * .9 + grit * mix(.10, 2.2, bad); s.normal = normalize(n - T * slope.x - B * slope.y);
    s.baseColor = ice; s.roughness = mix(mix(.10, .30, band), .82, bad); s.specular = .5; s.occlusion = 1.; s.alpha = 1.;
    // Light that went in at the top and comes out here.
    s.emissive = (sunshine.rgb * sunward.w * .06 + skylight.rgb * .10) * seen * vec3(.35, .85, 1.) * (1. - milky * .8);
    if (span.z > 0.) { float day = exp(-max(span.y - uv.y, 0.) / span.z); s.baseColor *= mix(vec3(.16, .26, .36), vec3(1.), day); s.occlusion = mix(.35, 1., day); }
}
