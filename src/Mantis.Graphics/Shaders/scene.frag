#version 450
layout(set = 2, binding = 0) uniform sampler2D atlas;
layout(location = 0) in vec4 litColor;
layout(location = 1) in vec2 texCoord;
layout(location = 0) out vec4 pixel;

void main() {
    pixel = texture(atlas, texCoord) * litColor;
    if (pixel.a < 0.01) discard;
}
