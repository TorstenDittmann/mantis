// The dark under a bowl of fire, painted on the ground. A flame as wide as its bowl leaves no edge, but lights here are points.
//   uv     x runs from the middle to the rim, y how dark it is
void unlit(inout Unlit u, SurfaceInput i) {
    float r = clamp(i.uv.x, 0., 1.); u.color = vec3(0.); u.alpha = i.uv.y * (1. - smoothstep(.40, 1., r)) * mix(1., .8, noise2(i.position.xz * 19.));
}
