struct gl_PerVertex {
    @builtin(position) gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct Post {
    tint: vec4<f32>,
    lens: vec4<f32>,
    glow: vec4<f32>,
    grade: array<vec4<f32>, 4>,
}

struct VertexOutput {
    @location(1) member: vec2<f32>,
    @builtin(position) gl_Position: vec4<f32>,
    @location(0) @interpolate(flat) member_1: vec4<f32>,
    @location(2) @interpolate(flat) member_2: vec4<f32>,
    @location(3) @interpolate(flat) member_3: vec4<f32>,
    @location(4) @interpolate(flat) member_4: vec4<f32>,
    @location(5) @interpolate(flat) member_5: vec4<f32>,
    @location(6) @interpolate(flat) member_6: vec4<f32>,
    @location(7) @interpolate(flat) member_7: vec4<f32>,
}

var<private> texCoord: vec2<f32>;
var<private> gl_VertexIndex_1: i32;
var<private> unnamed: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> colorScale: vec4<f32>;
@group(1) @binding(0)
var<uniform> unnamed_1: Post;
var<private> lensParameters: vec4<f32>;
var<private> glowParameters: vec4<f32>;
var<private> grade0_: vec4<f32>;
var<private> grade1_: vec4<f32>;
var<private> grade2_: vec4<f32>;
var<private> grade3_: vec4<f32>;

fn main_1() {
    let _e24 = gl_VertexIndex_1;
    let _e27 = gl_VertexIndex_1;
    texCoord = vec2<f32>(f32((_e24 & 2i)), f32(((_e27 << u32(1i)) & 2i)));
    let _e33 = texCoord;
    let _e35 = ((_e33 * vec2<f32>(2f, -2f)) + vec2<f32>(-1f, 1f));
    unnamed.gl_Position = vec4<f32>(_e35.x, _e35.y, 0f, 1f);
    let _e41 = unnamed_1.tint;
    colorScale = _e41;
    let _e43 = unnamed_1.lens;
    lensParameters = _e43;
    let _e45 = unnamed_1.glow;
    glowParameters = _e45;
    let _e48 = unnamed_1.grade[0i];
    grade0_ = _e48;
    let _e51 = unnamed_1.grade[1i];
    grade1_ = _e51;
    let _e54 = unnamed_1.grade[2i];
    grade2_ = _e54;
    let _e57 = unnamed_1.grade[3i];
    grade3_ = _e57;
    return;
}

@vertex
fn main(@builtin(vertex_index) gl_VertexIndex: u32) -> VertexOutput {
    gl_VertexIndex_1 = i32(gl_VertexIndex);
    main_1();
    let _e13 = texCoord;
    let _e14 = unnamed.gl_Position;
    let _e15 = colorScale;
    let _e16 = lensParameters;
    let _e17 = glowParameters;
    let _e18 = grade0_;
    let _e19 = grade1_;
    let _e20 = grade2_;
    let _e21 = grade3_;
    return VertexOutput(_e13, _e14, _e15, _e16, _e17, _e18, _e19, _e20, _e21);
}
