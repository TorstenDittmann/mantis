// The land. Vertex color: snow in R, how hard it is in G, ice in B, and in A one less how far a storm has swept and polished the snow. Without snow it is dark, frost-broken rock and gravel.
//+ snow.lib.glsl
float lot(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
// Long cracks across one direction, `apart` metres from each other. They stand upright in the ice, so the eye that looks in at a slant sees the face of the crack behind its edge.
// How dark the crack is here, and how much of its pale edge.
vec2 rifts(vec2 p, vec2 in_, vec2 across, float apart, float own) {
    float along = dot(p, vec2(-across.y, across.x)), u = (dot(p, across) + 1.6 * noise2(vec2(along / 17., own)) + .16 * noise2(vec2(along / 1.3, own + 4.))) / apart, row = floor(u), there = lot(vec2(row, own)); u = (u - row - .3 - .4 * lot(vec2(row, own + 9.))) * apart;
    float run = smoothstep(.44, .64, noise2(vec2(along / 23. + row * 5.7, own + 30.))), wide = (.012 + .06 * there * there) * run, soft = max(length(fwidth(p)) * .7, .005), slant = dot(in_, across) + (there - .5) * 1.2, down = -u / (abs(slant) < .05 ? .05 : slant), deep = (.5 + 1.5 * there) * run;
    float line = (1. - smoothstep(wide, wide + soft, abs(u))) * min(1., wide * 2.5 / soft) * step(.001, run), face = step(0., down) * (1. - smoothstep(0., max(deep, .001), down)) * run * (.55 + .3 * noise2(vec2(along * 1.7, down * 4. + own)));
    return vec2(max(line, face), (1. - smoothstep(0., .05 + soft, abs(abs(u) - wide - .02))) * run * min(1., .05 / soft));
}
float bubbles(vec2 p, float size, float own) { vec2 q = p * size * 3., cell = floor(q); float r = lot(cell + own * 17.), here = smoothstep(.50, .68, noise2(p / 1.9 + own * 3.)); vec2 at = fract(q) - .5 - (vec2(lot(cell + 3.), lot(cell + 11.)) - .5) * .5; return here * step(.62, r) * (1. - smoothstep(.02 + .16 * r * r * r, .09 + .20 * r * r * r, length(at))); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()), near = 1. - smoothstep(6., 22., away); vec3 side = i.normal * i.normal; side *= side; side /= side.x + side.y + side.z;
    vec4 stone = texture(crust, p.zy * .31) * side.x + texture(crust, p.xz * .31) * side.y + texture(crust, p.xy * .31) * side.z, small = texture(crust, p.xz * 1.9);
    vec3 rock = mix(vec3(.13, .125, .12), vec3(.42, .39, .36), stone.b * .55 + small.a * .45); float ice = i.color.b;
    s.normal = normalize(i.normal - vec3(stone.r - .5, 0., stone.g - .5) * .8 * (1. - smoothstep(20., 90., away)) - vec3(small.r - .5, 0., small.g - .5) * 1.1 * near); s.roughness = .9; s.metallic = 0.; s.occlusion = mix(.6, 1., small.b); s.specular = .4;
    float hollows = 0.;
    if (ice > .01) {
        // Old ice is dark where it is thick. One looks into it: what lies deeper moves less with the eye.
        vec3 v = normalize(p - cameraPosition()); vec2 in_ = v.xz / max(.30, -v.y) * .72; float thick = noise2(p.xz / 11. + 3.) * .6 + noise2(p.xz / 3.3) * .4;
        vec3 deep = mix(vec3(.040, .115, .180), vec3(.190, .335, .415), smoothstep(.25, .75, thick)); deep *= .88 + .24 * stone.a;
        // A few long cracks run down through it, dark blue below and with a pale edge at the top.
        vec2 a = rifts(p.xz, in_, vec2(.93, .37), 9.5, 1.), b = rifts(p.xz, in_, vec2(-.52, .85), 14., 5.); float dark = max(a.x, b.x), lip = max(a.y, b.y);
        deep = mix(deep, vec3(.012, .050, .095), dark * .85); deep = mix(deep, vec3(.55, .68, .74), lip * .30);
        // Air that was caught in it lies in layers, flat and white.
        float air = (bubbles(p.xz + in_ * .10, 2.6, 1.) + .6 * bubbles(p.xz + in_ * .34, 1.7, 7.)) * (1. - smoothstep(3., 9., away)); deep = mix(deep, vec3(.50, .66, .73), clamp(air, 0., 1.) * .55 * (1. - dark));
        // Under the wind it is polished, and dull where it has begun to turn into snow.
        float dull = smoothstep(.55, .80, noise2(p.xz / 5.1 + 20.) * .6 + noise2(p.xz / 1.3) * .4); deep = mix(deep, vec3(.52, .64, .70), dull * .45); rock = mix(rock, deep, ice);
        s.normal = normalize(mix(s.normal, normalize(i.normal - vec3(stone.r - .5, 0., stone.g - .5) * .22 - vec3(noise2(p.xz / 1.9) - .5, 0., noise2(p.zx / 1.7 + 6.) - .5) * .07), ice)); s.roughness = mix(s.roughness, .13 + .10 * stone.a + .35 * dull, ice);
        // Snow stays in the hollows, in drifts along the wind. On a bank it would only be stripes.
        float lies = noise2(vec2(dot(p.xz, vec2(.8, .6)) / 9., dot(p.xz, vec2(-.6, .8)) / 2.6) + 8.) * .75 + noise2(p.xz / 1.1) * .25;
        // Its edge runs out in thin veils along the wind and in single grains.
        float veil = noise2(vec2(dot(p.xz, vec2(.8, .6)) / 1.6, dot(p.xz, vec2(-.6, .8)) / .16)) * .6 + noise2(p.xz / .045) * .4 * (1. - smoothstep(4., 14., away)) + .2 * smoothstep(4., 14., away); hollows = ice * smoothstep(.55, .84, lies + (veil - .5) * .20) * smoothstep(.90, .97, i.normal.y);
    }
    s.baseColor = rock; float steep = smoothstep(.52, .70, i.normal.y + (stone.b - .5) * .2);
    // Between stones some snow always stays.
    snow(s, i, max(max(i.color.r, .36 * (1. - ice)), hollows) * steep, i.color.g * .8);
    s.alpha = 1.; snowGlaze(s, i, min(1., (1. - i.color.a) * 1.7) * steep);
}
