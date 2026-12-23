// Kind 0: the star where steel meets steel. 1: a soft glow. 2: the crescent that a parry leaves in the air. 3: a small gleam that swells and goes.
float glintRay(vec2 p, float turn, float reach) {
    vec2 d = vec2(cos(turn), sin(turn)); float along = abs(dot(p, d)), off = abs(p.x * d.y - p.y * d.x);
    float w = .012 + .02 * (1. - smoothstep(0., reach, along));
    return exp(-off * off / (w * w)) * pow(max(1. - along / reach, 0.), 2.);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = i.uv * 2. - 1.; float r = length(p), age = i.instance.y, seed = i.instance.z, left = 1. - age;
    vec3 white = vec3(1., .93, .80), gold = vec3(1., .58, .20), light = vec3(0.);
    if (i.instance.x < .5) {
        float core = exp(-r * r * 160.) * 1.7 + exp(-r * r * 14.) * .07, rays = 0.;
        for (int k = 0; k < 5; k++) { float h = hash21(vec2(float(k) + .5, floor(seed * 977.))); rays += glintRay(p, float(k) * .63 + h * .5, .32 + .5 * h * h) * (.5 + h); }
        light = mix(gold, white, clamp(core + .35, 0., 1.)) * (core + rays * .9) * left * left;
    } else if (i.instance.x < 1.5) {
        light = mix(gold, white, exp(-r * 3.)) * exp(-r * r * 5.) * left * left;
    } else if (i.instance.x > 2.5) {
        float swell = pow(sin(3.1416 * clamp(age, 0., 1.)), 2.), turn = .35 + .5 * age;
        light = mix(gold, white, .6) * (exp(-r * r * 220.) * 1.5 + exp(-r * r * 16.) * .10 + (glintRay(p, turn, .55) + .6 * glintRay(p, turn + 1.5708, .38)) * .9) * swell;
    } else {
        // The head runs ahead and the tail thins out behind it.
        float turn = atan(p.y, p.x), head = mix(-2.3, 1.75, 1. - pow(1. - min(age * 2.2, 1.), 3.)), back = mod(head - turn, 6.2832);
        float body = exp(-back * mix(.7, 2.4, age)) * smoothstep(-2.45, -1.7, head - back) * smoothstep(0., .22, back), lip = .90 - .05 * back * .3;
        float edge = exp(-pow((r - lip) / .018, 2.)), sheet = smoothstep(.36, lip, r) * step(r, lip) * .20;
        float hair = .55 + .45 * noise2(vec2(r * 70., turn * 1.5 + seed * 40.)) * noise2(vec2(r * 23., seed * 9.)) * 2.;
        float tip = exp(-(pow((r - lip) * 15., 2.) + pow((back - .16) * 7., 2.))) * 1.2;
        light = (mix(gold, white, edge) * (edge * 1.5 + sheet * hair) * body + white * tip) * pow(left, 1.6);
    }
    u.color = light * i.instance.w * smoothstep(1., .82, r);
    u.alpha = 0.;
}
