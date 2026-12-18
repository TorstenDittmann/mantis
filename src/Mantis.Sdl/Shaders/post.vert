#version 450
layout(set = 1, binding = 0) uniform Post { vec4 tint; vec4 lens; vec4 glow; vec4 grade[4]; };
layout(location = 0) flat out vec4 colorScale;
layout(location = 1) out vec2 texCoord;
layout(location = 2) flat out vec4 lensParameters;
layout(location = 3) flat out vec4 glowParameters;
layout(location = 4) flat out vec4 gradeParameters[4];

void main() {
    // One oversized triangle. UV (0, 0) is the top left in SDL's Y-up clip space.
    texCoord = vec2(gl_VertexIndex & 2, (gl_VertexIndex << 1) & 2);
    gl_Position = vec4(texCoord * vec2(2.0, -2.0) + vec2(-1.0, 1.0), 0.0, 1.0);
    colorScale = tint;
    lensParameters = lens;
    glowParameters = glow;
    for (int i = 0; i < 4; i++) gradeParameters[i] = grade[i];
}
