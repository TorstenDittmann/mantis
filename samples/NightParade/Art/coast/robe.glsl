// The robe of one who sings below the water, with nobody in it. uv: x round the body from its left side over the front, y from the hem to the tip of the hood; for a sleeve along and round it. Vertex color: x 0 body, 1 sleeve; y how open it lies to the light; z how deep in the hood; w how freely it hangs.
float cloud(vec2 p) { return .5 * noise2(p) + .28 * noise2(p * 2.1 + 7.) + .15 * noise2(p * 4.3 + 19.) + .07 * noise2(p * 8.9 + 31.); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv; bool sleeve = i.color.x > .5; float own = i.instance.y, open = clamp(i.color.y, 0., 1.), deep = smoothstep(.10, .55, i.color.z); vec2 m = sleeve ? uv * vec2(.62, .60) : uv * vec2(2.1, 1.25); float pixel = length(fwidth(m)), close = 1. - smoothstep(.0008, .0030, pixel), near = 1. - smoothstep(.004, .015, pixel);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    // flat: nobody is in it and it has fallen down. Its hood is no hole any more then, only a dark crease in the cloth.
    float flat_ = 1. - smoothstep(.15, .7, i.instance.z); if (!sleeve) deep = mix(deep, .8 * smoothstep(.034, .004, abs(uv.x - .25 + .020 * sin(uv.y * 21. + own * 9.))) * smoothstep(.735, .79, uv.y) * smoothstep(.975, .93, uv.y), flat_);
    float big = cloud(m * 3.3 + own * 17.), mid = cloud(m * 13. + own * 5.), fine = noise2(m * 300.);
    // Undyed hemp, grey from the water, green where it was longest below.
    vec3 c = mix(vec3(.17, .165, .145), vec3(.31, .295, .255), mid) * (.86 + .28 * own); c = mix(c, vec3(.12, .15, .085), .60 * smoothstep(.50, .78, big)); float rough = .62; vec2 slope = vec2(0.);
    if (!sleeve) {
        float away = abs(uv.x - .25) * 6.2831853, front = 1. - smoothstep(1.35, 1.45, away), v = uv.y;
        c = mix(c, vec3(.09, .105, .060), .75 * smoothstep(.16 + .10 * mid, .0, v));
        // Long folds hang from the belt and run apart below it. Above it the cloth is drawn together.
        float turn = uv.x * 6.2831853, bend = 2.6 * noise2(vec2(uv.x * 6., v * 3.) + own * 9.), hang = smoothstep(.415, .36, v) * smoothstep(-.02, .06, v) + .45 * smoothstep(.43, .50, v) * smoothstep(.66, .56, v); float fold = sin(turn * 17. + bend * 2.), crease = sin(turn * 41. + bend * 5.);
        slope.x += hang * (.62 * cos(turn * 17. + bend * 2.) + .26 * cos(turn * 41. + bend * 5.)); c *= 1. - hang * (.30 * smoothstep(.1, -1., fold) + .16 * smoothstep(0., -1., crease));
        // A sash of rust red goes over the left shoulder, and a black belt holds everything.
        float across = v - (.545 + .155 * sin((uv.x - .25) * 6.2831853)); float sash = smoothstep(.060, .056, abs(across)) * step(.405, v) * step(v, .705); vec3 red = mix(vec3(.22, .024, .012), vec3(.40, .058, .024), mid) * (1. + .5 * flat_); red *= 1. - .35 * smoothstep(.046, .050, abs(across)); c = mix(c, red, sash * mix(.55, 1., i.instance.z)); slope.y += .5 * sash * smoothstep(.048, .054, abs(across)) * sign(across) * near;
        float belt = smoothstep(.024, .021, abs(v - .415)) * mix(.45, 1., i.instance.z); c = mix(c, vec3(.028, .026, .028) * (.8 + .5 * mid), belt); slope.y += belt * (v - .415) * 26. * near;
        // The collar crosses over the chest. Between its edges one looks into the robe.
        float wide = mix(.50, .16, flat_) * smoothstep(.445, .70, v), at = away - wide; float up = step(.435, v) * step(v, .725) * front; float band = up * smoothstep(-.02, .0, at) * smoothstep(.17, .15, at) * (1. - sash * step(0., uv.x - .25)), inside = up * smoothstep(.01, -.02, at);
        c = mix(c, vec3(.40, .385, .335) * (.8 + .3 * mid), band * .9); slope.x += band * (at - .08) * 5. * near; c = mix(c, vec3(.012, .013, .012), inside); rough = mix(rough, .9, inside);
        c *= 1. - .985 * deep;
        // A seam down the back and round the hood.
        float seam = smoothstep(.0032, .0012, abs(abs(uv.x - .75)) * 2.1); c *= 1. - .35 * seam * near;
    } else { c = mix(c, c * .42, smoothstep(.93, .985, uv.x)); float g = uv.y * 6.2831853 * 3. + uv.x * 7. + 3. * noise2(uv * 4. + own * 5.); slope.y += .55 * cos(g) * (.3 + .7 * uv.x); c *= 1. - .34 * smoothstep(.1, -1., sin(g)); }
    float threads = .5 + .25 * sin(m.x * 2600.) + .25 * sin(m.y * 2600.); c *= mix(1., .82 + .30 * threads, close); slope += vec2(cos(m.x * 2600.), cos(m.y * 2600.)) * .10 * close; slope += (vec2(noise2(m * 45.), noise2(m * 45. + 9.)) - .5) * .45 * near;
    c *= mix(.32, 1., open);
    // On the floor the cloth lies in heaps: light on every ridge, and between them wet and nearly black. No two have been worn for equally long.
    c *= mix(vec3(1.), mix(vec3(.22, .22, .24), vec3(1.05, 1., .92), smoothstep(.60, 1.05, open) * smoothstep(.55, .95, n.y)) * mix(vec3(.62, .62, .66), vec3(.86, .70, .50), fract(own * 7.3)), flat_);
    // Wet cloth out of the water is dark and shines a little on the folds.
    float dry = 1. - i.instance.x; c *= mix(1., .62, dry); rough = mix(rough, mix(.40, .85, flat_), dry * open);
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(m), f = dFdy(m); vec3 p = cross(b, n) * e.x + cross(n, a) * f.x, q = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(p + 1e-12) * slope.x + normalize(q + 1e-12) * slope.y)); s.baseColor = c; s.roughness = clamp(rough + .1 * (fine - .5), .2, 1.); s.metallic = 0.; s.specular = mix(.5, .10, max(flat_, .6 * dry)); s.occlusion = mix(.25, 1., open) * (1. - .9 * deep); s.translucency = c * .12 * i.instance.x; s.snow = 0.; s.wet *= mix(1., .12, dry); s.alpha = 1.; // It is wet already: the shine of the rain on top of that turned red to pink and hemp to paper.
}
