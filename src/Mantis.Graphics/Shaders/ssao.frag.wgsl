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

fn packDepth_u0028_f1_u003b(depth: ptr<function, f32>) -> vec3<f32> {
    var bits: f32;
    var high: f32;
    var rest: f32;
    var middle: f32;

    let _e134 = (*depth);
    bits = floor(((sqrt(_e134) * 16777215f) + 0.5f));
    let _e139 = bits;
    high = floor((_e139 / 65536f));
    let _e142 = bits;
    let _e143 = high;
    rest = (_e142 - (_e143 * 65536f));
    let _e146 = rest;
    middle = floor((_e146 / 256f));
    let _e149 = high;
    let _e150 = middle;
    let _e151 = rest;
    let _e152 = middle;
    return (vec3<f32>(_e149, _e150, (_e151 - (_e152 * 256f))) / vec3(255f));
}

fn size_u0028_() -> vec2<i32> {
    let _e129 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e129);
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth_1: ptr<function, f32>) -> vec3<f32> {
    var uv: vec2<f32>;
    var ndc: vec2<f32>;
    var h: vec4<f32>;

    let _e134 = (*p);
    let _e138 = size_u0028_();
    uv = ((vec2<f32>(_e134) + vec2(0.5f)) / vec2<f32>(_e138));
    let _e141 = uv;
    ndc = ((_e141 * 2f) - vec2(1f));
    let _e146 = ndc[1u];
    ndc[1u] = -(_e146);
    let _e151 = unnamed.occlusionMatrices[1i];
    let _e152 = ndc;
    let _e153 = (*depth_1);
    h = (_e151 * vec4<f32>(_e152.x, _e152.y, _e153, 1f));
    let _e158 = h;
    let _e161 = h[3u];
    return (_e158.xyz / vec3(_e161));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e130 = (*p_1);
    let _e131 = size_u0028_();
    let _e135 = textureLoad(sceneDepthTexture, clamp(_e130, vec2<i32>(0i, 0i), (_e131 - vec2(1i))), 0i);
    return _e135.x;
}

fn toUV_u0028_vf2_u003b(ndc_1: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv_1: vec2<f32>;

    let _e131 = (*ndc_1);
    uv_1 = ((_e131 * 0.5f) + vec2(0.5f));
    let _e136 = uv_1[1u];
    uv_1[1u] = (1f - _e136);
    let _e139 = uv_1;
    return _e139;
}

fn occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(s: ptr<function, vec3<f32>>, center: ptr<function, vec3<f32>>, eye: ptr<function, vec3<f32>>, radius: ptr<function, f32>) -> f32 {
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var q: vec2<i32>;
    var param: vec2<f32>;
    var d: f32;
    var param_1: vec2<i32>;
    var surface: vec3<f32>;
    var param_2: vec2<i32>;
    var param_3: f32;
    var hidden: f32;
    var range: f32;
    var local: f32;

    let _e147 = unnamed.occlusionMatrices[0i];
    let _e148 = (*s);
    clip = (_e147 * vec4<f32>(_e148.x, _e148.y, _e148.z, 1f));
    let _e155 = clip[3u];
    if (_e155 <= 0f) {
        return 0f;
    }
    let _e157 = clip;
    let _e160 = clip[3u];
    ndc_2 = (_e157.xyz / vec3(_e160));
    let _e163 = ndc_2;
    if any((abs(_e163.xy) > vec2<f32>(1f, 1f))) {
        return 0f;
    }
    let _e168 = ndc_2;
    param = _e168.xy;
    let _e170 = toUV_u0028_vf2_u003b((&param));
    let _e171 = size_u0028_();
    q = vec2<i32>(floor((_e170 * vec2<f32>(_e171))));
    let _e176 = q;
    param_1 = _e176;
    let _e177 = depthAt_u0028_vi2_u003b((&param_1));
    d = _e177;
    let _e178 = d;
    if (_e178 <= 0f) {
        return 0f;
    }
    let _e180 = q;
    param_2 = _e180;
    let _e181 = d;
    param_3 = _e181;
    let _e182 = positionAt_u0028_vi2_u003b_f1_u003b((&param_2), (&param_3));
    surface = _e182;
    let _e183 = (*eye);
    let _e184 = (*s);
    let _e186 = (*eye);
    let _e187 = surface;
    hidden = (distance(_e183, _e184) - distance(_e186, _e187));
    let _e190 = hidden;
    let _e191 = (*radius);
    if (_e190 <= (0.02f * _e191)) {
        return 0f;
    }
    let _e194 = surface;
    let _e195 = (*center);
    range = distance(_e194, _e195);
    let _e197 = range;
    let _e198 = (*radius);
    if (_e197 <= _e198) {
        local = 1f;
    } else {
        let _e200 = range;
        let _e201 = (*radius);
        local = clamp((2f - (_e200 / _e201)), 0f, 1f);
    }
    let _e205 = local;
    return _e205;
}

fn reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b(p_2: ptr<function, vec2<i32>>, center_1: ptr<function, vec3<f32>>, eye_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var left: vec3<f32>;
    var param_4: vec2<i32>;
    var param_5: vec2<i32>;
    var param_6: f32;
    var right: vec3<f32>;
    var param_7: vec2<i32>;
    var param_8: vec2<i32>;
    var param_9: f32;
    var down: vec3<f32>;
    var param_10: vec2<i32>;
    var param_11: vec2<i32>;
    var param_12: f32;
    var up: vec3<f32>;
    var param_13: vec2<i32>;
    var param_14: vec2<i32>;
    var param_15: f32;
    var dx: vec3<f32>;
    var local_1: vec3<f32>;
    var dy: vec3<f32>;
    var local_2: vec3<f32>;
    var n: vec3<f32>;
    var len: f32;
    var local_3: vec3<f32>;
    var local_4: vec3<f32>;

    let _e156 = (*p_2);
    let _e158 = (*p_2);
    param_4 = (_e158 - vec2<i32>(1i, 0i));
    let _e160 = depthAt_u0028_vi2_u003b((&param_4));
    param_5 = (_e156 - vec2<i32>(1i, 0i));
    param_6 = _e160;
    let _e161 = positionAt_u0028_vi2_u003b_f1_u003b((&param_5), (&param_6));
    left = _e161;
    let _e162 = (*p_2);
    let _e164 = (*p_2);
    param_7 = (_e164 + vec2<i32>(1i, 0i));
    let _e166 = depthAt_u0028_vi2_u003b((&param_7));
    param_8 = (_e162 + vec2<i32>(1i, 0i));
    param_9 = _e166;
    let _e167 = positionAt_u0028_vi2_u003b_f1_u003b((&param_8), (&param_9));
    right = _e167;
    let _e168 = (*p_2);
    let _e170 = (*p_2);
    param_10 = (_e170 - vec2<i32>(0i, 1i));
    let _e172 = depthAt_u0028_vi2_u003b((&param_10));
    param_11 = (_e168 - vec2<i32>(0i, 1i));
    param_12 = _e172;
    let _e173 = positionAt_u0028_vi2_u003b_f1_u003b((&param_11), (&param_12));
    down = _e173;
    let _e174 = (*p_2);
    let _e176 = (*p_2);
    param_13 = (_e176 + vec2<i32>(0i, 1i));
    let _e178 = depthAt_u0028_vi2_u003b((&param_13));
    param_14 = (_e174 + vec2<i32>(0i, 1i));
    param_15 = _e178;
    let _e179 = positionAt_u0028_vi2_u003b_f1_u003b((&param_14), (&param_15));
    up = _e179;
    let _e180 = right;
    let _e181 = (*center_1);
    let _e183 = (*center_1);
    let _e184 = left;
    if (distance(_e180, _e181) < distance(_e183, _e184)) {
        let _e187 = right;
        let _e188 = (*center_1);
        local_1 = (_e187 - _e188);
    } else {
        let _e190 = (*center_1);
        let _e191 = left;
        local_1 = (_e190 - _e191);
    }
    let _e193 = local_1;
    dx = _e193;
    let _e194 = up;
    let _e195 = (*center_1);
    let _e197 = (*center_1);
    let _e198 = down;
    if (distance(_e194, _e195) < distance(_e197, _e198)) {
        let _e201 = up;
        let _e202 = (*center_1);
        local_2 = (_e201 - _e202);
    } else {
        let _e204 = (*center_1);
        let _e205 = down;
        local_2 = (_e204 - _e205);
    }
    let _e207 = local_2;
    dy = _e207;
    let _e208 = dx;
    let _e209 = dy;
    n = cross(_e208, _e209);
    let _e211 = n;
    len = length(_e211);
    let _e213 = len;
    if (_e213 > 0.000000000001f) {
        let _e215 = n;
        let _e216 = len;
        local_3 = (_e215 / vec3(_e216));
    } else {
        local_3 = vec3<f32>(0f, 1f, 0f);
    }
    let _e219 = local_3;
    n = _e219;
    let _e220 = n;
    let _e221 = (*eye_1);
    let _e222 = (*center_1);
    if (dot(_e220, (_e221 - _e222)) < 0f) {
        let _e226 = n;
        local_4 = -(_e226);
    } else {
        let _e228 = n;
        local_4 = _e228;
    }
    let _e229 = local_4;
    return _e229;
}

fn stride_u0028_() -> i32 {
    let _e132 = unnamed.occlusionData[1i][3u];
    return max(i32(_e132), 1i);
}

fn trace_u0028_vi2_u003b(traced: ptr<function, vec2<i32>>) -> vec4<f32> {
    var p_3: vec2<i32>;
    var depth_2: f32;
    var param_16: vec2<i32>;
    var eye_2: vec3<f32>;
    var center_2: vec3<f32>;
    var param_17: vec2<i32>;
    var param_18: f32;
    var n_1: vec3<f32>;
    var param_19: vec2<i32>;
    var param_20: vec3<f32>;
    var param_21: vec3<f32>;
    var angle: f32;
    var helper: vec3<f32>;
    var t0_: vec3<f32>;
    var b0_: vec3<f32>;
    var t: vec3<f32>;
    var b: vec3<f32>;
    var radius_1: f32;
    var samples: i32;
    var occluded: f32;
    var origin: vec3<f32>;
    var k: vec3<f32>;
    var s_1: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: f32;
    var k_1: vec3<f32>;
    var s_2: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: f32;
    var k_2: vec3<f32>;
    var s_3: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: f32;
    var k_3: vec3<f32>;
    var s_4: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: f32;
    var k_4: vec3<f32>;
    var s_5: vec3<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: f32;
    var k_5: vec3<f32>;
    var s_6: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var k_6: vec3<f32>;
    var s_7: vec3<f32>;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var param_49: f32;
    var k_7: vec3<f32>;
    var s_8: vec3<f32>;
    var param_50: vec3<f32>;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var k_8: vec3<f32>;
    var s_9: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: f32;
    var k_9: vec3<f32>;
    var s_10: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: f32;
    var k_10: vec3<f32>;
    var s_11: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: f32;
    var k_11: vec3<f32>;
    var s_12: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var param_68: vec3<f32>;
    var param_69: f32;
    var k_12: vec3<f32>;
    var s_13: vec3<f32>;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: f32;
    var k_13: vec3<f32>;
    var s_14: vec3<f32>;
    var param_74: vec3<f32>;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: f32;
    var k_14: vec3<f32>;
    var s_15: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: f32;
    var k_15: vec3<f32>;
    var s_16: vec3<f32>;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: f32;
    var ao: f32;
    var param_86: f32;

    let _e249 = (*traced);
    let _e250 = stride_u0028_();
    let _e253 = size_u0028_();
    p_3 = min((_e249 * vec2(_e250)), (_e253 - vec2(1i)));
    let _e257 = p_3;
    param_16 = _e257;
    let _e258 = depthAt_u0028_vi2_u003b((&param_16));
    depth_2 = _e258;
    let _e259 = depth_2;
    if (_e259 <= 0f) {
        return vec4<f32>(1f, 0f, 0f, 0f);
    }
    let _e263 = unnamed.occlusionData[1i];
    eye_2 = _e263.xyz;
    let _e265 = p_3;
    param_17 = _e265;
    let _e266 = depth_2;
    param_18 = _e266;
    let _e267 = positionAt_u0028_vi2_u003b_f1_u003b((&param_17), (&param_18));
    center_2 = _e267;
    let _e268 = p_3;
    param_19 = _e268;
    let _e269 = center_2;
    param_20 = _e269;
    let _e270 = eye_2;
    param_21 = _e270;
    let _e271 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_19), (&param_20), (&param_21));
    n_1 = _e271;
    let _e273 = (*traced)[0u];
    let _e276 = (*traced)[1u];
    angle = (f32(((_e273 & 3i) + (4i * (_e276 & 3i)))) * 0.3926991f);
    let _e283 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e283) < 0.99f)));
    let _e288 = helper;
    let _e289 = n_1;
    t0_ = normalize(cross(_e288, _e289));
    let _e292 = n_1;
    let _e293 = t0_;
    b0_ = cross(_e292, _e293);
    let _e295 = t0_;
    let _e296 = angle;
    let _e299 = b0_;
    let _e300 = angle;
    t = ((_e295 * cos(_e296)) + (_e299 * sin(_e300)));
    let _e304 = n_1;
    let _e305 = t;
    b = cross(_e304, _e305);
    let _e310 = unnamed.occlusionData[0i][0u];
    radius_1 = _e310;
    let _e314 = unnamed.occlusionData[0i][2u];
    samples = i32(_e314);
    occluded = 0f;
    let _e316 = center_2;
    let _e317 = n_1;
    let _e318 = radius_1;
    origin = (_e316 + (_e317 * (0.02f * _e318)));
    let _e322 = samples;
    if (_e322 > 0i) {
        k = vec3<f32>(0.0237f, 0f, 0.1008f);
        let _e324 = origin;
        let _e325 = t;
        let _e327 = k[0u];
        let _e329 = b;
        let _e331 = k[1u];
        let _e334 = n_1;
        let _e336 = k[2u];
        let _e339 = radius_1;
        s_1 = (_e324 + ((((_e325 * _e327) + (_e329 * _e331)) + (_e334 * _e336)) * _e339));
        let _e342 = s_1;
        param_22 = _e342;
        let _e343 = center_2;
        param_23 = _e343;
        let _e344 = eye_2;
        param_24 = _e344;
        let _e345 = radius_1;
        param_25 = _e345;
        let _e346 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_22), (&param_23), (&param_24), (&param_25));
        let _e347 = occluded;
        occluded = (_e347 + _e346);
    }
    let _e349 = samples;
    if (_e349 > 1i) {
        k_1 = vec3<f32>(0.3022f, 0.1104f, 0.211f);
        let _e351 = origin;
        let _e352 = t;
        let _e354 = k_1[0u];
        let _e356 = b;
        let _e358 = k_1[1u];
        let _e361 = n_1;
        let _e363 = k_1[2u];
        let _e366 = radius_1;
        s_2 = (_e351 + ((((_e352 * _e354) + (_e356 * _e358)) + (_e361 * _e363)) * _e366));
        let _e369 = s_2;
        param_26 = _e369;
        let _e370 = center_2;
        param_27 = _e370;
        let _e371 = eye_2;
        param_28 = _e371;
        let _e372 = radius_1;
        param_29 = _e372;
        let _e373 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_26), (&param_27), (&param_28), (&param_29));
        let _e374 = occluded;
        occluded = (_e374 + _e373);
    }
    let _e376 = samples;
    if (_e376 > 2i) {
        k_2 = vec3<f32>(-0.1743f, -0.0308f, 0.0631f);
        let _e378 = origin;
        let _e379 = t;
        let _e381 = k_2[0u];
        let _e383 = b;
        let _e385 = k_2[1u];
        let _e388 = n_1;
        let _e390 = k_2[2u];
        let _e393 = radius_1;
        s_3 = (_e378 + ((((_e379 * _e381) + (_e383 * _e385)) + (_e388 * _e390)) * _e393));
        let _e396 = s_3;
        param_30 = _e396;
        let _e397 = center_2;
        param_31 = _e397;
        let _e398 = eye_2;
        param_32 = _e398;
        let _e399 = radius_1;
        param_33 = _e399;
        let _e400 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_30), (&param_31), (&param_32), (&param_33));
        let _e401 = occluded;
        occluded = (_e401 + _e400);
    }
    let _e403 = samples;
    if (_e403 > 3i) {
        k_3 = vec3<f32>(-0.3897f, -0.2258f, 0.5282f);
        let _e405 = origin;
        let _e406 = t;
        let _e408 = k_3[0u];
        let _e410 = b;
        let _e412 = k_3[1u];
        let _e415 = n_1;
        let _e417 = k_3[2u];
        let _e420 = radius_1;
        s_4 = (_e405 + ((((_e406 * _e408) + (_e410 * _e412)) + (_e415 * _e417)) * _e420));
        let _e423 = s_4;
        param_34 = _e423;
        let _e424 = center_2;
        param_35 = _e424;
        let _e425 = eye_2;
        param_36 = _e425;
        let _e426 = radius_1;
        param_37 = _e426;
        let _e427 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_34), (&param_35), (&param_36), (&param_37));
        let _e428 = occluded;
        occluded = (_e428 + _e427);
    }
    let _e430 = samples;
    if (_e430 > 4i) {
        k_4 = vec3<f32>(0.0112f, -0.1276f, 0.0302f);
        let _e432 = origin;
        let _e433 = t;
        let _e435 = k_4[0u];
        let _e437 = b;
        let _e439 = k_4[1u];
        let _e442 = n_1;
        let _e444 = k_4[2u];
        let _e447 = radius_1;
        s_5 = (_e432 + ((((_e433 * _e435) + (_e437 * _e439)) + (_e442 * _e444)) * _e447));
        let _e450 = s_5;
        param_38 = _e450;
        let _e451 = center_2;
        param_39 = _e451;
        let _e452 = eye_2;
        param_40 = _e452;
        let _e453 = radius_1;
        param_41 = _e453;
        let _e454 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_38), (&param_39), (&param_40), (&param_41));
        let _e455 = occluded;
        occluded = (_e455 + _e454);
    }
    let _e457 = samples;
    if (_e457 > 5i) {
        k_5 = vec3<f32>(0.1683f, -0.3597f, 0.344f);
        let _e459 = origin;
        let _e460 = t;
        let _e462 = k_5[0u];
        let _e464 = b;
        let _e466 = k_5[1u];
        let _e469 = n_1;
        let _e471 = k_5[2u];
        let _e474 = radius_1;
        s_6 = (_e459 + ((((_e460 * _e462) + (_e464 * _e466)) + (_e469 * _e471)) * _e474));
        let _e477 = s_6;
        param_42 = _e477;
        let _e478 = center_2;
        param_43 = _e478;
        let _e479 = eye_2;
        param_44 = _e479;
        let _e480 = radius_1;
        param_45 = _e480;
        let _e481 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_42), (&param_43), (&param_44), (&param_45));
        let _e482 = occluded;
        occluded = (_e482 + _e481);
    }
    let _e484 = samples;
    if (_e484 > 6i) {
        k_6 = vec3<f32>(-0.0634f, 0.2358f, 0.1204f);
        let _e486 = origin;
        let _e487 = t;
        let _e489 = k_6[0u];
        let _e491 = b;
        let _e493 = k_6[1u];
        let _e496 = n_1;
        let _e498 = k_6[2u];
        let _e501 = radius_1;
        s_7 = (_e486 + ((((_e487 * _e489) + (_e491 * _e493)) + (_e496 * _e498)) * _e501));
        let _e504 = s_7;
        param_46 = _e504;
        let _e505 = center_2;
        param_47 = _e505;
        let _e506 = eye_2;
        param_48 = _e506;
        let _e507 = radius_1;
        param_49 = _e507;
        let _e508 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_46), (&param_47), (&param_48), (&param_49));
        let _e509 = occluded;
        occluded = (_e509 + _e508);
    }
    let _e511 = samples;
    if (_e511 > 7i) {
        k_7 = vec3<f32>(-0.2552f, 0.363f, 0.7727f);
        let _e513 = origin;
        let _e514 = t;
        let _e516 = k_7[0u];
        let _e518 = b;
        let _e520 = k_7[1u];
        let _e523 = n_1;
        let _e525 = k_7[2u];
        let _e528 = radius_1;
        s_8 = (_e513 + ((((_e514 * _e516) + (_e518 * _e520)) + (_e523 * _e525)) * _e528));
        let _e531 = s_8;
        param_50 = _e531;
        let _e532 = center_2;
        param_51 = _e532;
        let _e533 = eye_2;
        param_52 = _e533;
        let _e534 = radius_1;
        param_53 = _e534;
        let _e535 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_50), (&param_51), (&param_52), (&param_53));
        let _e536 = occluded;
        occluded = (_e536 + _e535);
    }
    let _e538 = samples;
    if (_e538 > 8i) {
        k_8 = vec3<f32>(-0.0672f, 0.0615f, 0.0686f);
        let _e540 = origin;
        let _e541 = t;
        let _e543 = k_8[0u];
        let _e545 = b;
        let _e547 = k_8[1u];
        let _e550 = n_1;
        let _e552 = k_8[2u];
        let _e555 = radius_1;
        s_9 = (_e540 + ((((_e541 * _e543) + (_e545 * _e547)) + (_e550 * _e552)) * _e555));
        let _e558 = s_9;
        param_54 = _e558;
        let _e559 = center_2;
        param_55 = _e559;
        let _e560 = eye_2;
        param_56 = _e560;
        let _e561 = radius_1;
        param_57 = _e561;
        let _e562 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_54), (&param_55), (&param_56), (&param_57));
        let _e563 = occluded;
        occluded = (_e563 + _e562);
    }
    let _e565 = samples;
    if (_e565 > 9i) {
        k_9 = vec3<f32>(-0.4108f, 0.1696f, 0.0797f);
        let _e567 = origin;
        let _e568 = t;
        let _e570 = k_9[0u];
        let _e572 = b;
        let _e574 = k_9[1u];
        let _e577 = n_1;
        let _e579 = k_9[2u];
        let _e582 = radius_1;
        s_10 = (_e567 + ((((_e568 * _e570) + (_e572 * _e574)) + (_e577 * _e579)) * _e582));
        let _e585 = s_10;
        param_58 = _e585;
        let _e586 = center_2;
        param_59 = _e586;
        let _e587 = eye_2;
        param_60 = _e587;
        let _e588 = radius_1;
        param_61 = _e588;
        let _e589 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_58), (&param_59), (&param_60), (&param_61));
        let _e590 = occluded;
        occluded = (_e590 + _e589);
    }
    let _e592 = samples;
    if (_e592 > 10i) {
        k_10 = vec3<f32>(0.111f, -0.0706f, 0.1844f);
        let _e594 = origin;
        let _e595 = t;
        let _e597 = k_10[0u];
        let _e599 = b;
        let _e601 = k_10[1u];
        let _e604 = n_1;
        let _e606 = k_10[2u];
        let _e609 = radius_1;
        s_11 = (_e594 + ((((_e595 * _e597) + (_e599 * _e601)) + (_e604 * _e606)) * _e609));
        let _e612 = s_11;
        param_62 = _e612;
        let _e613 = center_2;
        param_63 = _e613;
        let _e614 = eye_2;
        param_64 = _e614;
        let _e615 = radius_1;
        param_65 = _e615;
        let _e616 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64), (&param_65));
        let _e617 = occluded;
        occluded = (_e617 + _e616);
    }
    let _e619 = samples;
    if (_e619 > 11i) {
        k_11 = vec3<f32>(0.7099f, -0.1561f, 0.307f);
        let _e621 = origin;
        let _e622 = t;
        let _e624 = k_11[0u];
        let _e626 = b;
        let _e628 = k_11[1u];
        let _e631 = n_1;
        let _e633 = k_11[2u];
        let _e636 = radius_1;
        s_12 = (_e621 + ((((_e622 * _e624) + (_e626 * _e628)) + (_e631 * _e633)) * _e636));
        let _e639 = s_12;
        param_66 = _e639;
        let _e640 = center_2;
        param_67 = _e640;
        let _e641 = eye_2;
        param_68 = _e641;
        let _e642 = radius_1;
        param_69 = _e642;
        let _e643 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_66), (&param_67), (&param_68), (&param_69));
        let _e644 = occluded;
        occluded = (_e644 + _e643);
    }
    let _e646 = samples;
    if (_e646 > 12i) {
        k_12 = vec3<f32>(0.0672f, 0.0876f, 0.1106f);
        let _e648 = origin;
        let _e649 = t;
        let _e651 = k_12[0u];
        let _e653 = b;
        let _e655 = k_12[1u];
        let _e658 = n_1;
        let _e660 = k_12[2u];
        let _e663 = radius_1;
        s_13 = (_e648 + ((((_e649 * _e651) + (_e653 * _e655)) + (_e658 * _e660)) * _e663));
        let _e666 = s_13;
        param_70 = _e666;
        let _e667 = center_2;
        param_71 = _e667;
        let _e668 = eye_2;
        param_72 = _e668;
        let _e669 = radius_1;
        param_73 = _e669;
        let _e670 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_70), (&param_71), (&param_72), (&param_73));
        let _e671 = occluded;
        occluded = (_e671 + _e670);
    }
    let _e673 = samples;
    if (_e673 > 13i) {
        k_13 = vec3<f32>(0.174f, 0.5548f, 0.1715f);
        let _e675 = origin;
        let _e676 = t;
        let _e678 = k_13[0u];
        let _e680 = b;
        let _e682 = k_13[1u];
        let _e685 = n_1;
        let _e687 = k_13[2u];
        let _e690 = radius_1;
        s_14 = (_e675 + ((((_e676 * _e678) + (_e680 * _e682)) + (_e685 * _e687)) * _e690));
        let _e693 = s_14;
        param_74 = _e693;
        let _e694 = center_2;
        param_75 = _e694;
        let _e695 = eye_2;
        param_76 = _e695;
        let _e696 = radius_1;
        param_77 = _e696;
        let _e697 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_74), (&param_75), (&param_76), (&param_77));
        let _e698 = occluded;
        occluded = (_e698 + _e697);
    }
    let _e700 = samples;
    if (_e700 > 14i) {
        k_14 = vec3<f32>(-0.0586f, -0.1128f, 0.2991f);
        let _e702 = origin;
        let _e703 = t;
        let _e705 = k_14[0u];
        let _e707 = b;
        let _e709 = k_14[1u];
        let _e712 = n_1;
        let _e714 = k_14[2u];
        let _e717 = radius_1;
        s_15 = (_e702 + ((((_e703 * _e705) + (_e707 * _e709)) + (_e712 * _e714)) * _e717));
        let _e720 = s_15;
        param_78 = _e720;
        let _e721 = center_2;
        param_79 = _e721;
        let _e722 = eye_2;
        param_80 = _e722;
        let _e723 = radius_1;
        param_81 = _e723;
        let _e724 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_78), (&param_79), (&param_80), (&param_81));
        let _e725 = occluded;
        occluded = (_e725 + _e724);
    }
    let _e727 = samples;
    if (_e727 > 15i) {
        k_15 = vec3<f32>(-0.1116f, -0.8615f, 0.4953f);
        let _e729 = origin;
        let _e730 = t;
        let _e732 = k_15[0u];
        let _e734 = b;
        let _e736 = k_15[1u];
        let _e739 = n_1;
        let _e741 = k_15[2u];
        let _e744 = radius_1;
        s_16 = (_e729 + ((((_e730 * _e732) + (_e734 * _e736)) + (_e739 * _e741)) * _e744));
        let _e747 = s_16;
        param_82 = _e747;
        let _e748 = center_2;
        param_83 = _e748;
        let _e749 = eye_2;
        param_84 = _e749;
        let _e750 = radius_1;
        param_85 = _e750;
        let _e751 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_82), (&param_83), (&param_84), (&param_85));
        let _e752 = occluded;
        occluded = (_e752 + _e751);
    }
    let _e754 = occluded;
    let _e755 = samples;
    ao = (1f - (_e754 / f32(max(_e755, 1i))));
    let _e763 = unnamed.occlusionData[0i][1u];
    let _e764 = ao;
    let _e769 = depth_2;
    param_86 = _e769;
    let _e770 = packDepth_u0028_f1_u003b((&param_86));
    return vec4<f32>(clamp((1f - (_e763 * (1f - _e764))), 0f, 1f), _e770.x, _e770.y, _e770.z);
}

fn unpackDepth_u0028_vf3_u003b(v: ptr<function, vec3<f32>>) -> f32 {
    var root: f32;

    let _e131 = (*v);
    root = (dot(floor(((_e131 * 255f) + vec3(0.5f))), vec3<f32>(65536f, 256f, 1f)) / 16777215f);
    let _e138 = root;
    let _e139 = root;
    return (_e138 * _e139);
}

fn blur_u0028_vi2_u003b(p_4: ptr<function, vec2<i32>>) -> f32 {
    var depth_3: f32;
    var param_87: vec2<i32>;
    var unproject: mat4x4<f32>;
    var forward: vec3<f32>;
    var slope: vec2<f32>;
    var start: vec2<f32>;
    var along: vec2<f32>;
    var reference: f32;
    var tolerance: f32;
    var sum: f32;
    var weight: f32;
    var middle_1: vec2<i32>;
    var last: vec2<i32>;
    var traced_1: vec2<i32>;
    var raw: vec4<f32>;
    var d_1: f32;
    var param_88: vec3<f32>;
    var at: vec2<f32>;
    var keep: bool;
    var local_5: f32;
    var traced_2: vec2<i32>;
    var raw_1: vec4<f32>;
    var d_2: f32;
    var param_89: vec3<f32>;
    var at_1: vec2<f32>;
    var keep_1: bool;
    var local_6: f32;
    var traced_3: vec2<i32>;
    var raw_2: vec4<f32>;
    var d_3: f32;
    var param_90: vec3<f32>;
    var at_2: vec2<f32>;
    var keep_2: bool;
    var local_7: f32;
    var traced_4: vec2<i32>;
    var raw_3: vec4<f32>;
    var d_4: f32;
    var param_91: vec3<f32>;
    var at_3: vec2<f32>;
    var keep_3: bool;
    var local_8: f32;
    var traced_5: vec2<i32>;
    var raw_4: vec4<f32>;
    var d_5: f32;
    var param_92: vec3<f32>;
    var at_4: vec2<f32>;
    var keep_4: bool;
    var local_9: f32;
    var traced_6: vec2<i32>;
    var raw_5: vec4<f32>;
    var d_6: f32;
    var param_93: vec3<f32>;
    var at_5: vec2<f32>;
    var keep_5: bool;
    var local_10: f32;
    var traced_7: vec2<i32>;
    var raw_6: vec4<f32>;
    var d_7: f32;
    var param_94: vec3<f32>;
    var at_6: vec2<f32>;
    var keep_6: bool;
    var local_11: f32;
    var traced_8: vec2<i32>;
    var raw_7: vec4<f32>;
    var d_8: f32;
    var param_95: vec3<f32>;
    var at_7: vec2<f32>;
    var keep_7: bool;
    var local_12: f32;
    var traced_9: vec2<i32>;
    var raw_8: vec4<f32>;
    var d_9: f32;
    var param_96: vec3<f32>;
    var at_8: vec2<f32>;
    var keep_8: bool;
    var local_13: f32;
    var traced_10: vec2<i32>;
    var raw_9: vec4<f32>;
    var d_10: f32;
    var param_97: vec3<f32>;
    var at_9: vec2<f32>;
    var keep_9: bool;
    var local_14: f32;
    var traced_11: vec2<i32>;
    var raw_10: vec4<f32>;
    var d_11: f32;
    var param_98: vec3<f32>;
    var at_10: vec2<f32>;
    var keep_10: bool;
    var local_15: f32;
    var traced_12: vec2<i32>;
    var raw_11: vec4<f32>;
    var d_12: f32;
    var param_99: vec3<f32>;
    var at_11: vec2<f32>;
    var keep_11: bool;
    var local_16: f32;
    var traced_13: vec2<i32>;
    var raw_12: vec4<f32>;
    var d_13: f32;
    var param_100: vec3<f32>;
    var at_12: vec2<f32>;
    var keep_12: bool;
    var local_17: f32;
    var traced_14: vec2<i32>;
    var raw_13: vec4<f32>;
    var d_14: f32;
    var param_101: vec3<f32>;
    var at_13: vec2<f32>;
    var keep_13: bool;
    var local_18: f32;
    var traced_15: vec2<i32>;
    var raw_14: vec4<f32>;
    var d_15: f32;
    var param_102: vec3<f32>;
    var at_14: vec2<f32>;
    var keep_14: bool;
    var local_19: f32;
    var traced_16: vec2<i32>;
    var raw_15: vec4<f32>;
    var d_16: f32;
    var param_103: vec3<f32>;
    var at_15: vec2<f32>;
    var keep_15: bool;
    var local_20: f32;
    var local_21: f32;
    var phi_1313_: bool;
    var phi_1368_: bool;
    var phi_1422_: bool;
    var phi_1476_: bool;
    var phi_1530_: bool;
    var phi_1584_: bool;
    var phi_1638_: bool;
    var phi_1692_: bool;
    var phi_1746_: bool;
    var phi_1800_: bool;
    var phi_1853_: bool;
    var phi_1906_: bool;
    var phi_1960_: bool;
    var phi_2014_: bool;
    var phi_2067_: bool;
    var phi_2121_: bool;

    let _e256 = (*p_4);
    param_87 = _e256;
    let _e257 = depthAt_u0028_vi2_u003b((&param_87));
    depth_3 = _e257;
    let _e258 = depth_3;
    if (_e258 <= 0f) {
        return 1f;
    }
    let _e262 = unnamed.occlusionMatrices[1i];
    unproject = _e262;
    let _e264 = unproject[0];
    let _e267 = unproject[1];
    forward = normalize(cross(_e264.xyz, _e267.xyz));
    let _e271 = forward;
    let _e273 = unproject[2];
    let _e277 = unnamed.occlusionData[1i];
    let _e281 = unproject[2][3u];
    let _e287 = unproject[2][3u];
    slope = vec2<f32>(dot(_e271, (_e273.xyz - (_e277.xyz * _e281))), _e287);
    let _e289 = forward;
    let _e291 = unproject[3];
    let _e295 = unnamed.occlusionData[1i];
    let _e299 = unproject[3][3u];
    let _e305 = unproject[3][3u];
    start = vec2<f32>(dot(_e289, (_e291.xyz - (_e295.xyz * _e299))), _e305);
    let _e307 = start;
    let _e308 = slope;
    let _e309 = depth_3;
    along = (_e307 + (_e308 * _e309));
    let _e313 = along[0u];
    let _e315 = along[1u];
    reference = (_e313 / _e315);
    let _e317 = reference;
    tolerance = ((0.05f * abs(_e317)) + 0.02f);
    sum = 0f;
    weight = 0f;
    let _e321 = (*p_4);
    let _e322 = stride_u0028_();
    let _e326 = stride_u0028_();
    middle_1 = ((_e321 + vec2((_e322 / 2i))) / vec2(_e326));
    let _e329 = textureDimensions(rawOcclusionTexture, 0i);
    last = (vec2<i32>(_e329) - vec2(1i));
    let _e333 = middle_1;
    let _e335 = last;
    traced_1 = clamp((_e333 + vec2<i32>(-2i, -2i)), vec2<i32>(0i, 0i), _e335);
    let _e337 = traced_1;
    let _e338 = textureLoad(rawOcclusionTexture, _e337, 0i);
    raw = _e338;
    let _e339 = raw;
    param_88 = _e339.yzw;
    let _e341 = unpackDepth_u0028_vf3_u003b((&param_88));
    d_1 = _e341;
    let _e342 = start;
    let _e343 = slope;
    let _e344 = d_1;
    at = (_e342 + (_e343 * _e344));
    let _e347 = d_1;
    let _e348 = (_e347 > 0f);
    phi_1313_ = _e348;
    if _e348 {
        let _e350 = at[0u];
        let _e352 = at[1u];
        let _e354 = reference;
        let _e357 = tolerance;
        phi_1313_ = (abs(((_e350 / _e352) - _e354)) <= _e357);
    }
    let _e360 = phi_1313_;
    keep = _e360;
    let _e361 = keep;
    if _e361 {
        let _e363 = raw[0u];
        local_5 = _e363;
    } else {
        local_5 = 0f;
    }
    let _e364 = local_5;
    let _e365 = sum;
    sum = (_e365 + _e364);
    let _e367 = keep;
    let _e369 = weight;
    weight = (_e369 + select(0f, 1f, _e367));
    let _e371 = middle_1;
    let _e373 = last;
    traced_2 = clamp((_e371 + vec2<i32>(-1i, -2i)), vec2<i32>(0i, 0i), _e373);
    let _e375 = traced_2;
    let _e376 = textureLoad(rawOcclusionTexture, _e375, 0i);
    raw_1 = _e376;
    let _e377 = raw_1;
    param_89 = _e377.yzw;
    let _e379 = unpackDepth_u0028_vf3_u003b((&param_89));
    d_2 = _e379;
    let _e380 = start;
    let _e381 = slope;
    let _e382 = d_2;
    at_1 = (_e380 + (_e381 * _e382));
    let _e385 = d_2;
    let _e386 = (_e385 > 0f);
    phi_1368_ = _e386;
    if _e386 {
        let _e388 = at_1[0u];
        let _e390 = at_1[1u];
        let _e392 = reference;
        let _e395 = tolerance;
        phi_1368_ = (abs(((_e388 / _e390) - _e392)) <= _e395);
    }
    let _e398 = phi_1368_;
    keep_1 = _e398;
    let _e399 = keep_1;
    if _e399 {
        let _e401 = raw_1[0u];
        local_6 = _e401;
    } else {
        local_6 = 0f;
    }
    let _e402 = local_6;
    let _e403 = sum;
    sum = (_e403 + _e402);
    let _e405 = keep_1;
    let _e407 = weight;
    weight = (_e407 + select(0f, 1f, _e405));
    let _e409 = middle_1;
    let _e411 = last;
    traced_3 = clamp((_e409 + vec2<i32>(0i, -2i)), vec2<i32>(0i, 0i), _e411);
    let _e413 = traced_3;
    let _e414 = textureLoad(rawOcclusionTexture, _e413, 0i);
    raw_2 = _e414;
    let _e415 = raw_2;
    param_90 = _e415.yzw;
    let _e417 = unpackDepth_u0028_vf3_u003b((&param_90));
    d_3 = _e417;
    let _e418 = start;
    let _e419 = slope;
    let _e420 = d_3;
    at_2 = (_e418 + (_e419 * _e420));
    let _e423 = d_3;
    let _e424 = (_e423 > 0f);
    phi_1422_ = _e424;
    if _e424 {
        let _e426 = at_2[0u];
        let _e428 = at_2[1u];
        let _e430 = reference;
        let _e433 = tolerance;
        phi_1422_ = (abs(((_e426 / _e428) - _e430)) <= _e433);
    }
    let _e436 = phi_1422_;
    keep_2 = _e436;
    let _e437 = keep_2;
    if _e437 {
        let _e439 = raw_2[0u];
        local_7 = _e439;
    } else {
        local_7 = 0f;
    }
    let _e440 = local_7;
    let _e441 = sum;
    sum = (_e441 + _e440);
    let _e443 = keep_2;
    let _e445 = weight;
    weight = (_e445 + select(0f, 1f, _e443));
    let _e447 = middle_1;
    let _e449 = last;
    traced_4 = clamp((_e447 + vec2<i32>(1i, -2i)), vec2<i32>(0i, 0i), _e449);
    let _e451 = traced_4;
    let _e452 = textureLoad(rawOcclusionTexture, _e451, 0i);
    raw_3 = _e452;
    let _e453 = raw_3;
    param_91 = _e453.yzw;
    let _e455 = unpackDepth_u0028_vf3_u003b((&param_91));
    d_4 = _e455;
    let _e456 = start;
    let _e457 = slope;
    let _e458 = d_4;
    at_3 = (_e456 + (_e457 * _e458));
    let _e461 = d_4;
    let _e462 = (_e461 > 0f);
    phi_1476_ = _e462;
    if _e462 {
        let _e464 = at_3[0u];
        let _e466 = at_3[1u];
        let _e468 = reference;
        let _e471 = tolerance;
        phi_1476_ = (abs(((_e464 / _e466) - _e468)) <= _e471);
    }
    let _e474 = phi_1476_;
    keep_3 = _e474;
    let _e475 = keep_3;
    if _e475 {
        let _e477 = raw_3[0u];
        local_8 = _e477;
    } else {
        local_8 = 0f;
    }
    let _e478 = local_8;
    let _e479 = sum;
    sum = (_e479 + _e478);
    let _e481 = keep_3;
    let _e483 = weight;
    weight = (_e483 + select(0f, 1f, _e481));
    let _e485 = middle_1;
    let _e487 = last;
    traced_5 = clamp((_e485 + vec2<i32>(-2i, -1i)), vec2<i32>(0i, 0i), _e487);
    let _e489 = traced_5;
    let _e490 = textureLoad(rawOcclusionTexture, _e489, 0i);
    raw_4 = _e490;
    let _e491 = raw_4;
    param_92 = _e491.yzw;
    let _e493 = unpackDepth_u0028_vf3_u003b((&param_92));
    d_5 = _e493;
    let _e494 = start;
    let _e495 = slope;
    let _e496 = d_5;
    at_4 = (_e494 + (_e495 * _e496));
    let _e499 = d_5;
    let _e500 = (_e499 > 0f);
    phi_1530_ = _e500;
    if _e500 {
        let _e502 = at_4[0u];
        let _e504 = at_4[1u];
        let _e506 = reference;
        let _e509 = tolerance;
        phi_1530_ = (abs(((_e502 / _e504) - _e506)) <= _e509);
    }
    let _e512 = phi_1530_;
    keep_4 = _e512;
    let _e513 = keep_4;
    if _e513 {
        let _e515 = raw_4[0u];
        local_9 = _e515;
    } else {
        local_9 = 0f;
    }
    let _e516 = local_9;
    let _e517 = sum;
    sum = (_e517 + _e516);
    let _e519 = keep_4;
    let _e521 = weight;
    weight = (_e521 + select(0f, 1f, _e519));
    let _e523 = middle_1;
    let _e525 = last;
    traced_6 = clamp((_e523 + vec2<i32>(-1i, -1i)), vec2<i32>(0i, 0i), _e525);
    let _e527 = traced_6;
    let _e528 = textureLoad(rawOcclusionTexture, _e527, 0i);
    raw_5 = _e528;
    let _e529 = raw_5;
    param_93 = _e529.yzw;
    let _e531 = unpackDepth_u0028_vf3_u003b((&param_93));
    d_6 = _e531;
    let _e532 = start;
    let _e533 = slope;
    let _e534 = d_6;
    at_5 = (_e532 + (_e533 * _e534));
    let _e537 = d_6;
    let _e538 = (_e537 > 0f);
    phi_1584_ = _e538;
    if _e538 {
        let _e540 = at_5[0u];
        let _e542 = at_5[1u];
        let _e544 = reference;
        let _e547 = tolerance;
        phi_1584_ = (abs(((_e540 / _e542) - _e544)) <= _e547);
    }
    let _e550 = phi_1584_;
    keep_5 = _e550;
    let _e551 = keep_5;
    if _e551 {
        let _e553 = raw_5[0u];
        local_10 = _e553;
    } else {
        local_10 = 0f;
    }
    let _e554 = local_10;
    let _e555 = sum;
    sum = (_e555 + _e554);
    let _e557 = keep_5;
    let _e559 = weight;
    weight = (_e559 + select(0f, 1f, _e557));
    let _e561 = middle_1;
    let _e563 = last;
    traced_7 = clamp((_e561 + vec2<i32>(0i, -1i)), vec2<i32>(0i, 0i), _e563);
    let _e565 = traced_7;
    let _e566 = textureLoad(rawOcclusionTexture, _e565, 0i);
    raw_6 = _e566;
    let _e567 = raw_6;
    param_94 = _e567.yzw;
    let _e569 = unpackDepth_u0028_vf3_u003b((&param_94));
    d_7 = _e569;
    let _e570 = start;
    let _e571 = slope;
    let _e572 = d_7;
    at_6 = (_e570 + (_e571 * _e572));
    let _e575 = d_7;
    let _e576 = (_e575 > 0f);
    phi_1638_ = _e576;
    if _e576 {
        let _e578 = at_6[0u];
        let _e580 = at_6[1u];
        let _e582 = reference;
        let _e585 = tolerance;
        phi_1638_ = (abs(((_e578 / _e580) - _e582)) <= _e585);
    }
    let _e588 = phi_1638_;
    keep_6 = _e588;
    let _e589 = keep_6;
    if _e589 {
        let _e591 = raw_6[0u];
        local_11 = _e591;
    } else {
        local_11 = 0f;
    }
    let _e592 = local_11;
    let _e593 = sum;
    sum = (_e593 + _e592);
    let _e595 = keep_6;
    let _e597 = weight;
    weight = (_e597 + select(0f, 1f, _e595));
    let _e599 = middle_1;
    let _e601 = last;
    traced_8 = clamp((_e599 + vec2<i32>(1i, -1i)), vec2<i32>(0i, 0i), _e601);
    let _e603 = traced_8;
    let _e604 = textureLoad(rawOcclusionTexture, _e603, 0i);
    raw_7 = _e604;
    let _e605 = raw_7;
    param_95 = _e605.yzw;
    let _e607 = unpackDepth_u0028_vf3_u003b((&param_95));
    d_8 = _e607;
    let _e608 = start;
    let _e609 = slope;
    let _e610 = d_8;
    at_7 = (_e608 + (_e609 * _e610));
    let _e613 = d_8;
    let _e614 = (_e613 > 0f);
    phi_1692_ = _e614;
    if _e614 {
        let _e616 = at_7[0u];
        let _e618 = at_7[1u];
        let _e620 = reference;
        let _e623 = tolerance;
        phi_1692_ = (abs(((_e616 / _e618) - _e620)) <= _e623);
    }
    let _e626 = phi_1692_;
    keep_7 = _e626;
    let _e627 = keep_7;
    if _e627 {
        let _e629 = raw_7[0u];
        local_12 = _e629;
    } else {
        local_12 = 0f;
    }
    let _e630 = local_12;
    let _e631 = sum;
    sum = (_e631 + _e630);
    let _e633 = keep_7;
    let _e635 = weight;
    weight = (_e635 + select(0f, 1f, _e633));
    let _e637 = middle_1;
    let _e639 = last;
    traced_9 = clamp((_e637 + vec2<i32>(-2i, 0i)), vec2<i32>(0i, 0i), _e639);
    let _e641 = traced_9;
    let _e642 = textureLoad(rawOcclusionTexture, _e641, 0i);
    raw_8 = _e642;
    let _e643 = raw_8;
    param_96 = _e643.yzw;
    let _e645 = unpackDepth_u0028_vf3_u003b((&param_96));
    d_9 = _e645;
    let _e646 = start;
    let _e647 = slope;
    let _e648 = d_9;
    at_8 = (_e646 + (_e647 * _e648));
    let _e651 = d_9;
    let _e652 = (_e651 > 0f);
    phi_1746_ = _e652;
    if _e652 {
        let _e654 = at_8[0u];
        let _e656 = at_8[1u];
        let _e658 = reference;
        let _e661 = tolerance;
        phi_1746_ = (abs(((_e654 / _e656) - _e658)) <= _e661);
    }
    let _e664 = phi_1746_;
    keep_8 = _e664;
    let _e665 = keep_8;
    if _e665 {
        let _e667 = raw_8[0u];
        local_13 = _e667;
    } else {
        local_13 = 0f;
    }
    let _e668 = local_13;
    let _e669 = sum;
    sum = (_e669 + _e668);
    let _e671 = keep_8;
    let _e673 = weight;
    weight = (_e673 + select(0f, 1f, _e671));
    let _e675 = middle_1;
    let _e677 = last;
    traced_10 = clamp((_e675 + vec2<i32>(-1i, 0i)), vec2<i32>(0i, 0i), _e677);
    let _e679 = traced_10;
    let _e680 = textureLoad(rawOcclusionTexture, _e679, 0i);
    raw_9 = _e680;
    let _e681 = raw_9;
    param_97 = _e681.yzw;
    let _e683 = unpackDepth_u0028_vf3_u003b((&param_97));
    d_10 = _e683;
    let _e684 = start;
    let _e685 = slope;
    let _e686 = d_10;
    at_9 = (_e684 + (_e685 * _e686));
    let _e689 = d_10;
    let _e690 = (_e689 > 0f);
    phi_1800_ = _e690;
    if _e690 {
        let _e692 = at_9[0u];
        let _e694 = at_9[1u];
        let _e696 = reference;
        let _e699 = tolerance;
        phi_1800_ = (abs(((_e692 / _e694) - _e696)) <= _e699);
    }
    let _e702 = phi_1800_;
    keep_9 = _e702;
    let _e703 = keep_9;
    if _e703 {
        let _e705 = raw_9[0u];
        local_14 = _e705;
    } else {
        local_14 = 0f;
    }
    let _e706 = local_14;
    let _e707 = sum;
    sum = (_e707 + _e706);
    let _e709 = keep_9;
    let _e711 = weight;
    weight = (_e711 + select(0f, 1f, _e709));
    let _e713 = middle_1;
    let _e715 = last;
    traced_11 = clamp((_e713 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e715);
    let _e717 = traced_11;
    let _e718 = textureLoad(rawOcclusionTexture, _e717, 0i);
    raw_10 = _e718;
    let _e719 = raw_10;
    param_98 = _e719.yzw;
    let _e721 = unpackDepth_u0028_vf3_u003b((&param_98));
    d_11 = _e721;
    let _e722 = start;
    let _e723 = slope;
    let _e724 = d_11;
    at_10 = (_e722 + (_e723 * _e724));
    let _e727 = d_11;
    let _e728 = (_e727 > 0f);
    phi_1853_ = _e728;
    if _e728 {
        let _e730 = at_10[0u];
        let _e732 = at_10[1u];
        let _e734 = reference;
        let _e737 = tolerance;
        phi_1853_ = (abs(((_e730 / _e732) - _e734)) <= _e737);
    }
    let _e740 = phi_1853_;
    keep_10 = _e740;
    let _e741 = keep_10;
    if _e741 {
        let _e743 = raw_10[0u];
        local_15 = _e743;
    } else {
        local_15 = 0f;
    }
    let _e744 = local_15;
    let _e745 = sum;
    sum = (_e745 + _e744);
    let _e747 = keep_10;
    let _e749 = weight;
    weight = (_e749 + select(0f, 1f, _e747));
    let _e751 = middle_1;
    let _e753 = last;
    traced_12 = clamp((_e751 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e753);
    let _e755 = traced_12;
    let _e756 = textureLoad(rawOcclusionTexture, _e755, 0i);
    raw_11 = _e756;
    let _e757 = raw_11;
    param_99 = _e757.yzw;
    let _e759 = unpackDepth_u0028_vf3_u003b((&param_99));
    d_12 = _e759;
    let _e760 = start;
    let _e761 = slope;
    let _e762 = d_12;
    at_11 = (_e760 + (_e761 * _e762));
    let _e765 = d_12;
    let _e766 = (_e765 > 0f);
    phi_1906_ = _e766;
    if _e766 {
        let _e768 = at_11[0u];
        let _e770 = at_11[1u];
        let _e772 = reference;
        let _e775 = tolerance;
        phi_1906_ = (abs(((_e768 / _e770) - _e772)) <= _e775);
    }
    let _e778 = phi_1906_;
    keep_11 = _e778;
    let _e779 = keep_11;
    if _e779 {
        let _e781 = raw_11[0u];
        local_16 = _e781;
    } else {
        local_16 = 0f;
    }
    let _e782 = local_16;
    let _e783 = sum;
    sum = (_e783 + _e782);
    let _e785 = keep_11;
    let _e787 = weight;
    weight = (_e787 + select(0f, 1f, _e785));
    let _e789 = middle_1;
    let _e791 = last;
    traced_13 = clamp((_e789 + vec2<i32>(-2i, 1i)), vec2<i32>(0i, 0i), _e791);
    let _e793 = traced_13;
    let _e794 = textureLoad(rawOcclusionTexture, _e793, 0i);
    raw_12 = _e794;
    let _e795 = raw_12;
    param_100 = _e795.yzw;
    let _e797 = unpackDepth_u0028_vf3_u003b((&param_100));
    d_13 = _e797;
    let _e798 = start;
    let _e799 = slope;
    let _e800 = d_13;
    at_12 = (_e798 + (_e799 * _e800));
    let _e803 = d_13;
    let _e804 = (_e803 > 0f);
    phi_1960_ = _e804;
    if _e804 {
        let _e806 = at_12[0u];
        let _e808 = at_12[1u];
        let _e810 = reference;
        let _e813 = tolerance;
        phi_1960_ = (abs(((_e806 / _e808) - _e810)) <= _e813);
    }
    let _e816 = phi_1960_;
    keep_12 = _e816;
    let _e817 = keep_12;
    if _e817 {
        let _e819 = raw_12[0u];
        local_17 = _e819;
    } else {
        local_17 = 0f;
    }
    let _e820 = local_17;
    let _e821 = sum;
    sum = (_e821 + _e820);
    let _e823 = keep_12;
    let _e825 = weight;
    weight = (_e825 + select(0f, 1f, _e823));
    let _e827 = middle_1;
    let _e829 = last;
    traced_14 = clamp((_e827 + vec2<i32>(-1i, 1i)), vec2<i32>(0i, 0i), _e829);
    let _e831 = traced_14;
    let _e832 = textureLoad(rawOcclusionTexture, _e831, 0i);
    raw_13 = _e832;
    let _e833 = raw_13;
    param_101 = _e833.yzw;
    let _e835 = unpackDepth_u0028_vf3_u003b((&param_101));
    d_14 = _e835;
    let _e836 = start;
    let _e837 = slope;
    let _e838 = d_14;
    at_13 = (_e836 + (_e837 * _e838));
    let _e841 = d_14;
    let _e842 = (_e841 > 0f);
    phi_2014_ = _e842;
    if _e842 {
        let _e844 = at_13[0u];
        let _e846 = at_13[1u];
        let _e848 = reference;
        let _e851 = tolerance;
        phi_2014_ = (abs(((_e844 / _e846) - _e848)) <= _e851);
    }
    let _e854 = phi_2014_;
    keep_13 = _e854;
    let _e855 = keep_13;
    if _e855 {
        let _e857 = raw_13[0u];
        local_18 = _e857;
    } else {
        local_18 = 0f;
    }
    let _e858 = local_18;
    let _e859 = sum;
    sum = (_e859 + _e858);
    let _e861 = keep_13;
    let _e863 = weight;
    weight = (_e863 + select(0f, 1f, _e861));
    let _e865 = middle_1;
    let _e867 = last;
    traced_15 = clamp((_e865 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e867);
    let _e869 = traced_15;
    let _e870 = textureLoad(rawOcclusionTexture, _e869, 0i);
    raw_14 = _e870;
    let _e871 = raw_14;
    param_102 = _e871.yzw;
    let _e873 = unpackDepth_u0028_vf3_u003b((&param_102));
    d_15 = _e873;
    let _e874 = start;
    let _e875 = slope;
    let _e876 = d_15;
    at_14 = (_e874 + (_e875 * _e876));
    let _e879 = d_15;
    let _e880 = (_e879 > 0f);
    phi_2067_ = _e880;
    if _e880 {
        let _e882 = at_14[0u];
        let _e884 = at_14[1u];
        let _e886 = reference;
        let _e889 = tolerance;
        phi_2067_ = (abs(((_e882 / _e884) - _e886)) <= _e889);
    }
    let _e892 = phi_2067_;
    keep_14 = _e892;
    let _e893 = keep_14;
    if _e893 {
        let _e895 = raw_14[0u];
        local_19 = _e895;
    } else {
        local_19 = 0f;
    }
    let _e896 = local_19;
    let _e897 = sum;
    sum = (_e897 + _e896);
    let _e899 = keep_14;
    let _e901 = weight;
    weight = (_e901 + select(0f, 1f, _e899));
    let _e903 = middle_1;
    let _e905 = last;
    traced_16 = clamp((_e903 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e905);
    let _e907 = traced_16;
    let _e908 = textureLoad(rawOcclusionTexture, _e907, 0i);
    raw_15 = _e908;
    let _e909 = raw_15;
    param_103 = _e909.yzw;
    let _e911 = unpackDepth_u0028_vf3_u003b((&param_103));
    d_16 = _e911;
    let _e912 = start;
    let _e913 = slope;
    let _e914 = d_16;
    at_15 = (_e912 + (_e913 * _e914));
    let _e917 = d_16;
    let _e918 = (_e917 > 0f);
    phi_2121_ = _e918;
    if _e918 {
        let _e920 = at_15[0u];
        let _e922 = at_15[1u];
        let _e924 = reference;
        let _e927 = tolerance;
        phi_2121_ = (abs(((_e920 / _e922) - _e924)) <= _e927);
    }
    let _e930 = phi_2121_;
    keep_15 = _e930;
    let _e931 = keep_15;
    if _e931 {
        let _e933 = raw_15[0u];
        local_20 = _e933;
    } else {
        local_20 = 0f;
    }
    let _e934 = local_20;
    let _e935 = sum;
    sum = (_e935 + _e934);
    let _e937 = keep_15;
    let _e939 = weight;
    weight = (_e939 + select(0f, 1f, _e937));
    let _e941 = weight;
    if (_e941 > 0f) {
        let _e943 = sum;
        let _e944 = weight;
        local_21 = (_e943 / _e944);
    } else {
        let _e946 = (*p_4);
        let _e947 = stride_u0028_();
        let _e950 = last;
        let _e952 = textureLoad(rawOcclusionTexture, min((_e946 / vec2(_e947)), _e950), 0i);
        local_21 = _e952.x;
    }
    let _e954 = local_21;
    return _e954;
}

fn main_1() {
    var p_5: vec2<i32>;
    var local_22: vec4<f32>;
    var param_104: vec2<i32>;
    var param_105: vec2<i32>;

    let _e133 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e133.xy);
    let _e139 = unnamed.occlusionData[0i][3u];
    if (_e139 > 0.5f) {
        let _e141 = p_5;
        param_104 = _e141;
        let _e142 = blur_u0028_vi2_u003b((&param_104));
        let _e143 = vec3(_e142);
        local_22 = vec4<f32>(_e143.x, _e143.y, _e143.z, 1f);
    } else {
        let _e148 = p_5;
        param_105 = _e148;
        let _e149 = trace_u0028_vi2_u003b((&param_105));
        local_22 = _e149;
    }
    let _e150 = local_22;
    pixel = _e150;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
