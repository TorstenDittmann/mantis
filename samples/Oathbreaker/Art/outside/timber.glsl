// Old oak and fir in the weather, and with IRON the black iron that holds it.
//   vertex color  x light that reaches the point, y sharpness of the edge (.5 is flat), z a number for the piece or -1 where the grain is cut across, w how open it lies to the sky
//   instance color  x is added to the number, y scales the light, z is 1 where dry and 0 where wet, w scales the openness to the sky
//   uv     metres along the grain and across it; on a cut end metres from the pith
//   tone   rgb of the fresh wood or of the iron, roughness
//   other  rgb of the weathered skin or of the rust, how much of it there is
//   coat   snow, moss, frost, dirt
float seedOf(float n) { return fract(sin(n * 91.345 + 4.1) * 4375.85); }

#ifdef MATERIAL_IRON
float heightAt(vec2 u, vec3 p, float a) { return .0035 * noise2(p.xy * 21. + p.z * 13.) + .0020 * noise2(p.zy * 47. + p.x * 31.); }
#else
float heightAt(vec2 u, vec3 p, float a) {
    // Lines of the grain drift around knots.
    float drift = .018 * noise2(vec2(u.x * 1.3 + a * 9., u.y * 6.)) + .006 * noise2(vec2(u.x * 5., u.y * 17. + a)); vec2 g = vec2(u.x, u.y + drift);
    float fine = noise2(vec2(g.x * 3.1, g.y * 170.)), band = noise2(vec2(g.x * .9 + 3., g.y * 46.));
    float check = smoothstep(.70, .80, noise2(vec2(g.x * .85 + a * 31., g.y * 27.))) * smoothstep(.42, .6, noise2(vec2(g.x * 1.9 + 7., g.y * 5. + a * 3.)));
    return .0016 * fine + .0030 * band - .010 * check;
}
#endif

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float open = clamp(i.color.x * i.instance.y, 0., 1.), edge = i.color.y, a = seedOf(floor((max(i.color.z, 0.) + i.instance.x) * 4093. + .5) / 4093.), sky = i.color.w * i.instance.w, wet = 1. - i.instance.z;
    vec2 u = i.uv + vec2(a * 13., a * 3.); vec3 px = dFdx(p), py = dFdy(p); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv);
    float away = distance(p, cameraPosition()), keep = smoothstep(14., 5., away);
    float h = heightAt(u, p, a), hx = heightAt(u + ux, p + px, a) - h, hy = heightAt(u + uy, p + py, a) - h, worn = clamp((edge - .55) * 3., 0., 1.);
    vec3 r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1); vec3 m = normalize(abs(det) * n - keep * sign(det) * (hx * r1 + hy * r2) + 1e-12 * n);
    float broad = noise2(p.xz * 1.7 + p.y * vec2(1.1, 1.9)), patch_ = noise2(p.zy * 4.3 + p.x * vec2(2.9, 3.7));
#ifdef MATERIAL_IRON
    float rust = clamp(other.w * smoothstep(.42, .72, .55 * broad + .45 * patch_ + .15 * (1. - open)), 0., 1.);
    vec3 color = mix(tone.rgb * (.75 + .5 * patch_), other.rgb * (.5 + .9 * noise2(p.xy * 33. + p.z * 21.)), rust); color *= 1. + .8 * worn * (1. - rust);
    float rough = mix(tone.w, .92, rust), metal = 1. - .92 * rust, high = .5;
#else
    float grain, high; vec3 color;
    if (i.color.z < -.5) {
        // Rings and the cracks that run through them.
        float r = length(i.uv), t = atan(i.uv.y, i.uv.x); grain = .5 + .5 * sin(r * 480. + 5. * noise2(i.uv * 40.) + 2. * sin(t * 3.)); grain = mix(.5, grain, keep);
        float crack = smoothstep(.80, .95, noise2(vec2(t * 2.6 + a * 40., 1.))) * smoothstep(.0, .05, r); color = mix(tone.rgb, other.rgb, .55 * other.w) * (.45 + .45 * grain) * (1. - .75 * crack); high = .5;
    } else {
        high = clamp(h / .0046 + .1, 0., 1.); grain = noise2(vec2(u.x * .7, u.y * 23.));
        color = mix(tone.rgb, other.rgb, clamp(other.w * (.55 + .5 * broad + .5 * (open - .6) + .35 * (grain - .5)), 0., 1.)); color *= (.52 + .62 * high) * (.78 + .42 * grain) * (.82 + .36 * seedOf(a * 7. + 1.));
        // A knot now and then.
        vec2 k = vec2(u.x * 1.4, u.y * 5.), c = floor(k), f = fract(k) - .5 - .28 * vec2(hash21(c) - .5, hash21(c + 9.) - .5); float knot = step(.86, hash21(c + 3.)) * smoothstep(.16, .06, length(f * vec2(1., .55))); color *= 1. - .6 * knot;
    }
    float rough = tone.w, metal = 0.; color *= 1. + .45 * worn;
#endif
    float dirt = coat.w * clamp((1. - open) * .9 + .3 * (1. - high), 0., .9); color *= mix(vec3(1.), vec3(.34, .31, .29), dirt);
    float moss = coat.y * smoothstep(.60, .9, .5 * broad + .4 * patch_ + .3 * m.y + .3 * wet) * sky; color = mix(color, vec3(.03, .042, .016), moss);
    color *= 1. - .45 * wet; rough = mix(rough, .35, .6 * wet);
    float facing = n.y * .8 + m.y * .2, snow = sky * coat.x * smoothstep(.52, .68, facing + .30 * (broad - .5) + .22 * (patch_ - .5)), rime = sky * coat.z * smoothstep(.0, .8, m.y + .7 * (patch_ - .4)) * (.3 + .7 * high) * .55;
    float white = clamp(max(snow, rime), 0., 1.); color = mix(color, vec3(.72, .77, .84), white); metal *= 1. - white; rough = mix(rough, .82, white);
    s.baseColor = color; s.alpha = 1.; s.metallic = metal; s.roughness = clamp(rough, .16, 1.); s.normal = normalize(mix(m, n, .7 * snow)); s.occlusion = open * mix(.6 + .5 * high, 1., snow);
}
