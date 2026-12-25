// Snow that lies deep, and the ground that a hot spring keeps free of it.
// The weather paints everything white that looks up. Here the vertex normal looks sideways, so it leaves these surfaces alone, and the real one comes with the UV: its X and Z.
//   instance w: 1 less how far the night of ice has come, from the end of the street of Yunomori to the pool
//   color  R how far it has melted, G how much feet have pressed it, B a print, A how open the place is
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
// The same in all directions, so that nothing is drawn out along a steep bank.
float grain(vec3 p, vec3 n) { vec3 w = n * n; w *= w; w /= w.x + w.y + w.z; return w.x * noise2(p.zy + 3.1) + w.y * noise2(p.xz) + w.z * noise2(p.xy + 8.7); }
vec2 slope(vec2 p) { const float e = .12; float a = noise2(p); return vec2(noise2(p + vec2(e, 0.)) - a, noise2(p + vec2(0., e)) - a) / e; }

// Feathers of ice: thin lines that branch off to both sides.
float feather(vec2 p) { vec2 q = p + .35 * vec2(noise2(p * 1.7), noise2(p * 1.7 + 9.)); float a = abs(fract(q.x * 2.3 + .25 * noise2(q * 3.)) - .5), b = abs(fract(q.y * 9. + a * 5.) - .5); return smoothstep(.10, .0, a) + smoothstep(.16, .02, b) * smoothstep(.5, .05, a) * .8; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()), near = 1. - smoothstep(4., 16., away), close = 1. - smoothstep(1.5, 5., away);
    vec3 n = normalize(vec3(i.uv.x, sqrt(max(.0004, 1. - dot(i.uv, i.uv))), i.uv.y));
    float wide = cloud(p.xz * .6 + p.y * .4), fine = cloud(p.xz * 7. + p.y * 5.), melt = i.color.r, pressed = i.color.g;

    // Fresh snow is soft and blue where it is deep. Where feet go it is grey and glassy.
    vec3 white = mix(vec3(.74, .80, .89), vec3(.89, .905, .93), clamp(.25 + .9 * wide, 0., 1.)); white = mix(white, vec3(.56, .60, .65) * (.8 + .35 * fine), pressed * .8);
    vec2 bump = slope(p.xz * 5.) * .035 + slope(p.xz * 19.) * (.05 + .10 * pressed) * near + slope(p.xz * 74.) * .10 * close; vec3 soft = normalize(n - vec3(bump.x, 0., bump.y) * n.y * n.y);
    float rough = mix(.78, .48, pressed);
    // Single crystals turn a face to the light.
    vec2 cell = floor(p.xz * 160.); float pick = hash21(cell); if (pick > .982) { vec2 tip = vec2(hash21(cell + 3.7), hash21(cell + 9.1)) - .5; soft = normalize(soft + vec3(tip.x, 0., tip.y) * 1.3 * near); rough = mix(rough, .16, near); }
    white = mix(white, white * vec3(.60, .68, .80), i.color.b);

    // The edge crumbles: grey wet grains first, and black ground in between.
    float edge = melt + .34 * (grain(p * 2.9, n) - .5) + .13 * (grain(p * 9.7, n) - .5) + .07 * (grain(p * 37., n) - .5) * near, bare = smoothstep(.50, .58, edge), slush = smoothstep(.20, .50, edge) * (1. - bare);
    white = mix(white, vec3(.36, .42, .47), slush * .85); rough = mix(rough, .22, slush);

    // Pebbles and earth that never dry, with water standing between them.
    vec4 a = texture(picture, p.xz / 1.9), b = texture(picture, p.zx / 1.27 + .37); vec4 stones = mix(a, b, smoothstep(.35, .65, noise2(p.xz * .9 + 4.)));
    float lies = smoothstep(.50, .66, cloud(p.xz * 1.1 + 21.) + .25 * (1. - stones.a) - .06); vec3 earth = stones.rgb * vec3(.40, .37, .35) * (.55 + .7 * wide);
    float e = dFdx(stones.a), f = dFdy(stones.a); vec3 px = dFdx(p), py = dFdy(p); vec3 rise = (px * e / max(dot(px, px), 1e-7) + py * f / max(dot(py, py), 1e-7)) * .010 * near;
    vec3 stone = normalize(n - vec3(rise.x, 0., rise.z)); earth *= 1. - .55 * lies; float gloss = mix(.34, .05, lies); stone = normalize(mix(stone, vec3(0., 1., 0.), lies));

    s.baseColor = mix(white, earth, bare); s.normal = normalize(mix(soft, stone, bare)); s.roughness = mix(rough, gloss, bare); s.metallic = 0.; s.alpha = 1.; s.puddles = 0.;
    // What was black and wet is white with rime. One still sees each pebble.
    float ice = 1. - i.instance.w; if (ice > .001) {
        float come = ice * 1.12 - clamp((-1439. - p.x) / 60., 0., 1.) - .10 * (cloud(p.xz * 1.6) - .5) - .035 * feather(p.xz * 1.3), over = smoothstep(0., .012, come) * max(bare, slush), flower = clamp(feather(p.xz * 1.9) * .6 + feather(p.zx * 3.1 + 4.) * .5, 0., 1.);
        float thick = clamp(.35 + .45 * cloud(p.xz * 2.7) + .35 * flower * near + .30 * (stones.a - .5) + .25 * (noise2(p.xz * 47.) - .5) * near, 0., 1.);
        s.baseColor = mix(s.baseColor, mix(earth + vec3(.06, .08, .10), vec3(.66, .73, .81), thick), over); s.roughness = mix(s.roughness, .58 - .22 * flower, over); s.normal = normalize(mix(s.normal, normalize(mix(stone, soft, .5)), over)); bare *= 1. - .6 * over;
    }
    s.occlusion *= i.color.a * mix(1., .55 + .45 * stones.a, bare); s.translucency = vec3(.10, .15, .20) * (1. - bare); s.specular = mix(.6, 1., bare);
}
