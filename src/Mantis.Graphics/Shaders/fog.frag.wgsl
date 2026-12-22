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
    fogData: array<vec4<f32>, 33>,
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
    let _e135 = (*c);
    (*c) = clamp(_e135, vec3(0f), vec3(1f));
    let _e139 = (*c);
    let _e144 = (*c);
    let _e146 = (*c);
    return select(((pow(_e139, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e144 * 12.92f), (_e146 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e136 = (*p);
    a = fract((_e136.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e140 = a;
    let _e141 = a;
    let _e146 = a;
    a = (_e146 + vec3(dot(_e140, (_e141.yzx + vec3(33.33f)))));
    let _e150 = a[0u];
    let _e152 = a[1u];
    let _e155 = a[2u];
    return fract(((_e150 + _e152) * _e155));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e141 = (*p_1);
    q = floor(_e141);
    let _e143 = (*p_1);
    f = fract(_e143);
    let _e145 = f;
    let _e146 = f;
    let _e148 = f;
    f = ((_e145 * _e146) * (vec2(3f) - (_e148 * 2f)));
    let _e153 = q;
    param = _e153;
    let _e154 = hash21_u0028_vf2_u003b((&param));
    let _e155 = q;
    param_1 = (_e155 + vec2<f32>(1f, 0f));
    let _e157 = hash21_u0028_vf2_u003b((&param_1));
    let _e159 = f[0u];
    let _e161 = q;
    param_2 = (_e161 + vec2<f32>(0f, 1f));
    let _e163 = hash21_u0028_vf2_u003b((&param_2));
    let _e164 = q;
    param_3 = (_e164 + vec2<f32>(1f, 1f));
    let _e166 = hash21_u0028_vf2_u003b((&param_3));
    let _e168 = f[0u];
    let _e171 = f[1u];
    return mix(mix(_e154, _e157, _e159), mix(_e163, _e166, _e168), _e171);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e143 = (*xz);
    let _e144 = (*motion);
    let _e146 = (*time);
    let _e150 = (*motion)[2u];
    p_2 = ((_e143 - (_e144.xy * _e146)) / vec2(_e150));
    let _e153 = p_2;
    param_4 = _e153;
    let _e154 = noise2_u0028_vf2_u003b((&param_4));
    let _e156 = p_2;
    param_5 = ((_e156 * 2.03f) + vec2(7.1f));
    let _e160 = noise2_u0028_vf2_u003b((&param_5));
    let _e163 = p_2;
    param_6 = ((_e163 * 4.11f) + vec2(2.3f));
    let _e167 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e154) + (0.3f * _e160)) + (0.2f * _e167));
    let _e171 = (*layer)[2u];
    let _e175 = (*layer)[2u];
    let _e178 = n;
    return smoothstep(((1f - _e171) - 0.12f), ((1f - _e175) + 0.12f), _e178);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_312_: bool;
    var phi_320_: bool;

    let _e146 = (*layer_1)[1u];
    let _e147 = (_e146 <= 0f);
    phi_312_ = _e147;
    if !(_e147) {
        let _e150 = (*motion_1)[3u];
        phi_312_ = (_e150 <= 0f);
    }
    let _e153 = phi_312_;
    phi_320_ = _e153;
    if !(_e153) {
        let _e156 = (*l)[1u];
        phi_320_ = (_e156 <= 0.01f);
    }
    let _e159 = phi_320_;
    if _e159 {
        return 1f;
    }
    let _e161 = (*layer_1)[0u];
    let _e163 = (*layer_1)[1u];
    let _e167 = (*p_3)[1u];
    let _e170 = (*l)[1u];
    t = (((_e161 + (0.5f * _e163)) - _e167) / _e170);
    let _e172 = t;
    if (_e172 <= 0f) {
        return 1f;
    }
    let _e174 = (*p_3);
    let _e176 = (*l);
    let _e178 = t;
    param_7 = (_e174.xz + (_e176.xz * _e178));
    let _e181 = (*time_1);
    param_8 = _e181;
    let _e182 = (*layer_1);
    param_9 = _e182;
    let _e183 = (*motion_1);
    param_10 = _e183;
    let _e184 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e186 = (*layer_1)[3u];
    let _e189 = (*layer_1)[1u];
    let _e193 = (*l)[1u];
    depth = ((((_e184 * _e186) * _e189) * 0.6f) / _e193);
    let _e195 = depth;
    let _e199 = (*motion_1)[3u];
    return mix(1f, exp(-(_e195)), _e199);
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
    var phi_804_: bool;
    var phi_811_: bool;
    var phi_890_: bool;
    var phi_897_: bool;

    let _e146 = unnamed.cascadeView[3u];
    count = i32(_e146);
    let _e148 = count;
    if (_e148 == 0i) {
        let _e152 = unnamed_1.fogMatrices[1i];
        let _e153 = (*p_4);
        c_1 = (_e152 * vec4<f32>(_e153.x, _e153.y, _e153.z, 1f));
        let _e159 = c_1;
        let _e162 = c_1[3u];
        q_1 = (_e159.xyz / vec3(_e162));
        let _e165 = q_1;
        uv = ((_e165.xy * 0.5f) + vec2(0.5f));
        let _e171 = uv[1u];
        uv[1u] = (1f - _e171);
        let _e174 = uv;
        let _e176 = any((_e174 < vec2<f32>(0f, 0f)));
        phi_804_ = _e176;
        if !(_e176) {
            let _e178 = uv;
            phi_804_ = any((_e178 > vec2<f32>(1f, 1f)));
        }
        let _e182 = phi_804_;
        phi_811_ = _e182;
        if !(_e182) {
            let _e185 = q_1[2u];
            phi_811_ = (_e185 > 1f);
        }
        let _e188 = phi_811_;
        if _e188 {
            return 1f;
        }
        let _e190 = q_1[2u];
        let _e192 = uv;
        let _e193 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e192, 0f);
        return step((_e190 - 0.0015f), _e193.x);
    }
    let _e196 = (*p_4);
    let _e199 = unnamed_1.fogData[0i];
    let _e203 = unnamed.cascadeView;
    depth_1 = dot((_e196 - _e199.xyz), _e203.xyz);
    i = 0i;
    loop {
        let _e206 = i;
        if (_e206 < 4i) {
            let _e208 = i;
            let _e209 = count;
            if (_e208 >= _e209) {
                break;
            }
            let _e211 = depth_1;
            let _e212 = i;
            let _e215 = unnamed.cascadeSplits[_e212];
            if (_e211 > _e215) {
                continue;
            }
            let _e217 = i;
            let _e220 = unnamed.cascadeMatrices[_e217];
            let _e221 = (*p_4);
            c_2 = (_e220 * vec4<f32>(_e221.x, _e221.y, _e221.z, 1f));
            let _e227 = c_2;
            uv_1 = ((_e227.xy * 0.5f) + vec2(0.5f));
            let _e233 = uv_1[1u];
            uv_1[1u] = (1f - _e233);
            let _e236 = uv_1;
            let _e238 = any((_e236 < vec2<f32>(0f, 0f)));
            phi_890_ = _e238;
            if !(_e238) {
                let _e240 = uv_1;
                phi_890_ = any((_e240 > vec2<f32>(1f, 1f)));
            }
            let _e244 = phi_890_;
            phi_897_ = _e244;
            if !(_e244) {
                let _e247 = c_2[2u];
                phi_897_ = (_e247 > 1f);
            }
            let _e250 = phi_897_;
            if _e250 {
                return 1f;
            }
            let _e252 = c_2[2u];
            let _e253 = i;
            let _e256 = unnamed.cascadeTexels[_e253];
            let _e258 = i;
            let _e261 = unnamed.cascadeDepths[_e258];
            z = (_e252 - ((1.5f * _e256) / _e261));
            let _e264 = z;
            let _e265 = i;
            let _e268 = uv_1[0u];
            let _e270 = count;
            let _e274 = uv_1[1u];
            let _e276 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e265) + _e268) / f32(_e270)), _e274), 0f);
            return step(_e264, _e276.x);
        } else {
            break;
        }
        continuing {
            let _e279 = i;
            i = (_e279 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e137 = (*g);
    let _e138 = (*g);
    let _e141 = (*g);
    let _e143 = (*c_3);
    d = ((1f + (_e137 * _e138)) - ((2f * _e141) * _e143));
    let _e146 = (*g);
    let _e147 = (*g);
    let _e150 = d;
    let _e152 = d;
    return ((1f - (_e146 * _e147)) / ((12.566371f * _e150) * sqrt(_e152)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e135 = (*index);
    let _e137 = (*index);
    let _e141 = textureLoad(localLightDataTexture, vec2<i32>((_e135 & 255i), (_e137 >> u32(8i))), 0i);
    return _e141;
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

    let _e176 = unnamed.localLights[0i][0u];
    if (_e176 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e180 = unnamed.localLights[1i];
    grid = _e180;
    let _e183 = unnamed.localLights[2i];
    slices = _e183;
    let _e184 = (*range);
    let _e186 = slices[0u];
    if (_e184 <= _e186) {
        local = 0i;
    } else {
        let _e188 = (*range);
        let _e190 = slices[0u];
        let _e194 = slices[1u];
        local = i32(floor((log((_e188 / _e190)) * _e194)));
    }
    let _e198 = local;
    slice = _e198;
    let _e199 = slice;
    let _e201 = grid[2u];
    if (_e199 >= i32(_e201)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e204 = slice;
    let _e206 = grid[1u];
    let _e210 = (*tile)[1u];
    let _e213 = grid[0u];
    let _e217 = (*tile)[0u];
    cluster = ((((_e204 * i32(_e206)) + _e210) * i32(_e213)) + _e217);
    let _e220 = grid[3u];
    let _e222 = cluster;
    param_11 = (i32(_e220) + (_e222 / 2i));
    let _e225 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e225;
    let _e226 = cluster;
    if ((_e226 & 1i) == 0i) {
        let _e229 = ranges;
        local_1 = _e229.xy;
    } else {
        let _e231 = ranges;
        local_1 = _e231.zw;
    }
    let _e233 = local_1;
    entry = _e233;
    let _e235 = entry[0u];
    first = i32(_e235);
    let _e238 = entry[1u];
    count_1 = i32(_e238);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e240 = k;
        let _e241 = count_1;
        if (_e240 < _e241) {
            let _e243 = first;
            let _e244 = k;
            item = (_e243 + _e244);
            let _e247 = slices[2u];
            let _e249 = item;
            param_12 = (i32(_e247) + (_e249 / 4i));
            let _e252 = lightTexel_u0028_i1_u003b((&param_12));
            let _e253 = item;
            let _e254 = (_e253 & 3i);
            i_1 = i32(select(select(select(_e252[0i], _e252[1i], (1i == _e254)), _e252[2i], (2i == _e254)), _e252[3i], (3i == _e254)));
            let _e270 = i_1;
            param_13 = (4i * _e270);
            let _e272 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e272;
            let _e273 = i_1;
            param_14 = ((4i * _e273) + 1i);
            let _e276 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e276;
            let _e277 = source;
            let _e279 = (*p_5);
            delta = (_e277.xyz - _e279);
            let _e281 = delta;
            let _e282 = delta;
            d2_ = dot(_e281, _e282);
            let _e285 = source[3u];
            let _e287 = source[3u];
            r2_ = (_e285 * _e287);
            let _e289 = d2_;
            let _e291 = d2_;
            let _e292 = r2_;
            if ((_e289 <= 0.00000000000000000001f) || (_e291 >= _e292)) {
                continue;
            }
            let _e295 = delta;
            let _e296 = d2_;
            toward = (_e295 * inverseSqrt(_e296));
            let _e299 = d2_;
            let _e300 = r2_;
            ratio = (_e299 / _e300);
            let _e302 = ratio;
            let _e303 = ratio;
            cutoff = max(0f, (1f - (_e302 * _e303)));
            let _e307 = cutoff;
            let _e308 = cutoff;
            let _e310 = d2_;
            attenuation = ((_e307 * _e308) / max(_e310, 0.01f));
            let _e313 = i_1;
            param_15 = ((4i * _e313) + 3i);
            let _e316 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e316;
            let _e318 = intensity[3u];
            if (_e318 > 0.5f) {
                let _e320 = i_1;
                param_16 = ((4i * _e320) + 2i);
                let _e323 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e323;
                let _e324 = cone;
                let _e326 = toward;
                angle = dot(_e324.xyz, -(_e326));
                let _e329 = angle;
                let _e331 = cone[3u];
                if (_e329 <= _e331) {
                    continue;
                }
                let _e334 = settings[0u];
                let _e336 = cone[3u];
                if (_e334 > _e336) {
                    let _e339 = cone[3u];
                    let _e341 = settings[0u];
                    let _e342 = angle;
                    let _e344 = attenuation;
                    attenuation = (_e344 * smoothstep(_e339, _e341, _e342));
                }
            }
            let _e346 = intensity;
            let _e349 = settings[2u];
            let _e351 = attenuation;
            let _e353 = (*ray);
            let _e354 = toward;
            let _e356 = (*g_1);
            param_17 = _e356;
            param_18 = dot(_e353, _e354);
            let _e357 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e359 = sum;
            sum = (_e359 + (((_e346.xyz * _e349) * _e351) * _e357));
            continue;
        } else {
            break;
        }
        continuing {
            let _e361 = k;
            k = (_e361 + 1i);
        }
    }
    let _e363 = sum;
    return _e363;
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

    let _e157 = unnamed_1.fogData[5i];
    let _e163 = unnamed.weatherData[1i][2u];
    let _e166 = unnamed.weatherData[3i];
    sky = ((_e157.xyz * 3.1415927f) + (_e166.xyz * _e163));
    let _e173 = unnamed_1.fogData[4i][1u];
    if (_e173 > 0f) {
        let _e178 = unnamed_1.fogData[4i][1u];
        let _e180 = (*p_6);
        param_19 = _e180;
        let _e181 = (*t_1);
        param_20 = _e181;
        let _e182 = (*tile_1);
        param_21 = _e182;
        let _e183 = (*ray_1);
        param_22 = _e183;
        param_23 = 0f;
        let _e184 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e186 = sky;
        sky = (_e186 + (_e184 * (_e178 * 4f)));
    }
    let _e189 = (*l_1)[1u];
    lit = (0.5f * max(_e189, 0f));
    let _e192 = lit;
    if (_e192 > 0f) {
        let _e194 = (*p_6);
        param_24 = _e194;
        let _e195 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e196 = lit;
        lit = (_e196 * _e195);
    }
    let _e198 = (*clouds);
    let _e199 = lit;
    if (_e198 && (_e199 > 0f)) {
        let _e202 = (*p_6);
        param_25 = _e202;
        let _e203 = (*l_1);
        param_26 = _e203;
        let _e204 = (*time_2);
        param_27 = _e204;
        let _e207 = unnamed_1.fogData[6i];
        param_28 = _e207;
        let _e210 = unnamed_1.fogData[7i];
        param_29 = _e210;
        let _e211 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e212 = lit;
        lit = (_e212 * _e211);
    }
    let _e216 = unnamed.weatherData[20i];
    let _e218 = sky;
    let _e219 = (*sun);
    let _e220 = lit;
    let _e224 = unnamed_1.fogData[32i];
    return (_e216.xyz * (_e218 + (_e224.xyz * (_e219 * _e220))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e140 = unnamed.rainMap[2i][1u];
    side = i32(_e140);
    let _e142 = side;
    let _e144 = (*at);
    (*at) = (_e144 & vec2((_e142 - 1i)));
    let _e147 = (*layer_2);
    let _e148 = side;
    let _e154 = (*at)[0u];
    let _e159 = (*at)[1u];
    let _e161 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e147 * (_e148 >> u32(2i)))) + (_e154 >> u32(2i))), _e159), 0i);
    let _e163 = (*at)[0u];
    let _e164 = (_e163 & 3i);
    return select(select(select(_e161[0i], _e161[1i], (1i == _e164)), _e161[2i], (2i == _e164)), _e161[3i], (3i == _e164));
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
    var phi_621_: bool;

    let _e155 = (*layer_3);
    if (_e155 == 0i) {
        let _e160 = unnamed.rainMap[2i][2u];
        local_2 = _e160;
    } else {
        let _e164 = unnamed.rainMap[2i][3u];
        local_2 = _e164;
    }
    let _e165 = local_2;
    if (_e165 < 0.5f) {
        return 0f;
    }
    let _e167 = (*layer_3);
    let _e170 = unnamed.rainMap[_e167];
    window = _e170;
    let _e171 = (*p_7);
    let _e173 = window;
    let _e176 = (*p_7)[1u];
    let _e182 = unnamed.rainMap[2i][0u];
    let _e185 = (*n_1);
    at_1 = ((((_e171.xz + (_e173.zw * _e176)) / vec2(_e182)) + (_e185.xz * 1.5f)) - vec2(0.5f));
    let _e192 = (*p_7)[1u];
    let _e196 = unnamed.rainMap[2i][0u];
    let _e199 = (*n_1)[1u];
    height = (_e192 + ((1.5f * _e196) * _e199));
    let _e202 = at_1;
    first_1 = floor(_e202);
    let _e204 = first_1;
    let _e205 = window;
    inside = (_e204 - _e205.xy);
    let _e208 = inside;
    let _e210 = any((_e208 < vec2<f32>(0f, 0f)));
    phi_621_ = _e210;
    if !(_e210) {
        let _e212 = inside;
        let _e216 = unnamed.rainMap[2i][1u];
        phi_621_ = any((_e212 >= vec2((_e216 - 1f))));
    }
    let _e222 = phi_621_;
    if _e222 {
        return 0f;
    }
    let _e223 = first_1;
    texel = vec2<i32>(_e223);
    let _e225 = at_1;
    let _e226 = first_1;
    f_1 = (_e225 - _e226);
    let _e228 = texel;
    param_30 = _e228;
    let _e229 = (*layer_3);
    param_31 = _e229;
    let _e230 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_30), (&param_31));
    let _e231 = texel;
    param_32 = (_e231 + vec2<i32>(1i, 0i));
    let _e233 = (*layer_3);
    param_33 = _e233;
    let _e234 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_32), (&param_33));
    let _e235 = texel;
    param_34 = (_e235 + vec2<i32>(0i, 1i));
    let _e237 = (*layer_3);
    param_35 = _e237;
    let _e238 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e239 = texel;
    param_36 = (_e239 + vec2<i32>(1i, 1i));
    let _e241 = (*layer_3);
    param_37 = _e241;
    let _e242 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    above = vec4<f32>(_e230, _e234, _e238, _e242);
    let _e244 = above;
    let _e245 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e244 > vec4(_e245)));
    let _e250 = covered[0u];
    let _e252 = covered[1u];
    let _e254 = f_1[0u];
    let _e257 = covered[2u];
    let _e259 = covered[3u];
    let _e261 = f_1[0u];
    let _e264 = f_1[1u];
    return mix(mix(_e250, _e252, _e254), mix(_e257, _e259, _e261), _e264);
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

    let _e148 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e148);
    let _e152 = unnamed.weatherData[2i];
    let _e157 = unnamed.weatherData[3i][3u];
    slant = (_e152.xy / vec2(max(_e157, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e161 = i_2;
        if (_e161 < 8i) {
            let _e163 = i_2;
            let _e164 = count_2;
            if (_e163 >= _e164) {
                break;
            }
            let _e166 = i_2;
            let _e171 = unnamed.weatherData[(4i + (2i * _e166))];
            lo = _e171.xyz;
            let _e173 = i_2;
            let _e178 = unnamed.weatherData[(5i + (2i * _e173))];
            hi = _e178.xyz;
            let _e181 = lo[1u];
            let _e183 = (*p_8)[1u];
            h = (_e181 - _e183);
            let _e185 = h;
            if (_e185 < 0f) {
                continue;
            }
            let _e187 = (*p_8);
            let _e189 = slant;
            let _e190 = h;
            q_2 = (_e187.xz - (_e189 * _e190));
            let _e194 = q_2[0u];
            let _e196 = lo[0u];
            let _e199 = hi[0u];
            let _e201 = q_2[0u];
            let _e205 = q_2[1u];
            let _e207 = lo[2u];
            let _e210 = hi[2u];
            let _e212 = q_2[1u];
            inside_1 = min(min((_e194 - _e196), (_e199 - _e201)), min((_e205 - _e207), (_e210 - _e212)));
            let _e216 = h;
            edge = (0.08f + (0.03f * _e216));
            let _e219 = cover;
            let _e220 = edge;
            let _e222 = edge;
            let _e223 = inside_1;
            cover = max(_e219, smoothstep(-(_e220), _e222, _e223));
            continue;
        } else {
            break;
        }
        continuing {
            let _e226 = i_2;
            i_2 = (_e226 + 1i);
        }
    }
    let _e228 = cover;
    return _e228;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;

    let _e140 = (*p_9);
    param_38 = _e140;
    let _e141 = shelterCover_u0028_vf3_u003b((&param_38));
    let _e142 = (*p_9);
    param_39 = _e142;
    param_40 = vec3<f32>(0f, 1f, 0f);
    let _e143 = (*layer_4);
    param_41 = _e143;
    let _e144 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
    return max(_e141, _e144);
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
    var phi_1531_: bool;
    var phi_1678_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e210 = unnamed.weatherData[21i][0u];
    rain = _e210;
    let _e214 = unnamed.weatherData[21i][1u];
    snow = _e214;
    let _e215 = (*ray_2);
    let _e217 = (*ray_2);
    flat2_ = dot(_e215.xz, _e217.xz);
    let _e220 = rain;
    let _e221 = snow;
    let _e224 = flat2_;
    if (((_e220 + _e221) <= 0f) || (_e224 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e227 = flat2_;
    flatLength = sqrt(_e227);
    let _e230 = (*ray_2)[2u];
    let _e232 = (*ray_2)[0u];
    angle_1 = atan2(_e230, _e232);
    let _e235 = (*ray_2)[2u];
    let _e238 = (*ray_2)[0u];
    let _e240 = flatLength;
    tangent = (vec2<f32>(-(_e235), _e238) / vec2(_e240));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e243 = layer_5;
        if (_e243 < 6i) {
            let _e245 = layer_5;
            radius = (1.5f * exp2(f32(_e245)));
            let _e249 = radius;
            let _e250 = flatLength;
            t_2 = (_e249 / _e250);
            let _e252 = t_2;
            let _e253 = (*dist);
            if (_e252 >= _e253) {
                break;
            }
            let _e255 = (*eye);
            let _e256 = (*ray_2);
            let _e257 = t_2;
            p_10 = (_e255 + (_e256 * _e257));
            let _e260 = angle_1;
            let _e261 = radius;
            u = (_e260 * _e261);
            let _e263 = layer_5;
            seed = (f32(_e263) * 13.7f);
            let _e266 = covered_1;
            let _e268 = (*clearing);
            let _e270 = t_2;
            let _e271 = (*limit);
            seen = ((1f - _e266) * pow(max(_e268, 0.000001f), min((_e270 / _e271), 1f)));
            let _e276 = rain;
            if (_e276 > 0f) {
                let _e278 = radius;
                let _e280 = radius;
                around = floor(((6.2831855f * _e278) / (0.09f + (0.02f * _e280))));
                let _e285 = radius;
                let _e287 = around;
                width = ((6.2831855f * _e285) / _e287);
                let _e289 = u;
                let _e291 = p_10[1u];
                let _e294 = unnamed.weatherData[2i];
                let _e296 = tangent;
                let _e301 = width;
                x = ((_e289 + ((_e291 * dot(_e294.xy, _e296)) / 9f)) / _e301);
                let _e303 = x;
                let _e304 = floor(_e303);
                let _e305 = around;
                column = (_e304 - (floor((_e304 / _e305)) * _e305));
                let _e311 = p_10[1u];
                let _e312 = (*time_3);
                let _e316 = column;
                let _e317 = seed;
                param_42 = vec2<f32>(_e316, (_e317 + 5.3f));
                let _e320 = hash21_u0028_vf2_u003b((&param_42));
                y = (((_e311 + (9f * _e312)) / 1.2f) + _e320);
                let _e322 = column;
                let _e323 = y;
                let _e326 = seed;
                cell = (vec2<f32>(_e322, floor(_e323)) + vec2(_e326));
                let _e329 = cell;
                param_43 = _e329;
                let _e330 = hash21_u0028_vf2_u003b((&param_43));
                let _e331 = rain;
                if (_e330 < _e331) {
                    let _e333 = radius;
                    real = (0.0015f + (0.0005f * _e333));
                    let _e336 = real;
                    let _e337 = (*pixelAngle);
                    let _e338 = t_2;
                    let _e341 = width;
                    drawn = min(max(_e336, (_e337 * _e338)), (0.2f * _e341));
                    let _e344 = x;
                    let _e347 = cell;
                    param_44 = (_e347 + vec2(3.1f));
                    let _e350 = hash21_u0028_vf2_u003b((&param_44));
                    let _e354 = width;
                    let _e356 = drawn;
                    across = ((abs(((fract(_e344) - 0.2f) - (0.6f * _e350))) * _e354) / _e356);
                    let _e358 = y;
                    let _e360 = cell;
                    param_45 = (_e360 + vec2(7.7f));
                    let _e363 = hash21_u0028_vf2_u003b((&param_45));
                    along = (((fract(_e358) - (_e363 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e368 = across;
                    let _e371 = along;
                    let _e373 = along;
                    let _e378 = real;
                    let _e379 = drawn;
                    a_1 = ((max((1f - _e368), 0f) * clamp(((5f * _e371) * (1f - _e373)), 0f, 1f)) * min((_e378 / _e379), 1f));
                    let _e383 = cell;
                    param_46 = (_e383 + vec2(11.9f));
                    let _e386 = hash21_u0028_vf2_u003b((&param_46));
                    let _e389 = radius;
                    let _e391 = (*dist);
                    let _e392 = t_2;
                    let _e396 = a_1;
                    a_1 = (_e396 * ((0.3f * (0.5f + _e386)) * smoothstep(0f, (0.1f * _e389), (_e391 - _e392))));
                    let _e398 = a_1;
                    let _e399 = (_e398 > 0f);
                    phi_1531_ = _e399;
                    if _e399 {
                        let _e400 = p_10;
                        param_47 = _e400;
                        param_48 = 0i;
                        let _e401 = airCover_u0028_vf3_u003b_i1_u003b((&param_47), (&param_48));
                        phi_1531_ = (_e401 <= 0.5f);
                    }
                    let _e404 = phi_1531_;
                    if _e404 {
                        let _e405 = a_1;
                        let _e406 = seen;
                        let _e408 = p_10;
                        param_49 = _e408;
                        let _e409 = t_2;
                        param_50 = _e409;
                        let _e410 = (*ray_2);
                        param_51 = _e410;
                        let _e411 = (*l_2);
                        param_52 = _e411;
                        let _e412 = (*time_3);
                        param_53 = _e412;
                        let _e413 = (*tile_2);
                        param_54 = _e413;
                        let _e414 = (*clouds_1);
                        param_55 = _e414;
                        param_56 = 0.6f;
                        let _e415 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e417 = (*glow);
                        (*glow) = (_e417 + (_e415 * (_e405 * _e406)));
                    }
                }
            }
            let _e419 = snow;
            let _e421 = layer_5;
            if ((_e419 > 0f) && (_e421 < 4i)) {
                fall = 1.4f;
                let _e424 = u;
                let _e426 = p_10[1u];
                let _e429 = unnamed.weatherData[2i];
                let _e431 = tangent;
                let _e434 = fall;
                x_1 = (_e424 + ((_e426 * dot(_e429.xy, _e431)) / _e434));
                let _e438 = p_10[1u];
                let _e439 = fall;
                let _e440 = (*time_3);
                y_1 = (_e438 + (_e439 * _e440));
                let _e443 = x_1;
                let _e444 = y_1;
                let _e449 = seed;
                cell_1 = ((floor((vec2<f32>(_e443, _e444) / vec2(0.35f))) + vec2(_e449)) + vec2(41f));
                let _e454 = cell_1;
                param_57 = _e454;
                let _e455 = hash21_u0028_vf2_u003b((&param_57));
                let _e456 = snow;
                if (_e455 < _e456) {
                    let _e458 = x_1;
                    let _e459 = y_1;
                    let _e466 = cell_1;
                    param_58 = (_e466 + vec2(1.3f));
                    let _e469 = hash21_u0028_vf2_u003b((&param_58));
                    let _e470 = cell_1;
                    param_59 = (_e470 + vec2(9.1f));
                    let _e473 = hash21_u0028_vf2_u003b((&param_59));
                    center = (((floor((vec2<f32>(_e458, _e459) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e469, _e473) * 0.6f)) * 0.35f);
                    let _e478 = (*time_3);
                    let _e480 = cell_1;
                    param_60 = (_e480 + vec2(4.4f));
                    let _e483 = hash21_u0028_vf2_u003b((&param_60));
                    let _e489 = center[0u];
                    center[0u] = (_e489 + (0.06f * sin(((_e478 * 1.7f) + (6.28f * _e483)))));
                    let _e492 = x_1;
                    let _e493 = y_1;
                    let _e495 = center;
                    let _e498 = radius;
                    r = (length((vec2<f32>(_e492, _e493) - _e495)) / (0.012f + (0.004f * _e498)));
                    let _e502 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e502)) * 0.85f);
                    let _e506 = a_2;
                    let _e507 = (_e506 > 0f);
                    phi_1678_ = _e507;
                    if _e507 {
                        let _e508 = p_10;
                        param_61 = _e508;
                        param_62 = 1i;
                        let _e509 = airCover_u0028_vf3_u003b_i1_u003b((&param_61), (&param_62));
                        phi_1678_ = (_e509 <= 0.5f);
                    }
                    let _e512 = phi_1678_;
                    if _e512 {
                        let _e513 = a_2;
                        let _e514 = covered_1;
                        let _e518 = p_10;
                        param_63 = _e518;
                        let _e519 = t_2;
                        param_64 = _e519;
                        let _e520 = (*ray_2);
                        param_65 = _e520;
                        let _e521 = (*l_2);
                        param_66 = _e521;
                        let _e522 = (*time_3);
                        param_67 = _e522;
                        let _e523 = (*tile_2);
                        param_68 = _e523;
                        let _e524 = (*clouds_1);
                        param_69 = _e524;
                        param_70 = 1f;
                        let _e525 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                        let _e527 = sum_1;
                        sum_1 = (_e527 + (_e525 * ((_e513 * (1f - _e514)) * 0.9f)));
                        let _e529 = a_2;
                        let _e530 = covered_1;
                        let _e533 = covered_1;
                        covered_1 = (_e533 + (_e529 * (1f - _e530)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e535 = layer_5;
            layer_5 = (_e535 + 1i);
        }
    }
    let _e537 = sum_1;
    let _e538 = covered_1;
    return vec4<f32>(_e537.x, _e537.y, _e537.z, _e538);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e135 = (*h_1);
    let _e137 = (*h_1);
    return (smoothstep(0f, 0.25f, _e135) * smoothstep(1f, 0.55f, _e137));
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>, offset: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_4: f32;
    var g_2: f32;
    var steps: i32;
    var dt: f32;
    var volumes: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_3: f32;
    var param_71: f32;
    var param_72: f32;
    var sunlit: bool;
    var rainHaze: f32;
    var snowHaze: f32;
    var k_1: i32;
    var t_3: f32;
    var p_11: vec3<f32>;
    var fog: f32;
    var param_73: vec3<f32>;
    var param_74: i32;
    var param_75: vec3<f32>;
    var param_76: i32;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_4: vec3<f32>;
    var r2_1: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_77: vec2<f32>;
    var param_78: vec2<f32>;
    var density: f32;
    var sun_1: f32;
    var local_5: f32;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: f32;
    var param_83: vec4<f32>;
    var param_84: vec4<f32>;
    var light: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: f32;
    var param_87: vec2<i32>;
    var param_88: vec3<f32>;
    var param_89: f32;
    var fade: f32;
    var phi_1775_: bool;
    var phi_1807_: bool;
    var phi_1943_: bool;

    let _e193 = unnamed_1.fogData[0i][3u];
    time_4 = _e193;
    let _e197 = unnamed_1.fogData[3i][2u];
    g_2 = _e197;
    let _e201 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e201), 1i);
    let _e204 = (*limit_1);
    let _e205 = steps;
    dt = (_e204 / f32(_e205));
    let _e211 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e211);
    let _e216 = unnamed_1.fogData[6i][1u];
    let _e217 = (_e216 > 0f);
    phi_1775_ = _e217;
    if _e217 {
        let _e221 = unnamed_1.fogData[7i][3u];
        phi_1775_ = (_e221 > 0f);
    }
    let _e224 = phi_1775_;
    clouds_2 = _e224;
    let _e225 = (*l_3);
    let _e226 = (*l_3);
    if (dot(_e225, _e226) > 0f) {
        let _e232 = unnamed_1.fogData[4i][0u];
        local_3 = _e232;
    } else {
        local_3 = 0f;
    }
    let _e233 = local_3;
    let _e235 = (*ray_3);
    let _e236 = (*l_3);
    let _e238 = g_2;
    param_71 = _e238;
    param_72 = dot(_e235, _e236);
    let _e239 = phase_u0028_f1_u003b_f1_u003b((&param_71), (&param_72));
    sunPhase = ((3.1415927f * _e233) * _e239);
    let _e241 = sunPhase;
    let _e242 = (_e241 > 0f);
    phi_1807_ = _e242;
    if _e242 {
        let _e245 = unnamed_1.fogData[32i];
        phi_1807_ = any((_e245.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e250 = phi_1807_;
    sunlit = _e250;
    let _e254 = unnamed.weatherData[0i][3u];
    rainHaze = (0.012f * _e254);
    let _e259 = unnamed.weatherData[2i][2u];
    snowHaze = (0.03f * _e259);
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    k_1 = 0i;
    loop {
        let _e261 = k_1;
        if (_e261 < 256i) {
            let _e263 = k_1;
            let _e264 = steps;
            if (_e263 >= _e264) {
                break;
            }
            let _e266 = k_1;
            let _e268 = (*offset);
            let _e270 = dt;
            t_3 = ((f32(_e266) + _e268) * _e270);
            let _e272 = (*eye_1);
            let _e273 = (*ray_3);
            let _e274 = t_3;
            p_11 = (_e272 + (_e273 * _e274));
            let _e280 = unnamed_1.fogData[2i][3u];
            let _e284 = unnamed_1.fogData[3i][1u];
            let _e287 = p_11[1u];
            let _e291 = unnamed_1.fogData[3i][0u];
            fog = (_e280 * exp((-(_e284) * max((_e287 - _e291), 0f))));
            let _e297 = rainHaze;
            if (_e297 > 0f) {
                let _e299 = rainHaze;
                let _e300 = p_11;
                param_73 = _e300;
                param_74 = 0i;
                let _e301 = airCover_u0028_vf3_u003b_i1_u003b((&param_73), (&param_74));
                let _e304 = fog;
                fog = (_e304 + (_e299 * (1f - _e301)));
            }
            let _e306 = snowHaze;
            if (_e306 > 0f) {
                let _e308 = snowHaze;
                let _e309 = p_11;
                param_75 = _e309;
                param_76 = 1i;
                let _e310 = airCover_u0028_vf3_u003b_i1_u003b((&param_75), (&param_76));
                let _e313 = fog;
                fog = (_e313 + (_e308 * (1f - _e310)));
            }
            let _e315 = fog;
            extinction = _e315;
            let _e318 = unnamed_1.fogData[2i];
            let _e320 = fog;
            albedo = (_e318.xyz * _e320);
            v = 0i;
            loop {
                let _e322 = v;
                if (_e322 < 8i) {
                    let _e324 = v;
                    let _e325 = volumes;
                    if (_e324 >= _e325) {
                        break;
                    }
                    let _e327 = v;
                    let _e333 = unnamed_1.fogData[((8i + (3i * _e327)) + 0i)];
                    sphere = _e333;
                    let _e334 = v;
                    let _e340 = unnamed_1.fogData[((8i + (3i * _e334)) + 1i)];
                    material = _e340;
                    let _e341 = p_11;
                    let _e342 = sphere;
                    local_4 = (_e341 - _e342.xyz);
                    let _e345 = local_4;
                    let _e346 = local_4;
                    let _e349 = sphere[3u];
                    let _e351 = sphere[3u];
                    r2_1 = (dot(_e345, _e346) / (_e349 * _e351));
                    let _e354 = r2_1;
                    let _e355 = (_e354 >= 1f);
                    phi_1943_ = _e355;
                    if !(_e355) {
                        let _e358 = material[3u];
                        phi_1943_ = (_e358 <= 0f);
                    }
                    let _e361 = phi_1943_;
                    if _e361 {
                        continue;
                    }
                    let _e362 = local_4;
                    let _e363 = v;
                    let _e369 = unnamed_1.fogData[((8i + (3i * _e363)) + 2i)];
                    let _e371 = time_4;
                    let _e375 = sphere[3u];
                    w = ((_e362 - (_e369.xyz * _e371)) * (3f / _e375));
                    let _e378 = w;
                    param_77 = (_e378.xz + vec2(1.7f));
                    let _e382 = noise2_u0028_vf2_u003b((&param_77));
                    let _e383 = w;
                    param_78 = ((_e383.xy * 1.3f) + vec2(4.1f));
                    let _e388 = noise2_u0028_vf2_u003b((&param_78));
                    billow = (0.5f * (_e382 + _e388));
                    let _e392 = material[3u];
                    let _e393 = r2_1;
                    let _e396 = r2_1;
                    let _e399 = billow;
                    density = (((_e392 * (1f - _e393)) * (1f - _e396)) * (0.3f + (1.4f * _e399)));
                    let _e403 = density;
                    let _e404 = extinction;
                    extinction = (_e404 + _e403);
                    let _e406 = material;
                    let _e408 = density;
                    let _e410 = albedo;
                    albedo = (_e410 + (_e406.xyz * _e408));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e412 = v;
                    v = (_e412 + 1i);
                }
            }
            let _e414 = extinction;
            if (_e414 <= 0.0000001f) {
                continue;
            }
            let _e416 = sunlit;
            if _e416 {
                let _e417 = p_11;
                param_79 = _e417;
                let _e418 = sunShadow_u0028_vf3_u003b((&param_79));
                local_5 = _e418;
            } else {
                local_5 = 0f;
            }
            let _e419 = local_5;
            sun_1 = _e419;
            let _e420 = clouds_2;
            let _e421 = sun_1;
            if (_e420 && (_e421 > 0f)) {
                let _e424 = p_11;
                param_80 = _e424;
                let _e425 = (*l_3);
                param_81 = _e425;
                let _e426 = time_4;
                param_82 = _e426;
                let _e429 = unnamed_1.fogData[6i];
                param_83 = _e429;
                let _e432 = unnamed_1.fogData[7i];
                param_84 = _e432;
                let _e433 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_80), (&param_81), (&param_82), (&param_83), (&param_84));
                let _e434 = sun_1;
                sun_1 = (_e434 * _e433);
            }
            let _e436 = sunPhase;
            let _e437 = sun_1;
            let _e441 = unnamed_1.fogData[32i];
            let _e446 = unnamed_1.fogData[5i];
            light = ((_e441.xyz * (_e436 * _e437)) + _e446.xyz);
            let _e452 = unnamed_1.fogData[4i][1u];
            if (_e452 > 0f) {
                let _e457 = unnamed_1.fogData[4i][1u];
                let _e458 = p_11;
                param_85 = _e458;
                let _e459 = t_3;
                param_86 = _e459;
                let _e460 = (*tile_3);
                param_87 = _e460;
                let _e461 = (*ray_3);
                param_88 = _e461;
                let _e462 = g_2;
                param_89 = _e462;
                let _e463 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_85), (&param_86), (&param_87), (&param_88), (&param_89));
                let _e465 = light;
                light = (_e465 + (_e463 * _e457));
            }
            let _e467 = extinction;
            let _e469 = dt;
            fade = exp((-(_e467) * _e469));
            let _e472 = (*transmittance);
            let _e473 = albedo;
            let _e475 = light;
            let _e477 = fade;
            let _e480 = extinction;
            let _e483 = (*scattered);
            (*scattered) = (_e483 + ((((_e473 * _e472) * _e475) * (1f - _e477)) / vec3(_e480)));
            let _e485 = fade;
            let _e486 = (*transmittance);
            (*transmittance) = (_e486 * _e485);
            continue;
        } else {
            break;
        }
        continuing {
            let _e488 = k_1;
            k_1 = (_e488 + 1i);
        }
    }
    return;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_2: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, near: ptr<function, f32>, far: ptr<function, f32>) -> f32 {
    var low: f32;
    var sum_2: f32;
    var volumes_1: i32;
    var v_1: i32;
    var sphere_1: vec4<f32>;
    var local_6: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var inside_2: f32;
    var reach: f32;
    var depth_2: f32;
    var phi_2275_: bool;

    let _e150 = (*eye_2)[1u];
    let _e152 = (*ray_4)[1u];
    let _e153 = (*near);
    let _e157 = (*eye_2)[1u];
    let _e159 = (*ray_4)[1u];
    let _e160 = (*far);
    low = min((_e150 + (_e152 * _e153)), (_e157 + (_e159 * _e160)));
    let _e167 = unnamed_1.fogData[2i][3u];
    let _e171 = unnamed_1.fogData[3i][1u];
    let _e173 = low;
    let _e177 = unnamed_1.fogData[3i][0u];
    let _e186 = unnamed.weatherData[0i][3u];
    let _e192 = unnamed.weatherData[2i][2u];
    sum_2 = (((_e167 * exp((-(_e171) * max((_e173 - _e177), 0f)))) + (0.012f * _e186)) + (0.03f * _e192));
    let _e198 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e198);
    v_1 = 0i;
    loop {
        let _e200 = v_1;
        if (_e200 < 8i) {
            let _e202 = v_1;
            let _e203 = volumes_1;
            if (_e202 >= _e203) {
                break;
            }
            let _e205 = v_1;
            let _e211 = unnamed_1.fogData[((8i + (3i * _e205)) + 0i)];
            sphere_1 = _e211;
            let _e212 = sphere_1;
            let _e214 = (*eye_2);
            local_6 = (_e212.xyz - _e214);
            let _e216 = local_6;
            let _e217 = (*ray_4);
            middle = dot(_e216, _e217);
            let _e220 = sphere_1[3u];
            let _e222 = sphere_1[3u];
            r2_2 = (_e220 * _e222);
            let _e224 = r2_2;
            let _e225 = local_6;
            let _e226 = local_6;
            let _e228 = middle;
            let _e229 = middle;
            inside_2 = (_e224 - (dot(_e225, _e226) - (_e228 * _e229)));
            let _e233 = inside_2;
            if (_e233 <= 0f) {
                continue;
            }
            let _e235 = inside_2;
            reach = sqrt(_e235);
            let _e237 = inside_2;
            let _e238 = r2_2;
            depth_2 = (_e237 / _e238);
            let _e240 = middle;
            let _e241 = reach;
            let _e243 = (*far);
            let _e244 = ((_e240 - _e241) < _e243);
            phi_2275_ = _e244;
            if _e244 {
                let _e245 = middle;
                let _e246 = reach;
                let _e248 = (*near);
                phi_2275_ = ((_e245 + _e246) > _e248);
            }
            let _e251 = phi_2275_;
            if _e251 {
                let _e252 = depth_2;
                let _e254 = depth_2;
                let _e256 = v_1;
                let _e263 = unnamed_1.fogData[((8i + (3i * _e256)) + 1i)][3u];
                let _e265 = sum_2;
                sum_2 = (_e265 + (((1.7f * _e252) * _e254) * _e263));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e267 = v_1;
            v_1 = (_e267 + 1i);
        }
    }
    let _e269 = sum_2;
    return _e269;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position: ptr<function, vec2<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e137 = (*position);
    let _e138 = (*size);
    ndc = (((_e137 / vec2<f32>(_e138)) * 2f) - vec2(1f));
    let _e145 = ndc[1u];
    ndc[1u] = -(_e145);
    let _e148 = ndc;
    return _e148;
}

fn marchedLength_u0028_vi2_u003b_vi2_u003b(texel_1: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> f32 {
    var hit: vec4<f32>;
    var param_90: vec2<f32>;
    var param_91: vec2<i32>;
    var dist_1: f32;
    var local_7: f32;

    let _e143 = unnamed_1.fogMatrices[0i];
    let _e144 = (*texel_1);
    param_90 = (vec2<f32>(_e144) + vec2(0.5f));
    let _e148 = (*size_1);
    param_91 = _e148;
    let _e149 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_90), (&param_91));
    let _e150 = (*texel_1);
    let _e151 = textureLoad(sceneDepthTexture, _e150, 0i);
    hit = (_e143 * vec4<f32>(_e149.x, _e149.y, _e151.x, 1f));
    let _e157 = hit;
    let _e160 = hit[3u];
    let _e165 = unnamed_1.fogData[0i];
    dist_1 = length(((_e157.xyz / vec3(_e160)) - _e165.xyz));
    let _e169 = dist_1;
    if (_e169 < 1000000000000000000000000000000f) {
        let _e171 = dist_1;
        let _e175 = unnamed_1.fogData[3i][3u];
        local_7 = min(_e171, _e175);
    } else {
        local_7 = 0f;
    }
    let _e177 = local_7;
    return _e177;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_2: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>, eye_3: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, fog_1: ptr<function, vec4<f32>>) -> bool {
    var last: vec2<i32>;
    var first_2: vec2<i32>;
    var f_2: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below: vec2<i32>;
    var ends: vec4<f32>;
    var param_92: vec2<i32>;
    var param_93: vec2<i32>;
    var param_94: vec2<i32>;
    var param_95: vec2<i32>;
    var param_96: vec2<i32>;
    var param_97: vec2<i32>;
    var param_98: vec2<i32>;
    var param_99: vec2<i32>;
    var near_1: f32;
    var far_1: f32;
    var density_1: f32;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: f32;
    var sum_3: f32;
    var phi_2450_: bool;

    let _e164 = (*size_2);
    last = ((_e164 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e170 = (*texel_2);
    first_2 = ((_e170 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e176 = (*texel_2);
    f_2 = (vec2(0.75f) - (vec2<f32>((_e176 & vec2(1i))) * 0.5f));
    let _e184 = f_2[0u];
    let _e187 = f_2[1u];
    let _e191 = f_2[0u];
    let _e193 = f_2[1u];
    let _e197 = f_2[0u];
    let _e200 = f_2[1u];
    let _e203 = f_2[0u];
    let _e205 = f_2[1u];
    weights = vec4<f32>(((1f - _e184) * (1f - _e187)), (_e191 * (1f - _e193)), ((1f - _e197) * _e200), (_e203 * _e205));
    let _e208 = first_2;
    let _e211 = last;
    across_1 = min((_e208 + vec2(1i)), _e211);
    let _e213 = first_2;
    first_2 = max(_e213, vec2<i32>(0i, 0i));
    let _e216 = across_1[0u];
    let _e218 = first_2[1u];
    right = vec2<i32>(_e216, _e218);
    let _e221 = first_2[0u];
    let _e223 = across_1[1u];
    below = vec2<i32>(_e221, _e223);
    let _e225 = first_2;
    param_92 = (vec2(2i) * _e225);
    let _e228 = (*size_2);
    param_93 = _e228;
    let _e229 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_92), (&param_93));
    let _e230 = right;
    param_94 = (vec2(2i) * _e230);
    let _e233 = (*size_2);
    param_95 = _e233;
    let _e234 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_94), (&param_95));
    let _e235 = below;
    param_96 = (vec2(2i) * _e235);
    let _e238 = (*size_2);
    param_97 = _e238;
    let _e239 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_96), (&param_97));
    let _e240 = across_1;
    param_98 = (vec2(2i) * _e240);
    let _e243 = (*size_2);
    param_99 = _e243;
    let _e244 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_98), (&param_99));
    ends = vec4<f32>(_e229, _e234, _e239, _e244);
    let _e246 = (*limit_2);
    let _e248 = ends[0u];
    let _e250 = ends[1u];
    let _e253 = ends[2u];
    let _e255 = ends[3u];
    near_1 = min(_e246, min(min(_e248, _e250), min(_e253, _e255)));
    let _e259 = (*limit_2);
    let _e261 = ends[0u];
    let _e263 = ends[1u];
    let _e266 = ends[2u];
    let _e268 = ends[3u];
    far_1 = max(_e259, max(max(_e261, _e263), max(_e266, _e268)));
    let _e272 = (*eye_3);
    param_100 = _e272;
    let _e273 = (*ray_5);
    param_101 = _e273;
    let _e274 = near_1;
    param_102 = _e274;
    let _e275 = far_1;
    param_103 = _e275;
    let _e276 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_100), (&param_101), (&param_102), (&param_103));
    density_1 = _e276;
    let _e277 = far_1;
    let _e278 = near_1;
    let _e280 = density_1;
    let _e282 = (((_e277 - _e278) * _e280) > 0.25f);
    phi_2450_ = _e282;
    if !(_e282) {
        let _e284 = weights;
        let _e285 = ends;
        let _e287 = (*limit_2);
        let _e290 = density_1;
        phi_2450_ = ((abs((dot(_e284, _e285) - _e287)) * _e290) > 0.02f);
    }
    let _e294 = phi_2450_;
    if _e294 {
        let _e295 = ends;
        let _e296 = (*limit_2);
        let _e300 = density_1;
        let _e304 = weights;
        weights = (_e304 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e295 - vec4(_e296))) * _e300) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e306 = weights;
    sum_3 = dot(_e306, vec4<f32>(1f, 1f, 1f, 1f));
    let _e308 = sum_3;
    if (_e308 <= 0f) {
        return false;
    }
    let _e311 = weights[0u];
    let _e312 = first_2;
    let _e313 = textureLoad(marchedTexture, _e312, 0i);
    let _e316 = weights[1u];
    let _e317 = right;
    let _e318 = textureLoad(marchedTexture, _e317, 0i);
    let _e322 = weights[2u];
    let _e323 = below;
    let _e324 = textureLoad(marchedTexture, _e323, 0i);
    let _e328 = weights[3u];
    let _e329 = across_1;
    let _e330 = textureLoad(marchedTexture, _e329, 0i);
    let _e333 = sum_3;
    (*fog_1) = (((((_e313 * _e311) + (_e318 * _e316)) + (_e324 * _e322)) + (_e330 * _e328)) / vec4(_e333));
    return true;
}

fn dither_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    let _e135 = (*p_12);
    return fract((52.982918f * fract(dot(_e135, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_2: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e138 = (*v_2);
    let _e139 = (*v_2);
    length2_ = dot(_e138, _e139);
    let _e141 = length2_;
    if (_e141 > 0.00000000000000000001f) {
        let _e143 = (*v_2);
        let _e144 = length2_;
        local_8 = (_e143 * inverseSqrt(_e144));
    } else {
        let _e147 = (*fallback);
        local_8 = _e147;
    }
    let _e148 = local_8;
    return _e148;
}

fn main_1() {
    var size_3: vec2<i32>;
    var texel_3: vec2<i32>;
    var local_9: vec2<i32>;
    var position_1: vec2<f32>;
    var local_10: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_104: vec2<f32>;
    var param_105: vec2<i32>;
    var d_1: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_4: vec3<f32>;
    var l_4: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var sunScale: f32;
    var local_11: f32;
    var path: vec3<f32>;
    var dist_2: f32;
    var ray_6: vec3<f32>;
    var time_5: f32;
    var limit_3: f32;
    var steps_1: i32;
    var rows: vec2<f32>;
    var local_12: i32;
    var offset_1: f32;
    var param_108: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_4: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_109: vec2<i32>;
    var param_110: vec2<i32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: f32;
    var param_114: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_115: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: f32;
    var param_119: f32;
    var param_120: vec2<i32>;
    var param_121: vec3<f32>;
    var param_122: f32;
    var clearing_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var start: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_123: f32;
    var param_124: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_13: vec3<f32>;
    var h_2: f32;
    var cover_1: f32;
    var param_125: vec2<f32>;
    var param_126: f32;
    var param_127: vec4<f32>;
    var param_128: vec4<f32>;
    var density_2: f32;
    var param_129: f32;
    var above_1: f32;
    var sunlit_1: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: f32;
    var param_133: f32;
    var param_134: vec3<f32>;
    var param_135: vec2<i32>;
    var param_136: bool;
    var param_137: f32;
    var param_138: f32;
    var param_139: f32;
    var param_140: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_13: vec3<f32>;
    var param_141: vec3<f32>;
    var added: vec3<f32>;
    var param_142: vec3<f32>;
    var veil: f32;
    var phi_2639_: bool;
    var phi_2724_: bool;
    var phi_2745_: bool;
    var phi_2799_: bool;

    let _e230 = textureDimensions(sceneDepthTexture, 0i);
    size_3 = vec2<i32>(_e230);
    let _e235 = unnamed_1.fogData[32i][3u];
    if (i32(_e235) == 1i) {
        let _e238 = gl_FragCoord_1;
        local_9 = (vec2(2i) * vec2<i32>(_e238.xy));
    } else {
        let _e243 = gl_FragCoord_1;
        local_9 = vec2<i32>(_e243.xy);
    }
    let _e246 = local_9;
    let _e247 = size_3;
    texel_3 = min(_e246, (_e247 - vec2(1i)));
    let _e254 = unnamed_1.fogData[32i][3u];
    if (i32(_e254) == 1i) {
        let _e257 = texel_3;
        local_10 = (vec2<f32>(_e257) + vec2(1f));
    } else {
        let _e261 = gl_FragCoord_1;
        local_10 = _e261.xy;
    }
    let _e263 = local_10;
    position_1 = _e263;
    let _e264 = position_1;
    param_104 = _e264;
    let _e265 = size_3;
    param_105 = _e265;
    let _e266 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_104), (&param_105));
    ndc_1 = _e266;
    let _e267 = texel_3;
    let _e268 = textureLoad(sceneDepthTexture, _e267, 0i);
    d_1 = _e268.x;
    let _e270 = d_1;
    sky_1 = (_e270 >= 0.9999998f);
    let _e274 = unnamed_1.fogMatrices[0i];
    let _e275 = ndc_1;
    let _e276 = d_1;
    hit_1 = (_e274 * vec4<f32>(_e275.x, _e275.y, _e276, 1f));
    let _e283 = unnamed_1.fogData[0i];
    eye_4 = _e283.xyz;
    let _e287 = unnamed_1.fogData[1i];
    param_106 = _e287.xyz;
    param_107 = vec3<f32>(0f, 0f, 0f);
    let _e289 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    l_4 = _e289;
    let _e290 = l_4;
    let _e291 = l_4;
    if (dot(_e290, _e291) > 0f) {
        let _e297 = unnamed_1.fogData[4i][0u];
        local_11 = _e297;
    } else {
        local_11 = 0f;
    }
    let _e298 = local_11;
    sunScale = _e298;
    let _e299 = hit_1;
    let _e302 = hit_1[3u];
    let _e305 = eye_4;
    path = ((_e299.xyz / vec3(_e302)) - _e305);
    let _e307 = path;
    dist_2 = length(_e307);
    let _e309 = dist_2;
    let _e311 = !((_e309 > 0.00001f));
    phi_2639_ = _e311;
    if !(_e311) {
        let _e313 = dist_2;
        phi_2639_ = !((_e313 < 1000000000000000000000000000000f));
    }
    let _e317 = phi_2639_;
    if _e317 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e318 = path;
    let _e319 = dist_2;
    ray_6 = (_e318 / vec3(_e319));
    let _e325 = unnamed_1.fogData[0i][3u];
    time_5 = _e325;
    let _e326 = dist_2;
    let _e330 = unnamed_1.fogData[3i][3u];
    limit_3 = min(_e326, _e330);
    let _e335 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e335), 1i);
    let _e338 = gl_FragCoord_1;
    rows = _e338.xy;
    let _e343 = unnamed_1.fogData[32i][3u];
    if (i32(_e343) == 1i) {
        let _e347 = size_3[1u];
        local_12 = ((_e347 + 1i) / 2i);
    } else {
        let _e351 = size_3[1u];
        local_12 = _e351;
    }
    let _e352 = local_12;
    let _e355 = rows[1u];
    rows[1u] = (f32(_e352) - _e355);
    let _e358 = rows;
    param_108 = _e358;
    let _e359 = dither_u0028_vf2_u003b((&param_108));
    let _e363 = unnamed_1.fogData[32i][3u];
    offset_1 = fract((_e359 + fract(_e363)));
    let _e369 = unnamed.localLights[1i];
    grid_1 = _e369;
    let _e370 = ndc_1;
    let _e374 = grid_1;
    let _e378 = grid_1;
    tile_4 = vec2<i32>(clamp(floor((((_e370 * 0.5f) + vec2(0.5f)) * _e374.xy)), vec2<f32>(0f, 0f), max((_e378.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e388 = unnamed_1.fogData[6i][1u];
    let _e389 = (_e388 > 0f);
    phi_2724_ = _e389;
    if _e389 {
        let _e393 = unnamed_1.fogData[7i][3u];
        phi_2724_ = (_e393 > 0f);
    }
    let _e396 = phi_2724_;
    clouds_3 = _e396;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e400 = unnamed_1.fogData[32i][3u];
    let _e402 = (i32(_e400) == 2i);
    phi_2745_ = _e402;
    if _e402 {
        let _e403 = texel_3;
        param_109 = _e403;
        let _e404 = size_3;
        param_110 = _e404;
        let _e405 = eye_4;
        param_111 = _e405;
        let _e406 = ray_6;
        param_112 = _e406;
        let _e407 = limit_3;
        param_113 = _e407;
        let _e408 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_109), (&param_110), (&param_111), (&param_112), (&param_113), (&param_114));
        let _e409 = param_114;
        blended = _e409;
        phi_2745_ = _e408;
    }
    let _e411 = phi_2745_;
    if _e411 {
        let _e412 = blended;
        scattered_1 = _e412.xyz;
        let _e415 = blended[3u];
        transmittance_1 = _e415;
    } else {
        let _e416 = eye_4;
        param_115 = _e416;
        let _e417 = ray_6;
        param_116 = _e417;
        let _e418 = l_4;
        param_117 = _e418;
        let _e419 = limit_3;
        param_118 = _e419;
        let _e420 = offset_1;
        param_119 = _e420;
        let _e421 = tile_4;
        param_120 = _e421;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_115), (&param_116), (&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
        let _e422 = param_121;
        scattered_1 = _e422;
        let _e423 = param_122;
        transmittance_1 = _e423;
    }
    let _e427 = unnamed_1.fogData[32i][3u];
    if (i32(_e427) == 1i) {
        let _e430 = scattered_1;
        let _e433 = clamp(_e430, vec3(0f), vec3(65504f));
        let _e434 = transmittance_1;
        pixel = vec4<f32>(_e433.x, _e433.y, _e433.z, _e434);
        return;
    }
    let _e439 = transmittance_1;
    clearing_1 = _e439;
    let _e440 = sky_1;
    let _e441 = clouds_3;
    let _e442 = (_e440 && _e441);
    phi_2799_ = _e442;
    if _e442 {
        let _e444 = ray_6[1u];
        phi_2799_ = (_e444 > 0.01f);
    }
    let _e447 = phi_2799_;
    if _e447 {
        let _e451 = unnamed_1.fogData[6i][0u];
        let _e453 = eye_4[1u];
        let _e456 = ray_6[1u];
        lo_1 = ((_e451 - _e453) / _e456);
        let _e461 = unnamed_1.fogData[6i][0u];
        let _e465 = unnamed_1.fogData[6i][1u];
        let _e468 = eye_4[1u];
        let _e471 = ray_6[1u];
        hi_1 = (((_e461 + _e465) - _e468) / _e471);
        let _e473 = lo_1;
        let _e474 = hi_1;
        start = max(min(_e473, _e474), 0f);
        let _e477 = lo_1;
        let _e478 = hi_1;
        let _e480 = start;
        let _e484 = unnamed_1.fogData[6i][1u];
        let _e487 = ray_6[1u];
        end = min(max(_e477, _e478), (_e480 + ((4f * _e484) / max(_e487, 0.2f))));
        let _e493 = ray_6[1u];
        horizon = smoothstep(0.01f, 0.12f, _e493);
        let _e495 = end;
        let _e496 = start;
        let _e498 = horizon;
        if ((_e495 > _e496) && (_e498 > 0f)) {
            let _e501 = steps_1;
            cloudSteps = max((_e501 / 2i), 4i);
            let _e504 = end;
            let _e505 = start;
            let _e507 = cloudSteps;
            ct = ((_e504 - _e505) / f32(_e507));
            let _e510 = sunScale;
            let _e512 = ray_6;
            let _e513 = l_4;
            param_123 = 0.5f;
            param_124 = dot(_e512, _e513);
            let _e515 = phase_u0028_f1_u003b_f1_u003b((&param_123), (&param_124));
            cloudPhase = ((3.1415927f * _e510) * (0.12f + _e515));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e518 = k_2;
                if (_e518 < 128i) {
                    let _e520 = k_2;
                    let _e521 = cloudSteps;
                    if (_e520 >= _e521) {
                        break;
                    }
                    let _e523 = eye_4;
                    let _e524 = ray_6;
                    let _e525 = start;
                    let _e526 = k_2;
                    let _e528 = offset_1;
                    let _e530 = ct;
                    p_13 = (_e523 + (_e524 * (_e525 + ((f32(_e526) + _e528) * _e530))));
                    let _e536 = p_13[1u];
                    let _e540 = unnamed_1.fogData[6i][0u];
                    let _e545 = unnamed_1.fogData[6i][1u];
                    h_2 = ((_e536 - _e540) / _e545);
                    let _e547 = p_13;
                    param_125 = _e547.xz;
                    let _e549 = time_5;
                    param_126 = _e549;
                    let _e552 = unnamed_1.fogData[6i];
                    param_127 = _e552;
                    let _e555 = unnamed_1.fogData[7i];
                    param_128 = _e555;
                    let _e556 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_125), (&param_126), (&param_127), (&param_128));
                    cover_1 = _e556;
                    let _e557 = horizon;
                    let _e558 = cover_1;
                    let _e560 = h_2;
                    param_129 = _e560;
                    let _e561 = cloudProfile_u0028_f1_u003b((&param_129));
                    let _e566 = unnamed_1.fogData[6i][3u];
                    density_2 = (((_e557 * _e558) * _e561) * _e566);
                    let _e568 = density_2;
                    if (_e568 <= 0.0000001f) {
                        continue;
                    }
                    let _e570 = cover_1;
                    let _e574 = unnamed_1.fogData[6i][3u];
                    let _e579 = unnamed_1.fogData[6i][1u];
                    let _e581 = h_2;
                    let _e587 = l_4[1u];
                    above_1 = (((((_e570 * _e574) * _e579) * max((1f - _e581), 0f)) * 0.6f) / max(_e587, 0.05f));
                    let _e590 = above_1;
                    let _e593 = above_1;
                    let _e599 = l_4[1u];
                    sunlit_1 = (max(exp(-(_e590)), (0.3f * exp((-0.25f * _e593)))) * step(0f, _e599));
                    let _e602 = cloudPhase;
                    let _e603 = sunlit_1;
                    let _e607 = unnamed_1.fogData[32i];
                    let _e612 = unnamed_1.fogData[5i];
                    light_1 = ((_e607.xyz * (_e602 * _e603)) + (_e612.xyz * 3f));
                    let _e616 = density_2;
                    let _e618 = ct;
                    s = exp((-(_e616) * _e618));
                    let _e621 = cloudTransmittance;
                    let _e622 = light_1;
                    let _e624 = s;
                    let _e627 = cloudLight;
                    cloudLight = (_e627 + ((_e622 * _e621) * (1f - _e624)));
                    let _e629 = s;
                    let _e630 = cloudTransmittance;
                    cloudTransmittance = (_e630 * _e629);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e632 = k_2;
                    k_2 = (_e632 + 1i);
                }
            }
            let _e634 = transmittance_1;
            let _e635 = cloudLight;
            let _e637 = scattered_1;
            scattered_1 = (_e637 + (_e635 * _e634));
            let _e639 = cloudTransmittance;
            let _e640 = transmittance_1;
            transmittance_1 = (_e640 * _e639);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e645 = unnamed.weatherData[21i][0u];
    let _e649 = unnamed.weatherData[21i][1u];
    if ((_e645 + _e649) > 0f) {
        let _e655 = unnamed_1.fogMatrices[0i][0];
        let _e660 = size_3[0u];
        let _e663 = hit_1[3u];
        let _e665 = dist_2;
        pixelAngle_1 = ((2f * length(_e655.xyz)) / (f32(_e660) * max((abs(_e663) * _e665), 0.00000000000000000001f)));
        let _e670 = eye_4;
        param_130 = _e670;
        let _e671 = ray_6;
        param_131 = _e671;
        let _e672 = dist_2;
        param_132 = _e672;
        let _e673 = time_5;
        param_133 = _e673;
        let _e674 = l_4;
        param_134 = _e674;
        let _e675 = tile_4;
        param_135 = _e675;
        let _e676 = clouds_3;
        param_136 = _e676;
        let _e677 = clearing_1;
        param_137 = _e677;
        let _e678 = limit_3;
        param_138 = _e678;
        let _e679 = pixelAngle_1;
        param_139 = _e679;
        let _e680 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_130), (&param_131), (&param_132), (&param_133), (&param_134), (&param_135), (&param_136), (&param_137), (&param_138), (&param_139), (&param_140));
        let _e681 = param_140;
        glow_1 = _e681;
        flakes = _e680;
        let _e682 = scattered_1;
        let _e684 = flakes[3u];
        let _e687 = flakes;
        scattered_1 = ((_e682 * (1f - _e684)) + _e687.xyz);
        let _e691 = flakes[3u];
        let _e693 = transmittance_1;
        transmittance_1 = (_e693 * (1f - _e691));
        let _e698 = unnamed_1.fogData[1i][3u];
        let _e699 = glow_1;
        glow_1 = (_e699 * _e698);
    }
    let _e701 = scattered_1;
    let _e705 = unnamed_1.fogData[1i][3u];
    radiance = (_e701 * _e705);
    let _e710 = unnamed_1.fogData[4i][3u];
    if (_e710 > 0.5f) {
        let _e712 = radiance;
        let _e713 = glow_1;
        let _e717 = clamp((_e712 + _e713), vec3(0f), vec3(65504f));
        let _e718 = transmittance_1;
        pixel = vec4<f32>(_e717.x, _e717.y, _e717.z, _e718);
        return;
    }
    let _e723 = transmittance_1;
    coverage = (1f - _e723);
    let _e725 = coverage;
    if (_e725 > 0.00001f) {
        let _e727 = radiance;
        let _e728 = coverage;
        param_141 = (_e727 / vec3(_e728));
        let _e731 = linearToSrgb_u0028_vf3_u003b((&param_141));
        let _e732 = coverage;
        local_13 = (_e731 * _e732);
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e734 = local_13;
    display = _e734;
    let _e735 = display;
    let _e736 = offset_1;
    let _e739 = coverage;
    display = max((_e735 + vec3((((_e736 - 0.5f) / 255f) * _e739))), vec3(0f));
    let _e745 = glow_1;
    param_142 = _e745;
    let _e746 = linearToSrgb_u0028_vf3_u003b((&param_142));
    added = (_e746 * 0.5f);
    let _e749 = added[0u];
    let _e751 = added[1u];
    let _e753 = added[2u];
    veil = min(_e749, min(_e751, _e753));
    let _e756 = display;
    let _e757 = veil;
    let _e760 = added;
    let _e761 = ((_e756 * (1f - _e757)) + _e760);
    let _e762 = transmittance_1;
    let _e763 = veil;
    pixel = vec4<f32>(_e761.x, _e761.y, _e761.z, (_e762 * (1f - _e763)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
