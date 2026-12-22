// A chapel window seen from outside, with candles somewhere behind it. Leaded panes, a border and roundels, and some panes gone.
//   uv      metres from the middle of the sill
//   vertex color  x light behind the pane, z a number for the window
//   lead    rgb of the light behind the glass, strength
//   span    middle of a light from the mullion, half its width, height of a roundel, share of panes that are gone
void surface(inout Surface s, SurfaceInput i) {
    vec2 u = i.uv; float blur = fwidth(u.x) + fwidth(u.y), number = floor(i.color.z * 97. + .5) * .17; vec2 q = vec2(abs(u.x) - span.x, u.y);
    vec3 amber = vec3(1., .40, .08), straw = vec3(1., .58, .20), ruby = vec3(.74, .016, .010), sea = vec3(.10, .15, .22), pane; float cut, h;
    // Diamonds of pale glass.
    vec2 d = vec2(q.x * 1.45 + q.y, q.x * 1.45 - q.y) * 3.9, c = floor(d), f = min(fract(d), 1. - fract(d)); cut = min(f.x, f.y) / 5.; h = hash21(c + number);
    pane = mix(straw, amber, h); if (h > .93) pane = ruby; else if (h > .86) pane = sea; float tone = .40 + .70 * hash21(c * 1.7 + 5. + number);
    // A border of long red and blue strips.
    float side = span.y - abs(q.x); if (side < .15) { float row = floor(u.y / .34); vec2 b = vec2(side, min(fract(u.y / .34), 1. - fract(u.y / .34)) * .34); cut = min(min(b.x, .15 - b.x), b.y); h = hash21(vec2(row, sign(q.x) + sign(u.x) * 3.) + number); pane = h > .35 ? ruby : h > .2 ? sea : amber * .6; tone = .45 + .5 * h; c = vec2(row, 40. + sign(q.x)); }
    // Roundels: a red rose with five petals in a golden ring.
    vec2 o = vec2(q.x, mod(q.y + .5 * span.z, span.z) - .5 * span.z); float r = length(o), turn = atan(o.x, o.y), petal = .125 + .045 * cos(turn * 5.);
    if (r < .33) { float ring = floor((turn + 3.1416) / .5236); vec2 e = vec2(abs(fract((turn + 3.1416) / .5236) - .5) * -r * .52 + r * .26, 0.); if (r > .25) { pane = amber; cut = min(min(.33 - r, r - .25), e.x); tone = .8 + .5 * hash21(vec2(ring, floor(q.y / span.z)) + number); } else if (r > petal) { pane = sea * .7; cut = min(.25 - r, r - petal); tone = .8; } else if (r > .045) { pane = ruby; cut = min(petal - r, r - .045); cut = min(cut, abs(sin(turn * 2.5)) * r * .4); tone = 1.3; } else { pane = straw; cut = .045 - r; tone = 1.4; } c = vec2(floor(q.y / span.z), 90. + ring * step(.25, r)); }
    float lead4 = 1. - smoothstep(.007, .011 + blur, cut); lead4 *= clamp(.03 / blur, 0., 1.);
    // Stones and years have taken some panes, most of them close together.
    float gone = step(1. - span.w, hash21(c * 3.1 + 11. + number) * .55 + .45 * smoothstep(.35, .75, noise2(u * 1.1 + number)));
    float dirt = .16 + 1.1 * smoothstep(.25, .8, noise2(u * vec2(2.3, 1.1) + number)) * (.6 + .6 * noise2(u * 23.)), wave = .8 + .4 * noise2(u * 31. + c);
    // The candles stand low, so the light sinks away toward the peak, and it lies in pools.
    float pool = i.color.x * (.35 + 1.1 * exp(-.42 * max(u.y - .4, 0.))) * (.55 + .9 * noise2(u * vec2(.9, .5) + 3.1 + number));
    s.emissive = pane * tone * dirt * wave * pool * lead.rgb * lead.w * (1. - lead4) * (1. - gone) + lead.rgb * vec3(1., .55, .22) * lead.w * .10 * pool * gone * (1. - lead4);
    s.baseColor = mix(pane * .03 + .008, vec3(.03, .032, .036), lead4) * (1. - .8 * gone); s.metallic = 0.; s.roughness = mix(.16, .6, max(lead4, gone)); s.alpha = 1.; s.occlusion = 1. - .8 * gone * (1. - lead4);
    vec3 n = normalize(i.normal); s.normal = normalize(n + (1. - lead4) * .06 * vec3(noise2(u * 9. + c) - .5, noise2(u.yx * 9. + c) - .5, 0.));
}
