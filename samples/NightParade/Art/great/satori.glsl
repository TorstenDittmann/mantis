// The skin of Satori, painted: a face red from the cold, and dark hands and shins. Vertex color: x how much blood stands in it (below 0: no face, but hands and feet), y how open to the light, z what it is, w how much hair grows over it, or below 0 the wet inside of the lips.
//   0 skin, 1 nail, 2 blind eye, 3 tooth, 5 tongue, 6 moss
//= HAND vec4(.6, 3., .45, .12) HOLD .12
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.z + .5), open = clamp(i.color.y, 0., 1.), up = smoothstep(-.5, .9, normalize(i.normal).y), big = noise2(i.uv * 38.); vec3 c; float rough = .65; s.metallic = 0.; s.scatter = vec3(0.);
    if (kind > 5.5) { c = mix(vec3(.022, .050, .012), vec3(.210, .330, .070), .6 * i.color.x + .4 * i.color.y); rough = .9; open = 1.; }
    else if (kind > 4.5) { c = mix(vec3(.120, .030, .040), vec3(.340, .110, .105), i.color.y); rough = .3; }
    else if (kind > 2.5) { c = mix(vec3(.170, .095, .045), vec3(.680, .580, .390), smoothstep(.02, .6, i.color.x)); rough = .33; open = 1.; }
    else if (kind > 1.5) {
        // A veil lies over the eyes. They have no pupil and are a little lighter than the evening.
        vec2 e = i.color.xy * 2. - 1.; float r = i.color.w < 0. ? 1. : length(e), veil = 1. - smoothstep(.60, .70, r); vec3 light = mix(vec3(.86, .93, .90), vec3(.42, .56, .60), smoothstep(.1, .6, r)); c = mix(vec3(.030, .020, .030), light, veil); s.emissive += light * veil * .22; rough = .10; open = 1.;
    } else if (kind > .5) { c = mix(vec3(.060, .050, .058), vec3(.190, .160, .145), i.color.x * .5 + .4 * up); rough = .35; }
    else {
        vec3 dark = mix(vec3(.052, .040, .058), vec3(.225, .165, .170), .30 * big + .75 * up * open), red = mix(mix(vec3(.085, .014, .034), vec3(.235, .048, .054), smoothstep(.10, .65, open)), vec3(.400, .120, .098), smoothstep(.55, 1., open) * up * .8);
        red = mix(red, vec3(.360, .020, .030), smoothstep(.35, .75, i.color.x) * open); c = mix(red, dark, smoothstep(.0, -.2, i.color.x)); c = mix(c, mix(vec3(.130, .120, .165), vec3(.420, .410, .450), up * open), clamp(i.color.w, 0., 1.));
        float wet = smoothstep(.15, .7, -i.color.w); c = mix(c, vec3(.180, .040, .055) * mix(.25, 1., open), wet); rough = mix(.62, .30, wet);
    }
    s.baseColor = c * (kind < .5 ? mix(vec3(.42, .36, .50), vec3(1.), smoothstep(0., .6, open)) : vec3(1.)); s.roughness = rough; s.occlusion = mix(.40, 1., open); s.snow = 0.; s.alpha = 1.;
}
