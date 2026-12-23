// A sheet of mist over the land that is still closed. veil holds how far each place lies inside the three lands.
// sheet: seed, height above ground, one for the sea of clouds below the hill, opacity.
float billow(vec2 q, float t) {
    return noise2(q + vec2(t, t * .4)) * .5 + noise2(q * 2.3 - vec2(t * 1.7, t)) * .28 + noise2(q * 5.1 + t * 2.) * .14 + noise2(q * 11. - t * 3.) * .08;
}
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition());
    vec2 q = p.xz * .045 + sheet.x * 3.7;
    float t = i.time * .018;
    float body = billow(q, t);
    float cover;
    if (sheet.z > 0.) cover = smoothstep(.12, .5, body);
    else {
        vec3 inside = texture(veil, p.xz / 144. + .5).rgb;
        float open = mood.z > 2. ? mix(inside.g, inside.b, mood.z - 2.) : mix(inside.r, inside.g, mood.z - 1.);
        float edge = (open - .5) * 32. + sheet.y * .9;
        cover = smoothstep(1.5, -5.5, edge + (body - .5) * 11.) * smoothstep(.2 + .06 * sheet.y, .5 + .05 * sheet.y, body + .2);
    }
    // Billows are bright on the side of the sun and blue in their own shade.
    float slope = (billow(q - sun.xz * .22, t) - body) * 5.5;
    float light = clamp(.62 - slope * .8 + .6 * (body - .45) + .07 * sheet.y, 0., 1.);
    float behind = pow(max(dot(-i.view, sun.xyz), 0.), 5.);
    u.color = vapor.rgb * mix(vec3(.5, .59, .76), vec3(1.24, 1.17, 1.08), light) * (1. + .55 * behind);
    u.alpha = cover * sheet.w * i.color.a * smoothstep(3., 16., away);
}
