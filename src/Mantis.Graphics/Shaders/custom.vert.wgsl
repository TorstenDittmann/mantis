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
var<private> coord: vec2<f32>;
var<private> uv_1: vec2<f32>;
var<private> surfaceMode: vec4<f32>;
var<private> camera: vec4<f32>;
var<private> sun: vec4<f32>;
var<private> pointSource: vec4<f32>;
var<private> tint_1: vec4<f32>;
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

    let _e65 = model0_1;
    let _e66 = model1_1;
    let _e67 = model2_1;
    let _e68 = model3_1;
    let _e90 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e65.x, _e65.y, _e65.z, _e65.w), vec4<f32>(_e66.x, _e66.y, _e66.z, _e66.w), vec4<f32>(_e67.x, _e67.y, _e67.z, _e67.w), vec4<f32>(_e68.x, _e68.y, _e68.z, _e68.w)) * vec4<f32>(_e90.x, _e90.y, _e90.z, 1f)).xyz;
    let _e99 = unnamed.material[0u];
    if (_e99 == 1f) {
        let _e103 = unnamed.eyeTime[3u];
        let _e105 = p;
        let _e110 = p[1u];
        wave = sin((((_e103 * 1.85f) + dot(_e105.xz, vec2<f32>(0.83f, 0.47f))) + (_e110 * 0.61f)));
        let _e114 = wave;
        let _e117 = p[1u];
        let _e122 = p;
        let _e124 = (_e122.xz + ((vec2<f32>(0.085f, 0.046f) * _e114) * clamp(((_e117 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e124.x;
        p[2u] = _e124.y;
    }
    let _e130 = unnamed.viewProjection;
    let _e131 = p;
    unnamed_1.gl_Position = (_e130 * vec4<f32>(_e131.x, _e131.y, _e131.z, 1f));
    let _e140 = unnamed.material[0u];
    if (_e140 == 7f) {
        let _e144 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e144;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e147 = normal_1;
    let _e148 = normal_1;
    if (dot(_e147, _e148) > 0.0001f) {
        let _e151 = model0_1;
        let _e152 = model1_1;
        let _e153 = model2_1;
        let _e154 = model3_1;
        let _e175 = mat4x4<f32>(vec4<f32>(_e151.x, _e151.y, _e151.z, _e151.w), vec4<f32>(_e152.x, _e152.y, _e152.z, _e152.w), vec4<f32>(_e153.x, _e153.y, _e153.z, _e153.w), vec4<f32>(_e154.x, _e154.y, _e154.z, _e154.w));
        m = mat3x3<f32>(_e175[0].xyz, _e175[1].xyz, _e175[2].xyz);
        let _e184 = m[0];
        let _e186 = m[0];
        let _e189 = m[1];
        let _e191 = m[1];
        let _e194 = m[2];
        let _e196 = m[2];
        lengths = vec3<f32>(dot(_e184, _e186), dot(_e189, _e191), dot(_e194, _e196));
        let _e199 = m;
        let _e200 = normal_1;
        let _e201 = lengths;
        n = normalize((_e199 * (_e200 / max(_e201, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e206 = p;
    world = _e206;
    let _e207 = n;
    surfaceNormal = _e207;
    let _e208 = color_1;
    albedo = _e208;
    let _e209 = uv_1;
    coord = _e209;
    let _e211 = unnamed.material;
    surfaceMode = _e211;
    let _e213 = unnamed.eyeTime;
    camera = _e213;
    let _e215 = unnamed.sunExposure;
    sun = _e215;
    let _e216 = tint_1;
    pointSource = _e216;
    let _e218 = unnamed.haze;
    fog = _e218;
    let _e220 = unnamed_1.gl_Position;
    let _e221 = _e220.xyw;
    let _e224 = unnamed.pbrTransmission[3u];
    screenPosition = vec4<f32>(_e221.x, _e221.y, _e221.z, _e224);
    let _e230 = unnamed.pbrBase;
    baseFactor = _e230;
    let _e232 = unnamed.pbrEmissionNormal;
    emissionNormal = _e232;
    let _e234 = unnamed.pbrFactors;
    metalRoughOcclusion = _e234;
    let _e236 = unnamed.pbrRegion;
    mapRegion = _e236;
    let _e238 = unnamed.lightViewProjection;
    let _e239 = p;
    let _e240 = n;
    let _e242 = (_e239 + (_e240 * 0.022f));
    shadowCoord = (_e238 * vec4<f32>(_e242.x, _e242.y, _e242.z, 1f)).xyz;
    let _e249 = shadowCoord;
    let _e253 = ((_e249.xy * 0.5f) + vec2(0.5f));
    shadowCoord[0u] = _e253.x;
    shadowCoord[1u] = _e253.y;
    let _e259 = shadowCoord[1u];
    shadowCoord[1u] = (1f - _e259);
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(3) uv: vec2<f32>, @location(8) tint: vec4<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    color_1 = color;
    uv_1 = uv;
    tint_1 = tint;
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
