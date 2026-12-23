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

    let _e48 = model0_1;
    let _e49 = model1_1;
    let _e50 = model2_1;
    let _e51 = model3_1;
    let _e73 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e48.x, _e48.y, _e48.z, _e48.w), vec4<f32>(_e49.x, _e49.y, _e49.z, _e49.w), vec4<f32>(_e50.x, _e50.y, _e50.z, _e50.w), vec4<f32>(_e51.x, _e51.y, _e51.z, _e51.w)) * vec4<f32>(_e73.x, _e73.y, _e73.z, 1f)).xyz;
    let _e82 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e82) & 32i) != 0i);
    let _e86 = shaded;
    if _e86 {
        let _e87 = color_1;
        local = _e87;
    } else {
        let _e88 = color_1;
        let _e89 = tint_1;
        local = (_e88 * _e89);
    }
    let _e91 = local;
    albedo = _e91;
    let _e92 = uv_1;
    let _e93 = uv1_1;
    coord = vec4<f32>(_e92.x, _e92.y, _e93.x, _e93.y);
    let _e100 = unnamed.pbrRegion;
    mapRegion = _e100;
    let _e101 = model0_1;
    let _e102 = model1_1;
    let _e103 = model2_1;
    let _e104 = model3_1;
    let _e125 = mat4x4<f32>(vec4<f32>(_e101.x, _e101.y, _e101.z, _e101.w), vec4<f32>(_e102.x, _e102.y, _e102.z, _e102.w), vec4<f32>(_e103.x, _e103.y, _e103.z, _e103.w), vec4<f32>(_e104.x, _e104.y, _e104.z, _e104.w));
    orientation = determinant(mat3x3<f32>(_e125[0].xyz, _e125[1].xyz, _e125[2].xyz));
    let _e134 = orientation;
    if (_e134 < 0f) {
        let _e137 = mapRegion[3u];
        mapRegion[3u] = (_e137 + 8f);
    }
    let _e142 = unnamed.material[3u];
    let _e146 = unnamed.material[2u];
    let _e150 = mapRegion[3u];
    mapRegion[3u] = (_e150 + ((64f * _e142) + (1024f * _e146)));
    let _e154 = unnamed.viewProjection;
    let _e155 = p;
    unnamed_1.gl_Position = (_e154 * vec4<f32>(_e155.x, _e155.y, _e155.z, 1f));
    n = vec3<f32>(0f, 1f, 0f);
    let _e162 = orientation;
    let _e163 = (_e162 != 0f);
    phi_190_ = _e163;
    if _e163 {
        let _e164 = normal_1;
        let _e165 = normal_1;
        phi_190_ = (dot(_e164, _e165) > 0.0001f);
    }
    let _e169 = phi_190_;
    if _e169 {
        let _e170 = model0_1;
        let _e171 = model1_1;
        let _e172 = model2_1;
        let _e173 = model3_1;
        let _e194 = mat4x4<f32>(vec4<f32>(_e170.x, _e170.y, _e170.z, _e170.w), vec4<f32>(_e171.x, _e171.y, _e171.z, _e171.w), vec4<f32>(_e172.x, _e172.y, _e172.z, _e172.w), vec4<f32>(_e173.x, _e173.y, _e173.z, _e173.w));
        let _e204 = normal_1;
        n = normalize((transpose(_naga_inverse_3x3_f32(mat3x3<f32>(_e194[0].xyz, _e194[1].xyz, _e194[2].xyz))) * _e204));
    }
    let _e207 = p;
    world = _e207;
    let _e208 = n;
    surfaceNormal = _e208;
    lightmapCoord = vec3<f32>(0f, 0f, -1f);
    let _e209 = tint_1;
    pointSource = _e209;
    let _e210 = instanceData_1;
    surfaceData = _e210;
    let _e211 = n;
    let _e213 = unnamed.sunExposure;
    if (dot(_e211, _e213.xyz) < 0f) {
        let _e217 = n;
        n = -(_e217);
    }
    let _e220 = unnamed.lightViewProjection;
    let _e221 = p;
    let _e222 = n;
    let _e224 = (_e221 + (_e222 * 0.022f));
    shadowCoord = (_e220 * vec4<f32>(_e224.x, _e224.y, _e224.z, 1f)).xyz;
    let _e231 = shadowCoord;
    let _e235 = ((_e231.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e235.x;
    shadowCoord[1u] = _e235.y;
    let _e241 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e241);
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
    let _e33 = albedo;
    let _e34 = coord;
    let _e35 = mapRegion;
    let _e36 = unnamed_1.gl_Position;
    let _e37 = world;
    let _e38 = surfaceNormal;
    let _e39 = lightmapCoord;
    let _e40 = pointSource;
    let _e41 = surfaceData;
    let _e42 = shadowCoord;
    return VertexOutput(_e33, _e34, _e35, _e36, _e37, _e38, _e39, _e40, _e41, _e42);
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
