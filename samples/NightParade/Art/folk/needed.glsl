// The sign over whoever the hunter needs now: one standing stroke of a brush in vermilion and a drop under it, with a thin edge of paper around both.   uv: centimetres, 0 at the foot of the drop
// instance: x how much of it there is, y how bright white is in this light, z how many centimetres one step of the picture is, w a number for the rough edge
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = i.uv; float y = (p.y - 11.) / 26., grain = noise2(vec2(p.x * 1.1 + i.instance.w, p.y * .16)) - .5, tooth = noise2(vec2(p.x * .3, p.y * .9 + i.instance.w)) - .5;
    // The brush comes down slanted, presses, and is lifted away toward the foot. It is never quite straight.
    float wide = mix(1.5, 4.6, smoothstep(-.05, .95, y)) + .5 * sin(y * 5. + 1.) + tooth * .9, lean = .9 * sin(y * 2.6 - .4), top = 26. - .40 * (p.x - 1.) + grain * 1.6;
    float stroke = max(abs(p.x - lean) - wide, max((p.y - 11.) - top, -(p.y - 11.) - .45 * p.x * .6));
    vec2 q = p - vec2(.1, 4.2); float drop = length(q * vec2(1., 1. + .06 * sin(atan(q.y, q.x) * 3.))) - 3.7 + tooth * .5;
    float d = min(stroke, drop), soft = max(max(fwidth(d), i.instance.z * .7), .12), paper = max(.7, i.instance.z * .75);
    float ink = smoothstep(soft, -soft, d), all = smoothstep(soft, -soft, d - paper);
    // The one that stands in the picture is solid, so that the haze before it is only its own. It comes and goes grain by grain. The other shines faintly through what is before it.
    if (i.instance.w > 5.) { if (all < .5 || i.instance.x < fract(52.9829 * fract(dot(gl_FragCoord.xy, vec2(.06711, .00584))))) discard; }
    // Where the brush ran dry the paper shows in thin streaks, near by only.
    float dry = .8 * smoothstep(.27, .36, grain) * smoothstep(.45, .05, y) * step(.0, stroke == d ? 1. : 0.) * smoothstep(.5, .2, i.instance.z);
    vec3 red = mix(vec3(.42, .018, .006), vec3(.66, .050, .010), smoothstep(-3., 3.5, p.x * .5 + (y - .5) * 5.));
    u.color = mix(vec3(.80, .72, .58), red, ink * (1. - .75 * dry)) * i.instance.y; u.alpha = i.instance.w > 5. ? 1. : i.instance.x * all;
}
