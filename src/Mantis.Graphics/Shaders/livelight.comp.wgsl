// Live indirect light. "trace" follows 64 rays from each listed probe, "blend" mixes them into the probe's running
// means and "publish" writes the texels that lit.frag reads, in the layout of LightBaker. The rules of LightTracer
// hold here too, so a scene that rests looks like its bake. LightScene describes the geometry.
struct Lamp {
    position: vec3f, range: f32,
    intensity: vec3f, spot: f32,
    axis: vec3f, inner: f32,
    outer: f32, falloff: f32, pad1: f32, pad2: f32,
}
struct Frame {
    low: vec3f, reach: f32,
    spacing: vec3f, columns: u32,
    count: vec3u, lamps: u32,
    sun: vec3f, objects: u32,
    sunLight: vec3f, placed: u32,
    // Cosine and sine of the rotation, intensity and face size. Without a size the light is constant.
    sky: vec4f,
    // Rounds since the list was written, one while the probes hold no earlier light, and what to add to the ages.
    round: u32, fresh: u32, older: u32, pad0: u32,
    lamp: array<Lamp, 1024>,
    // Probe in the low half and age in the high half, then how often it traced.
    list: array<vec2u>,
}
@group(0) @binding(0) var<storage, read> frame: Frame;
// The row of the environment that LightTracer.Sky reads, four halves to a texel.
@group(0) @binding(1) var<storage, read> skyTexels: array<vec2u>;
@group(0) @binding(2) var<storage, read> nodes: array<vec4u>;
@group(0) @binding(3) var<storage, read> triangles: array<vec4u>;
// The tree over the objects, then the objects.
@group(0) @binding(4) var<storage, read> objects: array<vec4u>;
@group(0) @binding(5) var<storage, read_write> sums: array<f32>;
@group(0) @binding(6) var<storage, read_write> state: array<f32>;
@group(0) @binding(7) var<storage, read_write> texels: array<vec2u>;

const RAYS = 64u;
const BOUNCES = 4u;
const FAR = 1e30;
const PI = 3.14159265359;
// Light and its three slopes, the share of rays that saw a back, then sums of distance, its square and weight.
const BEHIND = 12u;
const DEPTH = 13u;
const VALUES = 121u;
const SIDE = 6u;

struct Hit { t: f32, triangle: u32, object: u32 }

var<private> stack: array<vec2u, 96>;

fn reciprocal(d: vec3f) -> vec3f {
    return select(1.0 / d, vec3f(1e20), abs(d) < vec3f(1e-20));
}

// The distance to a box, or a negative number.
fn enter(low: vec3f, high: vec3f, origin: vec3f, inverse: vec3f, limit: f32) -> f32 {
    let a = (low - origin) * inverse;
    let b = (high - origin) * inverse;
    let n = min(a, b);
    let f = max(a, b);
    let near = max(0.0, max(n.x, max(n.y, n.z)));
    return select(-1.0, near, near <= min(f.x, min(f.y, f.z)) * 1.00001 && near <= limit);
}

// The nearest hit before the limit, or any hit.
fn find(origin: vec3f, direction: vec3f, limit: f32, quick: bool) -> Hit {
    var hit = Hit(limit, 0xffffffffu, 0u);
    if (frame.objects == 0u) { return hit; }
    let outerInverse = reciprocal(direction);
    // Entries hold a node and the distance at which the ray enters it.
    var depth = 1u;
    stack[0] = vec2u(0u, 0u);
    while (depth > 0u) {
        depth--;
        let top = stack[depth];
        if (bitcast<f32>(top.y) > hit.t) { continue; }
        let a = objects[2u * top.x];
        let b = objects[2u * top.x + 1u];
        if (b.w == 0u) {
            depth = push(depth, a.w, objects[2u * a.w], objects[2u * a.w + 1u], objects[2u * a.w + 2u], objects[2u * a.w + 3u],
                origin, outerInverse, hit.t);
            continue;
        }
        for (var i = a.w; i < a.w + b.w; i++) {
            let at = frame.placed + 4u * i;
            let x = bitcast<vec4f>(objects[at]);
            let y = bitcast<vec4f>(objects[at + 1u]);
            let z = bitcast<vec4f>(objects[at + 2u]);
            let o = vec3f(dot(x, vec4f(origin, 1.0)), dot(y, vec4f(origin, 1.0)), dot(z, vec4f(origin, 1.0)));
            let d = vec3f(dot(x.xyz, direction), dot(y.xyz, direction), dot(z.xyz, direction));
            let inverse = reciprocal(d);
            let root = objects[at + 3u].w;
            let base = depth;
            let start = enter(bitcast<vec3f>(nodes[2u * root].xyz), bitcast<vec3f>(nodes[2u * root + 1u].xyz), o, inverse, hit.t);
            if (start < 0.0) { continue; }
            stack[depth] = vec2u(root, bitcast<u32>(start));
            depth++;
            while (depth > base) {
                depth--;
                let node = stack[depth];
                if (bitcast<f32>(node.y) > hit.t) { continue; }
                let first = nodes[2u * node.x].w;
                let count = nodes[2u * node.x + 1u].w;
                if (count == 0u) {
                    depth = push(depth, first, nodes[2u * first], nodes[2u * first + 1u], nodes[2u * first + 2u], nodes[2u * first + 3u],
                        o, inverse, hit.t);
                    continue;
                }
                for (var t = first; t < first + count; t++) {
                    let e1 = bitcast<vec3f>(triangles[3u * t + 1u].xyz);
                    let e2 = bitcast<vec3f>(triangles[3u * t + 2u].xyz);
                    let p = cross(d, e2);
                    let det = dot(e1, p);
                    if (det == 0.0) { continue; }
                    let s = o - bitcast<vec3f>(triangles[3u * t].xyz);
                    let u = dot(s, p) / det;
                    let q = cross(s, e1);
                    let v = dot(d, q) / det;
                    let far = dot(e2, q) / det;
                    if (u >= -1e-6 && v >= -1e-6 && u + v <= 1.000001 && far > 1e-5 && far < hit.t) {
                        hit = Hit(far, t, i);
                        if (quick) { return hit; }
                    }
                }
            }
        }
    }
    return hit;
}

// Add the children that the ray meets, the nearer one on top.
fn push(depth: u32, first: u32, lowA: vec4u, highA: vec4u, lowB: vec4u, highB: vec4u, origin: vec3f, inverse: vec3f, limit: f32) -> u32 {
    let a = enter(bitcast<vec3f>(lowA.xyz), bitcast<vec3f>(highA.xyz), origin, inverse, limit);
    let b = enter(bitcast<vec3f>(lowB.xyz), bitcast<vec3f>(highB.xyz), origin, inverse, limit);
    var top = depth;
    if (top > 93u) { return top; }
    let swap = a <= b;
    let last = vec2u(select(first, first + 1u, swap), bitcast<u32>(select(a, b, swap)));
    let next = vec2u(select(first + 1u, first, swap), bitcast<u32>(select(b, a, swap)));
    if (max(a, b) >= 0.0 && min(a, b) >= 0.0) {
        stack[top] = last;
        top++;
        stack[top] = next;
        top++;
    } else if (a >= 0.0) {
        stack[top] = vec2u(first, bitcast<u32>(a));
        top++;
    } else if (b >= 0.0) {
        stack[top] = vec2u(first + 1u, bitcast<u32>(b));
        top++;
    }
    return top;
}

fn skyTexel(x: i32, y: i32, pitch: i32) -> vec3f {
    let c = skyTexels[y * 6 * pitch + x];
    return vec3f(unpack2x16float(c.x), unpack2x16float(c.y).x);
}

fn sky(world: vec3f) -> vec3f {
    let size = frame.sky.w;
    if (size == 0.0) { return vec3f(0.12); }
    let d = vec3f(frame.sky.x * world.x - frame.sky.y * world.z, world.y, frame.sky.y * world.x + frame.sky.x * world.z);
    let a = abs(d);
    var face = 0;
    var uv = vec2f(0.0);
    var m = a.x;
    if (a.x >= a.y && a.x >= a.z) {
        face = select(1, 0, d.x > 0.0);
        uv = vec2f(select(d.z, -d.z, d.x > 0.0), -d.y);
    } else if (a.y >= a.z) {
        m = a.y;
        face = select(3, 2, d.y > 0.0);
        uv = vec2f(d.x, select(-d.z, d.z, d.y > 0.0));
    } else {
        m = a.z;
        face = select(5, 4, d.z > 0.0);
        uv = vec2f(select(-d.x, d.x, d.z > 0.0), -d.y);
    }
    let p = (uv / m * 0.5 + 0.5) * size + 0.5;
    let at = clamp(vec2i(p), vec2i(0), vec2i(i32(size)));
    let f = p - vec2f(at);
    let pitch = i32(size) + 2;
    let x = face * pitch + at.x;
    return frame.sky.z * mix(mix(skyTexel(x, at.y, pitch), skyTexel(x + 1, at.y, pitch), f.x),
        mix(skyTexel(x, at.y + 1, pitch), skyTexel(x + 1, at.y + 1, pitch), f.x), f.y);
}

// Direct irradiance over pi.
fn direct(p: vec3f, n: vec3f) -> vec3f {
    var sum = vec3f(0.0);
    let facing = dot(n, frame.sun);
    if (facing > 0.0 && any(frame.sunLight > vec3f(0.0)) && find(p, frame.sun, FAR, true).t == FAR) { sum += frame.sunLight * facing; }
    for (var i = 0u; i < frame.lamps; i++) {
        let position = frame.lamp[i].position;
        let range = frame.lamp[i].range;
        let to = position - p;
        let d2 = dot(to, to);
        let r2 = range * range;
        if (d2 >= r2) { continue; }
        let d = sqrt(d2);
        let l = select(n, to / max(d, 1e-20), d > 0.0);
        let nl = dot(n, l);
        if (nl <= 0.0) { continue; }
        let cutoff = max(0.0, 1.0 - d2 * d2 / (r2 * r2));
        var amount = cutoff * cutoff / max(d2, 1e-4) * nl / PI;
        if (frame.lamp[i].falloff != 0.0) { amount *= pow(max(d2, 1e-4), frame.lamp[i].falloff); }
        if (frame.lamp[i].spot > 0.0) {
            let s = clamp((-dot(l, frame.lamp[i].axis) - frame.lamp[i].outer) / (frame.lamp[i].inner - frame.lamp[i].outer), 0.0, 1.0);
            amount *= s * s * (3.0 - 2.0 * s);
        }
        if (amount > 0.0 && find(p, l, d, true).t == d) { sum += frame.lamp[i].intensity * amount; }
    }
    return sum;
}

fn octahedral(d: vec3f) -> vec2f {
    let a = abs(d);
    var p = d.xy / (a.x + a.y + a.z);
    if (d.z < 0.0) { p = (1.0 - abs(p.yx)) * select(vec2f(-1.0), vec2f(1.0), p >= vec2f(0.0)); }
    return p * 0.5 + 0.5;
}

fn unoctahedral(uv: vec2f) -> vec3f {
    let p = 2.0 * uv - 1.0;
    let z = 1.0 - abs(p.x) - abs(p.y);
    let q = select(p, (1.0 - abs(p.yx)) * select(vec2f(-1.0), vec2f(1.0), p >= vec2f(0.0)), z < 0.0);
    return normalize(vec3f(q, z));
}

fn halves(x: u32, y: u32) -> vec4f {
    let c = texels[y * frame.columns * 8u + x];
    return vec4f(unpack2x16float(c.x), unpack2x16float(c.y));
}

fn moments(tile: vec2f) -> vec2f {
    let p = tile - 0.5;
    let at = vec2u(p);
    let f = p - vec2f(at);
    return mix(mix(halves(at.x, at.y).xy, halves(at.x + 1u, at.y).xy, f.x),
        mix(halves(at.x, at.y + 1u).xy, halves(at.x + 1u, at.y + 1u).xy, f.x), f.y);
}

// probeLight in lit.frag: irradiance over pi from the probes as they were before this round, and how far they apply.
fn probeLight(world: vec3f, n: vec3f, v: vec3f) -> vec4f {
    if (frame.fresh != 0u) { return vec4f(0.0); }
    let last = vec3f(frame.count - 1u);
    let cell = (world - frame.low) / frame.spacing;
    let beyond = max(max(-cell, cell - last), vec3f(0.0));
    let inside = min(2.0 - 2.0 * max(beyond.x, max(beyond.y, beyond.z)), 1.0);
    if (inside <= 0.0) { return vec4f(0.0); }
    let nearest = min(frame.spacing.x, min(frame.spacing.y, frame.spacing.z));
    let origin = world + (0.6 * n + 0.4 * v) * 0.25 * nearest;
    let low = vec3u(clamp(floor(cell), vec3f(0.0), last));
    let part = clamp(cell - vec3f(low), vec3f(0.0), vec3f(1.0));
    var light = vec3f(0.0);
    var total = 0.0;
    for (var i = 0u; i < 8u; i++) {
        let corner = vec3u(i & 1u, (i >> 1u) & 1u, i >> 2u);
        let share = mix(1.0 - part, part, vec3f(corner));
        var weight = share.x * share.y * share.z;
        if (weight < 1e-4) { continue; }
        let at = min(low + corner, frame.count - 1u);
        let index = (at.z * frame.count.y + at.y) * frame.count.x + at.x;
        let x = index % frame.columns * 8u;
        let y = index / frame.columns * 9u;
        let probe = frame.low + vec3f(at) * frame.spacing;
        let to = probe - world;
        let facing = 0.5 * dot(to / max(length(to), 1e-6), n) + 0.5;
        weight *= facing * facing + 0.05;
        let away = origin - probe;
        let range = length(away);
        let m = moments(vec2f(f32(x), f32(y + 1u)) + 1.0 + octahedral(select(n, away / max(range, 1e-20), range > 1e-6)) * 6.0);
        if (range > m.x) {
            let variance = abs(m.y - m.x * m.x);
            let past = range - m.x;
            let seen = variance / max(variance + past * past, 1e-8);
            weight *= max(seen * seen * seen, 1e-4);
        }
        if (halves(x + 3u, y).x < 0.5) { weight *= 1e-3; }
        let across = vec4f(1.0, n);
        light += weight * max(vec3f(dot(halves(x, y), across), dot(halves(x + 1u, y), across), dot(halves(x + 2u, y), across)), vec3f(0.0));
        total += weight;
    }
    return vec4f(light / max(total, 1e-12), inside);
}

fn next(seed: ptr<function, u32>) -> f32 {
    *seed = *seed * 747796405u + 2891336453u;
    let word = ((*seed >> ((*seed >> 28u) + 4u)) ^ *seed) * 277803737u;
    return f32(((word >> 22u) ^ word) >> 8u) / 16777216.0;
}

fn hemisphere(n: vec3f, a: f32, b: f32) -> vec3f {
    let x = normalize(cross(select(vec3f(1.0, 0.0, 0.0), vec3f(0.0, 1.0, 0.0), abs(n.y) < 0.9), n));
    let r = sqrt(a);
    return normalize(x * (r * cos(2.0 * PI * b)) + cross(n, x) * (r * sin(2.0 * PI * b)) + n * max(sqrt(1.0 - a), 1e-3));
}

// A tiny, very bright patch found by one ray would leave a spot.
fn limited(c: vec3f) -> vec3f { return c * min(1.0, 64.0 / max(max(c.x, max(c.y, c.z)), 1e-6)); }

fn unpackColor(c: u32) -> vec3f {
    let v = vec3f(f32(c & 2047u) / 2047.0, f32((c >> 11u) & 2047u) / 2047.0, f32(c >> 22u) / 1023.0);
    return v * v;
}

fn unpackLight(c: u32) -> vec3f {
    return vec3f(f32(c & 511u), f32((c >> 9u) & 511u), f32((c >> 18u) & 511u)) * exp2(f32(c >> 27u) - 24.0);
}

// Light along a ray, and its length. The length is negative when it ends at the back of a surface.
fn look(start: vec3f, along: vec3f, noise: u32) -> vec4f {
    var sum = vec3f(0.0);
    var through = vec3f(1.0);
    var origin = start;
    var direction = along;
    var distance = FAR;
    var seed = noise;
    for (var bounce = 0u; bounce < BOUNCES; bounce++) {
        let hit = find(origin, direction, FAR, false);
        if (hit.triangle == 0xffffffffu) {
            sum += limited(through * sky(direction));
            break;
        }
        let place = frame.placed + 4u * hit.object;
        let tint = objects[place + 3u];
        let a = triangles[3u * hit.triangle];
        let b = triangles[3u * hit.triangle + 1u];
        let c = triangles[3u * hit.triangle + 2u];
        let front = cross(bitcast<vec3f>(b.xyz), bitcast<vec3f>(c.xyz));
        var n = normalize(bitcast<vec3f>(objects[place].xyz) * front.x + bitcast<vec3f>(objects[place + 1u].xyz) * front.y
            + bitcast<vec3f>(objects[place + 2u].xyz) * front.z);
        let back = dot(n, direction) > 0.0;
        // The hidden side of a closed or single-sided surface absorbs light.
        let absorbs = back && c.w == 0u;
        if (bounce == 0u) { distance = select(hit.t, -hit.t, absorbs); }
        if (absorbs) { break; }
        if (back) { n = -n; }
        sum += limited(through * unpackLight(b.w));
        through *= clamp(unpackColor(a.w) * bitcast<vec3f>(tint.xyz), vec3f(0.0), vec3f(0.95));
        let p = origin + direction * hit.t;
        let q = abs(p);
        origin = p + n * (5e-4 + 2e-6 * max(q.x, max(q.y, q.z)));
        let known = probeLight(origin, n, -direction);
        sum += limited(through * (direct(origin, n) + known.rgb * known.a));
        // Where the probes do not reach, follow the light further.
        through *= 1.0 - known.a;
        if (max(through.x, max(through.y, through.z)) < 0.01) { break; }
        let u = next(&seed);
        direction = hemisphere(n, u, next(&seed));
    }
    return vec4f(sum, distance);
}

fn hash(v: u32) -> u32 {
    var x = v * 747796405u + 2891336453u;
    x = ((x >> ((x >> 28u) + 4u)) ^ x) * 277803737u;
    return (x >> 22u) ^ x;
}

var<workgroup> seen: array<vec4f, 64>;
var<workgroup> directions: array<vec3f, 64>;

@compute @workgroup_size(64)
fn trace(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) i: u32) {
    let entry = frame.list[group.x];
    let probe = entry.x & 0xffffu;
    // Points that stay evenly spread however many a probe takes, turned differently for each probe.
    let index = (entry.y + frame.round) * RAYS + i;
    let turn = hash(probe);
    let a = f32((turn + index * 3242174889u) >> 8u) / 16777216.0;
    let b = f32((hash(turn) + index * 2447445414u) >> 8u) / 16777216.0;
    let h = 1.0 - 2.0 * a;
    let r = sqrt(max(0.0, 1.0 - h * h));
    let d = normalize(vec3f(r * cos(2.0 * PI * b), h, r * sin(2.0 * PI * b)));
    let position = frame.low + frame.spacing * vec3f(vec3u(probe % frame.count.x, probe / frame.count.x % frame.count.y,
        probe / (frame.count.x * frame.count.y)));
    directions[i] = d;
    seen[i] = look(position, d, hash(turn ^ index));
    workgroupBarrier();

    let base = group.x * VALUES;
    if (i < SIDE * SIDE) {
        let axis = unoctahedral((vec2f(vec2u(i % SIDE, i / SIDE)) + 0.5) / f32(SIDE));
        var sum = vec3f(0.0);
        for (var k = 0u; k < RAYS; k++) {
            var w = dot(directions[k], axis);
            if (w <= 0.0) { continue; }
            // The 32nd power keeps each texel to a narrow cone.
            w *= w; w *= w; w *= w; w *= w; w *= w;
            // Shorten rays into the back of a surface, so points behind it do not trust this probe.
            let t = seen[k].w;
            let far = min(select(t, -0.2 * t, t < 0.0), frame.reach);
            sum += w * vec3f(far, far * far, 1.0);
        }
        sums[base + DEPTH + 3u * i] = sum.x;
        sums[base + DEPTH + 3u * i + 1u] = sum.y;
        sums[base + DEPTH + 3u * i + 2u] = sum.z;
    } else if (i < SIDE * SIDE + 4u) {
        let term = i - SIDE * SIDE;
        var sum = vec4f(0.0);
        for (var k = 0u; k < RAYS; k++) {
            let across = vec4f(1.0, 2.0 * directions[k]);
            sum += vec4f(seen[k].rgb * across[term], select(0.0, 1.0, seen[k].w < 0.0));
        }
        sum /= f32(RAYS);
        for (var k = 0u; k < 3u; k++) { sums[base + 3u * term + k] = sum[k]; }
        if (term == 0u) { sums[base + BEHIND] = sum.w; }
    }
}

@compute @workgroup_size(64)
fn blend(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) i: u32) {
    let entry = frame.list[group.x];
    let age = (entry.x >> 16u) + frame.older;
    let probe = entry.x & 0xffffu;
    // Later rays saw better light in the probes, so they count for more than an even mean.
    let share = 2.0 / f32(age + 2u);
    for (var k = i; k < VALUES; k += 64u) {
        let found = sums[group.x * VALUES + k];
        state[probe * VALUES + k] = select(mix(state[probe * VALUES + k], found, share), found, age == 0u);
    }
}

fn valid(probe: u32) -> bool { return state[probe * VALUES + BEHIND] <= 0.25; }

fn term(probe: u32, channel: u32) -> vec4f {
    let at = probe * VALUES + channel;
    return vec4f(state[at], state[at + 3u], state[at + 6u], state[at + 9u]);
}

@compute @workgroup_size(64)
fn publish(@builtin(workgroup_id) group: vec3u, @builtin(local_invocation_index) i: u32) {
    let probe = frame.list[group.x].x & 0xffffu;
    let width = frame.columns * 8u;
    let x = probe % frame.columns * 8u;
    let y = probe / frame.columns * 9u;
    let good = valid(probe);
    // The border repeats the texel across the fold of the octahedron.
    var p = vec2i(vec2u(i % 8u, i / 8u)) - 1;
    let side = i32(SIDE);
    if (p.x < 0 || p.x >= side) { p = vec2i(clamp(p.x, 0, side - 1), side - 1 - p.y); }
    if (p.y < 0 || p.y >= side) { p = vec2i(side - 1 - p.x, clamp(p.y, 0, side - 1)); }
    let at = probe * VALUES + DEPTH + 3u * u32(p.y * side + p.x);
    var depth = vec2f(state[at], state[at + 1u]) / max(state[at + 2u], 1e-12);
    if (!good) { depth = vec2f(0.0); }
    texels[(y + 1u + i / 8u) * width + x + i % 8u] = vec2u(pack2x16float(depth), 0u);
    if (i >= 8u) { return; }
    var top = vec4f(0.0);
    if (i < 3u) {
        top = term(probe, i);
        if (!good) {
            // A probe inside a wall takes the light of its neighbors. Shaders use it last.
            let cell = vec3i(vec3u(probe % frame.count.x, probe / frame.count.x % frame.count.y, probe / (frame.count.x * frame.count.y)));
            top = vec4f(0.0);
            var found = 0.0;
            for (var k = 0; k < 6; k++) {
                var step = vec3i(0);
                step[k / 2] = 2 * (k % 2) - 1;
                let other = cell + step;
                if (any(other < vec3i(0)) || any(other >= vec3i(frame.count))) { continue; }
                let index = (u32(other.z) * frame.count.y + u32(other.y)) * frame.count.x + u32(other.x);
                if (!valid(index)) { continue; }
                top += term(index, i);
                found += 1.0;
            }
            top /= max(found, 1.0);
        }
    } else if (i == 3u && good) { top = vec4f(1.0, 0.0, 0.0, 0.0); }
    top = clamp(top, vec4f(-65504.0), vec4f(65504.0));
    texels[y * width + x + i] = vec2u(pack2x16float(top.xy), pack2x16float(top.zw));
}
