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
    @location(9) @interpolate(flat) member_4: vec4<f32>,
    @location(5) @interpolate(flat) member_5: vec4<f32>,
    @location(6) @interpolate(flat) member_6: vec4<f32>,
    @location(7) @interpolate(flat) member_7: vec4<f32>,
    @location(8) @interpolate(flat) member_8: vec4<f32>,
    @location(10) member_9: vec4<f32>,
    @location(11) @interpolate(flat) member_10: vec4<f32>,
    @location(12) @interpolate(flat) member_11: vec4<f32>,
    @location(13) @interpolate(flat) member_12: vec4<f32>,
    @location(14) @interpolate(flat) member_13: vec4<f32>,
    @location(4) member_14: vec3<f32>,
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
var<private> tint_1: vec4<f32>;
var<private> coord: vec2<f32>;
var<private> uv_1: vec2<f32>;
var<private> surfaceMode: vec4<f32>;
var<private> camera: vec4<f32>;
var<private> sun: vec4<f32>;
var<private> pointSource: vec4<f32>;
var<private> fog: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> baseFactor: vec4<f32>;
var<private> emissionNormal: vec4<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> mapRegion: vec4<f32>;
var<private> shadowCoord: vec3<f32>;

fn main_1() {
    var p: vec3<f32>;
    var wave: f32;
    var n: vec3<f32>;
    var m: mat3x3<f32>;
    var lengths: vec3<f32>;

    let _e66 = model0_1;
    let _e67 = model1_1;
    let _e68 = model2_1;
    let _e69 = model3_1;
    let _e91 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e66.x, _e66.y, _e66.z, _e66.w), vec4<f32>(_e67.x, _e67.y, _e67.z, _e67.w), vec4<f32>(_e68.x, _e68.y, _e68.z, _e68.w), vec4<f32>(_e69.x, _e69.y, _e69.z, _e69.w)) * vec4<f32>(_e91.x, _e91.y, _e91.z, 1f)).xyz;
    let _e100 = unnamed.material[0u];
    if (_e100 == 1f) {
        let _e104 = unnamed.eyeTime[3u];
        let _e106 = p;
        let _e111 = p[1u];
        wave = sin((((_e104 * 1.85f) + dot(_e106.xz, vec2<f32>(0.83f, 0.47f))) + (_e111 * 0.61f)));
        let _e115 = wave;
        let _e118 = p[1u];
        let _e123 = p;
        let _e125 = (_e123.xz + ((vec2<f32>(0.085f, 0.046f) * _e115) * clamp(((_e118 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e125.x;
        p[2u] = _e125.y;
    }
    let _e131 = unnamed.viewProjection;
    let _e132 = p;
    unnamed_1.gl_Position = (_e131 * vec4<f32>(_e132.x, _e132.y, _e132.z, 1f));
    let _e141 = unnamed.material[0u];
    if (_e141 == 7f) {
        let _e145 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e145;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e148 = normal_1;
    let _e149 = normal_1;
    if (dot(_e148, _e149) > 0.0001f) {
        let _e152 = model0_1;
        let _e153 = model1_1;
        let _e154 = model2_1;
        let _e155 = model3_1;
        let _e176 = mat4x4<f32>(vec4<f32>(_e152.x, _e152.y, _e152.z, _e152.w), vec4<f32>(_e153.x, _e153.y, _e153.z, _e153.w), vec4<f32>(_e154.x, _e154.y, _e154.z, _e154.w), vec4<f32>(_e155.x, _e155.y, _e155.z, _e155.w));
        m = mat3x3<f32>(_e176[0].xyz, _e176[1].xyz, _e176[2].xyz);
        let _e185 = m[0];
        let _e187 = m[0];
        let _e190 = m[1];
        let _e192 = m[1];
        let _e195 = m[2];
        let _e197 = m[2];
        lengths = vec3<f32>(dot(_e185, _e187), dot(_e190, _e192), dot(_e195, _e197));
        let _e200 = m;
        let _e201 = normal_1;
        let _e202 = lengths;
        n = normalize((_e200 * (_e201 / max(_e202, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e207 = p;
    world = _e207;
    let _e208 = n;
    surfaceNormal = _e208;
    let _e209 = color_1;
    let _e210 = tint_1;
    albedo = (_e209 * _e210);
    let _e212 = uv_1;
    coord = _e212;
    let _e214 = unnamed.material;
    surfaceMode = _e214;
    let _e216 = unnamed.eyeTime;
    camera = _e216;
    let _e218 = unnamed.sunExposure;
    sun = _e218;
    let _e220 = unnamed.flash;
    pointSource = _e220;
    let _e222 = unnamed.haze;
    fog = _e222;
    let _e224 = unnamed_1.gl_Position;
    let _e225 = _e224.xyw;
    let _e228 = unnamed.pbrTransmission[3u];
    screenPosition = vec4<f32>(_e225.x, _e225.y, _e225.z, _e228);
    let _e234 = unnamed.pbrBase;
    baseFactor = _e234;
    let _e236 = unnamed.pbrEmissionNormal;
    emissionNormal = _e236;
    let _e238 = unnamed.pbrFactors;
    metalRoughOcclusion = _e238;
    let _e240 = unnamed.pbrRegion;
    mapRegion = _e240;
    let _e242 = unnamed.lightViewProjection;
    let _e243 = p;
    let _e244 = n;
    let _e246 = (_e243 + (_e244 * 0.022f));
    shadowCoord = (_e242 * vec4<f32>(_e246.x, _e246.y, _e246.z, 1f)).xyz;
    let _e253 = shadowCoord;
    let _e257 = ((_e253.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e257.x;
    shadowCoord[1u] = _e257.y;
    let _e263 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e263);
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    color_1 = color;
    tint_1 = tint;
    uv_1 = uv;
    main_1();
    let _e35 = unnamed_1.gl_Position;
    let _e36 = world;
    let _e37 = surfaceNormal;
    let _e38 = albedo;
    let _e39 = coord;
    let _e40 = surfaceMode;
    let _e41 = camera;
    let _e42 = sun;
    let _e43 = pointSource;
    let _e44 = fog;
    let _e45 = screenPosition;
    let _e46 = baseFactor;
    let _e47 = emissionNormal;
    let _e48 = metalRoughOcclusion;
    let _e49 = mapRegion;
    let _e50 = shadowCoord;
    return VertexOutput(_e35, _e36, _e37, _e38, _e39, _e40, _e41, _e42, _e43, _e44, _e45, _e46, _e47, _e48, _e49, _e50);
}
