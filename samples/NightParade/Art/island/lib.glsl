float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }
// The directions on the surface in which a picture runs right and down.
mat3 frame(vec3 n, vec3 px, vec3 py, vec2 ux, vec2 uy) {
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}
// Round the crater the rock once ran. It cooled in lobes that hang down a slope in bows, and the skin of each lobe lies in ropes. RGB, and in alpha how a bow bends the light up or down.
float molten(vec3 p) { return 1. - smoothstep(95., 150., length(p.xz - vec2(-787., 90.))); }
vec4 lava(vec3 p, float grain, float away) {
    vec2 q = vec2(dot(p.xz, vec2(.8, -.6)), p.y); q += vec2(3., 5.) * (vec2(cloud(q * .11 + 3.), cloud(q * .13 + 19.)) - .5);
    float lobe = cloud(q * vec2(.16, .09)), bow = q.y * .30 + 1.6 * lobe + .55 * cos(q.x * .42 + 6. * lobe), big = fract(bow), rope = fract(bow * 7. + .8 * cos(q.x * 1.9 + floor(bow) * 2.) + 1.2 * cloud(q * .9)), near = 1. - smoothstep(18., 60., away);
    // A lobe is lit on its back and black under its lip, where the next one came out. Only here and there its skin is wrinkled. Everywhere else it is broken and rough.
    float skin = near * smoothstep(.46, .62, cloud(q * .33 + 71.)), chip = cloud(q * 2.6 + 13.), bit = cloud(q * 9.7 + 5.), back = smoothstep(0., .30, big + .22 * (chip - .5)) * (1. - .45 * big), fold = mix(.80, .45 + 2.4 * rope * (1. - rope), skin), crack = 1. - smoothstep(.0, .03, abs(cloud(q * .55 + 7.) + .10 * (bit - .5) - .5)), rust = smoothstep(.60, .76, cloud(q * vec2(.55, .10) + 50.) + .12 * (bit - .5));
    vec3 c = vec3(.108, .103, .098) * (.26 + 1.0 * back) * fold * (.35 + 1.1 * grain) * mix(1., .55 + .9 * bit, near) * (.55 + .9 * chip) * (1. - .55 * crack) * mix(.35, 1., smoothstep(46., 54., length(p.xz - vec2(-787., 90.)))); return vec4(mix(c, c * vec3(2.5, 1.15, .55), .6 * rust), .6 * (.45 - big) + near * (.35 * skin * (.5 - rope) + .9 * (chip - .5) + .7 * (bit - .5)));
}
vec3 chance(vec2 p) { vec3 q = fract(p.xyx * vec3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return fract((q.xxy + q.yzz) * q.zyx); }
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
// Rock and torn earth in planes, as one would paint them: each plane has one tone. What looks up is warm and light, what looks aside is cold, and between two planes lies a dark line here and there.
// Tone is the colour of the stone, size how many metres a plane is wide. In alpha: 0 in the line, 1 on the plane.
vec4 broken(vec3 p, vec3 n, float size, vec3 tone) {
    vec3 w = abs(n); vec2 q = (w.y > .80 ? p.xz : w.x > w.z ? p.zy * vec2(1., 1.45) : p.xy * vec2(1., 1.45)) / size; q = vec2(q.x + .55 * q.y, q.y) + .5 * vec2(noise2(q * .6 + 3.), noise2(q * .6 + 19.));
    vec2 id = floor(q - .5); float one = 9., two = 9.; vec3 own = vec3(.5);
    for (int k = 0; k < 4; k++) { vec2 c = id + vec2(float(k & 1), float(k >> 1)); vec3 o = chance(c + 23.); vec2 f = q - c - .5 - .7 * (o.xy - .5); float d = max(abs(f.x) * .9, abs(f.y) * 1.1) + .35 * length(f); if (d < one) { two = one; one = d; own = o; } else two = min(two, d); }
    float up_ = clamp(n.y + .75 * (own.z - .45), 0., 1.), line = mix(1., smoothstep(.01, .07, two - one), step(.40, own.x));
    return vec4(tone * mix(vec3(.50, .50, .66), vec3(1.42, 1.24, .98), smoothstep(.15, .95, up_)) * (.86 + .28 * own.y) * mix(.42, 1., line), line);
}
// How far the ground stands out of its hollows at this point, for the snow.
float raised = .5;
// Land that is too far away for blades and needles, and still close enough for everything larger: tussocks and heath, earth where nothing holds, the paths of animals along a slope, stones, and rock where it is steep.
// Grown is 1 where things grow and 0 on roads and fields.
void distant(inout Surface s, vec3 one, vec3 p, vec3 n, float grown) {
    float broad = cloud(p.xz * .021), mid = cloud(p.xz * .093 + 3.1), small_ = cloud(p.xz * .36 + 11.), lean = 1. - n.y, snow = smoothstep(.20, .26, one.b), heath = smoothstep(.46, .54, cloud(p.xz * .037 + 21.)), rise = smoothstep(.34, .62, small_);
    // Grass is green where water stays and bleached where it runs off or the wind goes over it. Each patch has one colour and an edge.
    float dry = smoothstep(.46, .60, .50 * broad + .50 * mid + .9 * lean); float light = dot(one, vec3(.35, .55, .10));
    vec3 fresh = one * mix(vec3(.62, .74, .80), vec3(1.12, 1.10, .92), smoothstep(.40, .60, broad)), straw = light * vec3(1.72, 1.26, .56), dark = one * vec3(.54, .54, .68); vec3 c = mix(fresh, straw, (.66 - .34 * smoothstep(1.02, 1.35, one.g / max(one.r, .01))) * dry); c = mix(c, dark, .60 * heath * smoothstep(.44, .56, mid + .3 * (small_ - .5)) * (1. - .5 * dry)); c *= mix(vec3(.72, .74, .86), vec3(1.12, 1.08, 1.), rise);
    // In the autumn country the leaves of many maples have blown into the hollows.
    c = mix(c, vec3(.40, .155, .045) * mix(.70, 1.15, rise), .66 * smoothstep(1.28, 1.45, one.r / max(one.g, .01)) * smoothstep(.47, .56, cloud(p.xz * .057 + 90.) + .16 * (small_ - .5)));
    // Out of the snow only the tips stand.
    c = mix(c, mix(one * mix(vec3(.82, .86, .98), vec3(1.05, 1.03, 1.), smoothstep(.4, .6, broad)), vec3(.20, .165, .11), smoothstep(.60, .70, small_) * .6), snow);
    // Earth lies open where nothing holds it.
    float open = smoothstep(.66, .71, mid + .55 * lean + .10 * (broad - .5) + .14 * (small_ - .5));
    // Animals go along a slope and not up it, always on the same few lines.
    float pixel = distance(p, cameraPosition()) * .0011, slope = sqrt(max(0., 1. - n.y * n.y)) / max(n.y, .2), step_ = 6.1, at = p.y / step_ + 3.4 * broad + .9 * mid, line = fract(at), width = max(.42, pixel * 1.3) * slope / step_;
    float path = (1. - smoothstep(width * .5, width, abs(line - .5))) * smoothstep(.16, .30, slope) * smoothstep(.46, .56, cloud(p.xz * .043 + 47. + 11. * floor(at))) * min(1., .42 / (pixel * 1.3));
    open = max(open, path * .8) * grown * (1. - .65 * snow);
    vec3 soil = mix(vec3(.175, .112, .066), one, .22) * mix(vec3(.62, .60, .74), vec3(1.15, 1.08, .98), smoothstep(.40, .60, mid)); c = mix(c, soil, open);
    c = mix(one * mix(vec3(.80, .82, .92), vec3(1.15, 1.10, 1.02), smoothstep(.42, .58, mid)), c, grown);
    // Where it is steep the ground has broken off. Large planes stand out of it, and grass holds on their edges.
    float ledge = cloud(vec2((p.x + p.z) * .05, p.y * .34 + 2.6 * broad)), steep = smoothstep(.78, .72, n.y + .12 * (broad - .5) + .14 * (ledge - .5));
    if (steep > 0.) {
        vec4 r = broken(p, n, 4.6, vec3(.150, .142, .138) * mix(vec3(1.), min(one * 5., vec3(1.3)), .5) * mix(.75, 1.15, smoothstep(.40, .47, ledge)));
        float melt = molten(p); if (melt > 0.) { vec4 v = lava(p, .15, 200.); r.rgb = mix(r.rgb, v.rgb * 1.2, melt); }
        steep *= 1. - .85 * smoothstep(.52, .57, cloud(vec2((p.x + p.z) * .16, p.y * .5) + 80.) + .5 * (n.y - .66)); c = mix(c, r.rgb, steep);
    }
    raised = rise; s.baseColor = c; s.occlusion *= mix(.72, 1., max(rise, 1. - grown)); s.roughness = .92; s.metallic = 0.; s.specular = .3;
}
