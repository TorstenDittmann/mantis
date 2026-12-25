// The wiry cilia on an Old One's head. They split light like the edge of a beetle's wing: the color runs with the angle of the eye.
// The vertex color holds a number for the wire in y, its brightness in z and the way along it in w.
void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.; float phase = i.color.y * 1.1 + i.color.w * .75 + 1.4 * abs(dot(normalize(i.normal), i.view));
    vec3 bright = .5 + .5 * cos(6.2832 * (phase + vec3(0., .36, .68)));
    vec3 c = mix(vec3(.10, .085, .05), bright * bright, .30 + .70 * smoothstep(.05, .7, i.color.w)) * (.25 + .75 * i.color.z);
    float grey = dot(c, vec3(.3, .5, .2)); c = mix(vec3(grey), c, .82);
    s.baseColor = c * mix(.35, 1., smoothstep(0., .3, i.color.w)); s.roughness = .24; s.metallic = 0.;
    // Far away a wire is thinner than a point of the picture, and there it only tints the star.
    float px = max(length(dFdx(i.position)), length(dFdy(i.position))), melt = smoothstep(.0008, .0042, px); s.baseColor = mix(s.baseColor * .62, vec3(.105, .080, .046), melt * .9); s.roughness = mix(.34, .9, melt); s.specular = 1. - .85 * melt;
    float ice = clamp(i.instance.x, 0., 1.); s.baseColor = mix(s.baseColor, vec3(.75, .8, .85), ice * .85); s.roughness = mix(s.roughness, .6, ice);
}
