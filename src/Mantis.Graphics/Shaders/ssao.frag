#version 450
// Screen-space ambient occlusion. The first draw tests points in a hemisphere around each pixel
// of the camera depth prepass. The second averages a 4 x 4 block of the result, which removes the
// rotation pattern, and skips neighbors at a different distance, so edges stay sharp. The lit
// shaders multiply indirect light by the blurred value. At half resolution the first
// draw traces one of each 2 x 2 pixels, and the second averages the 4 x 4 traced pixels around each full one.
layout(set = 2, binding = 0) uniform sampler2D sceneDepth;
layout(set = 2, binding = 1) uniform sampler2D rawOcclusion;
// Matches ReflectionBuffer.Occlusion: camera and inverse, radius, intensity, samples and mode, then the eye and
// the full pixels per traced one along each axis.
layout(set = 3, binding = 0, std140) uniform Occlusion {
    mat4 occlusionMatrices[2];
    vec4 occlusionData[2];
};
layout(location = 0) out vec4 pixel;

const float pi = 3.141592653589793;
// The camera's depth runs from 1 at the near plane to 0 at the far one, where the sky stays.
const float SKY_DEPTH = 0.;
// A hemisphere around +Z. Short offsets come first, so eight samples still cover the range.
const vec3 kernel[16] = vec3[16](
    vec3(0.0237, 0.0000, 0.1008),
    vec3(0.3022, 0.1104, 0.2110),
    vec3(-0.1743, -0.0308, 0.0631),
    vec3(-0.3897, -0.2258, 0.5282),
    vec3(0.0112, -0.1276, 0.0302),
    vec3(0.1683, -0.3597, 0.3440),
    vec3(-0.0634, 0.2358, 0.1204),
    vec3(-0.2552, 0.3630, 0.7727),
    vec3(-0.0672, 0.0615, 0.0686),
    vec3(-0.4108, 0.1696, 0.0797),
    vec3(0.1110, -0.0706, 0.1844),
    vec3(0.7099, -0.1561, 0.3070),
    vec3(0.0672, 0.0876, 0.1106),
    vec3(0.1740, 0.5548, 0.1715),
    vec3(-0.0586, -0.1128, 0.2991),
    vec3(-0.1116, -0.8615, 0.4953));

ivec2 size() { return textureSize(sceneDepth, 0); }

// Texture coordinates of a point in normalized device coordinates. Rows start at the top.
vec2 toUV(vec2 ndc) {
    vec2 uv = ndc * .5 + .5;
    uv.y = 1. - uv.y;
    return uv;
}

vec3 positionAt(ivec2 p, float depth) {
    vec2 uv = (vec2(p) + .5) / vec2(size());
    vec2 ndc = uv * 2. - 1.;
    ndc.y = -ndc.y;
    vec4 h = occlusionMatrices[1] * vec4(ndc, depth, 1.);
    return h.xyz / h.w;
}

float depthAt(ivec2 p) { return texelFetch(sceneDepth, clamp(p, ivec2(0), size() - 1), 0).r; }

// The neighbor in each direction with the smaller step keeps silhouettes from bending the normal.
vec3 reconstructNormal(ivec2 p, vec3 center, vec3 eye) {
    vec3 left = positionAt(p - ivec2(1, 0), depthAt(p - ivec2(1, 0)));
    vec3 right = positionAt(p + ivec2(1, 0), depthAt(p + ivec2(1, 0)));
    vec3 down = positionAt(p - ivec2(0, 1), depthAt(p - ivec2(0, 1)));
    vec3 up = positionAt(p + ivec2(0, 1), depthAt(p + ivec2(0, 1)));
    vec3 dx = distance(right, center) < distance(center, left) ? right - center : center - left;
    vec3 dy = distance(up, center) < distance(center, down) ? up - center : center - down;
    vec3 n = cross(dx, dy);
    float len = length(n);
    n = len > 1e-12 ? n / len : vec3(0., 1., 0.);
    return dot(n, eye - center) < 0. ? -n : n;
}

// The first draw keeps each traced pixel's depth beside its occlusion, so the second reads one image instead of two.
// 24 bits of its root hold a distance to far less than the blur's tolerance. The sky is zero, which no other depth reaches.
vec3 packDepth(float depth) {
    // At the near plane adding half can round up to 2^24 and overflow the high byte.
    float bits = min(floor(sqrt(depth) * 16777215. + .5), 16777215.);
    float high = floor(bits / 65536.), rest = bits - high * 65536.;
    float middle = floor(rest / 256.);
    return vec3(high, middle, rest - middle * 256.) / 255.;
}
float unpackDepth(vec3 v) {
    float root = dot(roundEven(v * 255.), vec3(65536., 256., 1.)) / 16777215.;
    return root * root;
}

int stride() { return max(int(occlusionData[1].w), 1); }

// Independent depth lookups. Keep the sample order so the sum rounds as in the scalar loop.
float occlusionAt(vec3 s, vec3 center, vec3 eye, float radius) {
    vec4 clip = occlusionMatrices[0] * vec4(s, 1.);
    // Mask the contribution after the fetch so adjacent taps can be in flight together.
    vec2 ndc = clip.xy / (clip.w > 0. ? clip.w : 1.);
    bool onScreen = clip.w > 0. && all(lessThanEqual(abs(ndc), vec2(1.)));
    ivec2 q = ivec2(floor(toUV(clamp(ndc, -1., 1.)) * vec2(size())));
    float d = depthAt(q);
    vec3 surface = positionAt(q, d > SKY_DEPTH ? d : 1.);
    float hidden = distance(eye, s) - distance(eye, surface);
    float range = distance(surface, center);
    float weight = range <= radius ? 1. : clamp(2. - range / radius, 0., 1.);
    return onScreen && d > SKY_DEPTH && hidden > .02 * radius ? weight : 0.;
}

vec4 trace(ivec2 traced) {
    ivec2 p = min(traced * stride(), size() - 1);
    float depth = depthAt(p);
    if (depth <= SKY_DEPTH) return vec4(1., 0., 0., 0.);
    vec3 eye = occlusionData[1].xyz;
    vec3 center = positionAt(p, depth);
    vec3 n = reconstructNormal(p, center, eye);
    // Sixteen rotations in a 4 x 4 block. The blur pass averages exactly one block.
    float angle = float((traced.x & 3) + 4 * (traced.y & 3)) * (2. * pi / 16.);
    vec3 helper = abs(n.y) < .99 ? vec3(0., 1., 0.) : vec3(1., 0., 0.);
    vec3 t0 = normalize(cross(helper, n));
    vec3 b0 = cross(n, t0);
    vec3 t = t0 * cos(angle) + b0 * sin(angle);
    vec3 b = cross(n, t);
    float radius = occlusionData[0].x;
    int samples = int(occlusionData[0].z);
    float occluded = 0.;
    // Start just off the surface, so a flat floor never occludes itself.
    vec3 origin = center + n * (.02 * radius);
    // Constant indices keep the kernel out of per-pixel, dynamically indexed private storage.
#define TAP(I) occlusionAt(origin + (t * kernel[I].x + b * kernel[I].y + n * kernel[I].z) * radius, center, eye, radius)
    // Keep constant indices and sum in kernel order. The last group may be partial.
#define GROUP(I) if (samples >= I+4) { \
        vec4 taps = vec4(TAP(I), TAP(I+1), TAP(I+2), TAP(I+3)); \
        occluded += taps.x; occluded += taps.y; occluded += taps.z; occluded += taps.w; \
    } else { \
        if (samples > I) occluded += TAP(I); \
        if (samples > I+1) occluded += TAP(I+1); \
        if (samples > I+2) occluded += TAP(I+2); \
    }
    GROUP(0) GROUP(4) GROUP(8) GROUP(12)
#undef GROUP
#undef TAP
    float ao = 1. - occluded / float(max(samples, 1));
    return vec4(clamp(1. - occlusionData[0].y * (1. - ao), 0., 1.), packDepth(depth));
}

float blur(ivec2 p) {
    float depth = depthAt(p);
    if (depth <= SKY_DEPTH) return 1.;
    // Distance along the view direction. The x and y of a pixel do not change it, with a perspective or an
    // orthographic camera, so it is a ratio of two lines in the stored depth and each neighbor stays cheap.
    mat4 unproject = occlusionMatrices[1];
    vec3 forward = normalize(cross(unproject[0].xyz, unproject[1].xyz));
    vec2 slope = vec2(dot(forward, unproject[2].xyz - occlusionData[1].xyz * unproject[2].w), unproject[2].w);
    vec2 start = vec2(dot(forward, unproject[3].xyz - occlusionData[1].xyz * unproject[3].w), unproject[3].w);
    vec2 along = start + slope * depth;
    float reference = along.x / along.y, tolerance = .05 * abs(reference) + .02;
    float sum = 0., weight = 0.;
    // The traced pixel nearest to this one, and its block of sixteen rotations around this one.
    ivec2 middle = (p + stride() / 2) / stride(), last = textureSize(rawOcclusion, 0) - 1;
#define LOAD(X,Y) texelFetch(rawOcclusion, clamp(middle + ivec2(X, Y), ivec2(0), last), 0)
#define NEIGHBOR(raw) { \
        float d = unpackDepth(raw.gba); \
        vec2 at = start + slope * d; \
        bool keep = d > SKY_DEPTH && abs(at.x / at.y - reference) <= tolerance; \
        sum += keep ? raw.r : 0.; \
        weight += keep ? 1. : 0.; \
    }
#define ROW(Y) { \
        vec4 a = LOAD(-2,Y), b = LOAD(-1,Y), c = LOAD(0,Y), e = LOAD(1,Y); \
        NEIGHBOR(a) NEIGHBOR(b) NEIGHBOR(c) NEIGHBOR(e) \
    }
    ROW(-2) ROW(-1) ROW(0) ROW(1)
#undef ROW
#undef NEIGHBOR
#undef LOAD
    // A thin foreground surface can fall between all the half-size samples.
    // With no depth match, leave it clear of the shadow behind it.
    return weight > 0. ? sum / weight : 1.;
}

void main() {
    ivec2 p = ivec2(gl_FragCoord.xy);
    pixel = occlusionData[0].w > .5 ? vec4(vec3(blur(p)), 1.) : trace(p);
}
