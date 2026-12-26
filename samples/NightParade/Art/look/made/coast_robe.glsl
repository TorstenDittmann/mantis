// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The robe of one who sings below the water, with nobody in it. uv: x round the body from its left side over the front, y from the hem to the tip of the hood; for a sleeve along and round it. Vertex color: x 0 body, 1 sleeve; y how open it lies to the light; z how deep in the hood; w how freely it hangs.
float cloud(vec2 p) { return .5 * soften(p) + .28 * soften(p * 2.1 + 7.) + .15 * soften(p * 4.3 + 19.) + .07 * soften(p * 8.9 + 31.); }
void detailed(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv; bool sleeve = i.color.x > .5; float own = i.instance.y, open = clamp(i.color.y, 0., 1.), deep = smoothstep(.10, .55, i.color.z); vec2 m = sleeve ? uv * vec2(.62, .60) : uv * vec2(2.1, 1.25); float pixel = length(fwidth(m)), close = 1. - smoothstep(.0008, .0030, pixel), near = 1. - smoothstep(.004, .015, pixel);
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float big = cloud(m * 3.3 + own * 17.), mid = cloud(m * 13. + own * 5.), fine = soften(m * 300.);
    // Undyed hemp, grey from the water, green where it was longest below.
    vec3 c = mix(vec3(.17, .165, .145), vec3(.31, .295, .255), mid) * (.86 + .28 * own); c = mix(c, vec3(.12, .15, .085), .60 * smoothstep(.50, .78, big)); float rough = .62; vec2 slope = vec2(0.);
    if (!sleeve) {
        float away = abs(uv.x - .25) * 6.2831853, front = 1. - smoothstep(1.35, 1.45, away), v = uv.y;
        c = mix(c, vec3(.09, .105, .060), .75 * smoothstep(.16 + .10 * mid, .0, v));
        // Long folds hang from the belt and run apart below it. Above it the cloth is drawn together.
        float turn = uv.x * 6.2831853, bend = 2.6 * soften(vec2(uv.x * 6., v * 3.) + own * 9.), hang = smoothstep(.415, .36, v) * smoothstep(-.02, .06, v) + .45 * smoothstep(.43, .50, v) * smoothstep(.66, .56, v); float fold = sin(turn * 17. + bend * 2.), crease = sin(turn * 41. + bend * 5.);
        slope.x += hang * (.62 * cos(turn * 17. + bend * 2.) + .26 * cos(turn * 41. + bend * 5.)); c *= 1. - hang * (.30 * smoothstep(.1, -1., fold) + .16 * smoothstep(0., -1., crease));
        // A sash of rust red goes over the left shoulder, and a black belt holds everything.
        float across = v - (.545 + .155 * sin((uv.x - .25) * 6.2831853)); float sash = smoothstep(.060, .056, abs(across)) * step(.405, v) * step(v, .705); vec3 red = mix(vec3(.20, .050, .022), vec3(.34, .105, .045), mid); red *= 1. - .35 * smoothstep(.046, .050, abs(across)); c = mix(c, red, sash); slope.y += .5 * sash * smoothstep(.048, .054, abs(across)) * sign(across) * near;
        float belt = smoothstep(.024, .021, abs(v - .415)); c = mix(c, vec3(.028, .026, .028) * (.8 + .5 * mid), belt); slope.y += belt * (v - .415) * 26. * near;
        // The collar crosses over the chest. Between its edges one looks into the robe.
        float wide = .50 * smoothstep(.445, .70, v), at = away - wide; float up = step(.435, v) * step(v, .725) * front; float band = up * smoothstep(-.02, .0, at) * smoothstep(.17, .15, at) * (1. - sash * step(0., uv.x - .25)), inside = up * smoothstep(.01, -.02, at);
        c = mix(c, vec3(.40, .385, .335) * (.8 + .3 * mid), band * .9); slope.x += band * (at - .08) * 5. * near; c = mix(c, vec3(.012, .013, .012), inside); rough = mix(rough, .9, inside);
        c *= 1. - .985 * deep;
        // A seam down the back and round the hood.
        float seam = smoothstep(.0032, .0012, abs(abs(uv.x - .75)) * 2.1); c *= 1. - .35 * seam * near;
    } else { c = mix(c, c * .42, smoothstep(.93, .985, uv.x)); float g = uv.y * 6.2831853 * 3. + uv.x * 7. + 3. * soften(uv * 4. + own * 5.); slope.y += .55 * cos(g) * (.3 + .7 * uv.x); c *= 1. - .34 * smoothstep(.1, -1., sin(g)); }
    float threads = .5 + .25 * sin(m.x * 2600.) + .25 * sin(m.y * 2600.); c *= mix(1., .82 + .30 * threads, close); slope += vec2(cos(m.x * 2600.), cos(m.y * 2600.)) * .10 * close; slope += (vec2(soften(m * 45.), soften(m * 45. + 9.)) - .5) * .45 * near;
    c *= mix(.32, 1., open); 
    // Wet cloth out of the water is dark and shines a little on the folds.
    float dry = 1. - i.instance.x; c *= mix(1., .62, dry); rough = mix(rough, .40, dry * open);
    vec3 a = dFdx(i.position), b = dFdy(i.position); vec2 e = dFdx(m), f = dFdy(m); vec3 p = cross(b, n) * e.x + cross(n, a) * f.x, q = cross(b, n) * e.y + cross(n, a) * f.y; float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    s.normal = normalize(n - hand * (normalize(p + 1e-12) * slope.x + normalize(q + 1e-12) * slope.y)); s.baseColor = c; s.roughness = clamp(rough + .1 * (fine - .5), .2, 1.); s.metallic = 0.; s.occlusion = mix(.25, 1., open) * (1. - .9 * deep); s.translucency = c * .12 * i.instance.x; s.snow = 0.; s.alpha = 1.;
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
