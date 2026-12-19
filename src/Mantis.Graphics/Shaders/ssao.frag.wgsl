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
    let _e99 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e99);
}

fn toUV_u0028_vf2_u003b(ndc: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv: vec2<f32>;

    let _e101 = (*ndc);
    uv = ((_e101 * 0.5f) + vec2(0.5f));
    let _e106 = uv[1u];
    uv[1u] = (1f - _e106);
    let _e109 = uv;
    return _e109;
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth: ptr<function, f32>) -> vec3<f32> {
    var uv_1: vec2<f32>;
    var ndc_1: vec2<f32>;
    var h: vec4<f32>;

    let _e104 = (*p);
    let _e108 = size_u0028_();
    uv_1 = ((vec2<f32>(_e104) + vec2(0.5f)) / vec2<f32>(_e108));
    let _e111 = uv_1;
    ndc_1 = ((_e111 * 2f) - vec2(1f));
    let _e116 = ndc_1[1u];
    ndc_1[1u] = -(_e116);
    let _e121 = unnamed.occlusionMatrices[1i];
    let _e122 = ndc_1;
    let _e123 = (*depth);
    h = (_e121 * vec4<f32>(_e122.x, _e122.y, _e123, 1f));
    let _e128 = h;
    let _e131 = h[3u];
    return (_e128.xyz / vec3(_e131));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e100 = (*p_1);
    let _e101 = size_u0028_();
    let _e105 = textureLoad(sceneDepthTexture, clamp(_e100, vec2<i32>(0i, 0i), (_e101 - vec2(1i))), 0i);
    return _e105.x;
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

    let _e126 = (*p_2);
    let _e128 = (*p_2);
    param = (_e128 - vec2<i32>(1i, 0i));
    let _e130 = depthAt_u0028_vi2_u003b((&param));
    param_1 = (_e126 - vec2<i32>(1i, 0i));
    param_2 = _e130;
    let _e131 = positionAt_u0028_vi2_u003b_f1_u003b((&param_1), (&param_2));
    left = _e131;
    let _e132 = (*p_2);
    let _e134 = (*p_2);
    param_3 = (_e134 + vec2<i32>(1i, 0i));
    let _e136 = depthAt_u0028_vi2_u003b((&param_3));
    param_4 = (_e132 + vec2<i32>(1i, 0i));
    param_5 = _e136;
    let _e137 = positionAt_u0028_vi2_u003b_f1_u003b((&param_4), (&param_5));
    right = _e137;
    let _e138 = (*p_2);
    let _e140 = (*p_2);
    param_6 = (_e140 - vec2<i32>(0i, 1i));
    let _e142 = depthAt_u0028_vi2_u003b((&param_6));
    param_7 = (_e138 - vec2<i32>(0i, 1i));
    param_8 = _e142;
    let _e143 = positionAt_u0028_vi2_u003b_f1_u003b((&param_7), (&param_8));
    down = _e143;
    let _e144 = (*p_2);
    let _e146 = (*p_2);
    param_9 = (_e146 + vec2<i32>(0i, 1i));
    let _e148 = depthAt_u0028_vi2_u003b((&param_9));
    param_10 = (_e144 + vec2<i32>(0i, 1i));
    param_11 = _e148;
    let _e149 = positionAt_u0028_vi2_u003b_f1_u003b((&param_10), (&param_11));
    up = _e149;
    let _e150 = right;
    let _e151 = (*center);
    let _e153 = (*center);
    let _e154 = left;
    if (distance(_e150, _e151) < distance(_e153, _e154)) {
        let _e157 = right;
        let _e158 = (*center);
        local = (_e157 - _e158);
    } else {
        let _e160 = (*center);
        let _e161 = left;
        local = (_e160 - _e161);
    }
    let _e163 = local;
    dx = _e163;
    let _e164 = up;
    let _e165 = (*center);
    let _e167 = (*center);
    let _e168 = down;
    if (distance(_e164, _e165) < distance(_e167, _e168)) {
        let _e171 = up;
        let _e172 = (*center);
        local_1 = (_e171 - _e172);
    } else {
        let _e174 = (*center);
        let _e175 = down;
        local_1 = (_e174 - _e175);
    }
    let _e177 = local_1;
    dy = _e177;
    let _e178 = dx;
    let _e179 = dy;
    n = cross(_e178, _e179);
    let _e181 = n;
    len = length(_e181);
    let _e183 = len;
    if (_e183 > 0.000000000001f) {
        let _e185 = n;
        let _e186 = len;
        local_2 = (_e185 / vec3(_e186));
    } else {
        local_2 = vec3<f32>(0f, 1f, 0f);
    }
    let _e189 = local_2;
    n = _e189;
    let _e190 = n;
    let _e191 = (*eye);
    let _e192 = (*center);
    if (dot(_e190, (_e191 - _e192)) < 0f) {
        let _e196 = n;
        local_3 = -(_e196);
    } else {
        let _e198 = n;
        local_3 = _e198;
    }
    let _e199 = local_3;
    return _e199;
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

    let _e138 = (*p_3);
    param_12 = _e138;
    let _e139 = depthAt_u0028_vi2_u003b((&param_12));
    depth_1 = _e139;
    let _e140 = depth_1;
    if (_e140 >= 1f) {
        return 1f;
    }
    let _e144 = unnamed.occlusionData[1i];
    eye_1 = _e144.xyz;
    let _e146 = (*p_3);
    param_13 = _e146;
    let _e147 = depth_1;
    param_14 = _e147;
    let _e148 = positionAt_u0028_vi2_u003b_f1_u003b((&param_13), (&param_14));
    center_1 = _e148;
    let _e149 = (*p_3);
    param_15 = _e149;
    let _e150 = center_1;
    param_16 = _e150;
    let _e151 = eye_1;
    param_17 = _e151;
    let _e152 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_15), (&param_16), (&param_17));
    n_1 = _e152;
    let _e154 = (*p_3)[0u];
    let _e157 = (*p_3)[1u];
    angle = (f32(((_e154 & 3i) + (4i * (_e157 & 3i)))) * 0.3926991f);
    let _e164 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e164) < 0.99f)));
    let _e169 = helper;
    let _e170 = n_1;
    t0_ = normalize(cross(_e169, _e170));
    let _e173 = n_1;
    let _e174 = t0_;
    b0_ = cross(_e173, _e174);
    let _e176 = t0_;
    let _e177 = angle;
    let _e180 = b0_;
    let _e181 = angle;
    t = ((_e176 * cos(_e177)) + (_e180 * sin(_e181)));
    let _e185 = n_1;
    let _e186 = t;
    b = cross(_e185, _e186);
    let _e191 = unnamed.occlusionData[0i][0u];
    radius = _e191;
    let _e195 = unnamed.occlusionData[0i][2u];
    samples = i32(_e195);
    occluded = 0f;
    let _e197 = center_1;
    let _e198 = n_1;
    let _e199 = radius;
    origin = (_e197 + (_e198 * (0.02f * _e199)));
    let _e203 = eye_1;
    let _e204 = origin;
    centerDistance = distance(_e203, _e204);
    i = 0i;
    loop {
        let _e206 = i;
        if (_e206 < 16i) {
            let _e208 = i;
            let _e209 = samples;
            if (_e208 >= _e209) {
                break;
            }
            let _e211 = i;
            indexable = array<vec3<f32>, 16>(vec3<f32>(0.0237f, 0f, 0.1008f), vec3<f32>(0.3022f, 0.1104f, 0.211f), vec3<f32>(-0.1743f, -0.0308f, 0.0631f), vec3<f32>(-0.3897f, -0.2258f, 0.5282f), vec3<f32>(0.0112f, -0.1276f, 0.0302f), vec3<f32>(0.1683f, -0.3597f, 0.344f), vec3<f32>(-0.0634f, 0.2358f, 0.1204f), vec3<f32>(-0.2552f, 0.363f, 0.7727f), vec3<f32>(-0.0672f, 0.0615f, 0.0686f), vec3<f32>(-0.4108f, 0.1696f, 0.0797f), vec3<f32>(0.111f, -0.0706f, 0.1844f), vec3<f32>(0.7099f, -0.1561f, 0.307f), vec3<f32>(0.0672f, 0.0876f, 0.1106f), vec3<f32>(0.174f, 0.5548f, 0.1715f), vec3<f32>(-0.0586f, -0.1128f, 0.2991f), vec3<f32>(-0.1116f, -0.8615f, 0.4953f));
            let _e213 = indexable[_e211];
            k = _e213;
            let _e214 = origin;
            let _e215 = t;
            let _e217 = k[0u];
            let _e219 = b;
            let _e221 = k[1u];
            let _e224 = n_1;
            let _e226 = k[2u];
            let _e229 = radius;
            s = (_e214 + ((((_e215 * _e217) + (_e219 * _e221)) + (_e224 * _e226)) * _e229));
            let _e234 = unnamed.occlusionMatrices[0i];
            let _e235 = s;
            clip = (_e234 * vec4<f32>(_e235.x, _e235.y, _e235.z, 1f));
            let _e242 = clip[3u];
            if (_e242 <= 0f) {
                continue;
            }
            let _e244 = clip;
            let _e247 = clip[3u];
            ndc_2 = (_e244.xyz / vec3(_e247));
            let _e250 = ndc_2;
            if any((abs(_e250.xy) > vec2<f32>(1f, 1f))) {
                continue;
            }
            let _e255 = ndc_2;
            param_18 = _e255.xy;
            let _e257 = toUV_u0028_vf2_u003b((&param_18));
            let _e258 = size_u0028_();
            q = vec2<i32>(floor((_e257 * vec2<f32>(_e258))));
            let _e263 = q;
            param_19 = _e263;
            let _e264 = depthAt_u0028_vi2_u003b((&param_19));
            d = _e264;
            let _e265 = d;
            if (_e265 >= 1f) {
                continue;
            }
            let _e267 = q;
            param_20 = _e267;
            let _e268 = d;
            param_21 = _e268;
            let _e269 = positionAt_u0028_vi2_u003b_f1_u003b((&param_20), (&param_21));
            surface = _e269;
            let _e270 = eye_1;
            let _e271 = s;
            let _e273 = eye_1;
            let _e274 = surface;
            hidden = (distance(_e270, _e271) - distance(_e273, _e274));
            let _e277 = hidden;
            let _e278 = radius;
            if (_e277 > (0.02f * _e278)) {
                let _e281 = surface;
                let _e282 = center_1;
                range = distance(_e281, _e282);
                let _e284 = range;
                let _e285 = radius;
                if (_e284 <= _e285) {
                    local_4 = 1f;
                } else {
                    let _e287 = range;
                    let _e288 = radius;
                    local_4 = clamp((2f - (_e287 / _e288)), 0f, 1f);
                }
                let _e292 = local_4;
                let _e293 = occluded;
                occluded = (_e293 + _e292);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e295 = i;
            i = (_e295 + 1i);
        }
    }
    let _e297 = occluded;
    let _e298 = samples;
    ao = (1f - (_e297 / f32(max(_e298, 1i))));
    let _e306 = unnamed.occlusionData[0i][1u];
    let _e307 = ao;
    return clamp((1f - (_e306 * (1f - _e307))), 0f, 1f);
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

    let _e117 = (*p_4);
    param_22 = _e117;
    let _e118 = depthAt_u0028_vi2_u003b((&param_22));
    depth_2 = _e118;
    let _e119 = depth_2;
    if (_e119 >= 1f) {
        return 1f;
    }
    let _e123 = unnamed.occlusionData[1i];
    eye_2 = _e123.xyz;
    let _e125 = eye_2;
    let _e126 = (*p_4);
    param_23 = _e126;
    let _e127 = depth_2;
    param_24 = _e127;
    let _e128 = positionAt_u0028_vi2_u003b_f1_u003b((&param_23), (&param_24));
    reference = distance(_e125, _e128);
    sum = 0f;
    weight = 0f;
    y = -2i;
    loop {
        let _e130 = y;
        if (_e130 < 2i) {
            x = -2i;
            loop {
                let _e132 = x;
                if (_e132 < 2i) {
                    let _e134 = (*p_4);
                    let _e135 = x;
                    let _e136 = y;
                    let _e139 = size_u0028_();
                    q_1 = clamp((_e134 + vec2<i32>(_e135, _e136)), vec2<i32>(0i, 0i), (_e139 - vec2(1i)));
                    let _e143 = q_1;
                    param_25 = _e143;
                    let _e144 = depthAt_u0028_vi2_u003b((&param_25));
                    d_1 = _e144;
                    let _e145 = d_1;
                    if (_e145 >= 1f) {
                        continue;
                    }
                    let _e147 = eye_2;
                    let _e148 = q_1;
                    param_26 = _e148;
                    let _e149 = d_1;
                    param_27 = _e149;
                    let _e150 = positionAt_u0028_vi2_u003b_f1_u003b((&param_26), (&param_27));
                    range_1 = distance(_e147, _e150);
                    let _e152 = range_1;
                    let _e153 = reference;
                    let _e156 = reference;
                    if (abs((_e152 - _e153)) > ((0.05f * _e156) + 0.02f)) {
                        continue;
                    }
                    let _e160 = q_1;
                    let _e161 = textureLoad(rawOcclusionTexture, _e160, 0i);
                    let _e163 = sum;
                    sum = (_e163 + _e161.x);
                    let _e165 = weight;
                    weight = (_e165 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e167 = x;
                    x = (_e167 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e169 = y;
            y = (_e169 + 1i);
        }
    }
    let _e171 = weight;
    if (_e171 > 0f) {
        let _e173 = sum;
        let _e174 = weight;
        local_5 = (_e173 / _e174);
    } else {
        let _e176 = (*p_4);
        let _e177 = textureLoad(rawOcclusionTexture, _e176, 0i);
        local_5 = _e177.x;
    }
    let _e179 = local_5;
    return _e179;
}

fn main_1() {
    var p_5: vec2<i32>;
    var ao_1: f32;
    var local_6: f32;
    var param_28: vec2<i32>;
    var param_29: vec2<i32>;

    let _e104 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e104.xy);
    let _e110 = unnamed.occlusionData[0i][3u];
    if (_e110 > 0.5f) {
        let _e112 = p_5;
        param_28 = _e112;
        let _e113 = blur_u0028_vi2_u003b((&param_28));
        local_6 = _e113;
    } else {
        let _e114 = p_5;
        param_29 = _e114;
        let _e115 = trace_u0028_vi2_u003b((&param_29));
        local_6 = _e115;
    }
    let _e116 = local_6;
    ao_1 = _e116;
    let _e117 = ao_1;
    pixel = vec4<f32>(_e117, _e117, _e117, 1f);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
