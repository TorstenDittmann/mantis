// How much of each light with a flare is in sight: one pixel for each of up to 32 lights. Hand-written WGSL.
// Mantis.Graphics.GpuHost.DrawFlares fills the block, and flare.vert.wgsl reads the result.
struct Frame {
    // Without the jitter of temporal anti-aliasing. Depth runs from 1 at the near plane to 0 at the far one.
    viewProjection: mat4x4<f32>,
    eye: vec4<f32>,
    // Size of the depth in pixels, then how far this frame's jitter moved it in clip space.
    picture: vec4<f32>,
    // See cloudShadow in lit.frag.
    cloudLayer: vec4<f32>,
    cloudMap: vec4<f32>,
    // The position of each light and its radius. For the sun its direction and the radius, negated, at a distance of 1.
    sources: array<vec4<f32>, 32>,
    // Where the same light stood in the last result, and how much of that to keep.
    earlier: array<vec4<f32>, 32>,
}

@group(2) @binding(0) var sceneDepth: texture_2d<f32>;
@group(2) @binding(1) var depthSampler: sampler;
@group(2) @binding(2) var lightData: texture_2d<f32>;
@group(2) @binding(3) var lightSampler: sampler;
@group(2) @binding(4) var lastCover: texture_2d<f32>;
@group(2) @binding(5) var lastSampler: sampler;
@group(3) @binding(0) var<uniform> frame: Frame;

const TAPS: i32 = 32;

// The share of a disk in the picture, in pixels, with nothing nearer than a depth. Each tap weighs the four pixels around
// it, so the result changes smoothly while the light, the camera or whatever covers the light moves.
fn uncovered(center: vec2<f32>, radius: f32, nearest: f32) -> f32 {
    let last = vec2<i32>(textureDimensions(sceneDepth, 0)) - 1;
    var open = 0.0;
    for (var i = 0; i < TAPS; i++) {
        let turn = 2.399963 * f32(i);
        let tap = center + radius * sqrt((f32(i) + 0.5) / f32(TAPS)) * vec2<f32>(cos(turn), sin(turn)) - 0.5;
        let corner = floor(tap);
        let part = tap - corner;
        for (var n = 0; n < 4; n++) {
            let side = vec2<i32>(n & 1, n >> 1u);
            let share = mix(1.0 - part, part, vec2<f32>(side));
            let depth = textureLoad(sceneDepth, clamp(vec2<i32>(corner) + side, vec2<i32>(0), last), 0).r;
            open += share.x * share.y * f32(depth <= nearest);
        }
    }
    return open / f32(TAPS);
}

fn cloudShadow(p: vec3<f32>, l: vec3<f32>) -> f32 {
    let layer = frame.cloudLayer;
    let map = frame.cloudMap;
    if (layer.y <= 0.0 || map.w <= 0.0 || l.y <= 0.01) { return 1.0; }
    let h = max((p.y - layer.x) / layer.y, 0.0);
    if (h >= 1.0) { return 1.0; }
    let at = (p.xz + l.xz * ((layer.x - p.y) / l.y) - layer.zw) * map.x - 0.5;
    let side = abs(at / 127.5 - 1.0);
    let inside = 1.0 - smoothstep(0.85, 0.99, max(side.x, side.y));
    var light = map.z;
    if (inside > 0.0) {
        let texel = vec2<i32>(at) + vec2<i32>(i32(map.y), 0);
        let f = fract(at);
        let depth = mix(mix(textureLoad(lightData, texel, 0), textureLoad(lightData, texel + vec2<i32>(1, 0), 0), f.x),
            mix(textureLoad(lightData, texel + vec2<i32>(0, 1), 0), textureLoad(lightData, texel + vec2<i32>(1, 1), 0), f.x), f.y);
        let part = i32(4.0 * h);
        var above = 0.0;
        if (part < 3) { above = depth[part + 1]; }
        light = mix(light, exp(-mix(depth[part], above, fract(4.0 * h))), inside);
    }
    return mix(1.0, light, map.w);
}

@fragment
fn main(@builtin(position) position: vec4<f32>) -> @location(0) vec4<f32> {
    let index = i32(position.x);
    let source = frame.sources[index];
    let sun = source.w < 0.0;
    let clip = frame.viewProjection * vec4<f32>(source.xyz, f32(!sun));
    if (source.w == 0.0 || clip.w <= 1e-4) { return vec4<f32>(0.0); }
    let size = frame.picture.xy;
    // Whatever stands closer than the near side of the light covers it. The sun is behind everything.
    var nearest = 0.0;
    if (!sun) {
        let side = frame.viewProjection * vec4<f32>(source.xyz + normalize(frame.eye.xyz - source.xyz) * source.w, 1.0);
        nearest = select(1.0, side.z / side.w, side.w > 1e-4);
    }
    let m = frame.viewProjection;
    let zoom = length(vec3<f32>(m[0][1], m[1][1], m[2][1]));
    let radius = clamp(abs(source.w) * zoom / clip.w * 0.5 * size.y, 3.0, 0.25 * size.y);
    var seen = uncovered(((clip.xy / clip.w + frame.picture.zw) * vec2<f32>(0.5, -0.5) + 0.5) * size, radius, nearest);
    if (sun && seen > 0.0) { seen *= cloudShadow(frame.eye.xyz, source.xyz); }
    // Edges in the depth jump from pixel to pixel as the jitter moves them. The mean over some frames holds still. A larger
    // change comes from something that moves, and the flare follows it at once.
    let earlier = frame.earlier[index];
    if (earlier.y > 0.0) {
        let last = textureLoad(lastCover, vec2<i32>(i32(earlier.x), 0), 0).r;
        seen = mix(seen, last, earlier.y * (1.0 - smoothstep(0.1, 0.3, abs(seen - last))));
    }
    return vec4<f32>(seen, 0.0, 0.0, 1.0);
}
