// An Old One as a slab of clear ice shows it: dark, with light along its edges. The body stands behind the slab like a second one, and only what is
// seen through the slab is drawn. pane: x, z of the middle of its face, and the way it looks. stand: its foot, half as wide, how high, how clear.
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 eye = cameraPosition(), way = i.position - eye; vec2 out_ = pane.zw; float to = dot(eye.xz - pane.xy, out_), back = dot(i.position.xz - pane.xy, out_);
    if (to < .02 || back > -.02) discard;
    vec3 at = eye + way * (to / (to - back)); float side = dot(at.xz - pane.xy, vec2(-out_.y, out_.x)), up = at.y - stand.x, ragged = .10 * noise2(vec2(side, up) * 3.) + .04 * noise2(vec2(side, up) * 11.);
    if (abs(side) > stand.y - ragged || up > stand.z - ragged || up < 0.) discard;
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float t = floor(i.color.x + .5), rim = pow(1. - clamp(dot(n, i.view), 0., 1.), 2.4), sky = .5 + .5 * n.y;
    vec3 hide = t > 1.5 && t < 2.5 ? vec3(.30, .17, .09) : t > .5 && t < 1.5 ? vec3(.14, .15, .14) : vec3(.062, .072, .074); float skin = .7 + .6 * noise2(i.uv * vec2(31., 12.));
    vec3 c = hide * skin * (1.4 + 9. * sky * sky) + vec3(1.5, 1.95, 2.1) * rim * (.25 + .9 * sky);
    if (t > 5.5 && t < 6.5) c = vec3(9., .30, .12);
    // The ice between has layers, and takes the more the deeper one looks.
    float layer = noise2(vec2(side * 1.3, up * 5.)) * .5 + .5 * noise2(vec2(side * 7. + up, up * 2.)); u.color = mix(c, vec3(.07, .15, .17), .06 + .30 * layer + .15 * smoothstep(1., 5., -back)) * stand.w; u.alpha = 1.;
}
