// An eye as somebody paints it: a warm white in the shade of the lid, a dark iris that is lighter at the bottom, and one point of light. The balls stand still in
// the head, and only the iris turns. The coordinates are the direction from the middle of the ball. The instance holds where she looks: to her left and up, in
// radians, then how far the upper lid has come down, and how wet the eye is.
void surface(inout Surface s, SurfaceInput i) {
    s.snow = 0.;
    vec2 w = i.uv * 2. - 1.; float side = i.color.r * 2. - 1.;
    // Both look at one point an arm's length away or farther.
    float left = i.instance.x - side * .035, up = i.instance.y; vec2 q = w - vec2(sin(left) * cos(up), sin(up)); float across = distance(i.position, cameraPosition()), bold = smoothstep(.9, 2.2, across) * (1. - .8 * smoothstep(2.4, 4., across)); float r = length(q);
    // Across a table an eye is two marks, dark and white, so the iris is painted larger there.
    r /= 1. + .30 * bold; q /= 1. + .30 * bold;
    vec3 iris = mix(tone.rgb * 1.1, tone.rgb * 3.4 + vec3(.03, .015, .0), smoothstep(.05, -.34, q.y + .10 * abs(q.x)));
    iris = mix(iris, vec3(.010, .007, .008), max(smoothstep(.21, .19, r), smoothstep(.39, .44, r)));
    vec3 color = mix(iris, vec3(.66, .59, .50), smoothstep(.475, .50, r));
    // Green and blue say how far these lids stand open, as Who.Open and Who.Under, by half.
    vec2 wide = i.color.g > .97 ? vec2(0.) : i.color.gb * 2. - 1.;
    float x = w.x * side * 12.1, bow = max(0., 1. - x * x / 169.), top = mix(3.4 - .032 * x * x + wide.x * 3.4 * bow, -4.2, i.instance.z), low = -4.9 + .024 * x * x - wide.y * 4.8 * bow, y = w.y * 12.1;
    // The lid throws one broad shade over the upper third, and the corners are red.
    color *= mix(vec3(1.), vec3(.40, .36, .46), smoothstep(2.6, 1.5, top - y));
    color *= mix(vec3(1.), vec3(.74, .42, .36), smoothstep(8.6, 11.4, abs(x)));
    // From across a table white is only a hint, and without that an eye stares.
    float away = smoothstep(1.6, 6., distance(i.position, cameraPosition())); color *= 1. - .2 * away * smoothstep(.40, .52, r);
    // The edge of the lid is a dark line, and broader from further away.
    color = mix(color, vec3(.035, .022, .028), smoothstep(1.1 + 1.0 * bold, .3 + .5 * bold, top - y) * (.35 + .6 * bold) * (1. - .7 * smoothstep(2.4, 5., across)));
    // The light sits where iris and pupil meet, on the same side in both.
    vec2 h = (q - vec2(-.17, .17)) / (vec2(.095, .115) * (1. + .45 * bold)); float light = smoothstep(1.15, .85, length(h)) * smoothstep(-.1, .5, top - y) * (1. - smoothstep(.4, .8, i.instance.z));
    s.baseColor = mix(color, vec3(.95, .93, .88), light); s.emissive += vec3(.10, .095, .085) * light * (1. - .5 * away);
    s.roughness = .5; s.metallic = 0.; s.occlusion = mix(.45, .95, smoothstep(0., 2.5, top - y)); s.specular = .3;
}
