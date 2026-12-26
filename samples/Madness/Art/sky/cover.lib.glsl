// The snow around the eye, see Cover.cs. The upper half of lies: height of the land in R and G, what the wind has piled on it in B, how deep the snow is in A. Its lower half: how hard it is
// in R, how little of it was swept in G, and in B how far the painted snow stands over the land. plot: middle and width of the picture, and metres between two points of the land.
// span: its lowest point, its range, and how far the net reaches.
// Both bytes are put together before anything lies between them: some graphics cards round what they mix to eight bits, and a slope turned into stairs.
float coverCell(ivec2 c) { vec2 t = texelFetch(lies, clamp(c, ivec2(0), ivec2(127)), 0).rg; return t.x * 65280. + t.y * 255.; }
vec2 coverAt(vec2 p) { return (p - plot.xy) / plot.z + .5; }
float coverLand(vec2 p) { vec2 q = coverAt(p) * 128. - .5, f = fract(q); ivec2 c = ivec2(floor(q)); return span.x + mix(mix(coverCell(c), coverCell(c + ivec2(1, 0)), f.x), mix(coverCell(c + ivec2(0, 1)), coverCell(c + ivec2(1, 1)), f.x), f.y) / 65535. * span.y; }
float coverDrift(vec2 p) { return textureLod(lies, coverAt(p) * vec2(1., .5), 0.).b * .6; }
// How high the snow stands over the land at a point, its depth there before anybody walked, and what lies there.
float coverUp(vec2 p, vec3 eye, out float land, out float deep, out vec4 what) {
    vec2 w = vec2(dot(p, breeze.xy), dot(p, vec2(-breeze.y, breeze.x))), at = coverAt(p) * vec2(1., .5); vec4 here = textureLod(lies, at, 0.), over = textureLod(lies, at + vec2(0., .5), 0.); what = vec4(over.rg, over.b, here.a); land = coverLand(p) + here.b * .6;
    // The same steps of the wind that snow.lib.glsl shades. They only cut into the snow and pile it up again, so its height stays on the whole that of the painted snow.
    float broad = textureLod(crust, vec2(.052, .125) * w, 0.).b, steps = textureLod(crust, vec2(.29, .62) * w + broad * .22, 0.).b, away = length(p - eye.xz) / span.z;
    // Far from the eye all shapes sink into the plain, long before the painted snow comes up to it. Its height never changes.
    float shape = 1. - smoothstep(.52, .75, away); deep = mix(over.b, here.a, shape) * .085; float cut = here.a * (.07 * (broad - .32) + .030 * (steps - .32)) * smoothstep(.05, .5, here.a) * shape;
    vec2 t = textureLod(tread, p * treadat.x, 0.).rg * shape; float sunk = min(1., t.x * 1.35), up = (deep + cut) * (1. - sunk) + .012 * sunk * here.a + t.y * .034 * (1. - sunk) * smoothstep(.02, .2, here.a);
    return up - .035 * (1. - smoothstep(.02, .2, mix(over.b, here.a, shape))) - .02 * smoothstep(.87, 1., away);
}
