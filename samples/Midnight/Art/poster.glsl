void surface(inout Surface s, SurfaceInput i) {
    vec3 ink = texture(sheet, i.uv).rgb;
    s.baseColor = .4 * ink;
    s.roughness = .36;
    s.emissive = ink * ink * (i.color.r * 3. * exposure.x);
}
