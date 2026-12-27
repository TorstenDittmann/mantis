// The coat of Satori, painted: white that is blue and violet in the shade, and black with soot at the ends. Vertex color: x from soot (0) over grey (.25) to white (1), y a number of the lock, z how open to the light, w the way along the lock.
//= HAND vec4(.8, 5., .7, .12) HOLD .35
void surface(inout Surface s, SurfaceInput i) {
    float tone = clamp(i.color.x, 0., 1.), dice = i.color.y, along = clamp(i.color.w, 0., 1.), open = clamp(i.color.z, 0., 1.), big = noise2(i.uv * vec2(6., 14.) + dice * 31.), up = smoothstep(-.4, .9, normalize(i.normal).y);
    vec3 grey = mix(vec3(.090, .086, .130), vec3(.300, .295, .345), .4 * big + .6 * up), white = mix(vec3(.420, .420, .480), vec3(.900, .870, .800), .35 * big + .75 * up), c = mix(grey, white, smoothstep(.10, .80, tone));
    // Where it has dug in the coals the hair is black, and gives the black on to what lies next to it.
    vec3 soot = mix(vec3(.022, .018, .026), vec3(.085, .064, .062), .5 * big + .5 * up); c = mix(soot, c, smoothstep(.06, .26, tone + .16 * (big - .5)));
    // Bristles run along it, with the shade showing between them.
    float hair = noise2(vec2(i.uv.x * 4. + dice * 9., i.uv.y * 170.)); c *= mix(vec3(.62, .60, .72), vec3(1.06), smoothstep(.30, .56, hair + .25 * (big - .5)));
    // The root lies in the shade of the lock above it. Some points are yellow like old teeth.
    c *= mix(vec3(.26, .25, .40), vec3(1.), smoothstep(.02, .45, along)); c = mix(c, c * vec3(1.05, .90, .66), .7 * step(.72, dice) * smoothstep(.55, 1., along)); c *= mix(vec3(.45, .43, .58), vec3(1.), open);
    s.baseColor = c; s.roughness = .85; s.metallic = 0.; s.specular = .3; s.occlusion = mix(.45, 1., open * smoothstep(0., .4, along)); s.translucency = vec3(0.); s.alpha = 1.;
}
