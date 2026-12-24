struct LocalLighting {
    localLights: array<vec4<f32>, 3>,
    localMatrices: array<mat4x4<f32>, 24>,
    cascadeMatrices: array<mat4x4<f32>, 4>,
    cameraInverse: mat4x4<f32>,
    cameraViewProjection: mat4x4<f32>,
    cascadeSplits: vec4<f32>,
    cascadeTexels: vec4<f32>,
    cascadeDepths: vec4<f32>,
    cascadeView: vec4<f32>,
    cascadeSettings: vec4<f32>,
    cloudLayer: vec4<f32>,
    cloudMotion: vec4<f32>,
    weatherData: array<vec4<f32>, 22>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
    hazeColors: array<vec4<f32>, 2>,
    rainMap: array<vec4<f32>, 3>,
}

struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 49>,
}

@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(3) @binding(1)
var<uniform> unnamed_1: Fog;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(2) @binding(6)
var marchedTexture: texture_2d<f32>;
@group(2) @binding(7)
var marchedSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e158 = (*c);
    (*c) = clamp(_e158, vec3(0f), vec3(1f));
    let _e162 = (*c);
    let _e167 = (*c);
    let _e169 = (*c);
    return select(((pow(_e162, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e167 * 12.92f), (_e169 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e159 = (*p);
    a = fract((_e159.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e163 = a;
    let _e164 = a;
    let _e169 = a;
    a = (_e169 + vec3(dot(_e163, (_e164.yzx + vec3(33.33f)))));
    let _e173 = a[0u];
    let _e175 = a[1u];
    let _e178 = a[2u];
    return fract(((_e173 + _e175) * _e178));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e164 = (*p_1);
    q = floor(_e164);
    let _e166 = (*p_1);
    f = fract(_e166);
    let _e168 = f;
    let _e169 = f;
    let _e171 = f;
    f = ((_e168 * _e169) * (vec2(3f) - (_e171 * 2f)));
    let _e176 = q;
    param = _e176;
    let _e177 = hash21_u0028_vf2_u003b((&param));
    let _e178 = q;
    param_1 = (_e178 + vec2<f32>(1f, 0f));
    let _e180 = hash21_u0028_vf2_u003b((&param_1));
    let _e182 = f[0u];
    let _e184 = q;
    param_2 = (_e184 + vec2<f32>(0f, 1f));
    let _e186 = hash21_u0028_vf2_u003b((&param_2));
    let _e187 = q;
    param_3 = (_e187 + vec2<f32>(1f, 1f));
    let _e189 = hash21_u0028_vf2_u003b((&param_3));
    let _e191 = f[0u];
    let _e194 = f[1u];
    return mix(mix(_e177, _e180, _e182), mix(_e186, _e189, _e191), _e194);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e166 = (*xz);
    let _e167 = (*motion);
    let _e169 = (*time);
    let _e173 = (*motion)[2u];
    p_2 = ((_e166 - (_e167.xy * _e169)) / vec2(_e173));
    let _e176 = p_2;
    param_4 = _e176;
    let _e177 = noise2_u0028_vf2_u003b((&param_4));
    let _e179 = p_2;
    param_5 = ((_e179 * 2.03f) + vec2(7.1f));
    let _e183 = noise2_u0028_vf2_u003b((&param_5));
    let _e186 = p_2;
    param_6 = ((_e186 * 4.11f) + vec2(2.3f));
    let _e190 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e177) + (0.3f * _e183)) + (0.2f * _e190));
    let _e194 = (*layer)[2u];
    let _e198 = (*layer)[2u];
    let _e201 = n;
    return smoothstep(((1f - _e194) - 0.12f), ((1f - _e198) + 0.12f), _e201);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_382_: bool;
    var phi_390_: bool;

    let _e169 = (*layer_1)[1u];
    let _e170 = (_e169 <= 0f);
    phi_382_ = _e170;
    if !(_e170) {
        let _e173 = (*motion_1)[3u];
        phi_382_ = (_e173 <= 0f);
    }
    let _e176 = phi_382_;
    phi_390_ = _e176;
    if !(_e176) {
        let _e179 = (*l)[1u];
        phi_390_ = (_e179 <= 0.01f);
    }
    let _e182 = phi_390_;
    if _e182 {
        return 1f;
    }
    let _e184 = (*layer_1)[0u];
    let _e186 = (*layer_1)[1u];
    let _e190 = (*p_3)[1u];
    let _e193 = (*l)[1u];
    t = (((_e184 + (0.5f * _e186)) - _e190) / _e193);
    let _e195 = t;
    if (_e195 <= 0f) {
        return 1f;
    }
    let _e197 = (*p_3);
    let _e199 = (*l);
    let _e201 = t;
    param_7 = (_e197.xz + (_e199.xz * _e201));
    let _e204 = (*time_1);
    param_8 = _e204;
    let _e205 = (*layer_1);
    param_9 = _e205;
    let _e206 = (*motion_1);
    param_10 = _e206;
    let _e207 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e209 = (*layer_1)[3u];
    let _e212 = (*layer_1)[1u];
    let _e216 = (*l)[1u];
    depth = ((((_e207 * _e209) * _e212) * 0.6f) / _e216);
    let _e218 = depth;
    let _e222 = (*motion_1)[3u];
    return mix(1f, exp(-(_e218)), _e222);
}

fn sunShadow_u0028_vf3_u003b(p_4: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var c_1: vec4<f32>;
    var q_1: vec3<f32>;
    var uv: vec2<f32>;
    var depth_1: f32;
    var i: i32;
    var c_2: vec4<f32>;
    var uv_1: vec2<f32>;
    var z: f32;
    var phi_1112_: bool;
    var phi_1119_: bool;
    var phi_1198_: bool;
    var phi_1205_: bool;

    let _e169 = unnamed.cascadeView[3u];
    count = i32(_e169);
    let _e171 = count;
    if (_e171 == 0i) {
        let _e175 = unnamed_1.fogMatrices[1i];
        let _e176 = (*p_4);
        c_1 = (_e175 * vec4<f32>(_e176.x, _e176.y, _e176.z, 1f));
        let _e182 = c_1;
        let _e185 = c_1[3u];
        q_1 = (_e182.xyz / vec3(_e185));
        let _e188 = q_1;
        uv = ((_e188.xy * 0.5f) + vec2(0.5f));
        let _e194 = uv[1u];
        uv[1u] = (1f - _e194);
        let _e197 = uv;
        let _e199 = any((_e197 < vec2<f32>(0f, 0f)));
        phi_1112_ = _e199;
        if !(_e199) {
            let _e201 = uv;
            phi_1112_ = any((_e201 > vec2<f32>(1f, 1f)));
        }
        let _e205 = phi_1112_;
        phi_1119_ = _e205;
        if !(_e205) {
            let _e208 = q_1[2u];
            phi_1119_ = (_e208 > 1f);
        }
        let _e211 = phi_1119_;
        if _e211 {
            return 1f;
        }
        let _e213 = q_1[2u];
        let _e215 = uv;
        let _e216 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e215, 0f);
        return step((_e213 - 0.0015f), _e216.x);
    }
    let _e219 = (*p_4);
    let _e222 = unnamed_1.fogData[0i];
    let _e226 = unnamed.cascadeView;
    depth_1 = dot((_e219 - _e222.xyz), _e226.xyz);
    i = 0i;
    loop {
        let _e229 = i;
        if (_e229 < 4i) {
            let _e231 = i;
            let _e232 = count;
            if (_e231 >= _e232) {
                break;
            }
            let _e234 = depth_1;
            let _e235 = i;
            let _e238 = unnamed.cascadeSplits[_e235];
            if (_e234 > _e238) {
                continue;
            }
            let _e240 = i;
            let _e243 = unnamed.cascadeMatrices[_e240];
            let _e244 = (*p_4);
            c_2 = (_e243 * vec4<f32>(_e244.x, _e244.y, _e244.z, 1f));
            let _e250 = c_2;
            uv_1 = ((_e250.xy * 0.5f) + vec2(0.5f));
            let _e256 = uv_1[1u];
            uv_1[1u] = (1f - _e256);
            let _e259 = uv_1;
            let _e261 = any((_e259 < vec2<f32>(0f, 0f)));
            phi_1198_ = _e261;
            if !(_e261) {
                let _e263 = uv_1;
                phi_1198_ = any((_e263 > vec2<f32>(1f, 1f)));
            }
            let _e267 = phi_1198_;
            phi_1205_ = _e267;
            if !(_e267) {
                let _e270 = c_2[2u];
                phi_1205_ = (_e270 > 1f);
            }
            let _e273 = phi_1205_;
            if _e273 {
                return 1f;
            }
            let _e275 = c_2[2u];
            let _e276 = i;
            let _e279 = unnamed.cascadeTexels[_e276];
            let _e281 = i;
            let _e284 = unnamed.cascadeDepths[_e281];
            z = (_e275 - ((1.5f * _e279) / _e284));
            let _e287 = z;
            let _e288 = i;
            let _e291 = uv_1[0u];
            let _e293 = count;
            let _e297 = uv_1[1u];
            let _e299 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e288) + _e291) / f32(_e293)), _e297), 0f);
            return step(_e287, _e299.x);
        } else {
            break;
        }
        continuing {
            let _e302 = i;
            i = (_e302 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e160 = (*g);
    let _e161 = (*g);
    let _e164 = (*g);
    let _e166 = (*c_3);
    d = ((1f + (_e160 * _e161)) - ((2f * _e164) * _e166));
    let _e169 = (*g);
    let _e170 = (*g);
    let _e173 = d;
    let _e175 = d;
    return ((1f - (_e169 * _e170)) / ((12.566371f * _e173) * sqrt(_e175)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e158 = (*index);
    let _e160 = (*index);
    let _e164 = textureLoad(localLightDataTexture, vec2<i32>((_e158 & 255i), (_e160 >> u32(8i))), 0i);
    return _e164;
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_1: ptr<function, i32>, kind: ptr<function, f32>, d2_: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_11: i32;
    var local: f32;

    let _e163 = (*kind);
    if (abs((_e163 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e170 = unnamed.localLights[1i][3u];
    let _e172 = (*i_1);
    let _e176 = unnamed.localLights[0i][0u];
    param_11 = (i32(_e170) + (3i * (_e172 - i32(_e176))));
    let _e181 = lightTexel_u0028_i1_u003b((&param_11));
    power = _e181.y;
    let _e183 = power;
    if (_e183 == 0f) {
        local = 1f;
    } else {
        let _e185 = (*d2_);
        let _e187 = power;
        local = pow(max(_e185, 0.0001f), _e187);
    }
    let _e189 = local;
    return _e189;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_1: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_12: i32;
    var entry: vec2<f32>;
    var local_2: vec2<f32>;
    var first: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k: i32;
    var item: i32;
    var i_2: i32;
    var param_13: i32;
    var source: vec4<f32>;
    var param_14: i32;
    var intensity: vec4<f32>;
    var param_15: i32;
    var delta: vec3<f32>;
    var d2_1: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_16: i32;
    var param_17: f32;
    var param_18: f32;
    var settings: vec4<f32>;
    var param_19: i32;
    var cone: vec4<f32>;
    var param_20: i32;
    var angle: f32;
    var param_21: f32;
    var param_22: f32;

    let _e202 = unnamed.localLights[0i][0u];
    if (_e202 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e206 = unnamed.localLights[1i];
    grid = _e206;
    let _e209 = unnamed.localLights[2i];
    slices = _e209;
    let _e210 = (*range);
    let _e212 = slices[0u];
    if (_e210 <= _e212) {
        local_1 = 0i;
    } else {
        let _e214 = (*range);
        let _e216 = slices[0u];
        let _e220 = slices[1u];
        local_1 = i32(floor((log((_e214 / _e216)) * _e220)));
    }
    let _e224 = local_1;
    slice = _e224;
    let _e225 = slice;
    let _e227 = grid[2u];
    if (_e225 >= i32(_e227)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e230 = slice;
    let _e232 = grid[1u];
    let _e236 = (*tile)[1u];
    let _e239 = grid[0u];
    let _e243 = (*tile)[0u];
    cluster = ((((_e230 * i32(_e232)) + _e236) * i32(_e239)) + _e243);
    let _e246 = grid[3u];
    let _e248 = cluster;
    param_12 = (i32(_e246) + (_e248 / 2i));
    let _e251 = lightTexel_u0028_i1_u003b((&param_12));
    ranges = _e251;
    let _e252 = cluster;
    if ((_e252 & 1i) == 0i) {
        let _e255 = ranges;
        local_2 = _e255.xy;
    } else {
        let _e257 = ranges;
        local_2 = _e257.zw;
    }
    let _e259 = local_2;
    entry = _e259;
    let _e261 = entry[0u];
    first = i32(_e261);
    let _e264 = entry[1u];
    count_1 = i32(_e264);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e266 = k;
        let _e267 = count_1;
        if (_e266 < _e267) {
            let _e269 = first;
            let _e270 = k;
            item = (_e269 + _e270);
            let _e273 = slices[2u];
            let _e275 = item;
            param_13 = (i32(_e273) + (_e275 / 4i));
            let _e278 = lightTexel_u0028_i1_u003b((&param_13));
            let _e279 = item;
            let _e280 = (_e279 & 3i);
            i_2 = i32(select(select(select(_e278[0i], _e278[1i], (1i == _e280)), _e278[2i], (2i == _e280)), _e278[3i], (3i == _e280)));
            let _e296 = i_2;
            param_14 = (4i * _e296);
            let _e298 = lightTexel_u0028_i1_u003b((&param_14));
            source = _e298;
            let _e299 = i_2;
            param_15 = ((4i * _e299) + 1i);
            let _e302 = lightTexel_u0028_i1_u003b((&param_15));
            intensity = _e302;
            let _e303 = source;
            let _e305 = (*p_5);
            delta = (_e303.xyz - _e305);
            let _e307 = delta;
            let _e308 = delta;
            d2_1 = dot(_e307, _e308);
            let _e311 = source[3u];
            let _e313 = source[3u];
            r2_ = (_e311 * _e313);
            let _e315 = d2_1;
            let _e317 = d2_1;
            let _e318 = r2_;
            if ((_e315 <= 0.00000000000000000001f) || (_e317 >= _e318)) {
                continue;
            }
            let _e321 = delta;
            let _e322 = d2_1;
            toward = (_e321 * inverseSqrt(_e322));
            let _e325 = d2_1;
            let _e326 = r2_;
            ratio = (_e325 / _e326);
            let _e328 = ratio;
            let _e329 = ratio;
            cutoff = max(0f, (1f - (_e328 * _e329)));
            let _e333 = cutoff;
            let _e334 = cutoff;
            let _e336 = d2_1;
            let _e339 = i_2;
            param_16 = _e339;
            let _e341 = intensity[3u];
            param_17 = _e341;
            let _e342 = d2_1;
            param_18 = _e342;
            let _e343 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_16), (&param_17), (&param_18));
            attenuation = (((_e333 * _e334) / max(_e336, 0.01f)) * _e343);
            let _e345 = i_2;
            param_19 = ((4i * _e345) + 3i);
            let _e348 = lightTexel_u0028_i1_u003b((&param_19));
            settings = _e348;
            let _e350 = intensity[3u];
            if (_e350 > 0.5f) {
                let _e352 = i_2;
                param_20 = ((4i * _e352) + 2i);
                let _e355 = lightTexel_u0028_i1_u003b((&param_20));
                cone = _e355;
                let _e356 = cone;
                let _e358 = toward;
                angle = dot(_e356.xyz, -(_e358));
                let _e361 = angle;
                let _e363 = cone[3u];
                if (_e361 <= _e363) {
                    continue;
                }
                let _e366 = settings[0u];
                let _e368 = cone[3u];
                if (_e366 > _e368) {
                    let _e371 = cone[3u];
                    let _e373 = settings[0u];
                    let _e374 = angle;
                    let _e376 = attenuation;
                    attenuation = (_e376 * smoothstep(_e371, _e373, _e374));
                }
            }
            let _e378 = intensity;
            let _e381 = settings[2u];
            let _e383 = attenuation;
            let _e385 = (*ray);
            let _e386 = toward;
            let _e388 = (*g_1);
            param_21 = _e388;
            param_22 = dot(_e385, _e386);
            let _e389 = phase_u0028_f1_u003b_f1_u003b((&param_21), (&param_22));
            let _e391 = sum;
            sum = (_e391 + (((_e378.xyz * _e381) * _e383) * _e389));
            continue;
        } else {
            break;
        }
        continuing {
            let _e393 = k;
            k = (_e393 + 1i);
        }
    }
    let _e395 = sum;
    return _e395;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_6: ptr<function, vec3<f32>>, t_1: ptr<function, f32>, ray_1: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: f32;
    var param_25: vec2<i32>;
    var param_26: vec3<f32>;
    var param_27: f32;
    var lit: f32;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: f32;
    var param_32: vec4<f32>;
    var param_33: vec4<f32>;

    let _e180 = unnamed_1.fogData[5i];
    let _e186 = unnamed.weatherData[1i][2u];
    let _e189 = unnamed.weatherData[3i];
    sky = ((_e180.xyz * 3.1415927f) + (_e189.xyz * _e186));
    let _e196 = unnamed_1.fogData[4i][1u];
    if (_e196 > 0f) {
        let _e201 = unnamed_1.fogData[4i][1u];
        let _e203 = (*p_6);
        param_23 = _e203;
        let _e204 = (*t_1);
        param_24 = _e204;
        let _e205 = (*tile_1);
        param_25 = _e205;
        let _e206 = (*ray_1);
        param_26 = _e206;
        param_27 = 0f;
        let _e207 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
        let _e209 = sky;
        sky = (_e209 + (_e207 * (_e201 * 4f)));
    }
    let _e212 = (*l_1)[1u];
    lit = (0.5f * max(_e212, 0f));
    let _e215 = lit;
    if (_e215 > 0f) {
        let _e217 = (*p_6);
        param_28 = _e217;
        let _e218 = sunShadow_u0028_vf3_u003b((&param_28));
        let _e219 = lit;
        lit = (_e219 * _e218);
    }
    let _e221 = (*clouds);
    let _e222 = lit;
    if (_e221 && (_e222 > 0f)) {
        let _e225 = (*p_6);
        param_29 = _e225;
        let _e226 = (*l_1);
        param_30 = _e226;
        let _e227 = (*time_2);
        param_31 = _e227;
        let _e230 = unnamed_1.fogData[6i];
        param_32 = _e230;
        let _e233 = unnamed_1.fogData[7i];
        param_33 = _e233;
        let _e234 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_29), (&param_30), (&param_31), (&param_32), (&param_33));
        let _e235 = lit;
        lit = (_e235 * _e234);
    }
    let _e239 = unnamed.weatherData[20i];
    let _e241 = sky;
    let _e242 = (*sun);
    let _e243 = lit;
    let _e247 = unnamed_1.fogData[48i];
    return (_e239.xyz * (_e241 + (_e247.xyz * (_e242 * _e243))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e163 = unnamed.rainMap[2i][1u];
    side = i32(_e163);
    let _e165 = side;
    let _e167 = (*at);
    (*at) = (_e167 & vec2((_e165 - 1i)));
    let _e170 = (*layer_2);
    let _e171 = side;
    let _e177 = (*at)[0u];
    let _e182 = (*at)[1u];
    let _e184 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e170 * (_e171 >> u32(2i)))) + (_e177 >> u32(2i))), _e182), 0i);
    let _e186 = (*at)[0u];
    let _e187 = (_e186 & 3i);
    return select(select(select(_e184[0i], _e184[1i], (1i == _e187)), _e184[2i], (2i == _e187)), _e184[3i], (3i == _e187));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_7: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_3: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first_1: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f_1: vec2<f32>;
    var above: vec4<f32>;
    var param_34: vec2<i32>;
    var param_35: i32;
    var param_36: vec2<i32>;
    var param_37: i32;
    var param_38: vec2<i32>;
    var param_39: i32;
    var param_40: vec2<i32>;
    var param_41: i32;
    var covered: vec4<f32>;
    var phi_691_: bool;

    let _e178 = (*layer_3);
    if (_e178 == 0i) {
        let _e183 = unnamed.rainMap[2i][2u];
        local_3 = _e183;
    } else {
        let _e187 = unnamed.rainMap[2i][3u];
        local_3 = _e187;
    }
    let _e188 = local_3;
    if (_e188 < 0.5f) {
        return 0f;
    }
    let _e190 = (*layer_3);
    let _e193 = unnamed.rainMap[_e190];
    window = _e193;
    let _e194 = (*p_7);
    let _e196 = window;
    let _e199 = (*p_7)[1u];
    let _e205 = unnamed.rainMap[2i][0u];
    let _e208 = (*n_1);
    at_1 = ((((_e194.xz + (_e196.zw * _e199)) / vec2(_e205)) + (_e208.xz * 1.5f)) - vec2(0.5f));
    let _e215 = (*p_7)[1u];
    let _e219 = unnamed.rainMap[2i][0u];
    let _e222 = (*n_1)[1u];
    height = (_e215 + ((1.5f * _e219) * _e222));
    let _e225 = at_1;
    first_1 = floor(_e225);
    let _e227 = first_1;
    let _e228 = window;
    inside = (_e227 - _e228.xy);
    let _e231 = inside;
    let _e233 = any((_e231 < vec2<f32>(0f, 0f)));
    phi_691_ = _e233;
    if !(_e233) {
        let _e235 = inside;
        let _e239 = unnamed.rainMap[2i][1u];
        phi_691_ = any((_e235 >= vec2((_e239 - 1f))));
    }
    let _e245 = phi_691_;
    if _e245 {
        return 0f;
    }
    let _e246 = first_1;
    texel = vec2<i32>(_e246);
    let _e248 = at_1;
    let _e249 = first_1;
    f_1 = (_e248 - _e249);
    let _e251 = texel;
    param_34 = _e251;
    let _e252 = (*layer_3);
    param_35 = _e252;
    let _e253 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e254 = texel;
    param_36 = (_e254 + vec2<i32>(1i, 0i));
    let _e256 = (*layer_3);
    param_37 = _e256;
    let _e257 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    let _e258 = texel;
    param_38 = (_e258 + vec2<i32>(0i, 1i));
    let _e260 = (*layer_3);
    param_39 = _e260;
    let _e261 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_38), (&param_39));
    let _e262 = texel;
    param_40 = (_e262 + vec2<i32>(1i, 1i));
    let _e264 = (*layer_3);
    param_41 = _e264;
    let _e265 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_40), (&param_41));
    above = vec4<f32>(_e253, _e257, _e261, _e265);
    let _e267 = above;
    let _e268 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e267 > vec4(_e268)));
    let _e273 = covered[0u];
    let _e275 = covered[1u];
    let _e277 = f_1[0u];
    let _e280 = covered[2u];
    let _e282 = covered[3u];
    let _e284 = f_1[0u];
    let _e287 = f_1[1u];
    return mix(mix(_e273, _e275, _e277), mix(_e280, _e282, _e284), _e287);
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_3: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q_2: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e171 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e171);
    let _e175 = unnamed.weatherData[2i];
    let _e180 = unnamed.weatherData[3i][3u];
    slant = (_e175.xy / vec2(max(_e180, 0.001f)));
    cover = 0f;
    i_3 = 0i;
    loop {
        let _e184 = i_3;
        if (_e184 < 8i) {
            let _e186 = i_3;
            let _e187 = count_2;
            if (_e186 >= _e187) {
                break;
            }
            let _e189 = i_3;
            let _e194 = unnamed.weatherData[(4i + (2i * _e189))];
            lo = _e194.xyz;
            let _e196 = i_3;
            let _e201 = unnamed.weatherData[(5i + (2i * _e196))];
            hi = _e201.xyz;
            let _e204 = lo[1u];
            let _e206 = (*p_8)[1u];
            h = (_e204 - _e206);
            let _e208 = h;
            if (_e208 < 0f) {
                continue;
            }
            let _e210 = (*p_8);
            let _e212 = slant;
            let _e213 = h;
            q_2 = (_e210.xz - (_e212 * _e213));
            let _e217 = q_2[0u];
            let _e219 = lo[0u];
            let _e222 = hi[0u];
            let _e224 = q_2[0u];
            let _e228 = q_2[1u];
            let _e230 = lo[2u];
            let _e233 = hi[2u];
            let _e235 = q_2[1u];
            inside_1 = min(min((_e217 - _e219), (_e222 - _e224)), min((_e228 - _e230), (_e233 - _e235)));
            let _e239 = h;
            edge = (0.08f + (0.03f * _e239));
            let _e242 = cover;
            let _e243 = edge;
            let _e245 = edge;
            let _e246 = inside_1;
            cover = max(_e242, smoothstep(-(_e243), _e245, _e246));
            continue;
        } else {
            break;
        }
        continuing {
            let _e249 = i_3;
            i_3 = (_e249 + 1i);
        }
    }
    let _e251 = cover;
    return _e251;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: i32;

    let _e163 = (*p_9);
    param_42 = _e163;
    let _e164 = shelterCover_u0028_vf3_u003b((&param_42));
    let _e165 = (*p_9);
    param_43 = _e165;
    param_44 = vec3<f32>(0f, 1f, 0f);
    let _e166 = (*layer_4);
    param_45 = _e166;
    let _e167 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
    return max(_e164, _e167);
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_2: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_3: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_1: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered_1: f32;
    var layer_5: i32;
    var radius: f32;
    var t_2: f32;
    var p_10: vec3<f32>;
    var u: f32;
    var seed: f32;
    var seen: f32;
    var around: f32;
    var width: f32;
    var x: f32;
    var column: f32;
    var y: f32;
    var param_46: vec2<f32>;
    var cell: vec2<f32>;
    var param_47: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_48: vec2<f32>;
    var along: f32;
    var param_49: vec2<f32>;
    var a_1: f32;
    var param_50: vec2<f32>;
    var param_51: vec3<f32>;
    var param_52: i32;
    var param_53: vec3<f32>;
    var param_54: f32;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: f32;
    var param_58: vec2<i32>;
    var param_59: bool;
    var param_60: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_1: vec2<f32>;
    var param_61: vec2<f32>;
    var center: vec2<f32>;
    var param_62: vec2<f32>;
    var param_63: vec2<f32>;
    var param_64: vec2<f32>;
    var r: f32;
    var a_2: f32;
    var param_65: vec3<f32>;
    var param_66: i32;
    var param_67: vec3<f32>;
    var param_68: f32;
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;
    var param_71: f32;
    var param_72: vec2<i32>;
    var param_73: bool;
    var param_74: f32;
    var phi_2199_: bool;
    var phi_2343_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e233 = unnamed.weatherData[21i][0u];
    rain = _e233;
    let _e237 = unnamed.weatherData[21i][1u];
    snow = _e237;
    let _e238 = (*ray_2);
    let _e240 = (*ray_2);
    flat2_ = dot(_e238.xz, _e240.xz);
    let _e243 = rain;
    let _e244 = snow;
    let _e247 = flat2_;
    if (((_e243 + _e244) <= 0f) || (_e247 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e250 = flat2_;
    flatLength = sqrt(_e250);
    let _e253 = (*ray_2)[2u];
    let _e255 = (*ray_2)[0u];
    angle_1 = atan2(_e253, _e255);
    let _e258 = (*ray_2)[2u];
    let _e261 = (*ray_2)[0u];
    let _e263 = flatLength;
    tangent = (vec2<f32>(-(_e258), _e261) / vec2(_e263));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e266 = layer_5;
        if (_e266 < 6i) {
            let _e268 = layer_5;
            radius = (1.5f * exp2(f32(_e268)));
            let _e272 = radius;
            let _e273 = flatLength;
            t_2 = (_e272 / _e273);
            let _e275 = t_2;
            let _e276 = (*dist);
            if (_e275 >= _e276) {
                break;
            }
            let _e278 = (*eye);
            let _e279 = (*ray_2);
            let _e280 = t_2;
            p_10 = (_e278 + (_e279 * _e280));
            let _e283 = angle_1;
            let _e284 = radius;
            u = (_e283 * _e284);
            let _e286 = layer_5;
            seed = (f32(_e286) * 13.7f);
            let _e289 = covered_1;
            let _e291 = (*clearing);
            let _e293 = t_2;
            let _e294 = (*limit);
            seen = ((1f - _e289) * pow(max(_e291, 0.000001f), min((_e293 / _e294), 1f)));
            let _e299 = rain;
            if (_e299 > 0f) {
                let _e301 = radius;
                let _e303 = radius;
                around = floor(((6.2831855f * _e301) / (0.09f + (0.02f * _e303))));
                let _e308 = radius;
                let _e310 = around;
                width = ((6.2831855f * _e308) / _e310);
                let _e312 = u;
                let _e314 = p_10[1u];
                let _e317 = unnamed.weatherData[2i];
                let _e319 = tangent;
                let _e324 = width;
                x = ((_e312 + ((_e314 * dot(_e317.xy, _e319)) / 9f)) / _e324);
                let _e326 = x;
                let _e327 = floor(_e326);
                let _e328 = around;
                column = (_e327 - (floor((_e327 / _e328)) * _e328));
                let _e334 = p_10[1u];
                let _e335 = (*time_3);
                let _e339 = column;
                let _e340 = seed;
                param_46 = vec2<f32>(_e339, (_e340 + 5.3f));
                let _e343 = hash21_u0028_vf2_u003b((&param_46));
                y = (((_e334 + (9f * _e335)) / 1.2f) + _e343);
                let _e345 = column;
                let _e346 = y;
                let _e349 = seed;
                cell = (vec2<f32>(_e345, floor(_e346)) + vec2(_e349));
                let _e352 = cell;
                param_47 = _e352;
                let _e353 = hash21_u0028_vf2_u003b((&param_47));
                let _e354 = rain;
                if (_e353 < _e354) {
                    let _e356 = radius;
                    real = (0.0015f + (0.0005f * _e356));
                    let _e359 = real;
                    let _e360 = (*pixelAngle);
                    let _e361 = t_2;
                    let _e364 = width;
                    drawn = min(max(_e359, (_e360 * _e361)), (0.2f * _e364));
                    let _e367 = x;
                    let _e370 = cell;
                    param_48 = (_e370 + vec2(3.1f));
                    let _e373 = hash21_u0028_vf2_u003b((&param_48));
                    let _e377 = width;
                    let _e379 = drawn;
                    across = ((abs(((fract(_e367) - 0.2f) - (0.6f * _e373))) * _e377) / _e379);
                    let _e381 = y;
                    let _e383 = cell;
                    param_49 = (_e383 + vec2(7.7f));
                    let _e386 = hash21_u0028_vf2_u003b((&param_49));
                    along = (((fract(_e381) - (_e386 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e391 = across;
                    let _e394 = along;
                    let _e396 = along;
                    let _e401 = real;
                    let _e402 = drawn;
                    a_1 = ((max((1f - _e391), 0f) * clamp(((5f * _e394) * (1f - _e396)), 0f, 1f)) * min((_e401 / _e402), 1f));
                    let _e406 = cell;
                    param_50 = (_e406 + vec2(11.9f));
                    let _e409 = hash21_u0028_vf2_u003b((&param_50));
                    let _e412 = radius;
                    let _e414 = (*dist);
                    let _e415 = t_2;
                    let _e419 = a_1;
                    a_1 = (_e419 * ((0.3f * (0.5f + _e409)) * smoothstep(0f, (0.1f * _e412), (_e414 - _e415))));
                    let _e421 = a_1;
                    let _e422 = (_e421 > 0f);
                    phi_2199_ = _e422;
                    if _e422 {
                        let _e423 = p_10;
                        param_51 = _e423;
                        param_52 = 0i;
                        let _e424 = airCover_u0028_vf3_u003b_i1_u003b((&param_51), (&param_52));
                        phi_2199_ = (_e424 <= 0.5f);
                    }
                    let _e427 = phi_2199_;
                    if _e427 {
                        let _e428 = a_1;
                        let _e429 = seen;
                        let _e431 = p_10;
                        param_53 = _e431;
                        let _e432 = t_2;
                        param_54 = _e432;
                        let _e433 = (*ray_2);
                        param_55 = _e433;
                        let _e434 = (*l_2);
                        param_56 = _e434;
                        let _e435 = (*time_3);
                        param_57 = _e435;
                        let _e436 = (*tile_2);
                        param_58 = _e436;
                        let _e437 = (*clouds_1);
                        param_59 = _e437;
                        param_60 = 0.6f;
                        let _e438 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_53), (&param_54), (&param_55), (&param_56), (&param_57), (&param_58), (&param_59), (&param_60));
                        let _e440 = (*glow);
                        (*glow) = (_e440 + (_e438 * (_e428 * _e429)));
                    }
                }
            }
            let _e442 = snow;
            let _e444 = layer_5;
            if ((_e442 > 0f) && (_e444 < 4i)) {
                fall = 1.4f;
                let _e447 = u;
                let _e449 = p_10[1u];
                let _e452 = unnamed.weatherData[2i];
                let _e454 = tangent;
                let _e457 = fall;
                x_1 = (_e447 + ((_e449 * dot(_e452.xy, _e454)) / _e457));
                let _e461 = p_10[1u];
                let _e462 = fall;
                let _e463 = (*time_3);
                y_1 = (_e461 + (_e462 * _e463));
                let _e466 = x_1;
                let _e467 = y_1;
                let _e472 = seed;
                cell_1 = ((floor((vec2<f32>(_e466, _e467) / vec2(0.35f))) + vec2(_e472)) + vec2(41f));
                let _e477 = cell_1;
                param_61 = _e477;
                let _e478 = hash21_u0028_vf2_u003b((&param_61));
                let _e479 = snow;
                if (_e478 < _e479) {
                    let _e481 = x_1;
                    let _e482 = y_1;
                    let _e489 = cell_1;
                    param_62 = (_e489 + vec2(1.3f));
                    let _e492 = hash21_u0028_vf2_u003b((&param_62));
                    let _e493 = cell_1;
                    param_63 = (_e493 + vec2(9.1f));
                    let _e496 = hash21_u0028_vf2_u003b((&param_63));
                    center = (((floor((vec2<f32>(_e481, _e482) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e492, _e496) * 0.6f)) * 0.35f);
                    let _e501 = (*time_3);
                    let _e503 = cell_1;
                    param_64 = (_e503 + vec2(4.4f));
                    let _e506 = hash21_u0028_vf2_u003b((&param_64));
                    let _e512 = center[0u];
                    center[0u] = (_e512 + (0.06f * sin(((_e501 * 1.7f) + (6.28f * _e506)))));
                    let _e515 = x_1;
                    let _e516 = y_1;
                    let _e518 = center;
                    let _e521 = radius;
                    r = (length((vec2<f32>(_e515, _e516) - _e518)) / (0.012f + (0.004f * _e521)));
                    let _e525 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e525)) * 0.85f);
                    let _e529 = a_2;
                    let _e530 = (_e529 > 0f);
                    phi_2343_ = _e530;
                    if _e530 {
                        let _e531 = p_10;
                        param_65 = _e531;
                        param_66 = 1i;
                        let _e532 = airCover_u0028_vf3_u003b_i1_u003b((&param_65), (&param_66));
                        phi_2343_ = (_e532 <= 0.5f);
                    }
                    let _e535 = phi_2343_;
                    if _e535 {
                        let _e536 = a_2;
                        let _e537 = covered_1;
                        let _e541 = p_10;
                        param_67 = _e541;
                        let _e542 = t_2;
                        param_68 = _e542;
                        let _e543 = (*ray_2);
                        param_69 = _e543;
                        let _e544 = (*l_2);
                        param_70 = _e544;
                        let _e545 = (*time_3);
                        param_71 = _e545;
                        let _e546 = (*tile_2);
                        param_72 = _e546;
                        let _e547 = (*clouds_1);
                        param_73 = _e547;
                        param_74 = 1f;
                        let _e548 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72), (&param_73), (&param_74));
                        let _e550 = sum_1;
                        sum_1 = (_e550 + (_e548 * ((_e536 * (1f - _e537)) * 0.9f)));
                        let _e552 = a_2;
                        let _e553 = covered_1;
                        let _e556 = covered_1;
                        covered_1 = (_e556 + (_e552 * (1f - _e553)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e558 = layer_5;
            layer_5 = (_e558 + 1i);
        }
    }
    let _e560 = sum_1;
    let _e561 = covered_1;
    return vec4<f32>(_e560.x, _e560.y, _e560.z, _e561);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e158 = (*h_1);
    let _e160 = (*h_1);
    return (smoothstep(0f, 0.25f, _e158) * smoothstep(1f, 0.55f, _e160));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_3: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e159 = (*v);
    let _e160 = (*q_3);
    let _e162 = (*q_3);
    let _e164 = (*v);
    let _e167 = (*q_3)[3u];
    let _e168 = (*v);
    return (_e159 + (cross(_e160.xyz, (cross(_e162.xyz, _e164) + (_e168 * _e167))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_1: ptr<function, i32>, p_11: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion_2: vec4<f32>;
    var box: vec4<f32>;
    var local_4: vec3<f32>;
    var r2_1: f32;
    var density: f32;
    var inside_2: vec3<f32>;
    var param_75: vec4<f32>;
    var param_76: vec3<f32>;
    var edge_1: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_77: vec2<f32>;
    var param_78: vec2<f32>;

    let _e174 = (*v_1);
    let _e180 = unnamed_1.fogData[((8i + (5i * _e174)) + 0i)];
    sphere = _e180;
    let _e181 = (*v_1);
    let _e187 = unnamed_1.fogData[((8i + (5i * _e181)) + 2i)];
    motion_2 = _e187;
    let _e188 = (*v_1);
    let _e194 = unnamed_1.fogData[((8i + (5i * _e188)) + 4i)];
    box = _e194;
    let _e195 = (*p_11);
    let _e196 = sphere;
    local_4 = (_e195 - _e196.xyz);
    let _e199 = local_4;
    let _e200 = local_4;
    let _e203 = sphere[3u];
    let _e205 = sphere[3u];
    r2_1 = (dot(_e199, _e200) / (_e203 * _e205));
    let _e208 = (*v_1);
    let _e215 = unnamed_1.fogData[((8i + (5i * _e208)) + 1i)][3u];
    density = _e215;
    let _e216 = r2_1;
    let _e218 = density;
    if ((_e216 >= 1f) || (_e218 <= 0f)) {
        return 0f;
    }
    let _e222 = box[0u];
    if (_e222 > 0f) {
        let _e224 = box;
        let _e226 = (*v_1);
        let _e232 = unnamed_1.fogData[((8i + (5i * _e226)) + 3i)];
        param_75 = _e232;
        let _e233 = local_4;
        param_76 = _e233;
        let _e234 = turn_u0028_vf4_u003b_vf3_u003b((&param_75), (&param_76));
        inside_2 = (_e224.xyz - abs(_e234));
        let _e237 = inside_2;
        if any((_e237 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e240 = box;
        let _e243 = box[3u];
        let _e248 = inside_2;
        edge_1 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e240.xyz, vec3(_e243)), vec3(0.000001f)), _e248);
        let _e251 = edge_1[0u];
        let _e253 = edge_1[1u];
        let _e256 = edge_1[2u];
        let _e258 = density;
        density = (_e258 * ((_e251 * _e253) * _e256));
    } else {
        let _e260 = r2_1;
        let _e262 = r2_1;
        let _e265 = density;
        density = (_e265 * ((1f - _e260) * (1f - _e262)));
    }
    let _e268 = motion_2[3u];
    if (_e268 > 0f) {
        let _e270 = local_4;
        let _e271 = motion_2;
        let _e273 = (*time_4);
        let _e277 = sphere[3u];
        w = ((_e270 - (_e271.xyz * _e273)) * (3f / _e277));
        let _e280 = w;
        param_77 = (_e280.xz + vec2(1.7f));
        let _e284 = noise2_u0028_vf2_u003b((&param_77));
        let _e285 = w;
        param_78 = ((_e285.xy * 1.3f) + vec2(4.1f));
        let _e290 = noise2_u0028_vf2_u003b((&param_78));
        billow = (0.5f * (_e284 + _e290));
        let _e293 = billow;
        let _e297 = motion_2[3u];
        let _e299 = density;
        density = (_e299 * mix(1f, (0.3f + (1.4f * _e293)), _e297));
    }
    let _e301 = density;
    return _e301;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, eye_1: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size: vec3<f32>;
    var from_: vec3<f32>;
    var param_79: vec4<f32>;
    var param_80: vec3<f32>;
    var along_1: vec3<f32>;
    var param_81: vec4<f32>;
    var param_82: vec3<f32>;
    var a_3: vec3<f32>;
    var b: vec3<f32>;
    var near: vec3<f32>;
    var far: vec3<f32>;

    let _e172 = (*v_2);
    let _e178 = unnamed_1.fogData[((8i + (5i * _e172)) + 4i)];
    size = _e178.xyz;
    let _e180 = (*v_2);
    let _e184 = (*eye_1);
    let _e185 = (*v_2);
    let _e191 = unnamed_1.fogData[((8i + (5i * _e185)) + 0i)];
    let _e196 = unnamed_1.fogData[((8i + (5i * _e180)) + 3i)];
    param_79 = _e196;
    param_80 = (_e184 - _e191.xyz);
    let _e197 = turn_u0028_vf4_u003b_vf3_u003b((&param_79), (&param_80));
    from_ = _e197;
    let _e198 = (*v_2);
    let _e204 = unnamed_1.fogData[((8i + (5i * _e198)) + 3i)];
    param_81 = _e204;
    let _e205 = (*ray_3);
    param_82 = _e205;
    let _e206 = turn_u0028_vf4_u003b_vf3_u003b((&param_81), (&param_82));
    along_1 = _e206;
    let _e207 = along_1;
    let _e208 = along_1;
    along_1 = select(_e207, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e208) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e212 = size;
    let _e214 = from_;
    let _e216 = along_1;
    a_3 = ((-(_e212) - _e214) / _e216);
    let _e218 = size;
    let _e219 = from_;
    let _e221 = along_1;
    b = ((_e218 - _e219) / _e221);
    let _e223 = a_3;
    let _e224 = b;
    near = min(_e223, _e224);
    let _e226 = a_3;
    let _e227 = b;
    far = max(_e226, _e227);
    let _e230 = near[0u];
    let _e232 = near[1u];
    let _e235 = near[2u];
    let _e239 = far[0u];
    let _e241 = far[1u];
    let _e244 = far[2u];
    let _e245 = (*limit_1);
    return vec2<f32>(max(max(_e230, _e232), max(_e235, 0f)), min(min(_e239, _e241), min(_e244, _e245)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_2: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span: vec2<f32>;
    var v_3: i32;
    var part: vec2<f32>;
    var param_83: i32;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: f32;

    let _e168 = (*limit_2);
    span = vec2<f32>(_e168, 0f);
    v_3 = 0i;
    loop {
        let _e170 = v_3;
        if (_e170 < 8i) {
            let _e172 = v_3;
            let _e173 = (*volumes);
            if (_e172 >= _e173) {
                break;
            }
            let _e175 = v_3;
            let _e182 = unnamed_1.fogData[((8i + (5i * _e175)) + 4i)][0u];
            if (_e182 <= 0f) {
                continue;
            }
            let _e184 = v_3;
            param_83 = _e184;
            let _e185 = (*eye_2);
            param_84 = _e185;
            let _e186 = (*ray_4);
            param_85 = _e186;
            let _e187 = (*limit_2);
            param_86 = _e187;
            let _e188 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_83), (&param_84), (&param_85), (&param_86));
            part = _e188;
            let _e190 = part[1u];
            let _e192 = part[0u];
            if (_e190 > _e192) {
                let _e195 = span[0u];
                let _e197 = part[0u];
                let _e200 = span[1u];
                let _e202 = part[1u];
                span = vec2<f32>(min(_e195, _e197), max(_e200, _e202));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e205 = v_3;
            v_3 = (_e205 + 1i);
        }
    }
    let _e207 = span;
    return _e207;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_3: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_1: f32;
    var from_1: f32;
    var rise: f32;
    var to: f32;
    var a_4: f32;
    var local_5: f32;
    var b_1: f32;
    var local_6: f32;

    let _e171 = unnamed_1.fogData[3i][1u];
    k_1 = _e171;
    let _e173 = (*eye_3)[1u];
    let _e177 = unnamed_1.fogData[3i][0u];
    from_1 = (_e173 - _e177);
    let _e180 = (*ray_5)[1u];
    let _e181 = (*t_3);
    rise = (_e180 * _e181);
    let _e183 = from_1;
    let _e184 = rise;
    to = (_e183 + _e184);
    let _e186 = rise;
    let _e188 = k_1;
    if ((abs(_e186) * _e188) < 0.01f) {
        let _e194 = unnamed_1.fogData[2i][3u];
        let _e195 = k_1;
        let _e197 = from_1;
        let _e198 = rise;
        let _e205 = (*t_3);
        return ((_e194 * exp((-(_e195) * max((_e197 + (0.5f * _e198)), 0f)))) * _e205);
    }
    let _e207 = from_1;
    if (_e207 > 0f) {
        let _e209 = k_1;
        let _e211 = from_1;
        let _e215 = k_1;
        local_5 = ((1f - exp((-(_e209) * _e211))) / _e215);
    } else {
        let _e217 = from_1;
        local_5 = _e217;
    }
    let _e218 = local_5;
    a_4 = _e218;
    let _e219 = to;
    if (_e219 > 0f) {
        let _e221 = k_1;
        let _e223 = to;
        let _e227 = k_1;
        local_6 = ((1f - exp((-(_e221) * _e223))) / _e227);
    } else {
        let _e229 = to;
        local_6 = _e229;
    }
    let _e230 = local_6;
    b_1 = _e230;
    let _e234 = unnamed_1.fogData[2i][3u];
    let _e235 = b_1;
    let _e236 = a_4;
    let _e240 = (*ray_5)[1u];
    return ((_e234 * (_e235 - _e236)) / _e240);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_1: ptr<function, vec2<f32>>, from_2: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_2: f32;
    var start: f32;
    var c2_: f32;
    var a_5: f32;
    var b_2: f32;
    var c_4: f32;
    var root: f32;
    var first_2: f32;
    var second: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_7: vec2<f32>;
    var local_8: vec2<f32>;

    let _e175 = (*axis);
    let _e176 = (*ray_6);
    along_2 = dot(_e175, _e176);
    let _e178 = (*axis);
    let _e179 = (*from_2);
    start = dot(_e178, _e179);
    let _e181 = (*cosine);
    let _e182 = (*cosine);
    c2_ = (_e181 * _e182);
    let _e184 = along_2;
    let _e185 = along_2;
    let _e187 = c2_;
    a_5 = ((_e184 * _e185) - _e187);
    let _e189 = along_2;
    let _e190 = start;
    let _e192 = c2_;
    let _e193 = (*ray_6);
    let _e194 = (*from_2);
    b_2 = ((_e189 * _e190) - (_e192 * dot(_e193, _e194)));
    let _e198 = start;
    let _e199 = start;
    let _e201 = c2_;
    let _e202 = (*from_2);
    let _e203 = (*from_2);
    c_4 = ((_e198 * _e199) - (_e201 * dot(_e202, _e203)));
    let _e207 = a_5;
    if (abs(_e207) < 0.00001f) {
        let _e210 = a_5;
        a_5 = select(0.00001f, -0.00001f, (_e210 < 0f));
    }
    let _e213 = b_2;
    let _e214 = b_2;
    let _e216 = a_5;
    let _e217 = c_4;
    root = ((_e213 * _e214) - (_e216 * _e217));
    let _e220 = root;
    if (_e220 <= 0f) {
        let _e222 = a_5;
        let _e224 = (*span_1);
        return select(_e224, vec2<f32>(1f, 0f), vec2((_e222 < 0f)));
    }
    let _e227 = root;
    root = sqrt(_e227);
    let _e229 = b_2;
    let _e231 = root;
    let _e233 = a_5;
    first_2 = ((-(_e229) - _e231) / _e233);
    let _e235 = b_2;
    let _e237 = root;
    let _e239 = a_5;
    second = ((-(_e235) + _e237) / _e239);
    let _e241 = first_2;
    let _e242 = second;
    lo_1 = min(_e241, _e242);
    let _e244 = first_2;
    let _e245 = second;
    hi_1 = max(_e244, _e245);
    let _e247 = a_5;
    if (_e247 < 0f) {
        let _e249 = start;
        let _e250 = along_2;
        let _e252 = lo_1;
        let _e253 = hi_1;
        if ((_e249 + ((_e250 * 0.5f) * (_e252 + _e253))) > 0f) {
            let _e259 = (*span_1)[0u];
            let _e260 = lo_1;
            let _e263 = (*span_1)[1u];
            let _e264 = hi_1;
            local_7 = vec2<f32>(max(_e259, _e260), min(_e263, _e264));
        } else {
            local_7 = vec2<f32>(1f, 0f);
        }
        let _e267 = local_7;
        return _e267;
    }
    let _e268 = along_2;
    if (_e268 > 0f) {
        let _e271 = (*span_1)[0u];
        let _e272 = hi_1;
        let _e275 = (*span_1)[1u];
        local_8 = vec2<f32>(max(_e271, _e272), _e275);
    } else {
        let _e278 = (*span_1)[0u];
        let _e280 = (*span_1)[1u];
        let _e281 = lo_1;
        local_8 = vec2<f32>(_e278, min(_e280, _e281));
    }
    let _e284 = local_8;
    return _e284;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_4: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_1: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_2: f32;
    var k_2: f32;
    var low: f32;
    var below: f32;
    var local_9: f32;
    var sum_2: vec3<f32>;
    var few: bool;
    var slice_1: i32;
    var local_10: i32;
    var first_3: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_87: i32;
    var entry_1: vec2<f32>;
    var local_11: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_4: i32;
    var local_12: i32;
    var param_88: i32;
    var source_1: vec4<f32>;
    var param_89: i32;
    var from_3: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach: f32;
    var span_2: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_13: i32;
    var settings_1: vec4<f32>;
    var param_90: i32;
    var intensity_1: vec4<f32>;
    var param_91: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var own: f32;
    var local_14: f32;
    var param_92: i32;
    var param_93: i32;
    var param_94: vec2<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: f32;
    var h_2: f32;
    var a_6: f32;
    var b_3: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var n_2: i32;
    var side_1: f32;
    var local_15: f32;
    var local_16: f32;
    var local_17: f32;
    var local_18: f32;
    var x_2: f32;
    var t_4: f32;
    var d2_2: f32;
    var ratio_1: f32;
    var cosine_1: f32;
    var p_12: vec3<f32>;
    var light: f32;
    var angle_2: f32;
    var local_19: f32;
    var high: f32;
    var thin: f32;
    var fog: f32;
    var depth_2: f32;
    var local_20: f32;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: f32;
    var local_21: f32;
    var open: bool;
    var local_22: f32;
    var param_102: vec3<f32>;
    var param_103: i32;
    var local_23: f32;
    var param_104: vec3<f32>;
    var param_105: i32;
    var eighth: f32;
    var part_1: i32;
    var before: f32;
    var local_24: f32;
    var local_25: f32;
    var after: f32;
    var local_26: f32;
    var thicker: f32;
    var indexable: array<f32, 5>;
    var param_106: f32;
    var param_107: f32;
    var phi_2718_: bool;
    var phi_3239_: bool;

    let _e265 = unnamed.localLights[1i];
    grid_1 = _e265;
    let _e268 = unnamed.localLights[2i];
    slices_1 = _e268;
    let _e272 = unnamed_1.fogData[3i][2u];
    g_2 = _e272;
    let _e276 = unnamed_1.fogData[3i][1u];
    k_2 = _e276;
    let _e278 = (*eye_4)[1u];
    let _e282 = unnamed_1.fogData[3i][0u];
    low = (_e278 - _e282);
    let _e284 = low;
    if (_e284 > 0f) {
        let _e286 = k_2;
        let _e288 = low;
        let _e292 = k_2;
        local_9 = ((1f - exp((-(_e286) * _e288))) / _e292);
    } else {
        let _e294 = low;
        local_9 = _e294;
    }
    let _e295 = local_9;
    below = _e295;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e299 = unnamed.localLights[0i][0u];
    few = (_e299 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e301 = slice_1;
        let _e302 = few;
        if _e302 {
            local_10 = 1i;
        } else {
            let _e304 = grid_1[2u];
            local_10 = i32(_e304);
        }
        let _e306 = local_10;
        if (_e301 < _e306) {
            first_3 = 0i;
            let _e311 = unnamed.localLights[0i][0u];
            count_3 = i32(_e311);
            let _e313 = few;
            if !(_e313) {
                let _e315 = slice_1;
                let _e316 = (_e315 > 0i);
                phi_2718_ = _e316;
                if _e316 {
                    let _e318 = slices_1[0u];
                    let _e319 = slice_1;
                    let _e322 = slices_1[1u];
                    let _e326 = (*limit_3);
                    phi_2718_ = ((_e318 * exp((f32(_e319) / _e322))) > _e326);
                }
                let _e329 = phi_2718_;
                if _e329 {
                    break;
                }
                let _e330 = slice_1;
                let _e332 = grid_1[1u];
                let _e336 = (*tile_3)[1u];
                let _e339 = grid_1[0u];
                let _e343 = (*tile_3)[0u];
                cluster_1 = ((((_e330 * i32(_e332)) + _e336) * i32(_e339)) + _e343);
                let _e346 = grid_1[3u];
                let _e348 = cluster_1;
                param_87 = (i32(_e346) + (_e348 / 2i));
                let _e351 = lightTexel_u0028_i1_u003b((&param_87));
                ranges_1 = _e351;
                let _e352 = cluster_1;
                if ((_e352 & 1i) == 0i) {
                    let _e355 = ranges_1;
                    local_11 = _e355.xy;
                } else {
                    let _e357 = ranges_1;
                    local_11 = _e357.zw;
                }
                let _e359 = local_11;
                entry_1 = _e359;
                let _e361 = entry_1[0u];
                first_3 = i32(_e361);
                let _e364 = entry_1[1u];
                count_3 = i32(_e364);
            }
            m = 0i;
            loop {
                let _e366 = m;
                let _e367 = count_3;
                if (_e366 < _e367) {
                    let _e369 = first_3;
                    let _e370 = m;
                    item_1 = (_e369 + _e370);
                    let _e372 = few;
                    if _e372 {
                        let _e373 = item_1;
                        local_12 = _e373;
                    } else {
                        let _e375 = slices_1[2u];
                        let _e377 = item_1;
                        param_88 = (i32(_e375) + (_e377 / 4i));
                        let _e380 = lightTexel_u0028_i1_u003b((&param_88));
                        let _e381 = item_1;
                        let _e382 = (_e381 & 3i);
                        local_12 = i32(select(select(select(_e380[0i], _e380[1i], (1i == _e382)), _e380[2i], (2i == _e382)), _e380[3i], (3i == _e382)));
                    }
                    let _e398 = local_12;
                    i_4 = _e398;
                    let _e399 = i_4;
                    param_89 = (4i * _e399);
                    let _e401 = lightTexel_u0028_i1_u003b((&param_89));
                    source_1 = _e401;
                    let _e402 = (*eye_4);
                    let _e403 = source_1;
                    from_3 = (_e402 - _e403.xyz);
                    let _e406 = from_3;
                    let _e407 = (*ray_7);
                    middle = -(dot(_e406, _e407));
                    let _e411 = source_1[3u];
                    let _e413 = source_1[3u];
                    r2_2 = (_e411 * _e413);
                    let _e415 = from_3;
                    let _e416 = from_3;
                    let _e418 = middle;
                    let _e419 = middle;
                    near2_ = max((dot(_e415, _e416) - (_e418 * _e419)), 0f);
                    let _e423 = near2_;
                    let _e424 = r2_2;
                    if (_e423 >= _e424) {
                        continue;
                    }
                    let _e426 = r2_2;
                    let _e427 = near2_;
                    reach = sqrt((_e426 - _e427));
                    let _e430 = middle;
                    let _e431 = reach;
                    let _e434 = middle;
                    let _e435 = reach;
                    let _e437 = (*limit_3);
                    span_2 = vec2<f32>(max((_e430 - _e431), 0f), min((_e434 + _e435), _e437));
                    let _e441 = span_2[1u];
                    let _e443 = span_2[0u];
                    if (_e441 <= _e443) {
                        continue;
                    }
                    let _e445 = few;
                    if !(_e445) {
                        let _e448 = span_2[0u];
                        let _e450 = span_2[1u];
                        enter = mix(_e448, _e450, 0.001f);
                        let _e452 = enter;
                        let _e454 = slices_1[0u];
                        if (_e452 <= _e454) {
                            local_13 = 0i;
                        } else {
                            let _e456 = enter;
                            let _e458 = slices_1[0u];
                            let _e462 = slices_1[1u];
                            local_13 = i32(floor((log((_e456 / _e458)) * _e462)));
                        }
                        let _e466 = local_13;
                        home = _e466;
                        let _e467 = home;
                        let _e468 = slice_1;
                        if (_e467 != _e468) {
                            continue;
                        }
                    }
                    let _e470 = i_4;
                    param_90 = ((4i * _e470) + 3i);
                    let _e473 = lightTexel_u0028_i1_u003b((&param_90));
                    settings_1 = _e473;
                    let _e474 = i_4;
                    param_91 = ((4i * _e474) + 1i);
                    let _e477 = lightTexel_u0028_i1_u003b((&param_91));
                    intensity_1 = _e477;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e479 = settings_1[2u];
                    if (_e479 <= 0f) {
                        continue;
                    }
                    let _e482 = intensity_1[3u];
                    spot = (_e482 > 0.5f);
                    let _e485 = intensity_1[3u];
                    if (abs((_e485 - 0.5f)) > 1f) {
                        let _e490 = grid_1[3u];
                        let _e492 = i_4;
                        let _e496 = unnamed.localLights[0i][0u];
                        param_92 = (i32(_e490) + (3i * (_e492 - i32(_e496))));
                        let _e501 = lightTexel_u0028_i1_u003b((&param_92));
                        local_14 = _e501.y;
                    } else {
                        local_14 = 0f;
                    }
                    let _e503 = local_14;
                    own = _e503;
                    let _e504 = spot;
                    if _e504 {
                        let _e505 = i_4;
                        param_93 = ((4i * _e505) + 2i);
                        let _e508 = lightTexel_u0028_i1_u003b((&param_93));
                        cone_1 = _e508;
                        let _e510 = cone_1[3u];
                        if (_e510 > 0f) {
                            let _e512 = span_2;
                            param_94 = _e512;
                            let _e513 = from_3;
                            param_95 = _e513;
                            let _e514 = (*ray_7);
                            param_96 = _e514;
                            let _e515 = cone_1;
                            param_97 = _e515.xyz;
                            let _e518 = cone_1[3u];
                            param_98 = _e518;
                            let _e519 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_94), (&param_95), (&param_96), (&param_97), (&param_98));
                            span_2 = _e519;
                        }
                        let _e521 = span_2[1u];
                        let _e523 = span_2[0u];
                        if (_e521 <= _e523) {
                            continue;
                        }
                    }
                    let _e525 = near2_;
                    h_2 = max(sqrt(_e525), 0.1f);
                    let _e529 = span_2[0u];
                    let _e530 = middle;
                    let _e532 = h_2;
                    a_6 = atan(((_e529 - _e530) / _e532));
                    let _e536 = span_2[1u];
                    let _e537 = middle;
                    let _e539 = h_2;
                    b_3 = atan(((_e536 - _e537) / _e539));
                    let _e542 = a_6;
                    let _e543 = b_3;
                    center_1 = tan((0.5f * (_e542 + _e543)));
                    let _e547 = b_3;
                    let _e548 = a_6;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e547 - _e548))));
                    total = 0f;
                    n_2 = 0i;
                    loop {
                        let _e553 = n_2;
                        if (_e553 < 5i) {
                            let _e555 = n_2;
                            if (_e555 == 2i) {
                                local_15 = 0f;
                            } else {
                                let _e557 = n_2;
                                if (_e557 == 0i) {
                                    let _e560 = sides[1u];
                                    local_16 = -(_e560);
                                } else {
                                    let _e562 = n_2;
                                    if (_e562 == 1i) {
                                        let _e565 = sides[0u];
                                        local_17 = -(_e565);
                                    } else {
                                        let _e567 = n_2;
                                        if (_e567 == 3i) {
                                            let _e570 = sides[0u];
                                            local_18 = _e570;
                                        } else {
                                            let _e572 = sides[1u];
                                            local_18 = _e572;
                                        }
                                        let _e573 = local_18;
                                        local_17 = _e573;
                                    }
                                    let _e574 = local_17;
                                    local_16 = _e574;
                                }
                                let _e575 = local_16;
                                local_15 = _e575;
                            }
                            let _e576 = local_15;
                            side_1 = _e576;
                            let _e577 = h_2;
                            let _e578 = center_1;
                            let _e579 = side_1;
                            let _e582 = center_1;
                            let _e583 = side_1;
                            x_2 = ((_e577 * (_e578 + _e579)) / (1f - (_e582 * _e583)));
                            let _e587 = middle;
                            let _e588 = x_2;
                            t_4 = (_e587 + _e588);
                            let _e590 = near2_;
                            let _e591 = x_2;
                            let _e592 = x_2;
                            d2_2 = max((_e590 + (_e591 * _e592)), 0.00000001f);
                            let _e596 = d2_2;
                            let _e597 = r2_2;
                            ratio_1 = min((_e596 / _e597), 1f);
                            let _e600 = x_2;
                            let _e602 = d2_2;
                            cosine_1 = (-(_e600) * inverseSqrt(_e602));
                            let _e605 = (*eye_4);
                            let _e606 = (*ray_7);
                            let _e607 = t_4;
                            p_12 = (_e605 + (_e606 * _e607));
                            let _e610 = ratio_1;
                            let _e611 = ratio_1;
                            let _e614 = ratio_1;
                            let _e615 = ratio_1;
                            let _e619 = h_2;
                            let _e620 = h_2;
                            let _e622 = x_2;
                            let _e623 = x_2;
                            let _e627 = h_2;
                            let _e628 = d2_2;
                            light = ((((1f - (_e610 * _e611)) * (1f - (_e614 * _e615))) * ((_e619 * _e620) + (_e622 * _e623))) / (_e627 * max(_e628, 0.01f)));
                            let _e632 = own;
                            if (_e632 != 0f) {
                                let _e634 = d2_2;
                                let _e636 = own;
                                let _e638 = light;
                                light = (_e638 * pow(max(_e634, 0.0001f), _e636));
                            }
                            let _e640 = spot;
                            if _e640 {
                                let _e641 = cone_1;
                                let _e643 = p_12;
                                let _e644 = source_1;
                                let _e648 = d2_2;
                                angle_2 = (dot(_e641.xyz, (_e643 - _e644.xyz)) * inverseSqrt(_e648));
                                let _e652 = settings_1[0u];
                                let _e654 = cone_1[3u];
                                if (_e652 > _e654) {
                                    let _e657 = cone_1[3u];
                                    let _e659 = settings_1[0u];
                                    let _e660 = angle_2;
                                    local_19 = smoothstep(_e657, _e659, _e660);
                                } else {
                                    let _e663 = cone_1[3u];
                                    let _e664 = angle_2;
                                    local_19 = step(_e663, _e664);
                                }
                                let _e666 = local_19;
                                let _e667 = light;
                                light = (_e667 * _e666);
                            }
                            let _e670 = p_12[1u];
                            let _e674 = unnamed_1.fogData[3i][0u];
                            high = (_e670 - _e674);
                            let _e676 = k_2;
                            let _e678 = high;
                            thin = exp((-(_e676) * max(_e678, 0f)));
                            let _e685 = unnamed_1.fogData[2i][3u];
                            let _e686 = thin;
                            fog = (_e685 * _e686);
                            let _e688 = high;
                            let _e689 = low;
                            let _e692 = k_2;
                            if ((abs((_e688 - _e689)) * _e692) < 0.01f) {
                                let _e695 = (*eye_4);
                                param_99 = _e695;
                                let _e696 = (*ray_7);
                                param_100 = _e696;
                                let _e697 = t_4;
                                param_101 = _e697;
                                let _e698 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_99), (&param_100), (&param_101));
                                local_20 = _e698;
                            } else {
                                let _e702 = unnamed_1.fogData[2i][3u];
                                let _e703 = high;
                                if (_e703 > 0f) {
                                    let _e705 = thin;
                                    let _e707 = k_2;
                                    local_21 = ((1f - _e705) / _e707);
                                } else {
                                    let _e709 = high;
                                    local_21 = _e709;
                                }
                                let _e710 = local_21;
                                let _e711 = below;
                                let _e715 = (*ray_7)[1u];
                                local_20 = ((_e702 * (_e710 - _e711)) / _e715);
                            }
                            let _e717 = local_20;
                            depth_2 = _e717;
                            let _e718 = t_4;
                            let _e720 = (*cover_1)[0u];
                            let _e721 = (_e718 < _e720);
                            phi_3239_ = _e721;
                            if !(_e721) {
                                let _e723 = t_4;
                                let _e725 = (*cover_1)[1u];
                                phi_3239_ = (_e723 > _e725);
                            }
                            let _e728 = phi_3239_;
                            open = _e728;
                            let _e729 = (*rainHaze);
                            if (_e729 > 0f) {
                                let _e731 = open;
                                if _e731 {
                                    let _e732 = (*rainHaze);
                                    local_22 = _e732;
                                } else {
                                    let _e733 = (*rainHaze);
                                    let _e734 = p_12;
                                    param_102 = _e734;
                                    param_103 = 0i;
                                    let _e735 = airCover_u0028_vf3_u003b_i1_u003b((&param_102), (&param_103));
                                    local_22 = (_e733 * (1f - _e735));
                                }
                                let _e738 = local_22;
                                let _e739 = fog;
                                fog = (_e739 + _e738);
                            }
                            let _e741 = (*snowHaze);
                            if (_e741 > 0f) {
                                let _e743 = open;
                                if _e743 {
                                    let _e744 = (*snowHaze);
                                    local_23 = _e744;
                                } else {
                                    let _e745 = (*snowHaze);
                                    let _e746 = p_12;
                                    param_104 = _e746;
                                    param_105 = 1i;
                                    let _e747 = airCover_u0028_vf3_u003b_i1_u003b((&param_104), (&param_105));
                                    local_23 = (_e745 * (1f - _e747));
                                }
                                let _e750 = local_23;
                                let _e751 = fog;
                                fog = (_e751 + _e750);
                            }
                            let _e753 = t_4;
                            let _e755 = (*limit_3);
                            eighth = clamp(((8f * _e753) / _e755), 0f, 7.999f);
                            let _e758 = eighth;
                            part_1 = i32(_e758);
                            let _e760 = part_1;
                            if (_e760 == 0i) {
                                local_24 = 0f;
                            } else {
                                let _e762 = part_1;
                                if (_e762 <= 4i) {
                                    let _e764 = part_1;
                                    let _e767 = (*early)[(_e764 - 1i)];
                                    local_25 = _e767;
                                } else {
                                    let _e768 = part_1;
                                    let _e771 = (*late)[(_e768 - 5i)];
                                    local_25 = _e771;
                                }
                                let _e772 = local_25;
                                local_24 = _e772;
                            }
                            let _e773 = local_24;
                            before = _e773;
                            let _e774 = part_1;
                            if (_e774 < 4i) {
                                let _e776 = part_1;
                                let _e778 = (*early)[_e776];
                                local_26 = _e778;
                            } else {
                                let _e779 = part_1;
                                let _e782 = (*late)[(_e779 - 4i)];
                                local_26 = _e782;
                            }
                            let _e783 = local_26;
                            after = _e783;
                            let _e784 = before;
                            let _e785 = after;
                            let _e786 = eighth;
                            thicker = mix(_e784, _e785, fract(_e786));
                            let _e789 = n_2;
                            indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                            let _e791 = indexable[_e789];
                            let _e792 = light;
                            let _e794 = fog;
                            let _e796 = depth_2;
                            let _e798 = thicker;
                            let _e802 = g_2;
                            param_106 = _e802;
                            let _e803 = cosine_1;
                            param_107 = _e803;
                            let _e804 = phase_u0028_f1_u003b_f1_u003b((&param_106), (&param_107));
                            let _e806 = total;
                            total = (_e806 + ((((_e791 * _e792) * _e794) * exp((-(_e796) - _e798))) * _e804));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e808 = n_2;
                            n_2 = (_e808 + 1i);
                        }
                    }
                    let _e810 = intensity_1;
                    let _e813 = settings_1[2u];
                    let _e815 = total;
                    let _e818 = b_3;
                    let _e819 = a_6;
                    let _e822 = sum_2;
                    sum_2 = (_e822 + ((((_e810.xyz * _e813) * _e815) * 0.5f) * (_e818 - _e819)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e824 = m;
                    m = (_e824 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e826 = slice_1;
            slice_1 = (_e826 + 1i);
        }
    }
    let _e831 = unnamed_1.fogData[4i][1u];
    let _e834 = unnamed_1.fogData[2i];
    let _e837 = sum_2;
    return ((_e834.xyz * _e831) * _e837);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_4: i32;
    var slant_1: vec2<f32>;
    var span_3: vec2<f32>;
    var i_5: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_3: f32;
    var edge_2: f32;
    var wider: f32;
    var q_4: vec2<f32>;
    var turn: vec2<f32>;
    var at_2: vec4<f32>;
    var by: vec4<f32>;
    var part_2: vec2<f32>;
    var local_27: vec2<f32>;
    var k_3: i32;
    var local_28: vec2<f32>;

    let _e180 = unnamed.rainMap[2i][2u];
    let _e184 = unnamed.rainMap[2i][3u];
    if ((_e180 + _e184) > 0.5f) {
        let _e187 = (*limit_4);
        return vec2<f32>(0f, _e187);
    }
    let _e192 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e192);
    let _e196 = unnamed.weatherData[2i];
    let _e201 = unnamed.weatherData[3i][3u];
    slant_1 = (_e196.xy / vec2(max(_e201, 0.001f)));
    let _e205 = (*limit_4);
    span_3 = vec2<f32>(_e205, 0f);
    i_5 = 0i;
    loop {
        let _e207 = i_5;
        if (_e207 < 8i) {
            let _e209 = i_5;
            let _e210 = count_4;
            if (_e209 >= _e210) {
                break;
            }
            let _e212 = i_5;
            let _e217 = unnamed.weatherData[(4i + (2i * _e212))];
            lo_2 = _e217.xyz;
            let _e219 = i_5;
            let _e224 = unnamed.weatherData[(5i + (2i * _e219))];
            hi_2 = _e224.xyz;
            let _e227 = lo_2[1u];
            let _e229 = (*eye_5)[1u];
            h_3 = (_e227 - _e229);
            let _e231 = h_3;
            edge_2 = (0.081f + (0.03f * _e231));
            let _e235 = (*ray_8)[1u];
            wider = (-0.03f * _e235);
            let _e237 = (*eye_5);
            let _e239 = slant_1;
            let _e240 = h_3;
            q_4 = (_e237.xz - (_e239 * _e240));
            let _e243 = (*ray_8);
            let _e245 = slant_1;
            let _e247 = (*ray_8)[1u];
            turn = (_e243.xz + (_e245 * _e247));
            let _e250 = q_4;
            let _e251 = lo_2;
            let _e253 = (_e250 - _e251.xz);
            let _e254 = hi_2;
            let _e256 = q_4;
            let _e257 = (_e254.xz - _e256);
            let _e263 = edge_2;
            at_2 = (vec4<f32>(_e253.x, _e253.y, _e257.x, _e257.y) + vec4(_e263));
            let _e266 = turn;
            let _e267 = turn;
            let _e268 = -(_e267);
            let _e274 = wider;
            by = (vec4<f32>(_e266.x, _e266.y, _e268.x, _e268.y) + vec4(_e274));
            let _e277 = (*limit_4);
            part_2 = vec2<f32>(0f, _e277);
            let _e280 = (*ray_8)[1u];
            if (abs(_e280) > 0.000001f) {
                let _e284 = (*ray_8)[1u];
                if (_e284 > 0f) {
                    let _e286 = (*limit_4);
                    let _e287 = h_3;
                    let _e289 = (*ray_8)[1u];
                    local_27 = vec2<f32>(0f, min(_e286, (_e287 / _e289)));
                } else {
                    let _e293 = h_3;
                    let _e295 = (*ray_8)[1u];
                    let _e298 = (*limit_4);
                    local_27 = vec2<f32>(max(0f, (_e293 / _e295)), _e298);
                }
                let _e300 = local_27;
                part_2 = _e300;
            } else {
                let _e301 = h_3;
                if (_e301 < 0f) {
                    continue;
                }
            }
            k_3 = 0i;
            loop {
                let _e303 = k_3;
                if (_e303 < 4i) {
                    let _e305 = k_3;
                    let _e307 = by[_e305];
                    if (abs(_e307) > 0.000001f) {
                        let _e310 = k_3;
                        let _e312 = by[_e310];
                        if (_e312 > 0f) {
                            let _e315 = part_2[0u];
                            let _e316 = k_3;
                            let _e318 = at_2[_e316];
                            let _e320 = k_3;
                            let _e322 = by[_e320];
                            let _e326 = part_2[1u];
                            local_28 = vec2<f32>(max(_e315, (-(_e318) / _e322)), _e326);
                        } else {
                            let _e329 = part_2[0u];
                            let _e331 = part_2[1u];
                            let _e332 = k_3;
                            let _e334 = at_2[_e332];
                            let _e336 = k_3;
                            let _e338 = by[_e336];
                            local_28 = vec2<f32>(_e329, min(_e331, (-(_e334) / _e338)));
                        }
                        let _e342 = local_28;
                        part_2 = _e342;
                    } else {
                        let _e343 = k_3;
                        let _e345 = at_2[_e343];
                        if (_e345 < 0f) {
                            part_2[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e348 = k_3;
                    k_3 = (_e348 + 1i);
                }
            }
            let _e351 = part_2[1u];
            let _e353 = part_2[0u];
            if (_e351 > _e353) {
                let _e356 = span_3[0u];
                let _e358 = part_2[0u];
                let _e361 = span_3[1u];
                let _e363 = part_2[1u];
                span_3 = vec2<f32>(min(_e356, _e358), max(_e361, _e363));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e366 = i_5;
            i_5 = (_e366 + 1i);
        }
    }
    let _e368 = span_3;
    return _e368;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_6: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, offset: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_5: f32;
    var g_3: f32;
    var steps: i32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_29: f32;
    var param_108: f32;
    var param_109: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_2: vec2<f32>;
    var local_30: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: f32;
    var haze: f32;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: f32;
    var param_119: vec2<i32>;
    var param_120: f32;
    var param_121: f32;
    var param_122: vec2<f32>;
    var param_123: vec4<f32>;
    var param_124: vec4<f32>;
    var span_4: vec2<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: f32;
    var param_128: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_31: f32;
    var enter_1: f32;
    var local_32: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_4: i32;
    var share: f32;
    var t_5: f32;
    var dt: f32;
    var within: bool;
    var local_33: f32;
    var p_13: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_34: f32;
    var param_129: vec3<f32>;
    var param_130: i32;
    var local_35: f32;
    var param_131: vec3<f32>;
    var param_132: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_4: i32;
    var density_1: f32;
    var param_133: i32;
    var param_134: vec3<f32>;
    var param_135: f32;
    var material: vec4<f32>;
    var sun_1: f32;
    var local_36: f32;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: f32;
    var param_140: vec4<f32>;
    var param_141: vec4<f32>;
    var light_1: vec3<f32>;
    var source_2: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: f32;
    var param_144: vec2<i32>;
    var param_145: vec3<f32>;
    var param_146: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: f32;
    var param_150: vec2<i32>;
    var param_151: f32;
    var param_152: f32;
    var param_153: vec2<f32>;
    var param_154: vec4<f32>;
    var param_155: vec4<f32>;
    var phi_3418_: bool;
    var phi_3450_: bool;
    var phi_3468_: bool;
    var phi_3480_: bool;
    var phi_3512_: bool;
    var phi_3764_: bool;
    var phi_3918_: bool;

    let _e267 = unnamed_1.fogData[0i][3u];
    time_5 = _e267;
    let _e271 = unnamed_1.fogData[3i][2u];
    g_3 = _e271;
    let _e275 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e275), 1i);
    let _e281 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e281);
    let _e286 = unnamed_1.fogData[6i][1u];
    let _e287 = (_e286 > 0f);
    phi_3418_ = _e287;
    if _e287 {
        let _e291 = unnamed_1.fogData[7i][3u];
        phi_3418_ = (_e291 > 0f);
    }
    let _e294 = phi_3418_;
    clouds_2 = _e294;
    let _e295 = (*l_3);
    let _e296 = (*l_3);
    if (dot(_e295, _e296) > 0f) {
        let _e302 = unnamed_1.fogData[4i][0u];
        local_29 = _e302;
    } else {
        local_29 = 0f;
    }
    let _e303 = local_29;
    let _e305 = (*ray_9);
    let _e306 = (*l_3);
    let _e308 = g_3;
    param_108 = _e308;
    param_109 = dot(_e305, _e306);
    let _e309 = phase_u0028_f1_u003b_f1_u003b((&param_108), (&param_109));
    sunPhase = ((3.1415927f * _e303) * _e309);
    let _e311 = sunPhase;
    let _e312 = (_e311 > 0f);
    phi_3450_ = _e312;
    if _e312 {
        let _e315 = unnamed_1.fogData[48i];
        phi_3450_ = any((_e315.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e320 = phi_3450_;
    sunlit = _e320;
    let _e324 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e324);
    let _e329 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e329);
    let _e334 = unnamed_1.fogData[4i][1u];
    let _e335 = (_e334 > 0f);
    phi_3468_ = _e335;
    if _e335 {
        let _e339 = unnamed.localLights[0i][0u];
        phi_3468_ = (_e339 > 0.5f);
    }
    let _e342 = phi_3468_;
    lamps = _e342;
    let _e343 = lamps;
    phi_3480_ = _e343;
    if _e343 {
        let _e347 = unnamed_1.fogData[2i][3u];
        let _e348 = rainHaze_1;
        let _e350 = snowHaze_1;
        phi_3480_ = (((_e347 + _e348) + _e350) > 0f);
    }
    let _e354 = phi_3480_;
    halos = _e354;
    let _e355 = rainHaze_1;
    let _e356 = snowHaze_1;
    if ((_e355 + _e356) > 0f) {
        let _e359 = (*eye_6);
        param_110 = _e359;
        let _e360 = (*ray_9);
        param_111 = _e360;
        let _e361 = (*limit_5);
        param_112 = _e361;
        let _e362 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_110), (&param_111), (&param_112));
        local_30 = _e362;
    } else {
        let _e363 = (*limit_5);
        local_30 = vec2<f32>(_e363, 0f);
    }
    let _e365 = local_30;
    cover_2 = _e365;
    let _e366 = sunlit;
    let _e368 = volumes_1;
    let _e370 = (!(_e366) && (_e368 == 0i));
    phi_3512_ = _e370;
    if _e370 {
        let _e372 = cover_2[1u];
        let _e374 = cover_2[0u];
        phi_3512_ = (_e372 <= _e374);
    }
    let _e377 = phi_3512_;
    if _e377 {
        let _e378 = rainHaze_1;
        let _e379 = snowHaze_1;
        haze = (_e378 + _e379);
        let _e381 = (*eye_6);
        param_113 = _e381;
        let _e382 = (*ray_9);
        param_114 = _e382;
        let _e383 = (*limit_5);
        param_115 = _e383;
        let _e384 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_113), (&param_114), (&param_115));
        let _e386 = haze;
        let _e387 = (*limit_5);
        (*transmittance) = exp((-(_e384) - (_e386 * _e387)));
        let _e393 = unnamed_1.fogData[2i];
        let _e397 = unnamed_1.fogData[5i];
        let _e400 = (*transmittance);
        (*scattered) = ((_e393.xyz * _e397.xyz) * (1f - _e400));
        let _e403 = halos;
        if _e403 {
            let _e404 = haze;
            let _e405 = (*limit_5);
            let _e408 = haze;
            let _e409 = (*limit_5);
            let _e412 = (*eye_6);
            param_116 = _e412;
            let _e413 = (*ray_9);
            param_117 = _e413;
            let _e414 = (*limit_5);
            param_118 = _e414;
            let _e415 = (*tile_4);
            param_119 = _e415;
            let _e416 = rainHaze_1;
            param_120 = _e416;
            let _e417 = snowHaze_1;
            param_121 = _e417;
            let _e418 = cover_2;
            param_122 = _e418;
            param_123 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e404 * _e405));
            param_124 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e408 * _e409));
            let _e419 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_116), (&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122), (&param_123), (&param_124));
            let _e420 = (*scattered);
            (*scattered) = (_e420 + _e419);
        }
        return;
    }
    let _e422 = (*eye_6);
    param_125 = _e422;
    let _e423 = (*ray_9);
    param_126 = _e423;
    let _e424 = (*limit_5);
    param_127 = _e424;
    let _e425 = volumes_1;
    param_128 = _e425;
    let _e426 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_125), (&param_126), (&param_127), (&param_128));
    span_4 = _e426;
    let _e427 = (*limit_5);
    let _e428 = steps;
    even = (_e427 / f32(_e428));
    let _e432 = span_4[1u];
    let _e434 = span_4[0u];
    crossed = max((_e432 - _e434), 0f);
    let _e437 = crossed;
    let _e438 = (*limit_5);
    let _e442 = crossed;
    let _e444 = crossed;
    let _e445 = even;
    extra = (((0.5f * (1f - (_e437 / _e438))) * _e442) / (_e444 + _e445));
    let _e448 = extra;
    let _e450 = (*limit_5);
    sparse = ((1f - _e448) / _e450);
    let _e452 = crossed;
    if (_e452 > 0f) {
        let _e454 = sparse;
        let _e455 = extra;
        let _e456 = crossed;
        local_31 = (_e454 + (_e455 / _e456));
    } else {
        let _e459 = sparse;
        local_31 = _e459;
    }
    let _e460 = local_31;
    dense = _e460;
    let _e461 = crossed;
    if (_e461 > 0f) {
        let _e464 = span_4[0u];
        let _e465 = sparse;
        local_32 = (_e464 * _e465);
    } else {
        local_32 = 2f;
    }
    let _e467 = local_32;
    enter_1 = _e467;
    let _e468 = enter_1;
    let _e469 = crossed;
    let _e470 = dense;
    leave = (_e468 + (_e469 * _e470));
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_4 = 0i;
    loop {
        let _e473 = k_4;
        if (_e473 < 256i) {
            let _e475 = k_4;
            let _e476 = steps;
            if (_e475 >= _e476) {
                break;
            }
            let _e478 = k_4;
            let _e480 = (*offset);
            let _e482 = steps;
            share = ((f32(_e478) + _e480) / f32(_e482));
            let _e485 = share;
            let _e486 = sparse;
            t_5 = (_e485 / _e486);
            let _e488 = even;
            dt = _e488;
            let _e489 = extra;
            if (_e489 > 0f) {
                let _e491 = share;
                let _e492 = enter_1;
                let _e494 = share;
                let _e495 = leave;
                within = ((_e491 >= _e492) && (_e494 < _e495));
                let _e498 = share;
                let _e499 = enter_1;
                if (_e498 >= _e499) {
                    let _e501 = within;
                    if _e501 {
                        let _e503 = span_4[0u];
                        let _e504 = share;
                        let _e505 = enter_1;
                        let _e507 = dense;
                        local_33 = (_e503 + ((_e504 - _e505) / _e507));
                    } else {
                        let _e511 = span_4[1u];
                        let _e512 = share;
                        let _e513 = leave;
                        let _e515 = sparse;
                        local_33 = (_e511 + ((_e512 - _e513) / _e515));
                    }
                    let _e518 = local_33;
                    t_5 = _e518;
                }
                let _e519 = steps;
                let _e521 = within;
                let _e522 = dense;
                let _e523 = sparse;
                dt = (1f / (f32(_e519) * select(_e523, _e522, _e521)));
            }
            let _e527 = (*eye_6);
            let _e528 = (*ray_9);
            let _e529 = t_5;
            p_13 = (_e527 + (_e528 * _e529));
            let _e535 = unnamed_1.fogData[2i][3u];
            let _e539 = unnamed_1.fogData[3i][1u];
            let _e542 = p_13[1u];
            let _e546 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e535 * exp((-(_e539) * max((_e542 - _e546), 0f))));
            let _e552 = fog_1;
            base = _e552;
            let _e553 = t_5;
            let _e555 = cover_2[0u];
            let _e556 = (_e553 < _e555);
            phi_3764_ = _e556;
            if !(_e556) {
                let _e558 = t_5;
                let _e560 = cover_2[1u];
                phi_3764_ = (_e558 > _e560);
            }
            let _e563 = phi_3764_;
            open_1 = _e563;
            let _e564 = rainHaze_1;
            if (_e564 > 0f) {
                let _e566 = open_1;
                if _e566 {
                    let _e567 = rainHaze_1;
                    local_34 = _e567;
                } else {
                    let _e568 = rainHaze_1;
                    let _e569 = p_13;
                    param_129 = _e569;
                    param_130 = 0i;
                    let _e570 = airCover_u0028_vf3_u003b_i1_u003b((&param_129), (&param_130));
                    local_34 = (_e568 * (1f - _e570));
                }
                let _e573 = local_34;
                let _e574 = fog_1;
                fog_1 = (_e574 + _e573);
            }
            let _e576 = snowHaze_1;
            if (_e576 > 0f) {
                let _e578 = open_1;
                if _e578 {
                    let _e579 = snowHaze_1;
                    local_35 = _e579;
                } else {
                    let _e580 = snowHaze_1;
                    let _e581 = p_13;
                    param_131 = _e581;
                    param_132 = 1i;
                    let _e582 = airCover_u0028_vf3_u003b_i1_u003b((&param_131), (&param_132));
                    local_35 = (_e580 * (1f - _e582));
                }
                let _e585 = local_35;
                let _e586 = fog_1;
                fog_1 = (_e586 + _e585);
            }
            let _e588 = fog_1;
            extinction = _e588;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_4 = 0i;
            loop {
                let _e589 = v_4;
                if (_e589 < 8i) {
                    let _e591 = v_4;
                    let _e592 = volumes_1;
                    if (_e591 >= _e592) {
                        break;
                    }
                    let _e594 = v_4;
                    param_133 = _e594;
                    let _e595 = p_13;
                    param_134 = _e595;
                    let _e596 = time_5;
                    param_135 = _e596;
                    let _e597 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_133), (&param_134), (&param_135));
                    density_1 = _e597;
                    let _e598 = density_1;
                    if (_e598 <= 0f) {
                        continue;
                    }
                    let _e600 = v_4;
                    let _e606 = unnamed_1.fogData[((8i + (5i * _e600)) + 1i)];
                    material = _e606;
                    let _e607 = density_1;
                    let _e608 = extinction;
                    extinction = (_e608 + _e607);
                    let _e610 = material;
                    let _e612 = density_1;
                    let _e614 = smoke;
                    smoke = (_e614 + (_e610.xyz * _e612));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e616 = v_4;
                    v_4 = (_e616 + 1i);
                }
            }
            let _e618 = extinction;
            if (_e618 <= 0.0000001f) {
                continue;
            }
            let _e620 = sunlit;
            if _e620 {
                let _e621 = p_13;
                param_136 = _e621;
                let _e622 = sunShadow_u0028_vf3_u003b((&param_136));
                local_36 = _e622;
            } else {
                local_36 = 0f;
            }
            let _e623 = local_36;
            sun_1 = _e623;
            let _e624 = clouds_2;
            let _e625 = sun_1;
            if (_e624 && (_e625 > 0f)) {
                let _e628 = p_13;
                param_137 = _e628;
                let _e629 = (*l_3);
                param_138 = _e629;
                let _e630 = time_5;
                param_139 = _e630;
                let _e633 = unnamed_1.fogData[6i];
                param_140 = _e633;
                let _e636 = unnamed_1.fogData[7i];
                param_141 = _e636;
                let _e637 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141));
                let _e638 = sun_1;
                sun_1 = (_e638 * _e637);
            }
            let _e640 = sunPhase;
            let _e641 = sun_1;
            let _e645 = unnamed_1.fogData[48i];
            let _e650 = unnamed_1.fogData[5i];
            light_1 = ((_e645.xyz * (_e640 * _e641)) + _e650.xyz);
            let _e655 = unnamed_1.fogData[2i];
            let _e657 = fog_1;
            let _e659 = smoke;
            let _e661 = light_1;
            source_2 = (((_e655.xyz * _e657) + _e659) * _e661);
            let _e663 = lamps;
            phi_3918_ = _e663;
            if _e663 {
                let _e664 = smoke;
                phi_3918_ = any((_e664 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e668 = phi_3918_;
            if _e668 {
                let _e669 = smoke;
                let _e673 = unnamed_1.fogData[4i][1u];
                let _e675 = p_13;
                param_142 = _e675;
                let _e676 = t_5;
                param_143 = _e676;
                let _e677 = (*tile_4);
                param_144 = _e677;
                let _e678 = (*ray_9);
                param_145 = _e678;
                let _e679 = g_3;
                param_146 = _e679;
                let _e680 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_142), (&param_143), (&param_144), (&param_145), (&param_146));
                let _e682 = source_2;
                source_2 = (_e682 + ((_e669 * _e673) * _e680));
            }
            let _e684 = extinction;
            let _e686 = dt;
            fade = exp((-(_e684) * _e686));
            let _e689 = (*transmittance);
            let _e690 = source_2;
            let _e692 = fade;
            let _e695 = extinction;
            let _e698 = (*scattered);
            (*scattered) = (_e698 + (((_e690 * _e689) * (1f - _e692)) / vec3(_e695)));
            let _e700 = fade;
            let _e701 = (*transmittance);
            (*transmittance) = (_e701 * _e700);
            let _e703 = extinction;
            let _e704 = base;
            let _e706 = dt;
            let _e708 = thicker_1;
            thicker_1 = (_e708 + ((_e703 - _e704) * _e706));
            let _e710 = t_5;
            let _e711 = dt;
            passed = vec4((_e710 + (0.5f * _e711)));
            let _e715 = early_1;
            let _e716 = thicker_1;
            let _e718 = (*limit_5);
            let _e720 = passed;
            early_1 = select(_e715, vec4(_e716), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e718) >= _e720));
            let _e723 = late_1;
            let _e724 = thicker_1;
            let _e726 = (*limit_5);
            let _e728 = passed;
            late_1 = select(_e723, vec4(_e724), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e726) >= _e728));
            continue;
        } else {
            break;
        }
        continuing {
            let _e731 = k_4;
            k_4 = (_e731 + 1i);
        }
    }
    let _e733 = halos;
    if _e733 {
        let _e734 = (*eye_6);
        param_147 = _e734;
        let _e735 = (*ray_9);
        param_148 = _e735;
        let _e736 = (*limit_5);
        param_149 = _e736;
        let _e737 = (*tile_4);
        param_150 = _e737;
        let _e738 = rainHaze_1;
        param_151 = _e738;
        let _e739 = snowHaze_1;
        param_152 = _e739;
        let _e740 = cover_2;
        param_153 = _e740;
        let _e741 = early_1;
        param_154 = _e741;
        let _e742 = late_1;
        param_155 = _e742;
        let _e743 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_147), (&param_148), (&param_149), (&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
        let _e744 = (*scattered);
        (*scattered) = (_e744 + _e743);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_7: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_5: i32;
    var a_7: vec2<f32>;
    var param_156: i32;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: f32;
    var b_4: vec2<f32>;
    var param_160: i32;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var phi_4159_: bool;
    var phi_4176_: bool;

    let _e176 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e176);
    v_5 = 0i;
    loop {
        let _e178 = v_5;
        if (_e178 < 8i) {
            let _e180 = v_5;
            let _e181 = volumes_2;
            if (_e180 >= _e181) {
                break;
            }
            let _e183 = v_5;
            let _e190 = unnamed_1.fogData[((8i + (5i * _e183)) + 4i)][0u];
            if (_e190 <= 0f) {
                continue;
            }
            let _e192 = v_5;
            param_156 = _e192;
            let _e193 = (*eye_7);
            param_157 = _e193;
            let _e194 = (*ray_10);
            param_158 = _e194;
            let _e195 = (*limit_6);
            param_159 = _e195;
            let _e196 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_156), (&param_157), (&param_158), (&param_159));
            a_7 = _e196;
            let _e197 = v_5;
            param_160 = _e197;
            let _e198 = (*eye_7);
            param_161 = _e198;
            let _e199 = (*other);
            param_162 = _e199.xyz;
            let _e202 = (*other)[3u];
            param_163 = _e202;
            let _e203 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_160), (&param_161), (&param_162), (&param_163));
            b_4 = _e203;
            let _e205 = a_7[1u];
            let _e207 = a_7[0u];
            let _e208 = (_e205 <= _e207);
            phi_4159_ = _e208;
            if _e208 {
                let _e210 = b_4[1u];
                let _e212 = b_4[0u];
                phi_4159_ = (_e210 <= _e212);
            }
            let _e215 = phi_4159_;
            if _e215 {
                continue;
            }
            let _e217 = a_7[1u];
            let _e219 = a_7[0u];
            let _e220 = (_e217 <= _e219);
            phi_4176_ = _e220;
            if !(_e220) {
                let _e223 = b_4[1u];
                let _e225 = b_4[0u];
                phi_4176_ = (_e223 <= _e225);
            }
            let _e228 = phi_4176_;
            if _e228 {
                return false;
            }
            let _e230 = a_7[0u];
            let _e232 = b_4[0u];
            let _e236 = a_7[1u];
            let _e238 = b_4[1u];
            let _e242 = v_5;
            let _e249 = unnamed_1.fogData[((8i + (5i * _e242)) + 1i)][3u];
            if ((max(abs((_e230 - _e232)), abs((_e236 - _e238))) * _e249) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e252 = v_5;
            v_5 = (_e252 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_1: ptr<function, f32>) -> f32 {
    var low_1: f32;
    var sum_3: f32;
    var volumes_3: i32;
    var v_6: i32;
    var part_3: vec2<f32>;
    var param_164: i32;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var sphere_1: vec4<f32>;
    var local_37: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_3: f32;
    var reach_1: f32;
    var depth_3: f32;
    var phi_4361_: bool;

    let _e178 = (*eye_8)[1u];
    let _e180 = (*ray_11)[1u];
    let _e181 = (*near_1);
    let _e185 = (*eye_8)[1u];
    let _e187 = (*ray_11)[1u];
    let _e188 = (*far_1);
    low_1 = min((_e178 + (_e180 * _e181)), (_e185 + (_e187 * _e188)));
    let _e195 = unnamed_1.fogData[2i][3u];
    let _e199 = unnamed_1.fogData[3i][1u];
    let _e201 = low_1;
    let _e205 = unnamed_1.fogData[3i][0u];
    let _e214 = unnamed.weatherData[0i][3u];
    let _e220 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e195 * exp((-(_e199) * max((_e201 - _e205), 0f)))) + (0.012f * _e214)) + (0.03f * _e220));
    let _e226 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e226);
    v_6 = 0i;
    loop {
        let _e228 = v_6;
        if (_e228 < 8i) {
            let _e230 = v_6;
            let _e231 = volumes_3;
            if (_e230 >= _e231) {
                break;
            }
            let _e233 = v_6;
            let _e240 = unnamed_1.fogData[((8i + (5i * _e233)) + 4i)][0u];
            if (_e240 > 0f) {
                let _e242 = v_6;
                param_164 = _e242;
                let _e243 = (*eye_8);
                param_165 = _e243;
                let _e244 = (*ray_11);
                param_166 = _e244;
                let _e245 = (*far_1);
                param_167 = _e245;
                let _e246 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_164), (&param_165), (&param_166), (&param_167));
                part_3 = _e246;
                let _e248 = part_3[1u];
                let _e250 = part_3[0u];
                let _e251 = (*near_1);
                if (_e248 > max(_e250, _e251)) {
                    let _e254 = v_6;
                    let _e261 = unnamed_1.fogData[((8i + (5i * _e254)) + 1i)][3u];
                    let _e263 = sum_3;
                    sum_3 = (_e263 + (1.7f * _e261));
                }
                continue;
            }
            let _e265 = v_6;
            let _e271 = unnamed_1.fogData[((8i + (5i * _e265)) + 0i)];
            sphere_1 = _e271;
            let _e272 = sphere_1;
            let _e274 = (*eye_8);
            local_37 = (_e272.xyz - _e274);
            let _e276 = local_37;
            let _e277 = (*ray_11);
            middle_1 = dot(_e276, _e277);
            let _e280 = sphere_1[3u];
            let _e282 = sphere_1[3u];
            r2_3 = (_e280 * _e282);
            let _e284 = r2_3;
            let _e285 = local_37;
            let _e286 = local_37;
            let _e288 = middle_1;
            let _e289 = middle_1;
            inside_3 = (_e284 - (dot(_e285, _e286) - (_e288 * _e289)));
            let _e293 = inside_3;
            if (_e293 <= 0f) {
                continue;
            }
            let _e295 = inside_3;
            reach_1 = sqrt(_e295);
            let _e297 = inside_3;
            let _e298 = r2_3;
            depth_3 = (_e297 / _e298);
            let _e300 = middle_1;
            let _e301 = reach_1;
            let _e303 = (*far_1);
            let _e304 = ((_e300 - _e301) < _e303);
            phi_4361_ = _e304;
            if _e304 {
                let _e305 = middle_1;
                let _e306 = reach_1;
                let _e308 = (*near_1);
                phi_4361_ = ((_e305 + _e306) > _e308);
            }
            let _e311 = phi_4361_;
            if _e311 {
                let _e312 = depth_3;
                let _e314 = depth_3;
                let _e316 = v_6;
                let _e323 = unnamed_1.fogData[((8i + (5i * _e316)) + 1i)][3u];
                let _e325 = sum_3;
                sum_3 = (_e325 + (((1.7f * _e312) * _e314) * _e323));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e327 = v_6;
            v_6 = (_e327 + 1i);
        }
    }
    let _e329 = sum_3;
    return _e329;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position: ptr<function, vec2<f32>>, size_1: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e160 = (*position);
    let _e161 = (*size_1);
    ndc = (((_e160 / vec2<f32>(_e161)) * 2f) - vec2(1f));
    let _e168 = ndc[1u];
    ndc[1u] = -(_e168);
    let _e171 = ndc;
    return _e171;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_3: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_1: vec2<i32>;
    var hit: vec4<f32>;
    var param_168: vec2<f32>;
    var param_169: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_38: vec4<f32>;

    let _e166 = (*at_3);
    texel_1 = (vec2(2i) * _e166);
    let _e171 = unnamed_1.fogMatrices[0i];
    let _e172 = texel_1;
    param_168 = (vec2<f32>(_e172) + vec2(1f));
    let _e176 = (*size_2);
    param_169 = _e176;
    let _e177 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_168), (&param_169));
    let _e178 = texel_1;
    let _e179 = textureLoad(sceneDepthTexture, _e178, 0i);
    hit = (_e171 * vec4<f32>(_e177.x, _e177.y, _e179.x, 1f));
    let _e185 = hit;
    let _e188 = hit[3u];
    let _e193 = unnamed_1.fogData[0i];
    path = ((_e185.xyz / vec3(_e188)) - _e193.xyz);
    let _e196 = path;
    dist_1 = length(_e196);
    let _e198 = dist_1;
    let _e200 = dist_1;
    if ((_e198 > 0.00001f) && (_e200 < 1000000000000000000000000000000f)) {
        let _e203 = path;
        let _e204 = dist_1;
        let _e206 = (_e203 / vec3(_e204));
        let _e207 = dist_1;
        let _e211 = unnamed_1.fogData[3i][3u];
        local_38 = vec4<f32>(_e206.x, _e206.y, _e206.z, min(_e207, _e211));
    } else {
        local_38 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e217 = local_38;
    return _e217;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_2: ptr<function, vec2<i32>>, size_3: ptr<function, vec2<i32>>, eye_9: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last: vec2<i32>;
    var first_4: vec2<i32>;
    var f_2: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below_1: vec2<i32>;
    var a_8: vec4<f32>;
    var param_170: vec2<i32>;
    var param_171: vec2<i32>;
    var b_5: vec4<f32>;
    var param_172: vec2<i32>;
    var param_173: vec2<i32>;
    var c_5: vec4<f32>;
    var param_174: vec2<i32>;
    var param_175: vec2<i32>;
    var d_1: vec4<f32>;
    var param_176: vec2<i32>;
    var param_177: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_2: f32;
    var density_2: f32;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var param_181: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: f32;
    var param_185: vec4<f32>;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: f32;
    var param_189: vec4<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: f32;
    var param_193: vec4<f32>;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var param_196: f32;
    var param_197: vec4<f32>;
    var sum_4: f32;
    var phi_4539_: bool;

    let _e207 = (*size_3);
    last = ((_e207 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e213 = (*texel_2);
    first_4 = ((_e213 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e219 = (*texel_2);
    f_2 = (vec2(0.75f) - (vec2<f32>((_e219 & vec2(1i))) * 0.5f));
    let _e227 = f_2[0u];
    let _e230 = f_2[1u];
    let _e234 = f_2[0u];
    let _e236 = f_2[1u];
    let _e240 = f_2[0u];
    let _e243 = f_2[1u];
    let _e246 = f_2[0u];
    let _e248 = f_2[1u];
    weights = vec4<f32>(((1f - _e227) * (1f - _e230)), (_e234 * (1f - _e236)), ((1f - _e240) * _e243), (_e246 * _e248));
    let _e251 = first_4;
    let _e254 = last;
    across_1 = min((_e251 + vec2(1i)), _e254);
    let _e256 = first_4;
    first_4 = max(_e256, vec2<i32>(0i, 0i));
    let _e259 = across_1[0u];
    let _e261 = first_4[1u];
    right = vec2<i32>(_e259, _e261);
    let _e264 = first_4[0u];
    let _e266 = across_1[1u];
    below_1 = vec2<i32>(_e264, _e266);
    let _e268 = first_4;
    param_170 = _e268;
    let _e269 = (*size_3);
    param_171 = _e269;
    let _e270 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_170), (&param_171));
    a_8 = _e270;
    let _e271 = right;
    param_172 = _e271;
    let _e272 = (*size_3);
    param_173 = _e272;
    let _e273 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_172), (&param_173));
    b_5 = _e273;
    let _e274 = below_1;
    param_174 = _e274;
    let _e275 = (*size_3);
    param_175 = _e275;
    let _e276 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_174), (&param_175));
    c_5 = _e276;
    let _e277 = across_1;
    param_176 = _e277;
    let _e278 = (*size_3);
    param_177 = _e278;
    let _e279 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_176), (&param_177));
    d_1 = _e279;
    let _e281 = a_8[3u];
    let _e283 = b_5[3u];
    let _e285 = c_5[3u];
    let _e287 = d_1[3u];
    ends = vec4<f32>(_e281, _e283, _e285, _e287);
    let _e289 = (*limit_7);
    let _e291 = ends[0u];
    let _e293 = ends[1u];
    let _e296 = ends[2u];
    let _e298 = ends[3u];
    near_2 = min(_e289, min(min(_e291, _e293), min(_e296, _e298)));
    let _e302 = (*limit_7);
    let _e304 = ends[0u];
    let _e306 = ends[1u];
    let _e309 = ends[2u];
    let _e311 = ends[3u];
    far_2 = max(_e302, max(max(_e304, _e306), max(_e309, _e311)));
    let _e315 = (*eye_9);
    param_178 = _e315;
    let _e316 = (*ray_12);
    param_179 = _e316;
    let _e317 = near_2;
    param_180 = _e317;
    let _e318 = far_2;
    param_181 = _e318;
    let _e319 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_178), (&param_179), (&param_180), (&param_181));
    density_2 = _e319;
    let _e320 = far_2;
    let _e321 = near_2;
    let _e323 = density_2;
    let _e325 = (((_e320 - _e321) * _e323) > 0.25f);
    phi_4539_ = _e325;
    if !(_e325) {
        let _e327 = weights;
        let _e328 = ends;
        let _e330 = (*limit_7);
        let _e333 = density_2;
        phi_4539_ = ((abs((dot(_e327, _e328) - _e330)) * _e333) > 0.02f);
    }
    let _e337 = phi_4539_;
    if _e337 {
        let _e338 = ends;
        let _e339 = (*limit_7);
        let _e343 = density_2;
        let _e347 = weights;
        weights = (_e347 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e338 - vec4(_e339))) * _e343) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e352 = unnamed_1.fogData[5i][3u];
    if (_e352 > 0f) {
        let _e354 = (*eye_9);
        param_182 = _e354;
        let _e355 = (*ray_12);
        param_183 = _e355;
        let _e356 = (*limit_7);
        param_184 = _e356;
        let _e357 = a_8;
        param_185 = _e357;
        let _e358 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_182), (&param_183), (&param_184), (&param_185));
        let _e360 = (*eye_9);
        param_186 = _e360;
        let _e361 = (*ray_12);
        param_187 = _e361;
        let _e362 = (*limit_7);
        param_188 = _e362;
        let _e363 = b_5;
        param_189 = _e363;
        let _e364 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_186), (&param_187), (&param_188), (&param_189));
        let _e366 = (*eye_9);
        param_190 = _e366;
        let _e367 = (*ray_12);
        param_191 = _e367;
        let _e368 = (*limit_7);
        param_192 = _e368;
        let _e369 = c_5;
        param_193 = _e369;
        let _e370 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_190), (&param_191), (&param_192), (&param_193));
        let _e372 = (*eye_9);
        param_194 = _e372;
        let _e373 = (*ray_12);
        param_195 = _e373;
        let _e374 = (*limit_7);
        param_196 = _e374;
        let _e375 = d_1;
        param_197 = _e375;
        let _e376 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_194), (&param_195), (&param_196), (&param_197));
        let _e379 = weights;
        weights = (_e379 * vec4<f32>(select(0f, 1f, _e358), select(0f, 1f, _e364), select(0f, 1f, _e370), select(0f, 1f, _e376)));
    }
    let _e381 = weights;
    sum_4 = dot(_e381, vec4<f32>(1f, 1f, 1f, 1f));
    let _e383 = sum_4;
    if (_e383 <= 0f) {
        return false;
    }
    let _e386 = weights[0u];
    let _e387 = first_4;
    let _e388 = textureLoad(marchedTexture, _e387, 0i);
    let _e391 = weights[1u];
    let _e392 = right;
    let _e393 = textureLoad(marchedTexture, _e392, 0i);
    let _e397 = weights[2u];
    let _e398 = below_1;
    let _e399 = textureLoad(marchedTexture, _e398, 0i);
    let _e403 = weights[3u];
    let _e404 = across_1;
    let _e405 = textureLoad(marchedTexture, _e404, 0i);
    let _e408 = sum_4;
    (*fog_2) = (((((_e388 * _e386) + (_e393 * _e391)) + (_e399 * _e397)) + (_e405 * _e403)) / vec4(_e408));
    return true;
}

fn dither_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    let _e158 = (*p_14);
    return fract((52.982918f * fract(dot(_e158, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_39: vec3<f32>;

    let _e161 = (*v_7);
    let _e162 = (*v_7);
    length2_ = dot(_e161, _e162);
    let _e164 = length2_;
    if (_e164 > 0.00000000000000000001f) {
        let _e166 = (*v_7);
        let _e167 = length2_;
        local_39 = (_e166 * inverseSqrt(_e167));
    } else {
        let _e170 = (*fallback);
        local_39 = _e170;
    }
    let _e171 = local_39;
    return _e171;
}

fn main_1() {
    var size_4: vec2<i32>;
    var texel_3: vec2<i32>;
    var local_40: vec2<i32>;
    var position_1: vec2<f32>;
    var local_41: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_198: vec2<f32>;
    var param_199: vec2<i32>;
    var d_2: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_10: vec3<f32>;
    var l_4: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var sunScale: f32;
    var local_42: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_13: vec3<f32>;
    var time_6: f32;
    var limit_8: f32;
    var steps_1: i32;
    var rows: vec2<f32>;
    var local_43: i32;
    var offset_1: f32;
    var param_202: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_203: vec2<i32>;
    var param_204: vec2<i32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: f32;
    var param_208: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec2<i32>;
    var param_215: vec3<f32>;
    var param_216: f32;
    var clearing_1: f32;
    var lo_3: f32;
    var hi_3: f32;
    var start_1: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_217: f32;
    var param_218: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_5: i32;
    var p_15: vec3<f32>;
    var h_4: f32;
    var cover_3: f32;
    var param_219: vec2<f32>;
    var param_220: f32;
    var param_221: vec4<f32>;
    var param_222: vec4<f32>;
    var density_3: f32;
    var param_223: f32;
    var above_1: f32;
    var sunlit_1: f32;
    var light_2: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: f32;
    var param_227: f32;
    var param_228: vec3<f32>;
    var param_229: vec2<i32>;
    var param_230: bool;
    var param_231: f32;
    var param_232: f32;
    var param_233: f32;
    var param_234: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_44: vec3<f32>;
    var param_235: vec3<f32>;
    var added: vec3<f32>;
    var param_236: vec3<f32>;
    var veil: f32;
    var phi_4773_: bool;
    var phi_4858_: bool;
    var phi_4879_: bool;
    var phi_4933_: bool;

    let _e253 = textureDimensions(sceneDepthTexture, 0i);
    size_4 = vec2<i32>(_e253);
    let _e258 = unnamed_1.fogData[48i][3u];
    if (i32(_e258) == 1i) {
        let _e261 = gl_FragCoord_1;
        local_40 = (vec2(2i) * vec2<i32>(_e261.xy));
    } else {
        let _e266 = gl_FragCoord_1;
        local_40 = vec2<i32>(_e266.xy);
    }
    let _e269 = local_40;
    let _e270 = size_4;
    texel_3 = min(_e269, (_e270 - vec2(1i)));
    let _e277 = unnamed_1.fogData[48i][3u];
    if (i32(_e277) == 1i) {
        let _e280 = texel_3;
        local_41 = (vec2<f32>(_e280) + vec2(1f));
    } else {
        let _e284 = gl_FragCoord_1;
        local_41 = _e284.xy;
    }
    let _e286 = local_41;
    position_1 = _e286;
    let _e287 = position_1;
    param_198 = _e287;
    let _e288 = size_4;
    param_199 = _e288;
    let _e289 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_198), (&param_199));
    ndc_1 = _e289;
    let _e290 = texel_3;
    let _e291 = textureLoad(sceneDepthTexture, _e290, 0i);
    d_2 = _e291.x;
    let _e293 = d_2;
    sky_1 = (_e293 >= 0.9999998f);
    let _e297 = unnamed_1.fogMatrices[0i];
    let _e298 = ndc_1;
    let _e299 = d_2;
    hit_1 = (_e297 * vec4<f32>(_e298.x, _e298.y, _e299, 1f));
    let _e306 = unnamed_1.fogData[0i];
    eye_10 = _e306.xyz;
    let _e310 = unnamed_1.fogData[1i];
    param_200 = _e310.xyz;
    param_201 = vec3<f32>(0f, 0f, 0f);
    let _e312 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_200), (&param_201));
    l_4 = _e312;
    let _e313 = l_4;
    let _e314 = l_4;
    if (dot(_e313, _e314) > 0f) {
        let _e320 = unnamed_1.fogData[4i][0u];
        local_42 = _e320;
    } else {
        local_42 = 0f;
    }
    let _e321 = local_42;
    sunScale = _e321;
    let _e322 = hit_1;
    let _e325 = hit_1[3u];
    let _e328 = eye_10;
    path_1 = ((_e322.xyz / vec3(_e325)) - _e328);
    let _e330 = path_1;
    dist_2 = length(_e330);
    let _e332 = dist_2;
    let _e334 = !((_e332 > 0.00001f));
    phi_4773_ = _e334;
    if !(_e334) {
        let _e336 = dist_2;
        phi_4773_ = !((_e336 < 1000000000000000000000000000000f));
    }
    let _e340 = phi_4773_;
    if _e340 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e341 = path_1;
    let _e342 = dist_2;
    ray_13 = (_e341 / vec3(_e342));
    let _e348 = unnamed_1.fogData[0i][3u];
    time_6 = _e348;
    let _e349 = dist_2;
    let _e353 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e349, _e353);
    let _e358 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e358), 1i);
    let _e361 = gl_FragCoord_1;
    rows = _e361.xy;
    let _e366 = unnamed_1.fogData[48i][3u];
    if (i32(_e366) == 1i) {
        let _e370 = size_4[1u];
        local_43 = ((_e370 + 1i) / 2i);
    } else {
        let _e374 = size_4[1u];
        local_43 = _e374;
    }
    let _e375 = local_43;
    let _e378 = rows[1u];
    rows[1u] = (f32(_e375) - _e378);
    let _e381 = rows;
    param_202 = _e381;
    let _e382 = dither_u0028_vf2_u003b((&param_202));
    let _e386 = unnamed_1.fogData[48i][3u];
    offset_1 = fract((_e382 + fract(_e386)));
    let _e392 = unnamed.localLights[1i];
    grid_2 = _e392;
    let _e393 = ndc_1;
    let _e397 = grid_2;
    let _e401 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e393 * 0.5f) + vec2(0.5f)) * _e397.xy)), vec2<f32>(0f, 0f), max((_e401.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e411 = unnamed_1.fogData[6i][1u];
    let _e412 = (_e411 > 0f);
    phi_4858_ = _e412;
    if _e412 {
        let _e416 = unnamed_1.fogData[7i][3u];
        phi_4858_ = (_e416 > 0f);
    }
    let _e419 = phi_4858_;
    clouds_3 = _e419;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e423 = unnamed_1.fogData[48i][3u];
    let _e425 = (i32(_e423) == 2i);
    phi_4879_ = _e425;
    if _e425 {
        let _e426 = texel_3;
        param_203 = _e426;
        let _e427 = size_4;
        param_204 = _e427;
        let _e428 = eye_10;
        param_205 = _e428;
        let _e429 = ray_13;
        param_206 = _e429;
        let _e430 = limit_8;
        param_207 = _e430;
        let _e431 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208));
        let _e432 = param_208;
        blended = _e432;
        phi_4879_ = _e431;
    }
    let _e434 = phi_4879_;
    if _e434 {
        let _e435 = blended;
        scattered_1 = _e435.xyz;
        let _e438 = blended[3u];
        transmittance_1 = _e438;
    } else {
        let _e439 = eye_10;
        param_209 = _e439;
        let _e440 = ray_13;
        param_210 = _e440;
        let _e441 = l_4;
        param_211 = _e441;
        let _e442 = limit_8;
        param_212 = _e442;
        let _e443 = offset_1;
        param_213 = _e443;
        let _e444 = tile_5;
        param_214 = _e444;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_209), (&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
        let _e445 = param_215;
        scattered_1 = _e445;
        let _e446 = param_216;
        transmittance_1 = _e446;
    }
    let _e450 = unnamed_1.fogData[48i][3u];
    if (i32(_e450) == 1i) {
        let _e453 = scattered_1;
        let _e456 = clamp(_e453, vec3(0f), vec3(65504f));
        let _e457 = transmittance_1;
        pixel = vec4<f32>(_e456.x, _e456.y, _e456.z, _e457);
        return;
    }
    let _e462 = transmittance_1;
    clearing_1 = _e462;
    let _e463 = sky_1;
    let _e464 = clouds_3;
    let _e465 = (_e463 && _e464);
    phi_4933_ = _e465;
    if _e465 {
        let _e467 = ray_13[1u];
        phi_4933_ = (_e467 > 0.01f);
    }
    let _e470 = phi_4933_;
    if _e470 {
        let _e474 = unnamed_1.fogData[6i][0u];
        let _e476 = eye_10[1u];
        let _e479 = ray_13[1u];
        lo_3 = ((_e474 - _e476) / _e479);
        let _e484 = unnamed_1.fogData[6i][0u];
        let _e488 = unnamed_1.fogData[6i][1u];
        let _e491 = eye_10[1u];
        let _e494 = ray_13[1u];
        hi_3 = (((_e484 + _e488) - _e491) / _e494);
        let _e496 = lo_3;
        let _e497 = hi_3;
        start_1 = max(min(_e496, _e497), 0f);
        let _e500 = lo_3;
        let _e501 = hi_3;
        let _e503 = start_1;
        let _e507 = unnamed_1.fogData[6i][1u];
        let _e510 = ray_13[1u];
        end = min(max(_e500, _e501), (_e503 + ((4f * _e507) / max(_e510, 0.2f))));
        let _e516 = ray_13[1u];
        horizon = smoothstep(0.01f, 0.12f, _e516);
        let _e518 = end;
        let _e519 = start_1;
        let _e521 = horizon;
        if ((_e518 > _e519) && (_e521 > 0f)) {
            let _e524 = steps_1;
            cloudSteps = max((_e524 / 2i), 4i);
            let _e527 = end;
            let _e528 = start_1;
            let _e530 = cloudSteps;
            ct = ((_e527 - _e528) / f32(_e530));
            let _e533 = sunScale;
            let _e535 = ray_13;
            let _e536 = l_4;
            param_217 = 0.5f;
            param_218 = dot(_e535, _e536);
            let _e538 = phase_u0028_f1_u003b_f1_u003b((&param_217), (&param_218));
            cloudPhase = ((3.1415927f * _e533) * (0.12f + _e538));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_5 = 0i;
            loop {
                let _e541 = k_5;
                if (_e541 < 128i) {
                    let _e543 = k_5;
                    let _e544 = cloudSteps;
                    if (_e543 >= _e544) {
                        break;
                    }
                    let _e546 = eye_10;
                    let _e547 = ray_13;
                    let _e548 = start_1;
                    let _e549 = k_5;
                    let _e551 = offset_1;
                    let _e553 = ct;
                    p_15 = (_e546 + (_e547 * (_e548 + ((f32(_e549) + _e551) * _e553))));
                    let _e559 = p_15[1u];
                    let _e563 = unnamed_1.fogData[6i][0u];
                    let _e568 = unnamed_1.fogData[6i][1u];
                    h_4 = ((_e559 - _e563) / _e568);
                    let _e570 = p_15;
                    param_219 = _e570.xz;
                    let _e572 = time_6;
                    param_220 = _e572;
                    let _e575 = unnamed_1.fogData[6i];
                    param_221 = _e575;
                    let _e578 = unnamed_1.fogData[7i];
                    param_222 = _e578;
                    let _e579 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_219), (&param_220), (&param_221), (&param_222));
                    cover_3 = _e579;
                    let _e580 = horizon;
                    let _e581 = cover_3;
                    let _e583 = h_4;
                    param_223 = _e583;
                    let _e584 = cloudProfile_u0028_f1_u003b((&param_223));
                    let _e589 = unnamed_1.fogData[6i][3u];
                    density_3 = (((_e580 * _e581) * _e584) * _e589);
                    let _e591 = density_3;
                    if (_e591 <= 0.0000001f) {
                        continue;
                    }
                    let _e593 = cover_3;
                    let _e597 = unnamed_1.fogData[6i][3u];
                    let _e602 = unnamed_1.fogData[6i][1u];
                    let _e604 = h_4;
                    let _e610 = l_4[1u];
                    above_1 = (((((_e593 * _e597) * _e602) * max((1f - _e604), 0f)) * 0.6f) / max(_e610, 0.05f));
                    let _e613 = above_1;
                    let _e616 = above_1;
                    let _e622 = l_4[1u];
                    sunlit_1 = (max(exp(-(_e613)), (0.3f * exp((-0.25f * _e616)))) * step(0f, _e622));
                    let _e625 = cloudPhase;
                    let _e626 = sunlit_1;
                    let _e630 = unnamed_1.fogData[48i];
                    let _e635 = unnamed_1.fogData[5i];
                    light_2 = ((_e630.xyz * (_e625 * _e626)) + (_e635.xyz * 3f));
                    let _e639 = density_3;
                    let _e641 = ct;
                    s = exp((-(_e639) * _e641));
                    let _e644 = cloudTransmittance;
                    let _e645 = light_2;
                    let _e647 = s;
                    let _e650 = cloudLight;
                    cloudLight = (_e650 + ((_e645 * _e644) * (1f - _e647)));
                    let _e652 = s;
                    let _e653 = cloudTransmittance;
                    cloudTransmittance = (_e653 * _e652);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e655 = k_5;
                    k_5 = (_e655 + 1i);
                }
            }
            let _e657 = transmittance_1;
            let _e658 = cloudLight;
            let _e660 = scattered_1;
            scattered_1 = (_e660 + (_e658 * _e657));
            let _e662 = cloudTransmittance;
            let _e663 = transmittance_1;
            transmittance_1 = (_e663 * _e662);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e668 = unnamed.weatherData[21i][0u];
    let _e672 = unnamed.weatherData[21i][1u];
    if ((_e668 + _e672) > 0f) {
        let _e678 = unnamed_1.fogMatrices[0i][0];
        let _e683 = size_4[0u];
        let _e686 = hit_1[3u];
        let _e688 = dist_2;
        pixelAngle_1 = ((2f * length(_e678.xyz)) / (f32(_e683) * max((abs(_e686) * _e688), 0.00000000000000000001f)));
        let _e693 = eye_10;
        param_224 = _e693;
        let _e694 = ray_13;
        param_225 = _e694;
        let _e695 = dist_2;
        param_226 = _e695;
        let _e696 = time_6;
        param_227 = _e696;
        let _e697 = l_4;
        param_228 = _e697;
        let _e698 = tile_5;
        param_229 = _e698;
        let _e699 = clouds_3;
        param_230 = _e699;
        let _e700 = clearing_1;
        param_231 = _e700;
        let _e701 = limit_8;
        param_232 = _e701;
        let _e702 = pixelAngle_1;
        param_233 = _e702;
        let _e703 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234));
        let _e704 = param_234;
        glow_1 = _e704;
        flakes = _e703;
        let _e705 = scattered_1;
        let _e707 = flakes[3u];
        let _e710 = flakes;
        scattered_1 = ((_e705 * (1f - _e707)) + _e710.xyz);
        let _e714 = flakes[3u];
        let _e716 = transmittance_1;
        transmittance_1 = (_e716 * (1f - _e714));
        let _e721 = unnamed_1.fogData[1i][3u];
        let _e722 = glow_1;
        glow_1 = (_e722 * _e721);
    }
    let _e724 = scattered_1;
    let _e728 = unnamed_1.fogData[1i][3u];
    radiance = (_e724 * _e728);
    let _e733 = unnamed_1.fogData[4i][3u];
    if (_e733 > 0.5f) {
        let _e735 = radiance;
        let _e736 = glow_1;
        let _e740 = clamp((_e735 + _e736), vec3(0f), vec3(65504f));
        let _e741 = transmittance_1;
        pixel = vec4<f32>(_e740.x, _e740.y, _e740.z, _e741);
        return;
    }
    let _e746 = transmittance_1;
    coverage = (1f - _e746);
    let _e748 = coverage;
    if (_e748 > 0.00001f) {
        let _e750 = radiance;
        let _e751 = coverage;
        param_235 = (_e750 / vec3(_e751));
        let _e754 = linearToSrgb_u0028_vf3_u003b((&param_235));
        let _e755 = coverage;
        local_44 = (_e754 * _e755);
    } else {
        local_44 = vec3<f32>(0f, 0f, 0f);
    }
    let _e757 = local_44;
    display = _e757;
    let _e758 = display;
    let _e759 = offset_1;
    let _e762 = coverage;
    display = max((_e758 + vec3((((_e759 - 0.5f) / 255f) * _e762))), vec3(0f));
    let _e768 = glow_1;
    param_236 = _e768;
    let _e769 = linearToSrgb_u0028_vf3_u003b((&param_236));
    added = (_e769 * 0.5f);
    let _e772 = added[0u];
    let _e774 = added[1u];
    let _e776 = added[2u];
    veil = min(_e772, min(_e774, _e776));
    let _e779 = display;
    let _e780 = veil;
    let _e783 = added;
    let _e784 = ((_e779 * (1f - _e780)) + _e783);
    let _e785 = transmittance_1;
    let _e786 = veil;
    pixel = vec4<f32>(_e784.x, _e784.y, _e784.z, (_e785 * (1f - _e786)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
