// Debug shapes over the finished picture. Each instance is one line, dot, letter or label plate on a quad of its own.
// Hand-written WGSL. Mantis.Rendering.DebugDraw fills the fields:
//   a: the first end of a line in the world and its width in pixels. A dot has both ends in one place.
//      A letter or plate has its anchor here, with -2 or -1 instead of a width.
//   b: the other end. For letters and plates, the offset of the left top corner from the anchor in pixels and the
//      pixels per dot of the font. w is the opacity of parts behind the world.
//   color: straight alpha
//   extra: the size of a letter or plate in pixels, then the five columns of the letter, seven bits each
struct Camera {
    viewProjection: mat4x4<f32>,
    viewport: vec4<f32>,
}

struct VertexOutput {
    @builtin(position) position: vec4<f32>,
    @location(0) @interpolate(flat) color: vec4<f32>,
    // Ends of the line in pixels.
    @location(1) @interpolate(flat) ends: vec4<f32>,
    // Half the width, or the kind of a label, then the opacity behind the world and the size of the picture.
    @location(2) @interpolate(flat) shape: vec4<f32>,
    @location(3) @interpolate(flat) extra: vec4<f32>,
    // Not the position's own z, whose precision differs between backends.
    @location(4) @interpolate(linear) depth: f32,
}

@group(1) @binding(0)
var<uniform> camera: Camera;

// Signed distances inside the near plane and a little outside each side of the picture.
fn inside(p: vec4<f32>, plane: i32) -> f32 {
    let wide = 1.25 * p.w;
    switch plane {
        case 0: { return p.w - p.z; }
        case 1: { return wide - p.x; }
        case 2: { return wide + p.x; }
        case 3: { return wide - p.y; }
        default: { return wide + p.y; }
    }
}

fn pixels(p: vec4<f32>) -> vec2<f32> {
    return (p.xy / p.w * vec2<f32>(0.5, -0.5) + 0.5) * camera.viewport.xy;
}

@vertex
fn main(@builtin(vertex_index) index: u32, @location(0) a: vec4<f32>, @location(1) b: vec4<f32>,
        @location(2) color: vec4<f32>, @location(3) extra: vec4<f32>) -> VertexOutput {
    let corner = vec2<f32>(f32(index == 1u || index == 2u || index == 4u), f32(index == 2u || index >= 4u));
    var out: VertexOutput;
    out.position = vec4<f32>(2.0, 2.0, 2.0, 1.0);
    out.color = color;
    out.extra = extra;
    var head = camera.viewProjection * vec4<f32>(a.xyz, 1.0);
    if (a.w < 0.0) {
        if (head.z > head.w || head.w <= 0.0) { return out; }
        let left = floor(pixels(head) + 0.5) + b.xy;
        let at = left + corner * extra.xy;
        out.shape = vec4<f32>(a.w, b.w, camera.viewport.xy);
        out.ends = vec4<f32>(left, b.z, 0.0);
        out.depth = head.z / head.w;
        out.position = vec4<f32>(at / camera.viewport.xy * vec2<f32>(2.0, -2.0) + vec2<f32>(-1.0, 1.0), 0.0, 1.0);
        return out;
    }
    var tail = camera.viewProjection * vec4<f32>(b.xyz, 1.0);
    // Cut off what lies behind the eye, which has no place in the picture, and what lies far beside it.
    for (var plane = 0; plane < 5; plane++) {
        let d0 = inside(head, plane);
        let d1 = inside(tail, plane);
        if (d0 < 0.0 && d1 < 0.0) { return out; }
        if (d0 < 0.0) { head = mix(head, tail, d0 / (d0 - d1)); }
        else if (d1 < 0.0) { tail = mix(tail, head, d1 / (d1 - d0)); }
    }
    if (head.w <= 0.0 || tail.w <= 0.0) { return out; }
    let p0 = pixels(head);
    let p1 = pixels(tail);
    let span = length(p1 - p0);
    let along = select(vec2<f32>(1.0, 0.0), (p1 - p0) / max(span, 1e-6), span > 1e-4);
    let half = 0.5 * a.w;
    // One pixel more for the soft edge.
    let reach = half + 1.0;
    let end = corner.x * 2.0 - 1.0;
    let at = mix(p0, p1, corner.x) + along * end * reach + vec2<f32>(-along.y, along.x) * (corner.y * 2.0 - 1.0) * reach;
    let z0 = head.z / head.w;
    let z1 = tail.z / tail.w;
    out.shape = vec4<f32>(half, b.w, camera.viewport.xy);
    out.ends = vec4<f32>(p0, p1);
    // Keep the slope past both ends, so the caps lie on the line as well.
    out.depth = select(z0, mix(z0, z1, corner.x) + (z1 - z0) / max(span, 1.0) * end * reach, span > 1e-4);
    out.position = vec4<f32>(at / camera.viewport.xy * vec2<f32>(2.0, -2.0) + vec2<f32>(-1.0, 1.0), 0.0, 1.0);
    return out;
}
