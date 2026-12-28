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

    let _e133 = (*depth);
    bits = min(floor(((sqrt(_e133) * 16777215f) + 0.5f)), 16777215f);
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
    let _e128 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e128);
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth_1: ptr<function, f32>) -> vec3<f32> {
    var uv: vec2<f32>;
    var ndc: vec2<f32>;
    var h: vec4<f32>;

    let _e133 = (*p);
    let _e137 = size_u0028_();
    uv = ((vec2<f32>(_e133) + vec2(0.5f)) / vec2<f32>(_e137));
    let _e140 = uv;
    ndc = ((_e140 * 2f) - vec2(1f));
    let _e145 = ndc[1u];
    ndc[1u] = -(_e145);
    let _e150 = unnamed.occlusionMatrices[1i];
    let _e151 = ndc;
    let _e152 = (*depth_1);
    h = (_e150 * vec4<f32>(_e151.x, _e151.y, _e152, 1f));
    let _e157 = h;
    let _e160 = h[3u];
    return (_e157.xyz / vec3(_e160));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e129 = (*p_1);
    let _e130 = size_u0028_();
    let _e134 = textureLoad(sceneDepthTexture, clamp(_e129, vec2<i32>(0i, 0i), (_e130 - vec2(1i))), 0i);
    return _e134.x;
}

fn toUV_u0028_vf2_u003b(ndc_1: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv_1: vec2<f32>;

    let _e130 = (*ndc_1);
    uv_1 = ((_e130 * 0.5f) + vec2(0.5f));
    let _e135 = uv_1[1u];
    uv_1[1u] = (1f - _e135);
    let _e138 = uv_1;
    return _e138;
}

fn occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(s: ptr<function, vec3<f32>>, center: ptr<function, vec3<f32>>, eye: ptr<function, vec3<f32>>, radius: ptr<function, f32>) -> f32 {
    var clip: vec4<f32>;
    var ndc_2: vec2<f32>;
    var local: f32;
    var onScreen: bool;
    var q: vec2<i32>;
    var param: vec2<f32>;
    var d: f32;
    var param_1: vec2<i32>;
    var surface: vec3<f32>;
    var param_2: vec2<i32>;
    var param_3: f32;
    var hidden: f32;
    var range: f32;
    var weight: f32;
    var local_1: f32;
    var phi_364_: bool;
    var phi_428_: bool;

    let _e149 = unnamed.occlusionMatrices[0i];
    let _e150 = (*s);
    clip = (_e149 * vec4<f32>(_e150.x, _e150.y, _e150.z, 1f));
    let _e156 = clip;
    let _e159 = clip[3u];
    if (_e159 > 0f) {
        let _e162 = clip[3u];
        local = _e162;
    } else {
        local = 1f;
    }
    let _e163 = local;
    ndc_2 = (_e156.xy / vec2(_e163));
    let _e167 = clip[3u];
    let _e168 = (_e167 > 0f);
    phi_364_ = _e168;
    if _e168 {
        let _e169 = ndc_2;
        phi_364_ = all((abs(_e169) <= vec2<f32>(1f, 1f)));
    }
    let _e174 = phi_364_;
    onScreen = _e174;
    let _e175 = ndc_2;
    param = clamp(_e175, vec2(-1f), vec2(1f));
    let _e179 = toUV_u0028_vf2_u003b((&param));
    let _e180 = size_u0028_();
    q = vec2<i32>(floor((_e179 * vec2<f32>(_e180))));
    let _e185 = q;
    param_1 = _e185;
    let _e186 = depthAt_u0028_vi2_u003b((&param_1));
    d = _e186;
    let _e187 = d;
    let _e189 = d;
    let _e191 = q;
    param_2 = _e191;
    param_3 = select(1f, _e189, (_e187 > 0f));
    let _e192 = positionAt_u0028_vi2_u003b_f1_u003b((&param_2), (&param_3));
    surface = _e192;
    let _e193 = (*eye);
    let _e194 = (*s);
    let _e196 = (*eye);
    let _e197 = surface;
    hidden = (distance(_e193, _e194) - distance(_e196, _e197));
    let _e200 = surface;
    let _e201 = (*center);
    range = distance(_e200, _e201);
    let _e203 = range;
    let _e204 = (*radius);
    if (_e203 <= _e204) {
        local_1 = 1f;
    } else {
        let _e206 = range;
        let _e207 = (*radius);
        local_1 = clamp((2f - (_e206 / _e207)), 0f, 1f);
    }
    let _e211 = local_1;
    weight = _e211;
    let _e212 = onScreen;
    let _e213 = d;
    let _e215 = (_e212 && (_e213 > 0f));
    phi_428_ = _e215;
    if _e215 {
        let _e216 = hidden;
        let _e217 = (*radius);
        phi_428_ = (_e216 > (0.02f * _e217));
    }
    let _e221 = phi_428_;
    let _e222 = weight;
    return select(0f, _e222, _e221);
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
    var local_2: vec3<f32>;
    var dy: vec3<f32>;
    var local_3: vec3<f32>;
    var n: vec3<f32>;
    var len: f32;
    var local_4: vec3<f32>;
    var local_5: vec3<f32>;

    let _e155 = (*p_2);
    let _e157 = (*p_2);
    param_4 = (_e157 - vec2<i32>(1i, 0i));
    let _e159 = depthAt_u0028_vi2_u003b((&param_4));
    param_5 = (_e155 - vec2<i32>(1i, 0i));
    param_6 = _e159;
    let _e160 = positionAt_u0028_vi2_u003b_f1_u003b((&param_5), (&param_6));
    left = _e160;
    let _e161 = (*p_2);
    let _e163 = (*p_2);
    param_7 = (_e163 + vec2<i32>(1i, 0i));
    let _e165 = depthAt_u0028_vi2_u003b((&param_7));
    param_8 = (_e161 + vec2<i32>(1i, 0i));
    param_9 = _e165;
    let _e166 = positionAt_u0028_vi2_u003b_f1_u003b((&param_8), (&param_9));
    right = _e166;
    let _e167 = (*p_2);
    let _e169 = (*p_2);
    param_10 = (_e169 - vec2<i32>(0i, 1i));
    let _e171 = depthAt_u0028_vi2_u003b((&param_10));
    param_11 = (_e167 - vec2<i32>(0i, 1i));
    param_12 = _e171;
    let _e172 = positionAt_u0028_vi2_u003b_f1_u003b((&param_11), (&param_12));
    down = _e172;
    let _e173 = (*p_2);
    let _e175 = (*p_2);
    param_13 = (_e175 + vec2<i32>(0i, 1i));
    let _e177 = depthAt_u0028_vi2_u003b((&param_13));
    param_14 = (_e173 + vec2<i32>(0i, 1i));
    param_15 = _e177;
    let _e178 = positionAt_u0028_vi2_u003b_f1_u003b((&param_14), (&param_15));
    up = _e178;
    let _e179 = right;
    let _e180 = (*center_1);
    let _e182 = (*center_1);
    let _e183 = left;
    if (distance(_e179, _e180) < distance(_e182, _e183)) {
        let _e186 = right;
        let _e187 = (*center_1);
        local_2 = (_e186 - _e187);
    } else {
        let _e189 = (*center_1);
        let _e190 = left;
        local_2 = (_e189 - _e190);
    }
    let _e192 = local_2;
    dx = _e192;
    let _e193 = up;
    let _e194 = (*center_1);
    let _e196 = (*center_1);
    let _e197 = down;
    if (distance(_e193, _e194) < distance(_e196, _e197)) {
        let _e200 = up;
        let _e201 = (*center_1);
        local_3 = (_e200 - _e201);
    } else {
        let _e203 = (*center_1);
        let _e204 = down;
        local_3 = (_e203 - _e204);
    }
    let _e206 = local_3;
    dy = _e206;
    let _e207 = dx;
    let _e208 = dy;
    n = cross(_e207, _e208);
    let _e210 = n;
    len = length(_e210);
    let _e212 = len;
    if (_e212 > 0.000000000001f) {
        let _e214 = n;
        let _e215 = len;
        local_4 = (_e214 / vec3(_e215));
    } else {
        local_4 = vec3<f32>(0f, 1f, 0f);
    }
    let _e218 = local_4;
    n = _e218;
    let _e219 = n;
    let _e220 = (*eye_1);
    let _e221 = (*center_1);
    if (dot(_e219, (_e220 - _e221)) < 0f) {
        let _e225 = n;
        local_5 = -(_e225);
    } else {
        let _e227 = n;
        local_5 = _e227;
    }
    let _e228 = local_5;
    return _e228;
}

fn stride_u0028_() -> i32 {
    let _e131 = unnamed.occlusionData[1i][3u];
    return max(i32(_e131), 1i);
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
    var taps: vec4<f32>;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: f32;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: f32;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: f32;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: f32;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: f32;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var param_49: f32;
    var taps_1: vec4<f32>;
    var param_50: vec3<f32>;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: f32;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: f32;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: f32;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var param_68: vec3<f32>;
    var param_69: f32;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: f32;
    var param_74: vec3<f32>;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: f32;
    var taps_2: vec4<f32>;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: f32;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: f32;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: f32;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var param_93: f32;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: f32;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: f32;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var taps_3: vec4<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: f32;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: f32;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: f32;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var param_125: f32;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: f32;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: f32;
    var ao: f32;
    var param_134: f32;

    let _e268 = (*traced);
    let _e269 = stride_u0028_();
    let _e272 = size_u0028_();
    p_3 = min((_e268 * vec2(_e269)), (_e272 - vec2(1i)));
    let _e276 = p_3;
    param_16 = _e276;
    let _e277 = depthAt_u0028_vi2_u003b((&param_16));
    depth_2 = _e277;
    let _e278 = depth_2;
    if (_e278 <= 0f) {
        return vec4<f32>(1f, 0f, 0f, 0f);
    }
    let _e282 = unnamed.occlusionData[1i];
    eye_2 = _e282.xyz;
    let _e284 = p_3;
    param_17 = _e284;
    let _e285 = depth_2;
    param_18 = _e285;
    let _e286 = positionAt_u0028_vi2_u003b_f1_u003b((&param_17), (&param_18));
    center_2 = _e286;
    let _e287 = p_3;
    param_19 = _e287;
    let _e288 = center_2;
    param_20 = _e288;
    let _e289 = eye_2;
    param_21 = _e289;
    let _e290 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_19), (&param_20), (&param_21));
    n_1 = _e290;
    let _e292 = (*traced)[0u];
    let _e295 = (*traced)[1u];
    angle = (f32(((_e292 & 3i) + (4i * (_e295 & 3i)))) * 0.3926991f);
    let _e302 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e302) < 0.99f)));
    let _e307 = helper;
    let _e308 = n_1;
    t0_ = normalize(cross(_e307, _e308));
    let _e311 = n_1;
    let _e312 = t0_;
    b0_ = cross(_e311, _e312);
    let _e314 = t0_;
    let _e315 = angle;
    let _e318 = b0_;
    let _e319 = angle;
    t = ((_e314 * cos(_e315)) + (_e318 * sin(_e319)));
    let _e323 = n_1;
    let _e324 = t;
    b = cross(_e323, _e324);
    let _e329 = unnamed.occlusionData[0i][0u];
    radius_1 = _e329;
    let _e333 = unnamed.occlusionData[0i][2u];
    samples = i32(_e333);
    occluded = 0f;
    let _e335 = center_2;
    let _e336 = n_1;
    let _e337 = radius_1;
    origin = (_e335 + (_e336 * (0.02f * _e337)));
    let _e341 = samples;
    if (_e341 >= 4i) {
        let _e343 = origin;
        let _e344 = t;
        let _e346 = b;
        let _e349 = n_1;
        let _e352 = radius_1;
        param_22 = (_e343 + ((((_e344 * 0.0237f) + (_e346 * 0f)) + (_e349 * 0.1008f)) * _e352));
        let _e355 = center_2;
        param_23 = _e355;
        let _e356 = eye_2;
        param_24 = _e356;
        let _e357 = radius_1;
        param_25 = _e357;
        let _e358 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_22), (&param_23), (&param_24), (&param_25));
        let _e359 = origin;
        let _e360 = t;
        let _e362 = b;
        let _e365 = n_1;
        let _e368 = radius_1;
        param_26 = (_e359 + ((((_e360 * 0.3022f) + (_e362 * 0.1104f)) + (_e365 * 0.211f)) * _e368));
        let _e371 = center_2;
        param_27 = _e371;
        let _e372 = eye_2;
        param_28 = _e372;
        let _e373 = radius_1;
        param_29 = _e373;
        let _e374 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_26), (&param_27), (&param_28), (&param_29));
        let _e375 = origin;
        let _e376 = t;
        let _e378 = b;
        let _e381 = n_1;
        let _e384 = radius_1;
        param_30 = (_e375 + ((((_e376 * -0.1743f) + (_e378 * -0.0308f)) + (_e381 * 0.0631f)) * _e384));
        let _e387 = center_2;
        param_31 = _e387;
        let _e388 = eye_2;
        param_32 = _e388;
        let _e389 = radius_1;
        param_33 = _e389;
        let _e390 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_30), (&param_31), (&param_32), (&param_33));
        let _e391 = origin;
        let _e392 = t;
        let _e394 = b;
        let _e397 = n_1;
        let _e400 = radius_1;
        param_34 = (_e391 + ((((_e392 * -0.3897f) + (_e394 * -0.2258f)) + (_e397 * 0.5282f)) * _e400));
        let _e403 = center_2;
        param_35 = _e403;
        let _e404 = eye_2;
        param_36 = _e404;
        let _e405 = radius_1;
        param_37 = _e405;
        let _e406 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_34), (&param_35), (&param_36), (&param_37));
        taps = vec4<f32>(_e358, _e374, _e390, _e406);
        let _e409 = taps[0u];
        let _e410 = occluded;
        occluded = (_e410 + _e409);
        let _e413 = taps[1u];
        let _e414 = occluded;
        occluded = (_e414 + _e413);
        let _e417 = taps[2u];
        let _e418 = occluded;
        occluded = (_e418 + _e417);
        let _e421 = taps[3u];
        let _e422 = occluded;
        occluded = (_e422 + _e421);
    } else {
        let _e424 = samples;
        if (_e424 > 0i) {
            let _e426 = origin;
            let _e427 = t;
            let _e429 = b;
            let _e432 = n_1;
            let _e435 = radius_1;
            param_38 = (_e426 + ((((_e427 * 0.0237f) + (_e429 * 0f)) + (_e432 * 0.1008f)) * _e435));
            let _e438 = center_2;
            param_39 = _e438;
            let _e439 = eye_2;
            param_40 = _e439;
            let _e440 = radius_1;
            param_41 = _e440;
            let _e441 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_38), (&param_39), (&param_40), (&param_41));
            let _e442 = occluded;
            occluded = (_e442 + _e441);
        }
        let _e444 = samples;
        if (_e444 > 1i) {
            let _e446 = origin;
            let _e447 = t;
            let _e449 = b;
            let _e452 = n_1;
            let _e455 = radius_1;
            param_42 = (_e446 + ((((_e447 * 0.3022f) + (_e449 * 0.1104f)) + (_e452 * 0.211f)) * _e455));
            let _e458 = center_2;
            param_43 = _e458;
            let _e459 = eye_2;
            param_44 = _e459;
            let _e460 = radius_1;
            param_45 = _e460;
            let _e461 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_42), (&param_43), (&param_44), (&param_45));
            let _e462 = occluded;
            occluded = (_e462 + _e461);
        }
        let _e464 = samples;
        if (_e464 > 2i) {
            let _e466 = origin;
            let _e467 = t;
            let _e469 = b;
            let _e472 = n_1;
            let _e475 = radius_1;
            param_46 = (_e466 + ((((_e467 * -0.1743f) + (_e469 * -0.0308f)) + (_e472 * 0.0631f)) * _e475));
            let _e478 = center_2;
            param_47 = _e478;
            let _e479 = eye_2;
            param_48 = _e479;
            let _e480 = radius_1;
            param_49 = _e480;
            let _e481 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_46), (&param_47), (&param_48), (&param_49));
            let _e482 = occluded;
            occluded = (_e482 + _e481);
        }
    }
    let _e484 = samples;
    if (_e484 >= 8i) {
        let _e486 = origin;
        let _e487 = t;
        let _e489 = b;
        let _e492 = n_1;
        let _e495 = radius_1;
        param_50 = (_e486 + ((((_e487 * 0.0112f) + (_e489 * -0.1276f)) + (_e492 * 0.0302f)) * _e495));
        let _e498 = center_2;
        param_51 = _e498;
        let _e499 = eye_2;
        param_52 = _e499;
        let _e500 = radius_1;
        param_53 = _e500;
        let _e501 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_50), (&param_51), (&param_52), (&param_53));
        let _e502 = origin;
        let _e503 = t;
        let _e505 = b;
        let _e508 = n_1;
        let _e511 = radius_1;
        param_54 = (_e502 + ((((_e503 * 0.1683f) + (_e505 * -0.3597f)) + (_e508 * 0.344f)) * _e511));
        let _e514 = center_2;
        param_55 = _e514;
        let _e515 = eye_2;
        param_56 = _e515;
        let _e516 = radius_1;
        param_57 = _e516;
        let _e517 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_54), (&param_55), (&param_56), (&param_57));
        let _e518 = origin;
        let _e519 = t;
        let _e521 = b;
        let _e524 = n_1;
        let _e527 = radius_1;
        param_58 = (_e518 + ((((_e519 * -0.0634f) + (_e521 * 0.2358f)) + (_e524 * 0.1204f)) * _e527));
        let _e530 = center_2;
        param_59 = _e530;
        let _e531 = eye_2;
        param_60 = _e531;
        let _e532 = radius_1;
        param_61 = _e532;
        let _e533 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_58), (&param_59), (&param_60), (&param_61));
        let _e534 = origin;
        let _e535 = t;
        let _e537 = b;
        let _e540 = n_1;
        let _e543 = radius_1;
        param_62 = (_e534 + ((((_e535 * -0.2552f) + (_e537 * 0.363f)) + (_e540 * 0.7727f)) * _e543));
        let _e546 = center_2;
        param_63 = _e546;
        let _e547 = eye_2;
        param_64 = _e547;
        let _e548 = radius_1;
        param_65 = _e548;
        let _e549 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64), (&param_65));
        taps_1 = vec4<f32>(_e501, _e517, _e533, _e549);
        let _e552 = taps_1[0u];
        let _e553 = occluded;
        occluded = (_e553 + _e552);
        let _e556 = taps_1[1u];
        let _e557 = occluded;
        occluded = (_e557 + _e556);
        let _e560 = taps_1[2u];
        let _e561 = occluded;
        occluded = (_e561 + _e560);
        let _e564 = taps_1[3u];
        let _e565 = occluded;
        occluded = (_e565 + _e564);
    } else {
        let _e567 = samples;
        if (_e567 > 4i) {
            let _e569 = origin;
            let _e570 = t;
            let _e572 = b;
            let _e575 = n_1;
            let _e578 = radius_1;
            param_66 = (_e569 + ((((_e570 * 0.0112f) + (_e572 * -0.1276f)) + (_e575 * 0.0302f)) * _e578));
            let _e581 = center_2;
            param_67 = _e581;
            let _e582 = eye_2;
            param_68 = _e582;
            let _e583 = radius_1;
            param_69 = _e583;
            let _e584 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_66), (&param_67), (&param_68), (&param_69));
            let _e585 = occluded;
            occluded = (_e585 + _e584);
        }
        let _e587 = samples;
        if (_e587 > 5i) {
            let _e589 = origin;
            let _e590 = t;
            let _e592 = b;
            let _e595 = n_1;
            let _e598 = radius_1;
            param_70 = (_e589 + ((((_e590 * 0.1683f) + (_e592 * -0.3597f)) + (_e595 * 0.344f)) * _e598));
            let _e601 = center_2;
            param_71 = _e601;
            let _e602 = eye_2;
            param_72 = _e602;
            let _e603 = radius_1;
            param_73 = _e603;
            let _e604 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_70), (&param_71), (&param_72), (&param_73));
            let _e605 = occluded;
            occluded = (_e605 + _e604);
        }
        let _e607 = samples;
        if (_e607 > 6i) {
            let _e609 = origin;
            let _e610 = t;
            let _e612 = b;
            let _e615 = n_1;
            let _e618 = radius_1;
            param_74 = (_e609 + ((((_e610 * -0.0634f) + (_e612 * 0.2358f)) + (_e615 * 0.1204f)) * _e618));
            let _e621 = center_2;
            param_75 = _e621;
            let _e622 = eye_2;
            param_76 = _e622;
            let _e623 = radius_1;
            param_77 = _e623;
            let _e624 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e625 = occluded;
            occluded = (_e625 + _e624);
        }
    }
    let _e627 = samples;
    if (_e627 >= 12i) {
        let _e629 = origin;
        let _e630 = t;
        let _e632 = b;
        let _e635 = n_1;
        let _e638 = radius_1;
        param_78 = (_e629 + ((((_e630 * -0.0672f) + (_e632 * 0.0615f)) + (_e635 * 0.0686f)) * _e638));
        let _e641 = center_2;
        param_79 = _e641;
        let _e642 = eye_2;
        param_80 = _e642;
        let _e643 = radius_1;
        param_81 = _e643;
        let _e644 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_78), (&param_79), (&param_80), (&param_81));
        let _e645 = origin;
        let _e646 = t;
        let _e648 = b;
        let _e651 = n_1;
        let _e654 = radius_1;
        param_82 = (_e645 + ((((_e646 * -0.4108f) + (_e648 * 0.1696f)) + (_e651 * 0.0797f)) * _e654));
        let _e657 = center_2;
        param_83 = _e657;
        let _e658 = eye_2;
        param_84 = _e658;
        let _e659 = radius_1;
        param_85 = _e659;
        let _e660 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_82), (&param_83), (&param_84), (&param_85));
        let _e661 = origin;
        let _e662 = t;
        let _e664 = b;
        let _e667 = n_1;
        let _e670 = radius_1;
        param_86 = (_e661 + ((((_e662 * 0.111f) + (_e664 * -0.0706f)) + (_e667 * 0.1844f)) * _e670));
        let _e673 = center_2;
        param_87 = _e673;
        let _e674 = eye_2;
        param_88 = _e674;
        let _e675 = radius_1;
        param_89 = _e675;
        let _e676 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_86), (&param_87), (&param_88), (&param_89));
        let _e677 = origin;
        let _e678 = t;
        let _e680 = b;
        let _e683 = n_1;
        let _e686 = radius_1;
        param_90 = (_e677 + ((((_e678 * 0.7099f) + (_e680 * -0.1561f)) + (_e683 * 0.307f)) * _e686));
        let _e689 = center_2;
        param_91 = _e689;
        let _e690 = eye_2;
        param_92 = _e690;
        let _e691 = radius_1;
        param_93 = _e691;
        let _e692 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_90), (&param_91), (&param_92), (&param_93));
        taps_2 = vec4<f32>(_e644, _e660, _e676, _e692);
        let _e695 = taps_2[0u];
        let _e696 = occluded;
        occluded = (_e696 + _e695);
        let _e699 = taps_2[1u];
        let _e700 = occluded;
        occluded = (_e700 + _e699);
        let _e703 = taps_2[2u];
        let _e704 = occluded;
        occluded = (_e704 + _e703);
        let _e707 = taps_2[3u];
        let _e708 = occluded;
        occluded = (_e708 + _e707);
    } else {
        let _e710 = samples;
        if (_e710 > 8i) {
            let _e712 = origin;
            let _e713 = t;
            let _e715 = b;
            let _e718 = n_1;
            let _e721 = radius_1;
            param_94 = (_e712 + ((((_e713 * -0.0672f) + (_e715 * 0.0615f)) + (_e718 * 0.0686f)) * _e721));
            let _e724 = center_2;
            param_95 = _e724;
            let _e725 = eye_2;
            param_96 = _e725;
            let _e726 = radius_1;
            param_97 = _e726;
            let _e727 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_94), (&param_95), (&param_96), (&param_97));
            let _e728 = occluded;
            occluded = (_e728 + _e727);
        }
        let _e730 = samples;
        if (_e730 > 9i) {
            let _e732 = origin;
            let _e733 = t;
            let _e735 = b;
            let _e738 = n_1;
            let _e741 = radius_1;
            param_98 = (_e732 + ((((_e733 * -0.4108f) + (_e735 * 0.1696f)) + (_e738 * 0.0797f)) * _e741));
            let _e744 = center_2;
            param_99 = _e744;
            let _e745 = eye_2;
            param_100 = _e745;
            let _e746 = radius_1;
            param_101 = _e746;
            let _e747 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_98), (&param_99), (&param_100), (&param_101));
            let _e748 = occluded;
            occluded = (_e748 + _e747);
        }
        let _e750 = samples;
        if (_e750 > 10i) {
            let _e752 = origin;
            let _e753 = t;
            let _e755 = b;
            let _e758 = n_1;
            let _e761 = radius_1;
            param_102 = (_e752 + ((((_e753 * 0.111f) + (_e755 * -0.0706f)) + (_e758 * 0.1844f)) * _e761));
            let _e764 = center_2;
            param_103 = _e764;
            let _e765 = eye_2;
            param_104 = _e765;
            let _e766 = radius_1;
            param_105 = _e766;
            let _e767 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_102), (&param_103), (&param_104), (&param_105));
            let _e768 = occluded;
            occluded = (_e768 + _e767);
        }
    }
    let _e770 = samples;
    if (_e770 >= 16i) {
        let _e772 = origin;
        let _e773 = t;
        let _e775 = b;
        let _e778 = n_1;
        let _e781 = radius_1;
        param_106 = (_e772 + ((((_e773 * 0.0672f) + (_e775 * 0.0876f)) + (_e778 * 0.1106f)) * _e781));
        let _e784 = center_2;
        param_107 = _e784;
        let _e785 = eye_2;
        param_108 = _e785;
        let _e786 = radius_1;
        param_109 = _e786;
        let _e787 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_106), (&param_107), (&param_108), (&param_109));
        let _e788 = origin;
        let _e789 = t;
        let _e791 = b;
        let _e794 = n_1;
        let _e797 = radius_1;
        param_110 = (_e788 + ((((_e789 * 0.174f) + (_e791 * 0.5548f)) + (_e794 * 0.1715f)) * _e797));
        let _e800 = center_2;
        param_111 = _e800;
        let _e801 = eye_2;
        param_112 = _e801;
        let _e802 = radius_1;
        param_113 = _e802;
        let _e803 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_110), (&param_111), (&param_112), (&param_113));
        let _e804 = origin;
        let _e805 = t;
        let _e807 = b;
        let _e810 = n_1;
        let _e813 = radius_1;
        param_114 = (_e804 + ((((_e805 * -0.0586f) + (_e807 * -0.1128f)) + (_e810 * 0.2991f)) * _e813));
        let _e816 = center_2;
        param_115 = _e816;
        let _e817 = eye_2;
        param_116 = _e817;
        let _e818 = radius_1;
        param_117 = _e818;
        let _e819 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_114), (&param_115), (&param_116), (&param_117));
        let _e820 = origin;
        let _e821 = t;
        let _e823 = b;
        let _e826 = n_1;
        let _e829 = radius_1;
        param_118 = (_e820 + ((((_e821 * -0.1116f) + (_e823 * -0.8615f)) + (_e826 * 0.4953f)) * _e829));
        let _e832 = center_2;
        param_119 = _e832;
        let _e833 = eye_2;
        param_120 = _e833;
        let _e834 = radius_1;
        param_121 = _e834;
        let _e835 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_118), (&param_119), (&param_120), (&param_121));
        taps_3 = vec4<f32>(_e787, _e803, _e819, _e835);
        let _e838 = taps_3[0u];
        let _e839 = occluded;
        occluded = (_e839 + _e838);
        let _e842 = taps_3[1u];
        let _e843 = occluded;
        occluded = (_e843 + _e842);
        let _e846 = taps_3[2u];
        let _e847 = occluded;
        occluded = (_e847 + _e846);
        let _e850 = taps_3[3u];
        let _e851 = occluded;
        occluded = (_e851 + _e850);
    } else {
        let _e853 = samples;
        if (_e853 > 12i) {
            let _e855 = origin;
            let _e856 = t;
            let _e858 = b;
            let _e861 = n_1;
            let _e864 = radius_1;
            param_122 = (_e855 + ((((_e856 * 0.0672f) + (_e858 * 0.0876f)) + (_e861 * 0.1106f)) * _e864));
            let _e867 = center_2;
            param_123 = _e867;
            let _e868 = eye_2;
            param_124 = _e868;
            let _e869 = radius_1;
            param_125 = _e869;
            let _e870 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_122), (&param_123), (&param_124), (&param_125));
            let _e871 = occluded;
            occluded = (_e871 + _e870);
        }
        let _e873 = samples;
        if (_e873 > 13i) {
            let _e875 = origin;
            let _e876 = t;
            let _e878 = b;
            let _e881 = n_1;
            let _e884 = radius_1;
            param_126 = (_e875 + ((((_e876 * 0.174f) + (_e878 * 0.5548f)) + (_e881 * 0.1715f)) * _e884));
            let _e887 = center_2;
            param_127 = _e887;
            let _e888 = eye_2;
            param_128 = _e888;
            let _e889 = radius_1;
            param_129 = _e889;
            let _e890 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_126), (&param_127), (&param_128), (&param_129));
            let _e891 = occluded;
            occluded = (_e891 + _e890);
        }
        let _e893 = samples;
        if (_e893 > 14i) {
            let _e895 = origin;
            let _e896 = t;
            let _e898 = b;
            let _e901 = n_1;
            let _e904 = radius_1;
            param_130 = (_e895 + ((((_e896 * -0.0586f) + (_e898 * -0.1128f)) + (_e901 * 0.2991f)) * _e904));
            let _e907 = center_2;
            param_131 = _e907;
            let _e908 = eye_2;
            param_132 = _e908;
            let _e909 = radius_1;
            param_133 = _e909;
            let _e910 = occlusionAt_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_130), (&param_131), (&param_132), (&param_133));
            let _e911 = occluded;
            occluded = (_e911 + _e910);
        }
    }
    let _e913 = occluded;
    let _e914 = samples;
    ao = (1f - (_e913 / f32(max(_e914, 1i))));
    let _e922 = unnamed.occlusionData[0i][1u];
    let _e923 = ao;
    let _e928 = depth_2;
    param_134 = _e928;
    let _e929 = packDepth_u0028_f1_u003b((&param_134));
    return vec4<f32>(clamp((1f - (_e922 * (1f - _e923))), 0f, 1f), _e929.x, _e929.y, _e929.z);
}

fn unpackDepth_u0028_vf3_u003b(v: ptr<function, vec3<f32>>) -> f32 {
    var root: f32;

    let _e130 = (*v);
    root = (dot(round((_e130 * 255f)), vec3<f32>(65536f, 256f, 1f)) / 16777215f);
    let _e135 = root;
    let _e136 = root;
    return (_e135 * _e136);
}

fn blur_u0028_vi2_u003b(p_4: ptr<function, vec2<i32>>) -> f32 {
    var depth_3: f32;
    var param_135: vec2<i32>;
    var unproject: mat4x4<f32>;
    var forward: vec3<f32>;
    var slope: vec2<f32>;
    var start: vec2<f32>;
    var along: vec2<f32>;
    var reference: f32;
    var tolerance: f32;
    var sum: f32;
    var weight_1: f32;
    var middle_1: vec2<i32>;
    var last: vec2<i32>;
    var a: vec4<f32>;
    var b_1: vec4<f32>;
    var c: vec4<f32>;
    var e: vec4<f32>;
    var d_1: f32;
    var param_136: vec3<f32>;
    var at: vec2<f32>;
    var keep: bool;
    var local_6: f32;
    var d_2: f32;
    var param_137: vec3<f32>;
    var at_1: vec2<f32>;
    var keep_1: bool;
    var local_7: f32;
    var d_3: f32;
    var param_138: vec3<f32>;
    var at_2: vec2<f32>;
    var keep_2: bool;
    var local_8: f32;
    var d_4: f32;
    var param_139: vec3<f32>;
    var at_3: vec2<f32>;
    var keep_3: bool;
    var local_9: f32;
    var a_1: vec4<f32>;
    var b_2: vec4<f32>;
    var c_1: vec4<f32>;
    var e_1: vec4<f32>;
    var d_5: f32;
    var param_140: vec3<f32>;
    var at_4: vec2<f32>;
    var keep_4: bool;
    var local_10: f32;
    var d_6: f32;
    var param_141: vec3<f32>;
    var at_5: vec2<f32>;
    var keep_5: bool;
    var local_11: f32;
    var d_7: f32;
    var param_142: vec3<f32>;
    var at_6: vec2<f32>;
    var keep_6: bool;
    var local_12: f32;
    var d_8: f32;
    var param_143: vec3<f32>;
    var at_7: vec2<f32>;
    var keep_7: bool;
    var local_13: f32;
    var a_2: vec4<f32>;
    var b_3: vec4<f32>;
    var c_2: vec4<f32>;
    var e_2: vec4<f32>;
    var d_9: f32;
    var param_144: vec3<f32>;
    var at_8: vec2<f32>;
    var keep_8: bool;
    var local_14: f32;
    var d_10: f32;
    var param_145: vec3<f32>;
    var at_9: vec2<f32>;
    var keep_9: bool;
    var local_15: f32;
    var d_11: f32;
    var param_146: vec3<f32>;
    var at_10: vec2<f32>;
    var keep_10: bool;
    var local_16: f32;
    var d_12: f32;
    var param_147: vec3<f32>;
    var at_11: vec2<f32>;
    var keep_11: bool;
    var local_17: f32;
    var a_3: vec4<f32>;
    var b_4: vec4<f32>;
    var c_3: vec4<f32>;
    var e_3: vec4<f32>;
    var d_13: f32;
    var param_148: vec3<f32>;
    var at_12: vec2<f32>;
    var keep_12: bool;
    var local_18: f32;
    var d_14: f32;
    var param_149: vec3<f32>;
    var at_13: vec2<f32>;
    var keep_13: bool;
    var local_19: f32;
    var d_15: f32;
    var param_150: vec3<f32>;
    var at_14: vec2<f32>;
    var keep_14: bool;
    var local_20: f32;
    var d_16: f32;
    var param_151: vec3<f32>;
    var at_15: vec2<f32>;
    var keep_15: bool;
    var local_21: f32;
    var local_22: f32;
    var phi_1503_: bool;
    var phi_1544_: bool;
    var phi_1585_: bool;
    var phi_1626_: bool;
    var phi_1711_: bool;
    var phi_1752_: bool;
    var phi_1793_: bool;
    var phi_1834_: bool;
    var phi_1917_: bool;
    var phi_1958_: bool;
    var phi_1999_: bool;
    var phi_2040_: bool;
    var phi_2124_: bool;
    var phi_2165_: bool;
    var phi_2206_: bool;
    var phi_2247_: bool;

    let _e239 = (*p_4);
    param_135 = _e239;
    let _e240 = depthAt_u0028_vi2_u003b((&param_135));
    depth_3 = _e240;
    let _e241 = depth_3;
    if (_e241 <= 0f) {
        return 1f;
    }
    let _e245 = unnamed.occlusionMatrices[1i];
    unproject = _e245;
    let _e247 = unproject[0];
    let _e250 = unproject[1];
    forward = normalize(cross(_e247.xyz, _e250.xyz));
    let _e254 = forward;
    let _e256 = unproject[2];
    let _e260 = unnamed.occlusionData[1i];
    let _e264 = unproject[2][3u];
    let _e270 = unproject[2][3u];
    slope = vec2<f32>(dot(_e254, (_e256.xyz - (_e260.xyz * _e264))), _e270);
    let _e272 = forward;
    let _e274 = unproject[3];
    let _e278 = unnamed.occlusionData[1i];
    let _e282 = unproject[3][3u];
    let _e288 = unproject[3][3u];
    start = vec2<f32>(dot(_e272, (_e274.xyz - (_e278.xyz * _e282))), _e288);
    let _e290 = start;
    let _e291 = slope;
    let _e292 = depth_3;
    along = (_e290 + (_e291 * _e292));
    let _e296 = along[0u];
    let _e298 = along[1u];
    reference = (_e296 / _e298);
    let _e300 = reference;
    tolerance = ((0.05f * abs(_e300)) + 0.02f);
    sum = 0f;
    weight_1 = 0f;
    let _e304 = (*p_4);
    let _e305 = stride_u0028_();
    let _e309 = stride_u0028_();
    middle_1 = ((_e304 + vec2((_e305 / 2i))) / vec2(_e309));
    let _e312 = textureDimensions(rawOcclusionTexture, 0i);
    last = (vec2<i32>(_e312) - vec2(1i));
    let _e316 = middle_1;
    let _e318 = last;
    let _e320 = textureLoad(rawOcclusionTexture, clamp((_e316 + vec2<i32>(-2i, -2i)), vec2<i32>(0i, 0i), _e318), 0i);
    a = _e320;
    let _e321 = middle_1;
    let _e323 = last;
    let _e325 = textureLoad(rawOcclusionTexture, clamp((_e321 + vec2<i32>(-1i, -2i)), vec2<i32>(0i, 0i), _e323), 0i);
    b_1 = _e325;
    let _e326 = middle_1;
    let _e328 = last;
    let _e330 = textureLoad(rawOcclusionTexture, clamp((_e326 + vec2<i32>(0i, -2i)), vec2<i32>(0i, 0i), _e328), 0i);
    c = _e330;
    let _e331 = middle_1;
    let _e333 = last;
    let _e335 = textureLoad(rawOcclusionTexture, clamp((_e331 + vec2<i32>(1i, -2i)), vec2<i32>(0i, 0i), _e333), 0i);
    e = _e335;
    let _e336 = a;
    param_136 = _e336.yzw;
    let _e338 = unpackDepth_u0028_vf3_u003b((&param_136));
    d_1 = _e338;
    let _e339 = start;
    let _e340 = slope;
    let _e341 = d_1;
    at = (_e339 + (_e340 * _e341));
    let _e344 = d_1;
    let _e345 = (_e344 > 0f);
    phi_1503_ = _e345;
    if _e345 {
        let _e347 = at[0u];
        let _e349 = at[1u];
        let _e351 = reference;
        let _e354 = tolerance;
        phi_1503_ = (abs(((_e347 / _e349) - _e351)) <= _e354);
    }
    let _e357 = phi_1503_;
    keep = _e357;
    let _e358 = keep;
    if _e358 {
        let _e360 = a[0u];
        local_6 = _e360;
    } else {
        local_6 = 0f;
    }
    let _e361 = local_6;
    let _e362 = sum;
    sum = (_e362 + _e361);
    let _e364 = keep;
    let _e366 = weight_1;
    weight_1 = (_e366 + select(0f, 1f, _e364));
    let _e368 = b_1;
    param_137 = _e368.yzw;
    let _e370 = unpackDepth_u0028_vf3_u003b((&param_137));
    d_2 = _e370;
    let _e371 = start;
    let _e372 = slope;
    let _e373 = d_2;
    at_1 = (_e371 + (_e372 * _e373));
    let _e376 = d_2;
    let _e377 = (_e376 > 0f);
    phi_1544_ = _e377;
    if _e377 {
        let _e379 = at_1[0u];
        let _e381 = at_1[1u];
        let _e383 = reference;
        let _e386 = tolerance;
        phi_1544_ = (abs(((_e379 / _e381) - _e383)) <= _e386);
    }
    let _e389 = phi_1544_;
    keep_1 = _e389;
    let _e390 = keep_1;
    if _e390 {
        let _e392 = b_1[0u];
        local_7 = _e392;
    } else {
        local_7 = 0f;
    }
    let _e393 = local_7;
    let _e394 = sum;
    sum = (_e394 + _e393);
    let _e396 = keep_1;
    let _e398 = weight_1;
    weight_1 = (_e398 + select(0f, 1f, _e396));
    let _e400 = c;
    param_138 = _e400.yzw;
    let _e402 = unpackDepth_u0028_vf3_u003b((&param_138));
    d_3 = _e402;
    let _e403 = start;
    let _e404 = slope;
    let _e405 = d_3;
    at_2 = (_e403 + (_e404 * _e405));
    let _e408 = d_3;
    let _e409 = (_e408 > 0f);
    phi_1585_ = _e409;
    if _e409 {
        let _e411 = at_2[0u];
        let _e413 = at_2[1u];
        let _e415 = reference;
        let _e418 = tolerance;
        phi_1585_ = (abs(((_e411 / _e413) - _e415)) <= _e418);
    }
    let _e421 = phi_1585_;
    keep_2 = _e421;
    let _e422 = keep_2;
    if _e422 {
        let _e424 = c[0u];
        local_8 = _e424;
    } else {
        local_8 = 0f;
    }
    let _e425 = local_8;
    let _e426 = sum;
    sum = (_e426 + _e425);
    let _e428 = keep_2;
    let _e430 = weight_1;
    weight_1 = (_e430 + select(0f, 1f, _e428));
    let _e432 = e;
    param_139 = _e432.yzw;
    let _e434 = unpackDepth_u0028_vf3_u003b((&param_139));
    d_4 = _e434;
    let _e435 = start;
    let _e436 = slope;
    let _e437 = d_4;
    at_3 = (_e435 + (_e436 * _e437));
    let _e440 = d_4;
    let _e441 = (_e440 > 0f);
    phi_1626_ = _e441;
    if _e441 {
        let _e443 = at_3[0u];
        let _e445 = at_3[1u];
        let _e447 = reference;
        let _e450 = tolerance;
        phi_1626_ = (abs(((_e443 / _e445) - _e447)) <= _e450);
    }
    let _e453 = phi_1626_;
    keep_3 = _e453;
    let _e454 = keep_3;
    if _e454 {
        let _e456 = e[0u];
        local_9 = _e456;
    } else {
        local_9 = 0f;
    }
    let _e457 = local_9;
    let _e458 = sum;
    sum = (_e458 + _e457);
    let _e460 = keep_3;
    let _e462 = weight_1;
    weight_1 = (_e462 + select(0f, 1f, _e460));
    let _e464 = middle_1;
    let _e466 = last;
    let _e468 = textureLoad(rawOcclusionTexture, clamp((_e464 + vec2<i32>(-2i, -1i)), vec2<i32>(0i, 0i), _e466), 0i);
    a_1 = _e468;
    let _e469 = middle_1;
    let _e471 = last;
    let _e473 = textureLoad(rawOcclusionTexture, clamp((_e469 + vec2<i32>(-1i, -1i)), vec2<i32>(0i, 0i), _e471), 0i);
    b_2 = _e473;
    let _e474 = middle_1;
    let _e476 = last;
    let _e478 = textureLoad(rawOcclusionTexture, clamp((_e474 + vec2<i32>(0i, -1i)), vec2<i32>(0i, 0i), _e476), 0i);
    c_1 = _e478;
    let _e479 = middle_1;
    let _e481 = last;
    let _e483 = textureLoad(rawOcclusionTexture, clamp((_e479 + vec2<i32>(1i, -1i)), vec2<i32>(0i, 0i), _e481), 0i);
    e_1 = _e483;
    let _e484 = a_1;
    param_140 = _e484.yzw;
    let _e486 = unpackDepth_u0028_vf3_u003b((&param_140));
    d_5 = _e486;
    let _e487 = start;
    let _e488 = slope;
    let _e489 = d_5;
    at_4 = (_e487 + (_e488 * _e489));
    let _e492 = d_5;
    let _e493 = (_e492 > 0f);
    phi_1711_ = _e493;
    if _e493 {
        let _e495 = at_4[0u];
        let _e497 = at_4[1u];
        let _e499 = reference;
        let _e502 = tolerance;
        phi_1711_ = (abs(((_e495 / _e497) - _e499)) <= _e502);
    }
    let _e505 = phi_1711_;
    keep_4 = _e505;
    let _e506 = keep_4;
    if _e506 {
        let _e508 = a_1[0u];
        local_10 = _e508;
    } else {
        local_10 = 0f;
    }
    let _e509 = local_10;
    let _e510 = sum;
    sum = (_e510 + _e509);
    let _e512 = keep_4;
    let _e514 = weight_1;
    weight_1 = (_e514 + select(0f, 1f, _e512));
    let _e516 = b_2;
    param_141 = _e516.yzw;
    let _e518 = unpackDepth_u0028_vf3_u003b((&param_141));
    d_6 = _e518;
    let _e519 = start;
    let _e520 = slope;
    let _e521 = d_6;
    at_5 = (_e519 + (_e520 * _e521));
    let _e524 = d_6;
    let _e525 = (_e524 > 0f);
    phi_1752_ = _e525;
    if _e525 {
        let _e527 = at_5[0u];
        let _e529 = at_5[1u];
        let _e531 = reference;
        let _e534 = tolerance;
        phi_1752_ = (abs(((_e527 / _e529) - _e531)) <= _e534);
    }
    let _e537 = phi_1752_;
    keep_5 = _e537;
    let _e538 = keep_5;
    if _e538 {
        let _e540 = b_2[0u];
        local_11 = _e540;
    } else {
        local_11 = 0f;
    }
    let _e541 = local_11;
    let _e542 = sum;
    sum = (_e542 + _e541);
    let _e544 = keep_5;
    let _e546 = weight_1;
    weight_1 = (_e546 + select(0f, 1f, _e544));
    let _e548 = c_1;
    param_142 = _e548.yzw;
    let _e550 = unpackDepth_u0028_vf3_u003b((&param_142));
    d_7 = _e550;
    let _e551 = start;
    let _e552 = slope;
    let _e553 = d_7;
    at_6 = (_e551 + (_e552 * _e553));
    let _e556 = d_7;
    let _e557 = (_e556 > 0f);
    phi_1793_ = _e557;
    if _e557 {
        let _e559 = at_6[0u];
        let _e561 = at_6[1u];
        let _e563 = reference;
        let _e566 = tolerance;
        phi_1793_ = (abs(((_e559 / _e561) - _e563)) <= _e566);
    }
    let _e569 = phi_1793_;
    keep_6 = _e569;
    let _e570 = keep_6;
    if _e570 {
        let _e572 = c_1[0u];
        local_12 = _e572;
    } else {
        local_12 = 0f;
    }
    let _e573 = local_12;
    let _e574 = sum;
    sum = (_e574 + _e573);
    let _e576 = keep_6;
    let _e578 = weight_1;
    weight_1 = (_e578 + select(0f, 1f, _e576));
    let _e580 = e_1;
    param_143 = _e580.yzw;
    let _e582 = unpackDepth_u0028_vf3_u003b((&param_143));
    d_8 = _e582;
    let _e583 = start;
    let _e584 = slope;
    let _e585 = d_8;
    at_7 = (_e583 + (_e584 * _e585));
    let _e588 = d_8;
    let _e589 = (_e588 > 0f);
    phi_1834_ = _e589;
    if _e589 {
        let _e591 = at_7[0u];
        let _e593 = at_7[1u];
        let _e595 = reference;
        let _e598 = tolerance;
        phi_1834_ = (abs(((_e591 / _e593) - _e595)) <= _e598);
    }
    let _e601 = phi_1834_;
    keep_7 = _e601;
    let _e602 = keep_7;
    if _e602 {
        let _e604 = e_1[0u];
        local_13 = _e604;
    } else {
        local_13 = 0f;
    }
    let _e605 = local_13;
    let _e606 = sum;
    sum = (_e606 + _e605);
    let _e608 = keep_7;
    let _e610 = weight_1;
    weight_1 = (_e610 + select(0f, 1f, _e608));
    let _e612 = middle_1;
    let _e614 = last;
    let _e616 = textureLoad(rawOcclusionTexture, clamp((_e612 + vec2<i32>(-2i, 0i)), vec2<i32>(0i, 0i), _e614), 0i);
    a_2 = _e616;
    let _e617 = middle_1;
    let _e619 = last;
    let _e621 = textureLoad(rawOcclusionTexture, clamp((_e617 + vec2<i32>(-1i, 0i)), vec2<i32>(0i, 0i), _e619), 0i);
    b_3 = _e621;
    let _e622 = middle_1;
    let _e624 = last;
    let _e626 = textureLoad(rawOcclusionTexture, clamp((_e622 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e624), 0i);
    c_2 = _e626;
    let _e627 = middle_1;
    let _e629 = last;
    let _e631 = textureLoad(rawOcclusionTexture, clamp((_e627 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e629), 0i);
    e_2 = _e631;
    let _e632 = a_2;
    param_144 = _e632.yzw;
    let _e634 = unpackDepth_u0028_vf3_u003b((&param_144));
    d_9 = _e634;
    let _e635 = start;
    let _e636 = slope;
    let _e637 = d_9;
    at_8 = (_e635 + (_e636 * _e637));
    let _e640 = d_9;
    let _e641 = (_e640 > 0f);
    phi_1917_ = _e641;
    if _e641 {
        let _e643 = at_8[0u];
        let _e645 = at_8[1u];
        let _e647 = reference;
        let _e650 = tolerance;
        phi_1917_ = (abs(((_e643 / _e645) - _e647)) <= _e650);
    }
    let _e653 = phi_1917_;
    keep_8 = _e653;
    let _e654 = keep_8;
    if _e654 {
        let _e656 = a_2[0u];
        local_14 = _e656;
    } else {
        local_14 = 0f;
    }
    let _e657 = local_14;
    let _e658 = sum;
    sum = (_e658 + _e657);
    let _e660 = keep_8;
    let _e662 = weight_1;
    weight_1 = (_e662 + select(0f, 1f, _e660));
    let _e664 = b_3;
    param_145 = _e664.yzw;
    let _e666 = unpackDepth_u0028_vf3_u003b((&param_145));
    d_10 = _e666;
    let _e667 = start;
    let _e668 = slope;
    let _e669 = d_10;
    at_9 = (_e667 + (_e668 * _e669));
    let _e672 = d_10;
    let _e673 = (_e672 > 0f);
    phi_1958_ = _e673;
    if _e673 {
        let _e675 = at_9[0u];
        let _e677 = at_9[1u];
        let _e679 = reference;
        let _e682 = tolerance;
        phi_1958_ = (abs(((_e675 / _e677) - _e679)) <= _e682);
    }
    let _e685 = phi_1958_;
    keep_9 = _e685;
    let _e686 = keep_9;
    if _e686 {
        let _e688 = b_3[0u];
        local_15 = _e688;
    } else {
        local_15 = 0f;
    }
    let _e689 = local_15;
    let _e690 = sum;
    sum = (_e690 + _e689);
    let _e692 = keep_9;
    let _e694 = weight_1;
    weight_1 = (_e694 + select(0f, 1f, _e692));
    let _e696 = c_2;
    param_146 = _e696.yzw;
    let _e698 = unpackDepth_u0028_vf3_u003b((&param_146));
    d_11 = _e698;
    let _e699 = start;
    let _e700 = slope;
    let _e701 = d_11;
    at_10 = (_e699 + (_e700 * _e701));
    let _e704 = d_11;
    let _e705 = (_e704 > 0f);
    phi_1999_ = _e705;
    if _e705 {
        let _e707 = at_10[0u];
        let _e709 = at_10[1u];
        let _e711 = reference;
        let _e714 = tolerance;
        phi_1999_ = (abs(((_e707 / _e709) - _e711)) <= _e714);
    }
    let _e717 = phi_1999_;
    keep_10 = _e717;
    let _e718 = keep_10;
    if _e718 {
        let _e720 = c_2[0u];
        local_16 = _e720;
    } else {
        local_16 = 0f;
    }
    let _e721 = local_16;
    let _e722 = sum;
    sum = (_e722 + _e721);
    let _e724 = keep_10;
    let _e726 = weight_1;
    weight_1 = (_e726 + select(0f, 1f, _e724));
    let _e728 = e_2;
    param_147 = _e728.yzw;
    let _e730 = unpackDepth_u0028_vf3_u003b((&param_147));
    d_12 = _e730;
    let _e731 = start;
    let _e732 = slope;
    let _e733 = d_12;
    at_11 = (_e731 + (_e732 * _e733));
    let _e736 = d_12;
    let _e737 = (_e736 > 0f);
    phi_2040_ = _e737;
    if _e737 {
        let _e739 = at_11[0u];
        let _e741 = at_11[1u];
        let _e743 = reference;
        let _e746 = tolerance;
        phi_2040_ = (abs(((_e739 / _e741) - _e743)) <= _e746);
    }
    let _e749 = phi_2040_;
    keep_11 = _e749;
    let _e750 = keep_11;
    if _e750 {
        let _e752 = e_2[0u];
        local_17 = _e752;
    } else {
        local_17 = 0f;
    }
    let _e753 = local_17;
    let _e754 = sum;
    sum = (_e754 + _e753);
    let _e756 = keep_11;
    let _e758 = weight_1;
    weight_1 = (_e758 + select(0f, 1f, _e756));
    let _e760 = middle_1;
    let _e762 = last;
    let _e764 = textureLoad(rawOcclusionTexture, clamp((_e760 + vec2<i32>(-2i, 1i)), vec2<i32>(0i, 0i), _e762), 0i);
    a_3 = _e764;
    let _e765 = middle_1;
    let _e767 = last;
    let _e769 = textureLoad(rawOcclusionTexture, clamp((_e765 + vec2<i32>(-1i, 1i)), vec2<i32>(0i, 0i), _e767), 0i);
    b_4 = _e769;
    let _e770 = middle_1;
    let _e772 = last;
    let _e774 = textureLoad(rawOcclusionTexture, clamp((_e770 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e772), 0i);
    c_3 = _e774;
    let _e775 = middle_1;
    let _e777 = last;
    let _e779 = textureLoad(rawOcclusionTexture, clamp((_e775 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e777), 0i);
    e_3 = _e779;
    let _e780 = a_3;
    param_148 = _e780.yzw;
    let _e782 = unpackDepth_u0028_vf3_u003b((&param_148));
    d_13 = _e782;
    let _e783 = start;
    let _e784 = slope;
    let _e785 = d_13;
    at_12 = (_e783 + (_e784 * _e785));
    let _e788 = d_13;
    let _e789 = (_e788 > 0f);
    phi_2124_ = _e789;
    if _e789 {
        let _e791 = at_12[0u];
        let _e793 = at_12[1u];
        let _e795 = reference;
        let _e798 = tolerance;
        phi_2124_ = (abs(((_e791 / _e793) - _e795)) <= _e798);
    }
    let _e801 = phi_2124_;
    keep_12 = _e801;
    let _e802 = keep_12;
    if _e802 {
        let _e804 = a_3[0u];
        local_18 = _e804;
    } else {
        local_18 = 0f;
    }
    let _e805 = local_18;
    let _e806 = sum;
    sum = (_e806 + _e805);
    let _e808 = keep_12;
    let _e810 = weight_1;
    weight_1 = (_e810 + select(0f, 1f, _e808));
    let _e812 = b_4;
    param_149 = _e812.yzw;
    let _e814 = unpackDepth_u0028_vf3_u003b((&param_149));
    d_14 = _e814;
    let _e815 = start;
    let _e816 = slope;
    let _e817 = d_14;
    at_13 = (_e815 + (_e816 * _e817));
    let _e820 = d_14;
    let _e821 = (_e820 > 0f);
    phi_2165_ = _e821;
    if _e821 {
        let _e823 = at_13[0u];
        let _e825 = at_13[1u];
        let _e827 = reference;
        let _e830 = tolerance;
        phi_2165_ = (abs(((_e823 / _e825) - _e827)) <= _e830);
    }
    let _e833 = phi_2165_;
    keep_13 = _e833;
    let _e834 = keep_13;
    if _e834 {
        let _e836 = b_4[0u];
        local_19 = _e836;
    } else {
        local_19 = 0f;
    }
    let _e837 = local_19;
    let _e838 = sum;
    sum = (_e838 + _e837);
    let _e840 = keep_13;
    let _e842 = weight_1;
    weight_1 = (_e842 + select(0f, 1f, _e840));
    let _e844 = c_3;
    param_150 = _e844.yzw;
    let _e846 = unpackDepth_u0028_vf3_u003b((&param_150));
    d_15 = _e846;
    let _e847 = start;
    let _e848 = slope;
    let _e849 = d_15;
    at_14 = (_e847 + (_e848 * _e849));
    let _e852 = d_15;
    let _e853 = (_e852 > 0f);
    phi_2206_ = _e853;
    if _e853 {
        let _e855 = at_14[0u];
        let _e857 = at_14[1u];
        let _e859 = reference;
        let _e862 = tolerance;
        phi_2206_ = (abs(((_e855 / _e857) - _e859)) <= _e862);
    }
    let _e865 = phi_2206_;
    keep_14 = _e865;
    let _e866 = keep_14;
    if _e866 {
        let _e868 = c_3[0u];
        local_20 = _e868;
    } else {
        local_20 = 0f;
    }
    let _e869 = local_20;
    let _e870 = sum;
    sum = (_e870 + _e869);
    let _e872 = keep_14;
    let _e874 = weight_1;
    weight_1 = (_e874 + select(0f, 1f, _e872));
    let _e876 = e_3;
    param_151 = _e876.yzw;
    let _e878 = unpackDepth_u0028_vf3_u003b((&param_151));
    d_16 = _e878;
    let _e879 = start;
    let _e880 = slope;
    let _e881 = d_16;
    at_15 = (_e879 + (_e880 * _e881));
    let _e884 = d_16;
    let _e885 = (_e884 > 0f);
    phi_2247_ = _e885;
    if _e885 {
        let _e887 = at_15[0u];
        let _e889 = at_15[1u];
        let _e891 = reference;
        let _e894 = tolerance;
        phi_2247_ = (abs(((_e887 / _e889) - _e891)) <= _e894);
    }
    let _e897 = phi_2247_;
    keep_15 = _e897;
    let _e898 = keep_15;
    if _e898 {
        let _e900 = e_3[0u];
        local_21 = _e900;
    } else {
        local_21 = 0f;
    }
    let _e901 = local_21;
    let _e902 = sum;
    sum = (_e902 + _e901);
    let _e904 = keep_15;
    let _e906 = weight_1;
    weight_1 = (_e906 + select(0f, 1f, _e904));
    let _e908 = weight_1;
    if (_e908 > 0f) {
        let _e910 = sum;
        let _e911 = weight_1;
        local_22 = (_e910 / _e911);
    } else {
        let _e913 = (*p_4);
        let _e914 = stride_u0028_();
        let _e917 = last;
        let _e919 = textureLoad(rawOcclusionTexture, min((_e913 / vec2(_e914)), _e917), 0i);
        local_22 = _e919.x;
    }
    let _e921 = local_22;
    return _e921;
}

fn main_1() {
    var p_5: vec2<i32>;
    var local_23: vec4<f32>;
    var param_152: vec2<i32>;
    var param_153: vec2<i32>;

    let _e132 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e132.xy);
    let _e138 = unnamed.occlusionData[0i][3u];
    if (_e138 > 0.5f) {
        let _e140 = p_5;
        param_152 = _e140;
        let _e141 = blur_u0028_vi2_u003b((&param_152));
        let _e142 = vec3(_e141);
        local_23 = vec4<f32>(_e142.x, _e142.y, _e142.z, 1f);
    } else {
        let _e147 = p_5;
        param_153 = _e147;
        let _e148 = trace_u0028_vi2_u003b((&param_153));
        local_23 = _e148;
    }
    let _e149 = local_23;
    pixel = _e149;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
