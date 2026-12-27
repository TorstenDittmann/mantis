// Shape blending and linear blend skinning of one rig part for one pose. Hand-written WGSL with no GLSL source.
// It matches SkinPart.Deform in Mantis.Rendering, the CPU reference, step for step.
// Vertices are Mantis.Rendering.Vertex: position, normal, color and UV as 12 packed floats.
// Weights are SkinWeights: four palette indices, then four weights, as 8 words.
// The palette holds four rows per joint in System.Numerics order, so a point is p.x * r0 + p.y * r1 + p.z * r2 + r3.

// Three aligned loads and stores per vertex. vec3 members would insert padding in the host layout.
struct Vertex {
    positionNormalX: vec4<f32>,
    normalYZColorRG: vec4<f32>,
    colorBAUv: vec4<f32>,
}
struct Influences {
    joints: vec4<u32>,
    amount: vec4<f32>,
}
@group(0) @binding(0) var<storage, read> bind: array<Vertex>;
@group(0) @binding(1) var<storage, read> weights: array<Influences>;
@group(0) @binding(2) var<storage, read> palette: array<vec4<f32>>;
// MorphSet.Table: where each vertex's entries begin and a final end, then seven words per entry with the shape's
// index, its position offset and its normal offset. A part without shapes binds a single zero.
@group(0) @binding(3) var<storage, read> shapes: array<u32>;
@group(0) @binding(4) var<storage, read> amounts: array<f32>;
@group(0) @binding(5) var<storage, read_write> skinned: array<Vertex>;

fn row(joint: u32, index: u32) -> vec4<f32> {
    return palette[joint * 4u + index];
}

@compute @workgroup_size(64)
fn main(@builtin(global_invocation_id) id: vec3<u32>) {
    let i = id.x + id.y * 4194240u; // 65535 groups of 64 per row.
    if (i >= arrayLength(&skinned)) {
        return;
    }
    let vertex = bind[i];
    let joints = weights[i].joints;
    let amount = weights[i].amount;
    let first = joints.x;
    var r0 = row(first, 0u) * amount.x;
    var r1 = row(first, 1u) * amount.x;
    var r2 = row(first, 2u) * amount.x;
    var r3 = row(first, 3u) * amount.x;
    for (var k = 1u; k < 4u; k++) {
        let s = amount[k];
        if (s != 0.0) {
            let j = joints[k];
            r0 += row(j, 0u) * s;
            r1 += row(j, 1u) * s;
            r2 += row(j, 2u) * s;
            r3 += row(j, 3u) * s;
        }
    }
    var p = vertex.positionNormalX.xyz;
    let authored = vec3<f32>(vertex.positionNormalX.w, vertex.normalYZColorRG.xy);
    var n = authored;
    let vertices = arrayLength(&bind);
    if (arrayLength(&shapes) > vertices) {
        for (var k = shapes[i]; k < shapes[i + 1u]; k++) {
            let e = vertices + 1u + k * 7u;
            let a = amounts[shapes[e]];
            if (a != 0.0) {
                p += a * vec3<f32>(bitcast<f32>(shapes[e + 1u]), bitcast<f32>(shapes[e + 2u]), bitcast<f32>(shapes[e + 3u]));
                n += a * vec3<f32>(bitcast<f32>(shapes[e + 4u]), bitcast<f32>(shapes[e + 5u]), bitcast<f32>(shapes[e + 6u]));
            }
        }
        // A zero normal marks an unlit vertex. Opposing shapes that cancel a normal keep the authored one.
        if (all(authored == vec3<f32>(0.0)) || dot(n, n) <= 1e-12) {
            n = authored;
        }
    }
    let position = p.x * r0.xyz + p.y * r1.xyz + p.z * r2.xyz + r3.xyz;
    var normal = n;
    // A zero normal marks an unlit vertex.
    if (any(n != vec3<f32>(0.0))) {
        // The cofactor matrix is the inverse transpose times the determinant. Only its sign matters.
        let x = r0.xyz;
        let y = r1.xyz;
        let z = r2.xyz;
        let yz = cross(y, z);
        var result = n.x * yz + n.y * cross(z, x) + n.z * cross(x, y);
        if (dot(x, yz) < 0.0) {
            result = -result;
        }
        let lengthSquared = dot(result, result);
        if (lengthSquared > 0.0 && lengthSquared <= 3.4e38) {
            normal = result / sqrt(lengthSquared);
        } else {
            // A collapsed surface has no unique normal. Keep its authored direction.
            let a = abs(n);
            normal = normalize(n / max(a.x, max(a.y, a.z)));
        }
    }
    skinned[i] = Vertex(vec4<f32>(position, normal.x), vec4<f32>(normal.yz, vertex.normalYZColorRG.zw), vertex.colorBAUv);
}
