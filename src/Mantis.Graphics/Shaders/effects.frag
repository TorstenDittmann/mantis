#version 450
// Post effects that run in exposed linear light before bloom and the tone curve: exposure
// metering and adaptation, depth of field and motion blur. WebGL builds this program from the
// same source with the post vertex stage of webgl.js. Every step counts pixels from the top left,
// so SDL (top row first) and WebGL (bottom row first) gather the same texels.
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
uniform highp sampler2D effectSource;
uniform highp sampler2D effectAux;
uniform highp sampler2D effectExtra;
uniform vec4 effectMode;
uniform vec4 effectData[3];
uniform vec4 effectTaps[48];
#else
layout(set = 2, binding = 0) uniform sampler2D effectSource;
layout(set = 2, binding = 1) uniform sampler2D effectAux;
layout(set = 2, binding = 2) uniform sampler2D effectExtra;
layout(set = 3, binding = 0, std140) uniform Effect {
    // Step, then step-specific values. See each step below and Mantis.Rendering.PostEffects.
    vec4 effectMode;
    vec4 effectData[3];
    // Depth of field taps: integer offset with Y down, then the tap's radius.
    vec4 effectTaps[48];
};
#endif
layout(location = 0) out vec4 pixel;

const vec3 LUMA = vec3(.2126, .7152, .0722);
#define METER_BLOCK 16
#define MIN_LOG -10.
#define MAX_LOG 14.
#define FOCUS_TAPS 48
#define BLUR_TILE 32
#define BLUR_TAPS 16

// This fragment in pixels from the top left of a target with this height.
ivec2 topDown(int height) {
    ivec2 p = ivec2(gl_FragCoord.xy);
#ifdef WEB
    p.y = height - 1 - p.y;
#endif
    return p;
}

// Read a texel counted from the top left. A macro, because WGSL cannot pass a combined sampler.
ivec2 fetchCoord(ivec2 p, ivec2 size) {
    p = clamp(p, ivec2(0), size - 1);
#ifdef WEB
    p.y = size.y - 1 - p.y;
#endif
    return p;
}
#define fetch(map, p) texelFetch(map, fetchCoord(p, textureSize(map, 0)), 0)

// Step 0: the mean log2 luminance of a 16 x 16 block of the world, and the block's share of
// covered pixels. The target is the world size divided by 16, rounded up.
vec4 meterBlock() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 block = topDown(int(effectMode.y)) * METER_BLOCK;
    float sum = 0., count = 0.;
    for (int y = 0; y < METER_BLOCK; y++)
        for (int x = 0; x < METER_BLOCK; x++) {
            ivec2 p = block + ivec2(x, y);
            if (p.x >= size.x || p.y >= size.y) continue;
            float l = dot(max(fetch(effectSource, p).rgb, vec3(0.)), LUMA);
            sum += clamp(log2(max(l, 1e-30)), MIN_LOG, MAX_LOG);
            count += 1.;
        }
    return vec4(count > 0. ? sum / count : 0., count / float(METER_BLOCK * METER_BLOCK), 0., 1.);
}

// Step 1, into a 1 x 1 target: average the blocks in effectAux, pick the exposure that maps the
// mean to middle gray and move the previous exposure in effectExtra toward it.
// effectData[0]: lowest and highest stops, light and dark adaptation per second.
// effectData[1]: time step in seconds, 1 to jump to the target.
vec4 adapt() {
    ivec2 blocks = textureSize(effectAux, 0);
    float sum = 0., weight = 0.;
    for (int y = 0; y < blocks.y; y++)
        for (int x = 0; x < blocks.x; x++) {
            vec4 m = texelFetch(effectAux, ivec2(x, y), 0);
            sum += m.x * m.y;
            weight += m.y;
        }
    float mean = sum / max(weight, 1e-6);
    vec4 range = effectData[0];
    float target = clamp(log2(.18) - mean, range.x, range.y);
    float previous = texelFetch(effectExtra, ivec2(0), 0).x;
    float adapted = target;
    if (effectData[1].y < .5) {
        float rate = target > previous ? range.w : range.z;
        adapted = previous + (target - previous) * (1. - exp(-effectData[1].x * rate));
    }
    return vec4(adapted, target, mean, 1.);
}

// The sky pins its depth to w, the far plane. Rasterizers may land that one or two ulps below 1:
// lavapipe from Mesa 26 divides as z * (1 / w). Anything this deep is sky.
const float SKY_DEPTH = .9999998;

// View depth of a pixel from the camera depth prepass in effectAux. effectData[1] holds the
// reciprocal-depth row of the inverse view-projection. Background reads as infinitely far.
float viewDepth(ivec2 p, ivec2 size) {
    float d = fetch(effectAux, p).r;
    if (d >= SKY_DEPTH) return 1e30;
    vec2 ndc = vec2((float(p.x) + .5) / float(size.x) * 2. - 1., 1. - (float(p.y) + .5) / float(size.y) * 2.);
    float w = dot(effectData[1], vec4(ndc, d, 1.));
    return w > 0. ? 1. / w : 1e30;
}

// Circle of confusion in pixels. effectData[0]: focus distance, focus range, radius in pixels.
float confusion(float depth) {
    vec4 focus = effectData[0];
    if (depth >= 1e29) return focus.z;
    return focus.z * min(max(abs(depth - focus.x) - focus.y, 0.) / max(depth, 1e-4), 1.);
}

// Step 2: depth of field as a single gather over a Vogel disk (after Gustafsson's "Bokeh depth of
// field in a single pass"). A tap counts where its own blur reaches this pixel. Taps behind this
// pixel may not spread farther than twice its blur, so sharp foreground edges stay sharp.
vec4 focus() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 p = topDown(size.y);
    float depth = viewDepth(p, size), blur = confusion(depth);
    vec4 center = fetch(effectSource, p);
    vec3 color = center.rgb;
    float total = 1., soft = max(.5, effectData[0].z / 16.);
    for (int i = 0; i < FOCUS_TAPS; i++) {
        vec4 tap = effectTaps[i];
        ivec2 q = clamp(p + ivec2(tap.xy), ivec2(0), size - 1);
        float d = viewDepth(q, size), b = confusion(d);
        if (d > depth) b = min(b, 2. * blur);
        float m = smoothstep(tap.z - soft, tap.z + soft, b);
        color += mix(color / total, fetch(effectSource, q).rgb, m);
        total += 1.;
    }
    return vec4(color / total, center.a);
}

// Half of the blur streak of a pixel in pixels, Y down, from its motion vector. effectData[0]:
// shutter fraction, longest half streak in pixels. Pixels without history do not move.
vec2 streak(vec4 motion, ivec2 size) {
    if (motion.w < .75) return vec2(0.);
    vec2 v = motion.xy * vec2(.5 * float(size.x), -.5 * float(size.y)) * (.5 * effectData[0].x);
    float l = length(v);
    return l > effectData[0].y ? v * (effectData[0].y / l) : v;
}

// Step 3: the longest streak in each 32 x 32 tile of the motion vectors in effectAux.
vec4 blurTile() {
    ivec2 size = textureSize(effectAux, 0);
    ivec2 tile = topDown(int(effectMode.y)) * BLUR_TILE;
    vec2 best = vec2(0.);
    float longest = 0.;
    for (int y = 0; y < BLUR_TILE; y++)
        for (int x = 0; x < BLUR_TILE; x++) {
            ivec2 p = tile + ivec2(x, y);
            if (p.x >= size.x || p.y >= size.y) continue;
            vec2 v = streak(fetch(effectAux, p), size);
            float l = dot(v, v);
            if (l > longest) {
                longest = l;
                best = v;
            }
        }
    return vec4(best, 0., 1.);
}

float cone(float gap, float speed) { return clamp(1. - gap / speed, 0., 1.); }
float cylinder(float gap, float speed) { return 1. - smoothstep(.95 * speed, 1.05 * speed, gap); }

// Step 4: gather along the longest streak of the neighboring tiles in effectExtra (McGuire et al.,
// "A reconstruction filter for plausible motion blur"). Nearer taps smear over this pixel when their
// own streak reaches it. Farther taps show through where this pixel's streak uncovers them.
vec4 blurGather() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 p = topDown(size.y);
    ivec2 tile = p / BLUR_TILE;
    vec2 dominant = vec2(0.);
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            ivec2 t = tile + ivec2(x, y);
            if (any(lessThan(t, ivec2(0))) || any(greaterThanEqual(t, textureSize(effectExtra, 0)))) continue;
            vec2 v = fetch(effectExtra, t).xy;
            if (dot(v, v) > dot(dominant, dominant)) dominant = v;
        }
    vec4 center = fetch(effectSource, p);
    float reach = length(dominant);
    if (reach < .5) return center;
    vec4 motion = fetch(effectAux, p);
    float speed = max(length(streak(motion, size)), .5);
    float depth = motion.w > 0. ? motion.z : 1.;
    float total = 1. / speed;
    vec3 sum = center.rgb * total;
    for (int i = 0; i < BLUR_TAPS; i++) {
        float t = -1. + (2. * float(i) + 1.) / float(BLUR_TAPS);
        ivec2 q = clamp(p + ivec2(floor(dominant * t + .5)), ivec2(0), size - 1);
        vec4 m = fetch(effectAux, q);
        float s = max(length(streak(m, size)), .5);
        float d = m.w > 0. ? m.z : 1.;
        float gap = abs(t) * reach;
        float front = d < depth ? 1. : 0., back = d > depth ? 1. : 0.;
        float w = front * cone(gap, s) + back * cone(gap, speed)
            + cylinder(gap, s) * cylinder(gap, speed) * 2.;
        sum += fetch(effectSource, q).rgb * w;
        total += w;
    }
    return vec4(sum / total, center.a);
}

void main() {
    int mode = int(effectMode.x);
    if (mode == 0) pixel = meterBlock();
    else if (mode == 1) pixel = adapt();
    else if (mode == 2) pixel = focus();
    else if (mode == 3) pixel = blurTile();
    else pixel = blurGather();
}
