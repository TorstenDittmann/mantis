// Writes the triangles of the chosen clusters behind each other, so that one ordinary indexed draw shows them all.
// The first item holds the number of the others: first index in the pool in halves of a word, first vertex of its group,
// where to write, and how many indices.
@group(0) @binding(0) var<storage, read> items: array<vec4u>;
@group(0) @binding(1) var<storage, read> pool: array<u32>;
@group(0) @binding(2) var<storage, read_write> list: array<u32>;

// A cluster has at most 128 triangles, six indices for each lane.
@compute @workgroup_size(64)
fn gather(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    let index = group.y * 65535u + group.x;
    if (index >= items[0].x) { return; }
    let item = items[index + 1u];
    for (var i = lane * 6u; i < min(lane * 6u + 6u, item.w); i++) {
        let at = item.x + i;
        list[item.z + i] = item.y + ((pool[at / 2u] >> (16u * (at & 1u))) & 0xffffu);
    }
}
