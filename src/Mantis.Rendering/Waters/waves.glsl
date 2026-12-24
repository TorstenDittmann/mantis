// Shared by the surface, its vertex function and the view from below. The preparation tool puts this file in front of
// each of them. The eight waves are those of WaterWaves.cs, computed from the same few numbers:
//   seaway  direction in X and Z, longest wavelength, its amplitude
//   crest  sharpness, spread, level of the sea, seconds between the scene's clock and the water's
//   seabed corner of the bed map in X and Z, its size, its lowest height
//   finish height range of the bed map or zero without one, foam, caustics, turbidity
// Calm water that pours over a lip has an amplitude of -1 instead, with the unit vector out over the lip in X and Z and its
// offset in place of the direction and wavelength, and the middle and half length along the lip in place of the first two of crest.
// The instance color holds the corner of the ripple map in X and Z, its size and 1 while it moves.
const float RIPPLE_LIMIT = .8;

// Ground height from the 16 bits in red and green, blended by hand because the two halves cannot be filtered.
float bedHeight(vec2 p) {
    if (finish.x <= 0.) return -1e4;
    vec2 size = vec2(textureSize(bed, 0)), at = clamp((p - seabed.xy) / seabed.z, 0., 1.) * (size - 1.);
    vec2 low = min(floor(at), size - 2.), part = at - low;
#define BED(x, y) dot(textureLod(bed, (low + vec2(x, y) + .5) / size, 0.).rg, vec2(65280., 255.) / 65535.)
    float h = mix(mix(BED(0., 0.), BED(1., 0.), part.x), mix(BED(0., 1.), BED(1., 1.), part.x), part.y);
#undef BED
    return seabed.w + h * finish.x;
}

struct Sea {
    vec3 offset;
    // Slope of the surface along X and Z before the sideways motion.
    vec2 rise;
    // How the sideways motion stretches the surface: XX, XZ and ZZ.
    vec3 stretch;
    // Slope of the waves that are too short to draw at this distance.
    float blur;
};

// The waves over water that rests at p. A wave shorter than about three times the finest detail fades out.
Sea waves(vec2 p, float seconds, float finest) {
    Sea sea = Sea(vec3(0.), vec2(0.), vec3(1., 0., 1.), 0.);
    if (seaway.w <= 0.) return sea;
    float depth = max(crest.z - bedHeight(p), 0.);
#define WAVE(ratio, turn, phase, least) { \
    float wavelength = seaway.z * ratio; \
    vec2 d = normalize(seaway.xy + (turn) * crest.y * vec2(-seaway.y, seaway.x)); \
    float k = 6.2831853 / wavelength, q = min(depth * k, 100.); \
    float seen = smoothstep(1.5, 4., wavelength / finest); \
    float a = seaway.w * ratio * max(1. - 1. / (1. + q + 2. * q * q), least); \
    float turns = fract(dot(p, d) / wavelength + phase) - fract(seconds * sqrt(1.5613099 / wavelength)); \
    float s = sin(6.2831853 * turns), c = cos(6.2831853 * turns); \
    sea.blur += (1. - seen) * a * k * a * k * .5; \
    a *= seen; \
    sea.offset += a * vec3(crest.x * c * d.x, s, crest.x * c * d.y); \
    sea.rise += a * k * c * d; \
    sea.stretch -= crest.x * a * k * s * vec3(d.x * d.x, d.x * d.y, d.y * d.y); }
    WAVE(1., 0., 0., .12)
    WAVE(.72, .55, .37, 0.)
    WAVE(.53, -.7, .71, 0.)
    WAVE(.37, .3, .13, 0.)
    WAVE(.26, -1., .59, 0.)
    WAVE(.18, .9, .83, 0.)
    WAVE(.125, -.45, .29, 0.)
    WAVE(.085, .7, .47, 0.)
#undef WAVE
    return sea;
}

// Whether a point lies just beyond the lip, where the bed map is too coarse to end the lake.
bool lipCut(vec2 p) {
    if (seaway.w >= 0.) return false;
    float beyond = dot(p, seaway.xy) - seaway.z;
    return beyond > 0. && beyond < 6. && abs(dot(p, vec2(-seaway.y, seaway.x)) - crest.x) < crest.y;
}

vec3 seaNormal(Sea sea) {
    vec3 m = sea.stretch;
    return normalize(vec3(sea.rise.y * m.y - sea.rise.x * m.z, max(m.x * m.z - m.y * m.y, .05), sea.rise.x * m.y - sea.rise.y * m.x));
}

// Slope along X and Z, foam and height of the ripples. Zero outside their map.
vec4 rippleAt(vec2 p, vec4 map) {
    if (map.w < .5) return vec4(0.);
    vec2 at = (p - map.xy) / map.z;
    vec2 edge = min(at, 1. - at);
    float inside = clamp(min(edge.x, edge.y) * 16., 0., 1.);
    if (inside <= 0.) return vec4(0.);
    vec4 t = textureLod(ripple, at, 0.);
    vec2 slope = (t.rg * 255. - 128.) / 127.;
    // The square root keeps small slopes precise in eight bits.
    return inside * vec4(slope * abs(slope), t.b, (t.a * 255. - 128.) / 127. * RIPPLE_LIMIT);
}
