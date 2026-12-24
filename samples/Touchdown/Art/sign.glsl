// Painted and neon signs from one sheet. data: rectangle on the sheet. instance: brightness and flicker.
void surface(inout Surface s, SurfaceInput i) {
    int side = int(i.color.w + .5);
    vec2 uv = i.uv;
    vec4 g = texture(grunge, i.position.xy * .31 + i.position.zz * .31);
    if (side == 4 || side == 5) {
        vec2 f = side == 4 ? uv : vec2(1. - uv.x, uv.y);
        vec2 at = i.data.xy + f * i.data.zw;
        vec3 c = texture(letters, at).rgb;
        s.baseColor = mix(c, c * vec3(.45, .38, .30), smoothstep(.4, .9, g.g) * .7);
        vec3 tube = texture(tubes, at).rgb;
        s.emissive = tube * tube * i.instance.x * soaked.w * 7. * sort.x;
    } else s.baseColor = vec3(.10, .10, .11) * (.6 + g.r);
    s.metallic = 0.;
    s.roughness = mix(.35, .75, g.r);
    s.alpha = 1.;
}
