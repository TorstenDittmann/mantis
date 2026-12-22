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
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e129 = (*c);
    (*c) = clamp(_e129, vec3(0f), vec3(1f));
    let _e133 = (*c);
    let _e138 = (*c);
    let _e140 = (*c);
    return select(((pow(_e133, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e138 * 12.92f), (_e140 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e130 = (*p);
    a = fract((_e130.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e134 = a;
    let _e135 = a;
    let _e140 = a;
    a = (_e140 + vec3(dot(_e134, (_e135.yzx + vec3(33.33f)))));
    let _e144 = a[0u];
    let _e146 = a[1u];
    let _e149 = a[2u];
    return fract(((_e144 + _e146) * _e149));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e135 = (*p_1);
    q = floor(_e135);
    let _e137 = (*p_1);
    f = fract(_e137);
    let _e139 = f;
    let _e140 = f;
    let _e142 = f;
    f = ((_e139 * _e140) * (vec2(3f) - (_e142 * 2f)));
    let _e147 = q;
    param = _e147;
    let _e148 = hash21_u0028_vf2_u003b((&param));
    let _e149 = q;
    param_1 = (_e149 + vec2<f32>(1f, 0f));
    let _e151 = hash21_u0028_vf2_u003b((&param_1));
    let _e153 = f[0u];
    let _e155 = q;
    param_2 = (_e155 + vec2<f32>(0f, 1f));
    let _e157 = hash21_u0028_vf2_u003b((&param_2));
    let _e158 = q;
    param_3 = (_e158 + vec2<f32>(1f, 1f));
    let _e160 = hash21_u0028_vf2_u003b((&param_3));
    let _e162 = f[0u];
    let _e165 = f[1u];
    return mix(mix(_e148, _e151, _e153), mix(_e157, _e160, _e162), _e165);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e137 = (*xz);
    let _e138 = (*motion);
    let _e140 = (*time);
    let _e144 = (*motion)[2u];
    p_2 = ((_e137 - (_e138.xy * _e140)) / vec2(_e144));
    let _e147 = p_2;
    param_4 = _e147;
    let _e148 = noise2_u0028_vf2_u003b((&param_4));
    let _e150 = p_2;
    param_5 = ((_e150 * 2.03f) + vec2(7.1f));
    let _e154 = noise2_u0028_vf2_u003b((&param_5));
    let _e157 = p_2;
    param_6 = ((_e157 * 4.11f) + vec2(2.3f));
    let _e161 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e148) + (0.3f * _e154)) + (0.2f * _e161));
    let _e165 = (*layer)[2u];
    let _e169 = (*layer)[2u];
    let _e172 = n;
    return smoothstep(((1f - _e165) - 0.12f), ((1f - _e169) + 0.12f), _e172);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_293_: bool;
    var phi_301_: bool;

    let _e140 = (*layer_1)[1u];
    let _e141 = (_e140 <= 0f);
    phi_293_ = _e141;
    if !(_e141) {
        let _e144 = (*motion_1)[3u];
        phi_293_ = (_e144 <= 0f);
    }
    let _e147 = phi_293_;
    phi_301_ = _e147;
    if !(_e147) {
        let _e150 = (*l)[1u];
        phi_301_ = (_e150 <= 0.01f);
    }
    let _e153 = phi_301_;
    if _e153 {
        return 1f;
    }
    let _e155 = (*layer_1)[0u];
    let _e157 = (*layer_1)[1u];
    let _e161 = (*p_3)[1u];
    let _e164 = (*l)[1u];
    t = (((_e155 + (0.5f * _e157)) - _e161) / _e164);
    let _e166 = t;
    if (_e166 <= 0f) {
        return 1f;
    }
    let _e168 = (*p_3);
    let _e170 = (*l);
    let _e172 = t;
    param_7 = (_e168.xz + (_e170.xz * _e172));
    let _e175 = (*time_1);
    param_8 = _e175;
    let _e176 = (*layer_1);
    param_9 = _e176;
    let _e177 = (*motion_1);
    param_10 = _e177;
    let _e178 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e180 = (*layer_1)[3u];
    let _e183 = (*layer_1)[1u];
    let _e187 = (*l)[1u];
    depth = ((((_e178 * _e180) * _e183) * 0.6f) / _e187);
    let _e189 = depth;
    let _e193 = (*motion_1)[3u];
    return mix(1f, exp(-(_e189)), _e193);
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
    var phi_785_: bool;
    var phi_792_: bool;
    var phi_871_: bool;
    var phi_878_: bool;

    let _e140 = unnamed.cascadeView[3u];
    count = i32(_e140);
    let _e142 = count;
    if (_e142 == 0i) {
        let _e146 = unnamed_1.fogMatrices[1i];
        let _e147 = (*p_4);
        c_1 = (_e146 * vec4<f32>(_e147.x, _e147.y, _e147.z, 1f));
        let _e153 = c_1;
        let _e156 = c_1[3u];
        q_1 = (_e153.xyz / vec3(_e156));
        let _e159 = q_1;
        uv = ((_e159.xy * 0.5f) + vec2(0.5f));
        let _e165 = uv[1u];
        uv[1u] = (1f - _e165);
        let _e168 = uv;
        let _e170 = any((_e168 < vec2<f32>(0f, 0f)));
        phi_785_ = _e170;
        if !(_e170) {
            let _e172 = uv;
            phi_785_ = any((_e172 > vec2<f32>(1f, 1f)));
        }
        let _e176 = phi_785_;
        phi_792_ = _e176;
        if !(_e176) {
            let _e179 = q_1[2u];
            phi_792_ = (_e179 > 1f);
        }
        let _e182 = phi_792_;
        if _e182 {
            return 1f;
        }
        let _e184 = q_1[2u];
        let _e186 = uv;
        let _e187 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e186, 0f);
        return step((_e184 - 0.0015f), _e187.x);
    }
    let _e190 = (*p_4);
    let _e193 = unnamed_1.fogData[0i];
    let _e197 = unnamed.cascadeView;
    depth_1 = dot((_e190 - _e193.xyz), _e197.xyz);
    i = 0i;
    loop {
        let _e200 = i;
        if (_e200 < 4i) {
            let _e202 = i;
            let _e203 = count;
            if (_e202 >= _e203) {
                break;
            }
            let _e205 = depth_1;
            let _e206 = i;
            let _e209 = unnamed.cascadeSplits[_e206];
            if (_e205 > _e209) {
                continue;
            }
            let _e211 = i;
            let _e214 = unnamed.cascadeMatrices[_e211];
            let _e215 = (*p_4);
            c_2 = (_e214 * vec4<f32>(_e215.x, _e215.y, _e215.z, 1f));
            let _e221 = c_2;
            uv_1 = ((_e221.xy * 0.5f) + vec2(0.5f));
            let _e227 = uv_1[1u];
            uv_1[1u] = (1f - _e227);
            let _e230 = uv_1;
            let _e232 = any((_e230 < vec2<f32>(0f, 0f)));
            phi_871_ = _e232;
            if !(_e232) {
                let _e234 = uv_1;
                phi_871_ = any((_e234 > vec2<f32>(1f, 1f)));
            }
            let _e238 = phi_871_;
            phi_878_ = _e238;
            if !(_e238) {
                let _e241 = c_2[2u];
                phi_878_ = (_e241 > 1f);
            }
            let _e244 = phi_878_;
            if _e244 {
                return 1f;
            }
            let _e246 = c_2[2u];
            let _e247 = i;
            let _e250 = unnamed.cascadeTexels[_e247];
            let _e252 = i;
            let _e255 = unnamed.cascadeDepths[_e252];
            z = (_e246 - ((1.5f * _e250) / _e255));
            let _e258 = z;
            let _e259 = i;
            let _e262 = uv_1[0u];
            let _e264 = count;
            let _e268 = uv_1[1u];
            let _e270 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e259) + _e262) / f32(_e264)), _e268), 0f);
            return step(_e258, _e270.x);
        } else {
            break;
        }
        continuing {
            let _e273 = i;
            i = (_e273 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e131 = (*g);
    let _e132 = (*g);
    let _e135 = (*g);
    let _e137 = (*c_3);
    d = ((1f + (_e131 * _e132)) - ((2f * _e135) * _e137));
    let _e140 = (*g);
    let _e141 = (*g);
    let _e144 = d;
    let _e146 = d;
    return ((1f - (_e140 * _e141)) / ((12.566371f * _e144) * sqrt(_e146)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e129 = (*index);
    let _e131 = (*index);
    let _e135 = textureLoad(localLightDataTexture, vec2<i32>((_e129 & 255i), (_e131 >> u32(8i))), 0i);
    return _e135;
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

    let _e170 = unnamed.localLights[0i][0u];
    if (_e170 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e174 = unnamed.localLights[1i];
    grid = _e174;
    let _e177 = unnamed.localLights[2i];
    slices = _e177;
    let _e178 = (*range);
    let _e180 = slices[0u];
    if (_e178 <= _e180) {
        local = 0i;
    } else {
        let _e182 = (*range);
        let _e184 = slices[0u];
        let _e188 = slices[1u];
        local = i32(floor((log((_e182 / _e184)) * _e188)));
    }
    let _e192 = local;
    slice = _e192;
    let _e193 = slice;
    let _e195 = grid[2u];
    if (_e193 >= i32(_e195)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e198 = slice;
    let _e200 = grid[1u];
    let _e204 = (*tile)[1u];
    let _e207 = grid[0u];
    let _e211 = (*tile)[0u];
    cluster = ((((_e198 * i32(_e200)) + _e204) * i32(_e207)) + _e211);
    let _e214 = grid[3u];
    let _e216 = cluster;
    param_11 = (i32(_e214) + (_e216 / 2i));
    let _e219 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e219;
    let _e220 = cluster;
    if ((_e220 & 1i) == 0i) {
        let _e223 = ranges;
        local_1 = _e223.xy;
    } else {
        let _e225 = ranges;
        local_1 = _e225.zw;
    }
    let _e227 = local_1;
    entry = _e227;
    let _e229 = entry[0u];
    first = i32(_e229);
    let _e232 = entry[1u];
    count_1 = i32(_e232);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e234 = k;
        let _e235 = count_1;
        if (_e234 < _e235) {
            let _e237 = first;
            let _e238 = k;
            item = (_e237 + _e238);
            let _e241 = slices[2u];
            let _e243 = item;
            param_12 = (i32(_e241) + (_e243 / 4i));
            let _e246 = lightTexel_u0028_i1_u003b((&param_12));
            let _e247 = item;
            let _e248 = (_e247 & 3i);
            i_1 = i32(select(select(select(_e246[0i], _e246[1i], (1i == _e248)), _e246[2i], (2i == _e248)), _e246[3i], (3i == _e248)));
            let _e264 = i_1;
            param_13 = (4i * _e264);
            let _e266 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e266;
            let _e267 = i_1;
            param_14 = ((4i * _e267) + 1i);
            let _e270 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e270;
            let _e271 = source;
            let _e273 = (*p_5);
            delta = (_e271.xyz - _e273);
            let _e275 = delta;
            let _e276 = delta;
            d2_ = dot(_e275, _e276);
            let _e279 = source[3u];
            let _e281 = source[3u];
            r2_ = (_e279 * _e281);
            let _e283 = d2_;
            let _e285 = d2_;
            let _e286 = r2_;
            if ((_e283 <= 0.00000000000000000001f) || (_e285 >= _e286)) {
                continue;
            }
            let _e289 = delta;
            let _e290 = d2_;
            toward = (_e289 * inverseSqrt(_e290));
            let _e293 = d2_;
            let _e294 = r2_;
            ratio = (_e293 / _e294);
            let _e296 = ratio;
            let _e297 = ratio;
            cutoff = max(0f, (1f - (_e296 * _e297)));
            let _e301 = cutoff;
            let _e302 = cutoff;
            let _e304 = d2_;
            attenuation = ((_e301 * _e302) / max(_e304, 0.01f));
            let _e307 = i_1;
            param_15 = ((4i * _e307) + 3i);
            let _e310 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e310;
            let _e312 = intensity[3u];
            if (_e312 > 0.5f) {
                let _e314 = i_1;
                param_16 = ((4i * _e314) + 2i);
                let _e317 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e317;
                let _e318 = cone;
                let _e320 = toward;
                angle = dot(_e318.xyz, -(_e320));
                let _e323 = angle;
                let _e325 = cone[3u];
                if (_e323 <= _e325) {
                    continue;
                }
                let _e328 = settings[0u];
                let _e330 = cone[3u];
                if (_e328 > _e330) {
                    let _e333 = cone[3u];
                    let _e335 = settings[0u];
                    let _e336 = angle;
                    let _e338 = attenuation;
                    attenuation = (_e338 * smoothstep(_e333, _e335, _e336));
                }
            }
            let _e340 = intensity;
            let _e343 = settings[2u];
            let _e345 = attenuation;
            let _e347 = (*ray);
            let _e348 = toward;
            let _e350 = (*g_1);
            param_17 = _e350;
            param_18 = dot(_e347, _e348);
            let _e351 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e353 = sum;
            sum = (_e353 + (((_e340.xyz * _e343) * _e345) * _e351));
            continue;
        } else {
            break;
        }
        continuing {
            let _e355 = k;
            k = (_e355 + 1i);
        }
    }
    let _e357 = sum;
    return _e357;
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

    let _e151 = unnamed_1.fogData[5i];
    let _e157 = unnamed.weatherData[1i][2u];
    let _e160 = unnamed.weatherData[3i];
    sky = ((_e151.xyz * 3.1415927f) + (_e160.xyz * _e157));
    let _e167 = unnamed_1.fogData[4i][1u];
    if (_e167 > 0f) {
        let _e172 = unnamed_1.fogData[4i][1u];
        let _e174 = (*p_6);
        param_19 = _e174;
        let _e175 = (*t_1);
        param_20 = _e175;
        let _e176 = (*tile_1);
        param_21 = _e176;
        let _e177 = (*ray_1);
        param_22 = _e177;
        param_23 = 0f;
        let _e178 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e180 = sky;
        sky = (_e180 + (_e178 * (_e172 * 4f)));
    }
    let _e183 = (*l_1)[1u];
    lit = (0.5f * max(_e183, 0f));
    let _e186 = lit;
    if (_e186 > 0f) {
        let _e188 = (*p_6);
        param_24 = _e188;
        let _e189 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e190 = lit;
        lit = (_e190 * _e189);
    }
    let _e192 = (*clouds);
    let _e193 = lit;
    if (_e192 && (_e193 > 0f)) {
        let _e196 = (*p_6);
        param_25 = _e196;
        let _e197 = (*l_1);
        param_26 = _e197;
        let _e198 = (*time_2);
        param_27 = _e198;
        let _e201 = unnamed_1.fogData[6i];
        param_28 = _e201;
        let _e204 = unnamed_1.fogData[7i];
        param_29 = _e204;
        let _e205 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e206 = lit;
        lit = (_e206 * _e205);
    }
    let _e210 = unnamed.weatherData[20i];
    let _e212 = sky;
    let _e213 = (*sun);
    let _e214 = lit;
    let _e218 = unnamed_1.fogData[48i];
    return (_e210.xyz * (_e212 + (_e218.xyz * (_e213 * _e214))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e134 = unnamed.rainMap[2i][1u];
    side = i32(_e134);
    let _e136 = side;
    let _e138 = (*at);
    (*at) = (_e138 & vec2((_e136 - 1i)));
    let _e141 = (*layer_2);
    let _e142 = side;
    let _e148 = (*at)[0u];
    let _e153 = (*at)[1u];
    let _e155 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e141 * (_e142 >> u32(2i)))) + (_e148 >> u32(2i))), _e153), 0i);
    let _e157 = (*at)[0u];
    let _e158 = (_e157 & 3i);
    return select(select(select(_e155[0i], _e155[1i], (1i == _e158)), _e155[2i], (2i == _e158)), _e155[3i], (3i == _e158));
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
    var phi_602_: bool;

    let _e149 = (*layer_3);
    if (_e149 == 0i) {
        let _e154 = unnamed.rainMap[2i][2u];
        local_2 = _e154;
    } else {
        let _e158 = unnamed.rainMap[2i][3u];
        local_2 = _e158;
    }
    let _e159 = local_2;
    if (_e159 < 0.5f) {
        return 0f;
    }
    let _e161 = (*layer_3);
    let _e164 = unnamed.rainMap[_e161];
    window = _e164;
    let _e165 = (*p_7);
    let _e167 = window;
    let _e170 = (*p_7)[1u];
    let _e176 = unnamed.rainMap[2i][0u];
    let _e179 = (*n_1);
    at_1 = ((((_e165.xz + (_e167.zw * _e170)) / vec2(_e176)) + (_e179.xz * 1.5f)) - vec2(0.5f));
    let _e186 = (*p_7)[1u];
    let _e190 = unnamed.rainMap[2i][0u];
    let _e193 = (*n_1)[1u];
    height = (_e186 + ((1.5f * _e190) * _e193));
    let _e196 = at_1;
    first_1 = floor(_e196);
    let _e198 = first_1;
    let _e199 = window;
    inside = (_e198 - _e199.xy);
    let _e202 = inside;
    let _e204 = any((_e202 < vec2<f32>(0f, 0f)));
    phi_602_ = _e204;
    if !(_e204) {
        let _e206 = inside;
        let _e210 = unnamed.rainMap[2i][1u];
        phi_602_ = any((_e206 >= vec2((_e210 - 1f))));
    }
    let _e216 = phi_602_;
    if _e216 {
        return 0f;
    }
    let _e217 = first_1;
    texel = vec2<i32>(_e217);
    let _e219 = at_1;
    let _e220 = first_1;
    f_1 = (_e219 - _e220);
    let _e222 = texel;
    param_30 = _e222;
    let _e223 = (*layer_3);
    param_31 = _e223;
    let _e224 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_30), (&param_31));
    let _e225 = texel;
    param_32 = (_e225 + vec2<i32>(1i, 0i));
    let _e227 = (*layer_3);
    param_33 = _e227;
    let _e228 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_32), (&param_33));
    let _e229 = texel;
    param_34 = (_e229 + vec2<i32>(0i, 1i));
    let _e231 = (*layer_3);
    param_35 = _e231;
    let _e232 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e233 = texel;
    param_36 = (_e233 + vec2<i32>(1i, 1i));
    let _e235 = (*layer_3);
    param_37 = _e235;
    let _e236 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    above = vec4<f32>(_e224, _e228, _e232, _e236);
    let _e238 = above;
    let _e239 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e238 > vec4(_e239)));
    let _e244 = covered[0u];
    let _e246 = covered[1u];
    let _e248 = f_1[0u];
    let _e251 = covered[2u];
    let _e253 = covered[3u];
    let _e255 = f_1[0u];
    let _e258 = f_1[1u];
    return mix(mix(_e244, _e246, _e248), mix(_e251, _e253, _e255), _e258);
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

    let _e142 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e142);
    let _e146 = unnamed.weatherData[2i];
    let _e151 = unnamed.weatherData[3i][3u];
    slant = (_e146.xy / vec2(max(_e151, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e155 = i_2;
        if (_e155 < 8i) {
            let _e157 = i_2;
            let _e158 = count_2;
            if (_e157 >= _e158) {
                break;
            }
            let _e160 = i_2;
            let _e165 = unnamed.weatherData[(4i + (2i * _e160))];
            lo = _e165.xyz;
            let _e167 = i_2;
            let _e172 = unnamed.weatherData[(5i + (2i * _e167))];
            hi = _e172.xyz;
            let _e175 = lo[1u];
            let _e177 = (*p_8)[1u];
            h = (_e175 - _e177);
            let _e179 = h;
            if (_e179 < 0f) {
                continue;
            }
            let _e181 = (*p_8);
            let _e183 = slant;
            let _e184 = h;
            q_2 = (_e181.xz - (_e183 * _e184));
            let _e188 = q_2[0u];
            let _e190 = lo[0u];
            let _e193 = hi[0u];
            let _e195 = q_2[0u];
            let _e199 = q_2[1u];
            let _e201 = lo[2u];
            let _e204 = hi[2u];
            let _e206 = q_2[1u];
            inside_1 = min(min((_e188 - _e190), (_e193 - _e195)), min((_e199 - _e201), (_e204 - _e206)));
            let _e210 = h;
            edge = (0.08f + (0.03f * _e210));
            let _e213 = cover;
            let _e214 = edge;
            let _e216 = edge;
            let _e217 = inside_1;
            cover = max(_e213, smoothstep(-(_e214), _e216, _e217));
            continue;
        } else {
            break;
        }
        continuing {
            let _e220 = i_2;
            i_2 = (_e220 + 1i);
        }
    }
    let _e222 = cover;
    return _e222;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;

    let _e134 = (*p_9);
    param_38 = _e134;
    let _e135 = shelterCover_u0028_vf3_u003b((&param_38));
    let _e136 = (*p_9);
    param_39 = _e136;
    param_40 = vec3<f32>(0f, 1f, 0f);
    let _e137 = (*layer_4);
    param_41 = _e137;
    let _e138 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
    return max(_e135, _e138);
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
    var phi_1811_: bool;
    var phi_1955_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e204 = unnamed.weatherData[21i][0u];
    rain = _e204;
    let _e208 = unnamed.weatherData[21i][1u];
    snow = _e208;
    let _e209 = (*ray_2);
    let _e211 = (*ray_2);
    flat2_ = dot(_e209.xz, _e211.xz);
    let _e214 = rain;
    let _e215 = snow;
    let _e218 = flat2_;
    if (((_e214 + _e215) <= 0f) || (_e218 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e221 = flat2_;
    flatLength = sqrt(_e221);
    let _e224 = (*ray_2)[2u];
    let _e226 = (*ray_2)[0u];
    angle_1 = atan2(_e224, _e226);
    let _e229 = (*ray_2)[2u];
    let _e232 = (*ray_2)[0u];
    let _e234 = flatLength;
    tangent = (vec2<f32>(-(_e229), _e232) / vec2(_e234));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e237 = layer_5;
        if (_e237 < 6i) {
            let _e239 = layer_5;
            radius = (1.5f * exp2(f32(_e239)));
            let _e243 = radius;
            let _e244 = flatLength;
            t_2 = (_e243 / _e244);
            let _e246 = t_2;
            let _e247 = (*dist);
            if (_e246 >= _e247) {
                break;
            }
            let _e249 = (*eye);
            let _e250 = (*ray_2);
            let _e251 = t_2;
            p_10 = (_e249 + (_e250 * _e251));
            let _e254 = angle_1;
            let _e255 = radius;
            u = (_e254 * _e255);
            let _e257 = layer_5;
            seed = (f32(_e257) * 13.7f);
            let _e260 = covered_1;
            let _e262 = (*clearing);
            let _e264 = t_2;
            let _e265 = (*limit);
            seen = ((1f - _e260) * pow(max(_e262, 0.000001f), min((_e264 / _e265), 1f)));
            let _e270 = rain;
            if (_e270 > 0f) {
                let _e272 = radius;
                let _e274 = radius;
                around = floor(((6.2831855f * _e272) / (0.09f + (0.02f * _e274))));
                let _e279 = radius;
                let _e281 = around;
                width = ((6.2831855f * _e279) / _e281);
                let _e283 = u;
                let _e285 = p_10[1u];
                let _e288 = unnamed.weatherData[2i];
                let _e290 = tangent;
                let _e295 = width;
                x = ((_e283 + ((_e285 * dot(_e288.xy, _e290)) / 9f)) / _e295);
                let _e297 = x;
                let _e298 = floor(_e297);
                let _e299 = around;
                column = (_e298 - (floor((_e298 / _e299)) * _e299));
                let _e305 = p_10[1u];
                let _e306 = (*time_3);
                let _e310 = column;
                let _e311 = seed;
                param_42 = vec2<f32>(_e310, (_e311 + 5.3f));
                let _e314 = hash21_u0028_vf2_u003b((&param_42));
                y = (((_e305 + (9f * _e306)) / 1.2f) + _e314);
                let _e316 = column;
                let _e317 = y;
                let _e320 = seed;
                cell = (vec2<f32>(_e316, floor(_e317)) + vec2(_e320));
                let _e323 = cell;
                param_43 = _e323;
                let _e324 = hash21_u0028_vf2_u003b((&param_43));
                let _e325 = rain;
                if (_e324 < _e325) {
                    let _e327 = radius;
                    real = (0.0015f + (0.0005f * _e327));
                    let _e330 = real;
                    let _e331 = (*pixelAngle);
                    let _e332 = t_2;
                    let _e335 = width;
                    drawn = min(max(_e330, (_e331 * _e332)), (0.2f * _e335));
                    let _e338 = x;
                    let _e341 = cell;
                    param_44 = (_e341 + vec2(3.1f));
                    let _e344 = hash21_u0028_vf2_u003b((&param_44));
                    let _e348 = width;
                    let _e350 = drawn;
                    across = ((abs(((fract(_e338) - 0.2f) - (0.6f * _e344))) * _e348) / _e350);
                    let _e352 = y;
                    let _e354 = cell;
                    param_45 = (_e354 + vec2(7.7f));
                    let _e357 = hash21_u0028_vf2_u003b((&param_45));
                    along = (((fract(_e352) - (_e357 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e362 = across;
                    let _e365 = along;
                    let _e367 = along;
                    let _e372 = real;
                    let _e373 = drawn;
                    a_1 = ((max((1f - _e362), 0f) * clamp(((5f * _e365) * (1f - _e367)), 0f, 1f)) * min((_e372 / _e373), 1f));
                    let _e377 = cell;
                    param_46 = (_e377 + vec2(11.9f));
                    let _e380 = hash21_u0028_vf2_u003b((&param_46));
                    let _e383 = radius;
                    let _e385 = (*dist);
                    let _e386 = t_2;
                    let _e390 = a_1;
                    a_1 = (_e390 * ((0.3f * (0.5f + _e380)) * smoothstep(0f, (0.1f * _e383), (_e385 - _e386))));
                    let _e392 = a_1;
                    let _e393 = (_e392 > 0f);
                    phi_1811_ = _e393;
                    if _e393 {
                        let _e394 = p_10;
                        param_47 = _e394;
                        param_48 = 0i;
                        let _e395 = airCover_u0028_vf3_u003b_i1_u003b((&param_47), (&param_48));
                        phi_1811_ = (_e395 <= 0.5f);
                    }
                    let _e398 = phi_1811_;
                    if _e398 {
                        let _e399 = a_1;
                        let _e400 = seen;
                        let _e402 = p_10;
                        param_49 = _e402;
                        let _e403 = t_2;
                        param_50 = _e403;
                        let _e404 = (*ray_2);
                        param_51 = _e404;
                        let _e405 = (*l_2);
                        param_52 = _e405;
                        let _e406 = (*time_3);
                        param_53 = _e406;
                        let _e407 = (*tile_2);
                        param_54 = _e407;
                        let _e408 = (*clouds_1);
                        param_55 = _e408;
                        param_56 = 0.6f;
                        let _e409 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e411 = (*glow);
                        (*glow) = (_e411 + (_e409 * (_e399 * _e400)));
                    }
                }
            }
            let _e413 = snow;
            let _e415 = layer_5;
            if ((_e413 > 0f) && (_e415 < 4i)) {
                fall = 1.4f;
                let _e418 = u;
                let _e420 = p_10[1u];
                let _e423 = unnamed.weatherData[2i];
                let _e425 = tangent;
                let _e428 = fall;
                x_1 = (_e418 + ((_e420 * dot(_e423.xy, _e425)) / _e428));
                let _e432 = p_10[1u];
                let _e433 = fall;
                let _e434 = (*time_3);
                y_1 = (_e432 + (_e433 * _e434));
                let _e437 = x_1;
                let _e438 = y_1;
                let _e443 = seed;
                cell_1 = ((floor((vec2<f32>(_e437, _e438) / vec2(0.35f))) + vec2(_e443)) + vec2(41f));
                let _e448 = cell_1;
                param_57 = _e448;
                let _e449 = hash21_u0028_vf2_u003b((&param_57));
                let _e450 = snow;
                if (_e449 < _e450) {
                    let _e452 = x_1;
                    let _e453 = y_1;
                    let _e460 = cell_1;
                    param_58 = (_e460 + vec2(1.3f));
                    let _e463 = hash21_u0028_vf2_u003b((&param_58));
                    let _e464 = cell_1;
                    param_59 = (_e464 + vec2(9.1f));
                    let _e467 = hash21_u0028_vf2_u003b((&param_59));
                    center = (((floor((vec2<f32>(_e452, _e453) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e463, _e467) * 0.6f)) * 0.35f);
                    let _e472 = (*time_3);
                    let _e474 = cell_1;
                    param_60 = (_e474 + vec2(4.4f));
                    let _e477 = hash21_u0028_vf2_u003b((&param_60));
                    let _e483 = center[0u];
                    center[0u] = (_e483 + (0.06f * sin(((_e472 * 1.7f) + (6.28f * _e477)))));
                    let _e486 = x_1;
                    let _e487 = y_1;
                    let _e489 = center;
                    let _e492 = radius;
                    r = (length((vec2<f32>(_e486, _e487) - _e489)) / (0.012f + (0.004f * _e492)));
                    let _e496 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e496)) * 0.85f);
                    let _e500 = a_2;
                    let _e501 = (_e500 > 0f);
                    phi_1955_ = _e501;
                    if _e501 {
                        let _e502 = p_10;
                        param_61 = _e502;
                        param_62 = 1i;
                        let _e503 = airCover_u0028_vf3_u003b_i1_u003b((&param_61), (&param_62));
                        phi_1955_ = (_e503 <= 0.5f);
                    }
                    let _e506 = phi_1955_;
                    if _e506 {
                        let _e507 = a_2;
                        let _e508 = covered_1;
                        let _e512 = p_10;
                        param_63 = _e512;
                        let _e513 = t_2;
                        param_64 = _e513;
                        let _e514 = (*ray_2);
                        param_65 = _e514;
                        let _e515 = (*l_2);
                        param_66 = _e515;
                        let _e516 = (*time_3);
                        param_67 = _e516;
                        let _e517 = (*tile_2);
                        param_68 = _e517;
                        let _e518 = (*clouds_1);
                        param_69 = _e518;
                        param_70 = 1f;
                        let _e519 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                        let _e521 = sum_1;
                        sum_1 = (_e521 + (_e519 * ((_e507 * (1f - _e508)) * 0.9f)));
                        let _e523 = a_2;
                        let _e524 = covered_1;
                        let _e527 = covered_1;
                        covered_1 = (_e527 + (_e523 * (1f - _e524)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e529 = layer_5;
            layer_5 = (_e529 + 1i);
        }
    }
    let _e531 = sum_1;
    let _e532 = covered_1;
    return vec4<f32>(_e531.x, _e531.y, _e531.z, _e532);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e129 = (*h_1);
    let _e131 = (*h_1);
    return (smoothstep(0f, 0.25f, _e129) * smoothstep(1f, 0.55f, _e131));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_3: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e130 = (*v);
    let _e131 = (*q_3);
    let _e133 = (*q_3);
    let _e135 = (*v);
    let _e138 = (*q_3)[3u];
    let _e139 = (*v);
    return (_e130 + (cross(_e131.xyz, (cross(_e133.xyz, _e135) + (_e139 * _e138))) * 2f));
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

    let _e145 = (*v_1);
    let _e151 = unnamed_1.fogData[((8i + (5i * _e145)) + 0i)];
    sphere = _e151;
    let _e152 = (*v_1);
    let _e158 = unnamed_1.fogData[((8i + (5i * _e152)) + 2i)];
    motion_2 = _e158;
    let _e159 = (*v_1);
    let _e165 = unnamed_1.fogData[((8i + (5i * _e159)) + 4i)];
    box = _e165;
    let _e166 = (*p_11);
    let _e167 = sphere;
    local_3 = (_e166 - _e167.xyz);
    let _e170 = local_3;
    let _e171 = local_3;
    let _e174 = sphere[3u];
    let _e176 = sphere[3u];
    r2_1 = (dot(_e170, _e171) / (_e174 * _e176));
    let _e179 = (*v_1);
    let _e186 = unnamed_1.fogData[((8i + (5i * _e179)) + 1i)][3u];
    density = _e186;
    let _e187 = r2_1;
    let _e189 = density;
    if ((_e187 >= 1f) || (_e189 <= 0f)) {
        return 0f;
    }
    let _e193 = box[0u];
    if (_e193 > 0f) {
        let _e195 = box;
        let _e197 = (*v_1);
        let _e203 = unnamed_1.fogData[((8i + (5i * _e197)) + 3i)];
        param_71 = _e203;
        let _e204 = local_3;
        param_72 = _e204;
        let _e205 = turn_u0028_vf4_u003b_vf3_u003b((&param_71), (&param_72));
        inside_2 = (_e195.xyz - abs(_e205));
        let _e208 = inside_2;
        if any((_e208 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e211 = box;
        let _e214 = box[3u];
        let _e219 = inside_2;
        edge_1 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e211.xyz, vec3(_e214)), vec3(0.000001f)), _e219);
        let _e222 = edge_1[0u];
        let _e224 = edge_1[1u];
        let _e227 = edge_1[2u];
        let _e229 = density;
        density = (_e229 * ((_e222 * _e224) * _e227));
    } else {
        let _e231 = r2_1;
        let _e233 = r2_1;
        let _e236 = density;
        density = (_e236 * ((1f - _e231) * (1f - _e233)));
    }
    let _e239 = motion_2[3u];
    if (_e239 > 0f) {
        let _e241 = local_3;
        let _e242 = motion_2;
        let _e244 = (*time_4);
        let _e248 = sphere[3u];
        w = ((_e241 - (_e242.xyz * _e244)) * (3f / _e248));
        let _e251 = w;
        param_73 = (_e251.xz + vec2(1.7f));
        let _e255 = noise2_u0028_vf2_u003b((&param_73));
        let _e256 = w;
        param_74 = ((_e256.xy * 1.3f) + vec2(4.1f));
        let _e261 = noise2_u0028_vf2_u003b((&param_74));
        billow = (0.5f * (_e255 + _e261));
        let _e264 = billow;
        let _e268 = motion_2[3u];
        let _e270 = density;
        density = (_e270 * mix(1f, (0.3f + (1.4f * _e264)), _e268));
    }
    let _e272 = density;
    return _e272;
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_1: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span: vec2<f32>;
    var v_2: i32;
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
    var first_2: f32;
    var last: f32;

    let _e147 = (*limit_1);
    span = vec2<f32>(_e147, 0f);
    v_2 = 0i;
    loop {
        let _e149 = v_2;
        if (_e149 < 8i) {
            let _e151 = v_2;
            let _e152 = (*volumes);
            if (_e151 >= _e152) {
                break;
            }
            let _e154 = v_2;
            let _e160 = unnamed_1.fogData[((8i + (5i * _e154)) + 4i)];
            size = _e160.xyz;
            let _e163 = size[0u];
            if (_e163 <= 0f) {
                continue;
            }
            let _e165 = v_2;
            let _e169 = (*eye_1);
            let _e170 = v_2;
            let _e176 = unnamed_1.fogData[((8i + (5i * _e170)) + 0i)];
            let _e181 = unnamed_1.fogData[((8i + (5i * _e165)) + 3i)];
            param_75 = _e181;
            param_76 = (_e169 - _e176.xyz);
            let _e182 = turn_u0028_vf4_u003b_vf3_u003b((&param_75), (&param_76));
            from_ = _e182;
            let _e183 = v_2;
            let _e189 = unnamed_1.fogData[((8i + (5i * _e183)) + 3i)];
            param_77 = _e189;
            let _e190 = (*ray_3);
            param_78 = _e190;
            let _e191 = turn_u0028_vf4_u003b_vf3_u003b((&param_77), (&param_78));
            along_1 = _e191;
            let _e192 = along_1;
            let _e193 = along_1;
            along_1 = select(_e192, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e193) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
            let _e197 = size;
            let _e199 = from_;
            let _e201 = along_1;
            a_3 = ((-(_e197) - _e199) / _e201);
            let _e203 = size;
            let _e204 = from_;
            let _e206 = along_1;
            b = ((_e203 - _e204) / _e206);
            let _e208 = a_3;
            let _e209 = b;
            near = min(_e208, _e209);
            let _e211 = a_3;
            let _e212 = b;
            far = max(_e211, _e212);
            let _e215 = near[0u];
            let _e217 = near[1u];
            let _e220 = near[2u];
            first_2 = max(max(_e215, _e217), max(_e220, 0f));
            let _e224 = far[0u];
            let _e226 = far[1u];
            let _e229 = far[2u];
            let _e230 = (*limit_1);
            last = min(min(_e224, _e226), min(_e229, _e230));
            let _e233 = last;
            let _e234 = first_2;
            if (_e233 > _e234) {
                let _e237 = span[0u];
                let _e238 = first_2;
                let _e241 = span[1u];
                let _e242 = last;
                span = vec2<f32>(min(_e237, _e238), max(_e241, _e242));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e245 = v_2;
            v_2 = (_e245 + 1i);
        }
    }
    let _e247 = span;
    return _e247;
}

fn dither_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    let _e129 = (*p_12);
    return fract((52.982918f * fract(dot(_e129, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e132 = (*v_3);
    let _e133 = (*v_3);
    length2_ = dot(_e132, _e133);
    let _e135 = length2_;
    if (_e135 > 0.00000000000000000001f) {
        let _e137 = (*v_3);
        let _e138 = length2_;
        local_4 = (_e137 * inverseSqrt(_e138));
    } else {
        let _e141 = (*fallback);
        local_4 = _e141;
    }
    let _e142 = local_4;
    return _e142;
}

fn main_1() {
    var size_1: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var d_1: f32;
    var sky_1: bool;
    var hit: vec4<f32>;
    var eye_2: vec3<f32>;
    var l_3: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var sunScale: f32;
    var local_5: f32;
    var path: vec3<f32>;
    var dist_1: f32;
    var ray_4: vec3<f32>;
    var time_5: f32;
    var g_2: f32;
    var limit_2: f32;
    var steps: i32;
    var rows: vec2<f32>;
    var offset: f32;
    var param_81: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_3: vec2<i32>;
    var volumes_1: i32;
    var span_1: vec2<f32>;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: f32;
    var param_85: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_6: f32;
    var enter: f32;
    var local_7: f32;
    var leave: f32;
    var clouds_2: bool;
    var sunPhase: f32;
    var param_86: f32;
    var param_87: f32;
    var rainHaze: f32;
    var snowHaze: f32;
    var scattered: vec3<f32>;
    var transmittance: f32;
    var k_1: i32;
    var share: f32;
    var t_3: f32;
    var dt: f32;
    var within: bool;
    var local_8: f32;
    var p_13: vec3<f32>;
    var fog: f32;
    var param_88: vec3<f32>;
    var param_89: i32;
    var param_90: vec3<f32>;
    var param_91: i32;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v_4: i32;
    var density_1: f32;
    var param_92: i32;
    var param_93: vec3<f32>;
    var param_94: f32;
    var material: vec4<f32>;
    var sun_1: f32;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: f32;
    var param_99: vec4<f32>;
    var param_100: vec4<f32>;
    var light: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: vec2<i32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var fade: f32;
    var clearing_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var start: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_106: f32;
    var param_107: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_14: vec3<f32>;
    var h_2: f32;
    var cover_1: f32;
    var param_108: vec2<f32>;
    var param_109: f32;
    var param_110: vec4<f32>;
    var param_111: vec4<f32>;
    var density_2: f32;
    var param_112: f32;
    var above_1: f32;
    var sunlit: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: f32;
    var param_117: vec3<f32>;
    var param_118: vec2<i32>;
    var param_119: bool;
    var param_120: f32;
    var param_121: f32;
    var param_122: f32;
    var param_123: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_9: vec3<f32>;
    var param_124: vec3<f32>;
    var added: vec3<f32>;
    var param_125: vec3<f32>;
    var veil: f32;
    var phi_2120_: bool;
    var phi_2265_: bool;
    var phi_2560_: bool;

    let _e258 = textureDimensions(sceneDepthTexture, 0i);
    size_1 = vec2<i32>(_e258);
    let _e260 = gl_FragCoord_1;
    let _e263 = size_1;
    texel_1 = min(vec2<i32>(_e260.xy), (_e263 - vec2(1i)));
    let _e267 = gl_FragCoord_1;
    let _e269 = size_1;
    ndc = (((_e267.xy / vec2<f32>(_e269)) * 2f) - vec2(1f));
    let _e276 = ndc[1u];
    ndc[1u] = -(_e276);
    let _e279 = texel_1;
    let _e280 = textureLoad(sceneDepthTexture, _e279, 0i);
    d_1 = _e280.x;
    let _e282 = d_1;
    sky_1 = (_e282 >= 0.9999998f);
    let _e286 = unnamed_1.fogMatrices[0i];
    let _e287 = ndc;
    let _e288 = d_1;
    hit = (_e286 * vec4<f32>(_e287.x, _e287.y, _e288, 1f));
    let _e295 = unnamed_1.fogData[0i];
    eye_2 = _e295.xyz;
    let _e299 = unnamed_1.fogData[1i];
    param_79 = _e299.xyz;
    param_80 = vec3<f32>(0f, 0f, 0f);
    let _e301 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_79), (&param_80));
    l_3 = _e301;
    let _e302 = l_3;
    let _e303 = l_3;
    if (dot(_e302, _e303) > 0f) {
        let _e309 = unnamed_1.fogData[4i][0u];
        local_5 = _e309;
    } else {
        local_5 = 0f;
    }
    let _e310 = local_5;
    sunScale = _e310;
    let _e311 = hit;
    let _e314 = hit[3u];
    let _e317 = eye_2;
    path = ((_e311.xyz / vec3(_e314)) - _e317);
    let _e319 = path;
    dist_1 = length(_e319);
    let _e321 = dist_1;
    let _e323 = !((_e321 > 0.00001f));
    phi_2120_ = _e323;
    if !(_e323) {
        let _e325 = dist_1;
        phi_2120_ = !((_e325 < 1000000000000000000000000000000f));
    }
    let _e329 = phi_2120_;
    if _e329 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e330 = path;
    let _e331 = dist_1;
    ray_4 = (_e330 / vec3(_e331));
    let _e337 = unnamed_1.fogData[0i][3u];
    time_5 = _e337;
    let _e341 = unnamed_1.fogData[3i][2u];
    g_2 = _e341;
    let _e342 = dist_1;
    let _e346 = unnamed_1.fogData[3i][3u];
    limit_2 = min(_e342, _e346);
    let _e351 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e351), 1i);
    let _e354 = gl_FragCoord_1;
    rows = _e354.xy;
    let _e357 = size_1[1u];
    let _e360 = rows[1u];
    rows[1u] = (f32(_e357) - _e360);
    let _e363 = rows;
    param_81 = _e363;
    let _e364 = dither_u0028_vf2_u003b((&param_81));
    offset = _e364;
    let _e367 = unnamed.localLights[1i];
    grid_1 = _e367;
    let _e368 = ndc;
    let _e372 = grid_1;
    let _e376 = grid_1;
    tile_3 = vec2<i32>(clamp(floor((((_e368 * 0.5f) + vec2(0.5f)) * _e372.xy)), vec2<f32>(0f, 0f), max((_e376.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e386 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e386);
    let _e388 = eye_2;
    param_82 = _e388;
    let _e389 = ray_4;
    param_83 = _e389;
    let _e390 = limit_2;
    param_84 = _e390;
    let _e391 = volumes_1;
    param_85 = _e391;
    let _e392 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_82), (&param_83), (&param_84), (&param_85));
    span_1 = _e392;
    let _e393 = limit_2;
    let _e394 = steps;
    even = (_e393 / f32(_e394));
    let _e398 = span_1[1u];
    let _e400 = span_1[0u];
    crossed = max((_e398 - _e400), 0f);
    let _e403 = crossed;
    let _e404 = limit_2;
    let _e408 = crossed;
    let _e410 = crossed;
    let _e411 = even;
    extra = (((0.5f * (1f - (_e403 / _e404))) * _e408) / (_e410 + _e411));
    let _e414 = extra;
    let _e416 = limit_2;
    sparse = ((1f - _e414) / _e416);
    let _e418 = crossed;
    if (_e418 > 0f) {
        let _e420 = sparse;
        let _e421 = extra;
        let _e422 = crossed;
        local_6 = (_e420 + (_e421 / _e422));
    } else {
        let _e425 = sparse;
        local_6 = _e425;
    }
    let _e426 = local_6;
    dense = _e426;
    let _e427 = crossed;
    if (_e427 > 0f) {
        let _e430 = span_1[0u];
        let _e431 = sparse;
        local_7 = (_e430 * _e431);
    } else {
        local_7 = 2f;
    }
    let _e433 = local_7;
    enter = _e433;
    let _e434 = enter;
    let _e435 = crossed;
    let _e436 = dense;
    leave = (_e434 + (_e435 * _e436));
    let _e442 = unnamed_1.fogData[6i][1u];
    let _e443 = (_e442 > 0f);
    phi_2265_ = _e443;
    if _e443 {
        let _e447 = unnamed_1.fogData[7i][3u];
        phi_2265_ = (_e447 > 0f);
    }
    let _e450 = phi_2265_;
    clouds_2 = _e450;
    let _e451 = sunScale;
    let _e453 = ray_4;
    let _e454 = l_3;
    let _e456 = g_2;
    param_86 = _e456;
    param_87 = dot(_e453, _e454);
    let _e457 = phase_u0028_f1_u003b_f1_u003b((&param_86), (&param_87));
    sunPhase = ((3.1415927f * _e451) * _e457);
    let _e462 = unnamed.weatherData[0i][3u];
    rainHaze = (0.012f * _e462);
    let _e467 = unnamed.weatherData[2i][2u];
    snowHaze = (0.03f * _e467);
    scattered = vec3<f32>(0f, 0f, 0f);
    transmittance = 1f;
    k_1 = 0i;
    loop {
        let _e469 = k_1;
        if (_e469 < 256i) {
            let _e471 = k_1;
            let _e472 = steps;
            if (_e471 >= _e472) {
                break;
            }
            let _e474 = k_1;
            let _e476 = offset;
            let _e478 = steps;
            share = ((f32(_e474) + _e476) / f32(_e478));
            let _e481 = share;
            let _e482 = sparse;
            t_3 = (_e481 / _e482);
            let _e484 = even;
            dt = _e484;
            let _e485 = extra;
            if (_e485 > 0f) {
                let _e487 = share;
                let _e488 = enter;
                let _e490 = share;
                let _e491 = leave;
                within = ((_e487 >= _e488) && (_e490 < _e491));
                let _e494 = share;
                let _e495 = enter;
                if (_e494 >= _e495) {
                    let _e497 = within;
                    if _e497 {
                        let _e499 = span_1[0u];
                        let _e500 = share;
                        let _e501 = enter;
                        let _e503 = dense;
                        local_8 = (_e499 + ((_e500 - _e501) / _e503));
                    } else {
                        let _e507 = span_1[1u];
                        let _e508 = share;
                        let _e509 = leave;
                        let _e511 = sparse;
                        local_8 = (_e507 + ((_e508 - _e509) / _e511));
                    }
                    let _e514 = local_8;
                    t_3 = _e514;
                }
                let _e515 = steps;
                let _e517 = within;
                let _e518 = dense;
                let _e519 = sparse;
                dt = (1f / (f32(_e515) * select(_e519, _e518, _e517)));
            }
            let _e523 = eye_2;
            let _e524 = ray_4;
            let _e525 = t_3;
            p_13 = (_e523 + (_e524 * _e525));
            let _e531 = unnamed_1.fogData[2i][3u];
            let _e535 = unnamed_1.fogData[3i][1u];
            let _e538 = p_13[1u];
            let _e542 = unnamed_1.fogData[3i][0u];
            fog = (_e531 * exp((-(_e535) * max((_e538 - _e542), 0f))));
            let _e548 = rainHaze;
            if (_e548 > 0f) {
                let _e550 = rainHaze;
                let _e551 = p_13;
                param_88 = _e551;
                param_89 = 0i;
                let _e552 = airCover_u0028_vf3_u003b_i1_u003b((&param_88), (&param_89));
                let _e555 = fog;
                fog = (_e555 + (_e550 * (1f - _e552)));
            }
            let _e557 = snowHaze;
            if (_e557 > 0f) {
                let _e559 = snowHaze;
                let _e560 = p_13;
                param_90 = _e560;
                param_91 = 1i;
                let _e561 = airCover_u0028_vf3_u003b_i1_u003b((&param_90), (&param_91));
                let _e564 = fog;
                fog = (_e564 + (_e559 * (1f - _e561)));
            }
            let _e566 = fog;
            extinction = _e566;
            let _e569 = unnamed_1.fogData[2i];
            let _e571 = fog;
            albedo = (_e569.xyz * _e571);
            v_4 = 0i;
            loop {
                let _e573 = v_4;
                if (_e573 < 8i) {
                    let _e575 = v_4;
                    let _e576 = volumes_1;
                    if (_e575 >= _e576) {
                        break;
                    }
                    let _e578 = v_4;
                    param_92 = _e578;
                    let _e579 = p_13;
                    param_93 = _e579;
                    let _e580 = time_5;
                    param_94 = _e580;
                    let _e581 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_92), (&param_93), (&param_94));
                    density_1 = _e581;
                    let _e582 = density_1;
                    if (_e582 <= 0f) {
                        continue;
                    }
                    let _e584 = v_4;
                    let _e590 = unnamed_1.fogData[((8i + (5i * _e584)) + 1i)];
                    material = _e590;
                    let _e591 = density_1;
                    let _e592 = extinction;
                    extinction = (_e592 + _e591);
                    let _e594 = material;
                    let _e596 = density_1;
                    let _e598 = albedo;
                    albedo = (_e598 + (_e594.xyz * _e596));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e600 = v_4;
                    v_4 = (_e600 + 1i);
                }
            }
            let _e602 = extinction;
            if (_e602 <= 0.0000001f) {
                continue;
            }
            let _e604 = p_13;
            param_95 = _e604;
            let _e605 = sunShadow_u0028_vf3_u003b((&param_95));
            sun_1 = _e605;
            let _e606 = clouds_2;
            let _e607 = sun_1;
            if (_e606 && (_e607 > 0f)) {
                let _e610 = p_13;
                param_96 = _e610;
                let _e611 = l_3;
                param_97 = _e611;
                let _e612 = time_5;
                param_98 = _e612;
                let _e615 = unnamed_1.fogData[6i];
                param_99 = _e615;
                let _e618 = unnamed_1.fogData[7i];
                param_100 = _e618;
                let _e619 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100));
                let _e620 = sun_1;
                sun_1 = (_e620 * _e619);
            }
            let _e622 = sunPhase;
            let _e623 = sun_1;
            let _e627 = unnamed_1.fogData[48i];
            let _e632 = unnamed_1.fogData[5i];
            light = ((_e627.xyz * (_e622 * _e623)) + _e632.xyz);
            let _e638 = unnamed_1.fogData[4i][1u];
            if (_e638 > 0f) {
                let _e643 = unnamed_1.fogData[4i][1u];
                let _e644 = p_13;
                param_101 = _e644;
                let _e645 = t_3;
                param_102 = _e645;
                let _e646 = tile_3;
                param_103 = _e646;
                let _e647 = ray_4;
                param_104 = _e647;
                let _e648 = g_2;
                param_105 = _e648;
                let _e649 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105));
                let _e651 = light;
                light = (_e651 + (_e649 * _e643));
            }
            let _e653 = extinction;
            let _e655 = dt;
            fade = exp((-(_e653) * _e655));
            let _e658 = transmittance;
            let _e659 = albedo;
            let _e661 = light;
            let _e663 = fade;
            let _e666 = extinction;
            let _e669 = scattered;
            scattered = (_e669 + ((((_e659 * _e658) * _e661) * (1f - _e663)) / vec3(_e666)));
            let _e671 = fade;
            let _e672 = transmittance;
            transmittance = (_e672 * _e671);
            continue;
        } else {
            break;
        }
        continuing {
            let _e674 = k_1;
            k_1 = (_e674 + 1i);
        }
    }
    let _e676 = transmittance;
    clearing_1 = _e676;
    let _e677 = sky_1;
    let _e678 = clouds_2;
    let _e679 = (_e677 && _e678);
    phi_2560_ = _e679;
    if _e679 {
        let _e681 = ray_4[1u];
        phi_2560_ = (_e681 > 0.01f);
    }
    let _e684 = phi_2560_;
    if _e684 {
        let _e688 = unnamed_1.fogData[6i][0u];
        let _e690 = eye_2[1u];
        let _e693 = ray_4[1u];
        lo_1 = ((_e688 - _e690) / _e693);
        let _e698 = unnamed_1.fogData[6i][0u];
        let _e702 = unnamed_1.fogData[6i][1u];
        let _e705 = eye_2[1u];
        let _e708 = ray_4[1u];
        hi_1 = (((_e698 + _e702) - _e705) / _e708);
        let _e710 = lo_1;
        let _e711 = hi_1;
        start = max(min(_e710, _e711), 0f);
        let _e714 = lo_1;
        let _e715 = hi_1;
        let _e717 = start;
        let _e721 = unnamed_1.fogData[6i][1u];
        let _e724 = ray_4[1u];
        end = min(max(_e714, _e715), (_e717 + ((4f * _e721) / max(_e724, 0.2f))));
        let _e730 = ray_4[1u];
        horizon = smoothstep(0.01f, 0.12f, _e730);
        let _e732 = end;
        let _e733 = start;
        let _e735 = horizon;
        if ((_e732 > _e733) && (_e735 > 0f)) {
            let _e738 = steps;
            cloudSteps = max((_e738 / 2i), 4i);
            let _e741 = end;
            let _e742 = start;
            let _e744 = cloudSteps;
            ct = ((_e741 - _e742) / f32(_e744));
            let _e747 = sunScale;
            let _e749 = ray_4;
            let _e750 = l_3;
            param_106 = 0.5f;
            param_107 = dot(_e749, _e750);
            let _e752 = phase_u0028_f1_u003b_f1_u003b((&param_106), (&param_107));
            cloudPhase = ((3.1415927f * _e747) * (0.12f + _e752));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e755 = k_2;
                if (_e755 < 128i) {
                    let _e757 = k_2;
                    let _e758 = cloudSteps;
                    if (_e757 >= _e758) {
                        break;
                    }
                    let _e760 = eye_2;
                    let _e761 = ray_4;
                    let _e762 = start;
                    let _e763 = k_2;
                    let _e765 = offset;
                    let _e767 = ct;
                    p_14 = (_e760 + (_e761 * (_e762 + ((f32(_e763) + _e765) * _e767))));
                    let _e773 = p_14[1u];
                    let _e777 = unnamed_1.fogData[6i][0u];
                    let _e782 = unnamed_1.fogData[6i][1u];
                    h_2 = ((_e773 - _e777) / _e782);
                    let _e784 = p_14;
                    param_108 = _e784.xz;
                    let _e786 = time_5;
                    param_109 = _e786;
                    let _e789 = unnamed_1.fogData[6i];
                    param_110 = _e789;
                    let _e792 = unnamed_1.fogData[7i];
                    param_111 = _e792;
                    let _e793 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_108), (&param_109), (&param_110), (&param_111));
                    cover_1 = _e793;
                    let _e794 = horizon;
                    let _e795 = cover_1;
                    let _e797 = h_2;
                    param_112 = _e797;
                    let _e798 = cloudProfile_u0028_f1_u003b((&param_112));
                    let _e803 = unnamed_1.fogData[6i][3u];
                    density_2 = (((_e794 * _e795) * _e798) * _e803);
                    let _e805 = density_2;
                    if (_e805 <= 0.0000001f) {
                        continue;
                    }
                    let _e807 = cover_1;
                    let _e811 = unnamed_1.fogData[6i][3u];
                    let _e816 = unnamed_1.fogData[6i][1u];
                    let _e818 = h_2;
                    let _e824 = l_3[1u];
                    above_1 = (((((_e807 * _e811) * _e816) * max((1f - _e818), 0f)) * 0.6f) / max(_e824, 0.05f));
                    let _e827 = above_1;
                    let _e830 = above_1;
                    let _e836 = l_3[1u];
                    sunlit = (max(exp(-(_e827)), (0.3f * exp((-0.25f * _e830)))) * step(0f, _e836));
                    let _e839 = cloudPhase;
                    let _e840 = sunlit;
                    let _e844 = unnamed_1.fogData[48i];
                    let _e849 = unnamed_1.fogData[5i];
                    light_1 = ((_e844.xyz * (_e839 * _e840)) + (_e849.xyz * 3f));
                    let _e853 = density_2;
                    let _e855 = ct;
                    s = exp((-(_e853) * _e855));
                    let _e858 = cloudTransmittance;
                    let _e859 = light_1;
                    let _e861 = s;
                    let _e864 = cloudLight;
                    cloudLight = (_e864 + ((_e859 * _e858) * (1f - _e861)));
                    let _e866 = s;
                    let _e867 = cloudTransmittance;
                    cloudTransmittance = (_e867 * _e866);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e869 = k_2;
                    k_2 = (_e869 + 1i);
                }
            }
            let _e871 = transmittance;
            let _e872 = cloudLight;
            let _e874 = scattered;
            scattered = (_e874 + (_e872 * _e871));
            let _e876 = cloudTransmittance;
            let _e877 = transmittance;
            transmittance = (_e877 * _e876);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e882 = unnamed.weatherData[21i][0u];
    let _e886 = unnamed.weatherData[21i][1u];
    if ((_e882 + _e886) > 0f) {
        let _e892 = unnamed_1.fogMatrices[0i][0];
        let _e897 = size_1[0u];
        let _e900 = hit[3u];
        let _e902 = dist_1;
        pixelAngle_1 = ((2f * length(_e892.xyz)) / (f32(_e897) * max((abs(_e900) * _e902), 0.00000000000000000001f)));
        let _e907 = eye_2;
        param_113 = _e907;
        let _e908 = ray_4;
        param_114 = _e908;
        let _e909 = dist_1;
        param_115 = _e909;
        let _e910 = time_5;
        param_116 = _e910;
        let _e911 = l_3;
        param_117 = _e911;
        let _e912 = tile_3;
        param_118 = _e912;
        let _e913 = clouds_2;
        param_119 = _e913;
        let _e914 = clearing_1;
        param_120 = _e914;
        let _e915 = limit_2;
        param_121 = _e915;
        let _e916 = pixelAngle_1;
        param_122 = _e916;
        let _e917 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122), (&param_123));
        let _e918 = param_123;
        glow_1 = _e918;
        flakes = _e917;
        let _e919 = scattered;
        let _e921 = flakes[3u];
        let _e924 = flakes;
        scattered = ((_e919 * (1f - _e921)) + _e924.xyz);
        let _e928 = flakes[3u];
        let _e930 = transmittance;
        transmittance = (_e930 * (1f - _e928));
        let _e935 = unnamed_1.fogData[1i][3u];
        let _e936 = glow_1;
        glow_1 = (_e936 * _e935);
    }
    let _e938 = scattered;
    let _e942 = unnamed_1.fogData[1i][3u];
    radiance = (_e938 * _e942);
    let _e947 = unnamed_1.fogData[4i][3u];
    if (_e947 > 0.5f) {
        let _e949 = radiance;
        let _e950 = glow_1;
        let _e954 = clamp((_e949 + _e950), vec3(0f), vec3(65504f));
        let _e955 = transmittance;
        pixel = vec4<f32>(_e954.x, _e954.y, _e954.z, _e955);
        return;
    }
    let _e960 = transmittance;
    coverage = (1f - _e960);
    let _e962 = coverage;
    if (_e962 > 0.00001f) {
        let _e964 = radiance;
        let _e965 = coverage;
        param_124 = (_e964 / vec3(_e965));
        let _e968 = linearToSrgb_u0028_vf3_u003b((&param_124));
        let _e969 = coverage;
        local_9 = (_e968 * _e969);
    } else {
        local_9 = vec3<f32>(0f, 0f, 0f);
    }
    let _e971 = local_9;
    display = _e971;
    let _e972 = display;
    let _e973 = offset;
    let _e976 = coverage;
    display = max((_e972 + vec3((((_e973 - 0.5f) / 255f) * _e976))), vec3(0f));
    let _e982 = glow_1;
    param_125 = _e982;
    let _e983 = linearToSrgb_u0028_vf3_u003b((&param_125));
    added = (_e983 * 0.5f);
    let _e986 = added[0u];
    let _e988 = added[1u];
    let _e990 = added[2u];
    veil = min(_e986, min(_e988, _e990));
    let _e993 = display;
    let _e994 = veil;
    let _e997 = added;
    let _e998 = ((_e993 * (1f - _e994)) + _e997);
    let _e999 = transmittance;
    let _e1000 = veil;
    pixel = vec4<f32>(_e998.x, _e998.y, _e998.z, (_e999 * (1f - _e1000)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
