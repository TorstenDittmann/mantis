#version 450
// Post effects that run in exposed linear light before bloom and the tone curve: exposure
// metering and adaptation, depth of field and motion blur. Every step counts pixels from the top left.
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
    return p;
}

// The world, motion and depth targets share a size. Clamp displaced coordinates once,
// then use the same address for both textures.
float logLight(ivec2 p) {
    float l = dot(max(texelFetch(effectSource, p, 0).rgb, vec3(0.)), LUMA);
    return clamp(log2(max(l, 1e-30)), MIN_LOG, MAX_LOG);
}

// Step 0: the mean log2 luminance of a 16 x 16 block of the world, and the block's share of
// covered pixels. The target is the world size divided by 16, rounded up.
vec4 meterBlock() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 block = topDown(int(effectMode.y)) * METER_BLOCK;
    ivec2 end = min(block + METER_BLOCK, size);
    float sum = 0.;
    // Issue independent reads together, keeping the original row-major sum even on partial blocks.
    for (int y = block.y; y < end.y; y++) {
        int x = block.x;
        for (; x + 7 < end.x; x += 8) {
            sum += logLight(ivec2(x, y));
            sum += logLight(ivec2(x + 1, y));
            sum += logLight(ivec2(x + 2, y));
            sum += logLight(ivec2(x + 3, y));
            sum += logLight(ivec2(x + 4, y));
            sum += logLight(ivec2(x + 5, y));
            sum += logLight(ivec2(x + 6, y));
            sum += logLight(ivec2(x + 7, y));
        }
        for (; x < end.x; x++) sum += logLight(ivec2(x, y));
    }
    float count = float((end.x - block.x) * (end.y - block.y));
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

// The camera's depth runs from 1 at the near plane to 0 at the far one, where the sky stays.
const float SKY_DEPTH = 0.;

// View depth of a pixel from the camera depth prepass in effectAux. effectData[1] holds the
// reciprocal-depth row of the inverse view-projection. Background reads as infinitely far.
float viewDepth(ivec2 p, ivec2 size) {
    float d = texelFetch(effectAux, p, 0).r;
    if (d <= SKY_DEPTH) return 1e30;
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

vec4 focusSample(ivec2 p, ivec2 size, float depth, float blur, float soft, vec4 tap) {
    ivec2 q = clamp(p + ivec2(tap.xy), ivec2(0), size - 1);
    float d = viewDepth(q, size), b = confusion(d);
    if (d > depth) b = min(b, 2. * blur);
    float m = smoothstep(tap.z - soft, tap.z + soft, b);
    return vec4(texelFetch(effectSource, q, 0).rgb, m);
}

// Step 2: depth of field as a single gather over a Vogel disk (after Gustafsson's "Bokeh depth of
// field in a single pass"). A tap counts where its own blur reaches this pixel. Taps behind this
// pixel may not spread farther than twice its blur, so sharp foreground edges stay sharp.
vec4 focus() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 p = topDown(size.y);
    float depth = viewDepth(p, size), blur = confusion(depth);
    vec4 center = texelFetch(effectSource, p, 0);
    vec3 color = center.rgb;
    float total = 1., soft = max(.5, effectData[0].z / 16.);
    // Fetch four taps independently. The running average still depends on every preceding tap.
    for (int i = 0; i < FOCUS_TAPS; i += 4) {
        vec4 a = focusSample(p, size, depth, blur, soft, effectTaps[i]);
        vec4 b = focusSample(p, size, depth, blur, soft, effectTaps[i + 1]);
        vec4 c = focusSample(p, size, depth, blur, soft, effectTaps[i + 2]);
        vec4 d = focusSample(p, size, depth, blur, soft, effectTaps[i + 3]);
        color += mix(color / total, a.rgb, a.a);
        color += mix(color / (total + 1.), b.rgb, b.a);
        color += mix(color / (total + 2.), c.rgb, c.a);
        color += mix(color / (total + 3.), d.rgb, d.a);
        total += 4.;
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

void consider(inout vec2 best, inout float longest, ivec2 p, ivec2 size) {
    vec2 v = streak(texelFetch(effectAux, p, 0), size);
    float l = dot(v, v);
    if (l > longest) {
        longest = l;
        best = v;
    }
}

// Step 3: the longest streak in each 32 x 32 tile of the motion vectors in effectAux.
vec4 blurTile() {
    ivec2 size = textureSize(effectAux, 0);
    ivec2 tile = topDown(int(effectMode.y)) * BLUR_TILE;
    vec2 best = vec2(0.);
    float longest = 0.;
    ivec2 end = min(tile + BLUR_TILE, size);
    // Overlap the reads in each row. A short final row repeats its last pixel, which
    // cannot win a second time since ties keep the first streak.
    for (int y = tile.y; y < end.y; y++)
        for (int x = tile.x; x < end.x; x += 8) {
            consider(best, longest, ivec2(x, y), size);
            consider(best, longest, ivec2(min(x + 1, end.x - 1), y), size);
            consider(best, longest, ivec2(min(x + 2, end.x - 1), y), size);
            consider(best, longest, ivec2(min(x + 3, end.x - 1), y), size);
            consider(best, longest, ivec2(min(x + 4, end.x - 1), y), size);
            consider(best, longest, ivec2(min(x + 5, end.x - 1), y), size);
            consider(best, longest, ivec2(min(x + 6, end.x - 1), y), size);
            consider(best, longest, ivec2(min(x + 7, end.x - 1), y), size);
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
    ivec2 last = textureSize(effectExtra, 0) - 1;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            // Repeating edge tiles preserves the first maximum in the 3x3 neighborhood.
            ivec2 t = clamp(tile + ivec2(x, y), ivec2(0), last);
            vec2 v = texelFetch(effectExtra, t, 0).xy;
            if (dot(v, v) > dot(dominant, dominant)) dominant = v;
        }
    vec4 center = texelFetch(effectSource, p, 0);
    float reach = length(dominant);
    if (reach < .5) return center;
    vec4 motion = texelFetch(effectAux, p, 0);
    float speed = max(length(streak(motion, size)), .5);
    float depth = motion.w > 0. ? motion.z : 0.;
    float total = 1. / speed;
    vec3 sum = center.rgb * total;
    for (int i = 0; i < BLUR_TAPS; i++) {
        float t = -1. + (2. * float(i) + 1.) / float(BLUR_TAPS);
        ivec2 q = clamp(p + ivec2(floor(dominant * t + .5)), ivec2(0), size - 1);
        vec4 m = texelFetch(effectAux, q, 0);
        float s = max(length(streak(m, size)), .5);
        float d = m.w > 0. ? m.z : 0.;
        float gap = abs(t) * reach;
        float front = d > depth ? 1. : 0., back = d < depth ? 1. : 0.;
        float w = front * cone(gap, s) + back * cone(gap, speed)
            + cylinder(gap, s) * cylinder(gap, speed) * 2.;
        sum += texelFetch(effectSource, q, 0).rgb * w;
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
