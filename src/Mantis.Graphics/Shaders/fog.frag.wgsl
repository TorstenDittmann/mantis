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
    let _e252 = (*c);
    (*c) = clamp(_e252, vec3(0f), vec3(1f));
    let _e256 = (*c);
    let _e261 = (*c);
    let _e263 = (*c);
    return select(((pow(_e256, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e261 * 12.92f), (_e263 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e255 = (*coverage);
    if (_e255 > 0.00001f) {
        let _e257 = (*radiance);
        let _e258 = (*coverage);
        param = (_e257 / vec3(_e258));
        let _e261 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e262 = (*coverage);
        local = (_e261 * _e262);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e264 = local;
    return _e264;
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

    let _e266 = (*layer)[1u];
    let _e267 = (_e266 <= 0f);
    phi_422_ = _e267;
    if !(_e267) {
        let _e270 = (*map)[3u];
        phi_422_ = (_e270 <= 0f);
    }
    let _e273 = phi_422_;
    phi_430_ = _e273;
    if !(_e273) {
        let _e276 = (*l)[1u];
        phi_430_ = (_e276 <= 0.01f);
    }
    let _e279 = phi_430_;
    if _e279 {
        return 1f;
    }
    let _e281 = (*p)[1u];
    let _e283 = (*layer)[0u];
    let _e286 = (*layer)[1u];
    h = max(((_e281 - _e283) / _e286), 0f);
    let _e289 = h;
    if (_e289 >= 1f) {
        return 1f;
    }
    let _e291 = (*p);
    let _e293 = (*l);
    let _e296 = (*layer)[0u];
    let _e298 = (*p)[1u];
    let _e301 = (*l)[1u];
    let _e305 = (*layer);
    let _e309 = (*map)[0u];
    at = ((((_e291.xz + (_e293.xz * ((_e296 - _e298) / _e301))) - _e305.zw) * _e309) - vec2(0.5f));
    let _e313 = at;
    side = abs(((_e313 / vec2(127.5f)) - vec2(1f)));
    let _e320 = side[0u];
    let _e322 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e320, _e322)));
    let _e327 = (*map)[2u];
    light = _e327;
    let _e328 = inside;
    if (_e328 > 0f) {
        let _e330 = at;
        let _e333 = (*map)[1u];
        texel = (vec2<i32>(_e330) + vec2<i32>(i32(_e333), 0i));
        let _e337 = at;
        f = fract(_e337);
        let _e339 = texel;
        let _e340 = textureLoad(localLightDataTexture, _e339, 0i);
        let _e341 = texel;
        let _e343 = textureLoad(localLightDataTexture, (_e341 + vec2<i32>(1i, 0i)), 0i);
        let _e345 = f[0u];
        let _e348 = texel;
        let _e350 = textureLoad(localLightDataTexture, (_e348 + vec2<i32>(0i, 1i)), 0i);
        let _e351 = texel;
        let _e353 = textureLoad(localLightDataTexture, (_e351 + vec2<i32>(1i, 1i)), 0i);
        let _e355 = f[0u];
        let _e359 = f[1u];
        depth = mix(mix(_e340, _e343, vec4(_e345)), mix(_e350, _e353, vec4(_e355)), vec4(_e359));
        let _e362 = h;
        part = i32((4f * _e362));
        let _e365 = light;
        let _e366 = part;
        let _e368 = depth[_e366];
        let _e369 = part;
        if (_e369 < 3i) {
            let _e371 = part;
            let _e374 = depth[(_e371 + 1i)];
            local_1 = _e374;
        } else {
            local_1 = 0f;
        }
        let _e375 = local_1;
        let _e376 = h;
        let _e382 = inside;
        light = mix(_e365, exp(-(mix(_e368, _e375, fract((4f * _e376))))), _e382);
    }
    let _e384 = light;
    let _e386 = (*map)[3u];
    return mix(1f, _e384, _e386);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e260 = (*at_1);
    (*at_1) = clamp(_e260, 0f, 8f);
    let _e262 = (*at_1);
    k = min(i32(_e262), 7i);
    let _e265 = k;
    if (_e265 == 0i) {
        local_2 = 0f;
    } else {
        let _e267 = k;
        if (_e267 <= 4i) {
            let _e269 = k;
            let _e272 = (*smokeNear)[(_e269 - 1i)];
            local_3 = _e272;
        } else {
            let _e273 = k;
            let _e276 = (*smokeFar)[(_e273 - 5i)];
            local_3 = _e276;
        }
        let _e277 = local_3;
        local_2 = _e277;
    }
    let _e278 = local_2;
    before = _e278;
    let _e279 = k;
    if (_e279 < 4i) {
        let _e281 = k;
        let _e283 = (*smokeNear)[_e281];
        local_4 = _e283;
    } else {
        let _e284 = k;
        let _e287 = (*smokeFar)[(_e284 - 4i)];
        local_4 = _e287;
    }
    let _e288 = local_4;
    smokeAfter = _e288;
    let _e289 = before;
    let _e290 = smokeAfter;
    let _e291 = (*at_1);
    let _e292 = k;
    return exp(-(mix(_e289, _e290, (_e291 - f32(_e292)))));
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
        let _e273 = unnamed.smokeMap[3i][2u];
        phi_1495_ = (_e273 < 0.5f);
    }
    let _e276 = phi_1495_;
    if _e276 {
        return 1f;
    }
    let _e279 = unnamed.smokeMap[2i];
    let _e280 = (*p_1);
    at_2 = dot(_e279, vec4<f32>(_e280.x, _e280.y, _e280.z, 1f));
    let _e288 = unnamed.smokeMap[0i];
    let _e289 = (*p_1);
    let _e297 = unnamed.smokeMap[1i];
    let _e298 = (*p_1);
    uv = vec2<f32>(dot(_e288, vec4<f32>(_e289.x, _e289.y, _e289.z, 1f)), dot(_e297, vec4<f32>(_e298.x, _e298.y, _e298.z, 1f)));
    let _e305 = at_2;
    let _e306 = (_e305 <= 0f);
    phi_1534_ = _e306;
    if !(_e306) {
        let _e308 = uv;
        phi_1534_ = any((_e308 < vec2<f32>(0f, 0f)));
    }
    let _e312 = phi_1534_;
    phi_1545_ = _e312;
    if !(_e312) {
        let _e314 = uv;
        let _e318 = unnamed.smokeMap[3i][1u];
        phi_1545_ = any((_e314 >= vec2((_e318 - 1f))));
    }
    let _e324 = phi_1545_;
    if _e324 {
        return 1f;
    }
    let _e325 = uv;
    a = vec2<i32>(_e325);
    side_1 = vec2<i32>(2i, 1i);
    let _e330 = unnamed.smokeMap[3i][0u];
    let _e333 = a;
    let _e334 = side_1;
    corner = (vec2<i32>(i32(_e330), 0i) + (_e333 * _e334));
    let _e337 = uv;
    let _e338 = a;
    f_1 = (_e337 - vec2<f32>(_e338));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e341 = n;
        if (_e341 < 4i) {
            let _e343 = n;
            let _e345 = n;
            smokeStep = vec2<i32>((_e343 & 1i), (_e345 >> u32(1i)));
            let _e349 = corner;
            let _e350 = smokeStep;
            let _e351 = side_1;
            texel_1 = (_e349 + (_e350 * _e351));
            let _e355 = smokeStep[0u];
            if (_e355 == 1i) {
                let _e358 = f_1[0u];
                local_5 = _e358;
            } else {
                let _e360 = f_1[0u];
                local_5 = (1f - _e360);
            }
            let _e362 = local_5;
            let _e364 = smokeStep[1u];
            if (_e364 == 1i) {
                let _e367 = f_1[1u];
                local_6 = _e367;
            } else {
                let _e369 = f_1[1u];
                local_6 = (1f - _e369);
            }
            let _e371 = local_6;
            share = (_e362 * _e371);
            let _e373 = share;
            let _e374 = texel_1;
            let _e375 = textureLoad(localLightDataTexture, _e374, 0i);
            let _e377 = smokeNear_1;
            smokeNear_1 = (_e377 + (_e375 * _e373));
            let _e379 = share;
            let _e380 = texel_1;
            let _e382 = textureLoad(localLightDataTexture, (_e380 + vec2<i32>(1i, 0i)), 0i);
            let _e384 = smokeFar_1;
            smokeFar_1 = (_e384 + (_e382 * _e379));
            continue;
        } else {
            break;
        }
        continuing {
            let _e386 = n;
            n = (_e386 + 1i);
        }
    }
    let _e388 = smokeNear_1;
    param_1 = _e388;
    let _e389 = smokeFar_1;
    param_2 = _e389;
    let _e390 = at_2;
    param_3 = _e390;
    let _e391 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e391;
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

    let _e263 = unnamed.cascadeView[3u];
    count = i32(_e263);
    let _e265 = count;
    if (_e265 == 0i) {
        let _e269 = unnamed_1.fogMatrices[1i];
        let _e270 = (*p_2);
        c_1 = (_e269 * vec4<f32>(_e270.x, _e270.y, _e270.z, 1f));
        let _e276 = c_1;
        let _e279 = c_1[3u];
        q = (_e276.xyz / vec3(_e279));
        let _e282 = q;
        uv_1 = ((_e282.xy * 0.5f) + vec2(0.5f));
        let _e288 = uv_1[1u];
        uv_1[1u] = (1f - _e288);
        let _e291 = uv_1;
        let _e293 = any((_e291 < vec2<f32>(0f, 0f)));
        phi_1249_ = _e293;
        if !(_e293) {
            let _e295 = uv_1;
            phi_1249_ = any((_e295 > vec2<f32>(1f, 1f)));
        }
        let _e299 = phi_1249_;
        phi_1256_ = _e299;
        if !(_e299) {
            let _e302 = q[2u];
            phi_1256_ = (_e302 > 1f);
        }
        let _e305 = phi_1256_;
        if _e305 {
            return 1f;
        }
        let _e307 = q[2u];
        let _e309 = uv_1;
        let _e310 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e309, 0f);
        return step((_e307 - 0.0015f), _e310.x);
    }
    let _e313 = (*p_2);
    let _e316 = unnamed_1.fogData[0i];
    let _e320 = unnamed.cascadeView;
    depth_1 = dot((_e313 - _e316.xyz), _e320.xyz);
    i = 0i;
    loop {
        let _e323 = i;
        if (_e323 < 4i) {
            let _e325 = i;
            let _e326 = count;
            if (_e325 >= _e326) {
                break;
            }
            let _e328 = depth_1;
            let _e329 = i;
            let _e332 = unnamed.cascadeSplits[_e329];
            if (_e328 > _e332) {
                continue;
            }
            let _e334 = i;
            let _e337 = unnamed.cascadeMatrices[_e334];
            let _e338 = (*p_2);
            c_2 = (_e337 * vec4<f32>(_e338.x, _e338.y, _e338.z, 1f));
            let _e344 = c_2;
            uv_2 = ((_e344.xy * 0.5f) + vec2(0.5f));
            let _e350 = uv_2[1u];
            uv_2[1u] = (1f - _e350);
            let _e353 = uv_2;
            let _e355 = any((_e353 < vec2<f32>(0f, 0f)));
            phi_1335_ = _e355;
            if !(_e355) {
                let _e357 = uv_2;
                phi_1335_ = any((_e357 > vec2<f32>(1f, 1f)));
            }
            let _e361 = phi_1335_;
            phi_1342_ = _e361;
            if !(_e361) {
                let _e364 = c_2[2u];
                phi_1342_ = (_e364 > 1f);
            }
            let _e367 = phi_1342_;
            if _e367 {
                return 1f;
            }
            let _e369 = c_2[2u];
            let _e370 = i;
            let _e373 = unnamed.cascadeTexels[_e370];
            let _e375 = i;
            let _e378 = unnamed.cascadeDepths[_e375];
            z = (_e369 - ((1.5f * _e373) / _e378));
            let _e381 = z;
            let _e382 = i;
            let _e385 = uv_2[0u];
            let _e387 = count;
            let _e391 = uv_2[1u];
            let _e393 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e382) + _e385) / f32(_e387)), _e391), 0f);
            return step(_e381, _e393.x);
        } else {
            break;
        }
        continuing {
            let _e396 = i;
            i = (_e396 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1901_: bool;

    let _e253 = (*ray);
    a_1 = abs(_e253);
    let _e256 = a_1[0u];
    let _e258 = a_1[1u];
    let _e259 = (_e256 >= _e258);
    phi_1901_ = _e259;
    if _e259 {
        let _e261 = a_1[0u];
        let _e263 = a_1[2u];
        phi_1901_ = (_e261 >= _e263);
    }
    let _e266 = phi_1901_;
    if _e266 {
        let _e268 = (*ray)[0u];
        return select(1i, 0i, (_e268 >= 0f));
    }
    let _e272 = a_1[1u];
    let _e274 = a_1[2u];
    if (_e272 >= _e274) {
        let _e277 = (*ray)[1u];
        return select(3i, 2i, (_e277 >= 0f));
    }
    let _e281 = (*ray)[2u];
    return select(5i, 4i, (_e281 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e252 = (*index);
    let _e254 = (*index);
    let _e258 = textureLoad(localLightDataTexture, vec2<i32>((_e252 & 255i), (_e254 >> u32(8i))), 0i);
    return _e258;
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

    let _e279 = unnamed.localLights[1i][3u];
    let _e281 = (*i_1);
    let _e285 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e279) + (3i * (_e281 - i32(_e285))));
    let _e290 = (*ray_1);
    let _e292 = smokeMore;
    param_4 = (_e292 + 1i);
    let _e294 = lightTexel_u0028_i1_u003b((&param_4));
    let _e297 = smokeMore;
    param_5 = (_e297 + 2i);
    let _e299 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e290) - _e294.w) * _e299.w);
    let _e302 = at_3;
    if (_e302 <= 0f) {
        return 1f;
    }
    let _e304 = (*ray_1);
    let _e306 = (*ray_1)[0u];
    let _e309 = (*ray_1)[1u];
    let _e313 = (*ray_1)[2u];
    o = (_e304 / vec3(max(((abs(_e306) + abs(_e309)) + abs(_e313)), 0.000000001f)));
    let _e320 = o[2u];
    if (_e320 >= 0f) {
        let _e322 = o;
        local_7 = _e322.xy;
    } else {
        let _e324 = o;
        let _e330 = o[0u];
        let _e334 = o[1u];
        local_7 = ((vec2(1f) - abs(_e324.yx)) * vec2<f32>(select(-1f, 1f, (_e330 >= 0f)), select(-1f, 1f, (_e334 >= 0f))));
    }
    let _e339 = local_7;
    q_1 = _e339;
    let _e340 = q_1;
    uv_3 = ((((_e340 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e347 = uv_3;
    first = floor(_e347);
    let _e349 = uv_3;
    let _e350 = first;
    f_2 = (_e349 - _e350);
    let _e355 = unnamed.smokeMap[3i][0u];
    let _e357 = (*smokeSlot);
    let _e370 = unnamed.smokeMap[3i][1u];
    let _e372 = (*smokeSlot);
    origin = vec2<i32>((i32(_e355) + (128i * (_e357 - (i32(floor((f32(_e357) / f32(2i)))) * 2i)))), (i32(_e370) + (64i * (_e372 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e377 = n_1;
        if (_e377 < 4i) {
            let _e379 = n_1;
            let _e381 = n_1;
            smokeStep_1 = vec2<i32>((_e379 & 1i), (_e381 >> u32(1i)));
            let _e385 = first;
            let _e387 = smokeStep_1;
            texel_2 = (vec2<i32>(_e385) + _e387);
            let _e390 = smokeStep_1[0u];
            if (_e390 == 1i) {
                let _e393 = f_2[0u];
                local_8 = _e393;
            } else {
                let _e395 = f_2[0u];
                local_8 = (1f - _e395);
            }
            let _e397 = local_8;
            let _e399 = smokeStep_1[1u];
            if (_e399 == 1i) {
                let _e402 = f_2[1u];
                local_9 = _e402;
            } else {
                let _e404 = f_2[1u];
                local_9 = (1f - _e404);
            }
            let _e406 = local_9;
            share_1 = (_e397 * _e406);
            let _e409 = texel_2[0u];
            let _e410 = (_e409 < 0i);
            phi_1818_ = _e410;
            if !(_e410) {
                let _e413 = texel_2[0u];
                phi_1818_ = (_e413 > 63i);
            }
            let _e416 = phi_1818_;
            if _e416 {
                let _e418 = texel_2[0u];
                let _e421 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e418, 0i, 63i), (63i - _e421));
            }
            let _e425 = texel_2[1u];
            let _e426 = (_e425 < 0i);
            phi_1837_ = _e426;
            if !(_e426) {
                let _e429 = texel_2[1u];
                phi_1837_ = (_e429 > 63i);
            }
            let _e432 = phi_1837_;
            if _e432 {
                let _e434 = texel_2[0u];
                let _e437 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e434), clamp(_e437, 0i, 63i));
            }
            let _e440 = origin;
            let _e441 = texel_2;
            texel_2 = (_e440 + (clamp(_e441, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e445 = share_1;
            let _e446 = texel_2;
            let _e447 = textureLoad(localLightDataTexture, _e446, 0i);
            let _e449 = smokeNear_2;
            smokeNear_2 = (_e449 + (_e447 * _e445));
            let _e451 = share_1;
            let _e452 = texel_2;
            let _e454 = textureLoad(localLightDataTexture, (_e452 + vec2<i32>(1i, 0i)), 0i);
            let _e456 = smokeFar_2;
            smokeFar_2 = (_e456 + (_e454 * _e451));
            continue;
        } else {
            break;
        }
        continuing {
            let _e458 = n_1;
            n_1 = (_e458 + 1i);
        }
    }
    let _e460 = smokeNear_2;
    param_6 = _e460;
    let _e461 = smokeFar_2;
    param_7 = _e461;
    let _e462 = at_3;
    param_8 = _e462;
    let _e463 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e463;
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

    let _e282 = (*kind);
    if (abs((_e282 - 0.5f)) > 1f) {
        let _e289 = unnamed.localLights[1i][3u];
        let _e291 = (*i_2);
        let _e295 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e289) + (3i * (_e291 - i32(_e295))));
        let _e300 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e300;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e301 = local_10;
    more = _e301;
    phi_1956_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e304 = more[3u];
        phi_1956_ = (_e304 <= 0.5f);
    }
    let _e307 = phi_1956_;
    if _e307 {
        local_11 = 1f;
    } else {
        let _e309 = more[3u];
        let _e312 = (*p_3);
        let _e313 = (*position);
        let _e315 = (*i_2);
        param_10 = _e315;
        param_11 = (i32(_e309) - 1i);
        param_12 = (_e312 - _e313);
        let _e316 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e316;
    }
    let _e317 = local_11;
    seen = _e317;
    let _e318 = (*setting);
    if (_e318 <= 0.5f) {
        let _e320 = seen;
        return _e320;
    }
    let _e321 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e321);
    let _e324 = size[0u];
    edge = (_e324 / 6i);
    let _e326 = (*setting);
    slot = (i32(_e326) - 1i);
    let _e330 = size[1u];
    let _e331 = edge;
    rows = (_e330 / _e331);
    let _e333 = (*kind);
    let _e334 = (_e333 > 0.5f);
    phi_2009_ = _e334;
    if _e334 {
        let _e336 = more[2u];
        phi_2009_ = (_e336 <= 0f);
    }
    let _e339 = phi_2009_;
    if _e339 {
        local_12 = 0i;
    } else {
        let _e340 = (*p_3);
        let _e341 = (*position);
        param_13 = (_e340 - _e341);
        let _e343 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e343;
    }
    let _e344 = local_12;
    face = _e344;
    let _e345 = slot;
    let _e346 = rows;
    let _e348 = face;
    let _e350 = slot;
    let _e351 = rows;
    cell = vec2<i32>(((_e345 / _e346) + _e348), (_e350 - (i32(floor((f32(_e350) / f32(_e351)))) * _e351)));
    let _e363 = unnamed.localLights[0i][0u];
    let _e367 = cell[1u];
    let _e370 = cell[0u];
    at_4 = ((4i * i32(_e363)) + (4i * ((6i * _e367) + _e370)));
    let _e374 = at_4;
    param_14 = _e374;
    let _e375 = lightTexel_u0028_i1_u003b((&param_14));
    let _e376 = at_4;
    param_15 = (_e376 + 1i);
    let _e378 = lightTexel_u0028_i1_u003b((&param_15));
    let _e379 = at_4;
    param_16 = (_e379 + 2i);
    let _e381 = lightTexel_u0028_i1_u003b((&param_16));
    let _e382 = at_4;
    param_17 = (_e382 + 3i);
    let _e384 = lightTexel_u0028_i1_u003b((&param_17));
    let _e406 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e375.x, _e375.y, _e375.z, _e375.w), vec4<f32>(_e378.x, _e378.y, _e378.z, _e378.w), vec4<f32>(_e381.x, _e381.y, _e381.z, _e381.w), vec4<f32>(_e384.x, _e384.y, _e384.z, _e384.w)) * vec4<f32>(_e406.x, _e406.y, _e406.z, 1f));
    let _e413 = clip[3u];
    if (_e413 <= 0f) {
        let _e415 = seen;
        return _e415;
    }
    let _e416 = clip;
    let _e419 = clip[3u];
    q_2 = (_e416.xyz / vec3(_e419));
    let _e423 = q_2[2u];
    let _e424 = (_e423 < 0f);
    phi_2109_ = _e424;
    if !(_e424) {
        let _e427 = q_2[2u];
        phi_2109_ = (_e427 > 1f);
    }
    let _e430 = phi_2109_;
    phi_2120_ = _e430;
    if !(_e430) {
        let _e432 = q_2;
        phi_2120_ = any((abs(_e432.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e438 = phi_2120_;
    if _e438 {
        let _e439 = seen;
        return _e439;
    }
    let _e440 = q_2;
    uv_4 = ((_e440.xy * 0.5f) + vec2(0.5f));
    let _e446 = uv_4[1u];
    uv_4[1u] = (1f - _e446);
    let _e449 = uv_4;
    let _e450 = edge;
    let _e454 = edge;
    texel_3 = clamp(vec2<i32>((_e449 * f32(_e450))), vec2<i32>(0i, 0i), vec2((_e454 - 1i)));
    let _e459 = q_2[2u];
    let _e460 = edge;
    let _e461 = cell;
    let _e464 = texel_3;
    let _e466 = textureLoad(localShadowMapTexture, ((vec2(_e460) * _e461) + _e464), 0i);
    lit = step(_e459, _e466.x);
    let _e469 = seen;
    let _e470 = lit;
    let _e471 = (*setting);
    return (_e469 * mix(_e470, 1f, fract(_e471)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e254 = (*g);
    let _e255 = (*g);
    let _e258 = (*g);
    let _e260 = (*c_3);
    d = ((1f + (_e254 * _e255)) - ((2f * _e258) * _e260));
    let _e263 = (*g);
    let _e264 = (*g);
    let _e267 = d;
    let _e269 = d;
    return ((1f - (_e263 * _e264)) / ((12.566371f * _e267) * sqrt(_e269)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e257 = (*mean);
    even = length(_e257);
    let _e259 = (*g_1);
    let _e260 = even;
    let _e262 = (*ray_2);
    let _e263 = (*mean);
    let _e266 = even;
    param_18 = (_e259 * _e260);
    param_19 = (-(dot(_e262, _e263)) / max(_e266, 0.000001f));
    let _e269 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e269;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e256 = (*a_2);
    let _e257 = (*b);
    across = cross(_e256, _e257);
    let _e259 = across;
    sine = length(_e259);
    let _e261 = sine;
    if (_e261 > 0.0000001f) {
        let _e263 = across;
        let _e264 = sine;
        let _e265 = (*a_2);
        let _e266 = (*b);
        let _e270 = sine;
        local_13 = (_e263 * ((0.5f * atan2(_e264, dot(_e265, _e266))) / _e270));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e273 = local_13;
    return _e273;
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

    let _e281 = (*axis);
    let _e282 = (*offset);
    ahead = dot(_e281, _e282);
    let _e284 = (*offset);
    let _e285 = (*offset);
    d2_ = dot(_e284, _e285);
    let _e287 = ahead;
    if (_e287 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e289 = (*side_2);
    wide = length(_e289);
    let _e291 = (*rise);
    tall = length(_e291);
    let _e293 = d2_;
    let _e294 = wide;
    let _e295 = wide;
    let _e297 = tall;
    let _e298 = tall;
    if (_e293 > (400f * max((_e294 * _e295), (_e297 * _e298)))) {
        let _e303 = (*offset);
        let _e304 = ahead;
        let _e305 = d2_;
        let _e311 = d2_;
        return (vec4<f32>(_e303.x, _e303.y, _e303.z, (_e304 / _e305)) * inverseSqrt(_e311));
    }
    let _e314 = (*offset);
    let _e315 = (*side_2);
    let _e317 = wide;
    x = (dot(_e314, _e315) / _e317);
    let _e319 = (*offset);
    let _e320 = (*rise);
    let _e322 = tall;
    y = (dot(_e319, _e320) / _e322);
    let _e324 = x;
    let _e325 = wide;
    let _e327 = x;
    let _e328 = wide;
    u = vec2<f32>((_e324 - _e325), (_e327 + _e328));
    let _e331 = y;
    let _e332 = tall;
    let _e334 = y;
    let _e335 = tall;
    v = vec2<f32>((_e331 - _e332), (_e334 + _e335));
    let _e338 = u;
    across_1 = _e338.xyxy;
    let _e340 = v;
    up = _e340.xxyy;
    let _e342 = across_1;
    let _e343 = up;
    let _e345 = ahead;
    let _e346 = across_1;
    let _e347 = across_1;
    let _e349 = up;
    let _e350 = up;
    let _e353 = ahead;
    let _e354 = ahead;
    corner_1 = atan(((_e342 * _e343) / (sqrt((((_e346 * _e347) + (_e349 * _e350)) + vec4((_e353 * _e354)))) * _e345)));
    let _e363 = corner_1[0u];
    let _e365 = corner_1[1u];
    let _e368 = corner_1[2u];
    let _e371 = corner_1[3u];
    angle = max((((_e363 - _e365) - _e368) + _e371), 0.000000001f);
    let _e374 = (*offset);
    let _e375 = (*side_2);
    let _e377 = (*rise);
    a_3 = normalize(((_e374 - _e375) - _e377));
    let _e380 = (*offset);
    let _e381 = (*side_2);
    let _e383 = (*rise);
    b_1 = normalize(((_e380 + _e381) - _e383));
    let _e386 = (*offset);
    let _e387 = (*side_2);
    let _e389 = (*rise);
    c_4 = normalize(((_e386 + _e387) + _e389));
    let _e392 = (*offset);
    let _e393 = (*side_2);
    let _e395 = (*rise);
    d_1 = normalize(((_e392 - _e393) + _e395));
    let _e398 = a_3;
    param_20 = _e398;
    let _e399 = b_1;
    param_21 = _e399;
    let _e400 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e401 = b_1;
    param_22 = _e401;
    let _e402 = c_4;
    param_23 = _e402;
    let _e403 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e405 = c_4;
    param_24 = _e405;
    let _e406 = d_1;
    param_25 = _e406;
    let _e407 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e409 = d_1;
    param_26 = _e409;
    let _e410 = a_3;
    param_27 = _e410;
    let _e411 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e400 + _e403) + _e407) + _e411);
    let _e413 = flow;
    let _e414 = (*axis);
    let _e418 = flow;
    flow = (_e418 * select(1f, -1f, (dot(_e413, _e414) < 0f)));
    let _e420 = flow;
    let _e421 = angle;
    let _e422 = flow;
    let _e426 = (_e420 / vec3(max(_e421, length(_e422))));
    let _e427 = angle;
    let _e428 = (*size_1);
    return vec4<f32>(_e426.x, _e426.y, _e426.z, min((_e427 / _e428), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e257 = (*kind_1);
    if (abs((_e257 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e264 = unnamed.localLights[1i][3u];
    let _e266 = (*i_3);
    let _e270 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e264) + (3i * (_e266 - i32(_e270))));
    let _e275 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e275.y;
    let _e277 = power;
    if (_e277 == 0f) {
        local_14 = 1f;
    } else {
        let _e279 = (*d2_1);
        let _e281 = power;
        local_14 = pow(max(_e279, 0.0001f), _e281);
    }
    let _e283 = local_14;
    return _e283;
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

    let _e320 = unnamed.localLights[0i][0u];
    if (_e320 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e324 = unnamed.localLights[1i];
    grid = _e324;
    let _e327 = unnamed.localLights[2i];
    slices = _e327;
    let _e328 = (*range);
    let _e330 = slices[0u];
    if (_e328 <= _e330) {
        local_15 = 0i;
    } else {
        let _e332 = (*range);
        let _e334 = slices[0u];
        let _e338 = slices[1u];
        local_15 = i32(floor((log((_e332 / _e334)) * _e338)));
    }
    let _e342 = local_15;
    slice = _e342;
    let _e343 = slice;
    let _e345 = grid[2u];
    if (_e343 >= i32(_e345)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e348 = slice;
    let _e350 = grid[1u];
    let _e354 = (*tile)[1u];
    let _e357 = grid[0u];
    let _e361 = (*tile)[0u];
    cluster = ((((_e348 * i32(_e350)) + _e354) * i32(_e357)) + _e361);
    let _e364 = grid[3u];
    let _e366 = cluster;
    param_29 = (i32(_e364) + (_e366 / 2i));
    let _e369 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e369;
    let _e370 = cluster;
    if ((_e370 & 1i) == 0i) {
        let _e373 = ranges;
        local_16 = _e373.xy;
    } else {
        let _e375 = ranges;
        local_16 = _e375.zw;
    }
    let _e377 = local_16;
    entry = _e377;
    let _e379 = entry[0u];
    first_1 = i32(_e379);
    let _e382 = entry[1u];
    count_1 = i32(_e382);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e384 = k_1;
        let _e385 = count_1;
        if (_e384 < _e385) {
            let _e387 = first_1;
            let _e388 = k_1;
            item = (_e387 + _e388);
            let _e391 = slices[2u];
            let _e393 = item;
            param_30 = (i32(_e391) + (_e393 / 4i));
            let _e396 = lightTexel_u0028_i1_u003b((&param_30));
            let _e397 = item;
            let _e398 = (_e397 & 3i);
            i_4 = i32(select(select(select(_e396[0i], _e396[1i], (1i == _e398)), _e396[2i], (2i == _e398)), _e396[3i], (3i == _e398)));
            let _e414 = i_4;
            param_31 = (4i * _e414);
            let _e416 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e416;
            let _e417 = i_4;
            param_32 = ((4i * _e417) + 1i);
            let _e420 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e420;
            let _e421 = source;
            let _e423 = (*p_4);
            delta = (_e421.xyz - _e423);
            let _e425 = delta;
            let _e426 = delta;
            d2_2 = dot(_e425, _e426);
            let _e429 = source[3u];
            let _e431 = source[3u];
            r2_ = (_e429 * _e431);
            let _e433 = d2_2;
            let _e435 = d2_2;
            let _e436 = r2_;
            if ((_e433 <= 0.00000000000000000001f) || (_e435 >= _e436)) {
                continue;
            }
            let _e439 = delta;
            let _e440 = d2_2;
            toward = (_e439 * inverseSqrt(_e440));
            scattered = 0f;
            let _e443 = d2_2;
            let _e444 = r2_;
            ratio = (_e443 / _e444);
            let _e446 = ratio;
            let _e447 = ratio;
            cutoff = max(0f, (1f - (_e446 * _e447)));
            let _e451 = cutoff;
            let _e452 = cutoff;
            let _e454 = d2_2;
            let _e457 = i_4;
            param_33 = _e457;
            let _e459 = intensity[3u];
            param_34 = _e459;
            let _e460 = d2_2;
            param_35 = _e460;
            let _e461 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e451 * _e452) / max(_e454, 0.01f)) * _e461);
            let _e463 = i_4;
            param_36 = ((4i * _e463) + 3i);
            let _e466 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e466;
            let _e468 = grid[3u];
            let _e470 = i_4;
            let _e474 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e468) + (3i * (_e470 - i32(_e474))));
            let _e480 = intensity[3u];
            if (_e480 > 1.5f) {
                let _e482 = more_1;
                param_37 = _e482;
                let _e483 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e483.z;
            } else {
                local_17 = 0f;
            }
            let _e485 = local_17;
            size_2 = _e485;
            let _e486 = size_2;
            if (_e486 > 0f) {
                let _e488 = i_4;
                param_38 = ((4i * _e488) + 2i);
                let _e491 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e491.xyz;
                let _e493 = delta;
                let _e495 = more_1;
                param_39 = (_e495 + 1i);
                let _e497 = lightTexel_u0028_i1_u003b((&param_39));
                let _e498 = more_1;
                param_40 = (_e498 + 2i);
                let _e500 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e493);
                let _e501 = axis_1;
                param_42 = _e501;
                param_43 = _e497.xyz;
                param_44 = _e500.xyz;
                let _e504 = size_2;
                param_45 = _e504;
                let _e505 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e505;
                let _e507 = glow[3u];
                if (_e507 <= 0f) {
                    continue;
                }
                let _e509 = d2_2;
                let _e512 = glow[3u];
                let _e514 = attenuation;
                attenuation = (_e514 * (max(_e509, 0.01f) * _e512));
                let _e516 = (*g_2);
                param_46 = _e516;
                let _e517 = (*ray_3);
                param_47 = _e517;
                let _e518 = glow;
                param_48 = _e518.xyz;
                let _e520 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e520;
            } else {
                let _e522 = intensity[3u];
                if (_e522 > 0.5f) {
                    let _e524 = i_4;
                    param_49 = ((4i * _e524) + 2i);
                    let _e527 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e527;
                    let _e528 = cone;
                    let _e530 = toward;
                    angle_1 = dot(_e528.xyz, -(_e530));
                    let _e533 = angle_1;
                    let _e535 = cone[3u];
                    if (_e533 <= _e535) {
                        continue;
                    }
                    let _e538 = settings[0u];
                    let _e540 = cone[3u];
                    if (_e538 > _e540) {
                        let _e543 = cone[3u];
                        let _e545 = settings[0u];
                        let _e546 = angle_1;
                        let _e548 = attenuation;
                        attenuation = (_e548 * smoothstep(_e543, _e545, _e546));
                    }
                }
            }
            let _e551 = settings[2u];
            let _e552 = size_2;
            if (_e552 > 0f) {
                let _e554 = scattered;
                local_18 = _e554;
            } else {
                let _e555 = (*ray_3);
                let _e556 = toward;
                let _e558 = (*g_2);
                param_50 = _e558;
                param_51 = dot(_e555, _e556);
                let _e559 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e559;
            }
            let _e560 = local_18;
            let _e562 = attenuation;
            attenuation = (_e562 * (_e551 * _e560));
            let _e564 = attenuation;
            let _e565 = (_e564 > 0f);
            phi_2797_ = _e565;
            if _e565 {
                let _e567 = settings[1u];
                phi_2797_ = (_e567 > 0.5f);
            }
            let _e570 = phi_2797_;
            if _e570 {
                let _e571 = i_4;
                param_52 = _e571;
                let _e573 = settings[1u];
                param_53 = _e573;
                let _e575 = intensity[3u];
                param_54 = _e575;
                let _e576 = source;
                param_55 = _e576.xyz;
                let _e578 = (*p_4);
                param_56 = _e578;
                let _e579 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e580 = attenuation;
                attenuation = (_e580 * _e579);
            }
            let _e582 = intensity;
            let _e584 = attenuation;
            let _e586 = sum;
            sum = (_e586 + (_e582.xyz * _e584));
            continue;
        } else {
            break;
        }
        continuing {
            let _e588 = k_1;
            k_1 = (_e588 + 1i);
        }
    }
    let _e590 = sum;
    return _e590;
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

    let _e274 = unnamed_1.fogData[5i];
    let _e280 = unnamed.weatherData[1i][2u];
    let _e283 = unnamed.weatherData[3i];
    sky = ((_e274.xyz * 3.1415927f) + (_e283.xyz * _e280));
    let _e290 = unnamed_1.fogData[4i][1u];
    if (_e290 > 0f) {
        let _e295 = unnamed_1.fogData[4i][1u];
        let _e297 = (*p_5);
        param_57 = _e297;
        let _e298 = (*t);
        param_58 = _e298;
        let _e299 = (*tile_1);
        param_59 = _e299;
        let _e300 = (*ray_4);
        param_60 = _e300;
        param_61 = 0f;
        let _e301 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e303 = sky;
        sky = (_e303 + (_e301 * (_e295 * 4f)));
    }
    let _e306 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e306, 0f));
    let _e309 = lit_1;
    if (_e309 > 0f) {
        let _e311 = (*p_5);
        param_62 = _e311;
        let _e312 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e313 = (*p_5);
        param_63 = _e313;
        let _e314 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e316 = lit_1;
        lit_1 = (_e316 * (_e312 * _e314));
    }
    let _e318 = (*clouds);
    let _e319 = lit_1;
    if (_e318 && (_e319 > 0f)) {
        let _e322 = (*p_5);
        param_64 = _e322;
        let _e323 = (*l_1);
        param_65 = _e323;
        let _e325 = unnamed.cloudLayer;
        param_66 = _e325;
        let _e327 = unnamed.cloudMap;
        param_67 = _e327;
        let _e328 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e329 = lit_1;
        lit_1 = (_e329 * _e328);
    }
    let _e333 = unnamed.weatherData[20i];
    let _e335 = sky;
    let _e336 = (*sun);
    let _e337 = lit_1;
    let _e341 = unnamed_1.fogData[48i];
    return (_e333.xyz * (_e335 + (_e341.xyz * (_e336 * _e337))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e257 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e257);
    let _e259 = side_3;
    let _e261 = (*at_5);
    (*at_5) = (_e261 & vec2((_e259 - 1i)));
    let _e264 = (*layer_1);
    let _e265 = side_3;
    let _e271 = (*at_5)[0u];
    let _e276 = (*at_5)[1u];
    let _e278 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e264 * (_e265 >> u32(2i)))) + (_e271 >> u32(2i))), _e276), 0i);
    let _e280 = (*at_5)[0u];
    let _e281 = (_e280 & 3i);
    return select(select(select(_e278[0i], _e278[1i], (1i == _e281)), _e278[2i], (2i == _e281)), _e278[3i], (3i == _e281));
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

    let _e272 = (*layer_2);
    if (_e272 == 0i) {
        let _e277 = unnamed.rainMap[2i][2u];
        local_19 = _e277;
    } else {
        let _e281 = unnamed.rainMap[2i][3u];
        local_19 = _e281;
    }
    let _e282 = local_19;
    if (_e282 < 0.5f) {
        return 0f;
    }
    let _e284 = (*layer_2);
    let _e287 = unnamed.rainMap[_e284];
    window = _e287;
    let _e288 = (*p_6);
    let _e290 = window;
    let _e293 = (*p_6)[1u];
    let _e299 = unnamed.rainMap[2i][0u];
    let _e302 = (*n_2);
    at_6 = ((((_e288.xz + (_e290.zw * _e293)) / vec2(_e299)) + (_e302.xz * 1.5f)) - vec2(0.5f));
    let _e309 = (*p_6)[1u];
    let _e313 = unnamed.rainMap[2i][0u];
    let _e316 = (*n_2)[1u];
    height = (_e309 + ((1.5f * _e313) * _e316));
    let _e319 = at_6;
    first_2 = floor(_e319);
    let _e321 = first_2;
    let _e322 = window;
    inside_1 = (_e321 - _e322.xy);
    let _e325 = inside_1;
    let _e327 = any((_e325 < vec2<f32>(0f, 0f)));
    phi_831_ = _e327;
    if !(_e327) {
        let _e329 = inside_1;
        let _e333 = unnamed.rainMap[2i][1u];
        phi_831_ = any((_e329 >= vec2((_e333 - 1f))));
    }
    let _e339 = phi_831_;
    if _e339 {
        return 0f;
    }
    let _e340 = first_2;
    texel_4 = vec2<i32>(_e340);
    let _e342 = at_6;
    let _e343 = first_2;
    f_3 = (_e342 - _e343);
    let _e345 = texel_4;
    param_68 = _e345;
    let _e346 = (*layer_2);
    param_69 = _e346;
    let _e347 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e348 = texel_4;
    param_70 = (_e348 + vec2<i32>(1i, 0i));
    let _e350 = (*layer_2);
    param_71 = _e350;
    let _e351 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e352 = texel_4;
    param_72 = (_e352 + vec2<i32>(0i, 1i));
    let _e354 = (*layer_2);
    param_73 = _e354;
    let _e355 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e356 = texel_4;
    param_74 = (_e356 + vec2<i32>(1i, 1i));
    let _e358 = (*layer_2);
    param_75 = _e358;
    let _e359 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e347, _e351, _e355, _e359);
    let _e361 = above;
    let _e362 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e361 > vec4(_e362)));
    let _e367 = covered[0u];
    let _e369 = covered[1u];
    let _e371 = f_3[0u];
    let _e374 = covered[2u];
    let _e376 = covered[3u];
    let _e378 = f_3[0u];
    let _e381 = f_3[1u];
    return mix(mix(_e367, _e369, _e371), mix(_e374, _e376, _e378), _e381);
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

    let _e265 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e265);
    let _e269 = unnamed.weatherData[2i];
    let _e274 = unnamed.weatherData[3i][3u];
    slant = (_e269.xy / vec2(max(_e274, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e278 = i_5;
        if (_e278 < 8i) {
            let _e280 = i_5;
            let _e281 = count_2;
            if (_e280 >= _e281) {
                break;
            }
            let _e283 = i_5;
            let _e288 = unnamed.weatherData[(4i + (2i * _e283))];
            lo = _e288.xyz;
            let _e290 = i_5;
            let _e295 = unnamed.weatherData[(5i + (2i * _e290))];
            hi = _e295.xyz;
            let _e298 = lo[1u];
            let _e300 = (*p_7)[1u];
            h_1 = (_e298 - _e300);
            let _e302 = h_1;
            if (_e302 < 0f) {
                continue;
            }
            let _e304 = (*p_7);
            let _e306 = slant;
            let _e307 = h_1;
            q_3 = (_e304.xz - (_e306 * _e307));
            let _e311 = q_3[0u];
            let _e313 = lo[0u];
            let _e316 = hi[0u];
            let _e318 = q_3[0u];
            let _e322 = q_3[1u];
            let _e324 = lo[2u];
            let _e327 = hi[2u];
            let _e329 = q_3[1u];
            inside_2 = min(min((_e311 - _e313), (_e316 - _e318)), min((_e322 - _e324), (_e327 - _e329)));
            let _e333 = h_1;
            edge_1 = (0.08f + (0.03f * _e333));
            let _e336 = cover;
            let _e337 = edge_1;
            let _e339 = edge_1;
            let _e340 = inside_2;
            cover = max(_e336, smoothstep(-(_e337), _e339, _e340));
            continue;
        } else {
            break;
        }
        continuing {
            let _e343 = i_5;
            i_5 = (_e343 + 1i);
        }
    }
    let _e345 = cover;
    return _e345;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e257 = (*p_8);
    param_76 = _e257;
    let _e258 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e259 = (*p_8);
    param_77 = _e259;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e260 = (*layer_3);
    param_79 = _e260;
    let _e261 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e258, _e261);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e253 = (*p_9);
    a_4 = fract((_e253.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e257 = a_4;
    let _e258 = a_4;
    let _e263 = a_4;
    a_4 = (_e263 + vec3(dot(_e257, (_e258.yzx + vec3(33.33f)))));
    let _e267 = a_4[0u];
    let _e269 = a_4[1u];
    let _e272 = a_4[2u];
    return fract(((_e267 + _e269) * _e272));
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
    var phi_4032_: bool;
    var phi_4066_: bool;
    var phi_4249_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e341 = unnamed.weatherData[21i][0u];
    rain = _e341;
    let _e345 = unnamed.weatherData[21i][1u];
    snow = _e345;
    let _e349 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e349) * 1.001f), 1f);
    let _e356 = unnamed.weatherData[21i][2u];
    deep = (floor(_e356) / 16f);
    let _e362 = unnamed.weatherData[21i][3u];
    varied = _e362;
    let _e363 = (*ray_5);
    let _e365 = (*ray_5);
    flat2_ = dot(_e363.xz, _e365.xz);
    let _e368 = rain;
    let _e369 = snow;
    let _e372 = flat2_;
    if (((_e368 + _e369) <= 0f) || (_e372 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e375 = flat2_;
    flatLength = sqrt(_e375);
    let _e378 = (*ray_5)[2u];
    let _e380 = (*ray_5)[0u];
    angle_2 = atan2(_e378, _e380);
    let _e383 = (*ray_5)[2u];
    let _e386 = (*ray_5)[0u];
    let _e388 = flatLength;
    tangent = (vec2<f32>(-(_e383), _e386) / vec2(_e388));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e391 = layer_4;
        if (_e391 < 6i) {
            let _e393 = layer_4;
            radius = (1.5f * exp2(f32(_e393)));
            let _e397 = radius;
            let _e398 = flatLength;
            t_1 = (_e397 / _e398);
            let _e400 = t_1;
            let _e401 = (*dist);
            if (_e400 >= _e401) {
                break;
            }
            let _e403 = (*eye);
            let _e404 = (*ray_5);
            let _e405 = t_1;
            p_10 = (_e403 + (_e404 * _e405));
            let _e408 = angle_2;
            let _e409 = radius;
            u_1 = (_e408 * _e409);
            let _e411 = layer_4;
            seed = (f32(_e411) * 13.7f);
            let _e415 = p_10[1u];
            let _e417 = (*eye)[1u];
            let _e421 = unnamed.weatherData[2i];
            let _e423 = tangent;
            lean = ((_e415 - _e417) * dot(_e421.xy, _e423));
            let _e427 = p_10[1u];
            let _e429 = (*eye)[1u];
            let _e433 = unnamed.weatherData[2i];
            let _e435 = (*ray_5);
            let _e439 = flatLength;
            let _e440 = radius;
            turn = (((_e427 - _e429) * dot(_e433.xy, _e435.xz)) / (_e439 * _e440));
            let _e443 = covered_1;
            let _e445 = (*clearing);
            let _e447 = t_1;
            let _e448 = (*limit);
            seen_1 = ((1f - _e443) * pow(max(_e445, 0.000001f), min((_e447 / _e448), 1f)));
            let _e453 = rain;
            if (_e453 > 0f) {
                let _e455 = layer_4;
                off = (f32(_e455) / 5f);
                let _e458 = heavy;
                let _e461 = off;
                let _e463 = deep;
                streak = mix((0.5f + (0.55f * _e458)), mix(0.24f, 0.85f, _e461), _e463);
                let _e465 = radius;
                let _e467 = deep;
                let _e469 = radius;
                let _e472 = heavy;
                around = floor(((6.2831855f * _e465) / ((0.09f + (mix(0.02f, 0.014f, _e467) * _e469)) / (1f + (0.8f * _e472)))));
                let _e478 = radius;
                let _e480 = around;
                width = ((6.2831855f * _e478) / _e480);
                let _e482 = u_1;
                let _e483 = lean;
                let _e486 = width;
                x_1 = ((_e482 + (_e483 / 9f)) / _e486);
                let _e488 = x_1;
                let _e489 = floor(_e488);
                let _e490 = around;
                column = (_e489 - (floor((_e489 / _e490)) * _e490));
                let _e496 = p_10[1u];
                let _e497 = (*time_1);
                let _e501 = column;
                let _e502 = seed;
                param_80 = vec2<f32>(_e501, (_e502 + 5.3f));
                let _e505 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e496 + (9f * _e497)) / 1.2f) + _e505);
                let _e507 = column;
                let _e508 = y_1;
                let _e511 = seed;
                cell_1 = (vec2<f32>(_e507, floor(_e508)) + vec2(_e511));
                let _e514 = angle_2;
                let _e516 = (*time_1);
                let _e519 = seed;
                let _e524 = angle_2;
                let _e526 = (*time_1);
                let _e529 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e514) + (0.5f * _e516)) + _e519)))) + (0.22f * sin((((5f * _e524) - (0.8f * _e526)) + (2f * _e529)))));
                let _e535 = cell_1;
                param_81 = _e535;
                let _e536 = hash21_u0028_vf2_u003b((&param_81));
                let _e537 = rain;
                let _e538 = curtain;
                let _e541 = off;
                let _e544 = deep;
                if (_e536 < (_e537 * mix(1f, mix(0.55f, (0.5f + (0.8f * _e538)), smoothstep(0f, 0.6f, _e541)), _e544))) {
                    let _e548 = radius;
                    let _e551 = heavy;
                    let _e555 = radius;
                    let _e558 = deep;
                    real = mix(((0.0015f + (0.0005f * _e548)) * (1f + (0.5f * _e551))), (0.0017f + (0.0006f * _e555)), _e558);
                    let _e560 = real;
                    let _e561 = (*pixelAngle);
                    let _e562 = t_1;
                    let _e565 = width;
                    drawn = min(max(_e560, (_e561 * _e562)), (0.2f * _e565));
                    let _e568 = x_1;
                    let _e571 = cell_1;
                    param_82 = (_e571 + vec2(3.1f));
                    let _e574 = hash21_u0028_vf2_u003b((&param_82));
                    let _e578 = width;
                    let _e580 = drawn;
                    across_2 = ((abs(((fract(_e568) - 0.2f) - (0.6f * _e574))) * _e578) / _e580);
                    let _e582 = streak;
                    let _e583 = cell_1;
                    param_83 = (_e583 + vec2(5.9f));
                    let _e586 = hash21_u0028_vf2_u003b((&param_83));
                    let _e589 = deep;
                    long = (_e582 * mix(1f, (0.6f + (0.8f * _e586)), _e589));
                    let _e592 = y_1;
                    let _e594 = cell_1;
                    param_84 = (_e594 + vec2(7.7f));
                    let _e597 = hash21_u0028_vf2_u003b((&param_84));
                    let _e598 = long;
                    let _e604 = long;
                    along = (((fract(_e592) - (_e597 * (1f - (_e598 / 1.2f)))) * 1.2f) / _e604);
                    let _e606 = across_2;
                    let _e609 = along;
                    let _e611 = along;
                    let _e616 = real;
                    let _e617 = drawn;
                    a_5 = ((max((1f - _e606), 0f) * clamp(((5f * _e609) * (1f - _e611)), 0f, 1f)) * min((_e616 / _e617), 1f));
                    let _e621 = off;
                    let _e624 = deep;
                    let _e627 = cell_1;
                    param_85 = (_e627 + vec2(11.9f));
                    let _e630 = hash21_u0028_vf2_u003b((&param_85));
                    let _e633 = radius;
                    let _e635 = (*dist);
                    let _e636 = t_1;
                    let _e640 = turn;
                    let _e646 = a_5;
                    a_5 = (_e646 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e621)), _e624)) * (0.5f + _e630)) * smoothstep(0f, (0.1f * _e633), (_e635 - _e636))) * smoothstep(0.1f, 0.4f, abs((1f - (_e640 / 9f))))));
                    let _e648 = a_5;
                    let _e649 = (_e648 > 0f);
                    phi_4032_ = _e649;
                    if _e649 {
                        let _e650 = p_10;
                        param_86 = _e650;
                        param_87 = 0i;
                        let _e651 = airCover_u0028_vf3_u003b_i1_u003b((&param_86), (&param_87));
                        phi_4032_ = (_e651 <= 0.5f);
                    }
                    let _e654 = phi_4032_;
                    if _e654 {
                        let _e655 = a_5;
                        let _e656 = seen_1;
                        let _e658 = p_10;
                        param_88 = _e658;
                        let _e659 = t_1;
                        param_89 = _e659;
                        let _e660 = (*ray_5);
                        param_90 = _e660;
                        let _e661 = (*l_2);
                        param_91 = _e661;
                        let _e662 = (*time_1);
                        param_92 = _e662;
                        let _e663 = (*tile_2);
                        param_93 = _e663;
                        let _e664 = (*clouds_1);
                        param_94 = _e664;
                        param_95 = 0.6f;
                        let _e665 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94), (&param_95));
                        let _e667 = (*glow_1);
                        (*glow_1) = (_e667 + (_e665 * (_e655 * _e656)));
                    }
                }
            }
            let _e669 = snow;
            let _e670 = (_e669 > 0f);
            phi_4066_ = _e670;
            if _e670 {
                let _e671 = layer_4;
                let _e672 = varied;
                phi_4066_ = (_e671 < select(4i, 6i, (_e672 > 0f)));
            }
            let _e677 = phi_4066_;
            if _e677 {
                fall = 1.4f;
                let _e678 = u_1;
                let _e679 = lean;
                let _e680 = fall;
                x_2 = (_e678 + (_e679 / _e680));
                let _e684 = p_10[1u];
                let _e685 = fall;
                let _e686 = (*time_1);
                y_2 = (_e684 + (_e685 * _e686));
                let _e689 = varied;
                let _e690 = y_2;
                let _e692 = (*time_1);
                let _e695 = seed;
                let _e699 = u_1;
                let _e701 = (*time_1);
                let _e704 = seed;
                let _e711 = x_2;
                x_2 = (_e711 + (_e689 * ((0.32f * sin((((0.9f * _e690) - (0.5f * _e692)) + _e695))) + (0.18f * sin((((1.7f * _e699) + (0.8f * _e701)) + (2f * _e704)))))));
                let _e713 = x_2;
                let _e714 = y_2;
                let _e719 = seed;
                cell_2 = ((floor((vec2<f32>(_e713, _e714) / vec2(0.35f))) + vec2(_e719)) + vec2(41f));
                let _e724 = cell_2;
                param_96 = _e724;
                let _e725 = hash21_u0028_vf2_u003b((&param_96));
                let _e726 = snow;
                if (_e725 < _e726) {
                    let _e728 = x_2;
                    let _e729 = y_2;
                    let _e736 = cell_2;
                    param_97 = (_e736 + vec2(1.3f));
                    let _e739 = hash21_u0028_vf2_u003b((&param_97));
                    let _e740 = cell_2;
                    param_98 = (_e740 + vec2(9.1f));
                    let _e743 = hash21_u0028_vf2_u003b((&param_98));
                    center = (((floor((vec2<f32>(_e728, _e729) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e739, _e743) * 0.6f)) * 0.35f);
                    let _e748 = (*time_1);
                    let _e750 = cell_2;
                    param_99 = (_e750 + vec2(4.4f));
                    let _e753 = hash21_u0028_vf2_u003b((&param_99));
                    let _e759 = center[0u];
                    center[0u] = (_e759 + (0.06f * sin(((_e748 * 1.7f) + (6.28f * _e753)))));
                    let _e762 = cell_2;
                    param_100 = (_e762 + vec2(6.2f));
                    let _e765 = hash21_u0028_vf2_u003b((&param_100));
                    other = _e765;
                    let _e766 = layer_4;
                    near = select(0f, 1f, (_e766 < 2i));
                    let _e769 = radius;
                    let _e772 = other;
                    let _e774 = other;
                    let _e777 = near;
                    let _e780 = varied;
                    let _e783 = varied;
                    let _e785 = (*pixelAngle);
                    let _e787 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e769)) * mix(1f, ((0.3f + ((1.1f * _e772) * _e774)) + (0.35f * _e777)), _e780)), (((0.7f * _e783) * _e785) * _e787));
                    let _e790 = x_2;
                    let _e791 = y_2;
                    let _e793 = center;
                    let _e796 = size_3;
                    r = (length((vec2<f32>(_e790, _e791) - _e793)) / _e796);
                    let _e798 = near;
                    let _e801 = varied;
                    let _e803 = r;
                    let _e806 = near;
                    let _e809 = varied;
                    let _e812 = turn;
                    let _e813 = fall;
                    a_6 = (((1f - smoothstep(mix(0.5f, (0.35f - (0.35f * _e798)), _e801), 1f, _e803)) * mix(0.85f, (0.8f - (0.4f * _e806)), _e809)) * smoothstep(0.1f, 0.4f, abs((1f - (_e812 / _e813)))));
                    let _e819 = a_6;
                    let _e820 = (_e819 > 0f);
                    phi_4249_ = _e820;
                    if _e820 {
                        let _e821 = p_10;
                        param_101 = _e821;
                        param_102 = 1i;
                        let _e822 = airCover_u0028_vf3_u003b_i1_u003b((&param_101), (&param_102));
                        phi_4249_ = (_e822 <= 0.5f);
                    }
                    let _e825 = phi_4249_;
                    if _e825 {
                        let _e826 = a_6;
                        let _e827 = covered_1;
                        let _e831 = p_10;
                        param_103 = _e831;
                        let _e832 = t_1;
                        param_104 = _e832;
                        let _e833 = (*ray_5);
                        param_105 = _e833;
                        let _e834 = (*l_2);
                        param_106 = _e834;
                        let _e835 = (*time_1);
                        param_107 = _e835;
                        let _e836 = (*tile_2);
                        param_108 = _e836;
                        let _e837 = (*clouds_1);
                        param_109 = _e837;
                        param_110 = 1f;
                        let _e838 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109), (&param_110));
                        let _e840 = sum_1;
                        sum_1 = (_e840 + (_e838 * ((_e826 * (1f - _e827)) * 0.9f)));
                        let _e842 = a_6;
                        let _e843 = covered_1;
                        let _e846 = covered_1;
                        covered_1 = (_e846 + (_e842 * (1f - _e843)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e848 = layer_4;
            layer_4 = (_e848 + 1i);
        }
    }
    let _e850 = sum_1;
    let _e851 = covered_1;
    return vec4<f32>(_e850.x, _e850.y, _e850.z, _e851);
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

    let _e266 = (*p_11)[1u];
    let _e270 = unnamed_1.fogData[6i][0u];
    let _e275 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e266 - _e270) / _e275);
    let _e277 = h_2;
    let _e279 = h_2;
    if ((_e277 <= 0f) || (_e279 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e283 = (*p_11)[0u];
    let _e287 = unnamed_1.fogData[7i][0u];
    let _e290 = (*p_11)[1u];
    let _e294 = unnamed_1.fogData[6i][0u];
    let _e297 = (*p_11)[2u];
    let _e301 = unnamed_1.fogData[7i][1u];
    let _e307 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e283 - _e287), (_e290 - _e294), (_e297 - _e301)) / vec3(_e307));
    let _e310 = q_4;
    let _e312 = (_e310.xz * 0.23f);
    let _e316 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e312.x, _e312.y, 0.13f), 0f);
    let _e319 = q_4;
    let _e322 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e319.xz) * 0.57f);
    let _e326 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e322.x, _e322.y, 0.71f), 0f);
    field = ((0.62f * _e316.w) + (0.38f * _e326.w));
    let _e330 = field;
    let _e334 = unnamed_1.fogData[50i][0u];
    let _e339 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e330 - _e334) * _e339), 0f, 1f);
    let _e342 = place;
    if (_e342 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e344 = place;
    let _e348 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e344 * mix(0.25f, 0.75f, _e348)));
    let _e352 = h_2;
    let _e353 = top;
    y_3 = (_e352 / _e353);
    let _e355 = y_3;
    if (_e355 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e360 = unnamed_1.fogData[49i][0u];
    let _e362 = h_2;
    spread = (smoothstep(0.55f, 1f, _e360) * smoothstep(0.6f, 0.85f, _e362));
    let _e365 = h_2;
    let _e369 = unnamed_1.fogData[49i][0u];
    let _e374 = unnamed_1.fogData[49i][0u];
    let _e376 = q_4;
    let _e378 = (_e376.xz * 0.9f);
    let _e382 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e378.x, _e378.y, 0.37f), 0f);
    fold = (_e365 - (((0.1f * _e369) * _e374) * _e382.x));
    let _e386 = place;
    let _e388 = spread;
    let _e389 = place;
    let _e392 = y_3;
    let _e393 = y_3;
    let _e400 = unnamed_1.fogData[49i][0u];
    let _e405 = unnamed_1.fogData[49i][0u];
    let _e408 = fold;
    body = ((mix(sqrt(_e386), 1f, (_e388 * _e389)) * (1f - (_e392 * _e393))) * smoothstep(0f, (0.05f + ((0.12f * _e400) * _e405)), _e408));
    let _e411 = body;
    if (_e411 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e416 = unnamed_1.fogData[49i][1u];
    let _e419 = q_4[1u];
    q_4[1u] = (_e419 - (0.1f * _e416));
    let _e422 = body;
    let _e423 = q_4;
    let _e425 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e423 * 0.62f), 0f);
    left = (_e422 - (0.7f * (1f - _e425.x)));
    let _e430 = left;
    if (_e430 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e432 = (*detail);
    if (_e432 > 0i) {
        let _e434 = (*detail);
        if (_e434 > 1i) {
            let _e436 = q_4;
            let _e438 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e436 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e438.y);
        } else {
            local_20 = 0.45f;
        }
        let _e441 = local_20;
        let _e443 = left;
        left = (_e443 - (0.3f * _e441));
    }
    let _e448 = unnamed_1.fogData[6i][3u];
    let _e449 = left;
    let _e456 = unnamed_1.fogData[49i][0u];
    let _e459 = h_2;
    density = ((_e448 * clamp((7f * _e449), 0f, 1f)) * mix((0.6f - (0.35f * _e456)), 1f, smoothstep(0f, 0.3f, _e459)));
    let _e463 = density;
    let _e468 = unnamed_1.fogData[6i][3u];
    let _e472 = unnamed_1.fogData[6i][1u];
    let _e474 = top;
    let _e475 = h_2;
    let _e478 = place;
    return vec2<f32>(max(_e463, 0f), (((_e468 * _e472) * (_e474 - _e475)) * _e478));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e254 = (*g_3);
    let _e255 = (*g_3);
    let _e258 = (*g_3);
    let _e260 = (*c_5);
    d_2 = ((1f + (_e254 * _e255)) - ((2f * _e258) * _e260));
    let _e263 = (*g_3);
    let _e264 = (*g_3);
    let _e267 = d_2;
    let _e269 = d_2;
    return ((1f - (_e263 * _e264)) / ((12.566371f * _e267) * sqrt(_e269)));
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

    let _e304 = unnamed_1.fogData[1i];
    let _e308 = unnamed_1.fogData[1i];
    if (dot(_e304.xyz, _e308.xyz) > 0.000000000001f) {
        let _e314 = unnamed_1.fogData[1i];
        local_21 = normalize(_e314.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e317 = local_21;
    l_3 = _e317;
    let _e321 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e321)));
    let _e325 = (*ray_6);
    let _e326 = l_3;
    facing = dot(_e325, _e326);
    let _e329 = l_3[1u];
    if (_e329 > 0f) {
        let _e334 = unnamed_1.fogData[4i][0u];
        let _e338 = unnamed_1.fogData[48i];
        let _e342 = l_3[1u];
        local_22 = ((_e338.xyz * (3.1415927f * _e334)) * smoothstep(0f, 0.02f, _e342));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e345 = local_22;
    sun_1 = _e345;
    let _e347 = (*span)[1u];
    let _e349 = (*span)[0u];
    reach = (_e347 - _e349);
    let _e352 = (*span)[1u];
    let _e354 = (*span)[0u];
    let _e356 = (*span)[1u];
    ratio_1 = clamp((_e352 / max(_e354, (0.02f * _e356))), 1.01f, 50f);
    let _e362 = (*span)[0u];
    let _e363 = reach;
    let _e364 = ratio_1;
    behind = (_e362 - (_e363 / (_e364 - 1f)));
    let _e368 = ratio_1;
    let _e369 = steps;
    grow = (pow(_e368, (1f / _e369)) - 1f);
    let _e374 = (*span)[0u];
    let _e375 = (*offset_1);
    let _e377 = (*span)[0u];
    let _e378 = behind;
    let _e381 = grow;
    t_2 = (_e374 + ((_e375 * (_e377 - _e378)) * _e381));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_111 = 0.78f;
    let _e384 = facing;
    param_112 = _e384;
    let _e385 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
    param_113 = -0.25f;
    let _e387 = facing;
    param_114 = _e387;
    let _e388 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_113), (&param_114));
    param_115 = 0.4f;
    let _e391 = facing;
    param_116 = _e391;
    let _e392 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_115), (&param_116));
    param_117 = -0.12f;
    let _e394 = facing;
    param_118 = _e394;
    let _e395 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_117), (&param_118));
    round_ = vec3<f32>(((0.68f * _e385) + (0.32f * _e388)), ((0.68f * _e392) + (0.32f * _e395)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e399 = k_2;
        if (_e399 < 640i) {
            let _e401 = t_2;
            let _e403 = (*span)[1u];
            let _e405 = clear;
            if ((_e401 >= _e403) || (_e405 < 0.01f)) {
                break;
            }
            let _e408 = t_2;
            let _e409 = behind;
            let _e411 = grow;
            dt = ((_e408 - _e409) * _e411);
            let _e413 = (*eye_1);
            let _e414 = (*ray_6);
            let _e415 = t_2;
            p_12 = (_e413 + (_e414 * _e415));
            let _e418 = inside_3;
            if (_e418 == 0i) {
                let _e420 = p_12;
                param_119 = _e420;
                param_120 = 0i;
                let _e421 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_119), (&param_120));
                if (_e421.x <= 0f) {
                    let _e424 = dt;
                    let _e425 = t_2;
                    t_2 = (_e425 + _e424);
                } else {
                    inside_3 = 8i;
                    let _e427 = t_2;
                    let _e428 = dt;
                    let _e432 = (*span)[0u];
                    let _e433 = (*offset_1);
                    let _e435 = dt;
                    t_2 = max((_e427 - (0.75f * _e428)), (_e432 + ((_e433 * 0.25f) * _e435)));
                }
                continue;
            }
            let _e439 = dt;
            let _e442 = (*span)[1u];
            let _e443 = t_2;
            dt = min((0.25f * _e439), (_e442 - _e443));
            let _e446 = t_2;
            let _e447 = behind;
            let _e450 = grow;
            let _e452 = t_2;
            t_2 = (_e452 + ((0.25f * (_e446 - _e447)) * _e450));
            let _e454 = p_12;
            param_121 = _e454;
            param_122 = 2i;
            let _e455 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_121), (&param_122));
            here = _e455;
            let _e457 = here[0u];
            density_1 = _e457;
            let _e458 = density_1;
            if (_e458 > 0f) {
                local_23 = 8i;
            } else {
                let _e460 = inside_3;
                local_23 = (_e460 - 1i);
            }
            let _e462 = local_23;
            inside_3 = _e462;
            let _e463 = density_1;
            if (_e463 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e468 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e468);
            let _e471 = sun_1[0u];
            let _e473 = sun_1[1u];
            let _e476 = sun_1[2u];
            if (((_e471 + _e473) + _e476) > 0f) {
                n_3 = 0i;
                loop {
                    let _e479 = n_3;
                    if (_e479 < 6i) {
                        let _e481 = p_12;
                        let _e482 = l_3;
                        let _e483 = at_7;
                        let _e484 = stride;
                        let _e489 = n_3;
                        param_123 = (_e481 + (_e482 * (_e483 + (0.5f * _e484))));
                        param_124 = select(1i, 2i, (_e489 < 2i));
                        let _e492 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_123), (&param_124));
                        let _e494 = stride;
                        let _e496 = depth_2;
                        depth_2 = (_e496 + (_e492.x * _e494));
                        let _e498 = stride;
                        let _e499 = at_7;
                        at_7 = (_e499 + _e498);
                        let _e501 = stride;
                        stride = (_e501 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e503 = n_3;
                        n_3 = (_e503 + 1i);
                    }
                }
            }
            let _e505 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e505))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e510 = sun_1;
            let _e511 = beam;
            let _e512 = round_;
            lit_2 = (_e510 * dot(_e511, _e512));
            let _e517 = unnamed_1.fogData[5i];
            let _e521 = unnamed_1.fogData[52i];
            let _e525 = here[1u];
            let _e531 = lit_2;
            lit_2 = (_e531 + ((_e517.xyz + _e521.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e525))))));
            let _e533 = density_1;
            let _e535 = dt;
            pass_ = exp((-(_e533) * _e535));
            let _e538 = clear;
            let _e539 = pass_;
            share_2 = (_e538 * (1f - _e539));
            let _e542 = share_2;
            let _e543 = lit_2;
            let _e545 = light_1;
            light_1 = (_e545 + (_e543 * _e542));
            let _e547 = share_2;
            let _e548 = p_12;
            let _e549 = (*eye_1);
            let _e552 = far;
            far = (_e552 + (_e547 * distance(_e548, _e549)));
            let _e554 = pass_;
            let _e555 = clear;
            clear = (_e555 * _e554);
            continue;
        } else {
            break;
        }
        continuing {
            let _e557 = k_2;
            k_2 = (_e557 + 1i);
        }
    }
    let _e559 = clear;
    cover_1 = (1f - _e559);
    let _e561 = cover_1;
    if (_e561 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e563 = far;
    let _e564 = cover_1;
    let _e569 = unnamed_1.fogData[49i][2u];
    away = ((_e563 / _e564) / _e569);
    let _e571 = away;
    let _e573 = away;
    let _e576 = away;
    seen_2 = (exp(((-6f * _e571) * _e573)) * (1f - smoothstep(0.75f, 1f, _e576)));
    let _e580 = light_1;
    let _e581 = seen_2;
    let _e582 = (_e580 * _e581);
    let _e583 = cover_1;
    let _e584 = seen_2;
    return vec4<f32>(_e582.x, _e582.y, _e582.z, (1f - (_e583 * _e584)));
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

    let _e264 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e264));
    let _e267 = (*uv_5);
    let _e268 = size_4;
    at_8 = ((_e267 * _e268) - vec2(0.5f));
    let _e272 = at_8;
    f_4 = fract(_e272);
    let _e274 = f_4;
    let _e275 = at_8;
    at_8 = (_e275 - _e274);
    let _e277 = f_4;
    g_4 = (vec2(1f) - _e277);
    let _e280 = g_4;
    let _e281 = g_4;
    let _e283 = g_4;
    a_7 = (((_e280 * _e281) * _e283) / vec2(6f));
    let _e287 = f_4;
    let _e289 = f_4;
    let _e291 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e287 * 0.5f) * _e289) * (vec2(2f) - _e291)));
    let _e297 = f_4;
    let _e298 = f_4;
    let _e300 = f_4;
    d_3 = (((_e297 * _e298) * _e300) / vec2(6f));
    let _e304 = a_7;
    let _e307 = b_2;
    let _e309 = d_3;
    c_6 = (((vec2(1f) - _e304) - _e307) - _e309);
    let _e311 = a_7;
    let _e312 = b_2;
    low = (_e311 + _e312);
    let _e314 = c_6;
    let _e315 = d_3;
    high = (_e314 + _e315);
    let _e317 = at_8;
    let _e320 = b_2;
    let _e321 = low;
    let _e324 = size_4;
    first_3 = (((_e317 - vec2(0.5f)) + (_e320 / _e321)) / _e324);
    let _e326 = at_8;
    let _e329 = d_3;
    let _e330 = high;
    let _e333 = size_4;
    second = (((_e326 + vec2(1.5f)) + (_e329 / _e330)) / _e333);
    let _e336 = low[1u];
    let _e338 = low[0u];
    let _e339 = first_3;
    let _e340 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e339, 0f);
    let _e343 = high[0u];
    let _e345 = second[0u];
    let _e347 = first_3[1u];
    let _e349 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e345, _e347), 0f);
    let _e354 = high[1u];
    let _e356 = low[0u];
    let _e358 = first_3[0u];
    let _e360 = second[1u];
    let _e362 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e358, _e360), 0f);
    let _e365 = high[0u];
    let _e366 = second;
    let _e367 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e366, 0f);
    return ((((_e340 * _e338) + (_e349 * _e343)) * _e336) + (((_e362 * _e356) + (_e367 * _e365)) * _e354));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e261 = unnamed_1.fogData[6i][0u];
    let _e263 = (*eye_2)[1u];
    low_1 = (_e261 - _e263);
    let _e265 = low_1;
    let _e269 = unnamed_1.fogData[6i][1u];
    high_1 = (_e265 + _e269);
    let _e272 = (*ray_7)[1u];
    if (abs(_e272) < 0.00001f) {
        let _e275 = low_1;
        let _e277 = high_1;
        if ((_e275 < 0f) && (_e277 > 0f)) {
            let _e283 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e283);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e285 = local_24;
        return _e285;
    }
    let _e286 = low_1;
    let _e288 = (*ray_7)[1u];
    a_8 = (_e286 / _e288);
    let _e290 = high_1;
    let _e292 = (*ray_7)[1u];
    b_3 = (_e290 / _e292);
    let _e294 = a_8;
    let _e295 = b_3;
    let _e298 = a_8;
    let _e299 = b_3;
    let _e304 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e294, _e295), 0f), min(max(_e298, _e299), _e304));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var param_127: vec2<f32>;
    var param_128: vec2<f32>;

    let _e258 = (*p_13);
    q_5 = floor(_e258);
    let _e260 = (*p_13);
    f_5 = fract(_e260);
    let _e262 = f_5;
    let _e263 = f_5;
    let _e265 = f_5;
    f_5 = ((_e262 * _e263) * (vec2(3f) - (_e265 * 2f)));
    let _e270 = q_5;
    param_125 = _e270;
    let _e271 = hash21_u0028_vf2_u003b((&param_125));
    let _e272 = q_5;
    param_126 = (_e272 + vec2<f32>(1f, 0f));
    let _e274 = hash21_u0028_vf2_u003b((&param_126));
    let _e276 = f_5[0u];
    let _e278 = q_5;
    param_127 = (_e278 + vec2<f32>(0f, 1f));
    let _e280 = hash21_u0028_vf2_u003b((&param_127));
    let _e281 = q_5;
    param_128 = (_e281 + vec2<f32>(1f, 1f));
    let _e283 = hash21_u0028_vf2_u003b((&param_128));
    let _e285 = f_5[0u];
    let _e288 = f_5[1u];
    return mix(mix(_e271, _e274, _e276), mix(_e280, _e283, _e285), _e288);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e253 = (*v_1);
    let _e254 = (*q_6);
    let _e256 = (*q_6);
    let _e258 = (*v_1);
    let _e261 = (*q_6)[3u];
    let _e262 = (*v_1);
    return (_e253 + (cross(_e254.xyz, (cross(_e256.xyz, _e258) + (_e262 * _e261))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_25: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_129: vec4<f32>;
    var param_130: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_131: vec2<f32>;
    var param_132: vec2<f32>;

    let _e268 = (*v_2);
    let _e274 = unnamed_1.fogData[((8i + (5i * _e268)) + 0i)];
    sphere = _e274;
    let _e275 = (*v_2);
    let _e281 = unnamed_1.fogData[((8i + (5i * _e275)) + 2i)];
    motion = _e281;
    let _e282 = (*v_2);
    let _e288 = unnamed_1.fogData[((8i + (5i * _e282)) + 4i)];
    box = _e288;
    let _e289 = (*p_14);
    let _e290 = sphere;
    local_25 = (_e289 - _e290.xyz);
    let _e293 = local_25;
    let _e294 = local_25;
    let _e297 = sphere[3u];
    let _e299 = sphere[3u];
    r2_1 = (dot(_e293, _e294) / (_e297 * _e299));
    let _e302 = (*v_2);
    let _e309 = unnamed_1.fogData[((8i + (5i * _e302)) + 1i)][3u];
    density_2 = _e309;
    let _e310 = r2_1;
    let _e312 = density_2;
    if ((_e310 >= 1f) || (_e312 <= 0f)) {
        return 0f;
    }
    let _e316 = box[0u];
    if (_e316 > 0f) {
        let _e318 = box;
        let _e320 = (*v_2);
        let _e326 = unnamed_1.fogData[((8i + (5i * _e320)) + 3i)];
        param_129 = _e326;
        let _e327 = local_25;
        param_130 = _e327;
        let _e328 = turn_u0028_vf4_u003b_vf3_u003b((&param_129), (&param_130));
        inside_4 = (_e318.xyz - abs(_e328));
        let _e331 = inside_4;
        if any((_e331 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e334 = box;
        let _e337 = box[3u];
        let _e342 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e334.xyz, vec3(_e337)), vec3(0.000001f)), _e342);
        let _e345 = edge_2[0u];
        let _e347 = edge_2[1u];
        let _e350 = edge_2[2u];
        let _e352 = density_2;
        density_2 = (_e352 * ((_e345 * _e347) * _e350));
    } else {
        let _e354 = r2_1;
        let _e356 = r2_1;
        let _e359 = density_2;
        density_2 = (_e359 * ((1f - _e354) * (1f - _e356)));
    }
    let _e362 = motion[3u];
    if (_e362 > 0f) {
        let _e364 = local_25;
        let _e365 = motion;
        let _e367 = (*time_2);
        let _e371 = sphere[3u];
        w = ((_e364 - (_e365.xyz * _e367)) * (3f / _e371));
        let _e374 = w;
        param_131 = (_e374.xz + vec2(1.7f));
        let _e378 = noise2_u0028_vf2_u003b((&param_131));
        let _e379 = w;
        param_132 = ((_e379.xy * 1.3f) + vec2(4.1f));
        let _e384 = noise2_u0028_vf2_u003b((&param_132));
        billow = (0.5f * (_e378 + _e384));
        let _e387 = billow;
        let _e391 = motion[3u];
        let _e393 = density_2;
        density_2 = (_e393 * mix(1f, (0.3f + (1.4f * _e387)), _e391));
    }
    let _e395 = density_2;
    return _e395;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e252 = (*p_15);
    (*p_15) = fract((_e252 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e255 = (*p_15);
    let _e256 = (*p_15);
    let _e261 = (*p_15);
    (*p_15) = (_e261 + vec3(dot(_e255, (_e256.yzx + vec3(33.33f)))));
    let _e265 = (*p_15)[0u];
    let _e267 = (*p_15)[1u];
    let _e270 = (*p_15)[2u];
    return fract(((_e265 + _e267) * _e270));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var high_2: vec4<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var c_7: vec4<f32>;

    let _e265 = (*p_16);
    q_7 = floor(_e265);
    let _e267 = (*p_16);
    f_6 = fract(_e267);
    let _e269 = f_6;
    let _e270 = f_6;
    let _e272 = f_6;
    f_6 = ((_e269 * _e270) * (vec3(3f) - (_e272 * 2f)));
    let _e277 = q_7;
    param_133 = _e277;
    let _e278 = hash31_u0028_vf3_u003b((&param_133));
    let _e279 = q_7;
    param_134 = (_e279 + vec3<f32>(1f, 0f, 0f));
    let _e281 = hash31_u0028_vf3_u003b((&param_134));
    let _e282 = q_7;
    param_135 = (_e282 + vec3<f32>(0f, 1f, 0f));
    let _e284 = hash31_u0028_vf3_u003b((&param_135));
    let _e285 = q_7;
    param_136 = (_e285 + vec3<f32>(1f, 1f, 0f));
    let _e287 = hash31_u0028_vf3_u003b((&param_136));
    low_2 = vec4<f32>(_e278, _e281, _e284, _e287);
    let _e289 = q_7;
    param_137 = (_e289 + vec3<f32>(0f, 0f, 1f));
    let _e291 = hash31_u0028_vf3_u003b((&param_137));
    let _e292 = q_7;
    param_138 = (_e292 + vec3<f32>(1f, 0f, 1f));
    let _e294 = hash31_u0028_vf3_u003b((&param_138));
    let _e295 = q_7;
    param_139 = (_e295 + vec3<f32>(0f, 1f, 1f));
    let _e297 = hash31_u0028_vf3_u003b((&param_139));
    let _e298 = q_7;
    param_140 = (_e298 + vec3<f32>(1f, 1f, 1f));
    let _e300 = hash31_u0028_vf3_u003b((&param_140));
    high_2 = vec4<f32>(_e291, _e294, _e297, _e300);
    let _e302 = low_2;
    let _e303 = high_2;
    let _e305 = f_6[2u];
    c_7 = mix(_e302, _e303, vec4(_e305));
    let _e309 = c_7[0u];
    let _e311 = c_7[1u];
    let _e313 = f_6[0u];
    let _e316 = c_7[2u];
    let _e318 = c_7[3u];
    let _e320 = f_6[0u];
    let _e323 = f_6[1u];
    return mix(mix(_e309, _e311, _e313), mix(_e316, _e318, _e320), _e323);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e257 = unnamed_1.fogData[53i][3u];
    let _e260 = (*at_9)[0u];
    let _e265 = (*at_9)[1u];
    let _e267 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e257) + (_e260 >> u32(1i))), _e265), 0i);
    pair = _e267;
    let _e269 = (*at_9)[0u];
    if ((_e269 & 1i) == 0i) {
        let _e272 = pair;
        local_26 = _e272.xy;
    } else {
        let _e274 = pair;
        local_26 = _e274.zw;
    }
    let _e276 = local_26;
    return _e276;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_141: vec2<i32>;
    var param_142: vec2<i32>;
    var param_143: vec2<i32>;
    var param_144: vec2<i32>;
    var phi_3160_: bool;

    let _e260 = (*p_17);
    let _e263 = unnamed_1.fogData[53i];
    let _e269 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e260 - _e263.xy) * _e269);
    let _e274 = unnamed_1.fogData[57i][2u];
    last = (_e274 - 1f);
    let _e276 = at_10;
    let _e278 = any((_e276 < vec2<f32>(0f, 0f)));
    phi_3160_ = _e278;
    if !(_e278) {
        let _e280 = at_10;
        let _e281 = last;
        phi_3160_ = any((_e280 >= vec2(_e281)));
    }
    let _e286 = phi_3160_;
    if _e286 {
        return vec2<f32>(0f, 0f);
    }
    let _e287 = at_10;
    q_8 = vec2<i32>(_e287);
    let _e289 = at_10;
    let _e290 = q_8;
    f_7 = (_e289 - vec2<f32>(_e290));
    let _e293 = q_8;
    param_141 = _e293;
    let _e294 = mistPoint_u0028_vi2_u003b((&param_141));
    let _e295 = q_8;
    param_142 = (_e295 + vec2<i32>(1i, 0i));
    let _e297 = mistPoint_u0028_vi2_u003b((&param_142));
    let _e299 = f_7[0u];
    let _e302 = q_8;
    param_143 = (_e302 + vec2<i32>(0i, 1i));
    let _e304 = mistPoint_u0028_vi2_u003b((&param_143));
    let _e305 = q_8;
    param_144 = (_e305 + vec2<i32>(1i, 1i));
    let _e307 = mistPoint_u0028_vi2_u003b((&param_144));
    let _e309 = f_7[0u];
    let _e313 = f_7[1u];
    return mix(mix(_e294, _e297, vec2(_e299)), mix(_e304, _e307, vec2(_e309)), vec2(_e313));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_145: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_146: vec3<f32>;
    var fine: f32;
    var param_147: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_5: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off_1: f32;
    var phi_3240_: bool;

    let _e275 = unnamed_1.fogData[54i][2u];
    if (_e275 <= 0f) {
        return 0f;
    }
    let _e277 = (*p_18);
    param_145 = _e277.xz;
    let _e279 = mistAt_u0028_vf2_u003b((&param_145));
    here_1 = _e279;
    let _e283 = unnamed_1.fogData[54i][1u];
    soft = _e283;
    let _e287 = unnamed_1.fogData[54i][3u];
    uneven = _e287;
    let _e289 = here_1[0u];
    let _e293 = unnamed_1.fogData[54i][0u];
    let _e296 = (*p_18)[1u];
    below = ((_e289 + _e293) - _e296);
    let _e299 = here_1[1u];
    let _e300 = (_e299 <= 0f);
    phi_3240_ = _e300;
    if !(_e300) {
        let _e302 = below;
        let _e303 = uneven;
        let _e305 = soft;
        phi_3240_ = (_e302 <= (-(_e303) * _e305));
    }
    let _e309 = phi_3240_;
    if _e309 {
        return 0f;
    }
    let _e313 = unnamed_1.fogData[54i][2u];
    let _e315 = here_1[1u];
    density_3 = (_e313 * _e315);
    let _e317 = uneven;
    if (_e317 > 0f) {
        let _e320 = (*p_18)[0u];
        let _e322 = (*p_18)[1u];
        let _e325 = (*p_18)[2u];
        let _e330 = unnamed_1.fogData[55i][2u];
        let _e335 = unnamed_1.fogData[55i][0u];
        let _e339 = unnamed_1.fogData[55i][3u];
        let _e343 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e320, (2.2f * _e322), _e325) * _e330) - vec3<f32>(_e335, _e339, _e343));
        let _e346 = w_1;
        param_146 = _e346;
        let _e347 = noise3_u0028_vf3_u003b((&param_146));
        broad = _e347;
        let _e348 = w_1;
        let _e350 = broad;
        let _e355 = unnamed_1.fogData[55i][3u];
        param_147 = ((_e348 * 2.7f) + vec3<f32>((3.1f + _e350), (0.6f * _e355), 7.7f));
        let _e359 = noise3_u0028_vf3_u003b((&param_147));
        fine = _e359;
        let _e360 = broad;
        let _e362 = fine;
        billow_1 = ((0.65f * _e360) + (0.35f * _e362));
        let _e365 = uneven;
        let _e366 = soft;
        let _e368 = billow_1;
        let _e372 = below;
        below = (_e372 + ((_e365 * _e366) * ((2.4f * _e368) - 1.4f)));
        let _e374 = billow_1;
        let _e377 = uneven;
        let _e379 = density_3;
        density_3 = (_e379 * mix(1f, (smoothstep(0.22f, 0.72f, _e374) * 1.5f), _e377));
    }
    let _e381 = soft;
    let _e382 = below;
    let _e384 = density_3;
    density_3 = (_e384 * smoothstep(0f, _e381, _e382));
    let _e389 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e389);
    i_6 = 0i;
    loop {
        let _e391 = i_6;
        if (_e391 < 6i) {
            let _e393 = i_6;
            let _e394 = wakes;
            if (_e393 >= _e394) {
                break;
            }
            let _e396 = i_6;
            let _e402 = unnamed_1.fogData[((56i + (2i * _e396)) + 0i)];
            way = _e402;
            let _e403 = i_6;
            let _e409 = unnamed_1.fogData[((56i + (2i * _e403)) + 1i)];
            size_5 = _e409;
            let _e410 = way;
            let _e412 = way;
            along_1 = (_e410.zw - _e412.xy);
            let _e415 = (*p_18);
            let _e417 = way;
            from_ = (_e415.xz - _e417.xy);
            let _e420 = from_;
            let _e421 = along_1;
            let _e423 = along_1;
            let _e424 = along_1;
            t_3 = clamp((dot(_e420, _e421) / max(dot(_e423, _e424), 0.000001f)), 0f, 1f);
            let _e429 = from_;
            let _e430 = along_1;
            let _e431 = t_3;
            let _e436 = size_5[0u];
            off_1 = (length((_e429 - (_e430 * _e431))) / _e436);
            let _e439 = size_5[1u];
            let _e440 = t_3;
            let _e444 = off_1;
            let _e449 = density_3;
            density_3 = (_e449 * (1f - ((_e439 * (1f - (0.8f * _e440))) * (1f - smoothstep(0.35f, 1f, _e444)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e451 = i_6;
            i_6 = (_e451 + 1i);
        }
    }
    let _e453 = density_3;
    return _e453;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_148: vec4<f32>;
    var param_149: vec3<f32>;
    var along_2: vec3<f32>;
    var param_150: vec4<f32>;
    var param_151: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e266 = (*v_3);
    let _e272 = unnamed_1.fogData[((8i + (5i * _e266)) + 4i)];
    size_6 = _e272.xyz;
    let _e274 = (*v_3);
    let _e278 = (*eye_3);
    let _e279 = (*v_3);
    let _e285 = unnamed_1.fogData[((8i + (5i * _e279)) + 0i)];
    let _e290 = unnamed_1.fogData[((8i + (5i * _e274)) + 3i)];
    param_148 = _e290;
    param_149 = (_e278 - _e285.xyz);
    let _e291 = turn_u0028_vf4_u003b_vf3_u003b((&param_148), (&param_149));
    from_1 = _e291;
    let _e292 = (*v_3);
    let _e298 = unnamed_1.fogData[((8i + (5i * _e292)) + 3i)];
    param_150 = _e298;
    let _e299 = (*ray_8);
    param_151 = _e299;
    let _e300 = turn_u0028_vf4_u003b_vf3_u003b((&param_150), (&param_151));
    along_2 = _e300;
    let _e301 = along_2;
    let _e302 = along_2;
    along_2 = select(_e301, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e302) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e306 = size_6;
    let _e308 = from_1;
    let _e310 = along_2;
    a_9 = ((-(_e306) - _e308) / _e310);
    let _e312 = size_6;
    let _e313 = from_1;
    let _e315 = along_2;
    b_4 = ((_e312 - _e313) / _e315);
    let _e317 = a_9;
    let _e318 = b_4;
    near_1 = min(_e317, _e318);
    let _e320 = a_9;
    let _e321 = b_4;
    far_1 = max(_e320, _e321);
    let _e324 = near_1[0u];
    let _e326 = near_1[1u];
    let _e329 = near_1[2u];
    let _e333 = far_1[0u];
    let _e335 = far_1[1u];
    let _e338 = far_1[2u];
    let _e339 = (*limit_1);
    return vec2<f32>(max(max(_e324, _e326), max(_e329, 0f)), min(min(_e333, _e335), min(_e338, _e339)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_152: i32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: f32;

    let _e262 = (*limit_2);
    span_1 = vec2<f32>(_e262, 0f);
    v_4 = 0i;
    loop {
        let _e264 = v_4;
        if (_e264 < 8i) {
            let _e266 = v_4;
            let _e267 = (*volumes);
            if (_e266 >= _e267) {
                break;
            }
            let _e269 = v_4;
            let _e276 = unnamed_1.fogData[((8i + (5i * _e269)) + 4i)][0u];
            if (_e276 <= 0f) {
                continue;
            }
            let _e278 = v_4;
            param_152 = _e278;
            let _e279 = (*eye_4);
            param_153 = _e279;
            let _e280 = (*ray_9);
            param_154 = _e280;
            let _e281 = (*limit_2);
            param_155 = _e281;
            let _e282 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_152), (&param_153), (&param_154), (&param_155));
            part_1 = _e282;
            let _e284 = part_1[1u];
            let _e286 = part_1[0u];
            if (_e284 > _e286) {
                let _e289 = span_1[0u];
                let _e291 = part_1[0u];
                let _e294 = span_1[1u];
                let _e296 = part_1[1u];
                span_1 = vec2<f32>(min(_e289, _e291), max(_e294, _e296));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e299 = v_4;
            v_4 = (_e299 + 1i);
        }
    }
    let _e301 = span_1;
    return _e301;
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

    let _e265 = unnamed_1.fogData[3i][1u];
    k_3 = _e265;
    let _e267 = (*eye_5)[1u];
    let _e271 = unnamed_1.fogData[3i][0u];
    from_2 = (_e267 - _e271);
    let _e274 = (*ray_10)[1u];
    let _e275 = (*t_4);
    rise_1 = (_e274 * _e275);
    let _e277 = from_2;
    let _e278 = rise_1;
    to = (_e277 + _e278);
    let _e280 = rise_1;
    let _e282 = k_3;
    if ((abs(_e280) * _e282) < 0.01f) {
        let _e288 = unnamed_1.fogData[2i][3u];
        let _e289 = k_3;
        let _e291 = from_2;
        let _e292 = rise_1;
        let _e299 = (*t_4);
        return ((_e288 * exp((-(_e289) * max((_e291 + (0.5f * _e292)), 0f)))) * _e299);
    }
    let _e301 = from_2;
    if (_e301 > 0f) {
        let _e303 = k_3;
        let _e305 = from_2;
        let _e309 = k_3;
        local_27 = ((1f - exp((-(_e303) * _e305))) / _e309);
    } else {
        let _e311 = from_2;
        local_27 = _e311;
    }
    let _e312 = local_27;
    a_10 = _e312;
    let _e313 = to;
    if (_e313 > 0f) {
        let _e315 = k_3;
        let _e317 = to;
        let _e321 = k_3;
        local_28 = ((1f - exp((-(_e315) * _e317))) / _e321);
    } else {
        let _e323 = to;
        local_28 = _e323;
    }
    let _e324 = local_28;
    b_5 = _e324;
    let _e328 = unnamed_1.fogData[2i][3u];
    let _e329 = b_5;
    let _e330 = a_10;
    let _e334 = (*ray_10)[1u];
    return ((_e328 * (_e329 - _e330)) / _e334);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e260 = (*from_3);
    let _e261 = (*ray_11);
    t_5 = -(dot(_e260, _e261));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e264 = n_4;
        if (_e264 < 3i) {
            let _e266 = (*from_3);
            let _e267 = (*ray_11);
            let _e268 = t_5;
            p_19 = (_e266 + (_e267 * _e268));
            let _e271 = (*side_4);
            let _e272 = p_19;
            let _e273 = (*side_4);
            let _e275 = (*side_4);
            let _e276 = (*side_4);
            let _e281 = (*rise_2);
            let _e282 = p_19;
            let _e283 = (*rise_2);
            let _e285 = (*rise_2);
            let _e286 = (*rise_2);
            q_9 = ((_e271 * clamp((dot(_e272, _e273) / dot(_e275, _e276)), -1f, 1f)) + (_e281 * clamp((dot(_e282, _e283) / dot(_e285, _e286)), -1f, 1f)));
            let _e292 = q_9;
            let _e293 = (*from_3);
            let _e295 = (*ray_11);
            t_5 = dot((_e292 - _e293), _e295);
            let _e297 = (*from_3);
            let _e298 = (*ray_11);
            let _e299 = t_5;
            let _e302 = q_9;
            apart = length(((_e297 + (_e298 * _e299)) - _e302));
            continue;
        } else {
            break;
        }
        continuing {
            let _e305 = n_4;
            n_4 = (_e305 + 1i);
        }
    }
    let _e307 = t_5;
    let _e308 = apart;
    return vec2<f32>(_e307, _e308);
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

    let _e269 = (*axis_2);
    let _e270 = (*ray_12);
    along_3 = dot(_e269, _e270);
    let _e272 = (*axis_2);
    let _e273 = (*from_4);
    start = dot(_e272, _e273);
    let _e275 = (*cosine);
    let _e276 = (*cosine);
    c2_ = (_e275 * _e276);
    let _e278 = along_3;
    let _e279 = along_3;
    let _e281 = c2_;
    a_11 = ((_e278 * _e279) - _e281);
    let _e283 = along_3;
    let _e284 = start;
    let _e286 = c2_;
    let _e287 = (*ray_12);
    let _e288 = (*from_4);
    b_6 = ((_e283 * _e284) - (_e286 * dot(_e287, _e288)));
    let _e292 = start;
    let _e293 = start;
    let _e295 = c2_;
    let _e296 = (*from_4);
    let _e297 = (*from_4);
    c_8 = ((_e292 * _e293) - (_e295 * dot(_e296, _e297)));
    let _e301 = a_11;
    if (abs(_e301) < 0.00001f) {
        let _e304 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e304 < 0f));
    }
    let _e307 = b_6;
    let _e308 = b_6;
    let _e310 = a_11;
    let _e311 = c_8;
    root = ((_e307 * _e308) - (_e310 * _e311));
    let _e314 = root;
    if (_e314 <= 0f) {
        let _e316 = a_11;
        let _e318 = (*span_2);
        return select(_e318, vec2<f32>(1f, 0f), vec2((_e316 < 0f)));
    }
    let _e321 = root;
    root = sqrt(_e321);
    let _e323 = b_6;
    let _e325 = root;
    let _e327 = a_11;
    first_4 = ((-(_e323) - _e325) / _e327);
    let _e329 = b_6;
    let _e331 = root;
    let _e333 = a_11;
    second_1 = ((-(_e329) + _e331) / _e333);
    let _e335 = first_4;
    let _e336 = second_1;
    lo_1 = min(_e335, _e336);
    let _e338 = first_4;
    let _e339 = second_1;
    hi_1 = max(_e338, _e339);
    let _e341 = a_11;
    if (_e341 < 0f) {
        let _e343 = start;
        let _e344 = along_3;
        let _e346 = lo_1;
        let _e347 = hi_1;
        if ((_e343 + ((_e344 * 0.5f) * (_e346 + _e347))) > 0f) {
            let _e353 = (*span_2)[0u];
            let _e354 = lo_1;
            let _e357 = (*span_2)[1u];
            let _e358 = hi_1;
            local_29 = vec2<f32>(max(_e353, _e354), min(_e357, _e358));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e361 = local_29;
        return _e361;
    }
    let _e362 = along_3;
    if (_e362 > 0f) {
        let _e365 = (*span_2)[0u];
        let _e366 = hi_1;
        let _e369 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e365, _e366), _e369);
    } else {
        let _e372 = (*span_2)[0u];
        let _e374 = (*span_2)[1u];
        let _e375 = lo_1;
        local_30 = vec2<f32>(_e372, min(_e374, _e375));
    }
    let _e378 = local_30;
    return _e378;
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
    var few: bool;
    var slice_1: i32;
    var local_32: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_156: i32;
    var entry_1: vec2<f32>;
    var local_33: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_34: i32;
    var param_157: i32;
    var source_1: vec4<f32>;
    var param_158: i32;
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
    var param_159: i32;
    var intensity_1: vec4<f32>;
    var param_160: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_36: vec4<f32>;
    var param_161: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_162: i32;
    var param_163: vec2<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_168: i32;
    var param_169: i32;
    var nearest: vec2<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var a_12: f32;
    var b_7: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var last_1: i32;
    var local_37: i32;
    var n_5: i32;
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
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var angle_3: f32;
    var local_42: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_43: f32;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var local_44: f32;
    var open: bool;
    var local_45: f32;
    var param_182: vec3<f32>;
    var param_183: i32;
    var local_46: f32;
    var param_184: vec3<f32>;
    var param_185: i32;
    var param_186: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_47: f32;
    var local_48: f32;
    var after: f32;
    var local_49: f32;
    var thicker: f32;
    var local_50: f32;
    var param_187: f32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: f32;
    var param_191: f32;
    var indexable: array<f32, 5>;
    var param_192: i32;
    var param_193: f32;
    var param_194: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var phi_4630_: bool;
    var phi_4865_: bool;
    var phi_5317_: bool;

    let _e397 = unnamed.localLights[1i];
    grid_1 = _e397;
    let _e400 = unnamed.localLights[2i];
    slices_1 = _e400;
    let _e404 = unnamed_1.fogData[3i][2u];
    g_5 = _e404;
    let _e408 = unnamed_1.fogData[3i][1u];
    k_4 = _e408;
    let _e410 = (*eye_6)[1u];
    let _e414 = unnamed_1.fogData[3i][0u];
    low_3 = (_e410 - _e414);
    let _e416 = low_3;
    if (_e416 > 0f) {
        let _e418 = k_4;
        let _e420 = low_3;
        let _e424 = k_4;
        local_31 = ((1f - exp((-(_e418) * _e420))) / _e424);
    } else {
        let _e426 = low_3;
        local_31 = _e426;
    }
    let _e427 = local_31;
    below_1 = _e427;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e431 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e431) / 2i)), 8i, 40i);
    let _e439 = unnamed.localLights[0i][0u];
    few = (_e439 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e441 = slice_1;
        let _e442 = few;
        if _e442 {
            local_32 = 1i;
        } else {
            let _e444 = grid_1[2u];
            local_32 = i32(_e444);
        }
        let _e446 = local_32;
        if (_e441 < _e446) {
            first_5 = 0i;
            let _e451 = unnamed.localLights[0i][0u];
            count_3 = i32(_e451);
            let _e453 = few;
            if !(_e453) {
                let _e455 = slice_1;
                let _e456 = (_e455 > 0i);
                phi_4630_ = _e456;
                if _e456 {
                    let _e458 = slices_1[0u];
                    let _e459 = slice_1;
                    let _e462 = slices_1[1u];
                    let _e466 = (*limit_3);
                    phi_4630_ = ((_e458 * exp((f32(_e459) / _e462))) > _e466);
                }
                let _e469 = phi_4630_;
                if _e469 {
                    break;
                }
                let _e470 = slice_1;
                let _e472 = grid_1[1u];
                let _e476 = (*tile_3)[1u];
                let _e479 = grid_1[0u];
                let _e483 = (*tile_3)[0u];
                cluster_1 = ((((_e470 * i32(_e472)) + _e476) * i32(_e479)) + _e483);
                let _e486 = grid_1[3u];
                let _e488 = cluster_1;
                param_156 = (i32(_e486) + (_e488 / 2i));
                let _e491 = lightTexel_u0028_i1_u003b((&param_156));
                ranges_1 = _e491;
                let _e492 = cluster_1;
                if ((_e492 & 1i) == 0i) {
                    let _e495 = ranges_1;
                    local_33 = _e495.xy;
                } else {
                    let _e497 = ranges_1;
                    local_33 = _e497.zw;
                }
                let _e499 = local_33;
                entry_1 = _e499;
                let _e501 = entry_1[0u];
                first_5 = i32(_e501);
                let _e504 = entry_1[1u];
                count_3 = i32(_e504);
            }
            m = 0i;
            loop {
                let _e506 = m;
                let _e507 = count_3;
                if (_e506 < _e507) {
                    let _e509 = first_5;
                    let _e510 = m;
                    item_1 = (_e509 + _e510);
                    let _e512 = few;
                    if _e512 {
                        let _e513 = item_1;
                        local_34 = _e513;
                    } else {
                        let _e515 = slices_1[2u];
                        let _e517 = item_1;
                        param_157 = (i32(_e515) + (_e517 / 4i));
                        let _e520 = lightTexel_u0028_i1_u003b((&param_157));
                        let _e521 = item_1;
                        let _e522 = (_e521 & 3i);
                        local_34 = i32(select(select(select(_e520[0i], _e520[1i], (1i == _e522)), _e520[2i], (2i == _e522)), _e520[3i], (3i == _e522)));
                    }
                    let _e538 = local_34;
                    i_7 = _e538;
                    let _e539 = i_7;
                    param_158 = (4i * _e539);
                    let _e541 = lightTexel_u0028_i1_u003b((&param_158));
                    source_1 = _e541;
                    let _e542 = (*eye_6);
                    let _e543 = source_1;
                    from_5 = (_e542 - _e543.xyz);
                    let _e546 = from_5;
                    let _e547 = (*ray_13);
                    middle = -(dot(_e546, _e547));
                    let _e551 = source_1[3u];
                    let _e553 = source_1[3u];
                    r2_2 = (_e551 * _e553);
                    let _e555 = from_5;
                    let _e556 = from_5;
                    let _e558 = middle;
                    let _e559 = middle;
                    near2_ = max((dot(_e555, _e556) - (_e558 * _e559)), 0f);
                    let _e563 = near2_;
                    let _e564 = r2_2;
                    if (_e563 >= _e564) {
                        continue;
                    }
                    let _e566 = r2_2;
                    let _e567 = near2_;
                    reach_1 = sqrt((_e566 - _e567));
                    let _e570 = middle;
                    let _e571 = reach_1;
                    let _e574 = middle;
                    let _e575 = reach_1;
                    let _e577 = (*limit_3);
                    span_3 = vec2<f32>(max((_e570 - _e571), 0f), min((_e574 + _e575), _e577));
                    let _e581 = span_3[1u];
                    let _e583 = span_3[0u];
                    if (_e581 <= _e583) {
                        continue;
                    }
                    let _e585 = few;
                    if !(_e585) {
                        let _e588 = span_3[0u];
                        let _e590 = span_3[1u];
                        enter = mix(_e588, _e590, 0.001f);
                        let _e592 = enter;
                        let _e594 = slices_1[0u];
                        if (_e592 <= _e594) {
                            local_35 = 0i;
                        } else {
                            let _e596 = enter;
                            let _e598 = slices_1[0u];
                            let _e602 = slices_1[1u];
                            local_35 = i32(floor((log((_e596 / _e598)) * _e602)));
                        }
                        let _e606 = local_35;
                        home = _e606;
                        let _e607 = home;
                        let _e608 = slice_1;
                        if (_e607 != _e608) {
                            continue;
                        }
                    }
                    let _e610 = i_7;
                    param_159 = ((4i * _e610) + 3i);
                    let _e613 = lightTexel_u0028_i1_u003b((&param_159));
                    settings_1 = _e613;
                    let _e614 = i_7;
                    param_160 = ((4i * _e614) + 1i);
                    let _e617 = lightTexel_u0028_i1_u003b((&param_160));
                    intensity_1 = _e617;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e619 = settings_1[2u];
                    if (_e619 <= 0f) {
                        continue;
                    }
                    let _e622 = intensity_1[3u];
                    spot = (_e622 > 0.5f);
                    let _e625 = grid_1[3u];
                    let _e627 = i_7;
                    let _e631 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e625) + (3i * (_e627 - i32(_e631))));
                    let _e637 = intensity_1[3u];
                    if (abs((_e637 - 0.5f)) > 1f) {
                        let _e641 = moreAt;
                        param_161 = _e641;
                        let _e642 = lightTexel_u0028_i1_u003b((&param_161));
                        local_36 = _e642;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e643 = local_36;
                    more_2 = _e643;
                    let _e645 = more_2[1u];
                    own = _e645;
                    let _e646 = spot;
                    phi_4865_ = _e646;
                    if _e646 {
                        let _e648 = more_2[2u];
                        phi_4865_ = (_e648 > 0f);
                    }
                    let _e651 = phi_4865_;
                    area = _e651;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e652 = spot;
                    if _e652 {
                        let _e653 = i_7;
                        param_162 = ((4i * _e653) + 2i);
                        let _e656 = lightTexel_u0028_i1_u003b((&param_162));
                        cone_1 = _e656;
                        let _e658 = cone_1[3u];
                        if (_e658 > 0f) {
                            let _e660 = span_3;
                            param_163 = _e660;
                            let _e661 = from_5;
                            param_164 = _e661;
                            let _e662 = (*ray_13);
                            param_165 = _e662;
                            let _e663 = cone_1;
                            param_166 = _e663.xyz;
                            let _e666 = cone_1[3u];
                            param_167 = _e666;
                            let _e667 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
                            span_3 = _e667;
                        }
                        let _e669 = span_3[1u];
                        let _e671 = span_3[0u];
                        if (_e669 <= _e671) {
                            continue;
                        }
                    }
                    let _e673 = near2_;
                    h_3 = max(sqrt(_e673), 0.1f);
                    shift = 0f;
                    let _e676 = area;
                    if _e676 {
                        let _e677 = cone_1;
                        let _e679 = (*ray_13);
                        along_4 = dot(_e677.xyz, _e679);
                        let _e681 = cone_1;
                        let _e683 = from_5;
                        plane = -(dot(_e681.xyz, _e683));
                        let _e686 = along_4;
                        if (abs(_e686) < 0.00001f) {
                            let _e689 = plane;
                            if (_e689 > 0f) {
                                continue;
                            }
                        } else {
                            let _e691 = along_4;
                            if (_e691 > 0f) {
                                let _e694 = span_3[0u];
                                let _e695 = plane;
                                let _e696 = along_4;
                                span_3[0u] = max(_e694, (_e695 / _e696));
                            } else {
                                let _e701 = span_3[1u];
                                let _e702 = plane;
                                let _e703 = along_4;
                                span_3[1u] = min(_e701, (_e702 / _e703));
                            }
                        }
                        let _e708 = span_3[1u];
                        let _e710 = span_3[0u];
                        if (_e708 <= _e710) {
                            continue;
                        }
                        let _e712 = moreAt;
                        param_168 = (_e712 + 1i);
                        let _e714 = lightTexel_u0028_i1_u003b((&param_168));
                        side_5 = _e714.xyz;
                        let _e716 = moreAt;
                        param_169 = (_e716 + 2i);
                        let _e718 = lightTexel_u0028_i1_u003b((&param_169));
                        rise_3 = _e718.xyz;
                        let _e720 = from_5;
                        param_170 = _e720;
                        let _e721 = (*ray_13);
                        param_171 = _e721;
                        let _e722 = side_5;
                        param_172 = _e722;
                        let _e723 = rise_3;
                        param_173 = _e723;
                        let _e724 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_170), (&param_171), (&param_172), (&param_173));
                        nearest = _e724;
                        let _e726 = nearest[0u];
                        let _e727 = middle;
                        shift = (_e726 - _e727);
                        let _e730 = nearest[0u];
                        middle = _e730;
                        let _e732 = nearest[1u];
                        let _e733 = side_5;
                        let _e735 = rise_3;
                        h_3 = max(max(_e732, min(length(_e733), length(_e735))), 0.1f);
                    }
                    let _e741 = span_3[0u];
                    let _e742 = middle;
                    let _e744 = h_3;
                    a_12 = atan(((_e741 - _e742) / _e744));
                    let _e748 = span_3[1u];
                    let _e749 = middle;
                    let _e751 = h_3;
                    b_7 = atan(((_e748 - _e749) / _e751));
                    let _e754 = a_12;
                    let _e755 = b_7;
                    center_1 = tan((0.5f * (_e754 + _e755)));
                    let _e759 = b_7;
                    let _e760 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e759 - _e760))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e766 = settings_1[1u];
                    if (_e766 > 0.5f) {
                        let _e768 = taps;
                        local_37 = (5i + _e768);
                    } else {
                        local_37 = 5i;
                    }
                    let _e770 = local_37;
                    last_1 = _e770;
                    n_5 = 0i;
                    loop {
                        let _e771 = n_5;
                        let _e772 = last_1;
                        if (_e771 < _e772) {
                            let _e774 = n_5;
                            if (_e774 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e776 = n_5;
                                if (_e776 == 0i) {
                                    let _e779 = sides[1u];
                                    local_39 = -(_e779);
                                } else {
                                    let _e781 = n_5;
                                    if (_e781 == 1i) {
                                        let _e784 = sides[0u];
                                        local_40 = -(_e784);
                                    } else {
                                        let _e786 = n_5;
                                        if (_e786 == 3i) {
                                            let _e789 = sides[0u];
                                            local_41 = _e789;
                                        } else {
                                            let _e791 = sides[1u];
                                            local_41 = _e791;
                                        }
                                        let _e792 = local_41;
                                        local_40 = _e792;
                                    }
                                    let _e793 = local_40;
                                    local_39 = _e793;
                                }
                                let _e794 = local_39;
                                local_38 = _e794;
                            }
                            let _e795 = local_38;
                            place_1 = _e795;
                            let _e796 = n_5;
                            if (_e796 >= 5i) {
                                let _e798 = b_7;
                                let _e799 = a_12;
                                let _e801 = n_5;
                                let _e804 = (*offset_2);
                                let _e806 = taps;
                                place_1 = tan(((_e798 - _e799) * (((f32((_e801 - 5i)) + _e804) / f32(_e806)) - 0.5f)));
                            }
                            let _e812 = h_3;
                            let _e813 = center_1;
                            let _e814 = place_1;
                            let _e817 = center_1;
                            let _e818 = place_1;
                            x_3 = ((_e812 * (_e813 + _e814)) / (1f - (_e817 * _e818)));
                            let _e822 = middle;
                            let _e823 = x_3;
                            t_6 = (_e822 + _e823);
                            let _e825 = x_3;
                            let _e826 = shift;
                            y_4 = (_e825 + _e826);
                            let _e828 = near2_;
                            let _e829 = y_4;
                            let _e830 = y_4;
                            d2_3 = max((_e828 + (_e829 * _e830)), 0.00000001f);
                            let _e834 = d2_3;
                            let _e835 = r2_2;
                            ratio_2 = min((_e834 / _e835), 1f);
                            let _e838 = y_4;
                            let _e840 = d2_3;
                            cosine_1 = (-(_e838) * inverseSqrt(_e840));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e843 = (*eye_6);
                            let _e844 = (*ray_13);
                            let _e845 = t_6;
                            p_20 = (_e843 + (_e844 * _e845));
                            let _e848 = ratio_2;
                            let _e849 = ratio_2;
                            let _e852 = ratio_2;
                            let _e853 = ratio_2;
                            let _e857 = h_3;
                            let _e858 = h_3;
                            let _e860 = x_3;
                            let _e861 = x_3;
                            let _e865 = h_3;
                            let _e866 = d2_3;
                            light_2 = ((((1f - (_e848 * _e849)) * (1f - (_e852 * _e853))) * ((_e857 * _e858) + (_e860 * _e861))) / (_e865 * max(_e866, 0.01f)));
                            let _e870 = own;
                            if (_e870 != 0f) {
                                let _e872 = d2_3;
                                let _e874 = own;
                                let _e876 = light_2;
                                light_2 = (_e876 * pow(max(_e872, 0.0001f), _e874));
                            }
                            let _e878 = area;
                            if _e878 {
                                let _e879 = p_20;
                                let _e880 = source_1;
                                param_174 = (_e879 - _e880.xyz);
                                let _e883 = cone_1;
                                param_175 = _e883.xyz;
                                let _e885 = side_5;
                                param_176 = _e885;
                                let _e886 = rise_3;
                                param_177 = _e886;
                                let _e888 = more_2[2u];
                                param_178 = _e888;
                                let _e889 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178));
                                glow_2 = _e889;
                                let _e890 = d2_3;
                                let _e893 = glow_2[3u];
                                let _e895 = light_2;
                                light_2 = (_e895 * (max(_e890, 0.01f) * _e893));
                            } else {
                                let _e897 = spot;
                                if _e897 {
                                    let _e898 = cone_1;
                                    let _e900 = p_20;
                                    let _e901 = source_1;
                                    let _e905 = d2_3;
                                    angle_3 = (dot(_e898.xyz, (_e900 - _e901.xyz)) * inverseSqrt(_e905));
                                    let _e909 = settings_1[0u];
                                    let _e911 = cone_1[3u];
                                    if (_e909 > _e911) {
                                        let _e914 = cone_1[3u];
                                        let _e916 = settings_1[0u];
                                        let _e917 = angle_3;
                                        local_42 = smoothstep(_e914, _e916, _e917);
                                    } else {
                                        let _e920 = cone_1[3u];
                                        let _e921 = angle_3;
                                        local_42 = step(_e920, _e921);
                                    }
                                    let _e923 = local_42;
                                    let _e924 = light_2;
                                    light_2 = (_e924 * _e923);
                                }
                            }
                            let _e927 = p_20[1u];
                            let _e931 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e927 - _e931);
                            let _e933 = k_4;
                            let _e935 = high_3;
                            thin = exp((-(_e933) * max(_e935, 0f)));
                            let _e942 = unnamed_1.fogData[2i][3u];
                            let _e943 = thin;
                            fog = (_e942 * _e943);
                            let _e945 = high_3;
                            let _e946 = low_3;
                            let _e949 = k_4;
                            if ((abs((_e945 - _e946)) * _e949) < 0.01f) {
                                let _e952 = (*eye_6);
                                param_179 = _e952;
                                let _e953 = (*ray_13);
                                param_180 = _e953;
                                let _e954 = t_6;
                                param_181 = _e954;
                                let _e955 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_179), (&param_180), (&param_181));
                                local_43 = _e955;
                            } else {
                                let _e959 = unnamed_1.fogData[2i][3u];
                                let _e960 = high_3;
                                if (_e960 > 0f) {
                                    let _e962 = thin;
                                    let _e964 = k_4;
                                    local_44 = ((1f - _e962) / _e964);
                                } else {
                                    let _e966 = high_3;
                                    local_44 = _e966;
                                }
                                let _e967 = local_44;
                                let _e968 = below_1;
                                let _e972 = (*ray_13)[1u];
                                local_43 = ((_e959 * (_e967 - _e968)) / _e972);
                            }
                            let _e974 = local_43;
                            depth_3 = _e974;
                            let _e975 = t_6;
                            let _e977 = (*cover_2)[0u];
                            let _e978 = (_e975 < _e977);
                            phi_5317_ = _e978;
                            if !(_e978) {
                                let _e980 = t_6;
                                let _e982 = (*cover_2)[1u];
                                phi_5317_ = (_e980 > _e982);
                            }
                            let _e985 = phi_5317_;
                            open = _e985;
                            let _e986 = (*rainHaze);
                            if (_e986 > 0f) {
                                let _e988 = open;
                                if _e988 {
                                    let _e989 = (*rainHaze);
                                    local_45 = _e989;
                                } else {
                                    let _e990 = (*rainHaze);
                                    let _e991 = p_20;
                                    param_182 = _e991;
                                    param_183 = 0i;
                                    let _e992 = airCover_u0028_vf3_u003b_i1_u003b((&param_182), (&param_183));
                                    local_45 = (_e990 * (1f - _e992));
                                }
                                let _e995 = local_45;
                                let _e996 = fog;
                                fog = (_e996 + _e995);
                            }
                            let _e998 = (*snowHaze);
                            if (_e998 > 0f) {
                                let _e1000 = open;
                                if _e1000 {
                                    let _e1001 = (*snowHaze);
                                    local_46 = _e1001;
                                } else {
                                    let _e1002 = (*snowHaze);
                                    let _e1003 = p_20;
                                    param_184 = _e1003;
                                    param_185 = 1i;
                                    let _e1004 = airCover_u0028_vf3_u003b_i1_u003b((&param_184), (&param_185));
                                    local_46 = (_e1002 * (1f - _e1004));
                                }
                                let _e1007 = local_46;
                                let _e1008 = fog;
                                fog = (_e1008 + _e1007);
                            }
                            let _e1010 = p_20;
                            param_186 = _e1010;
                            let _e1011 = mistDensity_u0028_vf3_u003b((&param_186));
                            let _e1012 = fog;
                            fog = (_e1012 + _e1011);
                            let _e1014 = t_6;
                            let _e1016 = (*limit_3);
                            eighth = clamp(((8f * _e1014) / _e1016), 0f, 7.999f);
                            let _e1019 = eighth;
                            part_2 = i32(_e1019);
                            let _e1021 = part_2;
                            if (_e1021 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1023 = part_2;
                                if (_e1023 <= 4i) {
                                    let _e1025 = part_2;
                                    let _e1028 = (*early)[(_e1025 - 1i)];
                                    local_48 = _e1028;
                                } else {
                                    let _e1029 = part_2;
                                    let _e1032 = (*late)[(_e1029 - 5i)];
                                    local_48 = _e1032;
                                }
                                let _e1033 = local_48;
                                local_47 = _e1033;
                            }
                            let _e1034 = local_47;
                            before_1 = _e1034;
                            let _e1035 = part_2;
                            if (_e1035 < 4i) {
                                let _e1037 = part_2;
                                let _e1039 = (*early)[_e1037];
                                local_49 = _e1039;
                            } else {
                                let _e1040 = part_2;
                                let _e1043 = (*late)[(_e1040 - 4i)];
                                local_49 = _e1043;
                            }
                            let _e1044 = local_49;
                            after = _e1044;
                            let _e1045 = before_1;
                            let _e1046 = after;
                            let _e1047 = eighth;
                            thicker = mix(_e1045, _e1046, fract(_e1047));
                            let _e1050 = fog;
                            let _e1051 = depth_3;
                            let _e1053 = thicker;
                            let _e1057 = area;
                            if _e1057 {
                                let _e1058 = g_5;
                                param_187 = _e1058;
                                let _e1059 = (*ray_13);
                                param_188 = _e1059;
                                let _e1060 = glow_2;
                                param_189 = _e1060.xyz;
                                let _e1062 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_187), (&param_188), (&param_189));
                                local_50 = _e1062;
                            } else {
                                let _e1063 = g_5;
                                param_190 = _e1063;
                                let _e1064 = cosine_1;
                                param_191 = _e1064;
                                let _e1065 = phase_u0028_f1_u003b_f1_u003b((&param_190), (&param_191));
                                local_50 = _e1065;
                            }
                            let _e1066 = local_50;
                            let _e1068 = light_2;
                            light_2 = (_e1068 * ((_e1050 * exp((-(_e1051) - _e1053))) * _e1066));
                            let _e1070 = n_5;
                            if (_e1070 < 5i) {
                                let _e1072 = n_5;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e1074 = indexable[_e1072];
                                let _e1075 = light_2;
                                let _e1077 = total;
                                total = (_e1077 + (_e1074 * _e1075));
                            } else {
                                let _e1079 = light_2;
                                if (_e1079 > 0f) {
                                    let _e1081 = light_2;
                                    let _e1082 = whole;
                                    whole = (_e1082 + _e1081);
                                    let _e1084 = light_2;
                                    let _e1085 = i_7;
                                    param_192 = _e1085;
                                    let _e1087 = settings_1[1u];
                                    param_193 = _e1087;
                                    let _e1089 = intensity_1[3u];
                                    param_194 = _e1089;
                                    let _e1090 = source_1;
                                    param_195 = _e1090.xyz;
                                    let _e1092 = p_20;
                                    param_196 = _e1092;
                                    let _e1093 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196));
                                    let _e1095 = lit_3;
                                    lit_3 = (_e1095 + (_e1084 * _e1093));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1097 = n_5;
                            n_5 = (_e1097 + 1i);
                        }
                    }
                    let _e1099 = whole;
                    if (_e1099 > 0f) {
                        let _e1101 = lit_3;
                        let _e1102 = whole;
                        let _e1104 = total;
                        total = (_e1104 * (_e1101 / _e1102));
                    }
                    let _e1106 = intensity_1;
                    let _e1109 = settings_1[2u];
                    let _e1111 = total;
                    let _e1114 = b_7;
                    let _e1115 = a_12;
                    let _e1118 = sum_2;
                    sum_2 = (_e1118 + ((((_e1106.xyz * _e1109) * _e1111) * 0.5f) * (_e1114 - _e1115)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1120 = m;
                    m = (_e1120 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1122 = slice_1;
            slice_1 = (_e1122 + 1i);
        }
    }
    let _e1127 = unnamed_1.fogData[4i][1u];
    let _e1130 = unnamed_1.fogData[2i];
    let _e1133 = sum_2;
    return ((_e1130.xyz * _e1127) * _e1133);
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
    var local_51: vec2<f32>;
    var k_5: i32;
    var local_52: vec2<f32>;

    let _e274 = unnamed.rainMap[2i][2u];
    let _e278 = unnamed.rainMap[2i][3u];
    if ((_e274 + _e278) > 0.5f) {
        let _e281 = (*limit_4);
        return vec2<f32>(0f, _e281);
    }
    let _e286 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e286);
    let _e290 = unnamed.weatherData[2i];
    let _e295 = unnamed.weatherData[3i][3u];
    slant_1 = (_e290.xy / vec2(max(_e295, 0.001f)));
    let _e299 = (*limit_4);
    span_4 = vec2<f32>(_e299, 0f);
    i_8 = 0i;
    loop {
        let _e301 = i_8;
        if (_e301 < 8i) {
            let _e303 = i_8;
            let _e304 = count_4;
            if (_e303 >= _e304) {
                break;
            }
            let _e306 = i_8;
            let _e311 = unnamed.weatherData[(4i + (2i * _e306))];
            lo_2 = _e311.xyz;
            let _e313 = i_8;
            let _e318 = unnamed.weatherData[(5i + (2i * _e313))];
            hi_2 = _e318.xyz;
            let _e321 = lo_2[1u];
            let _e323 = (*eye_7)[1u];
            h_4 = (_e321 - _e323);
            let _e325 = h_4;
            edge_3 = (0.081f + (0.03f * _e325));
            let _e329 = (*ray_14)[1u];
            wider = (-0.03f * _e329);
            let _e331 = (*eye_7);
            let _e333 = slant_1;
            let _e334 = h_4;
            q_10 = (_e331.xz - (_e333 * _e334));
            let _e337 = (*ray_14);
            let _e339 = slant_1;
            let _e341 = (*ray_14)[1u];
            turn_1 = (_e337.xz + (_e339 * _e341));
            let _e344 = q_10;
            let _e345 = lo_2;
            let _e347 = (_e344 - _e345.xz);
            let _e348 = hi_2;
            let _e350 = q_10;
            let _e351 = (_e348.xz - _e350);
            let _e357 = edge_3;
            at_11 = (vec4<f32>(_e347.x, _e347.y, _e351.x, _e351.y) + vec4(_e357));
            let _e360 = turn_1;
            let _e361 = turn_1;
            let _e362 = -(_e361);
            let _e368 = wider;
            by = (vec4<f32>(_e360.x, _e360.y, _e362.x, _e362.y) + vec4(_e368));
            let _e371 = (*limit_4);
            part_3 = vec2<f32>(0f, _e371);
            let _e374 = (*ray_14)[1u];
            if (abs(_e374) > 0.000001f) {
                let _e378 = (*ray_14)[1u];
                if (_e378 > 0f) {
                    let _e380 = (*limit_4);
                    let _e381 = h_4;
                    let _e383 = (*ray_14)[1u];
                    local_51 = vec2<f32>(0f, min(_e380, (_e381 / _e383)));
                } else {
                    let _e387 = h_4;
                    let _e389 = (*ray_14)[1u];
                    let _e392 = (*limit_4);
                    local_51 = vec2<f32>(max(0f, (_e387 / _e389)), _e392);
                }
                let _e394 = local_51;
                part_3 = _e394;
            } else {
                let _e395 = h_4;
                if (_e395 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e397 = k_5;
                if (_e397 < 4i) {
                    let _e399 = k_5;
                    let _e401 = by[_e399];
                    if (abs(_e401) > 0.000001f) {
                        let _e404 = k_5;
                        let _e406 = by[_e404];
                        if (_e406 > 0f) {
                            let _e409 = part_3[0u];
                            let _e410 = k_5;
                            let _e412 = at_11[_e410];
                            let _e414 = k_5;
                            let _e416 = by[_e414];
                            let _e420 = part_3[1u];
                            local_52 = vec2<f32>(max(_e409, (-(_e412) / _e416)), _e420);
                        } else {
                            let _e423 = part_3[0u];
                            let _e425 = part_3[1u];
                            let _e426 = k_5;
                            let _e428 = at_11[_e426];
                            let _e430 = k_5;
                            let _e432 = by[_e430];
                            local_52 = vec2<f32>(_e423, min(_e425, (-(_e428) / _e432)));
                        }
                        let _e436 = local_52;
                        part_3 = _e436;
                    } else {
                        let _e437 = k_5;
                        let _e439 = at_11[_e437];
                        if (_e439 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e442 = k_5;
                    k_5 = (_e442 + 1i);
                }
            }
            let _e445 = part_3[1u];
            let _e447 = part_3[0u];
            if (_e445 > _e447) {
                let _e450 = span_4[0u];
                let _e452 = part_3[0u];
                let _e455 = span_4[1u];
                let _e457 = part_3[1u];
                span_4 = vec2<f32>(min(_e450, _e452), max(_e455, _e457));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e460 = i_8;
            i_8 = (_e460 + 1i);
        }
    }
    let _e462 = span_4;
    return _e462;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_53: f32;
    var param_197: f32;
    var param_198: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_54: vec2<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: f32;
    var haze: f32;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: f32;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: f32;
    var param_208: f32;
    var param_209: vec2<i32>;
    var param_210: f32;
    var param_211: f32;
    var param_212: vec2<f32>;
    var param_213: vec4<f32>;
    var param_214: vec4<f32>;
    var span_5: vec2<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var param_218: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_55: f32;
    var enter_1: f32;
    var local_56: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_57: f32;
    var p_21: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_58: f32;
    var param_219: vec3<f32>;
    var param_220: i32;
    var local_59: f32;
    var param_221: vec3<f32>;
    var param_222: i32;
    var param_223: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_224: i32;
    var param_225: vec3<f32>;
    var param_226: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_60: f32;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: vec4<f32>;
    var param_232: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: f32;
    var param_235: vec2<i32>;
    var param_236: vec3<f32>;
    var param_237: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: f32;
    var param_241: f32;
    var param_242: vec2<i32>;
    var param_243: f32;
    var param_244: f32;
    var param_245: vec2<f32>;
    var param_246: vec4<f32>;
    var param_247: vec4<f32>;
    var phi_5549_: bool;
    var phi_5581_: bool;
    var phi_5599_: bool;
    var phi_5614_: bool;
    var phi_5644_: bool;
    var phi_5652_: bool;
    var phi_5907_: bool;
    var phi_6072_: bool;

    let _e364 = unnamed_1.fogData[0i][3u];
    time_3 = _e364;
    let _e368 = unnamed_1.fogData[3i][2u];
    g_6 = _e368;
    let _e372 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e372);
    let _e377 = unnamed_1.fogData[6i][1u];
    let _e378 = (_e377 > 0f);
    phi_5549_ = _e378;
    if _e378 {
        let _e382 = unnamed_1.fogData[7i][3u];
        phi_5549_ = (_e382 > 0f);
    }
    let _e385 = phi_5549_;
    clouds_2 = _e385;
    let _e386 = (*l_4);
    let _e387 = (*l_4);
    if (dot(_e386, _e387) > 0f) {
        let _e393 = unnamed_1.fogData[4i][0u];
        local_53 = _e393;
    } else {
        local_53 = 0f;
    }
    let _e394 = local_53;
    let _e396 = (*ray_15);
    let _e397 = (*l_4);
    let _e399 = g_6;
    param_197 = _e399;
    param_198 = dot(_e396, _e397);
    let _e400 = phase_u0028_f1_u003b_f1_u003b((&param_197), (&param_198));
    sunPhase = ((3.1415927f * _e394) * _e400);
    let _e402 = sunPhase;
    let _e403 = (_e402 > 0f);
    phi_5581_ = _e403;
    if _e403 {
        let _e406 = unnamed_1.fogData[48i];
        phi_5581_ = any((_e406.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e411 = phi_5581_;
    sunlit = _e411;
    let _e415 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e415);
    let _e420 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e420);
    let _e425 = unnamed_1.fogData[4i][1u];
    let _e426 = (_e425 > 0f);
    phi_5599_ = _e426;
    if _e426 {
        let _e430 = unnamed.localLights[0i][0u];
        phi_5599_ = (_e430 > 0.5f);
    }
    let _e433 = phi_5599_;
    lamps = _e433;
    let _e434 = lamps;
    phi_5614_ = _e434;
    if _e434 {
        let _e438 = unnamed_1.fogData[2i][3u];
        let _e439 = rainHaze_1;
        let _e441 = snowHaze_1;
        let _e446 = unnamed_1.fogData[54i][2u];
        phi_5614_ = ((((_e438 + _e439) + _e441) + _e446) > 0f);
    }
    let _e450 = phi_5614_;
    halos = _e450;
    let _e451 = rainHaze_1;
    let _e452 = snowHaze_1;
    if ((_e451 + _e452) > 0f) {
        let _e455 = (*eye_8);
        param_199 = _e455;
        let _e456 = (*ray_15);
        param_200 = _e456;
        let _e457 = (*limit_5);
        param_201 = _e457;
        let _e458 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_199), (&param_200), (&param_201));
        local_54 = _e458;
    } else {
        let _e459 = (*limit_5);
        local_54 = vec2<f32>(_e459, 0f);
    }
    let _e461 = local_54;
    cover_3 = _e461;
    let _e462 = sunlit;
    let _e464 = volumes_1;
    let _e466 = (!(_e462) && (_e464 == 0i));
    phi_5644_ = _e466;
    if _e466 {
        let _e470 = unnamed_1.fogData[54i][2u];
        phi_5644_ = (_e470 <= 0f);
    }
    let _e473 = phi_5644_;
    phi_5652_ = _e473;
    if _e473 {
        let _e475 = cover_3[1u];
        let _e477 = cover_3[0u];
        phi_5652_ = (_e475 <= _e477);
    }
    let _e480 = phi_5652_;
    if _e480 {
        let _e481 = rainHaze_1;
        let _e482 = snowHaze_1;
        haze = (_e481 + _e482);
        let _e484 = (*eye_8);
        param_202 = _e484;
        let _e485 = (*ray_15);
        param_203 = _e485;
        let _e486 = (*limit_5);
        param_204 = _e486;
        let _e487 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_202), (&param_203), (&param_204));
        let _e489 = haze;
        let _e490 = (*limit_5);
        (*transmittance) = exp((-(_e487) - (_e489 * _e490)));
        let _e496 = unnamed_1.fogData[2i];
        let _e500 = unnamed_1.fogData[5i];
        let _e503 = (*transmittance);
        (*scattered_1) = ((_e496.xyz * _e500.xyz) * (1f - _e503));
        let _e506 = halos;
        if _e506 {
            let _e507 = haze;
            let _e508 = (*limit_5);
            let _e511 = haze;
            let _e512 = (*limit_5);
            let _e515 = (*eye_8);
            param_205 = _e515;
            let _e516 = (*ray_15);
            param_206 = _e516;
            let _e517 = (*limit_5);
            param_207 = _e517;
            let _e518 = (*offset_3);
            param_208 = _e518;
            let _e519 = (*tile_4);
            param_209 = _e519;
            let _e520 = rainHaze_1;
            param_210 = _e520;
            let _e521 = snowHaze_1;
            param_211 = _e521;
            let _e522 = cover_3;
            param_212 = _e522;
            param_213 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e507 * _e508));
            param_214 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e511 * _e512));
            let _e523 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212), (&param_213), (&param_214));
            let _e524 = (*scattered_1);
            (*scattered_1) = (_e524 + _e523);
        }
        return;
    }
    let _e526 = (*eye_8);
    param_215 = _e526;
    let _e527 = (*ray_15);
    param_216 = _e527;
    let _e528 = (*limit_5);
    param_217 = _e528;
    let _e529 = volumes_1;
    param_218 = _e529;
    let _e530 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_215), (&param_216), (&param_217), (&param_218));
    span_5 = _e530;
    let _e531 = (*limit_5);
    let _e532 = (*steps_1);
    even_1 = (_e531 / f32(_e532));
    let _e536 = span_5[1u];
    let _e538 = span_5[0u];
    crossed = max((_e536 - _e538), 0f);
    let _e541 = crossed;
    let _e542 = (*limit_5);
    let _e546 = crossed;
    let _e548 = crossed;
    let _e549 = even_1;
    extra = (((0.5f * (1f - (_e541 / _e542))) * _e546) / (_e548 + _e549));
    let _e552 = extra;
    let _e554 = (*limit_5);
    sparse = ((1f - _e552) / _e554);
    let _e556 = crossed;
    if (_e556 > 0f) {
        let _e558 = sparse;
        let _e559 = extra;
        let _e560 = crossed;
        local_55 = (_e558 + (_e559 / _e560));
    } else {
        let _e563 = sparse;
        local_55 = _e563;
    }
    let _e564 = local_55;
    dense = _e564;
    let _e565 = crossed;
    if (_e565 > 0f) {
        let _e568 = span_5[0u];
        let _e569 = sparse;
        local_56 = (_e568 * _e569);
    } else {
        local_56 = 2f;
    }
    let _e571 = local_56;
    enter_1 = _e571;
    let _e572 = enter_1;
    let _e573 = crossed;
    let _e574 = dense;
    leave = (_e572 + (_e573 * _e574));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e577 = k_6;
        if (_e577 < 256i) {
            let _e579 = k_6;
            let _e580 = (*steps_1);
            if (_e579 >= _e580) {
                break;
            }
            let _e582 = k_6;
            let _e584 = (*offset_3);
            let _e586 = (*steps_1);
            share_3 = ((f32(_e582) + _e584) / f32(_e586));
            let _e589 = share_3;
            let _e590 = sparse;
            t_7 = (_e589 / _e590);
            let _e592 = even_1;
            dt_1 = _e592;
            let _e593 = extra;
            if (_e593 > 0f) {
                let _e595 = share_3;
                let _e596 = enter_1;
                let _e598 = share_3;
                let _e599 = leave;
                within = ((_e595 >= _e596) && (_e598 < _e599));
                let _e602 = share_3;
                let _e603 = enter_1;
                if (_e602 >= _e603) {
                    let _e605 = within;
                    if _e605 {
                        let _e607 = span_5[0u];
                        let _e608 = share_3;
                        let _e609 = enter_1;
                        let _e611 = dense;
                        local_57 = (_e607 + ((_e608 - _e609) / _e611));
                    } else {
                        let _e615 = span_5[1u];
                        let _e616 = share_3;
                        let _e617 = leave;
                        let _e619 = sparse;
                        local_57 = (_e615 + ((_e616 - _e617) / _e619));
                    }
                    let _e622 = local_57;
                    t_7 = _e622;
                }
                let _e623 = (*steps_1);
                let _e625 = within;
                let _e626 = dense;
                let _e627 = sparse;
                dt_1 = (1f / (f32(_e623) * select(_e627, _e626, _e625)));
            }
            let _e631 = (*eye_8);
            let _e632 = (*ray_15);
            let _e633 = t_7;
            p_21 = (_e631 + (_e632 * _e633));
            let _e639 = unnamed_1.fogData[2i][3u];
            let _e643 = unnamed_1.fogData[3i][1u];
            let _e646 = p_21[1u];
            let _e650 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e639 * exp((-(_e643) * max((_e646 - _e650), 0f))));
            let _e656 = fog_1;
            base = _e656;
            let _e657 = t_7;
            let _e659 = cover_3[0u];
            let _e660 = (_e657 < _e659);
            phi_5907_ = _e660;
            if !(_e660) {
                let _e662 = t_7;
                let _e664 = cover_3[1u];
                phi_5907_ = (_e662 > _e664);
            }
            let _e667 = phi_5907_;
            open_1 = _e667;
            let _e668 = rainHaze_1;
            if (_e668 > 0f) {
                let _e670 = open_1;
                if _e670 {
                    let _e671 = rainHaze_1;
                    local_58 = _e671;
                } else {
                    let _e672 = rainHaze_1;
                    let _e673 = p_21;
                    param_219 = _e673;
                    param_220 = 0i;
                    let _e674 = airCover_u0028_vf3_u003b_i1_u003b((&param_219), (&param_220));
                    local_58 = (_e672 * (1f - _e674));
                }
                let _e677 = local_58;
                let _e678 = fog_1;
                fog_1 = (_e678 + _e677);
            }
            let _e680 = snowHaze_1;
            if (_e680 > 0f) {
                let _e682 = open_1;
                if _e682 {
                    let _e683 = snowHaze_1;
                    local_59 = _e683;
                } else {
                    let _e684 = snowHaze_1;
                    let _e685 = p_21;
                    param_221 = _e685;
                    param_222 = 1i;
                    let _e686 = airCover_u0028_vf3_u003b_i1_u003b((&param_221), (&param_222));
                    local_59 = (_e684 * (1f - _e686));
                }
                let _e689 = local_59;
                let _e690 = fog_1;
                fog_1 = (_e690 + _e689);
            }
            let _e692 = p_21;
            param_223 = _e692;
            let _e693 = mistDensity_u0028_vf3_u003b((&param_223));
            let _e694 = fog_1;
            fog_1 = (_e694 + _e693);
            let _e696 = fog_1;
            extinction = _e696;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e697 = v_5;
                if (_e697 < 8i) {
                    let _e699 = v_5;
                    let _e700 = volumes_1;
                    if (_e699 >= _e700) {
                        break;
                    }
                    let _e702 = v_5;
                    param_224 = _e702;
                    let _e703 = p_21;
                    param_225 = _e703;
                    let _e704 = time_3;
                    param_226 = _e704;
                    let _e705 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_224), (&param_225), (&param_226));
                    density_4 = _e705;
                    let _e706 = density_4;
                    if (_e706 <= 0f) {
                        continue;
                    }
                    let _e708 = v_5;
                    let _e714 = unnamed_1.fogData[((8i + (5i * _e708)) + 1i)];
                    material = _e714;
                    let _e715 = density_4;
                    let _e716 = extinction;
                    extinction = (_e716 + _e715);
                    let _e718 = material;
                    let _e720 = density_4;
                    let _e722 = smoke;
                    smoke = (_e722 + (_e718.xyz * _e720));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e724 = v_5;
                    v_5 = (_e724 + 1i);
                }
            }
            let _e726 = extinction;
            if (_e726 <= 0.0000001f) {
                continue;
            }
            let _e728 = sunlit;
            if _e728 {
                let _e729 = p_21;
                param_227 = _e729;
                let _e730 = sunShadow_u0028_vf3_u003b((&param_227));
                local_60 = _e730;
            } else {
                local_60 = 0f;
            }
            let _e731 = local_60;
            sun_2 = _e731;
            let _e732 = sun_2;
            if (_e732 > 0f) {
                let _e734 = p_21;
                param_228 = _e734;
                let _e735 = smokeSun_u0028_vf3_u003b((&param_228));
                let _e736 = sun_2;
                sun_2 = (_e736 * _e735);
            }
            let _e738 = clouds_2;
            let _e739 = sun_2;
            if (_e738 && (_e739 > 0f)) {
                let _e742 = p_21;
                param_229 = _e742;
                let _e743 = (*l_4);
                param_230 = _e743;
                let _e745 = unnamed.cloudLayer;
                param_231 = _e745;
                let _e747 = unnamed.cloudMap;
                param_232 = _e747;
                let _e748 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_229), (&param_230), (&param_231), (&param_232));
                let _e749 = sun_2;
                sun_2 = (_e749 * _e748);
            }
            let _e751 = sunPhase;
            let _e752 = sun_2;
            let _e756 = unnamed_1.fogData[48i];
            let _e761 = unnamed_1.fogData[5i];
            light_3 = ((_e756.xyz * (_e751 * _e752)) + _e761.xyz);
            let _e766 = unnamed_1.fogData[2i];
            let _e768 = fog_1;
            let _e770 = smoke;
            let _e772 = light_3;
            source_2 = (((_e766.xyz * _e768) + _e770) * _e772);
            let _e774 = lamps;
            phi_6072_ = _e774;
            if _e774 {
                let _e775 = smoke;
                phi_6072_ = any((_e775 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e779 = phi_6072_;
            if _e779 {
                let _e780 = smoke;
                let _e784 = unnamed_1.fogData[4i][1u];
                let _e786 = p_21;
                param_233 = _e786;
                let _e787 = t_7;
                param_234 = _e787;
                let _e788 = (*tile_4);
                param_235 = _e788;
                let _e789 = (*ray_15);
                param_236 = _e789;
                let _e790 = g_6;
                param_237 = _e790;
                let _e791 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_233), (&param_234), (&param_235), (&param_236), (&param_237));
                let _e793 = source_2;
                source_2 = (_e793 + ((_e780 * _e784) * _e791));
            }
            let _e795 = extinction;
            let _e797 = dt_1;
            fade = exp((-(_e795) * _e797));
            let _e800 = (*transmittance);
            let _e801 = source_2;
            let _e803 = fade;
            let _e806 = extinction;
            let _e809 = (*scattered_1);
            (*scattered_1) = (_e809 + (((_e801 * _e800) * (1f - _e803)) / vec3(_e806)));
            let _e811 = fade;
            let _e812 = (*transmittance);
            (*transmittance) = (_e812 * _e811);
            let _e814 = extinction;
            let _e815 = base;
            let _e817 = dt_1;
            let _e819 = thicker_1;
            thicker_1 = (_e819 + ((_e814 - _e815) * _e817));
            let _e821 = t_7;
            let _e822 = dt_1;
            passed = vec4((_e821 + (0.5f * _e822)));
            let _e826 = early_1;
            let _e827 = thicker_1;
            let _e829 = (*limit_5);
            let _e831 = passed;
            early_1 = select(_e826, vec4(_e827), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e829) >= _e831));
            let _e834 = late_1;
            let _e835 = thicker_1;
            let _e837 = (*limit_5);
            let _e839 = passed;
            late_1 = select(_e834, vec4(_e835), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e837) >= _e839));
            continue;
        } else {
            break;
        }
        continuing {
            let _e842 = k_6;
            k_6 = (_e842 + 1i);
        }
    }
    let _e844 = halos;
    if _e844 {
        let _e845 = (*eye_8);
        param_238 = _e845;
        let _e846 = (*ray_15);
        param_239 = _e846;
        let _e847 = (*limit_5);
        param_240 = _e847;
        let _e848 = (*offset_3);
        param_241 = _e848;
        let _e849 = (*tile_4);
        param_242 = _e849;
        let _e850 = rainHaze_1;
        param_243 = _e850;
        let _e851 = snowHaze_1;
        param_244 = _e851;
        let _e852 = cover_3;
        param_245 = _e852;
        let _e853 = early_1;
        param_246 = _e853;
        let _e854 = late_1;
        param_247 = _e854;
        let _e855 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
        let _e856 = (*scattered_1);
        (*scattered_1) = (_e856 + _e855);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_248: i32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: f32;
    var b_8: vec2<f32>;
    var param_252: i32;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: f32;
    var phi_6315_: bool;
    var phi_6332_: bool;

    let _e270 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e270);
    v_6 = 0i;
    loop {
        let _e272 = v_6;
        if (_e272 < 8i) {
            let _e274 = v_6;
            let _e275 = volumes_2;
            if (_e274 >= _e275) {
                break;
            }
            let _e277 = v_6;
            let _e284 = unnamed_1.fogData[((8i + (5i * _e277)) + 4i)][0u];
            if (_e284 <= 0f) {
                continue;
            }
            let _e286 = v_6;
            param_248 = _e286;
            let _e287 = (*eye_9);
            param_249 = _e287;
            let _e288 = (*ray_16);
            param_250 = _e288;
            let _e289 = (*limit_6);
            param_251 = _e289;
            let _e290 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_248), (&param_249), (&param_250), (&param_251));
            a_13 = _e290;
            let _e291 = v_6;
            param_252 = _e291;
            let _e292 = (*eye_9);
            param_253 = _e292;
            let _e293 = (*other_1);
            param_254 = _e293.xyz;
            let _e296 = (*other_1)[3u];
            param_255 = _e296;
            let _e297 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_252), (&param_253), (&param_254), (&param_255));
            b_8 = _e297;
            let _e299 = a_13[1u];
            let _e301 = a_13[0u];
            let _e302 = (_e299 <= _e301);
            phi_6315_ = _e302;
            if _e302 {
                let _e304 = b_8[1u];
                let _e306 = b_8[0u];
                phi_6315_ = (_e304 <= _e306);
            }
            let _e309 = phi_6315_;
            if _e309 {
                continue;
            }
            let _e311 = a_13[1u];
            let _e313 = a_13[0u];
            let _e314 = (_e311 <= _e313);
            phi_6332_ = _e314;
            if !(_e314) {
                let _e317 = b_8[1u];
                let _e319 = b_8[0u];
                phi_6332_ = (_e317 <= _e319);
            }
            let _e322 = phi_6332_;
            if _e322 {
                return false;
            }
            let _e324 = a_13[0u];
            let _e326 = b_8[0u];
            let _e330 = a_13[1u];
            let _e332 = b_8[1u];
            let _e336 = v_6;
            let _e343 = unnamed_1.fogData[((8i + (5i * _e336)) + 1i)][3u];
            if ((max(abs((_e324 - _e326)), abs((_e330 - _e332))) * _e343) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e346 = v_6;
            v_6 = (_e346 + 1i);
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
    var param_256: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_257: i32;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: f32;
    var sphere_1: vec4<f32>;
    var local_61: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6453_: bool;
    var phi_6575_: bool;

    let _e276 = (*eye_10)[1u];
    let _e278 = (*ray_17)[1u];
    let _e279 = (*near_2);
    let _e283 = (*eye_10)[1u];
    let _e285 = (*ray_17)[1u];
    let _e286 = (*far_2);
    low_4 = min((_e276 + (_e278 * _e279)), (_e283 + (_e285 * _e286)));
    let _e293 = unnamed_1.fogData[2i][3u];
    let _e297 = unnamed_1.fogData[3i][1u];
    let _e299 = low_4;
    let _e303 = unnamed_1.fogData[3i][0u];
    let _e312 = unnamed.weatherData[0i][3u];
    let _e318 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e293 * exp((-(_e297) * max((_e299 - _e303), 0f)))) + (0.012f * _e312)) + (0.03f * _e318));
    let _e324 = unnamed_1.fogData[54i][2u];
    if (_e324 > 0f) {
        k_7 = 0i;
        loop {
            let _e326 = k_7;
            if (_e326 < 3i) {
                let _e328 = (*eye_10);
                let _e329 = (*ray_17);
                let _e330 = (*near_2);
                let _e331 = (*far_2);
                let _e332 = k_7;
                p_22 = (_e328 + (_e329 * mix(_e330, _e331, (0.5f * f32(_e332)))));
                let _e338 = p_22;
                param_256 = _e338.xz;
                let _e340 = mistAt_u0028_vf2_u003b((&param_256));
                here_2 = _e340;
                let _e342 = here_2[1u];
                let _e343 = (_e342 > 0f);
                phi_6453_ = _e343;
                if _e343 {
                    let _e345 = p_22[1u];
                    let _e347 = here_2[0u];
                    let _e351 = unnamed_1.fogData[54i][0u];
                    let _e356 = unnamed_1.fogData[54i][3u];
                    let _e360 = unnamed_1.fogData[54i][1u];
                    phi_6453_ = (_e345 < ((_e347 + _e351) + (_e356 * _e360)));
                }
                let _e365 = phi_6453_;
                if _e365 {
                    let _e369 = unnamed_1.fogData[54i][2u];
                    let _e370 = sum_3;
                    sum_3 = (_e370 + _e369);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e372 = k_7;
                k_7 = (_e372 + 1i);
            }
        }
    }
    let _e377 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e377);
    v_7 = 0i;
    loop {
        let _e379 = v_7;
        if (_e379 < 8i) {
            let _e381 = v_7;
            let _e382 = volumes_3;
            if (_e381 >= _e382) {
                break;
            }
            let _e384 = v_7;
            let _e391 = unnamed_1.fogData[((8i + (5i * _e384)) + 4i)][0u];
            if (_e391 > 0f) {
                let _e393 = v_7;
                param_257 = _e393;
                let _e394 = (*eye_10);
                param_258 = _e394;
                let _e395 = (*ray_17);
                param_259 = _e395;
                let _e396 = (*far_2);
                param_260 = _e396;
                let _e397 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_257), (&param_258), (&param_259), (&param_260));
                part_4 = _e397;
                let _e399 = part_4[1u];
                let _e401 = part_4[0u];
                let _e402 = (*near_2);
                if (_e399 > max(_e401, _e402)) {
                    let _e405 = v_7;
                    let _e412 = unnamed_1.fogData[((8i + (5i * _e405)) + 1i)][3u];
                    let _e414 = sum_3;
                    sum_3 = (_e414 + (1.7f * _e412));
                }
                continue;
            }
            let _e416 = v_7;
            let _e422 = unnamed_1.fogData[((8i + (5i * _e416)) + 0i)];
            sphere_1 = _e422;
            let _e423 = sphere_1;
            let _e425 = (*eye_10);
            local_61 = (_e423.xyz - _e425);
            let _e427 = local_61;
            let _e428 = (*ray_17);
            middle_1 = dot(_e427, _e428);
            let _e431 = sphere_1[3u];
            let _e433 = sphere_1[3u];
            r2_3 = (_e431 * _e433);
            let _e435 = r2_3;
            let _e436 = local_61;
            let _e437 = local_61;
            let _e439 = middle_1;
            let _e440 = middle_1;
            inside_5 = (_e435 - (dot(_e436, _e437) - (_e439 * _e440)));
            let _e444 = inside_5;
            if (_e444 <= 0f) {
                continue;
            }
            let _e446 = inside_5;
            reach_2 = sqrt(_e446);
            let _e448 = inside_5;
            let _e449 = r2_3;
            depth_4 = (_e448 / _e449);
            let _e451 = middle_1;
            let _e452 = reach_2;
            let _e454 = (*far_2);
            let _e455 = ((_e451 - _e452) < _e454);
            phi_6575_ = _e455;
            if _e455 {
                let _e456 = middle_1;
                let _e457 = reach_2;
                let _e459 = (*near_2);
                phi_6575_ = ((_e456 + _e457) > _e459);
            }
            let _e462 = phi_6575_;
            if _e462 {
                let _e463 = depth_4;
                let _e465 = depth_4;
                let _e467 = v_7;
                let _e474 = unnamed_1.fogData[((8i + (5i * _e467)) + 1i)][3u];
                let _e476 = sum_3;
                sum_3 = (_e476 + (((1.7f * _e463) * _e465) * _e474));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = v_7;
            v_7 = (_e478 + 1i);
        }
    }
    let _e480 = sum_3;
    return _e480;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e254 = (*position_1);
    let _e255 = (*size_7);
    ndc = (((_e254 / vec2<f32>(_e255)) * 2f) - vec2(1f));
    let _e262 = ndc[1u];
    ndc[1u] = -(_e262);
    let _e265 = ndc;
    return _e265;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_261: vec2<f32>;
    var param_262: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_62: vec4<f32>;

    let _e260 = (*at_12);
    texel_5 = (vec2(2i) * _e260);
    let _e265 = unnamed_1.fogMatrices[0i];
    let _e266 = texel_5;
    param_261 = (vec2<f32>(_e266) + vec2(1f));
    let _e270 = (*size_8);
    param_262 = _e270;
    let _e271 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_261), (&param_262));
    let _e272 = texel_5;
    let _e273 = textureLoad(sceneDepthTexture, _e272, 0i);
    hit = (_e265 * vec4<f32>(_e271.x, _e271.y, _e273.x, 1f));
    let _e279 = hit;
    let _e282 = hit[3u];
    let _e287 = unnamed_1.fogData[0i];
    path = ((_e279.xyz / vec3(_e282)) - _e287.xyz);
    let _e290 = path;
    dist_1 = length(_e290);
    let _e292 = dist_1;
    let _e294 = dist_1;
    if ((_e292 > 0.00001f) && (_e294 < 1000000000000000000000000000000f)) {
        let _e297 = path;
        let _e298 = dist_1;
        let _e300 = (_e297 / vec3(_e298));
        let _e301 = dist_1;
        let _e305 = unnamed_1.fogData[3i][3u];
        local_62 = vec4<f32>(_e300.x, _e300.y, _e300.z, min(_e301, _e305));
    } else {
        local_62 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e311 = local_62;
    return _e311;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e255 = (*f_8);
    g_7 = (1f - _e255);
    let _e257 = (*f_8);
    let _e258 = (*f_8);
    f2_ = (_e257 * _e258);
    let _e260 = g_7;
    let _e261 = g_7;
    g2_ = (_e260 * _e261);
    let _e263 = g2_;
    let _e264 = g_7;
    let _e266 = f2_;
    let _e268 = (*f_8);
    let _e272 = g2_;
    let _e274 = g_7;
    let _e278 = f2_;
    let _e279 = (*f_8);
    return (vec4<f32>((_e263 * _e264), (4f - ((3f * _e266) * (2f - _e268))), (4f - ((3f * _e272) * (2f - _e274))), (_e278 * _e279)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_263: f32;
    var down: vec4<f32>;
    var param_264: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var i_9: i32;
    var ends: array<f32, 16>;
    var param_265: vec2<i32>;
    var param_266: vec2<i32>;
    var density_5: f32;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: f32;
    var param_270: f32;
    var whole_1: bool;
    var i_10: i32;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var phi_6752_: bool;
    var phi_6805_: bool;

    let _e282 = (*size_9);
    last_2 = ((_e282 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e288 = (*texel_6);
    first_6 = (((_e288 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e296 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e296 & vec2(1i))) * 0.5f));
    let _e304 = f_9[0u];
    param_263 = _e304;
    let _e305 = spline_u0028_f1_u003b((&param_263));
    across_3 = _e305;
    let _e307 = f_9[1u];
    param_264 = _e307;
    let _e308 = spline_u0028_f1_u003b((&param_264));
    down = _e308;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e309 = (*limit_7);
    near_3 = _e309;
    let _e310 = (*limit_7);
    far_3 = _e310;
    i_9 = 0i;
    loop {
        let _e311 = i_9;
        if (_e311 < 16i) {
            let _e313 = i_9;
            let _e314 = first_6;
            let _e315 = i_9;
            let _e317 = i_9;
            let _e322 = last_2;
            param_265 = clamp((_e314 + vec2<i32>((_e315 & 3i), (_e317 >> u32(2i)))), vec2<i32>(0i, 0i), _e322);
            let _e324 = (*size_9);
            param_266 = _e324;
            let _e325 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_265), (&param_266));
            ends[_e313] = _e325.w;
            let _e328 = near_3;
            let _e329 = i_9;
            let _e331 = ends[_e329];
            near_3 = min(_e328, _e331);
            let _e333 = far_3;
            let _e334 = i_9;
            let _e336 = ends[_e334];
            far_3 = max(_e333, _e336);
            let _e338 = i_9;
            let _e341 = across_3[(_e338 & 3i)];
            let _e342 = i_9;
            let _e346 = down[(_e342 >> u32(2i))];
            let _e348 = i_9;
            let _e350 = ends[_e348];
            let _e352 = mean_1;
            mean_1 = (_e352 + ((_e341 * _e346) * _e350));
            continue;
        } else {
            break;
        }
        continuing {
            let _e354 = i_9;
            i_9 = (_e354 + 1i);
        }
    }
    let _e356 = (*eye_11);
    param_267 = _e356;
    let _e357 = (*ray_18);
    param_268 = _e357;
    let _e358 = near_3;
    param_269 = _e358;
    let _e359 = far_3;
    param_270 = _e359;
    let _e360 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_267), (&param_268), (&param_269), (&param_270));
    density_5 = _e360;
    let _e361 = far_3;
    let _e362 = near_3;
    let _e364 = density_5;
    let _e366 = (((_e361 - _e362) * _e364) < 0.25f);
    phi_6752_ = _e366;
    if _e366 {
        let _e367 = mean_1;
        let _e368 = (*limit_7);
        let _e371 = density_5;
        phi_6752_ = ((abs((_e367 - _e368)) * _e371) < 0.02f);
    }
    let _e375 = phi_6752_;
    whole_1 = _e375;
    i_10 = 0i;
    loop {
        let _e376 = i_10;
        if (_e376 < 16i) {
            let _e378 = i_10;
            let _e381 = across_3[(_e378 & 3i)];
            let _e382 = i_10;
            let _e386 = down[(_e382 >> u32(2i))];
            weight = (_e381 * _e386);
            let _e388 = first_6;
            let _e389 = i_10;
            let _e391 = i_10;
            let _e396 = last_2;
            let _e398 = textureLoad(marchedTexture, clamp((_e388 + vec2<i32>((_e389 & 3i), (_e391 >> u32(2i)))), vec2<i32>(0i, 0i), _e396), 0i);
            marchedFog = _e398;
            let _e399 = whole_1;
            let _e400 = !(_e399);
            phi_6805_ = _e400;
            if _e400 {
                let _e401 = i_10;
                let _e403 = ends[_e401];
                let _e404 = (*limit_7);
                let _e407 = density_5;
                let _e410 = marchedFog[3u];
                phi_6805_ = (((abs((_e403 - _e404)) * _e407) * _e410) > 0.035f);
            }
            let _e414 = phi_6805_;
            if _e414 {
                continue;
            }
            let _e415 = weight;
            let _e416 = marchedFog;
            let _e418 = sum_4;
            sum_4 = (_e418 + (_e416 * _e415));
            let _e420 = weight;
            let _e421 = total_1;
            total_1 = (_e421 + _e420);
            continue;
        } else {
            break;
        }
        continuing {
            let _e423 = i_10;
            i_10 = (_e423 + 1i);
        }
    }
    let _e425 = sum_4;
    let _e426 = total_1;
    (*fog_2) = (_e425 / vec4(max(_e426, 0.00001f)));
    let _e430 = total_1;
    return (_e430 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_271: vec2<i32>;
    var param_272: vec2<i32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: f32;
    var param_276: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right: vec2<i32>;
    var below_2: vec2<i32>;
    var a_14: vec4<f32>;
    var param_277: vec2<i32>;
    var param_278: vec2<i32>;
    var b_9: vec4<f32>;
    var param_279: vec2<i32>;
    var param_280: vec2<i32>;
    var c_9: vec4<f32>;
    var param_281: vec2<i32>;
    var param_282: vec2<i32>;
    var d_4: vec4<f32>;
    var param_283: vec2<i32>;
    var param_284: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: f32;
    var param_288: f32;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: f32;
    var param_292: vec4<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: vec4<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: f32;
    var param_300: vec4<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: vec4<f32>;
    var sum_5: f32;
    var phi_6847_: bool;
    var phi_7007_: bool;

    let _e310 = unnamed_1.fogData[5i][3u];
    let _e311 = (_e310 <= 0f);
    phi_6847_ = _e311;
    if _e311 {
        let _e312 = (*texel_7);
        param_271 = _e312;
        let _e313 = (*size_10);
        param_272 = _e313;
        let _e314 = (*eye_12);
        param_273 = _e314;
        let _e315 = (*ray_19);
        param_274 = _e315;
        let _e316 = (*limit_8);
        param_275 = _e316;
        let _e317 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276));
        let _e318 = param_276;
        (*fog_3) = _e318;
        phi_6847_ = _e317;
    }
    let _e320 = phi_6847_;
    if _e320 {
        return true;
    }
    let _e321 = (*size_10);
    last_3 = ((_e321 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e327 = (*texel_7);
    first_7 = ((_e327 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e333 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e333 & vec2(1i))) * 0.5f));
    let _e341 = f_10[0u];
    let _e344 = f_10[1u];
    let _e348 = f_10[0u];
    let _e350 = f_10[1u];
    let _e354 = f_10[0u];
    let _e357 = f_10[1u];
    let _e360 = f_10[0u];
    let _e362 = f_10[1u];
    weights = vec4<f32>(((1f - _e341) * (1f - _e344)), (_e348 * (1f - _e350)), ((1f - _e354) * _e357), (_e360 * _e362));
    let _e365 = first_7;
    let _e368 = last_3;
    across_4 = min((_e365 + vec2(1i)), _e368);
    let _e370 = first_7;
    first_7 = max(_e370, vec2<i32>(0i, 0i));
    let _e373 = across_4[0u];
    let _e375 = first_7[1u];
    right = vec2<i32>(_e373, _e375);
    let _e378 = first_7[0u];
    let _e380 = across_4[1u];
    below_2 = vec2<i32>(_e378, _e380);
    let _e382 = first_7;
    param_277 = _e382;
    let _e383 = (*size_10);
    param_278 = _e383;
    let _e384 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_277), (&param_278));
    a_14 = _e384;
    let _e385 = right;
    param_279 = _e385;
    let _e386 = (*size_10);
    param_280 = _e386;
    let _e387 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_279), (&param_280));
    b_9 = _e387;
    let _e388 = below_2;
    param_281 = _e388;
    let _e389 = (*size_10);
    param_282 = _e389;
    let _e390 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_281), (&param_282));
    c_9 = _e390;
    let _e391 = across_4;
    param_283 = _e391;
    let _e392 = (*size_10);
    param_284 = _e392;
    let _e393 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_283), (&param_284));
    d_4 = _e393;
    let _e395 = a_14[3u];
    let _e397 = b_9[3u];
    let _e399 = c_9[3u];
    let _e401 = d_4[3u];
    ends_1 = vec4<f32>(_e395, _e397, _e399, _e401);
    let _e403 = (*limit_8);
    let _e405 = ends_1[0u];
    let _e407 = ends_1[1u];
    let _e410 = ends_1[2u];
    let _e412 = ends_1[3u];
    near_4 = min(_e403, min(min(_e405, _e407), min(_e410, _e412)));
    let _e416 = (*limit_8);
    let _e418 = ends_1[0u];
    let _e420 = ends_1[1u];
    let _e423 = ends_1[2u];
    let _e425 = ends_1[3u];
    far_4 = max(_e416, max(max(_e418, _e420), max(_e423, _e425)));
    let _e429 = (*eye_12);
    param_285 = _e429;
    let _e430 = (*ray_19);
    param_286 = _e430;
    let _e431 = near_4;
    param_287 = _e431;
    let _e432 = far_4;
    param_288 = _e432;
    let _e433 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_285), (&param_286), (&param_287), (&param_288));
    density_6 = _e433;
    let _e434 = far_4;
    let _e435 = near_4;
    let _e437 = density_6;
    let _e439 = (((_e434 - _e435) * _e437) > 0.25f);
    phi_7007_ = _e439;
    if !(_e439) {
        let _e441 = weights;
        let _e442 = ends_1;
        let _e444 = (*limit_8);
        let _e447 = density_6;
        phi_7007_ = ((abs((dot(_e441, _e442) - _e444)) * _e447) > 0.02f);
    }
    let _e451 = phi_7007_;
    if _e451 {
        let _e452 = ends_1;
        let _e453 = (*limit_8);
        let _e457 = density_6;
        let _e461 = weights;
        weights = (_e461 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e452 - vec4(_e453))) * _e457) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e466 = unnamed_1.fogData[5i][3u];
    if (_e466 > 0f) {
        let _e468 = (*eye_12);
        param_289 = _e468;
        let _e469 = (*ray_19);
        param_290 = _e469;
        let _e470 = (*limit_8);
        param_291 = _e470;
        let _e471 = a_14;
        param_292 = _e471;
        let _e472 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_289), (&param_290), (&param_291), (&param_292));
        let _e474 = (*eye_12);
        param_293 = _e474;
        let _e475 = (*ray_19);
        param_294 = _e475;
        let _e476 = (*limit_8);
        param_295 = _e476;
        let _e477 = b_9;
        param_296 = _e477;
        let _e478 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_293), (&param_294), (&param_295), (&param_296));
        let _e480 = (*eye_12);
        param_297 = _e480;
        let _e481 = (*ray_19);
        param_298 = _e481;
        let _e482 = (*limit_8);
        param_299 = _e482;
        let _e483 = c_9;
        param_300 = _e483;
        let _e484 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_297), (&param_298), (&param_299), (&param_300));
        let _e486 = (*eye_12);
        param_301 = _e486;
        let _e487 = (*ray_19);
        param_302 = _e487;
        let _e488 = (*limit_8);
        param_303 = _e488;
        let _e489 = d_4;
        param_304 = _e489;
        let _e490 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_301), (&param_302), (&param_303), (&param_304));
        let _e493 = weights;
        weights = (_e493 * vec4<f32>(select(0f, 1f, _e472), select(0f, 1f, _e478), select(0f, 1f, _e484), select(0f, 1f, _e490)));
    }
    let _e495 = weights;
    sum_5 = dot(_e495, vec4<f32>(1f, 1f, 1f, 1f));
    let _e497 = sum_5;
    if (_e497 <= 0f) {
        return false;
    }
    let _e500 = weights[0u];
    let _e501 = first_7;
    let _e502 = textureLoad(marchedTexture, _e501, 0i);
    let _e505 = weights[1u];
    let _e506 = right;
    let _e507 = textureLoad(marchedTexture, _e506, 0i);
    let _e511 = weights[2u];
    let _e512 = below_2;
    let _e513 = textureLoad(marchedTexture, _e512, 0i);
    let _e517 = weights[3u];
    let _e518 = across_4;
    let _e519 = textureLoad(marchedTexture, _e518, 0i);
    let _e522 = sum_5;
    (*fog_3) = (((((_e502 * _e500) + (_e507 * _e505)) + (_e513 * _e511)) + (_e519 * _e517)) / vec4(_e522));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e252 = (*p_23);
    return fract((52.982918f * fract(dot(_e252, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_63: vec3<f32>;

    let _e255 = (*v_8);
    let _e256 = (*v_8);
    length2_ = dot(_e255, _e256);
    let _e258 = length2_;
    if (_e258 > 0.00000000000000000001f) {
        let _e260 = (*v_8);
        let _e261 = length2_;
        local_63 = (_e260 * inverseSqrt(_e261));
    } else {
        let _e264 = (*fallback);
        local_63 = _e264;
    }
    let _e265 = local_63;
    return _e265;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_64: vec2<i32>;
    var position_2: vec2<f32>;
    var local_65: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_305: vec2<f32>;
    var param_306: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var sunScale: f32;
    var local_66: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_20: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_67: i32;
    var offset_4: f32;
    var param_309: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_310: vec2<i32>;
    var param_311: vec2<i32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: f32;
    var param_315: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: f32;
    var param_320: i32;
    var param_321: f32;
    var param_322: vec2<i32>;
    var param_323: vec3<f32>;
    var param_324: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_1: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: f32;
    var param_329: i32;
    var param_330: f32;
    var param_331: vec2<i32>;
    var param_332: vec3<f32>;
    var param_333: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var cloud: vec4<f32>;
    var param_336: vec2<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec2<f32>;
    var param_340: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: f32;
    var param_344: f32;
    var param_345: vec3<f32>;
    var param_346: vec2<i32>;
    var param_347: bool;
    var param_348: f32;
    var param_349: f32;
    var param_350: f32;
    var param_351: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: vec3<f32>;
    var param_355: f32;
    var added: vec3<f32>;
    var param_356: vec3<f32>;
    var veil: f32;
    var phi_7396_: bool;
    var phi_7481_: bool;
    var phi_7502_: bool;
    var phi_7588_: bool;
    var phi_7704_: bool;
    var phi_7705_: bool;

    let _e350 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e350);
    let _e355 = unnamed_1.fogData[52i][3u];
    if (i32(_e355) == 1i) {
        let _e358 = gl_FragCoord_1;
        local_64 = (vec2(2i) * vec2<i32>(_e358.xy));
    } else {
        let _e363 = gl_FragCoord_1;
        local_64 = vec2<i32>(_e363.xy);
    }
    let _e366 = local_64;
    let _e367 = size_11;
    texel_8 = min(_e366, (_e367 - vec2(1i)));
    let _e374 = unnamed_1.fogData[52i][3u];
    if (i32(_e374) == 1i) {
        let _e377 = texel_8;
        local_65 = (vec2<f32>(_e377) + vec2(1f));
    } else {
        let _e381 = gl_FragCoord_1;
        local_65 = _e381.xy;
    }
    let _e383 = local_65;
    position_2 = _e383;
    let _e384 = position_2;
    param_305 = _e384;
    let _e385 = size_11;
    param_306 = _e385;
    let _e386 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_305), (&param_306));
    ndc_1 = _e386;
    let _e387 = texel_8;
    let _e388 = textureLoad(sceneDepthTexture, _e387, 0i);
    d_5 = _e388.x;
    let _e390 = d_5;
    sky_1 = (_e390 <= 0f);
    let _e394 = unnamed_1.fogMatrices[0i];
    let _e395 = ndc_1;
    let _e396 = d_5;
    hit_1 = (_e394 * vec4<f32>(_e395.x, _e395.y, _e396, 1f));
    let _e403 = unnamed_1.fogData[0i];
    eye_13 = _e403.xyz;
    let _e407 = unnamed_1.fogData[1i];
    param_307 = _e407.xyz;
    param_308 = vec3<f32>(0f, 0f, 0f);
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
    l_5 = _e409;
    let _e410 = l_5;
    let _e411 = l_5;
    if (dot(_e410, _e411) > 0f) {
        let _e417 = unnamed_1.fogData[4i][0u];
        local_66 = _e417;
    } else {
        local_66 = 0f;
    }
    let _e418 = local_66;
    sunScale = _e418;
    let _e419 = hit_1;
    let _e422 = hit_1[3u];
    let _e425 = eye_13;
    path_1 = ((_e419.xyz / vec3(_e422)) - _e425);
    let _e427 = path_1;
    dist_2 = length(_e427);
    let _e429 = dist_2;
    let _e431 = !((_e429 > 0.00001f));
    phi_7396_ = _e431;
    if !(_e431) {
        let _e433 = dist_2;
        phi_7396_ = !((_e433 < 1000000000000000000000000000000f));
    }
    let _e437 = phi_7396_;
    if _e437 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e438 = path_1;
    let _e439 = dist_2;
    ray_20 = (_e438 / vec3(_e439));
    let _e445 = unnamed_1.fogData[0i][3u];
    time_4 = _e445;
    let _e446 = dist_2;
    let _e450 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e446, _e450);
    let _e455 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e455), 1i);
    let _e458 = gl_FragCoord_1;
    rows_1 = _e458.xy;
    let _e463 = unnamed_1.fogData[52i][3u];
    if (i32(_e463) == 1i) {
        let _e467 = size_11[1u];
        local_67 = ((_e467 + 1i) / 2i);
    } else {
        let _e471 = size_11[1u];
        local_67 = _e471;
    }
    let _e472 = local_67;
    let _e475 = rows_1[1u];
    rows_1[1u] = (f32(_e472) - _e475);
    let _e478 = rows_1;
    param_309 = _e478;
    let _e479 = dither_u0028_vf2_u003b((&param_309));
    let _e483 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e479 + fract(_e483)));
    let _e489 = unnamed.localLights[1i];
    grid_2 = _e489;
    let _e490 = ndc_1;
    let _e494 = grid_2;
    let _e498 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e490 * 0.5f) + vec2(0.5f)) * _e494.xy)), vec2<f32>(0f, 0f), max((_e498.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e508 = unnamed_1.fogData[6i][1u];
    let _e509 = (_e508 > 0f);
    phi_7481_ = _e509;
    if _e509 {
        let _e513 = unnamed_1.fogData[7i][3u];
        phi_7481_ = (_e513 > 0f);
    }
    let _e516 = phi_7481_;
    clouds_3 = _e516;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e520 = unnamed_1.fogData[52i][3u];
    let _e522 = (i32(_e520) == 2i);
    phi_7502_ = _e522;
    if _e522 {
        let _e523 = texel_8;
        param_310 = _e523;
        let _e524 = size_11;
        param_311 = _e524;
        let _e525 = eye_13;
        param_312 = _e525;
        let _e526 = ray_20;
        param_313 = _e526;
        let _e527 = limit_9;
        param_314 = _e527;
        let _e528 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
        let _e529 = param_315;
        blended = _e529;
        phi_7502_ = _e528;
    }
    let _e531 = phi_7502_;
    if _e531 {
        let _e532 = blended;
        scattered_2 = _e532.xyz;
        let _e535 = blended[3u];
        transmittance_1 = _e535;
    } else {
        let _e536 = eye_13;
        param_316 = _e536;
        let _e537 = ray_20;
        param_317 = _e537;
        let _e538 = l_5;
        param_318 = _e538;
        let _e539 = limit_9;
        param_319 = _e539;
        let _e540 = steps_2;
        param_320 = _e540;
        let _e541 = offset_4;
        param_321 = _e541;
        let _e542 = tile_5;
        param_322 = _e542;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323), (&param_324));
        let _e543 = param_323;
        scattered_2 = _e543;
        let _e544 = param_324;
        transmittance_1 = _e544;
    }
    let _e548 = unnamed_1.fogData[52i][3u];
    if (i32(_e548) == 1i) {
        let _e551 = scattered_2;
        let _e554 = clamp(_e551, vec3(0f), vec3(65504f));
        let _e555 = transmittance_1;
        pixel = vec4<f32>(_e554.x, _e554.y, _e554.z, _e555);
        return;
    }
    let _e560 = transmittance_1;
    clearing_1 = _e560;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e561 = dist_2;
    smokeAt = _e561;
    let _e565 = unnamed_1.fogData[48i][3u];
    if (i32(_e565) > 0i) {
        let _e568 = texel_8;
        let _e569 = textureLoad(resolvedSmokeTexture, _e568, 0i);
        smoke_1 = _e569;
        let _e571 = smoke_1[3u];
        smoke_1[3u] = clamp(_e571, 0f, 1f);
        let _e574 = scattered_2;
        let _e575 = transmittance_1;
        air = vec4<f32>(_e574.x, _e574.y, _e574.z, _e575);
        let _e581 = smoke_1[3u];
        let _e582 = (_e581 > 0f);
        phi_7588_ = _e582;
        if !(_e582) {
            let _e584 = smoke_1;
            phi_7588_ = any((_e584.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e589 = phi_7588_;
        if _e589 {
            let _e590 = texel_8;
            let _e591 = textureLoad(accumulationLayerTexture, _e590, 0i);
            layered = _e591;
            let _e595 = unnamed_1.fogData[48i][3u];
            let _e600 = layered[((i32(_e595) - 1i) / 4i)];
            weight_1 = _e600;
            let _e601 = weight_1;
            if (_e601 > 0.0001f) {
                let _e606 = unnamed_1.fogData[48i][3u];
                let _e611 = layered[((i32(_e606) - 1i) & 3i)];
                let _e612 = weight_1;
                let _e614 = dist_2;
                smokeAt = clamp((_e611 / _e612), 0.001f, _e614);
            }
            let _e616 = smokeAt;
            let _e617 = limit_9;
            if (_e616 < _e617) {
                let _e619 = steps_2;
                let _e622 = eye_13;
                param_325 = _e622;
                let _e623 = ray_20;
                param_326 = _e623;
                let _e624 = l_5;
                param_327 = _e624;
                let _e625 = smokeAt;
                param_328 = _e625;
                param_329 = clamp((_e619 / 3i), 1i, 16i);
                let _e626 = offset_4;
                param_330 = _e626;
                let _e627 = tile_5;
                param_331 = _e627;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                let _e628 = param_332;
                air[0u] = _e628.x;
                air[1u] = _e628.y;
                air[2u] = _e628.z;
                let _e635 = param_333;
                air[3u] = _e635;
            }
        }
    }
    let _e640 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e640 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e642 = layer_5;
    if _e642 {
        let _e643 = eye_13;
        param_334 = _e643;
        let _e644 = ray_20;
        param_335 = _e644;
        let _e645 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_334), (&param_335));
        span_6 = _e645;
        let _e646 = sky_1;
        if !(_e646) {
            let _e649 = span_6[1u];
            let _e650 = dist_2;
            span_6[1u] = min(_e649, _e650);
        }
        let _e654 = span_6[1u];
        let _e656 = span_6[0u];
        if (_e654 > _e656) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e661 = unnamed_1.fogData[49i][3u];
            let _e662 = (_e661 > 0.5f);
            phi_7705_ = _e662;
            if _e662 {
                let _e663 = sky_1;
                phi_7704_ = _e663;
                if !(_e663) {
                    let _e665 = dist_2;
                    let _e667 = span_6[1u];
                    phi_7704_ = (_e665 > _e667);
                }
                let _e670 = phi_7704_;
                phi_7705_ = _e670;
            }
            let _e672 = phi_7705_;
            if _e672 {
                let _e673 = gl_FragCoord_1;
                let _e675 = size_11;
                param_336 = (_e673.xy / vec2<f32>(_e675));
                let _e678 = cloudPicture_u0028_vf2_u003b((&param_336));
                cloud = _e678;
            }
            let _e680 = cloud[3u];
            if (_e680 < 0f) {
                let _e682 = eye_13;
                param_337 = _e682;
                let _e683 = ray_20;
                param_338 = _e683;
                let _e684 = span_6;
                param_339 = _e684;
                let _e685 = offset_4;
                param_340 = _e685;
                let _e686 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_337), (&param_338), (&param_339), (&param_340));
                cloud = _e686;
            }
            let _e687 = transmittance_1;
            let _e688 = cloud;
            let _e691 = scattered_2;
            scattered_2 = (_e691 + (_e688.xyz * _e687));
            let _e694 = cloud[3u];
            let _e695 = transmittance_1;
            transmittance_1 = (_e695 * _e694);
            let _e697 = smokeAt;
            let _e699 = span_6[1u];
            if (_e697 > _e699) {
                let _e701 = air;
                let _e704 = air[3u];
                let _e705 = cloud;
                let _e708 = (_e701.xyz + (_e705.xyz * _e704));
                let _e710 = air[3u];
                let _e712 = cloud[3u];
                air = vec4<f32>(_e708.x, _e708.y, _e708.z, (_e710 * _e712));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e721 = unnamed.weatherData[21i][0u];
    let _e725 = unnamed.weatherData[21i][1u];
    if ((_e721 + _e725) > 0f) {
        let _e731 = unnamed_1.fogMatrices[0i][0];
        let _e736 = size_11[0u];
        let _e739 = hit_1[3u];
        let _e741 = dist_2;
        pixelAngle_1 = ((2f * length(_e731.xyz)) / (f32(_e736) * max((abs(_e739) * _e741), 0.00000000000000000001f)));
        let _e746 = eye_13;
        param_341 = _e746;
        let _e747 = ray_20;
        param_342 = _e747;
        let _e748 = dist_2;
        param_343 = _e748;
        let _e749 = time_4;
        param_344 = _e749;
        let _e750 = l_5;
        param_345 = _e750;
        let _e751 = tile_5;
        param_346 = _e751;
        let _e752 = clouds_3;
        param_347 = _e752;
        let _e753 = clearing_1;
        param_348 = _e753;
        let _e754 = limit_9;
        param_349 = _e754;
        let _e755 = pixelAngle_1;
        param_350 = _e755;
        let _e756 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351));
        let _e757 = param_351;
        glow_3 = _e757;
        flakes = _e756;
        let _e758 = scattered_2;
        let _e760 = flakes[3u];
        let _e763 = flakes;
        scattered_2 = ((_e758 * (1f - _e760)) + _e763.xyz);
        let _e767 = flakes[3u];
        let _e769 = transmittance_1;
        transmittance_1 = (_e769 * (1f - _e767));
        let _e771 = air;
        let _e774 = flakes[3u];
        let _e777 = flakes;
        let _e779 = ((_e771.xyz * (1f - _e774)) + _e777.xyz);
        let _e781 = air[3u];
        let _e783 = flakes[3u];
        air = vec4<f32>(_e779.x, _e779.y, _e779.z, (_e781 * (1f - _e783)));
        let _e793 = unnamed_1.fogData[1i][3u];
        let _e794 = glow_3;
        glow_3 = (_e794 * _e793);
    }
    let _e796 = scattered_2;
    let _e800 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e796 * _e800);
    let _e802 = air;
    let _e807 = unnamed_1.fogData[1i][3u];
    nearer = (_e802.xyz * _e807);
    let _e810 = smoke_1[3u];
    open_2 = (1f - _e810);
    let _e815 = unnamed_1.fogData[4i][3u];
    if (_e815 > 0.5f) {
        let _e817 = radiance_1;
        let _e818 = open_2;
        let _e820 = nearer;
        let _e822 = smoke_1[3u];
        let _e825 = smoke_1;
        let _e828 = air[3u];
        let _e831 = glow_3;
        let _e835 = clamp(((((_e817 * _e818) + (_e820 * _e822)) + (_e825.xyz * _e828)) + _e831), vec3(0f), vec3(65504f));
        let _e836 = transmittance_1;
        let _e837 = open_2;
        pixel = vec4<f32>(_e835.x, _e835.y, _e835.z, (_e836 * _e837));
        return;
    }
    let _e843 = transmittance_1;
    coverage_1 = (1f - _e843);
    let _e845 = radiance_1;
    param_352 = _e845;
    let _e846 = coverage_1;
    param_353 = _e846;
    let _e847 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_352), (&param_353));
    display = _e847;
    let _e848 = display;
    let _e849 = offset_4;
    let _e852 = coverage_1;
    display = max((_e848 + vec3((((_e849 - 0.5f) / 255f) * _e852))), vec3(0f));
    let _e861 = unnamed_1.fogData[48i][3u];
    if (i32(_e861) > 0i) {
        let _e864 = display;
        let _e865 = open_2;
        let _e868 = air[3u];
        let _e870 = nearer;
        param_354 = _e870;
        param_355 = (1f - _e868);
        let _e871 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_354), (&param_355));
        let _e873 = smoke_1[3u];
        let _e876 = smoke_1;
        let _e879 = air[3u];
        display = (((_e864 * _e865) + (_e871 * _e873)) + (_e876.xyz * _e879));
    }
    let _e882 = glow_3;
    param_356 = _e882;
    let _e883 = linearToSrgb_u0028_vf3_u003b((&param_356));
    added = (_e883 * 0.5f);
    let _e886 = added[0u];
    let _e888 = added[1u];
    let _e890 = added[2u];
    veil = min(_e886, min(_e888, _e890));
    let _e893 = display;
    let _e894 = veil;
    let _e897 = added;
    let _e898 = ((_e893 * (1f - _e894)) + _e897);
    let _e899 = transmittance_1;
    let _e900 = open_2;
    let _e902 = veil;
    pixel = vec4<f32>(_e898.x, _e898.y, _e898.z, ((_e899 * _e900) * (1f - _e902)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
