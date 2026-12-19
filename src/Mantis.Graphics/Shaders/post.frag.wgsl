@group(2) @binding(0)
var sceneColorTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneColorSampler: sampler;
@group(2) @binding(2)
var bloomColorTexture: texture_2d<f32>;
@group(2) @binding(3)
var bloomColorSampler: sampler;
var<private> colorScale_1: vec4<f32>;
var<private> glow_1: vec4<f32>;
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
    let _e54 = (*c);
    (*c) = clamp(_e54, vec3(0f), vec3(1f));
    let _e58 = (*c);
    let _e64 = (*c);
    let _e67 = (*c);
    return select(pow(((_e58 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e64 / vec3(12.92f)), (_e67 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn linearToSrgb_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e54 = (*c_1);
    (*c_1) = clamp(_e54, vec3(0f), vec3(1f));
    let _e58 = (*c_1);
    let _e63 = (*c_1);
    let _e65 = (*c_1);
    return select(((pow(_e58, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e63 * 12.92f), (_e65 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn mantisBloom_u0028_vf2_u003b(uv: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e54 = (*uv);
    let _e55 = textureSample(bloomColorTexture, bloomColorSampler, _e54);
    return _e55.xyz;
}

fn mantisGrade_u0028_vf3_u003b_vf2_u003b(original: ptr<function, vec3<f32>>, uv_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var exposure: f32;
    var x: vec3<f32>;
    var param: vec2<f32>;
    var graded: bool;
    var l: f32;
    var mapped: vec3<f32>;
    var param_1: vec3<f32>;

    let _e63 = colorScale_1[3u];
    if (_e63 > 0f) {
        let _e66 = colorScale_1[3u];
        exposure = _e66;
        let _e68 = glow_1[1u];
        if (_e68 > 0f) {
            let _e70 = textureLoad(exposureMapTexture, vec2<i32>(0i, 0i), 0i);
            let _e73 = exposure;
            exposure = (_e73 * exp2(_e70.x));
        }
        let _e75 = (*original);
        let _e77 = exposure;
        x = (max(_e75, vec3<f32>(0f, 0f, 0f)) * _e77);
        let _e80 = glow_1[0u];
        if (_e80 > 0f) {
            let _e82 = (*uv_1);
            param = _e82;
            let _e83 = mantisBloom_u0028_vf2_u003b((&param));
            let _e85 = glow_1[0u];
            let _e87 = x;
            x = (_e87 + (_e83 * _e85));
        }
        let _e89 = grade0_1;
        let _e90 = grade1_1;
        let _e91 = grade2_1;
        let _e92 = grade3_1;
        graded = (array<vec4<f32>, 4>(_e89, _e90, _e91, _e92)[2].w > 0f);
        let _e97 = graded;
        if _e97 {
            let _e98 = grade0_1;
            let _e99 = grade1_1;
            let _e100 = grade2_1;
            let _e101 = grade3_1;
            let _e105 = x;
            x = (_e105 * array<vec4<f32>, 4>(_e98, _e99, _e100, _e101)[0].xyz);
            let _e107 = x;
            let _e111 = grade0_1;
            let _e112 = grade1_1;
            let _e113 = grade2_1;
            let _e114 = grade3_1;
            x = (pow((max(_e107, vec3<f32>(0.0000000001f, 0.0000000001f, 0.0000000001f)) / vec3(0.18f)), vec3(array<vec4<f32>, 4>(_e111, _e112, _e113, _e114)[0].w)) * 0.18f);
            let _e121 = x;
            l = dot(_e121, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
            let _e123 = l;
            let _e125 = x;
            let _e126 = l;
            let _e129 = grade0_1;
            let _e130 = grade1_1;
            let _e131 = grade2_1;
            let _e132 = grade3_1;
            x = max((vec3(_e123) + ((_e125 - vec3(_e126)) * array<vec4<f32>, 4>(_e129, _e130, _e131, _e132)[1].w)), vec3<f32>(0f, 0f, 0f));
        }
        let _e139 = x;
        let _e140 = x;
        let _e145 = x;
        let _e146 = x;
        mapped = clamp(((_e139 * ((_e140 * 2.51f) + vec3(0.03f))) / ((_e145 * ((_e146 * 2.43f) + vec3(0.59f))) + vec3(0.14f))), vec3(0f), vec3(1f));
        let _e157 = graded;
        if _e157 {
            let _e158 = mapped;
            let _e159 = grade0_1;
            let _e160 = grade1_1;
            let _e161 = grade2_1;
            let _e162 = grade3_1;
            let _e167 = grade0_1;
            let _e168 = grade1_1;
            let _e169 = grade2_1;
            let _e170 = grade3_1;
            let _e174 = mapped;
            mapped = clamp(((_e158 * array<vec4<f32>, 4>(_e159, _e160, _e161, _e162)[3].xyz) + (array<vec4<f32>, 4>(_e167, _e168, _e169, _e170)[1].xyz * (vec3(1f) - _e174))), vec3(0f), vec3(1f));
            let _e182 = mapped;
            let _e183 = grade0_1;
            let _e184 = grade1_1;
            let _e185 = grade2_1;
            let _e186 = grade3_1;
            mapped = pow(_e182, (vec3(1f) / array<vec4<f32>, 4>(_e183, _e184, _e185, _e186)[2].xyz));
        }
        let _e193 = mapped;
        let _e194 = colorScale_1;
        param_1 = (_e193 * _e194.xyz);
        let _e197 = linearToSrgb_u0028_vf3_u003b((&param_1));
        return _e197;
    }
    let _e198 = (*original);
    let _e199 = colorScale_1;
    return (_e198 * _e199.xyz);
}

fn mantisTexel_u0028_vi2_u003b(p: ptr<function, vec2<i32>>) -> vec4<f32> {
    let _e54 = (*p);
    let _e55 = textureLoad(sceneColorTexture, _e54, 0i);
    return _e55;
}

fn main_1() {
    var size: vec2<i32>;
    var position: vec2<i32>;
    var blockSize: f32;
    var local: f32;
    var block: vec2<f32>;
    var source: vec2<i32>;
    var original_1: vec4<f32>;
    var param_2: vec2<i32>;
    var rgb: vec3<f32>;
    var param_3: vec3<f32>;
    var param_4: vec2<f32>;
    var offset: vec2<f32>;
    var local_1: vec3<f32>;
    var param_5: vec3<f32>;

    let _e67 = textureDimensions(sceneColorTexture, 0i);
    size = vec2<i32>(_e67);
    let _e69 = texCoord_1;
    let _e70 = size;
    let _e74 = size;
    position = min(vec2<i32>((_e69 * vec2<f32>(_e70))), (_e74 - vec2(1i)));
    let _e79 = lens_1[0u];
    if (_e79 < 0f) {
        let _e82 = size[1u];
        let _e85 = lens_1[0u];
        local = max((f32(_e82) / -(_e85)), 1f);
    } else {
        let _e90 = lens_1[0u];
        local = max(_e90, 1f);
    }
    let _e92 = local;
    blockSize = _e92;
    let _e93 = position;
    let _e97 = blockSize;
    block = floor(((vec2<f32>(_e93) + vec2(0.5f)) / vec2(_e97)));
    let _e101 = block;
    let _e104 = blockSize;
    let _e107 = size;
    source = min(vec2<i32>(((_e101 + vec2(0.5f)) * _e104)), (_e107 - vec2(1i)));
    let _e111 = source;
    param_2 = _e111;
    let _e112 = mantisTexel_u0028_vi2_u003b((&param_2));
    original_1 = _e112;
    let _e113 = source;
    let _e117 = size;
    let _e120 = original_1;
    param_3 = _e120.xyz;
    param_4 = ((vec2<f32>(_e113) + vec2(0.5f)) / vec2<f32>(_e117));
    let _e122 = mantisGrade_u0028_vf3_u003b_vf2_u003b((&param_3), (&param_4));
    rgb = _e122;
    let _e124 = block[1u];
    if ((i32(_e124) & 1i) == 1i) {
        let _e129 = lens_1[1u];
        let _e131 = rgb;
        rgb = (_e131 * (1f - _e129));
    }
    let _e133 = position;
    let _e137 = size;
    offset = (((vec2<f32>(_e133) + vec2(0.5f)) / vec2<f32>(_e137)) - vec2(0.5f));
    let _e143 = lens_1[2u];
    let _e144 = offset;
    let _e145 = offset;
    let _e151 = rgb;
    rgb = (_e151 * (1f - (_e143 * min((2f * dot(_e144, _e145)), 1f))));
    let _e154 = lens_1[3u];
    if (_e154 > 0f) {
        let _e156 = rgb;
        param_5 = _e156;
        let _e157 = srgbToLinear_u0028_vf3_u003b((&param_5));
        local_1 = _e157;
    } else {
        let _e158 = rgb;
        local_1 = _e158;
    }
    let _e159 = local_1;
    let _e161 = original_1[3u];
    pixel = vec4<f32>(_e159.x, _e159.y, _e159.z, _e161);
    return;
}

@fragment
fn main(@location(0) @interpolate(flat) colorScale: vec4<f32>, @location(3) @interpolate(flat) glow: vec4<f32>, @location(4) @interpolate(flat) grade0_: vec4<f32>, @location(5) @interpolate(flat) grade1_: vec4<f32>, @location(6) @interpolate(flat) grade2_: vec4<f32>, @location(7) @interpolate(flat) grade3_: vec4<f32>, @location(1) texCoord: vec2<f32>, @location(2) @interpolate(flat) lens: vec4<f32>) -> @location(0) vec4<f32> {
    colorScale_1 = colorScale;
    glow_1 = glow;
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
