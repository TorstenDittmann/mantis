// Living rock. The tile "cliff" is laid on from the sides at two sizes and "ashlar" gives the grain up close.
//   vertex color  x light that reaches the point, y sharpness of the edge (.5 is flat), z unused, w how open it lies to the sky
//   tone   rgb of the rock, roughness
//   other  rgb of the beds between, how strongly they show
//   coat   snow, moss, ice, dirt
//   span   metres that the large tile covers, metres that the small one covers, strength of the relief
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 slope = n;
    // Rock breaks in flat faces. Lean the smooth normal toward the true one, so that every ridge stays sharp.
    vec3 flat_ = cross(dFdx(p), dFdy(p)); float size = dot(flat_, flat_); if (size > 1e-18) { flat_ /= sqrt(size); if (dot(flat_, i.view) < 0.) flat_ = -flat_; n = normalize(mix(n, flat_, .34)); }
    float open = clamp(i.color.x * i.instance.y, 0., 1.), edge = i.color.y, sky = i.color.w * i.instance.w, wet = 1. - i.instance.z;
    float away = distance(p, cameraPosition()), close = smoothstep(26., 9., away);
    vec3 w = abs(n); w = w * w * w; w /= w.x + w.y + w.z; w = max(w - .10, 0.); w /= w.x + w.y + w.z;
    // Bend the space a little, so that no line of the tile runs straight for long.
    vec3 bent = p + 1.1 * vec3(noise2(p.yz * .13), noise2(p.zx * .13 + 4.) * .5, noise2(p.xy * .13 + 9.));
    vec3 q = bent / span.x, r = bent.zyx / span.y + 3.7, e = p / .85; vec3 qx = dFdx(q), qy = dFdy(q), rx = dFdx(r), ry = dFdy(r), ex = dFdx(e), ey = dFdy(e);
    vec4 big = vec4(0.), mid = vec4(0.), fine = vec4(0.); vec3 sb = vec3(0.), sm = vec3(0.), sf = vec3(0.);
    if (w.x > 0.) { vec4 g = textureGrad(cliff, q.zy, qx.zy, qy.zy), h = textureGrad(cliff, r.xy, rx.xy, ry.xy), f = textureGrad(ashlar, e.zy, ex.zy, ey.zy);
        big += w.x * g; mid += w.x * h; fine += w.x * f; sb += w.x * vec3(0., g.yx * 2. - 1.); sm += w.x * vec3(0., h.yx * 2. - 1.); sf += w.x * vec3(0., f.yx * 2. - 1.); }
    if (w.y > 0.) { vec4 g = textureGrad(cliff, q.xz, qx.xz, qy.xz), h = textureGrad(cliff, r.zx, rx.zx, ry.zx), f = textureGrad(ashlar, e.xz, ex.xz, ey.xz);
        big += w.y * g; mid += w.y * h; fine += w.y * f; sb += w.y * vec3(g.x * 2. - 1., 0., g.y * 2. - 1.); sm += w.y * vec3(h.x * 2. - 1., 0., h.y * 2. - 1.); sf += w.y * vec3(f.x * 2. - 1., 0., f.y * 2. - 1.); }
    if (w.z > 0.) { vec4 g = textureGrad(cliff, q.xy, qx.xy, qy.xy), h = textureGrad(cliff, r.zy, rx.zy, ry.zy), f = textureGrad(ashlar, e.xy, ex.xy, ey.xy);
        big += w.z * g; mid += w.z * h; fine += w.z * f; sb += w.z * vec3(g.xy * 2. - 1., 0.); sm += w.z * vec3(h.xy * 2. - 1., 0.); sf += w.z * vec3(f.xy * 2. - 1., 0.); }
    vec3 m = normalize(n - span.z * (1.05 * sb + .95 * sm + .50 * close * sf));
    float high = clamp(.5 * big.b + .35 * mid.b + .15 * mix(.5, fine.b, close), 0., 1.), tint = mix(mid.a, big.a, .6);

    float bed = noise2(vec2(p.y * .62 + 1.3 * noise2(p.xz * .07), p.x * .021 + p.z * .017)) * .65 + noise2(vec2(p.y * 2.3 + big.a, 3.)) * .35;
    vec3 color = mix(tone.rgb, other.rgb, clamp(other.w * smoothstep(.35, .72, bed + .4 * (tint - .5)), 0., 1.));
    color *= (.50 + .55 * tint + .35 * mix(.5, fine.a, close)) * (.62 + .62 * high);
    float worn = clamp((edge - .56) * 3., 0., 1.); color *= 1. + .5 * worn * high;
    float rough = tone.w;
    float dirt = coat.w * clamp((1. - open) * .8 + .8 * smoothstep(.46, .2, high), 0., .9); color *= mix(vec3(1.), vec3(.32, .30, .30), dirt);
    // Melt water has blackened the hollows and frozen there.
    vec2 wall = vec2(p.x + p.z * 1.13, p.y); float upright = 1. - abs(n.y);
    float tongue = smoothstep(.50, .74, noise2(vec2(wall.x * .83, wall.y * .055)) * .6 + noise2(vec2(wall.x * 3.1, wall.y * .17 + 7.)) * .4 + .22 * (.5 - high));
    float run = clamp(upright * tongue + wet, 0., 1.); color *= mix(1., .45, run); rough = mix(rough, .52, run);
    float ice = .75 * coat.z * upright * smoothstep(.66, .84, noise2(vec2(wall.x * .47 + 5., wall.y * .045)) * .7 + .4 * tongue - .1 * high);
    color = mix(color, vec3(.17, .24, .30), .75 * ice); rough = mix(rough, .30, ice); m = normalize(mix(m, n - .25 * sb, .7 * ice));
    float moss = coat.y * smoothstep(.62, .95, .5 * (1. - high) + .5 * tint + .3 * m.y); color = mix(color, vec3(.026, .036, .014) * (.5 + high), moss);

    // Snow holds on every shelf. It fills the hollows first and leaves the brows bare.
    // It lies on the smooth slope and not on the single faces, or every face would be a tile. The wind has frayed its edge.
    vec3 lie = normalize(slope - .34 * sb - .20 * sm); vec2 blown = p.xz + .8 * vec2(noise2(p.xz * .7 + p.y * .5), noise2(p.zx * .7 + 5.));
    float facing = lie.y * .8 + n.y * .2, drift = .40 * (noise2(blown * .37 + p.y * .23) - .5) + .26 * (noise2(blown * 1.3 + p.y) - .5) + .34 * (.5 - high) + close * (.16 * (noise2(blown * 6.1) - .5) + .12 * (.5 - fine.b));
    float snow = sky * coat.x * smoothstep(.42, .60, facing + drift);
    float dust = sky * coat.x * .55 * smoothstep(.12, .5, m.y + .5 * (tint - .5)) * smoothstep(.62, .35, high);
    float white = clamp(max(snow, dust), 0., 1.);
    color = mix(color, vec3(.72, .77, .84), white); rough = mix(rough, .82, white);
    m = normalize(mix(m, mix(n, slope, .75) - .16 * sb - .05 * sf * close, .85 * snow));

    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = clamp(rough, .14, 1.); s.normal = m;
    s.occlusion = open * mix(.45 + .85 * high, 1., .8 * snow);
}
