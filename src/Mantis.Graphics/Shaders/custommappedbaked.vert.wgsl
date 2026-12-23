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
    @location(14) @interpolate(flat) member_2: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(2) member_3: vec3<f32>,
    @location(3) member_4: vec3<f32>,
    @location(5) member_5: vec3<f32>,
    @location(7) @interpolate(flat) member_6: vec4<f32>,
    @location(15) @interpolate(flat) member_7: vec4<f32>,
    @location(4) member_8: vec3<f32>,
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
var<private> lightmapCoord: vec3<f32>;
var<private> lightmapCharts_1: vec2<f32>;
var<private> lightmapUV_1: vec3<f32>;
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
    var local_1: vec3<f32>;
    var phi_190_: bool;

    let _e51 = model0_1;
    let _e52 = model1_1;
    let _e53 = model2_1;
    let _e54 = model3_1;
    let _e76 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e51.x, _e51.y, _e51.z, _e51.w), vec4<f32>(_e52.x, _e52.y, _e52.z, _e52.w), vec4<f32>(_e53.x, _e53.y, _e53.z, _e53.w), vec4<f32>(_e54.x, _e54.y, _e54.z, _e54.w)) * vec4<f32>(_e76.x, _e76.y, _e76.z, 1f)).xyz;
    let _e85 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e85) & 32i) != 0i);
    let _e89 = shaded;
    if _e89 {
        let _e90 = color_1;
        local = _e90;
    } else {
        let _e91 = color_1;
        let _e92 = tint_1;
        local = (_e91 * _e92);
    }
    let _e94 = local;
    albedo = _e94;
    let _e95 = uv_1;
    let _e96 = uv1_1;
    coord = vec4<f32>(_e95.x, _e95.y, _e96.x, _e96.y);
    let _e103 = unnamed.pbrRegion;
    mapRegion = _e103;
    let _e104 = model0_1;
    let _e105 = model1_1;
    let _e106 = model2_1;
    let _e107 = model3_1;
    let _e128 = mat4x4<f32>(vec4<f32>(_e104.x, _e104.y, _e104.z, _e104.w), vec4<f32>(_e105.x, _e105.y, _e105.z, _e105.w), vec4<f32>(_e106.x, _e106.y, _e106.z, _e106.w), vec4<f32>(_e107.x, _e107.y, _e107.z, _e107.w));
    orientation = determinant(mat3x3<f32>(_e128[0].xyz, _e128[1].xyz, _e128[2].xyz));
    let _e137 = orientation;
    if (_e137 < 0f) {
        let _e140 = mapRegion[3u];
        mapRegion[3u] = (_e140 + 8f);
    }
    let _e145 = unnamed.material[3u];
    let _e149 = unnamed.material[2u];
    let _e153 = mapRegion[3u];
    mapRegion[3u] = (_e153 + ((64f * _e145) + (1024f * _e149)));
    let _e157 = unnamed.viewProjection;
    let _e158 = p;
    unnamed_1.gl_Position = (_e157 * vec4<f32>(_e158.x, _e158.y, _e158.z, 1f));
    n = vec3<f32>(0f, 1f, 0f);
    let _e165 = orientation;
    let _e166 = (_e165 != 0f);
    phi_190_ = _e166;
    if _e166 {
        let _e167 = normal_1;
        let _e168 = normal_1;
        phi_190_ = (dot(_e167, _e168) > 0.0001f);
    }
    let _e172 = phi_190_;
    if _e172 {
        let _e173 = model0_1;
        let _e174 = model1_1;
        let _e175 = model2_1;
        let _e176 = model3_1;
        let _e197 = mat4x4<f32>(vec4<f32>(_e173.x, _e173.y, _e173.z, _e173.w), vec4<f32>(_e174.x, _e174.y, _e174.z, _e174.w), vec4<f32>(_e175.x, _e175.y, _e175.z, _e175.w), vec4<f32>(_e176.x, _e176.y, _e176.z, _e176.w));
        let _e207 = normal_1;
        n = normalize((transpose(_naga_inverse_3x3_f32(mat3x3<f32>(_e197[0].xyz, _e197[1].xyz, _e197[2].xyz))) * _e207));
    }
    let _e210 = p;
    world = _e210;
    let _e211 = n;
    surfaceNormal = _e211;
    let _e213 = lightmapCharts_1[0u];
    if (_e213 < 0f) {
        local_1 = vec3<f32>(0f, 0f, -1f);
    } else {
        let _e215 = lightmapUV_1;
        let _e216 = _e215.xy;
        let _e218 = lightmapUV_1[2u];
        let _e220 = lightmapCharts_1[0u];
        local_1 = vec3<f32>(_e216.x, _e216.y, (_e218 + _e220));
    }
    let _e225 = local_1;
    lightmapCoord = _e225;
    let _e226 = tint_1;
    pointSource = _e226;
    let _e227 = instanceData_1;
    surfaceData = _e227;
    let _e228 = n;
    let _e230 = unnamed.sunExposure;
    if (dot(_e228, _e230.xyz) < 0f) {
        let _e234 = n;
        n = -(_e234);
    }
    let _e237 = unnamed.lightViewProjection;
    let _e238 = p;
    let _e239 = n;
    let _e241 = (_e238 + (_e239 * 0.022f));
    shadowCoord = (_e237 * vec4<f32>(_e241.x, _e241.y, _e241.z, 1f)).xyz;
    let _e248 = shadowCoord;
    let _e252 = ((_e248.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e252.x;
    shadowCoord[1u] = _e252.y;
    let _e258 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e258);
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>, @location(9) uv1_: vec2<f32>, @location(1) normal: vec3<f32>, @location(12) lightmapCharts: vec2<f32>, @location(11) lightmapUV: vec3<f32>, @location(10) instanceData: vec4<f32>) -> VertexOutput {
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
    lightmapCharts_1 = lightmapCharts;
    lightmapUV_1 = lightmapUV;
    instanceData_1 = instanceData;
    main_1();
    let _e37 = albedo;
    let _e38 = coord;
    let _e39 = mapRegion;
    let _e40 = unnamed_1.gl_Position;
    let _e41 = world;
    let _e42 = surfaceNormal;
    let _e43 = lightmapCoord;
    let _e44 = pointSource;
    let _e45 = surfaceData;
    let _e46 = shadowCoord;
    return VertexOutput(_e37, _e38, _e39, _e40, _e41, _e42, _e43, _e44, _e45, _e46);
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
