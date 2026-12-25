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
    let _e56 = (*speed);
    let _e58 = (*speed);
    let _e60 = (*gap);
    return (1f - smoothstep((0.95f * _e56), (1.05f * _e58), _e60));
}

fn cone_u0028_f1_u003b_f1_u003b(gap_1: ptr<function, f32>, speed_1: ptr<function, f32>) -> f32 {
    let _e56 = (*gap_1);
    let _e57 = (*speed_1);
    return clamp((1f - (_e56 / _e57)), 0f, 1f);
}

fn streak_u0028_vf4_u003b_vi2_u003b(motion: ptr<function, vec4<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var v: vec2<f32>;
    var l: f32;
    var local: vec2<f32>;

    let _e60 = (*motion)[3u];
    if (_e60 < 0.75f) {
        return vec2<f32>(0f, 0f);
    }
    let _e62 = (*motion);
    let _e65 = (*size)[0u];
    let _e69 = (*size)[1u];
    let _e77 = unnamed.effectData[0i][0u];
    v = ((_e62.xy * vec2<f32>((0.5f * f32(_e65)), (-0.5f * f32(_e69)))) * (0.5f * _e77));
    let _e80 = v;
    l = length(_e80);
    let _e82 = l;
    let _e86 = unnamed.effectData[0i][1u];
    if (_e82 > _e86) {
        let _e88 = v;
        let _e92 = unnamed.effectData[0i][1u];
        let _e93 = l;
        local = (_e88 * (_e92 / _e93));
    } else {
        let _e96 = v;
        local = _e96;
    }
    let _e97 = local;
    return _e97;
}

fn fetchCoord_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec2<i32> {
    let _e56 = (*p);
    let _e57 = (*size_1);
    (*p) = clamp(_e56, vec2<i32>(0i, 0i), (_e57 - vec2(1i)));
    let _e61 = (*p);
    return _e61;
}

fn topDown_u0028_i1_u003b(height: ptr<function, i32>) -> vec2<i32> {
    var p_1: vec2<i32>;

    let _e56 = gl_FragCoord_1;
    p_1 = vec2<i32>(_e56.xy);
    let _e59 = p_1;
    return _e59;
}

fn blurGather_u0028_() -> vec4<f32> {
    var size_2: vec2<i32>;
    var p_2: vec2<i32>;
    var param: i32;
    var world: vec2<i32>;
    var grow: vec2<f32>;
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
    var phi_815_: bool;

    let _e106 = textureDimensions(effectSourceTexture, 0i);
    size_2 = vec2<i32>(_e106);
    let _e109 = size_2[1u];
    param = _e109;
    let _e110 = topDown_u0028_i1_u003b((&param));
    p_2 = _e110;
    let _e111 = textureDimensions(effectAuxTexture, 0i);
    world = vec2<i32>(_e111);
    let _e113 = size_2;
    let _e115 = world;
    grow = (vec2<f32>(_e113) / vec2<f32>(_e115));
    let _e118 = p_2;
    let _e120 = grow;
    tile = (vec2<i32>((vec2<f32>(_e118) / _e120)) / vec2(32i));
    dominant = vec2<f32>(0f, 0f);
    y = -1i;
    loop {
        let _e125 = y;
        if (_e125 <= 1i) {
            x = -1i;
            loop {
                let _e127 = x;
                if (_e127 <= 1i) {
                    let _e129 = tile;
                    let _e130 = x;
                    let _e131 = y;
                    t = (_e129 + vec2<i32>(_e130, _e131));
                    let _e134 = t;
                    let _e136 = any((_e134 < vec2<i32>(0i, 0i)));
                    phi_815_ = _e136;
                    if !(_e136) {
                        let _e138 = t;
                        let _e139 = textureDimensions(effectExtraTexture, 0i);
                        phi_815_ = any((_e138 >= vec2<i32>(_e139)));
                    }
                    let _e144 = phi_815_;
                    if _e144 {
                        continue;
                    }
                    let _e145 = textureDimensions(effectExtraTexture, 0i);
                    let _e147 = t;
                    param_1 = _e147;
                    param_2 = vec2<i32>(_e145);
                    let _e148 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_1), (&param_2));
                    let _e149 = textureLoad(effectExtraTexture, _e148, 0i);
                    v_1 = _e149.xy;
                    let _e151 = v_1;
                    let _e152 = v_1;
                    let _e154 = dominant;
                    let _e155 = dominant;
                    if (dot(_e151, _e152) > dot(_e154, _e155)) {
                        let _e158 = v_1;
                        dominant = _e158;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e159 = x;
                    x = (_e159 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e161 = y;
            y = (_e161 + 1i);
        }
    }
    let _e163 = textureDimensions(effectSourceTexture, 0i);
    let _e165 = p_2;
    param_3 = _e165;
    param_4 = vec2<i32>(_e163);
    let _e166 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_3), (&param_4));
    let _e167 = textureLoad(effectSourceTexture, _e166, 0i);
    center = _e167;
    let _e168 = grow;
    let _e169 = dominant;
    dominant = (_e169 * _e168);
    let _e171 = dominant;
    reach = length(_e171);
    let _e173 = reach;
    if (_e173 < 0.5f) {
        let _e175 = center;
        return _e175;
    }
    let _e176 = p_2;
    let _e180 = grow;
    let _e183 = textureDimensions(effectAuxTexture, 0i);
    param_5 = vec2<i32>(((vec2<f32>(_e176) + vec2(0.5f)) / _e180));
    param_6 = vec2<i32>(_e183);
    let _e185 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_5), (&param_6));
    let _e186 = textureLoad(effectAuxTexture, _e185, 0i);
    motion_1 = _e186;
    let _e187 = motion_1;
    param_7 = _e187;
    let _e188 = world;
    param_8 = _e188;
    let _e189 = streak_u0028_vf4_u003b_vi2_u003b((&param_7), (&param_8));
    let _e190 = grow;
    speed_2 = max(length((_e189 * _e190)), 0.5f);
    let _e195 = motion_1[3u];
    if (_e195 > 0f) {
        let _e198 = motion_1[2u];
        local_1 = _e198;
    } else {
        local_1 = 0f;
    }
    let _e199 = local_1;
    depth = _e199;
    let _e200 = speed_2;
    total = (1f / _e200);
    let _e202 = center;
    let _e204 = total;
    sum = (_e202.xyz * _e204);
    i = 0i;
    loop {
        let _e206 = i;
        if (_e206 < 16i) {
            let _e208 = i;
            t_1 = (-1f + (((2f * f32(_e208)) + 1f) / 16f));
            let _e214 = p_2;
            let _e215 = dominant;
            let _e216 = t_1;
            let _e223 = size_2;
            q = clamp((_e214 + vec2<i32>(floor(((_e215 * _e216) + vec2(0.5f))))), vec2<i32>(0i, 0i), (_e223 - vec2(1i)));
            let _e227 = q;
            let _e231 = grow;
            let _e234 = textureDimensions(effectAuxTexture, 0i);
            param_9 = vec2<i32>(((vec2<f32>(_e227) + vec2(0.5f)) / _e231));
            param_10 = vec2<i32>(_e234);
            let _e236 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_9), (&param_10));
            let _e237 = textureLoad(effectAuxTexture, _e236, 0i);
            m = _e237;
            let _e238 = m;
            param_11 = _e238;
            let _e239 = world;
            param_12 = _e239;
            let _e240 = streak_u0028_vf4_u003b_vi2_u003b((&param_11), (&param_12));
            let _e241 = grow;
            s = max(length((_e240 * _e241)), 0.5f);
            let _e246 = m[3u];
            if (_e246 > 0f) {
                let _e249 = m[2u];
                local_2 = _e249;
            } else {
                local_2 = 0f;
            }
            let _e250 = local_2;
            d = _e250;
            let _e251 = t_1;
            let _e253 = reach;
            gap_2 = (abs(_e251) * _e253);
            let _e255 = d;
            let _e256 = depth;
            front = select(0f, 1f, (_e255 > _e256));
            let _e259 = d;
            let _e260 = depth;
            back = select(0f, 1f, (_e259 < _e260));
            let _e263 = front;
            let _e264 = gap_2;
            param_13 = _e264;
            let _e265 = s;
            param_14 = _e265;
            let _e266 = cone_u0028_f1_u003b_f1_u003b((&param_13), (&param_14));
            let _e268 = back;
            let _e269 = gap_2;
            param_15 = _e269;
            let _e270 = speed_2;
            param_16 = _e270;
            let _e271 = cone_u0028_f1_u003b_f1_u003b((&param_15), (&param_16));
            let _e274 = gap_2;
            param_17 = _e274;
            let _e275 = s;
            param_18 = _e275;
            let _e276 = cylinder_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e277 = gap_2;
            param_19 = _e277;
            let _e278 = speed_2;
            param_20 = _e278;
            let _e279 = cylinder_u0028_f1_u003b_f1_u003b((&param_19), (&param_20));
            w = (((_e263 * _e266) + (_e268 * _e271)) + ((_e276 * _e279) * 2f));
            let _e283 = textureDimensions(effectSourceTexture, 0i);
            let _e285 = q;
            param_21 = _e285;
            param_22 = vec2<i32>(_e283);
            let _e286 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_21), (&param_22));
            let _e287 = textureLoad(effectSourceTexture, _e286, 0i);
            let _e289 = w;
            let _e291 = sum;
            sum = (_e291 + (_e287.xyz * _e289));
            let _e293 = w;
            let _e294 = total;
            total = (_e294 + _e293);
            continue;
        } else {
            break;
        }
        continuing {
            let _e296 = i;
            i = (_e296 + 1i);
        }
    }
    let _e298 = sum;
    let _e299 = total;
    let _e301 = (_e298 / vec3(_e299));
    let _e303 = center[3u];
    return vec4<f32>(_e301.x, _e301.y, _e301.z, _e303);
}

fn blurTile_u0028_b1_u003b(rows: ptr<function, bool>) -> vec4<f32> {
    var size_3: vec2<i32>;
    var at: vec2<i32>;
    var stride: vec2<i32>;
    var best: vec2<f32>;
    var longest: f32;
    var k: i32;
    var p_3: vec2<i32>;
    var found: vec4<f32>;
    var param_23: vec2<i32>;
    var param_24: vec2<i32>;
    var v_2: vec2<f32>;
    var local_3: vec2<f32>;
    var param_25: vec4<f32>;
    var param_26: vec2<i32>;
    var l_1: f32;
    var phi_676_: bool;

    let _e70 = textureDimensions(effectAuxTexture, 0i);
    size_3 = vec2<i32>(_e70);
    let _e72 = gl_FragCoord_1;
    at = vec2<i32>(_e72.xy);
    let _e75 = (*rows);
    stride = select(vec2<i32>(0i, 1i), vec2<i32>(1i, 0i), vec2(_e75));
    let _e78 = stride;
    let _e83 = at;
    at = (_e83 * ((_e78 * vec2(31i)) + vec2(1i)));
    best = vec2<f32>(0f, 0f);
    longest = 0f;
    k = 0i;
    loop {
        let _e85 = k;
        if (_e85 < 32i) {
            let _e87 = at;
            let _e88 = k;
            let _e89 = stride;
            p_3 = (_e87 + (vec2(_e88) * _e89));
            let _e94 = p_3[0u];
            let _e96 = size_3[0u];
            let _e97 = (_e94 >= _e96);
            phi_676_ = _e97;
            if !(_e97) {
                let _e100 = p_3[1u];
                let _e102 = size_3[1u];
                phi_676_ = (_e100 >= _e102);
            }
            let _e105 = phi_676_;
            if _e105 {
                break;
            }
            let _e106 = textureDimensions(effectAuxTexture, 0i);
            let _e108 = p_3;
            param_23 = _e108;
            param_24 = vec2<i32>(_e106);
            let _e109 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_23), (&param_24));
            let _e110 = textureLoad(effectAuxTexture, _e109, 0i);
            found = _e110;
            let _e111 = (*rows);
            if _e111 {
                let _e112 = found;
                param_25 = _e112;
                let _e113 = size_3;
                param_26 = _e113;
                let _e114 = streak_u0028_vf4_u003b_vi2_u003b((&param_25), (&param_26));
                local_3 = _e114;
            } else {
                let _e115 = found;
                local_3 = _e115.xy;
            }
            let _e117 = local_3;
            v_2 = _e117;
            let _e118 = v_2;
            let _e119 = v_2;
            l_1 = dot(_e118, _e119);
            let _e121 = l_1;
            let _e122 = longest;
            if (_e121 > _e122) {
                let _e124 = l_1;
                longest = _e124;
                let _e125 = v_2;
                best = _e125;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e126 = k;
            k = (_e126 + 1i);
        }
    }
    let _e128 = best;
    return vec4<f32>(_e128.x, _e128.y, 0f, 1f);
}

fn confusion_u0028_f1_u003b(depth_1: ptr<function, f32>) -> f32 {
    var focus: vec4<f32>;

    let _e58 = unnamed.effectData[0i];
    focus = _e58;
    let _e59 = (*depth_1);
    if (_e59 >= 100000000000000000000000000000f) {
        let _e62 = focus[2u];
        return _e62;
    }
    let _e64 = focus[2u];
    let _e65 = (*depth_1);
    let _e67 = focus[0u];
    let _e71 = focus[1u];
    let _e74 = (*depth_1);
    return (_e64 * min((max((abs((_e65 - _e67)) - _e71), 0f) / max(_e74, 0.0001f)), 1f));
}

fn viewDepth_u0028_vi2_u003b_vi2_u003b(p_4: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> f32 {
    var d_1: f32;
    var param_27: vec2<i32>;
    var param_28: vec2<i32>;
    var ndc: vec2<f32>;
    var w_1: f32;
    var local_4: f32;

    let _e62 = textureDimensions(effectAuxTexture, 0i);
    let _e64 = (*p_4);
    param_27 = _e64;
    param_28 = vec2<i32>(_e62);
    let _e65 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_27), (&param_28));
    let _e66 = textureLoad(effectAuxTexture, _e65, 0i);
    d_1 = _e66.x;
    let _e68 = d_1;
    if (_e68 <= 0f) {
        return 1000000000000000000000000000000f;
    }
    let _e71 = (*p_4)[0u];
    let _e75 = (*size_4)[0u];
    let _e81 = (*p_4)[1u];
    let _e85 = (*size_4)[1u];
    ndc = vec2<f32>(((((f32(_e71) + 0.5f) / f32(_e75)) * 2f) - 1f), (1f - (((f32(_e81) + 0.5f) / f32(_e85)) * 2f)));
    let _e93 = unnamed.effectData[1i];
    let _e94 = ndc;
    let _e95 = d_1;
    w_1 = dot(_e93, vec4<f32>(_e94.x, _e94.y, _e95, 1f));
    let _e100 = w_1;
    if (_e100 > 0f) {
        let _e102 = w_1;
        local_4 = (1f / _e102);
    } else {
        local_4 = 1000000000000000000000000000000f;
    }
    let _e104 = local_4;
    return _e104;
}

fn focus_u0028_() -> vec4<f32> {
    var size_5: vec2<i32>;
    var p_5: vec2<i32>;
    var param_29: i32;
    var depth_2: f32;
    var param_30: vec2<i32>;
    var param_31: vec2<i32>;
    var blur: f32;
    var param_32: f32;
    var center_1: vec4<f32>;
    var param_33: vec2<i32>;
    var param_34: vec2<i32>;
    var color: vec3<f32>;
    var total_1: f32;
    var soft: f32;
    var i_1: i32;
    var tap: vec4<f32>;
    var q_1: vec2<i32>;
    var d_2: f32;
    var param_35: vec2<i32>;
    var param_36: vec2<i32>;
    var b: f32;
    var param_37: f32;
    var m_1: f32;
    var param_38: vec2<i32>;
    var param_39: vec2<i32>;

    let _e79 = textureDimensions(effectSourceTexture, 0i);
    size_5 = vec2<i32>(_e79);
    let _e82 = size_5[1u];
    param_29 = _e82;
    let _e83 = topDown_u0028_i1_u003b((&param_29));
    p_5 = _e83;
    let _e84 = p_5;
    param_30 = _e84;
    let _e85 = size_5;
    param_31 = _e85;
    let _e86 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_30), (&param_31));
    depth_2 = _e86;
    let _e87 = depth_2;
    param_32 = _e87;
    let _e88 = confusion_u0028_f1_u003b((&param_32));
    blur = _e88;
    let _e89 = textureDimensions(effectSourceTexture, 0i);
    let _e91 = p_5;
    param_33 = _e91;
    param_34 = vec2<i32>(_e89);
    let _e92 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_33), (&param_34));
    let _e93 = textureLoad(effectSourceTexture, _e92, 0i);
    center_1 = _e93;
    let _e94 = center_1;
    color = _e94.xyz;
    total_1 = 1f;
    let _e99 = unnamed.effectData[0i][2u];
    soft = max(0.5f, (_e99 / 16f));
    i_1 = 0i;
    loop {
        let _e102 = i_1;
        if (_e102 < 48i) {
            let _e104 = i_1;
            let _e107 = unnamed.effectTaps[_e104];
            tap = _e107;
            let _e108 = p_5;
            let _e109 = tap;
            let _e113 = size_5;
            q_1 = clamp((_e108 + vec2<i32>(_e109.xy)), vec2<i32>(0i, 0i), (_e113 - vec2(1i)));
            let _e117 = q_1;
            param_35 = _e117;
            let _e118 = size_5;
            param_36 = _e118;
            let _e119 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_35), (&param_36));
            d_2 = _e119;
            let _e120 = d_2;
            param_37 = _e120;
            let _e121 = confusion_u0028_f1_u003b((&param_37));
            b = _e121;
            let _e122 = d_2;
            let _e123 = depth_2;
            if (_e122 > _e123) {
                let _e125 = b;
                let _e126 = blur;
                b = min(_e125, (2f * _e126));
            }
            let _e130 = tap[2u];
            let _e131 = soft;
            let _e134 = tap[2u];
            let _e135 = soft;
            let _e137 = b;
            m_1 = smoothstep((_e130 - _e131), (_e134 + _e135), _e137);
            let _e139 = color;
            let _e140 = total_1;
            let _e143 = textureDimensions(effectSourceTexture, 0i);
            let _e145 = q_1;
            param_38 = _e145;
            param_39 = vec2<i32>(_e143);
            let _e146 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_38), (&param_39));
            let _e147 = textureLoad(effectSourceTexture, _e146, 0i);
            let _e149 = m_1;
            let _e152 = color;
            color = (_e152 + mix((_e139 / vec3(_e140)), _e147.xyz, vec3(_e149)));
            let _e154 = total_1;
            total_1 = (_e154 + 1f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e156 = i_1;
            i_1 = (_e156 + 1i);
        }
    }
    let _e158 = color;
    let _e159 = total_1;
    let _e161 = (_e158 / vec3(_e159));
    let _e163 = center_1[3u];
    return vec4<f32>(_e161.x, _e161.y, _e161.z, _e163);
}

fn adapt_u0028_() -> vec4<f32> {
    var blocks: vec2<i32>;
    var sum_1: f32;
    var weight: f32;
    var y_1: i32;
    var x_1: i32;
    var m_2: vec4<f32>;
    var mean: f32;
    var range: vec4<f32>;
    var target_: f32;
    var previous: f32;
    var adapted: f32;
    var rate: f32;
    var local_5: f32;

    let _e67 = textureDimensions(effectAuxTexture, 0i);
    blocks = vec2<i32>(_e67);
    sum_1 = 0f;
    weight = 0f;
    y_1 = 0i;
    loop {
        let _e69 = y_1;
        let _e71 = blocks[1u];
        if (_e69 < _e71) {
            x_1 = 0i;
            loop {
                let _e73 = x_1;
                let _e75 = blocks[0u];
                if (_e73 < _e75) {
                    let _e77 = x_1;
                    let _e78 = y_1;
                    let _e80 = textureLoad(effectAuxTexture, vec2<i32>(_e77, _e78), 0i);
                    m_2 = _e80;
                    let _e82 = m_2[0u];
                    let _e84 = m_2[1u];
                    let _e86 = sum_1;
                    sum_1 = (_e86 + (_e82 * _e84));
                    let _e89 = m_2[1u];
                    let _e90 = weight;
                    weight = (_e90 + _e89);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e92 = x_1;
                    x_1 = (_e92 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e94 = y_1;
            y_1 = (_e94 + 1i);
        }
    }
    let _e96 = sum_1;
    let _e97 = weight;
    mean = (_e96 / max(_e97, 0.000001f));
    let _e102 = unnamed.effectData[0i];
    range = _e102;
    let _e103 = mean;
    let _e106 = range[0u];
    let _e108 = range[1u];
    target_ = clamp((-2.473931f - _e103), _e106, _e108);
    let _e110 = textureLoad(effectExtraTexture, vec2<i32>(0i, 0i), 0i);
    previous = _e110.x;
    let _e112 = target_;
    adapted = _e112;
    let _e116 = unnamed.effectData[1i][1u];
    if (_e116 < 0.5f) {
        let _e118 = target_;
        let _e119 = previous;
        if (_e118 > _e119) {
            let _e122 = range[3u];
            local_5 = _e122;
        } else {
            let _e124 = range[2u];
            local_5 = _e124;
        }
        let _e125 = local_5;
        rate = _e125;
        let _e126 = previous;
        let _e127 = target_;
        let _e128 = previous;
        let _e133 = unnamed.effectData[1i][0u];
        let _e135 = rate;
        adapted = (_e126 + ((_e127 - _e128) * (1f - exp((-(_e133) * _e135)))));
    }
    let _e141 = adapted;
    let _e142 = target_;
    let _e143 = mean;
    return vec4<f32>(_e141, _e142, _e143, 1f);
}

fn meterBlock_u0028_() -> vec4<f32> {
    var size_6: vec2<i32>;
    var block: vec2<i32>;
    var param_40: i32;
    var sum_2: f32;
    var count: f32;
    var y_2: i32;
    var x_2: i32;
    var p_6: vec2<i32>;
    var l_2: f32;
    var param_41: vec2<i32>;
    var param_42: vec2<i32>;
    var local_6: f32;
    var phi_153_: bool;

    let _e66 = textureDimensions(effectSourceTexture, 0i);
    size_6 = vec2<i32>(_e66);
    let _e70 = unnamed.effectMode[1u];
    param_40 = i32(_e70);
    let _e72 = topDown_u0028_i1_u003b((&param_40));
    block = (_e72 * vec2(16i));
    sum_2 = 0f;
    count = 0f;
    y_2 = 0i;
    loop {
        let _e75 = y_2;
        if (_e75 < 16i) {
            x_2 = 0i;
            loop {
                let _e77 = x_2;
                if (_e77 < 16i) {
                    let _e79 = block;
                    let _e80 = x_2;
                    let _e81 = y_2;
                    p_6 = (_e79 + vec2<i32>(_e80, _e81));
                    let _e85 = p_6[0u];
                    let _e87 = size_6[0u];
                    let _e88 = (_e85 >= _e87);
                    phi_153_ = _e88;
                    if !(_e88) {
                        let _e91 = p_6[1u];
                        let _e93 = size_6[1u];
                        phi_153_ = (_e91 >= _e93);
                    }
                    let _e96 = phi_153_;
                    if _e96 {
                        continue;
                    }
                    let _e97 = textureDimensions(effectSourceTexture, 0i);
                    let _e99 = p_6;
                    param_41 = _e99;
                    param_42 = vec2<i32>(_e97);
                    let _e100 = fetchCoord_u0028_vi2_u003b_vi2_u003b((&param_41), (&param_42));
                    let _e101 = textureLoad(effectSourceTexture, _e100, 0i);
                    l_2 = dot(max(_e101.xyz, vec3<f32>(0f, 0f, 0f)), vec3<f32>(0.2126f, 0.7152f, 0.0722f));
                    let _e105 = l_2;
                    let _e109 = sum_2;
                    sum_2 = (_e109 + clamp(log2(max(_e105, 0.000000000000000000000000000001f)), -10f, 14f));
                    let _e111 = count;
                    count = (_e111 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e113 = x_2;
                    x_2 = (_e113 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e115 = y_2;
            y_2 = (_e115 + 1i);
        }
    }
    let _e117 = count;
    if (_e117 > 0f) {
        let _e119 = sum_2;
        let _e120 = count;
        local_6 = (_e119 / _e120);
    } else {
        local_6 = 0f;
    }
    let _e122 = local_6;
    let _e123 = count;
    return vec4<f32>(_e122, (_e123 / 256f), 0f, 1f);
}

fn main_1() {
    var mode: i32;
    var param_43: bool;
    var param_44: bool;

    let _e59 = unnamed.effectMode[0u];
    mode = i32(_e59);
    let _e61 = mode;
    if (_e61 == 0i) {
        let _e63 = meterBlock_u0028_();
        pixel = _e63;
    } else {
        let _e64 = mode;
        if (_e64 == 1i) {
            let _e66 = adapt_u0028_();
            pixel = _e66;
        } else {
            let _e67 = mode;
            if (_e67 == 2i) {
                let _e69 = focus_u0028_();
                pixel = _e69;
            } else {
                let _e70 = mode;
                if (_e70 == 3i) {
                    param_43 = false;
                    let _e72 = blurTile_u0028_b1_u003b((&param_43));
                    pixel = _e72;
                } else {
                    let _e73 = mode;
                    if (_e73 == 5i) {
                        param_44 = true;
                        let _e75 = blurTile_u0028_b1_u003b((&param_44));
                        pixel = _e75;
                    } else {
                        let _e76 = blurGather_u0028_();
                        pixel = _e76;
                    }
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
