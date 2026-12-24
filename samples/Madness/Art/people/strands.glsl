// Single hairs of fur trim and beards. Red is a number for the hair and green is how much rime it holds at its tip.
void surface(inout Surface s, SurfaceInput i) {
    float strand = i.color.r, along = i.uv.y;
    vec3 c = mix(tone.rgb * .45, tone.rgb * 1.7, strand * strand) * mix(.55, 1.35, along);
    // Wolf and wolverine are banded: pale just before the dark tip.
    c = mix(c, tips.rgb, tips.w * smoothstep(.35, .62, along) * (1. - smoothstep(.80, .97, along)) * smoothstep(.2, .6, fract(strand * 7.3)));
    float ice = i.instance.w * i.color.g; float white = smoothstep(1. - ice, 1.35 - ice, along * .75 + fract(strand * 13.7) * .6);
    s.baseColor = mix(c, vec3(.80, .84, .89), white);
    s.roughness = mix(tone.w, .75, white);
}
