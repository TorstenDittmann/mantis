// The way into a carving and back. Where the wall is, the picture of another place shows through it, as far as it has opened: at the rim that place is still
// a relief in the stone, then the stone runs into colour. Inside a history the same function keeps the picture a little like something cut.
//   ahead, aside, above  how the eye's ray goes from the middle of the picture, to the right and up    ahead.w  how far it is open, in metres    aside.w  time
//   plane   the wall: its normal, and how far it is before the eye        spot  where it opens, measured on the wall from the point before the eye
//   finish  grain, dark corners, how much of the cut stays in the colours here, and how much of the other place is seen at all
float light(vec3 c) { return dot(c, vec3(.2126, .7152, .0722)); }
vec3 shown(vec3 c) { return mix(c * 12.92, 1.055 * pow(max(c, vec3(.0031)), vec3(1. / 2.4)) - .055, step(vec3(.0031308), c)); }
vec3 beyond(vec2 uv) { return shown(texture(past, uv).rgb); }

// A torch from the left falls on the picture as if bright things stood out of the wall.
vec3 cut(vec3 c, float left, float below, vec2 at) {
    float l = light(c), ridge = clamp(.42 + (l - left) * 3.2 + (l - below) * 1.8, 0., 1.4), chisel = .88 + .24 * noise2(at * vec2(150., 60.));
    return vec3(.74, .66, .54) * (.10 + .62 * ridge) * (.35 + .8 * sqrt(max(l, 0.))) * chisel;
}
vec3 aged(vec3 c, float left, float below, float much) {
    float l = light(c); vec3 few = mix(vec3(l), c, .82) * vec3(1.03, 1., .95); return mix(c, few * (1. + clamp((l - left) * 1.6 + (l - below) * .9, -.35, .45)), much);
}

void screen(inout vec3 color, ScreenInput i) {
    vec2 e = 1.6 / vec2(1280., 720.); float wide = i.size.x / i.size.y; vec2 at = i.uv * vec2(wide, 1.);
    if (finish.z > 0.) color = aged(color, light(screenColor(i.uv - vec2(e.x, 0.))), light(screenColor(i.uv + vec2(0., e.y))), finish.z);
    if (ahead.w > 0.) {
        vec2 s = vec2(i.uv.x * 2. - 1., 1. - i.uv.y * 2.); vec3 ray = ahead.xyz + aside.xyz * s.x + above.xyz * s.y; float f = dot(ray, plane.xyz);
        // Beside and behind the wall there is only the far rim.
        vec3 side = normalize(vec3(plane.z, 0., -plane.x)); float t = f / plane.w > 0. ? plane.w / f : 1e5; vec2 q = vec2(dot(ray, side), ray.y) * t - spot.xy; float r = min(length(q * vec2(.72, 1.)), 60.);
        float crack = noise2(q * 2.3) * .5 + noise2(q * 6.1 + 3.) * .3 + noise2(q * 17. + 9.) * .2; r *= .72 + .56 * crack; r += .05 * sin(atan(q.y, q.x) * 5. + 1.) * min(r, 1.);
        float deep = (ahead.w - r) / (.12 + ahead.w * .5);
        if (deep > -.25) {
            vec3 c = beyond(i.uv); float left = light(beyond(i.uv - vec2(e.x, 0.))), below = light(beyond(i.uv + vec2(0., e.y)));
            vec3 there = mix(cut(c, left, below, at), aged(c, left, below, spot.w), smoothstep(.12, .85, deep));
            // The stone darkens before it gives way, and the rim is lit from behind.
            color *= 1. - .45 * smoothstep(-.25, 0., deep); vec3 open = mix(color, there, smoothstep(-.015, .05, deep)); open += vec3(.9, .62, .34) * .22 * exp(-abs(deep - .03) * 34.); color = mix(color, open, finish.w);
        }
    }
    vec2 c = (i.uv - .5) * vec2(min(wide / 1.7778, 1.25), 1.); color *= 1. - finish.y * smoothstep(.10, .62, dot(c, c));
    float luma = light(color), grain = hash21(i.pixel + fract(aside.w * 7.13) * 91.7) + hash21(i.pixel * 1.3 + fract(aside.w * 5.31) * 57.1) - 1.; color += grain * finish.x * (1. - abs(2. * luma - .8) * .6);
}
