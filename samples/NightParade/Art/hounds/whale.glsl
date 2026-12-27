// A right whale, its bones, the plates in its mouth, its eye and the weed that hangs in it, in few tones with clear edges. See WhaleBody.cs. instance.w: 0 bones in the rain, 1 a living body.
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.color.x, flesh = i.instance.w, rough = .5; vec2 p = i.uv; vec3 n = normalize(i.normal), c; if (dot(n, i.view) < 0.) n = -n; s.metallic = 0.; s.emissive = vec3(0.); s.occlusion = 1.;
    if (kind < .12) {
        if (flesh > 1.5) {
            // Where there is no flesh, the rain runs over something that one does not see: long strokes, all the way down, and light along its outline.
            float down = p.y < 0. ? -1. : 1., run = noise2(vec2(p.x * 9., p.y * .8 - i.time * 1.9 * down)), rim = pow(1. - abs(dot(n, i.view)), 2.);
            float wet = max(smoothstep(.62, .70, run + .14 * rim) * smoothstep(-.6, .2, n.y + rim), smoothstep(.42, .60, rim) * .8) * (flesh - 2.) * smoothstep(-11.95, -11.70, i.position.y);
            if (wet < .02) discard; s.baseColor = vec3(.62, .78, .92); s.roughness = .12; s.normal = n; s.alpha = clamp(wet, 0., .85); return;
        }
        // Slate blue above, violet in the shade below, and white where it has been white from birth.
        float wide = noise2(p * 1.3), pale = i.color.z;
        c = mix(vec3(.024, .021, .034), vec3(.036, .046, .060), smoothstep(-.10, .10, n.y + .3 * (wide - .5))); c = mix(c, vec3(.062, .080, .098), smoothstep(.55, .75, n.y)); c = mix(c, vec3(.50, .49, .47), smoothstep(.42, .52, pale)); rough = .26;
        // Old scars from ropes and rocks: few, long and pale.
        vec2 q = vec2(p.x * .35 + p.y * .25, p.y * 1.3 - p.x * .5); c = mix(c, vec3(.20, .23, .27), smoothstep(.030, .018, abs(fract(q.y * .9 + .12 * sin(q.x * 5.)) - .5)) * step(.60, wide) * .7);
        // The crust: yellow plates with rusty joints.
        float on = smoothstep(.36, .44, i.color.y + .18 * (wide - .5)), plate = noise2(p * 7.); c = mix(c, mix(vec3(.24, .12, .065), plate > .6 ? vec3(.66, .59, .42) : vec3(.50, .42, .28), smoothstep(.36, .42, plate)), on); rough = mix(rough, .82, on);
    } else if (kind < .37) {
        // Bone: warm above, violet below, green where it has lain in the wet.
        float big = noise2(p * 2.3 + i.color.y * 9.); c = mix(vec3(.36, .31, .36), vec3(.76, .69, .54), smoothstep(-.35, -.15, n.y + .4 * (big - .5))); c = mix(c, vec3(.52, .40, .24), smoothstep(.56, .62, big * .6 + i.color.y * .4) * .7); c = mix(c, vec3(.27, .28, .15), smoothstep(.72, .76, big + .10 * n.y) * .7); rough = .6; s.occlusion = .9;
    } else if (kind < .62) { c = mix(vec3(.040, .032, .040), vec3(.19, .14, .085), smoothstep(.7, .8, i.color.y)) * mix(.7, 1.15, step(.5, fract(p.x * 14.))); s.translucency = c * .5; rough = .45; }
    else if (kind < .82) {
        // Brown and moist, with a long pupil that lies down, and the sky in it.
        float r = length(p); c = r < .56 ? vec3(.30, .15, .055) : vec3(.14, .066, .030); c = mix(c, vec3(.003, .002, .004), smoothstep(.36, .32, length(p * vec2(.72, 1.5)))); c = mix(c, vec3(.17, .14, .14), smoothstep(.72, .76, r)); c = mix(c, vec3(.012, .010, .016), smoothstep(.88, .92, r)); rough = .045;
    } else { c = mix(vec3(.050, .070, .030), vec3(.17, .125, .035), step(.5, fract(p.y * 2.5 + i.color.z * 9.))); rough = .3; s.translucency = c * .7; }
    s.baseColor = c; s.roughness = rough; s.normal = n; s.alpha = 1.;
}
