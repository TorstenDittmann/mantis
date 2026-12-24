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
    @location(2) member_4: vec3<f32>,
    @location(3) member_5: vec3<f32>,
    @location(7) @interpolate(flat) member_6: vec4<f32>,
    @location(15) @interpolate(flat) member_7: vec4<f32>,
    @location(10) member_8: vec4<f32>,
    @location(5) @interpolate(flat) member_9: vec4<f32>,
    @location(6) @interpolate(flat) member_10: vec4<f32>,
    @location(8) @interpolate(flat) member_11: vec4<f32>,
    @location(9) @interpolate(flat) member_12: vec4<f32>,
    @location(12) @interpolate(flat) member_13: vec4<f32>,
    @location(13) @interpolate(flat) member_14: vec4<f32>,
    @location(4) member_15: vec3<f32>,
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
var<private> world: vec3<f32>;
var<private> surfaceNormal: vec3<f32>;
var<private> pointSource: vec4<f32>;
var<private> surfaceData: vec4<f32>;
var<private> instanceData_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> camera: vec4<f32>;
var<private> sun: vec4<f32>;
var<private> fog: vec4<f32>;
var<private> surfaceMode: vec4<f32>;
var<private> emissionNormal: vec4<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> shadowCoord: vec3<f32>;

fn main_1() {
    var p: vec3<f32>;
    var shaded: bool;
    var local: vec4<f32>;
    var orientation: f32;
    var n: vec3<f32>;
    var phi_194_: bool;

    let _e59 = model0_1;
    let _e60 = model1_1;
    let _e61 = model2_1;
    let _e62 = model3_1;
    let _e84 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e59.x, _e59.y, _e59.z, _e59.w), vec4<f32>(_e60.x, _e60.y, _e60.z, _e60.w), vec4<f32>(_e61.x, _e61.y, _e61.z, _e61.w), vec4<f32>(_e62.x, _e62.y, _e62.z, _e62.w)) * vec4<f32>(_e84.x, _e84.y, _e84.z, 1f)).xyz;
    let _e93 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e93) & 32i) != 0i);
    let _e97 = shaded;
    if _e97 {
        let _e98 = color_1;
        local = _e98;
    } else {
        let _e99 = color_1;
        let _e100 = tint_1;
        local = (_e99 * _e100);
    }
    let _e102 = local;
    albedo = _e102;
    let _e103 = uv_1;
    let _e104 = uv1_1;
    coord = vec4<f32>(_e103.x, _e103.y, _e104.x, _e104.y);
    let _e111 = unnamed.pbrBase;
    baseFactor = _e111;
    let _e113 = unnamed.pbrRegion;
    mapRegion = _e113;
    let _e114 = model0_1;
    let _e115 = model1_1;
    let _e116 = model2_1;
    let _e117 = model3_1;
    let _e138 = mat4x4<f32>(vec4<f32>(_e114.x, _e114.y, _e114.z, _e114.w), vec4<f32>(_e115.x, _e115.y, _e115.z, _e115.w), vec4<f32>(_e116.x, _e116.y, _e116.z, _e116.w), vec4<f32>(_e117.x, _e117.y, _e117.z, _e117.w));
    orientation = determinant(mat3x3<f32>(_e138[0].xyz, _e138[1].xyz, _e138[2].xyz));
    let _e147 = orientation;
    if (_e147 < 0f) {
        let _e150 = mapRegion[3u];
        mapRegion[3u] = (_e150 + 8f);
    }
    let _e155 = unnamed.material[3u];
    let _e159 = unnamed.material[2u];
    let _e163 = mapRegion[3u];
    mapRegion[3u] = (_e163 + ((64f * _e155) + (1024f * _e159)));
    let _e167 = unnamed.viewProjection;
    let _e168 = p;
    unnamed_1.gl_Position = (_e167 * vec4<f32>(_e168.x, _e168.y, _e168.z, 1f));
    n = vec3<f32>(0f, 1f, 0f);
    let _e175 = orientation;
    let _e176 = (_e175 != 0f);
    phi_194_ = _e176;
    if _e176 {
        let _e177 = normal_1;
        let _e178 = normal_1;
        phi_194_ = (dot(_e177, _e178) > 0.0001f);
    }
    let _e182 = phi_194_;
    if _e182 {
        let _e183 = model0_1;
        let _e184 = model1_1;
        let _e185 = model2_1;
        let _e186 = model3_1;
        let _e207 = mat4x4<f32>(vec4<f32>(_e183.x, _e183.y, _e183.z, _e183.w), vec4<f32>(_e184.x, _e184.y, _e184.z, _e184.w), vec4<f32>(_e185.x, _e185.y, _e185.z, _e185.w), vec4<f32>(_e186.x, _e186.y, _e186.z, _e186.w));
        let _e217 = normal_1;
        n = normalize((transpose(_naga_inverse_3x3_f32(mat3x3<f32>(_e207[0].xyz, _e207[1].xyz, _e207[2].xyz))) * _e217));
    }
    let _e220 = p;
    world = _e220;
    let _e221 = n;
    surfaceNormal = _e221;
    let _e222 = tint_1;
    pointSource = _e222;
    let _e223 = instanceData_1;
    surfaceData = _e223;
    let _e225 = unnamed_1.gl_Position;
    let _e226 = _e225.xyw;
    let _e229 = unnamed.pbrTransmission[3u];
    screenPosition = vec4<f32>(_e226.x, _e226.y, _e226.z, _e229);
    let _e235 = unnamed.eyeTime;
    camera = _e235;
    let _e237 = unnamed.sunExposure;
    sun = _e237;
    let _e239 = unnamed.haze;
    fog = _e239;
    let _e241 = unnamed.material;
    let _e242 = _e241.xy;
    let _e244 = unnamed.pbrTransmission;
    let _e245 = _e244.yz;
    surfaceMode = vec4<f32>(_e242.x, _e242.y, _e245.x, _e245.y);
    let _e252 = unnamed.pbrEmissionNormal;
    emissionNormal = _e252;
    let _e254 = unnamed.pbrFactors;
    metalRoughOcclusion = _e254;
    let _e257 = unnamed.pbrTransmission[0u];
    metalRoughOcclusion[3u] = _e257;
    let _e259 = n;
    let _e261 = unnamed.sunExposure;
    if (dot(_e259, _e261.xyz) < 0f) {
        let _e265 = n;
        n = -(_e265);
    }
    let _e268 = unnamed.lightViewProjection;
    let _e269 = p;
    let _e270 = n;
    let _e272 = (_e269 + (_e270 * 0.022f));
    shadowCoord = (_e268 * vec4<f32>(_e272.x, _e272.y, _e272.z, 1f)).xyz;
    let _e279 = shadowCoord;
    let _e283 = ((_e279.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e283.x;
    shadowCoord[1u] = _e283.y;
    let _e289 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e289);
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
    let _e40 = albedo;
    let _e41 = coord;
    let _e42 = baseFactor;
    let _e43 = mapRegion;
    let _e44 = unnamed_1.gl_Position;
    let _e45 = world;
    let _e46 = surfaceNormal;
    let _e47 = pointSource;
    let _e48 = surfaceData;
    let _e49 = screenPosition;
    let _e50 = camera;
    let _e51 = sun;
    let _e52 = fog;
    let _e53 = surfaceMode;
    let _e54 = emissionNormal;
    let _e55 = metalRoughOcclusion;
    let _e56 = shadowCoord;
    return VertexOutput(_e40, _e41, _e42, _e43, _e44, _e45, _e46, _e47, _e48, _e49, _e50, _e51, _e52, _e53, _e54, _e55, _e56);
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
