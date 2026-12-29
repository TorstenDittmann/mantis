#version 450
// Temporal anti-aliasing resolve. Blend this frame's jittered world with the history reprojected
// along the motion vectors. The history is clipped to the 3x3 neighborhood of the new frame, so
// moving objects leave no trail and newly revealed surfaces take the new color. Bright pixels
// are weighted down before blending, so highlights do not flicker.
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
layout(set = 2, binding = 1) uniform sampler2D historyColor;
layout(set = 2, binding = 2) uniform sampler2D motionVectors;
// The previous frame's motion vectors, to recognize history that belonged to another surface.
layout(set = 2, binding = 3) uniform sampler2D previousMotion;
// The fastest motion in each 32 x 32 tile of this frame (red) and of the previous one (green), from the tile step.
layout(set = 2, binding = 4) uniform sampler2D motionTiles;
layout(location = 0) flat in vec4 blend;
layout(location = 1) in vec2 texCoord;
layout(location = 2) flat in vec4 sampleOffset;
// Textures start at the top row. Positive Y in normalized device coordinates points up.
const float rowDirection = -.5;
layout(location = 0) out vec4 pixel;
// Share of the clipped history in a pixel that does not move.
#define STILL_CLIP .5
// Render pixels along a tile of motion. GpuHost.MotionTile has the same number.
const int TILE = 32;
// The fastest motion that a tile can tell, in pixels. The rings below ask for at most ten.
const float TILE_REACH = 16.;

float luma(vec3 c) { return dot(c, vec3(.2126, .7152, .0722)); }
// Compress bright values before comparing and blending. Invert with fromWeighted.
vec3 toWeighted(vec3 c) { return c / (1. + luma(c) * blend.y); }
vec3 fromWeighted(vec3 c) { return c / max(1. - luma(c) * blend.y, 1e-4); }
vec3 toYCoCg(vec3 c) {
    return vec3(dot(c, vec3(.25, .5, .25)), dot(c, vec3(.5, 0., -.5)), dot(c, vec3(-.25, .5, -.25)));
}
vec3 fromYCoCg(vec3 c) { return vec3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }

// Motion of a texel in pixels, counting a coverage change as motion.
float speed(vec4 m, vec2 pixels) {
    return length(m.xy * pixels) * step(.75, m.w) + float(m.w > 0. && m.w < .75) * 4.;
}

vec2 speeds(ivec2 p, vec2 pixels) {
    return vec2(speed(texelFetch(motionVectors, p, 0), pixels), speed(texelFetch(previousMotion, p, 0), pixels));
}

// Rounded up to a step that an 8-bit target holds too, so a tile never claims less motion than it has.
vec4 motionTile(ivec2 tile) {
    ivec2 size = textureSize(motionVectors, 0);
    ivec2 start = tile * TILE, end = min(start + TILE, size);
    vec2 most = vec2(0.), pixels = vec2(size) * .5;
    for (int y = start.y; y < end.y; y++) {
        // Issue independent reads together, then handle the partial right edge.
        int x = start.x;
        for (; x + 3 < end.x; x += 4) {
            vec2 a = speeds(ivec2(x, y), pixels), b = speeds(ivec2(x + 1, y), pixels);
            vec2 c = speeds(ivec2(x + 2, y), pixels), d = speeds(ivec2(x + 3, y), pixels);
            most = max(most, max(max(a, b), max(c, d)));
        }
        for (; x < end.x; x++) most = max(most, speeds(ivec2(x, y), pixels));
    }
    // The quarter step keeps half floats from rounding below the step.
    vec2 steps = min(ceil(most / TILE_REACH * 255.) + .25, 255.);
    return vec4(mix(vec2(0.), steps / 255., greaterThan(most, vec2(0.))), 0., 1.);
}

// The fastest motion within 13 pixels of a texel, or a little further out, in this frame and in the previous one.
vec2 motionNear(ivec2 p, ivec2 size) {
    ivec2 low = clamp(p - 13, ivec2(0), size - 1) / TILE, high = clamp(p + 13, ivec2(0), size - 1) / TILE;
    vec2 most = max(max(texelFetch(motionTiles, low, 0).xy, texelFetch(motionTiles, high, 0).xy),
        max(texelFetch(motionTiles, ivec2(low.x, high.y), 0).xy, texelFetch(motionTiles, ivec2(high.x, low.y), 0).xy));
    return most * TILE_REACH;
}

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

// The projection shifts geometry by sampleOffset render pixels. Look up the
// current samples there, but reproject the unjittered output pixel into history.
vec4 reconstruct(vec2 uv, ivec2 size) {
    vec2 pos = uv * vec2(size) + sampleOffset.xy;
    ivec2 p = ivec2(floor(pos));
    // Output pixels along a render pixel.
    vec2 grow = vec2(textureSize(historyColor, 0)) / vec2(size);
    if (blend.z > .5) grow = vec2(2.);
    vec3 lo = vec3(1e9), hi = vec3(-1e9), wide = vec3(0.), sharp = vec3(0.), squares = vec3(0.);
    float wideWeight = 0., sharpWeight = 0., closest = 0.;
    vec4 motion = vec4(0.);
    float nearest = -1.;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            ivec2 q = p + ivec2(x,y);
            ivec2 at = clamp(q, ivec2(0), size - 1);
            vec3 c = neighbor(at, size);
            lo = min(lo, c);
            hi = max(hi, c);
            vec2 delta = vec2(q) + .5 - pos;
            // A pixel without history takes a wide filter, which leaves no stairs on silhouettes.
            float t = max(0., 1. - dot(delta, delta) / 2.25), w = t * t * t;
            wide += c * w;
            wideWeight += w;
            squares += c * c * w;
            // Beside a history it takes one about as wide as an output pixel, so the picture gains detail from every offset.
            delta *= grow;
            w = exp(-2. * dot(delta, delta));
            sharp += c * w;
            sharpWeight += w;
            closest = max(closest, w);
            vec4 m = texelFetch(motionVectors, at, 0);
            if (m.w > 0. && m.z > nearest) {
                motion = m;
                nearest = m.z;
            }
        }
    vec3 now = clamp(wide / max(wideWeight, 1e-4), lo, hi);
    vec2 prev = uv - motion.xy * vec2(.5, rowDirection);
    if (blend.z < .5 && (motion.w == 0. || motion.w >= .75) &&
        all(greaterThanEqual(prev, vec2(0.))) && all(lessThan(prev, vec2(1.)))) {
        ivec2 origin = ivec2(prev * vec2(size));
        vec4 old = texelFetch(previousMotion, origin, 0);
        // Another motion at another distance is another surface: an uncovered edge or a crossing object. A camera that
        // turns faster than a frame ago changes the motion of everything, and that keeps its history.
        float changed = smoothstep(.25, 1.5, length((motion.xy - old.xy) * vec2(size) * .5)), trust = 1.;
        if ((old.w > 0.) != (motion.w > 0.)) changed = 1.;
        if (changed > 0.) {
            // The pixel takes the motion of the nearest surface around it, so look for that surface around the old place.
            float apart = 1.;
            for (int k = 0; k < 9; k++) {
                vec4 m = texelFetch(previousMotion, clamp(origin + ivec2(k % 3 - 1, k / 3 - 1), ivec2(0), size - 1), 0);
                apart = min(apart, abs(m.z - motion.z) / max(motion.z, 1e-6));
            }
            trust = 1. - changed * smoothstep(.03, .12, apart);
        }
        vec3 past = toYCoCg(toWeighted(history(prev, vec2(textureSize(historyColor, 0)))));
        // The bounds follow the wide filter, which changes evenly between render pixels, so clipping leaves no blocks.
        vec3 mean = wide / max(wideWeight, 1e-4), spread = sqrt(max(squares / max(wideWeight, 1e-4) - mean * mean, vec3(0.))) * 2.;
        vec3 clipped = clamp(past, mean - spread, mean + spread);
        // Frames whose sample lies near this output pixel count for more.
        float fresh = (1. - blend.x) * mix(.04, 2.4, closest);
        float reactive = smoothstep(.04, .2, abs(past.x - clipped.x));
        float keep = clamp(1. - fresh, 0., .98) * trust * (1. - reactive);
        now = mix(mix(now, sharp / max(sharpWeight, 1e-6), step(1e-5, sharpWeight) * smoothstep(.2, .7, trust * (1. - reactive))), clipped, keep);
    }
    float alpha = texelFetch(sceneColor, clamp(p, ivec2(0), size - 1), 0).a;
    return vec4(max(fromWeighted(fromYCoCg(now)), vec3(0.)), alpha);
}

void main() {
    if (blend.w > 1.5) {
        pixel = motionTile(ivec2(gl_FragCoord.xy));
        return;
    }
    ivec2 size = textureSize(sceneColor, 0);
    if (blend.w > .5) {
        pixel = reconstruct(texCoord, size);
        return;
    }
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
    float nearest = -1.;
    vec4 motion = vec4(0.);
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
            moving = max(moving, speed(m, pixels));
            if (m.w > 0. && m.z > nearest) {
                nearest = m.z;
                motion = m;
            }
        }
    vec2 uv = (vec2(p) + .5) / vec2(size);
    vec2 previous = uv - motion.xy * vec2(.5, rowDirection) * step(.75, motion.w);
    vec3 now = toWeighted(max(current.rgb, vec3(0.)));
    if (motion.w > 0. && motion.w < .75 || any(lessThan(previous, vec2(0.))) || any(greaterThan(previous, vec2(1.)))) {
        pixel = current;
        return;
    }
    const float fullClip = .25;
    vec3 raw = toYCoCg(toWeighted(history(previous, vec2(size))));
    // A flash or transparent particle can disappear without any motion in the depth buffer.
    // React only to colors outside the full neighborhood. The narrower variance box below
    // would also catch ordinary changes in coverage at a stationary edge.
    if (sampleOffset.z > .5) {
        vec3 outside = max(low - raw, raw - high);
        float change = max(outside.x, max(outside.y, outside.z));
        moving = max(moving, fullClip * smoothstep(.04, .2, change));
    }
    // Clip to the variance box, limited to the actual range of the neighborhood.
    vec3 mean = m1 / 9., deviation = sqrt(max(m2 / 9. - mean * mean, vec3(0.)));
    low = max(low, mean - deviation * 1.25);
    high = min(high, mean + deviation * 1.25);
    vec3 past = clipToBox(raw, low, high);
    // A pixel in a still neighborhood keeps part of its unclipped history, so features thinner
    // than a pixel, which only some jitter offsets cover, do not vanish. A quarter pixel of motion
    // nearby clips fully, in this frame or around the history's place in the previous frame, so
    // the wall a moving box uncovers takes its own color at once. A surface up to 12 pixels away
    // that moved at least as far as its distance, in this frame or the previous one, may have
    // uncovered this pixel recently.
    // Once the weight saturates, further motion cannot increase it. Check the
    // previous 3x3 before the 96 ring taps. If clipping left history unchanged
    // the weight has no effect, even in a completely still neighborhood.
    // Batch.FirstPerson draws lie at depths from .9. Where one was and none is now, it uncovered this pixel, however still it was.
    if (nearest < .9 && moving < fullClip && texelFetch(previousMotion, clamp(ivec2(previous * vec2(size)), ivec2(0), size - 1), 0).z >= .9) moving = 1.;
    if (moving < fullClip && any(notEqual(raw, past))) {
        ivec2 origin = ivec2(previous * vec2(size));
        // Where nothing near moves, no search would end early, so the tiles say which ones can find anything. This history
        // lies at most a pixel away, so the tiles around the pixel also cover the places around its history.
        vec2 around = motionNear(p, size);
        if (around.y > moving) for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++) {
                vec4 m = texelFetch(previousMotion, clamp(origin + ivec2(x, y), ivec2(0), size - 1), 0);
                moving = max(moving, speed(m, pixels));
            }
        for (int ring = 0; ring < 3 && moving < fullClip; ring++) {
            float radius = 3. * float(1 << ring);
            if (max(around.x, around.y) < radius - 2.) break;
            for (int k = 0; k < 16 && moving < fullClip; k++) {
                float angle = float(k) * .3926991;
                ivec2 offset = ivec2(round(vec2(cos(angle), sin(angle)) * radius));
                vec4 m = texelFetch(motionVectors, clamp(p + offset, ivec2(0), size - 1), 0);
                vec4 n = texelFetch(previousMotion, clamp(origin + offset, ivec2(0), size - 1), 0);
                if (m.w > .75 && length(m.xy * pixels) >= radius - 2.) moving = 1.;
                if (n.w > .75 && length(n.xy * pixels) >= radius - 2.) moving = 1.;
            }
        }
    }
    past = mix(raw, past, mix(STILL_CLIP, 1., clamp(moving / fullClip, 0., 1.)));
    vec3 result = mix(toYCoCg(now), past, blend.x);
    pixel = vec4(max(fromWeighted(fromYCoCg(result)), vec3(0.)), current.a);
}
