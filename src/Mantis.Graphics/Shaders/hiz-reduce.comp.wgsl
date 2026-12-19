// One more level of the occlusion depth pyramid: each texel keeps the deepest of the 2x2 texels below it.
// Hand-written WGSL with no GLSL source.

struct Level {
    size: vec2<u32>,
    source: vec2<u32>,
    offset: u32,
    source_offset: u32,
    samples: u32,
    pad: u32,
}

@group(0) @binding(0) var<storage, read_write> pyramid: array<f32>;
@group(1) @binding(0) var<uniform> level: Level;

@compute @workgroup_size(8, 8)
fn main(@builtin(global_invocation_id) id: vec3<u32>) {
    if (id.x >= level.size.x || id.y >= level.size.y) {
        return;
    }
    var deepest = 0.0;
    for (var j = 0u; j < 2u; j++) {
        for (var i = 0u; i < 2u; i++) {
            let p = min(id.xy * 2u + vec2<u32>(i, j), level.source - 1u);
            deepest = max(deepest, pyramid[level.source_offset + p.y * level.source.x + p.x]);
        }
    }
    pyramid[level.offset + id.y * level.size.x + id.x] = deepest;
}
