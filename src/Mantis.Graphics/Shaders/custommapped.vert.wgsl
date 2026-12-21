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
    @location(14) @interpolate(flat) member_2: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(2) member_3: vec3<f32>,
    @location(3) member_4: vec3<f32>,
    @location(7) @interpolate(flat) member_5: vec4<f32>,
    @location(15) @interpolate(flat) member_6: vec4<f32>,
    @location(4) member_7: vec3<f32>,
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
var<private> mapRegion: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> normal_1: vec3<f32>;
var<private> world: vec3<f32>;
var<private> surfaceNormal: vec3<f32>;
var<private> pointSource: vec4<f32>;
var<private> surfaceData: vec4<f32>;
var<private> instanceData_1: vec4<f32>;
var<private> shadowCoord: vec3<f32>;

fn main_1() {
    var p: vec3<f32>;
    var shaded: bool;
    var local: vec4<f32>;
    var orientation: f32;
    var n: vec3<f32>;
    var phi_190_: bool;

    let _e45 = model0_1;
    let _e46 = model1_1;
    let _e47 = model2_1;
    let _e48 = model3_1;
    let _e70 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e45.x, _e45.y, _e45.z, _e45.w), vec4<f32>(_e46.x, _e46.y, _e46.z, _e46.w), vec4<f32>(_e47.x, _e47.y, _e47.z, _e47.w), vec4<f32>(_e48.x, _e48.y, _e48.z, _e48.w)) * vec4<f32>(_e70.x, _e70.y, _e70.z, 1f)).xyz;
    let _e79 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e79) & 32i) != 0i);
    let _e83 = shaded;
    if _e83 {
        let _e84 = color_1;
        local = _e84;
    } else {
        let _e85 = color_1;
        let _e86 = tint_1;
        local = (_e85 * _e86);
    }
    let _e88 = local;
    albedo = _e88;
    let _e89 = uv_1;
    let _e90 = uv1_1;
    coord = vec4<f32>(_e89.x, _e89.y, _e90.x, _e90.y);
    let _e97 = unnamed.pbrRegion;
    mapRegion = _e97;
    let _e98 = model0_1;
    let _e99 = model1_1;
    let _e100 = model2_1;
    let _e101 = model3_1;
    let _e122 = mat4x4<f32>(vec4<f32>(_e98.x, _e98.y, _e98.z, _e98.w), vec4<f32>(_e99.x, _e99.y, _e99.z, _e99.w), vec4<f32>(_e100.x, _e100.y, _e100.z, _e100.w), vec4<f32>(_e101.x, _e101.y, _e101.z, _e101.w));
    orientation = determinant(mat3x3<f32>(_e122[0].xyz, _e122[1].xyz, _e122[2].xyz));
    let _e131 = orientation;
    if (_e131 < 0f) {
        let _e134 = mapRegion[3u];
        mapRegion[3u] = (_e134 + 8f);
    }
    let _e139 = unnamed.material[3u];
    let _e143 = unnamed.material[2u];
    let _e147 = mapRegion[3u];
    mapRegion[3u] = (_e147 + ((64f * _e139) + (1024f * _e143)));
    let _e151 = unnamed.viewProjection;
    let _e152 = p;
    unnamed_1.gl_Position = (_e151 * vec4<f32>(_e152.x, _e152.y, _e152.z, 1f));
    n = vec3<f32>(0f, 1f, 0f);
    let _e159 = orientation;
    let _e160 = (_e159 != 0f);
    phi_190_ = _e160;
    if _e160 {
        let _e161 = normal_1;
        let _e162 = normal_1;
        phi_190_ = (dot(_e161, _e162) > 0.0001f);
    }
    let _e166 = phi_190_;
    if _e166 {
        let _e167 = model0_1;
        let _e168 = model1_1;
        let _e169 = model2_1;
        let _e170 = model3_1;
        let _e191 = mat4x4<f32>(vec4<f32>(_e167.x, _e167.y, _e167.z, _e167.w), vec4<f32>(_e168.x, _e168.y, _e168.z, _e168.w), vec4<f32>(_e169.x, _e169.y, _e169.z, _e169.w), vec4<f32>(_e170.x, _e170.y, _e170.z, _e170.w));
        let _e201 = normal_1;
        n = normalize((transpose(_naga_inverse_3x3_f32(mat3x3<f32>(_e191[0].xyz, _e191[1].xyz, _e191[2].xyz))) * _e201));
    }
    let _e204 = p;
    world = _e204;
    let _e205 = n;
    surfaceNormal = _e205;
    let _e206 = tint_1;
    pointSource = _e206;
    let _e207 = instanceData_1;
    surfaceData = _e207;
    let _e208 = n;
    let _e210 = unnamed.sunExposure;
    if (dot(_e208, _e210.xyz) < 0f) {
        let _e214 = n;
        n = -(_e214);
    }
    let _e217 = unnamed.lightViewProjection;
    let _e218 = p;
    let _e219 = n;
    let _e221 = (_e218 + (_e219 * 0.022f));
    shadowCoord = (_e217 * vec4<f32>(_e221.x, _e221.y, _e221.z, 1f)).xyz;
    let _e228 = shadowCoord;
    let _e232 = ((_e228.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e232.x;
    shadowCoord[1u] = _e232.y;
    let _e238 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e238);
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>, @location(9) uv1_: vec2<f32>, @location(1) normal: vec3<f32>, @location(10) instanceData: vec4<f32>) -> VertexOutput {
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
    instanceData_1 = instanceData;
    main_1();
    let _e32 = albedo;
    let _e33 = coord;
    let _e34 = mapRegion;
    let _e35 = unnamed_1.gl_Position;
    let _e36 = world;
    let _e37 = surfaceNormal;
    let _e38 = pointSource;
    let _e39 = surfaceData;
    let _e40 = shadowCoord;
    return VertexOutput(_e32, _e33, _e34, _e35, _e36, _e37, _e38, _e39, _e40);
}

fn _naga_inverse_3x3_f32(m: mat3x3<f32>) -> mat3x3<f32> {
    var adj: mat3x3<f32>;

    adj[0][0] =   (m[1][1] * m[2][2] - m[2][1] * m[1][2]);
    adj[1][0] = - (m[1][0] * m[2][2] - m[2][0] * m[1][2]);
    adj[2][0] =   (m[1][0] * m[2][1] - m[2][0] * m[1][1]);
    adj[0][1] = - (m[0][1] * m[2][2] - m[2][1] * m[0][2]);
    adj[1][1] =   (m[0][0] * m[2][2] - m[2][0] * m[0][2]);
    adj[2][1] = - (m[0][0] * m[2][1] - m[2][0] * m[0][1]);
    adj[0][2] =   (m[0][1] * m[1][2] - m[1][1] * m[0][2]);
    adj[1][2] = - (m[0][0] * m[1][2] - m[1][0] * m[0][2]);
    adj[2][2] =   (m[0][0] * m[1][1] - m[1][0] * m[0][1]);

    let det: f32 = (m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
            - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0]));

    return adj * (1 / det);
}
