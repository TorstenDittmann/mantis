// The skin, eyes, nose, mouth and collar of a dog. Vertex color: x red of the coat, y black tips, z what it is, w 0 at the dark rim of eyes and lips.
//   instance: x the coat, y how wet it is, z blood, w the bristling back
void surface(inout Surface s, SurfaceInput i) {
    float t = floor(i.color.z + .5); vec3 n = normalize(i.normal);
    if (dot(n, i.view) < 0.) n = -n;
    vec3 c = mix(vec3(.46, .405, .325), vec3(.28, .125, .046), clamp(i.color.x, 0., 1.)); float rough = .8;
    float rim = clamp(i.color.w, 0., 1.);
    c = mix(vec3(.010, .008, .008), c, smoothstep(.15, .85, rim)); rough = mix(.30, .8, rim);
    s.scatter = vec3(0.);
    if (t > 7.5) {
        // A strip of cedar with a circle of ink on it.
        vec2 e = i.color.xy; c = vec3(.36, .22, .115) * (.75 + .4 * noise2(e * vec2(26., 3.))); rough = .6;
        vec2 o = (e - .5) * vec2(1., 1.6); float around = atan(o.y, o.x) / 6.2832 + .5, ink = smoothstep(.10 - .05 * around, .05 - .04 * around, abs(length(o) - .32)) * step(.06, around);
        c = mix(c, vec3(.012), clamp(ink, 0., 1.) * .9);
    }
    else if (t > 6.5) { c = vec3(.40, .022, .012) * (.65 + .5 * noise2(i.uv * vec2(9., 2100.))); rough = .75; }
    else if (t > 5.5) { c = vec3(.035, .026, .022); rough = .38; }
    else if (t > 4.5) { c = vec3(.085, .022, .022); rough = .30; }
    else if (t > 3.5) { c = vec3(.66, .61, .50); rough = .22; }
    else if (t > 2.5) { c = vec3(.40, .115, .105) * (.85 + .3 * noise2(i.uv * vec2(60., 90.))); rough = .30; s.scatter = vec3(.35, .1, .08); }
    else if (t > 1.5) {
        // Brown iris with a dark ring, a round pupil, and hardly any white.
        vec2 e = i.color.xy * 2. - 1.; float r = length(e), way = atan(e.y, e.x);
        vec3 iris = mix(vec3(.070, .027, .010), vec3(.026, .010, .005), smoothstep(.30, .62, r)) * (.6 + .8 * noise2(vec2(way * 11., r * 4.)));
        c = mix(vec3(.0015), iris, smoothstep(.30, .345, r)); c = mix(c, vec3(.006, .004, .003), smoothstep(.60, .68, r)); c = mix(c, vec3(.16, .13, .11), smoothstep(.76, .86, r));
        if (i.color.w < .5) c = vec3(.1, .02, .02);
        rough = .045;
    }
    else if (t > .5) { float grain = noise2(i.uv * 620.); c = vec3(.014, .012, .012) * (.6 + .8 * grain); rough = .28 + .2 * grain; }
    s.baseColor = c; s.roughness = rough; s.metallic = 0.; s.normal = n; s.occlusion = 1.;
}
