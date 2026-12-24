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
    smokeMap: array<vec4<f32>, 4>,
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
@group(2) @binding(8)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(9)
var localShadowMapSampler: sampler;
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
    let _e171 = (*c);
    (*c) = clamp(_e171, vec3(0f), vec3(1f));
    let _e175 = (*c);
    let _e180 = (*c);
    let _e182 = (*c);
    return select(((pow(_e175, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e180 * 12.92f), (_e182 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e172 = (*p);
    a = fract((_e172.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e176 = a;
    let _e177 = a;
    let _e182 = a;
    a = (_e182 + vec3(dot(_e176, (_e177.yzx + vec3(33.33f)))));
    let _e186 = a[0u];
    let _e188 = a[1u];
    let _e191 = a[2u];
    return fract(((_e186 + _e188) * _e191));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e177 = (*p_1);
    q = floor(_e177);
    let _e179 = (*p_1);
    f = fract(_e179);
    let _e181 = f;
    let _e182 = f;
    let _e184 = f;
    f = ((_e181 * _e182) * (vec2(3f) - (_e184 * 2f)));
    let _e189 = q;
    param = _e189;
    let _e190 = hash21_u0028_vf2_u003b((&param));
    let _e191 = q;
    param_1 = (_e191 + vec2<f32>(1f, 0f));
    let _e193 = hash21_u0028_vf2_u003b((&param_1));
    let _e195 = f[0u];
    let _e197 = q;
    param_2 = (_e197 + vec2<f32>(0f, 1f));
    let _e199 = hash21_u0028_vf2_u003b((&param_2));
    let _e200 = q;
    param_3 = (_e200 + vec2<f32>(1f, 1f));
    let _e202 = hash21_u0028_vf2_u003b((&param_3));
    let _e204 = f[0u];
    let _e207 = f[1u];
    return mix(mix(_e190, _e193, _e195), mix(_e199, _e202, _e204), _e207);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e179 = (*xz);
    let _e180 = (*motion);
    let _e182 = (*time);
    let _e186 = (*motion)[2u];
    p_2 = ((_e179 - (_e180.xy * _e182)) / vec2(_e186));
    let _e189 = p_2;
    param_4 = _e189;
    let _e190 = noise2_u0028_vf2_u003b((&param_4));
    let _e192 = p_2;
    param_5 = ((_e192 * 2.03f) + vec2(7.1f));
    let _e196 = noise2_u0028_vf2_u003b((&param_5));
    let _e199 = p_2;
    param_6 = ((_e199 * 4.11f) + vec2(2.3f));
    let _e203 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e190) + (0.3f * _e196)) + (0.2f * _e203));
    let _e207 = (*layer)[2u];
    let _e211 = (*layer)[2u];
    let _e214 = n;
    return smoothstep(((1f - _e207) - 0.12f), ((1f - _e211) + 0.12f), _e214);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_410_: bool;
    var phi_418_: bool;

    let _e182 = (*layer_1)[1u];
    let _e183 = (_e182 <= 0f);
    phi_410_ = _e183;
    if !(_e183) {
        let _e186 = (*motion_1)[3u];
        phi_410_ = (_e186 <= 0f);
    }
    let _e189 = phi_410_;
    phi_418_ = _e189;
    if !(_e189) {
        let _e192 = (*l)[1u];
        phi_418_ = (_e192 <= 0.01f);
    }
    let _e195 = phi_418_;
    if _e195 {
        return 1f;
    }
    let _e197 = (*layer_1)[0u];
    let _e199 = (*layer_1)[1u];
    let _e203 = (*p_3)[1u];
    let _e206 = (*l)[1u];
    t = (((_e197 + (0.5f * _e199)) - _e203) / _e206);
    let _e208 = t;
    if (_e208 <= 0f) {
        return 1f;
    }
    let _e210 = (*p_3);
    let _e212 = (*l);
    let _e214 = t;
    param_7 = (_e210.xz + (_e212.xz * _e214));
    let _e217 = (*time_1);
    param_8 = _e217;
    let _e218 = (*layer_1);
    param_9 = _e218;
    let _e219 = (*motion_1);
    param_10 = _e219;
    let _e220 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e222 = (*layer_1)[3u];
    let _e225 = (*layer_1)[1u];
    let _e229 = (*l)[1u];
    depth = ((((_e220 * _e222) * _e225) * 0.6f) / _e229);
    let _e231 = depth;
    let _e235 = (*motion_1)[3u];
    return mix(1f, exp(-(_e231)), _e235);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local: f32;
    var local_1: f32;
    var smokeAfter: f32;
    var local_2: f32;

    let _e179 = (*at);
    (*at) = clamp(_e179, 0f, 8f);
    let _e181 = (*at);
    k = min(i32(_e181), 7i);
    let _e184 = k;
    if (_e184 == 0i) {
        local = 0f;
    } else {
        let _e186 = k;
        if (_e186 <= 4i) {
            let _e188 = k;
            let _e191 = (*smokeNear)[(_e188 - 1i)];
            local_1 = _e191;
        } else {
            let _e192 = k;
            let _e195 = (*smokeFar)[(_e192 - 5i)];
            local_1 = _e195;
        }
        let _e196 = local_1;
        local = _e196;
    }
    let _e197 = local;
    before = _e197;
    let _e198 = k;
    if (_e198 < 4i) {
        let _e200 = k;
        let _e202 = (*smokeNear)[_e200];
        local_2 = _e202;
    } else {
        let _e203 = k;
        let _e206 = (*smokeFar)[(_e203 - 4i)];
        local_2 = _e206;
    }
    let _e207 = local_2;
    smokeAfter = _e207;
    let _e208 = before;
    let _e209 = smokeAfter;
    let _e210 = (*at);
    let _e211 = k;
    return exp(-(mix(_e208, _e209, (_e210 - f32(_e211)))));
}

fn smokeSun_u0028_vf3_u003b(p_4: ptr<function, vec3<f32>>) -> f32 {
    var at_1: f32;
    var uv: vec2<f32>;
    var a_1: vec2<i32>;
    var side: vec2<i32>;
    var corner: vec2<i32>;
    var f_1: vec2<f32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n_1: i32;
    var smokeStep: vec2<i32>;
    var texel: vec2<i32>;
    var share: f32;
    var local_3: f32;
    var local_4: f32;
    var param_11: vec4<f32>;
    var param_12: vec4<f32>;
    var param_13: f32;
    var phi_1421_: bool;
    var phi_1432_: bool;

    let _e191 = unnamed.smokeMap[3i][2u];
    if (_e191 < 0.5f) {
        return 1f;
    }
    let _e195 = unnamed.smokeMap[2i];
    let _e196 = (*p_4);
    at_1 = dot(_e195, vec4<f32>(_e196.x, _e196.y, _e196.z, 1f));
    let _e204 = unnamed.smokeMap[0i];
    let _e205 = (*p_4);
    let _e213 = unnamed.smokeMap[1i];
    let _e214 = (*p_4);
    uv = vec2<f32>(dot(_e204, vec4<f32>(_e205.x, _e205.y, _e205.z, 1f)), dot(_e213, vec4<f32>(_e214.x, _e214.y, _e214.z, 1f)));
    let _e221 = at_1;
    let _e222 = (_e221 <= 0f);
    phi_1421_ = _e222;
    if !(_e222) {
        let _e224 = uv;
        phi_1421_ = any((_e224 < vec2<f32>(0f, 0f)));
    }
    let _e228 = phi_1421_;
    phi_1432_ = _e228;
    if !(_e228) {
        let _e230 = uv;
        let _e234 = unnamed.smokeMap[3i][1u];
        phi_1432_ = any((_e230 >= vec2((_e234 - 1f))));
    }
    let _e240 = phi_1432_;
    if _e240 {
        return 1f;
    }
    let _e241 = uv;
    a_1 = vec2<i32>(_e241);
    side = vec2<i32>(2i, 1i);
    let _e246 = unnamed.smokeMap[3i][0u];
    let _e249 = a_1;
    let _e250 = side;
    corner = (vec2<i32>(i32(_e246), 0i) + (_e249 * _e250));
    let _e253 = uv;
    let _e254 = a_1;
    f_1 = (_e253 - vec2<f32>(_e254));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e257 = n_1;
        if (_e257 < 4i) {
            let _e259 = n_1;
            let _e261 = n_1;
            smokeStep = vec2<i32>((_e259 & 1i), (_e261 >> u32(1i)));
            let _e265 = corner;
            let _e266 = smokeStep;
            let _e267 = side;
            texel = (_e265 + (_e266 * _e267));
            let _e271 = smokeStep[0u];
            if (_e271 == 1i) {
                let _e274 = f_1[0u];
                local_3 = _e274;
            } else {
                let _e276 = f_1[0u];
                local_3 = (1f - _e276);
            }
            let _e278 = local_3;
            let _e280 = smokeStep[1u];
            if (_e280 == 1i) {
                let _e283 = f_1[1u];
                local_4 = _e283;
            } else {
                let _e285 = f_1[1u];
                local_4 = (1f - _e285);
            }
            let _e287 = local_4;
            share = (_e278 * _e287);
            let _e289 = share;
            let _e290 = texel;
            let _e291 = textureLoad(localLightDataTexture, _e290, 0i);
            let _e293 = smokeNear_1;
            smokeNear_1 = (_e293 + (_e291 * _e289));
            let _e295 = share;
            let _e296 = texel;
            let _e298 = textureLoad(localLightDataTexture, (_e296 + vec2<i32>(1i, 0i)), 0i);
            let _e300 = smokeFar_1;
            smokeFar_1 = (_e300 + (_e298 * _e295));
            continue;
        } else {
            break;
        }
        continuing {
            let _e302 = n_1;
            n_1 = (_e302 + 1i);
        }
    }
    let _e304 = smokeNear_1;
    param_11 = _e304;
    let _e305 = smokeFar_1;
    param_12 = _e305;
    let _e306 = at_1;
    param_13 = _e306;
    let _e307 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_11), (&param_12), (&param_13));
    return _e307;
}

fn sunShadow_u0028_vf3_u003b(p_5: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var c_1: vec4<f32>;
    var q_1: vec3<f32>;
    var uv_1: vec2<f32>;
    var depth_1: f32;
    var i: i32;
    var c_2: vec4<f32>;
    var uv_2: vec2<f32>;
    var z: f32;
    var phi_1141_: bool;
    var phi_1148_: bool;
    var phi_1227_: bool;
    var phi_1234_: bool;

    let _e182 = unnamed.cascadeView[3u];
    count = i32(_e182);
    let _e184 = count;
    if (_e184 == 0i) {
        let _e188 = unnamed_1.fogMatrices[1i];
        let _e189 = (*p_5);
        c_1 = (_e188 * vec4<f32>(_e189.x, _e189.y, _e189.z, 1f));
        let _e195 = c_1;
        let _e198 = c_1[3u];
        q_1 = (_e195.xyz / vec3(_e198));
        let _e201 = q_1;
        uv_1 = ((_e201.xy * 0.5f) + vec2(0.5f));
        let _e207 = uv_1[1u];
        uv_1[1u] = (1f - _e207);
        let _e210 = uv_1;
        let _e212 = any((_e210 < vec2<f32>(0f, 0f)));
        phi_1141_ = _e212;
        if !(_e212) {
            let _e214 = uv_1;
            phi_1141_ = any((_e214 > vec2<f32>(1f, 1f)));
        }
        let _e218 = phi_1141_;
        phi_1148_ = _e218;
        if !(_e218) {
            let _e221 = q_1[2u];
            phi_1148_ = (_e221 > 1f);
        }
        let _e224 = phi_1148_;
        if _e224 {
            return 1f;
        }
        let _e226 = q_1[2u];
        let _e228 = uv_1;
        let _e229 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e228, 0f);
        return step((_e226 - 0.0015f), _e229.x);
    }
    let _e232 = (*p_5);
    let _e235 = unnamed_1.fogData[0i];
    let _e239 = unnamed.cascadeView;
    depth_1 = dot((_e232 - _e235.xyz), _e239.xyz);
    i = 0i;
    loop {
        let _e242 = i;
        if (_e242 < 4i) {
            let _e244 = i;
            let _e245 = count;
            if (_e244 >= _e245) {
                break;
            }
            let _e247 = depth_1;
            let _e248 = i;
            let _e251 = unnamed.cascadeSplits[_e248];
            if (_e247 > _e251) {
                continue;
            }
            let _e253 = i;
            let _e256 = unnamed.cascadeMatrices[_e253];
            let _e257 = (*p_5);
            c_2 = (_e256 * vec4<f32>(_e257.x, _e257.y, _e257.z, 1f));
            let _e263 = c_2;
            uv_2 = ((_e263.xy * 0.5f) + vec2(0.5f));
            let _e269 = uv_2[1u];
            uv_2[1u] = (1f - _e269);
            let _e272 = uv_2;
            let _e274 = any((_e272 < vec2<f32>(0f, 0f)));
            phi_1227_ = _e274;
            if !(_e274) {
                let _e276 = uv_2;
                phi_1227_ = any((_e276 > vec2<f32>(1f, 1f)));
            }
            let _e280 = phi_1227_;
            phi_1234_ = _e280;
            if !(_e280) {
                let _e283 = c_2[2u];
                phi_1234_ = (_e283 > 1f);
            }
            let _e286 = phi_1234_;
            if _e286 {
                return 1f;
            }
            let _e288 = c_2[2u];
            let _e289 = i;
            let _e292 = unnamed.cascadeTexels[_e289];
            let _e294 = i;
            let _e297 = unnamed.cascadeDepths[_e294];
            z = (_e288 - ((1.5f * _e292) / _e297));
            let _e300 = z;
            let _e301 = i;
            let _e304 = uv_2[0u];
            let _e306 = count;
            let _e310 = uv_2[1u];
            let _e312 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e301) + _e304) / f32(_e306)), _e310), 0f);
            return step(_e300, _e312.x);
        } else {
            break;
        }
        continuing {
            let _e315 = i;
            i = (_e315 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_1788_: bool;

    let _e172 = (*ray);
    a_2 = abs(_e172);
    let _e175 = a_2[0u];
    let _e177 = a_2[1u];
    let _e178 = (_e175 >= _e177);
    phi_1788_ = _e178;
    if _e178 {
        let _e180 = a_2[0u];
        let _e182 = a_2[2u];
        phi_1788_ = (_e180 >= _e182);
    }
    let _e185 = phi_1788_;
    if _e185 {
        let _e187 = (*ray)[0u];
        return select(1i, 0i, (_e187 >= 0f));
    }
    let _e191 = a_2[1u];
    let _e193 = a_2[2u];
    if (_e191 >= _e193) {
        let _e196 = (*ray)[1u];
        return select(3i, 2i, (_e196 >= 0f));
    }
    let _e200 = (*ray)[2u];
    return select(5i, 4i, (_e200 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e171 = (*index);
    let _e173 = (*index);
    let _e177 = textureLoad(localLightDataTexture, vec2<i32>((_e171 & 255i), (_e173 >> u32(8i))), 0i);
    return _e177;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_1: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_2: f32;
    var param_14: i32;
    var param_15: i32;
    var o: vec3<f32>;
    var q_2: vec2<f32>;
    var local_5: vec2<f32>;
    var uv_3: vec2<f32>;
    var first: vec2<f32>;
    var f_2: vec2<f32>;
    var origin: vec2<i32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_2: i32;
    var smokeStep_1: vec2<i32>;
    var texel_1: vec2<i32>;
    var share_1: f32;
    var local_6: f32;
    var local_7: f32;
    var param_16: vec4<f32>;
    var param_17: vec4<f32>;
    var param_18: f32;
    var phi_1705_: bool;
    var phi_1724_: bool;

    let _e198 = unnamed.localLights[1i][3u];
    let _e200 = (*i_1);
    let _e204 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e198) + (3i * (_e200 - i32(_e204))));
    let _e209 = (*ray_1);
    let _e211 = smokeMore;
    param_14 = (_e211 + 1i);
    let _e213 = lightTexel_u0028_i1_u003b((&param_14));
    let _e216 = smokeMore;
    param_15 = (_e216 + 2i);
    let _e218 = lightTexel_u0028_i1_u003b((&param_15));
    at_2 = ((length(_e209) - _e213.w) * _e218.w);
    let _e221 = at_2;
    if (_e221 <= 0f) {
        return 1f;
    }
    let _e223 = (*ray_1);
    let _e225 = (*ray_1)[0u];
    let _e228 = (*ray_1)[1u];
    let _e232 = (*ray_1)[2u];
    o = (_e223 / vec3(max(((abs(_e225) + abs(_e228)) + abs(_e232)), 0.000000001f)));
    let _e239 = o[2u];
    if (_e239 >= 0f) {
        let _e241 = o;
        local_5 = _e241.xy;
    } else {
        let _e243 = o;
        let _e249 = o[0u];
        let _e253 = o[1u];
        local_5 = ((vec2(1f) - abs(_e243.yx)) * vec2<f32>(select(-1f, 1f, (_e249 >= 0f)), select(-1f, 1f, (_e253 >= 0f))));
    }
    let _e258 = local_5;
    q_2 = _e258;
    let _e259 = q_2;
    uv_3 = ((((_e259 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e266 = uv_3;
    first = floor(_e266);
    let _e268 = uv_3;
    let _e269 = first;
    f_2 = (_e268 - _e269);
    let _e274 = unnamed.smokeMap[3i][0u];
    let _e276 = (*smokeSlot);
    let _e289 = unnamed.smokeMap[3i][1u];
    let _e291 = (*smokeSlot);
    origin = vec2<i32>((i32(_e274) + (128i * (_e276 - (i32(floor((f32(_e276) / f32(2i)))) * 2i)))), (i32(_e289) + (64i * (_e291 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_2 = 0i;
    loop {
        let _e296 = n_2;
        if (_e296 < 4i) {
            let _e298 = n_2;
            let _e300 = n_2;
            smokeStep_1 = vec2<i32>((_e298 & 1i), (_e300 >> u32(1i)));
            let _e304 = first;
            let _e306 = smokeStep_1;
            texel_1 = (vec2<i32>(_e304) + _e306);
            let _e309 = smokeStep_1[0u];
            if (_e309 == 1i) {
                let _e312 = f_2[0u];
                local_6 = _e312;
            } else {
                let _e314 = f_2[0u];
                local_6 = (1f - _e314);
            }
            let _e316 = local_6;
            let _e318 = smokeStep_1[1u];
            if (_e318 == 1i) {
                let _e321 = f_2[1u];
                local_7 = _e321;
            } else {
                let _e323 = f_2[1u];
                local_7 = (1f - _e323);
            }
            let _e325 = local_7;
            share_1 = (_e316 * _e325);
            let _e328 = texel_1[0u];
            let _e329 = (_e328 < 0i);
            phi_1705_ = _e329;
            if !(_e329) {
                let _e332 = texel_1[0u];
                phi_1705_ = (_e332 > 63i);
            }
            let _e335 = phi_1705_;
            if _e335 {
                let _e337 = texel_1[0u];
                let _e340 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e337, 0i, 63i), (63i - _e340));
            }
            let _e344 = texel_1[1u];
            let _e345 = (_e344 < 0i);
            phi_1724_ = _e345;
            if !(_e345) {
                let _e348 = texel_1[1u];
                phi_1724_ = (_e348 > 63i);
            }
            let _e351 = phi_1724_;
            if _e351 {
                let _e353 = texel_1[0u];
                let _e356 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e353), clamp(_e356, 0i, 63i));
            }
            let _e359 = origin;
            let _e360 = texel_1;
            texel_1 = (_e359 + (clamp(_e360, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e364 = share_1;
            let _e365 = texel_1;
            let _e366 = textureLoad(localLightDataTexture, _e365, 0i);
            let _e368 = smokeNear_2;
            smokeNear_2 = (_e368 + (_e366 * _e364));
            let _e370 = share_1;
            let _e371 = texel_1;
            let _e373 = textureLoad(localLightDataTexture, (_e371 + vec2<i32>(1i, 0i)), 0i);
            let _e375 = smokeFar_2;
            smokeFar_2 = (_e375 + (_e373 * _e370));
            continue;
        } else {
            break;
        }
        continuing {
            let _e377 = n_2;
            n_2 = (_e377 + 1i);
        }
    }
    let _e379 = smokeNear_2;
    param_16 = _e379;
    let _e380 = smokeFar_2;
    param_17 = _e380;
    let _e381 = at_2;
    param_18 = _e381;
    let _e382 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_16), (&param_17), (&param_18));
    return _e382;
}

fn lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(i_2: ptr<function, i32>, setting: ptr<function, f32>, kind: ptr<function, f32>, position: ptr<function, vec3<f32>>, p_6: ptr<function, vec3<f32>>) -> f32 {
    var more: vec4<f32>;
    var local_8: vec4<f32>;
    var param_19: i32;
    var seen: f32;
    var local_9: f32;
    var param_20: i32;
    var param_21: i32;
    var param_22: vec3<f32>;
    var size: vec2<i32>;
    var edge: i32;
    var slot: i32;
    var rows: i32;
    var face: i32;
    var local_10: i32;
    var param_23: vec3<f32>;
    var cell: vec2<i32>;
    var at_3: i32;
    var clip: vec4<f32>;
    var param_24: i32;
    var param_25: i32;
    var param_26: i32;
    var param_27: i32;
    var q_3: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_2: vec2<i32>;
    var lit: f32;
    var phi_1892_: bool;
    var phi_1992_: bool;
    var phi_2003_: bool;

    let _e201 = (*kind);
    if (abs((_e201 - 0.5f)) > 1f) {
        let _e208 = unnamed.localLights[1i][3u];
        let _e210 = (*i_2);
        let _e214 = unnamed.localLights[0i][0u];
        param_19 = (i32(_e208) + (3i * (_e210 - i32(_e214))));
        let _e219 = lightTexel_u0028_i1_u003b((&param_19));
        local_8 = _e219;
    } else {
        local_8 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e220 = local_8;
    more = _e220;
    let _e222 = more[3u];
    if (_e222 > 0.5f) {
        let _e225 = more[3u];
        let _e228 = (*p_6);
        let _e229 = (*position);
        let _e231 = (*i_2);
        param_20 = _e231;
        param_21 = (i32(_e225) - 1i);
        param_22 = (_e228 - _e229);
        let _e232 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_20), (&param_21), (&param_22));
        local_9 = _e232;
    } else {
        local_9 = 1f;
    }
    let _e233 = local_9;
    seen = _e233;
    let _e234 = (*setting);
    if (_e234 <= 0.5f) {
        let _e236 = seen;
        return _e236;
    }
    let _e237 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e237);
    let _e240 = size[0u];
    edge = (_e240 / 6i);
    let _e242 = (*setting);
    slot = (i32(_e242) - 1i);
    let _e246 = size[1u];
    let _e247 = edge;
    rows = (_e246 / _e247);
    let _e249 = (*kind);
    let _e250 = (_e249 > 0.5f);
    phi_1892_ = _e250;
    if _e250 {
        let _e252 = more[2u];
        phi_1892_ = (_e252 <= 0f);
    }
    let _e255 = phi_1892_;
    if _e255 {
        local_10 = 0i;
    } else {
        let _e256 = (*p_6);
        let _e257 = (*position);
        param_23 = (_e256 - _e257);
        let _e259 = pointFace_u0028_vf3_u003b((&param_23));
        local_10 = _e259;
    }
    let _e260 = local_10;
    face = _e260;
    let _e261 = slot;
    let _e262 = rows;
    let _e264 = face;
    let _e266 = slot;
    let _e267 = rows;
    cell = vec2<i32>(((_e261 / _e262) + _e264), (_e266 - (i32(floor((f32(_e266) / f32(_e267)))) * _e267)));
    let _e279 = unnamed.localLights[0i][0u];
    let _e283 = cell[1u];
    let _e286 = cell[0u];
    at_3 = ((4i * i32(_e279)) + (4i * ((6i * _e283) + _e286)));
    let _e290 = at_3;
    param_24 = _e290;
    let _e291 = lightTexel_u0028_i1_u003b((&param_24));
    let _e292 = at_3;
    param_25 = (_e292 + 1i);
    let _e294 = lightTexel_u0028_i1_u003b((&param_25));
    let _e295 = at_3;
    param_26 = (_e295 + 2i);
    let _e297 = lightTexel_u0028_i1_u003b((&param_26));
    let _e298 = at_3;
    param_27 = (_e298 + 3i);
    let _e300 = lightTexel_u0028_i1_u003b((&param_27));
    let _e322 = (*p_6);
    clip = (mat4x4<f32>(vec4<f32>(_e291.x, _e291.y, _e291.z, _e291.w), vec4<f32>(_e294.x, _e294.y, _e294.z, _e294.w), vec4<f32>(_e297.x, _e297.y, _e297.z, _e297.w), vec4<f32>(_e300.x, _e300.y, _e300.z, _e300.w)) * vec4<f32>(_e322.x, _e322.y, _e322.z, 1f));
    let _e329 = clip[3u];
    if (_e329 <= 0f) {
        let _e331 = seen;
        return _e331;
    }
    let _e332 = clip;
    let _e335 = clip[3u];
    q_3 = (_e332.xyz / vec3(_e335));
    let _e339 = q_3[2u];
    let _e340 = (_e339 < 0f);
    phi_1992_ = _e340;
    if !(_e340) {
        let _e343 = q_3[2u];
        phi_1992_ = (_e343 > 1f);
    }
    let _e346 = phi_1992_;
    phi_2003_ = _e346;
    if !(_e346) {
        let _e348 = q_3;
        phi_2003_ = any((abs(_e348.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e354 = phi_2003_;
    if _e354 {
        let _e355 = seen;
        return _e355;
    }
    let _e356 = q_3;
    uv_4 = ((_e356.xy * 0.5f) + vec2(0.5f));
    let _e362 = uv_4[1u];
    uv_4[1u] = (1f - _e362);
    let _e365 = uv_4;
    let _e366 = edge;
    let _e370 = edge;
    texel_2 = clamp(vec2<i32>((_e365 * f32(_e366))), vec2<i32>(0i, 0i), vec2((_e370 - 1i)));
    let _e375 = q_3[2u];
    let _e376 = edge;
    let _e377 = cell;
    let _e380 = texel_2;
    let _e382 = textureLoad(localShadowMapTexture, ((vec2(_e376) * _e377) + _e380), 0i);
    lit = step(_e375, _e382.x);
    let _e385 = seen;
    let _e386 = lit;
    let _e387 = (*setting);
    return (_e385 * mix(_e386, 1f, fract(_e387)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e173 = (*g);
    let _e174 = (*g);
    let _e177 = (*g);
    let _e179 = (*c_3);
    d = ((1f + (_e173 * _e174)) - ((2f * _e177) * _e179));
    let _e182 = (*g);
    let _e183 = (*g);
    let _e186 = d;
    let _e188 = d;
    return ((1f - (_e182 * _e183)) / ((12.566371f * _e186) * sqrt(_e188)));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_11: f32;

    let _e176 = (*kind_1);
    if (abs((_e176 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e183 = unnamed.localLights[1i][3u];
    let _e185 = (*i_3);
    let _e189 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e183) + (3i * (_e185 - i32(_e189))));
    let _e194 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e194.y;
    let _e196 = power;
    if (_e196 == 0f) {
        local_11 = 1f;
    } else {
        let _e198 = (*d2_);
        let _e200 = power;
        local_11 = pow(max(_e198, 0.0001f), _e200);
    }
    let _e202 = local_11;
    return _e202;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_7: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_2: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_12: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_29: i32;
    var entry: vec2<f32>;
    var local_13: vec2<f32>;
    var first_1: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k_1: i32;
    var item: i32;
    var i_4: i32;
    var param_30: i32;
    var source: vec4<f32>;
    var param_31: i32;
    var intensity: vec4<f32>;
    var param_32: i32;
    var delta: vec3<f32>;
    var d2_1: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_33: i32;
    var param_34: f32;
    var param_35: f32;
    var settings: vec4<f32>;
    var param_36: i32;
    var cone: vec4<f32>;
    var param_37: i32;
    var angle: f32;
    var param_38: f32;
    var param_39: f32;
    var param_40: i32;
    var param_41: f32;
    var param_42: f32;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var phi_2296_: bool;

    let _e220 = unnamed.localLights[0i][0u];
    if (_e220 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e224 = unnamed.localLights[1i];
    grid = _e224;
    let _e227 = unnamed.localLights[2i];
    slices = _e227;
    let _e228 = (*range);
    let _e230 = slices[0u];
    if (_e228 <= _e230) {
        local_12 = 0i;
    } else {
        let _e232 = (*range);
        let _e234 = slices[0u];
        let _e238 = slices[1u];
        local_12 = i32(floor((log((_e232 / _e234)) * _e238)));
    }
    let _e242 = local_12;
    slice = _e242;
    let _e243 = slice;
    let _e245 = grid[2u];
    if (_e243 >= i32(_e245)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e248 = slice;
    let _e250 = grid[1u];
    let _e254 = (*tile)[1u];
    let _e257 = grid[0u];
    let _e261 = (*tile)[0u];
    cluster = ((((_e248 * i32(_e250)) + _e254) * i32(_e257)) + _e261);
    let _e264 = grid[3u];
    let _e266 = cluster;
    param_29 = (i32(_e264) + (_e266 / 2i));
    let _e269 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e269;
    let _e270 = cluster;
    if ((_e270 & 1i) == 0i) {
        let _e273 = ranges;
        local_13 = _e273.xy;
    } else {
        let _e275 = ranges;
        local_13 = _e275.zw;
    }
    let _e277 = local_13;
    entry = _e277;
    let _e279 = entry[0u];
    first_1 = i32(_e279);
    let _e282 = entry[1u];
    count_1 = i32(_e282);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e284 = k_1;
        let _e285 = count_1;
        if (_e284 < _e285) {
            let _e287 = first_1;
            let _e288 = k_1;
            item = (_e287 + _e288);
            let _e291 = slices[2u];
            let _e293 = item;
            param_30 = (i32(_e291) + (_e293 / 4i));
            let _e296 = lightTexel_u0028_i1_u003b((&param_30));
            let _e297 = item;
            let _e298 = (_e297 & 3i);
            i_4 = i32(select(select(select(_e296[0i], _e296[1i], (1i == _e298)), _e296[2i], (2i == _e298)), _e296[3i], (3i == _e298)));
            let _e314 = i_4;
            param_31 = (4i * _e314);
            let _e316 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e316;
            let _e317 = i_4;
            param_32 = ((4i * _e317) + 1i);
            let _e320 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e320;
            let _e321 = source;
            let _e323 = (*p_7);
            delta = (_e321.xyz - _e323);
            let _e325 = delta;
            let _e326 = delta;
            d2_1 = dot(_e325, _e326);
            let _e329 = source[3u];
            let _e331 = source[3u];
            r2_ = (_e329 * _e331);
            let _e333 = d2_1;
            let _e335 = d2_1;
            let _e336 = r2_;
            if ((_e333 <= 0.00000000000000000001f) || (_e335 >= _e336)) {
                continue;
            }
            let _e339 = delta;
            let _e340 = d2_1;
            toward = (_e339 * inverseSqrt(_e340));
            let _e343 = d2_1;
            let _e344 = r2_;
            ratio = (_e343 / _e344);
            let _e346 = ratio;
            let _e347 = ratio;
            cutoff = max(0f, (1f - (_e346 * _e347)));
            let _e351 = cutoff;
            let _e352 = cutoff;
            let _e354 = d2_1;
            let _e357 = i_4;
            param_33 = _e357;
            let _e359 = intensity[3u];
            param_34 = _e359;
            let _e360 = d2_1;
            param_35 = _e360;
            let _e361 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e351 * _e352) / max(_e354, 0.01f)) * _e361);
            let _e363 = i_4;
            param_36 = ((4i * _e363) + 3i);
            let _e366 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e366;
            let _e368 = intensity[3u];
            if (_e368 > 0.5f) {
                let _e370 = i_4;
                param_37 = ((4i * _e370) + 2i);
                let _e373 = lightTexel_u0028_i1_u003b((&param_37));
                cone = _e373;
                let _e374 = cone;
                let _e376 = toward;
                angle = dot(_e374.xyz, -(_e376));
                let _e379 = angle;
                let _e381 = cone[3u];
                if (_e379 <= _e381) {
                    continue;
                }
                let _e384 = settings[0u];
                let _e386 = cone[3u];
                if (_e384 > _e386) {
                    let _e389 = cone[3u];
                    let _e391 = settings[0u];
                    let _e392 = angle;
                    let _e394 = attenuation;
                    attenuation = (_e394 * smoothstep(_e389, _e391, _e392));
                }
            }
            let _e397 = settings[2u];
            let _e398 = (*ray_2);
            let _e399 = toward;
            let _e401 = (*g_1);
            param_38 = _e401;
            param_39 = dot(_e398, _e399);
            let _e402 = phase_u0028_f1_u003b_f1_u003b((&param_38), (&param_39));
            let _e404 = attenuation;
            attenuation = (_e404 * (_e397 * _e402));
            let _e406 = attenuation;
            let _e407 = (_e406 > 0f);
            phi_2296_ = _e407;
            if _e407 {
                let _e409 = settings[1u];
                phi_2296_ = (_e409 > 0.5f);
            }
            let _e412 = phi_2296_;
            if _e412 {
                let _e413 = i_4;
                param_40 = _e413;
                let _e415 = settings[1u];
                param_41 = _e415;
                let _e417 = intensity[3u];
                param_42 = _e417;
                let _e418 = source;
                param_43 = _e418.xyz;
                let _e420 = (*p_7);
                param_44 = _e420;
                let _e421 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_40), (&param_41), (&param_42), (&param_43), (&param_44));
                let _e422 = attenuation;
                attenuation = (_e422 * _e421);
            }
            let _e424 = intensity;
            let _e426 = attenuation;
            let _e428 = sum;
            sum = (_e428 + (_e424.xyz * _e426));
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = k_1;
            k_1 = (_e430 + 1i);
        }
    }
    let _e432 = sum;
    return _e432;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_8: ptr<function, vec3<f32>>, t_1: ptr<function, f32>, ray_3: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: f32;
    var param_47: vec2<i32>;
    var param_48: vec3<f32>;
    var param_49: f32;
    var lit_1: f32;
    var param_50: vec3<f32>;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: f32;
    var param_55: vec4<f32>;
    var param_56: vec4<f32>;

    let _e194 = unnamed_1.fogData[5i];
    let _e200 = unnamed.weatherData[1i][2u];
    let _e203 = unnamed.weatherData[3i];
    sky = ((_e194.xyz * 3.1415927f) + (_e203.xyz * _e200));
    let _e210 = unnamed_1.fogData[4i][1u];
    if (_e210 > 0f) {
        let _e215 = unnamed_1.fogData[4i][1u];
        let _e217 = (*p_8);
        param_45 = _e217;
        let _e218 = (*t_1);
        param_46 = _e218;
        let _e219 = (*tile_1);
        param_47 = _e219;
        let _e220 = (*ray_3);
        param_48 = _e220;
        param_49 = 0f;
        let _e221 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_45), (&param_46), (&param_47), (&param_48), (&param_49));
        let _e223 = sky;
        sky = (_e223 + (_e221 * (_e215 * 4f)));
    }
    let _e226 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e226, 0f));
    let _e229 = lit_1;
    if (_e229 > 0f) {
        let _e231 = (*p_8);
        param_50 = _e231;
        let _e232 = sunShadow_u0028_vf3_u003b((&param_50));
        let _e233 = (*p_8);
        param_51 = _e233;
        let _e234 = smokeSun_u0028_vf3_u003b((&param_51));
        let _e236 = lit_1;
        lit_1 = (_e236 * (_e232 * _e234));
    }
    let _e238 = (*clouds);
    let _e239 = lit_1;
    if (_e238 && (_e239 > 0f)) {
        let _e242 = (*p_8);
        param_52 = _e242;
        let _e243 = (*l_1);
        param_53 = _e243;
        let _e244 = (*time_2);
        param_54 = _e244;
        let _e247 = unnamed_1.fogData[6i];
        param_55 = _e247;
        let _e250 = unnamed_1.fogData[7i];
        param_56 = _e250;
        let _e251 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
        let _e252 = lit_1;
        lit_1 = (_e252 * _e251);
    }
    let _e256 = unnamed.weatherData[20i];
    let _e258 = sky;
    let _e259 = (*sun);
    let _e260 = lit_1;
    let _e264 = unnamed_1.fogData[48i];
    return (_e256.xyz * (_e258 + (_e264.xyz * (_e259 * _e260))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side_1: i32;

    let _e176 = unnamed.rainMap[2i][1u];
    side_1 = i32(_e176);
    let _e178 = side_1;
    let _e180 = (*at_4);
    (*at_4) = (_e180 & vec2((_e178 - 1i)));
    let _e183 = (*layer_2);
    let _e184 = side_1;
    let _e190 = (*at_4)[0u];
    let _e195 = (*at_4)[1u];
    let _e197 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e183 * (_e184 >> u32(2i)))) + (_e190 >> u32(2i))), _e195), 0i);
    let _e199 = (*at_4)[0u];
    let _e200 = (_e199 & 3i);
    return select(select(select(_e197[0i], _e197[1i], (1i == _e200)), _e197[2i], (2i == _e200)), _e197[3i], (3i == _e200));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, n_3: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_14: f32;
    var window: vec4<f32>;
    var at_5: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside: vec2<f32>;
    var texel_3: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_57: vec2<i32>;
    var param_58: i32;
    var param_59: vec2<i32>;
    var param_60: i32;
    var param_61: vec2<i32>;
    var param_62: i32;
    var param_63: vec2<i32>;
    var param_64: i32;
    var covered: vec4<f32>;
    var phi_720_: bool;

    let _e191 = (*layer_3);
    if (_e191 == 0i) {
        let _e196 = unnamed.rainMap[2i][2u];
        local_14 = _e196;
    } else {
        let _e200 = unnamed.rainMap[2i][3u];
        local_14 = _e200;
    }
    let _e201 = local_14;
    if (_e201 < 0.5f) {
        return 0f;
    }
    let _e203 = (*layer_3);
    let _e206 = unnamed.rainMap[_e203];
    window = _e206;
    let _e207 = (*p_9);
    let _e209 = window;
    let _e212 = (*p_9)[1u];
    let _e218 = unnamed.rainMap[2i][0u];
    let _e221 = (*n_3);
    at_5 = ((((_e207.xz + (_e209.zw * _e212)) / vec2(_e218)) + (_e221.xz * 1.5f)) - vec2(0.5f));
    let _e228 = (*p_9)[1u];
    let _e232 = unnamed.rainMap[2i][0u];
    let _e235 = (*n_3)[1u];
    height = (_e228 + ((1.5f * _e232) * _e235));
    let _e238 = at_5;
    first_2 = floor(_e238);
    let _e240 = first_2;
    let _e241 = window;
    inside = (_e240 - _e241.xy);
    let _e244 = inside;
    let _e246 = any((_e244 < vec2<f32>(0f, 0f)));
    phi_720_ = _e246;
    if !(_e246) {
        let _e248 = inside;
        let _e252 = unnamed.rainMap[2i][1u];
        phi_720_ = any((_e248 >= vec2((_e252 - 1f))));
    }
    let _e258 = phi_720_;
    if _e258 {
        return 0f;
    }
    let _e259 = first_2;
    texel_3 = vec2<i32>(_e259);
    let _e261 = at_5;
    let _e262 = first_2;
    f_3 = (_e261 - _e262);
    let _e264 = texel_3;
    param_57 = _e264;
    let _e265 = (*layer_3);
    param_58 = _e265;
    let _e266 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_57), (&param_58));
    let _e267 = texel_3;
    param_59 = (_e267 + vec2<i32>(1i, 0i));
    let _e269 = (*layer_3);
    param_60 = _e269;
    let _e270 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_59), (&param_60));
    let _e271 = texel_3;
    param_61 = (_e271 + vec2<i32>(0i, 1i));
    let _e273 = (*layer_3);
    param_62 = _e273;
    let _e274 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_61), (&param_62));
    let _e275 = texel_3;
    param_63 = (_e275 + vec2<i32>(1i, 1i));
    let _e277 = (*layer_3);
    param_64 = _e277;
    let _e278 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_63), (&param_64));
    above = vec4<f32>(_e266, _e270, _e274, _e278);
    let _e280 = above;
    let _e281 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e280 > vec4(_e281)));
    let _e286 = covered[0u];
    let _e288 = covered[1u];
    let _e290 = f_3[0u];
    let _e293 = covered[2u];
    let _e295 = covered[3u];
    let _e297 = f_3[0u];
    let _e300 = f_3[1u];
    return mix(mix(_e286, _e288, _e290), mix(_e293, _e295, _e297), _e300);
}

fn shelterCover_u0028_vf3_u003b(p_10: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_5: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q_4: vec2<f32>;
    var inside_1: f32;
    var edge_1: f32;

    let _e184 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e184);
    let _e188 = unnamed.weatherData[2i];
    let _e193 = unnamed.weatherData[3i][3u];
    slant = (_e188.xy / vec2(max(_e193, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e197 = i_5;
        if (_e197 < 8i) {
            let _e199 = i_5;
            let _e200 = count_2;
            if (_e199 >= _e200) {
                break;
            }
            let _e202 = i_5;
            let _e207 = unnamed.weatherData[(4i + (2i * _e202))];
            lo = _e207.xyz;
            let _e209 = i_5;
            let _e214 = unnamed.weatherData[(5i + (2i * _e209))];
            hi = _e214.xyz;
            let _e217 = lo[1u];
            let _e219 = (*p_10)[1u];
            h = (_e217 - _e219);
            let _e221 = h;
            if (_e221 < 0f) {
                continue;
            }
            let _e223 = (*p_10);
            let _e225 = slant;
            let _e226 = h;
            q_4 = (_e223.xz - (_e225 * _e226));
            let _e230 = q_4[0u];
            let _e232 = lo[0u];
            let _e235 = hi[0u];
            let _e237 = q_4[0u];
            let _e241 = q_4[1u];
            let _e243 = lo[2u];
            let _e246 = hi[2u];
            let _e248 = q_4[1u];
            inside_1 = min(min((_e230 - _e232), (_e235 - _e237)), min((_e241 - _e243), (_e246 - _e248)));
            let _e252 = h;
            edge_1 = (0.08f + (0.03f * _e252));
            let _e255 = cover;
            let _e256 = edge_1;
            let _e258 = edge_1;
            let _e259 = inside_1;
            cover = max(_e255, smoothstep(-(_e256), _e258, _e259));
            continue;
        } else {
            break;
        }
        continuing {
            let _e262 = i_5;
            i_5 = (_e262 + 1i);
        }
    }
    let _e264 = cover;
    return _e264;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_11: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var param_68: i32;

    let _e176 = (*p_11);
    param_65 = _e176;
    let _e177 = shelterCover_u0028_vf3_u003b((&param_65));
    let _e178 = (*p_11);
    param_66 = _e178;
    param_67 = vec3<f32>(0f, 1f, 0f);
    let _e179 = (*layer_4);
    param_68 = _e179;
    let _e180 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_66), (&param_67), (&param_68));
    return max(_e177, _e180);
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_3: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow: ptr<function, vec3<f32>>) -> vec4<f32> {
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
    var p_12: vec3<f32>;
    var u: f32;
    var seed: f32;
    var seen_1: f32;
    var around: f32;
    var width: f32;
    var x: f32;
    var column: f32;
    var y: f32;
    var param_69: vec2<f32>;
    var cell_1: vec2<f32>;
    var param_70: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_71: vec2<f32>;
    var along: f32;
    var param_72: vec2<f32>;
    var a_3: f32;
    var param_73: vec2<f32>;
    var param_74: vec3<f32>;
    var param_75: i32;
    var param_76: vec3<f32>;
    var param_77: f32;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: f32;
    var param_81: vec2<i32>;
    var param_82: bool;
    var param_83: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_2: vec2<f32>;
    var param_84: vec2<f32>;
    var center: vec2<f32>;
    var param_85: vec2<f32>;
    var param_86: vec2<f32>;
    var param_87: vec2<f32>;
    var r: f32;
    var a_4: f32;
    var param_88: vec3<f32>;
    var param_89: i32;
    var param_90: vec3<f32>;
    var param_91: f32;
    var param_92: vec3<f32>;
    var param_93: vec3<f32>;
    var param_94: f32;
    var param_95: vec2<i32>;
    var param_96: bool;
    var param_97: f32;
    var phi_2988_: bool;
    var phi_3132_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e246 = unnamed.weatherData[21i][0u];
    rain = _e246;
    let _e250 = unnamed.weatherData[21i][1u];
    snow = _e250;
    let _e251 = (*ray_4);
    let _e253 = (*ray_4);
    flat2_ = dot(_e251.xz, _e253.xz);
    let _e256 = rain;
    let _e257 = snow;
    let _e260 = flat2_;
    if (((_e256 + _e257) <= 0f) || (_e260 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e263 = flat2_;
    flatLength = sqrt(_e263);
    let _e266 = (*ray_4)[2u];
    let _e268 = (*ray_4)[0u];
    angle_1 = atan2(_e266, _e268);
    let _e271 = (*ray_4)[2u];
    let _e274 = (*ray_4)[0u];
    let _e276 = flatLength;
    tangent = (vec2<f32>(-(_e271), _e274) / vec2(_e276));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e279 = layer_5;
        if (_e279 < 6i) {
            let _e281 = layer_5;
            radius = (1.5f * exp2(f32(_e281)));
            let _e285 = radius;
            let _e286 = flatLength;
            t_2 = (_e285 / _e286);
            let _e288 = t_2;
            let _e289 = (*dist);
            if (_e288 >= _e289) {
                break;
            }
            let _e291 = (*eye);
            let _e292 = (*ray_4);
            let _e293 = t_2;
            p_12 = (_e291 + (_e292 * _e293));
            let _e296 = angle_1;
            let _e297 = radius;
            u = (_e296 * _e297);
            let _e299 = layer_5;
            seed = (f32(_e299) * 13.7f);
            let _e302 = covered_1;
            let _e304 = (*clearing);
            let _e306 = t_2;
            let _e307 = (*limit);
            seen_1 = ((1f - _e302) * pow(max(_e304, 0.000001f), min((_e306 / _e307), 1f)));
            let _e312 = rain;
            if (_e312 > 0f) {
                let _e314 = radius;
                let _e316 = radius;
                around = floor(((6.2831855f * _e314) / (0.09f + (0.02f * _e316))));
                let _e321 = radius;
                let _e323 = around;
                width = ((6.2831855f * _e321) / _e323);
                let _e325 = u;
                let _e327 = p_12[1u];
                let _e330 = unnamed.weatherData[2i];
                let _e332 = tangent;
                let _e337 = width;
                x = ((_e325 + ((_e327 * dot(_e330.xy, _e332)) / 9f)) / _e337);
                let _e339 = x;
                let _e340 = floor(_e339);
                let _e341 = around;
                column = (_e340 - (floor((_e340 / _e341)) * _e341));
                let _e347 = p_12[1u];
                let _e348 = (*time_3);
                let _e352 = column;
                let _e353 = seed;
                param_69 = vec2<f32>(_e352, (_e353 + 5.3f));
                let _e356 = hash21_u0028_vf2_u003b((&param_69));
                y = (((_e347 + (9f * _e348)) / 1.2f) + _e356);
                let _e358 = column;
                let _e359 = y;
                let _e362 = seed;
                cell_1 = (vec2<f32>(_e358, floor(_e359)) + vec2(_e362));
                let _e365 = cell_1;
                param_70 = _e365;
                let _e366 = hash21_u0028_vf2_u003b((&param_70));
                let _e367 = rain;
                if (_e366 < _e367) {
                    let _e369 = radius;
                    real = (0.0015f + (0.0005f * _e369));
                    let _e372 = real;
                    let _e373 = (*pixelAngle);
                    let _e374 = t_2;
                    let _e377 = width;
                    drawn = min(max(_e372, (_e373 * _e374)), (0.2f * _e377));
                    let _e380 = x;
                    let _e383 = cell_1;
                    param_71 = (_e383 + vec2(3.1f));
                    let _e386 = hash21_u0028_vf2_u003b((&param_71));
                    let _e390 = width;
                    let _e392 = drawn;
                    across = ((abs(((fract(_e380) - 0.2f) - (0.6f * _e386))) * _e390) / _e392);
                    let _e394 = y;
                    let _e396 = cell_1;
                    param_72 = (_e396 + vec2(7.7f));
                    let _e399 = hash21_u0028_vf2_u003b((&param_72));
                    along = (((fract(_e394) - (_e399 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e404 = across;
                    let _e407 = along;
                    let _e409 = along;
                    let _e414 = real;
                    let _e415 = drawn;
                    a_3 = ((max((1f - _e404), 0f) * clamp(((5f * _e407) * (1f - _e409)), 0f, 1f)) * min((_e414 / _e415), 1f));
                    let _e419 = cell_1;
                    param_73 = (_e419 + vec2(11.9f));
                    let _e422 = hash21_u0028_vf2_u003b((&param_73));
                    let _e425 = radius;
                    let _e427 = (*dist);
                    let _e428 = t_2;
                    let _e432 = a_3;
                    a_3 = (_e432 * ((0.3f * (0.5f + _e422)) * smoothstep(0f, (0.1f * _e425), (_e427 - _e428))));
                    let _e434 = a_3;
                    let _e435 = (_e434 > 0f);
                    phi_2988_ = _e435;
                    if _e435 {
                        let _e436 = p_12;
                        param_74 = _e436;
                        param_75 = 0i;
                        let _e437 = airCover_u0028_vf3_u003b_i1_u003b((&param_74), (&param_75));
                        phi_2988_ = (_e437 <= 0.5f);
                    }
                    let _e440 = phi_2988_;
                    if _e440 {
                        let _e441 = a_3;
                        let _e442 = seen_1;
                        let _e444 = p_12;
                        param_76 = _e444;
                        let _e445 = t_2;
                        param_77 = _e445;
                        let _e446 = (*ray_4);
                        param_78 = _e446;
                        let _e447 = (*l_2);
                        param_79 = _e447;
                        let _e448 = (*time_3);
                        param_80 = _e448;
                        let _e449 = (*tile_2);
                        param_81 = _e449;
                        let _e450 = (*clouds_1);
                        param_82 = _e450;
                        param_83 = 0.6f;
                        let _e451 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_76), (&param_77), (&param_78), (&param_79), (&param_80), (&param_81), (&param_82), (&param_83));
                        let _e453 = (*glow);
                        (*glow) = (_e453 + (_e451 * (_e441 * _e442)));
                    }
                }
            }
            let _e455 = snow;
            let _e457 = layer_5;
            if ((_e455 > 0f) && (_e457 < 4i)) {
                fall = 1.4f;
                let _e460 = u;
                let _e462 = p_12[1u];
                let _e465 = unnamed.weatherData[2i];
                let _e467 = tangent;
                let _e470 = fall;
                x_1 = (_e460 + ((_e462 * dot(_e465.xy, _e467)) / _e470));
                let _e474 = p_12[1u];
                let _e475 = fall;
                let _e476 = (*time_3);
                y_1 = (_e474 + (_e475 * _e476));
                let _e479 = x_1;
                let _e480 = y_1;
                let _e485 = seed;
                cell_2 = ((floor((vec2<f32>(_e479, _e480) / vec2(0.35f))) + vec2(_e485)) + vec2(41f));
                let _e490 = cell_2;
                param_84 = _e490;
                let _e491 = hash21_u0028_vf2_u003b((&param_84));
                let _e492 = snow;
                if (_e491 < _e492) {
                    let _e494 = x_1;
                    let _e495 = y_1;
                    let _e502 = cell_2;
                    param_85 = (_e502 + vec2(1.3f));
                    let _e505 = hash21_u0028_vf2_u003b((&param_85));
                    let _e506 = cell_2;
                    param_86 = (_e506 + vec2(9.1f));
                    let _e509 = hash21_u0028_vf2_u003b((&param_86));
                    center = (((floor((vec2<f32>(_e494, _e495) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e505, _e509) * 0.6f)) * 0.35f);
                    let _e514 = (*time_3);
                    let _e516 = cell_2;
                    param_87 = (_e516 + vec2(4.4f));
                    let _e519 = hash21_u0028_vf2_u003b((&param_87));
                    let _e525 = center[0u];
                    center[0u] = (_e525 + (0.06f * sin(((_e514 * 1.7f) + (6.28f * _e519)))));
                    let _e528 = x_1;
                    let _e529 = y_1;
                    let _e531 = center;
                    let _e534 = radius;
                    r = (length((vec2<f32>(_e528, _e529) - _e531)) / (0.012f + (0.004f * _e534)));
                    let _e538 = r;
                    a_4 = ((1f - smoothstep(0.5f, 1f, _e538)) * 0.85f);
                    let _e542 = a_4;
                    let _e543 = (_e542 > 0f);
                    phi_3132_ = _e543;
                    if _e543 {
                        let _e544 = p_12;
                        param_88 = _e544;
                        param_89 = 1i;
                        let _e545 = airCover_u0028_vf3_u003b_i1_u003b((&param_88), (&param_89));
                        phi_3132_ = (_e545 <= 0.5f);
                    }
                    let _e548 = phi_3132_;
                    if _e548 {
                        let _e549 = a_4;
                        let _e550 = covered_1;
                        let _e554 = p_12;
                        param_90 = _e554;
                        let _e555 = t_2;
                        param_91 = _e555;
                        let _e556 = (*ray_4);
                        param_92 = _e556;
                        let _e557 = (*l_2);
                        param_93 = _e557;
                        let _e558 = (*time_3);
                        param_94 = _e558;
                        let _e559 = (*tile_2);
                        param_95 = _e559;
                        let _e560 = (*clouds_1);
                        param_96 = _e560;
                        param_97 = 1f;
                        let _e561 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_90), (&param_91), (&param_92), (&param_93), (&param_94), (&param_95), (&param_96), (&param_97));
                        let _e563 = sum_1;
                        sum_1 = (_e563 + (_e561 * ((_e549 * (1f - _e550)) * 0.9f)));
                        let _e565 = a_4;
                        let _e566 = covered_1;
                        let _e569 = covered_1;
                        covered_1 = (_e569 + (_e565 * (1f - _e566)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e571 = layer_5;
            layer_5 = (_e571 + 1i);
        }
    }
    let _e573 = sum_1;
    let _e574 = covered_1;
    return vec4<f32>(_e573.x, _e573.y, _e573.z, _e574);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e171 = (*h_1);
    let _e173 = (*h_1);
    return (smoothstep(0f, 0.25f, _e171) * smoothstep(1f, 0.55f, _e173));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_5: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e172 = (*v);
    let _e173 = (*q_5);
    let _e175 = (*q_5);
    let _e177 = (*v);
    let _e180 = (*q_5)[3u];
    let _e181 = (*v);
    return (_e172 + (cross(_e173.xyz, (cross(_e175.xyz, _e177) + (_e181 * _e180))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_1: ptr<function, i32>, p_13: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion_2: vec4<f32>;
    var box: vec4<f32>;
    var local_15: vec3<f32>;
    var r2_1: f32;
    var density: f32;
    var inside_2: vec3<f32>;
    var param_98: vec4<f32>;
    var param_99: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_100: vec2<f32>;
    var param_101: vec2<f32>;

    let _e187 = (*v_1);
    let _e193 = unnamed_1.fogData[((8i + (5i * _e187)) + 0i)];
    sphere = _e193;
    let _e194 = (*v_1);
    let _e200 = unnamed_1.fogData[((8i + (5i * _e194)) + 2i)];
    motion_2 = _e200;
    let _e201 = (*v_1);
    let _e207 = unnamed_1.fogData[((8i + (5i * _e201)) + 4i)];
    box = _e207;
    let _e208 = (*p_13);
    let _e209 = sphere;
    local_15 = (_e208 - _e209.xyz);
    let _e212 = local_15;
    let _e213 = local_15;
    let _e216 = sphere[3u];
    let _e218 = sphere[3u];
    r2_1 = (dot(_e212, _e213) / (_e216 * _e218));
    let _e221 = (*v_1);
    let _e228 = unnamed_1.fogData[((8i + (5i * _e221)) + 1i)][3u];
    density = _e228;
    let _e229 = r2_1;
    let _e231 = density;
    if ((_e229 >= 1f) || (_e231 <= 0f)) {
        return 0f;
    }
    let _e235 = box[0u];
    if (_e235 > 0f) {
        let _e237 = box;
        let _e239 = (*v_1);
        let _e245 = unnamed_1.fogData[((8i + (5i * _e239)) + 3i)];
        param_98 = _e245;
        let _e246 = local_15;
        param_99 = _e246;
        let _e247 = turn_u0028_vf4_u003b_vf3_u003b((&param_98), (&param_99));
        inside_2 = (_e237.xyz - abs(_e247));
        let _e250 = inside_2;
        if any((_e250 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e253 = box;
        let _e256 = box[3u];
        let _e261 = inside_2;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e253.xyz, vec3(_e256)), vec3(0.000001f)), _e261);
        let _e264 = edge_2[0u];
        let _e266 = edge_2[1u];
        let _e269 = edge_2[2u];
        let _e271 = density;
        density = (_e271 * ((_e264 * _e266) * _e269));
    } else {
        let _e273 = r2_1;
        let _e275 = r2_1;
        let _e278 = density;
        density = (_e278 * ((1f - _e273) * (1f - _e275)));
    }
    let _e281 = motion_2[3u];
    if (_e281 > 0f) {
        let _e283 = local_15;
        let _e284 = motion_2;
        let _e286 = (*time_4);
        let _e290 = sphere[3u];
        w = ((_e283 - (_e284.xyz * _e286)) * (3f / _e290));
        let _e293 = w;
        param_100 = (_e293.xz + vec2(1.7f));
        let _e297 = noise2_u0028_vf2_u003b((&param_100));
        let _e298 = w;
        param_101 = ((_e298.xy * 1.3f) + vec2(4.1f));
        let _e303 = noise2_u0028_vf2_u003b((&param_101));
        billow = (0.5f * (_e297 + _e303));
        let _e306 = billow;
        let _e310 = motion_2[3u];
        let _e312 = density;
        density = (_e312 * mix(1f, (0.3f + (1.4f * _e306)), _e310));
    }
    let _e314 = density;
    return _e314;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, eye_1: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_1: vec3<f32>;
    var from_: vec3<f32>;
    var param_102: vec4<f32>;
    var param_103: vec3<f32>;
    var along_1: vec3<f32>;
    var param_104: vec4<f32>;
    var param_105: vec3<f32>;
    var a_5: vec3<f32>;
    var b: vec3<f32>;
    var near: vec3<f32>;
    var far: vec3<f32>;

    let _e185 = (*v_2);
    let _e191 = unnamed_1.fogData[((8i + (5i * _e185)) + 4i)];
    size_1 = _e191.xyz;
    let _e193 = (*v_2);
    let _e197 = (*eye_1);
    let _e198 = (*v_2);
    let _e204 = unnamed_1.fogData[((8i + (5i * _e198)) + 0i)];
    let _e209 = unnamed_1.fogData[((8i + (5i * _e193)) + 3i)];
    param_102 = _e209;
    param_103 = (_e197 - _e204.xyz);
    let _e210 = turn_u0028_vf4_u003b_vf3_u003b((&param_102), (&param_103));
    from_ = _e210;
    let _e211 = (*v_2);
    let _e217 = unnamed_1.fogData[((8i + (5i * _e211)) + 3i)];
    param_104 = _e217;
    let _e218 = (*ray_5);
    param_105 = _e218;
    let _e219 = turn_u0028_vf4_u003b_vf3_u003b((&param_104), (&param_105));
    along_1 = _e219;
    let _e220 = along_1;
    let _e221 = along_1;
    along_1 = select(_e220, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e221) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e225 = size_1;
    let _e227 = from_;
    let _e229 = along_1;
    a_5 = ((-(_e225) - _e227) / _e229);
    let _e231 = size_1;
    let _e232 = from_;
    let _e234 = along_1;
    b = ((_e231 - _e232) / _e234);
    let _e236 = a_5;
    let _e237 = b;
    near = min(_e236, _e237);
    let _e239 = a_5;
    let _e240 = b;
    far = max(_e239, _e240);
    let _e243 = near[0u];
    let _e245 = near[1u];
    let _e248 = near[2u];
    let _e252 = far[0u];
    let _e254 = far[1u];
    let _e257 = far[2u];
    let _e258 = (*limit_1);
    return vec2<f32>(max(max(_e243, _e245), max(_e248, 0f)), min(min(_e252, _e254), min(_e257, _e258)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_2: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span: vec2<f32>;
    var v_3: i32;
    var part: vec2<f32>;
    var param_106: i32;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: f32;

    let _e181 = (*limit_2);
    span = vec2<f32>(_e181, 0f);
    v_3 = 0i;
    loop {
        let _e183 = v_3;
        if (_e183 < 8i) {
            let _e185 = v_3;
            let _e186 = (*volumes);
            if (_e185 >= _e186) {
                break;
            }
            let _e188 = v_3;
            let _e195 = unnamed_1.fogData[((8i + (5i * _e188)) + 4i)][0u];
            if (_e195 <= 0f) {
                continue;
            }
            let _e197 = v_3;
            param_106 = _e197;
            let _e198 = (*eye_2);
            param_107 = _e198;
            let _e199 = (*ray_6);
            param_108 = _e199;
            let _e200 = (*limit_2);
            param_109 = _e200;
            let _e201 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_106), (&param_107), (&param_108), (&param_109));
            part = _e201;
            let _e203 = part[1u];
            let _e205 = part[0u];
            if (_e203 > _e205) {
                let _e208 = span[0u];
                let _e210 = part[0u];
                let _e213 = span[1u];
                let _e215 = part[1u];
                span = vec2<f32>(min(_e208, _e210), max(_e213, _e215));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e218 = v_3;
            v_3 = (_e218 + 1i);
        }
    }
    let _e220 = span;
    return _e220;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_3: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_2: f32;
    var from_1: f32;
    var rise: f32;
    var to: f32;
    var a_6: f32;
    var local_16: f32;
    var b_1: f32;
    var local_17: f32;

    let _e184 = unnamed_1.fogData[3i][1u];
    k_2 = _e184;
    let _e186 = (*eye_3)[1u];
    let _e190 = unnamed_1.fogData[3i][0u];
    from_1 = (_e186 - _e190);
    let _e193 = (*ray_7)[1u];
    let _e194 = (*t_3);
    rise = (_e193 * _e194);
    let _e196 = from_1;
    let _e197 = rise;
    to = (_e196 + _e197);
    let _e199 = rise;
    let _e201 = k_2;
    if ((abs(_e199) * _e201) < 0.01f) {
        let _e207 = unnamed_1.fogData[2i][3u];
        let _e208 = k_2;
        let _e210 = from_1;
        let _e211 = rise;
        let _e218 = (*t_3);
        return ((_e207 * exp((-(_e208) * max((_e210 + (0.5f * _e211)), 0f)))) * _e218);
    }
    let _e220 = from_1;
    if (_e220 > 0f) {
        let _e222 = k_2;
        let _e224 = from_1;
        let _e228 = k_2;
        local_16 = ((1f - exp((-(_e222) * _e224))) / _e228);
    } else {
        let _e230 = from_1;
        local_16 = _e230;
    }
    let _e231 = local_16;
    a_6 = _e231;
    let _e232 = to;
    if (_e232 > 0f) {
        let _e234 = k_2;
        let _e236 = to;
        let _e240 = k_2;
        local_17 = ((1f - exp((-(_e234) * _e236))) / _e240);
    } else {
        let _e242 = to;
        local_17 = _e242;
    }
    let _e243 = local_17;
    b_1 = _e243;
    let _e247 = unnamed_1.fogData[2i][3u];
    let _e248 = b_1;
    let _e249 = a_6;
    let _e253 = (*ray_7)[1u];
    return ((_e247 * (_e248 - _e249)) / _e253);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_1: ptr<function, vec2<f32>>, from_2: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_2: f32;
    var start: f32;
    var c2_: f32;
    var a_7: f32;
    var b_2: f32;
    var c_4: f32;
    var root: f32;
    var first_3: f32;
    var second: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_18: vec2<f32>;
    var local_19: vec2<f32>;

    let _e188 = (*axis);
    let _e189 = (*ray_8);
    along_2 = dot(_e188, _e189);
    let _e191 = (*axis);
    let _e192 = (*from_2);
    start = dot(_e191, _e192);
    let _e194 = (*cosine);
    let _e195 = (*cosine);
    c2_ = (_e194 * _e195);
    let _e197 = along_2;
    let _e198 = along_2;
    let _e200 = c2_;
    a_7 = ((_e197 * _e198) - _e200);
    let _e202 = along_2;
    let _e203 = start;
    let _e205 = c2_;
    let _e206 = (*ray_8);
    let _e207 = (*from_2);
    b_2 = ((_e202 * _e203) - (_e205 * dot(_e206, _e207)));
    let _e211 = start;
    let _e212 = start;
    let _e214 = c2_;
    let _e215 = (*from_2);
    let _e216 = (*from_2);
    c_4 = ((_e211 * _e212) - (_e214 * dot(_e215, _e216)));
    let _e220 = a_7;
    if (abs(_e220) < 0.00001f) {
        let _e223 = a_7;
        a_7 = select(0.00001f, -0.00001f, (_e223 < 0f));
    }
    let _e226 = b_2;
    let _e227 = b_2;
    let _e229 = a_7;
    let _e230 = c_4;
    root = ((_e226 * _e227) - (_e229 * _e230));
    let _e233 = root;
    if (_e233 <= 0f) {
        let _e235 = a_7;
        let _e237 = (*span_1);
        return select(_e237, vec2<f32>(1f, 0f), vec2((_e235 < 0f)));
    }
    let _e240 = root;
    root = sqrt(_e240);
    let _e242 = b_2;
    let _e244 = root;
    let _e246 = a_7;
    first_3 = ((-(_e242) - _e244) / _e246);
    let _e248 = b_2;
    let _e250 = root;
    let _e252 = a_7;
    second = ((-(_e248) + _e250) / _e252);
    let _e254 = first_3;
    let _e255 = second;
    lo_1 = min(_e254, _e255);
    let _e257 = first_3;
    let _e258 = second;
    hi_1 = max(_e257, _e258);
    let _e260 = a_7;
    if (_e260 < 0f) {
        let _e262 = start;
        let _e263 = along_2;
        let _e265 = lo_1;
        let _e266 = hi_1;
        if ((_e262 + ((_e263 * 0.5f) * (_e265 + _e266))) > 0f) {
            let _e272 = (*span_1)[0u];
            let _e273 = lo_1;
            let _e276 = (*span_1)[1u];
            let _e277 = hi_1;
            local_18 = vec2<f32>(max(_e272, _e273), min(_e276, _e277));
        } else {
            local_18 = vec2<f32>(1f, 0f);
        }
        let _e280 = local_18;
        return _e280;
    }
    let _e281 = along_2;
    if (_e281 > 0f) {
        let _e284 = (*span_1)[0u];
        let _e285 = hi_1;
        let _e288 = (*span_1)[1u];
        local_19 = vec2<f32>(max(_e284, _e285), _e288);
    } else {
        let _e291 = (*span_1)[0u];
        let _e293 = (*span_1)[1u];
        let _e294 = lo_1;
        local_19 = vec2<f32>(_e291, min(_e293, _e294));
    }
    let _e297 = local_19;
    return _e297;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_1: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_2: f32;
    var k_3: f32;
    var low: f32;
    var below: f32;
    var local_20: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_21: i32;
    var first_4: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_110: i32;
    var entry_1: vec2<f32>;
    var local_22: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_6: i32;
    var local_23: i32;
    var param_111: i32;
    var source_1: vec4<f32>;
    var param_112: i32;
    var from_3: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach: f32;
    var span_2: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_24: i32;
    var settings_1: vec4<f32>;
    var param_113: i32;
    var intensity_1: vec4<f32>;
    var param_114: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var own: f32;
    var local_25: f32;
    var param_115: i32;
    var param_116: i32;
    var param_117: vec2<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var h_2: f32;
    var a_8: f32;
    var b_3: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_2: f32;
    var last: i32;
    var local_26: i32;
    var n_4: i32;
    var side_2: f32;
    var local_27: f32;
    var local_28: f32;
    var local_29: f32;
    var local_30: f32;
    var x_2: f32;
    var t_4: f32;
    var d2_2: f32;
    var ratio_1: f32;
    var cosine_1: f32;
    var p_14: vec3<f32>;
    var light: f32;
    var angle_2: f32;
    var local_31: f32;
    var high: f32;
    var thin: f32;
    var fog: f32;
    var depth_2: f32;
    var local_32: f32;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: f32;
    var local_33: f32;
    var open: bool;
    var local_34: f32;
    var param_125: vec3<f32>;
    var param_126: i32;
    var local_35: f32;
    var param_127: vec3<f32>;
    var param_128: i32;
    var eighth: f32;
    var part_1: i32;
    var before_1: f32;
    var local_36: f32;
    var local_37: f32;
    var after: f32;
    var local_38: f32;
    var thicker: f32;
    var param_129: f32;
    var param_130: f32;
    var indexable: array<f32, 5>;
    var param_131: i32;
    var param_132: f32;
    var param_133: f32;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var phi_3515_: bool;
    var phi_4068_: bool;

    let _e289 = unnamed.localLights[1i];
    grid_1 = _e289;
    let _e292 = unnamed.localLights[2i];
    slices_1 = _e292;
    let _e296 = unnamed_1.fogData[3i][2u];
    g_2 = _e296;
    let _e300 = unnamed_1.fogData[3i][1u];
    k_3 = _e300;
    let _e302 = (*eye_4)[1u];
    let _e306 = unnamed_1.fogData[3i][0u];
    low = (_e302 - _e306);
    let _e308 = low;
    if (_e308 > 0f) {
        let _e310 = k_3;
        let _e312 = low;
        let _e316 = k_3;
        local_20 = ((1f - exp((-(_e310) * _e312))) / _e316);
    } else {
        let _e318 = low;
        local_20 = _e318;
    }
    let _e319 = local_20;
    below = _e319;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e323 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e323) / 2i)), 8i, 40i);
    let _e331 = unnamed.localLights[0i][0u];
    few = (_e331 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e333 = slice_1;
        let _e334 = few;
        if _e334 {
            local_21 = 1i;
        } else {
            let _e336 = grid_1[2u];
            local_21 = i32(_e336);
        }
        let _e338 = local_21;
        if (_e333 < _e338) {
            first_4 = 0i;
            let _e343 = unnamed.localLights[0i][0u];
            count_3 = i32(_e343);
            let _e345 = few;
            if !(_e345) {
                let _e347 = slice_1;
                let _e348 = (_e347 > 0i);
                phi_3515_ = _e348;
                if _e348 {
                    let _e350 = slices_1[0u];
                    let _e351 = slice_1;
                    let _e354 = slices_1[1u];
                    let _e358 = (*limit_3);
                    phi_3515_ = ((_e350 * exp((f32(_e351) / _e354))) > _e358);
                }
                let _e361 = phi_3515_;
                if _e361 {
                    break;
                }
                let _e362 = slice_1;
                let _e364 = grid_1[1u];
                let _e368 = (*tile_3)[1u];
                let _e371 = grid_1[0u];
                let _e375 = (*tile_3)[0u];
                cluster_1 = ((((_e362 * i32(_e364)) + _e368) * i32(_e371)) + _e375);
                let _e378 = grid_1[3u];
                let _e380 = cluster_1;
                param_110 = (i32(_e378) + (_e380 / 2i));
                let _e383 = lightTexel_u0028_i1_u003b((&param_110));
                ranges_1 = _e383;
                let _e384 = cluster_1;
                if ((_e384 & 1i) == 0i) {
                    let _e387 = ranges_1;
                    local_22 = _e387.xy;
                } else {
                    let _e389 = ranges_1;
                    local_22 = _e389.zw;
                }
                let _e391 = local_22;
                entry_1 = _e391;
                let _e393 = entry_1[0u];
                first_4 = i32(_e393);
                let _e396 = entry_1[1u];
                count_3 = i32(_e396);
            }
            m = 0i;
            loop {
                let _e398 = m;
                let _e399 = count_3;
                if (_e398 < _e399) {
                    let _e401 = first_4;
                    let _e402 = m;
                    item_1 = (_e401 + _e402);
                    let _e404 = few;
                    if _e404 {
                        let _e405 = item_1;
                        local_23 = _e405;
                    } else {
                        let _e407 = slices_1[2u];
                        let _e409 = item_1;
                        param_111 = (i32(_e407) + (_e409 / 4i));
                        let _e412 = lightTexel_u0028_i1_u003b((&param_111));
                        let _e413 = item_1;
                        let _e414 = (_e413 & 3i);
                        local_23 = i32(select(select(select(_e412[0i], _e412[1i], (1i == _e414)), _e412[2i], (2i == _e414)), _e412[3i], (3i == _e414)));
                    }
                    let _e430 = local_23;
                    i_6 = _e430;
                    let _e431 = i_6;
                    param_112 = (4i * _e431);
                    let _e433 = lightTexel_u0028_i1_u003b((&param_112));
                    source_1 = _e433;
                    let _e434 = (*eye_4);
                    let _e435 = source_1;
                    from_3 = (_e434 - _e435.xyz);
                    let _e438 = from_3;
                    let _e439 = (*ray_9);
                    middle = -(dot(_e438, _e439));
                    let _e443 = source_1[3u];
                    let _e445 = source_1[3u];
                    r2_2 = (_e443 * _e445);
                    let _e447 = from_3;
                    let _e448 = from_3;
                    let _e450 = middle;
                    let _e451 = middle;
                    near2_ = max((dot(_e447, _e448) - (_e450 * _e451)), 0f);
                    let _e455 = near2_;
                    let _e456 = r2_2;
                    if (_e455 >= _e456) {
                        continue;
                    }
                    let _e458 = r2_2;
                    let _e459 = near2_;
                    reach = sqrt((_e458 - _e459));
                    let _e462 = middle;
                    let _e463 = reach;
                    let _e466 = middle;
                    let _e467 = reach;
                    let _e469 = (*limit_3);
                    span_2 = vec2<f32>(max((_e462 - _e463), 0f), min((_e466 + _e467), _e469));
                    let _e473 = span_2[1u];
                    let _e475 = span_2[0u];
                    if (_e473 <= _e475) {
                        continue;
                    }
                    let _e477 = few;
                    if !(_e477) {
                        let _e480 = span_2[0u];
                        let _e482 = span_2[1u];
                        enter = mix(_e480, _e482, 0.001f);
                        let _e484 = enter;
                        let _e486 = slices_1[0u];
                        if (_e484 <= _e486) {
                            local_24 = 0i;
                        } else {
                            let _e488 = enter;
                            let _e490 = slices_1[0u];
                            let _e494 = slices_1[1u];
                            local_24 = i32(floor((log((_e488 / _e490)) * _e494)));
                        }
                        let _e498 = local_24;
                        home = _e498;
                        let _e499 = home;
                        let _e500 = slice_1;
                        if (_e499 != _e500) {
                            continue;
                        }
                    }
                    let _e502 = i_6;
                    param_113 = ((4i * _e502) + 3i);
                    let _e505 = lightTexel_u0028_i1_u003b((&param_113));
                    settings_1 = _e505;
                    let _e506 = i_6;
                    param_114 = ((4i * _e506) + 1i);
                    let _e509 = lightTexel_u0028_i1_u003b((&param_114));
                    intensity_1 = _e509;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e511 = settings_1[2u];
                    if (_e511 <= 0f) {
                        continue;
                    }
                    let _e514 = intensity_1[3u];
                    spot = (_e514 > 0.5f);
                    let _e517 = intensity_1[3u];
                    if (abs((_e517 - 0.5f)) > 1f) {
                        let _e522 = grid_1[3u];
                        let _e524 = i_6;
                        let _e528 = unnamed.localLights[0i][0u];
                        param_115 = (i32(_e522) + (3i * (_e524 - i32(_e528))));
                        let _e533 = lightTexel_u0028_i1_u003b((&param_115));
                        local_25 = _e533.y;
                    } else {
                        local_25 = 0f;
                    }
                    let _e535 = local_25;
                    own = _e535;
                    let _e536 = spot;
                    if _e536 {
                        let _e537 = i_6;
                        param_116 = ((4i * _e537) + 2i);
                        let _e540 = lightTexel_u0028_i1_u003b((&param_116));
                        cone_1 = _e540;
                        let _e542 = cone_1[3u];
                        if (_e542 > 0f) {
                            let _e544 = span_2;
                            param_117 = _e544;
                            let _e545 = from_3;
                            param_118 = _e545;
                            let _e546 = (*ray_9);
                            param_119 = _e546;
                            let _e547 = cone_1;
                            param_120 = _e547.xyz;
                            let _e550 = cone_1[3u];
                            param_121 = _e550;
                            let _e551 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_117), (&param_118), (&param_119), (&param_120), (&param_121));
                            span_2 = _e551;
                        }
                        let _e553 = span_2[1u];
                        let _e555 = span_2[0u];
                        if (_e553 <= _e555) {
                            continue;
                        }
                    }
                    let _e557 = near2_;
                    h_2 = max(sqrt(_e557), 0.1f);
                    let _e561 = span_2[0u];
                    let _e562 = middle;
                    let _e564 = h_2;
                    a_8 = atan(((_e561 - _e562) / _e564));
                    let _e568 = span_2[1u];
                    let _e569 = middle;
                    let _e571 = h_2;
                    b_3 = atan(((_e568 - _e569) / _e571));
                    let _e574 = a_8;
                    let _e575 = b_3;
                    center_1 = tan((0.5f * (_e574 + _e575)));
                    let _e579 = b_3;
                    let _e580 = a_8;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e579 - _e580))));
                    total = 0f;
                    whole = 0f;
                    lit_2 = 0f;
                    let _e586 = settings_1[1u];
                    if (_e586 > 0.5f) {
                        let _e588 = taps;
                        local_26 = (5i + _e588);
                    } else {
                        local_26 = 5i;
                    }
                    let _e590 = local_26;
                    last = _e590;
                    n_4 = 0i;
                    loop {
                        let _e591 = n_4;
                        let _e592 = last;
                        if (_e591 < _e592) {
                            let _e594 = n_4;
                            if (_e594 == 2i) {
                                local_27 = 0f;
                            } else {
                                let _e596 = n_4;
                                if (_e596 == 0i) {
                                    let _e599 = sides[1u];
                                    local_28 = -(_e599);
                                } else {
                                    let _e601 = n_4;
                                    if (_e601 == 1i) {
                                        let _e604 = sides[0u];
                                        local_29 = -(_e604);
                                    } else {
                                        let _e606 = n_4;
                                        if (_e606 == 3i) {
                                            let _e609 = sides[0u];
                                            local_30 = _e609;
                                        } else {
                                            let _e611 = sides[1u];
                                            local_30 = _e611;
                                        }
                                        let _e612 = local_30;
                                        local_29 = _e612;
                                    }
                                    let _e613 = local_29;
                                    local_28 = _e613;
                                }
                                let _e614 = local_28;
                                local_27 = _e614;
                            }
                            let _e615 = local_27;
                            side_2 = _e615;
                            let _e616 = n_4;
                            if (_e616 >= 5i) {
                                let _e618 = b_3;
                                let _e619 = a_8;
                                let _e621 = n_4;
                                let _e624 = (*offset);
                                let _e626 = taps;
                                side_2 = tan(((_e618 - _e619) * (((f32((_e621 - 5i)) + _e624) / f32(_e626)) - 0.5f)));
                            }
                            let _e632 = h_2;
                            let _e633 = center_1;
                            let _e634 = side_2;
                            let _e637 = center_1;
                            let _e638 = side_2;
                            x_2 = ((_e632 * (_e633 + _e634)) / (1f - (_e637 * _e638)));
                            let _e642 = middle;
                            let _e643 = x_2;
                            t_4 = (_e642 + _e643);
                            let _e645 = near2_;
                            let _e646 = x_2;
                            let _e647 = x_2;
                            d2_2 = max((_e645 + (_e646 * _e647)), 0.00000001f);
                            let _e651 = d2_2;
                            let _e652 = r2_2;
                            ratio_1 = min((_e651 / _e652), 1f);
                            let _e655 = x_2;
                            let _e657 = d2_2;
                            cosine_1 = (-(_e655) * inverseSqrt(_e657));
                            let _e660 = (*eye_4);
                            let _e661 = (*ray_9);
                            let _e662 = t_4;
                            p_14 = (_e660 + (_e661 * _e662));
                            let _e665 = ratio_1;
                            let _e666 = ratio_1;
                            let _e669 = ratio_1;
                            let _e670 = ratio_1;
                            let _e674 = h_2;
                            let _e675 = h_2;
                            let _e677 = x_2;
                            let _e678 = x_2;
                            let _e682 = h_2;
                            let _e683 = d2_2;
                            light = ((((1f - (_e665 * _e666)) * (1f - (_e669 * _e670))) * ((_e674 * _e675) + (_e677 * _e678))) / (_e682 * max(_e683, 0.01f)));
                            let _e687 = own;
                            if (_e687 != 0f) {
                                let _e689 = d2_2;
                                let _e691 = own;
                                let _e693 = light;
                                light = (_e693 * pow(max(_e689, 0.0001f), _e691));
                            }
                            let _e695 = spot;
                            if _e695 {
                                let _e696 = cone_1;
                                let _e698 = p_14;
                                let _e699 = source_1;
                                let _e703 = d2_2;
                                angle_2 = (dot(_e696.xyz, (_e698 - _e699.xyz)) * inverseSqrt(_e703));
                                let _e707 = settings_1[0u];
                                let _e709 = cone_1[3u];
                                if (_e707 > _e709) {
                                    let _e712 = cone_1[3u];
                                    let _e714 = settings_1[0u];
                                    let _e715 = angle_2;
                                    local_31 = smoothstep(_e712, _e714, _e715);
                                } else {
                                    let _e718 = cone_1[3u];
                                    let _e719 = angle_2;
                                    local_31 = step(_e718, _e719);
                                }
                                let _e721 = local_31;
                                let _e722 = light;
                                light = (_e722 * _e721);
                            }
                            let _e725 = p_14[1u];
                            let _e729 = unnamed_1.fogData[3i][0u];
                            high = (_e725 - _e729);
                            let _e731 = k_3;
                            let _e733 = high;
                            thin = exp((-(_e731) * max(_e733, 0f)));
                            let _e740 = unnamed_1.fogData[2i][3u];
                            let _e741 = thin;
                            fog = (_e740 * _e741);
                            let _e743 = high;
                            let _e744 = low;
                            let _e747 = k_3;
                            if ((abs((_e743 - _e744)) * _e747) < 0.01f) {
                                let _e750 = (*eye_4);
                                param_122 = _e750;
                                let _e751 = (*ray_9);
                                param_123 = _e751;
                                let _e752 = t_4;
                                param_124 = _e752;
                                let _e753 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_122), (&param_123), (&param_124));
                                local_32 = _e753;
                            } else {
                                let _e757 = unnamed_1.fogData[2i][3u];
                                let _e758 = high;
                                if (_e758 > 0f) {
                                    let _e760 = thin;
                                    let _e762 = k_3;
                                    local_33 = ((1f - _e760) / _e762);
                                } else {
                                    let _e764 = high;
                                    local_33 = _e764;
                                }
                                let _e765 = local_33;
                                let _e766 = below;
                                let _e770 = (*ray_9)[1u];
                                local_32 = ((_e757 * (_e765 - _e766)) / _e770);
                            }
                            let _e772 = local_32;
                            depth_2 = _e772;
                            let _e773 = t_4;
                            let _e775 = (*cover_1)[0u];
                            let _e776 = (_e773 < _e775);
                            phi_4068_ = _e776;
                            if !(_e776) {
                                let _e778 = t_4;
                                let _e780 = (*cover_1)[1u];
                                phi_4068_ = (_e778 > _e780);
                            }
                            let _e783 = phi_4068_;
                            open = _e783;
                            let _e784 = (*rainHaze);
                            if (_e784 > 0f) {
                                let _e786 = open;
                                if _e786 {
                                    let _e787 = (*rainHaze);
                                    local_34 = _e787;
                                } else {
                                    let _e788 = (*rainHaze);
                                    let _e789 = p_14;
                                    param_125 = _e789;
                                    param_126 = 0i;
                                    let _e790 = airCover_u0028_vf3_u003b_i1_u003b((&param_125), (&param_126));
                                    local_34 = (_e788 * (1f - _e790));
                                }
                                let _e793 = local_34;
                                let _e794 = fog;
                                fog = (_e794 + _e793);
                            }
                            let _e796 = (*snowHaze);
                            if (_e796 > 0f) {
                                let _e798 = open;
                                if _e798 {
                                    let _e799 = (*snowHaze);
                                    local_35 = _e799;
                                } else {
                                    let _e800 = (*snowHaze);
                                    let _e801 = p_14;
                                    param_127 = _e801;
                                    param_128 = 1i;
                                    let _e802 = airCover_u0028_vf3_u003b_i1_u003b((&param_127), (&param_128));
                                    local_35 = (_e800 * (1f - _e802));
                                }
                                let _e805 = local_35;
                                let _e806 = fog;
                                fog = (_e806 + _e805);
                            }
                            let _e808 = t_4;
                            let _e810 = (*limit_3);
                            eighth = clamp(((8f * _e808) / _e810), 0f, 7.999f);
                            let _e813 = eighth;
                            part_1 = i32(_e813);
                            let _e815 = part_1;
                            if (_e815 == 0i) {
                                local_36 = 0f;
                            } else {
                                let _e817 = part_1;
                                if (_e817 <= 4i) {
                                    let _e819 = part_1;
                                    let _e822 = (*early)[(_e819 - 1i)];
                                    local_37 = _e822;
                                } else {
                                    let _e823 = part_1;
                                    let _e826 = (*late)[(_e823 - 5i)];
                                    local_37 = _e826;
                                }
                                let _e827 = local_37;
                                local_36 = _e827;
                            }
                            let _e828 = local_36;
                            before_1 = _e828;
                            let _e829 = part_1;
                            if (_e829 < 4i) {
                                let _e831 = part_1;
                                let _e833 = (*early)[_e831];
                                local_38 = _e833;
                            } else {
                                let _e834 = part_1;
                                let _e837 = (*late)[(_e834 - 4i)];
                                local_38 = _e837;
                            }
                            let _e838 = local_38;
                            after = _e838;
                            let _e839 = before_1;
                            let _e840 = after;
                            let _e841 = eighth;
                            thicker = mix(_e839, _e840, fract(_e841));
                            let _e844 = fog;
                            let _e845 = depth_2;
                            let _e847 = thicker;
                            let _e851 = g_2;
                            param_129 = _e851;
                            let _e852 = cosine_1;
                            param_130 = _e852;
                            let _e853 = phase_u0028_f1_u003b_f1_u003b((&param_129), (&param_130));
                            let _e855 = light;
                            light = (_e855 * ((_e844 * exp((-(_e845) - _e847))) * _e853));
                            let _e857 = n_4;
                            if (_e857 < 5i) {
                                let _e859 = n_4;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e861 = indexable[_e859];
                                let _e862 = light;
                                let _e864 = total;
                                total = (_e864 + (_e861 * _e862));
                            } else {
                                let _e866 = light;
                                if (_e866 > 0f) {
                                    let _e868 = light;
                                    let _e869 = whole;
                                    whole = (_e869 + _e868);
                                    let _e871 = light;
                                    let _e872 = i_6;
                                    param_131 = _e872;
                                    let _e874 = settings_1[1u];
                                    param_132 = _e874;
                                    let _e876 = intensity_1[3u];
                                    param_133 = _e876;
                                    let _e877 = source_1;
                                    param_134 = _e877.xyz;
                                    let _e879 = p_14;
                                    param_135 = _e879;
                                    let _e880 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_131), (&param_132), (&param_133), (&param_134), (&param_135));
                                    let _e882 = lit_2;
                                    lit_2 = (_e882 + (_e871 * _e880));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e884 = n_4;
                            n_4 = (_e884 + 1i);
                        }
                    }
                    let _e886 = whole;
                    if (_e886 > 0f) {
                        let _e888 = lit_2;
                        let _e889 = whole;
                        let _e891 = total;
                        total = (_e891 * (_e888 / _e889));
                    }
                    let _e893 = intensity_1;
                    let _e896 = settings_1[2u];
                    let _e898 = total;
                    let _e901 = b_3;
                    let _e902 = a_8;
                    let _e905 = sum_2;
                    sum_2 = (_e905 + ((((_e893.xyz * _e896) * _e898) * 0.5f) * (_e901 - _e902)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e907 = m;
                    m = (_e907 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e909 = slice_1;
            slice_1 = (_e909 + 1i);
        }
    }
    let _e914 = unnamed_1.fogData[4i][1u];
    let _e917 = unnamed_1.fogData[2i];
    let _e920 = sum_2;
    return ((_e917.xyz * _e914) * _e920);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_4: i32;
    var slant_1: vec2<f32>;
    var span_3: vec2<f32>;
    var i_7: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_3: f32;
    var edge_3: f32;
    var wider: f32;
    var q_6: vec2<f32>;
    var turn: vec2<f32>;
    var at_6: vec4<f32>;
    var by: vec4<f32>;
    var part_2: vec2<f32>;
    var local_39: vec2<f32>;
    var k_4: i32;
    var local_40: vec2<f32>;

    let _e193 = unnamed.rainMap[2i][2u];
    let _e197 = unnamed.rainMap[2i][3u];
    if ((_e193 + _e197) > 0.5f) {
        let _e200 = (*limit_4);
        return vec2<f32>(0f, _e200);
    }
    let _e205 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e205);
    let _e209 = unnamed.weatherData[2i];
    let _e214 = unnamed.weatherData[3i][3u];
    slant_1 = (_e209.xy / vec2(max(_e214, 0.001f)));
    let _e218 = (*limit_4);
    span_3 = vec2<f32>(_e218, 0f);
    i_7 = 0i;
    loop {
        let _e220 = i_7;
        if (_e220 < 8i) {
            let _e222 = i_7;
            let _e223 = count_4;
            if (_e222 >= _e223) {
                break;
            }
            let _e225 = i_7;
            let _e230 = unnamed.weatherData[(4i + (2i * _e225))];
            lo_2 = _e230.xyz;
            let _e232 = i_7;
            let _e237 = unnamed.weatherData[(5i + (2i * _e232))];
            hi_2 = _e237.xyz;
            let _e240 = lo_2[1u];
            let _e242 = (*eye_5)[1u];
            h_3 = (_e240 - _e242);
            let _e244 = h_3;
            edge_3 = (0.081f + (0.03f * _e244));
            let _e248 = (*ray_10)[1u];
            wider = (-0.03f * _e248);
            let _e250 = (*eye_5);
            let _e252 = slant_1;
            let _e253 = h_3;
            q_6 = (_e250.xz - (_e252 * _e253));
            let _e256 = (*ray_10);
            let _e258 = slant_1;
            let _e260 = (*ray_10)[1u];
            turn = (_e256.xz + (_e258 * _e260));
            let _e263 = q_6;
            let _e264 = lo_2;
            let _e266 = (_e263 - _e264.xz);
            let _e267 = hi_2;
            let _e269 = q_6;
            let _e270 = (_e267.xz - _e269);
            let _e276 = edge_3;
            at_6 = (vec4<f32>(_e266.x, _e266.y, _e270.x, _e270.y) + vec4(_e276));
            let _e279 = turn;
            let _e280 = turn;
            let _e281 = -(_e280);
            let _e287 = wider;
            by = (vec4<f32>(_e279.x, _e279.y, _e281.x, _e281.y) + vec4(_e287));
            let _e290 = (*limit_4);
            part_2 = vec2<f32>(0f, _e290);
            let _e293 = (*ray_10)[1u];
            if (abs(_e293) > 0.000001f) {
                let _e297 = (*ray_10)[1u];
                if (_e297 > 0f) {
                    let _e299 = (*limit_4);
                    let _e300 = h_3;
                    let _e302 = (*ray_10)[1u];
                    local_39 = vec2<f32>(0f, min(_e299, (_e300 / _e302)));
                } else {
                    let _e306 = h_3;
                    let _e308 = (*ray_10)[1u];
                    let _e311 = (*limit_4);
                    local_39 = vec2<f32>(max(0f, (_e306 / _e308)), _e311);
                }
                let _e313 = local_39;
                part_2 = _e313;
            } else {
                let _e314 = h_3;
                if (_e314 < 0f) {
                    continue;
                }
            }
            k_4 = 0i;
            loop {
                let _e316 = k_4;
                if (_e316 < 4i) {
                    let _e318 = k_4;
                    let _e320 = by[_e318];
                    if (abs(_e320) > 0.000001f) {
                        let _e323 = k_4;
                        let _e325 = by[_e323];
                        if (_e325 > 0f) {
                            let _e328 = part_2[0u];
                            let _e329 = k_4;
                            let _e331 = at_6[_e329];
                            let _e333 = k_4;
                            let _e335 = by[_e333];
                            let _e339 = part_2[1u];
                            local_40 = vec2<f32>(max(_e328, (-(_e331) / _e335)), _e339);
                        } else {
                            let _e342 = part_2[0u];
                            let _e344 = part_2[1u];
                            let _e345 = k_4;
                            let _e347 = at_6[_e345];
                            let _e349 = k_4;
                            let _e351 = by[_e349];
                            local_40 = vec2<f32>(_e342, min(_e344, (-(_e347) / _e351)));
                        }
                        let _e355 = local_40;
                        part_2 = _e355;
                    } else {
                        let _e356 = k_4;
                        let _e358 = at_6[_e356];
                        if (_e358 < 0f) {
                            part_2[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e361 = k_4;
                    k_4 = (_e361 + 1i);
                }
            }
            let _e364 = part_2[1u];
            let _e366 = part_2[0u];
            if (_e364 > _e366) {
                let _e369 = span_3[0u];
                let _e371 = part_2[0u];
                let _e374 = span_3[1u];
                let _e376 = part_2[1u];
                span_3 = vec2<f32>(min(_e369, _e371), max(_e374, _e376));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e379 = i_7;
            i_7 = (_e379 + 1i);
        }
    }
    let _e381 = span_3;
    return _e381;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_6: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, offset_1: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_5: f32;
    var g_3: f32;
    var steps: i32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_41: f32;
    var param_136: f32;
    var param_137: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_2: vec2<f32>;
    var local_42: vec2<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: f32;
    var haze: f32;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: f32;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: f32;
    var param_147: f32;
    var param_148: vec2<i32>;
    var param_149: f32;
    var param_150: f32;
    var param_151: vec2<f32>;
    var param_152: vec4<f32>;
    var param_153: vec4<f32>;
    var span_4: vec2<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: f32;
    var param_157: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_43: f32;
    var enter_1: f32;
    var local_44: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_5: i32;
    var share_2: f32;
    var t_5: f32;
    var dt: f32;
    var within: bool;
    var local_45: f32;
    var p_15: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_46: f32;
    var param_158: vec3<f32>;
    var param_159: i32;
    var local_47: f32;
    var param_160: vec3<f32>;
    var param_161: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_4: i32;
    var density_1: f32;
    var param_162: i32;
    var param_163: vec3<f32>;
    var param_164: f32;
    var material: vec4<f32>;
    var sun_1: f32;
    var local_48: f32;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: f32;
    var param_170: vec4<f32>;
    var param_171: vec4<f32>;
    var light_1: vec3<f32>;
    var source_2: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: f32;
    var param_174: vec2<i32>;
    var param_175: vec3<f32>;
    var param_176: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: vec2<i32>;
    var param_182: f32;
    var param_183: f32;
    var param_184: vec2<f32>;
    var param_185: vec4<f32>;
    var param_186: vec4<f32>;
    var phi_4286_: bool;
    var phi_4318_: bool;
    var phi_4336_: bool;
    var phi_4348_: bool;
    var phi_4380_: bool;
    var phi_4634_: bool;
    var phi_4797_: bool;

    let _e283 = unnamed_1.fogData[0i][3u];
    time_5 = _e283;
    let _e287 = unnamed_1.fogData[3i][2u];
    g_3 = _e287;
    let _e291 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e291), 1i);
    let _e297 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e297);
    let _e302 = unnamed_1.fogData[6i][1u];
    let _e303 = (_e302 > 0f);
    phi_4286_ = _e303;
    if _e303 {
        let _e307 = unnamed_1.fogData[7i][3u];
        phi_4286_ = (_e307 > 0f);
    }
    let _e310 = phi_4286_;
    clouds_2 = _e310;
    let _e311 = (*l_3);
    let _e312 = (*l_3);
    if (dot(_e311, _e312) > 0f) {
        let _e318 = unnamed_1.fogData[4i][0u];
        local_41 = _e318;
    } else {
        local_41 = 0f;
    }
    let _e319 = local_41;
    let _e321 = (*ray_11);
    let _e322 = (*l_3);
    let _e324 = g_3;
    param_136 = _e324;
    param_137 = dot(_e321, _e322);
    let _e325 = phase_u0028_f1_u003b_f1_u003b((&param_136), (&param_137));
    sunPhase = ((3.1415927f * _e319) * _e325);
    let _e327 = sunPhase;
    let _e328 = (_e327 > 0f);
    phi_4318_ = _e328;
    if _e328 {
        let _e331 = unnamed_1.fogData[48i];
        phi_4318_ = any((_e331.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e336 = phi_4318_;
    sunlit = _e336;
    let _e340 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e340);
    let _e345 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e345);
    let _e350 = unnamed_1.fogData[4i][1u];
    let _e351 = (_e350 > 0f);
    phi_4336_ = _e351;
    if _e351 {
        let _e355 = unnamed.localLights[0i][0u];
        phi_4336_ = (_e355 > 0.5f);
    }
    let _e358 = phi_4336_;
    lamps = _e358;
    let _e359 = lamps;
    phi_4348_ = _e359;
    if _e359 {
        let _e363 = unnamed_1.fogData[2i][3u];
        let _e364 = rainHaze_1;
        let _e366 = snowHaze_1;
        phi_4348_ = (((_e363 + _e364) + _e366) > 0f);
    }
    let _e370 = phi_4348_;
    halos = _e370;
    let _e371 = rainHaze_1;
    let _e372 = snowHaze_1;
    if ((_e371 + _e372) > 0f) {
        let _e375 = (*eye_6);
        param_138 = _e375;
        let _e376 = (*ray_11);
        param_139 = _e376;
        let _e377 = (*limit_5);
        param_140 = _e377;
        let _e378 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_138), (&param_139), (&param_140));
        local_42 = _e378;
    } else {
        let _e379 = (*limit_5);
        local_42 = vec2<f32>(_e379, 0f);
    }
    let _e381 = local_42;
    cover_2 = _e381;
    let _e382 = sunlit;
    let _e384 = volumes_1;
    let _e386 = (!(_e382) && (_e384 == 0i));
    phi_4380_ = _e386;
    if _e386 {
        let _e388 = cover_2[1u];
        let _e390 = cover_2[0u];
        phi_4380_ = (_e388 <= _e390);
    }
    let _e393 = phi_4380_;
    if _e393 {
        let _e394 = rainHaze_1;
        let _e395 = snowHaze_1;
        haze = (_e394 + _e395);
        let _e397 = (*eye_6);
        param_141 = _e397;
        let _e398 = (*ray_11);
        param_142 = _e398;
        let _e399 = (*limit_5);
        param_143 = _e399;
        let _e400 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_141), (&param_142), (&param_143));
        let _e402 = haze;
        let _e403 = (*limit_5);
        (*transmittance) = exp((-(_e400) - (_e402 * _e403)));
        let _e409 = unnamed_1.fogData[2i];
        let _e413 = unnamed_1.fogData[5i];
        let _e416 = (*transmittance);
        (*scattered) = ((_e409.xyz * _e413.xyz) * (1f - _e416));
        let _e419 = halos;
        if _e419 {
            let _e420 = haze;
            let _e421 = (*limit_5);
            let _e424 = haze;
            let _e425 = (*limit_5);
            let _e428 = (*eye_6);
            param_144 = _e428;
            let _e429 = (*ray_11);
            param_145 = _e429;
            let _e430 = (*limit_5);
            param_146 = _e430;
            let _e431 = (*offset_1);
            param_147 = _e431;
            let _e432 = (*tile_4);
            param_148 = _e432;
            let _e433 = rainHaze_1;
            param_149 = _e433;
            let _e434 = snowHaze_1;
            param_150 = _e434;
            let _e435 = cover_2;
            param_151 = _e435;
            param_152 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e420 * _e421));
            param_153 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e424 * _e425));
            let _e436 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149), (&param_150), (&param_151), (&param_152), (&param_153));
            let _e437 = (*scattered);
            (*scattered) = (_e437 + _e436);
        }
        return;
    }
    let _e439 = (*eye_6);
    param_154 = _e439;
    let _e440 = (*ray_11);
    param_155 = _e440;
    let _e441 = (*limit_5);
    param_156 = _e441;
    let _e442 = volumes_1;
    param_157 = _e442;
    let _e443 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_154), (&param_155), (&param_156), (&param_157));
    span_4 = _e443;
    let _e444 = (*limit_5);
    let _e445 = steps;
    even = (_e444 / f32(_e445));
    let _e449 = span_4[1u];
    let _e451 = span_4[0u];
    crossed = max((_e449 - _e451), 0f);
    let _e454 = crossed;
    let _e455 = (*limit_5);
    let _e459 = crossed;
    let _e461 = crossed;
    let _e462 = even;
    extra = (((0.5f * (1f - (_e454 / _e455))) * _e459) / (_e461 + _e462));
    let _e465 = extra;
    let _e467 = (*limit_5);
    sparse = ((1f - _e465) / _e467);
    let _e469 = crossed;
    if (_e469 > 0f) {
        let _e471 = sparse;
        let _e472 = extra;
        let _e473 = crossed;
        local_43 = (_e471 + (_e472 / _e473));
    } else {
        let _e476 = sparse;
        local_43 = _e476;
    }
    let _e477 = local_43;
    dense = _e477;
    let _e478 = crossed;
    if (_e478 > 0f) {
        let _e481 = span_4[0u];
        let _e482 = sparse;
        local_44 = (_e481 * _e482);
    } else {
        local_44 = 2f;
    }
    let _e484 = local_44;
    enter_1 = _e484;
    let _e485 = enter_1;
    let _e486 = crossed;
    let _e487 = dense;
    leave = (_e485 + (_e486 * _e487));
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_5 = 0i;
    loop {
        let _e490 = k_5;
        if (_e490 < 256i) {
            let _e492 = k_5;
            let _e493 = steps;
            if (_e492 >= _e493) {
                break;
            }
            let _e495 = k_5;
            let _e497 = (*offset_1);
            let _e499 = steps;
            share_2 = ((f32(_e495) + _e497) / f32(_e499));
            let _e502 = share_2;
            let _e503 = sparse;
            t_5 = (_e502 / _e503);
            let _e505 = even;
            dt = _e505;
            let _e506 = extra;
            if (_e506 > 0f) {
                let _e508 = share_2;
                let _e509 = enter_1;
                let _e511 = share_2;
                let _e512 = leave;
                within = ((_e508 >= _e509) && (_e511 < _e512));
                let _e515 = share_2;
                let _e516 = enter_1;
                if (_e515 >= _e516) {
                    let _e518 = within;
                    if _e518 {
                        let _e520 = span_4[0u];
                        let _e521 = share_2;
                        let _e522 = enter_1;
                        let _e524 = dense;
                        local_45 = (_e520 + ((_e521 - _e522) / _e524));
                    } else {
                        let _e528 = span_4[1u];
                        let _e529 = share_2;
                        let _e530 = leave;
                        let _e532 = sparse;
                        local_45 = (_e528 + ((_e529 - _e530) / _e532));
                    }
                    let _e535 = local_45;
                    t_5 = _e535;
                }
                let _e536 = steps;
                let _e538 = within;
                let _e539 = dense;
                let _e540 = sparse;
                dt = (1f / (f32(_e536) * select(_e540, _e539, _e538)));
            }
            let _e544 = (*eye_6);
            let _e545 = (*ray_11);
            let _e546 = t_5;
            p_15 = (_e544 + (_e545 * _e546));
            let _e552 = unnamed_1.fogData[2i][3u];
            let _e556 = unnamed_1.fogData[3i][1u];
            let _e559 = p_15[1u];
            let _e563 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e552 * exp((-(_e556) * max((_e559 - _e563), 0f))));
            let _e569 = fog_1;
            base = _e569;
            let _e570 = t_5;
            let _e572 = cover_2[0u];
            let _e573 = (_e570 < _e572);
            phi_4634_ = _e573;
            if !(_e573) {
                let _e575 = t_5;
                let _e577 = cover_2[1u];
                phi_4634_ = (_e575 > _e577);
            }
            let _e580 = phi_4634_;
            open_1 = _e580;
            let _e581 = rainHaze_1;
            if (_e581 > 0f) {
                let _e583 = open_1;
                if _e583 {
                    let _e584 = rainHaze_1;
                    local_46 = _e584;
                } else {
                    let _e585 = rainHaze_1;
                    let _e586 = p_15;
                    param_158 = _e586;
                    param_159 = 0i;
                    let _e587 = airCover_u0028_vf3_u003b_i1_u003b((&param_158), (&param_159));
                    local_46 = (_e585 * (1f - _e587));
                }
                let _e590 = local_46;
                let _e591 = fog_1;
                fog_1 = (_e591 + _e590);
            }
            let _e593 = snowHaze_1;
            if (_e593 > 0f) {
                let _e595 = open_1;
                if _e595 {
                    let _e596 = snowHaze_1;
                    local_47 = _e596;
                } else {
                    let _e597 = snowHaze_1;
                    let _e598 = p_15;
                    param_160 = _e598;
                    param_161 = 1i;
                    let _e599 = airCover_u0028_vf3_u003b_i1_u003b((&param_160), (&param_161));
                    local_47 = (_e597 * (1f - _e599));
                }
                let _e602 = local_47;
                let _e603 = fog_1;
                fog_1 = (_e603 + _e602);
            }
            let _e605 = fog_1;
            extinction = _e605;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_4 = 0i;
            loop {
                let _e606 = v_4;
                if (_e606 < 8i) {
                    let _e608 = v_4;
                    let _e609 = volumes_1;
                    if (_e608 >= _e609) {
                        break;
                    }
                    let _e611 = v_4;
                    param_162 = _e611;
                    let _e612 = p_15;
                    param_163 = _e612;
                    let _e613 = time_5;
                    param_164 = _e613;
                    let _e614 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_162), (&param_163), (&param_164));
                    density_1 = _e614;
                    let _e615 = density_1;
                    if (_e615 <= 0f) {
                        continue;
                    }
                    let _e617 = v_4;
                    let _e623 = unnamed_1.fogData[((8i + (5i * _e617)) + 1i)];
                    material = _e623;
                    let _e624 = density_1;
                    let _e625 = extinction;
                    extinction = (_e625 + _e624);
                    let _e627 = material;
                    let _e629 = density_1;
                    let _e631 = smoke;
                    smoke = (_e631 + (_e627.xyz * _e629));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e633 = v_4;
                    v_4 = (_e633 + 1i);
                }
            }
            let _e635 = extinction;
            if (_e635 <= 0.0000001f) {
                continue;
            }
            let _e637 = sunlit;
            if _e637 {
                let _e638 = p_15;
                param_165 = _e638;
                let _e639 = sunShadow_u0028_vf3_u003b((&param_165));
                local_48 = _e639;
            } else {
                local_48 = 0f;
            }
            let _e640 = local_48;
            sun_1 = _e640;
            let _e641 = sun_1;
            if (_e641 > 0f) {
                let _e643 = p_15;
                param_166 = _e643;
                let _e644 = smokeSun_u0028_vf3_u003b((&param_166));
                let _e645 = sun_1;
                sun_1 = (_e645 * _e644);
            }
            let _e647 = clouds_2;
            let _e648 = sun_1;
            if (_e647 && (_e648 > 0f)) {
                let _e651 = p_15;
                param_167 = _e651;
                let _e652 = (*l_3);
                param_168 = _e652;
                let _e653 = time_5;
                param_169 = _e653;
                let _e656 = unnamed_1.fogData[6i];
                param_170 = _e656;
                let _e659 = unnamed_1.fogData[7i];
                param_171 = _e659;
                let _e660 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171));
                let _e661 = sun_1;
                sun_1 = (_e661 * _e660);
            }
            let _e663 = sunPhase;
            let _e664 = sun_1;
            let _e668 = unnamed_1.fogData[48i];
            let _e673 = unnamed_1.fogData[5i];
            light_1 = ((_e668.xyz * (_e663 * _e664)) + _e673.xyz);
            let _e678 = unnamed_1.fogData[2i];
            let _e680 = fog_1;
            let _e682 = smoke;
            let _e684 = light_1;
            source_2 = (((_e678.xyz * _e680) + _e682) * _e684);
            let _e686 = lamps;
            phi_4797_ = _e686;
            if _e686 {
                let _e687 = smoke;
                phi_4797_ = any((_e687 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e691 = phi_4797_;
            if _e691 {
                let _e692 = smoke;
                let _e696 = unnamed_1.fogData[4i][1u];
                let _e698 = p_15;
                param_172 = _e698;
                let _e699 = t_5;
                param_173 = _e699;
                let _e700 = (*tile_4);
                param_174 = _e700;
                let _e701 = (*ray_11);
                param_175 = _e701;
                let _e702 = g_3;
                param_176 = _e702;
                let _e703 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
                let _e705 = source_2;
                source_2 = (_e705 + ((_e692 * _e696) * _e703));
            }
            let _e707 = extinction;
            let _e709 = dt;
            fade = exp((-(_e707) * _e709));
            let _e712 = (*transmittance);
            let _e713 = source_2;
            let _e715 = fade;
            let _e718 = extinction;
            let _e721 = (*scattered);
            (*scattered) = (_e721 + (((_e713 * _e712) * (1f - _e715)) / vec3(_e718)));
            let _e723 = fade;
            let _e724 = (*transmittance);
            (*transmittance) = (_e724 * _e723);
            let _e726 = extinction;
            let _e727 = base;
            let _e729 = dt;
            let _e731 = thicker_1;
            thicker_1 = (_e731 + ((_e726 - _e727) * _e729));
            let _e733 = t_5;
            let _e734 = dt;
            passed = vec4((_e733 + (0.5f * _e734)));
            let _e738 = early_1;
            let _e739 = thicker_1;
            let _e741 = (*limit_5);
            let _e743 = passed;
            early_1 = select(_e738, vec4(_e739), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e741) >= _e743));
            let _e746 = late_1;
            let _e747 = thicker_1;
            let _e749 = (*limit_5);
            let _e751 = passed;
            late_1 = select(_e746, vec4(_e747), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e749) >= _e751));
            continue;
        } else {
            break;
        }
        continuing {
            let _e754 = k_5;
            k_5 = (_e754 + 1i);
        }
    }
    let _e756 = halos;
    if _e756 {
        let _e757 = (*eye_6);
        param_177 = _e757;
        let _e758 = (*ray_11);
        param_178 = _e758;
        let _e759 = (*limit_5);
        param_179 = _e759;
        let _e760 = (*offset_1);
        param_180 = _e760;
        let _e761 = (*tile_4);
        param_181 = _e761;
        let _e762 = rainHaze_1;
        param_182 = _e762;
        let _e763 = snowHaze_1;
        param_183 = _e763;
        let _e764 = cover_2;
        param_184 = _e764;
        let _e765 = early_1;
        param_185 = _e765;
        let _e766 = late_1;
        param_186 = _e766;
        let _e767 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_177), (&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185), (&param_186));
        let _e768 = (*scattered);
        (*scattered) = (_e768 + _e767);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_7: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_5: i32;
    var a_9: vec2<f32>;
    var param_187: i32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: f32;
    var b_4: vec2<f32>;
    var param_191: i32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: f32;
    var phi_5040_: bool;
    var phi_5057_: bool;

    let _e189 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e189);
    v_5 = 0i;
    loop {
        let _e191 = v_5;
        if (_e191 < 8i) {
            let _e193 = v_5;
            let _e194 = volumes_2;
            if (_e193 >= _e194) {
                break;
            }
            let _e196 = v_5;
            let _e203 = unnamed_1.fogData[((8i + (5i * _e196)) + 4i)][0u];
            if (_e203 <= 0f) {
                continue;
            }
            let _e205 = v_5;
            param_187 = _e205;
            let _e206 = (*eye_7);
            param_188 = _e206;
            let _e207 = (*ray_12);
            param_189 = _e207;
            let _e208 = (*limit_6);
            param_190 = _e208;
            let _e209 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_187), (&param_188), (&param_189), (&param_190));
            a_9 = _e209;
            let _e210 = v_5;
            param_191 = _e210;
            let _e211 = (*eye_7);
            param_192 = _e211;
            let _e212 = (*other);
            param_193 = _e212.xyz;
            let _e215 = (*other)[3u];
            param_194 = _e215;
            let _e216 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_191), (&param_192), (&param_193), (&param_194));
            b_4 = _e216;
            let _e218 = a_9[1u];
            let _e220 = a_9[0u];
            let _e221 = (_e218 <= _e220);
            phi_5040_ = _e221;
            if _e221 {
                let _e223 = b_4[1u];
                let _e225 = b_4[0u];
                phi_5040_ = (_e223 <= _e225);
            }
            let _e228 = phi_5040_;
            if _e228 {
                continue;
            }
            let _e230 = a_9[1u];
            let _e232 = a_9[0u];
            let _e233 = (_e230 <= _e232);
            phi_5057_ = _e233;
            if !(_e233) {
                let _e236 = b_4[1u];
                let _e238 = b_4[0u];
                phi_5057_ = (_e236 <= _e238);
            }
            let _e241 = phi_5057_;
            if _e241 {
                return false;
            }
            let _e243 = a_9[0u];
            let _e245 = b_4[0u];
            let _e249 = a_9[1u];
            let _e251 = b_4[1u];
            let _e255 = v_5;
            let _e262 = unnamed_1.fogData[((8i + (5i * _e255)) + 1i)][3u];
            if ((max(abs((_e243 - _e245)), abs((_e249 - _e251))) * _e262) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e265 = v_5;
            v_5 = (_e265 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_1: ptr<function, f32>) -> f32 {
    var low_1: f32;
    var sum_3: f32;
    var volumes_3: i32;
    var v_6: i32;
    var part_3: vec2<f32>;
    var param_195: i32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: f32;
    var sphere_1: vec4<f32>;
    var local_49: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_3: f32;
    var reach_1: f32;
    var depth_3: f32;
    var phi_5242_: bool;

    let _e191 = (*eye_8)[1u];
    let _e193 = (*ray_13)[1u];
    let _e194 = (*near_1);
    let _e198 = (*eye_8)[1u];
    let _e200 = (*ray_13)[1u];
    let _e201 = (*far_1);
    low_1 = min((_e191 + (_e193 * _e194)), (_e198 + (_e200 * _e201)));
    let _e208 = unnamed_1.fogData[2i][3u];
    let _e212 = unnamed_1.fogData[3i][1u];
    let _e214 = low_1;
    let _e218 = unnamed_1.fogData[3i][0u];
    let _e227 = unnamed.weatherData[0i][3u];
    let _e233 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e208 * exp((-(_e212) * max((_e214 - _e218), 0f)))) + (0.012f * _e227)) + (0.03f * _e233));
    let _e239 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e239);
    v_6 = 0i;
    loop {
        let _e241 = v_6;
        if (_e241 < 8i) {
            let _e243 = v_6;
            let _e244 = volumes_3;
            if (_e243 >= _e244) {
                break;
            }
            let _e246 = v_6;
            let _e253 = unnamed_1.fogData[((8i + (5i * _e246)) + 4i)][0u];
            if (_e253 > 0f) {
                let _e255 = v_6;
                param_195 = _e255;
                let _e256 = (*eye_8);
                param_196 = _e256;
                let _e257 = (*ray_13);
                param_197 = _e257;
                let _e258 = (*far_1);
                param_198 = _e258;
                let _e259 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_195), (&param_196), (&param_197), (&param_198));
                part_3 = _e259;
                let _e261 = part_3[1u];
                let _e263 = part_3[0u];
                let _e264 = (*near_1);
                if (_e261 > max(_e263, _e264)) {
                    let _e267 = v_6;
                    let _e274 = unnamed_1.fogData[((8i + (5i * _e267)) + 1i)][3u];
                    let _e276 = sum_3;
                    sum_3 = (_e276 + (1.7f * _e274));
                }
                continue;
            }
            let _e278 = v_6;
            let _e284 = unnamed_1.fogData[((8i + (5i * _e278)) + 0i)];
            sphere_1 = _e284;
            let _e285 = sphere_1;
            let _e287 = (*eye_8);
            local_49 = (_e285.xyz - _e287);
            let _e289 = local_49;
            let _e290 = (*ray_13);
            middle_1 = dot(_e289, _e290);
            let _e293 = sphere_1[3u];
            let _e295 = sphere_1[3u];
            r2_3 = (_e293 * _e295);
            let _e297 = r2_3;
            let _e298 = local_49;
            let _e299 = local_49;
            let _e301 = middle_1;
            let _e302 = middle_1;
            inside_3 = (_e297 - (dot(_e298, _e299) - (_e301 * _e302)));
            let _e306 = inside_3;
            if (_e306 <= 0f) {
                continue;
            }
            let _e308 = inside_3;
            reach_1 = sqrt(_e308);
            let _e310 = inside_3;
            let _e311 = r2_3;
            depth_3 = (_e310 / _e311);
            let _e313 = middle_1;
            let _e314 = reach_1;
            let _e316 = (*far_1);
            let _e317 = ((_e313 - _e314) < _e316);
            phi_5242_ = _e317;
            if _e317 {
                let _e318 = middle_1;
                let _e319 = reach_1;
                let _e321 = (*near_1);
                phi_5242_ = ((_e318 + _e319) > _e321);
            }
            let _e324 = phi_5242_;
            if _e324 {
                let _e325 = depth_3;
                let _e327 = depth_3;
                let _e329 = v_6;
                let _e336 = unnamed_1.fogData[((8i + (5i * _e329)) + 1i)][3u];
                let _e338 = sum_3;
                sum_3 = (_e338 + (((1.7f * _e325) * _e327) * _e336));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e340 = v_6;
            v_6 = (_e340 + 1i);
        }
    }
    let _e342 = sum_3;
    return _e342;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_2: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e173 = (*position_1);
    let _e174 = (*size_2);
    ndc = (((_e173 / vec2<f32>(_e174)) * 2f) - vec2(1f));
    let _e181 = ndc[1u];
    ndc[1u] = -(_e181);
    let _e184 = ndc;
    return _e184;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_7: ptr<function, vec2<i32>>, size_3: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_4: vec2<i32>;
    var hit: vec4<f32>;
    var param_199: vec2<f32>;
    var param_200: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_50: vec4<f32>;

    let _e179 = (*at_7);
    texel_4 = (vec2(2i) * _e179);
    let _e184 = unnamed_1.fogMatrices[0i];
    let _e185 = texel_4;
    param_199 = (vec2<f32>(_e185) + vec2(1f));
    let _e189 = (*size_3);
    param_200 = _e189;
    let _e190 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_199), (&param_200));
    let _e191 = texel_4;
    let _e192 = textureLoad(sceneDepthTexture, _e191, 0i);
    hit = (_e184 * vec4<f32>(_e190.x, _e190.y, _e192.x, 1f));
    let _e198 = hit;
    let _e201 = hit[3u];
    let _e206 = unnamed_1.fogData[0i];
    path = ((_e198.xyz / vec3(_e201)) - _e206.xyz);
    let _e209 = path;
    dist_1 = length(_e209);
    let _e211 = dist_1;
    let _e213 = dist_1;
    if ((_e211 > 0.00001f) && (_e213 < 1000000000000000000000000000000f)) {
        let _e216 = path;
        let _e217 = dist_1;
        let _e219 = (_e216 / vec3(_e217));
        let _e220 = dist_1;
        let _e224 = unnamed_1.fogData[3i][3u];
        local_50 = vec4<f32>(_e219.x, _e219.y, _e219.z, min(_e220, _e224));
    } else {
        local_50 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e230 = local_50;
    return _e230;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_5: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>, eye_9: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_1: vec2<i32>;
    var first_5: vec2<i32>;
    var f_4: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below_1: vec2<i32>;
    var a_10: vec4<f32>;
    var param_201: vec2<i32>;
    var param_202: vec2<i32>;
    var b_5: vec4<f32>;
    var param_203: vec2<i32>;
    var param_204: vec2<i32>;
    var c_5: vec4<f32>;
    var param_205: vec2<i32>;
    var param_206: vec2<i32>;
    var d_1: vec4<f32>;
    var param_207: vec2<i32>;
    var param_208: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_2: f32;
    var density_2: f32;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: f32;
    var param_212: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var param_216: vec4<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: f32;
    var param_220: vec4<f32>;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: f32;
    var param_224: vec4<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: f32;
    var param_228: vec4<f32>;
    var sum_4: f32;
    var phi_5419_: bool;

    let _e220 = (*size_4);
    last_1 = ((_e220 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e226 = (*texel_5);
    first_5 = ((_e226 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e232 = (*texel_5);
    f_4 = (vec2(0.75f) - (vec2<f32>((_e232 & vec2(1i))) * 0.5f));
    let _e240 = f_4[0u];
    let _e243 = f_4[1u];
    let _e247 = f_4[0u];
    let _e249 = f_4[1u];
    let _e253 = f_4[0u];
    let _e256 = f_4[1u];
    let _e259 = f_4[0u];
    let _e261 = f_4[1u];
    weights = vec4<f32>(((1f - _e240) * (1f - _e243)), (_e247 * (1f - _e249)), ((1f - _e253) * _e256), (_e259 * _e261));
    let _e264 = first_5;
    let _e267 = last_1;
    across_1 = min((_e264 + vec2(1i)), _e267);
    let _e269 = first_5;
    first_5 = max(_e269, vec2<i32>(0i, 0i));
    let _e272 = across_1[0u];
    let _e274 = first_5[1u];
    right = vec2<i32>(_e272, _e274);
    let _e277 = first_5[0u];
    let _e279 = across_1[1u];
    below_1 = vec2<i32>(_e277, _e279);
    let _e281 = first_5;
    param_201 = _e281;
    let _e282 = (*size_4);
    param_202 = _e282;
    let _e283 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_201), (&param_202));
    a_10 = _e283;
    let _e284 = right;
    param_203 = _e284;
    let _e285 = (*size_4);
    param_204 = _e285;
    let _e286 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_203), (&param_204));
    b_5 = _e286;
    let _e287 = below_1;
    param_205 = _e287;
    let _e288 = (*size_4);
    param_206 = _e288;
    let _e289 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_205), (&param_206));
    c_5 = _e289;
    let _e290 = across_1;
    param_207 = _e290;
    let _e291 = (*size_4);
    param_208 = _e291;
    let _e292 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_207), (&param_208));
    d_1 = _e292;
    let _e294 = a_10[3u];
    let _e296 = b_5[3u];
    let _e298 = c_5[3u];
    let _e300 = d_1[3u];
    ends = vec4<f32>(_e294, _e296, _e298, _e300);
    let _e302 = (*limit_7);
    let _e304 = ends[0u];
    let _e306 = ends[1u];
    let _e309 = ends[2u];
    let _e311 = ends[3u];
    near_2 = min(_e302, min(min(_e304, _e306), min(_e309, _e311)));
    let _e315 = (*limit_7);
    let _e317 = ends[0u];
    let _e319 = ends[1u];
    let _e322 = ends[2u];
    let _e324 = ends[3u];
    far_2 = max(_e315, max(max(_e317, _e319), max(_e322, _e324)));
    let _e328 = (*eye_9);
    param_209 = _e328;
    let _e329 = (*ray_14);
    param_210 = _e329;
    let _e330 = near_2;
    param_211 = _e330;
    let _e331 = far_2;
    param_212 = _e331;
    let _e332 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_209), (&param_210), (&param_211), (&param_212));
    density_2 = _e332;
    let _e333 = far_2;
    let _e334 = near_2;
    let _e336 = density_2;
    let _e338 = (((_e333 - _e334) * _e336) > 0.25f);
    phi_5419_ = _e338;
    if !(_e338) {
        let _e340 = weights;
        let _e341 = ends;
        let _e343 = (*limit_7);
        let _e346 = density_2;
        phi_5419_ = ((abs((dot(_e340, _e341) - _e343)) * _e346) > 0.02f);
    }
    let _e350 = phi_5419_;
    if _e350 {
        let _e351 = ends;
        let _e352 = (*limit_7);
        let _e356 = density_2;
        let _e360 = weights;
        weights = (_e360 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e351 - vec4(_e352))) * _e356) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e365 = unnamed_1.fogData[5i][3u];
    if (_e365 > 0f) {
        let _e367 = (*eye_9);
        param_213 = _e367;
        let _e368 = (*ray_14);
        param_214 = _e368;
        let _e369 = (*limit_7);
        param_215 = _e369;
        let _e370 = a_10;
        param_216 = _e370;
        let _e371 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_213), (&param_214), (&param_215), (&param_216));
        let _e373 = (*eye_9);
        param_217 = _e373;
        let _e374 = (*ray_14);
        param_218 = _e374;
        let _e375 = (*limit_7);
        param_219 = _e375;
        let _e376 = b_5;
        param_220 = _e376;
        let _e377 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_217), (&param_218), (&param_219), (&param_220));
        let _e379 = (*eye_9);
        param_221 = _e379;
        let _e380 = (*ray_14);
        param_222 = _e380;
        let _e381 = (*limit_7);
        param_223 = _e381;
        let _e382 = c_5;
        param_224 = _e382;
        let _e383 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_221), (&param_222), (&param_223), (&param_224));
        let _e385 = (*eye_9);
        param_225 = _e385;
        let _e386 = (*ray_14);
        param_226 = _e386;
        let _e387 = (*limit_7);
        param_227 = _e387;
        let _e388 = d_1;
        param_228 = _e388;
        let _e389 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_225), (&param_226), (&param_227), (&param_228));
        let _e392 = weights;
        weights = (_e392 * vec4<f32>(select(0f, 1f, _e371), select(0f, 1f, _e377), select(0f, 1f, _e383), select(0f, 1f, _e389)));
    }
    let _e394 = weights;
    sum_4 = dot(_e394, vec4<f32>(1f, 1f, 1f, 1f));
    let _e396 = sum_4;
    if (_e396 <= 0f) {
        return false;
    }
    let _e399 = weights[0u];
    let _e400 = first_5;
    let _e401 = textureLoad(marchedTexture, _e400, 0i);
    let _e404 = weights[1u];
    let _e405 = right;
    let _e406 = textureLoad(marchedTexture, _e405, 0i);
    let _e410 = weights[2u];
    let _e411 = below_1;
    let _e412 = textureLoad(marchedTexture, _e411, 0i);
    let _e416 = weights[3u];
    let _e417 = across_1;
    let _e418 = textureLoad(marchedTexture, _e417, 0i);
    let _e421 = sum_4;
    (*fog_2) = (((((_e401 * _e399) + (_e406 * _e404)) + (_e412 * _e410)) + (_e418 * _e416)) / vec4(_e421));
    return true;
}

fn dither_u0028_vf2_u003b(p_16: ptr<function, vec2<f32>>) -> f32 {
    let _e171 = (*p_16);
    return fract((52.982918f * fract(dot(_e171, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_51: vec3<f32>;

    let _e174 = (*v_7);
    let _e175 = (*v_7);
    length2_ = dot(_e174, _e175);
    let _e177 = length2_;
    if (_e177 > 0.00000000000000000001f) {
        let _e179 = (*v_7);
        let _e180 = length2_;
        local_51 = (_e179 * inverseSqrt(_e180));
    } else {
        let _e183 = (*fallback);
        local_51 = _e183;
    }
    let _e184 = local_51;
    return _e184;
}

fn main_1() {
    var size_5: vec2<i32>;
    var texel_6: vec2<i32>;
    var local_52: vec2<i32>;
    var position_2: vec2<f32>;
    var local_53: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_229: vec2<f32>;
    var param_230: vec2<i32>;
    var d_2: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_10: vec3<f32>;
    var l_4: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var sunScale: f32;
    var local_54: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_15: vec3<f32>;
    var time_6: f32;
    var limit_8: f32;
    var steps_1: i32;
    var rows_1: vec2<f32>;
    var local_55: i32;
    var offset_2: f32;
    var param_233: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_234: vec2<i32>;
    var param_235: vec2<i32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: f32;
    var param_239: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: f32;
    var param_244: f32;
    var param_245: vec2<i32>;
    var param_246: vec3<f32>;
    var param_247: f32;
    var clearing_1: f32;
    var lo_3: f32;
    var hi_3: f32;
    var start_1: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_248: f32;
    var param_249: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_6: i32;
    var p_17: vec3<f32>;
    var h_4: f32;
    var cover_3: f32;
    var param_250: vec2<f32>;
    var param_251: f32;
    var param_252: vec4<f32>;
    var param_253: vec4<f32>;
    var density_3: f32;
    var param_254: f32;
    var above_1: f32;
    var sunlit_1: f32;
    var light_2: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: f32;
    var param_258: f32;
    var param_259: vec3<f32>;
    var param_260: vec2<i32>;
    var param_261: bool;
    var param_262: f32;
    var param_263: f32;
    var param_264: f32;
    var param_265: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_56: vec3<f32>;
    var param_266: vec3<f32>;
    var added: vec3<f32>;
    var param_267: vec3<f32>;
    var veil: f32;
    var phi_5653_: bool;
    var phi_5738_: bool;
    var phi_5759_: bool;
    var phi_5813_: bool;

    let _e266 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<i32>(_e266);
    let _e271 = unnamed_1.fogData[48i][3u];
    if (i32(_e271) == 1i) {
        let _e274 = gl_FragCoord_1;
        local_52 = (vec2(2i) * vec2<i32>(_e274.xy));
    } else {
        let _e279 = gl_FragCoord_1;
        local_52 = vec2<i32>(_e279.xy);
    }
    let _e282 = local_52;
    let _e283 = size_5;
    texel_6 = min(_e282, (_e283 - vec2(1i)));
    let _e290 = unnamed_1.fogData[48i][3u];
    if (i32(_e290) == 1i) {
        let _e293 = texel_6;
        local_53 = (vec2<f32>(_e293) + vec2(1f));
    } else {
        let _e297 = gl_FragCoord_1;
        local_53 = _e297.xy;
    }
    let _e299 = local_53;
    position_2 = _e299;
    let _e300 = position_2;
    param_229 = _e300;
    let _e301 = size_5;
    param_230 = _e301;
    let _e302 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_229), (&param_230));
    ndc_1 = _e302;
    let _e303 = texel_6;
    let _e304 = textureLoad(sceneDepthTexture, _e303, 0i);
    d_2 = _e304.x;
    let _e306 = d_2;
    sky_1 = (_e306 >= 0.9999998f);
    let _e310 = unnamed_1.fogMatrices[0i];
    let _e311 = ndc_1;
    let _e312 = d_2;
    hit_1 = (_e310 * vec4<f32>(_e311.x, _e311.y, _e312, 1f));
    let _e319 = unnamed_1.fogData[0i];
    eye_10 = _e319.xyz;
    let _e323 = unnamed_1.fogData[1i];
    param_231 = _e323.xyz;
    param_232 = vec3<f32>(0f, 0f, 0f);
    let _e325 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_231), (&param_232));
    l_4 = _e325;
    let _e326 = l_4;
    let _e327 = l_4;
    if (dot(_e326, _e327) > 0f) {
        let _e333 = unnamed_1.fogData[4i][0u];
        local_54 = _e333;
    } else {
        local_54 = 0f;
    }
    let _e334 = local_54;
    sunScale = _e334;
    let _e335 = hit_1;
    let _e338 = hit_1[3u];
    let _e341 = eye_10;
    path_1 = ((_e335.xyz / vec3(_e338)) - _e341);
    let _e343 = path_1;
    dist_2 = length(_e343);
    let _e345 = dist_2;
    let _e347 = !((_e345 > 0.00001f));
    phi_5653_ = _e347;
    if !(_e347) {
        let _e349 = dist_2;
        phi_5653_ = !((_e349 < 1000000000000000000000000000000f));
    }
    let _e353 = phi_5653_;
    if _e353 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e354 = path_1;
    let _e355 = dist_2;
    ray_15 = (_e354 / vec3(_e355));
    let _e361 = unnamed_1.fogData[0i][3u];
    time_6 = _e361;
    let _e362 = dist_2;
    let _e366 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e362, _e366);
    let _e371 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e371), 1i);
    let _e374 = gl_FragCoord_1;
    rows_1 = _e374.xy;
    let _e379 = unnamed_1.fogData[48i][3u];
    if (i32(_e379) == 1i) {
        let _e383 = size_5[1u];
        local_55 = ((_e383 + 1i) / 2i);
    } else {
        let _e387 = size_5[1u];
        local_55 = _e387;
    }
    let _e388 = local_55;
    let _e391 = rows_1[1u];
    rows_1[1u] = (f32(_e388) - _e391);
    let _e394 = rows_1;
    param_233 = _e394;
    let _e395 = dither_u0028_vf2_u003b((&param_233));
    let _e399 = unnamed_1.fogData[48i][3u];
    offset_2 = fract((_e395 + fract(_e399)));
    let _e405 = unnamed.localLights[1i];
    grid_2 = _e405;
    let _e406 = ndc_1;
    let _e410 = grid_2;
    let _e414 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e406 * 0.5f) + vec2(0.5f)) * _e410.xy)), vec2<f32>(0f, 0f), max((_e414.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e424 = unnamed_1.fogData[6i][1u];
    let _e425 = (_e424 > 0f);
    phi_5738_ = _e425;
    if _e425 {
        let _e429 = unnamed_1.fogData[7i][3u];
        phi_5738_ = (_e429 > 0f);
    }
    let _e432 = phi_5738_;
    clouds_3 = _e432;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e436 = unnamed_1.fogData[48i][3u];
    let _e438 = (i32(_e436) == 2i);
    phi_5759_ = _e438;
    if _e438 {
        let _e439 = texel_6;
        param_234 = _e439;
        let _e440 = size_5;
        param_235 = _e440;
        let _e441 = eye_10;
        param_236 = _e441;
        let _e442 = ray_15;
        param_237 = _e442;
        let _e443 = limit_8;
        param_238 = _e443;
        let _e444 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_234), (&param_235), (&param_236), (&param_237), (&param_238), (&param_239));
        let _e445 = param_239;
        blended = _e445;
        phi_5759_ = _e444;
    }
    let _e447 = phi_5759_;
    if _e447 {
        let _e448 = blended;
        scattered_1 = _e448.xyz;
        let _e451 = blended[3u];
        transmittance_1 = _e451;
    } else {
        let _e452 = eye_10;
        param_240 = _e452;
        let _e453 = ray_15;
        param_241 = _e453;
        let _e454 = l_4;
        param_242 = _e454;
        let _e455 = limit_8;
        param_243 = _e455;
        let _e456 = offset_2;
        param_244 = _e456;
        let _e457 = tile_5;
        param_245 = _e457;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
        let _e458 = param_246;
        scattered_1 = _e458;
        let _e459 = param_247;
        transmittance_1 = _e459;
    }
    let _e463 = unnamed_1.fogData[48i][3u];
    if (i32(_e463) == 1i) {
        let _e466 = scattered_1;
        let _e469 = clamp(_e466, vec3(0f), vec3(65504f));
        let _e470 = transmittance_1;
        pixel = vec4<f32>(_e469.x, _e469.y, _e469.z, _e470);
        return;
    }
    let _e475 = transmittance_1;
    clearing_1 = _e475;
    let _e476 = sky_1;
    let _e477 = clouds_3;
    let _e478 = (_e476 && _e477);
    phi_5813_ = _e478;
    if _e478 {
        let _e480 = ray_15[1u];
        phi_5813_ = (_e480 > 0.01f);
    }
    let _e483 = phi_5813_;
    if _e483 {
        let _e487 = unnamed_1.fogData[6i][0u];
        let _e489 = eye_10[1u];
        let _e492 = ray_15[1u];
        lo_3 = ((_e487 - _e489) / _e492);
        let _e497 = unnamed_1.fogData[6i][0u];
        let _e501 = unnamed_1.fogData[6i][1u];
        let _e504 = eye_10[1u];
        let _e507 = ray_15[1u];
        hi_3 = (((_e497 + _e501) - _e504) / _e507);
        let _e509 = lo_3;
        let _e510 = hi_3;
        start_1 = max(min(_e509, _e510), 0f);
        let _e513 = lo_3;
        let _e514 = hi_3;
        let _e516 = start_1;
        let _e520 = unnamed_1.fogData[6i][1u];
        let _e523 = ray_15[1u];
        end = min(max(_e513, _e514), (_e516 + ((4f * _e520) / max(_e523, 0.2f))));
        let _e529 = ray_15[1u];
        horizon = smoothstep(0.01f, 0.12f, _e529);
        let _e531 = end;
        let _e532 = start_1;
        let _e534 = horizon;
        if ((_e531 > _e532) && (_e534 > 0f)) {
            let _e537 = steps_1;
            cloudSteps = max((_e537 / 2i), 4i);
            let _e540 = end;
            let _e541 = start_1;
            let _e543 = cloudSteps;
            ct = ((_e540 - _e541) / f32(_e543));
            let _e546 = sunScale;
            let _e548 = ray_15;
            let _e549 = l_4;
            param_248 = 0.5f;
            param_249 = dot(_e548, _e549);
            let _e551 = phase_u0028_f1_u003b_f1_u003b((&param_248), (&param_249));
            cloudPhase = ((3.1415927f * _e546) * (0.12f + _e551));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_6 = 0i;
            loop {
                let _e554 = k_6;
                if (_e554 < 128i) {
                    let _e556 = k_6;
                    let _e557 = cloudSteps;
                    if (_e556 >= _e557) {
                        break;
                    }
                    let _e559 = eye_10;
                    let _e560 = ray_15;
                    let _e561 = start_1;
                    let _e562 = k_6;
                    let _e564 = offset_2;
                    let _e566 = ct;
                    p_17 = (_e559 + (_e560 * (_e561 + ((f32(_e562) + _e564) * _e566))));
                    let _e572 = p_17[1u];
                    let _e576 = unnamed_1.fogData[6i][0u];
                    let _e581 = unnamed_1.fogData[6i][1u];
                    h_4 = ((_e572 - _e576) / _e581);
                    let _e583 = p_17;
                    param_250 = _e583.xz;
                    let _e585 = time_6;
                    param_251 = _e585;
                    let _e588 = unnamed_1.fogData[6i];
                    param_252 = _e588;
                    let _e591 = unnamed_1.fogData[7i];
                    param_253 = _e591;
                    let _e592 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_250), (&param_251), (&param_252), (&param_253));
                    cover_3 = _e592;
                    let _e593 = horizon;
                    let _e594 = cover_3;
                    let _e596 = h_4;
                    param_254 = _e596;
                    let _e597 = cloudProfile_u0028_f1_u003b((&param_254));
                    let _e602 = unnamed_1.fogData[6i][3u];
                    density_3 = (((_e593 * _e594) * _e597) * _e602);
                    let _e604 = density_3;
                    if (_e604 <= 0.0000001f) {
                        continue;
                    }
                    let _e606 = cover_3;
                    let _e610 = unnamed_1.fogData[6i][3u];
                    let _e615 = unnamed_1.fogData[6i][1u];
                    let _e617 = h_4;
                    let _e623 = l_4[1u];
                    above_1 = (((((_e606 * _e610) * _e615) * max((1f - _e617), 0f)) * 0.6f) / max(_e623, 0.05f));
                    let _e626 = above_1;
                    let _e629 = above_1;
                    let _e635 = l_4[1u];
                    sunlit_1 = (max(exp(-(_e626)), (0.3f * exp((-0.25f * _e629)))) * step(0f, _e635));
                    let _e638 = cloudPhase;
                    let _e639 = sunlit_1;
                    let _e643 = unnamed_1.fogData[48i];
                    let _e648 = unnamed_1.fogData[5i];
                    light_2 = ((_e643.xyz * (_e638 * _e639)) + (_e648.xyz * 3f));
                    let _e652 = density_3;
                    let _e654 = ct;
                    s = exp((-(_e652) * _e654));
                    let _e657 = cloudTransmittance;
                    let _e658 = light_2;
                    let _e660 = s;
                    let _e663 = cloudLight;
                    cloudLight = (_e663 + ((_e658 * _e657) * (1f - _e660)));
                    let _e665 = s;
                    let _e666 = cloudTransmittance;
                    cloudTransmittance = (_e666 * _e665);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e668 = k_6;
                    k_6 = (_e668 + 1i);
                }
            }
            let _e670 = transmittance_1;
            let _e671 = cloudLight;
            let _e673 = scattered_1;
            scattered_1 = (_e673 + (_e671 * _e670));
            let _e675 = cloudTransmittance;
            let _e676 = transmittance_1;
            transmittance_1 = (_e676 * _e675);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e681 = unnamed.weatherData[21i][0u];
    let _e685 = unnamed.weatherData[21i][1u];
    if ((_e681 + _e685) > 0f) {
        let _e691 = unnamed_1.fogMatrices[0i][0];
        let _e696 = size_5[0u];
        let _e699 = hit_1[3u];
        let _e701 = dist_2;
        pixelAngle_1 = ((2f * length(_e691.xyz)) / (f32(_e696) * max((abs(_e699) * _e701), 0.00000000000000000001f)));
        let _e706 = eye_10;
        param_255 = _e706;
        let _e707 = ray_15;
        param_256 = _e707;
        let _e708 = dist_2;
        param_257 = _e708;
        let _e709 = time_6;
        param_258 = _e709;
        let _e710 = l_4;
        param_259 = _e710;
        let _e711 = tile_5;
        param_260 = _e711;
        let _e712 = clouds_3;
        param_261 = _e712;
        let _e713 = clearing_1;
        param_262 = _e713;
        let _e714 = limit_8;
        param_263 = _e714;
        let _e715 = pixelAngle_1;
        param_264 = _e715;
        let _e716 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262), (&param_263), (&param_264), (&param_265));
        let _e717 = param_265;
        glow_1 = _e717;
        flakes = _e716;
        let _e718 = scattered_1;
        let _e720 = flakes[3u];
        let _e723 = flakes;
        scattered_1 = ((_e718 * (1f - _e720)) + _e723.xyz);
        let _e727 = flakes[3u];
        let _e729 = transmittance_1;
        transmittance_1 = (_e729 * (1f - _e727));
        let _e734 = unnamed_1.fogData[1i][3u];
        let _e735 = glow_1;
        glow_1 = (_e735 * _e734);
    }
    let _e737 = scattered_1;
    let _e741 = unnamed_1.fogData[1i][3u];
    radiance = (_e737 * _e741);
    let _e746 = unnamed_1.fogData[4i][3u];
    if (_e746 > 0.5f) {
        let _e748 = radiance;
        let _e749 = glow_1;
        let _e753 = clamp((_e748 + _e749), vec3(0f), vec3(65504f));
        let _e754 = transmittance_1;
        pixel = vec4<f32>(_e753.x, _e753.y, _e753.z, _e754);
        return;
    }
    let _e759 = transmittance_1;
    coverage = (1f - _e759);
    let _e761 = coverage;
    if (_e761 > 0.00001f) {
        let _e763 = radiance;
        let _e764 = coverage;
        param_266 = (_e763 / vec3(_e764));
        let _e767 = linearToSrgb_u0028_vf3_u003b((&param_266));
        let _e768 = coverage;
        local_56 = (_e767 * _e768);
    } else {
        local_56 = vec3<f32>(0f, 0f, 0f);
    }
    let _e770 = local_56;
    display = _e770;
    let _e771 = display;
    let _e772 = offset_2;
    let _e775 = coverage;
    display = max((_e771 + vec3((((_e772 - 0.5f) / 255f) * _e775))), vec3(0f));
    let _e781 = glow_1;
    param_267 = _e781;
    let _e782 = linearToSrgb_u0028_vf3_u003b((&param_267));
    added = (_e782 * 0.5f);
    let _e785 = added[0u];
    let _e787 = added[1u];
    let _e789 = added[2u];
    veil = min(_e785, min(_e787, _e789));
    let _e792 = display;
    let _e793 = veil;
    let _e796 = added;
    let _e797 = ((_e792 * (1f - _e793)) + _e796);
    let _e798 = transmittance_1;
    let _e799 = veil;
    pixel = vec4<f32>(_e797.x, _e797.y, _e797.z, (_e798 * (1f - _e799)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
