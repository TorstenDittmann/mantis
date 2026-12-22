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
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e130 = (*c);
    (*c) = clamp(_e130, vec3(0f), vec3(1f));
    let _e134 = (*c);
    let _e139 = (*c);
    let _e141 = (*c);
    return select(((pow(_e134, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e139 * 12.92f), (_e141 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e131 = (*p);
    a = fract((_e131.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e135 = a;
    let _e136 = a;
    let _e141 = a;
    a = (_e141 + vec3(dot(_e135, (_e136.yzx + vec3(33.33f)))));
    let _e145 = a[0u];
    let _e147 = a[1u];
    let _e150 = a[2u];
    return fract(((_e145 + _e147) * _e150));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e136 = (*p_1);
    q = floor(_e136);
    let _e138 = (*p_1);
    f = fract(_e138);
    let _e140 = f;
    let _e141 = f;
    let _e143 = f;
    f = ((_e140 * _e141) * (vec2(3f) - (_e143 * 2f)));
    let _e148 = q;
    param = _e148;
    let _e149 = hash21_u0028_vf2_u003b((&param));
    let _e150 = q;
    param_1 = (_e150 + vec2<f32>(1f, 0f));
    let _e152 = hash21_u0028_vf2_u003b((&param_1));
    let _e154 = f[0u];
    let _e156 = q;
    param_2 = (_e156 + vec2<f32>(0f, 1f));
    let _e158 = hash21_u0028_vf2_u003b((&param_2));
    let _e159 = q;
    param_3 = (_e159 + vec2<f32>(1f, 1f));
    let _e161 = hash21_u0028_vf2_u003b((&param_3));
    let _e163 = f[0u];
    let _e166 = f[1u];
    return mix(mix(_e149, _e152, _e154), mix(_e158, _e161, _e163), _e166);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e138 = (*xz);
    let _e139 = (*motion);
    let _e141 = (*time);
    let _e145 = (*motion)[2u];
    p_2 = ((_e138 - (_e139.xy * _e141)) / vec2(_e145));
    let _e148 = p_2;
    param_4 = _e148;
    let _e149 = noise2_u0028_vf2_u003b((&param_4));
    let _e151 = p_2;
    param_5 = ((_e151 * 2.03f) + vec2(7.1f));
    let _e155 = noise2_u0028_vf2_u003b((&param_5));
    let _e158 = p_2;
    param_6 = ((_e158 * 4.11f) + vec2(2.3f));
    let _e162 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e149) + (0.3f * _e155)) + (0.2f * _e162));
    let _e166 = (*layer)[2u];
    let _e170 = (*layer)[2u];
    let _e173 = n;
    return smoothstep(((1f - _e166) - 0.12f), ((1f - _e170) + 0.12f), _e173);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_275_: bool;
    var phi_283_: bool;

    let _e141 = (*layer_1)[1u];
    let _e142 = (_e141 <= 0f);
    phi_275_ = _e142;
    if !(_e142) {
        let _e145 = (*motion_1)[3u];
        phi_275_ = (_e145 <= 0f);
    }
    let _e148 = phi_275_;
    phi_283_ = _e148;
    if !(_e148) {
        let _e151 = (*l)[1u];
        phi_283_ = (_e151 <= 0.01f);
    }
    let _e154 = phi_283_;
    if _e154 {
        return 1f;
    }
    let _e156 = (*layer_1)[0u];
    let _e158 = (*layer_1)[1u];
    let _e162 = (*p_3)[1u];
    let _e165 = (*l)[1u];
    t = (((_e156 + (0.5f * _e158)) - _e162) / _e165);
    let _e167 = t;
    if (_e167 <= 0f) {
        return 1f;
    }
    let _e169 = (*p_3);
    let _e171 = (*l);
    let _e173 = t;
    param_7 = (_e169.xz + (_e171.xz * _e173));
    let _e176 = (*time_1);
    param_8 = _e176;
    let _e177 = (*layer_1);
    param_9 = _e177;
    let _e178 = (*motion_1);
    param_10 = _e178;
    let _e179 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e181 = (*layer_1)[3u];
    let _e184 = (*layer_1)[1u];
    let _e188 = (*l)[1u];
    depth = ((((_e179 * _e181) * _e184) * 0.6f) / _e188);
    let _e190 = depth;
    let _e194 = (*motion_1)[3u];
    return mix(1f, exp(-(_e190)), _e194);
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
    var phi_767_: bool;
    var phi_774_: bool;
    var phi_853_: bool;
    var phi_860_: bool;

    let _e141 = unnamed.cascadeView[3u];
    count = i32(_e141);
    let _e143 = count;
    if (_e143 == 0i) {
        let _e147 = unnamed_1.fogMatrices[1i];
        let _e148 = (*p_4);
        c_1 = (_e147 * vec4<f32>(_e148.x, _e148.y, _e148.z, 1f));
        let _e154 = c_1;
        let _e157 = c_1[3u];
        q_1 = (_e154.xyz / vec3(_e157));
        let _e160 = q_1;
        uv = ((_e160.xy * 0.5f) + vec2(0.5f));
        let _e166 = uv[1u];
        uv[1u] = (1f - _e166);
        let _e169 = uv;
        let _e171 = any((_e169 < vec2<f32>(0f, 0f)));
        phi_767_ = _e171;
        if !(_e171) {
            let _e173 = uv;
            phi_767_ = any((_e173 > vec2<f32>(1f, 1f)));
        }
        let _e177 = phi_767_;
        phi_774_ = _e177;
        if !(_e177) {
            let _e180 = q_1[2u];
            phi_774_ = (_e180 > 1f);
        }
        let _e183 = phi_774_;
        if _e183 {
            return 1f;
        }
        let _e185 = q_1[2u];
        let _e187 = uv;
        let _e188 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e187, 0f);
        return step((_e185 - 0.0015f), _e188.x);
    }
    let _e191 = (*p_4);
    let _e194 = unnamed_1.fogData[0i];
    let _e198 = unnamed.cascadeView;
    depth_1 = dot((_e191 - _e194.xyz), _e198.xyz);
    i = 0i;
    loop {
        let _e201 = i;
        if (_e201 < 4i) {
            let _e203 = i;
            let _e204 = count;
            if (_e203 >= _e204) {
                break;
            }
            let _e206 = depth_1;
            let _e207 = i;
            let _e210 = unnamed.cascadeSplits[_e207];
            if (_e206 > _e210) {
                continue;
            }
            let _e212 = i;
            let _e215 = unnamed.cascadeMatrices[_e212];
            let _e216 = (*p_4);
            c_2 = (_e215 * vec4<f32>(_e216.x, _e216.y, _e216.z, 1f));
            let _e222 = c_2;
            uv_1 = ((_e222.xy * 0.5f) + vec2(0.5f));
            let _e228 = uv_1[1u];
            uv_1[1u] = (1f - _e228);
            let _e231 = uv_1;
            let _e233 = any((_e231 < vec2<f32>(0f, 0f)));
            phi_853_ = _e233;
            if !(_e233) {
                let _e235 = uv_1;
                phi_853_ = any((_e235 > vec2<f32>(1f, 1f)));
            }
            let _e239 = phi_853_;
            phi_860_ = _e239;
            if !(_e239) {
                let _e242 = c_2[2u];
                phi_860_ = (_e242 > 1f);
            }
            let _e245 = phi_860_;
            if _e245 {
                return 1f;
            }
            let _e247 = c_2[2u];
            let _e248 = i;
            let _e251 = unnamed.cascadeTexels[_e248];
            let _e253 = i;
            let _e256 = unnamed.cascadeDepths[_e253];
            z = (_e247 - ((1.5f * _e251) / _e256));
            let _e259 = z;
            let _e260 = i;
            let _e263 = uv_1[0u];
            let _e265 = count;
            let _e269 = uv_1[1u];
            let _e271 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e260) + _e263) / f32(_e265)), _e269), 0f);
            return step(_e259, _e271.x);
        } else {
            break;
        }
        continuing {
            let _e274 = i;
            i = (_e274 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e132 = (*g);
    let _e133 = (*g);
    let _e136 = (*g);
    let _e138 = (*c_3);
    d = ((1f + (_e132 * _e133)) - ((2f * _e136) * _e138));
    let _e141 = (*g);
    let _e142 = (*g);
    let _e145 = d;
    let _e147 = d;
    return ((1f - (_e141 * _e142)) / ((12.566371f * _e145) * sqrt(_e147)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e130 = (*index);
    let _e132 = (*index);
    let _e136 = textureLoad(localLightDataTexture, vec2<i32>((_e130 & 255i), (_e132 >> u32(8i))), 0i);
    return _e136;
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

    let _e171 = unnamed.localLights[0i][0u];
    if (_e171 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e175 = unnamed.localLights[1i];
    grid = _e175;
    let _e178 = unnamed.localLights[2i];
    slices = _e178;
    let _e179 = (*range);
    let _e181 = slices[0u];
    if (_e179 <= _e181) {
        local = 0i;
    } else {
        let _e183 = (*range);
        let _e185 = slices[0u];
        let _e189 = slices[1u];
        local = i32(floor((log((_e183 / _e185)) * _e189)));
    }
    let _e193 = local;
    slice = _e193;
    let _e194 = slice;
    let _e196 = grid[2u];
    if (_e194 >= i32(_e196)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e199 = slice;
    let _e201 = grid[1u];
    let _e205 = (*tile)[1u];
    let _e208 = grid[0u];
    let _e212 = (*tile)[0u];
    cluster = ((((_e199 * i32(_e201)) + _e205) * i32(_e208)) + _e212);
    let _e215 = grid[3u];
    let _e217 = cluster;
    param_11 = (i32(_e215) + (_e217 / 2i));
    let _e220 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e220;
    let _e221 = cluster;
    if ((_e221 & 1i) == 0i) {
        let _e224 = ranges;
        local_1 = _e224.xy;
    } else {
        let _e226 = ranges;
        local_1 = _e226.zw;
    }
    let _e228 = local_1;
    entry = _e228;
    let _e230 = entry[0u];
    first = i32(_e230);
    let _e233 = entry[1u];
    count_1 = i32(_e233);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e235 = k;
        let _e236 = count_1;
        if (_e235 < _e236) {
            let _e238 = first;
            let _e239 = k;
            item = (_e238 + _e239);
            let _e242 = slices[2u];
            let _e244 = item;
            param_12 = (i32(_e242) + (_e244 / 4i));
            let _e247 = lightTexel_u0028_i1_u003b((&param_12));
            let _e248 = item;
            let _e249 = (_e248 & 3i);
            i_1 = i32(select(select(select(_e247[0i], _e247[1i], (1i == _e249)), _e247[2i], (2i == _e249)), _e247[3i], (3i == _e249)));
            let _e265 = i_1;
            param_13 = (4i * _e265);
            let _e267 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e267;
            let _e268 = i_1;
            param_14 = ((4i * _e268) + 1i);
            let _e271 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e271;
            let _e272 = source;
            let _e274 = (*p_5);
            delta = (_e272.xyz - _e274);
            let _e276 = delta;
            let _e277 = delta;
            d2_ = dot(_e276, _e277);
            let _e280 = source[3u];
            let _e282 = source[3u];
            r2_ = (_e280 * _e282);
            let _e284 = d2_;
            let _e286 = d2_;
            let _e287 = r2_;
            if ((_e284 <= 0.00000000000000000001f) || (_e286 >= _e287)) {
                continue;
            }
            let _e290 = delta;
            let _e291 = d2_;
            toward = (_e290 * inverseSqrt(_e291));
            let _e294 = d2_;
            let _e295 = r2_;
            ratio = (_e294 / _e295);
            let _e297 = ratio;
            let _e298 = ratio;
            cutoff = max(0f, (1f - (_e297 * _e298)));
            let _e302 = cutoff;
            let _e303 = cutoff;
            let _e305 = d2_;
            attenuation = ((_e302 * _e303) / max(_e305, 0.01f));
            let _e308 = i_1;
            param_15 = ((4i * _e308) + 3i);
            let _e311 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e311;
            let _e313 = intensity[3u];
            if (_e313 > 0.5f) {
                let _e315 = i_1;
                param_16 = ((4i * _e315) + 2i);
                let _e318 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e318;
                let _e319 = cone;
                let _e321 = toward;
                angle = dot(_e319.xyz, -(_e321));
                let _e324 = angle;
                let _e326 = cone[3u];
                if (_e324 <= _e326) {
                    continue;
                }
                let _e329 = settings[0u];
                let _e331 = cone[3u];
                if (_e329 > _e331) {
                    let _e334 = cone[3u];
                    let _e336 = settings[0u];
                    let _e337 = angle;
                    let _e339 = attenuation;
                    attenuation = (_e339 * smoothstep(_e334, _e336, _e337));
                }
            }
            let _e341 = intensity;
            let _e344 = settings[2u];
            let _e346 = attenuation;
            let _e348 = (*ray);
            let _e349 = toward;
            let _e351 = (*g_1);
            param_17 = _e351;
            param_18 = dot(_e348, _e349);
            let _e352 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e354 = sum;
            sum = (_e354 + (((_e341.xyz * _e344) * _e346) * _e352));
            continue;
        } else {
            break;
        }
        continuing {
            let _e356 = k;
            k = (_e356 + 1i);
        }
    }
    let _e358 = sum;
    return _e358;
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

    let _e152 = unnamed_1.fogData[5i];
    let _e158 = unnamed.weatherData[1i][2u];
    let _e161 = unnamed.weatherData[3i];
    sky = ((_e152.xyz * 3.1415927f) + (_e161.xyz * _e158));
    let _e168 = unnamed_1.fogData[4i][1u];
    if (_e168 > 0f) {
        let _e173 = unnamed_1.fogData[4i][1u];
        let _e175 = (*p_6);
        param_19 = _e175;
        let _e176 = (*t_1);
        param_20 = _e176;
        let _e177 = (*tile_1);
        param_21 = _e177;
        let _e178 = (*ray_1);
        param_22 = _e178;
        param_23 = 0f;
        let _e179 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e181 = sky;
        sky = (_e181 + (_e179 * (_e173 * 4f)));
    }
    let _e184 = (*l_1)[1u];
    lit = (0.5f * max(_e184, 0f));
    let _e187 = lit;
    if (_e187 > 0f) {
        let _e189 = (*p_6);
        param_24 = _e189;
        let _e190 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e191 = lit;
        lit = (_e191 * _e190);
    }
    let _e193 = (*clouds);
    let _e194 = lit;
    if (_e193 && (_e194 > 0f)) {
        let _e197 = (*p_6);
        param_25 = _e197;
        let _e198 = (*l_1);
        param_26 = _e198;
        let _e199 = (*time_2);
        param_27 = _e199;
        let _e202 = unnamed_1.fogData[6i];
        param_28 = _e202;
        let _e205 = unnamed_1.fogData[7i];
        param_29 = _e205;
        let _e206 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e207 = lit;
        lit = (_e207 * _e206);
    }
    let _e211 = unnamed.weatherData[20i];
    let _e213 = sky;
    let _e214 = (*sun);
    let _e215 = lit;
    let _e219 = unnamed_1.fogData[32i];
    return (_e211.xyz * (_e213 + (_e219.xyz * (_e214 * _e215))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e135 = unnamed.rainMap[2i][1u];
    side = i32(_e135);
    let _e137 = side;
    let _e139 = (*at);
    (*at) = (_e139 & vec2((_e137 - 1i)));
    let _e142 = (*layer_2);
    let _e143 = side;
    let _e149 = (*at)[0u];
    let _e154 = (*at)[1u];
    let _e156 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e142 * (_e143 >> u32(2i)))) + (_e149 >> u32(2i))), _e154), 0i);
    let _e158 = (*at)[0u];
    let _e159 = (_e158 & 3i);
    return select(select(select(_e156[0i], _e156[1i], (1i == _e159)), _e156[2i], (2i == _e159)), _e156[3i], (3i == _e159));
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
    var phi_584_: bool;

    let _e150 = (*layer_3);
    if (_e150 == 0i) {
        let _e155 = unnamed.rainMap[2i][2u];
        local_2 = _e155;
    } else {
        let _e159 = unnamed.rainMap[2i][3u];
        local_2 = _e159;
    }
    let _e160 = local_2;
    if (_e160 < 0.5f) {
        return 0f;
    }
    let _e162 = (*layer_3);
    let _e165 = unnamed.rainMap[_e162];
    window = _e165;
    let _e166 = (*p_7);
    let _e168 = window;
    let _e171 = (*p_7)[1u];
    let _e177 = unnamed.rainMap[2i][0u];
    let _e180 = (*n_1);
    at_1 = ((((_e166.xz + (_e168.zw * _e171)) / vec2(_e177)) + (_e180.xz * 1.5f)) - vec2(0.5f));
    let _e187 = (*p_7)[1u];
    let _e191 = unnamed.rainMap[2i][0u];
    let _e194 = (*n_1)[1u];
    height = (_e187 + ((1.5f * _e191) * _e194));
    let _e197 = at_1;
    first_1 = floor(_e197);
    let _e199 = first_1;
    let _e200 = window;
    inside = (_e199 - _e200.xy);
    let _e203 = inside;
    let _e205 = any((_e203 < vec2<f32>(0f, 0f)));
    phi_584_ = _e205;
    if !(_e205) {
        let _e207 = inside;
        let _e211 = unnamed.rainMap[2i][1u];
        phi_584_ = any((_e207 >= vec2((_e211 - 1f))));
    }
    let _e217 = phi_584_;
    if _e217 {
        return 0f;
    }
    let _e218 = first_1;
    texel = vec2<i32>(_e218);
    let _e220 = at_1;
    let _e221 = first_1;
    f_1 = (_e220 - _e221);
    let _e223 = texel;
    param_30 = _e223;
    let _e224 = (*layer_3);
    param_31 = _e224;
    let _e225 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_30), (&param_31));
    let _e226 = texel;
    param_32 = (_e226 + vec2<i32>(1i, 0i));
    let _e228 = (*layer_3);
    param_33 = _e228;
    let _e229 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_32), (&param_33));
    let _e230 = texel;
    param_34 = (_e230 + vec2<i32>(0i, 1i));
    let _e232 = (*layer_3);
    param_35 = _e232;
    let _e233 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e234 = texel;
    param_36 = (_e234 + vec2<i32>(1i, 1i));
    let _e236 = (*layer_3);
    param_37 = _e236;
    let _e237 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    above = vec4<f32>(_e225, _e229, _e233, _e237);
    let _e239 = above;
    let _e240 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e239 > vec4(_e240)));
    let _e245 = covered[0u];
    let _e247 = covered[1u];
    let _e249 = f_1[0u];
    let _e252 = covered[2u];
    let _e254 = covered[3u];
    let _e256 = f_1[0u];
    let _e259 = f_1[1u];
    return mix(mix(_e245, _e247, _e249), mix(_e252, _e254, _e256), _e259);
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

    let _e143 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e143);
    let _e147 = unnamed.weatherData[2i];
    let _e152 = unnamed.weatherData[3i][3u];
    slant = (_e147.xy / vec2(max(_e152, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e156 = i_2;
        if (_e156 < 8i) {
            let _e158 = i_2;
            let _e159 = count_2;
            if (_e158 >= _e159) {
                break;
            }
            let _e161 = i_2;
            let _e166 = unnamed.weatherData[(4i + (2i * _e161))];
            lo = _e166.xyz;
            let _e168 = i_2;
            let _e173 = unnamed.weatherData[(5i + (2i * _e168))];
            hi = _e173.xyz;
            let _e176 = lo[1u];
            let _e178 = (*p_8)[1u];
            h = (_e176 - _e178);
            let _e180 = h;
            if (_e180 < 0f) {
                continue;
            }
            let _e182 = (*p_8);
            let _e184 = slant;
            let _e185 = h;
            q_2 = (_e182.xz - (_e184 * _e185));
            let _e189 = q_2[0u];
            let _e191 = lo[0u];
            let _e194 = hi[0u];
            let _e196 = q_2[0u];
            let _e200 = q_2[1u];
            let _e202 = lo[2u];
            let _e205 = hi[2u];
            let _e207 = q_2[1u];
            inside_1 = min(min((_e189 - _e191), (_e194 - _e196)), min((_e200 - _e202), (_e205 - _e207)));
            let _e211 = h;
            edge = (0.08f + (0.03f * _e211));
            let _e214 = cover;
            let _e215 = edge;
            let _e217 = edge;
            let _e218 = inside_1;
            cover = max(_e214, smoothstep(-(_e215), _e217, _e218));
            continue;
        } else {
            break;
        }
        continuing {
            let _e221 = i_2;
            i_2 = (_e221 + 1i);
        }
    }
    let _e223 = cover;
    return _e223;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;

    let _e135 = (*p_9);
    param_38 = _e135;
    let _e136 = shelterCover_u0028_vf3_u003b((&param_38));
    let _e137 = (*p_9);
    param_39 = _e137;
    param_40 = vec3<f32>(0f, 1f, 0f);
    let _e138 = (*layer_4);
    param_41 = _e138;
    let _e139 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
    return max(_e136, _e139);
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
    var phi_1494_: bool;
    var phi_1641_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e205 = unnamed.weatherData[21i][0u];
    rain = _e205;
    let _e209 = unnamed.weatherData[21i][1u];
    snow = _e209;
    let _e210 = (*ray_2);
    let _e212 = (*ray_2);
    flat2_ = dot(_e210.xz, _e212.xz);
    let _e215 = rain;
    let _e216 = snow;
    let _e219 = flat2_;
    if (((_e215 + _e216) <= 0f) || (_e219 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e222 = flat2_;
    flatLength = sqrt(_e222);
    let _e225 = (*ray_2)[2u];
    let _e227 = (*ray_2)[0u];
    angle_1 = atan2(_e225, _e227);
    let _e230 = (*ray_2)[2u];
    let _e233 = (*ray_2)[0u];
    let _e235 = flatLength;
    tangent = (vec2<f32>(-(_e230), _e233) / vec2(_e235));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e238 = layer_5;
        if (_e238 < 6i) {
            let _e240 = layer_5;
            radius = (1.5f * exp2(f32(_e240)));
            let _e244 = radius;
            let _e245 = flatLength;
            t_2 = (_e244 / _e245);
            let _e247 = t_2;
            let _e248 = (*dist);
            if (_e247 >= _e248) {
                break;
            }
            let _e250 = (*eye);
            let _e251 = (*ray_2);
            let _e252 = t_2;
            p_10 = (_e250 + (_e251 * _e252));
            let _e255 = angle_1;
            let _e256 = radius;
            u = (_e255 * _e256);
            let _e258 = layer_5;
            seed = (f32(_e258) * 13.7f);
            let _e261 = covered_1;
            let _e263 = (*clearing);
            let _e265 = t_2;
            let _e266 = (*limit);
            seen = ((1f - _e261) * pow(max(_e263, 0.000001f), min((_e265 / _e266), 1f)));
            let _e271 = rain;
            if (_e271 > 0f) {
                let _e273 = radius;
                let _e275 = radius;
                around = floor(((6.2831855f * _e273) / (0.09f + (0.02f * _e275))));
                let _e280 = radius;
                let _e282 = around;
                width = ((6.2831855f * _e280) / _e282);
                let _e284 = u;
                let _e286 = p_10[1u];
                let _e289 = unnamed.weatherData[2i];
                let _e291 = tangent;
                let _e296 = width;
                x = ((_e284 + ((_e286 * dot(_e289.xy, _e291)) / 9f)) / _e296);
                let _e298 = x;
                let _e299 = floor(_e298);
                let _e300 = around;
                column = (_e299 - (floor((_e299 / _e300)) * _e300));
                let _e306 = p_10[1u];
                let _e307 = (*time_3);
                let _e311 = column;
                let _e312 = seed;
                param_42 = vec2<f32>(_e311, (_e312 + 5.3f));
                let _e315 = hash21_u0028_vf2_u003b((&param_42));
                y = (((_e306 + (9f * _e307)) / 1.2f) + _e315);
                let _e317 = column;
                let _e318 = y;
                let _e321 = seed;
                cell = (vec2<f32>(_e317, floor(_e318)) + vec2(_e321));
                let _e324 = cell;
                param_43 = _e324;
                let _e325 = hash21_u0028_vf2_u003b((&param_43));
                let _e326 = rain;
                if (_e325 < _e326) {
                    let _e328 = radius;
                    real = (0.0015f + (0.0005f * _e328));
                    let _e331 = real;
                    let _e332 = (*pixelAngle);
                    let _e333 = t_2;
                    let _e336 = width;
                    drawn = min(max(_e331, (_e332 * _e333)), (0.2f * _e336));
                    let _e339 = x;
                    let _e342 = cell;
                    param_44 = (_e342 + vec2(3.1f));
                    let _e345 = hash21_u0028_vf2_u003b((&param_44));
                    let _e349 = width;
                    let _e351 = drawn;
                    across = ((abs(((fract(_e339) - 0.2f) - (0.6f * _e345))) * _e349) / _e351);
                    let _e353 = y;
                    let _e355 = cell;
                    param_45 = (_e355 + vec2(7.7f));
                    let _e358 = hash21_u0028_vf2_u003b((&param_45));
                    along = (((fract(_e353) - (_e358 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e363 = across;
                    let _e366 = along;
                    let _e368 = along;
                    let _e373 = real;
                    let _e374 = drawn;
                    a_1 = ((max((1f - _e363), 0f) * clamp(((5f * _e366) * (1f - _e368)), 0f, 1f)) * min((_e373 / _e374), 1f));
                    let _e378 = cell;
                    param_46 = (_e378 + vec2(11.9f));
                    let _e381 = hash21_u0028_vf2_u003b((&param_46));
                    let _e384 = radius;
                    let _e386 = (*dist);
                    let _e387 = t_2;
                    let _e391 = a_1;
                    a_1 = (_e391 * ((0.3f * (0.5f + _e381)) * smoothstep(0f, (0.1f * _e384), (_e386 - _e387))));
                    let _e393 = a_1;
                    let _e394 = (_e393 > 0f);
                    phi_1494_ = _e394;
                    if _e394 {
                        let _e395 = p_10;
                        param_47 = _e395;
                        param_48 = 0i;
                        let _e396 = airCover_u0028_vf3_u003b_i1_u003b((&param_47), (&param_48));
                        phi_1494_ = (_e396 <= 0.5f);
                    }
                    let _e399 = phi_1494_;
                    if _e399 {
                        let _e400 = a_1;
                        let _e401 = seen;
                        let _e403 = p_10;
                        param_49 = _e403;
                        let _e404 = t_2;
                        param_50 = _e404;
                        let _e405 = (*ray_2);
                        param_51 = _e405;
                        let _e406 = (*l_2);
                        param_52 = _e406;
                        let _e407 = (*time_3);
                        param_53 = _e407;
                        let _e408 = (*tile_2);
                        param_54 = _e408;
                        let _e409 = (*clouds_1);
                        param_55 = _e409;
                        param_56 = 0.6f;
                        let _e410 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e412 = (*glow);
                        (*glow) = (_e412 + (_e410 * (_e400 * _e401)));
                    }
                }
            }
            let _e414 = snow;
            let _e416 = layer_5;
            if ((_e414 > 0f) && (_e416 < 4i)) {
                fall = 1.4f;
                let _e419 = u;
                let _e421 = p_10[1u];
                let _e424 = unnamed.weatherData[2i];
                let _e426 = tangent;
                let _e429 = fall;
                x_1 = (_e419 + ((_e421 * dot(_e424.xy, _e426)) / _e429));
                let _e433 = p_10[1u];
                let _e434 = fall;
                let _e435 = (*time_3);
                y_1 = (_e433 + (_e434 * _e435));
                let _e438 = x_1;
                let _e439 = y_1;
                let _e444 = seed;
                cell_1 = ((floor((vec2<f32>(_e438, _e439) / vec2(0.35f))) + vec2(_e444)) + vec2(41f));
                let _e449 = cell_1;
                param_57 = _e449;
                let _e450 = hash21_u0028_vf2_u003b((&param_57));
                let _e451 = snow;
                if (_e450 < _e451) {
                    let _e453 = x_1;
                    let _e454 = y_1;
                    let _e461 = cell_1;
                    param_58 = (_e461 + vec2(1.3f));
                    let _e464 = hash21_u0028_vf2_u003b((&param_58));
                    let _e465 = cell_1;
                    param_59 = (_e465 + vec2(9.1f));
                    let _e468 = hash21_u0028_vf2_u003b((&param_59));
                    center = (((floor((vec2<f32>(_e453, _e454) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e464, _e468) * 0.6f)) * 0.35f);
                    let _e473 = (*time_3);
                    let _e475 = cell_1;
                    param_60 = (_e475 + vec2(4.4f));
                    let _e478 = hash21_u0028_vf2_u003b((&param_60));
                    let _e484 = center[0u];
                    center[0u] = (_e484 + (0.06f * sin(((_e473 * 1.7f) + (6.28f * _e478)))));
                    let _e487 = x_1;
                    let _e488 = y_1;
                    let _e490 = center;
                    let _e493 = radius;
                    r = (length((vec2<f32>(_e487, _e488) - _e490)) / (0.012f + (0.004f * _e493)));
                    let _e497 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e497)) * 0.85f);
                    let _e501 = a_2;
                    let _e502 = (_e501 > 0f);
                    phi_1641_ = _e502;
                    if _e502 {
                        let _e503 = p_10;
                        param_61 = _e503;
                        param_62 = 1i;
                        let _e504 = airCover_u0028_vf3_u003b_i1_u003b((&param_61), (&param_62));
                        phi_1641_ = (_e504 <= 0.5f);
                    }
                    let _e507 = phi_1641_;
                    if _e507 {
                        let _e508 = a_2;
                        let _e509 = covered_1;
                        let _e513 = p_10;
                        param_63 = _e513;
                        let _e514 = t_2;
                        param_64 = _e514;
                        let _e515 = (*ray_2);
                        param_65 = _e515;
                        let _e516 = (*l_2);
                        param_66 = _e516;
                        let _e517 = (*time_3);
                        param_67 = _e517;
                        let _e518 = (*tile_2);
                        param_68 = _e518;
                        let _e519 = (*clouds_1);
                        param_69 = _e519;
                        param_70 = 1f;
                        let _e520 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                        let _e522 = sum_1;
                        sum_1 = (_e522 + (_e520 * ((_e508 * (1f - _e509)) * 0.9f)));
                        let _e524 = a_2;
                        let _e525 = covered_1;
                        let _e528 = covered_1;
                        covered_1 = (_e528 + (_e524 * (1f - _e525)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e530 = layer_5;
            layer_5 = (_e530 + 1i);
        }
    }
    let _e532 = sum_1;
    let _e533 = covered_1;
    return vec4<f32>(_e532.x, _e532.y, _e532.z, _e533);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e130 = (*h_1);
    let _e132 = (*h_1);
    return (smoothstep(0f, 0.25f, _e130) * smoothstep(1f, 0.55f, _e132));
}

fn dither_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    let _e130 = (*p_11);
    return fract((52.982918f * fract(dot(_e130, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e133 = (*v);
    let _e134 = (*v);
    length2_ = dot(_e133, _e134);
    let _e136 = length2_;
    if (_e136 > 0.00000000000000000001f) {
        let _e138 = (*v);
        let _e139 = length2_;
        local_3 = (_e138 * inverseSqrt(_e139));
    } else {
        let _e142 = (*fallback);
        local_3 = _e142;
    }
    let _e143 = local_3;
    return _e143;
}

fn main_1() {
    var size: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var d_1: f32;
    var sky_1: bool;
    var hit: vec4<f32>;
    var eye_1: vec3<f32>;
    var l_3: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var sunScale: f32;
    var local_4: f32;
    var path: vec3<f32>;
    var dist_1: f32;
    var ray_3: vec3<f32>;
    var time_4: f32;
    var g_2: f32;
    var limit_1: f32;
    var steps: i32;
    var rows: vec2<f32>;
    var dt: f32;
    var offset: f32;
    var param_73: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_3: vec2<i32>;
    var volumes: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var param_74: f32;
    var param_75: f32;
    var rainHaze: f32;
    var snowHaze: f32;
    var scattered: vec3<f32>;
    var transmittance: f32;
    var k_1: i32;
    var t_3: f32;
    var p_12: vec3<f32>;
    var fog: f32;
    var param_76: vec3<f32>;
    var param_77: i32;
    var param_78: vec3<f32>;
    var param_79: i32;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v_1: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_5: vec3<f32>;
    var r2_1: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_80: vec2<f32>;
    var param_81: vec2<f32>;
    var density: f32;
    var sun_1: f32;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: f32;
    var param_86: vec4<f32>;
    var param_87: vec4<f32>;
    var light: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: f32;
    var param_90: vec2<i32>;
    var param_91: vec3<f32>;
    var param_92: f32;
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
    var param_93: f32;
    var param_94: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_13: vec3<f32>;
    var h_2: f32;
    var cover_1: f32;
    var param_95: vec2<f32>;
    var param_96: f32;
    var param_97: vec4<f32>;
    var param_98: vec4<f32>;
    var density_1: f32;
    var param_99: f32;
    var above_1: f32;
    var sunlit: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: f32;
    var param_104: vec3<f32>;
    var param_105: vec2<i32>;
    var param_106: bool;
    var param_107: f32;
    var param_108: f32;
    var param_109: f32;
    var param_110: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_6: vec3<f32>;
    var param_111: vec3<f32>;
    var added: vec3<f32>;
    var param_112: vec3<f32>;
    var veil: f32;
    var phi_1807_: bool;
    var phi_1886_: bool;
    var phi_2034_: bool;
    var phi_2193_: bool;

    let _e246 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e246);
    let _e248 = gl_FragCoord_1;
    let _e251 = size;
    texel_1 = min(vec2<i32>(_e248.xy), (_e251 - vec2(1i)));
    let _e255 = gl_FragCoord_1;
    let _e257 = size;
    ndc = (((_e255.xy / vec2<f32>(_e257)) * 2f) - vec2(1f));
    let _e264 = ndc[1u];
    ndc[1u] = -(_e264);
    let _e267 = texel_1;
    let _e268 = textureLoad(sceneDepthTexture, _e267, 0i);
    d_1 = _e268.x;
    let _e270 = d_1;
    sky_1 = (_e270 >= 0.9999998f);
    let _e274 = unnamed_1.fogMatrices[0i];
    let _e275 = ndc;
    let _e276 = d_1;
    hit = (_e274 * vec4<f32>(_e275.x, _e275.y, _e276, 1f));
    let _e283 = unnamed_1.fogData[0i];
    eye_1 = _e283.xyz;
    let _e287 = unnamed_1.fogData[1i];
    param_71 = _e287.xyz;
    param_72 = vec3<f32>(0f, 0f, 0f);
    let _e289 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_71), (&param_72));
    l_3 = _e289;
    let _e290 = l_3;
    let _e291 = l_3;
    if (dot(_e290, _e291) > 0f) {
        let _e297 = unnamed_1.fogData[4i][0u];
        local_4 = _e297;
    } else {
        local_4 = 0f;
    }
    let _e298 = local_4;
    sunScale = _e298;
    let _e299 = hit;
    let _e302 = hit[3u];
    let _e305 = eye_1;
    path = ((_e299.xyz / vec3(_e302)) - _e305);
    let _e307 = path;
    dist_1 = length(_e307);
    let _e309 = dist_1;
    let _e311 = !((_e309 > 0.00001f));
    phi_1807_ = _e311;
    if !(_e311) {
        let _e313 = dist_1;
        phi_1807_ = !((_e313 < 1000000000000000000000000000000f));
    }
    let _e317 = phi_1807_;
    if _e317 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e318 = path;
    let _e319 = dist_1;
    ray_3 = (_e318 / vec3(_e319));
    let _e325 = unnamed_1.fogData[0i][3u];
    time_4 = _e325;
    let _e329 = unnamed_1.fogData[3i][2u];
    g_2 = _e329;
    let _e330 = dist_1;
    let _e334 = unnamed_1.fogData[3i][3u];
    limit_1 = min(_e330, _e334);
    let _e339 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e339), 1i);
    let _e342 = gl_FragCoord_1;
    rows = _e342.xy;
    let _e345 = size[1u];
    let _e348 = rows[1u];
    rows[1u] = (f32(_e345) - _e348);
    let _e351 = limit_1;
    let _e352 = steps;
    dt = (_e351 / f32(_e352));
    let _e355 = rows;
    param_73 = _e355;
    let _e356 = dither_u0028_vf2_u003b((&param_73));
    offset = _e356;
    let _e359 = unnamed.localLights[1i];
    grid_1 = _e359;
    let _e360 = ndc;
    let _e364 = grid_1;
    let _e368 = grid_1;
    tile_3 = vec2<i32>(clamp(floor((((_e360 * 0.5f) + vec2(0.5f)) * _e364.xy)), vec2<f32>(0f, 0f), max((_e368.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e378 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e378);
    let _e383 = unnamed_1.fogData[6i][1u];
    let _e384 = (_e383 > 0f);
    phi_1886_ = _e384;
    if _e384 {
        let _e388 = unnamed_1.fogData[7i][3u];
        phi_1886_ = (_e388 > 0f);
    }
    let _e391 = phi_1886_;
    clouds_2 = _e391;
    let _e392 = sunScale;
    let _e394 = ray_3;
    let _e395 = l_3;
    let _e397 = g_2;
    param_74 = _e397;
    param_75 = dot(_e394, _e395);
    let _e398 = phase_u0028_f1_u003b_f1_u003b((&param_74), (&param_75));
    sunPhase = ((3.1415927f * _e392) * _e398);
    let _e403 = unnamed.weatherData[0i][3u];
    rainHaze = (0.012f * _e403);
    let _e408 = unnamed.weatherData[2i][2u];
    snowHaze = (0.03f * _e408);
    scattered = vec3<f32>(0f, 0f, 0f);
    transmittance = 1f;
    k_1 = 0i;
    loop {
        let _e410 = k_1;
        if (_e410 < 256i) {
            let _e412 = k_1;
            let _e413 = steps;
            if (_e412 >= _e413) {
                break;
            }
            let _e415 = k_1;
            let _e417 = offset;
            let _e419 = dt;
            t_3 = ((f32(_e415) + _e417) * _e419);
            let _e421 = eye_1;
            let _e422 = ray_3;
            let _e423 = t_3;
            p_12 = (_e421 + (_e422 * _e423));
            let _e429 = unnamed_1.fogData[2i][3u];
            let _e433 = unnamed_1.fogData[3i][1u];
            let _e436 = p_12[1u];
            let _e440 = unnamed_1.fogData[3i][0u];
            fog = (_e429 * exp((-(_e433) * max((_e436 - _e440), 0f))));
            let _e446 = rainHaze;
            if (_e446 > 0f) {
                let _e448 = rainHaze;
                let _e449 = p_12;
                param_76 = _e449;
                param_77 = 0i;
                let _e450 = airCover_u0028_vf3_u003b_i1_u003b((&param_76), (&param_77));
                let _e453 = fog;
                fog = (_e453 + (_e448 * (1f - _e450)));
            }
            let _e455 = snowHaze;
            if (_e455 > 0f) {
                let _e457 = snowHaze;
                let _e458 = p_12;
                param_78 = _e458;
                param_79 = 1i;
                let _e459 = airCover_u0028_vf3_u003b_i1_u003b((&param_78), (&param_79));
                let _e462 = fog;
                fog = (_e462 + (_e457 * (1f - _e459)));
            }
            let _e464 = fog;
            extinction = _e464;
            let _e467 = unnamed_1.fogData[2i];
            let _e469 = fog;
            albedo = (_e467.xyz * _e469);
            v_1 = 0i;
            loop {
                let _e471 = v_1;
                if (_e471 < 8i) {
                    let _e473 = v_1;
                    let _e474 = volumes;
                    if (_e473 >= _e474) {
                        break;
                    }
                    let _e476 = v_1;
                    let _e481 = unnamed_1.fogData[(8i + (3i * _e476))];
                    sphere = _e481;
                    let _e482 = v_1;
                    let _e487 = unnamed_1.fogData[(9i + (3i * _e482))];
                    material = _e487;
                    let _e488 = p_12;
                    let _e489 = sphere;
                    local_5 = (_e488 - _e489.xyz);
                    let _e492 = local_5;
                    let _e493 = local_5;
                    let _e496 = sphere[3u];
                    let _e498 = sphere[3u];
                    r2_1 = (dot(_e492, _e493) / (_e496 * _e498));
                    let _e501 = r2_1;
                    let _e502 = (_e501 >= 1f);
                    phi_2034_ = _e502;
                    if !(_e502) {
                        let _e505 = material[3u];
                        phi_2034_ = (_e505 <= 0f);
                    }
                    let _e508 = phi_2034_;
                    if _e508 {
                        continue;
                    }
                    let _e509 = local_5;
                    let _e510 = v_1;
                    let _e515 = unnamed_1.fogData[(10i + (3i * _e510))];
                    let _e517 = time_4;
                    let _e521 = sphere[3u];
                    w = ((_e509 - (_e515.xyz * _e517)) * (3f / _e521));
                    let _e524 = w;
                    param_80 = (_e524.xz + vec2(1.7f));
                    let _e528 = noise2_u0028_vf2_u003b((&param_80));
                    let _e529 = w;
                    param_81 = ((_e529.xy * 1.3f) + vec2(4.1f));
                    let _e534 = noise2_u0028_vf2_u003b((&param_81));
                    billow = (0.5f * (_e528 + _e534));
                    let _e538 = material[3u];
                    let _e539 = r2_1;
                    let _e542 = r2_1;
                    let _e545 = billow;
                    density = (((_e538 * (1f - _e539)) * (1f - _e542)) * (0.3f + (1.4f * _e545)));
                    let _e549 = density;
                    let _e550 = extinction;
                    extinction = (_e550 + _e549);
                    let _e552 = material;
                    let _e554 = density;
                    let _e556 = albedo;
                    albedo = (_e556 + (_e552.xyz * _e554));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e558 = v_1;
                    v_1 = (_e558 + 1i);
                }
            }
            let _e560 = extinction;
            if (_e560 <= 0.0000001f) {
                continue;
            }
            let _e562 = p_12;
            param_82 = _e562;
            let _e563 = sunShadow_u0028_vf3_u003b((&param_82));
            sun_1 = _e563;
            let _e564 = clouds_2;
            let _e565 = sun_1;
            if (_e564 && (_e565 > 0f)) {
                let _e568 = p_12;
                param_83 = _e568;
                let _e569 = l_3;
                param_84 = _e569;
                let _e570 = time_4;
                param_85 = _e570;
                let _e573 = unnamed_1.fogData[6i];
                param_86 = _e573;
                let _e576 = unnamed_1.fogData[7i];
                param_87 = _e576;
                let _e577 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_83), (&param_84), (&param_85), (&param_86), (&param_87));
                let _e578 = sun_1;
                sun_1 = (_e578 * _e577);
            }
            let _e580 = sunPhase;
            let _e581 = sun_1;
            let _e585 = unnamed_1.fogData[32i];
            let _e590 = unnamed_1.fogData[5i];
            light = ((_e585.xyz * (_e580 * _e581)) + _e590.xyz);
            let _e596 = unnamed_1.fogData[4i][1u];
            if (_e596 > 0f) {
                let _e601 = unnamed_1.fogData[4i][1u];
                let _e602 = p_12;
                param_88 = _e602;
                let _e603 = t_3;
                param_89 = _e603;
                let _e604 = tile_3;
                param_90 = _e604;
                let _e605 = ray_3;
                param_91 = _e605;
                let _e606 = g_2;
                param_92 = _e606;
                let _e607 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_88), (&param_89), (&param_90), (&param_91), (&param_92));
                let _e609 = light;
                light = (_e609 + (_e607 * _e601));
            }
            let _e611 = extinction;
            let _e613 = dt;
            fade = exp((-(_e611) * _e613));
            let _e616 = transmittance;
            let _e617 = albedo;
            let _e619 = light;
            let _e621 = fade;
            let _e624 = extinction;
            let _e627 = scattered;
            scattered = (_e627 + ((((_e617 * _e616) * _e619) * (1f - _e621)) / vec3(_e624)));
            let _e629 = fade;
            let _e630 = transmittance;
            transmittance = (_e630 * _e629);
            continue;
        } else {
            break;
        }
        continuing {
            let _e632 = k_1;
            k_1 = (_e632 + 1i);
        }
    }
    let _e634 = transmittance;
    clearing_1 = _e634;
    let _e635 = sky_1;
    let _e636 = clouds_2;
    let _e637 = (_e635 && _e636);
    phi_2193_ = _e637;
    if _e637 {
        let _e639 = ray_3[1u];
        phi_2193_ = (_e639 > 0.01f);
    }
    let _e642 = phi_2193_;
    if _e642 {
        let _e646 = unnamed_1.fogData[6i][0u];
        let _e648 = eye_1[1u];
        let _e651 = ray_3[1u];
        lo_1 = ((_e646 - _e648) / _e651);
        let _e656 = unnamed_1.fogData[6i][0u];
        let _e660 = unnamed_1.fogData[6i][1u];
        let _e663 = eye_1[1u];
        let _e666 = ray_3[1u];
        hi_1 = (((_e656 + _e660) - _e663) / _e666);
        let _e668 = lo_1;
        let _e669 = hi_1;
        start = max(min(_e668, _e669), 0f);
        let _e672 = lo_1;
        let _e673 = hi_1;
        let _e675 = start;
        let _e679 = unnamed_1.fogData[6i][1u];
        let _e682 = ray_3[1u];
        end = min(max(_e672, _e673), (_e675 + ((4f * _e679) / max(_e682, 0.2f))));
        let _e688 = ray_3[1u];
        horizon = smoothstep(0.01f, 0.12f, _e688);
        let _e690 = end;
        let _e691 = start;
        let _e693 = horizon;
        if ((_e690 > _e691) && (_e693 > 0f)) {
            let _e696 = steps;
            cloudSteps = max((_e696 / 2i), 4i);
            let _e699 = end;
            let _e700 = start;
            let _e702 = cloudSteps;
            ct = ((_e699 - _e700) / f32(_e702));
            let _e705 = sunScale;
            let _e707 = ray_3;
            let _e708 = l_3;
            param_93 = 0.5f;
            param_94 = dot(_e707, _e708);
            let _e710 = phase_u0028_f1_u003b_f1_u003b((&param_93), (&param_94));
            cloudPhase = ((3.1415927f * _e705) * (0.12f + _e710));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e713 = k_2;
                if (_e713 < 128i) {
                    let _e715 = k_2;
                    let _e716 = cloudSteps;
                    if (_e715 >= _e716) {
                        break;
                    }
                    let _e718 = eye_1;
                    let _e719 = ray_3;
                    let _e720 = start;
                    let _e721 = k_2;
                    let _e723 = offset;
                    let _e725 = ct;
                    p_13 = (_e718 + (_e719 * (_e720 + ((f32(_e721) + _e723) * _e725))));
                    let _e731 = p_13[1u];
                    let _e735 = unnamed_1.fogData[6i][0u];
                    let _e740 = unnamed_1.fogData[6i][1u];
                    h_2 = ((_e731 - _e735) / _e740);
                    let _e742 = p_13;
                    param_95 = _e742.xz;
                    let _e744 = time_4;
                    param_96 = _e744;
                    let _e747 = unnamed_1.fogData[6i];
                    param_97 = _e747;
                    let _e750 = unnamed_1.fogData[7i];
                    param_98 = _e750;
                    let _e751 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_95), (&param_96), (&param_97), (&param_98));
                    cover_1 = _e751;
                    let _e752 = horizon;
                    let _e753 = cover_1;
                    let _e755 = h_2;
                    param_99 = _e755;
                    let _e756 = cloudProfile_u0028_f1_u003b((&param_99));
                    let _e761 = unnamed_1.fogData[6i][3u];
                    density_1 = (((_e752 * _e753) * _e756) * _e761);
                    let _e763 = density_1;
                    if (_e763 <= 0.0000001f) {
                        continue;
                    }
                    let _e765 = cover_1;
                    let _e769 = unnamed_1.fogData[6i][3u];
                    let _e774 = unnamed_1.fogData[6i][1u];
                    let _e776 = h_2;
                    let _e782 = l_3[1u];
                    above_1 = (((((_e765 * _e769) * _e774) * max((1f - _e776), 0f)) * 0.6f) / max(_e782, 0.05f));
                    let _e785 = above_1;
                    let _e788 = above_1;
                    let _e794 = l_3[1u];
                    sunlit = (max(exp(-(_e785)), (0.3f * exp((-0.25f * _e788)))) * step(0f, _e794));
                    let _e797 = cloudPhase;
                    let _e798 = sunlit;
                    let _e802 = unnamed_1.fogData[32i];
                    let _e807 = unnamed_1.fogData[5i];
                    light_1 = ((_e802.xyz * (_e797 * _e798)) + (_e807.xyz * 3f));
                    let _e811 = density_1;
                    let _e813 = ct;
                    s = exp((-(_e811) * _e813));
                    let _e816 = cloudTransmittance;
                    let _e817 = light_1;
                    let _e819 = s;
                    let _e822 = cloudLight;
                    cloudLight = (_e822 + ((_e817 * _e816) * (1f - _e819)));
                    let _e824 = s;
                    let _e825 = cloudTransmittance;
                    cloudTransmittance = (_e825 * _e824);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e827 = k_2;
                    k_2 = (_e827 + 1i);
                }
            }
            let _e829 = transmittance;
            let _e830 = cloudLight;
            let _e832 = scattered;
            scattered = (_e832 + (_e830 * _e829));
            let _e834 = cloudTransmittance;
            let _e835 = transmittance;
            transmittance = (_e835 * _e834);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e840 = unnamed.weatherData[21i][0u];
    let _e844 = unnamed.weatherData[21i][1u];
    if ((_e840 + _e844) > 0f) {
        let _e850 = unnamed_1.fogMatrices[0i][0];
        let _e855 = size[0u];
        let _e858 = hit[3u];
        let _e860 = dist_1;
        pixelAngle_1 = ((2f * length(_e850.xyz)) / (f32(_e855) * max((abs(_e858) * _e860), 0.00000000000000000001f)));
        let _e865 = eye_1;
        param_100 = _e865;
        let _e866 = ray_3;
        param_101 = _e866;
        let _e867 = dist_1;
        param_102 = _e867;
        let _e868 = time_4;
        param_103 = _e868;
        let _e869 = l_3;
        param_104 = _e869;
        let _e870 = tile_3;
        param_105 = _e870;
        let _e871 = clouds_2;
        param_106 = _e871;
        let _e872 = clearing_1;
        param_107 = _e872;
        let _e873 = limit_1;
        param_108 = _e873;
        let _e874 = pixelAngle_1;
        param_109 = _e874;
        let _e875 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109), (&param_110));
        let _e876 = param_110;
        glow_1 = _e876;
        flakes = _e875;
        let _e877 = scattered;
        let _e879 = flakes[3u];
        let _e882 = flakes;
        scattered = ((_e877 * (1f - _e879)) + _e882.xyz);
        let _e886 = flakes[3u];
        let _e888 = transmittance;
        transmittance = (_e888 * (1f - _e886));
        let _e893 = unnamed_1.fogData[1i][3u];
        let _e894 = glow_1;
        glow_1 = (_e894 * _e893);
    }
    let _e896 = scattered;
    let _e900 = unnamed_1.fogData[1i][3u];
    radiance = (_e896 * _e900);
    let _e905 = unnamed_1.fogData[4i][3u];
    if (_e905 > 0.5f) {
        let _e907 = radiance;
        let _e908 = glow_1;
        let _e912 = clamp((_e907 + _e908), vec3(0f), vec3(65504f));
        let _e913 = transmittance;
        pixel = vec4<f32>(_e912.x, _e912.y, _e912.z, _e913);
        return;
    }
    let _e918 = transmittance;
    coverage = (1f - _e918);
    let _e920 = coverage;
    if (_e920 > 0.00001f) {
        let _e922 = radiance;
        let _e923 = coverage;
        param_111 = (_e922 / vec3(_e923));
        let _e926 = linearToSrgb_u0028_vf3_u003b((&param_111));
        let _e927 = coverage;
        local_6 = (_e926 * _e927);
    } else {
        local_6 = vec3<f32>(0f, 0f, 0f);
    }
    let _e929 = local_6;
    display = _e929;
    let _e930 = display;
    let _e931 = offset;
    let _e934 = coverage;
    display = max((_e930 + vec3((((_e931 - 0.5f) / 255f) * _e934))), vec3(0f));
    let _e940 = glow_1;
    param_112 = _e940;
    let _e941 = linearToSrgb_u0028_vf3_u003b((&param_112));
    added = (_e941 * 0.5f);
    let _e944 = added[0u];
    let _e946 = added[1u];
    let _e948 = added[2u];
    veil = min(_e944, min(_e946, _e948));
    let _e951 = display;
    let _e952 = veil;
    let _e955 = added;
    let _e956 = ((_e951 * (1f - _e952)) + _e955);
    let _e957 = transmittance;
    let _e958 = veil;
    pixel = vec4<f32>(_e956.x, _e956.y, _e956.z, (_e957 * (1f - _e958)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
