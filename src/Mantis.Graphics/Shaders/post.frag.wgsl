var<private> glow_1: vec4<f32>;
@group(2) @binding(0)
var sceneColorTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneColorSampler: sampler;
@group(2) @binding(2)
var bloomColorTexture: texture_2d<f32>;
@group(2) @binding(3)
var bloomColorSampler: sampler;
var<private> colorScale_1: vec4<f32>;
@group(2) @binding(4)
var exposureMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var exposureMapSampler: sampler;
var<private> grade0_1: vec4<f32>;
var<private> grade1_1: vec4<f32>;
var<private> grade2_1: vec4<f32>;
var<private> grade3_1: vec4<f32>;
var<private> texCoord_1: vec2<f32>;
var<private> lens_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e58 = (*c);
    (*c) = clamp(_e58, vec3(0f), vec3(1f));
    let _e62 = (*c);
    let _e68 = (*c);
    let _e71 = (*c);
    return select(pow(((_e62 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e68 / vec3(12.92f)), (_e71 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn linearToSrgb_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e58 = (*c_1);
    let _e60 = glow_1[2u];
    (*c_1) = clamp(_e58, vec3(0f), vec3(max(_e60, 1f)));
    let _e65 = (*c_1);
    let _e70 = (*c_1);
    let _e72 = (*c_1);
    return select(((pow(_e65, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e70 * 12.92f), (_e72 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn toneMap_u0028_vf3_u003b(x: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mapped: vec3<f32>;
    var room: f32;
    var t: vec3<f32>;

    let _e61 = (*x);
    let _e62 = (*x);
    let _e67 = (*x);
    let _e68 = (*x);
    mapped = clamp(((_e61 * ((_e62 * 2.51f) + vec3(0.03f))) / ((_e67 * ((_e68 * 2.43f) + vec3(0.59f))) + vec3(0.14f))), vec3(0f), vec3(1f));
    let _e80 = glow_1[2u];
    if (_e80 <= 1f) {
        let _e82 = mapped;
        return _e82;
    }
    let _e84 = glow_1[2u];
    room = (_e84 - 0.6163069f);
    let _e86 = (*x);
    let _e91 = room;
    t = ((max((_e86 - vec3(0.5f)), vec3<f32>(0f, 0f, 0f)) * 0.651082f) / vec3(_e91));
    let _e94 = mapped;
    let _e95 = mapped;
    let _e96 = room;
    let _e97 = t;
    let _e99 = t;
    let _e105 = (*x);
    return max(_e94, select(_e95, (vec3(0.6163069f) + ((_e97 * _e96) / (vec3(1f) + _e99))), (_e105 > vec3<f32>(0.5f, 0.5f, 0.5f))));
}

fn mantisBloom_u0028_vf2_u003b(uv: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e58 = (*uv);
    let _e59 = textureSample(bloomColorTexture, bloomColorSampler, _e58);
    return _e59.xyz;
}

fn mantisGrade_u0028_vf3_u003b_vf2_u003b(original: ptr<function, vec3<f32>>, uv_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var exposure: f32;
    var x_1: vec3<f32>;
    var param: vec2<f32>;
    var graded: bool;
    var l: f32;
    var mapped_1: vec3<f32>;
    var param_1: vec3<f32>;
    var param_2: vec3<f32>;

    let _e68 = colorScale_1[3u];
    if (_e68 > 0f) {
        let _e71 = colorScale_1[3u];
        exposure = _e71;
        let _e73 = glow_1[1u];
        if (_e73 > 0f) {
            let _e75 = textureLoad(exposureMapTexture, vec2<i32>(0i, 0i), 0i);
            let _e78 = exposure;
            exposure = (_e78 * exp2(_e75.x));
        }
        let _e80 = (*original);
        let _e82 = exposure;
        x_1 = (max(_e80, vec3<f32>(0f, 0f, 0f)) * _e82);
        let _e85 = glow_1[0u];
        if (_e85 > 0f) {
            let _e87 = (*uv_1);
            param = _e87;
            let _e88 = mantisBloom_u0028_vf2_u003b((&param));
            let _e90 = glow_1[0u];
            let _e92 = x_1;
            x_1 = (_e92 + (_e88 * _e90));
        }
        let _e94 = grade0_1;
        let _e95 = grade1_1;
        let _e96 = grade2_1;
        let _e97 = grade3_1;
        graded = (array<vec4<f32>, 4>(_e94, _e95, _e96, _e97)[2].w > 0f);
        let _e102 = graded;
        if _e102 {
            let _e103 = grade0_1;
            let _e104 = grade1_1;
            let _e105 = grade2_1;
            let _e106 = grade3_1;
            let _e110 = x_1;
            x_1 = (_e110 * array<vec4<f32>, 4>(_e103, _e104, _e105, _e106)[0].xyz);
            let _e112 = x_1;
            let _e116 = grade0_1;
            let _e117 = grade1_1;
            let _e118 = grade2_1;
            let _e119 = grade3_1;
            x_1 = (pow((max(_e112, vec3<f32>(0.0000000001f, 0.0000000001f, 0.0000000001f)) / vec3(0.18f)), vec3(array<vec4<f32>, 4>(_e116, _e117, _e118, _e119)[0].w)) * 0.18f);
            let _e126 = x_1;
            l = dot(_e126, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
            let _e128 = l;
            let _e130 = x_1;
            let _e131 = l;
            let _e134 = grade0_1;
            let _e135 = grade1_1;
            let _e136 = grade2_1;
            let _e137 = grade3_1;
            x_1 = max((vec3(_e128) + ((_e130 - vec3(_e131)) * array<vec4<f32>, 4>(_e134, _e135, _e136, _e137)[1].w)), vec3<f32>(0f, 0f, 0f));
        }
        let _e144 = x_1;
        param_1 = _e144;
        let _e145 = toneMap_u0028_vf3_u003b((&param_1));
        mapped_1 = _e145;
        let _e146 = graded;
        if _e146 {
            let _e147 = mapped_1;
            let _e148 = grade0_1;
            let _e149 = grade1_1;
            let _e150 = grade2_1;
            let _e151 = grade3_1;
            let _e156 = grade0_1;
            let _e157 = grade1_1;
            let _e158 = grade2_1;
            let _e159 = grade3_1;
            let _e163 = mapped_1;
            let _e171 = glow_1[2u];
            mapped_1 = clamp(((_e147 * array<vec4<f32>, 4>(_e148, _e149, _e150, _e151)[3].xyz) + (array<vec4<f32>, 4>(_e156, _e157, _e158, _e159)[1].xyz * max((vec3(1f) - _e163), vec3(0f)))), vec3(0f), vec3(max(_e171, 1f)));
            let _e176 = mapped_1;
            let _e177 = grade0_1;
            let _e178 = grade1_1;
            let _e179 = grade2_1;
            let _e180 = grade3_1;
            let _e187 = mapped_1;
            let _e188 = mapped_1;
            mapped_1 = select(pow(_e176, (vec3(1f) / array<vec4<f32>, 4>(_e177, _e178, _e179, _e180)[2].xyz)), _e187, (_e188 > vec3<f32>(1f, 1f, 1f)));
        }
        let _e191 = mapped_1;
        let _e192 = colorScale_1;
        param_2 = (_e191 * _e192.xyz);
        let _e195 = linearToSrgb_u0028_vf3_u003b((&param_2));
        return _e195;
    }
    let _e196 = (*original);
    let _e197 = colorScale_1;
    return (_e196 * _e197.xyz);
}

fn mantisTexel_u0028_vi2_u003b(p: ptr<function, vec2<i32>>) -> vec4<f32> {
    let _e58 = (*p);
    let _e59 = textureLoad(sceneColorTexture, _e58, 0i);
    return _e59;
}

fn main_1() {
    var size: vec2<i32>;
    var position: vec2<i32>;
    var blockSize: f32;
    var local: f32;
    var block: vec2<f32>;
    var source: vec2<i32>;
    var original_1: vec4<f32>;
    var param_3: vec2<i32>;
    var rgb: vec3<f32>;
    var param_4: vec3<f32>;
    var param_5: vec2<f32>;
    var offset: vec2<f32>;
    var local_1: vec3<f32>;
    var param_6: vec3<f32>;

    let _e71 = textureDimensions(sceneColorTexture, 0i);
    size = vec2<i32>(_e71);
    let _e73 = texCoord_1;
    let _e74 = size;
    let _e78 = size;
    position = min(vec2<i32>((_e73 * vec2<f32>(_e74))), (_e78 - vec2(1i)));
    let _e83 = lens_1[0u];
    if (_e83 < 0f) {
        let _e86 = size[1u];
        let _e89 = lens_1[0u];
        local = max((f32(_e86) / -(_e89)), 1f);
    } else {
        let _e94 = lens_1[0u];
        local = max(_e94, 1f);
    }
    let _e96 = local;
    blockSize = _e96;
    let _e97 = position;
    let _e101 = blockSize;
    block = floor(((vec2<f32>(_e97) + vec2(0.5f)) / vec2(_e101)));
    let _e105 = block;
    let _e108 = blockSize;
    let _e111 = size;
    source = min(vec2<i32>(((_e105 + vec2(0.5f)) * _e108)), (_e111 - vec2(1i)));
    let _e115 = source;
    param_3 = _e115;
    let _e116 = mantisTexel_u0028_vi2_u003b((&param_3));
    original_1 = _e116;
    let _e117 = source;
    let _e121 = size;
    let _e124 = original_1;
    param_4 = _e124.xyz;
    param_5 = ((vec2<f32>(_e117) + vec2(0.5f)) / vec2<f32>(_e121));
    let _e126 = mantisGrade_u0028_vf3_u003b_vf2_u003b((&param_4), (&param_5));
    rgb = _e126;
    let _e128 = block[1u];
    if ((i32(_e128) & 1i) == 1i) {
        let _e133 = lens_1[1u];
        let _e135 = rgb;
        rgb = (_e135 * (1f - _e133));
    }
    let _e137 = position;
    let _e141 = size;
    offset = (((vec2<f32>(_e137) + vec2(0.5f)) / vec2<f32>(_e141)) - vec2(0.5f));
    let _e147 = lens_1[2u];
    let _e148 = offset;
    let _e149 = offset;
    let _e155 = rgb;
    rgb = (_e155 * (1f - (_e147 * min((2f * dot(_e148, _e149)), 1f))));
    let _e158 = lens_1[3u];
    if (_e158 > 0f) {
        let _e160 = rgb;
        param_6 = _e160;
        let _e161 = srgbToLinear_u0028_vf3_u003b((&param_6));
        local_1 = _e161;
    } else {
        let _e162 = rgb;
        local_1 = _e162;
    }
    let _e163 = local_1;
    let _e165 = original_1[3u];
    pixel = vec4<f32>(_e163.x, _e163.y, _e163.z, _e165);
    return;
}

@fragment
fn main(@location(3) @interpolate(flat) glow: vec4<f32>, @location(0) @interpolate(flat) colorScale: vec4<f32>, @location(4) @interpolate(flat) grade0_: vec4<f32>, @location(5) @interpolate(flat) grade1_: vec4<f32>, @location(6) @interpolate(flat) grade2_: vec4<f32>, @location(7) @interpolate(flat) grade3_: vec4<f32>, @location(1) texCoord: vec2<f32>, @location(2) @interpolate(flat) lens: vec4<f32>) -> @location(0) vec4<f32> {
    glow_1 = glow;
    colorScale_1 = colorScale;
    grade0_1 = grade0_;
    grade1_1 = grade1_;
    grade2_1 = grade2_;
    grade3_1 = grade3_;
    texCoord_1 = texCoord;
    lens_1 = lens;
    main_1();
    let _e17 = pixel;
    return _e17;
}
