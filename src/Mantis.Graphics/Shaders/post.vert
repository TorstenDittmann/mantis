#version 450
layout(set = 1, binding = 0) uniform Post { vec4 tint; vec4 lens; vec4 glow; vec4 grade[4]; };
layout(location = 0) flat out vec4 colorScale;
layout(location = 1) out vec2 texCoord;
layout(location = 2) flat out vec4 lensParameters;
layout(location = 3) flat out vec4 glowParameters;
#ifdef WGPU
// WGSL varyings cannot be arrays.
layout(location = 4) flat out vec4 grade0;
layout(location = 5) flat out vec4 grade1;
layout(location = 6) flat out vec4 grade2;
layout(location = 7) flat out vec4 grade3;
#else
layout(location = 4) flat out vec4 gradeParameters[4];
#endif

void main() {
    // One oversized triangle. UV (0, 0) is the top left in SDL's Y-up clip space.
    texCoord = vec2(gl_VertexIndex & 2, (gl_VertexIndex << 1) & 2);
    gl_Position = vec4(texCoord * vec2(2.0, -2.0) + vec2(-1.0, 1.0), 0.0, 1.0);
    colorScale = tint;
    lensParameters = lens;
    glowParameters = glow;
#ifdef WGPU
    grade0 = grade[0];
    grade1 = grade[1];
    grade2 = grade[2];
    grade3 = grade[3];
#else
    for (int i = 0; i < 4; i++) gradeParameters[i] = grade[i];
#endif
}
