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
    let _e240 = (*c);
    (*c) = clamp(_e240, vec3(0f), vec3(1f));
    let _e244 = (*c);
    let _e249 = (*c);
    let _e251 = (*c);
    return select(((pow(_e244, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e249 * 12.92f), (_e251 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e243 = (*coverage);
    if (_e243 > 0.00001f) {
        let _e245 = (*radiance);
        let _e246 = (*coverage);
        param = (_e245 / vec3(_e246));
        let _e249 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e250 = (*coverage);
        local = (_e249 * _e250);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e252 = local;
    return _e252;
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
    var phi_410_: bool;
    var phi_418_: bool;

    let _e254 = (*layer)[1u];
    let _e255 = (_e254 <= 0f);
    phi_410_ = _e255;
    if !(_e255) {
        let _e258 = (*map)[3u];
        phi_410_ = (_e258 <= 0f);
    }
    let _e261 = phi_410_;
    phi_418_ = _e261;
    if !(_e261) {
        let _e264 = (*l)[1u];
        phi_418_ = (_e264 <= 0.01f);
    }
    let _e267 = phi_418_;
    if _e267 {
        return 1f;
    }
    let _e269 = (*p)[1u];
    let _e271 = (*layer)[0u];
    let _e274 = (*layer)[1u];
    h = max(((_e269 - _e271) / _e274), 0f);
    let _e277 = h;
    if (_e277 >= 1f) {
        return 1f;
    }
    let _e279 = (*p);
    let _e281 = (*l);
    let _e284 = (*layer)[0u];
    let _e286 = (*p)[1u];
    let _e289 = (*l)[1u];
    let _e293 = (*layer);
    let _e297 = (*map)[0u];
    at = ((((_e279.xz + (_e281.xz * ((_e284 - _e286) / _e289))) - _e293.zw) * _e297) - vec2(0.5f));
    let _e301 = at;
    side = abs(((_e301 / vec2(127.5f)) - vec2(1f)));
    let _e308 = side[0u];
    let _e310 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e308, _e310)));
    let _e315 = (*map)[2u];
    light = _e315;
    let _e316 = inside;
    if (_e316 > 0f) {
        let _e318 = at;
        let _e321 = (*map)[1u];
        texel = (vec2<i32>(_e318) + vec2<i32>(i32(_e321), 0i));
        let _e325 = at;
        f = fract(_e325);
        let _e327 = texel;
        let _e328 = textureLoad(localLightDataTexture, _e327, 0i);
        let _e329 = texel;
        let _e331 = textureLoad(localLightDataTexture, (_e329 + vec2<i32>(1i, 0i)), 0i);
        let _e333 = f[0u];
        let _e336 = texel;
        let _e338 = textureLoad(localLightDataTexture, (_e336 + vec2<i32>(0i, 1i)), 0i);
        let _e339 = texel;
        let _e341 = textureLoad(localLightDataTexture, (_e339 + vec2<i32>(1i, 1i)), 0i);
        let _e343 = f[0u];
        let _e347 = f[1u];
        depth = mix(mix(_e328, _e331, vec4(_e333)), mix(_e338, _e341, vec4(_e343)), vec4(_e347));
        let _e350 = h;
        part = i32((4f * _e350));
        let _e353 = light;
        let _e354 = part;
        let _e356 = depth[_e354];
        let _e357 = part;
        if (_e357 < 3i) {
            let _e359 = part;
            let _e362 = depth[(_e359 + 1i)];
            local_1 = _e362;
        } else {
            local_1 = 0f;
        }
        let _e363 = local_1;
        let _e364 = h;
        let _e370 = inside;
        light = mix(_e353, exp(-(mix(_e356, _e363, fract((4f * _e364))))), _e370);
    }
    let _e372 = light;
    let _e374 = (*map)[3u];
    return mix(1f, _e372, _e374);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e248 = (*at_1);
    (*at_1) = clamp(_e248, 0f, 8f);
    let _e250 = (*at_1);
    k = min(i32(_e250), 7i);
    let _e253 = k;
    if (_e253 == 0i) {
        local_2 = 0f;
    } else {
        let _e255 = k;
        if (_e255 <= 4i) {
            let _e257 = k;
            let _e260 = (*smokeNear)[(_e257 - 1i)];
            local_3 = _e260;
        } else {
            let _e261 = k;
            let _e264 = (*smokeFar)[(_e261 - 5i)];
            local_3 = _e264;
        }
        let _e265 = local_3;
        local_2 = _e265;
    }
    let _e266 = local_2;
    before = _e266;
    let _e267 = k;
    if (_e267 < 4i) {
        let _e269 = k;
        let _e271 = (*smokeNear)[_e269];
        local_4 = _e271;
    } else {
        let _e272 = k;
        let _e275 = (*smokeFar)[(_e272 - 4i)];
        local_4 = _e275;
    }
    let _e276 = local_4;
    smokeAfter = _e276;
    let _e277 = before;
    let _e278 = smokeAfter;
    let _e279 = (*at_1);
    let _e280 = k;
    return exp(-(mix(_e277, _e278, (_e279 - f32(_e280)))));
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
    var phi_1483_: bool;
    var phi_1522_: bool;
    var phi_1533_: bool;

    phi_1483_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e261 = unnamed.smokeMap[3i][2u];
        phi_1483_ = (_e261 < 0.5f);
    }
    let _e264 = phi_1483_;
    if _e264 {
        return 1f;
    }
    let _e267 = unnamed.smokeMap[2i];
    let _e268 = (*p_1);
    at_2 = dot(_e267, vec4<f32>(_e268.x, _e268.y, _e268.z, 1f));
    let _e276 = unnamed.smokeMap[0i];
    let _e277 = (*p_1);
    let _e285 = unnamed.smokeMap[1i];
    let _e286 = (*p_1);
    uv = vec2<f32>(dot(_e276, vec4<f32>(_e277.x, _e277.y, _e277.z, 1f)), dot(_e285, vec4<f32>(_e286.x, _e286.y, _e286.z, 1f)));
    let _e293 = at_2;
    let _e294 = (_e293 <= 0f);
    phi_1522_ = _e294;
    if !(_e294) {
        let _e296 = uv;
        phi_1522_ = any((_e296 < vec2<f32>(0f, 0f)));
    }
    let _e300 = phi_1522_;
    phi_1533_ = _e300;
    if !(_e300) {
        let _e302 = uv;
        let _e306 = unnamed.smokeMap[3i][1u];
        phi_1533_ = any((_e302 >= vec2((_e306 - 1f))));
    }
    let _e312 = phi_1533_;
    if _e312 {
        return 1f;
    }
    let _e313 = uv;
    a = vec2<i32>(_e313);
    side_1 = vec2<i32>(2i, 1i);
    let _e318 = unnamed.smokeMap[3i][0u];
    let _e321 = a;
    let _e322 = side_1;
    corner = (vec2<i32>(i32(_e318), 0i) + (_e321 * _e322));
    let _e325 = uv;
    let _e326 = a;
    f_1 = (_e325 - vec2<f32>(_e326));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e329 = n;
        if (_e329 < 4i) {
            let _e331 = n;
            let _e333 = n;
            smokeStep = vec2<i32>((_e331 & 1i), (_e333 >> u32(1i)));
            let _e337 = corner;
            let _e338 = smokeStep;
            let _e339 = side_1;
            texel_1 = (_e337 + (_e338 * _e339));
            let _e343 = smokeStep[0u];
            if (_e343 == 1i) {
                let _e346 = f_1[0u];
                local_5 = _e346;
            } else {
                let _e348 = f_1[0u];
                local_5 = (1f - _e348);
            }
            let _e350 = local_5;
            let _e352 = smokeStep[1u];
            if (_e352 == 1i) {
                let _e355 = f_1[1u];
                local_6 = _e355;
            } else {
                let _e357 = f_1[1u];
                local_6 = (1f - _e357);
            }
            let _e359 = local_6;
            share = (_e350 * _e359);
            let _e361 = share;
            let _e362 = texel_1;
            let _e363 = textureLoad(localLightDataTexture, _e362, 0i);
            let _e365 = smokeNear_1;
            smokeNear_1 = (_e365 + (_e363 * _e361));
            let _e367 = share;
            let _e368 = texel_1;
            let _e370 = textureLoad(localLightDataTexture, (_e368 + vec2<i32>(1i, 0i)), 0i);
            let _e372 = smokeFar_1;
            smokeFar_1 = (_e372 + (_e370 * _e367));
            continue;
        } else {
            break;
        }
        continuing {
            let _e374 = n;
            n = (_e374 + 1i);
        }
    }
    let _e376 = smokeNear_1;
    param_1 = _e376;
    let _e377 = smokeFar_1;
    param_2 = _e377;
    let _e378 = at_2;
    param_3 = _e378;
    let _e379 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e379;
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
    var phi_1237_: bool;
    var phi_1244_: bool;
    var phi_1323_: bool;
    var phi_1330_: bool;

    let _e251 = unnamed.cascadeView[3u];
    count = i32(_e251);
    let _e253 = count;
    if (_e253 == 0i) {
        let _e257 = unnamed_1.fogMatrices[1i];
        let _e258 = (*p_2);
        c_1 = (_e257 * vec4<f32>(_e258.x, _e258.y, _e258.z, 1f));
        let _e264 = c_1;
        let _e267 = c_1[3u];
        q = (_e264.xyz / vec3(_e267));
        let _e270 = q;
        uv_1 = ((_e270.xy * 0.5f) + vec2(0.5f));
        let _e276 = uv_1[1u];
        uv_1[1u] = (1f - _e276);
        let _e279 = uv_1;
        let _e281 = any((_e279 < vec2<f32>(0f, 0f)));
        phi_1237_ = _e281;
        if !(_e281) {
            let _e283 = uv_1;
            phi_1237_ = any((_e283 > vec2<f32>(1f, 1f)));
        }
        let _e287 = phi_1237_;
        phi_1244_ = _e287;
        if !(_e287) {
            let _e290 = q[2u];
            phi_1244_ = (_e290 > 1f);
        }
        let _e293 = phi_1244_;
        if _e293 {
            return 1f;
        }
        let _e295 = q[2u];
        let _e297 = uv_1;
        let _e298 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e297, 0f);
        return step((_e295 - 0.0015f), _e298.x);
    }
    let _e301 = (*p_2);
    let _e304 = unnamed_1.fogData[0i];
    let _e308 = unnamed.cascadeView;
    depth_1 = dot((_e301 - _e304.xyz), _e308.xyz);
    i = 0i;
    loop {
        let _e311 = i;
        if (_e311 < 4i) {
            let _e313 = i;
            let _e314 = count;
            if (_e313 >= _e314) {
                break;
            }
            let _e316 = depth_1;
            let _e317 = i;
            let _e320 = unnamed.cascadeSplits[_e317];
            if (_e316 > _e320) {
                continue;
            }
            let _e322 = i;
            let _e325 = unnamed.cascadeMatrices[_e322];
            let _e326 = (*p_2);
            c_2 = (_e325 * vec4<f32>(_e326.x, _e326.y, _e326.z, 1f));
            let _e332 = c_2;
            uv_2 = ((_e332.xy * 0.5f) + vec2(0.5f));
            let _e338 = uv_2[1u];
            uv_2[1u] = (1f - _e338);
            let _e341 = uv_2;
            let _e343 = any((_e341 < vec2<f32>(0f, 0f)));
            phi_1323_ = _e343;
            if !(_e343) {
                let _e345 = uv_2;
                phi_1323_ = any((_e345 > vec2<f32>(1f, 1f)));
            }
            let _e349 = phi_1323_;
            phi_1330_ = _e349;
            if !(_e349) {
                let _e352 = c_2[2u];
                phi_1330_ = (_e352 > 1f);
            }
            let _e355 = phi_1330_;
            if _e355 {
                return 1f;
            }
            let _e357 = c_2[2u];
            let _e358 = i;
            let _e361 = unnamed.cascadeTexels[_e358];
            let _e363 = i;
            let _e366 = unnamed.cascadeDepths[_e363];
            z = (_e357 - ((1.5f * _e361) / _e366));
            let _e369 = z;
            let _e370 = i;
            let _e373 = uv_2[0u];
            let _e375 = count;
            let _e379 = uv_2[1u];
            let _e381 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e370) + _e373) / f32(_e375)), _e379), 0f);
            return step(_e369, _e381.x);
        } else {
            break;
        }
        continuing {
            let _e384 = i;
            i = (_e384 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1889_: bool;

    let _e241 = (*ray);
    a_1 = abs(_e241);
    let _e244 = a_1[0u];
    let _e246 = a_1[1u];
    let _e247 = (_e244 >= _e246);
    phi_1889_ = _e247;
    if _e247 {
        let _e249 = a_1[0u];
        let _e251 = a_1[2u];
        phi_1889_ = (_e249 >= _e251);
    }
    let _e254 = phi_1889_;
    if _e254 {
        let _e256 = (*ray)[0u];
        return select(1i, 0i, (_e256 >= 0f));
    }
    let _e260 = a_1[1u];
    let _e262 = a_1[2u];
    if (_e260 >= _e262) {
        let _e265 = (*ray)[1u];
        return select(3i, 2i, (_e265 >= 0f));
    }
    let _e269 = (*ray)[2u];
    return select(5i, 4i, (_e269 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e240 = (*index);
    let _e242 = (*index);
    let _e246 = textureLoad(localLightDataTexture, vec2<i32>((_e240 & 255i), (_e242 >> u32(8i))), 0i);
    return _e246;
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
    var phi_1806_: bool;
    var phi_1825_: bool;

    let _e267 = unnamed.localLights[1i][3u];
    let _e269 = (*i_1);
    let _e273 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e267) + (3i * (_e269 - i32(_e273))));
    let _e278 = (*ray_1);
    let _e280 = smokeMore;
    param_4 = (_e280 + 1i);
    let _e282 = lightTexel_u0028_i1_u003b((&param_4));
    let _e285 = smokeMore;
    param_5 = (_e285 + 2i);
    let _e287 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e278) - _e282.w) * _e287.w);
    let _e290 = at_3;
    if (_e290 <= 0f) {
        return 1f;
    }
    let _e292 = (*ray_1);
    let _e294 = (*ray_1)[0u];
    let _e297 = (*ray_1)[1u];
    let _e301 = (*ray_1)[2u];
    o = (_e292 / vec3(max(((abs(_e294) + abs(_e297)) + abs(_e301)), 0.000000001f)));
    let _e308 = o[2u];
    if (_e308 >= 0f) {
        let _e310 = o;
        local_7 = _e310.xy;
    } else {
        let _e312 = o;
        let _e318 = o[0u];
        let _e322 = o[1u];
        local_7 = ((vec2(1f) - abs(_e312.yx)) * vec2<f32>(select(-1f, 1f, (_e318 >= 0f)), select(-1f, 1f, (_e322 >= 0f))));
    }
    let _e327 = local_7;
    q_1 = _e327;
    let _e328 = q_1;
    uv_3 = ((((_e328 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e335 = uv_3;
    first = floor(_e335);
    let _e337 = uv_3;
    let _e338 = first;
    f_2 = (_e337 - _e338);
    let _e343 = unnamed.smokeMap[3i][0u];
    let _e345 = (*smokeSlot);
    let _e358 = unnamed.smokeMap[3i][1u];
    let _e360 = (*smokeSlot);
    origin = vec2<i32>((i32(_e343) + (128i * (_e345 - (i32(floor((f32(_e345) / f32(2i)))) * 2i)))), (i32(_e358) + (64i * (_e360 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e365 = n_1;
        if (_e365 < 4i) {
            let _e367 = n_1;
            let _e369 = n_1;
            smokeStep_1 = vec2<i32>((_e367 & 1i), (_e369 >> u32(1i)));
            let _e373 = first;
            let _e375 = smokeStep_1;
            texel_2 = (vec2<i32>(_e373) + _e375);
            let _e378 = smokeStep_1[0u];
            if (_e378 == 1i) {
                let _e381 = f_2[0u];
                local_8 = _e381;
            } else {
                let _e383 = f_2[0u];
                local_8 = (1f - _e383);
            }
            let _e385 = local_8;
            let _e387 = smokeStep_1[1u];
            if (_e387 == 1i) {
                let _e390 = f_2[1u];
                local_9 = _e390;
            } else {
                let _e392 = f_2[1u];
                local_9 = (1f - _e392);
            }
            let _e394 = local_9;
            share_1 = (_e385 * _e394);
            let _e397 = texel_2[0u];
            let _e398 = (_e397 < 0i);
            phi_1806_ = _e398;
            if !(_e398) {
                let _e401 = texel_2[0u];
                phi_1806_ = (_e401 > 63i);
            }
            let _e404 = phi_1806_;
            if _e404 {
                let _e406 = texel_2[0u];
                let _e409 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e406, 0i, 63i), (63i - _e409));
            }
            let _e413 = texel_2[1u];
            let _e414 = (_e413 < 0i);
            phi_1825_ = _e414;
            if !(_e414) {
                let _e417 = texel_2[1u];
                phi_1825_ = (_e417 > 63i);
            }
            let _e420 = phi_1825_;
            if _e420 {
                let _e422 = texel_2[0u];
                let _e425 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e422), clamp(_e425, 0i, 63i));
            }
            let _e428 = origin;
            let _e429 = texel_2;
            texel_2 = (_e428 + (clamp(_e429, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e433 = share_1;
            let _e434 = texel_2;
            let _e435 = textureLoad(localLightDataTexture, _e434, 0i);
            let _e437 = smokeNear_2;
            smokeNear_2 = (_e437 + (_e435 * _e433));
            let _e439 = share_1;
            let _e440 = texel_2;
            let _e442 = textureLoad(localLightDataTexture, (_e440 + vec2<i32>(1i, 0i)), 0i);
            let _e444 = smokeFar_2;
            smokeFar_2 = (_e444 + (_e442 * _e439));
            continue;
        } else {
            break;
        }
        continuing {
            let _e446 = n_1;
            n_1 = (_e446 + 1i);
        }
    }
    let _e448 = smokeNear_2;
    param_6 = _e448;
    let _e449 = smokeFar_2;
    param_7 = _e449;
    let _e450 = at_3;
    param_8 = _e450;
    let _e451 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e451;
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
    var phi_1944_: bool;
    var phi_1997_: bool;
    var phi_2097_: bool;
    var phi_2108_: bool;

    let _e270 = (*kind);
    if (abs((_e270 - 0.5f)) > 1f) {
        let _e277 = unnamed.localLights[1i][3u];
        let _e279 = (*i_2);
        let _e283 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e277) + (3i * (_e279 - i32(_e283))));
        let _e288 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e288;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e289 = local_10;
    more = _e289;
    phi_1944_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e292 = more[3u];
        phi_1944_ = (_e292 <= 0.5f);
    }
    let _e295 = phi_1944_;
    if _e295 {
        local_11 = 1f;
    } else {
        let _e297 = more[3u];
        let _e300 = (*p_3);
        let _e301 = (*position);
        let _e303 = (*i_2);
        param_10 = _e303;
        param_11 = (i32(_e297) - 1i);
        param_12 = (_e300 - _e301);
        let _e304 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e304;
    }
    let _e305 = local_11;
    seen = _e305;
    let _e306 = (*setting);
    if (_e306 <= 0.5f) {
        let _e308 = seen;
        return _e308;
    }
    let _e309 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e309);
    let _e312 = size[0u];
    edge = (_e312 / 6i);
    let _e314 = (*setting);
    slot = (i32(_e314) - 1i);
    let _e318 = size[1u];
    let _e319 = edge;
    rows = (_e318 / _e319);
    let _e321 = (*kind);
    let _e322 = (_e321 > 0.5f);
    phi_1997_ = _e322;
    if _e322 {
        let _e324 = more[2u];
        phi_1997_ = (_e324 <= 0f);
    }
    let _e327 = phi_1997_;
    if _e327 {
        local_12 = 0i;
    } else {
        let _e328 = (*p_3);
        let _e329 = (*position);
        param_13 = (_e328 - _e329);
        let _e331 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e331;
    }
    let _e332 = local_12;
    face = _e332;
    let _e333 = slot;
    let _e334 = rows;
    let _e336 = face;
    let _e338 = slot;
    let _e339 = rows;
    cell = vec2<i32>(((_e333 / _e334) + _e336), (_e338 - (i32(floor((f32(_e338) / f32(_e339)))) * _e339)));
    let _e351 = unnamed.localLights[0i][0u];
    let _e355 = cell[1u];
    let _e358 = cell[0u];
    at_4 = ((4i * i32(_e351)) + (4i * ((6i * _e355) + _e358)));
    let _e362 = at_4;
    param_14 = _e362;
    let _e363 = lightTexel_u0028_i1_u003b((&param_14));
    let _e364 = at_4;
    param_15 = (_e364 + 1i);
    let _e366 = lightTexel_u0028_i1_u003b((&param_15));
    let _e367 = at_4;
    param_16 = (_e367 + 2i);
    let _e369 = lightTexel_u0028_i1_u003b((&param_16));
    let _e370 = at_4;
    param_17 = (_e370 + 3i);
    let _e372 = lightTexel_u0028_i1_u003b((&param_17));
    let _e394 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e363.x, _e363.y, _e363.z, _e363.w), vec4<f32>(_e366.x, _e366.y, _e366.z, _e366.w), vec4<f32>(_e369.x, _e369.y, _e369.z, _e369.w), vec4<f32>(_e372.x, _e372.y, _e372.z, _e372.w)) * vec4<f32>(_e394.x, _e394.y, _e394.z, 1f));
    let _e401 = clip[3u];
    if (_e401 <= 0f) {
        let _e403 = seen;
        return _e403;
    }
    let _e404 = clip;
    let _e407 = clip[3u];
    q_2 = (_e404.xyz / vec3(_e407));
    let _e411 = q_2[2u];
    let _e412 = (_e411 < 0f);
    phi_2097_ = _e412;
    if !(_e412) {
        let _e415 = q_2[2u];
        phi_2097_ = (_e415 > 1f);
    }
    let _e418 = phi_2097_;
    phi_2108_ = _e418;
    if !(_e418) {
        let _e420 = q_2;
        phi_2108_ = any((abs(_e420.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e426 = phi_2108_;
    if _e426 {
        let _e427 = seen;
        return _e427;
    }
    let _e428 = q_2;
    uv_4 = ((_e428.xy * 0.5f) + vec2(0.5f));
    let _e434 = uv_4[1u];
    uv_4[1u] = (1f - _e434);
    let _e437 = uv_4;
    let _e438 = edge;
    let _e442 = edge;
    texel_3 = clamp(vec2<i32>((_e437 * f32(_e438))), vec2<i32>(0i, 0i), vec2((_e442 - 1i)));
    let _e447 = q_2[2u];
    let _e448 = edge;
    let _e449 = cell;
    let _e452 = texel_3;
    let _e454 = textureLoad(localShadowMapTexture, ((vec2(_e448) * _e449) + _e452), 0i);
    lit = step(_e447, _e454.x);
    let _e457 = seen;
    let _e458 = lit;
    let _e459 = (*setting);
    return (_e457 * mix(_e458, 1f, fract(_e459)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e242 = (*g);
    let _e243 = (*g);
    let _e246 = (*g);
    let _e248 = (*c_3);
    d = ((1f + (_e242 * _e243)) - ((2f * _e246) * _e248));
    let _e251 = (*g);
    let _e252 = (*g);
    let _e255 = d;
    let _e257 = d;
    return ((1f - (_e251 * _e252)) / ((12.566371f * _e255) * sqrt(_e257)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e245 = (*mean);
    even = length(_e245);
    let _e247 = (*g_1);
    let _e248 = even;
    let _e250 = (*ray_2);
    let _e251 = (*mean);
    let _e254 = even;
    param_18 = (_e247 * _e248);
    param_19 = (-(dot(_e250, _e251)) / max(_e254, 0.000001f));
    let _e257 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e257;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e244 = (*a_2);
    let _e245 = (*b);
    across = cross(_e244, _e245);
    let _e247 = across;
    sine = length(_e247);
    let _e249 = sine;
    if (_e249 > 0.0000001f) {
        let _e251 = across;
        let _e252 = sine;
        let _e253 = (*a_2);
        let _e254 = (*b);
        let _e258 = sine;
        local_13 = (_e251 * ((0.5f * atan2(_e252, dot(_e253, _e254))) / _e258));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e261 = local_13;
    return _e261;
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

    let _e269 = (*axis);
    let _e270 = (*offset);
    ahead = dot(_e269, _e270);
    let _e272 = (*offset);
    let _e273 = (*offset);
    d2_ = dot(_e272, _e273);
    let _e275 = ahead;
    if (_e275 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e277 = (*side_2);
    wide = length(_e277);
    let _e279 = (*rise);
    tall = length(_e279);
    let _e281 = d2_;
    let _e282 = wide;
    let _e283 = wide;
    let _e285 = tall;
    let _e286 = tall;
    if (_e281 > (400f * max((_e282 * _e283), (_e285 * _e286)))) {
        let _e291 = (*offset);
        let _e292 = ahead;
        let _e293 = d2_;
        let _e299 = d2_;
        return (vec4<f32>(_e291.x, _e291.y, _e291.z, (_e292 / _e293)) * inverseSqrt(_e299));
    }
    let _e302 = (*offset);
    let _e303 = (*side_2);
    let _e305 = wide;
    x = (dot(_e302, _e303) / _e305);
    let _e307 = (*offset);
    let _e308 = (*rise);
    let _e310 = tall;
    y = (dot(_e307, _e308) / _e310);
    let _e312 = x;
    let _e313 = wide;
    let _e315 = x;
    let _e316 = wide;
    u = vec2<f32>((_e312 - _e313), (_e315 + _e316));
    let _e319 = y;
    let _e320 = tall;
    let _e322 = y;
    let _e323 = tall;
    v = vec2<f32>((_e319 - _e320), (_e322 + _e323));
    let _e326 = u;
    across_1 = _e326.xyxy;
    let _e328 = v;
    up = _e328.xxyy;
    let _e330 = across_1;
    let _e331 = up;
    let _e333 = ahead;
    let _e334 = across_1;
    let _e335 = across_1;
    let _e337 = up;
    let _e338 = up;
    let _e341 = ahead;
    let _e342 = ahead;
    corner_1 = atan(((_e330 * _e331) / (sqrt((((_e334 * _e335) + (_e337 * _e338)) + vec4((_e341 * _e342)))) * _e333)));
    let _e351 = corner_1[0u];
    let _e353 = corner_1[1u];
    let _e356 = corner_1[2u];
    let _e359 = corner_1[3u];
    angle = max((((_e351 - _e353) - _e356) + _e359), 0.000000001f);
    let _e362 = (*offset);
    let _e363 = (*side_2);
    let _e365 = (*rise);
    a_3 = normalize(((_e362 - _e363) - _e365));
    let _e368 = (*offset);
    let _e369 = (*side_2);
    let _e371 = (*rise);
    b_1 = normalize(((_e368 + _e369) - _e371));
    let _e374 = (*offset);
    let _e375 = (*side_2);
    let _e377 = (*rise);
    c_4 = normalize(((_e374 + _e375) + _e377));
    let _e380 = (*offset);
    let _e381 = (*side_2);
    let _e383 = (*rise);
    d_1 = normalize(((_e380 - _e381) + _e383));
    let _e386 = a_3;
    param_20 = _e386;
    let _e387 = b_1;
    param_21 = _e387;
    let _e388 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e389 = b_1;
    param_22 = _e389;
    let _e390 = c_4;
    param_23 = _e390;
    let _e391 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e393 = c_4;
    param_24 = _e393;
    let _e394 = d_1;
    param_25 = _e394;
    let _e395 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e397 = d_1;
    param_26 = _e397;
    let _e398 = a_3;
    param_27 = _e398;
    let _e399 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e388 + _e391) + _e395) + _e399);
    let _e401 = flow;
    let _e402 = (*axis);
    let _e406 = flow;
    flow = (_e406 * select(1f, -1f, (dot(_e401, _e402) < 0f)));
    let _e408 = flow;
    let _e409 = angle;
    let _e410 = flow;
    let _e414 = (_e408 / vec3(max(_e409, length(_e410))));
    let _e415 = angle;
    let _e416 = (*size_1);
    return vec4<f32>(_e414.x, _e414.y, _e414.z, min((_e415 / _e416), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e245 = (*kind_1);
    if (abs((_e245 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e252 = unnamed.localLights[1i][3u];
    let _e254 = (*i_3);
    let _e258 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e252) + (3i * (_e254 - i32(_e258))));
    let _e263 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e263.y;
    let _e265 = power;
    if (_e265 == 0f) {
        local_14 = 1f;
    } else {
        let _e267 = (*d2_1);
        let _e269 = power;
        local_14 = pow(max(_e267, 0.0001f), _e269);
    }
    let _e271 = local_14;
    return _e271;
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
    var phi_2785_: bool;

    let _e308 = unnamed.localLights[0i][0u];
    if (_e308 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e312 = unnamed.localLights[1i];
    grid = _e312;
    let _e315 = unnamed.localLights[2i];
    slices = _e315;
    let _e316 = (*range);
    let _e318 = slices[0u];
    if (_e316 <= _e318) {
        local_15 = 0i;
    } else {
        let _e320 = (*range);
        let _e322 = slices[0u];
        let _e326 = slices[1u];
        local_15 = i32(floor((log((_e320 / _e322)) * _e326)));
    }
    let _e330 = local_15;
    slice = _e330;
    let _e331 = slice;
    let _e333 = grid[2u];
    if (_e331 >= i32(_e333)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e336 = slice;
    let _e338 = grid[1u];
    let _e342 = (*tile)[1u];
    let _e345 = grid[0u];
    let _e349 = (*tile)[0u];
    cluster = ((((_e336 * i32(_e338)) + _e342) * i32(_e345)) + _e349);
    let _e352 = grid[3u];
    let _e354 = cluster;
    param_29 = (i32(_e352) + (_e354 / 2i));
    let _e357 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e357;
    let _e358 = cluster;
    if ((_e358 & 1i) == 0i) {
        let _e361 = ranges;
        local_16 = _e361.xy;
    } else {
        let _e363 = ranges;
        local_16 = _e363.zw;
    }
    let _e365 = local_16;
    entry = _e365;
    let _e367 = entry[0u];
    first_1 = i32(_e367);
    let _e370 = entry[1u];
    count_1 = i32(_e370);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e372 = k_1;
        let _e373 = count_1;
        if (_e372 < _e373) {
            let _e375 = first_1;
            let _e376 = k_1;
            item = (_e375 + _e376);
            let _e379 = slices[2u];
            let _e381 = item;
            param_30 = (i32(_e379) + (_e381 / 4i));
            let _e384 = lightTexel_u0028_i1_u003b((&param_30));
            let _e385 = item;
            let _e386 = (_e385 & 3i);
            i_4 = i32(select(select(select(_e384[0i], _e384[1i], (1i == _e386)), _e384[2i], (2i == _e386)), _e384[3i], (3i == _e386)));
            let _e402 = i_4;
            param_31 = (4i * _e402);
            let _e404 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e404;
            let _e405 = i_4;
            param_32 = ((4i * _e405) + 1i);
            let _e408 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e408;
            let _e409 = source;
            let _e411 = (*p_4);
            delta = (_e409.xyz - _e411);
            let _e413 = delta;
            let _e414 = delta;
            d2_2 = dot(_e413, _e414);
            let _e417 = source[3u];
            let _e419 = source[3u];
            r2_ = (_e417 * _e419);
            let _e421 = d2_2;
            let _e423 = d2_2;
            let _e424 = r2_;
            if ((_e421 <= 0.00000000000000000001f) || (_e423 >= _e424)) {
                continue;
            }
            let _e427 = delta;
            let _e428 = d2_2;
            toward = (_e427 * inverseSqrt(_e428));
            scattered = 0f;
            let _e431 = d2_2;
            let _e432 = r2_;
            ratio = (_e431 / _e432);
            let _e434 = ratio;
            let _e435 = ratio;
            cutoff = max(0f, (1f - (_e434 * _e435)));
            let _e439 = cutoff;
            let _e440 = cutoff;
            let _e442 = d2_2;
            let _e445 = i_4;
            param_33 = _e445;
            let _e447 = intensity[3u];
            param_34 = _e447;
            let _e448 = d2_2;
            param_35 = _e448;
            let _e449 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e439 * _e440) / max(_e442, 0.01f)) * _e449);
            let _e451 = i_4;
            param_36 = ((4i * _e451) + 3i);
            let _e454 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e454;
            let _e456 = grid[3u];
            let _e458 = i_4;
            let _e462 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e456) + (3i * (_e458 - i32(_e462))));
            let _e468 = intensity[3u];
            if (_e468 > 1.5f) {
                let _e470 = more_1;
                param_37 = _e470;
                let _e471 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e471.z;
            } else {
                local_17 = 0f;
            }
            let _e473 = local_17;
            size_2 = _e473;
            let _e474 = size_2;
            if (_e474 > 0f) {
                let _e476 = i_4;
                param_38 = ((4i * _e476) + 2i);
                let _e479 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e479.xyz;
                let _e481 = delta;
                let _e483 = more_1;
                param_39 = (_e483 + 1i);
                let _e485 = lightTexel_u0028_i1_u003b((&param_39));
                let _e486 = more_1;
                param_40 = (_e486 + 2i);
                let _e488 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e481);
                let _e489 = axis_1;
                param_42 = _e489;
                param_43 = _e485.xyz;
                param_44 = _e488.xyz;
                let _e492 = size_2;
                param_45 = _e492;
                let _e493 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e493;
                let _e495 = glow[3u];
                if (_e495 <= 0f) {
                    continue;
                }
                let _e497 = d2_2;
                let _e500 = glow[3u];
                let _e502 = attenuation;
                attenuation = (_e502 * (max(_e497, 0.01f) * _e500));
                let _e504 = (*g_2);
                param_46 = _e504;
                let _e505 = (*ray_3);
                param_47 = _e505;
                let _e506 = glow;
                param_48 = _e506.xyz;
                let _e508 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e508;
            } else {
                let _e510 = intensity[3u];
                if (_e510 > 0.5f) {
                    let _e512 = i_4;
                    param_49 = ((4i * _e512) + 2i);
                    let _e515 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e515;
                    let _e516 = cone;
                    let _e518 = toward;
                    angle_1 = dot(_e516.xyz, -(_e518));
                    let _e521 = angle_1;
                    let _e523 = cone[3u];
                    if (_e521 <= _e523) {
                        continue;
                    }
                    let _e526 = settings[0u];
                    let _e528 = cone[3u];
                    if (_e526 > _e528) {
                        let _e531 = cone[3u];
                        let _e533 = settings[0u];
                        let _e534 = angle_1;
                        let _e536 = attenuation;
                        attenuation = (_e536 * smoothstep(_e531, _e533, _e534));
                    }
                }
            }
            let _e539 = settings[2u];
            let _e540 = size_2;
            if (_e540 > 0f) {
                let _e542 = scattered;
                local_18 = _e542;
            } else {
                let _e543 = (*ray_3);
                let _e544 = toward;
                let _e546 = (*g_2);
                param_50 = _e546;
                param_51 = dot(_e543, _e544);
                let _e547 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e547;
            }
            let _e548 = local_18;
            let _e550 = attenuation;
            attenuation = (_e550 * (_e539 * _e548));
            let _e552 = attenuation;
            let _e553 = (_e552 > 0f);
            phi_2785_ = _e553;
            if _e553 {
                let _e555 = settings[1u];
                phi_2785_ = (_e555 > 0.5f);
            }
            let _e558 = phi_2785_;
            if _e558 {
                let _e559 = i_4;
                param_52 = _e559;
                let _e561 = settings[1u];
                param_53 = _e561;
                let _e563 = intensity[3u];
                param_54 = _e563;
                let _e564 = source;
                param_55 = _e564.xyz;
                let _e566 = (*p_4);
                param_56 = _e566;
                let _e567 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e568 = attenuation;
                attenuation = (_e568 * _e567);
            }
            let _e570 = intensity;
            let _e572 = attenuation;
            let _e574 = sum;
            sum = (_e574 + (_e570.xyz * _e572));
            continue;
        } else {
            break;
        }
        continuing {
            let _e576 = k_1;
            k_1 = (_e576 + 1i);
        }
    }
    let _e578 = sum;
    return _e578;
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

    let _e262 = unnamed_1.fogData[5i];
    let _e268 = unnamed.weatherData[1i][2u];
    let _e271 = unnamed.weatherData[3i];
    sky = ((_e262.xyz * 3.1415927f) + (_e271.xyz * _e268));
    let _e278 = unnamed_1.fogData[4i][1u];
    if (_e278 > 0f) {
        let _e283 = unnamed_1.fogData[4i][1u];
        let _e285 = (*p_5);
        param_57 = _e285;
        let _e286 = (*t);
        param_58 = _e286;
        let _e287 = (*tile_1);
        param_59 = _e287;
        let _e288 = (*ray_4);
        param_60 = _e288;
        param_61 = 0f;
        let _e289 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e291 = sky;
        sky = (_e291 + (_e289 * (_e283 * 4f)));
    }
    let _e294 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e294, 0f));
    let _e297 = lit_1;
    if (_e297 > 0f) {
        let _e299 = (*p_5);
        param_62 = _e299;
        let _e300 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e301 = (*p_5);
        param_63 = _e301;
        let _e302 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e304 = lit_1;
        lit_1 = (_e304 * (_e300 * _e302));
    }
    let _e306 = (*clouds);
    let _e307 = lit_1;
    if (_e306 && (_e307 > 0f)) {
        let _e310 = (*p_5);
        param_64 = _e310;
        let _e311 = (*l_1);
        param_65 = _e311;
        let _e313 = unnamed.cloudLayer;
        param_66 = _e313;
        let _e315 = unnamed.cloudMap;
        param_67 = _e315;
        let _e316 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e317 = lit_1;
        lit_1 = (_e317 * _e316);
    }
    let _e321 = unnamed.weatherData[20i];
    let _e323 = sky;
    let _e324 = (*sun);
    let _e325 = lit_1;
    let _e329 = unnamed_1.fogData[48i];
    return (_e321.xyz * (_e323 + (_e329.xyz * (_e324 * _e325))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e245 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e245);
    let _e247 = side_3;
    let _e249 = (*at_5);
    (*at_5) = (_e249 & vec2((_e247 - 1i)));
    let _e252 = (*layer_1);
    let _e253 = side_3;
    let _e259 = (*at_5)[0u];
    let _e264 = (*at_5)[1u];
    let _e266 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e252 * (_e253 >> u32(2i)))) + (_e259 >> u32(2i))), _e264), 0i);
    let _e268 = (*at_5)[0u];
    let _e269 = (_e268 & 3i);
    return select(select(select(_e266[0i], _e266[1i], (1i == _e269)), _e266[2i], (2i == _e269)), _e266[3i], (3i == _e269));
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
    var phi_819_: bool;

    let _e260 = (*layer_2);
    if (_e260 == 0i) {
        let _e265 = unnamed.rainMap[2i][2u];
        local_19 = _e265;
    } else {
        let _e269 = unnamed.rainMap[2i][3u];
        local_19 = _e269;
    }
    let _e270 = local_19;
    if (_e270 < 0.5f) {
        return 0f;
    }
    let _e272 = (*layer_2);
    let _e275 = unnamed.rainMap[_e272];
    window = _e275;
    let _e276 = (*p_6);
    let _e278 = window;
    let _e281 = (*p_6)[1u];
    let _e287 = unnamed.rainMap[2i][0u];
    let _e290 = (*n_2);
    at_6 = ((((_e276.xz + (_e278.zw * _e281)) / vec2(_e287)) + (_e290.xz * 1.5f)) - vec2(0.5f));
    let _e297 = (*p_6)[1u];
    let _e301 = unnamed.rainMap[2i][0u];
    let _e304 = (*n_2)[1u];
    height = (_e297 + ((1.5f * _e301) * _e304));
    let _e307 = at_6;
    first_2 = floor(_e307);
    let _e309 = first_2;
    let _e310 = window;
    inside_1 = (_e309 - _e310.xy);
    let _e313 = inside_1;
    let _e315 = any((_e313 < vec2<f32>(0f, 0f)));
    phi_819_ = _e315;
    if !(_e315) {
        let _e317 = inside_1;
        let _e321 = unnamed.rainMap[2i][1u];
        phi_819_ = any((_e317 >= vec2((_e321 - 1f))));
    }
    let _e327 = phi_819_;
    if _e327 {
        return 0f;
    }
    let _e328 = first_2;
    texel_4 = vec2<i32>(_e328);
    let _e330 = at_6;
    let _e331 = first_2;
    f_3 = (_e330 - _e331);
    let _e333 = texel_4;
    param_68 = _e333;
    let _e334 = (*layer_2);
    param_69 = _e334;
    let _e335 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e336 = texel_4;
    param_70 = (_e336 + vec2<i32>(1i, 0i));
    let _e338 = (*layer_2);
    param_71 = _e338;
    let _e339 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e340 = texel_4;
    param_72 = (_e340 + vec2<i32>(0i, 1i));
    let _e342 = (*layer_2);
    param_73 = _e342;
    let _e343 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e344 = texel_4;
    param_74 = (_e344 + vec2<i32>(1i, 1i));
    let _e346 = (*layer_2);
    param_75 = _e346;
    let _e347 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e335, _e339, _e343, _e347);
    let _e349 = above;
    let _e350 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e349 > vec4(_e350)));
    let _e355 = covered[0u];
    let _e357 = covered[1u];
    let _e359 = f_3[0u];
    let _e362 = covered[2u];
    let _e364 = covered[3u];
    let _e366 = f_3[0u];
    let _e369 = f_3[1u];
    return mix(mix(_e355, _e357, _e359), mix(_e362, _e364, _e366), _e369);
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

    let _e253 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e253);
    let _e257 = unnamed.weatherData[2i];
    let _e262 = unnamed.weatherData[3i][3u];
    slant = (_e257.xy / vec2(max(_e262, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e266 = i_5;
        if (_e266 < 8i) {
            let _e268 = i_5;
            let _e269 = count_2;
            if (_e268 >= _e269) {
                break;
            }
            let _e271 = i_5;
            let _e276 = unnamed.weatherData[(4i + (2i * _e271))];
            lo = _e276.xyz;
            let _e278 = i_5;
            let _e283 = unnamed.weatherData[(5i + (2i * _e278))];
            hi = _e283.xyz;
            let _e286 = lo[1u];
            let _e288 = (*p_7)[1u];
            h_1 = (_e286 - _e288);
            let _e290 = h_1;
            if (_e290 < 0f) {
                continue;
            }
            let _e292 = (*p_7);
            let _e294 = slant;
            let _e295 = h_1;
            q_3 = (_e292.xz - (_e294 * _e295));
            let _e299 = q_3[0u];
            let _e301 = lo[0u];
            let _e304 = hi[0u];
            let _e306 = q_3[0u];
            let _e310 = q_3[1u];
            let _e312 = lo[2u];
            let _e315 = hi[2u];
            let _e317 = q_3[1u];
            inside_2 = min(min((_e299 - _e301), (_e304 - _e306)), min((_e310 - _e312), (_e315 - _e317)));
            let _e321 = h_1;
            edge_1 = (0.08f + (0.03f * _e321));
            let _e324 = cover;
            let _e325 = edge_1;
            let _e327 = edge_1;
            let _e328 = inside_2;
            cover = max(_e324, smoothstep(-(_e325), _e327, _e328));
            continue;
        } else {
            break;
        }
        continuing {
            let _e331 = i_5;
            i_5 = (_e331 + 1i);
        }
    }
    let _e333 = cover;
    return _e333;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e245 = (*p_8);
    param_76 = _e245;
    let _e246 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e247 = (*p_8);
    param_77 = _e247;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e248 = (*layer_3);
    param_79 = _e248;
    let _e249 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e246, _e249);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e241 = (*p_9);
    a_4 = fract((_e241.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e245 = a_4;
    let _e246 = a_4;
    let _e251 = a_4;
    a_4 = (_e251 + vec3(dot(_e245, (_e246.yzx + vec3(33.33f)))));
    let _e255 = a_4[0u];
    let _e257 = a_4[1u];
    let _e260 = a_4[2u];
    return fract(((_e255 + _e257) * _e260));
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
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
    var r: f32;
    var a_6: f32;
    var param_99: vec3<f32>;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var param_106: vec2<i32>;
    var param_107: bool;
    var param_108: f32;
    var phi_3918_: bool;
    var phi_4060_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e317 = unnamed.weatherData[21i][0u];
    rain = _e317;
    let _e321 = unnamed.weatherData[21i][1u];
    snow = _e321;
    let _e322 = (*ray_5);
    let _e324 = (*ray_5);
    flat2_ = dot(_e322.xz, _e324.xz);
    let _e327 = rain;
    let _e328 = snow;
    let _e331 = flat2_;
    if (((_e327 + _e328) <= 0f) || (_e331 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e334 = flat2_;
    flatLength = sqrt(_e334);
    let _e337 = (*ray_5)[2u];
    let _e339 = (*ray_5)[0u];
    angle_2 = atan2(_e337, _e339);
    let _e342 = (*ray_5)[2u];
    let _e345 = (*ray_5)[0u];
    let _e347 = flatLength;
    tangent = (vec2<f32>(-(_e342), _e345) / vec2(_e347));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e350 = layer_4;
        if (_e350 < 6i) {
            let _e352 = layer_4;
            radius = (1.5f * exp2(f32(_e352)));
            let _e356 = radius;
            let _e357 = flatLength;
            t_1 = (_e356 / _e357);
            let _e359 = t_1;
            let _e360 = (*dist);
            if (_e359 >= _e360) {
                break;
            }
            let _e362 = (*eye);
            let _e363 = (*ray_5);
            let _e364 = t_1;
            p_10 = (_e362 + (_e363 * _e364));
            let _e367 = angle_2;
            let _e368 = radius;
            u_1 = (_e367 * _e368);
            let _e370 = layer_4;
            seed = (f32(_e370) * 13.7f);
            let _e374 = p_10[1u];
            let _e376 = (*eye)[1u];
            let _e380 = unnamed.weatherData[2i];
            let _e382 = tangent;
            lean = ((_e374 - _e376) * dot(_e380.xy, _e382));
            let _e386 = p_10[1u];
            let _e388 = (*eye)[1u];
            let _e392 = unnamed.weatherData[2i];
            let _e394 = (*ray_5);
            let _e398 = flatLength;
            let _e399 = radius;
            turn = (((_e386 - _e388) * dot(_e392.xy, _e394.xz)) / (_e398 * _e399));
            let _e402 = covered_1;
            let _e404 = (*clearing);
            let _e406 = t_1;
            let _e407 = (*limit);
            seen_1 = ((1f - _e402) * pow(max(_e404, 0.000001f), min((_e406 / _e407), 1f)));
            let _e412 = rain;
            if (_e412 > 0f) {
                let _e414 = radius;
                let _e416 = radius;
                around = floor(((6.2831855f * _e414) / (0.09f + (0.02f * _e416))));
                let _e421 = radius;
                let _e423 = around;
                width = ((6.2831855f * _e421) / _e423);
                let _e425 = u_1;
                let _e426 = lean;
                let _e429 = width;
                x_1 = ((_e425 + (_e426 / 9f)) / _e429);
                let _e431 = x_1;
                let _e432 = floor(_e431);
                let _e433 = around;
                column = (_e432 - (floor((_e432 / _e433)) * _e433));
                let _e439 = p_10[1u];
                let _e440 = (*time_1);
                let _e444 = column;
                let _e445 = seed;
                param_80 = vec2<f32>(_e444, (_e445 + 5.3f));
                let _e448 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e439 + (9f * _e440)) / 1.2f) + _e448);
                let _e450 = column;
                let _e451 = y_1;
                let _e454 = seed;
                cell_1 = (vec2<f32>(_e450, floor(_e451)) + vec2(_e454));
                let _e457 = cell_1;
                param_81 = _e457;
                let _e458 = hash21_u0028_vf2_u003b((&param_81));
                let _e459 = rain;
                if (_e458 < _e459) {
                    let _e461 = radius;
                    real = (0.0015f + (0.0005f * _e461));
                    let _e464 = real;
                    let _e465 = (*pixelAngle);
                    let _e466 = t_1;
                    let _e469 = width;
                    drawn = min(max(_e464, (_e465 * _e466)), (0.2f * _e469));
                    let _e472 = x_1;
                    let _e475 = cell_1;
                    param_82 = (_e475 + vec2(3.1f));
                    let _e478 = hash21_u0028_vf2_u003b((&param_82));
                    let _e482 = width;
                    let _e484 = drawn;
                    across_2 = ((abs(((fract(_e472) - 0.2f) - (0.6f * _e478))) * _e482) / _e484);
                    let _e486 = y_1;
                    let _e488 = cell_1;
                    param_83 = (_e488 + vec2(7.7f));
                    let _e491 = hash21_u0028_vf2_u003b((&param_83));
                    along = (((fract(_e486) - (_e491 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e496 = across_2;
                    let _e499 = along;
                    let _e501 = along;
                    let _e506 = real;
                    let _e507 = drawn;
                    a_5 = ((max((1f - _e496), 0f) * clamp(((5f * _e499) * (1f - _e501)), 0f, 1f)) * min((_e506 / _e507), 1f));
                    let _e511 = cell_1;
                    param_84 = (_e511 + vec2(11.9f));
                    let _e514 = hash21_u0028_vf2_u003b((&param_84));
                    let _e517 = radius;
                    let _e519 = (*dist);
                    let _e520 = t_1;
                    let _e524 = turn;
                    let _e530 = a_5;
                    a_5 = (_e530 * (((0.3f * (0.5f + _e514)) * smoothstep(0f, (0.1f * _e517), (_e519 - _e520))) * smoothstep(0.1f, 0.4f, abs((1f - (_e524 / 9f))))));
                    let _e532 = a_5;
                    let _e533 = (_e532 > 0f);
                    phi_3918_ = _e533;
                    if _e533 {
                        let _e534 = p_10;
                        param_85 = _e534;
                        param_86 = 0i;
                        let _e535 = airCover_u0028_vf3_u003b_i1_u003b((&param_85), (&param_86));
                        phi_3918_ = (_e535 <= 0.5f);
                    }
                    let _e538 = phi_3918_;
                    if _e538 {
                        let _e539 = a_5;
                        let _e540 = seen_1;
                        let _e542 = p_10;
                        param_87 = _e542;
                        let _e543 = t_1;
                        param_88 = _e543;
                        let _e544 = (*ray_5);
                        param_89 = _e544;
                        let _e545 = (*l_2);
                        param_90 = _e545;
                        let _e546 = (*time_1);
                        param_91 = _e546;
                        let _e547 = (*tile_2);
                        param_92 = _e547;
                        let _e548 = (*clouds_1);
                        param_93 = _e548;
                        param_94 = 0.6f;
                        let _e549 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                        let _e551 = (*glow_1);
                        (*glow_1) = (_e551 + (_e549 * (_e539 * _e540)));
                    }
                }
            }
            let _e553 = snow;
            let _e555 = layer_4;
            if ((_e553 > 0f) && (_e555 < 4i)) {
                fall = 1.4f;
                let _e558 = u_1;
                let _e559 = lean;
                let _e560 = fall;
                x_2 = (_e558 + (_e559 / _e560));
                let _e564 = p_10[1u];
                let _e565 = fall;
                let _e566 = (*time_1);
                y_2 = (_e564 + (_e565 * _e566));
                let _e569 = x_2;
                let _e570 = y_2;
                let _e575 = seed;
                cell_2 = ((floor((vec2<f32>(_e569, _e570) / vec2(0.35f))) + vec2(_e575)) + vec2(41f));
                let _e580 = cell_2;
                param_95 = _e580;
                let _e581 = hash21_u0028_vf2_u003b((&param_95));
                let _e582 = snow;
                if (_e581 < _e582) {
                    let _e584 = x_2;
                    let _e585 = y_2;
                    let _e592 = cell_2;
                    param_96 = (_e592 + vec2(1.3f));
                    let _e595 = hash21_u0028_vf2_u003b((&param_96));
                    let _e596 = cell_2;
                    param_97 = (_e596 + vec2(9.1f));
                    let _e599 = hash21_u0028_vf2_u003b((&param_97));
                    center = (((floor((vec2<f32>(_e584, _e585) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e595, _e599) * 0.6f)) * 0.35f);
                    let _e604 = (*time_1);
                    let _e606 = cell_2;
                    param_98 = (_e606 + vec2(4.4f));
                    let _e609 = hash21_u0028_vf2_u003b((&param_98));
                    let _e615 = center[0u];
                    center[0u] = (_e615 + (0.06f * sin(((_e604 * 1.7f) + (6.28f * _e609)))));
                    let _e618 = x_2;
                    let _e619 = y_2;
                    let _e621 = center;
                    let _e624 = radius;
                    r = (length((vec2<f32>(_e618, _e619) - _e621)) / (0.012f + (0.004f * _e624)));
                    let _e628 = r;
                    let _e632 = turn;
                    let _e633 = fall;
                    a_6 = (((1f - smoothstep(0.5f, 1f, _e628)) * 0.85f) * smoothstep(0.1f, 0.4f, abs((1f - (_e632 / _e633)))));
                    let _e639 = a_6;
                    let _e640 = (_e639 > 0f);
                    phi_4060_ = _e640;
                    if _e640 {
                        let _e641 = p_10;
                        param_99 = _e641;
                        param_100 = 1i;
                        let _e642 = airCover_u0028_vf3_u003b_i1_u003b((&param_99), (&param_100));
                        phi_4060_ = (_e642 <= 0.5f);
                    }
                    let _e645 = phi_4060_;
                    if _e645 {
                        let _e646 = a_6;
                        let _e647 = covered_1;
                        let _e651 = p_10;
                        param_101 = _e651;
                        let _e652 = t_1;
                        param_102 = _e652;
                        let _e653 = (*ray_5);
                        param_103 = _e653;
                        let _e654 = (*l_2);
                        param_104 = _e654;
                        let _e655 = (*time_1);
                        param_105 = _e655;
                        let _e656 = (*tile_2);
                        param_106 = _e656;
                        let _e657 = (*clouds_1);
                        param_107 = _e657;
                        param_108 = 1f;
                        let _e658 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108));
                        let _e660 = sum_1;
                        sum_1 = (_e660 + (_e658 * ((_e646 * (1f - _e647)) * 0.9f)));
                        let _e662 = a_6;
                        let _e663 = covered_1;
                        let _e666 = covered_1;
                        covered_1 = (_e666 + (_e662 * (1f - _e663)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e668 = layer_4;
            layer_4 = (_e668 + 1i);
        }
    }
    let _e670 = sum_1;
    let _e671 = covered_1;
    return vec4<f32>(_e670.x, _e670.y, _e670.z, _e671);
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

    let _e254 = (*p_11)[1u];
    let _e258 = unnamed_1.fogData[6i][0u];
    let _e263 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e254 - _e258) / _e263);
    let _e265 = h_2;
    let _e267 = h_2;
    if ((_e265 <= 0f) || (_e267 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e271 = (*p_11)[0u];
    let _e275 = unnamed_1.fogData[7i][0u];
    let _e278 = (*p_11)[1u];
    let _e282 = unnamed_1.fogData[6i][0u];
    let _e285 = (*p_11)[2u];
    let _e289 = unnamed_1.fogData[7i][1u];
    let _e295 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e271 - _e275), (_e278 - _e282), (_e285 - _e289)) / vec3(_e295));
    let _e298 = q_4;
    let _e300 = (_e298.xz * 0.23f);
    let _e304 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e300.x, _e300.y, 0.13f), 0f);
    let _e307 = q_4;
    let _e310 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e307.xz) * 0.57f);
    let _e314 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e310.x, _e310.y, 0.71f), 0f);
    field = ((0.62f * _e304.w) + (0.38f * _e314.w));
    let _e318 = field;
    let _e322 = unnamed_1.fogData[50i][0u];
    let _e327 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e318 - _e322) * _e327), 0f, 1f);
    let _e330 = place;
    if (_e330 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e332 = place;
    let _e336 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e332 * mix(0.25f, 0.75f, _e336)));
    let _e340 = h_2;
    let _e341 = top;
    y_3 = (_e340 / _e341);
    let _e343 = y_3;
    if (_e343 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e348 = unnamed_1.fogData[49i][0u];
    let _e350 = h_2;
    spread = (smoothstep(0.55f, 1f, _e348) * smoothstep(0.6f, 0.85f, _e350));
    let _e353 = h_2;
    let _e357 = unnamed_1.fogData[49i][0u];
    let _e362 = unnamed_1.fogData[49i][0u];
    let _e364 = q_4;
    let _e366 = (_e364.xz * 0.9f);
    let _e370 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e366.x, _e366.y, 0.37f), 0f);
    fold = (_e353 - (((0.1f * _e357) * _e362) * _e370.x));
    let _e374 = place;
    let _e376 = spread;
    let _e377 = place;
    let _e380 = y_3;
    let _e381 = y_3;
    let _e388 = unnamed_1.fogData[49i][0u];
    let _e393 = unnamed_1.fogData[49i][0u];
    let _e396 = fold;
    body = ((mix(sqrt(_e374), 1f, (_e376 * _e377)) * (1f - (_e380 * _e381))) * smoothstep(0f, (0.05f + ((0.12f * _e388) * _e393)), _e396));
    let _e399 = body;
    if (_e399 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e404 = unnamed_1.fogData[49i][1u];
    let _e407 = q_4[1u];
    q_4[1u] = (_e407 - (0.1f * _e404));
    let _e410 = body;
    let _e411 = q_4;
    let _e413 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e411 * 0.62f), 0f);
    left = (_e410 - (0.7f * (1f - _e413.x)));
    let _e418 = left;
    if (_e418 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e420 = (*detail);
    if (_e420 > 0i) {
        let _e422 = (*detail);
        if (_e422 > 1i) {
            let _e424 = q_4;
            let _e426 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e424 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e426.y);
        } else {
            local_20 = 0.45f;
        }
        let _e429 = local_20;
        let _e431 = left;
        left = (_e431 - (0.3f * _e429));
    }
    let _e436 = unnamed_1.fogData[6i][3u];
    let _e437 = left;
    let _e444 = unnamed_1.fogData[49i][0u];
    let _e447 = h_2;
    density = ((_e436 * clamp((7f * _e437), 0f, 1f)) * mix((0.6f - (0.35f * _e444)), 1f, smoothstep(0f, 0.3f, _e447)));
    let _e451 = density;
    let _e456 = unnamed_1.fogData[6i][3u];
    let _e460 = unnamed_1.fogData[6i][1u];
    let _e462 = top;
    let _e463 = h_2;
    let _e466 = place;
    return vec2<f32>(max(_e451, 0f), (((_e456 * _e460) * (_e462 - _e463)) * _e466));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e242 = (*g_3);
    let _e243 = (*g_3);
    let _e246 = (*g_3);
    let _e248 = (*c_5);
    d_2 = ((1f + (_e242 * _e243)) - ((2f * _e246) * _e248));
    let _e251 = (*g_3);
    let _e252 = (*g_3);
    let _e255 = d_2;
    let _e257 = d_2;
    return ((1f - (_e251 * _e252)) / ((12.566371f * _e255) * sqrt(_e257)));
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
    var param_109: f32;
    var param_110: f32;
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: f32;
    var param_115: f32;
    var param_116: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: i32;
    var here: vec2<f32>;
    var param_119: vec3<f32>;
    var param_120: i32;
    var density_1: f32;
    var local_23: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_121: vec3<f32>;
    var param_122: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e292 = unnamed_1.fogData[1i];
    let _e296 = unnamed_1.fogData[1i];
    if (dot(_e292.xyz, _e296.xyz) > 0.000000000001f) {
        let _e302 = unnamed_1.fogData[1i];
        local_21 = normalize(_e302.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e305 = local_21;
    l_3 = _e305;
    let _e309 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e309)));
    let _e313 = (*ray_6);
    let _e314 = l_3;
    facing = dot(_e313, _e314);
    let _e317 = l_3[1u];
    if (_e317 > 0f) {
        let _e322 = unnamed_1.fogData[4i][0u];
        let _e326 = unnamed_1.fogData[48i];
        let _e330 = l_3[1u];
        local_22 = ((_e326.xyz * (3.1415927f * _e322)) * smoothstep(0f, 0.02f, _e330));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e333 = local_22;
    sun_1 = _e333;
    let _e335 = (*span)[1u];
    let _e337 = (*span)[0u];
    reach = (_e335 - _e337);
    let _e340 = (*span)[1u];
    let _e342 = (*span)[0u];
    let _e344 = (*span)[1u];
    ratio_1 = clamp((_e340 / max(_e342, (0.02f * _e344))), 1.01f, 50f);
    let _e350 = (*span)[0u];
    let _e351 = reach;
    let _e352 = ratio_1;
    behind = (_e350 - (_e351 / (_e352 - 1f)));
    let _e356 = ratio_1;
    let _e357 = steps;
    grow = (pow(_e356, (1f / _e357)) - 1f);
    let _e362 = (*span)[0u];
    let _e363 = (*offset_1);
    let _e365 = (*span)[0u];
    let _e366 = behind;
    let _e369 = grow;
    t_2 = (_e362 + ((_e363 * (_e365 - _e366)) * _e369));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_109 = 0.78f;
    let _e372 = facing;
    param_110 = _e372;
    let _e373 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_109), (&param_110));
    param_111 = -0.25f;
    let _e375 = facing;
    param_112 = _e375;
    let _e376 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
    param_113 = 0.4f;
    let _e379 = facing;
    param_114 = _e379;
    let _e380 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_113), (&param_114));
    param_115 = -0.12f;
    let _e382 = facing;
    param_116 = _e382;
    let _e383 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_115), (&param_116));
    round_ = vec3<f32>(((0.68f * _e373) + (0.32f * _e376)), ((0.68f * _e380) + (0.32f * _e383)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e387 = k_2;
        if (_e387 < 640i) {
            let _e389 = t_2;
            let _e391 = (*span)[1u];
            let _e393 = clear;
            if ((_e389 >= _e391) || (_e393 < 0.01f)) {
                break;
            }
            let _e396 = t_2;
            let _e397 = behind;
            let _e399 = grow;
            dt = ((_e396 - _e397) * _e399);
            let _e401 = (*eye_1);
            let _e402 = (*ray_6);
            let _e403 = t_2;
            p_12 = (_e401 + (_e402 * _e403));
            let _e406 = inside_3;
            if (_e406 == 0i) {
                let _e408 = p_12;
                param_117 = _e408;
                param_118 = 0i;
                let _e409 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_117), (&param_118));
                if (_e409.x <= 0f) {
                    let _e412 = dt;
                    let _e413 = t_2;
                    t_2 = (_e413 + _e412);
                } else {
                    inside_3 = 8i;
                    let _e415 = t_2;
                    let _e416 = dt;
                    let _e420 = (*span)[0u];
                    let _e421 = (*offset_1);
                    let _e423 = dt;
                    t_2 = max((_e415 - (0.75f * _e416)), (_e420 + ((_e421 * 0.25f) * _e423)));
                }
                continue;
            }
            let _e427 = dt;
            let _e430 = (*span)[1u];
            let _e431 = t_2;
            dt = min((0.25f * _e427), (_e430 - _e431));
            let _e434 = t_2;
            let _e435 = behind;
            let _e438 = grow;
            let _e440 = t_2;
            t_2 = (_e440 + ((0.25f * (_e434 - _e435)) * _e438));
            let _e442 = p_12;
            param_119 = _e442;
            param_120 = 2i;
            let _e443 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_119), (&param_120));
            here = _e443;
            let _e445 = here[0u];
            density_1 = _e445;
            let _e446 = density_1;
            if (_e446 > 0f) {
                local_23 = 8i;
            } else {
                let _e448 = inside_3;
                local_23 = (_e448 - 1i);
            }
            let _e450 = local_23;
            inside_3 = _e450;
            let _e451 = density_1;
            if (_e451 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e456 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e456);
            let _e459 = sun_1[0u];
            let _e461 = sun_1[1u];
            let _e464 = sun_1[2u];
            if (((_e459 + _e461) + _e464) > 0f) {
                n_3 = 0i;
                loop {
                    let _e467 = n_3;
                    if (_e467 < 6i) {
                        let _e469 = p_12;
                        let _e470 = l_3;
                        let _e471 = at_7;
                        let _e472 = stride;
                        let _e477 = n_3;
                        param_121 = (_e469 + (_e470 * (_e471 + (0.5f * _e472))));
                        param_122 = select(1i, 2i, (_e477 < 2i));
                        let _e480 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_121), (&param_122));
                        let _e482 = stride;
                        let _e484 = depth_2;
                        depth_2 = (_e484 + (_e480.x * _e482));
                        let _e486 = stride;
                        let _e487 = at_7;
                        at_7 = (_e487 + _e486);
                        let _e489 = stride;
                        stride = (_e489 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e491 = n_3;
                        n_3 = (_e491 + 1i);
                    }
                }
            }
            let _e493 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e493))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e498 = sun_1;
            let _e499 = beam;
            let _e500 = round_;
            lit_2 = (_e498 * dot(_e499, _e500));
            let _e505 = unnamed_1.fogData[5i];
            let _e509 = unnamed_1.fogData[52i];
            let _e513 = here[1u];
            let _e519 = lit_2;
            lit_2 = (_e519 + ((_e505.xyz + _e509.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e513))))));
            let _e521 = density_1;
            let _e523 = dt;
            pass_ = exp((-(_e521) * _e523));
            let _e526 = clear;
            let _e527 = pass_;
            share_2 = (_e526 * (1f - _e527));
            let _e530 = share_2;
            let _e531 = lit_2;
            let _e533 = light_1;
            light_1 = (_e533 + (_e531 * _e530));
            let _e535 = share_2;
            let _e536 = p_12;
            let _e537 = (*eye_1);
            let _e540 = far;
            far = (_e540 + (_e535 * distance(_e536, _e537)));
            let _e542 = pass_;
            let _e543 = clear;
            clear = (_e543 * _e542);
            continue;
        } else {
            break;
        }
        continuing {
            let _e545 = k_2;
            k_2 = (_e545 + 1i);
        }
    }
    let _e547 = clear;
    cover_1 = (1f - _e547);
    let _e549 = cover_1;
    if (_e549 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e551 = far;
    let _e552 = cover_1;
    let _e557 = unnamed_1.fogData[49i][2u];
    away = ((_e551 / _e552) / _e557);
    let _e559 = away;
    let _e561 = away;
    let _e564 = away;
    seen_2 = (exp(((-6f * _e559) * _e561)) * (1f - smoothstep(0.75f, 1f, _e564)));
    let _e568 = light_1;
    let _e569 = seen_2;
    let _e570 = (_e568 * _e569);
    let _e571 = cover_1;
    let _e572 = seen_2;
    return vec4<f32>(_e570.x, _e570.y, _e570.z, (1f - (_e571 * _e572)));
}

fn cloudPicture_u0028_vf2_u003b(uv_5: ptr<function, vec2<f32>>) -> vec4<f32> {
    var size_3: vec2<f32>;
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

    let _e252 = textureDimensions(cloudImageTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e252));
    let _e255 = (*uv_5);
    let _e256 = size_3;
    at_8 = ((_e255 * _e256) - vec2(0.5f));
    let _e260 = at_8;
    f_4 = fract(_e260);
    let _e262 = f_4;
    let _e263 = at_8;
    at_8 = (_e263 - _e262);
    let _e265 = f_4;
    g_4 = (vec2(1f) - _e265);
    let _e268 = g_4;
    let _e269 = g_4;
    let _e271 = g_4;
    a_7 = (((_e268 * _e269) * _e271) / vec2(6f));
    let _e275 = f_4;
    let _e277 = f_4;
    let _e279 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e275 * 0.5f) * _e277) * (vec2(2f) - _e279)));
    let _e285 = f_4;
    let _e286 = f_4;
    let _e288 = f_4;
    d_3 = (((_e285 * _e286) * _e288) / vec2(6f));
    let _e292 = a_7;
    let _e295 = b_2;
    let _e297 = d_3;
    c_6 = (((vec2(1f) - _e292) - _e295) - _e297);
    let _e299 = a_7;
    let _e300 = b_2;
    low = (_e299 + _e300);
    let _e302 = c_6;
    let _e303 = d_3;
    high = (_e302 + _e303);
    let _e305 = at_8;
    let _e308 = b_2;
    let _e309 = low;
    let _e312 = size_3;
    first_3 = (((_e305 - vec2(0.5f)) + (_e308 / _e309)) / _e312);
    let _e314 = at_8;
    let _e317 = d_3;
    let _e318 = high;
    let _e321 = size_3;
    second = (((_e314 + vec2(1.5f)) + (_e317 / _e318)) / _e321);
    let _e324 = low[1u];
    let _e326 = low[0u];
    let _e327 = first_3;
    let _e328 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e327, 0f);
    let _e331 = high[0u];
    let _e333 = second[0u];
    let _e335 = first_3[1u];
    let _e337 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e333, _e335), 0f);
    let _e342 = high[1u];
    let _e344 = low[0u];
    let _e346 = first_3[0u];
    let _e348 = second[1u];
    let _e350 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e346, _e348), 0f);
    let _e353 = high[0u];
    let _e354 = second;
    let _e355 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e354, 0f);
    return ((((_e328 * _e326) + (_e337 * _e331)) * _e324) + (((_e350 * _e344) + (_e355 * _e353)) * _e342));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e249 = unnamed_1.fogData[6i][0u];
    let _e251 = (*eye_2)[1u];
    low_1 = (_e249 - _e251);
    let _e253 = low_1;
    let _e257 = unnamed_1.fogData[6i][1u];
    high_1 = (_e253 + _e257);
    let _e260 = (*ray_7)[1u];
    if (abs(_e260) < 0.00001f) {
        let _e263 = low_1;
        let _e265 = high_1;
        if ((_e263 < 0f) && (_e265 > 0f)) {
            let _e271 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e271);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e273 = local_24;
        return _e273;
    }
    let _e274 = low_1;
    let _e276 = (*ray_7)[1u];
    a_8 = (_e274 / _e276);
    let _e278 = high_1;
    let _e280 = (*ray_7)[1u];
    b_3 = (_e278 / _e280);
    let _e282 = a_8;
    let _e283 = b_3;
    let _e286 = a_8;
    let _e287 = b_3;
    let _e292 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e282, _e283), 0f), min(max(_e286, _e287), _e292));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;

    let _e246 = (*p_13);
    q_5 = floor(_e246);
    let _e248 = (*p_13);
    f_5 = fract(_e248);
    let _e250 = f_5;
    let _e251 = f_5;
    let _e253 = f_5;
    f_5 = ((_e250 * _e251) * (vec2(3f) - (_e253 * 2f)));
    let _e258 = q_5;
    param_123 = _e258;
    let _e259 = hash21_u0028_vf2_u003b((&param_123));
    let _e260 = q_5;
    param_124 = (_e260 + vec2<f32>(1f, 0f));
    let _e262 = hash21_u0028_vf2_u003b((&param_124));
    let _e264 = f_5[0u];
    let _e266 = q_5;
    param_125 = (_e266 + vec2<f32>(0f, 1f));
    let _e268 = hash21_u0028_vf2_u003b((&param_125));
    let _e269 = q_5;
    param_126 = (_e269 + vec2<f32>(1f, 1f));
    let _e271 = hash21_u0028_vf2_u003b((&param_126));
    let _e273 = f_5[0u];
    let _e276 = f_5[1u];
    return mix(mix(_e259, _e262, _e264), mix(_e268, _e271, _e273), _e276);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e241 = (*v_1);
    let _e242 = (*q_6);
    let _e244 = (*q_6);
    let _e246 = (*v_1);
    let _e249 = (*q_6)[3u];
    let _e250 = (*v_1);
    return (_e241 + (cross(_e242.xyz, (cross(_e244.xyz, _e246) + (_e250 * _e249))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_25: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_127: vec4<f32>;
    var param_128: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_129: vec2<f32>;
    var param_130: vec2<f32>;

    let _e256 = (*v_2);
    let _e262 = unnamed_1.fogData[((8i + (5i * _e256)) + 0i)];
    sphere = _e262;
    let _e263 = (*v_2);
    let _e269 = unnamed_1.fogData[((8i + (5i * _e263)) + 2i)];
    motion = _e269;
    let _e270 = (*v_2);
    let _e276 = unnamed_1.fogData[((8i + (5i * _e270)) + 4i)];
    box = _e276;
    let _e277 = (*p_14);
    let _e278 = sphere;
    local_25 = (_e277 - _e278.xyz);
    let _e281 = local_25;
    let _e282 = local_25;
    let _e285 = sphere[3u];
    let _e287 = sphere[3u];
    r2_1 = (dot(_e281, _e282) / (_e285 * _e287));
    let _e290 = (*v_2);
    let _e297 = unnamed_1.fogData[((8i + (5i * _e290)) + 1i)][3u];
    density_2 = _e297;
    let _e298 = r2_1;
    let _e300 = density_2;
    if ((_e298 >= 1f) || (_e300 <= 0f)) {
        return 0f;
    }
    let _e304 = box[0u];
    if (_e304 > 0f) {
        let _e306 = box;
        let _e308 = (*v_2);
        let _e314 = unnamed_1.fogData[((8i + (5i * _e308)) + 3i)];
        param_127 = _e314;
        let _e315 = local_25;
        param_128 = _e315;
        let _e316 = turn_u0028_vf4_u003b_vf3_u003b((&param_127), (&param_128));
        inside_4 = (_e306.xyz - abs(_e316));
        let _e319 = inside_4;
        if any((_e319 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e322 = box;
        let _e325 = box[3u];
        let _e330 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e322.xyz, vec3(_e325)), vec3(0.000001f)), _e330);
        let _e333 = edge_2[0u];
        let _e335 = edge_2[1u];
        let _e338 = edge_2[2u];
        let _e340 = density_2;
        density_2 = (_e340 * ((_e333 * _e335) * _e338));
    } else {
        let _e342 = r2_1;
        let _e344 = r2_1;
        let _e347 = density_2;
        density_2 = (_e347 * ((1f - _e342) * (1f - _e344)));
    }
    let _e350 = motion[3u];
    if (_e350 > 0f) {
        let _e352 = local_25;
        let _e353 = motion;
        let _e355 = (*time_2);
        let _e359 = sphere[3u];
        w = ((_e352 - (_e353.xyz * _e355)) * (3f / _e359));
        let _e362 = w;
        param_129 = (_e362.xz + vec2(1.7f));
        let _e366 = noise2_u0028_vf2_u003b((&param_129));
        let _e367 = w;
        param_130 = ((_e367.xy * 1.3f) + vec2(4.1f));
        let _e372 = noise2_u0028_vf2_u003b((&param_130));
        billow = (0.5f * (_e366 + _e372));
        let _e375 = billow;
        let _e379 = motion[3u];
        let _e381 = density_2;
        density_2 = (_e381 * mix(1f, (0.3f + (1.4f * _e375)), _e379));
    }
    let _e383 = density_2;
    return _e383;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e240 = (*p_15);
    (*p_15) = fract((_e240 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e243 = (*p_15);
    let _e244 = (*p_15);
    let _e249 = (*p_15);
    (*p_15) = (_e249 + vec3(dot(_e243, (_e244.yzx + vec3(33.33f)))));
    let _e253 = (*p_15)[0u];
    let _e255 = (*p_15)[1u];
    let _e258 = (*p_15)[2u];
    return fract(((_e253 + _e255) * _e258));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var high_2: vec4<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var c_7: vec4<f32>;

    let _e253 = (*p_16);
    q_7 = floor(_e253);
    let _e255 = (*p_16);
    f_6 = fract(_e255);
    let _e257 = f_6;
    let _e258 = f_6;
    let _e260 = f_6;
    f_6 = ((_e257 * _e258) * (vec3(3f) - (_e260 * 2f)));
    let _e265 = q_7;
    param_131 = _e265;
    let _e266 = hash31_u0028_vf3_u003b((&param_131));
    let _e267 = q_7;
    param_132 = (_e267 + vec3<f32>(1f, 0f, 0f));
    let _e269 = hash31_u0028_vf3_u003b((&param_132));
    let _e270 = q_7;
    param_133 = (_e270 + vec3<f32>(0f, 1f, 0f));
    let _e272 = hash31_u0028_vf3_u003b((&param_133));
    let _e273 = q_7;
    param_134 = (_e273 + vec3<f32>(1f, 1f, 0f));
    let _e275 = hash31_u0028_vf3_u003b((&param_134));
    low_2 = vec4<f32>(_e266, _e269, _e272, _e275);
    let _e277 = q_7;
    param_135 = (_e277 + vec3<f32>(0f, 0f, 1f));
    let _e279 = hash31_u0028_vf3_u003b((&param_135));
    let _e280 = q_7;
    param_136 = (_e280 + vec3<f32>(1f, 0f, 1f));
    let _e282 = hash31_u0028_vf3_u003b((&param_136));
    let _e283 = q_7;
    param_137 = (_e283 + vec3<f32>(0f, 1f, 1f));
    let _e285 = hash31_u0028_vf3_u003b((&param_137));
    let _e286 = q_7;
    param_138 = (_e286 + vec3<f32>(1f, 1f, 1f));
    let _e288 = hash31_u0028_vf3_u003b((&param_138));
    high_2 = vec4<f32>(_e279, _e282, _e285, _e288);
    let _e290 = low_2;
    let _e291 = high_2;
    let _e293 = f_6[2u];
    c_7 = mix(_e290, _e291, vec4(_e293));
    let _e297 = c_7[0u];
    let _e299 = c_7[1u];
    let _e301 = f_6[0u];
    let _e304 = c_7[2u];
    let _e306 = c_7[3u];
    let _e308 = f_6[0u];
    let _e311 = f_6[1u];
    return mix(mix(_e297, _e299, _e301), mix(_e304, _e306, _e308), _e311);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e245 = unnamed_1.fogData[53i][3u];
    let _e248 = (*at_9)[0u];
    let _e253 = (*at_9)[1u];
    let _e255 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e245) + (_e248 >> u32(1i))), _e253), 0i);
    pair = _e255;
    let _e257 = (*at_9)[0u];
    if ((_e257 & 1i) == 0i) {
        let _e260 = pair;
        local_26 = _e260.xy;
    } else {
        let _e262 = pair;
        local_26 = _e262.zw;
    }
    let _e264 = local_26;
    return _e264;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_139: vec2<i32>;
    var param_140: vec2<i32>;
    var param_141: vec2<i32>;
    var param_142: vec2<i32>;
    var phi_3148_: bool;

    let _e248 = (*p_17);
    let _e251 = unnamed_1.fogData[53i];
    let _e257 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e248 - _e251.xy) * _e257);
    let _e262 = unnamed_1.fogData[57i][2u];
    last = (_e262 - 1f);
    let _e264 = at_10;
    let _e266 = any((_e264 < vec2<f32>(0f, 0f)));
    phi_3148_ = _e266;
    if !(_e266) {
        let _e268 = at_10;
        let _e269 = last;
        phi_3148_ = any((_e268 >= vec2(_e269)));
    }
    let _e274 = phi_3148_;
    if _e274 {
        return vec2<f32>(0f, 0f);
    }
    let _e275 = at_10;
    q_8 = vec2<i32>(_e275);
    let _e277 = at_10;
    let _e278 = q_8;
    f_7 = (_e277 - vec2<f32>(_e278));
    let _e281 = q_8;
    param_139 = _e281;
    let _e282 = mistPoint_u0028_vi2_u003b((&param_139));
    let _e283 = q_8;
    param_140 = (_e283 + vec2<i32>(1i, 0i));
    let _e285 = mistPoint_u0028_vi2_u003b((&param_140));
    let _e287 = f_7[0u];
    let _e290 = q_8;
    param_141 = (_e290 + vec2<i32>(0i, 1i));
    let _e292 = mistPoint_u0028_vi2_u003b((&param_141));
    let _e293 = q_8;
    param_142 = (_e293 + vec2<i32>(1i, 1i));
    let _e295 = mistPoint_u0028_vi2_u003b((&param_142));
    let _e297 = f_7[0u];
    let _e301 = f_7[1u];
    return mix(mix(_e282, _e285, vec2(_e287)), mix(_e292, _e295, vec2(_e297)), vec2(_e301));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_143: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_144: vec3<f32>;
    var fine: f32;
    var param_145: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_4: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off: f32;
    var phi_3228_: bool;

    let _e263 = unnamed_1.fogData[54i][2u];
    if (_e263 <= 0f) {
        return 0f;
    }
    let _e265 = (*p_18);
    param_143 = _e265.xz;
    let _e267 = mistAt_u0028_vf2_u003b((&param_143));
    here_1 = _e267;
    let _e271 = unnamed_1.fogData[54i][1u];
    soft = _e271;
    let _e275 = unnamed_1.fogData[54i][3u];
    uneven = _e275;
    let _e277 = here_1[0u];
    let _e281 = unnamed_1.fogData[54i][0u];
    let _e284 = (*p_18)[1u];
    below = ((_e277 + _e281) - _e284);
    let _e287 = here_1[1u];
    let _e288 = (_e287 <= 0f);
    phi_3228_ = _e288;
    if !(_e288) {
        let _e290 = below;
        let _e291 = uneven;
        let _e293 = soft;
        phi_3228_ = (_e290 <= (-(_e291) * _e293));
    }
    let _e297 = phi_3228_;
    if _e297 {
        return 0f;
    }
    let _e301 = unnamed_1.fogData[54i][2u];
    let _e303 = here_1[1u];
    density_3 = (_e301 * _e303);
    let _e305 = uneven;
    if (_e305 > 0f) {
        let _e308 = (*p_18)[0u];
        let _e310 = (*p_18)[1u];
        let _e313 = (*p_18)[2u];
        let _e318 = unnamed_1.fogData[55i][2u];
        let _e323 = unnamed_1.fogData[55i][0u];
        let _e327 = unnamed_1.fogData[55i][3u];
        let _e331 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e308, (2.2f * _e310), _e313) * _e318) - vec3<f32>(_e323, _e327, _e331));
        let _e334 = w_1;
        param_144 = _e334;
        let _e335 = noise3_u0028_vf3_u003b((&param_144));
        broad = _e335;
        let _e336 = w_1;
        let _e338 = broad;
        let _e343 = unnamed_1.fogData[55i][3u];
        param_145 = ((_e336 * 2.7f) + vec3<f32>((3.1f + _e338), (0.6f * _e343), 7.7f));
        let _e347 = noise3_u0028_vf3_u003b((&param_145));
        fine = _e347;
        let _e348 = broad;
        let _e350 = fine;
        billow_1 = ((0.65f * _e348) + (0.35f * _e350));
        let _e353 = uneven;
        let _e354 = soft;
        let _e356 = billow_1;
        let _e360 = below;
        below = (_e360 + ((_e353 * _e354) * ((2.4f * _e356) - 1.4f)));
        let _e362 = billow_1;
        let _e365 = uneven;
        let _e367 = density_3;
        density_3 = (_e367 * mix(1f, (smoothstep(0.22f, 0.72f, _e362) * 1.5f), _e365));
    }
    let _e369 = soft;
    let _e370 = below;
    let _e372 = density_3;
    density_3 = (_e372 * smoothstep(0f, _e369, _e370));
    let _e377 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e377);
    i_6 = 0i;
    loop {
        let _e379 = i_6;
        if (_e379 < 6i) {
            let _e381 = i_6;
            let _e382 = wakes;
            if (_e381 >= _e382) {
                break;
            }
            let _e384 = i_6;
            let _e390 = unnamed_1.fogData[((56i + (2i * _e384)) + 0i)];
            way = _e390;
            let _e391 = i_6;
            let _e397 = unnamed_1.fogData[((56i + (2i * _e391)) + 1i)];
            size_4 = _e397;
            let _e398 = way;
            let _e400 = way;
            along_1 = (_e398.zw - _e400.xy);
            let _e403 = (*p_18);
            let _e405 = way;
            from_ = (_e403.xz - _e405.xy);
            let _e408 = from_;
            let _e409 = along_1;
            let _e411 = along_1;
            let _e412 = along_1;
            t_3 = clamp((dot(_e408, _e409) / max(dot(_e411, _e412), 0.000001f)), 0f, 1f);
            let _e417 = from_;
            let _e418 = along_1;
            let _e419 = t_3;
            let _e424 = size_4[0u];
            off = (length((_e417 - (_e418 * _e419))) / _e424);
            let _e427 = size_4[1u];
            let _e428 = t_3;
            let _e432 = off;
            let _e437 = density_3;
            density_3 = (_e437 * (1f - ((_e427 * (1f - (0.8f * _e428))) * (1f - smoothstep(0.35f, 1f, _e432)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e439 = i_6;
            i_6 = (_e439 + 1i);
        }
    }
    let _e441 = density_3;
    return _e441;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_5: vec3<f32>;
    var from_1: vec3<f32>;
    var param_146: vec4<f32>;
    var param_147: vec3<f32>;
    var along_2: vec3<f32>;
    var param_148: vec4<f32>;
    var param_149: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near: vec3<f32>;
    var far_1: vec3<f32>;

    let _e254 = (*v_3);
    let _e260 = unnamed_1.fogData[((8i + (5i * _e254)) + 4i)];
    size_5 = _e260.xyz;
    let _e262 = (*v_3);
    let _e266 = (*eye_3);
    let _e267 = (*v_3);
    let _e273 = unnamed_1.fogData[((8i + (5i * _e267)) + 0i)];
    let _e278 = unnamed_1.fogData[((8i + (5i * _e262)) + 3i)];
    param_146 = _e278;
    param_147 = (_e266 - _e273.xyz);
    let _e279 = turn_u0028_vf4_u003b_vf3_u003b((&param_146), (&param_147));
    from_1 = _e279;
    let _e280 = (*v_3);
    let _e286 = unnamed_1.fogData[((8i + (5i * _e280)) + 3i)];
    param_148 = _e286;
    let _e287 = (*ray_8);
    param_149 = _e287;
    let _e288 = turn_u0028_vf4_u003b_vf3_u003b((&param_148), (&param_149));
    along_2 = _e288;
    let _e289 = along_2;
    let _e290 = along_2;
    along_2 = select(_e289, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e290) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e294 = size_5;
    let _e296 = from_1;
    let _e298 = along_2;
    a_9 = ((-(_e294) - _e296) / _e298);
    let _e300 = size_5;
    let _e301 = from_1;
    let _e303 = along_2;
    b_4 = ((_e300 - _e301) / _e303);
    let _e305 = a_9;
    let _e306 = b_4;
    near = min(_e305, _e306);
    let _e308 = a_9;
    let _e309 = b_4;
    far_1 = max(_e308, _e309);
    let _e312 = near[0u];
    let _e314 = near[1u];
    let _e317 = near[2u];
    let _e321 = far_1[0u];
    let _e323 = far_1[1u];
    let _e326 = far_1[2u];
    let _e327 = (*limit_1);
    return vec2<f32>(max(max(_e312, _e314), max(_e317, 0f)), min(min(_e321, _e323), min(_e326, _e327)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_150: i32;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: f32;

    let _e250 = (*limit_2);
    span_1 = vec2<f32>(_e250, 0f);
    v_4 = 0i;
    loop {
        let _e252 = v_4;
        if (_e252 < 8i) {
            let _e254 = v_4;
            let _e255 = (*volumes);
            if (_e254 >= _e255) {
                break;
            }
            let _e257 = v_4;
            let _e264 = unnamed_1.fogData[((8i + (5i * _e257)) + 4i)][0u];
            if (_e264 <= 0f) {
                continue;
            }
            let _e266 = v_4;
            param_150 = _e266;
            let _e267 = (*eye_4);
            param_151 = _e267;
            let _e268 = (*ray_9);
            param_152 = _e268;
            let _e269 = (*limit_2);
            param_153 = _e269;
            let _e270 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_150), (&param_151), (&param_152), (&param_153));
            part_1 = _e270;
            let _e272 = part_1[1u];
            let _e274 = part_1[0u];
            if (_e272 > _e274) {
                let _e277 = span_1[0u];
                let _e279 = part_1[0u];
                let _e282 = span_1[1u];
                let _e284 = part_1[1u];
                span_1 = vec2<f32>(min(_e277, _e279), max(_e282, _e284));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e287 = v_4;
            v_4 = (_e287 + 1i);
        }
    }
    let _e289 = span_1;
    return _e289;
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

    let _e253 = unnamed_1.fogData[3i][1u];
    k_3 = _e253;
    let _e255 = (*eye_5)[1u];
    let _e259 = unnamed_1.fogData[3i][0u];
    from_2 = (_e255 - _e259);
    let _e262 = (*ray_10)[1u];
    let _e263 = (*t_4);
    rise_1 = (_e262 * _e263);
    let _e265 = from_2;
    let _e266 = rise_1;
    to = (_e265 + _e266);
    let _e268 = rise_1;
    let _e270 = k_3;
    if ((abs(_e268) * _e270) < 0.01f) {
        let _e276 = unnamed_1.fogData[2i][3u];
        let _e277 = k_3;
        let _e279 = from_2;
        let _e280 = rise_1;
        let _e287 = (*t_4);
        return ((_e276 * exp((-(_e277) * max((_e279 + (0.5f * _e280)), 0f)))) * _e287);
    }
    let _e289 = from_2;
    if (_e289 > 0f) {
        let _e291 = k_3;
        let _e293 = from_2;
        let _e297 = k_3;
        local_27 = ((1f - exp((-(_e291) * _e293))) / _e297);
    } else {
        let _e299 = from_2;
        local_27 = _e299;
    }
    let _e300 = local_27;
    a_10 = _e300;
    let _e301 = to;
    if (_e301 > 0f) {
        let _e303 = k_3;
        let _e305 = to;
        let _e309 = k_3;
        local_28 = ((1f - exp((-(_e303) * _e305))) / _e309);
    } else {
        let _e311 = to;
        local_28 = _e311;
    }
    let _e312 = local_28;
    b_5 = _e312;
    let _e316 = unnamed_1.fogData[2i][3u];
    let _e317 = b_5;
    let _e318 = a_10;
    let _e322 = (*ray_10)[1u];
    return ((_e316 * (_e317 - _e318)) / _e322);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e248 = (*from_3);
    let _e249 = (*ray_11);
    t_5 = -(dot(_e248, _e249));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e252 = n_4;
        if (_e252 < 3i) {
            let _e254 = (*from_3);
            let _e255 = (*ray_11);
            let _e256 = t_5;
            p_19 = (_e254 + (_e255 * _e256));
            let _e259 = (*side_4);
            let _e260 = p_19;
            let _e261 = (*side_4);
            let _e263 = (*side_4);
            let _e264 = (*side_4);
            let _e269 = (*rise_2);
            let _e270 = p_19;
            let _e271 = (*rise_2);
            let _e273 = (*rise_2);
            let _e274 = (*rise_2);
            q_9 = ((_e259 * clamp((dot(_e260, _e261) / dot(_e263, _e264)), -1f, 1f)) + (_e269 * clamp((dot(_e270, _e271) / dot(_e273, _e274)), -1f, 1f)));
            let _e280 = q_9;
            let _e281 = (*from_3);
            let _e283 = (*ray_11);
            t_5 = dot((_e280 - _e281), _e283);
            let _e285 = (*from_3);
            let _e286 = (*ray_11);
            let _e287 = t_5;
            let _e290 = q_9;
            apart = length(((_e285 + (_e286 * _e287)) - _e290));
            continue;
        } else {
            break;
        }
        continuing {
            let _e293 = n_4;
            n_4 = (_e293 + 1i);
        }
    }
    let _e295 = t_5;
    let _e296 = apart;
    return vec2<f32>(_e295, _e296);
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

    let _e257 = (*axis_2);
    let _e258 = (*ray_12);
    along_3 = dot(_e257, _e258);
    let _e260 = (*axis_2);
    let _e261 = (*from_4);
    start = dot(_e260, _e261);
    let _e263 = (*cosine);
    let _e264 = (*cosine);
    c2_ = (_e263 * _e264);
    let _e266 = along_3;
    let _e267 = along_3;
    let _e269 = c2_;
    a_11 = ((_e266 * _e267) - _e269);
    let _e271 = along_3;
    let _e272 = start;
    let _e274 = c2_;
    let _e275 = (*ray_12);
    let _e276 = (*from_4);
    b_6 = ((_e271 * _e272) - (_e274 * dot(_e275, _e276)));
    let _e280 = start;
    let _e281 = start;
    let _e283 = c2_;
    let _e284 = (*from_4);
    let _e285 = (*from_4);
    c_8 = ((_e280 * _e281) - (_e283 * dot(_e284, _e285)));
    let _e289 = a_11;
    if (abs(_e289) < 0.00001f) {
        let _e292 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e292 < 0f));
    }
    let _e295 = b_6;
    let _e296 = b_6;
    let _e298 = a_11;
    let _e299 = c_8;
    root = ((_e295 * _e296) - (_e298 * _e299));
    let _e302 = root;
    if (_e302 <= 0f) {
        let _e304 = a_11;
        let _e306 = (*span_2);
        return select(_e306, vec2<f32>(1f, 0f), vec2((_e304 < 0f)));
    }
    let _e309 = root;
    root = sqrt(_e309);
    let _e311 = b_6;
    let _e313 = root;
    let _e315 = a_11;
    first_4 = ((-(_e311) - _e313) / _e315);
    let _e317 = b_6;
    let _e319 = root;
    let _e321 = a_11;
    second_1 = ((-(_e317) + _e319) / _e321);
    let _e323 = first_4;
    let _e324 = second_1;
    lo_1 = min(_e323, _e324);
    let _e326 = first_4;
    let _e327 = second_1;
    hi_1 = max(_e326, _e327);
    let _e329 = a_11;
    if (_e329 < 0f) {
        let _e331 = start;
        let _e332 = along_3;
        let _e334 = lo_1;
        let _e335 = hi_1;
        if ((_e331 + ((_e332 * 0.5f) * (_e334 + _e335))) > 0f) {
            let _e341 = (*span_2)[0u];
            let _e342 = lo_1;
            let _e345 = (*span_2)[1u];
            let _e346 = hi_1;
            local_29 = vec2<f32>(max(_e341, _e342), min(_e345, _e346));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e349 = local_29;
        return _e349;
    }
    let _e350 = along_3;
    if (_e350 > 0f) {
        let _e353 = (*span_2)[0u];
        let _e354 = hi_1;
        let _e357 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e353, _e354), _e357);
    } else {
        let _e360 = (*span_2)[0u];
        let _e362 = (*span_2)[1u];
        let _e363 = lo_1;
        local_30 = vec2<f32>(_e360, min(_e362, _e363));
    }
    let _e366 = local_30;
    return _e366;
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
    var param_154: i32;
    var entry_1: vec2<f32>;
    var local_33: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_34: i32;
    var param_155: i32;
    var source_1: vec4<f32>;
    var param_156: i32;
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
    var param_157: i32;
    var intensity_1: vec4<f32>;
    var param_158: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_36: vec4<f32>;
    var param_159: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_160: i32;
    var param_161: vec2<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_166: i32;
    var param_167: i32;
    var nearest: vec2<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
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
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: f32;
    var angle_3: f32;
    var local_42: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_43: f32;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: f32;
    var local_44: f32;
    var open: bool;
    var local_45: f32;
    var param_180: vec3<f32>;
    var param_181: i32;
    var local_46: f32;
    var param_182: vec3<f32>;
    var param_183: i32;
    var param_184: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_47: f32;
    var local_48: f32;
    var after: f32;
    var local_49: f32;
    var thicker: f32;
    var local_50: f32;
    var param_185: f32;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: f32;
    var param_189: f32;
    var indexable: array<f32, 5>;
    var param_190: i32;
    var param_191: f32;
    var param_192: f32;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var phi_4442_: bool;
    var phi_4677_: bool;
    var phi_5129_: bool;

    let _e385 = unnamed.localLights[1i];
    grid_1 = _e385;
    let _e388 = unnamed.localLights[2i];
    slices_1 = _e388;
    let _e392 = unnamed_1.fogData[3i][2u];
    g_5 = _e392;
    let _e396 = unnamed_1.fogData[3i][1u];
    k_4 = _e396;
    let _e398 = (*eye_6)[1u];
    let _e402 = unnamed_1.fogData[3i][0u];
    low_3 = (_e398 - _e402);
    let _e404 = low_3;
    if (_e404 > 0f) {
        let _e406 = k_4;
        let _e408 = low_3;
        let _e412 = k_4;
        local_31 = ((1f - exp((-(_e406) * _e408))) / _e412);
    } else {
        let _e414 = low_3;
        local_31 = _e414;
    }
    let _e415 = local_31;
    below_1 = _e415;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e419 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e419) / 2i)), 8i, 40i);
    let _e427 = unnamed.localLights[0i][0u];
    few = (_e427 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e429 = slice_1;
        let _e430 = few;
        if _e430 {
            local_32 = 1i;
        } else {
            let _e432 = grid_1[2u];
            local_32 = i32(_e432);
        }
        let _e434 = local_32;
        if (_e429 < _e434) {
            first_5 = 0i;
            let _e439 = unnamed.localLights[0i][0u];
            count_3 = i32(_e439);
            let _e441 = few;
            if !(_e441) {
                let _e443 = slice_1;
                let _e444 = (_e443 > 0i);
                phi_4442_ = _e444;
                if _e444 {
                    let _e446 = slices_1[0u];
                    let _e447 = slice_1;
                    let _e450 = slices_1[1u];
                    let _e454 = (*limit_3);
                    phi_4442_ = ((_e446 * exp((f32(_e447) / _e450))) > _e454);
                }
                let _e457 = phi_4442_;
                if _e457 {
                    break;
                }
                let _e458 = slice_1;
                let _e460 = grid_1[1u];
                let _e464 = (*tile_3)[1u];
                let _e467 = grid_1[0u];
                let _e471 = (*tile_3)[0u];
                cluster_1 = ((((_e458 * i32(_e460)) + _e464) * i32(_e467)) + _e471);
                let _e474 = grid_1[3u];
                let _e476 = cluster_1;
                param_154 = (i32(_e474) + (_e476 / 2i));
                let _e479 = lightTexel_u0028_i1_u003b((&param_154));
                ranges_1 = _e479;
                let _e480 = cluster_1;
                if ((_e480 & 1i) == 0i) {
                    let _e483 = ranges_1;
                    local_33 = _e483.xy;
                } else {
                    let _e485 = ranges_1;
                    local_33 = _e485.zw;
                }
                let _e487 = local_33;
                entry_1 = _e487;
                let _e489 = entry_1[0u];
                first_5 = i32(_e489);
                let _e492 = entry_1[1u];
                count_3 = i32(_e492);
            }
            m = 0i;
            loop {
                let _e494 = m;
                let _e495 = count_3;
                if (_e494 < _e495) {
                    let _e497 = first_5;
                    let _e498 = m;
                    item_1 = (_e497 + _e498);
                    let _e500 = few;
                    if _e500 {
                        let _e501 = item_1;
                        local_34 = _e501;
                    } else {
                        let _e503 = slices_1[2u];
                        let _e505 = item_1;
                        param_155 = (i32(_e503) + (_e505 / 4i));
                        let _e508 = lightTexel_u0028_i1_u003b((&param_155));
                        let _e509 = item_1;
                        let _e510 = (_e509 & 3i);
                        local_34 = i32(select(select(select(_e508[0i], _e508[1i], (1i == _e510)), _e508[2i], (2i == _e510)), _e508[3i], (3i == _e510)));
                    }
                    let _e526 = local_34;
                    i_7 = _e526;
                    let _e527 = i_7;
                    param_156 = (4i * _e527);
                    let _e529 = lightTexel_u0028_i1_u003b((&param_156));
                    source_1 = _e529;
                    let _e530 = (*eye_6);
                    let _e531 = source_1;
                    from_5 = (_e530 - _e531.xyz);
                    let _e534 = from_5;
                    let _e535 = (*ray_13);
                    middle = -(dot(_e534, _e535));
                    let _e539 = source_1[3u];
                    let _e541 = source_1[3u];
                    r2_2 = (_e539 * _e541);
                    let _e543 = from_5;
                    let _e544 = from_5;
                    let _e546 = middle;
                    let _e547 = middle;
                    near2_ = max((dot(_e543, _e544) - (_e546 * _e547)), 0f);
                    let _e551 = near2_;
                    let _e552 = r2_2;
                    if (_e551 >= _e552) {
                        continue;
                    }
                    let _e554 = r2_2;
                    let _e555 = near2_;
                    reach_1 = sqrt((_e554 - _e555));
                    let _e558 = middle;
                    let _e559 = reach_1;
                    let _e562 = middle;
                    let _e563 = reach_1;
                    let _e565 = (*limit_3);
                    span_3 = vec2<f32>(max((_e558 - _e559), 0f), min((_e562 + _e563), _e565));
                    let _e569 = span_3[1u];
                    let _e571 = span_3[0u];
                    if (_e569 <= _e571) {
                        continue;
                    }
                    let _e573 = few;
                    if !(_e573) {
                        let _e576 = span_3[0u];
                        let _e578 = span_3[1u];
                        enter = mix(_e576, _e578, 0.001f);
                        let _e580 = enter;
                        let _e582 = slices_1[0u];
                        if (_e580 <= _e582) {
                            local_35 = 0i;
                        } else {
                            let _e584 = enter;
                            let _e586 = slices_1[0u];
                            let _e590 = slices_1[1u];
                            local_35 = i32(floor((log((_e584 / _e586)) * _e590)));
                        }
                        let _e594 = local_35;
                        home = _e594;
                        let _e595 = home;
                        let _e596 = slice_1;
                        if (_e595 != _e596) {
                            continue;
                        }
                    }
                    let _e598 = i_7;
                    param_157 = ((4i * _e598) + 3i);
                    let _e601 = lightTexel_u0028_i1_u003b((&param_157));
                    settings_1 = _e601;
                    let _e602 = i_7;
                    param_158 = ((4i * _e602) + 1i);
                    let _e605 = lightTexel_u0028_i1_u003b((&param_158));
                    intensity_1 = _e605;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e607 = settings_1[2u];
                    if (_e607 <= 0f) {
                        continue;
                    }
                    let _e610 = intensity_1[3u];
                    spot = (_e610 > 0.5f);
                    let _e613 = grid_1[3u];
                    let _e615 = i_7;
                    let _e619 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e613) + (3i * (_e615 - i32(_e619))));
                    let _e625 = intensity_1[3u];
                    if (abs((_e625 - 0.5f)) > 1f) {
                        let _e629 = moreAt;
                        param_159 = _e629;
                        let _e630 = lightTexel_u0028_i1_u003b((&param_159));
                        local_36 = _e630;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e631 = local_36;
                    more_2 = _e631;
                    let _e633 = more_2[1u];
                    own = _e633;
                    let _e634 = spot;
                    phi_4677_ = _e634;
                    if _e634 {
                        let _e636 = more_2[2u];
                        phi_4677_ = (_e636 > 0f);
                    }
                    let _e639 = phi_4677_;
                    area = _e639;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e640 = spot;
                    if _e640 {
                        let _e641 = i_7;
                        param_160 = ((4i * _e641) + 2i);
                        let _e644 = lightTexel_u0028_i1_u003b((&param_160));
                        cone_1 = _e644;
                        let _e646 = cone_1[3u];
                        if (_e646 > 0f) {
                            let _e648 = span_3;
                            param_161 = _e648;
                            let _e649 = from_5;
                            param_162 = _e649;
                            let _e650 = (*ray_13);
                            param_163 = _e650;
                            let _e651 = cone_1;
                            param_164 = _e651.xyz;
                            let _e654 = cone_1[3u];
                            param_165 = _e654;
                            let _e655 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
                            span_3 = _e655;
                        }
                        let _e657 = span_3[1u];
                        let _e659 = span_3[0u];
                        if (_e657 <= _e659) {
                            continue;
                        }
                    }
                    let _e661 = near2_;
                    h_3 = max(sqrt(_e661), 0.1f);
                    shift = 0f;
                    let _e664 = area;
                    if _e664 {
                        let _e665 = cone_1;
                        let _e667 = (*ray_13);
                        along_4 = dot(_e665.xyz, _e667);
                        let _e669 = cone_1;
                        let _e671 = from_5;
                        plane = -(dot(_e669.xyz, _e671));
                        let _e674 = along_4;
                        if (abs(_e674) < 0.00001f) {
                            let _e677 = plane;
                            if (_e677 > 0f) {
                                continue;
                            }
                        } else {
                            let _e679 = along_4;
                            if (_e679 > 0f) {
                                let _e682 = span_3[0u];
                                let _e683 = plane;
                                let _e684 = along_4;
                                span_3[0u] = max(_e682, (_e683 / _e684));
                            } else {
                                let _e689 = span_3[1u];
                                let _e690 = plane;
                                let _e691 = along_4;
                                span_3[1u] = min(_e689, (_e690 / _e691));
                            }
                        }
                        let _e696 = span_3[1u];
                        let _e698 = span_3[0u];
                        if (_e696 <= _e698) {
                            continue;
                        }
                        let _e700 = moreAt;
                        param_166 = (_e700 + 1i);
                        let _e702 = lightTexel_u0028_i1_u003b((&param_166));
                        side_5 = _e702.xyz;
                        let _e704 = moreAt;
                        param_167 = (_e704 + 2i);
                        let _e706 = lightTexel_u0028_i1_u003b((&param_167));
                        rise_3 = _e706.xyz;
                        let _e708 = from_5;
                        param_168 = _e708;
                        let _e709 = (*ray_13);
                        param_169 = _e709;
                        let _e710 = side_5;
                        param_170 = _e710;
                        let _e711 = rise_3;
                        param_171 = _e711;
                        let _e712 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_168), (&param_169), (&param_170), (&param_171));
                        nearest = _e712;
                        let _e714 = nearest[0u];
                        let _e715 = middle;
                        shift = (_e714 - _e715);
                        let _e718 = nearest[0u];
                        middle = _e718;
                        let _e720 = nearest[1u];
                        let _e721 = side_5;
                        let _e723 = rise_3;
                        h_3 = max(max(_e720, min(length(_e721), length(_e723))), 0.1f);
                    }
                    let _e729 = span_3[0u];
                    let _e730 = middle;
                    let _e732 = h_3;
                    a_12 = atan(((_e729 - _e730) / _e732));
                    let _e736 = span_3[1u];
                    let _e737 = middle;
                    let _e739 = h_3;
                    b_7 = atan(((_e736 - _e737) / _e739));
                    let _e742 = a_12;
                    let _e743 = b_7;
                    center_1 = tan((0.5f * (_e742 + _e743)));
                    let _e747 = b_7;
                    let _e748 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e747 - _e748))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e754 = settings_1[1u];
                    if (_e754 > 0.5f) {
                        let _e756 = taps;
                        local_37 = (5i + _e756);
                    } else {
                        local_37 = 5i;
                    }
                    let _e758 = local_37;
                    last_1 = _e758;
                    n_5 = 0i;
                    loop {
                        let _e759 = n_5;
                        let _e760 = last_1;
                        if (_e759 < _e760) {
                            let _e762 = n_5;
                            if (_e762 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e764 = n_5;
                                if (_e764 == 0i) {
                                    let _e767 = sides[1u];
                                    local_39 = -(_e767);
                                } else {
                                    let _e769 = n_5;
                                    if (_e769 == 1i) {
                                        let _e772 = sides[0u];
                                        local_40 = -(_e772);
                                    } else {
                                        let _e774 = n_5;
                                        if (_e774 == 3i) {
                                            let _e777 = sides[0u];
                                            local_41 = _e777;
                                        } else {
                                            let _e779 = sides[1u];
                                            local_41 = _e779;
                                        }
                                        let _e780 = local_41;
                                        local_40 = _e780;
                                    }
                                    let _e781 = local_40;
                                    local_39 = _e781;
                                }
                                let _e782 = local_39;
                                local_38 = _e782;
                            }
                            let _e783 = local_38;
                            place_1 = _e783;
                            let _e784 = n_5;
                            if (_e784 >= 5i) {
                                let _e786 = b_7;
                                let _e787 = a_12;
                                let _e789 = n_5;
                                let _e792 = (*offset_2);
                                let _e794 = taps;
                                place_1 = tan(((_e786 - _e787) * (((f32((_e789 - 5i)) + _e792) / f32(_e794)) - 0.5f)));
                            }
                            let _e800 = h_3;
                            let _e801 = center_1;
                            let _e802 = place_1;
                            let _e805 = center_1;
                            let _e806 = place_1;
                            x_3 = ((_e800 * (_e801 + _e802)) / (1f - (_e805 * _e806)));
                            let _e810 = middle;
                            let _e811 = x_3;
                            t_6 = (_e810 + _e811);
                            let _e813 = x_3;
                            let _e814 = shift;
                            y_4 = (_e813 + _e814);
                            let _e816 = near2_;
                            let _e817 = y_4;
                            let _e818 = y_4;
                            d2_3 = max((_e816 + (_e817 * _e818)), 0.00000001f);
                            let _e822 = d2_3;
                            let _e823 = r2_2;
                            ratio_2 = min((_e822 / _e823), 1f);
                            let _e826 = y_4;
                            let _e828 = d2_3;
                            cosine_1 = (-(_e826) * inverseSqrt(_e828));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e831 = (*eye_6);
                            let _e832 = (*ray_13);
                            let _e833 = t_6;
                            p_20 = (_e831 + (_e832 * _e833));
                            let _e836 = ratio_2;
                            let _e837 = ratio_2;
                            let _e840 = ratio_2;
                            let _e841 = ratio_2;
                            let _e845 = h_3;
                            let _e846 = h_3;
                            let _e848 = x_3;
                            let _e849 = x_3;
                            let _e853 = h_3;
                            let _e854 = d2_3;
                            light_2 = ((((1f - (_e836 * _e837)) * (1f - (_e840 * _e841))) * ((_e845 * _e846) + (_e848 * _e849))) / (_e853 * max(_e854, 0.01f)));
                            let _e858 = own;
                            if (_e858 != 0f) {
                                let _e860 = d2_3;
                                let _e862 = own;
                                let _e864 = light_2;
                                light_2 = (_e864 * pow(max(_e860, 0.0001f), _e862));
                            }
                            let _e866 = area;
                            if _e866 {
                                let _e867 = p_20;
                                let _e868 = source_1;
                                param_172 = (_e867 - _e868.xyz);
                                let _e871 = cone_1;
                                param_173 = _e871.xyz;
                                let _e873 = side_5;
                                param_174 = _e873;
                                let _e874 = rise_3;
                                param_175 = _e874;
                                let _e876 = more_2[2u];
                                param_176 = _e876;
                                let _e877 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
                                glow_2 = _e877;
                                let _e878 = d2_3;
                                let _e881 = glow_2[3u];
                                let _e883 = light_2;
                                light_2 = (_e883 * (max(_e878, 0.01f) * _e881));
                            } else {
                                let _e885 = spot;
                                if _e885 {
                                    let _e886 = cone_1;
                                    let _e888 = p_20;
                                    let _e889 = source_1;
                                    let _e893 = d2_3;
                                    angle_3 = (dot(_e886.xyz, (_e888 - _e889.xyz)) * inverseSqrt(_e893));
                                    let _e897 = settings_1[0u];
                                    let _e899 = cone_1[3u];
                                    if (_e897 > _e899) {
                                        let _e902 = cone_1[3u];
                                        let _e904 = settings_1[0u];
                                        let _e905 = angle_3;
                                        local_42 = smoothstep(_e902, _e904, _e905);
                                    } else {
                                        let _e908 = cone_1[3u];
                                        let _e909 = angle_3;
                                        local_42 = step(_e908, _e909);
                                    }
                                    let _e911 = local_42;
                                    let _e912 = light_2;
                                    light_2 = (_e912 * _e911);
                                }
                            }
                            let _e915 = p_20[1u];
                            let _e919 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e915 - _e919);
                            let _e921 = k_4;
                            let _e923 = high_3;
                            thin = exp((-(_e921) * max(_e923, 0f)));
                            let _e930 = unnamed_1.fogData[2i][3u];
                            let _e931 = thin;
                            fog = (_e930 * _e931);
                            let _e933 = high_3;
                            let _e934 = low_3;
                            let _e937 = k_4;
                            if ((abs((_e933 - _e934)) * _e937) < 0.01f) {
                                let _e940 = (*eye_6);
                                param_177 = _e940;
                                let _e941 = (*ray_13);
                                param_178 = _e941;
                                let _e942 = t_6;
                                param_179 = _e942;
                                let _e943 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_177), (&param_178), (&param_179));
                                local_43 = _e943;
                            } else {
                                let _e947 = unnamed_1.fogData[2i][3u];
                                let _e948 = high_3;
                                if (_e948 > 0f) {
                                    let _e950 = thin;
                                    let _e952 = k_4;
                                    local_44 = ((1f - _e950) / _e952);
                                } else {
                                    let _e954 = high_3;
                                    local_44 = _e954;
                                }
                                let _e955 = local_44;
                                let _e956 = below_1;
                                let _e960 = (*ray_13)[1u];
                                local_43 = ((_e947 * (_e955 - _e956)) / _e960);
                            }
                            let _e962 = local_43;
                            depth_3 = _e962;
                            let _e963 = t_6;
                            let _e965 = (*cover_2)[0u];
                            let _e966 = (_e963 < _e965);
                            phi_5129_ = _e966;
                            if !(_e966) {
                                let _e968 = t_6;
                                let _e970 = (*cover_2)[1u];
                                phi_5129_ = (_e968 > _e970);
                            }
                            let _e973 = phi_5129_;
                            open = _e973;
                            let _e974 = (*rainHaze);
                            if (_e974 > 0f) {
                                let _e976 = open;
                                if _e976 {
                                    let _e977 = (*rainHaze);
                                    local_45 = _e977;
                                } else {
                                    let _e978 = (*rainHaze);
                                    let _e979 = p_20;
                                    param_180 = _e979;
                                    param_181 = 0i;
                                    let _e980 = airCover_u0028_vf3_u003b_i1_u003b((&param_180), (&param_181));
                                    local_45 = (_e978 * (1f - _e980));
                                }
                                let _e983 = local_45;
                                let _e984 = fog;
                                fog = (_e984 + _e983);
                            }
                            let _e986 = (*snowHaze);
                            if (_e986 > 0f) {
                                let _e988 = open;
                                if _e988 {
                                    let _e989 = (*snowHaze);
                                    local_46 = _e989;
                                } else {
                                    let _e990 = (*snowHaze);
                                    let _e991 = p_20;
                                    param_182 = _e991;
                                    param_183 = 1i;
                                    let _e992 = airCover_u0028_vf3_u003b_i1_u003b((&param_182), (&param_183));
                                    local_46 = (_e990 * (1f - _e992));
                                }
                                let _e995 = local_46;
                                let _e996 = fog;
                                fog = (_e996 + _e995);
                            }
                            let _e998 = p_20;
                            param_184 = _e998;
                            let _e999 = mistDensity_u0028_vf3_u003b((&param_184));
                            let _e1000 = fog;
                            fog = (_e1000 + _e999);
                            let _e1002 = t_6;
                            let _e1004 = (*limit_3);
                            eighth = clamp(((8f * _e1002) / _e1004), 0f, 7.999f);
                            let _e1007 = eighth;
                            part_2 = i32(_e1007);
                            let _e1009 = part_2;
                            if (_e1009 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1011 = part_2;
                                if (_e1011 <= 4i) {
                                    let _e1013 = part_2;
                                    let _e1016 = (*early)[(_e1013 - 1i)];
                                    local_48 = _e1016;
                                } else {
                                    let _e1017 = part_2;
                                    let _e1020 = (*late)[(_e1017 - 5i)];
                                    local_48 = _e1020;
                                }
                                let _e1021 = local_48;
                                local_47 = _e1021;
                            }
                            let _e1022 = local_47;
                            before_1 = _e1022;
                            let _e1023 = part_2;
                            if (_e1023 < 4i) {
                                let _e1025 = part_2;
                                let _e1027 = (*early)[_e1025];
                                local_49 = _e1027;
                            } else {
                                let _e1028 = part_2;
                                let _e1031 = (*late)[(_e1028 - 4i)];
                                local_49 = _e1031;
                            }
                            let _e1032 = local_49;
                            after = _e1032;
                            let _e1033 = before_1;
                            let _e1034 = after;
                            let _e1035 = eighth;
                            thicker = mix(_e1033, _e1034, fract(_e1035));
                            let _e1038 = fog;
                            let _e1039 = depth_3;
                            let _e1041 = thicker;
                            let _e1045 = area;
                            if _e1045 {
                                let _e1046 = g_5;
                                param_185 = _e1046;
                                let _e1047 = (*ray_13);
                                param_186 = _e1047;
                                let _e1048 = glow_2;
                                param_187 = _e1048.xyz;
                                let _e1050 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187));
                                local_50 = _e1050;
                            } else {
                                let _e1051 = g_5;
                                param_188 = _e1051;
                                let _e1052 = cosine_1;
                                param_189 = _e1052;
                                let _e1053 = phase_u0028_f1_u003b_f1_u003b((&param_188), (&param_189));
                                local_50 = _e1053;
                            }
                            let _e1054 = local_50;
                            let _e1056 = light_2;
                            light_2 = (_e1056 * ((_e1038 * exp((-(_e1039) - _e1041))) * _e1054));
                            let _e1058 = n_5;
                            if (_e1058 < 5i) {
                                let _e1060 = n_5;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e1062 = indexable[_e1060];
                                let _e1063 = light_2;
                                let _e1065 = total;
                                total = (_e1065 + (_e1062 * _e1063));
                            } else {
                                let _e1067 = light_2;
                                if (_e1067 > 0f) {
                                    let _e1069 = light_2;
                                    let _e1070 = whole;
                                    whole = (_e1070 + _e1069);
                                    let _e1072 = light_2;
                                    let _e1073 = i_7;
                                    param_190 = _e1073;
                                    let _e1075 = settings_1[1u];
                                    param_191 = _e1075;
                                    let _e1077 = intensity_1[3u];
                                    param_192 = _e1077;
                                    let _e1078 = source_1;
                                    param_193 = _e1078.xyz;
                                    let _e1080 = p_20;
                                    param_194 = _e1080;
                                    let _e1081 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194));
                                    let _e1083 = lit_3;
                                    lit_3 = (_e1083 + (_e1072 * _e1081));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1085 = n_5;
                            n_5 = (_e1085 + 1i);
                        }
                    }
                    let _e1087 = whole;
                    if (_e1087 > 0f) {
                        let _e1089 = lit_3;
                        let _e1090 = whole;
                        let _e1092 = total;
                        total = (_e1092 * (_e1089 / _e1090));
                    }
                    let _e1094 = intensity_1;
                    let _e1097 = settings_1[2u];
                    let _e1099 = total;
                    let _e1102 = b_7;
                    let _e1103 = a_12;
                    let _e1106 = sum_2;
                    sum_2 = (_e1106 + ((((_e1094.xyz * _e1097) * _e1099) * 0.5f) * (_e1102 - _e1103)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1108 = m;
                    m = (_e1108 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1110 = slice_1;
            slice_1 = (_e1110 + 1i);
        }
    }
    let _e1115 = unnamed_1.fogData[4i][1u];
    let _e1118 = unnamed_1.fogData[2i];
    let _e1121 = sum_2;
    return ((_e1118.xyz * _e1115) * _e1121);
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

    let _e262 = unnamed.rainMap[2i][2u];
    let _e266 = unnamed.rainMap[2i][3u];
    if ((_e262 + _e266) > 0.5f) {
        let _e269 = (*limit_4);
        return vec2<f32>(0f, _e269);
    }
    let _e274 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e274);
    let _e278 = unnamed.weatherData[2i];
    let _e283 = unnamed.weatherData[3i][3u];
    slant_1 = (_e278.xy / vec2(max(_e283, 0.001f)));
    let _e287 = (*limit_4);
    span_4 = vec2<f32>(_e287, 0f);
    i_8 = 0i;
    loop {
        let _e289 = i_8;
        if (_e289 < 8i) {
            let _e291 = i_8;
            let _e292 = count_4;
            if (_e291 >= _e292) {
                break;
            }
            let _e294 = i_8;
            let _e299 = unnamed.weatherData[(4i + (2i * _e294))];
            lo_2 = _e299.xyz;
            let _e301 = i_8;
            let _e306 = unnamed.weatherData[(5i + (2i * _e301))];
            hi_2 = _e306.xyz;
            let _e309 = lo_2[1u];
            let _e311 = (*eye_7)[1u];
            h_4 = (_e309 - _e311);
            let _e313 = h_4;
            edge_3 = (0.081f + (0.03f * _e313));
            let _e317 = (*ray_14)[1u];
            wider = (-0.03f * _e317);
            let _e319 = (*eye_7);
            let _e321 = slant_1;
            let _e322 = h_4;
            q_10 = (_e319.xz - (_e321 * _e322));
            let _e325 = (*ray_14);
            let _e327 = slant_1;
            let _e329 = (*ray_14)[1u];
            turn_1 = (_e325.xz + (_e327 * _e329));
            let _e332 = q_10;
            let _e333 = lo_2;
            let _e335 = (_e332 - _e333.xz);
            let _e336 = hi_2;
            let _e338 = q_10;
            let _e339 = (_e336.xz - _e338);
            let _e345 = edge_3;
            at_11 = (vec4<f32>(_e335.x, _e335.y, _e339.x, _e339.y) + vec4(_e345));
            let _e348 = turn_1;
            let _e349 = turn_1;
            let _e350 = -(_e349);
            let _e356 = wider;
            by = (vec4<f32>(_e348.x, _e348.y, _e350.x, _e350.y) + vec4(_e356));
            let _e359 = (*limit_4);
            part_3 = vec2<f32>(0f, _e359);
            let _e362 = (*ray_14)[1u];
            if (abs(_e362) > 0.000001f) {
                let _e366 = (*ray_14)[1u];
                if (_e366 > 0f) {
                    let _e368 = (*limit_4);
                    let _e369 = h_4;
                    let _e371 = (*ray_14)[1u];
                    local_51 = vec2<f32>(0f, min(_e368, (_e369 / _e371)));
                } else {
                    let _e375 = h_4;
                    let _e377 = (*ray_14)[1u];
                    let _e380 = (*limit_4);
                    local_51 = vec2<f32>(max(0f, (_e375 / _e377)), _e380);
                }
                let _e382 = local_51;
                part_3 = _e382;
            } else {
                let _e383 = h_4;
                if (_e383 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e385 = k_5;
                if (_e385 < 4i) {
                    let _e387 = k_5;
                    let _e389 = by[_e387];
                    if (abs(_e389) > 0.000001f) {
                        let _e392 = k_5;
                        let _e394 = by[_e392];
                        if (_e394 > 0f) {
                            let _e397 = part_3[0u];
                            let _e398 = k_5;
                            let _e400 = at_11[_e398];
                            let _e402 = k_5;
                            let _e404 = by[_e402];
                            let _e408 = part_3[1u];
                            local_52 = vec2<f32>(max(_e397, (-(_e400) / _e404)), _e408);
                        } else {
                            let _e411 = part_3[0u];
                            let _e413 = part_3[1u];
                            let _e414 = k_5;
                            let _e416 = at_11[_e414];
                            let _e418 = k_5;
                            let _e420 = by[_e418];
                            local_52 = vec2<f32>(_e411, min(_e413, (-(_e416) / _e420)));
                        }
                        let _e424 = local_52;
                        part_3 = _e424;
                    } else {
                        let _e425 = k_5;
                        let _e427 = at_11[_e425];
                        if (_e427 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e430 = k_5;
                    k_5 = (_e430 + 1i);
                }
            }
            let _e433 = part_3[1u];
            let _e435 = part_3[0u];
            if (_e433 > _e435) {
                let _e438 = span_4[0u];
                let _e440 = part_3[0u];
                let _e443 = span_4[1u];
                let _e445 = part_3[1u];
                span_4 = vec2<f32>(min(_e438, _e440), max(_e443, _e445));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e448 = i_8;
            i_8 = (_e448 + 1i);
        }
    }
    let _e450 = span_4;
    return _e450;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_53: f32;
    var param_195: f32;
    var param_196: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_54: vec2<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var haze: f32;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: f32;
    var param_207: vec2<i32>;
    var param_208: f32;
    var param_209: f32;
    var param_210: vec2<f32>;
    var param_211: vec4<f32>;
    var param_212: vec4<f32>;
    var span_5: vec2<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var param_216: i32;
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
    var param_217: vec3<f32>;
    var param_218: i32;
    var local_59: f32;
    var param_219: vec3<f32>;
    var param_220: i32;
    var param_221: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_222: i32;
    var param_223: vec3<f32>;
    var param_224: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_60: f32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec4<f32>;
    var param_230: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: vec2<i32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: f32;
    var param_239: f32;
    var param_240: vec2<i32>;
    var param_241: f32;
    var param_242: f32;
    var param_243: vec2<f32>;
    var param_244: vec4<f32>;
    var param_245: vec4<f32>;
    var phi_5361_: bool;
    var phi_5393_: bool;
    var phi_5411_: bool;
    var phi_5426_: bool;
    var phi_5456_: bool;
    var phi_5464_: bool;
    var phi_5719_: bool;
    var phi_5884_: bool;

    let _e352 = unnamed_1.fogData[0i][3u];
    time_3 = _e352;
    let _e356 = unnamed_1.fogData[3i][2u];
    g_6 = _e356;
    let _e360 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e360);
    let _e365 = unnamed_1.fogData[6i][1u];
    let _e366 = (_e365 > 0f);
    phi_5361_ = _e366;
    if _e366 {
        let _e370 = unnamed_1.fogData[7i][3u];
        phi_5361_ = (_e370 > 0f);
    }
    let _e373 = phi_5361_;
    clouds_2 = _e373;
    let _e374 = (*l_4);
    let _e375 = (*l_4);
    if (dot(_e374, _e375) > 0f) {
        let _e381 = unnamed_1.fogData[4i][0u];
        local_53 = _e381;
    } else {
        local_53 = 0f;
    }
    let _e382 = local_53;
    let _e384 = (*ray_15);
    let _e385 = (*l_4);
    let _e387 = g_6;
    param_195 = _e387;
    param_196 = dot(_e384, _e385);
    let _e388 = phase_u0028_f1_u003b_f1_u003b((&param_195), (&param_196));
    sunPhase = ((3.1415927f * _e382) * _e388);
    let _e390 = sunPhase;
    let _e391 = (_e390 > 0f);
    phi_5393_ = _e391;
    if _e391 {
        let _e394 = unnamed_1.fogData[48i];
        phi_5393_ = any((_e394.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e399 = phi_5393_;
    sunlit = _e399;
    let _e403 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e403);
    let _e408 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e408);
    let _e413 = unnamed_1.fogData[4i][1u];
    let _e414 = (_e413 > 0f);
    phi_5411_ = _e414;
    if _e414 {
        let _e418 = unnamed.localLights[0i][0u];
        phi_5411_ = (_e418 > 0.5f);
    }
    let _e421 = phi_5411_;
    lamps = _e421;
    let _e422 = lamps;
    phi_5426_ = _e422;
    if _e422 {
        let _e426 = unnamed_1.fogData[2i][3u];
        let _e427 = rainHaze_1;
        let _e429 = snowHaze_1;
        let _e434 = unnamed_1.fogData[54i][2u];
        phi_5426_ = ((((_e426 + _e427) + _e429) + _e434) > 0f);
    }
    let _e438 = phi_5426_;
    halos = _e438;
    let _e439 = rainHaze_1;
    let _e440 = snowHaze_1;
    if ((_e439 + _e440) > 0f) {
        let _e443 = (*eye_8);
        param_197 = _e443;
        let _e444 = (*ray_15);
        param_198 = _e444;
        let _e445 = (*limit_5);
        param_199 = _e445;
        let _e446 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_197), (&param_198), (&param_199));
        local_54 = _e446;
    } else {
        let _e447 = (*limit_5);
        local_54 = vec2<f32>(_e447, 0f);
    }
    let _e449 = local_54;
    cover_3 = _e449;
    let _e450 = sunlit;
    let _e452 = volumes_1;
    let _e454 = (!(_e450) && (_e452 == 0i));
    phi_5456_ = _e454;
    if _e454 {
        let _e458 = unnamed_1.fogData[54i][2u];
        phi_5456_ = (_e458 <= 0f);
    }
    let _e461 = phi_5456_;
    phi_5464_ = _e461;
    if _e461 {
        let _e463 = cover_3[1u];
        let _e465 = cover_3[0u];
        phi_5464_ = (_e463 <= _e465);
    }
    let _e468 = phi_5464_;
    if _e468 {
        let _e469 = rainHaze_1;
        let _e470 = snowHaze_1;
        haze = (_e469 + _e470);
        let _e472 = (*eye_8);
        param_200 = _e472;
        let _e473 = (*ray_15);
        param_201 = _e473;
        let _e474 = (*limit_5);
        param_202 = _e474;
        let _e475 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_200), (&param_201), (&param_202));
        let _e477 = haze;
        let _e478 = (*limit_5);
        (*transmittance) = exp((-(_e475) - (_e477 * _e478)));
        let _e484 = unnamed_1.fogData[2i];
        let _e488 = unnamed_1.fogData[5i];
        let _e491 = (*transmittance);
        (*scattered_1) = ((_e484.xyz * _e488.xyz) * (1f - _e491));
        let _e494 = halos;
        if _e494 {
            let _e495 = haze;
            let _e496 = (*limit_5);
            let _e499 = haze;
            let _e500 = (*limit_5);
            let _e503 = (*eye_8);
            param_203 = _e503;
            let _e504 = (*ray_15);
            param_204 = _e504;
            let _e505 = (*limit_5);
            param_205 = _e505;
            let _e506 = (*offset_3);
            param_206 = _e506;
            let _e507 = (*tile_4);
            param_207 = _e507;
            let _e508 = rainHaze_1;
            param_208 = _e508;
            let _e509 = snowHaze_1;
            param_209 = _e509;
            let _e510 = cover_3;
            param_210 = _e510;
            param_211 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e495 * _e496));
            param_212 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e499 * _e500));
            let _e511 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
            let _e512 = (*scattered_1);
            (*scattered_1) = (_e512 + _e511);
        }
        return;
    }
    let _e514 = (*eye_8);
    param_213 = _e514;
    let _e515 = (*ray_15);
    param_214 = _e515;
    let _e516 = (*limit_5);
    param_215 = _e516;
    let _e517 = volumes_1;
    param_216 = _e517;
    let _e518 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_213), (&param_214), (&param_215), (&param_216));
    span_5 = _e518;
    let _e519 = (*limit_5);
    let _e520 = (*steps_1);
    even_1 = (_e519 / f32(_e520));
    let _e524 = span_5[1u];
    let _e526 = span_5[0u];
    crossed = max((_e524 - _e526), 0f);
    let _e529 = crossed;
    let _e530 = (*limit_5);
    let _e534 = crossed;
    let _e536 = crossed;
    let _e537 = even_1;
    extra = (((0.5f * (1f - (_e529 / _e530))) * _e534) / (_e536 + _e537));
    let _e540 = extra;
    let _e542 = (*limit_5);
    sparse = ((1f - _e540) / _e542);
    let _e544 = crossed;
    if (_e544 > 0f) {
        let _e546 = sparse;
        let _e547 = extra;
        let _e548 = crossed;
        local_55 = (_e546 + (_e547 / _e548));
    } else {
        let _e551 = sparse;
        local_55 = _e551;
    }
    let _e552 = local_55;
    dense = _e552;
    let _e553 = crossed;
    if (_e553 > 0f) {
        let _e556 = span_5[0u];
        let _e557 = sparse;
        local_56 = (_e556 * _e557);
    } else {
        local_56 = 2f;
    }
    let _e559 = local_56;
    enter_1 = _e559;
    let _e560 = enter_1;
    let _e561 = crossed;
    let _e562 = dense;
    leave = (_e560 + (_e561 * _e562));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e565 = k_6;
        if (_e565 < 256i) {
            let _e567 = k_6;
            let _e568 = (*steps_1);
            if (_e567 >= _e568) {
                break;
            }
            let _e570 = k_6;
            let _e572 = (*offset_3);
            let _e574 = (*steps_1);
            share_3 = ((f32(_e570) + _e572) / f32(_e574));
            let _e577 = share_3;
            let _e578 = sparse;
            t_7 = (_e577 / _e578);
            let _e580 = even_1;
            dt_1 = _e580;
            let _e581 = extra;
            if (_e581 > 0f) {
                let _e583 = share_3;
                let _e584 = enter_1;
                let _e586 = share_3;
                let _e587 = leave;
                within = ((_e583 >= _e584) && (_e586 < _e587));
                let _e590 = share_3;
                let _e591 = enter_1;
                if (_e590 >= _e591) {
                    let _e593 = within;
                    if _e593 {
                        let _e595 = span_5[0u];
                        let _e596 = share_3;
                        let _e597 = enter_1;
                        let _e599 = dense;
                        local_57 = (_e595 + ((_e596 - _e597) / _e599));
                    } else {
                        let _e603 = span_5[1u];
                        let _e604 = share_3;
                        let _e605 = leave;
                        let _e607 = sparse;
                        local_57 = (_e603 + ((_e604 - _e605) / _e607));
                    }
                    let _e610 = local_57;
                    t_7 = _e610;
                }
                let _e611 = (*steps_1);
                let _e613 = within;
                let _e614 = dense;
                let _e615 = sparse;
                dt_1 = (1f / (f32(_e611) * select(_e615, _e614, _e613)));
            }
            let _e619 = (*eye_8);
            let _e620 = (*ray_15);
            let _e621 = t_7;
            p_21 = (_e619 + (_e620 * _e621));
            let _e627 = unnamed_1.fogData[2i][3u];
            let _e631 = unnamed_1.fogData[3i][1u];
            let _e634 = p_21[1u];
            let _e638 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e627 * exp((-(_e631) * max((_e634 - _e638), 0f))));
            let _e644 = fog_1;
            base = _e644;
            let _e645 = t_7;
            let _e647 = cover_3[0u];
            let _e648 = (_e645 < _e647);
            phi_5719_ = _e648;
            if !(_e648) {
                let _e650 = t_7;
                let _e652 = cover_3[1u];
                phi_5719_ = (_e650 > _e652);
            }
            let _e655 = phi_5719_;
            open_1 = _e655;
            let _e656 = rainHaze_1;
            if (_e656 > 0f) {
                let _e658 = open_1;
                if _e658 {
                    let _e659 = rainHaze_1;
                    local_58 = _e659;
                } else {
                    let _e660 = rainHaze_1;
                    let _e661 = p_21;
                    param_217 = _e661;
                    param_218 = 0i;
                    let _e662 = airCover_u0028_vf3_u003b_i1_u003b((&param_217), (&param_218));
                    local_58 = (_e660 * (1f - _e662));
                }
                let _e665 = local_58;
                let _e666 = fog_1;
                fog_1 = (_e666 + _e665);
            }
            let _e668 = snowHaze_1;
            if (_e668 > 0f) {
                let _e670 = open_1;
                if _e670 {
                    let _e671 = snowHaze_1;
                    local_59 = _e671;
                } else {
                    let _e672 = snowHaze_1;
                    let _e673 = p_21;
                    param_219 = _e673;
                    param_220 = 1i;
                    let _e674 = airCover_u0028_vf3_u003b_i1_u003b((&param_219), (&param_220));
                    local_59 = (_e672 * (1f - _e674));
                }
                let _e677 = local_59;
                let _e678 = fog_1;
                fog_1 = (_e678 + _e677);
            }
            let _e680 = p_21;
            param_221 = _e680;
            let _e681 = mistDensity_u0028_vf3_u003b((&param_221));
            let _e682 = fog_1;
            fog_1 = (_e682 + _e681);
            let _e684 = fog_1;
            extinction = _e684;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e685 = v_5;
                if (_e685 < 8i) {
                    let _e687 = v_5;
                    let _e688 = volumes_1;
                    if (_e687 >= _e688) {
                        break;
                    }
                    let _e690 = v_5;
                    param_222 = _e690;
                    let _e691 = p_21;
                    param_223 = _e691;
                    let _e692 = time_3;
                    param_224 = _e692;
                    let _e693 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
                    density_4 = _e693;
                    let _e694 = density_4;
                    if (_e694 <= 0f) {
                        continue;
                    }
                    let _e696 = v_5;
                    let _e702 = unnamed_1.fogData[((8i + (5i * _e696)) + 1i)];
                    material = _e702;
                    let _e703 = density_4;
                    let _e704 = extinction;
                    extinction = (_e704 + _e703);
                    let _e706 = material;
                    let _e708 = density_4;
                    let _e710 = smoke;
                    smoke = (_e710 + (_e706.xyz * _e708));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e712 = v_5;
                    v_5 = (_e712 + 1i);
                }
            }
            let _e714 = extinction;
            if (_e714 <= 0.0000001f) {
                continue;
            }
            let _e716 = sunlit;
            if _e716 {
                let _e717 = p_21;
                param_225 = _e717;
                let _e718 = sunShadow_u0028_vf3_u003b((&param_225));
                local_60 = _e718;
            } else {
                local_60 = 0f;
            }
            let _e719 = local_60;
            sun_2 = _e719;
            let _e720 = sun_2;
            if (_e720 > 0f) {
                let _e722 = p_21;
                param_226 = _e722;
                let _e723 = smokeSun_u0028_vf3_u003b((&param_226));
                let _e724 = sun_2;
                sun_2 = (_e724 * _e723);
            }
            let _e726 = clouds_2;
            let _e727 = sun_2;
            if (_e726 && (_e727 > 0f)) {
                let _e730 = p_21;
                param_227 = _e730;
                let _e731 = (*l_4);
                param_228 = _e731;
                let _e733 = unnamed.cloudLayer;
                param_229 = _e733;
                let _e735 = unnamed.cloudMap;
                param_230 = _e735;
                let _e736 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_227), (&param_228), (&param_229), (&param_230));
                let _e737 = sun_2;
                sun_2 = (_e737 * _e736);
            }
            let _e739 = sunPhase;
            let _e740 = sun_2;
            let _e744 = unnamed_1.fogData[48i];
            let _e749 = unnamed_1.fogData[5i];
            light_3 = ((_e744.xyz * (_e739 * _e740)) + _e749.xyz);
            let _e754 = unnamed_1.fogData[2i];
            let _e756 = fog_1;
            let _e758 = smoke;
            let _e760 = light_3;
            source_2 = (((_e754.xyz * _e756) + _e758) * _e760);
            let _e762 = lamps;
            phi_5884_ = _e762;
            if _e762 {
                let _e763 = smoke;
                phi_5884_ = any((_e763 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e767 = phi_5884_;
            if _e767 {
                let _e768 = smoke;
                let _e772 = unnamed_1.fogData[4i][1u];
                let _e774 = p_21;
                param_231 = _e774;
                let _e775 = t_7;
                param_232 = _e775;
                let _e776 = (*tile_4);
                param_233 = _e776;
                let _e777 = (*ray_15);
                param_234 = _e777;
                let _e778 = g_6;
                param_235 = _e778;
                let _e779 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_231), (&param_232), (&param_233), (&param_234), (&param_235));
                let _e781 = source_2;
                source_2 = (_e781 + ((_e768 * _e772) * _e779));
            }
            let _e783 = extinction;
            let _e785 = dt_1;
            fade = exp((-(_e783) * _e785));
            let _e788 = (*transmittance);
            let _e789 = source_2;
            let _e791 = fade;
            let _e794 = extinction;
            let _e797 = (*scattered_1);
            (*scattered_1) = (_e797 + (((_e789 * _e788) * (1f - _e791)) / vec3(_e794)));
            let _e799 = fade;
            let _e800 = (*transmittance);
            (*transmittance) = (_e800 * _e799);
            let _e802 = extinction;
            let _e803 = base;
            let _e805 = dt_1;
            let _e807 = thicker_1;
            thicker_1 = (_e807 + ((_e802 - _e803) * _e805));
            let _e809 = t_7;
            let _e810 = dt_1;
            passed = vec4((_e809 + (0.5f * _e810)));
            let _e814 = early_1;
            let _e815 = thicker_1;
            let _e817 = (*limit_5);
            let _e819 = passed;
            early_1 = select(_e814, vec4(_e815), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e817) >= _e819));
            let _e822 = late_1;
            let _e823 = thicker_1;
            let _e825 = (*limit_5);
            let _e827 = passed;
            late_1 = select(_e822, vec4(_e823), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e825) >= _e827));
            continue;
        } else {
            break;
        }
        continuing {
            let _e830 = k_6;
            k_6 = (_e830 + 1i);
        }
    }
    let _e832 = halos;
    if _e832 {
        let _e833 = (*eye_8);
        param_236 = _e833;
        let _e834 = (*ray_15);
        param_237 = _e834;
        let _e835 = (*limit_5);
        param_238 = _e835;
        let _e836 = (*offset_3);
        param_239 = _e836;
        let _e837 = (*tile_4);
        param_240 = _e837;
        let _e838 = rainHaze_1;
        param_241 = _e838;
        let _e839 = snowHaze_1;
        param_242 = _e839;
        let _e840 = cover_3;
        param_243 = _e840;
        let _e841 = early_1;
        param_244 = _e841;
        let _e842 = late_1;
        param_245 = _e842;
        let _e843 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_236), (&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
        let _e844 = (*scattered_1);
        (*scattered_1) = (_e844 + _e843);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_246: i32;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var b_8: vec2<f32>;
    var param_250: i32;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: f32;
    var phi_6127_: bool;
    var phi_6144_: bool;

    let _e258 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e258);
    v_6 = 0i;
    loop {
        let _e260 = v_6;
        if (_e260 < 8i) {
            let _e262 = v_6;
            let _e263 = volumes_2;
            if (_e262 >= _e263) {
                break;
            }
            let _e265 = v_6;
            let _e272 = unnamed_1.fogData[((8i + (5i * _e265)) + 4i)][0u];
            if (_e272 <= 0f) {
                continue;
            }
            let _e274 = v_6;
            param_246 = _e274;
            let _e275 = (*eye_9);
            param_247 = _e275;
            let _e276 = (*ray_16);
            param_248 = _e276;
            let _e277 = (*limit_6);
            param_249 = _e277;
            let _e278 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_246), (&param_247), (&param_248), (&param_249));
            a_13 = _e278;
            let _e279 = v_6;
            param_250 = _e279;
            let _e280 = (*eye_9);
            param_251 = _e280;
            let _e281 = (*other);
            param_252 = _e281.xyz;
            let _e284 = (*other)[3u];
            param_253 = _e284;
            let _e285 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_250), (&param_251), (&param_252), (&param_253));
            b_8 = _e285;
            let _e287 = a_13[1u];
            let _e289 = a_13[0u];
            let _e290 = (_e287 <= _e289);
            phi_6127_ = _e290;
            if _e290 {
                let _e292 = b_8[1u];
                let _e294 = b_8[0u];
                phi_6127_ = (_e292 <= _e294);
            }
            let _e297 = phi_6127_;
            if _e297 {
                continue;
            }
            let _e299 = a_13[1u];
            let _e301 = a_13[0u];
            let _e302 = (_e299 <= _e301);
            phi_6144_ = _e302;
            if !(_e302) {
                let _e305 = b_8[1u];
                let _e307 = b_8[0u];
                phi_6144_ = (_e305 <= _e307);
            }
            let _e310 = phi_6144_;
            if _e310 {
                return false;
            }
            let _e312 = a_13[0u];
            let _e314 = b_8[0u];
            let _e318 = a_13[1u];
            let _e320 = b_8[1u];
            let _e324 = v_6;
            let _e331 = unnamed_1.fogData[((8i + (5i * _e324)) + 1i)][3u];
            if ((max(abs((_e312 - _e314)), abs((_e318 - _e320))) * _e331) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e334 = v_6;
            v_6 = (_e334 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_4: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_22: vec3<f32>;
    var here_2: vec2<f32>;
    var param_254: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_255: i32;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: f32;
    var sphere_1: vec4<f32>;
    var local_61: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6265_: bool;
    var phi_6387_: bool;

    let _e264 = (*eye_10)[1u];
    let _e266 = (*ray_17)[1u];
    let _e267 = (*near_1);
    let _e271 = (*eye_10)[1u];
    let _e273 = (*ray_17)[1u];
    let _e274 = (*far_2);
    low_4 = min((_e264 + (_e266 * _e267)), (_e271 + (_e273 * _e274)));
    let _e281 = unnamed_1.fogData[2i][3u];
    let _e285 = unnamed_1.fogData[3i][1u];
    let _e287 = low_4;
    let _e291 = unnamed_1.fogData[3i][0u];
    let _e300 = unnamed.weatherData[0i][3u];
    let _e306 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e281 * exp((-(_e285) * max((_e287 - _e291), 0f)))) + (0.012f * _e300)) + (0.03f * _e306));
    let _e312 = unnamed_1.fogData[54i][2u];
    if (_e312 > 0f) {
        k_7 = 0i;
        loop {
            let _e314 = k_7;
            if (_e314 < 3i) {
                let _e316 = (*eye_10);
                let _e317 = (*ray_17);
                let _e318 = (*near_1);
                let _e319 = (*far_2);
                let _e320 = k_7;
                p_22 = (_e316 + (_e317 * mix(_e318, _e319, (0.5f * f32(_e320)))));
                let _e326 = p_22;
                param_254 = _e326.xz;
                let _e328 = mistAt_u0028_vf2_u003b((&param_254));
                here_2 = _e328;
                let _e330 = here_2[1u];
                let _e331 = (_e330 > 0f);
                phi_6265_ = _e331;
                if _e331 {
                    let _e333 = p_22[1u];
                    let _e335 = here_2[0u];
                    let _e339 = unnamed_1.fogData[54i][0u];
                    let _e344 = unnamed_1.fogData[54i][3u];
                    let _e348 = unnamed_1.fogData[54i][1u];
                    phi_6265_ = (_e333 < ((_e335 + _e339) + (_e344 * _e348)));
                }
                let _e353 = phi_6265_;
                if _e353 {
                    let _e357 = unnamed_1.fogData[54i][2u];
                    let _e358 = sum_3;
                    sum_3 = (_e358 + _e357);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e360 = k_7;
                k_7 = (_e360 + 1i);
            }
        }
    }
    let _e365 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e365);
    v_7 = 0i;
    loop {
        let _e367 = v_7;
        if (_e367 < 8i) {
            let _e369 = v_7;
            let _e370 = volumes_3;
            if (_e369 >= _e370) {
                break;
            }
            let _e372 = v_7;
            let _e379 = unnamed_1.fogData[((8i + (5i * _e372)) + 4i)][0u];
            if (_e379 > 0f) {
                let _e381 = v_7;
                param_255 = _e381;
                let _e382 = (*eye_10);
                param_256 = _e382;
                let _e383 = (*ray_17);
                param_257 = _e383;
                let _e384 = (*far_2);
                param_258 = _e384;
                let _e385 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_255), (&param_256), (&param_257), (&param_258));
                part_4 = _e385;
                let _e387 = part_4[1u];
                let _e389 = part_4[0u];
                let _e390 = (*near_1);
                if (_e387 > max(_e389, _e390)) {
                    let _e393 = v_7;
                    let _e400 = unnamed_1.fogData[((8i + (5i * _e393)) + 1i)][3u];
                    let _e402 = sum_3;
                    sum_3 = (_e402 + (1.7f * _e400));
                }
                continue;
            }
            let _e404 = v_7;
            let _e410 = unnamed_1.fogData[((8i + (5i * _e404)) + 0i)];
            sphere_1 = _e410;
            let _e411 = sphere_1;
            let _e413 = (*eye_10);
            local_61 = (_e411.xyz - _e413);
            let _e415 = local_61;
            let _e416 = (*ray_17);
            middle_1 = dot(_e415, _e416);
            let _e419 = sphere_1[3u];
            let _e421 = sphere_1[3u];
            r2_3 = (_e419 * _e421);
            let _e423 = r2_3;
            let _e424 = local_61;
            let _e425 = local_61;
            let _e427 = middle_1;
            let _e428 = middle_1;
            inside_5 = (_e423 - (dot(_e424, _e425) - (_e427 * _e428)));
            let _e432 = inside_5;
            if (_e432 <= 0f) {
                continue;
            }
            let _e434 = inside_5;
            reach_2 = sqrt(_e434);
            let _e436 = inside_5;
            let _e437 = r2_3;
            depth_4 = (_e436 / _e437);
            let _e439 = middle_1;
            let _e440 = reach_2;
            let _e442 = (*far_2);
            let _e443 = ((_e439 - _e440) < _e442);
            phi_6387_ = _e443;
            if _e443 {
                let _e444 = middle_1;
                let _e445 = reach_2;
                let _e447 = (*near_1);
                phi_6387_ = ((_e444 + _e445) > _e447);
            }
            let _e450 = phi_6387_;
            if _e450 {
                let _e451 = depth_4;
                let _e453 = depth_4;
                let _e455 = v_7;
                let _e462 = unnamed_1.fogData[((8i + (5i * _e455)) + 1i)][3u];
                let _e464 = sum_3;
                sum_3 = (_e464 + (((1.7f * _e451) * _e453) * _e462));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = v_7;
            v_7 = (_e466 + 1i);
        }
    }
    let _e468 = sum_3;
    return _e468;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_6: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e242 = (*position_1);
    let _e243 = (*size_6);
    ndc = (((_e242 / vec2<f32>(_e243)) * 2f) - vec2(1f));
    let _e250 = ndc[1u];
    ndc[1u] = -(_e250);
    let _e253 = ndc;
    return _e253;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_7: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_259: vec2<f32>;
    var param_260: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_62: vec4<f32>;

    let _e248 = (*at_12);
    texel_5 = (vec2(2i) * _e248);
    let _e253 = unnamed_1.fogMatrices[0i];
    let _e254 = texel_5;
    param_259 = (vec2<f32>(_e254) + vec2(1f));
    let _e258 = (*size_7);
    param_260 = _e258;
    let _e259 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_259), (&param_260));
    let _e260 = texel_5;
    let _e261 = textureLoad(sceneDepthTexture, _e260, 0i);
    hit = (_e253 * vec4<f32>(_e259.x, _e259.y, _e261.x, 1f));
    let _e267 = hit;
    let _e270 = hit[3u];
    let _e275 = unnamed_1.fogData[0i];
    path = ((_e267.xyz / vec3(_e270)) - _e275.xyz);
    let _e278 = path;
    dist_1 = length(_e278);
    let _e280 = dist_1;
    let _e282 = dist_1;
    if ((_e280 > 0.00001f) && (_e282 < 1000000000000000000000000000000f)) {
        let _e285 = path;
        let _e286 = dist_1;
        let _e288 = (_e285 / vec3(_e286));
        let _e289 = dist_1;
        let _e293 = unnamed_1.fogData[3i][3u];
        local_62 = vec4<f32>(_e288.x, _e288.y, _e288.z, min(_e289, _e293));
    } else {
        local_62 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e299 = local_62;
    return _e299;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_8: vec2<f32>;
    var weights: vec4<f32>;
    var across_3: vec2<i32>;
    var right: vec2<i32>;
    var below_2: vec2<i32>;
    var a_14: vec4<f32>;
    var param_261: vec2<i32>;
    var param_262: vec2<i32>;
    var b_9: vec4<f32>;
    var param_263: vec2<i32>;
    var param_264: vec2<i32>;
    var c_9: vec4<f32>;
    var param_265: vec2<i32>;
    var param_266: vec2<i32>;
    var d_4: vec4<f32>;
    var param_267: vec2<i32>;
    var param_268: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_3: f32;
    var density_5: f32;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: f32;
    var param_272: f32;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: f32;
    var param_276: vec4<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: f32;
    var param_280: vec4<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: f32;
    var param_284: vec4<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: f32;
    var param_288: vec4<f32>;
    var sum_4: f32;
    var phi_6564_: bool;

    let _e289 = (*size_8);
    last_2 = ((_e289 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e295 = (*texel_6);
    first_6 = ((_e295 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e301 = (*texel_6);
    f_8 = (vec2(0.75f) - (vec2<f32>((_e301 & vec2(1i))) * 0.5f));
    let _e309 = f_8[0u];
    let _e312 = f_8[1u];
    let _e316 = f_8[0u];
    let _e318 = f_8[1u];
    let _e322 = f_8[0u];
    let _e325 = f_8[1u];
    let _e328 = f_8[0u];
    let _e330 = f_8[1u];
    weights = vec4<f32>(((1f - _e309) * (1f - _e312)), (_e316 * (1f - _e318)), ((1f - _e322) * _e325), (_e328 * _e330));
    let _e333 = first_6;
    let _e336 = last_2;
    across_3 = min((_e333 + vec2(1i)), _e336);
    let _e338 = first_6;
    first_6 = max(_e338, vec2<i32>(0i, 0i));
    let _e341 = across_3[0u];
    let _e343 = first_6[1u];
    right = vec2<i32>(_e341, _e343);
    let _e346 = first_6[0u];
    let _e348 = across_3[1u];
    below_2 = vec2<i32>(_e346, _e348);
    let _e350 = first_6;
    param_261 = _e350;
    let _e351 = (*size_8);
    param_262 = _e351;
    let _e352 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_261), (&param_262));
    a_14 = _e352;
    let _e353 = right;
    param_263 = _e353;
    let _e354 = (*size_8);
    param_264 = _e354;
    let _e355 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_263), (&param_264));
    b_9 = _e355;
    let _e356 = below_2;
    param_265 = _e356;
    let _e357 = (*size_8);
    param_266 = _e357;
    let _e358 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_265), (&param_266));
    c_9 = _e358;
    let _e359 = across_3;
    param_267 = _e359;
    let _e360 = (*size_8);
    param_268 = _e360;
    let _e361 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_267), (&param_268));
    d_4 = _e361;
    let _e363 = a_14[3u];
    let _e365 = b_9[3u];
    let _e367 = c_9[3u];
    let _e369 = d_4[3u];
    ends = vec4<f32>(_e363, _e365, _e367, _e369);
    let _e371 = (*limit_7);
    let _e373 = ends[0u];
    let _e375 = ends[1u];
    let _e378 = ends[2u];
    let _e380 = ends[3u];
    near_2 = min(_e371, min(min(_e373, _e375), min(_e378, _e380)));
    let _e384 = (*limit_7);
    let _e386 = ends[0u];
    let _e388 = ends[1u];
    let _e391 = ends[2u];
    let _e393 = ends[3u];
    far_3 = max(_e384, max(max(_e386, _e388), max(_e391, _e393)));
    let _e397 = (*eye_11);
    param_269 = _e397;
    let _e398 = (*ray_18);
    param_270 = _e398;
    let _e399 = near_2;
    param_271 = _e399;
    let _e400 = far_3;
    param_272 = _e400;
    let _e401 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_269), (&param_270), (&param_271), (&param_272));
    density_5 = _e401;
    let _e402 = far_3;
    let _e403 = near_2;
    let _e405 = density_5;
    let _e407 = (((_e402 - _e403) * _e405) > 0.25f);
    phi_6564_ = _e407;
    if !(_e407) {
        let _e409 = weights;
        let _e410 = ends;
        let _e412 = (*limit_7);
        let _e415 = density_5;
        phi_6564_ = ((abs((dot(_e409, _e410) - _e412)) * _e415) > 0.02f);
    }
    let _e419 = phi_6564_;
    if _e419 {
        let _e420 = ends;
        let _e421 = (*limit_7);
        let _e425 = density_5;
        let _e429 = weights;
        weights = (_e429 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e420 - vec4(_e421))) * _e425) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e434 = unnamed_1.fogData[5i][3u];
    if (_e434 > 0f) {
        let _e436 = (*eye_11);
        param_273 = _e436;
        let _e437 = (*ray_18);
        param_274 = _e437;
        let _e438 = (*limit_7);
        param_275 = _e438;
        let _e439 = a_14;
        param_276 = _e439;
        let _e440 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_273), (&param_274), (&param_275), (&param_276));
        let _e442 = (*eye_11);
        param_277 = _e442;
        let _e443 = (*ray_18);
        param_278 = _e443;
        let _e444 = (*limit_7);
        param_279 = _e444;
        let _e445 = b_9;
        param_280 = _e445;
        let _e446 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_277), (&param_278), (&param_279), (&param_280));
        let _e448 = (*eye_11);
        param_281 = _e448;
        let _e449 = (*ray_18);
        param_282 = _e449;
        let _e450 = (*limit_7);
        param_283 = _e450;
        let _e451 = c_9;
        param_284 = _e451;
        let _e452 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_281), (&param_282), (&param_283), (&param_284));
        let _e454 = (*eye_11);
        param_285 = _e454;
        let _e455 = (*ray_18);
        param_286 = _e455;
        let _e456 = (*limit_7);
        param_287 = _e456;
        let _e457 = d_4;
        param_288 = _e457;
        let _e458 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_285), (&param_286), (&param_287), (&param_288));
        let _e461 = weights;
        weights = (_e461 * vec4<f32>(select(0f, 1f, _e440), select(0f, 1f, _e446), select(0f, 1f, _e452), select(0f, 1f, _e458)));
    }
    let _e463 = weights;
    sum_4 = dot(_e463, vec4<f32>(1f, 1f, 1f, 1f));
    let _e465 = sum_4;
    if (_e465 <= 0f) {
        return false;
    }
    let _e468 = weights[0u];
    let _e469 = first_6;
    let _e470 = textureLoad(marchedTexture, _e469, 0i);
    let _e473 = weights[1u];
    let _e474 = right;
    let _e475 = textureLoad(marchedTexture, _e474, 0i);
    let _e479 = weights[2u];
    let _e480 = below_2;
    let _e481 = textureLoad(marchedTexture, _e480, 0i);
    let _e485 = weights[3u];
    let _e486 = across_3;
    let _e487 = textureLoad(marchedTexture, _e486, 0i);
    let _e490 = sum_4;
    (*fog_2) = (((((_e470 * _e468) + (_e475 * _e473)) + (_e481 * _e479)) + (_e487 * _e485)) / vec4(_e490));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e240 = (*p_23);
    return fract((52.982918f * fract(dot(_e240, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_63: vec3<f32>;

    let _e243 = (*v_8);
    let _e244 = (*v_8);
    length2_ = dot(_e243, _e244);
    let _e246 = length2_;
    if (_e246 > 0.00000000000000000001f) {
        let _e248 = (*v_8);
        let _e249 = length2_;
        local_63 = (_e248 * inverseSqrt(_e249));
    } else {
        let _e252 = (*fallback);
        local_63 = _e252;
    }
    let _e253 = local_63;
    return _e253;
}

fn main_1() {
    var size_9: vec2<i32>;
    var texel_7: vec2<i32>;
    var local_64: vec2<i32>;
    var position_2: vec2<f32>;
    var local_65: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_289: vec2<f32>;
    var param_290: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_12: vec3<f32>;
    var l_5: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var sunScale: f32;
    var local_66: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_19: vec3<f32>;
    var time_4: f32;
    var limit_8: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_67: i32;
    var offset_4: f32;
    var param_293: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_294: vec2<i32>;
    var param_295: vec2<i32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: f32;
    var param_299: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: i32;
    var param_305: f32;
    var param_306: vec2<i32>;
    var param_307: vec3<f32>;
    var param_308: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight: f32;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: f32;
    var param_313: i32;
    var param_314: f32;
    var param_315: vec2<i32>;
    var param_316: vec3<f32>;
    var param_317: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var cloud: vec4<f32>;
    var param_320: vec2<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec2<f32>;
    var param_324: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: f32;
    var param_329: vec3<f32>;
    var param_330: vec2<i32>;
    var param_331: bool;
    var param_332: f32;
    var param_333: f32;
    var param_334: f32;
    var param_335: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: f32;
    var param_338: vec3<f32>;
    var param_339: f32;
    var added: vec3<f32>;
    var param_340: vec3<f32>;
    var veil: f32;
    var phi_6956_: bool;
    var phi_7041_: bool;
    var phi_7062_: bool;
    var phi_7148_: bool;
    var phi_7265_: bool;
    var phi_7266_: bool;

    let _e338 = textureDimensions(sceneDepthTexture, 0i);
    size_9 = vec2<i32>(_e338);
    let _e343 = unnamed_1.fogData[52i][3u];
    if (i32(_e343) == 1i) {
        let _e346 = gl_FragCoord_1;
        local_64 = (vec2(2i) * vec2<i32>(_e346.xy));
    } else {
        let _e351 = gl_FragCoord_1;
        local_64 = vec2<i32>(_e351.xy);
    }
    let _e354 = local_64;
    let _e355 = size_9;
    texel_7 = min(_e354, (_e355 - vec2(1i)));
    let _e362 = unnamed_1.fogData[52i][3u];
    if (i32(_e362) == 1i) {
        let _e365 = texel_7;
        local_65 = (vec2<f32>(_e365) + vec2(1f));
    } else {
        let _e369 = gl_FragCoord_1;
        local_65 = _e369.xy;
    }
    let _e371 = local_65;
    position_2 = _e371;
    let _e372 = position_2;
    param_289 = _e372;
    let _e373 = size_9;
    param_290 = _e373;
    let _e374 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_289), (&param_290));
    ndc_1 = _e374;
    let _e375 = texel_7;
    let _e376 = textureLoad(sceneDepthTexture, _e375, 0i);
    d_5 = _e376.x;
    let _e378 = d_5;
    sky_1 = (_e378 <= 0f);
    let _e382 = unnamed_1.fogMatrices[0i];
    let _e383 = ndc_1;
    let _e384 = d_5;
    hit_1 = (_e382 * vec4<f32>(_e383.x, _e383.y, _e384, 1f));
    let _e391 = unnamed_1.fogData[0i];
    eye_12 = _e391.xyz;
    let _e395 = unnamed_1.fogData[1i];
    param_291 = _e395.xyz;
    param_292 = vec3<f32>(0f, 0f, 0f);
    let _e397 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_291), (&param_292));
    l_5 = _e397;
    let _e398 = l_5;
    let _e399 = l_5;
    if (dot(_e398, _e399) > 0f) {
        let _e405 = unnamed_1.fogData[4i][0u];
        local_66 = _e405;
    } else {
        local_66 = 0f;
    }
    let _e406 = local_66;
    sunScale = _e406;
    let _e407 = hit_1;
    let _e410 = hit_1[3u];
    let _e413 = eye_12;
    path_1 = ((_e407.xyz / vec3(_e410)) - _e413);
    let _e415 = path_1;
    dist_2 = length(_e415);
    let _e417 = dist_2;
    let _e419 = !((_e417 > 0.00001f));
    phi_6956_ = _e419;
    if !(_e419) {
        let _e421 = dist_2;
        phi_6956_ = !((_e421 < 1000000000000000000000000000000f));
    }
    let _e425 = phi_6956_;
    if _e425 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e426 = path_1;
    let _e427 = dist_2;
    ray_19 = (_e426 / vec3(_e427));
    let _e433 = unnamed_1.fogData[0i][3u];
    time_4 = _e433;
    let _e434 = dist_2;
    let _e438 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e434, _e438);
    let _e443 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e443), 1i);
    let _e446 = gl_FragCoord_1;
    rows_1 = _e446.xy;
    let _e451 = unnamed_1.fogData[52i][3u];
    if (i32(_e451) == 1i) {
        let _e455 = size_9[1u];
        local_67 = ((_e455 + 1i) / 2i);
    } else {
        let _e459 = size_9[1u];
        local_67 = _e459;
    }
    let _e460 = local_67;
    let _e463 = rows_1[1u];
    rows_1[1u] = (f32(_e460) - _e463);
    let _e466 = rows_1;
    param_293 = _e466;
    let _e467 = dither_u0028_vf2_u003b((&param_293));
    let _e471 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e467 + fract(_e471)));
    let _e477 = unnamed.localLights[1i];
    grid_2 = _e477;
    let _e478 = ndc_1;
    let _e482 = grid_2;
    let _e486 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e478 * 0.5f) + vec2(0.5f)) * _e482.xy)), vec2<f32>(0f, 0f), max((_e486.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e496 = unnamed_1.fogData[6i][1u];
    let _e497 = (_e496 > 0f);
    phi_7041_ = _e497;
    if _e497 {
        let _e501 = unnamed_1.fogData[7i][3u];
        phi_7041_ = (_e501 > 0f);
    }
    let _e504 = phi_7041_;
    clouds_3 = _e504;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e508 = unnamed_1.fogData[52i][3u];
    let _e510 = (i32(_e508) == 2i);
    phi_7062_ = _e510;
    if _e510 {
        let _e511 = texel_7;
        param_294 = _e511;
        let _e512 = size_9;
        param_295 = _e512;
        let _e513 = eye_12;
        param_296 = _e513;
        let _e514 = ray_19;
        param_297 = _e514;
        let _e515 = limit_8;
        param_298 = _e515;
        let _e516 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299));
        let _e517 = param_299;
        blended = _e517;
        phi_7062_ = _e516;
    }
    let _e519 = phi_7062_;
    if _e519 {
        let _e520 = blended;
        scattered_2 = _e520.xyz;
        let _e523 = blended[3u];
        transmittance_1 = _e523;
    } else {
        let _e524 = eye_12;
        param_300 = _e524;
        let _e525 = ray_19;
        param_301 = _e525;
        let _e526 = l_5;
        param_302 = _e526;
        let _e527 = limit_8;
        param_303 = _e527;
        let _e528 = steps_2;
        param_304 = _e528;
        let _e529 = offset_4;
        param_305 = _e529;
        let _e530 = tile_5;
        param_306 = _e530;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_300), (&param_301), (&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307), (&param_308));
        let _e531 = param_307;
        scattered_2 = _e531;
        let _e532 = param_308;
        transmittance_1 = _e532;
    }
    let _e536 = unnamed_1.fogData[52i][3u];
    if (i32(_e536) == 1i) {
        let _e539 = scattered_2;
        let _e542 = clamp(_e539, vec3(0f), vec3(65504f));
        let _e543 = transmittance_1;
        pixel = vec4<f32>(_e542.x, _e542.y, _e542.z, _e543);
        return;
    }
    let _e548 = transmittance_1;
    clearing_1 = _e548;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e549 = dist_2;
    smokeAt = _e549;
    let _e553 = unnamed_1.fogData[48i][3u];
    if (i32(_e553) > 0i) {
        let _e556 = texel_7;
        let _e557 = textureLoad(resolvedSmokeTexture, _e556, 0i);
        smoke_1 = _e557;
        let _e559 = smoke_1[3u];
        smoke_1[3u] = clamp(_e559, 0f, 1f);
        let _e562 = scattered_2;
        let _e563 = transmittance_1;
        air = vec4<f32>(_e562.x, _e562.y, _e562.z, _e563);
        let _e569 = smoke_1[3u];
        let _e570 = (_e569 > 0f);
        phi_7148_ = _e570;
        if !(_e570) {
            let _e572 = smoke_1;
            phi_7148_ = any((_e572.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e577 = phi_7148_;
        if _e577 {
            let _e578 = texel_7;
            let _e579 = textureLoad(accumulationLayerTexture, _e578, 0i);
            layered = _e579;
            let _e583 = unnamed_1.fogData[48i][3u];
            let _e588 = layered[((i32(_e583) - 1i) / 4i)];
            weight = _e588;
            let _e589 = weight;
            if (_e589 > 0.0001f) {
                let _e594 = unnamed_1.fogData[48i][3u];
                let _e599 = layered[((i32(_e594) - 1i) & 3i)];
                let _e600 = weight;
                let _e602 = dist_2;
                smokeAt = clamp((_e599 / _e600), 0.001f, _e602);
            }
            let _e604 = smokeAt;
            let _e605 = limit_8;
            if (_e604 < _e605) {
                let _e607 = steps_2;
                let _e610 = eye_12;
                param_309 = _e610;
                let _e611 = ray_19;
                param_310 = _e611;
                let _e612 = l_5;
                param_311 = _e612;
                let _e613 = smokeAt;
                param_312 = _e613;
                param_313 = clamp((_e607 / 3i), 1i, 16i);
                let _e614 = offset_4;
                param_314 = _e614;
                let _e615 = tile_5;
                param_315 = _e615;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316), (&param_317));
                let _e616 = param_316;
                air[0u] = _e616.x;
                air[1u] = _e616.y;
                air[2u] = _e616.z;
                let _e623 = param_317;
                air[3u] = _e623;
            }
        }
    }
    let _e628 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e628 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e630 = layer_5;
    if _e630 {
        let _e631 = eye_12;
        param_318 = _e631;
        let _e632 = ray_19;
        param_319 = _e632;
        let _e633 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
        span_6 = _e633;
        let _e634 = sky_1;
        if !(_e634) {
            let _e637 = span_6[1u];
            let _e638 = dist_2;
            span_6[1u] = min(_e637, _e638);
        }
        let _e642 = span_6[1u];
        let _e644 = span_6[0u];
        if (_e642 > _e644) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e649 = unnamed_1.fogData[49i][3u];
            let _e650 = (_e649 > 0.5f);
            phi_7266_ = _e650;
            if _e650 {
                let _e651 = sky_1;
                phi_7265_ = _e651;
                if !(_e651) {
                    let _e653 = dist_2;
                    let _e655 = span_6[1u];
                    phi_7265_ = (_e653 > _e655);
                }
                let _e658 = phi_7265_;
                phi_7266_ = _e658;
            }
            let _e660 = phi_7266_;
            if _e660 {
                let _e661 = gl_FragCoord_1;
                let _e663 = size_9;
                param_320 = (_e661.xy / vec2<f32>(_e663));
                let _e666 = cloudPicture_u0028_vf2_u003b((&param_320));
                cloud = _e666;
            }
            let _e668 = cloud[3u];
            if (_e668 < 0f) {
                let _e670 = eye_12;
                param_321 = _e670;
                let _e671 = ray_19;
                param_322 = _e671;
                let _e672 = span_6;
                param_323 = _e672;
                let _e673 = offset_4;
                param_324 = _e673;
                let _e674 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_321), (&param_322), (&param_323), (&param_324));
                cloud = _e674;
            }
            let _e675 = transmittance_1;
            let _e676 = cloud;
            let _e679 = scattered_2;
            scattered_2 = (_e679 + (_e676.xyz * _e675));
            let _e682 = cloud[3u];
            let _e683 = transmittance_1;
            transmittance_1 = (_e683 * _e682);
            let _e685 = smokeAt;
            let _e687 = span_6[1u];
            if (_e685 > _e687) {
                let _e689 = air;
                let _e692 = air[3u];
                let _e693 = cloud;
                let _e696 = (_e689.xyz + (_e693.xyz * _e692));
                let _e698 = air[3u];
                let _e700 = cloud[3u];
                air = vec4<f32>(_e696.x, _e696.y, _e696.z, (_e698 * _e700));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e709 = unnamed.weatherData[21i][0u];
    let _e713 = unnamed.weatherData[21i][1u];
    if ((_e709 + _e713) > 0f) {
        let _e719 = unnamed_1.fogMatrices[0i][0];
        let _e724 = size_9[0u];
        let _e727 = hit_1[3u];
        let _e729 = dist_2;
        pixelAngle_1 = ((2f * length(_e719.xyz)) / (f32(_e724) * max((abs(_e727) * _e729), 0.00000000000000000001f)));
        let _e734 = eye_12;
        param_325 = _e734;
        let _e735 = ray_19;
        param_326 = _e735;
        let _e736 = dist_2;
        param_327 = _e736;
        let _e737 = time_4;
        param_328 = _e737;
        let _e738 = l_5;
        param_329 = _e738;
        let _e739 = tile_5;
        param_330 = _e739;
        let _e740 = clouds_3;
        param_331 = _e740;
        let _e741 = clearing_1;
        param_332 = _e741;
        let _e742 = limit_8;
        param_333 = _e742;
        let _e743 = pixelAngle_1;
        param_334 = _e743;
        let _e744 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335));
        let _e745 = param_335;
        glow_3 = _e745;
        flakes = _e744;
        let _e746 = scattered_2;
        let _e748 = flakes[3u];
        let _e751 = flakes;
        scattered_2 = ((_e746 * (1f - _e748)) + _e751.xyz);
        let _e755 = flakes[3u];
        let _e757 = transmittance_1;
        transmittance_1 = (_e757 * (1f - _e755));
        let _e759 = air;
        let _e762 = flakes[3u];
        let _e765 = flakes;
        let _e767 = ((_e759.xyz * (1f - _e762)) + _e765.xyz);
        let _e769 = air[3u];
        let _e771 = flakes[3u];
        air = vec4<f32>(_e767.x, _e767.y, _e767.z, (_e769 * (1f - _e771)));
        let _e781 = unnamed_1.fogData[1i][3u];
        let _e782 = glow_3;
        glow_3 = (_e782 * _e781);
    }
    let _e784 = scattered_2;
    let _e788 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e784 * _e788);
    let _e790 = air;
    let _e795 = unnamed_1.fogData[1i][3u];
    nearer = (_e790.xyz * _e795);
    let _e798 = smoke_1[3u];
    open_2 = (1f - _e798);
    let _e803 = unnamed_1.fogData[4i][3u];
    if (_e803 > 0.5f) {
        let _e805 = radiance_1;
        let _e806 = open_2;
        let _e808 = nearer;
        let _e810 = smoke_1[3u];
        let _e813 = smoke_1;
        let _e816 = air[3u];
        let _e819 = glow_3;
        let _e823 = clamp(((((_e805 * _e806) + (_e808 * _e810)) + (_e813.xyz * _e816)) + _e819), vec3(0f), vec3(65504f));
        let _e824 = transmittance_1;
        let _e825 = open_2;
        pixel = vec4<f32>(_e823.x, _e823.y, _e823.z, (_e824 * _e825));
        return;
    }
    let _e831 = transmittance_1;
    coverage_1 = (1f - _e831);
    let _e833 = radiance_1;
    param_336 = _e833;
    let _e834 = coverage_1;
    param_337 = _e834;
    let _e835 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_336), (&param_337));
    display = _e835;
    let _e836 = display;
    let _e837 = offset_4;
    let _e840 = coverage_1;
    display = max((_e836 + vec3((((_e837 - 0.5f) / 255f) * _e840))), vec3(0f));
    let _e849 = unnamed_1.fogData[48i][3u];
    if (i32(_e849) > 0i) {
        let _e852 = display;
        let _e853 = open_2;
        let _e856 = air[3u];
        let _e858 = nearer;
        param_338 = _e858;
        param_339 = (1f - _e856);
        let _e859 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_338), (&param_339));
        let _e861 = smoke_1[3u];
        let _e864 = smoke_1;
        let _e867 = air[3u];
        display = (((_e852 * _e853) + (_e859 * _e861)) + (_e864.xyz * _e867));
    }
    let _e870 = glow_3;
    param_340 = _e870;
    let _e871 = linearToSrgb_u0028_vf3_u003b((&param_340));
    added = (_e871 * 0.5f);
    let _e874 = added[0u];
    let _e876 = added[1u];
    let _e878 = added[2u];
    veil = min(_e874, min(_e876, _e878));
    let _e881 = display;
    let _e882 = veil;
    let _e885 = added;
    let _e886 = ((_e881 * (1f - _e882)) + _e885);
    let _e887 = transmittance_1;
    let _e888 = open_2;
    let _e890 = veil;
    pixel = vec4<f32>(_e886.x, _e886.y, _e886.z, ((_e887 * _e888) * (1f - _e890)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
