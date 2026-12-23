// Iron, brass and enamel that were used for decades. Under chips and at the edges the lower layer shows.
// The directions on the surface in which the picture runs right and down, from the change between two pixels.
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}

float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }

void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    mat3 to = frame(normalize(i.normal), i.position, uv);
    vec4 r = texture(rust, uv / .42), d = texture(rustdata, uv / .42);
    float edge = i.color.a, blot = cloud(uv * 9.), fine = cloud(uv * 47. + 5.);
    float loss = chips.x + .5 * (blot - .5) + .35 * (fine - .5) + .3 * (edge - .5);
    float chip = smoothstep(.5, .53, loss), rim = smoothstep(.44, .5, loss) * (1. - chip);
    // Fine scratches in two directions and the marks of fingers.
    float scratch = smoothstep(.83, .95, noise2(uv * mat2(.9, .43, -.43, .9) * vec2(900., 24.))) + smoothstep(.85, .95, noise2(uv * mat2(.3, .95, -.95, .3) * vec2(700., 31.)));
    scratch = clamp(scratch, 0., 1.) * chips.y;
    float smear = cloud(uv * vec2(21., 13.) + 40.);
    s.baseColor *= .8 + .4 * r.a * blot + .1 * smear;
    s.baseColor = mix(s.baseColor, s.baseColor * 1.35 + .04, scratch * .5);
    s.baseColor *= 1. - .45 * rim;
    s.roughness = s.roughness * (.75 + .7 * smear) + .18 * scratch;
    // Dust settles on what faces up.
    float dust = chips.z * smoothstep(.2, .95, i.normal.y) * (.5 + .7 * cloud(i.position.xz * 14.));
    s.baseColor = mix(s.baseColor, vec3(.2, .17, .13), clamp(dust, 0., 1.) * .6);
    s.roughness = mix(s.roughness, .95, clamp(dust, 0., 1.) * .7);
    s.baseColor = mix(s.baseColor, r.rgb * under.rgb, chip);
    s.metallic = mix(s.metallic * (1. - .5 * clamp(dust, 0., 1.)), under.w, chip);
    s.roughness = clamp(mix(s.roughness, .78 + .2 * fine, chip), .08, 1.);
    vec2 bump = (d.xy * 2. - 1.) * mix(.35, 1.4, chip) + .08 * vec2(noise2(uv * 60.) - .5, noise2(uv * 60. + 9.) - .5);
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= mix(1., d.w, .7);
}
