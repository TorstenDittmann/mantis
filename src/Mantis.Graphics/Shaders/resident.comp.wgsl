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
}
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
@group(0) @binding(4) var<storage, read_write> draw: Draw;
@group(0) @binding(5) var<storage, read_write> visible: array<Instance>;
@group(0) @binding(6) var<storage, read_write> attributes: array<vec4f>;

fn intersects(center: vec3f, radius: vec3f) -> bool {
    for (var i = 0u; i < 6u; i++) {
        let p = camera.planes[i];
        if (dot(p.xyz, center) + p.w + dot(abs(p.xyz), radius) < -0.0001) { return false; }
    }
    return true;
}

fn keep(b: Block, lane: u32) -> bool {
    if (lane >= b.count) { return false; }
    let d = distance(camera.eye, clamp(camera.eye, b.cellLo, b.cellHi));
    if (d < b.start || d >= b.end) { return false; }
    if (!intersects((b.lo + b.hi) * 0.5, (b.hi - b.lo) * 0.5)) { return false; }
    if (camera.refine == 0.0) { return true; }
    let inst = source[b.first + lane];
    let c = camera.center;
    let r = camera.radius;
    let center = inst.x.xyz * c.x + inst.y.xyz * c.y + inst.z.xyz * c.z + inst.origin.xyz;
    let radius = abs(inst.x.xyz) * r.x + abs(inst.y.xyz) * r.y + abs(inst.z.xyz) * r.z;
    return intersects(center, radius);
}

// Workgroup memory starts at zero. Each lane owns a unique bit.
var<workgroup> masks: array<atomic<u32>, 2>;
@compute @workgroup_size(64)
fn mark(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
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
    let n = arrayLength(&blocks);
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
