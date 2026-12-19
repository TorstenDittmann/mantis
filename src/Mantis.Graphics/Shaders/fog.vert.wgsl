struct gl_PerVertex {
    @builtin(position) gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

var<private> gl_VertexIndex_1: i32;
var<private> unnamed: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());

fn main_1() {
    var p: vec2<f32>;

    let _e10 = gl_VertexIndex_1;
    let _e13 = gl_VertexIndex_1;
    p = vec2<f32>(f32((_e10 & 2i)), f32(((_e13 << u32(1i)) & 2i)));
    let _e19 = p;
    let _e22 = ((_e19 * 2f) - vec2(1f));
    unnamed.gl_Position = vec4<f32>(_e22.x, _e22.y, 0f, 1f);
    return;
}

@vertex
fn main(@builtin(vertex_index) gl_VertexIndex: u32) -> @builtin(position) vec4<f32> {
    gl_VertexIndex_1 = i32(gl_VertexIndex);
    main_1();
    let _e5 = unnamed.gl_Position;
    return _e5;
}
