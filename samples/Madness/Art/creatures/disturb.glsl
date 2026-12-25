// A star of five points in the air where matter is pushed apart. instance: how old it is from 0 to 1, how strong, a number of its own, and 1 for the one between the hands.
void unlit(inout Unlit u, SurfaceInput i) {
    float r = length(i.uv), a = atan(i.uv.x, i.uv.y), k = 1.2566371, w = abs(mod(a + k * .5, k) - k * .5), age = i.instance.x, t = i.instance.z;
    float star = r * cos(w - .3141593 * 1.05) / .80, shake = noise2(vec2(a * 3. + t * 7., r * 6. - t * 19.)) - .5; star += shake * .10 * (.4 + age);
    float line = exp(-pow((star - .72) * mix(13., 7., age), 2.)), inner = exp(-pow((star - .46) * 11., 2.)) * .45, thread = pow(max(0., 1. - abs(w - .02 - .05 * shake) * 9.), 3.) * smoothstep(.95, .1, star) * .5;
    float core = i.instance.w * exp(-r * r * 26.) * 2.2, much = (line + inner + thread + core) * i.instance.y * smoothstep(1., .9, r) * pow(1. - age, 1.5);
    vec3 hue = mix(vec3(.55, 1.5, .95), vec3(1.35, .45, 1.7), clamp(star * .8 + shake * .7 + age * .4, 0., 1.)); u.color = mix(hue, vec3(1.6, 1.7, 1.5), clamp(core + line * line * .3, 0., 1.)) * much * 2.4; u.alpha = much * .12;
}
