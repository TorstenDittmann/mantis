// A trout of mountain streams, in three tones with clear edges. UV along the body and from belly to back. Vertex color x: 0 skin, .5 fin, 1 eye.
//= HAND vec4(.45, 3., .35, .06) HOLD .10
void surface(inout Surface s, SurfaceInput i) {
    float own = i.instance.w, len = i.uv.x, up = i.uv.y, rough = .30; vec3 n = normalize(i.normal), c; if (dot(n, i.view) < 0.) n = -n;
    if (i.color.x > .75) { float r = i.color.y; c = r < .55 ? vec3(.004) : r < .84 ? vec3(.55, .33, .06) : vec3(.03, .025, .03); rough = .06; }
    else if (i.color.x > .25) { c = mix(vec3(.16, .085, .040), vec3(.34, .19, .085), step(.5, abs(sin(i.uv.x * 3.1416)))); c = mix(c, vec3(.62, .52, .38), step(.88, i.color.y)); rough = .45; s.translucency = c * .5; }
    else {
        // Back of old bronze, flank of gold, belly like cream, and the borders wander as a brush does.
        float wave = .025 * sin(len * 19. + own * 9.) + .012 * sin(len * 47. + own * 5.), back = smoothstep(.66, .70, up + wave), belly = smoothstep(.27, .23, up + wave);
        c = mix(vec3(.40, .29, .130), vec3(.062, .058, .036), back); c = mix(c, vec3(.72, .62, .46), belly);
        // Seven blue ovals on the flank, that every trout of these mountains keeps for life, and a rosy band through them.
        c = mix(c, vec3(.56, .20, .12), .6 * smoothstep(.055, .035, abs(up - .47 + wave)) * step(.21, len));
        float k = (len - .20) / .107 + .3 * own, id = floor(k); float oval = length(vec2((fract(k) - .5) / .30, (up - .49 - .03 * sin(id * 7. + own * 20.)) / (.20 + .04 * sin(id * 3.1)))); c = mix(c, vec3(.060, .085, .115), smoothstep(1.04, .94, oval) * step(.19, len) * step(len, .95) * .85);
        // Few and large freckles: dark ones on the back, orange ones low.
        vec2 g = vec2(len * 24., up * 9.) + own * 31., cell = floor(g), at = fract(sin(vec2(dot(cell, vec2(12.99, 78.23)), dot(cell, vec2(39.35, 11.13)))) * 437.5); float dot_ = smoothstep(.24, .20, length(fract(g) - .5 - .4 * (at - .5))) * step(.35, at.x) * step(.22, len);
        c = mix(c, vec3(.022, .018, .024), dot_ * step(.62, up)); c = mix(c, vec3(.70, .22, .04), dot_ * step(.24, up) * step(up, .40));
        // The lid of the gill is one stroke, the mouth another.
        float gill = len - .185 - .05 * (.25 - pow(up - .48, 2.) * 1.6), mouth = up - .43 + len * .9; if (gill < 0.) c = mix(c, vec3(.24, .17, .075), .5 * (1. - belly)); c *= 1. - .75 * smoothstep(.008, .004, abs(gill)) * step(.2, up) * step(up, .8); c *= 1. - .8 * smoothstep(.028, .018, abs(mouth)) * step(len, .075);
        rough = mix(.24, .36, back);
    }
    s.baseColor = c; s.metallic = 0.; s.roughness = rough; s.normal = n; s.alpha = 1.;
}
