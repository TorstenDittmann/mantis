struct Camera {
    viewProjection: mat4x4<f32>,
    lightViewProjection: mat4x4<f32>,
    eyeTime: vec4<f32>,
    sunExposure: vec4<f32>,
    flash: vec4<f32>,
    haze: vec4<f32>,
    material: vec4<f32>,
    pbrBase: vec4<f32>,
    pbrEmissionNormal: vec4<f32>,
    pbrFactors: vec4<f32>,
    pbrRegion: vec4<f32>,
    pbrTransmission: vec4<f32>,
    pixelToNdc: vec4<f32>,
    pbrThin: vec4<f32>,
    pbrScatter: vec4<f32>,
    pbrFiber: vec4<f32>,
}

struct gl_PerVertex {
    @builtin(position) @invariant gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct VertexOutput {
    @location(0) member: vec4<f32>,
    @location(1) member_1: vec4<f32>,
    @location(11) @interpolate(flat) member_2: vec4<f32>,
    @location(14) @interpolate(flat) member_3: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
}

var<private> model0_1: vec4<f32>;
var<private> model1_1: vec4<f32>;
var<private> model2_1: vec4<f32>;
var<private> model3_1: vec4<f32>;
var<private> position_1: vec3<f32>;
@group(1) @binding(0)
var<uniform> unnamed: Camera;
var<private> albedo: vec4<f32>;
var<private> color_1: vec4<f32>;
var<private> tint_1: vec4<f32>;
var<private> coord: vec4<f32>;
var<private> uv_1: vec2<f32>;
var<private> uv1_1: vec2<f32>;
var<private> baseFactor: vec4<f32>;
var<private> mapRegion: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> normal_1: vec3<f32>;

fn main_1() {
    var p: vec3<f32>;
    var shaded: bool;
    var local: vec4<f32>;
    var orientation: f32;

    let _e34 = model0_1;
    let _e35 = model1_1;
    let _e36 = model2_1;
    let _e37 = model3_1;
    let _e59 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e34.x, _e34.y, _e34.z, _e34.w), vec4<f32>(_e35.x, _e35.y, _e35.z, _e35.w), vec4<f32>(_e36.x, _e36.y, _e36.z, _e36.w), vec4<f32>(_e37.x, _e37.y, _e37.z, _e37.w)) * vec4<f32>(_e59.x, _e59.y, _e59.z, 1f)).xyz;
    let _e68 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e68) & 32i) != 0i);
    let _e72 = shaded;
    if _e72 {
        let _e73 = color_1;
        local = _e73;
    } else {
        let _e74 = color_1;
        let _e75 = tint_1;
        local = (_e74 * _e75);
    }
    let _e77 = local;
    albedo = _e77;
    let _e78 = uv_1;
    let _e79 = uv1_1;
    coord = vec4<f32>(_e78.x, _e78.y, _e79.x, _e79.y);
    let _e86 = unnamed.pbrBase;
    baseFactor = _e86;
    let _e88 = unnamed.pbrRegion;
    mapRegion = _e88;
    let _e89 = model0_1;
    let _e90 = model1_1;
    let _e91 = model2_1;
    let _e92 = model3_1;
    let _e113 = mat4x4<f32>(vec4<f32>(_e89.x, _e89.y, _e89.z, _e89.w), vec4<f32>(_e90.x, _e90.y, _e90.z, _e90.w), vec4<f32>(_e91.x, _e91.y, _e91.z, _e91.w), vec4<f32>(_e92.x, _e92.y, _e92.z, _e92.w));
    orientation = determinant(mat3x3<f32>(_e113[0].xyz, _e113[1].xyz, _e113[2].xyz));
    let _e122 = orientation;
    if (_e122 < 0f) {
        let _e125 = mapRegion[3u];
        mapRegion[3u] = (_e125 + 8f);
    }
    let _e130 = unnamed.material[3u];
    let _e134 = unnamed.material[2u];
    let _e138 = mapRegion[3u];
    mapRegion[3u] = (_e138 + ((64f * _e130) + (1024f * _e134)));
    let _e142 = unnamed.lightViewProjection;
    let _e143 = p;
    unnamed_1.gl_Position = (_e142 * vec4<f32>(_e143.x, _e143.y, _e143.z, 1f));
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>, @location(9) uv1_: vec2<f32>, @location(1) normal: vec3<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    color_1 = color;
    tint_1 = tint;
    uv_1 = uv;
    uv1_1 = uv1_;
    normal_1 = normal;
    main_1();
    let _e26 = albedo;
    let _e27 = coord;
    let _e28 = baseFactor;
    let _e29 = mapRegion;
    let _e30 = unnamed_1.gl_Position;
    return VertexOutput(_e26, _e27, _e28, _e29, _e30);
}
