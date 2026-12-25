// One puff of breath. instance: its age from 0 to 1, how much it is, and a number of its own. lampat and lampway: the torch, as in mist.glsl, and in lampway.w how much of the sun gets here.
void unlit(inout Unlit u, SurfaceInput i) {
    float r = length(i.uv), age = i.instance.x; vec2 q = i.uv * 1.5 + i.instance.z * 37.; float a = noise2(q + age * .8), b = noise2(q * 2.7 + a * 1.8 - age), c = noise2(q * 6.1 + b * 2.);
    float body = smoothstep(1., .15, r + (a * .5 + b * .34 + c * .16 - .5) * .9) * smoothstep(1., .75, r), far = distance(i.position, cameraPosition());
    float much = body * i.instance.y * .40 * pow(1. - age, 1.4) * smoothstep(0., .05, age) * smoothstep(0., .12, sceneDistance(i.screen) - far);
    vec3 to = i.position - lampat.xyz; float far2 = max(dot(to, to), .35), aim = dot(to, lampway.xyz) / sqrt(far2), toward = max(-dot(i.view, sunward.xyz), 0.);
    vec3 light = skylight.rgb * .95 + sunshine.rgb * lampway.w * (.18 + .9 * pow(toward, 5.)) + vec3(1., .80, .56) * lampat.w * min(520. * smoothstep(.943, 1., aim) + 60. * smoothstep(.5, 1., aim), 200.) / far2 * .045;
    u.color = light * much; u.alpha = much;
}
