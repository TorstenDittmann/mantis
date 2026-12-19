struct Effect {
    effectMode: vec4<f32>,
    effectData: array<vec4<f32>, 3>,
    effectTaps: array<vec4<f32>, 48>,
}

var<private> gl_FragCoord_1: vec4<f32>;
@group(2) @binding(0)
var effectSourceTexture: texture_2d<f32>;
@group(2) @binding(1)
var effectSourceSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: Effect;
@group(2) @binding(2)
var effectAuxTexture: texture_2d<f32>;
@group(2) @binding(3)
var effectAuxSampler: sampler;
@group(2) @binding(4)
var effectExtraTexture: texture_2d<f32>;
@group(2) @binding(5)
var effectExtraSampler: sampler;
var<private> pixel: vec4<f32>;

fn cylinder_u0028_f1_u003b_f1_u003b(gap: ptr<function, f32>, speed: ptr<function, f32>) -> f32 {
    let _e51 = (*speed);
    let _e53 = (*speed);
    let _e55 = (*gap);
    return (1f - smoothstep((0.95f * _e51), (1.05f * _e53), _e55));
}

fn cone_u0028_f1_u003b_f1_u003b(gap_1: ptr<function, f32>, speed_1: ptr<function, f32>) -> f32 {
    let _e51 = (*gap_1);
    let _e52 = (*speed_1);
    return clamp((1f - (_e51 / _e52)), 0f, 1f);
}

fn streak_u0028_vf4_u003b_vi2_u003b(motion: ptr<function, vec4<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var v: vec2<f32>;
    var l: f32;
    var local: vec2<f32>;

    let _e55 = (*motion)[3u];
    if (_e55 < 0.75f) {
        return vec2<f32>(0f, 0f);
    }
    let _e57 = (*motion);
    let _e60 = (*size)[0u];
    let _e64 = (*size)[1u];
    let _e72 = unnamed.effectData[0i][0u];
    v = ((_e57.xy * vec2<f32>((0.5f * f32(_e60)), (-0.5f * f32(_e64)))) * (0.5f * _e72));
    let _e75 = v;
    l = length(_e75);
    let _e77 = l;
    let _e81 = unnamed.effectData[0i][1u];
    if (_e77 > _e81) {
        let _e83 = v;
        let _e87 = unnamed.effectData[0i][1u];
        let _e88 = l;
        local = (_e83 * (_e87 / _e88));
    } else {
        let _e91 = v;
        local = _e91;
    }
    let _e92 = local;
    return _e92;
}

fn fetchCoord_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec2<i32> {
    let _e51 = (*p);
    let _e52 = (*size_1);
    (*p) = clamp(_e51, vec2<i32>(0i, 0i), (_e52 - vec2(1i)));
    let _e56 = (*p);
    return _e56;
}

fn topDown_u0028_i1_u003b(height: ptr<function, i32>) -> vec2<i32> {
    var p_1: vec2<i32>;

    let _e51 = gl_FragCoord_1;
    p_1 = vec2<i32>(_e51.xy);
    let _e54 = p_1;
    return _e54;
}

fn blurGather_u0028_() -> vec4<f32> {
    var size_2: vec2<i32>;
    var p_2: vec2<i32>;
    var param: i32;
    var tile: vec2<i32>;
    var dominant: vec2<f32>;
    var y: i32;
    var x: i32;
    var t: vec2<i32>;
    var v_1: vec2<f32>;
    var param_1: vec2<i32>;
    var param_2: vec2<i32>;
    var center: vec4<f32>;
    var param_3: vec2<i32>;
    var param_4: vec2<i32>;
    var reach: f32;
    var motion_1: vec4<f32>;
    var param_5: vec2<i32>;
    var param_6: vec2<i32>;
    var speed_2: f32;
    var param_7: vec4<f32>;
    var param_8: vec2<i32>;
    var depth: f32;
    var local_1: f32;
    var total: f32;
    var sum: vec3<f32>;
    var i: i32;
    var t_1: f32;
    var q: vec2<i32>;
    var m: vec4<f32>;
    var param_9: vec2<i32>;
    var param_10: vec2<i32>;
    var s: f32;
    var param_11: vec4<f32>;
    var param_12: vec2<i32>;
    var d: f32;
    var local_2: f32;
    var gap_2: f32;
    var front: f32;
    var back: f32;
    var w: f32;
    var param_13: f32;
    var param_14: f32;
    var param_15: f32;
    var param_16: f32;
    var param_17: f32;
    var param_18: f32;
    var param_19: f32;
    var param_20: f32;
    var param_21: vec2<i32>;
    var param_22: vec2<i32>;
    var phi_786_: bool;

    let _e99 = textureDimensions(effectSourceTexture, 0i);
    size_2 = vec2<i32>(_e99);
    let _e102 = size_2[1u];
    param = _e102;
    let _e103 = topDown_u0028_i1_u003b((&param));
    p_2 = _e103;
    let _e104 = p_2;
    tile = (_e104 / vec2(32i));
    dominant = vec2<f32>(0f, 0f);
    y = -1i;
    loop {
        let _e107 = y;
        if (_e107 <= 1i) {
            x = -1i;
            loop {
                let _e109 = x;
                if (_e109 <= 1i) {
                    let _e111 = tile;
                    let _e112 = x;
                    let _e113 = y;
                    t = (_e111 + vec2<i32>(_e112, _e113));
                    let _e116 = t;
                    let _e118 = any((_e116 < vec2<i32>(0i, 0i)));
                    phi_786_ = _e118;
                    if !(_e118) {
                        let _e120 = t;
                        let _e121 = textureDimensions(effectExtraTexture, 0i);
                        phi_786_ = any((_e120 >= vec2<i32>(_e121)));
                    }
                    let _e126 = phi_786_;
                    if _e126 {
                        continue;
                    }
                    let _e127 = textureDimensions(effectExtraTexture, 0i);
                    let _e129 = t;
                    param_1 = _e129;
                    param_2 = vec2<i32>(_e127);
                    let _e130 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_1), (&param_2));
                    let _e131 = textureLoad(effectExtraTexture, _e130, 0i);
                    v_1 = _e131.xy;
                    let _e133 = v_1;
                    let _e134 = v_1;
                    let _e136 = dominant;
                    let _e137 = dominant;
                    if (dot(_e133, _e134) > dot(_e136, _e137)) {
                        let _e140 = v_1;
                        dominant = _e140;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e141 = x;
                    x = (_e141 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e143 = y;
            y = (_e143 + 1i);
        }
    }
    let _e145 = textureDimensions(effectSourceTexture, 0i);
    let _e147 = p_2;
    param_3 = _e147;
    param_4 = vec2<i32>(_e145);
    let _e148 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_3), (&param_4));
    let _e149 = textureLoad(effectSourceTexture, _e148, 0i);
    center = _e149;
    let _e150 = dominant;
    reach = length(_e150);
    let _e152 = reach;
    if (_e152 < 0.5f) {
        let _e154 = center;
        return _e154;
    }
    let _e155 = textureDimensions(effectAuxTexture, 0i);
    let _e157 = p_2;
    param_5 = _e157;
    param_6 = vec2<i32>(_e155);
    let _e158 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_5), (&param_6));
    let _e159 = textureLoad(effectAuxTexture, _e158, 0i);
    motion_1 = _e159;
    let _e160 = motion_1;
    param_7 = _e160;
    let _e161 = size_2;
    param_8 = _e161;
    let _e162 = streak_u0028_vf4_u003b_vi2_u003b((&param_7), (&param_8));
    speed_2 = max(length(_e162), 0.5f);
    let _e166 = motion_1[3u];
    if (_e166 > 0f) {
        let _e169 = motion_1[2u];
        local_1 = _e169;
    } else {
        local_1 = 1f;
    }
    let _e170 = local_1;
    depth = _e170;
    let _e171 = speed_2;
    total = (1f / _e171);
    let _e173 = center;
    let _e175 = total;
    sum = (_e173.xyz * _e175);
    i = 0i;
    loop {
        let _e177 = i;
        if (_e177 < 16i) {
            let _e179 = i;
            t_1 = (-1f + (((2f * f32(_e179)) + 1f) / 16f));
            let _e185 = p_2;
            let _e186 = dominant;
            let _e187 = t_1;
            let _e194 = size_2;
            q = clamp((_e185 + vec2<i32>(floor(((_e186 * _e187) + vec2(0.5f))))), vec2<i32>(0i, 0i), (_e194 - vec2(1i)));
            let _e198 = textureDimensions(effectAuxTexture, 0i);
            let _e200 = q;
            param_9 = _e200;
            param_10 = vec2<i32>(_e198);
            let _e201 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_9), (&param_10));
            let _e202 = textureLoad(effectAuxTexture, _e201, 0i);
            m = _e202;
            let _e203 = m;
            param_11 = _e203;
            let _e204 = size_2;
            param_12 = _e204;
            let _e205 = streak_u0028_vf4_u003b_vi2_u003b((&param_11), (&param_12));
            s = max(length(_e205), 0.5f);
            let _e209 = m[3u];
            if (_e209 > 0f) {
                let _e212 = m[2u];
                local_2 = _e212;
            } else {
                local_2 = 1f;
            }
            let _e213 = local_2;
            d = _e213;
            let _e214 = t_1;
            let _e216 = reach;
            gap_2 = (abs(_e214) * _e216);
            let _e218 = d;
            let _e219 = depth;
            front = select(0f, 1f, (_e218 < _e219));
            let _e222 = d;
            let _e223 = depth;
            back = select(0f, 1f, (_e222 > _e223));
            let _e226 = front;
            let _e227 = gap_2;
            param_13 = _e227;
            let _e228 = s;
            param_14 = _e228;
            let _e229 = cone_u0028_f1_u003b_f1_u003b((&param_13), (&param_14));
            let _e231 = back;
            let _e232 = gap_2;
            param_15 = _e232;
            let _e233 = speed_2;
            param_16 = _e233;
            let _e234 = cone_u0028_f1_u003b_f1_u003b((&param_15), (&param_16));
            let _e237 = gap_2;
            param_17 = _e237;
            let _e238 = s;
            param_18 = _e238;
            let _e239 = cylinder_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e240 = gap_2;
            param_19 = _e240;
            let _e241 = speed_2;
            param_20 = _e241;
            let _e242 = cylinder_u0028_f1_u003b_f1_u003b((&param_19), (&param_20));
            w = (((_e226 * _e229) + (_e231 * _e234)) + ((_e239 * _e242) * 2f));
            let _e246 = textureDimensions(effectSourceTexture, 0i);
            let _e248 = q;
            param_21 = _e248;
            param_22 = vec2<i32>(_e246);
            let _e249 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_21), (&param_22));
            let _e250 = textureLoad(effectSourceTexture, _e249, 0i);
            let _e252 = w;
            let _e254 = sum;
            sum = (_e254 + (_e250.xyz * _e252));
            let _e256 = w;
            let _e257 = total;
            total = (_e257 + _e256);
            continue;
        } else {
            break;
        }
        continuing {
            let _e259 = i;
            i = (_e259 + 1i);
        }
    }
    let _e261 = sum;
    let _e262 = total;
    let _e264 = (_e261 / vec3(_e262));
    let _e266 = center[3u];
    return vec4<f32>(_e264.x, _e264.y, _e264.z, _e266);
}

fn blurTile_u0028_() -> vec4<f32> {
    var size_3: vec2<i32>;
    var tile_1: vec2<i32>;
    var param_23: i32;
    var best: vec2<f32>;
    var longest: f32;
    var y_1: i32;
    var x_1: i32;
    var p_3: vec2<i32>;
    var v_2: vec2<f32>;
    var param_24: vec2<i32>;
    var param_25: vec2<i32>;
    var param_26: vec4<f32>;
    var param_27: vec2<i32>;
    var l_1: f32;
    var phi_670_: bool;

    let _e63 = textureDimensions(effectAuxTexture, 0i);
    size_3 = vec2<i32>(_e63);
    let _e67 = unnamed.effectMode[1u];
    param_23 = i32(_e67);
    let _e69 = topDown_u0028_i1_u003b((&param_23));
    tile_1 = (_e69 * vec2(32i));
    best = vec2<f32>(0f, 0f);
    longest = 0f;
    y_1 = 0i;
    loop {
        let _e72 = y_1;
        if (_e72 < 32i) {
            x_1 = 0i;
            loop {
                let _e74 = x_1;
                if (_e74 < 32i) {
                    let _e76 = tile_1;
                    let _e77 = x_1;
                    let _e78 = y_1;
                    p_3 = (_e76 + vec2<i32>(_e77, _e78));
                    let _e82 = p_3[0u];
                    let _e84 = size_3[0u];
                    let _e85 = (_e82 >= _e84);
                    phi_670_ = _e85;
                    if !(_e85) {
                        let _e88 = p_3[1u];
                        let _e90 = size_3[1u];
                        phi_670_ = (_e88 >= _e90);
                    }
                    let _e93 = phi_670_;
                    if _e93 {
                        continue;
                    }
                    let _e94 = textureDimensions(effectAuxTexture, 0i);
                    let _e96 = p_3;
                    param_24 = _e96;
                    param_25 = vec2<i32>(_e94);
                    let _e97 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_24), (&param_25));
                    let _e98 = textureLoad(effectAuxTexture, _e97, 0i);
                    param_26 = _e98;
                    let _e99 = size_3;
                    param_27 = _e99;
                    let _e100 = streak_u0028_vf4_u003b_vi2_u003b((&param_26), (&param_27));
                    v_2 = _e100;
                    let _e101 = v_2;
                    let _e102 = v_2;
                    l_1 = dot(_e101, _e102);
                    let _e104 = l_1;
                    let _e105 = longest;
                    if (_e104 > _e105) {
                        let _e107 = l_1;
                        longest = _e107;
                        let _e108 = v_2;
                        best = _e108;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e109 = x_1;
                    x_1 = (_e109 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e111 = y_1;
            y_1 = (_e111 + 1i);
        }
    }
    let _e113 = best;
    return vec4<f32>(_e113.x, _e113.y, 0f, 1f);
}

fn confusion_u0028_f1_u003b(depth_1: ptr<function, f32>) -> f32 {
    var focus: vec4<f32>;

    let _e53 = unnamed.effectData[0i];
    focus = _e53;
    let _e54 = (*depth_1);
    if (_e54 >= 100000000000000000000000000000f) {
        let _e57 = focus[2u];
        return _e57;
    }
    let _e59 = focus[2u];
    let _e60 = (*depth_1);
    let _e62 = focus[0u];
    let _e66 = focus[1u];
    let _e69 = (*depth_1);
    return (_e59 * min((max((abs((_e60 - _e62)) - _e66), 0f) / max(_e69, 0.0001f)), 1f));
}

fn viewDepth_u0028_vi2_u003b_vi2_u003b(p_4: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> f32 {
    var d_1: f32;
    var param_28: vec2<i32>;
    var param_29: vec2<i32>;
    var ndc: vec2<f32>;
    var w_1: f32;
    var local_3: f32;

    let _e57 = textureDimensions(effectAuxTexture, 0i);
    let _e59 = (*p_4);
    param_28 = _e59;
    param_29 = vec2<i32>(_e57);
    let _e60 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_28), (&param_29));
    let _e61 = textureLoad(effectAuxTexture, _e60, 0i);
    d_1 = _e61.x;
    let _e63 = d_1;
    if (_e63 >= 0.9999998f) {
        return 1000000000000000000000000000000f;
    }
    let _e66 = (*p_4)[0u];
    let _e70 = (*size_4)[0u];
    let _e76 = (*p_4)[1u];
    let _e80 = (*size_4)[1u];
    ndc = vec2<f32>(((((f32(_e66) + 0.5f) / f32(_e70)) * 2f) - 1f), (1f - (((f32(_e76) + 0.5f) / f32(_e80)) * 2f)));
    let _e88 = unnamed.effectData[1i];
    let _e89 = ndc;
    let _e90 = d_1;
    w_1 = dot(_e88, vec4<f32>(_e89.x, _e89.y, _e90, 1f));
    let _e95 = w_1;
    if (_e95 > 0f) {
        let _e97 = w_1;
        local_3 = (1f / _e97);
    } else {
        local_3 = 1000000000000000000000000000000f;
    }
    let _e99 = local_3;
    return _e99;
}

fn focus_u0028_() -> vec4<f32> {
    var size_5: vec2<i32>;
    var p_5: vec2<i32>;
    var param_30: i32;
    var depth_2: f32;
    var param_31: vec2<i32>;
    var param_32: vec2<i32>;
    var blur: f32;
    var param_33: f32;
    var center_1: vec4<f32>;
    var param_34: vec2<i32>;
    var param_35: vec2<i32>;
    var color: vec3<f32>;
    var total_1: f32;
    var soft: f32;
    var i_1: i32;
    var tap: vec4<f32>;
    var q_1: vec2<i32>;
    var d_2: f32;
    var param_36: vec2<i32>;
    var param_37: vec2<i32>;
    var b: f32;
    var param_38: f32;
    var m_1: f32;
    var param_39: vec2<i32>;
    var param_40: vec2<i32>;

    let _e74 = textureDimensions(effectSourceTexture, 0i);
    size_5 = vec2<i32>(_e74);
    let _e77 = size_5[1u];
    param_30 = _e77;
    let _e78 = topDown_u0028_i1_u003b((&param_30));
    p_5 = _e78;
    let _e79 = p_5;
    param_31 = _e79;
    let _e80 = size_5;
    param_32 = _e80;
    let _e81 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
    depth_2 = _e81;
    let _e82 = depth_2;
    param_33 = _e82;
    let _e83 = confusion_u0028_f1_u003b((&param_33));
    blur = _e83;
    let _e84 = textureDimensions(effectSourceTexture, 0i);
    let _e86 = p_5;
    param_34 = _e86;
    param_35 = vec2<i32>(_e84);
    let _e87 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_34), (&param_35));
    let _e88 = textureLoad(effectSourceTexture, _e87, 0i);
    center_1 = _e88;
    let _e89 = center_1;
    color = _e89.xyz;
    total_1 = 1f;
    let _e94 = unnamed.effectData[0i][2u];
    soft = max(0.5f, (_e94 / 16f));
    i_1 = 0i;
    loop {
        let _e97 = i_1;
        if (_e97 < 48i) {
            let _e99 = i_1;
            let _e102 = unnamed.effectTaps[_e99];
            tap = _e102;
            let _e103 = p_5;
            let _e104 = tap;
            let _e108 = size_5;
            q_1 = clamp((_e103 + vec2<i32>(_e104.xy)), vec2<i32>(0i, 0i), (_e108 - vec2(1i)));
            let _e112 = q_1;
            param_36 = _e112;
            let _e113 = size_5;
            param_37 = _e113;
            let _e114 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_36), (&param_37));
            d_2 = _e114;
            let _e115 = d_2;
            param_38 = _e115;
            let _e116 = confusion_u0028_f1_u003b((&param_38));
            b = _e116;
            let _e117 = d_2;
            let _e118 = depth_2;
            if (_e117 > _e118) {
                let _e120 = b;
                let _e121 = blur;
                b = min(_e120, (2f * _e121));
            }
            let _e125 = tap[2u];
            let _e126 = soft;
            let _e129 = tap[2u];
            let _e130 = soft;
            let _e132 = b;
            m_1 = smoothstep((_e125 - _e126), (_e129 + _e130), _e132);
            let _e134 = color;
            let _e135 = total_1;
            let _e138 = textureDimensions(effectSourceTexture, 0i);
            let _e140 = q_1;
            param_39 = _e140;
            param_40 = vec2<i32>(_e138);
            let _e141 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_39), (&param_40));
            let _e142 = textureLoad(effectSourceTexture, _e141, 0i);
            let _e144 = m_1;
            let _e147 = color;
            color = (_e147 + mix((_e134 / vec3(_e135)), _e142.xyz, vec3(_e144)));
            let _e149 = total_1;
            total_1 = (_e149 + 1f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e151 = i_1;
            i_1 = (_e151 + 1i);
        }
    }
    let _e153 = color;
    let _e154 = total_1;
    let _e156 = (_e153 / vec3(_e154));
    let _e158 = center_1[3u];
    return vec4<f32>(_e156.x, _e156.y, _e156.z, _e158);
}

fn adapt_u0028_() -> vec4<f32> {
    var blocks: vec2<i32>;
    var sum_1: f32;
    var weight: f32;
    var y_2: i32;
    var x_2: i32;
    var m_2: vec4<f32>;
    var mean: f32;
    var range: vec4<f32>;
    var target_: f32;
    var previous: f32;
    var adapted: f32;
    var rate: f32;
    var local_4: f32;

    let _e62 = textureDimensions(effectAuxTexture, 0i);
    blocks = vec2<i32>(_e62);
    sum_1 = 0f;
    weight = 0f;
    y_2 = 0i;
    loop {
        let _e64 = y_2;
        let _e66 = blocks[1u];
        if (_e64 < _e66) {
            x_2 = 0i;
            loop {
                let _e68 = x_2;
                let _e70 = blocks[0u];
                if (_e68 < _e70) {
                    let _e72 = x_2;
                    let _e73 = y_2;
                    let _e75 = textureLoad(effectAuxTexture, vec2<i32>(_e72, _e73), 0i);
                    m_2 = _e75;
                    let _e77 = m_2[0u];
                    let _e79 = m_2[1u];
                    let _e81 = sum_1;
                    sum_1 = (_e81 + (_e77 * _e79));
                    let _e84 = m_2[1u];
                    let _e85 = weight;
                    weight = (_e85 + _e84);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e87 = x_2;
                    x_2 = (_e87 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e89 = y_2;
            y_2 = (_e89 + 1i);
        }
    }
    let _e91 = sum_1;
    let _e92 = weight;
    mean = (_e91 / max(_e92, 0.000001f));
    let _e97 = unnamed.effectData[0i];
    range = _e97;
    let _e98 = mean;
    let _e101 = range[0u];
    let _e103 = range[1u];
    target_ = clamp((-2.473931f - _e98), _e101, _e103);
    let _e105 = textureLoad(effectExtraTexture, vec2<i32>(0i, 0i), 0i);
    previous = _e105.x;
    let _e107 = target_;
    adapted = _e107;
    let _e111 = unnamed.effectData[1i][1u];
    if (_e111 < 0.5f) {
        let _e113 = target_;
        let _e114 = previous;
        if (_e113 > _e114) {
            let _e117 = range[3u];
            local_4 = _e117;
        } else {
            let _e119 = range[2u];
            local_4 = _e119;
        }
        let _e120 = local_4;
        rate = _e120;
        let _e121 = previous;
        let _e122 = target_;
        let _e123 = previous;
        let _e128 = unnamed.effectData[1i][0u];
        let _e130 = rate;
        adapted = (_e121 + ((_e122 - _e123) * (1f - exp((-(_e128) * _e130)))));
    }
    let _e136 = adapted;
    let _e137 = target_;
    let _e138 = mean;
    return vec4<f32>(_e136, _e137, _e138, 1f);
}

fn meterBlock_u0028_() -> vec4<f32> {
    var size_6: vec2<i32>;
    var block: vec2<i32>;
    var param_41: i32;
    var sum_2: f32;
    var count: f32;
    var y_3: i32;
    var x_3: i32;
    var p_6: vec2<i32>;
    var l_2: f32;
    var param_42: vec2<i32>;
    var param_43: vec2<i32>;
    var local_5: f32;
    var phi_150_: bool;

    let _e61 = textureDimensions(effectSourceTexture, 0i);
    size_6 = vec2<i32>(_e61);
    let _e65 = unnamed.effectMode[1u];
    param_41 = i32(_e65);
    let _e67 = topDown_u0028_i1_u003b((&param_41));
    block = (_e67 * vec2(16i));
    sum_2 = 0f;
    count = 0f;
    y_3 = 0i;
    loop {
        let _e70 = y_3;
        if (_e70 < 16i) {
            x_3 = 0i;
            loop {
                let _e72 = x_3;
                if (_e72 < 16i) {
                    let _e74 = block;
                    let _e75 = x_3;
                    let _e76 = y_3;
                    p_6 = (_e74 + vec2<i32>(_e75, _e76));
                    let _e80 = p_6[0u];
                    let _e82 = size_6[0u];
                    let _e83 = (_e80 >= _e82);
                    phi_150_ = _e83;
                    if !(_e83) {
                        let _e86 = p_6[1u];
                        let _e88 = size_6[1u];
                        phi_150_ = (_e86 >= _e88);
                    }
                    let _e91 = phi_150_;
                    if _e91 {
                        continue;
                    }
                    let _e92 = textureDimensions(effectSourceTexture, 0i);
                    let _e94 = p_6;
                    param_42 = _e94;
                    param_43 = vec2<i32>(_e92);
                    let _e95 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_42), (&param_43));
                    let _e96 = textureLoad(effectSourceTexture, _e95, 0i);
                    l_2 = dot(max(_e96.xyz, vec3<f32>(0f, 0f, 0f)), vec3<f32>(0.2126f, 0.7152f, 0.0722f));
                    let _e100 = l_2;
                    let _e104 = sum_2;
                    sum_2 = (_e104 + clamp(log2(max(_e100, 0.000000000000000000000000000001f)), -10f, 14f));
                    let _e106 = count;
                    count = (_e106 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e108 = x_3;
                    x_3 = (_e108 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e110 = y_3;
            y_3 = (_e110 + 1i);
        }
    }
    let _e112 = count;
    if (_e112 > 0f) {
        let _e114 = sum_2;
        let _e115 = count;
        local_5 = (_e114 / _e115);
    } else {
        local_5 = 0f;
    }
    let _e117 = local_5;
    let _e118 = count;
    return vec4<f32>(_e117, (_e118 / 256f), 0f, 1f);
}

fn main_1() {
    var mode: i32;

    let _e52 = unnamed.effectMode[0u];
    mode = i32(_e52);
    let _e54 = mode;
    if (_e54 == 0i) {
        let _e56 = meterBlock_u0028_();
        pixel = _e56;
    } else {
        let _e57 = mode;
        if (_e57 == 1i) {
            let _e59 = adapt_u0028_();
            pixel = _e59;
        } else {
            let _e60 = mode;
            if (_e60 == 2i) {
                let _e62 = focus_u0028_();
                pixel = _e62;
            } else {
                let _e63 = mode;
                if (_e63 == 3i) {
                    let _e65 = blurTile_u0028_();
                    pixel = _e65;
                } else {
                    let _e66 = blurGather_u0028_();
                    pixel = _e66;
                }
            }
        }
    }
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
