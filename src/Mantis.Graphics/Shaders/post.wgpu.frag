#version 450
// Grade the world into the screen or a view texture. A project screen function follows the template when CUSTOM is defined.
layout(set=2, binding=0) uniform texture2D sceneColorTexture; layout(set=2, binding=1) uniform sampler sceneColorSampler;
#define sceneColor sampler2D(sceneColorTexture, sceneColorSampler)
// Half-resolution glow in exposed linear light. Read only when the bloom intensity is positive.
layout(set=2, binding=2) uniform texture2D bloomColorTexture; layout(set=2, binding=3) uniform sampler bloomColorSampler;
#define bloomColor sampler2D(bloomColorTexture, bloomColorSampler)
layout(location = 0) flat in vec4 colorScale;
layout(location = 1) in vec2 texCoord;
// Pixel size (negative for a row count), scanline and vignette amounts, then 1 to write
// linear values to an sRGB view texture.
layout(location = 2) flat in vec4 lens;
// Automatic exposure in stops at texel (0, 0). Read only when glow.y is 1.
layout(set=2, binding=4) uniform texture2D exposureMapTexture; layout(set=2, binding=5) uniform sampler exposureMapSampler;
#define exposureMap sampler2D(exposureMapTexture, exposureMapSampler)
// Bloom intensity, 1 to read the automatic exposure, then how many times brighter than white the output can get.
// That last value is 1 for a standard display.
layout(location = 3) flat in vec4 glow;
// Color grading: white balance and contrast, lift and saturation, gamma and an active flag, gain and dark hue.
// WGSL varyings cannot be arrays.
layout(location = 4) flat in vec4 grade0;
layout(location = 5) flat in vec4 grade1;
layout(location = 6) flat in vec4 grade2;
layout(location = 7) flat in vec4 grade3;
#define grade vec4[4](grade0, grade1, grade2, grade3)
#define glowAmount glow.x
#define autoExposure glow.y
#define headroom glow.z
layout(location = 0) out vec4 pixel;

#ifdef CUSTOM
// Parameters come from the ScreenEffect. screenFrame holds Lens.Time.
layout(set = 3, binding = 0, std140) uniform ScreenParameters { vec4 screenParameters[8]; vec4 screenFrame; };
struct ScreenInput {
    vec2 uv;
    vec2 pixel;
    vec2 size;
    vec2 block;
    float blockSize;
    float time;
};
void screen(inout vec3 color, ScreenInput i);
#endif

float hash21(vec2 p) {
    vec3 a = fract(vec3(p.xyx) * vec3(.1031,.1030,.0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float noise2(vec2 p) {
    vec2 q = floor(p), f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(hash21(q),hash21(q+vec2(1,0)),f.x),
               mix(hash21(q+vec2(0,1)),hash21(q+vec2(1,1)),f.x),f.y);
}
// Ordered dither threshold in [0, 1) for a 4x4 Bayer matrix.
float bayer4(vec2 p) {
    ivec2 q = ivec2(mod(floor(p), 4.));
    int b = ((q.x ^ q.y) & 1) * 8 + (q.y & 1) * 4 + (((q.x ^ q.y) >> 1) & 1) * 2 + ((q.y >> 1) & 1);
    return (float(b) + .5) / 16.;
}

// The transfer goes on above one on an HDR screen, where one stays the white of the interface.
vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., max(headroom, 1.));
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

vec3 srgbToLinear(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(pow((c + .055) / 1.055, vec3(2.4)), c / 12.92, lessThanEqual(c, vec3(.04045)));
}

// Read the world at a pixel counted from the top left.
vec4 mantisTexel(ivec2 p) {
    return texelFetch(sceneColor, p, 0);
}

// Glow at uv, counted from the top left.
vec3 mantisBloom(vec2 uv) {
    return texture(bloomColor, uv).rgb;
}

// The fitted ACES curve. With headroom it stays the same up to an exposed value of a half, then leaves it at the same slope
// and approaches the headroom instead of one.
vec3 toneMap(vec3 x) {
    vec3 mapped = clamp(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0., 1.);
    if (headroom <= 1.) return mapped;
    const float knee = .6163069, slope = .6510820;
    float room = headroom - knee;
    vec3 t = max(x - .5, vec3(0.)) * slope / room;
    return max(mapped, mix(mapped, knee + room * t / (1. + t), greaterThan(x, vec3(.5))));
}

// Exposure multiplier, bloom, white balance, contrast and saturation, fitted ACES curve, lift,
// gain and gamma, linear tint, then one display transfer. uv locates the pixel for bloom, counted
// from the top left. See docs/post-effects.md#color-grading.
vec3 mantisGrade(vec3 original, vec2 uv) {
    if (colorScale.w > 0.) {
        float exposure = colorScale.w;
        if (autoExposure > 0.) exposure *= exp2(texelFetch(exposureMap, ivec2(0), 0).x);
        vec3 x = max(original, vec3(0.)) * exposure;
        if (glowAmount > 0.) x += mantisBloom(uv) * glowAmount;
        bool graded = grade[2].w > 0.;
        if (graded) {
            x *= grade[0].rgb;
            x = .18 * pow(max(x, vec3(1e-10)) / .18, vec3(grade[0].w));
            float l = dot(x, vec3(.2126, .7152, .0722));
            x = max(vec3(l) + (x - vec3(l)) * grade[1].w, vec3(0.));
        }
        vec3 mapped = toneMap(x);
        if (graded && grade[3].w > 0.) {
            // The toe of the curve squares dark light in each channel, which turns brown into red. Map the strongest channel
            // instead and keep its ratio to the others, less and less toward the middle tones.
            float strongest = max(max(x.r, x.g), max(x.b, 1e-6));
            mapped = mix(mapped, x * (toneMap(vec3(strongest)).x / strongest), grade[3].w * (1. - smoothstep(.05, .5, strongest)));
        }
        if (graded) {
            // Lift fades out at white and gamma keeps it, so both leave brighter values to gain.
            mapped = clamp(mapped * grade[3].rgb + grade[1].rgb * max(1. - mapped, 0.), 0., max(headroom, 1.));
            mapped = mix(pow(mapped, 1. / grade[2].rgb), mapped, greaterThan(mapped, vec3(1.)));
        }
        return linearToSrgb(mapped * colorScale.rgb);
    }
    return original * colorScale.rgb;
}

// Graded display color of the world at uv, counted from the top left. Nearest texel.
vec3 screenColor(vec2 uv) {
    ivec2 size = textureSize(sceneColor, 0);
    ivec2 p = clamp(ivec2(floor(uv * vec2(size))), ivec2(0), size - 1);
    return mantisGrade(mantisTexel(p).rgb, (vec2(p) + .5) / vec2(size));
}

void main() {
    // Source and target share a size. Count pixels from the top left on every backend.
    ivec2 size = textureSize(sceneColor, 0);
    ivec2 position = min(ivec2(texCoord * vec2(size)), size - 1);
    float blockSize = lens.x < 0. ? max(float(size.y) / -lens.x, 1.) : max(lens.x, 1.);
    // Pixel centers never land on a block edge, so a fractional block size has no rounding ties.
    vec2 block = floor((vec2(position) + .5) / blockSize);
    ivec2 source = min(ivec2((block + .5) * blockSize), size - 1);
    vec4 original = mantisTexel(source);
    // Glow follows the lens blocks, so pixelated frames bloom in whole blocks.
    vec3 rgb = mantisGrade(original.rgb, (vec2(source) + .5) / vec2(size));
    if ((int(block.y) & 1) == 1) rgb *= 1. - lens.y;
    vec2 offset = (vec2(position) + .5) / vec2(size) - .5;
    rgb *= 1. - lens.z * min(2. * dot(offset, offset), 1.);
#ifdef CUSTOM
    ScreenInput i;
    i.uv = (vec2(source) + .5) / vec2(size);
    i.pixel = vec2(position) + .5;
    i.size = vec2(size);
    i.block = block;
    i.blockSize = blockSize;
    i.time = screenFrame.x;
    screen(rgb, i);
#endif
    pixel = vec4(lens.w > 0. ? srgbToLinear(rgb) : rgb, original.a);
}
