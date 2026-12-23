// The black water on the crypt's floor. It lies still, so it shows the candles upside down. Drops fall from the vault now and then,
// and whoever walks through it sends rings out.
//   tread0 to 7, set once per frame: the last treads as x, z, the second they fell in and their strength
float dropRnd(vec2 c, float k) { return fract(sin(dot(c, vec2(127.1, 311.7)) + k * 74.7) * 43758.5453); }
// How far the surface leans at a distance from the middle of a ring that has spread for some seconds.
vec2 wave(vec2 away, float age_, float speed, float fine, float strong) {
    if (age_ < 0. || age_ > 5.) return vec2(0.);
    float r = length(away), front = age_ * speed, x = r - front; float env = exp(-x * x * 18.) + .5 * exp(-(x + .16) * (x + .16) * 30.); env *= smoothstep(0., .05, r) * exp(-age_ * 1.15) / (1. + front * 1.4);
    return away / max(r, 1e-4) * cos(x * fine) * env * strong;
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz; float t = i.time; vec2 lean = vec2(0.);
    lean += wave(p - tread0.xy, t - tread0.z, .85, 46., tread0.w);
    lean += wave(p - tread1.xy, t - tread1.z, .85, 46., tread1.w);
    lean += wave(p - tread2.xy, t - tread2.z, .85, 46., tread2.w);
    lean += wave(p - tread3.xy, t - tread3.z, .85, 46., tread3.w);
    lean += wave(p - tread4.xy, t - tread4.z, .85, 46., tread4.w);
    lean += wave(p - tread5.xy, t - tread5.z, .85, 46., tread5.w);
    lean += wave(p - tread6.xy, t - tread6.z, .85, 46., tread6.w);
    lean += wave(p - tread7.xy, t - tread7.z, .85, 46., tread7.w);
    // Each square of three metres has its own leak, dripping in its own time.
    vec2 cell = floor(p / 3.);
    for (int k = 0; k < 4; k++) {
        vec2 c = cell + vec2(float(k & 1), float(k >> 1)) - step(vec2(.5), 1. - fract(p / 3.)) ; float every = 3.5 + 7. * dropRnd(c, 1.), at = t + every * dropRnd(c, 2.), turn = floor(at / every); vec2 where_ = (c + .5 + .8 * (vec2(dropRnd(c, 3.), dropRnd(c, 4.)) - .5)) * 3.;
        if (dropRnd(c, 5.) < .75) lean += wave(p - where_, at - turn * every, .55, 74., .11);
    }
    // A breath of air from the stairs.
    float slow = noise2(p * 1.7 + vec2(t * .05, -t * .03)), other = noise2(p * 5.1 - vec2(t * .07, t * .02)); lean += .010 * (vec2(slow, other) - .5);
    float film = smoothstep(.50, .78, noise2(p * .55 + 7.3) * .7 + noise2(p * 3.1 + 2.) * .3);
    s.baseColor = mix(vec3(.0050, .0058, .0062), vec3(.030, .028, .022), film * .8); s.alpha = 1.; s.metallic = 0.; s.roughness = mix(.05, .34, film); s.occlusion = 1.; s.normal = normalize(vec3(-lean.x, 1., -lean.y));
}
