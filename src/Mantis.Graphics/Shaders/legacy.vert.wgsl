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
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(2) member: vec3<f32>,
    @location(3) member_1: vec3<f32>,
    @location(0) member_2: vec4<f32>,
    @location(1) member_3: vec2<f32>,
    @location(7) @interpolate(flat) member_4: vec4<f32>,
    @location(15) @interpolate(flat) member_5: vec4<f32>,
    @location(10) member_6: vec4<f32>,
    @location(5) @interpolate(flat) member_7: vec4<f32>,
    @location(6) @interpolate(flat) member_8: vec4<f32>,
    @location(8) @interpolate(flat) member_9: vec4<f32>,
    @location(11) @interpolate(flat) member_10: vec4<f32>,
    @location(14) @interpolate(flat) member_11: vec4<f32>,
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
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> normal_1: vec3<f32>;
var<private> world: vec3<f32>;
var<private> surfaceNormal: vec3<f32>;
var<private> albedo: vec4<f32>;
var<private> color_1: vec4<f32>;
var<private> coord: vec2<f32>;
var<private> uv_1: vec2<f32>;
var<private> pointSource: vec4<f32>;
var<private> tint_1: vec4<f32>;
var<private> surfaceData: vec4<f32>;
var<private> instanceData_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> camera: vec4<f32>;
var<private> sun: vec4<f32>;
var<private> fog: vec4<f32>;
var<private> baseFactor: vec4<f32>;
var<private> mapRegion: vec4<f32>;
var<private> surfaceMode: vec4<f32>;
var<private> emissionNormal: vec4<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> shadowCoord: vec3<f32>;

fn main_1() {
    var p: vec3<f32>;
    var wave: f32;
    var n: vec3<f32>;
    var m: mat3x3<f32>;
    var lengths: vec3<f32>;

    let _e68 = model0_1;
    let _e69 = model1_1;
    let _e70 = model2_1;
    let _e71 = model3_1;
    let _e93 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e68.x, _e68.y, _e68.z, _e68.w), vec4<f32>(_e69.x, _e69.y, _e69.z, _e69.w), vec4<f32>(_e70.x, _e70.y, _e70.z, _e70.w), vec4<f32>(_e71.x, _e71.y, _e71.z, _e71.w)) * vec4<f32>(_e93.x, _e93.y, _e93.z, 1f)).xyz;
    let _e102 = unnamed.material[0u];
    if (_e102 == 1f) {
        let _e106 = unnamed.eyeTime[3u];
        let _e108 = p;
        let _e113 = p[1u];
        wave = sin((((_e106 * 1.85f) + dot(_e108.xz, vec2<f32>(0.83f, 0.47f))) + (_e113 * 0.61f)));
        let _e117 = wave;
        let _e120 = p[1u];
        let _e125 = p;
        let _e127 = (_e125.xz + ((vec2<f32>(0.085f, 0.046f) * _e117) * clamp(((_e120 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e127.x;
        p[2u] = _e127.y;
    }
    let _e134 = unnamed.material[0u];
    if (_e134 == 12f) {
        let _e137 = unnamed.eyeTime;
        let _e139 = p;
        let _e140 = model0_1;
        let _e141 = model1_1;
        let _e142 = model2_1;
        let _e143 = model3_1;
        p = (_e137.xyz + (_e139 - mat4x4<f32>(vec4<f32>(_e140.x, _e140.y, _e140.z, _e140.w), vec4<f32>(_e141.x, _e141.y, _e141.z, _e141.w), vec4<f32>(_e142.x, _e142.y, _e142.z, _e142.w), vec4<f32>(_e143.x, _e143.y, _e143.z, _e143.w))[3].xyz));
    }
    let _e170 = unnamed.viewProjection;
    let _e171 = p;
    unnamed_1.gl_Position = (_e170 * vec4<f32>(_e171.x, _e171.y, _e171.z, 1f));
    let _e180 = unnamed.material[0u];
    if (_e180 == 7f) {
        let _e184 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e184;
    }
    let _e189 = unnamed.material[0u];
    if (_e189 == 12f) {
        let _e193 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e193;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e196 = normal_1;
    let _e197 = normal_1;
    if (dot(_e196, _e197) > 0.0001f) {
        let _e200 = model0_1;
        let _e201 = model1_1;
        let _e202 = model2_1;
        let _e203 = model3_1;
        let _e224 = mat4x4<f32>(vec4<f32>(_e200.x, _e200.y, _e200.z, _e200.w), vec4<f32>(_e201.x, _e201.y, _e201.z, _e201.w), vec4<f32>(_e202.x, _e202.y, _e202.z, _e202.w), vec4<f32>(_e203.x, _e203.y, _e203.z, _e203.w));
        m = mat3x3<f32>(_e224[0].xyz, _e224[1].xyz, _e224[2].xyz);
        let _e233 = m[0];
        let _e235 = m[0];
        let _e238 = m[1];
        let _e240 = m[1];
        let _e243 = m[2];
        let _e245 = m[2];
        lengths = vec3<f32>(dot(_e233, _e235), dot(_e238, _e240), dot(_e243, _e245));
        let _e248 = m;
        let _e249 = normal_1;
        let _e250 = lengths;
        n = normalize((_e248 * (_e249 / max(_e250, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e255 = p;
    world = _e255;
    let _e256 = n;
    surfaceNormal = _e256;
    let _e257 = color_1;
    albedo = _e257;
    let _e258 = uv_1;
    coord = _e258;
    let _e259 = tint_1;
    pointSource = _e259;
    let _e260 = instanceData_1;
    surfaceData = _e260;
    let _e262 = unnamed_1.gl_Position;
    let _e263 = _e262.xyw;
    let _e266 = unnamed.pbrTransmission[3u];
    screenPosition = vec4<f32>(_e263.x, _e263.y, _e263.z, _e266);
    let _e272 = unnamed.eyeTime;
    camera = _e272;
    let _e274 = unnamed.sunExposure;
    sun = _e274;
    let _e276 = unnamed.haze;
    fog = _e276;
    let _e278 = unnamed.pbrBase;
    baseFactor = _e278;
    let _e280 = unnamed.pbrRegion;
    mapRegion = _e280;
    let _e282 = unnamed.material;
    surfaceMode = _e282;
    let _e284 = unnamed.pbrEmissionNormal;
    emissionNormal = _e284;
    let _e286 = unnamed.pbrFactors;
    metalRoughOcclusion = _e286;
    let _e288 = unnamed.lightViewProjection;
    let _e289 = p;
    let _e290 = n;
    let _e292 = (_e289 + (_e290 * 0.022f));
    shadowCoord = (_e288 * vec4<f32>(_e292.x, _e292.y, _e292.z, 1f)).xyz;
    let _e299 = shadowCoord;
    let _e303 = ((_e299.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e303.x;
    shadowCoord[1u] = _e303.y;
    let _e309 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e309);
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(3) uv: vec2<f32>, @location(8) tint: vec4<f32>, @location(10) instanceData: vec4<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    color_1 = color;
    uv_1 = uv;
    tint_1 = tint;
    instanceData_1 = instanceData;
    main_1();
    let _e38 = unnamed_1.gl_Position;
    let _e39 = world;
    let _e40 = surfaceNormal;
    let _e41 = albedo;
    let _e42 = coord;
    let _e43 = pointSource;
    let _e44 = surfaceData;
    let _e45 = screenPosition;
    let _e46 = camera;
    let _e47 = sun;
    let _e48 = fog;
    let _e49 = baseFactor;
    let _e50 = mapRegion;
    let _e51 = surfaceMode;
    let _e52 = emissionNormal;
    let _e53 = metalRoughOcclusion;
    let _e54 = shadowCoord;
    return VertexOutput(_e38, _e39, _e40, _e41, _e42, _e43, _e44, _e45, _e46, _e47, _e48, _e49, _e50, _e51, _e52, _e53, _e54);
}
