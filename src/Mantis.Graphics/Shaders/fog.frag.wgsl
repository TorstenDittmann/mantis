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
    let _e279 = (*c);
    (*c) = clamp(_e279, vec3(0f), vec3(1f));
    let _e283 = (*c);
    let _e288 = (*c);
    let _e290 = (*c);
    return select(((pow(_e283, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e288 * 12.92f), (_e290 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e282 = (*coverage);
    if (_e282 > 0.00001f) {
        let _e284 = (*radiance);
        let _e285 = (*coverage);
        param = (_e284 / vec3(_e285));
        let _e288 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e289 = (*coverage);
        local = (_e288 * _e289);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e291 = local;
    return _e291;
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
    var phi_429_: bool;
    var phi_437_: bool;

    let _e293 = (*layer)[1u];
    let _e294 = (_e293 <= 0f);
    phi_429_ = _e294;
    if !(_e294) {
        let _e297 = (*map)[3u];
        phi_429_ = (_e297 <= 0f);
    }
    let _e300 = phi_429_;
    phi_437_ = _e300;
    if !(_e300) {
        let _e303 = (*l)[1u];
        phi_437_ = (_e303 <= 0.01f);
    }
    let _e306 = phi_437_;
    if _e306 {
        return 1f;
    }
    let _e308 = (*p)[1u];
    let _e310 = (*layer)[0u];
    let _e313 = (*layer)[1u];
    h = max(((_e308 - _e310) / _e313), 0f);
    let _e316 = h;
    if (_e316 >= 1f) {
        return 1f;
    }
    let _e318 = (*p);
    let _e320 = (*l);
    let _e323 = (*layer)[0u];
    let _e325 = (*p)[1u];
    let _e328 = (*l)[1u];
    let _e332 = (*layer);
    let _e336 = (*map)[0u];
    at = ((((_e318.xz + (_e320.xz * ((_e323 - _e325) / _e328))) - _e332.zw) * _e336) - vec2(0.5f));
    let _e340 = at;
    side = abs(((_e340 / vec2(127.5f)) - vec2(1f)));
    let _e347 = side[0u];
    let _e349 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e347, _e349)));
    let _e354 = (*map)[2u];
    light = _e354;
    let _e355 = inside;
    if (_e355 > 0f) {
        let _e357 = at;
        let _e360 = (*map)[1u];
        texel = (vec2<i32>(_e357) + vec2<i32>(i32(_e360), 0i));
        let _e364 = at;
        f = fract(_e364);
        let _e366 = texel;
        let _e367 = textureLoad(localLightDataTexture, _e366, 0i);
        let _e368 = texel;
        let _e370 = textureLoad(localLightDataTexture, (_e368 + vec2<i32>(1i, 0i)), 0i);
        let _e372 = f[0u];
        let _e375 = texel;
        let _e377 = textureLoad(localLightDataTexture, (_e375 + vec2<i32>(0i, 1i)), 0i);
        let _e378 = texel;
        let _e380 = textureLoad(localLightDataTexture, (_e378 + vec2<i32>(1i, 1i)), 0i);
        let _e382 = f[0u];
        let _e386 = f[1u];
        depth = mix(mix(_e367, _e370, vec4(_e372)), mix(_e377, _e380, vec4(_e382)), vec4(_e386));
        let _e389 = h;
        part = i32((4f * _e389));
        let _e392 = light;
        let _e393 = part;
        let _e395 = depth[_e393];
        let _e396 = part;
        if (_e396 < 3i) {
            let _e398 = part;
            let _e401 = depth[(_e398 + 1i)];
            local_1 = _e401;
        } else {
            local_1 = 0f;
        }
        let _e402 = local_1;
        let _e403 = h;
        let _e409 = inside;
        light = mix(_e392, exp(-(mix(_e395, _e402, fract((4f * _e403))))), _e409);
    }
    let _e411 = light;
    let _e413 = (*map)[3u];
    return mix(1f, _e411, _e413);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e287 = (*at_1);
    (*at_1) = clamp(_e287, 0f, 8f);
    let _e289 = (*at_1);
    k = min(i32(_e289), 7i);
    let _e292 = k;
    if (_e292 == 0i) {
        local_2 = 0f;
    } else {
        let _e294 = k;
        if (_e294 <= 4i) {
            let _e296 = k;
            let _e299 = (*smokeNear)[(_e296 - 1i)];
            local_3 = _e299;
        } else {
            let _e300 = k;
            let _e303 = (*smokeFar)[(_e300 - 5i)];
            local_3 = _e303;
        }
        let _e304 = local_3;
        local_2 = _e304;
    }
    let _e305 = local_2;
    before = _e305;
    let _e306 = k;
    if (_e306 < 4i) {
        let _e308 = k;
        let _e310 = (*smokeNear)[_e308];
        local_4 = _e310;
    } else {
        let _e311 = k;
        let _e314 = (*smokeFar)[(_e311 - 4i)];
        local_4 = _e314;
    }
    let _e315 = local_4;
    smokeAfter = _e315;
    let _e316 = before;
    let _e317 = smokeAfter;
    let _e318 = (*at_1);
    let _e319 = k;
    return exp(-(mix(_e316, _e317, (_e318 - f32(_e319)))));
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
    var phi_1502_: bool;
    var phi_1541_: bool;
    var phi_1552_: bool;

    phi_1502_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e300 = unnamed.smokeMap[3i][2u];
        phi_1502_ = (_e300 < 0.5f);
    }
    let _e303 = phi_1502_;
    if _e303 {
        return 1f;
    }
    let _e306 = unnamed.smokeMap[2i];
    let _e307 = (*p_1);
    at_2 = dot(_e306, vec4<f32>(_e307.x, _e307.y, _e307.z, 1f));
    let _e315 = unnamed.smokeMap[0i];
    let _e316 = (*p_1);
    let _e324 = unnamed.smokeMap[1i];
    let _e325 = (*p_1);
    uv = vec2<f32>(dot(_e315, vec4<f32>(_e316.x, _e316.y, _e316.z, 1f)), dot(_e324, vec4<f32>(_e325.x, _e325.y, _e325.z, 1f)));
    let _e332 = at_2;
    let _e333 = (_e332 <= 0f);
    phi_1541_ = _e333;
    if !(_e333) {
        let _e335 = uv;
        phi_1541_ = any((_e335 < vec2<f32>(0f, 0f)));
    }
    let _e339 = phi_1541_;
    phi_1552_ = _e339;
    if !(_e339) {
        let _e341 = uv;
        let _e345 = unnamed.smokeMap[3i][1u];
        phi_1552_ = any((_e341 >= vec2((_e345 - 1f))));
    }
    let _e351 = phi_1552_;
    if _e351 {
        return 1f;
    }
    let _e352 = uv;
    a = vec2<i32>(_e352);
    side_1 = vec2<i32>(2i, 1i);
    let _e357 = unnamed.smokeMap[3i][0u];
    let _e360 = a;
    let _e361 = side_1;
    corner = (vec2<i32>(i32(_e357), 0i) + (_e360 * _e361));
    let _e364 = uv;
    let _e365 = a;
    f_1 = (_e364 - vec2<f32>(_e365));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e368 = n;
        if (_e368 < 4i) {
            let _e370 = n;
            let _e372 = n;
            smokeStep = vec2<i32>((_e370 & 1i), (_e372 >> u32(1i)));
            let _e376 = corner;
            let _e377 = smokeStep;
            let _e378 = side_1;
            texel_1 = (_e376 + (_e377 * _e378));
            let _e382 = smokeStep[0u];
            if (_e382 == 1i) {
                let _e385 = f_1[0u];
                local_5 = _e385;
            } else {
                let _e387 = f_1[0u];
                local_5 = (1f - _e387);
            }
            let _e389 = local_5;
            let _e391 = smokeStep[1u];
            if (_e391 == 1i) {
                let _e394 = f_1[1u];
                local_6 = _e394;
            } else {
                let _e396 = f_1[1u];
                local_6 = (1f - _e396);
            }
            let _e398 = local_6;
            share = (_e389 * _e398);
            let _e400 = share;
            let _e401 = texel_1;
            let _e402 = textureLoad(localLightDataTexture, _e401, 0i);
            let _e404 = smokeNear_1;
            smokeNear_1 = (_e404 + (_e402 * _e400));
            let _e406 = share;
            let _e407 = texel_1;
            let _e409 = textureLoad(localLightDataTexture, (_e407 + vec2<i32>(1i, 0i)), 0i);
            let _e411 = smokeFar_1;
            smokeFar_1 = (_e411 + (_e409 * _e406));
            continue;
        } else {
            break;
        }
        continuing {
            let _e413 = n;
            n = (_e413 + 1i);
        }
    }
    let _e415 = smokeNear_1;
    param_1 = _e415;
    let _e416 = smokeFar_1;
    param_2 = _e416;
    let _e417 = at_2;
    param_3 = _e417;
    let _e418 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e418;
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
    var phi_1256_: bool;
    var phi_1263_: bool;
    var phi_1342_: bool;
    var phi_1349_: bool;

    let _e290 = unnamed.cascadeView[3u];
    count = i32(_e290);
    let _e292 = count;
    if (_e292 == 0i) {
        let _e296 = unnamed_1.fogMatrices[1i];
        let _e297 = (*p_2);
        c_1 = (_e296 * vec4<f32>(_e297.x, _e297.y, _e297.z, 1f));
        let _e303 = c_1;
        let _e306 = c_1[3u];
        q = (_e303.xyz / vec3(_e306));
        let _e309 = q;
        uv_1 = ((_e309.xy * 0.5f) + vec2(0.5f));
        let _e315 = uv_1[1u];
        uv_1[1u] = (1f - _e315);
        let _e318 = uv_1;
        let _e320 = any((_e318 < vec2<f32>(0f, 0f)));
        phi_1256_ = _e320;
        if !(_e320) {
            let _e322 = uv_1;
            phi_1256_ = any((_e322 > vec2<f32>(1f, 1f)));
        }
        let _e326 = phi_1256_;
        phi_1263_ = _e326;
        if !(_e326) {
            let _e329 = q[2u];
            phi_1263_ = (_e329 > 1f);
        }
        let _e332 = phi_1263_;
        if _e332 {
            return 1f;
        }
        let _e334 = q[2u];
        let _e336 = uv_1;
        let _e337 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e336, 0f);
        return step((_e334 - 0.0015f), _e337.x);
    }
    let _e340 = (*p_2);
    let _e343 = unnamed_1.fogData[0i];
    let _e347 = unnamed.cascadeView;
    depth_1 = dot((_e340 - _e343.xyz), _e347.xyz);
    i = 0i;
    loop {
        let _e350 = i;
        if (_e350 < 4i) {
            let _e352 = i;
            let _e353 = count;
            if (_e352 >= _e353) {
                break;
            }
            let _e355 = depth_1;
            let _e356 = i;
            let _e359 = unnamed.cascadeSplits[_e356];
            if (_e355 > _e359) {
                continue;
            }
            let _e361 = i;
            let _e364 = unnamed.cascadeMatrices[_e361];
            let _e365 = (*p_2);
            c_2 = (_e364 * vec4<f32>(_e365.x, _e365.y, _e365.z, 1f));
            let _e371 = c_2;
            uv_2 = ((_e371.xy * 0.5f) + vec2(0.5f));
            let _e377 = uv_2[1u];
            uv_2[1u] = (1f - _e377);
            let _e380 = uv_2;
            let _e382 = any((_e380 < vec2<f32>(0f, 0f)));
            phi_1342_ = _e382;
            if !(_e382) {
                let _e384 = uv_2;
                phi_1342_ = any((_e384 > vec2<f32>(1f, 1f)));
            }
            let _e388 = phi_1342_;
            phi_1349_ = _e388;
            if !(_e388) {
                let _e391 = c_2[2u];
                phi_1349_ = (_e391 > 1f);
            }
            let _e394 = phi_1349_;
            if _e394 {
                return 1f;
            }
            let _e396 = c_2[2u];
            let _e397 = i;
            let _e400 = unnamed.cascadeTexels[_e397];
            let _e402 = i;
            let _e405 = unnamed.cascadeDepths[_e402];
            z = (_e396 - ((1.5f * _e400) / _e405));
            let _e408 = z;
            let _e409 = i;
            let _e412 = uv_2[0u];
            let _e414 = count;
            let _e418 = uv_2[1u];
            let _e420 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e409) + _e412) / f32(_e414)), _e418), 0f);
            return step(_e408, _e420.x);
        } else {
            break;
        }
        continuing {
            let _e423 = i;
            i = (_e423 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1908_: bool;

    let _e280 = (*ray);
    a_1 = abs(_e280);
    let _e283 = a_1[0u];
    let _e285 = a_1[1u];
    let _e286 = (_e283 >= _e285);
    phi_1908_ = _e286;
    if _e286 {
        let _e288 = a_1[0u];
        let _e290 = a_1[2u];
        phi_1908_ = (_e288 >= _e290);
    }
    let _e293 = phi_1908_;
    if _e293 {
        let _e295 = (*ray)[0u];
        return select(1i, 0i, (_e295 >= 0f));
    }
    let _e299 = a_1[1u];
    let _e301 = a_1[2u];
    if (_e299 >= _e301) {
        let _e304 = (*ray)[1u];
        return select(3i, 2i, (_e304 >= 0f));
    }
    let _e308 = (*ray)[2u];
    return select(5i, 4i, (_e308 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e279 = (*index);
    let _e281 = (*index);
    let _e285 = textureLoad(localLightDataTexture, vec2<i32>((_e279 & 255i), (_e281 >> u32(8i))), 0i);
    return _e285;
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
    var phi_1825_: bool;
    var phi_1844_: bool;

    let _e306 = unnamed.localLights[1i][3u];
    let _e308 = (*i_1);
    let _e312 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e306) + (3i * (_e308 - i32(_e312))));
    let _e317 = (*ray_1);
    let _e319 = smokeMore;
    param_4 = (_e319 + 1i);
    let _e321 = lightTexel_u0028_i1_u003b((&param_4));
    let _e324 = smokeMore;
    param_5 = (_e324 + 2i);
    let _e326 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e317) - _e321.w) * _e326.w);
    let _e329 = at_3;
    if (_e329 <= 0f) {
        return 1f;
    }
    let _e331 = (*ray_1);
    let _e333 = (*ray_1)[0u];
    let _e336 = (*ray_1)[1u];
    let _e340 = (*ray_1)[2u];
    o = (_e331 / vec3(max(((abs(_e333) + abs(_e336)) + abs(_e340)), 0.000000001f)));
    let _e347 = o[2u];
    if (_e347 >= 0f) {
        let _e349 = o;
        local_7 = _e349.xy;
    } else {
        let _e351 = o;
        let _e357 = o[0u];
        let _e361 = o[1u];
        local_7 = ((vec2(1f) - abs(_e351.yx)) * vec2<f32>(select(-1f, 1f, (_e357 >= 0f)), select(-1f, 1f, (_e361 >= 0f))));
    }
    let _e366 = local_7;
    q_1 = _e366;
    let _e367 = q_1;
    uv_3 = ((((_e367 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e374 = uv_3;
    first = floor(_e374);
    let _e376 = uv_3;
    let _e377 = first;
    f_2 = (_e376 - _e377);
    let _e382 = unnamed.smokeMap[3i][0u];
    let _e384 = (*smokeSlot);
    let _e397 = unnamed.smokeMap[3i][1u];
    let _e399 = (*smokeSlot);
    origin = vec2<i32>((i32(_e382) + (128i * (_e384 - (i32(floor((f32(_e384) / f32(2i)))) * 2i)))), (i32(_e397) + (64i * (_e399 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e404 = n_1;
        if (_e404 < 4i) {
            let _e406 = n_1;
            let _e408 = n_1;
            smokeStep_1 = vec2<i32>((_e406 & 1i), (_e408 >> u32(1i)));
            let _e412 = first;
            let _e414 = smokeStep_1;
            texel_2 = (vec2<i32>(_e412) + _e414);
            let _e417 = smokeStep_1[0u];
            if (_e417 == 1i) {
                let _e420 = f_2[0u];
                local_8 = _e420;
            } else {
                let _e422 = f_2[0u];
                local_8 = (1f - _e422);
            }
            let _e424 = local_8;
            let _e426 = smokeStep_1[1u];
            if (_e426 == 1i) {
                let _e429 = f_2[1u];
                local_9 = _e429;
            } else {
                let _e431 = f_2[1u];
                local_9 = (1f - _e431);
            }
            let _e433 = local_9;
            share_1 = (_e424 * _e433);
            let _e436 = texel_2[0u];
            let _e437 = (_e436 < 0i);
            phi_1825_ = _e437;
            if !(_e437) {
                let _e440 = texel_2[0u];
                phi_1825_ = (_e440 > 63i);
            }
            let _e443 = phi_1825_;
            if _e443 {
                let _e445 = texel_2[0u];
                let _e448 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e445, 0i, 63i), (63i - _e448));
            }
            let _e452 = texel_2[1u];
            let _e453 = (_e452 < 0i);
            phi_1844_ = _e453;
            if !(_e453) {
                let _e456 = texel_2[1u];
                phi_1844_ = (_e456 > 63i);
            }
            let _e459 = phi_1844_;
            if _e459 {
                let _e461 = texel_2[0u];
                let _e464 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e461), clamp(_e464, 0i, 63i));
            }
            let _e467 = origin;
            let _e468 = texel_2;
            texel_2 = (_e467 + (clamp(_e468, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e472 = share_1;
            let _e473 = texel_2;
            let _e474 = textureLoad(localLightDataTexture, _e473, 0i);
            let _e476 = smokeNear_2;
            smokeNear_2 = (_e476 + (_e474 * _e472));
            let _e478 = share_1;
            let _e479 = texel_2;
            let _e481 = textureLoad(localLightDataTexture, (_e479 + vec2<i32>(1i, 0i)), 0i);
            let _e483 = smokeFar_2;
            smokeFar_2 = (_e483 + (_e481 * _e478));
            continue;
        } else {
            break;
        }
        continuing {
            let _e485 = n_1;
            n_1 = (_e485 + 1i);
        }
    }
    let _e487 = smokeNear_2;
    param_6 = _e487;
    let _e488 = smokeFar_2;
    param_7 = _e488;
    let _e489 = at_3;
    param_8 = _e489;
    let _e490 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e490;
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
    var phi_1963_: bool;
    var phi_2016_: bool;
    var phi_2116_: bool;
    var phi_2127_: bool;

    let _e309 = (*kind);
    if (abs((_e309 - 0.5f)) > 1f) {
        let _e316 = unnamed.localLights[1i][3u];
        let _e318 = (*i_2);
        let _e322 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e316) + (3i * (_e318 - i32(_e322))));
        let _e327 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e327;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e328 = local_10;
    more = _e328;
    phi_1963_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e331 = more[3u];
        phi_1963_ = (_e331 <= 0.5f);
    }
    let _e334 = phi_1963_;
    if _e334 {
        local_11 = 1f;
    } else {
        let _e336 = more[3u];
        let _e339 = (*p_3);
        let _e340 = (*position);
        let _e342 = (*i_2);
        param_10 = _e342;
        param_11 = (i32(_e336) - 1i);
        param_12 = (_e339 - _e340);
        let _e343 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e343;
    }
    let _e344 = local_11;
    seen = _e344;
    let _e345 = (*setting);
    if (_e345 <= 0.5f) {
        let _e347 = seen;
        return _e347;
    }
    let _e348 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e348);
    let _e351 = size[0u];
    edge = (_e351 / 6i);
    let _e353 = (*setting);
    slot = (i32(_e353) - 1i);
    let _e357 = size[1u];
    let _e358 = edge;
    rows = (_e357 / _e358);
    let _e360 = (*kind);
    let _e361 = (_e360 > 0.5f);
    phi_2016_ = _e361;
    if _e361 {
        let _e363 = more[2u];
        phi_2016_ = (_e363 <= 0f);
    }
    let _e366 = phi_2016_;
    if _e366 {
        local_12 = 0i;
    } else {
        let _e367 = (*p_3);
        let _e368 = (*position);
        param_13 = (_e367 - _e368);
        let _e370 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e370;
    }
    let _e371 = local_12;
    face = _e371;
    let _e372 = slot;
    let _e373 = rows;
    let _e375 = face;
    let _e377 = slot;
    let _e378 = rows;
    cell = vec2<i32>(((_e372 / _e373) + _e375), (_e377 - (i32(floor((f32(_e377) / f32(_e378)))) * _e378)));
    let _e390 = unnamed.localLights[0i][0u];
    let _e394 = cell[1u];
    let _e397 = cell[0u];
    at_4 = ((4i * i32(_e390)) + (4i * ((6i * _e394) + _e397)));
    let _e401 = at_4;
    param_14 = _e401;
    let _e402 = lightTexel_u0028_i1_u003b((&param_14));
    let _e403 = at_4;
    param_15 = (_e403 + 1i);
    let _e405 = lightTexel_u0028_i1_u003b((&param_15));
    let _e406 = at_4;
    param_16 = (_e406 + 2i);
    let _e408 = lightTexel_u0028_i1_u003b((&param_16));
    let _e409 = at_4;
    param_17 = (_e409 + 3i);
    let _e411 = lightTexel_u0028_i1_u003b((&param_17));
    let _e433 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e402.x, _e402.y, _e402.z, _e402.w), vec4<f32>(_e405.x, _e405.y, _e405.z, _e405.w), vec4<f32>(_e408.x, _e408.y, _e408.z, _e408.w), vec4<f32>(_e411.x, _e411.y, _e411.z, _e411.w)) * vec4<f32>(_e433.x, _e433.y, _e433.z, 1f));
    let _e440 = clip[3u];
    if (_e440 <= 0f) {
        let _e442 = seen;
        return _e442;
    }
    let _e443 = clip;
    let _e446 = clip[3u];
    q_2 = (_e443.xyz / vec3(_e446));
    let _e450 = q_2[2u];
    let _e451 = (_e450 < 0f);
    phi_2116_ = _e451;
    if !(_e451) {
        let _e454 = q_2[2u];
        phi_2116_ = (_e454 > 1f);
    }
    let _e457 = phi_2116_;
    phi_2127_ = _e457;
    if !(_e457) {
        let _e459 = q_2;
        phi_2127_ = any((abs(_e459.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e465 = phi_2127_;
    if _e465 {
        let _e466 = seen;
        return _e466;
    }
    let _e467 = q_2;
    uv_4 = ((_e467.xy * 0.5f) + vec2(0.5f));
    let _e473 = uv_4[1u];
    uv_4[1u] = (1f - _e473);
    let _e476 = uv_4;
    let _e477 = edge;
    let _e481 = edge;
    texel_3 = clamp(vec2<i32>((_e476 * f32(_e477))), vec2<i32>(0i, 0i), vec2((_e481 - 1i)));
    let _e486 = q_2[2u];
    let _e487 = edge;
    let _e488 = cell;
    let _e491 = texel_3;
    let _e493 = textureLoad(localShadowMapTexture, ((vec2(_e487) * _e488) + _e491), 0i);
    lit = step(_e486, _e493.x);
    let _e496 = seen;
    let _e497 = lit;
    let _e498 = (*setting);
    return (_e496 * mix(_e497, 1f, fract(_e498)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e281 = (*g);
    let _e282 = (*g);
    let _e285 = (*g);
    let _e287 = (*c_3);
    d = ((1f + (_e281 * _e282)) - ((2f * _e285) * _e287));
    let _e290 = (*g);
    let _e291 = (*g);
    let _e294 = d;
    let _e296 = d;
    return ((1f - (_e290 * _e291)) / ((12.566371f * _e294) * sqrt(_e296)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e284 = (*mean);
    even = length(_e284);
    let _e286 = (*g_1);
    let _e287 = even;
    let _e289 = (*ray_2);
    let _e290 = (*mean);
    let _e293 = even;
    param_18 = (_e286 * _e287);
    param_19 = (-(dot(_e289, _e290)) / max(_e293, 0.000001f));
    let _e296 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e296;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e283 = (*a_2);
    let _e284 = (*b);
    across = cross(_e283, _e284);
    let _e286 = across;
    sine = length(_e286);
    let _e288 = sine;
    if (_e288 > 0.0000001f) {
        let _e290 = across;
        let _e291 = sine;
        let _e292 = (*a_2);
        let _e293 = (*b);
        let _e297 = sine;
        local_13 = (_e290 * ((0.5f * atan2(_e291, dot(_e292, _e293))) / _e297));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e300 = local_13;
    return _e300;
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

    let _e308 = (*axis);
    let _e309 = (*offset);
    ahead = dot(_e308, _e309);
    let _e311 = (*offset);
    let _e312 = (*offset);
    d2_ = dot(_e311, _e312);
    let _e314 = ahead;
    if (_e314 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e316 = (*side_2);
    wide = length(_e316);
    let _e318 = (*rise);
    tall = length(_e318);
    let _e320 = d2_;
    let _e321 = wide;
    let _e322 = wide;
    let _e324 = tall;
    let _e325 = tall;
    if (_e320 > (400f * max((_e321 * _e322), (_e324 * _e325)))) {
        let _e330 = (*offset);
        let _e331 = ahead;
        let _e332 = d2_;
        let _e338 = d2_;
        return (vec4<f32>(_e330.x, _e330.y, _e330.z, (_e331 / _e332)) * inverseSqrt(_e338));
    }
    let _e341 = (*offset);
    let _e342 = (*side_2);
    let _e344 = wide;
    x = (dot(_e341, _e342) / _e344);
    let _e346 = (*offset);
    let _e347 = (*rise);
    let _e349 = tall;
    y = (dot(_e346, _e347) / _e349);
    let _e351 = x;
    let _e352 = wide;
    let _e354 = x;
    let _e355 = wide;
    u = vec2<f32>((_e351 - _e352), (_e354 + _e355));
    let _e358 = y;
    let _e359 = tall;
    let _e361 = y;
    let _e362 = tall;
    v = vec2<f32>((_e358 - _e359), (_e361 + _e362));
    let _e365 = u;
    across_1 = _e365.xyxy;
    let _e367 = v;
    up = _e367.xxyy;
    let _e369 = across_1;
    let _e370 = up;
    let _e372 = ahead;
    let _e373 = across_1;
    let _e374 = across_1;
    let _e376 = up;
    let _e377 = up;
    let _e380 = ahead;
    let _e381 = ahead;
    corner_1 = atan(((_e369 * _e370) / (sqrt((((_e373 * _e374) + (_e376 * _e377)) + vec4((_e380 * _e381)))) * _e372)));
    let _e390 = corner_1[0u];
    let _e392 = corner_1[1u];
    let _e395 = corner_1[2u];
    let _e398 = corner_1[3u];
    angle = max((((_e390 - _e392) - _e395) + _e398), 0.000000001f);
    let _e401 = (*offset);
    let _e402 = (*side_2);
    let _e404 = (*rise);
    a_3 = normalize(((_e401 - _e402) - _e404));
    let _e407 = (*offset);
    let _e408 = (*side_2);
    let _e410 = (*rise);
    b_1 = normalize(((_e407 + _e408) - _e410));
    let _e413 = (*offset);
    let _e414 = (*side_2);
    let _e416 = (*rise);
    c_4 = normalize(((_e413 + _e414) + _e416));
    let _e419 = (*offset);
    let _e420 = (*side_2);
    let _e422 = (*rise);
    d_1 = normalize(((_e419 - _e420) + _e422));
    let _e425 = a_3;
    param_20 = _e425;
    let _e426 = b_1;
    param_21 = _e426;
    let _e427 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e428 = b_1;
    param_22 = _e428;
    let _e429 = c_4;
    param_23 = _e429;
    let _e430 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e432 = c_4;
    param_24 = _e432;
    let _e433 = d_1;
    param_25 = _e433;
    let _e434 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e436 = d_1;
    param_26 = _e436;
    let _e437 = a_3;
    param_27 = _e437;
    let _e438 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e427 + _e430) + _e434) + _e438);
    let _e440 = flow;
    let _e441 = (*axis);
    let _e445 = flow;
    flow = (_e445 * select(1f, -1f, (dot(_e440, _e441) < 0f)));
    let _e447 = flow;
    let _e448 = angle;
    let _e449 = flow;
    let _e453 = (_e447 / vec3(max(_e448, length(_e449))));
    let _e454 = angle;
    let _e455 = (*size_1);
    return vec4<f32>(_e453.x, _e453.y, _e453.z, min((_e454 / _e455), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e284 = (*kind_1);
    if (abs((_e284 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e291 = unnamed.localLights[1i][3u];
    let _e293 = (*i_3);
    let _e297 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e291) + (3i * (_e293 - i32(_e297))));
    let _e302 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e302.y;
    let _e304 = power;
    if (_e304 == 0f) {
        local_14 = 1f;
    } else {
        let _e306 = (*d2_1);
        let _e308 = power;
        local_14 = pow(max(_e306, 0.0001f), _e308);
    }
    let _e310 = local_14;
    return _e310;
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
    var phi_2804_: bool;

    let _e347 = unnamed.localLights[0i][0u];
    if (_e347 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e351 = unnamed.localLights[1i];
    grid = _e351;
    let _e354 = unnamed.localLights[2i];
    slices = _e354;
    let _e355 = (*range);
    let _e357 = slices[0u];
    if (_e355 <= _e357) {
        local_15 = 0i;
    } else {
        let _e359 = (*range);
        let _e361 = slices[0u];
        let _e365 = slices[1u];
        local_15 = i32(floor((log((_e359 / _e361)) * _e365)));
    }
    let _e369 = local_15;
    slice = _e369;
    let _e370 = slice;
    let _e372 = grid[2u];
    if (_e370 >= i32(_e372)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e375 = slice;
    let _e377 = grid[1u];
    let _e381 = (*tile)[1u];
    let _e384 = grid[0u];
    let _e388 = (*tile)[0u];
    cluster = ((((_e375 * i32(_e377)) + _e381) * i32(_e384)) + _e388);
    let _e391 = grid[3u];
    let _e393 = cluster;
    param_29 = (i32(_e391) + (_e393 / 2i));
    let _e396 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e396;
    let _e397 = cluster;
    if ((_e397 & 1i) == 0i) {
        let _e400 = ranges;
        local_16 = _e400.xy;
    } else {
        let _e402 = ranges;
        local_16 = _e402.zw;
    }
    let _e404 = local_16;
    entry = _e404;
    let _e406 = entry[0u];
    first_1 = i32(_e406);
    let _e409 = entry[1u];
    count_1 = i32(_e409);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e411 = k_1;
        let _e412 = count_1;
        if (_e411 < _e412) {
            let _e414 = first_1;
            let _e415 = k_1;
            item = (_e414 + _e415);
            let _e418 = slices[2u];
            let _e420 = item;
            param_30 = (i32(_e418) + (_e420 / 4i));
            let _e423 = lightTexel_u0028_i1_u003b((&param_30));
            let _e424 = item;
            let _e425 = (_e424 & 3i);
            i_4 = i32(select(select(select(_e423[0i], _e423[1i], (1i == _e425)), _e423[2i], (2i == _e425)), _e423[3i], (3i == _e425)));
            let _e441 = i_4;
            param_31 = (4i * _e441);
            let _e443 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e443;
            let _e444 = i_4;
            param_32 = ((4i * _e444) + 1i);
            let _e447 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e447;
            let _e448 = source;
            let _e450 = (*p_4);
            delta = (_e448.xyz - _e450);
            let _e452 = delta;
            let _e453 = delta;
            d2_2 = dot(_e452, _e453);
            let _e456 = source[3u];
            let _e458 = source[3u];
            r2_ = (_e456 * _e458);
            let _e460 = d2_2;
            let _e462 = d2_2;
            let _e463 = r2_;
            if ((_e460 <= 0.00000000000000000001f) || (_e462 >= _e463)) {
                continue;
            }
            let _e466 = delta;
            let _e467 = d2_2;
            toward = (_e466 * inverseSqrt(_e467));
            scattered = 0f;
            let _e470 = d2_2;
            let _e471 = r2_;
            ratio = (_e470 / _e471);
            let _e473 = ratio;
            let _e474 = ratio;
            cutoff = max(0f, (1f - (_e473 * _e474)));
            let _e478 = cutoff;
            let _e479 = cutoff;
            let _e481 = d2_2;
            let _e484 = i_4;
            param_33 = _e484;
            let _e486 = intensity[3u];
            param_34 = _e486;
            let _e487 = d2_2;
            param_35 = _e487;
            let _e488 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e478 * _e479) / max(_e481, 0.01f)) * _e488);
            let _e490 = i_4;
            param_36 = ((4i * _e490) + 3i);
            let _e493 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e493;
            let _e495 = grid[3u];
            let _e497 = i_4;
            let _e501 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e495) + (3i * (_e497 - i32(_e501))));
            let _e507 = intensity[3u];
            if (_e507 > 1.5f) {
                let _e509 = more_1;
                param_37 = _e509;
                let _e510 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e510.z;
            } else {
                local_17 = 0f;
            }
            let _e512 = local_17;
            size_2 = _e512;
            let _e513 = size_2;
            if (_e513 > 0f) {
                let _e515 = i_4;
                param_38 = ((4i * _e515) + 2i);
                let _e518 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e518.xyz;
                let _e520 = delta;
                let _e522 = more_1;
                param_39 = (_e522 + 1i);
                let _e524 = lightTexel_u0028_i1_u003b((&param_39));
                let _e525 = more_1;
                param_40 = (_e525 + 2i);
                let _e527 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e520);
                let _e528 = axis_1;
                param_42 = _e528;
                param_43 = _e524.xyz;
                param_44 = _e527.xyz;
                let _e531 = size_2;
                param_45 = _e531;
                let _e532 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e532;
                let _e534 = glow[3u];
                if (_e534 <= 0f) {
                    continue;
                }
                let _e536 = d2_2;
                let _e539 = glow[3u];
                let _e541 = attenuation;
                attenuation = (_e541 * (max(_e536, 0.01f) * _e539));
                let _e543 = (*g_2);
                param_46 = _e543;
                let _e544 = (*ray_3);
                param_47 = _e544;
                let _e545 = glow;
                param_48 = _e545.xyz;
                let _e547 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e547;
            } else {
                let _e549 = intensity[3u];
                if (_e549 > 0.5f) {
                    let _e551 = i_4;
                    param_49 = ((4i * _e551) + 2i);
                    let _e554 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e554;
                    let _e555 = cone;
                    let _e557 = toward;
                    angle_1 = dot(_e555.xyz, -(_e557));
                    let _e560 = angle_1;
                    let _e562 = cone[3u];
                    if (_e560 <= _e562) {
                        continue;
                    }
                    let _e565 = settings[0u];
                    let _e567 = cone[3u];
                    if (_e565 > _e567) {
                        let _e570 = cone[3u];
                        let _e572 = settings[0u];
                        let _e573 = angle_1;
                        let _e575 = attenuation;
                        attenuation = (_e575 * smoothstep(_e570, _e572, _e573));
                    }
                }
            }
            let _e578 = settings[2u];
            let _e579 = size_2;
            if (_e579 > 0f) {
                let _e581 = scattered;
                local_18 = _e581;
            } else {
                let _e582 = (*ray_3);
                let _e583 = toward;
                let _e585 = (*g_2);
                param_50 = _e585;
                param_51 = dot(_e582, _e583);
                let _e586 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e586;
            }
            let _e587 = local_18;
            let _e589 = attenuation;
            attenuation = (_e589 * (_e578 * _e587));
            let _e591 = attenuation;
            let _e592 = (_e591 > 0f);
            phi_2804_ = _e592;
            if _e592 {
                let _e594 = settings[1u];
                phi_2804_ = (_e594 > 0.5f);
            }
            let _e597 = phi_2804_;
            if _e597 {
                let _e598 = i_4;
                param_52 = _e598;
                let _e600 = settings[1u];
                param_53 = _e600;
                let _e602 = intensity[3u];
                param_54 = _e602;
                let _e603 = source;
                param_55 = _e603.xyz;
                let _e605 = (*p_4);
                param_56 = _e605;
                let _e606 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e607 = attenuation;
                attenuation = (_e607 * _e606);
            }
            let _e609 = intensity;
            let _e611 = attenuation;
            let _e613 = sum;
            sum = (_e613 + (_e609.xyz * _e611));
            continue;
        } else {
            break;
        }
        continuing {
            let _e615 = k_1;
            k_1 = (_e615 + 1i);
        }
    }
    let _e617 = sum;
    return _e617;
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

    let _e301 = unnamed_1.fogData[5i];
    let _e307 = unnamed.weatherData[1i][2u];
    let _e310 = unnamed.weatherData[3i];
    sky = ((_e301.xyz * 3.1415927f) + (_e310.xyz * _e307));
    let _e317 = unnamed_1.fogData[4i][1u];
    if (_e317 > 0f) {
        let _e322 = unnamed_1.fogData[4i][1u];
        let _e324 = (*p_5);
        param_57 = _e324;
        let _e325 = (*t);
        param_58 = _e325;
        let _e326 = (*tile_1);
        param_59 = _e326;
        let _e327 = (*ray_4);
        param_60 = _e327;
        param_61 = 0f;
        let _e328 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e330 = sky;
        sky = (_e330 + (_e328 * (_e322 * 4f)));
    }
    let _e333 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e333, 0f));
    let _e336 = lit_1;
    if (_e336 > 0f) {
        let _e338 = (*p_5);
        param_62 = _e338;
        let _e339 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e340 = (*p_5);
        param_63 = _e340;
        let _e341 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e343 = lit_1;
        lit_1 = (_e343 * (_e339 * _e341));
    }
    let _e345 = (*clouds);
    let _e346 = lit_1;
    if (_e345 && (_e346 > 0f)) {
        let _e349 = (*p_5);
        param_64 = _e349;
        let _e350 = (*l_1);
        param_65 = _e350;
        let _e352 = unnamed.cloudLayer;
        param_66 = _e352;
        let _e354 = unnamed.cloudMap;
        param_67 = _e354;
        let _e355 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e356 = lit_1;
        lit_1 = (_e356 * _e355);
    }
    let _e360 = unnamed.weatherData[20i];
    let _e362 = sky;
    let _e363 = (*sun);
    let _e364 = lit_1;
    let _e368 = unnamed_1.fogData[48i];
    return (_e360.xyz * (_e362 + (_e368.xyz * (_e363 * _e364))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e284 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e284);
    let _e286 = side_3;
    let _e288 = (*at_5);
    (*at_5) = (_e288 & vec2((_e286 - 1i)));
    let _e291 = (*layer_1);
    let _e292 = side_3;
    let _e298 = (*at_5)[0u];
    let _e303 = (*at_5)[1u];
    let _e305 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e291 * (_e292 >> u32(2i)))) + (_e298 >> u32(2i))), _e303), 0i);
    let _e307 = (*at_5)[0u];
    let _e308 = (_e307 & 3i);
    return select(select(select(_e305[0i], _e305[1i], (1i == _e308)), _e305[2i], (2i == _e308)), _e305[3i], (3i == _e308));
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
    var phi_838_: bool;

    let _e299 = (*layer_2);
    if (_e299 == 0i) {
        let _e304 = unnamed.rainMap[2i][2u];
        local_19 = _e304;
    } else {
        let _e308 = unnamed.rainMap[2i][3u];
        local_19 = _e308;
    }
    let _e309 = local_19;
    if (_e309 < 0.5f) {
        return 0f;
    }
    let _e311 = (*layer_2);
    let _e314 = unnamed.rainMap[_e311];
    window = _e314;
    let _e315 = (*p_6);
    let _e317 = window;
    let _e320 = (*p_6)[1u];
    let _e326 = unnamed.rainMap[2i][0u];
    let _e329 = (*n_2);
    at_6 = ((((_e315.xz + (_e317.zw * _e320)) / vec2(_e326)) + (_e329.xz * 1.5f)) - vec2(0.5f));
    let _e336 = (*p_6)[1u];
    let _e340 = unnamed.rainMap[2i][0u];
    let _e343 = (*n_2)[1u];
    height = (_e336 + ((1.5f * _e340) * _e343));
    let _e346 = at_6;
    first_2 = floor(_e346);
    let _e348 = first_2;
    let _e349 = window;
    inside_1 = (_e348 - _e349.xy);
    let _e352 = inside_1;
    let _e354 = any((_e352 < vec2<f32>(0f, 0f)));
    phi_838_ = _e354;
    if !(_e354) {
        let _e356 = inside_1;
        let _e360 = unnamed.rainMap[2i][1u];
        phi_838_ = any((_e356 >= vec2((_e360 - 1f))));
    }
    let _e366 = phi_838_;
    if _e366 {
        return 0f;
    }
    let _e367 = first_2;
    texel_4 = vec2<i32>(_e367);
    let _e369 = at_6;
    let _e370 = first_2;
    f_3 = (_e369 - _e370);
    let _e372 = texel_4;
    param_68 = _e372;
    let _e373 = (*layer_2);
    param_69 = _e373;
    let _e374 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e375 = texel_4;
    param_70 = (_e375 + vec2<i32>(1i, 0i));
    let _e377 = (*layer_2);
    param_71 = _e377;
    let _e378 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e379 = texel_4;
    param_72 = (_e379 + vec2<i32>(0i, 1i));
    let _e381 = (*layer_2);
    param_73 = _e381;
    let _e382 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e383 = texel_4;
    param_74 = (_e383 + vec2<i32>(1i, 1i));
    let _e385 = (*layer_2);
    param_75 = _e385;
    let _e386 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e374, _e378, _e382, _e386);
    let _e388 = above;
    let _e389 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e388 > vec4(_e389)));
    let _e394 = covered[0u];
    let _e396 = covered[1u];
    let _e398 = f_3[0u];
    let _e401 = covered[2u];
    let _e403 = covered[3u];
    let _e405 = f_3[0u];
    let _e408 = f_3[1u];
    return mix(mix(_e394, _e396, _e398), mix(_e401, _e403, _e405), _e408);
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

    let _e292 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e292);
    let _e296 = unnamed.weatherData[2i];
    let _e301 = unnamed.weatherData[3i][3u];
    slant = (_e296.xy / vec2(max(_e301, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e305 = i_5;
        if (_e305 < 8i) {
            let _e307 = i_5;
            let _e308 = count_2;
            if (_e307 >= _e308) {
                break;
            }
            let _e310 = i_5;
            let _e315 = unnamed.weatherData[(4i + (2i * _e310))];
            lo = _e315.xyz;
            let _e317 = i_5;
            let _e322 = unnamed.weatherData[(5i + (2i * _e317))];
            hi = _e322.xyz;
            let _e325 = lo[1u];
            let _e327 = (*p_7)[1u];
            h_1 = (_e325 - _e327);
            let _e329 = h_1;
            if (_e329 < 0f) {
                continue;
            }
            let _e331 = (*p_7);
            let _e333 = slant;
            let _e334 = h_1;
            q_3 = (_e331.xz - (_e333 * _e334));
            let _e338 = q_3[0u];
            let _e340 = lo[0u];
            let _e343 = hi[0u];
            let _e345 = q_3[0u];
            let _e349 = q_3[1u];
            let _e351 = lo[2u];
            let _e354 = hi[2u];
            let _e356 = q_3[1u];
            inside_2 = min(min((_e338 - _e340), (_e343 - _e345)), min((_e349 - _e351), (_e354 - _e356)));
            let _e360 = h_1;
            edge_1 = (0.08f + (0.03f * _e360));
            let _e363 = cover;
            let _e364 = edge_1;
            let _e366 = edge_1;
            let _e367 = inside_2;
            cover = max(_e363, smoothstep(-(_e364), _e366, _e367));
            continue;
        } else {
            break;
        }
        continuing {
            let _e370 = i_5;
            i_5 = (_e370 + 1i);
        }
    }
    let _e372 = cover;
    return _e372;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e284 = (*p_8);
    param_76 = _e284;
    let _e285 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e286 = (*p_8);
    param_77 = _e286;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e287 = (*layer_3);
    param_79 = _e287;
    let _e288 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e285, _e288);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e280 = (*p_9);
    a_4 = fract((_e280.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e284 = a_4;
    let _e285 = a_4;
    let _e290 = a_4;
    a_4 = (_e290 + vec3(dot(_e284, (_e285.yzx + vec3(33.33f)))));
    let _e294 = a_4[0u];
    let _e296 = a_4[1u];
    let _e299 = a_4[2u];
    return fract(((_e294 + _e296) * _e299));
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var heavy: f32;
    var deep: f32;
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
    var off: f32;
    var streak: f32;
    var around: f32;
    var width: f32;
    var x_1: f32;
    var column: f32;
    var y_1: f32;
    var param_80: vec2<f32>;
    var cell_1: vec2<f32>;
    var curtain: f32;
    var param_81: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across_2: f32;
    var param_82: vec2<f32>;
    var long: f32;
    var param_83: vec2<f32>;
    var along: f32;
    var param_84: vec2<f32>;
    var a_5: f32;
    var param_85: vec2<f32>;
    var param_86: vec3<f32>;
    var param_87: i32;
    var param_88: vec3<f32>;
    var param_89: f32;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: f32;
    var param_93: vec2<i32>;
    var param_94: bool;
    var param_95: f32;
    var fall: f32;
    var x_2: f32;
    var y_2: f32;
    var cell_2: vec2<f32>;
    var param_96: vec2<f32>;
    var center: vec2<f32>;
    var param_97: vec2<f32>;
    var param_98: vec2<f32>;
    var param_99: vec2<f32>;
    var other: f32;
    var param_100: vec2<f32>;
    var near: f32;
    var size_3: f32;
    var r: f32;
    var a_6: f32;
    var param_101: vec3<f32>;
    var param_102: i32;
    var param_103: vec3<f32>;
    var param_104: f32;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: f32;
    var param_108: vec2<i32>;
    var param_109: bool;
    var param_110: f32;
    var phi_4039_: bool;
    var phi_4073_: bool;
    var phi_4256_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e368 = unnamed.weatherData[21i][0u];
    rain = _e368;
    let _e372 = unnamed.weatherData[21i][1u];
    snow = _e372;
    let _e376 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e376) * 1.001f), 1f);
    let _e383 = unnamed.weatherData[21i][2u];
    deep = (floor(_e383) / 16f);
    let _e389 = unnamed.weatherData[21i][3u];
    varied = _e389;
    let _e390 = (*ray_5);
    let _e392 = (*ray_5);
    flat2_ = dot(_e390.xz, _e392.xz);
    let _e395 = rain;
    let _e396 = snow;
    let _e399 = flat2_;
    if (((_e395 + _e396) <= 0f) || (_e399 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e402 = flat2_;
    flatLength = sqrt(_e402);
    let _e405 = (*ray_5)[2u];
    let _e407 = (*ray_5)[0u];
    angle_2 = atan2(_e405, _e407);
    let _e410 = (*ray_5)[2u];
    let _e413 = (*ray_5)[0u];
    let _e415 = flatLength;
    tangent = (vec2<f32>(-(_e410), _e413) / vec2(_e415));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e418 = layer_4;
        if (_e418 < 6i) {
            let _e420 = layer_4;
            radius = (1.5f * exp2(f32(_e420)));
            let _e424 = radius;
            let _e425 = flatLength;
            t_1 = (_e424 / _e425);
            let _e427 = t_1;
            let _e428 = (*dist);
            if (_e427 >= _e428) {
                break;
            }
            let _e430 = (*eye);
            let _e431 = (*ray_5);
            let _e432 = t_1;
            p_10 = (_e430 + (_e431 * _e432));
            let _e435 = angle_2;
            let _e436 = radius;
            u_1 = (_e435 * _e436);
            let _e438 = layer_4;
            seed = (f32(_e438) * 13.7f);
            let _e442 = p_10[1u];
            let _e444 = (*eye)[1u];
            let _e448 = unnamed.weatherData[2i];
            let _e450 = tangent;
            lean = ((_e442 - _e444) * dot(_e448.xy, _e450));
            let _e454 = p_10[1u];
            let _e456 = (*eye)[1u];
            let _e460 = unnamed.weatherData[2i];
            let _e462 = (*ray_5);
            let _e466 = flatLength;
            let _e467 = radius;
            turn = (((_e454 - _e456) * dot(_e460.xy, _e462.xz)) / (_e466 * _e467));
            let _e470 = covered_1;
            let _e472 = (*clearing);
            let _e474 = t_1;
            let _e475 = (*limit);
            seen_1 = ((1f - _e470) * pow(max(_e472, 0.000001f), min((_e474 / _e475), 1f)));
            let _e480 = rain;
            if (_e480 > 0f) {
                let _e482 = layer_4;
                off = (f32(_e482) / 5f);
                let _e485 = heavy;
                let _e488 = off;
                let _e490 = deep;
                streak = mix((0.5f + (0.55f * _e485)), mix(0.24f, 0.85f, _e488), _e490);
                let _e492 = radius;
                let _e494 = deep;
                let _e496 = radius;
                let _e499 = heavy;
                around = floor(((6.2831855f * _e492) / ((0.09f + (mix(0.02f, 0.014f, _e494) * _e496)) / (1f + (0.8f * _e499)))));
                let _e505 = radius;
                let _e507 = around;
                width = ((6.2831855f * _e505) / _e507);
                let _e509 = u_1;
                let _e510 = lean;
                let _e513 = width;
                x_1 = ((_e509 + (_e510 / 9f)) / _e513);
                let _e515 = x_1;
                let _e516 = floor(_e515);
                let _e517 = around;
                column = (_e516 - (floor((_e516 / _e517)) * _e517));
                let _e523 = p_10[1u];
                let _e524 = (*time_1);
                let _e528 = column;
                let _e529 = seed;
                param_80 = vec2<f32>(_e528, (_e529 + 5.3f));
                let _e532 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e523 + (9f * _e524)) / 1.2f) + _e532);
                let _e534 = column;
                let _e535 = y_1;
                let _e538 = seed;
                cell_1 = (vec2<f32>(_e534, floor(_e535)) + vec2(_e538));
                let _e541 = angle_2;
                let _e543 = (*time_1);
                let _e546 = seed;
                let _e551 = angle_2;
                let _e553 = (*time_1);
                let _e556 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e541) + (0.5f * _e543)) + _e546)))) + (0.22f * sin((((5f * _e551) - (0.8f * _e553)) + (2f * _e556)))));
                let _e562 = cell_1;
                param_81 = _e562;
                let _e563 = hash21_u0028_vf2_u003b((&param_81));
                let _e564 = rain;
                let _e565 = curtain;
                let _e568 = off;
                let _e571 = deep;
                if (_e563 < (_e564 * mix(1f, mix(0.55f, (0.5f + (0.8f * _e565)), smoothstep(0f, 0.6f, _e568)), _e571))) {
                    let _e575 = radius;
                    let _e578 = heavy;
                    let _e582 = radius;
                    let _e585 = deep;
                    real = mix(((0.0015f + (0.0005f * _e575)) * (1f + (0.5f * _e578))), (0.0017f + (0.0006f * _e582)), _e585);
                    let _e587 = real;
                    let _e588 = (*pixelAngle);
                    let _e589 = t_1;
                    let _e592 = width;
                    drawn = min(max(_e587, (_e588 * _e589)), (0.2f * _e592));
                    let _e595 = x_1;
                    let _e598 = cell_1;
                    param_82 = (_e598 + vec2(3.1f));
                    let _e601 = hash21_u0028_vf2_u003b((&param_82));
                    let _e605 = width;
                    let _e607 = drawn;
                    across_2 = ((abs(((fract(_e595) - 0.2f) - (0.6f * _e601))) * _e605) / _e607);
                    let _e609 = streak;
                    let _e610 = cell_1;
                    param_83 = (_e610 + vec2(5.9f));
                    let _e613 = hash21_u0028_vf2_u003b((&param_83));
                    let _e616 = deep;
                    long = (_e609 * mix(1f, (0.6f + (0.8f * _e613)), _e616));
                    let _e619 = y_1;
                    let _e621 = cell_1;
                    param_84 = (_e621 + vec2(7.7f));
                    let _e624 = hash21_u0028_vf2_u003b((&param_84));
                    let _e625 = long;
                    let _e631 = long;
                    along = (((fract(_e619) - (_e624 * (1f - (_e625 / 1.2f)))) * 1.2f) / _e631);
                    let _e633 = across_2;
                    let _e636 = along;
                    let _e638 = along;
                    let _e643 = real;
                    let _e644 = drawn;
                    a_5 = ((max((1f - _e633), 0f) * clamp(((5f * _e636) * (1f - _e638)), 0f, 1f)) * min((_e643 / _e644), 1f));
                    let _e648 = off;
                    let _e651 = deep;
                    let _e654 = cell_1;
                    param_85 = (_e654 + vec2(11.9f));
                    let _e657 = hash21_u0028_vf2_u003b((&param_85));
                    let _e660 = radius;
                    let _e662 = (*dist);
                    let _e663 = t_1;
                    let _e667 = turn;
                    let _e673 = a_5;
                    a_5 = (_e673 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e648)), _e651)) * (0.5f + _e657)) * smoothstep(0f, (0.1f * _e660), (_e662 - _e663))) * smoothstep(0.1f, 0.4f, abs((1f - (_e667 / 9f))))));
                    let _e675 = a_5;
                    let _e676 = (_e675 > 0f);
                    phi_4039_ = _e676;
                    if _e676 {
                        let _e677 = p_10;
                        param_86 = _e677;
                        param_87 = 0i;
                        let _e678 = airCover_u0028_vf3_u003b_i1_u003b((&param_86), (&param_87));
                        phi_4039_ = (_e678 <= 0.5f);
                    }
                    let _e681 = phi_4039_;
                    if _e681 {
                        let _e682 = a_5;
                        let _e683 = seen_1;
                        let _e685 = p_10;
                        param_88 = _e685;
                        let _e686 = t_1;
                        param_89 = _e686;
                        let _e687 = (*ray_5);
                        param_90 = _e687;
                        let _e688 = (*l_2);
                        param_91 = _e688;
                        let _e689 = (*time_1);
                        param_92 = _e689;
                        let _e690 = (*tile_2);
                        param_93 = _e690;
                        let _e691 = (*clouds_1);
                        param_94 = _e691;
                        param_95 = 0.6f;
                        let _e692 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94), (&param_95));
                        let _e694 = (*glow_1);
                        (*glow_1) = (_e694 + (_e692 * (_e682 * _e683)));
                    }
                }
            }
            let _e696 = snow;
            let _e697 = (_e696 > 0f);
            phi_4073_ = _e697;
            if _e697 {
                let _e698 = layer_4;
                let _e699 = varied;
                phi_4073_ = (_e698 < select(4i, 6i, (_e699 > 0f)));
            }
            let _e704 = phi_4073_;
            if _e704 {
                fall = 1.4f;
                let _e705 = u_1;
                let _e706 = lean;
                let _e707 = fall;
                x_2 = (_e705 + (_e706 / _e707));
                let _e711 = p_10[1u];
                let _e712 = fall;
                let _e713 = (*time_1);
                y_2 = (_e711 + (_e712 * _e713));
                let _e716 = varied;
                let _e717 = y_2;
                let _e719 = (*time_1);
                let _e722 = seed;
                let _e726 = u_1;
                let _e728 = (*time_1);
                let _e731 = seed;
                let _e738 = x_2;
                x_2 = (_e738 + (_e716 * ((0.32f * sin((((0.9f * _e717) - (0.5f * _e719)) + _e722))) + (0.18f * sin((((1.7f * _e726) + (0.8f * _e728)) + (2f * _e731)))))));
                let _e740 = x_2;
                let _e741 = y_2;
                let _e746 = seed;
                cell_2 = ((floor((vec2<f32>(_e740, _e741) / vec2(0.35f))) + vec2(_e746)) + vec2(41f));
                let _e751 = cell_2;
                param_96 = _e751;
                let _e752 = hash21_u0028_vf2_u003b((&param_96));
                let _e753 = snow;
                if (_e752 < _e753) {
                    let _e755 = x_2;
                    let _e756 = y_2;
                    let _e763 = cell_2;
                    param_97 = (_e763 + vec2(1.3f));
                    let _e766 = hash21_u0028_vf2_u003b((&param_97));
                    let _e767 = cell_2;
                    param_98 = (_e767 + vec2(9.1f));
                    let _e770 = hash21_u0028_vf2_u003b((&param_98));
                    center = (((floor((vec2<f32>(_e755, _e756) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e766, _e770) * 0.6f)) * 0.35f);
                    let _e775 = (*time_1);
                    let _e777 = cell_2;
                    param_99 = (_e777 + vec2(4.4f));
                    let _e780 = hash21_u0028_vf2_u003b((&param_99));
                    let _e786 = center[0u];
                    center[0u] = (_e786 + (0.06f * sin(((_e775 * 1.7f) + (6.28f * _e780)))));
                    let _e789 = cell_2;
                    param_100 = (_e789 + vec2(6.2f));
                    let _e792 = hash21_u0028_vf2_u003b((&param_100));
                    other = _e792;
                    let _e793 = layer_4;
                    near = select(0f, 1f, (_e793 < 2i));
                    let _e796 = radius;
                    let _e799 = other;
                    let _e801 = other;
                    let _e804 = near;
                    let _e807 = varied;
                    let _e810 = varied;
                    let _e812 = (*pixelAngle);
                    let _e814 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e796)) * mix(1f, ((0.3f + ((1.1f * _e799) * _e801)) + (0.35f * _e804)), _e807)), (((0.7f * _e810) * _e812) * _e814));
                    let _e817 = x_2;
                    let _e818 = y_2;
                    let _e820 = center;
                    let _e823 = size_3;
                    r = (length((vec2<f32>(_e817, _e818) - _e820)) / _e823);
                    let _e825 = near;
                    let _e828 = varied;
                    let _e830 = r;
                    let _e833 = near;
                    let _e836 = varied;
                    let _e839 = turn;
                    let _e840 = fall;
                    a_6 = (((1f - smoothstep(mix(0.5f, (0.35f - (0.35f * _e825)), _e828), 1f, _e830)) * mix(0.85f, (0.8f - (0.4f * _e833)), _e836)) * smoothstep(0.1f, 0.4f, abs((1f - (_e839 / _e840)))));
                    let _e846 = a_6;
                    let _e847 = (_e846 > 0f);
                    phi_4256_ = _e847;
                    if _e847 {
                        let _e848 = p_10;
                        param_101 = _e848;
                        param_102 = 1i;
                        let _e849 = airCover_u0028_vf3_u003b_i1_u003b((&param_101), (&param_102));
                        phi_4256_ = (_e849 <= 0.5f);
                    }
                    let _e852 = phi_4256_;
                    if _e852 {
                        let _e853 = a_6;
                        let _e854 = covered_1;
                        let _e858 = p_10;
                        param_103 = _e858;
                        let _e859 = t_1;
                        param_104 = _e859;
                        let _e860 = (*ray_5);
                        param_105 = _e860;
                        let _e861 = (*l_2);
                        param_106 = _e861;
                        let _e862 = (*time_1);
                        param_107 = _e862;
                        let _e863 = (*tile_2);
                        param_108 = _e863;
                        let _e864 = (*clouds_1);
                        param_109 = _e864;
                        param_110 = 1f;
                        let _e865 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109), (&param_110));
                        let _e867 = sum_1;
                        sum_1 = (_e867 + (_e865 * ((_e853 * (1f - _e854)) * 0.9f)));
                        let _e869 = a_6;
                        let _e870 = covered_1;
                        let _e873 = covered_1;
                        covered_1 = (_e873 + (_e869 * (1f - _e870)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e875 = layer_4;
            layer_4 = (_e875 + 1i);
        }
    }
    let _e877 = sum_1;
    let _e878 = covered_1;
    return vec4<f32>(_e877.x, _e877.y, _e877.z, _e878);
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

    let _e293 = (*p_11)[1u];
    let _e297 = unnamed_1.fogData[6i][0u];
    let _e302 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e293 - _e297) / _e302);
    let _e304 = h_2;
    let _e306 = h_2;
    if ((_e304 <= 0f) || (_e306 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e310 = (*p_11)[0u];
    let _e314 = unnamed_1.fogData[7i][0u];
    let _e317 = (*p_11)[1u];
    let _e321 = unnamed_1.fogData[6i][0u];
    let _e324 = (*p_11)[2u];
    let _e328 = unnamed_1.fogData[7i][1u];
    let _e334 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e310 - _e314), (_e317 - _e321), (_e324 - _e328)) / vec3(_e334));
    let _e337 = q_4;
    let _e339 = (_e337.xz * 0.23f);
    let _e343 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e339.x, _e339.y, 0.13f), 0f);
    let _e346 = q_4;
    let _e349 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e346.xz) * 0.57f);
    let _e353 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e349.x, _e349.y, 0.71f), 0f);
    field = ((0.62f * _e343.w) + (0.38f * _e353.w));
    let _e357 = field;
    let _e361 = unnamed_1.fogData[50i][0u];
    let _e366 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e357 - _e361) * _e366), 0f, 1f);
    let _e369 = place;
    if (_e369 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e371 = place;
    let _e375 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e371 * mix(0.25f, 0.75f, _e375)));
    let _e379 = h_2;
    let _e380 = top;
    y_3 = (_e379 / _e380);
    let _e382 = y_3;
    if (_e382 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e387 = unnamed_1.fogData[49i][0u];
    let _e389 = h_2;
    spread = (smoothstep(0.55f, 1f, _e387) * smoothstep(0.6f, 0.85f, _e389));
    let _e392 = h_2;
    let _e396 = unnamed_1.fogData[49i][0u];
    let _e401 = unnamed_1.fogData[49i][0u];
    let _e403 = q_4;
    let _e405 = (_e403.xz * 0.9f);
    let _e409 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e405.x, _e405.y, 0.37f), 0f);
    fold = (_e392 - (((0.1f * _e396) * _e401) * _e409.x));
    let _e413 = place;
    let _e415 = spread;
    let _e416 = place;
    let _e419 = y_3;
    let _e420 = y_3;
    let _e427 = unnamed_1.fogData[49i][0u];
    let _e432 = unnamed_1.fogData[49i][0u];
    let _e435 = fold;
    body = ((mix(sqrt(_e413), 1f, (_e415 * _e416)) * (1f - (_e419 * _e420))) * smoothstep(0f, (0.05f + ((0.12f * _e427) * _e432)), _e435));
    let _e438 = body;
    if (_e438 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e443 = unnamed_1.fogData[49i][1u];
    let _e446 = q_4[1u];
    q_4[1u] = (_e446 - (0.1f * _e443));
    let _e449 = body;
    let _e450 = q_4;
    let _e452 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e450 * 0.62f), 0f);
    left = (_e449 - (0.7f * (1f - _e452.x)));
    let _e457 = left;
    if (_e457 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e459 = (*detail);
    if (_e459 > 0i) {
        let _e461 = (*detail);
        if (_e461 > 1i) {
            let _e463 = q_4;
            let _e465 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e463 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e465.y);
        } else {
            local_20 = 0.45f;
        }
        let _e468 = local_20;
        let _e470 = left;
        left = (_e470 - (0.3f * _e468));
    }
    let _e475 = unnamed_1.fogData[6i][3u];
    let _e476 = left;
    let _e483 = unnamed_1.fogData[49i][0u];
    let _e486 = h_2;
    density = ((_e475 * clamp((7f * _e476), 0f, 1f)) * mix((0.6f - (0.35f * _e483)), 1f, smoothstep(0f, 0.3f, _e486)));
    let _e490 = density;
    let _e495 = unnamed_1.fogData[6i][3u];
    let _e499 = unnamed_1.fogData[6i][1u];
    let _e501 = top;
    let _e502 = h_2;
    let _e505 = place;
    return vec2<f32>(max(_e490, 0f), (((_e495 * _e499) * (_e501 - _e502)) * _e505));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e281 = (*g_3);
    let _e282 = (*g_3);
    let _e285 = (*g_3);
    let _e287 = (*c_5);
    d_2 = ((1f + (_e281 * _e282)) - ((2f * _e285) * _e287));
    let _e290 = (*g_3);
    let _e291 = (*g_3);
    let _e294 = d_2;
    let _e296 = d_2;
    return ((1f - (_e290 * _e291)) / ((12.566371f * _e294) * sqrt(_e296)));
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
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: f32;
    var param_115: f32;
    var param_116: f32;
    var param_117: f32;
    var param_118: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: i32;
    var here: vec2<f32>;
    var param_121: vec3<f32>;
    var param_122: i32;
    var density_1: f32;
    var local_23: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_123: vec3<f32>;
    var param_124: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e331 = unnamed_1.fogData[1i];
    let _e335 = unnamed_1.fogData[1i];
    if (dot(_e331.xyz, _e335.xyz) > 0.000000000001f) {
        let _e341 = unnamed_1.fogData[1i];
        local_21 = normalize(_e341.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e344 = local_21;
    l_3 = _e344;
    let _e348 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e348)));
    let _e352 = (*ray_6);
    let _e353 = l_3;
    facing = dot(_e352, _e353);
    let _e356 = l_3[1u];
    if (_e356 > 0f) {
        let _e361 = unnamed_1.fogData[4i][0u];
        let _e365 = unnamed_1.fogData[48i];
        let _e369 = l_3[1u];
        local_22 = ((_e365.xyz * (3.1415927f * _e361)) * smoothstep(0f, 0.02f, _e369));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e372 = local_22;
    sun_1 = _e372;
    let _e374 = (*span)[1u];
    let _e376 = (*span)[0u];
    reach = (_e374 - _e376);
    let _e379 = (*span)[1u];
    let _e381 = (*span)[0u];
    let _e383 = (*span)[1u];
    ratio_1 = clamp((_e379 / max(_e381, (0.02f * _e383))), 1.01f, 50f);
    let _e389 = (*span)[0u];
    let _e390 = reach;
    let _e391 = ratio_1;
    behind = (_e389 - (_e390 / (_e391 - 1f)));
    let _e395 = ratio_1;
    let _e396 = steps;
    grow = (pow(_e395, (1f / _e396)) - 1f);
    let _e401 = (*span)[0u];
    let _e402 = (*offset_1);
    let _e404 = (*span)[0u];
    let _e405 = behind;
    let _e408 = grow;
    t_2 = (_e401 + ((_e402 * (_e404 - _e405)) * _e408));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_111 = 0.78f;
    let _e411 = facing;
    param_112 = _e411;
    let _e412 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
    param_113 = -0.25f;
    let _e414 = facing;
    param_114 = _e414;
    let _e415 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_113), (&param_114));
    param_115 = 0.4f;
    let _e418 = facing;
    param_116 = _e418;
    let _e419 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_115), (&param_116));
    param_117 = -0.12f;
    let _e421 = facing;
    param_118 = _e421;
    let _e422 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_117), (&param_118));
    round_ = vec3<f32>(((0.68f * _e412) + (0.32f * _e415)), ((0.68f * _e419) + (0.32f * _e422)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e426 = k_2;
        if (_e426 < 640i) {
            let _e428 = t_2;
            let _e430 = (*span)[1u];
            let _e432 = clear;
            if ((_e428 >= _e430) || (_e432 < 0.01f)) {
                break;
            }
            let _e435 = t_2;
            let _e436 = behind;
            let _e438 = grow;
            dt = ((_e435 - _e436) * _e438);
            let _e440 = (*eye_1);
            let _e441 = (*ray_6);
            let _e442 = t_2;
            p_12 = (_e440 + (_e441 * _e442));
            let _e445 = inside_3;
            if (_e445 == 0i) {
                let _e447 = p_12;
                param_119 = _e447;
                param_120 = 0i;
                let _e448 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_119), (&param_120));
                if (_e448.x <= 0f) {
                    let _e451 = dt;
                    let _e452 = t_2;
                    t_2 = (_e452 + _e451);
                } else {
                    inside_3 = 8i;
                    let _e454 = t_2;
                    let _e455 = dt;
                    let _e459 = (*span)[0u];
                    let _e460 = (*offset_1);
                    let _e462 = dt;
                    t_2 = max((_e454 - (0.75f * _e455)), (_e459 + ((_e460 * 0.25f) * _e462)));
                }
                continue;
            }
            let _e466 = dt;
            let _e469 = (*span)[1u];
            let _e470 = t_2;
            dt = min((0.25f * _e466), (_e469 - _e470));
            let _e473 = t_2;
            let _e474 = behind;
            let _e477 = grow;
            let _e479 = t_2;
            t_2 = (_e479 + ((0.25f * (_e473 - _e474)) * _e477));
            let _e481 = p_12;
            param_121 = _e481;
            param_122 = 2i;
            let _e482 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_121), (&param_122));
            here = _e482;
            let _e484 = here[0u];
            density_1 = _e484;
            let _e485 = density_1;
            if (_e485 > 0f) {
                local_23 = 8i;
            } else {
                let _e487 = inside_3;
                local_23 = (_e487 - 1i);
            }
            let _e489 = local_23;
            inside_3 = _e489;
            let _e490 = density_1;
            if (_e490 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e495 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e495);
            let _e498 = sun_1[0u];
            let _e500 = sun_1[1u];
            let _e503 = sun_1[2u];
            if (((_e498 + _e500) + _e503) > 0f) {
                n_3 = 0i;
                loop {
                    let _e506 = n_3;
                    if (_e506 < 6i) {
                        let _e508 = p_12;
                        let _e509 = l_3;
                        let _e510 = at_7;
                        let _e511 = stride;
                        let _e516 = n_3;
                        param_123 = (_e508 + (_e509 * (_e510 + (0.5f * _e511))));
                        param_124 = select(1i, 2i, (_e516 < 2i));
                        let _e519 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_123), (&param_124));
                        let _e521 = stride;
                        let _e523 = depth_2;
                        depth_2 = (_e523 + (_e519.x * _e521));
                        let _e525 = stride;
                        let _e526 = at_7;
                        at_7 = (_e526 + _e525);
                        let _e528 = stride;
                        stride = (_e528 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e530 = n_3;
                        n_3 = (_e530 + 1i);
                    }
                }
            }
            let _e532 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e532))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e537 = sun_1;
            let _e538 = beam;
            let _e539 = round_;
            lit_2 = (_e537 * dot(_e538, _e539));
            let _e544 = unnamed_1.fogData[5i];
            let _e548 = unnamed_1.fogData[52i];
            let _e552 = here[1u];
            let _e558 = lit_2;
            lit_2 = (_e558 + ((_e544.xyz + _e548.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e552))))));
            let _e560 = density_1;
            let _e562 = dt;
            pass_ = exp((-(_e560) * _e562));
            let _e565 = clear;
            let _e566 = pass_;
            share_2 = (_e565 * (1f - _e566));
            let _e569 = share_2;
            let _e570 = lit_2;
            let _e572 = light_1;
            light_1 = (_e572 + (_e570 * _e569));
            let _e574 = share_2;
            let _e575 = p_12;
            let _e576 = (*eye_1);
            let _e579 = far;
            far = (_e579 + (_e574 * distance(_e575, _e576)));
            let _e581 = pass_;
            let _e582 = clear;
            clear = (_e582 * _e581);
            continue;
        } else {
            break;
        }
        continuing {
            let _e584 = k_2;
            k_2 = (_e584 + 1i);
        }
    }
    let _e586 = clear;
    cover_1 = (1f - _e586);
    let _e588 = cover_1;
    if (_e588 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e590 = far;
    let _e591 = cover_1;
    let _e596 = unnamed_1.fogData[49i][2u];
    away = ((_e590 / _e591) / _e596);
    let _e598 = away;
    let _e600 = away;
    let _e603 = away;
    seen_2 = (exp(((-6f * _e598) * _e600)) * (1f - smoothstep(0.75f, 1f, _e603)));
    let _e607 = light_1;
    let _e608 = seen_2;
    let _e609 = (_e607 * _e608);
    let _e610 = cover_1;
    let _e611 = seen_2;
    return vec4<f32>(_e609.x, _e609.y, _e609.z, (1f - (_e610 * _e611)));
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

    let _e291 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e291));
    let _e294 = (*uv_5);
    let _e295 = size_4;
    at_8 = ((_e294 * _e295) - vec2(0.5f));
    let _e299 = at_8;
    f_4 = fract(_e299);
    let _e301 = f_4;
    let _e302 = at_8;
    at_8 = (_e302 - _e301);
    let _e304 = f_4;
    g_4 = (vec2(1f) - _e304);
    let _e307 = g_4;
    let _e308 = g_4;
    let _e310 = g_4;
    a_7 = (((_e307 * _e308) * _e310) / vec2(6f));
    let _e314 = f_4;
    let _e316 = f_4;
    let _e318 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e314 * 0.5f) * _e316) * (vec2(2f) - _e318)));
    let _e324 = f_4;
    let _e325 = f_4;
    let _e327 = f_4;
    d_3 = (((_e324 * _e325) * _e327) / vec2(6f));
    let _e331 = a_7;
    let _e334 = b_2;
    let _e336 = d_3;
    c_6 = (((vec2(1f) - _e331) - _e334) - _e336);
    let _e338 = a_7;
    let _e339 = b_2;
    low = (_e338 + _e339);
    let _e341 = c_6;
    let _e342 = d_3;
    high = (_e341 + _e342);
    let _e344 = at_8;
    let _e347 = b_2;
    let _e348 = low;
    let _e351 = size_4;
    first_3 = (((_e344 - vec2(0.5f)) + (_e347 / _e348)) / _e351);
    let _e353 = at_8;
    let _e356 = d_3;
    let _e357 = high;
    let _e360 = size_4;
    second = (((_e353 + vec2(1.5f)) + (_e356 / _e357)) / _e360);
    let _e363 = low[1u];
    let _e365 = low[0u];
    let _e366 = first_3;
    let _e367 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e366, 0f);
    let _e370 = high[0u];
    let _e372 = second[0u];
    let _e374 = first_3[1u];
    let _e376 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e372, _e374), 0f);
    let _e381 = high[1u];
    let _e383 = low[0u];
    let _e385 = first_3[0u];
    let _e387 = second[1u];
    let _e389 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e385, _e387), 0f);
    let _e392 = high[0u];
    let _e393 = second;
    let _e394 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e393, 0f);
    return ((((_e367 * _e365) + (_e376 * _e370)) * _e363) + (((_e389 * _e383) + (_e394 * _e392)) * _e381));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var param_127: vec2<f32>;
    var param_128: vec2<f32>;

    let _e285 = (*p_13);
    q_5 = floor(_e285);
    let _e287 = (*p_13);
    f_5 = fract(_e287);
    let _e289 = f_5;
    let _e290 = f_5;
    let _e292 = f_5;
    f_5 = ((_e289 * _e290) * (vec2(3f) - (_e292 * 2f)));
    let _e297 = q_5;
    param_125 = _e297;
    let _e298 = hash21_u0028_vf2_u003b((&param_125));
    let _e299 = q_5;
    param_126 = (_e299 + vec2<f32>(1f, 0f));
    let _e301 = hash21_u0028_vf2_u003b((&param_126));
    let _e303 = f_5[0u];
    let _e305 = q_5;
    param_127 = (_e305 + vec2<f32>(0f, 1f));
    let _e307 = hash21_u0028_vf2_u003b((&param_127));
    let _e308 = q_5;
    param_128 = (_e308 + vec2<f32>(1f, 1f));
    let _e310 = hash21_u0028_vf2_u003b((&param_128));
    let _e312 = f_5[0u];
    let _e315 = f_5[1u];
    return mix(mix(_e298, _e301, _e303), mix(_e307, _e310, _e312), _e315);
}

fn cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b(uv_6: ptr<function, vec2<f32>>, ray_7: ptr<function, vec3<f32>>, right: ptr<function, vec3<f32>>, down: ptr<function, vec3<f32>>) -> vec4<f32> {
    var up_1: f32;
    var round_1: f32;
    var best: f32;
    var middle: vec2<f32>;
    var tone: vec4<f32>;
    var pass_1: i32;
    var high_1: f32;
    var row: f32;
    var y_4: i32;
    var line: f32;
    var level: f32;
    var count_3: f32;
    var step_: f32;
    var column_1: f32;
    var x_3: i32;
    var which: f32;
    var cell_3: vec2<f32>;
    var a_8: f32;
    var param_129: vec2<f32>;
    var b_3: f32;
    var param_130: vec2<f32>;
    var order: f32;
    var param_131: vec2<f32>;
    var az: f32;
    var el: f32;
    var to: vec3<f32>;
    var side_4: vec3<f32>;
    var d_4: vec2<f32>;
    var turn_1: f32;
    var param_132: vec2<f32>;
    var cs: f32;
    var sn: f32;
    var end: f32;
    var param_133: vec2<f32>;
    var cloud: vec4<f32>;
    var param_134: vec2<f32>;
    var param_135: vec2<f32>;
    var hair: f32;
    var param_136: vec2<f32>;
    var cover_2: f32;
    var covers: f32;
    var weigh: vec3<f32>;
    var full: f32;
    var shade: f32;
    var phi_7506_: bool;
    var phi_7652_: bool;

    let _e327 = (*ray_7)[1u];
    up_1 = asin(clamp(_e327, -1f, 1f));
    let _e331 = (*ray_7)[2u];
    let _e333 = (*ray_7)[0u];
    round_1 = atan2(_e331, _e333);
    best = -1f;
    let _e335 = (*uv_6);
    middle = _e335;
    tone = vec4<f32>(0f, 0f, 0f, 0f);
    pass_1 = 1i;
    loop {
        let _e336 = pass_1;
        let _e338 = best;
        if ((_e336 >= 0i) && (_e338 < 0f)) {
            let _e344 = unnamed_1.fogData[50i][2u];
            let _e345 = pass_1;
            high_1 = (_e344 * select(1f, 1.7f, (_e345 == 0i)));
            let _e349 = up_1;
            let _e350 = high_1;
            row = floor((_e349 / _e350));
            y_4 = -1i;
            loop {
                let _e353 = y_4;
                if (_e353 <= 1i) {
                    let _e355 = row;
                    let _e356 = y_4;
                    line = (_e355 + f32(_e356));
                    let _e359 = line;
                    let _e361 = high_1;
                    level = ((_e359 + 0.5f) * _e361);
                    let _e363 = level;
                    let _e367 = high_1;
                    count_3 = max(floor(((6.2831855f * max(cos(_e363), 0.02f)) / (1.9f * _e367))), 3f);
                    let _e372 = count_3;
                    step_ = (6.2831855f / _e372);
                    let _e374 = round_1;
                    let _e376 = step_;
                    column_1 = floor(((_e374 + 3.1415927f) / _e376));
                    x_3 = -1i;
                    loop {
                        let _e379 = x_3;
                        if (_e379 <= 1i) {
                            let _e381 = column_1;
                            let _e382 = x_3;
                            let _e384 = (_e381 + f32(_e382));
                            let _e385 = count_3;
                            which = (_e384 - (floor((_e384 / _e385)) * _e385));
                            let _e390 = which;
                            let _e391 = line;
                            let _e392 = pass_1;
                            cell_3 = vec2<f32>(_e390, (_e391 + (173f * f32(_e392))));
                            let _e397 = cell_3;
                            param_129 = (_e397 + vec2(3.7f));
                            let _e400 = hash21_u0028_vf2_u003b((&param_129));
                            a_8 = _e400;
                            let _e401 = cell_3;
                            param_130 = ((_e401 * 1.7f) + vec2(91.3f));
                            let _e405 = hash21_u0028_vf2_u003b((&param_130));
                            b_3 = _e405;
                            let _e406 = cell_3;
                            param_131 = (_e406 + vec2(517.1f));
                            let _e409 = hash21_u0028_vf2_u003b((&param_131));
                            order = _e409;
                            let _e410 = order;
                            let _e411 = best;
                            let _e412 = (_e410 <= _e411);
                            phi_7506_ = _e412;
                            if !(_e412) {
                                let _e414 = pass_1;
                                let _e416 = a_8;
                                phi_7506_ = ((_e414 == 1i) && (_e416 > 0.62f));
                            }
                            let _e420 = phi_7506_;
                            if _e420 {
                                continue;
                            }
                            let _e421 = which;
                            let _e423 = a_8;
                            let _e427 = step_;
                            az = ((((_e421 + 0.5f) + (0.5f * (_e423 - 0.5f))) * _e427) - 3.1415927f);
                            let _e430 = level;
                            let _e431 = b_3;
                            let _e434 = high_1;
                            el = (_e430 + ((0.6f * (_e431 - 0.5f)) * _e434));
                            let _e437 = el;
                            let _e439 = az;
                            let _e442 = el;
                            let _e444 = el;
                            let _e446 = az;
                            let _e450 = (*ray_7);
                            to = (vec3<f32>((cos(_e437) * cos(_e439)), sin(_e442), (cos(_e444) * sin(_e446))) - _e450);
                            let _e453 = (*ray_7)[2u];
                            let _e456 = (*ray_7)[0u];
                            side_4 = normalize((vec3<f32>(-(_e453), 0f, _e456) + vec3<f32>(0.00001f, 0f, 0f)));
                            let _e460 = to;
                            let _e461 = side_4;
                            let _e463 = to;
                            let _e464 = side_4;
                            let _e465 = (*ray_7);
                            d_4 = -(vec2<f32>(dot(_e460, _e461), dot(_e463, cross(_e464, _e465))));
                            let _e470 = cell_3;
                            param_132 = (_e470 + vec2(41f));
                            let _e473 = hash21_u0028_vf2_u003b((&param_132));
                            turn_1 = (2.2f * (_e473 - 0.5f));
                            let _e476 = turn_1;
                            cs = cos(_e476);
                            let _e478 = turn_1;
                            sn = sin(_e478);
                            let _e480 = cs;
                            let _e482 = d_4[0u];
                            let _e484 = sn;
                            let _e486 = d_4[1u];
                            let _e489 = cs;
                            let _e491 = d_4[1u];
                            let _e493 = sn;
                            let _e495 = d_4[0u];
                            let _e499 = high_1;
                            d_4 = (vec2<f32>(((_e480 * _e482) + (_e484 * _e486)), ((_e489 * _e491) - (_e493 * _e495))) / (vec2<f32>(1.75f, 0.8f) * _e499));
                            let _e502 = a_8;
                            let _e506 = d_4[0u];
                            let _e509 = d_4[0u];
                            let _e513 = d_4[1u];
                            d_4[1u] = (_e513 + ((((0.22f * (_e502 - 0.5f)) * _e506) * _e509) * 4f));
                            let _e517 = d_4[1u];
                            let _e519 = a_8;
                            let _e522 = b_3;
                            param_133 = vec2<f32>(((_e517 * 6f) + (_e519 * 40f)), (_e522 * 20f));
                            let _e525 = noise2_u0028_vf2_u003b((&param_133));
                            end = (1f - (0.32f * _e525));
                            let _e529 = d_4[1u];
                            let _e532 = d_4[0u];
                            let _e535 = d_4[0u];
                            let _e538 = (abs(_e529) > (1f - ((0.35f * _e532) * _e535)));
                            phi_7652_ = _e538;
                            if !(_e538) {
                                let _e541 = d_4[0u];
                                let _e543 = end;
                                phi_7652_ = (abs(_e541) > _e543);
                            }
                            let _e546 = phi_7652_;
                            if _e546 {
                                continue;
                            }
                            let _e547 = order;
                            best = _e547;
                            let _e548 = (*uv_6);
                            let _e549 = to;
                            let _e550 = (*right);
                            let _e552 = (*right);
                            let _e553 = (*right);
                            let _e556 = to;
                            let _e557 = (*down);
                            let _e559 = (*down);
                            let _e560 = (*down);
                            middle = (_e548 + vec2<f32>((dot(_e549, _e550) / dot(_e552, _e553)), (dot(_e556, _e557) / dot(_e559, _e560))));
                            let _e565 = a_8;
                            let _e566 = b_3;
                            let _e567 = d_4;
                            tone = vec4<f32>(_e565, _e566, _e567.x, _e567.y);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e571 = x_3;
                            x_3 = (_e571 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e573 = y_4;
                    y_4 = (_e573 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e575 = pass_1;
            pass_1 = (_e575 - 1i);
        }
    }
    let _e577 = middle;
    param_134 = clamp(_e577, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f));
    let _e579 = cloudPicture_u0028_vf2_u003b((&param_134));
    cloud = _e579;
    let _e581 = cloud[3u];
    if (_e581 < 0f) {
        let _e583 = (*uv_6);
        param_135 = _e583;
        let _e584 = cloudPicture_u0028_vf2_u003b((&param_135));
        return _e584;
    }
    let _e585 = best;
    if (_e585 < 0f) {
        let _e587 = cloud;
        return _e587;
    }
    let _e589 = tone[3u];
    let _e592 = tone[0u];
    let _e596 = tone[2u];
    let _e599 = tone[1u];
    param_136 = vec2<f32>(((_e589 * 7f) + (_e592 * 50f)), ((_e596 * 1.4f) + (_e599 * 9f)));
    let _e603 = noise2_u0028_vf2_u003b((&param_136));
    hair = (_e603 - 0.5f);
    let _e606 = cloud[3u];
    cover_2 = (1f - _e606);
    let _e608 = cover_2;
    if (_e608 < 0.001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e610 = cover_2;
    covers = smoothstep(0.22f, 0.72f, _e610);
    let _e612 = cloud;
    let _e614 = covers;
    let _e616 = cover_2;
    let _e618 = ((_e612.xyz * _e614) / vec3(_e616));
    let _e619 = covers;
    cloud = vec4<f32>(_e618.x, _e618.y, _e618.z, (1f - _e619));
    weigh = vec3<f32>(0.2126f, 0.7152f, 0.0722f);
    let _e628 = unnamed_1.fogData[4i][0u];
    let _e632 = unnamed_1.fogData[48i];
    let _e637 = unnamed_1.fogData[5i];
    let _e641 = weigh;
    full = dot(((_e632.xyz * (0.55f * _e628)) + (_e637.xyz * 1.2f)), _e641);
    let _e643 = cloud;
    let _e645 = weigh;
    let _e647 = covers;
    let _e648 = full;
    shade = (1f - smoothstep(0.25f, 0.85f, (dot(_e643.xyz, _e645) / max((_e647 * _e648), 0.000001f))));
    let _e654 = shade;
    let _e657 = cloud;
    let _e659 = (_e657.xyz * mix(vec3<f32>(1.04f, 1.01f, 0.97f), vec3<f32>(0.62f, 0.73f, 1f), vec3(_e654)));
    cloud[0u] = _e659.x;
    cloud[1u] = _e659.y;
    cloud[2u] = _e659.z;
    let _e667 = tone[0u];
    let _e671 = hair;
    let _e675 = tone[1u];
    let _e679 = cloud;
    let _e681 = (_e679.xyz * (mix(vec3<f32>(1.05f, 1f, 0.94f), vec3<f32>(0.95f, 1f, 1.06f), vec3(_e675)) * ((1f + (0.16f * (_e667 - 0.5f))) + (0.12f * _e671))));
    cloud[0u] = _e681.x;
    cloud[1u] = _e681.y;
    cloud[2u] = _e681.z;
    let _e688 = cloud;
    return _e688;
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_2: f32;
    var local_24: vec2<f32>;
    var a_9: f32;
    var b_4: f32;

    let _e288 = unnamed_1.fogData[6i][0u];
    let _e290 = (*eye_2)[1u];
    low_1 = (_e288 - _e290);
    let _e292 = low_1;
    let _e296 = unnamed_1.fogData[6i][1u];
    high_2 = (_e292 + _e296);
    let _e299 = (*ray_8)[1u];
    if (abs(_e299) < 0.00001f) {
        let _e302 = low_1;
        let _e304 = high_2;
        if ((_e302 < 0f) && (_e304 > 0f)) {
            let _e310 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e310);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e312 = local_24;
        return _e312;
    }
    let _e313 = low_1;
    let _e315 = (*ray_8)[1u];
    a_9 = (_e313 / _e315);
    let _e317 = high_2;
    let _e319 = (*ray_8)[1u];
    b_4 = (_e317 / _e319);
    let _e321 = a_9;
    let _e322 = b_4;
    let _e325 = a_9;
    let _e326 = b_4;
    let _e331 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e321, _e322), 0f), min(max(_e325, _e326), _e331));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e280 = (*v_1);
    let _e281 = (*q_6);
    let _e283 = (*q_6);
    let _e285 = (*v_1);
    let _e288 = (*q_6)[3u];
    let _e289 = (*v_1);
    return (_e280 + (cross(_e281.xyz, (cross(_e283.xyz, _e285) + (_e289 * _e288))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_25: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_137: vec4<f32>;
    var param_138: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_139: vec2<f32>;
    var param_140: vec2<f32>;

    let _e295 = (*v_2);
    let _e301 = unnamed_1.fogData[((8i + (5i * _e295)) + 0i)];
    sphere = _e301;
    let _e302 = (*v_2);
    let _e308 = unnamed_1.fogData[((8i + (5i * _e302)) + 2i)];
    motion = _e308;
    let _e309 = (*v_2);
    let _e315 = unnamed_1.fogData[((8i + (5i * _e309)) + 4i)];
    box = _e315;
    let _e316 = (*p_14);
    let _e317 = sphere;
    local_25 = (_e316 - _e317.xyz);
    let _e320 = local_25;
    let _e321 = local_25;
    let _e324 = sphere[3u];
    let _e326 = sphere[3u];
    r2_1 = (dot(_e320, _e321) / (_e324 * _e326));
    let _e329 = (*v_2);
    let _e336 = unnamed_1.fogData[((8i + (5i * _e329)) + 1i)][3u];
    density_2 = _e336;
    let _e337 = r2_1;
    let _e339 = density_2;
    if ((_e337 >= 1f) || (_e339 <= 0f)) {
        return 0f;
    }
    let _e343 = box[0u];
    if (_e343 > 0f) {
        let _e345 = box;
        let _e347 = (*v_2);
        let _e353 = unnamed_1.fogData[((8i + (5i * _e347)) + 3i)];
        param_137 = _e353;
        let _e354 = local_25;
        param_138 = _e354;
        let _e355 = turn_u0028_vf4_u003b_vf3_u003b((&param_137), (&param_138));
        inside_4 = (_e345.xyz - abs(_e355));
        let _e358 = inside_4;
        if any((_e358 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e361 = box;
        let _e364 = box[3u];
        let _e369 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e361.xyz, vec3(_e364)), vec3(0.000001f)), _e369);
        let _e372 = edge_2[0u];
        let _e374 = edge_2[1u];
        let _e377 = edge_2[2u];
        let _e379 = density_2;
        density_2 = (_e379 * ((_e372 * _e374) * _e377));
    } else {
        let _e381 = r2_1;
        let _e383 = r2_1;
        let _e386 = density_2;
        density_2 = (_e386 * ((1f - _e381) * (1f - _e383)));
    }
    let _e389 = motion[3u];
    if (_e389 > 0f) {
        let _e391 = local_25;
        let _e392 = motion;
        let _e394 = (*time_2);
        let _e398 = sphere[3u];
        w = ((_e391 - (_e392.xyz * _e394)) * (3f / _e398));
        let _e401 = w;
        param_139 = (_e401.xz + vec2(1.7f));
        let _e405 = noise2_u0028_vf2_u003b((&param_139));
        let _e406 = w;
        param_140 = ((_e406.xy * 1.3f) + vec2(4.1f));
        let _e411 = noise2_u0028_vf2_u003b((&param_140));
        billow = (0.5f * (_e405 + _e411));
        let _e414 = billow;
        let _e418 = motion[3u];
        let _e420 = density_2;
        density_2 = (_e420 * mix(1f, (0.3f + (1.4f * _e414)), _e418));
    }
    let _e422 = density_2;
    return _e422;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e279 = (*p_15);
    (*p_15) = fract((_e279 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e282 = (*p_15);
    let _e283 = (*p_15);
    let _e288 = (*p_15);
    (*p_15) = (_e288 + vec3(dot(_e282, (_e283.yzx + vec3(33.33f)))));
    let _e292 = (*p_15)[0u];
    let _e294 = (*p_15)[1u];
    let _e297 = (*p_15)[2u];
    return fract(((_e292 + _e294) * _e297));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var high_3: vec4<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var c_7: vec4<f32>;

    let _e292 = (*p_16);
    q_7 = floor(_e292);
    let _e294 = (*p_16);
    f_6 = fract(_e294);
    let _e296 = f_6;
    let _e297 = f_6;
    let _e299 = f_6;
    f_6 = ((_e296 * _e297) * (vec3(3f) - (_e299 * 2f)));
    let _e304 = q_7;
    param_141 = _e304;
    let _e305 = hash31_u0028_vf3_u003b((&param_141));
    let _e306 = q_7;
    param_142 = (_e306 + vec3<f32>(1f, 0f, 0f));
    let _e308 = hash31_u0028_vf3_u003b((&param_142));
    let _e309 = q_7;
    param_143 = (_e309 + vec3<f32>(0f, 1f, 0f));
    let _e311 = hash31_u0028_vf3_u003b((&param_143));
    let _e312 = q_7;
    param_144 = (_e312 + vec3<f32>(1f, 1f, 0f));
    let _e314 = hash31_u0028_vf3_u003b((&param_144));
    low_2 = vec4<f32>(_e305, _e308, _e311, _e314);
    let _e316 = q_7;
    param_145 = (_e316 + vec3<f32>(0f, 0f, 1f));
    let _e318 = hash31_u0028_vf3_u003b((&param_145));
    let _e319 = q_7;
    param_146 = (_e319 + vec3<f32>(1f, 0f, 1f));
    let _e321 = hash31_u0028_vf3_u003b((&param_146));
    let _e322 = q_7;
    param_147 = (_e322 + vec3<f32>(0f, 1f, 1f));
    let _e324 = hash31_u0028_vf3_u003b((&param_147));
    let _e325 = q_7;
    param_148 = (_e325 + vec3<f32>(1f, 1f, 1f));
    let _e327 = hash31_u0028_vf3_u003b((&param_148));
    high_3 = vec4<f32>(_e318, _e321, _e324, _e327);
    let _e329 = low_2;
    let _e330 = high_3;
    let _e332 = f_6[2u];
    c_7 = mix(_e329, _e330, vec4(_e332));
    let _e336 = c_7[0u];
    let _e338 = c_7[1u];
    let _e340 = f_6[0u];
    let _e343 = c_7[2u];
    let _e345 = c_7[3u];
    let _e347 = f_6[0u];
    let _e350 = f_6[1u];
    return mix(mix(_e336, _e338, _e340), mix(_e343, _e345, _e347), _e350);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e284 = unnamed_1.fogData[53i][3u];
    let _e287 = (*at_9)[0u];
    let _e292 = (*at_9)[1u];
    let _e294 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e284) + (_e287 >> u32(1i))), _e292), 0i);
    pair = _e294;
    let _e296 = (*at_9)[0u];
    if ((_e296 & 1i) == 0i) {
        let _e299 = pair;
        local_26 = _e299.xy;
    } else {
        let _e301 = pair;
        local_26 = _e301.zw;
    }
    let _e303 = local_26;
    return _e303;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_149: vec2<i32>;
    var param_150: vec2<i32>;
    var param_151: vec2<i32>;
    var param_152: vec2<i32>;
    var phi_3167_: bool;

    let _e287 = (*p_17);
    let _e290 = unnamed_1.fogData[53i];
    let _e296 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e287 - _e290.xy) * _e296);
    let _e301 = unnamed_1.fogData[57i][2u];
    last = (_e301 - 1f);
    let _e303 = at_10;
    let _e305 = any((_e303 < vec2<f32>(0f, 0f)));
    phi_3167_ = _e305;
    if !(_e305) {
        let _e307 = at_10;
        let _e308 = last;
        phi_3167_ = any((_e307 >= vec2(_e308)));
    }
    let _e313 = phi_3167_;
    if _e313 {
        return vec2<f32>(0f, 0f);
    }
    let _e314 = at_10;
    q_8 = vec2<i32>(_e314);
    let _e316 = at_10;
    let _e317 = q_8;
    f_7 = (_e316 - vec2<f32>(_e317));
    let _e320 = q_8;
    param_149 = _e320;
    let _e321 = mistPoint_u0028_vi2_u003b((&param_149));
    let _e322 = q_8;
    param_150 = (_e322 + vec2<i32>(1i, 0i));
    let _e324 = mistPoint_u0028_vi2_u003b((&param_150));
    let _e326 = f_7[0u];
    let _e329 = q_8;
    param_151 = (_e329 + vec2<i32>(0i, 1i));
    let _e331 = mistPoint_u0028_vi2_u003b((&param_151));
    let _e332 = q_8;
    param_152 = (_e332 + vec2<i32>(1i, 1i));
    let _e334 = mistPoint_u0028_vi2_u003b((&param_152));
    let _e336 = f_7[0u];
    let _e340 = f_7[1u];
    return mix(mix(_e321, _e324, vec2(_e326)), mix(_e331, _e334, vec2(_e336)), vec2(_e340));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_153: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_154: vec3<f32>;
    var fine: f32;
    var param_155: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_5: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off_1: f32;
    var phi_3247_: bool;

    let _e302 = unnamed_1.fogData[54i][2u];
    if (_e302 <= 0f) {
        return 0f;
    }
    let _e304 = (*p_18);
    param_153 = _e304.xz;
    let _e306 = mistAt_u0028_vf2_u003b((&param_153));
    here_1 = _e306;
    let _e310 = unnamed_1.fogData[54i][1u];
    soft = _e310;
    let _e314 = unnamed_1.fogData[54i][3u];
    uneven = _e314;
    let _e316 = here_1[0u];
    let _e320 = unnamed_1.fogData[54i][0u];
    let _e323 = (*p_18)[1u];
    below = ((_e316 + _e320) - _e323);
    let _e326 = here_1[1u];
    let _e327 = (_e326 <= 0f);
    phi_3247_ = _e327;
    if !(_e327) {
        let _e329 = below;
        let _e330 = uneven;
        let _e332 = soft;
        phi_3247_ = (_e329 <= (-(_e330) * _e332));
    }
    let _e336 = phi_3247_;
    if _e336 {
        return 0f;
    }
    let _e340 = unnamed_1.fogData[54i][2u];
    let _e342 = here_1[1u];
    density_3 = (_e340 * _e342);
    let _e344 = uneven;
    if (_e344 > 0f) {
        let _e347 = (*p_18)[0u];
        let _e349 = (*p_18)[1u];
        let _e352 = (*p_18)[2u];
        let _e357 = unnamed_1.fogData[55i][2u];
        let _e362 = unnamed_1.fogData[55i][0u];
        let _e366 = unnamed_1.fogData[55i][3u];
        let _e370 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e347, (2.2f * _e349), _e352) * _e357) - vec3<f32>(_e362, _e366, _e370));
        let _e373 = w_1;
        param_154 = _e373;
        let _e374 = noise3_u0028_vf3_u003b((&param_154));
        broad = _e374;
        let _e375 = w_1;
        let _e377 = broad;
        let _e382 = unnamed_1.fogData[55i][3u];
        param_155 = ((_e375 * 2.7f) + vec3<f32>((3.1f + _e377), (0.6f * _e382), 7.7f));
        let _e386 = noise3_u0028_vf3_u003b((&param_155));
        fine = _e386;
        let _e387 = broad;
        let _e389 = fine;
        billow_1 = ((0.65f * _e387) + (0.35f * _e389));
        let _e392 = uneven;
        let _e393 = soft;
        let _e395 = billow_1;
        let _e399 = below;
        below = (_e399 + ((_e392 * _e393) * ((2.4f * _e395) - 1.4f)));
        let _e401 = billow_1;
        let _e404 = uneven;
        let _e406 = density_3;
        density_3 = (_e406 * mix(1f, (smoothstep(0.22f, 0.72f, _e401) * 1.5f), _e404));
    }
    let _e408 = soft;
    let _e409 = below;
    let _e411 = density_3;
    density_3 = (_e411 * smoothstep(0f, _e408, _e409));
    let _e416 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e416);
    i_6 = 0i;
    loop {
        let _e418 = i_6;
        if (_e418 < 6i) {
            let _e420 = i_6;
            let _e421 = wakes;
            if (_e420 >= _e421) {
                break;
            }
            let _e423 = i_6;
            let _e429 = unnamed_1.fogData[((56i + (2i * _e423)) + 0i)];
            way = _e429;
            let _e430 = i_6;
            let _e436 = unnamed_1.fogData[((56i + (2i * _e430)) + 1i)];
            size_5 = _e436;
            let _e437 = way;
            let _e439 = way;
            along_1 = (_e437.zw - _e439.xy);
            let _e442 = (*p_18);
            let _e444 = way;
            from_ = (_e442.xz - _e444.xy);
            let _e447 = from_;
            let _e448 = along_1;
            let _e450 = along_1;
            let _e451 = along_1;
            t_3 = clamp((dot(_e447, _e448) / max(dot(_e450, _e451), 0.000001f)), 0f, 1f);
            let _e456 = from_;
            let _e457 = along_1;
            let _e458 = t_3;
            let _e463 = size_5[0u];
            off_1 = (length((_e456 - (_e457 * _e458))) / _e463);
            let _e466 = size_5[1u];
            let _e467 = t_3;
            let _e471 = off_1;
            let _e476 = density_3;
            density_3 = (_e476 * (1f - ((_e466 * (1f - (0.8f * _e467))) * (1f - smoothstep(0.35f, 1f, _e471)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = i_6;
            i_6 = (_e478 + 1i);
        }
    }
    let _e480 = density_3;
    return _e480;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_156: vec4<f32>;
    var param_157: vec3<f32>;
    var along_2: vec3<f32>;
    var param_158: vec4<f32>;
    var param_159: vec3<f32>;
    var a_10: vec3<f32>;
    var b_5: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e293 = (*v_3);
    let _e299 = unnamed_1.fogData[((8i + (5i * _e293)) + 4i)];
    size_6 = _e299.xyz;
    let _e301 = (*v_3);
    let _e305 = (*eye_3);
    let _e306 = (*v_3);
    let _e312 = unnamed_1.fogData[((8i + (5i * _e306)) + 0i)];
    let _e317 = unnamed_1.fogData[((8i + (5i * _e301)) + 3i)];
    param_156 = _e317;
    param_157 = (_e305 - _e312.xyz);
    let _e318 = turn_u0028_vf4_u003b_vf3_u003b((&param_156), (&param_157));
    from_1 = _e318;
    let _e319 = (*v_3);
    let _e325 = unnamed_1.fogData[((8i + (5i * _e319)) + 3i)];
    param_158 = _e325;
    let _e326 = (*ray_9);
    param_159 = _e326;
    let _e327 = turn_u0028_vf4_u003b_vf3_u003b((&param_158), (&param_159));
    along_2 = _e327;
    let _e328 = along_2;
    let _e329 = along_2;
    along_2 = select(_e328, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e329) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e333 = size_6;
    let _e335 = from_1;
    let _e337 = along_2;
    a_10 = ((-(_e333) - _e335) / _e337);
    let _e339 = size_6;
    let _e340 = from_1;
    let _e342 = along_2;
    b_5 = ((_e339 - _e340) / _e342);
    let _e344 = a_10;
    let _e345 = b_5;
    near_1 = min(_e344, _e345);
    let _e347 = a_10;
    let _e348 = b_5;
    far_1 = max(_e347, _e348);
    let _e351 = near_1[0u];
    let _e353 = near_1[1u];
    let _e356 = near_1[2u];
    let _e360 = far_1[0u];
    let _e362 = far_1[1u];
    let _e365 = far_1[2u];
    let _e366 = (*limit_1);
    return vec2<f32>(max(max(_e351, _e353), max(_e356, 0f)), min(min(_e360, _e362), min(_e365, _e366)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_160: i32;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;

    let _e289 = (*limit_2);
    span_1 = vec2<f32>(_e289, 0f);
    v_4 = 0i;
    loop {
        let _e291 = v_4;
        if (_e291 < 8i) {
            let _e293 = v_4;
            let _e294 = (*volumes);
            if (_e293 >= _e294) {
                break;
            }
            let _e296 = v_4;
            let _e303 = unnamed_1.fogData[((8i + (5i * _e296)) + 4i)][0u];
            if (_e303 <= 0f) {
                continue;
            }
            let _e305 = v_4;
            param_160 = _e305;
            let _e306 = (*eye_4);
            param_161 = _e306;
            let _e307 = (*ray_10);
            param_162 = _e307;
            let _e308 = (*limit_2);
            param_163 = _e308;
            let _e309 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_160), (&param_161), (&param_162), (&param_163));
            part_1 = _e309;
            let _e311 = part_1[1u];
            let _e313 = part_1[0u];
            if (_e311 > _e313) {
                let _e316 = span_1[0u];
                let _e318 = part_1[0u];
                let _e321 = span_1[1u];
                let _e323 = part_1[1u];
                span_1 = vec2<f32>(min(_e316, _e318), max(_e321, _e323));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e326 = v_4;
            v_4 = (_e326 + 1i);
        }
    }
    let _e328 = span_1;
    return _e328;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, t_4: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_2: f32;
    var rise_1: f32;
    var to_1: f32;
    var a_11: f32;
    var local_27: f32;
    var b_6: f32;
    var local_28: f32;

    let _e292 = unnamed_1.fogData[3i][1u];
    k_3 = _e292;
    let _e294 = (*eye_5)[1u];
    let _e298 = unnamed_1.fogData[3i][0u];
    from_2 = (_e294 - _e298);
    let _e301 = (*ray_11)[1u];
    let _e302 = (*t_4);
    rise_1 = (_e301 * _e302);
    let _e304 = from_2;
    let _e305 = rise_1;
    to_1 = (_e304 + _e305);
    let _e307 = rise_1;
    let _e309 = k_3;
    if ((abs(_e307) * _e309) < 0.01f) {
        let _e315 = unnamed_1.fogData[2i][3u];
        let _e316 = k_3;
        let _e318 = from_2;
        let _e319 = rise_1;
        let _e326 = (*t_4);
        return ((_e315 * exp((-(_e316) * max((_e318 + (0.5f * _e319)), 0f)))) * _e326);
    }
    let _e328 = from_2;
    if (_e328 > 0f) {
        let _e330 = k_3;
        let _e332 = from_2;
        let _e336 = k_3;
        local_27 = ((1f - exp((-(_e330) * _e332))) / _e336);
    } else {
        let _e338 = from_2;
        local_27 = _e338;
    }
    let _e339 = local_27;
    a_11 = _e339;
    let _e340 = to_1;
    if (_e340 > 0f) {
        let _e342 = k_3;
        let _e344 = to_1;
        let _e348 = k_3;
        local_28 = ((1f - exp((-(_e342) * _e344))) / _e348);
    } else {
        let _e350 = to_1;
        local_28 = _e350;
    }
    let _e351 = local_28;
    b_6 = _e351;
    let _e355 = unnamed_1.fogData[2i][3u];
    let _e356 = b_6;
    let _e357 = a_11;
    let _e361 = (*ray_11)[1u];
    return ((_e355 * (_e356 - _e357)) / _e361);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, side_5: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e287 = (*from_3);
    let _e288 = (*ray_12);
    t_5 = -(dot(_e287, _e288));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e291 = n_4;
        if (_e291 < 3i) {
            let _e293 = (*from_3);
            let _e294 = (*ray_12);
            let _e295 = t_5;
            p_19 = (_e293 + (_e294 * _e295));
            let _e298 = (*side_5);
            let _e299 = p_19;
            let _e300 = (*side_5);
            let _e302 = (*side_5);
            let _e303 = (*side_5);
            let _e308 = (*rise_2);
            let _e309 = p_19;
            let _e310 = (*rise_2);
            let _e312 = (*rise_2);
            let _e313 = (*rise_2);
            q_9 = ((_e298 * clamp((dot(_e299, _e300) / dot(_e302, _e303)), -1f, 1f)) + (_e308 * clamp((dot(_e309, _e310) / dot(_e312, _e313)), -1f, 1f)));
            let _e319 = q_9;
            let _e320 = (*from_3);
            let _e322 = (*ray_12);
            t_5 = dot((_e319 - _e320), _e322);
            let _e324 = (*from_3);
            let _e325 = (*ray_12);
            let _e326 = t_5;
            let _e329 = q_9;
            apart = length(((_e324 + (_e325 * _e326)) - _e329));
            continue;
        } else {
            break;
        }
        continuing {
            let _e332 = n_4;
            n_4 = (_e332 + 1i);
        }
    }
    let _e334 = t_5;
    let _e335 = apart;
    return vec2<f32>(_e334, _e335);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_4: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_3: f32;
    var start: f32;
    var c2_: f32;
    var a_12: f32;
    var b_7: f32;
    var c_8: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_29: vec2<f32>;
    var local_30: vec2<f32>;

    let _e296 = (*axis_2);
    let _e297 = (*ray_13);
    along_3 = dot(_e296, _e297);
    let _e299 = (*axis_2);
    let _e300 = (*from_4);
    start = dot(_e299, _e300);
    let _e302 = (*cosine);
    let _e303 = (*cosine);
    c2_ = (_e302 * _e303);
    let _e305 = along_3;
    let _e306 = along_3;
    let _e308 = c2_;
    a_12 = ((_e305 * _e306) - _e308);
    let _e310 = along_3;
    let _e311 = start;
    let _e313 = c2_;
    let _e314 = (*ray_13);
    let _e315 = (*from_4);
    b_7 = ((_e310 * _e311) - (_e313 * dot(_e314, _e315)));
    let _e319 = start;
    let _e320 = start;
    let _e322 = c2_;
    let _e323 = (*from_4);
    let _e324 = (*from_4);
    c_8 = ((_e319 * _e320) - (_e322 * dot(_e323, _e324)));
    let _e328 = a_12;
    if (abs(_e328) < 0.00001f) {
        let _e331 = a_12;
        a_12 = select(0.00001f, -0.00001f, (_e331 < 0f));
    }
    let _e334 = b_7;
    let _e335 = b_7;
    let _e337 = a_12;
    let _e338 = c_8;
    root = ((_e334 * _e335) - (_e337 * _e338));
    let _e341 = root;
    if (_e341 <= 0f) {
        let _e343 = a_12;
        let _e345 = (*span_2);
        return select(_e345, vec2<f32>(1f, 0f), vec2((_e343 < 0f)));
    }
    let _e348 = root;
    root = sqrt(_e348);
    let _e350 = b_7;
    let _e352 = root;
    let _e354 = a_12;
    first_4 = ((-(_e350) - _e352) / _e354);
    let _e356 = b_7;
    let _e358 = root;
    let _e360 = a_12;
    second_1 = ((-(_e356) + _e358) / _e360);
    let _e362 = first_4;
    let _e363 = second_1;
    lo_1 = min(_e362, _e363);
    let _e365 = first_4;
    let _e366 = second_1;
    hi_1 = max(_e365, _e366);
    let _e368 = a_12;
    if (_e368 < 0f) {
        let _e370 = start;
        let _e371 = along_3;
        let _e373 = lo_1;
        let _e374 = hi_1;
        if ((_e370 + ((_e371 * 0.5f) * (_e373 + _e374))) > 0f) {
            let _e380 = (*span_2)[0u];
            let _e381 = lo_1;
            let _e384 = (*span_2)[1u];
            let _e385 = hi_1;
            local_29 = vec2<f32>(max(_e380, _e381), min(_e384, _e385));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e388 = local_29;
        return _e388;
    }
    let _e389 = along_3;
    if (_e389 > 0f) {
        let _e392 = (*span_2)[0u];
        let _e393 = hi_1;
        let _e396 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e392, _e393), _e396);
    } else {
        let _e399 = (*span_2)[0u];
        let _e401 = (*span_2)[1u];
        let _e402 = lo_1;
        local_30 = vec2<f32>(_e399, min(_e401, _e402));
    }
    let _e405 = local_30;
    return _e405;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_3: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_3: f32;
    var below_1: f32;
    var local_31: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_32: i32;
    var first_5: i32;
    var count_4: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_164: i32;
    var entry_1: vec2<f32>;
    var local_33: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_34: i32;
    var param_165: i32;
    var source_1: vec4<f32>;
    var param_166: i32;
    var from_5: vec3<f32>;
    var middle_1: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_35: i32;
    var settings_1: vec4<f32>;
    var param_167: i32;
    var intensity_1: vec4<f32>;
    var param_168: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_36: vec4<f32>;
    var param_169: i32;
    var own: f32;
    var area: bool;
    var side_6: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_170: i32;
    var param_171: vec2<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_176: i32;
    var param_177: i32;
    var nearest: vec2<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var a_13: f32;
    var b_8: f32;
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
    var n_5: i32;
    var place_1: f32;
    var local_38: f32;
    var local_39: f32;
    var local_40: f32;
    var local_41: f32;
    var x_4: f32;
    var t_6: f32;
    var y_5: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_20: vec3<f32>;
    var light_2: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var angle_3: f32;
    var local_42: f32;
    var high_4: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_43: f32;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: f32;
    var local_44: f32;
    var open: bool;
    var local_45: f32;
    var param_190: vec3<f32>;
    var param_191: i32;
    var local_46: f32;
    var param_192: vec3<f32>;
    var param_193: i32;
    var param_194: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_47: f32;
    var local_48: f32;
    var after: f32;
    var local_49: f32;
    var thicker: f32;
    var local_50: f32;
    var param_195: f32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: f32;
    var param_199: f32;
    var local_51: f32;
    var indexable: array<f32, 5>;
    var param_200: i32;
    var param_201: f32;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var phi_4637_: bool;
    var phi_4872_: bool;
    var phi_5378_: bool;

    let _e428 = unnamed.localLights[1i];
    grid_1 = _e428;
    let _e431 = unnamed.localLights[2i];
    slices_1 = _e431;
    let _e435 = unnamed_1.fogData[3i][2u];
    g_5 = _e435;
    let _e439 = unnamed_1.fogData[3i][1u];
    k_4 = _e439;
    let _e441 = (*eye_6)[1u];
    let _e445 = unnamed_1.fogData[3i][0u];
    low_3 = (_e441 - _e445);
    let _e447 = low_3;
    if (_e447 > 0f) {
        let _e449 = k_4;
        let _e451 = low_3;
        let _e455 = k_4;
        local_31 = ((1f - exp((-(_e449) * _e451))) / _e455);
    } else {
        let _e457 = low_3;
        local_31 = _e457;
    }
    let _e458 = local_31;
    below_1 = _e458;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e462 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e462) / 2i)), 8i, 40i);
    let _e470 = unnamed.localLights[0i][0u];
    few = (_e470 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e472 = slice_1;
        let _e473 = few;
        if _e473 {
            local_32 = 1i;
        } else {
            let _e475 = grid_1[2u];
            local_32 = i32(_e475);
        }
        let _e477 = local_32;
        if (_e472 < _e477) {
            first_5 = 0i;
            let _e482 = unnamed.localLights[0i][0u];
            count_4 = i32(_e482);
            let _e484 = few;
            if !(_e484) {
                let _e486 = slice_1;
                let _e487 = (_e486 > 0i);
                phi_4637_ = _e487;
                if _e487 {
                    let _e489 = slices_1[0u];
                    let _e490 = slice_1;
                    let _e493 = slices_1[1u];
                    let _e497 = (*limit_3);
                    phi_4637_ = ((_e489 * exp((f32(_e490) / _e493))) > _e497);
                }
                let _e500 = phi_4637_;
                if _e500 {
                    break;
                }
                let _e501 = slice_1;
                let _e503 = grid_1[1u];
                let _e507 = (*tile_3)[1u];
                let _e510 = grid_1[0u];
                let _e514 = (*tile_3)[0u];
                cluster_1 = ((((_e501 * i32(_e503)) + _e507) * i32(_e510)) + _e514);
                let _e517 = grid_1[3u];
                let _e519 = cluster_1;
                param_164 = (i32(_e517) + (_e519 / 2i));
                let _e522 = lightTexel_u0028_i1_u003b((&param_164));
                ranges_1 = _e522;
                let _e523 = cluster_1;
                if ((_e523 & 1i) == 0i) {
                    let _e526 = ranges_1;
                    local_33 = _e526.xy;
                } else {
                    let _e528 = ranges_1;
                    local_33 = _e528.zw;
                }
                let _e530 = local_33;
                entry_1 = _e530;
                let _e532 = entry_1[0u];
                first_5 = i32(_e532);
                let _e535 = entry_1[1u];
                count_4 = i32(_e535);
            }
            m = 0i;
            loop {
                let _e537 = m;
                let _e538 = count_4;
                if (_e537 < _e538) {
                    let _e540 = first_5;
                    let _e541 = m;
                    item_1 = (_e540 + _e541);
                    let _e543 = few;
                    if _e543 {
                        let _e544 = item_1;
                        local_34 = _e544;
                    } else {
                        let _e546 = slices_1[2u];
                        let _e548 = item_1;
                        param_165 = (i32(_e546) + (_e548 / 4i));
                        let _e551 = lightTexel_u0028_i1_u003b((&param_165));
                        let _e552 = item_1;
                        let _e553 = (_e552 & 3i);
                        local_34 = i32(select(select(select(_e551[0i], _e551[1i], (1i == _e553)), _e551[2i], (2i == _e553)), _e551[3i], (3i == _e553)));
                    }
                    let _e569 = local_34;
                    i_7 = _e569;
                    let _e570 = i_7;
                    param_166 = (4i * _e570);
                    let _e572 = lightTexel_u0028_i1_u003b((&param_166));
                    source_1 = _e572;
                    let _e573 = (*eye_6);
                    let _e574 = source_1;
                    from_5 = (_e573 - _e574.xyz);
                    let _e577 = from_5;
                    let _e578 = (*ray_14);
                    middle_1 = -(dot(_e577, _e578));
                    let _e582 = source_1[3u];
                    let _e584 = source_1[3u];
                    r2_2 = (_e582 * _e584);
                    let _e586 = from_5;
                    let _e587 = from_5;
                    let _e589 = middle_1;
                    let _e590 = middle_1;
                    near2_ = max((dot(_e586, _e587) - (_e589 * _e590)), 0f);
                    let _e594 = near2_;
                    let _e595 = r2_2;
                    if (_e594 >= _e595) {
                        continue;
                    }
                    let _e597 = r2_2;
                    let _e598 = near2_;
                    reach_1 = sqrt((_e597 - _e598));
                    let _e601 = middle_1;
                    let _e602 = reach_1;
                    let _e605 = middle_1;
                    let _e606 = reach_1;
                    let _e608 = (*limit_3);
                    span_3 = vec2<f32>(max((_e601 - _e602), 0f), min((_e605 + _e606), _e608));
                    let _e612 = span_3[1u];
                    let _e614 = span_3[0u];
                    if (_e612 <= _e614) {
                        continue;
                    }
                    let _e616 = few;
                    if !(_e616) {
                        let _e619 = span_3[0u];
                        let _e621 = span_3[1u];
                        enter = mix(_e619, _e621, 0.001f);
                        let _e623 = enter;
                        let _e625 = slices_1[0u];
                        if (_e623 <= _e625) {
                            local_35 = 0i;
                        } else {
                            let _e627 = enter;
                            let _e629 = slices_1[0u];
                            let _e633 = slices_1[1u];
                            local_35 = i32(floor((log((_e627 / _e629)) * _e633)));
                        }
                        let _e637 = local_35;
                        home = _e637;
                        let _e638 = home;
                        let _e639 = slice_1;
                        if (_e638 != _e639) {
                            continue;
                        }
                    }
                    let _e641 = i_7;
                    param_167 = ((4i * _e641) + 3i);
                    let _e644 = lightTexel_u0028_i1_u003b((&param_167));
                    settings_1 = _e644;
                    let _e645 = i_7;
                    param_168 = ((4i * _e645) + 1i);
                    let _e648 = lightTexel_u0028_i1_u003b((&param_168));
                    intensity_1 = _e648;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e650 = settings_1[2u];
                    if (_e650 <= 0f) {
                        continue;
                    }
                    let _e653 = intensity_1[3u];
                    spot = (_e653 > 0.5f);
                    let _e656 = grid_1[3u];
                    let _e658 = i_7;
                    let _e662 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e656) + (3i * (_e658 - i32(_e662))));
                    let _e668 = intensity_1[3u];
                    if (abs((_e668 - 0.5f)) > 1f) {
                        let _e672 = moreAt;
                        param_169 = _e672;
                        let _e673 = lightTexel_u0028_i1_u003b((&param_169));
                        local_36 = _e673;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e674 = local_36;
                    more_2 = _e674;
                    let _e676 = more_2[1u];
                    own = _e676;
                    let _e677 = spot;
                    phi_4872_ = _e677;
                    if _e677 {
                        let _e679 = more_2[2u];
                        phi_4872_ = (_e679 > 0f);
                    }
                    let _e682 = phi_4872_;
                    area = _e682;
                    side_6 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e683 = spot;
                    if _e683 {
                        let _e684 = i_7;
                        param_170 = ((4i * _e684) + 2i);
                        let _e687 = lightTexel_u0028_i1_u003b((&param_170));
                        cone_1 = _e687;
                        let _e689 = cone_1[3u];
                        if (_e689 > 0f) {
                            let _e691 = span_3;
                            param_171 = _e691;
                            let _e692 = from_5;
                            param_172 = _e692;
                            let _e693 = (*ray_14);
                            param_173 = _e693;
                            let _e694 = cone_1;
                            param_174 = _e694.xyz;
                            let _e697 = cone_1[3u];
                            param_175 = _e697;
                            let _e698 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_171), (&param_172), (&param_173), (&param_174), (&param_175));
                            span_3 = _e698;
                        }
                        let _e700 = span_3[1u];
                        let _e702 = span_3[0u];
                        if (_e700 <= _e702) {
                            continue;
                        }
                    }
                    let _e704 = near2_;
                    h_3 = max(sqrt(_e704), 0.1f);
                    shift = 0f;
                    let _e707 = area;
                    if _e707 {
                        let _e708 = cone_1;
                        let _e710 = (*ray_14);
                        along_4 = dot(_e708.xyz, _e710);
                        let _e712 = cone_1;
                        let _e714 = from_5;
                        plane = -(dot(_e712.xyz, _e714));
                        let _e717 = along_4;
                        if (abs(_e717) < 0.00001f) {
                            let _e720 = plane;
                            if (_e720 > 0f) {
                                continue;
                            }
                        } else {
                            let _e722 = along_4;
                            if (_e722 > 0f) {
                                let _e725 = span_3[0u];
                                let _e726 = plane;
                                let _e727 = along_4;
                                span_3[0u] = max(_e725, (_e726 / _e727));
                            } else {
                                let _e732 = span_3[1u];
                                let _e733 = plane;
                                let _e734 = along_4;
                                span_3[1u] = min(_e732, (_e733 / _e734));
                            }
                        }
                        let _e739 = span_3[1u];
                        let _e741 = span_3[0u];
                        if (_e739 <= _e741) {
                            continue;
                        }
                        let _e743 = moreAt;
                        param_176 = (_e743 + 1i);
                        let _e745 = lightTexel_u0028_i1_u003b((&param_176));
                        side_6 = _e745.xyz;
                        let _e747 = moreAt;
                        param_177 = (_e747 + 2i);
                        let _e749 = lightTexel_u0028_i1_u003b((&param_177));
                        rise_3 = _e749.xyz;
                        let _e751 = from_5;
                        param_178 = _e751;
                        let _e752 = (*ray_14);
                        param_179 = _e752;
                        let _e753 = side_6;
                        param_180 = _e753;
                        let _e754 = rise_3;
                        param_181 = _e754;
                        let _e755 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181));
                        nearest = _e755;
                        let _e757 = nearest[0u];
                        let _e758 = middle_1;
                        shift = (_e757 - _e758);
                        let _e761 = nearest[0u];
                        middle_1 = _e761;
                        let _e763 = nearest[1u];
                        let _e764 = side_6;
                        let _e766 = rise_3;
                        h_3 = max(max(_e763, min(length(_e764), length(_e766))), 0.1f);
                    }
                    let _e772 = span_3[0u];
                    let _e773 = middle_1;
                    let _e775 = h_3;
                    a_13 = atan(((_e772 - _e773) / _e775));
                    let _e779 = span_3[1u];
                    let _e780 = middle_1;
                    let _e782 = h_3;
                    b_8 = atan(((_e779 - _e780) / _e782));
                    let _e785 = a_13;
                    let _e786 = b_8;
                    center_1 = tan((0.5f * (_e785 + _e786)));
                    let _e790 = b_8;
                    let _e791 = a_13;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e790 - _e791))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e799 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e799 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e802 = smoothTaps;
                    if (_e802 > 5i) {
                        let _e805 = span_3[0u];
                        let _e806 = middle_1;
                        let _e808 = h_3;
                        nearest_1 = asinh(((_e805 - _e806) / _e808));
                        let _e812 = span_3[1u];
                        let _e813 = middle_1;
                        let _e815 = h_3;
                        let _e818 = nearest_1;
                        reaches = (asinh(((_e812 - _e813) / _e815)) - _e818);
                    }
                    let _e821 = settings_1[1u];
                    if (_e821 > 0.5f) {
                        let _e823 = smoothTaps;
                        let _e824 = taps;
                        local_37 = (_e823 + _e824);
                    } else {
                        let _e826 = smoothTaps;
                        local_37 = _e826;
                    }
                    let _e827 = local_37;
                    last_1 = _e827;
                    n_5 = 0i;
                    loop {
                        let _e828 = n_5;
                        let _e829 = last_1;
                        if (_e828 < _e829) {
                            let _e831 = n_5;
                            if (_e831 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e833 = n_5;
                                if (_e833 == 0i) {
                                    let _e836 = sides[1u];
                                    local_39 = -(_e836);
                                } else {
                                    let _e838 = n_5;
                                    if (_e838 == 1i) {
                                        let _e841 = sides[0u];
                                        local_40 = -(_e841);
                                    } else {
                                        let _e843 = n_5;
                                        if (_e843 == 3i) {
                                            let _e846 = sides[0u];
                                            local_41 = _e846;
                                        } else {
                                            let _e848 = sides[1u];
                                            local_41 = _e848;
                                        }
                                        let _e849 = local_41;
                                        local_40 = _e849;
                                    }
                                    let _e850 = local_40;
                                    local_39 = _e850;
                                }
                                let _e851 = local_39;
                                local_38 = _e851;
                            }
                            let _e852 = local_38;
                            place_1 = _e852;
                            let _e853 = n_5;
                            let _e854 = smoothTaps;
                            if (_e853 >= _e854) {
                                let _e856 = b_8;
                                let _e857 = a_13;
                                let _e859 = n_5;
                                let _e860 = smoothTaps;
                                let _e863 = (*offset_2);
                                let _e865 = taps;
                                place_1 = tan(((_e856 - _e857) * (((f32((_e859 - _e860)) + _e863) / f32(_e865)) - 0.5f)));
                            }
                            let _e871 = h_3;
                            let _e872 = center_1;
                            let _e873 = place_1;
                            let _e876 = center_1;
                            let _e877 = place_1;
                            x_4 = ((_e871 * (_e872 + _e873)) / (1f - (_e876 * _e877)));
                            let _e881 = smoothTaps;
                            let _e883 = n_5;
                            let _e884 = smoothTaps;
                            if ((_e881 > 5i) && (_e883 < _e884)) {
                                let _e887 = h_3;
                                let _e888 = nearest_1;
                                let _e889 = reaches;
                                let _e890 = n_5;
                                let _e892 = (*offset_2);
                                let _e895 = smoothTaps;
                                x_4 = (_e887 * sinh((_e888 + ((_e889 * (f32(_e890) + _e892)) / f32(_e895)))));
                            }
                            let _e901 = middle_1;
                            let _e902 = x_4;
                            t_6 = (_e901 + _e902);
                            let _e904 = x_4;
                            let _e905 = shift;
                            y_5 = (_e904 + _e905);
                            let _e907 = near2_;
                            let _e908 = y_5;
                            let _e909 = y_5;
                            d2_3 = max((_e907 + (_e908 * _e909)), 0.00000001f);
                            let _e913 = d2_3;
                            let _e914 = r2_2;
                            ratio_2 = min((_e913 / _e914), 1f);
                            let _e917 = y_5;
                            let _e919 = d2_3;
                            cosine_1 = (-(_e917) * inverseSqrt(_e919));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e922 = (*eye_6);
                            let _e923 = (*ray_14);
                            let _e924 = t_6;
                            p_20 = (_e922 + (_e923 * _e924));
                            let _e927 = ratio_2;
                            let _e928 = ratio_2;
                            let _e931 = ratio_2;
                            let _e932 = ratio_2;
                            let _e936 = h_3;
                            let _e937 = h_3;
                            let _e939 = x_4;
                            let _e940 = x_4;
                            let _e944 = h_3;
                            let _e945 = d2_3;
                            light_2 = ((((1f - (_e927 * _e928)) * (1f - (_e931 * _e932))) * ((_e936 * _e937) + (_e939 * _e940))) / (_e944 * max(_e945, 0.01f)));
                            let _e949 = own;
                            if (_e949 != 0f) {
                                let _e951 = d2_3;
                                let _e953 = own;
                                let _e955 = light_2;
                                light_2 = (_e955 * pow(max(_e951, 0.0001f), _e953));
                            }
                            let _e957 = area;
                            if _e957 {
                                let _e958 = p_20;
                                let _e959 = source_1;
                                param_182 = (_e958 - _e959.xyz);
                                let _e962 = cone_1;
                                param_183 = _e962.xyz;
                                let _e964 = side_6;
                                param_184 = _e964;
                                let _e965 = rise_3;
                                param_185 = _e965;
                                let _e967 = more_2[2u];
                                param_186 = _e967;
                                let _e968 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_182), (&param_183), (&param_184), (&param_185), (&param_186));
                                glow_2 = _e968;
                                let _e969 = d2_3;
                                let _e972 = glow_2[3u];
                                let _e974 = light_2;
                                light_2 = (_e974 * (max(_e969, 0.01f) * _e972));
                            } else {
                                let _e976 = spot;
                                if _e976 {
                                    let _e977 = cone_1;
                                    let _e979 = p_20;
                                    let _e980 = source_1;
                                    let _e984 = d2_3;
                                    angle_3 = (dot(_e977.xyz, (_e979 - _e980.xyz)) * inverseSqrt(_e984));
                                    let _e988 = settings_1[0u];
                                    let _e990 = cone_1[3u];
                                    if (_e988 > _e990) {
                                        let _e993 = cone_1[3u];
                                        let _e995 = settings_1[0u];
                                        let _e996 = angle_3;
                                        local_42 = smoothstep(_e993, _e995, _e996);
                                    } else {
                                        let _e999 = cone_1[3u];
                                        let _e1000 = angle_3;
                                        local_42 = step(_e999, _e1000);
                                    }
                                    let _e1002 = local_42;
                                    let _e1003 = light_2;
                                    light_2 = (_e1003 * _e1002);
                                }
                            }
                            let _e1006 = p_20[1u];
                            let _e1010 = unnamed_1.fogData[3i][0u];
                            high_4 = (_e1006 - _e1010);
                            let _e1012 = k_4;
                            let _e1014 = high_4;
                            thin = exp((-(_e1012) * max(_e1014, 0f)));
                            let _e1021 = unnamed_1.fogData[2i][3u];
                            let _e1022 = thin;
                            fog = (_e1021 * _e1022);
                            let _e1024 = high_4;
                            let _e1025 = low_3;
                            let _e1028 = k_4;
                            if ((abs((_e1024 - _e1025)) * _e1028) < 0.01f) {
                                let _e1031 = (*eye_6);
                                param_187 = _e1031;
                                let _e1032 = (*ray_14);
                                param_188 = _e1032;
                                let _e1033 = t_6;
                                param_189 = _e1033;
                                let _e1034 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_187), (&param_188), (&param_189));
                                local_43 = _e1034;
                            } else {
                                let _e1038 = unnamed_1.fogData[2i][3u];
                                let _e1039 = high_4;
                                if (_e1039 > 0f) {
                                    let _e1041 = thin;
                                    let _e1043 = k_4;
                                    local_44 = ((1f - _e1041) / _e1043);
                                } else {
                                    let _e1045 = high_4;
                                    local_44 = _e1045;
                                }
                                let _e1046 = local_44;
                                let _e1047 = below_1;
                                let _e1051 = (*ray_14)[1u];
                                local_43 = ((_e1038 * (_e1046 - _e1047)) / _e1051);
                            }
                            let _e1053 = local_43;
                            depth_3 = _e1053;
                            let _e1054 = t_6;
                            let _e1056 = (*cover_3)[0u];
                            let _e1057 = (_e1054 < _e1056);
                            phi_5378_ = _e1057;
                            if !(_e1057) {
                                let _e1059 = t_6;
                                let _e1061 = (*cover_3)[1u];
                                phi_5378_ = (_e1059 > _e1061);
                            }
                            let _e1064 = phi_5378_;
                            open = _e1064;
                            let _e1065 = (*rainHaze);
                            if (_e1065 > 0f) {
                                let _e1067 = open;
                                if _e1067 {
                                    let _e1068 = (*rainHaze);
                                    local_45 = _e1068;
                                } else {
                                    let _e1069 = (*rainHaze);
                                    let _e1070 = p_20;
                                    param_190 = _e1070;
                                    param_191 = 0i;
                                    let _e1071 = airCover_u0028_vf3_u003b_i1_u003b((&param_190), (&param_191));
                                    local_45 = (_e1069 * (1f - _e1071));
                                }
                                let _e1074 = local_45;
                                let _e1075 = fog;
                                fog = (_e1075 + _e1074);
                            }
                            let _e1077 = (*snowHaze);
                            if (_e1077 > 0f) {
                                let _e1079 = open;
                                if _e1079 {
                                    let _e1080 = (*snowHaze);
                                    local_46 = _e1080;
                                } else {
                                    let _e1081 = (*snowHaze);
                                    let _e1082 = p_20;
                                    param_192 = _e1082;
                                    param_193 = 1i;
                                    let _e1083 = airCover_u0028_vf3_u003b_i1_u003b((&param_192), (&param_193));
                                    local_46 = (_e1081 * (1f - _e1083));
                                }
                                let _e1086 = local_46;
                                let _e1087 = fog;
                                fog = (_e1087 + _e1086);
                            }
                            let _e1089 = p_20;
                            param_194 = _e1089;
                            let _e1090 = mistDensity_u0028_vf3_u003b((&param_194));
                            let _e1091 = fog;
                            fog = (_e1091 + _e1090);
                            let _e1093 = t_6;
                            let _e1095 = (*limit_3);
                            eighth = clamp(((8f * _e1093) / _e1095), 0f, 7.999f);
                            let _e1098 = eighth;
                            part_2 = i32(_e1098);
                            let _e1100 = part_2;
                            if (_e1100 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1102 = part_2;
                                if (_e1102 <= 4i) {
                                    let _e1104 = part_2;
                                    let _e1107 = (*early)[(_e1104 - 1i)];
                                    local_48 = _e1107;
                                } else {
                                    let _e1108 = part_2;
                                    let _e1111 = (*late)[(_e1108 - 5i)];
                                    local_48 = _e1111;
                                }
                                let _e1112 = local_48;
                                local_47 = _e1112;
                            }
                            let _e1113 = local_47;
                            before_1 = _e1113;
                            let _e1114 = part_2;
                            if (_e1114 < 4i) {
                                let _e1116 = part_2;
                                let _e1118 = (*early)[_e1116];
                                local_49 = _e1118;
                            } else {
                                let _e1119 = part_2;
                                let _e1122 = (*late)[(_e1119 - 4i)];
                                local_49 = _e1122;
                            }
                            let _e1123 = local_49;
                            after = _e1123;
                            let _e1124 = before_1;
                            let _e1125 = after;
                            let _e1126 = eighth;
                            thicker = mix(_e1124, _e1125, fract(_e1126));
                            let _e1129 = fog;
                            let _e1130 = depth_3;
                            let _e1132 = thicker;
                            let _e1136 = area;
                            if _e1136 {
                                let _e1137 = g_5;
                                param_195 = _e1137;
                                let _e1138 = (*ray_14);
                                param_196 = _e1138;
                                let _e1139 = glow_2;
                                param_197 = _e1139.xyz;
                                let _e1141 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_195), (&param_196), (&param_197));
                                local_50 = _e1141;
                            } else {
                                let _e1142 = g_5;
                                param_198 = _e1142;
                                let _e1143 = cosine_1;
                                param_199 = _e1143;
                                let _e1144 = phase_u0028_f1_u003b_f1_u003b((&param_198), (&param_199));
                                local_50 = _e1144;
                            }
                            let _e1145 = local_50;
                            let _e1147 = light_2;
                            light_2 = (_e1147 * ((_e1129 * exp((-(_e1130) - _e1132))) * _e1145));
                            let _e1149 = n_5;
                            let _e1150 = smoothTaps;
                            if (_e1149 < _e1150) {
                                let _e1152 = smoothTaps;
                                if (_e1152 > 5i) {
                                    let _e1154 = light_2;
                                    let _e1156 = h_3;
                                    let _e1158 = h_3;
                                    let _e1159 = h_3;
                                    let _e1161 = x_4;
                                    let _e1162 = x_4;
                                    let _e1167 = reaches;
                                    let _e1169 = smoothTaps;
                                    let _e1171 = b_8;
                                    let _e1172 = a_13;
                                    local_51 = (((((2f * _e1154) * _e1156) * inverseSqrt(((_e1158 * _e1159) + (_e1161 * _e1162)))) * _e1167) / (f32(_e1169) * (_e1171 - _e1172)));
                                } else {
                                    let _e1176 = n_5;
                                    indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                    let _e1178 = indexable[_e1176];
                                    let _e1179 = light_2;
                                    local_51 = (_e1178 * _e1179);
                                }
                                let _e1181 = local_51;
                                let _e1182 = total;
                                total = (_e1182 + _e1181);
                            } else {
                                let _e1184 = light_2;
                                if (_e1184 > 0f) {
                                    let _e1186 = light_2;
                                    let _e1187 = whole;
                                    whole = (_e1187 + _e1186);
                                    let _e1189 = light_2;
                                    let _e1190 = i_7;
                                    param_200 = _e1190;
                                    let _e1192 = settings_1[1u];
                                    param_201 = _e1192;
                                    let _e1194 = intensity_1[3u];
                                    param_202 = _e1194;
                                    let _e1195 = source_1;
                                    param_203 = _e1195.xyz;
                                    let _e1197 = p_20;
                                    param_204 = _e1197;
                                    let _e1198 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_200), (&param_201), (&param_202), (&param_203), (&param_204));
                                    let _e1200 = lit_3;
                                    lit_3 = (_e1200 + (_e1189 * _e1198));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1202 = n_5;
                            n_5 = (_e1202 + 1i);
                        }
                    }
                    let _e1204 = whole;
                    if (_e1204 > 0f) {
                        let _e1206 = lit_3;
                        let _e1207 = whole;
                        let _e1209 = total;
                        total = (_e1209 * (_e1206 / _e1207));
                    }
                    let _e1211 = intensity_1;
                    let _e1214 = settings_1[2u];
                    let _e1216 = total;
                    let _e1219 = b_8;
                    let _e1220 = a_13;
                    let _e1223 = sum_2;
                    sum_2 = (_e1223 + ((((_e1211.xyz * _e1214) * _e1216) * 0.5f) * (_e1219 - _e1220)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1225 = m;
                    m = (_e1225 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1227 = slice_1;
            slice_1 = (_e1227 + 1i);
        }
    }
    let _e1232 = unnamed_1.fogData[4i][1u];
    let _e1235 = unnamed_1.fogData[2i];
    let _e1238 = sum_2;
    return ((_e1235.xyz * _e1232) * _e1238);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_5: i32;
    var slant_1: vec2<f32>;
    var span_4: vec2<f32>;
    var i_8: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_4: f32;
    var edge_3: f32;
    var wider: f32;
    var q_10: vec2<f32>;
    var turn_2: vec2<f32>;
    var at_11: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_52: vec2<f32>;
    var k_5: i32;
    var local_53: vec2<f32>;

    let _e301 = unnamed.rainMap[2i][2u];
    let _e305 = unnamed.rainMap[2i][3u];
    if ((_e301 + _e305) > 0.5f) {
        let _e308 = (*limit_4);
        return vec2<f32>(0f, _e308);
    }
    let _e313 = unnamed.weatherData[1i][3u];
    count_5 = i32(_e313);
    let _e317 = unnamed.weatherData[2i];
    let _e322 = unnamed.weatherData[3i][3u];
    slant_1 = (_e317.xy / vec2(max(_e322, 0.001f)));
    let _e326 = (*limit_4);
    span_4 = vec2<f32>(_e326, 0f);
    i_8 = 0i;
    loop {
        let _e328 = i_8;
        if (_e328 < 8i) {
            let _e330 = i_8;
            let _e331 = count_5;
            if (_e330 >= _e331) {
                break;
            }
            let _e333 = i_8;
            let _e338 = unnamed.weatherData[(4i + (2i * _e333))];
            lo_2 = _e338.xyz;
            let _e340 = i_8;
            let _e345 = unnamed.weatherData[(5i + (2i * _e340))];
            hi_2 = _e345.xyz;
            let _e348 = lo_2[1u];
            let _e350 = (*eye_7)[1u];
            h_4 = (_e348 - _e350);
            let _e352 = h_4;
            edge_3 = (0.081f + (0.03f * _e352));
            let _e356 = (*ray_15)[1u];
            wider = (-0.03f * _e356);
            let _e358 = (*eye_7);
            let _e360 = slant_1;
            let _e361 = h_4;
            q_10 = (_e358.xz - (_e360 * _e361));
            let _e364 = (*ray_15);
            let _e366 = slant_1;
            let _e368 = (*ray_15)[1u];
            turn_2 = (_e364.xz + (_e366 * _e368));
            let _e371 = q_10;
            let _e372 = lo_2;
            let _e374 = (_e371 - _e372.xz);
            let _e375 = hi_2;
            let _e377 = q_10;
            let _e378 = (_e375.xz - _e377);
            let _e384 = edge_3;
            at_11 = (vec4<f32>(_e374.x, _e374.y, _e378.x, _e378.y) + vec4(_e384));
            let _e387 = turn_2;
            let _e388 = turn_2;
            let _e389 = -(_e388);
            let _e395 = wider;
            by = (vec4<f32>(_e387.x, _e387.y, _e389.x, _e389.y) + vec4(_e395));
            let _e398 = (*limit_4);
            part_3 = vec2<f32>(0f, _e398);
            let _e401 = (*ray_15)[1u];
            if (abs(_e401) > 0.000001f) {
                let _e405 = (*ray_15)[1u];
                if (_e405 > 0f) {
                    let _e407 = (*limit_4);
                    let _e408 = h_4;
                    let _e410 = (*ray_15)[1u];
                    local_52 = vec2<f32>(0f, min(_e407, (_e408 / _e410)));
                } else {
                    let _e414 = h_4;
                    let _e416 = (*ray_15)[1u];
                    let _e419 = (*limit_4);
                    local_52 = vec2<f32>(max(0f, (_e414 / _e416)), _e419);
                }
                let _e421 = local_52;
                part_3 = _e421;
            } else {
                let _e422 = h_4;
                if (_e422 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e424 = k_5;
                if (_e424 < 4i) {
                    let _e426 = k_5;
                    let _e428 = by[_e426];
                    if (abs(_e428) > 0.000001f) {
                        let _e431 = k_5;
                        let _e433 = by[_e431];
                        if (_e433 > 0f) {
                            let _e436 = part_3[0u];
                            let _e437 = k_5;
                            let _e439 = at_11[_e437];
                            let _e441 = k_5;
                            let _e443 = by[_e441];
                            let _e447 = part_3[1u];
                            local_53 = vec2<f32>(max(_e436, (-(_e439) / _e443)), _e447);
                        } else {
                            let _e450 = part_3[0u];
                            let _e452 = part_3[1u];
                            let _e453 = k_5;
                            let _e455 = at_11[_e453];
                            let _e457 = k_5;
                            let _e459 = by[_e457];
                            local_53 = vec2<f32>(_e450, min(_e452, (-(_e455) / _e459)));
                        }
                        let _e463 = local_53;
                        part_3 = _e463;
                    } else {
                        let _e464 = k_5;
                        let _e466 = at_11[_e464];
                        if (_e466 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e469 = k_5;
                    k_5 = (_e469 + 1i);
                }
            }
            let _e472 = part_3[1u];
            let _e474 = part_3[0u];
            if (_e472 > _e474) {
                let _e477 = span_4[0u];
                let _e479 = part_3[0u];
                let _e482 = span_4[1u];
                let _e484 = part_3[1u];
                span_4 = vec2<f32>(min(_e477, _e479), max(_e482, _e484));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e487 = i_8;
            i_8 = (_e487 + 1i);
        }
    }
    let _e489 = span_4;
    return _e489;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_54: f32;
    var param_205: f32;
    var param_206: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_4: vec2<f32>;
    var local_55: vec2<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: f32;
    var haze: f32;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var param_216: f32;
    var param_217: vec2<i32>;
    var param_218: f32;
    var param_219: f32;
    var param_220: vec2<f32>;
    var param_221: vec4<f32>;
    var param_222: vec4<f32>;
    var span_5: vec2<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_56: f32;
    var enter_1: f32;
    var local_57: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_58: f32;
    var p_21: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_59: f32;
    var param_227: vec3<f32>;
    var param_228: i32;
    var local_60: f32;
    var param_229: vec3<f32>;
    var param_230: i32;
    var param_231: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_232: i32;
    var param_233: vec3<f32>;
    var param_234: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_61: f32;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec4<f32>;
    var param_240: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: f32;
    var param_243: vec2<i32>;
    var param_244: vec3<f32>;
    var param_245: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: f32;
    var param_249: f32;
    var param_250: vec2<i32>;
    var param_251: f32;
    var param_252: f32;
    var param_253: vec2<f32>;
    var param_254: vec4<f32>;
    var param_255: vec4<f32>;
    var phi_5640_: bool;
    var phi_5672_: bool;
    var phi_5690_: bool;
    var phi_5705_: bool;
    var phi_5735_: bool;
    var phi_5743_: bool;
    var phi_5998_: bool;
    var phi_6163_: bool;

    let _e391 = unnamed_1.fogData[0i][3u];
    time_3 = _e391;
    let _e395 = unnamed_1.fogData[3i][2u];
    g_6 = _e395;
    let _e399 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e399);
    let _e404 = unnamed_1.fogData[6i][1u];
    let _e405 = (_e404 > 0f);
    phi_5640_ = _e405;
    if _e405 {
        let _e409 = unnamed_1.fogData[7i][3u];
        phi_5640_ = (_e409 > 0f);
    }
    let _e412 = phi_5640_;
    clouds_2 = _e412;
    let _e413 = (*l_4);
    let _e414 = (*l_4);
    if (dot(_e413, _e414) > 0f) {
        let _e420 = unnamed_1.fogData[4i][0u];
        local_54 = _e420;
    } else {
        local_54 = 0f;
    }
    let _e421 = local_54;
    let _e423 = (*ray_16);
    let _e424 = (*l_4);
    let _e426 = g_6;
    param_205 = _e426;
    param_206 = dot(_e423, _e424);
    let _e427 = phase_u0028_f1_u003b_f1_u003b((&param_205), (&param_206));
    sunPhase = ((3.1415927f * _e421) * _e427);
    let _e429 = sunPhase;
    let _e430 = (_e429 > 0f);
    phi_5672_ = _e430;
    if _e430 {
        let _e433 = unnamed_1.fogData[48i];
        phi_5672_ = any((_e433.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e438 = phi_5672_;
    sunlit = _e438;
    let _e442 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e442);
    let _e447 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e447);
    let _e452 = unnamed_1.fogData[4i][1u];
    let _e453 = (_e452 > 0f);
    phi_5690_ = _e453;
    if _e453 {
        let _e457 = unnamed.localLights[0i][0u];
        phi_5690_ = (_e457 > 0.5f);
    }
    let _e460 = phi_5690_;
    lamps = _e460;
    let _e461 = lamps;
    phi_5705_ = _e461;
    if _e461 {
        let _e465 = unnamed_1.fogData[2i][3u];
        let _e466 = rainHaze_1;
        let _e468 = snowHaze_1;
        let _e473 = unnamed_1.fogData[54i][2u];
        phi_5705_ = ((((_e465 + _e466) + _e468) + _e473) > 0f);
    }
    let _e477 = phi_5705_;
    halos = _e477;
    let _e478 = rainHaze_1;
    let _e479 = snowHaze_1;
    if ((_e478 + _e479) > 0f) {
        let _e482 = (*eye_8);
        param_207 = _e482;
        let _e483 = (*ray_16);
        param_208 = _e483;
        let _e484 = (*limit_5);
        param_209 = _e484;
        let _e485 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_207), (&param_208), (&param_209));
        local_55 = _e485;
    } else {
        let _e486 = (*limit_5);
        local_55 = vec2<f32>(_e486, 0f);
    }
    let _e488 = local_55;
    cover_4 = _e488;
    let _e489 = sunlit;
    let _e491 = volumes_1;
    let _e493 = (!(_e489) && (_e491 == 0i));
    phi_5735_ = _e493;
    if _e493 {
        let _e497 = unnamed_1.fogData[54i][2u];
        phi_5735_ = (_e497 <= 0f);
    }
    let _e500 = phi_5735_;
    phi_5743_ = _e500;
    if _e500 {
        let _e502 = cover_4[1u];
        let _e504 = cover_4[0u];
        phi_5743_ = (_e502 <= _e504);
    }
    let _e507 = phi_5743_;
    if _e507 {
        let _e508 = rainHaze_1;
        let _e509 = snowHaze_1;
        haze = (_e508 + _e509);
        let _e511 = (*eye_8);
        param_210 = _e511;
        let _e512 = (*ray_16);
        param_211 = _e512;
        let _e513 = (*limit_5);
        param_212 = _e513;
        let _e514 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
        let _e516 = haze;
        let _e517 = (*limit_5);
        (*transmittance) = exp((-(_e514) - (_e516 * _e517)));
        let _e523 = unnamed_1.fogData[2i];
        let _e527 = unnamed_1.fogData[5i];
        let _e530 = (*transmittance);
        (*scattered_1) = ((_e523.xyz * _e527.xyz) * (1f - _e530));
        let _e533 = halos;
        if _e533 {
            let _e534 = haze;
            let _e535 = (*limit_5);
            let _e538 = haze;
            let _e539 = (*limit_5);
            let _e542 = (*eye_8);
            param_213 = _e542;
            let _e543 = (*ray_16);
            param_214 = _e543;
            let _e544 = (*limit_5);
            param_215 = _e544;
            let _e545 = (*offset_3);
            param_216 = _e545;
            let _e546 = (*tile_4);
            param_217 = _e546;
            let _e547 = rainHaze_1;
            param_218 = _e547;
            let _e548 = snowHaze_1;
            param_219 = _e548;
            let _e549 = cover_4;
            param_220 = _e549;
            param_221 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e534 * _e535));
            param_222 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e538 * _e539));
            let _e550 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222));
            let _e551 = (*scattered_1);
            (*scattered_1) = (_e551 + _e550);
        }
        return;
    }
    let _e553 = (*eye_8);
    param_223 = _e553;
    let _e554 = (*ray_16);
    param_224 = _e554;
    let _e555 = (*limit_5);
    param_225 = _e555;
    let _e556 = volumes_1;
    param_226 = _e556;
    let _e557 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_223), (&param_224), (&param_225), (&param_226));
    span_5 = _e557;
    let _e558 = (*limit_5);
    let _e559 = (*steps_1);
    even_1 = (_e558 / f32(_e559));
    let _e563 = span_5[1u];
    let _e565 = span_5[0u];
    crossed = max((_e563 - _e565), 0f);
    let _e568 = crossed;
    let _e569 = (*limit_5);
    let _e573 = crossed;
    let _e575 = crossed;
    let _e576 = even_1;
    extra = (((0.5f * (1f - (_e568 / _e569))) * _e573) / (_e575 + _e576));
    let _e579 = extra;
    let _e581 = (*limit_5);
    sparse = ((1f - _e579) / _e581);
    let _e583 = crossed;
    if (_e583 > 0f) {
        let _e585 = sparse;
        let _e586 = extra;
        let _e587 = crossed;
        local_56 = (_e585 + (_e586 / _e587));
    } else {
        let _e590 = sparse;
        local_56 = _e590;
    }
    let _e591 = local_56;
    dense = _e591;
    let _e592 = crossed;
    if (_e592 > 0f) {
        let _e595 = span_5[0u];
        let _e596 = sparse;
        local_57 = (_e595 * _e596);
    } else {
        local_57 = 2f;
    }
    let _e598 = local_57;
    enter_1 = _e598;
    let _e599 = enter_1;
    let _e600 = crossed;
    let _e601 = dense;
    leave = (_e599 + (_e600 * _e601));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e604 = k_6;
        if (_e604 < 256i) {
            let _e606 = k_6;
            let _e607 = (*steps_1);
            if (_e606 >= _e607) {
                break;
            }
            let _e609 = k_6;
            let _e611 = (*offset_3);
            let _e613 = (*steps_1);
            share_3 = ((f32(_e609) + _e611) / f32(_e613));
            let _e616 = share_3;
            let _e617 = sparse;
            t_7 = (_e616 / _e617);
            let _e619 = even_1;
            dt_1 = _e619;
            let _e620 = extra;
            if (_e620 > 0f) {
                let _e622 = share_3;
                let _e623 = enter_1;
                let _e625 = share_3;
                let _e626 = leave;
                within = ((_e622 >= _e623) && (_e625 < _e626));
                let _e629 = share_3;
                let _e630 = enter_1;
                if (_e629 >= _e630) {
                    let _e632 = within;
                    if _e632 {
                        let _e634 = span_5[0u];
                        let _e635 = share_3;
                        let _e636 = enter_1;
                        let _e638 = dense;
                        local_58 = (_e634 + ((_e635 - _e636) / _e638));
                    } else {
                        let _e642 = span_5[1u];
                        let _e643 = share_3;
                        let _e644 = leave;
                        let _e646 = sparse;
                        local_58 = (_e642 + ((_e643 - _e644) / _e646));
                    }
                    let _e649 = local_58;
                    t_7 = _e649;
                }
                let _e650 = (*steps_1);
                let _e652 = within;
                let _e653 = dense;
                let _e654 = sparse;
                dt_1 = (1f / (f32(_e650) * select(_e654, _e653, _e652)));
            }
            let _e658 = (*eye_8);
            let _e659 = (*ray_16);
            let _e660 = t_7;
            p_21 = (_e658 + (_e659 * _e660));
            let _e666 = unnamed_1.fogData[2i][3u];
            let _e670 = unnamed_1.fogData[3i][1u];
            let _e673 = p_21[1u];
            let _e677 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e666 * exp((-(_e670) * max((_e673 - _e677), 0f))));
            let _e683 = fog_1;
            base = _e683;
            let _e684 = t_7;
            let _e686 = cover_4[0u];
            let _e687 = (_e684 < _e686);
            phi_5998_ = _e687;
            if !(_e687) {
                let _e689 = t_7;
                let _e691 = cover_4[1u];
                phi_5998_ = (_e689 > _e691);
            }
            let _e694 = phi_5998_;
            open_1 = _e694;
            let _e695 = rainHaze_1;
            if (_e695 > 0f) {
                let _e697 = open_1;
                if _e697 {
                    let _e698 = rainHaze_1;
                    local_59 = _e698;
                } else {
                    let _e699 = rainHaze_1;
                    let _e700 = p_21;
                    param_227 = _e700;
                    param_228 = 0i;
                    let _e701 = airCover_u0028_vf3_u003b_i1_u003b((&param_227), (&param_228));
                    local_59 = (_e699 * (1f - _e701));
                }
                let _e704 = local_59;
                let _e705 = fog_1;
                fog_1 = (_e705 + _e704);
            }
            let _e707 = snowHaze_1;
            if (_e707 > 0f) {
                let _e709 = open_1;
                if _e709 {
                    let _e710 = snowHaze_1;
                    local_60 = _e710;
                } else {
                    let _e711 = snowHaze_1;
                    let _e712 = p_21;
                    param_229 = _e712;
                    param_230 = 1i;
                    let _e713 = airCover_u0028_vf3_u003b_i1_u003b((&param_229), (&param_230));
                    local_60 = (_e711 * (1f - _e713));
                }
                let _e716 = local_60;
                let _e717 = fog_1;
                fog_1 = (_e717 + _e716);
            }
            let _e719 = p_21;
            param_231 = _e719;
            let _e720 = mistDensity_u0028_vf3_u003b((&param_231));
            let _e721 = fog_1;
            fog_1 = (_e721 + _e720);
            let _e723 = fog_1;
            extinction = _e723;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e724 = v_5;
                if (_e724 < 8i) {
                    let _e726 = v_5;
                    let _e727 = volumes_1;
                    if (_e726 >= _e727) {
                        break;
                    }
                    let _e729 = v_5;
                    param_232 = _e729;
                    let _e730 = p_21;
                    param_233 = _e730;
                    let _e731 = time_3;
                    param_234 = _e731;
                    let _e732 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_232), (&param_233), (&param_234));
                    density_4 = _e732;
                    let _e733 = density_4;
                    if (_e733 <= 0f) {
                        continue;
                    }
                    let _e735 = v_5;
                    let _e741 = unnamed_1.fogData[((8i + (5i * _e735)) + 1i)];
                    material = _e741;
                    let _e742 = density_4;
                    let _e743 = extinction;
                    extinction = (_e743 + _e742);
                    let _e745 = material;
                    let _e747 = density_4;
                    let _e749 = smoke;
                    smoke = (_e749 + (_e745.xyz * _e747));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e751 = v_5;
                    v_5 = (_e751 + 1i);
                }
            }
            let _e753 = extinction;
            if (_e753 <= 0.0000001f) {
                continue;
            }
            let _e755 = sunlit;
            if _e755 {
                let _e756 = p_21;
                param_235 = _e756;
                let _e757 = sunShadow_u0028_vf3_u003b((&param_235));
                local_61 = _e757;
            } else {
                local_61 = 0f;
            }
            let _e758 = local_61;
            sun_2 = _e758;
            let _e759 = sun_2;
            if (_e759 > 0f) {
                let _e761 = p_21;
                param_236 = _e761;
                let _e762 = smokeSun_u0028_vf3_u003b((&param_236));
                let _e763 = sun_2;
                sun_2 = (_e763 * _e762);
            }
            let _e765 = clouds_2;
            let _e766 = sun_2;
            if (_e765 && (_e766 > 0f)) {
                let _e769 = p_21;
                param_237 = _e769;
                let _e770 = (*l_4);
                param_238 = _e770;
                let _e772 = unnamed.cloudLayer;
                param_239 = _e772;
                let _e774 = unnamed.cloudMap;
                param_240 = _e774;
                let _e775 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_237), (&param_238), (&param_239), (&param_240));
                let _e776 = sun_2;
                sun_2 = (_e776 * _e775);
            }
            let _e778 = sunPhase;
            let _e779 = sun_2;
            let _e783 = unnamed_1.fogData[48i];
            let _e788 = unnamed_1.fogData[5i];
            light_3 = ((_e783.xyz * (_e778 * _e779)) + _e788.xyz);
            let _e793 = unnamed_1.fogData[2i];
            let _e795 = fog_1;
            let _e797 = smoke;
            let _e799 = light_3;
            source_2 = (((_e793.xyz * _e795) + _e797) * _e799);
            let _e801 = lamps;
            phi_6163_ = _e801;
            if _e801 {
                let _e802 = smoke;
                phi_6163_ = any((_e802 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e806 = phi_6163_;
            if _e806 {
                let _e807 = smoke;
                let _e811 = unnamed_1.fogData[4i][1u];
                let _e813 = p_21;
                param_241 = _e813;
                let _e814 = t_7;
                param_242 = _e814;
                let _e815 = (*tile_4);
                param_243 = _e815;
                let _e816 = (*ray_16);
                param_244 = _e816;
                let _e817 = g_6;
                param_245 = _e817;
                let _e818 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
                let _e820 = source_2;
                source_2 = (_e820 + ((_e807 * _e811) * _e818));
            }
            let _e822 = extinction;
            let _e824 = dt_1;
            fade = exp((-(_e822) * _e824));
            let _e827 = (*transmittance);
            let _e828 = source_2;
            let _e830 = fade;
            let _e833 = extinction;
            let _e836 = (*scattered_1);
            (*scattered_1) = (_e836 + (((_e828 * _e827) * (1f - _e830)) / vec3(_e833)));
            let _e838 = fade;
            let _e839 = (*transmittance);
            (*transmittance) = (_e839 * _e838);
            let _e841 = extinction;
            let _e842 = base;
            let _e844 = dt_1;
            let _e846 = thicker_1;
            thicker_1 = (_e846 + ((_e841 - _e842) * _e844));
            let _e848 = t_7;
            let _e849 = dt_1;
            passed = vec4((_e848 + (0.5f * _e849)));
            let _e853 = early_1;
            let _e854 = thicker_1;
            let _e856 = (*limit_5);
            let _e858 = passed;
            early_1 = select(_e853, vec4(_e854), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e856) >= _e858));
            let _e861 = late_1;
            let _e862 = thicker_1;
            let _e864 = (*limit_5);
            let _e866 = passed;
            late_1 = select(_e861, vec4(_e862), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e864) >= _e866));
            continue;
        } else {
            break;
        }
        continuing {
            let _e869 = k_6;
            k_6 = (_e869 + 1i);
        }
    }
    let _e871 = halos;
    if _e871 {
        let _e872 = (*eye_8);
        param_246 = _e872;
        let _e873 = (*ray_16);
        param_247 = _e873;
        let _e874 = (*limit_5);
        param_248 = _e874;
        let _e875 = (*offset_3);
        param_249 = _e875;
        let _e876 = (*tile_4);
        param_250 = _e876;
        let _e877 = rainHaze_1;
        param_251 = _e877;
        let _e878 = snowHaze_1;
        param_252 = _e878;
        let _e879 = cover_4;
        param_253 = _e879;
        let _e880 = early_1;
        param_254 = _e880;
        let _e881 = late_1;
        param_255 = _e881;
        let _e882 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251), (&param_252), (&param_253), (&param_254), (&param_255));
        let _e883 = (*scattered_1);
        (*scattered_1) = (_e883 + _e882);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_14: vec2<f32>;
    var param_256: i32;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: f32;
    var b_9: vec2<f32>;
    var param_260: i32;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: f32;
    var phi_6406_: bool;
    var phi_6423_: bool;

    let _e297 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e297);
    v_6 = 0i;
    loop {
        let _e299 = v_6;
        if (_e299 < 8i) {
            let _e301 = v_6;
            let _e302 = volumes_2;
            if (_e301 >= _e302) {
                break;
            }
            let _e304 = v_6;
            let _e311 = unnamed_1.fogData[((8i + (5i * _e304)) + 4i)][0u];
            if (_e311 <= 0f) {
                continue;
            }
            let _e313 = v_6;
            param_256 = _e313;
            let _e314 = (*eye_9);
            param_257 = _e314;
            let _e315 = (*ray_17);
            param_258 = _e315;
            let _e316 = (*limit_6);
            param_259 = _e316;
            let _e317 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259));
            a_14 = _e317;
            let _e318 = v_6;
            param_260 = _e318;
            let _e319 = (*eye_9);
            param_261 = _e319;
            let _e320 = (*other_1);
            param_262 = _e320.xyz;
            let _e323 = (*other_1)[3u];
            param_263 = _e323;
            let _e324 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_260), (&param_261), (&param_262), (&param_263));
            b_9 = _e324;
            let _e326 = a_14[1u];
            let _e328 = a_14[0u];
            let _e329 = (_e326 <= _e328);
            phi_6406_ = _e329;
            if _e329 {
                let _e331 = b_9[1u];
                let _e333 = b_9[0u];
                phi_6406_ = (_e331 <= _e333);
            }
            let _e336 = phi_6406_;
            if _e336 {
                continue;
            }
            let _e338 = a_14[1u];
            let _e340 = a_14[0u];
            let _e341 = (_e338 <= _e340);
            phi_6423_ = _e341;
            if !(_e341) {
                let _e344 = b_9[1u];
                let _e346 = b_9[0u];
                phi_6423_ = (_e344 <= _e346);
            }
            let _e349 = phi_6423_;
            if _e349 {
                return false;
            }
            let _e351 = a_14[0u];
            let _e353 = b_9[0u];
            let _e357 = a_14[1u];
            let _e359 = b_9[1u];
            let _e363 = v_6;
            let _e370 = unnamed_1.fogData[((8i + (5i * _e363)) + 1i)][3u];
            if ((max(abs((_e351 - _e353)), abs((_e357 - _e359))) * _e370) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e373 = v_6;
            v_6 = (_e373 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, near_2: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_4: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_22: vec3<f32>;
    var here_2: vec2<f32>;
    var param_264: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_265: i32;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: f32;
    var sphere_1: vec4<f32>;
    var local_62: vec3<f32>;
    var middle_2: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6544_: bool;
    var phi_6666_: bool;

    let _e303 = (*eye_10)[1u];
    let _e305 = (*ray_18)[1u];
    let _e306 = (*near_2);
    let _e310 = (*eye_10)[1u];
    let _e312 = (*ray_18)[1u];
    let _e313 = (*far_2);
    low_4 = min((_e303 + (_e305 * _e306)), (_e310 + (_e312 * _e313)));
    let _e320 = unnamed_1.fogData[2i][3u];
    let _e324 = unnamed_1.fogData[3i][1u];
    let _e326 = low_4;
    let _e330 = unnamed_1.fogData[3i][0u];
    let _e339 = unnamed.weatherData[0i][3u];
    let _e345 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e320 * exp((-(_e324) * max((_e326 - _e330), 0f)))) + (0.012f * _e339)) + (0.03f * _e345));
    let _e351 = unnamed_1.fogData[54i][2u];
    if (_e351 > 0f) {
        k_7 = 0i;
        loop {
            let _e353 = k_7;
            if (_e353 < 3i) {
                let _e355 = (*eye_10);
                let _e356 = (*ray_18);
                let _e357 = (*near_2);
                let _e358 = (*far_2);
                let _e359 = k_7;
                p_22 = (_e355 + (_e356 * mix(_e357, _e358, (0.5f * f32(_e359)))));
                let _e365 = p_22;
                param_264 = _e365.xz;
                let _e367 = mistAt_u0028_vf2_u003b((&param_264));
                here_2 = _e367;
                let _e369 = here_2[1u];
                let _e370 = (_e369 > 0f);
                phi_6544_ = _e370;
                if _e370 {
                    let _e372 = p_22[1u];
                    let _e374 = here_2[0u];
                    let _e378 = unnamed_1.fogData[54i][0u];
                    let _e383 = unnamed_1.fogData[54i][3u];
                    let _e387 = unnamed_1.fogData[54i][1u];
                    phi_6544_ = (_e372 < ((_e374 + _e378) + (_e383 * _e387)));
                }
                let _e392 = phi_6544_;
                if _e392 {
                    let _e396 = unnamed_1.fogData[54i][2u];
                    let _e397 = sum_3;
                    sum_3 = (_e397 + _e396);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e399 = k_7;
                k_7 = (_e399 + 1i);
            }
        }
    }
    let _e404 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e404);
    v_7 = 0i;
    loop {
        let _e406 = v_7;
        if (_e406 < 8i) {
            let _e408 = v_7;
            let _e409 = volumes_3;
            if (_e408 >= _e409) {
                break;
            }
            let _e411 = v_7;
            let _e418 = unnamed_1.fogData[((8i + (5i * _e411)) + 4i)][0u];
            if (_e418 > 0f) {
                let _e420 = v_7;
                param_265 = _e420;
                let _e421 = (*eye_10);
                param_266 = _e421;
                let _e422 = (*ray_18);
                param_267 = _e422;
                let _e423 = (*far_2);
                param_268 = _e423;
                let _e424 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_265), (&param_266), (&param_267), (&param_268));
                part_4 = _e424;
                let _e426 = part_4[1u];
                let _e428 = part_4[0u];
                let _e429 = (*near_2);
                if (_e426 > max(_e428, _e429)) {
                    let _e432 = v_7;
                    let _e439 = unnamed_1.fogData[((8i + (5i * _e432)) + 1i)][3u];
                    let _e441 = sum_3;
                    sum_3 = (_e441 + (1.7f * _e439));
                }
                continue;
            }
            let _e443 = v_7;
            let _e449 = unnamed_1.fogData[((8i + (5i * _e443)) + 0i)];
            sphere_1 = _e449;
            let _e450 = sphere_1;
            let _e452 = (*eye_10);
            local_62 = (_e450.xyz - _e452);
            let _e454 = local_62;
            let _e455 = (*ray_18);
            middle_2 = dot(_e454, _e455);
            let _e458 = sphere_1[3u];
            let _e460 = sphere_1[3u];
            r2_3 = (_e458 * _e460);
            let _e462 = r2_3;
            let _e463 = local_62;
            let _e464 = local_62;
            let _e466 = middle_2;
            let _e467 = middle_2;
            inside_5 = (_e462 - (dot(_e463, _e464) - (_e466 * _e467)));
            let _e471 = inside_5;
            if (_e471 <= 0f) {
                continue;
            }
            let _e473 = inside_5;
            reach_2 = sqrt(_e473);
            let _e475 = inside_5;
            let _e476 = r2_3;
            depth_4 = (_e475 / _e476);
            let _e478 = middle_2;
            let _e479 = reach_2;
            let _e481 = (*far_2);
            let _e482 = ((_e478 - _e479) < _e481);
            phi_6666_ = _e482;
            if _e482 {
                let _e483 = middle_2;
                let _e484 = reach_2;
                let _e486 = (*near_2);
                phi_6666_ = ((_e483 + _e484) > _e486);
            }
            let _e489 = phi_6666_;
            if _e489 {
                let _e490 = depth_4;
                let _e492 = depth_4;
                let _e494 = v_7;
                let _e501 = unnamed_1.fogData[((8i + (5i * _e494)) + 1i)][3u];
                let _e503 = sum_3;
                sum_3 = (_e503 + (((1.7f * _e490) * _e492) * _e501));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e505 = v_7;
            v_7 = (_e505 + 1i);
        }
    }
    let _e507 = sum_3;
    return _e507;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e281 = (*position_1);
    let _e282 = (*size_7);
    ndc = (((_e281 / vec2<f32>(_e282)) * 2f) - vec2(1f));
    let _e289 = ndc[1u];
    ndc[1u] = -(_e289);
    let _e292 = ndc;
    return _e292;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_269: vec2<f32>;
    var param_270: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_63: vec4<f32>;

    let _e287 = (*at_12);
    texel_5 = (vec2(2i) * _e287);
    let _e292 = unnamed_1.fogMatrices[0i];
    let _e293 = texel_5;
    param_269 = (vec2<f32>(_e293) + vec2(1f));
    let _e297 = (*size_8);
    param_270 = _e297;
    let _e298 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_269), (&param_270));
    let _e299 = texel_5;
    let _e300 = textureLoad(sceneDepthTexture, _e299, 0i);
    hit = (_e292 * vec4<f32>(_e298.x, _e298.y, _e300.x, 1f));
    let _e306 = hit;
    let _e309 = hit[3u];
    let _e314 = unnamed_1.fogData[0i];
    path = ((_e306.xyz / vec3(_e309)) - _e314.xyz);
    let _e317 = path;
    dist_1 = length(_e317);
    let _e319 = dist_1;
    let _e321 = dist_1;
    if ((_e319 > 0.00001f) && (_e321 < 1000000000000000000000000000000f)) {
        let _e324 = path;
        let _e325 = dist_1;
        let _e327 = (_e324 / vec3(_e325));
        let _e328 = dist_1;
        let _e332 = unnamed_1.fogData[3i][3u];
        local_63 = vec4<f32>(_e327.x, _e327.y, _e327.z, min(_e328, _e332));
    } else {
        local_63 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e338 = local_63;
    return _e338;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e282 = (*f_8);
    g_7 = (1f - _e282);
    let _e284 = (*f_8);
    let _e285 = (*f_8);
    f2_ = (_e284 * _e285);
    let _e287 = g_7;
    let _e288 = g_7;
    g2_ = (_e287 * _e288);
    let _e290 = g2_;
    let _e291 = g_7;
    let _e293 = f2_;
    let _e295 = (*f_8);
    let _e299 = g2_;
    let _e301 = g_7;
    let _e305 = f2_;
    let _e306 = (*f_8);
    return (vec4<f32>((_e290 * _e291), (4f - ((3f * _e293) * (2f - _e295))), (4f - ((3f * _e299) * (2f - _e301))), (_e305 * _e306)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_271: f32;
    var down_1: vec4<f32>;
    var param_272: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var i_9: i32;
    var ends: array<f32, 16>;
    var param_273: vec2<i32>;
    var param_274: vec2<i32>;
    var density_5: f32;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: f32;
    var param_278: f32;
    var whole_1: bool;
    var i_10: i32;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var phi_6843_: bool;
    var phi_6896_: bool;

    let _e309 = (*size_9);
    last_2 = ((_e309 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e315 = (*texel_6);
    first_6 = (((_e315 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e323 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e323 & vec2(1i))) * 0.5f));
    let _e331 = f_9[0u];
    param_271 = _e331;
    let _e332 = spline_u0028_f1_u003b((&param_271));
    across_3 = _e332;
    let _e334 = f_9[1u];
    param_272 = _e334;
    let _e335 = spline_u0028_f1_u003b((&param_272));
    down_1 = _e335;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e336 = (*limit_7);
    near_3 = _e336;
    let _e337 = (*limit_7);
    far_3 = _e337;
    i_9 = 0i;
    loop {
        let _e338 = i_9;
        if (_e338 < 16i) {
            let _e340 = i_9;
            let _e341 = first_6;
            let _e342 = i_9;
            let _e344 = i_9;
            let _e349 = last_2;
            param_273 = clamp((_e341 + vec2<i32>((_e342 & 3i), (_e344 >> u32(2i)))), vec2<i32>(0i, 0i), _e349);
            let _e351 = (*size_9);
            param_274 = _e351;
            let _e352 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_273), (&param_274));
            ends[_e340] = _e352.w;
            let _e355 = near_3;
            let _e356 = i_9;
            let _e358 = ends[_e356];
            near_3 = min(_e355, _e358);
            let _e360 = far_3;
            let _e361 = i_9;
            let _e363 = ends[_e361];
            far_3 = max(_e360, _e363);
            let _e365 = i_9;
            let _e368 = across_3[(_e365 & 3i)];
            let _e369 = i_9;
            let _e373 = down_1[(_e369 >> u32(2i))];
            let _e375 = i_9;
            let _e377 = ends[_e375];
            let _e379 = mean_1;
            mean_1 = (_e379 + ((_e368 * _e373) * _e377));
            continue;
        } else {
            break;
        }
        continuing {
            let _e381 = i_9;
            i_9 = (_e381 + 1i);
        }
    }
    let _e383 = (*eye_11);
    param_275 = _e383;
    let _e384 = (*ray_19);
    param_276 = _e384;
    let _e385 = near_3;
    param_277 = _e385;
    let _e386 = far_3;
    param_278 = _e386;
    let _e387 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_275), (&param_276), (&param_277), (&param_278));
    density_5 = _e387;
    let _e388 = far_3;
    let _e389 = near_3;
    let _e391 = density_5;
    let _e393 = (((_e388 - _e389) * _e391) < 0.25f);
    phi_6843_ = _e393;
    if _e393 {
        let _e394 = mean_1;
        let _e395 = (*limit_7);
        let _e398 = density_5;
        phi_6843_ = ((abs((_e394 - _e395)) * _e398) < 0.02f);
    }
    let _e402 = phi_6843_;
    whole_1 = _e402;
    i_10 = 0i;
    loop {
        let _e403 = i_10;
        if (_e403 < 16i) {
            let _e405 = i_10;
            let _e408 = across_3[(_e405 & 3i)];
            let _e409 = i_10;
            let _e413 = down_1[(_e409 >> u32(2i))];
            weight = (_e408 * _e413);
            let _e415 = first_6;
            let _e416 = i_10;
            let _e418 = i_10;
            let _e423 = last_2;
            let _e425 = textureLoad(marchedTexture, clamp((_e415 + vec2<i32>((_e416 & 3i), (_e418 >> u32(2i)))), vec2<i32>(0i, 0i), _e423), 0i);
            marchedFog = _e425;
            let _e426 = whole_1;
            let _e427 = !(_e426);
            phi_6896_ = _e427;
            if _e427 {
                let _e428 = i_10;
                let _e430 = ends[_e428];
                let _e431 = (*limit_7);
                let _e434 = density_5;
                let _e437 = marchedFog[3u];
                phi_6896_ = (((abs((_e430 - _e431)) * _e434) * _e437) > 0.035f);
            }
            let _e441 = phi_6896_;
            if _e441 {
                continue;
            }
            let _e442 = weight;
            let _e443 = marchedFog;
            let _e445 = sum_4;
            sum_4 = (_e445 + (_e443 * _e442));
            let _e447 = weight;
            let _e448 = total_1;
            total_1 = (_e448 + _e447);
            continue;
        } else {
            break;
        }
        continuing {
            let _e450 = i_10;
            i_10 = (_e450 + 1i);
        }
    }
    let _e452 = sum_4;
    let _e453 = total_1;
    (*fog_2) = (_e452 / vec4(max(_e453, 0.00001f)));
    let _e457 = total_1;
    return (_e457 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_20: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_279: vec2<i32>;
    var param_280: vec2<i32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: f32;
    var param_284: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right_1: vec2<i32>;
    var below_2: vec2<i32>;
    var a_15: vec4<f32>;
    var param_285: vec2<i32>;
    var param_286: vec2<i32>;
    var b_10: vec4<f32>;
    var param_287: vec2<i32>;
    var param_288: vec2<i32>;
    var c_9: vec4<f32>;
    var param_289: vec2<i32>;
    var param_290: vec2<i32>;
    var d_5: vec4<f32>;
    var param_291: vec2<i32>;
    var param_292: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: f32;
    var param_300: vec4<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: vec4<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: f32;
    var param_308: vec4<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: f32;
    var param_312: vec4<f32>;
    var sum_5: f32;
    var phi_6938_: bool;
    var phi_7098_: bool;

    let _e337 = unnamed_1.fogData[5i][3u];
    let _e338 = (_e337 <= 0f);
    phi_6938_ = _e338;
    if _e338 {
        let _e339 = (*texel_7);
        param_279 = _e339;
        let _e340 = (*size_10);
        param_280 = _e340;
        let _e341 = (*eye_12);
        param_281 = _e341;
        let _e342 = (*ray_20);
        param_282 = _e342;
        let _e343 = (*limit_8);
        param_283 = _e343;
        let _e344 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284));
        let _e345 = param_284;
        (*fog_3) = _e345;
        phi_6938_ = _e344;
    }
    let _e347 = phi_6938_;
    if _e347 {
        return true;
    }
    let _e348 = (*size_10);
    last_3 = ((_e348 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e354 = (*texel_7);
    first_7 = ((_e354 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e360 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e360 & vec2(1i))) * 0.5f));
    let _e368 = f_10[0u];
    let _e371 = f_10[1u];
    let _e375 = f_10[0u];
    let _e377 = f_10[1u];
    let _e381 = f_10[0u];
    let _e384 = f_10[1u];
    let _e387 = f_10[0u];
    let _e389 = f_10[1u];
    weights = vec4<f32>(((1f - _e368) * (1f - _e371)), (_e375 * (1f - _e377)), ((1f - _e381) * _e384), (_e387 * _e389));
    let _e392 = first_7;
    let _e395 = last_3;
    across_4 = min((_e392 + vec2(1i)), _e395);
    let _e397 = first_7;
    first_7 = max(_e397, vec2<i32>(0i, 0i));
    let _e400 = across_4[0u];
    let _e402 = first_7[1u];
    right_1 = vec2<i32>(_e400, _e402);
    let _e405 = first_7[0u];
    let _e407 = across_4[1u];
    below_2 = vec2<i32>(_e405, _e407);
    let _e409 = first_7;
    param_285 = _e409;
    let _e410 = (*size_10);
    param_286 = _e410;
    let _e411 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_285), (&param_286));
    a_15 = _e411;
    let _e412 = right_1;
    param_287 = _e412;
    let _e413 = (*size_10);
    param_288 = _e413;
    let _e414 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_287), (&param_288));
    b_10 = _e414;
    let _e415 = below_2;
    param_289 = _e415;
    let _e416 = (*size_10);
    param_290 = _e416;
    let _e417 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_289), (&param_290));
    c_9 = _e417;
    let _e418 = across_4;
    param_291 = _e418;
    let _e419 = (*size_10);
    param_292 = _e419;
    let _e420 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_291), (&param_292));
    d_5 = _e420;
    let _e422 = a_15[3u];
    let _e424 = b_10[3u];
    let _e426 = c_9[3u];
    let _e428 = d_5[3u];
    ends_1 = vec4<f32>(_e422, _e424, _e426, _e428);
    let _e430 = (*limit_8);
    let _e432 = ends_1[0u];
    let _e434 = ends_1[1u];
    let _e437 = ends_1[2u];
    let _e439 = ends_1[3u];
    near_4 = min(_e430, min(min(_e432, _e434), min(_e437, _e439)));
    let _e443 = (*limit_8);
    let _e445 = ends_1[0u];
    let _e447 = ends_1[1u];
    let _e450 = ends_1[2u];
    let _e452 = ends_1[3u];
    far_4 = max(_e443, max(max(_e445, _e447), max(_e450, _e452)));
    let _e456 = (*eye_12);
    param_293 = _e456;
    let _e457 = (*ray_20);
    param_294 = _e457;
    let _e458 = near_4;
    param_295 = _e458;
    let _e459 = far_4;
    param_296 = _e459;
    let _e460 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_293), (&param_294), (&param_295), (&param_296));
    density_6 = _e460;
    let _e461 = far_4;
    let _e462 = near_4;
    let _e464 = density_6;
    let _e466 = (((_e461 - _e462) * _e464) > 0.25f);
    phi_7098_ = _e466;
    if !(_e466) {
        let _e468 = weights;
        let _e469 = ends_1;
        let _e471 = (*limit_8);
        let _e474 = density_6;
        phi_7098_ = ((abs((dot(_e468, _e469) - _e471)) * _e474) > 0.02f);
    }
    let _e478 = phi_7098_;
    if _e478 {
        let _e479 = ends_1;
        let _e480 = (*limit_8);
        let _e484 = density_6;
        let _e488 = weights;
        weights = (_e488 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e479 - vec4(_e480))) * _e484) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e493 = unnamed_1.fogData[5i][3u];
    if (_e493 > 0f) {
        let _e495 = (*eye_12);
        param_297 = _e495;
        let _e496 = (*ray_20);
        param_298 = _e496;
        let _e497 = (*limit_8);
        param_299 = _e497;
        let _e498 = a_15;
        param_300 = _e498;
        let _e499 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_297), (&param_298), (&param_299), (&param_300));
        let _e501 = (*eye_12);
        param_301 = _e501;
        let _e502 = (*ray_20);
        param_302 = _e502;
        let _e503 = (*limit_8);
        param_303 = _e503;
        let _e504 = b_10;
        param_304 = _e504;
        let _e505 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_301), (&param_302), (&param_303), (&param_304));
        let _e507 = (*eye_12);
        param_305 = _e507;
        let _e508 = (*ray_20);
        param_306 = _e508;
        let _e509 = (*limit_8);
        param_307 = _e509;
        let _e510 = c_9;
        param_308 = _e510;
        let _e511 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_305), (&param_306), (&param_307), (&param_308));
        let _e513 = (*eye_12);
        param_309 = _e513;
        let _e514 = (*ray_20);
        param_310 = _e514;
        let _e515 = (*limit_8);
        param_311 = _e515;
        let _e516 = d_5;
        param_312 = _e516;
        let _e517 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_309), (&param_310), (&param_311), (&param_312));
        let _e520 = weights;
        weights = (_e520 * vec4<f32>(select(0f, 1f, _e499), select(0f, 1f, _e505), select(0f, 1f, _e511), select(0f, 1f, _e517)));
    }
    let _e522 = weights;
    sum_5 = dot(_e522, vec4<f32>(1f, 1f, 1f, 1f));
    let _e524 = sum_5;
    if (_e524 <= 0f) {
        return false;
    }
    let _e527 = weights[0u];
    let _e528 = first_7;
    let _e529 = textureLoad(marchedTexture, _e528, 0i);
    let _e532 = weights[1u];
    let _e533 = right_1;
    let _e534 = textureLoad(marchedTexture, _e533, 0i);
    let _e538 = weights[2u];
    let _e539 = below_2;
    let _e540 = textureLoad(marchedTexture, _e539, 0i);
    let _e544 = weights[3u];
    let _e545 = across_4;
    let _e546 = textureLoad(marchedTexture, _e545, 0i);
    let _e549 = sum_5;
    (*fog_3) = (((((_e529 * _e527) + (_e534 * _e532)) + (_e540 * _e538)) + (_e546 * _e544)) / vec4(_e549));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e279 = (*p_23);
    return fract((52.982918f * fract(dot(_e279, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_64: vec3<f32>;

    let _e282 = (*v_8);
    let _e283 = (*v_8);
    length2_ = dot(_e282, _e283);
    let _e285 = length2_;
    if (_e285 > 0.00000000000000000001f) {
        let _e287 = (*v_8);
        let _e288 = length2_;
        local_64 = (_e287 * inverseSqrt(_e288));
    } else {
        let _e291 = (*fallback);
        local_64 = _e291;
    }
    let _e292 = local_64;
    return _e292;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_65: vec2<i32>;
    var position_2: vec2<f32>;
    var local_66: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_313: vec2<f32>;
    var param_314: vec2<i32>;
    var d_6: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var sunScale: f32;
    var local_67: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_21: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_68: i32;
    var offset_4: f32;
    var param_317: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_318: vec2<i32>;
    var param_319: vec2<i32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var param_323: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: i32;
    var param_329: f32;
    var param_330: vec2<i32>;
    var param_331: vec3<f32>;
    var param_332: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_1: f32;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: f32;
    var param_337: i32;
    var param_338: f32;
    var param_339: vec2<i32>;
    var param_340: vec3<f32>;
    var param_341: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var cloud_1: vec4<f32>;
    var uv_7: vec2<f32>;
    var right_2: vec4<f32>;
    var param_344: vec2<f32>;
    var param_345: vec2<i32>;
    var down_2: vec4<f32>;
    var param_346: vec2<f32>;
    var param_347: vec2<i32>;
    var param_348: vec2<f32>;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec2<f32>;
    var param_353: vec3<f32>;
    var param_354: vec3<f32>;
    var param_355: vec2<f32>;
    var param_356: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: f32;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec2<i32>;
    var param_363: bool;
    var param_364: f32;
    var param_365: f32;
    var param_366: f32;
    var param_367: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: f32;
    var param_370: vec3<f32>;
    var param_371: f32;
    var added: vec3<f32>;
    var param_372: vec3<f32>;
    var veil: f32;
    var phi_7953_: bool;
    var phi_8037_: bool;
    var phi_8058_: bool;
    var phi_8144_: bool;
    var phi_8260_: bool;
    var phi_8261_: bool;

    let _e388 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e388);
    let _e393 = unnamed_1.fogData[52i][3u];
    if (i32(_e393) == 1i) {
        let _e396 = gl_FragCoord_1;
        local_65 = (vec2(2i) * vec2<i32>(_e396.xy));
    } else {
        let _e401 = gl_FragCoord_1;
        local_65 = vec2<i32>(_e401.xy);
    }
    let _e404 = local_65;
    let _e405 = size_11;
    texel_8 = min(_e404, (_e405 - vec2(1i)));
    let _e412 = unnamed_1.fogData[52i][3u];
    if (i32(_e412) == 1i) {
        let _e415 = texel_8;
        local_66 = (vec2<f32>(_e415) + vec2(1f));
    } else {
        let _e419 = gl_FragCoord_1;
        local_66 = _e419.xy;
    }
    let _e421 = local_66;
    position_2 = _e421;
    let _e422 = position_2;
    param_313 = _e422;
    let _e423 = size_11;
    param_314 = _e423;
    let _e424 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_313), (&param_314));
    ndc_1 = _e424;
    let _e425 = texel_8;
    let _e426 = textureLoad(sceneDepthTexture, _e425, 0i);
    d_6 = _e426.x;
    let _e428 = d_6;
    sky_1 = (_e428 <= 0f);
    let _e432 = unnamed_1.fogMatrices[0i];
    let _e433 = ndc_1;
    let _e434 = d_6;
    hit_1 = (_e432 * vec4<f32>(_e433.x, _e433.y, _e434, 1f));
    let _e441 = unnamed_1.fogData[0i];
    eye_13 = _e441.xyz;
    let _e445 = unnamed_1.fogData[1i];
    param_315 = _e445.xyz;
    param_316 = vec3<f32>(0f, 0f, 0f);
    let _e447 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_315), (&param_316));
    l_5 = _e447;
    let _e448 = l_5;
    let _e449 = l_5;
    if (dot(_e448, _e449) > 0f) {
        let _e455 = unnamed_1.fogData[4i][0u];
        local_67 = _e455;
    } else {
        local_67 = 0f;
    }
    let _e456 = local_67;
    sunScale = _e456;
    let _e457 = hit_1;
    let _e460 = hit_1[3u];
    let _e463 = eye_13;
    path_1 = ((_e457.xyz / vec3(_e460)) - _e463);
    let _e465 = path_1;
    dist_2 = length(_e465);
    let _e467 = dist_2;
    let _e469 = !((_e467 > 0.00001f));
    phi_7953_ = _e469;
    if !(_e469) {
        let _e471 = dist_2;
        phi_7953_ = !((_e471 < 1000000000000000000000000000000f));
    }
    let _e475 = phi_7953_;
    if _e475 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e476 = path_1;
    let _e477 = dist_2;
    ray_21 = (_e476 / vec3(_e477));
    let _e483 = unnamed_1.fogData[0i][3u];
    time_4 = _e483;
    let _e484 = dist_2;
    let _e488 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e484, _e488);
    let _e493 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e493), 1i);
    let _e496 = gl_FragCoord_1;
    rows_1 = _e496.xy;
    let _e501 = unnamed_1.fogData[52i][3u];
    if (i32(_e501) == 1i) {
        let _e505 = size_11[1u];
        local_68 = ((_e505 + 1i) / 2i);
    } else {
        let _e509 = size_11[1u];
        local_68 = _e509;
    }
    let _e510 = local_68;
    let _e513 = rows_1[1u];
    rows_1[1u] = (f32(_e510) - _e513);
    let _e516 = rows_1;
    param_317 = _e516;
    let _e517 = dither_u0028_vf2_u003b((&param_317));
    let _e521 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e517 + fract(_e521)));
    let _e527 = unnamed.localLights[1i];
    grid_2 = _e527;
    let _e528 = ndc_1;
    let _e532 = grid_2;
    let _e536 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e528 * 0.5f) + vec2(0.5f)) * _e532.xy)), vec2<f32>(0f, 0f), max((_e536.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e546 = unnamed_1.fogData[6i][1u];
    let _e547 = (_e546 > 0f);
    phi_8037_ = _e547;
    if _e547 {
        let _e551 = unnamed_1.fogData[7i][3u];
        phi_8037_ = (_e551 > 0f);
    }
    let _e554 = phi_8037_;
    clouds_3 = _e554;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e558 = unnamed_1.fogData[52i][3u];
    let _e560 = (i32(_e558) == 2i);
    phi_8058_ = _e560;
    if _e560 {
        let _e561 = texel_8;
        param_318 = _e561;
        let _e562 = size_11;
        param_319 = _e562;
        let _e563 = eye_13;
        param_320 = _e563;
        let _e564 = ray_21;
        param_321 = _e564;
        let _e565 = limit_9;
        param_322 = _e565;
        let _e566 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323));
        let _e567 = param_323;
        blended = _e567;
        phi_8058_ = _e566;
    }
    let _e569 = phi_8058_;
    if _e569 {
        let _e570 = blended;
        scattered_2 = _e570.xyz;
        let _e573 = blended[3u];
        transmittance_1 = _e573;
    } else {
        let _e574 = eye_13;
        param_324 = _e574;
        let _e575 = ray_21;
        param_325 = _e575;
        let _e576 = l_5;
        param_326 = _e576;
        let _e577 = limit_9;
        param_327 = _e577;
        let _e578 = steps_2;
        param_328 = _e578;
        let _e579 = offset_4;
        param_329 = _e579;
        let _e580 = tile_5;
        param_330 = _e580;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
        let _e581 = param_331;
        scattered_2 = _e581;
        let _e582 = param_332;
        transmittance_1 = _e582;
    }
    let _e586 = unnamed_1.fogData[52i][3u];
    if (i32(_e586) == 1i) {
        let _e589 = scattered_2;
        let _e592 = clamp(_e589, vec3(0f), vec3(65504f));
        let _e593 = transmittance_1;
        pixel = vec4<f32>(_e592.x, _e592.y, _e592.z, _e593);
        return;
    }
    let _e598 = transmittance_1;
    clearing_1 = _e598;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e599 = dist_2;
    smokeAt = _e599;
    let _e603 = unnamed_1.fogData[48i][3u];
    if (i32(_e603) > 0i) {
        let _e606 = texel_8;
        let _e607 = textureLoad(resolvedSmokeTexture, _e606, 0i);
        smoke_1 = _e607;
        let _e609 = smoke_1[3u];
        smoke_1[3u] = clamp(_e609, 0f, 1f);
        let _e612 = scattered_2;
        let _e613 = transmittance_1;
        air = vec4<f32>(_e612.x, _e612.y, _e612.z, _e613);
        let _e619 = smoke_1[3u];
        let _e620 = (_e619 > 0f);
        phi_8144_ = _e620;
        if !(_e620) {
            let _e622 = smoke_1;
            phi_8144_ = any((_e622.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e627 = phi_8144_;
        if _e627 {
            let _e628 = texel_8;
            let _e629 = textureLoad(accumulationLayerTexture, _e628, 0i);
            layered = _e629;
            let _e633 = unnamed_1.fogData[48i][3u];
            let _e638 = layered[((i32(_e633) - 1i) / 4i)];
            weight_1 = _e638;
            let _e639 = weight_1;
            if (_e639 > 0.0001f) {
                let _e644 = unnamed_1.fogData[48i][3u];
                let _e649 = layered[((i32(_e644) - 1i) & 3i)];
                let _e650 = weight_1;
                let _e652 = dist_2;
                smokeAt = clamp((_e649 / _e650), 0.001f, _e652);
            }
            let _e654 = smokeAt;
            let _e655 = limit_9;
            if (_e654 < _e655) {
                let _e657 = steps_2;
                let _e660 = eye_13;
                param_333 = _e660;
                let _e661 = ray_21;
                param_334 = _e661;
                let _e662 = l_5;
                param_335 = _e662;
                let _e663 = smokeAt;
                param_336 = _e663;
                param_337 = clamp((_e657 / 3i), 1i, 16i);
                let _e664 = offset_4;
                param_338 = _e664;
                let _e665 = tile_5;
                param_339 = _e665;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
                let _e666 = param_340;
                air[0u] = _e666.x;
                air[1u] = _e666.y;
                air[2u] = _e666.z;
                let _e673 = param_341;
                air[3u] = _e673;
            }
        }
    }
    let _e678 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e678 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e680 = layer_5;
    if _e680 {
        let _e681 = eye_13;
        param_342 = _e681;
        let _e682 = ray_21;
        param_343 = _e682;
        let _e683 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_342), (&param_343));
        span_6 = _e683;
        let _e684 = sky_1;
        if !(_e684) {
            let _e687 = span_6[1u];
            let _e688 = dist_2;
            span_6[1u] = min(_e687, _e688);
        }
        let _e692 = span_6[1u];
        let _e694 = span_6[0u];
        if (_e692 > _e694) {
            cloud_1 = vec4<f32>(0f, 0f, 0f, -1f);
            let _e699 = unnamed_1.fogData[49i][3u];
            let _e700 = (_e699 > 0.5f);
            phi_8261_ = _e700;
            if _e700 {
                let _e701 = sky_1;
                phi_8260_ = _e701;
                if !(_e701) {
                    let _e703 = dist_2;
                    let _e705 = span_6[1u];
                    phi_8260_ = (_e703 > _e705);
                }
                let _e708 = phi_8260_;
                phi_8261_ = _e708;
            }
            let _e710 = phi_8261_;
            if _e710 {
                let _e711 = gl_FragCoord_1;
                let _e713 = size_11;
                uv_7 = (_e711.xy / vec2<f32>(_e713));
                let _e719 = unnamed_1.fogData[50i][2u];
                if (_e719 > 0f) {
                    let _e723 = unnamed_1.fogMatrices[0i];
                    let _e724 = gl_FragCoord_1;
                    param_344 = (_e724.xy + vec2<f32>(1f, 0f));
                    let _e727 = size_11;
                    param_345 = _e727;
                    let _e728 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_344), (&param_345));
                    let _e729 = d_6;
                    right_2 = (_e723 * vec4<f32>(_e728.x, _e728.y, _e729, 1f));
                    let _e736 = unnamed_1.fogMatrices[0i];
                    let _e737 = gl_FragCoord_1;
                    param_346 = (_e737.xy + vec2<f32>(0f, 1f));
                    let _e740 = size_11;
                    param_347 = _e740;
                    let _e741 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_346), (&param_347));
                    let _e742 = d_6;
                    down_2 = (_e736 * vec4<f32>(_e741.x, _e741.y, _e742, 1f));
                    let _e747 = right_2;
                    let _e750 = right_2[3u];
                    let _e753 = eye_13;
                    let _e756 = ray_21;
                    let _e759 = size_11[0u];
                    let _e762 = down_2;
                    let _e765 = down_2[3u];
                    let _e768 = eye_13;
                    let _e771 = ray_21;
                    let _e774 = size_11[1u];
                    let _e777 = uv_7;
                    param_348 = _e777;
                    let _e778 = ray_21;
                    param_349 = _e778;
                    param_350 = ((normalize(((_e747.xyz / vec3(_e750)) - _e753)) - _e756) * f32(_e759));
                    param_351 = ((normalize(((_e762.xyz / vec3(_e765)) - _e768)) - _e771) * f32(_e774));
                    let _e779 = cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_348), (&param_349), (&param_350), (&param_351));
                    cloud_1 = _e779;
                } else {
                    let _e780 = uv_7;
                    param_352 = _e780;
                    let _e781 = cloudPicture_u0028_vf2_u003b((&param_352));
                    cloud_1 = _e781;
                }
            }
            let _e783 = cloud_1[3u];
            if (_e783 < 0f) {
                let _e785 = eye_13;
                param_353 = _e785;
                let _e786 = ray_21;
                param_354 = _e786;
                let _e787 = span_6;
                param_355 = _e787;
                let _e788 = offset_4;
                param_356 = _e788;
                let _e789 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_353), (&param_354), (&param_355), (&param_356));
                cloud_1 = _e789;
            }
            let _e790 = transmittance_1;
            let _e791 = cloud_1;
            let _e794 = scattered_2;
            scattered_2 = (_e794 + (_e791.xyz * _e790));
            let _e797 = cloud_1[3u];
            let _e798 = transmittance_1;
            transmittance_1 = (_e798 * _e797);
            let _e800 = smokeAt;
            let _e802 = span_6[1u];
            if (_e800 > _e802) {
                let _e804 = air;
                let _e807 = air[3u];
                let _e808 = cloud_1;
                let _e811 = (_e804.xyz + (_e808.xyz * _e807));
                let _e813 = air[3u];
                let _e815 = cloud_1[3u];
                air = vec4<f32>(_e811.x, _e811.y, _e811.z, (_e813 * _e815));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e824 = unnamed.weatherData[21i][0u];
    let _e828 = unnamed.weatherData[21i][1u];
    if ((_e824 + _e828) > 0f) {
        let _e834 = unnamed_1.fogMatrices[0i][0];
        let _e839 = size_11[0u];
        let _e842 = hit_1[3u];
        let _e844 = dist_2;
        pixelAngle_1 = ((2f * length(_e834.xyz)) / (f32(_e839) * max((abs(_e842) * _e844), 0.00000000000000000001f)));
        let _e849 = eye_13;
        param_357 = _e849;
        let _e850 = ray_21;
        param_358 = _e850;
        let _e851 = dist_2;
        param_359 = _e851;
        let _e852 = time_4;
        param_360 = _e852;
        let _e853 = l_5;
        param_361 = _e853;
        let _e854 = tile_5;
        param_362 = _e854;
        let _e855 = clouds_3;
        param_363 = _e855;
        let _e856 = clearing_1;
        param_364 = _e856;
        let _e857 = limit_9;
        param_365 = _e857;
        let _e858 = pixelAngle_1;
        param_366 = _e858;
        let _e859 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367));
        let _e860 = param_367;
        glow_3 = _e860;
        flakes = _e859;
        let _e861 = scattered_2;
        let _e863 = flakes[3u];
        let _e866 = flakes;
        scattered_2 = ((_e861 * (1f - _e863)) + _e866.xyz);
        let _e870 = flakes[3u];
        let _e872 = transmittance_1;
        transmittance_1 = (_e872 * (1f - _e870));
        let _e874 = air;
        let _e877 = flakes[3u];
        let _e880 = flakes;
        let _e882 = ((_e874.xyz * (1f - _e877)) + _e880.xyz);
        let _e884 = air[3u];
        let _e886 = flakes[3u];
        air = vec4<f32>(_e882.x, _e882.y, _e882.z, (_e884 * (1f - _e886)));
        let _e896 = unnamed_1.fogData[1i][3u];
        let _e897 = glow_3;
        glow_3 = (_e897 * _e896);
    }
    let _e899 = scattered_2;
    let _e903 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e899 * _e903);
    let _e905 = air;
    let _e910 = unnamed_1.fogData[1i][3u];
    nearer = (_e905.xyz * _e910);
    let _e913 = smoke_1[3u];
    open_2 = (1f - _e913);
    let _e918 = unnamed_1.fogData[4i][3u];
    if (_e918 > 0.5f) {
        let _e920 = radiance_1;
        let _e921 = open_2;
        let _e923 = nearer;
        let _e925 = smoke_1[3u];
        let _e928 = smoke_1;
        let _e931 = air[3u];
        let _e934 = glow_3;
        let _e938 = clamp(((((_e920 * _e921) + (_e923 * _e925)) + (_e928.xyz * _e931)) + _e934), vec3(0f), vec3(65504f));
        let _e939 = transmittance_1;
        let _e940 = open_2;
        pixel = vec4<f32>(_e938.x, _e938.y, _e938.z, (_e939 * _e940));
        return;
    }
    let _e946 = transmittance_1;
    coverage_1 = (1f - _e946);
    let _e948 = radiance_1;
    param_368 = _e948;
    let _e949 = coverage_1;
    param_369 = _e949;
    let _e950 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_368), (&param_369));
    display = _e950;
    let _e951 = display;
    let _e952 = offset_4;
    let _e955 = coverage_1;
    display = max((_e951 + vec3((((_e952 - 0.5f) / 255f) * _e955))), vec3(0f));
    let _e964 = unnamed_1.fogData[48i][3u];
    if (i32(_e964) > 0i) {
        let _e967 = display;
        let _e968 = open_2;
        let _e971 = air[3u];
        let _e973 = nearer;
        param_370 = _e973;
        param_371 = (1f - _e971);
        let _e974 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_370), (&param_371));
        let _e976 = smoke_1[3u];
        let _e979 = smoke_1;
        let _e982 = air[3u];
        display = (((_e967 * _e968) + (_e974 * _e976)) + (_e979.xyz * _e982));
    }
    let _e985 = glow_3;
    param_372 = _e985;
    let _e986 = linearToSrgb_u0028_vf3_u003b((&param_372));
    added = (_e986 * 0.5f);
    let _e989 = added[0u];
    let _e991 = added[1u];
    let _e993 = added[2u];
    veil = min(_e989, min(_e991, _e993));
    let _e996 = display;
    let _e997 = veil;
    let _e1000 = added;
    let _e1001 = ((_e996 * (1f - _e997)) + _e1000);
    let _e1002 = transmittance_1;
    let _e1003 = open_2;
    let _e1005 = veil;
    pixel = vec4<f32>(_e1001.x, _e1001.y, _e1001.z, ((_e1002 * _e1003) * (1f - _e1005)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
