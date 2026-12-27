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
    let _e62 = (*speed);
    let _e64 = (*speed);
    let _e66 = (*gap);
    return (1f - smoothstep((0.95f * _e62), (1.05f * _e64), _e66));
}

fn cone_u0028_f1_u003b_f1_u003b(gap_1: ptr<function, f32>, speed_1: ptr<function, f32>) -> f32 {
    let _e62 = (*gap_1);
    let _e63 = (*speed_1);
    return clamp((1f - (_e62 / _e63)), 0f, 1f);
}

fn streak_u0028_vf4_u003b_vi2_u003b(motion: ptr<function, vec4<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var v: vec2<f32>;
    var l: f32;
    var local: vec2<f32>;

    let _e66 = (*motion)[3u];
    if (_e66 < 0.75f) {
        return vec2<f32>(0f, 0f);
    }
    let _e68 = (*motion);
    let _e71 = (*size)[0u];
    let _e75 = (*size)[1u];
    let _e83 = unnamed.effectData[0i][0u];
    v = ((_e68.xy * vec2<f32>((0.5f * f32(_e71)), (-0.5f * f32(_e75)))) * (0.5f * _e83));
    let _e86 = v;
    l = length(_e86);
    let _e88 = l;
    let _e92 = unnamed.effectData[0i][1u];
    if (_e88 > _e92) {
        let _e94 = v;
        let _e98 = unnamed.effectData[0i][1u];
        let _e99 = l;
        local = (_e94 * (_e98 / _e99));
    } else {
        let _e102 = v;
        local = _e102;
    }
    let _e103 = local;
    return _e103;
}

fn topDown_u0028_i1_u003b(height: ptr<function, i32>) -> vec2<i32> {
    var p: vec2<i32>;

    let _e62 = gl_FragCoord_1;
    p = vec2<i32>(_e62.xy);
    let _e65 = p;
    return _e65;
}

fn blurGather_u0028_() -> vec4<f32> {
    var size_1: vec2<i32>;
    var p_1: vec2<i32>;
    var param: i32;
    var world: vec2<i32>;
    var grow: vec2<f32>;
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

    let _e103 = textureDimensions(effectSourceTexture, 0i);
    size_1 = vec2<i32>(_e103);
    let _e106 = size_1[1u];
    param = _e106;
    let _e107 = topDown_u0028_i1_u003b((&param));
    p_1 = _e107;
    let _e108 = textureDimensions(effectAuxTexture, 0i);
    world = vec2<i32>(_e108);
    let _e110 = size_1;
    let _e112 = world;
    grow = (vec2<f32>(_e110) / vec2<f32>(_e112));
    let _e115 = p_1;
    let _e117 = grow;
    tile = (vec2<i32>((vec2<f32>(_e115) / _e117)) / vec2(32i));
    dominant = vec2<f32>(0f, 0f);
    let _e122 = textureDimensions(effectExtraTexture, 0i);
    last = (vec2<i32>(_e122) - vec2(1i));
    y = -1i;
    loop {
        let _e126 = y;
        if (_e126 <= 1i) {
            x = -1i;
            loop {
                let _e128 = x;
                if (_e128 <= 1i) {
                    let _e130 = tile;
                    let _e131 = x;
                    let _e132 = y;
                    let _e135 = last;
                    t = clamp((_e130 + vec2<i32>(_e131, _e132)), vec2<i32>(0i, 0i), _e135);
                    let _e137 = t;
                    let _e138 = textureLoad(effectExtraTexture, _e137, 0i);
                    v_1 = _e138.xy;
                    let _e140 = v_1;
                    let _e141 = v_1;
                    let _e143 = dominant;
                    let _e144 = dominant;
                    if (dot(_e140, _e141) > dot(_e143, _e144)) {
                        let _e147 = v_1;
                        dominant = _e147;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e148 = x;
                    x = (_e148 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e150 = y;
            y = (_e150 + 1i);
        }
    }
    let _e152 = p_1;
    let _e153 = textureLoad(effectSourceTexture, _e152, 0i);
    center = _e153;
    let _e154 = grow;
    let _e155 = dominant;
    dominant = (_e155 * _e154);
    let _e157 = dominant;
    reach = length(_e157);
    let _e159 = reach;
    if (_e159 < 0.5f) {
        let _e161 = center;
        return _e161;
    }
    let _e162 = p_1;
    let _e166 = grow;
    let _e169 = world;
    let _e173 = textureLoad(effectAuxTexture, clamp(vec2<i32>(((vec2<f32>(_e162) + vec2(0.5f)) / _e166)), vec2<i32>(0i, 0i), (_e169 - vec2(1i))), 0i);
    motion_1 = _e173;
    let _e174 = motion_1;
    param_1 = _e174;
    let _e175 = world;
    param_2 = _e175;
    let _e176 = streak_u0028_vf4_u003b_vi2_u003b((&param_1), (&param_2));
    let _e177 = grow;
    speed_2 = max(length((_e176 * _e177)), 0.5f);
    let _e182 = motion_1[3u];
    if (_e182 > 0f) {
        let _e185 = motion_1[2u];
        local_1 = _e185;
    } else {
        local_1 = 0f;
    }
    let _e186 = local_1;
    depth = _e186;
    let _e187 = speed_2;
    total = (1f / _e187);
    let _e189 = center;
    let _e191 = total;
    sum = (_e189.xyz * _e191);
    i = 0i;
    loop {
        let _e193 = i;
        if (_e193 < 16i) {
            let _e195 = i;
            t_1 = (-1f + (((2f * f32(_e195)) + 1f) / 16f));
            let _e201 = p_1;
            let _e202 = dominant;
            let _e203 = t_1;
            let _e210 = size_1;
            q = clamp((_e201 + vec2<i32>(floor(((_e202 * _e203) + vec2(0.5f))))), vec2<i32>(0i, 0i), (_e210 - vec2(1i)));
            let _e214 = q;
            let _e218 = grow;
            let _e221 = world;
            let _e225 = textureLoad(effectAuxTexture, clamp(vec2<i32>(((vec2<f32>(_e214) + vec2(0.5f)) / _e218)), vec2<i32>(0i, 0i), (_e221 - vec2(1i))), 0i);
            m = _e225;
            let _e226 = m;
            param_3 = _e226;
            let _e227 = world;
            param_4 = _e227;
            let _e228 = streak_u0028_vf4_u003b_vi2_u003b((&param_3), (&param_4));
            let _e229 = grow;
            s = max(length((_e228 * _e229)), 0.5f);
            let _e234 = m[3u];
            if (_e234 > 0f) {
                let _e237 = m[2u];
                local_2 = _e237;
            } else {
                local_2 = 0f;
            }
            let _e238 = local_2;
            d = _e238;
            let _e239 = t_1;
            let _e241 = reach;
            gap_2 = (abs(_e239) * _e241);
            let _e243 = d;
            let _e244 = depth;
            front = select(0f, 1f, (_e243 > _e244));
            let _e247 = d;
            let _e248 = depth;
            back = select(0f, 1f, (_e247 < _e248));
            let _e251 = front;
            let _e252 = gap_2;
            param_5 = _e252;
            let _e253 = s;
            param_6 = _e253;
            let _e254 = cone_u0028_f1_u003b_f1_u003b((&param_5), (&param_6));
            let _e256 = back;
            let _e257 = gap_2;
            param_7 = _e257;
            let _e258 = speed_2;
            param_8 = _e258;
            let _e259 = cone_u0028_f1_u003b_f1_u003b((&param_7), (&param_8));
            let _e262 = gap_2;
            param_9 = _e262;
            let _e263 = s;
            param_10 = _e263;
            let _e264 = cylinder_u0028_f1_u003b_f1_u003b((&param_9), (&param_10));
            let _e265 = gap_2;
            param_11 = _e265;
            let _e266 = speed_2;
            param_12 = _e266;
            let _e267 = cylinder_u0028_f1_u003b_f1_u003b((&param_11), (&param_12));
            w = (((_e251 * _e254) + (_e256 * _e259)) + ((_e264 * _e267) * 2f));
            let _e271 = q;
            let _e272 = textureLoad(effectSourceTexture, _e271, 0i);
            let _e274 = w;
            let _e276 = sum;
            sum = (_e276 + (_e272.xyz * _e274));
            let _e278 = w;
            let _e279 = total;
            total = (_e279 + _e278);
            continue;
        } else {
            break;
        }
        continuing {
            let _e281 = i;
            i = (_e281 + 1i);
        }
    }
    let _e283 = sum;
    let _e284 = total;
    let _e286 = (_e283 / vec3(_e284));
    let _e288 = center[3u];
    return vec4<f32>(_e286.x, _e286.y, _e286.z, _e288);
}

fn blurTile_u0028_b1_u003b(rows: ptr<function, bool>) -> vec4<f32> {
    var size_2: vec2<i32>;
    var at: vec2<i32>;
    var stride: vec2<i32>;
    var best: vec2<f32>;
    var longest: f32;
    var k: i32;
    var p_2: vec2<i32>;
    var found: vec4<f32>;
    var v_2: vec2<f32>;
    var local_3: vec2<f32>;
    var param_13: vec4<f32>;
    var param_14: vec2<i32>;
    var l_1: f32;
    var phi_847_: bool;

    let _e74 = textureDimensions(effectAuxTexture, 0i);
    size_2 = vec2<i32>(_e74);
    let _e76 = gl_FragCoord_1;
    at = vec2<i32>(_e76.xy);
    let _e79 = (*rows);
    stride = select(vec2<i32>(0i, 1i), vec2<i32>(1i, 0i), vec2(_e79));
    let _e82 = stride;
    let _e87 = at;
    at = (_e87 * ((_e82 * vec2(31i)) + vec2(1i)));
    best = vec2<f32>(0f, 0f);
    longest = 0f;
    k = 0i;
    loop {
        let _e89 = k;
        if (_e89 < 32i) {
            let _e91 = at;
            let _e92 = k;
            let _e93 = stride;
            p_2 = (_e91 + (vec2(_e92) * _e93));
            let _e98 = p_2[0u];
            let _e100 = size_2[0u];
            let _e101 = (_e98 >= _e100);
            phi_847_ = _e101;
            if !(_e101) {
                let _e104 = p_2[1u];
                let _e106 = size_2[1u];
                phi_847_ = (_e104 >= _e106);
            }
            let _e109 = phi_847_;
            if _e109 {
                break;
            }
            let _e110 = p_2;
            let _e111 = textureLoad(effectAuxTexture, _e110, 0i);
            found = _e111;
            let _e112 = (*rows);
            if _e112 {
                let _e113 = found;
                param_13 = _e113;
                let _e114 = size_2;
                param_14 = _e114;
                let _e115 = streak_u0028_vf4_u003b_vi2_u003b((&param_13), (&param_14));
                local_3 = _e115;
            } else {
                let _e116 = found;
                local_3 = _e116.xy;
            }
            let _e118 = local_3;
            v_2 = _e118;
            let _e119 = v_2;
            let _e120 = v_2;
            l_1 = dot(_e119, _e120);
            let _e122 = l_1;
            let _e123 = longest;
            if (_e122 > _e123) {
                let _e125 = l_1;
                longest = _e125;
                let _e126 = v_2;
                best = _e126;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e127 = k;
            k = (_e127 + 1i);
        }
    }
    let _e129 = best;
    return vec4<f32>(_e129.x, _e129.y, 0f, 1f);
}

fn confusion_u0028_f1_u003b(depth_1: ptr<function, f32>) -> f32 {
    var focus: vec4<f32>;

    let _e64 = unnamed.effectData[0i];
    focus = _e64;
    let _e65 = (*depth_1);
    if (_e65 >= 100000000000000000000000000000f) {
        let _e68 = focus[2u];
        return _e68;
    }
    let _e70 = focus[2u];
    let _e71 = (*depth_1);
    let _e73 = focus[0u];
    let _e77 = focus[1u];
    let _e80 = (*depth_1);
    return (_e70 * min((max((abs((_e71 - _e73)) - _e77), 0f) / max(_e80, 0.0001f)), 1f));
}

fn viewDepth_u0028_vi2_u003b_vi2_u003b(p_3: ptr<function, vec2<i32>>, size_3: ptr<function, vec2<i32>>) -> f32 {
    var d_1: f32;
    var ndc: vec2<f32>;
    var w_1: f32;
    var local_4: f32;

    let _e66 = (*p_3);
    let _e67 = textureLoad(effectAuxTexture, _e66, 0i);
    d_1 = _e67.x;
    let _e69 = d_1;
    if (_e69 <= 0f) {
        return 1000000000000000000000000000000f;
    }
    let _e72 = (*p_3)[0u];
    let _e76 = (*size_3)[0u];
    let _e82 = (*p_3)[1u];
    let _e86 = (*size_3)[1u];
    ndc = vec2<f32>(((((f32(_e72) + 0.5f) / f32(_e76)) * 2f) - 1f), (1f - (((f32(_e82) + 0.5f) / f32(_e86)) * 2f)));
    let _e94 = unnamed.effectData[1i];
    let _e95 = ndc;
    let _e96 = d_1;
    w_1 = dot(_e94, vec4<f32>(_e95.x, _e95.y, _e96, 1f));
    let _e101 = w_1;
    if (_e101 > 0f) {
        let _e103 = w_1;
        local_4 = (1f / _e103);
    } else {
        local_4 = 1000000000000000000000000000000f;
    }
    let _e105 = local_4;
    return _e105;
}

fn focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b(p_4: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>, depth_2: ptr<function, f32>, blur: ptr<function, f32>, soft: ptr<function, f32>, tap: ptr<function, vec4<f32>>) -> vec4<f32> {
    var q_1: vec2<i32>;
    var d_2: f32;
    var param_15: vec2<i32>;
    var param_16: vec2<i32>;
    var b: f32;
    var param_17: f32;
    var m_1: f32;

    let _e73 = (*p_4);
    let _e74 = (*tap);
    let _e78 = (*size_4);
    q_1 = clamp((_e73 + vec2<i32>(_e74.xy)), vec2<i32>(0i, 0i), (_e78 - vec2(1i)));
    let _e82 = q_1;
    param_15 = _e82;
    let _e83 = (*size_4);
    param_16 = _e83;
    let _e84 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_15), (&param_16));
    d_2 = _e84;
    let _e85 = d_2;
    param_17 = _e85;
    let _e86 = confusion_u0028_f1_u003b((&param_17));
    b = _e86;
    let _e87 = d_2;
    let _e88 = (*depth_2);
    if (_e87 > _e88) {
        let _e90 = b;
        let _e91 = (*blur);
        b = min(_e90, (2f * _e91));
    }
    let _e95 = (*tap)[2u];
    let _e96 = (*soft);
    let _e99 = (*tap)[2u];
    let _e100 = (*soft);
    let _e102 = b;
    m_1 = smoothstep((_e95 - _e96), (_e99 + _e100), _e102);
    let _e104 = q_1;
    let _e105 = textureLoad(effectSourceTexture, _e104, 0i);
    let _e106 = _e105.xyz;
    let _e107 = m_1;
    return vec4<f32>(_e106.x, _e106.y, _e106.z, _e107);
}

fn focus_u0028_() -> vec4<f32> {
    var size_5: vec2<i32>;
    var p_5: vec2<i32>;
    var param_18: i32;
    var depth_3: f32;
    var param_19: vec2<i32>;
    var param_20: vec2<i32>;
    var blur_1: f32;
    var param_21: f32;
    var center_1: vec4<f32>;
    var color: vec3<f32>;
    var total_1: f32;
    var soft_1: f32;
    var i_1: i32;
    var a: vec4<f32>;
    var param_22: vec2<i32>;
    var param_23: vec2<i32>;
    var param_24: f32;
    var param_25: f32;
    var param_26: f32;
    var param_27: vec4<f32>;
    var b_1: vec4<f32>;
    var param_28: vec2<i32>;
    var param_29: vec2<i32>;
    var param_30: f32;
    var param_31: f32;
    var param_32: f32;
    var param_33: vec4<f32>;
    var c: vec4<f32>;
    var param_34: vec2<i32>;
    var param_35: vec2<i32>;
    var param_36: f32;
    var param_37: f32;
    var param_38: f32;
    var param_39: vec4<f32>;
    var d_3: vec4<f32>;
    var param_40: vec2<i32>;
    var param_41: vec2<i32>;
    var param_42: f32;
    var param_43: f32;
    var param_44: f32;
    var param_45: vec4<f32>;

    let _e101 = textureDimensions(effectSourceTexture, 0i);
    size_5 = vec2<i32>(_e101);
    let _e104 = size_5[1u];
    param_18 = _e104;
    let _e105 = topDown_u0028_i1_u003b((&param_18));
    p_5 = _e105;
    let _e106 = p_5;
    param_19 = _e106;
    let _e107 = size_5;
    param_20 = _e107;
    let _e108 = viewDepth_u0028_vi2_u003b_vi2_u003b((&param_19), (&param_20));
    depth_3 = _e108;
    let _e109 = depth_3;
    param_21 = _e109;
    let _e110 = confusion_u0028_f1_u003b((&param_21));
    blur_1 = _e110;
    let _e111 = p_5;
    let _e112 = textureLoad(effectSourceTexture, _e111, 0i);
    center_1 = _e112;
    let _e113 = center_1;
    color = _e113.xyz;
    total_1 = 1f;
    let _e118 = unnamed.effectData[0i][2u];
    soft_1 = max(0.5f, (_e118 / 16f));
    i_1 = 0i;
    loop {
        let _e121 = i_1;
        if (_e121 < 48i) {
            let _e123 = i_1;
            let _e124 = p_5;
            param_22 = _e124;
            let _e125 = size_5;
            param_23 = _e125;
            let _e126 = depth_3;
            param_24 = _e126;
            let _e127 = blur_1;
            param_25 = _e127;
            let _e128 = soft_1;
            param_26 = _e128;
            let _e131 = unnamed.effectTaps[_e123];
            param_27 = _e131;
            let _e132 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_22), (&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
            a = _e132;
            let _e133 = i_1;
            let _e135 = p_5;
            param_28 = _e135;
            let _e136 = size_5;
            param_29 = _e136;
            let _e137 = depth_3;
            param_30 = _e137;
            let _e138 = blur_1;
            param_31 = _e138;
            let _e139 = soft_1;
            param_32 = _e139;
            let _e142 = unnamed.effectTaps[(_e133 + 1i)];
            param_33 = _e142;
            let _e143 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_28), (&param_29), (&param_30), (&param_31), (&param_32), (&param_33));
            b_1 = _e143;
            let _e144 = i_1;
            let _e146 = p_5;
            param_34 = _e146;
            let _e147 = size_5;
            param_35 = _e147;
            let _e148 = depth_3;
            param_36 = _e148;
            let _e149 = blur_1;
            param_37 = _e149;
            let _e150 = soft_1;
            param_38 = _e150;
            let _e153 = unnamed.effectTaps[(_e144 + 2i)];
            param_39 = _e153;
            let _e154 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_34), (&param_35), (&param_36), (&param_37), (&param_38), (&param_39));
            c = _e154;
            let _e155 = i_1;
            let _e157 = p_5;
            param_40 = _e157;
            let _e158 = size_5;
            param_41 = _e158;
            let _e159 = depth_3;
            param_42 = _e159;
            let _e160 = blur_1;
            param_43 = _e160;
            let _e161 = soft_1;
            param_44 = _e161;
            let _e164 = unnamed.effectTaps[(_e155 + 3i)];
            param_45 = _e164;
            let _e165 = focusSample_u0028_vi2_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b_vf4_u003b((&param_40), (&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
            d_3 = _e165;
            let _e166 = color;
            let _e167 = total_1;
            let _e170 = a;
            let _e173 = a[3u];
            let _e176 = color;
            color = (_e176 + mix((_e166 / vec3(_e167)), _e170.xyz, vec3(_e173)));
            let _e178 = color;
            let _e179 = total_1;
            let _e183 = b_1;
            let _e186 = b_1[3u];
            let _e189 = color;
            color = (_e189 + mix((_e178 / vec3((_e179 + 1f))), _e183.xyz, vec3(_e186)));
            let _e191 = color;
            let _e192 = total_1;
            let _e196 = c;
            let _e199 = c[3u];
            let _e202 = color;
            color = (_e202 + mix((_e191 / vec3((_e192 + 2f))), _e196.xyz, vec3(_e199)));
            let _e204 = color;
            let _e205 = total_1;
            let _e209 = d_3;
            let _e212 = d_3[3u];
            let _e215 = color;
            color = (_e215 + mix((_e204 / vec3((_e205 + 3f))), _e209.xyz, vec3(_e212)));
            let _e217 = total_1;
            total_1 = (_e217 + 4f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e219 = i_1;
            i_1 = (_e219 + 4i);
        }
    }
    let _e221 = color;
    let _e222 = total_1;
    let _e224 = (_e221 / vec3(_e222));
    let _e226 = center_1[3u];
    return vec4<f32>(_e224.x, _e224.y, _e224.z, _e226);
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

    let _e73 = textureDimensions(effectAuxTexture, 0i);
    blocks = vec2<i32>(_e73);
    sum_1 = 0f;
    weight = 0f;
    y_1 = 0i;
    loop {
        let _e75 = y_1;
        let _e77 = blocks[1u];
        if (_e75 < _e77) {
            x_1 = 0i;
            loop {
                let _e79 = x_1;
                let _e81 = blocks[0u];
                if (_e79 < _e81) {
                    let _e83 = x_1;
                    let _e84 = y_1;
                    let _e86 = textureLoad(effectAuxTexture, vec2<i32>(_e83, _e84), 0i);
                    m_2 = _e86;
                    let _e88 = m_2[0u];
                    let _e90 = m_2[1u];
                    let _e92 = sum_1;
                    sum_1 = (_e92 + (_e88 * _e90));
                    let _e95 = m_2[1u];
                    let _e96 = weight;
                    weight = (_e96 + _e95);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e98 = x_1;
                    x_1 = (_e98 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e100 = y_1;
            y_1 = (_e100 + 1i);
        }
    }
    let _e102 = sum_1;
    let _e103 = weight;
    mean = (_e102 / max(_e103, 0.000001f));
    let _e108 = unnamed.effectData[0i];
    range = _e108;
    let _e109 = mean;
    let _e112 = range[0u];
    let _e114 = range[1u];
    target_ = clamp((-2.473931f - _e109), _e112, _e114);
    let _e116 = textureLoad(effectExtraTexture, vec2<i32>(0i, 0i), 0i);
    previous = _e116.x;
    let _e118 = target_;
    adapted = _e118;
    let _e122 = unnamed.effectData[1i][1u];
    if (_e122 < 0.5f) {
        let _e124 = target_;
        let _e125 = previous;
        if (_e124 > _e125) {
            let _e128 = range[3u];
            local_5 = _e128;
        } else {
            let _e130 = range[2u];
            local_5 = _e130;
        }
        let _e131 = local_5;
        rate = _e131;
        let _e132 = previous;
        let _e133 = target_;
        let _e134 = previous;
        let _e139 = unnamed.effectData[1i][0u];
        let _e141 = rate;
        adapted = (_e132 + ((_e133 - _e134) * (1f - exp((-(_e139) * _e141)))));
    }
    let _e147 = adapted;
    let _e148 = target_;
    let _e149 = mean;
    return vec4<f32>(_e147, _e148, _e149, 1f);
}

fn logLight_u0028_vi2_u003b(p_6: ptr<function, vec2<i32>>) -> f32 {
    var l_2: f32;

    let _e62 = (*p_6);
    let _e63 = textureLoad(effectSourceTexture, _e62, 0i);
    l_2 = dot(max(_e63.xyz, vec3<f32>(0f, 0f, 0f)), vec3<f32>(0.2126f, 0.7152f, 0.0722f));
    let _e67 = l_2;
    return clamp(log2(max(_e67, 0.000000000000000000000000000001f)), -10f, 14f);
}

fn meterBlock_u0028_() -> vec4<f32> {
    var size_6: vec2<i32>;
    var block: vec2<i32>;
    var param_46: i32;
    var end: vec2<i32>;
    var sum_2: f32;
    var y_2: i32;
    var x_2: i32;
    var param_47: vec2<i32>;
    var param_48: vec2<i32>;
    var param_49: vec2<i32>;
    var param_50: vec2<i32>;
    var param_51: vec2<i32>;
    var param_52: vec2<i32>;
    var param_53: vec2<i32>;
    var param_54: vec2<i32>;
    var param_55: vec2<i32>;
    var count: f32;
    var local_6: f32;

    let _e78 = textureDimensions(effectSourceTexture, 0i);
    size_6 = vec2<i32>(_e78);
    let _e82 = unnamed.effectMode[1u];
    param_46 = i32(_e82);
    let _e84 = topDown_u0028_i1_u003b((&param_46));
    block = (_e84 * vec2(16i));
    let _e87 = block;
    let _e90 = size_6;
    end = min((_e87 + vec2(16i)), _e90);
    sum_2 = 0f;
    let _e93 = block[1u];
    y_2 = _e93;
    loop {
        let _e94 = y_2;
        let _e96 = end[1u];
        if (_e94 < _e96) {
            let _e99 = block[0u];
            x_2 = _e99;
            loop {
                let _e100 = x_2;
                let _e103 = end[0u];
                if ((_e100 + 7i) < _e103) {
                    let _e105 = x_2;
                    let _e106 = y_2;
                    param_47 = vec2<i32>(_e105, _e106);
                    let _e108 = logLight_u0028_vi2_u003b((&param_47));
                    let _e109 = sum_2;
                    sum_2 = (_e109 + _e108);
                    let _e111 = x_2;
                    let _e113 = y_2;
                    param_48 = vec2<i32>((_e111 + 1i), _e113);
                    let _e115 = logLight_u0028_vi2_u003b((&param_48));
                    let _e116 = sum_2;
                    sum_2 = (_e116 + _e115);
                    let _e118 = x_2;
                    let _e120 = y_2;
                    param_49 = vec2<i32>((_e118 + 2i), _e120);
                    let _e122 = logLight_u0028_vi2_u003b((&param_49));
                    let _e123 = sum_2;
                    sum_2 = (_e123 + _e122);
                    let _e125 = x_2;
                    let _e127 = y_2;
                    param_50 = vec2<i32>((_e125 + 3i), _e127);
                    let _e129 = logLight_u0028_vi2_u003b((&param_50));
                    let _e130 = sum_2;
                    sum_2 = (_e130 + _e129);
                    let _e132 = x_2;
                    let _e134 = y_2;
                    param_51 = vec2<i32>((_e132 + 4i), _e134);
                    let _e136 = logLight_u0028_vi2_u003b((&param_51));
                    let _e137 = sum_2;
                    sum_2 = (_e137 + _e136);
                    let _e139 = x_2;
                    let _e141 = y_2;
                    param_52 = vec2<i32>((_e139 + 5i), _e141);
                    let _e143 = logLight_u0028_vi2_u003b((&param_52));
                    let _e144 = sum_2;
                    sum_2 = (_e144 + _e143);
                    let _e146 = x_2;
                    let _e148 = y_2;
                    param_53 = vec2<i32>((_e146 + 6i), _e148);
                    let _e150 = logLight_u0028_vi2_u003b((&param_53));
                    let _e151 = sum_2;
                    sum_2 = (_e151 + _e150);
                    let _e153 = x_2;
                    let _e155 = y_2;
                    param_54 = vec2<i32>((_e153 + 7i), _e155);
                    let _e157 = logLight_u0028_vi2_u003b((&param_54));
                    let _e158 = sum_2;
                    sum_2 = (_e158 + _e157);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e160 = x_2;
                    x_2 = (_e160 + 8i);
                }
            }
            loop {
                let _e162 = x_2;
                let _e164 = end[0u];
                if (_e162 < _e164) {
                    let _e166 = x_2;
                    let _e167 = y_2;
                    param_55 = vec2<i32>(_e166, _e167);
                    let _e169 = logLight_u0028_vi2_u003b((&param_55));
                    let _e170 = sum_2;
                    sum_2 = (_e170 + _e169);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e172 = x_2;
                    x_2 = (_e172 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e174 = y_2;
            y_2 = (_e174 + 1i);
        }
    }
    let _e177 = end[0u];
    let _e179 = block[0u];
    let _e182 = end[1u];
    let _e184 = block[1u];
    count = f32(((_e177 - _e179) * (_e182 - _e184)));
    let _e188 = count;
    if (_e188 > 0f) {
        let _e190 = sum_2;
        let _e191 = count;
        local_6 = (_e190 / _e191);
    } else {
        local_6 = 0f;
    }
    let _e193 = local_6;
    let _e194 = count;
    return vec4<f32>(_e193, (_e194 / 256f), 0f, 1f);
}

fn main_1() {
    var mode: i32;
    var param_56: bool;
    var param_57: bool;

    let _e65 = unnamed.effectMode[0u];
    mode = i32(_e65);
    let _e67 = mode;
    if (_e67 == 0i) {
        let _e69 = meterBlock_u0028_();
        pixel = _e69;
    } else {
        let _e70 = mode;
        if (_e70 == 1i) {
            let _e72 = adapt_u0028_();
            pixel = _e72;
        } else {
            let _e73 = mode;
            if (_e73 == 2i) {
                let _e75 = focus_u0028_();
                pixel = _e75;
            } else {
                let _e76 = mode;
                if (_e76 == 3i) {
                    param_56 = false;
                    let _e78 = blurTile_u0028_b1_u003b((&param_56));
                    pixel = _e78;
                } else {
                    let _e79 = mode;
                    if (_e79 == 5i) {
                        param_57 = true;
                        let _e81 = blurTile_u0028_b1_u003b((&param_57));
                        pixel = _e81;
                    } else {
                        let _e82 = blurGather_u0028_();
                        pixel = _e82;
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
