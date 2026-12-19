#version 450
// Blend a project resolve function over the world after the transparent pass. One full-screen
// triangle reads the accumulation layer, the camera depth and the view ray of each pixel.
// The function returns premultiplied color: world = color.rgb + world * (1 - color.a).
#ifdef WEB
precision highp float;
precision highp int;
uniform highp sampler2D accumulationLayer;
uniform highp sampler2D sceneDepth;
uniform mat4 resolveInverse;
uniform vec4 resolveEye;
uniform vec4 resolveSun;
uniform vec4 resolveParameters[8];
#else
// Half-float sums from RenderPass.Accumulate batches, linearly filtered.
layout(set=2, binding=0) uniform texture2D accumulationLayerTexture; layout(set=2, binding=1) uniform sampler accumulationLayerSampler;
#define accumulationLayer sampler2D(accumulationLayerTexture, accumulationLayerSampler)
// Camera depth of every opaque surface, nearest texel.
layout(set=2, binding=2) uniform texture2D sceneDepthTexture; layout(set=2, binding=3) uniform sampler sceneDepthSampler;
#define sceneDepth sampler2D(sceneDepthTexture, sceneDepthSampler)
// The inverse camera, the eye and the time in seconds, the unit direction to the sun, then the parameters.
layout(set = 3, binding = 0, std140) uniform ResolveFrame {
    mat4 resolveInverse;
    vec4 resolveEye;
    vec4 resolveSun;
    vec4 resolveParameters[8];
};
#endif
layout(location = 0) out vec4 pixel;

struct ResolveInput {
    vec2 uv;
    vec2 pixel;
    vec2 size;
    vec4 layer;
    vec3 eye;
    vec3 ray;
    float depth;
    bool sky;
    vec3 sun;
    float time;
};
#ifdef CUSTOM
void resolve(inout vec4 color, ResolveInput i);
#endif

// The sky pins its depth to w, the far plane. Rasterizers may land that one or two ulps below 1:
// lavapipe from Mesa 26 divides as z * (1 / w). Anything this deep is sky.
const float SKY_DEPTH = .9999998;

float hash21(vec2 p) {
    vec3 a = fract(vec3(p.xyx) * vec3(.1031,.1030,.0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float noise2(vec2 p) {
    vec2 q = floor(p), f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(hash21(q),hash21(q+vec2(1,0)),f.x),
               mix(hash21(q+vec2(0,1)),hash21(q+vec2(1,1)),f.x),f.y);
}
// Hash of a lattice point in [0, 1).
float hash31(vec3 p) {
    p = fract(p * vec3(.1031, .1030, .0973));
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
}
// Smooth value noise in [0, 1] on a unit lattice.
float noise3(vec3 p) {
    vec3 q = floor(p), f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(mix(hash31(q), hash31(q+vec3(1,0,0)), f.x),
                   mix(hash31(q+vec3(0,1,0)), hash31(q+vec3(1,1,0)), f.x), f.y),
               mix(mix(hash31(q+vec3(0,0,1)), hash31(q+vec3(1,0,1)), f.x),
                   mix(hash31(q+vec3(0,1,1)), hash31(q+vec3(1,1,1)), f.x), f.y), f.z);
}
// Three independent value noises in [0, 1], for flow offsets and perturbed normals.
vec3 noise33(vec3 p) {
    return vec3(noise3(p), noise3(p + vec3(31.41, 17.29, 47.83)), noise3(p + vec3(-23.17, 59.91, 11.53)));
}
// Four octaves of value noise, each at twice the frequency and half the weight. Range [0, 1].
float fbm3(vec3 p) {
    float sum = 0., weight = .5;
    for (int k = 0; k < 4; k++) {
        sum += weight * noise3(p);
        p = p * 2.03 + vec3(17.1, 9.3, 5.7);
        weight *= .5;
    }
    return sum / .9375;
}

ivec2 mantisSize() { return textureSize(sceneDepth, 0); }

// Texel p, counted from the top left on every backend.
ivec2 mantisRow(ivec2 p) {
#ifdef WEB
    return ivec2(p.x, mantisSize().y - 1 - p.y);
#else
    return p;
#endif
}

// Accumulated values at pixel p, counted from the top left. Clamped to the edge.
vec4 layerTexel(ivec2 p) {
    return texelFetch(accumulationLayer, mantisRow(clamp(p, ivec2(0), mantisSize() - 1)), 0);
}

// Accumulated values at uv, counted from the top left, filtered between the four nearest pixels.
vec4 layerAt(vec2 uv) {
#ifdef WEB
    uv.y = 1. - uv.y;
#endif
    return textureLod(accumulationLayer, uv, 0.);
}

// Camera depth value in [0, 1] at uv. 1 is the sky.
float mantisDepth(vec2 uv) {
    ivec2 size = mantisSize();
    ivec2 p = clamp(ivec2(floor(uv * vec2(size))), ivec2(0), size - 1);
    return texelFetch(sceneDepth, mantisRow(p), 0).r;
}

// World point on the view ray through uv at a depth value.
vec3 mantisPoint(vec2 uv, float depth) {
    vec2 ndc = uv * 2. - 1.;
    // Clip space Y points up. uv counts from the top.
    ndc.y = -ndc.y;
    vec4 hit = resolveInverse * vec4(ndc, depth, 1.);
    return hit.xyz / hit.w;
}

// World position of the nearest opaque surface at uv, or of the far plane for the sky.
vec3 scenePoint(vec2 uv) { return mantisPoint(uv, mantisDepth(uv)); }

// Distance from the eye to the nearest opaque surface at uv.
float sceneDistance(vec2 uv) { return distance(scenePoint(uv), resolveEye.xyz); }

void main() {
    ivec2 size = mantisSize();
#ifdef WEB
    ivec2 frag = ivec2(gl_FragCoord.xy);
    ivec2 position = ivec2(frag.x, size.y - 1 - frag.y);
#else
    ivec2 position = min(ivec2(gl_FragCoord.xy), size - 1);
#endif
    ResolveInput i;
    i.pixel = vec2(position) + .5;
    i.size = vec2(size);
    i.uv = i.pixel / i.size;
    i.layer = layerTexel(position);
    i.eye = resolveEye.xyz;
    float depth = texelFetch(sceneDepth, mantisRow(position), 0).r;
    i.sky = depth >= SKY_DEPTH;
    vec3 path = mantisPoint(i.uv, depth) - i.eye;
    float dist = length(path);
    i.ray = dist > 1e-6 ? path / dist : normalize(mantisPoint(i.uv, 1.) - mantisPoint(i.uv, 0.));
    i.depth = dist < 1e30 ? dist : 1e30;
    i.sun = resolveSun.xyz;
    i.time = resolveEye.w;
    vec4 color = vec4(0.);
#ifdef CUSTOM
    resolve(color, i);
#endif
    // Blending keeps the world's alpha.
    pixel = color;
}
