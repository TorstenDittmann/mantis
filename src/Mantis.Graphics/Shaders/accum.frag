#version 450
// Add one splat into the half-float accumulation layer. Fragments behind the camera depth
// add nothing, and the soft distance fades values near the opaque surface behind them.
layout(set = 2, binding = 0) uniform sampler2D sceneDepth;
// The inverse camera, then the eye and the soft distance in world units, zero for a hard edge.
layout(set = 3, binding = 0, std140) uniform AccumulationFrame { mat4 inverseViewProjection; vec4 eyeSoft; };
layout(location = 0) in vec4 value;
layout(location = 1) in vec2 footprint;
layout(location = 2) in vec3 world;
layout(location = 0) out vec4 pixel;

// The sky pins its depth to w, the far plane. Rasterizers may land that one or two ulps below 1:
// lavapipe from Mesa 26 divides as z * (1 / w). Anything this deep is sky.
const float SKY_DEPTH = .9999998;

void main() {
    ivec2 size = textureSize(sceneDepth, 0);
    ivec2 texel = min(ivec2(gl_FragCoord.xy), size - 1);
    float depth = texelFetch(sceneDepth, texel, 0).r;
    if (gl_FragCoord.z > depth) discard;
    float r = clamp(1.0 - dot(footprint, footprint), 0.0, 1.0);
    float weight = r * r;
    if (eyeSoft.w > 0.0 && depth < SKY_DEPTH) {
        vec2 ndc = (gl_FragCoord.xy / vec2(size)) * 2.0 - 1.0;
        ndc.y = -ndc.y;
        vec4 hit = inverseViewProjection * vec4(ndc, depth, 1.0);
        float behind = distance(hit.xyz / hit.w, eyeSoft.xyz) - distance(world, eyeSoft.xyz);
        weight *= clamp(behind / eyeSoft.w, 0.0, 1.0);
    }
    pixel = value * weight;
}
