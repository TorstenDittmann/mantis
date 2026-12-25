// One eye. The vertex color holds the place on the ball in its own space, from 0 to 1. The instance holds the way it looks and how
// far the lids are closed. The iris lies behind the clear cornea, so it shifts when seen from a side.

float fibres(float turn, float r, float many, float seed) {
    // Runs around the circle without a seam.
    vec2 d = vec2(cos(turn), sin(turn));
    return noise2(d * many + vec2(seed, r * 3.5)) * .6 + noise2(d * many * 2.3 + vec2(seed * 2., r * 7.)) * .4;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 at = i.color.rgb * 2. - 1.;
    vec3 ahead = normalize(i.instance.xyz), side = normalize(cross(vec3(0., 1., 0.), ahead)), up = cross(ahead, side);
    vec3 n = normalize(i.normal);
    // The ray that enters the cornea bends towards the axis and meets the iris on a flat disc behind it.
    vec3 ray = refract(-i.view, n, 1. / 1.336);
    vec3 local = vec3(dot(ray, side), dot(ray, up), dot(ray, ahead));
    vec2 hit = at.xy;
    float deep = at.z - .895;
    if (deep > 0. && local.z < -.05) hit += local.xy * (deep / -local.z);
    float r = length(hit) / rim.w, turn = atan(hit.y, hit.x), far = length(at.xy) / rim.w;

    // The white is not white: yellow and pink away from the iris, with fine vessels that come from the corners.
    vec3 white = mix(vec3(.45, .41, .37), vec3(.38, .25, .20), smoothstep(1.3, 2.5, far));
    vec2 w = at.xy * 6. + .5 * vec2(noise2(at.xy * 9.), noise2(at.xy * 9. + 5.));
    float vessels = smoothstep(.07, .0, abs(noise2(w * vec2(1., 2.6)) - .5)) + .6 * smoothstep(.05, .0, abs(noise2(w * vec2(2.1, 5.) + 9.) - .5));
    white = mix(white, vec3(.42, .10, .07), clamp(vessels, 0., 1.) * smoothstep(1.15, 2.2, far) * .5);

    float fibre = fibres(turn, r, 17., 3.), fine = fibres(turn, r, 41., 11.), pupil = heart.w / rim.w;
    vec3 iris = rim.rgb * (.45 + 1.1 * fibre) * (.75 + .5 * fine);
    // A warm collar around the pupil with a ragged edge, darker towards the outside.
    iris = mix(iris, heart.rgb * (.6 + .8 * fine), smoothstep(.62, .40, r + .16 * (fibre - .5)) * .8);
    iris *= mix(1., .28, smoothstep(.76, 1.0, r + .05 * (fine - .5)));
    iris *= mix(1., .55, smoothstep(.72, .58, fibres(turn, 0., 9., 21.)) * smoothstep(.45, .6, r) * smoothstep(.95, .8, r) * .6);
    iris = mix(vec3(.004), iris, smoothstep(pupil * .93, pupil * 1.07, r + .012 * (fine - .5)));
    float edge = smoothstep(.93, 1.09, r);
    vec3 c = mix(iris * 1.25, white * mix(.72, 1., smoothstep(1., 1.25, far)), edge);

    // The pink corner next to the nose.
    c = mix(c, vec3(.40, .15, .12) * (.8 + .4 * noise2(at.xy * 40.)), smoothstep(.60, .70, -at.x * sign(i.position.x)));
    // The lids and lashes shade the upper part of the ball.
    float shade = 1. - .62 * smoothstep(-.12, .20, at.y + .30 * i.instance.w);
    shade *= 1. - .25 * smoothstep(.45, .8, abs(at.x));
    s.baseColor = c * shade;
    s.normal = n;
    s.roughness = .05;
    s.metallic = 0.;
    s.occlusion = shade;
}
