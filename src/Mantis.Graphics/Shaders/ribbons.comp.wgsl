// Ribbons of hair around the guides of one pose. Hand-written WGSL with no GLSL source.
// It matches HairRibbons.Deform in Mantis.Rendering, the CPU reference, step for step.
// The bindings are those of skin.comp.wgsl. This kernel leaves the two for shapes out.

// Three aligned loads and stores per vertex. vec3 members would insert padding in the host layout.
struct Vertex {
    positionNormalX: vec4<f32>,
    normalYZColorRG: vec4<f32>,
    colorBAUv: vec4<f32>,
}
// The vertex's own point of the guide, the ones before and after it, and the reach and phase of the second wave.
struct Follow {
    points: vec4<u32>,
    wave: vec4<f32>,
}
// Offset as position, side as normal, and the reach and phase of the first wave as color.
@group(0) @binding(0) var<storage, read> bind: array<Vertex>;
@group(0) @binding(1) var<storage, read> follow: array<Follow>;
// Four rows of the placement, one with both angles and whether the color holds the direction, three empty ones, then the points.
@group(0) @binding(2) var<storage, read> palette: array<vec4<f32>>;
@group(0) @binding(5) var<storage, read_write> built: array<Vertex>;

fn placed(v: vec3<f32>) -> vec3<f32> {
    return v.x * palette[0].xyz + v.y * palette[1].xyz + v.z * palette[2].xyz;
}

@compute @workgroup_size(64)
fn main(@builtin(global_invocation_id) id: vec3<u32>) {
    let i = id.x + id.y * 4194240u; // 65535 groups of 64 per row.
    if (i >= arrayLength(&built)) {
        return;
    }
    let vertex = bind[i];
    let f = follow[i];
    let angles = palette[4];
    let side = vec3<f32>(vertex.positionNormalX.w, vertex.normalYZColorRG.xy);
    let first = vec4<f32>(vertex.normalYZColorRG.zw, vertex.colorBAUv.xy);
    let position = palette[8u + f.points.x].xyz + vertex.positionNormalX.xyz
        + first.xyz * sin(first.w + angles.x) + f.wave.xyz * sin(f.wave.w + angles.y);
    // The small terms give hair without a length or a side a direction too.
    let along = normalize(palette[8u + f.points.z].xyz - palette[8u + f.points.y].xyz + vec3<f32>(0.0, 1e-5, 0.0));
    let normal = normalize(placed(normalize(cross(side, along) + vec3<f32>(0.0, 1e-7, 0.0))));
    let way = select(vec3<f32>(1.0), normalize(placed(along)), angles.z != 0.0);
    built[i] = Vertex(vec4<f32>(placed(position) + palette[3].xyz, normal.x), vec4<f32>(normal.yz, way.xy),
        vec4<f32>(way.z, 1.0, vertex.colorBAUv.zw));
}
