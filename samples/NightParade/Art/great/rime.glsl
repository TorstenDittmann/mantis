// The coat of Satori, white as rime. The map cuts out the hairs and varies them. Vertex color: x how white (.1 to 1), y a number of the tuft, the part of z after the point how open to the light, w the way along the hair.
void surface(inout Surface s, SurfaceInput i) {
    float one = clamp(s.baseColor.r / i.color.x, 0., 1.), along = clamp(i.color.w, 0., 1.), dice = i.color.y, tone = (i.color.x - .1) / .9, deep = fract(i.color.z) / .9;
    vec3 c = mix(mix(vec3(.20, .165, .13), vec3(.38, .34, .285), one), mix(vec3(.36, .335, .295), vec3(.64, .615, .57), one), tone);
    c *= mix(vec3(.42, .34, .28), vec3(1.05), smoothstep(.0, .65, along)); c *= (.78 + .36 * dice) * mix(.45, 1.08, deep);
    s.baseColor = c; s.roughness = mix(.46, .36, tone); s.metallic = 0.; s.specular = .7; s.occlusion = mix(.35, 1., smoothstep(0., .55, along)) * mix(.55, 1., deep);
}
