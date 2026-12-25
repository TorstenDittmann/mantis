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
    let _e224 = (*c);
    (*c) = clamp(_e224, vec3(0f), vec3(1f));
    let _e228 = (*c);
    let _e233 = (*c);
    let _e235 = (*c);
    return select(((pow(_e228, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e233 * 12.92f), (_e235 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e227 = (*coverage);
    if (_e227 > 0.00001f) {
        let _e229 = (*radiance);
        let _e230 = (*coverage);
        param = (_e229 / vec3(_e230));
        let _e233 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e234 = (*coverage);
        local = (_e233 * _e234);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e236 = local;
    return _e236;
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
    var phi_393_: bool;
    var phi_401_: bool;

    let _e238 = (*layer)[1u];
    let _e239 = (_e238 <= 0f);
    phi_393_ = _e239;
    if !(_e239) {
        let _e242 = (*map)[3u];
        phi_393_ = (_e242 <= 0f);
    }
    let _e245 = phi_393_;
    phi_401_ = _e245;
    if !(_e245) {
        let _e248 = (*l)[1u];
        phi_401_ = (_e248 <= 0.01f);
    }
    let _e251 = phi_401_;
    if _e251 {
        return 1f;
    }
    let _e253 = (*p)[1u];
    let _e255 = (*layer)[0u];
    let _e258 = (*layer)[1u];
    h = max(((_e253 - _e255) / _e258), 0f);
    let _e261 = h;
    if (_e261 >= 1f) {
        return 1f;
    }
    let _e263 = (*p);
    let _e265 = (*l);
    let _e268 = (*layer)[0u];
    let _e270 = (*p)[1u];
    let _e273 = (*l)[1u];
    let _e277 = (*layer);
    let _e281 = (*map)[0u];
    at = ((((_e263.xz + (_e265.xz * ((_e268 - _e270) / _e273))) - _e277.zw) * _e281) - vec2(0.5f));
    let _e285 = at;
    side = abs(((_e285 / vec2(127.5f)) - vec2(1f)));
    let _e292 = side[0u];
    let _e294 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e292, _e294)));
    let _e299 = (*map)[2u];
    light = _e299;
    let _e300 = inside;
    if (_e300 > 0f) {
        let _e302 = at;
        let _e305 = (*map)[1u];
        texel = (vec2<i32>(_e302) + vec2<i32>(i32(_e305), 0i));
        let _e309 = at;
        f = fract(_e309);
        let _e311 = texel;
        let _e312 = textureLoad(localLightDataTexture, _e311, 0i);
        let _e313 = texel;
        let _e315 = textureLoad(localLightDataTexture, (_e313 + vec2<i32>(1i, 0i)), 0i);
        let _e317 = f[0u];
        let _e320 = texel;
        let _e322 = textureLoad(localLightDataTexture, (_e320 + vec2<i32>(0i, 1i)), 0i);
        let _e323 = texel;
        let _e325 = textureLoad(localLightDataTexture, (_e323 + vec2<i32>(1i, 1i)), 0i);
        let _e327 = f[0u];
        let _e331 = f[1u];
        depth = mix(mix(_e312, _e315, vec4(_e317)), mix(_e322, _e325, vec4(_e327)), vec4(_e331));
        let _e334 = h;
        part = i32((4f * _e334));
        let _e337 = light;
        let _e338 = part;
        let _e340 = depth[_e338];
        let _e341 = part;
        if (_e341 < 3i) {
            let _e343 = part;
            let _e346 = depth[(_e343 + 1i)];
            local_1 = _e346;
        } else {
            local_1 = 0f;
        }
        let _e347 = local_1;
        let _e348 = h;
        let _e354 = inside;
        light = mix(_e337, exp(-(mix(_e340, _e347, fract((4f * _e348))))), _e354);
    }
    let _e356 = light;
    let _e358 = (*map)[3u];
    return mix(1f, _e356, _e358);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e232 = (*at_1);
    (*at_1) = clamp(_e232, 0f, 8f);
    let _e234 = (*at_1);
    k = min(i32(_e234), 7i);
    let _e237 = k;
    if (_e237 == 0i) {
        local_2 = 0f;
    } else {
        let _e239 = k;
        if (_e239 <= 4i) {
            let _e241 = k;
            let _e244 = (*smokeNear)[(_e241 - 1i)];
            local_3 = _e244;
        } else {
            let _e245 = k;
            let _e248 = (*smokeFar)[(_e245 - 5i)];
            local_3 = _e248;
        }
        let _e249 = local_3;
        local_2 = _e249;
    }
    let _e250 = local_2;
    before = _e250;
    let _e251 = k;
    if (_e251 < 4i) {
        let _e253 = k;
        let _e255 = (*smokeNear)[_e253];
        local_4 = _e255;
    } else {
        let _e256 = k;
        let _e259 = (*smokeFar)[(_e256 - 4i)];
        local_4 = _e259;
    }
    let _e260 = local_4;
    smokeAfter = _e260;
    let _e261 = before;
    let _e262 = smokeAfter;
    let _e263 = (*at_1);
    let _e264 = k;
    return exp(-(mix(_e261, _e262, (_e263 - f32(_e264)))));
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
    var phi_1466_: bool;
    var phi_1505_: bool;
    var phi_1516_: bool;

    phi_1466_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e245 = unnamed.smokeMap[3i][2u];
        phi_1466_ = (_e245 < 0.5f);
    }
    let _e248 = phi_1466_;
    if _e248 {
        return 1f;
    }
    let _e251 = unnamed.smokeMap[2i];
    let _e252 = (*p_1);
    at_2 = dot(_e251, vec4<f32>(_e252.x, _e252.y, _e252.z, 1f));
    let _e260 = unnamed.smokeMap[0i];
    let _e261 = (*p_1);
    let _e269 = unnamed.smokeMap[1i];
    let _e270 = (*p_1);
    uv = vec2<f32>(dot(_e260, vec4<f32>(_e261.x, _e261.y, _e261.z, 1f)), dot(_e269, vec4<f32>(_e270.x, _e270.y, _e270.z, 1f)));
    let _e277 = at_2;
    let _e278 = (_e277 <= 0f);
    phi_1505_ = _e278;
    if !(_e278) {
        let _e280 = uv;
        phi_1505_ = any((_e280 < vec2<f32>(0f, 0f)));
    }
    let _e284 = phi_1505_;
    phi_1516_ = _e284;
    if !(_e284) {
        let _e286 = uv;
        let _e290 = unnamed.smokeMap[3i][1u];
        phi_1516_ = any((_e286 >= vec2((_e290 - 1f))));
    }
    let _e296 = phi_1516_;
    if _e296 {
        return 1f;
    }
    let _e297 = uv;
    a = vec2<i32>(_e297);
    side_1 = vec2<i32>(2i, 1i);
    let _e302 = unnamed.smokeMap[3i][0u];
    let _e305 = a;
    let _e306 = side_1;
    corner = (vec2<i32>(i32(_e302), 0i) + (_e305 * _e306));
    let _e309 = uv;
    let _e310 = a;
    f_1 = (_e309 - vec2<f32>(_e310));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e313 = n;
        if (_e313 < 4i) {
            let _e315 = n;
            let _e317 = n;
            smokeStep = vec2<i32>((_e315 & 1i), (_e317 >> u32(1i)));
            let _e321 = corner;
            let _e322 = smokeStep;
            let _e323 = side_1;
            texel_1 = (_e321 + (_e322 * _e323));
            let _e327 = smokeStep[0u];
            if (_e327 == 1i) {
                let _e330 = f_1[0u];
                local_5 = _e330;
            } else {
                let _e332 = f_1[0u];
                local_5 = (1f - _e332);
            }
            let _e334 = local_5;
            let _e336 = smokeStep[1u];
            if (_e336 == 1i) {
                let _e339 = f_1[1u];
                local_6 = _e339;
            } else {
                let _e341 = f_1[1u];
                local_6 = (1f - _e341);
            }
            let _e343 = local_6;
            share = (_e334 * _e343);
            let _e345 = share;
            let _e346 = texel_1;
            let _e347 = textureLoad(localLightDataTexture, _e346, 0i);
            let _e349 = smokeNear_1;
            smokeNear_1 = (_e349 + (_e347 * _e345));
            let _e351 = share;
            let _e352 = texel_1;
            let _e354 = textureLoad(localLightDataTexture, (_e352 + vec2<i32>(1i, 0i)), 0i);
            let _e356 = smokeFar_1;
            smokeFar_1 = (_e356 + (_e354 * _e351));
            continue;
        } else {
            break;
        }
        continuing {
            let _e358 = n;
            n = (_e358 + 1i);
        }
    }
    let _e360 = smokeNear_1;
    param_1 = _e360;
    let _e361 = smokeFar_1;
    param_2 = _e361;
    let _e362 = at_2;
    param_3 = _e362;
    let _e363 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e363;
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
    var phi_1220_: bool;
    var phi_1227_: bool;
    var phi_1306_: bool;
    var phi_1313_: bool;

    let _e235 = unnamed.cascadeView[3u];
    count = i32(_e235);
    let _e237 = count;
    if (_e237 == 0i) {
        let _e241 = unnamed_1.fogMatrices[1i];
        let _e242 = (*p_2);
        c_1 = (_e241 * vec4<f32>(_e242.x, _e242.y, _e242.z, 1f));
        let _e248 = c_1;
        let _e251 = c_1[3u];
        q = (_e248.xyz / vec3(_e251));
        let _e254 = q;
        uv_1 = ((_e254.xy * 0.5f) + vec2(0.5f));
        let _e260 = uv_1[1u];
        uv_1[1u] = (1f - _e260);
        let _e263 = uv_1;
        let _e265 = any((_e263 < vec2<f32>(0f, 0f)));
        phi_1220_ = _e265;
        if !(_e265) {
            let _e267 = uv_1;
            phi_1220_ = any((_e267 > vec2<f32>(1f, 1f)));
        }
        let _e271 = phi_1220_;
        phi_1227_ = _e271;
        if !(_e271) {
            let _e274 = q[2u];
            phi_1227_ = (_e274 > 1f);
        }
        let _e277 = phi_1227_;
        if _e277 {
            return 1f;
        }
        let _e279 = q[2u];
        let _e281 = uv_1;
        let _e282 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e281, 0f);
        return step((_e279 - 0.0015f), _e282.x);
    }
    let _e285 = (*p_2);
    let _e288 = unnamed_1.fogData[0i];
    let _e292 = unnamed.cascadeView;
    depth_1 = dot((_e285 - _e288.xyz), _e292.xyz);
    i = 0i;
    loop {
        let _e295 = i;
        if (_e295 < 4i) {
            let _e297 = i;
            let _e298 = count;
            if (_e297 >= _e298) {
                break;
            }
            let _e300 = depth_1;
            let _e301 = i;
            let _e304 = unnamed.cascadeSplits[_e301];
            if (_e300 > _e304) {
                continue;
            }
            let _e306 = i;
            let _e309 = unnamed.cascadeMatrices[_e306];
            let _e310 = (*p_2);
            c_2 = (_e309 * vec4<f32>(_e310.x, _e310.y, _e310.z, 1f));
            let _e316 = c_2;
            uv_2 = ((_e316.xy * 0.5f) + vec2(0.5f));
            let _e322 = uv_2[1u];
            uv_2[1u] = (1f - _e322);
            let _e325 = uv_2;
            let _e327 = any((_e325 < vec2<f32>(0f, 0f)));
            phi_1306_ = _e327;
            if !(_e327) {
                let _e329 = uv_2;
                phi_1306_ = any((_e329 > vec2<f32>(1f, 1f)));
            }
            let _e333 = phi_1306_;
            phi_1313_ = _e333;
            if !(_e333) {
                let _e336 = c_2[2u];
                phi_1313_ = (_e336 > 1f);
            }
            let _e339 = phi_1313_;
            if _e339 {
                return 1f;
            }
            let _e341 = c_2[2u];
            let _e342 = i;
            let _e345 = unnamed.cascadeTexels[_e342];
            let _e347 = i;
            let _e350 = unnamed.cascadeDepths[_e347];
            z = (_e341 - ((1.5f * _e345) / _e350));
            let _e353 = z;
            let _e354 = i;
            let _e357 = uv_2[0u];
            let _e359 = count;
            let _e363 = uv_2[1u];
            let _e365 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e354) + _e357) / f32(_e359)), _e363), 0f);
            return step(_e353, _e365.x);
        } else {
            break;
        }
        continuing {
            let _e368 = i;
            i = (_e368 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1872_: bool;

    let _e225 = (*ray);
    a_1 = abs(_e225);
    let _e228 = a_1[0u];
    let _e230 = a_1[1u];
    let _e231 = (_e228 >= _e230);
    phi_1872_ = _e231;
    if _e231 {
        let _e233 = a_1[0u];
        let _e235 = a_1[2u];
        phi_1872_ = (_e233 >= _e235);
    }
    let _e238 = phi_1872_;
    if _e238 {
        let _e240 = (*ray)[0u];
        return select(1i, 0i, (_e240 >= 0f));
    }
    let _e244 = a_1[1u];
    let _e246 = a_1[2u];
    if (_e244 >= _e246) {
        let _e249 = (*ray)[1u];
        return select(3i, 2i, (_e249 >= 0f));
    }
    let _e253 = (*ray)[2u];
    return select(5i, 4i, (_e253 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e224 = (*index);
    let _e226 = (*index);
    let _e230 = textureLoad(localLightDataTexture, vec2<i32>((_e224 & 255i), (_e226 >> u32(8i))), 0i);
    return _e230;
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
    var phi_1789_: bool;
    var phi_1808_: bool;

    let _e251 = unnamed.localLights[1i][3u];
    let _e253 = (*i_1);
    let _e257 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e251) + (3i * (_e253 - i32(_e257))));
    let _e262 = (*ray_1);
    let _e264 = smokeMore;
    param_4 = (_e264 + 1i);
    let _e266 = lightTexel_u0028_i1_u003b((&param_4));
    let _e269 = smokeMore;
    param_5 = (_e269 + 2i);
    let _e271 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e262) - _e266.w) * _e271.w);
    let _e274 = at_3;
    if (_e274 <= 0f) {
        return 1f;
    }
    let _e276 = (*ray_1);
    let _e278 = (*ray_1)[0u];
    let _e281 = (*ray_1)[1u];
    let _e285 = (*ray_1)[2u];
    o = (_e276 / vec3(max(((abs(_e278) + abs(_e281)) + abs(_e285)), 0.000000001f)));
    let _e292 = o[2u];
    if (_e292 >= 0f) {
        let _e294 = o;
        local_7 = _e294.xy;
    } else {
        let _e296 = o;
        let _e302 = o[0u];
        let _e306 = o[1u];
        local_7 = ((vec2(1f) - abs(_e296.yx)) * vec2<f32>(select(-1f, 1f, (_e302 >= 0f)), select(-1f, 1f, (_e306 >= 0f))));
    }
    let _e311 = local_7;
    q_1 = _e311;
    let _e312 = q_1;
    uv_3 = ((((_e312 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e319 = uv_3;
    first = floor(_e319);
    let _e321 = uv_3;
    let _e322 = first;
    f_2 = (_e321 - _e322);
    let _e327 = unnamed.smokeMap[3i][0u];
    let _e329 = (*smokeSlot);
    let _e342 = unnamed.smokeMap[3i][1u];
    let _e344 = (*smokeSlot);
    origin = vec2<i32>((i32(_e327) + (128i * (_e329 - (i32(floor((f32(_e329) / f32(2i)))) * 2i)))), (i32(_e342) + (64i * (_e344 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e349 = n_1;
        if (_e349 < 4i) {
            let _e351 = n_1;
            let _e353 = n_1;
            smokeStep_1 = vec2<i32>((_e351 & 1i), (_e353 >> u32(1i)));
            let _e357 = first;
            let _e359 = smokeStep_1;
            texel_2 = (vec2<i32>(_e357) + _e359);
            let _e362 = smokeStep_1[0u];
            if (_e362 == 1i) {
                let _e365 = f_2[0u];
                local_8 = _e365;
            } else {
                let _e367 = f_2[0u];
                local_8 = (1f - _e367);
            }
            let _e369 = local_8;
            let _e371 = smokeStep_1[1u];
            if (_e371 == 1i) {
                let _e374 = f_2[1u];
                local_9 = _e374;
            } else {
                let _e376 = f_2[1u];
                local_9 = (1f - _e376);
            }
            let _e378 = local_9;
            share_1 = (_e369 * _e378);
            let _e381 = texel_2[0u];
            let _e382 = (_e381 < 0i);
            phi_1789_ = _e382;
            if !(_e382) {
                let _e385 = texel_2[0u];
                phi_1789_ = (_e385 > 63i);
            }
            let _e388 = phi_1789_;
            if _e388 {
                let _e390 = texel_2[0u];
                let _e393 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e390, 0i, 63i), (63i - _e393));
            }
            let _e397 = texel_2[1u];
            let _e398 = (_e397 < 0i);
            phi_1808_ = _e398;
            if !(_e398) {
                let _e401 = texel_2[1u];
                phi_1808_ = (_e401 > 63i);
            }
            let _e404 = phi_1808_;
            if _e404 {
                let _e406 = texel_2[0u];
                let _e409 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e406), clamp(_e409, 0i, 63i));
            }
            let _e412 = origin;
            let _e413 = texel_2;
            texel_2 = (_e412 + (clamp(_e413, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e417 = share_1;
            let _e418 = texel_2;
            let _e419 = textureLoad(localLightDataTexture, _e418, 0i);
            let _e421 = smokeNear_2;
            smokeNear_2 = (_e421 + (_e419 * _e417));
            let _e423 = share_1;
            let _e424 = texel_2;
            let _e426 = textureLoad(localLightDataTexture, (_e424 + vec2<i32>(1i, 0i)), 0i);
            let _e428 = smokeFar_2;
            smokeFar_2 = (_e428 + (_e426 * _e423));
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = n_1;
            n_1 = (_e430 + 1i);
        }
    }
    let _e432 = smokeNear_2;
    param_6 = _e432;
    let _e433 = smokeFar_2;
    param_7 = _e433;
    let _e434 = at_3;
    param_8 = _e434;
    let _e435 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e435;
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
    var phi_1927_: bool;
    var phi_1980_: bool;
    var phi_2080_: bool;
    var phi_2091_: bool;

    let _e254 = (*kind);
    if (abs((_e254 - 0.5f)) > 1f) {
        let _e261 = unnamed.localLights[1i][3u];
        let _e263 = (*i_2);
        let _e267 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e261) + (3i * (_e263 - i32(_e267))));
        let _e272 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e272;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e273 = local_10;
    more = _e273;
    phi_1927_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e276 = more[3u];
        phi_1927_ = (_e276 <= 0.5f);
    }
    let _e279 = phi_1927_;
    if _e279 {
        local_11 = 1f;
    } else {
        let _e281 = more[3u];
        let _e284 = (*p_3);
        let _e285 = (*position);
        let _e287 = (*i_2);
        param_10 = _e287;
        param_11 = (i32(_e281) - 1i);
        param_12 = (_e284 - _e285);
        let _e288 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e288;
    }
    let _e289 = local_11;
    seen = _e289;
    let _e290 = (*setting);
    if (_e290 <= 0.5f) {
        let _e292 = seen;
        return _e292;
    }
    let _e293 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e293);
    let _e296 = size[0u];
    edge = (_e296 / 6i);
    let _e298 = (*setting);
    slot = (i32(_e298) - 1i);
    let _e302 = size[1u];
    let _e303 = edge;
    rows = (_e302 / _e303);
    let _e305 = (*kind);
    let _e306 = (_e305 > 0.5f);
    phi_1980_ = _e306;
    if _e306 {
        let _e308 = more[2u];
        phi_1980_ = (_e308 <= 0f);
    }
    let _e311 = phi_1980_;
    if _e311 {
        local_12 = 0i;
    } else {
        let _e312 = (*p_3);
        let _e313 = (*position);
        param_13 = (_e312 - _e313);
        let _e315 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e315;
    }
    let _e316 = local_12;
    face = _e316;
    let _e317 = slot;
    let _e318 = rows;
    let _e320 = face;
    let _e322 = slot;
    let _e323 = rows;
    cell = vec2<i32>(((_e317 / _e318) + _e320), (_e322 - (i32(floor((f32(_e322) / f32(_e323)))) * _e323)));
    let _e335 = unnamed.localLights[0i][0u];
    let _e339 = cell[1u];
    let _e342 = cell[0u];
    at_4 = ((4i * i32(_e335)) + (4i * ((6i * _e339) + _e342)));
    let _e346 = at_4;
    param_14 = _e346;
    let _e347 = lightTexel_u0028_i1_u003b((&param_14));
    let _e348 = at_4;
    param_15 = (_e348 + 1i);
    let _e350 = lightTexel_u0028_i1_u003b((&param_15));
    let _e351 = at_4;
    param_16 = (_e351 + 2i);
    let _e353 = lightTexel_u0028_i1_u003b((&param_16));
    let _e354 = at_4;
    param_17 = (_e354 + 3i);
    let _e356 = lightTexel_u0028_i1_u003b((&param_17));
    let _e378 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e347.x, _e347.y, _e347.z, _e347.w), vec4<f32>(_e350.x, _e350.y, _e350.z, _e350.w), vec4<f32>(_e353.x, _e353.y, _e353.z, _e353.w), vec4<f32>(_e356.x, _e356.y, _e356.z, _e356.w)) * vec4<f32>(_e378.x, _e378.y, _e378.z, 1f));
    let _e385 = clip[3u];
    if (_e385 <= 0f) {
        let _e387 = seen;
        return _e387;
    }
    let _e388 = clip;
    let _e391 = clip[3u];
    q_2 = (_e388.xyz / vec3(_e391));
    let _e395 = q_2[2u];
    let _e396 = (_e395 < 0f);
    phi_2080_ = _e396;
    if !(_e396) {
        let _e399 = q_2[2u];
        phi_2080_ = (_e399 > 1f);
    }
    let _e402 = phi_2080_;
    phi_2091_ = _e402;
    if !(_e402) {
        let _e404 = q_2;
        phi_2091_ = any((abs(_e404.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e410 = phi_2091_;
    if _e410 {
        let _e411 = seen;
        return _e411;
    }
    let _e412 = q_2;
    uv_4 = ((_e412.xy * 0.5f) + vec2(0.5f));
    let _e418 = uv_4[1u];
    uv_4[1u] = (1f - _e418);
    let _e421 = uv_4;
    let _e422 = edge;
    let _e426 = edge;
    texel_3 = clamp(vec2<i32>((_e421 * f32(_e422))), vec2<i32>(0i, 0i), vec2((_e426 - 1i)));
    let _e431 = q_2[2u];
    let _e432 = edge;
    let _e433 = cell;
    let _e436 = texel_3;
    let _e438 = textureLoad(localShadowMapTexture, ((vec2(_e432) * _e433) + _e436), 0i);
    lit = step(_e431, _e438.x);
    let _e441 = seen;
    let _e442 = lit;
    let _e443 = (*setting);
    return (_e441 * mix(_e442, 1f, fract(_e443)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e226 = (*g);
    let _e227 = (*g);
    let _e230 = (*g);
    let _e232 = (*c_3);
    d = ((1f + (_e226 * _e227)) - ((2f * _e230) * _e232));
    let _e235 = (*g);
    let _e236 = (*g);
    let _e239 = d;
    let _e241 = d;
    return ((1f - (_e235 * _e236)) / ((12.566371f * _e239) * sqrt(_e241)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e229 = (*mean);
    even = length(_e229);
    let _e231 = (*g_1);
    let _e232 = even;
    let _e234 = (*ray_2);
    let _e235 = (*mean);
    let _e238 = even;
    param_18 = (_e231 * _e232);
    param_19 = (-(dot(_e234, _e235)) / max(_e238, 0.000001f));
    let _e241 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e241;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e228 = (*a_2);
    let _e229 = (*b);
    across = cross(_e228, _e229);
    let _e231 = across;
    sine = length(_e231);
    let _e233 = sine;
    if (_e233 > 0.0000001f) {
        let _e235 = across;
        let _e236 = sine;
        let _e237 = (*a_2);
        let _e238 = (*b);
        let _e242 = sine;
        local_13 = (_e235 * ((0.5f * atan2(_e236, dot(_e237, _e238))) / _e242));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e245 = local_13;
    return _e245;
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

    let _e253 = (*axis);
    let _e254 = (*offset);
    ahead = dot(_e253, _e254);
    let _e256 = (*offset);
    let _e257 = (*offset);
    d2_ = dot(_e256, _e257);
    let _e259 = ahead;
    if (_e259 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e261 = (*side_2);
    wide = length(_e261);
    let _e263 = (*rise);
    tall = length(_e263);
    let _e265 = d2_;
    let _e266 = wide;
    let _e267 = wide;
    let _e269 = tall;
    let _e270 = tall;
    if (_e265 > (400f * max((_e266 * _e267), (_e269 * _e270)))) {
        let _e275 = (*offset);
        let _e276 = ahead;
        let _e277 = d2_;
        let _e283 = d2_;
        return (vec4<f32>(_e275.x, _e275.y, _e275.z, (_e276 / _e277)) * inverseSqrt(_e283));
    }
    let _e286 = (*offset);
    let _e287 = (*side_2);
    let _e289 = wide;
    x = (dot(_e286, _e287) / _e289);
    let _e291 = (*offset);
    let _e292 = (*rise);
    let _e294 = tall;
    y = (dot(_e291, _e292) / _e294);
    let _e296 = x;
    let _e297 = wide;
    let _e299 = x;
    let _e300 = wide;
    u = vec2<f32>((_e296 - _e297), (_e299 + _e300));
    let _e303 = y;
    let _e304 = tall;
    let _e306 = y;
    let _e307 = tall;
    v = vec2<f32>((_e303 - _e304), (_e306 + _e307));
    let _e310 = u;
    across_1 = _e310.xyxy;
    let _e312 = v;
    up = _e312.xxyy;
    let _e314 = across_1;
    let _e315 = up;
    let _e317 = ahead;
    let _e318 = across_1;
    let _e319 = across_1;
    let _e321 = up;
    let _e322 = up;
    let _e325 = ahead;
    let _e326 = ahead;
    corner_1 = atan(((_e314 * _e315) / (sqrt((((_e318 * _e319) + (_e321 * _e322)) + vec4((_e325 * _e326)))) * _e317)));
    let _e335 = corner_1[0u];
    let _e337 = corner_1[1u];
    let _e340 = corner_1[2u];
    let _e343 = corner_1[3u];
    angle = max((((_e335 - _e337) - _e340) + _e343), 0.000000001f);
    let _e346 = (*offset);
    let _e347 = (*side_2);
    let _e349 = (*rise);
    a_3 = normalize(((_e346 - _e347) - _e349));
    let _e352 = (*offset);
    let _e353 = (*side_2);
    let _e355 = (*rise);
    b_1 = normalize(((_e352 + _e353) - _e355));
    let _e358 = (*offset);
    let _e359 = (*side_2);
    let _e361 = (*rise);
    c_4 = normalize(((_e358 + _e359) + _e361));
    let _e364 = (*offset);
    let _e365 = (*side_2);
    let _e367 = (*rise);
    d_1 = normalize(((_e364 - _e365) + _e367));
    let _e370 = a_3;
    param_20 = _e370;
    let _e371 = b_1;
    param_21 = _e371;
    let _e372 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e373 = b_1;
    param_22 = _e373;
    let _e374 = c_4;
    param_23 = _e374;
    let _e375 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e377 = c_4;
    param_24 = _e377;
    let _e378 = d_1;
    param_25 = _e378;
    let _e379 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e381 = d_1;
    param_26 = _e381;
    let _e382 = a_3;
    param_27 = _e382;
    let _e383 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e372 + _e375) + _e379) + _e383);
    let _e385 = flow;
    let _e386 = (*axis);
    let _e390 = flow;
    flow = (_e390 * select(1f, -1f, (dot(_e385, _e386) < 0f)));
    let _e392 = flow;
    let _e393 = angle;
    let _e394 = flow;
    let _e398 = (_e392 / vec3(max(_e393, length(_e394))));
    let _e399 = angle;
    let _e400 = (*size_1);
    return vec4<f32>(_e398.x, _e398.y, _e398.z, min((_e399 / _e400), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e229 = (*kind_1);
    if (abs((_e229 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e236 = unnamed.localLights[1i][3u];
    let _e238 = (*i_3);
    let _e242 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e236) + (3i * (_e238 - i32(_e242))));
    let _e247 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e247.y;
    let _e249 = power;
    if (_e249 == 0f) {
        local_14 = 1f;
    } else {
        let _e251 = (*d2_1);
        let _e253 = power;
        local_14 = pow(max(_e251, 0.0001f), _e253);
    }
    let _e255 = local_14;
    return _e255;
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
    var phi_2768_: bool;

    let _e292 = unnamed.localLights[0i][0u];
    if (_e292 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e296 = unnamed.localLights[1i];
    grid = _e296;
    let _e299 = unnamed.localLights[2i];
    slices = _e299;
    let _e300 = (*range);
    let _e302 = slices[0u];
    if (_e300 <= _e302) {
        local_15 = 0i;
    } else {
        let _e304 = (*range);
        let _e306 = slices[0u];
        let _e310 = slices[1u];
        local_15 = i32(floor((log((_e304 / _e306)) * _e310)));
    }
    let _e314 = local_15;
    slice = _e314;
    let _e315 = slice;
    let _e317 = grid[2u];
    if (_e315 >= i32(_e317)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e320 = slice;
    let _e322 = grid[1u];
    let _e326 = (*tile)[1u];
    let _e329 = grid[0u];
    let _e333 = (*tile)[0u];
    cluster = ((((_e320 * i32(_e322)) + _e326) * i32(_e329)) + _e333);
    let _e336 = grid[3u];
    let _e338 = cluster;
    param_29 = (i32(_e336) + (_e338 / 2i));
    let _e341 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e341;
    let _e342 = cluster;
    if ((_e342 & 1i) == 0i) {
        let _e345 = ranges;
        local_16 = _e345.xy;
    } else {
        let _e347 = ranges;
        local_16 = _e347.zw;
    }
    let _e349 = local_16;
    entry = _e349;
    let _e351 = entry[0u];
    first_1 = i32(_e351);
    let _e354 = entry[1u];
    count_1 = i32(_e354);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e356 = k_1;
        let _e357 = count_1;
        if (_e356 < _e357) {
            let _e359 = first_1;
            let _e360 = k_1;
            item = (_e359 + _e360);
            let _e363 = slices[2u];
            let _e365 = item;
            param_30 = (i32(_e363) + (_e365 / 4i));
            let _e368 = lightTexel_u0028_i1_u003b((&param_30));
            let _e369 = item;
            let _e370 = (_e369 & 3i);
            i_4 = i32(select(select(select(_e368[0i], _e368[1i], (1i == _e370)), _e368[2i], (2i == _e370)), _e368[3i], (3i == _e370)));
            let _e386 = i_4;
            param_31 = (4i * _e386);
            let _e388 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e388;
            let _e389 = i_4;
            param_32 = ((4i * _e389) + 1i);
            let _e392 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e392;
            let _e393 = source;
            let _e395 = (*p_4);
            delta = (_e393.xyz - _e395);
            let _e397 = delta;
            let _e398 = delta;
            d2_2 = dot(_e397, _e398);
            let _e401 = source[3u];
            let _e403 = source[3u];
            r2_ = (_e401 * _e403);
            let _e405 = d2_2;
            let _e407 = d2_2;
            let _e408 = r2_;
            if ((_e405 <= 0.00000000000000000001f) || (_e407 >= _e408)) {
                continue;
            }
            let _e411 = delta;
            let _e412 = d2_2;
            toward = (_e411 * inverseSqrt(_e412));
            scattered = 0f;
            let _e415 = d2_2;
            let _e416 = r2_;
            ratio = (_e415 / _e416);
            let _e418 = ratio;
            let _e419 = ratio;
            cutoff = max(0f, (1f - (_e418 * _e419)));
            let _e423 = cutoff;
            let _e424 = cutoff;
            let _e426 = d2_2;
            let _e429 = i_4;
            param_33 = _e429;
            let _e431 = intensity[3u];
            param_34 = _e431;
            let _e432 = d2_2;
            param_35 = _e432;
            let _e433 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e423 * _e424) / max(_e426, 0.01f)) * _e433);
            let _e435 = i_4;
            param_36 = ((4i * _e435) + 3i);
            let _e438 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e438;
            let _e440 = grid[3u];
            let _e442 = i_4;
            let _e446 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e440) + (3i * (_e442 - i32(_e446))));
            let _e452 = intensity[3u];
            if (_e452 > 1.5f) {
                let _e454 = more_1;
                param_37 = _e454;
                let _e455 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e455.z;
            } else {
                local_17 = 0f;
            }
            let _e457 = local_17;
            size_2 = _e457;
            let _e458 = size_2;
            if (_e458 > 0f) {
                let _e460 = i_4;
                param_38 = ((4i * _e460) + 2i);
                let _e463 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e463.xyz;
                let _e465 = delta;
                let _e467 = more_1;
                param_39 = (_e467 + 1i);
                let _e469 = lightTexel_u0028_i1_u003b((&param_39));
                let _e470 = more_1;
                param_40 = (_e470 + 2i);
                let _e472 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e465);
                let _e473 = axis_1;
                param_42 = _e473;
                param_43 = _e469.xyz;
                param_44 = _e472.xyz;
                let _e476 = size_2;
                param_45 = _e476;
                let _e477 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e477;
                let _e479 = glow[3u];
                if (_e479 <= 0f) {
                    continue;
                }
                let _e481 = d2_2;
                let _e484 = glow[3u];
                let _e486 = attenuation;
                attenuation = (_e486 * (max(_e481, 0.01f) * _e484));
                let _e488 = (*g_2);
                param_46 = _e488;
                let _e489 = (*ray_3);
                param_47 = _e489;
                let _e490 = glow;
                param_48 = _e490.xyz;
                let _e492 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e492;
            } else {
                let _e494 = intensity[3u];
                if (_e494 > 0.5f) {
                    let _e496 = i_4;
                    param_49 = ((4i * _e496) + 2i);
                    let _e499 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e499;
                    let _e500 = cone;
                    let _e502 = toward;
                    angle_1 = dot(_e500.xyz, -(_e502));
                    let _e505 = angle_1;
                    let _e507 = cone[3u];
                    if (_e505 <= _e507) {
                        continue;
                    }
                    let _e510 = settings[0u];
                    let _e512 = cone[3u];
                    if (_e510 > _e512) {
                        let _e515 = cone[3u];
                        let _e517 = settings[0u];
                        let _e518 = angle_1;
                        let _e520 = attenuation;
                        attenuation = (_e520 * smoothstep(_e515, _e517, _e518));
                    }
                }
            }
            let _e523 = settings[2u];
            let _e524 = size_2;
            if (_e524 > 0f) {
                let _e526 = scattered;
                local_18 = _e526;
            } else {
                let _e527 = (*ray_3);
                let _e528 = toward;
                let _e530 = (*g_2);
                param_50 = _e530;
                param_51 = dot(_e527, _e528);
                let _e531 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e531;
            }
            let _e532 = local_18;
            let _e534 = attenuation;
            attenuation = (_e534 * (_e523 * _e532));
            let _e536 = attenuation;
            let _e537 = (_e536 > 0f);
            phi_2768_ = _e537;
            if _e537 {
                let _e539 = settings[1u];
                phi_2768_ = (_e539 > 0.5f);
            }
            let _e542 = phi_2768_;
            if _e542 {
                let _e543 = i_4;
                param_52 = _e543;
                let _e545 = settings[1u];
                param_53 = _e545;
                let _e547 = intensity[3u];
                param_54 = _e547;
                let _e548 = source;
                param_55 = _e548.xyz;
                let _e550 = (*p_4);
                param_56 = _e550;
                let _e551 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e552 = attenuation;
                attenuation = (_e552 * _e551);
            }
            let _e554 = intensity;
            let _e556 = attenuation;
            let _e558 = sum;
            sum = (_e558 + (_e554.xyz * _e556));
            continue;
        } else {
            break;
        }
        continuing {
            let _e560 = k_1;
            k_1 = (_e560 + 1i);
        }
    }
    let _e562 = sum;
    return _e562;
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

    let _e246 = unnamed_1.fogData[5i];
    let _e252 = unnamed.weatherData[1i][2u];
    let _e255 = unnamed.weatherData[3i];
    sky = ((_e246.xyz * 3.1415927f) + (_e255.xyz * _e252));
    let _e262 = unnamed_1.fogData[4i][1u];
    if (_e262 > 0f) {
        let _e267 = unnamed_1.fogData[4i][1u];
        let _e269 = (*p_5);
        param_57 = _e269;
        let _e270 = (*t);
        param_58 = _e270;
        let _e271 = (*tile_1);
        param_59 = _e271;
        let _e272 = (*ray_4);
        param_60 = _e272;
        param_61 = 0f;
        let _e273 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e275 = sky;
        sky = (_e275 + (_e273 * (_e267 * 4f)));
    }
    let _e278 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e278, 0f));
    let _e281 = lit_1;
    if (_e281 > 0f) {
        let _e283 = (*p_5);
        param_62 = _e283;
        let _e284 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e285 = (*p_5);
        param_63 = _e285;
        let _e286 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e288 = lit_1;
        lit_1 = (_e288 * (_e284 * _e286));
    }
    let _e290 = (*clouds);
    let _e291 = lit_1;
    if (_e290 && (_e291 > 0f)) {
        let _e294 = (*p_5);
        param_64 = _e294;
        let _e295 = (*l_1);
        param_65 = _e295;
        let _e297 = unnamed.cloudLayer;
        param_66 = _e297;
        let _e299 = unnamed.cloudMap;
        param_67 = _e299;
        let _e300 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e301 = lit_1;
        lit_1 = (_e301 * _e300);
    }
    let _e305 = unnamed.weatherData[20i];
    let _e307 = sky;
    let _e308 = (*sun);
    let _e309 = lit_1;
    let _e313 = unnamed_1.fogData[48i];
    return (_e305.xyz * (_e307 + (_e313.xyz * (_e308 * _e309))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e229 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e229);
    let _e231 = side_3;
    let _e233 = (*at_5);
    (*at_5) = (_e233 & vec2((_e231 - 1i)));
    let _e236 = (*layer_1);
    let _e237 = side_3;
    let _e243 = (*at_5)[0u];
    let _e248 = (*at_5)[1u];
    let _e250 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e236 * (_e237 >> u32(2i)))) + (_e243 >> u32(2i))), _e248), 0i);
    let _e252 = (*at_5)[0u];
    let _e253 = (_e252 & 3i);
    return select(select(select(_e250[0i], _e250[1i], (1i == _e253)), _e250[2i], (2i == _e253)), _e250[3i], (3i == _e253));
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
    var phi_802_: bool;

    let _e244 = (*layer_2);
    if (_e244 == 0i) {
        let _e249 = unnamed.rainMap[2i][2u];
        local_19 = _e249;
    } else {
        let _e253 = unnamed.rainMap[2i][3u];
        local_19 = _e253;
    }
    let _e254 = local_19;
    if (_e254 < 0.5f) {
        return 0f;
    }
    let _e256 = (*layer_2);
    let _e259 = unnamed.rainMap[_e256];
    window = _e259;
    let _e260 = (*p_6);
    let _e262 = window;
    let _e265 = (*p_6)[1u];
    let _e271 = unnamed.rainMap[2i][0u];
    let _e274 = (*n_2);
    at_6 = ((((_e260.xz + (_e262.zw * _e265)) / vec2(_e271)) + (_e274.xz * 1.5f)) - vec2(0.5f));
    let _e281 = (*p_6)[1u];
    let _e285 = unnamed.rainMap[2i][0u];
    let _e288 = (*n_2)[1u];
    height = (_e281 + ((1.5f * _e285) * _e288));
    let _e291 = at_6;
    first_2 = floor(_e291);
    let _e293 = first_2;
    let _e294 = window;
    inside_1 = (_e293 - _e294.xy);
    let _e297 = inside_1;
    let _e299 = any((_e297 < vec2<f32>(0f, 0f)));
    phi_802_ = _e299;
    if !(_e299) {
        let _e301 = inside_1;
        let _e305 = unnamed.rainMap[2i][1u];
        phi_802_ = any((_e301 >= vec2((_e305 - 1f))));
    }
    let _e311 = phi_802_;
    if _e311 {
        return 0f;
    }
    let _e312 = first_2;
    texel_4 = vec2<i32>(_e312);
    let _e314 = at_6;
    let _e315 = first_2;
    f_3 = (_e314 - _e315);
    let _e317 = texel_4;
    param_68 = _e317;
    let _e318 = (*layer_2);
    param_69 = _e318;
    let _e319 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e320 = texel_4;
    param_70 = (_e320 + vec2<i32>(1i, 0i));
    let _e322 = (*layer_2);
    param_71 = _e322;
    let _e323 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e324 = texel_4;
    param_72 = (_e324 + vec2<i32>(0i, 1i));
    let _e326 = (*layer_2);
    param_73 = _e326;
    let _e327 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e328 = texel_4;
    param_74 = (_e328 + vec2<i32>(1i, 1i));
    let _e330 = (*layer_2);
    param_75 = _e330;
    let _e331 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e319, _e323, _e327, _e331);
    let _e333 = above;
    let _e334 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e333 > vec4(_e334)));
    let _e339 = covered[0u];
    let _e341 = covered[1u];
    let _e343 = f_3[0u];
    let _e346 = covered[2u];
    let _e348 = covered[3u];
    let _e350 = f_3[0u];
    let _e353 = f_3[1u];
    return mix(mix(_e339, _e341, _e343), mix(_e346, _e348, _e350), _e353);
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

    let _e237 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e237);
    let _e241 = unnamed.weatherData[2i];
    let _e246 = unnamed.weatherData[3i][3u];
    slant = (_e241.xy / vec2(max(_e246, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e250 = i_5;
        if (_e250 < 8i) {
            let _e252 = i_5;
            let _e253 = count_2;
            if (_e252 >= _e253) {
                break;
            }
            let _e255 = i_5;
            let _e260 = unnamed.weatherData[(4i + (2i * _e255))];
            lo = _e260.xyz;
            let _e262 = i_5;
            let _e267 = unnamed.weatherData[(5i + (2i * _e262))];
            hi = _e267.xyz;
            let _e270 = lo[1u];
            let _e272 = (*p_7)[1u];
            h_1 = (_e270 - _e272);
            let _e274 = h_1;
            if (_e274 < 0f) {
                continue;
            }
            let _e276 = (*p_7);
            let _e278 = slant;
            let _e279 = h_1;
            q_3 = (_e276.xz - (_e278 * _e279));
            let _e283 = q_3[0u];
            let _e285 = lo[0u];
            let _e288 = hi[0u];
            let _e290 = q_3[0u];
            let _e294 = q_3[1u];
            let _e296 = lo[2u];
            let _e299 = hi[2u];
            let _e301 = q_3[1u];
            inside_2 = min(min((_e283 - _e285), (_e288 - _e290)), min((_e294 - _e296), (_e299 - _e301)));
            let _e305 = h_1;
            edge_1 = (0.08f + (0.03f * _e305));
            let _e308 = cover;
            let _e309 = edge_1;
            let _e311 = edge_1;
            let _e312 = inside_2;
            cover = max(_e308, smoothstep(-(_e309), _e311, _e312));
            continue;
        } else {
            break;
        }
        continuing {
            let _e315 = i_5;
            i_5 = (_e315 + 1i);
        }
    }
    let _e317 = cover;
    return _e317;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e229 = (*p_8);
    param_76 = _e229;
    let _e230 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e231 = (*p_8);
    param_77 = _e231;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e232 = (*layer_3);
    param_79 = _e232;
    let _e233 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e230, _e233);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e225 = (*p_9);
    a_4 = fract((_e225.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e229 = a_4;
    let _e230 = a_4;
    let _e235 = a_4;
    a_4 = (_e235 + vec3(dot(_e229, (_e230.yzx + vec3(33.33f)))));
    let _e239 = a_4[0u];
    let _e241 = a_4[1u];
    let _e244 = a_4[2u];
    return fract(((_e239 + _e241) * _e244));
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
    var phi_3491_: bool;
    var phi_3634_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e301 = unnamed.weatherData[21i][0u];
    rain = _e301;
    let _e305 = unnamed.weatherData[21i][1u];
    snow = _e305;
    let _e306 = (*ray_5);
    let _e308 = (*ray_5);
    flat2_ = dot(_e306.xz, _e308.xz);
    let _e311 = rain;
    let _e312 = snow;
    let _e315 = flat2_;
    if (((_e311 + _e312) <= 0f) || (_e315 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e318 = flat2_;
    flatLength = sqrt(_e318);
    let _e321 = (*ray_5)[2u];
    let _e323 = (*ray_5)[0u];
    angle_2 = atan2(_e321, _e323);
    let _e326 = (*ray_5)[2u];
    let _e329 = (*ray_5)[0u];
    let _e331 = flatLength;
    tangent = (vec2<f32>(-(_e326), _e329) / vec2(_e331));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e334 = layer_4;
        if (_e334 < 6i) {
            let _e336 = layer_4;
            radius = (1.5f * exp2(f32(_e336)));
            let _e340 = radius;
            let _e341 = flatLength;
            t_1 = (_e340 / _e341);
            let _e343 = t_1;
            let _e344 = (*dist);
            if (_e343 >= _e344) {
                break;
            }
            let _e346 = (*eye);
            let _e347 = (*ray_5);
            let _e348 = t_1;
            p_10 = (_e346 + (_e347 * _e348));
            let _e351 = angle_2;
            let _e352 = radius;
            u_1 = (_e351 * _e352);
            let _e354 = layer_4;
            seed = (f32(_e354) * 13.7f);
            let _e358 = p_10[1u];
            let _e360 = (*eye)[1u];
            let _e364 = unnamed.weatherData[2i];
            let _e366 = tangent;
            lean = ((_e358 - _e360) * dot(_e364.xy, _e366));
            let _e370 = p_10[1u];
            let _e372 = (*eye)[1u];
            let _e376 = unnamed.weatherData[2i];
            let _e378 = (*ray_5);
            let _e382 = flatLength;
            let _e383 = radius;
            turn = (((_e370 - _e372) * dot(_e376.xy, _e378.xz)) / (_e382 * _e383));
            let _e386 = covered_1;
            let _e388 = (*clearing);
            let _e390 = t_1;
            let _e391 = (*limit);
            seen_1 = ((1f - _e386) * pow(max(_e388, 0.000001f), min((_e390 / _e391), 1f)));
            let _e396 = rain;
            if (_e396 > 0f) {
                let _e398 = radius;
                let _e400 = radius;
                around = floor(((6.2831855f * _e398) / (0.09f + (0.02f * _e400))));
                let _e405 = radius;
                let _e407 = around;
                width = ((6.2831855f * _e405) / _e407);
                let _e409 = u_1;
                let _e410 = lean;
                let _e413 = width;
                x_1 = ((_e409 + (_e410 / 9f)) / _e413);
                let _e415 = x_1;
                let _e416 = floor(_e415);
                let _e417 = around;
                column = (_e416 - (floor((_e416 / _e417)) * _e417));
                let _e423 = p_10[1u];
                let _e424 = (*time_1);
                let _e428 = column;
                let _e429 = seed;
                param_80 = vec2<f32>(_e428, (_e429 + 5.3f));
                let _e432 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e423 + (9f * _e424)) / 1.2f) + _e432);
                let _e434 = column;
                let _e435 = y_1;
                let _e438 = seed;
                cell_1 = (vec2<f32>(_e434, floor(_e435)) + vec2(_e438));
                let _e441 = cell_1;
                param_81 = _e441;
                let _e442 = hash21_u0028_vf2_u003b((&param_81));
                let _e443 = rain;
                if (_e442 < _e443) {
                    let _e445 = radius;
                    real = (0.0015f + (0.0005f * _e445));
                    let _e448 = real;
                    let _e449 = (*pixelAngle);
                    let _e450 = t_1;
                    let _e453 = width;
                    drawn = min(max(_e448, (_e449 * _e450)), (0.2f * _e453));
                    let _e456 = x_1;
                    let _e459 = cell_1;
                    param_82 = (_e459 + vec2(3.1f));
                    let _e462 = hash21_u0028_vf2_u003b((&param_82));
                    let _e466 = width;
                    let _e468 = drawn;
                    across_2 = ((abs(((fract(_e456) - 0.2f) - (0.6f * _e462))) * _e466) / _e468);
                    let _e470 = y_1;
                    let _e472 = cell_1;
                    param_83 = (_e472 + vec2(7.7f));
                    let _e475 = hash21_u0028_vf2_u003b((&param_83));
                    along = (((fract(_e470) - (_e475 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e480 = across_2;
                    let _e483 = along;
                    let _e485 = along;
                    let _e490 = real;
                    let _e491 = drawn;
                    a_5 = ((max((1f - _e480), 0f) * clamp(((5f * _e483) * (1f - _e485)), 0f, 1f)) * min((_e490 / _e491), 1f));
                    let _e495 = cell_1;
                    param_84 = (_e495 + vec2(11.9f));
                    let _e498 = hash21_u0028_vf2_u003b((&param_84));
                    let _e501 = radius;
                    let _e503 = (*dist);
                    let _e504 = t_1;
                    let _e508 = turn;
                    let _e514 = a_5;
                    a_5 = (_e514 * (((0.3f * (0.5f + _e498)) * smoothstep(0f, (0.1f * _e501), (_e503 - _e504))) * smoothstep(0.1f, 0.4f, abs((1f - (_e508 / 9f))))));
                    let _e516 = a_5;
                    let _e517 = (_e516 > 0f);
                    phi_3491_ = _e517;
                    if _e517 {
                        let _e518 = p_10;
                        param_85 = _e518;
                        param_86 = 0i;
                        let _e519 = airCover_u0028_vf3_u003b_i1_u003b((&param_85), (&param_86));
                        phi_3491_ = (_e519 <= 0.5f);
                    }
                    let _e522 = phi_3491_;
                    if _e522 {
                        let _e523 = a_5;
                        let _e524 = seen_1;
                        let _e526 = p_10;
                        param_87 = _e526;
                        let _e527 = t_1;
                        param_88 = _e527;
                        let _e528 = (*ray_5);
                        param_89 = _e528;
                        let _e529 = (*l_2);
                        param_90 = _e529;
                        let _e530 = (*time_1);
                        param_91 = _e530;
                        let _e531 = (*tile_2);
                        param_92 = _e531;
                        let _e532 = (*clouds_1);
                        param_93 = _e532;
                        param_94 = 0.6f;
                        let _e533 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                        let _e535 = (*glow_1);
                        (*glow_1) = (_e535 + (_e533 * (_e523 * _e524)));
                    }
                }
            }
            let _e537 = snow;
            let _e539 = layer_4;
            if ((_e537 > 0f) && (_e539 < 4i)) {
                fall = 1.4f;
                let _e542 = u_1;
                let _e543 = lean;
                let _e544 = fall;
                x_2 = (_e542 + (_e543 / _e544));
                let _e548 = p_10[1u];
                let _e549 = fall;
                let _e550 = (*time_1);
                y_2 = (_e548 + (_e549 * _e550));
                let _e553 = x_2;
                let _e554 = y_2;
                let _e559 = seed;
                cell_2 = ((floor((vec2<f32>(_e553, _e554) / vec2(0.35f))) + vec2(_e559)) + vec2(41f));
                let _e564 = cell_2;
                param_95 = _e564;
                let _e565 = hash21_u0028_vf2_u003b((&param_95));
                let _e566 = snow;
                if (_e565 < _e566) {
                    let _e568 = x_2;
                    let _e569 = y_2;
                    let _e576 = cell_2;
                    param_96 = (_e576 + vec2(1.3f));
                    let _e579 = hash21_u0028_vf2_u003b((&param_96));
                    let _e580 = cell_2;
                    param_97 = (_e580 + vec2(9.1f));
                    let _e583 = hash21_u0028_vf2_u003b((&param_97));
                    center = (((floor((vec2<f32>(_e568, _e569) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e579, _e583) * 0.6f)) * 0.35f);
                    let _e588 = (*time_1);
                    let _e590 = cell_2;
                    param_98 = (_e590 + vec2(4.4f));
                    let _e593 = hash21_u0028_vf2_u003b((&param_98));
                    let _e599 = center[0u];
                    center[0u] = (_e599 + (0.06f * sin(((_e588 * 1.7f) + (6.28f * _e593)))));
                    let _e602 = x_2;
                    let _e603 = y_2;
                    let _e605 = center;
                    let _e608 = radius;
                    r = (length((vec2<f32>(_e602, _e603) - _e605)) / (0.012f + (0.004f * _e608)));
                    let _e612 = r;
                    let _e616 = turn;
                    let _e617 = fall;
                    a_6 = (((1f - smoothstep(0.5f, 1f, _e612)) * 0.85f) * smoothstep(0.1f, 0.4f, abs((1f - (_e616 / _e617)))));
                    let _e623 = a_6;
                    let _e624 = (_e623 > 0f);
                    phi_3634_ = _e624;
                    if _e624 {
                        let _e625 = p_10;
                        param_99 = _e625;
                        param_100 = 1i;
                        let _e626 = airCover_u0028_vf3_u003b_i1_u003b((&param_99), (&param_100));
                        phi_3634_ = (_e626 <= 0.5f);
                    }
                    let _e629 = phi_3634_;
                    if _e629 {
                        let _e630 = a_6;
                        let _e631 = covered_1;
                        let _e635 = p_10;
                        param_101 = _e635;
                        let _e636 = t_1;
                        param_102 = _e636;
                        let _e637 = (*ray_5);
                        param_103 = _e637;
                        let _e638 = (*l_2);
                        param_104 = _e638;
                        let _e639 = (*time_1);
                        param_105 = _e639;
                        let _e640 = (*tile_2);
                        param_106 = _e640;
                        let _e641 = (*clouds_1);
                        param_107 = _e641;
                        param_108 = 1f;
                        let _e642 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108));
                        let _e644 = sum_1;
                        sum_1 = (_e644 + (_e642 * ((_e630 * (1f - _e631)) * 0.9f)));
                        let _e646 = a_6;
                        let _e647 = covered_1;
                        let _e650 = covered_1;
                        covered_1 = (_e650 + (_e646 * (1f - _e647)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e652 = layer_4;
            layer_4 = (_e652 + 1i);
        }
    }
    let _e654 = sum_1;
    let _e655 = covered_1;
    return vec4<f32>(_e654.x, _e654.y, _e654.z, _e655);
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

    let _e238 = (*p_11)[1u];
    let _e242 = unnamed_1.fogData[6i][0u];
    let _e247 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e238 - _e242) / _e247);
    let _e249 = h_2;
    let _e251 = h_2;
    if ((_e249 <= 0f) || (_e251 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e255 = (*p_11)[0u];
    let _e259 = unnamed_1.fogData[7i][0u];
    let _e262 = (*p_11)[1u];
    let _e266 = unnamed_1.fogData[6i][0u];
    let _e269 = (*p_11)[2u];
    let _e273 = unnamed_1.fogData[7i][1u];
    let _e279 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e255 - _e259), (_e262 - _e266), (_e269 - _e273)) / vec3(_e279));
    let _e282 = q_4;
    let _e284 = (_e282.xz * 0.23f);
    let _e288 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e284.x, _e284.y, 0.13f), 0f);
    let _e291 = q_4;
    let _e294 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e291.xz) * 0.57f);
    let _e298 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e294.x, _e294.y, 0.71f), 0f);
    field = ((0.62f * _e288.w) + (0.38f * _e298.w));
    let _e302 = field;
    let _e306 = unnamed_1.fogData[50i][0u];
    let _e311 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e302 - _e306) * _e311), 0f, 1f);
    let _e314 = place;
    if (_e314 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e316 = place;
    let _e320 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e316 * mix(0.25f, 0.75f, _e320)));
    let _e324 = h_2;
    let _e325 = top;
    y_3 = (_e324 / _e325);
    let _e327 = y_3;
    if (_e327 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e332 = unnamed_1.fogData[49i][0u];
    let _e334 = h_2;
    spread = (smoothstep(0.55f, 1f, _e332) * smoothstep(0.6f, 0.85f, _e334));
    let _e337 = h_2;
    let _e341 = unnamed_1.fogData[49i][0u];
    let _e346 = unnamed_1.fogData[49i][0u];
    let _e348 = q_4;
    let _e350 = (_e348.xz * 0.9f);
    let _e354 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e350.x, _e350.y, 0.37f), 0f);
    fold = (_e337 - (((0.1f * _e341) * _e346) * _e354.x));
    let _e358 = place;
    let _e360 = spread;
    let _e361 = place;
    let _e364 = y_3;
    let _e365 = y_3;
    let _e372 = unnamed_1.fogData[49i][0u];
    let _e377 = unnamed_1.fogData[49i][0u];
    let _e380 = fold;
    body = ((mix(sqrt(_e358), 1f, (_e360 * _e361)) * (1f - (_e364 * _e365))) * smoothstep(0f, (0.05f + ((0.12f * _e372) * _e377)), _e380));
    let _e383 = body;
    if (_e383 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e388 = unnamed_1.fogData[49i][1u];
    let _e391 = q_4[1u];
    q_4[1u] = (_e391 - (0.1f * _e388));
    let _e394 = body;
    let _e395 = q_4;
    let _e397 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e395 * 0.62f), 0f);
    left = (_e394 - (0.7f * (1f - _e397.x)));
    let _e402 = left;
    if (_e402 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e404 = (*detail);
    if (_e404 > 0i) {
        let _e406 = (*detail);
        if (_e406 > 1i) {
            let _e408 = q_4;
            let _e410 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e408 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e410.y);
        } else {
            local_20 = 0.45f;
        }
        let _e413 = local_20;
        let _e415 = left;
        left = (_e415 - (0.3f * _e413));
    }
    let _e420 = unnamed_1.fogData[6i][3u];
    let _e421 = left;
    let _e428 = unnamed_1.fogData[49i][0u];
    let _e431 = h_2;
    density = ((_e420 * clamp((7f * _e421), 0f, 1f)) * mix((0.6f - (0.35f * _e428)), 1f, smoothstep(0f, 0.3f, _e431)));
    let _e435 = density;
    let _e440 = unnamed_1.fogData[6i][3u];
    let _e444 = unnamed_1.fogData[6i][1u];
    let _e446 = top;
    let _e447 = h_2;
    let _e450 = place;
    return vec2<f32>(max(_e435, 0f), (((_e440 * _e444) * (_e446 - _e447)) * _e450));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e226 = (*g_3);
    let _e227 = (*g_3);
    let _e230 = (*g_3);
    let _e232 = (*c_5);
    d_2 = ((1f + (_e226 * _e227)) - ((2f * _e230) * _e232));
    let _e235 = (*g_3);
    let _e236 = (*g_3);
    let _e239 = d_2;
    let _e241 = d_2;
    return ((1f - (_e235 * _e236)) / ((12.566371f * _e239) * sqrt(_e241)));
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

    let _e276 = unnamed_1.fogData[1i];
    let _e280 = unnamed_1.fogData[1i];
    if (dot(_e276.xyz, _e280.xyz) > 0.000000000001f) {
        let _e286 = unnamed_1.fogData[1i];
        local_21 = normalize(_e286.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e289 = local_21;
    l_3 = _e289;
    let _e293 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e293)));
    let _e297 = (*ray_6);
    let _e298 = l_3;
    facing = dot(_e297, _e298);
    let _e301 = l_3[1u];
    if (_e301 > 0f) {
        let _e306 = unnamed_1.fogData[4i][0u];
        let _e310 = unnamed_1.fogData[48i];
        let _e314 = l_3[1u];
        local_22 = ((_e310.xyz * (3.1415927f * _e306)) * smoothstep(0f, 0.02f, _e314));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e317 = local_22;
    sun_1 = _e317;
    let _e319 = (*span)[1u];
    let _e321 = (*span)[0u];
    reach = (_e319 - _e321);
    let _e324 = (*span)[1u];
    let _e326 = (*span)[0u];
    let _e328 = (*span)[1u];
    ratio_1 = clamp((_e324 / max(_e326, (0.02f * _e328))), 1.01f, 50f);
    let _e334 = (*span)[0u];
    let _e335 = reach;
    let _e336 = ratio_1;
    behind = (_e334 - (_e335 / (_e336 - 1f)));
    let _e340 = ratio_1;
    let _e341 = steps;
    grow = (pow(_e340, (1f / _e341)) - 1f);
    let _e346 = (*span)[0u];
    let _e347 = (*offset_1);
    let _e349 = (*span)[0u];
    let _e350 = behind;
    let _e353 = grow;
    t_2 = (_e346 + ((_e347 * (_e349 - _e350)) * _e353));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_109 = 0.78f;
    let _e356 = facing;
    param_110 = _e356;
    let _e357 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_109), (&param_110));
    param_111 = -0.25f;
    let _e359 = facing;
    param_112 = _e359;
    let _e360 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
    param_113 = 0.4f;
    let _e363 = facing;
    param_114 = _e363;
    let _e364 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_113), (&param_114));
    param_115 = -0.12f;
    let _e366 = facing;
    param_116 = _e366;
    let _e367 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_115), (&param_116));
    round_ = vec3<f32>(((0.68f * _e357) + (0.32f * _e360)), ((0.68f * _e364) + (0.32f * _e367)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e371 = k_2;
        if (_e371 < 640i) {
            let _e373 = t_2;
            let _e375 = (*span)[1u];
            let _e377 = clear;
            if ((_e373 >= _e375) || (_e377 < 0.01f)) {
                break;
            }
            let _e380 = t_2;
            let _e381 = behind;
            let _e383 = grow;
            dt = ((_e380 - _e381) * _e383);
            let _e385 = (*eye_1);
            let _e386 = (*ray_6);
            let _e387 = t_2;
            p_12 = (_e385 + (_e386 * _e387));
            let _e390 = inside_3;
            if (_e390 == 0i) {
                let _e392 = p_12;
                param_117 = _e392;
                param_118 = 0i;
                let _e393 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_117), (&param_118));
                if (_e393.x <= 0f) {
                    let _e396 = dt;
                    let _e397 = t_2;
                    t_2 = (_e397 + _e396);
                } else {
                    inside_3 = 8i;
                    let _e399 = t_2;
                    let _e400 = dt;
                    let _e404 = (*span)[0u];
                    let _e405 = (*offset_1);
                    let _e407 = dt;
                    t_2 = max((_e399 - (0.75f * _e400)), (_e404 + ((_e405 * 0.25f) * _e407)));
                }
                continue;
            }
            let _e411 = dt;
            let _e414 = (*span)[1u];
            let _e415 = t_2;
            dt = min((0.25f * _e411), (_e414 - _e415));
            let _e418 = t_2;
            let _e419 = behind;
            let _e422 = grow;
            let _e424 = t_2;
            t_2 = (_e424 + ((0.25f * (_e418 - _e419)) * _e422));
            let _e426 = p_12;
            param_119 = _e426;
            param_120 = 2i;
            let _e427 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_119), (&param_120));
            here = _e427;
            let _e429 = here[0u];
            density_1 = _e429;
            let _e430 = density_1;
            if (_e430 > 0f) {
                local_23 = 8i;
            } else {
                let _e432 = inside_3;
                local_23 = (_e432 - 1i);
            }
            let _e434 = local_23;
            inside_3 = _e434;
            let _e435 = density_1;
            if (_e435 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e440 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e440);
            let _e443 = sun_1[0u];
            let _e445 = sun_1[1u];
            let _e448 = sun_1[2u];
            if (((_e443 + _e445) + _e448) > 0f) {
                n_3 = 0i;
                loop {
                    let _e451 = n_3;
                    if (_e451 < 6i) {
                        let _e453 = p_12;
                        let _e454 = l_3;
                        let _e455 = at_7;
                        let _e456 = stride;
                        let _e461 = n_3;
                        param_121 = (_e453 + (_e454 * (_e455 + (0.5f * _e456))));
                        param_122 = select(1i, 2i, (_e461 < 2i));
                        let _e464 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_121), (&param_122));
                        let _e466 = stride;
                        let _e468 = depth_2;
                        depth_2 = (_e468 + (_e464.x * _e466));
                        let _e470 = stride;
                        let _e471 = at_7;
                        at_7 = (_e471 + _e470);
                        let _e473 = stride;
                        stride = (_e473 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e475 = n_3;
                        n_3 = (_e475 + 1i);
                    }
                }
            }
            let _e477 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e477))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e482 = sun_1;
            let _e483 = beam;
            let _e484 = round_;
            lit_2 = (_e482 * dot(_e483, _e484));
            let _e489 = unnamed_1.fogData[5i];
            let _e493 = unnamed_1.fogData[52i];
            let _e497 = here[1u];
            let _e503 = lit_2;
            lit_2 = (_e503 + ((_e489.xyz + _e493.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e497))))));
            let _e505 = density_1;
            let _e507 = dt;
            pass_ = exp((-(_e505) * _e507));
            let _e510 = clear;
            let _e511 = pass_;
            share_2 = (_e510 * (1f - _e511));
            let _e514 = share_2;
            let _e515 = lit_2;
            let _e517 = light_1;
            light_1 = (_e517 + (_e515 * _e514));
            let _e519 = share_2;
            let _e520 = p_12;
            let _e521 = (*eye_1);
            let _e524 = far;
            far = (_e524 + (_e519 * distance(_e520, _e521)));
            let _e526 = pass_;
            let _e527 = clear;
            clear = (_e527 * _e526);
            continue;
        } else {
            break;
        }
        continuing {
            let _e529 = k_2;
            k_2 = (_e529 + 1i);
        }
    }
    let _e531 = clear;
    cover_1 = (1f - _e531);
    let _e533 = cover_1;
    if (_e533 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e535 = far;
    let _e536 = cover_1;
    let _e541 = unnamed_1.fogData[49i][2u];
    away = ((_e535 / _e536) / _e541);
    let _e543 = away;
    let _e545 = away;
    let _e548 = away;
    seen_2 = (exp(((-6f * _e543) * _e545)) * (1f - smoothstep(0.75f, 1f, _e548)));
    let _e552 = light_1;
    let _e553 = seen_2;
    let _e554 = (_e552 * _e553);
    let _e555 = cover_1;
    let _e556 = seen_2;
    return vec4<f32>(_e554.x, _e554.y, _e554.z, (1f - (_e555 * _e556)));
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

    let _e236 = textureDimensions(cloudImageTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e236));
    let _e239 = (*uv_5);
    let _e240 = size_3;
    at_8 = ((_e239 * _e240) - vec2(0.5f));
    let _e244 = at_8;
    f_4 = fract(_e244);
    let _e246 = f_4;
    let _e247 = at_8;
    at_8 = (_e247 - _e246);
    let _e249 = f_4;
    g_4 = (vec2(1f) - _e249);
    let _e252 = g_4;
    let _e253 = g_4;
    let _e255 = g_4;
    a_7 = (((_e252 * _e253) * _e255) / vec2(6f));
    let _e259 = f_4;
    let _e261 = f_4;
    let _e263 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e259 * 0.5f) * _e261) * (vec2(2f) - _e263)));
    let _e269 = f_4;
    let _e270 = f_4;
    let _e272 = f_4;
    d_3 = (((_e269 * _e270) * _e272) / vec2(6f));
    let _e276 = a_7;
    let _e279 = b_2;
    let _e281 = d_3;
    c_6 = (((vec2(1f) - _e276) - _e279) - _e281);
    let _e283 = a_7;
    let _e284 = b_2;
    low = (_e283 + _e284);
    let _e286 = c_6;
    let _e287 = d_3;
    high = (_e286 + _e287);
    let _e289 = at_8;
    let _e292 = b_2;
    let _e293 = low;
    let _e296 = size_3;
    first_3 = (((_e289 - vec2(0.5f)) + (_e292 / _e293)) / _e296);
    let _e298 = at_8;
    let _e301 = d_3;
    let _e302 = high;
    let _e305 = size_3;
    second = (((_e298 + vec2(1.5f)) + (_e301 / _e302)) / _e305);
    let _e308 = low[1u];
    let _e310 = low[0u];
    let _e311 = first_3;
    let _e312 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e311, 0f);
    let _e315 = high[0u];
    let _e317 = second[0u];
    let _e319 = first_3[1u];
    let _e321 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e317, _e319), 0f);
    let _e326 = high[1u];
    let _e328 = low[0u];
    let _e330 = first_3[0u];
    let _e332 = second[1u];
    let _e334 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e330, _e332), 0f);
    let _e337 = high[0u];
    let _e338 = second;
    let _e339 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e338, 0f);
    return ((((_e312 * _e310) + (_e321 * _e315)) * _e308) + (((_e334 * _e328) + (_e339 * _e337)) * _e326));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e233 = unnamed_1.fogData[6i][0u];
    let _e235 = (*eye_2)[1u];
    low_1 = (_e233 - _e235);
    let _e237 = low_1;
    let _e241 = unnamed_1.fogData[6i][1u];
    high_1 = (_e237 + _e241);
    let _e244 = (*ray_7)[1u];
    if (abs(_e244) < 0.00001f) {
        let _e247 = low_1;
        let _e249 = high_1;
        if ((_e247 < 0f) && (_e249 > 0f)) {
            let _e255 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e255);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e257 = local_24;
        return _e257;
    }
    let _e258 = low_1;
    let _e260 = (*ray_7)[1u];
    a_8 = (_e258 / _e260);
    let _e262 = high_1;
    let _e264 = (*ray_7)[1u];
    b_3 = (_e262 / _e264);
    let _e266 = a_8;
    let _e267 = b_3;
    let _e270 = a_8;
    let _e271 = b_3;
    let _e276 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e266, _e267), 0f), min(max(_e270, _e271), _e276));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;

    let _e230 = (*p_13);
    q_5 = floor(_e230);
    let _e232 = (*p_13);
    f_5 = fract(_e232);
    let _e234 = f_5;
    let _e235 = f_5;
    let _e237 = f_5;
    f_5 = ((_e234 * _e235) * (vec2(3f) - (_e237 * 2f)));
    let _e242 = q_5;
    param_123 = _e242;
    let _e243 = hash21_u0028_vf2_u003b((&param_123));
    let _e244 = q_5;
    param_124 = (_e244 + vec2<f32>(1f, 0f));
    let _e246 = hash21_u0028_vf2_u003b((&param_124));
    let _e248 = f_5[0u];
    let _e250 = q_5;
    param_125 = (_e250 + vec2<f32>(0f, 1f));
    let _e252 = hash21_u0028_vf2_u003b((&param_125));
    let _e253 = q_5;
    param_126 = (_e253 + vec2<f32>(1f, 1f));
    let _e255 = hash21_u0028_vf2_u003b((&param_126));
    let _e257 = f_5[0u];
    let _e260 = f_5[1u];
    return mix(mix(_e243, _e246, _e248), mix(_e252, _e255, _e257), _e260);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e225 = (*v_1);
    let _e226 = (*q_6);
    let _e228 = (*q_6);
    let _e230 = (*v_1);
    let _e233 = (*q_6)[3u];
    let _e234 = (*v_1);
    return (_e225 + (cross(_e226.xyz, (cross(_e228.xyz, _e230) + (_e234 * _e233))) * 2f));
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

    let _e240 = (*v_2);
    let _e246 = unnamed_1.fogData[((8i + (5i * _e240)) + 0i)];
    sphere = _e246;
    let _e247 = (*v_2);
    let _e253 = unnamed_1.fogData[((8i + (5i * _e247)) + 2i)];
    motion = _e253;
    let _e254 = (*v_2);
    let _e260 = unnamed_1.fogData[((8i + (5i * _e254)) + 4i)];
    box = _e260;
    let _e261 = (*p_14);
    let _e262 = sphere;
    local_25 = (_e261 - _e262.xyz);
    let _e265 = local_25;
    let _e266 = local_25;
    let _e269 = sphere[3u];
    let _e271 = sphere[3u];
    r2_1 = (dot(_e265, _e266) / (_e269 * _e271));
    let _e274 = (*v_2);
    let _e281 = unnamed_1.fogData[((8i + (5i * _e274)) + 1i)][3u];
    density_2 = _e281;
    let _e282 = r2_1;
    let _e284 = density_2;
    if ((_e282 >= 1f) || (_e284 <= 0f)) {
        return 0f;
    }
    let _e288 = box[0u];
    if (_e288 > 0f) {
        let _e290 = box;
        let _e292 = (*v_2);
        let _e298 = unnamed_1.fogData[((8i + (5i * _e292)) + 3i)];
        param_127 = _e298;
        let _e299 = local_25;
        param_128 = _e299;
        let _e300 = turn_u0028_vf4_u003b_vf3_u003b((&param_127), (&param_128));
        inside_4 = (_e290.xyz - abs(_e300));
        let _e303 = inside_4;
        if any((_e303 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e306 = box;
        let _e309 = box[3u];
        let _e314 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e306.xyz, vec3(_e309)), vec3(0.000001f)), _e314);
        let _e317 = edge_2[0u];
        let _e319 = edge_2[1u];
        let _e322 = edge_2[2u];
        let _e324 = density_2;
        density_2 = (_e324 * ((_e317 * _e319) * _e322));
    } else {
        let _e326 = r2_1;
        let _e328 = r2_1;
        let _e331 = density_2;
        density_2 = (_e331 * ((1f - _e326) * (1f - _e328)));
    }
    let _e334 = motion[3u];
    if (_e334 > 0f) {
        let _e336 = local_25;
        let _e337 = motion;
        let _e339 = (*time_2);
        let _e343 = sphere[3u];
        w = ((_e336 - (_e337.xyz * _e339)) * (3f / _e343));
        let _e346 = w;
        param_129 = (_e346.xz + vec2(1.7f));
        let _e350 = noise2_u0028_vf2_u003b((&param_129));
        let _e351 = w;
        param_130 = ((_e351.xy * 1.3f) + vec2(4.1f));
        let _e356 = noise2_u0028_vf2_u003b((&param_130));
        billow = (0.5f * (_e350 + _e356));
        let _e359 = billow;
        let _e363 = motion[3u];
        let _e365 = density_2;
        density_2 = (_e365 * mix(1f, (0.3f + (1.4f * _e359)), _e363));
    }
    let _e367 = density_2;
    return _e367;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_4: vec3<f32>;
    var from_: vec3<f32>;
    var param_131: vec4<f32>;
    var param_132: vec3<f32>;
    var along_1: vec3<f32>;
    var param_133: vec4<f32>;
    var param_134: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near: vec3<f32>;
    var far_1: vec3<f32>;

    let _e238 = (*v_3);
    let _e244 = unnamed_1.fogData[((8i + (5i * _e238)) + 4i)];
    size_4 = _e244.xyz;
    let _e246 = (*v_3);
    let _e250 = (*eye_3);
    let _e251 = (*v_3);
    let _e257 = unnamed_1.fogData[((8i + (5i * _e251)) + 0i)];
    let _e262 = unnamed_1.fogData[((8i + (5i * _e246)) + 3i)];
    param_131 = _e262;
    param_132 = (_e250 - _e257.xyz);
    let _e263 = turn_u0028_vf4_u003b_vf3_u003b((&param_131), (&param_132));
    from_ = _e263;
    let _e264 = (*v_3);
    let _e270 = unnamed_1.fogData[((8i + (5i * _e264)) + 3i)];
    param_133 = _e270;
    let _e271 = (*ray_8);
    param_134 = _e271;
    let _e272 = turn_u0028_vf4_u003b_vf3_u003b((&param_133), (&param_134));
    along_1 = _e272;
    let _e273 = along_1;
    let _e274 = along_1;
    along_1 = select(_e273, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e274) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e278 = size_4;
    let _e280 = from_;
    let _e282 = along_1;
    a_9 = ((-(_e278) - _e280) / _e282);
    let _e284 = size_4;
    let _e285 = from_;
    let _e287 = along_1;
    b_4 = ((_e284 - _e285) / _e287);
    let _e289 = a_9;
    let _e290 = b_4;
    near = min(_e289, _e290);
    let _e292 = a_9;
    let _e293 = b_4;
    far_1 = max(_e292, _e293);
    let _e296 = near[0u];
    let _e298 = near[1u];
    let _e301 = near[2u];
    let _e305 = far_1[0u];
    let _e307 = far_1[1u];
    let _e310 = far_1[2u];
    let _e311 = (*limit_1);
    return vec2<f32>(max(max(_e296, _e298), max(_e301, 0f)), min(min(_e305, _e307), min(_e310, _e311)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_135: i32;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: f32;

    let _e234 = (*limit_2);
    span_1 = vec2<f32>(_e234, 0f);
    v_4 = 0i;
    loop {
        let _e236 = v_4;
        if (_e236 < 8i) {
            let _e238 = v_4;
            let _e239 = (*volumes);
            if (_e238 >= _e239) {
                break;
            }
            let _e241 = v_4;
            let _e248 = unnamed_1.fogData[((8i + (5i * _e241)) + 4i)][0u];
            if (_e248 <= 0f) {
                continue;
            }
            let _e250 = v_4;
            param_135 = _e250;
            let _e251 = (*eye_4);
            param_136 = _e251;
            let _e252 = (*ray_9);
            param_137 = _e252;
            let _e253 = (*limit_2);
            param_138 = _e253;
            let _e254 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_135), (&param_136), (&param_137), (&param_138));
            part_1 = _e254;
            let _e256 = part_1[1u];
            let _e258 = part_1[0u];
            if (_e256 > _e258) {
                let _e261 = span_1[0u];
                let _e263 = part_1[0u];
                let _e266 = span_1[1u];
                let _e268 = part_1[1u];
                span_1 = vec2<f32>(min(_e261, _e263), max(_e266, _e268));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e271 = v_4;
            v_4 = (_e271 + 1i);
        }
    }
    let _e273 = span_1;
    return _e273;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_1: f32;
    var rise_1: f32;
    var to: f32;
    var a_10: f32;
    var local_26: f32;
    var b_5: f32;
    var local_27: f32;

    let _e237 = unnamed_1.fogData[3i][1u];
    k_3 = _e237;
    let _e239 = (*eye_5)[1u];
    let _e243 = unnamed_1.fogData[3i][0u];
    from_1 = (_e239 - _e243);
    let _e246 = (*ray_10)[1u];
    let _e247 = (*t_3);
    rise_1 = (_e246 * _e247);
    let _e249 = from_1;
    let _e250 = rise_1;
    to = (_e249 + _e250);
    let _e252 = rise_1;
    let _e254 = k_3;
    if ((abs(_e252) * _e254) < 0.01f) {
        let _e260 = unnamed_1.fogData[2i][3u];
        let _e261 = k_3;
        let _e263 = from_1;
        let _e264 = rise_1;
        let _e271 = (*t_3);
        return ((_e260 * exp((-(_e261) * max((_e263 + (0.5f * _e264)), 0f)))) * _e271);
    }
    let _e273 = from_1;
    if (_e273 > 0f) {
        let _e275 = k_3;
        let _e277 = from_1;
        let _e281 = k_3;
        local_26 = ((1f - exp((-(_e275) * _e277))) / _e281);
    } else {
        let _e283 = from_1;
        local_26 = _e283;
    }
    let _e284 = local_26;
    a_10 = _e284;
    let _e285 = to;
    if (_e285 > 0f) {
        let _e287 = k_3;
        let _e289 = to;
        let _e293 = k_3;
        local_27 = ((1f - exp((-(_e287) * _e289))) / _e293);
    } else {
        let _e295 = to;
        local_27 = _e295;
    }
    let _e296 = local_27;
    b_5 = _e296;
    let _e300 = unnamed_1.fogData[2i][3u];
    let _e301 = b_5;
    let _e302 = a_10;
    let _e306 = (*ray_10)[1u];
    return ((_e300 * (_e301 - _e302)) / _e306);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_2: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_4: f32;
    var apart: f32;
    var n_4: i32;
    var p_15: vec3<f32>;
    var q_7: vec3<f32>;

    let _e232 = (*from_2);
    let _e233 = (*ray_11);
    t_4 = -(dot(_e232, _e233));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e236 = n_4;
        if (_e236 < 3i) {
            let _e238 = (*from_2);
            let _e239 = (*ray_11);
            let _e240 = t_4;
            p_15 = (_e238 + (_e239 * _e240));
            let _e243 = (*side_4);
            let _e244 = p_15;
            let _e245 = (*side_4);
            let _e247 = (*side_4);
            let _e248 = (*side_4);
            let _e253 = (*rise_2);
            let _e254 = p_15;
            let _e255 = (*rise_2);
            let _e257 = (*rise_2);
            let _e258 = (*rise_2);
            q_7 = ((_e243 * clamp((dot(_e244, _e245) / dot(_e247, _e248)), -1f, 1f)) + (_e253 * clamp((dot(_e254, _e255) / dot(_e257, _e258)), -1f, 1f)));
            let _e264 = q_7;
            let _e265 = (*from_2);
            let _e267 = (*ray_11);
            t_4 = dot((_e264 - _e265), _e267);
            let _e269 = (*from_2);
            let _e270 = (*ray_11);
            let _e271 = t_4;
            let _e274 = q_7;
            apart = length(((_e269 + (_e270 * _e271)) - _e274));
            continue;
        } else {
            break;
        }
        continuing {
            let _e277 = n_4;
            n_4 = (_e277 + 1i);
        }
    }
    let _e279 = t_4;
    let _e280 = apart;
    return vec2<f32>(_e279, _e280);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_3: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_2: f32;
    var start: f32;
    var c2_: f32;
    var a_11: f32;
    var b_6: f32;
    var c_7: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_28: vec2<f32>;
    var local_29: vec2<f32>;

    let _e241 = (*axis_2);
    let _e242 = (*ray_12);
    along_2 = dot(_e241, _e242);
    let _e244 = (*axis_2);
    let _e245 = (*from_3);
    start = dot(_e244, _e245);
    let _e247 = (*cosine);
    let _e248 = (*cosine);
    c2_ = (_e247 * _e248);
    let _e250 = along_2;
    let _e251 = along_2;
    let _e253 = c2_;
    a_11 = ((_e250 * _e251) - _e253);
    let _e255 = along_2;
    let _e256 = start;
    let _e258 = c2_;
    let _e259 = (*ray_12);
    let _e260 = (*from_3);
    b_6 = ((_e255 * _e256) - (_e258 * dot(_e259, _e260)));
    let _e264 = start;
    let _e265 = start;
    let _e267 = c2_;
    let _e268 = (*from_3);
    let _e269 = (*from_3);
    c_7 = ((_e264 * _e265) - (_e267 * dot(_e268, _e269)));
    let _e273 = a_11;
    if (abs(_e273) < 0.00001f) {
        let _e276 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e276 < 0f));
    }
    let _e279 = b_6;
    let _e280 = b_6;
    let _e282 = a_11;
    let _e283 = c_7;
    root = ((_e279 * _e280) - (_e282 * _e283));
    let _e286 = root;
    if (_e286 <= 0f) {
        let _e288 = a_11;
        let _e290 = (*span_2);
        return select(_e290, vec2<f32>(1f, 0f), vec2((_e288 < 0f)));
    }
    let _e293 = root;
    root = sqrt(_e293);
    let _e295 = b_6;
    let _e297 = root;
    let _e299 = a_11;
    first_4 = ((-(_e295) - _e297) / _e299);
    let _e301 = b_6;
    let _e303 = root;
    let _e305 = a_11;
    second_1 = ((-(_e301) + _e303) / _e305);
    let _e307 = first_4;
    let _e308 = second_1;
    lo_1 = min(_e307, _e308);
    let _e310 = first_4;
    let _e311 = second_1;
    hi_1 = max(_e310, _e311);
    let _e313 = a_11;
    if (_e313 < 0f) {
        let _e315 = start;
        let _e316 = along_2;
        let _e318 = lo_1;
        let _e319 = hi_1;
        if ((_e315 + ((_e316 * 0.5f) * (_e318 + _e319))) > 0f) {
            let _e325 = (*span_2)[0u];
            let _e326 = lo_1;
            let _e329 = (*span_2)[1u];
            let _e330 = hi_1;
            local_28 = vec2<f32>(max(_e325, _e326), min(_e329, _e330));
        } else {
            local_28 = vec2<f32>(1f, 0f);
        }
        let _e333 = local_28;
        return _e333;
    }
    let _e334 = along_2;
    if (_e334 > 0f) {
        let _e337 = (*span_2)[0u];
        let _e338 = hi_1;
        let _e341 = (*span_2)[1u];
        local_29 = vec2<f32>(max(_e337, _e338), _e341);
    } else {
        let _e344 = (*span_2)[0u];
        let _e346 = (*span_2)[1u];
        let _e347 = lo_1;
        local_29 = vec2<f32>(_e344, min(_e346, _e347));
    }
    let _e350 = local_29;
    return _e350;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_2: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_2: f32;
    var below: f32;
    var local_30: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_31: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_139: i32;
    var entry_1: vec2<f32>;
    var local_32: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_6: i32;
    var local_33: i32;
    var param_140: i32;
    var source_1: vec4<f32>;
    var param_141: i32;
    var from_4: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_34: i32;
    var settings_1: vec4<f32>;
    var param_142: i32;
    var intensity_1: vec4<f32>;
    var param_143: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_35: vec4<f32>;
    var param_144: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_145: i32;
    var param_146: vec2<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: f32;
    var h_3: f32;
    var shift: f32;
    var along_3: f32;
    var plane: f32;
    var param_151: i32;
    var param_152: i32;
    var nearest: vec2<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var a_12: f32;
    var b_7: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var last: i32;
    var local_36: i32;
    var n_5: i32;
    var place_1: f32;
    var local_37: f32;
    var local_38: f32;
    var local_39: f32;
    var local_40: f32;
    var x_3: f32;
    var t_5: f32;
    var y_4: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_16: vec3<f32>;
    var light_2: f32;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: f32;
    var angle_3: f32;
    var local_41: f32;
    var high_2: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_42: f32;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: f32;
    var local_43: f32;
    var open: bool;
    var local_44: f32;
    var param_165: vec3<f32>;
    var param_166: i32;
    var local_45: f32;
    var param_167: vec3<f32>;
    var param_168: i32;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_46: f32;
    var local_47: f32;
    var after: f32;
    var local_48: f32;
    var thicker: f32;
    var local_49: f32;
    var param_169: f32;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: f32;
    var param_173: f32;
    var indexable: array<f32, 5>;
    var param_174: i32;
    var param_175: f32;
    var param_176: f32;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var phi_4016_: bool;
    var phi_4251_: bool;
    var phi_4703_: bool;

    let _e368 = unnamed.localLights[1i];
    grid_1 = _e368;
    let _e371 = unnamed.localLights[2i];
    slices_1 = _e371;
    let _e375 = unnamed_1.fogData[3i][2u];
    g_5 = _e375;
    let _e379 = unnamed_1.fogData[3i][1u];
    k_4 = _e379;
    let _e381 = (*eye_6)[1u];
    let _e385 = unnamed_1.fogData[3i][0u];
    low_2 = (_e381 - _e385);
    let _e387 = low_2;
    if (_e387 > 0f) {
        let _e389 = k_4;
        let _e391 = low_2;
        let _e395 = k_4;
        local_30 = ((1f - exp((-(_e389) * _e391))) / _e395);
    } else {
        let _e397 = low_2;
        local_30 = _e397;
    }
    let _e398 = local_30;
    below = _e398;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e402 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e402) / 2i)), 8i, 40i);
    let _e410 = unnamed.localLights[0i][0u];
    few = (_e410 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e412 = slice_1;
        let _e413 = few;
        if _e413 {
            local_31 = 1i;
        } else {
            let _e415 = grid_1[2u];
            local_31 = i32(_e415);
        }
        let _e417 = local_31;
        if (_e412 < _e417) {
            first_5 = 0i;
            let _e422 = unnamed.localLights[0i][0u];
            count_3 = i32(_e422);
            let _e424 = few;
            if !(_e424) {
                let _e426 = slice_1;
                let _e427 = (_e426 > 0i);
                phi_4016_ = _e427;
                if _e427 {
                    let _e429 = slices_1[0u];
                    let _e430 = slice_1;
                    let _e433 = slices_1[1u];
                    let _e437 = (*limit_3);
                    phi_4016_ = ((_e429 * exp((f32(_e430) / _e433))) > _e437);
                }
                let _e440 = phi_4016_;
                if _e440 {
                    break;
                }
                let _e441 = slice_1;
                let _e443 = grid_1[1u];
                let _e447 = (*tile_3)[1u];
                let _e450 = grid_1[0u];
                let _e454 = (*tile_3)[0u];
                cluster_1 = ((((_e441 * i32(_e443)) + _e447) * i32(_e450)) + _e454);
                let _e457 = grid_1[3u];
                let _e459 = cluster_1;
                param_139 = (i32(_e457) + (_e459 / 2i));
                let _e462 = lightTexel_u0028_i1_u003b((&param_139));
                ranges_1 = _e462;
                let _e463 = cluster_1;
                if ((_e463 & 1i) == 0i) {
                    let _e466 = ranges_1;
                    local_32 = _e466.xy;
                } else {
                    let _e468 = ranges_1;
                    local_32 = _e468.zw;
                }
                let _e470 = local_32;
                entry_1 = _e470;
                let _e472 = entry_1[0u];
                first_5 = i32(_e472);
                let _e475 = entry_1[1u];
                count_3 = i32(_e475);
            }
            m = 0i;
            loop {
                let _e477 = m;
                let _e478 = count_3;
                if (_e477 < _e478) {
                    let _e480 = first_5;
                    let _e481 = m;
                    item_1 = (_e480 + _e481);
                    let _e483 = few;
                    if _e483 {
                        let _e484 = item_1;
                        local_33 = _e484;
                    } else {
                        let _e486 = slices_1[2u];
                        let _e488 = item_1;
                        param_140 = (i32(_e486) + (_e488 / 4i));
                        let _e491 = lightTexel_u0028_i1_u003b((&param_140));
                        let _e492 = item_1;
                        let _e493 = (_e492 & 3i);
                        local_33 = i32(select(select(select(_e491[0i], _e491[1i], (1i == _e493)), _e491[2i], (2i == _e493)), _e491[3i], (3i == _e493)));
                    }
                    let _e509 = local_33;
                    i_6 = _e509;
                    let _e510 = i_6;
                    param_141 = (4i * _e510);
                    let _e512 = lightTexel_u0028_i1_u003b((&param_141));
                    source_1 = _e512;
                    let _e513 = (*eye_6);
                    let _e514 = source_1;
                    from_4 = (_e513 - _e514.xyz);
                    let _e517 = from_4;
                    let _e518 = (*ray_13);
                    middle = -(dot(_e517, _e518));
                    let _e522 = source_1[3u];
                    let _e524 = source_1[3u];
                    r2_2 = (_e522 * _e524);
                    let _e526 = from_4;
                    let _e527 = from_4;
                    let _e529 = middle;
                    let _e530 = middle;
                    near2_ = max((dot(_e526, _e527) - (_e529 * _e530)), 0f);
                    let _e534 = near2_;
                    let _e535 = r2_2;
                    if (_e534 >= _e535) {
                        continue;
                    }
                    let _e537 = r2_2;
                    let _e538 = near2_;
                    reach_1 = sqrt((_e537 - _e538));
                    let _e541 = middle;
                    let _e542 = reach_1;
                    let _e545 = middle;
                    let _e546 = reach_1;
                    let _e548 = (*limit_3);
                    span_3 = vec2<f32>(max((_e541 - _e542), 0f), min((_e545 + _e546), _e548));
                    let _e552 = span_3[1u];
                    let _e554 = span_3[0u];
                    if (_e552 <= _e554) {
                        continue;
                    }
                    let _e556 = few;
                    if !(_e556) {
                        let _e559 = span_3[0u];
                        let _e561 = span_3[1u];
                        enter = mix(_e559, _e561, 0.001f);
                        let _e563 = enter;
                        let _e565 = slices_1[0u];
                        if (_e563 <= _e565) {
                            local_34 = 0i;
                        } else {
                            let _e567 = enter;
                            let _e569 = slices_1[0u];
                            let _e573 = slices_1[1u];
                            local_34 = i32(floor((log((_e567 / _e569)) * _e573)));
                        }
                        let _e577 = local_34;
                        home = _e577;
                        let _e578 = home;
                        let _e579 = slice_1;
                        if (_e578 != _e579) {
                            continue;
                        }
                    }
                    let _e581 = i_6;
                    param_142 = ((4i * _e581) + 3i);
                    let _e584 = lightTexel_u0028_i1_u003b((&param_142));
                    settings_1 = _e584;
                    let _e585 = i_6;
                    param_143 = ((4i * _e585) + 1i);
                    let _e588 = lightTexel_u0028_i1_u003b((&param_143));
                    intensity_1 = _e588;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e590 = settings_1[2u];
                    if (_e590 <= 0f) {
                        continue;
                    }
                    let _e593 = intensity_1[3u];
                    spot = (_e593 > 0.5f);
                    let _e596 = grid_1[3u];
                    let _e598 = i_6;
                    let _e602 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e596) + (3i * (_e598 - i32(_e602))));
                    let _e608 = intensity_1[3u];
                    if (abs((_e608 - 0.5f)) > 1f) {
                        let _e612 = moreAt;
                        param_144 = _e612;
                        let _e613 = lightTexel_u0028_i1_u003b((&param_144));
                        local_35 = _e613;
                    } else {
                        local_35 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e614 = local_35;
                    more_2 = _e614;
                    let _e616 = more_2[1u];
                    own = _e616;
                    let _e617 = spot;
                    phi_4251_ = _e617;
                    if _e617 {
                        let _e619 = more_2[2u];
                        phi_4251_ = (_e619 > 0f);
                    }
                    let _e622 = phi_4251_;
                    area = _e622;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e623 = spot;
                    if _e623 {
                        let _e624 = i_6;
                        param_145 = ((4i * _e624) + 2i);
                        let _e627 = lightTexel_u0028_i1_u003b((&param_145));
                        cone_1 = _e627;
                        let _e629 = cone_1[3u];
                        if (_e629 > 0f) {
                            let _e631 = span_3;
                            param_146 = _e631;
                            let _e632 = from_4;
                            param_147 = _e632;
                            let _e633 = (*ray_13);
                            param_148 = _e633;
                            let _e634 = cone_1;
                            param_149 = _e634.xyz;
                            let _e637 = cone_1[3u];
                            param_150 = _e637;
                            let _e638 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_146), (&param_147), (&param_148), (&param_149), (&param_150));
                            span_3 = _e638;
                        }
                        let _e640 = span_3[1u];
                        let _e642 = span_3[0u];
                        if (_e640 <= _e642) {
                            continue;
                        }
                    }
                    let _e644 = near2_;
                    h_3 = max(sqrt(_e644), 0.1f);
                    shift = 0f;
                    let _e647 = area;
                    if _e647 {
                        let _e648 = cone_1;
                        let _e650 = (*ray_13);
                        along_3 = dot(_e648.xyz, _e650);
                        let _e652 = cone_1;
                        let _e654 = from_4;
                        plane = -(dot(_e652.xyz, _e654));
                        let _e657 = along_3;
                        if (abs(_e657) < 0.00001f) {
                            let _e660 = plane;
                            if (_e660 > 0f) {
                                continue;
                            }
                        } else {
                            let _e662 = along_3;
                            if (_e662 > 0f) {
                                let _e665 = span_3[0u];
                                let _e666 = plane;
                                let _e667 = along_3;
                                span_3[0u] = max(_e665, (_e666 / _e667));
                            } else {
                                let _e672 = span_3[1u];
                                let _e673 = plane;
                                let _e674 = along_3;
                                span_3[1u] = min(_e672, (_e673 / _e674));
                            }
                        }
                        let _e679 = span_3[1u];
                        let _e681 = span_3[0u];
                        if (_e679 <= _e681) {
                            continue;
                        }
                        let _e683 = moreAt;
                        param_151 = (_e683 + 1i);
                        let _e685 = lightTexel_u0028_i1_u003b((&param_151));
                        side_5 = _e685.xyz;
                        let _e687 = moreAt;
                        param_152 = (_e687 + 2i);
                        let _e689 = lightTexel_u0028_i1_u003b((&param_152));
                        rise_3 = _e689.xyz;
                        let _e691 = from_4;
                        param_153 = _e691;
                        let _e692 = (*ray_13);
                        param_154 = _e692;
                        let _e693 = side_5;
                        param_155 = _e693;
                        let _e694 = rise_3;
                        param_156 = _e694;
                        let _e695 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_153), (&param_154), (&param_155), (&param_156));
                        nearest = _e695;
                        let _e697 = nearest[0u];
                        let _e698 = middle;
                        shift = (_e697 - _e698);
                        let _e701 = nearest[0u];
                        middle = _e701;
                        let _e703 = nearest[1u];
                        let _e704 = side_5;
                        let _e706 = rise_3;
                        h_3 = max(max(_e703, min(length(_e704), length(_e706))), 0.1f);
                    }
                    let _e712 = span_3[0u];
                    let _e713 = middle;
                    let _e715 = h_3;
                    a_12 = atan(((_e712 - _e713) / _e715));
                    let _e719 = span_3[1u];
                    let _e720 = middle;
                    let _e722 = h_3;
                    b_7 = atan(((_e719 - _e720) / _e722));
                    let _e725 = a_12;
                    let _e726 = b_7;
                    center_1 = tan((0.5f * (_e725 + _e726)));
                    let _e730 = b_7;
                    let _e731 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e730 - _e731))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e737 = settings_1[1u];
                    if (_e737 > 0.5f) {
                        let _e739 = taps;
                        local_36 = (5i + _e739);
                    } else {
                        local_36 = 5i;
                    }
                    let _e741 = local_36;
                    last = _e741;
                    n_5 = 0i;
                    loop {
                        let _e742 = n_5;
                        let _e743 = last;
                        if (_e742 < _e743) {
                            let _e745 = n_5;
                            if (_e745 == 2i) {
                                local_37 = 0f;
                            } else {
                                let _e747 = n_5;
                                if (_e747 == 0i) {
                                    let _e750 = sides[1u];
                                    local_38 = -(_e750);
                                } else {
                                    let _e752 = n_5;
                                    if (_e752 == 1i) {
                                        let _e755 = sides[0u];
                                        local_39 = -(_e755);
                                    } else {
                                        let _e757 = n_5;
                                        if (_e757 == 3i) {
                                            let _e760 = sides[0u];
                                            local_40 = _e760;
                                        } else {
                                            let _e762 = sides[1u];
                                            local_40 = _e762;
                                        }
                                        let _e763 = local_40;
                                        local_39 = _e763;
                                    }
                                    let _e764 = local_39;
                                    local_38 = _e764;
                                }
                                let _e765 = local_38;
                                local_37 = _e765;
                            }
                            let _e766 = local_37;
                            place_1 = _e766;
                            let _e767 = n_5;
                            if (_e767 >= 5i) {
                                let _e769 = b_7;
                                let _e770 = a_12;
                                let _e772 = n_5;
                                let _e775 = (*offset_2);
                                let _e777 = taps;
                                place_1 = tan(((_e769 - _e770) * (((f32((_e772 - 5i)) + _e775) / f32(_e777)) - 0.5f)));
                            }
                            let _e783 = h_3;
                            let _e784 = center_1;
                            let _e785 = place_1;
                            let _e788 = center_1;
                            let _e789 = place_1;
                            x_3 = ((_e783 * (_e784 + _e785)) / (1f - (_e788 * _e789)));
                            let _e793 = middle;
                            let _e794 = x_3;
                            t_5 = (_e793 + _e794);
                            let _e796 = x_3;
                            let _e797 = shift;
                            y_4 = (_e796 + _e797);
                            let _e799 = near2_;
                            let _e800 = y_4;
                            let _e801 = y_4;
                            d2_3 = max((_e799 + (_e800 * _e801)), 0.00000001f);
                            let _e805 = d2_3;
                            let _e806 = r2_2;
                            ratio_2 = min((_e805 / _e806), 1f);
                            let _e809 = y_4;
                            let _e811 = d2_3;
                            cosine_1 = (-(_e809) * inverseSqrt(_e811));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e814 = (*eye_6);
                            let _e815 = (*ray_13);
                            let _e816 = t_5;
                            p_16 = (_e814 + (_e815 * _e816));
                            let _e819 = ratio_2;
                            let _e820 = ratio_2;
                            let _e823 = ratio_2;
                            let _e824 = ratio_2;
                            let _e828 = h_3;
                            let _e829 = h_3;
                            let _e831 = x_3;
                            let _e832 = x_3;
                            let _e836 = h_3;
                            let _e837 = d2_3;
                            light_2 = ((((1f - (_e819 * _e820)) * (1f - (_e823 * _e824))) * ((_e828 * _e829) + (_e831 * _e832))) / (_e836 * max(_e837, 0.01f)));
                            let _e841 = own;
                            if (_e841 != 0f) {
                                let _e843 = d2_3;
                                let _e845 = own;
                                let _e847 = light_2;
                                light_2 = (_e847 * pow(max(_e843, 0.0001f), _e845));
                            }
                            let _e849 = area;
                            if _e849 {
                                let _e850 = p_16;
                                let _e851 = source_1;
                                param_157 = (_e850 - _e851.xyz);
                                let _e854 = cone_1;
                                param_158 = _e854.xyz;
                                let _e856 = side_5;
                                param_159 = _e856;
                                let _e857 = rise_3;
                                param_160 = _e857;
                                let _e859 = more_2[2u];
                                param_161 = _e859;
                                let _e860 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_157), (&param_158), (&param_159), (&param_160), (&param_161));
                                glow_2 = _e860;
                                let _e861 = d2_3;
                                let _e864 = glow_2[3u];
                                let _e866 = light_2;
                                light_2 = (_e866 * (max(_e861, 0.01f) * _e864));
                            } else {
                                let _e868 = spot;
                                if _e868 {
                                    let _e869 = cone_1;
                                    let _e871 = p_16;
                                    let _e872 = source_1;
                                    let _e876 = d2_3;
                                    angle_3 = (dot(_e869.xyz, (_e871 - _e872.xyz)) * inverseSqrt(_e876));
                                    let _e880 = settings_1[0u];
                                    let _e882 = cone_1[3u];
                                    if (_e880 > _e882) {
                                        let _e885 = cone_1[3u];
                                        let _e887 = settings_1[0u];
                                        let _e888 = angle_3;
                                        local_41 = smoothstep(_e885, _e887, _e888);
                                    } else {
                                        let _e891 = cone_1[3u];
                                        let _e892 = angle_3;
                                        local_41 = step(_e891, _e892);
                                    }
                                    let _e894 = local_41;
                                    let _e895 = light_2;
                                    light_2 = (_e895 * _e894);
                                }
                            }
                            let _e898 = p_16[1u];
                            let _e902 = unnamed_1.fogData[3i][0u];
                            high_2 = (_e898 - _e902);
                            let _e904 = k_4;
                            let _e906 = high_2;
                            thin = exp((-(_e904) * max(_e906, 0f)));
                            let _e913 = unnamed_1.fogData[2i][3u];
                            let _e914 = thin;
                            fog = (_e913 * _e914);
                            let _e916 = high_2;
                            let _e917 = low_2;
                            let _e920 = k_4;
                            if ((abs((_e916 - _e917)) * _e920) < 0.01f) {
                                let _e923 = (*eye_6);
                                param_162 = _e923;
                                let _e924 = (*ray_13);
                                param_163 = _e924;
                                let _e925 = t_5;
                                param_164 = _e925;
                                let _e926 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_162), (&param_163), (&param_164));
                                local_42 = _e926;
                            } else {
                                let _e930 = unnamed_1.fogData[2i][3u];
                                let _e931 = high_2;
                                if (_e931 > 0f) {
                                    let _e933 = thin;
                                    let _e935 = k_4;
                                    local_43 = ((1f - _e933) / _e935);
                                } else {
                                    let _e937 = high_2;
                                    local_43 = _e937;
                                }
                                let _e938 = local_43;
                                let _e939 = below;
                                let _e943 = (*ray_13)[1u];
                                local_42 = ((_e930 * (_e938 - _e939)) / _e943);
                            }
                            let _e945 = local_42;
                            depth_3 = _e945;
                            let _e946 = t_5;
                            let _e948 = (*cover_2)[0u];
                            let _e949 = (_e946 < _e948);
                            phi_4703_ = _e949;
                            if !(_e949) {
                                let _e951 = t_5;
                                let _e953 = (*cover_2)[1u];
                                phi_4703_ = (_e951 > _e953);
                            }
                            let _e956 = phi_4703_;
                            open = _e956;
                            let _e957 = (*rainHaze);
                            if (_e957 > 0f) {
                                let _e959 = open;
                                if _e959 {
                                    let _e960 = (*rainHaze);
                                    local_44 = _e960;
                                } else {
                                    let _e961 = (*rainHaze);
                                    let _e962 = p_16;
                                    param_165 = _e962;
                                    param_166 = 0i;
                                    let _e963 = airCover_u0028_vf3_u003b_i1_u003b((&param_165), (&param_166));
                                    local_44 = (_e961 * (1f - _e963));
                                }
                                let _e966 = local_44;
                                let _e967 = fog;
                                fog = (_e967 + _e966);
                            }
                            let _e969 = (*snowHaze);
                            if (_e969 > 0f) {
                                let _e971 = open;
                                if _e971 {
                                    let _e972 = (*snowHaze);
                                    local_45 = _e972;
                                } else {
                                    let _e973 = (*snowHaze);
                                    let _e974 = p_16;
                                    param_167 = _e974;
                                    param_168 = 1i;
                                    let _e975 = airCover_u0028_vf3_u003b_i1_u003b((&param_167), (&param_168));
                                    local_45 = (_e973 * (1f - _e975));
                                }
                                let _e978 = local_45;
                                let _e979 = fog;
                                fog = (_e979 + _e978);
                            }
                            let _e981 = t_5;
                            let _e983 = (*limit_3);
                            eighth = clamp(((8f * _e981) / _e983), 0f, 7.999f);
                            let _e986 = eighth;
                            part_2 = i32(_e986);
                            let _e988 = part_2;
                            if (_e988 == 0i) {
                                local_46 = 0f;
                            } else {
                                let _e990 = part_2;
                                if (_e990 <= 4i) {
                                    let _e992 = part_2;
                                    let _e995 = (*early)[(_e992 - 1i)];
                                    local_47 = _e995;
                                } else {
                                    let _e996 = part_2;
                                    let _e999 = (*late)[(_e996 - 5i)];
                                    local_47 = _e999;
                                }
                                let _e1000 = local_47;
                                local_46 = _e1000;
                            }
                            let _e1001 = local_46;
                            before_1 = _e1001;
                            let _e1002 = part_2;
                            if (_e1002 < 4i) {
                                let _e1004 = part_2;
                                let _e1006 = (*early)[_e1004];
                                local_48 = _e1006;
                            } else {
                                let _e1007 = part_2;
                                let _e1010 = (*late)[(_e1007 - 4i)];
                                local_48 = _e1010;
                            }
                            let _e1011 = local_48;
                            after = _e1011;
                            let _e1012 = before_1;
                            let _e1013 = after;
                            let _e1014 = eighth;
                            thicker = mix(_e1012, _e1013, fract(_e1014));
                            let _e1017 = fog;
                            let _e1018 = depth_3;
                            let _e1020 = thicker;
                            let _e1024 = area;
                            if _e1024 {
                                let _e1025 = g_5;
                                param_169 = _e1025;
                                let _e1026 = (*ray_13);
                                param_170 = _e1026;
                                let _e1027 = glow_2;
                                param_171 = _e1027.xyz;
                                let _e1029 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_169), (&param_170), (&param_171));
                                local_49 = _e1029;
                            } else {
                                let _e1030 = g_5;
                                param_172 = _e1030;
                                let _e1031 = cosine_1;
                                param_173 = _e1031;
                                let _e1032 = phase_u0028_f1_u003b_f1_u003b((&param_172), (&param_173));
                                local_49 = _e1032;
                            }
                            let _e1033 = local_49;
                            let _e1035 = light_2;
                            light_2 = (_e1035 * ((_e1017 * exp((-(_e1018) - _e1020))) * _e1033));
                            let _e1037 = n_5;
                            if (_e1037 < 5i) {
                                let _e1039 = n_5;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e1041 = indexable[_e1039];
                                let _e1042 = light_2;
                                let _e1044 = total;
                                total = (_e1044 + (_e1041 * _e1042));
                            } else {
                                let _e1046 = light_2;
                                if (_e1046 > 0f) {
                                    let _e1048 = light_2;
                                    let _e1049 = whole;
                                    whole = (_e1049 + _e1048);
                                    let _e1051 = light_2;
                                    let _e1052 = i_6;
                                    param_174 = _e1052;
                                    let _e1054 = settings_1[1u];
                                    param_175 = _e1054;
                                    let _e1056 = intensity_1[3u];
                                    param_176 = _e1056;
                                    let _e1057 = source_1;
                                    param_177 = _e1057.xyz;
                                    let _e1059 = p_16;
                                    param_178 = _e1059;
                                    let _e1060 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178));
                                    let _e1062 = lit_3;
                                    lit_3 = (_e1062 + (_e1051 * _e1060));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1064 = n_5;
                            n_5 = (_e1064 + 1i);
                        }
                    }
                    let _e1066 = whole;
                    if (_e1066 > 0f) {
                        let _e1068 = lit_3;
                        let _e1069 = whole;
                        let _e1071 = total;
                        total = (_e1071 * (_e1068 / _e1069));
                    }
                    let _e1073 = intensity_1;
                    let _e1076 = settings_1[2u];
                    let _e1078 = total;
                    let _e1081 = b_7;
                    let _e1082 = a_12;
                    let _e1085 = sum_2;
                    sum_2 = (_e1085 + ((((_e1073.xyz * _e1076) * _e1078) * 0.5f) * (_e1081 - _e1082)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1087 = m;
                    m = (_e1087 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1089 = slice_1;
            slice_1 = (_e1089 + 1i);
        }
    }
    let _e1094 = unnamed_1.fogData[4i][1u];
    let _e1097 = unnamed_1.fogData[2i];
    let _e1100 = sum_2;
    return ((_e1097.xyz * _e1094) * _e1100);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_4: i32;
    var slant_1: vec2<f32>;
    var span_4: vec2<f32>;
    var i_7: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_4: f32;
    var edge_3: f32;
    var wider: f32;
    var q_8: vec2<f32>;
    var turn_1: vec2<f32>;
    var at_9: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_50: vec2<f32>;
    var k_5: i32;
    var local_51: vec2<f32>;

    let _e246 = unnamed.rainMap[2i][2u];
    let _e250 = unnamed.rainMap[2i][3u];
    if ((_e246 + _e250) > 0.5f) {
        let _e253 = (*limit_4);
        return vec2<f32>(0f, _e253);
    }
    let _e258 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e258);
    let _e262 = unnamed.weatherData[2i];
    let _e267 = unnamed.weatherData[3i][3u];
    slant_1 = (_e262.xy / vec2(max(_e267, 0.001f)));
    let _e271 = (*limit_4);
    span_4 = vec2<f32>(_e271, 0f);
    i_7 = 0i;
    loop {
        let _e273 = i_7;
        if (_e273 < 8i) {
            let _e275 = i_7;
            let _e276 = count_4;
            if (_e275 >= _e276) {
                break;
            }
            let _e278 = i_7;
            let _e283 = unnamed.weatherData[(4i + (2i * _e278))];
            lo_2 = _e283.xyz;
            let _e285 = i_7;
            let _e290 = unnamed.weatherData[(5i + (2i * _e285))];
            hi_2 = _e290.xyz;
            let _e293 = lo_2[1u];
            let _e295 = (*eye_7)[1u];
            h_4 = (_e293 - _e295);
            let _e297 = h_4;
            edge_3 = (0.081f + (0.03f * _e297));
            let _e301 = (*ray_14)[1u];
            wider = (-0.03f * _e301);
            let _e303 = (*eye_7);
            let _e305 = slant_1;
            let _e306 = h_4;
            q_8 = (_e303.xz - (_e305 * _e306));
            let _e309 = (*ray_14);
            let _e311 = slant_1;
            let _e313 = (*ray_14)[1u];
            turn_1 = (_e309.xz + (_e311 * _e313));
            let _e316 = q_8;
            let _e317 = lo_2;
            let _e319 = (_e316 - _e317.xz);
            let _e320 = hi_2;
            let _e322 = q_8;
            let _e323 = (_e320.xz - _e322);
            let _e329 = edge_3;
            at_9 = (vec4<f32>(_e319.x, _e319.y, _e323.x, _e323.y) + vec4(_e329));
            let _e332 = turn_1;
            let _e333 = turn_1;
            let _e334 = -(_e333);
            let _e340 = wider;
            by = (vec4<f32>(_e332.x, _e332.y, _e334.x, _e334.y) + vec4(_e340));
            let _e343 = (*limit_4);
            part_3 = vec2<f32>(0f, _e343);
            let _e346 = (*ray_14)[1u];
            if (abs(_e346) > 0.000001f) {
                let _e350 = (*ray_14)[1u];
                if (_e350 > 0f) {
                    let _e352 = (*limit_4);
                    let _e353 = h_4;
                    let _e355 = (*ray_14)[1u];
                    local_50 = vec2<f32>(0f, min(_e352, (_e353 / _e355)));
                } else {
                    let _e359 = h_4;
                    let _e361 = (*ray_14)[1u];
                    let _e364 = (*limit_4);
                    local_50 = vec2<f32>(max(0f, (_e359 / _e361)), _e364);
                }
                let _e366 = local_50;
                part_3 = _e366;
            } else {
                let _e367 = h_4;
                if (_e367 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e369 = k_5;
                if (_e369 < 4i) {
                    let _e371 = k_5;
                    let _e373 = by[_e371];
                    if (abs(_e373) > 0.000001f) {
                        let _e376 = k_5;
                        let _e378 = by[_e376];
                        if (_e378 > 0f) {
                            let _e381 = part_3[0u];
                            let _e382 = k_5;
                            let _e384 = at_9[_e382];
                            let _e386 = k_5;
                            let _e388 = by[_e386];
                            let _e392 = part_3[1u];
                            local_51 = vec2<f32>(max(_e381, (-(_e384) / _e388)), _e392);
                        } else {
                            let _e395 = part_3[0u];
                            let _e397 = part_3[1u];
                            let _e398 = k_5;
                            let _e400 = at_9[_e398];
                            let _e402 = k_5;
                            let _e404 = by[_e402];
                            local_51 = vec2<f32>(_e395, min(_e397, (-(_e400) / _e404)));
                        }
                        let _e408 = local_51;
                        part_3 = _e408;
                    } else {
                        let _e409 = k_5;
                        let _e411 = at_9[_e409];
                        if (_e411 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e414 = k_5;
                    k_5 = (_e414 + 1i);
                }
            }
            let _e417 = part_3[1u];
            let _e419 = part_3[0u];
            if (_e417 > _e419) {
                let _e422 = span_4[0u];
                let _e424 = part_3[0u];
                let _e427 = span_4[1u];
                let _e429 = part_3[1u];
                span_4 = vec2<f32>(min(_e422, _e424), max(_e427, _e429));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e432 = i_7;
            i_7 = (_e432 + 1i);
        }
    }
    let _e434 = span_4;
    return _e434;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_52: f32;
    var param_179: f32;
    var param_180: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_53: vec2<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: f32;
    var haze: f32;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: f32;
    var param_190: f32;
    var param_191: vec2<i32>;
    var param_192: f32;
    var param_193: f32;
    var param_194: vec2<f32>;
    var param_195: vec4<f32>;
    var param_196: vec4<f32>;
    var span_5: vec2<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var param_200: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_54: f32;
    var enter_1: f32;
    var local_55: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_6: f32;
    var dt_1: f32;
    var within: bool;
    var local_56: f32;
    var p_17: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_57: f32;
    var param_201: vec3<f32>;
    var param_202: i32;
    var local_58: f32;
    var param_203: vec3<f32>;
    var param_204: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_3: f32;
    var param_205: i32;
    var param_206: vec3<f32>;
    var param_207: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_59: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec4<f32>;
    var param_213: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var param_216: vec2<i32>;
    var param_217: vec3<f32>;
    var param_218: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: f32;
    var param_222: f32;
    var param_223: vec2<i32>;
    var param_224: f32;
    var param_225: f32;
    var param_226: vec2<f32>;
    var param_227: vec4<f32>;
    var param_228: vec4<f32>;
    var phi_4930_: bool;
    var phi_4962_: bool;
    var phi_4980_: bool;
    var phi_4992_: bool;
    var phi_5024_: bool;
    var phi_5279_: bool;
    var phi_5439_: bool;

    let _e335 = unnamed_1.fogData[0i][3u];
    time_3 = _e335;
    let _e339 = unnamed_1.fogData[3i][2u];
    g_6 = _e339;
    let _e343 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e343);
    let _e348 = unnamed_1.fogData[6i][1u];
    let _e349 = (_e348 > 0f);
    phi_4930_ = _e349;
    if _e349 {
        let _e353 = unnamed_1.fogData[7i][3u];
        phi_4930_ = (_e353 > 0f);
    }
    let _e356 = phi_4930_;
    clouds_2 = _e356;
    let _e357 = (*l_4);
    let _e358 = (*l_4);
    if (dot(_e357, _e358) > 0f) {
        let _e364 = unnamed_1.fogData[4i][0u];
        local_52 = _e364;
    } else {
        local_52 = 0f;
    }
    let _e365 = local_52;
    let _e367 = (*ray_15);
    let _e368 = (*l_4);
    let _e370 = g_6;
    param_179 = _e370;
    param_180 = dot(_e367, _e368);
    let _e371 = phase_u0028_f1_u003b_f1_u003b((&param_179), (&param_180));
    sunPhase = ((3.1415927f * _e365) * _e371);
    let _e373 = sunPhase;
    let _e374 = (_e373 > 0f);
    phi_4962_ = _e374;
    if _e374 {
        let _e377 = unnamed_1.fogData[48i];
        phi_4962_ = any((_e377.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e382 = phi_4962_;
    sunlit = _e382;
    let _e386 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e386);
    let _e391 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e391);
    let _e396 = unnamed_1.fogData[4i][1u];
    let _e397 = (_e396 > 0f);
    phi_4980_ = _e397;
    if _e397 {
        let _e401 = unnamed.localLights[0i][0u];
        phi_4980_ = (_e401 > 0.5f);
    }
    let _e404 = phi_4980_;
    lamps = _e404;
    let _e405 = lamps;
    phi_4992_ = _e405;
    if _e405 {
        let _e409 = unnamed_1.fogData[2i][3u];
        let _e410 = rainHaze_1;
        let _e412 = snowHaze_1;
        phi_4992_ = (((_e409 + _e410) + _e412) > 0f);
    }
    let _e416 = phi_4992_;
    halos = _e416;
    let _e417 = rainHaze_1;
    let _e418 = snowHaze_1;
    if ((_e417 + _e418) > 0f) {
        let _e421 = (*eye_8);
        param_181 = _e421;
        let _e422 = (*ray_15);
        param_182 = _e422;
        let _e423 = (*limit_5);
        param_183 = _e423;
        let _e424 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_181), (&param_182), (&param_183));
        local_53 = _e424;
    } else {
        let _e425 = (*limit_5);
        local_53 = vec2<f32>(_e425, 0f);
    }
    let _e427 = local_53;
    cover_3 = _e427;
    let _e428 = sunlit;
    let _e430 = volumes_1;
    let _e432 = (!(_e428) && (_e430 == 0i));
    phi_5024_ = _e432;
    if _e432 {
        let _e434 = cover_3[1u];
        let _e436 = cover_3[0u];
        phi_5024_ = (_e434 <= _e436);
    }
    let _e439 = phi_5024_;
    if _e439 {
        let _e440 = rainHaze_1;
        let _e441 = snowHaze_1;
        haze = (_e440 + _e441);
        let _e443 = (*eye_8);
        param_184 = _e443;
        let _e444 = (*ray_15);
        param_185 = _e444;
        let _e445 = (*limit_5);
        param_186 = _e445;
        let _e446 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_184), (&param_185), (&param_186));
        let _e448 = haze;
        let _e449 = (*limit_5);
        (*transmittance) = exp((-(_e446) - (_e448 * _e449)));
        let _e455 = unnamed_1.fogData[2i];
        let _e459 = unnamed_1.fogData[5i];
        let _e462 = (*transmittance);
        (*scattered_1) = ((_e455.xyz * _e459.xyz) * (1f - _e462));
        let _e465 = halos;
        if _e465 {
            let _e466 = haze;
            let _e467 = (*limit_5);
            let _e470 = haze;
            let _e471 = (*limit_5);
            let _e474 = (*eye_8);
            param_187 = _e474;
            let _e475 = (*ray_15);
            param_188 = _e475;
            let _e476 = (*limit_5);
            param_189 = _e476;
            let _e477 = (*offset_3);
            param_190 = _e477;
            let _e478 = (*tile_4);
            param_191 = _e478;
            let _e479 = rainHaze_1;
            param_192 = _e479;
            let _e480 = snowHaze_1;
            param_193 = _e480;
            let _e481 = cover_3;
            param_194 = _e481;
            param_195 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e466 * _e467));
            param_196 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e470 * _e471));
            let _e482 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_187), (&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196));
            let _e483 = (*scattered_1);
            (*scattered_1) = (_e483 + _e482);
        }
        return;
    }
    let _e485 = (*eye_8);
    param_197 = _e485;
    let _e486 = (*ray_15);
    param_198 = _e486;
    let _e487 = (*limit_5);
    param_199 = _e487;
    let _e488 = volumes_1;
    param_200 = _e488;
    let _e489 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_197), (&param_198), (&param_199), (&param_200));
    span_5 = _e489;
    let _e490 = (*limit_5);
    let _e491 = (*steps_1);
    even_1 = (_e490 / f32(_e491));
    let _e495 = span_5[1u];
    let _e497 = span_5[0u];
    crossed = max((_e495 - _e497), 0f);
    let _e500 = crossed;
    let _e501 = (*limit_5);
    let _e505 = crossed;
    let _e507 = crossed;
    let _e508 = even_1;
    extra = (((0.5f * (1f - (_e500 / _e501))) * _e505) / (_e507 + _e508));
    let _e511 = extra;
    let _e513 = (*limit_5);
    sparse = ((1f - _e511) / _e513);
    let _e515 = crossed;
    if (_e515 > 0f) {
        let _e517 = sparse;
        let _e518 = extra;
        let _e519 = crossed;
        local_54 = (_e517 + (_e518 / _e519));
    } else {
        let _e522 = sparse;
        local_54 = _e522;
    }
    let _e523 = local_54;
    dense = _e523;
    let _e524 = crossed;
    if (_e524 > 0f) {
        let _e527 = span_5[0u];
        let _e528 = sparse;
        local_55 = (_e527 * _e528);
    } else {
        local_55 = 2f;
    }
    let _e530 = local_55;
    enter_1 = _e530;
    let _e531 = enter_1;
    let _e532 = crossed;
    let _e533 = dense;
    leave = (_e531 + (_e532 * _e533));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e536 = k_6;
        if (_e536 < 256i) {
            let _e538 = k_6;
            let _e539 = (*steps_1);
            if (_e538 >= _e539) {
                break;
            }
            let _e541 = k_6;
            let _e543 = (*offset_3);
            let _e545 = (*steps_1);
            share_3 = ((f32(_e541) + _e543) / f32(_e545));
            let _e548 = share_3;
            let _e549 = sparse;
            t_6 = (_e548 / _e549);
            let _e551 = even_1;
            dt_1 = _e551;
            let _e552 = extra;
            if (_e552 > 0f) {
                let _e554 = share_3;
                let _e555 = enter_1;
                let _e557 = share_3;
                let _e558 = leave;
                within = ((_e554 >= _e555) && (_e557 < _e558));
                let _e561 = share_3;
                let _e562 = enter_1;
                if (_e561 >= _e562) {
                    let _e564 = within;
                    if _e564 {
                        let _e566 = span_5[0u];
                        let _e567 = share_3;
                        let _e568 = enter_1;
                        let _e570 = dense;
                        local_56 = (_e566 + ((_e567 - _e568) / _e570));
                    } else {
                        let _e574 = span_5[1u];
                        let _e575 = share_3;
                        let _e576 = leave;
                        let _e578 = sparse;
                        local_56 = (_e574 + ((_e575 - _e576) / _e578));
                    }
                    let _e581 = local_56;
                    t_6 = _e581;
                }
                let _e582 = (*steps_1);
                let _e584 = within;
                let _e585 = dense;
                let _e586 = sparse;
                dt_1 = (1f / (f32(_e582) * select(_e586, _e585, _e584)));
            }
            let _e590 = (*eye_8);
            let _e591 = (*ray_15);
            let _e592 = t_6;
            p_17 = (_e590 + (_e591 * _e592));
            let _e598 = unnamed_1.fogData[2i][3u];
            let _e602 = unnamed_1.fogData[3i][1u];
            let _e605 = p_17[1u];
            let _e609 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e598 * exp((-(_e602) * max((_e605 - _e609), 0f))));
            let _e615 = fog_1;
            base = _e615;
            let _e616 = t_6;
            let _e618 = cover_3[0u];
            let _e619 = (_e616 < _e618);
            phi_5279_ = _e619;
            if !(_e619) {
                let _e621 = t_6;
                let _e623 = cover_3[1u];
                phi_5279_ = (_e621 > _e623);
            }
            let _e626 = phi_5279_;
            open_1 = _e626;
            let _e627 = rainHaze_1;
            if (_e627 > 0f) {
                let _e629 = open_1;
                if _e629 {
                    let _e630 = rainHaze_1;
                    local_57 = _e630;
                } else {
                    let _e631 = rainHaze_1;
                    let _e632 = p_17;
                    param_201 = _e632;
                    param_202 = 0i;
                    let _e633 = airCover_u0028_vf3_u003b_i1_u003b((&param_201), (&param_202));
                    local_57 = (_e631 * (1f - _e633));
                }
                let _e636 = local_57;
                let _e637 = fog_1;
                fog_1 = (_e637 + _e636);
            }
            let _e639 = snowHaze_1;
            if (_e639 > 0f) {
                let _e641 = open_1;
                if _e641 {
                    let _e642 = snowHaze_1;
                    local_58 = _e642;
                } else {
                    let _e643 = snowHaze_1;
                    let _e644 = p_17;
                    param_203 = _e644;
                    param_204 = 1i;
                    let _e645 = airCover_u0028_vf3_u003b_i1_u003b((&param_203), (&param_204));
                    local_58 = (_e643 * (1f - _e645));
                }
                let _e648 = local_58;
                let _e649 = fog_1;
                fog_1 = (_e649 + _e648);
            }
            let _e651 = fog_1;
            extinction = _e651;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e652 = v_5;
                if (_e652 < 8i) {
                    let _e654 = v_5;
                    let _e655 = volumes_1;
                    if (_e654 >= _e655) {
                        break;
                    }
                    let _e657 = v_5;
                    param_205 = _e657;
                    let _e658 = p_17;
                    param_206 = _e658;
                    let _e659 = time_3;
                    param_207 = _e659;
                    let _e660 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_205), (&param_206), (&param_207));
                    density_3 = _e660;
                    let _e661 = density_3;
                    if (_e661 <= 0f) {
                        continue;
                    }
                    let _e663 = v_5;
                    let _e669 = unnamed_1.fogData[((8i + (5i * _e663)) + 1i)];
                    material = _e669;
                    let _e670 = density_3;
                    let _e671 = extinction;
                    extinction = (_e671 + _e670);
                    let _e673 = material;
                    let _e675 = density_3;
                    let _e677 = smoke;
                    smoke = (_e677 + (_e673.xyz * _e675));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e679 = v_5;
                    v_5 = (_e679 + 1i);
                }
            }
            let _e681 = extinction;
            if (_e681 <= 0.0000001f) {
                continue;
            }
            let _e683 = sunlit;
            if _e683 {
                let _e684 = p_17;
                param_208 = _e684;
                let _e685 = sunShadow_u0028_vf3_u003b((&param_208));
                local_59 = _e685;
            } else {
                local_59 = 0f;
            }
            let _e686 = local_59;
            sun_2 = _e686;
            let _e687 = sun_2;
            if (_e687 > 0f) {
                let _e689 = p_17;
                param_209 = _e689;
                let _e690 = smokeSun_u0028_vf3_u003b((&param_209));
                let _e691 = sun_2;
                sun_2 = (_e691 * _e690);
            }
            let _e693 = clouds_2;
            let _e694 = sun_2;
            if (_e693 && (_e694 > 0f)) {
                let _e697 = p_17;
                param_210 = _e697;
                let _e698 = (*l_4);
                param_211 = _e698;
                let _e700 = unnamed.cloudLayer;
                param_212 = _e700;
                let _e702 = unnamed.cloudMap;
                param_213 = _e702;
                let _e703 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_210), (&param_211), (&param_212), (&param_213));
                let _e704 = sun_2;
                sun_2 = (_e704 * _e703);
            }
            let _e706 = sunPhase;
            let _e707 = sun_2;
            let _e711 = unnamed_1.fogData[48i];
            let _e716 = unnamed_1.fogData[5i];
            light_3 = ((_e711.xyz * (_e706 * _e707)) + _e716.xyz);
            let _e721 = unnamed_1.fogData[2i];
            let _e723 = fog_1;
            let _e725 = smoke;
            let _e727 = light_3;
            source_2 = (((_e721.xyz * _e723) + _e725) * _e727);
            let _e729 = lamps;
            phi_5439_ = _e729;
            if _e729 {
                let _e730 = smoke;
                phi_5439_ = any((_e730 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e734 = phi_5439_;
            if _e734 {
                let _e735 = smoke;
                let _e739 = unnamed_1.fogData[4i][1u];
                let _e741 = p_17;
                param_214 = _e741;
                let _e742 = t_6;
                param_215 = _e742;
                let _e743 = (*tile_4);
                param_216 = _e743;
                let _e744 = (*ray_15);
                param_217 = _e744;
                let _e745 = g_6;
                param_218 = _e745;
                let _e746 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_214), (&param_215), (&param_216), (&param_217), (&param_218));
                let _e748 = source_2;
                source_2 = (_e748 + ((_e735 * _e739) * _e746));
            }
            let _e750 = extinction;
            let _e752 = dt_1;
            fade = exp((-(_e750) * _e752));
            let _e755 = (*transmittance);
            let _e756 = source_2;
            let _e758 = fade;
            let _e761 = extinction;
            let _e764 = (*scattered_1);
            (*scattered_1) = (_e764 + (((_e756 * _e755) * (1f - _e758)) / vec3(_e761)));
            let _e766 = fade;
            let _e767 = (*transmittance);
            (*transmittance) = (_e767 * _e766);
            let _e769 = extinction;
            let _e770 = base;
            let _e772 = dt_1;
            let _e774 = thicker_1;
            thicker_1 = (_e774 + ((_e769 - _e770) * _e772));
            let _e776 = t_6;
            let _e777 = dt_1;
            passed = vec4((_e776 + (0.5f * _e777)));
            let _e781 = early_1;
            let _e782 = thicker_1;
            let _e784 = (*limit_5);
            let _e786 = passed;
            early_1 = select(_e781, vec4(_e782), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e784) >= _e786));
            let _e789 = late_1;
            let _e790 = thicker_1;
            let _e792 = (*limit_5);
            let _e794 = passed;
            late_1 = select(_e789, vec4(_e790), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e792) >= _e794));
            continue;
        } else {
            break;
        }
        continuing {
            let _e797 = k_6;
            k_6 = (_e797 + 1i);
        }
    }
    let _e799 = halos;
    if _e799 {
        let _e800 = (*eye_8);
        param_219 = _e800;
        let _e801 = (*ray_15);
        param_220 = _e801;
        let _e802 = (*limit_5);
        param_221 = _e802;
        let _e803 = (*offset_3);
        param_222 = _e803;
        let _e804 = (*tile_4);
        param_223 = _e804;
        let _e805 = rainHaze_1;
        param_224 = _e805;
        let _e806 = snowHaze_1;
        param_225 = _e806;
        let _e807 = cover_3;
        param_226 = _e807;
        let _e808 = early_1;
        param_227 = _e808;
        let _e809 = late_1;
        param_228 = _e809;
        let _e810 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226), (&param_227), (&param_228));
        let _e811 = (*scattered_1);
        (*scattered_1) = (_e811 + _e810);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_229: i32;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var b_8: vec2<f32>;
    var param_233: i32;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: f32;
    var phi_5682_: bool;
    var phi_5699_: bool;

    let _e242 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e242);
    v_6 = 0i;
    loop {
        let _e244 = v_6;
        if (_e244 < 8i) {
            let _e246 = v_6;
            let _e247 = volumes_2;
            if (_e246 >= _e247) {
                break;
            }
            let _e249 = v_6;
            let _e256 = unnamed_1.fogData[((8i + (5i * _e249)) + 4i)][0u];
            if (_e256 <= 0f) {
                continue;
            }
            let _e258 = v_6;
            param_229 = _e258;
            let _e259 = (*eye_9);
            param_230 = _e259;
            let _e260 = (*ray_16);
            param_231 = _e260;
            let _e261 = (*limit_6);
            param_232 = _e261;
            let _e262 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_229), (&param_230), (&param_231), (&param_232));
            a_13 = _e262;
            let _e263 = v_6;
            param_233 = _e263;
            let _e264 = (*eye_9);
            param_234 = _e264;
            let _e265 = (*other);
            param_235 = _e265.xyz;
            let _e268 = (*other)[3u];
            param_236 = _e268;
            let _e269 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_233), (&param_234), (&param_235), (&param_236));
            b_8 = _e269;
            let _e271 = a_13[1u];
            let _e273 = a_13[0u];
            let _e274 = (_e271 <= _e273);
            phi_5682_ = _e274;
            if _e274 {
                let _e276 = b_8[1u];
                let _e278 = b_8[0u];
                phi_5682_ = (_e276 <= _e278);
            }
            let _e281 = phi_5682_;
            if _e281 {
                continue;
            }
            let _e283 = a_13[1u];
            let _e285 = a_13[0u];
            let _e286 = (_e283 <= _e285);
            phi_5699_ = _e286;
            if !(_e286) {
                let _e289 = b_8[1u];
                let _e291 = b_8[0u];
                phi_5699_ = (_e289 <= _e291);
            }
            let _e294 = phi_5699_;
            if _e294 {
                return false;
            }
            let _e296 = a_13[0u];
            let _e298 = b_8[0u];
            let _e302 = a_13[1u];
            let _e304 = b_8[1u];
            let _e308 = v_6;
            let _e315 = unnamed_1.fogData[((8i + (5i * _e308)) + 1i)][3u];
            if ((max(abs((_e296 - _e298)), abs((_e302 - _e304))) * _e315) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e318 = v_6;
            v_6 = (_e318 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_3: f32;
    var sum_3: f32;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_237: i32;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: f32;
    var sphere_1: vec4<f32>;
    var local_60: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_5884_: bool;

    let _e244 = (*eye_10)[1u];
    let _e246 = (*ray_17)[1u];
    let _e247 = (*near_1);
    let _e251 = (*eye_10)[1u];
    let _e253 = (*ray_17)[1u];
    let _e254 = (*far_2);
    low_3 = min((_e244 + (_e246 * _e247)), (_e251 + (_e253 * _e254)));
    let _e261 = unnamed_1.fogData[2i][3u];
    let _e265 = unnamed_1.fogData[3i][1u];
    let _e267 = low_3;
    let _e271 = unnamed_1.fogData[3i][0u];
    let _e280 = unnamed.weatherData[0i][3u];
    let _e286 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e261 * exp((-(_e265) * max((_e267 - _e271), 0f)))) + (0.012f * _e280)) + (0.03f * _e286));
    let _e292 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e292);
    v_7 = 0i;
    loop {
        let _e294 = v_7;
        if (_e294 < 8i) {
            let _e296 = v_7;
            let _e297 = volumes_3;
            if (_e296 >= _e297) {
                break;
            }
            let _e299 = v_7;
            let _e306 = unnamed_1.fogData[((8i + (5i * _e299)) + 4i)][0u];
            if (_e306 > 0f) {
                let _e308 = v_7;
                param_237 = _e308;
                let _e309 = (*eye_10);
                param_238 = _e309;
                let _e310 = (*ray_17);
                param_239 = _e310;
                let _e311 = (*far_2);
                param_240 = _e311;
                let _e312 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_237), (&param_238), (&param_239), (&param_240));
                part_4 = _e312;
                let _e314 = part_4[1u];
                let _e316 = part_4[0u];
                let _e317 = (*near_1);
                if (_e314 > max(_e316, _e317)) {
                    let _e320 = v_7;
                    let _e327 = unnamed_1.fogData[((8i + (5i * _e320)) + 1i)][3u];
                    let _e329 = sum_3;
                    sum_3 = (_e329 + (1.7f * _e327));
                }
                continue;
            }
            let _e331 = v_7;
            let _e337 = unnamed_1.fogData[((8i + (5i * _e331)) + 0i)];
            sphere_1 = _e337;
            let _e338 = sphere_1;
            let _e340 = (*eye_10);
            local_60 = (_e338.xyz - _e340);
            let _e342 = local_60;
            let _e343 = (*ray_17);
            middle_1 = dot(_e342, _e343);
            let _e346 = sphere_1[3u];
            let _e348 = sphere_1[3u];
            r2_3 = (_e346 * _e348);
            let _e350 = r2_3;
            let _e351 = local_60;
            let _e352 = local_60;
            let _e354 = middle_1;
            let _e355 = middle_1;
            inside_5 = (_e350 - (dot(_e351, _e352) - (_e354 * _e355)));
            let _e359 = inside_5;
            if (_e359 <= 0f) {
                continue;
            }
            let _e361 = inside_5;
            reach_2 = sqrt(_e361);
            let _e363 = inside_5;
            let _e364 = r2_3;
            depth_4 = (_e363 / _e364);
            let _e366 = middle_1;
            let _e367 = reach_2;
            let _e369 = (*far_2);
            let _e370 = ((_e366 - _e367) < _e369);
            phi_5884_ = _e370;
            if _e370 {
                let _e371 = middle_1;
                let _e372 = reach_2;
                let _e374 = (*near_1);
                phi_5884_ = ((_e371 + _e372) > _e374);
            }
            let _e377 = phi_5884_;
            if _e377 {
                let _e378 = depth_4;
                let _e380 = depth_4;
                let _e382 = v_7;
                let _e389 = unnamed_1.fogData[((8i + (5i * _e382)) + 1i)][3u];
                let _e391 = sum_3;
                sum_3 = (_e391 + (((1.7f * _e378) * _e380) * _e389));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e393 = v_7;
            v_7 = (_e393 + 1i);
        }
    }
    let _e395 = sum_3;
    return _e395;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_5: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e226 = (*position_1);
    let _e227 = (*size_5);
    ndc = (((_e226 / vec2<f32>(_e227)) * 2f) - vec2(1f));
    let _e234 = ndc[1u];
    ndc[1u] = -(_e234);
    let _e237 = ndc;
    return _e237;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_10: ptr<function, vec2<i32>>, size_6: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_241: vec2<f32>;
    var param_242: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_61: vec4<f32>;

    let _e232 = (*at_10);
    texel_5 = (vec2(2i) * _e232);
    let _e237 = unnamed_1.fogMatrices[0i];
    let _e238 = texel_5;
    param_241 = (vec2<f32>(_e238) + vec2(1f));
    let _e242 = (*size_6);
    param_242 = _e242;
    let _e243 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_241), (&param_242));
    let _e244 = texel_5;
    let _e245 = textureLoad(sceneDepthTexture, _e244, 0i);
    hit = (_e237 * vec4<f32>(_e243.x, _e243.y, _e245.x, 1f));
    let _e251 = hit;
    let _e254 = hit[3u];
    let _e259 = unnamed_1.fogData[0i];
    path = ((_e251.xyz / vec3(_e254)) - _e259.xyz);
    let _e262 = path;
    dist_1 = length(_e262);
    let _e264 = dist_1;
    let _e266 = dist_1;
    if ((_e264 > 0.00001f) && (_e266 < 1000000000000000000000000000000f)) {
        let _e269 = path;
        let _e270 = dist_1;
        let _e272 = (_e269 / vec3(_e270));
        let _e273 = dist_1;
        let _e277 = unnamed_1.fogData[3i][3u];
        local_61 = vec4<f32>(_e272.x, _e272.y, _e272.z, min(_e273, _e277));
    } else {
        local_61 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e283 = local_61;
    return _e283;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_7: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_1: vec2<i32>;
    var first_6: vec2<i32>;
    var f_6: vec2<f32>;
    var weights: vec4<f32>;
    var across_3: vec2<i32>;
    var right: vec2<i32>;
    var below_1: vec2<i32>;
    var a_14: vec4<f32>;
    var param_243: vec2<i32>;
    var param_244: vec2<i32>;
    var b_9: vec4<f32>;
    var param_245: vec2<i32>;
    var param_246: vec2<i32>;
    var c_8: vec4<f32>;
    var param_247: vec2<i32>;
    var param_248: vec2<i32>;
    var d_4: vec4<f32>;
    var param_249: vec2<i32>;
    var param_250: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_3: f32;
    var density_4: f32;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: f32;
    var param_254: f32;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: f32;
    var param_258: vec4<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: f32;
    var param_262: vec4<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: f32;
    var param_266: vec4<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: f32;
    var param_270: vec4<f32>;
    var sum_4: f32;
    var phi_6061_: bool;

    let _e273 = (*size_7);
    last_1 = ((_e273 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e279 = (*texel_6);
    first_6 = ((_e279 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e285 = (*texel_6);
    f_6 = (vec2(0.75f) - (vec2<f32>((_e285 & vec2(1i))) * 0.5f));
    let _e293 = f_6[0u];
    let _e296 = f_6[1u];
    let _e300 = f_6[0u];
    let _e302 = f_6[1u];
    let _e306 = f_6[0u];
    let _e309 = f_6[1u];
    let _e312 = f_6[0u];
    let _e314 = f_6[1u];
    weights = vec4<f32>(((1f - _e293) * (1f - _e296)), (_e300 * (1f - _e302)), ((1f - _e306) * _e309), (_e312 * _e314));
    let _e317 = first_6;
    let _e320 = last_1;
    across_3 = min((_e317 + vec2(1i)), _e320);
    let _e322 = first_6;
    first_6 = max(_e322, vec2<i32>(0i, 0i));
    let _e325 = across_3[0u];
    let _e327 = first_6[1u];
    right = vec2<i32>(_e325, _e327);
    let _e330 = first_6[0u];
    let _e332 = across_3[1u];
    below_1 = vec2<i32>(_e330, _e332);
    let _e334 = first_6;
    param_243 = _e334;
    let _e335 = (*size_7);
    param_244 = _e335;
    let _e336 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_243), (&param_244));
    a_14 = _e336;
    let _e337 = right;
    param_245 = _e337;
    let _e338 = (*size_7);
    param_246 = _e338;
    let _e339 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_245), (&param_246));
    b_9 = _e339;
    let _e340 = below_1;
    param_247 = _e340;
    let _e341 = (*size_7);
    param_248 = _e341;
    let _e342 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_247), (&param_248));
    c_8 = _e342;
    let _e343 = across_3;
    param_249 = _e343;
    let _e344 = (*size_7);
    param_250 = _e344;
    let _e345 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_249), (&param_250));
    d_4 = _e345;
    let _e347 = a_14[3u];
    let _e349 = b_9[3u];
    let _e351 = c_8[3u];
    let _e353 = d_4[3u];
    ends = vec4<f32>(_e347, _e349, _e351, _e353);
    let _e355 = (*limit_7);
    let _e357 = ends[0u];
    let _e359 = ends[1u];
    let _e362 = ends[2u];
    let _e364 = ends[3u];
    near_2 = min(_e355, min(min(_e357, _e359), min(_e362, _e364)));
    let _e368 = (*limit_7);
    let _e370 = ends[0u];
    let _e372 = ends[1u];
    let _e375 = ends[2u];
    let _e377 = ends[3u];
    far_3 = max(_e368, max(max(_e370, _e372), max(_e375, _e377)));
    let _e381 = (*eye_11);
    param_251 = _e381;
    let _e382 = (*ray_18);
    param_252 = _e382;
    let _e383 = near_2;
    param_253 = _e383;
    let _e384 = far_3;
    param_254 = _e384;
    let _e385 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_251), (&param_252), (&param_253), (&param_254));
    density_4 = _e385;
    let _e386 = far_3;
    let _e387 = near_2;
    let _e389 = density_4;
    let _e391 = (((_e386 - _e387) * _e389) > 0.25f);
    phi_6061_ = _e391;
    if !(_e391) {
        let _e393 = weights;
        let _e394 = ends;
        let _e396 = (*limit_7);
        let _e399 = density_4;
        phi_6061_ = ((abs((dot(_e393, _e394) - _e396)) * _e399) > 0.02f);
    }
    let _e403 = phi_6061_;
    if _e403 {
        let _e404 = ends;
        let _e405 = (*limit_7);
        let _e409 = density_4;
        let _e413 = weights;
        weights = (_e413 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e404 - vec4(_e405))) * _e409) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e418 = unnamed_1.fogData[5i][3u];
    if (_e418 > 0f) {
        let _e420 = (*eye_11);
        param_255 = _e420;
        let _e421 = (*ray_18);
        param_256 = _e421;
        let _e422 = (*limit_7);
        param_257 = _e422;
        let _e423 = a_14;
        param_258 = _e423;
        let _e424 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_255), (&param_256), (&param_257), (&param_258));
        let _e426 = (*eye_11);
        param_259 = _e426;
        let _e427 = (*ray_18);
        param_260 = _e427;
        let _e428 = (*limit_7);
        param_261 = _e428;
        let _e429 = b_9;
        param_262 = _e429;
        let _e430 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_259), (&param_260), (&param_261), (&param_262));
        let _e432 = (*eye_11);
        param_263 = _e432;
        let _e433 = (*ray_18);
        param_264 = _e433;
        let _e434 = (*limit_7);
        param_265 = _e434;
        let _e435 = c_8;
        param_266 = _e435;
        let _e436 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_263), (&param_264), (&param_265), (&param_266));
        let _e438 = (*eye_11);
        param_267 = _e438;
        let _e439 = (*ray_18);
        param_268 = _e439;
        let _e440 = (*limit_7);
        param_269 = _e440;
        let _e441 = d_4;
        param_270 = _e441;
        let _e442 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_267), (&param_268), (&param_269), (&param_270));
        let _e445 = weights;
        weights = (_e445 * vec4<f32>(select(0f, 1f, _e424), select(0f, 1f, _e430), select(0f, 1f, _e436), select(0f, 1f, _e442)));
    }
    let _e447 = weights;
    sum_4 = dot(_e447, vec4<f32>(1f, 1f, 1f, 1f));
    let _e449 = sum_4;
    if (_e449 <= 0f) {
        return false;
    }
    let _e452 = weights[0u];
    let _e453 = first_6;
    let _e454 = textureLoad(marchedTexture, _e453, 0i);
    let _e457 = weights[1u];
    let _e458 = right;
    let _e459 = textureLoad(marchedTexture, _e458, 0i);
    let _e463 = weights[2u];
    let _e464 = below_1;
    let _e465 = textureLoad(marchedTexture, _e464, 0i);
    let _e469 = weights[3u];
    let _e470 = across_3;
    let _e471 = textureLoad(marchedTexture, _e470, 0i);
    let _e474 = sum_4;
    (*fog_2) = (((((_e454 * _e452) + (_e459 * _e457)) + (_e465 * _e463)) + (_e471 * _e469)) / vec4(_e474));
    return true;
}

fn dither_u0028_vf2_u003b(p_18: ptr<function, vec2<f32>>) -> f32 {
    let _e224 = (*p_18);
    return fract((52.982918f * fract(dot(_e224, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_62: vec3<f32>;

    let _e227 = (*v_8);
    let _e228 = (*v_8);
    length2_ = dot(_e227, _e228);
    let _e230 = length2_;
    if (_e230 > 0.00000000000000000001f) {
        let _e232 = (*v_8);
        let _e233 = length2_;
        local_62 = (_e232 * inverseSqrt(_e233));
    } else {
        let _e236 = (*fallback);
        local_62 = _e236;
    }
    let _e237 = local_62;
    return _e237;
}

fn main_1() {
    var size_8: vec2<i32>;
    var texel_7: vec2<i32>;
    var local_63: vec2<i32>;
    var position_2: vec2<f32>;
    var local_64: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_271: vec2<f32>;
    var param_272: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_12: vec3<f32>;
    var l_5: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var sunScale: f32;
    var local_65: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_19: vec3<f32>;
    var time_4: f32;
    var limit_8: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_66: i32;
    var offset_4: f32;
    var param_275: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_276: vec2<i32>;
    var param_277: vec2<i32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: f32;
    var param_281: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: f32;
    var param_286: i32;
    var param_287: f32;
    var param_288: vec2<i32>;
    var param_289: vec3<f32>;
    var param_290: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight: f32;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: f32;
    var param_295: i32;
    var param_296: f32;
    var param_297: vec2<i32>;
    var param_298: vec3<f32>;
    var param_299: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var cloud: vec4<f32>;
    var param_302: vec2<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: vec2<f32>;
    var param_306: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: f32;
    var param_310: f32;
    var param_311: vec3<f32>;
    var param_312: vec2<i32>;
    var param_313: bool;
    var param_314: f32;
    var param_315: f32;
    var param_316: f32;
    var param_317: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: f32;
    var param_320: vec3<f32>;
    var param_321: f32;
    var added: vec3<f32>;
    var param_322: vec3<f32>;
    var veil: f32;
    var phi_6453_: bool;
    var phi_6538_: bool;
    var phi_6559_: bool;
    var phi_6645_: bool;
    var phi_6762_: bool;
    var phi_6763_: bool;

    let _e322 = textureDimensions(sceneDepthTexture, 0i);
    size_8 = vec2<i32>(_e322);
    let _e327 = unnamed_1.fogData[52i][3u];
    if (i32(_e327) == 1i) {
        let _e330 = gl_FragCoord_1;
        local_63 = (vec2(2i) * vec2<i32>(_e330.xy));
    } else {
        let _e335 = gl_FragCoord_1;
        local_63 = vec2<i32>(_e335.xy);
    }
    let _e338 = local_63;
    let _e339 = size_8;
    texel_7 = min(_e338, (_e339 - vec2(1i)));
    let _e346 = unnamed_1.fogData[52i][3u];
    if (i32(_e346) == 1i) {
        let _e349 = texel_7;
        local_64 = (vec2<f32>(_e349) + vec2(1f));
    } else {
        let _e353 = gl_FragCoord_1;
        local_64 = _e353.xy;
    }
    let _e355 = local_64;
    position_2 = _e355;
    let _e356 = position_2;
    param_271 = _e356;
    let _e357 = size_8;
    param_272 = _e357;
    let _e358 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_271), (&param_272));
    ndc_1 = _e358;
    let _e359 = texel_7;
    let _e360 = textureLoad(sceneDepthTexture, _e359, 0i);
    d_5 = _e360.x;
    let _e362 = d_5;
    sky_1 = (_e362 <= 0f);
    let _e366 = unnamed_1.fogMatrices[0i];
    let _e367 = ndc_1;
    let _e368 = d_5;
    hit_1 = (_e366 * vec4<f32>(_e367.x, _e367.y, _e368, 1f));
    let _e375 = unnamed_1.fogData[0i];
    eye_12 = _e375.xyz;
    let _e379 = unnamed_1.fogData[1i];
    param_273 = _e379.xyz;
    param_274 = vec3<f32>(0f, 0f, 0f);
    let _e381 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
    l_5 = _e381;
    let _e382 = l_5;
    let _e383 = l_5;
    if (dot(_e382, _e383) > 0f) {
        let _e389 = unnamed_1.fogData[4i][0u];
        local_65 = _e389;
    } else {
        local_65 = 0f;
    }
    let _e390 = local_65;
    sunScale = _e390;
    let _e391 = hit_1;
    let _e394 = hit_1[3u];
    let _e397 = eye_12;
    path_1 = ((_e391.xyz / vec3(_e394)) - _e397);
    let _e399 = path_1;
    dist_2 = length(_e399);
    let _e401 = dist_2;
    let _e403 = !((_e401 > 0.00001f));
    phi_6453_ = _e403;
    if !(_e403) {
        let _e405 = dist_2;
        phi_6453_ = !((_e405 < 1000000000000000000000000000000f));
    }
    let _e409 = phi_6453_;
    if _e409 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e410 = path_1;
    let _e411 = dist_2;
    ray_19 = (_e410 / vec3(_e411));
    let _e417 = unnamed_1.fogData[0i][3u];
    time_4 = _e417;
    let _e418 = dist_2;
    let _e422 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e418, _e422);
    let _e427 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e427), 1i);
    let _e430 = gl_FragCoord_1;
    rows_1 = _e430.xy;
    let _e435 = unnamed_1.fogData[52i][3u];
    if (i32(_e435) == 1i) {
        let _e439 = size_8[1u];
        local_66 = ((_e439 + 1i) / 2i);
    } else {
        let _e443 = size_8[1u];
        local_66 = _e443;
    }
    let _e444 = local_66;
    let _e447 = rows_1[1u];
    rows_1[1u] = (f32(_e444) - _e447);
    let _e450 = rows_1;
    param_275 = _e450;
    let _e451 = dither_u0028_vf2_u003b((&param_275));
    let _e455 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e451 + fract(_e455)));
    let _e461 = unnamed.localLights[1i];
    grid_2 = _e461;
    let _e462 = ndc_1;
    let _e466 = grid_2;
    let _e470 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e462 * 0.5f) + vec2(0.5f)) * _e466.xy)), vec2<f32>(0f, 0f), max((_e470.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e480 = unnamed_1.fogData[6i][1u];
    let _e481 = (_e480 > 0f);
    phi_6538_ = _e481;
    if _e481 {
        let _e485 = unnamed_1.fogData[7i][3u];
        phi_6538_ = (_e485 > 0f);
    }
    let _e488 = phi_6538_;
    clouds_3 = _e488;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e492 = unnamed_1.fogData[52i][3u];
    let _e494 = (i32(_e492) == 2i);
    phi_6559_ = _e494;
    if _e494 {
        let _e495 = texel_7;
        param_276 = _e495;
        let _e496 = size_8;
        param_277 = _e496;
        let _e497 = eye_12;
        param_278 = _e497;
        let _e498 = ray_19;
        param_279 = _e498;
        let _e499 = limit_8;
        param_280 = _e499;
        let _e500 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_276), (&param_277), (&param_278), (&param_279), (&param_280), (&param_281));
        let _e501 = param_281;
        blended = _e501;
        phi_6559_ = _e500;
    }
    let _e503 = phi_6559_;
    if _e503 {
        let _e504 = blended;
        scattered_2 = _e504.xyz;
        let _e507 = blended[3u];
        transmittance_1 = _e507;
    } else {
        let _e508 = eye_12;
        param_282 = _e508;
        let _e509 = ray_19;
        param_283 = _e509;
        let _e510 = l_5;
        param_284 = _e510;
        let _e511 = limit_8;
        param_285 = _e511;
        let _e512 = steps_2;
        param_286 = _e512;
        let _e513 = offset_4;
        param_287 = _e513;
        let _e514 = tile_5;
        param_288 = _e514;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_282), (&param_283), (&param_284), (&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290));
        let _e515 = param_289;
        scattered_2 = _e515;
        let _e516 = param_290;
        transmittance_1 = _e516;
    }
    let _e520 = unnamed_1.fogData[52i][3u];
    if (i32(_e520) == 1i) {
        let _e523 = scattered_2;
        let _e526 = clamp(_e523, vec3(0f), vec3(65504f));
        let _e527 = transmittance_1;
        pixel = vec4<f32>(_e526.x, _e526.y, _e526.z, _e527);
        return;
    }
    let _e532 = transmittance_1;
    clearing_1 = _e532;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e533 = dist_2;
    smokeAt = _e533;
    let _e537 = unnamed_1.fogData[48i][3u];
    if (i32(_e537) > 0i) {
        let _e540 = texel_7;
        let _e541 = textureLoad(resolvedSmokeTexture, _e540, 0i);
        smoke_1 = _e541;
        let _e543 = smoke_1[3u];
        smoke_1[3u] = clamp(_e543, 0f, 1f);
        let _e546 = scattered_2;
        let _e547 = transmittance_1;
        air = vec4<f32>(_e546.x, _e546.y, _e546.z, _e547);
        let _e553 = smoke_1[3u];
        let _e554 = (_e553 > 0f);
        phi_6645_ = _e554;
        if !(_e554) {
            let _e556 = smoke_1;
            phi_6645_ = any((_e556.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e561 = phi_6645_;
        if _e561 {
            let _e562 = texel_7;
            let _e563 = textureLoad(accumulationLayerTexture, _e562, 0i);
            layered = _e563;
            let _e567 = unnamed_1.fogData[48i][3u];
            let _e572 = layered[((i32(_e567) - 1i) / 4i)];
            weight = _e572;
            let _e573 = weight;
            if (_e573 > 0.0001f) {
                let _e578 = unnamed_1.fogData[48i][3u];
                let _e583 = layered[((i32(_e578) - 1i) & 3i)];
                let _e584 = weight;
                let _e586 = dist_2;
                smokeAt = clamp((_e583 / _e584), 0.001f, _e586);
            }
            let _e588 = smokeAt;
            let _e589 = limit_8;
            if (_e588 < _e589) {
                let _e591 = steps_2;
                let _e594 = eye_12;
                param_291 = _e594;
                let _e595 = ray_19;
                param_292 = _e595;
                let _e596 = l_5;
                param_293 = _e596;
                let _e597 = smokeAt;
                param_294 = _e597;
                param_295 = clamp((_e591 / 3i), 1i, 16i);
                let _e598 = offset_4;
                param_296 = _e598;
                let _e599 = tile_5;
                param_297 = _e599;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_291), (&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299));
                let _e600 = param_298;
                air[0u] = _e600.x;
                air[1u] = _e600.y;
                air[2u] = _e600.z;
                let _e607 = param_299;
                air[3u] = _e607;
            }
        }
    }
    let _e612 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e612 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e614 = layer_5;
    if _e614 {
        let _e615 = eye_12;
        param_300 = _e615;
        let _e616 = ray_19;
        param_301 = _e616;
        let _e617 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
        span_6 = _e617;
        let _e618 = sky_1;
        if !(_e618) {
            let _e621 = span_6[1u];
            let _e622 = dist_2;
            span_6[1u] = min(_e621, _e622);
        }
        let _e626 = span_6[1u];
        let _e628 = span_6[0u];
        if (_e626 > _e628) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e633 = unnamed_1.fogData[49i][3u];
            let _e634 = (_e633 > 0.5f);
            phi_6763_ = _e634;
            if _e634 {
                let _e635 = sky_1;
                phi_6762_ = _e635;
                if !(_e635) {
                    let _e637 = dist_2;
                    let _e639 = span_6[1u];
                    phi_6762_ = (_e637 > _e639);
                }
                let _e642 = phi_6762_;
                phi_6763_ = _e642;
            }
            let _e644 = phi_6763_;
            if _e644 {
                let _e645 = gl_FragCoord_1;
                let _e647 = size_8;
                param_302 = (_e645.xy / vec2<f32>(_e647));
                let _e650 = cloudPicture_u0028_vf2_u003b((&param_302));
                cloud = _e650;
            }
            let _e652 = cloud[3u];
            if (_e652 < 0f) {
                let _e654 = eye_12;
                param_303 = _e654;
                let _e655 = ray_19;
                param_304 = _e655;
                let _e656 = span_6;
                param_305 = _e656;
                let _e657 = offset_4;
                param_306 = _e657;
                let _e658 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_303), (&param_304), (&param_305), (&param_306));
                cloud = _e658;
            }
            let _e659 = transmittance_1;
            let _e660 = cloud;
            let _e663 = scattered_2;
            scattered_2 = (_e663 + (_e660.xyz * _e659));
            let _e666 = cloud[3u];
            let _e667 = transmittance_1;
            transmittance_1 = (_e667 * _e666);
            let _e669 = smokeAt;
            let _e671 = span_6[1u];
            if (_e669 > _e671) {
                let _e673 = air;
                let _e676 = air[3u];
                let _e677 = cloud;
                let _e680 = (_e673.xyz + (_e677.xyz * _e676));
                let _e682 = air[3u];
                let _e684 = cloud[3u];
                air = vec4<f32>(_e680.x, _e680.y, _e680.z, (_e682 * _e684));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e693 = unnamed.weatherData[21i][0u];
    let _e697 = unnamed.weatherData[21i][1u];
    if ((_e693 + _e697) > 0f) {
        let _e703 = unnamed_1.fogMatrices[0i][0];
        let _e708 = size_8[0u];
        let _e711 = hit_1[3u];
        let _e713 = dist_2;
        pixelAngle_1 = ((2f * length(_e703.xyz)) / (f32(_e708) * max((abs(_e711) * _e713), 0.00000000000000000001f)));
        let _e718 = eye_12;
        param_307 = _e718;
        let _e719 = ray_19;
        param_308 = _e719;
        let _e720 = dist_2;
        param_309 = _e720;
        let _e721 = time_4;
        param_310 = _e721;
        let _e722 = l_5;
        param_311 = _e722;
        let _e723 = tile_5;
        param_312 = _e723;
        let _e724 = clouds_3;
        param_313 = _e724;
        let _e725 = clearing_1;
        param_314 = _e725;
        let _e726 = limit_8;
        param_315 = _e726;
        let _e727 = pixelAngle_1;
        param_316 = _e727;
        let _e728 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_307), (&param_308), (&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316), (&param_317));
        let _e729 = param_317;
        glow_3 = _e729;
        flakes = _e728;
        let _e730 = scattered_2;
        let _e732 = flakes[3u];
        let _e735 = flakes;
        scattered_2 = ((_e730 * (1f - _e732)) + _e735.xyz);
        let _e739 = flakes[3u];
        let _e741 = transmittance_1;
        transmittance_1 = (_e741 * (1f - _e739));
        let _e743 = air;
        let _e746 = flakes[3u];
        let _e749 = flakes;
        let _e751 = ((_e743.xyz * (1f - _e746)) + _e749.xyz);
        let _e753 = air[3u];
        let _e755 = flakes[3u];
        air = vec4<f32>(_e751.x, _e751.y, _e751.z, (_e753 * (1f - _e755)));
        let _e765 = unnamed_1.fogData[1i][3u];
        let _e766 = glow_3;
        glow_3 = (_e766 * _e765);
    }
    let _e768 = scattered_2;
    let _e772 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e768 * _e772);
    let _e774 = air;
    let _e779 = unnamed_1.fogData[1i][3u];
    nearer = (_e774.xyz * _e779);
    let _e782 = smoke_1[3u];
    open_2 = (1f - _e782);
    let _e787 = unnamed_1.fogData[4i][3u];
    if (_e787 > 0.5f) {
        let _e789 = radiance_1;
        let _e790 = open_2;
        let _e792 = nearer;
        let _e794 = smoke_1[3u];
        let _e797 = smoke_1;
        let _e800 = air[3u];
        let _e803 = glow_3;
        let _e807 = clamp(((((_e789 * _e790) + (_e792 * _e794)) + (_e797.xyz * _e800)) + _e803), vec3(0f), vec3(65504f));
        let _e808 = transmittance_1;
        let _e809 = open_2;
        pixel = vec4<f32>(_e807.x, _e807.y, _e807.z, (_e808 * _e809));
        return;
    }
    let _e815 = transmittance_1;
    coverage_1 = (1f - _e815);
    let _e817 = radiance_1;
    param_318 = _e817;
    let _e818 = coverage_1;
    param_319 = _e818;
    let _e819 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_318), (&param_319));
    display = _e819;
    let _e820 = display;
    let _e821 = offset_4;
    let _e824 = coverage_1;
    display = max((_e820 + vec3((((_e821 - 0.5f) / 255f) * _e824))), vec3(0f));
    let _e833 = unnamed_1.fogData[48i][3u];
    if (i32(_e833) > 0i) {
        let _e836 = display;
        let _e837 = open_2;
        let _e840 = air[3u];
        let _e842 = nearer;
        param_320 = _e842;
        param_321 = (1f - _e840);
        let _e843 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_320), (&param_321));
        let _e845 = smoke_1[3u];
        let _e848 = smoke_1;
        let _e851 = air[3u];
        display = (((_e836 * _e837) + (_e843 * _e845)) + (_e848.xyz * _e851));
    }
    let _e854 = glow_3;
    param_322 = _e854;
    let _e855 = linearToSrgb_u0028_vf3_u003b((&param_322));
    added = (_e855 * 0.5f);
    let _e858 = added[0u];
    let _e860 = added[1u];
    let _e862 = added[2u];
    veil = min(_e858, min(_e860, _e862));
    let _e865 = display;
    let _e866 = veil;
    let _e869 = added;
    let _e870 = ((_e865 * (1f - _e866)) + _e869);
    let _e871 = transmittance_1;
    let _e872 = open_2;
    let _e874 = veil;
    pixel = vec4<f32>(_e870.x, _e870.y, _e870.z, ((_e871 * _e872) * (1f - _e874)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
