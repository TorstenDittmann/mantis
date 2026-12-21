// One packed page. Mark survivors, prefix their counts, then scatter in source order.
// No unordered append: the same instance must win a depth tie from frame to frame.
struct Instance {
    x: vec4f, y: vec4f, z: vec4f, origin: vec4f, tint: vec4f,
}
struct Block {
    lo: vec3f, first: u32, hi: vec3f, count: u32,
    cellLo: vec3f, start: f32, cellHi: vec3f, end: f32,
}
struct Camera {
    planes: array<vec4f, 6>,
    eye: vec3f, indexCount: u32,
    center: vec3f, hasData: f32,
    radius: vec3f, refine: f32,
    hierarchical: vec4f,
    clipW: vec4f,
}
struct Pyramid { size: vec2u, levels: array<vec2u, 8>, depths: array<f32> }
struct Mark { low: u32, high: u32, offset: u32 }
struct Draw {
    // drawIndexedIndirect reads just these first five words.
    indices: u32, instances: u32, firstIndex: u32, baseVertex: i32, firstInstance: u32,
    marks: array<Mark>,
}
@group(0) @binding(0) var<storage, read> camera: Camera;
@group(0) @binding(1) var<storage, read> blocks: array<Block>;
@group(0) @binding(2) var<storage, read> source: array<Instance>;
@group(0) @binding(3) var<storage, read> data: array<vec4f>;
@group(0) @binding(4) var<storage, read> pyramid: Pyramid;
@group(0) @binding(5) var<storage, read_write> draw: Draw;
@group(0) @binding(6) var<storage, read_write> visible: array<Instance>;
@group(0) @binding(7) var<storage, read_write> attributes: array<vec4f>;

// Only reject a box if every overlapping tile is strictly nearer than the nearest possible
// box depth. Work with (w-z)/w to retain precision for distant objects. A box intersecting
// the near plane or crossing the eye is always kept.
fn hidden(c: vec3f, r: vec3f) -> bool {
    let near = camera.planes[4];
    let far = camera.planes[5];
    let w = near + far;
    let point = vec4f(c, 1.0);
    let wc = dot(w, point);
    let wr = dot(abs(w.xyz), r);
    let wMin = wc - wr;
    if (wMin <= 0.0001 || dot(near, point) <= dot(abs(near.xyz), r)) { return false; }
    let nearest = 1.0 - (dot(far, point) + dot(abs(far.xyz), r)) / wMin;
    let x = (camera.planes[0] - camera.planes[1]) * 0.5;
    let y = (camera.planes[3] - camera.planes[2]) * 0.5;
    let center = vec2f(dot(x, point), dot(y, point)) / wc;
    let radius = (vec2f(dot(abs(x.xyz), r), dot(abs(y.xyz), r)) + abs(center) * wr) / wMin;
    let size = vec2f(pyramid.size);
    let low = clamp((center - radius + 1.0) * size * 0.5 - 1.0, vec2f(0), size - 1.0);
    let high = clamp((center + radius + 1.0) * size * 0.5 + 1.0, vec2f(0), size - 1.0);
    let extent = high - low;
    // At most three texels in each direction. Keep very large objects without testing.
    let span = max(extent.x, extent.y);
    if (span > 512.0) { return false; }
    let level = u32(clamp(ceil(log2(max(1.0, span))) - 2.0, 0.0, 7.0));
    let first = vec2u(low) >> vec2u(level + 1u);
    let last = vec2u(high) >> vec2u(level + 1u);
    let levelInfo = pyramid.levels[level];
    for (var j = first.y; j <= last.y; j++) {
        for (var i = first.x; i <= last.x; i++) {
            if (!(pyramid.depths[levelInfo.x + j * levelInfo.y + i] + 0.000002 < nearest)) { return false; }
        }
    }
    return true;
}

fn intersects(center: vec3f, radius: vec3f) -> bool {
    for (var i = 0u; i < 6u; i++) {
        let p = camera.planes[i];
        if (dot(p.xyz, center) + p.w + dot(abs(p.xyz), radius) < -0.0001) { return false; }
    }
    return camera.hierarchical.x == 0.0 || !hidden(center, radius);
}

// Match LodProjection on the direct path. Zero tolerance will keep the finest level.
fn limit(level: Block, index: u32) -> f32 {
    let metric = level.count >> 30u;
    if (metric == 0u) { return distance(camera.eye, clamp(camera.eye, level.cellLo, level.cellHi)); }
    if (camera.hierarchical.z == 0.0) { return 0.0; }
    var c = (level.cellLo + level.cellHi) * 0.5;
    var r = (level.cellHi - level.cellLo) * 0.5;
    var scale = 1.0;
    if (metric == 2u) {
        let inst = source[index];
        let x = inst.x.xyz;
        let y = inst.y.xyz;
        let z = inst.z.xyz;
        let xy = abs(dot(x, y));
        let xz = abs(dot(x, z));
        let yz = abs(dot(y, z));
        scale = sqrt(max(dot(x,x) + xy + xz, max(dot(y,y) + xy + yz, dot(z,z) + xz + yz)));
        if (scale == 0.0) { return 0.0; }
        c = x * c.x + y * c.y + z * c.z + inst.origin.xyz;
        r = abs(x) * r.x + abs(y) * r.y + abs(z) * r.z;
    }
    let near = camera.planes[4];
    if (dot(near.xyz, c) + near.w - dot(abs(near.xyz), r) <= 0.0) { return 0.0; }
    let w = camera.clipW;
    let depth = dot(w.xyz, c) + w.w - dot(abs(w.xyz), r);
    return max(0.0, depth) * camera.hierarchical.z / scale;
}

fn keep(b: Block, lane: u32) -> bool {
    if (lane >= (b.count & 255u)) { return false; }
    // Reject off-camera blocks before fetching per-instance transforms and ancestor ranges.
    if (!intersects((b.lo + b.hi) * 0.5, (b.hi - b.lo) * 0.5)) { return false; }
    var level = b;
    loop {
        let d = limit(level, b.first + lane);
        if (d < level.start || (d >= level.end && level.end < bitcast<f32>(0x7f7fffffu))) { return false; }
        let parent = (level.count >> 8u) & 0x3fffffu;
        if (parent == 0u) { break; }
        level = blocks[parent];
    }
    if (camera.refine == 0.0) { return true; }
    let inst = source[b.first + lane];
    let c = camera.center;
    let r = camera.radius;
    let center = inst.x.xyz * c.x + inst.y.xyz * c.y + inst.z.xyz * c.z + inst.origin.xyz;
    let radius = abs(inst.x.xyz) * r.x + abs(inst.y.xyz) * r.y + abs(inst.z.xyz) * r.z;
    return intersects(center, radius);
}

// Each lane owns a unique bit. Clear the masks explicitly: some Vulkan drivers (lavapipe) reuse
// workgroup memory across workgroups without the zero initialization WGSL promises.
var<workgroup> masks: array<atomic<u32>, 2>;
@compute @workgroup_size(64)
fn mark(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    if (lane < 2u) { atomicStore(&masks[lane], 0u); }
    workgroupBarrier();
    if (keep(blocks[group.x], lane)) { atomicOr(&masks[lane >> 5u], 1u << (lane & 31u)); }
    workgroupBarrier();
    if (lane == 0u) {
        let lo = atomicLoad(&masks[0]);
        let hi = atomicLoad(&masks[1]);
        draw.marks[group.x] = Mark(lo, hi, countOneBits(lo) + countOneBits(hi));
    }
}

// One workgroup per page. A lane owns at most 32 consecutive blocks.
var<workgroup> totals: array<u32, 128>;
@compute @workgroup_size(128)
fn prefix(@builtin(local_invocation_index) lane: u32) {
    let n = u32(camera.hierarchical.y);
    let chunk = (n + 127u) / 128u;
    let begin = lane * chunk;
    let limit = min(n, begin + chunk);
    var sum = 0u;
    for (var i = begin; i < limit; i++) { sum += draw.marks[i].offset; }
    totals[lane] = sum;
    for (var step = 1u; step < 128u; step *= 2u) {
        workgroupBarrier();
        var prev = 0u;
        if (lane >= step) { prev = totals[lane - step]; }
        workgroupBarrier();
        totals[lane] += prev;
    }
    var offset = totals[lane] - sum;
    for (var i = begin; i < limit; i++) {
        let count = draw.marks[i].offset;
        draw.marks[i].offset = offset;
        offset += count;
    }
    if (lane == 127u) {
        draw.indices = camera.indexCount;
        draw.instances = offset;
        draw.firstIndex = 0u;
        draw.baseVertex = 0;
        // Portable without the optional indirect-first-instance feature.
        draw.firstInstance = 0u;
    }
}

@compute @workgroup_size(64)
fn scatter(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    let m = draw.marks[group.x];
    let bits = select(m.low, m.high, lane >= 32u);
    let bit = 1u << (lane & 31u);
    if ((bits & bit) == 0u) { return; }
    let before = select(0u, countOneBits(m.low), lane >= 32u) + countOneBits(bits & (bit - 1u));
    let i = blocks[group.x].first + lane;
    visible[m.offset + before] = source[i];
    if (camera.hasData != 0.0) { attributes[m.offset + before] = data[i]; }
}
