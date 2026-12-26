//= HAND vec4(1.2, 5., .5, .16) HOLD .30
// Silk that has been wound round something for years, painted: broad bands that cross, each in one tone, and blue shade where they leave a gap. UV is metres round and up. Color alpha 1 is the felt below, 0 a loose band that lies on it.
#define STROKE_ON(uv, a) vec2(uv.x + .25 * uv.y, uv.y - .25 * uv.x)
// One layer of bands: x its tone, y how near its edge is.
vec2 band(vec2 p, float turn, float wide, float seed) { float q = (p.y + turn * p.x + .05 * sin(p.x * 3.1 + seed)) / wide, one = floor(q), f = abs(fract(q) - .5) * 2.; return vec2(hash21(vec2(one, seed)), f); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv; vec3 n = normalize(i.normal); vec3 gap = vec3(.17, .15, .235), old = vec3(.50, .40, .27), silk = vec3(.80, .74, .60); vec3 c;
    vec2 a = band(p, -.32, .17, 3.), b = band(p, .24, .23, 8.); bool over = b.x > .45; vec2 top = over ? b : a;
    c = mix(old, silk, smoothstep(.15, .75, top.x)); c = mix(c, gap, smoothstep(.80, .95, top.y) * (top.x < .7 ? .9 : .45)); if (i.color.a < .5) c = silk * 1.05;
    // The dust of the loft lies on what looks up.
    c = mix(c, vec3(.36, .30, .27), smoothstep(.35, .8, n.y) * .6); s.baseColor = c * i.color.rgb; s.normal = n; s.alpha = 1.; s.metallic = 0.; s.snow = 0.; s.roughness = .7; s.specular = .4; s.translucency = vec3(.17, .145, .105); s.scatter = vec3(.03, .025, .018);
}
