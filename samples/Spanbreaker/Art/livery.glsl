// Repaint the film's red bike and leathers for a rival. Only the red parts take the instance color, so the rubber,
// steel, carbon and stripes keep their own.
void surface(inout Surface s, SurfaceInput i) {
    vec3 c = s.baseColor;
    float high = max(c.g,c.b);
    float red = smoothstep(.3,.62,(c.r-high)/max(c.r,.002));
    float shade = c.r-.55*high;
    s.baseColor = mix(c,i.instance.rgb*min(1.,shade*1.35+.012),red);
    s.emissive += i.instance.rgb*red*shade*.05;
}
