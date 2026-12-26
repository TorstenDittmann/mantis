// A sheet of falling water. The mesh follows the path of the water, and its texture coordinates hold the place across the
// lip and minus the seconds since the water left it. With the clock of the instance, every streak falls with the speed of
// the water that carries it.
//   color  thickness, distance fallen, speed, and the distance to the nearer side of the sheet
//   instance  number of the layer, its share of the water, clock in seconds
void surface(inout Surface s, SurfaceInput i) {
    float thick = i.color.x, fallen = i.color.y, layer = i.instance.x;
    vec3 absorb = emissionNormal.rgb;
    if (thick <= .0005) discard;
    // The water tears into strands and then into drops, sooner where the sheet is thin.
    float torn = clamp(fallen / (.8 + 6. * thick), 0., 2.5) * .4;
    vec2 q = vec2(i.uv.x + layer * 3.71, i.uv.y + i.instance.z + layer * 1.375);
    vec2 bend = (textureLod(grain, vec2(q.x * .11, q.y * .375), 1.).rg - .5) * (.1 + .5 * torn);
    q.x += bend.x;
    vec4 wide = texture(grain, vec2(q.x * .19, q.y * .625)), mid = texture(grain, vec2(q.x * .53 + .37, q.y * 1.5 + bend.y)),
        fine = texture(grain, vec2(q.x * 1.47 - .21, q.y * 3.75));
    float pattern = .46 * wide.b + .34 * mid.b + .2 * fine.b;
    float side = smoothstep(0., .1 + .35 * torn, i.color.w + (mid.b - .5) * .5 * torn);
    float white = smoothstep(1.02 - 1.15 * torn, 1.35 - 1.1 * torn, pattern + .25);
    float lost = layer > .5 ? .26 + .42 * torn : .5 * torn - .16;
    float whole = smoothstep(lost, lost + .2, pattern) * side;
    if (layer > .5) whole *= smoothstep(.08, .5, torn) * .8;

    vec3 along = normalize(vec3(-i.normal.z, 0., i.normal.x) + vec3(1e-5, 0., 0.)), down = cross(along, i.normal);
    vec2 slope = (wide.rg - .5) * .5 + (mid.rg - .5) * .7 + (fine.rg - .5) * .5;
    vec3 n = normalize(i.normal + (along * slope.x + down * slope.y * .35) * (.35 + .9 * torn));
    if (dot(n, i.view) < 0.) n = normalize(n - 2. * dot(n, i.view) * i.view);

    // The clear part lets through what is drawn already. The picture behind it for refraction would lack the lower water.
    vec3 left = exp(-(absorb + finish.w) * thick * 2.5);
    float mirror = .02 + .98 * pow(1. - clamp(dot(n, i.view), 0., 1.), 5.);
    // Water that speeds up over the lip draws out fine bright lines before it tears.
    float line = smoothstep(.56, .8, .6 * mid.b + .4 * fine.b) * smoothstep(.0, .5, fallen) * .3;
    white = clamp(max(white, line) * (finish.y > 1.5 ? finish.y - 2. : finish.y), 0., 1.);
    float clear = clamp(.16 + mirror + (1. - left.g), 0., .9);
    // Strands shade each other, which keeps the white from looking flat.
    float shade = .62 + .5 * smoothstep(.2, .85, pattern);
    s.emissive = vec3(0.);
    s.baseColor = mix(baseFactor.rgb, vec3(.66, .71, .735) * shade, white);
    s.translucency = vec3(.42) * white;
    s.normal = n;
    s.roughness = mix(.08, .7, white);
    s.metallic = 0.;
    s.occlusion = mix(1., clamp(shade, 0., 1.), white);
    s.alpha = whole * mix(clear, .94, white);
}
