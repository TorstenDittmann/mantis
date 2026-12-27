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
    // Each pebble has a back of its own, so that a lamp finds one bright edge on it.
    vec2 at = p.xz / 2.3; vec4 stones = texture(picture, at); float lies = smoothstep(.50, .66, wide + .30 * (.5 - stones.a)); vec2 falls = vec2(texture(picture, at + vec2(.012, 0.)).a, texture(picture, at + vec2(0., .012)).a) - stones.a;
    // Slate and brown stones, each in one tone, dark joints, and hollows full of water that has the colour of the sky.
    vec3 earth = mix(vec3(.30, .33, .41), vec3(.44, .34, .26), smoothstep(.40, .62, noise2(p.xz * 3.1 + 9.))) * (.55 + .5 * wide) * smoothstep(.12, .62, stones.a + .10) * 1.15; earth = mix(earth, vec3(.15, .23, .33), .75 * lies);
    s.baseColor = mix(white, earth, bare); s.normal = normalize(mix(n, normalize(vec3(-falls.x, .30, -falls.y) * mix(vec3(1.), vec3(.12, 1., .12), lies)), bare)); s.roughness = mix(mix(mix(.78, .48, pressed), .22, slush), mix(.30, .10, lies), bare); s.metallic = 0.; s.alpha = 1.; s.puddles = 0.; s.snow = 0.;
    // What was black and wet is white with rime. One still sees each pebble.
    float ice = 1. - i.instance.w; if (ice > .001) {
        float flower = clamp(feather(p.xz * 1.9), 0., 1.), over = smoothstep(0., .012, ice * 1.12 - clamp((-1439. - p.x) / 60., 0., 1.) - .10 * (clot - .5) - .03 * flower) * max(bare, slush);
        s.baseColor = mix(s.baseColor, mix(earth + vec3(.06, .08, .10), vec3(.66, .73, .81), clamp(.35 + .35 * clot + .35 * flower + .3 * (stones.a - .5), 0., 1.)), over); s.roughness = mix(s.roughness, .58 - .22 * flower, over); bare *= 1. - .6 * over;
    }
    s.occlusion *= i.color.a * mix(1., .55 + .45 * stones.a, bare); s.translucency = vec3(.05, .08, .11) * (1. - bare); s.specular = mix(.6, 1., bare);
}
