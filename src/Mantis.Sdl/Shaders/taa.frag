#version 450
// Temporal anti-aliasing resolve. Blend this frame's jittered world with the history reprojected
// along the motion vectors. The history is clipped to the 3x3 neighborhood of the new frame, so
// moving objects leave no trail and newly revealed surfaces take the new color. Bright pixels
// are weighted down before blending, so highlights do not flicker. WebGL builds this program from
// the same source with the post vertex stage of webgl.js.
#ifdef WEB
precision highp float;
precision highp int;
uniform highp sampler2D sceneColor;
uniform highp sampler2D historyColor;
uniform highp sampler2D motionVectors;
uniform highp sampler2D previousMotion;
// Feedback, exposure for the brightness weight, 1 on a history reset, unused.
uniform vec4 temporalBlend;
#define blend temporalBlend
// WebGL textures start at the bottom row, like normalized device coordinates.
const float rowDirection = .5;
#else
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
layout(set = 2, binding = 1) uniform sampler2D historyColor;
layout(set = 2, binding = 2) uniform sampler2D motionVectors;
// The previous frame's motion vectors, to recognize history that belonged to another surface.
layout(set = 2, binding = 3) uniform sampler2D previousMotion;
layout(location = 0) flat in vec4 blend;
layout(location = 1) in vec2 texCoord;
// SDL textures start at the top row. Positive Y in normalized device coordinates points up.
const float rowDirection = -.5;
#endif
layout(location = 0) out vec4 pixel;
// Share of the clipped history in a pixel that does not move.
#define STILL_CLIP .5

float luma(vec3 c) { return dot(c, vec3(.2126, .7152, .0722)); }
// Compress bright values before comparing and blending. Invert with fromWeighted.
vec3 toWeighted(vec3 c) { return c / (1. + luma(c) * blend.y); }
vec3 fromWeighted(vec3 c) { return c / max(1. - luma(c) * blend.y, 1e-4); }
vec3 toYCoCg(vec3 c) {
    return vec3(dot(c, vec3(.25, .5, .25)), dot(c, vec3(.5, 0., -.5)), dot(c, vec3(-.25, .5, -.25)));
}
vec3 fromYCoCg(vec3 c) { return vec3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }

vec3 neighbor(ivec2 p, ivec2 size) {
    return toYCoCg(toWeighted(max(texelFetch(sceneColor, clamp(p, ivec2(0), size - 1), 0).rgb, vec3(0.))));
}

// Catmull-Rom history from five bilinear taps. Sharper than a single bilinear sample.
vec3 history(vec2 uv, vec2 size) {
    vec2 position = uv * size;
    vec2 center = floor(position - .5) + .5;
    vec2 f = position - center;
    vec2 w0 = f * (-.5 + f * (1. - .5 * f));
    vec2 w1 = 1. + f * f * (-2.5 + 1.5 * f);
    vec2 w2 = f * (.5 + f * (2. - 1.5 * f));
    vec2 w3 = f * f * (-.5 + .5 * f);
    vec2 w12 = w1 + w2;
    vec2 t0 = (center - 1.) / size, t3 = (center + 2.) / size;
    vec2 t12 = (center + w2 / w12) / size;
    vec3 sum = texture(historyColor, vec2(t12.x, t0.y)).rgb * (w12.x * w0.y)
             + texture(historyColor, vec2(t0.x, t12.y)).rgb * (w0.x * w12.y)
             + texture(historyColor, t12).rgb * (w12.x * w12.y)
             + texture(historyColor, vec2(t3.x, t12.y)).rgb * (w3.x * w12.y)
             + texture(historyColor, vec2(t12.x, t3.y)).rgb * (w12.x * w3.y);
    float weight = w12.x * w0.y + w0.x * w12.y + w12.x * w12.y + w3.x * w12.y + w12.x * w3.y;
    return max(sum / weight, vec3(0.));
}

// Move the history toward the neighborhood mean until it lies inside the box.
vec3 clipToBox(vec3 value, vec3 low, vec3 high) {
    vec3 center = .5 * (high + low), extent = .5 * (high - low) + 1e-5;
    vec3 offset = value - center;
    vec3 units = abs(offset / extent);
    float largest = max(units.x, max(units.y, units.z));
    return largest > 1. ? center + offset / largest : value;
}

void main() {
    ivec2 size = textureSize(sceneColor, 0);
    ivec2 p = ivec2(gl_FragCoord.xy);
    vec4 current = texelFetch(sceneColor, p, 0);
    // A reset frame shows the new frame alone, exactly as it would look without TAA.
    if (blend.z > .5) {
        pixel = current;
        return;
    }
    vec3 m1 = vec3(0.), m2 = vec3(0.), low = vec3(1e9), high = vec3(-1e9);
    vec2 pixels = vec2(size) * .5;
    // The fastest motion around the pixel, counting a coverage change as motion.
    float moving = 0.;
    float nearest = 2.;
    ivec2 closest = p;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            ivec2 q = p + ivec2(x, y);
            vec3 c = neighbor(q, size);
            m1 += c;
            m2 += c * c;
            low = min(low, c);
            high = max(high, c);
            // Take the motion of the nearest surface around the pixel, so edges move with the object.
            vec4 m = texelFetch(motionVectors, clamp(q, ivec2(0), size - 1), 0);
            moving = max(moving, length(m.xy * pixels) * step(.75, m.w) + float(m.w > 0. && m.w < .75) * 4.);
            if (m.w > 0. && m.z < nearest) {
                nearest = m.z;
                closest = clamp(q, ivec2(0), size - 1);
            }
        }
    vec4 motion = texelFetch(motionVectors, closest, 0);
    vec2 uv = (vec2(p) + .5) / vec2(size);
    vec2 previous = uv - motion.xy * vec2(.5, rowDirection) * step(.75, motion.w);
    vec3 now = toWeighted(max(current.rgb, vec3(0.)));
    if (motion.w > 0. && motion.w < .75 || any(lessThan(previous, vec2(0.))) || any(greaterThan(previous, vec2(1.)))) {
        pixel = current;
        return;
    }
    // Clip to the variance box, limited to the actual range of the neighborhood.
    vec3 mean = m1 / 9., deviation = sqrt(max(m2 / 9. - mean * mean, vec3(0.)));
    low = max(low, mean - deviation * 1.25);
    high = min(high, mean + deviation * 1.25);
    vec3 raw = toYCoCg(toWeighted(history(previous, vec2(size))));
    vec3 past = clipToBox(raw, low, high);
    // A pixel in a still neighborhood keeps part of its unclipped history, so features thinner
    // than a pixel, which only some jitter offsets cover, do not vanish. A quarter pixel of motion
    // nearby clips fully, in this frame or around the history's place in the previous frame, so
    // the wall a moving box uncovers takes its own color at once. A surface up to 12 pixels away
    // that moved at least as far as its distance, in this frame or the previous one, may have
    // uncovered this pixel recently.
    ivec2 origin = ivec2(previous * vec2(size));
    for (int ring = 0; ring < 3; ring++) {
        float radius = 3. * float(1 << ring);
        for (int k = 0; k < 16; k++) {
            float angle = float(k) * .3926991;
            ivec2 offset = ivec2(round(vec2(cos(angle), sin(angle)) * radius));
            vec4 m = texelFetch(motionVectors, clamp(p + offset, ivec2(0), size - 1), 0);
            vec4 n = texelFetch(previousMotion, clamp(origin + offset, ivec2(0), size - 1), 0);
            if (m.w > .75 && length(m.xy * pixels) >= radius - 2.) moving = 1.;
            if (n.w > .75 && length(n.xy * pixels) >= radius - 2.) moving = 1.;
        }
    }
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            vec4 m = texelFetch(previousMotion, clamp(origin + ivec2(x, y), ivec2(0), size - 1), 0);
            moving = max(moving, length(m.xy * pixels) * step(.75, m.w) + float(m.w > 0. && m.w < .75) * 4.);
        }
    past = mix(raw, past, mix(STILL_CLIP, 1., clamp(moving * 4., 0., 1.)));
    vec3 result = mix(toYCoCg(now), past, blend.x);
    pixel = vec4(max(fromWeighted(fromYCoCg(result)), vec3(0.)), current.a);
}
