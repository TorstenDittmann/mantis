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
    let _e253 = (*c);
    (*c) = clamp(_e253, vec3(0f), vec3(1f));
    let _e257 = (*c);
    let _e262 = (*c);
    let _e264 = (*c);
    return select(((pow(_e257, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e262 * 12.92f), (_e264 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e256 = (*coverage);
    if (_e256 > 0.00001f) {
        let _e258 = (*radiance);
        let _e259 = (*coverage);
        param = (_e258 / vec3(_e259));
        let _e262 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e263 = (*coverage);
        local = (_e262 * _e263);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e265 = local;
    return _e265;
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

    let _e267 = (*layer)[1u];
    let _e268 = (_e267 <= 0f);
    phi_422_ = _e268;
    if !(_e268) {
        let _e271 = (*map)[3u];
        phi_422_ = (_e271 <= 0f);
    }
    let _e274 = phi_422_;
    phi_430_ = _e274;
    if !(_e274) {
        let _e277 = (*l)[1u];
        phi_430_ = (_e277 <= 0.01f);
    }
    let _e280 = phi_430_;
    if _e280 {
        return 1f;
    }
    let _e282 = (*p)[1u];
    let _e284 = (*layer)[0u];
    let _e287 = (*layer)[1u];
    h = max(((_e282 - _e284) / _e287), 0f);
    let _e290 = h;
    if (_e290 >= 1f) {
        return 1f;
    }
    let _e292 = (*p);
    let _e294 = (*l);
    let _e297 = (*layer)[0u];
    let _e299 = (*p)[1u];
    let _e302 = (*l)[1u];
    let _e306 = (*layer);
    let _e310 = (*map)[0u];
    at = ((((_e292.xz + (_e294.xz * ((_e297 - _e299) / _e302))) - _e306.zw) * _e310) - vec2(0.5f));
    let _e314 = at;
    side = abs(((_e314 / vec2(127.5f)) - vec2(1f)));
    let _e321 = side[0u];
    let _e323 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e321, _e323)));
    let _e328 = (*map)[2u];
    light = _e328;
    let _e329 = inside;
    if (_e329 > 0f) {
        let _e331 = at;
        let _e334 = (*map)[1u];
        texel = (vec2<i32>(_e331) + vec2<i32>(i32(_e334), 0i));
        let _e338 = at;
        f = fract(_e338);
        let _e340 = texel;
        let _e341 = textureLoad(localLightDataTexture, _e340, 0i);
        let _e342 = texel;
        let _e344 = textureLoad(localLightDataTexture, (_e342 + vec2<i32>(1i, 0i)), 0i);
        let _e346 = f[0u];
        let _e349 = texel;
        let _e351 = textureLoad(localLightDataTexture, (_e349 + vec2<i32>(0i, 1i)), 0i);
        let _e352 = texel;
        let _e354 = textureLoad(localLightDataTexture, (_e352 + vec2<i32>(1i, 1i)), 0i);
        let _e356 = f[0u];
        let _e360 = f[1u];
        depth = mix(mix(_e341, _e344, vec4(_e346)), mix(_e351, _e354, vec4(_e356)), vec4(_e360));
        let _e363 = h;
        part = i32((4f * _e363));
        let _e366 = light;
        let _e367 = part;
        let _e369 = depth[_e367];
        let _e370 = part;
        if (_e370 < 3i) {
            let _e372 = part;
            let _e375 = depth[(_e372 + 1i)];
            local_1 = _e375;
        } else {
            local_1 = 0f;
        }
        let _e376 = local_1;
        let _e377 = h;
        let _e383 = inside;
        light = mix(_e366, exp(-(mix(_e369, _e376, fract((4f * _e377))))), _e383);
    }
    let _e385 = light;
    let _e387 = (*map)[3u];
    return mix(1f, _e385, _e387);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e261 = (*at_1);
    (*at_1) = clamp(_e261, 0f, 8f);
    let _e263 = (*at_1);
    k = min(i32(_e263), 7i);
    let _e266 = k;
    if (_e266 == 0i) {
        local_2 = 0f;
    } else {
        let _e268 = k;
        if (_e268 <= 4i) {
            let _e270 = k;
            let _e273 = (*smokeNear)[(_e270 - 1i)];
            local_3 = _e273;
        } else {
            let _e274 = k;
            let _e277 = (*smokeFar)[(_e274 - 5i)];
            local_3 = _e277;
        }
        let _e278 = local_3;
        local_2 = _e278;
    }
    let _e279 = local_2;
    before = _e279;
    let _e280 = k;
    if (_e280 < 4i) {
        let _e282 = k;
        let _e284 = (*smokeNear)[_e282];
        local_4 = _e284;
    } else {
        let _e285 = k;
        let _e288 = (*smokeFar)[(_e285 - 4i)];
        local_4 = _e288;
    }
    let _e289 = local_4;
    smokeAfter = _e289;
    let _e290 = before;
    let _e291 = smokeAfter;
    let _e292 = (*at_1);
    let _e293 = k;
    return exp(-(mix(_e290, _e291, (_e292 - f32(_e293)))));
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
        let _e274 = unnamed.smokeMap[3i][2u];
        phi_1495_ = (_e274 < 0.5f);
    }
    let _e277 = phi_1495_;
    if _e277 {
        return 1f;
    }
    let _e280 = unnamed.smokeMap[2i];
    let _e281 = (*p_1);
    at_2 = dot(_e280, vec4<f32>(_e281.x, _e281.y, _e281.z, 1f));
    let _e289 = unnamed.smokeMap[0i];
    let _e290 = (*p_1);
    let _e298 = unnamed.smokeMap[1i];
    let _e299 = (*p_1);
    uv = vec2<f32>(dot(_e289, vec4<f32>(_e290.x, _e290.y, _e290.z, 1f)), dot(_e298, vec4<f32>(_e299.x, _e299.y, _e299.z, 1f)));
    let _e306 = at_2;
    let _e307 = (_e306 <= 0f);
    phi_1534_ = _e307;
    if !(_e307) {
        let _e309 = uv;
        phi_1534_ = any((_e309 < vec2<f32>(0f, 0f)));
    }
    let _e313 = phi_1534_;
    phi_1545_ = _e313;
    if !(_e313) {
        let _e315 = uv;
        let _e319 = unnamed.smokeMap[3i][1u];
        phi_1545_ = any((_e315 >= vec2((_e319 - 1f))));
    }
    let _e325 = phi_1545_;
    if _e325 {
        return 1f;
    }
    let _e326 = uv;
    a = vec2<i32>(_e326);
    side_1 = vec2<i32>(2i, 1i);
    let _e331 = unnamed.smokeMap[3i][0u];
    let _e334 = a;
    let _e335 = side_1;
    corner = (vec2<i32>(i32(_e331), 0i) + (_e334 * _e335));
    let _e338 = uv;
    let _e339 = a;
    f_1 = (_e338 - vec2<f32>(_e339));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e342 = n;
        if (_e342 < 4i) {
            let _e344 = n;
            let _e346 = n;
            smokeStep = vec2<i32>((_e344 & 1i), (_e346 >> u32(1i)));
            let _e350 = corner;
            let _e351 = smokeStep;
            let _e352 = side_1;
            texel_1 = (_e350 + (_e351 * _e352));
            let _e356 = smokeStep[0u];
            if (_e356 == 1i) {
                let _e359 = f_1[0u];
                local_5 = _e359;
            } else {
                let _e361 = f_1[0u];
                local_5 = (1f - _e361);
            }
            let _e363 = local_5;
            let _e365 = smokeStep[1u];
            if (_e365 == 1i) {
                let _e368 = f_1[1u];
                local_6 = _e368;
            } else {
                let _e370 = f_1[1u];
                local_6 = (1f - _e370);
            }
            let _e372 = local_6;
            share = (_e363 * _e372);
            let _e374 = share;
            let _e375 = texel_1;
            let _e376 = textureLoad(localLightDataTexture, _e375, 0i);
            let _e378 = smokeNear_1;
            smokeNear_1 = (_e378 + (_e376 * _e374));
            let _e380 = share;
            let _e381 = texel_1;
            let _e383 = textureLoad(localLightDataTexture, (_e381 + vec2<i32>(1i, 0i)), 0i);
            let _e385 = smokeFar_1;
            smokeFar_1 = (_e385 + (_e383 * _e380));
            continue;
        } else {
            break;
        }
        continuing {
            let _e387 = n;
            n = (_e387 + 1i);
        }
    }
    let _e389 = smokeNear_1;
    param_1 = _e389;
    let _e390 = smokeFar_1;
    param_2 = _e390;
    let _e391 = at_2;
    param_3 = _e391;
    let _e392 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e392;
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

    let _e264 = unnamed.cascadeView[3u];
    count = i32(_e264);
    let _e266 = count;
    if (_e266 == 0i) {
        let _e270 = unnamed_1.fogMatrices[1i];
        let _e271 = (*p_2);
        c_1 = (_e270 * vec4<f32>(_e271.x, _e271.y, _e271.z, 1f));
        let _e277 = c_1;
        let _e280 = c_1[3u];
        q = (_e277.xyz / vec3(_e280));
        let _e283 = q;
        uv_1 = ((_e283.xy * 0.5f) + vec2(0.5f));
        let _e289 = uv_1[1u];
        uv_1[1u] = (1f - _e289);
        let _e292 = uv_1;
        let _e294 = any((_e292 < vec2<f32>(0f, 0f)));
        phi_1249_ = _e294;
        if !(_e294) {
            let _e296 = uv_1;
            phi_1249_ = any((_e296 > vec2<f32>(1f, 1f)));
        }
        let _e300 = phi_1249_;
        phi_1256_ = _e300;
        if !(_e300) {
            let _e303 = q[2u];
            phi_1256_ = (_e303 > 1f);
        }
        let _e306 = phi_1256_;
        if _e306 {
            return 1f;
        }
        let _e308 = q[2u];
        let _e310 = uv_1;
        let _e311 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e310, 0f);
        return step((_e308 - 0.0015f), _e311.x);
    }
    let _e314 = (*p_2);
    let _e317 = unnamed_1.fogData[0i];
    let _e321 = unnamed.cascadeView;
    depth_1 = dot((_e314 - _e317.xyz), _e321.xyz);
    i = 0i;
    loop {
        let _e324 = i;
        if (_e324 < 4i) {
            let _e326 = i;
            let _e327 = count;
            if (_e326 >= _e327) {
                break;
            }
            let _e329 = depth_1;
            let _e330 = i;
            let _e333 = unnamed.cascadeSplits[_e330];
            if (_e329 > _e333) {
                continue;
            }
            let _e335 = i;
            let _e338 = unnamed.cascadeMatrices[_e335];
            let _e339 = (*p_2);
            c_2 = (_e338 * vec4<f32>(_e339.x, _e339.y, _e339.z, 1f));
            let _e345 = c_2;
            uv_2 = ((_e345.xy * 0.5f) + vec2(0.5f));
            let _e351 = uv_2[1u];
            uv_2[1u] = (1f - _e351);
            let _e354 = uv_2;
            let _e356 = any((_e354 < vec2<f32>(0f, 0f)));
            phi_1335_ = _e356;
            if !(_e356) {
                let _e358 = uv_2;
                phi_1335_ = any((_e358 > vec2<f32>(1f, 1f)));
            }
            let _e362 = phi_1335_;
            phi_1342_ = _e362;
            if !(_e362) {
                let _e365 = c_2[2u];
                phi_1342_ = (_e365 > 1f);
            }
            let _e368 = phi_1342_;
            if _e368 {
                return 1f;
            }
            let _e370 = c_2[2u];
            let _e371 = i;
            let _e374 = unnamed.cascadeTexels[_e371];
            let _e376 = i;
            let _e379 = unnamed.cascadeDepths[_e376];
            z = (_e370 - ((1.5f * _e374) / _e379));
            let _e382 = z;
            let _e383 = i;
            let _e386 = uv_2[0u];
            let _e388 = count;
            let _e392 = uv_2[1u];
            let _e394 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e383) + _e386) / f32(_e388)), _e392), 0f);
            return step(_e382, _e394.x);
        } else {
            break;
        }
        continuing {
            let _e397 = i;
            i = (_e397 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1901_: bool;

    let _e254 = (*ray);
    a_1 = abs(_e254);
    let _e257 = a_1[0u];
    let _e259 = a_1[1u];
    let _e260 = (_e257 >= _e259);
    phi_1901_ = _e260;
    if _e260 {
        let _e262 = a_1[0u];
        let _e264 = a_1[2u];
        phi_1901_ = (_e262 >= _e264);
    }
    let _e267 = phi_1901_;
    if _e267 {
        let _e269 = (*ray)[0u];
        return select(1i, 0i, (_e269 >= 0f));
    }
    let _e273 = a_1[1u];
    let _e275 = a_1[2u];
    if (_e273 >= _e275) {
        let _e278 = (*ray)[1u];
        return select(3i, 2i, (_e278 >= 0f));
    }
    let _e282 = (*ray)[2u];
    return select(5i, 4i, (_e282 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e253 = (*index);
    let _e255 = (*index);
    let _e259 = textureLoad(localLightDataTexture, vec2<i32>((_e253 & 255i), (_e255 >> u32(8i))), 0i);
    return _e259;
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

    let _e280 = unnamed.localLights[1i][3u];
    let _e282 = (*i_1);
    let _e286 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e280) + (3i * (_e282 - i32(_e286))));
    let _e291 = (*ray_1);
    let _e293 = smokeMore;
    param_4 = (_e293 + 1i);
    let _e295 = lightTexel_u0028_i1_u003b((&param_4));
    let _e298 = smokeMore;
    param_5 = (_e298 + 2i);
    let _e300 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e291) - _e295.w) * _e300.w);
    let _e303 = at_3;
    if (_e303 <= 0f) {
        return 1f;
    }
    let _e305 = (*ray_1);
    let _e307 = (*ray_1)[0u];
    let _e310 = (*ray_1)[1u];
    let _e314 = (*ray_1)[2u];
    o = (_e305 / vec3(max(((abs(_e307) + abs(_e310)) + abs(_e314)), 0.000000001f)));
    let _e321 = o[2u];
    if (_e321 >= 0f) {
        let _e323 = o;
        local_7 = _e323.xy;
    } else {
        let _e325 = o;
        let _e331 = o[0u];
        let _e335 = o[1u];
        local_7 = ((vec2(1f) - abs(_e325.yx)) * vec2<f32>(select(-1f, 1f, (_e331 >= 0f)), select(-1f, 1f, (_e335 >= 0f))));
    }
    let _e340 = local_7;
    q_1 = _e340;
    let _e341 = q_1;
    uv_3 = ((((_e341 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e348 = uv_3;
    first = floor(_e348);
    let _e350 = uv_3;
    let _e351 = first;
    f_2 = (_e350 - _e351);
    let _e356 = unnamed.smokeMap[3i][0u];
    let _e358 = (*smokeSlot);
    let _e371 = unnamed.smokeMap[3i][1u];
    let _e373 = (*smokeSlot);
    origin = vec2<i32>((i32(_e356) + (128i * (_e358 - (i32(floor((f32(_e358) / f32(2i)))) * 2i)))), (i32(_e371) + (64i * (_e373 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e378 = n_1;
        if (_e378 < 4i) {
            let _e380 = n_1;
            let _e382 = n_1;
            smokeStep_1 = vec2<i32>((_e380 & 1i), (_e382 >> u32(1i)));
            let _e386 = first;
            let _e388 = smokeStep_1;
            texel_2 = (vec2<i32>(_e386) + _e388);
            let _e391 = smokeStep_1[0u];
            if (_e391 == 1i) {
                let _e394 = f_2[0u];
                local_8 = _e394;
            } else {
                let _e396 = f_2[0u];
                local_8 = (1f - _e396);
            }
            let _e398 = local_8;
            let _e400 = smokeStep_1[1u];
            if (_e400 == 1i) {
                let _e403 = f_2[1u];
                local_9 = _e403;
            } else {
                let _e405 = f_2[1u];
                local_9 = (1f - _e405);
            }
            let _e407 = local_9;
            share_1 = (_e398 * _e407);
            let _e410 = texel_2[0u];
            let _e411 = (_e410 < 0i);
            phi_1818_ = _e411;
            if !(_e411) {
                let _e414 = texel_2[0u];
                phi_1818_ = (_e414 > 63i);
            }
            let _e417 = phi_1818_;
            if _e417 {
                let _e419 = texel_2[0u];
                let _e422 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e419, 0i, 63i), (63i - _e422));
            }
            let _e426 = texel_2[1u];
            let _e427 = (_e426 < 0i);
            phi_1837_ = _e427;
            if !(_e427) {
                let _e430 = texel_2[1u];
                phi_1837_ = (_e430 > 63i);
            }
            let _e433 = phi_1837_;
            if _e433 {
                let _e435 = texel_2[0u];
                let _e438 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e435), clamp(_e438, 0i, 63i));
            }
            let _e441 = origin;
            let _e442 = texel_2;
            texel_2 = (_e441 + (clamp(_e442, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e446 = share_1;
            let _e447 = texel_2;
            let _e448 = textureLoad(localLightDataTexture, _e447, 0i);
            let _e450 = smokeNear_2;
            smokeNear_2 = (_e450 + (_e448 * _e446));
            let _e452 = share_1;
            let _e453 = texel_2;
            let _e455 = textureLoad(localLightDataTexture, (_e453 + vec2<i32>(1i, 0i)), 0i);
            let _e457 = smokeFar_2;
            smokeFar_2 = (_e457 + (_e455 * _e452));
            continue;
        } else {
            break;
        }
        continuing {
            let _e459 = n_1;
            n_1 = (_e459 + 1i);
        }
    }
    let _e461 = smokeNear_2;
    param_6 = _e461;
    let _e462 = smokeFar_2;
    param_7 = _e462;
    let _e463 = at_3;
    param_8 = _e463;
    let _e464 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e464;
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

    let _e283 = (*kind);
    if (abs((_e283 - 0.5f)) > 1f) {
        let _e290 = unnamed.localLights[1i][3u];
        let _e292 = (*i_2);
        let _e296 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e290) + (3i * (_e292 - i32(_e296))));
        let _e301 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e301;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e302 = local_10;
    more = _e302;
    phi_1956_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e305 = more[3u];
        phi_1956_ = (_e305 <= 0.5f);
    }
    let _e308 = phi_1956_;
    if _e308 {
        local_11 = 1f;
    } else {
        let _e310 = more[3u];
        let _e313 = (*p_3);
        let _e314 = (*position);
        let _e316 = (*i_2);
        param_10 = _e316;
        param_11 = (i32(_e310) - 1i);
        param_12 = (_e313 - _e314);
        let _e317 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e317;
    }
    let _e318 = local_11;
    seen = _e318;
    let _e319 = (*setting);
    if (_e319 <= 0.5f) {
        let _e321 = seen;
        return _e321;
    }
    let _e322 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e322);
    let _e325 = size[0u];
    edge = (_e325 / 6i);
    let _e327 = (*setting);
    slot = (i32(_e327) - 1i);
    let _e331 = size[1u];
    let _e332 = edge;
    rows = (_e331 / _e332);
    let _e334 = (*kind);
    let _e335 = (_e334 > 0.5f);
    phi_2009_ = _e335;
    if _e335 {
        let _e337 = more[2u];
        phi_2009_ = (_e337 <= 0f);
    }
    let _e340 = phi_2009_;
    if _e340 {
        local_12 = 0i;
    } else {
        let _e341 = (*p_3);
        let _e342 = (*position);
        param_13 = (_e341 - _e342);
        let _e344 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e344;
    }
    let _e345 = local_12;
    face = _e345;
    let _e346 = slot;
    let _e347 = rows;
    let _e349 = face;
    let _e351 = slot;
    let _e352 = rows;
    cell = vec2<i32>(((_e346 / _e347) + _e349), (_e351 - (i32(floor((f32(_e351) / f32(_e352)))) * _e352)));
    let _e364 = unnamed.localLights[0i][0u];
    let _e368 = cell[1u];
    let _e371 = cell[0u];
    at_4 = ((4i * i32(_e364)) + (4i * ((6i * _e368) + _e371)));
    let _e375 = at_4;
    param_14 = _e375;
    let _e376 = lightTexel_u0028_i1_u003b((&param_14));
    let _e377 = at_4;
    param_15 = (_e377 + 1i);
    let _e379 = lightTexel_u0028_i1_u003b((&param_15));
    let _e380 = at_4;
    param_16 = (_e380 + 2i);
    let _e382 = lightTexel_u0028_i1_u003b((&param_16));
    let _e383 = at_4;
    param_17 = (_e383 + 3i);
    let _e385 = lightTexel_u0028_i1_u003b((&param_17));
    let _e407 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e376.x, _e376.y, _e376.z, _e376.w), vec4<f32>(_e379.x, _e379.y, _e379.z, _e379.w), vec4<f32>(_e382.x, _e382.y, _e382.z, _e382.w), vec4<f32>(_e385.x, _e385.y, _e385.z, _e385.w)) * vec4<f32>(_e407.x, _e407.y, _e407.z, 1f));
    let _e414 = clip[3u];
    if (_e414 <= 0f) {
        let _e416 = seen;
        return _e416;
    }
    let _e417 = clip;
    let _e420 = clip[3u];
    q_2 = (_e417.xyz / vec3(_e420));
    let _e424 = q_2[2u];
    let _e425 = (_e424 < 0f);
    phi_2109_ = _e425;
    if !(_e425) {
        let _e428 = q_2[2u];
        phi_2109_ = (_e428 > 1f);
    }
    let _e431 = phi_2109_;
    phi_2120_ = _e431;
    if !(_e431) {
        let _e433 = q_2;
        phi_2120_ = any((abs(_e433.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e439 = phi_2120_;
    if _e439 {
        let _e440 = seen;
        return _e440;
    }
    let _e441 = q_2;
    uv_4 = ((_e441.xy * 0.5f) + vec2(0.5f));
    let _e447 = uv_4[1u];
    uv_4[1u] = (1f - _e447);
    let _e450 = uv_4;
    let _e451 = edge;
    let _e455 = edge;
    texel_3 = clamp(vec2<i32>((_e450 * f32(_e451))), vec2<i32>(0i, 0i), vec2((_e455 - 1i)));
    let _e460 = q_2[2u];
    let _e461 = edge;
    let _e462 = cell;
    let _e465 = texel_3;
    let _e467 = textureLoad(localShadowMapTexture, ((vec2(_e461) * _e462) + _e465), 0i);
    lit = step(_e460, _e467.x);
    let _e470 = seen;
    let _e471 = lit;
    let _e472 = (*setting);
    return (_e470 * mix(_e471, 1f, fract(_e472)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e255 = (*g);
    let _e256 = (*g);
    let _e259 = (*g);
    let _e261 = (*c_3);
    d = ((1f + (_e255 * _e256)) - ((2f * _e259) * _e261));
    let _e264 = (*g);
    let _e265 = (*g);
    let _e268 = d;
    let _e270 = d;
    return ((1f - (_e264 * _e265)) / ((12.566371f * _e268) * sqrt(_e270)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e258 = (*mean);
    even = length(_e258);
    let _e260 = (*g_1);
    let _e261 = even;
    let _e263 = (*ray_2);
    let _e264 = (*mean);
    let _e267 = even;
    param_18 = (_e260 * _e261);
    param_19 = (-(dot(_e263, _e264)) / max(_e267, 0.000001f));
    let _e270 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e270;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e257 = (*a_2);
    let _e258 = (*b);
    across = cross(_e257, _e258);
    let _e260 = across;
    sine = length(_e260);
    let _e262 = sine;
    if (_e262 > 0.0000001f) {
        let _e264 = across;
        let _e265 = sine;
        let _e266 = (*a_2);
        let _e267 = (*b);
        let _e271 = sine;
        local_13 = (_e264 * ((0.5f * atan2(_e265, dot(_e266, _e267))) / _e271));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e274 = local_13;
    return _e274;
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

    let _e282 = (*axis);
    let _e283 = (*offset);
    ahead = dot(_e282, _e283);
    let _e285 = (*offset);
    let _e286 = (*offset);
    d2_ = dot(_e285, _e286);
    let _e288 = ahead;
    if (_e288 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e290 = (*side_2);
    wide = length(_e290);
    let _e292 = (*rise);
    tall = length(_e292);
    let _e294 = d2_;
    let _e295 = wide;
    let _e296 = wide;
    let _e298 = tall;
    let _e299 = tall;
    if (_e294 > (400f * max((_e295 * _e296), (_e298 * _e299)))) {
        let _e304 = (*offset);
        let _e305 = ahead;
        let _e306 = d2_;
        let _e312 = d2_;
        return (vec4<f32>(_e304.x, _e304.y, _e304.z, (_e305 / _e306)) * inverseSqrt(_e312));
    }
    let _e315 = (*offset);
    let _e316 = (*side_2);
    let _e318 = wide;
    x = (dot(_e315, _e316) / _e318);
    let _e320 = (*offset);
    let _e321 = (*rise);
    let _e323 = tall;
    y = (dot(_e320, _e321) / _e323);
    let _e325 = x;
    let _e326 = wide;
    let _e328 = x;
    let _e329 = wide;
    u = vec2<f32>((_e325 - _e326), (_e328 + _e329));
    let _e332 = y;
    let _e333 = tall;
    let _e335 = y;
    let _e336 = tall;
    v = vec2<f32>((_e332 - _e333), (_e335 + _e336));
    let _e339 = u;
    across_1 = _e339.xyxy;
    let _e341 = v;
    up = _e341.xxyy;
    let _e343 = across_1;
    let _e344 = up;
    let _e346 = ahead;
    let _e347 = across_1;
    let _e348 = across_1;
    let _e350 = up;
    let _e351 = up;
    let _e354 = ahead;
    let _e355 = ahead;
    corner_1 = atan(((_e343 * _e344) / (sqrt((((_e347 * _e348) + (_e350 * _e351)) + vec4((_e354 * _e355)))) * _e346)));
    let _e364 = corner_1[0u];
    let _e366 = corner_1[1u];
    let _e369 = corner_1[2u];
    let _e372 = corner_1[3u];
    angle = max((((_e364 - _e366) - _e369) + _e372), 0.000000001f);
    let _e375 = (*offset);
    let _e376 = (*side_2);
    let _e378 = (*rise);
    a_3 = normalize(((_e375 - _e376) - _e378));
    let _e381 = (*offset);
    let _e382 = (*side_2);
    let _e384 = (*rise);
    b_1 = normalize(((_e381 + _e382) - _e384));
    let _e387 = (*offset);
    let _e388 = (*side_2);
    let _e390 = (*rise);
    c_4 = normalize(((_e387 + _e388) + _e390));
    let _e393 = (*offset);
    let _e394 = (*side_2);
    let _e396 = (*rise);
    d_1 = normalize(((_e393 - _e394) + _e396));
    let _e399 = a_3;
    param_20 = _e399;
    let _e400 = b_1;
    param_21 = _e400;
    let _e401 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e402 = b_1;
    param_22 = _e402;
    let _e403 = c_4;
    param_23 = _e403;
    let _e404 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e406 = c_4;
    param_24 = _e406;
    let _e407 = d_1;
    param_25 = _e407;
    let _e408 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e410 = d_1;
    param_26 = _e410;
    let _e411 = a_3;
    param_27 = _e411;
    let _e412 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e401 + _e404) + _e408) + _e412);
    let _e414 = flow;
    let _e415 = (*axis);
    let _e419 = flow;
    flow = (_e419 * select(1f, -1f, (dot(_e414, _e415) < 0f)));
    let _e421 = flow;
    let _e422 = angle;
    let _e423 = flow;
    let _e427 = (_e421 / vec3(max(_e422, length(_e423))));
    let _e428 = angle;
    let _e429 = (*size_1);
    return vec4<f32>(_e427.x, _e427.y, _e427.z, min((_e428 / _e429), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e258 = (*kind_1);
    if (abs((_e258 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e265 = unnamed.localLights[1i][3u];
    let _e267 = (*i_3);
    let _e271 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e265) + (3i * (_e267 - i32(_e271))));
    let _e276 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e276.y;
    let _e278 = power;
    if (_e278 == 0f) {
        local_14 = 1f;
    } else {
        let _e280 = (*d2_1);
        let _e282 = power;
        local_14 = pow(max(_e280, 0.0001f), _e282);
    }
    let _e284 = local_14;
    return _e284;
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

    let _e321 = unnamed.localLights[0i][0u];
    if (_e321 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e325 = unnamed.localLights[1i];
    grid = _e325;
    let _e328 = unnamed.localLights[2i];
    slices = _e328;
    let _e329 = (*range);
    let _e331 = slices[0u];
    if (_e329 <= _e331) {
        local_15 = 0i;
    } else {
        let _e333 = (*range);
        let _e335 = slices[0u];
        let _e339 = slices[1u];
        local_15 = i32(floor((log((_e333 / _e335)) * _e339)));
    }
    let _e343 = local_15;
    slice = _e343;
    let _e344 = slice;
    let _e346 = grid[2u];
    if (_e344 >= i32(_e346)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e349 = slice;
    let _e351 = grid[1u];
    let _e355 = (*tile)[1u];
    let _e358 = grid[0u];
    let _e362 = (*tile)[0u];
    cluster = ((((_e349 * i32(_e351)) + _e355) * i32(_e358)) + _e362);
    let _e365 = grid[3u];
    let _e367 = cluster;
    param_29 = (i32(_e365) + (_e367 / 2i));
    let _e370 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e370;
    let _e371 = cluster;
    if ((_e371 & 1i) == 0i) {
        let _e374 = ranges;
        local_16 = _e374.xy;
    } else {
        let _e376 = ranges;
        local_16 = _e376.zw;
    }
    let _e378 = local_16;
    entry = _e378;
    let _e380 = entry[0u];
    first_1 = i32(_e380);
    let _e383 = entry[1u];
    count_1 = i32(_e383);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e385 = k_1;
        let _e386 = count_1;
        if (_e385 < _e386) {
            let _e388 = first_1;
            let _e389 = k_1;
            item = (_e388 + _e389);
            let _e392 = slices[2u];
            let _e394 = item;
            param_30 = (i32(_e392) + (_e394 / 4i));
            let _e397 = lightTexel_u0028_i1_u003b((&param_30));
            let _e398 = item;
            let _e399 = (_e398 & 3i);
            i_4 = i32(select(select(select(_e397[0i], _e397[1i], (1i == _e399)), _e397[2i], (2i == _e399)), _e397[3i], (3i == _e399)));
            let _e415 = i_4;
            param_31 = (4i * _e415);
            let _e417 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e417;
            let _e418 = i_4;
            param_32 = ((4i * _e418) + 1i);
            let _e421 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e421;
            let _e422 = source;
            let _e424 = (*p_4);
            delta = (_e422.xyz - _e424);
            let _e426 = delta;
            let _e427 = delta;
            d2_2 = dot(_e426, _e427);
            let _e430 = source[3u];
            let _e432 = source[3u];
            r2_ = (_e430 * _e432);
            let _e434 = d2_2;
            let _e436 = d2_2;
            let _e437 = r2_;
            if ((_e434 <= 0.00000000000000000001f) || (_e436 >= _e437)) {
                continue;
            }
            let _e440 = delta;
            let _e441 = d2_2;
            toward = (_e440 * inverseSqrt(_e441));
            scattered = 0f;
            let _e444 = d2_2;
            let _e445 = r2_;
            ratio = (_e444 / _e445);
            let _e447 = ratio;
            let _e448 = ratio;
            cutoff = max(0f, (1f - (_e447 * _e448)));
            let _e452 = cutoff;
            let _e453 = cutoff;
            let _e455 = d2_2;
            let _e458 = i_4;
            param_33 = _e458;
            let _e460 = intensity[3u];
            param_34 = _e460;
            let _e461 = d2_2;
            param_35 = _e461;
            let _e462 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e452 * _e453) / max(_e455, 0.01f)) * _e462);
            let _e464 = i_4;
            param_36 = ((4i * _e464) + 3i);
            let _e467 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e467;
            let _e469 = grid[3u];
            let _e471 = i_4;
            let _e475 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e469) + (3i * (_e471 - i32(_e475))));
            let _e481 = intensity[3u];
            if (_e481 > 1.5f) {
                let _e483 = more_1;
                param_37 = _e483;
                let _e484 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e484.z;
            } else {
                local_17 = 0f;
            }
            let _e486 = local_17;
            size_2 = _e486;
            let _e487 = size_2;
            if (_e487 > 0f) {
                let _e489 = i_4;
                param_38 = ((4i * _e489) + 2i);
                let _e492 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e492.xyz;
                let _e494 = delta;
                let _e496 = more_1;
                param_39 = (_e496 + 1i);
                let _e498 = lightTexel_u0028_i1_u003b((&param_39));
                let _e499 = more_1;
                param_40 = (_e499 + 2i);
                let _e501 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e494);
                let _e502 = axis_1;
                param_42 = _e502;
                param_43 = _e498.xyz;
                param_44 = _e501.xyz;
                let _e505 = size_2;
                param_45 = _e505;
                let _e506 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e506;
                let _e508 = glow[3u];
                if (_e508 <= 0f) {
                    continue;
                }
                let _e510 = d2_2;
                let _e513 = glow[3u];
                let _e515 = attenuation;
                attenuation = (_e515 * (max(_e510, 0.01f) * _e513));
                let _e517 = (*g_2);
                param_46 = _e517;
                let _e518 = (*ray_3);
                param_47 = _e518;
                let _e519 = glow;
                param_48 = _e519.xyz;
                let _e521 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e521;
            } else {
                let _e523 = intensity[3u];
                if (_e523 > 0.5f) {
                    let _e525 = i_4;
                    param_49 = ((4i * _e525) + 2i);
                    let _e528 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e528;
                    let _e529 = cone;
                    let _e531 = toward;
                    angle_1 = dot(_e529.xyz, -(_e531));
                    let _e534 = angle_1;
                    let _e536 = cone[3u];
                    if (_e534 <= _e536) {
                        continue;
                    }
                    let _e539 = settings[0u];
                    let _e541 = cone[3u];
                    if (_e539 > _e541) {
                        let _e544 = cone[3u];
                        let _e546 = settings[0u];
                        let _e547 = angle_1;
                        let _e549 = attenuation;
                        attenuation = (_e549 * smoothstep(_e544, _e546, _e547));
                    }
                }
            }
            let _e552 = settings[2u];
            let _e553 = size_2;
            if (_e553 > 0f) {
                let _e555 = scattered;
                local_18 = _e555;
            } else {
                let _e556 = (*ray_3);
                let _e557 = toward;
                let _e559 = (*g_2);
                param_50 = _e559;
                param_51 = dot(_e556, _e557);
                let _e560 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e560;
            }
            let _e561 = local_18;
            let _e563 = attenuation;
            attenuation = (_e563 * (_e552 * _e561));
            let _e565 = attenuation;
            let _e566 = (_e565 > 0f);
            phi_2797_ = _e566;
            if _e566 {
                let _e568 = settings[1u];
                phi_2797_ = (_e568 > 0.5f);
            }
            let _e571 = phi_2797_;
            if _e571 {
                let _e572 = i_4;
                param_52 = _e572;
                let _e574 = settings[1u];
                param_53 = _e574;
                let _e576 = intensity[3u];
                param_54 = _e576;
                let _e577 = source;
                param_55 = _e577.xyz;
                let _e579 = (*p_4);
                param_56 = _e579;
                let _e580 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e581 = attenuation;
                attenuation = (_e581 * _e580);
            }
            let _e583 = intensity;
            let _e585 = attenuation;
            let _e587 = sum;
            sum = (_e587 + (_e583.xyz * _e585));
            continue;
        } else {
            break;
        }
        continuing {
            let _e589 = k_1;
            k_1 = (_e589 + 1i);
        }
    }
    let _e591 = sum;
    return _e591;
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

    let _e275 = unnamed_1.fogData[5i];
    let _e281 = unnamed.weatherData[1i][2u];
    let _e284 = unnamed.weatherData[3i];
    sky = ((_e275.xyz * 3.1415927f) + (_e284.xyz * _e281));
    let _e291 = unnamed_1.fogData[4i][1u];
    if (_e291 > 0f) {
        let _e296 = unnamed_1.fogData[4i][1u];
        let _e298 = (*p_5);
        param_57 = _e298;
        let _e299 = (*t);
        param_58 = _e299;
        let _e300 = (*tile_1);
        param_59 = _e300;
        let _e301 = (*ray_4);
        param_60 = _e301;
        param_61 = 0f;
        let _e302 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e304 = sky;
        sky = (_e304 + (_e302 * (_e296 * 4f)));
    }
    let _e307 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e307, 0f));
    let _e310 = lit_1;
    if (_e310 > 0f) {
        let _e312 = (*p_5);
        param_62 = _e312;
        let _e313 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e314 = (*p_5);
        param_63 = _e314;
        let _e315 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e317 = lit_1;
        lit_1 = (_e317 * (_e313 * _e315));
    }
    let _e319 = (*clouds);
    let _e320 = lit_1;
    if (_e319 && (_e320 > 0f)) {
        let _e323 = (*p_5);
        param_64 = _e323;
        let _e324 = (*l_1);
        param_65 = _e324;
        let _e326 = unnamed.cloudLayer;
        param_66 = _e326;
        let _e328 = unnamed.cloudMap;
        param_67 = _e328;
        let _e329 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e330 = lit_1;
        lit_1 = (_e330 * _e329);
    }
    let _e334 = unnamed.weatherData[20i];
    let _e336 = sky;
    let _e337 = (*sun);
    let _e338 = lit_1;
    let _e342 = unnamed_1.fogData[48i];
    return (_e334.xyz * (_e336 + (_e342.xyz * (_e337 * _e338))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e258 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e258);
    let _e260 = side_3;
    let _e262 = (*at_5);
    (*at_5) = (_e262 & vec2((_e260 - 1i)));
    let _e265 = (*layer_1);
    let _e266 = side_3;
    let _e272 = (*at_5)[0u];
    let _e277 = (*at_5)[1u];
    let _e279 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e265 * (_e266 >> u32(2i)))) + (_e272 >> u32(2i))), _e277), 0i);
    let _e281 = (*at_5)[0u];
    let _e282 = (_e281 & 3i);
    return select(select(select(_e279[0i], _e279[1i], (1i == _e282)), _e279[2i], (2i == _e282)), _e279[3i], (3i == _e282));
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

    let _e273 = (*layer_2);
    if (_e273 == 0i) {
        let _e278 = unnamed.rainMap[2i][2u];
        local_19 = _e278;
    } else {
        let _e282 = unnamed.rainMap[2i][3u];
        local_19 = _e282;
    }
    let _e283 = local_19;
    if (_e283 < 0.5f) {
        return 0f;
    }
    let _e285 = (*layer_2);
    let _e288 = unnamed.rainMap[_e285];
    window = _e288;
    let _e289 = (*p_6);
    let _e291 = window;
    let _e294 = (*p_6)[1u];
    let _e300 = unnamed.rainMap[2i][0u];
    let _e303 = (*n_2);
    at_6 = ((((_e289.xz + (_e291.zw * _e294)) / vec2(_e300)) + (_e303.xz * 1.5f)) - vec2(0.5f));
    let _e310 = (*p_6)[1u];
    let _e314 = unnamed.rainMap[2i][0u];
    let _e317 = (*n_2)[1u];
    height = (_e310 + ((1.5f * _e314) * _e317));
    let _e320 = at_6;
    first_2 = floor(_e320);
    let _e322 = first_2;
    let _e323 = window;
    inside_1 = (_e322 - _e323.xy);
    let _e326 = inside_1;
    let _e328 = any((_e326 < vec2<f32>(0f, 0f)));
    phi_831_ = _e328;
    if !(_e328) {
        let _e330 = inside_1;
        let _e334 = unnamed.rainMap[2i][1u];
        phi_831_ = any((_e330 >= vec2((_e334 - 1f))));
    }
    let _e340 = phi_831_;
    if _e340 {
        return 0f;
    }
    let _e341 = first_2;
    texel_4 = vec2<i32>(_e341);
    let _e343 = at_6;
    let _e344 = first_2;
    f_3 = (_e343 - _e344);
    let _e346 = texel_4;
    param_68 = _e346;
    let _e347 = (*layer_2);
    param_69 = _e347;
    let _e348 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e349 = texel_4;
    param_70 = (_e349 + vec2<i32>(1i, 0i));
    let _e351 = (*layer_2);
    param_71 = _e351;
    let _e352 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e353 = texel_4;
    param_72 = (_e353 + vec2<i32>(0i, 1i));
    let _e355 = (*layer_2);
    param_73 = _e355;
    let _e356 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e357 = texel_4;
    param_74 = (_e357 + vec2<i32>(1i, 1i));
    let _e359 = (*layer_2);
    param_75 = _e359;
    let _e360 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e348, _e352, _e356, _e360);
    let _e362 = above;
    let _e363 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e362 > vec4(_e363)));
    let _e368 = covered[0u];
    let _e370 = covered[1u];
    let _e372 = f_3[0u];
    let _e375 = covered[2u];
    let _e377 = covered[3u];
    let _e379 = f_3[0u];
    let _e382 = f_3[1u];
    return mix(mix(_e368, _e370, _e372), mix(_e375, _e377, _e379), _e382);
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

    let _e266 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e266);
    let _e270 = unnamed.weatherData[2i];
    let _e275 = unnamed.weatherData[3i][3u];
    slant = (_e270.xy / vec2(max(_e275, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e279 = i_5;
        if (_e279 < 8i) {
            let _e281 = i_5;
            let _e282 = count_2;
            if (_e281 >= _e282) {
                break;
            }
            let _e284 = i_5;
            let _e289 = unnamed.weatherData[(4i + (2i * _e284))];
            lo = _e289.xyz;
            let _e291 = i_5;
            let _e296 = unnamed.weatherData[(5i + (2i * _e291))];
            hi = _e296.xyz;
            let _e299 = lo[1u];
            let _e301 = (*p_7)[1u];
            h_1 = (_e299 - _e301);
            let _e303 = h_1;
            if (_e303 < 0f) {
                continue;
            }
            let _e305 = (*p_7);
            let _e307 = slant;
            let _e308 = h_1;
            q_3 = (_e305.xz - (_e307 * _e308));
            let _e312 = q_3[0u];
            let _e314 = lo[0u];
            let _e317 = hi[0u];
            let _e319 = q_3[0u];
            let _e323 = q_3[1u];
            let _e325 = lo[2u];
            let _e328 = hi[2u];
            let _e330 = q_3[1u];
            inside_2 = min(min((_e312 - _e314), (_e317 - _e319)), min((_e323 - _e325), (_e328 - _e330)));
            let _e334 = h_1;
            edge_1 = (0.08f + (0.03f * _e334));
            let _e337 = cover;
            let _e338 = edge_1;
            let _e340 = edge_1;
            let _e341 = inside_2;
            cover = max(_e337, smoothstep(-(_e338), _e340, _e341));
            continue;
        } else {
            break;
        }
        continuing {
            let _e344 = i_5;
            i_5 = (_e344 + 1i);
        }
    }
    let _e346 = cover;
    return _e346;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e258 = (*p_8);
    param_76 = _e258;
    let _e259 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e260 = (*p_8);
    param_77 = _e260;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e261 = (*layer_3);
    param_79 = _e261;
    let _e262 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e259, _e262);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e254 = (*p_9);
    a_4 = fract((_e254.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e258 = a_4;
    let _e259 = a_4;
    let _e264 = a_4;
    a_4 = (_e264 + vec3(dot(_e258, (_e259.yzx + vec3(33.33f)))));
    let _e268 = a_4[0u];
    let _e270 = a_4[1u];
    let _e273 = a_4[2u];
    return fract(((_e268 + _e270) * _e273));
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
    let _e342 = unnamed.weatherData[21i][0u];
    rain = _e342;
    let _e346 = unnamed.weatherData[21i][1u];
    snow = _e346;
    let _e350 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e350) * 1.001f), 1f);
    let _e357 = unnamed.weatherData[21i][2u];
    deep = (floor(_e357) / 16f);
    let _e363 = unnamed.weatherData[21i][3u];
    varied = _e363;
    let _e364 = (*ray_5);
    let _e366 = (*ray_5);
    flat2_ = dot(_e364.xz, _e366.xz);
    let _e369 = rain;
    let _e370 = snow;
    let _e373 = flat2_;
    if (((_e369 + _e370) <= 0f) || (_e373 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e376 = flat2_;
    flatLength = sqrt(_e376);
    let _e379 = (*ray_5)[2u];
    let _e381 = (*ray_5)[0u];
    angle_2 = atan2(_e379, _e381);
    let _e384 = (*ray_5)[2u];
    let _e387 = (*ray_5)[0u];
    let _e389 = flatLength;
    tangent = (vec2<f32>(-(_e384), _e387) / vec2(_e389));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e392 = layer_4;
        if (_e392 < 6i) {
            let _e394 = layer_4;
            radius = (1.5f * exp2(f32(_e394)));
            let _e398 = radius;
            let _e399 = flatLength;
            t_1 = (_e398 / _e399);
            let _e401 = t_1;
            let _e402 = (*dist);
            if (_e401 >= _e402) {
                break;
            }
            let _e404 = (*eye);
            let _e405 = (*ray_5);
            let _e406 = t_1;
            p_10 = (_e404 + (_e405 * _e406));
            let _e409 = angle_2;
            let _e410 = radius;
            u_1 = (_e409 * _e410);
            let _e412 = layer_4;
            seed = (f32(_e412) * 13.7f);
            let _e416 = p_10[1u];
            let _e418 = (*eye)[1u];
            let _e422 = unnamed.weatherData[2i];
            let _e424 = tangent;
            lean = ((_e416 - _e418) * dot(_e422.xy, _e424));
            let _e428 = p_10[1u];
            let _e430 = (*eye)[1u];
            let _e434 = unnamed.weatherData[2i];
            let _e436 = (*ray_5);
            let _e440 = flatLength;
            let _e441 = radius;
            turn = (((_e428 - _e430) * dot(_e434.xy, _e436.xz)) / (_e440 * _e441));
            let _e444 = covered_1;
            let _e446 = (*clearing);
            let _e448 = t_1;
            let _e449 = (*limit);
            seen_1 = ((1f - _e444) * pow(max(_e446, 0.000001f), min((_e448 / _e449), 1f)));
            let _e454 = rain;
            if (_e454 > 0f) {
                let _e456 = layer_4;
                off = (f32(_e456) / 5f);
                let _e459 = heavy;
                let _e462 = off;
                let _e464 = deep;
                streak = mix((0.5f + (0.55f * _e459)), mix(0.24f, 0.85f, _e462), _e464);
                let _e466 = radius;
                let _e468 = deep;
                let _e470 = radius;
                let _e473 = heavy;
                around = floor(((6.2831855f * _e466) / ((0.09f + (mix(0.02f, 0.014f, _e468) * _e470)) / (1f + (0.8f * _e473)))));
                let _e479 = radius;
                let _e481 = around;
                width = ((6.2831855f * _e479) / _e481);
                let _e483 = u_1;
                let _e484 = lean;
                let _e487 = width;
                x_1 = ((_e483 + (_e484 / 9f)) / _e487);
                let _e489 = x_1;
                let _e490 = floor(_e489);
                let _e491 = around;
                column = (_e490 - (floor((_e490 / _e491)) * _e491));
                let _e497 = p_10[1u];
                let _e498 = (*time_1);
                let _e502 = column;
                let _e503 = seed;
                param_80 = vec2<f32>(_e502, (_e503 + 5.3f));
                let _e506 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e497 + (9f * _e498)) / 1.2f) + _e506);
                let _e508 = column;
                let _e509 = y_1;
                let _e512 = seed;
                cell_1 = (vec2<f32>(_e508, floor(_e509)) + vec2(_e512));
                let _e515 = angle_2;
                let _e517 = (*time_1);
                let _e520 = seed;
                let _e525 = angle_2;
                let _e527 = (*time_1);
                let _e530 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e515) + (0.5f * _e517)) + _e520)))) + (0.22f * sin((((5f * _e525) - (0.8f * _e527)) + (2f * _e530)))));
                let _e536 = cell_1;
                param_81 = _e536;
                let _e537 = hash21_u0028_vf2_u003b((&param_81));
                let _e538 = rain;
                let _e539 = curtain;
                let _e542 = off;
                let _e545 = deep;
                if (_e537 < (_e538 * mix(1f, mix(0.55f, (0.5f + (0.8f * _e539)), smoothstep(0f, 0.6f, _e542)), _e545))) {
                    let _e549 = radius;
                    let _e552 = heavy;
                    let _e556 = radius;
                    let _e559 = deep;
                    real = mix(((0.0015f + (0.0005f * _e549)) * (1f + (0.5f * _e552))), (0.0017f + (0.0006f * _e556)), _e559);
                    let _e561 = real;
                    let _e562 = (*pixelAngle);
                    let _e563 = t_1;
                    let _e566 = width;
                    drawn = min(max(_e561, (_e562 * _e563)), (0.2f * _e566));
                    let _e569 = x_1;
                    let _e572 = cell_1;
                    param_82 = (_e572 + vec2(3.1f));
                    let _e575 = hash21_u0028_vf2_u003b((&param_82));
                    let _e579 = width;
                    let _e581 = drawn;
                    across_2 = ((abs(((fract(_e569) - 0.2f) - (0.6f * _e575))) * _e579) / _e581);
                    let _e583 = streak;
                    let _e584 = cell_1;
                    param_83 = (_e584 + vec2(5.9f));
                    let _e587 = hash21_u0028_vf2_u003b((&param_83));
                    let _e590 = deep;
                    long = (_e583 * mix(1f, (0.6f + (0.8f * _e587)), _e590));
                    let _e593 = y_1;
                    let _e595 = cell_1;
                    param_84 = (_e595 + vec2(7.7f));
                    let _e598 = hash21_u0028_vf2_u003b((&param_84));
                    let _e599 = long;
                    let _e605 = long;
                    along = (((fract(_e593) - (_e598 * (1f - (_e599 / 1.2f)))) * 1.2f) / _e605);
                    let _e607 = across_2;
                    let _e610 = along;
                    let _e612 = along;
                    let _e617 = real;
                    let _e618 = drawn;
                    a_5 = ((max((1f - _e607), 0f) * clamp(((5f * _e610) * (1f - _e612)), 0f, 1f)) * min((_e617 / _e618), 1f));
                    let _e622 = off;
                    let _e625 = deep;
                    let _e628 = cell_1;
                    param_85 = (_e628 + vec2(11.9f));
                    let _e631 = hash21_u0028_vf2_u003b((&param_85));
                    let _e634 = radius;
                    let _e636 = (*dist);
                    let _e637 = t_1;
                    let _e641 = turn;
                    let _e647 = a_5;
                    a_5 = (_e647 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e622)), _e625)) * (0.5f + _e631)) * smoothstep(0f, (0.1f * _e634), (_e636 - _e637))) * smoothstep(0.1f, 0.4f, abs((1f - (_e641 / 9f))))));
                    let _e649 = a_5;
                    let _e650 = (_e649 > 0f);
                    phi_4032_ = _e650;
                    if _e650 {
                        let _e651 = p_10;
                        param_86 = _e651;
                        param_87 = 0i;
                        let _e652 = airCover_u0028_vf3_u003b_i1_u003b((&param_86), (&param_87));
                        phi_4032_ = (_e652 <= 0.5f);
                    }
                    let _e655 = phi_4032_;
                    if _e655 {
                        let _e656 = a_5;
                        let _e657 = seen_1;
                        let _e659 = p_10;
                        param_88 = _e659;
                        let _e660 = t_1;
                        param_89 = _e660;
                        let _e661 = (*ray_5);
                        param_90 = _e661;
                        let _e662 = (*l_2);
                        param_91 = _e662;
                        let _e663 = (*time_1);
                        param_92 = _e663;
                        let _e664 = (*tile_2);
                        param_93 = _e664;
                        let _e665 = (*clouds_1);
                        param_94 = _e665;
                        param_95 = 0.6f;
                        let _e666 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94), (&param_95));
                        let _e668 = (*glow_1);
                        (*glow_1) = (_e668 + (_e666 * (_e656 * _e657)));
                    }
                }
            }
            let _e670 = snow;
            let _e671 = (_e670 > 0f);
            phi_4066_ = _e671;
            if _e671 {
                let _e672 = layer_4;
                let _e673 = varied;
                phi_4066_ = (_e672 < select(4i, 6i, (_e673 > 0f)));
            }
            let _e678 = phi_4066_;
            if _e678 {
                fall = 1.4f;
                let _e679 = u_1;
                let _e680 = lean;
                let _e681 = fall;
                x_2 = (_e679 + (_e680 / _e681));
                let _e685 = p_10[1u];
                let _e686 = fall;
                let _e687 = (*time_1);
                y_2 = (_e685 + (_e686 * _e687));
                let _e690 = varied;
                let _e691 = y_2;
                let _e693 = (*time_1);
                let _e696 = seed;
                let _e700 = u_1;
                let _e702 = (*time_1);
                let _e705 = seed;
                let _e712 = x_2;
                x_2 = (_e712 + (_e690 * ((0.32f * sin((((0.9f * _e691) - (0.5f * _e693)) + _e696))) + (0.18f * sin((((1.7f * _e700) + (0.8f * _e702)) + (2f * _e705)))))));
                let _e714 = x_2;
                let _e715 = y_2;
                let _e720 = seed;
                cell_2 = ((floor((vec2<f32>(_e714, _e715) / vec2(0.35f))) + vec2(_e720)) + vec2(41f));
                let _e725 = cell_2;
                param_96 = _e725;
                let _e726 = hash21_u0028_vf2_u003b((&param_96));
                let _e727 = snow;
                if (_e726 < _e727) {
                    let _e729 = x_2;
                    let _e730 = y_2;
                    let _e737 = cell_2;
                    param_97 = (_e737 + vec2(1.3f));
                    let _e740 = hash21_u0028_vf2_u003b((&param_97));
                    let _e741 = cell_2;
                    param_98 = (_e741 + vec2(9.1f));
                    let _e744 = hash21_u0028_vf2_u003b((&param_98));
                    center = (((floor((vec2<f32>(_e729, _e730) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e740, _e744) * 0.6f)) * 0.35f);
                    let _e749 = (*time_1);
                    let _e751 = cell_2;
                    param_99 = (_e751 + vec2(4.4f));
                    let _e754 = hash21_u0028_vf2_u003b((&param_99));
                    let _e760 = center[0u];
                    center[0u] = (_e760 + (0.06f * sin(((_e749 * 1.7f) + (6.28f * _e754)))));
                    let _e763 = cell_2;
                    param_100 = (_e763 + vec2(6.2f));
                    let _e766 = hash21_u0028_vf2_u003b((&param_100));
                    other = _e766;
                    let _e767 = layer_4;
                    near = select(0f, 1f, (_e767 < 2i));
                    let _e770 = radius;
                    let _e773 = other;
                    let _e775 = other;
                    let _e778 = near;
                    let _e781 = varied;
                    let _e784 = varied;
                    let _e786 = (*pixelAngle);
                    let _e788 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e770)) * mix(1f, ((0.3f + ((1.1f * _e773) * _e775)) + (0.35f * _e778)), _e781)), (((0.7f * _e784) * _e786) * _e788));
                    let _e791 = x_2;
                    let _e792 = y_2;
                    let _e794 = center;
                    let _e797 = size_3;
                    r = (length((vec2<f32>(_e791, _e792) - _e794)) / _e797);
                    let _e799 = near;
                    let _e802 = varied;
                    let _e804 = r;
                    let _e807 = near;
                    let _e810 = varied;
                    let _e813 = turn;
                    let _e814 = fall;
                    a_6 = (((1f - smoothstep(mix(0.5f, (0.35f - (0.35f * _e799)), _e802), 1f, _e804)) * mix(0.85f, (0.8f - (0.4f * _e807)), _e810)) * smoothstep(0.1f, 0.4f, abs((1f - (_e813 / _e814)))));
                    let _e820 = a_6;
                    let _e821 = (_e820 > 0f);
                    phi_4249_ = _e821;
                    if _e821 {
                        let _e822 = p_10;
                        param_101 = _e822;
                        param_102 = 1i;
                        let _e823 = airCover_u0028_vf3_u003b_i1_u003b((&param_101), (&param_102));
                        phi_4249_ = (_e823 <= 0.5f);
                    }
                    let _e826 = phi_4249_;
                    if _e826 {
                        let _e827 = a_6;
                        let _e828 = covered_1;
                        let _e832 = p_10;
                        param_103 = _e832;
                        let _e833 = t_1;
                        param_104 = _e833;
                        let _e834 = (*ray_5);
                        param_105 = _e834;
                        let _e835 = (*l_2);
                        param_106 = _e835;
                        let _e836 = (*time_1);
                        param_107 = _e836;
                        let _e837 = (*tile_2);
                        param_108 = _e837;
                        let _e838 = (*clouds_1);
                        param_109 = _e838;
                        param_110 = 1f;
                        let _e839 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109), (&param_110));
                        let _e841 = sum_1;
                        sum_1 = (_e841 + (_e839 * ((_e827 * (1f - _e828)) * 0.9f)));
                        let _e843 = a_6;
                        let _e844 = covered_1;
                        let _e847 = covered_1;
                        covered_1 = (_e847 + (_e843 * (1f - _e844)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e849 = layer_4;
            layer_4 = (_e849 + 1i);
        }
    }
    let _e851 = sum_1;
    let _e852 = covered_1;
    return vec4<f32>(_e851.x, _e851.y, _e851.z, _e852);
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

    let _e267 = (*p_11)[1u];
    let _e271 = unnamed_1.fogData[6i][0u];
    let _e276 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e267 - _e271) / _e276);
    let _e278 = h_2;
    let _e280 = h_2;
    if ((_e278 <= 0f) || (_e280 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e284 = (*p_11)[0u];
    let _e288 = unnamed_1.fogData[7i][0u];
    let _e291 = (*p_11)[1u];
    let _e295 = unnamed_1.fogData[6i][0u];
    let _e298 = (*p_11)[2u];
    let _e302 = unnamed_1.fogData[7i][1u];
    let _e308 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e284 - _e288), (_e291 - _e295), (_e298 - _e302)) / vec3(_e308));
    let _e311 = q_4;
    let _e313 = (_e311.xz * 0.23f);
    let _e317 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e313.x, _e313.y, 0.13f), 0f);
    let _e320 = q_4;
    let _e323 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e320.xz) * 0.57f);
    let _e327 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e323.x, _e323.y, 0.71f), 0f);
    field = ((0.62f * _e317.w) + (0.38f * _e327.w));
    let _e331 = field;
    let _e335 = unnamed_1.fogData[50i][0u];
    let _e340 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e331 - _e335) * _e340), 0f, 1f);
    let _e343 = place;
    if (_e343 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e345 = place;
    let _e349 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e345 * mix(0.25f, 0.75f, _e349)));
    let _e353 = h_2;
    let _e354 = top;
    y_3 = (_e353 / _e354);
    let _e356 = y_3;
    if (_e356 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e361 = unnamed_1.fogData[49i][0u];
    let _e363 = h_2;
    spread = (smoothstep(0.55f, 1f, _e361) * smoothstep(0.6f, 0.85f, _e363));
    let _e366 = h_2;
    let _e370 = unnamed_1.fogData[49i][0u];
    let _e375 = unnamed_1.fogData[49i][0u];
    let _e377 = q_4;
    let _e379 = (_e377.xz * 0.9f);
    let _e383 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e379.x, _e379.y, 0.37f), 0f);
    fold = (_e366 - (((0.1f * _e370) * _e375) * _e383.x));
    let _e387 = place;
    let _e389 = spread;
    let _e390 = place;
    let _e393 = y_3;
    let _e394 = y_3;
    let _e401 = unnamed_1.fogData[49i][0u];
    let _e406 = unnamed_1.fogData[49i][0u];
    let _e409 = fold;
    body = ((mix(sqrt(_e387), 1f, (_e389 * _e390)) * (1f - (_e393 * _e394))) * smoothstep(0f, (0.05f + ((0.12f * _e401) * _e406)), _e409));
    let _e412 = body;
    if (_e412 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e417 = unnamed_1.fogData[49i][1u];
    let _e420 = q_4[1u];
    q_4[1u] = (_e420 - (0.1f * _e417));
    let _e423 = body;
    let _e424 = q_4;
    let _e426 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e424 * 0.62f), 0f);
    left = (_e423 - (0.7f * (1f - _e426.x)));
    let _e431 = left;
    if (_e431 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e433 = (*detail);
    if (_e433 > 0i) {
        let _e435 = (*detail);
        if (_e435 > 1i) {
            let _e437 = q_4;
            let _e439 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e437 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e439.y);
        } else {
            local_20 = 0.45f;
        }
        let _e442 = local_20;
        let _e444 = left;
        left = (_e444 - (0.3f * _e442));
    }
    let _e449 = unnamed_1.fogData[6i][3u];
    let _e450 = left;
    let _e457 = unnamed_1.fogData[49i][0u];
    let _e460 = h_2;
    density = ((_e449 * clamp((7f * _e450), 0f, 1f)) * mix((0.6f - (0.35f * _e457)), 1f, smoothstep(0f, 0.3f, _e460)));
    let _e464 = density;
    let _e469 = unnamed_1.fogData[6i][3u];
    let _e473 = unnamed_1.fogData[6i][1u];
    let _e475 = top;
    let _e476 = h_2;
    let _e479 = place;
    return vec2<f32>(max(_e464, 0f), (((_e469 * _e473) * (_e475 - _e476)) * _e479));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e255 = (*g_3);
    let _e256 = (*g_3);
    let _e259 = (*g_3);
    let _e261 = (*c_5);
    d_2 = ((1f + (_e255 * _e256)) - ((2f * _e259) * _e261));
    let _e264 = (*g_3);
    let _e265 = (*g_3);
    let _e268 = d_2;
    let _e270 = d_2;
    return ((1f - (_e264 * _e265)) / ((12.566371f * _e268) * sqrt(_e270)));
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

    let _e305 = unnamed_1.fogData[1i];
    let _e309 = unnamed_1.fogData[1i];
    if (dot(_e305.xyz, _e309.xyz) > 0.000000000001f) {
        let _e315 = unnamed_1.fogData[1i];
        local_21 = normalize(_e315.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e318 = local_21;
    l_3 = _e318;
    let _e322 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e322)));
    let _e326 = (*ray_6);
    let _e327 = l_3;
    facing = dot(_e326, _e327);
    let _e330 = l_3[1u];
    if (_e330 > 0f) {
        let _e335 = unnamed_1.fogData[4i][0u];
        let _e339 = unnamed_1.fogData[48i];
        let _e343 = l_3[1u];
        local_22 = ((_e339.xyz * (3.1415927f * _e335)) * smoothstep(0f, 0.02f, _e343));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e346 = local_22;
    sun_1 = _e346;
    let _e348 = (*span)[1u];
    let _e350 = (*span)[0u];
    reach = (_e348 - _e350);
    let _e353 = (*span)[1u];
    let _e355 = (*span)[0u];
    let _e357 = (*span)[1u];
    ratio_1 = clamp((_e353 / max(_e355, (0.02f * _e357))), 1.01f, 50f);
    let _e363 = (*span)[0u];
    let _e364 = reach;
    let _e365 = ratio_1;
    behind = (_e363 - (_e364 / (_e365 - 1f)));
    let _e369 = ratio_1;
    let _e370 = steps;
    grow = (pow(_e369, (1f / _e370)) - 1f);
    let _e375 = (*span)[0u];
    let _e376 = (*offset_1);
    let _e378 = (*span)[0u];
    let _e379 = behind;
    let _e382 = grow;
    t_2 = (_e375 + ((_e376 * (_e378 - _e379)) * _e382));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_111 = 0.78f;
    let _e385 = facing;
    param_112 = _e385;
    let _e386 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
    param_113 = -0.25f;
    let _e388 = facing;
    param_114 = _e388;
    let _e389 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_113), (&param_114));
    param_115 = 0.4f;
    let _e392 = facing;
    param_116 = _e392;
    let _e393 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_115), (&param_116));
    param_117 = -0.12f;
    let _e395 = facing;
    param_118 = _e395;
    let _e396 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_117), (&param_118));
    round_ = vec3<f32>(((0.68f * _e386) + (0.32f * _e389)), ((0.68f * _e393) + (0.32f * _e396)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e400 = k_2;
        if (_e400 < 640i) {
            let _e402 = t_2;
            let _e404 = (*span)[1u];
            let _e406 = clear;
            if ((_e402 >= _e404) || (_e406 < 0.01f)) {
                break;
            }
            let _e409 = t_2;
            let _e410 = behind;
            let _e412 = grow;
            dt = ((_e409 - _e410) * _e412);
            let _e414 = (*eye_1);
            let _e415 = (*ray_6);
            let _e416 = t_2;
            p_12 = (_e414 + (_e415 * _e416));
            let _e419 = inside_3;
            if (_e419 == 0i) {
                let _e421 = p_12;
                param_119 = _e421;
                param_120 = 0i;
                let _e422 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_119), (&param_120));
                if (_e422.x <= 0f) {
                    let _e425 = dt;
                    let _e426 = t_2;
                    t_2 = (_e426 + _e425);
                } else {
                    inside_3 = 8i;
                    let _e428 = t_2;
                    let _e429 = dt;
                    let _e433 = (*span)[0u];
                    let _e434 = (*offset_1);
                    let _e436 = dt;
                    t_2 = max((_e428 - (0.75f * _e429)), (_e433 + ((_e434 * 0.25f) * _e436)));
                }
                continue;
            }
            let _e440 = dt;
            let _e443 = (*span)[1u];
            let _e444 = t_2;
            dt = min((0.25f * _e440), (_e443 - _e444));
            let _e447 = t_2;
            let _e448 = behind;
            let _e451 = grow;
            let _e453 = t_2;
            t_2 = (_e453 + ((0.25f * (_e447 - _e448)) * _e451));
            let _e455 = p_12;
            param_121 = _e455;
            param_122 = 2i;
            let _e456 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_121), (&param_122));
            here = _e456;
            let _e458 = here[0u];
            density_1 = _e458;
            let _e459 = density_1;
            if (_e459 > 0f) {
                local_23 = 8i;
            } else {
                let _e461 = inside_3;
                local_23 = (_e461 - 1i);
            }
            let _e463 = local_23;
            inside_3 = _e463;
            let _e464 = density_1;
            if (_e464 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e469 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e469);
            let _e472 = sun_1[0u];
            let _e474 = sun_1[1u];
            let _e477 = sun_1[2u];
            if (((_e472 + _e474) + _e477) > 0f) {
                n_3 = 0i;
                loop {
                    let _e480 = n_3;
                    if (_e480 < 6i) {
                        let _e482 = p_12;
                        let _e483 = l_3;
                        let _e484 = at_7;
                        let _e485 = stride;
                        let _e490 = n_3;
                        param_123 = (_e482 + (_e483 * (_e484 + (0.5f * _e485))));
                        param_124 = select(1i, 2i, (_e490 < 2i));
                        let _e493 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_123), (&param_124));
                        let _e495 = stride;
                        let _e497 = depth_2;
                        depth_2 = (_e497 + (_e493.x * _e495));
                        let _e499 = stride;
                        let _e500 = at_7;
                        at_7 = (_e500 + _e499);
                        let _e502 = stride;
                        stride = (_e502 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e504 = n_3;
                        n_3 = (_e504 + 1i);
                    }
                }
            }
            let _e506 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e506))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e511 = sun_1;
            let _e512 = beam;
            let _e513 = round_;
            lit_2 = (_e511 * dot(_e512, _e513));
            let _e518 = unnamed_1.fogData[5i];
            let _e522 = unnamed_1.fogData[52i];
            let _e526 = here[1u];
            let _e532 = lit_2;
            lit_2 = (_e532 + ((_e518.xyz + _e522.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e526))))));
            let _e534 = density_1;
            let _e536 = dt;
            pass_ = exp((-(_e534) * _e536));
            let _e539 = clear;
            let _e540 = pass_;
            share_2 = (_e539 * (1f - _e540));
            let _e543 = share_2;
            let _e544 = lit_2;
            let _e546 = light_1;
            light_1 = (_e546 + (_e544 * _e543));
            let _e548 = share_2;
            let _e549 = p_12;
            let _e550 = (*eye_1);
            let _e553 = far;
            far = (_e553 + (_e548 * distance(_e549, _e550)));
            let _e555 = pass_;
            let _e556 = clear;
            clear = (_e556 * _e555);
            continue;
        } else {
            break;
        }
        continuing {
            let _e558 = k_2;
            k_2 = (_e558 + 1i);
        }
    }
    let _e560 = clear;
    cover_1 = (1f - _e560);
    let _e562 = cover_1;
    if (_e562 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e564 = far;
    let _e565 = cover_1;
    let _e570 = unnamed_1.fogData[49i][2u];
    away = ((_e564 / _e565) / _e570);
    let _e572 = away;
    let _e574 = away;
    let _e577 = away;
    seen_2 = (exp(((-6f * _e572) * _e574)) * (1f - smoothstep(0.75f, 1f, _e577)));
    let _e581 = light_1;
    let _e582 = seen_2;
    let _e583 = (_e581 * _e582);
    let _e584 = cover_1;
    let _e585 = seen_2;
    return vec4<f32>(_e583.x, _e583.y, _e583.z, (1f - (_e584 * _e585)));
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

    let _e265 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e265));
    let _e268 = (*uv_5);
    let _e269 = size_4;
    at_8 = ((_e268 * _e269) - vec2(0.5f));
    let _e273 = at_8;
    f_4 = fract(_e273);
    let _e275 = f_4;
    let _e276 = at_8;
    at_8 = (_e276 - _e275);
    let _e278 = f_4;
    g_4 = (vec2(1f) - _e278);
    let _e281 = g_4;
    let _e282 = g_4;
    let _e284 = g_4;
    a_7 = (((_e281 * _e282) * _e284) / vec2(6f));
    let _e288 = f_4;
    let _e290 = f_4;
    let _e292 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e288 * 0.5f) * _e290) * (vec2(2f) - _e292)));
    let _e298 = f_4;
    let _e299 = f_4;
    let _e301 = f_4;
    d_3 = (((_e298 * _e299) * _e301) / vec2(6f));
    let _e305 = a_7;
    let _e308 = b_2;
    let _e310 = d_3;
    c_6 = (((vec2(1f) - _e305) - _e308) - _e310);
    let _e312 = a_7;
    let _e313 = b_2;
    low = (_e312 + _e313);
    let _e315 = c_6;
    let _e316 = d_3;
    high = (_e315 + _e316);
    let _e318 = at_8;
    let _e321 = b_2;
    let _e322 = low;
    let _e325 = size_4;
    first_3 = (((_e318 - vec2(0.5f)) + (_e321 / _e322)) / _e325);
    let _e327 = at_8;
    let _e330 = d_3;
    let _e331 = high;
    let _e334 = size_4;
    second = (((_e327 + vec2(1.5f)) + (_e330 / _e331)) / _e334);
    let _e337 = low[1u];
    let _e339 = low[0u];
    let _e340 = first_3;
    let _e341 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e340, 0f);
    let _e344 = high[0u];
    let _e346 = second[0u];
    let _e348 = first_3[1u];
    let _e350 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e346, _e348), 0f);
    let _e355 = high[1u];
    let _e357 = low[0u];
    let _e359 = first_3[0u];
    let _e361 = second[1u];
    let _e363 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e359, _e361), 0f);
    let _e366 = high[0u];
    let _e367 = second;
    let _e368 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e367, 0f);
    return ((((_e341 * _e339) + (_e350 * _e344)) * _e337) + (((_e363 * _e357) + (_e368 * _e366)) * _e355));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e262 = unnamed_1.fogData[6i][0u];
    let _e264 = (*eye_2)[1u];
    low_1 = (_e262 - _e264);
    let _e266 = low_1;
    let _e270 = unnamed_1.fogData[6i][1u];
    high_1 = (_e266 + _e270);
    let _e273 = (*ray_7)[1u];
    if (abs(_e273) < 0.00001f) {
        let _e276 = low_1;
        let _e278 = high_1;
        if ((_e276 < 0f) && (_e278 > 0f)) {
            let _e284 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e284);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e286 = local_24;
        return _e286;
    }
    let _e287 = low_1;
    let _e289 = (*ray_7)[1u];
    a_8 = (_e287 / _e289);
    let _e291 = high_1;
    let _e293 = (*ray_7)[1u];
    b_3 = (_e291 / _e293);
    let _e295 = a_8;
    let _e296 = b_3;
    let _e299 = a_8;
    let _e300 = b_3;
    let _e305 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e295, _e296), 0f), min(max(_e299, _e300), _e305));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var param_127: vec2<f32>;
    var param_128: vec2<f32>;

    let _e259 = (*p_13);
    q_5 = floor(_e259);
    let _e261 = (*p_13);
    f_5 = fract(_e261);
    let _e263 = f_5;
    let _e264 = f_5;
    let _e266 = f_5;
    f_5 = ((_e263 * _e264) * (vec2(3f) - (_e266 * 2f)));
    let _e271 = q_5;
    param_125 = _e271;
    let _e272 = hash21_u0028_vf2_u003b((&param_125));
    let _e273 = q_5;
    param_126 = (_e273 + vec2<f32>(1f, 0f));
    let _e275 = hash21_u0028_vf2_u003b((&param_126));
    let _e277 = f_5[0u];
    let _e279 = q_5;
    param_127 = (_e279 + vec2<f32>(0f, 1f));
    let _e281 = hash21_u0028_vf2_u003b((&param_127));
    let _e282 = q_5;
    param_128 = (_e282 + vec2<f32>(1f, 1f));
    let _e284 = hash21_u0028_vf2_u003b((&param_128));
    let _e286 = f_5[0u];
    let _e289 = f_5[1u];
    return mix(mix(_e272, _e275, _e277), mix(_e281, _e284, _e286), _e289);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e254 = (*v_1);
    let _e255 = (*q_6);
    let _e257 = (*q_6);
    let _e259 = (*v_1);
    let _e262 = (*q_6)[3u];
    let _e263 = (*v_1);
    return (_e254 + (cross(_e255.xyz, (cross(_e257.xyz, _e259) + (_e263 * _e262))) * 2f));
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

    let _e269 = (*v_2);
    let _e275 = unnamed_1.fogData[((8i + (5i * _e269)) + 0i)];
    sphere = _e275;
    let _e276 = (*v_2);
    let _e282 = unnamed_1.fogData[((8i + (5i * _e276)) + 2i)];
    motion = _e282;
    let _e283 = (*v_2);
    let _e289 = unnamed_1.fogData[((8i + (5i * _e283)) + 4i)];
    box = _e289;
    let _e290 = (*p_14);
    let _e291 = sphere;
    local_25 = (_e290 - _e291.xyz);
    let _e294 = local_25;
    let _e295 = local_25;
    let _e298 = sphere[3u];
    let _e300 = sphere[3u];
    r2_1 = (dot(_e294, _e295) / (_e298 * _e300));
    let _e303 = (*v_2);
    let _e310 = unnamed_1.fogData[((8i + (5i * _e303)) + 1i)][3u];
    density_2 = _e310;
    let _e311 = r2_1;
    let _e313 = density_2;
    if ((_e311 >= 1f) || (_e313 <= 0f)) {
        return 0f;
    }
    let _e317 = box[0u];
    if (_e317 > 0f) {
        let _e319 = box;
        let _e321 = (*v_2);
        let _e327 = unnamed_1.fogData[((8i + (5i * _e321)) + 3i)];
        param_129 = _e327;
        let _e328 = local_25;
        param_130 = _e328;
        let _e329 = turn_u0028_vf4_u003b_vf3_u003b((&param_129), (&param_130));
        inside_4 = (_e319.xyz - abs(_e329));
        let _e332 = inside_4;
        if any((_e332 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e335 = box;
        let _e338 = box[3u];
        let _e343 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e335.xyz, vec3(_e338)), vec3(0.000001f)), _e343);
        let _e346 = edge_2[0u];
        let _e348 = edge_2[1u];
        let _e351 = edge_2[2u];
        let _e353 = density_2;
        density_2 = (_e353 * ((_e346 * _e348) * _e351));
    } else {
        let _e355 = r2_1;
        let _e357 = r2_1;
        let _e360 = density_2;
        density_2 = (_e360 * ((1f - _e355) * (1f - _e357)));
    }
    let _e363 = motion[3u];
    if (_e363 > 0f) {
        let _e365 = local_25;
        let _e366 = motion;
        let _e368 = (*time_2);
        let _e372 = sphere[3u];
        w = ((_e365 - (_e366.xyz * _e368)) * (3f / _e372));
        let _e375 = w;
        param_131 = (_e375.xz + vec2(1.7f));
        let _e379 = noise2_u0028_vf2_u003b((&param_131));
        let _e380 = w;
        param_132 = ((_e380.xy * 1.3f) + vec2(4.1f));
        let _e385 = noise2_u0028_vf2_u003b((&param_132));
        billow = (0.5f * (_e379 + _e385));
        let _e388 = billow;
        let _e392 = motion[3u];
        let _e394 = density_2;
        density_2 = (_e394 * mix(1f, (0.3f + (1.4f * _e388)), _e392));
    }
    let _e396 = density_2;
    return _e396;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e253 = (*p_15);
    (*p_15) = fract((_e253 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e256 = (*p_15);
    let _e257 = (*p_15);
    let _e262 = (*p_15);
    (*p_15) = (_e262 + vec3(dot(_e256, (_e257.yzx + vec3(33.33f)))));
    let _e266 = (*p_15)[0u];
    let _e268 = (*p_15)[1u];
    let _e271 = (*p_15)[2u];
    return fract(((_e266 + _e268) * _e271));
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

    let _e266 = (*p_16);
    q_7 = floor(_e266);
    let _e268 = (*p_16);
    f_6 = fract(_e268);
    let _e270 = f_6;
    let _e271 = f_6;
    let _e273 = f_6;
    f_6 = ((_e270 * _e271) * (vec3(3f) - (_e273 * 2f)));
    let _e278 = q_7;
    param_133 = _e278;
    let _e279 = hash31_u0028_vf3_u003b((&param_133));
    let _e280 = q_7;
    param_134 = (_e280 + vec3<f32>(1f, 0f, 0f));
    let _e282 = hash31_u0028_vf3_u003b((&param_134));
    let _e283 = q_7;
    param_135 = (_e283 + vec3<f32>(0f, 1f, 0f));
    let _e285 = hash31_u0028_vf3_u003b((&param_135));
    let _e286 = q_7;
    param_136 = (_e286 + vec3<f32>(1f, 1f, 0f));
    let _e288 = hash31_u0028_vf3_u003b((&param_136));
    low_2 = vec4<f32>(_e279, _e282, _e285, _e288);
    let _e290 = q_7;
    param_137 = (_e290 + vec3<f32>(0f, 0f, 1f));
    let _e292 = hash31_u0028_vf3_u003b((&param_137));
    let _e293 = q_7;
    param_138 = (_e293 + vec3<f32>(1f, 0f, 1f));
    let _e295 = hash31_u0028_vf3_u003b((&param_138));
    let _e296 = q_7;
    param_139 = (_e296 + vec3<f32>(0f, 1f, 1f));
    let _e298 = hash31_u0028_vf3_u003b((&param_139));
    let _e299 = q_7;
    param_140 = (_e299 + vec3<f32>(1f, 1f, 1f));
    let _e301 = hash31_u0028_vf3_u003b((&param_140));
    high_2 = vec4<f32>(_e292, _e295, _e298, _e301);
    let _e303 = low_2;
    let _e304 = high_2;
    let _e306 = f_6[2u];
    c_7 = mix(_e303, _e304, vec4(_e306));
    let _e310 = c_7[0u];
    let _e312 = c_7[1u];
    let _e314 = f_6[0u];
    let _e317 = c_7[2u];
    let _e319 = c_7[3u];
    let _e321 = f_6[0u];
    let _e324 = f_6[1u];
    return mix(mix(_e310, _e312, _e314), mix(_e317, _e319, _e321), _e324);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e258 = unnamed_1.fogData[53i][3u];
    let _e261 = (*at_9)[0u];
    let _e266 = (*at_9)[1u];
    let _e268 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e258) + (_e261 >> u32(1i))), _e266), 0i);
    pair = _e268;
    let _e270 = (*at_9)[0u];
    if ((_e270 & 1i) == 0i) {
        let _e273 = pair;
        local_26 = _e273.xy;
    } else {
        let _e275 = pair;
        local_26 = _e275.zw;
    }
    let _e277 = local_26;
    return _e277;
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

    let _e261 = (*p_17);
    let _e264 = unnamed_1.fogData[53i];
    let _e270 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e261 - _e264.xy) * _e270);
    let _e275 = unnamed_1.fogData[57i][2u];
    last = (_e275 - 1f);
    let _e277 = at_10;
    let _e279 = any((_e277 < vec2<f32>(0f, 0f)));
    phi_3160_ = _e279;
    if !(_e279) {
        let _e281 = at_10;
        let _e282 = last;
        phi_3160_ = any((_e281 >= vec2(_e282)));
    }
    let _e287 = phi_3160_;
    if _e287 {
        return vec2<f32>(0f, 0f);
    }
    let _e288 = at_10;
    q_8 = vec2<i32>(_e288);
    let _e290 = at_10;
    let _e291 = q_8;
    f_7 = (_e290 - vec2<f32>(_e291));
    let _e294 = q_8;
    param_141 = _e294;
    let _e295 = mistPoint_u0028_vi2_u003b((&param_141));
    let _e296 = q_8;
    param_142 = (_e296 + vec2<i32>(1i, 0i));
    let _e298 = mistPoint_u0028_vi2_u003b((&param_142));
    let _e300 = f_7[0u];
    let _e303 = q_8;
    param_143 = (_e303 + vec2<i32>(0i, 1i));
    let _e305 = mistPoint_u0028_vi2_u003b((&param_143));
    let _e306 = q_8;
    param_144 = (_e306 + vec2<i32>(1i, 1i));
    let _e308 = mistPoint_u0028_vi2_u003b((&param_144));
    let _e310 = f_7[0u];
    let _e314 = f_7[1u];
    return mix(mix(_e295, _e298, vec2(_e300)), mix(_e305, _e308, vec2(_e310)), vec2(_e314));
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

    let _e276 = unnamed_1.fogData[54i][2u];
    if (_e276 <= 0f) {
        return 0f;
    }
    let _e278 = (*p_18);
    param_145 = _e278.xz;
    let _e280 = mistAt_u0028_vf2_u003b((&param_145));
    here_1 = _e280;
    let _e284 = unnamed_1.fogData[54i][1u];
    soft = _e284;
    let _e288 = unnamed_1.fogData[54i][3u];
    uneven = _e288;
    let _e290 = here_1[0u];
    let _e294 = unnamed_1.fogData[54i][0u];
    let _e297 = (*p_18)[1u];
    below = ((_e290 + _e294) - _e297);
    let _e300 = here_1[1u];
    let _e301 = (_e300 <= 0f);
    phi_3240_ = _e301;
    if !(_e301) {
        let _e303 = below;
        let _e304 = uneven;
        let _e306 = soft;
        phi_3240_ = (_e303 <= (-(_e304) * _e306));
    }
    let _e310 = phi_3240_;
    if _e310 {
        return 0f;
    }
    let _e314 = unnamed_1.fogData[54i][2u];
    let _e316 = here_1[1u];
    density_3 = (_e314 * _e316);
    let _e318 = uneven;
    if (_e318 > 0f) {
        let _e321 = (*p_18)[0u];
        let _e323 = (*p_18)[1u];
        let _e326 = (*p_18)[2u];
        let _e331 = unnamed_1.fogData[55i][2u];
        let _e336 = unnamed_1.fogData[55i][0u];
        let _e340 = unnamed_1.fogData[55i][3u];
        let _e344 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e321, (2.2f * _e323), _e326) * _e331) - vec3<f32>(_e336, _e340, _e344));
        let _e347 = w_1;
        param_146 = _e347;
        let _e348 = noise3_u0028_vf3_u003b((&param_146));
        broad = _e348;
        let _e349 = w_1;
        let _e351 = broad;
        let _e356 = unnamed_1.fogData[55i][3u];
        param_147 = ((_e349 * 2.7f) + vec3<f32>((3.1f + _e351), (0.6f * _e356), 7.7f));
        let _e360 = noise3_u0028_vf3_u003b((&param_147));
        fine = _e360;
        let _e361 = broad;
        let _e363 = fine;
        billow_1 = ((0.65f * _e361) + (0.35f * _e363));
        let _e366 = uneven;
        let _e367 = soft;
        let _e369 = billow_1;
        let _e373 = below;
        below = (_e373 + ((_e366 * _e367) * ((2.4f * _e369) - 1.4f)));
        let _e375 = billow_1;
        let _e378 = uneven;
        let _e380 = density_3;
        density_3 = (_e380 * mix(1f, (smoothstep(0.22f, 0.72f, _e375) * 1.5f), _e378));
    }
    let _e382 = soft;
    let _e383 = below;
    let _e385 = density_3;
    density_3 = (_e385 * smoothstep(0f, _e382, _e383));
    let _e390 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e390);
    i_6 = 0i;
    loop {
        let _e392 = i_6;
        if (_e392 < 6i) {
            let _e394 = i_6;
            let _e395 = wakes;
            if (_e394 >= _e395) {
                break;
            }
            let _e397 = i_6;
            let _e403 = unnamed_1.fogData[((56i + (2i * _e397)) + 0i)];
            way = _e403;
            let _e404 = i_6;
            let _e410 = unnamed_1.fogData[((56i + (2i * _e404)) + 1i)];
            size_5 = _e410;
            let _e411 = way;
            let _e413 = way;
            along_1 = (_e411.zw - _e413.xy);
            let _e416 = (*p_18);
            let _e418 = way;
            from_ = (_e416.xz - _e418.xy);
            let _e421 = from_;
            let _e422 = along_1;
            let _e424 = along_1;
            let _e425 = along_1;
            t_3 = clamp((dot(_e421, _e422) / max(dot(_e424, _e425), 0.000001f)), 0f, 1f);
            let _e430 = from_;
            let _e431 = along_1;
            let _e432 = t_3;
            let _e437 = size_5[0u];
            off_1 = (length((_e430 - (_e431 * _e432))) / _e437);
            let _e440 = size_5[1u];
            let _e441 = t_3;
            let _e445 = off_1;
            let _e450 = density_3;
            density_3 = (_e450 * (1f - ((_e440 * (1f - (0.8f * _e441))) * (1f - smoothstep(0.35f, 1f, _e445)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e452 = i_6;
            i_6 = (_e452 + 1i);
        }
    }
    let _e454 = density_3;
    return _e454;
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

    let _e267 = (*v_3);
    let _e273 = unnamed_1.fogData[((8i + (5i * _e267)) + 4i)];
    size_6 = _e273.xyz;
    let _e275 = (*v_3);
    let _e279 = (*eye_3);
    let _e280 = (*v_3);
    let _e286 = unnamed_1.fogData[((8i + (5i * _e280)) + 0i)];
    let _e291 = unnamed_1.fogData[((8i + (5i * _e275)) + 3i)];
    param_148 = _e291;
    param_149 = (_e279 - _e286.xyz);
    let _e292 = turn_u0028_vf4_u003b_vf3_u003b((&param_148), (&param_149));
    from_1 = _e292;
    let _e293 = (*v_3);
    let _e299 = unnamed_1.fogData[((8i + (5i * _e293)) + 3i)];
    param_150 = _e299;
    let _e300 = (*ray_8);
    param_151 = _e300;
    let _e301 = turn_u0028_vf4_u003b_vf3_u003b((&param_150), (&param_151));
    along_2 = _e301;
    let _e302 = along_2;
    let _e303 = along_2;
    along_2 = select(_e302, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e303) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e307 = size_6;
    let _e309 = from_1;
    let _e311 = along_2;
    a_9 = ((-(_e307) - _e309) / _e311);
    let _e313 = size_6;
    let _e314 = from_1;
    let _e316 = along_2;
    b_4 = ((_e313 - _e314) / _e316);
    let _e318 = a_9;
    let _e319 = b_4;
    near_1 = min(_e318, _e319);
    let _e321 = a_9;
    let _e322 = b_4;
    far_1 = max(_e321, _e322);
    let _e325 = near_1[0u];
    let _e327 = near_1[1u];
    let _e330 = near_1[2u];
    let _e334 = far_1[0u];
    let _e336 = far_1[1u];
    let _e339 = far_1[2u];
    let _e340 = (*limit_1);
    return vec2<f32>(max(max(_e325, _e327), max(_e330, 0f)), min(min(_e334, _e336), min(_e339, _e340)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_152: i32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: f32;

    let _e263 = (*limit_2);
    span_1 = vec2<f32>(_e263, 0f);
    v_4 = 0i;
    loop {
        let _e265 = v_4;
        if (_e265 < 8i) {
            let _e267 = v_4;
            let _e268 = (*volumes);
            if (_e267 >= _e268) {
                break;
            }
            let _e270 = v_4;
            let _e277 = unnamed_1.fogData[((8i + (5i * _e270)) + 4i)][0u];
            if (_e277 <= 0f) {
                continue;
            }
            let _e279 = v_4;
            param_152 = _e279;
            let _e280 = (*eye_4);
            param_153 = _e280;
            let _e281 = (*ray_9);
            param_154 = _e281;
            let _e282 = (*limit_2);
            param_155 = _e282;
            let _e283 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_152), (&param_153), (&param_154), (&param_155));
            part_1 = _e283;
            let _e285 = part_1[1u];
            let _e287 = part_1[0u];
            if (_e285 > _e287) {
                let _e290 = span_1[0u];
                let _e292 = part_1[0u];
                let _e295 = span_1[1u];
                let _e297 = part_1[1u];
                span_1 = vec2<f32>(min(_e290, _e292), max(_e295, _e297));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e300 = v_4;
            v_4 = (_e300 + 1i);
        }
    }
    let _e302 = span_1;
    return _e302;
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

    let _e266 = unnamed_1.fogData[3i][1u];
    k_3 = _e266;
    let _e268 = (*eye_5)[1u];
    let _e272 = unnamed_1.fogData[3i][0u];
    from_2 = (_e268 - _e272);
    let _e275 = (*ray_10)[1u];
    let _e276 = (*t_4);
    rise_1 = (_e275 * _e276);
    let _e278 = from_2;
    let _e279 = rise_1;
    to = (_e278 + _e279);
    let _e281 = rise_1;
    let _e283 = k_3;
    if ((abs(_e281) * _e283) < 0.01f) {
        let _e289 = unnamed_1.fogData[2i][3u];
        let _e290 = k_3;
        let _e292 = from_2;
        let _e293 = rise_1;
        let _e300 = (*t_4);
        return ((_e289 * exp((-(_e290) * max((_e292 + (0.5f * _e293)), 0f)))) * _e300);
    }
    let _e302 = from_2;
    if (_e302 > 0f) {
        let _e304 = k_3;
        let _e306 = from_2;
        let _e310 = k_3;
        local_27 = ((1f - exp((-(_e304) * _e306))) / _e310);
    } else {
        let _e312 = from_2;
        local_27 = _e312;
    }
    let _e313 = local_27;
    a_10 = _e313;
    let _e314 = to;
    if (_e314 > 0f) {
        let _e316 = k_3;
        let _e318 = to;
        let _e322 = k_3;
        local_28 = ((1f - exp((-(_e316) * _e318))) / _e322);
    } else {
        let _e324 = to;
        local_28 = _e324;
    }
    let _e325 = local_28;
    b_5 = _e325;
    let _e329 = unnamed_1.fogData[2i][3u];
    let _e330 = b_5;
    let _e331 = a_10;
    let _e335 = (*ray_10)[1u];
    return ((_e329 * (_e330 - _e331)) / _e335);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e261 = (*from_3);
    let _e262 = (*ray_11);
    t_5 = -(dot(_e261, _e262));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e265 = n_4;
        if (_e265 < 3i) {
            let _e267 = (*from_3);
            let _e268 = (*ray_11);
            let _e269 = t_5;
            p_19 = (_e267 + (_e268 * _e269));
            let _e272 = (*side_4);
            let _e273 = p_19;
            let _e274 = (*side_4);
            let _e276 = (*side_4);
            let _e277 = (*side_4);
            let _e282 = (*rise_2);
            let _e283 = p_19;
            let _e284 = (*rise_2);
            let _e286 = (*rise_2);
            let _e287 = (*rise_2);
            q_9 = ((_e272 * clamp((dot(_e273, _e274) / dot(_e276, _e277)), -1f, 1f)) + (_e282 * clamp((dot(_e283, _e284) / dot(_e286, _e287)), -1f, 1f)));
            let _e293 = q_9;
            let _e294 = (*from_3);
            let _e296 = (*ray_11);
            t_5 = dot((_e293 - _e294), _e296);
            let _e298 = (*from_3);
            let _e299 = (*ray_11);
            let _e300 = t_5;
            let _e303 = q_9;
            apart = length(((_e298 + (_e299 * _e300)) - _e303));
            continue;
        } else {
            break;
        }
        continuing {
            let _e306 = n_4;
            n_4 = (_e306 + 1i);
        }
    }
    let _e308 = t_5;
    let _e309 = apart;
    return vec2<f32>(_e308, _e309);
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

    let _e270 = (*axis_2);
    let _e271 = (*ray_12);
    along_3 = dot(_e270, _e271);
    let _e273 = (*axis_2);
    let _e274 = (*from_4);
    start = dot(_e273, _e274);
    let _e276 = (*cosine);
    let _e277 = (*cosine);
    c2_ = (_e276 * _e277);
    let _e279 = along_3;
    let _e280 = along_3;
    let _e282 = c2_;
    a_11 = ((_e279 * _e280) - _e282);
    let _e284 = along_3;
    let _e285 = start;
    let _e287 = c2_;
    let _e288 = (*ray_12);
    let _e289 = (*from_4);
    b_6 = ((_e284 * _e285) - (_e287 * dot(_e288, _e289)));
    let _e293 = start;
    let _e294 = start;
    let _e296 = c2_;
    let _e297 = (*from_4);
    let _e298 = (*from_4);
    c_8 = ((_e293 * _e294) - (_e296 * dot(_e297, _e298)));
    let _e302 = a_11;
    if (abs(_e302) < 0.00001f) {
        let _e305 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e305 < 0f));
    }
    let _e308 = b_6;
    let _e309 = b_6;
    let _e311 = a_11;
    let _e312 = c_8;
    root = ((_e308 * _e309) - (_e311 * _e312));
    let _e315 = root;
    if (_e315 <= 0f) {
        let _e317 = a_11;
        let _e319 = (*span_2);
        return select(_e319, vec2<f32>(1f, 0f), vec2((_e317 < 0f)));
    }
    let _e322 = root;
    root = sqrt(_e322);
    let _e324 = b_6;
    let _e326 = root;
    let _e328 = a_11;
    first_4 = ((-(_e324) - _e326) / _e328);
    let _e330 = b_6;
    let _e332 = root;
    let _e334 = a_11;
    second_1 = ((-(_e330) + _e332) / _e334);
    let _e336 = first_4;
    let _e337 = second_1;
    lo_1 = min(_e336, _e337);
    let _e339 = first_4;
    let _e340 = second_1;
    hi_1 = max(_e339, _e340);
    let _e342 = a_11;
    if (_e342 < 0f) {
        let _e344 = start;
        let _e345 = along_3;
        let _e347 = lo_1;
        let _e348 = hi_1;
        if ((_e344 + ((_e345 * 0.5f) * (_e347 + _e348))) > 0f) {
            let _e354 = (*span_2)[0u];
            let _e355 = lo_1;
            let _e358 = (*span_2)[1u];
            let _e359 = hi_1;
            local_29 = vec2<f32>(max(_e354, _e355), min(_e358, _e359));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e362 = local_29;
        return _e362;
    }
    let _e363 = along_3;
    if (_e363 > 0f) {
        let _e366 = (*span_2)[0u];
        let _e367 = hi_1;
        let _e370 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e366, _e367), _e370);
    } else {
        let _e373 = (*span_2)[0u];
        let _e375 = (*span_2)[1u];
        let _e376 = lo_1;
        local_30 = vec2<f32>(_e373, min(_e375, _e376));
    }
    let _e379 = local_30;
    return _e379;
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
    var local_51: f32;
    var indexable: array<f32, 5>;
    var param_192: i32;
    var param_193: f32;
    var param_194: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var phi_4630_: bool;
    var phi_4865_: bool;
    var phi_5371_: bool;

    let _e402 = unnamed.localLights[1i];
    grid_1 = _e402;
    let _e405 = unnamed.localLights[2i];
    slices_1 = _e405;
    let _e409 = unnamed_1.fogData[3i][2u];
    g_5 = _e409;
    let _e413 = unnamed_1.fogData[3i][1u];
    k_4 = _e413;
    let _e415 = (*eye_6)[1u];
    let _e419 = unnamed_1.fogData[3i][0u];
    low_3 = (_e415 - _e419);
    let _e421 = low_3;
    if (_e421 > 0f) {
        let _e423 = k_4;
        let _e425 = low_3;
        let _e429 = k_4;
        local_31 = ((1f - exp((-(_e423) * _e425))) / _e429);
    } else {
        let _e431 = low_3;
        local_31 = _e431;
    }
    let _e432 = local_31;
    below_1 = _e432;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e436 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e436) / 2i)), 8i, 40i);
    let _e444 = unnamed.localLights[0i][0u];
    few = (_e444 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e446 = slice_1;
        let _e447 = few;
        if _e447 {
            local_32 = 1i;
        } else {
            let _e449 = grid_1[2u];
            local_32 = i32(_e449);
        }
        let _e451 = local_32;
        if (_e446 < _e451) {
            first_5 = 0i;
            let _e456 = unnamed.localLights[0i][0u];
            count_3 = i32(_e456);
            let _e458 = few;
            if !(_e458) {
                let _e460 = slice_1;
                let _e461 = (_e460 > 0i);
                phi_4630_ = _e461;
                if _e461 {
                    let _e463 = slices_1[0u];
                    let _e464 = slice_1;
                    let _e467 = slices_1[1u];
                    let _e471 = (*limit_3);
                    phi_4630_ = ((_e463 * exp((f32(_e464) / _e467))) > _e471);
                }
                let _e474 = phi_4630_;
                if _e474 {
                    break;
                }
                let _e475 = slice_1;
                let _e477 = grid_1[1u];
                let _e481 = (*tile_3)[1u];
                let _e484 = grid_1[0u];
                let _e488 = (*tile_3)[0u];
                cluster_1 = ((((_e475 * i32(_e477)) + _e481) * i32(_e484)) + _e488);
                let _e491 = grid_1[3u];
                let _e493 = cluster_1;
                param_156 = (i32(_e491) + (_e493 / 2i));
                let _e496 = lightTexel_u0028_i1_u003b((&param_156));
                ranges_1 = _e496;
                let _e497 = cluster_1;
                if ((_e497 & 1i) == 0i) {
                    let _e500 = ranges_1;
                    local_33 = _e500.xy;
                } else {
                    let _e502 = ranges_1;
                    local_33 = _e502.zw;
                }
                let _e504 = local_33;
                entry_1 = _e504;
                let _e506 = entry_1[0u];
                first_5 = i32(_e506);
                let _e509 = entry_1[1u];
                count_3 = i32(_e509);
            }
            m = 0i;
            loop {
                let _e511 = m;
                let _e512 = count_3;
                if (_e511 < _e512) {
                    let _e514 = first_5;
                    let _e515 = m;
                    item_1 = (_e514 + _e515);
                    let _e517 = few;
                    if _e517 {
                        let _e518 = item_1;
                        local_34 = _e518;
                    } else {
                        let _e520 = slices_1[2u];
                        let _e522 = item_1;
                        param_157 = (i32(_e520) + (_e522 / 4i));
                        let _e525 = lightTexel_u0028_i1_u003b((&param_157));
                        let _e526 = item_1;
                        let _e527 = (_e526 & 3i);
                        local_34 = i32(select(select(select(_e525[0i], _e525[1i], (1i == _e527)), _e525[2i], (2i == _e527)), _e525[3i], (3i == _e527)));
                    }
                    let _e543 = local_34;
                    i_7 = _e543;
                    let _e544 = i_7;
                    param_158 = (4i * _e544);
                    let _e546 = lightTexel_u0028_i1_u003b((&param_158));
                    source_1 = _e546;
                    let _e547 = (*eye_6);
                    let _e548 = source_1;
                    from_5 = (_e547 - _e548.xyz);
                    let _e551 = from_5;
                    let _e552 = (*ray_13);
                    middle = -(dot(_e551, _e552));
                    let _e556 = source_1[3u];
                    let _e558 = source_1[3u];
                    r2_2 = (_e556 * _e558);
                    let _e560 = from_5;
                    let _e561 = from_5;
                    let _e563 = middle;
                    let _e564 = middle;
                    near2_ = max((dot(_e560, _e561) - (_e563 * _e564)), 0f);
                    let _e568 = near2_;
                    let _e569 = r2_2;
                    if (_e568 >= _e569) {
                        continue;
                    }
                    let _e571 = r2_2;
                    let _e572 = near2_;
                    reach_1 = sqrt((_e571 - _e572));
                    let _e575 = middle;
                    let _e576 = reach_1;
                    let _e579 = middle;
                    let _e580 = reach_1;
                    let _e582 = (*limit_3);
                    span_3 = vec2<f32>(max((_e575 - _e576), 0f), min((_e579 + _e580), _e582));
                    let _e586 = span_3[1u];
                    let _e588 = span_3[0u];
                    if (_e586 <= _e588) {
                        continue;
                    }
                    let _e590 = few;
                    if !(_e590) {
                        let _e593 = span_3[0u];
                        let _e595 = span_3[1u];
                        enter = mix(_e593, _e595, 0.001f);
                        let _e597 = enter;
                        let _e599 = slices_1[0u];
                        if (_e597 <= _e599) {
                            local_35 = 0i;
                        } else {
                            let _e601 = enter;
                            let _e603 = slices_1[0u];
                            let _e607 = slices_1[1u];
                            local_35 = i32(floor((log((_e601 / _e603)) * _e607)));
                        }
                        let _e611 = local_35;
                        home = _e611;
                        let _e612 = home;
                        let _e613 = slice_1;
                        if (_e612 != _e613) {
                            continue;
                        }
                    }
                    let _e615 = i_7;
                    param_159 = ((4i * _e615) + 3i);
                    let _e618 = lightTexel_u0028_i1_u003b((&param_159));
                    settings_1 = _e618;
                    let _e619 = i_7;
                    param_160 = ((4i * _e619) + 1i);
                    let _e622 = lightTexel_u0028_i1_u003b((&param_160));
                    intensity_1 = _e622;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e624 = settings_1[2u];
                    if (_e624 <= 0f) {
                        continue;
                    }
                    let _e627 = intensity_1[3u];
                    spot = (_e627 > 0.5f);
                    let _e630 = grid_1[3u];
                    let _e632 = i_7;
                    let _e636 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e630) + (3i * (_e632 - i32(_e636))));
                    let _e642 = intensity_1[3u];
                    if (abs((_e642 - 0.5f)) > 1f) {
                        let _e646 = moreAt;
                        param_161 = _e646;
                        let _e647 = lightTexel_u0028_i1_u003b((&param_161));
                        local_36 = _e647;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e648 = local_36;
                    more_2 = _e648;
                    let _e650 = more_2[1u];
                    own = _e650;
                    let _e651 = spot;
                    phi_4865_ = _e651;
                    if _e651 {
                        let _e653 = more_2[2u];
                        phi_4865_ = (_e653 > 0f);
                    }
                    let _e656 = phi_4865_;
                    area = _e656;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e657 = spot;
                    if _e657 {
                        let _e658 = i_7;
                        param_162 = ((4i * _e658) + 2i);
                        let _e661 = lightTexel_u0028_i1_u003b((&param_162));
                        cone_1 = _e661;
                        let _e663 = cone_1[3u];
                        if (_e663 > 0f) {
                            let _e665 = span_3;
                            param_163 = _e665;
                            let _e666 = from_5;
                            param_164 = _e666;
                            let _e667 = (*ray_13);
                            param_165 = _e667;
                            let _e668 = cone_1;
                            param_166 = _e668.xyz;
                            let _e671 = cone_1[3u];
                            param_167 = _e671;
                            let _e672 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
                            span_3 = _e672;
                        }
                        let _e674 = span_3[1u];
                        let _e676 = span_3[0u];
                        if (_e674 <= _e676) {
                            continue;
                        }
                    }
                    let _e678 = near2_;
                    h_3 = max(sqrt(_e678), 0.1f);
                    shift = 0f;
                    let _e681 = area;
                    if _e681 {
                        let _e682 = cone_1;
                        let _e684 = (*ray_13);
                        along_4 = dot(_e682.xyz, _e684);
                        let _e686 = cone_1;
                        let _e688 = from_5;
                        plane = -(dot(_e686.xyz, _e688));
                        let _e691 = along_4;
                        if (abs(_e691) < 0.00001f) {
                            let _e694 = plane;
                            if (_e694 > 0f) {
                                continue;
                            }
                        } else {
                            let _e696 = along_4;
                            if (_e696 > 0f) {
                                let _e699 = span_3[0u];
                                let _e700 = plane;
                                let _e701 = along_4;
                                span_3[0u] = max(_e699, (_e700 / _e701));
                            } else {
                                let _e706 = span_3[1u];
                                let _e707 = plane;
                                let _e708 = along_4;
                                span_3[1u] = min(_e706, (_e707 / _e708));
                            }
                        }
                        let _e713 = span_3[1u];
                        let _e715 = span_3[0u];
                        if (_e713 <= _e715) {
                            continue;
                        }
                        let _e717 = moreAt;
                        param_168 = (_e717 + 1i);
                        let _e719 = lightTexel_u0028_i1_u003b((&param_168));
                        side_5 = _e719.xyz;
                        let _e721 = moreAt;
                        param_169 = (_e721 + 2i);
                        let _e723 = lightTexel_u0028_i1_u003b((&param_169));
                        rise_3 = _e723.xyz;
                        let _e725 = from_5;
                        param_170 = _e725;
                        let _e726 = (*ray_13);
                        param_171 = _e726;
                        let _e727 = side_5;
                        param_172 = _e727;
                        let _e728 = rise_3;
                        param_173 = _e728;
                        let _e729 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_170), (&param_171), (&param_172), (&param_173));
                        nearest = _e729;
                        let _e731 = nearest[0u];
                        let _e732 = middle;
                        shift = (_e731 - _e732);
                        let _e735 = nearest[0u];
                        middle = _e735;
                        let _e737 = nearest[1u];
                        let _e738 = side_5;
                        let _e740 = rise_3;
                        h_3 = max(max(_e737, min(length(_e738), length(_e740))), 0.1f);
                    }
                    let _e746 = span_3[0u];
                    let _e747 = middle;
                    let _e749 = h_3;
                    a_12 = atan(((_e746 - _e747) / _e749));
                    let _e753 = span_3[1u];
                    let _e754 = middle;
                    let _e756 = h_3;
                    b_7 = atan(((_e753 - _e754) / _e756));
                    let _e759 = a_12;
                    let _e760 = b_7;
                    center_1 = tan((0.5f * (_e759 + _e760)));
                    let _e764 = b_7;
                    let _e765 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e764 - _e765))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e773 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e773 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e776 = smoothTaps;
                    if (_e776 > 5i) {
                        let _e779 = span_3[0u];
                        let _e780 = middle;
                        let _e782 = h_3;
                        nearest_1 = asinh(((_e779 - _e780) / _e782));
                        let _e786 = span_3[1u];
                        let _e787 = middle;
                        let _e789 = h_3;
                        let _e792 = nearest_1;
                        reaches = (asinh(((_e786 - _e787) / _e789)) - _e792);
                    }
                    let _e795 = settings_1[1u];
                    if (_e795 > 0.5f) {
                        let _e797 = smoothTaps;
                        let _e798 = taps;
                        local_37 = (_e797 + _e798);
                    } else {
                        let _e800 = smoothTaps;
                        local_37 = _e800;
                    }
                    let _e801 = local_37;
                    last_1 = _e801;
                    n_5 = 0i;
                    loop {
                        let _e802 = n_5;
                        let _e803 = last_1;
                        if (_e802 < _e803) {
                            let _e805 = n_5;
                            if (_e805 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e807 = n_5;
                                if (_e807 == 0i) {
                                    let _e810 = sides[1u];
                                    local_39 = -(_e810);
                                } else {
                                    let _e812 = n_5;
                                    if (_e812 == 1i) {
                                        let _e815 = sides[0u];
                                        local_40 = -(_e815);
                                    } else {
                                        let _e817 = n_5;
                                        if (_e817 == 3i) {
                                            let _e820 = sides[0u];
                                            local_41 = _e820;
                                        } else {
                                            let _e822 = sides[1u];
                                            local_41 = _e822;
                                        }
                                        let _e823 = local_41;
                                        local_40 = _e823;
                                    }
                                    let _e824 = local_40;
                                    local_39 = _e824;
                                }
                                let _e825 = local_39;
                                local_38 = _e825;
                            }
                            let _e826 = local_38;
                            place_1 = _e826;
                            let _e827 = n_5;
                            let _e828 = smoothTaps;
                            if (_e827 >= _e828) {
                                let _e830 = b_7;
                                let _e831 = a_12;
                                let _e833 = n_5;
                                let _e834 = smoothTaps;
                                let _e837 = (*offset_2);
                                let _e839 = taps;
                                place_1 = tan(((_e830 - _e831) * (((f32((_e833 - _e834)) + _e837) / f32(_e839)) - 0.5f)));
                            }
                            let _e845 = h_3;
                            let _e846 = center_1;
                            let _e847 = place_1;
                            let _e850 = center_1;
                            let _e851 = place_1;
                            x_3 = ((_e845 * (_e846 + _e847)) / (1f - (_e850 * _e851)));
                            let _e855 = smoothTaps;
                            let _e857 = n_5;
                            let _e858 = smoothTaps;
                            if ((_e855 > 5i) && (_e857 < _e858)) {
                                let _e861 = h_3;
                                let _e862 = nearest_1;
                                let _e863 = reaches;
                                let _e864 = n_5;
                                let _e866 = (*offset_2);
                                let _e869 = smoothTaps;
                                x_3 = (_e861 * sinh((_e862 + ((_e863 * (f32(_e864) + _e866)) / f32(_e869)))));
                            }
                            let _e875 = middle;
                            let _e876 = x_3;
                            t_6 = (_e875 + _e876);
                            let _e878 = x_3;
                            let _e879 = shift;
                            y_4 = (_e878 + _e879);
                            let _e881 = near2_;
                            let _e882 = y_4;
                            let _e883 = y_4;
                            d2_3 = max((_e881 + (_e882 * _e883)), 0.00000001f);
                            let _e887 = d2_3;
                            let _e888 = r2_2;
                            ratio_2 = min((_e887 / _e888), 1f);
                            let _e891 = y_4;
                            let _e893 = d2_3;
                            cosine_1 = (-(_e891) * inverseSqrt(_e893));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e896 = (*eye_6);
                            let _e897 = (*ray_13);
                            let _e898 = t_6;
                            p_20 = (_e896 + (_e897 * _e898));
                            let _e901 = ratio_2;
                            let _e902 = ratio_2;
                            let _e905 = ratio_2;
                            let _e906 = ratio_2;
                            let _e910 = h_3;
                            let _e911 = h_3;
                            let _e913 = x_3;
                            let _e914 = x_3;
                            let _e918 = h_3;
                            let _e919 = d2_3;
                            light_2 = ((((1f - (_e901 * _e902)) * (1f - (_e905 * _e906))) * ((_e910 * _e911) + (_e913 * _e914))) / (_e918 * max(_e919, 0.01f)));
                            let _e923 = own;
                            if (_e923 != 0f) {
                                let _e925 = d2_3;
                                let _e927 = own;
                                let _e929 = light_2;
                                light_2 = (_e929 * pow(max(_e925, 0.0001f), _e927));
                            }
                            let _e931 = area;
                            if _e931 {
                                let _e932 = p_20;
                                let _e933 = source_1;
                                param_174 = (_e932 - _e933.xyz);
                                let _e936 = cone_1;
                                param_175 = _e936.xyz;
                                let _e938 = side_5;
                                param_176 = _e938;
                                let _e939 = rise_3;
                                param_177 = _e939;
                                let _e941 = more_2[2u];
                                param_178 = _e941;
                                let _e942 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178));
                                glow_2 = _e942;
                                let _e943 = d2_3;
                                let _e946 = glow_2[3u];
                                let _e948 = light_2;
                                light_2 = (_e948 * (max(_e943, 0.01f) * _e946));
                            } else {
                                let _e950 = spot;
                                if _e950 {
                                    let _e951 = cone_1;
                                    let _e953 = p_20;
                                    let _e954 = source_1;
                                    let _e958 = d2_3;
                                    angle_3 = (dot(_e951.xyz, (_e953 - _e954.xyz)) * inverseSqrt(_e958));
                                    let _e962 = settings_1[0u];
                                    let _e964 = cone_1[3u];
                                    if (_e962 > _e964) {
                                        let _e967 = cone_1[3u];
                                        let _e969 = settings_1[0u];
                                        let _e970 = angle_3;
                                        local_42 = smoothstep(_e967, _e969, _e970);
                                    } else {
                                        let _e973 = cone_1[3u];
                                        let _e974 = angle_3;
                                        local_42 = step(_e973, _e974);
                                    }
                                    let _e976 = local_42;
                                    let _e977 = light_2;
                                    light_2 = (_e977 * _e976);
                                }
                            }
                            let _e980 = p_20[1u];
                            let _e984 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e980 - _e984);
                            let _e986 = k_4;
                            let _e988 = high_3;
                            thin = exp((-(_e986) * max(_e988, 0f)));
                            let _e995 = unnamed_1.fogData[2i][3u];
                            let _e996 = thin;
                            fog = (_e995 * _e996);
                            let _e998 = high_3;
                            let _e999 = low_3;
                            let _e1002 = k_4;
                            if ((abs((_e998 - _e999)) * _e1002) < 0.01f) {
                                let _e1005 = (*eye_6);
                                param_179 = _e1005;
                                let _e1006 = (*ray_13);
                                param_180 = _e1006;
                                let _e1007 = t_6;
                                param_181 = _e1007;
                                let _e1008 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_179), (&param_180), (&param_181));
                                local_43 = _e1008;
                            } else {
                                let _e1012 = unnamed_1.fogData[2i][3u];
                                let _e1013 = high_3;
                                if (_e1013 > 0f) {
                                    let _e1015 = thin;
                                    let _e1017 = k_4;
                                    local_44 = ((1f - _e1015) / _e1017);
                                } else {
                                    let _e1019 = high_3;
                                    local_44 = _e1019;
                                }
                                let _e1020 = local_44;
                                let _e1021 = below_1;
                                let _e1025 = (*ray_13)[1u];
                                local_43 = ((_e1012 * (_e1020 - _e1021)) / _e1025);
                            }
                            let _e1027 = local_43;
                            depth_3 = _e1027;
                            let _e1028 = t_6;
                            let _e1030 = (*cover_2)[0u];
                            let _e1031 = (_e1028 < _e1030);
                            phi_5371_ = _e1031;
                            if !(_e1031) {
                                let _e1033 = t_6;
                                let _e1035 = (*cover_2)[1u];
                                phi_5371_ = (_e1033 > _e1035);
                            }
                            let _e1038 = phi_5371_;
                            open = _e1038;
                            let _e1039 = (*rainHaze);
                            if (_e1039 > 0f) {
                                let _e1041 = open;
                                if _e1041 {
                                    let _e1042 = (*rainHaze);
                                    local_45 = _e1042;
                                } else {
                                    let _e1043 = (*rainHaze);
                                    let _e1044 = p_20;
                                    param_182 = _e1044;
                                    param_183 = 0i;
                                    let _e1045 = airCover_u0028_vf3_u003b_i1_u003b((&param_182), (&param_183));
                                    local_45 = (_e1043 * (1f - _e1045));
                                }
                                let _e1048 = local_45;
                                let _e1049 = fog;
                                fog = (_e1049 + _e1048);
                            }
                            let _e1051 = (*snowHaze);
                            if (_e1051 > 0f) {
                                let _e1053 = open;
                                if _e1053 {
                                    let _e1054 = (*snowHaze);
                                    local_46 = _e1054;
                                } else {
                                    let _e1055 = (*snowHaze);
                                    let _e1056 = p_20;
                                    param_184 = _e1056;
                                    param_185 = 1i;
                                    let _e1057 = airCover_u0028_vf3_u003b_i1_u003b((&param_184), (&param_185));
                                    local_46 = (_e1055 * (1f - _e1057));
                                }
                                let _e1060 = local_46;
                                let _e1061 = fog;
                                fog = (_e1061 + _e1060);
                            }
                            let _e1063 = p_20;
                            param_186 = _e1063;
                            let _e1064 = mistDensity_u0028_vf3_u003b((&param_186));
                            let _e1065 = fog;
                            fog = (_e1065 + _e1064);
                            let _e1067 = t_6;
                            let _e1069 = (*limit_3);
                            eighth = clamp(((8f * _e1067) / _e1069), 0f, 7.999f);
                            let _e1072 = eighth;
                            part_2 = i32(_e1072);
                            let _e1074 = part_2;
                            if (_e1074 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1076 = part_2;
                                if (_e1076 <= 4i) {
                                    let _e1078 = part_2;
                                    let _e1081 = (*early)[(_e1078 - 1i)];
                                    local_48 = _e1081;
                                } else {
                                    let _e1082 = part_2;
                                    let _e1085 = (*late)[(_e1082 - 5i)];
                                    local_48 = _e1085;
                                }
                                let _e1086 = local_48;
                                local_47 = _e1086;
                            }
                            let _e1087 = local_47;
                            before_1 = _e1087;
                            let _e1088 = part_2;
                            if (_e1088 < 4i) {
                                let _e1090 = part_2;
                                let _e1092 = (*early)[_e1090];
                                local_49 = _e1092;
                            } else {
                                let _e1093 = part_2;
                                let _e1096 = (*late)[(_e1093 - 4i)];
                                local_49 = _e1096;
                            }
                            let _e1097 = local_49;
                            after = _e1097;
                            let _e1098 = before_1;
                            let _e1099 = after;
                            let _e1100 = eighth;
                            thicker = mix(_e1098, _e1099, fract(_e1100));
                            let _e1103 = fog;
                            let _e1104 = depth_3;
                            let _e1106 = thicker;
                            let _e1110 = area;
                            if _e1110 {
                                let _e1111 = g_5;
                                param_187 = _e1111;
                                let _e1112 = (*ray_13);
                                param_188 = _e1112;
                                let _e1113 = glow_2;
                                param_189 = _e1113.xyz;
                                let _e1115 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_187), (&param_188), (&param_189));
                                local_50 = _e1115;
                            } else {
                                let _e1116 = g_5;
                                param_190 = _e1116;
                                let _e1117 = cosine_1;
                                param_191 = _e1117;
                                let _e1118 = phase_u0028_f1_u003b_f1_u003b((&param_190), (&param_191));
                                local_50 = _e1118;
                            }
                            let _e1119 = local_50;
                            let _e1121 = light_2;
                            light_2 = (_e1121 * ((_e1103 * exp((-(_e1104) - _e1106))) * _e1119));
                            let _e1123 = n_5;
                            let _e1124 = smoothTaps;
                            if (_e1123 < _e1124) {
                                let _e1126 = smoothTaps;
                                if (_e1126 > 5i) {
                                    let _e1128 = light_2;
                                    let _e1130 = h_3;
                                    let _e1132 = h_3;
                                    let _e1133 = h_3;
                                    let _e1135 = x_3;
                                    let _e1136 = x_3;
                                    let _e1141 = reaches;
                                    let _e1143 = smoothTaps;
                                    let _e1145 = b_7;
                                    let _e1146 = a_12;
                                    local_51 = (((((2f * _e1128) * _e1130) * inverseSqrt(((_e1132 * _e1133) + (_e1135 * _e1136)))) * _e1141) / (f32(_e1143) * (_e1145 - _e1146)));
                                } else {
                                    let _e1150 = n_5;
                                    indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                    let _e1152 = indexable[_e1150];
                                    let _e1153 = light_2;
                                    local_51 = (_e1152 * _e1153);
                                }
                                let _e1155 = local_51;
                                let _e1156 = total;
                                total = (_e1156 + _e1155);
                            } else {
                                let _e1158 = light_2;
                                if (_e1158 > 0f) {
                                    let _e1160 = light_2;
                                    let _e1161 = whole;
                                    whole = (_e1161 + _e1160);
                                    let _e1163 = light_2;
                                    let _e1164 = i_7;
                                    param_192 = _e1164;
                                    let _e1166 = settings_1[1u];
                                    param_193 = _e1166;
                                    let _e1168 = intensity_1[3u];
                                    param_194 = _e1168;
                                    let _e1169 = source_1;
                                    param_195 = _e1169.xyz;
                                    let _e1171 = p_20;
                                    param_196 = _e1171;
                                    let _e1172 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196));
                                    let _e1174 = lit_3;
                                    lit_3 = (_e1174 + (_e1163 * _e1172));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1176 = n_5;
                            n_5 = (_e1176 + 1i);
                        }
                    }
                    let _e1178 = whole;
                    if (_e1178 > 0f) {
                        let _e1180 = lit_3;
                        let _e1181 = whole;
                        let _e1183 = total;
                        total = (_e1183 * (_e1180 / _e1181));
                    }
                    let _e1185 = intensity_1;
                    let _e1188 = settings_1[2u];
                    let _e1190 = total;
                    let _e1193 = b_7;
                    let _e1194 = a_12;
                    let _e1197 = sum_2;
                    sum_2 = (_e1197 + ((((_e1185.xyz * _e1188) * _e1190) * 0.5f) * (_e1193 - _e1194)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1199 = m;
                    m = (_e1199 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1201 = slice_1;
            slice_1 = (_e1201 + 1i);
        }
    }
    let _e1206 = unnamed_1.fogData[4i][1u];
    let _e1209 = unnamed_1.fogData[2i];
    let _e1212 = sum_2;
    return ((_e1209.xyz * _e1206) * _e1212);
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

    let _e275 = unnamed.rainMap[2i][2u];
    let _e279 = unnamed.rainMap[2i][3u];
    if ((_e275 + _e279) > 0.5f) {
        let _e282 = (*limit_4);
        return vec2<f32>(0f, _e282);
    }
    let _e287 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e287);
    let _e291 = unnamed.weatherData[2i];
    let _e296 = unnamed.weatherData[3i][3u];
    slant_1 = (_e291.xy / vec2(max(_e296, 0.001f)));
    let _e300 = (*limit_4);
    span_4 = vec2<f32>(_e300, 0f);
    i_8 = 0i;
    loop {
        let _e302 = i_8;
        if (_e302 < 8i) {
            let _e304 = i_8;
            let _e305 = count_4;
            if (_e304 >= _e305) {
                break;
            }
            let _e307 = i_8;
            let _e312 = unnamed.weatherData[(4i + (2i * _e307))];
            lo_2 = _e312.xyz;
            let _e314 = i_8;
            let _e319 = unnamed.weatherData[(5i + (2i * _e314))];
            hi_2 = _e319.xyz;
            let _e322 = lo_2[1u];
            let _e324 = (*eye_7)[1u];
            h_4 = (_e322 - _e324);
            let _e326 = h_4;
            edge_3 = (0.081f + (0.03f * _e326));
            let _e330 = (*ray_14)[1u];
            wider = (-0.03f * _e330);
            let _e332 = (*eye_7);
            let _e334 = slant_1;
            let _e335 = h_4;
            q_10 = (_e332.xz - (_e334 * _e335));
            let _e338 = (*ray_14);
            let _e340 = slant_1;
            let _e342 = (*ray_14)[1u];
            turn_1 = (_e338.xz + (_e340 * _e342));
            let _e345 = q_10;
            let _e346 = lo_2;
            let _e348 = (_e345 - _e346.xz);
            let _e349 = hi_2;
            let _e351 = q_10;
            let _e352 = (_e349.xz - _e351);
            let _e358 = edge_3;
            at_11 = (vec4<f32>(_e348.x, _e348.y, _e352.x, _e352.y) + vec4(_e358));
            let _e361 = turn_1;
            let _e362 = turn_1;
            let _e363 = -(_e362);
            let _e369 = wider;
            by = (vec4<f32>(_e361.x, _e361.y, _e363.x, _e363.y) + vec4(_e369));
            let _e372 = (*limit_4);
            part_3 = vec2<f32>(0f, _e372);
            let _e375 = (*ray_14)[1u];
            if (abs(_e375) > 0.000001f) {
                let _e379 = (*ray_14)[1u];
                if (_e379 > 0f) {
                    let _e381 = (*limit_4);
                    let _e382 = h_4;
                    let _e384 = (*ray_14)[1u];
                    local_52 = vec2<f32>(0f, min(_e381, (_e382 / _e384)));
                } else {
                    let _e388 = h_4;
                    let _e390 = (*ray_14)[1u];
                    let _e393 = (*limit_4);
                    local_52 = vec2<f32>(max(0f, (_e388 / _e390)), _e393);
                }
                let _e395 = local_52;
                part_3 = _e395;
            } else {
                let _e396 = h_4;
                if (_e396 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e398 = k_5;
                if (_e398 < 4i) {
                    let _e400 = k_5;
                    let _e402 = by[_e400];
                    if (abs(_e402) > 0.000001f) {
                        let _e405 = k_5;
                        let _e407 = by[_e405];
                        if (_e407 > 0f) {
                            let _e410 = part_3[0u];
                            let _e411 = k_5;
                            let _e413 = at_11[_e411];
                            let _e415 = k_5;
                            let _e417 = by[_e415];
                            let _e421 = part_3[1u];
                            local_53 = vec2<f32>(max(_e410, (-(_e413) / _e417)), _e421);
                        } else {
                            let _e424 = part_3[0u];
                            let _e426 = part_3[1u];
                            let _e427 = k_5;
                            let _e429 = at_11[_e427];
                            let _e431 = k_5;
                            let _e433 = by[_e431];
                            local_53 = vec2<f32>(_e424, min(_e426, (-(_e429) / _e433)));
                        }
                        let _e437 = local_53;
                        part_3 = _e437;
                    } else {
                        let _e438 = k_5;
                        let _e440 = at_11[_e438];
                        if (_e440 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e443 = k_5;
                    k_5 = (_e443 + 1i);
                }
            }
            let _e446 = part_3[1u];
            let _e448 = part_3[0u];
            if (_e446 > _e448) {
                let _e451 = span_4[0u];
                let _e453 = part_3[0u];
                let _e456 = span_4[1u];
                let _e458 = part_3[1u];
                span_4 = vec2<f32>(min(_e451, _e453), max(_e456, _e458));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e461 = i_8;
            i_8 = (_e461 + 1i);
        }
    }
    let _e463 = span_4;
    return _e463;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_54: f32;
    var param_197: f32;
    var param_198: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_55: vec2<f32>;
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
    var param_219: vec3<f32>;
    var param_220: i32;
    var local_60: f32;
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
    var local_61: f32;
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
    var phi_5633_: bool;
    var phi_5665_: bool;
    var phi_5683_: bool;
    var phi_5698_: bool;
    var phi_5728_: bool;
    var phi_5736_: bool;
    var phi_5991_: bool;
    var phi_6156_: bool;

    let _e365 = unnamed_1.fogData[0i][3u];
    time_3 = _e365;
    let _e369 = unnamed_1.fogData[3i][2u];
    g_6 = _e369;
    let _e373 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e373);
    let _e378 = unnamed_1.fogData[6i][1u];
    let _e379 = (_e378 > 0f);
    phi_5633_ = _e379;
    if _e379 {
        let _e383 = unnamed_1.fogData[7i][3u];
        phi_5633_ = (_e383 > 0f);
    }
    let _e386 = phi_5633_;
    clouds_2 = _e386;
    let _e387 = (*l_4);
    let _e388 = (*l_4);
    if (dot(_e387, _e388) > 0f) {
        let _e394 = unnamed_1.fogData[4i][0u];
        local_54 = _e394;
    } else {
        local_54 = 0f;
    }
    let _e395 = local_54;
    let _e397 = (*ray_15);
    let _e398 = (*l_4);
    let _e400 = g_6;
    param_197 = _e400;
    param_198 = dot(_e397, _e398);
    let _e401 = phase_u0028_f1_u003b_f1_u003b((&param_197), (&param_198));
    sunPhase = ((3.1415927f * _e395) * _e401);
    let _e403 = sunPhase;
    let _e404 = (_e403 > 0f);
    phi_5665_ = _e404;
    if _e404 {
        let _e407 = unnamed_1.fogData[48i];
        phi_5665_ = any((_e407.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e412 = phi_5665_;
    sunlit = _e412;
    let _e416 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e416);
    let _e421 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e421);
    let _e426 = unnamed_1.fogData[4i][1u];
    let _e427 = (_e426 > 0f);
    phi_5683_ = _e427;
    if _e427 {
        let _e431 = unnamed.localLights[0i][0u];
        phi_5683_ = (_e431 > 0.5f);
    }
    let _e434 = phi_5683_;
    lamps = _e434;
    let _e435 = lamps;
    phi_5698_ = _e435;
    if _e435 {
        let _e439 = unnamed_1.fogData[2i][3u];
        let _e440 = rainHaze_1;
        let _e442 = snowHaze_1;
        let _e447 = unnamed_1.fogData[54i][2u];
        phi_5698_ = ((((_e439 + _e440) + _e442) + _e447) > 0f);
    }
    let _e451 = phi_5698_;
    halos = _e451;
    let _e452 = rainHaze_1;
    let _e453 = snowHaze_1;
    if ((_e452 + _e453) > 0f) {
        let _e456 = (*eye_8);
        param_199 = _e456;
        let _e457 = (*ray_15);
        param_200 = _e457;
        let _e458 = (*limit_5);
        param_201 = _e458;
        let _e459 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_199), (&param_200), (&param_201));
        local_55 = _e459;
    } else {
        let _e460 = (*limit_5);
        local_55 = vec2<f32>(_e460, 0f);
    }
    let _e462 = local_55;
    cover_3 = _e462;
    let _e463 = sunlit;
    let _e465 = volumes_1;
    let _e467 = (!(_e463) && (_e465 == 0i));
    phi_5728_ = _e467;
    if _e467 {
        let _e471 = unnamed_1.fogData[54i][2u];
        phi_5728_ = (_e471 <= 0f);
    }
    let _e474 = phi_5728_;
    phi_5736_ = _e474;
    if _e474 {
        let _e476 = cover_3[1u];
        let _e478 = cover_3[0u];
        phi_5736_ = (_e476 <= _e478);
    }
    let _e481 = phi_5736_;
    if _e481 {
        let _e482 = rainHaze_1;
        let _e483 = snowHaze_1;
        haze = (_e482 + _e483);
        let _e485 = (*eye_8);
        param_202 = _e485;
        let _e486 = (*ray_15);
        param_203 = _e486;
        let _e487 = (*limit_5);
        param_204 = _e487;
        let _e488 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_202), (&param_203), (&param_204));
        let _e490 = haze;
        let _e491 = (*limit_5);
        (*transmittance) = exp((-(_e488) - (_e490 * _e491)));
        let _e497 = unnamed_1.fogData[2i];
        let _e501 = unnamed_1.fogData[5i];
        let _e504 = (*transmittance);
        (*scattered_1) = ((_e497.xyz * _e501.xyz) * (1f - _e504));
        let _e507 = halos;
        if _e507 {
            let _e508 = haze;
            let _e509 = (*limit_5);
            let _e512 = haze;
            let _e513 = (*limit_5);
            let _e516 = (*eye_8);
            param_205 = _e516;
            let _e517 = (*ray_15);
            param_206 = _e517;
            let _e518 = (*limit_5);
            param_207 = _e518;
            let _e519 = (*offset_3);
            param_208 = _e519;
            let _e520 = (*tile_4);
            param_209 = _e520;
            let _e521 = rainHaze_1;
            param_210 = _e521;
            let _e522 = snowHaze_1;
            param_211 = _e522;
            let _e523 = cover_3;
            param_212 = _e523;
            param_213 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e508 * _e509));
            param_214 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e512 * _e513));
            let _e524 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212), (&param_213), (&param_214));
            let _e525 = (*scattered_1);
            (*scattered_1) = (_e525 + _e524);
        }
        return;
    }
    let _e527 = (*eye_8);
    param_215 = _e527;
    let _e528 = (*ray_15);
    param_216 = _e528;
    let _e529 = (*limit_5);
    param_217 = _e529;
    let _e530 = volumes_1;
    param_218 = _e530;
    let _e531 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_215), (&param_216), (&param_217), (&param_218));
    span_5 = _e531;
    let _e532 = (*limit_5);
    let _e533 = (*steps_1);
    even_1 = (_e532 / f32(_e533));
    let _e537 = span_5[1u];
    let _e539 = span_5[0u];
    crossed = max((_e537 - _e539), 0f);
    let _e542 = crossed;
    let _e543 = (*limit_5);
    let _e547 = crossed;
    let _e549 = crossed;
    let _e550 = even_1;
    extra = (((0.5f * (1f - (_e542 / _e543))) * _e547) / (_e549 + _e550));
    let _e553 = extra;
    let _e555 = (*limit_5);
    sparse = ((1f - _e553) / _e555);
    let _e557 = crossed;
    if (_e557 > 0f) {
        let _e559 = sparse;
        let _e560 = extra;
        let _e561 = crossed;
        local_56 = (_e559 + (_e560 / _e561));
    } else {
        let _e564 = sparse;
        local_56 = _e564;
    }
    let _e565 = local_56;
    dense = _e565;
    let _e566 = crossed;
    if (_e566 > 0f) {
        let _e569 = span_5[0u];
        let _e570 = sparse;
        local_57 = (_e569 * _e570);
    } else {
        local_57 = 2f;
    }
    let _e572 = local_57;
    enter_1 = _e572;
    let _e573 = enter_1;
    let _e574 = crossed;
    let _e575 = dense;
    leave = (_e573 + (_e574 * _e575));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e578 = k_6;
        if (_e578 < 256i) {
            let _e580 = k_6;
            let _e581 = (*steps_1);
            if (_e580 >= _e581) {
                break;
            }
            let _e583 = k_6;
            let _e585 = (*offset_3);
            let _e587 = (*steps_1);
            share_3 = ((f32(_e583) + _e585) / f32(_e587));
            let _e590 = share_3;
            let _e591 = sparse;
            t_7 = (_e590 / _e591);
            let _e593 = even_1;
            dt_1 = _e593;
            let _e594 = extra;
            if (_e594 > 0f) {
                let _e596 = share_3;
                let _e597 = enter_1;
                let _e599 = share_3;
                let _e600 = leave;
                within = ((_e596 >= _e597) && (_e599 < _e600));
                let _e603 = share_3;
                let _e604 = enter_1;
                if (_e603 >= _e604) {
                    let _e606 = within;
                    if _e606 {
                        let _e608 = span_5[0u];
                        let _e609 = share_3;
                        let _e610 = enter_1;
                        let _e612 = dense;
                        local_58 = (_e608 + ((_e609 - _e610) / _e612));
                    } else {
                        let _e616 = span_5[1u];
                        let _e617 = share_3;
                        let _e618 = leave;
                        let _e620 = sparse;
                        local_58 = (_e616 + ((_e617 - _e618) / _e620));
                    }
                    let _e623 = local_58;
                    t_7 = _e623;
                }
                let _e624 = (*steps_1);
                let _e626 = within;
                let _e627 = dense;
                let _e628 = sparse;
                dt_1 = (1f / (f32(_e624) * select(_e628, _e627, _e626)));
            }
            let _e632 = (*eye_8);
            let _e633 = (*ray_15);
            let _e634 = t_7;
            p_21 = (_e632 + (_e633 * _e634));
            let _e640 = unnamed_1.fogData[2i][3u];
            let _e644 = unnamed_1.fogData[3i][1u];
            let _e647 = p_21[1u];
            let _e651 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e640 * exp((-(_e644) * max((_e647 - _e651), 0f))));
            let _e657 = fog_1;
            base = _e657;
            let _e658 = t_7;
            let _e660 = cover_3[0u];
            let _e661 = (_e658 < _e660);
            phi_5991_ = _e661;
            if !(_e661) {
                let _e663 = t_7;
                let _e665 = cover_3[1u];
                phi_5991_ = (_e663 > _e665);
            }
            let _e668 = phi_5991_;
            open_1 = _e668;
            let _e669 = rainHaze_1;
            if (_e669 > 0f) {
                let _e671 = open_1;
                if _e671 {
                    let _e672 = rainHaze_1;
                    local_59 = _e672;
                } else {
                    let _e673 = rainHaze_1;
                    let _e674 = p_21;
                    param_219 = _e674;
                    param_220 = 0i;
                    let _e675 = airCover_u0028_vf3_u003b_i1_u003b((&param_219), (&param_220));
                    local_59 = (_e673 * (1f - _e675));
                }
                let _e678 = local_59;
                let _e679 = fog_1;
                fog_1 = (_e679 + _e678);
            }
            let _e681 = snowHaze_1;
            if (_e681 > 0f) {
                let _e683 = open_1;
                if _e683 {
                    let _e684 = snowHaze_1;
                    local_60 = _e684;
                } else {
                    let _e685 = snowHaze_1;
                    let _e686 = p_21;
                    param_221 = _e686;
                    param_222 = 1i;
                    let _e687 = airCover_u0028_vf3_u003b_i1_u003b((&param_221), (&param_222));
                    local_60 = (_e685 * (1f - _e687));
                }
                let _e690 = local_60;
                let _e691 = fog_1;
                fog_1 = (_e691 + _e690);
            }
            let _e693 = p_21;
            param_223 = _e693;
            let _e694 = mistDensity_u0028_vf3_u003b((&param_223));
            let _e695 = fog_1;
            fog_1 = (_e695 + _e694);
            let _e697 = fog_1;
            extinction = _e697;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e698 = v_5;
                if (_e698 < 8i) {
                    let _e700 = v_5;
                    let _e701 = volumes_1;
                    if (_e700 >= _e701) {
                        break;
                    }
                    let _e703 = v_5;
                    param_224 = _e703;
                    let _e704 = p_21;
                    param_225 = _e704;
                    let _e705 = time_3;
                    param_226 = _e705;
                    let _e706 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_224), (&param_225), (&param_226));
                    density_4 = _e706;
                    let _e707 = density_4;
                    if (_e707 <= 0f) {
                        continue;
                    }
                    let _e709 = v_5;
                    let _e715 = unnamed_1.fogData[((8i + (5i * _e709)) + 1i)];
                    material = _e715;
                    let _e716 = density_4;
                    let _e717 = extinction;
                    extinction = (_e717 + _e716);
                    let _e719 = material;
                    let _e721 = density_4;
                    let _e723 = smoke;
                    smoke = (_e723 + (_e719.xyz * _e721));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e725 = v_5;
                    v_5 = (_e725 + 1i);
                }
            }
            let _e727 = extinction;
            if (_e727 <= 0.0000001f) {
                continue;
            }
            let _e729 = sunlit;
            if _e729 {
                let _e730 = p_21;
                param_227 = _e730;
                let _e731 = sunShadow_u0028_vf3_u003b((&param_227));
                local_61 = _e731;
            } else {
                local_61 = 0f;
            }
            let _e732 = local_61;
            sun_2 = _e732;
            let _e733 = sun_2;
            if (_e733 > 0f) {
                let _e735 = p_21;
                param_228 = _e735;
                let _e736 = smokeSun_u0028_vf3_u003b((&param_228));
                let _e737 = sun_2;
                sun_2 = (_e737 * _e736);
            }
            let _e739 = clouds_2;
            let _e740 = sun_2;
            if (_e739 && (_e740 > 0f)) {
                let _e743 = p_21;
                param_229 = _e743;
                let _e744 = (*l_4);
                param_230 = _e744;
                let _e746 = unnamed.cloudLayer;
                param_231 = _e746;
                let _e748 = unnamed.cloudMap;
                param_232 = _e748;
                let _e749 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_229), (&param_230), (&param_231), (&param_232));
                let _e750 = sun_2;
                sun_2 = (_e750 * _e749);
            }
            let _e752 = sunPhase;
            let _e753 = sun_2;
            let _e757 = unnamed_1.fogData[48i];
            let _e762 = unnamed_1.fogData[5i];
            light_3 = ((_e757.xyz * (_e752 * _e753)) + _e762.xyz);
            let _e767 = unnamed_1.fogData[2i];
            let _e769 = fog_1;
            let _e771 = smoke;
            let _e773 = light_3;
            source_2 = (((_e767.xyz * _e769) + _e771) * _e773);
            let _e775 = lamps;
            phi_6156_ = _e775;
            if _e775 {
                let _e776 = smoke;
                phi_6156_ = any((_e776 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e780 = phi_6156_;
            if _e780 {
                let _e781 = smoke;
                let _e785 = unnamed_1.fogData[4i][1u];
                let _e787 = p_21;
                param_233 = _e787;
                let _e788 = t_7;
                param_234 = _e788;
                let _e789 = (*tile_4);
                param_235 = _e789;
                let _e790 = (*ray_15);
                param_236 = _e790;
                let _e791 = g_6;
                param_237 = _e791;
                let _e792 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_233), (&param_234), (&param_235), (&param_236), (&param_237));
                let _e794 = source_2;
                source_2 = (_e794 + ((_e781 * _e785) * _e792));
            }
            let _e796 = extinction;
            let _e798 = dt_1;
            fade = exp((-(_e796) * _e798));
            let _e801 = (*transmittance);
            let _e802 = source_2;
            let _e804 = fade;
            let _e807 = extinction;
            let _e810 = (*scattered_1);
            (*scattered_1) = (_e810 + (((_e802 * _e801) * (1f - _e804)) / vec3(_e807)));
            let _e812 = fade;
            let _e813 = (*transmittance);
            (*transmittance) = (_e813 * _e812);
            let _e815 = extinction;
            let _e816 = base;
            let _e818 = dt_1;
            let _e820 = thicker_1;
            thicker_1 = (_e820 + ((_e815 - _e816) * _e818));
            let _e822 = t_7;
            let _e823 = dt_1;
            passed = vec4((_e822 + (0.5f * _e823)));
            let _e827 = early_1;
            let _e828 = thicker_1;
            let _e830 = (*limit_5);
            let _e832 = passed;
            early_1 = select(_e827, vec4(_e828), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e830) >= _e832));
            let _e835 = late_1;
            let _e836 = thicker_1;
            let _e838 = (*limit_5);
            let _e840 = passed;
            late_1 = select(_e835, vec4(_e836), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e838) >= _e840));
            continue;
        } else {
            break;
        }
        continuing {
            let _e843 = k_6;
            k_6 = (_e843 + 1i);
        }
    }
    let _e845 = halos;
    if _e845 {
        let _e846 = (*eye_8);
        param_238 = _e846;
        let _e847 = (*ray_15);
        param_239 = _e847;
        let _e848 = (*limit_5);
        param_240 = _e848;
        let _e849 = (*offset_3);
        param_241 = _e849;
        let _e850 = (*tile_4);
        param_242 = _e850;
        let _e851 = rainHaze_1;
        param_243 = _e851;
        let _e852 = snowHaze_1;
        param_244 = _e852;
        let _e853 = cover_3;
        param_245 = _e853;
        let _e854 = early_1;
        param_246 = _e854;
        let _e855 = late_1;
        param_247 = _e855;
        let _e856 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
        let _e857 = (*scattered_1);
        (*scattered_1) = (_e857 + _e856);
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
    var phi_6399_: bool;
    var phi_6416_: bool;

    let _e271 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e271);
    v_6 = 0i;
    loop {
        let _e273 = v_6;
        if (_e273 < 8i) {
            let _e275 = v_6;
            let _e276 = volumes_2;
            if (_e275 >= _e276) {
                break;
            }
            let _e278 = v_6;
            let _e285 = unnamed_1.fogData[((8i + (5i * _e278)) + 4i)][0u];
            if (_e285 <= 0f) {
                continue;
            }
            let _e287 = v_6;
            param_248 = _e287;
            let _e288 = (*eye_9);
            param_249 = _e288;
            let _e289 = (*ray_16);
            param_250 = _e289;
            let _e290 = (*limit_6);
            param_251 = _e290;
            let _e291 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_248), (&param_249), (&param_250), (&param_251));
            a_13 = _e291;
            let _e292 = v_6;
            param_252 = _e292;
            let _e293 = (*eye_9);
            param_253 = _e293;
            let _e294 = (*other_1);
            param_254 = _e294.xyz;
            let _e297 = (*other_1)[3u];
            param_255 = _e297;
            let _e298 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_252), (&param_253), (&param_254), (&param_255));
            b_8 = _e298;
            let _e300 = a_13[1u];
            let _e302 = a_13[0u];
            let _e303 = (_e300 <= _e302);
            phi_6399_ = _e303;
            if _e303 {
                let _e305 = b_8[1u];
                let _e307 = b_8[0u];
                phi_6399_ = (_e305 <= _e307);
            }
            let _e310 = phi_6399_;
            if _e310 {
                continue;
            }
            let _e312 = a_13[1u];
            let _e314 = a_13[0u];
            let _e315 = (_e312 <= _e314);
            phi_6416_ = _e315;
            if !(_e315) {
                let _e318 = b_8[1u];
                let _e320 = b_8[0u];
                phi_6416_ = (_e318 <= _e320);
            }
            let _e323 = phi_6416_;
            if _e323 {
                return false;
            }
            let _e325 = a_13[0u];
            let _e327 = b_8[0u];
            let _e331 = a_13[1u];
            let _e333 = b_8[1u];
            let _e337 = v_6;
            let _e344 = unnamed_1.fogData[((8i + (5i * _e337)) + 1i)][3u];
            if ((max(abs((_e325 - _e327)), abs((_e331 - _e333))) * _e344) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e347 = v_6;
            v_6 = (_e347 + 1i);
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
    var local_62: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6537_: bool;
    var phi_6659_: bool;

    let _e277 = (*eye_10)[1u];
    let _e279 = (*ray_17)[1u];
    let _e280 = (*near_2);
    let _e284 = (*eye_10)[1u];
    let _e286 = (*ray_17)[1u];
    let _e287 = (*far_2);
    low_4 = min((_e277 + (_e279 * _e280)), (_e284 + (_e286 * _e287)));
    let _e294 = unnamed_1.fogData[2i][3u];
    let _e298 = unnamed_1.fogData[3i][1u];
    let _e300 = low_4;
    let _e304 = unnamed_1.fogData[3i][0u];
    let _e313 = unnamed.weatherData[0i][3u];
    let _e319 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e294 * exp((-(_e298) * max((_e300 - _e304), 0f)))) + (0.012f * _e313)) + (0.03f * _e319));
    let _e325 = unnamed_1.fogData[54i][2u];
    if (_e325 > 0f) {
        k_7 = 0i;
        loop {
            let _e327 = k_7;
            if (_e327 < 3i) {
                let _e329 = (*eye_10);
                let _e330 = (*ray_17);
                let _e331 = (*near_2);
                let _e332 = (*far_2);
                let _e333 = k_7;
                p_22 = (_e329 + (_e330 * mix(_e331, _e332, (0.5f * f32(_e333)))));
                let _e339 = p_22;
                param_256 = _e339.xz;
                let _e341 = mistAt_u0028_vf2_u003b((&param_256));
                here_2 = _e341;
                let _e343 = here_2[1u];
                let _e344 = (_e343 > 0f);
                phi_6537_ = _e344;
                if _e344 {
                    let _e346 = p_22[1u];
                    let _e348 = here_2[0u];
                    let _e352 = unnamed_1.fogData[54i][0u];
                    let _e357 = unnamed_1.fogData[54i][3u];
                    let _e361 = unnamed_1.fogData[54i][1u];
                    phi_6537_ = (_e346 < ((_e348 + _e352) + (_e357 * _e361)));
                }
                let _e366 = phi_6537_;
                if _e366 {
                    let _e370 = unnamed_1.fogData[54i][2u];
                    let _e371 = sum_3;
                    sum_3 = (_e371 + _e370);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e373 = k_7;
                k_7 = (_e373 + 1i);
            }
        }
    }
    let _e378 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e378);
    v_7 = 0i;
    loop {
        let _e380 = v_7;
        if (_e380 < 8i) {
            let _e382 = v_7;
            let _e383 = volumes_3;
            if (_e382 >= _e383) {
                break;
            }
            let _e385 = v_7;
            let _e392 = unnamed_1.fogData[((8i + (5i * _e385)) + 4i)][0u];
            if (_e392 > 0f) {
                let _e394 = v_7;
                param_257 = _e394;
                let _e395 = (*eye_10);
                param_258 = _e395;
                let _e396 = (*ray_17);
                param_259 = _e396;
                let _e397 = (*far_2);
                param_260 = _e397;
                let _e398 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_257), (&param_258), (&param_259), (&param_260));
                part_4 = _e398;
                let _e400 = part_4[1u];
                let _e402 = part_4[0u];
                let _e403 = (*near_2);
                if (_e400 > max(_e402, _e403)) {
                    let _e406 = v_7;
                    let _e413 = unnamed_1.fogData[((8i + (5i * _e406)) + 1i)][3u];
                    let _e415 = sum_3;
                    sum_3 = (_e415 + (1.7f * _e413));
                }
                continue;
            }
            let _e417 = v_7;
            let _e423 = unnamed_1.fogData[((8i + (5i * _e417)) + 0i)];
            sphere_1 = _e423;
            let _e424 = sphere_1;
            let _e426 = (*eye_10);
            local_62 = (_e424.xyz - _e426);
            let _e428 = local_62;
            let _e429 = (*ray_17);
            middle_1 = dot(_e428, _e429);
            let _e432 = sphere_1[3u];
            let _e434 = sphere_1[3u];
            r2_3 = (_e432 * _e434);
            let _e436 = r2_3;
            let _e437 = local_62;
            let _e438 = local_62;
            let _e440 = middle_1;
            let _e441 = middle_1;
            inside_5 = (_e436 - (dot(_e437, _e438) - (_e440 * _e441)));
            let _e445 = inside_5;
            if (_e445 <= 0f) {
                continue;
            }
            let _e447 = inside_5;
            reach_2 = sqrt(_e447);
            let _e449 = inside_5;
            let _e450 = r2_3;
            depth_4 = (_e449 / _e450);
            let _e452 = middle_1;
            let _e453 = reach_2;
            let _e455 = (*far_2);
            let _e456 = ((_e452 - _e453) < _e455);
            phi_6659_ = _e456;
            if _e456 {
                let _e457 = middle_1;
                let _e458 = reach_2;
                let _e460 = (*near_2);
                phi_6659_ = ((_e457 + _e458) > _e460);
            }
            let _e463 = phi_6659_;
            if _e463 {
                let _e464 = depth_4;
                let _e466 = depth_4;
                let _e468 = v_7;
                let _e475 = unnamed_1.fogData[((8i + (5i * _e468)) + 1i)][3u];
                let _e477 = sum_3;
                sum_3 = (_e477 + (((1.7f * _e464) * _e466) * _e475));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e479 = v_7;
            v_7 = (_e479 + 1i);
        }
    }
    let _e481 = sum_3;
    return _e481;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e255 = (*position_1);
    let _e256 = (*size_7);
    ndc = (((_e255 / vec2<f32>(_e256)) * 2f) - vec2(1f));
    let _e263 = ndc[1u];
    ndc[1u] = -(_e263);
    let _e266 = ndc;
    return _e266;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_261: vec2<f32>;
    var param_262: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_63: vec4<f32>;

    let _e261 = (*at_12);
    texel_5 = (vec2(2i) * _e261);
    let _e266 = unnamed_1.fogMatrices[0i];
    let _e267 = texel_5;
    param_261 = (vec2<f32>(_e267) + vec2(1f));
    let _e271 = (*size_8);
    param_262 = _e271;
    let _e272 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_261), (&param_262));
    let _e273 = texel_5;
    let _e274 = textureLoad(sceneDepthTexture, _e273, 0i);
    hit = (_e266 * vec4<f32>(_e272.x, _e272.y, _e274.x, 1f));
    let _e280 = hit;
    let _e283 = hit[3u];
    let _e288 = unnamed_1.fogData[0i];
    path = ((_e280.xyz / vec3(_e283)) - _e288.xyz);
    let _e291 = path;
    dist_1 = length(_e291);
    let _e293 = dist_1;
    let _e295 = dist_1;
    if ((_e293 > 0.00001f) && (_e295 < 1000000000000000000000000000000f)) {
        let _e298 = path;
        let _e299 = dist_1;
        let _e301 = (_e298 / vec3(_e299));
        let _e302 = dist_1;
        let _e306 = unnamed_1.fogData[3i][3u];
        local_63 = vec4<f32>(_e301.x, _e301.y, _e301.z, min(_e302, _e306));
    } else {
        local_63 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e312 = local_63;
    return _e312;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e256 = (*f_8);
    g_7 = (1f - _e256);
    let _e258 = (*f_8);
    let _e259 = (*f_8);
    f2_ = (_e258 * _e259);
    let _e261 = g_7;
    let _e262 = g_7;
    g2_ = (_e261 * _e262);
    let _e264 = g2_;
    let _e265 = g_7;
    let _e267 = f2_;
    let _e269 = (*f_8);
    let _e273 = g2_;
    let _e275 = g_7;
    let _e279 = f2_;
    let _e280 = (*f_8);
    return (vec4<f32>((_e264 * _e265), (4f - ((3f * _e267) * (2f - _e269))), (4f - ((3f * _e273) * (2f - _e275))), (_e279 * _e280)) / vec4(6f));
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
    var phi_6836_: bool;
    var phi_6889_: bool;

    let _e283 = (*size_9);
    last_2 = ((_e283 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e289 = (*texel_6);
    first_6 = (((_e289 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e297 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e297 & vec2(1i))) * 0.5f));
    let _e305 = f_9[0u];
    param_263 = _e305;
    let _e306 = spline_u0028_f1_u003b((&param_263));
    across_3 = _e306;
    let _e308 = f_9[1u];
    param_264 = _e308;
    let _e309 = spline_u0028_f1_u003b((&param_264));
    down = _e309;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e310 = (*limit_7);
    near_3 = _e310;
    let _e311 = (*limit_7);
    far_3 = _e311;
    i_9 = 0i;
    loop {
        let _e312 = i_9;
        if (_e312 < 16i) {
            let _e314 = i_9;
            let _e315 = first_6;
            let _e316 = i_9;
            let _e318 = i_9;
            let _e323 = last_2;
            param_265 = clamp((_e315 + vec2<i32>((_e316 & 3i), (_e318 >> u32(2i)))), vec2<i32>(0i, 0i), _e323);
            let _e325 = (*size_9);
            param_266 = _e325;
            let _e326 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_265), (&param_266));
            ends[_e314] = _e326.w;
            let _e329 = near_3;
            let _e330 = i_9;
            let _e332 = ends[_e330];
            near_3 = min(_e329, _e332);
            let _e334 = far_3;
            let _e335 = i_9;
            let _e337 = ends[_e335];
            far_3 = max(_e334, _e337);
            let _e339 = i_9;
            let _e342 = across_3[(_e339 & 3i)];
            let _e343 = i_9;
            let _e347 = down[(_e343 >> u32(2i))];
            let _e349 = i_9;
            let _e351 = ends[_e349];
            let _e353 = mean_1;
            mean_1 = (_e353 + ((_e342 * _e347) * _e351));
            continue;
        } else {
            break;
        }
        continuing {
            let _e355 = i_9;
            i_9 = (_e355 + 1i);
        }
    }
    let _e357 = (*eye_11);
    param_267 = _e357;
    let _e358 = (*ray_18);
    param_268 = _e358;
    let _e359 = near_3;
    param_269 = _e359;
    let _e360 = far_3;
    param_270 = _e360;
    let _e361 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_267), (&param_268), (&param_269), (&param_270));
    density_5 = _e361;
    let _e362 = far_3;
    let _e363 = near_3;
    let _e365 = density_5;
    let _e367 = (((_e362 - _e363) * _e365) < 0.25f);
    phi_6836_ = _e367;
    if _e367 {
        let _e368 = mean_1;
        let _e369 = (*limit_7);
        let _e372 = density_5;
        phi_6836_ = ((abs((_e368 - _e369)) * _e372) < 0.02f);
    }
    let _e376 = phi_6836_;
    whole_1 = _e376;
    i_10 = 0i;
    loop {
        let _e377 = i_10;
        if (_e377 < 16i) {
            let _e379 = i_10;
            let _e382 = across_3[(_e379 & 3i)];
            let _e383 = i_10;
            let _e387 = down[(_e383 >> u32(2i))];
            weight = (_e382 * _e387);
            let _e389 = first_6;
            let _e390 = i_10;
            let _e392 = i_10;
            let _e397 = last_2;
            let _e399 = textureLoad(marchedTexture, clamp((_e389 + vec2<i32>((_e390 & 3i), (_e392 >> u32(2i)))), vec2<i32>(0i, 0i), _e397), 0i);
            marchedFog = _e399;
            let _e400 = whole_1;
            let _e401 = !(_e400);
            phi_6889_ = _e401;
            if _e401 {
                let _e402 = i_10;
                let _e404 = ends[_e402];
                let _e405 = (*limit_7);
                let _e408 = density_5;
                let _e411 = marchedFog[3u];
                phi_6889_ = (((abs((_e404 - _e405)) * _e408) * _e411) > 0.035f);
            }
            let _e415 = phi_6889_;
            if _e415 {
                continue;
            }
            let _e416 = weight;
            let _e417 = marchedFog;
            let _e419 = sum_4;
            sum_4 = (_e419 + (_e417 * _e416));
            let _e421 = weight;
            let _e422 = total_1;
            total_1 = (_e422 + _e421);
            continue;
        } else {
            break;
        }
        continuing {
            let _e424 = i_10;
            i_10 = (_e424 + 1i);
        }
    }
    let _e426 = sum_4;
    let _e427 = total_1;
    (*fog_2) = (_e426 / vec4(max(_e427, 0.00001f)));
    let _e431 = total_1;
    return (_e431 > 0.15f);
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
    var phi_6931_: bool;
    var phi_7091_: bool;

    let _e311 = unnamed_1.fogData[5i][3u];
    let _e312 = (_e311 <= 0f);
    phi_6931_ = _e312;
    if _e312 {
        let _e313 = (*texel_7);
        param_271 = _e313;
        let _e314 = (*size_10);
        param_272 = _e314;
        let _e315 = (*eye_12);
        param_273 = _e315;
        let _e316 = (*ray_19);
        param_274 = _e316;
        let _e317 = (*limit_8);
        param_275 = _e317;
        let _e318 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276));
        let _e319 = param_276;
        (*fog_3) = _e319;
        phi_6931_ = _e318;
    }
    let _e321 = phi_6931_;
    if _e321 {
        return true;
    }
    let _e322 = (*size_10);
    last_3 = ((_e322 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e328 = (*texel_7);
    first_7 = ((_e328 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e334 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e334 & vec2(1i))) * 0.5f));
    let _e342 = f_10[0u];
    let _e345 = f_10[1u];
    let _e349 = f_10[0u];
    let _e351 = f_10[1u];
    let _e355 = f_10[0u];
    let _e358 = f_10[1u];
    let _e361 = f_10[0u];
    let _e363 = f_10[1u];
    weights = vec4<f32>(((1f - _e342) * (1f - _e345)), (_e349 * (1f - _e351)), ((1f - _e355) * _e358), (_e361 * _e363));
    let _e366 = first_7;
    let _e369 = last_3;
    across_4 = min((_e366 + vec2(1i)), _e369);
    let _e371 = first_7;
    first_7 = max(_e371, vec2<i32>(0i, 0i));
    let _e374 = across_4[0u];
    let _e376 = first_7[1u];
    right = vec2<i32>(_e374, _e376);
    let _e379 = first_7[0u];
    let _e381 = across_4[1u];
    below_2 = vec2<i32>(_e379, _e381);
    let _e383 = first_7;
    param_277 = _e383;
    let _e384 = (*size_10);
    param_278 = _e384;
    let _e385 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_277), (&param_278));
    a_14 = _e385;
    let _e386 = right;
    param_279 = _e386;
    let _e387 = (*size_10);
    param_280 = _e387;
    let _e388 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_279), (&param_280));
    b_9 = _e388;
    let _e389 = below_2;
    param_281 = _e389;
    let _e390 = (*size_10);
    param_282 = _e390;
    let _e391 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_281), (&param_282));
    c_9 = _e391;
    let _e392 = across_4;
    param_283 = _e392;
    let _e393 = (*size_10);
    param_284 = _e393;
    let _e394 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_283), (&param_284));
    d_4 = _e394;
    let _e396 = a_14[3u];
    let _e398 = b_9[3u];
    let _e400 = c_9[3u];
    let _e402 = d_4[3u];
    ends_1 = vec4<f32>(_e396, _e398, _e400, _e402);
    let _e404 = (*limit_8);
    let _e406 = ends_1[0u];
    let _e408 = ends_1[1u];
    let _e411 = ends_1[2u];
    let _e413 = ends_1[3u];
    near_4 = min(_e404, min(min(_e406, _e408), min(_e411, _e413)));
    let _e417 = (*limit_8);
    let _e419 = ends_1[0u];
    let _e421 = ends_1[1u];
    let _e424 = ends_1[2u];
    let _e426 = ends_1[3u];
    far_4 = max(_e417, max(max(_e419, _e421), max(_e424, _e426)));
    let _e430 = (*eye_12);
    param_285 = _e430;
    let _e431 = (*ray_19);
    param_286 = _e431;
    let _e432 = near_4;
    param_287 = _e432;
    let _e433 = far_4;
    param_288 = _e433;
    let _e434 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_285), (&param_286), (&param_287), (&param_288));
    density_6 = _e434;
    let _e435 = far_4;
    let _e436 = near_4;
    let _e438 = density_6;
    let _e440 = (((_e435 - _e436) * _e438) > 0.25f);
    phi_7091_ = _e440;
    if !(_e440) {
        let _e442 = weights;
        let _e443 = ends_1;
        let _e445 = (*limit_8);
        let _e448 = density_6;
        phi_7091_ = ((abs((dot(_e442, _e443) - _e445)) * _e448) > 0.02f);
    }
    let _e452 = phi_7091_;
    if _e452 {
        let _e453 = ends_1;
        let _e454 = (*limit_8);
        let _e458 = density_6;
        let _e462 = weights;
        weights = (_e462 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e453 - vec4(_e454))) * _e458) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e467 = unnamed_1.fogData[5i][3u];
    if (_e467 > 0f) {
        let _e469 = (*eye_12);
        param_289 = _e469;
        let _e470 = (*ray_19);
        param_290 = _e470;
        let _e471 = (*limit_8);
        param_291 = _e471;
        let _e472 = a_14;
        param_292 = _e472;
        let _e473 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_289), (&param_290), (&param_291), (&param_292));
        let _e475 = (*eye_12);
        param_293 = _e475;
        let _e476 = (*ray_19);
        param_294 = _e476;
        let _e477 = (*limit_8);
        param_295 = _e477;
        let _e478 = b_9;
        param_296 = _e478;
        let _e479 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_293), (&param_294), (&param_295), (&param_296));
        let _e481 = (*eye_12);
        param_297 = _e481;
        let _e482 = (*ray_19);
        param_298 = _e482;
        let _e483 = (*limit_8);
        param_299 = _e483;
        let _e484 = c_9;
        param_300 = _e484;
        let _e485 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_297), (&param_298), (&param_299), (&param_300));
        let _e487 = (*eye_12);
        param_301 = _e487;
        let _e488 = (*ray_19);
        param_302 = _e488;
        let _e489 = (*limit_8);
        param_303 = _e489;
        let _e490 = d_4;
        param_304 = _e490;
        let _e491 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_301), (&param_302), (&param_303), (&param_304));
        let _e494 = weights;
        weights = (_e494 * vec4<f32>(select(0f, 1f, _e473), select(0f, 1f, _e479), select(0f, 1f, _e485), select(0f, 1f, _e491)));
    }
    let _e496 = weights;
    sum_5 = dot(_e496, vec4<f32>(1f, 1f, 1f, 1f));
    let _e498 = sum_5;
    if (_e498 <= 0f) {
        return false;
    }
    let _e501 = weights[0u];
    let _e502 = first_7;
    let _e503 = textureLoad(marchedTexture, _e502, 0i);
    let _e506 = weights[1u];
    let _e507 = right;
    let _e508 = textureLoad(marchedTexture, _e507, 0i);
    let _e512 = weights[2u];
    let _e513 = below_2;
    let _e514 = textureLoad(marchedTexture, _e513, 0i);
    let _e518 = weights[3u];
    let _e519 = across_4;
    let _e520 = textureLoad(marchedTexture, _e519, 0i);
    let _e523 = sum_5;
    (*fog_3) = (((((_e503 * _e501) + (_e508 * _e506)) + (_e514 * _e512)) + (_e520 * _e518)) / vec4(_e523));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e253 = (*p_23);
    return fract((52.982918f * fract(dot(_e253, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_64: vec3<f32>;

    let _e256 = (*v_8);
    let _e257 = (*v_8);
    length2_ = dot(_e256, _e257);
    let _e259 = length2_;
    if (_e259 > 0.00000000000000000001f) {
        let _e261 = (*v_8);
        let _e262 = length2_;
        local_64 = (_e261 * inverseSqrt(_e262));
    } else {
        let _e265 = (*fallback);
        local_64 = _e265;
    }
    let _e266 = local_64;
    return _e266;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_65: vec2<i32>;
    var position_2: vec2<f32>;
    var local_66: vec2<f32>;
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
    var phi_7480_: bool;
    var phi_7565_: bool;
    var phi_7586_: bool;
    var phi_7672_: bool;
    var phi_7788_: bool;
    var phi_7789_: bool;

    let _e351 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e351);
    let _e356 = unnamed_1.fogData[52i][3u];
    if (i32(_e356) == 1i) {
        let _e359 = gl_FragCoord_1;
        local_65 = (vec2(2i) * vec2<i32>(_e359.xy));
    } else {
        let _e364 = gl_FragCoord_1;
        local_65 = vec2<i32>(_e364.xy);
    }
    let _e367 = local_65;
    let _e368 = size_11;
    texel_8 = min(_e367, (_e368 - vec2(1i)));
    let _e375 = unnamed_1.fogData[52i][3u];
    if (i32(_e375) == 1i) {
        let _e378 = texel_8;
        local_66 = (vec2<f32>(_e378) + vec2(1f));
    } else {
        let _e382 = gl_FragCoord_1;
        local_66 = _e382.xy;
    }
    let _e384 = local_66;
    position_2 = _e384;
    let _e385 = position_2;
    param_305 = _e385;
    let _e386 = size_11;
    param_306 = _e386;
    let _e387 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_305), (&param_306));
    ndc_1 = _e387;
    let _e388 = texel_8;
    let _e389 = textureLoad(sceneDepthTexture, _e388, 0i);
    d_5 = _e389.x;
    let _e391 = d_5;
    sky_1 = (_e391 <= 0f);
    let _e395 = unnamed_1.fogMatrices[0i];
    let _e396 = ndc_1;
    let _e397 = d_5;
    hit_1 = (_e395 * vec4<f32>(_e396.x, _e396.y, _e397, 1f));
    let _e404 = unnamed_1.fogData[0i];
    eye_13 = _e404.xyz;
    let _e408 = unnamed_1.fogData[1i];
    param_307 = _e408.xyz;
    param_308 = vec3<f32>(0f, 0f, 0f);
    let _e410 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
    l_5 = _e410;
    let _e411 = l_5;
    let _e412 = l_5;
    if (dot(_e411, _e412) > 0f) {
        let _e418 = unnamed_1.fogData[4i][0u];
        local_67 = _e418;
    } else {
        local_67 = 0f;
    }
    let _e419 = local_67;
    sunScale = _e419;
    let _e420 = hit_1;
    let _e423 = hit_1[3u];
    let _e426 = eye_13;
    path_1 = ((_e420.xyz / vec3(_e423)) - _e426);
    let _e428 = path_1;
    dist_2 = length(_e428);
    let _e430 = dist_2;
    let _e432 = !((_e430 > 0.00001f));
    phi_7480_ = _e432;
    if !(_e432) {
        let _e434 = dist_2;
        phi_7480_ = !((_e434 < 1000000000000000000000000000000f));
    }
    let _e438 = phi_7480_;
    if _e438 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e439 = path_1;
    let _e440 = dist_2;
    ray_20 = (_e439 / vec3(_e440));
    let _e446 = unnamed_1.fogData[0i][3u];
    time_4 = _e446;
    let _e447 = dist_2;
    let _e451 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e447, _e451);
    let _e456 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e456), 1i);
    let _e459 = gl_FragCoord_1;
    rows_1 = _e459.xy;
    let _e464 = unnamed_1.fogData[52i][3u];
    if (i32(_e464) == 1i) {
        let _e468 = size_11[1u];
        local_68 = ((_e468 + 1i) / 2i);
    } else {
        let _e472 = size_11[1u];
        local_68 = _e472;
    }
    let _e473 = local_68;
    let _e476 = rows_1[1u];
    rows_1[1u] = (f32(_e473) - _e476);
    let _e479 = rows_1;
    param_309 = _e479;
    let _e480 = dither_u0028_vf2_u003b((&param_309));
    let _e484 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e480 + fract(_e484)));
    let _e490 = unnamed.localLights[1i];
    grid_2 = _e490;
    let _e491 = ndc_1;
    let _e495 = grid_2;
    let _e499 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e491 * 0.5f) + vec2(0.5f)) * _e495.xy)), vec2<f32>(0f, 0f), max((_e499.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e509 = unnamed_1.fogData[6i][1u];
    let _e510 = (_e509 > 0f);
    phi_7565_ = _e510;
    if _e510 {
        let _e514 = unnamed_1.fogData[7i][3u];
        phi_7565_ = (_e514 > 0f);
    }
    let _e517 = phi_7565_;
    clouds_3 = _e517;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e521 = unnamed_1.fogData[52i][3u];
    let _e523 = (i32(_e521) == 2i);
    phi_7586_ = _e523;
    if _e523 {
        let _e524 = texel_8;
        param_310 = _e524;
        let _e525 = size_11;
        param_311 = _e525;
        let _e526 = eye_13;
        param_312 = _e526;
        let _e527 = ray_20;
        param_313 = _e527;
        let _e528 = limit_9;
        param_314 = _e528;
        let _e529 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
        let _e530 = param_315;
        blended = _e530;
        phi_7586_ = _e529;
    }
    let _e532 = phi_7586_;
    if _e532 {
        let _e533 = blended;
        scattered_2 = _e533.xyz;
        let _e536 = blended[3u];
        transmittance_1 = _e536;
    } else {
        let _e537 = eye_13;
        param_316 = _e537;
        let _e538 = ray_20;
        param_317 = _e538;
        let _e539 = l_5;
        param_318 = _e539;
        let _e540 = limit_9;
        param_319 = _e540;
        let _e541 = steps_2;
        param_320 = _e541;
        let _e542 = offset_4;
        param_321 = _e542;
        let _e543 = tile_5;
        param_322 = _e543;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323), (&param_324));
        let _e544 = param_323;
        scattered_2 = _e544;
        let _e545 = param_324;
        transmittance_1 = _e545;
    }
    let _e549 = unnamed_1.fogData[52i][3u];
    if (i32(_e549) == 1i) {
        let _e552 = scattered_2;
        let _e555 = clamp(_e552, vec3(0f), vec3(65504f));
        let _e556 = transmittance_1;
        pixel = vec4<f32>(_e555.x, _e555.y, _e555.z, _e556);
        return;
    }
    let _e561 = transmittance_1;
    clearing_1 = _e561;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e562 = dist_2;
    smokeAt = _e562;
    let _e566 = unnamed_1.fogData[48i][3u];
    if (i32(_e566) > 0i) {
        let _e569 = texel_8;
        let _e570 = textureLoad(resolvedSmokeTexture, _e569, 0i);
        smoke_1 = _e570;
        let _e572 = smoke_1[3u];
        smoke_1[3u] = clamp(_e572, 0f, 1f);
        let _e575 = scattered_2;
        let _e576 = transmittance_1;
        air = vec4<f32>(_e575.x, _e575.y, _e575.z, _e576);
        let _e582 = smoke_1[3u];
        let _e583 = (_e582 > 0f);
        phi_7672_ = _e583;
        if !(_e583) {
            let _e585 = smoke_1;
            phi_7672_ = any((_e585.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e590 = phi_7672_;
        if _e590 {
            let _e591 = texel_8;
            let _e592 = textureLoad(accumulationLayerTexture, _e591, 0i);
            layered = _e592;
            let _e596 = unnamed_1.fogData[48i][3u];
            let _e601 = layered[((i32(_e596) - 1i) / 4i)];
            weight_1 = _e601;
            let _e602 = weight_1;
            if (_e602 > 0.0001f) {
                let _e607 = unnamed_1.fogData[48i][3u];
                let _e612 = layered[((i32(_e607) - 1i) & 3i)];
                let _e613 = weight_1;
                let _e615 = dist_2;
                smokeAt = clamp((_e612 / _e613), 0.001f, _e615);
            }
            let _e617 = smokeAt;
            let _e618 = limit_9;
            if (_e617 < _e618) {
                let _e620 = steps_2;
                let _e623 = eye_13;
                param_325 = _e623;
                let _e624 = ray_20;
                param_326 = _e624;
                let _e625 = l_5;
                param_327 = _e625;
                let _e626 = smokeAt;
                param_328 = _e626;
                param_329 = clamp((_e620 / 3i), 1i, 16i);
                let _e627 = offset_4;
                param_330 = _e627;
                let _e628 = tile_5;
                param_331 = _e628;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                let _e629 = param_332;
                air[0u] = _e629.x;
                air[1u] = _e629.y;
                air[2u] = _e629.z;
                let _e636 = param_333;
                air[3u] = _e636;
            }
        }
    }
    let _e641 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e641 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e643 = layer_5;
    if _e643 {
        let _e644 = eye_13;
        param_334 = _e644;
        let _e645 = ray_20;
        param_335 = _e645;
        let _e646 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_334), (&param_335));
        span_6 = _e646;
        let _e647 = sky_1;
        if !(_e647) {
            let _e650 = span_6[1u];
            let _e651 = dist_2;
            span_6[1u] = min(_e650, _e651);
        }
        let _e655 = span_6[1u];
        let _e657 = span_6[0u];
        if (_e655 > _e657) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e662 = unnamed_1.fogData[49i][3u];
            let _e663 = (_e662 > 0.5f);
            phi_7789_ = _e663;
            if _e663 {
                let _e664 = sky_1;
                phi_7788_ = _e664;
                if !(_e664) {
                    let _e666 = dist_2;
                    let _e668 = span_6[1u];
                    phi_7788_ = (_e666 > _e668);
                }
                let _e671 = phi_7788_;
                phi_7789_ = _e671;
            }
            let _e673 = phi_7789_;
            if _e673 {
                let _e674 = gl_FragCoord_1;
                let _e676 = size_11;
                param_336 = (_e674.xy / vec2<f32>(_e676));
                let _e679 = cloudPicture_u0028_vf2_u003b((&param_336));
                cloud = _e679;
            }
            let _e681 = cloud[3u];
            if (_e681 < 0f) {
                let _e683 = eye_13;
                param_337 = _e683;
                let _e684 = ray_20;
                param_338 = _e684;
                let _e685 = span_6;
                param_339 = _e685;
                let _e686 = offset_4;
                param_340 = _e686;
                let _e687 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_337), (&param_338), (&param_339), (&param_340));
                cloud = _e687;
            }
            let _e688 = transmittance_1;
            let _e689 = cloud;
            let _e692 = scattered_2;
            scattered_2 = (_e692 + (_e689.xyz * _e688));
            let _e695 = cloud[3u];
            let _e696 = transmittance_1;
            transmittance_1 = (_e696 * _e695);
            let _e698 = smokeAt;
            let _e700 = span_6[1u];
            if (_e698 > _e700) {
                let _e702 = air;
                let _e705 = air[3u];
                let _e706 = cloud;
                let _e709 = (_e702.xyz + (_e706.xyz * _e705));
                let _e711 = air[3u];
                let _e713 = cloud[3u];
                air = vec4<f32>(_e709.x, _e709.y, _e709.z, (_e711 * _e713));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e722 = unnamed.weatherData[21i][0u];
    let _e726 = unnamed.weatherData[21i][1u];
    if ((_e722 + _e726) > 0f) {
        let _e732 = unnamed_1.fogMatrices[0i][0];
        let _e737 = size_11[0u];
        let _e740 = hit_1[3u];
        let _e742 = dist_2;
        pixelAngle_1 = ((2f * length(_e732.xyz)) / (f32(_e737) * max((abs(_e740) * _e742), 0.00000000000000000001f)));
        let _e747 = eye_13;
        param_341 = _e747;
        let _e748 = ray_20;
        param_342 = _e748;
        let _e749 = dist_2;
        param_343 = _e749;
        let _e750 = time_4;
        param_344 = _e750;
        let _e751 = l_5;
        param_345 = _e751;
        let _e752 = tile_5;
        param_346 = _e752;
        let _e753 = clouds_3;
        param_347 = _e753;
        let _e754 = clearing_1;
        param_348 = _e754;
        let _e755 = limit_9;
        param_349 = _e755;
        let _e756 = pixelAngle_1;
        param_350 = _e756;
        let _e757 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351));
        let _e758 = param_351;
        glow_3 = _e758;
        flakes = _e757;
        let _e759 = scattered_2;
        let _e761 = flakes[3u];
        let _e764 = flakes;
        scattered_2 = ((_e759 * (1f - _e761)) + _e764.xyz);
        let _e768 = flakes[3u];
        let _e770 = transmittance_1;
        transmittance_1 = (_e770 * (1f - _e768));
        let _e772 = air;
        let _e775 = flakes[3u];
        let _e778 = flakes;
        let _e780 = ((_e772.xyz * (1f - _e775)) + _e778.xyz);
        let _e782 = air[3u];
        let _e784 = flakes[3u];
        air = vec4<f32>(_e780.x, _e780.y, _e780.z, (_e782 * (1f - _e784)));
        let _e794 = unnamed_1.fogData[1i][3u];
        let _e795 = glow_3;
        glow_3 = (_e795 * _e794);
    }
    let _e797 = scattered_2;
    let _e801 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e797 * _e801);
    let _e803 = air;
    let _e808 = unnamed_1.fogData[1i][3u];
    nearer = (_e803.xyz * _e808);
    let _e811 = smoke_1[3u];
    open_2 = (1f - _e811);
    let _e816 = unnamed_1.fogData[4i][3u];
    if (_e816 > 0.5f) {
        let _e818 = radiance_1;
        let _e819 = open_2;
        let _e821 = nearer;
        let _e823 = smoke_1[3u];
        let _e826 = smoke_1;
        let _e829 = air[3u];
        let _e832 = glow_3;
        let _e836 = clamp(((((_e818 * _e819) + (_e821 * _e823)) + (_e826.xyz * _e829)) + _e832), vec3(0f), vec3(65504f));
        let _e837 = transmittance_1;
        let _e838 = open_2;
        pixel = vec4<f32>(_e836.x, _e836.y, _e836.z, (_e837 * _e838));
        return;
    }
    let _e844 = transmittance_1;
    coverage_1 = (1f - _e844);
    let _e846 = radiance_1;
    param_352 = _e846;
    let _e847 = coverage_1;
    param_353 = _e847;
    let _e848 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_352), (&param_353));
    display = _e848;
    let _e849 = display;
    let _e850 = offset_4;
    let _e853 = coverage_1;
    display = max((_e849 + vec3((((_e850 - 0.5f) / 255f) * _e853))), vec3(0f));
    let _e862 = unnamed_1.fogData[48i][3u];
    if (i32(_e862) > 0i) {
        let _e865 = display;
        let _e866 = open_2;
        let _e869 = air[3u];
        let _e871 = nearer;
        param_354 = _e871;
        param_355 = (1f - _e869);
        let _e872 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_354), (&param_355));
        let _e874 = smoke_1[3u];
        let _e877 = smoke_1;
        let _e880 = air[3u];
        display = (((_e865 * _e866) + (_e872 * _e874)) + (_e877.xyz * _e880));
    }
    let _e883 = glow_3;
    param_356 = _e883;
    let _e884 = linearToSrgb_u0028_vf3_u003b((&param_356));
    added = (_e884 * 0.5f);
    let _e887 = added[0u];
    let _e889 = added[1u];
    let _e891 = added[2u];
    veil = min(_e887, min(_e889, _e891));
    let _e894 = display;
    let _e895 = veil;
    let _e898 = added;
    let _e899 = ((_e894 * (1f - _e895)) + _e898);
    let _e900 = transmittance_1;
    let _e901 = open_2;
    let _e903 = veil;
    pixel = vec4<f32>(_e899.x, _e899.y, _e899.z, ((_e900 * _e901) * (1f - _e903)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
