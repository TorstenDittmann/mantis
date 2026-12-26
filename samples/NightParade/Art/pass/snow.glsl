// Snow that lies deep, and the ground that a hot spring keeps free of it.
// The weather paints everything white that looks up. Here the vertex normal looks sideways, so it leaves these surfaces alone, and the real one comes with the UV: its X and Z.
//   instance w: 1 less how far the night of ice has come, from the end of the street of Yunomori to the pool
//   color  R how far it has melted, G how much feet have pressed it, B a print, A how open the place is
//= HAND vec4(1.9, 2.1, .45, .10) HOLD .20
//+ ../island/white.glsl
#define SHAPE normalize(vec3(i.uv.x, sqrt(max(.0004, 1. - dot(i.uv, i.uv))), i.uv.y))
// Feathers of ice: thin lines that branch off to both sides.
float feather(vec2 p) { vec2 q = p + .35 * noise2(p * 1.7); float a = abs(fract(q.x * 2.3) - .5), b = abs(fract(q.y * 9. + a * 5.) - .5); return smoothstep(.10, .0, a) + smoothstep(.16, .02, b) * smoothstep(.5, .05, a) * .8; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = SHAPE;
    float wide = noise2(p.xz * .55 + p.y * .4), clot = noise2(p.xz * 2.7 + p.y * 2.3 + 5.), melt = i.color.r, pressed = i.color.g;
    // Fresh snow is soft and blue where it is deep, in the two whites that the ground round it has. Where feet go it is grey and glassy.
    vec3 white = mix(whiteOf(p), vec3(.56, .60, .65) * (.85 + .25 * clot), pressed * .8); white *= mix(vec3(1.), vec3(.60, .68, .80), i.color.b);
    // The edge crumbles: grey wet grains first, and black ground in between.
    // It melts in broad tongues, no two alike.
    float tongue = .62 * noise2(p.xz * .72 + 17.) + .28 * noise2(p.xz * 1.65 + 41.) + .10 * clot, edge = melt + .72 * (tongue - .5), bare = smoothstep(.50, .56, edge), slush = smoothstep(.22, .50, edge) * (1. - bare); white = mix(white, vec3(.36, .42, .47), slush * .85);
    // Pebbles and earth that never dry, with water standing between them.
    vec4 stones = texture(picture, p.xz / 1.9); float lies = smoothstep(.46, .60, wide + .25 * (.5 - stones.a)); vec3 earth = stones.rgb * vec3(.40, .37, .35) * (.6 + .6 * wide) * (1. - .55 * lies);
    s.baseColor = mix(white, earth, bare); s.normal = mix(n, vec3(0., 1., 0.), bare * lies); s.roughness = mix(mix(mix(.78, .48, pressed), .22, slush), mix(.34, .05, lies), bare); s.metallic = 0.; s.alpha = 1.; s.puddles = 0.;
    // What was black and wet is white with rime. One still sees each pebble.
    float ice = 1. - i.instance.w; if (ice > .001) {
        float flower = clamp(feather(p.xz * 1.9), 0., 1.), over = smoothstep(0., .012, ice * 1.12 - clamp((-1439. - p.x) / 60., 0., 1.) - .10 * (clot - .5) - .03 * flower) * max(bare, slush);
        s.baseColor = mix(s.baseColor, mix(earth + vec3(.06, .08, .10), vec3(.66, .73, .81), clamp(.35 + .35 * clot + .35 * flower + .3 * (stones.a - .5), 0., 1.)), over); s.roughness = mix(s.roughness, .58 - .22 * flower, over); bare *= 1. - .6 * over;
    }
    s.occlusion *= i.color.a * mix(1., .55 + .45 * stones.a, bare); s.translucency = vec3(.05, .08, .11) * (1. - bare); s.specular = mix(.6, 1., bare);
}
