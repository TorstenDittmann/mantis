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
    let _e245 = (*c);
    (*c) = clamp(_e245, vec3(0f), vec3(1f));
    let _e249 = (*c);
    let _e254 = (*c);
    let _e256 = (*c);
    return select(((pow(_e249, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e254 * 12.92f), (_e256 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e248 = (*coverage);
    if (_e248 > 0.00001f) {
        let _e250 = (*radiance);
        let _e251 = (*coverage);
        param = (_e250 / vec3(_e251));
        let _e254 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e255 = (*coverage);
        local = (_e254 * _e255);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e257 = local;
    return _e257;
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

    let _e259 = (*layer)[1u];
    let _e260 = (_e259 <= 0f);
    phi_422_ = _e260;
    if !(_e260) {
        let _e263 = (*map)[3u];
        phi_422_ = (_e263 <= 0f);
    }
    let _e266 = phi_422_;
    phi_430_ = _e266;
    if !(_e266) {
        let _e269 = (*l)[1u];
        phi_430_ = (_e269 <= 0.01f);
    }
    let _e272 = phi_430_;
    if _e272 {
        return 1f;
    }
    let _e274 = (*p)[1u];
    let _e276 = (*layer)[0u];
    let _e279 = (*layer)[1u];
    h = max(((_e274 - _e276) / _e279), 0f);
    let _e282 = h;
    if (_e282 >= 1f) {
        return 1f;
    }
    let _e284 = (*p);
    let _e286 = (*l);
    let _e289 = (*layer)[0u];
    let _e291 = (*p)[1u];
    let _e294 = (*l)[1u];
    let _e298 = (*layer);
    let _e302 = (*map)[0u];
    at = ((((_e284.xz + (_e286.xz * ((_e289 - _e291) / _e294))) - _e298.zw) * _e302) - vec2(0.5f));
    let _e306 = at;
    side = abs(((_e306 / vec2(127.5f)) - vec2(1f)));
    let _e313 = side[0u];
    let _e315 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e313, _e315)));
    let _e320 = (*map)[2u];
    light = _e320;
    let _e321 = inside;
    if (_e321 > 0f) {
        let _e323 = at;
        let _e326 = (*map)[1u];
        texel = (vec2<i32>(_e323) + vec2<i32>(i32(_e326), 0i));
        let _e330 = at;
        f = fract(_e330);
        let _e332 = texel;
        let _e333 = textureLoad(localLightDataTexture, _e332, 0i);
        let _e334 = texel;
        let _e336 = textureLoad(localLightDataTexture, (_e334 + vec2<i32>(1i, 0i)), 0i);
        let _e338 = f[0u];
        let _e341 = texel;
        let _e343 = textureLoad(localLightDataTexture, (_e341 + vec2<i32>(0i, 1i)), 0i);
        let _e344 = texel;
        let _e346 = textureLoad(localLightDataTexture, (_e344 + vec2<i32>(1i, 1i)), 0i);
        let _e348 = f[0u];
        let _e352 = f[1u];
        depth = mix(mix(_e333, _e336, vec4(_e338)), mix(_e343, _e346, vec4(_e348)), vec4(_e352));
        let _e355 = h;
        part = i32((4f * _e355));
        let _e358 = light;
        let _e359 = part;
        let _e361 = depth[_e359];
        let _e362 = part;
        if (_e362 < 3i) {
            let _e364 = part;
            let _e367 = depth[(_e364 + 1i)];
            local_1 = _e367;
        } else {
            local_1 = 0f;
        }
        let _e368 = local_1;
        let _e369 = h;
        let _e375 = inside;
        light = mix(_e358, exp(-(mix(_e361, _e368, fract((4f * _e369))))), _e375);
    }
    let _e377 = light;
    let _e379 = (*map)[3u];
    return mix(1f, _e377, _e379);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e253 = (*at_1);
    (*at_1) = clamp(_e253, 0f, 8f);
    let _e255 = (*at_1);
    k = min(i32(_e255), 7i);
    let _e258 = k;
    if (_e258 == 0i) {
        local_2 = 0f;
    } else {
        let _e260 = k;
        if (_e260 <= 4i) {
            let _e262 = k;
            let _e265 = (*smokeNear)[(_e262 - 1i)];
            local_3 = _e265;
        } else {
            let _e266 = k;
            let _e269 = (*smokeFar)[(_e266 - 5i)];
            local_3 = _e269;
        }
        let _e270 = local_3;
        local_2 = _e270;
    }
    let _e271 = local_2;
    before = _e271;
    let _e272 = k;
    if (_e272 < 4i) {
        let _e274 = k;
        let _e276 = (*smokeNear)[_e274];
        local_4 = _e276;
    } else {
        let _e277 = k;
        let _e280 = (*smokeFar)[(_e277 - 4i)];
        local_4 = _e280;
    }
    let _e281 = local_4;
    smokeAfter = _e281;
    let _e282 = before;
    let _e283 = smokeAfter;
    let _e284 = (*at_1);
    let _e285 = k;
    return exp(-(mix(_e282, _e283, (_e284 - f32(_e285)))));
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
        let _e266 = unnamed.smokeMap[3i][2u];
        phi_1495_ = (_e266 < 0.5f);
    }
    let _e269 = phi_1495_;
    if _e269 {
        return 1f;
    }
    let _e272 = unnamed.smokeMap[2i];
    let _e273 = (*p_1);
    at_2 = dot(_e272, vec4<f32>(_e273.x, _e273.y, _e273.z, 1f));
    let _e281 = unnamed.smokeMap[0i];
    let _e282 = (*p_1);
    let _e290 = unnamed.smokeMap[1i];
    let _e291 = (*p_1);
    uv = vec2<f32>(dot(_e281, vec4<f32>(_e282.x, _e282.y, _e282.z, 1f)), dot(_e290, vec4<f32>(_e291.x, _e291.y, _e291.z, 1f)));
    let _e298 = at_2;
    let _e299 = (_e298 <= 0f);
    phi_1534_ = _e299;
    if !(_e299) {
        let _e301 = uv;
        phi_1534_ = any((_e301 < vec2<f32>(0f, 0f)));
    }
    let _e305 = phi_1534_;
    phi_1545_ = _e305;
    if !(_e305) {
        let _e307 = uv;
        let _e311 = unnamed.smokeMap[3i][1u];
        phi_1545_ = any((_e307 >= vec2((_e311 - 1f))));
    }
    let _e317 = phi_1545_;
    if _e317 {
        return 1f;
    }
    let _e318 = uv;
    a = vec2<i32>(_e318);
    side_1 = vec2<i32>(2i, 1i);
    let _e323 = unnamed.smokeMap[3i][0u];
    let _e326 = a;
    let _e327 = side_1;
    corner = (vec2<i32>(i32(_e323), 0i) + (_e326 * _e327));
    let _e330 = uv;
    let _e331 = a;
    f_1 = (_e330 - vec2<f32>(_e331));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e334 = n;
        if (_e334 < 4i) {
            let _e336 = n;
            let _e338 = n;
            smokeStep = vec2<i32>((_e336 & 1i), (_e338 >> u32(1i)));
            let _e342 = corner;
            let _e343 = smokeStep;
            let _e344 = side_1;
            texel_1 = (_e342 + (_e343 * _e344));
            let _e348 = smokeStep[0u];
            if (_e348 == 1i) {
                let _e351 = f_1[0u];
                local_5 = _e351;
            } else {
                let _e353 = f_1[0u];
                local_5 = (1f - _e353);
            }
            let _e355 = local_5;
            let _e357 = smokeStep[1u];
            if (_e357 == 1i) {
                let _e360 = f_1[1u];
                local_6 = _e360;
            } else {
                let _e362 = f_1[1u];
                local_6 = (1f - _e362);
            }
            let _e364 = local_6;
            share = (_e355 * _e364);
            let _e366 = share;
            let _e367 = texel_1;
            let _e368 = textureLoad(localLightDataTexture, _e367, 0i);
            let _e370 = smokeNear_1;
            smokeNear_1 = (_e370 + (_e368 * _e366));
            let _e372 = share;
            let _e373 = texel_1;
            let _e375 = textureLoad(localLightDataTexture, (_e373 + vec2<i32>(1i, 0i)), 0i);
            let _e377 = smokeFar_1;
            smokeFar_1 = (_e377 + (_e375 * _e372));
            continue;
        } else {
            break;
        }
        continuing {
            let _e379 = n;
            n = (_e379 + 1i);
        }
    }
    let _e381 = smokeNear_1;
    param_1 = _e381;
    let _e382 = smokeFar_1;
    param_2 = _e382;
    let _e383 = at_2;
    param_3 = _e383;
    let _e384 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e384;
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

    let _e256 = unnamed.cascadeView[3u];
    count = i32(_e256);
    let _e258 = count;
    if (_e258 == 0i) {
        let _e262 = unnamed_1.fogMatrices[1i];
        let _e263 = (*p_2);
        c_1 = (_e262 * vec4<f32>(_e263.x, _e263.y, _e263.z, 1f));
        let _e269 = c_1;
        let _e272 = c_1[3u];
        q = (_e269.xyz / vec3(_e272));
        let _e275 = q;
        uv_1 = ((_e275.xy * 0.5f) + vec2(0.5f));
        let _e281 = uv_1[1u];
        uv_1[1u] = (1f - _e281);
        let _e284 = uv_1;
        let _e286 = any((_e284 < vec2<f32>(0f, 0f)));
        phi_1249_ = _e286;
        if !(_e286) {
            let _e288 = uv_1;
            phi_1249_ = any((_e288 > vec2<f32>(1f, 1f)));
        }
        let _e292 = phi_1249_;
        phi_1256_ = _e292;
        if !(_e292) {
            let _e295 = q[2u];
            phi_1256_ = (_e295 > 1f);
        }
        let _e298 = phi_1256_;
        if _e298 {
            return 1f;
        }
        let _e300 = q[2u];
        let _e302 = uv_1;
        let _e303 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e302, 0f);
        return step((_e300 - 0.0015f), _e303.x);
    }
    let _e306 = (*p_2);
    let _e309 = unnamed_1.fogData[0i];
    let _e313 = unnamed.cascadeView;
    depth_1 = dot((_e306 - _e309.xyz), _e313.xyz);
    i = 0i;
    loop {
        let _e316 = i;
        if (_e316 < 4i) {
            let _e318 = i;
            let _e319 = count;
            if (_e318 >= _e319) {
                break;
            }
            let _e321 = depth_1;
            let _e322 = i;
            let _e325 = unnamed.cascadeSplits[_e322];
            if (_e321 > _e325) {
                continue;
            }
            let _e327 = i;
            let _e330 = unnamed.cascadeMatrices[_e327];
            let _e331 = (*p_2);
            c_2 = (_e330 * vec4<f32>(_e331.x, _e331.y, _e331.z, 1f));
            let _e337 = c_2;
            uv_2 = ((_e337.xy * 0.5f) + vec2(0.5f));
            let _e343 = uv_2[1u];
            uv_2[1u] = (1f - _e343);
            let _e346 = uv_2;
            let _e348 = any((_e346 < vec2<f32>(0f, 0f)));
            phi_1335_ = _e348;
            if !(_e348) {
                let _e350 = uv_2;
                phi_1335_ = any((_e350 > vec2<f32>(1f, 1f)));
            }
            let _e354 = phi_1335_;
            phi_1342_ = _e354;
            if !(_e354) {
                let _e357 = c_2[2u];
                phi_1342_ = (_e357 > 1f);
            }
            let _e360 = phi_1342_;
            if _e360 {
                return 1f;
            }
            let _e362 = c_2[2u];
            let _e363 = i;
            let _e366 = unnamed.cascadeTexels[_e363];
            let _e368 = i;
            let _e371 = unnamed.cascadeDepths[_e368];
            z = (_e362 - ((1.5f * _e366) / _e371));
            let _e374 = z;
            let _e375 = i;
            let _e378 = uv_2[0u];
            let _e380 = count;
            let _e384 = uv_2[1u];
            let _e386 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e375) + _e378) / f32(_e380)), _e384), 0f);
            return step(_e374, _e386.x);
        } else {
            break;
        }
        continuing {
            let _e389 = i;
            i = (_e389 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1901_: bool;

    let _e246 = (*ray);
    a_1 = abs(_e246);
    let _e249 = a_1[0u];
    let _e251 = a_1[1u];
    let _e252 = (_e249 >= _e251);
    phi_1901_ = _e252;
    if _e252 {
        let _e254 = a_1[0u];
        let _e256 = a_1[2u];
        phi_1901_ = (_e254 >= _e256);
    }
    let _e259 = phi_1901_;
    if _e259 {
        let _e261 = (*ray)[0u];
        return select(1i, 0i, (_e261 >= 0f));
    }
    let _e265 = a_1[1u];
    let _e267 = a_1[2u];
    if (_e265 >= _e267) {
        let _e270 = (*ray)[1u];
        return select(3i, 2i, (_e270 >= 0f));
    }
    let _e274 = (*ray)[2u];
    return select(5i, 4i, (_e274 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e245 = (*index);
    let _e247 = (*index);
    let _e251 = textureLoad(localLightDataTexture, vec2<i32>((_e245 & 255i), (_e247 >> u32(8i))), 0i);
    return _e251;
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

    let _e272 = unnamed.localLights[1i][3u];
    let _e274 = (*i_1);
    let _e278 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e272) + (3i * (_e274 - i32(_e278))));
    let _e283 = (*ray_1);
    let _e285 = smokeMore;
    param_4 = (_e285 + 1i);
    let _e287 = lightTexel_u0028_i1_u003b((&param_4));
    let _e290 = smokeMore;
    param_5 = (_e290 + 2i);
    let _e292 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e283) - _e287.w) * _e292.w);
    let _e295 = at_3;
    if (_e295 <= 0f) {
        return 1f;
    }
    let _e297 = (*ray_1);
    let _e299 = (*ray_1)[0u];
    let _e302 = (*ray_1)[1u];
    let _e306 = (*ray_1)[2u];
    o = (_e297 / vec3(max(((abs(_e299) + abs(_e302)) + abs(_e306)), 0.000000001f)));
    let _e313 = o[2u];
    if (_e313 >= 0f) {
        let _e315 = o;
        local_7 = _e315.xy;
    } else {
        let _e317 = o;
        let _e323 = o[0u];
        let _e327 = o[1u];
        local_7 = ((vec2(1f) - abs(_e317.yx)) * vec2<f32>(select(-1f, 1f, (_e323 >= 0f)), select(-1f, 1f, (_e327 >= 0f))));
    }
    let _e332 = local_7;
    q_1 = _e332;
    let _e333 = q_1;
    uv_3 = ((((_e333 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e340 = uv_3;
    first = floor(_e340);
    let _e342 = uv_3;
    let _e343 = first;
    f_2 = (_e342 - _e343);
    let _e348 = unnamed.smokeMap[3i][0u];
    let _e350 = (*smokeSlot);
    let _e363 = unnamed.smokeMap[3i][1u];
    let _e365 = (*smokeSlot);
    origin = vec2<i32>((i32(_e348) + (128i * (_e350 - (i32(floor((f32(_e350) / f32(2i)))) * 2i)))), (i32(_e363) + (64i * (_e365 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e370 = n_1;
        if (_e370 < 4i) {
            let _e372 = n_1;
            let _e374 = n_1;
            smokeStep_1 = vec2<i32>((_e372 & 1i), (_e374 >> u32(1i)));
            let _e378 = first;
            let _e380 = smokeStep_1;
            texel_2 = (vec2<i32>(_e378) + _e380);
            let _e383 = smokeStep_1[0u];
            if (_e383 == 1i) {
                let _e386 = f_2[0u];
                local_8 = _e386;
            } else {
                let _e388 = f_2[0u];
                local_8 = (1f - _e388);
            }
            let _e390 = local_8;
            let _e392 = smokeStep_1[1u];
            if (_e392 == 1i) {
                let _e395 = f_2[1u];
                local_9 = _e395;
            } else {
                let _e397 = f_2[1u];
                local_9 = (1f - _e397);
            }
            let _e399 = local_9;
            share_1 = (_e390 * _e399);
            let _e402 = texel_2[0u];
            let _e403 = (_e402 < 0i);
            phi_1818_ = _e403;
            if !(_e403) {
                let _e406 = texel_2[0u];
                phi_1818_ = (_e406 > 63i);
            }
            let _e409 = phi_1818_;
            if _e409 {
                let _e411 = texel_2[0u];
                let _e414 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e411, 0i, 63i), (63i - _e414));
            }
            let _e418 = texel_2[1u];
            let _e419 = (_e418 < 0i);
            phi_1837_ = _e419;
            if !(_e419) {
                let _e422 = texel_2[1u];
                phi_1837_ = (_e422 > 63i);
            }
            let _e425 = phi_1837_;
            if _e425 {
                let _e427 = texel_2[0u];
                let _e430 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e427), clamp(_e430, 0i, 63i));
            }
            let _e433 = origin;
            let _e434 = texel_2;
            texel_2 = (_e433 + (clamp(_e434, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e438 = share_1;
            let _e439 = texel_2;
            let _e440 = textureLoad(localLightDataTexture, _e439, 0i);
            let _e442 = smokeNear_2;
            smokeNear_2 = (_e442 + (_e440 * _e438));
            let _e444 = share_1;
            let _e445 = texel_2;
            let _e447 = textureLoad(localLightDataTexture, (_e445 + vec2<i32>(1i, 0i)), 0i);
            let _e449 = smokeFar_2;
            smokeFar_2 = (_e449 + (_e447 * _e444));
            continue;
        } else {
            break;
        }
        continuing {
            let _e451 = n_1;
            n_1 = (_e451 + 1i);
        }
    }
    let _e453 = smokeNear_2;
    param_6 = _e453;
    let _e454 = smokeFar_2;
    param_7 = _e454;
    let _e455 = at_3;
    param_8 = _e455;
    let _e456 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e456;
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

    let _e275 = (*kind);
    if (abs((_e275 - 0.5f)) > 1f) {
        let _e282 = unnamed.localLights[1i][3u];
        let _e284 = (*i_2);
        let _e288 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e282) + (3i * (_e284 - i32(_e288))));
        let _e293 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e293;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e294 = local_10;
    more = _e294;
    phi_1956_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e297 = more[3u];
        phi_1956_ = (_e297 <= 0.5f);
    }
    let _e300 = phi_1956_;
    if _e300 {
        local_11 = 1f;
    } else {
        let _e302 = more[3u];
        let _e305 = (*p_3);
        let _e306 = (*position);
        let _e308 = (*i_2);
        param_10 = _e308;
        param_11 = (i32(_e302) - 1i);
        param_12 = (_e305 - _e306);
        let _e309 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e309;
    }
    let _e310 = local_11;
    seen = _e310;
    let _e311 = (*setting);
    if (_e311 <= 0.5f) {
        let _e313 = seen;
        return _e313;
    }
    let _e314 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e314);
    let _e317 = size[0u];
    edge = (_e317 / 6i);
    let _e319 = (*setting);
    slot = (i32(_e319) - 1i);
    let _e323 = size[1u];
    let _e324 = edge;
    rows = (_e323 / _e324);
    let _e326 = (*kind);
    let _e327 = (_e326 > 0.5f);
    phi_2009_ = _e327;
    if _e327 {
        let _e329 = more[2u];
        phi_2009_ = (_e329 <= 0f);
    }
    let _e332 = phi_2009_;
    if _e332 {
        local_12 = 0i;
    } else {
        let _e333 = (*p_3);
        let _e334 = (*position);
        param_13 = (_e333 - _e334);
        let _e336 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e336;
    }
    let _e337 = local_12;
    face = _e337;
    let _e338 = slot;
    let _e339 = rows;
    let _e341 = face;
    let _e343 = slot;
    let _e344 = rows;
    cell = vec2<i32>(((_e338 / _e339) + _e341), (_e343 - (i32(floor((f32(_e343) / f32(_e344)))) * _e344)));
    let _e356 = unnamed.localLights[0i][0u];
    let _e360 = cell[1u];
    let _e363 = cell[0u];
    at_4 = ((4i * i32(_e356)) + (4i * ((6i * _e360) + _e363)));
    let _e367 = at_4;
    param_14 = _e367;
    let _e368 = lightTexel_u0028_i1_u003b((&param_14));
    let _e369 = at_4;
    param_15 = (_e369 + 1i);
    let _e371 = lightTexel_u0028_i1_u003b((&param_15));
    let _e372 = at_4;
    param_16 = (_e372 + 2i);
    let _e374 = lightTexel_u0028_i1_u003b((&param_16));
    let _e375 = at_4;
    param_17 = (_e375 + 3i);
    let _e377 = lightTexel_u0028_i1_u003b((&param_17));
    let _e399 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e368.x, _e368.y, _e368.z, _e368.w), vec4<f32>(_e371.x, _e371.y, _e371.z, _e371.w), vec4<f32>(_e374.x, _e374.y, _e374.z, _e374.w), vec4<f32>(_e377.x, _e377.y, _e377.z, _e377.w)) * vec4<f32>(_e399.x, _e399.y, _e399.z, 1f));
    let _e406 = clip[3u];
    if (_e406 <= 0f) {
        let _e408 = seen;
        return _e408;
    }
    let _e409 = clip;
    let _e412 = clip[3u];
    q_2 = (_e409.xyz / vec3(_e412));
    let _e416 = q_2[2u];
    let _e417 = (_e416 < 0f);
    phi_2109_ = _e417;
    if !(_e417) {
        let _e420 = q_2[2u];
        phi_2109_ = (_e420 > 1f);
    }
    let _e423 = phi_2109_;
    phi_2120_ = _e423;
    if !(_e423) {
        let _e425 = q_2;
        phi_2120_ = any((abs(_e425.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e431 = phi_2120_;
    if _e431 {
        let _e432 = seen;
        return _e432;
    }
    let _e433 = q_2;
    uv_4 = ((_e433.xy * 0.5f) + vec2(0.5f));
    let _e439 = uv_4[1u];
    uv_4[1u] = (1f - _e439);
    let _e442 = uv_4;
    let _e443 = edge;
    let _e447 = edge;
    texel_3 = clamp(vec2<i32>((_e442 * f32(_e443))), vec2<i32>(0i, 0i), vec2((_e447 - 1i)));
    let _e452 = q_2[2u];
    let _e453 = edge;
    let _e454 = cell;
    let _e457 = texel_3;
    let _e459 = textureLoad(localShadowMapTexture, ((vec2(_e453) * _e454) + _e457), 0i);
    lit = step(_e452, _e459.x);
    let _e462 = seen;
    let _e463 = lit;
    let _e464 = (*setting);
    return (_e462 * mix(_e463, 1f, fract(_e464)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e247 = (*g);
    let _e248 = (*g);
    let _e251 = (*g);
    let _e253 = (*c_3);
    d = ((1f + (_e247 * _e248)) - ((2f * _e251) * _e253));
    let _e256 = (*g);
    let _e257 = (*g);
    let _e260 = d;
    let _e262 = d;
    return ((1f - (_e256 * _e257)) / ((12.566371f * _e260) * sqrt(_e262)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e250 = (*mean);
    even = length(_e250);
    let _e252 = (*g_1);
    let _e253 = even;
    let _e255 = (*ray_2);
    let _e256 = (*mean);
    let _e259 = even;
    param_18 = (_e252 * _e253);
    param_19 = (-(dot(_e255, _e256)) / max(_e259, 0.000001f));
    let _e262 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e262;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e249 = (*a_2);
    let _e250 = (*b);
    across = cross(_e249, _e250);
    let _e252 = across;
    sine = length(_e252);
    let _e254 = sine;
    if (_e254 > 0.0000001f) {
        let _e256 = across;
        let _e257 = sine;
        let _e258 = (*a_2);
        let _e259 = (*b);
        let _e263 = sine;
        local_13 = (_e256 * ((0.5f * atan2(_e257, dot(_e258, _e259))) / _e263));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e266 = local_13;
    return _e266;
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

    let _e274 = (*axis);
    let _e275 = (*offset);
    ahead = dot(_e274, _e275);
    let _e277 = (*offset);
    let _e278 = (*offset);
    d2_ = dot(_e277, _e278);
    let _e280 = ahead;
    if (_e280 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e282 = (*side_2);
    wide = length(_e282);
    let _e284 = (*rise);
    tall = length(_e284);
    let _e286 = d2_;
    let _e287 = wide;
    let _e288 = wide;
    let _e290 = tall;
    let _e291 = tall;
    if (_e286 > (400f * max((_e287 * _e288), (_e290 * _e291)))) {
        let _e296 = (*offset);
        let _e297 = ahead;
        let _e298 = d2_;
        let _e304 = d2_;
        return (vec4<f32>(_e296.x, _e296.y, _e296.z, (_e297 / _e298)) * inverseSqrt(_e304));
    }
    let _e307 = (*offset);
    let _e308 = (*side_2);
    let _e310 = wide;
    x = (dot(_e307, _e308) / _e310);
    let _e312 = (*offset);
    let _e313 = (*rise);
    let _e315 = tall;
    y = (dot(_e312, _e313) / _e315);
    let _e317 = x;
    let _e318 = wide;
    let _e320 = x;
    let _e321 = wide;
    u = vec2<f32>((_e317 - _e318), (_e320 + _e321));
    let _e324 = y;
    let _e325 = tall;
    let _e327 = y;
    let _e328 = tall;
    v = vec2<f32>((_e324 - _e325), (_e327 + _e328));
    let _e331 = u;
    across_1 = _e331.xyxy;
    let _e333 = v;
    up = _e333.xxyy;
    let _e335 = across_1;
    let _e336 = up;
    let _e338 = ahead;
    let _e339 = across_1;
    let _e340 = across_1;
    let _e342 = up;
    let _e343 = up;
    let _e346 = ahead;
    let _e347 = ahead;
    corner_1 = atan(((_e335 * _e336) / (sqrt((((_e339 * _e340) + (_e342 * _e343)) + vec4((_e346 * _e347)))) * _e338)));
    let _e356 = corner_1[0u];
    let _e358 = corner_1[1u];
    let _e361 = corner_1[2u];
    let _e364 = corner_1[3u];
    angle = max((((_e356 - _e358) - _e361) + _e364), 0.000000001f);
    let _e367 = (*offset);
    let _e368 = (*side_2);
    let _e370 = (*rise);
    a_3 = normalize(((_e367 - _e368) - _e370));
    let _e373 = (*offset);
    let _e374 = (*side_2);
    let _e376 = (*rise);
    b_1 = normalize(((_e373 + _e374) - _e376));
    let _e379 = (*offset);
    let _e380 = (*side_2);
    let _e382 = (*rise);
    c_4 = normalize(((_e379 + _e380) + _e382));
    let _e385 = (*offset);
    let _e386 = (*side_2);
    let _e388 = (*rise);
    d_1 = normalize(((_e385 - _e386) + _e388));
    let _e391 = a_3;
    param_20 = _e391;
    let _e392 = b_1;
    param_21 = _e392;
    let _e393 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e394 = b_1;
    param_22 = _e394;
    let _e395 = c_4;
    param_23 = _e395;
    let _e396 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e398 = c_4;
    param_24 = _e398;
    let _e399 = d_1;
    param_25 = _e399;
    let _e400 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e402 = d_1;
    param_26 = _e402;
    let _e403 = a_3;
    param_27 = _e403;
    let _e404 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e393 + _e396) + _e400) + _e404);
    let _e406 = flow;
    let _e407 = (*axis);
    let _e411 = flow;
    flow = (_e411 * select(1f, -1f, (dot(_e406, _e407) < 0f)));
    let _e413 = flow;
    let _e414 = angle;
    let _e415 = flow;
    let _e419 = (_e413 / vec3(max(_e414, length(_e415))));
    let _e420 = angle;
    let _e421 = (*size_1);
    return vec4<f32>(_e419.x, _e419.y, _e419.z, min((_e420 / _e421), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e250 = (*kind_1);
    if (abs((_e250 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e257 = unnamed.localLights[1i][3u];
    let _e259 = (*i_3);
    let _e263 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e257) + (3i * (_e259 - i32(_e263))));
    let _e268 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e268.y;
    let _e270 = power;
    if (_e270 == 0f) {
        local_14 = 1f;
    } else {
        let _e272 = (*d2_1);
        let _e274 = power;
        local_14 = pow(max(_e272, 0.0001f), _e274);
    }
    let _e276 = local_14;
    return _e276;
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

    let _e313 = unnamed.localLights[0i][0u];
    if (_e313 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e317 = unnamed.localLights[1i];
    grid = _e317;
    let _e320 = unnamed.localLights[2i];
    slices = _e320;
    let _e321 = (*range);
    let _e323 = slices[0u];
    if (_e321 <= _e323) {
        local_15 = 0i;
    } else {
        let _e325 = (*range);
        let _e327 = slices[0u];
        let _e331 = slices[1u];
        local_15 = i32(floor((log((_e325 / _e327)) * _e331)));
    }
    let _e335 = local_15;
    slice = _e335;
    let _e336 = slice;
    let _e338 = grid[2u];
    if (_e336 >= i32(_e338)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e341 = slice;
    let _e343 = grid[1u];
    let _e347 = (*tile)[1u];
    let _e350 = grid[0u];
    let _e354 = (*tile)[0u];
    cluster = ((((_e341 * i32(_e343)) + _e347) * i32(_e350)) + _e354);
    let _e357 = grid[3u];
    let _e359 = cluster;
    param_29 = (i32(_e357) + (_e359 / 2i));
    let _e362 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e362;
    let _e363 = cluster;
    if ((_e363 & 1i) == 0i) {
        let _e366 = ranges;
        local_16 = _e366.xy;
    } else {
        let _e368 = ranges;
        local_16 = _e368.zw;
    }
    let _e370 = local_16;
    entry = _e370;
    let _e372 = entry[0u];
    first_1 = i32(_e372);
    let _e375 = entry[1u];
    count_1 = i32(_e375);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e377 = k_1;
        let _e378 = count_1;
        if (_e377 < _e378) {
            let _e380 = first_1;
            let _e381 = k_1;
            item = (_e380 + _e381);
            let _e384 = slices[2u];
            let _e386 = item;
            param_30 = (i32(_e384) + (_e386 / 4i));
            let _e389 = lightTexel_u0028_i1_u003b((&param_30));
            let _e390 = item;
            let _e391 = (_e390 & 3i);
            i_4 = i32(select(select(select(_e389[0i], _e389[1i], (1i == _e391)), _e389[2i], (2i == _e391)), _e389[3i], (3i == _e391)));
            let _e407 = i_4;
            param_31 = (4i * _e407);
            let _e409 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e409;
            let _e410 = i_4;
            param_32 = ((4i * _e410) + 1i);
            let _e413 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e413;
            let _e414 = source;
            let _e416 = (*p_4);
            delta = (_e414.xyz - _e416);
            let _e418 = delta;
            let _e419 = delta;
            d2_2 = dot(_e418, _e419);
            let _e422 = source[3u];
            let _e424 = source[3u];
            r2_ = (_e422 * _e424);
            let _e426 = d2_2;
            let _e428 = d2_2;
            let _e429 = r2_;
            if ((_e426 <= 0.00000000000000000001f) || (_e428 >= _e429)) {
                continue;
            }
            let _e432 = delta;
            let _e433 = d2_2;
            toward = (_e432 * inverseSqrt(_e433));
            scattered = 0f;
            let _e436 = d2_2;
            let _e437 = r2_;
            ratio = (_e436 / _e437);
            let _e439 = ratio;
            let _e440 = ratio;
            cutoff = max(0f, (1f - (_e439 * _e440)));
            let _e444 = cutoff;
            let _e445 = cutoff;
            let _e447 = d2_2;
            let _e450 = i_4;
            param_33 = _e450;
            let _e452 = intensity[3u];
            param_34 = _e452;
            let _e453 = d2_2;
            param_35 = _e453;
            let _e454 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e444 * _e445) / max(_e447, 0.01f)) * _e454);
            let _e456 = i_4;
            param_36 = ((4i * _e456) + 3i);
            let _e459 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e459;
            let _e461 = grid[3u];
            let _e463 = i_4;
            let _e467 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e461) + (3i * (_e463 - i32(_e467))));
            let _e473 = intensity[3u];
            if (_e473 > 1.5f) {
                let _e475 = more_1;
                param_37 = _e475;
                let _e476 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e476.z;
            } else {
                local_17 = 0f;
            }
            let _e478 = local_17;
            size_2 = _e478;
            let _e479 = size_2;
            if (_e479 > 0f) {
                let _e481 = i_4;
                param_38 = ((4i * _e481) + 2i);
                let _e484 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e484.xyz;
                let _e486 = delta;
                let _e488 = more_1;
                param_39 = (_e488 + 1i);
                let _e490 = lightTexel_u0028_i1_u003b((&param_39));
                let _e491 = more_1;
                param_40 = (_e491 + 2i);
                let _e493 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e486);
                let _e494 = axis_1;
                param_42 = _e494;
                param_43 = _e490.xyz;
                param_44 = _e493.xyz;
                let _e497 = size_2;
                param_45 = _e497;
                let _e498 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e498;
                let _e500 = glow[3u];
                if (_e500 <= 0f) {
                    continue;
                }
                let _e502 = d2_2;
                let _e505 = glow[3u];
                let _e507 = attenuation;
                attenuation = (_e507 * (max(_e502, 0.01f) * _e505));
                let _e509 = (*g_2);
                param_46 = _e509;
                let _e510 = (*ray_3);
                param_47 = _e510;
                let _e511 = glow;
                param_48 = _e511.xyz;
                let _e513 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e513;
            } else {
                let _e515 = intensity[3u];
                if (_e515 > 0.5f) {
                    let _e517 = i_4;
                    param_49 = ((4i * _e517) + 2i);
                    let _e520 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e520;
                    let _e521 = cone;
                    let _e523 = toward;
                    angle_1 = dot(_e521.xyz, -(_e523));
                    let _e526 = angle_1;
                    let _e528 = cone[3u];
                    if (_e526 <= _e528) {
                        continue;
                    }
                    let _e531 = settings[0u];
                    let _e533 = cone[3u];
                    if (_e531 > _e533) {
                        let _e536 = cone[3u];
                        let _e538 = settings[0u];
                        let _e539 = angle_1;
                        let _e541 = attenuation;
                        attenuation = (_e541 * smoothstep(_e536, _e538, _e539));
                    }
                }
            }
            let _e544 = settings[2u];
            let _e545 = size_2;
            if (_e545 > 0f) {
                let _e547 = scattered;
                local_18 = _e547;
            } else {
                let _e548 = (*ray_3);
                let _e549 = toward;
                let _e551 = (*g_2);
                param_50 = _e551;
                param_51 = dot(_e548, _e549);
                let _e552 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e552;
            }
            let _e553 = local_18;
            let _e555 = attenuation;
            attenuation = (_e555 * (_e544 * _e553));
            let _e557 = attenuation;
            let _e558 = (_e557 > 0f);
            phi_2797_ = _e558;
            if _e558 {
                let _e560 = settings[1u];
                phi_2797_ = (_e560 > 0.5f);
            }
            let _e563 = phi_2797_;
            if _e563 {
                let _e564 = i_4;
                param_52 = _e564;
                let _e566 = settings[1u];
                param_53 = _e566;
                let _e568 = intensity[3u];
                param_54 = _e568;
                let _e569 = source;
                param_55 = _e569.xyz;
                let _e571 = (*p_4);
                param_56 = _e571;
                let _e572 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e573 = attenuation;
                attenuation = (_e573 * _e572);
            }
            let _e575 = intensity;
            let _e577 = attenuation;
            let _e579 = sum;
            sum = (_e579 + (_e575.xyz * _e577));
            continue;
        } else {
            break;
        }
        continuing {
            let _e581 = k_1;
            k_1 = (_e581 + 1i);
        }
    }
    let _e583 = sum;
    return _e583;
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

    let _e267 = unnamed_1.fogData[5i];
    let _e273 = unnamed.weatherData[1i][2u];
    let _e276 = unnamed.weatherData[3i];
    sky = ((_e267.xyz * 3.1415927f) + (_e276.xyz * _e273));
    let _e283 = unnamed_1.fogData[4i][1u];
    if (_e283 > 0f) {
        let _e288 = unnamed_1.fogData[4i][1u];
        let _e290 = (*p_5);
        param_57 = _e290;
        let _e291 = (*t);
        param_58 = _e291;
        let _e292 = (*tile_1);
        param_59 = _e292;
        let _e293 = (*ray_4);
        param_60 = _e293;
        param_61 = 0f;
        let _e294 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e296 = sky;
        sky = (_e296 + (_e294 * (_e288 * 4f)));
    }
    let _e299 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e299, 0f));
    let _e302 = lit_1;
    if (_e302 > 0f) {
        let _e304 = (*p_5);
        param_62 = _e304;
        let _e305 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e306 = (*p_5);
        param_63 = _e306;
        let _e307 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e309 = lit_1;
        lit_1 = (_e309 * (_e305 * _e307));
    }
    let _e311 = (*clouds);
    let _e312 = lit_1;
    if (_e311 && (_e312 > 0f)) {
        let _e315 = (*p_5);
        param_64 = _e315;
        let _e316 = (*l_1);
        param_65 = _e316;
        let _e318 = unnamed.cloudLayer;
        param_66 = _e318;
        let _e320 = unnamed.cloudMap;
        param_67 = _e320;
        let _e321 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e322 = lit_1;
        lit_1 = (_e322 * _e321);
    }
    let _e326 = unnamed.weatherData[20i];
    let _e328 = sky;
    let _e329 = (*sun);
    let _e330 = lit_1;
    let _e334 = unnamed_1.fogData[48i];
    return (_e326.xyz * (_e328 + (_e334.xyz * (_e329 * _e330))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e250 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e250);
    let _e252 = side_3;
    let _e254 = (*at_5);
    (*at_5) = (_e254 & vec2((_e252 - 1i)));
    let _e257 = (*layer_1);
    let _e258 = side_3;
    let _e264 = (*at_5)[0u];
    let _e269 = (*at_5)[1u];
    let _e271 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e257 * (_e258 >> u32(2i)))) + (_e264 >> u32(2i))), _e269), 0i);
    let _e273 = (*at_5)[0u];
    let _e274 = (_e273 & 3i);
    return select(select(select(_e271[0i], _e271[1i], (1i == _e274)), _e271[2i], (2i == _e274)), _e271[3i], (3i == _e274));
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

    let _e265 = (*layer_2);
    if (_e265 == 0i) {
        let _e270 = unnamed.rainMap[2i][2u];
        local_19 = _e270;
    } else {
        let _e274 = unnamed.rainMap[2i][3u];
        local_19 = _e274;
    }
    let _e275 = local_19;
    if (_e275 < 0.5f) {
        return 0f;
    }
    let _e277 = (*layer_2);
    let _e280 = unnamed.rainMap[_e277];
    window = _e280;
    let _e281 = (*p_6);
    let _e283 = window;
    let _e286 = (*p_6)[1u];
    let _e292 = unnamed.rainMap[2i][0u];
    let _e295 = (*n_2);
    at_6 = ((((_e281.xz + (_e283.zw * _e286)) / vec2(_e292)) + (_e295.xz * 1.5f)) - vec2(0.5f));
    let _e302 = (*p_6)[1u];
    let _e306 = unnamed.rainMap[2i][0u];
    let _e309 = (*n_2)[1u];
    height = (_e302 + ((1.5f * _e306) * _e309));
    let _e312 = at_6;
    first_2 = floor(_e312);
    let _e314 = first_2;
    let _e315 = window;
    inside_1 = (_e314 - _e315.xy);
    let _e318 = inside_1;
    let _e320 = any((_e318 < vec2<f32>(0f, 0f)));
    phi_831_ = _e320;
    if !(_e320) {
        let _e322 = inside_1;
        let _e326 = unnamed.rainMap[2i][1u];
        phi_831_ = any((_e322 >= vec2((_e326 - 1f))));
    }
    let _e332 = phi_831_;
    if _e332 {
        return 0f;
    }
    let _e333 = first_2;
    texel_4 = vec2<i32>(_e333);
    let _e335 = at_6;
    let _e336 = first_2;
    f_3 = (_e335 - _e336);
    let _e338 = texel_4;
    param_68 = _e338;
    let _e339 = (*layer_2);
    param_69 = _e339;
    let _e340 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e341 = texel_4;
    param_70 = (_e341 + vec2<i32>(1i, 0i));
    let _e343 = (*layer_2);
    param_71 = _e343;
    let _e344 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e345 = texel_4;
    param_72 = (_e345 + vec2<i32>(0i, 1i));
    let _e347 = (*layer_2);
    param_73 = _e347;
    let _e348 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e349 = texel_4;
    param_74 = (_e349 + vec2<i32>(1i, 1i));
    let _e351 = (*layer_2);
    param_75 = _e351;
    let _e352 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e340, _e344, _e348, _e352);
    let _e354 = above;
    let _e355 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e354 > vec4(_e355)));
    let _e360 = covered[0u];
    let _e362 = covered[1u];
    let _e364 = f_3[0u];
    let _e367 = covered[2u];
    let _e369 = covered[3u];
    let _e371 = f_3[0u];
    let _e374 = f_3[1u];
    return mix(mix(_e360, _e362, _e364), mix(_e367, _e369, _e371), _e374);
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

    let _e258 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e258);
    let _e262 = unnamed.weatherData[2i];
    let _e267 = unnamed.weatherData[3i][3u];
    slant = (_e262.xy / vec2(max(_e267, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e271 = i_5;
        if (_e271 < 8i) {
            let _e273 = i_5;
            let _e274 = count_2;
            if (_e273 >= _e274) {
                break;
            }
            let _e276 = i_5;
            let _e281 = unnamed.weatherData[(4i + (2i * _e276))];
            lo = _e281.xyz;
            let _e283 = i_5;
            let _e288 = unnamed.weatherData[(5i + (2i * _e283))];
            hi = _e288.xyz;
            let _e291 = lo[1u];
            let _e293 = (*p_7)[1u];
            h_1 = (_e291 - _e293);
            let _e295 = h_1;
            if (_e295 < 0f) {
                continue;
            }
            let _e297 = (*p_7);
            let _e299 = slant;
            let _e300 = h_1;
            q_3 = (_e297.xz - (_e299 * _e300));
            let _e304 = q_3[0u];
            let _e306 = lo[0u];
            let _e309 = hi[0u];
            let _e311 = q_3[0u];
            let _e315 = q_3[1u];
            let _e317 = lo[2u];
            let _e320 = hi[2u];
            let _e322 = q_3[1u];
            inside_2 = min(min((_e304 - _e306), (_e309 - _e311)), min((_e315 - _e317), (_e320 - _e322)));
            let _e326 = h_1;
            edge_1 = (0.08f + (0.03f * _e326));
            let _e329 = cover;
            let _e330 = edge_1;
            let _e332 = edge_1;
            let _e333 = inside_2;
            cover = max(_e329, smoothstep(-(_e330), _e332, _e333));
            continue;
        } else {
            break;
        }
        continuing {
            let _e336 = i_5;
            i_5 = (_e336 + 1i);
        }
    }
    let _e338 = cover;
    return _e338;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e250 = (*p_8);
    param_76 = _e250;
    let _e251 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e252 = (*p_8);
    param_77 = _e252;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e253 = (*layer_3);
    param_79 = _e253;
    let _e254 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e251, _e254);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e246 = (*p_9);
    a_4 = fract((_e246.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e250 = a_4;
    let _e251 = a_4;
    let _e256 = a_4;
    a_4 = (_e256 + vec3(dot(_e250, (_e251.yzx + vec3(33.33f)))));
    let _e260 = a_4[0u];
    let _e262 = a_4[1u];
    let _e265 = a_4[2u];
    return fract(((_e260 + _e262) * _e265));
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
    let _e329 = unnamed.weatherData[21i][0u];
    rain = _e329;
    let _e333 = unnamed.weatherData[21i][1u];
    snow = _e333;
    let _e337 = unnamed.weatherData[21i][2u];
    heavy = _e337;
    let _e341 = unnamed.weatherData[21i][3u];
    varied = _e341;
    let _e342 = (*ray_5);
    let _e344 = (*ray_5);
    flat2_ = dot(_e342.xz, _e344.xz);
    let _e347 = rain;
    let _e348 = snow;
    let _e351 = flat2_;
    if (((_e347 + _e348) <= 0f) || (_e351 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e354 = flat2_;
    flatLength = sqrt(_e354);
    let _e357 = (*ray_5)[2u];
    let _e359 = (*ray_5)[0u];
    angle_2 = atan2(_e357, _e359);
    let _e362 = (*ray_5)[2u];
    let _e365 = (*ray_5)[0u];
    let _e367 = flatLength;
    tangent = (vec2<f32>(-(_e362), _e365) / vec2(_e367));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e370 = layer_4;
        if (_e370 < 6i) {
            let _e372 = layer_4;
            radius = (1.5f * exp2(f32(_e372)));
            let _e376 = radius;
            let _e377 = flatLength;
            t_1 = (_e376 / _e377);
            let _e379 = t_1;
            let _e380 = (*dist);
            if (_e379 >= _e380) {
                break;
            }
            let _e382 = (*eye);
            let _e383 = (*ray_5);
            let _e384 = t_1;
            p_10 = (_e382 + (_e383 * _e384));
            let _e387 = angle_2;
            let _e388 = radius;
            u_1 = (_e387 * _e388);
            let _e390 = layer_4;
            seed = (f32(_e390) * 13.7f);
            let _e394 = p_10[1u];
            let _e396 = (*eye)[1u];
            let _e400 = unnamed.weatherData[2i];
            let _e402 = tangent;
            lean = ((_e394 - _e396) * dot(_e400.xy, _e402));
            let _e406 = p_10[1u];
            let _e408 = (*eye)[1u];
            let _e412 = unnamed.weatherData[2i];
            let _e414 = (*ray_5);
            let _e418 = flatLength;
            let _e419 = radius;
            turn = (((_e406 - _e408) * dot(_e412.xy, _e414.xz)) / (_e418 * _e419));
            let _e422 = covered_1;
            let _e424 = (*clearing);
            let _e426 = t_1;
            let _e427 = (*limit);
            seen_1 = ((1f - _e422) * pow(max(_e424, 0.000001f), min((_e426 / _e427), 1f)));
            let _e432 = rain;
            if (_e432 > 0f) {
                let _e434 = heavy;
                streak = (0.5f + (0.55f * _e434));
                let _e437 = radius;
                let _e439 = radius;
                let _e442 = heavy;
                around = floor(((6.2831855f * _e437) / ((0.09f + (0.02f * _e439)) / (1f + (0.8f * _e442)))));
                let _e448 = radius;
                let _e450 = around;
                width = ((6.2831855f * _e448) / _e450);
                let _e452 = u_1;
                let _e453 = lean;
                let _e456 = width;
                x_1 = ((_e452 + (_e453 / 9f)) / _e456);
                let _e458 = x_1;
                let _e459 = floor(_e458);
                let _e460 = around;
                column = (_e459 - (floor((_e459 / _e460)) * _e460));
                let _e466 = p_10[1u];
                let _e467 = (*time_1);
                let _e471 = column;
                let _e472 = seed;
                param_80 = vec2<f32>(_e471, (_e472 + 5.3f));
                let _e475 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e466 + (9f * _e467)) / 1.2f) + _e475);
                let _e477 = column;
                let _e478 = y_1;
                let _e481 = seed;
                cell_1 = (vec2<f32>(_e477, floor(_e478)) + vec2(_e481));
                let _e484 = cell_1;
                param_81 = _e484;
                let _e485 = hash21_u0028_vf2_u003b((&param_81));
                let _e486 = rain;
                if (_e485 < _e486) {
                    let _e488 = radius;
                    let _e491 = heavy;
                    real = ((0.0015f + (0.0005f * _e488)) * (1f + (0.5f * _e491)));
                    let _e495 = real;
                    let _e496 = (*pixelAngle);
                    let _e497 = t_1;
                    let _e500 = width;
                    drawn = min(max(_e495, (_e496 * _e497)), (0.2f * _e500));
                    let _e503 = x_1;
                    let _e506 = cell_1;
                    param_82 = (_e506 + vec2(3.1f));
                    let _e509 = hash21_u0028_vf2_u003b((&param_82));
                    let _e513 = width;
                    let _e515 = drawn;
                    across_2 = ((abs(((fract(_e503) - 0.2f) - (0.6f * _e509))) * _e513) / _e515);
                    let _e517 = y_1;
                    let _e519 = cell_1;
                    param_83 = (_e519 + vec2(7.7f));
                    let _e522 = hash21_u0028_vf2_u003b((&param_83));
                    let _e523 = streak;
                    let _e529 = streak;
                    along = (((fract(_e517) - (_e522 * (1f - (_e523 / 1.2f)))) * 1.2f) / _e529);
                    let _e531 = across_2;
                    let _e534 = along;
                    let _e536 = along;
                    let _e541 = real;
                    let _e542 = drawn;
                    a_5 = ((max((1f - _e531), 0f) * clamp(((5f * _e534) * (1f - _e536)), 0f, 1f)) * min((_e541 / _e542), 1f));
                    let _e546 = cell_1;
                    param_84 = (_e546 + vec2(11.9f));
                    let _e549 = hash21_u0028_vf2_u003b((&param_84));
                    let _e552 = radius;
                    let _e554 = (*dist);
                    let _e555 = t_1;
                    let _e559 = turn;
                    let _e565 = a_5;
                    a_5 = (_e565 * (((0.3f * (0.5f + _e549)) * smoothstep(0f, (0.1f * _e552), (_e554 - _e555))) * smoothstep(0.1f, 0.4f, abs((1f - (_e559 / 9f))))));
                    let _e567 = a_5;
                    let _e568 = (_e567 > 0f);
                    phi_3952_ = _e568;
                    if _e568 {
                        let _e569 = p_10;
                        param_85 = _e569;
                        param_86 = 0i;
                        let _e570 = airCover_u0028_vf3_u003b_i1_u003b((&param_85), (&param_86));
                        phi_3952_ = (_e570 <= 0.5f);
                    }
                    let _e573 = phi_3952_;
                    if _e573 {
                        let _e574 = a_5;
                        let _e575 = seen_1;
                        let _e577 = p_10;
                        param_87 = _e577;
                        let _e578 = t_1;
                        param_88 = _e578;
                        let _e579 = (*ray_5);
                        param_89 = _e579;
                        let _e580 = (*l_2);
                        param_90 = _e580;
                        let _e581 = (*time_1);
                        param_91 = _e581;
                        let _e582 = (*tile_2);
                        param_92 = _e582;
                        let _e583 = (*clouds_1);
                        param_93 = _e583;
                        param_94 = 0.6f;
                        let _e584 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                        let _e586 = (*glow_1);
                        (*glow_1) = (_e586 + (_e584 * (_e574 * _e575)));
                    }
                }
            }
            let _e588 = snow;
            let _e589 = (_e588 > 0f);
            phi_3986_ = _e589;
            if _e589 {
                let _e590 = layer_4;
                let _e591 = varied;
                phi_3986_ = (_e590 < select(4i, 6i, (_e591 > 0f)));
            }
            let _e596 = phi_3986_;
            if _e596 {
                fall = 1.4f;
                let _e597 = u_1;
                let _e598 = lean;
                let _e599 = fall;
                x_2 = (_e597 + (_e598 / _e599));
                let _e603 = p_10[1u];
                let _e604 = fall;
                let _e605 = (*time_1);
                y_2 = (_e603 + (_e604 * _e605));
                let _e608 = varied;
                let _e609 = y_2;
                let _e611 = (*time_1);
                let _e614 = seed;
                let _e618 = u_1;
                let _e620 = (*time_1);
                let _e623 = seed;
                let _e630 = x_2;
                x_2 = (_e630 + (_e608 * ((0.32f * sin((((0.9f * _e609) - (0.5f * _e611)) + _e614))) + (0.18f * sin((((1.7f * _e618) + (0.8f * _e620)) + (2f * _e623)))))));
                let _e632 = x_2;
                let _e633 = y_2;
                let _e638 = seed;
                cell_2 = ((floor((vec2<f32>(_e632, _e633) / vec2(0.35f))) + vec2(_e638)) + vec2(41f));
                let _e643 = cell_2;
                param_95 = _e643;
                let _e644 = hash21_u0028_vf2_u003b((&param_95));
                let _e645 = snow;
                if (_e644 < _e645) {
                    let _e647 = x_2;
                    let _e648 = y_2;
                    let _e655 = cell_2;
                    param_96 = (_e655 + vec2(1.3f));
                    let _e658 = hash21_u0028_vf2_u003b((&param_96));
                    let _e659 = cell_2;
                    param_97 = (_e659 + vec2(9.1f));
                    let _e662 = hash21_u0028_vf2_u003b((&param_97));
                    center = (((floor((vec2<f32>(_e647, _e648) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e658, _e662) * 0.6f)) * 0.35f);
                    let _e667 = (*time_1);
                    let _e669 = cell_2;
                    param_98 = (_e669 + vec2(4.4f));
                    let _e672 = hash21_u0028_vf2_u003b((&param_98));
                    let _e678 = center[0u];
                    center[0u] = (_e678 + (0.06f * sin(((_e667 * 1.7f) + (6.28f * _e672)))));
                    let _e681 = cell_2;
                    param_99 = (_e681 + vec2(6.2f));
                    let _e684 = hash21_u0028_vf2_u003b((&param_99));
                    other = _e684;
                    let _e685 = layer_4;
                    near = select(0f, 1f, (_e685 < 2i));
                    let _e688 = radius;
                    let _e691 = other;
                    let _e693 = other;
                    let _e696 = near;
                    let _e699 = varied;
                    let _e702 = varied;
                    let _e704 = (*pixelAngle);
                    let _e706 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e688)) * mix(1f, ((0.3f + ((1.1f * _e691) * _e693)) + (0.35f * _e696)), _e699)), (((0.7f * _e702) * _e704) * _e706));
                    let _e709 = x_2;
                    let _e710 = y_2;
                    let _e712 = center;
                    let _e715 = size_3;
                    r = (length((vec2<f32>(_e709, _e710) - _e712)) / _e715);
                    let _e717 = near;
                    let _e720 = varied;
                    let _e722 = r;
                    let _e725 = near;
                    let _e728 = varied;
                    let _e731 = turn;
                    let _e732 = fall;
                    a_6 = (((1f - smoothstep(mix(0.5f, (0.35f - (0.35f * _e717)), _e720), 1f, _e722)) * mix(0.85f, (0.8f - (0.4f * _e725)), _e728)) * smoothstep(0.1f, 0.4f, abs((1f - (_e731 / _e732)))));
                    let _e738 = a_6;
                    let _e739 = (_e738 > 0f);
                    phi_4169_ = _e739;
                    if _e739 {
                        let _e740 = p_10;
                        param_100 = _e740;
                        param_101 = 1i;
                        let _e741 = airCover_u0028_vf3_u003b_i1_u003b((&param_100), (&param_101));
                        phi_4169_ = (_e741 <= 0.5f);
                    }
                    let _e744 = phi_4169_;
                    if _e744 {
                        let _e745 = a_6;
                        let _e746 = covered_1;
                        let _e750 = p_10;
                        param_102 = _e750;
                        let _e751 = t_1;
                        param_103 = _e751;
                        let _e752 = (*ray_5);
                        param_104 = _e752;
                        let _e753 = (*l_2);
                        param_105 = _e753;
                        let _e754 = (*time_1);
                        param_106 = _e754;
                        let _e755 = (*tile_2);
                        param_107 = _e755;
                        let _e756 = (*clouds_1);
                        param_108 = _e756;
                        param_109 = 1f;
                        let _e757 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109));
                        let _e759 = sum_1;
                        sum_1 = (_e759 + (_e757 * ((_e745 * (1f - _e746)) * 0.9f)));
                        let _e761 = a_6;
                        let _e762 = covered_1;
                        let _e765 = covered_1;
                        covered_1 = (_e765 + (_e761 * (1f - _e762)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e767 = layer_4;
            layer_4 = (_e767 + 1i);
        }
    }
    let _e769 = sum_1;
    let _e770 = covered_1;
    return vec4<f32>(_e769.x, _e769.y, _e769.z, _e770);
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

    let _e259 = (*p_11)[1u];
    let _e263 = unnamed_1.fogData[6i][0u];
    let _e268 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e259 - _e263) / _e268);
    let _e270 = h_2;
    let _e272 = h_2;
    if ((_e270 <= 0f) || (_e272 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e276 = (*p_11)[0u];
    let _e280 = unnamed_1.fogData[7i][0u];
    let _e283 = (*p_11)[1u];
    let _e287 = unnamed_1.fogData[6i][0u];
    let _e290 = (*p_11)[2u];
    let _e294 = unnamed_1.fogData[7i][1u];
    let _e300 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e276 - _e280), (_e283 - _e287), (_e290 - _e294)) / vec3(_e300));
    let _e303 = q_4;
    let _e305 = (_e303.xz * 0.23f);
    let _e309 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e305.x, _e305.y, 0.13f), 0f);
    let _e312 = q_4;
    let _e315 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e312.xz) * 0.57f);
    let _e319 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e315.x, _e315.y, 0.71f), 0f);
    field = ((0.62f * _e309.w) + (0.38f * _e319.w));
    let _e323 = field;
    let _e327 = unnamed_1.fogData[50i][0u];
    let _e332 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e323 - _e327) * _e332), 0f, 1f);
    let _e335 = place;
    if (_e335 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e337 = place;
    let _e341 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e337 * mix(0.25f, 0.75f, _e341)));
    let _e345 = h_2;
    let _e346 = top;
    y_3 = (_e345 / _e346);
    let _e348 = y_3;
    if (_e348 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e353 = unnamed_1.fogData[49i][0u];
    let _e355 = h_2;
    spread = (smoothstep(0.55f, 1f, _e353) * smoothstep(0.6f, 0.85f, _e355));
    let _e358 = h_2;
    let _e362 = unnamed_1.fogData[49i][0u];
    let _e367 = unnamed_1.fogData[49i][0u];
    let _e369 = q_4;
    let _e371 = (_e369.xz * 0.9f);
    let _e375 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e371.x, _e371.y, 0.37f), 0f);
    fold = (_e358 - (((0.1f * _e362) * _e367) * _e375.x));
    let _e379 = place;
    let _e381 = spread;
    let _e382 = place;
    let _e385 = y_3;
    let _e386 = y_3;
    let _e393 = unnamed_1.fogData[49i][0u];
    let _e398 = unnamed_1.fogData[49i][0u];
    let _e401 = fold;
    body = ((mix(sqrt(_e379), 1f, (_e381 * _e382)) * (1f - (_e385 * _e386))) * smoothstep(0f, (0.05f + ((0.12f * _e393) * _e398)), _e401));
    let _e404 = body;
    if (_e404 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e409 = unnamed_1.fogData[49i][1u];
    let _e412 = q_4[1u];
    q_4[1u] = (_e412 - (0.1f * _e409));
    let _e415 = body;
    let _e416 = q_4;
    let _e418 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e416 * 0.62f), 0f);
    left = (_e415 - (0.7f * (1f - _e418.x)));
    let _e423 = left;
    if (_e423 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e425 = (*detail);
    if (_e425 > 0i) {
        let _e427 = (*detail);
        if (_e427 > 1i) {
            let _e429 = q_4;
            let _e431 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e429 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e431.y);
        } else {
            local_20 = 0.45f;
        }
        let _e434 = local_20;
        let _e436 = left;
        left = (_e436 - (0.3f * _e434));
    }
    let _e441 = unnamed_1.fogData[6i][3u];
    let _e442 = left;
    let _e449 = unnamed_1.fogData[49i][0u];
    let _e452 = h_2;
    density = ((_e441 * clamp((7f * _e442), 0f, 1f)) * mix((0.6f - (0.35f * _e449)), 1f, smoothstep(0f, 0.3f, _e452)));
    let _e456 = density;
    let _e461 = unnamed_1.fogData[6i][3u];
    let _e465 = unnamed_1.fogData[6i][1u];
    let _e467 = top;
    let _e468 = h_2;
    let _e471 = place;
    return vec2<f32>(max(_e456, 0f), (((_e461 * _e465) * (_e467 - _e468)) * _e471));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e247 = (*g_3);
    let _e248 = (*g_3);
    let _e251 = (*g_3);
    let _e253 = (*c_5);
    d_2 = ((1f + (_e247 * _e248)) - ((2f * _e251) * _e253));
    let _e256 = (*g_3);
    let _e257 = (*g_3);
    let _e260 = d_2;
    let _e262 = d_2;
    return ((1f - (_e256 * _e257)) / ((12.566371f * _e260) * sqrt(_e262)));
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
    var n_3: i32;
    var param_122: vec3<f32>;
    var param_123: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e297 = unnamed_1.fogData[1i];
    let _e301 = unnamed_1.fogData[1i];
    if (dot(_e297.xyz, _e301.xyz) > 0.000000000001f) {
        let _e307 = unnamed_1.fogData[1i];
        local_21 = normalize(_e307.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e310 = local_21;
    l_3 = _e310;
    let _e314 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e314)));
    let _e318 = (*ray_6);
    let _e319 = l_3;
    facing = dot(_e318, _e319);
    let _e322 = l_3[1u];
    if (_e322 > 0f) {
        let _e327 = unnamed_1.fogData[4i][0u];
        let _e331 = unnamed_1.fogData[48i];
        let _e335 = l_3[1u];
        local_22 = ((_e331.xyz * (3.1415927f * _e327)) * smoothstep(0f, 0.02f, _e335));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e338 = local_22;
    sun_1 = _e338;
    let _e340 = (*span)[1u];
    let _e342 = (*span)[0u];
    reach = (_e340 - _e342);
    let _e345 = (*span)[1u];
    let _e347 = (*span)[0u];
    let _e349 = (*span)[1u];
    ratio_1 = clamp((_e345 / max(_e347, (0.02f * _e349))), 1.01f, 50f);
    let _e355 = (*span)[0u];
    let _e356 = reach;
    let _e357 = ratio_1;
    behind = (_e355 - (_e356 / (_e357 - 1f)));
    let _e361 = ratio_1;
    let _e362 = steps;
    grow = (pow(_e361, (1f / _e362)) - 1f);
    let _e367 = (*span)[0u];
    let _e368 = (*offset_1);
    let _e370 = (*span)[0u];
    let _e371 = behind;
    let _e374 = grow;
    t_2 = (_e367 + ((_e368 * (_e370 - _e371)) * _e374));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_110 = 0.78f;
    let _e377 = facing;
    param_111 = _e377;
    let _e378 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
    param_112 = -0.25f;
    let _e380 = facing;
    param_113 = _e380;
    let _e381 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_112), (&param_113));
    param_114 = 0.4f;
    let _e384 = facing;
    param_115 = _e384;
    let _e385 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_114), (&param_115));
    param_116 = -0.12f;
    let _e387 = facing;
    param_117 = _e387;
    let _e388 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_116), (&param_117));
    round_ = vec3<f32>(((0.68f * _e378) + (0.32f * _e381)), ((0.68f * _e385) + (0.32f * _e388)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e392 = k_2;
        if (_e392 < 640i) {
            let _e394 = t_2;
            let _e396 = (*span)[1u];
            let _e398 = clear;
            if ((_e394 >= _e396) || (_e398 < 0.01f)) {
                break;
            }
            let _e401 = t_2;
            let _e402 = behind;
            let _e404 = grow;
            dt = ((_e401 - _e402) * _e404);
            let _e406 = (*eye_1);
            let _e407 = (*ray_6);
            let _e408 = t_2;
            p_12 = (_e406 + (_e407 * _e408));
            let _e411 = inside_3;
            if (_e411 == 0i) {
                let _e413 = p_12;
                param_118 = _e413;
                param_119 = 0i;
                let _e414 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_118), (&param_119));
                if (_e414.x <= 0f) {
                    let _e417 = dt;
                    let _e418 = t_2;
                    t_2 = (_e418 + _e417);
                } else {
                    inside_3 = 8i;
                    let _e420 = t_2;
                    let _e421 = dt;
                    let _e425 = (*span)[0u];
                    let _e426 = (*offset_1);
                    let _e428 = dt;
                    t_2 = max((_e420 - (0.75f * _e421)), (_e425 + ((_e426 * 0.25f) * _e428)));
                }
                continue;
            }
            let _e432 = dt;
            let _e435 = (*span)[1u];
            let _e436 = t_2;
            dt = min((0.25f * _e432), (_e435 - _e436));
            let _e439 = t_2;
            let _e440 = behind;
            let _e443 = grow;
            let _e445 = t_2;
            t_2 = (_e445 + ((0.25f * (_e439 - _e440)) * _e443));
            let _e447 = p_12;
            param_120 = _e447;
            param_121 = 2i;
            let _e448 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_120), (&param_121));
            here = _e448;
            let _e450 = here[0u];
            density_1 = _e450;
            let _e451 = density_1;
            if (_e451 > 0f) {
                local_23 = 8i;
            } else {
                let _e453 = inside_3;
                local_23 = (_e453 - 1i);
            }
            let _e455 = local_23;
            inside_3 = _e455;
            let _e456 = density_1;
            if (_e456 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e461 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e461);
            let _e464 = sun_1[0u];
            let _e466 = sun_1[1u];
            let _e469 = sun_1[2u];
            if (((_e464 + _e466) + _e469) > 0f) {
                n_3 = 0i;
                loop {
                    let _e472 = n_3;
                    if (_e472 < 6i) {
                        let _e474 = p_12;
                        let _e475 = l_3;
                        let _e476 = at_7;
                        let _e477 = stride;
                        let _e482 = n_3;
                        param_122 = (_e474 + (_e475 * (_e476 + (0.5f * _e477))));
                        param_123 = select(1i, 2i, (_e482 < 2i));
                        let _e485 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_122), (&param_123));
                        let _e487 = stride;
                        let _e489 = depth_2;
                        depth_2 = (_e489 + (_e485.x * _e487));
                        let _e491 = stride;
                        let _e492 = at_7;
                        at_7 = (_e492 + _e491);
                        let _e494 = stride;
                        stride = (_e494 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e496 = n_3;
                        n_3 = (_e496 + 1i);
                    }
                }
            }
            let _e498 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e498))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e503 = sun_1;
            let _e504 = beam;
            let _e505 = round_;
            lit_2 = (_e503 * dot(_e504, _e505));
            let _e510 = unnamed_1.fogData[5i];
            let _e514 = unnamed_1.fogData[52i];
            let _e518 = here[1u];
            let _e524 = lit_2;
            lit_2 = (_e524 + ((_e510.xyz + _e514.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e518))))));
            let _e526 = density_1;
            let _e528 = dt;
            pass_ = exp((-(_e526) * _e528));
            let _e531 = clear;
            let _e532 = pass_;
            share_2 = (_e531 * (1f - _e532));
            let _e535 = share_2;
            let _e536 = lit_2;
            let _e538 = light_1;
            light_1 = (_e538 + (_e536 * _e535));
            let _e540 = share_2;
            let _e541 = p_12;
            let _e542 = (*eye_1);
            let _e545 = far;
            far = (_e545 + (_e540 * distance(_e541, _e542)));
            let _e547 = pass_;
            let _e548 = clear;
            clear = (_e548 * _e547);
            continue;
        } else {
            break;
        }
        continuing {
            let _e550 = k_2;
            k_2 = (_e550 + 1i);
        }
    }
    let _e552 = clear;
    cover_1 = (1f - _e552);
    let _e554 = cover_1;
    if (_e554 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e556 = far;
    let _e557 = cover_1;
    let _e562 = unnamed_1.fogData[49i][2u];
    away = ((_e556 / _e557) / _e562);
    let _e564 = away;
    let _e566 = away;
    let _e569 = away;
    seen_2 = (exp(((-6f * _e564) * _e566)) * (1f - smoothstep(0.75f, 1f, _e569)));
    let _e573 = light_1;
    let _e574 = seen_2;
    let _e575 = (_e573 * _e574);
    let _e576 = cover_1;
    let _e577 = seen_2;
    return vec4<f32>(_e575.x, _e575.y, _e575.z, (1f - (_e576 * _e577)));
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

    let _e257 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e257));
    let _e260 = (*uv_5);
    let _e261 = size_4;
    at_8 = ((_e260 * _e261) - vec2(0.5f));
    let _e265 = at_8;
    f_4 = fract(_e265);
    let _e267 = f_4;
    let _e268 = at_8;
    at_8 = (_e268 - _e267);
    let _e270 = f_4;
    g_4 = (vec2(1f) - _e270);
    let _e273 = g_4;
    let _e274 = g_4;
    let _e276 = g_4;
    a_7 = (((_e273 * _e274) * _e276) / vec2(6f));
    let _e280 = f_4;
    let _e282 = f_4;
    let _e284 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e280 * 0.5f) * _e282) * (vec2(2f) - _e284)));
    let _e290 = f_4;
    let _e291 = f_4;
    let _e293 = f_4;
    d_3 = (((_e290 * _e291) * _e293) / vec2(6f));
    let _e297 = a_7;
    let _e300 = b_2;
    let _e302 = d_3;
    c_6 = (((vec2(1f) - _e297) - _e300) - _e302);
    let _e304 = a_7;
    let _e305 = b_2;
    low = (_e304 + _e305);
    let _e307 = c_6;
    let _e308 = d_3;
    high = (_e307 + _e308);
    let _e310 = at_8;
    let _e313 = b_2;
    let _e314 = low;
    let _e317 = size_4;
    first_3 = (((_e310 - vec2(0.5f)) + (_e313 / _e314)) / _e317);
    let _e319 = at_8;
    let _e322 = d_3;
    let _e323 = high;
    let _e326 = size_4;
    second = (((_e319 + vec2(1.5f)) + (_e322 / _e323)) / _e326);
    let _e329 = low[1u];
    let _e331 = low[0u];
    let _e332 = first_3;
    let _e333 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e332, 0f);
    let _e336 = high[0u];
    let _e338 = second[0u];
    let _e340 = first_3[1u];
    let _e342 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e338, _e340), 0f);
    let _e347 = high[1u];
    let _e349 = low[0u];
    let _e351 = first_3[0u];
    let _e353 = second[1u];
    let _e355 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e351, _e353), 0f);
    let _e358 = high[0u];
    let _e359 = second;
    let _e360 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e359, 0f);
    return ((((_e333 * _e331) + (_e342 * _e336)) * _e329) + (((_e355 * _e349) + (_e360 * _e358)) * _e347));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e254 = unnamed_1.fogData[6i][0u];
    let _e256 = (*eye_2)[1u];
    low_1 = (_e254 - _e256);
    let _e258 = low_1;
    let _e262 = unnamed_1.fogData[6i][1u];
    high_1 = (_e258 + _e262);
    let _e265 = (*ray_7)[1u];
    if (abs(_e265) < 0.00001f) {
        let _e268 = low_1;
        let _e270 = high_1;
        if ((_e268 < 0f) && (_e270 > 0f)) {
            let _e276 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e276);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e278 = local_24;
        return _e278;
    }
    let _e279 = low_1;
    let _e281 = (*ray_7)[1u];
    a_8 = (_e279 / _e281);
    let _e283 = high_1;
    let _e285 = (*ray_7)[1u];
    b_3 = (_e283 / _e285);
    let _e287 = a_8;
    let _e288 = b_3;
    let _e291 = a_8;
    let _e292 = b_3;
    let _e297 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e287, _e288), 0f), min(max(_e291, _e292), _e297));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var param_127: vec2<f32>;

    let _e251 = (*p_13);
    q_5 = floor(_e251);
    let _e253 = (*p_13);
    f_5 = fract(_e253);
    let _e255 = f_5;
    let _e256 = f_5;
    let _e258 = f_5;
    f_5 = ((_e255 * _e256) * (vec2(3f) - (_e258 * 2f)));
    let _e263 = q_5;
    param_124 = _e263;
    let _e264 = hash21_u0028_vf2_u003b((&param_124));
    let _e265 = q_5;
    param_125 = (_e265 + vec2<f32>(1f, 0f));
    let _e267 = hash21_u0028_vf2_u003b((&param_125));
    let _e269 = f_5[0u];
    let _e271 = q_5;
    param_126 = (_e271 + vec2<f32>(0f, 1f));
    let _e273 = hash21_u0028_vf2_u003b((&param_126));
    let _e274 = q_5;
    param_127 = (_e274 + vec2<f32>(1f, 1f));
    let _e276 = hash21_u0028_vf2_u003b((&param_127));
    let _e278 = f_5[0u];
    let _e281 = f_5[1u];
    return mix(mix(_e264, _e267, _e269), mix(_e273, _e276, _e278), _e281);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e246 = (*v_1);
    let _e247 = (*q_6);
    let _e249 = (*q_6);
    let _e251 = (*v_1);
    let _e254 = (*q_6)[3u];
    let _e255 = (*v_1);
    return (_e246 + (cross(_e247.xyz, (cross(_e249.xyz, _e251) + (_e255 * _e254))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_25: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_128: vec4<f32>;
    var param_129: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_130: vec2<f32>;
    var param_131: vec2<f32>;

    let _e261 = (*v_2);
    let _e267 = unnamed_1.fogData[((8i + (5i * _e261)) + 0i)];
    sphere = _e267;
    let _e268 = (*v_2);
    let _e274 = unnamed_1.fogData[((8i + (5i * _e268)) + 2i)];
    motion = _e274;
    let _e275 = (*v_2);
    let _e281 = unnamed_1.fogData[((8i + (5i * _e275)) + 4i)];
    box = _e281;
    let _e282 = (*p_14);
    let _e283 = sphere;
    local_25 = (_e282 - _e283.xyz);
    let _e286 = local_25;
    let _e287 = local_25;
    let _e290 = sphere[3u];
    let _e292 = sphere[3u];
    r2_1 = (dot(_e286, _e287) / (_e290 * _e292));
    let _e295 = (*v_2);
    let _e302 = unnamed_1.fogData[((8i + (5i * _e295)) + 1i)][3u];
    density_2 = _e302;
    let _e303 = r2_1;
    let _e305 = density_2;
    if ((_e303 >= 1f) || (_e305 <= 0f)) {
        return 0f;
    }
    let _e309 = box[0u];
    if (_e309 > 0f) {
        let _e311 = box;
        let _e313 = (*v_2);
        let _e319 = unnamed_1.fogData[((8i + (5i * _e313)) + 3i)];
        param_128 = _e319;
        let _e320 = local_25;
        param_129 = _e320;
        let _e321 = turn_u0028_vf4_u003b_vf3_u003b((&param_128), (&param_129));
        inside_4 = (_e311.xyz - abs(_e321));
        let _e324 = inside_4;
        if any((_e324 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e327 = box;
        let _e330 = box[3u];
        let _e335 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e327.xyz, vec3(_e330)), vec3(0.000001f)), _e335);
        let _e338 = edge_2[0u];
        let _e340 = edge_2[1u];
        let _e343 = edge_2[2u];
        let _e345 = density_2;
        density_2 = (_e345 * ((_e338 * _e340) * _e343));
    } else {
        let _e347 = r2_1;
        let _e349 = r2_1;
        let _e352 = density_2;
        density_2 = (_e352 * ((1f - _e347) * (1f - _e349)));
    }
    let _e355 = motion[3u];
    if (_e355 > 0f) {
        let _e357 = local_25;
        let _e358 = motion;
        let _e360 = (*time_2);
        let _e364 = sphere[3u];
        w = ((_e357 - (_e358.xyz * _e360)) * (3f / _e364));
        let _e367 = w;
        param_130 = (_e367.xz + vec2(1.7f));
        let _e371 = noise2_u0028_vf2_u003b((&param_130));
        let _e372 = w;
        param_131 = ((_e372.xy * 1.3f) + vec2(4.1f));
        let _e377 = noise2_u0028_vf2_u003b((&param_131));
        billow = (0.5f * (_e371 + _e377));
        let _e380 = billow;
        let _e384 = motion[3u];
        let _e386 = density_2;
        density_2 = (_e386 * mix(1f, (0.3f + (1.4f * _e380)), _e384));
    }
    let _e388 = density_2;
    return _e388;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e245 = (*p_15);
    (*p_15) = fract((_e245 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e248 = (*p_15);
    let _e249 = (*p_15);
    let _e254 = (*p_15);
    (*p_15) = (_e254 + vec3(dot(_e248, (_e249.yzx + vec3(33.33f)))));
    let _e258 = (*p_15)[0u];
    let _e260 = (*p_15)[1u];
    let _e263 = (*p_15)[2u];
    return fract(((_e258 + _e260) * _e263));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var high_2: vec4<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var c_7: vec4<f32>;

    let _e258 = (*p_16);
    q_7 = floor(_e258);
    let _e260 = (*p_16);
    f_6 = fract(_e260);
    let _e262 = f_6;
    let _e263 = f_6;
    let _e265 = f_6;
    f_6 = ((_e262 * _e263) * (vec3(3f) - (_e265 * 2f)));
    let _e270 = q_7;
    param_132 = _e270;
    let _e271 = hash31_u0028_vf3_u003b((&param_132));
    let _e272 = q_7;
    param_133 = (_e272 + vec3<f32>(1f, 0f, 0f));
    let _e274 = hash31_u0028_vf3_u003b((&param_133));
    let _e275 = q_7;
    param_134 = (_e275 + vec3<f32>(0f, 1f, 0f));
    let _e277 = hash31_u0028_vf3_u003b((&param_134));
    let _e278 = q_7;
    param_135 = (_e278 + vec3<f32>(1f, 1f, 0f));
    let _e280 = hash31_u0028_vf3_u003b((&param_135));
    low_2 = vec4<f32>(_e271, _e274, _e277, _e280);
    let _e282 = q_7;
    param_136 = (_e282 + vec3<f32>(0f, 0f, 1f));
    let _e284 = hash31_u0028_vf3_u003b((&param_136));
    let _e285 = q_7;
    param_137 = (_e285 + vec3<f32>(1f, 0f, 1f));
    let _e287 = hash31_u0028_vf3_u003b((&param_137));
    let _e288 = q_7;
    param_138 = (_e288 + vec3<f32>(0f, 1f, 1f));
    let _e290 = hash31_u0028_vf3_u003b((&param_138));
    let _e291 = q_7;
    param_139 = (_e291 + vec3<f32>(1f, 1f, 1f));
    let _e293 = hash31_u0028_vf3_u003b((&param_139));
    high_2 = vec4<f32>(_e284, _e287, _e290, _e293);
    let _e295 = low_2;
    let _e296 = high_2;
    let _e298 = f_6[2u];
    c_7 = mix(_e295, _e296, vec4(_e298));
    let _e302 = c_7[0u];
    let _e304 = c_7[1u];
    let _e306 = f_6[0u];
    let _e309 = c_7[2u];
    let _e311 = c_7[3u];
    let _e313 = f_6[0u];
    let _e316 = f_6[1u];
    return mix(mix(_e302, _e304, _e306), mix(_e309, _e311, _e313), _e316);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e250 = unnamed_1.fogData[53i][3u];
    let _e253 = (*at_9)[0u];
    let _e258 = (*at_9)[1u];
    let _e260 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e250) + (_e253 >> u32(1i))), _e258), 0i);
    pair = _e260;
    let _e262 = (*at_9)[0u];
    if ((_e262 & 1i) == 0i) {
        let _e265 = pair;
        local_26 = _e265.xy;
    } else {
        let _e267 = pair;
        local_26 = _e267.zw;
    }
    let _e269 = local_26;
    return _e269;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_140: vec2<i32>;
    var param_141: vec2<i32>;
    var param_142: vec2<i32>;
    var param_143: vec2<i32>;
    var phi_3160_: bool;

    let _e253 = (*p_17);
    let _e256 = unnamed_1.fogData[53i];
    let _e262 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e253 - _e256.xy) * _e262);
    let _e267 = unnamed_1.fogData[57i][2u];
    last = (_e267 - 1f);
    let _e269 = at_10;
    let _e271 = any((_e269 < vec2<f32>(0f, 0f)));
    phi_3160_ = _e271;
    if !(_e271) {
        let _e273 = at_10;
        let _e274 = last;
        phi_3160_ = any((_e273 >= vec2(_e274)));
    }
    let _e279 = phi_3160_;
    if _e279 {
        return vec2<f32>(0f, 0f);
    }
    let _e280 = at_10;
    q_8 = vec2<i32>(_e280);
    let _e282 = at_10;
    let _e283 = q_8;
    f_7 = (_e282 - vec2<f32>(_e283));
    let _e286 = q_8;
    param_140 = _e286;
    let _e287 = mistPoint_u0028_vi2_u003b((&param_140));
    let _e288 = q_8;
    param_141 = (_e288 + vec2<i32>(1i, 0i));
    let _e290 = mistPoint_u0028_vi2_u003b((&param_141));
    let _e292 = f_7[0u];
    let _e295 = q_8;
    param_142 = (_e295 + vec2<i32>(0i, 1i));
    let _e297 = mistPoint_u0028_vi2_u003b((&param_142));
    let _e298 = q_8;
    param_143 = (_e298 + vec2<i32>(1i, 1i));
    let _e300 = mistPoint_u0028_vi2_u003b((&param_143));
    let _e302 = f_7[0u];
    let _e306 = f_7[1u];
    return mix(mix(_e287, _e290, vec2(_e292)), mix(_e297, _e300, vec2(_e302)), vec2(_e306));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_144: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_145: vec3<f32>;
    var fine: f32;
    var param_146: vec3<f32>;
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

    let _e268 = unnamed_1.fogData[54i][2u];
    if (_e268 <= 0f) {
        return 0f;
    }
    let _e270 = (*p_18);
    param_144 = _e270.xz;
    let _e272 = mistAt_u0028_vf2_u003b((&param_144));
    here_1 = _e272;
    let _e276 = unnamed_1.fogData[54i][1u];
    soft = _e276;
    let _e280 = unnamed_1.fogData[54i][3u];
    uneven = _e280;
    let _e282 = here_1[0u];
    let _e286 = unnamed_1.fogData[54i][0u];
    let _e289 = (*p_18)[1u];
    below = ((_e282 + _e286) - _e289);
    let _e292 = here_1[1u];
    let _e293 = (_e292 <= 0f);
    phi_3240_ = _e293;
    if !(_e293) {
        let _e295 = below;
        let _e296 = uneven;
        let _e298 = soft;
        phi_3240_ = (_e295 <= (-(_e296) * _e298));
    }
    let _e302 = phi_3240_;
    if _e302 {
        return 0f;
    }
    let _e306 = unnamed_1.fogData[54i][2u];
    let _e308 = here_1[1u];
    density_3 = (_e306 * _e308);
    let _e310 = uneven;
    if (_e310 > 0f) {
        let _e313 = (*p_18)[0u];
        let _e315 = (*p_18)[1u];
        let _e318 = (*p_18)[2u];
        let _e323 = unnamed_1.fogData[55i][2u];
        let _e328 = unnamed_1.fogData[55i][0u];
        let _e332 = unnamed_1.fogData[55i][3u];
        let _e336 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e313, (2.2f * _e315), _e318) * _e323) - vec3<f32>(_e328, _e332, _e336));
        let _e339 = w_1;
        param_145 = _e339;
        let _e340 = noise3_u0028_vf3_u003b((&param_145));
        broad = _e340;
        let _e341 = w_1;
        let _e343 = broad;
        let _e348 = unnamed_1.fogData[55i][3u];
        param_146 = ((_e341 * 2.7f) + vec3<f32>((3.1f + _e343), (0.6f * _e348), 7.7f));
        let _e352 = noise3_u0028_vf3_u003b((&param_146));
        fine = _e352;
        let _e353 = broad;
        let _e355 = fine;
        billow_1 = ((0.65f * _e353) + (0.35f * _e355));
        let _e358 = uneven;
        let _e359 = soft;
        let _e361 = billow_1;
        let _e365 = below;
        below = (_e365 + ((_e358 * _e359) * ((2.4f * _e361) - 1.4f)));
        let _e367 = billow_1;
        let _e370 = uneven;
        let _e372 = density_3;
        density_3 = (_e372 * mix(1f, (smoothstep(0.22f, 0.72f, _e367) * 1.5f), _e370));
    }
    let _e374 = soft;
    let _e375 = below;
    let _e377 = density_3;
    density_3 = (_e377 * smoothstep(0f, _e374, _e375));
    let _e382 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e382);
    i_6 = 0i;
    loop {
        let _e384 = i_6;
        if (_e384 < 6i) {
            let _e386 = i_6;
            let _e387 = wakes;
            if (_e386 >= _e387) {
                break;
            }
            let _e389 = i_6;
            let _e395 = unnamed_1.fogData[((56i + (2i * _e389)) + 0i)];
            way = _e395;
            let _e396 = i_6;
            let _e402 = unnamed_1.fogData[((56i + (2i * _e396)) + 1i)];
            size_5 = _e402;
            let _e403 = way;
            let _e405 = way;
            along_1 = (_e403.zw - _e405.xy);
            let _e408 = (*p_18);
            let _e410 = way;
            from_ = (_e408.xz - _e410.xy);
            let _e413 = from_;
            let _e414 = along_1;
            let _e416 = along_1;
            let _e417 = along_1;
            t_3 = clamp((dot(_e413, _e414) / max(dot(_e416, _e417), 0.000001f)), 0f, 1f);
            let _e422 = from_;
            let _e423 = along_1;
            let _e424 = t_3;
            let _e429 = size_5[0u];
            off = (length((_e422 - (_e423 * _e424))) / _e429);
            let _e432 = size_5[1u];
            let _e433 = t_3;
            let _e437 = off;
            let _e442 = density_3;
            density_3 = (_e442 * (1f - ((_e432 * (1f - (0.8f * _e433))) * (1f - smoothstep(0.35f, 1f, _e437)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e444 = i_6;
            i_6 = (_e444 + 1i);
        }
    }
    let _e446 = density_3;
    return _e446;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_147: vec4<f32>;
    var param_148: vec3<f32>;
    var along_2: vec3<f32>;
    var param_149: vec4<f32>;
    var param_150: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e259 = (*v_3);
    let _e265 = unnamed_1.fogData[((8i + (5i * _e259)) + 4i)];
    size_6 = _e265.xyz;
    let _e267 = (*v_3);
    let _e271 = (*eye_3);
    let _e272 = (*v_3);
    let _e278 = unnamed_1.fogData[((8i + (5i * _e272)) + 0i)];
    let _e283 = unnamed_1.fogData[((8i + (5i * _e267)) + 3i)];
    param_147 = _e283;
    param_148 = (_e271 - _e278.xyz);
    let _e284 = turn_u0028_vf4_u003b_vf3_u003b((&param_147), (&param_148));
    from_1 = _e284;
    let _e285 = (*v_3);
    let _e291 = unnamed_1.fogData[((8i + (5i * _e285)) + 3i)];
    param_149 = _e291;
    let _e292 = (*ray_8);
    param_150 = _e292;
    let _e293 = turn_u0028_vf4_u003b_vf3_u003b((&param_149), (&param_150));
    along_2 = _e293;
    let _e294 = along_2;
    let _e295 = along_2;
    along_2 = select(_e294, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e295) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e299 = size_6;
    let _e301 = from_1;
    let _e303 = along_2;
    a_9 = ((-(_e299) - _e301) / _e303);
    let _e305 = size_6;
    let _e306 = from_1;
    let _e308 = along_2;
    b_4 = ((_e305 - _e306) / _e308);
    let _e310 = a_9;
    let _e311 = b_4;
    near_1 = min(_e310, _e311);
    let _e313 = a_9;
    let _e314 = b_4;
    far_1 = max(_e313, _e314);
    let _e317 = near_1[0u];
    let _e319 = near_1[1u];
    let _e322 = near_1[2u];
    let _e326 = far_1[0u];
    let _e328 = far_1[1u];
    let _e331 = far_1[2u];
    let _e332 = (*limit_1);
    return vec2<f32>(max(max(_e317, _e319), max(_e322, 0f)), min(min(_e326, _e328), min(_e331, _e332)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_151: i32;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: f32;

    let _e255 = (*limit_2);
    span_1 = vec2<f32>(_e255, 0f);
    v_4 = 0i;
    loop {
        let _e257 = v_4;
        if (_e257 < 8i) {
            let _e259 = v_4;
            let _e260 = (*volumes);
            if (_e259 >= _e260) {
                break;
            }
            let _e262 = v_4;
            let _e269 = unnamed_1.fogData[((8i + (5i * _e262)) + 4i)][0u];
            if (_e269 <= 0f) {
                continue;
            }
            let _e271 = v_4;
            param_151 = _e271;
            let _e272 = (*eye_4);
            param_152 = _e272;
            let _e273 = (*ray_9);
            param_153 = _e273;
            let _e274 = (*limit_2);
            param_154 = _e274;
            let _e275 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_151), (&param_152), (&param_153), (&param_154));
            part_1 = _e275;
            let _e277 = part_1[1u];
            let _e279 = part_1[0u];
            if (_e277 > _e279) {
                let _e282 = span_1[0u];
                let _e284 = part_1[0u];
                let _e287 = span_1[1u];
                let _e289 = part_1[1u];
                span_1 = vec2<f32>(min(_e282, _e284), max(_e287, _e289));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e292 = v_4;
            v_4 = (_e292 + 1i);
        }
    }
    let _e294 = span_1;
    return _e294;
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

    let _e258 = unnamed_1.fogData[3i][1u];
    k_3 = _e258;
    let _e260 = (*eye_5)[1u];
    let _e264 = unnamed_1.fogData[3i][0u];
    from_2 = (_e260 - _e264);
    let _e267 = (*ray_10)[1u];
    let _e268 = (*t_4);
    rise_1 = (_e267 * _e268);
    let _e270 = from_2;
    let _e271 = rise_1;
    to = (_e270 + _e271);
    let _e273 = rise_1;
    let _e275 = k_3;
    if ((abs(_e273) * _e275) < 0.01f) {
        let _e281 = unnamed_1.fogData[2i][3u];
        let _e282 = k_3;
        let _e284 = from_2;
        let _e285 = rise_1;
        let _e292 = (*t_4);
        return ((_e281 * exp((-(_e282) * max((_e284 + (0.5f * _e285)), 0f)))) * _e292);
    }
    let _e294 = from_2;
    if (_e294 > 0f) {
        let _e296 = k_3;
        let _e298 = from_2;
        let _e302 = k_3;
        local_27 = ((1f - exp((-(_e296) * _e298))) / _e302);
    } else {
        let _e304 = from_2;
        local_27 = _e304;
    }
    let _e305 = local_27;
    a_10 = _e305;
    let _e306 = to;
    if (_e306 > 0f) {
        let _e308 = k_3;
        let _e310 = to;
        let _e314 = k_3;
        local_28 = ((1f - exp((-(_e308) * _e310))) / _e314);
    } else {
        let _e316 = to;
        local_28 = _e316;
    }
    let _e317 = local_28;
    b_5 = _e317;
    let _e321 = unnamed_1.fogData[2i][3u];
    let _e322 = b_5;
    let _e323 = a_10;
    let _e327 = (*ray_10)[1u];
    return ((_e321 * (_e322 - _e323)) / _e327);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e253 = (*from_3);
    let _e254 = (*ray_11);
    t_5 = -(dot(_e253, _e254));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e257 = n_4;
        if (_e257 < 3i) {
            let _e259 = (*from_3);
            let _e260 = (*ray_11);
            let _e261 = t_5;
            p_19 = (_e259 + (_e260 * _e261));
            let _e264 = (*side_4);
            let _e265 = p_19;
            let _e266 = (*side_4);
            let _e268 = (*side_4);
            let _e269 = (*side_4);
            let _e274 = (*rise_2);
            let _e275 = p_19;
            let _e276 = (*rise_2);
            let _e278 = (*rise_2);
            let _e279 = (*rise_2);
            q_9 = ((_e264 * clamp((dot(_e265, _e266) / dot(_e268, _e269)), -1f, 1f)) + (_e274 * clamp((dot(_e275, _e276) / dot(_e278, _e279)), -1f, 1f)));
            let _e285 = q_9;
            let _e286 = (*from_3);
            let _e288 = (*ray_11);
            t_5 = dot((_e285 - _e286), _e288);
            let _e290 = (*from_3);
            let _e291 = (*ray_11);
            let _e292 = t_5;
            let _e295 = q_9;
            apart = length(((_e290 + (_e291 * _e292)) - _e295));
            continue;
        } else {
            break;
        }
        continuing {
            let _e298 = n_4;
            n_4 = (_e298 + 1i);
        }
    }
    let _e300 = t_5;
    let _e301 = apart;
    return vec2<f32>(_e300, _e301);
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

    let _e262 = (*axis_2);
    let _e263 = (*ray_12);
    along_3 = dot(_e262, _e263);
    let _e265 = (*axis_2);
    let _e266 = (*from_4);
    start = dot(_e265, _e266);
    let _e268 = (*cosine);
    let _e269 = (*cosine);
    c2_ = (_e268 * _e269);
    let _e271 = along_3;
    let _e272 = along_3;
    let _e274 = c2_;
    a_11 = ((_e271 * _e272) - _e274);
    let _e276 = along_3;
    let _e277 = start;
    let _e279 = c2_;
    let _e280 = (*ray_12);
    let _e281 = (*from_4);
    b_6 = ((_e276 * _e277) - (_e279 * dot(_e280, _e281)));
    let _e285 = start;
    let _e286 = start;
    let _e288 = c2_;
    let _e289 = (*from_4);
    let _e290 = (*from_4);
    c_8 = ((_e285 * _e286) - (_e288 * dot(_e289, _e290)));
    let _e294 = a_11;
    if (abs(_e294) < 0.00001f) {
        let _e297 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e297 < 0f));
    }
    let _e300 = b_6;
    let _e301 = b_6;
    let _e303 = a_11;
    let _e304 = c_8;
    root = ((_e300 * _e301) - (_e303 * _e304));
    let _e307 = root;
    if (_e307 <= 0f) {
        let _e309 = a_11;
        let _e311 = (*span_2);
        return select(_e311, vec2<f32>(1f, 0f), vec2((_e309 < 0f)));
    }
    let _e314 = root;
    root = sqrt(_e314);
    let _e316 = b_6;
    let _e318 = root;
    let _e320 = a_11;
    first_4 = ((-(_e316) - _e318) / _e320);
    let _e322 = b_6;
    let _e324 = root;
    let _e326 = a_11;
    second_1 = ((-(_e322) + _e324) / _e326);
    let _e328 = first_4;
    let _e329 = second_1;
    lo_1 = min(_e328, _e329);
    let _e331 = first_4;
    let _e332 = second_1;
    hi_1 = max(_e331, _e332);
    let _e334 = a_11;
    if (_e334 < 0f) {
        let _e336 = start;
        let _e337 = along_3;
        let _e339 = lo_1;
        let _e340 = hi_1;
        if ((_e336 + ((_e337 * 0.5f) * (_e339 + _e340))) > 0f) {
            let _e346 = (*span_2)[0u];
            let _e347 = lo_1;
            let _e350 = (*span_2)[1u];
            let _e351 = hi_1;
            local_29 = vec2<f32>(max(_e346, _e347), min(_e350, _e351));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e354 = local_29;
        return _e354;
    }
    let _e355 = along_3;
    if (_e355 > 0f) {
        let _e358 = (*span_2)[0u];
        let _e359 = hi_1;
        let _e362 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e358, _e359), _e362);
    } else {
        let _e365 = (*span_2)[0u];
        let _e367 = (*span_2)[1u];
        let _e368 = lo_1;
        local_30 = vec2<f32>(_e365, min(_e367, _e368));
    }
    let _e371 = local_30;
    return _e371;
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
    var param_155: i32;
    var entry_1: vec2<f32>;
    var local_33: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_34: i32;
    var param_156: i32;
    var source_1: vec4<f32>;
    var param_157: i32;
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
    var param_158: i32;
    var intensity_1: vec4<f32>;
    var param_159: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_36: vec4<f32>;
    var param_160: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_161: i32;
    var param_162: vec2<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_167: i32;
    var param_168: i32;
    var nearest: vec2<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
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
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: f32;
    var angle_3: f32;
    var local_42: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_43: f32;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var local_44: f32;
    var open: bool;
    var local_45: f32;
    var param_181: vec3<f32>;
    var param_182: i32;
    var local_46: f32;
    var param_183: vec3<f32>;
    var param_184: i32;
    var param_185: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_47: f32;
    var local_48: f32;
    var after: f32;
    var local_49: f32;
    var thicker: f32;
    var local_50: f32;
    var param_186: f32;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: f32;
    var param_190: f32;
    var local_51: f32;
    var indexable: array<f32, 5>;
    var param_191: i32;
    var param_192: f32;
    var param_193: f32;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var phi_4550_: bool;
    var phi_4785_: bool;
    var phi_5291_: bool;

    let _e394 = unnamed.localLights[1i];
    grid_1 = _e394;
    let _e397 = unnamed.localLights[2i];
    slices_1 = _e397;
    let _e401 = unnamed_1.fogData[3i][2u];
    g_5 = _e401;
    let _e405 = unnamed_1.fogData[3i][1u];
    k_4 = _e405;
    let _e407 = (*eye_6)[1u];
    let _e411 = unnamed_1.fogData[3i][0u];
    low_3 = (_e407 - _e411);
    let _e413 = low_3;
    if (_e413 > 0f) {
        let _e415 = k_4;
        let _e417 = low_3;
        let _e421 = k_4;
        local_31 = ((1f - exp((-(_e415) * _e417))) / _e421);
    } else {
        let _e423 = low_3;
        local_31 = _e423;
    }
    let _e424 = local_31;
    below_1 = _e424;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e428 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e428) / 2i)), 8i, 40i);
    let _e436 = unnamed.localLights[0i][0u];
    few = (_e436 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e438 = slice_1;
        let _e439 = few;
        if _e439 {
            local_32 = 1i;
        } else {
            let _e441 = grid_1[2u];
            local_32 = i32(_e441);
        }
        let _e443 = local_32;
        if (_e438 < _e443) {
            first_5 = 0i;
            let _e448 = unnamed.localLights[0i][0u];
            count_3 = i32(_e448);
            let _e450 = few;
            if !(_e450) {
                let _e452 = slice_1;
                let _e453 = (_e452 > 0i);
                phi_4550_ = _e453;
                if _e453 {
                    let _e455 = slices_1[0u];
                    let _e456 = slice_1;
                    let _e459 = slices_1[1u];
                    let _e463 = (*limit_3);
                    phi_4550_ = ((_e455 * exp((f32(_e456) / _e459))) > _e463);
                }
                let _e466 = phi_4550_;
                if _e466 {
                    break;
                }
                let _e467 = slice_1;
                let _e469 = grid_1[1u];
                let _e473 = (*tile_3)[1u];
                let _e476 = grid_1[0u];
                let _e480 = (*tile_3)[0u];
                cluster_1 = ((((_e467 * i32(_e469)) + _e473) * i32(_e476)) + _e480);
                let _e483 = grid_1[3u];
                let _e485 = cluster_1;
                param_155 = (i32(_e483) + (_e485 / 2i));
                let _e488 = lightTexel_u0028_i1_u003b((&param_155));
                ranges_1 = _e488;
                let _e489 = cluster_1;
                if ((_e489 & 1i) == 0i) {
                    let _e492 = ranges_1;
                    local_33 = _e492.xy;
                } else {
                    let _e494 = ranges_1;
                    local_33 = _e494.zw;
                }
                let _e496 = local_33;
                entry_1 = _e496;
                let _e498 = entry_1[0u];
                first_5 = i32(_e498);
                let _e501 = entry_1[1u];
                count_3 = i32(_e501);
            }
            m = 0i;
            loop {
                let _e503 = m;
                let _e504 = count_3;
                if (_e503 < _e504) {
                    let _e506 = first_5;
                    let _e507 = m;
                    item_1 = (_e506 + _e507);
                    let _e509 = few;
                    if _e509 {
                        let _e510 = item_1;
                        local_34 = _e510;
                    } else {
                        let _e512 = slices_1[2u];
                        let _e514 = item_1;
                        param_156 = (i32(_e512) + (_e514 / 4i));
                        let _e517 = lightTexel_u0028_i1_u003b((&param_156));
                        let _e518 = item_1;
                        let _e519 = (_e518 & 3i);
                        local_34 = i32(select(select(select(_e517[0i], _e517[1i], (1i == _e519)), _e517[2i], (2i == _e519)), _e517[3i], (3i == _e519)));
                    }
                    let _e535 = local_34;
                    i_7 = _e535;
                    let _e536 = i_7;
                    param_157 = (4i * _e536);
                    let _e538 = lightTexel_u0028_i1_u003b((&param_157));
                    source_1 = _e538;
                    let _e539 = (*eye_6);
                    let _e540 = source_1;
                    from_5 = (_e539 - _e540.xyz);
                    let _e543 = from_5;
                    let _e544 = (*ray_13);
                    middle = -(dot(_e543, _e544));
                    let _e548 = source_1[3u];
                    let _e550 = source_1[3u];
                    r2_2 = (_e548 * _e550);
                    let _e552 = from_5;
                    let _e553 = from_5;
                    let _e555 = middle;
                    let _e556 = middle;
                    near2_ = max((dot(_e552, _e553) - (_e555 * _e556)), 0f);
                    let _e560 = near2_;
                    let _e561 = r2_2;
                    if (_e560 >= _e561) {
                        continue;
                    }
                    let _e563 = r2_2;
                    let _e564 = near2_;
                    reach_1 = sqrt((_e563 - _e564));
                    let _e567 = middle;
                    let _e568 = reach_1;
                    let _e571 = middle;
                    let _e572 = reach_1;
                    let _e574 = (*limit_3);
                    span_3 = vec2<f32>(max((_e567 - _e568), 0f), min((_e571 + _e572), _e574));
                    let _e578 = span_3[1u];
                    let _e580 = span_3[0u];
                    if (_e578 <= _e580) {
                        continue;
                    }
                    let _e582 = few;
                    if !(_e582) {
                        let _e585 = span_3[0u];
                        let _e587 = span_3[1u];
                        enter = mix(_e585, _e587, 0.001f);
                        let _e589 = enter;
                        let _e591 = slices_1[0u];
                        if (_e589 <= _e591) {
                            local_35 = 0i;
                        } else {
                            let _e593 = enter;
                            let _e595 = slices_1[0u];
                            let _e599 = slices_1[1u];
                            local_35 = i32(floor((log((_e593 / _e595)) * _e599)));
                        }
                        let _e603 = local_35;
                        home = _e603;
                        let _e604 = home;
                        let _e605 = slice_1;
                        if (_e604 != _e605) {
                            continue;
                        }
                    }
                    let _e607 = i_7;
                    param_158 = ((4i * _e607) + 3i);
                    let _e610 = lightTexel_u0028_i1_u003b((&param_158));
                    settings_1 = _e610;
                    let _e611 = i_7;
                    param_159 = ((4i * _e611) + 1i);
                    let _e614 = lightTexel_u0028_i1_u003b((&param_159));
                    intensity_1 = _e614;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e616 = settings_1[2u];
                    if (_e616 <= 0f) {
                        continue;
                    }
                    let _e619 = intensity_1[3u];
                    spot = (_e619 > 0.5f);
                    let _e622 = grid_1[3u];
                    let _e624 = i_7;
                    let _e628 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e622) + (3i * (_e624 - i32(_e628))));
                    let _e634 = intensity_1[3u];
                    if (abs((_e634 - 0.5f)) > 1f) {
                        let _e638 = moreAt;
                        param_160 = _e638;
                        let _e639 = lightTexel_u0028_i1_u003b((&param_160));
                        local_36 = _e639;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e640 = local_36;
                    more_2 = _e640;
                    let _e642 = more_2[1u];
                    own = _e642;
                    let _e643 = spot;
                    phi_4785_ = _e643;
                    if _e643 {
                        let _e645 = more_2[2u];
                        phi_4785_ = (_e645 > 0f);
                    }
                    let _e648 = phi_4785_;
                    area = _e648;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e649 = spot;
                    if _e649 {
                        let _e650 = i_7;
                        param_161 = ((4i * _e650) + 2i);
                        let _e653 = lightTexel_u0028_i1_u003b((&param_161));
                        cone_1 = _e653;
                        let _e655 = cone_1[3u];
                        if (_e655 > 0f) {
                            let _e657 = span_3;
                            param_162 = _e657;
                            let _e658 = from_5;
                            param_163 = _e658;
                            let _e659 = (*ray_13);
                            param_164 = _e659;
                            let _e660 = cone_1;
                            param_165 = _e660.xyz;
                            let _e663 = cone_1[3u];
                            param_166 = _e663;
                            let _e664 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
                            span_3 = _e664;
                        }
                        let _e666 = span_3[1u];
                        let _e668 = span_3[0u];
                        if (_e666 <= _e668) {
                            continue;
                        }
                    }
                    let _e670 = near2_;
                    h_3 = max(sqrt(_e670), 0.1f);
                    shift = 0f;
                    let _e673 = area;
                    if _e673 {
                        let _e674 = cone_1;
                        let _e676 = (*ray_13);
                        along_4 = dot(_e674.xyz, _e676);
                        let _e678 = cone_1;
                        let _e680 = from_5;
                        plane = -(dot(_e678.xyz, _e680));
                        let _e683 = along_4;
                        if (abs(_e683) < 0.00001f) {
                            let _e686 = plane;
                            if (_e686 > 0f) {
                                continue;
                            }
                        } else {
                            let _e688 = along_4;
                            if (_e688 > 0f) {
                                let _e691 = span_3[0u];
                                let _e692 = plane;
                                let _e693 = along_4;
                                span_3[0u] = max(_e691, (_e692 / _e693));
                            } else {
                                let _e698 = span_3[1u];
                                let _e699 = plane;
                                let _e700 = along_4;
                                span_3[1u] = min(_e698, (_e699 / _e700));
                            }
                        }
                        let _e705 = span_3[1u];
                        let _e707 = span_3[0u];
                        if (_e705 <= _e707) {
                            continue;
                        }
                        let _e709 = moreAt;
                        param_167 = (_e709 + 1i);
                        let _e711 = lightTexel_u0028_i1_u003b((&param_167));
                        side_5 = _e711.xyz;
                        let _e713 = moreAt;
                        param_168 = (_e713 + 2i);
                        let _e715 = lightTexel_u0028_i1_u003b((&param_168));
                        rise_3 = _e715.xyz;
                        let _e717 = from_5;
                        param_169 = _e717;
                        let _e718 = (*ray_13);
                        param_170 = _e718;
                        let _e719 = side_5;
                        param_171 = _e719;
                        let _e720 = rise_3;
                        param_172 = _e720;
                        let _e721 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_169), (&param_170), (&param_171), (&param_172));
                        nearest = _e721;
                        let _e723 = nearest[0u];
                        let _e724 = middle;
                        shift = (_e723 - _e724);
                        let _e727 = nearest[0u];
                        middle = _e727;
                        let _e729 = nearest[1u];
                        let _e730 = side_5;
                        let _e732 = rise_3;
                        h_3 = max(max(_e729, min(length(_e730), length(_e732))), 0.1f);
                    }
                    let _e738 = span_3[0u];
                    let _e739 = middle;
                    let _e741 = h_3;
                    a_12 = atan(((_e738 - _e739) / _e741));
                    let _e745 = span_3[1u];
                    let _e746 = middle;
                    let _e748 = h_3;
                    b_7 = atan(((_e745 - _e746) / _e748));
                    let _e751 = a_12;
                    let _e752 = b_7;
                    center_1 = tan((0.5f * (_e751 + _e752)));
                    let _e756 = b_7;
                    let _e757 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e756 - _e757))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e765 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e765 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e768 = smoothTaps;
                    if (_e768 > 5i) {
                        let _e771 = span_3[0u];
                        let _e772 = middle;
                        let _e774 = h_3;
                        nearest_1 = asinh(((_e771 - _e772) / _e774));
                        let _e778 = span_3[1u];
                        let _e779 = middle;
                        let _e781 = h_3;
                        let _e784 = nearest_1;
                        reaches = (asinh(((_e778 - _e779) / _e781)) - _e784);
                    }
                    let _e787 = settings_1[1u];
                    if (_e787 > 0.5f) {
                        let _e789 = smoothTaps;
                        let _e790 = taps;
                        local_37 = (_e789 + _e790);
                    } else {
                        let _e792 = smoothTaps;
                        local_37 = _e792;
                    }
                    let _e793 = local_37;
                    last_1 = _e793;
                    n_5 = 0i;
                    loop {
                        let _e794 = n_5;
                        let _e795 = last_1;
                        if (_e794 < _e795) {
                            let _e797 = n_5;
                            if (_e797 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e799 = n_5;
                                if (_e799 == 0i) {
                                    let _e802 = sides[1u];
                                    local_39 = -(_e802);
                                } else {
                                    let _e804 = n_5;
                                    if (_e804 == 1i) {
                                        let _e807 = sides[0u];
                                        local_40 = -(_e807);
                                    } else {
                                        let _e809 = n_5;
                                        if (_e809 == 3i) {
                                            let _e812 = sides[0u];
                                            local_41 = _e812;
                                        } else {
                                            let _e814 = sides[1u];
                                            local_41 = _e814;
                                        }
                                        let _e815 = local_41;
                                        local_40 = _e815;
                                    }
                                    let _e816 = local_40;
                                    local_39 = _e816;
                                }
                                let _e817 = local_39;
                                local_38 = _e817;
                            }
                            let _e818 = local_38;
                            place_1 = _e818;
                            let _e819 = n_5;
                            let _e820 = smoothTaps;
                            if (_e819 >= _e820) {
                                let _e822 = b_7;
                                let _e823 = a_12;
                                let _e825 = n_5;
                                let _e826 = smoothTaps;
                                let _e829 = (*offset_2);
                                let _e831 = taps;
                                place_1 = tan(((_e822 - _e823) * (((f32((_e825 - _e826)) + _e829) / f32(_e831)) - 0.5f)));
                            }
                            let _e837 = h_3;
                            let _e838 = center_1;
                            let _e839 = place_1;
                            let _e842 = center_1;
                            let _e843 = place_1;
                            x_3 = ((_e837 * (_e838 + _e839)) / (1f - (_e842 * _e843)));
                            let _e847 = smoothTaps;
                            let _e849 = n_5;
                            let _e850 = smoothTaps;
                            if ((_e847 > 5i) && (_e849 < _e850)) {
                                let _e853 = h_3;
                                let _e854 = nearest_1;
                                let _e855 = reaches;
                                let _e856 = n_5;
                                let _e858 = (*offset_2);
                                let _e861 = smoothTaps;
                                x_3 = (_e853 * sinh((_e854 + ((_e855 * (f32(_e856) + _e858)) / f32(_e861)))));
                            }
                            let _e867 = middle;
                            let _e868 = x_3;
                            t_6 = (_e867 + _e868);
                            let _e870 = x_3;
                            let _e871 = shift;
                            y_4 = (_e870 + _e871);
                            let _e873 = near2_;
                            let _e874 = y_4;
                            let _e875 = y_4;
                            d2_3 = max((_e873 + (_e874 * _e875)), 0.00000001f);
                            let _e879 = d2_3;
                            let _e880 = r2_2;
                            ratio_2 = min((_e879 / _e880), 1f);
                            let _e883 = y_4;
                            let _e885 = d2_3;
                            cosine_1 = (-(_e883) * inverseSqrt(_e885));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e888 = (*eye_6);
                            let _e889 = (*ray_13);
                            let _e890 = t_6;
                            p_20 = (_e888 + (_e889 * _e890));
                            let _e893 = ratio_2;
                            let _e894 = ratio_2;
                            let _e897 = ratio_2;
                            let _e898 = ratio_2;
                            let _e902 = h_3;
                            let _e903 = h_3;
                            let _e905 = x_3;
                            let _e906 = x_3;
                            let _e910 = h_3;
                            let _e911 = d2_3;
                            light_2 = ((((1f - (_e893 * _e894)) * (1f - (_e897 * _e898))) * ((_e902 * _e903) + (_e905 * _e906))) / (_e910 * max(_e911, 0.01f)));
                            let _e915 = own;
                            if (_e915 != 0f) {
                                let _e917 = d2_3;
                                let _e919 = own;
                                let _e921 = light_2;
                                light_2 = (_e921 * pow(max(_e917, 0.0001f), _e919));
                            }
                            let _e923 = area;
                            if _e923 {
                                let _e924 = p_20;
                                let _e925 = source_1;
                                param_173 = (_e924 - _e925.xyz);
                                let _e928 = cone_1;
                                param_174 = _e928.xyz;
                                let _e930 = side_5;
                                param_175 = _e930;
                                let _e931 = rise_3;
                                param_176 = _e931;
                                let _e933 = more_2[2u];
                                param_177 = _e933;
                                let _e934 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_173), (&param_174), (&param_175), (&param_176), (&param_177));
                                glow_2 = _e934;
                                let _e935 = d2_3;
                                let _e938 = glow_2[3u];
                                let _e940 = light_2;
                                light_2 = (_e940 * (max(_e935, 0.01f) * _e938));
                            } else {
                                let _e942 = spot;
                                if _e942 {
                                    let _e943 = cone_1;
                                    let _e945 = p_20;
                                    let _e946 = source_1;
                                    let _e950 = d2_3;
                                    angle_3 = (dot(_e943.xyz, (_e945 - _e946.xyz)) * inverseSqrt(_e950));
                                    let _e954 = settings_1[0u];
                                    let _e956 = cone_1[3u];
                                    if (_e954 > _e956) {
                                        let _e959 = cone_1[3u];
                                        let _e961 = settings_1[0u];
                                        let _e962 = angle_3;
                                        local_42 = smoothstep(_e959, _e961, _e962);
                                    } else {
                                        let _e965 = cone_1[3u];
                                        let _e966 = angle_3;
                                        local_42 = step(_e965, _e966);
                                    }
                                    let _e968 = local_42;
                                    let _e969 = light_2;
                                    light_2 = (_e969 * _e968);
                                }
                            }
                            let _e972 = p_20[1u];
                            let _e976 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e972 - _e976);
                            let _e978 = k_4;
                            let _e980 = high_3;
                            thin = exp((-(_e978) * max(_e980, 0f)));
                            let _e987 = unnamed_1.fogData[2i][3u];
                            let _e988 = thin;
                            fog = (_e987 * _e988);
                            let _e990 = high_3;
                            let _e991 = low_3;
                            let _e994 = k_4;
                            if ((abs((_e990 - _e991)) * _e994) < 0.01f) {
                                let _e997 = (*eye_6);
                                param_178 = _e997;
                                let _e998 = (*ray_13);
                                param_179 = _e998;
                                let _e999 = t_6;
                                param_180 = _e999;
                                let _e1000 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
                                local_43 = _e1000;
                            } else {
                                let _e1004 = unnamed_1.fogData[2i][3u];
                                let _e1005 = high_3;
                                if (_e1005 > 0f) {
                                    let _e1007 = thin;
                                    let _e1009 = k_4;
                                    local_44 = ((1f - _e1007) / _e1009);
                                } else {
                                    let _e1011 = high_3;
                                    local_44 = _e1011;
                                }
                                let _e1012 = local_44;
                                let _e1013 = below_1;
                                let _e1017 = (*ray_13)[1u];
                                local_43 = ((_e1004 * (_e1012 - _e1013)) / _e1017);
                            }
                            let _e1019 = local_43;
                            depth_3 = _e1019;
                            let _e1020 = t_6;
                            let _e1022 = (*cover_2)[0u];
                            let _e1023 = (_e1020 < _e1022);
                            phi_5291_ = _e1023;
                            if !(_e1023) {
                                let _e1025 = t_6;
                                let _e1027 = (*cover_2)[1u];
                                phi_5291_ = (_e1025 > _e1027);
                            }
                            let _e1030 = phi_5291_;
                            open = _e1030;
                            let _e1031 = (*rainHaze);
                            if (_e1031 > 0f) {
                                let _e1033 = open;
                                if _e1033 {
                                    let _e1034 = (*rainHaze);
                                    local_45 = _e1034;
                                } else {
                                    let _e1035 = (*rainHaze);
                                    let _e1036 = p_20;
                                    param_181 = _e1036;
                                    param_182 = 0i;
                                    let _e1037 = airCover_u0028_vf3_u003b_i1_u003b((&param_181), (&param_182));
                                    local_45 = (_e1035 * (1f - _e1037));
                                }
                                let _e1040 = local_45;
                                let _e1041 = fog;
                                fog = (_e1041 + _e1040);
                            }
                            let _e1043 = (*snowHaze);
                            if (_e1043 > 0f) {
                                let _e1045 = open;
                                if _e1045 {
                                    let _e1046 = (*snowHaze);
                                    local_46 = _e1046;
                                } else {
                                    let _e1047 = (*snowHaze);
                                    let _e1048 = p_20;
                                    param_183 = _e1048;
                                    param_184 = 1i;
                                    let _e1049 = airCover_u0028_vf3_u003b_i1_u003b((&param_183), (&param_184));
                                    local_46 = (_e1047 * (1f - _e1049));
                                }
                                let _e1052 = local_46;
                                let _e1053 = fog;
                                fog = (_e1053 + _e1052);
                            }
                            let _e1055 = p_20;
                            param_185 = _e1055;
                            let _e1056 = mistDensity_u0028_vf3_u003b((&param_185));
                            let _e1057 = fog;
                            fog = (_e1057 + _e1056);
                            let _e1059 = t_6;
                            let _e1061 = (*limit_3);
                            eighth = clamp(((8f * _e1059) / _e1061), 0f, 7.999f);
                            let _e1064 = eighth;
                            part_2 = i32(_e1064);
                            let _e1066 = part_2;
                            if (_e1066 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1068 = part_2;
                                if (_e1068 <= 4i) {
                                    let _e1070 = part_2;
                                    let _e1073 = (*early)[(_e1070 - 1i)];
                                    local_48 = _e1073;
                                } else {
                                    let _e1074 = part_2;
                                    let _e1077 = (*late)[(_e1074 - 5i)];
                                    local_48 = _e1077;
                                }
                                let _e1078 = local_48;
                                local_47 = _e1078;
                            }
                            let _e1079 = local_47;
                            before_1 = _e1079;
                            let _e1080 = part_2;
                            if (_e1080 < 4i) {
                                let _e1082 = part_2;
                                let _e1084 = (*early)[_e1082];
                                local_49 = _e1084;
                            } else {
                                let _e1085 = part_2;
                                let _e1088 = (*late)[(_e1085 - 4i)];
                                local_49 = _e1088;
                            }
                            let _e1089 = local_49;
                            after = _e1089;
                            let _e1090 = before_1;
                            let _e1091 = after;
                            let _e1092 = eighth;
                            thicker = mix(_e1090, _e1091, fract(_e1092));
                            let _e1095 = fog;
                            let _e1096 = depth_3;
                            let _e1098 = thicker;
                            let _e1102 = area;
                            if _e1102 {
                                let _e1103 = g_5;
                                param_186 = _e1103;
                                let _e1104 = (*ray_13);
                                param_187 = _e1104;
                                let _e1105 = glow_2;
                                param_188 = _e1105.xyz;
                                let _e1107 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188));
                                local_50 = _e1107;
                            } else {
                                let _e1108 = g_5;
                                param_189 = _e1108;
                                let _e1109 = cosine_1;
                                param_190 = _e1109;
                                let _e1110 = phase_u0028_f1_u003b_f1_u003b((&param_189), (&param_190));
                                local_50 = _e1110;
                            }
                            let _e1111 = local_50;
                            let _e1113 = light_2;
                            light_2 = (_e1113 * ((_e1095 * exp((-(_e1096) - _e1098))) * _e1111));
                            let _e1115 = n_5;
                            let _e1116 = smoothTaps;
                            if (_e1115 < _e1116) {
                                let _e1118 = smoothTaps;
                                if (_e1118 > 5i) {
                                    let _e1120 = light_2;
                                    let _e1122 = h_3;
                                    let _e1124 = h_3;
                                    let _e1125 = h_3;
                                    let _e1127 = x_3;
                                    let _e1128 = x_3;
                                    let _e1133 = reaches;
                                    let _e1135 = smoothTaps;
                                    let _e1137 = b_7;
                                    let _e1138 = a_12;
                                    local_51 = (((((2f * _e1120) * _e1122) * inverseSqrt(((_e1124 * _e1125) + (_e1127 * _e1128)))) * _e1133) / (f32(_e1135) * (_e1137 - _e1138)));
                                } else {
                                    let _e1142 = n_5;
                                    indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                    let _e1144 = indexable[_e1142];
                                    let _e1145 = light_2;
                                    local_51 = (_e1144 * _e1145);
                                }
                                let _e1147 = local_51;
                                let _e1148 = total;
                                total = (_e1148 + _e1147);
                            } else {
                                let _e1150 = light_2;
                                if (_e1150 > 0f) {
                                    let _e1152 = light_2;
                                    let _e1153 = whole;
                                    whole = (_e1153 + _e1152);
                                    let _e1155 = light_2;
                                    let _e1156 = i_7;
                                    param_191 = _e1156;
                                    let _e1158 = settings_1[1u];
                                    param_192 = _e1158;
                                    let _e1160 = intensity_1[3u];
                                    param_193 = _e1160;
                                    let _e1161 = source_1;
                                    param_194 = _e1161.xyz;
                                    let _e1163 = p_20;
                                    param_195 = _e1163;
                                    let _e1164 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
                                    let _e1166 = lit_3;
                                    lit_3 = (_e1166 + (_e1155 * _e1164));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1168 = n_5;
                            n_5 = (_e1168 + 1i);
                        }
                    }
                    let _e1170 = whole;
                    if (_e1170 > 0f) {
                        let _e1172 = lit_3;
                        let _e1173 = whole;
                        let _e1175 = total;
                        total = (_e1175 * (_e1172 / _e1173));
                    }
                    let _e1177 = intensity_1;
                    let _e1180 = settings_1[2u];
                    let _e1182 = total;
                    let _e1185 = b_7;
                    let _e1186 = a_12;
                    let _e1189 = sum_2;
                    sum_2 = (_e1189 + ((((_e1177.xyz * _e1180) * _e1182) * 0.5f) * (_e1185 - _e1186)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1191 = m;
                    m = (_e1191 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1193 = slice_1;
            slice_1 = (_e1193 + 1i);
        }
    }
    let _e1198 = unnamed_1.fogData[4i][1u];
    let _e1201 = unnamed_1.fogData[2i];
    let _e1204 = sum_2;
    return ((_e1201.xyz * _e1198) * _e1204);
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
    var local_52: vec2<f32>;
    var k_5: i32;
    var local_53: vec2<f32>;

    let _e267 = unnamed.rainMap[2i][2u];
    let _e271 = unnamed.rainMap[2i][3u];
    if ((_e267 + _e271) > 0.5f) {
        let _e274 = (*limit_4);
        return vec2<f32>(0f, _e274);
    }
    let _e279 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e279);
    let _e283 = unnamed.weatherData[2i];
    let _e288 = unnamed.weatherData[3i][3u];
    slant_1 = (_e283.xy / vec2(max(_e288, 0.001f)));
    let _e292 = (*limit_4);
    span_4 = vec2<f32>(_e292, 0f);
    i_8 = 0i;
    loop {
        let _e294 = i_8;
        if (_e294 < 8i) {
            let _e296 = i_8;
            let _e297 = count_4;
            if (_e296 >= _e297) {
                break;
            }
            let _e299 = i_8;
            let _e304 = unnamed.weatherData[(4i + (2i * _e299))];
            lo_2 = _e304.xyz;
            let _e306 = i_8;
            let _e311 = unnamed.weatherData[(5i + (2i * _e306))];
            hi_2 = _e311.xyz;
            let _e314 = lo_2[1u];
            let _e316 = (*eye_7)[1u];
            h_4 = (_e314 - _e316);
            let _e318 = h_4;
            edge_3 = (0.081f + (0.03f * _e318));
            let _e322 = (*ray_14)[1u];
            wider = (-0.03f * _e322);
            let _e324 = (*eye_7);
            let _e326 = slant_1;
            let _e327 = h_4;
            q_10 = (_e324.xz - (_e326 * _e327));
            let _e330 = (*ray_14);
            let _e332 = slant_1;
            let _e334 = (*ray_14)[1u];
            turn_1 = (_e330.xz + (_e332 * _e334));
            let _e337 = q_10;
            let _e338 = lo_2;
            let _e340 = (_e337 - _e338.xz);
            let _e341 = hi_2;
            let _e343 = q_10;
            let _e344 = (_e341.xz - _e343);
            let _e350 = edge_3;
            at_11 = (vec4<f32>(_e340.x, _e340.y, _e344.x, _e344.y) + vec4(_e350));
            let _e353 = turn_1;
            let _e354 = turn_1;
            let _e355 = -(_e354);
            let _e361 = wider;
            by = (vec4<f32>(_e353.x, _e353.y, _e355.x, _e355.y) + vec4(_e361));
            let _e364 = (*limit_4);
            part_3 = vec2<f32>(0f, _e364);
            let _e367 = (*ray_14)[1u];
            if (abs(_e367) > 0.000001f) {
                let _e371 = (*ray_14)[1u];
                if (_e371 > 0f) {
                    let _e373 = (*limit_4);
                    let _e374 = h_4;
                    let _e376 = (*ray_14)[1u];
                    local_52 = vec2<f32>(0f, min(_e373, (_e374 / _e376)));
                } else {
                    let _e380 = h_4;
                    let _e382 = (*ray_14)[1u];
                    let _e385 = (*limit_4);
                    local_52 = vec2<f32>(max(0f, (_e380 / _e382)), _e385);
                }
                let _e387 = local_52;
                part_3 = _e387;
            } else {
                let _e388 = h_4;
                if (_e388 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e390 = k_5;
                if (_e390 < 4i) {
                    let _e392 = k_5;
                    let _e394 = by[_e392];
                    if (abs(_e394) > 0.000001f) {
                        let _e397 = k_5;
                        let _e399 = by[_e397];
                        if (_e399 > 0f) {
                            let _e402 = part_3[0u];
                            let _e403 = k_5;
                            let _e405 = at_11[_e403];
                            let _e407 = k_5;
                            let _e409 = by[_e407];
                            let _e413 = part_3[1u];
                            local_53 = vec2<f32>(max(_e402, (-(_e405) / _e409)), _e413);
                        } else {
                            let _e416 = part_3[0u];
                            let _e418 = part_3[1u];
                            let _e419 = k_5;
                            let _e421 = at_11[_e419];
                            let _e423 = k_5;
                            let _e425 = by[_e423];
                            local_53 = vec2<f32>(_e416, min(_e418, (-(_e421) / _e425)));
                        }
                        let _e429 = local_53;
                        part_3 = _e429;
                    } else {
                        let _e430 = k_5;
                        let _e432 = at_11[_e430];
                        if (_e432 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e435 = k_5;
                    k_5 = (_e435 + 1i);
                }
            }
            let _e438 = part_3[1u];
            let _e440 = part_3[0u];
            if (_e438 > _e440) {
                let _e443 = span_4[0u];
                let _e445 = part_3[0u];
                let _e448 = span_4[1u];
                let _e450 = part_3[1u];
                span_4 = vec2<f32>(min(_e443, _e445), max(_e448, _e450));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e453 = i_8;
            i_8 = (_e453 + 1i);
        }
    }
    let _e455 = span_4;
    return _e455;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_54: f32;
    var param_196: f32;
    var param_197: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_55: vec2<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var haze: f32;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: f32;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: f32;
    var param_208: vec2<i32>;
    var param_209: f32;
    var param_210: f32;
    var param_211: vec2<f32>;
    var param_212: vec4<f32>;
    var param_213: vec4<f32>;
    var span_5: vec2<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: f32;
    var param_217: i32;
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
    var param_218: vec3<f32>;
    var param_219: i32;
    var local_60: f32;
    var param_220: vec3<f32>;
    var param_221: i32;
    var param_222: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_223: i32;
    var param_224: vec3<f32>;
    var param_225: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_61: f32;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec4<f32>;
    var param_231: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: f32;
    var param_234: vec2<i32>;
    var param_235: vec3<f32>;
    var param_236: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: f32;
    var param_240: f32;
    var param_241: vec2<i32>;
    var param_242: f32;
    var param_243: f32;
    var param_244: vec2<f32>;
    var param_245: vec4<f32>;
    var param_246: vec4<f32>;
    var phi_5553_: bool;
    var phi_5585_: bool;
    var phi_5603_: bool;
    var phi_5618_: bool;
    var phi_5648_: bool;
    var phi_5656_: bool;
    var phi_5911_: bool;
    var phi_6076_: bool;

    let _e357 = unnamed_1.fogData[0i][3u];
    time_3 = _e357;
    let _e361 = unnamed_1.fogData[3i][2u];
    g_6 = _e361;
    let _e365 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e365);
    let _e370 = unnamed_1.fogData[6i][1u];
    let _e371 = (_e370 > 0f);
    phi_5553_ = _e371;
    if _e371 {
        let _e375 = unnamed_1.fogData[7i][3u];
        phi_5553_ = (_e375 > 0f);
    }
    let _e378 = phi_5553_;
    clouds_2 = _e378;
    let _e379 = (*l_4);
    let _e380 = (*l_4);
    if (dot(_e379, _e380) > 0f) {
        let _e386 = unnamed_1.fogData[4i][0u];
        local_54 = _e386;
    } else {
        local_54 = 0f;
    }
    let _e387 = local_54;
    let _e389 = (*ray_15);
    let _e390 = (*l_4);
    let _e392 = g_6;
    param_196 = _e392;
    param_197 = dot(_e389, _e390);
    let _e393 = phase_u0028_f1_u003b_f1_u003b((&param_196), (&param_197));
    sunPhase = ((3.1415927f * _e387) * _e393);
    let _e395 = sunPhase;
    let _e396 = (_e395 > 0f);
    phi_5585_ = _e396;
    if _e396 {
        let _e399 = unnamed_1.fogData[48i];
        phi_5585_ = any((_e399.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e404 = phi_5585_;
    sunlit = _e404;
    let _e408 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e408);
    let _e413 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e413);
    let _e418 = unnamed_1.fogData[4i][1u];
    let _e419 = (_e418 > 0f);
    phi_5603_ = _e419;
    if _e419 {
        let _e423 = unnamed.localLights[0i][0u];
        phi_5603_ = (_e423 > 0.5f);
    }
    let _e426 = phi_5603_;
    lamps = _e426;
    let _e427 = lamps;
    phi_5618_ = _e427;
    if _e427 {
        let _e431 = unnamed_1.fogData[2i][3u];
        let _e432 = rainHaze_1;
        let _e434 = snowHaze_1;
        let _e439 = unnamed_1.fogData[54i][2u];
        phi_5618_ = ((((_e431 + _e432) + _e434) + _e439) > 0f);
    }
    let _e443 = phi_5618_;
    halos = _e443;
    let _e444 = rainHaze_1;
    let _e445 = snowHaze_1;
    if ((_e444 + _e445) > 0f) {
        let _e448 = (*eye_8);
        param_198 = _e448;
        let _e449 = (*ray_15);
        param_199 = _e449;
        let _e450 = (*limit_5);
        param_200 = _e450;
        let _e451 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_198), (&param_199), (&param_200));
        local_55 = _e451;
    } else {
        let _e452 = (*limit_5);
        local_55 = vec2<f32>(_e452, 0f);
    }
    let _e454 = local_55;
    cover_3 = _e454;
    let _e455 = sunlit;
    let _e457 = volumes_1;
    let _e459 = (!(_e455) && (_e457 == 0i));
    phi_5648_ = _e459;
    if _e459 {
        let _e463 = unnamed_1.fogData[54i][2u];
        phi_5648_ = (_e463 <= 0f);
    }
    let _e466 = phi_5648_;
    phi_5656_ = _e466;
    if _e466 {
        let _e468 = cover_3[1u];
        let _e470 = cover_3[0u];
        phi_5656_ = (_e468 <= _e470);
    }
    let _e473 = phi_5656_;
    if _e473 {
        let _e474 = rainHaze_1;
        let _e475 = snowHaze_1;
        haze = (_e474 + _e475);
        let _e477 = (*eye_8);
        param_201 = _e477;
        let _e478 = (*ray_15);
        param_202 = _e478;
        let _e479 = (*limit_5);
        param_203 = _e479;
        let _e480 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_201), (&param_202), (&param_203));
        let _e482 = haze;
        let _e483 = (*limit_5);
        (*transmittance) = exp((-(_e480) - (_e482 * _e483)));
        let _e489 = unnamed_1.fogData[2i];
        let _e493 = unnamed_1.fogData[5i];
        let _e496 = (*transmittance);
        (*scattered_1) = ((_e489.xyz * _e493.xyz) * (1f - _e496));
        let _e499 = halos;
        if _e499 {
            let _e500 = haze;
            let _e501 = (*limit_5);
            let _e504 = haze;
            let _e505 = (*limit_5);
            let _e508 = (*eye_8);
            param_204 = _e508;
            let _e509 = (*ray_15);
            param_205 = _e509;
            let _e510 = (*limit_5);
            param_206 = _e510;
            let _e511 = (*offset_3);
            param_207 = _e511;
            let _e512 = (*tile_4);
            param_208 = _e512;
            let _e513 = rainHaze_1;
            param_209 = _e513;
            let _e514 = snowHaze_1;
            param_210 = _e514;
            let _e515 = cover_3;
            param_211 = _e515;
            param_212 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e500 * _e501));
            param_213 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e504 * _e505));
            let _e516 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212), (&param_213));
            let _e517 = (*scattered_1);
            (*scattered_1) = (_e517 + _e516);
        }
        return;
    }
    let _e519 = (*eye_8);
    param_214 = _e519;
    let _e520 = (*ray_15);
    param_215 = _e520;
    let _e521 = (*limit_5);
    param_216 = _e521;
    let _e522 = volumes_1;
    param_217 = _e522;
    let _e523 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_214), (&param_215), (&param_216), (&param_217));
    span_5 = _e523;
    let _e524 = (*limit_5);
    let _e525 = (*steps_1);
    even_1 = (_e524 / f32(_e525));
    let _e529 = span_5[1u];
    let _e531 = span_5[0u];
    crossed = max((_e529 - _e531), 0f);
    let _e534 = crossed;
    let _e535 = (*limit_5);
    let _e539 = crossed;
    let _e541 = crossed;
    let _e542 = even_1;
    extra = (((0.5f * (1f - (_e534 / _e535))) * _e539) / (_e541 + _e542));
    let _e545 = extra;
    let _e547 = (*limit_5);
    sparse = ((1f - _e545) / _e547);
    let _e549 = crossed;
    if (_e549 > 0f) {
        let _e551 = sparse;
        let _e552 = extra;
        let _e553 = crossed;
        local_56 = (_e551 + (_e552 / _e553));
    } else {
        let _e556 = sparse;
        local_56 = _e556;
    }
    let _e557 = local_56;
    dense = _e557;
    let _e558 = crossed;
    if (_e558 > 0f) {
        let _e561 = span_5[0u];
        let _e562 = sparse;
        local_57 = (_e561 * _e562);
    } else {
        local_57 = 2f;
    }
    let _e564 = local_57;
    enter_1 = _e564;
    let _e565 = enter_1;
    let _e566 = crossed;
    let _e567 = dense;
    leave = (_e565 + (_e566 * _e567));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e570 = k_6;
        if (_e570 < 256i) {
            let _e572 = k_6;
            let _e573 = (*steps_1);
            if (_e572 >= _e573) {
                break;
            }
            let _e575 = k_6;
            let _e577 = (*offset_3);
            let _e579 = (*steps_1);
            share_3 = ((f32(_e575) + _e577) / f32(_e579));
            let _e582 = share_3;
            let _e583 = sparse;
            t_7 = (_e582 / _e583);
            let _e585 = even_1;
            dt_1 = _e585;
            let _e586 = extra;
            if (_e586 > 0f) {
                let _e588 = share_3;
                let _e589 = enter_1;
                let _e591 = share_3;
                let _e592 = leave;
                within = ((_e588 >= _e589) && (_e591 < _e592));
                let _e595 = share_3;
                let _e596 = enter_1;
                if (_e595 >= _e596) {
                    let _e598 = within;
                    if _e598 {
                        let _e600 = span_5[0u];
                        let _e601 = share_3;
                        let _e602 = enter_1;
                        let _e604 = dense;
                        local_58 = (_e600 + ((_e601 - _e602) / _e604));
                    } else {
                        let _e608 = span_5[1u];
                        let _e609 = share_3;
                        let _e610 = leave;
                        let _e612 = sparse;
                        local_58 = (_e608 + ((_e609 - _e610) / _e612));
                    }
                    let _e615 = local_58;
                    t_7 = _e615;
                }
                let _e616 = (*steps_1);
                let _e618 = within;
                let _e619 = dense;
                let _e620 = sparse;
                dt_1 = (1f / (f32(_e616) * select(_e620, _e619, _e618)));
            }
            let _e624 = (*eye_8);
            let _e625 = (*ray_15);
            let _e626 = t_7;
            p_21 = (_e624 + (_e625 * _e626));
            let _e632 = unnamed_1.fogData[2i][3u];
            let _e636 = unnamed_1.fogData[3i][1u];
            let _e639 = p_21[1u];
            let _e643 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e632 * exp((-(_e636) * max((_e639 - _e643), 0f))));
            let _e649 = fog_1;
            base = _e649;
            let _e650 = t_7;
            let _e652 = cover_3[0u];
            let _e653 = (_e650 < _e652);
            phi_5911_ = _e653;
            if !(_e653) {
                let _e655 = t_7;
                let _e657 = cover_3[1u];
                phi_5911_ = (_e655 > _e657);
            }
            let _e660 = phi_5911_;
            open_1 = _e660;
            let _e661 = rainHaze_1;
            if (_e661 > 0f) {
                let _e663 = open_1;
                if _e663 {
                    let _e664 = rainHaze_1;
                    local_59 = _e664;
                } else {
                    let _e665 = rainHaze_1;
                    let _e666 = p_21;
                    param_218 = _e666;
                    param_219 = 0i;
                    let _e667 = airCover_u0028_vf3_u003b_i1_u003b((&param_218), (&param_219));
                    local_59 = (_e665 * (1f - _e667));
                }
                let _e670 = local_59;
                let _e671 = fog_1;
                fog_1 = (_e671 + _e670);
            }
            let _e673 = snowHaze_1;
            if (_e673 > 0f) {
                let _e675 = open_1;
                if _e675 {
                    let _e676 = snowHaze_1;
                    local_60 = _e676;
                } else {
                    let _e677 = snowHaze_1;
                    let _e678 = p_21;
                    param_220 = _e678;
                    param_221 = 1i;
                    let _e679 = airCover_u0028_vf3_u003b_i1_u003b((&param_220), (&param_221));
                    local_60 = (_e677 * (1f - _e679));
                }
                let _e682 = local_60;
                let _e683 = fog_1;
                fog_1 = (_e683 + _e682);
            }
            let _e685 = p_21;
            param_222 = _e685;
            let _e686 = mistDensity_u0028_vf3_u003b((&param_222));
            let _e687 = fog_1;
            fog_1 = (_e687 + _e686);
            let _e689 = fog_1;
            extinction = _e689;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e690 = v_5;
                if (_e690 < 8i) {
                    let _e692 = v_5;
                    let _e693 = volumes_1;
                    if (_e692 >= _e693) {
                        break;
                    }
                    let _e695 = v_5;
                    param_223 = _e695;
                    let _e696 = p_21;
                    param_224 = _e696;
                    let _e697 = time_3;
                    param_225 = _e697;
                    let _e698 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_223), (&param_224), (&param_225));
                    density_4 = _e698;
                    let _e699 = density_4;
                    if (_e699 <= 0f) {
                        continue;
                    }
                    let _e701 = v_5;
                    let _e707 = unnamed_1.fogData[((8i + (5i * _e701)) + 1i)];
                    material = _e707;
                    let _e708 = density_4;
                    let _e709 = extinction;
                    extinction = (_e709 + _e708);
                    let _e711 = material;
                    let _e713 = density_4;
                    let _e715 = smoke;
                    smoke = (_e715 + (_e711.xyz * _e713));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e717 = v_5;
                    v_5 = (_e717 + 1i);
                }
            }
            let _e719 = extinction;
            if (_e719 <= 0.0000001f) {
                continue;
            }
            let _e721 = sunlit;
            if _e721 {
                let _e722 = p_21;
                param_226 = _e722;
                let _e723 = sunShadow_u0028_vf3_u003b((&param_226));
                local_61 = _e723;
            } else {
                local_61 = 0f;
            }
            let _e724 = local_61;
            sun_2 = _e724;
            let _e725 = sun_2;
            if (_e725 > 0f) {
                let _e727 = p_21;
                param_227 = _e727;
                let _e728 = smokeSun_u0028_vf3_u003b((&param_227));
                let _e729 = sun_2;
                sun_2 = (_e729 * _e728);
            }
            let _e731 = clouds_2;
            let _e732 = sun_2;
            if (_e731 && (_e732 > 0f)) {
                let _e735 = p_21;
                param_228 = _e735;
                let _e736 = (*l_4);
                param_229 = _e736;
                let _e738 = unnamed.cloudLayer;
                param_230 = _e738;
                let _e740 = unnamed.cloudMap;
                param_231 = _e740;
                let _e741 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_228), (&param_229), (&param_230), (&param_231));
                let _e742 = sun_2;
                sun_2 = (_e742 * _e741);
            }
            let _e744 = sunPhase;
            let _e745 = sun_2;
            let _e749 = unnamed_1.fogData[48i];
            let _e754 = unnamed_1.fogData[5i];
            light_3 = ((_e749.xyz * (_e744 * _e745)) + _e754.xyz);
            let _e759 = unnamed_1.fogData[2i];
            let _e761 = fog_1;
            let _e763 = smoke;
            let _e765 = light_3;
            source_2 = (((_e759.xyz * _e761) + _e763) * _e765);
            let _e767 = lamps;
            phi_6076_ = _e767;
            if _e767 {
                let _e768 = smoke;
                phi_6076_ = any((_e768 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e772 = phi_6076_;
            if _e772 {
                let _e773 = smoke;
                let _e777 = unnamed_1.fogData[4i][1u];
                let _e779 = p_21;
                param_232 = _e779;
                let _e780 = t_7;
                param_233 = _e780;
                let _e781 = (*tile_4);
                param_234 = _e781;
                let _e782 = (*ray_15);
                param_235 = _e782;
                let _e783 = g_6;
                param_236 = _e783;
                let _e784 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_232), (&param_233), (&param_234), (&param_235), (&param_236));
                let _e786 = source_2;
                source_2 = (_e786 + ((_e773 * _e777) * _e784));
            }
            let _e788 = extinction;
            let _e790 = dt_1;
            fade = exp((-(_e788) * _e790));
            let _e793 = (*transmittance);
            let _e794 = source_2;
            let _e796 = fade;
            let _e799 = extinction;
            let _e802 = (*scattered_1);
            (*scattered_1) = (_e802 + (((_e794 * _e793) * (1f - _e796)) / vec3(_e799)));
            let _e804 = fade;
            let _e805 = (*transmittance);
            (*transmittance) = (_e805 * _e804);
            let _e807 = extinction;
            let _e808 = base;
            let _e810 = dt_1;
            let _e812 = thicker_1;
            thicker_1 = (_e812 + ((_e807 - _e808) * _e810));
            let _e814 = t_7;
            let _e815 = dt_1;
            passed = vec4((_e814 + (0.5f * _e815)));
            let _e819 = early_1;
            let _e820 = thicker_1;
            let _e822 = (*limit_5);
            let _e824 = passed;
            early_1 = select(_e819, vec4(_e820), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e822) >= _e824));
            let _e827 = late_1;
            let _e828 = thicker_1;
            let _e830 = (*limit_5);
            let _e832 = passed;
            late_1 = select(_e827, vec4(_e828), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e830) >= _e832));
            continue;
        } else {
            break;
        }
        continuing {
            let _e835 = k_6;
            k_6 = (_e835 + 1i);
        }
    }
    let _e837 = halos;
    if _e837 {
        let _e838 = (*eye_8);
        param_237 = _e838;
        let _e839 = (*ray_15);
        param_238 = _e839;
        let _e840 = (*limit_5);
        param_239 = _e840;
        let _e841 = (*offset_3);
        param_240 = _e841;
        let _e842 = (*tile_4);
        param_241 = _e842;
        let _e843 = rainHaze_1;
        param_242 = _e843;
        let _e844 = snowHaze_1;
        param_243 = _e844;
        let _e845 = cover_3;
        param_244 = _e845;
        let _e846 = early_1;
        param_245 = _e846;
        let _e847 = late_1;
        param_246 = _e847;
        let _e848 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246));
        let _e849 = (*scattered_1);
        (*scattered_1) = (_e849 + _e848);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_247: i32;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: f32;
    var b_8: vec2<f32>;
    var param_251: i32;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: f32;
    var phi_6319_: bool;
    var phi_6336_: bool;

    let _e263 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e263);
    v_6 = 0i;
    loop {
        let _e265 = v_6;
        if (_e265 < 8i) {
            let _e267 = v_6;
            let _e268 = volumes_2;
            if (_e267 >= _e268) {
                break;
            }
            let _e270 = v_6;
            let _e277 = unnamed_1.fogData[((8i + (5i * _e270)) + 4i)][0u];
            if (_e277 <= 0f) {
                continue;
            }
            let _e279 = v_6;
            param_247 = _e279;
            let _e280 = (*eye_9);
            param_248 = _e280;
            let _e281 = (*ray_16);
            param_249 = _e281;
            let _e282 = (*limit_6);
            param_250 = _e282;
            let _e283 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_247), (&param_248), (&param_249), (&param_250));
            a_13 = _e283;
            let _e284 = v_6;
            param_251 = _e284;
            let _e285 = (*eye_9);
            param_252 = _e285;
            let _e286 = (*other_1);
            param_253 = _e286.xyz;
            let _e289 = (*other_1)[3u];
            param_254 = _e289;
            let _e290 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_251), (&param_252), (&param_253), (&param_254));
            b_8 = _e290;
            let _e292 = a_13[1u];
            let _e294 = a_13[0u];
            let _e295 = (_e292 <= _e294);
            phi_6319_ = _e295;
            if _e295 {
                let _e297 = b_8[1u];
                let _e299 = b_8[0u];
                phi_6319_ = (_e297 <= _e299);
            }
            let _e302 = phi_6319_;
            if _e302 {
                continue;
            }
            let _e304 = a_13[1u];
            let _e306 = a_13[0u];
            let _e307 = (_e304 <= _e306);
            phi_6336_ = _e307;
            if !(_e307) {
                let _e310 = b_8[1u];
                let _e312 = b_8[0u];
                phi_6336_ = (_e310 <= _e312);
            }
            let _e315 = phi_6336_;
            if _e315 {
                return false;
            }
            let _e317 = a_13[0u];
            let _e319 = b_8[0u];
            let _e323 = a_13[1u];
            let _e325 = b_8[1u];
            let _e329 = v_6;
            let _e336 = unnamed_1.fogData[((8i + (5i * _e329)) + 1i)][3u];
            if ((max(abs((_e317 - _e319)), abs((_e323 - _e325))) * _e336) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e339 = v_6;
            v_6 = (_e339 + 1i);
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
    var param_255: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_256: i32;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: f32;
    var sphere_1: vec4<f32>;
    var local_62: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6457_: bool;
    var phi_6579_: bool;

    let _e269 = (*eye_10)[1u];
    let _e271 = (*ray_17)[1u];
    let _e272 = (*near_2);
    let _e276 = (*eye_10)[1u];
    let _e278 = (*ray_17)[1u];
    let _e279 = (*far_2);
    low_4 = min((_e269 + (_e271 * _e272)), (_e276 + (_e278 * _e279)));
    let _e286 = unnamed_1.fogData[2i][3u];
    let _e290 = unnamed_1.fogData[3i][1u];
    let _e292 = low_4;
    let _e296 = unnamed_1.fogData[3i][0u];
    let _e305 = unnamed.weatherData[0i][3u];
    let _e311 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e286 * exp((-(_e290) * max((_e292 - _e296), 0f)))) + (0.012f * _e305)) + (0.03f * _e311));
    let _e317 = unnamed_1.fogData[54i][2u];
    if (_e317 > 0f) {
        k_7 = 0i;
        loop {
            let _e319 = k_7;
            if (_e319 < 3i) {
                let _e321 = (*eye_10);
                let _e322 = (*ray_17);
                let _e323 = (*near_2);
                let _e324 = (*far_2);
                let _e325 = k_7;
                p_22 = (_e321 + (_e322 * mix(_e323, _e324, (0.5f * f32(_e325)))));
                let _e331 = p_22;
                param_255 = _e331.xz;
                let _e333 = mistAt_u0028_vf2_u003b((&param_255));
                here_2 = _e333;
                let _e335 = here_2[1u];
                let _e336 = (_e335 > 0f);
                phi_6457_ = _e336;
                if _e336 {
                    let _e338 = p_22[1u];
                    let _e340 = here_2[0u];
                    let _e344 = unnamed_1.fogData[54i][0u];
                    let _e349 = unnamed_1.fogData[54i][3u];
                    let _e353 = unnamed_1.fogData[54i][1u];
                    phi_6457_ = (_e338 < ((_e340 + _e344) + (_e349 * _e353)));
                }
                let _e358 = phi_6457_;
                if _e358 {
                    let _e362 = unnamed_1.fogData[54i][2u];
                    let _e363 = sum_3;
                    sum_3 = (_e363 + _e362);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e365 = k_7;
                k_7 = (_e365 + 1i);
            }
        }
    }
    let _e370 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e370);
    v_7 = 0i;
    loop {
        let _e372 = v_7;
        if (_e372 < 8i) {
            let _e374 = v_7;
            let _e375 = volumes_3;
            if (_e374 >= _e375) {
                break;
            }
            let _e377 = v_7;
            let _e384 = unnamed_1.fogData[((8i + (5i * _e377)) + 4i)][0u];
            if (_e384 > 0f) {
                let _e386 = v_7;
                param_256 = _e386;
                let _e387 = (*eye_10);
                param_257 = _e387;
                let _e388 = (*ray_17);
                param_258 = _e388;
                let _e389 = (*far_2);
                param_259 = _e389;
                let _e390 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259));
                part_4 = _e390;
                let _e392 = part_4[1u];
                let _e394 = part_4[0u];
                let _e395 = (*near_2);
                if (_e392 > max(_e394, _e395)) {
                    let _e398 = v_7;
                    let _e405 = unnamed_1.fogData[((8i + (5i * _e398)) + 1i)][3u];
                    let _e407 = sum_3;
                    sum_3 = (_e407 + (1.7f * _e405));
                }
                continue;
            }
            let _e409 = v_7;
            let _e415 = unnamed_1.fogData[((8i + (5i * _e409)) + 0i)];
            sphere_1 = _e415;
            let _e416 = sphere_1;
            let _e418 = (*eye_10);
            local_62 = (_e416.xyz - _e418);
            let _e420 = local_62;
            let _e421 = (*ray_17);
            middle_1 = dot(_e420, _e421);
            let _e424 = sphere_1[3u];
            let _e426 = sphere_1[3u];
            r2_3 = (_e424 * _e426);
            let _e428 = r2_3;
            let _e429 = local_62;
            let _e430 = local_62;
            let _e432 = middle_1;
            let _e433 = middle_1;
            inside_5 = (_e428 - (dot(_e429, _e430) - (_e432 * _e433)));
            let _e437 = inside_5;
            if (_e437 <= 0f) {
                continue;
            }
            let _e439 = inside_5;
            reach_2 = sqrt(_e439);
            let _e441 = inside_5;
            let _e442 = r2_3;
            depth_4 = (_e441 / _e442);
            let _e444 = middle_1;
            let _e445 = reach_2;
            let _e447 = (*far_2);
            let _e448 = ((_e444 - _e445) < _e447);
            phi_6579_ = _e448;
            if _e448 {
                let _e449 = middle_1;
                let _e450 = reach_2;
                let _e452 = (*near_2);
                phi_6579_ = ((_e449 + _e450) > _e452);
            }
            let _e455 = phi_6579_;
            if _e455 {
                let _e456 = depth_4;
                let _e458 = depth_4;
                let _e460 = v_7;
                let _e467 = unnamed_1.fogData[((8i + (5i * _e460)) + 1i)][3u];
                let _e469 = sum_3;
                sum_3 = (_e469 + (((1.7f * _e456) * _e458) * _e467));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e471 = v_7;
            v_7 = (_e471 + 1i);
        }
    }
    let _e473 = sum_3;
    return _e473;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e247 = (*position_1);
    let _e248 = (*size_7);
    ndc = (((_e247 / vec2<f32>(_e248)) * 2f) - vec2(1f));
    let _e255 = ndc[1u];
    ndc[1u] = -(_e255);
    let _e258 = ndc;
    return _e258;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_260: vec2<f32>;
    var param_261: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_63: vec4<f32>;

    let _e253 = (*at_12);
    texel_5 = (vec2(2i) * _e253);
    let _e258 = unnamed_1.fogMatrices[0i];
    let _e259 = texel_5;
    param_260 = (vec2<f32>(_e259) + vec2(1f));
    let _e263 = (*size_8);
    param_261 = _e263;
    let _e264 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_260), (&param_261));
    let _e265 = texel_5;
    let _e266 = textureLoad(sceneDepthTexture, _e265, 0i);
    hit = (_e258 * vec4<f32>(_e264.x, _e264.y, _e266.x, 1f));
    let _e272 = hit;
    let _e275 = hit[3u];
    let _e280 = unnamed_1.fogData[0i];
    path = ((_e272.xyz / vec3(_e275)) - _e280.xyz);
    let _e283 = path;
    dist_1 = length(_e283);
    let _e285 = dist_1;
    let _e287 = dist_1;
    if ((_e285 > 0.00001f) && (_e287 < 1000000000000000000000000000000f)) {
        let _e290 = path;
        let _e291 = dist_1;
        let _e293 = (_e290 / vec3(_e291));
        let _e294 = dist_1;
        let _e298 = unnamed_1.fogData[3i][3u];
        local_63 = vec4<f32>(_e293.x, _e293.y, _e293.z, min(_e294, _e298));
    } else {
        local_63 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e304 = local_63;
    return _e304;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e248 = (*f_8);
    g_7 = (1f - _e248);
    let _e250 = (*f_8);
    let _e251 = (*f_8);
    f2_ = (_e250 * _e251);
    let _e253 = g_7;
    let _e254 = g_7;
    g2_ = (_e253 * _e254);
    let _e256 = g2_;
    let _e257 = g_7;
    let _e259 = f2_;
    let _e261 = (*f_8);
    let _e265 = g2_;
    let _e267 = g_7;
    let _e271 = f2_;
    let _e272 = (*f_8);
    return (vec4<f32>((_e256 * _e257), (4f - ((3f * _e259) * (2f - _e261))), (4f - ((3f * _e265) * (2f - _e267))), (_e271 * _e272)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_262: f32;
    var down: vec4<f32>;
    var param_263: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var i_9: i32;
    var ends: array<f32, 16>;
    var param_264: vec2<i32>;
    var param_265: vec2<i32>;
    var density_5: f32;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: f32;
    var param_269: f32;
    var whole_1: bool;
    var i_10: i32;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var phi_6756_: bool;
    var phi_6809_: bool;

    let _e275 = (*size_9);
    last_2 = ((_e275 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e281 = (*texel_6);
    first_6 = (((_e281 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e289 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e289 & vec2(1i))) * 0.5f));
    let _e297 = f_9[0u];
    param_262 = _e297;
    let _e298 = spline_u0028_f1_u003b((&param_262));
    across_3 = _e298;
    let _e300 = f_9[1u];
    param_263 = _e300;
    let _e301 = spline_u0028_f1_u003b((&param_263));
    down = _e301;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e302 = (*limit_7);
    near_3 = _e302;
    let _e303 = (*limit_7);
    far_3 = _e303;
    i_9 = 0i;
    loop {
        let _e304 = i_9;
        if (_e304 < 16i) {
            let _e306 = i_9;
            let _e307 = first_6;
            let _e308 = i_9;
            let _e310 = i_9;
            let _e315 = last_2;
            param_264 = clamp((_e307 + vec2<i32>((_e308 & 3i), (_e310 >> u32(2i)))), vec2<i32>(0i, 0i), _e315);
            let _e317 = (*size_9);
            param_265 = _e317;
            let _e318 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_264), (&param_265));
            ends[_e306] = _e318.w;
            let _e321 = near_3;
            let _e322 = i_9;
            let _e324 = ends[_e322];
            near_3 = min(_e321, _e324);
            let _e326 = far_3;
            let _e327 = i_9;
            let _e329 = ends[_e327];
            far_3 = max(_e326, _e329);
            let _e331 = i_9;
            let _e334 = across_3[(_e331 & 3i)];
            let _e335 = i_9;
            let _e339 = down[(_e335 >> u32(2i))];
            let _e341 = i_9;
            let _e343 = ends[_e341];
            let _e345 = mean_1;
            mean_1 = (_e345 + ((_e334 * _e339) * _e343));
            continue;
        } else {
            break;
        }
        continuing {
            let _e347 = i_9;
            i_9 = (_e347 + 1i);
        }
    }
    let _e349 = (*eye_11);
    param_266 = _e349;
    let _e350 = (*ray_18);
    param_267 = _e350;
    let _e351 = near_3;
    param_268 = _e351;
    let _e352 = far_3;
    param_269 = _e352;
    let _e353 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_266), (&param_267), (&param_268), (&param_269));
    density_5 = _e353;
    let _e354 = far_3;
    let _e355 = near_3;
    let _e357 = density_5;
    let _e359 = (((_e354 - _e355) * _e357) < 0.25f);
    phi_6756_ = _e359;
    if _e359 {
        let _e360 = mean_1;
        let _e361 = (*limit_7);
        let _e364 = density_5;
        phi_6756_ = ((abs((_e360 - _e361)) * _e364) < 0.02f);
    }
    let _e368 = phi_6756_;
    whole_1 = _e368;
    i_10 = 0i;
    loop {
        let _e369 = i_10;
        if (_e369 < 16i) {
            let _e371 = i_10;
            let _e374 = across_3[(_e371 & 3i)];
            let _e375 = i_10;
            let _e379 = down[(_e375 >> u32(2i))];
            weight = (_e374 * _e379);
            let _e381 = first_6;
            let _e382 = i_10;
            let _e384 = i_10;
            let _e389 = last_2;
            let _e391 = textureLoad(marchedTexture, clamp((_e381 + vec2<i32>((_e382 & 3i), (_e384 >> u32(2i)))), vec2<i32>(0i, 0i), _e389), 0i);
            marchedFog = _e391;
            let _e392 = whole_1;
            let _e393 = !(_e392);
            phi_6809_ = _e393;
            if _e393 {
                let _e394 = i_10;
                let _e396 = ends[_e394];
                let _e397 = (*limit_7);
                let _e400 = density_5;
                let _e403 = marchedFog[3u];
                phi_6809_ = (((abs((_e396 - _e397)) * _e400) * _e403) > 0.035f);
            }
            let _e407 = phi_6809_;
            if _e407 {
                continue;
            }
            let _e408 = weight;
            let _e409 = marchedFog;
            let _e411 = sum_4;
            sum_4 = (_e411 + (_e409 * _e408));
            let _e413 = weight;
            let _e414 = total_1;
            total_1 = (_e414 + _e413);
            continue;
        } else {
            break;
        }
        continuing {
            let _e416 = i_10;
            i_10 = (_e416 + 1i);
        }
    }
    let _e418 = sum_4;
    let _e419 = total_1;
    (*fog_2) = (_e418 / vec4(max(_e419, 0.00001f)));
    let _e423 = total_1;
    return (_e423 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_270: vec2<i32>;
    var param_271: vec2<i32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: f32;
    var param_275: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right: vec2<i32>;
    var below_2: vec2<i32>;
    var a_14: vec4<f32>;
    var param_276: vec2<i32>;
    var param_277: vec2<i32>;
    var b_9: vec4<f32>;
    var param_278: vec2<i32>;
    var param_279: vec2<i32>;
    var c_9: vec4<f32>;
    var param_280: vec2<i32>;
    var param_281: vec2<i32>;
    var d_4: vec4<f32>;
    var param_282: vec2<i32>;
    var param_283: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: f32;
    var param_287: f32;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: f32;
    var param_291: vec4<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: f32;
    var param_295: vec4<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: f32;
    var param_299: vec4<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: f32;
    var param_303: vec4<f32>;
    var sum_5: f32;
    var phi_6851_: bool;
    var phi_7011_: bool;

    let _e303 = unnamed_1.fogData[5i][3u];
    let _e304 = (_e303 <= 0f);
    phi_6851_ = _e304;
    if _e304 {
        let _e305 = (*texel_7);
        param_270 = _e305;
        let _e306 = (*size_10);
        param_271 = _e306;
        let _e307 = (*eye_12);
        param_272 = _e307;
        let _e308 = (*ray_19);
        param_273 = _e308;
        let _e309 = (*limit_8);
        param_274 = _e309;
        let _e310 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275));
        let _e311 = param_275;
        (*fog_3) = _e311;
        phi_6851_ = _e310;
    }
    let _e313 = phi_6851_;
    if _e313 {
        return true;
    }
    let _e314 = (*size_10);
    last_3 = ((_e314 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e320 = (*texel_7);
    first_7 = ((_e320 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e326 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e326 & vec2(1i))) * 0.5f));
    let _e334 = f_10[0u];
    let _e337 = f_10[1u];
    let _e341 = f_10[0u];
    let _e343 = f_10[1u];
    let _e347 = f_10[0u];
    let _e350 = f_10[1u];
    let _e353 = f_10[0u];
    let _e355 = f_10[1u];
    weights = vec4<f32>(((1f - _e334) * (1f - _e337)), (_e341 * (1f - _e343)), ((1f - _e347) * _e350), (_e353 * _e355));
    let _e358 = first_7;
    let _e361 = last_3;
    across_4 = min((_e358 + vec2(1i)), _e361);
    let _e363 = first_7;
    first_7 = max(_e363, vec2<i32>(0i, 0i));
    let _e366 = across_4[0u];
    let _e368 = first_7[1u];
    right = vec2<i32>(_e366, _e368);
    let _e371 = first_7[0u];
    let _e373 = across_4[1u];
    below_2 = vec2<i32>(_e371, _e373);
    let _e375 = first_7;
    param_276 = _e375;
    let _e376 = (*size_10);
    param_277 = _e376;
    let _e377 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_276), (&param_277));
    a_14 = _e377;
    let _e378 = right;
    param_278 = _e378;
    let _e379 = (*size_10);
    param_279 = _e379;
    let _e380 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_278), (&param_279));
    b_9 = _e380;
    let _e381 = below_2;
    param_280 = _e381;
    let _e382 = (*size_10);
    param_281 = _e382;
    let _e383 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_280), (&param_281));
    c_9 = _e383;
    let _e384 = across_4;
    param_282 = _e384;
    let _e385 = (*size_10);
    param_283 = _e385;
    let _e386 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_282), (&param_283));
    d_4 = _e386;
    let _e388 = a_14[3u];
    let _e390 = b_9[3u];
    let _e392 = c_9[3u];
    let _e394 = d_4[3u];
    ends_1 = vec4<f32>(_e388, _e390, _e392, _e394);
    let _e396 = (*limit_8);
    let _e398 = ends_1[0u];
    let _e400 = ends_1[1u];
    let _e403 = ends_1[2u];
    let _e405 = ends_1[3u];
    near_4 = min(_e396, min(min(_e398, _e400), min(_e403, _e405)));
    let _e409 = (*limit_8);
    let _e411 = ends_1[0u];
    let _e413 = ends_1[1u];
    let _e416 = ends_1[2u];
    let _e418 = ends_1[3u];
    far_4 = max(_e409, max(max(_e411, _e413), max(_e416, _e418)));
    let _e422 = (*eye_12);
    param_284 = _e422;
    let _e423 = (*ray_19);
    param_285 = _e423;
    let _e424 = near_4;
    param_286 = _e424;
    let _e425 = far_4;
    param_287 = _e425;
    let _e426 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_284), (&param_285), (&param_286), (&param_287));
    density_6 = _e426;
    let _e427 = far_4;
    let _e428 = near_4;
    let _e430 = density_6;
    let _e432 = (((_e427 - _e428) * _e430) > 0.25f);
    phi_7011_ = _e432;
    if !(_e432) {
        let _e434 = weights;
        let _e435 = ends_1;
        let _e437 = (*limit_8);
        let _e440 = density_6;
        phi_7011_ = ((abs((dot(_e434, _e435) - _e437)) * _e440) > 0.02f);
    }
    let _e444 = phi_7011_;
    if _e444 {
        let _e445 = ends_1;
        let _e446 = (*limit_8);
        let _e450 = density_6;
        let _e454 = weights;
        weights = (_e454 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e445 - vec4(_e446))) * _e450) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e459 = unnamed_1.fogData[5i][3u];
    if (_e459 > 0f) {
        let _e461 = (*eye_12);
        param_288 = _e461;
        let _e462 = (*ray_19);
        param_289 = _e462;
        let _e463 = (*limit_8);
        param_290 = _e463;
        let _e464 = a_14;
        param_291 = _e464;
        let _e465 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_288), (&param_289), (&param_290), (&param_291));
        let _e467 = (*eye_12);
        param_292 = _e467;
        let _e468 = (*ray_19);
        param_293 = _e468;
        let _e469 = (*limit_8);
        param_294 = _e469;
        let _e470 = b_9;
        param_295 = _e470;
        let _e471 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_292), (&param_293), (&param_294), (&param_295));
        let _e473 = (*eye_12);
        param_296 = _e473;
        let _e474 = (*ray_19);
        param_297 = _e474;
        let _e475 = (*limit_8);
        param_298 = _e475;
        let _e476 = c_9;
        param_299 = _e476;
        let _e477 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_296), (&param_297), (&param_298), (&param_299));
        let _e479 = (*eye_12);
        param_300 = _e479;
        let _e480 = (*ray_19);
        param_301 = _e480;
        let _e481 = (*limit_8);
        param_302 = _e481;
        let _e482 = d_4;
        param_303 = _e482;
        let _e483 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_300), (&param_301), (&param_302), (&param_303));
        let _e486 = weights;
        weights = (_e486 * vec4<f32>(select(0f, 1f, _e465), select(0f, 1f, _e471), select(0f, 1f, _e477), select(0f, 1f, _e483)));
    }
    let _e488 = weights;
    sum_5 = dot(_e488, vec4<f32>(1f, 1f, 1f, 1f));
    let _e490 = sum_5;
    if (_e490 <= 0f) {
        return false;
    }
    let _e493 = weights[0u];
    let _e494 = first_7;
    let _e495 = textureLoad(marchedTexture, _e494, 0i);
    let _e498 = weights[1u];
    let _e499 = right;
    let _e500 = textureLoad(marchedTexture, _e499, 0i);
    let _e504 = weights[2u];
    let _e505 = below_2;
    let _e506 = textureLoad(marchedTexture, _e505, 0i);
    let _e510 = weights[3u];
    let _e511 = across_4;
    let _e512 = textureLoad(marchedTexture, _e511, 0i);
    let _e515 = sum_5;
    (*fog_3) = (((((_e495 * _e493) + (_e500 * _e498)) + (_e506 * _e504)) + (_e512 * _e510)) / vec4(_e515));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e245 = (*p_23);
    return fract((52.982918f * fract(dot(_e245, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_64: vec3<f32>;

    let _e248 = (*v_8);
    let _e249 = (*v_8);
    length2_ = dot(_e248, _e249);
    let _e251 = length2_;
    if (_e251 > 0.00000000000000000001f) {
        let _e253 = (*v_8);
        let _e254 = length2_;
        local_64 = (_e253 * inverseSqrt(_e254));
    } else {
        let _e257 = (*fallback);
        local_64 = _e257;
    }
    let _e258 = local_64;
    return _e258;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_65: vec2<i32>;
    var position_2: vec2<f32>;
    var local_66: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_304: vec2<f32>;
    var param_305: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var sunScale: f32;
    var local_67: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_20: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_68: i32;
    var offset_4: f32;
    var param_308: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_309: vec2<i32>;
    var param_310: vec2<i32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: f32;
    var param_314: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: f32;
    var param_319: i32;
    var param_320: f32;
    var param_321: vec2<i32>;
    var param_322: vec3<f32>;
    var param_323: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_1: f32;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: i32;
    var param_329: f32;
    var param_330: vec2<i32>;
    var param_331: vec3<f32>;
    var param_332: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var cloud: vec4<f32>;
    var param_335: vec2<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec2<f32>;
    var param_339: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: f32;
    var param_344: vec3<f32>;
    var param_345: vec2<i32>;
    var param_346: bool;
    var param_347: f32;
    var param_348: f32;
    var param_349: f32;
    var param_350: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: f32;
    var param_353: vec3<f32>;
    var param_354: f32;
    var added: vec3<f32>;
    var param_355: vec3<f32>;
    var veil: f32;
    var phi_7400_: bool;
    var phi_7485_: bool;
    var phi_7506_: bool;
    var phi_7592_: bool;
    var phi_7708_: bool;
    var phi_7709_: bool;

    let _e343 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e343);
    let _e348 = unnamed_1.fogData[52i][3u];
    if (i32(_e348) == 1i) {
        let _e351 = gl_FragCoord_1;
        local_65 = (vec2(2i) * vec2<i32>(_e351.xy));
    } else {
        let _e356 = gl_FragCoord_1;
        local_65 = vec2<i32>(_e356.xy);
    }
    let _e359 = local_65;
    let _e360 = size_11;
    texel_8 = min(_e359, (_e360 - vec2(1i)));
    let _e367 = unnamed_1.fogData[52i][3u];
    if (i32(_e367) == 1i) {
        let _e370 = texel_8;
        local_66 = (vec2<f32>(_e370) + vec2(1f));
    } else {
        let _e374 = gl_FragCoord_1;
        local_66 = _e374.xy;
    }
    let _e376 = local_66;
    position_2 = _e376;
    let _e377 = position_2;
    param_304 = _e377;
    let _e378 = size_11;
    param_305 = _e378;
    let _e379 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_304), (&param_305));
    ndc_1 = _e379;
    let _e380 = texel_8;
    let _e381 = textureLoad(sceneDepthTexture, _e380, 0i);
    d_5 = _e381.x;
    let _e383 = d_5;
    sky_1 = (_e383 <= 0f);
    let _e387 = unnamed_1.fogMatrices[0i];
    let _e388 = ndc_1;
    let _e389 = d_5;
    hit_1 = (_e387 * vec4<f32>(_e388.x, _e388.y, _e389, 1f));
    let _e396 = unnamed_1.fogData[0i];
    eye_13 = _e396.xyz;
    let _e400 = unnamed_1.fogData[1i];
    param_306 = _e400.xyz;
    param_307 = vec3<f32>(0f, 0f, 0f);
    let _e402 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
    l_5 = _e402;
    let _e403 = l_5;
    let _e404 = l_5;
    if (dot(_e403, _e404) > 0f) {
        let _e410 = unnamed_1.fogData[4i][0u];
        local_67 = _e410;
    } else {
        local_67 = 0f;
    }
    let _e411 = local_67;
    sunScale = _e411;
    let _e412 = hit_1;
    let _e415 = hit_1[3u];
    let _e418 = eye_13;
    path_1 = ((_e412.xyz / vec3(_e415)) - _e418);
    let _e420 = path_1;
    dist_2 = length(_e420);
    let _e422 = dist_2;
    let _e424 = !((_e422 > 0.00001f));
    phi_7400_ = _e424;
    if !(_e424) {
        let _e426 = dist_2;
        phi_7400_ = !((_e426 < 1000000000000000000000000000000f));
    }
    let _e430 = phi_7400_;
    if _e430 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e431 = path_1;
    let _e432 = dist_2;
    ray_20 = (_e431 / vec3(_e432));
    let _e438 = unnamed_1.fogData[0i][3u];
    time_4 = _e438;
    let _e439 = dist_2;
    let _e443 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e439, _e443);
    let _e448 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e448), 1i);
    let _e451 = gl_FragCoord_1;
    rows_1 = _e451.xy;
    let _e456 = unnamed_1.fogData[52i][3u];
    if (i32(_e456) == 1i) {
        let _e460 = size_11[1u];
        local_68 = ((_e460 + 1i) / 2i);
    } else {
        let _e464 = size_11[1u];
        local_68 = _e464;
    }
    let _e465 = local_68;
    let _e468 = rows_1[1u];
    rows_1[1u] = (f32(_e465) - _e468);
    let _e471 = rows_1;
    param_308 = _e471;
    let _e472 = dither_u0028_vf2_u003b((&param_308));
    let _e476 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e472 + fract(_e476)));
    let _e482 = unnamed.localLights[1i];
    grid_2 = _e482;
    let _e483 = ndc_1;
    let _e487 = grid_2;
    let _e491 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e483 * 0.5f) + vec2(0.5f)) * _e487.xy)), vec2<f32>(0f, 0f), max((_e491.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e501 = unnamed_1.fogData[6i][1u];
    let _e502 = (_e501 > 0f);
    phi_7485_ = _e502;
    if _e502 {
        let _e506 = unnamed_1.fogData[7i][3u];
        phi_7485_ = (_e506 > 0f);
    }
    let _e509 = phi_7485_;
    clouds_3 = _e509;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e513 = unnamed_1.fogData[52i][3u];
    let _e515 = (i32(_e513) == 2i);
    phi_7506_ = _e515;
    if _e515 {
        let _e516 = texel_8;
        param_309 = _e516;
        let _e517 = size_11;
        param_310 = _e517;
        let _e518 = eye_13;
        param_311 = _e518;
        let _e519 = ray_20;
        param_312 = _e519;
        let _e520 = limit_9;
        param_313 = _e520;
        let _e521 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314));
        let _e522 = param_314;
        blended = _e522;
        phi_7506_ = _e521;
    }
    let _e524 = phi_7506_;
    if _e524 {
        let _e525 = blended;
        scattered_2 = _e525.xyz;
        let _e528 = blended[3u];
        transmittance_1 = _e528;
    } else {
        let _e529 = eye_13;
        param_315 = _e529;
        let _e530 = ray_20;
        param_316 = _e530;
        let _e531 = l_5;
        param_317 = _e531;
        let _e532 = limit_9;
        param_318 = _e532;
        let _e533 = steps_2;
        param_319 = _e533;
        let _e534 = offset_4;
        param_320 = _e534;
        let _e535 = tile_5;
        param_321 = _e535;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323));
        let _e536 = param_322;
        scattered_2 = _e536;
        let _e537 = param_323;
        transmittance_1 = _e537;
    }
    let _e541 = unnamed_1.fogData[52i][3u];
    if (i32(_e541) == 1i) {
        let _e544 = scattered_2;
        let _e547 = clamp(_e544, vec3(0f), vec3(65504f));
        let _e548 = transmittance_1;
        pixel = vec4<f32>(_e547.x, _e547.y, _e547.z, _e548);
        return;
    }
    let _e553 = transmittance_1;
    clearing_1 = _e553;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e554 = dist_2;
    smokeAt = _e554;
    let _e558 = unnamed_1.fogData[48i][3u];
    if (i32(_e558) > 0i) {
        let _e561 = texel_8;
        let _e562 = textureLoad(resolvedSmokeTexture, _e561, 0i);
        smoke_1 = _e562;
        let _e564 = smoke_1[3u];
        smoke_1[3u] = clamp(_e564, 0f, 1f);
        let _e567 = scattered_2;
        let _e568 = transmittance_1;
        air = vec4<f32>(_e567.x, _e567.y, _e567.z, _e568);
        let _e574 = smoke_1[3u];
        let _e575 = (_e574 > 0f);
        phi_7592_ = _e575;
        if !(_e575) {
            let _e577 = smoke_1;
            phi_7592_ = any((_e577.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e582 = phi_7592_;
        if _e582 {
            let _e583 = texel_8;
            let _e584 = textureLoad(accumulationLayerTexture, _e583, 0i);
            layered = _e584;
            let _e588 = unnamed_1.fogData[48i][3u];
            let _e593 = layered[((i32(_e588) - 1i) / 4i)];
            weight_1 = _e593;
            let _e594 = weight_1;
            if (_e594 > 0.0001f) {
                let _e599 = unnamed_1.fogData[48i][3u];
                let _e604 = layered[((i32(_e599) - 1i) & 3i)];
                let _e605 = weight_1;
                let _e607 = dist_2;
                smokeAt = clamp((_e604 / _e605), 0.001f, _e607);
            }
            let _e609 = smokeAt;
            let _e610 = limit_9;
            if (_e609 < _e610) {
                let _e612 = steps_2;
                let _e615 = eye_13;
                param_324 = _e615;
                let _e616 = ray_20;
                param_325 = _e616;
                let _e617 = l_5;
                param_326 = _e617;
                let _e618 = smokeAt;
                param_327 = _e618;
                param_328 = clamp((_e612 / 3i), 1i, 16i);
                let _e619 = offset_4;
                param_329 = _e619;
                let _e620 = tile_5;
                param_330 = _e620;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                let _e621 = param_331;
                air[0u] = _e621.x;
                air[1u] = _e621.y;
                air[2u] = _e621.z;
                let _e628 = param_332;
                air[3u] = _e628;
            }
        }
    }
    let _e633 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e633 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e635 = layer_5;
    if _e635 {
        let _e636 = eye_13;
        param_333 = _e636;
        let _e637 = ray_20;
        param_334 = _e637;
        let _e638 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_333), (&param_334));
        span_6 = _e638;
        let _e639 = sky_1;
        if !(_e639) {
            let _e642 = span_6[1u];
            let _e643 = dist_2;
            span_6[1u] = min(_e642, _e643);
        }
        let _e647 = span_6[1u];
        let _e649 = span_6[0u];
        if (_e647 > _e649) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e654 = unnamed_1.fogData[49i][3u];
            let _e655 = (_e654 > 0.5f);
            phi_7709_ = _e655;
            if _e655 {
                let _e656 = sky_1;
                phi_7708_ = _e656;
                if !(_e656) {
                    let _e658 = dist_2;
                    let _e660 = span_6[1u];
                    phi_7708_ = (_e658 > _e660);
                }
                let _e663 = phi_7708_;
                phi_7709_ = _e663;
            }
            let _e665 = phi_7709_;
            if _e665 {
                let _e666 = gl_FragCoord_1;
                let _e668 = size_11;
                param_335 = (_e666.xy / vec2<f32>(_e668));
                let _e671 = cloudPicture_u0028_vf2_u003b((&param_335));
                cloud = _e671;
            }
            let _e673 = cloud[3u];
            if (_e673 < 0f) {
                let _e675 = eye_13;
                param_336 = _e675;
                let _e676 = ray_20;
                param_337 = _e676;
                let _e677 = span_6;
                param_338 = _e677;
                let _e678 = offset_4;
                param_339 = _e678;
                let _e679 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_336), (&param_337), (&param_338), (&param_339));
                cloud = _e679;
            }
            let _e680 = transmittance_1;
            let _e681 = cloud;
            let _e684 = scattered_2;
            scattered_2 = (_e684 + (_e681.xyz * _e680));
            let _e687 = cloud[3u];
            let _e688 = transmittance_1;
            transmittance_1 = (_e688 * _e687);
            let _e690 = smokeAt;
            let _e692 = span_6[1u];
            if (_e690 > _e692) {
                let _e694 = air;
                let _e697 = air[3u];
                let _e698 = cloud;
                let _e701 = (_e694.xyz + (_e698.xyz * _e697));
                let _e703 = air[3u];
                let _e705 = cloud[3u];
                air = vec4<f32>(_e701.x, _e701.y, _e701.z, (_e703 * _e705));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e714 = unnamed.weatherData[21i][0u];
    let _e718 = unnamed.weatherData[21i][1u];
    if ((_e714 + _e718) > 0f) {
        let _e724 = unnamed_1.fogMatrices[0i][0];
        let _e729 = size_11[0u];
        let _e732 = hit_1[3u];
        let _e734 = dist_2;
        pixelAngle_1 = ((2f * length(_e724.xyz)) / (f32(_e729) * max((abs(_e732) * _e734), 0.00000000000000000001f)));
        let _e739 = eye_13;
        param_340 = _e739;
        let _e740 = ray_20;
        param_341 = _e740;
        let _e741 = dist_2;
        param_342 = _e741;
        let _e742 = time_4;
        param_343 = _e742;
        let _e743 = l_5;
        param_344 = _e743;
        let _e744 = tile_5;
        param_345 = _e744;
        let _e745 = clouds_3;
        param_346 = _e745;
        let _e746 = clearing_1;
        param_347 = _e746;
        let _e747 = limit_9;
        param_348 = _e747;
        let _e748 = pixelAngle_1;
        param_349 = _e748;
        let _e749 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
        let _e750 = param_350;
        glow_3 = _e750;
        flakes = _e749;
        let _e751 = scattered_2;
        let _e753 = flakes[3u];
        let _e756 = flakes;
        scattered_2 = ((_e751 * (1f - _e753)) + _e756.xyz);
        let _e760 = flakes[3u];
        let _e762 = transmittance_1;
        transmittance_1 = (_e762 * (1f - _e760));
        let _e764 = air;
        let _e767 = flakes[3u];
        let _e770 = flakes;
        let _e772 = ((_e764.xyz * (1f - _e767)) + _e770.xyz);
        let _e774 = air[3u];
        let _e776 = flakes[3u];
        air = vec4<f32>(_e772.x, _e772.y, _e772.z, (_e774 * (1f - _e776)));
        let _e786 = unnamed_1.fogData[1i][3u];
        let _e787 = glow_3;
        glow_3 = (_e787 * _e786);
    }
    let _e789 = scattered_2;
    let _e793 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e789 * _e793);
    let _e795 = air;
    let _e800 = unnamed_1.fogData[1i][3u];
    nearer = (_e795.xyz * _e800);
    let _e803 = smoke_1[3u];
    open_2 = (1f - _e803);
    let _e808 = unnamed_1.fogData[4i][3u];
    if (_e808 > 0.5f) {
        let _e810 = radiance_1;
        let _e811 = open_2;
        let _e813 = nearer;
        let _e815 = smoke_1[3u];
        let _e818 = smoke_1;
        let _e821 = air[3u];
        let _e824 = glow_3;
        let _e828 = clamp(((((_e810 * _e811) + (_e813 * _e815)) + (_e818.xyz * _e821)) + _e824), vec3(0f), vec3(65504f));
        let _e829 = transmittance_1;
        let _e830 = open_2;
        pixel = vec4<f32>(_e828.x, _e828.y, _e828.z, (_e829 * _e830));
        return;
    }
    let _e836 = transmittance_1;
    coverage_1 = (1f - _e836);
    let _e838 = radiance_1;
    param_351 = _e838;
    let _e839 = coverage_1;
    param_352 = _e839;
    let _e840 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_351), (&param_352));
    display = _e840;
    let _e841 = display;
    let _e842 = offset_4;
    let _e845 = coverage_1;
    display = max((_e841 + vec3((((_e842 - 0.5f) / 255f) * _e845))), vec3(0f));
    let _e854 = unnamed_1.fogData[48i][3u];
    if (i32(_e854) > 0i) {
        let _e857 = display;
        let _e858 = open_2;
        let _e861 = air[3u];
        let _e863 = nearer;
        param_353 = _e863;
        param_354 = (1f - _e861);
        let _e864 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_353), (&param_354));
        let _e866 = smoke_1[3u];
        let _e869 = smoke_1;
        let _e872 = air[3u];
        display = (((_e857 * _e858) + (_e864 * _e866)) + (_e869.xyz * _e872));
    }
    let _e875 = glow_3;
    param_355 = _e875;
    let _e876 = linearToSrgb_u0028_vf3_u003b((&param_355));
    added = (_e876 * 0.5f);
    let _e879 = added[0u];
    let _e881 = added[1u];
    let _e883 = added[2u];
    veil = min(_e879, min(_e881, _e883));
    let _e886 = display;
    let _e887 = veil;
    let _e890 = added;
    let _e891 = ((_e886 * (1f - _e887)) + _e890);
    let _e892 = transmittance_1;
    let _e893 = open_2;
    let _e895 = veil;
    pixel = vec4<f32>(_e891.x, _e891.y, _e891.z, ((_e892 * _e893) * (1f - _e895)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
