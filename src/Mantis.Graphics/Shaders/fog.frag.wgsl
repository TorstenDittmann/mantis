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
    cloudMap: vec4<f32>,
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
    fogData: array<vec4<f32>, 68>,
}

@id(13) override NO_SMOKE_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;

@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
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
@group(2) @binding(10)
var cloudImageTexture: texture_2d<f32>;
@group(2) @binding(11)
var cloudImageSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;
@group(2) @binding(14)
var resolvedSmokeTexture: texture_2d<f32>;
@group(2) @binding(15)
var resolvedSmokeSampler: sampler;
@group(2) @binding(16)
var accumulationLayerTexture: texture_2d<f32>;
@group(2) @binding(17)
var accumulationLayerSampler: sampler;
@group(2) @binding(12)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(13)
var cloudNoiseSampler: sampler;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e256 = (*c);
    (*c) = clamp(_e256, vec3(0f), vec3(1f));
    let _e260 = (*c);
    let _e265 = (*c);
    let _e267 = (*c);
    return select(((pow(_e260, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e265 * 12.92f), (_e267 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e259 = (*coverage);
    if (_e259 > 0.00001f) {
        let _e261 = (*radiance);
        let _e262 = (*coverage);
        param = (_e261 / vec3(_e262));
        let _e265 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e266 = (*coverage);
        local = (_e265 * _e266);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e268 = local;
    return _e268;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, layer: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h: f32;
    var at: vec2<f32>;
    var side: vec2<f32>;
    var inside: f32;
    var light: f32;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var depth: vec4<f32>;
    var part: i32;
    var local_1: f32;
    var phi_422_: bool;
    var phi_430_: bool;

    let _e270 = (*layer)[1u];
    let _e271 = (_e270 <= 0f);
    phi_422_ = _e271;
    if !(_e271) {
        let _e274 = (*map)[3u];
        phi_422_ = (_e274 <= 0f);
    }
    let _e277 = phi_422_;
    phi_430_ = _e277;
    if !(_e277) {
        let _e280 = (*l)[1u];
        phi_430_ = (_e280 <= 0.01f);
    }
    let _e283 = phi_430_;
    if _e283 {
        return 1f;
    }
    let _e285 = (*p)[1u];
    let _e287 = (*layer)[0u];
    let _e290 = (*layer)[1u];
    h = max(((_e285 - _e287) / _e290), 0f);
    let _e293 = h;
    if (_e293 >= 1f) {
        return 1f;
    }
    let _e295 = (*p);
    let _e297 = (*l);
    let _e300 = (*layer)[0u];
    let _e302 = (*p)[1u];
    let _e305 = (*l)[1u];
    let _e309 = (*layer);
    let _e313 = (*map)[0u];
    at = ((((_e295.xz + (_e297.xz * ((_e300 - _e302) / _e305))) - _e309.zw) * _e313) - vec2(0.5f));
    let _e317 = at;
    side = abs(((_e317 / vec2(127.5f)) - vec2(1f)));
    let _e324 = side[0u];
    let _e326 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e324, _e326)));
    let _e331 = (*map)[2u];
    light = _e331;
    let _e332 = inside;
    if (_e332 > 0f) {
        let _e334 = at;
        let _e337 = (*map)[1u];
        texel = (vec2<i32>(_e334) + vec2<i32>(i32(_e337), 0i));
        let _e341 = at;
        f = fract(_e341);
        let _e343 = texel;
        let _e344 = textureLoad(localLightDataTexture, _e343, 0i);
        let _e345 = texel;
        let _e347 = textureLoad(localLightDataTexture, (_e345 + vec2<i32>(1i, 0i)), 0i);
        let _e349 = f[0u];
        let _e352 = texel;
        let _e354 = textureLoad(localLightDataTexture, (_e352 + vec2<i32>(0i, 1i)), 0i);
        let _e355 = texel;
        let _e357 = textureLoad(localLightDataTexture, (_e355 + vec2<i32>(1i, 1i)), 0i);
        let _e359 = f[0u];
        let _e363 = f[1u];
        depth = mix(mix(_e344, _e347, vec4(_e349)), mix(_e354, _e357, vec4(_e359)), vec4(_e363));
        let _e366 = h;
        part = i32((4f * _e366));
        let _e369 = light;
        let _e370 = part;
        let _e372 = depth[_e370];
        let _e373 = part;
        if (_e373 < 3i) {
            let _e375 = part;
            let _e378 = depth[(_e375 + 1i)];
            local_1 = _e378;
        } else {
            local_1 = 0f;
        }
        let _e379 = local_1;
        let _e380 = h;
        let _e386 = inside;
        light = mix(_e369, exp(-(mix(_e372, _e379, fract((4f * _e380))))), _e386);
    }
    let _e388 = light;
    let _e390 = (*map)[3u];
    return mix(1f, _e388, _e390);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e264 = (*at_1);
    (*at_1) = clamp(_e264, 0f, 8f);
    let _e266 = (*at_1);
    k = min(i32(_e266), 7i);
    let _e269 = k;
    if (_e269 == 0i) {
        local_2 = 0f;
    } else {
        let _e271 = k;
        if (_e271 <= 4i) {
            let _e273 = k;
            let _e276 = (*smokeNear)[(_e273 - 1i)];
            local_3 = _e276;
        } else {
            let _e277 = k;
            let _e280 = (*smokeFar)[(_e277 - 5i)];
            local_3 = _e280;
        }
        let _e281 = local_3;
        local_2 = _e281;
    }
    let _e282 = local_2;
    before = _e282;
    let _e283 = k;
    if (_e283 < 4i) {
        let _e285 = k;
        let _e287 = (*smokeNear)[_e285];
        local_4 = _e287;
    } else {
        let _e288 = k;
        let _e291 = (*smokeFar)[(_e288 - 4i)];
        local_4 = _e291;
    }
    let _e292 = local_4;
    smokeAfter = _e292;
    let _e293 = before;
    let _e294 = smokeAfter;
    let _e295 = (*at_1);
    let _e296 = k;
    return exp(-(mix(_e293, _e294, (_e295 - f32(_e296)))));
}

fn smokeSun_u0028_vf3_u003b(p_1: ptr<function, vec3<f32>>) -> f32 {
    var at_2: f32;
    var uv: vec2<f32>;
    var a: vec2<i32>;
    var side_1: vec2<i32>;
    var corner: vec2<i32>;
    var f_1: vec2<f32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n: i32;
    var smokeStep: vec2<i32>;
    var texel_1: vec2<i32>;
    var share: f32;
    var local_5: f32;
    var local_6: f32;
    var param_1: vec4<f32>;
    var param_2: vec4<f32>;
    var param_3: f32;
    var phi_1495_: bool;
    var phi_1534_: bool;
    var phi_1545_: bool;

    phi_1495_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e277 = unnamed.smokeMap[3i][2u];
        phi_1495_ = (_e277 < 0.5f);
    }
    let _e280 = phi_1495_;
    if _e280 {
        return 1f;
    }
    let _e283 = unnamed.smokeMap[2i];
    let _e284 = (*p_1);
    at_2 = dot(_e283, vec4<f32>(_e284.x, _e284.y, _e284.z, 1f));
    let _e292 = unnamed.smokeMap[0i];
    let _e293 = (*p_1);
    let _e301 = unnamed.smokeMap[1i];
    let _e302 = (*p_1);
    uv = vec2<f32>(dot(_e292, vec4<f32>(_e293.x, _e293.y, _e293.z, 1f)), dot(_e301, vec4<f32>(_e302.x, _e302.y, _e302.z, 1f)));
    let _e309 = at_2;
    let _e310 = (_e309 <= 0f);
    phi_1534_ = _e310;
    if !(_e310) {
        let _e312 = uv;
        phi_1534_ = any((_e312 < vec2<f32>(0f, 0f)));
    }
    let _e316 = phi_1534_;
    phi_1545_ = _e316;
    if !(_e316) {
        let _e318 = uv;
        let _e322 = unnamed.smokeMap[3i][1u];
        phi_1545_ = any((_e318 >= vec2((_e322 - 1f))));
    }
    let _e328 = phi_1545_;
    if _e328 {
        return 1f;
    }
    let _e329 = uv;
    a = vec2<i32>(_e329);
    side_1 = vec2<i32>(2i, 1i);
    let _e334 = unnamed.smokeMap[3i][0u];
    let _e337 = a;
    let _e338 = side_1;
    corner = (vec2<i32>(i32(_e334), 0i) + (_e337 * _e338));
    let _e341 = uv;
    let _e342 = a;
    f_1 = (_e341 - vec2<f32>(_e342));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e345 = n;
        if (_e345 < 4i) {
            let _e347 = n;
            let _e349 = n;
            smokeStep = vec2<i32>((_e347 & 1i), (_e349 >> u32(1i)));
            let _e353 = corner;
            let _e354 = smokeStep;
            let _e355 = side_1;
            texel_1 = (_e353 + (_e354 * _e355));
            let _e359 = smokeStep[0u];
            if (_e359 == 1i) {
                let _e362 = f_1[0u];
                local_5 = _e362;
            } else {
                let _e364 = f_1[0u];
                local_5 = (1f - _e364);
            }
            let _e366 = local_5;
            let _e368 = smokeStep[1u];
            if (_e368 == 1i) {
                let _e371 = f_1[1u];
                local_6 = _e371;
            } else {
                let _e373 = f_1[1u];
                local_6 = (1f - _e373);
            }
            let _e375 = local_6;
            share = (_e366 * _e375);
            let _e377 = share;
            let _e378 = texel_1;
            let _e379 = textureLoad(localLightDataTexture, _e378, 0i);
            let _e381 = smokeNear_1;
            smokeNear_1 = (_e381 + (_e379 * _e377));
            let _e383 = share;
            let _e384 = texel_1;
            let _e386 = textureLoad(localLightDataTexture, (_e384 + vec2<i32>(1i, 0i)), 0i);
            let _e388 = smokeFar_1;
            smokeFar_1 = (_e388 + (_e386 * _e383));
            continue;
        } else {
            break;
        }
        continuing {
            let _e390 = n;
            n = (_e390 + 1i);
        }
    }
    let _e392 = smokeNear_1;
    param_1 = _e392;
    let _e393 = smokeFar_1;
    param_2 = _e393;
    let _e394 = at_2;
    param_3 = _e394;
    let _e395 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e395;
}

fn sunShadow_u0028_vf3_u003b(p_2: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var c_1: vec4<f32>;
    var q: vec3<f32>;
    var uv_1: vec2<f32>;
    var depth_1: f32;
    var i: i32;
    var c_2: vec4<f32>;
    var uv_2: vec2<f32>;
    var z: f32;
    var phi_1249_: bool;
    var phi_1256_: bool;
    var phi_1335_: bool;
    var phi_1342_: bool;

    let _e267 = unnamed.cascadeView[3u];
    count = i32(_e267);
    let _e269 = count;
    if (_e269 == 0i) {
        let _e273 = unnamed_1.fogMatrices[1i];
        let _e274 = (*p_2);
        c_1 = (_e273 * vec4<f32>(_e274.x, _e274.y, _e274.z, 1f));
        let _e280 = c_1;
        let _e283 = c_1[3u];
        q = (_e280.xyz / vec3(_e283));
        let _e286 = q;
        uv_1 = ((_e286.xy * 0.5f) + vec2(0.5f));
        let _e292 = uv_1[1u];
        uv_1[1u] = (1f - _e292);
        let _e295 = uv_1;
        let _e297 = any((_e295 < vec2<f32>(0f, 0f)));
        phi_1249_ = _e297;
        if !(_e297) {
            let _e299 = uv_1;
            phi_1249_ = any((_e299 > vec2<f32>(1f, 1f)));
        }
        let _e303 = phi_1249_;
        phi_1256_ = _e303;
        if !(_e303) {
            let _e306 = q[2u];
            phi_1256_ = (_e306 > 1f);
        }
        let _e309 = phi_1256_;
        if _e309 {
            return 1f;
        }
        let _e311 = q[2u];
        let _e313 = uv_1;
        let _e314 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e313, 0f);
        return step((_e311 - 0.0015f), _e314.x);
    }
    let _e317 = (*p_2);
    let _e320 = unnamed_1.fogData[0i];
    let _e324 = unnamed.cascadeView;
    depth_1 = dot((_e317 - _e320.xyz), _e324.xyz);
    i = 0i;
    loop {
        let _e327 = i;
        if (_e327 < 4i) {
            let _e329 = i;
            let _e330 = count;
            if (_e329 >= _e330) {
                break;
            }
            let _e332 = depth_1;
            let _e333 = i;
            let _e336 = unnamed.cascadeSplits[_e333];
            if (_e332 > _e336) {
                continue;
            }
            let _e338 = i;
            let _e341 = unnamed.cascadeMatrices[_e338];
            let _e342 = (*p_2);
            c_2 = (_e341 * vec4<f32>(_e342.x, _e342.y, _e342.z, 1f));
            let _e348 = c_2;
            uv_2 = ((_e348.xy * 0.5f) + vec2(0.5f));
            let _e354 = uv_2[1u];
            uv_2[1u] = (1f - _e354);
            let _e357 = uv_2;
            let _e359 = any((_e357 < vec2<f32>(0f, 0f)));
            phi_1335_ = _e359;
            if !(_e359) {
                let _e361 = uv_2;
                phi_1335_ = any((_e361 > vec2<f32>(1f, 1f)));
            }
            let _e365 = phi_1335_;
            phi_1342_ = _e365;
            if !(_e365) {
                let _e368 = c_2[2u];
                phi_1342_ = (_e368 > 1f);
            }
            let _e371 = phi_1342_;
            if _e371 {
                return 1f;
            }
            let _e373 = c_2[2u];
            let _e374 = i;
            let _e377 = unnamed.cascadeTexels[_e374];
            let _e379 = i;
            let _e382 = unnamed.cascadeDepths[_e379];
            z = (_e373 - ((1.5f * _e377) / _e382));
            let _e385 = z;
            let _e386 = i;
            let _e389 = uv_2[0u];
            let _e391 = count;
            let _e395 = uv_2[1u];
            let _e397 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e386) + _e389) / f32(_e391)), _e395), 0f);
            return step(_e385, _e397.x);
        } else {
            break;
        }
        continuing {
            let _e400 = i;
            i = (_e400 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1901_: bool;

    let _e257 = (*ray);
    a_1 = abs(_e257);
    let _e260 = a_1[0u];
    let _e262 = a_1[1u];
    let _e263 = (_e260 >= _e262);
    phi_1901_ = _e263;
    if _e263 {
        let _e265 = a_1[0u];
        let _e267 = a_1[2u];
        phi_1901_ = (_e265 >= _e267);
    }
    let _e270 = phi_1901_;
    if _e270 {
        let _e272 = (*ray)[0u];
        return select(1i, 0i, (_e272 >= 0f));
    }
    let _e276 = a_1[1u];
    let _e278 = a_1[2u];
    if (_e276 >= _e278) {
        let _e281 = (*ray)[1u];
        return select(3i, 2i, (_e281 >= 0f));
    }
    let _e285 = (*ray)[2u];
    return select(5i, 4i, (_e285 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e256 = (*index);
    let _e258 = (*index);
    let _e262 = textureLoad(localLightDataTexture, vec2<i32>((_e256 & 255i), (_e258 >> u32(8i))), 0i);
    return _e262;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_1: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_3: f32;
    var param_4: i32;
    var param_5: i32;
    var o: vec3<f32>;
    var q_1: vec2<f32>;
    var local_7: vec2<f32>;
    var uv_3: vec2<f32>;
    var first: vec2<f32>;
    var f_2: vec2<f32>;
    var origin: vec2<i32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_1: i32;
    var smokeStep_1: vec2<i32>;
    var texel_2: vec2<i32>;
    var share_1: f32;
    var local_8: f32;
    var local_9: f32;
    var param_6: vec4<f32>;
    var param_7: vec4<f32>;
    var param_8: f32;
    var phi_1818_: bool;
    var phi_1837_: bool;

    let _e283 = unnamed.localLights[1i][3u];
    let _e285 = (*i_1);
    let _e289 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e283) + (3i * (_e285 - i32(_e289))));
    let _e294 = (*ray_1);
    let _e296 = smokeMore;
    param_4 = (_e296 + 1i);
    let _e298 = lightTexel_u0028_i1_u003b((&param_4));
    let _e301 = smokeMore;
    param_5 = (_e301 + 2i);
    let _e303 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e294) - _e298.w) * _e303.w);
    let _e306 = at_3;
    if (_e306 <= 0f) {
        return 1f;
    }
    let _e308 = (*ray_1);
    let _e310 = (*ray_1)[0u];
    let _e313 = (*ray_1)[1u];
    let _e317 = (*ray_1)[2u];
    o = (_e308 / vec3(max(((abs(_e310) + abs(_e313)) + abs(_e317)), 0.000000001f)));
    let _e324 = o[2u];
    if (_e324 >= 0f) {
        let _e326 = o;
        local_7 = _e326.xy;
    } else {
        let _e328 = o;
        let _e334 = o[0u];
        let _e338 = o[1u];
        local_7 = ((vec2(1f) - abs(_e328.yx)) * vec2<f32>(select(-1f, 1f, (_e334 >= 0f)), select(-1f, 1f, (_e338 >= 0f))));
    }
    let _e343 = local_7;
    q_1 = _e343;
    let _e344 = q_1;
    uv_3 = ((((_e344 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e351 = uv_3;
    first = floor(_e351);
    let _e353 = uv_3;
    let _e354 = first;
    f_2 = (_e353 - _e354);
    let _e359 = unnamed.smokeMap[3i][0u];
    let _e361 = (*smokeSlot);
    let _e374 = unnamed.smokeMap[3i][1u];
    let _e376 = (*smokeSlot);
    origin = vec2<i32>((i32(_e359) + (128i * (_e361 - (i32(floor((f32(_e361) / f32(2i)))) * 2i)))), (i32(_e374) + (64i * (_e376 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e381 = n_1;
        if (_e381 < 4i) {
            let _e383 = n_1;
            let _e385 = n_1;
            smokeStep_1 = vec2<i32>((_e383 & 1i), (_e385 >> u32(1i)));
            let _e389 = first;
            let _e391 = smokeStep_1;
            texel_2 = (vec2<i32>(_e389) + _e391);
            let _e394 = smokeStep_1[0u];
            if (_e394 == 1i) {
                let _e397 = f_2[0u];
                local_8 = _e397;
            } else {
                let _e399 = f_2[0u];
                local_8 = (1f - _e399);
            }
            let _e401 = local_8;
            let _e403 = smokeStep_1[1u];
            if (_e403 == 1i) {
                let _e406 = f_2[1u];
                local_9 = _e406;
            } else {
                let _e408 = f_2[1u];
                local_9 = (1f - _e408);
            }
            let _e410 = local_9;
            share_1 = (_e401 * _e410);
            let _e413 = texel_2[0u];
            let _e414 = (_e413 < 0i);
            phi_1818_ = _e414;
            if !(_e414) {
                let _e417 = texel_2[0u];
                phi_1818_ = (_e417 > 63i);
            }
            let _e420 = phi_1818_;
            if _e420 {
                let _e422 = texel_2[0u];
                let _e425 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e422, 0i, 63i), (63i - _e425));
            }
            let _e429 = texel_2[1u];
            let _e430 = (_e429 < 0i);
            phi_1837_ = _e430;
            if !(_e430) {
                let _e433 = texel_2[1u];
                phi_1837_ = (_e433 > 63i);
            }
            let _e436 = phi_1837_;
            if _e436 {
                let _e438 = texel_2[0u];
                let _e441 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e438), clamp(_e441, 0i, 63i));
            }
            let _e444 = origin;
            let _e445 = texel_2;
            texel_2 = (_e444 + (clamp(_e445, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e449 = share_1;
            let _e450 = texel_2;
            let _e451 = textureLoad(localLightDataTexture, _e450, 0i);
            let _e453 = smokeNear_2;
            smokeNear_2 = (_e453 + (_e451 * _e449));
            let _e455 = share_1;
            let _e456 = texel_2;
            let _e458 = textureLoad(localLightDataTexture, (_e456 + vec2<i32>(1i, 0i)), 0i);
            let _e460 = smokeFar_2;
            smokeFar_2 = (_e460 + (_e458 * _e455));
            continue;
        } else {
            break;
        }
        continuing {
            let _e462 = n_1;
            n_1 = (_e462 + 1i);
        }
    }
    let _e464 = smokeNear_2;
    param_6 = _e464;
    let _e465 = smokeFar_2;
    param_7 = _e465;
    let _e466 = at_3;
    param_8 = _e466;
    let _e467 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e467;
}

fn lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(i_2: ptr<function, i32>, setting: ptr<function, f32>, kind: ptr<function, f32>, position: ptr<function, vec3<f32>>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var more: vec4<f32>;
    var local_10: vec4<f32>;
    var param_9: i32;
    var seen: f32;
    var local_11: f32;
    var param_10: i32;
    var param_11: i32;
    var param_12: vec3<f32>;
    var size: vec2<i32>;
    var edge: i32;
    var slot: i32;
    var rows: i32;
    var face: i32;
    var local_12: i32;
    var param_13: vec3<f32>;
    var cell: vec2<i32>;
    var at_4: i32;
    var clip: vec4<f32>;
    var param_14: i32;
    var param_15: i32;
    var param_16: i32;
    var param_17: i32;
    var q_2: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_3: vec2<i32>;
    var lit: f32;
    var phi_1956_: bool;
    var phi_2009_: bool;
    var phi_2109_: bool;
    var phi_2120_: bool;

    let _e286 = (*kind);
    if (abs((_e286 - 0.5f)) > 1f) {
        let _e293 = unnamed.localLights[1i][3u];
        let _e295 = (*i_2);
        let _e299 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e293) + (3i * (_e295 - i32(_e299))));
        let _e304 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e304;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e305 = local_10;
    more = _e305;
    phi_1956_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e308 = more[3u];
        phi_1956_ = (_e308 <= 0.5f);
    }
    let _e311 = phi_1956_;
    if _e311 {
        local_11 = 1f;
    } else {
        let _e313 = more[3u];
        let _e316 = (*p_3);
        let _e317 = (*position);
        let _e319 = (*i_2);
        param_10 = _e319;
        param_11 = (i32(_e313) - 1i);
        param_12 = (_e316 - _e317);
        let _e320 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e320;
    }
    let _e321 = local_11;
    seen = _e321;
    let _e322 = (*setting);
    if (_e322 <= 0.5f) {
        let _e324 = seen;
        return _e324;
    }
    let _e325 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e325);
    let _e328 = size[0u];
    edge = (_e328 / 6i);
    let _e330 = (*setting);
    slot = (i32(_e330) - 1i);
    let _e334 = size[1u];
    let _e335 = edge;
    rows = (_e334 / _e335);
    let _e337 = (*kind);
    let _e338 = (_e337 > 0.5f);
    phi_2009_ = _e338;
    if _e338 {
        let _e340 = more[2u];
        phi_2009_ = (_e340 <= 0f);
    }
    let _e343 = phi_2009_;
    if _e343 {
        local_12 = 0i;
    } else {
        let _e344 = (*p_3);
        let _e345 = (*position);
        param_13 = (_e344 - _e345);
        let _e347 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e347;
    }
    let _e348 = local_12;
    face = _e348;
    let _e349 = slot;
    let _e350 = rows;
    let _e352 = face;
    let _e354 = slot;
    let _e355 = rows;
    cell = vec2<i32>(((_e349 / _e350) + _e352), (_e354 - (i32(floor((f32(_e354) / f32(_e355)))) * _e355)));
    let _e367 = unnamed.localLights[0i][0u];
    let _e371 = cell[1u];
    let _e374 = cell[0u];
    at_4 = ((4i * i32(_e367)) + (4i * ((6i * _e371) + _e374)));
    let _e378 = at_4;
    param_14 = _e378;
    let _e379 = lightTexel_u0028_i1_u003b((&param_14));
    let _e380 = at_4;
    param_15 = (_e380 + 1i);
    let _e382 = lightTexel_u0028_i1_u003b((&param_15));
    let _e383 = at_4;
    param_16 = (_e383 + 2i);
    let _e385 = lightTexel_u0028_i1_u003b((&param_16));
    let _e386 = at_4;
    param_17 = (_e386 + 3i);
    let _e388 = lightTexel_u0028_i1_u003b((&param_17));
    let _e410 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e379.x, _e379.y, _e379.z, _e379.w), vec4<f32>(_e382.x, _e382.y, _e382.z, _e382.w), vec4<f32>(_e385.x, _e385.y, _e385.z, _e385.w), vec4<f32>(_e388.x, _e388.y, _e388.z, _e388.w)) * vec4<f32>(_e410.x, _e410.y, _e410.z, 1f));
    let _e417 = clip[3u];
    if (_e417 <= 0f) {
        let _e419 = seen;
        return _e419;
    }
    let _e420 = clip;
    let _e423 = clip[3u];
    q_2 = (_e420.xyz / vec3(_e423));
    let _e427 = q_2[2u];
    let _e428 = (_e427 < 0f);
    phi_2109_ = _e428;
    if !(_e428) {
        let _e431 = q_2[2u];
        phi_2109_ = (_e431 > 1f);
    }
    let _e434 = phi_2109_;
    phi_2120_ = _e434;
    if !(_e434) {
        let _e436 = q_2;
        phi_2120_ = any((abs(_e436.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e442 = phi_2120_;
    if _e442 {
        let _e443 = seen;
        return _e443;
    }
    let _e444 = q_2;
    uv_4 = ((_e444.xy * 0.5f) + vec2(0.5f));
    let _e450 = uv_4[1u];
    uv_4[1u] = (1f - _e450);
    let _e453 = uv_4;
    let _e454 = edge;
    let _e458 = edge;
    texel_3 = clamp(vec2<i32>((_e453 * f32(_e454))), vec2<i32>(0i, 0i), vec2((_e458 - 1i)));
    let _e463 = q_2[2u];
    let _e464 = edge;
    let _e465 = cell;
    let _e468 = texel_3;
    let _e470 = textureLoad(localShadowMapTexture, ((vec2(_e464) * _e465) + _e468), 0i);
    lit = step(_e463, _e470.x);
    let _e473 = seen;
    let _e474 = lit;
    let _e475 = (*setting);
    return (_e473 * mix(_e474, 1f, fract(_e475)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e258 = (*g);
    let _e259 = (*g);
    let _e262 = (*g);
    let _e264 = (*c_3);
    d = ((1f + (_e258 * _e259)) - ((2f * _e262) * _e264));
    let _e267 = (*g);
    let _e268 = (*g);
    let _e271 = d;
    let _e273 = d;
    return ((1f - (_e267 * _e268)) / ((12.566371f * _e271) * sqrt(_e273)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e261 = (*mean);
    even = length(_e261);
    let _e263 = (*g_1);
    let _e264 = even;
    let _e266 = (*ray_2);
    let _e267 = (*mean);
    let _e270 = even;
    param_18 = (_e263 * _e264);
    param_19 = (-(dot(_e266, _e267)) / max(_e270, 0.000001f));
    let _e273 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e273;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e260 = (*a_2);
    let _e261 = (*b);
    across = cross(_e260, _e261);
    let _e263 = across;
    sine = length(_e263);
    let _e265 = sine;
    if (_e265 > 0.0000001f) {
        let _e267 = across;
        let _e268 = sine;
        let _e269 = (*a_2);
        let _e270 = (*b);
        let _e274 = sine;
        local_13 = (_e267 * ((0.5f * atan2(_e268, dot(_e269, _e270))) / _e274));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e277 = local_13;
    return _e277;
}

fn areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(offset: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, side_2: ptr<function, vec3<f32>>, rise: ptr<function, vec3<f32>>, size_1: ptr<function, f32>) -> vec4<f32> {
    var ahead: f32;
    var d2_: f32;
    var wide: f32;
    var tall: f32;
    var x: f32;
    var y: f32;
    var u: vec2<f32>;
    var v: vec2<f32>;
    var across_1: vec4<f32>;
    var up: vec4<f32>;
    var corner_1: vec4<f32>;
    var angle: f32;
    var a_3: vec3<f32>;
    var b_1: vec3<f32>;
    var c_4: vec3<f32>;
    var d_1: vec3<f32>;
    var flow: vec3<f32>;
    var param_20: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;

    let _e285 = (*axis);
    let _e286 = (*offset);
    ahead = dot(_e285, _e286);
    let _e288 = (*offset);
    let _e289 = (*offset);
    d2_ = dot(_e288, _e289);
    let _e291 = ahead;
    if (_e291 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e293 = (*side_2);
    wide = length(_e293);
    let _e295 = (*rise);
    tall = length(_e295);
    let _e297 = d2_;
    let _e298 = wide;
    let _e299 = wide;
    let _e301 = tall;
    let _e302 = tall;
    if (_e297 > (400f * max((_e298 * _e299), (_e301 * _e302)))) {
        let _e307 = (*offset);
        let _e308 = ahead;
        let _e309 = d2_;
        let _e315 = d2_;
        return (vec4<f32>(_e307.x, _e307.y, _e307.z, (_e308 / _e309)) * inverseSqrt(_e315));
    }
    let _e318 = (*offset);
    let _e319 = (*side_2);
    let _e321 = wide;
    x = (dot(_e318, _e319) / _e321);
    let _e323 = (*offset);
    let _e324 = (*rise);
    let _e326 = tall;
    y = (dot(_e323, _e324) / _e326);
    let _e328 = x;
    let _e329 = wide;
    let _e331 = x;
    let _e332 = wide;
    u = vec2<f32>((_e328 - _e329), (_e331 + _e332));
    let _e335 = y;
    let _e336 = tall;
    let _e338 = y;
    let _e339 = tall;
    v = vec2<f32>((_e335 - _e336), (_e338 + _e339));
    let _e342 = u;
    across_1 = _e342.xyxy;
    let _e344 = v;
    up = _e344.xxyy;
    let _e346 = across_1;
    let _e347 = up;
    let _e349 = ahead;
    let _e350 = across_1;
    let _e351 = across_1;
    let _e353 = up;
    let _e354 = up;
    let _e357 = ahead;
    let _e358 = ahead;
    corner_1 = atan(((_e346 * _e347) / (sqrt((((_e350 * _e351) + (_e353 * _e354)) + vec4((_e357 * _e358)))) * _e349)));
    let _e367 = corner_1[0u];
    let _e369 = corner_1[1u];
    let _e372 = corner_1[2u];
    let _e375 = corner_1[3u];
    angle = max((((_e367 - _e369) - _e372) + _e375), 0.000000001f);
    let _e378 = (*offset);
    let _e379 = (*side_2);
    let _e381 = (*rise);
    a_3 = normalize(((_e378 - _e379) - _e381));
    let _e384 = (*offset);
    let _e385 = (*side_2);
    let _e387 = (*rise);
    b_1 = normalize(((_e384 + _e385) - _e387));
    let _e390 = (*offset);
    let _e391 = (*side_2);
    let _e393 = (*rise);
    c_4 = normalize(((_e390 + _e391) + _e393));
    let _e396 = (*offset);
    let _e397 = (*side_2);
    let _e399 = (*rise);
    d_1 = normalize(((_e396 - _e397) + _e399));
    let _e402 = a_3;
    param_20 = _e402;
    let _e403 = b_1;
    param_21 = _e403;
    let _e404 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e405 = b_1;
    param_22 = _e405;
    let _e406 = c_4;
    param_23 = _e406;
    let _e407 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e409 = c_4;
    param_24 = _e409;
    let _e410 = d_1;
    param_25 = _e410;
    let _e411 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e413 = d_1;
    param_26 = _e413;
    let _e414 = a_3;
    param_27 = _e414;
    let _e415 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e404 + _e407) + _e411) + _e415);
    let _e417 = flow;
    let _e418 = (*axis);
    let _e422 = flow;
    flow = (_e422 * select(1f, -1f, (dot(_e417, _e418) < 0f)));
    let _e424 = flow;
    let _e425 = angle;
    let _e426 = flow;
    let _e430 = (_e424 / vec3(max(_e425, length(_e426))));
    let _e431 = angle;
    let _e432 = (*size_1);
    return vec4<f32>(_e430.x, _e430.y, _e430.z, min((_e431 / _e432), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e261 = (*kind_1);
    if (abs((_e261 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e268 = unnamed.localLights[1i][3u];
    let _e270 = (*i_3);
    let _e274 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e268) + (3i * (_e270 - i32(_e274))));
    let _e279 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e279.y;
    let _e281 = power;
    if (_e281 == 0f) {
        local_14 = 1f;
    } else {
        let _e283 = (*d2_1);
        let _e285 = power;
        local_14 = pow(max(_e283, 0.0001f), _e285);
    }
    let _e287 = local_14;
    return _e287;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_4: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_3: ptr<function, vec3<f32>>, g_2: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_15: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_29: i32;
    var entry: vec2<f32>;
    var local_16: vec2<f32>;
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
    var d2_2: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var scattered: f32;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_33: i32;
    var param_34: f32;
    var param_35: f32;
    var settings: vec4<f32>;
    var param_36: i32;
    var more_1: i32;
    var size_2: f32;
    var local_17: f32;
    var param_37: i32;
    var axis_1: vec3<f32>;
    var param_38: i32;
    var glow: vec4<f32>;
    var param_39: i32;
    var param_40: i32;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var param_46: f32;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var cone: vec4<f32>;
    var param_49: i32;
    var angle_1: f32;
    var local_18: f32;
    var param_50: f32;
    var param_51: f32;
    var param_52: i32;
    var param_53: f32;
    var param_54: f32;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_2797_: bool;

    let _e324 = unnamed.localLights[0i][0u];
    if (_e324 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e328 = unnamed.localLights[1i];
    grid = _e328;
    let _e331 = unnamed.localLights[2i];
    slices = _e331;
    let _e332 = (*range);
    let _e334 = slices[0u];
    if (_e332 <= _e334) {
        local_15 = 0i;
    } else {
        let _e336 = (*range);
        let _e338 = slices[0u];
        let _e342 = slices[1u];
        local_15 = i32(floor((log((_e336 / _e338)) * _e342)));
    }
    let _e346 = local_15;
    slice = _e346;
    let _e347 = slice;
    let _e349 = grid[2u];
    if (_e347 >= i32(_e349)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e352 = slice;
    let _e354 = grid[1u];
    let _e358 = (*tile)[1u];
    let _e361 = grid[0u];
    let _e365 = (*tile)[0u];
    cluster = ((((_e352 * i32(_e354)) + _e358) * i32(_e361)) + _e365);
    let _e368 = grid[3u];
    let _e370 = cluster;
    param_29 = (i32(_e368) + (_e370 / 2i));
    let _e373 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e373;
    let _e374 = cluster;
    if ((_e374 & 1i) == 0i) {
        let _e377 = ranges;
        local_16 = _e377.xy;
    } else {
        let _e379 = ranges;
        local_16 = _e379.zw;
    }
    let _e381 = local_16;
    entry = _e381;
    let _e383 = entry[0u];
    first_1 = i32(_e383);
    let _e386 = entry[1u];
    count_1 = i32(_e386);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e388 = k_1;
        let _e389 = count_1;
        if (_e388 < _e389) {
            let _e391 = first_1;
            let _e392 = k_1;
            item = (_e391 + _e392);
            let _e395 = slices[2u];
            let _e397 = item;
            param_30 = (i32(_e395) + (_e397 / 4i));
            let _e400 = lightTexel_u0028_i1_u003b((&param_30));
            let _e401 = item;
            let _e402 = (_e401 & 3i);
            i_4 = i32(select(select(select(_e400[0i], _e400[1i], (1i == _e402)), _e400[2i], (2i == _e402)), _e400[3i], (3i == _e402)));
            let _e418 = i_4;
            param_31 = (4i * _e418);
            let _e420 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e420;
            let _e421 = i_4;
            param_32 = ((4i * _e421) + 1i);
            let _e424 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e424;
            let _e425 = source;
            let _e427 = (*p_4);
            delta = (_e425.xyz - _e427);
            let _e429 = delta;
            let _e430 = delta;
            d2_2 = dot(_e429, _e430);
            let _e433 = source[3u];
            let _e435 = source[3u];
            r2_ = (_e433 * _e435);
            let _e437 = d2_2;
            let _e439 = d2_2;
            let _e440 = r2_;
            if ((_e437 <= 0.00000000000000000001f) || (_e439 >= _e440)) {
                continue;
            }
            let _e443 = delta;
            let _e444 = d2_2;
            toward = (_e443 * inverseSqrt(_e444));
            scattered = 0f;
            let _e447 = d2_2;
            let _e448 = r2_;
            ratio = (_e447 / _e448);
            let _e450 = ratio;
            let _e451 = ratio;
            cutoff = max(0f, (1f - (_e450 * _e451)));
            let _e455 = cutoff;
            let _e456 = cutoff;
            let _e458 = d2_2;
            let _e461 = i_4;
            param_33 = _e461;
            let _e463 = intensity[3u];
            param_34 = _e463;
            let _e464 = d2_2;
            param_35 = _e464;
            let _e465 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e455 * _e456) / max(_e458, 0.01f)) * _e465);
            let _e467 = i_4;
            param_36 = ((4i * _e467) + 3i);
            let _e470 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e470;
            let _e472 = grid[3u];
            let _e474 = i_4;
            let _e478 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e472) + (3i * (_e474 - i32(_e478))));
            let _e484 = intensity[3u];
            if (_e484 > 1.5f) {
                let _e486 = more_1;
                param_37 = _e486;
                let _e487 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e487.z;
            } else {
                local_17 = 0f;
            }
            let _e489 = local_17;
            size_2 = _e489;
            let _e490 = size_2;
            if (_e490 > 0f) {
                let _e492 = i_4;
                param_38 = ((4i * _e492) + 2i);
                let _e495 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e495.xyz;
                let _e497 = delta;
                let _e499 = more_1;
                param_39 = (_e499 + 1i);
                let _e501 = lightTexel_u0028_i1_u003b((&param_39));
                let _e502 = more_1;
                param_40 = (_e502 + 2i);
                let _e504 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e497);
                let _e505 = axis_1;
                param_42 = _e505;
                param_43 = _e501.xyz;
                param_44 = _e504.xyz;
                let _e508 = size_2;
                param_45 = _e508;
                let _e509 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e509;
                let _e511 = glow[3u];
                if (_e511 <= 0f) {
                    continue;
                }
                let _e513 = d2_2;
                let _e516 = glow[3u];
                let _e518 = attenuation;
                attenuation = (_e518 * (max(_e513, 0.01f) * _e516));
                let _e520 = (*g_2);
                param_46 = _e520;
                let _e521 = (*ray_3);
                param_47 = _e521;
                let _e522 = glow;
                param_48 = _e522.xyz;
                let _e524 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e524;
            } else {
                let _e526 = intensity[3u];
                if (_e526 > 0.5f) {
                    let _e528 = i_4;
                    param_49 = ((4i * _e528) + 2i);
                    let _e531 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e531;
                    let _e532 = cone;
                    let _e534 = toward;
                    angle_1 = dot(_e532.xyz, -(_e534));
                    let _e537 = angle_1;
                    let _e539 = cone[3u];
                    if (_e537 <= _e539) {
                        continue;
                    }
                    let _e542 = settings[0u];
                    let _e544 = cone[3u];
                    if (_e542 > _e544) {
                        let _e547 = cone[3u];
                        let _e549 = settings[0u];
                        let _e550 = angle_1;
                        let _e552 = attenuation;
                        attenuation = (_e552 * smoothstep(_e547, _e549, _e550));
                    }
                }
            }
            let _e555 = settings[2u];
            let _e556 = size_2;
            if (_e556 > 0f) {
                let _e558 = scattered;
                local_18 = _e558;
            } else {
                let _e559 = (*ray_3);
                let _e560 = toward;
                let _e562 = (*g_2);
                param_50 = _e562;
                param_51 = dot(_e559, _e560);
                let _e563 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e563;
            }
            let _e564 = local_18;
            let _e566 = attenuation;
            attenuation = (_e566 * (_e555 * _e564));
            let _e568 = attenuation;
            let _e569 = (_e568 > 0f);
            phi_2797_ = _e569;
            if _e569 {
                let _e571 = settings[1u];
                phi_2797_ = (_e571 > 0.5f);
            }
            let _e574 = phi_2797_;
            if _e574 {
                let _e575 = i_4;
                param_52 = _e575;
                let _e577 = settings[1u];
                param_53 = _e577;
                let _e579 = intensity[3u];
                param_54 = _e579;
                let _e580 = source;
                param_55 = _e580.xyz;
                let _e582 = (*p_4);
                param_56 = _e582;
                let _e583 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e584 = attenuation;
                attenuation = (_e584 * _e583);
            }
            let _e586 = intensity;
            let _e588 = attenuation;
            let _e590 = sum;
            sum = (_e590 + (_e586.xyz * _e588));
            continue;
        } else {
            break;
        }
        continuing {
            let _e592 = k_1;
            k_1 = (_e592 + 1i);
        }
    }
    let _e594 = sum;
    return _e594;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, t: ptr<function, f32>, ray_4: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: f32;
    var param_59: vec2<i32>;
    var param_60: vec3<f32>;
    var param_61: f32;
    var lit_1: f32;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec4<f32>;
    var param_67: vec4<f32>;

    let _e278 = unnamed_1.fogData[5i];
    let _e284 = unnamed.weatherData[1i][2u];
    let _e287 = unnamed.weatherData[3i];
    sky = ((_e278.xyz * 3.1415927f) + (_e287.xyz * _e284));
    let _e294 = unnamed_1.fogData[4i][1u];
    if (_e294 > 0f) {
        let _e299 = unnamed_1.fogData[4i][1u];
        let _e301 = (*p_5);
        param_57 = _e301;
        let _e302 = (*t);
        param_58 = _e302;
        let _e303 = (*tile_1);
        param_59 = _e303;
        let _e304 = (*ray_4);
        param_60 = _e304;
        param_61 = 0f;
        let _e305 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e307 = sky;
        sky = (_e307 + (_e305 * (_e299 * 4f)));
    }
    let _e310 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e310, 0f));
    let _e313 = lit_1;
    if (_e313 > 0f) {
        let _e315 = (*p_5);
        param_62 = _e315;
        let _e316 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e317 = (*p_5);
        param_63 = _e317;
        let _e318 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e320 = lit_1;
        lit_1 = (_e320 * (_e316 * _e318));
    }
    let _e322 = (*clouds);
    let _e323 = lit_1;
    if (_e322 && (_e323 > 0f)) {
        let _e326 = (*p_5);
        param_64 = _e326;
        let _e327 = (*l_1);
        param_65 = _e327;
        let _e329 = unnamed.cloudLayer;
        param_66 = _e329;
        let _e331 = unnamed.cloudMap;
        param_67 = _e331;
        let _e332 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e333 = lit_1;
        lit_1 = (_e333 * _e332);
    }
    let _e337 = unnamed.weatherData[20i];
    let _e339 = sky;
    let _e340 = (*sun);
    let _e341 = lit_1;
    let _e345 = unnamed_1.fogData[48i];
    return (_e337.xyz * (_e339 + (_e345.xyz * (_e340 * _e341))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e261 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e261);
    let _e263 = side_3;
    let _e265 = (*at_5);
    (*at_5) = (_e265 & vec2((_e263 - 1i)));
    let _e268 = (*layer_1);
    let _e269 = side_3;
    let _e275 = (*at_5)[0u];
    let _e280 = (*at_5)[1u];
    let _e282 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e268 * (_e269 >> u32(2i)))) + (_e275 >> u32(2i))), _e280), 0i);
    let _e284 = (*at_5)[0u];
    let _e285 = (_e284 & 3i);
    return select(select(select(_e282[0i], _e282[1i], (1i == _e285)), _e282[2i], (2i == _e285)), _e282[3i], (3i == _e285));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_6: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_19: f32;
    var window: vec4<f32>;
    var at_6: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_4: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_68: vec2<i32>;
    var param_69: i32;
    var param_70: vec2<i32>;
    var param_71: i32;
    var param_72: vec2<i32>;
    var param_73: i32;
    var param_74: vec2<i32>;
    var param_75: i32;
    var covered: vec4<f32>;
    var phi_831_: bool;

    let _e276 = (*layer_2);
    if (_e276 == 0i) {
        let _e281 = unnamed.rainMap[2i][2u];
        local_19 = _e281;
    } else {
        let _e285 = unnamed.rainMap[2i][3u];
        local_19 = _e285;
    }
    let _e286 = local_19;
    if (_e286 < 0.5f) {
        return 0f;
    }
    let _e288 = (*layer_2);
    let _e291 = unnamed.rainMap[_e288];
    window = _e291;
    let _e292 = (*p_6);
    let _e294 = window;
    let _e297 = (*p_6)[1u];
    let _e303 = unnamed.rainMap[2i][0u];
    let _e306 = (*n_2);
    at_6 = ((((_e292.xz + (_e294.zw * _e297)) / vec2(_e303)) + (_e306.xz * 1.5f)) - vec2(0.5f));
    let _e313 = (*p_6)[1u];
    let _e317 = unnamed.rainMap[2i][0u];
    let _e320 = (*n_2)[1u];
    height = (_e313 + ((1.5f * _e317) * _e320));
    let _e323 = at_6;
    first_2 = floor(_e323);
    let _e325 = first_2;
    let _e326 = window;
    inside_1 = (_e325 - _e326.xy);
    let _e329 = inside_1;
    let _e331 = any((_e329 < vec2<f32>(0f, 0f)));
    phi_831_ = _e331;
    if !(_e331) {
        let _e333 = inside_1;
        let _e337 = unnamed.rainMap[2i][1u];
        phi_831_ = any((_e333 >= vec2((_e337 - 1f))));
    }
    let _e343 = phi_831_;
    if _e343 {
        return 0f;
    }
    let _e344 = first_2;
    texel_4 = vec2<i32>(_e344);
    let _e346 = at_6;
    let _e347 = first_2;
    f_3 = (_e346 - _e347);
    let _e349 = texel_4;
    param_68 = _e349;
    let _e350 = (*layer_2);
    param_69 = _e350;
    let _e351 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e352 = texel_4;
    param_70 = (_e352 + vec2<i32>(1i, 0i));
    let _e354 = (*layer_2);
    param_71 = _e354;
    let _e355 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e356 = texel_4;
    param_72 = (_e356 + vec2<i32>(0i, 1i));
    let _e358 = (*layer_2);
    param_73 = _e358;
    let _e359 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e360 = texel_4;
    param_74 = (_e360 + vec2<i32>(1i, 1i));
    let _e362 = (*layer_2);
    param_75 = _e362;
    let _e363 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e351, _e355, _e359, _e363);
    let _e365 = above;
    let _e366 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e365 > vec4(_e366)));
    let _e371 = covered[0u];
    let _e373 = covered[1u];
    let _e375 = f_3[0u];
    let _e378 = covered[2u];
    let _e380 = covered[3u];
    let _e382 = f_3[0u];
    let _e385 = f_3[1u];
    return mix(mix(_e371, _e373, _e375), mix(_e378, _e380, _e382), _e385);
}

fn shelterCover_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_5: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h_1: f32;
    var q_3: vec2<f32>;
    var inside_2: f32;
    var edge_1: f32;

    let _e269 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e269);
    let _e273 = unnamed.weatherData[2i];
    let _e278 = unnamed.weatherData[3i][3u];
    slant = (_e273.xy / vec2(max(_e278, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e282 = i_5;
        if (_e282 < 8i) {
            let _e284 = i_5;
            let _e285 = count_2;
            if (_e284 >= _e285) {
                break;
            }
            let _e287 = i_5;
            let _e292 = unnamed.weatherData[(4i + (2i * _e287))];
            lo = _e292.xyz;
            let _e294 = i_5;
            let _e299 = unnamed.weatherData[(5i + (2i * _e294))];
            hi = _e299.xyz;
            let _e302 = lo[1u];
            let _e304 = (*p_7)[1u];
            h_1 = (_e302 - _e304);
            let _e306 = h_1;
            if (_e306 < 0f) {
                continue;
            }
            let _e308 = (*p_7);
            let _e310 = slant;
            let _e311 = h_1;
            q_3 = (_e308.xz - (_e310 * _e311));
            let _e315 = q_3[0u];
            let _e317 = lo[0u];
            let _e320 = hi[0u];
            let _e322 = q_3[0u];
            let _e326 = q_3[1u];
            let _e328 = lo[2u];
            let _e331 = hi[2u];
            let _e333 = q_3[1u];
            inside_2 = min(min((_e315 - _e317), (_e320 - _e322)), min((_e326 - _e328), (_e331 - _e333)));
            let _e337 = h_1;
            edge_1 = (0.08f + (0.03f * _e337));
            let _e340 = cover;
            let _e341 = edge_1;
            let _e343 = edge_1;
            let _e344 = inside_2;
            cover = max(_e340, smoothstep(-(_e341), _e343, _e344));
            continue;
        } else {
            break;
        }
        continuing {
            let _e347 = i_5;
            i_5 = (_e347 + 1i);
        }
    }
    let _e349 = cover;
    return _e349;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e261 = (*p_8);
    param_76 = _e261;
    let _e262 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e263 = (*p_8);
    param_77 = _e263;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e264 = (*layer_3);
    param_79 = _e264;
    let _e265 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e262, _e265);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e257 = (*p_9);
    a_4 = fract((_e257.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e261 = a_4;
    let _e262 = a_4;
    let _e267 = a_4;
    a_4 = (_e267 + vec3(dot(_e261, (_e262.yzx + vec3(33.33f)))));
    let _e271 = a_4[0u];
    let _e273 = a_4[1u];
    let _e276 = a_4[2u];
    return fract(((_e271 + _e273) * _e276));
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var heavy: f32;
    var varied: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_2: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered_1: f32;
    var layer_4: i32;
    var radius: f32;
    var t_1: f32;
    var p_10: vec3<f32>;
    var u_1: f32;
    var seed: f32;
    var lean: f32;
    var turn: f32;
    var seen_1: f32;
    var streak: f32;
    var around: f32;
    var width: f32;
    var x_1: f32;
    var column: f32;
    var y_1: f32;
    var param_80: vec2<f32>;
    var cell_1: vec2<f32>;
    var param_81: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across_2: f32;
    var param_82: vec2<f32>;
    var along: f32;
    var param_83: vec2<f32>;
    var a_5: f32;
    var param_84: vec2<f32>;
    var param_85: vec3<f32>;
    var param_86: i32;
    var param_87: vec3<f32>;
    var param_88: f32;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: f32;
    var param_92: vec2<i32>;
    var param_93: bool;
    var param_94: f32;
    var fall: f32;
    var x_2: f32;
    var y_2: f32;
    var cell_2: vec2<f32>;
    var param_95: vec2<f32>;
    var center: vec2<f32>;
    var param_96: vec2<f32>;
    var param_97: vec2<f32>;
    var param_98: vec2<f32>;
    var other: f32;
    var param_99: vec2<f32>;
    var near: f32;
    var size_3: f32;
    var r: f32;
    var a_6: f32;
    var param_100: vec3<f32>;
    var param_101: i32;
    var param_102: vec3<f32>;
    var param_103: f32;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
    var param_106: f32;
    var param_107: vec2<i32>;
    var param_108: bool;
    var param_109: f32;
    var phi_3952_: bool;
    var phi_3986_: bool;
    var phi_4169_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e340 = unnamed.weatherData[21i][0u];
    rain = _e340;
    let _e344 = unnamed.weatherData[21i][1u];
    snow = _e344;
    let _e348 = unnamed.weatherData[21i][2u];
    heavy = _e348;
    let _e352 = unnamed.weatherData[21i][3u];
    varied = _e352;
    let _e353 = (*ray_5);
    let _e355 = (*ray_5);
    flat2_ = dot(_e353.xz, _e355.xz);
    let _e358 = rain;
    let _e359 = snow;
    let _e362 = flat2_;
    if (((_e358 + _e359) <= 0f) || (_e362 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e365 = flat2_;
    flatLength = sqrt(_e365);
    let _e368 = (*ray_5)[2u];
    let _e370 = (*ray_5)[0u];
    angle_2 = atan2(_e368, _e370);
    let _e373 = (*ray_5)[2u];
    let _e376 = (*ray_5)[0u];
    let _e378 = flatLength;
    tangent = (vec2<f32>(-(_e373), _e376) / vec2(_e378));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e381 = layer_4;
        if (_e381 < 6i) {
            let _e383 = layer_4;
            radius = (1.5f * exp2(f32(_e383)));
            let _e387 = radius;
            let _e388 = flatLength;
            t_1 = (_e387 / _e388);
            let _e390 = t_1;
            let _e391 = (*dist);
            if (_e390 >= _e391) {
                break;
            }
            let _e393 = (*eye);
            let _e394 = (*ray_5);
            let _e395 = t_1;
            p_10 = (_e393 + (_e394 * _e395));
            let _e398 = angle_2;
            let _e399 = radius;
            u_1 = (_e398 * _e399);
            let _e401 = layer_4;
            seed = (f32(_e401) * 13.7f);
            let _e405 = p_10[1u];
            let _e407 = (*eye)[1u];
            let _e411 = unnamed.weatherData[2i];
            let _e413 = tangent;
            lean = ((_e405 - _e407) * dot(_e411.xy, _e413));
            let _e417 = p_10[1u];
            let _e419 = (*eye)[1u];
            let _e423 = unnamed.weatherData[2i];
            let _e425 = (*ray_5);
            let _e429 = flatLength;
            let _e430 = radius;
            turn = (((_e417 - _e419) * dot(_e423.xy, _e425.xz)) / (_e429 * _e430));
            let _e433 = covered_1;
            let _e435 = (*clearing);
            let _e437 = t_1;
            let _e438 = (*limit);
            seen_1 = ((1f - _e433) * pow(max(_e435, 0.000001f), min((_e437 / _e438), 1f)));
            let _e443 = rain;
            if (_e443 > 0f) {
                let _e445 = heavy;
                streak = (0.5f + (0.55f * _e445));
                let _e448 = radius;
                let _e450 = radius;
                let _e453 = heavy;
                around = floor(((6.2831855f * _e448) / ((0.09f + (0.02f * _e450)) / (1f + (0.8f * _e453)))));
                let _e459 = radius;
                let _e461 = around;
                width = ((6.2831855f * _e459) / _e461);
                let _e463 = u_1;
                let _e464 = lean;
                let _e467 = width;
                x_1 = ((_e463 + (_e464 / 9f)) / _e467);
                let _e469 = x_1;
                let _e470 = floor(_e469);
                let _e471 = around;
                column = (_e470 - (floor((_e470 / _e471)) * _e471));
                let _e477 = p_10[1u];
                let _e478 = (*time_1);
                let _e482 = column;
                let _e483 = seed;
                param_80 = vec2<f32>(_e482, (_e483 + 5.3f));
                let _e486 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e477 + (9f * _e478)) / 1.2f) + _e486);
                let _e488 = column;
                let _e489 = y_1;
                let _e492 = seed;
                cell_1 = (vec2<f32>(_e488, floor(_e489)) + vec2(_e492));
                let _e495 = cell_1;
                param_81 = _e495;
                let _e496 = hash21_u0028_vf2_u003b((&param_81));
                let _e497 = rain;
                if (_e496 < _e497) {
                    let _e499 = radius;
                    let _e502 = heavy;
                    real = ((0.0015f + (0.0005f * _e499)) * (1f + (0.5f * _e502)));
                    let _e506 = real;
                    let _e507 = (*pixelAngle);
                    let _e508 = t_1;
                    let _e511 = width;
                    drawn = min(max(_e506, (_e507 * _e508)), (0.2f * _e511));
                    let _e514 = x_1;
                    let _e517 = cell_1;
                    param_82 = (_e517 + vec2(3.1f));
                    let _e520 = hash21_u0028_vf2_u003b((&param_82));
                    let _e524 = width;
                    let _e526 = drawn;
                    across_2 = ((abs(((fract(_e514) - 0.2f) - (0.6f * _e520))) * _e524) / _e526);
                    let _e528 = y_1;
                    let _e530 = cell_1;
                    param_83 = (_e530 + vec2(7.7f));
                    let _e533 = hash21_u0028_vf2_u003b((&param_83));
                    let _e534 = streak;
                    let _e540 = streak;
                    along = (((fract(_e528) - (_e533 * (1f - (_e534 / 1.2f)))) * 1.2f) / _e540);
                    let _e542 = across_2;
                    let _e545 = along;
                    let _e547 = along;
                    let _e552 = real;
                    let _e553 = drawn;
                    a_5 = ((max((1f - _e542), 0f) * clamp(((5f * _e545) * (1f - _e547)), 0f, 1f)) * min((_e552 / _e553), 1f));
                    let _e557 = cell_1;
                    param_84 = (_e557 + vec2(11.9f));
                    let _e560 = hash21_u0028_vf2_u003b((&param_84));
                    let _e563 = radius;
                    let _e565 = (*dist);
                    let _e566 = t_1;
                    let _e570 = turn;
                    let _e576 = a_5;
                    a_5 = (_e576 * (((0.3f * (0.5f + _e560)) * smoothstep(0f, (0.1f * _e563), (_e565 - _e566))) * smoothstep(0.1f, 0.4f, abs((1f - (_e570 / 9f))))));
                    let _e578 = a_5;
                    let _e579 = (_e578 > 0f);
                    phi_3952_ = _e579;
                    if _e579 {
                        let _e580 = p_10;
                        param_85 = _e580;
                        param_86 = 0i;
                        let _e581 = airCover_u0028_vf3_u003b_i1_u003b((&param_85), (&param_86));
                        phi_3952_ = (_e581 <= 0.5f);
                    }
                    let _e584 = phi_3952_;
                    if _e584 {
                        let _e585 = a_5;
                        let _e586 = seen_1;
                        let _e588 = p_10;
                        param_87 = _e588;
                        let _e589 = t_1;
                        param_88 = _e589;
                        let _e590 = (*ray_5);
                        param_89 = _e590;
                        let _e591 = (*l_2);
                        param_90 = _e591;
                        let _e592 = (*time_1);
                        param_91 = _e592;
                        let _e593 = (*tile_2);
                        param_92 = _e593;
                        let _e594 = (*clouds_1);
                        param_93 = _e594;
                        param_94 = 0.6f;
                        let _e595 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                        let _e597 = (*glow_1);
                        (*glow_1) = (_e597 + (_e595 * (_e585 * _e586)));
                    }
                }
            }
            let _e599 = snow;
            let _e600 = (_e599 > 0f);
            phi_3986_ = _e600;
            if _e600 {
                let _e601 = layer_4;
                let _e602 = varied;
                phi_3986_ = (_e601 < select(4i, 6i, (_e602 > 0f)));
            }
            let _e607 = phi_3986_;
            if _e607 {
                fall = 1.4f;
                let _e608 = u_1;
                let _e609 = lean;
                let _e610 = fall;
                x_2 = (_e608 + (_e609 / _e610));
                let _e614 = p_10[1u];
                let _e615 = fall;
                let _e616 = (*time_1);
                y_2 = (_e614 + (_e615 * _e616));
                let _e619 = varied;
                let _e620 = y_2;
                let _e622 = (*time_1);
                let _e625 = seed;
                let _e629 = u_1;
                let _e631 = (*time_1);
                let _e634 = seed;
                let _e641 = x_2;
                x_2 = (_e641 + (_e619 * ((0.32f * sin((((0.9f * _e620) - (0.5f * _e622)) + _e625))) + (0.18f * sin((((1.7f * _e629) + (0.8f * _e631)) + (2f * _e634)))))));
                let _e643 = x_2;
                let _e644 = y_2;
                let _e649 = seed;
                cell_2 = ((floor((vec2<f32>(_e643, _e644) / vec2(0.35f))) + vec2(_e649)) + vec2(41f));
                let _e654 = cell_2;
                param_95 = _e654;
                let _e655 = hash21_u0028_vf2_u003b((&param_95));
                let _e656 = snow;
                if (_e655 < _e656) {
                    let _e658 = x_2;
                    let _e659 = y_2;
                    let _e666 = cell_2;
                    param_96 = (_e666 + vec2(1.3f));
                    let _e669 = hash21_u0028_vf2_u003b((&param_96));
                    let _e670 = cell_2;
                    param_97 = (_e670 + vec2(9.1f));
                    let _e673 = hash21_u0028_vf2_u003b((&param_97));
                    center = (((floor((vec2<f32>(_e658, _e659) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e669, _e673) * 0.6f)) * 0.35f);
                    let _e678 = (*time_1);
                    let _e680 = cell_2;
                    param_98 = (_e680 + vec2(4.4f));
                    let _e683 = hash21_u0028_vf2_u003b((&param_98));
                    let _e689 = center[0u];
                    center[0u] = (_e689 + (0.06f * sin(((_e678 * 1.7f) + (6.28f * _e683)))));
                    let _e692 = cell_2;
                    param_99 = (_e692 + vec2(6.2f));
                    let _e695 = hash21_u0028_vf2_u003b((&param_99));
                    other = _e695;
                    let _e696 = layer_4;
                    near = select(0f, 1f, (_e696 < 2i));
                    let _e699 = radius;
                    let _e702 = other;
                    let _e704 = other;
                    let _e707 = near;
                    let _e710 = varied;
                    let _e713 = varied;
                    let _e715 = (*pixelAngle);
                    let _e717 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e699)) * mix(1f, ((0.3f + ((1.1f * _e702) * _e704)) + (0.35f * _e707)), _e710)), (((0.7f * _e713) * _e715) * _e717));
                    let _e720 = x_2;
                    let _e721 = y_2;
                    let _e723 = center;
                    let _e726 = size_3;
                    r = (length((vec2<f32>(_e720, _e721) - _e723)) / _e726);
                    let _e728 = near;
                    let _e731 = varied;
                    let _e733 = r;
                    let _e736 = near;
                    let _e739 = varied;
                    let _e742 = turn;
                    let _e743 = fall;
                    a_6 = (((1f - smoothstep(mix(0.5f, (0.35f - (0.35f * _e728)), _e731), 1f, _e733)) * mix(0.85f, (0.8f - (0.4f * _e736)), _e739)) * smoothstep(0.1f, 0.4f, abs((1f - (_e742 / _e743)))));
                    let _e749 = a_6;
                    let _e750 = (_e749 > 0f);
                    phi_4169_ = _e750;
                    if _e750 {
                        let _e751 = p_10;
                        param_100 = _e751;
                        param_101 = 1i;
                        let _e752 = airCover_u0028_vf3_u003b_i1_u003b((&param_100), (&param_101));
                        phi_4169_ = (_e752 <= 0.5f);
                    }
                    let _e755 = phi_4169_;
                    if _e755 {
                        let _e756 = a_6;
                        let _e757 = covered_1;
                        let _e761 = p_10;
                        param_102 = _e761;
                        let _e762 = t_1;
                        param_103 = _e762;
                        let _e763 = (*ray_5);
                        param_104 = _e763;
                        let _e764 = (*l_2);
                        param_105 = _e764;
                        let _e765 = (*time_1);
                        param_106 = _e765;
                        let _e766 = (*tile_2);
                        param_107 = _e766;
                        let _e767 = (*clouds_1);
                        param_108 = _e767;
                        param_109 = 1f;
                        let _e768 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109));
                        let _e770 = sum_1;
                        sum_1 = (_e770 + (_e768 * ((_e756 * (1f - _e757)) * 0.9f)));
                        let _e772 = a_6;
                        let _e773 = covered_1;
                        let _e776 = covered_1;
                        covered_1 = (_e776 + (_e772 * (1f - _e773)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e778 = layer_4;
            layer_4 = (_e778 + 1i);
        }
    }
    let _e780 = sum_1;
    let _e781 = covered_1;
    return vec4<f32>(_e780.x, _e780.y, _e780.z, _e781);
}

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p_11: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h_2: f32;
    var q_4: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y_3: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local_20: f32;
    var density: f32;

    let _e270 = (*p_11)[1u];
    let _e274 = unnamed_1.fogData[6i][0u];
    let _e279 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e270 - _e274) / _e279);
    let _e281 = h_2;
    let _e283 = h_2;
    if ((_e281 <= 0f) || (_e283 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e287 = (*p_11)[0u];
    let _e291 = unnamed_1.fogData[7i][0u];
    let _e294 = (*p_11)[1u];
    let _e298 = unnamed_1.fogData[6i][0u];
    let _e301 = (*p_11)[2u];
    let _e305 = unnamed_1.fogData[7i][1u];
    let _e311 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e287 - _e291), (_e294 - _e298), (_e301 - _e305)) / vec3(_e311));
    let _e314 = q_4;
    let _e316 = (_e314.xz * 0.23f);
    let _e320 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e316.x, _e316.y, 0.13f), 0f);
    let _e323 = q_4;
    let _e326 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e323.xz) * 0.57f);
    let _e330 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e326.x, _e326.y, 0.71f), 0f);
    field = ((0.62f * _e320.w) + (0.38f * _e330.w));
    let _e334 = field;
    let _e338 = unnamed_1.fogData[50i][0u];
    let _e343 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e334 - _e338) * _e343), 0f, 1f);
    let _e346 = place;
    if (_e346 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e348 = place;
    let _e352 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e348 * mix(0.25f, 0.75f, _e352)));
    let _e356 = h_2;
    let _e357 = top;
    y_3 = (_e356 / _e357);
    let _e359 = y_3;
    if (_e359 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e364 = unnamed_1.fogData[49i][0u];
    let _e366 = h_2;
    spread = (smoothstep(0.55f, 1f, _e364) * smoothstep(0.6f, 0.85f, _e366));
    let _e369 = h_2;
    let _e373 = unnamed_1.fogData[49i][0u];
    let _e378 = unnamed_1.fogData[49i][0u];
    let _e380 = q_4;
    let _e382 = (_e380.xz * 0.9f);
    let _e386 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e382.x, _e382.y, 0.37f), 0f);
    fold = (_e369 - (((0.1f * _e373) * _e378) * _e386.x));
    let _e390 = place;
    let _e392 = spread;
    let _e393 = place;
    let _e396 = y_3;
    let _e397 = y_3;
    let _e404 = unnamed_1.fogData[49i][0u];
    let _e409 = unnamed_1.fogData[49i][0u];
    let _e412 = fold;
    body = ((mix(sqrt(_e390), 1f, (_e392 * _e393)) * (1f - (_e396 * _e397))) * smoothstep(0f, (0.05f + ((0.12f * _e404) * _e409)), _e412));
    let _e415 = body;
    if (_e415 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e420 = unnamed_1.fogData[49i][1u];
    let _e423 = q_4[1u];
    q_4[1u] = (_e423 - (0.1f * _e420));
    let _e426 = body;
    let _e427 = q_4;
    let _e429 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e427 * 0.62f), 0f);
    left = (_e426 - (0.7f * (1f - _e429.x)));
    let _e434 = left;
    if (_e434 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e436 = (*detail);
    if (_e436 > 0i) {
        let _e438 = (*detail);
        if (_e438 > 1i) {
            let _e440 = q_4;
            let _e442 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e440 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e442.y);
        } else {
            local_20 = 0.45f;
        }
        let _e445 = local_20;
        let _e447 = left;
        left = (_e447 - (0.3f * _e445));
    }
    let _e452 = unnamed_1.fogData[6i][3u];
    let _e453 = left;
    let _e460 = unnamed_1.fogData[49i][0u];
    let _e463 = h_2;
    density = ((_e452 * clamp((7f * _e453), 0f, 1f)) * mix((0.6f - (0.35f * _e460)), 1f, smoothstep(0f, 0.3f, _e463)));
    let _e467 = density;
    let _e472 = unnamed_1.fogData[6i][3u];
    let _e476 = unnamed_1.fogData[6i][1u];
    let _e478 = top;
    let _e479 = h_2;
    let _e482 = place;
    return vec2<f32>(max(_e467, 0f), (((_e472 * _e476) * (_e478 - _e479)) * _e482));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e258 = (*g_3);
    let _e259 = (*g_3);
    let _e262 = (*g_3);
    let _e264 = (*c_5);
    d_2 = ((1f + (_e258 * _e259)) - ((2f * _e262) * _e264));
    let _e267 = (*g_3);
    let _e268 = (*g_3);
    let _e271 = d_2;
    let _e273 = d_2;
    return ((1f - (_e267 * _e268)) / ((12.566371f * _e271) * sqrt(_e273)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset_1: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_21: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_22: vec3<f32>;
    var reach: f32;
    var ratio_1: f32;
    var behind: f32;
    var grow: f32;
    var t_2: f32;
    var inside_3: i32;
    var light_1: vec3<f32>;
    var clear: f32;
    var far: f32;
    var round_: vec3<f32>;
    var param_110: f32;
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: f32;
    var param_115: f32;
    var param_116: f32;
    var param_117: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: i32;
    var here: vec2<f32>;
    var param_120: vec3<f32>;
    var param_121: i32;
    var density_1: f32;
    var local_23: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var param_122: vec3<f32>;
    var param_123: i32;
    var param_124: vec3<f32>;
    var param_125: i32;
    var param_126: vec3<f32>;
    var param_127: i32;
    var param_128: vec3<f32>;
    var param_129: i32;
    var param_130: vec3<f32>;
    var param_131: i32;
    var param_132: vec3<f32>;
    var param_133: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e317 = unnamed_1.fogData[1i];
    let _e321 = unnamed_1.fogData[1i];
    if (dot(_e317.xyz, _e321.xyz) > 0.000000000001f) {
        let _e327 = unnamed_1.fogData[1i];
        local_21 = normalize(_e327.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e330 = local_21;
    l_3 = _e330;
    let _e334 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e334)));
    let _e338 = (*ray_6);
    let _e339 = l_3;
    facing = dot(_e338, _e339);
    let _e342 = l_3[1u];
    if (_e342 > 0f) {
        let _e347 = unnamed_1.fogData[4i][0u];
        let _e351 = unnamed_1.fogData[48i];
        let _e355 = l_3[1u];
        local_22 = ((_e351.xyz * (3.1415927f * _e347)) * smoothstep(0f, 0.02f, _e355));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e358 = local_22;
    sun_1 = _e358;
    let _e360 = (*span)[1u];
    let _e362 = (*span)[0u];
    reach = (_e360 - _e362);
    let _e365 = (*span)[1u];
    let _e367 = (*span)[0u];
    let _e369 = (*span)[1u];
    ratio_1 = clamp((_e365 / max(_e367, (0.02f * _e369))), 1.01f, 50f);
    let _e375 = (*span)[0u];
    let _e376 = reach;
    let _e377 = ratio_1;
    behind = (_e375 - (_e376 / (_e377 - 1f)));
    let _e381 = ratio_1;
    let _e382 = steps;
    grow = (pow(_e381, (1f / _e382)) - 1f);
    let _e387 = (*span)[0u];
    let _e388 = (*offset_1);
    let _e390 = (*span)[0u];
    let _e391 = behind;
    let _e394 = grow;
    t_2 = (_e387 + ((_e388 * (_e390 - _e391)) * _e394));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_110 = 0.78f;
    let _e397 = facing;
    param_111 = _e397;
    let _e398 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
    param_112 = -0.25f;
    let _e400 = facing;
    param_113 = _e400;
    let _e401 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_112), (&param_113));
    param_114 = 0.4f;
    let _e404 = facing;
    param_115 = _e404;
    let _e405 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_114), (&param_115));
    param_116 = -0.12f;
    let _e407 = facing;
    param_117 = _e407;
    let _e408 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_116), (&param_117));
    round_ = vec3<f32>(((0.68f * _e398) + (0.32f * _e401)), ((0.68f * _e405) + (0.32f * _e408)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e412 = k_2;
        if (_e412 < 640i) {
            let _e414 = t_2;
            let _e416 = (*span)[1u];
            let _e418 = clear;
            if ((_e414 >= _e416) || (_e418 < 0.01f)) {
                break;
            }
            let _e421 = t_2;
            let _e422 = behind;
            let _e424 = grow;
            dt = ((_e421 - _e422) * _e424);
            let _e426 = (*eye_1);
            let _e427 = (*ray_6);
            let _e428 = t_2;
            p_12 = (_e426 + (_e427 * _e428));
            let _e431 = inside_3;
            if (_e431 == 0i) {
                let _e433 = p_12;
                param_118 = _e433;
                param_119 = 0i;
                let _e434 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_118), (&param_119));
                if (_e434.x <= 0f) {
                    let _e437 = dt;
                    let _e438 = t_2;
                    t_2 = (_e438 + _e437);
                } else {
                    inside_3 = 8i;
                    let _e440 = t_2;
                    let _e441 = dt;
                    let _e445 = (*span)[0u];
                    let _e446 = (*offset_1);
                    let _e448 = dt;
                    t_2 = max((_e440 - (0.75f * _e441)), (_e445 + ((_e446 * 0.25f) * _e448)));
                }
                continue;
            }
            let _e452 = dt;
            let _e455 = (*span)[1u];
            let _e456 = t_2;
            dt = min((0.25f * _e452), (_e455 - _e456));
            let _e459 = t_2;
            let _e460 = behind;
            let _e463 = grow;
            let _e465 = t_2;
            t_2 = (_e465 + ((0.25f * (_e459 - _e460)) * _e463));
            let _e467 = p_12;
            param_120 = _e467;
            param_121 = 2i;
            let _e468 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_120), (&param_121));
            here = _e468;
            let _e470 = here[0u];
            density_1 = _e470;
            let _e471 = density_1;
            if (_e471 > 0f) {
                local_23 = 8i;
            } else {
                let _e473 = inside_3;
                local_23 = (_e473 - 1i);
            }
            let _e475 = local_23;
            inside_3 = _e475;
            let _e476 = density_1;
            if (_e476 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e481 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e481);
            let _e484 = sun_1[0u];
            let _e486 = sun_1[1u];
            let _e489 = sun_1[2u];
            if (((_e484 + _e486) + _e489) > 0f) {
                let _e492 = p_12;
                let _e493 = l_3;
                let _e494 = at_7;
                let _e495 = stride;
                param_122 = (_e492 + (_e493 * (_e494 + (0.5f * _e495))));
                param_123 = 2i;
                let _e500 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_122), (&param_123));
                let _e502 = stride;
                let _e504 = depth_2;
                depth_2 = (_e504 + (_e500.x * _e502));
                let _e506 = stride;
                let _e507 = at_7;
                at_7 = (_e507 + _e506);
                let _e509 = stride;
                stride = (_e509 * 1.75f);
                let _e511 = p_12;
                let _e512 = l_3;
                let _e513 = at_7;
                let _e514 = stride;
                param_124 = (_e511 + (_e512 * (_e513 + (0.5f * _e514))));
                param_125 = 2i;
                let _e519 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_124), (&param_125));
                let _e521 = stride;
                let _e523 = depth_2;
                depth_2 = (_e523 + (_e519.x * _e521));
                let _e525 = stride;
                let _e526 = at_7;
                at_7 = (_e526 + _e525);
                let _e528 = stride;
                stride = (_e528 * 1.75f);
                let _e530 = p_12;
                let _e531 = l_3;
                let _e532 = at_7;
                let _e533 = stride;
                param_126 = (_e530 + (_e531 * (_e532 + (0.5f * _e533))));
                param_127 = 1i;
                let _e538 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_126), (&param_127));
                let _e540 = stride;
                let _e542 = depth_2;
                depth_2 = (_e542 + (_e538.x * _e540));
                let _e544 = stride;
                let _e545 = at_7;
                at_7 = (_e545 + _e544);
                let _e547 = stride;
                stride = (_e547 * 1.75f);
                let _e549 = p_12;
                let _e550 = l_3;
                let _e551 = at_7;
                let _e552 = stride;
                param_128 = (_e549 + (_e550 * (_e551 + (0.5f * _e552))));
                param_129 = 1i;
                let _e557 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_128), (&param_129));
                let _e559 = stride;
                let _e561 = depth_2;
                depth_2 = (_e561 + (_e557.x * _e559));
                let _e563 = stride;
                let _e564 = at_7;
                at_7 = (_e564 + _e563);
                let _e566 = stride;
                stride = (_e566 * 1.75f);
                let _e568 = p_12;
                let _e569 = l_3;
                let _e570 = at_7;
                let _e571 = stride;
                param_130 = (_e568 + (_e569 * (_e570 + (0.5f * _e571))));
                param_131 = 1i;
                let _e576 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_130), (&param_131));
                let _e578 = stride;
                let _e580 = depth_2;
                depth_2 = (_e580 + (_e576.x * _e578));
                let _e582 = stride;
                let _e583 = at_7;
                at_7 = (_e583 + _e582);
                let _e585 = stride;
                stride = (_e585 * 1.75f);
                let _e587 = p_12;
                let _e588 = l_3;
                let _e589 = at_7;
                let _e590 = stride;
                param_132 = (_e587 + (_e588 * (_e589 + (0.5f * _e590))));
                param_133 = 1i;
                let _e595 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_132), (&param_133));
                let _e597 = stride;
                let _e599 = depth_2;
                depth_2 = (_e599 + (_e595.x * _e597));
                let _e601 = stride;
                let _e602 = at_7;
                at_7 = (_e602 + _e601);
                let _e604 = stride;
                stride = (_e604 * 1.75f);
            }
            let _e606 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e606))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e611 = sun_1;
            let _e612 = beam;
            let _e613 = round_;
            lit_2 = (_e611 * dot(_e612, _e613));
            let _e618 = unnamed_1.fogData[5i];
            let _e622 = unnamed_1.fogData[52i];
            let _e626 = here[1u];
            let _e632 = lit_2;
            lit_2 = (_e632 + ((_e618.xyz + _e622.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e626))))));
            let _e634 = density_1;
            let _e636 = dt;
            pass_ = exp((-(_e634) * _e636));
            let _e639 = clear;
            let _e640 = pass_;
            share_2 = (_e639 * (1f - _e640));
            let _e643 = share_2;
            let _e644 = lit_2;
            let _e646 = light_1;
            light_1 = (_e646 + (_e644 * _e643));
            let _e648 = share_2;
            let _e649 = p_12;
            let _e650 = (*eye_1);
            let _e653 = far;
            far = (_e653 + (_e648 * distance(_e649, _e650)));
            let _e655 = pass_;
            let _e656 = clear;
            clear = (_e656 * _e655);
            continue;
        } else {
            break;
        }
        continuing {
            let _e658 = k_2;
            k_2 = (_e658 + 1i);
        }
    }
    let _e660 = clear;
    cover_1 = (1f - _e660);
    let _e662 = cover_1;
    if (_e662 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e664 = far;
    let _e665 = cover_1;
    let _e670 = unnamed_1.fogData[49i][2u];
    away = ((_e664 / _e665) / _e670);
    let _e672 = away;
    let _e674 = away;
    let _e677 = away;
    seen_2 = (exp(((-6f * _e672) * _e674)) * (1f - smoothstep(0.75f, 1f, _e677)));
    let _e681 = light_1;
    let _e682 = seen_2;
    let _e683 = (_e681 * _e682);
    let _e684 = cover_1;
    let _e685 = seen_2;
    return vec4<f32>(_e683.x, _e683.y, _e683.z, (1f - (_e684 * _e685)));
}

fn cloudPicture_u0028_vf2_u003b(uv_5: ptr<function, vec2<f32>>) -> vec4<f32> {
    var size_4: vec2<f32>;
    var at_8: vec2<f32>;
    var f_4: vec2<f32>;
    var g_4: vec2<f32>;
    var a_7: vec2<f32>;
    var b_2: vec2<f32>;
    var d_3: vec2<f32>;
    var c_6: vec2<f32>;
    var low: vec2<f32>;
    var high: vec2<f32>;
    var first_3: vec2<f32>;
    var second: vec2<f32>;

    let _e268 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e268));
    let _e271 = (*uv_5);
    let _e272 = size_4;
    at_8 = ((_e271 * _e272) - vec2(0.5f));
    let _e276 = at_8;
    f_4 = fract(_e276);
    let _e278 = f_4;
    let _e279 = at_8;
    at_8 = (_e279 - _e278);
    let _e281 = f_4;
    g_4 = (vec2(1f) - _e281);
    let _e284 = g_4;
    let _e285 = g_4;
    let _e287 = g_4;
    a_7 = (((_e284 * _e285) * _e287) / vec2(6f));
    let _e291 = f_4;
    let _e293 = f_4;
    let _e295 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e291 * 0.5f) * _e293) * (vec2(2f) - _e295)));
    let _e301 = f_4;
    let _e302 = f_4;
    let _e304 = f_4;
    d_3 = (((_e301 * _e302) * _e304) / vec2(6f));
    let _e308 = a_7;
    let _e311 = b_2;
    let _e313 = d_3;
    c_6 = (((vec2(1f) - _e308) - _e311) - _e313);
    let _e315 = a_7;
    let _e316 = b_2;
    low = (_e315 + _e316);
    let _e318 = c_6;
    let _e319 = d_3;
    high = (_e318 + _e319);
    let _e321 = at_8;
    let _e324 = b_2;
    let _e325 = low;
    let _e328 = size_4;
    first_3 = (((_e321 - vec2(0.5f)) + (_e324 / _e325)) / _e328);
    let _e330 = at_8;
    let _e333 = d_3;
    let _e334 = high;
    let _e337 = size_4;
    second = (((_e330 + vec2(1.5f)) + (_e333 / _e334)) / _e337);
    let _e340 = low[1u];
    let _e342 = low[0u];
    let _e343 = first_3;
    let _e344 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e343, 0f);
    let _e347 = high[0u];
    let _e349 = second[0u];
    let _e351 = first_3[1u];
    let _e353 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e349, _e351), 0f);
    let _e358 = high[1u];
    let _e360 = low[0u];
    let _e362 = first_3[0u];
    let _e364 = second[1u];
    let _e366 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e362, _e364), 0f);
    let _e369 = high[0u];
    let _e370 = second;
    let _e371 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e370, 0f);
    return ((((_e344 * _e342) + (_e353 * _e347)) * _e340) + (((_e366 * _e360) + (_e371 * _e369)) * _e358));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e265 = unnamed_1.fogData[6i][0u];
    let _e267 = (*eye_2)[1u];
    low_1 = (_e265 - _e267);
    let _e269 = low_1;
    let _e273 = unnamed_1.fogData[6i][1u];
    high_1 = (_e269 + _e273);
    let _e276 = (*ray_7)[1u];
    if (abs(_e276) < 0.00001f) {
        let _e279 = low_1;
        let _e281 = high_1;
        if ((_e279 < 0f) && (_e281 > 0f)) {
            let _e287 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e287);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e289 = local_24;
        return _e289;
    }
    let _e290 = low_1;
    let _e292 = (*ray_7)[1u];
    a_8 = (_e290 / _e292);
    let _e294 = high_1;
    let _e296 = (*ray_7)[1u];
    b_3 = (_e294 / _e296);
    let _e298 = a_8;
    let _e299 = b_3;
    let _e302 = a_8;
    let _e303 = b_3;
    let _e308 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e298, _e299), 0f), min(max(_e302, _e303), _e308));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_134: vec2<f32>;
    var param_135: vec2<f32>;
    var param_136: vec2<f32>;
    var param_137: vec2<f32>;

    let _e262 = (*p_13);
    q_5 = floor(_e262);
    let _e264 = (*p_13);
    f_5 = fract(_e264);
    let _e266 = f_5;
    let _e267 = f_5;
    let _e269 = f_5;
    f_5 = ((_e266 * _e267) * (vec2(3f) - (_e269 * 2f)));
    let _e274 = q_5;
    param_134 = _e274;
    let _e275 = hash21_u0028_vf2_u003b((&param_134));
    let _e276 = q_5;
    param_135 = (_e276 + vec2<f32>(1f, 0f));
    let _e278 = hash21_u0028_vf2_u003b((&param_135));
    let _e280 = f_5[0u];
    let _e282 = q_5;
    param_136 = (_e282 + vec2<f32>(0f, 1f));
    let _e284 = hash21_u0028_vf2_u003b((&param_136));
    let _e285 = q_5;
    param_137 = (_e285 + vec2<f32>(1f, 1f));
    let _e287 = hash21_u0028_vf2_u003b((&param_137));
    let _e289 = f_5[0u];
    let _e292 = f_5[1u];
    return mix(mix(_e275, _e278, _e280), mix(_e284, _e287, _e289), _e292);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e257 = (*v_1);
    let _e258 = (*q_6);
    let _e260 = (*q_6);
    let _e262 = (*v_1);
    let _e265 = (*q_6)[3u];
    let _e266 = (*v_1);
    return (_e257 + (cross(_e258.xyz, (cross(_e260.xyz, _e262) + (_e266 * _e265))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_25: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_138: vec4<f32>;
    var param_139: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_140: vec2<f32>;
    var param_141: vec2<f32>;

    let _e272 = (*v_2);
    let _e278 = unnamed_1.fogData[((8i + (5i * _e272)) + 0i)];
    sphere = _e278;
    let _e279 = (*v_2);
    let _e285 = unnamed_1.fogData[((8i + (5i * _e279)) + 2i)];
    motion = _e285;
    let _e286 = (*v_2);
    let _e292 = unnamed_1.fogData[((8i + (5i * _e286)) + 4i)];
    box = _e292;
    let _e293 = (*p_14);
    let _e294 = sphere;
    local_25 = (_e293 - _e294.xyz);
    let _e297 = local_25;
    let _e298 = local_25;
    let _e301 = sphere[3u];
    let _e303 = sphere[3u];
    r2_1 = (dot(_e297, _e298) / (_e301 * _e303));
    let _e306 = (*v_2);
    let _e313 = unnamed_1.fogData[((8i + (5i * _e306)) + 1i)][3u];
    density_2 = _e313;
    let _e314 = r2_1;
    let _e316 = density_2;
    if ((_e314 >= 1f) || (_e316 <= 0f)) {
        return 0f;
    }
    let _e320 = box[0u];
    if (_e320 > 0f) {
        let _e322 = box;
        let _e324 = (*v_2);
        let _e330 = unnamed_1.fogData[((8i + (5i * _e324)) + 3i)];
        param_138 = _e330;
        let _e331 = local_25;
        param_139 = _e331;
        let _e332 = turn_u0028_vf4_u003b_vf3_u003b((&param_138), (&param_139));
        inside_4 = (_e322.xyz - abs(_e332));
        let _e335 = inside_4;
        if any((_e335 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e338 = box;
        let _e341 = box[3u];
        let _e346 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e338.xyz, vec3(_e341)), vec3(0.000001f)), _e346);
        let _e349 = edge_2[0u];
        let _e351 = edge_2[1u];
        let _e354 = edge_2[2u];
        let _e356 = density_2;
        density_2 = (_e356 * ((_e349 * _e351) * _e354));
    } else {
        let _e358 = r2_1;
        let _e360 = r2_1;
        let _e363 = density_2;
        density_2 = (_e363 * ((1f - _e358) * (1f - _e360)));
    }
    let _e366 = motion[3u];
    if (_e366 > 0f) {
        let _e368 = local_25;
        let _e369 = motion;
        let _e371 = (*time_2);
        let _e375 = sphere[3u];
        w = ((_e368 - (_e369.xyz * _e371)) * (3f / _e375));
        let _e378 = w;
        param_140 = (_e378.xz + vec2(1.7f));
        let _e382 = noise2_u0028_vf2_u003b((&param_140));
        let _e383 = w;
        param_141 = ((_e383.xy * 1.3f) + vec2(4.1f));
        let _e388 = noise2_u0028_vf2_u003b((&param_141));
        billow = (0.5f * (_e382 + _e388));
        let _e391 = billow;
        let _e395 = motion[3u];
        let _e397 = density_2;
        density_2 = (_e397 * mix(1f, (0.3f + (1.4f * _e391)), _e395));
    }
    let _e399 = density_2;
    return _e399;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e256 = (*p_15);
    (*p_15) = fract((_e256 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e259 = (*p_15);
    let _e260 = (*p_15);
    let _e265 = (*p_15);
    (*p_15) = (_e265 + vec3(dot(_e259, (_e260.yzx + vec3(33.33f)))));
    let _e269 = (*p_15)[0u];
    let _e271 = (*p_15)[1u];
    let _e274 = (*p_15)[2u];
    return fract(((_e269 + _e271) * _e274));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var high_2: vec4<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var c_7: vec4<f32>;

    let _e269 = (*p_16);
    q_7 = floor(_e269);
    let _e271 = (*p_16);
    f_6 = fract(_e271);
    let _e273 = f_6;
    let _e274 = f_6;
    let _e276 = f_6;
    f_6 = ((_e273 * _e274) * (vec3(3f) - (_e276 * 2f)));
    let _e281 = q_7;
    param_142 = _e281;
    let _e282 = hash31_u0028_vf3_u003b((&param_142));
    let _e283 = q_7;
    param_143 = (_e283 + vec3<f32>(1f, 0f, 0f));
    let _e285 = hash31_u0028_vf3_u003b((&param_143));
    let _e286 = q_7;
    param_144 = (_e286 + vec3<f32>(0f, 1f, 0f));
    let _e288 = hash31_u0028_vf3_u003b((&param_144));
    let _e289 = q_7;
    param_145 = (_e289 + vec3<f32>(1f, 1f, 0f));
    let _e291 = hash31_u0028_vf3_u003b((&param_145));
    low_2 = vec4<f32>(_e282, _e285, _e288, _e291);
    let _e293 = q_7;
    param_146 = (_e293 + vec3<f32>(0f, 0f, 1f));
    let _e295 = hash31_u0028_vf3_u003b((&param_146));
    let _e296 = q_7;
    param_147 = (_e296 + vec3<f32>(1f, 0f, 1f));
    let _e298 = hash31_u0028_vf3_u003b((&param_147));
    let _e299 = q_7;
    param_148 = (_e299 + vec3<f32>(0f, 1f, 1f));
    let _e301 = hash31_u0028_vf3_u003b((&param_148));
    let _e302 = q_7;
    param_149 = (_e302 + vec3<f32>(1f, 1f, 1f));
    let _e304 = hash31_u0028_vf3_u003b((&param_149));
    high_2 = vec4<f32>(_e295, _e298, _e301, _e304);
    let _e306 = low_2;
    let _e307 = high_2;
    let _e309 = f_6[2u];
    c_7 = mix(_e306, _e307, vec4(_e309));
    let _e313 = c_7[0u];
    let _e315 = c_7[1u];
    let _e317 = f_6[0u];
    let _e320 = c_7[2u];
    let _e322 = c_7[3u];
    let _e324 = f_6[0u];
    let _e327 = f_6[1u];
    return mix(mix(_e313, _e315, _e317), mix(_e320, _e322, _e324), _e327);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e261 = unnamed_1.fogData[53i][3u];
    let _e264 = (*at_9)[0u];
    let _e269 = (*at_9)[1u];
    let _e271 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e261) + (_e264 >> u32(1i))), _e269), 0i);
    pair = _e271;
    let _e273 = (*at_9)[0u];
    if ((_e273 & 1i) == 0i) {
        let _e276 = pair;
        local_26 = _e276.xy;
    } else {
        let _e278 = pair;
        local_26 = _e278.zw;
    }
    let _e280 = local_26;
    return _e280;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_150: vec2<i32>;
    var param_151: vec2<i32>;
    var param_152: vec2<i32>;
    var param_153: vec2<i32>;
    var phi_3160_: bool;

    let _e264 = (*p_17);
    let _e267 = unnamed_1.fogData[53i];
    let _e273 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e264 - _e267.xy) * _e273);
    let _e278 = unnamed_1.fogData[57i][2u];
    last = (_e278 - 1f);
    let _e280 = at_10;
    let _e282 = any((_e280 < vec2<f32>(0f, 0f)));
    phi_3160_ = _e282;
    if !(_e282) {
        let _e284 = at_10;
        let _e285 = last;
        phi_3160_ = any((_e284 >= vec2(_e285)));
    }
    let _e290 = phi_3160_;
    if _e290 {
        return vec2<f32>(0f, 0f);
    }
    let _e291 = at_10;
    q_8 = vec2<i32>(_e291);
    let _e293 = at_10;
    let _e294 = q_8;
    f_7 = (_e293 - vec2<f32>(_e294));
    let _e297 = q_8;
    param_150 = _e297;
    let _e298 = mistPoint_u0028_vi2_u003b((&param_150));
    let _e299 = q_8;
    param_151 = (_e299 + vec2<i32>(1i, 0i));
    let _e301 = mistPoint_u0028_vi2_u003b((&param_151));
    let _e303 = f_7[0u];
    let _e306 = q_8;
    param_152 = (_e306 + vec2<i32>(0i, 1i));
    let _e308 = mistPoint_u0028_vi2_u003b((&param_152));
    let _e309 = q_8;
    param_153 = (_e309 + vec2<i32>(1i, 1i));
    let _e311 = mistPoint_u0028_vi2_u003b((&param_153));
    let _e313 = f_7[0u];
    let _e317 = f_7[1u];
    return mix(mix(_e298, _e301, vec2(_e303)), mix(_e308, _e311, vec2(_e313)), vec2(_e317));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_154: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_155: vec3<f32>;
    var fine: f32;
    var param_156: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_5: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off: f32;
    var phi_3240_: bool;

    let _e279 = unnamed_1.fogData[54i][2u];
    if (_e279 <= 0f) {
        return 0f;
    }
    let _e281 = (*p_18);
    param_154 = _e281.xz;
    let _e283 = mistAt_u0028_vf2_u003b((&param_154));
    here_1 = _e283;
    let _e287 = unnamed_1.fogData[54i][1u];
    soft = _e287;
    let _e291 = unnamed_1.fogData[54i][3u];
    uneven = _e291;
    let _e293 = here_1[0u];
    let _e297 = unnamed_1.fogData[54i][0u];
    let _e300 = (*p_18)[1u];
    below = ((_e293 + _e297) - _e300);
    let _e303 = here_1[1u];
    let _e304 = (_e303 <= 0f);
    phi_3240_ = _e304;
    if !(_e304) {
        let _e306 = below;
        let _e307 = uneven;
        let _e309 = soft;
        phi_3240_ = (_e306 <= (-(_e307) * _e309));
    }
    let _e313 = phi_3240_;
    if _e313 {
        return 0f;
    }
    let _e317 = unnamed_1.fogData[54i][2u];
    let _e319 = here_1[1u];
    density_3 = (_e317 * _e319);
    let _e321 = uneven;
    if (_e321 > 0f) {
        let _e324 = (*p_18)[0u];
        let _e326 = (*p_18)[1u];
        let _e329 = (*p_18)[2u];
        let _e334 = unnamed_1.fogData[55i][2u];
        let _e339 = unnamed_1.fogData[55i][0u];
        let _e343 = unnamed_1.fogData[55i][3u];
        let _e347 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e324, (2.2f * _e326), _e329) * _e334) - vec3<f32>(_e339, _e343, _e347));
        let _e350 = w_1;
        param_155 = _e350;
        let _e351 = noise3_u0028_vf3_u003b((&param_155));
        broad = _e351;
        let _e352 = w_1;
        let _e354 = broad;
        let _e359 = unnamed_1.fogData[55i][3u];
        param_156 = ((_e352 * 2.7f) + vec3<f32>((3.1f + _e354), (0.6f * _e359), 7.7f));
        let _e363 = noise3_u0028_vf3_u003b((&param_156));
        fine = _e363;
        let _e364 = broad;
        let _e366 = fine;
        billow_1 = ((0.65f * _e364) + (0.35f * _e366));
        let _e369 = uneven;
        let _e370 = soft;
        let _e372 = billow_1;
        let _e376 = below;
        below = (_e376 + ((_e369 * _e370) * ((2.4f * _e372) - 1.4f)));
        let _e378 = billow_1;
        let _e381 = uneven;
        let _e383 = density_3;
        density_3 = (_e383 * mix(1f, (smoothstep(0.22f, 0.72f, _e378) * 1.5f), _e381));
    }
    let _e385 = soft;
    let _e386 = below;
    let _e388 = density_3;
    density_3 = (_e388 * smoothstep(0f, _e385, _e386));
    let _e393 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e393);
    i_6 = 0i;
    loop {
        let _e395 = i_6;
        if (_e395 < 6i) {
            let _e397 = i_6;
            let _e398 = wakes;
            if (_e397 >= _e398) {
                break;
            }
            let _e400 = i_6;
            let _e406 = unnamed_1.fogData[((56i + (2i * _e400)) + 0i)];
            way = _e406;
            let _e407 = i_6;
            let _e413 = unnamed_1.fogData[((56i + (2i * _e407)) + 1i)];
            size_5 = _e413;
            let _e414 = way;
            let _e416 = way;
            along_1 = (_e414.zw - _e416.xy);
            let _e419 = (*p_18);
            let _e421 = way;
            from_ = (_e419.xz - _e421.xy);
            let _e424 = from_;
            let _e425 = along_1;
            let _e427 = along_1;
            let _e428 = along_1;
            t_3 = clamp((dot(_e424, _e425) / max(dot(_e427, _e428), 0.000001f)), 0f, 1f);
            let _e433 = from_;
            let _e434 = along_1;
            let _e435 = t_3;
            let _e440 = size_5[0u];
            off = (length((_e433 - (_e434 * _e435))) / _e440);
            let _e443 = size_5[1u];
            let _e444 = t_3;
            let _e448 = off;
            let _e453 = density_3;
            density_3 = (_e453 * (1f - ((_e443 * (1f - (0.8f * _e444))) * (1f - smoothstep(0.35f, 1f, _e448)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e455 = i_6;
            i_6 = (_e455 + 1i);
        }
    }
    let _e457 = density_3;
    return _e457;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_157: vec4<f32>;
    var param_158: vec3<f32>;
    var along_2: vec3<f32>;
    var param_159: vec4<f32>;
    var param_160: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e270 = (*v_3);
    let _e276 = unnamed_1.fogData[((8i + (5i * _e270)) + 4i)];
    size_6 = _e276.xyz;
    let _e278 = (*v_3);
    let _e282 = (*eye_3);
    let _e283 = (*v_3);
    let _e289 = unnamed_1.fogData[((8i + (5i * _e283)) + 0i)];
    let _e294 = unnamed_1.fogData[((8i + (5i * _e278)) + 3i)];
    param_157 = _e294;
    param_158 = (_e282 - _e289.xyz);
    let _e295 = turn_u0028_vf4_u003b_vf3_u003b((&param_157), (&param_158));
    from_1 = _e295;
    let _e296 = (*v_3);
    let _e302 = unnamed_1.fogData[((8i + (5i * _e296)) + 3i)];
    param_159 = _e302;
    let _e303 = (*ray_8);
    param_160 = _e303;
    let _e304 = turn_u0028_vf4_u003b_vf3_u003b((&param_159), (&param_160));
    along_2 = _e304;
    let _e305 = along_2;
    let _e306 = along_2;
    along_2 = select(_e305, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e306) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e310 = size_6;
    let _e312 = from_1;
    let _e314 = along_2;
    a_9 = ((-(_e310) - _e312) / _e314);
    let _e316 = size_6;
    let _e317 = from_1;
    let _e319 = along_2;
    b_4 = ((_e316 - _e317) / _e319);
    let _e321 = a_9;
    let _e322 = b_4;
    near_1 = min(_e321, _e322);
    let _e324 = a_9;
    let _e325 = b_4;
    far_1 = max(_e324, _e325);
    let _e328 = near_1[0u];
    let _e330 = near_1[1u];
    let _e333 = near_1[2u];
    let _e337 = far_1[0u];
    let _e339 = far_1[1u];
    let _e342 = far_1[2u];
    let _e343 = (*limit_1);
    return vec2<f32>(max(max(_e328, _e330), max(_e333, 0f)), min(min(_e337, _e339), min(_e342, _e343)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_161: i32;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: f32;

    let _e266 = (*limit_2);
    span_1 = vec2<f32>(_e266, 0f);
    v_4 = 0i;
    loop {
        let _e268 = v_4;
        if (_e268 < 8i) {
            let _e270 = v_4;
            let _e271 = (*volumes);
            if (_e270 >= _e271) {
                break;
            }
            let _e273 = v_4;
            let _e280 = unnamed_1.fogData[((8i + (5i * _e273)) + 4i)][0u];
            if (_e280 <= 0f) {
                continue;
            }
            let _e282 = v_4;
            param_161 = _e282;
            let _e283 = (*eye_4);
            param_162 = _e283;
            let _e284 = (*ray_9);
            param_163 = _e284;
            let _e285 = (*limit_2);
            param_164 = _e285;
            let _e286 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_161), (&param_162), (&param_163), (&param_164));
            part_1 = _e286;
            let _e288 = part_1[1u];
            let _e290 = part_1[0u];
            if (_e288 > _e290) {
                let _e293 = span_1[0u];
                let _e295 = part_1[0u];
                let _e298 = span_1[1u];
                let _e300 = part_1[1u];
                span_1 = vec2<f32>(min(_e293, _e295), max(_e298, _e300));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e303 = v_4;
            v_4 = (_e303 + 1i);
        }
    }
    let _e305 = span_1;
    return _e305;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, t_4: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_2: f32;
    var rise_1: f32;
    var to: f32;
    var a_10: f32;
    var local_27: f32;
    var b_5: f32;
    var local_28: f32;

    let _e269 = unnamed_1.fogData[3i][1u];
    k_3 = _e269;
    let _e271 = (*eye_5)[1u];
    let _e275 = unnamed_1.fogData[3i][0u];
    from_2 = (_e271 - _e275);
    let _e278 = (*ray_10)[1u];
    let _e279 = (*t_4);
    rise_1 = (_e278 * _e279);
    let _e281 = from_2;
    let _e282 = rise_1;
    to = (_e281 + _e282);
    let _e284 = rise_1;
    let _e286 = k_3;
    if ((abs(_e284) * _e286) < 0.01f) {
        let _e292 = unnamed_1.fogData[2i][3u];
        let _e293 = k_3;
        let _e295 = from_2;
        let _e296 = rise_1;
        let _e303 = (*t_4);
        return ((_e292 * exp((-(_e293) * max((_e295 + (0.5f * _e296)), 0f)))) * _e303);
    }
    let _e305 = from_2;
    if (_e305 > 0f) {
        let _e307 = k_3;
        let _e309 = from_2;
        let _e313 = k_3;
        local_27 = ((1f - exp((-(_e307) * _e309))) / _e313);
    } else {
        let _e315 = from_2;
        local_27 = _e315;
    }
    let _e316 = local_27;
    a_10 = _e316;
    let _e317 = to;
    if (_e317 > 0f) {
        let _e319 = k_3;
        let _e321 = to;
        let _e325 = k_3;
        local_28 = ((1f - exp((-(_e319) * _e321))) / _e325);
    } else {
        let _e327 = to;
        local_28 = _e327;
    }
    let _e328 = local_28;
    b_5 = _e328;
    let _e332 = unnamed_1.fogData[2i][3u];
    let _e333 = b_5;
    let _e334 = a_10;
    let _e338 = (*ray_10)[1u];
    return ((_e332 * (_e333 - _e334)) / _e338);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_3: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e264 = (*from_3);
    let _e265 = (*ray_11);
    t_5 = -(dot(_e264, _e265));
    apart = 0f;
    n_3 = 0i;
    loop {
        let _e268 = n_3;
        if (_e268 < 3i) {
            let _e270 = (*from_3);
            let _e271 = (*ray_11);
            let _e272 = t_5;
            p_19 = (_e270 + (_e271 * _e272));
            let _e275 = (*side_4);
            let _e276 = p_19;
            let _e277 = (*side_4);
            let _e279 = (*side_4);
            let _e280 = (*side_4);
            let _e285 = (*rise_2);
            let _e286 = p_19;
            let _e287 = (*rise_2);
            let _e289 = (*rise_2);
            let _e290 = (*rise_2);
            q_9 = ((_e275 * clamp((dot(_e276, _e277) / dot(_e279, _e280)), -1f, 1f)) + (_e285 * clamp((dot(_e286, _e287) / dot(_e289, _e290)), -1f, 1f)));
            let _e296 = q_9;
            let _e297 = (*from_3);
            let _e299 = (*ray_11);
            t_5 = dot((_e296 - _e297), _e299);
            let _e301 = (*from_3);
            let _e302 = (*ray_11);
            let _e303 = t_5;
            let _e306 = q_9;
            apart = length(((_e301 + (_e302 * _e303)) - _e306));
            continue;
        } else {
            break;
        }
        continuing {
            let _e309 = n_3;
            n_3 = (_e309 + 1i);
        }
    }
    let _e311 = t_5;
    let _e312 = apart;
    return vec2<f32>(_e311, _e312);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_4: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_3: f32;
    var start: f32;
    var c2_: f32;
    var a_11: f32;
    var b_6: f32;
    var c_8: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_29: vec2<f32>;
    var local_30: vec2<f32>;

    let _e273 = (*axis_2);
    let _e274 = (*ray_12);
    along_3 = dot(_e273, _e274);
    let _e276 = (*axis_2);
    let _e277 = (*from_4);
    start = dot(_e276, _e277);
    let _e279 = (*cosine);
    let _e280 = (*cosine);
    c2_ = (_e279 * _e280);
    let _e282 = along_3;
    let _e283 = along_3;
    let _e285 = c2_;
    a_11 = ((_e282 * _e283) - _e285);
    let _e287 = along_3;
    let _e288 = start;
    let _e290 = c2_;
    let _e291 = (*ray_12);
    let _e292 = (*from_4);
    b_6 = ((_e287 * _e288) - (_e290 * dot(_e291, _e292)));
    let _e296 = start;
    let _e297 = start;
    let _e299 = c2_;
    let _e300 = (*from_4);
    let _e301 = (*from_4);
    c_8 = ((_e296 * _e297) - (_e299 * dot(_e300, _e301)));
    let _e305 = a_11;
    if (abs(_e305) < 0.00001f) {
        let _e308 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e308 < 0f));
    }
    let _e311 = b_6;
    let _e312 = b_6;
    let _e314 = a_11;
    let _e315 = c_8;
    root = ((_e311 * _e312) - (_e314 * _e315));
    let _e318 = root;
    if (_e318 <= 0f) {
        let _e320 = a_11;
        let _e322 = (*span_2);
        return select(_e322, vec2<f32>(1f, 0f), vec2((_e320 < 0f)));
    }
    let _e325 = root;
    root = sqrt(_e325);
    let _e327 = b_6;
    let _e329 = root;
    let _e331 = a_11;
    first_4 = ((-(_e327) - _e329) / _e331);
    let _e333 = b_6;
    let _e335 = root;
    let _e337 = a_11;
    second_1 = ((-(_e333) + _e335) / _e337);
    let _e339 = first_4;
    let _e340 = second_1;
    lo_1 = min(_e339, _e340);
    let _e342 = first_4;
    let _e343 = second_1;
    hi_1 = max(_e342, _e343);
    let _e345 = a_11;
    if (_e345 < 0f) {
        let _e347 = start;
        let _e348 = along_3;
        let _e350 = lo_1;
        let _e351 = hi_1;
        if ((_e347 + ((_e348 * 0.5f) * (_e350 + _e351))) > 0f) {
            let _e357 = (*span_2)[0u];
            let _e358 = lo_1;
            let _e361 = (*span_2)[1u];
            let _e362 = hi_1;
            local_29 = vec2<f32>(max(_e357, _e358), min(_e361, _e362));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e365 = local_29;
        return _e365;
    }
    let _e366 = along_3;
    if (_e366 > 0f) {
        let _e369 = (*span_2)[0u];
        let _e370 = hi_1;
        let _e373 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e369, _e370), _e373);
    } else {
        let _e376 = (*span_2)[0u];
        let _e378 = (*span_2)[1u];
        let _e379 = lo_1;
        local_30 = vec2<f32>(_e376, min(_e378, _e379));
    }
    let _e382 = local_30;
    return _e382;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_2: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_3: f32;
    var below_1: f32;
    var local_31: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var direct: bool;
    var slice_1: i32;
    var local_32: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_165: i32;
    var entry_1: vec2<f32>;
    var local_33: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_34: i32;
    var param_166: i32;
    var source_1: vec4<f32>;
    var param_167: i32;
    var from_5: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_35: i32;
    var settings_1: vec4<f32>;
    var param_168: i32;
    var intensity_1: vec4<f32>;
    var param_169: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_36: vec4<f32>;
    var param_170: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_171: i32;
    var param_172: vec2<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_177: i32;
    var param_178: i32;
    var nearest: vec2<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var a_12: f32;
    var b_7: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var smoothTaps: i32;
    var nearest_1: f32;
    var reaches: f32;
    var last_1: i32;
    var local_37: i32;
    var n_4: i32;
    var place_1: f32;
    var local_38: f32;
    var local_39: f32;
    var local_40: f32;
    var local_41: f32;
    var x_3: f32;
    var t_6: f32;
    var y_4: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_20: vec3<f32>;
    var light_2: f32;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var param_187: f32;
    var angle_3: f32;
    var local_42: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_43: f32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: f32;
    var local_44: f32;
    var open: bool;
    var local_45: f32;
    var param_191: vec3<f32>;
    var param_192: i32;
    var local_46: f32;
    var param_193: vec3<f32>;
    var param_194: i32;
    var param_195: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_47: f32;
    var local_48: f32;
    var after: f32;
    var local_49: f32;
    var thicker: f32;
    var local_50: f32;
    var param_196: f32;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var param_200: f32;
    var weight: f32;
    var local_51: f32;
    var local_52: f32;
    var param_201: i32;
    var param_202: f32;
    var param_203: f32;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var phi_4550_: bool;
    var phi_4785_: bool;
    var phi_5291_: bool;

    let _e406 = unnamed.localLights[1i];
    grid_1 = _e406;
    let _e409 = unnamed.localLights[2i];
    slices_1 = _e409;
    let _e413 = unnamed_1.fogData[3i][2u];
    g_5 = _e413;
    let _e417 = unnamed_1.fogData[3i][1u];
    k_4 = _e417;
    let _e419 = (*eye_6)[1u];
    let _e423 = unnamed_1.fogData[3i][0u];
    low_3 = (_e419 - _e423);
    let _e425 = low_3;
    if (_e425 > 0f) {
        let _e427 = k_4;
        let _e429 = low_3;
        let _e433 = k_4;
        local_31 = ((1f - exp((-(_e427) * _e429))) / _e433);
    } else {
        let _e435 = low_3;
        local_31 = _e435;
    }
    let _e436 = local_31;
    below_1 = _e436;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e440 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e440) / 2i)), 8i, 40i);
    let _e448 = unnamed_1.fogData[50i][2u];
    direct = (_e448 > 0.5f);
    slice_1 = 0i;
    loop {
        let _e450 = slice_1;
        let _e451 = direct;
        if _e451 {
            local_32 = 1i;
        } else {
            let _e453 = grid_1[2u];
            local_32 = i32(_e453);
        }
        let _e455 = local_32;
        if (_e450 < _e455) {
            first_5 = 0i;
            let _e460 = unnamed.localLights[0i][0u];
            count_3 = i32(_e460);
            let _e462 = direct;
            if !(_e462) {
                let _e464 = slice_1;
                let _e465 = (_e464 > 0i);
                phi_4550_ = _e465;
                if _e465 {
                    let _e467 = slices_1[0u];
                    let _e468 = slice_1;
                    let _e471 = slices_1[1u];
                    let _e475 = (*limit_3);
                    phi_4550_ = ((_e467 * exp((f32(_e468) / _e471))) > _e475);
                }
                let _e478 = phi_4550_;
                if _e478 {
                    break;
                }
                let _e479 = slice_1;
                let _e481 = grid_1[1u];
                let _e485 = (*tile_3)[1u];
                let _e488 = grid_1[0u];
                let _e492 = (*tile_3)[0u];
                cluster_1 = ((((_e479 * i32(_e481)) + _e485) * i32(_e488)) + _e492);
                let _e495 = grid_1[3u];
                let _e497 = cluster_1;
                param_165 = (i32(_e495) + (_e497 / 2i));
                let _e500 = lightTexel_u0028_i1_u003b((&param_165));
                ranges_1 = _e500;
                let _e501 = cluster_1;
                if ((_e501 & 1i) == 0i) {
                    let _e504 = ranges_1;
                    local_33 = _e504.xy;
                } else {
                    let _e506 = ranges_1;
                    local_33 = _e506.zw;
                }
                let _e508 = local_33;
                entry_1 = _e508;
                let _e510 = entry_1[0u];
                first_5 = i32(_e510);
                let _e513 = entry_1[1u];
                count_3 = i32(_e513);
            }
            m = 0i;
            loop {
                let _e515 = m;
                let _e516 = count_3;
                if (_e515 < _e516) {
                    let _e518 = first_5;
                    let _e519 = m;
                    item_1 = (_e518 + _e519);
                    let _e521 = direct;
                    if _e521 {
                        let _e522 = item_1;
                        local_34 = _e522;
                    } else {
                        let _e524 = slices_1[2u];
                        let _e526 = item_1;
                        param_166 = (i32(_e524) + (_e526 / 4i));
                        let _e529 = lightTexel_u0028_i1_u003b((&param_166));
                        let _e530 = item_1;
                        let _e531 = (_e530 & 3i);
                        local_34 = i32(select(select(select(_e529[0i], _e529[1i], (1i == _e531)), _e529[2i], (2i == _e531)), _e529[3i], (3i == _e531)));
                    }
                    let _e547 = local_34;
                    i_7 = _e547;
                    let _e548 = i_7;
                    param_167 = (4i * _e548);
                    let _e550 = lightTexel_u0028_i1_u003b((&param_167));
                    source_1 = _e550;
                    let _e551 = (*eye_6);
                    let _e552 = source_1;
                    from_5 = (_e551 - _e552.xyz);
                    let _e555 = from_5;
                    let _e556 = (*ray_13);
                    middle = -(dot(_e555, _e556));
                    let _e560 = source_1[3u];
                    let _e562 = source_1[3u];
                    r2_2 = (_e560 * _e562);
                    let _e564 = from_5;
                    let _e565 = from_5;
                    let _e567 = middle;
                    let _e568 = middle;
                    near2_ = max((dot(_e564, _e565) - (_e567 * _e568)), 0f);
                    let _e572 = near2_;
                    let _e573 = r2_2;
                    if (_e572 >= _e573) {
                        continue;
                    }
                    let _e575 = r2_2;
                    let _e576 = near2_;
                    reach_1 = sqrt((_e575 - _e576));
                    let _e579 = middle;
                    let _e580 = reach_1;
                    let _e583 = middle;
                    let _e584 = reach_1;
                    let _e586 = (*limit_3);
                    span_3 = vec2<f32>(max((_e579 - _e580), 0f), min((_e583 + _e584), _e586));
                    let _e590 = span_3[1u];
                    let _e592 = span_3[0u];
                    if (_e590 <= _e592) {
                        continue;
                    }
                    let _e594 = direct;
                    if !(_e594) {
                        let _e597 = span_3[0u];
                        let _e599 = span_3[1u];
                        enter = mix(_e597, _e599, 0.001f);
                        let _e601 = enter;
                        let _e603 = slices_1[0u];
                        if (_e601 <= _e603) {
                            local_35 = 0i;
                        } else {
                            let _e605 = enter;
                            let _e607 = slices_1[0u];
                            let _e611 = slices_1[1u];
                            local_35 = i32(floor((log((_e605 / _e607)) * _e611)));
                        }
                        let _e615 = local_35;
                        home = _e615;
                        let _e616 = home;
                        let _e617 = slice_1;
                        if (_e616 != _e617) {
                            continue;
                        }
                    }
                    let _e619 = i_7;
                    param_168 = ((4i * _e619) + 3i);
                    let _e622 = lightTexel_u0028_i1_u003b((&param_168));
                    settings_1 = _e622;
                    let _e623 = i_7;
                    param_169 = ((4i * _e623) + 1i);
                    let _e626 = lightTexel_u0028_i1_u003b((&param_169));
                    intensity_1 = _e626;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e628 = settings_1[2u];
                    if (_e628 <= 0f) {
                        continue;
                    }
                    let _e631 = intensity_1[3u];
                    spot = (_e631 > 0.5f);
                    let _e634 = grid_1[3u];
                    let _e636 = i_7;
                    let _e640 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e634) + (3i * (_e636 - i32(_e640))));
                    let _e646 = intensity_1[3u];
                    if (abs((_e646 - 0.5f)) > 1f) {
                        let _e650 = moreAt;
                        param_170 = _e650;
                        let _e651 = lightTexel_u0028_i1_u003b((&param_170));
                        local_36 = _e651;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e652 = local_36;
                    more_2 = _e652;
                    let _e654 = more_2[1u];
                    own = _e654;
                    let _e655 = spot;
                    phi_4785_ = _e655;
                    if _e655 {
                        let _e657 = more_2[2u];
                        phi_4785_ = (_e657 > 0f);
                    }
                    let _e660 = phi_4785_;
                    area = _e660;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e661 = spot;
                    if _e661 {
                        let _e662 = i_7;
                        param_171 = ((4i * _e662) + 2i);
                        let _e665 = lightTexel_u0028_i1_u003b((&param_171));
                        cone_1 = _e665;
                        let _e667 = cone_1[3u];
                        if (_e667 > 0f) {
                            let _e669 = span_3;
                            param_172 = _e669;
                            let _e670 = from_5;
                            param_173 = _e670;
                            let _e671 = (*ray_13);
                            param_174 = _e671;
                            let _e672 = cone_1;
                            param_175 = _e672.xyz;
                            let _e675 = cone_1[3u];
                            param_176 = _e675;
                            let _e676 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
                            span_3 = _e676;
                        }
                        let _e678 = span_3[1u];
                        let _e680 = span_3[0u];
                        if (_e678 <= _e680) {
                            continue;
                        }
                    }
                    let _e682 = near2_;
                    h_3 = max(sqrt(_e682), 0.1f);
                    shift = 0f;
                    let _e685 = area;
                    if _e685 {
                        let _e686 = cone_1;
                        let _e688 = (*ray_13);
                        along_4 = dot(_e686.xyz, _e688);
                        let _e690 = cone_1;
                        let _e692 = from_5;
                        plane = -(dot(_e690.xyz, _e692));
                        let _e695 = along_4;
                        if (abs(_e695) < 0.00001f) {
                            let _e698 = plane;
                            if (_e698 > 0f) {
                                continue;
                            }
                        } else {
                            let _e700 = along_4;
                            if (_e700 > 0f) {
                                let _e703 = span_3[0u];
                                let _e704 = plane;
                                let _e705 = along_4;
                                span_3[0u] = max(_e703, (_e704 / _e705));
                            } else {
                                let _e710 = span_3[1u];
                                let _e711 = plane;
                                let _e712 = along_4;
                                span_3[1u] = min(_e710, (_e711 / _e712));
                            }
                        }
                        let _e717 = span_3[1u];
                        let _e719 = span_3[0u];
                        if (_e717 <= _e719) {
                            continue;
                        }
                        let _e721 = moreAt;
                        param_177 = (_e721 + 1i);
                        let _e723 = lightTexel_u0028_i1_u003b((&param_177));
                        side_5 = _e723.xyz;
                        let _e725 = moreAt;
                        param_178 = (_e725 + 2i);
                        let _e727 = lightTexel_u0028_i1_u003b((&param_178));
                        rise_3 = _e727.xyz;
                        let _e729 = from_5;
                        param_179 = _e729;
                        let _e730 = (*ray_13);
                        param_180 = _e730;
                        let _e731 = side_5;
                        param_181 = _e731;
                        let _e732 = rise_3;
                        param_182 = _e732;
                        let _e733 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_179), (&param_180), (&param_181), (&param_182));
                        nearest = _e733;
                        let _e735 = nearest[0u];
                        let _e736 = middle;
                        shift = (_e735 - _e736);
                        let _e739 = nearest[0u];
                        middle = _e739;
                        let _e741 = nearest[1u];
                        let _e742 = side_5;
                        let _e744 = rise_3;
                        h_3 = max(max(_e741, min(length(_e742), length(_e744))), 0.1f);
                    }
                    let _e750 = span_3[0u];
                    let _e751 = middle;
                    let _e753 = h_3;
                    a_12 = atan(((_e750 - _e751) / _e753));
                    let _e757 = span_3[1u];
                    let _e758 = middle;
                    let _e760 = h_3;
                    b_7 = atan(((_e757 - _e758) / _e760));
                    let _e763 = a_12;
                    let _e764 = b_7;
                    center_1 = tan((0.5f * (_e763 + _e764)));
                    let _e768 = b_7;
                    let _e769 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e768 - _e769))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e777 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e777 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e780 = smoothTaps;
                    if (_e780 > 5i) {
                        let _e783 = span_3[0u];
                        let _e784 = middle;
                        let _e786 = h_3;
                        nearest_1 = asinh(((_e783 - _e784) / _e786));
                        let _e790 = span_3[1u];
                        let _e791 = middle;
                        let _e793 = h_3;
                        let _e796 = nearest_1;
                        reaches = (asinh(((_e790 - _e791) / _e793)) - _e796);
                    }
                    let _e799 = settings_1[1u];
                    if (_e799 > 0.5f) {
                        let _e801 = smoothTaps;
                        let _e802 = taps;
                        local_37 = (_e801 + _e802);
                    } else {
                        let _e804 = smoothTaps;
                        local_37 = _e804;
                    }
                    let _e805 = local_37;
                    last_1 = _e805;
                    n_4 = 0i;
                    loop {
                        let _e806 = n_4;
                        let _e807 = last_1;
                        if (_e806 < _e807) {
                            let _e809 = n_4;
                            if (_e809 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e811 = n_4;
                                if (_e811 == 0i) {
                                    let _e814 = sides[1u];
                                    local_39 = -(_e814);
                                } else {
                                    let _e816 = n_4;
                                    if (_e816 == 1i) {
                                        let _e819 = sides[0u];
                                        local_40 = -(_e819);
                                    } else {
                                        let _e821 = n_4;
                                        if (_e821 == 3i) {
                                            let _e824 = sides[0u];
                                            local_41 = _e824;
                                        } else {
                                            let _e826 = sides[1u];
                                            local_41 = _e826;
                                        }
                                        let _e827 = local_41;
                                        local_40 = _e827;
                                    }
                                    let _e828 = local_40;
                                    local_39 = _e828;
                                }
                                let _e829 = local_39;
                                local_38 = _e829;
                            }
                            let _e830 = local_38;
                            place_1 = _e830;
                            let _e831 = n_4;
                            let _e832 = smoothTaps;
                            if (_e831 >= _e832) {
                                let _e834 = b_7;
                                let _e835 = a_12;
                                let _e837 = n_4;
                                let _e838 = smoothTaps;
                                let _e841 = (*offset_2);
                                let _e843 = taps;
                                place_1 = tan(((_e834 - _e835) * (((f32((_e837 - _e838)) + _e841) / f32(_e843)) - 0.5f)));
                            }
                            let _e849 = h_3;
                            let _e850 = center_1;
                            let _e851 = place_1;
                            let _e854 = center_1;
                            let _e855 = place_1;
                            x_3 = ((_e849 * (_e850 + _e851)) / (1f - (_e854 * _e855)));
                            let _e859 = smoothTaps;
                            let _e861 = n_4;
                            let _e862 = smoothTaps;
                            if ((_e859 > 5i) && (_e861 < _e862)) {
                                let _e865 = h_3;
                                let _e866 = nearest_1;
                                let _e867 = reaches;
                                let _e868 = n_4;
                                let _e870 = (*offset_2);
                                let _e873 = smoothTaps;
                                x_3 = (_e865 * sinh((_e866 + ((_e867 * (f32(_e868) + _e870)) / f32(_e873)))));
                            }
                            let _e879 = middle;
                            let _e880 = x_3;
                            t_6 = (_e879 + _e880);
                            let _e882 = x_3;
                            let _e883 = shift;
                            y_4 = (_e882 + _e883);
                            let _e885 = near2_;
                            let _e886 = y_4;
                            let _e887 = y_4;
                            d2_3 = max((_e885 + (_e886 * _e887)), 0.00000001f);
                            let _e891 = d2_3;
                            let _e892 = r2_2;
                            ratio_2 = min((_e891 / _e892), 1f);
                            let _e895 = y_4;
                            let _e897 = d2_3;
                            cosine_1 = (-(_e895) * inverseSqrt(_e897));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e900 = (*eye_6);
                            let _e901 = (*ray_13);
                            let _e902 = t_6;
                            p_20 = (_e900 + (_e901 * _e902));
                            let _e905 = ratio_2;
                            let _e906 = ratio_2;
                            let _e909 = ratio_2;
                            let _e910 = ratio_2;
                            let _e914 = h_3;
                            let _e915 = h_3;
                            let _e917 = x_3;
                            let _e918 = x_3;
                            let _e922 = h_3;
                            let _e923 = d2_3;
                            light_2 = ((((1f - (_e905 * _e906)) * (1f - (_e909 * _e910))) * ((_e914 * _e915) + (_e917 * _e918))) / (_e922 * max(_e923, 0.01f)));
                            let _e927 = own;
                            if (_e927 != 0f) {
                                let _e929 = d2_3;
                                let _e931 = own;
                                let _e933 = light_2;
                                light_2 = (_e933 * pow(max(_e929, 0.0001f), _e931));
                            }
                            let _e935 = area;
                            if _e935 {
                                let _e936 = p_20;
                                let _e937 = source_1;
                                param_183 = (_e936 - _e937.xyz);
                                let _e940 = cone_1;
                                param_184 = _e940.xyz;
                                let _e942 = side_5;
                                param_185 = _e942;
                                let _e943 = rise_3;
                                param_186 = _e943;
                                let _e945 = more_2[2u];
                                param_187 = _e945;
                                let _e946 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_183), (&param_184), (&param_185), (&param_186), (&param_187));
                                glow_2 = _e946;
                                let _e947 = d2_3;
                                let _e950 = glow_2[3u];
                                let _e952 = light_2;
                                light_2 = (_e952 * (max(_e947, 0.01f) * _e950));
                            } else {
                                let _e954 = spot;
                                if _e954 {
                                    let _e955 = cone_1;
                                    let _e957 = p_20;
                                    let _e958 = source_1;
                                    let _e962 = d2_3;
                                    angle_3 = (dot(_e955.xyz, (_e957 - _e958.xyz)) * inverseSqrt(_e962));
                                    let _e966 = settings_1[0u];
                                    let _e968 = cone_1[3u];
                                    if (_e966 > _e968) {
                                        let _e971 = cone_1[3u];
                                        let _e973 = settings_1[0u];
                                        let _e974 = angle_3;
                                        local_42 = smoothstep(_e971, _e973, _e974);
                                    } else {
                                        let _e977 = cone_1[3u];
                                        let _e978 = angle_3;
                                        local_42 = step(_e977, _e978);
                                    }
                                    let _e980 = local_42;
                                    let _e981 = light_2;
                                    light_2 = (_e981 * _e980);
                                }
                            }
                            let _e984 = p_20[1u];
                            let _e988 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e984 - _e988);
                            let _e990 = k_4;
                            let _e992 = high_3;
                            thin = exp((-(_e990) * max(_e992, 0f)));
                            let _e999 = unnamed_1.fogData[2i][3u];
                            let _e1000 = thin;
                            fog = (_e999 * _e1000);
                            let _e1002 = high_3;
                            let _e1003 = low_3;
                            let _e1006 = k_4;
                            if ((abs((_e1002 - _e1003)) * _e1006) < 0.01f) {
                                let _e1009 = (*eye_6);
                                param_188 = _e1009;
                                let _e1010 = (*ray_13);
                                param_189 = _e1010;
                                let _e1011 = t_6;
                                param_190 = _e1011;
                                let _e1012 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190));
                                local_43 = _e1012;
                            } else {
                                let _e1016 = unnamed_1.fogData[2i][3u];
                                let _e1017 = high_3;
                                if (_e1017 > 0f) {
                                    let _e1019 = thin;
                                    let _e1021 = k_4;
                                    local_44 = ((1f - _e1019) / _e1021);
                                } else {
                                    let _e1023 = high_3;
                                    local_44 = _e1023;
                                }
                                let _e1024 = local_44;
                                let _e1025 = below_1;
                                let _e1029 = (*ray_13)[1u];
                                local_43 = ((_e1016 * (_e1024 - _e1025)) / _e1029);
                            }
                            let _e1031 = local_43;
                            depth_3 = _e1031;
                            let _e1032 = t_6;
                            let _e1034 = (*cover_2)[0u];
                            let _e1035 = (_e1032 < _e1034);
                            phi_5291_ = _e1035;
                            if !(_e1035) {
                                let _e1037 = t_6;
                                let _e1039 = (*cover_2)[1u];
                                phi_5291_ = (_e1037 > _e1039);
                            }
                            let _e1042 = phi_5291_;
                            open = _e1042;
                            let _e1043 = (*rainHaze);
                            if (_e1043 > 0f) {
                                let _e1045 = open;
                                if _e1045 {
                                    let _e1046 = (*rainHaze);
                                    local_45 = _e1046;
                                } else {
                                    let _e1047 = (*rainHaze);
                                    let _e1048 = p_20;
                                    param_191 = _e1048;
                                    param_192 = 0i;
                                    let _e1049 = airCover_u0028_vf3_u003b_i1_u003b((&param_191), (&param_192));
                                    local_45 = (_e1047 * (1f - _e1049));
                                }
                                let _e1052 = local_45;
                                let _e1053 = fog;
                                fog = (_e1053 + _e1052);
                            }
                            let _e1055 = (*snowHaze);
                            if (_e1055 > 0f) {
                                let _e1057 = open;
                                if _e1057 {
                                    let _e1058 = (*snowHaze);
                                    local_46 = _e1058;
                                } else {
                                    let _e1059 = (*snowHaze);
                                    let _e1060 = p_20;
                                    param_193 = _e1060;
                                    param_194 = 1i;
                                    let _e1061 = airCover_u0028_vf3_u003b_i1_u003b((&param_193), (&param_194));
                                    local_46 = (_e1059 * (1f - _e1061));
                                }
                                let _e1064 = local_46;
                                let _e1065 = fog;
                                fog = (_e1065 + _e1064);
                            }
                            let _e1067 = p_20;
                            param_195 = _e1067;
                            let _e1068 = mistDensity_u0028_vf3_u003b((&param_195));
                            let _e1069 = fog;
                            fog = (_e1069 + _e1068);
                            let _e1071 = t_6;
                            let _e1073 = (*limit_3);
                            eighth = clamp(((8f * _e1071) / _e1073), 0f, 7.999f);
                            let _e1076 = eighth;
                            part_2 = i32(_e1076);
                            let _e1078 = part_2;
                            if (_e1078 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1080 = part_2;
                                if (_e1080 <= 4i) {
                                    let _e1082 = part_2;
                                    let _e1085 = (*early)[(_e1082 - 1i)];
                                    local_48 = _e1085;
                                } else {
                                    let _e1086 = part_2;
                                    let _e1089 = (*late)[(_e1086 - 5i)];
                                    local_48 = _e1089;
                                }
                                let _e1090 = local_48;
                                local_47 = _e1090;
                            }
                            let _e1091 = local_47;
                            before_1 = _e1091;
                            let _e1092 = part_2;
                            if (_e1092 < 4i) {
                                let _e1094 = part_2;
                                let _e1096 = (*early)[_e1094];
                                local_49 = _e1096;
                            } else {
                                let _e1097 = part_2;
                                let _e1100 = (*late)[(_e1097 - 4i)];
                                local_49 = _e1100;
                            }
                            let _e1101 = local_49;
                            after = _e1101;
                            let _e1102 = before_1;
                            let _e1103 = after;
                            let _e1104 = eighth;
                            thicker = mix(_e1102, _e1103, fract(_e1104));
                            let _e1107 = fog;
                            let _e1108 = depth_3;
                            let _e1110 = thicker;
                            let _e1114 = area;
                            if _e1114 {
                                let _e1115 = g_5;
                                param_196 = _e1115;
                                let _e1116 = (*ray_13);
                                param_197 = _e1116;
                                let _e1117 = glow_2;
                                param_198 = _e1117.xyz;
                                let _e1119 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_196), (&param_197), (&param_198));
                                local_50 = _e1119;
                            } else {
                                let _e1120 = g_5;
                                param_199 = _e1120;
                                let _e1121 = cosine_1;
                                param_200 = _e1121;
                                let _e1122 = phase_u0028_f1_u003b_f1_u003b((&param_199), (&param_200));
                                local_50 = _e1122;
                            }
                            let _e1123 = local_50;
                            let _e1125 = light_2;
                            light_2 = (_e1125 * ((_e1107 * exp((-(_e1108) - _e1110))) * _e1123));
                            let _e1127 = n_4;
                            if (_e1127 == 2i) {
                                local_51 = 0.5688889f;
                            } else {
                                let _e1129 = n_4;
                                let _e1131 = n_4;
                                local_51 = select(0.2369269f, 0.4786287f, ((_e1129 == 1i) || (_e1131 == 3i)));
                            }
                            let _e1135 = local_51;
                            weight = _e1135;
                            let _e1136 = n_4;
                            let _e1137 = smoothTaps;
                            if (_e1136 < _e1137) {
                                let _e1139 = smoothTaps;
                                if (_e1139 > 5i) {
                                    let _e1141 = light_2;
                                    let _e1143 = h_3;
                                    let _e1145 = h_3;
                                    let _e1146 = h_3;
                                    let _e1148 = x_3;
                                    let _e1149 = x_3;
                                    let _e1154 = reaches;
                                    let _e1156 = smoothTaps;
                                    let _e1158 = b_7;
                                    let _e1159 = a_12;
                                    local_52 = (((((2f * _e1141) * _e1143) * inverseSqrt(((_e1145 * _e1146) + (_e1148 * _e1149)))) * _e1154) / (f32(_e1156) * (_e1158 - _e1159)));
                                } else {
                                    let _e1163 = weight;
                                    let _e1164 = light_2;
                                    local_52 = (_e1163 * _e1164);
                                }
                                let _e1166 = local_52;
                                let _e1167 = total;
                                total = (_e1167 + _e1166);
                            } else {
                                let _e1169 = light_2;
                                if (_e1169 > 0f) {
                                    let _e1171 = light_2;
                                    let _e1172 = whole;
                                    whole = (_e1172 + _e1171);
                                    let _e1174 = light_2;
                                    let _e1175 = i_7;
                                    param_201 = _e1175;
                                    let _e1177 = settings_1[1u];
                                    param_202 = _e1177;
                                    let _e1179 = intensity_1[3u];
                                    param_203 = _e1179;
                                    let _e1180 = source_1;
                                    param_204 = _e1180.xyz;
                                    let _e1182 = p_20;
                                    param_205 = _e1182;
                                    let _e1183 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_201), (&param_202), (&param_203), (&param_204), (&param_205));
                                    let _e1185 = lit_3;
                                    lit_3 = (_e1185 + (_e1174 * _e1183));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1187 = n_4;
                            n_4 = (_e1187 + 1i);
                        }
                    }
                    let _e1189 = whole;
                    if (_e1189 > 0f) {
                        let _e1191 = lit_3;
                        let _e1192 = whole;
                        let _e1194 = total;
                        total = (_e1194 * (_e1191 / _e1192));
                    }
                    let _e1196 = intensity_1;
                    let _e1199 = settings_1[2u];
                    let _e1201 = total;
                    let _e1204 = b_7;
                    let _e1205 = a_12;
                    let _e1208 = sum_2;
                    sum_2 = (_e1208 + ((((_e1196.xyz * _e1199) * _e1201) * 0.5f) * (_e1204 - _e1205)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1210 = m;
                    m = (_e1210 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1212 = slice_1;
            slice_1 = (_e1212 + 1i);
        }
    }
    let _e1217 = unnamed_1.fogData[4i][1u];
    let _e1220 = unnamed_1.fogData[2i];
    let _e1223 = sum_2;
    return ((_e1220.xyz * _e1217) * _e1223);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_4: i32;
    var slant_1: vec2<f32>;
    var span_4: vec2<f32>;
    var i_8: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_4: f32;
    var edge_3: f32;
    var wider: f32;
    var q_10: vec2<f32>;
    var turn_1: vec2<f32>;
    var at_11: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_53: vec2<f32>;
    var k_5: i32;
    var local_54: vec2<f32>;

    let _e278 = unnamed.rainMap[2i][2u];
    let _e282 = unnamed.rainMap[2i][3u];
    if ((_e278 + _e282) > 0.5f) {
        let _e285 = (*limit_4);
        return vec2<f32>(0f, _e285);
    }
    let _e290 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e290);
    let _e294 = unnamed.weatherData[2i];
    let _e299 = unnamed.weatherData[3i][3u];
    slant_1 = (_e294.xy / vec2(max(_e299, 0.001f)));
    let _e303 = (*limit_4);
    span_4 = vec2<f32>(_e303, 0f);
    i_8 = 0i;
    loop {
        let _e305 = i_8;
        if (_e305 < 8i) {
            let _e307 = i_8;
            let _e308 = count_4;
            if (_e307 >= _e308) {
                break;
            }
            let _e310 = i_8;
            let _e315 = unnamed.weatherData[(4i + (2i * _e310))];
            lo_2 = _e315.xyz;
            let _e317 = i_8;
            let _e322 = unnamed.weatherData[(5i + (2i * _e317))];
            hi_2 = _e322.xyz;
            let _e325 = lo_2[1u];
            let _e327 = (*eye_7)[1u];
            h_4 = (_e325 - _e327);
            let _e329 = h_4;
            edge_3 = (0.081f + (0.03f * _e329));
            let _e333 = (*ray_14)[1u];
            wider = (-0.03f * _e333);
            let _e335 = (*eye_7);
            let _e337 = slant_1;
            let _e338 = h_4;
            q_10 = (_e335.xz - (_e337 * _e338));
            let _e341 = (*ray_14);
            let _e343 = slant_1;
            let _e345 = (*ray_14)[1u];
            turn_1 = (_e341.xz + (_e343 * _e345));
            let _e348 = q_10;
            let _e349 = lo_2;
            let _e351 = (_e348 - _e349.xz);
            let _e352 = hi_2;
            let _e354 = q_10;
            let _e355 = (_e352.xz - _e354);
            let _e361 = edge_3;
            at_11 = (vec4<f32>(_e351.x, _e351.y, _e355.x, _e355.y) + vec4(_e361));
            let _e364 = turn_1;
            let _e365 = turn_1;
            let _e366 = -(_e365);
            let _e372 = wider;
            by = (vec4<f32>(_e364.x, _e364.y, _e366.x, _e366.y) + vec4(_e372));
            let _e375 = (*limit_4);
            part_3 = vec2<f32>(0f, _e375);
            let _e378 = (*ray_14)[1u];
            if (abs(_e378) > 0.000001f) {
                let _e382 = (*ray_14)[1u];
                if (_e382 > 0f) {
                    let _e384 = (*limit_4);
                    let _e385 = h_4;
                    let _e387 = (*ray_14)[1u];
                    local_53 = vec2<f32>(0f, min(_e384, (_e385 / _e387)));
                } else {
                    let _e391 = h_4;
                    let _e393 = (*ray_14)[1u];
                    let _e396 = (*limit_4);
                    local_53 = vec2<f32>(max(0f, (_e391 / _e393)), _e396);
                }
                let _e398 = local_53;
                part_3 = _e398;
            } else {
                let _e399 = h_4;
                if (_e399 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e401 = k_5;
                if (_e401 < 4i) {
                    let _e403 = k_5;
                    let _e405 = by[_e403];
                    if (abs(_e405) > 0.000001f) {
                        let _e408 = k_5;
                        let _e410 = by[_e408];
                        if (_e410 > 0f) {
                            let _e413 = part_3[0u];
                            let _e414 = k_5;
                            let _e416 = at_11[_e414];
                            let _e418 = k_5;
                            let _e420 = by[_e418];
                            let _e424 = part_3[1u];
                            local_54 = vec2<f32>(max(_e413, (-(_e416) / _e420)), _e424);
                        } else {
                            let _e427 = part_3[0u];
                            let _e429 = part_3[1u];
                            let _e430 = k_5;
                            let _e432 = at_11[_e430];
                            let _e434 = k_5;
                            let _e436 = by[_e434];
                            local_54 = vec2<f32>(_e427, min(_e429, (-(_e432) / _e436)));
                        }
                        let _e440 = local_54;
                        part_3 = _e440;
                    } else {
                        let _e441 = k_5;
                        let _e443 = at_11[_e441];
                        if (_e443 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e446 = k_5;
                    k_5 = (_e446 + 1i);
                }
            }
            let _e449 = part_3[1u];
            let _e451 = part_3[0u];
            if (_e449 > _e451) {
                let _e454 = span_4[0u];
                let _e456 = part_3[0u];
                let _e459 = span_4[1u];
                let _e461 = part_3[1u];
                span_4 = vec2<f32>(min(_e454, _e456), max(_e459, _e461));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e464 = i_8;
            i_8 = (_e464 + 1i);
        }
    }
    let _e466 = span_4;
    return _e466;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_55: f32;
    var param_206: f32;
    var param_207: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_56: vec2<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: f32;
    var haze: f32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: f32;
    var param_217: f32;
    var param_218: vec2<i32>;
    var param_219: f32;
    var param_220: f32;
    var param_221: vec2<f32>;
    var param_222: vec4<f32>;
    var param_223: vec4<f32>;
    var span_5: vec2<f32>;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: f32;
    var param_227: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_57: f32;
    var enter_1: f32;
    var local_58: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_59: f32;
    var p_21: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_60: f32;
    var param_228: vec3<f32>;
    var param_229: i32;
    var local_61: f32;
    var param_230: vec3<f32>;
    var param_231: i32;
    var param_232: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_233: i32;
    var param_234: vec3<f32>;
    var param_235: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_62: f32;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec4<f32>;
    var param_241: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: f32;
    var param_244: vec2<i32>;
    var param_245: vec3<f32>;
    var param_246: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var param_250: f32;
    var param_251: vec2<i32>;
    var param_252: f32;
    var param_253: f32;
    var param_254: vec2<f32>;
    var param_255: vec4<f32>;
    var param_256: vec4<f32>;
    var phi_5560_: bool;
    var phi_5592_: bool;
    var phi_5610_: bool;
    var phi_5625_: bool;
    var phi_5655_: bool;
    var phi_5663_: bool;
    var phi_5918_: bool;
    var phi_6083_: bool;

    let _e368 = unnamed_1.fogData[0i][3u];
    time_3 = _e368;
    let _e372 = unnamed_1.fogData[3i][2u];
    g_6 = _e372;
    let _e376 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e376);
    let _e381 = unnamed_1.fogData[6i][1u];
    let _e382 = (_e381 > 0f);
    phi_5560_ = _e382;
    if _e382 {
        let _e386 = unnamed_1.fogData[7i][3u];
        phi_5560_ = (_e386 > 0f);
    }
    let _e389 = phi_5560_;
    clouds_2 = _e389;
    let _e390 = (*l_4);
    let _e391 = (*l_4);
    if (dot(_e390, _e391) > 0f) {
        let _e397 = unnamed_1.fogData[4i][0u];
        local_55 = _e397;
    } else {
        local_55 = 0f;
    }
    let _e398 = local_55;
    let _e400 = (*ray_15);
    let _e401 = (*l_4);
    let _e403 = g_6;
    param_206 = _e403;
    param_207 = dot(_e400, _e401);
    let _e404 = phase_u0028_f1_u003b_f1_u003b((&param_206), (&param_207));
    sunPhase = ((3.1415927f * _e398) * _e404);
    let _e406 = sunPhase;
    let _e407 = (_e406 > 0f);
    phi_5592_ = _e407;
    if _e407 {
        let _e410 = unnamed_1.fogData[48i];
        phi_5592_ = any((_e410.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e415 = phi_5592_;
    sunlit = _e415;
    let _e419 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e419);
    let _e424 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e424);
    let _e429 = unnamed_1.fogData[4i][1u];
    let _e430 = (_e429 > 0f);
    phi_5610_ = _e430;
    if _e430 {
        let _e434 = unnamed.localLights[0i][0u];
        phi_5610_ = (_e434 > 0.5f);
    }
    let _e437 = phi_5610_;
    lamps = _e437;
    let _e438 = lamps;
    phi_5625_ = _e438;
    if _e438 {
        let _e442 = unnamed_1.fogData[2i][3u];
        let _e443 = rainHaze_1;
        let _e445 = snowHaze_1;
        let _e450 = unnamed_1.fogData[54i][2u];
        phi_5625_ = ((((_e442 + _e443) + _e445) + _e450) > 0f);
    }
    let _e454 = phi_5625_;
    halos = _e454;
    let _e455 = rainHaze_1;
    let _e456 = snowHaze_1;
    if ((_e455 + _e456) > 0f) {
        let _e459 = (*eye_8);
        param_208 = _e459;
        let _e460 = (*ray_15);
        param_209 = _e460;
        let _e461 = (*limit_5);
        param_210 = _e461;
        let _e462 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_208), (&param_209), (&param_210));
        local_56 = _e462;
    } else {
        let _e463 = (*limit_5);
        local_56 = vec2<f32>(_e463, 0f);
    }
    let _e465 = local_56;
    cover_3 = _e465;
    let _e466 = sunlit;
    let _e468 = volumes_1;
    let _e470 = (!(_e466) && (_e468 == 0i));
    phi_5655_ = _e470;
    if _e470 {
        let _e474 = unnamed_1.fogData[54i][2u];
        phi_5655_ = (_e474 <= 0f);
    }
    let _e477 = phi_5655_;
    phi_5663_ = _e477;
    if _e477 {
        let _e479 = cover_3[1u];
        let _e481 = cover_3[0u];
        phi_5663_ = (_e479 <= _e481);
    }
    let _e484 = phi_5663_;
    if _e484 {
        let _e485 = rainHaze_1;
        let _e486 = snowHaze_1;
        haze = (_e485 + _e486);
        let _e488 = (*eye_8);
        param_211 = _e488;
        let _e489 = (*ray_15);
        param_212 = _e489;
        let _e490 = (*limit_5);
        param_213 = _e490;
        let _e491 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_211), (&param_212), (&param_213));
        let _e493 = haze;
        let _e494 = (*limit_5);
        (*transmittance) = exp((-(_e491) - (_e493 * _e494)));
        let _e500 = unnamed_1.fogData[2i];
        let _e504 = unnamed_1.fogData[5i];
        let _e507 = (*transmittance);
        (*scattered_1) = ((_e500.xyz * _e504.xyz) * (1f - _e507));
        let _e510 = halos;
        if _e510 {
            let _e511 = haze;
            let _e512 = (*limit_5);
            let _e515 = haze;
            let _e516 = (*limit_5);
            let _e519 = (*eye_8);
            param_214 = _e519;
            let _e520 = (*ray_15);
            param_215 = _e520;
            let _e521 = (*limit_5);
            param_216 = _e521;
            let _e522 = (*offset_3);
            param_217 = _e522;
            let _e523 = (*tile_4);
            param_218 = _e523;
            let _e524 = rainHaze_1;
            param_219 = _e524;
            let _e525 = snowHaze_1;
            param_220 = _e525;
            let _e526 = cover_3;
            param_221 = _e526;
            param_222 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e511 * _e512));
            param_223 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e515 * _e516));
            let _e527 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223));
            let _e528 = (*scattered_1);
            (*scattered_1) = (_e528 + _e527);
        }
        return;
    }
    let _e530 = (*eye_8);
    param_224 = _e530;
    let _e531 = (*ray_15);
    param_225 = _e531;
    let _e532 = (*limit_5);
    param_226 = _e532;
    let _e533 = volumes_1;
    param_227 = _e533;
    let _e534 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_224), (&param_225), (&param_226), (&param_227));
    span_5 = _e534;
    let _e535 = (*limit_5);
    let _e536 = (*steps_1);
    even_1 = (_e535 / f32(_e536));
    let _e540 = span_5[1u];
    let _e542 = span_5[0u];
    crossed = max((_e540 - _e542), 0f);
    let _e545 = crossed;
    let _e546 = (*limit_5);
    let _e550 = crossed;
    let _e552 = crossed;
    let _e553 = even_1;
    extra = (((0.5f * (1f - (_e545 / _e546))) * _e550) / (_e552 + _e553));
    let _e556 = extra;
    let _e558 = (*limit_5);
    sparse = ((1f - _e556) / _e558);
    let _e560 = crossed;
    if (_e560 > 0f) {
        let _e562 = sparse;
        let _e563 = extra;
        let _e564 = crossed;
        local_57 = (_e562 + (_e563 / _e564));
    } else {
        let _e567 = sparse;
        local_57 = _e567;
    }
    let _e568 = local_57;
    dense = _e568;
    let _e569 = crossed;
    if (_e569 > 0f) {
        let _e572 = span_5[0u];
        let _e573 = sparse;
        local_58 = (_e572 * _e573);
    } else {
        local_58 = 2f;
    }
    let _e575 = local_58;
    enter_1 = _e575;
    let _e576 = enter_1;
    let _e577 = crossed;
    let _e578 = dense;
    leave = (_e576 + (_e577 * _e578));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e581 = k_6;
        if (_e581 < 256i) {
            let _e583 = k_6;
            let _e584 = (*steps_1);
            if (_e583 >= _e584) {
                break;
            }
            let _e586 = k_6;
            let _e588 = (*offset_3);
            let _e590 = (*steps_1);
            share_3 = ((f32(_e586) + _e588) / f32(_e590));
            let _e593 = share_3;
            let _e594 = sparse;
            t_7 = (_e593 / _e594);
            let _e596 = even_1;
            dt_1 = _e596;
            let _e597 = extra;
            if (_e597 > 0f) {
                let _e599 = share_3;
                let _e600 = enter_1;
                let _e602 = share_3;
                let _e603 = leave;
                within = ((_e599 >= _e600) && (_e602 < _e603));
                let _e606 = share_3;
                let _e607 = enter_1;
                if (_e606 >= _e607) {
                    let _e609 = within;
                    if _e609 {
                        let _e611 = span_5[0u];
                        let _e612 = share_3;
                        let _e613 = enter_1;
                        let _e615 = dense;
                        local_59 = (_e611 + ((_e612 - _e613) / _e615));
                    } else {
                        let _e619 = span_5[1u];
                        let _e620 = share_3;
                        let _e621 = leave;
                        let _e623 = sparse;
                        local_59 = (_e619 + ((_e620 - _e621) / _e623));
                    }
                    let _e626 = local_59;
                    t_7 = _e626;
                }
                let _e627 = (*steps_1);
                let _e629 = within;
                let _e630 = dense;
                let _e631 = sparse;
                dt_1 = (1f / (f32(_e627) * select(_e631, _e630, _e629)));
            }
            let _e635 = (*eye_8);
            let _e636 = (*ray_15);
            let _e637 = t_7;
            p_21 = (_e635 + (_e636 * _e637));
            let _e643 = unnamed_1.fogData[2i][3u];
            let _e647 = unnamed_1.fogData[3i][1u];
            let _e650 = p_21[1u];
            let _e654 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e643 * exp((-(_e647) * max((_e650 - _e654), 0f))));
            let _e660 = fog_1;
            base = _e660;
            let _e661 = t_7;
            let _e663 = cover_3[0u];
            let _e664 = (_e661 < _e663);
            phi_5918_ = _e664;
            if !(_e664) {
                let _e666 = t_7;
                let _e668 = cover_3[1u];
                phi_5918_ = (_e666 > _e668);
            }
            let _e671 = phi_5918_;
            open_1 = _e671;
            let _e672 = rainHaze_1;
            if (_e672 > 0f) {
                let _e674 = open_1;
                if _e674 {
                    let _e675 = rainHaze_1;
                    local_60 = _e675;
                } else {
                    let _e676 = rainHaze_1;
                    let _e677 = p_21;
                    param_228 = _e677;
                    param_229 = 0i;
                    let _e678 = airCover_u0028_vf3_u003b_i1_u003b((&param_228), (&param_229));
                    local_60 = (_e676 * (1f - _e678));
                }
                let _e681 = local_60;
                let _e682 = fog_1;
                fog_1 = (_e682 + _e681);
            }
            let _e684 = snowHaze_1;
            if (_e684 > 0f) {
                let _e686 = open_1;
                if _e686 {
                    let _e687 = snowHaze_1;
                    local_61 = _e687;
                } else {
                    let _e688 = snowHaze_1;
                    let _e689 = p_21;
                    param_230 = _e689;
                    param_231 = 1i;
                    let _e690 = airCover_u0028_vf3_u003b_i1_u003b((&param_230), (&param_231));
                    local_61 = (_e688 * (1f - _e690));
                }
                let _e693 = local_61;
                let _e694 = fog_1;
                fog_1 = (_e694 + _e693);
            }
            let _e696 = p_21;
            param_232 = _e696;
            let _e697 = mistDensity_u0028_vf3_u003b((&param_232));
            let _e698 = fog_1;
            fog_1 = (_e698 + _e697);
            let _e700 = fog_1;
            extinction = _e700;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e701 = v_5;
                if (_e701 < 8i) {
                    let _e703 = v_5;
                    let _e704 = volumes_1;
                    if (_e703 >= _e704) {
                        break;
                    }
                    let _e706 = v_5;
                    param_233 = _e706;
                    let _e707 = p_21;
                    param_234 = _e707;
                    let _e708 = time_3;
                    param_235 = _e708;
                    let _e709 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_233), (&param_234), (&param_235));
                    density_4 = _e709;
                    let _e710 = density_4;
                    if (_e710 <= 0f) {
                        continue;
                    }
                    let _e712 = v_5;
                    let _e718 = unnamed_1.fogData[((8i + (5i * _e712)) + 1i)];
                    material = _e718;
                    let _e719 = density_4;
                    let _e720 = extinction;
                    extinction = (_e720 + _e719);
                    let _e722 = material;
                    let _e724 = density_4;
                    let _e726 = smoke;
                    smoke = (_e726 + (_e722.xyz * _e724));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e728 = v_5;
                    v_5 = (_e728 + 1i);
                }
            }
            let _e730 = extinction;
            if (_e730 <= 0.0000001f) {
                continue;
            }
            let _e732 = sunlit;
            if _e732 {
                let _e733 = p_21;
                param_236 = _e733;
                let _e734 = sunShadow_u0028_vf3_u003b((&param_236));
                local_62 = _e734;
            } else {
                local_62 = 0f;
            }
            let _e735 = local_62;
            sun_2 = _e735;
            let _e736 = sun_2;
            if (_e736 > 0f) {
                let _e738 = p_21;
                param_237 = _e738;
                let _e739 = smokeSun_u0028_vf3_u003b((&param_237));
                let _e740 = sun_2;
                sun_2 = (_e740 * _e739);
            }
            let _e742 = clouds_2;
            let _e743 = sun_2;
            if (_e742 && (_e743 > 0f)) {
                let _e746 = p_21;
                param_238 = _e746;
                let _e747 = (*l_4);
                param_239 = _e747;
                let _e749 = unnamed.cloudLayer;
                param_240 = _e749;
                let _e751 = unnamed.cloudMap;
                param_241 = _e751;
                let _e752 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_238), (&param_239), (&param_240), (&param_241));
                let _e753 = sun_2;
                sun_2 = (_e753 * _e752);
            }
            let _e755 = sunPhase;
            let _e756 = sun_2;
            let _e760 = unnamed_1.fogData[48i];
            let _e765 = unnamed_1.fogData[5i];
            light_3 = ((_e760.xyz * (_e755 * _e756)) + _e765.xyz);
            let _e770 = unnamed_1.fogData[2i];
            let _e772 = fog_1;
            let _e774 = smoke;
            let _e776 = light_3;
            source_2 = (((_e770.xyz * _e772) + _e774) * _e776);
            let _e778 = lamps;
            phi_6083_ = _e778;
            if _e778 {
                let _e779 = smoke;
                phi_6083_ = any((_e779 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e783 = phi_6083_;
            if _e783 {
                let _e784 = smoke;
                let _e788 = unnamed_1.fogData[4i][1u];
                let _e790 = p_21;
                param_242 = _e790;
                let _e791 = t_7;
                param_243 = _e791;
                let _e792 = (*tile_4);
                param_244 = _e792;
                let _e793 = (*ray_15);
                param_245 = _e793;
                let _e794 = g_6;
                param_246 = _e794;
                let _e795 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_242), (&param_243), (&param_244), (&param_245), (&param_246));
                let _e797 = source_2;
                source_2 = (_e797 + ((_e784 * _e788) * _e795));
            }
            let _e799 = extinction;
            let _e801 = dt_1;
            fade = exp((-(_e799) * _e801));
            let _e804 = (*transmittance);
            let _e805 = source_2;
            let _e807 = fade;
            let _e810 = extinction;
            let _e813 = (*scattered_1);
            (*scattered_1) = (_e813 + (((_e805 * _e804) * (1f - _e807)) / vec3(_e810)));
            let _e815 = fade;
            let _e816 = (*transmittance);
            (*transmittance) = (_e816 * _e815);
            let _e818 = extinction;
            let _e819 = base;
            let _e821 = dt_1;
            let _e823 = thicker_1;
            thicker_1 = (_e823 + ((_e818 - _e819) * _e821));
            let _e825 = t_7;
            let _e826 = dt_1;
            passed = vec4((_e825 + (0.5f * _e826)));
            let _e830 = early_1;
            let _e831 = thicker_1;
            let _e833 = (*limit_5);
            let _e835 = passed;
            early_1 = select(_e830, vec4(_e831), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e833) >= _e835));
            let _e838 = late_1;
            let _e839 = thicker_1;
            let _e841 = (*limit_5);
            let _e843 = passed;
            late_1 = select(_e838, vec4(_e839), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e841) >= _e843));
            continue;
        } else {
            break;
        }
        continuing {
            let _e846 = k_6;
            k_6 = (_e846 + 1i);
        }
    }
    let _e848 = halos;
    if _e848 {
        let _e849 = (*eye_8);
        param_247 = _e849;
        let _e850 = (*ray_15);
        param_248 = _e850;
        let _e851 = (*limit_5);
        param_249 = _e851;
        let _e852 = (*offset_3);
        param_250 = _e852;
        let _e853 = (*tile_4);
        param_251 = _e853;
        let _e854 = rainHaze_1;
        param_252 = _e854;
        let _e855 = snowHaze_1;
        param_253 = _e855;
        let _e856 = cover_3;
        param_254 = _e856;
        let _e857 = early_1;
        param_255 = _e857;
        let _e858 = late_1;
        param_256 = _e858;
        let _e859 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_247), (&param_248), (&param_249), (&param_250), (&param_251), (&param_252), (&param_253), (&param_254), (&param_255), (&param_256));
        let _e860 = (*scattered_1);
        (*scattered_1) = (_e860 + _e859);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_257: i32;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: f32;
    var b_8: vec2<f32>;
    var param_261: i32;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: f32;
    var phi_6326_: bool;
    var phi_6343_: bool;

    let _e274 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e274);
    v_6 = 0i;
    loop {
        let _e276 = v_6;
        if (_e276 < 8i) {
            let _e278 = v_6;
            let _e279 = volumes_2;
            if (_e278 >= _e279) {
                break;
            }
            let _e281 = v_6;
            let _e288 = unnamed_1.fogData[((8i + (5i * _e281)) + 4i)][0u];
            if (_e288 <= 0f) {
                continue;
            }
            let _e290 = v_6;
            param_257 = _e290;
            let _e291 = (*eye_9);
            param_258 = _e291;
            let _e292 = (*ray_16);
            param_259 = _e292;
            let _e293 = (*limit_6);
            param_260 = _e293;
            let _e294 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_257), (&param_258), (&param_259), (&param_260));
            a_13 = _e294;
            let _e295 = v_6;
            param_261 = _e295;
            let _e296 = (*eye_9);
            param_262 = _e296;
            let _e297 = (*other_1);
            param_263 = _e297.xyz;
            let _e300 = (*other_1)[3u];
            param_264 = _e300;
            let _e301 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_261), (&param_262), (&param_263), (&param_264));
            b_8 = _e301;
            let _e303 = a_13[1u];
            let _e305 = a_13[0u];
            let _e306 = (_e303 <= _e305);
            phi_6326_ = _e306;
            if _e306 {
                let _e308 = b_8[1u];
                let _e310 = b_8[0u];
                phi_6326_ = (_e308 <= _e310);
            }
            let _e313 = phi_6326_;
            if _e313 {
                continue;
            }
            let _e315 = a_13[1u];
            let _e317 = a_13[0u];
            let _e318 = (_e315 <= _e317);
            phi_6343_ = _e318;
            if !(_e318) {
                let _e321 = b_8[1u];
                let _e323 = b_8[0u];
                phi_6343_ = (_e321 <= _e323);
            }
            let _e326 = phi_6343_;
            if _e326 {
                return false;
            }
            let _e328 = a_13[0u];
            let _e330 = b_8[0u];
            let _e334 = a_13[1u];
            let _e336 = b_8[1u];
            let _e340 = v_6;
            let _e347 = unnamed_1.fogData[((8i + (5i * _e340)) + 1i)][3u];
            if ((max(abs((_e328 - _e330)), abs((_e334 - _e336))) * _e347) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e350 = v_6;
            v_6 = (_e350 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, near_2: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_4: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_22: vec3<f32>;
    var here_2: vec2<f32>;
    var param_265: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_266: i32;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: f32;
    var sphere_1: vec4<f32>;
    var local_63: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6464_: bool;
    var phi_6586_: bool;

    let _e280 = (*eye_10)[1u];
    let _e282 = (*ray_17)[1u];
    let _e283 = (*near_2);
    let _e287 = (*eye_10)[1u];
    let _e289 = (*ray_17)[1u];
    let _e290 = (*far_2);
    low_4 = min((_e280 + (_e282 * _e283)), (_e287 + (_e289 * _e290)));
    let _e297 = unnamed_1.fogData[2i][3u];
    let _e301 = unnamed_1.fogData[3i][1u];
    let _e303 = low_4;
    let _e307 = unnamed_1.fogData[3i][0u];
    let _e316 = unnamed.weatherData[0i][3u];
    let _e322 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e297 * exp((-(_e301) * max((_e303 - _e307), 0f)))) + (0.012f * _e316)) + (0.03f * _e322));
    let _e328 = unnamed_1.fogData[54i][2u];
    if (_e328 > 0f) {
        k_7 = 0i;
        loop {
            let _e330 = k_7;
            if (_e330 < 3i) {
                let _e332 = (*eye_10);
                let _e333 = (*ray_17);
                let _e334 = (*near_2);
                let _e335 = (*far_2);
                let _e336 = k_7;
                p_22 = (_e332 + (_e333 * mix(_e334, _e335, (0.5f * f32(_e336)))));
                let _e342 = p_22;
                param_265 = _e342.xz;
                let _e344 = mistAt_u0028_vf2_u003b((&param_265));
                here_2 = _e344;
                let _e346 = here_2[1u];
                let _e347 = (_e346 > 0f);
                phi_6464_ = _e347;
                if _e347 {
                    let _e349 = p_22[1u];
                    let _e351 = here_2[0u];
                    let _e355 = unnamed_1.fogData[54i][0u];
                    let _e360 = unnamed_1.fogData[54i][3u];
                    let _e364 = unnamed_1.fogData[54i][1u];
                    phi_6464_ = (_e349 < ((_e351 + _e355) + (_e360 * _e364)));
                }
                let _e369 = phi_6464_;
                if _e369 {
                    let _e373 = unnamed_1.fogData[54i][2u];
                    let _e374 = sum_3;
                    sum_3 = (_e374 + _e373);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e376 = k_7;
                k_7 = (_e376 + 1i);
            }
        }
    }
    let _e381 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e381);
    v_7 = 0i;
    loop {
        let _e383 = v_7;
        if (_e383 < 8i) {
            let _e385 = v_7;
            let _e386 = volumes_3;
            if (_e385 >= _e386) {
                break;
            }
            let _e388 = v_7;
            let _e395 = unnamed_1.fogData[((8i + (5i * _e388)) + 4i)][0u];
            if (_e395 > 0f) {
                let _e397 = v_7;
                param_266 = _e397;
                let _e398 = (*eye_10);
                param_267 = _e398;
                let _e399 = (*ray_17);
                param_268 = _e399;
                let _e400 = (*far_2);
                param_269 = _e400;
                let _e401 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_266), (&param_267), (&param_268), (&param_269));
                part_4 = _e401;
                let _e403 = part_4[1u];
                let _e405 = part_4[0u];
                let _e406 = (*near_2);
                if (_e403 > max(_e405, _e406)) {
                    let _e409 = v_7;
                    let _e416 = unnamed_1.fogData[((8i + (5i * _e409)) + 1i)][3u];
                    let _e418 = sum_3;
                    sum_3 = (_e418 + (1.7f * _e416));
                }
                continue;
            }
            let _e420 = v_7;
            let _e426 = unnamed_1.fogData[((8i + (5i * _e420)) + 0i)];
            sphere_1 = _e426;
            let _e427 = sphere_1;
            let _e429 = (*eye_10);
            local_63 = (_e427.xyz - _e429);
            let _e431 = local_63;
            let _e432 = (*ray_17);
            middle_1 = dot(_e431, _e432);
            let _e435 = sphere_1[3u];
            let _e437 = sphere_1[3u];
            r2_3 = (_e435 * _e437);
            let _e439 = r2_3;
            let _e440 = local_63;
            let _e441 = local_63;
            let _e443 = middle_1;
            let _e444 = middle_1;
            inside_5 = (_e439 - (dot(_e440, _e441) - (_e443 * _e444)));
            let _e448 = inside_5;
            if (_e448 <= 0f) {
                continue;
            }
            let _e450 = inside_5;
            reach_2 = sqrt(_e450);
            let _e452 = inside_5;
            let _e453 = r2_3;
            depth_4 = (_e452 / _e453);
            let _e455 = middle_1;
            let _e456 = reach_2;
            let _e458 = (*far_2);
            let _e459 = ((_e455 - _e456) < _e458);
            phi_6586_ = _e459;
            if _e459 {
                let _e460 = middle_1;
                let _e461 = reach_2;
                let _e463 = (*near_2);
                phi_6586_ = ((_e460 + _e461) > _e463);
            }
            let _e466 = phi_6586_;
            if _e466 {
                let _e467 = depth_4;
                let _e469 = depth_4;
                let _e471 = v_7;
                let _e478 = unnamed_1.fogData[((8i + (5i * _e471)) + 1i)][3u];
                let _e480 = sum_3;
                sum_3 = (_e480 + (((1.7f * _e467) * _e469) * _e478));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e482 = v_7;
            v_7 = (_e482 + 1i);
        }
    }
    let _e484 = sum_3;
    return _e484;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e258 = (*position_1);
    let _e259 = (*size_7);
    ndc = (((_e258 / vec2<f32>(_e259)) * 2f) - vec2(1f));
    let _e266 = ndc[1u];
    ndc[1u] = -(_e266);
    let _e269 = ndc;
    return _e269;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_64: vec4<f32>;

    let _e264 = (*at_12);
    texel_5 = (vec2(2i) * _e264);
    let _e269 = unnamed_1.fogMatrices[0i];
    let _e270 = texel_5;
    param_270 = (vec2<f32>(_e270) + vec2(1f));
    let _e274 = (*size_8);
    param_271 = _e274;
    let _e275 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_270), (&param_271));
    let _e276 = texel_5;
    let _e277 = textureLoad(sceneDepthTexture, _e276, 0i);
    hit = (_e269 * vec4<f32>(_e275.x, _e275.y, _e277.x, 1f));
    let _e283 = hit;
    let _e286 = hit[3u];
    let _e291 = unnamed_1.fogData[0i];
    path = ((_e283.xyz / vec3(_e286)) - _e291.xyz);
    let _e294 = path;
    dist_1 = length(_e294);
    let _e296 = dist_1;
    let _e298 = dist_1;
    if ((_e296 > 0.00001f) && (_e298 < 1000000000000000000000000000000f)) {
        let _e301 = path;
        let _e302 = dist_1;
        let _e304 = (_e301 / vec3(_e302));
        let _e305 = dist_1;
        let _e309 = unnamed_1.fogData[3i][3u];
        local_64 = vec4<f32>(_e304.x, _e304.y, _e304.z, min(_e305, _e309));
    } else {
        local_64 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e315 = local_64;
    return _e315;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e259 = (*f_8);
    g_7 = (1f - _e259);
    let _e261 = (*f_8);
    let _e262 = (*f_8);
    f2_ = (_e261 * _e262);
    let _e264 = g_7;
    let _e265 = g_7;
    g2_ = (_e264 * _e265);
    let _e267 = g2_;
    let _e268 = g_7;
    let _e270 = f2_;
    let _e272 = (*f_8);
    let _e276 = g2_;
    let _e278 = g_7;
    let _e282 = f2_;
    let _e283 = (*f_8);
    return (vec4<f32>((_e267 * _e268), (4f - ((3f * _e270) * (2f - _e272))), (4f - ((3f * _e276) * (2f - _e278))), (_e282 * _e283)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_272: f32;
    var down: vec4<f32>;
    var param_273: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var endAt: f32;
    var param_274: vec2<i32>;
    var param_275: vec2<i32>;
    var ends: array<f32, 16>;
    var endAt_1: f32;
    var param_276: vec2<i32>;
    var param_277: vec2<i32>;
    var endAt_2: f32;
    var param_278: vec2<i32>;
    var param_279: vec2<i32>;
    var endAt_3: f32;
    var param_280: vec2<i32>;
    var param_281: vec2<i32>;
    var endAt_4: f32;
    var param_282: vec2<i32>;
    var param_283: vec2<i32>;
    var endAt_5: f32;
    var param_284: vec2<i32>;
    var param_285: vec2<i32>;
    var endAt_6: f32;
    var param_286: vec2<i32>;
    var param_287: vec2<i32>;
    var endAt_7: f32;
    var param_288: vec2<i32>;
    var param_289: vec2<i32>;
    var endAt_8: f32;
    var param_290: vec2<i32>;
    var param_291: vec2<i32>;
    var endAt_9: f32;
    var param_292: vec2<i32>;
    var param_293: vec2<i32>;
    var endAt_10: f32;
    var param_294: vec2<i32>;
    var param_295: vec2<i32>;
    var endAt_11: f32;
    var param_296: vec2<i32>;
    var param_297: vec2<i32>;
    var endAt_12: f32;
    var param_298: vec2<i32>;
    var param_299: vec2<i32>;
    var endAt_13: f32;
    var param_300: vec2<i32>;
    var param_301: vec2<i32>;
    var endAt_14: f32;
    var param_302: vec2<i32>;
    var param_303: vec2<i32>;
    var endAt_15: f32;
    var param_304: vec2<i32>;
    var param_305: vec2<i32>;
    var density_5: f32;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: f32;
    var param_309: f32;
    var whole_1: bool;
    var weight_1: f32;
    var marchedFog: vec4<f32>;
    var weight_2: f32;
    var marchedFog_1: vec4<f32>;
    var weight_3: f32;
    var marchedFog_2: vec4<f32>;
    var weight_4: f32;
    var marchedFog_3: vec4<f32>;
    var weight_5: f32;
    var marchedFog_4: vec4<f32>;
    var weight_6: f32;
    var marchedFog_5: vec4<f32>;
    var weight_7: f32;
    var marchedFog_6: vec4<f32>;
    var weight_8: f32;
    var marchedFog_7: vec4<f32>;
    var weight_9: f32;
    var marchedFog_8: vec4<f32>;
    var weight_10: f32;
    var marchedFog_9: vec4<f32>;
    var weight_11: f32;
    var marchedFog_10: vec4<f32>;
    var weight_12: f32;
    var marchedFog_11: vec4<f32>;
    var weight_13: f32;
    var marchedFog_12: vec4<f32>;
    var weight_14: f32;
    var marchedFog_13: vec4<f32>;
    var weight_15: f32;
    var marchedFog_14: vec4<f32>;
    var weight_16: f32;
    var marchedFog_15: vec4<f32>;
    var phi_7157_: bool;
    var phi_7192_: bool;
    var phi_7234_: bool;
    var phi_7276_: bool;
    var phi_7318_: bool;
    var phi_7360_: bool;
    var phi_7402_: bool;
    var phi_7444_: bool;
    var phi_7486_: bool;
    var phi_7528_: bool;
    var phi_7570_: bool;
    var phi_7612_: bool;
    var phi_7654_: bool;
    var phi_7696_: bool;
    var phi_7738_: bool;
    var phi_7780_: bool;
    var phi_7822_: bool;

    let _e360 = (*size_9);
    last_2 = ((_e360 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e366 = (*texel_6);
    first_6 = (((_e366 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e374 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e374 & vec2(1i))) * 0.5f));
    let _e382 = f_9[0u];
    param_272 = _e382;
    let _e383 = spline_u0028_f1_u003b((&param_272));
    across_3 = _e383;
    let _e385 = f_9[1u];
    param_273 = _e385;
    let _e386 = spline_u0028_f1_u003b((&param_273));
    down = _e386;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e387 = (*limit_7);
    near_3 = _e387;
    let _e388 = (*limit_7);
    far_3 = _e388;
    let _e389 = first_6;
    let _e391 = last_2;
    param_274 = clamp((_e389 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e391);
    let _e393 = (*size_9);
    param_275 = _e393;
    let _e394 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_274), (&param_275));
    endAt = _e394.w;
    let _e396 = endAt;
    ends[0i] = _e396;
    let _e398 = near_3;
    let _e399 = endAt;
    near_3 = min(_e398, _e399);
    let _e401 = far_3;
    let _e402 = endAt;
    far_3 = max(_e401, _e402);
    let _e405 = across_3[0u];
    let _e407 = down[0u];
    let _e409 = endAt;
    let _e411 = mean_1;
    mean_1 = (_e411 + ((_e405 * _e407) * _e409));
    let _e413 = first_6;
    let _e415 = last_2;
    param_276 = clamp((_e413 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e415);
    let _e417 = (*size_9);
    param_277 = _e417;
    let _e418 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_276), (&param_277));
    endAt_1 = _e418.w;
    let _e420 = endAt_1;
    ends[1i] = _e420;
    let _e422 = near_3;
    let _e423 = endAt_1;
    near_3 = min(_e422, _e423);
    let _e425 = far_3;
    let _e426 = endAt_1;
    far_3 = max(_e425, _e426);
    let _e429 = across_3[1u];
    let _e431 = down[0u];
    let _e433 = endAt_1;
    let _e435 = mean_1;
    mean_1 = (_e435 + ((_e429 * _e431) * _e433));
    let _e437 = first_6;
    let _e439 = last_2;
    param_278 = clamp((_e437 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e439);
    let _e441 = (*size_9);
    param_279 = _e441;
    let _e442 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_278), (&param_279));
    endAt_2 = _e442.w;
    let _e444 = endAt_2;
    ends[2i] = _e444;
    let _e446 = near_3;
    let _e447 = endAt_2;
    near_3 = min(_e446, _e447);
    let _e449 = far_3;
    let _e450 = endAt_2;
    far_3 = max(_e449, _e450);
    let _e453 = across_3[2u];
    let _e455 = down[0u];
    let _e457 = endAt_2;
    let _e459 = mean_1;
    mean_1 = (_e459 + ((_e453 * _e455) * _e457));
    let _e461 = first_6;
    let _e463 = last_2;
    param_280 = clamp((_e461 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e463);
    let _e465 = (*size_9);
    param_281 = _e465;
    let _e466 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_280), (&param_281));
    endAt_3 = _e466.w;
    let _e468 = endAt_3;
    ends[3i] = _e468;
    let _e470 = near_3;
    let _e471 = endAt_3;
    near_3 = min(_e470, _e471);
    let _e473 = far_3;
    let _e474 = endAt_3;
    far_3 = max(_e473, _e474);
    let _e477 = across_3[3u];
    let _e479 = down[0u];
    let _e481 = endAt_3;
    let _e483 = mean_1;
    mean_1 = (_e483 + ((_e477 * _e479) * _e481));
    let _e485 = first_6;
    let _e487 = last_2;
    param_282 = clamp((_e485 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e487);
    let _e489 = (*size_9);
    param_283 = _e489;
    let _e490 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_282), (&param_283));
    endAt_4 = _e490.w;
    let _e492 = endAt_4;
    ends[4i] = _e492;
    let _e494 = near_3;
    let _e495 = endAt_4;
    near_3 = min(_e494, _e495);
    let _e497 = far_3;
    let _e498 = endAt_4;
    far_3 = max(_e497, _e498);
    let _e501 = across_3[0u];
    let _e503 = down[1u];
    let _e505 = endAt_4;
    let _e507 = mean_1;
    mean_1 = (_e507 + ((_e501 * _e503) * _e505));
    let _e509 = first_6;
    let _e511 = last_2;
    param_284 = clamp((_e509 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e511);
    let _e513 = (*size_9);
    param_285 = _e513;
    let _e514 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_284), (&param_285));
    endAt_5 = _e514.w;
    let _e516 = endAt_5;
    ends[5i] = _e516;
    let _e518 = near_3;
    let _e519 = endAt_5;
    near_3 = min(_e518, _e519);
    let _e521 = far_3;
    let _e522 = endAt_5;
    far_3 = max(_e521, _e522);
    let _e525 = across_3[1u];
    let _e527 = down[1u];
    let _e529 = endAt_5;
    let _e531 = mean_1;
    mean_1 = (_e531 + ((_e525 * _e527) * _e529));
    let _e533 = first_6;
    let _e535 = last_2;
    param_286 = clamp((_e533 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e535);
    let _e537 = (*size_9);
    param_287 = _e537;
    let _e538 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_286), (&param_287));
    endAt_6 = _e538.w;
    let _e540 = endAt_6;
    ends[6i] = _e540;
    let _e542 = near_3;
    let _e543 = endAt_6;
    near_3 = min(_e542, _e543);
    let _e545 = far_3;
    let _e546 = endAt_6;
    far_3 = max(_e545, _e546);
    let _e549 = across_3[2u];
    let _e551 = down[1u];
    let _e553 = endAt_6;
    let _e555 = mean_1;
    mean_1 = (_e555 + ((_e549 * _e551) * _e553));
    let _e557 = first_6;
    let _e559 = last_2;
    param_288 = clamp((_e557 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e559);
    let _e561 = (*size_9);
    param_289 = _e561;
    let _e562 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_288), (&param_289));
    endAt_7 = _e562.w;
    let _e564 = endAt_7;
    ends[7i] = _e564;
    let _e566 = near_3;
    let _e567 = endAt_7;
    near_3 = min(_e566, _e567);
    let _e569 = far_3;
    let _e570 = endAt_7;
    far_3 = max(_e569, _e570);
    let _e573 = across_3[3u];
    let _e575 = down[1u];
    let _e577 = endAt_7;
    let _e579 = mean_1;
    mean_1 = (_e579 + ((_e573 * _e575) * _e577));
    let _e581 = first_6;
    let _e583 = last_2;
    param_290 = clamp((_e581 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e583);
    let _e585 = (*size_9);
    param_291 = _e585;
    let _e586 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_290), (&param_291));
    endAt_8 = _e586.w;
    let _e588 = endAt_8;
    ends[8i] = _e588;
    let _e590 = near_3;
    let _e591 = endAt_8;
    near_3 = min(_e590, _e591);
    let _e593 = far_3;
    let _e594 = endAt_8;
    far_3 = max(_e593, _e594);
    let _e597 = across_3[0u];
    let _e599 = down[2u];
    let _e601 = endAt_8;
    let _e603 = mean_1;
    mean_1 = (_e603 + ((_e597 * _e599) * _e601));
    let _e605 = first_6;
    let _e607 = last_2;
    param_292 = clamp((_e605 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e607);
    let _e609 = (*size_9);
    param_293 = _e609;
    let _e610 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_292), (&param_293));
    endAt_9 = _e610.w;
    let _e612 = endAt_9;
    ends[9i] = _e612;
    let _e614 = near_3;
    let _e615 = endAt_9;
    near_3 = min(_e614, _e615);
    let _e617 = far_3;
    let _e618 = endAt_9;
    far_3 = max(_e617, _e618);
    let _e621 = across_3[1u];
    let _e623 = down[2u];
    let _e625 = endAt_9;
    let _e627 = mean_1;
    mean_1 = (_e627 + ((_e621 * _e623) * _e625));
    let _e629 = first_6;
    let _e631 = last_2;
    param_294 = clamp((_e629 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e631);
    let _e633 = (*size_9);
    param_295 = _e633;
    let _e634 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_294), (&param_295));
    endAt_10 = _e634.w;
    let _e636 = endAt_10;
    ends[10i] = _e636;
    let _e638 = near_3;
    let _e639 = endAt_10;
    near_3 = min(_e638, _e639);
    let _e641 = far_3;
    let _e642 = endAt_10;
    far_3 = max(_e641, _e642);
    let _e645 = across_3[2u];
    let _e647 = down[2u];
    let _e649 = endAt_10;
    let _e651 = mean_1;
    mean_1 = (_e651 + ((_e645 * _e647) * _e649));
    let _e653 = first_6;
    let _e655 = last_2;
    param_296 = clamp((_e653 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e655);
    let _e657 = (*size_9);
    param_297 = _e657;
    let _e658 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_296), (&param_297));
    endAt_11 = _e658.w;
    let _e660 = endAt_11;
    ends[11i] = _e660;
    let _e662 = near_3;
    let _e663 = endAt_11;
    near_3 = min(_e662, _e663);
    let _e665 = far_3;
    let _e666 = endAt_11;
    far_3 = max(_e665, _e666);
    let _e669 = across_3[3u];
    let _e671 = down[2u];
    let _e673 = endAt_11;
    let _e675 = mean_1;
    mean_1 = (_e675 + ((_e669 * _e671) * _e673));
    let _e677 = first_6;
    let _e679 = last_2;
    param_298 = clamp((_e677 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e679);
    let _e681 = (*size_9);
    param_299 = _e681;
    let _e682 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_298), (&param_299));
    endAt_12 = _e682.w;
    let _e684 = endAt_12;
    ends[12i] = _e684;
    let _e686 = near_3;
    let _e687 = endAt_12;
    near_3 = min(_e686, _e687);
    let _e689 = far_3;
    let _e690 = endAt_12;
    far_3 = max(_e689, _e690);
    let _e693 = across_3[0u];
    let _e695 = down[3u];
    let _e697 = endAt_12;
    let _e699 = mean_1;
    mean_1 = (_e699 + ((_e693 * _e695) * _e697));
    let _e701 = first_6;
    let _e703 = last_2;
    param_300 = clamp((_e701 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e703);
    let _e705 = (*size_9);
    param_301 = _e705;
    let _e706 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_300), (&param_301));
    endAt_13 = _e706.w;
    let _e708 = endAt_13;
    ends[13i] = _e708;
    let _e710 = near_3;
    let _e711 = endAt_13;
    near_3 = min(_e710, _e711);
    let _e713 = far_3;
    let _e714 = endAt_13;
    far_3 = max(_e713, _e714);
    let _e717 = across_3[1u];
    let _e719 = down[3u];
    let _e721 = endAt_13;
    let _e723 = mean_1;
    mean_1 = (_e723 + ((_e717 * _e719) * _e721));
    let _e725 = first_6;
    let _e727 = last_2;
    param_302 = clamp((_e725 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e727);
    let _e729 = (*size_9);
    param_303 = _e729;
    let _e730 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_302), (&param_303));
    endAt_14 = _e730.w;
    let _e732 = endAt_14;
    ends[14i] = _e732;
    let _e734 = near_3;
    let _e735 = endAt_14;
    near_3 = min(_e734, _e735);
    let _e737 = far_3;
    let _e738 = endAt_14;
    far_3 = max(_e737, _e738);
    let _e741 = across_3[2u];
    let _e743 = down[3u];
    let _e745 = endAt_14;
    let _e747 = mean_1;
    mean_1 = (_e747 + ((_e741 * _e743) * _e745));
    let _e749 = first_6;
    let _e751 = last_2;
    param_304 = clamp((_e749 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e751);
    let _e753 = (*size_9);
    param_305 = _e753;
    let _e754 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_304), (&param_305));
    endAt_15 = _e754.w;
    let _e756 = endAt_15;
    ends[15i] = _e756;
    let _e758 = near_3;
    let _e759 = endAt_15;
    near_3 = min(_e758, _e759);
    let _e761 = far_3;
    let _e762 = endAt_15;
    far_3 = max(_e761, _e762);
    let _e765 = across_3[3u];
    let _e767 = down[3u];
    let _e769 = endAt_15;
    let _e771 = mean_1;
    mean_1 = (_e771 + ((_e765 * _e767) * _e769));
    let _e773 = (*eye_11);
    param_306 = _e773;
    let _e774 = (*ray_18);
    param_307 = _e774;
    let _e775 = near_3;
    param_308 = _e775;
    let _e776 = far_3;
    param_309 = _e776;
    let _e777 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_306), (&param_307), (&param_308), (&param_309));
    density_5 = _e777;
    let _e778 = far_3;
    let _e779 = near_3;
    let _e781 = density_5;
    let _e783 = (((_e778 - _e779) * _e781) < 0.25f);
    phi_7157_ = _e783;
    if _e783 {
        let _e784 = mean_1;
        let _e785 = (*limit_7);
        let _e788 = density_5;
        phi_7157_ = ((abs((_e784 - _e785)) * _e788) < 0.02f);
    }
    let _e792 = phi_7157_;
    whole_1 = _e792;
    let _e794 = across_3[0u];
    let _e796 = down[0u];
    weight_1 = (_e794 * _e796);
    let _e798 = first_6;
    let _e800 = last_2;
    let _e802 = textureLoad(marchedTexture, clamp((_e798 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e800), 0i);
    marchedFog = _e802;
    let _e803 = whole_1;
    phi_7192_ = _e803;
    if !(_e803) {
        let _e806 = ends[0i];
        let _e807 = (*limit_7);
        let _e810 = density_5;
        let _e813 = marchedFog[3u];
        phi_7192_ = (((abs((_e806 - _e807)) * _e810) * _e813) <= 0.035f);
    }
    let _e817 = phi_7192_;
    if _e817 {
        let _e818 = weight_1;
        let _e819 = marchedFog;
        let _e821 = sum_4;
        sum_4 = (_e821 + (_e819 * _e818));
        let _e823 = weight_1;
        let _e824 = total_1;
        total_1 = (_e824 + _e823);
    }
    let _e827 = across_3[1u];
    let _e829 = down[0u];
    weight_2 = (_e827 * _e829);
    let _e831 = first_6;
    let _e833 = last_2;
    let _e835 = textureLoad(marchedTexture, clamp((_e831 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e833), 0i);
    marchedFog_1 = _e835;
    let _e836 = whole_1;
    phi_7234_ = _e836;
    if !(_e836) {
        let _e839 = ends[1i];
        let _e840 = (*limit_7);
        let _e843 = density_5;
        let _e846 = marchedFog_1[3u];
        phi_7234_ = (((abs((_e839 - _e840)) * _e843) * _e846) <= 0.035f);
    }
    let _e850 = phi_7234_;
    if _e850 {
        let _e851 = weight_2;
        let _e852 = marchedFog_1;
        let _e854 = sum_4;
        sum_4 = (_e854 + (_e852 * _e851));
        let _e856 = weight_2;
        let _e857 = total_1;
        total_1 = (_e857 + _e856);
    }
    let _e860 = across_3[2u];
    let _e862 = down[0u];
    weight_3 = (_e860 * _e862);
    let _e864 = first_6;
    let _e866 = last_2;
    let _e868 = textureLoad(marchedTexture, clamp((_e864 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e866), 0i);
    marchedFog_2 = _e868;
    let _e869 = whole_1;
    phi_7276_ = _e869;
    if !(_e869) {
        let _e872 = ends[2i];
        let _e873 = (*limit_7);
        let _e876 = density_5;
        let _e879 = marchedFog_2[3u];
        phi_7276_ = (((abs((_e872 - _e873)) * _e876) * _e879) <= 0.035f);
    }
    let _e883 = phi_7276_;
    if _e883 {
        let _e884 = weight_3;
        let _e885 = marchedFog_2;
        let _e887 = sum_4;
        sum_4 = (_e887 + (_e885 * _e884));
        let _e889 = weight_3;
        let _e890 = total_1;
        total_1 = (_e890 + _e889);
    }
    let _e893 = across_3[3u];
    let _e895 = down[0u];
    weight_4 = (_e893 * _e895);
    let _e897 = first_6;
    let _e899 = last_2;
    let _e901 = textureLoad(marchedTexture, clamp((_e897 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e899), 0i);
    marchedFog_3 = _e901;
    let _e902 = whole_1;
    phi_7318_ = _e902;
    if !(_e902) {
        let _e905 = ends[3i];
        let _e906 = (*limit_7);
        let _e909 = density_5;
        let _e912 = marchedFog_3[3u];
        phi_7318_ = (((abs((_e905 - _e906)) * _e909) * _e912) <= 0.035f);
    }
    let _e916 = phi_7318_;
    if _e916 {
        let _e917 = weight_4;
        let _e918 = marchedFog_3;
        let _e920 = sum_4;
        sum_4 = (_e920 + (_e918 * _e917));
        let _e922 = weight_4;
        let _e923 = total_1;
        total_1 = (_e923 + _e922);
    }
    let _e926 = across_3[0u];
    let _e928 = down[1u];
    weight_5 = (_e926 * _e928);
    let _e930 = first_6;
    let _e932 = last_2;
    let _e934 = textureLoad(marchedTexture, clamp((_e930 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e932), 0i);
    marchedFog_4 = _e934;
    let _e935 = whole_1;
    phi_7360_ = _e935;
    if !(_e935) {
        let _e938 = ends[4i];
        let _e939 = (*limit_7);
        let _e942 = density_5;
        let _e945 = marchedFog_4[3u];
        phi_7360_ = (((abs((_e938 - _e939)) * _e942) * _e945) <= 0.035f);
    }
    let _e949 = phi_7360_;
    if _e949 {
        let _e950 = weight_5;
        let _e951 = marchedFog_4;
        let _e953 = sum_4;
        sum_4 = (_e953 + (_e951 * _e950));
        let _e955 = weight_5;
        let _e956 = total_1;
        total_1 = (_e956 + _e955);
    }
    let _e959 = across_3[1u];
    let _e961 = down[1u];
    weight_6 = (_e959 * _e961);
    let _e963 = first_6;
    let _e965 = last_2;
    let _e967 = textureLoad(marchedTexture, clamp((_e963 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e965), 0i);
    marchedFog_5 = _e967;
    let _e968 = whole_1;
    phi_7402_ = _e968;
    if !(_e968) {
        let _e971 = ends[5i];
        let _e972 = (*limit_7);
        let _e975 = density_5;
        let _e978 = marchedFog_5[3u];
        phi_7402_ = (((abs((_e971 - _e972)) * _e975) * _e978) <= 0.035f);
    }
    let _e982 = phi_7402_;
    if _e982 {
        let _e983 = weight_6;
        let _e984 = marchedFog_5;
        let _e986 = sum_4;
        sum_4 = (_e986 + (_e984 * _e983));
        let _e988 = weight_6;
        let _e989 = total_1;
        total_1 = (_e989 + _e988);
    }
    let _e992 = across_3[2u];
    let _e994 = down[1u];
    weight_7 = (_e992 * _e994);
    let _e996 = first_6;
    let _e998 = last_2;
    let _e1000 = textureLoad(marchedTexture, clamp((_e996 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e998), 0i);
    marchedFog_6 = _e1000;
    let _e1001 = whole_1;
    phi_7444_ = _e1001;
    if !(_e1001) {
        let _e1004 = ends[6i];
        let _e1005 = (*limit_7);
        let _e1008 = density_5;
        let _e1011 = marchedFog_6[3u];
        phi_7444_ = (((abs((_e1004 - _e1005)) * _e1008) * _e1011) <= 0.035f);
    }
    let _e1015 = phi_7444_;
    if _e1015 {
        let _e1016 = weight_7;
        let _e1017 = marchedFog_6;
        let _e1019 = sum_4;
        sum_4 = (_e1019 + (_e1017 * _e1016));
        let _e1021 = weight_7;
        let _e1022 = total_1;
        total_1 = (_e1022 + _e1021);
    }
    let _e1025 = across_3[3u];
    let _e1027 = down[1u];
    weight_8 = (_e1025 * _e1027);
    let _e1029 = first_6;
    let _e1031 = last_2;
    let _e1033 = textureLoad(marchedTexture, clamp((_e1029 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e1031), 0i);
    marchedFog_7 = _e1033;
    let _e1034 = whole_1;
    phi_7486_ = _e1034;
    if !(_e1034) {
        let _e1037 = ends[7i];
        let _e1038 = (*limit_7);
        let _e1041 = density_5;
        let _e1044 = marchedFog_7[3u];
        phi_7486_ = (((abs((_e1037 - _e1038)) * _e1041) * _e1044) <= 0.035f);
    }
    let _e1048 = phi_7486_;
    if _e1048 {
        let _e1049 = weight_8;
        let _e1050 = marchedFog_7;
        let _e1052 = sum_4;
        sum_4 = (_e1052 + (_e1050 * _e1049));
        let _e1054 = weight_8;
        let _e1055 = total_1;
        total_1 = (_e1055 + _e1054);
    }
    let _e1058 = across_3[0u];
    let _e1060 = down[2u];
    weight_9 = (_e1058 * _e1060);
    let _e1062 = first_6;
    let _e1064 = last_2;
    let _e1066 = textureLoad(marchedTexture, clamp((_e1062 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e1064), 0i);
    marchedFog_8 = _e1066;
    let _e1067 = whole_1;
    phi_7528_ = _e1067;
    if !(_e1067) {
        let _e1070 = ends[8i];
        let _e1071 = (*limit_7);
        let _e1074 = density_5;
        let _e1077 = marchedFog_8[3u];
        phi_7528_ = (((abs((_e1070 - _e1071)) * _e1074) * _e1077) <= 0.035f);
    }
    let _e1081 = phi_7528_;
    if _e1081 {
        let _e1082 = weight_9;
        let _e1083 = marchedFog_8;
        let _e1085 = sum_4;
        sum_4 = (_e1085 + (_e1083 * _e1082));
        let _e1087 = weight_9;
        let _e1088 = total_1;
        total_1 = (_e1088 + _e1087);
    }
    let _e1091 = across_3[1u];
    let _e1093 = down[2u];
    weight_10 = (_e1091 * _e1093);
    let _e1095 = first_6;
    let _e1097 = last_2;
    let _e1099 = textureLoad(marchedTexture, clamp((_e1095 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e1097), 0i);
    marchedFog_9 = _e1099;
    let _e1100 = whole_1;
    phi_7570_ = _e1100;
    if !(_e1100) {
        let _e1103 = ends[9i];
        let _e1104 = (*limit_7);
        let _e1107 = density_5;
        let _e1110 = marchedFog_9[3u];
        phi_7570_ = (((abs((_e1103 - _e1104)) * _e1107) * _e1110) <= 0.035f);
    }
    let _e1114 = phi_7570_;
    if _e1114 {
        let _e1115 = weight_10;
        let _e1116 = marchedFog_9;
        let _e1118 = sum_4;
        sum_4 = (_e1118 + (_e1116 * _e1115));
        let _e1120 = weight_10;
        let _e1121 = total_1;
        total_1 = (_e1121 + _e1120);
    }
    let _e1124 = across_3[2u];
    let _e1126 = down[2u];
    weight_11 = (_e1124 * _e1126);
    let _e1128 = first_6;
    let _e1130 = last_2;
    let _e1132 = textureLoad(marchedTexture, clamp((_e1128 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e1130), 0i);
    marchedFog_10 = _e1132;
    let _e1133 = whole_1;
    phi_7612_ = _e1133;
    if !(_e1133) {
        let _e1136 = ends[10i];
        let _e1137 = (*limit_7);
        let _e1140 = density_5;
        let _e1143 = marchedFog_10[3u];
        phi_7612_ = (((abs((_e1136 - _e1137)) * _e1140) * _e1143) <= 0.035f);
    }
    let _e1147 = phi_7612_;
    if _e1147 {
        let _e1148 = weight_11;
        let _e1149 = marchedFog_10;
        let _e1151 = sum_4;
        sum_4 = (_e1151 + (_e1149 * _e1148));
        let _e1153 = weight_11;
        let _e1154 = total_1;
        total_1 = (_e1154 + _e1153);
    }
    let _e1157 = across_3[3u];
    let _e1159 = down[2u];
    weight_12 = (_e1157 * _e1159);
    let _e1161 = first_6;
    let _e1163 = last_2;
    let _e1165 = textureLoad(marchedTexture, clamp((_e1161 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e1163), 0i);
    marchedFog_11 = _e1165;
    let _e1166 = whole_1;
    phi_7654_ = _e1166;
    if !(_e1166) {
        let _e1169 = ends[11i];
        let _e1170 = (*limit_7);
        let _e1173 = density_5;
        let _e1176 = marchedFog_11[3u];
        phi_7654_ = (((abs((_e1169 - _e1170)) * _e1173) * _e1176) <= 0.035f);
    }
    let _e1180 = phi_7654_;
    if _e1180 {
        let _e1181 = weight_12;
        let _e1182 = marchedFog_11;
        let _e1184 = sum_4;
        sum_4 = (_e1184 + (_e1182 * _e1181));
        let _e1186 = weight_12;
        let _e1187 = total_1;
        total_1 = (_e1187 + _e1186);
    }
    let _e1190 = across_3[0u];
    let _e1192 = down[3u];
    weight_13 = (_e1190 * _e1192);
    let _e1194 = first_6;
    let _e1196 = last_2;
    let _e1198 = textureLoad(marchedTexture, clamp((_e1194 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e1196), 0i);
    marchedFog_12 = _e1198;
    let _e1199 = whole_1;
    phi_7696_ = _e1199;
    if !(_e1199) {
        let _e1202 = ends[12i];
        let _e1203 = (*limit_7);
        let _e1206 = density_5;
        let _e1209 = marchedFog_12[3u];
        phi_7696_ = (((abs((_e1202 - _e1203)) * _e1206) * _e1209) <= 0.035f);
    }
    let _e1213 = phi_7696_;
    if _e1213 {
        let _e1214 = weight_13;
        let _e1215 = marchedFog_12;
        let _e1217 = sum_4;
        sum_4 = (_e1217 + (_e1215 * _e1214));
        let _e1219 = weight_13;
        let _e1220 = total_1;
        total_1 = (_e1220 + _e1219);
    }
    let _e1223 = across_3[1u];
    let _e1225 = down[3u];
    weight_14 = (_e1223 * _e1225);
    let _e1227 = first_6;
    let _e1229 = last_2;
    let _e1231 = textureLoad(marchedTexture, clamp((_e1227 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e1229), 0i);
    marchedFog_13 = _e1231;
    let _e1232 = whole_1;
    phi_7738_ = _e1232;
    if !(_e1232) {
        let _e1235 = ends[13i];
        let _e1236 = (*limit_7);
        let _e1239 = density_5;
        let _e1242 = marchedFog_13[3u];
        phi_7738_ = (((abs((_e1235 - _e1236)) * _e1239) * _e1242) <= 0.035f);
    }
    let _e1246 = phi_7738_;
    if _e1246 {
        let _e1247 = weight_14;
        let _e1248 = marchedFog_13;
        let _e1250 = sum_4;
        sum_4 = (_e1250 + (_e1248 * _e1247));
        let _e1252 = weight_14;
        let _e1253 = total_1;
        total_1 = (_e1253 + _e1252);
    }
    let _e1256 = across_3[2u];
    let _e1258 = down[3u];
    weight_15 = (_e1256 * _e1258);
    let _e1260 = first_6;
    let _e1262 = last_2;
    let _e1264 = textureLoad(marchedTexture, clamp((_e1260 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e1262), 0i);
    marchedFog_14 = _e1264;
    let _e1265 = whole_1;
    phi_7780_ = _e1265;
    if !(_e1265) {
        let _e1268 = ends[14i];
        let _e1269 = (*limit_7);
        let _e1272 = density_5;
        let _e1275 = marchedFog_14[3u];
        phi_7780_ = (((abs((_e1268 - _e1269)) * _e1272) * _e1275) <= 0.035f);
    }
    let _e1279 = phi_7780_;
    if _e1279 {
        let _e1280 = weight_15;
        let _e1281 = marchedFog_14;
        let _e1283 = sum_4;
        sum_4 = (_e1283 + (_e1281 * _e1280));
        let _e1285 = weight_15;
        let _e1286 = total_1;
        total_1 = (_e1286 + _e1285);
    }
    let _e1289 = across_3[3u];
    let _e1291 = down[3u];
    weight_16 = (_e1289 * _e1291);
    let _e1293 = first_6;
    let _e1295 = last_2;
    let _e1297 = textureLoad(marchedTexture, clamp((_e1293 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e1295), 0i);
    marchedFog_15 = _e1297;
    let _e1298 = whole_1;
    phi_7822_ = _e1298;
    if !(_e1298) {
        let _e1301 = ends[15i];
        let _e1302 = (*limit_7);
        let _e1305 = density_5;
        let _e1308 = marchedFog_15[3u];
        phi_7822_ = (((abs((_e1301 - _e1302)) * _e1305) * _e1308) <= 0.035f);
    }
    let _e1312 = phi_7822_;
    if _e1312 {
        let _e1313 = weight_16;
        let _e1314 = marchedFog_15;
        let _e1316 = sum_4;
        sum_4 = (_e1316 + (_e1314 * _e1313));
        let _e1318 = weight_16;
        let _e1319 = total_1;
        total_1 = (_e1319 + _e1318);
    }
    let _e1321 = sum_4;
    let _e1322 = total_1;
    (*fog_2) = (_e1321 / vec4(max(_e1322, 0.00001f)));
    let _e1326 = total_1;
    return (_e1326 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_310: vec2<i32>;
    var param_311: vec2<i32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: f32;
    var param_315: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right: vec2<i32>;
    var below_2: vec2<i32>;
    var a_14: vec4<f32>;
    var param_316: vec2<i32>;
    var param_317: vec2<i32>;
    var b_9: vec4<f32>;
    var param_318: vec2<i32>;
    var param_319: vec2<i32>;
    var c_9: vec4<f32>;
    var param_320: vec2<i32>;
    var param_321: vec2<i32>;
    var d_4: vec4<f32>;
    var param_322: vec2<i32>;
    var param_323: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: f32;
    var param_327: f32;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: f32;
    var param_331: vec4<f32>;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: f32;
    var param_335: vec4<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: f32;
    var param_339: vec4<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: vec4<f32>;
    var sum_5: f32;
    var phi_7861_: bool;
    var phi_8021_: bool;

    let _e314 = unnamed_1.fogData[5i][3u];
    let _e315 = (_e314 <= 0f);
    phi_7861_ = _e315;
    if _e315 {
        let _e316 = (*texel_7);
        param_310 = _e316;
        let _e317 = (*size_10);
        param_311 = _e317;
        let _e318 = (*eye_12);
        param_312 = _e318;
        let _e319 = (*ray_19);
        param_313 = _e319;
        let _e320 = (*limit_8);
        param_314 = _e320;
        let _e321 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
        let _e322 = param_315;
        (*fog_3) = _e322;
        phi_7861_ = _e321;
    }
    let _e324 = phi_7861_;
    if _e324 {
        return true;
    }
    let _e325 = (*size_10);
    last_3 = ((_e325 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e331 = (*texel_7);
    first_7 = ((_e331 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e337 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e337 & vec2(1i))) * 0.5f));
    let _e345 = f_10[0u];
    let _e348 = f_10[1u];
    let _e352 = f_10[0u];
    let _e354 = f_10[1u];
    let _e358 = f_10[0u];
    let _e361 = f_10[1u];
    let _e364 = f_10[0u];
    let _e366 = f_10[1u];
    weights = vec4<f32>(((1f - _e345) * (1f - _e348)), (_e352 * (1f - _e354)), ((1f - _e358) * _e361), (_e364 * _e366));
    let _e369 = first_7;
    let _e372 = last_3;
    across_4 = min((_e369 + vec2(1i)), _e372);
    let _e374 = first_7;
    first_7 = max(_e374, vec2<i32>(0i, 0i));
    let _e377 = across_4[0u];
    let _e379 = first_7[1u];
    right = vec2<i32>(_e377, _e379);
    let _e382 = first_7[0u];
    let _e384 = across_4[1u];
    below_2 = vec2<i32>(_e382, _e384);
    let _e386 = first_7;
    param_316 = _e386;
    let _e387 = (*size_10);
    param_317 = _e387;
    let _e388 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_316), (&param_317));
    a_14 = _e388;
    let _e389 = right;
    param_318 = _e389;
    let _e390 = (*size_10);
    param_319 = _e390;
    let _e391 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_318), (&param_319));
    b_9 = _e391;
    let _e392 = below_2;
    param_320 = _e392;
    let _e393 = (*size_10);
    param_321 = _e393;
    let _e394 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_320), (&param_321));
    c_9 = _e394;
    let _e395 = across_4;
    param_322 = _e395;
    let _e396 = (*size_10);
    param_323 = _e396;
    let _e397 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_322), (&param_323));
    d_4 = _e397;
    let _e399 = a_14[3u];
    let _e401 = b_9[3u];
    let _e403 = c_9[3u];
    let _e405 = d_4[3u];
    ends_1 = vec4<f32>(_e399, _e401, _e403, _e405);
    let _e407 = (*limit_8);
    let _e409 = ends_1[0u];
    let _e411 = ends_1[1u];
    let _e414 = ends_1[2u];
    let _e416 = ends_1[3u];
    near_4 = min(_e407, min(min(_e409, _e411), min(_e414, _e416)));
    let _e420 = (*limit_8);
    let _e422 = ends_1[0u];
    let _e424 = ends_1[1u];
    let _e427 = ends_1[2u];
    let _e429 = ends_1[3u];
    far_4 = max(_e420, max(max(_e422, _e424), max(_e427, _e429)));
    let _e433 = (*eye_12);
    param_324 = _e433;
    let _e434 = (*ray_19);
    param_325 = _e434;
    let _e435 = near_4;
    param_326 = _e435;
    let _e436 = far_4;
    param_327 = _e436;
    let _e437 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_324), (&param_325), (&param_326), (&param_327));
    density_6 = _e437;
    let _e438 = far_4;
    let _e439 = near_4;
    let _e441 = density_6;
    let _e443 = (((_e438 - _e439) * _e441) > 0.25f);
    phi_8021_ = _e443;
    if !(_e443) {
        let _e445 = weights;
        let _e446 = ends_1;
        let _e448 = (*limit_8);
        let _e451 = density_6;
        phi_8021_ = ((abs((dot(_e445, _e446) - _e448)) * _e451) > 0.02f);
    }
    let _e455 = phi_8021_;
    if _e455 {
        let _e456 = ends_1;
        let _e457 = (*limit_8);
        let _e461 = density_6;
        let _e465 = weights;
        weights = (_e465 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e456 - vec4(_e457))) * _e461) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e470 = unnamed_1.fogData[5i][3u];
    if (_e470 > 0f) {
        let _e472 = (*eye_12);
        param_328 = _e472;
        let _e473 = (*ray_19);
        param_329 = _e473;
        let _e474 = (*limit_8);
        param_330 = _e474;
        let _e475 = a_14;
        param_331 = _e475;
        let _e476 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_328), (&param_329), (&param_330), (&param_331));
        let _e478 = (*eye_12);
        param_332 = _e478;
        let _e479 = (*ray_19);
        param_333 = _e479;
        let _e480 = (*limit_8);
        param_334 = _e480;
        let _e481 = b_9;
        param_335 = _e481;
        let _e482 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_332), (&param_333), (&param_334), (&param_335));
        let _e484 = (*eye_12);
        param_336 = _e484;
        let _e485 = (*ray_19);
        param_337 = _e485;
        let _e486 = (*limit_8);
        param_338 = _e486;
        let _e487 = c_9;
        param_339 = _e487;
        let _e488 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_336), (&param_337), (&param_338), (&param_339));
        let _e490 = (*eye_12);
        param_340 = _e490;
        let _e491 = (*ray_19);
        param_341 = _e491;
        let _e492 = (*limit_8);
        param_342 = _e492;
        let _e493 = d_4;
        param_343 = _e493;
        let _e494 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_340), (&param_341), (&param_342), (&param_343));
        let _e497 = weights;
        weights = (_e497 * vec4<f32>(select(0f, 1f, _e476), select(0f, 1f, _e482), select(0f, 1f, _e488), select(0f, 1f, _e494)));
    }
    let _e499 = weights;
    sum_5 = dot(_e499, vec4<f32>(1f, 1f, 1f, 1f));
    let _e501 = sum_5;
    if (_e501 <= 0f) {
        return false;
    }
    let _e504 = weights[0u];
    let _e505 = first_7;
    let _e506 = textureLoad(marchedTexture, _e505, 0i);
    let _e509 = weights[1u];
    let _e510 = right;
    let _e511 = textureLoad(marchedTexture, _e510, 0i);
    let _e515 = weights[2u];
    let _e516 = below_2;
    let _e517 = textureLoad(marchedTexture, _e516, 0i);
    let _e521 = weights[3u];
    let _e522 = across_4;
    let _e523 = textureLoad(marchedTexture, _e522, 0i);
    let _e526 = sum_5;
    (*fog_3) = (((((_e506 * _e504) + (_e511 * _e509)) + (_e517 * _e515)) + (_e523 * _e521)) / vec4(_e526));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e256 = (*p_23);
    return fract((52.982918f * fract(dot(_e256, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_65: vec3<f32>;

    let _e259 = (*v_8);
    let _e260 = (*v_8);
    length2_ = dot(_e259, _e260);
    let _e262 = length2_;
    if (_e262 > 0.00000000000000000001f) {
        let _e264 = (*v_8);
        let _e265 = length2_;
        local_65 = (_e264 * inverseSqrt(_e265));
    } else {
        let _e268 = (*fallback);
        local_65 = _e268;
    }
    let _e269 = local_65;
    return _e269;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_66: vec2<i32>;
    var position_2: vec2<f32>;
    var local_67: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_344: vec2<f32>;
    var param_345: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: vec3<f32>;
    var sunScale: f32;
    var local_68: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_20: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_69: i32;
    var offset_4: f32;
    var param_348: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_349: vec2<i32>;
    var param_350: vec2<i32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: f32;
    var param_359: i32;
    var param_360: f32;
    var param_361: vec2<i32>;
    var param_362: vec3<f32>;
    var param_363: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_17: f32;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: f32;
    var param_368: i32;
    var param_369: f32;
    var param_370: vec2<i32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var cloud: vec4<f32>;
    var param_375: vec2<f32>;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: vec2<f32>;
    var param_379: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: f32;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec2<i32>;
    var param_386: bool;
    var param_387: f32;
    var param_388: f32;
    var param_389: f32;
    var param_390: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: vec3<f32>;
    var param_394: f32;
    var added: vec3<f32>;
    var param_395: vec3<f32>;
    var veil: f32;
    var phi_8410_: bool;
    var phi_8495_: bool;
    var phi_8516_: bool;
    var phi_8602_: bool;
    var phi_8719_: bool;
    var phi_8720_: bool;

    let _e354 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e354);
    let _e359 = unnamed_1.fogData[52i][3u];
    if (i32(_e359) == 1i) {
        let _e362 = gl_FragCoord_1;
        local_66 = (vec2(2i) * vec2<i32>(_e362.xy));
    } else {
        let _e367 = gl_FragCoord_1;
        local_66 = vec2<i32>(_e367.xy);
    }
    let _e370 = local_66;
    let _e371 = size_11;
    texel_8 = min(_e370, (_e371 - vec2(1i)));
    let _e378 = unnamed_1.fogData[52i][3u];
    if (i32(_e378) == 1i) {
        let _e381 = texel_8;
        local_67 = (vec2<f32>(_e381) + vec2(1f));
    } else {
        let _e385 = gl_FragCoord_1;
        local_67 = _e385.xy;
    }
    let _e387 = local_67;
    position_2 = _e387;
    let _e388 = position_2;
    param_344 = _e388;
    let _e389 = size_11;
    param_345 = _e389;
    let _e390 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_344), (&param_345));
    ndc_1 = _e390;
    let _e391 = texel_8;
    let _e392 = textureLoad(sceneDepthTexture, _e391, 0i);
    d_5 = _e392.x;
    let _e394 = d_5;
    sky_1 = (_e394 <= 0f);
    let _e398 = unnamed_1.fogMatrices[0i];
    let _e399 = ndc_1;
    let _e400 = d_5;
    hit_1 = (_e398 * vec4<f32>(_e399.x, _e399.y, _e400, 1f));
    let _e407 = unnamed_1.fogData[0i];
    eye_13 = _e407.xyz;
    let _e411 = unnamed_1.fogData[1i];
    param_346 = _e411.xyz;
    param_347 = vec3<f32>(0f, 0f, 0f);
    let _e413 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_346), (&param_347));
    l_5 = _e413;
    let _e414 = l_5;
    let _e415 = l_5;
    if (dot(_e414, _e415) > 0f) {
        let _e421 = unnamed_1.fogData[4i][0u];
        local_68 = _e421;
    } else {
        local_68 = 0f;
    }
    let _e422 = local_68;
    sunScale = _e422;
    let _e423 = hit_1;
    let _e426 = hit_1[3u];
    let _e429 = eye_13;
    path_1 = ((_e423.xyz / vec3(_e426)) - _e429);
    let _e431 = path_1;
    dist_2 = length(_e431);
    let _e433 = dist_2;
    let _e435 = !((_e433 > 0.00001f));
    phi_8410_ = _e435;
    if !(_e435) {
        let _e437 = dist_2;
        phi_8410_ = !((_e437 < 1000000000000000000000000000000f));
    }
    let _e441 = phi_8410_;
    if _e441 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e442 = path_1;
    let _e443 = dist_2;
    ray_20 = (_e442 / vec3(_e443));
    let _e449 = unnamed_1.fogData[0i][3u];
    time_4 = _e449;
    let _e450 = dist_2;
    let _e454 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e450, _e454);
    let _e459 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e459), 1i);
    let _e462 = gl_FragCoord_1;
    rows_1 = _e462.xy;
    let _e467 = unnamed_1.fogData[52i][3u];
    if (i32(_e467) == 1i) {
        let _e471 = size_11[1u];
        local_69 = ((_e471 + 1i) / 2i);
    } else {
        let _e475 = size_11[1u];
        local_69 = _e475;
    }
    let _e476 = local_69;
    let _e479 = rows_1[1u];
    rows_1[1u] = (f32(_e476) - _e479);
    let _e482 = rows_1;
    param_348 = _e482;
    let _e483 = dither_u0028_vf2_u003b((&param_348));
    let _e487 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e483 + fract(_e487)));
    let _e493 = unnamed.localLights[1i];
    grid_2 = _e493;
    let _e494 = ndc_1;
    let _e498 = grid_2;
    let _e502 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e494 * 0.5f) + vec2(0.5f)) * _e498.xy)), vec2<f32>(0f, 0f), max((_e502.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e512 = unnamed_1.fogData[6i][1u];
    let _e513 = (_e512 > 0f);
    phi_8495_ = _e513;
    if _e513 {
        let _e517 = unnamed_1.fogData[7i][3u];
        phi_8495_ = (_e517 > 0f);
    }
    let _e520 = phi_8495_;
    clouds_3 = _e520;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e524 = unnamed_1.fogData[52i][3u];
    let _e526 = (i32(_e524) == 2i);
    phi_8516_ = _e526;
    if _e526 {
        let _e527 = texel_8;
        param_349 = _e527;
        let _e528 = size_11;
        param_350 = _e528;
        let _e529 = eye_13;
        param_351 = _e529;
        let _e530 = ray_20;
        param_352 = _e530;
        let _e531 = limit_9;
        param_353 = _e531;
        let _e532 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_349), (&param_350), (&param_351), (&param_352), (&param_353), (&param_354));
        let _e533 = param_354;
        blended = _e533;
        phi_8516_ = _e532;
    }
    let _e535 = phi_8516_;
    if _e535 {
        let _e536 = blended;
        scattered_2 = _e536.xyz;
        let _e539 = blended[3u];
        transmittance_1 = _e539;
    } else {
        let _e540 = eye_13;
        param_355 = _e540;
        let _e541 = ray_20;
        param_356 = _e541;
        let _e542 = l_5;
        param_357 = _e542;
        let _e543 = limit_9;
        param_358 = _e543;
        let _e544 = steps_2;
        param_359 = _e544;
        let _e545 = offset_4;
        param_360 = _e545;
        let _e546 = tile_5;
        param_361 = _e546;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363));
        let _e547 = param_362;
        scattered_2 = _e547;
        let _e548 = param_363;
        transmittance_1 = _e548;
    }
    let _e552 = unnamed_1.fogData[52i][3u];
    if (i32(_e552) == 1i) {
        let _e555 = scattered_2;
        let _e558 = clamp(_e555, vec3(0f), vec3(65504f));
        let _e559 = transmittance_1;
        pixel = vec4<f32>(_e558.x, _e558.y, _e558.z, _e559);
        return;
    }
    let _e564 = transmittance_1;
    clearing_1 = _e564;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e565 = dist_2;
    smokeAt = _e565;
    let _e569 = unnamed_1.fogData[48i][3u];
    if (i32(_e569) > 0i) {
        let _e572 = texel_8;
        let _e573 = textureLoad(resolvedSmokeTexture, _e572, 0i);
        smoke_1 = _e573;
        let _e575 = smoke_1[3u];
        smoke_1[3u] = clamp(_e575, 0f, 1f);
        let _e578 = scattered_2;
        let _e579 = transmittance_1;
        air = vec4<f32>(_e578.x, _e578.y, _e578.z, _e579);
        let _e585 = smoke_1[3u];
        let _e586 = (_e585 > 0f);
        phi_8602_ = _e586;
        if !(_e586) {
            let _e588 = smoke_1;
            phi_8602_ = any((_e588.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e593 = phi_8602_;
        if _e593 {
            let _e594 = texel_8;
            let _e595 = textureLoad(accumulationLayerTexture, _e594, 0i);
            layered = _e595;
            let _e599 = unnamed_1.fogData[48i][3u];
            let _e604 = layered[((i32(_e599) - 1i) / 4i)];
            weight_17 = _e604;
            let _e605 = weight_17;
            if (_e605 > 0.0001f) {
                let _e610 = unnamed_1.fogData[48i][3u];
                let _e615 = layered[((i32(_e610) - 1i) & 3i)];
                let _e616 = weight_17;
                let _e618 = dist_2;
                smokeAt = clamp((_e615 / _e616), 0.001f, _e618);
            }
            let _e620 = smokeAt;
            let _e621 = limit_9;
            if (_e620 < _e621) {
                let _e623 = steps_2;
                let _e626 = eye_13;
                param_364 = _e626;
                let _e627 = ray_20;
                param_365 = _e627;
                let _e628 = l_5;
                param_366 = _e628;
                let _e629 = smokeAt;
                param_367 = _e629;
                param_368 = clamp((_e623 / 3i), 1i, 16i);
                let _e630 = offset_4;
                param_369 = _e630;
                let _e631 = tile_5;
                param_370 = _e631;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372));
                let _e632 = param_371;
                air[0u] = _e632.x;
                air[1u] = _e632.y;
                air[2u] = _e632.z;
                let _e639 = param_372;
                air[3u] = _e639;
            }
        }
    }
    let _e644 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e644 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e646 = layer_5;
    if _e646 {
        let _e647 = eye_13;
        param_373 = _e647;
        let _e648 = ray_20;
        param_374 = _e648;
        let _e649 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_373), (&param_374));
        span_6 = _e649;
        let _e650 = sky_1;
        if !(_e650) {
            let _e653 = span_6[1u];
            let _e654 = dist_2;
            span_6[1u] = min(_e653, _e654);
        }
        let _e658 = span_6[1u];
        let _e660 = span_6[0u];
        if (_e658 > _e660) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e665 = unnamed_1.fogData[49i][3u];
            let _e666 = (_e665 > 0.5f);
            phi_8720_ = _e666;
            if _e666 {
                let _e667 = sky_1;
                phi_8719_ = _e667;
                if !(_e667) {
                    let _e669 = dist_2;
                    let _e671 = span_6[1u];
                    phi_8719_ = (_e669 > _e671);
                }
                let _e674 = phi_8719_;
                phi_8720_ = _e674;
            }
            let _e676 = phi_8720_;
            if _e676 {
                let _e677 = gl_FragCoord_1;
                let _e679 = size_11;
                param_375 = (_e677.xy / vec2<f32>(_e679));
                let _e682 = cloudPicture_u0028_vf2_u003b((&param_375));
                cloud = _e682;
            }
            let _e684 = cloud[3u];
            if (_e684 < 0f) {
                let _e686 = eye_13;
                param_376 = _e686;
                let _e687 = ray_20;
                param_377 = _e687;
                let _e688 = span_6;
                param_378 = _e688;
                let _e689 = offset_4;
                param_379 = _e689;
                let _e690 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_376), (&param_377), (&param_378), (&param_379));
                cloud = _e690;
            }
            let _e691 = transmittance_1;
            let _e692 = cloud;
            let _e695 = scattered_2;
            scattered_2 = (_e695 + (_e692.xyz * _e691));
            let _e698 = cloud[3u];
            let _e699 = transmittance_1;
            transmittance_1 = (_e699 * _e698);
            let _e701 = smokeAt;
            let _e703 = span_6[1u];
            if (_e701 > _e703) {
                let _e705 = air;
                let _e708 = air[3u];
                let _e709 = cloud;
                let _e712 = (_e705.xyz + (_e709.xyz * _e708));
                let _e714 = air[3u];
                let _e716 = cloud[3u];
                air = vec4<f32>(_e712.x, _e712.y, _e712.z, (_e714 * _e716));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e725 = unnamed.weatherData[21i][0u];
    let _e729 = unnamed.weatherData[21i][1u];
    if ((_e725 + _e729) > 0f) {
        let _e735 = unnamed_1.fogMatrices[0i][0];
        let _e740 = size_11[0u];
        let _e743 = hit_1[3u];
        let _e745 = dist_2;
        pixelAngle_1 = ((2f * length(_e735.xyz)) / (f32(_e740) * max((abs(_e743) * _e745), 0.00000000000000000001f)));
        let _e750 = eye_13;
        param_380 = _e750;
        let _e751 = ray_20;
        param_381 = _e751;
        let _e752 = dist_2;
        param_382 = _e752;
        let _e753 = time_4;
        param_383 = _e753;
        let _e754 = l_5;
        param_384 = _e754;
        let _e755 = tile_5;
        param_385 = _e755;
        let _e756 = clouds_3;
        param_386 = _e756;
        let _e757 = clearing_1;
        param_387 = _e757;
        let _e758 = limit_9;
        param_388 = _e758;
        let _e759 = pixelAngle_1;
        param_389 = _e759;
        let _e760 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
        let _e761 = param_390;
        glow_3 = _e761;
        flakes = _e760;
        let _e762 = scattered_2;
        let _e764 = flakes[3u];
        let _e767 = flakes;
        scattered_2 = ((_e762 * (1f - _e764)) + _e767.xyz);
        let _e771 = flakes[3u];
        let _e773 = transmittance_1;
        transmittance_1 = (_e773 * (1f - _e771));
        let _e775 = air;
        let _e778 = flakes[3u];
        let _e781 = flakes;
        let _e783 = ((_e775.xyz * (1f - _e778)) + _e781.xyz);
        let _e785 = air[3u];
        let _e787 = flakes[3u];
        air = vec4<f32>(_e783.x, _e783.y, _e783.z, (_e785 * (1f - _e787)));
        let _e797 = unnamed_1.fogData[1i][3u];
        let _e798 = glow_3;
        glow_3 = (_e798 * _e797);
    }
    let _e800 = scattered_2;
    let _e804 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e800 * _e804);
    let _e806 = air;
    let _e811 = unnamed_1.fogData[1i][3u];
    nearer = (_e806.xyz * _e811);
    let _e814 = smoke_1[3u];
    open_2 = (1f - _e814);
    let _e819 = unnamed_1.fogData[4i][3u];
    if (_e819 > 0.5f) {
        let _e821 = radiance_1;
        let _e822 = open_2;
        let _e824 = nearer;
        let _e826 = smoke_1[3u];
        let _e829 = smoke_1;
        let _e832 = air[3u];
        let _e835 = glow_3;
        let _e839 = clamp(((((_e821 * _e822) + (_e824 * _e826)) + (_e829.xyz * _e832)) + _e835), vec3(0f), vec3(65504f));
        let _e840 = transmittance_1;
        let _e841 = open_2;
        pixel = vec4<f32>(_e839.x, _e839.y, _e839.z, (_e840 * _e841));
        return;
    }
    let _e847 = transmittance_1;
    coverage_1 = (1f - _e847);
    let _e849 = radiance_1;
    param_391 = _e849;
    let _e850 = coverage_1;
    param_392 = _e850;
    let _e851 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_391), (&param_392));
    display = _e851;
    let _e852 = display;
    let _e853 = offset_4;
    let _e856 = coverage_1;
    display = max((_e852 + vec3((((_e853 - 0.5f) / 255f) * _e856))), vec3(0f));
    let _e865 = unnamed_1.fogData[48i][3u];
    if (i32(_e865) > 0i) {
        let _e868 = display;
        let _e869 = open_2;
        let _e872 = air[3u];
        let _e874 = nearer;
        param_393 = _e874;
        param_394 = (1f - _e872);
        let _e875 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_393), (&param_394));
        let _e877 = smoke_1[3u];
        let _e880 = smoke_1;
        let _e883 = air[3u];
        display = (((_e868 * _e869) + (_e875 * _e877)) + (_e880.xyz * _e883));
    }
    let _e886 = glow_3;
    param_395 = _e886;
    let _e887 = linearToSrgb_u0028_vf3_u003b((&param_395));
    added = (_e887 * 0.5f);
    let _e890 = added[0u];
    let _e892 = added[1u];
    let _e894 = added[2u];
    veil = min(_e890, min(_e892, _e894));
    let _e897 = display;
    let _e898 = veil;
    let _e901 = added;
    let _e902 = ((_e897 * (1f - _e898)) + _e901);
    let _e903 = transmittance_1;
    let _e904 = open_2;
    let _e906 = veil;
    pixel = vec4<f32>(_e902.x, _e902.y, _e902.z, ((_e903 * _e904) * (1f - _e906)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
