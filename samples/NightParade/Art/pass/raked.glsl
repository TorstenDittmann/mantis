// The raked yard of the monastery: pale warm sand in long calm lines that all go to the hall. They stop at rings round the feet of the three fans and round the stones in the corner, and one band runs round the ten mats.
// UV is where a place lies in the yard, in metres: along the lines first (Z of the yard), then across them (X). See Homes/LongYard.cs, which has the same places.
//= HAND vec4(1.1, 6., .32, .05) HOLD .22 STROKE_FLAT vec2(1.)
//+ ../island/white.glsl
//+ ../island/snow.glsl
const vec4 rounds[4] = vec4[4](vec4(-7., 5., 1.75, 0.), vec4(7., 5., 2.1, 3.), vec4(-1.9, 12., 1.45, 5.), vec4(13.5, 16.2, 3.5, 8.));
float boxed(vec2 q, vec2 half_) { vec2 d = abs(q) - half_; return length(max(d, vec2(0.))) + min(max(d.x, d.y), 0.); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = i.uv.yx, sx = dFdx(q), sy = dFdy(q); float px = max(length(sx), length(sy)), wide = noise2(q * .16 + 4.), blot = noise2(q * .55 + 9.);
    // Which line of the rake a place belongs to: metres across the lines, and how far it is to the next kind of line.
    float across = q.x + .55 * sin(q.y * .17 + .6) + .16 * sin(q.y * .43 + q.x * .21), rim = 9., calm = 0.;
    for (int k = 0; k < 4; k++) {
        vec2 d = q - rounds[k].xy; if (k == 3) d *= vec2(.84, 1.12); float r = length(d) + .10 * sin(atan(d.y, d.x) * 2. + rounds[k].w) * min(1., length(d)), out_ = r - rounds[k].z; rim = min(rim, abs(out_)); if (out_ < 0.) across = r + rounds[k].w;
    }
    float mats = min(boxed(q - vec2(0., -3.15), vec2(4.9, 1.55)), length(q - vec2(0., .7)) - .15); rim = min(rim, abs(mats - 1.95)); if (mats < 1.95) { across = mats + 20.; calm = 1. - smoothstep(.70, .78, mats); }
    // Feet go along the flat stones, and leave no line there.
    float feet = (1. - smoothstep(.95, 1.35, abs(q.x) + .35 * (blot - .5))) * step(1.2, q.y); calm = max(calm, feet);
    const float broad = .34; float at = across / broad, line = floor(at), f = at - line, own = hash21(vec2(line, 7.3)), soft_ = clamp(px / broad, .05, .5);
    // A furrow with one dark side and one side in the light. Far away the lines melt into one tone before they are thinner than the brush.
    float deep = .24 + .10 * own, dark = smoothstep(0., soft_, f) * (1. - smoothstep(deep - soft_ * .5, deep + soft_, f)), lit = smoothstep(deep, deep + soft_, f) * (1. - smoothstep(deep + .20, deep + .20 + 2. * soft_, f)), near = (1. - smoothstep(.22, .60, px / broad)) * (1. - calm);
    vec3 sand = mix(vec3(.60, .455, .29), vec3(.72, .585, .395), smoothstep(.25, .75, wide)); sand *= .95 + .10 * own * near;
    vec3 c = mix(sand, sand * vec3(.60, .55, .62), dark * near * .85); c = mix(c, vec3(.86, .73, .52), lit * near * .55); c = mix(c, sand * vec3(.90, .87, .86), (1. - near) * (1. - calm));
    c = mix(c, sand * vec3(.62, .57, .62), (1. - smoothstep(.03, .03 + max(px, .03), rim)) * (1. - calm)); c = mix(c, sand * vec3(.86, .82, .80), feet);
    // Along the wall the brooms do not reach, and moss has come out from under it.
    float edge = min(min(19.6 - abs(q.x), 21.4 - q.y), q.y + 11.2), moss = 1. - smoothstep(.35, .55, edge + .9 * (blot - .5)); c = mix(c, mix(vec3(.20, .22, .09), vec3(.33, .32, .13), blot), moss * .9);
    s.baseColor = c; s.metallic = 0.; s.roughness = .85; s.specular = .4; s.alpha = 1.;
    snowed(s, i.position, normalize(i.normal), .30 + .35 * (1. - dark * near), .05);
    // Under the snow one still sees where the brooms went.
    s.baseColor *= mix(vec3(1.), vec3(.66, .77, .93), dark * near * .75 * snowLies);
}
