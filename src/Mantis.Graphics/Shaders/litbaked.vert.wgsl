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
var<private> tint_1: vec4<f32>;
var<private> coord: vec2<f32>;
var<private> uv_1: vec2<f32>;

fn main_1() {
    var p: vec3<f32>;
    var wave: f32;
    var n: vec3<f32>;
    var m: mat3x3<f32>;
    var lengths: vec3<f32>;
    var local: vec3<f32>;

    let _e51 = model0_1;
    let _e52 = model1_1;
    let _e53 = model2_1;
    let _e54 = model3_1;
    let _e76 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e51.x, _e51.y, _e51.z, _e51.w), vec4<f32>(_e52.x, _e52.y, _e52.z, _e52.w), vec4<f32>(_e53.x, _e53.y, _e53.z, _e53.w), vec4<f32>(_e54.x, _e54.y, _e54.z, _e54.w)) * vec4<f32>(_e76.x, _e76.y, _e76.z, 1f)).xyz;
    let _e85 = unnamed.material[0u];
    if (_e85 == 1f) {
        let _e89 = unnamed.eyeTime[3u];
        let _e91 = p;
        let _e96 = p[1u];
        wave = sin((((_e89 * 1.85f) + dot(_e91.xz, vec2<f32>(0.83f, 0.47f))) + (_e96 * 0.61f)));
        let _e100 = wave;
        let _e103 = p[1u];
        let _e108 = p;
        let _e110 = (_e108.xz + ((vec2<f32>(0.085f, 0.046f) * _e100) * clamp(((_e103 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e110.x;
        p[2u] = _e110.y;
    }
    let _e116 = unnamed.viewProjection;
    let _e117 = p;
    unnamed_1.gl_Position = (_e116 * vec4<f32>(_e117.x, _e117.y, _e117.z, 1f));
    let _e126 = unnamed.material[0u];
    if (_e126 == 7f) {
        let _e130 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e130;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e133 = normal_1;
    let _e134 = normal_1;
    if (dot(_e133, _e134) > 0.0001f) {
        let _e137 = model0_1;
        let _e138 = model1_1;
        let _e139 = model2_1;
        let _e140 = model3_1;
        let _e161 = mat4x4<f32>(vec4<f32>(_e137.x, _e137.y, _e137.z, _e137.w), vec4<f32>(_e138.x, _e138.y, _e138.z, _e138.w), vec4<f32>(_e139.x, _e139.y, _e139.z, _e139.w), vec4<f32>(_e140.x, _e140.y, _e140.z, _e140.w));
        m = mat3x3<f32>(_e161[0].xyz, _e161[1].xyz, _e161[2].xyz);
        let _e170 = m[0];
        let _e172 = m[0];
        let _e175 = m[1];
        let _e177 = m[1];
        let _e180 = m[2];
        let _e182 = m[2];
        lengths = vec3<f32>(dot(_e170, _e172), dot(_e175, _e177), dot(_e180, _e182));
        let _e185 = m;
        let _e186 = normal_1;
        let _e187 = lengths;
        n = normalize((_e185 * (_e186 / max(_e187, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e192 = p;
    world = _e192;
    let _e193 = n;
    surfaceNormal = _e193;
    let _e195 = lightmapCharts_1[0u];
    if (_e195 < 0f) {
        local = vec3<f32>(0f, 0f, -1f);
    } else {
        let _e197 = lightmapUV_1;
        let _e198 = _e197.xy;
        let _e200 = lightmapUV_1[2u];
        let _e202 = lightmapCharts_1[0u];
        local = vec3<f32>(_e198.x, _e198.y, (_e200 + _e202));
    }
    let _e207 = local;
    lightmapCoord = _e207;
    let _e208 = color_1;
    let _e209 = tint_1;
    albedo = (_e208 * _e209);
    let _e211 = uv_1;
    coord = _e211;
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(12) lightmapCharts: vec2<f32>, @location(11) lightmapUV: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    lightmapCharts_1 = lightmapCharts;
    lightmapUV_1 = lightmapUV;
    color_1 = color;
    tint_1 = tint;
    uv_1 = uv;
    main_1();
    let _e29 = unnamed_1.gl_Position;
    let _e30 = world;
    let _e31 = surfaceNormal;
    let _e32 = lightmapCoord;
    let _e33 = albedo;
    let _e34 = coord;
    return VertexOutput(_e29, _e30, _e31, _e32, _e33, _e34);
}
