// The way of a throw: soft beads in the air, and a broken ring where it comes down.
// instance: its color, and how much of it is there. rimmed.x: 0 for a bead, 1 for the ring.
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = i.uv * 2. - 1.; float far = length(p), a;
    if (rimmed.x < .5) a = smoothstep(1., .35, far); else {
        float turn = atan(p.y, p.x) + i.time * .5, gaps = smoothstep(.10, .22, abs(fract(turn * 6. / 6.2832) - .5) * 2.), wide = .10;
        a = smoothstep(wide, wide * .35, abs(far - .82)) * gaps + .05 * smoothstep(.82, .2, far);
    }
    a *= i.instance.a; float light = dot(skylight.rgb, vec3(.33)) * .9 + dot(sunshine.rgb, vec3(.33)) * .02 + .02; u.color = i.instance.rgb * light * a; u.alpha = a * .7;
}
