// Skin of a neck that has grown far too long. Vertex color: x the angle from the throat in turns, y metres along the piece, z how much of a tendon it is.
//   instance: x where the piece begins, in metres from the head, y how long the whole neck is, z how far it is stretched, w how cold it is, and above 1 how little blood is left in it
float cloud(vec2 p) { return .6 * noise2(p) + .4 * noise2(p * 2.1 + 7.); }
void surface(inout Surface s, SurfaceInput i) {
    float a = i.color.x * 6.2831853, along = i.instance.x + i.color.y, total = i.instance.y, stretch = i.instance.z, pale = clamp(i.instance.w - 1., 0., 1.); vec2 p = vec2(a * .05, along);
    float end = min(along, total - along), pull = stretch * smoothstep(.10, 1.2, end), front = smoothstep(.55, .15, abs(a)), tendon = clamp(i.color.z, 0., 1.);
    // It leaves the head in the colour of the head. Far from it the skin has less blood, and turns grey violet towards the back and in the hollows between the tendons.
    vec3 c = tone.rgb * (.88 + .24 * cloud(p * 16.)); c *= mix(vec3(.74, .80, .72), vec3(.70, .74, .74), smoothstep(.03, .5, along));
    c = mix(c, c * vec3(.62, .62, .82), .75 * smoothstep(1.0, 2.6, abs(a))); c = mix(c, c * vec3(.66, .58, .74), .7 * (1. - tendon) * smoothstep(1.7, .7, abs(a)) * smoothstep(.2, .7, abs(a)) * (.4 + .6 * pull));
    c = mix(c, c * vec3(1.18, 1.14, 1.0), .6 * max(tendon, front * .6));
    // One vein, and rings where the skin is drawn tight, each as a single stroke.
    float vein = smoothstep(.06, .02, abs(noise2(vec2(p.x * 24., p.y * 5.5) + 2.) - .5)) * (.25 + .5 * pull); c = mix(c, c * vec3(.55, .70, .92), vein * .7);
    float ring = front * pull * smoothstep(.55, .85, .5 + .5 * sin(along * 95. + 1.2 * noise2(p * 40.))); c *= 1. - .22 * ring;
    c = mix(c, vec3(dot(c, vec3(.35, .5, .15))) * vec3(1.02, .98, .90) * 1.15, .78 * pale);
    s.baseColor = c; s.metallic = 0.; s.roughness = .72; s.alpha = 1.; s.occlusion = 1.;
}
