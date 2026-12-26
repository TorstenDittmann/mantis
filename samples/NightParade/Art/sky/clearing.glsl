// The strip of light under the clouds of a rainy day, painted in long flat strokes.   uv: x once round the horizon, y up from it   instance: rgb the light, w how much of it is there, and 2 more for the low blue haze of a night
void unlit(inout Unlit u, SurfaceInput i) {
    // It is widest on one side of the sky and runs out toward the other. Whole times round, so there is no seam.
    float side = .5 + .5 * cos(6.2832 * i.uv.x), high = i.uv.y;
    float row = floor(high * 13.), shift = fract(sin(row * 91.7) * 437.5), along = i.uv.x * 34. + shift * 9., piece = floor(along);
    float dice = fract(sin(mod(piece, 34.) * 57.3 + row * 131.9) * 917.3), tone = fract(dice * 17.3);
    bool late = i.instance.w > 1.5; float reach = late ? .14 + .30 * dice : mix(.22, .92, side) * (.62 + .60 * dice);
    float there = smoothstep(reach + .015, reach - .015, (row + .5 + .5 * sin(along * 6.2832) * .3) / 13.);
    // Gold at the bottom, then the green of thin air, then the blue of the clouds above.
    vec3 light = mix(vec3(1.34, 1.02, .62), vec3(.92, 1.10, .86), smoothstep(.08, .45, high + .12 * (tone - .5)));
    light = mix(light, vec3(.74, .92, 1.10), smoothstep(.45, .95, high));
    // At the bottom the strokes end one by one, each at a height of its own.
    there *= smoothstep(.0, .012, high - .05 * fract(dice * 31.7));
    if (late) { u.color = mix(vec3(.80, .98, 1.45), vec3(.60, .85, 1.50), high * 2.) * (.88 + .24 * tone) * i.instance.rgb; u.alpha = (i.instance.w - 2.) * there * mix(.85, .15, smoothstep(.04, .42, high)); return; }
    u.color = light * (.90 + .20 * tone) * i.instance.rgb; u.alpha = i.instance.w * there * mix(.92, .55, high);
}
