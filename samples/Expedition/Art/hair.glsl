// Strands differ a little in color, and the sun has bleached their ends.
void surface(inout Surface s, SurfaceInput i) {
    float strand = i.color.r;
    s.baseColor = mix(tone.rgb * .6, tone.rgb * 1.5, strand) * mix(.75, 1.35, i.uv.y);
    s.roughness = tone.w;
}
