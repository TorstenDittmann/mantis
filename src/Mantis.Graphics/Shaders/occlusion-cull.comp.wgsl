// Keep the instances of one batch that may show in front of this frame's camera depth. Each thread
// tests one instance: its mesh box, moved by the instance transform and grown by the batch's vertex
// reach, is projected to the screen. The instance is left out when the box is outside the view, or
// when its nearest point is deeper than the deepest depth the pyramid holds over the box's rectangle.
// Kept instances are copied, in any order, after the batch's first slot in the visible buffer, and
// counted into the batch's indirect draw. Hand-written WGSL with no GLSL source.
//
// Matrices are System.Numerics rows, so m * v transforms a point as the engine does on the CPU.

struct Instance {
    model: mat4x4<f32>,
    color: vec4<f32>,
}

struct Cull {
    view_projection: mat4x4<f32>,
    // Mesh box corners in model space. min.w is the vertex reach in world units.
    bounds_min: vec4<f32>,
    bounds_max: vec4<f32>,
    // Camera depth width and height in pixels, and the number of pyramid levels.
    screen: vec4<f32>,
    // Instance count, first visible slot, indirect draw index, pyramid level count.
    batch: vec4<u32>,
    // Per level: width, height and offset in the pyramid.
    levels: array<vec4<u32>, 16>,
}

@group(0) @binding(0) var<storage, read> instances: array<Instance>;
@group(0) @binding(1) var<storage, read> pyramid: array<f32>;
@group(0) @binding(2) var<storage, read_write> visible: array<Instance>;
@group(0) @binding(3) var<storage, read_write> draws: array<atomic<u32>>;
@group(1) @binding(0) var<uniform> cull: Cull;

fn shows(m: mat4x4<f32>) -> bool {
    if (cull.screen.w > .5) {
        return true;
    }
    let center = (cull.bounds_min.xyz + cull.bounds_max.xyz) * .5;
    let half = (cull.bounds_max.xyz - cull.bounds_min.xyz) * .5;
    let middle = (m * vec4<f32>(center, 1.)).xyz;
    let reach = abs(m[0].xyz) * half.x + abs(m[1].xyz) * half.y + abs(m[2].xyz) * half.z + vec3<f32>(cull.bounds_min.w);
    var low = vec3<f32>(1e30);
    var high = vec3<f32>(-1e30);
    for (var k = 0u; k < 8u; k++) {
        let side = vec3<f32>(f32(k & 1u), f32((k >> 1u) & 1u), f32((k >> 2u) & 1u)) * 2. - 1.;
        let clip = cull.view_projection * vec4<f32>(middle + reach * side, 1.);
        // A corner behind the eye: the box crosses the camera plane, so keep it.
        if (clip.w <= 1e-5) {
            return true;
        }
        let ndc = clip.xyz / clip.w;
        low = min(low, ndc);
        high = max(high, ndc);
    }
    if (high.x < -1. || low.x > 1. || high.y < -1. || low.y > 1. || low.z > 1. || high.z < 0.) {
        return false;
    }
    if (low.z <= 0.) {
        return true;
    }
    let size = cull.screen.xy;
    let x0 = u32(clamp((max(low.x, -1.) * .5 + .5) * size.x, 0., size.x - 1.));
    let x1 = u32(clamp((min(high.x, 1.) * .5 + .5) * size.x, 0., size.x - 1.));
    let y0 = u32(clamp((.5 - min(high.y, 1.) * .5) * size.y, 0., size.y - 1.));
    let y1 = u32(clamp((.5 - max(low.y, -1.) * .5) * size.y, 0., size.y - 1.));
    // Level n halves the pixels n + 1 times. Use the finest level where the box spans at most 3x3 texels.
    var n = 0u;
    let count = cull.batch.w;
    loop {
        let shift = n + 1u;
        if (n + 1u >= count || ((x1 >> shift) - (x0 >> shift) < 3u && (y1 >> shift) - (y0 >> shift) < 3u)) {
            break;
        }
        n++;
    }
    let level = cull.levels[n];
    let shift = n + 1u;
    var deepest = 0.;
    for (var y = y0 >> shift; y <= min(y1 >> shift, level.y - 1u); y++) {
        for (var x = x0 >> shift; x <= min(x1 >> shift, level.x - 1u); x++) {
            deepest = max(deepest, pyramid[level.z + y * level.x + x]);
        }
    }
    return low.z <= deepest;
}

@compute @workgroup_size(64)
fn main(@builtin(global_invocation_id) id: vec3<u32>) {
    let i = id.x + id.y * 4194240u; // 65535 groups of 64 per row.
    if (i >= cull.batch.x) {
        return;
    }
    let instance = instances[i];
    if (!shows(instance.model)) {
        return;
    }
    let slot = atomicAdd(&draws[cull.batch.z * 5u + 1u], 1u);
    visible[cull.batch.y + slot] = instance;
}
