// Boats and oars: pine that lies bare or below oil paint, which ice, ropes and hands have worn away.
//   uv       metres across the grain and along it. A strake of the hull tells by its place across which one it is, see BoatLook
//   color.r  0 bare wood, .5 grey paint of the inside, 1 white paint of the outside    color.g  height in the boat, (metres + .5) / 1.6
//   color.b  how much an edge has been rubbed    color.a  shade
//   instance.x  number of the boat, which chooses its name
//   mark.x  1 if the name stands at the bow, .y how much paint is left, .z width of a strake or 0    hue  colour of the outer paint
vec3 raised(vec3 n, vec3 p, float across, float down) {
    vec3 dx = dFdx(p), dy = dFdy(p), a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a);
    return normalize(abs(det) * n - sign(det) * (across * a + down * b));
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 g = i.uv;
    vec2 uv = g.yx / vec2(1.1, .275), dx = dFdx(uv), dy = dFdy(uv); vec4 c = texture(pine, uv), oil = texture(film, g.yx / .9);
    float fine = 1. - smoothstep(.004, .03, max(length(dx), length(dy))), far = 1. - smoothstep(.02, .12, max(length(dx), length(dy)));
    float big = noise2(g * vec2(2.3, .9) + 7.), mid = noise2(g * vec2(9., 3.1)), streak = noise2(g * vec2(55., 2.2)), tiny = noise2(g * vec2(170., 42.));
    float high = i.color.g * 1.6 - .5, line = high - .10 + (mid - .5) * .07, outside = smoothstep(.75, .95, i.color.r), painted = step(.3, i.color.r);

    // ---- What is left of the paint. It goes from edges first, along the grain, and where ice scrapes the side.
    float scrape = outside * smoothstep(.20, .02, abs(high - .16)) * (.12 + .3 * streak), wear = big * .42 + mid * .26 + streak * .34 + tiny * .10 * fine + i.color.b * .38 + c.a * .14 + scrape;
    float level = mix(.62, mark.y, outside) - wear, coat = smoothstep(0., .025 + .05 * (1. - fine), level) * painted * smoothstep(.25, .45, oil.a);
    vec3 wood = c.rgb * mix(vec3(.62, .60, .58), vec3(.98, .90, .80), big) * (.72 + .5 * mid);
    vec3 paint = mix(vec3(.29, .315, .31), hue.rgb, outside) * oil.rgb / .74; paint *= mix(1., .80 + .3 * big, .8) * (1. - .30 * smoothstep(.06, .0, level) * fine) * (1. - .35 * smoothstep(.25, .75, streak) * smoothstep(.12, 0., level));
    // Red lead below the water, with a hand-drawn edge.
    paint = mix(paint, vec3(.155, .040, .026) * (.6 + .8 * big), outside * smoothstep(.012, -.012, high - .115 - (noise2(vec2(g.y * 1.7, 3.)) - .5) * .02));
    // Her name goes over the seventh and the eighth strake. Strake k is row 5k to port and 5k + 3 to starboard.
    if (mark.x > .5) {
        float row = floor(g.x / mark.z), star = step(2.5, mod(row, 5.)), k = floor(row / 5.), z = g.y - k * 1.7 - (star * 2. - 1.), along = (-z / 4.3 - .50) / .36; vec2 at = vec2(mix(1. - along, along, star), (k - 6. + fract(g.x / mark.z)) * .5);
        if (k > 5.5 && k < 7.5 && at.x > 0. && at.x < 1.) { float ink = smoothstep(.44, .56, textureGrad(names, vec2(at.x, (i.instance.x + 1. - at.y) * .25), dFdx(g.y) * vec2(.646, 0.), dFdy(g.y) * vec2(.646, 0.)).r); paint = mix(paint, vec3(.020, .024, .032) * (1. + mid), ink * .96); }
    }
    vec3 base = mix(wood, paint, coat); float rough = mix(mix(.70, .92, c.a), .42 + .25 * mid, coat), metal = 0.;

    // ---- Copper rivets hold each strake to the one below, and weep a little.
    vec3 n = i.normal; float bump = (texture(pine, uv + dx).a - c.a) * .0022 * mix(1., .25, coat), bump2 = (texture(pine, uv + dy).a - c.a) * .0022 * mix(1., .25, coat); float skin = coat * .0007; bump += dFdx(skin); bump2 += dFdy(skin);
    if (mark.z > 0. && painted > .5) {
        vec2 at = vec2((fract(g.x / mark.z) - .10) * mark.z, (fract(g.y / .21) - .5) * .21); float d = length(at), head = smoothstep(.0085, .0065, d) * far; base = mix(base, mix(vec3(.16, .075, .04), vec3(.13, .25, .20), mid), head * (1. - coat * .55)); rough = mix(rough, .45, head);
        base *= 1. - .35 * smoothstep(.013, .008, d) * (1. - head) * far; float weep = smoothstep(.010, .0, abs(at.y + (tiny - .5) * .006)) * smoothstep(-.10, -.005, at.x) * step(at.x, 0.); base *= 1. - vec3(.25, .33, .36) * weep * mid * outside;
        float swell = -.0016 * smoothstep(.0085, .0, d); bump -= dFdx(swell) * fine; bump2 -= dFdy(swell) * fine;
    }
    n = raised(n, i.position, bump * fine, bump2 * fine);

    // ---- The sea
    float wet = smoothstep(.09, -.05, line), damp = smoothstep(.42, .0, line + (streak - .5) * .22) * .6; base *= mix(vec3(1.), mix(vec3(.62), vec3(.30, .36, .31), wet), max(wet, damp * (1. - .5 * coat))); rough = mix(rough, .20, max(wet, damp * .7));
    float rime = smoothstep(.55, .9, i.normal.y + (big - .5) * .7 + (tiny - .5) * .4) * (1. - wet) * smoothstep(.35, .7, big * .6 + mid * .5) * step(.4, high) * mark.w; base = mix(base, vec3(.80, .84, .89), rime); rough = mix(rough, .8, rime);
    s.baseColor = base * i.color.a; s.roughness = rough; s.metallic = metal; s.normal = normalize(mix(n, i.normal, rime * .7)); s.occlusion *= i.color.a * mix(1., .6 + .4 * c.a, fine * (1. - coat));
    s.alpha = 1.; // The shade is no transparency.
}
