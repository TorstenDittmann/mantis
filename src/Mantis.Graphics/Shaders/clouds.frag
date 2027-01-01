#version 450
#define SAMPLER(n) layout(set=2, binding=n)

// Three passes for the cloud layer, chosen by the PASS setting: tileable noise for its shapes, the map of the shadows it
// casts and the picture of the clouds at half resolution, or a quarter for painted ones, which fog.frag blends over the sky.
SAMPLER(0) uniform sampler2D sceneDepth;
SAMPLER(1) uniform sampler3D cloudNoise;
// Matches AtmosphereBuffer, as in fog.frag.
layout(set=3, binding=0, std140) uniform Fog {
    mat4 fogMatrices[2];
    vec4 fogData[68];
};
layout(location=0) out vec4 pixel;

#define EYE fogData[0]
#define SUN fogData[1]
#define FOG_LIGHT fogData[4]
#define AMBIENT fogData[5]
#define CLOUD_LAYER fogData[6]
#define CLOUD_MOTION fogData[7]
#define SUN_LIGHT fogData[48].rgb
#define PASS int(fogData[52].w)
#define PHASE fract(fogData[52].w)
#define CLOUD_SHAPE fogData[49]
#define CLOUD_FIELD fogData[50]
#define CLOUD_MAP fogData[51]
#define CLOUD_FLASH fogData[52]

vec2 cloudDensity(vec3 p, int detail);
vec2 cloudSpan(vec3 eye, vec3 ray);
vec4 marchClouds(vec3 eye, vec3 ray, vec2 span, float offset);

const int NOISE = 64;
const float SKY_DEPTH = 0.;

// Three random numbers for each cell, after Jarzynski and Olano, "Hash Functions for GPU Rendering" (2020).
vec3 random3(ivec3 cell, int cells, uint seed) {
    uvec3 v = uvec3(cell + cells) % uint(cells) + uvec3(seed, seed * 7u, seed * 13u);
    v = v * 1664525u + 1013904223u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    return vec3(v >> 8u) / 16777216.;
}
// One at the middle of a cell and zero far from any.
float cellular(vec3 p, int cells, uint seed) {
    p *= float(cells);
    ivec3 home = ivec3(floor(p));
    vec3 f = p - vec3(home);
    float least = 1.;
    for (int z = -1; z <= 1; z++)
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++) {
                ivec3 side = ivec3(x, y, z);
                vec3 d = vec3(side) + random3(home + side, cells, seed) - f;
                least = min(least, dot(d, d));
            }
    return 1. - sqrt(least);
}
float gradient(vec3 p, int cells, uint seed) {
    p *= float(cells);
    ivec3 home = ivec3(floor(p));
    vec3 f = p - vec3(home), s = f * f * f * (f * (f * 6. - 15.) + 10.);
    float corner[8];
    for (int i = 0; i < 8; i++) {
        ivec3 side = ivec3(i & 1, i >> 1 & 1, i >> 2);
        corner[i] = dot(2. * random3(home + side, cells, seed) - 1., f - vec3(side));
    }
    return mix(mix(mix(corner[0], corner[1], s.x), mix(corner[2], corner[3], s.x), s.y),
        mix(mix(corner[4], corner[5], s.x), mix(corner[6], corner[7], s.x), s.y), s.z);
}
// Red holds the shape of clouds, green the wear at their edges, blue a number for each cell and alpha where they stand.
vec4 noise(vec3 p) {
    float smooth1 = gradient(p, 4, 3u) + .5 * gradient(p, 8, 5u) + .25 * gradient(p, 16, 7u);
    float round1 = .625 * cellular(p, 4, 11u) + .25 * cellular(p, 8, 13u) + .125 * cellular(p, 16, 17u);
    float wear = .55 * cellular(p, 6, 19u) + .3 * cellular(p, 12, 23u) + .15 * cellular(p, 24, 29u);
    float place = gradient(p, 4, 31u) + .35 * gradient(p, 8, 37u);
    // Gradient noise joins the round cells into one mass.
    float mass = clamp(.5 + .75 * smooth1, 0., 1.);
    float shape = clamp((mix(round1, 1., mass * .55) - .35) / .6, 0., 1.);
    return vec4(shape, clamp((wear - .15) / .7, 0., 1.), random3(ivec3(p * float(NOISE)), NOISE, 41u).x, clamp(.5 + .8 * place, 0., 1.));
}

// Optical depth toward the sun above four heights of the layer, for the point where the light leaves its base.
vec4 shadow(vec2 texel) {
    vec3 l = normalize(SUN.xyz);
    vec3 p = vec3(CLOUD_MAP.x + texel.x / CLOUD_MAP.z, CLOUD_LAYER.x, CLOUD_MAP.y + texel.y / CLOUD_MAP.z);
    vec3 along = l * (CLOUD_LAYER.y / l.y);
    vec4 part = vec4(0.);
    // Integrate the four height bands in parallel, in order within each band.
    for (int k = 0; k < 8; k++) {
        vec4 t = (float(k) + vec4(.5, 8.5, 16.5, 24.5)) / 32.;
        part.x += cloudDensity(p + along * t.x, 1).x;
        part.y += cloudDensity(p + along * t.y, 1).x;
        part.z += cloudDensity(p + along * t.z, 1).x;
        part.w += cloudDensity(p + along * t.w, 1).x;
    }
    part *= length(along) / 32.;
    return vec4(part.x + part.y + part.z + part.w, part.y + part.z + part.w, part.z + part.w, part.w);
}

float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(.06711056, .00583715)))); }

void main() {
    if (PASS == 0) {
        ivec2 at = ivec2(gl_FragCoord.xy), slice = at >> 6;
        pixel = noise((vec3(at & (NOISE - 1), slice.y * 8 + slice.x) + .5) / float(NOISE));
        return;
    }
    if (PASS == 1) {
        pixel = shadow(gl_FragCoord.xy);
        return;
    }
    // Painted clouds take one color for each stroke, which is wider than four pixels.
    int part = CLOUD_FIELD.z > 0. ? 4 : 2;
    ivec2 size = textureSize(sceneDepth, 0), texel = part * ivec2(gl_FragCoord.xy);
    vec2 ndc = (vec2(texel) + .5 * float(part)) / vec2(size) * 2. - 1.;
    ndc.y = -ndc.y;
    vec4 far = fogMatrices[0] * vec4(ndc, 0., 1.);
    vec3 eye = EYE.xyz, ray = normalize(far.xyz / far.w - eye);
    vec2 span = cloudSpan(eye, ray);
    if (span.y <= span.x) {
        pixel = vec4(0., 0., 0., 1.);
        return;
    }
    // Only pixels that see past the whole layer use this picture. Where there are none around, leave it out.
    bool seen = false;
    for (int y = -4; y <= 5 && !seen; y += 3) {
        // Fetch the row together. Any sky texel admits this ray.
        int row = clamp(texel.y + y * part / 2, 0, size.y - 1);
        ivec4 x = clamp(texel.x + ivec4(-4, -1, 2, 5) * part / 2, 0, size.x - 1);
        vec4 depths = vec4(texelFetch(sceneDepth, ivec2(x.x, row), 0).r, texelFetch(sceneDepth, ivec2(x.y, row), 0).r,
            texelFetch(sceneDepth, ivec2(x.z, row), 0).r, texelFetch(sceneDepth, ivec2(x.w, row), 0).r);
        seen = any(lessThanEqual(depths, vec4(SKY_DEPTH)));
        for (int i = 0; i < 4 && !seen; i++) {
            vec4 hit = fogMatrices[0] * vec4(ndc, depths[i], 1.);
            seen = dot(hit.xyz / hit.w - eye, ray) >= span.y;
        }
    }
    // Blending keeps the sum below zero wherever such a pixel takes part.
    pixel = seen ? marchClouds(eye, ray, span, fract(dither(gl_FragCoord.xy) + PHASE)) : vec4(0., 0., 0., -10000.);
}
