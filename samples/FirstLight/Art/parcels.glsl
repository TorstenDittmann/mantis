// Ballistic water parcels of the falls, moved on the GPU: the same launch, deflection and pulse
// model as Water.cs baked, evaluated at the water clock and splatted as soft discs facing the eye.
// Each adds its charge, charge times distance, aeration and brightness to the accumulation layer,
// where Art/falls.glsl turns them into water. Nothing changes per frame on the CPU.
//
// The instance carries the parcel as Water.cs baked it. Columns of i.transform:
//   0: launch position, lifetime     1: launch velocity, phase
//   2: size, charge, mode            3: stretch pick, charge pick, glow pick
// i.instance is the inlet the parcel left from: x and z position, w launch time.
// rate.x is the water clock in water seconds per scene second.

// Smooth, tileable value noise in three channels: the same lattice and hash as the CPU stand-in.
float parcelHash(ivec3 q, uint c) {
    uint h = uint(q.x) * 19349663u ^ uint(q.y) * 73856093u ^ uint(q.z) * 83492791u ^ c * 39916801u;
    h = (h ^ (h >> 16)) * 0x7feb352du; h = (h ^ (h >> 15)) * 0x846ca68bu; h ^= h >> 16;
    return float(h) * 2.3283064e-10;
}
vec3 parcelCorner(ivec3 q) {
    return vec3(parcelHash(q, 0u), parcelHash(q, 1u), parcelHash(q, 2u));
}
vec3 parcelValue(vec3 p) {
    ivec3 q = ivec3(floor(p));
    vec3 f = p - vec3(q); f = f * f * (3. - 2. * f);
    vec3 a = mix(parcelCorner(q), parcelCorner(q + ivec3(1, 0, 0)), f.x);
    vec3 b = mix(parcelCorner(q + ivec3(0, 1, 0)), parcelCorner(q + ivec3(1, 1, 0)), f.x);
    vec3 c = mix(parcelCorner(q + ivec3(0, 0, 1)), parcelCorner(q + ivec3(1, 0, 1)), f.x);
    vec3 d = mix(parcelCorner(q + ivec3(0, 1, 1)), parcelCorner(q + ivec3(1, 1, 1)), f.x);
    return mix(mix(a, b, f.y), mix(c, d, f.y), f.z);
}
vec3 eddy(vec3 p) {
    p *= 8.;
    vec3 sum = .51 * parcelValue(p) + .278 * parcelValue(p * 2.) + .142 * parcelValue(p * 4.);
    return (sum / .93 - .5) * 1.47;
}

void vertex(inout Vertex v, VertexInput i) {
    mat4 s = i.transform;
    vec4 inlet = i.instance;
    float t = i.time * rate.x;
    float life = max(.01, s[0].w);
    float a = fract(t / life + s[1].w), age = a * life, birth = t - age;
    vec3 start = s[0].xyz;
    vec3 vel = s[1].xyz;
    float size = s[2].x, mode = s[2].z;
    vec3 field = vec3(.042 * inlet.x, .156 * (birth - inlet.w), .039 * inlet.z);
    vec3 surge = eddy(field);
    vec3 curl = eddy(field * 3.67 + .074 * surge);
    float inletWave = sin(3.36 * (birth - inlet.w) - .43 * inlet.x);
    float pulse = smoothstep(-.32, .35, surge.z + .46 * curl.x + .145 * inletWave);
    vec3 impulse = (2.69 * surge + 1.05 * curl) * vec3(.91, .55, 1.19);
    float gain = mode == 0. ? 1. : .64;
    float deflect = age * (1. - a * a) * gain;
    if (mode == 3.) vel.xz *= .68 + .52 * pulse;
    vec3 p = start + vel * age + impulse * deflect;
    p.y -= 4.905 * age * age;
    vel += impulse * (1. - 3. * a * a) * gain;
    vel.y -= 9.81 * age;
    float aeration = mode > 0. ? .99 : smoothstep(.06, 1.33, age + .42 * surge.x + .19 * curl.x);
    float radius = size * (.72 + .32 * aeration + .17 * pulse);
    if (mode == 3.) radius *= .83 + .25 * pulse - .33 * a;
    float charge = s[2].y * (.33 + .46 * pulse + .11 * curl.x);
    if (mode == 1.) charge *= .71 - .17 * a;
    if (mode == 2.) charge *= .27;
    if (mode == 3.) charge *= (.095 + 1.65 * pulse * pulse) * (1. - smoothstep(.53, .99, a) * .76);
    charge *= mix(.61, 1.03, s[3].y) * smoothstep(0., .072, life - age);
    float glow = .56 + .38 * s[3].z + .63 * surge.y + .35 * curl.y;
    // Face the eye and stretch along the motion seen from it, as the projected parcel did.
    vec3 forward = normalize(p - i.eye);
    vec3 across = vel - dot(vel, forward) * forward;
    float speed = length(across);
    vec3 major = speed > .0001 ? across / speed : vec3(0., 1., 0.);
    vec3 minor = cross(forward, major);
    float stretch = mode >= 2. ? .009 : mix(.014, .026, s[3].x);
    float r = radius, len = r + min(r * 2.25, speed * stretch);
    v.position = p + i.local.x * minor * 2. * r + i.local.y * major * 2. * len + i.local.z * forward;
    float weight = max(0., charge);
    v.color = i.color * vec4(1., distance(p, i.eye), aeration, glow) * weight;
}
