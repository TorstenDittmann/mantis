#version 450
layout(set = 1, binding = 0) uniform Camera { mat4 viewProjection; };
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
// WGSL takes matrix attributes as four columns.
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
#define model mat4(model0, model1, model2, model3)
layout(location = 8) in vec4 tint;

layout(location = 0) out vec4 litColor;
layout(location = 1) out vec2 texCoord;

void main() {
    // A row of each System.Numerics matrix arrives as a GLSL column.
    gl_Position = viewProjection * model * vec4(position, 1.0);
    float light = 1.0;
    if (normal != vec3(0.0)) {
        // As in lit.vert, keep normals perpendicular to faces under independent axis scales.
        mat3 m = mat3(model);
        vec3 lengths = vec3(dot(m[0], m[0]), dot(m[1], m[1]), dot(m[2], m[2]));
        vec3 n = normalize(m * (normal / max(lengths, vec3(.0000001))));
        light = 0.58 + 0.42 * max(dot(n, normalize(vec3(-0.5, 1.0, 0.35))), 0.0);
    }
    litColor = color * tint * vec4(vec3(light), 1.0);
    texCoord = uv;
}
