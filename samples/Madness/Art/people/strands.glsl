// Single hairs of fur trim and beards. Red is a number for the hair and green is how much rime it holds at its tip. Blue is 1 for a whole lock, whose hairs are drawn.
void surface(inout Surface s, SurfaceInput i) {
    float strand = i.color.r, along = i.uv.y;
    float strandy = mix(strand, .35 + .3 * strand, i.color.b);
    vec3 c = mix(tone.rgb * .45, tone.rgb * 1.7, strandy * strandy) * mix(.55, 1.35, along);
    float line = noise2(vec2(i.uv.x * 11. + strand * 91., along * 1.6)) * .6 + noise2(vec2(i.uv.x * 26. + strand * 37., along * 3.)) * .4;
    c *= mix(1., .35 + 1.25 * line, i.color.b);
    // A man's hair greys one by one.
    c = mix(c, grey.rgb * mix(.7, 1.2, strand), mix(step(1. - grey.w, fract(strand * 57.3)), smoothstep(.55, .75, noise2(vec2(i.uv.x * 17. + strand * 53., along))) * grey.w * 2., i.color.b));
    // Wolf and wolverine are banded: pale just before the dark tip.
    c = mix(c, tips.rgb, tips.w * smoothstep(.35, .62, along) * (1. - smoothstep(.80, .97, along)) * smoothstep(.2, .6, fract(strand * 7.3)));
    float ice = min(i.instance.w, 1.) * i.color.g; float white = smoothstep(1. - ice, 1.35 - ice, along * .75 + fract(strand * 13.7) * .6);
    s.baseColor = mix(c, vec3(.80, .84, .89), white);
    // Far away a lock is as dull as the many hairs in it are together, or it would sparkle.
    s.roughness = mix(mix(tone.w, .92, i.color.b), .92, white);
}
