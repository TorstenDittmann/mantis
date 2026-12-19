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
    let _e50 = (*speed);
    let _e52 = (*speed);
    let _e54 = (*gap);
    return (1f - smoothstep((0.95f * _e50), (1.05f * _e52), _e54));
}

fn cone_u0028_f1_u003b_f1_u003b(gap_1: ptr<function, f32>, speed_1: ptr<function, f32>) -> f32 {
    let _e50 = (*gap_1);
    let _e51 = (*speed_1);
    return clamp((1f - (_e50 / _e51)), 0f, 1f);
}

fn streak_u0028_vf4_u003b_vi2_u003b(motion: ptr<function, vec4<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var v: vec2<f32>;
    var l: f32;
    var local: vec2<f32>;

    let _e54 = (*motion)[3u];
    if (_e54 < 0.75f) {
        return vec2<f32>(0f, 0f);
    }
    let _e56 = (*motion);
    let _e59 = (*size)[0u];
    let _e63 = (*size)[1u];
    let _e71 = unnamed.effectData[0i][0u];
    v = ((_e56.xy * vec2<f32>((0.5f * f32(_e59)), (-0.5f * f32(_e63)))) * (0.5f * _e71));
    let _e74 = v;
    l = length(_e74);
    let _e76 = l;
    let _e80 = unnamed.effectData[0i][1u];
    if (_e76 > _e80) {
        let _e82 = v;
        let _e86 = unnamed.effectData[0i][1u];
        let _e87 = l;
        local = (_e82 * (_e86 / _e87));
    } else {
        let _e90 = v;
        local = _e90;
    }
    let _e91 = local;
    return _e91;
}

fn fetchCoord_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec2<i32> {
    let _e50 = (*p);
    let _e51 = (*size_1);
    (*p) = clamp(_e50, vec2<i32>(0i, 0i), (_e51 - vec2(1i)));
    let _e55 = (*p);
    return _e55;
}

fn topDown_u0028_i1_u003b(height: ptr<function, i32>) -> vec2<i32> {
    var p_1: vec2<i32>;

    let _e50 = gl_FragCoord_1;
    p_1 = vec2<i32>(_e50.xy);
    let _e53 = p_1;
    return _e53;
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
    var phi_785_: bool;

    let _e98 = textureDimensions(effectSourceTexture, 0i);
    size_2 = vec2<i32>(_e98);
    let _e101 = size_2[1u];
    param = _e101;
    let _e102 = topDown_u0028_i1_u003b((&param));
    p_2 = _e102;
    let _e103 = p_2;
    tile = (_e103 / vec2(32i));
    dominant = vec2<f32>(0f, 0f);
    y = -1i;
    loop {
        let _e106 = y;
        if (_e106 <= 1i) {
            x = -1i;
            loop {
                let _e108 = x;
                if (_e108 <= 1i) {
                    let _e110 = tile;
                    let _e111 = x;
                    let _e112 = y;
                    t = (_e110 + vec2<i32>(_e111, _e112));
                    let _e115 = t;
                    let _e117 = any((_e115 < vec2<i32>(0i, 0i)));
                    phi_785_ = _e117;
                    if !(_e117) {
                        let _e119 = t;
                        let _e120 = textureDimensions(effectExtraTexture, 0i);
                        phi_785_ = any((_e119 >= vec2<i32>(_e120)));
                    }
                    let _e125 = phi_785_;
                    if _e125 {
                        continue;
                    }
                    let _e126 = textureDimensions(effectExtraTexture, 0i);
                    let _e128 = t;
                    param_1 = _e128;
                    param_2 = vec2<i32>(_e126);
                    let _e129 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_1), (&param_2));
                    let _e130 = textureLoad(effectExtraTexture, _e129, 0i);
                    v_1 = _e130.xy;
                    let _e132 = v_1;
                    let _e133 = v_1;
                    let _e135 = dominant;
                    let _e136 = dominant;
                    if (dot(_e132, _e133) > dot(_e135, _e136)) {
                        let _e139 = v_1;
                        dominant = _e139;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e140 = x;
                    x = (_e140 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e142 = y;
            y = (_e142 + 1i);
        }
    }
    let _e144 = textureDimensions(effectSourceTexture, 0i);
    let _e146 = p_2;
    param_3 = _e146;
    param_4 = vec2<i32>(_e144);
    let _e147 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_3), (&param_4));
    let _e148 = textureLoad(effectSourceTexture, _e147, 0i);
    center = _e148;
    let _e149 = dominant;
    reach = length(_e149);
    let _e151 = reach;
    if (_e151 < 0.5f) {
        let _e153 = center;
        return _e153;
    }
    let _e154 = textureDimensions(effectAuxTexture, 0i);
    let _e156 = p_2;
    param_5 = _e156;
    param_6 = vec2<i32>(_e154);
    let _e157 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_5), (&param_6));
    let _e158 = textureLoad(effectAuxTexture, _e157, 0i);
    motion_1 = _e158;
    let _e159 = motion_1;
    param_7 = _e159;
    let _e160 = size_2;
    param_8 = _e160;
    let _e161 = streak_u0028_vf4_u003b_vi2_u003b((&param_7), (&param_8));
    speed_2 = max(length(_e161), 0.5f);
    let _e165 = motion_1[3u];
    if (_e165 > 0f) {
        let _e168 = motion_1[2u];
        local_1 = _e168;
    } else {
        local_1 = 1f;
    }
    let _e169 = local_1;
    depth = _e169;
    let _e170 = speed_2;
    total = (1f / _e170);
    let _e172 = center;
    let _e174 = total;
    sum = (_e172.xyz * _e174);
    i = 0i;
    loop {
        let _e176 = i;
        if (_e176 < 16i) {
            let _e178 = i;
            t_1 = (-1f + (((2f * f32(_e178)) + 1f) / 16f));
            let _e184 = p_2;
            let _e185 = dominant;
            let _e186 = t_1;
            let _e193 = size_2;
            q = clamp((_e184 + vec2<i32>(floor(((_e185 * _e186) + vec2(0.5f))))), vec2<i32>(0i, 0i), (_e193 - vec2(1i)));
            let _e197 = textureDimensions(effectAuxTexture, 0i);
            let _e199 = q;
            param_9 = _e199;
            param_10 = vec2<i32>(_e197);
            let _e200 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_9), (&param_10));
            let _e201 = textureLoad(effectAuxTexture, _e200, 0i);
            m = _e201;
            let _e202 = m;
            param_11 = _e202;
            let _e203 = size_2;
            param_12 = _e203;
            let _e204 = streak_u0028_vf4_u003b_vi2_u003b((&param_11), (&param_12));
            s = max(length(_e204), 0.5f);
            let _e208 = m[3u];
            if (_e208 > 0f) {
                let _e211 = m[2u];
                local_2 = _e211;
            } else {
                local_2 = 1f;
            }
            let _e212 = local_2;
            d = _e212;
            let _e213 = t_1;
            let _e215 = reach;
            gap_2 = (abs(_e213) * _e215);
            let _e217 = d;
            let _e218 = depth;
            front = select(0f, 1f, (_e217 < _e218));
            let _e221 = d;
            let _e222 = depth;
            back = select(0f, 1f, (_e221 > _e222));
            let _e225 = front;
            let _e226 = gap_2;
            param_13 = _e226;
            let _e227 = s;
            param_14 = _e227;
            let _e228 = cone_u0028_f1_u003b_f1_u003b((&param_13), (&param_14));
            let _e230 = back;
            let _e231 = gap_2;
            param_15 = _e231;
            let _e232 = speed_2;
            param_16 = _e232;
            let _e233 = cone_u0028_f1_u003b_f1_u003b((&param_15), (&param_16));
            let _e236 = gap_2;
            param_17 = _e236;
            let _e237 = s;
            param_18 = _e237;
            let _e238 = cylinder_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e239 = gap_2;
            param_19 = _e239;
            let _e240 = speed_2;
            param_20 = _e240;
            let _e241 = cylinder_u0028_f1_u003b_f1_u003b((&param_19), (&param_20));
            w = (((_e225 * _e228) + (_e230 * _e233)) + ((_e238 * _e241) * 2f));
            let _e245 = textureDimensions(effectSourceTexture, 0i);
            let _e247 = q;
            param_21 = _e247;
            param_22 = vec2<i32>(_e245);
            let _e248 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_21), (&param_22));
            let _e249 = textureLoad(effectSourceTexture, _e248, 0i);
            let _e251 = w;
            let _e253 = sum;
            sum = (_e253 + (_e249.xyz * _e251));
            let _e255 = w;
            let _e256 = total;
            total = (_e256 + _e255);
            continue;
        } else {
            break;
        }
        continuing {
            let _e258 = i;
            i = (_e258 + 1i);
        }
    }
    let _e260 = sum;
    let _e261 = total;
    let _e263 = (_e260 / vec3(_e261));
    let _e265 = center[3u];
    return vec4<f32>(_e263.x, _e263.y, _e263.z, _e265);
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
    var phi_669_: bool;

    let _e62 = textureDimensions(effectAuxTexture, 0i);
    size_3 = vec2<i32>(_e62);
    let _e66 = unnamed.effectMode[1u];
    param_23 = i32(_e66);
    let _e68 = topDown_u0028_i1_u003b((&param_23));
    tile_1 = (_e68 * vec2(32i));
    best = vec2<f32>(0f, 0f);
    longest = 0f;
    y_1 = 0i;
    loop {
        let _e71 = y_1;
        if (_e71 < 32i) {
            x_1 = 0i;
            loop {
                let _e73 = x_1;
                if (_e73 < 32i) {
                    let _e75 = tile_1;
                    let _e76 = x_1;
                    let _e77 = y_1;
                    p_3 = (_e75 + vec2<i32>(_e76, _e77));
                    let _e81 = p_3[0u];
                    let _e83 = size_3[0u];
                    let _e84 = (_e81 >= _e83);
                    phi_669_ = _e84;
                    if !(_e84) {
                        let _e87 = p_3[1u];
                        let _e89 = size_3[1u];
                        phi_669_ = (_e87 >= _e89);
                    }
                    let _e92 = phi_669_;
                    if _e92 {
                        continue;
                    }
                    let _e93 = textureDimensions(effectAuxTexture, 0i);
                    let _e95 = p_3;
                    param_24 = _e95;
                    param_25 = vec2<i32>(_e93);
                    let _e96 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_24), (&param_25));
                    let _e97 = textureLoad(effectAuxTexture, _e96, 0i);
                    param_26 = _e97;
                    let _e98 = size_3;
                    param_27 = _e98;
                    let _e99 = streak_u0028_vf4_u003b_vi2_u003b((&param_26), (&param_27));
                    v_2 = _e99;
                    let _e100 = v_2;
                    let _e101 = v_2;
                    l_1 = dot(_e100, _e101);
                    let _e103 = l_1;
                    let _e104 = longest;
                    if (_e103 > _e104) {
                        let _e106 = l_1;
                        longest = _e106;
                        let _e107 = v_2;
                        best = _e107;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e108 = x_1;
                    x_1 = (_e108 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e110 = y_1;
            y_1 = (_e110 + 1i);
        }
    }
    let _e112 = best;
    return vec4<f32>(_e112.x, _e112.y, 0f, 1f);
}

fn confusion_u0028_f1_u003b(depth_1: ptr<function, f32>) -> f32 {
    var focus: vec4<f32>;

    let _e52 = unnamed.effectData[0i];
    focus = _e52;
    let _e53 = (*depth_1);
    if (_e53 >= 100000000000000000000000000000f) {
        let _e56 = focus[2u];
        return _e56;
    }
    let _e58 = focus[2u];
    let _e59 = (*depth_1);
    let _e61 = focus[0u];
    let _e65 = focus[1u];
    let _e68 = (*depth_1);
    return (_e58 * min((max((abs((_e59 - _e61)) - _e65), 0f) / max(_e68, 0.0001f)), 1f));
}

fn viewDepth_u0028_vi2_u003b_vi2_u003b(p_4: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> f32 {
    var d_1: f32;
    var param_28: vec2<i32>;
    var param_29: vec2<i32>;
    var ndc: vec2<f32>;
    var w_1: f32;
    var local_3: f32;

    let _e56 = textureDimensions(effectAuxTexture, 0i);
    let _e58 = (*p_4);
    param_28 = _e58;
    param_29 = vec2<i32>(_e56);
    let _e59 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_28), (&param_29));
    let _e60 = textureLoad(effectAuxTexture, _e59, 0i);
    d_1 = _e60.x;
    let _e62 = d_1;
    if (_e62 >= 1f) {
        return 1000000000000000000000000000000f;
    }
    let _e65 = (*p_4)[0u];
    let _e69 = (*size_4)[0u];
    let _e75 = (*p_4)[1u];
    let _e79 = (*size_4)[1u];
    ndc = vec2<f32>(((((f32(_e65) + 0.5f) / f32(_e69)) * 2f) - 1f), (1f - (((f32(_e75) + 0.5f) / f32(_e79)) * 2f)));
    let _e87 = unnamed.effectData[1i];
    let _e88 = ndc;
    let _e89 = d_1;
    w_1 = dot(_e87, vec4<f32>(_e88.x, _e88.y, _e89, 1f));
    let _e94 = w_1;
    if (_e94 > 0f) {
        let _e96 = w_1;
        local_3 = (1f / _e96);
    } else {
        local_3 = 1000000000000000000000000000000f;
    }
    let _e98 = local_3;
    return _e98;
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

    let _e73 = textureDimensions(effectSourceTexture, 0i);
    size_5 = vec2<i32>(_e73);
    let _e76 = size_5[1u];
    param_30 = _e76;
    let _e77 = topDown_u0028_i1_u003b((&param_30));
    p_5 = _e77;
    let _e78 = p_5;
    param_31 = _e78;
    let _e79 = size_5;
    param_32 = _e79;
    let _e80 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
    depth_2 = _e80;
    let _e81 = depth_2;
    param_33 = _e81;
    let _e82 = confusion_u0028_f1_u003b((&param_33));
    blur = _e82;
    let _e83 = textureDimensions(effectSourceTexture, 0i);
    let _e85 = p_5;
    param_34 = _e85;
    param_35 = vec2<i32>(_e83);
    let _e86 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_34), (&param_35));
    let _e87 = textureLoad(effectSourceTexture, _e86, 0i);
    center_1 = _e87;
    let _e88 = center_1;
    color = _e88.xyz;
    total_1 = 1f;
    let _e93 = unnamed.effectData[0i][2u];
    soft = max(0.5f, (_e93 / 16f));
    i_1 = 0i;
    loop {
        let _e96 = i_1;
        if (_e96 < 48i) {
            let _e98 = i_1;
            let _e101 = unnamed.effectTaps[_e98];
            tap = _e101;
            let _e102 = p_5;
            let _e103 = tap;
            let _e107 = size_5;
            q_1 = clamp((_e102 + vec2<i32>(_e103.xy)), vec2<i32>(0i, 0i), (_e107 - vec2(1i)));
            let _e111 = q_1;
            param_36 = _e111;
            let _e112 = size_5;
            param_37 = _e112;
            let _e113 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_36), (&param_37));
            d_2 = _e113;
            let _e114 = d_2;
            param_38 = _e114;
            let _e115 = confusion_u0028_f1_u003b((&param_38));
            b = _e115;
            let _e116 = d_2;
            let _e117 = depth_2;
            if (_e116 > _e117) {
                let _e119 = b;
                let _e120 = blur;
                b = min(_e119, (2f * _e120));
            }
            let _e124 = tap[2u];
            let _e125 = soft;
            let _e128 = tap[2u];
            let _e129 = soft;
            let _e131 = b;
            m_1 = smoothstep((_e124 - _e125), (_e128 + _e129), _e131);
            let _e133 = color;
            let _e134 = total_1;
            let _e137 = textureDimensions(effectSourceTexture, 0i);
            let _e139 = q_1;
            param_39 = _e139;
            param_40 = vec2<i32>(_e137);
            let _e140 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_39), (&param_40));
            let _e141 = textureLoad(effectSourceTexture, _e140, 0i);
            let _e143 = m_1;
            let _e146 = color;
            color = (_e146 + mix((_e133 / vec3(_e134)), _e141.xyz, vec3(_e143)));
            let _e148 = total_1;
            total_1 = (_e148 + 1f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e150 = i_1;
            i_1 = (_e150 + 1i);
        }
    }
    let _e152 = color;
    let _e153 = total_1;
    let _e155 = (_e152 / vec3(_e153));
    let _e157 = center_1[3u];
    return vec4<f32>(_e155.x, _e155.y, _e155.z, _e157);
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

    let _e61 = textureDimensions(effectAuxTexture, 0i);
    blocks = vec2<i32>(_e61);
    sum_1 = 0f;
    weight = 0f;
    y_2 = 0i;
    loop {
        let _e63 = y_2;
        let _e65 = blocks[1u];
        if (_e63 < _e65) {
            x_2 = 0i;
            loop {
                let _e67 = x_2;
                let _e69 = blocks[0u];
                if (_e67 < _e69) {
                    let _e71 = x_2;
                    let _e72 = y_2;
                    let _e74 = textureLoad(effectAuxTexture, vec2<i32>(_e71, _e72), 0i);
                    m_2 = _e74;
                    let _e76 = m_2[0u];
                    let _e78 = m_2[1u];
                    let _e80 = sum_1;
                    sum_1 = (_e80 + (_e76 * _e78));
                    let _e83 = m_2[1u];
                    let _e84 = weight;
                    weight = (_e84 + _e83);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e86 = x_2;
                    x_2 = (_e86 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e88 = y_2;
            y_2 = (_e88 + 1i);
        }
    }
    let _e90 = sum_1;
    let _e91 = weight;
    mean = (_e90 / max(_e91, 0.000001f));
    let _e96 = unnamed.effectData[0i];
    range = _e96;
    let _e97 = mean;
    let _e100 = range[0u];
    let _e102 = range[1u];
    target_ = clamp((-2.473931f - _e97), _e100, _e102);
    let _e104 = textureLoad(effectExtraTexture, vec2<i32>(0i, 0i), 0i);
    previous = _e104.x;
    let _e106 = target_;
    adapted = _e106;
    let _e110 = unnamed.effectData[1i][1u];
    if (_e110 < 0.5f) {
        let _e112 = target_;
        let _e113 = previous;
        if (_e112 > _e113) {
            let _e116 = range[3u];
            local_4 = _e116;
        } else {
            let _e118 = range[2u];
            local_4 = _e118;
        }
        let _e119 = local_4;
        rate = _e119;
        let _e120 = previous;
        let _e121 = target_;
        let _e122 = previous;
        let _e127 = unnamed.effectData[1i][0u];
        let _e129 = rate;
        adapted = (_e120 + ((_e121 - _e122) * (1f - exp((-(_e127) * _e129)))));
    }
    let _e135 = adapted;
    let _e136 = target_;
    let _e137 = mean;
    return vec4<f32>(_e135, _e136, _e137, 1f);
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

    let _e60 = textureDimensions(effectSourceTexture, 0i);
    size_6 = vec2<i32>(_e60);
    let _e64 = unnamed.effectMode[1u];
    param_41 = i32(_e64);
    let _e66 = topDown_u0028_i1_u003b((&param_41));
    block = (_e66 * vec2(16i));
    sum_2 = 0f;
    count = 0f;
    y_3 = 0i;
    loop {
        let _e69 = y_3;
        if (_e69 < 16i) {
            x_3 = 0i;
            loop {
                let _e71 = x_3;
                if (_e71 < 16i) {
                    let _e73 = block;
                    let _e74 = x_3;
                    let _e75 = y_3;
                    p_6 = (_e73 + vec2<i32>(_e74, _e75));
                    let _e79 = p_6[0u];
                    let _e81 = size_6[0u];
                    let _e82 = (_e79 >= _e81);
                    phi_150_ = _e82;
                    if !(_e82) {
                        let _e85 = p_6[1u];
                        let _e87 = size_6[1u];
                        phi_150_ = (_e85 >= _e87);
                    }
                    let _e90 = phi_150_;
                    if _e90 {
                        continue;
                    }
                    let _e91 = textureDimensions(effectSourceTexture, 0i);
                    let _e93 = p_6;
                    param_42 = _e93;
                    param_43 = vec2<i32>(_e91);
                    let _e94 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_42), (&param_43));
                    let _e95 = textureLoad(effectSourceTexture, _e94, 0i);
                    l_2 = dot(max(_e95.xyz, vec3<f32>(0f, 0f, 0f)), vec3<f32>(0.2126f, 0.7152f, 0.0722f));
                    let _e99 = l_2;
                    let _e103 = sum_2;
                    sum_2 = (_e103 + clamp(log2(max(_e99, 0.000000000000000000000000000001f)), -10f, 14f));
                    let _e105 = count;
                    count = (_e105 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e107 = x_3;
                    x_3 = (_e107 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e109 = y_3;
            y_3 = (_e109 + 1i);
        }
    }
    let _e111 = count;
    if (_e111 > 0f) {
        let _e113 = sum_2;
        let _e114 = count;
        local_5 = (_e113 / _e114);
    } else {
        local_5 = 0f;
    }
    let _e116 = local_5;
    let _e117 = count;
    return vec4<f32>(_e116, (_e117 / 256f), 0f, 1f);
}

fn main_1() {
    var mode: i32;

    let _e51 = unnamed.effectMode[0u];
    mode = i32(_e51);
    let _e53 = mode;
    if (_e53 == 0i) {
        let _e55 = meterBlock_u0028_();
        pixel = _e55;
    } else {
        let _e56 = mode;
        if (_e56 == 1i) {
            let _e58 = adapt_u0028_();
            pixel = _e58;
        } else {
            let _e59 = mode;
            if (_e59 == 2i) {
                let _e61 = focus_u0028_();
                pixel = _e61;
            } else {
                let _e62 = mode;
                if (_e62 == 3i) {
                    let _e64 = blurTile_u0028_();
                    pixel = _e64;
                } else {
                    let _e65 = blurGather_u0028_();
                    pixel = _e65;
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
