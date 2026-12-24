// An Old One of living stone. The vertex color says what a point is made of, as for Art/creatures/elder.glsl: x the tissue, y how open to the light.
//   instance  y how much the carver left undone, z how much of the paint has come back
//+ stonework.glsl
void surface(inout Surface s, SurfaceInput i) {
    float t = floor(i.color.x + .5), open = clamp(i.color.y, 0., 1.), along = i.color.w; vec2 uv = i.uv; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float close = 1. - smoothstep(3., 11., distance(cameraPosition(), i.position));
    if (t > 5.5 && t < 6.5) {
        // The eyes are set in: a ball of red jasper with a pale ring and five cuts that meet.
        float ahead = i.color.y * 2. - 1., r = acos(clamp(ahead, -1., 1.)), a = i.color.z * 6.2832, cut = smoothstep(.10, .02, abs(sin(a * 2.5)) * r) * smoothstep(1.0, .8, r), ring = smoothstep(.10, .04, abs(r - 1.05));
        s.baseColor = mix(mix(vec3(.30, .020, .010) * (.6 + .8 * noise2(uv * 90.)), BONE, ring), vec3(.01), max(cut, 1. - smoothstep(.16, .22, r))); s.roughness = .12; s.normal = n; s.emissive = vec3(.9, .10, .03) * .10 * i.instance.z * (1. - ring); s.specular = 1.; return;
    }
    // Scales, rings and ribs are cut in with a V.
    float rows = t < .5 ? 17. : t < 1.5 ? 24. : t < 2.5 ? 46. : t < 3.5 ? 30. : t < 4.5 ? 34. : t < 5.5 ? 7. : 40.; vec2 dir = t > 4.5 && t < 5.5 ? vec2(1., 0.) : vec2(0., 1.);
    float line = dot(uv, dir) * rows + (t < .5 ? .35 * abs(sin(uv.x * 5.2)) : 0.), f = fract(line) - .5, groove = smoothstep(.17, .0, .5 - abs(f)), gone = clamp(1.4 - fwidth(line) * 1.6, 0., 1.); groove *= gone;
    float up = clamp((1. - groove) * smoothstep(.35, .95, open), 0., 1.); Work w = stonework(uv * vec2(1., 1.) + t * 3.7, up, open * (1. - .62 * groove), close); w.slope += dir * sign(f) * smoothstep(.17, .10, .5 - abs(f)) * .85 * gone; w.slope += dir * f * .55 * gone * step(t, .5);
    // Where nobody finished it, it is flat faces from the point chisel, and the red lines that were to guide the hand.
    float crude = i.instance.y; if (crude > 0.) {
        vec3 cut = n * 2.6; n = normalize(mix(n, normalize(floor(cut + .5) + n * .35), crude * .8)); w = stonework(uv + t * 3.7, .12, open, close); w.slope *= 1.7; w.tone *= 1.25;
        vec2 grid = abs(fract(uv * vec2(2.6, 3.1) + t * .3) - .5); float ruled = smoothstep(.012, .004, min(grid.x, grid.y)) * step(.35, noise2(uv * 3. + t)); w.tone = mix(w.tone, vec3(.26, .050, .026), ruled * .75);
        // Rime on what looks up.
        w.tone = mix(w.tone, vec3(.50, .54, .58), smoothstep(.45, .9, n.y + .35 * (noise2(uv * 14.) - .5)) * .7);
    }
    vec3 color = t < .5 ? OCHRE : t < 1.5 ? BONE : t < 2.5 ? RED : t < 3.5 ? GREEN : t < 4.5 ? mix(OCHRE, GREEN, step(.5, fract(floor(line) * .25))) : t < 5.5 ? mix(GREEN, RED, smoothstep(.62, .72, along)) : t < 7.5 ? BONE : t < 9.5 ? RED : GREEN;
    float hold = (t < .5 ? .55 : .80) + .35 * groove + .3 * (1. - open); painted(w, color, clamp(i.instance.z * hold, 0., .92), uv + t, .55 + .30 * up - .3 * groove);
    // The cut around everything stays black, as soot has filled it.
    float edge = pow(1. - max(dot(n, i.view), 0.), 4.); w.tone *= 1. - .55 * edge;
    s.baseColor = w.tone; s.normal = tilted(n, i.position, uv, w.slope); s.roughness = mix(.86, .34, w.sheen); s.occlusion = open; s.specular = mix(.5, 1.2, w.sheen); s.translucency = vec3(0.); s.scatter = vec3(0.);
}
