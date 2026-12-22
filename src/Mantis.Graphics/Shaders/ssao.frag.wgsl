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

    let _e111 = (*depth);
    bits = floor(((_e111 * 16777215f) + 0.5f));
    let _e115 = bits;
    high = floor((_e115 / 65536f));
    let _e118 = bits;
    let _e119 = high;
    rest = (_e118 - (_e119 * 65536f));
    let _e122 = rest;
    middle = floor((_e122 / 256f));
    let _e125 = high;
    let _e126 = middle;
    let _e127 = rest;
    let _e128 = middle;
    return (vec3<f32>(_e125, _e126, (_e127 - (_e128 * 256f))) / vec3(255f));
}

fn toUV_u0028_vf2_u003b(ndc: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv: vec2<f32>;

    let _e108 = (*ndc);
    uv = ((_e108 * 0.5f) + vec2(0.5f));
    let _e113 = uv[1u];
    uv[1u] = (1f - _e113);
    let _e116 = uv;
    return _e116;
}

fn size_u0028_() -> vec2<i32> {
    let _e106 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e106);
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth_1: ptr<function, f32>) -> vec3<f32> {
    var uv_1: vec2<f32>;
    var ndc_1: vec2<f32>;
    var h: vec4<f32>;

    let _e111 = (*p);
    let _e115 = size_u0028_();
    uv_1 = ((vec2<f32>(_e111) + vec2(0.5f)) / vec2<f32>(_e115));
    let _e118 = uv_1;
    ndc_1 = ((_e118 * 2f) - vec2(1f));
    let _e123 = ndc_1[1u];
    ndc_1[1u] = -(_e123);
    let _e128 = unnamed.occlusionMatrices[1i];
    let _e129 = ndc_1;
    let _e130 = (*depth_1);
    h = (_e128 * vec4<f32>(_e129.x, _e129.y, _e130, 1f));
    let _e135 = h;
    let _e138 = h[3u];
    return (_e135.xyz / vec3(_e138));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e107 = (*p_1);
    let _e108 = size_u0028_();
    let _e112 = textureLoad(sceneDepthTexture, clamp(_e107, vec2<i32>(0i, 0i), (_e108 - vec2(1i))), 0i);
    return _e112.x;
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

    let _e133 = (*p_2);
    let _e135 = (*p_2);
    param = (_e135 - vec2<i32>(1i, 0i));
    let _e137 = depthAt_u0028_vi2_u003b((&param));
    param_1 = (_e133 - vec2<i32>(1i, 0i));
    param_2 = _e137;
    let _e138 = positionAt_u0028_vi2_u003b_f1_u003b((&param_1), (&param_2));
    left = _e138;
    let _e139 = (*p_2);
    let _e141 = (*p_2);
    param_3 = (_e141 + vec2<i32>(1i, 0i));
    let _e143 = depthAt_u0028_vi2_u003b((&param_3));
    param_4 = (_e139 + vec2<i32>(1i, 0i));
    param_5 = _e143;
    let _e144 = positionAt_u0028_vi2_u003b_f1_u003b((&param_4), (&param_5));
    right = _e144;
    let _e145 = (*p_2);
    let _e147 = (*p_2);
    param_6 = (_e147 - vec2<i32>(0i, 1i));
    let _e149 = depthAt_u0028_vi2_u003b((&param_6));
    param_7 = (_e145 - vec2<i32>(0i, 1i));
    param_8 = _e149;
    let _e150 = positionAt_u0028_vi2_u003b_f1_u003b((&param_7), (&param_8));
    down = _e150;
    let _e151 = (*p_2);
    let _e153 = (*p_2);
    param_9 = (_e153 + vec2<i32>(0i, 1i));
    let _e155 = depthAt_u0028_vi2_u003b((&param_9));
    param_10 = (_e151 + vec2<i32>(0i, 1i));
    param_11 = _e155;
    let _e156 = positionAt_u0028_vi2_u003b_f1_u003b((&param_10), (&param_11));
    up = _e156;
    let _e157 = right;
    let _e158 = (*center);
    let _e160 = (*center);
    let _e161 = left;
    if (distance(_e157, _e158) < distance(_e160, _e161)) {
        let _e164 = right;
        let _e165 = (*center);
        local = (_e164 - _e165);
    } else {
        let _e167 = (*center);
        let _e168 = left;
        local = (_e167 - _e168);
    }
    let _e170 = local;
    dx = _e170;
    let _e171 = up;
    let _e172 = (*center);
    let _e174 = (*center);
    let _e175 = down;
    if (distance(_e171, _e172) < distance(_e174, _e175)) {
        let _e178 = up;
        let _e179 = (*center);
        local_1 = (_e178 - _e179);
    } else {
        let _e181 = (*center);
        let _e182 = down;
        local_1 = (_e181 - _e182);
    }
    let _e184 = local_1;
    dy = _e184;
    let _e185 = dx;
    let _e186 = dy;
    n = cross(_e185, _e186);
    let _e188 = n;
    len = length(_e188);
    let _e190 = len;
    if (_e190 > 0.000000000001f) {
        let _e192 = n;
        let _e193 = len;
        local_2 = (_e192 / vec3(_e193));
    } else {
        local_2 = vec3<f32>(0f, 1f, 0f);
    }
    let _e196 = local_2;
    n = _e196;
    let _e197 = n;
    let _e198 = (*eye);
    let _e199 = (*center);
    if (dot(_e197, (_e198 - _e199)) < 0f) {
        let _e203 = n;
        local_3 = -(_e203);
    } else {
        let _e205 = n;
        local_3 = _e205;
    }
    let _e206 = local_3;
    return _e206;
}

fn stride_u0028_() -> i32 {
    let _e109 = unnamed.occlusionData[1i][3u];
    return max(i32(_e109), 1i);
}

fn trace_u0028_vi2_u003b(traced: ptr<function, vec2<i32>>) -> vec4<f32> {
    var p_3: vec2<i32>;
    var depth_2: f32;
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
    var param_22: f32;

    let _e147 = (*traced);
    let _e148 = stride_u0028_();
    let _e151 = size_u0028_();
    p_3 = min((_e147 * vec2(_e148)), (_e151 - vec2(1i)));
    let _e155 = p_3;
    param_12 = _e155;
    let _e156 = depthAt_u0028_vi2_u003b((&param_12));
    depth_2 = _e156;
    let _e157 = depth_2;
    if (_e157 >= 0.9999998f) {
        return vec4<f32>(1f, 1f, 1f, 1f);
    }
    let _e161 = unnamed.occlusionData[1i];
    eye_1 = _e161.xyz;
    let _e163 = p_3;
    param_13 = _e163;
    let _e164 = depth_2;
    param_14 = _e164;
    let _e165 = positionAt_u0028_vi2_u003b_f1_u003b((&param_13), (&param_14));
    center_1 = _e165;
    let _e166 = p_3;
    param_15 = _e166;
    let _e167 = center_1;
    param_16 = _e167;
    let _e168 = eye_1;
    param_17 = _e168;
    let _e169 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_15), (&param_16), (&param_17));
    n_1 = _e169;
    let _e171 = (*traced)[0u];
    let _e174 = (*traced)[1u];
    angle = (f32(((_e171 & 3i) + (4i * (_e174 & 3i)))) * 0.3926991f);
    let _e181 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e181) < 0.99f)));
    let _e186 = helper;
    let _e187 = n_1;
    t0_ = normalize(cross(_e186, _e187));
    let _e190 = n_1;
    let _e191 = t0_;
    b0_ = cross(_e190, _e191);
    let _e193 = t0_;
    let _e194 = angle;
    let _e197 = b0_;
    let _e198 = angle;
    t = ((_e193 * cos(_e194)) + (_e197 * sin(_e198)));
    let _e202 = n_1;
    let _e203 = t;
    b = cross(_e202, _e203);
    let _e208 = unnamed.occlusionData[0i][0u];
    radius = _e208;
    let _e212 = unnamed.occlusionData[0i][2u];
    samples = i32(_e212);
    occluded = 0f;
    let _e214 = center_1;
    let _e215 = n_1;
    let _e216 = radius;
    origin = (_e214 + (_e215 * (0.02f * _e216)));
    let _e220 = eye_1;
    let _e221 = origin;
    centerDistance = distance(_e220, _e221);
    i = 0i;
    loop {
        let _e223 = i;
        if (_e223 < 16i) {
            let _e225 = i;
            let _e226 = samples;
            if (_e225 >= _e226) {
                break;
            }
            let _e228 = i;
            indexable = array<vec3<f32>, 16>(vec3<f32>(0.0237f, 0f, 0.1008f), vec3<f32>(0.3022f, 0.1104f, 0.211f), vec3<f32>(-0.1743f, -0.0308f, 0.0631f), vec3<f32>(-0.3897f, -0.2258f, 0.5282f), vec3<f32>(0.0112f, -0.1276f, 0.0302f), vec3<f32>(0.1683f, -0.3597f, 0.344f), vec3<f32>(-0.0634f, 0.2358f, 0.1204f), vec3<f32>(-0.2552f, 0.363f, 0.7727f), vec3<f32>(-0.0672f, 0.0615f, 0.0686f), vec3<f32>(-0.4108f, 0.1696f, 0.0797f), vec3<f32>(0.111f, -0.0706f, 0.1844f), vec3<f32>(0.7099f, -0.1561f, 0.307f), vec3<f32>(0.0672f, 0.0876f, 0.1106f), vec3<f32>(0.174f, 0.5548f, 0.1715f), vec3<f32>(-0.0586f, -0.1128f, 0.2991f), vec3<f32>(-0.1116f, -0.8615f, 0.4953f));
            let _e230 = indexable[_e228];
            k = _e230;
            let _e231 = origin;
            let _e232 = t;
            let _e234 = k[0u];
            let _e236 = b;
            let _e238 = k[1u];
            let _e241 = n_1;
            let _e243 = k[2u];
            let _e246 = radius;
            s = (_e231 + ((((_e232 * _e234) + (_e236 * _e238)) + (_e241 * _e243)) * _e246));
            let _e251 = unnamed.occlusionMatrices[0i];
            let _e252 = s;
            clip = (_e251 * vec4<f32>(_e252.x, _e252.y, _e252.z, 1f));
            let _e259 = clip[3u];
            if (_e259 <= 0f) {
                continue;
            }
            let _e261 = clip;
            let _e264 = clip[3u];
            ndc_2 = (_e261.xyz / vec3(_e264));
            let _e267 = ndc_2;
            if any((abs(_e267.xy) > vec2<f32>(1f, 1f))) {
                continue;
            }
            let _e272 = ndc_2;
            param_18 = _e272.xy;
            let _e274 = toUV_u0028_vf2_u003b((&param_18));
            let _e275 = size_u0028_();
            q = vec2<i32>(floor((_e274 * vec2<f32>(_e275))));
            let _e280 = q;
            param_19 = _e280;
            let _e281 = depthAt_u0028_vi2_u003b((&param_19));
            d = _e281;
            let _e282 = d;
            if (_e282 >= 0.9999998f) {
                continue;
            }
            let _e284 = q;
            param_20 = _e284;
            let _e285 = d;
            param_21 = _e285;
            let _e286 = positionAt_u0028_vi2_u003b_f1_u003b((&param_20), (&param_21));
            surface = _e286;
            let _e287 = eye_1;
            let _e288 = s;
            let _e290 = eye_1;
            let _e291 = surface;
            hidden = (distance(_e287, _e288) - distance(_e290, _e291));
            let _e294 = hidden;
            let _e295 = radius;
            if (_e294 > (0.02f * _e295)) {
                let _e298 = surface;
                let _e299 = center_1;
                range = distance(_e298, _e299);
                let _e301 = range;
                let _e302 = radius;
                if (_e301 <= _e302) {
                    local_4 = 1f;
                } else {
                    let _e304 = range;
                    let _e305 = radius;
                    local_4 = clamp((2f - (_e304 / _e305)), 0f, 1f);
                }
                let _e309 = local_4;
                let _e310 = occluded;
                occluded = (_e310 + _e309);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e312 = i;
            i = (_e312 + 1i);
        }
    }
    let _e314 = occluded;
    let _e315 = samples;
    ao = (1f - (_e314 / f32(max(_e315, 1i))));
    let _e323 = unnamed.occlusionData[0i][1u];
    let _e324 = ao;
    let _e329 = depth_2;
    param_22 = _e329;
    let _e330 = packDepth_u0028_f1_u003b((&param_22));
    return vec4<f32>(clamp((1f - (_e323 * (1f - _e324))), 0f, 1f), _e330.x, _e330.y, _e330.z);
}

fn unpackDepth_u0028_vf3_u003b(v: ptr<function, vec3<f32>>) -> f32 {
    let _e107 = (*v);
    return (dot(floor(((_e107 * 255f) + vec3(0.5f))), vec3<f32>(65536f, 256f, 1f)) / 16777215f);
}

fn blur_u0028_vi2_u003b(p_4: ptr<function, vec2<i32>>) -> f32 {
    var depth_3: f32;
    var param_23: vec2<i32>;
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
    var y: i32;
    var x: i32;
    var traced_1: vec2<i32>;
    var raw: vec4<f32>;
    var d_1: f32;
    var param_24: vec3<f32>;
    var local_5: f32;

    let _e127 = (*p_4);
    param_23 = _e127;
    let _e128 = depthAt_u0028_vi2_u003b((&param_23));
    depth_3 = _e128;
    let _e129 = depth_3;
    if (_e129 >= 0.9999998f) {
        return 1f;
    }
    let _e133 = unnamed.occlusionMatrices[1i];
    unproject = _e133;
    let _e135 = unproject[0];
    let _e138 = unproject[1];
    forward = normalize(cross(_e135.xyz, _e138.xyz));
    let _e142 = forward;
    let _e144 = unproject[2];
    let _e148 = unnamed.occlusionData[1i];
    let _e152 = unproject[2][3u];
    let _e158 = unproject[2][3u];
    slope = vec2<f32>(dot(_e142, (_e144.xyz - (_e148.xyz * _e152))), _e158);
    let _e160 = forward;
    let _e162 = unproject[3];
    let _e166 = unnamed.occlusionData[1i];
    let _e170 = unproject[3][3u];
    let _e176 = unproject[3][3u];
    start = vec2<f32>(dot(_e160, (_e162.xyz - (_e166.xyz * _e170))), _e176);
    let _e178 = start;
    let _e179 = slope;
    let _e180 = depth_3;
    along = (_e178 + (_e179 * _e180));
    let _e184 = along[0u];
    let _e186 = along[1u];
    reference = (_e184 / _e186);
    let _e188 = reference;
    tolerance = ((0.05f * abs(_e188)) + 0.02f);
    sum = 0f;
    weight = 0f;
    let _e192 = (*p_4);
    let _e193 = stride_u0028_();
    let _e197 = stride_u0028_();
    middle_1 = ((_e192 + vec2((_e193 / 2i))) / vec2(_e197));
    let _e200 = textureDimensions(rawOcclusionTexture, 0i);
    last = (vec2<i32>(_e200) - vec2(1i));
    y = -2i;
    loop {
        let _e204 = y;
        if (_e204 < 2i) {
            x = -2i;
            loop {
                let _e206 = x;
                if (_e206 < 2i) {
                    let _e208 = middle_1;
                    let _e209 = x;
                    let _e210 = y;
                    let _e213 = last;
                    traced_1 = clamp((_e208 + vec2<i32>(_e209, _e210)), vec2<i32>(0i, 0i), _e213);
                    let _e215 = traced_1;
                    let _e216 = textureLoad(rawOcclusionTexture, _e215, 0i);
                    raw = _e216;
                    let _e217 = raw;
                    param_24 = _e217.yzw;
                    let _e219 = unpackDepth_u0028_vf3_u003b((&param_24));
                    d_1 = _e219;
                    let _e220 = d_1;
                    if (_e220 >= 0.9999998f) {
                        continue;
                    }
                    let _e222 = start;
                    let _e223 = slope;
                    let _e224 = d_1;
                    along = (_e222 + (_e223 * _e224));
                    let _e228 = along[0u];
                    let _e230 = along[1u];
                    let _e232 = reference;
                    let _e235 = tolerance;
                    if (abs(((_e228 / _e230) - _e232)) > _e235) {
                        continue;
                    }
                    let _e238 = raw[0u];
                    let _e239 = sum;
                    sum = (_e239 + _e238);
                    let _e241 = weight;
                    weight = (_e241 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e243 = x;
                    x = (_e243 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e245 = y;
            y = (_e245 + 1i);
        }
    }
    let _e247 = weight;
    if (_e247 > 0f) {
        let _e249 = sum;
        let _e250 = weight;
        local_5 = (_e249 / _e250);
    } else {
        let _e252 = (*p_4);
        let _e253 = stride_u0028_();
        let _e256 = last;
        let _e258 = textureLoad(rawOcclusionTexture, min((_e252 / vec2(_e253)), _e256), 0i);
        local_5 = _e258.x;
    }
    let _e260 = local_5;
    return _e260;
}

fn main_1() {
    var p_5: vec2<i32>;
    var local_6: vec4<f32>;
    var param_25: vec2<i32>;
    var param_26: vec2<i32>;

    let _e110 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e110.xy);
    let _e116 = unnamed.occlusionData[0i][3u];
    if (_e116 > 0.5f) {
        let _e118 = p_5;
        param_25 = _e118;
        let _e119 = blur_u0028_vi2_u003b((&param_25));
        let _e120 = vec3(_e119);
        local_6 = vec4<f32>(_e120.x, _e120.y, _e120.z, 1f);
    } else {
        let _e125 = p_5;
        param_26 = _e125;
        let _e126 = trace_u0028_vi2_u003b((&param_26));
        local_6 = _e126;
    }
    let _e127 = local_6;
    pixel = _e127;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
