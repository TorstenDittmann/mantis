// A right whale, its bones, the plates in its mouth, its eye and the weed that hangs in it. See WhaleBody.cs. instance.w: 0 bones in the rain, 1 a living body.
float cloud(vec2 p) { return .5 * noise2(p) + .3 * noise2(p * 2.1 + 5.3) + .2 * noise2(p * 4.3 + 1.7); }
void surface(inout Surface s, SurfaceInput i) {
    float kind = i.color.x, flesh = i.instance.w; vec2 p = i.uv; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 c; float rough = .5, shade = 1.; s.metallic = 0.; s.emissive = vec3(0.);
    if (kind < .12) {
        float crust = i.color.y, pale = i.color.z;
        if (flesh > 1.5) {
            // Where there is no flesh, the rain runs over something that one does not see.
            float much = flesh - 2., down = p.y < 0. ? -1. : 1., run = noise2(vec2(p.x * 10., p.y * 1.1 - i.time * 1.9 * down)), thin = noise2(vec2(p.x * 31., p.y * 1.8 - i.time * 2.7 * down)), rim = pow(1. - abs(dot(n, i.view)), 2.);
            vec2 cell = floor(p * 9.); float beat = floor(i.time * 9. + 7. * noise2(cell * 3.1)); float drop_ = smoothstep(.74, .80, noise2(cell * 1.7 + beat * 5.17)) * smoothstep(.45, .1, length(fract(p * 9.) - .5)) * smoothstep(.1, .6, n.y);
            float wet = max(drop_, smoothstep(.50, .84, run * .55 + thin * .45 + .12 * rim) * smoothstep(-.6, .2, n.y + rim)) * .95 + .26 * rim; wet *= much * smoothstep(-11.95, -11.70, i.position.y);
            if (wet < .02) discard; s.baseColor = vec3(.80, .86, .90); s.roughness = .12; s.normal = n; s.alpha = clamp(wet, 0., .85); s.occlusion = 1.; return;
        }
        float wide = cloud(p * 1.1), fine = noise2(p * 26.), grain_ = noise2(p * 90.);
        c = mix(vec3(.013, .014, .017), vec3(.036, .037, .041), wide); c = mix(c, vec3(.34, .33, .31) * (.8 + .4 * wide), pale * .85);
        // Old scars from ropes and rocks, long and thin.
        float scar = smoothstep(.022, .006, abs(noise2(vec2(p.x * .35 + p.y * .25, p.y * 1.3 - p.x * .5) * 1.3 + 2.) - .5)) * smoothstep(.62, .74, noise2(p * 1.3 + 8.)); c = mix(c, vec3(.13), scar * .55);
        rough = .20 + .14 * fine + .1 * scar; c *= .88 + .24 * grain_;
        // The crust: grey and yellow, full of holes, with lice in the furrows.
        float hole = noise2(p * 13.), lice = smoothstep(.52, .7, noise2(p * 38. + 4.)); vec3 hard = mix(vec3(.13, .12, .10), vec3(.48, .45, .37), smoothstep(.25, .75, hole)); hard = mix(hard, vec3(.42, .24, .11), lice * smoothstep(.55, .3, hole) * .7);
        float on = smoothstep(.25, .55, crust + .3 * (fine - .5)); c = mix(c, hard, on); rough = mix(rough, .82, on); shade = mix(1., .55 + .6 * hole, on);
        // Round the eye the skin lies in folds.
        s.emissive = vec3(0.);
    } else if (kind < .37) {
        float age = i.color.y, big = cloud(p * 3.1), pores = .5 * noise2(p * 60.) + .5 * noise2(p * 140.), long_ = noise2(vec2(p.x * 9., p.y * 46.));
        c = mix(vec3(.50, .46, .37), vec3(.74, .70, .60), big) * (.72 + .3 * long_); c = mix(c, vec3(.20, .16, .10), smoothstep(.45, .95, age * .6 + big * .55) * .45);
        c = mix(c, vec3(.050, .075, .030), smoothstep(.50, .74, noise2(p * 2.3 + age * 9.) + .22 * n.y) * .75); c *= mix(.80, 1., smoothstep(.22, .62, pores)); rough = .42 + .3 * pores; shade = .85;
    } else if (kind < .62) {
        c = mix(vec3(.030, .028, .026), vec3(.12, .10, .075), smoothstep(.5, 1., i.color.y)) * (.6 + .8 * noise2(vec2(p.x * 160., p.y * 5.))); rough = .45; s.translucency = c * .5;
    } else if (kind < .82) {
        // Brown and moist, with a long pupil that lies down.
        float r = length(p); vec3 iris = mix(vec3(.085, .045, .020), vec3(.22, .13, .060), noise2(vec2(atan(p.y, p.x) * 9., r * 5.))); float pupil = smoothstep(.36, .30, length(p * vec2(.72, 1.5))); c = mix(iris, vec3(.002), pupil); c = mix(c, vec3(.16, .13, .12), smoothstep(.70, .80, r)); c = mix(c, vec3(.012), smoothstep(.86, .95, r)); rough = .045;
    } else {
        c = mix(vec3(.050, .060, .016), vec3(.115, .080, .022), noise2(p * 7. + i.color.z * 9.)); rough = .22; s.translucency = c * .7;
    }
    s.baseColor = c; s.roughness = rough; s.normal = n; s.alpha = 1.; s.occlusion = clamp(shade, 0., 1.);
}
