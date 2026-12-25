// Hair by hair: red says how pale a hair is, green how far along it the place lies.
void surface(inout Surface s, SurfaceInput i) {
    vec3 c = mix(deep.rgb, pale.rgb, smoothstep(pale.w - .22, pale.w + .22, i.color.r));
    s.baseColor = c * mix(.75, 1.08, i.color.g) * (.8 + .4 * fract(i.color.r * 7.3));
    s.roughness = deep.w;
}
