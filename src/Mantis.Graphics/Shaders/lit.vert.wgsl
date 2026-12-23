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

    let _e48 = model0_1;
    let _e49 = model1_1;
    let _e50 = model2_1;
    let _e51 = model3_1;
    let _e73 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e48.x, _e48.y, _e48.z, _e48.w), vec4<f32>(_e49.x, _e49.y, _e49.z, _e49.w), vec4<f32>(_e50.x, _e50.y, _e50.z, _e50.w), vec4<f32>(_e51.x, _e51.y, _e51.z, _e51.w)) * vec4<f32>(_e73.x, _e73.y, _e73.z, 1f)).xyz;
    let _e82 = unnamed.material[0u];
    if (_e82 == 1f) {
        let _e86 = unnamed.eyeTime[3u];
        let _e88 = p;
        let _e93 = p[1u];
        wave = sin((((_e86 * 1.85f) + dot(_e88.xz, vec2<f32>(0.83f, 0.47f))) + (_e93 * 0.61f)));
        let _e97 = wave;
        let _e100 = p[1u];
        let _e105 = p;
        let _e107 = (_e105.xz + ((vec2<f32>(0.085f, 0.046f) * _e97) * clamp(((_e100 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e107.x;
        p[2u] = _e107.y;
    }
    let _e113 = unnamed.viewProjection;
    let _e114 = p;
    unnamed_1.gl_Position = (_e113 * vec4<f32>(_e114.x, _e114.y, _e114.z, 1f));
    let _e123 = unnamed.material[0u];
    if (_e123 == 7f) {
        let _e127 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e127;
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
    lightmapCoord = vec3<f32>(0f, 0f, -1f);
    let _e191 = color_1;
    let _e192 = tint_1;
    albedo = (_e191 * _e192);
    let _e194 = uv_1;
    coord = _e194;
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
    let _e25 = unnamed_1.gl_Position;
    let _e26 = world;
    let _e27 = surfaceNormal;
    let _e28 = lightmapCoord;
    let _e29 = albedo;
    let _e30 = coord;
    return VertexOutput(_e25, _e26, _e27, _e28, _e29, _e30);
}
