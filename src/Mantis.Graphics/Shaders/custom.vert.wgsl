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
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(2) member: vec3<f32>,
    @location(3) member_1: vec3<f32>,
    @location(0) member_2: vec4<f32>,
    @location(1) member_3: vec2<f32>,
    @location(7) @interpolate(flat) member_4: vec4<f32>,
    @location(15) @interpolate(flat) member_5: vec4<f32>,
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

fn main_1() {
    var p: vec3<f32>;
    var wave: f32;
    var n: vec3<f32>;
    var m: mat3x3<f32>;
    var lengths: vec3<f32>;

    let _e50 = model0_1;
    let _e51 = model1_1;
    let _e52 = model2_1;
    let _e53 = model3_1;
    let _e75 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e50.x, _e50.y, _e50.z, _e50.w), vec4<f32>(_e51.x, _e51.y, _e51.z, _e51.w), vec4<f32>(_e52.x, _e52.y, _e52.z, _e52.w), vec4<f32>(_e53.x, _e53.y, _e53.z, _e53.w)) * vec4<f32>(_e75.x, _e75.y, _e75.z, 1f)).xyz;
    let _e84 = unnamed.material[0u];
    if (_e84 == 1f) {
        let _e88 = unnamed.eyeTime[3u];
        let _e90 = p;
        let _e95 = p[1u];
        wave = sin((((_e88 * 1.85f) + dot(_e90.xz, vec2<f32>(0.83f, 0.47f))) + (_e95 * 0.61f)));
        let _e99 = wave;
        let _e102 = p[1u];
        let _e107 = p;
        let _e109 = (_e107.xz + ((vec2<f32>(0.085f, 0.046f) * _e99) * clamp(((_e102 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e109.x;
        p[2u] = _e109.y;
    }
    let _e116 = unnamed.material[0u];
    if (_e116 == 12f) {
        let _e119 = unnamed.eyeTime;
        let _e121 = p;
        let _e122 = model0_1;
        let _e123 = model1_1;
        let _e124 = model2_1;
        let _e125 = model3_1;
        p = (_e119.xyz + (_e121 - mat4x4<f32>(vec4<f32>(_e122.x, _e122.y, _e122.z, _e122.w), vec4<f32>(_e123.x, _e123.y, _e123.z, _e123.w), vec4<f32>(_e124.x, _e124.y, _e124.z, _e124.w), vec4<f32>(_e125.x, _e125.y, _e125.z, _e125.w))[3].xyz));
    }
    let _e152 = unnamed.viewProjection;
    let _e153 = p;
    unnamed_1.gl_Position = (_e152 * vec4<f32>(_e153.x, _e153.y, _e153.z, 1f));
    let _e162 = unnamed.material[0u];
    if (_e162 == 7f) {
        let _e166 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e166;
    }
    let _e171 = unnamed.material[0u];
    if (_e171 == 12f) {
        let _e175 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e175;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e178 = normal_1;
    let _e179 = normal_1;
    if (dot(_e178, _e179) > 0.0001f) {
        let _e182 = model0_1;
        let _e183 = model1_1;
        let _e184 = model2_1;
        let _e185 = model3_1;
        let _e206 = mat4x4<f32>(vec4<f32>(_e182.x, _e182.y, _e182.z, _e182.w), vec4<f32>(_e183.x, _e183.y, _e183.z, _e183.w), vec4<f32>(_e184.x, _e184.y, _e184.z, _e184.w), vec4<f32>(_e185.x, _e185.y, _e185.z, _e185.w));
        m = mat3x3<f32>(_e206[0].xyz, _e206[1].xyz, _e206[2].xyz);
        let _e215 = m[0];
        let _e217 = m[0];
        let _e220 = m[1];
        let _e222 = m[1];
        let _e225 = m[2];
        let _e227 = m[2];
        lengths = vec3<f32>(dot(_e215, _e217), dot(_e220, _e222), dot(_e225, _e227));
        let _e230 = m;
        let _e231 = normal_1;
        let _e232 = lengths;
        n = normalize((_e230 * (_e231 / max(_e232, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e237 = p;
    world = _e237;
    let _e238 = n;
    surfaceNormal = _e238;
    let _e239 = color_1;
    albedo = _e239;
    let _e240 = uv_1;
    coord = _e240;
    let _e241 = tint_1;
    pointSource = _e241;
    let _e242 = instanceData_1;
    surfaceData = _e242;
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
    let _e28 = unnamed_1.gl_Position;
    let _e29 = world;
    let _e30 = surfaceNormal;
    let _e31 = albedo;
    let _e32 = coord;
    let _e33 = pointSource;
    let _e34 = surfaceData;
    return VertexOutput(_e28, _e29, _e30, _e31, _e32, _e33, _e34);
}
