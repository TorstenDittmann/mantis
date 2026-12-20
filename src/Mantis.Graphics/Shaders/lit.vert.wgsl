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

fn main_1() {
    var p: vec3<f32>;
    var wave: f32;
    var n: vec3<f32>;
    var m: mat3x3<f32>;
    var lengths: vec3<f32>;

    let _e45 = model0_1;
    let _e46 = model1_1;
    let _e47 = model2_1;
    let _e48 = model3_1;
    let _e70 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e45.x, _e45.y, _e45.z, _e45.w), vec4<f32>(_e46.x, _e46.y, _e46.z, _e46.w), vec4<f32>(_e47.x, _e47.y, _e47.z, _e47.w), vec4<f32>(_e48.x, _e48.y, _e48.z, _e48.w)) * vec4<f32>(_e70.x, _e70.y, _e70.z, 1f)).xyz;
    let _e79 = unnamed.material[0u];
    if (_e79 == 1f) {
        let _e83 = unnamed.eyeTime[3u];
        let _e85 = p;
        let _e90 = p[1u];
        wave = sin((((_e83 * 1.85f) + dot(_e85.xz, vec2<f32>(0.83f, 0.47f))) + (_e90 * 0.61f)));
        let _e94 = wave;
        let _e97 = p[1u];
        let _e102 = p;
        let _e104 = (_e102.xz + ((vec2<f32>(0.085f, 0.046f) * _e94) * clamp(((_e97 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e104.x;
        p[2u] = _e104.y;
    }
    let _e110 = unnamed.viewProjection;
    let _e111 = p;
    unnamed_1.gl_Position = (_e110 * vec4<f32>(_e111.x, _e111.y, _e111.z, 1f));
    let _e120 = unnamed.material[0u];
    if (_e120 == 7f) {
        let _e124 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e124;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e127 = normal_1;
    let _e128 = normal_1;
    if (dot(_e127, _e128) > 0.0001f) {
        let _e131 = model0_1;
        let _e132 = model1_1;
        let _e133 = model2_1;
        let _e134 = model3_1;
        let _e155 = mat4x4<f32>(vec4<f32>(_e131.x, _e131.y, _e131.z, _e131.w), vec4<f32>(_e132.x, _e132.y, _e132.z, _e132.w), vec4<f32>(_e133.x, _e133.y, _e133.z, _e133.w), vec4<f32>(_e134.x, _e134.y, _e134.z, _e134.w));
        m = mat3x3<f32>(_e155[0].xyz, _e155[1].xyz, _e155[2].xyz);
        let _e164 = m[0];
        let _e166 = m[0];
        let _e169 = m[1];
        let _e171 = m[1];
        let _e174 = m[2];
        let _e176 = m[2];
        lengths = vec3<f32>(dot(_e164, _e166), dot(_e169, _e171), dot(_e174, _e176));
        let _e179 = m;
        let _e180 = normal_1;
        let _e181 = lengths;
        n = normalize((_e179 * (_e180 / max(_e181, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e186 = p;
    world = _e186;
    let _e187 = n;
    surfaceNormal = _e187;
    let _e188 = color_1;
    let _e189 = tint_1;
    albedo = (_e188 * _e189);
    let _e191 = uv_1;
    coord = _e191;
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
    let _e24 = unnamed_1.gl_Position;
    let _e25 = world;
    let _e26 = surfaceNormal;
    let _e27 = albedo;
    let _e28 = coord;
    return VertexOutput(_e24, _e25, _e26, _e27, _e28);
}
