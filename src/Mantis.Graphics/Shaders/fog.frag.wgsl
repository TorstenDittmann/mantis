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
    let _e156 = (*c);
    (*c) = clamp(_e156, vec3(0f), vec3(1f));
    let _e160 = (*c);
    let _e165 = (*c);
    let _e167 = (*c);
    return select(((pow(_e160, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e165 * 12.92f), (_e167 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e157 = (*p);
    a = fract((_e157.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e161 = a;
    let _e162 = a;
    let _e167 = a;
    a = (_e167 + vec3(dot(_e161, (_e162.yzx + vec3(33.33f)))));
    let _e171 = a[0u];
    let _e173 = a[1u];
    let _e176 = a[2u];
    return fract(((_e171 + _e173) * _e176));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e162 = (*p_1);
    q = floor(_e162);
    let _e164 = (*p_1);
    f = fract(_e164);
    let _e166 = f;
    let _e167 = f;
    let _e169 = f;
    f = ((_e166 * _e167) * (vec2(3f) - (_e169 * 2f)));
    let _e174 = q;
    param = _e174;
    let _e175 = hash21_u0028_vf2_u003b((&param));
    let _e176 = q;
    param_1 = (_e176 + vec2<f32>(1f, 0f));
    let _e178 = hash21_u0028_vf2_u003b((&param_1));
    let _e180 = f[0u];
    let _e182 = q;
    param_2 = (_e182 + vec2<f32>(0f, 1f));
    let _e184 = hash21_u0028_vf2_u003b((&param_2));
    let _e185 = q;
    param_3 = (_e185 + vec2<f32>(1f, 1f));
    let _e187 = hash21_u0028_vf2_u003b((&param_3));
    let _e189 = f[0u];
    let _e192 = f[1u];
    return mix(mix(_e175, _e178, _e180), mix(_e184, _e187, _e189), _e192);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e164 = (*xz);
    let _e165 = (*motion);
    let _e167 = (*time);
    let _e171 = (*motion)[2u];
    p_2 = ((_e164 - (_e165.xy * _e167)) / vec2(_e171));
    let _e174 = p_2;
    param_4 = _e174;
    let _e175 = noise2_u0028_vf2_u003b((&param_4));
    let _e177 = p_2;
    param_5 = ((_e177 * 2.03f) + vec2(7.1f));
    let _e181 = noise2_u0028_vf2_u003b((&param_5));
    let _e184 = p_2;
    param_6 = ((_e184 * 4.11f) + vec2(2.3f));
    let _e188 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e175) + (0.3f * _e181)) + (0.2f * _e188));
    let _e192 = (*layer)[2u];
    let _e196 = (*layer)[2u];
    let _e199 = n;
    return smoothstep(((1f - _e192) - 0.12f), ((1f - _e196) + 0.12f), _e199);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_369_: bool;
    var phi_377_: bool;

    let _e167 = (*layer_1)[1u];
    let _e168 = (_e167 <= 0f);
    phi_369_ = _e168;
    if !(_e168) {
        let _e171 = (*motion_1)[3u];
        phi_369_ = (_e171 <= 0f);
    }
    let _e174 = phi_369_;
    phi_377_ = _e174;
    if !(_e174) {
        let _e177 = (*l)[1u];
        phi_377_ = (_e177 <= 0.01f);
    }
    let _e180 = phi_377_;
    if _e180 {
        return 1f;
    }
    let _e182 = (*layer_1)[0u];
    let _e184 = (*layer_1)[1u];
    let _e188 = (*p_3)[1u];
    let _e191 = (*l)[1u];
    t = (((_e182 + (0.5f * _e184)) - _e188) / _e191);
    let _e193 = t;
    if (_e193 <= 0f) {
        return 1f;
    }
    let _e195 = (*p_3);
    let _e197 = (*l);
    let _e199 = t;
    param_7 = (_e195.xz + (_e197.xz * _e199));
    let _e202 = (*time_1);
    param_8 = _e202;
    let _e203 = (*layer_1);
    param_9 = _e203;
    let _e204 = (*motion_1);
    param_10 = _e204;
    let _e205 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e207 = (*layer_1)[3u];
    let _e210 = (*layer_1)[1u];
    let _e214 = (*l)[1u];
    depth = ((((_e205 * _e207) * _e210) * 0.6f) / _e214);
    let _e216 = depth;
    let _e220 = (*motion_1)[3u];
    return mix(1f, exp(-(_e216)), _e220);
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
    var phi_861_: bool;
    var phi_868_: bool;
    var phi_947_: bool;
    var phi_954_: bool;

    let _e167 = unnamed.cascadeView[3u];
    count = i32(_e167);
    let _e169 = count;
    if (_e169 == 0i) {
        let _e173 = unnamed_1.fogMatrices[1i];
        let _e174 = (*p_4);
        c_1 = (_e173 * vec4<f32>(_e174.x, _e174.y, _e174.z, 1f));
        let _e180 = c_1;
        let _e183 = c_1[3u];
        q_1 = (_e180.xyz / vec3(_e183));
        let _e186 = q_1;
        uv = ((_e186.xy * 0.5f) + vec2(0.5f));
        let _e192 = uv[1u];
        uv[1u] = (1f - _e192);
        let _e195 = uv;
        let _e197 = any((_e195 < vec2<f32>(0f, 0f)));
        phi_861_ = _e197;
        if !(_e197) {
            let _e199 = uv;
            phi_861_ = any((_e199 > vec2<f32>(1f, 1f)));
        }
        let _e203 = phi_861_;
        phi_868_ = _e203;
        if !(_e203) {
            let _e206 = q_1[2u];
            phi_868_ = (_e206 > 1f);
        }
        let _e209 = phi_868_;
        if _e209 {
            return 1f;
        }
        let _e211 = q_1[2u];
        let _e213 = uv;
        let _e214 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e213, 0f);
        return step((_e211 - 0.0015f), _e214.x);
    }
    let _e217 = (*p_4);
    let _e220 = unnamed_1.fogData[0i];
    let _e224 = unnamed.cascadeView;
    depth_1 = dot((_e217 - _e220.xyz), _e224.xyz);
    i = 0i;
    loop {
        let _e227 = i;
        if (_e227 < 4i) {
            let _e229 = i;
            let _e230 = count;
            if (_e229 >= _e230) {
                break;
            }
            let _e232 = depth_1;
            let _e233 = i;
            let _e236 = unnamed.cascadeSplits[_e233];
            if (_e232 > _e236) {
                continue;
            }
            let _e238 = i;
            let _e241 = unnamed.cascadeMatrices[_e238];
            let _e242 = (*p_4);
            c_2 = (_e241 * vec4<f32>(_e242.x, _e242.y, _e242.z, 1f));
            let _e248 = c_2;
            uv_1 = ((_e248.xy * 0.5f) + vec2(0.5f));
            let _e254 = uv_1[1u];
            uv_1[1u] = (1f - _e254);
            let _e257 = uv_1;
            let _e259 = any((_e257 < vec2<f32>(0f, 0f)));
            phi_947_ = _e259;
            if !(_e259) {
                let _e261 = uv_1;
                phi_947_ = any((_e261 > vec2<f32>(1f, 1f)));
            }
            let _e265 = phi_947_;
            phi_954_ = _e265;
            if !(_e265) {
                let _e268 = c_2[2u];
                phi_954_ = (_e268 > 1f);
            }
            let _e271 = phi_954_;
            if _e271 {
                return 1f;
            }
            let _e273 = c_2[2u];
            let _e274 = i;
            let _e277 = unnamed.cascadeTexels[_e274];
            let _e279 = i;
            let _e282 = unnamed.cascadeDepths[_e279];
            z = (_e273 - ((1.5f * _e277) / _e282));
            let _e285 = z;
            let _e286 = i;
            let _e289 = uv_1[0u];
            let _e291 = count;
            let _e295 = uv_1[1u];
            let _e297 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e286) + _e289) / f32(_e291)), _e295), 0f);
            return step(_e285, _e297.x);
        } else {
            break;
        }
        continuing {
            let _e300 = i;
            i = (_e300 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e158 = (*g);
    let _e159 = (*g);
    let _e162 = (*g);
    let _e164 = (*c_3);
    d = ((1f + (_e158 * _e159)) - ((2f * _e162) * _e164));
    let _e167 = (*g);
    let _e168 = (*g);
    let _e171 = d;
    let _e173 = d;
    return ((1f - (_e167 * _e168)) / ((12.566371f * _e171) * sqrt(_e173)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e156 = (*index);
    let _e158 = (*index);
    let _e162 = textureLoad(localLightDataTexture, vec2<i32>((_e156 & 255i), (_e158 >> u32(8i))), 0i);
    return _e162;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_11: i32;
    var entry: vec2<f32>;
    var local_1: vec2<f32>;
    var first: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k: i32;
    var item: i32;
    var i_1: i32;
    var param_12: i32;
    var source: vec4<f32>;
    var param_13: i32;
    var intensity: vec4<f32>;
    var param_14: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var settings: vec4<f32>;
    var param_15: i32;
    var cone: vec4<f32>;
    var param_16: i32;
    var angle: f32;
    var param_17: f32;
    var param_18: f32;

    let _e197 = unnamed.localLights[0i][0u];
    if (_e197 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e201 = unnamed.localLights[1i];
    grid = _e201;
    let _e204 = unnamed.localLights[2i];
    slices = _e204;
    let _e205 = (*range);
    let _e207 = slices[0u];
    if (_e205 <= _e207) {
        local = 0i;
    } else {
        let _e209 = (*range);
        let _e211 = slices[0u];
        let _e215 = slices[1u];
        local = i32(floor((log((_e209 / _e211)) * _e215)));
    }
    let _e219 = local;
    slice = _e219;
    let _e220 = slice;
    let _e222 = grid[2u];
    if (_e220 >= i32(_e222)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e225 = slice;
    let _e227 = grid[1u];
    let _e231 = (*tile)[1u];
    let _e234 = grid[0u];
    let _e238 = (*tile)[0u];
    cluster = ((((_e225 * i32(_e227)) + _e231) * i32(_e234)) + _e238);
    let _e241 = grid[3u];
    let _e243 = cluster;
    param_11 = (i32(_e241) + (_e243 / 2i));
    let _e246 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e246;
    let _e247 = cluster;
    if ((_e247 & 1i) == 0i) {
        let _e250 = ranges;
        local_1 = _e250.xy;
    } else {
        let _e252 = ranges;
        local_1 = _e252.zw;
    }
    let _e254 = local_1;
    entry = _e254;
    let _e256 = entry[0u];
    first = i32(_e256);
    let _e259 = entry[1u];
    count_1 = i32(_e259);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e261 = k;
        let _e262 = count_1;
        if (_e261 < _e262) {
            let _e264 = first;
            let _e265 = k;
            item = (_e264 + _e265);
            let _e268 = slices[2u];
            let _e270 = item;
            param_12 = (i32(_e268) + (_e270 / 4i));
            let _e273 = lightTexel_u0028_i1_u003b((&param_12));
            let _e274 = item;
            let _e275 = (_e274 & 3i);
            i_1 = i32(select(select(select(_e273[0i], _e273[1i], (1i == _e275)), _e273[2i], (2i == _e275)), _e273[3i], (3i == _e275)));
            let _e291 = i_1;
            param_13 = (4i * _e291);
            let _e293 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e293;
            let _e294 = i_1;
            param_14 = ((4i * _e294) + 1i);
            let _e297 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e297;
            let _e298 = source;
            let _e300 = (*p_5);
            delta = (_e298.xyz - _e300);
            let _e302 = delta;
            let _e303 = delta;
            d2_ = dot(_e302, _e303);
            let _e306 = source[3u];
            let _e308 = source[3u];
            r2_ = (_e306 * _e308);
            let _e310 = d2_;
            let _e312 = d2_;
            let _e313 = r2_;
            if ((_e310 <= 0.00000000000000000001f) || (_e312 >= _e313)) {
                continue;
            }
            let _e316 = delta;
            let _e317 = d2_;
            toward = (_e316 * inverseSqrt(_e317));
            let _e320 = d2_;
            let _e321 = r2_;
            ratio = (_e320 / _e321);
            let _e323 = ratio;
            let _e324 = ratio;
            cutoff = max(0f, (1f - (_e323 * _e324)));
            let _e328 = cutoff;
            let _e329 = cutoff;
            let _e331 = d2_;
            attenuation = ((_e328 * _e329) / max(_e331, 0.01f));
            let _e334 = i_1;
            param_15 = ((4i * _e334) + 3i);
            let _e337 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e337;
            let _e339 = intensity[3u];
            if (_e339 > 0.5f) {
                let _e341 = i_1;
                param_16 = ((4i * _e341) + 2i);
                let _e344 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e344;
                let _e345 = cone;
                let _e347 = toward;
                angle = dot(_e345.xyz, -(_e347));
                let _e350 = angle;
                let _e352 = cone[3u];
                if (_e350 <= _e352) {
                    continue;
                }
                let _e355 = settings[0u];
                let _e357 = cone[3u];
                if (_e355 > _e357) {
                    let _e360 = cone[3u];
                    let _e362 = settings[0u];
                    let _e363 = angle;
                    let _e365 = attenuation;
                    attenuation = (_e365 * smoothstep(_e360, _e362, _e363));
                }
            }
            let _e367 = intensity;
            let _e370 = settings[2u];
            let _e372 = attenuation;
            let _e374 = (*ray);
            let _e375 = toward;
            let _e377 = (*g_1);
            param_17 = _e377;
            param_18 = dot(_e374, _e375);
            let _e378 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e380 = sum;
            sum = (_e380 + (((_e367.xyz * _e370) * _e372) * _e378));
            continue;
        } else {
            break;
        }
        continuing {
            let _e382 = k;
            k = (_e382 + 1i);
        }
    }
    let _e384 = sum;
    return _e384;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_6: ptr<function, vec3<f32>>, t_1: ptr<function, f32>, ray_1: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: f32;
    var param_21: vec2<i32>;
    var param_22: vec3<f32>;
    var param_23: f32;
    var lit: f32;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: f32;
    var param_28: vec4<f32>;
    var param_29: vec4<f32>;

    let _e178 = unnamed_1.fogData[5i];
    let _e184 = unnamed.weatherData[1i][2u];
    let _e187 = unnamed.weatherData[3i];
    sky = ((_e178.xyz * 3.1415927f) + (_e187.xyz * _e184));
    let _e194 = unnamed_1.fogData[4i][1u];
    if (_e194 > 0f) {
        let _e199 = unnamed_1.fogData[4i][1u];
        let _e201 = (*p_6);
        param_19 = _e201;
        let _e202 = (*t_1);
        param_20 = _e202;
        let _e203 = (*tile_1);
        param_21 = _e203;
        let _e204 = (*ray_1);
        param_22 = _e204;
        param_23 = 0f;
        let _e205 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e207 = sky;
        sky = (_e207 + (_e205 * (_e199 * 4f)));
    }
    let _e210 = (*l_1)[1u];
    lit = (0.5f * max(_e210, 0f));
    let _e213 = lit;
    if (_e213 > 0f) {
        let _e215 = (*p_6);
        param_24 = _e215;
        let _e216 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e217 = lit;
        lit = (_e217 * _e216);
    }
    let _e219 = (*clouds);
    let _e220 = lit;
    if (_e219 && (_e220 > 0f)) {
        let _e223 = (*p_6);
        param_25 = _e223;
        let _e224 = (*l_1);
        param_26 = _e224;
        let _e225 = (*time_2);
        param_27 = _e225;
        let _e228 = unnamed_1.fogData[6i];
        param_28 = _e228;
        let _e231 = unnamed_1.fogData[7i];
        param_29 = _e231;
        let _e232 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e233 = lit;
        lit = (_e233 * _e232);
    }
    let _e237 = unnamed.weatherData[20i];
    let _e239 = sky;
    let _e240 = (*sun);
    let _e241 = lit;
    let _e245 = unnamed_1.fogData[48i];
    return (_e237.xyz * (_e239 + (_e245.xyz * (_e240 * _e241))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e161 = unnamed.rainMap[2i][1u];
    side = i32(_e161);
    let _e163 = side;
    let _e165 = (*at);
    (*at) = (_e165 & vec2((_e163 - 1i)));
    let _e168 = (*layer_2);
    let _e169 = side;
    let _e175 = (*at)[0u];
    let _e180 = (*at)[1u];
    let _e182 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e168 * (_e169 >> u32(2i)))) + (_e175 >> u32(2i))), _e180), 0i);
    let _e184 = (*at)[0u];
    let _e185 = (_e184 & 3i);
    return select(select(select(_e182[0i], _e182[1i], (1i == _e185)), _e182[2i], (2i == _e185)), _e182[3i], (3i == _e185));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_7: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_2: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first_1: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f_1: vec2<f32>;
    var above: vec4<f32>;
    var param_30: vec2<i32>;
    var param_31: i32;
    var param_32: vec2<i32>;
    var param_33: i32;
    var param_34: vec2<i32>;
    var param_35: i32;
    var param_36: vec2<i32>;
    var param_37: i32;
    var covered: vec4<f32>;
    var phi_678_: bool;

    let _e176 = (*layer_3);
    if (_e176 == 0i) {
        let _e181 = unnamed.rainMap[2i][2u];
        local_2 = _e181;
    } else {
        let _e185 = unnamed.rainMap[2i][3u];
        local_2 = _e185;
    }
    let _e186 = local_2;
    if (_e186 < 0.5f) {
        return 0f;
    }
    let _e188 = (*layer_3);
    let _e191 = unnamed.rainMap[_e188];
    window = _e191;
    let _e192 = (*p_7);
    let _e194 = window;
    let _e197 = (*p_7)[1u];
    let _e203 = unnamed.rainMap[2i][0u];
    let _e206 = (*n_1);
    at_1 = ((((_e192.xz + (_e194.zw * _e197)) / vec2(_e203)) + (_e206.xz * 1.5f)) - vec2(0.5f));
    let _e213 = (*p_7)[1u];
    let _e217 = unnamed.rainMap[2i][0u];
    let _e220 = (*n_1)[1u];
    height = (_e213 + ((1.5f * _e217) * _e220));
    let _e223 = at_1;
    first_1 = floor(_e223);
    let _e225 = first_1;
    let _e226 = window;
    inside = (_e225 - _e226.xy);
    let _e229 = inside;
    let _e231 = any((_e229 < vec2<f32>(0f, 0f)));
    phi_678_ = _e231;
    if !(_e231) {
        let _e233 = inside;
        let _e237 = unnamed.rainMap[2i][1u];
        phi_678_ = any((_e233 >= vec2((_e237 - 1f))));
    }
    let _e243 = phi_678_;
    if _e243 {
        return 0f;
    }
    let _e244 = first_1;
    texel = vec2<i32>(_e244);
    let _e246 = at_1;
    let _e247 = first_1;
    f_1 = (_e246 - _e247);
    let _e249 = texel;
    param_30 = _e249;
    let _e250 = (*layer_3);
    param_31 = _e250;
    let _e251 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_30), (&param_31));
    let _e252 = texel;
    param_32 = (_e252 + vec2<i32>(1i, 0i));
    let _e254 = (*layer_3);
    param_33 = _e254;
    let _e255 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_32), (&param_33));
    let _e256 = texel;
    param_34 = (_e256 + vec2<i32>(0i, 1i));
    let _e258 = (*layer_3);
    param_35 = _e258;
    let _e259 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e260 = texel;
    param_36 = (_e260 + vec2<i32>(1i, 1i));
    let _e262 = (*layer_3);
    param_37 = _e262;
    let _e263 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    above = vec4<f32>(_e251, _e255, _e259, _e263);
    let _e265 = above;
    let _e266 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e265 > vec4(_e266)));
    let _e271 = covered[0u];
    let _e273 = covered[1u];
    let _e275 = f_1[0u];
    let _e278 = covered[2u];
    let _e280 = covered[3u];
    let _e282 = f_1[0u];
    let _e285 = f_1[1u];
    return mix(mix(_e271, _e273, _e275), mix(_e278, _e280, _e282), _e285);
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_2: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q_2: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e169 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e169);
    let _e173 = unnamed.weatherData[2i];
    let _e178 = unnamed.weatherData[3i][3u];
    slant = (_e173.xy / vec2(max(_e178, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e182 = i_2;
        if (_e182 < 8i) {
            let _e184 = i_2;
            let _e185 = count_2;
            if (_e184 >= _e185) {
                break;
            }
            let _e187 = i_2;
            let _e192 = unnamed.weatherData[(4i + (2i * _e187))];
            lo = _e192.xyz;
            let _e194 = i_2;
            let _e199 = unnamed.weatherData[(5i + (2i * _e194))];
            hi = _e199.xyz;
            let _e202 = lo[1u];
            let _e204 = (*p_8)[1u];
            h = (_e202 - _e204);
            let _e206 = h;
            if (_e206 < 0f) {
                continue;
            }
            let _e208 = (*p_8);
            let _e210 = slant;
            let _e211 = h;
            q_2 = (_e208.xz - (_e210 * _e211));
            let _e215 = q_2[0u];
            let _e217 = lo[0u];
            let _e220 = hi[0u];
            let _e222 = q_2[0u];
            let _e226 = q_2[1u];
            let _e228 = lo[2u];
            let _e231 = hi[2u];
            let _e233 = q_2[1u];
            inside_1 = min(min((_e215 - _e217), (_e220 - _e222)), min((_e226 - _e228), (_e231 - _e233)));
            let _e237 = h;
            edge = (0.08f + (0.03f * _e237));
            let _e240 = cover;
            let _e241 = edge;
            let _e243 = edge;
            let _e244 = inside_1;
            cover = max(_e240, smoothstep(-(_e241), _e243, _e244));
            continue;
        } else {
            break;
        }
        continuing {
            let _e247 = i_2;
            i_2 = (_e247 + 1i);
        }
    }
    let _e249 = cover;
    return _e249;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;

    let _e161 = (*p_9);
    param_38 = _e161;
    let _e162 = shelterCover_u0028_vf3_u003b((&param_38));
    let _e163 = (*p_9);
    param_39 = _e163;
    param_40 = vec3<f32>(0f, 1f, 0f);
    let _e164 = (*layer_4);
    param_41 = _e164;
    let _e165 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
    return max(_e162, _e165);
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
    var param_42: vec2<f32>;
    var cell: vec2<f32>;
    var param_43: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_44: vec2<f32>;
    var along: f32;
    var param_45: vec2<f32>;
    var a_1: f32;
    var param_46: vec2<f32>;
    var param_47: vec3<f32>;
    var param_48: i32;
    var param_49: vec3<f32>;
    var param_50: f32;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var param_54: vec2<i32>;
    var param_55: bool;
    var param_56: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_1: vec2<f32>;
    var param_57: vec2<f32>;
    var center: vec2<f32>;
    var param_58: vec2<f32>;
    var param_59: vec2<f32>;
    var param_60: vec2<f32>;
    var r: f32;
    var a_2: f32;
    var param_61: vec3<f32>;
    var param_62: i32;
    var param_63: vec3<f32>;
    var param_64: f32;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: f32;
    var param_68: vec2<i32>;
    var param_69: bool;
    var param_70: f32;
    var phi_1906_: bool;
    var phi_2050_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e231 = unnamed.weatherData[21i][0u];
    rain = _e231;
    let _e235 = unnamed.weatherData[21i][1u];
    snow = _e235;
    let _e236 = (*ray_2);
    let _e238 = (*ray_2);
    flat2_ = dot(_e236.xz, _e238.xz);
    let _e241 = rain;
    let _e242 = snow;
    let _e245 = flat2_;
    if (((_e241 + _e242) <= 0f) || (_e245 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e248 = flat2_;
    flatLength = sqrt(_e248);
    let _e251 = (*ray_2)[2u];
    let _e253 = (*ray_2)[0u];
    angle_1 = atan2(_e251, _e253);
    let _e256 = (*ray_2)[2u];
    let _e259 = (*ray_2)[0u];
    let _e261 = flatLength;
    tangent = (vec2<f32>(-(_e256), _e259) / vec2(_e261));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e264 = layer_5;
        if (_e264 < 6i) {
            let _e266 = layer_5;
            radius = (1.5f * exp2(f32(_e266)));
            let _e270 = radius;
            let _e271 = flatLength;
            t_2 = (_e270 / _e271);
            let _e273 = t_2;
            let _e274 = (*dist);
            if (_e273 >= _e274) {
                break;
            }
            let _e276 = (*eye);
            let _e277 = (*ray_2);
            let _e278 = t_2;
            p_10 = (_e276 + (_e277 * _e278));
            let _e281 = angle_1;
            let _e282 = radius;
            u = (_e281 * _e282);
            let _e284 = layer_5;
            seed = (f32(_e284) * 13.7f);
            let _e287 = covered_1;
            let _e289 = (*clearing);
            let _e291 = t_2;
            let _e292 = (*limit);
            seen = ((1f - _e287) * pow(max(_e289, 0.000001f), min((_e291 / _e292), 1f)));
            let _e297 = rain;
            if (_e297 > 0f) {
                let _e299 = radius;
                let _e301 = radius;
                around = floor(((6.2831855f * _e299) / (0.09f + (0.02f * _e301))));
                let _e306 = radius;
                let _e308 = around;
                width = ((6.2831855f * _e306) / _e308);
                let _e310 = u;
                let _e312 = p_10[1u];
                let _e315 = unnamed.weatherData[2i];
                let _e317 = tangent;
                let _e322 = width;
                x = ((_e310 + ((_e312 * dot(_e315.xy, _e317)) / 9f)) / _e322);
                let _e324 = x;
                let _e325 = floor(_e324);
                let _e326 = around;
                column = (_e325 - (floor((_e325 / _e326)) * _e326));
                let _e332 = p_10[1u];
                let _e333 = (*time_3);
                let _e337 = column;
                let _e338 = seed;
                param_42 = vec2<f32>(_e337, (_e338 + 5.3f));
                let _e341 = hash21_u0028_vf2_u003b((&param_42));
                y = (((_e332 + (9f * _e333)) / 1.2f) + _e341);
                let _e343 = column;
                let _e344 = y;
                let _e347 = seed;
                cell = (vec2<f32>(_e343, floor(_e344)) + vec2(_e347));
                let _e350 = cell;
                param_43 = _e350;
                let _e351 = hash21_u0028_vf2_u003b((&param_43));
                let _e352 = rain;
                if (_e351 < _e352) {
                    let _e354 = radius;
                    real = (0.0015f + (0.0005f * _e354));
                    let _e357 = real;
                    let _e358 = (*pixelAngle);
                    let _e359 = t_2;
                    let _e362 = width;
                    drawn = min(max(_e357, (_e358 * _e359)), (0.2f * _e362));
                    let _e365 = x;
                    let _e368 = cell;
                    param_44 = (_e368 + vec2(3.1f));
                    let _e371 = hash21_u0028_vf2_u003b((&param_44));
                    let _e375 = width;
                    let _e377 = drawn;
                    across = ((abs(((fract(_e365) - 0.2f) - (0.6f * _e371))) * _e375) / _e377);
                    let _e379 = y;
                    let _e381 = cell;
                    param_45 = (_e381 + vec2(7.7f));
                    let _e384 = hash21_u0028_vf2_u003b((&param_45));
                    along = (((fract(_e379) - (_e384 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e389 = across;
                    let _e392 = along;
                    let _e394 = along;
                    let _e399 = real;
                    let _e400 = drawn;
                    a_1 = ((max((1f - _e389), 0f) * clamp(((5f * _e392) * (1f - _e394)), 0f, 1f)) * min((_e399 / _e400), 1f));
                    let _e404 = cell;
                    param_46 = (_e404 + vec2(11.9f));
                    let _e407 = hash21_u0028_vf2_u003b((&param_46));
                    let _e410 = radius;
                    let _e412 = (*dist);
                    let _e413 = t_2;
                    let _e417 = a_1;
                    a_1 = (_e417 * ((0.3f * (0.5f + _e407)) * smoothstep(0f, (0.1f * _e410), (_e412 - _e413))));
                    let _e419 = a_1;
                    let _e420 = (_e419 > 0f);
                    phi_1906_ = _e420;
                    if _e420 {
                        let _e421 = p_10;
                        param_47 = _e421;
                        param_48 = 0i;
                        let _e422 = airCover_u0028_vf3_u003b_i1_u003b((&param_47), (&param_48));
                        phi_1906_ = (_e422 <= 0.5f);
                    }
                    let _e425 = phi_1906_;
                    if _e425 {
                        let _e426 = a_1;
                        let _e427 = seen;
                        let _e429 = p_10;
                        param_49 = _e429;
                        let _e430 = t_2;
                        param_50 = _e430;
                        let _e431 = (*ray_2);
                        param_51 = _e431;
                        let _e432 = (*l_2);
                        param_52 = _e432;
                        let _e433 = (*time_3);
                        param_53 = _e433;
                        let _e434 = (*tile_2);
                        param_54 = _e434;
                        let _e435 = (*clouds_1);
                        param_55 = _e435;
                        param_56 = 0.6f;
                        let _e436 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e438 = (*glow);
                        (*glow) = (_e438 + (_e436 * (_e426 * _e427)));
                    }
                }
            }
            let _e440 = snow;
            let _e442 = layer_5;
            if ((_e440 > 0f) && (_e442 < 4i)) {
                fall = 1.4f;
                let _e445 = u;
                let _e447 = p_10[1u];
                let _e450 = unnamed.weatherData[2i];
                let _e452 = tangent;
                let _e455 = fall;
                x_1 = (_e445 + ((_e447 * dot(_e450.xy, _e452)) / _e455));
                let _e459 = p_10[1u];
                let _e460 = fall;
                let _e461 = (*time_3);
                y_1 = (_e459 + (_e460 * _e461));
                let _e464 = x_1;
                let _e465 = y_1;
                let _e470 = seed;
                cell_1 = ((floor((vec2<f32>(_e464, _e465) / vec2(0.35f))) + vec2(_e470)) + vec2(41f));
                let _e475 = cell_1;
                param_57 = _e475;
                let _e476 = hash21_u0028_vf2_u003b((&param_57));
                let _e477 = snow;
                if (_e476 < _e477) {
                    let _e479 = x_1;
                    let _e480 = y_1;
                    let _e487 = cell_1;
                    param_58 = (_e487 + vec2(1.3f));
                    let _e490 = hash21_u0028_vf2_u003b((&param_58));
                    let _e491 = cell_1;
                    param_59 = (_e491 + vec2(9.1f));
                    let _e494 = hash21_u0028_vf2_u003b((&param_59));
                    center = (((floor((vec2<f32>(_e479, _e480) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e490, _e494) * 0.6f)) * 0.35f);
                    let _e499 = (*time_3);
                    let _e501 = cell_1;
                    param_60 = (_e501 + vec2(4.4f));
                    let _e504 = hash21_u0028_vf2_u003b((&param_60));
                    let _e510 = center[0u];
                    center[0u] = (_e510 + (0.06f * sin(((_e499 * 1.7f) + (6.28f * _e504)))));
                    let _e513 = x_1;
                    let _e514 = y_1;
                    let _e516 = center;
                    let _e519 = radius;
                    r = (length((vec2<f32>(_e513, _e514) - _e516)) / (0.012f + (0.004f * _e519)));
                    let _e523 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e523)) * 0.85f);
                    let _e527 = a_2;
                    let _e528 = (_e527 > 0f);
                    phi_2050_ = _e528;
                    if _e528 {
                        let _e529 = p_10;
                        param_61 = _e529;
                        param_62 = 1i;
                        let _e530 = airCover_u0028_vf3_u003b_i1_u003b((&param_61), (&param_62));
                        phi_2050_ = (_e530 <= 0.5f);
                    }
                    let _e533 = phi_2050_;
                    if _e533 {
                        let _e534 = a_2;
                        let _e535 = covered_1;
                        let _e539 = p_10;
                        param_63 = _e539;
                        let _e540 = t_2;
                        param_64 = _e540;
                        let _e541 = (*ray_2);
                        param_65 = _e541;
                        let _e542 = (*l_2);
                        param_66 = _e542;
                        let _e543 = (*time_3);
                        param_67 = _e543;
                        let _e544 = (*tile_2);
                        param_68 = _e544;
                        let _e545 = (*clouds_1);
                        param_69 = _e545;
                        param_70 = 1f;
                        let _e546 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                        let _e548 = sum_1;
                        sum_1 = (_e548 + (_e546 * ((_e534 * (1f - _e535)) * 0.9f)));
                        let _e550 = a_2;
                        let _e551 = covered_1;
                        let _e554 = covered_1;
                        covered_1 = (_e554 + (_e550 * (1f - _e551)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e556 = layer_5;
            layer_5 = (_e556 + 1i);
        }
    }
    let _e558 = sum_1;
    let _e559 = covered_1;
    return vec4<f32>(_e558.x, _e558.y, _e558.z, _e559);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e156 = (*h_1);
    let _e158 = (*h_1);
    return (smoothstep(0f, 0.25f, _e156) * smoothstep(1f, 0.55f, _e158));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_3: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e157 = (*v);
    let _e158 = (*q_3);
    let _e160 = (*q_3);
    let _e162 = (*v);
    let _e165 = (*q_3)[3u];
    let _e166 = (*v);
    return (_e157 + (cross(_e158.xyz, (cross(_e160.xyz, _e162) + (_e166 * _e165))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_1: ptr<function, i32>, p_11: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion_2: vec4<f32>;
    var box: vec4<f32>;
    var local_3: vec3<f32>;
    var r2_1: f32;
    var density: f32;
    var inside_2: vec3<f32>;
    var param_71: vec4<f32>;
    var param_72: vec3<f32>;
    var edge_1: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_73: vec2<f32>;
    var param_74: vec2<f32>;

    let _e172 = (*v_1);
    let _e178 = unnamed_1.fogData[((8i + (5i * _e172)) + 0i)];
    sphere = _e178;
    let _e179 = (*v_1);
    let _e185 = unnamed_1.fogData[((8i + (5i * _e179)) + 2i)];
    motion_2 = _e185;
    let _e186 = (*v_1);
    let _e192 = unnamed_1.fogData[((8i + (5i * _e186)) + 4i)];
    box = _e192;
    let _e193 = (*p_11);
    let _e194 = sphere;
    local_3 = (_e193 - _e194.xyz);
    let _e197 = local_3;
    let _e198 = local_3;
    let _e201 = sphere[3u];
    let _e203 = sphere[3u];
    r2_1 = (dot(_e197, _e198) / (_e201 * _e203));
    let _e206 = (*v_1);
    let _e213 = unnamed_1.fogData[((8i + (5i * _e206)) + 1i)][3u];
    density = _e213;
    let _e214 = r2_1;
    let _e216 = density;
    if ((_e214 >= 1f) || (_e216 <= 0f)) {
        return 0f;
    }
    let _e220 = box[0u];
    if (_e220 > 0f) {
        let _e222 = box;
        let _e224 = (*v_1);
        let _e230 = unnamed_1.fogData[((8i + (5i * _e224)) + 3i)];
        param_71 = _e230;
        let _e231 = local_3;
        param_72 = _e231;
        let _e232 = turn_u0028_vf4_u003b_vf3_u003b((&param_71), (&param_72));
        inside_2 = (_e222.xyz - abs(_e232));
        let _e235 = inside_2;
        if any((_e235 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e238 = box;
        let _e241 = box[3u];
        let _e246 = inside_2;
        edge_1 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e238.xyz, vec3(_e241)), vec3(0.000001f)), _e246);
        let _e249 = edge_1[0u];
        let _e251 = edge_1[1u];
        let _e254 = edge_1[2u];
        let _e256 = density;
        density = (_e256 * ((_e249 * _e251) * _e254));
    } else {
        let _e258 = r2_1;
        let _e260 = r2_1;
        let _e263 = density;
        density = (_e263 * ((1f - _e258) * (1f - _e260)));
    }
    let _e266 = motion_2[3u];
    if (_e266 > 0f) {
        let _e268 = local_3;
        let _e269 = motion_2;
        let _e271 = (*time_4);
        let _e275 = sphere[3u];
        w = ((_e268 - (_e269.xyz * _e271)) * (3f / _e275));
        let _e278 = w;
        param_73 = (_e278.xz + vec2(1.7f));
        let _e282 = noise2_u0028_vf2_u003b((&param_73));
        let _e283 = w;
        param_74 = ((_e283.xy * 1.3f) + vec2(4.1f));
        let _e288 = noise2_u0028_vf2_u003b((&param_74));
        billow = (0.5f * (_e282 + _e288));
        let _e291 = billow;
        let _e295 = motion_2[3u];
        let _e297 = density;
        density = (_e297 * mix(1f, (0.3f + (1.4f * _e291)), _e295));
    }
    let _e299 = density;
    return _e299;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, eye_1: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size: vec3<f32>;
    var from_: vec3<f32>;
    var param_75: vec4<f32>;
    var param_76: vec3<f32>;
    var along_1: vec3<f32>;
    var param_77: vec4<f32>;
    var param_78: vec3<f32>;
    var a_3: vec3<f32>;
    var b: vec3<f32>;
    var near: vec3<f32>;
    var far: vec3<f32>;

    let _e170 = (*v_2);
    let _e176 = unnamed_1.fogData[((8i + (5i * _e170)) + 4i)];
    size = _e176.xyz;
    let _e178 = (*v_2);
    let _e182 = (*eye_1);
    let _e183 = (*v_2);
    let _e189 = unnamed_1.fogData[((8i + (5i * _e183)) + 0i)];
    let _e194 = unnamed_1.fogData[((8i + (5i * _e178)) + 3i)];
    param_75 = _e194;
    param_76 = (_e182 - _e189.xyz);
    let _e195 = turn_u0028_vf4_u003b_vf3_u003b((&param_75), (&param_76));
    from_ = _e195;
    let _e196 = (*v_2);
    let _e202 = unnamed_1.fogData[((8i + (5i * _e196)) + 3i)];
    param_77 = _e202;
    let _e203 = (*ray_3);
    param_78 = _e203;
    let _e204 = turn_u0028_vf4_u003b_vf3_u003b((&param_77), (&param_78));
    along_1 = _e204;
    let _e205 = along_1;
    let _e206 = along_1;
    along_1 = select(_e205, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e206) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e210 = size;
    let _e212 = from_;
    let _e214 = along_1;
    a_3 = ((-(_e210) - _e212) / _e214);
    let _e216 = size;
    let _e217 = from_;
    let _e219 = along_1;
    b = ((_e216 - _e217) / _e219);
    let _e221 = a_3;
    let _e222 = b;
    near = min(_e221, _e222);
    let _e224 = a_3;
    let _e225 = b;
    far = max(_e224, _e225);
    let _e228 = near[0u];
    let _e230 = near[1u];
    let _e233 = near[2u];
    let _e237 = far[0u];
    let _e239 = far[1u];
    let _e242 = far[2u];
    let _e243 = (*limit_1);
    return vec2<f32>(max(max(_e228, _e230), max(_e233, 0f)), min(min(_e237, _e239), min(_e242, _e243)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_2: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span: vec2<f32>;
    var v_3: i32;
    var part: vec2<f32>;
    var param_79: i32;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: f32;

    let _e166 = (*limit_2);
    span = vec2<f32>(_e166, 0f);
    v_3 = 0i;
    loop {
        let _e168 = v_3;
        if (_e168 < 8i) {
            let _e170 = v_3;
            let _e171 = (*volumes);
            if (_e170 >= _e171) {
                break;
            }
            let _e173 = v_3;
            let _e180 = unnamed_1.fogData[((8i + (5i * _e173)) + 4i)][0u];
            if (_e180 <= 0f) {
                continue;
            }
            let _e182 = v_3;
            param_79 = _e182;
            let _e183 = (*eye_2);
            param_80 = _e183;
            let _e184 = (*ray_4);
            param_81 = _e184;
            let _e185 = (*limit_2);
            param_82 = _e185;
            let _e186 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_79), (&param_80), (&param_81), (&param_82));
            part = _e186;
            let _e188 = part[1u];
            let _e190 = part[0u];
            if (_e188 > _e190) {
                let _e193 = span[0u];
                let _e195 = part[0u];
                let _e198 = span[1u];
                let _e200 = part[1u];
                span = vec2<f32>(min(_e193, _e195), max(_e198, _e200));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e203 = v_3;
            v_3 = (_e203 + 1i);
        }
    }
    let _e205 = span;
    return _e205;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_3: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_1: f32;
    var from_1: f32;
    var rise: f32;
    var to: f32;
    var a_4: f32;
    var local_4: f32;
    var b_1: f32;
    var local_5: f32;

    let _e169 = unnamed_1.fogData[3i][1u];
    k_1 = _e169;
    let _e171 = (*eye_3)[1u];
    let _e175 = unnamed_1.fogData[3i][0u];
    from_1 = (_e171 - _e175);
    let _e178 = (*ray_5)[1u];
    let _e179 = (*t_3);
    rise = (_e178 * _e179);
    let _e181 = from_1;
    let _e182 = rise;
    to = (_e181 + _e182);
    let _e184 = rise;
    let _e186 = k_1;
    if ((abs(_e184) * _e186) < 0.01f) {
        let _e192 = unnamed_1.fogData[2i][3u];
        let _e193 = k_1;
        let _e195 = from_1;
        let _e196 = rise;
        let _e203 = (*t_3);
        return ((_e192 * exp((-(_e193) * max((_e195 + (0.5f * _e196)), 0f)))) * _e203);
    }
    let _e205 = from_1;
    if (_e205 > 0f) {
        let _e207 = k_1;
        let _e209 = from_1;
        let _e213 = k_1;
        local_4 = ((1f - exp((-(_e207) * _e209))) / _e213);
    } else {
        let _e215 = from_1;
        local_4 = _e215;
    }
    let _e216 = local_4;
    a_4 = _e216;
    let _e217 = to;
    if (_e217 > 0f) {
        let _e219 = k_1;
        let _e221 = to;
        let _e225 = k_1;
        local_5 = ((1f - exp((-(_e219) * _e221))) / _e225);
    } else {
        let _e227 = to;
        local_5 = _e227;
    }
    let _e228 = local_5;
    b_1 = _e228;
    let _e232 = unnamed_1.fogData[2i][3u];
    let _e233 = b_1;
    let _e234 = a_4;
    let _e238 = (*ray_5)[1u];
    return ((_e232 * (_e233 - _e234)) / _e238);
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
    var local_6: vec2<f32>;
    var local_7: vec2<f32>;

    let _e173 = (*axis);
    let _e174 = (*ray_6);
    along_2 = dot(_e173, _e174);
    let _e176 = (*axis);
    let _e177 = (*from_2);
    start = dot(_e176, _e177);
    let _e179 = (*cosine);
    let _e180 = (*cosine);
    c2_ = (_e179 * _e180);
    let _e182 = along_2;
    let _e183 = along_2;
    let _e185 = c2_;
    a_5 = ((_e182 * _e183) - _e185);
    let _e187 = along_2;
    let _e188 = start;
    let _e190 = c2_;
    let _e191 = (*ray_6);
    let _e192 = (*from_2);
    b_2 = ((_e187 * _e188) - (_e190 * dot(_e191, _e192)));
    let _e196 = start;
    let _e197 = start;
    let _e199 = c2_;
    let _e200 = (*from_2);
    let _e201 = (*from_2);
    c_4 = ((_e196 * _e197) - (_e199 * dot(_e200, _e201)));
    let _e205 = a_5;
    if (abs(_e205) < 0.00001f) {
        let _e208 = a_5;
        a_5 = select(0.00001f, -0.00001f, (_e208 < 0f));
    }
    let _e211 = b_2;
    let _e212 = b_2;
    let _e214 = a_5;
    let _e215 = c_4;
    root = ((_e211 * _e212) - (_e214 * _e215));
    let _e218 = root;
    if (_e218 <= 0f) {
        let _e220 = a_5;
        let _e222 = (*span_1);
        return select(_e222, vec2<f32>(1f, 0f), vec2((_e220 < 0f)));
    }
    let _e225 = root;
    root = sqrt(_e225);
    let _e227 = b_2;
    let _e229 = root;
    let _e231 = a_5;
    first_2 = ((-(_e227) - _e229) / _e231);
    let _e233 = b_2;
    let _e235 = root;
    let _e237 = a_5;
    second = ((-(_e233) + _e235) / _e237);
    let _e239 = first_2;
    let _e240 = second;
    lo_1 = min(_e239, _e240);
    let _e242 = first_2;
    let _e243 = second;
    hi_1 = max(_e242, _e243);
    let _e245 = a_5;
    if (_e245 < 0f) {
        let _e247 = start;
        let _e248 = along_2;
        let _e250 = lo_1;
        let _e251 = hi_1;
        if ((_e247 + ((_e248 * 0.5f) * (_e250 + _e251))) > 0f) {
            let _e257 = (*span_1)[0u];
            let _e258 = lo_1;
            let _e261 = (*span_1)[1u];
            let _e262 = hi_1;
            local_6 = vec2<f32>(max(_e257, _e258), min(_e261, _e262));
        } else {
            local_6 = vec2<f32>(1f, 0f);
        }
        let _e265 = local_6;
        return _e265;
    }
    let _e266 = along_2;
    if (_e266 > 0f) {
        let _e269 = (*span_1)[0u];
        let _e270 = hi_1;
        let _e273 = (*span_1)[1u];
        local_7 = vec2<f32>(max(_e269, _e270), _e273);
    } else {
        let _e276 = (*span_1)[0u];
        let _e278 = (*span_1)[1u];
        let _e279 = lo_1;
        local_7 = vec2<f32>(_e276, min(_e278, _e279));
    }
    let _e282 = local_7;
    return _e282;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf4_u003b_vf4_u003b(eye_4: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_2: f32;
    var k_2: f32;
    var low: f32;
    var below: f32;
    var local_8: f32;
    var sum_2: vec3<f32>;
    var few: bool;
    var slice_1: i32;
    var local_9: i32;
    var first_3: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_83: i32;
    var entry_1: vec2<f32>;
    var local_10: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_3: i32;
    var local_11: i32;
    var param_84: i32;
    var source_1: vec4<f32>;
    var param_85: i32;
    var from_3: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach: f32;
    var span_2: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_12: i32;
    var settings_1: vec4<f32>;
    var param_86: i32;
    var intensity_1: vec4<f32>;
    var param_87: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var param_88: i32;
    var param_89: vec2<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var param_93: f32;
    var h_2: f32;
    var a_6: f32;
    var b_3: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var n_2: i32;
    var side_1: f32;
    var local_13: f32;
    var local_14: f32;
    var local_15: f32;
    var local_16: f32;
    var x_2: f32;
    var t_4: f32;
    var d2_1: f32;
    var ratio_1: f32;
    var cosine_1: f32;
    var p_12: vec3<f32>;
    var light: f32;
    var angle_2: f32;
    var local_17: f32;
    var high: f32;
    var thin: f32;
    var fog: f32;
    var depth_2: f32;
    var local_18: f32;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: f32;
    var local_19: f32;
    var param_97: vec3<f32>;
    var param_98: i32;
    var param_99: vec3<f32>;
    var param_100: i32;
    var eighth: f32;
    var part_1: i32;
    var before: f32;
    var local_20: f32;
    var local_21: f32;
    var after: f32;
    var local_22: f32;
    var thicker: f32;
    var indexable: array<f32, 5>;
    var param_101: f32;
    var param_102: f32;
    var phi_2425_: bool;

    let _e256 = unnamed.localLights[1i];
    grid_1 = _e256;
    let _e259 = unnamed.localLights[2i];
    slices_1 = _e259;
    let _e263 = unnamed_1.fogData[3i][2u];
    g_2 = _e263;
    let _e267 = unnamed_1.fogData[3i][1u];
    k_2 = _e267;
    let _e269 = (*eye_4)[1u];
    let _e273 = unnamed_1.fogData[3i][0u];
    low = (_e269 - _e273);
    let _e275 = low;
    if (_e275 > 0f) {
        let _e277 = k_2;
        let _e279 = low;
        let _e283 = k_2;
        local_8 = ((1f - exp((-(_e277) * _e279))) / _e283);
    } else {
        let _e285 = low;
        local_8 = _e285;
    }
    let _e286 = local_8;
    below = _e286;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e290 = unnamed.localLights[0i][0u];
    few = (_e290 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e292 = slice_1;
        let _e293 = few;
        if _e293 {
            local_9 = 1i;
        } else {
            let _e295 = grid_1[2u];
            local_9 = i32(_e295);
        }
        let _e297 = local_9;
        if (_e292 < _e297) {
            first_3 = 0i;
            let _e302 = unnamed.localLights[0i][0u];
            count_3 = i32(_e302);
            let _e304 = few;
            if !(_e304) {
                let _e306 = slice_1;
                let _e307 = (_e306 > 0i);
                phi_2425_ = _e307;
                if _e307 {
                    let _e309 = slices_1[0u];
                    let _e310 = slice_1;
                    let _e313 = slices_1[1u];
                    let _e317 = (*limit_3);
                    phi_2425_ = ((_e309 * exp((f32(_e310) / _e313))) > _e317);
                }
                let _e320 = phi_2425_;
                if _e320 {
                    break;
                }
                let _e321 = slice_1;
                let _e323 = grid_1[1u];
                let _e327 = (*tile_3)[1u];
                let _e330 = grid_1[0u];
                let _e334 = (*tile_3)[0u];
                cluster_1 = ((((_e321 * i32(_e323)) + _e327) * i32(_e330)) + _e334);
                let _e337 = grid_1[3u];
                let _e339 = cluster_1;
                param_83 = (i32(_e337) + (_e339 / 2i));
                let _e342 = lightTexel_u0028_i1_u003b((&param_83));
                ranges_1 = _e342;
                let _e343 = cluster_1;
                if ((_e343 & 1i) == 0i) {
                    let _e346 = ranges_1;
                    local_10 = _e346.xy;
                } else {
                    let _e348 = ranges_1;
                    local_10 = _e348.zw;
                }
                let _e350 = local_10;
                entry_1 = _e350;
                let _e352 = entry_1[0u];
                first_3 = i32(_e352);
                let _e355 = entry_1[1u];
                count_3 = i32(_e355);
            }
            m = 0i;
            loop {
                let _e357 = m;
                let _e358 = count_3;
                if (_e357 < _e358) {
                    let _e360 = first_3;
                    let _e361 = m;
                    item_1 = (_e360 + _e361);
                    let _e363 = few;
                    if _e363 {
                        let _e364 = item_1;
                        local_11 = _e364;
                    } else {
                        let _e366 = slices_1[2u];
                        let _e368 = item_1;
                        param_84 = (i32(_e366) + (_e368 / 4i));
                        let _e371 = lightTexel_u0028_i1_u003b((&param_84));
                        let _e372 = item_1;
                        let _e373 = (_e372 & 3i);
                        local_11 = i32(select(select(select(_e371[0i], _e371[1i], (1i == _e373)), _e371[2i], (2i == _e373)), _e371[3i], (3i == _e373)));
                    }
                    let _e389 = local_11;
                    i_3 = _e389;
                    let _e390 = i_3;
                    param_85 = (4i * _e390);
                    let _e392 = lightTexel_u0028_i1_u003b((&param_85));
                    source_1 = _e392;
                    let _e393 = (*eye_4);
                    let _e394 = source_1;
                    from_3 = (_e393 - _e394.xyz);
                    let _e397 = from_3;
                    let _e398 = (*ray_7);
                    middle = -(dot(_e397, _e398));
                    let _e402 = source_1[3u];
                    let _e404 = source_1[3u];
                    r2_2 = (_e402 * _e404);
                    let _e406 = from_3;
                    let _e407 = from_3;
                    let _e409 = middle;
                    let _e410 = middle;
                    near2_ = max((dot(_e406, _e407) - (_e409 * _e410)), 0f);
                    let _e414 = near2_;
                    let _e415 = r2_2;
                    if (_e414 >= _e415) {
                        continue;
                    }
                    let _e417 = r2_2;
                    let _e418 = near2_;
                    reach = sqrt((_e417 - _e418));
                    let _e421 = middle;
                    let _e422 = reach;
                    let _e425 = middle;
                    let _e426 = reach;
                    let _e428 = (*limit_3);
                    span_2 = vec2<f32>(max((_e421 - _e422), 0f), min((_e425 + _e426), _e428));
                    let _e432 = span_2[1u];
                    let _e434 = span_2[0u];
                    if (_e432 <= _e434) {
                        continue;
                    }
                    let _e436 = few;
                    if !(_e436) {
                        let _e439 = span_2[0u];
                        let _e441 = span_2[1u];
                        enter = mix(_e439, _e441, 0.001f);
                        let _e443 = enter;
                        let _e445 = slices_1[0u];
                        if (_e443 <= _e445) {
                            local_12 = 0i;
                        } else {
                            let _e447 = enter;
                            let _e449 = slices_1[0u];
                            let _e453 = slices_1[1u];
                            local_12 = i32(floor((log((_e447 / _e449)) * _e453)));
                        }
                        let _e457 = local_12;
                        home = _e457;
                        let _e458 = home;
                        let _e459 = slice_1;
                        if (_e458 != _e459) {
                            continue;
                        }
                    }
                    let _e461 = i_3;
                    param_86 = ((4i * _e461) + 3i);
                    let _e464 = lightTexel_u0028_i1_u003b((&param_86));
                    settings_1 = _e464;
                    let _e465 = i_3;
                    param_87 = ((4i * _e465) + 1i);
                    let _e468 = lightTexel_u0028_i1_u003b((&param_87));
                    intensity_1 = _e468;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e470 = settings_1[2u];
                    if (_e470 <= 0f) {
                        continue;
                    }
                    let _e473 = intensity_1[3u];
                    spot = (_e473 > 0.5f);
                    let _e475 = spot;
                    if _e475 {
                        let _e476 = i_3;
                        param_88 = ((4i * _e476) + 2i);
                        let _e479 = lightTexel_u0028_i1_u003b((&param_88));
                        cone_1 = _e479;
                        let _e481 = cone_1[3u];
                        if (_e481 > 0f) {
                            let _e483 = span_2;
                            param_89 = _e483;
                            let _e484 = from_3;
                            param_90 = _e484;
                            let _e485 = (*ray_7);
                            param_91 = _e485;
                            let _e486 = cone_1;
                            param_92 = _e486.xyz;
                            let _e489 = cone_1[3u];
                            param_93 = _e489;
                            let _e490 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_89), (&param_90), (&param_91), (&param_92), (&param_93));
                            span_2 = _e490;
                        }
                        let _e492 = span_2[1u];
                        let _e494 = span_2[0u];
                        if (_e492 <= _e494) {
                            continue;
                        }
                    }
                    let _e496 = near2_;
                    h_2 = max(sqrt(_e496), 0.1f);
                    let _e500 = span_2[0u];
                    let _e501 = middle;
                    let _e503 = h_2;
                    a_6 = atan(((_e500 - _e501) / _e503));
                    let _e507 = span_2[1u];
                    let _e508 = middle;
                    let _e510 = h_2;
                    b_3 = atan(((_e507 - _e508) / _e510));
                    let _e513 = a_6;
                    let _e514 = b_3;
                    center_1 = tan((0.5f * (_e513 + _e514)));
                    let _e518 = b_3;
                    let _e519 = a_6;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e518 - _e519))));
                    total = 0f;
                    n_2 = 0i;
                    loop {
                        let _e524 = n_2;
                        if (_e524 < 5i) {
                            let _e526 = n_2;
                            if (_e526 == 2i) {
                                local_13 = 0f;
                            } else {
                                let _e528 = n_2;
                                if (_e528 == 0i) {
                                    let _e531 = sides[1u];
                                    local_14 = -(_e531);
                                } else {
                                    let _e533 = n_2;
                                    if (_e533 == 1i) {
                                        let _e536 = sides[0u];
                                        local_15 = -(_e536);
                                    } else {
                                        let _e538 = n_2;
                                        if (_e538 == 3i) {
                                            let _e541 = sides[0u];
                                            local_16 = _e541;
                                        } else {
                                            let _e543 = sides[1u];
                                            local_16 = _e543;
                                        }
                                        let _e544 = local_16;
                                        local_15 = _e544;
                                    }
                                    let _e545 = local_15;
                                    local_14 = _e545;
                                }
                                let _e546 = local_14;
                                local_13 = _e546;
                            }
                            let _e547 = local_13;
                            side_1 = _e547;
                            let _e548 = h_2;
                            let _e549 = center_1;
                            let _e550 = side_1;
                            let _e553 = center_1;
                            let _e554 = side_1;
                            x_2 = ((_e548 * (_e549 + _e550)) / (1f - (_e553 * _e554)));
                            let _e558 = middle;
                            let _e559 = x_2;
                            t_4 = (_e558 + _e559);
                            let _e561 = near2_;
                            let _e562 = x_2;
                            let _e563 = x_2;
                            d2_1 = max((_e561 + (_e562 * _e563)), 0.00000001f);
                            let _e567 = d2_1;
                            let _e568 = r2_2;
                            ratio_1 = min((_e567 / _e568), 1f);
                            let _e571 = x_2;
                            let _e573 = d2_1;
                            cosine_1 = (-(_e571) * inverseSqrt(_e573));
                            let _e576 = (*eye_4);
                            let _e577 = (*ray_7);
                            let _e578 = t_4;
                            p_12 = (_e576 + (_e577 * _e578));
                            let _e581 = ratio_1;
                            let _e582 = ratio_1;
                            let _e585 = ratio_1;
                            let _e586 = ratio_1;
                            let _e590 = h_2;
                            let _e591 = h_2;
                            let _e593 = x_2;
                            let _e594 = x_2;
                            let _e598 = h_2;
                            let _e599 = d2_1;
                            light = ((((1f - (_e581 * _e582)) * (1f - (_e585 * _e586))) * ((_e590 * _e591) + (_e593 * _e594))) / (_e598 * max(_e599, 0.01f)));
                            let _e603 = spot;
                            if _e603 {
                                let _e604 = cone_1;
                                let _e606 = p_12;
                                let _e607 = source_1;
                                let _e611 = d2_1;
                                angle_2 = (dot(_e604.xyz, (_e606 - _e607.xyz)) * inverseSqrt(_e611));
                                let _e615 = settings_1[0u];
                                let _e617 = cone_1[3u];
                                if (_e615 > _e617) {
                                    let _e620 = cone_1[3u];
                                    let _e622 = settings_1[0u];
                                    let _e623 = angle_2;
                                    local_17 = smoothstep(_e620, _e622, _e623);
                                } else {
                                    let _e626 = cone_1[3u];
                                    let _e627 = angle_2;
                                    local_17 = step(_e626, _e627);
                                }
                                let _e629 = local_17;
                                let _e630 = light;
                                light = (_e630 * _e629);
                            }
                            let _e633 = p_12[1u];
                            let _e637 = unnamed_1.fogData[3i][0u];
                            high = (_e633 - _e637);
                            let _e639 = k_2;
                            let _e641 = high;
                            thin = exp((-(_e639) * max(_e641, 0f)));
                            let _e648 = unnamed_1.fogData[2i][3u];
                            let _e649 = thin;
                            fog = (_e648 * _e649);
                            let _e651 = high;
                            let _e652 = low;
                            let _e655 = k_2;
                            if ((abs((_e651 - _e652)) * _e655) < 0.01f) {
                                let _e658 = (*eye_4);
                                param_94 = _e658;
                                let _e659 = (*ray_7);
                                param_95 = _e659;
                                let _e660 = t_4;
                                param_96 = _e660;
                                let _e661 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_94), (&param_95), (&param_96));
                                local_18 = _e661;
                            } else {
                                let _e665 = unnamed_1.fogData[2i][3u];
                                let _e666 = high;
                                if (_e666 > 0f) {
                                    let _e668 = thin;
                                    let _e670 = k_2;
                                    local_19 = ((1f - _e668) / _e670);
                                } else {
                                    let _e672 = high;
                                    local_19 = _e672;
                                }
                                let _e673 = local_19;
                                let _e674 = below;
                                let _e678 = (*ray_7)[1u];
                                local_18 = ((_e665 * (_e673 - _e674)) / _e678);
                            }
                            let _e680 = local_18;
                            depth_2 = _e680;
                            let _e681 = (*rainHaze);
                            if (_e681 > 0f) {
                                let _e683 = (*rainHaze);
                                let _e684 = p_12;
                                param_97 = _e684;
                                param_98 = 0i;
                                let _e685 = airCover_u0028_vf3_u003b_i1_u003b((&param_97), (&param_98));
                                let _e688 = fog;
                                fog = (_e688 + (_e683 * (1f - _e685)));
                            }
                            let _e690 = (*snowHaze);
                            if (_e690 > 0f) {
                                let _e692 = (*snowHaze);
                                let _e693 = p_12;
                                param_99 = _e693;
                                param_100 = 1i;
                                let _e694 = airCover_u0028_vf3_u003b_i1_u003b((&param_99), (&param_100));
                                let _e697 = fog;
                                fog = (_e697 + (_e692 * (1f - _e694)));
                            }
                            let _e699 = t_4;
                            let _e701 = (*limit_3);
                            eighth = clamp(((8f * _e699) / _e701), 0f, 7.999f);
                            let _e704 = eighth;
                            part_1 = i32(_e704);
                            let _e706 = part_1;
                            if (_e706 == 0i) {
                                local_20 = 0f;
                            } else {
                                let _e708 = part_1;
                                if (_e708 <= 4i) {
                                    let _e710 = part_1;
                                    let _e713 = (*early)[(_e710 - 1i)];
                                    local_21 = _e713;
                                } else {
                                    let _e714 = part_1;
                                    let _e717 = (*late)[(_e714 - 5i)];
                                    local_21 = _e717;
                                }
                                let _e718 = local_21;
                                local_20 = _e718;
                            }
                            let _e719 = local_20;
                            before = _e719;
                            let _e720 = part_1;
                            if (_e720 < 4i) {
                                let _e722 = part_1;
                                let _e724 = (*early)[_e722];
                                local_22 = _e724;
                            } else {
                                let _e725 = part_1;
                                let _e728 = (*late)[(_e725 - 4i)];
                                local_22 = _e728;
                            }
                            let _e729 = local_22;
                            after = _e729;
                            let _e730 = before;
                            let _e731 = after;
                            let _e732 = eighth;
                            thicker = mix(_e730, _e731, fract(_e732));
                            let _e735 = n_2;
                            indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                            let _e737 = indexable[_e735];
                            let _e738 = light;
                            let _e740 = fog;
                            let _e742 = depth_2;
                            let _e744 = thicker;
                            let _e748 = g_2;
                            param_101 = _e748;
                            let _e749 = cosine_1;
                            param_102 = _e749;
                            let _e750 = phase_u0028_f1_u003b_f1_u003b((&param_101), (&param_102));
                            let _e752 = total;
                            total = (_e752 + ((((_e737 * _e738) * _e740) * exp((-(_e742) - _e744))) * _e750));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e754 = n_2;
                            n_2 = (_e754 + 1i);
                        }
                    }
                    let _e756 = intensity_1;
                    let _e759 = settings_1[2u];
                    let _e761 = total;
                    let _e764 = b_3;
                    let _e765 = a_6;
                    let _e768 = sum_2;
                    sum_2 = (_e768 + ((((_e756.xyz * _e759) * _e761) * 0.5f) * (_e764 - _e765)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e770 = m;
                    m = (_e770 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e772 = slice_1;
            slice_1 = (_e772 + 1i);
        }
    }
    let _e777 = unnamed_1.fogData[4i][1u];
    let _e780 = unnamed_1.fogData[2i];
    let _e783 = sum_2;
    return ((_e780.xyz * _e777) * _e783);
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>, offset: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_5: f32;
    var g_3: f32;
    var steps: i32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_23: f32;
    var param_103: f32;
    var param_104: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var covered_2: bool;
    var haze: f32;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: f32;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var param_111: vec2<i32>;
    var param_112: f32;
    var param_113: f32;
    var param_114: vec4<f32>;
    var param_115: vec4<f32>;
    var span_3: vec2<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: f32;
    var param_119: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_24: f32;
    var enter_1: f32;
    var local_25: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_3: i32;
    var share: f32;
    var t_5: f32;
    var dt: f32;
    var within: bool;
    var local_26: f32;
    var p_13: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var param_120: vec3<f32>;
    var param_121: i32;
    var param_122: vec3<f32>;
    var param_123: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_4: i32;
    var density_1: f32;
    var param_124: i32;
    var param_125: vec3<f32>;
    var param_126: f32;
    var material: vec4<f32>;
    var sun_1: f32;
    var local_27: f32;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: vec4<f32>;
    var param_132: vec4<f32>;
    var light_1: vec3<f32>;
    var source_2: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: f32;
    var param_135: vec2<i32>;
    var param_136: vec3<f32>;
    var param_137: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: f32;
    var param_141: vec2<i32>;
    var param_142: f32;
    var param_143: f32;
    var param_144: vec4<f32>;
    var param_145: vec4<f32>;
    var phi_3064_: bool;
    var phi_3096_: bool;
    var phi_3114_: bool;
    var phi_3126_: bool;
    var phi_3146_: bool;
    var phi_3147_: bool;
    var phi_3532_: bool;

    let _e256 = unnamed_1.fogData[0i][3u];
    time_5 = _e256;
    let _e260 = unnamed_1.fogData[3i][2u];
    g_3 = _e260;
    let _e264 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e264), 1i);
    let _e270 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e270);
    let _e275 = unnamed_1.fogData[6i][1u];
    let _e276 = (_e275 > 0f);
    phi_3064_ = _e276;
    if _e276 {
        let _e280 = unnamed_1.fogData[7i][3u];
        phi_3064_ = (_e280 > 0f);
    }
    let _e283 = phi_3064_;
    clouds_2 = _e283;
    let _e284 = (*l_3);
    let _e285 = (*l_3);
    if (dot(_e284, _e285) > 0f) {
        let _e291 = unnamed_1.fogData[4i][0u];
        local_23 = _e291;
    } else {
        local_23 = 0f;
    }
    let _e292 = local_23;
    let _e294 = (*ray_8);
    let _e295 = (*l_3);
    let _e297 = g_3;
    param_103 = _e297;
    param_104 = dot(_e294, _e295);
    let _e298 = phase_u0028_f1_u003b_f1_u003b((&param_103), (&param_104));
    sunPhase = ((3.1415927f * _e292) * _e298);
    let _e300 = sunPhase;
    let _e301 = (_e300 > 0f);
    phi_3096_ = _e301;
    if _e301 {
        let _e304 = unnamed_1.fogData[48i];
        phi_3096_ = any((_e304.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e309 = phi_3096_;
    sunlit = _e309;
    let _e313 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e313);
    let _e318 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e318);
    let _e323 = unnamed_1.fogData[4i][1u];
    let _e324 = (_e323 > 0f);
    phi_3114_ = _e324;
    if _e324 {
        let _e328 = unnamed.localLights[0i][0u];
        phi_3114_ = (_e328 > 0.5f);
    }
    let _e331 = phi_3114_;
    lamps = _e331;
    let _e332 = lamps;
    phi_3126_ = _e332;
    if _e332 {
        let _e336 = unnamed_1.fogData[2i][3u];
        let _e337 = rainHaze_1;
        let _e339 = snowHaze_1;
        phi_3126_ = (((_e336 + _e337) + _e339) > 0f);
    }
    let _e343 = phi_3126_;
    halos = _e343;
    let _e344 = rainHaze_1;
    let _e345 = snowHaze_1;
    let _e347 = ((_e344 + _e345) > 0f);
    phi_3147_ = _e347;
    if _e347 {
        let _e351 = unnamed.weatherData[1i][3u];
        let _e352 = (_e351 > 0f);
        phi_3146_ = _e352;
        if !(_e352) {
            let _e357 = unnamed.rainMap[2i][2u];
            let _e361 = unnamed.rainMap[2i][3u];
            phi_3146_ = ((_e357 + _e361) > 0.5f);
        }
        let _e365 = phi_3146_;
        phi_3147_ = _e365;
    }
    let _e367 = phi_3147_;
    covered_2 = _e367;
    let _e368 = sunlit;
    let _e370 = volumes_1;
    let _e373 = covered_2;
    if ((!(_e368) && (_e370 == 0i)) && !(_e373)) {
        let _e376 = rainHaze_1;
        let _e377 = snowHaze_1;
        haze = (_e376 + _e377);
        let _e379 = (*eye_5);
        param_105 = _e379;
        let _e380 = (*ray_8);
        param_106 = _e380;
        let _e381 = (*limit_4);
        param_107 = _e381;
        let _e382 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_105), (&param_106), (&param_107));
        let _e384 = haze;
        let _e385 = (*limit_4);
        (*transmittance) = exp((-(_e382) - (_e384 * _e385)));
        let _e391 = unnamed_1.fogData[2i];
        let _e395 = unnamed_1.fogData[5i];
        let _e398 = (*transmittance);
        (*scattered) = ((_e391.xyz * _e395.xyz) * (1f - _e398));
        let _e401 = halos;
        if _e401 {
            let _e402 = haze;
            let _e403 = (*limit_4);
            let _e406 = haze;
            let _e407 = (*limit_4);
            let _e410 = (*eye_5);
            param_108 = _e410;
            let _e411 = (*ray_8);
            param_109 = _e411;
            let _e412 = (*limit_4);
            param_110 = _e412;
            let _e413 = (*tile_4);
            param_111 = _e413;
            let _e414 = rainHaze_1;
            param_112 = _e414;
            let _e415 = snowHaze_1;
            param_113 = _e415;
            param_114 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e402 * _e403));
            param_115 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e406 * _e407));
            let _e416 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_108), (&param_109), (&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
            let _e417 = (*scattered);
            (*scattered) = (_e417 + _e416);
        }
        return;
    }
    let _e419 = (*eye_5);
    param_116 = _e419;
    let _e420 = (*ray_8);
    param_117 = _e420;
    let _e421 = (*limit_4);
    param_118 = _e421;
    let _e422 = volumes_1;
    param_119 = _e422;
    let _e423 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_116), (&param_117), (&param_118), (&param_119));
    span_3 = _e423;
    let _e424 = (*limit_4);
    let _e425 = steps;
    even = (_e424 / f32(_e425));
    let _e429 = span_3[1u];
    let _e431 = span_3[0u];
    crossed = max((_e429 - _e431), 0f);
    let _e434 = crossed;
    let _e435 = (*limit_4);
    let _e439 = crossed;
    let _e441 = crossed;
    let _e442 = even;
    extra = (((0.5f * (1f - (_e434 / _e435))) * _e439) / (_e441 + _e442));
    let _e445 = extra;
    let _e447 = (*limit_4);
    sparse = ((1f - _e445) / _e447);
    let _e449 = crossed;
    if (_e449 > 0f) {
        let _e451 = sparse;
        let _e452 = extra;
        let _e453 = crossed;
        local_24 = (_e451 + (_e452 / _e453));
    } else {
        let _e456 = sparse;
        local_24 = _e456;
    }
    let _e457 = local_24;
    dense = _e457;
    let _e458 = crossed;
    if (_e458 > 0f) {
        let _e461 = span_3[0u];
        let _e462 = sparse;
        local_25 = (_e461 * _e462);
    } else {
        local_25 = 2f;
    }
    let _e464 = local_25;
    enter_1 = _e464;
    let _e465 = enter_1;
    let _e466 = crossed;
    let _e467 = dense;
    leave = (_e465 + (_e466 * _e467));
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_3 = 0i;
    loop {
        let _e470 = k_3;
        if (_e470 < 256i) {
            let _e472 = k_3;
            let _e473 = steps;
            if (_e472 >= _e473) {
                break;
            }
            let _e475 = k_3;
            let _e477 = (*offset);
            let _e479 = steps;
            share = ((f32(_e475) + _e477) / f32(_e479));
            let _e482 = share;
            let _e483 = sparse;
            t_5 = (_e482 / _e483);
            let _e485 = even;
            dt = _e485;
            let _e486 = extra;
            if (_e486 > 0f) {
                let _e488 = share;
                let _e489 = enter_1;
                let _e491 = share;
                let _e492 = leave;
                within = ((_e488 >= _e489) && (_e491 < _e492));
                let _e495 = share;
                let _e496 = enter_1;
                if (_e495 >= _e496) {
                    let _e498 = within;
                    if _e498 {
                        let _e500 = span_3[0u];
                        let _e501 = share;
                        let _e502 = enter_1;
                        let _e504 = dense;
                        local_26 = (_e500 + ((_e501 - _e502) / _e504));
                    } else {
                        let _e508 = span_3[1u];
                        let _e509 = share;
                        let _e510 = leave;
                        let _e512 = sparse;
                        local_26 = (_e508 + ((_e509 - _e510) / _e512));
                    }
                    let _e515 = local_26;
                    t_5 = _e515;
                }
                let _e516 = steps;
                let _e518 = within;
                let _e519 = dense;
                let _e520 = sparse;
                dt = (1f / (f32(_e516) * select(_e520, _e519, _e518)));
            }
            let _e524 = (*eye_5);
            let _e525 = (*ray_8);
            let _e526 = t_5;
            p_13 = (_e524 + (_e525 * _e526));
            let _e532 = unnamed_1.fogData[2i][3u];
            let _e536 = unnamed_1.fogData[3i][1u];
            let _e539 = p_13[1u];
            let _e543 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e532 * exp((-(_e536) * max((_e539 - _e543), 0f))));
            let _e549 = fog_1;
            base = _e549;
            let _e550 = rainHaze_1;
            if (_e550 > 0f) {
                let _e552 = rainHaze_1;
                let _e553 = p_13;
                param_120 = _e553;
                param_121 = 0i;
                let _e554 = airCover_u0028_vf3_u003b_i1_u003b((&param_120), (&param_121));
                let _e557 = fog_1;
                fog_1 = (_e557 + (_e552 * (1f - _e554)));
            }
            let _e559 = snowHaze_1;
            if (_e559 > 0f) {
                let _e561 = snowHaze_1;
                let _e562 = p_13;
                param_122 = _e562;
                param_123 = 1i;
                let _e563 = airCover_u0028_vf3_u003b_i1_u003b((&param_122), (&param_123));
                let _e566 = fog_1;
                fog_1 = (_e566 + (_e561 * (1f - _e563)));
            }
            let _e568 = fog_1;
            extinction = _e568;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_4 = 0i;
            loop {
                let _e569 = v_4;
                if (_e569 < 8i) {
                    let _e571 = v_4;
                    let _e572 = volumes_1;
                    if (_e571 >= _e572) {
                        break;
                    }
                    let _e574 = v_4;
                    param_124 = _e574;
                    let _e575 = p_13;
                    param_125 = _e575;
                    let _e576 = time_5;
                    param_126 = _e576;
                    let _e577 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_124), (&param_125), (&param_126));
                    density_1 = _e577;
                    let _e578 = density_1;
                    if (_e578 <= 0f) {
                        continue;
                    }
                    let _e580 = v_4;
                    let _e586 = unnamed_1.fogData[((8i + (5i * _e580)) + 1i)];
                    material = _e586;
                    let _e587 = density_1;
                    let _e588 = extinction;
                    extinction = (_e588 + _e587);
                    let _e590 = material;
                    let _e592 = density_1;
                    let _e594 = smoke;
                    smoke = (_e594 + (_e590.xyz * _e592));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e596 = v_4;
                    v_4 = (_e596 + 1i);
                }
            }
            let _e598 = extinction;
            if (_e598 <= 0.0000001f) {
                continue;
            }
            let _e600 = sunlit;
            if _e600 {
                let _e601 = p_13;
                param_127 = _e601;
                let _e602 = sunShadow_u0028_vf3_u003b((&param_127));
                local_27 = _e602;
            } else {
                local_27 = 0f;
            }
            let _e603 = local_27;
            sun_1 = _e603;
            let _e604 = clouds_2;
            let _e605 = sun_1;
            if (_e604 && (_e605 > 0f)) {
                let _e608 = p_13;
                param_128 = _e608;
                let _e609 = (*l_3);
                param_129 = _e609;
                let _e610 = time_5;
                param_130 = _e610;
                let _e613 = unnamed_1.fogData[6i];
                param_131 = _e613;
                let _e616 = unnamed_1.fogData[7i];
                param_132 = _e616;
                let _e617 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_128), (&param_129), (&param_130), (&param_131), (&param_132));
                let _e618 = sun_1;
                sun_1 = (_e618 * _e617);
            }
            let _e620 = sunPhase;
            let _e621 = sun_1;
            let _e625 = unnamed_1.fogData[48i];
            let _e630 = unnamed_1.fogData[5i];
            light_1 = ((_e625.xyz * (_e620 * _e621)) + _e630.xyz);
            let _e635 = unnamed_1.fogData[2i];
            let _e637 = fog_1;
            let _e639 = smoke;
            let _e641 = light_1;
            source_2 = (((_e635.xyz * _e637) + _e639) * _e641);
            let _e643 = lamps;
            phi_3532_ = _e643;
            if _e643 {
                let _e644 = smoke;
                phi_3532_ = any((_e644 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e648 = phi_3532_;
            if _e648 {
                let _e649 = smoke;
                let _e653 = unnamed_1.fogData[4i][1u];
                let _e655 = p_13;
                param_133 = _e655;
                let _e656 = t_5;
                param_134 = _e656;
                let _e657 = (*tile_4);
                param_135 = _e657;
                let _e658 = (*ray_8);
                param_136 = _e658;
                let _e659 = g_3;
                param_137 = _e659;
                let _e660 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_133), (&param_134), (&param_135), (&param_136), (&param_137));
                let _e662 = source_2;
                source_2 = (_e662 + ((_e649 * _e653) * _e660));
            }
            let _e664 = extinction;
            let _e666 = dt;
            fade = exp((-(_e664) * _e666));
            let _e669 = (*transmittance);
            let _e670 = source_2;
            let _e672 = fade;
            let _e675 = extinction;
            let _e678 = (*scattered);
            (*scattered) = (_e678 + (((_e670 * _e669) * (1f - _e672)) / vec3(_e675)));
            let _e680 = fade;
            let _e681 = (*transmittance);
            (*transmittance) = (_e681 * _e680);
            let _e683 = extinction;
            let _e684 = base;
            let _e686 = dt;
            let _e688 = thicker_1;
            thicker_1 = (_e688 + ((_e683 - _e684) * _e686));
            let _e690 = t_5;
            let _e691 = dt;
            passed = vec4((_e690 + (0.5f * _e691)));
            let _e695 = early_1;
            let _e696 = thicker_1;
            let _e698 = (*limit_4);
            let _e700 = passed;
            early_1 = select(_e695, vec4(_e696), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e698) >= _e700));
            let _e703 = late_1;
            let _e704 = thicker_1;
            let _e706 = (*limit_4);
            let _e708 = passed;
            late_1 = select(_e703, vec4(_e704), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e706) >= _e708));
            continue;
        } else {
            break;
        }
        continuing {
            let _e711 = k_3;
            k_3 = (_e711 + 1i);
        }
    }
    let _e713 = halos;
    if _e713 {
        let _e714 = (*eye_5);
        param_138 = _e714;
        let _e715 = (*ray_8);
        param_139 = _e715;
        let _e716 = (*limit_4);
        param_140 = _e716;
        let _e717 = (*tile_4);
        param_141 = _e717;
        let _e718 = rainHaze_1;
        param_142 = _e718;
        let _e719 = snowHaze_1;
        param_143 = _e719;
        let _e720 = early_1;
        param_144 = _e720;
        let _e721 = late_1;
        param_145 = _e721;
        let _e722 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_138), (&param_139), (&param_140), (&param_141), (&param_142), (&param_143), (&param_144), (&param_145));
        let _e723 = (*scattered);
        (*scattered) = (_e723 + _e722);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_5: i32;
    var a_7: vec2<f32>;
    var param_146: i32;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: f32;
    var b_4: vec2<f32>;
    var param_150: i32;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: f32;
    var phi_3771_: bool;
    var phi_3788_: bool;

    let _e174 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e174);
    v_5 = 0i;
    loop {
        let _e176 = v_5;
        if (_e176 < 8i) {
            let _e178 = v_5;
            let _e179 = volumes_2;
            if (_e178 >= _e179) {
                break;
            }
            let _e181 = v_5;
            let _e188 = unnamed_1.fogData[((8i + (5i * _e181)) + 4i)][0u];
            if (_e188 <= 0f) {
                continue;
            }
            let _e190 = v_5;
            param_146 = _e190;
            let _e191 = (*eye_6);
            param_147 = _e191;
            let _e192 = (*ray_9);
            param_148 = _e192;
            let _e193 = (*limit_5);
            param_149 = _e193;
            let _e194 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_146), (&param_147), (&param_148), (&param_149));
            a_7 = _e194;
            let _e195 = v_5;
            param_150 = _e195;
            let _e196 = (*eye_6);
            param_151 = _e196;
            let _e197 = (*other);
            param_152 = _e197.xyz;
            let _e200 = (*other)[3u];
            param_153 = _e200;
            let _e201 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_150), (&param_151), (&param_152), (&param_153));
            b_4 = _e201;
            let _e203 = a_7[1u];
            let _e205 = a_7[0u];
            let _e206 = (_e203 <= _e205);
            phi_3771_ = _e206;
            if _e206 {
                let _e208 = b_4[1u];
                let _e210 = b_4[0u];
                phi_3771_ = (_e208 <= _e210);
            }
            let _e213 = phi_3771_;
            if _e213 {
                continue;
            }
            let _e215 = a_7[1u];
            let _e217 = a_7[0u];
            let _e218 = (_e215 <= _e217);
            phi_3788_ = _e218;
            if !(_e218) {
                let _e221 = b_4[1u];
                let _e223 = b_4[0u];
                phi_3788_ = (_e221 <= _e223);
            }
            let _e226 = phi_3788_;
            if _e226 {
                return false;
            }
            let _e228 = a_7[0u];
            let _e230 = b_4[0u];
            let _e234 = a_7[1u];
            let _e236 = b_4[1u];
            let _e240 = v_5;
            let _e247 = unnamed_1.fogData[((8i + (5i * _e240)) + 1i)][3u];
            if ((max(abs((_e228 - _e230)), abs((_e234 - _e236))) * _e247) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e250 = v_5;
            v_5 = (_e250 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_1: ptr<function, f32>) -> f32 {
    var low_1: f32;
    var sum_3: f32;
    var volumes_3: i32;
    var v_6: i32;
    var part_2: vec2<f32>;
    var param_154: i32;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: f32;
    var sphere_1: vec4<f32>;
    var local_28: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_3: f32;
    var reach_1: f32;
    var depth_3: f32;
    var phi_3973_: bool;

    let _e176 = (*eye_7)[1u];
    let _e178 = (*ray_10)[1u];
    let _e179 = (*near_1);
    let _e183 = (*eye_7)[1u];
    let _e185 = (*ray_10)[1u];
    let _e186 = (*far_1);
    low_1 = min((_e176 + (_e178 * _e179)), (_e183 + (_e185 * _e186)));
    let _e193 = unnamed_1.fogData[2i][3u];
    let _e197 = unnamed_1.fogData[3i][1u];
    let _e199 = low_1;
    let _e203 = unnamed_1.fogData[3i][0u];
    let _e212 = unnamed.weatherData[0i][3u];
    let _e218 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e193 * exp((-(_e197) * max((_e199 - _e203), 0f)))) + (0.012f * _e212)) + (0.03f * _e218));
    let _e224 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e224);
    v_6 = 0i;
    loop {
        let _e226 = v_6;
        if (_e226 < 8i) {
            let _e228 = v_6;
            let _e229 = volumes_3;
            if (_e228 >= _e229) {
                break;
            }
            let _e231 = v_6;
            let _e238 = unnamed_1.fogData[((8i + (5i * _e231)) + 4i)][0u];
            if (_e238 > 0f) {
                let _e240 = v_6;
                param_154 = _e240;
                let _e241 = (*eye_7);
                param_155 = _e241;
                let _e242 = (*ray_10);
                param_156 = _e242;
                let _e243 = (*far_1);
                param_157 = _e243;
                let _e244 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_154), (&param_155), (&param_156), (&param_157));
                part_2 = _e244;
                let _e246 = part_2[1u];
                let _e248 = part_2[0u];
                let _e249 = (*near_1);
                if (_e246 > max(_e248, _e249)) {
                    let _e252 = v_6;
                    let _e259 = unnamed_1.fogData[((8i + (5i * _e252)) + 1i)][3u];
                    let _e261 = sum_3;
                    sum_3 = (_e261 + (1.7f * _e259));
                }
                continue;
            }
            let _e263 = v_6;
            let _e269 = unnamed_1.fogData[((8i + (5i * _e263)) + 0i)];
            sphere_1 = _e269;
            let _e270 = sphere_1;
            let _e272 = (*eye_7);
            local_28 = (_e270.xyz - _e272);
            let _e274 = local_28;
            let _e275 = (*ray_10);
            middle_1 = dot(_e274, _e275);
            let _e278 = sphere_1[3u];
            let _e280 = sphere_1[3u];
            r2_3 = (_e278 * _e280);
            let _e282 = r2_3;
            let _e283 = local_28;
            let _e284 = local_28;
            let _e286 = middle_1;
            let _e287 = middle_1;
            inside_3 = (_e282 - (dot(_e283, _e284) - (_e286 * _e287)));
            let _e291 = inside_3;
            if (_e291 <= 0f) {
                continue;
            }
            let _e293 = inside_3;
            reach_1 = sqrt(_e293);
            let _e295 = inside_3;
            let _e296 = r2_3;
            depth_3 = (_e295 / _e296);
            let _e298 = middle_1;
            let _e299 = reach_1;
            let _e301 = (*far_1);
            let _e302 = ((_e298 - _e299) < _e301);
            phi_3973_ = _e302;
            if _e302 {
                let _e303 = middle_1;
                let _e304 = reach_1;
                let _e306 = (*near_1);
                phi_3973_ = ((_e303 + _e304) > _e306);
            }
            let _e309 = phi_3973_;
            if _e309 {
                let _e310 = depth_3;
                let _e312 = depth_3;
                let _e314 = v_6;
                let _e321 = unnamed_1.fogData[((8i + (5i * _e314)) + 1i)][3u];
                let _e323 = sum_3;
                sum_3 = (_e323 + (((1.7f * _e310) * _e312) * _e321));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e325 = v_6;
            v_6 = (_e325 + 1i);
        }
    }
    let _e327 = sum_3;
    return _e327;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position: ptr<function, vec2<f32>>, size_1: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e158 = (*position);
    let _e159 = (*size_1);
    ndc = (((_e158 / vec2<f32>(_e159)) * 2f) - vec2(1f));
    let _e166 = ndc[1u];
    ndc[1u] = -(_e166);
    let _e169 = ndc;
    return _e169;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_2: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_1: vec2<i32>;
    var hit: vec4<f32>;
    var param_158: vec2<f32>;
    var param_159: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_29: vec4<f32>;

    let _e164 = (*at_2);
    texel_1 = (vec2(2i) * _e164);
    let _e169 = unnamed_1.fogMatrices[0i];
    let _e170 = texel_1;
    param_158 = (vec2<f32>(_e170) + vec2(1f));
    let _e174 = (*size_2);
    param_159 = _e174;
    let _e175 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_158), (&param_159));
    let _e176 = texel_1;
    let _e177 = textureLoad(sceneDepthTexture, _e176, 0i);
    hit = (_e169 * vec4<f32>(_e175.x, _e175.y, _e177.x, 1f));
    let _e183 = hit;
    let _e186 = hit[3u];
    let _e191 = unnamed_1.fogData[0i];
    path = ((_e183.xyz / vec3(_e186)) - _e191.xyz);
    let _e194 = path;
    dist_1 = length(_e194);
    let _e196 = dist_1;
    let _e198 = dist_1;
    if ((_e196 > 0.00001f) && (_e198 < 1000000000000000000000000000000f)) {
        let _e201 = path;
        let _e202 = dist_1;
        let _e204 = (_e201 / vec3(_e202));
        let _e205 = dist_1;
        let _e209 = unnamed_1.fogData[3i][3u];
        local_29 = vec4<f32>(_e204.x, _e204.y, _e204.z, min(_e205, _e209));
    } else {
        local_29 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e215 = local_29;
    return _e215;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_2: ptr<function, vec2<i32>>, size_3: ptr<function, vec2<i32>>, eye_8: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last: vec2<i32>;
    var first_4: vec2<i32>;
    var f_2: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below_1: vec2<i32>;
    var a_8: vec4<f32>;
    var param_160: vec2<i32>;
    var param_161: vec2<i32>;
    var b_5: vec4<f32>;
    var param_162: vec2<i32>;
    var param_163: vec2<i32>;
    var c_5: vec4<f32>;
    var param_164: vec2<i32>;
    var param_165: vec2<i32>;
    var d_1: vec4<f32>;
    var param_166: vec2<i32>;
    var param_167: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_2: f32;
    var density_2: f32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: f32;
    var param_171: f32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var param_175: vec4<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: vec4<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: f32;
    var param_183: vec4<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: vec4<f32>;
    var sum_4: f32;
    var phi_4151_: bool;

    let _e205 = (*size_3);
    last = ((_e205 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e211 = (*texel_2);
    first_4 = ((_e211 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e217 = (*texel_2);
    f_2 = (vec2(0.75f) - (vec2<f32>((_e217 & vec2(1i))) * 0.5f));
    let _e225 = f_2[0u];
    let _e228 = f_2[1u];
    let _e232 = f_2[0u];
    let _e234 = f_2[1u];
    let _e238 = f_2[0u];
    let _e241 = f_2[1u];
    let _e244 = f_2[0u];
    let _e246 = f_2[1u];
    weights = vec4<f32>(((1f - _e225) * (1f - _e228)), (_e232 * (1f - _e234)), ((1f - _e238) * _e241), (_e244 * _e246));
    let _e249 = first_4;
    let _e252 = last;
    across_1 = min((_e249 + vec2(1i)), _e252);
    let _e254 = first_4;
    first_4 = max(_e254, vec2<i32>(0i, 0i));
    let _e257 = across_1[0u];
    let _e259 = first_4[1u];
    right = vec2<i32>(_e257, _e259);
    let _e262 = first_4[0u];
    let _e264 = across_1[1u];
    below_1 = vec2<i32>(_e262, _e264);
    let _e266 = first_4;
    param_160 = _e266;
    let _e267 = (*size_3);
    param_161 = _e267;
    let _e268 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_160), (&param_161));
    a_8 = _e268;
    let _e269 = right;
    param_162 = _e269;
    let _e270 = (*size_3);
    param_163 = _e270;
    let _e271 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_162), (&param_163));
    b_5 = _e271;
    let _e272 = below_1;
    param_164 = _e272;
    let _e273 = (*size_3);
    param_165 = _e273;
    let _e274 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_164), (&param_165));
    c_5 = _e274;
    let _e275 = across_1;
    param_166 = _e275;
    let _e276 = (*size_3);
    param_167 = _e276;
    let _e277 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_166), (&param_167));
    d_1 = _e277;
    let _e279 = a_8[3u];
    let _e281 = b_5[3u];
    let _e283 = c_5[3u];
    let _e285 = d_1[3u];
    ends = vec4<f32>(_e279, _e281, _e283, _e285);
    let _e287 = (*limit_6);
    let _e289 = ends[0u];
    let _e291 = ends[1u];
    let _e294 = ends[2u];
    let _e296 = ends[3u];
    near_2 = min(_e287, min(min(_e289, _e291), min(_e294, _e296)));
    let _e300 = (*limit_6);
    let _e302 = ends[0u];
    let _e304 = ends[1u];
    let _e307 = ends[2u];
    let _e309 = ends[3u];
    far_2 = max(_e300, max(max(_e302, _e304), max(_e307, _e309)));
    let _e313 = (*eye_8);
    param_168 = _e313;
    let _e314 = (*ray_11);
    param_169 = _e314;
    let _e315 = near_2;
    param_170 = _e315;
    let _e316 = far_2;
    param_171 = _e316;
    let _e317 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_168), (&param_169), (&param_170), (&param_171));
    density_2 = _e317;
    let _e318 = far_2;
    let _e319 = near_2;
    let _e321 = density_2;
    let _e323 = (((_e318 - _e319) * _e321) > 0.25f);
    phi_4151_ = _e323;
    if !(_e323) {
        let _e325 = weights;
        let _e326 = ends;
        let _e328 = (*limit_6);
        let _e331 = density_2;
        phi_4151_ = ((abs((dot(_e325, _e326) - _e328)) * _e331) > 0.02f);
    }
    let _e335 = phi_4151_;
    if _e335 {
        let _e336 = ends;
        let _e337 = (*limit_6);
        let _e341 = density_2;
        let _e345 = weights;
        weights = (_e345 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e336 - vec4(_e337))) * _e341) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e350 = unnamed_1.fogData[5i][3u];
    if (_e350 > 0f) {
        let _e352 = (*eye_8);
        param_172 = _e352;
        let _e353 = (*ray_11);
        param_173 = _e353;
        let _e354 = (*limit_6);
        param_174 = _e354;
        let _e355 = a_8;
        param_175 = _e355;
        let _e356 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_172), (&param_173), (&param_174), (&param_175));
        let _e358 = (*eye_8);
        param_176 = _e358;
        let _e359 = (*ray_11);
        param_177 = _e359;
        let _e360 = (*limit_6);
        param_178 = _e360;
        let _e361 = b_5;
        param_179 = _e361;
        let _e362 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_176), (&param_177), (&param_178), (&param_179));
        let _e364 = (*eye_8);
        param_180 = _e364;
        let _e365 = (*ray_11);
        param_181 = _e365;
        let _e366 = (*limit_6);
        param_182 = _e366;
        let _e367 = c_5;
        param_183 = _e367;
        let _e368 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_180), (&param_181), (&param_182), (&param_183));
        let _e370 = (*eye_8);
        param_184 = _e370;
        let _e371 = (*ray_11);
        param_185 = _e371;
        let _e372 = (*limit_6);
        param_186 = _e372;
        let _e373 = d_1;
        param_187 = _e373;
        let _e374 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_184), (&param_185), (&param_186), (&param_187));
        let _e377 = weights;
        weights = (_e377 * vec4<f32>(select(0f, 1f, _e356), select(0f, 1f, _e362), select(0f, 1f, _e368), select(0f, 1f, _e374)));
    }
    let _e379 = weights;
    sum_4 = dot(_e379, vec4<f32>(1f, 1f, 1f, 1f));
    let _e381 = sum_4;
    if (_e381 <= 0f) {
        return false;
    }
    let _e384 = weights[0u];
    let _e385 = first_4;
    let _e386 = textureLoad(marchedTexture, _e385, 0i);
    let _e389 = weights[1u];
    let _e390 = right;
    let _e391 = textureLoad(marchedTexture, _e390, 0i);
    let _e395 = weights[2u];
    let _e396 = below_1;
    let _e397 = textureLoad(marchedTexture, _e396, 0i);
    let _e401 = weights[3u];
    let _e402 = across_1;
    let _e403 = textureLoad(marchedTexture, _e402, 0i);
    let _e406 = sum_4;
    (*fog_2) = (((((_e386 * _e384) + (_e391 * _e389)) + (_e397 * _e395)) + (_e403 * _e401)) / vec4(_e406));
    return true;
}

fn dither_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    let _e156 = (*p_14);
    return fract((52.982918f * fract(dot(_e156, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_30: vec3<f32>;

    let _e159 = (*v_7);
    let _e160 = (*v_7);
    length2_ = dot(_e159, _e160);
    let _e162 = length2_;
    if (_e162 > 0.00000000000000000001f) {
        let _e164 = (*v_7);
        let _e165 = length2_;
        local_30 = (_e164 * inverseSqrt(_e165));
    } else {
        let _e168 = (*fallback);
        local_30 = _e168;
    }
    let _e169 = local_30;
    return _e169;
}

fn main_1() {
    var size_4: vec2<i32>;
    var texel_3: vec2<i32>;
    var local_31: vec2<i32>;
    var position_1: vec2<f32>;
    var local_32: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_188: vec2<f32>;
    var param_189: vec2<i32>;
    var d_2: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_9: vec3<f32>;
    var l_4: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var sunScale: f32;
    var local_33: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_12: vec3<f32>;
    var time_6: f32;
    var limit_7: f32;
    var steps_1: i32;
    var rows: vec2<f32>;
    var local_34: i32;
    var offset_1: f32;
    var param_192: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_193: vec2<i32>;
    var param_194: vec2<i32>;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var param_198: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: f32;
    var param_204: vec2<i32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var clearing_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var start_1: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_207: f32;
    var param_208: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_4: i32;
    var p_15: vec3<f32>;
    var h_3: f32;
    var cover_1: f32;
    var param_209: vec2<f32>;
    var param_210: f32;
    var param_211: vec4<f32>;
    var param_212: vec4<f32>;
    var density_3: f32;
    var param_213: f32;
    var above_1: f32;
    var sunlit_1: f32;
    var light_2: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: f32;
    var param_217: f32;
    var param_218: vec3<f32>;
    var param_219: vec2<i32>;
    var param_220: bool;
    var param_221: f32;
    var param_222: f32;
    var param_223: f32;
    var param_224: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_35: vec3<f32>;
    var param_225: vec3<f32>;
    var added: vec3<f32>;
    var param_226: vec3<f32>;
    var veil: f32;
    var phi_4385_: bool;
    var phi_4470_: bool;
    var phi_4491_: bool;
    var phi_4545_: bool;

    let _e251 = textureDimensions(sceneDepthTexture, 0i);
    size_4 = vec2<i32>(_e251);
    let _e256 = unnamed_1.fogData[48i][3u];
    if (i32(_e256) == 1i) {
        let _e259 = gl_FragCoord_1;
        local_31 = (vec2(2i) * vec2<i32>(_e259.xy));
    } else {
        let _e264 = gl_FragCoord_1;
        local_31 = vec2<i32>(_e264.xy);
    }
    let _e267 = local_31;
    let _e268 = size_4;
    texel_3 = min(_e267, (_e268 - vec2(1i)));
    let _e275 = unnamed_1.fogData[48i][3u];
    if (i32(_e275) == 1i) {
        let _e278 = texel_3;
        local_32 = (vec2<f32>(_e278) + vec2(1f));
    } else {
        let _e282 = gl_FragCoord_1;
        local_32 = _e282.xy;
    }
    let _e284 = local_32;
    position_1 = _e284;
    let _e285 = position_1;
    param_188 = _e285;
    let _e286 = size_4;
    param_189 = _e286;
    let _e287 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_188), (&param_189));
    ndc_1 = _e287;
    let _e288 = texel_3;
    let _e289 = textureLoad(sceneDepthTexture, _e288, 0i);
    d_2 = _e289.x;
    let _e291 = d_2;
    sky_1 = (_e291 >= 0.9999998f);
    let _e295 = unnamed_1.fogMatrices[0i];
    let _e296 = ndc_1;
    let _e297 = d_2;
    hit_1 = (_e295 * vec4<f32>(_e296.x, _e296.y, _e297, 1f));
    let _e304 = unnamed_1.fogData[0i];
    eye_9 = _e304.xyz;
    let _e308 = unnamed_1.fogData[1i];
    param_190 = _e308.xyz;
    param_191 = vec3<f32>(0f, 0f, 0f);
    let _e310 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    l_4 = _e310;
    let _e311 = l_4;
    let _e312 = l_4;
    if (dot(_e311, _e312) > 0f) {
        let _e318 = unnamed_1.fogData[4i][0u];
        local_33 = _e318;
    } else {
        local_33 = 0f;
    }
    let _e319 = local_33;
    sunScale = _e319;
    let _e320 = hit_1;
    let _e323 = hit_1[3u];
    let _e326 = eye_9;
    path_1 = ((_e320.xyz / vec3(_e323)) - _e326);
    let _e328 = path_1;
    dist_2 = length(_e328);
    let _e330 = dist_2;
    let _e332 = !((_e330 > 0.00001f));
    phi_4385_ = _e332;
    if !(_e332) {
        let _e334 = dist_2;
        phi_4385_ = !((_e334 < 1000000000000000000000000000000f));
    }
    let _e338 = phi_4385_;
    if _e338 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e339 = path_1;
    let _e340 = dist_2;
    ray_12 = (_e339 / vec3(_e340));
    let _e346 = unnamed_1.fogData[0i][3u];
    time_6 = _e346;
    let _e347 = dist_2;
    let _e351 = unnamed_1.fogData[3i][3u];
    limit_7 = min(_e347, _e351);
    let _e356 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e356), 1i);
    let _e359 = gl_FragCoord_1;
    rows = _e359.xy;
    let _e364 = unnamed_1.fogData[48i][3u];
    if (i32(_e364) == 1i) {
        let _e368 = size_4[1u];
        local_34 = ((_e368 + 1i) / 2i);
    } else {
        let _e372 = size_4[1u];
        local_34 = _e372;
    }
    let _e373 = local_34;
    let _e376 = rows[1u];
    rows[1u] = (f32(_e373) - _e376);
    let _e379 = rows;
    param_192 = _e379;
    let _e380 = dither_u0028_vf2_u003b((&param_192));
    let _e384 = unnamed_1.fogData[48i][3u];
    offset_1 = fract((_e380 + fract(_e384)));
    let _e390 = unnamed.localLights[1i];
    grid_2 = _e390;
    let _e391 = ndc_1;
    let _e395 = grid_2;
    let _e399 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e391 * 0.5f) + vec2(0.5f)) * _e395.xy)), vec2<f32>(0f, 0f), max((_e399.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e409 = unnamed_1.fogData[6i][1u];
    let _e410 = (_e409 > 0f);
    phi_4470_ = _e410;
    if _e410 {
        let _e414 = unnamed_1.fogData[7i][3u];
        phi_4470_ = (_e414 > 0f);
    }
    let _e417 = phi_4470_;
    clouds_3 = _e417;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e421 = unnamed_1.fogData[48i][3u];
    let _e423 = (i32(_e421) == 2i);
    phi_4491_ = _e423;
    if _e423 {
        let _e424 = texel_3;
        param_193 = _e424;
        let _e425 = size_4;
        param_194 = _e425;
        let _e426 = eye_9;
        param_195 = _e426;
        let _e427 = ray_12;
        param_196 = _e427;
        let _e428 = limit_7;
        param_197 = _e428;
        let _e429 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
        let _e430 = param_198;
        blended = _e430;
        phi_4491_ = _e429;
    }
    let _e432 = phi_4491_;
    if _e432 {
        let _e433 = blended;
        scattered_1 = _e433.xyz;
        let _e436 = blended[3u];
        transmittance_1 = _e436;
    } else {
        let _e437 = eye_9;
        param_199 = _e437;
        let _e438 = ray_12;
        param_200 = _e438;
        let _e439 = l_4;
        param_201 = _e439;
        let _e440 = limit_7;
        param_202 = _e440;
        let _e441 = offset_1;
        param_203 = _e441;
        let _e442 = tile_5;
        param_204 = _e442;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204), (&param_205), (&param_206));
        let _e443 = param_205;
        scattered_1 = _e443;
        let _e444 = param_206;
        transmittance_1 = _e444;
    }
    let _e448 = unnamed_1.fogData[48i][3u];
    if (i32(_e448) == 1i) {
        let _e451 = scattered_1;
        let _e454 = clamp(_e451, vec3(0f), vec3(65504f));
        let _e455 = transmittance_1;
        pixel = vec4<f32>(_e454.x, _e454.y, _e454.z, _e455);
        return;
    }
    let _e460 = transmittance_1;
    clearing_1 = _e460;
    let _e461 = sky_1;
    let _e462 = clouds_3;
    let _e463 = (_e461 && _e462);
    phi_4545_ = _e463;
    if _e463 {
        let _e465 = ray_12[1u];
        phi_4545_ = (_e465 > 0.01f);
    }
    let _e468 = phi_4545_;
    if _e468 {
        let _e472 = unnamed_1.fogData[6i][0u];
        let _e474 = eye_9[1u];
        let _e477 = ray_12[1u];
        lo_2 = ((_e472 - _e474) / _e477);
        let _e482 = unnamed_1.fogData[6i][0u];
        let _e486 = unnamed_1.fogData[6i][1u];
        let _e489 = eye_9[1u];
        let _e492 = ray_12[1u];
        hi_2 = (((_e482 + _e486) - _e489) / _e492);
        let _e494 = lo_2;
        let _e495 = hi_2;
        start_1 = max(min(_e494, _e495), 0f);
        let _e498 = lo_2;
        let _e499 = hi_2;
        let _e501 = start_1;
        let _e505 = unnamed_1.fogData[6i][1u];
        let _e508 = ray_12[1u];
        end = min(max(_e498, _e499), (_e501 + ((4f * _e505) / max(_e508, 0.2f))));
        let _e514 = ray_12[1u];
        horizon = smoothstep(0.01f, 0.12f, _e514);
        let _e516 = end;
        let _e517 = start_1;
        let _e519 = horizon;
        if ((_e516 > _e517) && (_e519 > 0f)) {
            let _e522 = steps_1;
            cloudSteps = max((_e522 / 2i), 4i);
            let _e525 = end;
            let _e526 = start_1;
            let _e528 = cloudSteps;
            ct = ((_e525 - _e526) / f32(_e528));
            let _e531 = sunScale;
            let _e533 = ray_12;
            let _e534 = l_4;
            param_207 = 0.5f;
            param_208 = dot(_e533, _e534);
            let _e536 = phase_u0028_f1_u003b_f1_u003b((&param_207), (&param_208));
            cloudPhase = ((3.1415927f * _e531) * (0.12f + _e536));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_4 = 0i;
            loop {
                let _e539 = k_4;
                if (_e539 < 128i) {
                    let _e541 = k_4;
                    let _e542 = cloudSteps;
                    if (_e541 >= _e542) {
                        break;
                    }
                    let _e544 = eye_9;
                    let _e545 = ray_12;
                    let _e546 = start_1;
                    let _e547 = k_4;
                    let _e549 = offset_1;
                    let _e551 = ct;
                    p_15 = (_e544 + (_e545 * (_e546 + ((f32(_e547) + _e549) * _e551))));
                    let _e557 = p_15[1u];
                    let _e561 = unnamed_1.fogData[6i][0u];
                    let _e566 = unnamed_1.fogData[6i][1u];
                    h_3 = ((_e557 - _e561) / _e566);
                    let _e568 = p_15;
                    param_209 = _e568.xz;
                    let _e570 = time_6;
                    param_210 = _e570;
                    let _e573 = unnamed_1.fogData[6i];
                    param_211 = _e573;
                    let _e576 = unnamed_1.fogData[7i];
                    param_212 = _e576;
                    let _e577 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_209), (&param_210), (&param_211), (&param_212));
                    cover_1 = _e577;
                    let _e578 = horizon;
                    let _e579 = cover_1;
                    let _e581 = h_3;
                    param_213 = _e581;
                    let _e582 = cloudProfile_u0028_f1_u003b((&param_213));
                    let _e587 = unnamed_1.fogData[6i][3u];
                    density_3 = (((_e578 * _e579) * _e582) * _e587);
                    let _e589 = density_3;
                    if (_e589 <= 0.0000001f) {
                        continue;
                    }
                    let _e591 = cover_1;
                    let _e595 = unnamed_1.fogData[6i][3u];
                    let _e600 = unnamed_1.fogData[6i][1u];
                    let _e602 = h_3;
                    let _e608 = l_4[1u];
                    above_1 = (((((_e591 * _e595) * _e600) * max((1f - _e602), 0f)) * 0.6f) / max(_e608, 0.05f));
                    let _e611 = above_1;
                    let _e614 = above_1;
                    let _e620 = l_4[1u];
                    sunlit_1 = (max(exp(-(_e611)), (0.3f * exp((-0.25f * _e614)))) * step(0f, _e620));
                    let _e623 = cloudPhase;
                    let _e624 = sunlit_1;
                    let _e628 = unnamed_1.fogData[48i];
                    let _e633 = unnamed_1.fogData[5i];
                    light_2 = ((_e628.xyz * (_e623 * _e624)) + (_e633.xyz * 3f));
                    let _e637 = density_3;
                    let _e639 = ct;
                    s = exp((-(_e637) * _e639));
                    let _e642 = cloudTransmittance;
                    let _e643 = light_2;
                    let _e645 = s;
                    let _e648 = cloudLight;
                    cloudLight = (_e648 + ((_e643 * _e642) * (1f - _e645)));
                    let _e650 = s;
                    let _e651 = cloudTransmittance;
                    cloudTransmittance = (_e651 * _e650);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e653 = k_4;
                    k_4 = (_e653 + 1i);
                }
            }
            let _e655 = transmittance_1;
            let _e656 = cloudLight;
            let _e658 = scattered_1;
            scattered_1 = (_e658 + (_e656 * _e655));
            let _e660 = cloudTransmittance;
            let _e661 = transmittance_1;
            transmittance_1 = (_e661 * _e660);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e666 = unnamed.weatherData[21i][0u];
    let _e670 = unnamed.weatherData[21i][1u];
    if ((_e666 + _e670) > 0f) {
        let _e676 = unnamed_1.fogMatrices[0i][0];
        let _e681 = size_4[0u];
        let _e684 = hit_1[3u];
        let _e686 = dist_2;
        pixelAngle_1 = ((2f * length(_e676.xyz)) / (f32(_e681) * max((abs(_e684) * _e686), 0.00000000000000000001f)));
        let _e691 = eye_9;
        param_214 = _e691;
        let _e692 = ray_12;
        param_215 = _e692;
        let _e693 = dist_2;
        param_216 = _e693;
        let _e694 = time_6;
        param_217 = _e694;
        let _e695 = l_4;
        param_218 = _e695;
        let _e696 = tile_5;
        param_219 = _e696;
        let _e697 = clouds_3;
        param_220 = _e697;
        let _e698 = clearing_1;
        param_221 = _e698;
        let _e699 = limit_7;
        param_222 = _e699;
        let _e700 = pixelAngle_1;
        param_223 = _e700;
        let _e701 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        let _e702 = param_224;
        glow_1 = _e702;
        flakes = _e701;
        let _e703 = scattered_1;
        let _e705 = flakes[3u];
        let _e708 = flakes;
        scattered_1 = ((_e703 * (1f - _e705)) + _e708.xyz);
        let _e712 = flakes[3u];
        let _e714 = transmittance_1;
        transmittance_1 = (_e714 * (1f - _e712));
        let _e719 = unnamed_1.fogData[1i][3u];
        let _e720 = glow_1;
        glow_1 = (_e720 * _e719);
    }
    let _e722 = scattered_1;
    let _e726 = unnamed_1.fogData[1i][3u];
    radiance = (_e722 * _e726);
    let _e731 = unnamed_1.fogData[4i][3u];
    if (_e731 > 0.5f) {
        let _e733 = radiance;
        let _e734 = glow_1;
        let _e738 = clamp((_e733 + _e734), vec3(0f), vec3(65504f));
        let _e739 = transmittance_1;
        pixel = vec4<f32>(_e738.x, _e738.y, _e738.z, _e739);
        return;
    }
    let _e744 = transmittance_1;
    coverage = (1f - _e744);
    let _e746 = coverage;
    if (_e746 > 0.00001f) {
        let _e748 = radiance;
        let _e749 = coverage;
        param_225 = (_e748 / vec3(_e749));
        let _e752 = linearToSrgb_u0028_vf3_u003b((&param_225));
        let _e753 = coverage;
        local_35 = (_e752 * _e753);
    } else {
        local_35 = vec3<f32>(0f, 0f, 0f);
    }
    let _e755 = local_35;
    display = _e755;
    let _e756 = display;
    let _e757 = offset_1;
    let _e760 = coverage;
    display = max((_e756 + vec3((((_e757 - 0.5f) / 255f) * _e760))), vec3(0f));
    let _e766 = glow_1;
    param_226 = _e766;
    let _e767 = linearToSrgb_u0028_vf3_u003b((&param_226));
    added = (_e767 * 0.5f);
    let _e770 = added[0u];
    let _e772 = added[1u];
    let _e774 = added[2u];
    veil = min(_e770, min(_e772, _e774));
    let _e777 = display;
    let _e778 = veil;
    let _e781 = added;
    let _e782 = ((_e777 * (1f - _e778)) + _e781);
    let _e783 = transmittance_1;
    let _e784 = veil;
    pixel = vec4<f32>(_e782.x, _e782.y, _e782.z, (_e783 * (1f - _e784)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
