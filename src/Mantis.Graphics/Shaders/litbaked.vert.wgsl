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
        unnamed_1.gl_Position[2u] = 0f;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e130 = normal_1;
    let _e131 = normal_1;
    if (dot(_e130, _e131) > 0.0001f) {
        let _e134 = model0_1;
        let _e135 = model1_1;
        let _e136 = model2_1;
        let _e137 = model3_1;
        let _e158 = mat4x4<f32>(vec4<f32>(_e134.x, _e134.y, _e134.z, _e134.w), vec4<f32>(_e135.x, _e135.y, _e135.z, _e135.w), vec4<f32>(_e136.x, _e136.y, _e136.z, _e136.w), vec4<f32>(_e137.x, _e137.y, _e137.z, _e137.w));
        m = mat3x3<f32>(_e158[0].xyz, _e158[1].xyz, _e158[2].xyz);
        let _e167 = m[0];
        let _e169 = m[0];
        let _e172 = m[1];
        let _e174 = m[1];
        let _e177 = m[2];
        let _e179 = m[2];
        lengths = vec3<f32>(dot(_e167, _e169), dot(_e172, _e174), dot(_e177, _e179));
        let _e182 = m;
        let _e183 = normal_1;
        let _e184 = lengths;
        n = normalize((_e182 * (_e183 / max(_e184, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e189 = p;
    world = _e189;
    let _e190 = n;
    surfaceNormal = _e190;
    let _e192 = lightmapCharts_1[0u];
    if (_e192 < 0f) {
        local = vec3<f32>(0f, 0f, -1f);
    } else {
        let _e194 = lightmapUV_1;
        let _e195 = _e194.xy;
        let _e197 = lightmapUV_1[2u];
        let _e199 = lightmapCharts_1[0u];
        local = vec3<f32>(_e195.x, _e195.y, (_e197 + _e199));
    }
    let _e204 = local;
    lightmapCoord = _e204;
    let _e205 = color_1;
    let _e206 = tint_1;
    albedo = (_e205 * _e206);
    let _e208 = uv_1;
    coord = _e208;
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
