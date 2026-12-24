// Four farthest-depth levels per dispatch. Level 0 covers 2x2 pixels. Uncovered samples,
// including samples beyond an odd right or bottom edge, contribute the clear depth 0.
struct Pyramid {
    size: vec2u, levels: array<vec2u, 8>, depths: array<f32>,
}
@group(0) @binding(0) var<storage, read_write> pyramid: Pyramid;
@group(0) @binding(1) var depth: texture_2d<f32>;
var<workgroup> tile: array<f32, 64>;

fn pixel(p: vec2u, size: vec2u) -> f32 {
    if (any(p >= size)) { return 0.0; }
    const samples = 1u;
    var z = 1.0;
    for (var i = 0u; i < samples; i++) { z = min(z, textureLoad(depth, vec2i(p), i32(i)).x); }
    return z;
}

fn reduce(p: vec2u, local: vec2u, first: u32, base: u32, dim: vec2u, z: f32) {
    let slot = local.x + local.y * 8u;
    tile[slot] = z;
    var start = base;
    var size = dim;
    for (var i = 0u; i < 4u; i++) {
        let stride = 1u << i;
        let at = p >> vec2u(i);
        if (all(p == vec2u(0))) { pyramid.levels[first + i] = vec2u(start, size.x); }
        if (all((local & vec2u(stride - 1u)) == vec2u(0)) && all(at < size)) {
            pyramid.depths[start + at.y * size.x + at.x] = tile[slot];
        }
        workgroupBarrier();
        // Only the upper left child writes. Its siblings remain idle for this step.
        if (i < 3u && all((local & vec2u(2u * stride - 1u)) == vec2u(0))) {
            tile[slot] = min(min(tile[slot], tile[slot + stride]),
                min(tile[slot + 8u * stride], tile[slot + 9u * stride]));
        }
        start += size.x * size.y;
        size = (size + vec2u(1)) / 2u;
    }
}

@compute @workgroup_size(8, 8)
fn fine(@builtin(global_invocation_id) gid: vec3u, @builtin(local_invocation_id) lid: vec3u) {
    let s = textureDimensions(depth);
    if (all(gid.xy == vec2u(0))) { pyramid.size = s; }
    let p = 2u * gid.xy;
    let z = min(min(pixel(p, s), pixel(p + vec2u(1, 0), s)),
                min(pixel(p + vec2u(0, 1), s), pixel(p + vec2u(1), s)));
    reduce(gid.xy, lid.xy, 0u, 0u, (s + vec2u(1)) / 2u, z);
}

fn prior(p: vec2u, size: vec2u, base: u32) -> f32 {
    if (any(p >= size)) { return 0.0; }
    return pyramid.depths[base + p.y * size.x + p.x];
}

@compute @workgroup_size(8, 8)
fn coarse(@builtin(global_invocation_id) gid: vec3u, @builtin(local_invocation_id) lid: vec3u) {
    let s = (pyramid.size + vec2u(15)) / 16u;
    let base = pyramid.levels[3].x;
    let p = 2u * gid.xy;
    let z = min(min(prior(p, s, base), prior(p + vec2u(1, 0), s, base)),
                min(prior(p + vec2u(0, 1), s, base), prior(p + vec2u(1), s, base)));
    reduce(gid.xy, lid.xy, 4u, base + s.x * s.y, (s + vec2u(1)) / 2u, z);
}
