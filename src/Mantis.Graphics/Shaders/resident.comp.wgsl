// All packed pages of a phase in one dispatch per kernel: mark survivors, prefix their counts, then
// scatter in source order. Pages with buffers of their own would need a barrier each.
// No unordered append: the same instance must win a depth tie from frame to frame.
struct Instance {
    x: vec4f, y: vec4f, z: vec4f, origin: vec4f, tint: vec4f,
}
struct Block {
    lo: vec3f, first: u32, hi: vec3f, count: u32,
    cellLo: vec3f, start: f32, cellHi: vec3f, end: f32,
}
struct Pyramid { size: vec2u, levels: array<vec2u, 8>, depths: array<f32> }
// A page's words in "draw": five for drawIndexedIndirect of the solid instances and five for those that dissolve, both
// once for the color passes and once for those that only write depth or motion. Then for every block its solid
// survivors (low, high, index of the first one) and its dissolving ones (the same).
const firstMark = 20u;
const markWords = 6u;
// A group tests this many blocks at once, one per lane, before it looks at the instances of any.
const itemBlocks = 16u;

// First item row and item count. Then 15 rows per page, then the packed items: page | item of the page << 16.
@group(0) @binding(0) var<storage, read> pages: array<vec4u>;
@group(0) @binding(1) var<storage, read> blocks: array<Block>;
@group(0) @binding(2) var<storage, read> source: array<Instance>;
@group(0) @binding(3) var<storage, read> data: array<vec4f>;
@group(0) @binding(4) var<storage, read> pyramid: Pyramid;
@group(0) @binding(5) var<storage, read_write> draw: array<u32>;
@group(0) @binding(6) var<storage, read_write> visible: array<u32>;
@group(0) @binding(7) var<storage, read_write> attributes: array<vec4f>;

// The page this lane works on, where its data starts in the shared buffers, its number of blocks and where its
// dissolving instances start in its output.
struct Page {
    row: u32, source: u32, blocks: u32, data: u32, draw: u32, visible: u32, attributes: u32, count: u32, fade: u32,
}
var<private> page: Page;

fn open(index: u32) {
    let row = 1u + index * 15u;
    let a = pages[row + 11u];
    let b = pages[row + 12u];
    page = Page(row, a.x, a.y, a.z, a.w, b.x, b.y, b.z, b.w);
}

// Six planes, then
//  6 the eye, and the number of indices
//  7 the local center, and 1 when data holds an attribute of each instance or 2 when it holds the distances at which
//    they disappear
//  8 the local radius, and 0 or, to test each instance, 1 plus how far a vertex can leave its box in world units
//  9 whether to test the pyramid, the number of blocks, the error per W, and 1 plus the shift of the dissolve pattern
//    or 0 to switch at once
// 10 clip W
// 11 and 12 the page itself, see open
// 13 the first index, base vertex and first instance of the color passes, and whether they use a first instance
// 14 the same for the other passes
fn camera(row: u32) -> vec4f { return bitcast<vec4f>(pages[page.row + row]); }

// Open the item's page. Return its first block and how many follow.
fn take(group: vec3u) -> vec2u {
    let index = group.y * 65535u + group.x;
    if (index >= pages[0].y) { return vec2u(0u); }
    let item = pages[pages[0].x + index / 4u][index % 4u];
    open(item & 0xffffu);
    let first = (item >> 16u) * itemBlocks;
    return vec2u(first, min(itemBlocks, page.count - first));
}

// Only reject a box if every overlapping tile is strictly nearer than the nearest possible
// box depth. The stored depth is (w-z)/w of the camera, 0 at the far plane. A box intersecting
// the near plane or crossing the eye is always kept.
fn hidden(c: vec3f, r: vec3f) -> bool {
    let near = camera(4u);
    let far = camera(5u);
    let w = near + far;
    let point = vec4f(c, 1.0);
    let wc = dot(w, point);
    let wr = dot(abs(w.xyz), r);
    let wMin = wc - wr;
    if (wMin <= 0.0001 || dot(near, point) <= dot(abs(near.xyz), r)) { return false; }
    let nearest = (dot(far, point) + dot(abs(far.xyz), r)) / wMin;
    let x = (camera(0u) - camera(1u)) * 0.5;
    let y = (camera(3u) - camera(2u)) * 0.5;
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
            let occluder = pyramid.depths[levelInfo.x + j * levelInfo.y + i];
            if (!(occluder - 0.0000001 - occluder * 0.00001 > nearest)) { return false; }
        }
    }
    return true;
}

fn intersects(center: vec3f, radius: vec3f) -> bool {
    for (var i = 0u; i < 6u; i++) {
        let p = camera(i);
        // Match Geometry.ClipBox. A fixed epsilon keeps extra instances at a
        // perspective far plane, where the coefficients can be very small.
        let reach = dot(p.xyz, center) + p.w + dot(abs(p.xyz), radius);
        if (reach < 0.0 && reach < -1e-6 * dot(vec4f(abs(center) + radius, 1.0), abs(p))) { return false; }
    }
    return camera(9u).x == 0.0 || !hidden(center, radius);
}

// Match LodProjection on the direct path. Zero tolerance will keep the finest level.
fn limit(level: Block, index: u32) -> f32 {
    let metric = level.count >> 30u;
    if (metric == 0u) { return distance(camera(6u).xyz, clamp(camera(6u).xyz, level.cellLo, level.cellHi)); }
    if (camera(9u).z == 0.0) { return 0.0; }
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
    let near = camera(4u);
    if (dot(near.xyz, c) + near.w - dot(abs(near.xyz), r) <= 0.0) { return 0.0; }
    let w = camera(10u);
    let depth = dot(w.xyz, c) + w.w - dot(abs(w.xyz), r);
    return max(0.0, depth) * camera(9u).z / scale;
}

// The part of a switch distance or error over which two levels dissolve into each other, and of the distance at which
// an instance disappears over which it dissolves. Matches ResidentRange.BlendShare.
const SHARE = 0.2;

// How far a level that ends at this threshold has given way to the next one.
fn passed(d: f32, threshold: f32) -> f32 {
    return clamp((d - threshold) / (threshold * SHARE), 0.0, 1.0);
}

// "index" is the instance's place in the shared source.
// The part of the dissolve pattern that an instance covers: from x up to y of 0 to 1. Levels that share a threshold
// cover parts that touch, so together they fill every pixel once. Empty when the instance is not drawn.
fn window(b: Block, index: u32) -> vec2f {
    let blends = camera(9u).w > 0.0;
    var part = vec2f(0.0, 1.0);
    var level = b;
    loop {
        let d = limit(level, index);
        let last = level.end >= bitcast<f32>(0x7f7fffffu);
        if (blends && (level.count & 128u) != 0u) {
            if (level.start > 0.0) { part.y = min(part.y, passed(d, level.start)); }
            if (!last) { part.x = max(part.x, passed(d, level.end)); }
        } else if (d < level.start || (d >= level.end && !last)) { return vec2f(0.0); }
        let parent = (level.count >> 8u) & 0x3fffffu;
        if (parent == 0u) { break; }
        level = blocks[page.blocks + parent];
    }
    if (camera(7u).w == 2.0) {
        let own = index - page.source;
        let reach = data[page.data + (own >> 2u)][own & 3u];
        let d = distance(camera(6u).xyz, source[index].origin.xyz);
        if (d >= reach) { return vec2f(0.0); }
        if (blends && (b.count & 128u) != 0u) { part.y = min(part.y, (reach - d) / (reach * SHARE)); }
    }
    return part;
}

// 0 for an instance that is not drawn, 1 for a solid one and 2 for one that dissolves.
fn keep(b: Block, lane: u32) -> u32 {
    if (lane >= (b.count & 127u)) { return 0u; }
    let index = page.source + b.first + lane;
    let part = window(b, index);
    if (part.x >= part.y) { return 0u; }
    let kind = select(1u, 2u, part.x > 0.0 || part.y < 1.0);
    let refine = camera(8u);
    if (refine.w == 0.0) { return kind; }
    let inst = source[index];
    let c = camera(7u).xyz;
    let r = refine.xyz;
    let center = inst.x.xyz * c.x + inst.y.xyz * c.y + inst.z.xyz * c.z + inst.origin.xyz;
    let radius = abs(inst.x.xyz) * r.x + abs(inst.y.xyz) * r.y + abs(inst.z.xyz) * r.z + vec3f(refine.w - 1.0);
    return select(0u, kind, intersects(center, radius));
}

// Each lane owns a unique bit of a block's masks. Clear shared memory explicitly: some Vulkan drivers (lavapipe)
// reuse it across workgroups without the zero initialization WGSL promises.
var<workgroup> masks: array<atomic<u32>, 64>;
var<workgroup> seen: array<u32, 16>;
fn markMasks(item: vec2u, lane: u32) {
    atomicStore(&masks[lane], 0u);
    if (lane < itemBlocks) {
        // Reject off-camera blocks before fetching per-instance transforms and ancestor ranges.
        var near = 0u;
        if (lane < item.y) {
            let b = blocks[page.blocks + item.x + lane];
            near = select(0u, 1u, intersects((b.lo + b.hi) * 0.5, (b.hi - b.lo) * 0.5));
        }
        seen[lane] = near;
    }
    workgroupBarrier();
    for (var i = 0u; i < item.y; i++) {
        if (seen[i] == 0u) { continue; }
        let kind = keep(blocks[page.blocks + item.x + i], lane);
        if (kind != 0u) { atomicOr(&masks[4u * i + 2u * kind - 2u + (lane >> 5u)], 1u << (lane & 31u)); }
    }
    workgroupBarrier();
}

@compute @workgroup_size(64)
fn mark(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    let item = take(group);
    markMasks(item, lane);
    if (lane < item.y) {
        let at = page.draw + firstMark + (item.x + lane) * markWords;
        for (var kind = 0u; kind < 2u; kind++) {
            let lo = atomicLoad(&masks[4u * lane + 2u * kind]);
            let hi = atomicLoad(&masks[4u * lane + 2u * kind + 1u]);
            draw[at + 3u * kind] = lo;
            draw[at + 3u * kind + 1u] = hi;
            draw[at + 3u * kind + 2u] = countOneBits(lo) + countOneBits(hi);
        }
    }
}

// One workgroup per page. A lane owns consecutive blocks.
var<workgroup> totals: array<vec2u, 128>;
@compute @workgroup_size(128)
fn prefix(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    open(group.x);
    let counts = page.draw + firstMark + 2u;
    let n = page.count;
    let chunk = (n + 127u) / 128u;
    let begin = min(n, lane * chunk);
    let limit = min(n, begin + chunk);
    var sum = vec2u(0u);
    for (var i = begin; i < limit; i++) { sum += vec2u(draw[counts + i * markWords], draw[counts + i * markWords + 3u]); }
    totals[lane] = sum;
    for (var step = 1u; step < 128u; step *= 2u) {
        workgroupBarrier();
        // Right halves add the last total of their left half, which is idle at this step.
        if ((lane & step) != 0u) {
            totals[lane] += totals[(lane & ~(2u * step - 1u)) + step - 1u];
        }
    }
    var offset = totals[lane] - sum;
    for (var i = begin; i < limit; i++) {
        let at = counts + i * markWords;
        let count = vec2u(draw[at], draw[at + 3u]);
        draw[at] = offset.x;
        draw[at + 3u] = offset.y;
        offset += count;
    }
    if (lane == 127u) { arguments(offset); }
}

// Where the dissolving instances of a page start in "visible", from its first word. The solid ones before them take a
// word each, and the draw needs a multiple of its own four.
fn fadeWords() -> u32 { return (page.fade + 3u) & ~3u; }

fn arguments(offset: vec2u) {
    for (var i = 0u; i < 4u; i++) {
        let kind = i & 1u;
        let start = pages[page.row + 13u + (i >> 1u)];
        let at = page.draw + 5u * i;
        draw[at] = pages[page.row + 6u].w;
        draw[at + 1u] = offset[kind];
        draw[at + 2u] = start.x;
        draw[at + 3u] = start.y;
        // Zero without the optional indirect-first-instance feature. A dissolving instance takes four words.
        draw[at + 4u] = select(start.z, (start.z + fadeWords()) / 4u, start.w * kind == 1u);
    }
}

// Earlier survivors of a block in source order.
fn rank(low: u32, bits: u32, lane: u32) -> u32 {
    return select(0u, countOneBits(low), lane >= 32u) + countOneBits(bits & ((1u << (lane & 31u)) - 1u));
}

// Only name the instance. The vertex stage reads it from the shared source.
fn emit(block: u32, lane: u32, solid: bool, to: u32) {
    let b = blocks[page.blocks + block];
    let index = page.source + b.first + lane;
    if (solid) { visible[page.visible + to] = index; }
    else {
        // The last row of an affine transform is free to carry the part, so the vertex stage puts it there. Dissolve.cs
        // takes it out again.
        let part = window(b, index);
        let at = page.visible + fadeWords() + 4u * (to - page.fade);
        visible[at] = index;
        visible[at + 1u] = bitcast<u32>(part.x);
        visible[at + 2u] = bitcast<u32>(part.y);
        visible[at + 3u] = bitcast<u32>(camera(9u).w - 1.0);
    }
    if (camera(7u).w == 1.0) { attributes[page.attributes + to] = data[page.data + b.first + lane]; }
}

@compute @workgroup_size(64)
fn scatter(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    let item = take(group);
    let half = lane >> 5u;
    let bit = 1u << (lane & 31u);
    for (var i = 0u; i < item.y; i++) {
        let at = page.draw + firstMark + (item.x + i) * markWords;
        let solid = (draw[at + half] & bit) != 0u;
        if (!solid && (draw[at + 3u + half] & bit) == 0u) { continue; }
        let start = select(at + 3u, at, solid);
        let to = select(page.fade, 0u, solid) + draw[start + 2u] + rank(draw[start], draw[start + half], lane);
        emit(item.x + i, lane, solid, to);
    }
}

// Only for lists where every page fits in one item. All lanes walk the same masks, so
// their running counts are identical and a separate prefix dispatch is unnecessary.
@compute @workgroup_size(64)
fn compact(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) lane: u32) {
    open(group.x);
    markMasks(vec2u(0u, page.count), lane);
    let bit = 1u << (lane & 31u);
    var offset = vec2u(0u);
    for (var i = 0u; i < page.count; i++) {
        let at = 4u * i;
        let low = vec2u(atomicLoad(&masks[at]), atomicLoad(&masks[at + 2u]));
        let high = vec2u(atomicLoad(&masks[at + 1u]), atomicLoad(&masks[at + 3u]));
        let bits = select(low, high, lane >= 32u);
        if (((bits.x | bits.y) & bit) != 0u) {
            let solid = (bits.x & bit) != 0u;
            let kind = select(1u, 0u, solid);
            let to = select(page.fade, 0u, solid) + offset[kind] + rank(low[kind], bits[kind], lane);
            emit(i, lane, solid, to);
        }
        offset += countOneBits(low) + countOneBits(high);
    }
    if (lane == 0u) { arguments(offset); }
}
