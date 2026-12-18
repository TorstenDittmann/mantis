#version 450
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
// Half-resolution glow in exposed linear light. Read only when glow.x is positive.
layout(set = 2, binding = 1) uniform sampler2D bloomColor;
layout(location = 0) flat in vec4 colorScale;
layout(location = 1) in vec2 texCoord;
// Pixel size, scanline and vignette amounts, then 1 to write linear values to an sRGB view texture.
layout(location = 2) flat in vec4 lens;
// Bloom intensity.
layout(location = 3) flat in vec4 glow;
layout(location = 0) out vec4 pixel;

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

vec3 srgbToLinear(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(pow((c + .055) / 1.055, vec3(2.4)), c / 12.92, lessThanEqual(c, vec3(.04045)));
}

void main() {
    // Source and target share a size. Count pixels from the top left, like the WebGL pass.
    ivec2 size = textureSize(sceneColor, 0);
    ivec2 position = min(ivec2(texCoord * vec2(size)), size - 1);
    int block = max(int(lens.x), 1);
    ivec2 source = min(position / block * block + block / 2, size - 1);
    vec4 original = texelFetch(sceneColor, source, 0);
    vec3 rgb;
    if (colorScale.w > 0.) {
        // Exposure multiplier, fitted ACES curve, linear tint, then one display transfer.
        vec3 x = max(original.rgb, vec3(0.)) * colorScale.w;
        // Glow follows the lens blocks, so pixelated frames bloom in whole blocks.
        if (glow.x > 0.) x += texture(bloomColor, (vec2(source) + .5) / vec2(size)).rgb * glow.x;
        vec3 mapped = clamp(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0., 1.);
        rgb = linearToSrgb(mapped * colorScale.rgb);
    } else {
        rgb = original.rgb * colorScale.rgb;
    }
    if (((position.y / block) & 1) == 1) rgb *= 1. - lens.y;
    vec2 offset = (vec2(position) + .5) / vec2(size) - .5;
    rgb *= 1. - lens.z * min(2. * dot(offset, offset), 1.);
    pixel = vec4(lens.w > 0. ? srgbToLinear(rgb) : rgb, original.a);
}
