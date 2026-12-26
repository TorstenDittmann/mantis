// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The balls stand still in the head, and only the iris turns, so what the lids shade stays shaded. The coordinates are the direction from the middle of the
// ball. The instance holds where she looks: to her left and up, in radians, then how far the upper lid has come down, and how wet the eye is.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    return normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y));
}

void detailed(inout Surface s, SurfaceInput i) {
    s.snow = 0.; // Skin is warm. Hers is not, but on a face it would only look like dirt.
    vec2 w = i.uv * 2. - 1.;
    // The axes of the head, found from how the coordinates run over the ball.
    vec3 pa = dFdx(i.position), pb = dFdy(i.position), n = normalize(i.normal);
    vec2 c = dFdx(w), d = dFdy(w);
    float hand = dot(pa, cross(pb, n)) < 0. ? -1. : 1.;
    vec3 X = hand * normalize(cross(pb, n) * c.x + cross(n, pa) * d.x + 1e-9), Y = hand * normalize(cross(pb, n) * c.y + cross(n, pa) * d.y + 1e-9);
    float side = i.color.r * 2. - 1.;
    // Both look at one point an arm's length away or farther.
    float left = i.instance.x - side * .035, up = i.instance.y;
    vec2 g = vec2(sin(left) * cos(up), sin(up));
    vec2 q = w - g;
    // Behind the clear front the iris lies deeper, and moves with the eye that looks at it.
    vec2 v = vec2(dot(i.view, X), dot(i.view, Y));
    float inside = 1. - smoothstep(.40, .50, length(q));
    vec2 k = q - v * .12 * inside * (1. - 3. * dot(q, q));
    float r = length(k), a = atan(k.y, k.x);
    float fibre = soften(vec2(a * 17., r * 9.)) * .55 + soften(vec2(a * 41., r * 14. + 7.)) * .45;
    float ring = smoothstep(.20, .42, r + .10 * fibre);
    vec3 iris = mix(tone.rgb * 2.1, tone.rgb * .95, ring) * (.45 + 1.1 * fibre);
    // Light gathers on the far side of the iris.
    iris *= .75 + .8 * smoothstep(-.3, .4, -dot(normalize(k + 1e-5), normalize(v + 1e-5)) * r * 2.);
    iris *= mix(1., .16, smoothstep(.38, .47, r));
    vec3 white = mix(vec3(.60, .535, .455), vec3(.52, .33, .235), smoothstep(.55, 1., length(w)));
    float vein = 1. - smoothstep(.0, .10, abs(soften(vec2(w.x * 3. + 2. * soften(w * 6.), w.y * 11.) + side * 5.) - .5));
    white = mix(white, vec3(.50, .12, .085), vein * smoothstep(.42, .85, length(w)) * tone.w);
    // Old eyes have a pale ring around the iris.
    white = mix(white, vec3(.36, .37, .38), smoothstep(.56, .48, r) * .6);
    vec3 color = mix(iris, white, smoothstep(.465, .505, r));
    color = mix(vec3(.004), color, smoothstep(.150, .172, r));
    // The lids and lashes throw their shade on the ball. The upper one comes down with the blink.
    // Green and blue say how far these lids stand open, as Who.Open and Who.Under, by half.
    vec2 wide = i.color.g > .97 ? vec2(0.) : i.color.gb * 2. - 1.;
    float x = w.x * side * 12.1, bow = max(0., 1. - x * x / 169.), top = mix(3.4 - .032 * x * x + wide.x * 3.4 * bow, -4.2, i.instance.z), low = -4.9 + .024 * x * x - wide.y * 4.8 * bow;
    float shade = smoothstep(-.2, 3.4, top - w.y * 12.1) * smoothstep(-.6, 1.5, w.y * 12.1 - low) * smoothstep(13.4, 9.4, abs(x));
    // The upper lid is thick, and its shadow lies on the ball as far down as the upper edge of the pupil.
    float lidded = smoothstep(4.6, .6, top - w.y * 12.1) * smoothstep(-6., 1., w.y * 12.1);
    s.baseColor = color * mix(vec3(.22, .13, .11), vec3(1.), shade) * mix(vec3(1.), vec3(.50, .44, .44), lidded);
    // Along the lower lid stands water, as thin as a thread. It takes the light from above, and the red of the lid shines through it.
    float over = w.y * 12.1 - low, tear = smoothstep(-.35, .05, over) * smoothstep(.95, .35, over) * smoothstep(12.4, 9.5, abs(x)) * (1. - smoothstep(.55, .95, i.instance.z));
    s.baseColor = mix(s.baseColor, vec3(.42, .20, .15), .45 * tear);
    // Across a table the shade of brow and lashes is finer than a dot, and without it an eye stares.
    float away = smoothstep(1.4, 5., distance(i.position, cameraPosition()));
    s.baseColor *= 1. - .55 * away * smoothstep(.40, .52, r);
    float clear_ = 1. - smoothstep(.40, .52, length(q));
    s.normal = normalize(bent(n, i.position, w, -q * clear_ * 1.05) + Y * 1.1 * tear);
    // The white is never quite smooth, and wet all over.
    s.normal = normalize(s.normal + (X * (soften(w * 21.) - .5) + Y * (soften(w * 21. + 9.) - .5)) * .10 * (1. - clear_));
    s.roughness = mix(mix(.17, .07, clear_), .06, tear);
    s.metallic = 0.;
    // The lids and the brow keep most of the sky out of the mirror.
    s.occlusion = mix(mix(.10, .55, shade) * (1. - .45 * lidded * (1. - clear_)) + .45 * clear_ * shade, .8, tear);
    s.specular = mix(mix(.35, 1., shade), 1., tear) * (1. - .6 * away);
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
