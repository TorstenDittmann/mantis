enable wgpu_ray_query;
// Shadows of the sun from one ray per pixel, for RayTracing.cs. "trace" finds what each pixel sees of the sun, "mean"
// mixes it into a running mean that follows the camera, and "smooth_" runs three times with growing steps.
struct RayFrame {
    inverse: mat4x4f, before: mat4x4f,
    sun: vec4f, light: vec4f, eye: vec4f,
    size: vec4f,
    forward: vec4f, forwardBefore: vec4f,
    mean: vec4f,
}
@group(0) @binding(0) var<storage, read> frame: RayFrame;
@group(0) @binding(1) var rtScene: acceleration_structure;
@group(0) @binding(2) var depth: texture_2d<f32>;
// The new rays: the share of light, two parts of the normal, and depth along the view. Zero depth is the sky.
@group(0) @binding(3) var raw: texture_2d<f32>;
// A running mean: mean, mean of squares (its variance while smoothing), age and depth.
@group(0) @binding(4) var other: texture_2d<f32>;
@group(0) @binding(5) var result: texture_storage_2d<rgba16float, write>;

const STEP = 1;
const RAYS = 1;

fn world(p: vec2i, d: f32) -> vec3f {
    let ndc = vec2f(2.0, -2.0) * ((vec2f(p) + 0.5) / frame.size.xy) + vec2f(-1.0, 1.0);
    let h = frame.inverse * vec4f(ndc, d, 1.0);
    return h.xyz / h.w;
}
fn at(p: vec2i) -> vec3f { return world(p, textureLoad(depth, p, 0).x); }
fn noise(p: vec2f) -> f32 { return fract(52.9829189 * fract(dot(p, vec2f(0.06711056, 0.00583715)))); }

fn fold(d: vec3f) -> vec2f {
    let p = d.xy / (abs(d.x) + abs(d.y) + abs(d.z));
    return select(p, (1.0 - abs(p.yx)) * select(vec2f(-1.0), vec2f(1.0), p >= vec2f(0.0)), d.z < 0.0);
}
fn unfold(p: vec2f) -> vec3f {
    let z = 1.0 - abs(p.x) - abs(p.y);
    return normalize(vec3f(select(p, (1.0 - abs(p.yx)) * select(vec2f(-1.0), vec2f(1.0), p >= vec2f(0.0)), z < 0.0), z));
}

@compute @workgroup_size(8, 8)
fn trace(@builtin(global_invocation_id) id: vec3u) {
    let p = vec2i(id.xy);
    let last = vec2i(frame.size.xy) - 1;
    if (any(p > last)) { return; }
    let d = textureLoad(depth, p, 0).x;
    if (d >= 1.0) {
        textureStore(result, p, vec4f(1.0, 0.0, 0.0, 0.0));
        return;
    }
    let c = world(p, d);
    // The nearer neighbor on each axis lies on the same surface.
    let l = c - at(max(p - vec2i(1, 0), vec2i(0)));
    let r = at(min(p + vec2i(1, 0), last)) - c;
    let u = c - at(max(p - vec2i(0, 1), vec2i(0)));
    let b = at(min(p + vec2i(0, 1), last)) - c;
    let eye = frame.eye.xyz - c;
    let across = select(r, l, (dot(l, l) < dot(r, r) && p.x > 0) || p.x == last.x);
    let down = select(b, u, (dot(u, u) < dot(b, b) && p.y > 0) || p.y == last.y);
    var n = normalize(cross(down, across));
    if (dot(n, eye) < 0.0) { n = -n; }
    let z = dot(frame.forward, vec4f(c, 1.0));
    var seen = 0.0;
    let toward = frame.sun.xyz;
    // Surfaces that turn away get no direct light anyway, but thin ones may let some through.
    let side = select(-n, n, dot(n, toward) >= 0.0);
    let away = length(eye);
    let x = normalize(cross(select(vec3f(1.0, 0.0, 0.0), vec3f(0.0, 1.0, 0.0), abs(toward.y) < 0.9), toward));
    for (var i = 0; i < RAYS; i++) {
    let shift = 5.588238 * ((frame.eye.w + f32(i)) % 64.0);
    let radius = frame.sun.w * sqrt(noise(vec2f(p) + shift));
    let turn = 6.2831853 * noise(vec2f(p.yx) + 37.0 + shift);
    let direction = normalize(toward + radius * (x * cos(turn) + cross(toward, x) * sin(turn)));
    var query: ray_query;
    rayQueryInitialize(&query, rtScene, RayDesc(RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_TERMINATE_ON_FIRST_HIT, 0xffu, 1e-4, 1000.0,
        c + side * max(0.004, 0.001 * away), direction));
    while (rayQueryProceed(&query)) {}
    if (rayQueryGetCommittedIntersection(&query).kind == RAY_QUERY_INTERSECTION_NONE) { seen += 1.0; }
    }
    textureStore(result, p, vec4f(seen / f32(RAYS), fold(n), z));
}

@compute @workgroup_size(8, 8)
fn mean(@builtin(global_invocation_id) id: vec3u) {
    let p = vec2i(id.xy);
    let last = vec2i(frame.size.xy) - 1;
    if (any(p > last)) { return; }
    let now = textureLoad(raw, p, 0);
    if (now.w <= 0.0) {
        textureStore(result, p, vec4f(1.0, 0.0, 0.0, 0.0));
        return;
    }
    // Light around the pixel bounds what an older frame may claim.
    var low = 1.0;
    var high = 0.0;
    var near = 0.0;
    var count = 0.0;
    for (var y = -2; y <= 2; y++) {
        for (var x = -2; x <= 2; x++) {
            let c = textureLoad(raw, clamp(p + vec2i(x, y), vec2i(0), last), 0);
            if (abs(c.w - now.w) > 0.05 * now.w) { continue; }
            near += c.x;
            count += 1.0;
        }
    }
    near /= count;
    let spread = sqrt(near * (1.0 - near));
    low = near - spread;
    high = near + spread;
    var past = vec4f(0.0);
    var weight = 0.0;
    if (frame.mean.x > 0.5) {
        let c = world(p, textureLoad(depth, p, 0).x);
        let clip = frame.before * vec4f(c, 1.0);
        let expected = dot(frame.forwardBefore, vec4f(c, 1.0));
        let place = (clip.xy / clip.w * vec2f(0.5, -0.5) + 0.5) * frame.size.xy - 0.5;
        let corner = vec2i(floor(place));
        let part = place - floor(place);
        for (var i = 0; i < 4; i++) {
            let q = corner + vec2i(i & 1, i >> 1u);
            if (clip.w <= 0.0 || any(q < vec2i(0)) || any(q > last)) { continue; }
            let c = textureLoad(other, q, 0);
            if (abs(c.w - expected) > 0.03 * expected) { continue; }
            let share = mix(1.0 - part, part, vec2f(vec2i(i & 1, i >> 1u)));
            past += c * share.x * share.y;
            weight += share.x * share.y;
        }
    }
    var out = vec4f(now.x, now.x * now.x, 1.0, now.w);
    if (weight > 0.05) {
        past /= weight;
        let held = clamp(past.x, low, high);
        let age = min(past.z * (1.0 - min(1.0, 2.0 * abs(held - past.x))) + 1.0, 24.0);
        out = vec4f(mix(held, now.x, 1.0 / age), mix(past.y, now.x * now.x, 1.0 / age), age, now.w);
    }
    textureStore(result, p, out);
}

@compute @workgroup_size(8, 8)
fn smooth_(@builtin(global_invocation_id) id: vec3u) {
    let p = vec2i(id.xy);
    let last = vec2i(frame.size.xy) - 1;
    if (any(p > last)) { return; }
    let c = textureLoad(other, p, 0);
    if (c.w <= 0.0) {
        textureStore(result, p, c);
        return;
    }
    let shape = textureLoad(raw, p, 0);
    let n = unfold(shape.yz);
    let place = world(p, textureLoad(depth, p, 0).x);
    var variance = c.y;
    // One ray says little about its own noise, so young pixels count as noisy.
    if (STEP == 1) { variance = max(c.y - c.x * c.x, 0.0) / c.z + 0.25 / (c.z * c.z); }
    let deviation = 2.0 * sqrt(variance) + 0.01;
    var sum = c.x;
    var noiseSum = variance;
    var total = 1.0;
    for (var y = -1; y <= 1; y++) {
        for (var x = -1; x <= 1; x++) {
            if (x == 0 && y == 0) { continue; }
            let q = p + STEP * vec2i(x, y);
            if (any(q < vec2i(0)) || any(q > last)) { continue; }
            let o = textureLoad(other, q, 0);
            if (o.w <= 0.0) { continue; }
            let m = unfold(textureLoad(raw, q, 0).yz);
            let off = at(q) - place;
            // Points off the plane of this surface belong to another one.
            var w = select(0.5, 1.0, x == 0 || y == 0) * pow(max(dot(n, m), 0.0), 32.0)
                * exp(-abs(dot(off, n)) / (0.002 * c.w + 0.003)) * exp(-abs(o.x - c.x) / deviation);
            var v = o.y;
            if (STEP == 1) { v = max(o.y - o.x * o.x, 0.0) / o.z + 0.25 / (o.z * o.z); }
            sum += w * o.x;
            noiseSum += w * w * v;
            total += w;
        }
    }
    textureStore(result, p, vec4f(sum / total, noiseSum / (total * total), c.z, c.w));
}
