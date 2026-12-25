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
    let _e60 = (*c);
    (*c) = clamp(_e60, vec3(0f), vec3(1f));
    let _e64 = (*c);
    let _e70 = (*c);
    let _e73 = (*c);
    return select(pow(((_e64 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e70 / vec3(12.92f)), (_e73 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn linearToSrgb_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e60 = (*c_1);
    let _e62 = glow_1[2u];
    (*c_1) = clamp(_e60, vec3(0f), vec3(max(_e62, 1f)));
    let _e67 = (*c_1);
    let _e72 = (*c_1);
    let _e74 = (*c_1);
    return select(((pow(_e67, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e72 * 12.92f), (_e74 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn toneMap_u0028_vf3_u003b(x: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mapped: vec3<f32>;
    var room: f32;
    var t: vec3<f32>;

    let _e63 = (*x);
    let _e64 = (*x);
    let _e69 = (*x);
    let _e70 = (*x);
    mapped = clamp(((_e63 * ((_e64 * 2.51f) + vec3(0.03f))) / ((_e69 * ((_e70 * 2.43f) + vec3(0.59f))) + vec3(0.14f))), vec3(0f), vec3(1f));
    let _e82 = glow_1[2u];
    if (_e82 <= 1f) {
        let _e84 = mapped;
        return _e84;
    }
    let _e86 = glow_1[2u];
    room = (_e86 - 0.6163069f);
    let _e88 = (*x);
    let _e93 = room;
    t = ((max((_e88 - vec3(0.5f)), vec3<f32>(0f, 0f, 0f)) * 0.651082f) / vec3(_e93));
    let _e96 = mapped;
    let _e97 = mapped;
    let _e98 = room;
    let _e99 = t;
    let _e101 = t;
    let _e107 = (*x);
    return max(_e96, select(_e97, (vec3(0.6163069f) + ((_e99 * _e98) / (vec3(1f) + _e101))), (_e107 > vec3<f32>(0.5f, 0.5f, 0.5f))));
}

fn mantisBloom_u0028_vf2_u003b(uv: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e60 = (*uv);
    let _e61 = textureSample(bloomColorTexture, bloomColorSampler, _e60);
    return _e61.xyz;
}

fn mantisGrade_u0028_vf3_u003b_vf2_u003b(original: ptr<function, vec3<f32>>, uv_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var exposure: f32;
    var x_1: vec3<f32>;
    var param: vec2<f32>;
    var graded: bool;
    var l: f32;
    var mapped_1: vec3<f32>;
    var param_1: vec3<f32>;
    var strongest: f32;
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;
    var phi_317_: bool;

    let _e72 = colorScale_1[3u];
    if (_e72 > 0f) {
        let _e75 = colorScale_1[3u];
        exposure = _e75;
        let _e77 = glow_1[1u];
        if (_e77 > 0f) {
            let _e79 = textureLoad(exposureMapTexture, vec2<i32>(0i, 0i), 0i);
            let _e82 = exposure;
            exposure = (_e82 * exp2(_e79.x));
        }
        let _e84 = (*original);
        let _e86 = exposure;
        x_1 = (max(_e84, vec3<f32>(0f, 0f, 0f)) * _e86);
        let _e89 = glow_1[0u];
        if (_e89 > 0f) {
            let _e91 = (*uv_1);
            param = _e91;
            let _e92 = mantisBloom_u0028_vf2_u003b((&param));
            let _e94 = glow_1[0u];
            let _e96 = x_1;
            x_1 = (_e96 + (_e92 * _e94));
        }
        let _e98 = grade0_1;
        let _e99 = grade1_1;
        let _e100 = grade2_1;
        let _e101 = grade3_1;
        graded = (array<vec4<f32>, 4>(_e98, _e99, _e100, _e101)[2].w > 0f);
        let _e106 = graded;
        if _e106 {
            let _e107 = grade0_1;
            let _e108 = grade1_1;
            let _e109 = grade2_1;
            let _e110 = grade3_1;
            let _e114 = x_1;
            x_1 = (_e114 * array<vec4<f32>, 4>(_e107, _e108, _e109, _e110)[0].xyz);
            let _e116 = x_1;
            let _e120 = grade0_1;
            let _e121 = grade1_1;
            let _e122 = grade2_1;
            let _e123 = grade3_1;
            x_1 = (pow((max(_e116, vec3<f32>(0.0000000001f, 0.0000000001f, 0.0000000001f)) / vec3(0.18f)), vec3(array<vec4<f32>, 4>(_e120, _e121, _e122, _e123)[0].w)) * 0.18f);
            let _e130 = x_1;
            l = dot(_e130, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
            let _e132 = l;
            let _e134 = x_1;
            let _e135 = l;
            let _e138 = grade0_1;
            let _e139 = grade1_1;
            let _e140 = grade2_1;
            let _e141 = grade3_1;
            x_1 = max((vec3(_e132) + ((_e134 - vec3(_e135)) * array<vec4<f32>, 4>(_e138, _e139, _e140, _e141)[1].w)), vec3<f32>(0f, 0f, 0f));
        }
        let _e148 = x_1;
        param_1 = _e148;
        let _e149 = toneMap_u0028_vf3_u003b((&param_1));
        mapped_1 = _e149;
        let _e150 = graded;
        phi_317_ = _e150;
        if _e150 {
            let _e151 = grade0_1;
            let _e152 = grade1_1;
            let _e153 = grade2_1;
            let _e154 = grade3_1;
            phi_317_ = (array<vec4<f32>, 4>(_e151, _e152, _e153, _e154)[3].w > 0f);
        }
        let _e160 = phi_317_;
        if _e160 {
            let _e162 = x_1[0u];
            let _e164 = x_1[1u];
            let _e167 = x_1[2u];
            strongest = max(max(_e162, _e164), max(_e167, 0.000001f));
            let _e170 = mapped_1;
            let _e171 = x_1;
            let _e172 = strongest;
            param_2 = vec3(_e172);
            let _e174 = toneMap_u0028_vf3_u003b((&param_2));
            let _e176 = strongest;
            let _e179 = grade0_1;
            let _e180 = grade1_1;
            let _e181 = grade2_1;
            let _e182 = grade3_1;
            let _e186 = strongest;
            mapped_1 = mix(_e170, (_e171 * (_e174.x / _e176)), vec3((array<vec4<f32>, 4>(_e179, _e180, _e181, _e182)[3].w * (1f - smoothstep(0.05f, 0.5f, _e186)))));
        }
        let _e192 = graded;
        if _e192 {
            let _e193 = mapped_1;
            let _e194 = grade0_1;
            let _e195 = grade1_1;
            let _e196 = grade2_1;
            let _e197 = grade3_1;
            let _e202 = grade0_1;
            let _e203 = grade1_1;
            let _e204 = grade2_1;
            let _e205 = grade3_1;
            let _e209 = mapped_1;
            let _e217 = glow_1[2u];
            mapped_1 = clamp(((_e193 * array<vec4<f32>, 4>(_e194, _e195, _e196, _e197)[3].xyz) + (array<vec4<f32>, 4>(_e202, _e203, _e204, _e205)[1].xyz * max((vec3(1f) - _e209), vec3(0f)))), vec3(0f), vec3(max(_e217, 1f)));
            let _e222 = mapped_1;
            let _e223 = grade0_1;
            let _e224 = grade1_1;
            let _e225 = grade2_1;
            let _e226 = grade3_1;
            let _e233 = mapped_1;
            let _e234 = mapped_1;
            mapped_1 = select(pow(_e222, (vec3(1f) / array<vec4<f32>, 4>(_e223, _e224, _e225, _e226)[2].xyz)), _e233, (_e234 > vec3<f32>(1f, 1f, 1f)));
        }
        let _e237 = mapped_1;
        let _e238 = colorScale_1;
        param_3 = (_e237 * _e238.xyz);
        let _e241 = linearToSrgb_u0028_vf3_u003b((&param_3));
        return _e241;
    }
    let _e242 = (*original);
    let _e243 = colorScale_1;
    return (_e242 * _e243.xyz);
}

fn mantisTexel_u0028_vi2_u003b(p: ptr<function, vec2<i32>>) -> vec4<f32> {
    let _e60 = (*p);
    let _e61 = textureLoad(sceneColorTexture, _e60, 0i);
    return _e61;
}

fn main_1() {
    var size: vec2<i32>;
    var position: vec2<i32>;
    var blockSize: f32;
    var local: f32;
    var block: vec2<f32>;
    var source: vec2<i32>;
    var original_1: vec4<f32>;
    var param_4: vec2<i32>;
    var rgb: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec2<f32>;
    var offset: vec2<f32>;
    var local_1: vec3<f32>;
    var param_7: vec3<f32>;

    let _e73 = textureDimensions(sceneColorTexture, 0i);
    size = vec2<i32>(_e73);
    let _e75 = texCoord_1;
    let _e76 = size;
    let _e80 = size;
    position = min(vec2<i32>((_e75 * vec2<f32>(_e76))), (_e80 - vec2(1i)));
    let _e85 = lens_1[0u];
    if (_e85 < 0f) {
        let _e88 = size[1u];
        let _e91 = lens_1[0u];
        local = max((f32(_e88) / -(_e91)), 1f);
    } else {
        let _e96 = lens_1[0u];
        local = max(_e96, 1f);
    }
    let _e98 = local;
    blockSize = _e98;
    let _e99 = position;
    let _e103 = blockSize;
    block = floor(((vec2<f32>(_e99) + vec2(0.5f)) / vec2(_e103)));
    let _e107 = block;
    let _e110 = blockSize;
    let _e113 = size;
    source = min(vec2<i32>(((_e107 + vec2(0.5f)) * _e110)), (_e113 - vec2(1i)));
    let _e117 = source;
    param_4 = _e117;
    let _e118 = mantisTexel_u0028_vi2_u003b((&param_4));
    original_1 = _e118;
    let _e119 = source;
    let _e123 = size;
    let _e126 = original_1;
    param_5 = _e126.xyz;
    param_6 = ((vec2<f32>(_e119) + vec2(0.5f)) / vec2<f32>(_e123));
    let _e128 = mantisGrade_u0028_vf3_u003b_vf2_u003b((&param_5), (&param_6));
    rgb = _e128;
    let _e130 = block[1u];
    if ((i32(_e130) & 1i) == 1i) {
        let _e135 = lens_1[1u];
        let _e137 = rgb;
        rgb = (_e137 * (1f - _e135));
    }
    let _e139 = position;
    let _e143 = size;
    offset = (((vec2<f32>(_e139) + vec2(0.5f)) / vec2<f32>(_e143)) - vec2(0.5f));
    let _e149 = lens_1[2u];
    let _e150 = offset;
    let _e151 = offset;
    let _e157 = rgb;
    rgb = (_e157 * (1f - (_e149 * min((2f * dot(_e150, _e151)), 1f))));
    let _e160 = lens_1[3u];
    if (_e160 > 0f) {
        let _e162 = rgb;
        param_7 = _e162;
        let _e163 = srgbToLinear_u0028_vf3_u003b((&param_7));
        local_1 = _e163;
    } else {
        let _e164 = rgb;
        local_1 = _e164;
    }
    let _e165 = local_1;
    let _e167 = original_1[3u];
    pixel = vec4<f32>(_e165.x, _e165.y, _e165.z, _e167);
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
