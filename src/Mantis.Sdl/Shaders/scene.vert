#version 450
layout(set = 1, binding = 0) uniform Camera { mat4 viewProjection; };
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
layout(location = 4) in mat4 model;
layout(location = 8) in vec4 tint;

layout(location = 0) out vec4 litColor;
layout(location = 1) out vec2 texCoord;

void main() {
    // A row of each System.Numerics matrix arrives as a GLSL column.
    gl_Position = viewProjection * model * vec4(position, 1.0);
    float light = 1.0;
    if (normal != vec3(0.0)) {
        vec3 n = normalize(mat3(model) * normal);
        light = 0.58 + 0.42 * max(dot(n, normalize(vec3(-0.5, 1.0, 0.35))), 0.0);
    }
    litColor = color * tint * vec4(vec3(light), 1.0);
    texCoord = uv;
}
