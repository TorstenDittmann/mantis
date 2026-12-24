// The coat of the giant beasts. The map cuts out the hairs and varies them. Vertex color: x from charcoal (.1) to white (1), y a number of the tuft, z what it belongs to, w the way along it.
//   instance: blood on head, chest, belly and left arm; data: right arm, left leg, right leg and how wet it is
void surface(inout Surface s, SurfaceInput i) {
    float one = s.baseColor.r, along = clamp(i.color.w, 0., 1.), dice = i.color.y, tone = (i.color.x - .1) / .9, part = floor(i.color.z + .5);
    one = clamp(one / i.color.x, 0., 1.);
    vec3 black = mix(vec3(.020, .016, .014), vec3(.060, .040, .028), one), grey = mix(vec3(.13, .115, .10), vec3(.33, .30, .265), one), white = mix(vec3(.34, .30, .245), vec3(.72, .67, .58), one);
    vec3 c = tone < .5 ? mix(black, grey, tone * 2.) : mix(grey, white, tone * 2. - 1.);
    // Darker and warmer at the root, bleached at the tip.
    c *= mix(vec3(.34, .28, .24), vec3(1.10, 1.07, 1.02), smoothstep(0., .62, along)); c *= .74 + .5 * dice;
    float blood = part < .5 ? i.instance.x : part < 1.5 ? i.instance.y : part < 2.5 ? i.instance.z : part < 3.5 ? i.instance.w : part < 4.5 ? i.data.x : part < 5.5 ? i.data.y : i.data.z;
    float bled = blood * step(fract(dice * 7.7), .25 + .7 * blood); c = mix(c, vec3(.11, .006, .004) * (.6 + .6 * one), bled * smoothstep(.05, .4, along) * .92);
    s.baseColor = c; s.roughness = mix(mix(.50, .36, tone), .26, max(bled, i.data.w)); s.metallic = 0.; s.occlusion = mix(.30, 1., smoothstep(0., .55, along));
}
