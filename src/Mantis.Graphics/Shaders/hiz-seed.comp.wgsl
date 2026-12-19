// The first level of the occlusion depth pyramid: each texel keeps the deepest of the 2x2 camera depth
// pixels (and every sample of each) it covers, so a box nearer than it is in front of everything there.
// Hand-written WGSL with no GLSL source. DEPTH_TEXTURE is texture_depth_2d or texture_depth_multisampled_2d.

struct Level {
    size: vec2<u32>,
    source: vec2<u32>,
    offset: u32,
    source_offset: u32,
    samples: u32,
    pad: u32,
}

@group(0) @binding(0) var<storage, read_write> pyramid: array<f32>;
@group(1) @binding(0) var depth: DEPTH_TEXTURE;
@group(2) @binding(0) var<uniform> level: Level;

@compute @workgroup_size(8, 8)
fn main(@builtin(global_invocation_id) id: vec3<u32>) {
    if (id.x >= level.size.x || id.y >= level.size.y) {
        return;
    }
    var deepest = 0.0;
    for (var j = 0u; j < 2u; j++) {
        for (var i = 0u; i < 2u; i++) {
            let p = min(id.xy * 2u + vec2<u32>(i, j), level.source - 1u);
            // The third argument is the mip level of a single-sample texture and the sample index of a
            // multisampled one. Single-sample levels pass one sample, so it reads mip 0.
            for (var s = 0u; s < level.samples; s++) {
                deepest = max(deepest, textureLoad(depth, vec2<i32>(p), i32(s)));
            }
        }
    }
    pyramid[level.offset + id.y * level.size.x + id.x] = deepest;
}
