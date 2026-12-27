// The moon as it lies on still water: a pale disc in three flat tones, cut into strokes by the waves, and a ring of light round it.   uv: -1 to 1 across it
// instance: x how far the night has come, y the light of all, z the seconds, w a number of its own
void unlit(inout Unlit u, SurfaceInput i) {
    float t = i.instance.z, dice = i.instance.w * 7.3; vec2 p = i.uv;
    // Waves push whole strokes of it to one side, more so toward its edge.
    float row = floor(p.y * 11. + .5 * sin(p.x * 5. + dice)), push = sin(row * 2.4 + t * 1.3 + dice) * .5 + sin(row * 5.1 - t * .8) * .5;
    p.x += push * (.025 + .06 * p.y * p.y); float far = length(p), a = atan(p.y, p.x), rough = .02 * sin(7. * a + dice) + .012 * sin(15. * a - dice), thin = max(fwidth(far), .008);
    float disc = smoothstep(.56 + thin, .56 - thin, far + rough), heart = smoothstep(.36 + thin, .36 - thin, length(p - vec2(-.10, .08)) + rough * 2.);
    // The old spots in which people here see a hare that pounds rice.
    float spots = smoothstep(.17, .15, length((p - vec2(.13, -.05)) * vec2(1., 1.5))) + smoothstep(.10, .085, length(p - vec2(.02, .20))) + smoothstep(.09, .075, length((p - vec2(.27, .16)) * vec2(1.7, 1.)));
    float ring = smoothstep(.94, .90, far + rough * 2.) * smoothstep(.72, .76, far) * step(.0, sin(row * 3.7 + dice) + .35);
    vec3 tone = mix(vec3(.42, .60, .95), vec3(.80, .93, 1.12), heart) * (1. - .5 * min(spots, 1.));
    u.color = (tone * disc + vec3(.16, .27, .55) * ring * .45 + vec3(.10, .17, .38) * .30 * smoothstep(1., .5, far)) * i.instance.y; u.alpha = i.instance.x;
}
