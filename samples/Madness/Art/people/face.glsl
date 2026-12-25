// A sculpted face of our own, see sculpt.py. The relief holds the slope along u and v and the roughness. The vertex's red is shade, green is cold skin, blue is where a beard grows,
// and no alpha means that hair grows on the head there. The sheet says which part of the
// unwrapping the pictures hold: left, top, width and height. The instance's w is the frost, and one more for the dead.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    // Each way for itself, because the picture is stretched differently along u and v.
    return normalize(n - normalize(u + 1e-12) * slope.x - normalize(v + 1e-12) * slope.y);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = (i.uv - sheet.xy) / sheet.zw;
    vec3 color = texture(portrait, p).rgb, shape = texture(relief, p).rgb;
    float open = i.color.r, stubble = i.color.b;
    float hairs = noise2(i.uv * vec2(900., 2600.)) * .6 + noise2(i.uv * 1700.) * .4;
    // Weeks without a warm day: whoever has pale skin is paler here than in the summer that the picture was painted for. The blood in it stays.
    float blood = clamp((color.r / max(color.g, .01) - 1.75) * 1.4, 0., 1.);
    color = mix(color * 1.45, color * mix(vec3(1.34, 1.52, 1.62), vec3(1.30, 1.42, 1.48), blood), smoothstep(.07, .18, dot(color, vec3(.3, .6, .1))));
    // Green is where the frost bites first: the tip of the nose, the cheeks and the ears.
    color = mix(color, color * vec3(1.06, .60, .58), i.color.g * .32);
    color *= look.rgb;
    // Skin between the hairs of a beard is dark with roots, and so is the head below its hair.
    color = mix(color, beard.rgb, stubble * beard.w * mix(.45, 1., smoothstep(.35, .7, hairs)));
    float scalp = smoothstep(.25, 1.1, (1. - i.color.a) * 1.3 - .38 * noise2(i.uv * vec2(700., 2100.)));
    color = mix(color, mix(color * .5, beard.rgb * mix(.6, 1.1, hairs), .6), scalp * .9);
    // Closer than the picture can show: the net of lines in skin.
    float near = 1. - smoothstep(.35, 1.2, distance(i.position, cameraPosition()));
    const float e = .00011;
    float h = noise2(i.uv * 4100.) + .5 * noise2(i.uv * 8300. + 3.);
    vec2 tiny = vec2(noise2((i.uv + vec2(e, 0.)) * 4100.) + .5 * noise2((i.uv + vec2(e, 0.)) * 8300. + 3.) - h, noise2((i.uv + vec2(0., e)) * 4100.) + .5 * noise2((i.uv + vec2(0., e)) * 8300. + 3.) - h);
    s.normal = bent(i.normal, i.position, i.uv, (shape.rg - .5) * 3. * look.w + tiny * .16 * near);
    float frost = min(i.instance.w, 1.), dead = clamp(i.instance.w - 1., 0., 1.);
    // No blood is left in a dead face, and snow does not melt on it.
    color = mix(color, vec3(dot(color, vec3(.3, .5, .2))) * vec3(.86, .98, 1.12) + .035, dead * .85);
    float rime = frost * smoothstep(.55, .95, hairs * .6 + stubble * .35 + max(0., i.normal.y) * .3) * (stubble * .8 + .12);
    rime = max(rime, dead * smoothstep(.62, .95, noise2(i.uv * 90.) * .35 + noise2(i.uv * 900.) * .25 + max(0., i.normal.y) * .75 + .10) * .9);
    s.baseColor = mix(color, vec3(.80, .84, .88), rime);
    s.roughness = mix(clamp(shape.b + .06 * h - .04, .12, 1.), .8, max(rime, scalp * .7));
    s.metallic = 0.;
    s.occlusion = mix(.62, 1., open);
    // The picture of a head has no place for the inside of his mouth, which lies beside it. It is wet, red and darker the deeper it goes.
    if (sheet.x > .5 && i.uv.x < .5) {
        float deep = clamp((i.uv.x - .1) / .15, 0., 1.);
        s.baseColor = vec3(.20, .038, .032) * mix(1., .3, deep);
        s.roughness = mix(.4, .8, deep);
        s.occlusion = mix(.45, .08, deep);
        s.normal = i.normal;
    }
}
