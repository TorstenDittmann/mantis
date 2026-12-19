@group(2) @binding(0)
var sourceTexture: texture_2d<f32>;
@group(2) @binding(1)
var sourceSampler: sampler;
var<private> step_1: vec4<f32>;
@group(2) @binding(4)
var exposureMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var exposureMapSampler: sampler;
var<private> texCoord_1: vec2<f32>;
var<private> bloom_1: vec4<f32>;
@group(2) @binding(2)
var detailTexture: texture_2d<f32>;
@group(2) @binding(3)
var detailSampler: sampler;
var<private> pixel: vec4<f32>;

fn upsample_u0028_vf2_u003b(uv: ptr<function, vec2<f32>>) -> vec3<f32> {
    var t: vec2<f32>;
    var sum: vec3<f32>;

    let _e48 = textureDimensions(sourceTexture, 0i);
    t = (vec2(1f) / vec2<f32>(vec2<i32>(_e48)));
    let _e53 = (*uv);
    let _e54 = textureSample(sourceTexture, sourceSampler, _e53);
    sum = (_e54.xyz * 4f);
    let _e57 = (*uv);
    let _e59 = t[0u];
    let _e62 = textureSample(sourceTexture, sourceSampler, (_e57 + vec2<f32>(_e59, 0f)));
    let _e64 = (*uv);
    let _e66 = t[0u];
    let _e69 = textureSample(sourceTexture, sourceSampler, (_e64 - vec2<f32>(_e66, 0f)));
    let _e72 = (*uv);
    let _e74 = t[1u];
    let _e77 = textureSample(sourceTexture, sourceSampler, (_e72 + vec2<f32>(0f, _e74)));
    let _e80 = (*uv);
    let _e82 = t[1u];
    let _e85 = textureSample(sourceTexture, sourceSampler, (_e80 - vec2<f32>(0f, _e82)));
    let _e89 = sum;
    sum = (_e89 + ((((_e62.xyz + _e69.xyz) + _e77.xyz) + _e85.xyz) * 2f));
    let _e91 = (*uv);
    let _e92 = t;
    let _e94 = textureSample(sourceTexture, sourceSampler, (_e91 + _e92));
    let _e96 = (*uv);
    let _e97 = t;
    let _e99 = textureSample(sourceTexture, sourceSampler, (_e96 - _e97));
    let _e102 = (*uv);
    let _e104 = t[0u];
    let _e106 = t[1u];
    let _e110 = textureSample(sourceTexture, sourceSampler, (_e102 + vec2<f32>(_e104, -(_e106))));
    let _e113 = (*uv);
    let _e115 = t[0u];
    let _e118 = t[1u];
    let _e121 = textureSample(sourceTexture, sourceSampler, (_e113 + vec2<f32>(-(_e115), _e118)));
    let _e124 = sum;
    sum = (_e124 + (((_e94.xyz + _e99.xyz) + _e110.xyz) + _e121.xyz));
    let _e126 = sum;
    return (_e126 / vec3(16f));
}

fn downsample_u0028_vf2_u003b(uv_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var t_1: vec2<f32>;
    var center: vec3<f32>;
    var inner: vec3<f32>;
    var corners: vec3<f32>;
    var edges: vec3<f32>;

    let _e51 = textureDimensions(sourceTexture, 0i);
    t_1 = (vec2(1f) / vec2<f32>(vec2<i32>(_e51)));
    let _e56 = (*uv_1);
    let _e57 = textureSample(sourceTexture, sourceSampler, _e56);
    center = _e57.xyz;
    let _e59 = (*uv_1);
    let _e60 = t_1;
    let _e63 = textureSample(sourceTexture, sourceSampler, (_e59 + (_e60 * vec2<f32>(-1f, -1f))));
    let _e65 = (*uv_1);
    let _e66 = t_1;
    let _e69 = textureSample(sourceTexture, sourceSampler, (_e65 + (_e66 * vec2<f32>(1f, -1f))));
    let _e72 = (*uv_1);
    let _e73 = t_1;
    let _e76 = textureSample(sourceTexture, sourceSampler, (_e72 + (_e73 * vec2<f32>(-1f, 1f))));
    let _e79 = (*uv_1);
    let _e80 = t_1;
    let _e83 = textureSample(sourceTexture, sourceSampler, (_e79 + (_e80 * vec2<f32>(1f, 1f))));
    inner = (((_e63.xyz + _e69.xyz) + _e76.xyz) + _e83.xyz);
    let _e86 = (*uv_1);
    let _e87 = t_1;
    let _e90 = textureSample(sourceTexture, sourceSampler, (_e86 + (_e87 * vec2<f32>(-2f, -2f))));
    let _e92 = (*uv_1);
    let _e93 = t_1;
    let _e96 = textureSample(sourceTexture, sourceSampler, (_e92 + (_e93 * vec2<f32>(2f, -2f))));
    let _e99 = (*uv_1);
    let _e100 = t_1;
    let _e103 = textureSample(sourceTexture, sourceSampler, (_e99 + (_e100 * vec2<f32>(-2f, 2f))));
    let _e106 = (*uv_1);
    let _e107 = t_1;
    let _e110 = textureSample(sourceTexture, sourceSampler, (_e106 + (_e107 * vec2<f32>(2f, 2f))));
    corners = (((_e90.xyz + _e96.xyz) + _e103.xyz) + _e110.xyz);
    let _e113 = (*uv_1);
    let _e114 = t_1;
    let _e117 = textureSample(sourceTexture, sourceSampler, (_e113 + (_e114 * vec2<f32>(0f, -2f))));
    let _e119 = (*uv_1);
    let _e120 = t_1;
    let _e123 = textureSample(sourceTexture, sourceSampler, (_e119 + (_e120 * vec2<f32>(-2f, 0f))));
    let _e126 = (*uv_1);
    let _e127 = t_1;
    let _e130 = textureSample(sourceTexture, sourceSampler, (_e126 + (_e127 * vec2<f32>(2f, 0f))));
    let _e133 = (*uv_1);
    let _e134 = t_1;
    let _e137 = textureSample(sourceTexture, sourceSampler, (_e133 + (_e134 * vec2<f32>(0f, 2f))));
    edges = (((_e117.xyz + _e123.xyz) + _e130.xyz) + _e137.xyz);
    let _e140 = center;
    let _e142 = inner;
    let _e145 = corners;
    let _e148 = edges;
    return ((((_e140 * 0.125f) + (_e142 * 0.125f)) + (_e145 * 0.03125f)) + (_e148 * 0.0625f));
}

fn main_1() {
    var exposure: f32;
    var local: f32;
    var rgb: vec3<f32>;
    var param: vec2<f32>;
    var brightness: f32;
    var knee: f32;
    var soft: f32;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;

    let _e55 = step_1[0u];
    if (_e55 < 0.5f) {
        let _e58 = step_1[1u];
        let _e60 = step_1[2u];
        if (_e60 > 0.5f) {
            let _e62 = textureLoad(exposureMapTexture, vec2<i32>(0i, 0i), 0i);
            local = exp2(_e62.x);
        } else {
            local = 1f;
        }
        let _e65 = local;
        exposure = (_e58 * _e65);
        let _e67 = texCoord_1;
        param = _e67;
        let _e68 = downsample_u0028_vf2_u003b((&param));
        let _e70 = exposure;
        rgb = min((max(_e68, vec3<f32>(0f, 0f, 0f)) * _e70), vec3<f32>(256f, 256f, 256f));
        let _e74 = rgb[0u];
        let _e76 = rgb[1u];
        let _e78 = rgb[2u];
        brightness = max(_e74, max(_e76, _e78));
        let _e82 = bloom_1[1u];
        knee = _e82;
        let _e83 = brightness;
        let _e85 = bloom_1[0u];
        let _e87 = knee;
        let _e89 = knee;
        soft = clamp(((_e83 - _e85) + _e87), 0f, (2f * _e89));
        let _e92 = soft;
        let _e93 = soft;
        let _e95 = knee;
        soft = ((_e92 * _e93) / ((4f * _e95) + 0.00001f));
        let _e99 = soft;
        let _e100 = brightness;
        let _e102 = bloom_1[0u];
        let _e105 = brightness;
        let _e108 = rgb;
        rgb = (_e108 * (max(_e99, (_e100 - _e102)) / max(_e105, 0.00001f)));
    } else {
        let _e111 = step_1[0u];
        if (_e111 < 1.5f) {
            let _e113 = texCoord_1;
            param_1 = _e113;
            let _e114 = downsample_u0028_vf2_u003b((&param_1));
            rgb = _e114;
        } else {
            let _e115 = texCoord_1;
            let _e116 = textureSample(detailTexture, detailSampler, _e115);
            let _e118 = texCoord_1;
            param_2 = _e118;
            let _e119 = upsample_u0028_vf2_u003b((&param_2));
            let _e121 = bloom_1[2u];
            rgb = mix(_e116.xyz, _e119, vec3(mix(0.05f, 0.95f, _e121)));
        }
    }
    let _e125 = rgb;
    pixel = vec4<f32>(_e125.x, _e125.y, _e125.z, 1f);
    return;
}

@fragment
fn main(@location(2) @interpolate(flat) step_: vec4<f32>, @location(1) texCoord: vec2<f32>, @location(0) @interpolate(flat) bloom: vec4<f32>) -> @location(0) vec4<f32> {
    step_1 = step_;
    texCoord_1 = texCoord;
    bloom_1 = bloom;
    main_1();
    let _e7 = pixel;
    return _e7;
}
