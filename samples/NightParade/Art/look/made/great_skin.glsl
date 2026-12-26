// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of the giant beasts: face, lips, mouth, eyes, horn. Vertex color: x how red, y how open to the light, z what it is, w how much hair grows over it.
//   instance: y how much the eyes glow, z how wet it is; data: a cut in the world, see cut.glsl
// How much a place is gash (x) and blood that ran down (y), for a cut in the world.
vec2 cutAt(vec3 at, vec4 cut, float dice) {
    if (cut.w <= 0.) return vec2(0.);
    float wide = fract(cut.w), run = floor(cut.w) / 40.; vec3 d = at - cut.xyz; float lean = fract(wide * 977.);
    // The gash is long in one direction and narrow in the others.
    vec3 line = normalize(vec3(cos(lean * 6.28), .55, sin(lean * 6.28))); float l = dot(d, line); vec3 off = d - line * l; float gash = length(vec3(off.xz, off.y * 1.2)) / (wide * .42) + abs(l) / (wide * 1.5);
    float rough = soften(at.xz * 90. + at.y * 40.); float x = 1. - smoothstep(.75, 1.25, gash + .5 * (rough - .5));
    // Streams of their own length below it, thinner the further they get.
    float side = length(d.xz), down = -d.y, stream = soften(vec2(atan(d.z, d.x) * 5. + lean * 9., 3.)) * .6 + soften(at.xz * 45. + 7.) * .4, far = wide * (1. + run * 7. * stream * stream * 1.8);
    float y = smoothstep(-wide * .8, 0., down) * (1. - smoothstep(far * .7, far, down)) * (1. - smoothstep(wide * .75, wide * 1.5, side + .35 * wide * down / max(far, .001))) * smoothstep(.22, .42, stream + .25 * (dice - .5));
    float soaked = 1. - smoothstep(.9, 1.7, gash + .7 * (rough - .5)); return vec2(x, max(y, soaked * .8));
}

float creases(vec2 p) {
    float a = soften(p * vec2(1., 2.4)), b = soften(p.yx * vec2(1.6, 2.9) + 7.3);
    return .55 * abs(a - .5) + .45 * abs(b - .5);
}
// Clouds of several sizes, each turned, so that no grid shows.
float cloudy(vec2 p) { mat2 r = mat2(.8, .6, -.6, .8); return .5 * soften(p) + .3 * soften(r * p * 2.03 + 3.1) + .2 * soften(r * r * p * 4.1 + 7.7); }
// The small fields that lines divide skin into. 0 on a line.
float fields(vec2 p) {
    vec2 cell = floor(p), f = fract(p); float a = 9., b = 9.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)); vec2 h = fract(sin(vec2(dot(cell + o, vec2(127.1, 311.7)), dot(cell + o, vec2(269.5, 183.3)))) * 43758.5453); float d = length(o + .1 + .8 * h - f); if (d < a) { b = a; a = d; } else b = min(b, d); }
    return smoothstep(-.1, .42, b - a);
}
// How near a point is to a scar from a to b.
float scar(vec2 p, vec2 a, vec2 b, float wide) { vec2 w = b - a, o = p - a; float t = clamp(dot(o, w) / dot(w, w), 0., 1.); return 1. - smoothstep(0., wide, length(o - w * t + .0022 * sin(t * 17. + a.x * 90.)) / (.35 + 1.3 * t * (1. - t) * 2.)); }
float scars(vec2 uv) { return max(max(scar(uv, vec2(-.050, .112), vec2(-.104, -.050), .0050), scar(uv, vec2(.020, .020), vec2(-.030, -.012), .0040)), max(scar(uv, vec2(.092, -.062), vec2(.150, -.020), .0045), scar(uv, vec2(.100, -.078), vec2(.152, -.044), .0038))); }
// Breast bone, and the loose skin over it.
float breast(vec2 p) { float x = p.x / 260. + .16, bow = p.y * .11 + 30. * x * x + 1.6 * soften(p * .045); return -.0050 * exp(-x * x * 900.) - .0036 * pow(.5 + .5 * sin(bow * 3.1), 4.) * soften(p * .06 + 4.) - .0018 * pow(.5 + .5 * sin(bow * 9.7 + 2. * soften(p * .1)), 3.); }
// The fine relief of each kind, in metres.
float relief(float kind, vec2 p) {
    if (kind > 5.5) return 0.; if (kind > 4.5) return .0006 * soften(p * 3.);
    if (kind > 3.5) return .0007 * soften(p * .7) + .0003 * soften(p * 2.1);
    if (kind > .5) return 0.; float big = p.y > 300. ? breast(p) : -.0022 * scars(p / 260.); return big + .0010 * creases(p * .22) + .0006 * creases(p * .8) + .00020 * fields(p * vec2(1.9, 2.7) + 1.6 * soften(p * .5)) + .00016 * soften(p * 3.1);
}
void detailed(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5); vec2 p = i.uv * 260.; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 c; s.metallic = 0.; float rough = .55, open = clamp(i.color.y, 0., 1.); s.scatter = vec3(.42, .16, .10);
    if (kind > 7.5) {
        // Black lacquer with a wave of gold, worn off at the edge
        float wave = i.color.w - .42 - .16 * sin(i.color.x * 22.) * (1. - i.color.w), gold = (1. - smoothstep(.02, .05, abs(wave))) * step(.0, i.color.w - .05) * smoothstep(.30, .42, soften(p * .9)); float worn = smoothstep(.62, .75, soften(p * .7 + 4.));
        c = mix(vec3(.012, .009, .008), vec3(.10, .035, .018), worn * .7); c = mix(c, vec3(.62, .40, .12), gold); s.metallic = gold; rough = mix(.16, .30, gold + worn); s.scatter = vec3(0.); open = 1.;
    } else if (kind > 6.5) {
        // A maple leaf, dry at its tips, with a vein in each lobe
        vec3 a1 = mix(vec3(.42, .045, .012), vec3(.50, .16, .020), smoothstep(.45, .75, i.color.x)); c = mix(a1, vec3(.13, .060, .025), smoothstep(.45, 1., i.color.w + .5 * soften(p * .8) - .25)); rough = .62; s.scatter = vec3(.35, .10, .02);
    } else if (kind > 5.5) {
        // Silk cord, twisted from two strands, dirty and paled
        float twist = .5 + .5 * sin((i.uv.x * 220. + i.uv.y * 900.) ); c = mix(vec3(.36, .020, .018), vec3(.20, .055, .038), i.color.x * soften(p * .6 + 2.)) * mix(.42, 1.1, twist); rough = .48; s.scatter = vec3(0.);
    } else if (kind > 4.5) {
        // Tongue
        c = mix(vec3(.16, .035, .035), vec3(.36, .10, .095), i.color.y * smoothstep(0., .5, i.color.x)); rough = .27;
    } else if (kind > 3.5) {
        // Gums and the wet side of the lips, with veins
        float vein = abs(soften(p * vec2(.10, .16)) - .5) + .5 * abs(soften(p * .33 + 5.) - .5);
        c = mix(vec3(.17, .036, .040), vec3(.33, .100, .092), soften(p * .09)); c = mix(vec3(.105, .016, .030), c, smoothstep(.02, .13, vein)); c *= mix(.18, 1., open); rough = .22;
    } else if (kind > 2.5) {
        // Teeth: brown at the gums, cracked and yellow above
        float up = i.color.x, crack = smoothstep(.06, .0, abs(soften(vec2(i.uv.x * 900., i.uv.y * 60.)) - .5)); c = mix(vec3(.20, .115, .060), vec3(.66, .56, .42), smoothstep(.02, .55, up + .25 * soften(i.uv * 300.) - .12)); c = mix(c, c * vec3(.62, .50, .38), crack * .55 + .35 * i.color.y); rough = .28; s.scatter = vec3(0.);
    } else if (kind > 1.5) {
        // Eyes: a gold ring that is nearly all one sees, dark around it
        vec2 e = i.color.xy * 2. - 1.; float r = length(e); if (i.color.w < 0.) r = 1.; float a = atan(e.y, e.x);
        vec3 iris = mix(vec3(.50, .22, .022), vec3(.20, .050, .006), smoothstep(.20, .50, r)) * (.55 + .75 * soften(vec2(a * 11., r * 7.)));
        c = mix(iris, vec3(.045, .026, .017), smoothstep(.50, .58, r)); c = mix(c, vec3(.010, .007, .005), smoothstep(.42, .50, r) * (1. - smoothstep(.55, .66, r)) * .85); float pupil = 1. - smoothstep(.20, .235, r); c = mix(c, vec3(.002), pupil); rough = .05; s.scatter = vec3(0.);
        // Like all that hunt by night its eyes throw light back.
        s.emissive += vec3(1., .42, .08) * i.instance.y * .16 * (.10 * (1. - smoothstep(.40, .54, r)) + 1.6 * (1. - smoothstep(.12, .24, r)));
    } else if (kind > .5) {
        // Horn
        c = mix(vec3(.030, .022, .018), vec3(.095, .070, .050), i.color.x) * (.7 + .6 * soften(vec2(i.uv.x * 700., i.uv.y * 40.))); rough = .38; s.scatter = vec3(0.);
    } else {
        // Skin: charcoal, and over it the red of old lacquer that has gone dull at its edges
        float red = clamp(i.color.x, 0., 1.), cloud = cloudy(p * .07), under = clamp(i.color.w, 0., 1.);
        vec3 dark = mix(vec3(.052, .040, .037), vec3(.105, .080, .070), cloud); float high = smoothstep(.42, 1., open + .35 * (cloudy(p * .18 + 2.) - .5));
        // Wine in the folds, orange on what stands out, and grey where the colour has worn away.
        vec3 warm = mix(mix(vec3(.070, .008, .016), vec3(.215, .026, .020), smoothstep(0., .55, high)), vec3(.30, .070, .030), smoothstep(.55, 1., high) * (.10 + .75 * cloud));
        float worn = smoothstep(.53, .70, cloudy(p * .115 + 31.)) * (1. - .6 * smoothstep(.75, 1., red)); c = mix(dark, warm, smoothstep(.18, .75, red + .30 * (cloud - .5)) * (1. - .80 * worn));
        float old = red > .15 && p.y < 300. ? scars(i.uv) : 0.; c = mix(c, vec3(.30, .165, .140), old * .75); float spots = smoothstep(.56, .78, cloudy(p * .30 + 11.)); c = mix(c, c * .50, spots * .6); c *= .84 + .20 * fields(p * vec2(1.9, 2.7) + 1.6 * soften(p * .5));
        c *= mix(vec3(.30, .20, .20), vec3(1.), smoothstep(0., .75, open)); c = mix(c, vec3(.022, .019, .018), under);
        // Where the lips turn inward the skin becomes gum.
        float wet = smoothstep(.15, .85, -i.color.w + .25 * (soften(p * .5) - .5)); c = mix(c, mix(vec3(.10, .018, .022), vec3(.24, .070, .066), cloud) * mix(.15, 1., open), wet);
        rough = mix(.62, .82, cloud) + .1 * under - .16 * old; float nose = p.y < 0. ? smoothstep(.062, .034, abs(i.uv.x)) * smoothstep(-.094, -.080, i.uv.y) * smoothstep(-.040, -.056, i.uv.y) * step(i.color.w, .5) : 0.; rough = mix(rough, .27, nose * smoothstep(.15, .5, red)); rough = mix(mix(rough, .30, i.instance.z * .7), .24, wet);
    }
    vec2 cut = kind < .5 || kind > 2.5 && kind < 5.5 ? cutAt(i.position, i.data, .5) : vec2(0.); float blood = clamp(max(cut.x, cut.y), 0., 1.); c = mix(c, mix(vec3(.13, .006, .004), vec3(.028, .0015, .0015), cut.x), blood * .95); rough = mix(rough, .17, blood);
    // The slope of a height over the surface, from its change between pixels. What is smaller than a pixel only makes the skin duller.
    float height = relief(kind, p); vec3 dx = dFdx(i.position), dy = dFdy(i.position); vec3 r1 = cross(dy, n), r2 = cross(n, dx); float area = dot(dx, r1); vec3 slope = ((relief(kind, p + dFdx(p)) - height) * r1 + (relief(kind, p + dFdy(p)) - height) * r2) * sign(area); float near = 1. - smoothstep(.0008, .0035, length(dx) + length(dy));
    s.normal = normalize(abs(area) * n - near * slope); s.baseColor = c; s.roughness = clamp(rough + .06 * (1. - near), .05, 1.); s.occlusion = mix(.25, 1., open);
    // The fourth number of the vertex colour is hair here, not coverage. Without this line the page behind a browser shows through.
    s.alpha = 1.;
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
