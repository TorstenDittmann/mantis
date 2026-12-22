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
}

struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 33>,
}

@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(3) @binding(1)
var<uniform> unnamed_1: Fog;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e123 = (*c);
    (*c) = clamp(_e123, vec3(0f), vec3(1f));
    let _e127 = (*c);
    let _e132 = (*c);
    let _e134 = (*c);
    return select(((pow(_e127, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e132 * 12.92f), (_e134 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e124 = (*p);
    a = fract((_e124.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e128 = a;
    let _e129 = a;
    let _e134 = a;
    a = (_e134 + vec3(dot(_e128, (_e129.yzx + vec3(33.33f)))));
    let _e138 = a[0u];
    let _e140 = a[1u];
    let _e143 = a[2u];
    return fract(((_e138 + _e140) * _e143));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e129 = (*p_1);
    q = floor(_e129);
    let _e131 = (*p_1);
    f = fract(_e131);
    let _e133 = f;
    let _e134 = f;
    let _e136 = f;
    f = ((_e133 * _e134) * (vec2(3f) - (_e136 * 2f)));
    let _e141 = q;
    param = _e141;
    let _e142 = hash21_u0028_vf2_u003b((&param));
    let _e143 = q;
    param_1 = (_e143 + vec2<f32>(1f, 0f));
    let _e145 = hash21_u0028_vf2_u003b((&param_1));
    let _e147 = f[0u];
    let _e149 = q;
    param_2 = (_e149 + vec2<f32>(0f, 1f));
    let _e151 = hash21_u0028_vf2_u003b((&param_2));
    let _e152 = q;
    param_3 = (_e152 + vec2<f32>(1f, 1f));
    let _e154 = hash21_u0028_vf2_u003b((&param_3));
    let _e156 = f[0u];
    let _e159 = f[1u];
    return mix(mix(_e142, _e145, _e147), mix(_e151, _e154, _e156), _e159);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e131 = (*xz);
    let _e132 = (*motion);
    let _e134 = (*time);
    let _e138 = (*motion)[2u];
    p_2 = ((_e131 - (_e132.xy * _e134)) / vec2(_e138));
    let _e141 = p_2;
    param_4 = _e141;
    let _e142 = noise2_u0028_vf2_u003b((&param_4));
    let _e144 = p_2;
    param_5 = ((_e144 * 2.03f) + vec2(7.1f));
    let _e148 = noise2_u0028_vf2_u003b((&param_5));
    let _e151 = p_2;
    param_6 = ((_e151 * 4.11f) + vec2(2.3f));
    let _e155 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e142) + (0.3f * _e148)) + (0.2f * _e155));
    let _e159 = (*layer)[2u];
    let _e163 = (*layer)[2u];
    let _e166 = n;
    return smoothstep(((1f - _e159) - 0.12f), ((1f - _e163) + 0.12f), _e166);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_259_: bool;
    var phi_267_: bool;

    let _e134 = (*layer_1)[1u];
    let _e135 = (_e134 <= 0f);
    phi_259_ = _e135;
    if !(_e135) {
        let _e138 = (*motion_1)[3u];
        phi_259_ = (_e138 <= 0f);
    }
    let _e141 = phi_259_;
    phi_267_ = _e141;
    if !(_e141) {
        let _e144 = (*l)[1u];
        phi_267_ = (_e144 <= 0.01f);
    }
    let _e147 = phi_267_;
    if _e147 {
        return 1f;
    }
    let _e149 = (*layer_1)[0u];
    let _e151 = (*layer_1)[1u];
    let _e155 = (*p_3)[1u];
    let _e158 = (*l)[1u];
    t = (((_e149 + (0.5f * _e151)) - _e155) / _e158);
    let _e160 = t;
    if (_e160 <= 0f) {
        return 1f;
    }
    let _e162 = (*p_3);
    let _e164 = (*l);
    let _e166 = t;
    param_7 = (_e162.xz + (_e164.xz * _e166));
    let _e169 = (*time_1);
    param_8 = _e169;
    let _e170 = (*layer_1);
    param_9 = _e170;
    let _e171 = (*motion_1);
    param_10 = _e171;
    let _e172 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e174 = (*layer_1)[3u];
    let _e177 = (*layer_1)[1u];
    let _e181 = (*l)[1u];
    depth = ((((_e172 * _e174) * _e177) * 0.6f) / _e181);
    let _e183 = depth;
    let _e187 = (*motion_1)[3u];
    return mix(1f, exp(-(_e183)), _e187);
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
    var phi_553_: bool;
    var phi_560_: bool;
    var phi_644_: bool;
    var phi_651_: bool;

    let _e134 = unnamed.cascadeView[3u];
    count = i32(_e134);
    let _e136 = count;
    if (_e136 == 0i) {
        let _e140 = unnamed_1.fogMatrices[1i];
        let _e141 = (*p_4);
        c_1 = (_e140 * vec4<f32>(_e141.x, _e141.y, _e141.z, 1f));
        let _e147 = c_1;
        let _e150 = c_1[3u];
        q_1 = (_e147.xyz / vec3(_e150));
        let _e153 = q_1;
        uv = ((_e153.xy * 0.5f) + vec2(0.5f));
        let _e159 = uv[1u];
        uv[1u] = (1f - _e159);
        let _e162 = uv;
        let _e164 = any((_e162 < vec2<f32>(0f, 0f)));
        phi_553_ = _e164;
        if !(_e164) {
            let _e166 = uv;
            phi_553_ = any((_e166 > vec2<f32>(1f, 1f)));
        }
        let _e170 = phi_553_;
        phi_560_ = _e170;
        if !(_e170) {
            let _e173 = q_1[2u];
            phi_560_ = (_e173 > 1f);
        }
        let _e176 = phi_560_;
        if _e176 {
            return 1f;
        }
        let _e178 = q_1[2u];
        let _e180 = uv;
        let _e181 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e180, 0f);
        return step((_e178 - 0.0015f), _e181.x);
    }
    let _e184 = (*p_4);
    let _e187 = unnamed_1.fogData[0i];
    let _e191 = unnamed.cascadeView;
    depth_1 = dot((_e184 - _e187.xyz), _e191.xyz);
    i = 0i;
    loop {
        let _e194 = i;
        if (_e194 < 4i) {
            let _e196 = i;
            let _e197 = count;
            if (_e196 >= _e197) {
                break;
            }
            let _e199 = depth_1;
            let _e200 = i;
            let _e203 = unnamed.cascadeSplits[_e200];
            if (_e199 > _e203) {
                continue;
            }
            let _e205 = i;
            let _e208 = unnamed.cascadeMatrices[_e205];
            let _e209 = (*p_4);
            c_2 = (_e208 * vec4<f32>(_e209.x, _e209.y, _e209.z, 1f));
            let _e215 = c_2;
            uv_1 = ((_e215.xy * 0.5f) + vec2(0.5f));
            let _e221 = uv_1[1u];
            uv_1[1u] = (1f - _e221);
            let _e224 = uv_1;
            let _e226 = any((_e224 < vec2<f32>(0f, 0f)));
            phi_644_ = _e226;
            if !(_e226) {
                let _e228 = uv_1;
                phi_644_ = any((_e228 > vec2<f32>(1f, 1f)));
            }
            let _e232 = phi_644_;
            phi_651_ = _e232;
            if !(_e232) {
                let _e235 = c_2[2u];
                phi_651_ = (_e235 > 1f);
            }
            let _e238 = phi_651_;
            if _e238 {
                return 1f;
            }
            let _e240 = c_2[2u];
            let _e241 = i;
            let _e244 = unnamed.cascadeTexels[_e241];
            let _e246 = i;
            let _e249 = unnamed.cascadeDepths[_e246];
            z = (_e240 - ((1.5f * _e244) / _e249));
            let _e252 = z;
            let _e253 = i;
            let _e256 = uv_1[0u];
            let _e258 = count;
            let _e262 = uv_1[1u];
            let _e264 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e253) + _e256) / f32(_e258)), _e262), 0f);
            return step(_e252, _e264.x);
        } else {
            break;
        }
        continuing {
            let _e267 = i;
            i = (_e267 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e125 = (*g);
    let _e126 = (*g);
    let _e129 = (*g);
    let _e131 = (*c_3);
    d = ((1f + (_e125 * _e126)) - ((2f * _e129) * _e131));
    let _e134 = (*g);
    let _e135 = (*g);
    let _e138 = d;
    let _e140 = d;
    return ((1f - (_e134 * _e135)) / ((12.566371f * _e138) * sqrt(_e140)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e123 = (*index);
    let _e125 = (*index);
    let _e129 = textureLoad(localLightDataTexture, vec2<i32>((_e123 & 255i), (_e125 >> u32(8i))), 0i);
    return _e129;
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

    let _e164 = unnamed.localLights[0i][0u];
    if (_e164 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e168 = unnamed.localLights[1i];
    grid = _e168;
    let _e171 = unnamed.localLights[2i];
    slices = _e171;
    let _e172 = (*range);
    let _e174 = slices[0u];
    if (_e172 <= _e174) {
        local = 0i;
    } else {
        let _e176 = (*range);
        let _e178 = slices[0u];
        let _e182 = slices[1u];
        local = i32(floor((log((_e176 / _e178)) * _e182)));
    }
    let _e186 = local;
    slice = _e186;
    let _e187 = slice;
    let _e189 = grid[2u];
    if (_e187 >= i32(_e189)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e192 = slice;
    let _e194 = grid[1u];
    let _e198 = (*tile)[1u];
    let _e201 = grid[0u];
    let _e205 = (*tile)[0u];
    cluster = ((((_e192 * i32(_e194)) + _e198) * i32(_e201)) + _e205);
    let _e208 = grid[3u];
    let _e210 = cluster;
    param_11 = (i32(_e208) + (_e210 / 2i));
    let _e213 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e213;
    let _e214 = cluster;
    if ((_e214 & 1i) == 0i) {
        let _e217 = ranges;
        local_1 = _e217.xy;
    } else {
        let _e219 = ranges;
        local_1 = _e219.zw;
    }
    let _e221 = local_1;
    entry = _e221;
    let _e223 = entry[0u];
    first = i32(_e223);
    let _e226 = entry[1u];
    count_1 = i32(_e226);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e228 = k;
        let _e229 = count_1;
        if (_e228 < _e229) {
            let _e231 = first;
            let _e232 = k;
            item = (_e231 + _e232);
            let _e235 = slices[2u];
            let _e237 = item;
            param_12 = (i32(_e235) + (_e237 / 4i));
            let _e240 = lightTexel_u0028_i1_u003b((&param_12));
            let _e241 = item;
            let _e242 = (_e241 & 3i);
            i_1 = i32(select(select(select(_e240[0i], _e240[1i], (1i == _e242)), _e240[2i], (2i == _e242)), _e240[3i], (3i == _e242)));
            let _e258 = i_1;
            param_13 = (4i * _e258);
            let _e260 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e260;
            let _e261 = i_1;
            param_14 = ((4i * _e261) + 1i);
            let _e264 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e264;
            let _e265 = source;
            let _e267 = (*p_5);
            delta = (_e265.xyz - _e267);
            let _e269 = delta;
            let _e270 = delta;
            d2_ = dot(_e269, _e270);
            let _e273 = source[3u];
            let _e275 = source[3u];
            r2_ = (_e273 * _e275);
            let _e277 = d2_;
            let _e279 = d2_;
            let _e280 = r2_;
            if ((_e277 <= 0.00000000000000000001f) || (_e279 >= _e280)) {
                continue;
            }
            let _e283 = delta;
            let _e284 = d2_;
            toward = (_e283 * inverseSqrt(_e284));
            let _e287 = d2_;
            let _e288 = r2_;
            ratio = (_e287 / _e288);
            let _e290 = ratio;
            let _e291 = ratio;
            cutoff = max(0f, (1f - (_e290 * _e291)));
            let _e295 = cutoff;
            let _e296 = cutoff;
            let _e298 = d2_;
            attenuation = ((_e295 * _e296) / max(_e298, 0.01f));
            let _e301 = i_1;
            param_15 = ((4i * _e301) + 3i);
            let _e304 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e304;
            let _e306 = intensity[3u];
            if (_e306 > 0.5f) {
                let _e308 = i_1;
                param_16 = ((4i * _e308) + 2i);
                let _e311 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e311;
                let _e312 = cone;
                let _e314 = toward;
                angle = dot(_e312.xyz, -(_e314));
                let _e317 = angle;
                let _e319 = cone[3u];
                if (_e317 <= _e319) {
                    continue;
                }
                let _e322 = settings[0u];
                let _e324 = cone[3u];
                if (_e322 > _e324) {
                    let _e327 = cone[3u];
                    let _e329 = settings[0u];
                    let _e330 = angle;
                    let _e332 = attenuation;
                    attenuation = (_e332 * smoothstep(_e327, _e329, _e330));
                }
            }
            let _e334 = intensity;
            let _e337 = settings[2u];
            let _e339 = attenuation;
            let _e341 = (*ray);
            let _e342 = toward;
            let _e344 = (*g_1);
            param_17 = _e344;
            param_18 = dot(_e341, _e342);
            let _e345 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e347 = sum;
            sum = (_e347 + (((_e334.xyz * _e337) * _e339) * _e345));
            continue;
        } else {
            break;
        }
        continuing {
            let _e349 = k;
            k = (_e349 + 1i);
        }
    }
    let _e351 = sum;
    return _e351;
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

    let _e145 = unnamed_1.fogData[5i];
    let _e151 = unnamed.weatherData[1i][2u];
    let _e154 = unnamed.weatherData[3i];
    sky = ((_e145.xyz * 3.1415927f) + (_e154.xyz * _e151));
    let _e161 = unnamed_1.fogData[4i][1u];
    if (_e161 > 0f) {
        let _e166 = unnamed_1.fogData[4i][1u];
        let _e168 = (*p_6);
        param_19 = _e168;
        let _e169 = (*t_1);
        param_20 = _e169;
        let _e170 = (*tile_1);
        param_21 = _e170;
        let _e171 = (*ray_1);
        param_22 = _e171;
        param_23 = 0f;
        let _e172 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e174 = sky;
        sky = (_e174 + (_e172 * (_e166 * 4f)));
    }
    let _e177 = (*l_1)[1u];
    lit = (0.5f * max(_e177, 0f));
    let _e180 = lit;
    if (_e180 > 0f) {
        let _e182 = (*p_6);
        param_24 = _e182;
        let _e183 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e184 = lit;
        lit = (_e184 * _e183);
    }
    let _e186 = (*clouds);
    let _e187 = lit;
    if (_e186 && (_e187 > 0f)) {
        let _e190 = (*p_6);
        param_25 = _e190;
        let _e191 = (*l_1);
        param_26 = _e191;
        let _e192 = (*time_2);
        param_27 = _e192;
        let _e195 = unnamed_1.fogData[6i];
        param_28 = _e195;
        let _e198 = unnamed_1.fogData[7i];
        param_29 = _e198;
        let _e199 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e200 = lit;
        lit = (_e200 * _e199);
    }
    let _e204 = unnamed.weatherData[20i];
    let _e206 = sky;
    let _e207 = (*sun);
    let _e208 = lit;
    let _e212 = unnamed_1.fogData[32i];
    return (_e204.xyz * (_e206 + (_e212.xyz * (_e207 * _e208))));
}

fn shelterCover_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_2: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q_2: vec2<f32>;
    var inside: f32;
    var edge: f32;

    let _e136 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e136);
    let _e140 = unnamed.weatherData[2i];
    let _e145 = unnamed.weatherData[3i][3u];
    slant = (_e140.xy / vec2(max(_e145, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e149 = i_2;
        if (_e149 < 8i) {
            let _e151 = i_2;
            let _e152 = count_2;
            if (_e151 >= _e152) {
                break;
            }
            let _e154 = i_2;
            let _e159 = unnamed.weatherData[(4i + (2i * _e154))];
            lo = _e159.xyz;
            let _e161 = i_2;
            let _e166 = unnamed.weatherData[(5i + (2i * _e161))];
            hi = _e166.xyz;
            let _e169 = lo[1u];
            let _e171 = (*p_7)[1u];
            h = (_e169 - _e171);
            let _e173 = h;
            if (_e173 < 0f) {
                continue;
            }
            let _e175 = (*p_7);
            let _e177 = slant;
            let _e178 = h;
            q_2 = (_e175.xz - (_e177 * _e178));
            let _e182 = q_2[0u];
            let _e184 = lo[0u];
            let _e187 = hi[0u];
            let _e189 = q_2[0u];
            let _e193 = q_2[1u];
            let _e195 = lo[2u];
            let _e198 = hi[2u];
            let _e200 = q_2[1u];
            inside = min(min((_e182 - _e184), (_e187 - _e189)), min((_e193 - _e195), (_e198 - _e200)));
            let _e204 = h;
            edge = (0.08f + (0.03f * _e204));
            let _e207 = cover;
            let _e208 = edge;
            let _e210 = edge;
            let _e211 = inside;
            cover = max(_e207, smoothstep(-(_e208), _e210, _e211));
            continue;
        } else {
            break;
        }
        continuing {
            let _e214 = i_2;
            i_2 = (_e214 + 1i);
        }
    }
    let _e216 = cover;
    return _e216;
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_2: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_3: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_1: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered: f32;
    var layer_2: i32;
    var radius: f32;
    var t_2: f32;
    var p_8: vec3<f32>;
    var u: f32;
    var seed: f32;
    var seen: f32;
    var around: f32;
    var width: f32;
    var x: f32;
    var column: f32;
    var y: f32;
    var param_30: vec2<f32>;
    var cell: vec2<f32>;
    var param_31: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_32: vec2<f32>;
    var along: f32;
    var param_33: vec2<f32>;
    var a_1: f32;
    var param_34: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: f32;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: f32;
    var param_41: vec2<i32>;
    var param_42: bool;
    var param_43: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_1: vec2<f32>;
    var param_44: vec2<f32>;
    var center: vec2<f32>;
    var param_45: vec2<f32>;
    var param_46: vec2<f32>;
    var param_47: vec2<f32>;
    var r: f32;
    var a_2: f32;
    var param_48: vec3<f32>;
    var param_49: vec3<f32>;
    var param_50: f32;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var param_54: vec2<i32>;
    var param_55: bool;
    var param_56: f32;
    var phi_1288_: bool;
    var phi_1434_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e196 = unnamed.weatherData[21i][0u];
    rain = _e196;
    let _e200 = unnamed.weatherData[21i][1u];
    snow = _e200;
    let _e201 = (*ray_2);
    let _e203 = (*ray_2);
    flat2_ = dot(_e201.xz, _e203.xz);
    let _e206 = rain;
    let _e207 = snow;
    let _e210 = flat2_;
    if (((_e206 + _e207) <= 0f) || (_e210 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e213 = flat2_;
    flatLength = sqrt(_e213);
    let _e216 = (*ray_2)[2u];
    let _e218 = (*ray_2)[0u];
    angle_1 = atan2(_e216, _e218);
    let _e221 = (*ray_2)[2u];
    let _e224 = (*ray_2)[0u];
    let _e226 = flatLength;
    tangent = (vec2<f32>(-(_e221), _e224) / vec2(_e226));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered = 0f;
    layer_2 = 0i;
    loop {
        let _e229 = layer_2;
        if (_e229 < 6i) {
            let _e231 = layer_2;
            radius = (1.5f * exp2(f32(_e231)));
            let _e235 = radius;
            let _e236 = flatLength;
            t_2 = (_e235 / _e236);
            let _e238 = t_2;
            let _e239 = (*dist);
            if (_e238 >= _e239) {
                break;
            }
            let _e241 = (*eye);
            let _e242 = (*ray_2);
            let _e243 = t_2;
            p_8 = (_e241 + (_e242 * _e243));
            let _e246 = angle_1;
            let _e247 = radius;
            u = (_e246 * _e247);
            let _e249 = layer_2;
            seed = (f32(_e249) * 13.7f);
            let _e252 = covered;
            let _e254 = (*clearing);
            let _e256 = t_2;
            let _e257 = (*limit);
            seen = ((1f - _e252) * pow(max(_e254, 0.000001f), min((_e256 / _e257), 1f)));
            let _e262 = rain;
            if (_e262 > 0f) {
                let _e264 = radius;
                let _e266 = radius;
                around = floor(((6.2831855f * _e264) / (0.09f + (0.02f * _e266))));
                let _e271 = radius;
                let _e273 = around;
                width = ((6.2831855f * _e271) / _e273);
                let _e275 = u;
                let _e277 = p_8[1u];
                let _e280 = unnamed.weatherData[2i];
                let _e282 = tangent;
                let _e287 = width;
                x = ((_e275 + ((_e277 * dot(_e280.xy, _e282)) / 9f)) / _e287);
                let _e289 = x;
                let _e290 = floor(_e289);
                let _e291 = around;
                column = (_e290 - (floor((_e290 / _e291)) * _e291));
                let _e297 = p_8[1u];
                let _e298 = (*time_3);
                let _e302 = column;
                let _e303 = seed;
                param_30 = vec2<f32>(_e302, (_e303 + 5.3f));
                let _e306 = hash21_u0028_vf2_u003b((&param_30));
                y = (((_e297 + (9f * _e298)) / 1.2f) + _e306);
                let _e308 = column;
                let _e309 = y;
                let _e312 = seed;
                cell = (vec2<f32>(_e308, floor(_e309)) + vec2(_e312));
                let _e315 = cell;
                param_31 = _e315;
                let _e316 = hash21_u0028_vf2_u003b((&param_31));
                let _e317 = rain;
                if (_e316 < _e317) {
                    let _e319 = radius;
                    real = (0.0015f + (0.0005f * _e319));
                    let _e322 = real;
                    let _e323 = (*pixelAngle);
                    let _e324 = t_2;
                    let _e327 = width;
                    drawn = min(max(_e322, (_e323 * _e324)), (0.2f * _e327));
                    let _e330 = x;
                    let _e333 = cell;
                    param_32 = (_e333 + vec2(3.1f));
                    let _e336 = hash21_u0028_vf2_u003b((&param_32));
                    let _e340 = width;
                    let _e342 = drawn;
                    across = ((abs(((fract(_e330) - 0.2f) - (0.6f * _e336))) * _e340) / _e342);
                    let _e344 = y;
                    let _e346 = cell;
                    param_33 = (_e346 + vec2(7.7f));
                    let _e349 = hash21_u0028_vf2_u003b((&param_33));
                    along = (((fract(_e344) - (_e349 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e354 = across;
                    let _e357 = along;
                    let _e359 = along;
                    let _e364 = real;
                    let _e365 = drawn;
                    a_1 = ((max((1f - _e354), 0f) * clamp(((5f * _e357) * (1f - _e359)), 0f, 1f)) * min((_e364 / _e365), 1f));
                    let _e369 = cell;
                    param_34 = (_e369 + vec2(11.9f));
                    let _e372 = hash21_u0028_vf2_u003b((&param_34));
                    let _e375 = radius;
                    let _e377 = (*dist);
                    let _e378 = t_2;
                    let _e382 = a_1;
                    a_1 = (_e382 * ((0.3f * (0.5f + _e372)) * smoothstep(0f, (0.1f * _e375), (_e377 - _e378))));
                    let _e384 = a_1;
                    let _e385 = (_e384 > 0f);
                    phi_1288_ = _e385;
                    if _e385 {
                        let _e386 = p_8;
                        param_35 = _e386;
                        let _e387 = shelterCover_u0028_vf3_u003b((&param_35));
                        phi_1288_ = (_e387 <= 0.5f);
                    }
                    let _e390 = phi_1288_;
                    if _e390 {
                        let _e391 = a_1;
                        let _e392 = seen;
                        let _e394 = p_8;
                        param_36 = _e394;
                        let _e395 = t_2;
                        param_37 = _e395;
                        let _e396 = (*ray_2);
                        param_38 = _e396;
                        let _e397 = (*l_2);
                        param_39 = _e397;
                        let _e398 = (*time_3);
                        param_40 = _e398;
                        let _e399 = (*tile_2);
                        param_41 = _e399;
                        let _e400 = (*clouds_1);
                        param_42 = _e400;
                        param_43 = 0.6f;
                        let _e401 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_36), (&param_37), (&param_38), (&param_39), (&param_40), (&param_41), (&param_42), (&param_43));
                        let _e403 = (*glow);
                        (*glow) = (_e403 + (_e401 * (_e391 * _e392)));
                    }
                }
            }
            let _e405 = snow;
            let _e407 = layer_2;
            if ((_e405 > 0f) && (_e407 < 4i)) {
                fall = 1.4f;
                let _e410 = u;
                let _e412 = p_8[1u];
                let _e415 = unnamed.weatherData[2i];
                let _e417 = tangent;
                let _e420 = fall;
                x_1 = (_e410 + ((_e412 * dot(_e415.xy, _e417)) / _e420));
                let _e424 = p_8[1u];
                let _e425 = fall;
                let _e426 = (*time_3);
                y_1 = (_e424 + (_e425 * _e426));
                let _e429 = x_1;
                let _e430 = y_1;
                let _e435 = seed;
                cell_1 = ((floor((vec2<f32>(_e429, _e430) / vec2(0.35f))) + vec2(_e435)) + vec2(41f));
                let _e440 = cell_1;
                param_44 = _e440;
                let _e441 = hash21_u0028_vf2_u003b((&param_44));
                let _e442 = snow;
                if (_e441 < _e442) {
                    let _e444 = x_1;
                    let _e445 = y_1;
                    let _e452 = cell_1;
                    param_45 = (_e452 + vec2(1.3f));
                    let _e455 = hash21_u0028_vf2_u003b((&param_45));
                    let _e456 = cell_1;
                    param_46 = (_e456 + vec2(9.1f));
                    let _e459 = hash21_u0028_vf2_u003b((&param_46));
                    center = (((floor((vec2<f32>(_e444, _e445) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e455, _e459) * 0.6f)) * 0.35f);
                    let _e464 = (*time_3);
                    let _e466 = cell_1;
                    param_47 = (_e466 + vec2(4.4f));
                    let _e469 = hash21_u0028_vf2_u003b((&param_47));
                    let _e475 = center[0u];
                    center[0u] = (_e475 + (0.06f * sin(((_e464 * 1.7f) + (6.28f * _e469)))));
                    let _e478 = x_1;
                    let _e479 = y_1;
                    let _e481 = center;
                    let _e484 = radius;
                    r = (length((vec2<f32>(_e478, _e479) - _e481)) / (0.012f + (0.004f * _e484)));
                    let _e488 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e488)) * 0.85f);
                    let _e492 = a_2;
                    let _e493 = (_e492 > 0f);
                    phi_1434_ = _e493;
                    if _e493 {
                        let _e494 = p_8;
                        param_48 = _e494;
                        let _e495 = shelterCover_u0028_vf3_u003b((&param_48));
                        phi_1434_ = (_e495 <= 0.5f);
                    }
                    let _e498 = phi_1434_;
                    if _e498 {
                        let _e499 = a_2;
                        let _e500 = covered;
                        let _e504 = p_8;
                        param_49 = _e504;
                        let _e505 = t_2;
                        param_50 = _e505;
                        let _e506 = (*ray_2);
                        param_51 = _e506;
                        let _e507 = (*l_2);
                        param_52 = _e507;
                        let _e508 = (*time_3);
                        param_53 = _e508;
                        let _e509 = (*tile_2);
                        param_54 = _e509;
                        let _e510 = (*clouds_1);
                        param_55 = _e510;
                        param_56 = 1f;
                        let _e511 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e513 = sum_1;
                        sum_1 = (_e513 + (_e511 * ((_e499 * (1f - _e500)) * 0.9f)));
                        let _e515 = a_2;
                        let _e516 = covered;
                        let _e519 = covered;
                        covered = (_e519 + (_e515 * (1f - _e516)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e521 = layer_2;
            layer_2 = (_e521 + 1i);
        }
    }
    let _e523 = sum_1;
    let _e524 = covered;
    return vec4<f32>(_e523.x, _e523.y, _e523.z, _e524);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e123 = (*h_1);
    let _e125 = (*h_1);
    return (smoothstep(0f, 0.25f, _e123) * smoothstep(1f, 0.55f, _e125));
}

fn dither_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    let _e123 = (*p_9);
    return fract((52.982918f * fract(dot(_e123, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_2: vec3<f32>;

    let _e126 = (*v);
    let _e127 = (*v);
    length2_ = dot(_e126, _e127);
    let _e129 = length2_;
    if (_e129 > 0.00000000000000000001f) {
        let _e131 = (*v);
        let _e132 = length2_;
        local_2 = (_e131 * inverseSqrt(_e132));
    } else {
        let _e135 = (*fallback);
        local_2 = _e135;
    }
    let _e136 = local_2;
    return _e136;
}

fn main_1() {
    var size: vec2<i32>;
    var texel: vec2<i32>;
    var ndc: vec2<f32>;
    var d_1: f32;
    var sky_1: bool;
    var hit: vec4<f32>;
    var eye_1: vec3<f32>;
    var l_3: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var sunScale: f32;
    var local_3: f32;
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
    var param_59: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_3: vec2<i32>;
    var volumes: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var param_60: f32;
    var param_61: f32;
    var haze: f32;
    var scattered: vec3<f32>;
    var transmittance: f32;
    var k_1: i32;
    var t_3: f32;
    var p_10: vec3<f32>;
    var fog: f32;
    var param_62: vec3<f32>;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v_1: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_4: vec3<f32>;
    var r2_1: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_63: vec2<f32>;
    var param_64: vec2<f32>;
    var density: f32;
    var sun_1: f32;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var param_68: f32;
    var param_69: vec4<f32>;
    var param_70: vec4<f32>;
    var light: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: f32;
    var param_73: vec2<i32>;
    var param_74: vec3<f32>;
    var param_75: f32;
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
    var param_76: f32;
    var param_77: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_11: vec3<f32>;
    var h_2: f32;
    var cover_1: f32;
    var param_78: vec2<f32>;
    var param_79: f32;
    var param_80: vec4<f32>;
    var param_81: vec4<f32>;
    var density_1: f32;
    var param_82: f32;
    var above: f32;
    var sunlit: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: f32;
    var param_86: f32;
    var param_87: vec3<f32>;
    var param_88: vec2<i32>;
    var param_89: bool;
    var param_90: f32;
    var param_91: f32;
    var param_92: f32;
    var param_93: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_5: vec3<f32>;
    var param_94: vec3<f32>;
    var added: vec3<f32>;
    var param_95: vec3<f32>;
    var veil: f32;
    var phi_1600_: bool;
    var phi_1679_: bool;
    var phi_1814_: bool;
    var phi_1973_: bool;

    let _e235 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e235);
    let _e237 = gl_FragCoord_1;
    let _e240 = size;
    texel = min(vec2<i32>(_e237.xy), (_e240 - vec2(1i)));
    let _e244 = gl_FragCoord_1;
    let _e246 = size;
    ndc = (((_e244.xy / vec2<f32>(_e246)) * 2f) - vec2(1f));
    let _e253 = ndc[1u];
    ndc[1u] = -(_e253);
    let _e256 = texel;
    let _e257 = textureLoad(sceneDepthTexture, _e256, 0i);
    d_1 = _e257.x;
    let _e259 = d_1;
    sky_1 = (_e259 >= 0.9999998f);
    let _e263 = unnamed_1.fogMatrices[0i];
    let _e264 = ndc;
    let _e265 = d_1;
    hit = (_e263 * vec4<f32>(_e264.x, _e264.y, _e265, 1f));
    let _e272 = unnamed_1.fogData[0i];
    eye_1 = _e272.xyz;
    let _e276 = unnamed_1.fogData[1i];
    param_57 = _e276.xyz;
    param_58 = vec3<f32>(0f, 0f, 0f);
    let _e278 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_57), (&param_58));
    l_3 = _e278;
    let _e279 = l_3;
    let _e280 = l_3;
    if (dot(_e279, _e280) > 0f) {
        let _e286 = unnamed_1.fogData[4i][0u];
        local_3 = _e286;
    } else {
        local_3 = 0f;
    }
    let _e287 = local_3;
    sunScale = _e287;
    let _e288 = hit;
    let _e291 = hit[3u];
    let _e294 = eye_1;
    path = ((_e288.xyz / vec3(_e291)) - _e294);
    let _e296 = path;
    dist_1 = length(_e296);
    let _e298 = dist_1;
    let _e300 = !((_e298 > 0.00001f));
    phi_1600_ = _e300;
    if !(_e300) {
        let _e302 = dist_1;
        phi_1600_ = !((_e302 < 1000000000000000000000000000000f));
    }
    let _e306 = phi_1600_;
    if _e306 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e307 = path;
    let _e308 = dist_1;
    ray_3 = (_e307 / vec3(_e308));
    let _e314 = unnamed_1.fogData[0i][3u];
    time_4 = _e314;
    let _e318 = unnamed_1.fogData[3i][2u];
    g_2 = _e318;
    let _e319 = dist_1;
    let _e323 = unnamed_1.fogData[3i][3u];
    limit_1 = min(_e319, _e323);
    let _e328 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e328), 1i);
    let _e331 = gl_FragCoord_1;
    rows = _e331.xy;
    let _e334 = size[1u];
    let _e337 = rows[1u];
    rows[1u] = (f32(_e334) - _e337);
    let _e340 = limit_1;
    let _e341 = steps;
    dt = (_e340 / f32(_e341));
    let _e344 = rows;
    param_59 = _e344;
    let _e345 = dither_u0028_vf2_u003b((&param_59));
    offset = _e345;
    let _e348 = unnamed.localLights[1i];
    grid_1 = _e348;
    let _e349 = ndc;
    let _e353 = grid_1;
    let _e357 = grid_1;
    tile_3 = vec2<i32>(clamp(floor((((_e349 * 0.5f) + vec2(0.5f)) * _e353.xy)), vec2<f32>(0f, 0f), max((_e357.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e367 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e367);
    let _e372 = unnamed_1.fogData[6i][1u];
    let _e373 = (_e372 > 0f);
    phi_1679_ = _e373;
    if _e373 {
        let _e377 = unnamed_1.fogData[7i][3u];
        phi_1679_ = (_e377 > 0f);
    }
    let _e380 = phi_1679_;
    clouds_2 = _e380;
    let _e381 = sunScale;
    let _e383 = ray_3;
    let _e384 = l_3;
    let _e386 = g_2;
    param_60 = _e386;
    param_61 = dot(_e383, _e384);
    let _e387 = phase_u0028_f1_u003b_f1_u003b((&param_60), (&param_61));
    sunPhase = ((3.1415927f * _e381) * _e387);
    let _e392 = unnamed.weatherData[0i][3u];
    let _e397 = unnamed.weatherData[2i][2u];
    haze = ((0.012f * _e392) + (0.03f * _e397));
    scattered = vec3<f32>(0f, 0f, 0f);
    transmittance = 1f;
    k_1 = 0i;
    loop {
        let _e400 = k_1;
        if (_e400 < 256i) {
            let _e402 = k_1;
            let _e403 = steps;
            if (_e402 >= _e403) {
                break;
            }
            let _e405 = k_1;
            let _e407 = offset;
            let _e409 = dt;
            t_3 = ((f32(_e405) + _e407) * _e409);
            let _e411 = eye_1;
            let _e412 = ray_3;
            let _e413 = t_3;
            p_10 = (_e411 + (_e412 * _e413));
            let _e419 = unnamed_1.fogData[2i][3u];
            let _e423 = unnamed_1.fogData[3i][1u];
            let _e426 = p_10[1u];
            let _e430 = unnamed_1.fogData[3i][0u];
            fog = (_e419 * exp((-(_e423) * max((_e426 - _e430), 0f))));
            let _e436 = haze;
            if (_e436 > 0f) {
                let _e438 = haze;
                let _e439 = p_10;
                param_62 = _e439;
                let _e440 = shelterCover_u0028_vf3_u003b((&param_62));
                let _e443 = fog;
                fog = (_e443 + (_e438 * (1f - _e440)));
            }
            let _e445 = fog;
            extinction = _e445;
            let _e448 = unnamed_1.fogData[2i];
            let _e450 = fog;
            albedo = (_e448.xyz * _e450);
            v_1 = 0i;
            loop {
                let _e452 = v_1;
                if (_e452 < 8i) {
                    let _e454 = v_1;
                    let _e455 = volumes;
                    if (_e454 >= _e455) {
                        break;
                    }
                    let _e457 = v_1;
                    let _e462 = unnamed_1.fogData[(8i + (3i * _e457))];
                    sphere = _e462;
                    let _e463 = v_1;
                    let _e468 = unnamed_1.fogData[(9i + (3i * _e463))];
                    material = _e468;
                    let _e469 = p_10;
                    let _e470 = sphere;
                    local_4 = (_e469 - _e470.xyz);
                    let _e473 = local_4;
                    let _e474 = local_4;
                    let _e477 = sphere[3u];
                    let _e479 = sphere[3u];
                    r2_1 = (dot(_e473, _e474) / (_e477 * _e479));
                    let _e482 = r2_1;
                    let _e483 = (_e482 >= 1f);
                    phi_1814_ = _e483;
                    if !(_e483) {
                        let _e486 = material[3u];
                        phi_1814_ = (_e486 <= 0f);
                    }
                    let _e489 = phi_1814_;
                    if _e489 {
                        continue;
                    }
                    let _e490 = local_4;
                    let _e491 = v_1;
                    let _e496 = unnamed_1.fogData[(10i + (3i * _e491))];
                    let _e498 = time_4;
                    let _e502 = sphere[3u];
                    w = ((_e490 - (_e496.xyz * _e498)) * (3f / _e502));
                    let _e505 = w;
                    param_63 = (_e505.xz + vec2(1.7f));
                    let _e509 = noise2_u0028_vf2_u003b((&param_63));
                    let _e510 = w;
                    param_64 = ((_e510.xy * 1.3f) + vec2(4.1f));
                    let _e515 = noise2_u0028_vf2_u003b((&param_64));
                    billow = (0.5f * (_e509 + _e515));
                    let _e519 = material[3u];
                    let _e520 = r2_1;
                    let _e523 = r2_1;
                    let _e526 = billow;
                    density = (((_e519 * (1f - _e520)) * (1f - _e523)) * (0.3f + (1.4f * _e526)));
                    let _e530 = density;
                    let _e531 = extinction;
                    extinction = (_e531 + _e530);
                    let _e533 = material;
                    let _e535 = density;
                    let _e537 = albedo;
                    albedo = (_e537 + (_e533.xyz * _e535));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e539 = v_1;
                    v_1 = (_e539 + 1i);
                }
            }
            let _e541 = extinction;
            if (_e541 <= 0.0000001f) {
                continue;
            }
            let _e543 = p_10;
            param_65 = _e543;
            let _e544 = sunShadow_u0028_vf3_u003b((&param_65));
            sun_1 = _e544;
            let _e545 = clouds_2;
            let _e546 = sun_1;
            if (_e545 && (_e546 > 0f)) {
                let _e549 = p_10;
                param_66 = _e549;
                let _e550 = l_3;
                param_67 = _e550;
                let _e551 = time_4;
                param_68 = _e551;
                let _e554 = unnamed_1.fogData[6i];
                param_69 = _e554;
                let _e557 = unnamed_1.fogData[7i];
                param_70 = _e557;
                let _e558 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                let _e559 = sun_1;
                sun_1 = (_e559 * _e558);
            }
            let _e561 = sunPhase;
            let _e562 = sun_1;
            let _e566 = unnamed_1.fogData[32i];
            let _e571 = unnamed_1.fogData[5i];
            light = ((_e566.xyz * (_e561 * _e562)) + _e571.xyz);
            let _e577 = unnamed_1.fogData[4i][1u];
            if (_e577 > 0f) {
                let _e582 = unnamed_1.fogData[4i][1u];
                let _e583 = p_10;
                param_71 = _e583;
                let _e584 = t_3;
                param_72 = _e584;
                let _e585 = tile_3;
                param_73 = _e585;
                let _e586 = ray_3;
                param_74 = _e586;
                let _e587 = g_2;
                param_75 = _e587;
                let _e588 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_71), (&param_72), (&param_73), (&param_74), (&param_75));
                let _e590 = light;
                light = (_e590 + (_e588 * _e582));
            }
            let _e592 = extinction;
            let _e594 = dt;
            fade = exp((-(_e592) * _e594));
            let _e597 = transmittance;
            let _e598 = albedo;
            let _e600 = light;
            let _e602 = fade;
            let _e605 = extinction;
            let _e608 = scattered;
            scattered = (_e608 + ((((_e598 * _e597) * _e600) * (1f - _e602)) / vec3(_e605)));
            let _e610 = fade;
            let _e611 = transmittance;
            transmittance = (_e611 * _e610);
            continue;
        } else {
            break;
        }
        continuing {
            let _e613 = k_1;
            k_1 = (_e613 + 1i);
        }
    }
    let _e615 = transmittance;
    clearing_1 = _e615;
    let _e616 = sky_1;
    let _e617 = clouds_2;
    let _e618 = (_e616 && _e617);
    phi_1973_ = _e618;
    if _e618 {
        let _e620 = ray_3[1u];
        phi_1973_ = (_e620 > 0.01f);
    }
    let _e623 = phi_1973_;
    if _e623 {
        let _e627 = unnamed_1.fogData[6i][0u];
        let _e629 = eye_1[1u];
        let _e632 = ray_3[1u];
        lo_1 = ((_e627 - _e629) / _e632);
        let _e637 = unnamed_1.fogData[6i][0u];
        let _e641 = unnamed_1.fogData[6i][1u];
        let _e644 = eye_1[1u];
        let _e647 = ray_3[1u];
        hi_1 = (((_e637 + _e641) - _e644) / _e647);
        let _e649 = lo_1;
        let _e650 = hi_1;
        start = max(min(_e649, _e650), 0f);
        let _e653 = lo_1;
        let _e654 = hi_1;
        let _e656 = start;
        let _e660 = unnamed_1.fogData[6i][1u];
        let _e663 = ray_3[1u];
        end = min(max(_e653, _e654), (_e656 + ((4f * _e660) / max(_e663, 0.2f))));
        let _e669 = ray_3[1u];
        horizon = smoothstep(0.01f, 0.12f, _e669);
        let _e671 = end;
        let _e672 = start;
        let _e674 = horizon;
        if ((_e671 > _e672) && (_e674 > 0f)) {
            let _e677 = steps;
            cloudSteps = max((_e677 / 2i), 4i);
            let _e680 = end;
            let _e681 = start;
            let _e683 = cloudSteps;
            ct = ((_e680 - _e681) / f32(_e683));
            let _e686 = sunScale;
            let _e688 = ray_3;
            let _e689 = l_3;
            param_76 = 0.5f;
            param_77 = dot(_e688, _e689);
            let _e691 = phase_u0028_f1_u003b_f1_u003b((&param_76), (&param_77));
            cloudPhase = ((3.1415927f * _e686) * (0.12f + _e691));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e694 = k_2;
                if (_e694 < 128i) {
                    let _e696 = k_2;
                    let _e697 = cloudSteps;
                    if (_e696 >= _e697) {
                        break;
                    }
                    let _e699 = eye_1;
                    let _e700 = ray_3;
                    let _e701 = start;
                    let _e702 = k_2;
                    let _e704 = offset;
                    let _e706 = ct;
                    p_11 = (_e699 + (_e700 * (_e701 + ((f32(_e702) + _e704) * _e706))));
                    let _e712 = p_11[1u];
                    let _e716 = unnamed_1.fogData[6i][0u];
                    let _e721 = unnamed_1.fogData[6i][1u];
                    h_2 = ((_e712 - _e716) / _e721);
                    let _e723 = p_11;
                    param_78 = _e723.xz;
                    let _e725 = time_4;
                    param_79 = _e725;
                    let _e728 = unnamed_1.fogData[6i];
                    param_80 = _e728;
                    let _e731 = unnamed_1.fogData[7i];
                    param_81 = _e731;
                    let _e732 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_78), (&param_79), (&param_80), (&param_81));
                    cover_1 = _e732;
                    let _e733 = horizon;
                    let _e734 = cover_1;
                    let _e736 = h_2;
                    param_82 = _e736;
                    let _e737 = cloudProfile_u0028_f1_u003b((&param_82));
                    let _e742 = unnamed_1.fogData[6i][3u];
                    density_1 = (((_e733 * _e734) * _e737) * _e742);
                    let _e744 = density_1;
                    if (_e744 <= 0.0000001f) {
                        continue;
                    }
                    let _e746 = cover_1;
                    let _e750 = unnamed_1.fogData[6i][3u];
                    let _e755 = unnamed_1.fogData[6i][1u];
                    let _e757 = h_2;
                    let _e763 = l_3[1u];
                    above = (((((_e746 * _e750) * _e755) * max((1f - _e757), 0f)) * 0.6f) / max(_e763, 0.05f));
                    let _e766 = above;
                    let _e769 = above;
                    let _e775 = l_3[1u];
                    sunlit = (max(exp(-(_e766)), (0.3f * exp((-0.25f * _e769)))) * step(0f, _e775));
                    let _e778 = cloudPhase;
                    let _e779 = sunlit;
                    let _e783 = unnamed_1.fogData[32i];
                    let _e788 = unnamed_1.fogData[5i];
                    light_1 = ((_e783.xyz * (_e778 * _e779)) + (_e788.xyz * 3f));
                    let _e792 = density_1;
                    let _e794 = ct;
                    s = exp((-(_e792) * _e794));
                    let _e797 = cloudTransmittance;
                    let _e798 = light_1;
                    let _e800 = s;
                    let _e803 = cloudLight;
                    cloudLight = (_e803 + ((_e798 * _e797) * (1f - _e800)));
                    let _e805 = s;
                    let _e806 = cloudTransmittance;
                    cloudTransmittance = (_e806 * _e805);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e808 = k_2;
                    k_2 = (_e808 + 1i);
                }
            }
            let _e810 = transmittance;
            let _e811 = cloudLight;
            let _e813 = scattered;
            scattered = (_e813 + (_e811 * _e810));
            let _e815 = cloudTransmittance;
            let _e816 = transmittance;
            transmittance = (_e816 * _e815);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e821 = unnamed.weatherData[21i][0u];
    let _e825 = unnamed.weatherData[21i][1u];
    if ((_e821 + _e825) > 0f) {
        let _e831 = unnamed_1.fogMatrices[0i][0];
        let _e836 = size[0u];
        let _e839 = hit[3u];
        let _e841 = dist_1;
        pixelAngle_1 = ((2f * length(_e831.xyz)) / (f32(_e836) * max((abs(_e839) * _e841), 0.00000000000000000001f)));
        let _e846 = eye_1;
        param_83 = _e846;
        let _e847 = ray_3;
        param_84 = _e847;
        let _e848 = dist_1;
        param_85 = _e848;
        let _e849 = time_4;
        param_86 = _e849;
        let _e850 = l_3;
        param_87 = _e850;
        let _e851 = tile_3;
        param_88 = _e851;
        let _e852 = clouds_2;
        param_89 = _e852;
        let _e853 = clearing_1;
        param_90 = _e853;
        let _e854 = limit_1;
        param_91 = _e854;
        let _e855 = pixelAngle_1;
        param_92 = _e855;
        let _e856 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_83), (&param_84), (&param_85), (&param_86), (&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93));
        let _e857 = param_93;
        glow_1 = _e857;
        flakes = _e856;
        let _e858 = scattered;
        let _e860 = flakes[3u];
        let _e863 = flakes;
        scattered = ((_e858 * (1f - _e860)) + _e863.xyz);
        let _e867 = flakes[3u];
        let _e869 = transmittance;
        transmittance = (_e869 * (1f - _e867));
        let _e874 = unnamed_1.fogData[1i][3u];
        let _e875 = glow_1;
        glow_1 = (_e875 * _e874);
    }
    let _e877 = scattered;
    let _e881 = unnamed_1.fogData[1i][3u];
    radiance = (_e877 * _e881);
    let _e886 = unnamed_1.fogData[4i][3u];
    if (_e886 > 0.5f) {
        let _e888 = radiance;
        let _e889 = glow_1;
        let _e893 = clamp((_e888 + _e889), vec3(0f), vec3(65504f));
        let _e894 = transmittance;
        pixel = vec4<f32>(_e893.x, _e893.y, _e893.z, _e894);
        return;
    }
    let _e899 = transmittance;
    coverage = (1f - _e899);
    let _e901 = coverage;
    if (_e901 > 0.00001f) {
        let _e903 = radiance;
        let _e904 = coverage;
        param_94 = (_e903 / vec3(_e904));
        let _e907 = linearToSrgb_u0028_vf3_u003b((&param_94));
        let _e908 = coverage;
        local_5 = (_e907 * _e908);
    } else {
        local_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e910 = local_5;
    display = _e910;
    let _e911 = display;
    let _e912 = offset;
    let _e915 = coverage;
    display = max((_e911 + vec3((((_e912 - 0.5f) / 255f) * _e915))), vec3(0f));
    let _e921 = glow_1;
    param_95 = _e921;
    let _e922 = linearToSrgb_u0028_vf3_u003b((&param_95));
    added = (_e922 * 0.5f);
    let _e925 = added[0u];
    let _e927 = added[1u];
    let _e929 = added[2u];
    veil = min(_e925, min(_e927, _e929));
    let _e932 = display;
    let _e933 = veil;
    let _e936 = added;
    let _e937 = ((_e932 * (1f - _e933)) + _e936);
    let _e938 = transmittance;
    let _e939 = veil;
    pixel = vec4<f32>(_e937.x, _e937.y, _e937.z, (_e938 * (1f - _e939)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
