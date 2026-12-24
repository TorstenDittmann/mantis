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
        let _e172 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e172;
    }
    let _e177 = unnamed.material[0u];
    if (_e177 == 12f) {
        let _e181 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e181;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e184 = normal_1;
    let _e185 = normal_1;
    if (dot(_e184, _e185) > 0.0001f) {
        let _e188 = model0_1;
        let _e189 = model1_1;
        let _e190 = model2_1;
        let _e191 = model3_1;
        let _e212 = mat4x4<f32>(vec4<f32>(_e188.x, _e188.y, _e188.z, _e188.w), vec4<f32>(_e189.x, _e189.y, _e189.z, _e189.w), vec4<f32>(_e190.x, _e190.y, _e190.z, _e190.w), vec4<f32>(_e191.x, _e191.y, _e191.z, _e191.w));
        m = mat3x3<f32>(_e212[0].xyz, _e212[1].xyz, _e212[2].xyz);
        let _e221 = m[0];
        let _e223 = m[0];
        let _e226 = m[1];
        let _e228 = m[1];
        let _e231 = m[2];
        let _e233 = m[2];
        lengths = vec3<f32>(dot(_e221, _e223), dot(_e226, _e228), dot(_e231, _e233));
        let _e236 = m;
        let _e237 = normal_1;
        let _e238 = lengths;
        n = normalize((_e236 * (_e237 / max(_e238, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e243 = p;
    world = _e243;
    let _e244 = n;
    surfaceNormal = _e244;
    let _e246 = lightmapCharts_1[0u];
    if (_e246 < 0f) {
        local = vec3<f32>(0f, 0f, -1f);
    } else {
        let _e248 = lightmapUV_1;
        let _e249 = _e248.xy;
        let _e251 = lightmapUV_1[2u];
        let _e253 = lightmapCharts_1[0u];
        local = vec3<f32>(_e249.x, _e249.y, (_e251 + _e253));
    }
    let _e258 = local;
    lightmapCoord = _e258;
    let _e259 = color_1;
    albedo = _e259;
    let _e260 = uv_1;
    coord = _e260;
    let _e261 = tint_1;
    pointSource = _e261;
    let _e262 = instanceData_1;
    surfaceData = _e262;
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
