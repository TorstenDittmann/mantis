// A flag of snow behind a peak. uv.x runs down the wind and uv.y across. instance: a number of its own, its length, the speed of the wind.
void unlit(inout Unlit u, SurfaceInput i) {
    float x = i.uv.x, y = i.uv.y * 2. - 1., run = i.instance.y, own = i.instance.x * 61., t = i.time * i.instance.z * 2.2 / run; vec2 q = vec2(x - t, y * .5);
    // It leaves the peak as a thin blade and wavers more the further it flies.
    float slow = noise2(vec2(q.x * 3.1 + own, q.y * 1.4)), wave = (slow - .5) * 1.5 * x, open = mix(.10, .72, pow(x, .7)), off = (y - wave - .12 * x) / open;
    float a = noise2(vec2(q.x * 7. + own, off * 1.6 + slow * 2.)), b = noise2(vec2(q.x * 17. + own, off * 4.2 + a * 2.6)), c = noise2(vec2(q.x * 43., off * 9. + b * 3.));
    float body = exp(-off * off * (off > 0. ? 3.2 : 5.5)) * smoothstep(.22 + .34 * x, .92, a * .46 + b * .34 + c * .2 + .34 * (1. - x));
    float much = clamp(body * 2.3 * smoothstep(0., .015, x) * pow(1. - x, 1.3), 0., 1.) * smoothstep(1., .85, abs(y)) * smoothstep(0., 60., sceneDistance(i.screen) - distance(i.position, cameraPosition()) + 20.);
    float toward = max(-dot(i.view, sunward.xyz), 0.); vec3 light = skylight.rgb * .8 + sunshine.rgb * (.24 + .8 * pow(toward, 6.)) * mix(1., .6, body);
    u.color = light * much * .9; u.alpha = much * .9;
}
