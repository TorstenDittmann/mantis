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
    fogData: array<vec4<f32>, 53>,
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
    let _e222 = (*c);
    (*c) = clamp(_e222, vec3(0f), vec3(1f));
    let _e226 = (*c);
    let _e231 = (*c);
    let _e233 = (*c);
    return select(((pow(_e226, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e231 * 12.92f), (_e233 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e225 = (*coverage);
    if (_e225 > 0.00001f) {
        let _e227 = (*radiance);
        let _e228 = (*coverage);
        param = (_e227 / vec3(_e228));
        let _e231 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e232 = (*coverage);
        local = (_e231 * _e232);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e234 = local;
    return _e234;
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
    var phi_368_: bool;
    var phi_376_: bool;

    let _e236 = (*layer)[1u];
    let _e237 = (_e236 <= 0f);
    phi_368_ = _e237;
    if !(_e237) {
        let _e240 = (*map)[3u];
        phi_368_ = (_e240 <= 0f);
    }
    let _e243 = phi_368_;
    phi_376_ = _e243;
    if !(_e243) {
        let _e246 = (*l)[1u];
        phi_376_ = (_e246 <= 0.01f);
    }
    let _e249 = phi_376_;
    if _e249 {
        return 1f;
    }
    let _e251 = (*p)[1u];
    let _e253 = (*layer)[0u];
    let _e256 = (*layer)[1u];
    h = max(((_e251 - _e253) / _e256), 0f);
    let _e259 = h;
    if (_e259 >= 1f) {
        return 1f;
    }
    let _e261 = (*p);
    let _e263 = (*l);
    let _e266 = (*layer)[0u];
    let _e268 = (*p)[1u];
    let _e271 = (*l)[1u];
    let _e275 = (*layer);
    let _e279 = (*map)[0u];
    at = ((((_e261.xz + (_e263.xz * ((_e266 - _e268) / _e271))) - _e275.zw) * _e279) - vec2(0.5f));
    let _e283 = at;
    side = abs(((_e283 / vec2(127.5f)) - vec2(1f)));
    let _e290 = side[0u];
    let _e292 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e290, _e292)));
    let _e297 = (*map)[2u];
    light = _e297;
    let _e298 = inside;
    if (_e298 > 0f) {
        let _e300 = at;
        let _e303 = (*map)[1u];
        texel = (vec2<i32>(_e300) + vec2<i32>(i32(_e303), 0i));
        let _e307 = at;
        f = fract(_e307);
        let _e309 = texel;
        let _e310 = textureLoad(localLightDataTexture, _e309, 0i);
        let _e311 = texel;
        let _e313 = textureLoad(localLightDataTexture, (_e311 + vec2<i32>(1i, 0i)), 0i);
        let _e315 = f[0u];
        let _e318 = texel;
        let _e320 = textureLoad(localLightDataTexture, (_e318 + vec2<i32>(0i, 1i)), 0i);
        let _e321 = texel;
        let _e323 = textureLoad(localLightDataTexture, (_e321 + vec2<i32>(1i, 1i)), 0i);
        let _e325 = f[0u];
        let _e329 = f[1u];
        depth = mix(mix(_e310, _e313, vec4(_e315)), mix(_e320, _e323, vec4(_e325)), vec4(_e329));
        let _e332 = h;
        part = i32((4f * _e332));
        let _e335 = light;
        let _e336 = part;
        let _e338 = depth[_e336];
        let _e339 = part;
        if (_e339 < 3i) {
            let _e341 = part;
            let _e344 = depth[(_e341 + 1i)];
            local_1 = _e344;
        } else {
            local_1 = 0f;
        }
        let _e345 = local_1;
        let _e346 = h;
        let _e352 = inside;
        light = mix(_e335, exp(-(mix(_e338, _e345, fract((4f * _e346))))), _e352);
    }
    let _e354 = light;
    let _e356 = (*map)[3u];
    return mix(1f, _e354, _e356);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e230 = (*at_1);
    (*at_1) = clamp(_e230, 0f, 8f);
    let _e232 = (*at_1);
    k = min(i32(_e232), 7i);
    let _e235 = k;
    if (_e235 == 0i) {
        local_2 = 0f;
    } else {
        let _e237 = k;
        if (_e237 <= 4i) {
            let _e239 = k;
            let _e242 = (*smokeNear)[(_e239 - 1i)];
            local_3 = _e242;
        } else {
            let _e243 = k;
            let _e246 = (*smokeFar)[(_e243 - 5i)];
            local_3 = _e246;
        }
        let _e247 = local_3;
        local_2 = _e247;
    }
    let _e248 = local_2;
    before = _e248;
    let _e249 = k;
    if (_e249 < 4i) {
        let _e251 = k;
        let _e253 = (*smokeNear)[_e251];
        local_4 = _e253;
    } else {
        let _e254 = k;
        let _e257 = (*smokeFar)[(_e254 - 4i)];
        local_4 = _e257;
    }
    let _e258 = local_4;
    smokeAfter = _e258;
    let _e259 = before;
    let _e260 = smokeAfter;
    let _e261 = (*at_1);
    let _e262 = k;
    return exp(-(mix(_e259, _e260, (_e261 - f32(_e262)))));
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
    var phi_1441_: bool;
    var phi_1480_: bool;
    var phi_1491_: bool;

    phi_1441_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e243 = unnamed.smokeMap[3i][2u];
        phi_1441_ = (_e243 < 0.5f);
    }
    let _e246 = phi_1441_;
    if _e246 {
        return 1f;
    }
    let _e249 = unnamed.smokeMap[2i];
    let _e250 = (*p_1);
    at_2 = dot(_e249, vec4<f32>(_e250.x, _e250.y, _e250.z, 1f));
    let _e258 = unnamed.smokeMap[0i];
    let _e259 = (*p_1);
    let _e267 = unnamed.smokeMap[1i];
    let _e268 = (*p_1);
    uv = vec2<f32>(dot(_e258, vec4<f32>(_e259.x, _e259.y, _e259.z, 1f)), dot(_e267, vec4<f32>(_e268.x, _e268.y, _e268.z, 1f)));
    let _e275 = at_2;
    let _e276 = (_e275 <= 0f);
    phi_1480_ = _e276;
    if !(_e276) {
        let _e278 = uv;
        phi_1480_ = any((_e278 < vec2<f32>(0f, 0f)));
    }
    let _e282 = phi_1480_;
    phi_1491_ = _e282;
    if !(_e282) {
        let _e284 = uv;
        let _e288 = unnamed.smokeMap[3i][1u];
        phi_1491_ = any((_e284 >= vec2((_e288 - 1f))));
    }
    let _e294 = phi_1491_;
    if _e294 {
        return 1f;
    }
    let _e295 = uv;
    a = vec2<i32>(_e295);
    side_1 = vec2<i32>(2i, 1i);
    let _e300 = unnamed.smokeMap[3i][0u];
    let _e303 = a;
    let _e304 = side_1;
    corner = (vec2<i32>(i32(_e300), 0i) + (_e303 * _e304));
    let _e307 = uv;
    let _e308 = a;
    f_1 = (_e307 - vec2<f32>(_e308));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e311 = n;
        if (_e311 < 4i) {
            let _e313 = n;
            let _e315 = n;
            smokeStep = vec2<i32>((_e313 & 1i), (_e315 >> u32(1i)));
            let _e319 = corner;
            let _e320 = smokeStep;
            let _e321 = side_1;
            texel_1 = (_e319 + (_e320 * _e321));
            let _e325 = smokeStep[0u];
            if (_e325 == 1i) {
                let _e328 = f_1[0u];
                local_5 = _e328;
            } else {
                let _e330 = f_1[0u];
                local_5 = (1f - _e330);
            }
            let _e332 = local_5;
            let _e334 = smokeStep[1u];
            if (_e334 == 1i) {
                let _e337 = f_1[1u];
                local_6 = _e337;
            } else {
                let _e339 = f_1[1u];
                local_6 = (1f - _e339);
            }
            let _e341 = local_6;
            share = (_e332 * _e341);
            let _e343 = share;
            let _e344 = texel_1;
            let _e345 = textureLoad(localLightDataTexture, _e344, 0i);
            let _e347 = smokeNear_1;
            smokeNear_1 = (_e347 + (_e345 * _e343));
            let _e349 = share;
            let _e350 = texel_1;
            let _e352 = textureLoad(localLightDataTexture, (_e350 + vec2<i32>(1i, 0i)), 0i);
            let _e354 = smokeFar_1;
            smokeFar_1 = (_e354 + (_e352 * _e349));
            continue;
        } else {
            break;
        }
        continuing {
            let _e356 = n;
            n = (_e356 + 1i);
        }
    }
    let _e358 = smokeNear_1;
    param_1 = _e358;
    let _e359 = smokeFar_1;
    param_2 = _e359;
    let _e360 = at_2;
    param_3 = _e360;
    let _e361 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e361;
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
    var phi_1195_: bool;
    var phi_1202_: bool;
    var phi_1281_: bool;
    var phi_1288_: bool;

    let _e233 = unnamed.cascadeView[3u];
    count = i32(_e233);
    let _e235 = count;
    if (_e235 == 0i) {
        let _e239 = unnamed_1.fogMatrices[1i];
        let _e240 = (*p_2);
        c_1 = (_e239 * vec4<f32>(_e240.x, _e240.y, _e240.z, 1f));
        let _e246 = c_1;
        let _e249 = c_1[3u];
        q = (_e246.xyz / vec3(_e249));
        let _e252 = q;
        uv_1 = ((_e252.xy * 0.5f) + vec2(0.5f));
        let _e258 = uv_1[1u];
        uv_1[1u] = (1f - _e258);
        let _e261 = uv_1;
        let _e263 = any((_e261 < vec2<f32>(0f, 0f)));
        phi_1195_ = _e263;
        if !(_e263) {
            let _e265 = uv_1;
            phi_1195_ = any((_e265 > vec2<f32>(1f, 1f)));
        }
        let _e269 = phi_1195_;
        phi_1202_ = _e269;
        if !(_e269) {
            let _e272 = q[2u];
            phi_1202_ = (_e272 > 1f);
        }
        let _e275 = phi_1202_;
        if _e275 {
            return 1f;
        }
        let _e277 = q[2u];
        let _e279 = uv_1;
        let _e280 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e279, 0f);
        return step((_e277 - 0.0015f), _e280.x);
    }
    let _e283 = (*p_2);
    let _e286 = unnamed_1.fogData[0i];
    let _e290 = unnamed.cascadeView;
    depth_1 = dot((_e283 - _e286.xyz), _e290.xyz);
    i = 0i;
    loop {
        let _e293 = i;
        if (_e293 < 4i) {
            let _e295 = i;
            let _e296 = count;
            if (_e295 >= _e296) {
                break;
            }
            let _e298 = depth_1;
            let _e299 = i;
            let _e302 = unnamed.cascadeSplits[_e299];
            if (_e298 > _e302) {
                continue;
            }
            let _e304 = i;
            let _e307 = unnamed.cascadeMatrices[_e304];
            let _e308 = (*p_2);
            c_2 = (_e307 * vec4<f32>(_e308.x, _e308.y, _e308.z, 1f));
            let _e314 = c_2;
            uv_2 = ((_e314.xy * 0.5f) + vec2(0.5f));
            let _e320 = uv_2[1u];
            uv_2[1u] = (1f - _e320);
            let _e323 = uv_2;
            let _e325 = any((_e323 < vec2<f32>(0f, 0f)));
            phi_1281_ = _e325;
            if !(_e325) {
                let _e327 = uv_2;
                phi_1281_ = any((_e327 > vec2<f32>(1f, 1f)));
            }
            let _e331 = phi_1281_;
            phi_1288_ = _e331;
            if !(_e331) {
                let _e334 = c_2[2u];
                phi_1288_ = (_e334 > 1f);
            }
            let _e337 = phi_1288_;
            if _e337 {
                return 1f;
            }
            let _e339 = c_2[2u];
            let _e340 = i;
            let _e343 = unnamed.cascadeTexels[_e340];
            let _e345 = i;
            let _e348 = unnamed.cascadeDepths[_e345];
            z = (_e339 - ((1.5f * _e343) / _e348));
            let _e351 = z;
            let _e352 = i;
            let _e355 = uv_2[0u];
            let _e357 = count;
            let _e361 = uv_2[1u];
            let _e363 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e352) + _e355) / f32(_e357)), _e361), 0f);
            return step(_e351, _e363.x);
        } else {
            break;
        }
        continuing {
            let _e366 = i;
            i = (_e366 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1847_: bool;

    let _e223 = (*ray);
    a_1 = abs(_e223);
    let _e226 = a_1[0u];
    let _e228 = a_1[1u];
    let _e229 = (_e226 >= _e228);
    phi_1847_ = _e229;
    if _e229 {
        let _e231 = a_1[0u];
        let _e233 = a_1[2u];
        phi_1847_ = (_e231 >= _e233);
    }
    let _e236 = phi_1847_;
    if _e236 {
        let _e238 = (*ray)[0u];
        return select(1i, 0i, (_e238 >= 0f));
    }
    let _e242 = a_1[1u];
    let _e244 = a_1[2u];
    if (_e242 >= _e244) {
        let _e247 = (*ray)[1u];
        return select(3i, 2i, (_e247 >= 0f));
    }
    let _e251 = (*ray)[2u];
    return select(5i, 4i, (_e251 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e222 = (*index);
    let _e224 = (*index);
    let _e228 = textureLoad(localLightDataTexture, vec2<i32>((_e222 & 255i), (_e224 >> u32(8i))), 0i);
    return _e228;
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
    var phi_1764_: bool;
    var phi_1783_: bool;

    let _e249 = unnamed.localLights[1i][3u];
    let _e251 = (*i_1);
    let _e255 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e249) + (3i * (_e251 - i32(_e255))));
    let _e260 = (*ray_1);
    let _e262 = smokeMore;
    param_4 = (_e262 + 1i);
    let _e264 = lightTexel_u0028_i1_u003b((&param_4));
    let _e267 = smokeMore;
    param_5 = (_e267 + 2i);
    let _e269 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e260) - _e264.w) * _e269.w);
    let _e272 = at_3;
    if (_e272 <= 0f) {
        return 1f;
    }
    let _e274 = (*ray_1);
    let _e276 = (*ray_1)[0u];
    let _e279 = (*ray_1)[1u];
    let _e283 = (*ray_1)[2u];
    o = (_e274 / vec3(max(((abs(_e276) + abs(_e279)) + abs(_e283)), 0.000000001f)));
    let _e290 = o[2u];
    if (_e290 >= 0f) {
        let _e292 = o;
        local_7 = _e292.xy;
    } else {
        let _e294 = o;
        let _e300 = o[0u];
        let _e304 = o[1u];
        local_7 = ((vec2(1f) - abs(_e294.yx)) * vec2<f32>(select(-1f, 1f, (_e300 >= 0f)), select(-1f, 1f, (_e304 >= 0f))));
    }
    let _e309 = local_7;
    q_1 = _e309;
    let _e310 = q_1;
    uv_3 = ((((_e310 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e317 = uv_3;
    first = floor(_e317);
    let _e319 = uv_3;
    let _e320 = first;
    f_2 = (_e319 - _e320);
    let _e325 = unnamed.smokeMap[3i][0u];
    let _e327 = (*smokeSlot);
    let _e340 = unnamed.smokeMap[3i][1u];
    let _e342 = (*smokeSlot);
    origin = vec2<i32>((i32(_e325) + (128i * (_e327 - (i32(floor((f32(_e327) / f32(2i)))) * 2i)))), (i32(_e340) + (64i * (_e342 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e347 = n_1;
        if (_e347 < 4i) {
            let _e349 = n_1;
            let _e351 = n_1;
            smokeStep_1 = vec2<i32>((_e349 & 1i), (_e351 >> u32(1i)));
            let _e355 = first;
            let _e357 = smokeStep_1;
            texel_2 = (vec2<i32>(_e355) + _e357);
            let _e360 = smokeStep_1[0u];
            if (_e360 == 1i) {
                let _e363 = f_2[0u];
                local_8 = _e363;
            } else {
                let _e365 = f_2[0u];
                local_8 = (1f - _e365);
            }
            let _e367 = local_8;
            let _e369 = smokeStep_1[1u];
            if (_e369 == 1i) {
                let _e372 = f_2[1u];
                local_9 = _e372;
            } else {
                let _e374 = f_2[1u];
                local_9 = (1f - _e374);
            }
            let _e376 = local_9;
            share_1 = (_e367 * _e376);
            let _e379 = texel_2[0u];
            let _e380 = (_e379 < 0i);
            phi_1764_ = _e380;
            if !(_e380) {
                let _e383 = texel_2[0u];
                phi_1764_ = (_e383 > 63i);
            }
            let _e386 = phi_1764_;
            if _e386 {
                let _e388 = texel_2[0u];
                let _e391 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e388, 0i, 63i), (63i - _e391));
            }
            let _e395 = texel_2[1u];
            let _e396 = (_e395 < 0i);
            phi_1783_ = _e396;
            if !(_e396) {
                let _e399 = texel_2[1u];
                phi_1783_ = (_e399 > 63i);
            }
            let _e402 = phi_1783_;
            if _e402 {
                let _e404 = texel_2[0u];
                let _e407 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e404), clamp(_e407, 0i, 63i));
            }
            let _e410 = origin;
            let _e411 = texel_2;
            texel_2 = (_e410 + (clamp(_e411, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e415 = share_1;
            let _e416 = texel_2;
            let _e417 = textureLoad(localLightDataTexture, _e416, 0i);
            let _e419 = smokeNear_2;
            smokeNear_2 = (_e419 + (_e417 * _e415));
            let _e421 = share_1;
            let _e422 = texel_2;
            let _e424 = textureLoad(localLightDataTexture, (_e422 + vec2<i32>(1i, 0i)), 0i);
            let _e426 = smokeFar_2;
            smokeFar_2 = (_e426 + (_e424 * _e421));
            continue;
        } else {
            break;
        }
        continuing {
            let _e428 = n_1;
            n_1 = (_e428 + 1i);
        }
    }
    let _e430 = smokeNear_2;
    param_6 = _e430;
    let _e431 = smokeFar_2;
    param_7 = _e431;
    let _e432 = at_3;
    param_8 = _e432;
    let _e433 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e433;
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
    var phi_1902_: bool;
    var phi_1955_: bool;
    var phi_2055_: bool;
    var phi_2066_: bool;

    let _e252 = (*kind);
    if (abs((_e252 - 0.5f)) > 1f) {
        let _e259 = unnamed.localLights[1i][3u];
        let _e261 = (*i_2);
        let _e265 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e259) + (3i * (_e261 - i32(_e265))));
        let _e270 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e270;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e271 = local_10;
    more = _e271;
    phi_1902_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e274 = more[3u];
        phi_1902_ = (_e274 <= 0.5f);
    }
    let _e277 = phi_1902_;
    if _e277 {
        local_11 = 1f;
    } else {
        let _e279 = more[3u];
        let _e282 = (*p_3);
        let _e283 = (*position);
        let _e285 = (*i_2);
        param_10 = _e285;
        param_11 = (i32(_e279) - 1i);
        param_12 = (_e282 - _e283);
        let _e286 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e286;
    }
    let _e287 = local_11;
    seen = _e287;
    let _e288 = (*setting);
    if (_e288 <= 0.5f) {
        let _e290 = seen;
        return _e290;
    }
    let _e291 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e291);
    let _e294 = size[0u];
    edge = (_e294 / 6i);
    let _e296 = (*setting);
    slot = (i32(_e296) - 1i);
    let _e300 = size[1u];
    let _e301 = edge;
    rows = (_e300 / _e301);
    let _e303 = (*kind);
    let _e304 = (_e303 > 0.5f);
    phi_1955_ = _e304;
    if _e304 {
        let _e306 = more[2u];
        phi_1955_ = (_e306 <= 0f);
    }
    let _e309 = phi_1955_;
    if _e309 {
        local_12 = 0i;
    } else {
        let _e310 = (*p_3);
        let _e311 = (*position);
        param_13 = (_e310 - _e311);
        let _e313 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e313;
    }
    let _e314 = local_12;
    face = _e314;
    let _e315 = slot;
    let _e316 = rows;
    let _e318 = face;
    let _e320 = slot;
    let _e321 = rows;
    cell = vec2<i32>(((_e315 / _e316) + _e318), (_e320 - (i32(floor((f32(_e320) / f32(_e321)))) * _e321)));
    let _e333 = unnamed.localLights[0i][0u];
    let _e337 = cell[1u];
    let _e340 = cell[0u];
    at_4 = ((4i * i32(_e333)) + (4i * ((6i * _e337) + _e340)));
    let _e344 = at_4;
    param_14 = _e344;
    let _e345 = lightTexel_u0028_i1_u003b((&param_14));
    let _e346 = at_4;
    param_15 = (_e346 + 1i);
    let _e348 = lightTexel_u0028_i1_u003b((&param_15));
    let _e349 = at_4;
    param_16 = (_e349 + 2i);
    let _e351 = lightTexel_u0028_i1_u003b((&param_16));
    let _e352 = at_4;
    param_17 = (_e352 + 3i);
    let _e354 = lightTexel_u0028_i1_u003b((&param_17));
    let _e376 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e345.x, _e345.y, _e345.z, _e345.w), vec4<f32>(_e348.x, _e348.y, _e348.z, _e348.w), vec4<f32>(_e351.x, _e351.y, _e351.z, _e351.w), vec4<f32>(_e354.x, _e354.y, _e354.z, _e354.w)) * vec4<f32>(_e376.x, _e376.y, _e376.z, 1f));
    let _e383 = clip[3u];
    if (_e383 <= 0f) {
        let _e385 = seen;
        return _e385;
    }
    let _e386 = clip;
    let _e389 = clip[3u];
    q_2 = (_e386.xyz / vec3(_e389));
    let _e393 = q_2[2u];
    let _e394 = (_e393 < 0f);
    phi_2055_ = _e394;
    if !(_e394) {
        let _e397 = q_2[2u];
        phi_2055_ = (_e397 > 1f);
    }
    let _e400 = phi_2055_;
    phi_2066_ = _e400;
    if !(_e400) {
        let _e402 = q_2;
        phi_2066_ = any((abs(_e402.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e408 = phi_2066_;
    if _e408 {
        let _e409 = seen;
        return _e409;
    }
    let _e410 = q_2;
    uv_4 = ((_e410.xy * 0.5f) + vec2(0.5f));
    let _e416 = uv_4[1u];
    uv_4[1u] = (1f - _e416);
    let _e419 = uv_4;
    let _e420 = edge;
    let _e424 = edge;
    texel_3 = clamp(vec2<i32>((_e419 * f32(_e420))), vec2<i32>(0i, 0i), vec2((_e424 - 1i)));
    let _e429 = q_2[2u];
    let _e430 = edge;
    let _e431 = cell;
    let _e434 = texel_3;
    let _e436 = textureLoad(localShadowMapTexture, ((vec2(_e430) * _e431) + _e434), 0i);
    lit = step(_e429, _e436.x);
    let _e439 = seen;
    let _e440 = lit;
    let _e441 = (*setting);
    return (_e439 * mix(_e440, 1f, fract(_e441)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e224 = (*g);
    let _e225 = (*g);
    let _e228 = (*g);
    let _e230 = (*c_3);
    d = ((1f + (_e224 * _e225)) - ((2f * _e228) * _e230));
    let _e233 = (*g);
    let _e234 = (*g);
    let _e237 = d;
    let _e239 = d;
    return ((1f - (_e233 * _e234)) / ((12.566371f * _e237) * sqrt(_e239)));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_18: i32;
    var local_13: f32;

    let _e227 = (*kind_1);
    if (abs((_e227 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e234 = unnamed.localLights[1i][3u];
    let _e236 = (*i_3);
    let _e240 = unnamed.localLights[0i][0u];
    param_18 = (i32(_e234) + (3i * (_e236 - i32(_e240))));
    let _e245 = lightTexel_u0028_i1_u003b((&param_18));
    power = _e245.y;
    let _e247 = power;
    if (_e247 == 0f) {
        local_13 = 1f;
    } else {
        let _e249 = (*d2_);
        let _e251 = power;
        local_13 = pow(max(_e249, 0.0001f), _e251);
    }
    let _e253 = local_13;
    return _e253;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_4: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_2: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_14: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_19: i32;
    var entry: vec2<f32>;
    var local_15: vec2<f32>;
    var first_1: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k_1: i32;
    var item: i32;
    var i_4: i32;
    var param_20: i32;
    var source: vec4<f32>;
    var param_21: i32;
    var intensity: vec4<f32>;
    var param_22: i32;
    var delta: vec3<f32>;
    var d2_1: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_23: i32;
    var param_24: f32;
    var param_25: f32;
    var settings: vec4<f32>;
    var param_26: i32;
    var cone: vec4<f32>;
    var param_27: i32;
    var angle: f32;
    var param_28: f32;
    var param_29: f32;
    var param_30: i32;
    var param_31: f32;
    var param_32: f32;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var phi_2359_: bool;

    let _e271 = unnamed.localLights[0i][0u];
    if (_e271 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e275 = unnamed.localLights[1i];
    grid = _e275;
    let _e278 = unnamed.localLights[2i];
    slices = _e278;
    let _e279 = (*range);
    let _e281 = slices[0u];
    if (_e279 <= _e281) {
        local_14 = 0i;
    } else {
        let _e283 = (*range);
        let _e285 = slices[0u];
        let _e289 = slices[1u];
        local_14 = i32(floor((log((_e283 / _e285)) * _e289)));
    }
    let _e293 = local_14;
    slice = _e293;
    let _e294 = slice;
    let _e296 = grid[2u];
    if (_e294 >= i32(_e296)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e299 = slice;
    let _e301 = grid[1u];
    let _e305 = (*tile)[1u];
    let _e308 = grid[0u];
    let _e312 = (*tile)[0u];
    cluster = ((((_e299 * i32(_e301)) + _e305) * i32(_e308)) + _e312);
    let _e315 = grid[3u];
    let _e317 = cluster;
    param_19 = (i32(_e315) + (_e317 / 2i));
    let _e320 = lightTexel_u0028_i1_u003b((&param_19));
    ranges = _e320;
    let _e321 = cluster;
    if ((_e321 & 1i) == 0i) {
        let _e324 = ranges;
        local_15 = _e324.xy;
    } else {
        let _e326 = ranges;
        local_15 = _e326.zw;
    }
    let _e328 = local_15;
    entry = _e328;
    let _e330 = entry[0u];
    first_1 = i32(_e330);
    let _e333 = entry[1u];
    count_1 = i32(_e333);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e335 = k_1;
        let _e336 = count_1;
        if (_e335 < _e336) {
            let _e338 = first_1;
            let _e339 = k_1;
            item = (_e338 + _e339);
            let _e342 = slices[2u];
            let _e344 = item;
            param_20 = (i32(_e342) + (_e344 / 4i));
            let _e347 = lightTexel_u0028_i1_u003b((&param_20));
            let _e348 = item;
            let _e349 = (_e348 & 3i);
            i_4 = i32(select(select(select(_e347[0i], _e347[1i], (1i == _e349)), _e347[2i], (2i == _e349)), _e347[3i], (3i == _e349)));
            let _e365 = i_4;
            param_21 = (4i * _e365);
            let _e367 = lightTexel_u0028_i1_u003b((&param_21));
            source = _e367;
            let _e368 = i_4;
            param_22 = ((4i * _e368) + 1i);
            let _e371 = lightTexel_u0028_i1_u003b((&param_22));
            intensity = _e371;
            let _e372 = source;
            let _e374 = (*p_4);
            delta = (_e372.xyz - _e374);
            let _e376 = delta;
            let _e377 = delta;
            d2_1 = dot(_e376, _e377);
            let _e380 = source[3u];
            let _e382 = source[3u];
            r2_ = (_e380 * _e382);
            let _e384 = d2_1;
            let _e386 = d2_1;
            let _e387 = r2_;
            if ((_e384 <= 0.00000000000000000001f) || (_e386 >= _e387)) {
                continue;
            }
            let _e390 = delta;
            let _e391 = d2_1;
            toward = (_e390 * inverseSqrt(_e391));
            let _e394 = d2_1;
            let _e395 = r2_;
            ratio = (_e394 / _e395);
            let _e397 = ratio;
            let _e398 = ratio;
            cutoff = max(0f, (1f - (_e397 * _e398)));
            let _e402 = cutoff;
            let _e403 = cutoff;
            let _e405 = d2_1;
            let _e408 = i_4;
            param_23 = _e408;
            let _e410 = intensity[3u];
            param_24 = _e410;
            let _e411 = d2_1;
            param_25 = _e411;
            let _e412 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_23), (&param_24), (&param_25));
            attenuation = (((_e402 * _e403) / max(_e405, 0.01f)) * _e412);
            let _e414 = i_4;
            param_26 = ((4i * _e414) + 3i);
            let _e417 = lightTexel_u0028_i1_u003b((&param_26));
            settings = _e417;
            let _e419 = intensity[3u];
            if (_e419 > 0.5f) {
                let _e421 = i_4;
                param_27 = ((4i * _e421) + 2i);
                let _e424 = lightTexel_u0028_i1_u003b((&param_27));
                cone = _e424;
                let _e425 = cone;
                let _e427 = toward;
                angle = dot(_e425.xyz, -(_e427));
                let _e430 = angle;
                let _e432 = cone[3u];
                if (_e430 <= _e432) {
                    continue;
                }
                let _e435 = settings[0u];
                let _e437 = cone[3u];
                if (_e435 > _e437) {
                    let _e440 = cone[3u];
                    let _e442 = settings[0u];
                    let _e443 = angle;
                    let _e445 = attenuation;
                    attenuation = (_e445 * smoothstep(_e440, _e442, _e443));
                }
            }
            let _e448 = settings[2u];
            let _e449 = (*ray_2);
            let _e450 = toward;
            let _e452 = (*g_1);
            param_28 = _e452;
            param_29 = dot(_e449, _e450);
            let _e453 = phase_u0028_f1_u003b_f1_u003b((&param_28), (&param_29));
            let _e455 = attenuation;
            attenuation = (_e455 * (_e448 * _e453));
            let _e457 = attenuation;
            let _e458 = (_e457 > 0f);
            phi_2359_ = _e458;
            if _e458 {
                let _e460 = settings[1u];
                phi_2359_ = (_e460 > 0.5f);
            }
            let _e463 = phi_2359_;
            if _e463 {
                let _e464 = i_4;
                param_30 = _e464;
                let _e466 = settings[1u];
                param_31 = _e466;
                let _e468 = intensity[3u];
                param_32 = _e468;
                let _e469 = source;
                param_33 = _e469.xyz;
                let _e471 = (*p_4);
                param_34 = _e471;
                let _e472 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_30), (&param_31), (&param_32), (&param_33), (&param_34));
                let _e473 = attenuation;
                attenuation = (_e473 * _e472);
            }
            let _e475 = intensity;
            let _e477 = attenuation;
            let _e479 = sum;
            sum = (_e479 + (_e475.xyz * _e477));
            continue;
        } else {
            break;
        }
        continuing {
            let _e481 = k_1;
            k_1 = (_e481 + 1i);
        }
    }
    let _e483 = sum;
    return _e483;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, t: ptr<function, f32>, ray_3: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;
    var param_37: vec2<i32>;
    var param_38: vec3<f32>;
    var param_39: f32;
    var lit_1: f32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: vec4<f32>;
    var param_45: vec4<f32>;

    let _e244 = unnamed_1.fogData[5i];
    let _e250 = unnamed.weatherData[1i][2u];
    let _e253 = unnamed.weatherData[3i];
    sky = ((_e244.xyz * 3.1415927f) + (_e253.xyz * _e250));
    let _e260 = unnamed_1.fogData[4i][1u];
    if (_e260 > 0f) {
        let _e265 = unnamed_1.fogData[4i][1u];
        let _e267 = (*p_5);
        param_35 = _e267;
        let _e268 = (*t);
        param_36 = _e268;
        let _e269 = (*tile_1);
        param_37 = _e269;
        let _e270 = (*ray_3);
        param_38 = _e270;
        param_39 = 0f;
        let _e271 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_35), (&param_36), (&param_37), (&param_38), (&param_39));
        let _e273 = sky;
        sky = (_e273 + (_e271 * (_e265 * 4f)));
    }
    let _e276 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e276, 0f));
    let _e279 = lit_1;
    if (_e279 > 0f) {
        let _e281 = (*p_5);
        param_40 = _e281;
        let _e282 = sunShadow_u0028_vf3_u003b((&param_40));
        let _e283 = (*p_5);
        param_41 = _e283;
        let _e284 = smokeSun_u0028_vf3_u003b((&param_41));
        let _e286 = lit_1;
        lit_1 = (_e286 * (_e282 * _e284));
    }
    let _e288 = (*clouds);
    let _e289 = lit_1;
    if (_e288 && (_e289 > 0f)) {
        let _e292 = (*p_5);
        param_42 = _e292;
        let _e293 = (*l_1);
        param_43 = _e293;
        let _e295 = unnamed.cloudLayer;
        param_44 = _e295;
        let _e297 = unnamed.cloudMap;
        param_45 = _e297;
        let _e298 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_42), (&param_43), (&param_44), (&param_45));
        let _e299 = lit_1;
        lit_1 = (_e299 * _e298);
    }
    let _e303 = unnamed.weatherData[20i];
    let _e305 = sky;
    let _e306 = (*sun);
    let _e307 = lit_1;
    let _e311 = unnamed_1.fogData[48i];
    return (_e303.xyz * (_e305 + (_e311.xyz * (_e306 * _e307))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e227 = unnamed.rainMap[2i][1u];
    side_2 = i32(_e227);
    let _e229 = side_2;
    let _e231 = (*at_5);
    (*at_5) = (_e231 & vec2((_e229 - 1i)));
    let _e234 = (*layer_1);
    let _e235 = side_2;
    let _e241 = (*at_5)[0u];
    let _e246 = (*at_5)[1u];
    let _e248 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e234 * (_e235 >> u32(2i)))) + (_e241 >> u32(2i))), _e246), 0i);
    let _e250 = (*at_5)[0u];
    let _e251 = (_e250 & 3i);
    return select(select(select(_e248[0i], _e248[1i], (1i == _e251)), _e248[2i], (2i == _e251)), _e248[3i], (3i == _e251));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_6: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_16: f32;
    var window: vec4<f32>;
    var at_6: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_4: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_46: vec2<i32>;
    var param_47: i32;
    var param_48: vec2<i32>;
    var param_49: i32;
    var param_50: vec2<i32>;
    var param_51: i32;
    var param_52: vec2<i32>;
    var param_53: i32;
    var covered: vec4<f32>;
    var phi_777_: bool;

    let _e242 = (*layer_2);
    if (_e242 == 0i) {
        let _e247 = unnamed.rainMap[2i][2u];
        local_16 = _e247;
    } else {
        let _e251 = unnamed.rainMap[2i][3u];
        local_16 = _e251;
    }
    let _e252 = local_16;
    if (_e252 < 0.5f) {
        return 0f;
    }
    let _e254 = (*layer_2);
    let _e257 = unnamed.rainMap[_e254];
    window = _e257;
    let _e258 = (*p_6);
    let _e260 = window;
    let _e263 = (*p_6)[1u];
    let _e269 = unnamed.rainMap[2i][0u];
    let _e272 = (*n_2);
    at_6 = ((((_e258.xz + (_e260.zw * _e263)) / vec2(_e269)) + (_e272.xz * 1.5f)) - vec2(0.5f));
    let _e279 = (*p_6)[1u];
    let _e283 = unnamed.rainMap[2i][0u];
    let _e286 = (*n_2)[1u];
    height = (_e279 + ((1.5f * _e283) * _e286));
    let _e289 = at_6;
    first_2 = floor(_e289);
    let _e291 = first_2;
    let _e292 = window;
    inside_1 = (_e291 - _e292.xy);
    let _e295 = inside_1;
    let _e297 = any((_e295 < vec2<f32>(0f, 0f)));
    phi_777_ = _e297;
    if !(_e297) {
        let _e299 = inside_1;
        let _e303 = unnamed.rainMap[2i][1u];
        phi_777_ = any((_e299 >= vec2((_e303 - 1f))));
    }
    let _e309 = phi_777_;
    if _e309 {
        return 0f;
    }
    let _e310 = first_2;
    texel_4 = vec2<i32>(_e310);
    let _e312 = at_6;
    let _e313 = first_2;
    f_3 = (_e312 - _e313);
    let _e315 = texel_4;
    param_46 = _e315;
    let _e316 = (*layer_2);
    param_47 = _e316;
    let _e317 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_46), (&param_47));
    let _e318 = texel_4;
    param_48 = (_e318 + vec2<i32>(1i, 0i));
    let _e320 = (*layer_2);
    param_49 = _e320;
    let _e321 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_48), (&param_49));
    let _e322 = texel_4;
    param_50 = (_e322 + vec2<i32>(0i, 1i));
    let _e324 = (*layer_2);
    param_51 = _e324;
    let _e325 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_50), (&param_51));
    let _e326 = texel_4;
    param_52 = (_e326 + vec2<i32>(1i, 1i));
    let _e328 = (*layer_2);
    param_53 = _e328;
    let _e329 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_52), (&param_53));
    above = vec4<f32>(_e317, _e321, _e325, _e329);
    let _e331 = above;
    let _e332 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e331 > vec4(_e332)));
    let _e337 = covered[0u];
    let _e339 = covered[1u];
    let _e341 = f_3[0u];
    let _e344 = covered[2u];
    let _e346 = covered[3u];
    let _e348 = f_3[0u];
    let _e351 = f_3[1u];
    return mix(mix(_e337, _e339, _e341), mix(_e344, _e346, _e348), _e351);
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

    let _e235 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e235);
    let _e239 = unnamed.weatherData[2i];
    let _e244 = unnamed.weatherData[3i][3u];
    slant = (_e239.xy / vec2(max(_e244, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e248 = i_5;
        if (_e248 < 8i) {
            let _e250 = i_5;
            let _e251 = count_2;
            if (_e250 >= _e251) {
                break;
            }
            let _e253 = i_5;
            let _e258 = unnamed.weatherData[(4i + (2i * _e253))];
            lo = _e258.xyz;
            let _e260 = i_5;
            let _e265 = unnamed.weatherData[(5i + (2i * _e260))];
            hi = _e265.xyz;
            let _e268 = lo[1u];
            let _e270 = (*p_7)[1u];
            h_1 = (_e268 - _e270);
            let _e272 = h_1;
            if (_e272 < 0f) {
                continue;
            }
            let _e274 = (*p_7);
            let _e276 = slant;
            let _e277 = h_1;
            q_3 = (_e274.xz - (_e276 * _e277));
            let _e281 = q_3[0u];
            let _e283 = lo[0u];
            let _e286 = hi[0u];
            let _e288 = q_3[0u];
            let _e292 = q_3[1u];
            let _e294 = lo[2u];
            let _e297 = hi[2u];
            let _e299 = q_3[1u];
            inside_2 = min(min((_e281 - _e283), (_e286 - _e288)), min((_e292 - _e294), (_e297 - _e299)));
            let _e303 = h_1;
            edge_1 = (0.08f + (0.03f * _e303));
            let _e306 = cover;
            let _e307 = edge_1;
            let _e309 = edge_1;
            let _e310 = inside_2;
            cover = max(_e306, smoothstep(-(_e307), _e309, _e310));
            continue;
        } else {
            break;
        }
        continuing {
            let _e313 = i_5;
            i_5 = (_e313 + 1i);
        }
    }
    let _e315 = cover;
    return _e315;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: i32;

    let _e227 = (*p_8);
    param_54 = _e227;
    let _e228 = shelterCover_u0028_vf3_u003b((&param_54));
    let _e229 = (*p_8);
    param_55 = _e229;
    param_56 = vec3<f32>(0f, 1f, 0f);
    let _e230 = (*layer_3);
    param_57 = _e230;
    let _e231 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
    return max(_e228, _e231);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_2: vec3<f32>;

    let _e223 = (*p_9);
    a_2 = fract((_e223.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e227 = a_2;
    let _e228 = a_2;
    let _e233 = a_2;
    a_2 = (_e233 + vec3(dot(_e227, (_e228.yzx + vec3(33.33f)))));
    let _e237 = a_2[0u];
    let _e239 = a_2[1u];
    let _e242 = a_2[2u];
    return fract(((_e237 + _e239) * _e242));
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_1: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered_1: f32;
    var layer_4: i32;
    var radius: f32;
    var t_1: f32;
    var p_10: vec3<f32>;
    var u: f32;
    var seed: f32;
    var seen_1: f32;
    var around: f32;
    var width: f32;
    var x: f32;
    var column: f32;
    var y: f32;
    var param_58: vec2<f32>;
    var cell_1: vec2<f32>;
    var param_59: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_60: vec2<f32>;
    var along: f32;
    var param_61: vec2<f32>;
    var a_3: f32;
    var param_62: vec2<f32>;
    var param_63: vec3<f32>;
    var param_64: i32;
    var param_65: vec3<f32>;
    var param_66: f32;
    var param_67: vec3<f32>;
    var param_68: vec3<f32>;
    var param_69: f32;
    var param_70: vec2<i32>;
    var param_71: bool;
    var param_72: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_2: vec2<f32>;
    var param_73: vec2<f32>;
    var center: vec2<f32>;
    var param_74: vec2<f32>;
    var param_75: vec2<f32>;
    var param_76: vec2<f32>;
    var r: f32;
    var a_4: f32;
    var param_77: vec3<f32>;
    var param_78: i32;
    var param_79: vec3<f32>;
    var param_80: f32;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var param_83: f32;
    var param_84: vec2<i32>;
    var param_85: bool;
    var param_86: f32;
    var phi_3053_: bool;
    var phi_3196_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e297 = unnamed.weatherData[21i][0u];
    rain = _e297;
    let _e301 = unnamed.weatherData[21i][1u];
    snow = _e301;
    let _e302 = (*ray_4);
    let _e304 = (*ray_4);
    flat2_ = dot(_e302.xz, _e304.xz);
    let _e307 = rain;
    let _e308 = snow;
    let _e311 = flat2_;
    if (((_e307 + _e308) <= 0f) || (_e311 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e314 = flat2_;
    flatLength = sqrt(_e314);
    let _e317 = (*ray_4)[2u];
    let _e319 = (*ray_4)[0u];
    angle_1 = atan2(_e317, _e319);
    let _e322 = (*ray_4)[2u];
    let _e325 = (*ray_4)[0u];
    let _e327 = flatLength;
    tangent = (vec2<f32>(-(_e322), _e325) / vec2(_e327));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e330 = layer_4;
        if (_e330 < 6i) {
            let _e332 = layer_4;
            radius = (1.5f * exp2(f32(_e332)));
            let _e336 = radius;
            let _e337 = flatLength;
            t_1 = (_e336 / _e337);
            let _e339 = t_1;
            let _e340 = (*dist);
            if (_e339 >= _e340) {
                break;
            }
            let _e342 = (*eye);
            let _e343 = (*ray_4);
            let _e344 = t_1;
            p_10 = (_e342 + (_e343 * _e344));
            let _e347 = angle_1;
            let _e348 = radius;
            u = (_e347 * _e348);
            let _e350 = layer_4;
            seed = (f32(_e350) * 13.7f);
            let _e353 = covered_1;
            let _e355 = (*clearing);
            let _e357 = t_1;
            let _e358 = (*limit);
            seen_1 = ((1f - _e353) * pow(max(_e355, 0.000001f), min((_e357 / _e358), 1f)));
            let _e363 = rain;
            if (_e363 > 0f) {
                let _e365 = radius;
                let _e367 = radius;
                around = floor(((6.2831855f * _e365) / (0.09f + (0.02f * _e367))));
                let _e372 = radius;
                let _e374 = around;
                width = ((6.2831855f * _e372) / _e374);
                let _e376 = u;
                let _e378 = p_10[1u];
                let _e381 = unnamed.weatherData[2i];
                let _e383 = tangent;
                let _e388 = width;
                x = ((_e376 + ((_e378 * dot(_e381.xy, _e383)) / 9f)) / _e388);
                let _e390 = x;
                let _e391 = floor(_e390);
                let _e392 = around;
                column = (_e391 - (floor((_e391 / _e392)) * _e392));
                let _e398 = p_10[1u];
                let _e399 = (*time_1);
                let _e403 = column;
                let _e404 = seed;
                param_58 = vec2<f32>(_e403, (_e404 + 5.3f));
                let _e407 = hash21_u0028_vf2_u003b((&param_58));
                y = (((_e398 + (9f * _e399)) / 1.2f) + _e407);
                let _e409 = column;
                let _e410 = y;
                let _e413 = seed;
                cell_1 = (vec2<f32>(_e409, floor(_e410)) + vec2(_e413));
                let _e416 = cell_1;
                param_59 = _e416;
                let _e417 = hash21_u0028_vf2_u003b((&param_59));
                let _e418 = rain;
                if (_e417 < _e418) {
                    let _e420 = radius;
                    real = (0.0015f + (0.0005f * _e420));
                    let _e423 = real;
                    let _e424 = (*pixelAngle);
                    let _e425 = t_1;
                    let _e428 = width;
                    drawn = min(max(_e423, (_e424 * _e425)), (0.2f * _e428));
                    let _e431 = x;
                    let _e434 = cell_1;
                    param_60 = (_e434 + vec2(3.1f));
                    let _e437 = hash21_u0028_vf2_u003b((&param_60));
                    let _e441 = width;
                    let _e443 = drawn;
                    across = ((abs(((fract(_e431) - 0.2f) - (0.6f * _e437))) * _e441) / _e443);
                    let _e445 = y;
                    let _e447 = cell_1;
                    param_61 = (_e447 + vec2(7.7f));
                    let _e450 = hash21_u0028_vf2_u003b((&param_61));
                    along = (((fract(_e445) - (_e450 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e455 = across;
                    let _e458 = along;
                    let _e460 = along;
                    let _e465 = real;
                    let _e466 = drawn;
                    a_3 = ((max((1f - _e455), 0f) * clamp(((5f * _e458) * (1f - _e460)), 0f, 1f)) * min((_e465 / _e466), 1f));
                    let _e470 = cell_1;
                    param_62 = (_e470 + vec2(11.9f));
                    let _e473 = hash21_u0028_vf2_u003b((&param_62));
                    let _e476 = radius;
                    let _e478 = (*dist);
                    let _e479 = t_1;
                    let _e483 = a_3;
                    a_3 = (_e483 * ((0.3f * (0.5f + _e473)) * smoothstep(0f, (0.1f * _e476), (_e478 - _e479))));
                    let _e485 = a_3;
                    let _e486 = (_e485 > 0f);
                    phi_3053_ = _e486;
                    if _e486 {
                        let _e487 = p_10;
                        param_63 = _e487;
                        param_64 = 0i;
                        let _e488 = airCover_u0028_vf3_u003b_i1_u003b((&param_63), (&param_64));
                        phi_3053_ = (_e488 <= 0.5f);
                    }
                    let _e491 = phi_3053_;
                    if _e491 {
                        let _e492 = a_3;
                        let _e493 = seen_1;
                        let _e495 = p_10;
                        param_65 = _e495;
                        let _e496 = t_1;
                        param_66 = _e496;
                        let _e497 = (*ray_4);
                        param_67 = _e497;
                        let _e498 = (*l_2);
                        param_68 = _e498;
                        let _e499 = (*time_1);
                        param_69 = _e499;
                        let _e500 = (*tile_2);
                        param_70 = _e500;
                        let _e501 = (*clouds_1);
                        param_71 = _e501;
                        param_72 = 0.6f;
                        let _e502 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
                        let _e504 = (*glow);
                        (*glow) = (_e504 + (_e502 * (_e492 * _e493)));
                    }
                }
            }
            let _e506 = snow;
            let _e508 = layer_4;
            if ((_e506 > 0f) && (_e508 < 4i)) {
                fall = 1.4f;
                let _e511 = u;
                let _e513 = p_10[1u];
                let _e516 = unnamed.weatherData[2i];
                let _e518 = tangent;
                let _e521 = fall;
                x_1 = (_e511 + ((_e513 * dot(_e516.xy, _e518)) / _e521));
                let _e525 = p_10[1u];
                let _e526 = fall;
                let _e527 = (*time_1);
                y_1 = (_e525 + (_e526 * _e527));
                let _e530 = x_1;
                let _e531 = y_1;
                let _e536 = seed;
                cell_2 = ((floor((vec2<f32>(_e530, _e531) / vec2(0.35f))) + vec2(_e536)) + vec2(41f));
                let _e541 = cell_2;
                param_73 = _e541;
                let _e542 = hash21_u0028_vf2_u003b((&param_73));
                let _e543 = snow;
                if (_e542 < _e543) {
                    let _e545 = x_1;
                    let _e546 = y_1;
                    let _e553 = cell_2;
                    param_74 = (_e553 + vec2(1.3f));
                    let _e556 = hash21_u0028_vf2_u003b((&param_74));
                    let _e557 = cell_2;
                    param_75 = (_e557 + vec2(9.1f));
                    let _e560 = hash21_u0028_vf2_u003b((&param_75));
                    center = (((floor((vec2<f32>(_e545, _e546) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e556, _e560) * 0.6f)) * 0.35f);
                    let _e565 = (*time_1);
                    let _e567 = cell_2;
                    param_76 = (_e567 + vec2(4.4f));
                    let _e570 = hash21_u0028_vf2_u003b((&param_76));
                    let _e576 = center[0u];
                    center[0u] = (_e576 + (0.06f * sin(((_e565 * 1.7f) + (6.28f * _e570)))));
                    let _e579 = x_1;
                    let _e580 = y_1;
                    let _e582 = center;
                    let _e585 = radius;
                    r = (length((vec2<f32>(_e579, _e580) - _e582)) / (0.012f + (0.004f * _e585)));
                    let _e589 = r;
                    a_4 = ((1f - smoothstep(0.5f, 1f, _e589)) * 0.85f);
                    let _e593 = a_4;
                    let _e594 = (_e593 > 0f);
                    phi_3196_ = _e594;
                    if _e594 {
                        let _e595 = p_10;
                        param_77 = _e595;
                        param_78 = 1i;
                        let _e596 = airCover_u0028_vf3_u003b_i1_u003b((&param_77), (&param_78));
                        phi_3196_ = (_e596 <= 0.5f);
                    }
                    let _e599 = phi_3196_;
                    if _e599 {
                        let _e600 = a_4;
                        let _e601 = covered_1;
                        let _e605 = p_10;
                        param_79 = _e605;
                        let _e606 = t_1;
                        param_80 = _e606;
                        let _e607 = (*ray_4);
                        param_81 = _e607;
                        let _e608 = (*l_2);
                        param_82 = _e608;
                        let _e609 = (*time_1);
                        param_83 = _e609;
                        let _e610 = (*tile_2);
                        param_84 = _e610;
                        let _e611 = (*clouds_1);
                        param_85 = _e611;
                        param_86 = 1f;
                        let _e612 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_79), (&param_80), (&param_81), (&param_82), (&param_83), (&param_84), (&param_85), (&param_86));
                        let _e614 = sum_1;
                        sum_1 = (_e614 + (_e612 * ((_e600 * (1f - _e601)) * 0.9f)));
                        let _e616 = a_4;
                        let _e617 = covered_1;
                        let _e620 = covered_1;
                        covered_1 = (_e620 + (_e616 * (1f - _e617)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e622 = layer_4;
            layer_4 = (_e622 + 1i);
        }
    }
    let _e624 = sum_1;
    let _e625 = covered_1;
    return vec4<f32>(_e624.x, _e624.y, _e624.z, _e625);
}

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p_11: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h_2: f32;
    var q_4: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y_2: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local_17: f32;
    var density: f32;

    let _e236 = (*p_11)[1u];
    let _e240 = unnamed_1.fogData[6i][0u];
    let _e245 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e236 - _e240) / _e245);
    let _e247 = h_2;
    let _e249 = h_2;
    if ((_e247 <= 0f) || (_e249 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e253 = (*p_11)[0u];
    let _e257 = unnamed_1.fogData[7i][0u];
    let _e260 = (*p_11)[1u];
    let _e264 = unnamed_1.fogData[6i][0u];
    let _e267 = (*p_11)[2u];
    let _e271 = unnamed_1.fogData[7i][1u];
    let _e277 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e253 - _e257), (_e260 - _e264), (_e267 - _e271)) / vec3(_e277));
    let _e280 = q_4;
    let _e282 = (_e280.xz * 0.23f);
    let _e286 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e282.x, _e282.y, 0.13f), 0f);
    let _e289 = q_4;
    let _e292 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e289.xz) * 0.57f);
    let _e296 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e292.x, _e292.y, 0.71f), 0f);
    field = ((0.62f * _e286.w) + (0.38f * _e296.w));
    let _e300 = field;
    let _e304 = unnamed_1.fogData[50i][0u];
    let _e309 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e300 - _e304) * _e309), 0f, 1f);
    let _e312 = place;
    if (_e312 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e314 = place;
    let _e318 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e314 * mix(0.25f, 0.75f, _e318)));
    let _e322 = h_2;
    let _e323 = top;
    y_2 = (_e322 / _e323);
    let _e325 = y_2;
    if (_e325 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e330 = unnamed_1.fogData[49i][0u];
    let _e332 = h_2;
    spread = (smoothstep(0.55f, 1f, _e330) * smoothstep(0.6f, 0.85f, _e332));
    let _e335 = h_2;
    let _e339 = unnamed_1.fogData[49i][0u];
    let _e344 = unnamed_1.fogData[49i][0u];
    let _e346 = q_4;
    let _e348 = (_e346.xz * 0.9f);
    let _e352 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e348.x, _e348.y, 0.37f), 0f);
    fold = (_e335 - (((0.1f * _e339) * _e344) * _e352.x));
    let _e356 = place;
    let _e358 = spread;
    let _e359 = place;
    let _e362 = y_2;
    let _e363 = y_2;
    let _e370 = unnamed_1.fogData[49i][0u];
    let _e375 = unnamed_1.fogData[49i][0u];
    let _e378 = fold;
    body = ((mix(sqrt(_e356), 1f, (_e358 * _e359)) * (1f - (_e362 * _e363))) * smoothstep(0f, (0.05f + ((0.12f * _e370) * _e375)), _e378));
    let _e381 = body;
    if (_e381 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e386 = unnamed_1.fogData[49i][1u];
    let _e389 = q_4[1u];
    q_4[1u] = (_e389 - (0.1f * _e386));
    let _e392 = body;
    let _e393 = q_4;
    let _e395 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e393 * 0.62f), 0f);
    left = (_e392 - (0.7f * (1f - _e395.x)));
    let _e400 = left;
    if (_e400 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e402 = (*detail);
    if (_e402 > 0i) {
        let _e404 = (*detail);
        if (_e404 > 1i) {
            let _e406 = q_4;
            let _e408 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e406 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_17 = (1f - _e408.y);
        } else {
            local_17 = 0.45f;
        }
        let _e411 = local_17;
        let _e413 = left;
        left = (_e413 - (0.3f * _e411));
    }
    let _e418 = unnamed_1.fogData[6i][3u];
    let _e419 = left;
    let _e426 = unnamed_1.fogData[49i][0u];
    let _e429 = h_2;
    density = ((_e418 * clamp((7f * _e419), 0f, 1f)) * mix((0.6f - (0.35f * _e426)), 1f, smoothstep(0f, 0.3f, _e429)));
    let _e433 = density;
    let _e438 = unnamed_1.fogData[6i][3u];
    let _e442 = unnamed_1.fogData[6i][1u];
    let _e444 = top;
    let _e445 = h_2;
    let _e448 = place;
    return vec2<f32>(max(_e433, 0f), (((_e438 * _e442) * (_e444 - _e445)) * _e448));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_2: ptr<function, f32>, c_4: ptr<function, f32>) -> f32 {
    var d_1: f32;

    let _e224 = (*g_2);
    let _e225 = (*g_2);
    let _e228 = (*g_2);
    let _e230 = (*c_4);
    d_1 = ((1f + (_e224 * _e225)) - ((2f * _e228) * _e230));
    let _e233 = (*g_2);
    let _e234 = (*g_2);
    let _e237 = d_1;
    let _e239 = d_1;
    return ((1f - (_e233 * _e234)) / ((12.566371f * _e237) * sqrt(_e239)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_18: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_19: vec3<f32>;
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
    var param_87: f32;
    var param_88: f32;
    var param_89: f32;
    var param_90: f32;
    var param_91: f32;
    var param_92: f32;
    var param_93: f32;
    var param_94: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: i32;
    var here: vec2<f32>;
    var param_97: vec3<f32>;
    var param_98: i32;
    var density_1: f32;
    var local_20: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_99: vec3<f32>;
    var param_100: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e274 = unnamed_1.fogData[1i];
    let _e278 = unnamed_1.fogData[1i];
    if (dot(_e274.xyz, _e278.xyz) > 0.000000000001f) {
        let _e284 = unnamed_1.fogData[1i];
        local_18 = normalize(_e284.xyz);
    } else {
        local_18 = vec3<f32>(0f, 0f, 0f);
    }
    let _e287 = local_18;
    l_3 = _e287;
    let _e291 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e291)));
    let _e295 = (*ray_5);
    let _e296 = l_3;
    facing = dot(_e295, _e296);
    let _e299 = l_3[1u];
    if (_e299 > 0f) {
        let _e304 = unnamed_1.fogData[4i][0u];
        let _e308 = unnamed_1.fogData[48i];
        let _e312 = l_3[1u];
        local_19 = ((_e308.xyz * (3.1415927f * _e304)) * smoothstep(0f, 0.02f, _e312));
    } else {
        local_19 = vec3<f32>(0f, 0f, 0f);
    }
    let _e315 = local_19;
    sun_1 = _e315;
    let _e317 = (*span)[1u];
    let _e319 = (*span)[0u];
    reach = (_e317 - _e319);
    let _e322 = (*span)[1u];
    let _e324 = (*span)[0u];
    let _e326 = (*span)[1u];
    ratio_1 = clamp((_e322 / max(_e324, (0.02f * _e326))), 1.01f, 50f);
    let _e332 = (*span)[0u];
    let _e333 = reach;
    let _e334 = ratio_1;
    behind = (_e332 - (_e333 / (_e334 - 1f)));
    let _e338 = ratio_1;
    let _e339 = steps;
    grow = (pow(_e338, (1f / _e339)) - 1f);
    let _e344 = (*span)[0u];
    let _e345 = (*offset);
    let _e347 = (*span)[0u];
    let _e348 = behind;
    let _e351 = grow;
    t_2 = (_e344 + ((_e345 * (_e347 - _e348)) * _e351));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_87 = 0.78f;
    let _e354 = facing;
    param_88 = _e354;
    let _e355 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_87), (&param_88));
    param_89 = -0.25f;
    let _e357 = facing;
    param_90 = _e357;
    let _e358 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_89), (&param_90));
    param_91 = 0.4f;
    let _e361 = facing;
    param_92 = _e361;
    let _e362 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_91), (&param_92));
    param_93 = -0.12f;
    let _e364 = facing;
    param_94 = _e364;
    let _e365 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_93), (&param_94));
    round_ = vec3<f32>(((0.68f * _e355) + (0.32f * _e358)), ((0.68f * _e362) + (0.32f * _e365)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e369 = k_2;
        if (_e369 < 640i) {
            let _e371 = t_2;
            let _e373 = (*span)[1u];
            let _e375 = clear;
            if ((_e371 >= _e373) || (_e375 < 0.01f)) {
                break;
            }
            let _e378 = t_2;
            let _e379 = behind;
            let _e381 = grow;
            dt = ((_e378 - _e379) * _e381);
            let _e383 = (*eye_1);
            let _e384 = (*ray_5);
            let _e385 = t_2;
            p_12 = (_e383 + (_e384 * _e385));
            let _e388 = inside_3;
            if (_e388 == 0i) {
                let _e390 = p_12;
                param_95 = _e390;
                param_96 = 0i;
                let _e391 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_95), (&param_96));
                if (_e391.x <= 0f) {
                    let _e394 = dt;
                    let _e395 = t_2;
                    t_2 = (_e395 + _e394);
                } else {
                    inside_3 = 8i;
                    let _e397 = t_2;
                    let _e398 = dt;
                    let _e402 = (*span)[0u];
                    let _e403 = (*offset);
                    let _e405 = dt;
                    t_2 = max((_e397 - (0.75f * _e398)), (_e402 + ((_e403 * 0.25f) * _e405)));
                }
                continue;
            }
            let _e409 = dt;
            let _e412 = (*span)[1u];
            let _e413 = t_2;
            dt = min((0.25f * _e409), (_e412 - _e413));
            let _e416 = t_2;
            let _e417 = behind;
            let _e420 = grow;
            let _e422 = t_2;
            t_2 = (_e422 + ((0.25f * (_e416 - _e417)) * _e420));
            let _e424 = p_12;
            param_97 = _e424;
            param_98 = 2i;
            let _e425 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_97), (&param_98));
            here = _e425;
            let _e427 = here[0u];
            density_1 = _e427;
            let _e428 = density_1;
            if (_e428 > 0f) {
                local_20 = 8i;
            } else {
                let _e430 = inside_3;
                local_20 = (_e430 - 1i);
            }
            let _e432 = local_20;
            inside_3 = _e432;
            let _e433 = density_1;
            if (_e433 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e438 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e438);
            let _e441 = sun_1[0u];
            let _e443 = sun_1[1u];
            let _e446 = sun_1[2u];
            if (((_e441 + _e443) + _e446) > 0f) {
                n_3 = 0i;
                loop {
                    let _e449 = n_3;
                    if (_e449 < 6i) {
                        let _e451 = p_12;
                        let _e452 = l_3;
                        let _e453 = at_7;
                        let _e454 = stride;
                        let _e459 = n_3;
                        param_99 = (_e451 + (_e452 * (_e453 + (0.5f * _e454))));
                        param_100 = select(1i, 2i, (_e459 < 2i));
                        let _e462 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_99), (&param_100));
                        let _e464 = stride;
                        let _e466 = depth_2;
                        depth_2 = (_e466 + (_e462.x * _e464));
                        let _e468 = stride;
                        let _e469 = at_7;
                        at_7 = (_e469 + _e468);
                        let _e471 = stride;
                        stride = (_e471 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e473 = n_3;
                        n_3 = (_e473 + 1i);
                    }
                }
            }
            let _e475 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e475))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e480 = sun_1;
            let _e481 = beam;
            let _e482 = round_;
            lit_2 = (_e480 * dot(_e481, _e482));
            let _e487 = unnamed_1.fogData[5i];
            let _e491 = unnamed_1.fogData[52i];
            let _e495 = here[1u];
            let _e501 = lit_2;
            lit_2 = (_e501 + ((_e487.xyz + _e491.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e495))))));
            let _e503 = density_1;
            let _e505 = dt;
            pass_ = exp((-(_e503) * _e505));
            let _e508 = clear;
            let _e509 = pass_;
            share_2 = (_e508 * (1f - _e509));
            let _e512 = share_2;
            let _e513 = lit_2;
            let _e515 = light_1;
            light_1 = (_e515 + (_e513 * _e512));
            let _e517 = share_2;
            let _e518 = p_12;
            let _e519 = (*eye_1);
            let _e522 = far;
            far = (_e522 + (_e517 * distance(_e518, _e519)));
            let _e524 = pass_;
            let _e525 = clear;
            clear = (_e525 * _e524);
            continue;
        } else {
            break;
        }
        continuing {
            let _e527 = k_2;
            k_2 = (_e527 + 1i);
        }
    }
    let _e529 = clear;
    cover_1 = (1f - _e529);
    let _e531 = cover_1;
    if (_e531 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e533 = far;
    let _e534 = cover_1;
    let _e539 = unnamed_1.fogData[49i][2u];
    away = ((_e533 / _e534) / _e539);
    let _e541 = away;
    let _e543 = away;
    let _e546 = away;
    seen_2 = (exp(((-6f * _e541) * _e543)) * (1f - smoothstep(0.75f, 1f, _e546)));
    let _e550 = light_1;
    let _e551 = seen_2;
    let _e552 = (_e550 * _e551);
    let _e553 = cover_1;
    let _e554 = seen_2;
    return vec4<f32>(_e552.x, _e552.y, _e552.z, (1f - (_e553 * _e554)));
}

fn cloudPicture_u0028_vf2_u003b(uv_5: ptr<function, vec2<f32>>) -> vec4<f32> {
    var size_1: vec2<f32>;
    var at_8: vec2<f32>;
    var f_4: vec2<f32>;
    var g_3: vec2<f32>;
    var a_5: vec2<f32>;
    var b: vec2<f32>;
    var d_2: vec2<f32>;
    var c_5: vec2<f32>;
    var low: vec2<f32>;
    var high: vec2<f32>;
    var first_3: vec2<f32>;
    var second: vec2<f32>;

    let _e234 = textureDimensions(cloudImageTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e234));
    let _e237 = (*uv_5);
    let _e238 = size_1;
    at_8 = ((_e237 * _e238) - vec2(0.5f));
    let _e242 = at_8;
    f_4 = fract(_e242);
    let _e244 = f_4;
    let _e245 = at_8;
    at_8 = (_e245 - _e244);
    let _e247 = f_4;
    g_3 = (vec2(1f) - _e247);
    let _e250 = g_3;
    let _e251 = g_3;
    let _e253 = g_3;
    a_5 = (((_e250 * _e251) * _e253) / vec2(6f));
    let _e257 = f_4;
    let _e259 = f_4;
    let _e261 = f_4;
    b = (vec2(0.6666667f) - (((_e257 * 0.5f) * _e259) * (vec2(2f) - _e261)));
    let _e267 = f_4;
    let _e268 = f_4;
    let _e270 = f_4;
    d_2 = (((_e267 * _e268) * _e270) / vec2(6f));
    let _e274 = a_5;
    let _e277 = b;
    let _e279 = d_2;
    c_5 = (((vec2(1f) - _e274) - _e277) - _e279);
    let _e281 = a_5;
    let _e282 = b;
    low = (_e281 + _e282);
    let _e284 = c_5;
    let _e285 = d_2;
    high = (_e284 + _e285);
    let _e287 = at_8;
    let _e290 = b;
    let _e291 = low;
    let _e294 = size_1;
    first_3 = (((_e287 - vec2(0.5f)) + (_e290 / _e291)) / _e294);
    let _e296 = at_8;
    let _e299 = d_2;
    let _e300 = high;
    let _e303 = size_1;
    second = (((_e296 + vec2(1.5f)) + (_e299 / _e300)) / _e303);
    let _e306 = low[1u];
    let _e308 = low[0u];
    let _e309 = first_3;
    let _e310 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e309, 0f);
    let _e313 = high[0u];
    let _e315 = second[0u];
    let _e317 = first_3[1u];
    let _e319 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e315, _e317), 0f);
    let _e324 = high[1u];
    let _e326 = low[0u];
    let _e328 = first_3[0u];
    let _e330 = second[1u];
    let _e332 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e328, _e330), 0f);
    let _e335 = high[0u];
    let _e336 = second;
    let _e337 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e336, 0f);
    return ((((_e310 * _e308) + (_e319 * _e313)) * _e306) + (((_e332 * _e326) + (_e337 * _e335)) * _e324));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_21: vec2<f32>;
    var a_6: f32;
    var b_1: f32;

    let _e231 = unnamed_1.fogData[6i][0u];
    let _e233 = (*eye_2)[1u];
    low_1 = (_e231 - _e233);
    let _e235 = low_1;
    let _e239 = unnamed_1.fogData[6i][1u];
    high_1 = (_e235 + _e239);
    let _e242 = (*ray_6)[1u];
    if (abs(_e242) < 0.00001f) {
        let _e245 = low_1;
        let _e247 = high_1;
        if ((_e245 < 0f) && (_e247 > 0f)) {
            let _e253 = unnamed_1.fogData[49i][2u];
            local_21 = vec2<f32>(0f, _e253);
        } else {
            local_21 = vec2<f32>(0f, 0f);
        }
        let _e255 = local_21;
        return _e255;
    }
    let _e256 = low_1;
    let _e258 = (*ray_6)[1u];
    a_6 = (_e256 / _e258);
    let _e260 = high_1;
    let _e262 = (*ray_6)[1u];
    b_1 = (_e260 / _e262);
    let _e264 = a_6;
    let _e265 = b_1;
    let _e268 = a_6;
    let _e269 = b_1;
    let _e274 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e264, _e265), 0f), min(max(_e268, _e269), _e274));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_101: vec2<f32>;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;
    var param_104: vec2<f32>;

    let _e228 = (*p_13);
    q_5 = floor(_e228);
    let _e230 = (*p_13);
    f_5 = fract(_e230);
    let _e232 = f_5;
    let _e233 = f_5;
    let _e235 = f_5;
    f_5 = ((_e232 * _e233) * (vec2(3f) - (_e235 * 2f)));
    let _e240 = q_5;
    param_101 = _e240;
    let _e241 = hash21_u0028_vf2_u003b((&param_101));
    let _e242 = q_5;
    param_102 = (_e242 + vec2<f32>(1f, 0f));
    let _e244 = hash21_u0028_vf2_u003b((&param_102));
    let _e246 = f_5[0u];
    let _e248 = q_5;
    param_103 = (_e248 + vec2<f32>(0f, 1f));
    let _e250 = hash21_u0028_vf2_u003b((&param_103));
    let _e251 = q_5;
    param_104 = (_e251 + vec2<f32>(1f, 1f));
    let _e253 = hash21_u0028_vf2_u003b((&param_104));
    let _e255 = f_5[0u];
    let _e258 = f_5[1u];
    return mix(mix(_e241, _e244, _e246), mix(_e250, _e253, _e255), _e258);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e223 = (*v);
    let _e224 = (*q_6);
    let _e226 = (*q_6);
    let _e228 = (*v);
    let _e231 = (*q_6)[3u];
    let _e232 = (*v);
    return (_e223 + (cross(_e224.xyz, (cross(_e226.xyz, _e228) + (_e232 * _e231))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_1: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_22: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_105: vec4<f32>;
    var param_106: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;

    let _e238 = (*v_1);
    let _e244 = unnamed_1.fogData[((8i + (5i * _e238)) + 0i)];
    sphere = _e244;
    let _e245 = (*v_1);
    let _e251 = unnamed_1.fogData[((8i + (5i * _e245)) + 2i)];
    motion = _e251;
    let _e252 = (*v_1);
    let _e258 = unnamed_1.fogData[((8i + (5i * _e252)) + 4i)];
    box = _e258;
    let _e259 = (*p_14);
    let _e260 = sphere;
    local_22 = (_e259 - _e260.xyz);
    let _e263 = local_22;
    let _e264 = local_22;
    let _e267 = sphere[3u];
    let _e269 = sphere[3u];
    r2_1 = (dot(_e263, _e264) / (_e267 * _e269));
    let _e272 = (*v_1);
    let _e279 = unnamed_1.fogData[((8i + (5i * _e272)) + 1i)][3u];
    density_2 = _e279;
    let _e280 = r2_1;
    let _e282 = density_2;
    if ((_e280 >= 1f) || (_e282 <= 0f)) {
        return 0f;
    }
    let _e286 = box[0u];
    if (_e286 > 0f) {
        let _e288 = box;
        let _e290 = (*v_1);
        let _e296 = unnamed_1.fogData[((8i + (5i * _e290)) + 3i)];
        param_105 = _e296;
        let _e297 = local_22;
        param_106 = _e297;
        let _e298 = turn_u0028_vf4_u003b_vf3_u003b((&param_105), (&param_106));
        inside_4 = (_e288.xyz - abs(_e298));
        let _e301 = inside_4;
        if any((_e301 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e304 = box;
        let _e307 = box[3u];
        let _e312 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e304.xyz, vec3(_e307)), vec3(0.000001f)), _e312);
        let _e315 = edge_2[0u];
        let _e317 = edge_2[1u];
        let _e320 = edge_2[2u];
        let _e322 = density_2;
        density_2 = (_e322 * ((_e315 * _e317) * _e320));
    } else {
        let _e324 = r2_1;
        let _e326 = r2_1;
        let _e329 = density_2;
        density_2 = (_e329 * ((1f - _e324) * (1f - _e326)));
    }
    let _e332 = motion[3u];
    if (_e332 > 0f) {
        let _e334 = local_22;
        let _e335 = motion;
        let _e337 = (*time_2);
        let _e341 = sphere[3u];
        w = ((_e334 - (_e335.xyz * _e337)) * (3f / _e341));
        let _e344 = w;
        param_107 = (_e344.xz + vec2(1.7f));
        let _e348 = noise2_u0028_vf2_u003b((&param_107));
        let _e349 = w;
        param_108 = ((_e349.xy * 1.3f) + vec2(4.1f));
        let _e354 = noise2_u0028_vf2_u003b((&param_108));
        billow = (0.5f * (_e348 + _e354));
        let _e357 = billow;
        let _e361 = motion[3u];
        let _e363 = density_2;
        density_2 = (_e363 * mix(1f, (0.3f + (1.4f * _e357)), _e361));
    }
    let _e365 = density_2;
    return _e365;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_2: vec3<f32>;
    var from_: vec3<f32>;
    var param_109: vec4<f32>;
    var param_110: vec3<f32>;
    var along_1: vec3<f32>;
    var param_111: vec4<f32>;
    var param_112: vec3<f32>;
    var a_7: vec3<f32>;
    var b_2: vec3<f32>;
    var near: vec3<f32>;
    var far_1: vec3<f32>;

    let _e236 = (*v_2);
    let _e242 = unnamed_1.fogData[((8i + (5i * _e236)) + 4i)];
    size_2 = _e242.xyz;
    let _e244 = (*v_2);
    let _e248 = (*eye_3);
    let _e249 = (*v_2);
    let _e255 = unnamed_1.fogData[((8i + (5i * _e249)) + 0i)];
    let _e260 = unnamed_1.fogData[((8i + (5i * _e244)) + 3i)];
    param_109 = _e260;
    param_110 = (_e248 - _e255.xyz);
    let _e261 = turn_u0028_vf4_u003b_vf3_u003b((&param_109), (&param_110));
    from_ = _e261;
    let _e262 = (*v_2);
    let _e268 = unnamed_1.fogData[((8i + (5i * _e262)) + 3i)];
    param_111 = _e268;
    let _e269 = (*ray_7);
    param_112 = _e269;
    let _e270 = turn_u0028_vf4_u003b_vf3_u003b((&param_111), (&param_112));
    along_1 = _e270;
    let _e271 = along_1;
    let _e272 = along_1;
    along_1 = select(_e271, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e272) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e276 = size_2;
    let _e278 = from_;
    let _e280 = along_1;
    a_7 = ((-(_e276) - _e278) / _e280);
    let _e282 = size_2;
    let _e283 = from_;
    let _e285 = along_1;
    b_2 = ((_e282 - _e283) / _e285);
    let _e287 = a_7;
    let _e288 = b_2;
    near = min(_e287, _e288);
    let _e290 = a_7;
    let _e291 = b_2;
    far_1 = max(_e290, _e291);
    let _e294 = near[0u];
    let _e296 = near[1u];
    let _e299 = near[2u];
    let _e303 = far_1[0u];
    let _e305 = far_1[1u];
    let _e308 = far_1[2u];
    let _e309 = (*limit_1);
    return vec2<f32>(max(max(_e294, _e296), max(_e299, 0f)), min(min(_e303, _e305), min(_e308, _e309)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_3: i32;
    var part_1: vec2<f32>;
    var param_113: i32;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: f32;

    let _e232 = (*limit_2);
    span_1 = vec2<f32>(_e232, 0f);
    v_3 = 0i;
    loop {
        let _e234 = v_3;
        if (_e234 < 8i) {
            let _e236 = v_3;
            let _e237 = (*volumes);
            if (_e236 >= _e237) {
                break;
            }
            let _e239 = v_3;
            let _e246 = unnamed_1.fogData[((8i + (5i * _e239)) + 4i)][0u];
            if (_e246 <= 0f) {
                continue;
            }
            let _e248 = v_3;
            param_113 = _e248;
            let _e249 = (*eye_4);
            param_114 = _e249;
            let _e250 = (*ray_8);
            param_115 = _e250;
            let _e251 = (*limit_2);
            param_116 = _e251;
            let _e252 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_113), (&param_114), (&param_115), (&param_116));
            part_1 = _e252;
            let _e254 = part_1[1u];
            let _e256 = part_1[0u];
            if (_e254 > _e256) {
                let _e259 = span_1[0u];
                let _e261 = part_1[0u];
                let _e264 = span_1[1u];
                let _e266 = part_1[1u];
                span_1 = vec2<f32>(min(_e259, _e261), max(_e264, _e266));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e269 = v_3;
            v_3 = (_e269 + 1i);
        }
    }
    let _e271 = span_1;
    return _e271;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_1: f32;
    var rise: f32;
    var to: f32;
    var a_8: f32;
    var local_23: f32;
    var b_3: f32;
    var local_24: f32;

    let _e235 = unnamed_1.fogData[3i][1u];
    k_3 = _e235;
    let _e237 = (*eye_5)[1u];
    let _e241 = unnamed_1.fogData[3i][0u];
    from_1 = (_e237 - _e241);
    let _e244 = (*ray_9)[1u];
    let _e245 = (*t_3);
    rise = (_e244 * _e245);
    let _e247 = from_1;
    let _e248 = rise;
    to = (_e247 + _e248);
    let _e250 = rise;
    let _e252 = k_3;
    if ((abs(_e250) * _e252) < 0.01f) {
        let _e258 = unnamed_1.fogData[2i][3u];
        let _e259 = k_3;
        let _e261 = from_1;
        let _e262 = rise;
        let _e269 = (*t_3);
        return ((_e258 * exp((-(_e259) * max((_e261 + (0.5f * _e262)), 0f)))) * _e269);
    }
    let _e271 = from_1;
    if (_e271 > 0f) {
        let _e273 = k_3;
        let _e275 = from_1;
        let _e279 = k_3;
        local_23 = ((1f - exp((-(_e273) * _e275))) / _e279);
    } else {
        let _e281 = from_1;
        local_23 = _e281;
    }
    let _e282 = local_23;
    a_8 = _e282;
    let _e283 = to;
    if (_e283 > 0f) {
        let _e285 = k_3;
        let _e287 = to;
        let _e291 = k_3;
        local_24 = ((1f - exp((-(_e285) * _e287))) / _e291);
    } else {
        let _e293 = to;
        local_24 = _e293;
    }
    let _e294 = local_24;
    b_3 = _e294;
    let _e298 = unnamed_1.fogData[2i][3u];
    let _e299 = b_3;
    let _e300 = a_8;
    let _e304 = (*ray_9)[1u];
    return ((_e298 * (_e299 - _e300)) / _e304);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_2: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_2: f32;
    var start: f32;
    var c2_: f32;
    var a_9: f32;
    var b_4: f32;
    var c_6: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_25: vec2<f32>;
    var local_26: vec2<f32>;

    let _e239 = (*axis);
    let _e240 = (*ray_10);
    along_2 = dot(_e239, _e240);
    let _e242 = (*axis);
    let _e243 = (*from_2);
    start = dot(_e242, _e243);
    let _e245 = (*cosine);
    let _e246 = (*cosine);
    c2_ = (_e245 * _e246);
    let _e248 = along_2;
    let _e249 = along_2;
    let _e251 = c2_;
    a_9 = ((_e248 * _e249) - _e251);
    let _e253 = along_2;
    let _e254 = start;
    let _e256 = c2_;
    let _e257 = (*ray_10);
    let _e258 = (*from_2);
    b_4 = ((_e253 * _e254) - (_e256 * dot(_e257, _e258)));
    let _e262 = start;
    let _e263 = start;
    let _e265 = c2_;
    let _e266 = (*from_2);
    let _e267 = (*from_2);
    c_6 = ((_e262 * _e263) - (_e265 * dot(_e266, _e267)));
    let _e271 = a_9;
    if (abs(_e271) < 0.00001f) {
        let _e274 = a_9;
        a_9 = select(0.00001f, -0.00001f, (_e274 < 0f));
    }
    let _e277 = b_4;
    let _e278 = b_4;
    let _e280 = a_9;
    let _e281 = c_6;
    root = ((_e277 * _e278) - (_e280 * _e281));
    let _e284 = root;
    if (_e284 <= 0f) {
        let _e286 = a_9;
        let _e288 = (*span_2);
        return select(_e288, vec2<f32>(1f, 0f), vec2((_e286 < 0f)));
    }
    let _e291 = root;
    root = sqrt(_e291);
    let _e293 = b_4;
    let _e295 = root;
    let _e297 = a_9;
    first_4 = ((-(_e293) - _e295) / _e297);
    let _e299 = b_4;
    let _e301 = root;
    let _e303 = a_9;
    second_1 = ((-(_e299) + _e301) / _e303);
    let _e305 = first_4;
    let _e306 = second_1;
    lo_1 = min(_e305, _e306);
    let _e308 = first_4;
    let _e309 = second_1;
    hi_1 = max(_e308, _e309);
    let _e311 = a_9;
    if (_e311 < 0f) {
        let _e313 = start;
        let _e314 = along_2;
        let _e316 = lo_1;
        let _e317 = hi_1;
        if ((_e313 + ((_e314 * 0.5f) * (_e316 + _e317))) > 0f) {
            let _e323 = (*span_2)[0u];
            let _e324 = lo_1;
            let _e327 = (*span_2)[1u];
            let _e328 = hi_1;
            local_25 = vec2<f32>(max(_e323, _e324), min(_e327, _e328));
        } else {
            local_25 = vec2<f32>(1f, 0f);
        }
        let _e331 = local_25;
        return _e331;
    }
    let _e332 = along_2;
    if (_e332 > 0f) {
        let _e335 = (*span_2)[0u];
        let _e336 = hi_1;
        let _e339 = (*span_2)[1u];
        local_26 = vec2<f32>(max(_e335, _e336), _e339);
    } else {
        let _e342 = (*span_2)[0u];
        let _e344 = (*span_2)[1u];
        let _e345 = lo_1;
        local_26 = vec2<f32>(_e342, min(_e344, _e345));
    }
    let _e348 = local_26;
    return _e348;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_1: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_2: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_4: f32;
    var k_4: f32;
    var low_2: f32;
    var below: f32;
    var local_27: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_28: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_117: i32;
    var entry_1: vec2<f32>;
    var local_29: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_6: i32;
    var local_30: i32;
    var param_118: i32;
    var source_1: vec4<f32>;
    var param_119: i32;
    var from_3: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_31: i32;
    var settings_1: vec4<f32>;
    var param_120: i32;
    var intensity_1: vec4<f32>;
    var param_121: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var own: f32;
    var local_32: f32;
    var param_122: i32;
    var param_123: i32;
    var param_124: vec2<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: f32;
    var h_3: f32;
    var a_10: f32;
    var b_5: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var last: i32;
    var local_33: i32;
    var n_4: i32;
    var side_3: f32;
    var local_34: f32;
    var local_35: f32;
    var local_36: f32;
    var local_37: f32;
    var x_2: f32;
    var t_4: f32;
    var d2_2: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var p_15: vec3<f32>;
    var light_2: f32;
    var angle_2: f32;
    var local_38: f32;
    var high_2: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_39: f32;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: f32;
    var local_40: f32;
    var open: bool;
    var local_41: f32;
    var param_132: vec3<f32>;
    var param_133: i32;
    var local_42: f32;
    var param_134: vec3<f32>;
    var param_135: i32;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_43: f32;
    var local_44: f32;
    var after: f32;
    var local_45: f32;
    var thicker: f32;
    var param_136: f32;
    var param_137: f32;
    var indexable: array<f32, 5>;
    var param_138: i32;
    var param_139: f32;
    var param_140: f32;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var phi_3579_: bool;
    var phi_4132_: bool;

    let _e340 = unnamed.localLights[1i];
    grid_1 = _e340;
    let _e343 = unnamed.localLights[2i];
    slices_1 = _e343;
    let _e347 = unnamed_1.fogData[3i][2u];
    g_4 = _e347;
    let _e351 = unnamed_1.fogData[3i][1u];
    k_4 = _e351;
    let _e353 = (*eye_6)[1u];
    let _e357 = unnamed_1.fogData[3i][0u];
    low_2 = (_e353 - _e357);
    let _e359 = low_2;
    if (_e359 > 0f) {
        let _e361 = k_4;
        let _e363 = low_2;
        let _e367 = k_4;
        local_27 = ((1f - exp((-(_e361) * _e363))) / _e367);
    } else {
        let _e369 = low_2;
        local_27 = _e369;
    }
    let _e370 = local_27;
    below = _e370;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e374 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e374) / 2i)), 8i, 40i);
    let _e382 = unnamed.localLights[0i][0u];
    few = (_e382 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e384 = slice_1;
        let _e385 = few;
        if _e385 {
            local_28 = 1i;
        } else {
            let _e387 = grid_1[2u];
            local_28 = i32(_e387);
        }
        let _e389 = local_28;
        if (_e384 < _e389) {
            first_5 = 0i;
            let _e394 = unnamed.localLights[0i][0u];
            count_3 = i32(_e394);
            let _e396 = few;
            if !(_e396) {
                let _e398 = slice_1;
                let _e399 = (_e398 > 0i);
                phi_3579_ = _e399;
                if _e399 {
                    let _e401 = slices_1[0u];
                    let _e402 = slice_1;
                    let _e405 = slices_1[1u];
                    let _e409 = (*limit_3);
                    phi_3579_ = ((_e401 * exp((f32(_e402) / _e405))) > _e409);
                }
                let _e412 = phi_3579_;
                if _e412 {
                    break;
                }
                let _e413 = slice_1;
                let _e415 = grid_1[1u];
                let _e419 = (*tile_3)[1u];
                let _e422 = grid_1[0u];
                let _e426 = (*tile_3)[0u];
                cluster_1 = ((((_e413 * i32(_e415)) + _e419) * i32(_e422)) + _e426);
                let _e429 = grid_1[3u];
                let _e431 = cluster_1;
                param_117 = (i32(_e429) + (_e431 / 2i));
                let _e434 = lightTexel_u0028_i1_u003b((&param_117));
                ranges_1 = _e434;
                let _e435 = cluster_1;
                if ((_e435 & 1i) == 0i) {
                    let _e438 = ranges_1;
                    local_29 = _e438.xy;
                } else {
                    let _e440 = ranges_1;
                    local_29 = _e440.zw;
                }
                let _e442 = local_29;
                entry_1 = _e442;
                let _e444 = entry_1[0u];
                first_5 = i32(_e444);
                let _e447 = entry_1[1u];
                count_3 = i32(_e447);
            }
            m = 0i;
            loop {
                let _e449 = m;
                let _e450 = count_3;
                if (_e449 < _e450) {
                    let _e452 = first_5;
                    let _e453 = m;
                    item_1 = (_e452 + _e453);
                    let _e455 = few;
                    if _e455 {
                        let _e456 = item_1;
                        local_30 = _e456;
                    } else {
                        let _e458 = slices_1[2u];
                        let _e460 = item_1;
                        param_118 = (i32(_e458) + (_e460 / 4i));
                        let _e463 = lightTexel_u0028_i1_u003b((&param_118));
                        let _e464 = item_1;
                        let _e465 = (_e464 & 3i);
                        local_30 = i32(select(select(select(_e463[0i], _e463[1i], (1i == _e465)), _e463[2i], (2i == _e465)), _e463[3i], (3i == _e465)));
                    }
                    let _e481 = local_30;
                    i_6 = _e481;
                    let _e482 = i_6;
                    param_119 = (4i * _e482);
                    let _e484 = lightTexel_u0028_i1_u003b((&param_119));
                    source_1 = _e484;
                    let _e485 = (*eye_6);
                    let _e486 = source_1;
                    from_3 = (_e485 - _e486.xyz);
                    let _e489 = from_3;
                    let _e490 = (*ray_11);
                    middle = -(dot(_e489, _e490));
                    let _e494 = source_1[3u];
                    let _e496 = source_1[3u];
                    r2_2 = (_e494 * _e496);
                    let _e498 = from_3;
                    let _e499 = from_3;
                    let _e501 = middle;
                    let _e502 = middle;
                    near2_ = max((dot(_e498, _e499) - (_e501 * _e502)), 0f);
                    let _e506 = near2_;
                    let _e507 = r2_2;
                    if (_e506 >= _e507) {
                        continue;
                    }
                    let _e509 = r2_2;
                    let _e510 = near2_;
                    reach_1 = sqrt((_e509 - _e510));
                    let _e513 = middle;
                    let _e514 = reach_1;
                    let _e517 = middle;
                    let _e518 = reach_1;
                    let _e520 = (*limit_3);
                    span_3 = vec2<f32>(max((_e513 - _e514), 0f), min((_e517 + _e518), _e520));
                    let _e524 = span_3[1u];
                    let _e526 = span_3[0u];
                    if (_e524 <= _e526) {
                        continue;
                    }
                    let _e528 = few;
                    if !(_e528) {
                        let _e531 = span_3[0u];
                        let _e533 = span_3[1u];
                        enter = mix(_e531, _e533, 0.001f);
                        let _e535 = enter;
                        let _e537 = slices_1[0u];
                        if (_e535 <= _e537) {
                            local_31 = 0i;
                        } else {
                            let _e539 = enter;
                            let _e541 = slices_1[0u];
                            let _e545 = slices_1[1u];
                            local_31 = i32(floor((log((_e539 / _e541)) * _e545)));
                        }
                        let _e549 = local_31;
                        home = _e549;
                        let _e550 = home;
                        let _e551 = slice_1;
                        if (_e550 != _e551) {
                            continue;
                        }
                    }
                    let _e553 = i_6;
                    param_120 = ((4i * _e553) + 3i);
                    let _e556 = lightTexel_u0028_i1_u003b((&param_120));
                    settings_1 = _e556;
                    let _e557 = i_6;
                    param_121 = ((4i * _e557) + 1i);
                    let _e560 = lightTexel_u0028_i1_u003b((&param_121));
                    intensity_1 = _e560;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e562 = settings_1[2u];
                    if (_e562 <= 0f) {
                        continue;
                    }
                    let _e565 = intensity_1[3u];
                    spot = (_e565 > 0.5f);
                    let _e568 = intensity_1[3u];
                    if (abs((_e568 - 0.5f)) > 1f) {
                        let _e573 = grid_1[3u];
                        let _e575 = i_6;
                        let _e579 = unnamed.localLights[0i][0u];
                        param_122 = (i32(_e573) + (3i * (_e575 - i32(_e579))));
                        let _e584 = lightTexel_u0028_i1_u003b((&param_122));
                        local_32 = _e584.y;
                    } else {
                        local_32 = 0f;
                    }
                    let _e586 = local_32;
                    own = _e586;
                    let _e587 = spot;
                    if _e587 {
                        let _e588 = i_6;
                        param_123 = ((4i * _e588) + 2i);
                        let _e591 = lightTexel_u0028_i1_u003b((&param_123));
                        cone_1 = _e591;
                        let _e593 = cone_1[3u];
                        if (_e593 > 0f) {
                            let _e595 = span_3;
                            param_124 = _e595;
                            let _e596 = from_3;
                            param_125 = _e596;
                            let _e597 = (*ray_11);
                            param_126 = _e597;
                            let _e598 = cone_1;
                            param_127 = _e598.xyz;
                            let _e601 = cone_1[3u];
                            param_128 = _e601;
                            let _e602 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_124), (&param_125), (&param_126), (&param_127), (&param_128));
                            span_3 = _e602;
                        }
                        let _e604 = span_3[1u];
                        let _e606 = span_3[0u];
                        if (_e604 <= _e606) {
                            continue;
                        }
                    }
                    let _e608 = near2_;
                    h_3 = max(sqrt(_e608), 0.1f);
                    let _e612 = span_3[0u];
                    let _e613 = middle;
                    let _e615 = h_3;
                    a_10 = atan(((_e612 - _e613) / _e615));
                    let _e619 = span_3[1u];
                    let _e620 = middle;
                    let _e622 = h_3;
                    b_5 = atan(((_e619 - _e620) / _e622));
                    let _e625 = a_10;
                    let _e626 = b_5;
                    center_1 = tan((0.5f * (_e625 + _e626)));
                    let _e630 = b_5;
                    let _e631 = a_10;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e630 - _e631))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e637 = settings_1[1u];
                    if (_e637 > 0.5f) {
                        let _e639 = taps;
                        local_33 = (5i + _e639);
                    } else {
                        local_33 = 5i;
                    }
                    let _e641 = local_33;
                    last = _e641;
                    n_4 = 0i;
                    loop {
                        let _e642 = n_4;
                        let _e643 = last;
                        if (_e642 < _e643) {
                            let _e645 = n_4;
                            if (_e645 == 2i) {
                                local_34 = 0f;
                            } else {
                                let _e647 = n_4;
                                if (_e647 == 0i) {
                                    let _e650 = sides[1u];
                                    local_35 = -(_e650);
                                } else {
                                    let _e652 = n_4;
                                    if (_e652 == 1i) {
                                        let _e655 = sides[0u];
                                        local_36 = -(_e655);
                                    } else {
                                        let _e657 = n_4;
                                        if (_e657 == 3i) {
                                            let _e660 = sides[0u];
                                            local_37 = _e660;
                                        } else {
                                            let _e662 = sides[1u];
                                            local_37 = _e662;
                                        }
                                        let _e663 = local_37;
                                        local_36 = _e663;
                                    }
                                    let _e664 = local_36;
                                    local_35 = _e664;
                                }
                                let _e665 = local_35;
                                local_34 = _e665;
                            }
                            let _e666 = local_34;
                            side_3 = _e666;
                            let _e667 = n_4;
                            if (_e667 >= 5i) {
                                let _e669 = b_5;
                                let _e670 = a_10;
                                let _e672 = n_4;
                                let _e675 = (*offset_1);
                                let _e677 = taps;
                                side_3 = tan(((_e669 - _e670) * (((f32((_e672 - 5i)) + _e675) / f32(_e677)) - 0.5f)));
                            }
                            let _e683 = h_3;
                            let _e684 = center_1;
                            let _e685 = side_3;
                            let _e688 = center_1;
                            let _e689 = side_3;
                            x_2 = ((_e683 * (_e684 + _e685)) / (1f - (_e688 * _e689)));
                            let _e693 = middle;
                            let _e694 = x_2;
                            t_4 = (_e693 + _e694);
                            let _e696 = near2_;
                            let _e697 = x_2;
                            let _e698 = x_2;
                            d2_2 = max((_e696 + (_e697 * _e698)), 0.00000001f);
                            let _e702 = d2_2;
                            let _e703 = r2_2;
                            ratio_2 = min((_e702 / _e703), 1f);
                            let _e706 = x_2;
                            let _e708 = d2_2;
                            cosine_1 = (-(_e706) * inverseSqrt(_e708));
                            let _e711 = (*eye_6);
                            let _e712 = (*ray_11);
                            let _e713 = t_4;
                            p_15 = (_e711 + (_e712 * _e713));
                            let _e716 = ratio_2;
                            let _e717 = ratio_2;
                            let _e720 = ratio_2;
                            let _e721 = ratio_2;
                            let _e725 = h_3;
                            let _e726 = h_3;
                            let _e728 = x_2;
                            let _e729 = x_2;
                            let _e733 = h_3;
                            let _e734 = d2_2;
                            light_2 = ((((1f - (_e716 * _e717)) * (1f - (_e720 * _e721))) * ((_e725 * _e726) + (_e728 * _e729))) / (_e733 * max(_e734, 0.01f)));
                            let _e738 = own;
                            if (_e738 != 0f) {
                                let _e740 = d2_2;
                                let _e742 = own;
                                let _e744 = light_2;
                                light_2 = (_e744 * pow(max(_e740, 0.0001f), _e742));
                            }
                            let _e746 = spot;
                            if _e746 {
                                let _e747 = cone_1;
                                let _e749 = p_15;
                                let _e750 = source_1;
                                let _e754 = d2_2;
                                angle_2 = (dot(_e747.xyz, (_e749 - _e750.xyz)) * inverseSqrt(_e754));
                                let _e758 = settings_1[0u];
                                let _e760 = cone_1[3u];
                                if (_e758 > _e760) {
                                    let _e763 = cone_1[3u];
                                    let _e765 = settings_1[0u];
                                    let _e766 = angle_2;
                                    local_38 = smoothstep(_e763, _e765, _e766);
                                } else {
                                    let _e769 = cone_1[3u];
                                    let _e770 = angle_2;
                                    local_38 = step(_e769, _e770);
                                }
                                let _e772 = local_38;
                                let _e773 = light_2;
                                light_2 = (_e773 * _e772);
                            }
                            let _e776 = p_15[1u];
                            let _e780 = unnamed_1.fogData[3i][0u];
                            high_2 = (_e776 - _e780);
                            let _e782 = k_4;
                            let _e784 = high_2;
                            thin = exp((-(_e782) * max(_e784, 0f)));
                            let _e791 = unnamed_1.fogData[2i][3u];
                            let _e792 = thin;
                            fog = (_e791 * _e792);
                            let _e794 = high_2;
                            let _e795 = low_2;
                            let _e798 = k_4;
                            if ((abs((_e794 - _e795)) * _e798) < 0.01f) {
                                let _e801 = (*eye_6);
                                param_129 = _e801;
                                let _e802 = (*ray_11);
                                param_130 = _e802;
                                let _e803 = t_4;
                                param_131 = _e803;
                                let _e804 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_129), (&param_130), (&param_131));
                                local_39 = _e804;
                            } else {
                                let _e808 = unnamed_1.fogData[2i][3u];
                                let _e809 = high_2;
                                if (_e809 > 0f) {
                                    let _e811 = thin;
                                    let _e813 = k_4;
                                    local_40 = ((1f - _e811) / _e813);
                                } else {
                                    let _e815 = high_2;
                                    local_40 = _e815;
                                }
                                let _e816 = local_40;
                                let _e817 = below;
                                let _e821 = (*ray_11)[1u];
                                local_39 = ((_e808 * (_e816 - _e817)) / _e821);
                            }
                            let _e823 = local_39;
                            depth_3 = _e823;
                            let _e824 = t_4;
                            let _e826 = (*cover_2)[0u];
                            let _e827 = (_e824 < _e826);
                            phi_4132_ = _e827;
                            if !(_e827) {
                                let _e829 = t_4;
                                let _e831 = (*cover_2)[1u];
                                phi_4132_ = (_e829 > _e831);
                            }
                            let _e834 = phi_4132_;
                            open = _e834;
                            let _e835 = (*rainHaze);
                            if (_e835 > 0f) {
                                let _e837 = open;
                                if _e837 {
                                    let _e838 = (*rainHaze);
                                    local_41 = _e838;
                                } else {
                                    let _e839 = (*rainHaze);
                                    let _e840 = p_15;
                                    param_132 = _e840;
                                    param_133 = 0i;
                                    let _e841 = airCover_u0028_vf3_u003b_i1_u003b((&param_132), (&param_133));
                                    local_41 = (_e839 * (1f - _e841));
                                }
                                let _e844 = local_41;
                                let _e845 = fog;
                                fog = (_e845 + _e844);
                            }
                            let _e847 = (*snowHaze);
                            if (_e847 > 0f) {
                                let _e849 = open;
                                if _e849 {
                                    let _e850 = (*snowHaze);
                                    local_42 = _e850;
                                } else {
                                    let _e851 = (*snowHaze);
                                    let _e852 = p_15;
                                    param_134 = _e852;
                                    param_135 = 1i;
                                    let _e853 = airCover_u0028_vf3_u003b_i1_u003b((&param_134), (&param_135));
                                    local_42 = (_e851 * (1f - _e853));
                                }
                                let _e856 = local_42;
                                let _e857 = fog;
                                fog = (_e857 + _e856);
                            }
                            let _e859 = t_4;
                            let _e861 = (*limit_3);
                            eighth = clamp(((8f * _e859) / _e861), 0f, 7.999f);
                            let _e864 = eighth;
                            part_2 = i32(_e864);
                            let _e866 = part_2;
                            if (_e866 == 0i) {
                                local_43 = 0f;
                            } else {
                                let _e868 = part_2;
                                if (_e868 <= 4i) {
                                    let _e870 = part_2;
                                    let _e873 = (*early)[(_e870 - 1i)];
                                    local_44 = _e873;
                                } else {
                                    let _e874 = part_2;
                                    let _e877 = (*late)[(_e874 - 5i)];
                                    local_44 = _e877;
                                }
                                let _e878 = local_44;
                                local_43 = _e878;
                            }
                            let _e879 = local_43;
                            before_1 = _e879;
                            let _e880 = part_2;
                            if (_e880 < 4i) {
                                let _e882 = part_2;
                                let _e884 = (*early)[_e882];
                                local_45 = _e884;
                            } else {
                                let _e885 = part_2;
                                let _e888 = (*late)[(_e885 - 4i)];
                                local_45 = _e888;
                            }
                            let _e889 = local_45;
                            after = _e889;
                            let _e890 = before_1;
                            let _e891 = after;
                            let _e892 = eighth;
                            thicker = mix(_e890, _e891, fract(_e892));
                            let _e895 = fog;
                            let _e896 = depth_3;
                            let _e898 = thicker;
                            let _e902 = g_4;
                            param_136 = _e902;
                            let _e903 = cosine_1;
                            param_137 = _e903;
                            let _e904 = phase_u0028_f1_u003b_f1_u003b((&param_136), (&param_137));
                            let _e906 = light_2;
                            light_2 = (_e906 * ((_e895 * exp((-(_e896) - _e898))) * _e904));
                            let _e908 = n_4;
                            if (_e908 < 5i) {
                                let _e910 = n_4;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e912 = indexable[_e910];
                                let _e913 = light_2;
                                let _e915 = total;
                                total = (_e915 + (_e912 * _e913));
                            } else {
                                let _e917 = light_2;
                                if (_e917 > 0f) {
                                    let _e919 = light_2;
                                    let _e920 = whole;
                                    whole = (_e920 + _e919);
                                    let _e922 = light_2;
                                    let _e923 = i_6;
                                    param_138 = _e923;
                                    let _e925 = settings_1[1u];
                                    param_139 = _e925;
                                    let _e927 = intensity_1[3u];
                                    param_140 = _e927;
                                    let _e928 = source_1;
                                    param_141 = _e928.xyz;
                                    let _e930 = p_15;
                                    param_142 = _e930;
                                    let _e931 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
                                    let _e933 = lit_3;
                                    lit_3 = (_e933 + (_e922 * _e931));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e935 = n_4;
                            n_4 = (_e935 + 1i);
                        }
                    }
                    let _e937 = whole;
                    if (_e937 > 0f) {
                        let _e939 = lit_3;
                        let _e940 = whole;
                        let _e942 = total;
                        total = (_e942 * (_e939 / _e940));
                    }
                    let _e944 = intensity_1;
                    let _e947 = settings_1[2u];
                    let _e949 = total;
                    let _e952 = b_5;
                    let _e953 = a_10;
                    let _e956 = sum_2;
                    sum_2 = (_e956 + ((((_e944.xyz * _e947) * _e949) * 0.5f) * (_e952 - _e953)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e958 = m;
                    m = (_e958 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e960 = slice_1;
            slice_1 = (_e960 + 1i);
        }
    }
    let _e965 = unnamed_1.fogData[4i][1u];
    let _e968 = unnamed_1.fogData[2i];
    let _e971 = sum_2;
    return ((_e968.xyz * _e965) * _e971);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_4: i32;
    var slant_1: vec2<f32>;
    var span_4: vec2<f32>;
    var i_7: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_4: f32;
    var edge_3: f32;
    var wider: f32;
    var q_7: vec2<f32>;
    var turn: vec2<f32>;
    var at_9: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_46: vec2<f32>;
    var k_5: i32;
    var local_47: vec2<f32>;

    let _e244 = unnamed.rainMap[2i][2u];
    let _e248 = unnamed.rainMap[2i][3u];
    if ((_e244 + _e248) > 0.5f) {
        let _e251 = (*limit_4);
        return vec2<f32>(0f, _e251);
    }
    let _e256 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e256);
    let _e260 = unnamed.weatherData[2i];
    let _e265 = unnamed.weatherData[3i][3u];
    slant_1 = (_e260.xy / vec2(max(_e265, 0.001f)));
    let _e269 = (*limit_4);
    span_4 = vec2<f32>(_e269, 0f);
    i_7 = 0i;
    loop {
        let _e271 = i_7;
        if (_e271 < 8i) {
            let _e273 = i_7;
            let _e274 = count_4;
            if (_e273 >= _e274) {
                break;
            }
            let _e276 = i_7;
            let _e281 = unnamed.weatherData[(4i + (2i * _e276))];
            lo_2 = _e281.xyz;
            let _e283 = i_7;
            let _e288 = unnamed.weatherData[(5i + (2i * _e283))];
            hi_2 = _e288.xyz;
            let _e291 = lo_2[1u];
            let _e293 = (*eye_7)[1u];
            h_4 = (_e291 - _e293);
            let _e295 = h_4;
            edge_3 = (0.081f + (0.03f * _e295));
            let _e299 = (*ray_12)[1u];
            wider = (-0.03f * _e299);
            let _e301 = (*eye_7);
            let _e303 = slant_1;
            let _e304 = h_4;
            q_7 = (_e301.xz - (_e303 * _e304));
            let _e307 = (*ray_12);
            let _e309 = slant_1;
            let _e311 = (*ray_12)[1u];
            turn = (_e307.xz + (_e309 * _e311));
            let _e314 = q_7;
            let _e315 = lo_2;
            let _e317 = (_e314 - _e315.xz);
            let _e318 = hi_2;
            let _e320 = q_7;
            let _e321 = (_e318.xz - _e320);
            let _e327 = edge_3;
            at_9 = (vec4<f32>(_e317.x, _e317.y, _e321.x, _e321.y) + vec4(_e327));
            let _e330 = turn;
            let _e331 = turn;
            let _e332 = -(_e331);
            let _e338 = wider;
            by = (vec4<f32>(_e330.x, _e330.y, _e332.x, _e332.y) + vec4(_e338));
            let _e341 = (*limit_4);
            part_3 = vec2<f32>(0f, _e341);
            let _e344 = (*ray_12)[1u];
            if (abs(_e344) > 0.000001f) {
                let _e348 = (*ray_12)[1u];
                if (_e348 > 0f) {
                    let _e350 = (*limit_4);
                    let _e351 = h_4;
                    let _e353 = (*ray_12)[1u];
                    local_46 = vec2<f32>(0f, min(_e350, (_e351 / _e353)));
                } else {
                    let _e357 = h_4;
                    let _e359 = (*ray_12)[1u];
                    let _e362 = (*limit_4);
                    local_46 = vec2<f32>(max(0f, (_e357 / _e359)), _e362);
                }
                let _e364 = local_46;
                part_3 = _e364;
            } else {
                let _e365 = h_4;
                if (_e365 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e367 = k_5;
                if (_e367 < 4i) {
                    let _e369 = k_5;
                    let _e371 = by[_e369];
                    if (abs(_e371) > 0.000001f) {
                        let _e374 = k_5;
                        let _e376 = by[_e374];
                        if (_e376 > 0f) {
                            let _e379 = part_3[0u];
                            let _e380 = k_5;
                            let _e382 = at_9[_e380];
                            let _e384 = k_5;
                            let _e386 = by[_e384];
                            let _e390 = part_3[1u];
                            local_47 = vec2<f32>(max(_e379, (-(_e382) / _e386)), _e390);
                        } else {
                            let _e393 = part_3[0u];
                            let _e395 = part_3[1u];
                            let _e396 = k_5;
                            let _e398 = at_9[_e396];
                            let _e400 = k_5;
                            let _e402 = by[_e400];
                            local_47 = vec2<f32>(_e393, min(_e395, (-(_e398) / _e402)));
                        }
                        let _e406 = local_47;
                        part_3 = _e406;
                    } else {
                        let _e407 = k_5;
                        let _e409 = at_9[_e407];
                        if (_e409 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e412 = k_5;
                    k_5 = (_e412 + 1i);
                }
            }
            let _e415 = part_3[1u];
            let _e417 = part_3[0u];
            if (_e415 > _e417) {
                let _e420 = span_4[0u];
                let _e422 = part_3[0u];
                let _e425 = span_4[1u];
                let _e427 = part_3[1u];
                span_4 = vec2<f32>(min(_e420, _e422), max(_e425, _e427));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = i_7;
            i_7 = (_e430 + 1i);
        }
    }
    let _e432 = span_4;
    return _e432;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_2: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_5: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_48: f32;
    var param_143: f32;
    var param_144: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_49: vec2<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: f32;
    var haze: f32;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: f32;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: f32;
    var param_154: f32;
    var param_155: vec2<i32>;
    var param_156: f32;
    var param_157: f32;
    var param_158: vec2<f32>;
    var param_159: vec4<f32>;
    var param_160: vec4<f32>;
    var span_5: vec2<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var param_164: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_50: f32;
    var enter_1: f32;
    var local_51: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_5: f32;
    var dt_1: f32;
    var within: bool;
    var local_52: f32;
    var p_16: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_53: f32;
    var param_165: vec3<f32>;
    var param_166: i32;
    var local_54: f32;
    var param_167: vec3<f32>;
    var param_168: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_4: i32;
    var density_3: f32;
    var param_169: i32;
    var param_170: vec3<f32>;
    var param_171: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_55: f32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec4<f32>;
    var param_177: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: vec2<i32>;
    var param_181: vec3<f32>;
    var param_182: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var param_187: vec2<i32>;
    var param_188: f32;
    var param_189: f32;
    var param_190: vec2<f32>;
    var param_191: vec4<f32>;
    var param_192: vec4<f32>;
    var phi_4345_: bool;
    var phi_4377_: bool;
    var phi_4395_: bool;
    var phi_4407_: bool;
    var phi_4439_: bool;
    var phi_4694_: bool;
    var phi_4855_: bool;

    let _e333 = unnamed_1.fogData[0i][3u];
    time_3 = _e333;
    let _e337 = unnamed_1.fogData[3i][2u];
    g_5 = _e337;
    let _e341 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e341);
    let _e346 = unnamed_1.fogData[6i][1u];
    let _e347 = (_e346 > 0f);
    phi_4345_ = _e347;
    if _e347 {
        let _e351 = unnamed_1.fogData[7i][3u];
        phi_4345_ = (_e351 > 0f);
    }
    let _e354 = phi_4345_;
    clouds_2 = _e354;
    let _e355 = (*l_4);
    let _e356 = (*l_4);
    if (dot(_e355, _e356) > 0f) {
        let _e362 = unnamed_1.fogData[4i][0u];
        local_48 = _e362;
    } else {
        local_48 = 0f;
    }
    let _e363 = local_48;
    let _e365 = (*ray_13);
    let _e366 = (*l_4);
    let _e368 = g_5;
    param_143 = _e368;
    param_144 = dot(_e365, _e366);
    let _e369 = phase_u0028_f1_u003b_f1_u003b((&param_143), (&param_144));
    sunPhase = ((3.1415927f * _e363) * _e369);
    let _e371 = sunPhase;
    let _e372 = (_e371 > 0f);
    phi_4377_ = _e372;
    if _e372 {
        let _e375 = unnamed_1.fogData[48i];
        phi_4377_ = any((_e375.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e380 = phi_4377_;
    sunlit = _e380;
    let _e384 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e384);
    let _e389 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e389);
    let _e394 = unnamed_1.fogData[4i][1u];
    let _e395 = (_e394 > 0f);
    phi_4395_ = _e395;
    if _e395 {
        let _e399 = unnamed.localLights[0i][0u];
        phi_4395_ = (_e399 > 0.5f);
    }
    let _e402 = phi_4395_;
    lamps = _e402;
    let _e403 = lamps;
    phi_4407_ = _e403;
    if _e403 {
        let _e407 = unnamed_1.fogData[2i][3u];
        let _e408 = rainHaze_1;
        let _e410 = snowHaze_1;
        phi_4407_ = (((_e407 + _e408) + _e410) > 0f);
    }
    let _e414 = phi_4407_;
    halos = _e414;
    let _e415 = rainHaze_1;
    let _e416 = snowHaze_1;
    if ((_e415 + _e416) > 0f) {
        let _e419 = (*eye_8);
        param_145 = _e419;
        let _e420 = (*ray_13);
        param_146 = _e420;
        let _e421 = (*limit_5);
        param_147 = _e421;
        let _e422 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_145), (&param_146), (&param_147));
        local_49 = _e422;
    } else {
        let _e423 = (*limit_5);
        local_49 = vec2<f32>(_e423, 0f);
    }
    let _e425 = local_49;
    cover_3 = _e425;
    let _e426 = sunlit;
    let _e428 = volumes_1;
    let _e430 = (!(_e426) && (_e428 == 0i));
    phi_4439_ = _e430;
    if _e430 {
        let _e432 = cover_3[1u];
        let _e434 = cover_3[0u];
        phi_4439_ = (_e432 <= _e434);
    }
    let _e437 = phi_4439_;
    if _e437 {
        let _e438 = rainHaze_1;
        let _e439 = snowHaze_1;
        haze = (_e438 + _e439);
        let _e441 = (*eye_8);
        param_148 = _e441;
        let _e442 = (*ray_13);
        param_149 = _e442;
        let _e443 = (*limit_5);
        param_150 = _e443;
        let _e444 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_148), (&param_149), (&param_150));
        let _e446 = haze;
        let _e447 = (*limit_5);
        (*transmittance) = exp((-(_e444) - (_e446 * _e447)));
        let _e453 = unnamed_1.fogData[2i];
        let _e457 = unnamed_1.fogData[5i];
        let _e460 = (*transmittance);
        (*scattered) = ((_e453.xyz * _e457.xyz) * (1f - _e460));
        let _e463 = halos;
        if _e463 {
            let _e464 = haze;
            let _e465 = (*limit_5);
            let _e468 = haze;
            let _e469 = (*limit_5);
            let _e472 = (*eye_8);
            param_151 = _e472;
            let _e473 = (*ray_13);
            param_152 = _e473;
            let _e474 = (*limit_5);
            param_153 = _e474;
            let _e475 = (*offset_2);
            param_154 = _e475;
            let _e476 = (*tile_4);
            param_155 = _e476;
            let _e477 = rainHaze_1;
            param_156 = _e477;
            let _e478 = snowHaze_1;
            param_157 = _e478;
            let _e479 = cover_3;
            param_158 = _e479;
            param_159 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e464 * _e465));
            param_160 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e468 * _e469));
            let _e480 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_151), (&param_152), (&param_153), (&param_154), (&param_155), (&param_156), (&param_157), (&param_158), (&param_159), (&param_160));
            let _e481 = (*scattered);
            (*scattered) = (_e481 + _e480);
        }
        return;
    }
    let _e483 = (*eye_8);
    param_161 = _e483;
    let _e484 = (*ray_13);
    param_162 = _e484;
    let _e485 = (*limit_5);
    param_163 = _e485;
    let _e486 = volumes_1;
    param_164 = _e486;
    let _e487 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_161), (&param_162), (&param_163), (&param_164));
    span_5 = _e487;
    let _e488 = (*limit_5);
    let _e489 = (*steps_1);
    even = (_e488 / f32(_e489));
    let _e493 = span_5[1u];
    let _e495 = span_5[0u];
    crossed = max((_e493 - _e495), 0f);
    let _e498 = crossed;
    let _e499 = (*limit_5);
    let _e503 = crossed;
    let _e505 = crossed;
    let _e506 = even;
    extra = (((0.5f * (1f - (_e498 / _e499))) * _e503) / (_e505 + _e506));
    let _e509 = extra;
    let _e511 = (*limit_5);
    sparse = ((1f - _e509) / _e511);
    let _e513 = crossed;
    if (_e513 > 0f) {
        let _e515 = sparse;
        let _e516 = extra;
        let _e517 = crossed;
        local_50 = (_e515 + (_e516 / _e517));
    } else {
        let _e520 = sparse;
        local_50 = _e520;
    }
    let _e521 = local_50;
    dense = _e521;
    let _e522 = crossed;
    if (_e522 > 0f) {
        let _e525 = span_5[0u];
        let _e526 = sparse;
        local_51 = (_e525 * _e526);
    } else {
        local_51 = 2f;
    }
    let _e528 = local_51;
    enter_1 = _e528;
    let _e529 = enter_1;
    let _e530 = crossed;
    let _e531 = dense;
    leave = (_e529 + (_e530 * _e531));
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e534 = k_6;
        if (_e534 < 256i) {
            let _e536 = k_6;
            let _e537 = (*steps_1);
            if (_e536 >= _e537) {
                break;
            }
            let _e539 = k_6;
            let _e541 = (*offset_2);
            let _e543 = (*steps_1);
            share_3 = ((f32(_e539) + _e541) / f32(_e543));
            let _e546 = share_3;
            let _e547 = sparse;
            t_5 = (_e546 / _e547);
            let _e549 = even;
            dt_1 = _e549;
            let _e550 = extra;
            if (_e550 > 0f) {
                let _e552 = share_3;
                let _e553 = enter_1;
                let _e555 = share_3;
                let _e556 = leave;
                within = ((_e552 >= _e553) && (_e555 < _e556));
                let _e559 = share_3;
                let _e560 = enter_1;
                if (_e559 >= _e560) {
                    let _e562 = within;
                    if _e562 {
                        let _e564 = span_5[0u];
                        let _e565 = share_3;
                        let _e566 = enter_1;
                        let _e568 = dense;
                        local_52 = (_e564 + ((_e565 - _e566) / _e568));
                    } else {
                        let _e572 = span_5[1u];
                        let _e573 = share_3;
                        let _e574 = leave;
                        let _e576 = sparse;
                        local_52 = (_e572 + ((_e573 - _e574) / _e576));
                    }
                    let _e579 = local_52;
                    t_5 = _e579;
                }
                let _e580 = (*steps_1);
                let _e582 = within;
                let _e583 = dense;
                let _e584 = sparse;
                dt_1 = (1f / (f32(_e580) * select(_e584, _e583, _e582)));
            }
            let _e588 = (*eye_8);
            let _e589 = (*ray_13);
            let _e590 = t_5;
            p_16 = (_e588 + (_e589 * _e590));
            let _e596 = unnamed_1.fogData[2i][3u];
            let _e600 = unnamed_1.fogData[3i][1u];
            let _e603 = p_16[1u];
            let _e607 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e596 * exp((-(_e600) * max((_e603 - _e607), 0f))));
            let _e613 = fog_1;
            base = _e613;
            let _e614 = t_5;
            let _e616 = cover_3[0u];
            let _e617 = (_e614 < _e616);
            phi_4694_ = _e617;
            if !(_e617) {
                let _e619 = t_5;
                let _e621 = cover_3[1u];
                phi_4694_ = (_e619 > _e621);
            }
            let _e624 = phi_4694_;
            open_1 = _e624;
            let _e625 = rainHaze_1;
            if (_e625 > 0f) {
                let _e627 = open_1;
                if _e627 {
                    let _e628 = rainHaze_1;
                    local_53 = _e628;
                } else {
                    let _e629 = rainHaze_1;
                    let _e630 = p_16;
                    param_165 = _e630;
                    param_166 = 0i;
                    let _e631 = airCover_u0028_vf3_u003b_i1_u003b((&param_165), (&param_166));
                    local_53 = (_e629 * (1f - _e631));
                }
                let _e634 = local_53;
                let _e635 = fog_1;
                fog_1 = (_e635 + _e634);
            }
            let _e637 = snowHaze_1;
            if (_e637 > 0f) {
                let _e639 = open_1;
                if _e639 {
                    let _e640 = snowHaze_1;
                    local_54 = _e640;
                } else {
                    let _e641 = snowHaze_1;
                    let _e642 = p_16;
                    param_167 = _e642;
                    param_168 = 1i;
                    let _e643 = airCover_u0028_vf3_u003b_i1_u003b((&param_167), (&param_168));
                    local_54 = (_e641 * (1f - _e643));
                }
                let _e646 = local_54;
                let _e647 = fog_1;
                fog_1 = (_e647 + _e646);
            }
            let _e649 = fog_1;
            extinction = _e649;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_4 = 0i;
            loop {
                let _e650 = v_4;
                if (_e650 < 8i) {
                    let _e652 = v_4;
                    let _e653 = volumes_1;
                    if (_e652 >= _e653) {
                        break;
                    }
                    let _e655 = v_4;
                    param_169 = _e655;
                    let _e656 = p_16;
                    param_170 = _e656;
                    let _e657 = time_3;
                    param_171 = _e657;
                    let _e658 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_169), (&param_170), (&param_171));
                    density_3 = _e658;
                    let _e659 = density_3;
                    if (_e659 <= 0f) {
                        continue;
                    }
                    let _e661 = v_4;
                    let _e667 = unnamed_1.fogData[((8i + (5i * _e661)) + 1i)];
                    material = _e667;
                    let _e668 = density_3;
                    let _e669 = extinction;
                    extinction = (_e669 + _e668);
                    let _e671 = material;
                    let _e673 = density_3;
                    let _e675 = smoke;
                    smoke = (_e675 + (_e671.xyz * _e673));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e677 = v_4;
                    v_4 = (_e677 + 1i);
                }
            }
            let _e679 = extinction;
            if (_e679 <= 0.0000001f) {
                continue;
            }
            let _e681 = sunlit;
            if _e681 {
                let _e682 = p_16;
                param_172 = _e682;
                let _e683 = sunShadow_u0028_vf3_u003b((&param_172));
                local_55 = _e683;
            } else {
                local_55 = 0f;
            }
            let _e684 = local_55;
            sun_2 = _e684;
            let _e685 = sun_2;
            if (_e685 > 0f) {
                let _e687 = p_16;
                param_173 = _e687;
                let _e688 = smokeSun_u0028_vf3_u003b((&param_173));
                let _e689 = sun_2;
                sun_2 = (_e689 * _e688);
            }
            let _e691 = clouds_2;
            let _e692 = sun_2;
            if (_e691 && (_e692 > 0f)) {
                let _e695 = p_16;
                param_174 = _e695;
                let _e696 = (*l_4);
                param_175 = _e696;
                let _e698 = unnamed.cloudLayer;
                param_176 = _e698;
                let _e700 = unnamed.cloudMap;
                param_177 = _e700;
                let _e701 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_174), (&param_175), (&param_176), (&param_177));
                let _e702 = sun_2;
                sun_2 = (_e702 * _e701);
            }
            let _e704 = sunPhase;
            let _e705 = sun_2;
            let _e709 = unnamed_1.fogData[48i];
            let _e714 = unnamed_1.fogData[5i];
            light_3 = ((_e709.xyz * (_e704 * _e705)) + _e714.xyz);
            let _e719 = unnamed_1.fogData[2i];
            let _e721 = fog_1;
            let _e723 = smoke;
            let _e725 = light_3;
            source_2 = (((_e719.xyz * _e721) + _e723) * _e725);
            let _e727 = lamps;
            phi_4855_ = _e727;
            if _e727 {
                let _e728 = smoke;
                phi_4855_ = any((_e728 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e732 = phi_4855_;
            if _e732 {
                let _e733 = smoke;
                let _e737 = unnamed_1.fogData[4i][1u];
                let _e739 = p_16;
                param_178 = _e739;
                let _e740 = t_5;
                param_179 = _e740;
                let _e741 = (*tile_4);
                param_180 = _e741;
                let _e742 = (*ray_13);
                param_181 = _e742;
                let _e743 = g_5;
                param_182 = _e743;
                let _e744 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182));
                let _e746 = source_2;
                source_2 = (_e746 + ((_e733 * _e737) * _e744));
            }
            let _e748 = extinction;
            let _e750 = dt_1;
            fade = exp((-(_e748) * _e750));
            let _e753 = (*transmittance);
            let _e754 = source_2;
            let _e756 = fade;
            let _e759 = extinction;
            let _e762 = (*scattered);
            (*scattered) = (_e762 + (((_e754 * _e753) * (1f - _e756)) / vec3(_e759)));
            let _e764 = fade;
            let _e765 = (*transmittance);
            (*transmittance) = (_e765 * _e764);
            let _e767 = extinction;
            let _e768 = base;
            let _e770 = dt_1;
            let _e772 = thicker_1;
            thicker_1 = (_e772 + ((_e767 - _e768) * _e770));
            let _e774 = t_5;
            let _e775 = dt_1;
            passed = vec4((_e774 + (0.5f * _e775)));
            let _e779 = early_1;
            let _e780 = thicker_1;
            let _e782 = (*limit_5);
            let _e784 = passed;
            early_1 = select(_e779, vec4(_e780), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e782) >= _e784));
            let _e787 = late_1;
            let _e788 = thicker_1;
            let _e790 = (*limit_5);
            let _e792 = passed;
            late_1 = select(_e787, vec4(_e788), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e790) >= _e792));
            continue;
        } else {
            break;
        }
        continuing {
            let _e795 = k_6;
            k_6 = (_e795 + 1i);
        }
    }
    let _e797 = halos;
    if _e797 {
        let _e798 = (*eye_8);
        param_183 = _e798;
        let _e799 = (*ray_13);
        param_184 = _e799;
        let _e800 = (*limit_5);
        param_185 = _e800;
        let _e801 = (*offset_2);
        param_186 = _e801;
        let _e802 = (*tile_4);
        param_187 = _e802;
        let _e803 = rainHaze_1;
        param_188 = _e803;
        let _e804 = snowHaze_1;
        param_189 = _e804;
        let _e805 = cover_3;
        param_190 = _e805;
        let _e806 = early_1;
        param_191 = _e806;
        let _e807 = late_1;
        param_192 = _e807;
        let _e808 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_183), (&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191), (&param_192));
        let _e809 = (*scattered);
        (*scattered) = (_e809 + _e808);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_5: i32;
    var a_11: vec2<f32>;
    var param_193: i32;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var param_196: f32;
    var b_6: vec2<f32>;
    var param_197: i32;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var phi_5098_: bool;
    var phi_5115_: bool;

    let _e240 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e240);
    v_5 = 0i;
    loop {
        let _e242 = v_5;
        if (_e242 < 8i) {
            let _e244 = v_5;
            let _e245 = volumes_2;
            if (_e244 >= _e245) {
                break;
            }
            let _e247 = v_5;
            let _e254 = unnamed_1.fogData[((8i + (5i * _e247)) + 4i)][0u];
            if (_e254 <= 0f) {
                continue;
            }
            let _e256 = v_5;
            param_193 = _e256;
            let _e257 = (*eye_9);
            param_194 = _e257;
            let _e258 = (*ray_14);
            param_195 = _e258;
            let _e259 = (*limit_6);
            param_196 = _e259;
            let _e260 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_193), (&param_194), (&param_195), (&param_196));
            a_11 = _e260;
            let _e261 = v_5;
            param_197 = _e261;
            let _e262 = (*eye_9);
            param_198 = _e262;
            let _e263 = (*other);
            param_199 = _e263.xyz;
            let _e266 = (*other)[3u];
            param_200 = _e266;
            let _e267 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_197), (&param_198), (&param_199), (&param_200));
            b_6 = _e267;
            let _e269 = a_11[1u];
            let _e271 = a_11[0u];
            let _e272 = (_e269 <= _e271);
            phi_5098_ = _e272;
            if _e272 {
                let _e274 = b_6[1u];
                let _e276 = b_6[0u];
                phi_5098_ = (_e274 <= _e276);
            }
            let _e279 = phi_5098_;
            if _e279 {
                continue;
            }
            let _e281 = a_11[1u];
            let _e283 = a_11[0u];
            let _e284 = (_e281 <= _e283);
            phi_5115_ = _e284;
            if !(_e284) {
                let _e287 = b_6[1u];
                let _e289 = b_6[0u];
                phi_5115_ = (_e287 <= _e289);
            }
            let _e292 = phi_5115_;
            if _e292 {
                return false;
            }
            let _e294 = a_11[0u];
            let _e296 = b_6[0u];
            let _e300 = a_11[1u];
            let _e302 = b_6[1u];
            let _e306 = v_5;
            let _e313 = unnamed_1.fogData[((8i + (5i * _e306)) + 1i)][3u];
            if ((max(abs((_e294 - _e296)), abs((_e300 - _e302))) * _e313) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e316 = v_5;
            v_5 = (_e316 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_3: f32;
    var sum_3: f32;
    var volumes_3: i32;
    var v_6: i32;
    var part_4: vec2<f32>;
    var param_201: i32;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: f32;
    var sphere_1: vec4<f32>;
    var local_56: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_5300_: bool;

    let _e242 = (*eye_10)[1u];
    let _e244 = (*ray_15)[1u];
    let _e245 = (*near_1);
    let _e249 = (*eye_10)[1u];
    let _e251 = (*ray_15)[1u];
    let _e252 = (*far_2);
    low_3 = min((_e242 + (_e244 * _e245)), (_e249 + (_e251 * _e252)));
    let _e259 = unnamed_1.fogData[2i][3u];
    let _e263 = unnamed_1.fogData[3i][1u];
    let _e265 = low_3;
    let _e269 = unnamed_1.fogData[3i][0u];
    let _e278 = unnamed.weatherData[0i][3u];
    let _e284 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e259 * exp((-(_e263) * max((_e265 - _e269), 0f)))) + (0.012f * _e278)) + (0.03f * _e284));
    let _e290 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e290);
    v_6 = 0i;
    loop {
        let _e292 = v_6;
        if (_e292 < 8i) {
            let _e294 = v_6;
            let _e295 = volumes_3;
            if (_e294 >= _e295) {
                break;
            }
            let _e297 = v_6;
            let _e304 = unnamed_1.fogData[((8i + (5i * _e297)) + 4i)][0u];
            if (_e304 > 0f) {
                let _e306 = v_6;
                param_201 = _e306;
                let _e307 = (*eye_10);
                param_202 = _e307;
                let _e308 = (*ray_15);
                param_203 = _e308;
                let _e309 = (*far_2);
                param_204 = _e309;
                let _e310 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_201), (&param_202), (&param_203), (&param_204));
                part_4 = _e310;
                let _e312 = part_4[1u];
                let _e314 = part_4[0u];
                let _e315 = (*near_1);
                if (_e312 > max(_e314, _e315)) {
                    let _e318 = v_6;
                    let _e325 = unnamed_1.fogData[((8i + (5i * _e318)) + 1i)][3u];
                    let _e327 = sum_3;
                    sum_3 = (_e327 + (1.7f * _e325));
                }
                continue;
            }
            let _e329 = v_6;
            let _e335 = unnamed_1.fogData[((8i + (5i * _e329)) + 0i)];
            sphere_1 = _e335;
            let _e336 = sphere_1;
            let _e338 = (*eye_10);
            local_56 = (_e336.xyz - _e338);
            let _e340 = local_56;
            let _e341 = (*ray_15);
            middle_1 = dot(_e340, _e341);
            let _e344 = sphere_1[3u];
            let _e346 = sphere_1[3u];
            r2_3 = (_e344 * _e346);
            let _e348 = r2_3;
            let _e349 = local_56;
            let _e350 = local_56;
            let _e352 = middle_1;
            let _e353 = middle_1;
            inside_5 = (_e348 - (dot(_e349, _e350) - (_e352 * _e353)));
            let _e357 = inside_5;
            if (_e357 <= 0f) {
                continue;
            }
            let _e359 = inside_5;
            reach_2 = sqrt(_e359);
            let _e361 = inside_5;
            let _e362 = r2_3;
            depth_4 = (_e361 / _e362);
            let _e364 = middle_1;
            let _e365 = reach_2;
            let _e367 = (*far_2);
            let _e368 = ((_e364 - _e365) < _e367);
            phi_5300_ = _e368;
            if _e368 {
                let _e369 = middle_1;
                let _e370 = reach_2;
                let _e372 = (*near_1);
                phi_5300_ = ((_e369 + _e370) > _e372);
            }
            let _e375 = phi_5300_;
            if _e375 {
                let _e376 = depth_4;
                let _e378 = depth_4;
                let _e380 = v_6;
                let _e387 = unnamed_1.fogData[((8i + (5i * _e380)) + 1i)][3u];
                let _e389 = sum_3;
                sum_3 = (_e389 + (((1.7f * _e376) * _e378) * _e387));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e391 = v_6;
            v_6 = (_e391 + 1i);
        }
    }
    let _e393 = sum_3;
    return _e393;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_3: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e224 = (*position_1);
    let _e225 = (*size_3);
    ndc = (((_e224 / vec2<f32>(_e225)) * 2f) - vec2(1f));
    let _e232 = ndc[1u];
    ndc[1u] = -(_e232);
    let _e235 = ndc;
    return _e235;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_10: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_205: vec2<f32>;
    var param_206: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_57: vec4<f32>;

    let _e230 = (*at_10);
    texel_5 = (vec2(2i) * _e230);
    let _e235 = unnamed_1.fogMatrices[0i];
    let _e236 = texel_5;
    param_205 = (vec2<f32>(_e236) + vec2(1f));
    let _e240 = (*size_4);
    param_206 = _e240;
    let _e241 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_205), (&param_206));
    let _e242 = texel_5;
    let _e243 = textureLoad(sceneDepthTexture, _e242, 0i);
    hit = (_e235 * vec4<f32>(_e241.x, _e241.y, _e243.x, 1f));
    let _e249 = hit;
    let _e252 = hit[3u];
    let _e257 = unnamed_1.fogData[0i];
    path = ((_e249.xyz / vec3(_e252)) - _e257.xyz);
    let _e260 = path;
    dist_1 = length(_e260);
    let _e262 = dist_1;
    let _e264 = dist_1;
    if ((_e262 > 0.00001f) && (_e264 < 1000000000000000000000000000000f)) {
        let _e267 = path;
        let _e268 = dist_1;
        let _e270 = (_e267 / vec3(_e268));
        let _e271 = dist_1;
        let _e275 = unnamed_1.fogData[3i][3u];
        local_57 = vec4<f32>(_e270.x, _e270.y, _e270.z, min(_e271, _e275));
    } else {
        local_57 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e281 = local_57;
    return _e281;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_5: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_1: vec2<i32>;
    var first_6: vec2<i32>;
    var f_6: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below_1: vec2<i32>;
    var a_12: vec4<f32>;
    var param_207: vec2<i32>;
    var param_208: vec2<i32>;
    var b_7: vec4<f32>;
    var param_209: vec2<i32>;
    var param_210: vec2<i32>;
    var c_7: vec4<f32>;
    var param_211: vec2<i32>;
    var param_212: vec2<i32>;
    var d_3: vec4<f32>;
    var param_213: vec2<i32>;
    var param_214: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_3: f32;
    var density_4: f32;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var param_218: f32;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: f32;
    var param_222: vec4<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: vec4<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: f32;
    var param_230: vec4<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: f32;
    var param_234: vec4<f32>;
    var sum_4: f32;
    var phi_5477_: bool;

    let _e271 = (*size_5);
    last_1 = ((_e271 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e277 = (*texel_6);
    first_6 = ((_e277 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e283 = (*texel_6);
    f_6 = (vec2(0.75f) - (vec2<f32>((_e283 & vec2(1i))) * 0.5f));
    let _e291 = f_6[0u];
    let _e294 = f_6[1u];
    let _e298 = f_6[0u];
    let _e300 = f_6[1u];
    let _e304 = f_6[0u];
    let _e307 = f_6[1u];
    let _e310 = f_6[0u];
    let _e312 = f_6[1u];
    weights = vec4<f32>(((1f - _e291) * (1f - _e294)), (_e298 * (1f - _e300)), ((1f - _e304) * _e307), (_e310 * _e312));
    let _e315 = first_6;
    let _e318 = last_1;
    across_1 = min((_e315 + vec2(1i)), _e318);
    let _e320 = first_6;
    first_6 = max(_e320, vec2<i32>(0i, 0i));
    let _e323 = across_1[0u];
    let _e325 = first_6[1u];
    right = vec2<i32>(_e323, _e325);
    let _e328 = first_6[0u];
    let _e330 = across_1[1u];
    below_1 = vec2<i32>(_e328, _e330);
    let _e332 = first_6;
    param_207 = _e332;
    let _e333 = (*size_5);
    param_208 = _e333;
    let _e334 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_207), (&param_208));
    a_12 = _e334;
    let _e335 = right;
    param_209 = _e335;
    let _e336 = (*size_5);
    param_210 = _e336;
    let _e337 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_209), (&param_210));
    b_7 = _e337;
    let _e338 = below_1;
    param_211 = _e338;
    let _e339 = (*size_5);
    param_212 = _e339;
    let _e340 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_211), (&param_212));
    c_7 = _e340;
    let _e341 = across_1;
    param_213 = _e341;
    let _e342 = (*size_5);
    param_214 = _e342;
    let _e343 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_213), (&param_214));
    d_3 = _e343;
    let _e345 = a_12[3u];
    let _e347 = b_7[3u];
    let _e349 = c_7[3u];
    let _e351 = d_3[3u];
    ends = vec4<f32>(_e345, _e347, _e349, _e351);
    let _e353 = (*limit_7);
    let _e355 = ends[0u];
    let _e357 = ends[1u];
    let _e360 = ends[2u];
    let _e362 = ends[3u];
    near_2 = min(_e353, min(min(_e355, _e357), min(_e360, _e362)));
    let _e366 = (*limit_7);
    let _e368 = ends[0u];
    let _e370 = ends[1u];
    let _e373 = ends[2u];
    let _e375 = ends[3u];
    far_3 = max(_e366, max(max(_e368, _e370), max(_e373, _e375)));
    let _e379 = (*eye_11);
    param_215 = _e379;
    let _e380 = (*ray_16);
    param_216 = _e380;
    let _e381 = near_2;
    param_217 = _e381;
    let _e382 = far_3;
    param_218 = _e382;
    let _e383 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_215), (&param_216), (&param_217), (&param_218));
    density_4 = _e383;
    let _e384 = far_3;
    let _e385 = near_2;
    let _e387 = density_4;
    let _e389 = (((_e384 - _e385) * _e387) > 0.25f);
    phi_5477_ = _e389;
    if !(_e389) {
        let _e391 = weights;
        let _e392 = ends;
        let _e394 = (*limit_7);
        let _e397 = density_4;
        phi_5477_ = ((abs((dot(_e391, _e392) - _e394)) * _e397) > 0.02f);
    }
    let _e401 = phi_5477_;
    if _e401 {
        let _e402 = ends;
        let _e403 = (*limit_7);
        let _e407 = density_4;
        let _e411 = weights;
        weights = (_e411 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e402 - vec4(_e403))) * _e407) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e416 = unnamed_1.fogData[5i][3u];
    if (_e416 > 0f) {
        let _e418 = (*eye_11);
        param_219 = _e418;
        let _e419 = (*ray_16);
        param_220 = _e419;
        let _e420 = (*limit_7);
        param_221 = _e420;
        let _e421 = a_12;
        param_222 = _e421;
        let _e422 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_219), (&param_220), (&param_221), (&param_222));
        let _e424 = (*eye_11);
        param_223 = _e424;
        let _e425 = (*ray_16);
        param_224 = _e425;
        let _e426 = (*limit_7);
        param_225 = _e426;
        let _e427 = b_7;
        param_226 = _e427;
        let _e428 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_223), (&param_224), (&param_225), (&param_226));
        let _e430 = (*eye_11);
        param_227 = _e430;
        let _e431 = (*ray_16);
        param_228 = _e431;
        let _e432 = (*limit_7);
        param_229 = _e432;
        let _e433 = c_7;
        param_230 = _e433;
        let _e434 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_227), (&param_228), (&param_229), (&param_230));
        let _e436 = (*eye_11);
        param_231 = _e436;
        let _e437 = (*ray_16);
        param_232 = _e437;
        let _e438 = (*limit_7);
        param_233 = _e438;
        let _e439 = d_3;
        param_234 = _e439;
        let _e440 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_231), (&param_232), (&param_233), (&param_234));
        let _e443 = weights;
        weights = (_e443 * vec4<f32>(select(0f, 1f, _e422), select(0f, 1f, _e428), select(0f, 1f, _e434), select(0f, 1f, _e440)));
    }
    let _e445 = weights;
    sum_4 = dot(_e445, vec4<f32>(1f, 1f, 1f, 1f));
    let _e447 = sum_4;
    if (_e447 <= 0f) {
        return false;
    }
    let _e450 = weights[0u];
    let _e451 = first_6;
    let _e452 = textureLoad(marchedTexture, _e451, 0i);
    let _e455 = weights[1u];
    let _e456 = right;
    let _e457 = textureLoad(marchedTexture, _e456, 0i);
    let _e461 = weights[2u];
    let _e462 = below_1;
    let _e463 = textureLoad(marchedTexture, _e462, 0i);
    let _e467 = weights[3u];
    let _e468 = across_1;
    let _e469 = textureLoad(marchedTexture, _e468, 0i);
    let _e472 = sum_4;
    (*fog_2) = (((((_e452 * _e450) + (_e457 * _e455)) + (_e463 * _e461)) + (_e469 * _e467)) / vec4(_e472));
    return true;
}

fn dither_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> f32 {
    let _e222 = (*p_17);
    return fract((52.982918f * fract(dot(_e222, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_58: vec3<f32>;

    let _e225 = (*v_7);
    let _e226 = (*v_7);
    length2_ = dot(_e225, _e226);
    let _e228 = length2_;
    if (_e228 > 0.00000000000000000001f) {
        let _e230 = (*v_7);
        let _e231 = length2_;
        local_58 = (_e230 * inverseSqrt(_e231));
    } else {
        let _e234 = (*fallback);
        local_58 = _e234;
    }
    let _e235 = local_58;
    return _e235;
}

fn main_1() {
    var size_6: vec2<i32>;
    var texel_7: vec2<i32>;
    var local_59: vec2<i32>;
    var position_2: vec2<f32>;
    var local_60: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_235: vec2<f32>;
    var param_236: vec2<i32>;
    var d_4: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_12: vec3<f32>;
    var l_5: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var sunScale: f32;
    var local_61: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_17: vec3<f32>;
    var time_4: f32;
    var limit_8: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_62: i32;
    var offset_3: f32;
    var param_239: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_240: vec2<i32>;
    var param_241: vec2<i32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: f32;
    var param_245: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var param_250: i32;
    var param_251: f32;
    var param_252: vec2<i32>;
    var param_253: vec3<f32>;
    var param_254: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight: f32;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: f32;
    var param_259: i32;
    var param_260: f32;
    var param_261: vec2<i32>;
    var param_262: vec3<f32>;
    var param_263: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var cloud: vec4<f32>;
    var param_266: vec2<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: vec2<f32>;
    var param_270: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: f32;
    var param_274: f32;
    var param_275: vec3<f32>;
    var param_276: vec2<i32>;
    var param_277: bool;
    var param_278: f32;
    var param_279: f32;
    var param_280: f32;
    var param_281: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: f32;
    var param_284: vec3<f32>;
    var param_285: f32;
    var added: vec3<f32>;
    var param_286: vec3<f32>;
    var veil: f32;
    var phi_5869_: bool;
    var phi_5954_: bool;
    var phi_5975_: bool;
    var phi_6061_: bool;
    var phi_6178_: bool;
    var phi_6179_: bool;

    let _e320 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<i32>(_e320);
    let _e325 = unnamed_1.fogData[52i][3u];
    if (i32(_e325) == 1i) {
        let _e328 = gl_FragCoord_1;
        local_59 = (vec2(2i) * vec2<i32>(_e328.xy));
    } else {
        let _e333 = gl_FragCoord_1;
        local_59 = vec2<i32>(_e333.xy);
    }
    let _e336 = local_59;
    let _e337 = size_6;
    texel_7 = min(_e336, (_e337 - vec2(1i)));
    let _e344 = unnamed_1.fogData[52i][3u];
    if (i32(_e344) == 1i) {
        let _e347 = texel_7;
        local_60 = (vec2<f32>(_e347) + vec2(1f));
    } else {
        let _e351 = gl_FragCoord_1;
        local_60 = _e351.xy;
    }
    let _e353 = local_60;
    position_2 = _e353;
    let _e354 = position_2;
    param_235 = _e354;
    let _e355 = size_6;
    param_236 = _e355;
    let _e356 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_235), (&param_236));
    ndc_1 = _e356;
    let _e357 = texel_7;
    let _e358 = textureLoad(sceneDepthTexture, _e357, 0i);
    d_4 = _e358.x;
    let _e360 = d_4;
    sky_1 = (_e360 <= 0f);
    let _e364 = unnamed_1.fogMatrices[0i];
    let _e365 = ndc_1;
    let _e366 = d_4;
    hit_1 = (_e364 * vec4<f32>(_e365.x, _e365.y, _e366, 1f));
    let _e373 = unnamed_1.fogData[0i];
    eye_12 = _e373.xyz;
    let _e377 = unnamed_1.fogData[1i];
    param_237 = _e377.xyz;
    param_238 = vec3<f32>(0f, 0f, 0f);
    let _e379 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
    l_5 = _e379;
    let _e380 = l_5;
    let _e381 = l_5;
    if (dot(_e380, _e381) > 0f) {
        let _e387 = unnamed_1.fogData[4i][0u];
        local_61 = _e387;
    } else {
        local_61 = 0f;
    }
    let _e388 = local_61;
    sunScale = _e388;
    let _e389 = hit_1;
    let _e392 = hit_1[3u];
    let _e395 = eye_12;
    path_1 = ((_e389.xyz / vec3(_e392)) - _e395);
    let _e397 = path_1;
    dist_2 = length(_e397);
    let _e399 = dist_2;
    let _e401 = !((_e399 > 0.00001f));
    phi_5869_ = _e401;
    if !(_e401) {
        let _e403 = dist_2;
        phi_5869_ = !((_e403 < 1000000000000000000000000000000f));
    }
    let _e407 = phi_5869_;
    if _e407 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e408 = path_1;
    let _e409 = dist_2;
    ray_17 = (_e408 / vec3(_e409));
    let _e415 = unnamed_1.fogData[0i][3u];
    time_4 = _e415;
    let _e416 = dist_2;
    let _e420 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e416, _e420);
    let _e425 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e425), 1i);
    let _e428 = gl_FragCoord_1;
    rows_1 = _e428.xy;
    let _e433 = unnamed_1.fogData[52i][3u];
    if (i32(_e433) == 1i) {
        let _e437 = size_6[1u];
        local_62 = ((_e437 + 1i) / 2i);
    } else {
        let _e441 = size_6[1u];
        local_62 = _e441;
    }
    let _e442 = local_62;
    let _e445 = rows_1[1u];
    rows_1[1u] = (f32(_e442) - _e445);
    let _e448 = rows_1;
    param_239 = _e448;
    let _e449 = dither_u0028_vf2_u003b((&param_239));
    let _e453 = unnamed_1.fogData[52i][3u];
    offset_3 = fract((_e449 + fract(_e453)));
    let _e459 = unnamed.localLights[1i];
    grid_2 = _e459;
    let _e460 = ndc_1;
    let _e464 = grid_2;
    let _e468 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e460 * 0.5f) + vec2(0.5f)) * _e464.xy)), vec2<f32>(0f, 0f), max((_e468.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e478 = unnamed_1.fogData[6i][1u];
    let _e479 = (_e478 > 0f);
    phi_5954_ = _e479;
    if _e479 {
        let _e483 = unnamed_1.fogData[7i][3u];
        phi_5954_ = (_e483 > 0f);
    }
    let _e486 = phi_5954_;
    clouds_3 = _e486;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e490 = unnamed_1.fogData[52i][3u];
    let _e492 = (i32(_e490) == 2i);
    phi_5975_ = _e492;
    if _e492 {
        let _e493 = texel_7;
        param_240 = _e493;
        let _e494 = size_6;
        param_241 = _e494;
        let _e495 = eye_12;
        param_242 = _e495;
        let _e496 = ray_17;
        param_243 = _e496;
        let _e497 = limit_8;
        param_244 = _e497;
        let _e498 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
        let _e499 = param_245;
        blended = _e499;
        phi_5975_ = _e498;
    }
    let _e501 = phi_5975_;
    if _e501 {
        let _e502 = blended;
        scattered_1 = _e502.xyz;
        let _e505 = blended[3u];
        transmittance_1 = _e505;
    } else {
        let _e506 = eye_12;
        param_246 = _e506;
        let _e507 = ray_17;
        param_247 = _e507;
        let _e508 = l_5;
        param_248 = _e508;
        let _e509 = limit_8;
        param_249 = _e509;
        let _e510 = steps_2;
        param_250 = _e510;
        let _e511 = offset_3;
        param_251 = _e511;
        let _e512 = tile_5;
        param_252 = _e512;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251), (&param_252), (&param_253), (&param_254));
        let _e513 = param_253;
        scattered_1 = _e513;
        let _e514 = param_254;
        transmittance_1 = _e514;
    }
    let _e518 = unnamed_1.fogData[52i][3u];
    if (i32(_e518) == 1i) {
        let _e521 = scattered_1;
        let _e524 = clamp(_e521, vec3(0f), vec3(65504f));
        let _e525 = transmittance_1;
        pixel = vec4<f32>(_e524.x, _e524.y, _e524.z, _e525);
        return;
    }
    let _e530 = transmittance_1;
    clearing_1 = _e530;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e531 = dist_2;
    smokeAt = _e531;
    let _e535 = unnamed_1.fogData[48i][3u];
    if (i32(_e535) > 0i) {
        let _e538 = texel_7;
        let _e539 = textureLoad(resolvedSmokeTexture, _e538, 0i);
        smoke_1 = _e539;
        let _e541 = smoke_1[3u];
        smoke_1[3u] = clamp(_e541, 0f, 1f);
        let _e544 = scattered_1;
        let _e545 = transmittance_1;
        air = vec4<f32>(_e544.x, _e544.y, _e544.z, _e545);
        let _e551 = smoke_1[3u];
        let _e552 = (_e551 > 0f);
        phi_6061_ = _e552;
        if !(_e552) {
            let _e554 = smoke_1;
            phi_6061_ = any((_e554.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e559 = phi_6061_;
        if _e559 {
            let _e560 = texel_7;
            let _e561 = textureLoad(accumulationLayerTexture, _e560, 0i);
            layered = _e561;
            let _e565 = unnamed_1.fogData[48i][3u];
            let _e570 = layered[((i32(_e565) - 1i) / 4i)];
            weight = _e570;
            let _e571 = weight;
            if (_e571 > 0.0001f) {
                let _e576 = unnamed_1.fogData[48i][3u];
                let _e581 = layered[((i32(_e576) - 1i) & 3i)];
                let _e582 = weight;
                let _e584 = dist_2;
                smokeAt = clamp((_e581 / _e582), 0.001f, _e584);
            }
            let _e586 = smokeAt;
            let _e587 = limit_8;
            if (_e586 < _e587) {
                let _e589 = steps_2;
                let _e592 = eye_12;
                param_255 = _e592;
                let _e593 = ray_17;
                param_256 = _e593;
                let _e594 = l_5;
                param_257 = _e594;
                let _e595 = smokeAt;
                param_258 = _e595;
                param_259 = clamp((_e589 / 3i), 1i, 16i);
                let _e596 = offset_3;
                param_260 = _e596;
                let _e597 = tile_5;
                param_261 = _e597;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262), (&param_263));
                let _e598 = param_262;
                air[0u] = _e598.x;
                air[1u] = _e598.y;
                air[2u] = _e598.z;
                let _e605 = param_263;
                air[3u] = _e605;
            }
        }
    }
    let _e610 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e610 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e612 = layer_5;
    if _e612 {
        let _e613 = eye_12;
        param_264 = _e613;
        let _e614 = ray_17;
        param_265 = _e614;
        let _e615 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_264), (&param_265));
        span_6 = _e615;
        let _e616 = sky_1;
        if !(_e616) {
            let _e619 = span_6[1u];
            let _e620 = dist_2;
            span_6[1u] = min(_e619, _e620);
        }
        let _e624 = span_6[1u];
        let _e626 = span_6[0u];
        if (_e624 > _e626) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e631 = unnamed_1.fogData[49i][3u];
            let _e632 = (_e631 > 0.5f);
            phi_6179_ = _e632;
            if _e632 {
                let _e633 = sky_1;
                phi_6178_ = _e633;
                if !(_e633) {
                    let _e635 = dist_2;
                    let _e637 = span_6[1u];
                    phi_6178_ = (_e635 > _e637);
                }
                let _e640 = phi_6178_;
                phi_6179_ = _e640;
            }
            let _e642 = phi_6179_;
            if _e642 {
                let _e643 = gl_FragCoord_1;
                let _e645 = size_6;
                param_266 = (_e643.xy / vec2<f32>(_e645));
                let _e648 = cloudPicture_u0028_vf2_u003b((&param_266));
                cloud = _e648;
            }
            let _e650 = cloud[3u];
            if (_e650 < 0f) {
                let _e652 = eye_12;
                param_267 = _e652;
                let _e653 = ray_17;
                param_268 = _e653;
                let _e654 = span_6;
                param_269 = _e654;
                let _e655 = offset_3;
                param_270 = _e655;
                let _e656 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_267), (&param_268), (&param_269), (&param_270));
                cloud = _e656;
            }
            let _e657 = transmittance_1;
            let _e658 = cloud;
            let _e661 = scattered_1;
            scattered_1 = (_e661 + (_e658.xyz * _e657));
            let _e664 = cloud[3u];
            let _e665 = transmittance_1;
            transmittance_1 = (_e665 * _e664);
            let _e667 = smokeAt;
            let _e669 = span_6[1u];
            if (_e667 > _e669) {
                let _e671 = air;
                let _e674 = air[3u];
                let _e675 = cloud;
                let _e678 = (_e671.xyz + (_e675.xyz * _e674));
                let _e680 = air[3u];
                let _e682 = cloud[3u];
                air = vec4<f32>(_e678.x, _e678.y, _e678.z, (_e680 * _e682));
            }
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e691 = unnamed.weatherData[21i][0u];
    let _e695 = unnamed.weatherData[21i][1u];
    if ((_e691 + _e695) > 0f) {
        let _e701 = unnamed_1.fogMatrices[0i][0];
        let _e706 = size_6[0u];
        let _e709 = hit_1[3u];
        let _e711 = dist_2;
        pixelAngle_1 = ((2f * length(_e701.xyz)) / (f32(_e706) * max((abs(_e709) * _e711), 0.00000000000000000001f)));
        let _e716 = eye_12;
        param_271 = _e716;
        let _e717 = ray_17;
        param_272 = _e717;
        let _e718 = dist_2;
        param_273 = _e718;
        let _e719 = time_4;
        param_274 = _e719;
        let _e720 = l_5;
        param_275 = _e720;
        let _e721 = tile_5;
        param_276 = _e721;
        let _e722 = clouds_3;
        param_277 = _e722;
        let _e723 = clearing_1;
        param_278 = _e723;
        let _e724 = limit_8;
        param_279 = _e724;
        let _e725 = pixelAngle_1;
        param_280 = _e725;
        let _e726 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276), (&param_277), (&param_278), (&param_279), (&param_280), (&param_281));
        let _e727 = param_281;
        glow_1 = _e727;
        flakes = _e726;
        let _e728 = scattered_1;
        let _e730 = flakes[3u];
        let _e733 = flakes;
        scattered_1 = ((_e728 * (1f - _e730)) + _e733.xyz);
        let _e737 = flakes[3u];
        let _e739 = transmittance_1;
        transmittance_1 = (_e739 * (1f - _e737));
        let _e741 = air;
        let _e744 = flakes[3u];
        let _e747 = flakes;
        let _e749 = ((_e741.xyz * (1f - _e744)) + _e747.xyz);
        let _e751 = air[3u];
        let _e753 = flakes[3u];
        air = vec4<f32>(_e749.x, _e749.y, _e749.z, (_e751 * (1f - _e753)));
        let _e763 = unnamed_1.fogData[1i][3u];
        let _e764 = glow_1;
        glow_1 = (_e764 * _e763);
    }
    let _e766 = scattered_1;
    let _e770 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e766 * _e770);
    let _e772 = air;
    let _e777 = unnamed_1.fogData[1i][3u];
    nearer = (_e772.xyz * _e777);
    let _e780 = smoke_1[3u];
    open_2 = (1f - _e780);
    let _e785 = unnamed_1.fogData[4i][3u];
    if (_e785 > 0.5f) {
        let _e787 = radiance_1;
        let _e788 = open_2;
        let _e790 = nearer;
        let _e792 = smoke_1[3u];
        let _e795 = smoke_1;
        let _e798 = air[3u];
        let _e801 = glow_1;
        let _e805 = clamp(((((_e787 * _e788) + (_e790 * _e792)) + (_e795.xyz * _e798)) + _e801), vec3(0f), vec3(65504f));
        let _e806 = transmittance_1;
        let _e807 = open_2;
        pixel = vec4<f32>(_e805.x, _e805.y, _e805.z, (_e806 * _e807));
        return;
    }
    let _e813 = transmittance_1;
    coverage_1 = (1f - _e813);
    let _e815 = radiance_1;
    param_282 = _e815;
    let _e816 = coverage_1;
    param_283 = _e816;
    let _e817 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_282), (&param_283));
    display = _e817;
    let _e818 = display;
    let _e819 = offset_3;
    let _e822 = coverage_1;
    display = max((_e818 + vec3((((_e819 - 0.5f) / 255f) * _e822))), vec3(0f));
    let _e831 = unnamed_1.fogData[48i][3u];
    if (i32(_e831) > 0i) {
        let _e834 = display;
        let _e835 = open_2;
        let _e838 = air[3u];
        let _e840 = nearer;
        param_284 = _e840;
        param_285 = (1f - _e838);
        let _e841 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_284), (&param_285));
        let _e843 = smoke_1[3u];
        let _e846 = smoke_1;
        let _e849 = air[3u];
        display = (((_e834 * _e835) + (_e841 * _e843)) + (_e846.xyz * _e849));
    }
    let _e852 = glow_1;
    param_286 = _e852;
    let _e853 = linearToSrgb_u0028_vf3_u003b((&param_286));
    added = (_e853 * 0.5f);
    let _e856 = added[0u];
    let _e858 = added[1u];
    let _e860 = added[2u];
    veil = min(_e856, min(_e858, _e860));
    let _e863 = display;
    let _e864 = veil;
    let _e867 = added;
    let _e868 = ((_e863 * (1f - _e864)) + _e867);
    let _e869 = transmittance_1;
    let _e870 = open_2;
    let _e872 = veil;
    pixel = vec4<f32>(_e868.x, _e868.y, _e868.z, ((_e869 * _e870) * (1f - _e872)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
