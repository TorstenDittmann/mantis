// Hand-written WGSL. Reduce the 16 x 16 block means from effects.frag to one row for adapt().
// The partial blocks on the right and bottom carry only their share of a full block's weight.
@group(0) @binding(0) var<storage, read_write> means: array<vec4f>;
@group(0) @binding(1) var blocks: texture_2d<f32>;

const lanes = 256u;
var<workgroup> sums: array<vec2f, lanes>;

@compute @workgroup_size(lanes)
fn reduce(@builtin(workgroup_id) group: vec3u, @builtin(num_workgroups) groups: vec3u,
          @builtin(local_invocation_index) lane: u32) {
    let size = textureDimensions(blocks);
    var sum = vec2f(0.0);
    for (var i = group.x * lanes + lane; i < size.x * size.y; i += groups.x * lanes) {
        let m = textureLoad(blocks, vec2u(i % size.x, i / size.x), 0);
        sum += vec2f(m.x * m.y, m.y);
    }
    sums[lane] = sum;
    for (var step = lanes / 2u; step > 0u; step /= 2u) {
        workgroupBarrier();
        if (lane < step) { sums[lane] += sums[lane + step]; }
    }
    if (lane == 0u) {
        let total = sums[0];
        means[group.x] = vec4f(total.x / max(total.y, 1e-6), total.y, 0.0, 1.0);
    }
}
