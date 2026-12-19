// Linear blend skinning of one rig part for one pose. Hand-written WGSL with no GLSL source.
// It matches SkinPart.Deform in Mantis.Rendering, the CPU reference, step for step.
// Vertices are Mantis.Rendering.Vertex: position, normal, color and UV as 12 packed floats.
// Weights are SkinWeights: four palette indices, then four weights, as 8 words.
// The palette holds four rows per joint in System.Numerics order, so a point is p.x * r0 + p.y * r1 + p.z * r2 + r3.

@group(0) @binding(0) var<storage, read> bind: array<f32>;
@group(0) @binding(1) var<storage, read> weights: array<u32>;
@group(0) @binding(2) var<storage, read> palette: array<vec4<f32>>;
@group(0) @binding(3) var<storage, read_write> skinned: array<f32>;

fn row(joint: u32, index: u32) -> vec4<f32> {
    return palette[joint * 4u + index];
}

@compute @workgroup_size(64)
fn main(@builtin(global_invocation_id) id: vec3<u32>) {
    let i = id.x + id.y * 4194240u; // 65535 groups of 64 per row.
    if (i >= arrayLength(&skinned) / 12u) {
        return;
    }
    let v = i * 12u;
    let w = i * 8u;
    let amount = vec4<f32>(bitcast<f32>(weights[w + 4u]), bitcast<f32>(weights[w + 5u]),
        bitcast<f32>(weights[w + 6u]), bitcast<f32>(weights[w + 7u]));
    let first = weights[w];
    var r0 = row(first, 0u) * amount.x;
    var r1 = row(first, 1u) * amount.x;
    var r2 = row(first, 2u) * amount.x;
    var r3 = row(first, 3u) * amount.x;
    for (var k = 1u; k < 4u; k++) {
        let s = amount[k];
        if (s != 0.0) {
            let j = weights[w + k];
            r0 += row(j, 0u) * s;
            r1 += row(j, 1u) * s;
            r2 += row(j, 2u) * s;
            r3 += row(j, 3u) * s;
        }
    }
    let p = vec3<f32>(bind[v], bind[v + 1u], bind[v + 2u]);
    let position = p.x * r0.xyz + p.y * r1.xyz + p.z * r2.xyz + r3.xyz;
    let n = vec3<f32>(bind[v + 3u], bind[v + 4u], bind[v + 5u]);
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
    skinned[v] = position.x;
    skinned[v + 1u] = position.y;
    skinned[v + 2u] = position.z;
    skinned[v + 3u] = normal.x;
    skinned[v + 4u] = normal.y;
    skinned[v + 5u] = normal.z;
    for (var c = 6u; c < 12u; c++) {
        skinned[v + c] = bind[v + c];
    }
}
