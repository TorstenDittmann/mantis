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
    let _e244 = (*c);
    (*c) = clamp(_e244, vec3(0f), vec3(1f));
    let _e248 = (*c);
    let _e253 = (*c);
    let _e255 = (*c);
    return select(((pow(_e248, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e253 * 12.92f), (_e255 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e247 = (*coverage);
    if (_e247 > 0.00001f) {
        let _e249 = (*radiance);
        let _e250 = (*coverage);
        param = (_e249 / vec3(_e250));
        let _e253 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e254 = (*coverage);
        local = (_e253 * _e254);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e256 = local;
    return _e256;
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

    let _e258 = (*layer)[1u];
    let _e259 = (_e258 <= 0f);
    phi_422_ = _e259;
    if !(_e259) {
        let _e262 = (*map)[3u];
        phi_422_ = (_e262 <= 0f);
    }
    let _e265 = phi_422_;
    phi_430_ = _e265;
    if !(_e265) {
        let _e268 = (*l)[1u];
        phi_430_ = (_e268 <= 0.01f);
    }
    let _e271 = phi_430_;
    if _e271 {
        return 1f;
    }
    let _e273 = (*p)[1u];
    let _e275 = (*layer)[0u];
    let _e278 = (*layer)[1u];
    h = max(((_e273 - _e275) / _e278), 0f);
    let _e281 = h;
    if (_e281 >= 1f) {
        return 1f;
    }
    let _e283 = (*p);
    let _e285 = (*l);
    let _e288 = (*layer)[0u];
    let _e290 = (*p)[1u];
    let _e293 = (*l)[1u];
    let _e297 = (*layer);
    let _e301 = (*map)[0u];
    at = ((((_e283.xz + (_e285.xz * ((_e288 - _e290) / _e293))) - _e297.zw) * _e301) - vec2(0.5f));
    let _e305 = at;
    side = abs(((_e305 / vec2(127.5f)) - vec2(1f)));
    let _e312 = side[0u];
    let _e314 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e312, _e314)));
    let _e319 = (*map)[2u];
    light = _e319;
    let _e320 = inside;
    if (_e320 > 0f) {
        let _e322 = at;
        let _e325 = (*map)[1u];
        texel = (vec2<i32>(_e322) + vec2<i32>(i32(_e325), 0i));
        let _e329 = at;
        f = fract(_e329);
        let _e331 = texel;
        let _e332 = textureLoad(localLightDataTexture, _e331, 0i);
        let _e333 = texel;
        let _e335 = textureLoad(localLightDataTexture, (_e333 + vec2<i32>(1i, 0i)), 0i);
        let _e337 = f[0u];
        let _e340 = texel;
        let _e342 = textureLoad(localLightDataTexture, (_e340 + vec2<i32>(0i, 1i)), 0i);
        let _e343 = texel;
        let _e345 = textureLoad(localLightDataTexture, (_e343 + vec2<i32>(1i, 1i)), 0i);
        let _e347 = f[0u];
        let _e351 = f[1u];
        depth = mix(mix(_e332, _e335, vec4(_e337)), mix(_e342, _e345, vec4(_e347)), vec4(_e351));
        let _e354 = h;
        part = i32((4f * _e354));
        let _e357 = light;
        let _e358 = part;
        let _e360 = depth[_e358];
        let _e361 = part;
        if (_e361 < 3i) {
            let _e363 = part;
            let _e366 = depth[(_e363 + 1i)];
            local_1 = _e366;
        } else {
            local_1 = 0f;
        }
        let _e367 = local_1;
        let _e368 = h;
        let _e374 = inside;
        light = mix(_e357, exp(-(mix(_e360, _e367, fract((4f * _e368))))), _e374);
    }
    let _e376 = light;
    let _e378 = (*map)[3u];
    return mix(1f, _e376, _e378);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e252 = (*at_1);
    (*at_1) = clamp(_e252, 0f, 8f);
    let _e254 = (*at_1);
    k = min(i32(_e254), 7i);
    let _e257 = k;
    if (_e257 == 0i) {
        local_2 = 0f;
    } else {
        let _e259 = k;
        if (_e259 <= 4i) {
            let _e261 = k;
            let _e264 = (*smokeNear)[(_e261 - 1i)];
            local_3 = _e264;
        } else {
            let _e265 = k;
            let _e268 = (*smokeFar)[(_e265 - 5i)];
            local_3 = _e268;
        }
        let _e269 = local_3;
        local_2 = _e269;
    }
    let _e270 = local_2;
    before = _e270;
    let _e271 = k;
    if (_e271 < 4i) {
        let _e273 = k;
        let _e275 = (*smokeNear)[_e273];
        local_4 = _e275;
    } else {
        let _e276 = k;
        let _e279 = (*smokeFar)[(_e276 - 4i)];
        local_4 = _e279;
    }
    let _e280 = local_4;
    smokeAfter = _e280;
    let _e281 = before;
    let _e282 = smokeAfter;
    let _e283 = (*at_1);
    let _e284 = k;
    return exp(-(mix(_e281, _e282, (_e283 - f32(_e284)))));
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
        let _e265 = unnamed.smokeMap[3i][2u];
        phi_1495_ = (_e265 < 0.5f);
    }
    let _e268 = phi_1495_;
    if _e268 {
        return 1f;
    }
    let _e271 = unnamed.smokeMap[2i];
    let _e272 = (*p_1);
    at_2 = dot(_e271, vec4<f32>(_e272.x, _e272.y, _e272.z, 1f));
    let _e280 = unnamed.smokeMap[0i];
    let _e281 = (*p_1);
    let _e289 = unnamed.smokeMap[1i];
    let _e290 = (*p_1);
    uv = vec2<f32>(dot(_e280, vec4<f32>(_e281.x, _e281.y, _e281.z, 1f)), dot(_e289, vec4<f32>(_e290.x, _e290.y, _e290.z, 1f)));
    let _e297 = at_2;
    let _e298 = (_e297 <= 0f);
    phi_1534_ = _e298;
    if !(_e298) {
        let _e300 = uv;
        phi_1534_ = any((_e300 < vec2<f32>(0f, 0f)));
    }
    let _e304 = phi_1534_;
    phi_1545_ = _e304;
    if !(_e304) {
        let _e306 = uv;
        let _e310 = unnamed.smokeMap[3i][1u];
        phi_1545_ = any((_e306 >= vec2((_e310 - 1f))));
    }
    let _e316 = phi_1545_;
    if _e316 {
        return 1f;
    }
    let _e317 = uv;
    a = vec2<i32>(_e317);
    side_1 = vec2<i32>(2i, 1i);
    let _e322 = unnamed.smokeMap[3i][0u];
    let _e325 = a;
    let _e326 = side_1;
    corner = (vec2<i32>(i32(_e322), 0i) + (_e325 * _e326));
    let _e329 = uv;
    let _e330 = a;
    f_1 = (_e329 - vec2<f32>(_e330));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e333 = n;
        if (_e333 < 4i) {
            let _e335 = n;
            let _e337 = n;
            smokeStep = vec2<i32>((_e335 & 1i), (_e337 >> u32(1i)));
            let _e341 = corner;
            let _e342 = smokeStep;
            let _e343 = side_1;
            texel_1 = (_e341 + (_e342 * _e343));
            let _e347 = smokeStep[0u];
            if (_e347 == 1i) {
                let _e350 = f_1[0u];
                local_5 = _e350;
            } else {
                let _e352 = f_1[0u];
                local_5 = (1f - _e352);
            }
            let _e354 = local_5;
            let _e356 = smokeStep[1u];
            if (_e356 == 1i) {
                let _e359 = f_1[1u];
                local_6 = _e359;
            } else {
                let _e361 = f_1[1u];
                local_6 = (1f - _e361);
            }
            let _e363 = local_6;
            share = (_e354 * _e363);
            let _e365 = share;
            let _e366 = texel_1;
            let _e367 = textureLoad(localLightDataTexture, _e366, 0i);
            let _e369 = smokeNear_1;
            smokeNear_1 = (_e369 + (_e367 * _e365));
            let _e371 = share;
            let _e372 = texel_1;
            let _e374 = textureLoad(localLightDataTexture, (_e372 + vec2<i32>(1i, 0i)), 0i);
            let _e376 = smokeFar_1;
            smokeFar_1 = (_e376 + (_e374 * _e371));
            continue;
        } else {
            break;
        }
        continuing {
            let _e378 = n;
            n = (_e378 + 1i);
        }
    }
    let _e380 = smokeNear_1;
    param_1 = _e380;
    let _e381 = smokeFar_1;
    param_2 = _e381;
    let _e382 = at_2;
    param_3 = _e382;
    let _e383 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e383;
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

    let _e255 = unnamed.cascadeView[3u];
    count = i32(_e255);
    let _e257 = count;
    if (_e257 == 0i) {
        let _e261 = unnamed_1.fogMatrices[1i];
        let _e262 = (*p_2);
        c_1 = (_e261 * vec4<f32>(_e262.x, _e262.y, _e262.z, 1f));
        let _e268 = c_1;
        let _e271 = c_1[3u];
        q = (_e268.xyz / vec3(_e271));
        let _e274 = q;
        uv_1 = ((_e274.xy * 0.5f) + vec2(0.5f));
        let _e280 = uv_1[1u];
        uv_1[1u] = (1f - _e280);
        let _e283 = uv_1;
        let _e285 = any((_e283 < vec2<f32>(0f, 0f)));
        phi_1249_ = _e285;
        if !(_e285) {
            let _e287 = uv_1;
            phi_1249_ = any((_e287 > vec2<f32>(1f, 1f)));
        }
        let _e291 = phi_1249_;
        phi_1256_ = _e291;
        if !(_e291) {
            let _e294 = q[2u];
            phi_1256_ = (_e294 > 1f);
        }
        let _e297 = phi_1256_;
        if _e297 {
            return 1f;
        }
        let _e299 = q[2u];
        let _e301 = uv_1;
        let _e302 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e301, 0f);
        return step((_e299 - 0.0015f), _e302.x);
    }
    let _e305 = (*p_2);
    let _e308 = unnamed_1.fogData[0i];
    let _e312 = unnamed.cascadeView;
    depth_1 = dot((_e305 - _e308.xyz), _e312.xyz);
    i = 0i;
    loop {
        let _e315 = i;
        if (_e315 < 4i) {
            let _e317 = i;
            let _e318 = count;
            if (_e317 >= _e318) {
                break;
            }
            let _e320 = depth_1;
            let _e321 = i;
            let _e324 = unnamed.cascadeSplits[_e321];
            if (_e320 > _e324) {
                continue;
            }
            let _e326 = i;
            let _e329 = unnamed.cascadeMatrices[_e326];
            let _e330 = (*p_2);
            c_2 = (_e329 * vec4<f32>(_e330.x, _e330.y, _e330.z, 1f));
            let _e336 = c_2;
            uv_2 = ((_e336.xy * 0.5f) + vec2(0.5f));
            let _e342 = uv_2[1u];
            uv_2[1u] = (1f - _e342);
            let _e345 = uv_2;
            let _e347 = any((_e345 < vec2<f32>(0f, 0f)));
            phi_1335_ = _e347;
            if !(_e347) {
                let _e349 = uv_2;
                phi_1335_ = any((_e349 > vec2<f32>(1f, 1f)));
            }
            let _e353 = phi_1335_;
            phi_1342_ = _e353;
            if !(_e353) {
                let _e356 = c_2[2u];
                phi_1342_ = (_e356 > 1f);
            }
            let _e359 = phi_1342_;
            if _e359 {
                return 1f;
            }
            let _e361 = c_2[2u];
            let _e362 = i;
            let _e365 = unnamed.cascadeTexels[_e362];
            let _e367 = i;
            let _e370 = unnamed.cascadeDepths[_e367];
            z = (_e361 - ((1.5f * _e365) / _e370));
            let _e373 = z;
            let _e374 = i;
            let _e377 = uv_2[0u];
            let _e379 = count;
            let _e383 = uv_2[1u];
            let _e385 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e374) + _e377) / f32(_e379)), _e383), 0f);
            return step(_e373, _e385.x);
        } else {
            break;
        }
        continuing {
            let _e388 = i;
            i = (_e388 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1901_: bool;

    let _e245 = (*ray);
    a_1 = abs(_e245);
    let _e248 = a_1[0u];
    let _e250 = a_1[1u];
    let _e251 = (_e248 >= _e250);
    phi_1901_ = _e251;
    if _e251 {
        let _e253 = a_1[0u];
        let _e255 = a_1[2u];
        phi_1901_ = (_e253 >= _e255);
    }
    let _e258 = phi_1901_;
    if _e258 {
        let _e260 = (*ray)[0u];
        return select(1i, 0i, (_e260 >= 0f));
    }
    let _e264 = a_1[1u];
    let _e266 = a_1[2u];
    if (_e264 >= _e266) {
        let _e269 = (*ray)[1u];
        return select(3i, 2i, (_e269 >= 0f));
    }
    let _e273 = (*ray)[2u];
    return select(5i, 4i, (_e273 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e244 = (*index);
    let _e246 = (*index);
    let _e250 = textureLoad(localLightDataTexture, vec2<i32>((_e244 & 255i), (_e246 >> u32(8i))), 0i);
    return _e250;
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

    let _e271 = unnamed.localLights[1i][3u];
    let _e273 = (*i_1);
    let _e277 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e271) + (3i * (_e273 - i32(_e277))));
    let _e282 = (*ray_1);
    let _e284 = smokeMore;
    param_4 = (_e284 + 1i);
    let _e286 = lightTexel_u0028_i1_u003b((&param_4));
    let _e289 = smokeMore;
    param_5 = (_e289 + 2i);
    let _e291 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e282) - _e286.w) * _e291.w);
    let _e294 = at_3;
    if (_e294 <= 0f) {
        return 1f;
    }
    let _e296 = (*ray_1);
    let _e298 = (*ray_1)[0u];
    let _e301 = (*ray_1)[1u];
    let _e305 = (*ray_1)[2u];
    o = (_e296 / vec3(max(((abs(_e298) + abs(_e301)) + abs(_e305)), 0.000000001f)));
    let _e312 = o[2u];
    if (_e312 >= 0f) {
        let _e314 = o;
        local_7 = _e314.xy;
    } else {
        let _e316 = o;
        let _e322 = o[0u];
        let _e326 = o[1u];
        local_7 = ((vec2(1f) - abs(_e316.yx)) * vec2<f32>(select(-1f, 1f, (_e322 >= 0f)), select(-1f, 1f, (_e326 >= 0f))));
    }
    let _e331 = local_7;
    q_1 = _e331;
    let _e332 = q_1;
    uv_3 = ((((_e332 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e339 = uv_3;
    first = floor(_e339);
    let _e341 = uv_3;
    let _e342 = first;
    f_2 = (_e341 - _e342);
    let _e347 = unnamed.smokeMap[3i][0u];
    let _e349 = (*smokeSlot);
    let _e362 = unnamed.smokeMap[3i][1u];
    let _e364 = (*smokeSlot);
    origin = vec2<i32>((i32(_e347) + (128i * (_e349 - (i32(floor((f32(_e349) / f32(2i)))) * 2i)))), (i32(_e362) + (64i * (_e364 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e369 = n_1;
        if (_e369 < 4i) {
            let _e371 = n_1;
            let _e373 = n_1;
            smokeStep_1 = vec2<i32>((_e371 & 1i), (_e373 >> u32(1i)));
            let _e377 = first;
            let _e379 = smokeStep_1;
            texel_2 = (vec2<i32>(_e377) + _e379);
            let _e382 = smokeStep_1[0u];
            if (_e382 == 1i) {
                let _e385 = f_2[0u];
                local_8 = _e385;
            } else {
                let _e387 = f_2[0u];
                local_8 = (1f - _e387);
            }
            let _e389 = local_8;
            let _e391 = smokeStep_1[1u];
            if (_e391 == 1i) {
                let _e394 = f_2[1u];
                local_9 = _e394;
            } else {
                let _e396 = f_2[1u];
                local_9 = (1f - _e396);
            }
            let _e398 = local_9;
            share_1 = (_e389 * _e398);
            let _e401 = texel_2[0u];
            let _e402 = (_e401 < 0i);
            phi_1818_ = _e402;
            if !(_e402) {
                let _e405 = texel_2[0u];
                phi_1818_ = (_e405 > 63i);
            }
            let _e408 = phi_1818_;
            if _e408 {
                let _e410 = texel_2[0u];
                let _e413 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e410, 0i, 63i), (63i - _e413));
            }
            let _e417 = texel_2[1u];
            let _e418 = (_e417 < 0i);
            phi_1837_ = _e418;
            if !(_e418) {
                let _e421 = texel_2[1u];
                phi_1837_ = (_e421 > 63i);
            }
            let _e424 = phi_1837_;
            if _e424 {
                let _e426 = texel_2[0u];
                let _e429 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e426), clamp(_e429, 0i, 63i));
            }
            let _e432 = origin;
            let _e433 = texel_2;
            texel_2 = (_e432 + (clamp(_e433, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e437 = share_1;
            let _e438 = texel_2;
            let _e439 = textureLoad(localLightDataTexture, _e438, 0i);
            let _e441 = smokeNear_2;
            smokeNear_2 = (_e441 + (_e439 * _e437));
            let _e443 = share_1;
            let _e444 = texel_2;
            let _e446 = textureLoad(localLightDataTexture, (_e444 + vec2<i32>(1i, 0i)), 0i);
            let _e448 = smokeFar_2;
            smokeFar_2 = (_e448 + (_e446 * _e443));
            continue;
        } else {
            break;
        }
        continuing {
            let _e450 = n_1;
            n_1 = (_e450 + 1i);
        }
    }
    let _e452 = smokeNear_2;
    param_6 = _e452;
    let _e453 = smokeFar_2;
    param_7 = _e453;
    let _e454 = at_3;
    param_8 = _e454;
    let _e455 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e455;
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

    let _e274 = (*kind);
    if (abs((_e274 - 0.5f)) > 1f) {
        let _e281 = unnamed.localLights[1i][3u];
        let _e283 = (*i_2);
        let _e287 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e281) + (3i * (_e283 - i32(_e287))));
        let _e292 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e292;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e293 = local_10;
    more = _e293;
    phi_1956_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e296 = more[3u];
        phi_1956_ = (_e296 <= 0.5f);
    }
    let _e299 = phi_1956_;
    if _e299 {
        local_11 = 1f;
    } else {
        let _e301 = more[3u];
        let _e304 = (*p_3);
        let _e305 = (*position);
        let _e307 = (*i_2);
        param_10 = _e307;
        param_11 = (i32(_e301) - 1i);
        param_12 = (_e304 - _e305);
        let _e308 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e308;
    }
    let _e309 = local_11;
    seen = _e309;
    let _e310 = (*setting);
    if (_e310 <= 0.5f) {
        let _e312 = seen;
        return _e312;
    }
    let _e313 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e313);
    let _e316 = size[0u];
    edge = (_e316 / 6i);
    let _e318 = (*setting);
    slot = (i32(_e318) - 1i);
    let _e322 = size[1u];
    let _e323 = edge;
    rows = (_e322 / _e323);
    let _e325 = (*kind);
    let _e326 = (_e325 > 0.5f);
    phi_2009_ = _e326;
    if _e326 {
        let _e328 = more[2u];
        phi_2009_ = (_e328 <= 0f);
    }
    let _e331 = phi_2009_;
    if _e331 {
        local_12 = 0i;
    } else {
        let _e332 = (*p_3);
        let _e333 = (*position);
        param_13 = (_e332 - _e333);
        let _e335 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e335;
    }
    let _e336 = local_12;
    face = _e336;
    let _e337 = slot;
    let _e338 = rows;
    let _e340 = face;
    let _e342 = slot;
    let _e343 = rows;
    cell = vec2<i32>(((_e337 / _e338) + _e340), (_e342 - (i32(floor((f32(_e342) / f32(_e343)))) * _e343)));
    let _e355 = unnamed.localLights[0i][0u];
    let _e359 = cell[1u];
    let _e362 = cell[0u];
    at_4 = ((4i * i32(_e355)) + (4i * ((6i * _e359) + _e362)));
    let _e366 = at_4;
    param_14 = _e366;
    let _e367 = lightTexel_u0028_i1_u003b((&param_14));
    let _e368 = at_4;
    param_15 = (_e368 + 1i);
    let _e370 = lightTexel_u0028_i1_u003b((&param_15));
    let _e371 = at_4;
    param_16 = (_e371 + 2i);
    let _e373 = lightTexel_u0028_i1_u003b((&param_16));
    let _e374 = at_4;
    param_17 = (_e374 + 3i);
    let _e376 = lightTexel_u0028_i1_u003b((&param_17));
    let _e398 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e367.x, _e367.y, _e367.z, _e367.w), vec4<f32>(_e370.x, _e370.y, _e370.z, _e370.w), vec4<f32>(_e373.x, _e373.y, _e373.z, _e373.w), vec4<f32>(_e376.x, _e376.y, _e376.z, _e376.w)) * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f));
    let _e405 = clip[3u];
    if (_e405 <= 0f) {
        let _e407 = seen;
        return _e407;
    }
    let _e408 = clip;
    let _e411 = clip[3u];
    q_2 = (_e408.xyz / vec3(_e411));
    let _e415 = q_2[2u];
    let _e416 = (_e415 < 0f);
    phi_2109_ = _e416;
    if !(_e416) {
        let _e419 = q_2[2u];
        phi_2109_ = (_e419 > 1f);
    }
    let _e422 = phi_2109_;
    phi_2120_ = _e422;
    if !(_e422) {
        let _e424 = q_2;
        phi_2120_ = any((abs(_e424.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e430 = phi_2120_;
    if _e430 {
        let _e431 = seen;
        return _e431;
    }
    let _e432 = q_2;
    uv_4 = ((_e432.xy * 0.5f) + vec2(0.5f));
    let _e438 = uv_4[1u];
    uv_4[1u] = (1f - _e438);
    let _e441 = uv_4;
    let _e442 = edge;
    let _e446 = edge;
    texel_3 = clamp(vec2<i32>((_e441 * f32(_e442))), vec2<i32>(0i, 0i), vec2((_e446 - 1i)));
    let _e451 = q_2[2u];
    let _e452 = edge;
    let _e453 = cell;
    let _e456 = texel_3;
    let _e458 = textureLoad(localShadowMapTexture, ((vec2(_e452) * _e453) + _e456), 0i);
    lit = step(_e451, _e458.x);
    let _e461 = seen;
    let _e462 = lit;
    let _e463 = (*setting);
    return (_e461 * mix(_e462, 1f, fract(_e463)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e246 = (*g);
    let _e247 = (*g);
    let _e250 = (*g);
    let _e252 = (*c_3);
    d = ((1f + (_e246 * _e247)) - ((2f * _e250) * _e252));
    let _e255 = (*g);
    let _e256 = (*g);
    let _e259 = d;
    let _e261 = d;
    return ((1f - (_e255 * _e256)) / ((12.566371f * _e259) * sqrt(_e261)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e249 = (*mean);
    even = length(_e249);
    let _e251 = (*g_1);
    let _e252 = even;
    let _e254 = (*ray_2);
    let _e255 = (*mean);
    let _e258 = even;
    param_18 = (_e251 * _e252);
    param_19 = (-(dot(_e254, _e255)) / max(_e258, 0.000001f));
    let _e261 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e261;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e248 = (*a_2);
    let _e249 = (*b);
    across = cross(_e248, _e249);
    let _e251 = across;
    sine = length(_e251);
    let _e253 = sine;
    if (_e253 > 0.0000001f) {
        let _e255 = across;
        let _e256 = sine;
        let _e257 = (*a_2);
        let _e258 = (*b);
        let _e262 = sine;
        local_13 = (_e255 * ((0.5f * atan2(_e256, dot(_e257, _e258))) / _e262));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e265 = local_13;
    return _e265;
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

    let _e273 = (*axis);
    let _e274 = (*offset);
    ahead = dot(_e273, _e274);
    let _e276 = (*offset);
    let _e277 = (*offset);
    d2_ = dot(_e276, _e277);
    let _e279 = ahead;
    if (_e279 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e281 = (*side_2);
    wide = length(_e281);
    let _e283 = (*rise);
    tall = length(_e283);
    let _e285 = d2_;
    let _e286 = wide;
    let _e287 = wide;
    let _e289 = tall;
    let _e290 = tall;
    if (_e285 > (400f * max((_e286 * _e287), (_e289 * _e290)))) {
        let _e295 = (*offset);
        let _e296 = ahead;
        let _e297 = d2_;
        let _e303 = d2_;
        return (vec4<f32>(_e295.x, _e295.y, _e295.z, (_e296 / _e297)) * inverseSqrt(_e303));
    }
    let _e306 = (*offset);
    let _e307 = (*side_2);
    let _e309 = wide;
    x = (dot(_e306, _e307) / _e309);
    let _e311 = (*offset);
    let _e312 = (*rise);
    let _e314 = tall;
    y = (dot(_e311, _e312) / _e314);
    let _e316 = x;
    let _e317 = wide;
    let _e319 = x;
    let _e320 = wide;
    u = vec2<f32>((_e316 - _e317), (_e319 + _e320));
    let _e323 = y;
    let _e324 = tall;
    let _e326 = y;
    let _e327 = tall;
    v = vec2<f32>((_e323 - _e324), (_e326 + _e327));
    let _e330 = u;
    across_1 = _e330.xyxy;
    let _e332 = v;
    up = _e332.xxyy;
    let _e334 = across_1;
    let _e335 = up;
    let _e337 = ahead;
    let _e338 = across_1;
    let _e339 = across_1;
    let _e341 = up;
    let _e342 = up;
    let _e345 = ahead;
    let _e346 = ahead;
    corner_1 = atan(((_e334 * _e335) / (sqrt((((_e338 * _e339) + (_e341 * _e342)) + vec4((_e345 * _e346)))) * _e337)));
    let _e355 = corner_1[0u];
    let _e357 = corner_1[1u];
    let _e360 = corner_1[2u];
    let _e363 = corner_1[3u];
    angle = max((((_e355 - _e357) - _e360) + _e363), 0.000000001f);
    let _e366 = (*offset);
    let _e367 = (*side_2);
    let _e369 = (*rise);
    a_3 = normalize(((_e366 - _e367) - _e369));
    let _e372 = (*offset);
    let _e373 = (*side_2);
    let _e375 = (*rise);
    b_1 = normalize(((_e372 + _e373) - _e375));
    let _e378 = (*offset);
    let _e379 = (*side_2);
    let _e381 = (*rise);
    c_4 = normalize(((_e378 + _e379) + _e381));
    let _e384 = (*offset);
    let _e385 = (*side_2);
    let _e387 = (*rise);
    d_1 = normalize(((_e384 - _e385) + _e387));
    let _e390 = a_3;
    param_20 = _e390;
    let _e391 = b_1;
    param_21 = _e391;
    let _e392 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e393 = b_1;
    param_22 = _e393;
    let _e394 = c_4;
    param_23 = _e394;
    let _e395 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e397 = c_4;
    param_24 = _e397;
    let _e398 = d_1;
    param_25 = _e398;
    let _e399 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e401 = d_1;
    param_26 = _e401;
    let _e402 = a_3;
    param_27 = _e402;
    let _e403 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e392 + _e395) + _e399) + _e403);
    let _e405 = flow;
    let _e406 = (*axis);
    let _e410 = flow;
    flow = (_e410 * select(1f, -1f, (dot(_e405, _e406) < 0f)));
    let _e412 = flow;
    let _e413 = angle;
    let _e414 = flow;
    let _e418 = (_e412 / vec3(max(_e413, length(_e414))));
    let _e419 = angle;
    let _e420 = (*size_1);
    return vec4<f32>(_e418.x, _e418.y, _e418.z, min((_e419 / _e420), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e249 = (*kind_1);
    if (abs((_e249 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e256 = unnamed.localLights[1i][3u];
    let _e258 = (*i_3);
    let _e262 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e256) + (3i * (_e258 - i32(_e262))));
    let _e267 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e267.y;
    let _e269 = power;
    if (_e269 == 0f) {
        local_14 = 1f;
    } else {
        let _e271 = (*d2_1);
        let _e273 = power;
        local_14 = pow(max(_e271, 0.0001f), _e273);
    }
    let _e275 = local_14;
    return _e275;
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

    let _e312 = unnamed.localLights[0i][0u];
    if (_e312 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e316 = unnamed.localLights[1i];
    grid = _e316;
    let _e319 = unnamed.localLights[2i];
    slices = _e319;
    let _e320 = (*range);
    let _e322 = slices[0u];
    if (_e320 <= _e322) {
        local_15 = 0i;
    } else {
        let _e324 = (*range);
        let _e326 = slices[0u];
        let _e330 = slices[1u];
        local_15 = i32(floor((log((_e324 / _e326)) * _e330)));
    }
    let _e334 = local_15;
    slice = _e334;
    let _e335 = slice;
    let _e337 = grid[2u];
    if (_e335 >= i32(_e337)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e340 = slice;
    let _e342 = grid[1u];
    let _e346 = (*tile)[1u];
    let _e349 = grid[0u];
    let _e353 = (*tile)[0u];
    cluster = ((((_e340 * i32(_e342)) + _e346) * i32(_e349)) + _e353);
    let _e356 = grid[3u];
    let _e358 = cluster;
    param_29 = (i32(_e356) + (_e358 / 2i));
    let _e361 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e361;
    let _e362 = cluster;
    if ((_e362 & 1i) == 0i) {
        let _e365 = ranges;
        local_16 = _e365.xy;
    } else {
        let _e367 = ranges;
        local_16 = _e367.zw;
    }
    let _e369 = local_16;
    entry = _e369;
    let _e371 = entry[0u];
    first_1 = i32(_e371);
    let _e374 = entry[1u];
    count_1 = i32(_e374);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e376 = k_1;
        let _e377 = count_1;
        if (_e376 < _e377) {
            let _e379 = first_1;
            let _e380 = k_1;
            item = (_e379 + _e380);
            let _e383 = slices[2u];
            let _e385 = item;
            param_30 = (i32(_e383) + (_e385 / 4i));
            let _e388 = lightTexel_u0028_i1_u003b((&param_30));
            let _e389 = item;
            let _e390 = (_e389 & 3i);
            i_4 = i32(select(select(select(_e388[0i], _e388[1i], (1i == _e390)), _e388[2i], (2i == _e390)), _e388[3i], (3i == _e390)));
            let _e406 = i_4;
            param_31 = (4i * _e406);
            let _e408 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e408;
            let _e409 = i_4;
            param_32 = ((4i * _e409) + 1i);
            let _e412 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e412;
            let _e413 = source;
            let _e415 = (*p_4);
            delta = (_e413.xyz - _e415);
            let _e417 = delta;
            let _e418 = delta;
            d2_2 = dot(_e417, _e418);
            let _e421 = source[3u];
            let _e423 = source[3u];
            r2_ = (_e421 * _e423);
            let _e425 = d2_2;
            let _e427 = d2_2;
            let _e428 = r2_;
            if ((_e425 <= 0.00000000000000000001f) || (_e427 >= _e428)) {
                continue;
            }
            let _e431 = delta;
            let _e432 = d2_2;
            toward = (_e431 * inverseSqrt(_e432));
            scattered = 0f;
            let _e435 = d2_2;
            let _e436 = r2_;
            ratio = (_e435 / _e436);
            let _e438 = ratio;
            let _e439 = ratio;
            cutoff = max(0f, (1f - (_e438 * _e439)));
            let _e443 = cutoff;
            let _e444 = cutoff;
            let _e446 = d2_2;
            let _e449 = i_4;
            param_33 = _e449;
            let _e451 = intensity[3u];
            param_34 = _e451;
            let _e452 = d2_2;
            param_35 = _e452;
            let _e453 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e443 * _e444) / max(_e446, 0.01f)) * _e453);
            let _e455 = i_4;
            param_36 = ((4i * _e455) + 3i);
            let _e458 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e458;
            let _e460 = grid[3u];
            let _e462 = i_4;
            let _e466 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e460) + (3i * (_e462 - i32(_e466))));
            let _e472 = intensity[3u];
            if (_e472 > 1.5f) {
                let _e474 = more_1;
                param_37 = _e474;
                let _e475 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e475.z;
            } else {
                local_17 = 0f;
            }
            let _e477 = local_17;
            size_2 = _e477;
            let _e478 = size_2;
            if (_e478 > 0f) {
                let _e480 = i_4;
                param_38 = ((4i * _e480) + 2i);
                let _e483 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e483.xyz;
                let _e485 = delta;
                let _e487 = more_1;
                param_39 = (_e487 + 1i);
                let _e489 = lightTexel_u0028_i1_u003b((&param_39));
                let _e490 = more_1;
                param_40 = (_e490 + 2i);
                let _e492 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e485);
                let _e493 = axis_1;
                param_42 = _e493;
                param_43 = _e489.xyz;
                param_44 = _e492.xyz;
                let _e496 = size_2;
                param_45 = _e496;
                let _e497 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e497;
                let _e499 = glow[3u];
                if (_e499 <= 0f) {
                    continue;
                }
                let _e501 = d2_2;
                let _e504 = glow[3u];
                let _e506 = attenuation;
                attenuation = (_e506 * (max(_e501, 0.01f) * _e504));
                let _e508 = (*g_2);
                param_46 = _e508;
                let _e509 = (*ray_3);
                param_47 = _e509;
                let _e510 = glow;
                param_48 = _e510.xyz;
                let _e512 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e512;
            } else {
                let _e514 = intensity[3u];
                if (_e514 > 0.5f) {
                    let _e516 = i_4;
                    param_49 = ((4i * _e516) + 2i);
                    let _e519 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e519;
                    let _e520 = cone;
                    let _e522 = toward;
                    angle_1 = dot(_e520.xyz, -(_e522));
                    let _e525 = angle_1;
                    let _e527 = cone[3u];
                    if (_e525 <= _e527) {
                        continue;
                    }
                    let _e530 = settings[0u];
                    let _e532 = cone[3u];
                    if (_e530 > _e532) {
                        let _e535 = cone[3u];
                        let _e537 = settings[0u];
                        let _e538 = angle_1;
                        let _e540 = attenuation;
                        attenuation = (_e540 * smoothstep(_e535, _e537, _e538));
                    }
                }
            }
            let _e543 = settings[2u];
            let _e544 = size_2;
            if (_e544 > 0f) {
                let _e546 = scattered;
                local_18 = _e546;
            } else {
                let _e547 = (*ray_3);
                let _e548 = toward;
                let _e550 = (*g_2);
                param_50 = _e550;
                param_51 = dot(_e547, _e548);
                let _e551 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e551;
            }
            let _e552 = local_18;
            let _e554 = attenuation;
            attenuation = (_e554 * (_e543 * _e552));
            let _e556 = attenuation;
            let _e557 = (_e556 > 0f);
            phi_2797_ = _e557;
            if _e557 {
                let _e559 = settings[1u];
                phi_2797_ = (_e559 > 0.5f);
            }
            let _e562 = phi_2797_;
            if _e562 {
                let _e563 = i_4;
                param_52 = _e563;
                let _e565 = settings[1u];
                param_53 = _e565;
                let _e567 = intensity[3u];
                param_54 = _e567;
                let _e568 = source;
                param_55 = _e568.xyz;
                let _e570 = (*p_4);
                param_56 = _e570;
                let _e571 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e572 = attenuation;
                attenuation = (_e572 * _e571);
            }
            let _e574 = intensity;
            let _e576 = attenuation;
            let _e578 = sum;
            sum = (_e578 + (_e574.xyz * _e576));
            continue;
        } else {
            break;
        }
        continuing {
            let _e580 = k_1;
            k_1 = (_e580 + 1i);
        }
    }
    let _e582 = sum;
    return _e582;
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

    let _e266 = unnamed_1.fogData[5i];
    let _e272 = unnamed.weatherData[1i][2u];
    let _e275 = unnamed.weatherData[3i];
    sky = ((_e266.xyz * 3.1415927f) + (_e275.xyz * _e272));
    let _e282 = unnamed_1.fogData[4i][1u];
    if (_e282 > 0f) {
        let _e287 = unnamed_1.fogData[4i][1u];
        let _e289 = (*p_5);
        param_57 = _e289;
        let _e290 = (*t);
        param_58 = _e290;
        let _e291 = (*tile_1);
        param_59 = _e291;
        let _e292 = (*ray_4);
        param_60 = _e292;
        param_61 = 0f;
        let _e293 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e295 = sky;
        sky = (_e295 + (_e293 * (_e287 * 4f)));
    }
    let _e298 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e298, 0f));
    let _e301 = lit_1;
    if (_e301 > 0f) {
        let _e303 = (*p_5);
        param_62 = _e303;
        let _e304 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e305 = (*p_5);
        param_63 = _e305;
        let _e306 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e308 = lit_1;
        lit_1 = (_e308 * (_e304 * _e306));
    }
    let _e310 = (*clouds);
    let _e311 = lit_1;
    if (_e310 && (_e311 > 0f)) {
        let _e314 = (*p_5);
        param_64 = _e314;
        let _e315 = (*l_1);
        param_65 = _e315;
        let _e317 = unnamed.cloudLayer;
        param_66 = _e317;
        let _e319 = unnamed.cloudMap;
        param_67 = _e319;
        let _e320 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e321 = lit_1;
        lit_1 = (_e321 * _e320);
    }
    let _e325 = unnamed.weatherData[20i];
    let _e327 = sky;
    let _e328 = (*sun);
    let _e329 = lit_1;
    let _e333 = unnamed_1.fogData[48i];
    return (_e325.xyz * (_e327 + (_e333.xyz * (_e328 * _e329))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e249 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e249);
    let _e251 = side_3;
    let _e253 = (*at_5);
    (*at_5) = (_e253 & vec2((_e251 - 1i)));
    let _e256 = (*layer_1);
    let _e257 = side_3;
    let _e263 = (*at_5)[0u];
    let _e268 = (*at_5)[1u];
    let _e270 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e256 * (_e257 >> u32(2i)))) + (_e263 >> u32(2i))), _e268), 0i);
    let _e272 = (*at_5)[0u];
    let _e273 = (_e272 & 3i);
    return select(select(select(_e270[0i], _e270[1i], (1i == _e273)), _e270[2i], (2i == _e273)), _e270[3i], (3i == _e273));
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

    let _e264 = (*layer_2);
    if (_e264 == 0i) {
        let _e269 = unnamed.rainMap[2i][2u];
        local_19 = _e269;
    } else {
        let _e273 = unnamed.rainMap[2i][3u];
        local_19 = _e273;
    }
    let _e274 = local_19;
    if (_e274 < 0.5f) {
        return 0f;
    }
    let _e276 = (*layer_2);
    let _e279 = unnamed.rainMap[_e276];
    window = _e279;
    let _e280 = (*p_6);
    let _e282 = window;
    let _e285 = (*p_6)[1u];
    let _e291 = unnamed.rainMap[2i][0u];
    let _e294 = (*n_2);
    at_6 = ((((_e280.xz + (_e282.zw * _e285)) / vec2(_e291)) + (_e294.xz * 1.5f)) - vec2(0.5f));
    let _e301 = (*p_6)[1u];
    let _e305 = unnamed.rainMap[2i][0u];
    let _e308 = (*n_2)[1u];
    height = (_e301 + ((1.5f * _e305) * _e308));
    let _e311 = at_6;
    first_2 = floor(_e311);
    let _e313 = first_2;
    let _e314 = window;
    inside_1 = (_e313 - _e314.xy);
    let _e317 = inside_1;
    let _e319 = any((_e317 < vec2<f32>(0f, 0f)));
    phi_831_ = _e319;
    if !(_e319) {
        let _e321 = inside_1;
        let _e325 = unnamed.rainMap[2i][1u];
        phi_831_ = any((_e321 >= vec2((_e325 - 1f))));
    }
    let _e331 = phi_831_;
    if _e331 {
        return 0f;
    }
    let _e332 = first_2;
    texel_4 = vec2<i32>(_e332);
    let _e334 = at_6;
    let _e335 = first_2;
    f_3 = (_e334 - _e335);
    let _e337 = texel_4;
    param_68 = _e337;
    let _e338 = (*layer_2);
    param_69 = _e338;
    let _e339 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e340 = texel_4;
    param_70 = (_e340 + vec2<i32>(1i, 0i));
    let _e342 = (*layer_2);
    param_71 = _e342;
    let _e343 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e344 = texel_4;
    param_72 = (_e344 + vec2<i32>(0i, 1i));
    let _e346 = (*layer_2);
    param_73 = _e346;
    let _e347 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e348 = texel_4;
    param_74 = (_e348 + vec2<i32>(1i, 1i));
    let _e350 = (*layer_2);
    param_75 = _e350;
    let _e351 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e339, _e343, _e347, _e351);
    let _e353 = above;
    let _e354 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e353 > vec4(_e354)));
    let _e359 = covered[0u];
    let _e361 = covered[1u];
    let _e363 = f_3[0u];
    let _e366 = covered[2u];
    let _e368 = covered[3u];
    let _e370 = f_3[0u];
    let _e373 = f_3[1u];
    return mix(mix(_e359, _e361, _e363), mix(_e366, _e368, _e370), _e373);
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

    let _e257 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e257);
    let _e261 = unnamed.weatherData[2i];
    let _e266 = unnamed.weatherData[3i][3u];
    slant = (_e261.xy / vec2(max(_e266, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e270 = i_5;
        if (_e270 < 8i) {
            let _e272 = i_5;
            let _e273 = count_2;
            if (_e272 >= _e273) {
                break;
            }
            let _e275 = i_5;
            let _e280 = unnamed.weatherData[(4i + (2i * _e275))];
            lo = _e280.xyz;
            let _e282 = i_5;
            let _e287 = unnamed.weatherData[(5i + (2i * _e282))];
            hi = _e287.xyz;
            let _e290 = lo[1u];
            let _e292 = (*p_7)[1u];
            h_1 = (_e290 - _e292);
            let _e294 = h_1;
            if (_e294 < 0f) {
                continue;
            }
            let _e296 = (*p_7);
            let _e298 = slant;
            let _e299 = h_1;
            q_3 = (_e296.xz - (_e298 * _e299));
            let _e303 = q_3[0u];
            let _e305 = lo[0u];
            let _e308 = hi[0u];
            let _e310 = q_3[0u];
            let _e314 = q_3[1u];
            let _e316 = lo[2u];
            let _e319 = hi[2u];
            let _e321 = q_3[1u];
            inside_2 = min(min((_e303 - _e305), (_e308 - _e310)), min((_e314 - _e316), (_e319 - _e321)));
            let _e325 = h_1;
            edge_1 = (0.08f + (0.03f * _e325));
            let _e328 = cover;
            let _e329 = edge_1;
            let _e331 = edge_1;
            let _e332 = inside_2;
            cover = max(_e328, smoothstep(-(_e329), _e331, _e332));
            continue;
        } else {
            break;
        }
        continuing {
            let _e335 = i_5;
            i_5 = (_e335 + 1i);
        }
    }
    let _e337 = cover;
    return _e337;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e249 = (*p_8);
    param_76 = _e249;
    let _e250 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e251 = (*p_8);
    param_77 = _e251;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e252 = (*layer_3);
    param_79 = _e252;
    let _e253 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e250, _e253);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e245 = (*p_9);
    a_4 = fract((_e245.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e249 = a_4;
    let _e250 = a_4;
    let _e255 = a_4;
    a_4 = (_e255 + vec3(dot(_e249, (_e250.yzx + vec3(33.33f)))));
    let _e259 = a_4[0u];
    let _e261 = a_4[1u];
    let _e264 = a_4[2u];
    return fract(((_e259 + _e261) * _e264));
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
    let _e328 = unnamed.weatherData[21i][0u];
    rain = _e328;
    let _e332 = unnamed.weatherData[21i][1u];
    snow = _e332;
    let _e336 = unnamed.weatherData[21i][2u];
    heavy = _e336;
    let _e340 = unnamed.weatherData[21i][3u];
    varied = _e340;
    let _e341 = (*ray_5);
    let _e343 = (*ray_5);
    flat2_ = dot(_e341.xz, _e343.xz);
    let _e346 = rain;
    let _e347 = snow;
    let _e350 = flat2_;
    if (((_e346 + _e347) <= 0f) || (_e350 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e353 = flat2_;
    flatLength = sqrt(_e353);
    let _e356 = (*ray_5)[2u];
    let _e358 = (*ray_5)[0u];
    angle_2 = atan2(_e356, _e358);
    let _e361 = (*ray_5)[2u];
    let _e364 = (*ray_5)[0u];
    let _e366 = flatLength;
    tangent = (vec2<f32>(-(_e361), _e364) / vec2(_e366));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e369 = layer_4;
        if (_e369 < 6i) {
            let _e371 = layer_4;
            radius = (1.5f * exp2(f32(_e371)));
            let _e375 = radius;
            let _e376 = flatLength;
            t_1 = (_e375 / _e376);
            let _e378 = t_1;
            let _e379 = (*dist);
            if (_e378 >= _e379) {
                break;
            }
            let _e381 = (*eye);
            let _e382 = (*ray_5);
            let _e383 = t_1;
            p_10 = (_e381 + (_e382 * _e383));
            let _e386 = angle_2;
            let _e387 = radius;
            u_1 = (_e386 * _e387);
            let _e389 = layer_4;
            seed = (f32(_e389) * 13.7f);
            let _e393 = p_10[1u];
            let _e395 = (*eye)[1u];
            let _e399 = unnamed.weatherData[2i];
            let _e401 = tangent;
            lean = ((_e393 - _e395) * dot(_e399.xy, _e401));
            let _e405 = p_10[1u];
            let _e407 = (*eye)[1u];
            let _e411 = unnamed.weatherData[2i];
            let _e413 = (*ray_5);
            let _e417 = flatLength;
            let _e418 = radius;
            turn = (((_e405 - _e407) * dot(_e411.xy, _e413.xz)) / (_e417 * _e418));
            let _e421 = covered_1;
            let _e423 = (*clearing);
            let _e425 = t_1;
            let _e426 = (*limit);
            seen_1 = ((1f - _e421) * pow(max(_e423, 0.000001f), min((_e425 / _e426), 1f)));
            let _e431 = rain;
            if (_e431 > 0f) {
                let _e433 = heavy;
                streak = (0.5f + (0.55f * _e433));
                let _e436 = radius;
                let _e438 = radius;
                let _e441 = heavy;
                around = floor(((6.2831855f * _e436) / ((0.09f + (0.02f * _e438)) / (1f + (0.8f * _e441)))));
                let _e447 = radius;
                let _e449 = around;
                width = ((6.2831855f * _e447) / _e449);
                let _e451 = u_1;
                let _e452 = lean;
                let _e455 = width;
                x_1 = ((_e451 + (_e452 / 9f)) / _e455);
                let _e457 = x_1;
                let _e458 = floor(_e457);
                let _e459 = around;
                column = (_e458 - (floor((_e458 / _e459)) * _e459));
                let _e465 = p_10[1u];
                let _e466 = (*time_1);
                let _e470 = column;
                let _e471 = seed;
                param_80 = vec2<f32>(_e470, (_e471 + 5.3f));
                let _e474 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e465 + (9f * _e466)) / 1.2f) + _e474);
                let _e476 = column;
                let _e477 = y_1;
                let _e480 = seed;
                cell_1 = (vec2<f32>(_e476, floor(_e477)) + vec2(_e480));
                let _e483 = cell_1;
                param_81 = _e483;
                let _e484 = hash21_u0028_vf2_u003b((&param_81));
                let _e485 = rain;
                if (_e484 < _e485) {
                    let _e487 = radius;
                    let _e490 = heavy;
                    real = ((0.0015f + (0.0005f * _e487)) * (1f + (0.5f * _e490)));
                    let _e494 = real;
                    let _e495 = (*pixelAngle);
                    let _e496 = t_1;
                    let _e499 = width;
                    drawn = min(max(_e494, (_e495 * _e496)), (0.2f * _e499));
                    let _e502 = x_1;
                    let _e505 = cell_1;
                    param_82 = (_e505 + vec2(3.1f));
                    let _e508 = hash21_u0028_vf2_u003b((&param_82));
                    let _e512 = width;
                    let _e514 = drawn;
                    across_2 = ((abs(((fract(_e502) - 0.2f) - (0.6f * _e508))) * _e512) / _e514);
                    let _e516 = y_1;
                    let _e518 = cell_1;
                    param_83 = (_e518 + vec2(7.7f));
                    let _e521 = hash21_u0028_vf2_u003b((&param_83));
                    let _e522 = streak;
                    let _e528 = streak;
                    along = (((fract(_e516) - (_e521 * (1f - (_e522 / 1.2f)))) * 1.2f) / _e528);
                    let _e530 = across_2;
                    let _e533 = along;
                    let _e535 = along;
                    let _e540 = real;
                    let _e541 = drawn;
                    a_5 = ((max((1f - _e530), 0f) * clamp(((5f * _e533) * (1f - _e535)), 0f, 1f)) * min((_e540 / _e541), 1f));
                    let _e545 = cell_1;
                    param_84 = (_e545 + vec2(11.9f));
                    let _e548 = hash21_u0028_vf2_u003b((&param_84));
                    let _e551 = radius;
                    let _e553 = (*dist);
                    let _e554 = t_1;
                    let _e558 = turn;
                    let _e564 = a_5;
                    a_5 = (_e564 * (((0.3f * (0.5f + _e548)) * smoothstep(0f, (0.1f * _e551), (_e553 - _e554))) * smoothstep(0.1f, 0.4f, abs((1f - (_e558 / 9f))))));
                    let _e566 = a_5;
                    let _e567 = (_e566 > 0f);
                    phi_3952_ = _e567;
                    if _e567 {
                        let _e568 = p_10;
                        param_85 = _e568;
                        param_86 = 0i;
                        let _e569 = airCover_u0028_vf3_u003b_i1_u003b((&param_85), (&param_86));
                        phi_3952_ = (_e569 <= 0.5f);
                    }
                    let _e572 = phi_3952_;
                    if _e572 {
                        let _e573 = a_5;
                        let _e574 = seen_1;
                        let _e576 = p_10;
                        param_87 = _e576;
                        let _e577 = t_1;
                        param_88 = _e577;
                        let _e578 = (*ray_5);
                        param_89 = _e578;
                        let _e579 = (*l_2);
                        param_90 = _e579;
                        let _e580 = (*time_1);
                        param_91 = _e580;
                        let _e581 = (*tile_2);
                        param_92 = _e581;
                        let _e582 = (*clouds_1);
                        param_93 = _e582;
                        param_94 = 0.6f;
                        let _e583 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                        let _e585 = (*glow_1);
                        (*glow_1) = (_e585 + (_e583 * (_e573 * _e574)));
                    }
                }
            }
            let _e587 = snow;
            let _e588 = (_e587 > 0f);
            phi_3986_ = _e588;
            if _e588 {
                let _e589 = layer_4;
                let _e590 = varied;
                phi_3986_ = (_e589 < select(4i, 6i, (_e590 > 0f)));
            }
            let _e595 = phi_3986_;
            if _e595 {
                fall = 1.4f;
                let _e596 = u_1;
                let _e597 = lean;
                let _e598 = fall;
                x_2 = (_e596 + (_e597 / _e598));
                let _e602 = p_10[1u];
                let _e603 = fall;
                let _e604 = (*time_1);
                y_2 = (_e602 + (_e603 * _e604));
                let _e607 = varied;
                let _e608 = y_2;
                let _e610 = (*time_1);
                let _e613 = seed;
                let _e617 = u_1;
                let _e619 = (*time_1);
                let _e622 = seed;
                let _e629 = x_2;
                x_2 = (_e629 + (_e607 * ((0.32f * sin((((0.9f * _e608) - (0.5f * _e610)) + _e613))) + (0.18f * sin((((1.7f * _e617) + (0.8f * _e619)) + (2f * _e622)))))));
                let _e631 = x_2;
                let _e632 = y_2;
                let _e637 = seed;
                cell_2 = ((floor((vec2<f32>(_e631, _e632) / vec2(0.35f))) + vec2(_e637)) + vec2(41f));
                let _e642 = cell_2;
                param_95 = _e642;
                let _e643 = hash21_u0028_vf2_u003b((&param_95));
                let _e644 = snow;
                if (_e643 < _e644) {
                    let _e646 = x_2;
                    let _e647 = y_2;
                    let _e654 = cell_2;
                    param_96 = (_e654 + vec2(1.3f));
                    let _e657 = hash21_u0028_vf2_u003b((&param_96));
                    let _e658 = cell_2;
                    param_97 = (_e658 + vec2(9.1f));
                    let _e661 = hash21_u0028_vf2_u003b((&param_97));
                    center = (((floor((vec2<f32>(_e646, _e647) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e657, _e661) * 0.6f)) * 0.35f);
                    let _e666 = (*time_1);
                    let _e668 = cell_2;
                    param_98 = (_e668 + vec2(4.4f));
                    let _e671 = hash21_u0028_vf2_u003b((&param_98));
                    let _e677 = center[0u];
                    center[0u] = (_e677 + (0.06f * sin(((_e666 * 1.7f) + (6.28f * _e671)))));
                    let _e680 = cell_2;
                    param_99 = (_e680 + vec2(6.2f));
                    let _e683 = hash21_u0028_vf2_u003b((&param_99));
                    other = _e683;
                    let _e684 = layer_4;
                    near = select(0f, 1f, (_e684 < 2i));
                    let _e687 = radius;
                    let _e690 = other;
                    let _e692 = other;
                    let _e695 = near;
                    let _e698 = varied;
                    let _e701 = varied;
                    let _e703 = (*pixelAngle);
                    let _e705 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e687)) * mix(1f, ((0.3f + ((1.1f * _e690) * _e692)) + (0.35f * _e695)), _e698)), (((0.7f * _e701) * _e703) * _e705));
                    let _e708 = x_2;
                    let _e709 = y_2;
                    let _e711 = center;
                    let _e714 = size_3;
                    r = (length((vec2<f32>(_e708, _e709) - _e711)) / _e714);
                    let _e716 = near;
                    let _e719 = varied;
                    let _e721 = r;
                    let _e724 = near;
                    let _e727 = varied;
                    let _e730 = turn;
                    let _e731 = fall;
                    a_6 = (((1f - smoothstep(mix(0.5f, (0.35f - (0.35f * _e716)), _e719), 1f, _e721)) * mix(0.85f, (0.8f - (0.4f * _e724)), _e727)) * smoothstep(0.1f, 0.4f, abs((1f - (_e730 / _e731)))));
                    let _e737 = a_6;
                    let _e738 = (_e737 > 0f);
                    phi_4169_ = _e738;
                    if _e738 {
                        let _e739 = p_10;
                        param_100 = _e739;
                        param_101 = 1i;
                        let _e740 = airCover_u0028_vf3_u003b_i1_u003b((&param_100), (&param_101));
                        phi_4169_ = (_e740 <= 0.5f);
                    }
                    let _e743 = phi_4169_;
                    if _e743 {
                        let _e744 = a_6;
                        let _e745 = covered_1;
                        let _e749 = p_10;
                        param_102 = _e749;
                        let _e750 = t_1;
                        param_103 = _e750;
                        let _e751 = (*ray_5);
                        param_104 = _e751;
                        let _e752 = (*l_2);
                        param_105 = _e752;
                        let _e753 = (*time_1);
                        param_106 = _e753;
                        let _e754 = (*tile_2);
                        param_107 = _e754;
                        let _e755 = (*clouds_1);
                        param_108 = _e755;
                        param_109 = 1f;
                        let _e756 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108), (&param_109));
                        let _e758 = sum_1;
                        sum_1 = (_e758 + (_e756 * ((_e744 * (1f - _e745)) * 0.9f)));
                        let _e760 = a_6;
                        let _e761 = covered_1;
                        let _e764 = covered_1;
                        covered_1 = (_e764 + (_e760 * (1f - _e761)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e766 = layer_4;
            layer_4 = (_e766 + 1i);
        }
    }
    let _e768 = sum_1;
    let _e769 = covered_1;
    return vec4<f32>(_e768.x, _e768.y, _e768.z, _e769);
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

    let _e258 = (*p_11)[1u];
    let _e262 = unnamed_1.fogData[6i][0u];
    let _e267 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e258 - _e262) / _e267);
    let _e269 = h_2;
    let _e271 = h_2;
    if ((_e269 <= 0f) || (_e271 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e275 = (*p_11)[0u];
    let _e279 = unnamed_1.fogData[7i][0u];
    let _e282 = (*p_11)[1u];
    let _e286 = unnamed_1.fogData[6i][0u];
    let _e289 = (*p_11)[2u];
    let _e293 = unnamed_1.fogData[7i][1u];
    let _e299 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e275 - _e279), (_e282 - _e286), (_e289 - _e293)) / vec3(_e299));
    let _e302 = q_4;
    let _e304 = (_e302.xz * 0.23f);
    let _e308 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e304.x, _e304.y, 0.13f), 0f);
    let _e311 = q_4;
    let _e314 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e311.xz) * 0.57f);
    let _e318 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e314.x, _e314.y, 0.71f), 0f);
    field = ((0.62f * _e308.w) + (0.38f * _e318.w));
    let _e322 = field;
    let _e326 = unnamed_1.fogData[50i][0u];
    let _e331 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e322 - _e326) * _e331), 0f, 1f);
    let _e334 = place;
    if (_e334 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e336 = place;
    let _e340 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e336 * mix(0.25f, 0.75f, _e340)));
    let _e344 = h_2;
    let _e345 = top;
    y_3 = (_e344 / _e345);
    let _e347 = y_3;
    if (_e347 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e352 = unnamed_1.fogData[49i][0u];
    let _e354 = h_2;
    spread = (smoothstep(0.55f, 1f, _e352) * smoothstep(0.6f, 0.85f, _e354));
    let _e357 = h_2;
    let _e361 = unnamed_1.fogData[49i][0u];
    let _e366 = unnamed_1.fogData[49i][0u];
    let _e368 = q_4;
    let _e370 = (_e368.xz * 0.9f);
    let _e374 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e370.x, _e370.y, 0.37f), 0f);
    fold = (_e357 - (((0.1f * _e361) * _e366) * _e374.x));
    let _e378 = place;
    let _e380 = spread;
    let _e381 = place;
    let _e384 = y_3;
    let _e385 = y_3;
    let _e392 = unnamed_1.fogData[49i][0u];
    let _e397 = unnamed_1.fogData[49i][0u];
    let _e400 = fold;
    body = ((mix(sqrt(_e378), 1f, (_e380 * _e381)) * (1f - (_e384 * _e385))) * smoothstep(0f, (0.05f + ((0.12f * _e392) * _e397)), _e400));
    let _e403 = body;
    if (_e403 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e408 = unnamed_1.fogData[49i][1u];
    let _e411 = q_4[1u];
    q_4[1u] = (_e411 - (0.1f * _e408));
    let _e414 = body;
    let _e415 = q_4;
    let _e417 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e415 * 0.62f), 0f);
    left = (_e414 - (0.7f * (1f - _e417.x)));
    let _e422 = left;
    if (_e422 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e424 = (*detail);
    if (_e424 > 0i) {
        let _e426 = (*detail);
        if (_e426 > 1i) {
            let _e428 = q_4;
            let _e430 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e428 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e430.y);
        } else {
            local_20 = 0.45f;
        }
        let _e433 = local_20;
        let _e435 = left;
        left = (_e435 - (0.3f * _e433));
    }
    let _e440 = unnamed_1.fogData[6i][3u];
    let _e441 = left;
    let _e448 = unnamed_1.fogData[49i][0u];
    let _e451 = h_2;
    density = ((_e440 * clamp((7f * _e441), 0f, 1f)) * mix((0.6f - (0.35f * _e448)), 1f, smoothstep(0f, 0.3f, _e451)));
    let _e455 = density;
    let _e460 = unnamed_1.fogData[6i][3u];
    let _e464 = unnamed_1.fogData[6i][1u];
    let _e466 = top;
    let _e467 = h_2;
    let _e470 = place;
    return vec2<f32>(max(_e455, 0f), (((_e460 * _e464) * (_e466 - _e467)) * _e470));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e246 = (*g_3);
    let _e247 = (*g_3);
    let _e250 = (*g_3);
    let _e252 = (*c_5);
    d_2 = ((1f + (_e246 * _e247)) - ((2f * _e250) * _e252));
    let _e255 = (*g_3);
    let _e256 = (*g_3);
    let _e259 = d_2;
    let _e261 = d_2;
    return ((1f - (_e255 * _e256)) / ((12.566371f * _e259) * sqrt(_e261)));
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

    let _e296 = unnamed_1.fogData[1i];
    let _e300 = unnamed_1.fogData[1i];
    if (dot(_e296.xyz, _e300.xyz) > 0.000000000001f) {
        let _e306 = unnamed_1.fogData[1i];
        local_21 = normalize(_e306.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e309 = local_21;
    l_3 = _e309;
    let _e313 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e313)));
    let _e317 = (*ray_6);
    let _e318 = l_3;
    facing = dot(_e317, _e318);
    let _e321 = l_3[1u];
    if (_e321 > 0f) {
        let _e326 = unnamed_1.fogData[4i][0u];
        let _e330 = unnamed_1.fogData[48i];
        let _e334 = l_3[1u];
        local_22 = ((_e330.xyz * (3.1415927f * _e326)) * smoothstep(0f, 0.02f, _e334));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e337 = local_22;
    sun_1 = _e337;
    let _e339 = (*span)[1u];
    let _e341 = (*span)[0u];
    reach = (_e339 - _e341);
    let _e344 = (*span)[1u];
    let _e346 = (*span)[0u];
    let _e348 = (*span)[1u];
    ratio_1 = clamp((_e344 / max(_e346, (0.02f * _e348))), 1.01f, 50f);
    let _e354 = (*span)[0u];
    let _e355 = reach;
    let _e356 = ratio_1;
    behind = (_e354 - (_e355 / (_e356 - 1f)));
    let _e360 = ratio_1;
    let _e361 = steps;
    grow = (pow(_e360, (1f / _e361)) - 1f);
    let _e366 = (*span)[0u];
    let _e367 = (*offset_1);
    let _e369 = (*span)[0u];
    let _e370 = behind;
    let _e373 = grow;
    t_2 = (_e366 + ((_e367 * (_e369 - _e370)) * _e373));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_110 = 0.78f;
    let _e376 = facing;
    param_111 = _e376;
    let _e377 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
    param_112 = -0.25f;
    let _e379 = facing;
    param_113 = _e379;
    let _e380 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_112), (&param_113));
    param_114 = 0.4f;
    let _e383 = facing;
    param_115 = _e383;
    let _e384 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_114), (&param_115));
    param_116 = -0.12f;
    let _e386 = facing;
    param_117 = _e386;
    let _e387 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_116), (&param_117));
    round_ = vec3<f32>(((0.68f * _e377) + (0.32f * _e380)), ((0.68f * _e384) + (0.32f * _e387)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e391 = k_2;
        if (_e391 < 640i) {
            let _e393 = t_2;
            let _e395 = (*span)[1u];
            let _e397 = clear;
            if ((_e393 >= _e395) || (_e397 < 0.01f)) {
                break;
            }
            let _e400 = t_2;
            let _e401 = behind;
            let _e403 = grow;
            dt = ((_e400 - _e401) * _e403);
            let _e405 = (*eye_1);
            let _e406 = (*ray_6);
            let _e407 = t_2;
            p_12 = (_e405 + (_e406 * _e407));
            let _e410 = inside_3;
            if (_e410 == 0i) {
                let _e412 = p_12;
                param_118 = _e412;
                param_119 = 0i;
                let _e413 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_118), (&param_119));
                if (_e413.x <= 0f) {
                    let _e416 = dt;
                    let _e417 = t_2;
                    t_2 = (_e417 + _e416);
                } else {
                    inside_3 = 8i;
                    let _e419 = t_2;
                    let _e420 = dt;
                    let _e424 = (*span)[0u];
                    let _e425 = (*offset_1);
                    let _e427 = dt;
                    t_2 = max((_e419 - (0.75f * _e420)), (_e424 + ((_e425 * 0.25f) * _e427)));
                }
                continue;
            }
            let _e431 = dt;
            let _e434 = (*span)[1u];
            let _e435 = t_2;
            dt = min((0.25f * _e431), (_e434 - _e435));
            let _e438 = t_2;
            let _e439 = behind;
            let _e442 = grow;
            let _e444 = t_2;
            t_2 = (_e444 + ((0.25f * (_e438 - _e439)) * _e442));
            let _e446 = p_12;
            param_120 = _e446;
            param_121 = 2i;
            let _e447 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_120), (&param_121));
            here = _e447;
            let _e449 = here[0u];
            density_1 = _e449;
            let _e450 = density_1;
            if (_e450 > 0f) {
                local_23 = 8i;
            } else {
                let _e452 = inside_3;
                local_23 = (_e452 - 1i);
            }
            let _e454 = local_23;
            inside_3 = _e454;
            let _e455 = density_1;
            if (_e455 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e460 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e460);
            let _e463 = sun_1[0u];
            let _e465 = sun_1[1u];
            let _e468 = sun_1[2u];
            if (((_e463 + _e465) + _e468) > 0f) {
                n_3 = 0i;
                loop {
                    let _e471 = n_3;
                    if (_e471 < 6i) {
                        let _e473 = p_12;
                        let _e474 = l_3;
                        let _e475 = at_7;
                        let _e476 = stride;
                        let _e481 = n_3;
                        param_122 = (_e473 + (_e474 * (_e475 + (0.5f * _e476))));
                        param_123 = select(1i, 2i, (_e481 < 2i));
                        let _e484 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_122), (&param_123));
                        let _e486 = stride;
                        let _e488 = depth_2;
                        depth_2 = (_e488 + (_e484.x * _e486));
                        let _e490 = stride;
                        let _e491 = at_7;
                        at_7 = (_e491 + _e490);
                        let _e493 = stride;
                        stride = (_e493 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e495 = n_3;
                        n_3 = (_e495 + 1i);
                    }
                }
            }
            let _e497 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e497))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e502 = sun_1;
            let _e503 = beam;
            let _e504 = round_;
            lit_2 = (_e502 * dot(_e503, _e504));
            let _e509 = unnamed_1.fogData[5i];
            let _e513 = unnamed_1.fogData[52i];
            let _e517 = here[1u];
            let _e523 = lit_2;
            lit_2 = (_e523 + ((_e509.xyz + _e513.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e517))))));
            let _e525 = density_1;
            let _e527 = dt;
            pass_ = exp((-(_e525) * _e527));
            let _e530 = clear;
            let _e531 = pass_;
            share_2 = (_e530 * (1f - _e531));
            let _e534 = share_2;
            let _e535 = lit_2;
            let _e537 = light_1;
            light_1 = (_e537 + (_e535 * _e534));
            let _e539 = share_2;
            let _e540 = p_12;
            let _e541 = (*eye_1);
            let _e544 = far;
            far = (_e544 + (_e539 * distance(_e540, _e541)));
            let _e546 = pass_;
            let _e547 = clear;
            clear = (_e547 * _e546);
            continue;
        } else {
            break;
        }
        continuing {
            let _e549 = k_2;
            k_2 = (_e549 + 1i);
        }
    }
    let _e551 = clear;
    cover_1 = (1f - _e551);
    let _e553 = cover_1;
    if (_e553 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e555 = far;
    let _e556 = cover_1;
    let _e561 = unnamed_1.fogData[49i][2u];
    away = ((_e555 / _e556) / _e561);
    let _e563 = away;
    let _e565 = away;
    let _e568 = away;
    seen_2 = (exp(((-6f * _e563) * _e565)) * (1f - smoothstep(0.75f, 1f, _e568)));
    let _e572 = light_1;
    let _e573 = seen_2;
    let _e574 = (_e572 * _e573);
    let _e575 = cover_1;
    let _e576 = seen_2;
    return vec4<f32>(_e574.x, _e574.y, _e574.z, (1f - (_e575 * _e576)));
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

    let _e256 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e256));
    let _e259 = (*uv_5);
    let _e260 = size_4;
    at_8 = ((_e259 * _e260) - vec2(0.5f));
    let _e264 = at_8;
    f_4 = fract(_e264);
    let _e266 = f_4;
    let _e267 = at_8;
    at_8 = (_e267 - _e266);
    let _e269 = f_4;
    g_4 = (vec2(1f) - _e269);
    let _e272 = g_4;
    let _e273 = g_4;
    let _e275 = g_4;
    a_7 = (((_e272 * _e273) * _e275) / vec2(6f));
    let _e279 = f_4;
    let _e281 = f_4;
    let _e283 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e279 * 0.5f) * _e281) * (vec2(2f) - _e283)));
    let _e289 = f_4;
    let _e290 = f_4;
    let _e292 = f_4;
    d_3 = (((_e289 * _e290) * _e292) / vec2(6f));
    let _e296 = a_7;
    let _e299 = b_2;
    let _e301 = d_3;
    c_6 = (((vec2(1f) - _e296) - _e299) - _e301);
    let _e303 = a_7;
    let _e304 = b_2;
    low = (_e303 + _e304);
    let _e306 = c_6;
    let _e307 = d_3;
    high = (_e306 + _e307);
    let _e309 = at_8;
    let _e312 = b_2;
    let _e313 = low;
    let _e316 = size_4;
    first_3 = (((_e309 - vec2(0.5f)) + (_e312 / _e313)) / _e316);
    let _e318 = at_8;
    let _e321 = d_3;
    let _e322 = high;
    let _e325 = size_4;
    second = (((_e318 + vec2(1.5f)) + (_e321 / _e322)) / _e325);
    let _e328 = low[1u];
    let _e330 = low[0u];
    let _e331 = first_3;
    let _e332 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e331, 0f);
    let _e335 = high[0u];
    let _e337 = second[0u];
    let _e339 = first_3[1u];
    let _e341 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e337, _e339), 0f);
    let _e346 = high[1u];
    let _e348 = low[0u];
    let _e350 = first_3[0u];
    let _e352 = second[1u];
    let _e354 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e350, _e352), 0f);
    let _e357 = high[0u];
    let _e358 = second;
    let _e359 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e358, 0f);
    return ((((_e332 * _e330) + (_e341 * _e335)) * _e328) + (((_e354 * _e348) + (_e359 * _e357)) * _e346));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e253 = unnamed_1.fogData[6i][0u];
    let _e255 = (*eye_2)[1u];
    low_1 = (_e253 - _e255);
    let _e257 = low_1;
    let _e261 = unnamed_1.fogData[6i][1u];
    high_1 = (_e257 + _e261);
    let _e264 = (*ray_7)[1u];
    if (abs(_e264) < 0.00001f) {
        let _e267 = low_1;
        let _e269 = high_1;
        if ((_e267 < 0f) && (_e269 > 0f)) {
            let _e275 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e275);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e277 = local_24;
        return _e277;
    }
    let _e278 = low_1;
    let _e280 = (*ray_7)[1u];
    a_8 = (_e278 / _e280);
    let _e282 = high_1;
    let _e284 = (*ray_7)[1u];
    b_3 = (_e282 / _e284);
    let _e286 = a_8;
    let _e287 = b_3;
    let _e290 = a_8;
    let _e291 = b_3;
    let _e296 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e286, _e287), 0f), min(max(_e290, _e291), _e296));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var param_127: vec2<f32>;

    let _e250 = (*p_13);
    q_5 = floor(_e250);
    let _e252 = (*p_13);
    f_5 = fract(_e252);
    let _e254 = f_5;
    let _e255 = f_5;
    let _e257 = f_5;
    f_5 = ((_e254 * _e255) * (vec2(3f) - (_e257 * 2f)));
    let _e262 = q_5;
    param_124 = _e262;
    let _e263 = hash21_u0028_vf2_u003b((&param_124));
    let _e264 = q_5;
    param_125 = (_e264 + vec2<f32>(1f, 0f));
    let _e266 = hash21_u0028_vf2_u003b((&param_125));
    let _e268 = f_5[0u];
    let _e270 = q_5;
    param_126 = (_e270 + vec2<f32>(0f, 1f));
    let _e272 = hash21_u0028_vf2_u003b((&param_126));
    let _e273 = q_5;
    param_127 = (_e273 + vec2<f32>(1f, 1f));
    let _e275 = hash21_u0028_vf2_u003b((&param_127));
    let _e277 = f_5[0u];
    let _e280 = f_5[1u];
    return mix(mix(_e263, _e266, _e268), mix(_e272, _e275, _e277), _e280);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e245 = (*v_1);
    let _e246 = (*q_6);
    let _e248 = (*q_6);
    let _e250 = (*v_1);
    let _e253 = (*q_6)[3u];
    let _e254 = (*v_1);
    return (_e245 + (cross(_e246.xyz, (cross(_e248.xyz, _e250) + (_e254 * _e253))) * 2f));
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

    let _e260 = (*v_2);
    let _e266 = unnamed_1.fogData[((8i + (5i * _e260)) + 0i)];
    sphere = _e266;
    let _e267 = (*v_2);
    let _e273 = unnamed_1.fogData[((8i + (5i * _e267)) + 2i)];
    motion = _e273;
    let _e274 = (*v_2);
    let _e280 = unnamed_1.fogData[((8i + (5i * _e274)) + 4i)];
    box = _e280;
    let _e281 = (*p_14);
    let _e282 = sphere;
    local_25 = (_e281 - _e282.xyz);
    let _e285 = local_25;
    let _e286 = local_25;
    let _e289 = sphere[3u];
    let _e291 = sphere[3u];
    r2_1 = (dot(_e285, _e286) / (_e289 * _e291));
    let _e294 = (*v_2);
    let _e301 = unnamed_1.fogData[((8i + (5i * _e294)) + 1i)][3u];
    density_2 = _e301;
    let _e302 = r2_1;
    let _e304 = density_2;
    if ((_e302 >= 1f) || (_e304 <= 0f)) {
        return 0f;
    }
    let _e308 = box[0u];
    if (_e308 > 0f) {
        let _e310 = box;
        let _e312 = (*v_2);
        let _e318 = unnamed_1.fogData[((8i + (5i * _e312)) + 3i)];
        param_128 = _e318;
        let _e319 = local_25;
        param_129 = _e319;
        let _e320 = turn_u0028_vf4_u003b_vf3_u003b((&param_128), (&param_129));
        inside_4 = (_e310.xyz - abs(_e320));
        let _e323 = inside_4;
        if any((_e323 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e326 = box;
        let _e329 = box[3u];
        let _e334 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e326.xyz, vec3(_e329)), vec3(0.000001f)), _e334);
        let _e337 = edge_2[0u];
        let _e339 = edge_2[1u];
        let _e342 = edge_2[2u];
        let _e344 = density_2;
        density_2 = (_e344 * ((_e337 * _e339) * _e342));
    } else {
        let _e346 = r2_1;
        let _e348 = r2_1;
        let _e351 = density_2;
        density_2 = (_e351 * ((1f - _e346) * (1f - _e348)));
    }
    let _e354 = motion[3u];
    if (_e354 > 0f) {
        let _e356 = local_25;
        let _e357 = motion;
        let _e359 = (*time_2);
        let _e363 = sphere[3u];
        w = ((_e356 - (_e357.xyz * _e359)) * (3f / _e363));
        let _e366 = w;
        param_130 = (_e366.xz + vec2(1.7f));
        let _e370 = noise2_u0028_vf2_u003b((&param_130));
        let _e371 = w;
        param_131 = ((_e371.xy * 1.3f) + vec2(4.1f));
        let _e376 = noise2_u0028_vf2_u003b((&param_131));
        billow = (0.5f * (_e370 + _e376));
        let _e379 = billow;
        let _e383 = motion[3u];
        let _e385 = density_2;
        density_2 = (_e385 * mix(1f, (0.3f + (1.4f * _e379)), _e383));
    }
    let _e387 = density_2;
    return _e387;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e244 = (*p_15);
    (*p_15) = fract((_e244 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e247 = (*p_15);
    let _e248 = (*p_15);
    let _e253 = (*p_15);
    (*p_15) = (_e253 + vec3(dot(_e247, (_e248.yzx + vec3(33.33f)))));
    let _e257 = (*p_15)[0u];
    let _e259 = (*p_15)[1u];
    let _e262 = (*p_15)[2u];
    return fract(((_e257 + _e259) * _e262));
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

    let _e257 = (*p_16);
    q_7 = floor(_e257);
    let _e259 = (*p_16);
    f_6 = fract(_e259);
    let _e261 = f_6;
    let _e262 = f_6;
    let _e264 = f_6;
    f_6 = ((_e261 * _e262) * (vec3(3f) - (_e264 * 2f)));
    let _e269 = q_7;
    param_132 = _e269;
    let _e270 = hash31_u0028_vf3_u003b((&param_132));
    let _e271 = q_7;
    param_133 = (_e271 + vec3<f32>(1f, 0f, 0f));
    let _e273 = hash31_u0028_vf3_u003b((&param_133));
    let _e274 = q_7;
    param_134 = (_e274 + vec3<f32>(0f, 1f, 0f));
    let _e276 = hash31_u0028_vf3_u003b((&param_134));
    let _e277 = q_7;
    param_135 = (_e277 + vec3<f32>(1f, 1f, 0f));
    let _e279 = hash31_u0028_vf3_u003b((&param_135));
    low_2 = vec4<f32>(_e270, _e273, _e276, _e279);
    let _e281 = q_7;
    param_136 = (_e281 + vec3<f32>(0f, 0f, 1f));
    let _e283 = hash31_u0028_vf3_u003b((&param_136));
    let _e284 = q_7;
    param_137 = (_e284 + vec3<f32>(1f, 0f, 1f));
    let _e286 = hash31_u0028_vf3_u003b((&param_137));
    let _e287 = q_7;
    param_138 = (_e287 + vec3<f32>(0f, 1f, 1f));
    let _e289 = hash31_u0028_vf3_u003b((&param_138));
    let _e290 = q_7;
    param_139 = (_e290 + vec3<f32>(1f, 1f, 1f));
    let _e292 = hash31_u0028_vf3_u003b((&param_139));
    high_2 = vec4<f32>(_e283, _e286, _e289, _e292);
    let _e294 = low_2;
    let _e295 = high_2;
    let _e297 = f_6[2u];
    c_7 = mix(_e294, _e295, vec4(_e297));
    let _e301 = c_7[0u];
    let _e303 = c_7[1u];
    let _e305 = f_6[0u];
    let _e308 = c_7[2u];
    let _e310 = c_7[3u];
    let _e312 = f_6[0u];
    let _e315 = f_6[1u];
    return mix(mix(_e301, _e303, _e305), mix(_e308, _e310, _e312), _e315);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e249 = unnamed_1.fogData[53i][3u];
    let _e252 = (*at_9)[0u];
    let _e257 = (*at_9)[1u];
    let _e259 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e249) + (_e252 >> u32(1i))), _e257), 0i);
    pair = _e259;
    let _e261 = (*at_9)[0u];
    if ((_e261 & 1i) == 0i) {
        let _e264 = pair;
        local_26 = _e264.xy;
    } else {
        let _e266 = pair;
        local_26 = _e266.zw;
    }
    let _e268 = local_26;
    return _e268;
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

    let _e252 = (*p_17);
    let _e255 = unnamed_1.fogData[53i];
    let _e261 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e252 - _e255.xy) * _e261);
    let _e266 = unnamed_1.fogData[57i][2u];
    last = (_e266 - 1f);
    let _e268 = at_10;
    let _e270 = any((_e268 < vec2<f32>(0f, 0f)));
    phi_3160_ = _e270;
    if !(_e270) {
        let _e272 = at_10;
        let _e273 = last;
        phi_3160_ = any((_e272 >= vec2(_e273)));
    }
    let _e278 = phi_3160_;
    if _e278 {
        return vec2<f32>(0f, 0f);
    }
    let _e279 = at_10;
    q_8 = vec2<i32>(_e279);
    let _e281 = at_10;
    let _e282 = q_8;
    f_7 = (_e281 - vec2<f32>(_e282));
    let _e285 = q_8;
    param_140 = _e285;
    let _e286 = mistPoint_u0028_vi2_u003b((&param_140));
    let _e287 = q_8;
    param_141 = (_e287 + vec2<i32>(1i, 0i));
    let _e289 = mistPoint_u0028_vi2_u003b((&param_141));
    let _e291 = f_7[0u];
    let _e294 = q_8;
    param_142 = (_e294 + vec2<i32>(0i, 1i));
    let _e296 = mistPoint_u0028_vi2_u003b((&param_142));
    let _e297 = q_8;
    param_143 = (_e297 + vec2<i32>(1i, 1i));
    let _e299 = mistPoint_u0028_vi2_u003b((&param_143));
    let _e301 = f_7[0u];
    let _e305 = f_7[1u];
    return mix(mix(_e286, _e289, vec2(_e291)), mix(_e296, _e299, vec2(_e301)), vec2(_e305));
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

    let _e267 = unnamed_1.fogData[54i][2u];
    if (_e267 <= 0f) {
        return 0f;
    }
    let _e269 = (*p_18);
    param_144 = _e269.xz;
    let _e271 = mistAt_u0028_vf2_u003b((&param_144));
    here_1 = _e271;
    let _e275 = unnamed_1.fogData[54i][1u];
    soft = _e275;
    let _e279 = unnamed_1.fogData[54i][3u];
    uneven = _e279;
    let _e281 = here_1[0u];
    let _e285 = unnamed_1.fogData[54i][0u];
    let _e288 = (*p_18)[1u];
    below = ((_e281 + _e285) - _e288);
    let _e291 = here_1[1u];
    let _e292 = (_e291 <= 0f);
    phi_3240_ = _e292;
    if !(_e292) {
        let _e294 = below;
        let _e295 = uneven;
        let _e297 = soft;
        phi_3240_ = (_e294 <= (-(_e295) * _e297));
    }
    let _e301 = phi_3240_;
    if _e301 {
        return 0f;
    }
    let _e305 = unnamed_1.fogData[54i][2u];
    let _e307 = here_1[1u];
    density_3 = (_e305 * _e307);
    let _e309 = uneven;
    if (_e309 > 0f) {
        let _e312 = (*p_18)[0u];
        let _e314 = (*p_18)[1u];
        let _e317 = (*p_18)[2u];
        let _e322 = unnamed_1.fogData[55i][2u];
        let _e327 = unnamed_1.fogData[55i][0u];
        let _e331 = unnamed_1.fogData[55i][3u];
        let _e335 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e312, (2.2f * _e314), _e317) * _e322) - vec3<f32>(_e327, _e331, _e335));
        let _e338 = w_1;
        param_145 = _e338;
        let _e339 = noise3_u0028_vf3_u003b((&param_145));
        broad = _e339;
        let _e340 = w_1;
        let _e342 = broad;
        let _e347 = unnamed_1.fogData[55i][3u];
        param_146 = ((_e340 * 2.7f) + vec3<f32>((3.1f + _e342), (0.6f * _e347), 7.7f));
        let _e351 = noise3_u0028_vf3_u003b((&param_146));
        fine = _e351;
        let _e352 = broad;
        let _e354 = fine;
        billow_1 = ((0.65f * _e352) + (0.35f * _e354));
        let _e357 = uneven;
        let _e358 = soft;
        let _e360 = billow_1;
        let _e364 = below;
        below = (_e364 + ((_e357 * _e358) * ((2.4f * _e360) - 1.4f)));
        let _e366 = billow_1;
        let _e369 = uneven;
        let _e371 = density_3;
        density_3 = (_e371 * mix(1f, (smoothstep(0.22f, 0.72f, _e366) * 1.5f), _e369));
    }
    let _e373 = soft;
    let _e374 = below;
    let _e376 = density_3;
    density_3 = (_e376 * smoothstep(0f, _e373, _e374));
    let _e381 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e381);
    i_6 = 0i;
    loop {
        let _e383 = i_6;
        if (_e383 < 6i) {
            let _e385 = i_6;
            let _e386 = wakes;
            if (_e385 >= _e386) {
                break;
            }
            let _e388 = i_6;
            let _e394 = unnamed_1.fogData[((56i + (2i * _e388)) + 0i)];
            way = _e394;
            let _e395 = i_6;
            let _e401 = unnamed_1.fogData[((56i + (2i * _e395)) + 1i)];
            size_5 = _e401;
            let _e402 = way;
            let _e404 = way;
            along_1 = (_e402.zw - _e404.xy);
            let _e407 = (*p_18);
            let _e409 = way;
            from_ = (_e407.xz - _e409.xy);
            let _e412 = from_;
            let _e413 = along_1;
            let _e415 = along_1;
            let _e416 = along_1;
            t_3 = clamp((dot(_e412, _e413) / max(dot(_e415, _e416), 0.000001f)), 0f, 1f);
            let _e421 = from_;
            let _e422 = along_1;
            let _e423 = t_3;
            let _e428 = size_5[0u];
            off = (length((_e421 - (_e422 * _e423))) / _e428);
            let _e431 = size_5[1u];
            let _e432 = t_3;
            let _e436 = off;
            let _e441 = density_3;
            density_3 = (_e441 * (1f - ((_e431 * (1f - (0.8f * _e432))) * (1f - smoothstep(0.35f, 1f, _e436)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e443 = i_6;
            i_6 = (_e443 + 1i);
        }
    }
    let _e445 = density_3;
    return _e445;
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

    let _e258 = (*v_3);
    let _e264 = unnamed_1.fogData[((8i + (5i * _e258)) + 4i)];
    size_6 = _e264.xyz;
    let _e266 = (*v_3);
    let _e270 = (*eye_3);
    let _e271 = (*v_3);
    let _e277 = unnamed_1.fogData[((8i + (5i * _e271)) + 0i)];
    let _e282 = unnamed_1.fogData[((8i + (5i * _e266)) + 3i)];
    param_147 = _e282;
    param_148 = (_e270 - _e277.xyz);
    let _e283 = turn_u0028_vf4_u003b_vf3_u003b((&param_147), (&param_148));
    from_1 = _e283;
    let _e284 = (*v_3);
    let _e290 = unnamed_1.fogData[((8i + (5i * _e284)) + 3i)];
    param_149 = _e290;
    let _e291 = (*ray_8);
    param_150 = _e291;
    let _e292 = turn_u0028_vf4_u003b_vf3_u003b((&param_149), (&param_150));
    along_2 = _e292;
    let _e293 = along_2;
    let _e294 = along_2;
    along_2 = select(_e293, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e294) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e298 = size_6;
    let _e300 = from_1;
    let _e302 = along_2;
    a_9 = ((-(_e298) - _e300) / _e302);
    let _e304 = size_6;
    let _e305 = from_1;
    let _e307 = along_2;
    b_4 = ((_e304 - _e305) / _e307);
    let _e309 = a_9;
    let _e310 = b_4;
    near_1 = min(_e309, _e310);
    let _e312 = a_9;
    let _e313 = b_4;
    far_1 = max(_e312, _e313);
    let _e316 = near_1[0u];
    let _e318 = near_1[1u];
    let _e321 = near_1[2u];
    let _e325 = far_1[0u];
    let _e327 = far_1[1u];
    let _e330 = far_1[2u];
    let _e331 = (*limit_1);
    return vec2<f32>(max(max(_e316, _e318), max(_e321, 0f)), min(min(_e325, _e327), min(_e330, _e331)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_151: i32;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: f32;

    let _e254 = (*limit_2);
    span_1 = vec2<f32>(_e254, 0f);
    v_4 = 0i;
    loop {
        let _e256 = v_4;
        if (_e256 < 8i) {
            let _e258 = v_4;
            let _e259 = (*volumes);
            if (_e258 >= _e259) {
                break;
            }
            let _e261 = v_4;
            let _e268 = unnamed_1.fogData[((8i + (5i * _e261)) + 4i)][0u];
            if (_e268 <= 0f) {
                continue;
            }
            let _e270 = v_4;
            param_151 = _e270;
            let _e271 = (*eye_4);
            param_152 = _e271;
            let _e272 = (*ray_9);
            param_153 = _e272;
            let _e273 = (*limit_2);
            param_154 = _e273;
            let _e274 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_151), (&param_152), (&param_153), (&param_154));
            part_1 = _e274;
            let _e276 = part_1[1u];
            let _e278 = part_1[0u];
            if (_e276 > _e278) {
                let _e281 = span_1[0u];
                let _e283 = part_1[0u];
                let _e286 = span_1[1u];
                let _e288 = part_1[1u];
                span_1 = vec2<f32>(min(_e281, _e283), max(_e286, _e288));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e291 = v_4;
            v_4 = (_e291 + 1i);
        }
    }
    let _e293 = span_1;
    return _e293;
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

    let _e257 = unnamed_1.fogData[3i][1u];
    k_3 = _e257;
    let _e259 = (*eye_5)[1u];
    let _e263 = unnamed_1.fogData[3i][0u];
    from_2 = (_e259 - _e263);
    let _e266 = (*ray_10)[1u];
    let _e267 = (*t_4);
    rise_1 = (_e266 * _e267);
    let _e269 = from_2;
    let _e270 = rise_1;
    to = (_e269 + _e270);
    let _e272 = rise_1;
    let _e274 = k_3;
    if ((abs(_e272) * _e274) < 0.01f) {
        let _e280 = unnamed_1.fogData[2i][3u];
        let _e281 = k_3;
        let _e283 = from_2;
        let _e284 = rise_1;
        let _e291 = (*t_4);
        return ((_e280 * exp((-(_e281) * max((_e283 + (0.5f * _e284)), 0f)))) * _e291);
    }
    let _e293 = from_2;
    if (_e293 > 0f) {
        let _e295 = k_3;
        let _e297 = from_2;
        let _e301 = k_3;
        local_27 = ((1f - exp((-(_e295) * _e297))) / _e301);
    } else {
        let _e303 = from_2;
        local_27 = _e303;
    }
    let _e304 = local_27;
    a_10 = _e304;
    let _e305 = to;
    if (_e305 > 0f) {
        let _e307 = k_3;
        let _e309 = to;
        let _e313 = k_3;
        local_28 = ((1f - exp((-(_e307) * _e309))) / _e313);
    } else {
        let _e315 = to;
        local_28 = _e315;
    }
    let _e316 = local_28;
    b_5 = _e316;
    let _e320 = unnamed_1.fogData[2i][3u];
    let _e321 = b_5;
    let _e322 = a_10;
    let _e326 = (*ray_10)[1u];
    return ((_e320 * (_e321 - _e322)) / _e326);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e252 = (*from_3);
    let _e253 = (*ray_11);
    t_5 = -(dot(_e252, _e253));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e256 = n_4;
        if (_e256 < 3i) {
            let _e258 = (*from_3);
            let _e259 = (*ray_11);
            let _e260 = t_5;
            p_19 = (_e258 + (_e259 * _e260));
            let _e263 = (*side_4);
            let _e264 = p_19;
            let _e265 = (*side_4);
            let _e267 = (*side_4);
            let _e268 = (*side_4);
            let _e273 = (*rise_2);
            let _e274 = p_19;
            let _e275 = (*rise_2);
            let _e277 = (*rise_2);
            let _e278 = (*rise_2);
            q_9 = ((_e263 * clamp((dot(_e264, _e265) / dot(_e267, _e268)), -1f, 1f)) + (_e273 * clamp((dot(_e274, _e275) / dot(_e277, _e278)), -1f, 1f)));
            let _e284 = q_9;
            let _e285 = (*from_3);
            let _e287 = (*ray_11);
            t_5 = dot((_e284 - _e285), _e287);
            let _e289 = (*from_3);
            let _e290 = (*ray_11);
            let _e291 = t_5;
            let _e294 = q_9;
            apart = length(((_e289 + (_e290 * _e291)) - _e294));
            continue;
        } else {
            break;
        }
        continuing {
            let _e297 = n_4;
            n_4 = (_e297 + 1i);
        }
    }
    let _e299 = t_5;
    let _e300 = apart;
    return vec2<f32>(_e299, _e300);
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

    let _e261 = (*axis_2);
    let _e262 = (*ray_12);
    along_3 = dot(_e261, _e262);
    let _e264 = (*axis_2);
    let _e265 = (*from_4);
    start = dot(_e264, _e265);
    let _e267 = (*cosine);
    let _e268 = (*cosine);
    c2_ = (_e267 * _e268);
    let _e270 = along_3;
    let _e271 = along_3;
    let _e273 = c2_;
    a_11 = ((_e270 * _e271) - _e273);
    let _e275 = along_3;
    let _e276 = start;
    let _e278 = c2_;
    let _e279 = (*ray_12);
    let _e280 = (*from_4);
    b_6 = ((_e275 * _e276) - (_e278 * dot(_e279, _e280)));
    let _e284 = start;
    let _e285 = start;
    let _e287 = c2_;
    let _e288 = (*from_4);
    let _e289 = (*from_4);
    c_8 = ((_e284 * _e285) - (_e287 * dot(_e288, _e289)));
    let _e293 = a_11;
    if (abs(_e293) < 0.00001f) {
        let _e296 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e296 < 0f));
    }
    let _e299 = b_6;
    let _e300 = b_6;
    let _e302 = a_11;
    let _e303 = c_8;
    root = ((_e299 * _e300) - (_e302 * _e303));
    let _e306 = root;
    if (_e306 <= 0f) {
        let _e308 = a_11;
        let _e310 = (*span_2);
        return select(_e310, vec2<f32>(1f, 0f), vec2((_e308 < 0f)));
    }
    let _e313 = root;
    root = sqrt(_e313);
    let _e315 = b_6;
    let _e317 = root;
    let _e319 = a_11;
    first_4 = ((-(_e315) - _e317) / _e319);
    let _e321 = b_6;
    let _e323 = root;
    let _e325 = a_11;
    second_1 = ((-(_e321) + _e323) / _e325);
    let _e327 = first_4;
    let _e328 = second_1;
    lo_1 = min(_e327, _e328);
    let _e330 = first_4;
    let _e331 = second_1;
    hi_1 = max(_e330, _e331);
    let _e333 = a_11;
    if (_e333 < 0f) {
        let _e335 = start;
        let _e336 = along_3;
        let _e338 = lo_1;
        let _e339 = hi_1;
        if ((_e335 + ((_e336 * 0.5f) * (_e338 + _e339))) > 0f) {
            let _e345 = (*span_2)[0u];
            let _e346 = lo_1;
            let _e349 = (*span_2)[1u];
            let _e350 = hi_1;
            local_29 = vec2<f32>(max(_e345, _e346), min(_e349, _e350));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e353 = local_29;
        return _e353;
    }
    let _e354 = along_3;
    if (_e354 > 0f) {
        let _e357 = (*span_2)[0u];
        let _e358 = hi_1;
        let _e361 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e357, _e358), _e361);
    } else {
        let _e364 = (*span_2)[0u];
        let _e366 = (*span_2)[1u];
        let _e367 = lo_1;
        local_30 = vec2<f32>(_e364, min(_e366, _e367));
    }
    let _e370 = local_30;
    return _e370;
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
    var indexable: array<f32, 5>;
    var param_191: i32;
    var param_192: f32;
    var param_193: f32;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var phi_4550_: bool;
    var phi_4785_: bool;
    var phi_5237_: bool;

    let _e389 = unnamed.localLights[1i];
    grid_1 = _e389;
    let _e392 = unnamed.localLights[2i];
    slices_1 = _e392;
    let _e396 = unnamed_1.fogData[3i][2u];
    g_5 = _e396;
    let _e400 = unnamed_1.fogData[3i][1u];
    k_4 = _e400;
    let _e402 = (*eye_6)[1u];
    let _e406 = unnamed_1.fogData[3i][0u];
    low_3 = (_e402 - _e406);
    let _e408 = low_3;
    if (_e408 > 0f) {
        let _e410 = k_4;
        let _e412 = low_3;
        let _e416 = k_4;
        local_31 = ((1f - exp((-(_e410) * _e412))) / _e416);
    } else {
        let _e418 = low_3;
        local_31 = _e418;
    }
    let _e419 = local_31;
    below_1 = _e419;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e423 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e423) / 2i)), 8i, 40i);
    let _e431 = unnamed.localLights[0i][0u];
    few = (_e431 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e433 = slice_1;
        let _e434 = few;
        if _e434 {
            local_32 = 1i;
        } else {
            let _e436 = grid_1[2u];
            local_32 = i32(_e436);
        }
        let _e438 = local_32;
        if (_e433 < _e438) {
            first_5 = 0i;
            let _e443 = unnamed.localLights[0i][0u];
            count_3 = i32(_e443);
            let _e445 = few;
            if !(_e445) {
                let _e447 = slice_1;
                let _e448 = (_e447 > 0i);
                phi_4550_ = _e448;
                if _e448 {
                    let _e450 = slices_1[0u];
                    let _e451 = slice_1;
                    let _e454 = slices_1[1u];
                    let _e458 = (*limit_3);
                    phi_4550_ = ((_e450 * exp((f32(_e451) / _e454))) > _e458);
                }
                let _e461 = phi_4550_;
                if _e461 {
                    break;
                }
                let _e462 = slice_1;
                let _e464 = grid_1[1u];
                let _e468 = (*tile_3)[1u];
                let _e471 = grid_1[0u];
                let _e475 = (*tile_3)[0u];
                cluster_1 = ((((_e462 * i32(_e464)) + _e468) * i32(_e471)) + _e475);
                let _e478 = grid_1[3u];
                let _e480 = cluster_1;
                param_155 = (i32(_e478) + (_e480 / 2i));
                let _e483 = lightTexel_u0028_i1_u003b((&param_155));
                ranges_1 = _e483;
                let _e484 = cluster_1;
                if ((_e484 & 1i) == 0i) {
                    let _e487 = ranges_1;
                    local_33 = _e487.xy;
                } else {
                    let _e489 = ranges_1;
                    local_33 = _e489.zw;
                }
                let _e491 = local_33;
                entry_1 = _e491;
                let _e493 = entry_1[0u];
                first_5 = i32(_e493);
                let _e496 = entry_1[1u];
                count_3 = i32(_e496);
            }
            m = 0i;
            loop {
                let _e498 = m;
                let _e499 = count_3;
                if (_e498 < _e499) {
                    let _e501 = first_5;
                    let _e502 = m;
                    item_1 = (_e501 + _e502);
                    let _e504 = few;
                    if _e504 {
                        let _e505 = item_1;
                        local_34 = _e505;
                    } else {
                        let _e507 = slices_1[2u];
                        let _e509 = item_1;
                        param_156 = (i32(_e507) + (_e509 / 4i));
                        let _e512 = lightTexel_u0028_i1_u003b((&param_156));
                        let _e513 = item_1;
                        let _e514 = (_e513 & 3i);
                        local_34 = i32(select(select(select(_e512[0i], _e512[1i], (1i == _e514)), _e512[2i], (2i == _e514)), _e512[3i], (3i == _e514)));
                    }
                    let _e530 = local_34;
                    i_7 = _e530;
                    let _e531 = i_7;
                    param_157 = (4i * _e531);
                    let _e533 = lightTexel_u0028_i1_u003b((&param_157));
                    source_1 = _e533;
                    let _e534 = (*eye_6);
                    let _e535 = source_1;
                    from_5 = (_e534 - _e535.xyz);
                    let _e538 = from_5;
                    let _e539 = (*ray_13);
                    middle = -(dot(_e538, _e539));
                    let _e543 = source_1[3u];
                    let _e545 = source_1[3u];
                    r2_2 = (_e543 * _e545);
                    let _e547 = from_5;
                    let _e548 = from_5;
                    let _e550 = middle;
                    let _e551 = middle;
                    near2_ = max((dot(_e547, _e548) - (_e550 * _e551)), 0f);
                    let _e555 = near2_;
                    let _e556 = r2_2;
                    if (_e555 >= _e556) {
                        continue;
                    }
                    let _e558 = r2_2;
                    let _e559 = near2_;
                    reach_1 = sqrt((_e558 - _e559));
                    let _e562 = middle;
                    let _e563 = reach_1;
                    let _e566 = middle;
                    let _e567 = reach_1;
                    let _e569 = (*limit_3);
                    span_3 = vec2<f32>(max((_e562 - _e563), 0f), min((_e566 + _e567), _e569));
                    let _e573 = span_3[1u];
                    let _e575 = span_3[0u];
                    if (_e573 <= _e575) {
                        continue;
                    }
                    let _e577 = few;
                    if !(_e577) {
                        let _e580 = span_3[0u];
                        let _e582 = span_3[1u];
                        enter = mix(_e580, _e582, 0.001f);
                        let _e584 = enter;
                        let _e586 = slices_1[0u];
                        if (_e584 <= _e586) {
                            local_35 = 0i;
                        } else {
                            let _e588 = enter;
                            let _e590 = slices_1[0u];
                            let _e594 = slices_1[1u];
                            local_35 = i32(floor((log((_e588 / _e590)) * _e594)));
                        }
                        let _e598 = local_35;
                        home = _e598;
                        let _e599 = home;
                        let _e600 = slice_1;
                        if (_e599 != _e600) {
                            continue;
                        }
                    }
                    let _e602 = i_7;
                    param_158 = ((4i * _e602) + 3i);
                    let _e605 = lightTexel_u0028_i1_u003b((&param_158));
                    settings_1 = _e605;
                    let _e606 = i_7;
                    param_159 = ((4i * _e606) + 1i);
                    let _e609 = lightTexel_u0028_i1_u003b((&param_159));
                    intensity_1 = _e609;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e611 = settings_1[2u];
                    if (_e611 <= 0f) {
                        continue;
                    }
                    let _e614 = intensity_1[3u];
                    spot = (_e614 > 0.5f);
                    let _e617 = grid_1[3u];
                    let _e619 = i_7;
                    let _e623 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e617) + (3i * (_e619 - i32(_e623))));
                    let _e629 = intensity_1[3u];
                    if (abs((_e629 - 0.5f)) > 1f) {
                        let _e633 = moreAt;
                        param_160 = _e633;
                        let _e634 = lightTexel_u0028_i1_u003b((&param_160));
                        local_36 = _e634;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e635 = local_36;
                    more_2 = _e635;
                    let _e637 = more_2[1u];
                    own = _e637;
                    let _e638 = spot;
                    phi_4785_ = _e638;
                    if _e638 {
                        let _e640 = more_2[2u];
                        phi_4785_ = (_e640 > 0f);
                    }
                    let _e643 = phi_4785_;
                    area = _e643;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e644 = spot;
                    if _e644 {
                        let _e645 = i_7;
                        param_161 = ((4i * _e645) + 2i);
                        let _e648 = lightTexel_u0028_i1_u003b((&param_161));
                        cone_1 = _e648;
                        let _e650 = cone_1[3u];
                        if (_e650 > 0f) {
                            let _e652 = span_3;
                            param_162 = _e652;
                            let _e653 = from_5;
                            param_163 = _e653;
                            let _e654 = (*ray_13);
                            param_164 = _e654;
                            let _e655 = cone_1;
                            param_165 = _e655.xyz;
                            let _e658 = cone_1[3u];
                            param_166 = _e658;
                            let _e659 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
                            span_3 = _e659;
                        }
                        let _e661 = span_3[1u];
                        let _e663 = span_3[0u];
                        if (_e661 <= _e663) {
                            continue;
                        }
                    }
                    let _e665 = near2_;
                    h_3 = max(sqrt(_e665), 0.1f);
                    shift = 0f;
                    let _e668 = area;
                    if _e668 {
                        let _e669 = cone_1;
                        let _e671 = (*ray_13);
                        along_4 = dot(_e669.xyz, _e671);
                        let _e673 = cone_1;
                        let _e675 = from_5;
                        plane = -(dot(_e673.xyz, _e675));
                        let _e678 = along_4;
                        if (abs(_e678) < 0.00001f) {
                            let _e681 = plane;
                            if (_e681 > 0f) {
                                continue;
                            }
                        } else {
                            let _e683 = along_4;
                            if (_e683 > 0f) {
                                let _e686 = span_3[0u];
                                let _e687 = plane;
                                let _e688 = along_4;
                                span_3[0u] = max(_e686, (_e687 / _e688));
                            } else {
                                let _e693 = span_3[1u];
                                let _e694 = plane;
                                let _e695 = along_4;
                                span_3[1u] = min(_e693, (_e694 / _e695));
                            }
                        }
                        let _e700 = span_3[1u];
                        let _e702 = span_3[0u];
                        if (_e700 <= _e702) {
                            continue;
                        }
                        let _e704 = moreAt;
                        param_167 = (_e704 + 1i);
                        let _e706 = lightTexel_u0028_i1_u003b((&param_167));
                        side_5 = _e706.xyz;
                        let _e708 = moreAt;
                        param_168 = (_e708 + 2i);
                        let _e710 = lightTexel_u0028_i1_u003b((&param_168));
                        rise_3 = _e710.xyz;
                        let _e712 = from_5;
                        param_169 = _e712;
                        let _e713 = (*ray_13);
                        param_170 = _e713;
                        let _e714 = side_5;
                        param_171 = _e714;
                        let _e715 = rise_3;
                        param_172 = _e715;
                        let _e716 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_169), (&param_170), (&param_171), (&param_172));
                        nearest = _e716;
                        let _e718 = nearest[0u];
                        let _e719 = middle;
                        shift = (_e718 - _e719);
                        let _e722 = nearest[0u];
                        middle = _e722;
                        let _e724 = nearest[1u];
                        let _e725 = side_5;
                        let _e727 = rise_3;
                        h_3 = max(max(_e724, min(length(_e725), length(_e727))), 0.1f);
                    }
                    let _e733 = span_3[0u];
                    let _e734 = middle;
                    let _e736 = h_3;
                    a_12 = atan(((_e733 - _e734) / _e736));
                    let _e740 = span_3[1u];
                    let _e741 = middle;
                    let _e743 = h_3;
                    b_7 = atan(((_e740 - _e741) / _e743));
                    let _e746 = a_12;
                    let _e747 = b_7;
                    center_1 = tan((0.5f * (_e746 + _e747)));
                    let _e751 = b_7;
                    let _e752 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e751 - _e752))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e758 = settings_1[1u];
                    if (_e758 > 0.5f) {
                        let _e760 = taps;
                        local_37 = (5i + _e760);
                    } else {
                        local_37 = 5i;
                    }
                    let _e762 = local_37;
                    last_1 = _e762;
                    n_5 = 0i;
                    loop {
                        let _e763 = n_5;
                        let _e764 = last_1;
                        if (_e763 < _e764) {
                            let _e766 = n_5;
                            if (_e766 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e768 = n_5;
                                if (_e768 == 0i) {
                                    let _e771 = sides[1u];
                                    local_39 = -(_e771);
                                } else {
                                    let _e773 = n_5;
                                    if (_e773 == 1i) {
                                        let _e776 = sides[0u];
                                        local_40 = -(_e776);
                                    } else {
                                        let _e778 = n_5;
                                        if (_e778 == 3i) {
                                            let _e781 = sides[0u];
                                            local_41 = _e781;
                                        } else {
                                            let _e783 = sides[1u];
                                            local_41 = _e783;
                                        }
                                        let _e784 = local_41;
                                        local_40 = _e784;
                                    }
                                    let _e785 = local_40;
                                    local_39 = _e785;
                                }
                                let _e786 = local_39;
                                local_38 = _e786;
                            }
                            let _e787 = local_38;
                            place_1 = _e787;
                            let _e788 = n_5;
                            if (_e788 >= 5i) {
                                let _e790 = b_7;
                                let _e791 = a_12;
                                let _e793 = n_5;
                                let _e796 = (*offset_2);
                                let _e798 = taps;
                                place_1 = tan(((_e790 - _e791) * (((f32((_e793 - 5i)) + _e796) / f32(_e798)) - 0.5f)));
                            }
                            let _e804 = h_3;
                            let _e805 = center_1;
                            let _e806 = place_1;
                            let _e809 = center_1;
                            let _e810 = place_1;
                            x_3 = ((_e804 * (_e805 + _e806)) / (1f - (_e809 * _e810)));
                            let _e814 = middle;
                            let _e815 = x_3;
                            t_6 = (_e814 + _e815);
                            let _e817 = x_3;
                            let _e818 = shift;
                            y_4 = (_e817 + _e818);
                            let _e820 = near2_;
                            let _e821 = y_4;
                            let _e822 = y_4;
                            d2_3 = max((_e820 + (_e821 * _e822)), 0.00000001f);
                            let _e826 = d2_3;
                            let _e827 = r2_2;
                            ratio_2 = min((_e826 / _e827), 1f);
                            let _e830 = y_4;
                            let _e832 = d2_3;
                            cosine_1 = (-(_e830) * inverseSqrt(_e832));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e835 = (*eye_6);
                            let _e836 = (*ray_13);
                            let _e837 = t_6;
                            p_20 = (_e835 + (_e836 * _e837));
                            let _e840 = ratio_2;
                            let _e841 = ratio_2;
                            let _e844 = ratio_2;
                            let _e845 = ratio_2;
                            let _e849 = h_3;
                            let _e850 = h_3;
                            let _e852 = x_3;
                            let _e853 = x_3;
                            let _e857 = h_3;
                            let _e858 = d2_3;
                            light_2 = ((((1f - (_e840 * _e841)) * (1f - (_e844 * _e845))) * ((_e849 * _e850) + (_e852 * _e853))) / (_e857 * max(_e858, 0.01f)));
                            let _e862 = own;
                            if (_e862 != 0f) {
                                let _e864 = d2_3;
                                let _e866 = own;
                                let _e868 = light_2;
                                light_2 = (_e868 * pow(max(_e864, 0.0001f), _e866));
                            }
                            let _e870 = area;
                            if _e870 {
                                let _e871 = p_20;
                                let _e872 = source_1;
                                param_173 = (_e871 - _e872.xyz);
                                let _e875 = cone_1;
                                param_174 = _e875.xyz;
                                let _e877 = side_5;
                                param_175 = _e877;
                                let _e878 = rise_3;
                                param_176 = _e878;
                                let _e880 = more_2[2u];
                                param_177 = _e880;
                                let _e881 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_173), (&param_174), (&param_175), (&param_176), (&param_177));
                                glow_2 = _e881;
                                let _e882 = d2_3;
                                let _e885 = glow_2[3u];
                                let _e887 = light_2;
                                light_2 = (_e887 * (max(_e882, 0.01f) * _e885));
                            } else {
                                let _e889 = spot;
                                if _e889 {
                                    let _e890 = cone_1;
                                    let _e892 = p_20;
                                    let _e893 = source_1;
                                    let _e897 = d2_3;
                                    angle_3 = (dot(_e890.xyz, (_e892 - _e893.xyz)) * inverseSqrt(_e897));
                                    let _e901 = settings_1[0u];
                                    let _e903 = cone_1[3u];
                                    if (_e901 > _e903) {
                                        let _e906 = cone_1[3u];
                                        let _e908 = settings_1[0u];
                                        let _e909 = angle_3;
                                        local_42 = smoothstep(_e906, _e908, _e909);
                                    } else {
                                        let _e912 = cone_1[3u];
                                        let _e913 = angle_3;
                                        local_42 = step(_e912, _e913);
                                    }
                                    let _e915 = local_42;
                                    let _e916 = light_2;
                                    light_2 = (_e916 * _e915);
                                }
                            }
                            let _e919 = p_20[1u];
                            let _e923 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e919 - _e923);
                            let _e925 = k_4;
                            let _e927 = high_3;
                            thin = exp((-(_e925) * max(_e927, 0f)));
                            let _e934 = unnamed_1.fogData[2i][3u];
                            let _e935 = thin;
                            fog = (_e934 * _e935);
                            let _e937 = high_3;
                            let _e938 = low_3;
                            let _e941 = k_4;
                            if ((abs((_e937 - _e938)) * _e941) < 0.01f) {
                                let _e944 = (*eye_6);
                                param_178 = _e944;
                                let _e945 = (*ray_13);
                                param_179 = _e945;
                                let _e946 = t_6;
                                param_180 = _e946;
                                let _e947 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
                                local_43 = _e947;
                            } else {
                                let _e951 = unnamed_1.fogData[2i][3u];
                                let _e952 = high_3;
                                if (_e952 > 0f) {
                                    let _e954 = thin;
                                    let _e956 = k_4;
                                    local_44 = ((1f - _e954) / _e956);
                                } else {
                                    let _e958 = high_3;
                                    local_44 = _e958;
                                }
                                let _e959 = local_44;
                                let _e960 = below_1;
                                let _e964 = (*ray_13)[1u];
                                local_43 = ((_e951 * (_e959 - _e960)) / _e964);
                            }
                            let _e966 = local_43;
                            depth_3 = _e966;
                            let _e967 = t_6;
                            let _e969 = (*cover_2)[0u];
                            let _e970 = (_e967 < _e969);
                            phi_5237_ = _e970;
                            if !(_e970) {
                                let _e972 = t_6;
                                let _e974 = (*cover_2)[1u];
                                phi_5237_ = (_e972 > _e974);
                            }
                            let _e977 = phi_5237_;
                            open = _e977;
                            let _e978 = (*rainHaze);
                            if (_e978 > 0f) {
                                let _e980 = open;
                                if _e980 {
                                    let _e981 = (*rainHaze);
                                    local_45 = _e981;
                                } else {
                                    let _e982 = (*rainHaze);
                                    let _e983 = p_20;
                                    param_181 = _e983;
                                    param_182 = 0i;
                                    let _e984 = airCover_u0028_vf3_u003b_i1_u003b((&param_181), (&param_182));
                                    local_45 = (_e982 * (1f - _e984));
                                }
                                let _e987 = local_45;
                                let _e988 = fog;
                                fog = (_e988 + _e987);
                            }
                            let _e990 = (*snowHaze);
                            if (_e990 > 0f) {
                                let _e992 = open;
                                if _e992 {
                                    let _e993 = (*snowHaze);
                                    local_46 = _e993;
                                } else {
                                    let _e994 = (*snowHaze);
                                    let _e995 = p_20;
                                    param_183 = _e995;
                                    param_184 = 1i;
                                    let _e996 = airCover_u0028_vf3_u003b_i1_u003b((&param_183), (&param_184));
                                    local_46 = (_e994 * (1f - _e996));
                                }
                                let _e999 = local_46;
                                let _e1000 = fog;
                                fog = (_e1000 + _e999);
                            }
                            let _e1002 = p_20;
                            param_185 = _e1002;
                            let _e1003 = mistDensity_u0028_vf3_u003b((&param_185));
                            let _e1004 = fog;
                            fog = (_e1004 + _e1003);
                            let _e1006 = t_6;
                            let _e1008 = (*limit_3);
                            eighth = clamp(((8f * _e1006) / _e1008), 0f, 7.999f);
                            let _e1011 = eighth;
                            part_2 = i32(_e1011);
                            let _e1013 = part_2;
                            if (_e1013 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1015 = part_2;
                                if (_e1015 <= 4i) {
                                    let _e1017 = part_2;
                                    let _e1020 = (*early)[(_e1017 - 1i)];
                                    local_48 = _e1020;
                                } else {
                                    let _e1021 = part_2;
                                    let _e1024 = (*late)[(_e1021 - 5i)];
                                    local_48 = _e1024;
                                }
                                let _e1025 = local_48;
                                local_47 = _e1025;
                            }
                            let _e1026 = local_47;
                            before_1 = _e1026;
                            let _e1027 = part_2;
                            if (_e1027 < 4i) {
                                let _e1029 = part_2;
                                let _e1031 = (*early)[_e1029];
                                local_49 = _e1031;
                            } else {
                                let _e1032 = part_2;
                                let _e1035 = (*late)[(_e1032 - 4i)];
                                local_49 = _e1035;
                            }
                            let _e1036 = local_49;
                            after = _e1036;
                            let _e1037 = before_1;
                            let _e1038 = after;
                            let _e1039 = eighth;
                            thicker = mix(_e1037, _e1038, fract(_e1039));
                            let _e1042 = fog;
                            let _e1043 = depth_3;
                            let _e1045 = thicker;
                            let _e1049 = area;
                            if _e1049 {
                                let _e1050 = g_5;
                                param_186 = _e1050;
                                let _e1051 = (*ray_13);
                                param_187 = _e1051;
                                let _e1052 = glow_2;
                                param_188 = _e1052.xyz;
                                let _e1054 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188));
                                local_50 = _e1054;
                            } else {
                                let _e1055 = g_5;
                                param_189 = _e1055;
                                let _e1056 = cosine_1;
                                param_190 = _e1056;
                                let _e1057 = phase_u0028_f1_u003b_f1_u003b((&param_189), (&param_190));
                                local_50 = _e1057;
                            }
                            let _e1058 = local_50;
                            let _e1060 = light_2;
                            light_2 = (_e1060 * ((_e1042 * exp((-(_e1043) - _e1045))) * _e1058));
                            let _e1062 = n_5;
                            if (_e1062 < 5i) {
                                let _e1064 = n_5;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e1066 = indexable[_e1064];
                                let _e1067 = light_2;
                                let _e1069 = total;
                                total = (_e1069 + (_e1066 * _e1067));
                            } else {
                                let _e1071 = light_2;
                                if (_e1071 > 0f) {
                                    let _e1073 = light_2;
                                    let _e1074 = whole;
                                    whole = (_e1074 + _e1073);
                                    let _e1076 = light_2;
                                    let _e1077 = i_7;
                                    param_191 = _e1077;
                                    let _e1079 = settings_1[1u];
                                    param_192 = _e1079;
                                    let _e1081 = intensity_1[3u];
                                    param_193 = _e1081;
                                    let _e1082 = source_1;
                                    param_194 = _e1082.xyz;
                                    let _e1084 = p_20;
                                    param_195 = _e1084;
                                    let _e1085 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
                                    let _e1087 = lit_3;
                                    lit_3 = (_e1087 + (_e1076 * _e1085));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1089 = n_5;
                            n_5 = (_e1089 + 1i);
                        }
                    }
                    let _e1091 = whole;
                    if (_e1091 > 0f) {
                        let _e1093 = lit_3;
                        let _e1094 = whole;
                        let _e1096 = total;
                        total = (_e1096 * (_e1093 / _e1094));
                    }
                    let _e1098 = intensity_1;
                    let _e1101 = settings_1[2u];
                    let _e1103 = total;
                    let _e1106 = b_7;
                    let _e1107 = a_12;
                    let _e1110 = sum_2;
                    sum_2 = (_e1110 + ((((_e1098.xyz * _e1101) * _e1103) * 0.5f) * (_e1106 - _e1107)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1112 = m;
                    m = (_e1112 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1114 = slice_1;
            slice_1 = (_e1114 + 1i);
        }
    }
    let _e1119 = unnamed_1.fogData[4i][1u];
    let _e1122 = unnamed_1.fogData[2i];
    let _e1125 = sum_2;
    return ((_e1122.xyz * _e1119) * _e1125);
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

    let _e266 = unnamed.rainMap[2i][2u];
    let _e270 = unnamed.rainMap[2i][3u];
    if ((_e266 + _e270) > 0.5f) {
        let _e273 = (*limit_4);
        return vec2<f32>(0f, _e273);
    }
    let _e278 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e278);
    let _e282 = unnamed.weatherData[2i];
    let _e287 = unnamed.weatherData[3i][3u];
    slant_1 = (_e282.xy / vec2(max(_e287, 0.001f)));
    let _e291 = (*limit_4);
    span_4 = vec2<f32>(_e291, 0f);
    i_8 = 0i;
    loop {
        let _e293 = i_8;
        if (_e293 < 8i) {
            let _e295 = i_8;
            let _e296 = count_4;
            if (_e295 >= _e296) {
                break;
            }
            let _e298 = i_8;
            let _e303 = unnamed.weatherData[(4i + (2i * _e298))];
            lo_2 = _e303.xyz;
            let _e305 = i_8;
            let _e310 = unnamed.weatherData[(5i + (2i * _e305))];
            hi_2 = _e310.xyz;
            let _e313 = lo_2[1u];
            let _e315 = (*eye_7)[1u];
            h_4 = (_e313 - _e315);
            let _e317 = h_4;
            edge_3 = (0.081f + (0.03f * _e317));
            let _e321 = (*ray_14)[1u];
            wider = (-0.03f * _e321);
            let _e323 = (*eye_7);
            let _e325 = slant_1;
            let _e326 = h_4;
            q_10 = (_e323.xz - (_e325 * _e326));
            let _e329 = (*ray_14);
            let _e331 = slant_1;
            let _e333 = (*ray_14)[1u];
            turn_1 = (_e329.xz + (_e331 * _e333));
            let _e336 = q_10;
            let _e337 = lo_2;
            let _e339 = (_e336 - _e337.xz);
            let _e340 = hi_2;
            let _e342 = q_10;
            let _e343 = (_e340.xz - _e342);
            let _e349 = edge_3;
            at_11 = (vec4<f32>(_e339.x, _e339.y, _e343.x, _e343.y) + vec4(_e349));
            let _e352 = turn_1;
            let _e353 = turn_1;
            let _e354 = -(_e353);
            let _e360 = wider;
            by = (vec4<f32>(_e352.x, _e352.y, _e354.x, _e354.y) + vec4(_e360));
            let _e363 = (*limit_4);
            part_3 = vec2<f32>(0f, _e363);
            let _e366 = (*ray_14)[1u];
            if (abs(_e366) > 0.000001f) {
                let _e370 = (*ray_14)[1u];
                if (_e370 > 0f) {
                    let _e372 = (*limit_4);
                    let _e373 = h_4;
                    let _e375 = (*ray_14)[1u];
                    local_51 = vec2<f32>(0f, min(_e372, (_e373 / _e375)));
                } else {
                    let _e379 = h_4;
                    let _e381 = (*ray_14)[1u];
                    let _e384 = (*limit_4);
                    local_51 = vec2<f32>(max(0f, (_e379 / _e381)), _e384);
                }
                let _e386 = local_51;
                part_3 = _e386;
            } else {
                let _e387 = h_4;
                if (_e387 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e389 = k_5;
                if (_e389 < 4i) {
                    let _e391 = k_5;
                    let _e393 = by[_e391];
                    if (abs(_e393) > 0.000001f) {
                        let _e396 = k_5;
                        let _e398 = by[_e396];
                        if (_e398 > 0f) {
                            let _e401 = part_3[0u];
                            let _e402 = k_5;
                            let _e404 = at_11[_e402];
                            let _e406 = k_5;
                            let _e408 = by[_e406];
                            let _e412 = part_3[1u];
                            local_52 = vec2<f32>(max(_e401, (-(_e404) / _e408)), _e412);
                        } else {
                            let _e415 = part_3[0u];
                            let _e417 = part_3[1u];
                            let _e418 = k_5;
                            let _e420 = at_11[_e418];
                            let _e422 = k_5;
                            let _e424 = by[_e422];
                            local_52 = vec2<f32>(_e415, min(_e417, (-(_e420) / _e424)));
                        }
                        let _e428 = local_52;
                        part_3 = _e428;
                    } else {
                        let _e429 = k_5;
                        let _e431 = at_11[_e429];
                        if (_e431 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e434 = k_5;
                    k_5 = (_e434 + 1i);
                }
            }
            let _e437 = part_3[1u];
            let _e439 = part_3[0u];
            if (_e437 > _e439) {
                let _e442 = span_4[0u];
                let _e444 = part_3[0u];
                let _e447 = span_4[1u];
                let _e449 = part_3[1u];
                span_4 = vec2<f32>(min(_e442, _e444), max(_e447, _e449));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e452 = i_8;
            i_8 = (_e452 + 1i);
        }
    }
    let _e454 = span_4;
    return _e454;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_53: f32;
    var param_196: f32;
    var param_197: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_54: vec2<f32>;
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
    var param_218: vec3<f32>;
    var param_219: i32;
    var local_59: f32;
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
    var local_60: f32;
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
    var phi_5469_: bool;
    var phi_5501_: bool;
    var phi_5519_: bool;
    var phi_5534_: bool;
    var phi_5564_: bool;
    var phi_5572_: bool;
    var phi_5827_: bool;
    var phi_5992_: bool;

    let _e356 = unnamed_1.fogData[0i][3u];
    time_3 = _e356;
    let _e360 = unnamed_1.fogData[3i][2u];
    g_6 = _e360;
    let _e364 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e364);
    let _e369 = unnamed_1.fogData[6i][1u];
    let _e370 = (_e369 > 0f);
    phi_5469_ = _e370;
    if _e370 {
        let _e374 = unnamed_1.fogData[7i][3u];
        phi_5469_ = (_e374 > 0f);
    }
    let _e377 = phi_5469_;
    clouds_2 = _e377;
    let _e378 = (*l_4);
    let _e379 = (*l_4);
    if (dot(_e378, _e379) > 0f) {
        let _e385 = unnamed_1.fogData[4i][0u];
        local_53 = _e385;
    } else {
        local_53 = 0f;
    }
    let _e386 = local_53;
    let _e388 = (*ray_15);
    let _e389 = (*l_4);
    let _e391 = g_6;
    param_196 = _e391;
    param_197 = dot(_e388, _e389);
    let _e392 = phase_u0028_f1_u003b_f1_u003b((&param_196), (&param_197));
    sunPhase = ((3.1415927f * _e386) * _e392);
    let _e394 = sunPhase;
    let _e395 = (_e394 > 0f);
    phi_5501_ = _e395;
    if _e395 {
        let _e398 = unnamed_1.fogData[48i];
        phi_5501_ = any((_e398.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e403 = phi_5501_;
    sunlit = _e403;
    let _e407 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e407);
    let _e412 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e412);
    let _e417 = unnamed_1.fogData[4i][1u];
    let _e418 = (_e417 > 0f);
    phi_5519_ = _e418;
    if _e418 {
        let _e422 = unnamed.localLights[0i][0u];
        phi_5519_ = (_e422 > 0.5f);
    }
    let _e425 = phi_5519_;
    lamps = _e425;
    let _e426 = lamps;
    phi_5534_ = _e426;
    if _e426 {
        let _e430 = unnamed_1.fogData[2i][3u];
        let _e431 = rainHaze_1;
        let _e433 = snowHaze_1;
        let _e438 = unnamed_1.fogData[54i][2u];
        phi_5534_ = ((((_e430 + _e431) + _e433) + _e438) > 0f);
    }
    let _e442 = phi_5534_;
    halos = _e442;
    let _e443 = rainHaze_1;
    let _e444 = snowHaze_1;
    if ((_e443 + _e444) > 0f) {
        let _e447 = (*eye_8);
        param_198 = _e447;
        let _e448 = (*ray_15);
        param_199 = _e448;
        let _e449 = (*limit_5);
        param_200 = _e449;
        let _e450 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_198), (&param_199), (&param_200));
        local_54 = _e450;
    } else {
        let _e451 = (*limit_5);
        local_54 = vec2<f32>(_e451, 0f);
    }
    let _e453 = local_54;
    cover_3 = _e453;
    let _e454 = sunlit;
    let _e456 = volumes_1;
    let _e458 = (!(_e454) && (_e456 == 0i));
    phi_5564_ = _e458;
    if _e458 {
        let _e462 = unnamed_1.fogData[54i][2u];
        phi_5564_ = (_e462 <= 0f);
    }
    let _e465 = phi_5564_;
    phi_5572_ = _e465;
    if _e465 {
        let _e467 = cover_3[1u];
        let _e469 = cover_3[0u];
        phi_5572_ = (_e467 <= _e469);
    }
    let _e472 = phi_5572_;
    if _e472 {
        let _e473 = rainHaze_1;
        let _e474 = snowHaze_1;
        haze = (_e473 + _e474);
        let _e476 = (*eye_8);
        param_201 = _e476;
        let _e477 = (*ray_15);
        param_202 = _e477;
        let _e478 = (*limit_5);
        param_203 = _e478;
        let _e479 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_201), (&param_202), (&param_203));
        let _e481 = haze;
        let _e482 = (*limit_5);
        (*transmittance) = exp((-(_e479) - (_e481 * _e482)));
        let _e488 = unnamed_1.fogData[2i];
        let _e492 = unnamed_1.fogData[5i];
        let _e495 = (*transmittance);
        (*scattered_1) = ((_e488.xyz * _e492.xyz) * (1f - _e495));
        let _e498 = halos;
        if _e498 {
            let _e499 = haze;
            let _e500 = (*limit_5);
            let _e503 = haze;
            let _e504 = (*limit_5);
            let _e507 = (*eye_8);
            param_204 = _e507;
            let _e508 = (*ray_15);
            param_205 = _e508;
            let _e509 = (*limit_5);
            param_206 = _e509;
            let _e510 = (*offset_3);
            param_207 = _e510;
            let _e511 = (*tile_4);
            param_208 = _e511;
            let _e512 = rainHaze_1;
            param_209 = _e512;
            let _e513 = snowHaze_1;
            param_210 = _e513;
            let _e514 = cover_3;
            param_211 = _e514;
            param_212 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e499 * _e500));
            param_213 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e503 * _e504));
            let _e515 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212), (&param_213));
            let _e516 = (*scattered_1);
            (*scattered_1) = (_e516 + _e515);
        }
        return;
    }
    let _e518 = (*eye_8);
    param_214 = _e518;
    let _e519 = (*ray_15);
    param_215 = _e519;
    let _e520 = (*limit_5);
    param_216 = _e520;
    let _e521 = volumes_1;
    param_217 = _e521;
    let _e522 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_214), (&param_215), (&param_216), (&param_217));
    span_5 = _e522;
    let _e523 = (*limit_5);
    let _e524 = (*steps_1);
    even_1 = (_e523 / f32(_e524));
    let _e528 = span_5[1u];
    let _e530 = span_5[0u];
    crossed = max((_e528 - _e530), 0f);
    let _e533 = crossed;
    let _e534 = (*limit_5);
    let _e538 = crossed;
    let _e540 = crossed;
    let _e541 = even_1;
    extra = (((0.5f * (1f - (_e533 / _e534))) * _e538) / (_e540 + _e541));
    let _e544 = extra;
    let _e546 = (*limit_5);
    sparse = ((1f - _e544) / _e546);
    let _e548 = crossed;
    if (_e548 > 0f) {
        let _e550 = sparse;
        let _e551 = extra;
        let _e552 = crossed;
        local_55 = (_e550 + (_e551 / _e552));
    } else {
        let _e555 = sparse;
        local_55 = _e555;
    }
    let _e556 = local_55;
    dense = _e556;
    let _e557 = crossed;
    if (_e557 > 0f) {
        let _e560 = span_5[0u];
        let _e561 = sparse;
        local_56 = (_e560 * _e561);
    } else {
        local_56 = 2f;
    }
    let _e563 = local_56;
    enter_1 = _e563;
    let _e564 = enter_1;
    let _e565 = crossed;
    let _e566 = dense;
    leave = (_e564 + (_e565 * _e566));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e569 = k_6;
        if (_e569 < 256i) {
            let _e571 = k_6;
            let _e572 = (*steps_1);
            if (_e571 >= _e572) {
                break;
            }
            let _e574 = k_6;
            let _e576 = (*offset_3);
            let _e578 = (*steps_1);
            share_3 = ((f32(_e574) + _e576) / f32(_e578));
            let _e581 = share_3;
            let _e582 = sparse;
            t_7 = (_e581 / _e582);
            let _e584 = even_1;
            dt_1 = _e584;
            let _e585 = extra;
            if (_e585 > 0f) {
                let _e587 = share_3;
                let _e588 = enter_1;
                let _e590 = share_3;
                let _e591 = leave;
                within = ((_e587 >= _e588) && (_e590 < _e591));
                let _e594 = share_3;
                let _e595 = enter_1;
                if (_e594 >= _e595) {
                    let _e597 = within;
                    if _e597 {
                        let _e599 = span_5[0u];
                        let _e600 = share_3;
                        let _e601 = enter_1;
                        let _e603 = dense;
                        local_57 = (_e599 + ((_e600 - _e601) / _e603));
                    } else {
                        let _e607 = span_5[1u];
                        let _e608 = share_3;
                        let _e609 = leave;
                        let _e611 = sparse;
                        local_57 = (_e607 + ((_e608 - _e609) / _e611));
                    }
                    let _e614 = local_57;
                    t_7 = _e614;
                }
                let _e615 = (*steps_1);
                let _e617 = within;
                let _e618 = dense;
                let _e619 = sparse;
                dt_1 = (1f / (f32(_e615) * select(_e619, _e618, _e617)));
            }
            let _e623 = (*eye_8);
            let _e624 = (*ray_15);
            let _e625 = t_7;
            p_21 = (_e623 + (_e624 * _e625));
            let _e631 = unnamed_1.fogData[2i][3u];
            let _e635 = unnamed_1.fogData[3i][1u];
            let _e638 = p_21[1u];
            let _e642 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e631 * exp((-(_e635) * max((_e638 - _e642), 0f))));
            let _e648 = fog_1;
            base = _e648;
            let _e649 = t_7;
            let _e651 = cover_3[0u];
            let _e652 = (_e649 < _e651);
            phi_5827_ = _e652;
            if !(_e652) {
                let _e654 = t_7;
                let _e656 = cover_3[1u];
                phi_5827_ = (_e654 > _e656);
            }
            let _e659 = phi_5827_;
            open_1 = _e659;
            let _e660 = rainHaze_1;
            if (_e660 > 0f) {
                let _e662 = open_1;
                if _e662 {
                    let _e663 = rainHaze_1;
                    local_58 = _e663;
                } else {
                    let _e664 = rainHaze_1;
                    let _e665 = p_21;
                    param_218 = _e665;
                    param_219 = 0i;
                    let _e666 = airCover_u0028_vf3_u003b_i1_u003b((&param_218), (&param_219));
                    local_58 = (_e664 * (1f - _e666));
                }
                let _e669 = local_58;
                let _e670 = fog_1;
                fog_1 = (_e670 + _e669);
            }
            let _e672 = snowHaze_1;
            if (_e672 > 0f) {
                let _e674 = open_1;
                if _e674 {
                    let _e675 = snowHaze_1;
                    local_59 = _e675;
                } else {
                    let _e676 = snowHaze_1;
                    let _e677 = p_21;
                    param_220 = _e677;
                    param_221 = 1i;
                    let _e678 = airCover_u0028_vf3_u003b_i1_u003b((&param_220), (&param_221));
                    local_59 = (_e676 * (1f - _e678));
                }
                let _e681 = local_59;
                let _e682 = fog_1;
                fog_1 = (_e682 + _e681);
            }
            let _e684 = p_21;
            param_222 = _e684;
            let _e685 = mistDensity_u0028_vf3_u003b((&param_222));
            let _e686 = fog_1;
            fog_1 = (_e686 + _e685);
            let _e688 = fog_1;
            extinction = _e688;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e689 = v_5;
                if (_e689 < 8i) {
                    let _e691 = v_5;
                    let _e692 = volumes_1;
                    if (_e691 >= _e692) {
                        break;
                    }
                    let _e694 = v_5;
                    param_223 = _e694;
                    let _e695 = p_21;
                    param_224 = _e695;
                    let _e696 = time_3;
                    param_225 = _e696;
                    let _e697 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_223), (&param_224), (&param_225));
                    density_4 = _e697;
                    let _e698 = density_4;
                    if (_e698 <= 0f) {
                        continue;
                    }
                    let _e700 = v_5;
                    let _e706 = unnamed_1.fogData[((8i + (5i * _e700)) + 1i)];
                    material = _e706;
                    let _e707 = density_4;
                    let _e708 = extinction;
                    extinction = (_e708 + _e707);
                    let _e710 = material;
                    let _e712 = density_4;
                    let _e714 = smoke;
                    smoke = (_e714 + (_e710.xyz * _e712));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e716 = v_5;
                    v_5 = (_e716 + 1i);
                }
            }
            let _e718 = extinction;
            if (_e718 <= 0.0000001f) {
                continue;
            }
            let _e720 = sunlit;
            if _e720 {
                let _e721 = p_21;
                param_226 = _e721;
                let _e722 = sunShadow_u0028_vf3_u003b((&param_226));
                local_60 = _e722;
            } else {
                local_60 = 0f;
            }
            let _e723 = local_60;
            sun_2 = _e723;
            let _e724 = sun_2;
            if (_e724 > 0f) {
                let _e726 = p_21;
                param_227 = _e726;
                let _e727 = smokeSun_u0028_vf3_u003b((&param_227));
                let _e728 = sun_2;
                sun_2 = (_e728 * _e727);
            }
            let _e730 = clouds_2;
            let _e731 = sun_2;
            if (_e730 && (_e731 > 0f)) {
                let _e734 = p_21;
                param_228 = _e734;
                let _e735 = (*l_4);
                param_229 = _e735;
                let _e737 = unnamed.cloudLayer;
                param_230 = _e737;
                let _e739 = unnamed.cloudMap;
                param_231 = _e739;
                let _e740 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_228), (&param_229), (&param_230), (&param_231));
                let _e741 = sun_2;
                sun_2 = (_e741 * _e740);
            }
            let _e743 = sunPhase;
            let _e744 = sun_2;
            let _e748 = unnamed_1.fogData[48i];
            let _e753 = unnamed_1.fogData[5i];
            light_3 = ((_e748.xyz * (_e743 * _e744)) + _e753.xyz);
            let _e758 = unnamed_1.fogData[2i];
            let _e760 = fog_1;
            let _e762 = smoke;
            let _e764 = light_3;
            source_2 = (((_e758.xyz * _e760) + _e762) * _e764);
            let _e766 = lamps;
            phi_5992_ = _e766;
            if _e766 {
                let _e767 = smoke;
                phi_5992_ = any((_e767 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e771 = phi_5992_;
            if _e771 {
                let _e772 = smoke;
                let _e776 = unnamed_1.fogData[4i][1u];
                let _e778 = p_21;
                param_232 = _e778;
                let _e779 = t_7;
                param_233 = _e779;
                let _e780 = (*tile_4);
                param_234 = _e780;
                let _e781 = (*ray_15);
                param_235 = _e781;
                let _e782 = g_6;
                param_236 = _e782;
                let _e783 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_232), (&param_233), (&param_234), (&param_235), (&param_236));
                let _e785 = source_2;
                source_2 = (_e785 + ((_e772 * _e776) * _e783));
            }
            let _e787 = extinction;
            let _e789 = dt_1;
            fade = exp((-(_e787) * _e789));
            let _e792 = (*transmittance);
            let _e793 = source_2;
            let _e795 = fade;
            let _e798 = extinction;
            let _e801 = (*scattered_1);
            (*scattered_1) = (_e801 + (((_e793 * _e792) * (1f - _e795)) / vec3(_e798)));
            let _e803 = fade;
            let _e804 = (*transmittance);
            (*transmittance) = (_e804 * _e803);
            let _e806 = extinction;
            let _e807 = base;
            let _e809 = dt_1;
            let _e811 = thicker_1;
            thicker_1 = (_e811 + ((_e806 - _e807) * _e809));
            let _e813 = t_7;
            let _e814 = dt_1;
            passed = vec4((_e813 + (0.5f * _e814)));
            let _e818 = early_1;
            let _e819 = thicker_1;
            let _e821 = (*limit_5);
            let _e823 = passed;
            early_1 = select(_e818, vec4(_e819), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e821) >= _e823));
            let _e826 = late_1;
            let _e827 = thicker_1;
            let _e829 = (*limit_5);
            let _e831 = passed;
            late_1 = select(_e826, vec4(_e827), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e829) >= _e831));
            continue;
        } else {
            break;
        }
        continuing {
            let _e834 = k_6;
            k_6 = (_e834 + 1i);
        }
    }
    let _e836 = halos;
    if _e836 {
        let _e837 = (*eye_8);
        param_237 = _e837;
        let _e838 = (*ray_15);
        param_238 = _e838;
        let _e839 = (*limit_5);
        param_239 = _e839;
        let _e840 = (*offset_3);
        param_240 = _e840;
        let _e841 = (*tile_4);
        param_241 = _e841;
        let _e842 = rainHaze_1;
        param_242 = _e842;
        let _e843 = snowHaze_1;
        param_243 = _e843;
        let _e844 = cover_3;
        param_244 = _e844;
        let _e845 = early_1;
        param_245 = _e845;
        let _e846 = late_1;
        param_246 = _e846;
        let _e847 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246));
        let _e848 = (*scattered_1);
        (*scattered_1) = (_e848 + _e847);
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
    var phi_6235_: bool;
    var phi_6252_: bool;

    let _e262 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e262);
    v_6 = 0i;
    loop {
        let _e264 = v_6;
        if (_e264 < 8i) {
            let _e266 = v_6;
            let _e267 = volumes_2;
            if (_e266 >= _e267) {
                break;
            }
            let _e269 = v_6;
            let _e276 = unnamed_1.fogData[((8i + (5i * _e269)) + 4i)][0u];
            if (_e276 <= 0f) {
                continue;
            }
            let _e278 = v_6;
            param_247 = _e278;
            let _e279 = (*eye_9);
            param_248 = _e279;
            let _e280 = (*ray_16);
            param_249 = _e280;
            let _e281 = (*limit_6);
            param_250 = _e281;
            let _e282 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_247), (&param_248), (&param_249), (&param_250));
            a_13 = _e282;
            let _e283 = v_6;
            param_251 = _e283;
            let _e284 = (*eye_9);
            param_252 = _e284;
            let _e285 = (*other_1);
            param_253 = _e285.xyz;
            let _e288 = (*other_1)[3u];
            param_254 = _e288;
            let _e289 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_251), (&param_252), (&param_253), (&param_254));
            b_8 = _e289;
            let _e291 = a_13[1u];
            let _e293 = a_13[0u];
            let _e294 = (_e291 <= _e293);
            phi_6235_ = _e294;
            if _e294 {
                let _e296 = b_8[1u];
                let _e298 = b_8[0u];
                phi_6235_ = (_e296 <= _e298);
            }
            let _e301 = phi_6235_;
            if _e301 {
                continue;
            }
            let _e303 = a_13[1u];
            let _e305 = a_13[0u];
            let _e306 = (_e303 <= _e305);
            phi_6252_ = _e306;
            if !(_e306) {
                let _e309 = b_8[1u];
                let _e311 = b_8[0u];
                phi_6252_ = (_e309 <= _e311);
            }
            let _e314 = phi_6252_;
            if _e314 {
                return false;
            }
            let _e316 = a_13[0u];
            let _e318 = b_8[0u];
            let _e322 = a_13[1u];
            let _e324 = b_8[1u];
            let _e328 = v_6;
            let _e335 = unnamed_1.fogData[((8i + (5i * _e328)) + 1i)][3u];
            if ((max(abs((_e316 - _e318)), abs((_e322 - _e324))) * _e335) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e338 = v_6;
            v_6 = (_e338 + 1i);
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
    var local_61: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6373_: bool;
    var phi_6495_: bool;

    let _e268 = (*eye_10)[1u];
    let _e270 = (*ray_17)[1u];
    let _e271 = (*near_2);
    let _e275 = (*eye_10)[1u];
    let _e277 = (*ray_17)[1u];
    let _e278 = (*far_2);
    low_4 = min((_e268 + (_e270 * _e271)), (_e275 + (_e277 * _e278)));
    let _e285 = unnamed_1.fogData[2i][3u];
    let _e289 = unnamed_1.fogData[3i][1u];
    let _e291 = low_4;
    let _e295 = unnamed_1.fogData[3i][0u];
    let _e304 = unnamed.weatherData[0i][3u];
    let _e310 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e285 * exp((-(_e289) * max((_e291 - _e295), 0f)))) + (0.012f * _e304)) + (0.03f * _e310));
    let _e316 = unnamed_1.fogData[54i][2u];
    if (_e316 > 0f) {
        k_7 = 0i;
        loop {
            let _e318 = k_7;
            if (_e318 < 3i) {
                let _e320 = (*eye_10);
                let _e321 = (*ray_17);
                let _e322 = (*near_2);
                let _e323 = (*far_2);
                let _e324 = k_7;
                p_22 = (_e320 + (_e321 * mix(_e322, _e323, (0.5f * f32(_e324)))));
                let _e330 = p_22;
                param_255 = _e330.xz;
                let _e332 = mistAt_u0028_vf2_u003b((&param_255));
                here_2 = _e332;
                let _e334 = here_2[1u];
                let _e335 = (_e334 > 0f);
                phi_6373_ = _e335;
                if _e335 {
                    let _e337 = p_22[1u];
                    let _e339 = here_2[0u];
                    let _e343 = unnamed_1.fogData[54i][0u];
                    let _e348 = unnamed_1.fogData[54i][3u];
                    let _e352 = unnamed_1.fogData[54i][1u];
                    phi_6373_ = (_e337 < ((_e339 + _e343) + (_e348 * _e352)));
                }
                let _e357 = phi_6373_;
                if _e357 {
                    let _e361 = unnamed_1.fogData[54i][2u];
                    let _e362 = sum_3;
                    sum_3 = (_e362 + _e361);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e364 = k_7;
                k_7 = (_e364 + 1i);
            }
        }
    }
    let _e369 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e369);
    v_7 = 0i;
    loop {
        let _e371 = v_7;
        if (_e371 < 8i) {
            let _e373 = v_7;
            let _e374 = volumes_3;
            if (_e373 >= _e374) {
                break;
            }
            let _e376 = v_7;
            let _e383 = unnamed_1.fogData[((8i + (5i * _e376)) + 4i)][0u];
            if (_e383 > 0f) {
                let _e385 = v_7;
                param_256 = _e385;
                let _e386 = (*eye_10);
                param_257 = _e386;
                let _e387 = (*ray_17);
                param_258 = _e387;
                let _e388 = (*far_2);
                param_259 = _e388;
                let _e389 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259));
                part_4 = _e389;
                let _e391 = part_4[1u];
                let _e393 = part_4[0u];
                let _e394 = (*near_2);
                if (_e391 > max(_e393, _e394)) {
                    let _e397 = v_7;
                    let _e404 = unnamed_1.fogData[((8i + (5i * _e397)) + 1i)][3u];
                    let _e406 = sum_3;
                    sum_3 = (_e406 + (1.7f * _e404));
                }
                continue;
            }
            let _e408 = v_7;
            let _e414 = unnamed_1.fogData[((8i + (5i * _e408)) + 0i)];
            sphere_1 = _e414;
            let _e415 = sphere_1;
            let _e417 = (*eye_10);
            local_61 = (_e415.xyz - _e417);
            let _e419 = local_61;
            let _e420 = (*ray_17);
            middle_1 = dot(_e419, _e420);
            let _e423 = sphere_1[3u];
            let _e425 = sphere_1[3u];
            r2_3 = (_e423 * _e425);
            let _e427 = r2_3;
            let _e428 = local_61;
            let _e429 = local_61;
            let _e431 = middle_1;
            let _e432 = middle_1;
            inside_5 = (_e427 - (dot(_e428, _e429) - (_e431 * _e432)));
            let _e436 = inside_5;
            if (_e436 <= 0f) {
                continue;
            }
            let _e438 = inside_5;
            reach_2 = sqrt(_e438);
            let _e440 = inside_5;
            let _e441 = r2_3;
            depth_4 = (_e440 / _e441);
            let _e443 = middle_1;
            let _e444 = reach_2;
            let _e446 = (*far_2);
            let _e447 = ((_e443 - _e444) < _e446);
            phi_6495_ = _e447;
            if _e447 {
                let _e448 = middle_1;
                let _e449 = reach_2;
                let _e451 = (*near_2);
                phi_6495_ = ((_e448 + _e449) > _e451);
            }
            let _e454 = phi_6495_;
            if _e454 {
                let _e455 = depth_4;
                let _e457 = depth_4;
                let _e459 = v_7;
                let _e466 = unnamed_1.fogData[((8i + (5i * _e459)) + 1i)][3u];
                let _e468 = sum_3;
                sum_3 = (_e468 + (((1.7f * _e455) * _e457) * _e466));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e470 = v_7;
            v_7 = (_e470 + 1i);
        }
    }
    let _e472 = sum_3;
    return _e472;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e246 = (*position_1);
    let _e247 = (*size_7);
    ndc = (((_e246 / vec2<f32>(_e247)) * 2f) - vec2(1f));
    let _e254 = ndc[1u];
    ndc[1u] = -(_e254);
    let _e257 = ndc;
    return _e257;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_260: vec2<f32>;
    var param_261: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_62: vec4<f32>;

    let _e252 = (*at_12);
    texel_5 = (vec2(2i) * _e252);
    let _e257 = unnamed_1.fogMatrices[0i];
    let _e258 = texel_5;
    param_260 = (vec2<f32>(_e258) + vec2(1f));
    let _e262 = (*size_8);
    param_261 = _e262;
    let _e263 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_260), (&param_261));
    let _e264 = texel_5;
    let _e265 = textureLoad(sceneDepthTexture, _e264, 0i);
    hit = (_e257 * vec4<f32>(_e263.x, _e263.y, _e265.x, 1f));
    let _e271 = hit;
    let _e274 = hit[3u];
    let _e279 = unnamed_1.fogData[0i];
    path = ((_e271.xyz / vec3(_e274)) - _e279.xyz);
    let _e282 = path;
    dist_1 = length(_e282);
    let _e284 = dist_1;
    let _e286 = dist_1;
    if ((_e284 > 0.00001f) && (_e286 < 1000000000000000000000000000000f)) {
        let _e289 = path;
        let _e290 = dist_1;
        let _e292 = (_e289 / vec3(_e290));
        let _e293 = dist_1;
        let _e297 = unnamed_1.fogData[3i][3u];
        local_62 = vec4<f32>(_e292.x, _e292.y, _e292.z, min(_e293, _e297));
    } else {
        local_62 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e303 = local_62;
    return _e303;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e247 = (*f_8);
    g_7 = (1f - _e247);
    let _e249 = (*f_8);
    let _e250 = (*f_8);
    f2_ = (_e249 * _e250);
    let _e252 = g_7;
    let _e253 = g_7;
    g2_ = (_e252 * _e253);
    let _e255 = g2_;
    let _e256 = g_7;
    let _e258 = f2_;
    let _e260 = (*f_8);
    let _e264 = g2_;
    let _e266 = g_7;
    let _e270 = f2_;
    let _e271 = (*f_8);
    return (vec4<f32>((_e255 * _e256), (4f - ((3f * _e258) * (2f - _e260))), (4f - ((3f * _e264) * (2f - _e266))), (_e270 * _e271)) / vec4(6f));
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
    var phi_6672_: bool;
    var phi_6725_: bool;

    let _e274 = (*size_9);
    last_2 = ((_e274 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e280 = (*texel_6);
    first_6 = (((_e280 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e288 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e288 & vec2(1i))) * 0.5f));
    let _e296 = f_9[0u];
    param_262 = _e296;
    let _e297 = spline_u0028_f1_u003b((&param_262));
    across_3 = _e297;
    let _e299 = f_9[1u];
    param_263 = _e299;
    let _e300 = spline_u0028_f1_u003b((&param_263));
    down = _e300;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e301 = (*limit_7);
    near_3 = _e301;
    let _e302 = (*limit_7);
    far_3 = _e302;
    i_9 = 0i;
    loop {
        let _e303 = i_9;
        if (_e303 < 16i) {
            let _e305 = i_9;
            let _e306 = first_6;
            let _e307 = i_9;
            let _e309 = i_9;
            let _e314 = last_2;
            param_264 = clamp((_e306 + vec2<i32>((_e307 & 3i), (_e309 >> u32(2i)))), vec2<i32>(0i, 0i), _e314);
            let _e316 = (*size_9);
            param_265 = _e316;
            let _e317 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_264), (&param_265));
            ends[_e305] = _e317.w;
            let _e320 = near_3;
            let _e321 = i_9;
            let _e323 = ends[_e321];
            near_3 = min(_e320, _e323);
            let _e325 = far_3;
            let _e326 = i_9;
            let _e328 = ends[_e326];
            far_3 = max(_e325, _e328);
            let _e330 = i_9;
            let _e333 = across_3[(_e330 & 3i)];
            let _e334 = i_9;
            let _e338 = down[(_e334 >> u32(2i))];
            let _e340 = i_9;
            let _e342 = ends[_e340];
            let _e344 = mean_1;
            mean_1 = (_e344 + ((_e333 * _e338) * _e342));
            continue;
        } else {
            break;
        }
        continuing {
            let _e346 = i_9;
            i_9 = (_e346 + 1i);
        }
    }
    let _e348 = (*eye_11);
    param_266 = _e348;
    let _e349 = (*ray_18);
    param_267 = _e349;
    let _e350 = near_3;
    param_268 = _e350;
    let _e351 = far_3;
    param_269 = _e351;
    let _e352 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_266), (&param_267), (&param_268), (&param_269));
    density_5 = _e352;
    let _e353 = far_3;
    let _e354 = near_3;
    let _e356 = density_5;
    let _e358 = (((_e353 - _e354) * _e356) < 0.25f);
    phi_6672_ = _e358;
    if _e358 {
        let _e359 = mean_1;
        let _e360 = (*limit_7);
        let _e363 = density_5;
        phi_6672_ = ((abs((_e359 - _e360)) * _e363) < 0.02f);
    }
    let _e367 = phi_6672_;
    whole_1 = _e367;
    i_10 = 0i;
    loop {
        let _e368 = i_10;
        if (_e368 < 16i) {
            let _e370 = i_10;
            let _e373 = across_3[(_e370 & 3i)];
            let _e374 = i_10;
            let _e378 = down[(_e374 >> u32(2i))];
            weight = (_e373 * _e378);
            let _e380 = first_6;
            let _e381 = i_10;
            let _e383 = i_10;
            let _e388 = last_2;
            let _e390 = textureLoad(marchedTexture, clamp((_e380 + vec2<i32>((_e381 & 3i), (_e383 >> u32(2i)))), vec2<i32>(0i, 0i), _e388), 0i);
            marchedFog = _e390;
            let _e391 = whole_1;
            let _e392 = !(_e391);
            phi_6725_ = _e392;
            if _e392 {
                let _e393 = i_10;
                let _e395 = ends[_e393];
                let _e396 = (*limit_7);
                let _e399 = density_5;
                let _e402 = marchedFog[3u];
                phi_6725_ = (((abs((_e395 - _e396)) * _e399) * _e402) > 0.035f);
            }
            let _e406 = phi_6725_;
            if _e406 {
                continue;
            }
            let _e407 = weight;
            let _e408 = marchedFog;
            let _e410 = sum_4;
            sum_4 = (_e410 + (_e408 * _e407));
            let _e412 = weight;
            let _e413 = total_1;
            total_1 = (_e413 + _e412);
            continue;
        } else {
            break;
        }
        continuing {
            let _e415 = i_10;
            i_10 = (_e415 + 1i);
        }
    }
    let _e417 = sum_4;
    let _e418 = total_1;
    (*fog_2) = (_e417 / vec4(max(_e418, 0.00001f)));
    let _e422 = total_1;
    return (_e422 > 0.15f);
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
    var phi_6767_: bool;
    var phi_6927_: bool;

    let _e302 = unnamed_1.fogData[5i][3u];
    let _e303 = (_e302 <= 0f);
    phi_6767_ = _e303;
    if _e303 {
        let _e304 = (*texel_7);
        param_270 = _e304;
        let _e305 = (*size_10);
        param_271 = _e305;
        let _e306 = (*eye_12);
        param_272 = _e306;
        let _e307 = (*ray_19);
        param_273 = _e307;
        let _e308 = (*limit_8);
        param_274 = _e308;
        let _e309 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275));
        let _e310 = param_275;
        (*fog_3) = _e310;
        phi_6767_ = _e309;
    }
    let _e312 = phi_6767_;
    if _e312 {
        return true;
    }
    let _e313 = (*size_10);
    last_3 = ((_e313 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e319 = (*texel_7);
    first_7 = ((_e319 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e325 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e325 & vec2(1i))) * 0.5f));
    let _e333 = f_10[0u];
    let _e336 = f_10[1u];
    let _e340 = f_10[0u];
    let _e342 = f_10[1u];
    let _e346 = f_10[0u];
    let _e349 = f_10[1u];
    let _e352 = f_10[0u];
    let _e354 = f_10[1u];
    weights = vec4<f32>(((1f - _e333) * (1f - _e336)), (_e340 * (1f - _e342)), ((1f - _e346) * _e349), (_e352 * _e354));
    let _e357 = first_7;
    let _e360 = last_3;
    across_4 = min((_e357 + vec2(1i)), _e360);
    let _e362 = first_7;
    first_7 = max(_e362, vec2<i32>(0i, 0i));
    let _e365 = across_4[0u];
    let _e367 = first_7[1u];
    right = vec2<i32>(_e365, _e367);
    let _e370 = first_7[0u];
    let _e372 = across_4[1u];
    below_2 = vec2<i32>(_e370, _e372);
    let _e374 = first_7;
    param_276 = _e374;
    let _e375 = (*size_10);
    param_277 = _e375;
    let _e376 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_276), (&param_277));
    a_14 = _e376;
    let _e377 = right;
    param_278 = _e377;
    let _e378 = (*size_10);
    param_279 = _e378;
    let _e379 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_278), (&param_279));
    b_9 = _e379;
    let _e380 = below_2;
    param_280 = _e380;
    let _e381 = (*size_10);
    param_281 = _e381;
    let _e382 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_280), (&param_281));
    c_9 = _e382;
    let _e383 = across_4;
    param_282 = _e383;
    let _e384 = (*size_10);
    param_283 = _e384;
    let _e385 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_282), (&param_283));
    d_4 = _e385;
    let _e387 = a_14[3u];
    let _e389 = b_9[3u];
    let _e391 = c_9[3u];
    let _e393 = d_4[3u];
    ends_1 = vec4<f32>(_e387, _e389, _e391, _e393);
    let _e395 = (*limit_8);
    let _e397 = ends_1[0u];
    let _e399 = ends_1[1u];
    let _e402 = ends_1[2u];
    let _e404 = ends_1[3u];
    near_4 = min(_e395, min(min(_e397, _e399), min(_e402, _e404)));
    let _e408 = (*limit_8);
    let _e410 = ends_1[0u];
    let _e412 = ends_1[1u];
    let _e415 = ends_1[2u];
    let _e417 = ends_1[3u];
    far_4 = max(_e408, max(max(_e410, _e412), max(_e415, _e417)));
    let _e421 = (*eye_12);
    param_284 = _e421;
    let _e422 = (*ray_19);
    param_285 = _e422;
    let _e423 = near_4;
    param_286 = _e423;
    let _e424 = far_4;
    param_287 = _e424;
    let _e425 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_284), (&param_285), (&param_286), (&param_287));
    density_6 = _e425;
    let _e426 = far_4;
    let _e427 = near_4;
    let _e429 = density_6;
    let _e431 = (((_e426 - _e427) * _e429) > 0.25f);
    phi_6927_ = _e431;
    if !(_e431) {
        let _e433 = weights;
        let _e434 = ends_1;
        let _e436 = (*limit_8);
        let _e439 = density_6;
        phi_6927_ = ((abs((dot(_e433, _e434) - _e436)) * _e439) > 0.02f);
    }
    let _e443 = phi_6927_;
    if _e443 {
        let _e444 = ends_1;
        let _e445 = (*limit_8);
        let _e449 = density_6;
        let _e453 = weights;
        weights = (_e453 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e444 - vec4(_e445))) * _e449) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e458 = unnamed_1.fogData[5i][3u];
    if (_e458 > 0f) {
        let _e460 = (*eye_12);
        param_288 = _e460;
        let _e461 = (*ray_19);
        param_289 = _e461;
        let _e462 = (*limit_8);
        param_290 = _e462;
        let _e463 = a_14;
        param_291 = _e463;
        let _e464 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_288), (&param_289), (&param_290), (&param_291));
        let _e466 = (*eye_12);
        param_292 = _e466;
        let _e467 = (*ray_19);
        param_293 = _e467;
        let _e468 = (*limit_8);
        param_294 = _e468;
        let _e469 = b_9;
        param_295 = _e469;
        let _e470 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_292), (&param_293), (&param_294), (&param_295));
        let _e472 = (*eye_12);
        param_296 = _e472;
        let _e473 = (*ray_19);
        param_297 = _e473;
        let _e474 = (*limit_8);
        param_298 = _e474;
        let _e475 = c_9;
        param_299 = _e475;
        let _e476 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_296), (&param_297), (&param_298), (&param_299));
        let _e478 = (*eye_12);
        param_300 = _e478;
        let _e479 = (*ray_19);
        param_301 = _e479;
        let _e480 = (*limit_8);
        param_302 = _e480;
        let _e481 = d_4;
        param_303 = _e481;
        let _e482 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_300), (&param_301), (&param_302), (&param_303));
        let _e485 = weights;
        weights = (_e485 * vec4<f32>(select(0f, 1f, _e464), select(0f, 1f, _e470), select(0f, 1f, _e476), select(0f, 1f, _e482)));
    }
    let _e487 = weights;
    sum_5 = dot(_e487, vec4<f32>(1f, 1f, 1f, 1f));
    let _e489 = sum_5;
    if (_e489 <= 0f) {
        return false;
    }
    let _e492 = weights[0u];
    let _e493 = first_7;
    let _e494 = textureLoad(marchedTexture, _e493, 0i);
    let _e497 = weights[1u];
    let _e498 = right;
    let _e499 = textureLoad(marchedTexture, _e498, 0i);
    let _e503 = weights[2u];
    let _e504 = below_2;
    let _e505 = textureLoad(marchedTexture, _e504, 0i);
    let _e509 = weights[3u];
    let _e510 = across_4;
    let _e511 = textureLoad(marchedTexture, _e510, 0i);
    let _e514 = sum_5;
    (*fog_3) = (((((_e494 * _e492) + (_e499 * _e497)) + (_e505 * _e503)) + (_e511 * _e509)) / vec4(_e514));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e244 = (*p_23);
    return fract((52.982918f * fract(dot(_e244, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_63: vec3<f32>;

    let _e247 = (*v_8);
    let _e248 = (*v_8);
    length2_ = dot(_e247, _e248);
    let _e250 = length2_;
    if (_e250 > 0.00000000000000000001f) {
        let _e252 = (*v_8);
        let _e253 = length2_;
        local_63 = (_e252 * inverseSqrt(_e253));
    } else {
        let _e256 = (*fallback);
        local_63 = _e256;
    }
    let _e257 = local_63;
    return _e257;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_64: vec2<i32>;
    var position_2: vec2<f32>;
    var local_65: vec2<f32>;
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
    var phi_7316_: bool;
    var phi_7401_: bool;
    var phi_7422_: bool;
    var phi_7508_: bool;
    var phi_7624_: bool;
    var phi_7625_: bool;

    let _e342 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e342);
    let _e347 = unnamed_1.fogData[52i][3u];
    if (i32(_e347) == 1i) {
        let _e350 = gl_FragCoord_1;
        local_64 = (vec2(2i) * vec2<i32>(_e350.xy));
    } else {
        let _e355 = gl_FragCoord_1;
        local_64 = vec2<i32>(_e355.xy);
    }
    let _e358 = local_64;
    let _e359 = size_11;
    texel_8 = min(_e358, (_e359 - vec2(1i)));
    let _e366 = unnamed_1.fogData[52i][3u];
    if (i32(_e366) == 1i) {
        let _e369 = texel_8;
        local_65 = (vec2<f32>(_e369) + vec2(1f));
    } else {
        let _e373 = gl_FragCoord_1;
        local_65 = _e373.xy;
    }
    let _e375 = local_65;
    position_2 = _e375;
    let _e376 = position_2;
    param_304 = _e376;
    let _e377 = size_11;
    param_305 = _e377;
    let _e378 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_304), (&param_305));
    ndc_1 = _e378;
    let _e379 = texel_8;
    let _e380 = textureLoad(sceneDepthTexture, _e379, 0i);
    d_5 = _e380.x;
    let _e382 = d_5;
    sky_1 = (_e382 <= 0f);
    let _e386 = unnamed_1.fogMatrices[0i];
    let _e387 = ndc_1;
    let _e388 = d_5;
    hit_1 = (_e386 * vec4<f32>(_e387.x, _e387.y, _e388, 1f));
    let _e395 = unnamed_1.fogData[0i];
    eye_13 = _e395.xyz;
    let _e399 = unnamed_1.fogData[1i];
    param_306 = _e399.xyz;
    param_307 = vec3<f32>(0f, 0f, 0f);
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
    l_5 = _e401;
    let _e402 = l_5;
    let _e403 = l_5;
    if (dot(_e402, _e403) > 0f) {
        let _e409 = unnamed_1.fogData[4i][0u];
        local_66 = _e409;
    } else {
        local_66 = 0f;
    }
    let _e410 = local_66;
    sunScale = _e410;
    let _e411 = hit_1;
    let _e414 = hit_1[3u];
    let _e417 = eye_13;
    path_1 = ((_e411.xyz / vec3(_e414)) - _e417);
    let _e419 = path_1;
    dist_2 = length(_e419);
    let _e421 = dist_2;
    let _e423 = !((_e421 > 0.00001f));
    phi_7316_ = _e423;
    if !(_e423) {
        let _e425 = dist_2;
        phi_7316_ = !((_e425 < 1000000000000000000000000000000f));
    }
    let _e429 = phi_7316_;
    if _e429 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e430 = path_1;
    let _e431 = dist_2;
    ray_20 = (_e430 / vec3(_e431));
    let _e437 = unnamed_1.fogData[0i][3u];
    time_4 = _e437;
    let _e438 = dist_2;
    let _e442 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e438, _e442);
    let _e447 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e447), 1i);
    let _e450 = gl_FragCoord_1;
    rows_1 = _e450.xy;
    let _e455 = unnamed_1.fogData[52i][3u];
    if (i32(_e455) == 1i) {
        let _e459 = size_11[1u];
        local_67 = ((_e459 + 1i) / 2i);
    } else {
        let _e463 = size_11[1u];
        local_67 = _e463;
    }
    let _e464 = local_67;
    let _e467 = rows_1[1u];
    rows_1[1u] = (f32(_e464) - _e467);
    let _e470 = rows_1;
    param_308 = _e470;
    let _e471 = dither_u0028_vf2_u003b((&param_308));
    let _e475 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e471 + fract(_e475)));
    let _e481 = unnamed.localLights[1i];
    grid_2 = _e481;
    let _e482 = ndc_1;
    let _e486 = grid_2;
    let _e490 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e482 * 0.5f) + vec2(0.5f)) * _e486.xy)), vec2<f32>(0f, 0f), max((_e490.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e500 = unnamed_1.fogData[6i][1u];
    let _e501 = (_e500 > 0f);
    phi_7401_ = _e501;
    if _e501 {
        let _e505 = unnamed_1.fogData[7i][3u];
        phi_7401_ = (_e505 > 0f);
    }
    let _e508 = phi_7401_;
    clouds_3 = _e508;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e512 = unnamed_1.fogData[52i][3u];
    let _e514 = (i32(_e512) == 2i);
    phi_7422_ = _e514;
    if _e514 {
        let _e515 = texel_8;
        param_309 = _e515;
        let _e516 = size_11;
        param_310 = _e516;
        let _e517 = eye_13;
        param_311 = _e517;
        let _e518 = ray_20;
        param_312 = _e518;
        let _e519 = limit_9;
        param_313 = _e519;
        let _e520 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314));
        let _e521 = param_314;
        blended = _e521;
        phi_7422_ = _e520;
    }
    let _e523 = phi_7422_;
    if _e523 {
        let _e524 = blended;
        scattered_2 = _e524.xyz;
        let _e527 = blended[3u];
        transmittance_1 = _e527;
    } else {
        let _e528 = eye_13;
        param_315 = _e528;
        let _e529 = ray_20;
        param_316 = _e529;
        let _e530 = l_5;
        param_317 = _e530;
        let _e531 = limit_9;
        param_318 = _e531;
        let _e532 = steps_2;
        param_319 = _e532;
        let _e533 = offset_4;
        param_320 = _e533;
        let _e534 = tile_5;
        param_321 = _e534;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323));
        let _e535 = param_322;
        scattered_2 = _e535;
        let _e536 = param_323;
        transmittance_1 = _e536;
    }
    let _e540 = unnamed_1.fogData[52i][3u];
    if (i32(_e540) == 1i) {
        let _e543 = scattered_2;
        let _e546 = clamp(_e543, vec3(0f), vec3(65504f));
        let _e547 = transmittance_1;
        pixel = vec4<f32>(_e546.x, _e546.y, _e546.z, _e547);
        return;
    }
    let _e552 = transmittance_1;
    clearing_1 = _e552;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e553 = dist_2;
    smokeAt = _e553;
    let _e557 = unnamed_1.fogData[48i][3u];
    if (i32(_e557) > 0i) {
        let _e560 = texel_8;
        let _e561 = textureLoad(resolvedSmokeTexture, _e560, 0i);
        smoke_1 = _e561;
        let _e563 = smoke_1[3u];
        smoke_1[3u] = clamp(_e563, 0f, 1f);
        let _e566 = scattered_2;
        let _e567 = transmittance_1;
        air = vec4<f32>(_e566.x, _e566.y, _e566.z, _e567);
        let _e573 = smoke_1[3u];
        let _e574 = (_e573 > 0f);
        phi_7508_ = _e574;
        if !(_e574) {
            let _e576 = smoke_1;
            phi_7508_ = any((_e576.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e581 = phi_7508_;
        if _e581 {
            let _e582 = texel_8;
            let _e583 = textureLoad(accumulationLayerTexture, _e582, 0i);
            layered = _e583;
            let _e587 = unnamed_1.fogData[48i][3u];
            let _e592 = layered[((i32(_e587) - 1i) / 4i)];
            weight_1 = _e592;
            let _e593 = weight_1;
            if (_e593 > 0.0001f) {
                let _e598 = unnamed_1.fogData[48i][3u];
                let _e603 = layered[((i32(_e598) - 1i) & 3i)];
                let _e604 = weight_1;
                let _e606 = dist_2;
                smokeAt = clamp((_e603 / _e604), 0.001f, _e606);
            }
            let _e608 = smokeAt;
            let _e609 = limit_9;
            if (_e608 < _e609) {
                let _e611 = steps_2;
                let _e614 = eye_13;
                param_324 = _e614;
                let _e615 = ray_20;
                param_325 = _e615;
                let _e616 = l_5;
                param_326 = _e616;
                let _e617 = smokeAt;
                param_327 = _e617;
                param_328 = clamp((_e611 / 3i), 1i, 16i);
                let _e618 = offset_4;
                param_329 = _e618;
                let _e619 = tile_5;
                param_330 = _e619;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                let _e620 = param_331;
                air[0u] = _e620.x;
                air[1u] = _e620.y;
                air[2u] = _e620.z;
                let _e627 = param_332;
                air[3u] = _e627;
            }
        }
    }
    let _e632 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e632 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e634 = layer_5;
    if _e634 {
        let _e635 = eye_13;
        param_333 = _e635;
        let _e636 = ray_20;
        param_334 = _e636;
        let _e637 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_333), (&param_334));
        span_6 = _e637;
        let _e638 = sky_1;
        if !(_e638) {
            let _e641 = span_6[1u];
            let _e642 = dist_2;
            span_6[1u] = min(_e641, _e642);
        }
        let _e646 = span_6[1u];
        let _e648 = span_6[0u];
        if (_e646 > _e648) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e653 = unnamed_1.fogData[49i][3u];
            let _e654 = (_e653 > 0.5f);
            phi_7625_ = _e654;
            if _e654 {
                let _e655 = sky_1;
                phi_7624_ = _e655;
                if !(_e655) {
                    let _e657 = dist_2;
                    let _e659 = span_6[1u];
                    phi_7624_ = (_e657 > _e659);
                }
                let _e662 = phi_7624_;
                phi_7625_ = _e662;
            }
            let _e664 = phi_7625_;
            if _e664 {
                let _e665 = gl_FragCoord_1;
                let _e667 = size_11;
                param_335 = (_e665.xy / vec2<f32>(_e667));
                let _e670 = cloudPicture_u0028_vf2_u003b((&param_335));
                cloud = _e670;
            }
            let _e672 = cloud[3u];
            if (_e672 < 0f) {
                let _e674 = eye_13;
                param_336 = _e674;
                let _e675 = ray_20;
                param_337 = _e675;
                let _e676 = span_6;
                param_338 = _e676;
                let _e677 = offset_4;
                param_339 = _e677;
                let _e678 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_336), (&param_337), (&param_338), (&param_339));
                cloud = _e678;
            }
            let _e679 = transmittance_1;
            let _e680 = cloud;
            let _e683 = scattered_2;
            scattered_2 = (_e683 + (_e680.xyz * _e679));
            let _e686 = cloud[3u];
            let _e687 = transmittance_1;
            transmittance_1 = (_e687 * _e686);
            let _e689 = smokeAt;
            let _e691 = span_6[1u];
            if (_e689 > _e691) {
                let _e693 = air;
                let _e696 = air[3u];
                let _e697 = cloud;
                let _e700 = (_e693.xyz + (_e697.xyz * _e696));
                let _e702 = air[3u];
                let _e704 = cloud[3u];
                air = vec4<f32>(_e700.x, _e700.y, _e700.z, (_e702 * _e704));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e713 = unnamed.weatherData[21i][0u];
    let _e717 = unnamed.weatherData[21i][1u];
    if ((_e713 + _e717) > 0f) {
        let _e723 = unnamed_1.fogMatrices[0i][0];
        let _e728 = size_11[0u];
        let _e731 = hit_1[3u];
        let _e733 = dist_2;
        pixelAngle_1 = ((2f * length(_e723.xyz)) / (f32(_e728) * max((abs(_e731) * _e733), 0.00000000000000000001f)));
        let _e738 = eye_13;
        param_340 = _e738;
        let _e739 = ray_20;
        param_341 = _e739;
        let _e740 = dist_2;
        param_342 = _e740;
        let _e741 = time_4;
        param_343 = _e741;
        let _e742 = l_5;
        param_344 = _e742;
        let _e743 = tile_5;
        param_345 = _e743;
        let _e744 = clouds_3;
        param_346 = _e744;
        let _e745 = clearing_1;
        param_347 = _e745;
        let _e746 = limit_9;
        param_348 = _e746;
        let _e747 = pixelAngle_1;
        param_349 = _e747;
        let _e748 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
        let _e749 = param_350;
        glow_3 = _e749;
        flakes = _e748;
        let _e750 = scattered_2;
        let _e752 = flakes[3u];
        let _e755 = flakes;
        scattered_2 = ((_e750 * (1f - _e752)) + _e755.xyz);
        let _e759 = flakes[3u];
        let _e761 = transmittance_1;
        transmittance_1 = (_e761 * (1f - _e759));
        let _e763 = air;
        let _e766 = flakes[3u];
        let _e769 = flakes;
        let _e771 = ((_e763.xyz * (1f - _e766)) + _e769.xyz);
        let _e773 = air[3u];
        let _e775 = flakes[3u];
        air = vec4<f32>(_e771.x, _e771.y, _e771.z, (_e773 * (1f - _e775)));
        let _e785 = unnamed_1.fogData[1i][3u];
        let _e786 = glow_3;
        glow_3 = (_e786 * _e785);
    }
    let _e788 = scattered_2;
    let _e792 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e788 * _e792);
    let _e794 = air;
    let _e799 = unnamed_1.fogData[1i][3u];
    nearer = (_e794.xyz * _e799);
    let _e802 = smoke_1[3u];
    open_2 = (1f - _e802);
    let _e807 = unnamed_1.fogData[4i][3u];
    if (_e807 > 0.5f) {
        let _e809 = radiance_1;
        let _e810 = open_2;
        let _e812 = nearer;
        let _e814 = smoke_1[3u];
        let _e817 = smoke_1;
        let _e820 = air[3u];
        let _e823 = glow_3;
        let _e827 = clamp(((((_e809 * _e810) + (_e812 * _e814)) + (_e817.xyz * _e820)) + _e823), vec3(0f), vec3(65504f));
        let _e828 = transmittance_1;
        let _e829 = open_2;
        pixel = vec4<f32>(_e827.x, _e827.y, _e827.z, (_e828 * _e829));
        return;
    }
    let _e835 = transmittance_1;
    coverage_1 = (1f - _e835);
    let _e837 = radiance_1;
    param_351 = _e837;
    let _e838 = coverage_1;
    param_352 = _e838;
    let _e839 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_351), (&param_352));
    display = _e839;
    let _e840 = display;
    let _e841 = offset_4;
    let _e844 = coverage_1;
    display = max((_e840 + vec3((((_e841 - 0.5f) / 255f) * _e844))), vec3(0f));
    let _e853 = unnamed_1.fogData[48i][3u];
    if (i32(_e853) > 0i) {
        let _e856 = display;
        let _e857 = open_2;
        let _e860 = air[3u];
        let _e862 = nearer;
        param_353 = _e862;
        param_354 = (1f - _e860);
        let _e863 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_353), (&param_354));
        let _e865 = smoke_1[3u];
        let _e868 = smoke_1;
        let _e871 = air[3u];
        display = (((_e856 * _e857) + (_e863 * _e865)) + (_e868.xyz * _e871));
    }
    let _e874 = glow_3;
    param_355 = _e874;
    let _e875 = linearToSrgb_u0028_vf3_u003b((&param_355));
    added = (_e875 * 0.5f);
    let _e878 = added[0u];
    let _e880 = added[1u];
    let _e882 = added[2u];
    veil = min(_e878, min(_e880, _e882));
    let _e885 = display;
    let _e886 = veil;
    let _e889 = added;
    let _e890 = ((_e885 * (1f - _e886)) + _e889);
    let _e891 = transmittance_1;
    let _e892 = open_2;
    let _e894 = veil;
    pixel = vec4<f32>(_e890.x, _e890.y, _e890.z, ((_e891 * _e892) * (1f - _e894)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
