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
    let _e57 = (*speed);
    let _e59 = (*speed);
    let _e61 = (*gap);
    return (1f - smoothstep((0.95f * _e57), (1.05f * _e59), _e61));
}

fn cone_u0028_f1_u003b_f1_u003b(gap_1: ptr<function, f32>, speed_1: ptr<function, f32>) -> f32 {
    let _e57 = (*gap_1);
    let _e58 = (*speed_1);
    return clamp((1f - (_e57 / _e58)), 0f, 1f);
}

fn streak_u0028_vf4_u003b_vi2_u003b(motion: ptr<function, vec4<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var v: vec2<f32>;
    var l: f32;
    var local: vec2<f32>;

    let _e61 = (*motion)[3u];
    if (_e61 < 0.75f) {
        return vec2<f32>(0f, 0f);
    }
    let _e63 = (*motion);
    let _e66 = (*size)[0u];
    let _e70 = (*size)[1u];
    let _e78 = unnamed.effectData[0i][0u];
    v = ((_e63.xy * vec2<f32>((0.5f * f32(_e66)), (-0.5f * f32(_e70)))) * (0.5f * _e78));
    let _e81 = v;
    l = length(_e81);
    let _e83 = l;
    let _e87 = unnamed.effectData[0i][1u];
    if (_e83 > _e87) {
        let _e89 = v;
        let _e93 = unnamed.effectData[0i][1u];
        let _e94 = l;
        local = (_e89 * (_e93 / _e94));
    } else {
        let _e97 = v;
        local = _e97;
    }
    let _e98 = local;
    return _e98;
}

fn topDown_u0028_i1_u003b(height: ptr<function, i32>) -> vec2<i32> {
    var p: vec2<i32>;

    let _e57 = gl_FragCoord_1;
    p = vec2<i32>(_e57.xy);
    let _e60 = p;
    return _e60;
}

fn blurGather_u0028_() -> vec4<f32> {
    var size_1: vec2<i32>;
    var p_1: vec2<i32>;
    var param: i32;
    var tile: vec2<i32>;
    var dominant: vec2<f32>;
    var last: vec2<i32>;
    var y: i32;
    var x: i32;
    var t: vec2<i32>;
    var v_1: vec2<f32>;
    var center: vec4<f32>;
    var reach: f32;
    var motion_1: vec4<f32>;
    var speed_2: f32;
    var param_1: vec4<f32>;
    var param_2: vec2<i32>;
    var depth: f32;
    var local_1: f32;
    var total: f32;
    var sum: vec3<f32>;
    var i: i32;
    var t_1: f32;
    var q: vec2<i32>;
    var m: vec4<f32>;
    var s: f32;
    var param_3: vec4<f32>;
    var param_4: vec2<i32>;
    var d: f32;
    var local_2: f32;
    var gap_2: f32;
    var front: f32;
    var back: f32;
    var w: f32;
    var param_5: f32;
    var param_6: f32;
    var param_7: f32;
    var param_8: f32;
    var param_9: f32;
    var param_10: f32;
    var param_11: f32;
    var param_12: f32;

    let _e96 = textureDimensions(effectSourceTexture, 0i);
    size_1 = vec2<i32>(_e96);
    let _e99 = size_1[1u];
    param = _e99;
    let _e100 = topDown_u0028_i1_u003b((&param));
    p_1 = _e100;
    let _e101 = p_1;
    tile = (_e101 / vec2(32i));
    dominant = vec2<f32>(0f, 0f);
    let _e104 = textureDimensions(effectExtraTexture, 0i);
    last = (vec2<i32>(_e104) - vec2(1i));
    y = -1i;
    loop {
        let _e108 = y;
        if (_e108 <= 1i) {
            x = -1i;
            loop {
                let _e110 = x;
                if (_e110 <= 1i) {
                    let _e112 = tile;
                    let _e113 = x;
                    let _e114 = y;
                    let _e117 = last;
                    t = clamp((_e112 + vec2<i32>(_e113, _e114)), vec2<i32>(0i, 0i), _e117);
                    let _e119 = t;
                    let _e120 = textureLoad(effectExtraTexture, _e119, 0i);
                    v_1 = _e120.xy;
                    let _e122 = v_1;
                    let _e123 = v_1;
                    let _e125 = dominant;
                    let _e126 = dominant;
                    if (dot(_e122, _e123) > dot(_e125, _e126)) {
                        let _e129 = v_1;
                        dominant = _e129;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e130 = x;
                    x = (_e130 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e132 = y;
            y = (_e132 + 1i);
        }
    }
    let _e134 = p_1;
    let _e135 = textureLoad(effectSourceTexture, _e134, 0i);
    center = _e135;
    let _e136 = dominant;
    reach = length(_e136);
    let _e138 = reach;
    if (_e138 < 0.5f) {
        let _e140 = center;
        return _e140;
    }
    let _e141 = p_1;
    let _e142 = textureLoad(effectAuxTexture, _e141, 0i);
    motion_1 = _e142;
    let _e143 = motion_1;
    param_1 = _e143;
    let _e144 = size_1;
    param_2 = _e144;
    let _e145 = streak_u0028_vf4_u003b_vi2_u003b((&param_1), (&param_2));
    speed_2 = max(length(_e145), 0.5f);
    let _e149 = motion_1[3u];
    if (_e149 > 0f) {
        let _e152 = motion_1[2u];
        local_1 = _e152;
    } else {
        local_1 = 0f;
    }
    let _e153 = local_1;
    depth = _e153;
    let _e154 = speed_2;
    total = (1f / _e154);
    let _e156 = center;
    let _e158 = total;
    sum = (_e156.xyz * _e158);
    i = 0i;
    loop {
        let _e160 = i;
        if (_e160 < 16i) {
            let _e162 = i;
            t_1 = (-1f + (((2f * f32(_e162)) + 1f) / 16f));
            let _e168 = p_1;
            let _e169 = dominant;
            let _e170 = t_1;
            let _e177 = size_1;
            q = clamp((_e168 + vec2<i32>(floor(((_e169 * _e170) + vec2(0.5f))))), vec2<i32>(0i, 0i), (_e177 - vec2(1i)));
            let _e181 = q;
            let _e182 = textureLoad(effectAuxTexture, _e181, 0i);
            m = _e182;
            let _e183 = m;
            param_3 = _e183;
            let _e184 = size_1;
            param_4 = _e184;
            let _e185 = streak_u0028_vf4_u003b_vi2_u003b((&param_3), (&param_4));
            s = max(length(_e185), 0.5f);
            let _e189 = m[3u];
            if (_e189 > 0f) {
                let _e192 = m[2u];
                local_2 = _e192;
            } else {
                local_2 = 0f;
            }
            let _e193 = local_2;
            d = _e193;
            let _e194 = t_1;
            let _e196 = reach;
            gap_2 = (abs(_e194) * _e196);
            let _e198 = d;
            let _e199 = depth;
            front = select(0f, 1f, (_e198 > _e199));
            let _e202 = d;
            let _e203 = depth;
            back = select(0f, 1f, (_e202 < _e203));
            let _e206 = front;
            let _e207 = gap_2;
            param_5 = _e207;
            let _e208 = s;
            param_6 = _e208;
            let _e209 = cone_u0028_f1_u003b_f1_u003b((&param_5), (&param_6));
            let _e211 = back;
            let _e212 = gap_2;
            param_7 = _e212;
            let _e213 = speed_2;
            param_8 = _e213;
            let _e214 = cone_u0028_f1_u003b_f1_u003b((&param_7), (&param_8));
            let _e217 = gap_2;
            param_9 = _e217;
            let _e218 = s;
            param_10 = _e218;
            let _e219 = cylinder_u0028_f1_u003b_f1_u003b((&param_9), (&param_10));
            let _e220 = gap_2;
            param_11 = _e220;
            let _e221 = speed_2;
            param_12 = _e221;
            let _e222 = cylinder_u0028_f1_u003b_f1_u003b((&param_11), (&param_12));
            w = (((_e206 * _e209) + (_e211 * _e214)) + ((_e219 * _e222) * 2f));
            let _e226 = q;
            let _e227 = textureLoad(effectSourceTexture, _e226, 0i);
            let _e229 = w;
            let _e231 = sum;
            sum = (_e231 + (_e227.xyz * _e229));
            let _e233 = w;
            let _e234 = total;
            total = (_e234 + _e233);
            continue;
        } else {
            break;
        }
        continuing {
            let _e236 = i;
            i = (_e236 + 1i);
        }
    }
    let _e238 = sum;
    let _e239 = total;
    let _e241 = (_e238 / vec3(_e239));
    let _e243 = center[3u];
    return vec4<f32>(_e241.x, _e241.y, _e241.z, _e243);
}

fn consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b(best: ptr<function, vec2<f32>>, longest: ptr<function, f32>, p_2: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) {
    var v_2: vec2<f32>;
    var param_13: vec4<f32>;
    var param_14: vec2<i32>;
    var l_1: f32;

    let _e63 = (*p_2);
    let _e64 = textureLoad(effectAuxTexture, _e63, 0i);
    param_13 = _e64;
    let _e65 = (*size_2);
    param_14 = _e65;
    let _e66 = streak_u0028_vf4_u003b_vi2_u003b((&param_13), (&param_14));
    v_2 = _e66;
    let _e67 = v_2;
    let _e68 = v_2;
    l_1 = dot(_e67, _e68);
    let _e70 = l_1;
    let _e71 = (*longest);
    if (_e70 > _e71) {
        let _e73 = l_1;
        (*longest) = _e73;
        let _e74 = v_2;
        (*best) = _e74;
    }
    return;
}

fn blurTile_u0028_() -> vec4<f32> {
    var size_3: vec2<i32>;
    var tile_1: vec2<i32>;
    var param_15: i32;
    var best_1: vec2<f32>;
    var longest_1: f32;
    var end: vec2<i32>;
    var y_1: i32;
    var x_1: i32;
    var param_16: vec2<f32>;
    var param_17: f32;
    var param_18: vec2<i32>;
    var param_19: vec2<i32>;
    var param_20: vec2<f32>;
    var param_21: f32;
    var param_22: vec2<i32>;
    var param_23: vec2<i32>;
    var param_24: vec2<f32>;
    var param_25: f32;
    var param_26: vec2<i32>;
    var param_27: vec2<i32>;
    var param_28: vec2<f32>;
    var param_29: f32;
    var param_30: vec2<i32>;
    var param_31: vec2<i32>;
    var param_32: vec2<f32>;
    var param_33: f32;
    var param_34: vec2<i32>;
    var param_35: vec2<i32>;
    var param_36: vec2<f32>;
    var param_37: f32;
    var param_38: vec2<i32>;
    var param_39: vec2<i32>;
    var param_40: vec2<f32>;
    var param_41: f32;
    var param_42: vec2<i32>;
    var param_43: vec2<i32>;
    var param_44: vec2<f32>;
    var param_45: f32;
    var param_46: vec2<i32>;
    var param_47: vec2<i32>;

    let _e95 = textureDimensions(effectAuxTexture, 0i);
    size_3 = vec2<i32>(_e95);
    let _e99 = unnamed.effectMode[1u];
    param_15 = i32(_e99);
    let _e101 = topDown_u0028_i1_u003b((&param_15));
    tile_1 = (_e101 * vec2(32i));
    best_1 = vec2<f32>(0f, 0f);
    longest_1 = 0f;
    let _e104 = tile_1;
    let _e107 = size_3;
    end = min((_e104 + vec2(32i)), _e107);
    let _e110 = tile_1[1u];
    y_1 = _e110;
    loop {
        let _e111 = y_1;
        let _e113 = end[1u];
        if (_e111 < _e113) {
            let _e116 = tile_1[0u];
            x_1 = _e116;
            loop {
                let _e117 = x_1;
                let _e119 = end[0u];
                if (_e117 < _e119) {
                    let _e121 = x_1;
                    let _e122 = y_1;
                    let _e124 = best_1;
                    param_16 = _e124;
                    let _e125 = longest_1;
                    param_17 = _e125;
                    param_18 = vec2<i32>(_e121, _e122);
                    let _e126 = size_3;
                    param_19 = _e126;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_16), (&param_17), (&param_18), (&param_19));
                    let _e127 = param_16;
                    best_1 = _e127;
                    let _e128 = param_17;
                    longest_1 = _e128;
                    let _e129 = x_1;
                    let _e132 = end[0u];
                    let _e135 = y_1;
                    let _e137 = best_1;
                    param_20 = _e137;
                    let _e138 = longest_1;
                    param_21 = _e138;
                    param_22 = vec2<i32>(min((_e129 + 1i), (_e132 - 1i)), _e135);
                    let _e139 = size_3;
                    param_23 = _e139;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_20), (&param_21), (&param_22), (&param_23));
                    let _e140 = param_20;
                    best_1 = _e140;
                    let _e141 = param_21;
                    longest_1 = _e141;
                    let _e142 = x_1;
                    let _e145 = end[0u];
                    let _e148 = y_1;
                    let _e150 = best_1;
                    param_24 = _e150;
                    let _e151 = longest_1;
                    param_25 = _e151;
                    param_26 = vec2<i32>(min((_e142 + 2i), (_e145 - 1i)), _e148);
                    let _e152 = size_3;
                    param_27 = _e152;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_24), (&param_25), (&param_26), (&param_27));
                    let _e153 = param_24;
                    best_1 = _e153;
                    let _e154 = param_25;
                    longest_1 = _e154;
                    let _e155 = x_1;
                    let _e158 = end[0u];
                    let _e161 = y_1;
                    let _e163 = best_1;
                    param_28 = _e163;
                    let _e164 = longest_1;
                    param_29 = _e164;
                    param_30 = vec2<i32>(min((_e155 + 3i), (_e158 - 1i)), _e161);
                    let _e165 = size_3;
                    param_31 = _e165;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_28), (&param_29), (&param_30), (&param_31));
                    let _e166 = param_28;
                    best_1 = _e166;
                    let _e167 = param_29;
                    longest_1 = _e167;
                    let _e168 = x_1;
                    let _e171 = end[0u];
                    let _e174 = y_1;
                    let _e176 = best_1;
                    param_32 = _e176;
                    let _e177 = longest_1;
                    param_33 = _e177;
                    param_34 = vec2<i32>(min((_e168 + 4i), (_e171 - 1i)), _e174);
                    let _e178 = size_3;
                    param_35 = _e178;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_32), (&param_33), (&param_34), (&param_35));
                    let _e179 = param_32;
                    best_1 = _e179;
                    let _e180 = param_33;
                    longest_1 = _e180;
                    let _e181 = x_1;
                    let _e184 = end[0u];
                    let _e187 = y_1;
                    let _e189 = best_1;
                    param_36 = _e189;
                    let _e190 = longest_1;
                    param_37 = _e190;
                    param_38 = vec2<i32>(min((_e181 + 5i), (_e184 - 1i)), _e187);
                    let _e191 = size_3;
                    param_39 = _e191;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_36), (&param_37), (&param_38), (&param_39));
                    let _e192 = param_36;
                    best_1 = _e192;
                    let _e193 = param_37;
                    longest_1 = _e193;
                    let _e194 = x_1;
                    let _e197 = end[0u];
                    let _e200 = y_1;
                    let _e202 = best_1;
                    param_40 = _e202;
                    let _e203 = longest_1;
                    param_41 = _e203;
                    param_42 = vec2<i32>(min((_e194 + 6i), (_e197 - 1i)), _e200);
                    let _e204 = size_3;
                    param_43 = _e204;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_40), (&param_41), (&param_42), (&param_43));
                    let _e205 = param_40;
                    best_1 = _e205;
                    let _e206 = param_41;
                    longest_1 = _e206;
                    let _e207 = x_1;
                    let _e210 = end[0u];
                    let _e213 = y_1;
                    let _e215 = best_1;
                    param_44 = _e215;
                    let _e216 = longest_1;
                    param_45 = _e216;
                    param_46 = vec2<i32>(min((_e207 + 7i), (_e210 - 1i)), _e213);
                    let _e217 = size_3;
                    param_47 = _e217;
                    consider_u0028_vf2_u003b_f1_u003b_vi2_u003b_vi2_u003b((&param_44), (&param_45), (&param_46), (&param_47));
                    let _e218 = param_44;
                    best_1 = _e218;
                    let _e219 = param_45;
                    longest_1 = _e219;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e220 = x_1;
                    x_1 = (_e220 + 8i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e222 = y_1;
            y_1 = (_e222 + 1i);
        }
    }
    let _e224 = best_1;
    return vec4<f32>(_e224.x, _e224.y, 0f, 1f);
}

fn confusion_u0028_f1_u003b(depth_1: ptr<function, f32>) -> f32 {
    var focus: vec4<f32>;

    let _e59 = unnamed.effectData[0i];
    focus = _e59;
    let _e60 = (*depth_1);
    if (_e60 >= 100000000000000000000000000000f) {
        let _e63 = focus[2u];
        return _e63;
    }
    let _e65 = focus[2u];
    let _e66 = (*depth_1);
    let _e68 = focus[0u];
    let _e72 = focus[1u];
    let _e75 = (*depth_1);
    return (_e65 * min((max((abs((_e66 - _e68)) - _e72), 0f) / max(_e75, 0.0001f)), 1f));
}

fn viewDepth_u0028_vi2_u003b_vi2_u003b(p_3: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> f32 {
    var d_1: f32;
    var ndc: vec2<f32>;
    var w_1: f32;
    var local_3: f32;

    let _e61 = (*p_3);
    let _e62 = textureLoad(effectAuxTexture, _e61, 0i);
    d_1 = _e62.x;
    let _e64 = d_1;
    if (_e64 <= 0f) {
        return 1000000000000000000000000000000f;
    }
    let _e67 = (*p_3)[0u];
    let _e71 = (*size_4)[0u];
    let _e77 = (*p_3)[1u];
    let _e81 = (*size_4)[1u];
    ndc = vec2<f32>(((((f32(_e67) + 0.5f) / f32(_e71)) * 2f) - 1f), (1f - (((f32(_e77) + 0.5f) / f32(_e81)) * 2f)));
    let _e89 = unnamed.effectData[1i];
    let _e90 = ndc;
    let _e91 = d_1;
    w_1 = dot(_e89, vec4<f32>(_e90.x, _e90.y, _e91, 1f));
    let _e96 = w_1;
    if (_e96 > 0f) {
        let _e98 = w_1;
        local_3 = (1f / _e98);
    } else {
        local_3 = 1000000000000000000000000000000f;
    }
    let _e100 = local_3;
    return _e100;
}

fn focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b(p_4: ptr<function, vec2<i32>>, size_5: ptr<function, vec2<i32>>, depth_2: ptr<function, f32>, blur: ptr<function, f32>, soft: ptr<function, f32>, tap: ptr<function, vec4<f32>>) -> vec4<f32> {
    var q_1: vec2<i32>;
    var d_2: f32;
    var param_48: vec2<i32>;
    var param_49: vec2<i32>;
    var b: f32;
    var param_50: f32;
    var m_1: f32;

    let _e68 = (*p_4);
    let _e69 = (*tap);
    let _e73 = (*size_5);
    q_1 = clamp((_e68 + vec2<i32>(_e69.xy)), vec2<i32>(0i, 0i), (_e73 - vec2(1i)));
    let _e77 = q_1;
    param_48 = _e77;
    let _e78 = (*size_5);
    param_49 = _e78;
    let _e79 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_48), (&param_49));
    d_2 = _e79;
    let _e80 = d_2;
    param_50 = _e80;
    let _e81 = confusion_u0028_f1_u003b((&param_50));
    b = _e81;
    let _e82 = d_2;
    let _e83 = (*depth_2);
    if (_e82 > _e83) {
        let _e85 = b;
        let _e86 = (*blur);
        b = min(_e85, (2f * _e86));
    }
    let _e90 = (*tap)[2u];
    let _e91 = (*soft);
    let _e94 = (*tap)[2u];
    let _e95 = (*soft);
    let _e97 = b;
    m_1 = smoothstep((_e90 - _e91), (_e94 + _e95), _e97);
    let _e99 = q_1;
    let _e100 = textureLoad(effectSourceTexture, _e99, 0i);
    let _e101 = _e100.xyz;
    let _e102 = m_1;
    return vec4<f32>(_e101.x, _e101.y, _e101.z, _e102);
}

fn focus_u0028_() -> vec4<f32> {
    var size_6: vec2<i32>;
    var p_5: vec2<i32>;
    var param_51: i32;
    var depth_3: f32;
    var param_52: vec2<i32>;
    var param_53: vec2<i32>;
    var blur_1: f32;
    var param_54: f32;
    var center_1: vec4<f32>;
    var color: vec3<f32>;
    var total_1: f32;
    var soft_1: f32;
    var i_1: i32;
    var a: vec4<f32>;
    var param_55: vec2<i32>;
    var param_56: vec2<i32>;
    var param_57: f32;
    var param_58: f32;
    var param_59: f32;
    var param_60: vec4<f32>;
    var b_1: vec4<f32>;
    var param_61: vec2<i32>;
    var param_62: vec2<i32>;
    var param_63: f32;
    var param_64: f32;
    var param_65: f32;
    var param_66: vec4<f32>;
    var c: vec4<f32>;
    var param_67: vec2<i32>;
    var param_68: vec2<i32>;
    var param_69: f32;
    var param_70: f32;
    var param_71: f32;
    var param_72: vec4<f32>;
    var d_3: vec4<f32>;
    var param_73: vec2<i32>;
    var param_74: vec2<i32>;
    var param_75: f32;
    var param_76: f32;
    var param_77: f32;
    var param_78: vec4<f32>;

    let _e96 = textureDimensions(effectSourceTexture, 0i);
    size_6 = vec2<i32>(_e96);
    let _e99 = size_6[1u];
    param_51 = _e99;
    let _e100 = topDown_u0028_i1_u003b((&param_51));
    p_5 = _e100;
    let _e101 = p_5;
    param_52 = _e101;
    let _e102 = size_6;
    param_53 = _e102;
    let _e103 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_52), (&param_53));
    depth_3 = _e103;
    let _e104 = depth_3;
    param_54 = _e104;
    let _e105 = confusion_u0028_f1_u003b((&param_54));
    blur_1 = _e105;
    let _e106 = p_5;
    let _e107 = textureLoad(effectSourceTexture, _e106, 0i);
    center_1 = _e107;
    let _e108 = center_1;
    color = _e108.xyz;
    total_1 = 1f;
    let _e113 = unnamed.effectData[0i][2u];
    soft_1 = max(0.5f, (_e113 / 16f));
    i_1 = 0i;
    loop {
        let _e116 = i_1;
        if (_e116 < 48i) {
            let _e118 = i_1;
            let _e119 = p_5;
            param_55 = _e119;
            let _e120 = size_6;
            param_56 = _e120;
            let _e121 = depth_3;
            param_57 = _e121;
            let _e122 = blur_1;
            param_58 = _e122;
            let _e123 = soft_1;
            param_59 = _e123;
            let _e126 = unnamed.effectTaps[_e118];
            param_60 = _e126;
            let _e127 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_55), (&param_56), (&param_57), (&param_58), (&param_59), (&param_60));
            a = _e127;
            let _e128 = i_1;
            let _e130 = p_5;
            param_61 = _e130;
            let _e131 = size_6;
            param_62 = _e131;
            let _e132 = depth_3;
            param_63 = _e132;
            let _e133 = blur_1;
            param_64 = _e133;
            let _e134 = soft_1;
            param_65 = _e134;
            let _e137 = unnamed.effectTaps[(_e128 + 1i)];
            param_66 = _e137;
            let _e138 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_61), (&param_62), (&param_63), (&param_64), (&param_65), (&param_66));
            b_1 = _e138;
            let _e139 = i_1;
            let _e141 = p_5;
            param_67 = _e141;
            let _e142 = size_6;
            param_68 = _e142;
            let _e143 = depth_3;
            param_69 = _e143;
            let _e144 = blur_1;
            param_70 = _e144;
            let _e145 = soft_1;
            param_71 = _e145;
            let _e148 = unnamed.effectTaps[(_e139 + 2i)];
            param_72 = _e148;
            let _e149 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
            c = _e149;
            let _e150 = i_1;
            let _e152 = p_5;
            param_73 = _e152;
            let _e153 = size_6;
            param_74 = _e153;
            let _e154 = depth_3;
            param_75 = _e154;
            let _e155 = blur_1;
            param_76 = _e155;
            let _e156 = soft_1;
            param_77 = _e156;
            let _e159 = unnamed.effectTaps[(_e150 + 3i)];
            param_78 = _e159;
            let _e160 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_73), (&param_74), (&param_75), (&param_76), (&param_77), (&param_78));
            d_3 = _e160;
            let _e161 = color;
            let _e162 = total_1;
            let _e165 = a;
            let _e168 = a[3u];
            let _e171 = color;
            color = (_e171 + mix((_e161 / vec3(_e162)), _e165.xyz, vec3(_e168)));
            let _e173 = color;
            let _e174 = total_1;
            let _e178 = b_1;
            let _e181 = b_1[3u];
            let _e184 = color;
            color = (_e184 + mix((_e173 / vec3((_e174 + 1f))), _e178.xyz, vec3(_e181)));
            let _e186 = color;
            let _e187 = total_1;
            let _e191 = c;
            let _e194 = c[3u];
            let _e197 = color;
            color = (_e197 + mix((_e186 / vec3((_e187 + 2f))), _e191.xyz, vec3(_e194)));
            let _e199 = color;
            let _e200 = total_1;
            let _e204 = d_3;
            let _e207 = d_3[3u];
            let _e210 = color;
            color = (_e210 + mix((_e199 / vec3((_e200 + 3f))), _e204.xyz, vec3(_e207)));
            let _e212 = total_1;
            total_1 = (_e212 + 4f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e214 = i_1;
            i_1 = (_e214 + 4i);
        }
    }
    let _e216 = color;
    let _e217 = total_1;
    let _e219 = (_e216 / vec3(_e217));
    let _e221 = center_1[3u];
    return vec4<f32>(_e219.x, _e219.y, _e219.z, _e221);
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

    let _e68 = textureDimensions(effectAuxTexture, 0i);
    blocks = vec2<i32>(_e68);
    sum_1 = 0f;
    weight = 0f;
    y_2 = 0i;
    loop {
        let _e70 = y_2;
        let _e72 = blocks[1u];
        if (_e70 < _e72) {
            x_2 = 0i;
            loop {
                let _e74 = x_2;
                let _e76 = blocks[0u];
                if (_e74 < _e76) {
                    let _e78 = x_2;
                    let _e79 = y_2;
                    let _e81 = textureLoad(effectAuxTexture, vec2<i32>(_e78, _e79), 0i);
                    m_2 = _e81;
                    let _e83 = m_2[0u];
                    let _e85 = m_2[1u];
                    let _e87 = sum_1;
                    sum_1 = (_e87 + (_e83 * _e85));
                    let _e90 = m_2[1u];
                    let _e91 = weight;
                    weight = (_e91 + _e90);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e93 = x_2;
                    x_2 = (_e93 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e95 = y_2;
            y_2 = (_e95 + 1i);
        }
    }
    let _e97 = sum_1;
    let _e98 = weight;
    mean = (_e97 / max(_e98, 0.000001f));
    let _e103 = unnamed.effectData[0i];
    range = _e103;
    let _e104 = mean;
    let _e107 = range[0u];
    let _e109 = range[1u];
    target_ = clamp((-2.473931f - _e104), _e107, _e109);
    let _e111 = textureLoad(effectExtraTexture, vec2<i32>(0i, 0i), 0i);
    previous = _e111.x;
    let _e113 = target_;
    adapted = _e113;
    let _e117 = unnamed.effectData[1i][1u];
    if (_e117 < 0.5f) {
        let _e119 = target_;
        let _e120 = previous;
        if (_e119 > _e120) {
            let _e123 = range[3u];
            local_4 = _e123;
        } else {
            let _e125 = range[2u];
            local_4 = _e125;
        }
        let _e126 = local_4;
        rate = _e126;
        let _e127 = previous;
        let _e128 = target_;
        let _e129 = previous;
        let _e134 = unnamed.effectData[1i][0u];
        let _e136 = rate;
        adapted = (_e127 + ((_e128 - _e129) * (1f - exp((-(_e134) * _e136)))));
    }
    let _e142 = adapted;
    let _e143 = target_;
    let _e144 = mean;
    return vec4<f32>(_e142, _e143, _e144, 1f);
}

fn logLight_u0028_vi2_u003b(p_6: ptr<function, vec2<i32>>) -> f32 {
    var l_2: f32;

    let _e57 = (*p_6);
    let _e58 = textureLoad(effectSourceTexture, _e57, 0i);
    l_2 = dot(max(_e58.xyz, vec3<f32>(0f, 0f, 0f)), vec3<f32>(0.2126f, 0.7152f, 0.0722f));
    let _e62 = l_2;
    return clamp(log2(max(_e62, 0.000000000000000000000000000001f)), -10f, 14f);
}

fn meterBlock_u0028_() -> vec4<f32> {
    var size_7: vec2<i32>;
    var block: vec2<i32>;
    var param_79: i32;
    var end_1: vec2<i32>;
    var sum_2: f32;
    var y_3: i32;
    var x_3: i32;
    var param_80: vec2<i32>;
    var param_81: vec2<i32>;
    var param_82: vec2<i32>;
    var param_83: vec2<i32>;
    var param_84: vec2<i32>;
    var param_85: vec2<i32>;
    var param_86: vec2<i32>;
    var param_87: vec2<i32>;
    var param_88: vec2<i32>;
    var count: f32;
    var local_5: f32;

    let _e73 = textureDimensions(effectSourceTexture, 0i);
    size_7 = vec2<i32>(_e73);
    let _e77 = unnamed.effectMode[1u];
    param_79 = i32(_e77);
    let _e79 = topDown_u0028_i1_u003b((&param_79));
    block = (_e79 * vec2(16i));
    let _e82 = block;
    let _e85 = size_7;
    end_1 = min((_e82 + vec2(16i)), _e85);
    sum_2 = 0f;
    let _e88 = block[1u];
    y_3 = _e88;
    loop {
        let _e89 = y_3;
        let _e91 = end_1[1u];
        if (_e89 < _e91) {
            let _e94 = block[0u];
            x_3 = _e94;
            loop {
                let _e95 = x_3;
                let _e98 = end_1[0u];
                if ((_e95 + 7i) < _e98) {
                    let _e100 = x_3;
                    let _e101 = y_3;
                    param_80 = vec2<i32>(_e100, _e101);
                    let _e103 = logLight_u0028_vi2_u003b((&param_80));
                    let _e104 = sum_2;
                    sum_2 = (_e104 + _e103);
                    let _e106 = x_3;
                    let _e108 = y_3;
                    param_81 = vec2<i32>((_e106 + 1i), _e108);
                    let _e110 = logLight_u0028_vi2_u003b((&param_81));
                    let _e111 = sum_2;
                    sum_2 = (_e111 + _e110);
                    let _e113 = x_3;
                    let _e115 = y_3;
                    param_82 = vec2<i32>((_e113 + 2i), _e115);
                    let _e117 = logLight_u0028_vi2_u003b((&param_82));
                    let _e118 = sum_2;
                    sum_2 = (_e118 + _e117);
                    let _e120 = x_3;
                    let _e122 = y_3;
                    param_83 = vec2<i32>((_e120 + 3i), _e122);
                    let _e124 = logLight_u0028_vi2_u003b((&param_83));
                    let _e125 = sum_2;
                    sum_2 = (_e125 + _e124);
                    let _e127 = x_3;
                    let _e129 = y_3;
                    param_84 = vec2<i32>((_e127 + 4i), _e129);
                    let _e131 = logLight_u0028_vi2_u003b((&param_84));
                    let _e132 = sum_2;
                    sum_2 = (_e132 + _e131);
                    let _e134 = x_3;
                    let _e136 = y_3;
                    param_85 = vec2<i32>((_e134 + 5i), _e136);
                    let _e138 = logLight_u0028_vi2_u003b((&param_85));
                    let _e139 = sum_2;
                    sum_2 = (_e139 + _e138);
                    let _e141 = x_3;
                    let _e143 = y_3;
                    param_86 = vec2<i32>((_e141 + 6i), _e143);
                    let _e145 = logLight_u0028_vi2_u003b((&param_86));
                    let _e146 = sum_2;
                    sum_2 = (_e146 + _e145);
                    let _e148 = x_3;
                    let _e150 = y_3;
                    param_87 = vec2<i32>((_e148 + 7i), _e150);
                    let _e152 = logLight_u0028_vi2_u003b((&param_87));
                    let _e153 = sum_2;
                    sum_2 = (_e153 + _e152);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e155 = x_3;
                    x_3 = (_e155 + 8i);
                }
            }
            loop {
                let _e157 = x_3;
                let _e159 = end_1[0u];
                if (_e157 < _e159) {
                    let _e161 = x_3;
                    let _e162 = y_3;
                    param_88 = vec2<i32>(_e161, _e162);
                    let _e164 = logLight_u0028_vi2_u003b((&param_88));
                    let _e165 = sum_2;
                    sum_2 = (_e165 + _e164);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e167 = x_3;
                    x_3 = (_e167 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e169 = y_3;
            y_3 = (_e169 + 1i);
        }
    }
    let _e172 = end_1[0u];
    let _e174 = block[0u];
    let _e177 = end_1[1u];
    let _e179 = block[1u];
    count = f32(((_e172 - _e174) * (_e177 - _e179)));
    let _e183 = count;
    if (_e183 > 0f) {
        let _e185 = sum_2;
        let _e186 = count;
        local_5 = (_e185 / _e186);
    } else {
        local_5 = 0f;
    }
    let _e188 = local_5;
    let _e189 = count;
    return vec4<f32>(_e188, (_e189 / 256f), 0f, 1f);
}

fn main_1() {
    var mode: i32;

    let _e58 = unnamed.effectMode[0u];
    mode = i32(_e58);
    let _e60 = mode;
    if (_e60 == 0i) {
        let _e62 = meterBlock_u0028_();
        pixel = _e62;
    } else {
        let _e63 = mode;
        if (_e63 == 1i) {
            let _e65 = adapt_u0028_();
            pixel = _e65;
        } else {
            let _e66 = mode;
            if (_e66 == 2i) {
                let _e68 = focus_u0028_();
                pixel = _e68;
            } else {
                let _e69 = mode;
                if (_e69 == 3i) {
                    let _e71 = blurTile_u0028_();
                    pixel = _e71;
                } else {
                    let _e72 = blurGather_u0028_();
                    pixel = _e72;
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
