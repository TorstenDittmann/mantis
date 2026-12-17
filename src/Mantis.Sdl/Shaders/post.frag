#version 450
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
layout(location = 0) flat in vec4 colorScale;
layout(location = 1) in vec2 texCoord;
layout(location = 0) out vec4 pixel;

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

void main() {
    vec4 original = texture(sceneColor, texCoord);
    if (colorScale.w > 0.) {
        // Exposure multiplier, fitted ACES curve, linear tint, then one display transfer.
        vec3 x = max(original.rgb, vec3(0.)) * colorScale.w;
        vec3 mapped = clamp(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0., 1.);
        pixel = vec4(linearToSrgb(mapped * colorScale.rgb), original.a);
    } else {
        pixel = vec4(original.rgb * colorScale.rgb, original.a);
    }
}
