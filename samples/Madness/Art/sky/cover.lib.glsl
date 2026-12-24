// The snow around the eye, see Cover.cs. lies: height of the land in R and G, how hard the snow is in B, how deep in A. plot: middle and width of that picture.
// span: its lowest point, its range, and how far the net reaches.
float coverLand(vec2 p) { vec2 t = textureLod(lies, (p - plot.xy) / plot.z + .5, 0.).rg; return span.x + (t.x * 65280. + t.y * 255.) / 65535. * span.y; }
// How high the snow stands over the land at a point, its depth there before anybody walked, and what lies there.
float coverUp(vec2 p, vec3 eye, out float land, out float deep, out vec4 what) {
    vec2 w = vec2(dot(p, breeze.xy), dot(p, vec2(-breeze.y, breeze.x))); what = textureLod(lies, (p - plot.xy) / plot.z + .5, 0.); land = coverLand(p);
    // The same steps of the wind that snow.lib.glsl shades.
    float broad = textureLod(crust, vec2(.052, .125) * w, 0.).b, steps = textureLod(crust, vec2(.29, .62) * w + broad * .22, 0.).b;
    float rim = 1. - smoothstep(.70, .97, length(p - eye.xz) / span.z); deep = what.a * (.085 + .07 * (broad - .45) + .030 * (steps - .45)) * smoothstep(.05, .5, what.a);
    vec2 t = textureLod(tread, p * treadat.x, 0.).rg; float sunk = min(1., t.x * 1.35), up = deep * (1. - sunk) + .012 * sunk * what.a + t.y * .034 * (1. - sunk);
    return up * rim - .035 * (1. - rim * smoothstep(.02, .2, what.a));
}
