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
    @location(5) member_2: vec3<f32>,
    @location(0) member_3: vec4<f32>,
    @location(1) member_4: vec2<f32>,
    @location(7) @interpolate(flat) member_5: vec4<f32>,
    @location(15) @interpolate(flat) member_6: vec4<f32>,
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
var<private> lightmapCoord: vec3<f32>;
var<private> lightmapCharts_1: vec2<f32>;
var<private> lightmapUV_1: vec3<f32>;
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
    var local: vec3<f32>;

    let _e56 = model0_1;
    let _e57 = model1_1;
    let _e58 = model2_1;
    let _e59 = model3_1;
    let _e81 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e56.x, _e56.y, _e56.z, _e56.w), vec4<f32>(_e57.x, _e57.y, _e57.z, _e57.w), vec4<f32>(_e58.x, _e58.y, _e58.z, _e58.w), vec4<f32>(_e59.x, _e59.y, _e59.z, _e59.w)) * vec4<f32>(_e81.x, _e81.y, _e81.z, 1f)).xyz;
    let _e90 = unnamed.material[0u];
    if (_e90 == 1f) {
        let _e94 = unnamed.eyeTime[3u];
        let _e96 = p;
        let _e101 = p[1u];
        wave = sin((((_e94 * 1.85f) + dot(_e96.xz, vec2<f32>(0.83f, 0.47f))) + (_e101 * 0.61f)));
        let _e105 = wave;
        let _e108 = p[1u];
        let _e113 = p;
        let _e115 = (_e113.xz + ((vec2<f32>(0.085f, 0.046f) * _e105) * clamp(((_e108 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e115.x;
        p[2u] = _e115.y;
    }
    let _e122 = unnamed.material[0u];
    if (_e122 == 12f) {
        let _e125 = unnamed.eyeTime;
        let _e127 = p;
        let _e128 = model0_1;
        let _e129 = model1_1;
        let _e130 = model2_1;
        let _e131 = model3_1;
        p = (_e125.xyz + (_e127 - mat4x4<f32>(vec4<f32>(_e128.x, _e128.y, _e128.z, _e128.w), vec4<f32>(_e129.x, _e129.y, _e129.z, _e129.w), vec4<f32>(_e130.x, _e130.y, _e130.z, _e130.w), vec4<f32>(_e131.x, _e131.y, _e131.z, _e131.w))[3].xyz));
    }
    let _e158 = unnamed.viewProjection;
    let _e159 = p;
    unnamed_1.gl_Position = (_e158 * vec4<f32>(_e159.x, _e159.y, _e159.z, 1f));
    let _e168 = unnamed.material[0u];
    if (_e168 == 7f) {
        unnamed_1.gl_Position[2u] = 0f;
    }
    let _e174 = unnamed.material[0u];
    if (_e174 == 12f) {
        unnamed_1.gl_Position[2u] = 0f;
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
    let _e240 = lightmapCharts_1[0u];
    if (_e240 < 0f) {
        local = vec3<f32>(0f, 0f, -1f);
    } else {
        let _e242 = lightmapUV_1;
        let _e243 = _e242.xy;
        let _e245 = lightmapUV_1[2u];
        let _e247 = lightmapCharts_1[0u];
        local = vec3<f32>(_e243.x, _e243.y, (_e245 + _e247));
    }
    let _e252 = local;
    lightmapCoord = _e252;
    let _e253 = color_1;
    albedo = _e253;
    let _e254 = uv_1;
    coord = _e254;
    let _e255 = tint_1;
    pointSource = _e255;
    let _e256 = instanceData_1;
    surfaceData = _e256;
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(12) lightmapCharts: vec2<f32>, @location(11) lightmapUV: vec3<f32>, @location(2) color: vec4<f32>, @location(3) uv: vec2<f32>, @location(8) tint: vec4<f32>, @location(10) instanceData: vec4<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    lightmapCharts_1 = lightmapCharts;
    lightmapUV_1 = lightmapUV;
    color_1 = color;
    uv_1 = uv;
    tint_1 = tint;
    instanceData_1 = instanceData;
    main_1();
    let _e33 = unnamed_1.gl_Position;
    let _e34 = world;
    let _e35 = surfaceNormal;
    let _e36 = lightmapCoord;
    let _e37 = albedo;
    let _e38 = coord;
    let _e39 = pointSource;
    let _e40 = surfaceData;
    return VertexOutput(_e33, _e34, _e35, _e36, _e37, _e38, _e39, _e40);
}
