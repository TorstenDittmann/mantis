#version 450
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
layout(location = 0) flat in vec3 colorScale;
layout(location = 1) in vec2 texCoord;
layout(location = 0) out vec4 pixel;

void main() {
    vec4 original = texture(sceneColor, texCoord);
    pixel = vec4(original.rgb * colorScale, original.a);
}
