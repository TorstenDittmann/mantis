struct Occlusion {
    occlusionMatrices: array<mat4x4<f32>, 2>,
    occlusionData: array<vec4<f32>, 2>,
}

@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: Occlusion;
@group(2) @binding(2)
var rawOcclusionTexture: texture_2d<f32>;
@group(2) @binding(3)
var rawOcclusionSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn size_u0028_() -> vec2<i32> {
    let _e100 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e100);
}

fn toUV_u0028_vf2_u003b(ndc: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv: vec2<f32>;

    let _e102 = (*ndc);
    uv = ((_e102 * 0.5f) + vec2(0.5f));
    let _e107 = uv[1u];
    uv[1u] = (1f - _e107);
    let _e110 = uv;
    return _e110;
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth: ptr<function, f32>) -> vec3<f32> {
    var uv_1: vec2<f32>;
    var ndc_1: vec2<f32>;
    var h: vec4<f32>;

    let _e105 = (*p);
    let _e109 = size_u0028_();
    uv_1 = ((vec2<f32>(_e105) + vec2(0.5f)) / vec2<f32>(_e109));
    let _e112 = uv_1;
    ndc_1 = ((_e112 * 2f) - vec2(1f));
    let _e117 = ndc_1[1u];
    ndc_1[1u] = -(_e117);
    let _e122 = unnamed.occlusionMatrices[1i];
    let _e123 = ndc_1;
    let _e124 = (*depth);
    h = (_e122 * vec4<f32>(_e123.x, _e123.y, _e124, 1f));
    let _e129 = h;
    let _e132 = h[3u];
    return (_e129.xyz / vec3(_e132));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e101 = (*p_1);
    let _e102 = size_u0028_();
    let _e106 = textureLoad(sceneDepthTexture, clamp(_e101, vec2<i32>(0i, 0i), (_e102 - vec2(1i))), 0i);
    return _e106.x;
}

fn reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b(p_2: ptr<function, vec2<i32>>, center: ptr<function, vec3<f32>>, eye: ptr<function, vec3<f32>>) -> vec3<f32> {
    var left: vec3<f32>;
    var param: vec2<i32>;
    var param_1: vec2<i32>;
    var param_2: f32;
    var right: vec3<f32>;
    var param_3: vec2<i32>;
    var param_4: vec2<i32>;
    var param_5: f32;
    var down: vec3<f32>;
    var param_6: vec2<i32>;
    var param_7: vec2<i32>;
    var param_8: f32;
    var up: vec3<f32>;
    var param_9: vec2<i32>;
    var param_10: vec2<i32>;
    var param_11: f32;
    var dx: vec3<f32>;
    var local: vec3<f32>;
    var dy: vec3<f32>;
    var local_1: vec3<f32>;
    var n: vec3<f32>;
    var len: f32;
    var local_2: vec3<f32>;
    var local_3: vec3<f32>;

    let _e127 = (*p_2);
    let _e129 = (*p_2);
    param = (_e129 - vec2<i32>(1i, 0i));
    let _e131 = depthAt_u0028_vi2_u003b((&param));
    param_1 = (_e127 - vec2<i32>(1i, 0i));
    param_2 = _e131;
    let _e132 = positionAt_u0028_vi2_u003b_f1_u003b((&param_1), (&param_2));
    left = _e132;
    let _e133 = (*p_2);
    let _e135 = (*p_2);
    param_3 = (_e135 + vec2<i32>(1i, 0i));
    let _e137 = depthAt_u0028_vi2_u003b((&param_3));
    param_4 = (_e133 + vec2<i32>(1i, 0i));
    param_5 = _e137;
    let _e138 = positionAt_u0028_vi2_u003b_f1_u003b((&param_4), (&param_5));
    right = _e138;
    let _e139 = (*p_2);
    let _e141 = (*p_2);
    param_6 = (_e141 - vec2<i32>(0i, 1i));
    let _e143 = depthAt_u0028_vi2_u003b((&param_6));
    param_7 = (_e139 - vec2<i32>(0i, 1i));
    param_8 = _e143;
    let _e144 = positionAt_u0028_vi2_u003b_f1_u003b((&param_7), (&param_8));
    down = _e144;
    let _e145 = (*p_2);
    let _e147 = (*p_2);
    param_9 = (_e147 + vec2<i32>(0i, 1i));
    let _e149 = depthAt_u0028_vi2_u003b((&param_9));
    param_10 = (_e145 + vec2<i32>(0i, 1i));
    param_11 = _e149;
    let _e150 = positionAt_u0028_vi2_u003b_f1_u003b((&param_10), (&param_11));
    up = _e150;
    let _e151 = right;
    let _e152 = (*center);
    let _e154 = (*center);
    let _e155 = left;
    if (distance(_e151, _e152) < distance(_e154, _e155)) {
        let _e158 = right;
        let _e159 = (*center);
        local = (_e158 - _e159);
    } else {
        let _e161 = (*center);
        let _e162 = left;
        local = (_e161 - _e162);
    }
    let _e164 = local;
    dx = _e164;
    let _e165 = up;
    let _e166 = (*center);
    let _e168 = (*center);
    let _e169 = down;
    if (distance(_e165, _e166) < distance(_e168, _e169)) {
        let _e172 = up;
        let _e173 = (*center);
        local_1 = (_e172 - _e173);
    } else {
        let _e175 = (*center);
        let _e176 = down;
        local_1 = (_e175 - _e176);
    }
    let _e178 = local_1;
    dy = _e178;
    let _e179 = dx;
    let _e180 = dy;
    n = cross(_e179, _e180);
    let _e182 = n;
    len = length(_e182);
    let _e184 = len;
    if (_e184 > 0.000000000001f) {
        let _e186 = n;
        let _e187 = len;
        local_2 = (_e186 / vec3(_e187));
    } else {
        local_2 = vec3<f32>(0f, 1f, 0f);
    }
    let _e190 = local_2;
    n = _e190;
    let _e191 = n;
    let _e192 = (*eye);
    let _e193 = (*center);
    if (dot(_e191, (_e192 - _e193)) < 0f) {
        let _e197 = n;
        local_3 = -(_e197);
    } else {
        let _e199 = n;
        local_3 = _e199;
    }
    let _e200 = local_3;
    return _e200;
}

fn trace_u0028_vi2_u003b(p_3: ptr<function, vec2<i32>>) -> f32 {
    var depth_1: f32;
    var param_12: vec2<i32>;
    var eye_1: vec3<f32>;
    var center_1: vec3<f32>;
    var param_13: vec2<i32>;
    var param_14: f32;
    var n_1: vec3<f32>;
    var param_15: vec2<i32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var angle: f32;
    var helper: vec3<f32>;
    var t0_: vec3<f32>;
    var b0_: vec3<f32>;
    var t: vec3<f32>;
    var b: vec3<f32>;
    var radius: f32;
    var samples: i32;
    var occluded: f32;
    var origin: vec3<f32>;
    var centerDistance: f32;
    var i: i32;
    var k: vec3<f32>;
    var indexable: array<vec3<f32>, 16>;
    var s: vec3<f32>;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var q: vec2<i32>;
    var param_18: vec2<f32>;
    var d: f32;
    var param_19: vec2<i32>;
    var surface: vec3<f32>;
    var param_20: vec2<i32>;
    var param_21: f32;
    var hidden: f32;
    var range: f32;
    var local_4: f32;
    var ao: f32;

    let _e139 = (*p_3);
    param_12 = _e139;
    let _e140 = depthAt_u0028_vi2_u003b((&param_12));
    depth_1 = _e140;
    let _e141 = depth_1;
    if (_e141 >= 0.9999998f) {
        return 1f;
    }
    let _e145 = unnamed.occlusionData[1i];
    eye_1 = _e145.xyz;
    let _e147 = (*p_3);
    param_13 = _e147;
    let _e148 = depth_1;
    param_14 = _e148;
    let _e149 = positionAt_u0028_vi2_u003b_f1_u003b((&param_13), (&param_14));
    center_1 = _e149;
    let _e150 = (*p_3);
    param_15 = _e150;
    let _e151 = center_1;
    param_16 = _e151;
    let _e152 = eye_1;
    param_17 = _e152;
    let _e153 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_15), (&param_16), (&param_17));
    n_1 = _e153;
    let _e155 = (*p_3)[0u];
    let _e158 = (*p_3)[1u];
    angle = (f32(((_e155 & 3i) + (4i * (_e158 & 3i)))) * 0.3926991f);
    let _e165 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e165) < 0.99f)));
    let _e170 = helper;
    let _e171 = n_1;
    t0_ = normalize(cross(_e170, _e171));
    let _e174 = n_1;
    let _e175 = t0_;
    b0_ = cross(_e174, _e175);
    let _e177 = t0_;
    let _e178 = angle;
    let _e181 = b0_;
    let _e182 = angle;
    t = ((_e177 * cos(_e178)) + (_e181 * sin(_e182)));
    let _e186 = n_1;
    let _e187 = t;
    b = cross(_e186, _e187);
    let _e192 = unnamed.occlusionData[0i][0u];
    radius = _e192;
    let _e196 = unnamed.occlusionData[0i][2u];
    samples = i32(_e196);
    occluded = 0f;
    let _e198 = center_1;
    let _e199 = n_1;
    let _e200 = radius;
    origin = (_e198 + (_e199 * (0.02f * _e200)));
    let _e204 = eye_1;
    let _e205 = origin;
    centerDistance = distance(_e204, _e205);
    i = 0i;
    loop {
        let _e207 = i;
        if (_e207 < 16i) {
            let _e209 = i;
            let _e210 = samples;
            if (_e209 >= _e210) {
                break;
            }
            let _e212 = i;
            indexable = array<vec3<f32>, 16>(vec3<f32>(0.0237f, 0f, 0.1008f), vec3<f32>(0.3022f, 0.1104f, 0.211f), vec3<f32>(-0.1743f, -0.0308f, 0.0631f), vec3<f32>(-0.3897f, -0.2258f, 0.5282f), vec3<f32>(0.0112f, -0.1276f, 0.0302f), vec3<f32>(0.1683f, -0.3597f, 0.344f), vec3<f32>(-0.0634f, 0.2358f, 0.1204f), vec3<f32>(-0.2552f, 0.363f, 0.7727f), vec3<f32>(-0.0672f, 0.0615f, 0.0686f), vec3<f32>(-0.4108f, 0.1696f, 0.0797f), vec3<f32>(0.111f, -0.0706f, 0.1844f), vec3<f32>(0.7099f, -0.1561f, 0.307f), vec3<f32>(0.0672f, 0.0876f, 0.1106f), vec3<f32>(0.174f, 0.5548f, 0.1715f), vec3<f32>(-0.0586f, -0.1128f, 0.2991f), vec3<f32>(-0.1116f, -0.8615f, 0.4953f));
            let _e214 = indexable[_e212];
            k = _e214;
            let _e215 = origin;
            let _e216 = t;
            let _e218 = k[0u];
            let _e220 = b;
            let _e222 = k[1u];
            let _e225 = n_1;
            let _e227 = k[2u];
            let _e230 = radius;
            s = (_e215 + ((((_e216 * _e218) + (_e220 * _e222)) + (_e225 * _e227)) * _e230));
            let _e235 = unnamed.occlusionMatrices[0i];
            let _e236 = s;
            clip = (_e235 * vec4<f32>(_e236.x, _e236.y, _e236.z, 1f));
            let _e243 = clip[3u];
            if (_e243 <= 0f) {
                continue;
            }
            let _e245 = clip;
            let _e248 = clip[3u];
            ndc_2 = (_e245.xyz / vec3(_e248));
            let _e251 = ndc_2;
            if any((abs(_e251.xy) > vec2<f32>(1f, 1f))) {
                continue;
            }
            let _e256 = ndc_2;
            param_18 = _e256.xy;
            let _e258 = toUV_u0028_vf2_u003b((&param_18));
            let _e259 = size_u0028_();
            q = vec2<i32>(floor((_e258 * vec2<f32>(_e259))));
            let _e264 = q;
            param_19 = _e264;
            let _e265 = depthAt_u0028_vi2_u003b((&param_19));
            d = _e265;
            let _e266 = d;
            if (_e266 >= 0.9999998f) {
                continue;
            }
            let _e268 = q;
            param_20 = _e268;
            let _e269 = d;
            param_21 = _e269;
            let _e270 = positionAt_u0028_vi2_u003b_f1_u003b((&param_20), (&param_21));
            surface = _e270;
            let _e271 = eye_1;
            let _e272 = s;
            let _e274 = eye_1;
            let _e275 = surface;
            hidden = (distance(_e271, _e272) - distance(_e274, _e275));
            let _e278 = hidden;
            let _e279 = radius;
            if (_e278 > (0.02f * _e279)) {
                let _e282 = surface;
                let _e283 = center_1;
                range = distance(_e282, _e283);
                let _e285 = range;
                let _e286 = radius;
                if (_e285 <= _e286) {
                    local_4 = 1f;
                } else {
                    let _e288 = range;
                    let _e289 = radius;
                    local_4 = clamp((2f - (_e288 / _e289)), 0f, 1f);
                }
                let _e293 = local_4;
                let _e294 = occluded;
                occluded = (_e294 + _e293);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e296 = i;
            i = (_e296 + 1i);
        }
    }
    let _e298 = occluded;
    let _e299 = samples;
    ao = (1f - (_e298 / f32(max(_e299, 1i))));
    let _e307 = unnamed.occlusionData[0i][1u];
    let _e308 = ao;
    return clamp((1f - (_e307 * (1f - _e308))), 0f, 1f);
}

fn blur_u0028_vi2_u003b(p_4: ptr<function, vec2<i32>>) -> f32 {
    var depth_2: f32;
    var param_22: vec2<i32>;
    var eye_2: vec3<f32>;
    var reference: f32;
    var param_23: vec2<i32>;
    var param_24: f32;
    var sum: f32;
    var weight: f32;
    var y: i32;
    var x: i32;
    var q_1: vec2<i32>;
    var d_1: f32;
    var param_25: vec2<i32>;
    var range_1: f32;
    var param_26: vec2<i32>;
    var param_27: f32;
    var local_5: f32;

    let _e118 = (*p_4);
    param_22 = _e118;
    let _e119 = depthAt_u0028_vi2_u003b((&param_22));
    depth_2 = _e119;
    let _e120 = depth_2;
    if (_e120 >= 0.9999998f) {
        return 1f;
    }
    let _e124 = unnamed.occlusionData[1i];
    eye_2 = _e124.xyz;
    let _e126 = eye_2;
    let _e127 = (*p_4);
    param_23 = _e127;
    let _e128 = depth_2;
    param_24 = _e128;
    let _e129 = positionAt_u0028_vi2_u003b_f1_u003b((&param_23), (&param_24));
    reference = distance(_e126, _e129);
    sum = 0f;
    weight = 0f;
    y = -2i;
    loop {
        let _e131 = y;
        if (_e131 < 2i) {
            x = -2i;
            loop {
                let _e133 = x;
                if (_e133 < 2i) {
                    let _e135 = (*p_4);
                    let _e136 = x;
                    let _e137 = y;
                    let _e140 = size_u0028_();
                    q_1 = clamp((_e135 + vec2<i32>(_e136, _e137)), vec2<i32>(0i, 0i), (_e140 - vec2(1i)));
                    let _e144 = q_1;
                    param_25 = _e144;
                    let _e145 = depthAt_u0028_vi2_u003b((&param_25));
                    d_1 = _e145;
                    let _e146 = d_1;
                    if (_e146 >= 0.9999998f) {
                        continue;
                    }
                    let _e148 = eye_2;
                    let _e149 = q_1;
                    param_26 = _e149;
                    let _e150 = d_1;
                    param_27 = _e150;
                    let _e151 = positionAt_u0028_vi2_u003b_f1_u003b((&param_26), (&param_27));
                    range_1 = distance(_e148, _e151);
                    let _e153 = range_1;
                    let _e154 = reference;
                    let _e157 = reference;
                    if (abs((_e153 - _e154)) > ((0.05f * _e157) + 0.02f)) {
                        continue;
                    }
                    let _e161 = q_1;
                    let _e162 = textureLoad(rawOcclusionTexture, _e161, 0i);
                    let _e164 = sum;
                    sum = (_e164 + _e162.x);
                    let _e166 = weight;
                    weight = (_e166 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e168 = x;
                    x = (_e168 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e170 = y;
            y = (_e170 + 1i);
        }
    }
    let _e172 = weight;
    if (_e172 > 0f) {
        let _e174 = sum;
        let _e175 = weight;
        local_5 = (_e174 / _e175);
    } else {
        let _e177 = (*p_4);
        let _e178 = textureLoad(rawOcclusionTexture, _e177, 0i);
        local_5 = _e178.x;
    }
    let _e180 = local_5;
    return _e180;
}

fn main_1() {
    var p_5: vec2<i32>;
    var ao_1: f32;
    var local_6: f32;
    var param_28: vec2<i32>;
    var param_29: vec2<i32>;

    let _e105 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e105.xy);
    let _e111 = unnamed.occlusionData[0i][3u];
    if (_e111 > 0.5f) {
        let _e113 = p_5;
        param_28 = _e113;
        let _e114 = blur_u0028_vi2_u003b((&param_28));
        local_6 = _e114;
    } else {
        let _e115 = p_5;
        param_29 = _e115;
        let _e116 = trace_u0028_vi2_u003b((&param_29));
        local_6 = _e116;
    }
    let _e117 = local_6;
    ao_1 = _e117;
    let _e118 = ao_1;
    pixel = vec4<f32>(_e118, _e118, _e118, 1f);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
