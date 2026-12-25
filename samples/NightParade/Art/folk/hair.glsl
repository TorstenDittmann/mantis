// Single hairs. Red is a number for the hair, and along runs from the root to the tip. She has gone grey one hair at a time.
void surface(inout Surface s, SurfaceInput i) {
    float one = i.color.r, along = i.uv.y;
    vec3 c = tone.rgb * mix(.55, 1.6, fract(one * 7.7));
    // Grey comes in bands, thicker at the temples, and no hair is all the way white or black.
    float old = smoothstep(.95, 1.25, fract(one * 57.3) * .75 + i.color.g * .55 + grey.w - .1) * .9;
    old *= mix(1., .45, smoothstep(.1, .8, along) * step(.5, fract(one * 13.1)));
    c = mix(c, grey.rgb * mix(.7, 1.25, fract(one * 31.1)), old);
    s.baseColor = c;
    s.roughness = tone.w + .1 * old;
}
