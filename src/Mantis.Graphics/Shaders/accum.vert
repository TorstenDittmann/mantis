#version 450
// Splat RenderPass.Accumulate batches into the accumulation layer. The vertex color times the
// instance color is the value each fragment adds. The UV square spans the soft footprint.
layout(set = 1, binding = 0) uniform Accumulation { mat4 viewProjection; };
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
#ifdef WGPU
// WGSL takes matrix attributes as four columns.
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
#define model mat4(model0, model1, model2, model3)
#else
layout(location = 4) in mat4 model;
#endif
layout(location = 8) in vec4 tint;

layout(location = 0) out vec4 value;
layout(location = 1) out vec2 footprint;
layout(location = 2) out vec3 world;

void main() {
    // A row of each System.Numerics matrix arrives as a GLSL column.
    vec4 p = model * vec4(position, 1.0);
    gl_Position = viewProjection * p;
    value = color * tint;
    // UV (0, 0) to (1, 1) maps to (-1, -1) to (1, 1). The footprint is 1 at the center and 0 on the circle.
    footprint = uv * 2.0 - 1.0;
    world = p.xyz;
}
