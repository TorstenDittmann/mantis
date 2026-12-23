// A sheet of mist over the land that is still closed. veil holds how far each place lies inside the three lands.
// sheet: seed, height above ground, one for the sea of clouds below the hill, opacity.
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 p = i.position;
    vec2 q = p.xz * .045 + sheet.x * 3.7;
    float t = i.time * .018;
    float body = noise2(q + vec2(t, t * .4)) * .55 + noise2(q * 2.3 - vec2(t * 1.7, t)) * .3 + noise2(q * 5.7 + t * 2.) * .15;
    float cover;
    if (sheet.z > 0.) cover = smoothstep(.12, .5, body);
    else {
        vec3 inside = texture(veil, p.xz / 144. + .5).rgb;
        float open = mood.z > 2. ? mix(inside.g, inside.b, mood.z - 2.) : mix(inside.r, inside.g, mood.z - 1.);
        float edge = (open - .5) * 32. + sheet.y * .9;
        cover = smoothstep(1.5, -5.5, edge + (body - .5) * 9.) * smoothstep(.1, .5, body + .22);
    }
    float light = .8 + .5 * (noise2(q + vec2(t + .25, t * .4 - .2)) - body) + .16 * sheet.y;
    u.color = vapor.rgb * clamp(light, .55, 1.25);
    u.alpha = cover * sheet.w * smoothstep(3., 16., distance(p, cameraPosition()));
}
