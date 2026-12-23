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

    let _e53 = model0_1;
    let _e54 = model1_1;
    let _e55 = model2_1;
    let _e56 = model3_1;
    let _e78 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e53.x, _e53.y, _e53.z, _e53.w), vec4<f32>(_e54.x, _e54.y, _e54.z, _e54.w), vec4<f32>(_e55.x, _e55.y, _e55.z, _e55.w), vec4<f32>(_e56.x, _e56.y, _e56.z, _e56.w)) * vec4<f32>(_e78.x, _e78.y, _e78.z, 1f)).xyz;
    let _e87 = unnamed.material[0u];
    if (_e87 == 1f) {
        let _e91 = unnamed.eyeTime[3u];
        let _e93 = p;
        let _e98 = p[1u];
        wave = sin((((_e91 * 1.85f) + dot(_e93.xz, vec2<f32>(0.83f, 0.47f))) + (_e98 * 0.61f)));
        let _e102 = wave;
        let _e105 = p[1u];
        let _e110 = p;
        let _e112 = (_e110.xz + ((vec2<f32>(0.085f, 0.046f) * _e102) * clamp(((_e105 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e112.x;
        p[2u] = _e112.y;
    }
    let _e119 = unnamed.material[0u];
    if (_e119 == 12f) {
        let _e122 = unnamed.eyeTime;
        let _e124 = p;
        let _e125 = model0_1;
        let _e126 = model1_1;
        let _e127 = model2_1;
        let _e128 = model3_1;
        p = (_e122.xyz + (_e124 - mat4x4<f32>(vec4<f32>(_e125.x, _e125.y, _e125.z, _e125.w), vec4<f32>(_e126.x, _e126.y, _e126.z, _e126.w), vec4<f32>(_e127.x, _e127.y, _e127.z, _e127.w), vec4<f32>(_e128.x, _e128.y, _e128.z, _e128.w))[3].xyz));
    }
    let _e155 = unnamed.viewProjection;
    let _e156 = p;
    unnamed_1.gl_Position = (_e155 * vec4<f32>(_e156.x, _e156.y, _e156.z, 1f));
    let _e165 = unnamed.material[0u];
    if (_e165 == 7f) {
        let _e169 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e169;
    }
    let _e174 = unnamed.material[0u];
    if (_e174 == 12f) {
        let _e178 = unnamed_1.gl_Position[3u];
        unnamed_1.gl_Position[2u] = _e178;
    }
    n = vec3<f32>(0f, 1f, 0f);
    let _e181 = normal_1;
    let _e182 = normal_1;
    if (dot(_e181, _e182) > 0.0001f) {
        let _e185 = model0_1;
        let _e186 = model1_1;
        let _e187 = model2_1;
        let _e188 = model3_1;
        let _e209 = mat4x4<f32>(vec4<f32>(_e185.x, _e185.y, _e185.z, _e185.w), vec4<f32>(_e186.x, _e186.y, _e186.z, _e186.w), vec4<f32>(_e187.x, _e187.y, _e187.z, _e187.w), vec4<f32>(_e188.x, _e188.y, _e188.z, _e188.w));
        m = mat3x3<f32>(_e209[0].xyz, _e209[1].xyz, _e209[2].xyz);
        let _e218 = m[0];
        let _e220 = m[0];
        let _e223 = m[1];
        let _e225 = m[1];
        let _e228 = m[2];
        let _e230 = m[2];
        lengths = vec3<f32>(dot(_e218, _e220), dot(_e223, _e225), dot(_e228, _e230));
        let _e233 = m;
        let _e234 = normal_1;
        let _e235 = lengths;
        n = normalize((_e233 * (_e234 / max(_e235, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
    }
    let _e240 = p;
    world = _e240;
    let _e241 = n;
    surfaceNormal = _e241;
    lightmapCoord = vec3<f32>(0f, 0f, -1f);
    let _e242 = color_1;
    albedo = _e242;
    let _e243 = uv_1;
    coord = _e243;
    let _e244 = tint_1;
    pointSource = _e244;
    let _e245 = instanceData_1;
    surfaceData = _e245;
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
    let _e29 = unnamed_1.gl_Position;
    let _e30 = world;
    let _e31 = surfaceNormal;
    let _e32 = lightmapCoord;
    let _e33 = albedo;
    let _e34 = coord;
    let _e35 = pointSource;
    let _e36 = surfaceData;
    return VertexOutput(_e29, _e30, _e31, _e32, _e33, _e34, _e35, _e36);
}
