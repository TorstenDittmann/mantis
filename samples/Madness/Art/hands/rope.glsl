// Hemp in three strands that turn around each other. It runs on over all pieces of a line: instance.x is where a piece begins, y its length, z its radius.
void surface(inout Surface s, SurfaceInput i) {
    float along = i.instance.x + i.uv.y * i.instance.y, thick = max(i.instance.z, .002), turn = i.uv.x * 3. + along / (thick * 7.5), strand = fract(turn), hump = sin(strand * 3.14159), id = floor(turn);
    float fibre = noise2(vec2(strand * 9. + id * 3.7, along * 260.)) * .5 + noise2(vec2(strand * 22., along * 90. + id)) * .5, broad = noise2(vec2(along * 9., id * .3)), far = smoothstep(.35, 1.2, fwidth(turn));
    float groove = mix(smoothstep(.0, .55, hump), .72, far); vec3 hemp = mix(vec3(.30, .215, .12), vec3(.50, .385, .235), fibre) * mix(.8, 1.1, broad);
    s.baseColor = hemp * mix(.22, 1., groove); s.metallic = 0.; s.roughness = .92; s.occlusion = mix(.35, 1., groove);
    float frost = i.instance.w, lies = smoothstep(1.05 - frost * .55, 1.35 - frost * .55, .55 * broad + .45 * (i.normal.y * .5 + .5) + .3 * fibre); s.baseColor = mix(s.baseColor, vec3(.72, .77, .83), lies * .85);
}
