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
@group(2) @binding(12)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(13)
var cloudNoiseSampler: sampler;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e216 = (*c);
    (*c) = clamp(_e216, vec3(0f), vec3(1f));
    let _e220 = (*c);
    let _e225 = (*c);
    let _e227 = (*c);
    return select(((pow(_e220, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e225 * 12.92f), (_e227 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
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
    var local: f32;
    var phi_362_: bool;
    var phi_370_: bool;

    let _e230 = (*layer)[1u];
    let _e231 = (_e230 <= 0f);
    phi_362_ = _e231;
    if !(_e231) {
        let _e234 = (*map)[3u];
        phi_362_ = (_e234 <= 0f);
    }
    let _e237 = phi_362_;
    phi_370_ = _e237;
    if !(_e237) {
        let _e240 = (*l)[1u];
        phi_370_ = (_e240 <= 0.01f);
    }
    let _e243 = phi_370_;
    if _e243 {
        return 1f;
    }
    let _e245 = (*p)[1u];
    let _e247 = (*layer)[0u];
    let _e250 = (*layer)[1u];
    h = max(((_e245 - _e247) / _e250), 0f);
    let _e253 = h;
    if (_e253 >= 1f) {
        return 1f;
    }
    let _e255 = (*p);
    let _e257 = (*l);
    let _e260 = (*layer)[0u];
    let _e262 = (*p)[1u];
    let _e265 = (*l)[1u];
    let _e269 = (*layer);
    let _e273 = (*map)[0u];
    at = ((((_e255.xz + (_e257.xz * ((_e260 - _e262) / _e265))) - _e269.zw) * _e273) - vec2(0.5f));
    let _e277 = at;
    side = abs(((_e277 / vec2(127.5f)) - vec2(1f)));
    let _e284 = side[0u];
    let _e286 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e284, _e286)));
    let _e291 = (*map)[2u];
    light = _e291;
    let _e292 = inside;
    if (_e292 > 0f) {
        let _e294 = at;
        let _e297 = (*map)[1u];
        texel = (vec2<i32>(_e294) + vec2<i32>(i32(_e297), 0i));
        let _e301 = at;
        f = fract(_e301);
        let _e303 = texel;
        let _e304 = textureLoad(localLightDataTexture, _e303, 0i);
        let _e305 = texel;
        let _e307 = textureLoad(localLightDataTexture, (_e305 + vec2<i32>(1i, 0i)), 0i);
        let _e309 = f[0u];
        let _e312 = texel;
        let _e314 = textureLoad(localLightDataTexture, (_e312 + vec2<i32>(0i, 1i)), 0i);
        let _e315 = texel;
        let _e317 = textureLoad(localLightDataTexture, (_e315 + vec2<i32>(1i, 1i)), 0i);
        let _e319 = f[0u];
        let _e323 = f[1u];
        depth = mix(mix(_e304, _e307, vec4(_e309)), mix(_e314, _e317, vec4(_e319)), vec4(_e323));
        let _e326 = h;
        part = i32((4f * _e326));
        let _e329 = light;
        let _e330 = part;
        let _e332 = depth[_e330];
        let _e333 = part;
        if (_e333 < 3i) {
            let _e335 = part;
            let _e338 = depth[(_e335 + 1i)];
            local = _e338;
        } else {
            local = 0f;
        }
        let _e339 = local;
        let _e340 = h;
        let _e346 = inside;
        light = mix(_e329, exp(-(mix(_e332, _e339, fract((4f * _e340))))), _e346);
    }
    let _e348 = light;
    let _e350 = (*map)[3u];
    return mix(1f, _e348, _e350);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_1: f32;
    var local_2: f32;
    var smokeAfter: f32;
    var local_3: f32;

    let _e224 = (*at_1);
    (*at_1) = clamp(_e224, 0f, 8f);
    let _e226 = (*at_1);
    k = min(i32(_e226), 7i);
    let _e229 = k;
    if (_e229 == 0i) {
        local_1 = 0f;
    } else {
        let _e231 = k;
        if (_e231 <= 4i) {
            let _e233 = k;
            let _e236 = (*smokeNear)[(_e233 - 1i)];
            local_2 = _e236;
        } else {
            let _e237 = k;
            let _e240 = (*smokeFar)[(_e237 - 5i)];
            local_2 = _e240;
        }
        let _e241 = local_2;
        local_1 = _e241;
    }
    let _e242 = local_1;
    before = _e242;
    let _e243 = k;
    if (_e243 < 4i) {
        let _e245 = k;
        let _e247 = (*smokeNear)[_e245];
        local_3 = _e247;
    } else {
        let _e248 = k;
        let _e251 = (*smokeFar)[(_e248 - 4i)];
        local_3 = _e251;
    }
    let _e252 = local_3;
    smokeAfter = _e252;
    let _e253 = before;
    let _e254 = smokeAfter;
    let _e255 = (*at_1);
    let _e256 = k;
    return exp(-(mix(_e253, _e254, (_e255 - f32(_e256)))));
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
    var local_4: f32;
    var local_5: f32;
    var param: vec4<f32>;
    var param_1: vec4<f32>;
    var param_2: f32;
    var phi_1469_: bool;
    var phi_1480_: bool;

    let _e236 = unnamed.smokeMap[3i][2u];
    if (_e236 < 0.5f) {
        return 1f;
    }
    let _e240 = unnamed.smokeMap[2i];
    let _e241 = (*p_1);
    at_2 = dot(_e240, vec4<f32>(_e241.x, _e241.y, _e241.z, 1f));
    let _e249 = unnamed.smokeMap[0i];
    let _e250 = (*p_1);
    let _e258 = unnamed.smokeMap[1i];
    let _e259 = (*p_1);
    uv = vec2<f32>(dot(_e249, vec4<f32>(_e250.x, _e250.y, _e250.z, 1f)), dot(_e258, vec4<f32>(_e259.x, _e259.y, _e259.z, 1f)));
    let _e266 = at_2;
    let _e267 = (_e266 <= 0f);
    phi_1469_ = _e267;
    if !(_e267) {
        let _e269 = uv;
        phi_1469_ = any((_e269 < vec2<f32>(0f, 0f)));
    }
    let _e273 = phi_1469_;
    phi_1480_ = _e273;
    if !(_e273) {
        let _e275 = uv;
        let _e279 = unnamed.smokeMap[3i][1u];
        phi_1480_ = any((_e275 >= vec2((_e279 - 1f))));
    }
    let _e285 = phi_1480_;
    if _e285 {
        return 1f;
    }
    let _e286 = uv;
    a = vec2<i32>(_e286);
    side_1 = vec2<i32>(2i, 1i);
    let _e291 = unnamed.smokeMap[3i][0u];
    let _e294 = a;
    let _e295 = side_1;
    corner = (vec2<i32>(i32(_e291), 0i) + (_e294 * _e295));
    let _e298 = uv;
    let _e299 = a;
    f_1 = (_e298 - vec2<f32>(_e299));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e302 = n;
        if (_e302 < 4i) {
            let _e304 = n;
            let _e306 = n;
            smokeStep = vec2<i32>((_e304 & 1i), (_e306 >> u32(1i)));
            let _e310 = corner;
            let _e311 = smokeStep;
            let _e312 = side_1;
            texel_1 = (_e310 + (_e311 * _e312));
            let _e316 = smokeStep[0u];
            if (_e316 == 1i) {
                let _e319 = f_1[0u];
                local_4 = _e319;
            } else {
                let _e321 = f_1[0u];
                local_4 = (1f - _e321);
            }
            let _e323 = local_4;
            let _e325 = smokeStep[1u];
            if (_e325 == 1i) {
                let _e328 = f_1[1u];
                local_5 = _e328;
            } else {
                let _e330 = f_1[1u];
                local_5 = (1f - _e330);
            }
            let _e332 = local_5;
            share = (_e323 * _e332);
            let _e334 = share;
            let _e335 = texel_1;
            let _e336 = textureLoad(localLightDataTexture, _e335, 0i);
            let _e338 = smokeNear_1;
            smokeNear_1 = (_e338 + (_e336 * _e334));
            let _e340 = share;
            let _e341 = texel_1;
            let _e343 = textureLoad(localLightDataTexture, (_e341 + vec2<i32>(1i, 0i)), 0i);
            let _e345 = smokeFar_1;
            smokeFar_1 = (_e345 + (_e343 * _e340));
            continue;
        } else {
            break;
        }
        continuing {
            let _e347 = n;
            n = (_e347 + 1i);
        }
    }
    let _e349 = smokeNear_1;
    param = _e349;
    let _e350 = smokeFar_1;
    param_1 = _e350;
    let _e351 = at_2;
    param_2 = _e351;
    let _e352 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param), (&param_1), (&param_2));
    return _e352;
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
    var phi_1189_: bool;
    var phi_1196_: bool;
    var phi_1275_: bool;
    var phi_1282_: bool;

    let _e227 = unnamed.cascadeView[3u];
    count = i32(_e227);
    let _e229 = count;
    if (_e229 == 0i) {
        let _e233 = unnamed_1.fogMatrices[1i];
        let _e234 = (*p_2);
        c_1 = (_e233 * vec4<f32>(_e234.x, _e234.y, _e234.z, 1f));
        let _e240 = c_1;
        let _e243 = c_1[3u];
        q = (_e240.xyz / vec3(_e243));
        let _e246 = q;
        uv_1 = ((_e246.xy * 0.5f) + vec2(0.5f));
        let _e252 = uv_1[1u];
        uv_1[1u] = (1f - _e252);
        let _e255 = uv_1;
        let _e257 = any((_e255 < vec2<f32>(0f, 0f)));
        phi_1189_ = _e257;
        if !(_e257) {
            let _e259 = uv_1;
            phi_1189_ = any((_e259 > vec2<f32>(1f, 1f)));
        }
        let _e263 = phi_1189_;
        phi_1196_ = _e263;
        if !(_e263) {
            let _e266 = q[2u];
            phi_1196_ = (_e266 > 1f);
        }
        let _e269 = phi_1196_;
        if _e269 {
            return 1f;
        }
        let _e271 = q[2u];
        let _e273 = uv_1;
        let _e274 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e273, 0f);
        return step((_e271 - 0.0015f), _e274.x);
    }
    let _e277 = (*p_2);
    let _e280 = unnamed_1.fogData[0i];
    let _e284 = unnamed.cascadeView;
    depth_1 = dot((_e277 - _e280.xyz), _e284.xyz);
    i = 0i;
    loop {
        let _e287 = i;
        if (_e287 < 4i) {
            let _e289 = i;
            let _e290 = count;
            if (_e289 >= _e290) {
                break;
            }
            let _e292 = depth_1;
            let _e293 = i;
            let _e296 = unnamed.cascadeSplits[_e293];
            if (_e292 > _e296) {
                continue;
            }
            let _e298 = i;
            let _e301 = unnamed.cascadeMatrices[_e298];
            let _e302 = (*p_2);
            c_2 = (_e301 * vec4<f32>(_e302.x, _e302.y, _e302.z, 1f));
            let _e308 = c_2;
            uv_2 = ((_e308.xy * 0.5f) + vec2(0.5f));
            let _e314 = uv_2[1u];
            uv_2[1u] = (1f - _e314);
            let _e317 = uv_2;
            let _e319 = any((_e317 < vec2<f32>(0f, 0f)));
            phi_1275_ = _e319;
            if !(_e319) {
                let _e321 = uv_2;
                phi_1275_ = any((_e321 > vec2<f32>(1f, 1f)));
            }
            let _e325 = phi_1275_;
            phi_1282_ = _e325;
            if !(_e325) {
                let _e328 = c_2[2u];
                phi_1282_ = (_e328 > 1f);
            }
            let _e331 = phi_1282_;
            if _e331 {
                return 1f;
            }
            let _e333 = c_2[2u];
            let _e334 = i;
            let _e337 = unnamed.cascadeTexels[_e334];
            let _e339 = i;
            let _e342 = unnamed.cascadeDepths[_e339];
            z = (_e333 - ((1.5f * _e337) / _e342));
            let _e345 = z;
            let _e346 = i;
            let _e349 = uv_2[0u];
            let _e351 = count;
            let _e355 = uv_2[1u];
            let _e357 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e346) + _e349) / f32(_e351)), _e355), 0f);
            return step(_e345, _e357.x);
        } else {
            break;
        }
        continuing {
            let _e360 = i;
            i = (_e360 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1836_: bool;

    let _e217 = (*ray);
    a_1 = abs(_e217);
    let _e220 = a_1[0u];
    let _e222 = a_1[1u];
    let _e223 = (_e220 >= _e222);
    phi_1836_ = _e223;
    if _e223 {
        let _e225 = a_1[0u];
        let _e227 = a_1[2u];
        phi_1836_ = (_e225 >= _e227);
    }
    let _e230 = phi_1836_;
    if _e230 {
        let _e232 = (*ray)[0u];
        return select(1i, 0i, (_e232 >= 0f));
    }
    let _e236 = a_1[1u];
    let _e238 = a_1[2u];
    if (_e236 >= _e238) {
        let _e241 = (*ray)[1u];
        return select(3i, 2i, (_e241 >= 0f));
    }
    let _e245 = (*ray)[2u];
    return select(5i, 4i, (_e245 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e216 = (*index);
    let _e218 = (*index);
    let _e222 = textureLoad(localLightDataTexture, vec2<i32>((_e216 & 255i), (_e218 >> u32(8i))), 0i);
    return _e222;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_1: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_3: f32;
    var param_3: i32;
    var param_4: i32;
    var o: vec3<f32>;
    var q_1: vec2<f32>;
    var local_6: vec2<f32>;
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
    var local_7: f32;
    var local_8: f32;
    var param_5: vec4<f32>;
    var param_6: vec4<f32>;
    var param_7: f32;
    var phi_1753_: bool;
    var phi_1772_: bool;

    let _e243 = unnamed.localLights[1i][3u];
    let _e245 = (*i_1);
    let _e249 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e243) + (3i * (_e245 - i32(_e249))));
    let _e254 = (*ray_1);
    let _e256 = smokeMore;
    param_3 = (_e256 + 1i);
    let _e258 = lightTexel_u0028_i1_u003b((&param_3));
    let _e261 = smokeMore;
    param_4 = (_e261 + 2i);
    let _e263 = lightTexel_u0028_i1_u003b((&param_4));
    at_3 = ((length(_e254) - _e258.w) * _e263.w);
    let _e266 = at_3;
    if (_e266 <= 0f) {
        return 1f;
    }
    let _e268 = (*ray_1);
    let _e270 = (*ray_1)[0u];
    let _e273 = (*ray_1)[1u];
    let _e277 = (*ray_1)[2u];
    o = (_e268 / vec3(max(((abs(_e270) + abs(_e273)) + abs(_e277)), 0.000000001f)));
    let _e284 = o[2u];
    if (_e284 >= 0f) {
        let _e286 = o;
        local_6 = _e286.xy;
    } else {
        let _e288 = o;
        let _e294 = o[0u];
        let _e298 = o[1u];
        local_6 = ((vec2(1f) - abs(_e288.yx)) * vec2<f32>(select(-1f, 1f, (_e294 >= 0f)), select(-1f, 1f, (_e298 >= 0f))));
    }
    let _e303 = local_6;
    q_1 = _e303;
    let _e304 = q_1;
    uv_3 = ((((_e304 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e311 = uv_3;
    first = floor(_e311);
    let _e313 = uv_3;
    let _e314 = first;
    f_2 = (_e313 - _e314);
    let _e319 = unnamed.smokeMap[3i][0u];
    let _e321 = (*smokeSlot);
    let _e334 = unnamed.smokeMap[3i][1u];
    let _e336 = (*smokeSlot);
    origin = vec2<i32>((i32(_e319) + (128i * (_e321 - (i32(floor((f32(_e321) / f32(2i)))) * 2i)))), (i32(_e334) + (64i * (_e336 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e341 = n_1;
        if (_e341 < 4i) {
            let _e343 = n_1;
            let _e345 = n_1;
            smokeStep_1 = vec2<i32>((_e343 & 1i), (_e345 >> u32(1i)));
            let _e349 = first;
            let _e351 = smokeStep_1;
            texel_2 = (vec2<i32>(_e349) + _e351);
            let _e354 = smokeStep_1[0u];
            if (_e354 == 1i) {
                let _e357 = f_2[0u];
                local_7 = _e357;
            } else {
                let _e359 = f_2[0u];
                local_7 = (1f - _e359);
            }
            let _e361 = local_7;
            let _e363 = smokeStep_1[1u];
            if (_e363 == 1i) {
                let _e366 = f_2[1u];
                local_8 = _e366;
            } else {
                let _e368 = f_2[1u];
                local_8 = (1f - _e368);
            }
            let _e370 = local_8;
            share_1 = (_e361 * _e370);
            let _e373 = texel_2[0u];
            let _e374 = (_e373 < 0i);
            phi_1753_ = _e374;
            if !(_e374) {
                let _e377 = texel_2[0u];
                phi_1753_ = (_e377 > 63i);
            }
            let _e380 = phi_1753_;
            if _e380 {
                let _e382 = texel_2[0u];
                let _e385 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e382, 0i, 63i), (63i - _e385));
            }
            let _e389 = texel_2[1u];
            let _e390 = (_e389 < 0i);
            phi_1772_ = _e390;
            if !(_e390) {
                let _e393 = texel_2[1u];
                phi_1772_ = (_e393 > 63i);
            }
            let _e396 = phi_1772_;
            if _e396 {
                let _e398 = texel_2[0u];
                let _e401 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e398), clamp(_e401, 0i, 63i));
            }
            let _e404 = origin;
            let _e405 = texel_2;
            texel_2 = (_e404 + (clamp(_e405, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e409 = share_1;
            let _e410 = texel_2;
            let _e411 = textureLoad(localLightDataTexture, _e410, 0i);
            let _e413 = smokeNear_2;
            smokeNear_2 = (_e413 + (_e411 * _e409));
            let _e415 = share_1;
            let _e416 = texel_2;
            let _e418 = textureLoad(localLightDataTexture, (_e416 + vec2<i32>(1i, 0i)), 0i);
            let _e420 = smokeFar_2;
            smokeFar_2 = (_e420 + (_e418 * _e415));
            continue;
        } else {
            break;
        }
        continuing {
            let _e422 = n_1;
            n_1 = (_e422 + 1i);
        }
    }
    let _e424 = smokeNear_2;
    param_5 = _e424;
    let _e425 = smokeFar_2;
    param_6 = _e425;
    let _e426 = at_3;
    param_7 = _e426;
    let _e427 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_5), (&param_6), (&param_7));
    return _e427;
}

fn lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(i_2: ptr<function, i32>, setting: ptr<function, f32>, kind: ptr<function, f32>, position: ptr<function, vec3<f32>>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var more: vec4<f32>;
    var local_9: vec4<f32>;
    var param_8: i32;
    var seen: f32;
    var local_10: f32;
    var param_9: i32;
    var param_10: i32;
    var param_11: vec3<f32>;
    var size: vec2<i32>;
    var edge: i32;
    var slot: i32;
    var rows: i32;
    var face: i32;
    var local_11: i32;
    var param_12: vec3<f32>;
    var cell: vec2<i32>;
    var at_4: i32;
    var clip: vec4<f32>;
    var param_13: i32;
    var param_14: i32;
    var param_15: i32;
    var param_16: i32;
    var q_2: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_3: vec2<i32>;
    var lit: f32;
    var phi_1940_: bool;
    var phi_2040_: bool;
    var phi_2051_: bool;

    let _e246 = (*kind);
    if (abs((_e246 - 0.5f)) > 1f) {
        let _e253 = unnamed.localLights[1i][3u];
        let _e255 = (*i_2);
        let _e259 = unnamed.localLights[0i][0u];
        param_8 = (i32(_e253) + (3i * (_e255 - i32(_e259))));
        let _e264 = lightTexel_u0028_i1_u003b((&param_8));
        local_9 = _e264;
    } else {
        local_9 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e265 = local_9;
    more = _e265;
    let _e267 = more[3u];
    if (_e267 > 0.5f) {
        let _e270 = more[3u];
        let _e273 = (*p_3);
        let _e274 = (*position);
        let _e276 = (*i_2);
        param_9 = _e276;
        param_10 = (i32(_e270) - 1i);
        param_11 = (_e273 - _e274);
        let _e277 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_9), (&param_10), (&param_11));
        local_10 = _e277;
    } else {
        local_10 = 1f;
    }
    let _e278 = local_10;
    seen = _e278;
    let _e279 = (*setting);
    if (_e279 <= 0.5f) {
        let _e281 = seen;
        return _e281;
    }
    let _e282 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e282);
    let _e285 = size[0u];
    edge = (_e285 / 6i);
    let _e287 = (*setting);
    slot = (i32(_e287) - 1i);
    let _e291 = size[1u];
    let _e292 = edge;
    rows = (_e291 / _e292);
    let _e294 = (*kind);
    let _e295 = (_e294 > 0.5f);
    phi_1940_ = _e295;
    if _e295 {
        let _e297 = more[2u];
        phi_1940_ = (_e297 <= 0f);
    }
    let _e300 = phi_1940_;
    if _e300 {
        local_11 = 0i;
    } else {
        let _e301 = (*p_3);
        let _e302 = (*position);
        param_12 = (_e301 - _e302);
        let _e304 = pointFace_u0028_vf3_u003b((&param_12));
        local_11 = _e304;
    }
    let _e305 = local_11;
    face = _e305;
    let _e306 = slot;
    let _e307 = rows;
    let _e309 = face;
    let _e311 = slot;
    let _e312 = rows;
    cell = vec2<i32>(((_e306 / _e307) + _e309), (_e311 - (i32(floor((f32(_e311) / f32(_e312)))) * _e312)));
    let _e324 = unnamed.localLights[0i][0u];
    let _e328 = cell[1u];
    let _e331 = cell[0u];
    at_4 = ((4i * i32(_e324)) + (4i * ((6i * _e328) + _e331)));
    let _e335 = at_4;
    param_13 = _e335;
    let _e336 = lightTexel_u0028_i1_u003b((&param_13));
    let _e337 = at_4;
    param_14 = (_e337 + 1i);
    let _e339 = lightTexel_u0028_i1_u003b((&param_14));
    let _e340 = at_4;
    param_15 = (_e340 + 2i);
    let _e342 = lightTexel_u0028_i1_u003b((&param_15));
    let _e343 = at_4;
    param_16 = (_e343 + 3i);
    let _e345 = lightTexel_u0028_i1_u003b((&param_16));
    let _e367 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e336.x, _e336.y, _e336.z, _e336.w), vec4<f32>(_e339.x, _e339.y, _e339.z, _e339.w), vec4<f32>(_e342.x, _e342.y, _e342.z, _e342.w), vec4<f32>(_e345.x, _e345.y, _e345.z, _e345.w)) * vec4<f32>(_e367.x, _e367.y, _e367.z, 1f));
    let _e374 = clip[3u];
    if (_e374 <= 0f) {
        let _e376 = seen;
        return _e376;
    }
    let _e377 = clip;
    let _e380 = clip[3u];
    q_2 = (_e377.xyz / vec3(_e380));
    let _e384 = q_2[2u];
    let _e385 = (_e384 < 0f);
    phi_2040_ = _e385;
    if !(_e385) {
        let _e388 = q_2[2u];
        phi_2040_ = (_e388 > 1f);
    }
    let _e391 = phi_2040_;
    phi_2051_ = _e391;
    if !(_e391) {
        let _e393 = q_2;
        phi_2051_ = any((abs(_e393.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e399 = phi_2051_;
    if _e399 {
        let _e400 = seen;
        return _e400;
    }
    let _e401 = q_2;
    uv_4 = ((_e401.xy * 0.5f) + vec2(0.5f));
    let _e407 = uv_4[1u];
    uv_4[1u] = (1f - _e407);
    let _e410 = uv_4;
    let _e411 = edge;
    let _e415 = edge;
    texel_3 = clamp(vec2<i32>((_e410 * f32(_e411))), vec2<i32>(0i, 0i), vec2((_e415 - 1i)));
    let _e420 = q_2[2u];
    let _e421 = edge;
    let _e422 = cell;
    let _e425 = texel_3;
    let _e427 = textureLoad(localShadowMapTexture, ((vec2(_e421) * _e422) + _e425), 0i);
    lit = step(_e420, _e427.x);
    let _e430 = seen;
    let _e431 = lit;
    let _e432 = (*setting);
    return (_e430 * mix(_e431, 1f, fract(_e432)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e218 = (*g);
    let _e219 = (*g);
    let _e222 = (*g);
    let _e224 = (*c_3);
    d = ((1f + (_e218 * _e219)) - ((2f * _e222) * _e224));
    let _e227 = (*g);
    let _e228 = (*g);
    let _e231 = d;
    let _e233 = d;
    return ((1f - (_e227 * _e228)) / ((12.566371f * _e231) * sqrt(_e233)));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_17: i32;
    var local_12: f32;

    let _e221 = (*kind_1);
    if (abs((_e221 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e228 = unnamed.localLights[1i][3u];
    let _e230 = (*i_3);
    let _e234 = unnamed.localLights[0i][0u];
    param_17 = (i32(_e228) + (3i * (_e230 - i32(_e234))));
    let _e239 = lightTexel_u0028_i1_u003b((&param_17));
    power = _e239.y;
    let _e241 = power;
    if (_e241 == 0f) {
        local_12 = 1f;
    } else {
        let _e243 = (*d2_);
        let _e245 = power;
        local_12 = pow(max(_e243, 0.0001f), _e245);
    }
    let _e247 = local_12;
    return _e247;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_4: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_2: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_13: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_18: i32;
    var entry: vec2<f32>;
    var local_14: vec2<f32>;
    var first_1: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k_1: i32;
    var item: i32;
    var i_4: i32;
    var param_19: i32;
    var source: vec4<f32>;
    var param_20: i32;
    var intensity: vec4<f32>;
    var param_21: i32;
    var delta: vec3<f32>;
    var d2_1: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_22: i32;
    var param_23: f32;
    var param_24: f32;
    var settings: vec4<f32>;
    var param_25: i32;
    var cone: vec4<f32>;
    var param_26: i32;
    var angle: f32;
    var param_27: f32;
    var param_28: f32;
    var param_29: i32;
    var param_30: f32;
    var param_31: f32;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var phi_2344_: bool;

    let _e265 = unnamed.localLights[0i][0u];
    if (_e265 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e269 = unnamed.localLights[1i];
    grid = _e269;
    let _e272 = unnamed.localLights[2i];
    slices = _e272;
    let _e273 = (*range);
    let _e275 = slices[0u];
    if (_e273 <= _e275) {
        local_13 = 0i;
    } else {
        let _e277 = (*range);
        let _e279 = slices[0u];
        let _e283 = slices[1u];
        local_13 = i32(floor((log((_e277 / _e279)) * _e283)));
    }
    let _e287 = local_13;
    slice = _e287;
    let _e288 = slice;
    let _e290 = grid[2u];
    if (_e288 >= i32(_e290)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e293 = slice;
    let _e295 = grid[1u];
    let _e299 = (*tile)[1u];
    let _e302 = grid[0u];
    let _e306 = (*tile)[0u];
    cluster = ((((_e293 * i32(_e295)) + _e299) * i32(_e302)) + _e306);
    let _e309 = grid[3u];
    let _e311 = cluster;
    param_18 = (i32(_e309) + (_e311 / 2i));
    let _e314 = lightTexel_u0028_i1_u003b((&param_18));
    ranges = _e314;
    let _e315 = cluster;
    if ((_e315 & 1i) == 0i) {
        let _e318 = ranges;
        local_14 = _e318.xy;
    } else {
        let _e320 = ranges;
        local_14 = _e320.zw;
    }
    let _e322 = local_14;
    entry = _e322;
    let _e324 = entry[0u];
    first_1 = i32(_e324);
    let _e327 = entry[1u];
    count_1 = i32(_e327);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e329 = k_1;
        let _e330 = count_1;
        if (_e329 < _e330) {
            let _e332 = first_1;
            let _e333 = k_1;
            item = (_e332 + _e333);
            let _e336 = slices[2u];
            let _e338 = item;
            param_19 = (i32(_e336) + (_e338 / 4i));
            let _e341 = lightTexel_u0028_i1_u003b((&param_19));
            let _e342 = item;
            let _e343 = (_e342 & 3i);
            i_4 = i32(select(select(select(_e341[0i], _e341[1i], (1i == _e343)), _e341[2i], (2i == _e343)), _e341[3i], (3i == _e343)));
            let _e359 = i_4;
            param_20 = (4i * _e359);
            let _e361 = lightTexel_u0028_i1_u003b((&param_20));
            source = _e361;
            let _e362 = i_4;
            param_21 = ((4i * _e362) + 1i);
            let _e365 = lightTexel_u0028_i1_u003b((&param_21));
            intensity = _e365;
            let _e366 = source;
            let _e368 = (*p_4);
            delta = (_e366.xyz - _e368);
            let _e370 = delta;
            let _e371 = delta;
            d2_1 = dot(_e370, _e371);
            let _e374 = source[3u];
            let _e376 = source[3u];
            r2_ = (_e374 * _e376);
            let _e378 = d2_1;
            let _e380 = d2_1;
            let _e381 = r2_;
            if ((_e378 <= 0.00000000000000000001f) || (_e380 >= _e381)) {
                continue;
            }
            let _e384 = delta;
            let _e385 = d2_1;
            toward = (_e384 * inverseSqrt(_e385));
            let _e388 = d2_1;
            let _e389 = r2_;
            ratio = (_e388 / _e389);
            let _e391 = ratio;
            let _e392 = ratio;
            cutoff = max(0f, (1f - (_e391 * _e392)));
            let _e396 = cutoff;
            let _e397 = cutoff;
            let _e399 = d2_1;
            let _e402 = i_4;
            param_22 = _e402;
            let _e404 = intensity[3u];
            param_23 = _e404;
            let _e405 = d2_1;
            param_24 = _e405;
            let _e406 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_22), (&param_23), (&param_24));
            attenuation = (((_e396 * _e397) / max(_e399, 0.01f)) * _e406);
            let _e408 = i_4;
            param_25 = ((4i * _e408) + 3i);
            let _e411 = lightTexel_u0028_i1_u003b((&param_25));
            settings = _e411;
            let _e413 = intensity[3u];
            if (_e413 > 0.5f) {
                let _e415 = i_4;
                param_26 = ((4i * _e415) + 2i);
                let _e418 = lightTexel_u0028_i1_u003b((&param_26));
                cone = _e418;
                let _e419 = cone;
                let _e421 = toward;
                angle = dot(_e419.xyz, -(_e421));
                let _e424 = angle;
                let _e426 = cone[3u];
                if (_e424 <= _e426) {
                    continue;
                }
                let _e429 = settings[0u];
                let _e431 = cone[3u];
                if (_e429 > _e431) {
                    let _e434 = cone[3u];
                    let _e436 = settings[0u];
                    let _e437 = angle;
                    let _e439 = attenuation;
                    attenuation = (_e439 * smoothstep(_e434, _e436, _e437));
                }
            }
            let _e442 = settings[2u];
            let _e443 = (*ray_2);
            let _e444 = toward;
            let _e446 = (*g_1);
            param_27 = _e446;
            param_28 = dot(_e443, _e444);
            let _e447 = phase_u0028_f1_u003b_f1_u003b((&param_27), (&param_28));
            let _e449 = attenuation;
            attenuation = (_e449 * (_e442 * _e447));
            let _e451 = attenuation;
            let _e452 = (_e451 > 0f);
            phi_2344_ = _e452;
            if _e452 {
                let _e454 = settings[1u];
                phi_2344_ = (_e454 > 0.5f);
            }
            let _e457 = phi_2344_;
            if _e457 {
                let _e458 = i_4;
                param_29 = _e458;
                let _e460 = settings[1u];
                param_30 = _e460;
                let _e462 = intensity[3u];
                param_31 = _e462;
                let _e463 = source;
                param_32 = _e463.xyz;
                let _e465 = (*p_4);
                param_33 = _e465;
                let _e466 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32), (&param_33));
                let _e467 = attenuation;
                attenuation = (_e467 * _e466);
            }
            let _e469 = intensity;
            let _e471 = attenuation;
            let _e473 = sum;
            sum = (_e473 + (_e469.xyz * _e471));
            continue;
        } else {
            break;
        }
        continuing {
            let _e475 = k_1;
            k_1 = (_e475 + 1i);
        }
    }
    let _e477 = sum;
    return _e477;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, t: ptr<function, f32>, ray_3: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;
    var param_36: vec2<i32>;
    var param_37: vec3<f32>;
    var param_38: f32;
    var lit_1: f32;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec4<f32>;
    var param_44: vec4<f32>;

    let _e238 = unnamed_1.fogData[5i];
    let _e244 = unnamed.weatherData[1i][2u];
    let _e247 = unnamed.weatherData[3i];
    sky = ((_e238.xyz * 3.1415927f) + (_e247.xyz * _e244));
    let _e254 = unnamed_1.fogData[4i][1u];
    if (_e254 > 0f) {
        let _e259 = unnamed_1.fogData[4i][1u];
        let _e261 = (*p_5);
        param_34 = _e261;
        let _e262 = (*t);
        param_35 = _e262;
        let _e263 = (*tile_1);
        param_36 = _e263;
        let _e264 = (*ray_3);
        param_37 = _e264;
        param_38 = 0f;
        let _e265 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
        let _e267 = sky;
        sky = (_e267 + (_e265 * (_e259 * 4f)));
    }
    let _e270 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e270, 0f));
    let _e273 = lit_1;
    if (_e273 > 0f) {
        let _e275 = (*p_5);
        param_39 = _e275;
        let _e276 = sunShadow_u0028_vf3_u003b((&param_39));
        let _e277 = (*p_5);
        param_40 = _e277;
        let _e278 = smokeSun_u0028_vf3_u003b((&param_40));
        let _e280 = lit_1;
        lit_1 = (_e280 * (_e276 * _e278));
    }
    let _e282 = (*clouds);
    let _e283 = lit_1;
    if (_e282 && (_e283 > 0f)) {
        let _e286 = (*p_5);
        param_41 = _e286;
        let _e287 = (*l_1);
        param_42 = _e287;
        let _e289 = unnamed.cloudLayer;
        param_43 = _e289;
        let _e291 = unnamed.cloudMap;
        param_44 = _e291;
        let _e292 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_41), (&param_42), (&param_43), (&param_44));
        let _e293 = lit_1;
        lit_1 = (_e293 * _e292);
    }
    let _e297 = unnamed.weatherData[20i];
    let _e299 = sky;
    let _e300 = (*sun);
    let _e301 = lit_1;
    let _e305 = unnamed_1.fogData[48i];
    return (_e297.xyz * (_e299 + (_e305.xyz * (_e300 * _e301))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e221 = unnamed.rainMap[2i][1u];
    side_2 = i32(_e221);
    let _e223 = side_2;
    let _e225 = (*at_5);
    (*at_5) = (_e225 & vec2((_e223 - 1i)));
    let _e228 = (*layer_1);
    let _e229 = side_2;
    let _e235 = (*at_5)[0u];
    let _e240 = (*at_5)[1u];
    let _e242 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e228 * (_e229 >> u32(2i)))) + (_e235 >> u32(2i))), _e240), 0i);
    let _e244 = (*at_5)[0u];
    let _e245 = (_e244 & 3i);
    return select(select(select(_e242[0i], _e242[1i], (1i == _e245)), _e242[2i], (2i == _e245)), _e242[3i], (3i == _e245));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_6: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_15: f32;
    var window: vec4<f32>;
    var at_6: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_4: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_45: vec2<i32>;
    var param_46: i32;
    var param_47: vec2<i32>;
    var param_48: i32;
    var param_49: vec2<i32>;
    var param_50: i32;
    var param_51: vec2<i32>;
    var param_52: i32;
    var covered: vec4<f32>;
    var phi_771_: bool;

    let _e236 = (*layer_2);
    if (_e236 == 0i) {
        let _e241 = unnamed.rainMap[2i][2u];
        local_15 = _e241;
    } else {
        let _e245 = unnamed.rainMap[2i][3u];
        local_15 = _e245;
    }
    let _e246 = local_15;
    if (_e246 < 0.5f) {
        return 0f;
    }
    let _e248 = (*layer_2);
    let _e251 = unnamed.rainMap[_e248];
    window = _e251;
    let _e252 = (*p_6);
    let _e254 = window;
    let _e257 = (*p_6)[1u];
    let _e263 = unnamed.rainMap[2i][0u];
    let _e266 = (*n_2);
    at_6 = ((((_e252.xz + (_e254.zw * _e257)) / vec2(_e263)) + (_e266.xz * 1.5f)) - vec2(0.5f));
    let _e273 = (*p_6)[1u];
    let _e277 = unnamed.rainMap[2i][0u];
    let _e280 = (*n_2)[1u];
    height = (_e273 + ((1.5f * _e277) * _e280));
    let _e283 = at_6;
    first_2 = floor(_e283);
    let _e285 = first_2;
    let _e286 = window;
    inside_1 = (_e285 - _e286.xy);
    let _e289 = inside_1;
    let _e291 = any((_e289 < vec2<f32>(0f, 0f)));
    phi_771_ = _e291;
    if !(_e291) {
        let _e293 = inside_1;
        let _e297 = unnamed.rainMap[2i][1u];
        phi_771_ = any((_e293 >= vec2((_e297 - 1f))));
    }
    let _e303 = phi_771_;
    if _e303 {
        return 0f;
    }
    let _e304 = first_2;
    texel_4 = vec2<i32>(_e304);
    let _e306 = at_6;
    let _e307 = first_2;
    f_3 = (_e306 - _e307);
    let _e309 = texel_4;
    param_45 = _e309;
    let _e310 = (*layer_2);
    param_46 = _e310;
    let _e311 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_45), (&param_46));
    let _e312 = texel_4;
    param_47 = (_e312 + vec2<i32>(1i, 0i));
    let _e314 = (*layer_2);
    param_48 = _e314;
    let _e315 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_47), (&param_48));
    let _e316 = texel_4;
    param_49 = (_e316 + vec2<i32>(0i, 1i));
    let _e318 = (*layer_2);
    param_50 = _e318;
    let _e319 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_49), (&param_50));
    let _e320 = texel_4;
    param_51 = (_e320 + vec2<i32>(1i, 1i));
    let _e322 = (*layer_2);
    param_52 = _e322;
    let _e323 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_51), (&param_52));
    above = vec4<f32>(_e311, _e315, _e319, _e323);
    let _e325 = above;
    let _e326 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e325 > vec4(_e326)));
    let _e331 = covered[0u];
    let _e333 = covered[1u];
    let _e335 = f_3[0u];
    let _e338 = covered[2u];
    let _e340 = covered[3u];
    let _e342 = f_3[0u];
    let _e345 = f_3[1u];
    return mix(mix(_e331, _e333, _e335), mix(_e338, _e340, _e342), _e345);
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

    let _e229 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e229);
    let _e233 = unnamed.weatherData[2i];
    let _e238 = unnamed.weatherData[3i][3u];
    slant = (_e233.xy / vec2(max(_e238, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e242 = i_5;
        if (_e242 < 8i) {
            let _e244 = i_5;
            let _e245 = count_2;
            if (_e244 >= _e245) {
                break;
            }
            let _e247 = i_5;
            let _e252 = unnamed.weatherData[(4i + (2i * _e247))];
            lo = _e252.xyz;
            let _e254 = i_5;
            let _e259 = unnamed.weatherData[(5i + (2i * _e254))];
            hi = _e259.xyz;
            let _e262 = lo[1u];
            let _e264 = (*p_7)[1u];
            h_1 = (_e262 - _e264);
            let _e266 = h_1;
            if (_e266 < 0f) {
                continue;
            }
            let _e268 = (*p_7);
            let _e270 = slant;
            let _e271 = h_1;
            q_3 = (_e268.xz - (_e270 * _e271));
            let _e275 = q_3[0u];
            let _e277 = lo[0u];
            let _e280 = hi[0u];
            let _e282 = q_3[0u];
            let _e286 = q_3[1u];
            let _e288 = lo[2u];
            let _e291 = hi[2u];
            let _e293 = q_3[1u];
            inside_2 = min(min((_e275 - _e277), (_e280 - _e282)), min((_e286 - _e288), (_e291 - _e293)));
            let _e297 = h_1;
            edge_1 = (0.08f + (0.03f * _e297));
            let _e300 = cover;
            let _e301 = edge_1;
            let _e303 = edge_1;
            let _e304 = inside_2;
            cover = max(_e300, smoothstep(-(_e301), _e303, _e304));
            continue;
        } else {
            break;
        }
        continuing {
            let _e307 = i_5;
            i_5 = (_e307 + 1i);
        }
    }
    let _e309 = cover;
    return _e309;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: i32;

    let _e221 = (*p_8);
    param_53 = _e221;
    let _e222 = shelterCover_u0028_vf3_u003b((&param_53));
    let _e223 = (*p_8);
    param_54 = _e223;
    param_55 = vec3<f32>(0f, 1f, 0f);
    let _e224 = (*layer_3);
    param_56 = _e224;
    let _e225 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
    return max(_e222, _e225);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_2: vec3<f32>;

    let _e217 = (*p_9);
    a_2 = fract((_e217.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e221 = a_2;
    let _e222 = a_2;
    let _e227 = a_2;
    a_2 = (_e227 + vec3(dot(_e221, (_e222.yzx + vec3(33.33f)))));
    let _e231 = a_2[0u];
    let _e233 = a_2[1u];
    let _e236 = a_2[2u];
    return fract(((_e231 + _e233) * _e236));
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
    var param_57: vec2<f32>;
    var cell_1: vec2<f32>;
    var param_58: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_59: vec2<f32>;
    var along: f32;
    var param_60: vec2<f32>;
    var a_3: f32;
    var param_61: vec2<f32>;
    var param_62: vec3<f32>;
    var param_63: i32;
    var param_64: vec3<f32>;
    var param_65: f32;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var param_68: f32;
    var param_69: vec2<i32>;
    var param_70: bool;
    var param_71: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_2: vec2<f32>;
    var param_72: vec2<f32>;
    var center: vec2<f32>;
    var param_73: vec2<f32>;
    var param_74: vec2<f32>;
    var param_75: vec2<f32>;
    var r: f32;
    var a_4: f32;
    var param_76: vec3<f32>;
    var param_77: i32;
    var param_78: vec3<f32>;
    var param_79: f32;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: f32;
    var param_83: vec2<i32>;
    var param_84: bool;
    var param_85: f32;
    var phi_3038_: bool;
    var phi_3181_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e291 = unnamed.weatherData[21i][0u];
    rain = _e291;
    let _e295 = unnamed.weatherData[21i][1u];
    snow = _e295;
    let _e296 = (*ray_4);
    let _e298 = (*ray_4);
    flat2_ = dot(_e296.xz, _e298.xz);
    let _e301 = rain;
    let _e302 = snow;
    let _e305 = flat2_;
    if (((_e301 + _e302) <= 0f) || (_e305 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e308 = flat2_;
    flatLength = sqrt(_e308);
    let _e311 = (*ray_4)[2u];
    let _e313 = (*ray_4)[0u];
    angle_1 = atan2(_e311, _e313);
    let _e316 = (*ray_4)[2u];
    let _e319 = (*ray_4)[0u];
    let _e321 = flatLength;
    tangent = (vec2<f32>(-(_e316), _e319) / vec2(_e321));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e324 = layer_4;
        if (_e324 < 6i) {
            let _e326 = layer_4;
            radius = (1.5f * exp2(f32(_e326)));
            let _e330 = radius;
            let _e331 = flatLength;
            t_1 = (_e330 / _e331);
            let _e333 = t_1;
            let _e334 = (*dist);
            if (_e333 >= _e334) {
                break;
            }
            let _e336 = (*eye);
            let _e337 = (*ray_4);
            let _e338 = t_1;
            p_10 = (_e336 + (_e337 * _e338));
            let _e341 = angle_1;
            let _e342 = radius;
            u = (_e341 * _e342);
            let _e344 = layer_4;
            seed = (f32(_e344) * 13.7f);
            let _e347 = covered_1;
            let _e349 = (*clearing);
            let _e351 = t_1;
            let _e352 = (*limit);
            seen_1 = ((1f - _e347) * pow(max(_e349, 0.000001f), min((_e351 / _e352), 1f)));
            let _e357 = rain;
            if (_e357 > 0f) {
                let _e359 = radius;
                let _e361 = radius;
                around = floor(((6.2831855f * _e359) / (0.09f + (0.02f * _e361))));
                let _e366 = radius;
                let _e368 = around;
                width = ((6.2831855f * _e366) / _e368);
                let _e370 = u;
                let _e372 = p_10[1u];
                let _e375 = unnamed.weatherData[2i];
                let _e377 = tangent;
                let _e382 = width;
                x = ((_e370 + ((_e372 * dot(_e375.xy, _e377)) / 9f)) / _e382);
                let _e384 = x;
                let _e385 = floor(_e384);
                let _e386 = around;
                column = (_e385 - (floor((_e385 / _e386)) * _e386));
                let _e392 = p_10[1u];
                let _e393 = (*time_1);
                let _e397 = column;
                let _e398 = seed;
                param_57 = vec2<f32>(_e397, (_e398 + 5.3f));
                let _e401 = hash21_u0028_vf2_u003b((&param_57));
                y = (((_e392 + (9f * _e393)) / 1.2f) + _e401);
                let _e403 = column;
                let _e404 = y;
                let _e407 = seed;
                cell_1 = (vec2<f32>(_e403, floor(_e404)) + vec2(_e407));
                let _e410 = cell_1;
                param_58 = _e410;
                let _e411 = hash21_u0028_vf2_u003b((&param_58));
                let _e412 = rain;
                if (_e411 < _e412) {
                    let _e414 = radius;
                    real = (0.0015f + (0.0005f * _e414));
                    let _e417 = real;
                    let _e418 = (*pixelAngle);
                    let _e419 = t_1;
                    let _e422 = width;
                    drawn = min(max(_e417, (_e418 * _e419)), (0.2f * _e422));
                    let _e425 = x;
                    let _e428 = cell_1;
                    param_59 = (_e428 + vec2(3.1f));
                    let _e431 = hash21_u0028_vf2_u003b((&param_59));
                    let _e435 = width;
                    let _e437 = drawn;
                    across = ((abs(((fract(_e425) - 0.2f) - (0.6f * _e431))) * _e435) / _e437);
                    let _e439 = y;
                    let _e441 = cell_1;
                    param_60 = (_e441 + vec2(7.7f));
                    let _e444 = hash21_u0028_vf2_u003b((&param_60));
                    along = (((fract(_e439) - (_e444 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e449 = across;
                    let _e452 = along;
                    let _e454 = along;
                    let _e459 = real;
                    let _e460 = drawn;
                    a_3 = ((max((1f - _e449), 0f) * clamp(((5f * _e452) * (1f - _e454)), 0f, 1f)) * min((_e459 / _e460), 1f));
                    let _e464 = cell_1;
                    param_61 = (_e464 + vec2(11.9f));
                    let _e467 = hash21_u0028_vf2_u003b((&param_61));
                    let _e470 = radius;
                    let _e472 = (*dist);
                    let _e473 = t_1;
                    let _e477 = a_3;
                    a_3 = (_e477 * ((0.3f * (0.5f + _e467)) * smoothstep(0f, (0.1f * _e470), (_e472 - _e473))));
                    let _e479 = a_3;
                    let _e480 = (_e479 > 0f);
                    phi_3038_ = _e480;
                    if _e480 {
                        let _e481 = p_10;
                        param_62 = _e481;
                        param_63 = 0i;
                        let _e482 = airCover_u0028_vf3_u003b_i1_u003b((&param_62), (&param_63));
                        phi_3038_ = (_e482 <= 0.5f);
                    }
                    let _e485 = phi_3038_;
                    if _e485 {
                        let _e486 = a_3;
                        let _e487 = seen_1;
                        let _e489 = p_10;
                        param_64 = _e489;
                        let _e490 = t_1;
                        param_65 = _e490;
                        let _e491 = (*ray_4);
                        param_66 = _e491;
                        let _e492 = (*l_2);
                        param_67 = _e492;
                        let _e493 = (*time_1);
                        param_68 = _e493;
                        let _e494 = (*tile_2);
                        param_69 = _e494;
                        let _e495 = (*clouds_1);
                        param_70 = _e495;
                        param_71 = 0.6f;
                        let _e496 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70), (&param_71));
                        let _e498 = (*glow);
                        (*glow) = (_e498 + (_e496 * (_e486 * _e487)));
                    }
                }
            }
            let _e500 = snow;
            let _e502 = layer_4;
            if ((_e500 > 0f) && (_e502 < 4i)) {
                fall = 1.4f;
                let _e505 = u;
                let _e507 = p_10[1u];
                let _e510 = unnamed.weatherData[2i];
                let _e512 = tangent;
                let _e515 = fall;
                x_1 = (_e505 + ((_e507 * dot(_e510.xy, _e512)) / _e515));
                let _e519 = p_10[1u];
                let _e520 = fall;
                let _e521 = (*time_1);
                y_1 = (_e519 + (_e520 * _e521));
                let _e524 = x_1;
                let _e525 = y_1;
                let _e530 = seed;
                cell_2 = ((floor((vec2<f32>(_e524, _e525) / vec2(0.35f))) + vec2(_e530)) + vec2(41f));
                let _e535 = cell_2;
                param_72 = _e535;
                let _e536 = hash21_u0028_vf2_u003b((&param_72));
                let _e537 = snow;
                if (_e536 < _e537) {
                    let _e539 = x_1;
                    let _e540 = y_1;
                    let _e547 = cell_2;
                    param_73 = (_e547 + vec2(1.3f));
                    let _e550 = hash21_u0028_vf2_u003b((&param_73));
                    let _e551 = cell_2;
                    param_74 = (_e551 + vec2(9.1f));
                    let _e554 = hash21_u0028_vf2_u003b((&param_74));
                    center = (((floor((vec2<f32>(_e539, _e540) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e550, _e554) * 0.6f)) * 0.35f);
                    let _e559 = (*time_1);
                    let _e561 = cell_2;
                    param_75 = (_e561 + vec2(4.4f));
                    let _e564 = hash21_u0028_vf2_u003b((&param_75));
                    let _e570 = center[0u];
                    center[0u] = (_e570 + (0.06f * sin(((_e559 * 1.7f) + (6.28f * _e564)))));
                    let _e573 = x_1;
                    let _e574 = y_1;
                    let _e576 = center;
                    let _e579 = radius;
                    r = (length((vec2<f32>(_e573, _e574) - _e576)) / (0.012f + (0.004f * _e579)));
                    let _e583 = r;
                    a_4 = ((1f - smoothstep(0.5f, 1f, _e583)) * 0.85f);
                    let _e587 = a_4;
                    let _e588 = (_e587 > 0f);
                    phi_3181_ = _e588;
                    if _e588 {
                        let _e589 = p_10;
                        param_76 = _e589;
                        param_77 = 1i;
                        let _e590 = airCover_u0028_vf3_u003b_i1_u003b((&param_76), (&param_77));
                        phi_3181_ = (_e590 <= 0.5f);
                    }
                    let _e593 = phi_3181_;
                    if _e593 {
                        let _e594 = a_4;
                        let _e595 = covered_1;
                        let _e599 = p_10;
                        param_78 = _e599;
                        let _e600 = t_1;
                        param_79 = _e600;
                        let _e601 = (*ray_4);
                        param_80 = _e601;
                        let _e602 = (*l_2);
                        param_81 = _e602;
                        let _e603 = (*time_1);
                        param_82 = _e603;
                        let _e604 = (*tile_2);
                        param_83 = _e604;
                        let _e605 = (*clouds_1);
                        param_84 = _e605;
                        param_85 = 1f;
                        let _e606 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_78), (&param_79), (&param_80), (&param_81), (&param_82), (&param_83), (&param_84), (&param_85));
                        let _e608 = sum_1;
                        sum_1 = (_e608 + (_e606 * ((_e594 * (1f - _e595)) * 0.9f)));
                        let _e610 = a_4;
                        let _e611 = covered_1;
                        let _e614 = covered_1;
                        covered_1 = (_e614 + (_e610 * (1f - _e611)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e616 = layer_4;
            layer_4 = (_e616 + 1i);
        }
    }
    let _e618 = sum_1;
    let _e619 = covered_1;
    return vec4<f32>(_e618.x, _e618.y, _e618.z, _e619);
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
    var local_16: f32;
    var density: f32;

    let _e230 = (*p_11)[1u];
    let _e234 = unnamed_1.fogData[6i][0u];
    let _e239 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e230 - _e234) / _e239);
    let _e241 = h_2;
    let _e243 = h_2;
    if ((_e241 <= 0f) || (_e243 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e247 = (*p_11)[0u];
    let _e251 = unnamed_1.fogData[7i][0u];
    let _e254 = (*p_11)[1u];
    let _e258 = unnamed_1.fogData[6i][0u];
    let _e261 = (*p_11)[2u];
    let _e265 = unnamed_1.fogData[7i][1u];
    let _e271 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e247 - _e251), (_e254 - _e258), (_e261 - _e265)) / vec3(_e271));
    let _e274 = q_4;
    let _e276 = (_e274.xz * 0.23f);
    let _e280 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e276.x, _e276.y, 0.13f), 0f);
    let _e283 = q_4;
    let _e286 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e283.xz) * 0.57f);
    let _e290 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e286.x, _e286.y, 0.71f), 0f);
    field = ((0.62f * _e280.w) + (0.38f * _e290.w));
    let _e294 = field;
    let _e298 = unnamed_1.fogData[50i][0u];
    let _e303 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e294 - _e298) * _e303), 0f, 1f);
    let _e306 = place;
    if (_e306 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e308 = place;
    let _e312 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e308 * mix(0.25f, 0.75f, _e312)));
    let _e316 = h_2;
    let _e317 = top;
    y_2 = (_e316 / _e317);
    let _e319 = y_2;
    if (_e319 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e324 = unnamed_1.fogData[49i][0u];
    let _e326 = h_2;
    spread = (smoothstep(0.55f, 1f, _e324) * smoothstep(0.6f, 0.85f, _e326));
    let _e329 = h_2;
    let _e333 = unnamed_1.fogData[49i][0u];
    let _e338 = unnamed_1.fogData[49i][0u];
    let _e340 = q_4;
    let _e342 = (_e340.xz * 0.9f);
    let _e346 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e342.x, _e342.y, 0.37f), 0f);
    fold = (_e329 - (((0.1f * _e333) * _e338) * _e346.x));
    let _e350 = place;
    let _e352 = spread;
    let _e353 = place;
    let _e356 = y_2;
    let _e357 = y_2;
    let _e364 = unnamed_1.fogData[49i][0u];
    let _e369 = unnamed_1.fogData[49i][0u];
    let _e372 = fold;
    body = ((mix(sqrt(_e350), 1f, (_e352 * _e353)) * (1f - (_e356 * _e357))) * smoothstep(0f, (0.05f + ((0.12f * _e364) * _e369)), _e372));
    let _e375 = body;
    if (_e375 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e380 = unnamed_1.fogData[49i][1u];
    let _e383 = q_4[1u];
    q_4[1u] = (_e383 - (0.1f * _e380));
    let _e386 = body;
    let _e387 = q_4;
    let _e389 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e387 * 0.62f), 0f);
    left = (_e386 - (0.7f * (1f - _e389.x)));
    let _e394 = left;
    if (_e394 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e396 = (*detail);
    if (_e396 > 0i) {
        let _e398 = (*detail);
        if (_e398 > 1i) {
            let _e400 = q_4;
            let _e402 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e400 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_16 = (1f - _e402.y);
        } else {
            local_16 = 0.45f;
        }
        let _e405 = local_16;
        let _e407 = left;
        left = (_e407 - (0.3f * _e405));
    }
    let _e412 = unnamed_1.fogData[6i][3u];
    let _e413 = left;
    let _e420 = unnamed_1.fogData[49i][0u];
    let _e423 = h_2;
    density = ((_e412 * clamp((7f * _e413), 0f, 1f)) * mix((0.6f - (0.35f * _e420)), 1f, smoothstep(0f, 0.3f, _e423)));
    let _e427 = density;
    let _e432 = unnamed_1.fogData[6i][3u];
    let _e436 = unnamed_1.fogData[6i][1u];
    let _e438 = top;
    let _e439 = h_2;
    let _e442 = place;
    return vec2<f32>(max(_e427, 0f), (((_e432 * _e436) * (_e438 - _e439)) * _e442));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_2: ptr<function, f32>, c_4: ptr<function, f32>) -> f32 {
    var d_1: f32;

    let _e218 = (*g_2);
    let _e219 = (*g_2);
    let _e222 = (*g_2);
    let _e224 = (*c_4);
    d_1 = ((1f + (_e218 * _e219)) - ((2f * _e222) * _e224));
    let _e227 = (*g_2);
    let _e228 = (*g_2);
    let _e231 = d_1;
    let _e233 = d_1;
    return ((1f - (_e227 * _e228)) / ((12.566371f * _e231) * sqrt(_e233)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_17: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_18: vec3<f32>;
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
    var param_86: f32;
    var param_87: f32;
    var param_88: f32;
    var param_89: f32;
    var param_90: f32;
    var param_91: f32;
    var param_92: f32;
    var param_93: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: i32;
    var here: vec2<f32>;
    var param_96: vec3<f32>;
    var param_97: i32;
    var density_1: f32;
    var local_19: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_98: vec3<f32>;
    var param_99: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e268 = unnamed_1.fogData[1i];
    let _e272 = unnamed_1.fogData[1i];
    if (dot(_e268.xyz, _e272.xyz) > 0.000000000001f) {
        let _e278 = unnamed_1.fogData[1i];
        local_17 = normalize(_e278.xyz);
    } else {
        local_17 = vec3<f32>(0f, 0f, 0f);
    }
    let _e281 = local_17;
    l_3 = _e281;
    let _e285 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e285)));
    let _e289 = (*ray_5);
    let _e290 = l_3;
    facing = dot(_e289, _e290);
    let _e293 = l_3[1u];
    if (_e293 > 0f) {
        let _e298 = unnamed_1.fogData[4i][0u];
        let _e302 = unnamed_1.fogData[48i];
        let _e306 = l_3[1u];
        local_18 = ((_e302.xyz * (3.1415927f * _e298)) * smoothstep(0f, 0.02f, _e306));
    } else {
        local_18 = vec3<f32>(0f, 0f, 0f);
    }
    let _e309 = local_18;
    sun_1 = _e309;
    let _e311 = (*span)[1u];
    let _e313 = (*span)[0u];
    reach = (_e311 - _e313);
    let _e316 = (*span)[1u];
    let _e318 = (*span)[0u];
    let _e320 = (*span)[1u];
    ratio_1 = clamp((_e316 / max(_e318, (0.02f * _e320))), 1.01f, 50f);
    let _e326 = (*span)[0u];
    let _e327 = reach;
    let _e328 = ratio_1;
    behind = (_e326 - (_e327 / (_e328 - 1f)));
    let _e332 = ratio_1;
    let _e333 = steps;
    grow = (pow(_e332, (1f / _e333)) - 1f);
    let _e338 = (*span)[0u];
    let _e339 = (*offset);
    let _e341 = (*span)[0u];
    let _e342 = behind;
    let _e345 = grow;
    t_2 = (_e338 + ((_e339 * (_e341 - _e342)) * _e345));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_86 = 0.78f;
    let _e348 = facing;
    param_87 = _e348;
    let _e349 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_86), (&param_87));
    param_88 = -0.25f;
    let _e351 = facing;
    param_89 = _e351;
    let _e352 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_88), (&param_89));
    param_90 = 0.4f;
    let _e355 = facing;
    param_91 = _e355;
    let _e356 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_90), (&param_91));
    param_92 = -0.12f;
    let _e358 = facing;
    param_93 = _e358;
    let _e359 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_92), (&param_93));
    round_ = vec3<f32>(((0.68f * _e349) + (0.32f * _e352)), ((0.68f * _e356) + (0.32f * _e359)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e363 = k_2;
        if (_e363 < 640i) {
            let _e365 = t_2;
            let _e367 = (*span)[1u];
            let _e369 = clear;
            if ((_e365 >= _e367) || (_e369 < 0.01f)) {
                break;
            }
            let _e372 = t_2;
            let _e373 = behind;
            let _e375 = grow;
            dt = ((_e372 - _e373) * _e375);
            let _e377 = (*eye_1);
            let _e378 = (*ray_5);
            let _e379 = t_2;
            p_12 = (_e377 + (_e378 * _e379));
            let _e382 = inside_3;
            if (_e382 == 0i) {
                let _e384 = p_12;
                param_94 = _e384;
                param_95 = 0i;
                let _e385 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_94), (&param_95));
                if (_e385.x <= 0f) {
                    let _e388 = dt;
                    let _e389 = t_2;
                    t_2 = (_e389 + _e388);
                } else {
                    inside_3 = 8i;
                    let _e391 = t_2;
                    let _e392 = dt;
                    let _e396 = (*span)[0u];
                    let _e397 = (*offset);
                    let _e399 = dt;
                    t_2 = max((_e391 - (0.75f * _e392)), (_e396 + ((_e397 * 0.25f) * _e399)));
                }
                continue;
            }
            let _e403 = dt;
            let _e406 = (*span)[1u];
            let _e407 = t_2;
            dt = min((0.25f * _e403), (_e406 - _e407));
            let _e410 = t_2;
            let _e411 = behind;
            let _e414 = grow;
            let _e416 = t_2;
            t_2 = (_e416 + ((0.25f * (_e410 - _e411)) * _e414));
            let _e418 = p_12;
            param_96 = _e418;
            param_97 = 2i;
            let _e419 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_96), (&param_97));
            here = _e419;
            let _e421 = here[0u];
            density_1 = _e421;
            let _e422 = density_1;
            if (_e422 > 0f) {
                local_19 = 8i;
            } else {
                let _e424 = inside_3;
                local_19 = (_e424 - 1i);
            }
            let _e426 = local_19;
            inside_3 = _e426;
            let _e427 = density_1;
            if (_e427 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e432 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e432);
            let _e435 = sun_1[0u];
            let _e437 = sun_1[1u];
            let _e440 = sun_1[2u];
            if (((_e435 + _e437) + _e440) > 0f) {
                n_3 = 0i;
                loop {
                    let _e443 = n_3;
                    if (_e443 < 6i) {
                        let _e445 = p_12;
                        let _e446 = l_3;
                        let _e447 = at_7;
                        let _e448 = stride;
                        let _e453 = n_3;
                        param_98 = (_e445 + (_e446 * (_e447 + (0.5f * _e448))));
                        param_99 = select(1i, 2i, (_e453 < 2i));
                        let _e456 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_98), (&param_99));
                        let _e458 = stride;
                        let _e460 = depth_2;
                        depth_2 = (_e460 + (_e456.x * _e458));
                        let _e462 = stride;
                        let _e463 = at_7;
                        at_7 = (_e463 + _e462);
                        let _e465 = stride;
                        stride = (_e465 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e467 = n_3;
                        n_3 = (_e467 + 1i);
                    }
                }
            }
            let _e469 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e469))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e474 = sun_1;
            let _e475 = beam;
            let _e476 = round_;
            lit_2 = (_e474 * dot(_e475, _e476));
            let _e481 = unnamed_1.fogData[5i];
            let _e485 = unnamed_1.fogData[52i];
            let _e489 = here[1u];
            let _e495 = lit_2;
            lit_2 = (_e495 + ((_e481.xyz + _e485.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e489))))));
            let _e497 = density_1;
            let _e499 = dt;
            pass_ = exp((-(_e497) * _e499));
            let _e502 = clear;
            let _e503 = pass_;
            share_2 = (_e502 * (1f - _e503));
            let _e506 = share_2;
            let _e507 = lit_2;
            let _e509 = light_1;
            light_1 = (_e509 + (_e507 * _e506));
            let _e511 = share_2;
            let _e512 = p_12;
            let _e513 = (*eye_1);
            let _e516 = far;
            far = (_e516 + (_e511 * distance(_e512, _e513)));
            let _e518 = pass_;
            let _e519 = clear;
            clear = (_e519 * _e518);
            continue;
        } else {
            break;
        }
        continuing {
            let _e521 = k_2;
            k_2 = (_e521 + 1i);
        }
    }
    let _e523 = clear;
    cover_1 = (1f - _e523);
    let _e525 = cover_1;
    if (_e525 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e527 = far;
    let _e528 = cover_1;
    let _e533 = unnamed_1.fogData[49i][2u];
    away = ((_e527 / _e528) / _e533);
    let _e535 = away;
    let _e537 = away;
    let _e540 = away;
    seen_2 = (exp(((-6f * _e535) * _e537)) * (1f - smoothstep(0.75f, 1f, _e540)));
    let _e544 = light_1;
    let _e545 = seen_2;
    let _e546 = (_e544 * _e545);
    let _e547 = cover_1;
    let _e548 = seen_2;
    return vec4<f32>(_e546.x, _e546.y, _e546.z, (1f - (_e547 * _e548)));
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

    let _e228 = textureDimensions(cloudImageTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e228));
    let _e231 = (*uv_5);
    let _e232 = size_1;
    at_8 = ((_e231 * _e232) - vec2(0.5f));
    let _e236 = at_8;
    f_4 = fract(_e236);
    let _e238 = f_4;
    let _e239 = at_8;
    at_8 = (_e239 - _e238);
    let _e241 = f_4;
    g_3 = (vec2(1f) - _e241);
    let _e244 = g_3;
    let _e245 = g_3;
    let _e247 = g_3;
    a_5 = (((_e244 * _e245) * _e247) / vec2(6f));
    let _e251 = f_4;
    let _e253 = f_4;
    let _e255 = f_4;
    b = (vec2(0.6666667f) - (((_e251 * 0.5f) * _e253) * (vec2(2f) - _e255)));
    let _e261 = f_4;
    let _e262 = f_4;
    let _e264 = f_4;
    d_2 = (((_e261 * _e262) * _e264) / vec2(6f));
    let _e268 = a_5;
    let _e271 = b;
    let _e273 = d_2;
    c_5 = (((vec2(1f) - _e268) - _e271) - _e273);
    let _e275 = a_5;
    let _e276 = b;
    low = (_e275 + _e276);
    let _e278 = c_5;
    let _e279 = d_2;
    high = (_e278 + _e279);
    let _e281 = at_8;
    let _e284 = b;
    let _e285 = low;
    let _e288 = size_1;
    first_3 = (((_e281 - vec2(0.5f)) + (_e284 / _e285)) / _e288);
    let _e290 = at_8;
    let _e293 = d_2;
    let _e294 = high;
    let _e297 = size_1;
    second = (((_e290 + vec2(1.5f)) + (_e293 / _e294)) / _e297);
    let _e300 = low[1u];
    let _e302 = low[0u];
    let _e303 = first_3;
    let _e304 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e303, 0f);
    let _e307 = high[0u];
    let _e309 = second[0u];
    let _e311 = first_3[1u];
    let _e313 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e309, _e311), 0f);
    let _e318 = high[1u];
    let _e320 = low[0u];
    let _e322 = first_3[0u];
    let _e324 = second[1u];
    let _e326 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e322, _e324), 0f);
    let _e329 = high[0u];
    let _e330 = second;
    let _e331 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e330, 0f);
    return ((((_e304 * _e302) + (_e313 * _e307)) * _e300) + (((_e326 * _e320) + (_e331 * _e329)) * _e318));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_20: vec2<f32>;
    var a_6: f32;
    var b_1: f32;

    let _e225 = unnamed_1.fogData[6i][0u];
    let _e227 = (*eye_2)[1u];
    low_1 = (_e225 - _e227);
    let _e229 = low_1;
    let _e233 = unnamed_1.fogData[6i][1u];
    high_1 = (_e229 + _e233);
    let _e236 = (*ray_6)[1u];
    if (abs(_e236) < 0.00001f) {
        let _e239 = low_1;
        let _e241 = high_1;
        if ((_e239 < 0f) && (_e241 > 0f)) {
            let _e247 = unnamed_1.fogData[49i][2u];
            local_20 = vec2<f32>(0f, _e247);
        } else {
            local_20 = vec2<f32>(0f, 0f);
        }
        let _e249 = local_20;
        return _e249;
    }
    let _e250 = low_1;
    let _e252 = (*ray_6)[1u];
    a_6 = (_e250 / _e252);
    let _e254 = high_1;
    let _e256 = (*ray_6)[1u];
    b_1 = (_e254 / _e256);
    let _e258 = a_6;
    let _e259 = b_1;
    let _e262 = a_6;
    let _e263 = b_1;
    let _e268 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e258, _e259), 0f), min(max(_e262, _e263), _e268));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_100: vec2<f32>;
    var param_101: vec2<f32>;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;

    let _e222 = (*p_13);
    q_5 = floor(_e222);
    let _e224 = (*p_13);
    f_5 = fract(_e224);
    let _e226 = f_5;
    let _e227 = f_5;
    let _e229 = f_5;
    f_5 = ((_e226 * _e227) * (vec2(3f) - (_e229 * 2f)));
    let _e234 = q_5;
    param_100 = _e234;
    let _e235 = hash21_u0028_vf2_u003b((&param_100));
    let _e236 = q_5;
    param_101 = (_e236 + vec2<f32>(1f, 0f));
    let _e238 = hash21_u0028_vf2_u003b((&param_101));
    let _e240 = f_5[0u];
    let _e242 = q_5;
    param_102 = (_e242 + vec2<f32>(0f, 1f));
    let _e244 = hash21_u0028_vf2_u003b((&param_102));
    let _e245 = q_5;
    param_103 = (_e245 + vec2<f32>(1f, 1f));
    let _e247 = hash21_u0028_vf2_u003b((&param_103));
    let _e249 = f_5[0u];
    let _e252 = f_5[1u];
    return mix(mix(_e235, _e238, _e240), mix(_e244, _e247, _e249), _e252);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e217 = (*v);
    let _e218 = (*q_6);
    let _e220 = (*q_6);
    let _e222 = (*v);
    let _e225 = (*q_6)[3u];
    let _e226 = (*v);
    return (_e217 + (cross(_e218.xyz, (cross(_e220.xyz, _e222) + (_e226 * _e225))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_1: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_21: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_104: vec4<f32>;
    var param_105: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;

    let _e232 = (*v_1);
    let _e238 = unnamed_1.fogData[((8i + (5i * _e232)) + 0i)];
    sphere = _e238;
    let _e239 = (*v_1);
    let _e245 = unnamed_1.fogData[((8i + (5i * _e239)) + 2i)];
    motion = _e245;
    let _e246 = (*v_1);
    let _e252 = unnamed_1.fogData[((8i + (5i * _e246)) + 4i)];
    box = _e252;
    let _e253 = (*p_14);
    let _e254 = sphere;
    local_21 = (_e253 - _e254.xyz);
    let _e257 = local_21;
    let _e258 = local_21;
    let _e261 = sphere[3u];
    let _e263 = sphere[3u];
    r2_1 = (dot(_e257, _e258) / (_e261 * _e263));
    let _e266 = (*v_1);
    let _e273 = unnamed_1.fogData[((8i + (5i * _e266)) + 1i)][3u];
    density_2 = _e273;
    let _e274 = r2_1;
    let _e276 = density_2;
    if ((_e274 >= 1f) || (_e276 <= 0f)) {
        return 0f;
    }
    let _e280 = box[0u];
    if (_e280 > 0f) {
        let _e282 = box;
        let _e284 = (*v_1);
        let _e290 = unnamed_1.fogData[((8i + (5i * _e284)) + 3i)];
        param_104 = _e290;
        let _e291 = local_21;
        param_105 = _e291;
        let _e292 = turn_u0028_vf4_u003b_vf3_u003b((&param_104), (&param_105));
        inside_4 = (_e282.xyz - abs(_e292));
        let _e295 = inside_4;
        if any((_e295 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e298 = box;
        let _e301 = box[3u];
        let _e306 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e298.xyz, vec3(_e301)), vec3(0.000001f)), _e306);
        let _e309 = edge_2[0u];
        let _e311 = edge_2[1u];
        let _e314 = edge_2[2u];
        let _e316 = density_2;
        density_2 = (_e316 * ((_e309 * _e311) * _e314));
    } else {
        let _e318 = r2_1;
        let _e320 = r2_1;
        let _e323 = density_2;
        density_2 = (_e323 * ((1f - _e318) * (1f - _e320)));
    }
    let _e326 = motion[3u];
    if (_e326 > 0f) {
        let _e328 = local_21;
        let _e329 = motion;
        let _e331 = (*time_2);
        let _e335 = sphere[3u];
        w = ((_e328 - (_e329.xyz * _e331)) * (3f / _e335));
        let _e338 = w;
        param_106 = (_e338.xz + vec2(1.7f));
        let _e342 = noise2_u0028_vf2_u003b((&param_106));
        let _e343 = w;
        param_107 = ((_e343.xy * 1.3f) + vec2(4.1f));
        let _e348 = noise2_u0028_vf2_u003b((&param_107));
        billow = (0.5f * (_e342 + _e348));
        let _e351 = billow;
        let _e355 = motion[3u];
        let _e357 = density_2;
        density_2 = (_e357 * mix(1f, (0.3f + (1.4f * _e351)), _e355));
    }
    let _e359 = density_2;
    return _e359;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_2: vec3<f32>;
    var from_: vec3<f32>;
    var param_108: vec4<f32>;
    var param_109: vec3<f32>;
    var along_1: vec3<f32>;
    var param_110: vec4<f32>;
    var param_111: vec3<f32>;
    var a_7: vec3<f32>;
    var b_2: vec3<f32>;
    var near: vec3<f32>;
    var far_1: vec3<f32>;

    let _e230 = (*v_2);
    let _e236 = unnamed_1.fogData[((8i + (5i * _e230)) + 4i)];
    size_2 = _e236.xyz;
    let _e238 = (*v_2);
    let _e242 = (*eye_3);
    let _e243 = (*v_2);
    let _e249 = unnamed_1.fogData[((8i + (5i * _e243)) + 0i)];
    let _e254 = unnamed_1.fogData[((8i + (5i * _e238)) + 3i)];
    param_108 = _e254;
    param_109 = (_e242 - _e249.xyz);
    let _e255 = turn_u0028_vf4_u003b_vf3_u003b((&param_108), (&param_109));
    from_ = _e255;
    let _e256 = (*v_2);
    let _e262 = unnamed_1.fogData[((8i + (5i * _e256)) + 3i)];
    param_110 = _e262;
    let _e263 = (*ray_7);
    param_111 = _e263;
    let _e264 = turn_u0028_vf4_u003b_vf3_u003b((&param_110), (&param_111));
    along_1 = _e264;
    let _e265 = along_1;
    let _e266 = along_1;
    along_1 = select(_e265, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e266) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e270 = size_2;
    let _e272 = from_;
    let _e274 = along_1;
    a_7 = ((-(_e270) - _e272) / _e274);
    let _e276 = size_2;
    let _e277 = from_;
    let _e279 = along_1;
    b_2 = ((_e276 - _e277) / _e279);
    let _e281 = a_7;
    let _e282 = b_2;
    near = min(_e281, _e282);
    let _e284 = a_7;
    let _e285 = b_2;
    far_1 = max(_e284, _e285);
    let _e288 = near[0u];
    let _e290 = near[1u];
    let _e293 = near[2u];
    let _e297 = far_1[0u];
    let _e299 = far_1[1u];
    let _e302 = far_1[2u];
    let _e303 = (*limit_1);
    return vec2<f32>(max(max(_e288, _e290), max(_e293, 0f)), min(min(_e297, _e299), min(_e302, _e303)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_3: i32;
    var part_1: vec2<f32>;
    var param_112: i32;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;

    let _e226 = (*limit_2);
    span_1 = vec2<f32>(_e226, 0f);
    v_3 = 0i;
    loop {
        let _e228 = v_3;
        if (_e228 < 8i) {
            let _e230 = v_3;
            let _e231 = (*volumes);
            if (_e230 >= _e231) {
                break;
            }
            let _e233 = v_3;
            let _e240 = unnamed_1.fogData[((8i + (5i * _e233)) + 4i)][0u];
            if (_e240 <= 0f) {
                continue;
            }
            let _e242 = v_3;
            param_112 = _e242;
            let _e243 = (*eye_4);
            param_113 = _e243;
            let _e244 = (*ray_8);
            param_114 = _e244;
            let _e245 = (*limit_2);
            param_115 = _e245;
            let _e246 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_112), (&param_113), (&param_114), (&param_115));
            part_1 = _e246;
            let _e248 = part_1[1u];
            let _e250 = part_1[0u];
            if (_e248 > _e250) {
                let _e253 = span_1[0u];
                let _e255 = part_1[0u];
                let _e258 = span_1[1u];
                let _e260 = part_1[1u];
                span_1 = vec2<f32>(min(_e253, _e255), max(_e258, _e260));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e263 = v_3;
            v_3 = (_e263 + 1i);
        }
    }
    let _e265 = span_1;
    return _e265;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_1: f32;
    var rise: f32;
    var to: f32;
    var a_8: f32;
    var local_22: f32;
    var b_3: f32;
    var local_23: f32;

    let _e229 = unnamed_1.fogData[3i][1u];
    k_3 = _e229;
    let _e231 = (*eye_5)[1u];
    let _e235 = unnamed_1.fogData[3i][0u];
    from_1 = (_e231 - _e235);
    let _e238 = (*ray_9)[1u];
    let _e239 = (*t_3);
    rise = (_e238 * _e239);
    let _e241 = from_1;
    let _e242 = rise;
    to = (_e241 + _e242);
    let _e244 = rise;
    let _e246 = k_3;
    if ((abs(_e244) * _e246) < 0.01f) {
        let _e252 = unnamed_1.fogData[2i][3u];
        let _e253 = k_3;
        let _e255 = from_1;
        let _e256 = rise;
        let _e263 = (*t_3);
        return ((_e252 * exp((-(_e253) * max((_e255 + (0.5f * _e256)), 0f)))) * _e263);
    }
    let _e265 = from_1;
    if (_e265 > 0f) {
        let _e267 = k_3;
        let _e269 = from_1;
        let _e273 = k_3;
        local_22 = ((1f - exp((-(_e267) * _e269))) / _e273);
    } else {
        let _e275 = from_1;
        local_22 = _e275;
    }
    let _e276 = local_22;
    a_8 = _e276;
    let _e277 = to;
    if (_e277 > 0f) {
        let _e279 = k_3;
        let _e281 = to;
        let _e285 = k_3;
        local_23 = ((1f - exp((-(_e279) * _e281))) / _e285);
    } else {
        let _e287 = to;
        local_23 = _e287;
    }
    let _e288 = local_23;
    b_3 = _e288;
    let _e292 = unnamed_1.fogData[2i][3u];
    let _e293 = b_3;
    let _e294 = a_8;
    let _e298 = (*ray_9)[1u];
    return ((_e292 * (_e293 - _e294)) / _e298);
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
    var local_24: vec2<f32>;
    var local_25: vec2<f32>;

    let _e233 = (*axis);
    let _e234 = (*ray_10);
    along_2 = dot(_e233, _e234);
    let _e236 = (*axis);
    let _e237 = (*from_2);
    start = dot(_e236, _e237);
    let _e239 = (*cosine);
    let _e240 = (*cosine);
    c2_ = (_e239 * _e240);
    let _e242 = along_2;
    let _e243 = along_2;
    let _e245 = c2_;
    a_9 = ((_e242 * _e243) - _e245);
    let _e247 = along_2;
    let _e248 = start;
    let _e250 = c2_;
    let _e251 = (*ray_10);
    let _e252 = (*from_2);
    b_4 = ((_e247 * _e248) - (_e250 * dot(_e251, _e252)));
    let _e256 = start;
    let _e257 = start;
    let _e259 = c2_;
    let _e260 = (*from_2);
    let _e261 = (*from_2);
    c_6 = ((_e256 * _e257) - (_e259 * dot(_e260, _e261)));
    let _e265 = a_9;
    if (abs(_e265) < 0.00001f) {
        let _e268 = a_9;
        a_9 = select(0.00001f, -0.00001f, (_e268 < 0f));
    }
    let _e271 = b_4;
    let _e272 = b_4;
    let _e274 = a_9;
    let _e275 = c_6;
    root = ((_e271 * _e272) - (_e274 * _e275));
    let _e278 = root;
    if (_e278 <= 0f) {
        let _e280 = a_9;
        let _e282 = (*span_2);
        return select(_e282, vec2<f32>(1f, 0f), vec2((_e280 < 0f)));
    }
    let _e285 = root;
    root = sqrt(_e285);
    let _e287 = b_4;
    let _e289 = root;
    let _e291 = a_9;
    first_4 = ((-(_e287) - _e289) / _e291);
    let _e293 = b_4;
    let _e295 = root;
    let _e297 = a_9;
    second_1 = ((-(_e293) + _e295) / _e297);
    let _e299 = first_4;
    let _e300 = second_1;
    lo_1 = min(_e299, _e300);
    let _e302 = first_4;
    let _e303 = second_1;
    hi_1 = max(_e302, _e303);
    let _e305 = a_9;
    if (_e305 < 0f) {
        let _e307 = start;
        let _e308 = along_2;
        let _e310 = lo_1;
        let _e311 = hi_1;
        if ((_e307 + ((_e308 * 0.5f) * (_e310 + _e311))) > 0f) {
            let _e317 = (*span_2)[0u];
            let _e318 = lo_1;
            let _e321 = (*span_2)[1u];
            let _e322 = hi_1;
            local_24 = vec2<f32>(max(_e317, _e318), min(_e321, _e322));
        } else {
            local_24 = vec2<f32>(1f, 0f);
        }
        let _e325 = local_24;
        return _e325;
    }
    let _e326 = along_2;
    if (_e326 > 0f) {
        let _e329 = (*span_2)[0u];
        let _e330 = hi_1;
        let _e333 = (*span_2)[1u];
        local_25 = vec2<f32>(max(_e329, _e330), _e333);
    } else {
        let _e336 = (*span_2)[0u];
        let _e338 = (*span_2)[1u];
        let _e339 = lo_1;
        local_25 = vec2<f32>(_e336, min(_e338, _e339));
    }
    let _e342 = local_25;
    return _e342;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_1: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_2: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_4: f32;
    var k_4: f32;
    var low_2: f32;
    var below: f32;
    var local_26: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_27: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_116: i32;
    var entry_1: vec2<f32>;
    var local_28: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_6: i32;
    var local_29: i32;
    var param_117: i32;
    var source_1: vec4<f32>;
    var param_118: i32;
    var from_3: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_30: i32;
    var settings_1: vec4<f32>;
    var param_119: i32;
    var intensity_1: vec4<f32>;
    var param_120: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var own: f32;
    var local_31: f32;
    var param_121: i32;
    var param_122: i32;
    var param_123: vec2<f32>;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: f32;
    var h_3: f32;
    var a_10: f32;
    var b_5: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var last: i32;
    var local_32: i32;
    var n_4: i32;
    var side_3: f32;
    var local_33: f32;
    var local_34: f32;
    var local_35: f32;
    var local_36: f32;
    var x_2: f32;
    var t_4: f32;
    var d2_2: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var p_15: vec3<f32>;
    var light_2: f32;
    var angle_2: f32;
    var local_37: f32;
    var high_2: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_38: f32;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var local_39: f32;
    var open: bool;
    var local_40: f32;
    var param_131: vec3<f32>;
    var param_132: i32;
    var local_41: f32;
    var param_133: vec3<f32>;
    var param_134: i32;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_42: f32;
    var local_43: f32;
    var after: f32;
    var local_44: f32;
    var thicker: f32;
    var param_135: f32;
    var param_136: f32;
    var indexable: array<f32, 5>;
    var param_137: i32;
    var param_138: f32;
    var param_139: f32;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var phi_3564_: bool;
    var phi_4117_: bool;

    let _e334 = unnamed.localLights[1i];
    grid_1 = _e334;
    let _e337 = unnamed.localLights[2i];
    slices_1 = _e337;
    let _e341 = unnamed_1.fogData[3i][2u];
    g_4 = _e341;
    let _e345 = unnamed_1.fogData[3i][1u];
    k_4 = _e345;
    let _e347 = (*eye_6)[1u];
    let _e351 = unnamed_1.fogData[3i][0u];
    low_2 = (_e347 - _e351);
    let _e353 = low_2;
    if (_e353 > 0f) {
        let _e355 = k_4;
        let _e357 = low_2;
        let _e361 = k_4;
        local_26 = ((1f - exp((-(_e355) * _e357))) / _e361);
    } else {
        let _e363 = low_2;
        local_26 = _e363;
    }
    let _e364 = local_26;
    below = _e364;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e368 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e368) / 2i)), 8i, 40i);
    let _e376 = unnamed.localLights[0i][0u];
    few = (_e376 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e378 = slice_1;
        let _e379 = few;
        if _e379 {
            local_27 = 1i;
        } else {
            let _e381 = grid_1[2u];
            local_27 = i32(_e381);
        }
        let _e383 = local_27;
        if (_e378 < _e383) {
            first_5 = 0i;
            let _e388 = unnamed.localLights[0i][0u];
            count_3 = i32(_e388);
            let _e390 = few;
            if !(_e390) {
                let _e392 = slice_1;
                let _e393 = (_e392 > 0i);
                phi_3564_ = _e393;
                if _e393 {
                    let _e395 = slices_1[0u];
                    let _e396 = slice_1;
                    let _e399 = slices_1[1u];
                    let _e403 = (*limit_3);
                    phi_3564_ = ((_e395 * exp((f32(_e396) / _e399))) > _e403);
                }
                let _e406 = phi_3564_;
                if _e406 {
                    break;
                }
                let _e407 = slice_1;
                let _e409 = grid_1[1u];
                let _e413 = (*tile_3)[1u];
                let _e416 = grid_1[0u];
                let _e420 = (*tile_3)[0u];
                cluster_1 = ((((_e407 * i32(_e409)) + _e413) * i32(_e416)) + _e420);
                let _e423 = grid_1[3u];
                let _e425 = cluster_1;
                param_116 = (i32(_e423) + (_e425 / 2i));
                let _e428 = lightTexel_u0028_i1_u003b((&param_116));
                ranges_1 = _e428;
                let _e429 = cluster_1;
                if ((_e429 & 1i) == 0i) {
                    let _e432 = ranges_1;
                    local_28 = _e432.xy;
                } else {
                    let _e434 = ranges_1;
                    local_28 = _e434.zw;
                }
                let _e436 = local_28;
                entry_1 = _e436;
                let _e438 = entry_1[0u];
                first_5 = i32(_e438);
                let _e441 = entry_1[1u];
                count_3 = i32(_e441);
            }
            m = 0i;
            loop {
                let _e443 = m;
                let _e444 = count_3;
                if (_e443 < _e444) {
                    let _e446 = first_5;
                    let _e447 = m;
                    item_1 = (_e446 + _e447);
                    let _e449 = few;
                    if _e449 {
                        let _e450 = item_1;
                        local_29 = _e450;
                    } else {
                        let _e452 = slices_1[2u];
                        let _e454 = item_1;
                        param_117 = (i32(_e452) + (_e454 / 4i));
                        let _e457 = lightTexel_u0028_i1_u003b((&param_117));
                        let _e458 = item_1;
                        let _e459 = (_e458 & 3i);
                        local_29 = i32(select(select(select(_e457[0i], _e457[1i], (1i == _e459)), _e457[2i], (2i == _e459)), _e457[3i], (3i == _e459)));
                    }
                    let _e475 = local_29;
                    i_6 = _e475;
                    let _e476 = i_6;
                    param_118 = (4i * _e476);
                    let _e478 = lightTexel_u0028_i1_u003b((&param_118));
                    source_1 = _e478;
                    let _e479 = (*eye_6);
                    let _e480 = source_1;
                    from_3 = (_e479 - _e480.xyz);
                    let _e483 = from_3;
                    let _e484 = (*ray_11);
                    middle = -(dot(_e483, _e484));
                    let _e488 = source_1[3u];
                    let _e490 = source_1[3u];
                    r2_2 = (_e488 * _e490);
                    let _e492 = from_3;
                    let _e493 = from_3;
                    let _e495 = middle;
                    let _e496 = middle;
                    near2_ = max((dot(_e492, _e493) - (_e495 * _e496)), 0f);
                    let _e500 = near2_;
                    let _e501 = r2_2;
                    if (_e500 >= _e501) {
                        continue;
                    }
                    let _e503 = r2_2;
                    let _e504 = near2_;
                    reach_1 = sqrt((_e503 - _e504));
                    let _e507 = middle;
                    let _e508 = reach_1;
                    let _e511 = middle;
                    let _e512 = reach_1;
                    let _e514 = (*limit_3);
                    span_3 = vec2<f32>(max((_e507 - _e508), 0f), min((_e511 + _e512), _e514));
                    let _e518 = span_3[1u];
                    let _e520 = span_3[0u];
                    if (_e518 <= _e520) {
                        continue;
                    }
                    let _e522 = few;
                    if !(_e522) {
                        let _e525 = span_3[0u];
                        let _e527 = span_3[1u];
                        enter = mix(_e525, _e527, 0.001f);
                        let _e529 = enter;
                        let _e531 = slices_1[0u];
                        if (_e529 <= _e531) {
                            local_30 = 0i;
                        } else {
                            let _e533 = enter;
                            let _e535 = slices_1[0u];
                            let _e539 = slices_1[1u];
                            local_30 = i32(floor((log((_e533 / _e535)) * _e539)));
                        }
                        let _e543 = local_30;
                        home = _e543;
                        let _e544 = home;
                        let _e545 = slice_1;
                        if (_e544 != _e545) {
                            continue;
                        }
                    }
                    let _e547 = i_6;
                    param_119 = ((4i * _e547) + 3i);
                    let _e550 = lightTexel_u0028_i1_u003b((&param_119));
                    settings_1 = _e550;
                    let _e551 = i_6;
                    param_120 = ((4i * _e551) + 1i);
                    let _e554 = lightTexel_u0028_i1_u003b((&param_120));
                    intensity_1 = _e554;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e556 = settings_1[2u];
                    if (_e556 <= 0f) {
                        continue;
                    }
                    let _e559 = intensity_1[3u];
                    spot = (_e559 > 0.5f);
                    let _e562 = intensity_1[3u];
                    if (abs((_e562 - 0.5f)) > 1f) {
                        let _e567 = grid_1[3u];
                        let _e569 = i_6;
                        let _e573 = unnamed.localLights[0i][0u];
                        param_121 = (i32(_e567) + (3i * (_e569 - i32(_e573))));
                        let _e578 = lightTexel_u0028_i1_u003b((&param_121));
                        local_31 = _e578.y;
                    } else {
                        local_31 = 0f;
                    }
                    let _e580 = local_31;
                    own = _e580;
                    let _e581 = spot;
                    if _e581 {
                        let _e582 = i_6;
                        param_122 = ((4i * _e582) + 2i);
                        let _e585 = lightTexel_u0028_i1_u003b((&param_122));
                        cone_1 = _e585;
                        let _e587 = cone_1[3u];
                        if (_e587 > 0f) {
                            let _e589 = span_3;
                            param_123 = _e589;
                            let _e590 = from_3;
                            param_124 = _e590;
                            let _e591 = (*ray_11);
                            param_125 = _e591;
                            let _e592 = cone_1;
                            param_126 = _e592.xyz;
                            let _e595 = cone_1[3u];
                            param_127 = _e595;
                            let _e596 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_123), (&param_124), (&param_125), (&param_126), (&param_127));
                            span_3 = _e596;
                        }
                        let _e598 = span_3[1u];
                        let _e600 = span_3[0u];
                        if (_e598 <= _e600) {
                            continue;
                        }
                    }
                    let _e602 = near2_;
                    h_3 = max(sqrt(_e602), 0.1f);
                    let _e606 = span_3[0u];
                    let _e607 = middle;
                    let _e609 = h_3;
                    a_10 = atan(((_e606 - _e607) / _e609));
                    let _e613 = span_3[1u];
                    let _e614 = middle;
                    let _e616 = h_3;
                    b_5 = atan(((_e613 - _e614) / _e616));
                    let _e619 = a_10;
                    let _e620 = b_5;
                    center_1 = tan((0.5f * (_e619 + _e620)));
                    let _e624 = b_5;
                    let _e625 = a_10;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e624 - _e625))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e631 = settings_1[1u];
                    if (_e631 > 0.5f) {
                        let _e633 = taps;
                        local_32 = (5i + _e633);
                    } else {
                        local_32 = 5i;
                    }
                    let _e635 = local_32;
                    last = _e635;
                    n_4 = 0i;
                    loop {
                        let _e636 = n_4;
                        let _e637 = last;
                        if (_e636 < _e637) {
                            let _e639 = n_4;
                            if (_e639 == 2i) {
                                local_33 = 0f;
                            } else {
                                let _e641 = n_4;
                                if (_e641 == 0i) {
                                    let _e644 = sides[1u];
                                    local_34 = -(_e644);
                                } else {
                                    let _e646 = n_4;
                                    if (_e646 == 1i) {
                                        let _e649 = sides[0u];
                                        local_35 = -(_e649);
                                    } else {
                                        let _e651 = n_4;
                                        if (_e651 == 3i) {
                                            let _e654 = sides[0u];
                                            local_36 = _e654;
                                        } else {
                                            let _e656 = sides[1u];
                                            local_36 = _e656;
                                        }
                                        let _e657 = local_36;
                                        local_35 = _e657;
                                    }
                                    let _e658 = local_35;
                                    local_34 = _e658;
                                }
                                let _e659 = local_34;
                                local_33 = _e659;
                            }
                            let _e660 = local_33;
                            side_3 = _e660;
                            let _e661 = n_4;
                            if (_e661 >= 5i) {
                                let _e663 = b_5;
                                let _e664 = a_10;
                                let _e666 = n_4;
                                let _e669 = (*offset_1);
                                let _e671 = taps;
                                side_3 = tan(((_e663 - _e664) * (((f32((_e666 - 5i)) + _e669) / f32(_e671)) - 0.5f)));
                            }
                            let _e677 = h_3;
                            let _e678 = center_1;
                            let _e679 = side_3;
                            let _e682 = center_1;
                            let _e683 = side_3;
                            x_2 = ((_e677 * (_e678 + _e679)) / (1f - (_e682 * _e683)));
                            let _e687 = middle;
                            let _e688 = x_2;
                            t_4 = (_e687 + _e688);
                            let _e690 = near2_;
                            let _e691 = x_2;
                            let _e692 = x_2;
                            d2_2 = max((_e690 + (_e691 * _e692)), 0.00000001f);
                            let _e696 = d2_2;
                            let _e697 = r2_2;
                            ratio_2 = min((_e696 / _e697), 1f);
                            let _e700 = x_2;
                            let _e702 = d2_2;
                            cosine_1 = (-(_e700) * inverseSqrt(_e702));
                            let _e705 = (*eye_6);
                            let _e706 = (*ray_11);
                            let _e707 = t_4;
                            p_15 = (_e705 + (_e706 * _e707));
                            let _e710 = ratio_2;
                            let _e711 = ratio_2;
                            let _e714 = ratio_2;
                            let _e715 = ratio_2;
                            let _e719 = h_3;
                            let _e720 = h_3;
                            let _e722 = x_2;
                            let _e723 = x_2;
                            let _e727 = h_3;
                            let _e728 = d2_2;
                            light_2 = ((((1f - (_e710 * _e711)) * (1f - (_e714 * _e715))) * ((_e719 * _e720) + (_e722 * _e723))) / (_e727 * max(_e728, 0.01f)));
                            let _e732 = own;
                            if (_e732 != 0f) {
                                let _e734 = d2_2;
                                let _e736 = own;
                                let _e738 = light_2;
                                light_2 = (_e738 * pow(max(_e734, 0.0001f), _e736));
                            }
                            let _e740 = spot;
                            if _e740 {
                                let _e741 = cone_1;
                                let _e743 = p_15;
                                let _e744 = source_1;
                                let _e748 = d2_2;
                                angle_2 = (dot(_e741.xyz, (_e743 - _e744.xyz)) * inverseSqrt(_e748));
                                let _e752 = settings_1[0u];
                                let _e754 = cone_1[3u];
                                if (_e752 > _e754) {
                                    let _e757 = cone_1[3u];
                                    let _e759 = settings_1[0u];
                                    let _e760 = angle_2;
                                    local_37 = smoothstep(_e757, _e759, _e760);
                                } else {
                                    let _e763 = cone_1[3u];
                                    let _e764 = angle_2;
                                    local_37 = step(_e763, _e764);
                                }
                                let _e766 = local_37;
                                let _e767 = light_2;
                                light_2 = (_e767 * _e766);
                            }
                            let _e770 = p_15[1u];
                            let _e774 = unnamed_1.fogData[3i][0u];
                            high_2 = (_e770 - _e774);
                            let _e776 = k_4;
                            let _e778 = high_2;
                            thin = exp((-(_e776) * max(_e778, 0f)));
                            let _e785 = unnamed_1.fogData[2i][3u];
                            let _e786 = thin;
                            fog = (_e785 * _e786);
                            let _e788 = high_2;
                            let _e789 = low_2;
                            let _e792 = k_4;
                            if ((abs((_e788 - _e789)) * _e792) < 0.01f) {
                                let _e795 = (*eye_6);
                                param_128 = _e795;
                                let _e796 = (*ray_11);
                                param_129 = _e796;
                                let _e797 = t_4;
                                param_130 = _e797;
                                let _e798 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_128), (&param_129), (&param_130));
                                local_38 = _e798;
                            } else {
                                let _e802 = unnamed_1.fogData[2i][3u];
                                let _e803 = high_2;
                                if (_e803 > 0f) {
                                    let _e805 = thin;
                                    let _e807 = k_4;
                                    local_39 = ((1f - _e805) / _e807);
                                } else {
                                    let _e809 = high_2;
                                    local_39 = _e809;
                                }
                                let _e810 = local_39;
                                let _e811 = below;
                                let _e815 = (*ray_11)[1u];
                                local_38 = ((_e802 * (_e810 - _e811)) / _e815);
                            }
                            let _e817 = local_38;
                            depth_3 = _e817;
                            let _e818 = t_4;
                            let _e820 = (*cover_2)[0u];
                            let _e821 = (_e818 < _e820);
                            phi_4117_ = _e821;
                            if !(_e821) {
                                let _e823 = t_4;
                                let _e825 = (*cover_2)[1u];
                                phi_4117_ = (_e823 > _e825);
                            }
                            let _e828 = phi_4117_;
                            open = _e828;
                            let _e829 = (*rainHaze);
                            if (_e829 > 0f) {
                                let _e831 = open;
                                if _e831 {
                                    let _e832 = (*rainHaze);
                                    local_40 = _e832;
                                } else {
                                    let _e833 = (*rainHaze);
                                    let _e834 = p_15;
                                    param_131 = _e834;
                                    param_132 = 0i;
                                    let _e835 = airCover_u0028_vf3_u003b_i1_u003b((&param_131), (&param_132));
                                    local_40 = (_e833 * (1f - _e835));
                                }
                                let _e838 = local_40;
                                let _e839 = fog;
                                fog = (_e839 + _e838);
                            }
                            let _e841 = (*snowHaze);
                            if (_e841 > 0f) {
                                let _e843 = open;
                                if _e843 {
                                    let _e844 = (*snowHaze);
                                    local_41 = _e844;
                                } else {
                                    let _e845 = (*snowHaze);
                                    let _e846 = p_15;
                                    param_133 = _e846;
                                    param_134 = 1i;
                                    let _e847 = airCover_u0028_vf3_u003b_i1_u003b((&param_133), (&param_134));
                                    local_41 = (_e845 * (1f - _e847));
                                }
                                let _e850 = local_41;
                                let _e851 = fog;
                                fog = (_e851 + _e850);
                            }
                            let _e853 = t_4;
                            let _e855 = (*limit_3);
                            eighth = clamp(((8f * _e853) / _e855), 0f, 7.999f);
                            let _e858 = eighth;
                            part_2 = i32(_e858);
                            let _e860 = part_2;
                            if (_e860 == 0i) {
                                local_42 = 0f;
                            } else {
                                let _e862 = part_2;
                                if (_e862 <= 4i) {
                                    let _e864 = part_2;
                                    let _e867 = (*early)[(_e864 - 1i)];
                                    local_43 = _e867;
                                } else {
                                    let _e868 = part_2;
                                    let _e871 = (*late)[(_e868 - 5i)];
                                    local_43 = _e871;
                                }
                                let _e872 = local_43;
                                local_42 = _e872;
                            }
                            let _e873 = local_42;
                            before_1 = _e873;
                            let _e874 = part_2;
                            if (_e874 < 4i) {
                                let _e876 = part_2;
                                let _e878 = (*early)[_e876];
                                local_44 = _e878;
                            } else {
                                let _e879 = part_2;
                                let _e882 = (*late)[(_e879 - 4i)];
                                local_44 = _e882;
                            }
                            let _e883 = local_44;
                            after = _e883;
                            let _e884 = before_1;
                            let _e885 = after;
                            let _e886 = eighth;
                            thicker = mix(_e884, _e885, fract(_e886));
                            let _e889 = fog;
                            let _e890 = depth_3;
                            let _e892 = thicker;
                            let _e896 = g_4;
                            param_135 = _e896;
                            let _e897 = cosine_1;
                            param_136 = _e897;
                            let _e898 = phase_u0028_f1_u003b_f1_u003b((&param_135), (&param_136));
                            let _e900 = light_2;
                            light_2 = (_e900 * ((_e889 * exp((-(_e890) - _e892))) * _e898));
                            let _e902 = n_4;
                            if (_e902 < 5i) {
                                let _e904 = n_4;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e906 = indexable[_e904];
                                let _e907 = light_2;
                                let _e909 = total;
                                total = (_e909 + (_e906 * _e907));
                            } else {
                                let _e911 = light_2;
                                if (_e911 > 0f) {
                                    let _e913 = light_2;
                                    let _e914 = whole;
                                    whole = (_e914 + _e913);
                                    let _e916 = light_2;
                                    let _e917 = i_6;
                                    param_137 = _e917;
                                    let _e919 = settings_1[1u];
                                    param_138 = _e919;
                                    let _e921 = intensity_1[3u];
                                    param_139 = _e921;
                                    let _e922 = source_1;
                                    param_140 = _e922.xyz;
                                    let _e924 = p_15;
                                    param_141 = _e924;
                                    let _e925 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141));
                                    let _e927 = lit_3;
                                    lit_3 = (_e927 + (_e916 * _e925));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e929 = n_4;
                            n_4 = (_e929 + 1i);
                        }
                    }
                    let _e931 = whole;
                    if (_e931 > 0f) {
                        let _e933 = lit_3;
                        let _e934 = whole;
                        let _e936 = total;
                        total = (_e936 * (_e933 / _e934));
                    }
                    let _e938 = intensity_1;
                    let _e941 = settings_1[2u];
                    let _e943 = total;
                    let _e946 = b_5;
                    let _e947 = a_10;
                    let _e950 = sum_2;
                    sum_2 = (_e950 + ((((_e938.xyz * _e941) * _e943) * 0.5f) * (_e946 - _e947)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e952 = m;
                    m = (_e952 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e954 = slice_1;
            slice_1 = (_e954 + 1i);
        }
    }
    let _e959 = unnamed_1.fogData[4i][1u];
    let _e962 = unnamed_1.fogData[2i];
    let _e965 = sum_2;
    return ((_e962.xyz * _e959) * _e965);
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
    var local_45: vec2<f32>;
    var k_5: i32;
    var local_46: vec2<f32>;

    let _e238 = unnamed.rainMap[2i][2u];
    let _e242 = unnamed.rainMap[2i][3u];
    if ((_e238 + _e242) > 0.5f) {
        let _e245 = (*limit_4);
        return vec2<f32>(0f, _e245);
    }
    let _e250 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e250);
    let _e254 = unnamed.weatherData[2i];
    let _e259 = unnamed.weatherData[3i][3u];
    slant_1 = (_e254.xy / vec2(max(_e259, 0.001f)));
    let _e263 = (*limit_4);
    span_4 = vec2<f32>(_e263, 0f);
    i_7 = 0i;
    loop {
        let _e265 = i_7;
        if (_e265 < 8i) {
            let _e267 = i_7;
            let _e268 = count_4;
            if (_e267 >= _e268) {
                break;
            }
            let _e270 = i_7;
            let _e275 = unnamed.weatherData[(4i + (2i * _e270))];
            lo_2 = _e275.xyz;
            let _e277 = i_7;
            let _e282 = unnamed.weatherData[(5i + (2i * _e277))];
            hi_2 = _e282.xyz;
            let _e285 = lo_2[1u];
            let _e287 = (*eye_7)[1u];
            h_4 = (_e285 - _e287);
            let _e289 = h_4;
            edge_3 = (0.081f + (0.03f * _e289));
            let _e293 = (*ray_12)[1u];
            wider = (-0.03f * _e293);
            let _e295 = (*eye_7);
            let _e297 = slant_1;
            let _e298 = h_4;
            q_7 = (_e295.xz - (_e297 * _e298));
            let _e301 = (*ray_12);
            let _e303 = slant_1;
            let _e305 = (*ray_12)[1u];
            turn = (_e301.xz + (_e303 * _e305));
            let _e308 = q_7;
            let _e309 = lo_2;
            let _e311 = (_e308 - _e309.xz);
            let _e312 = hi_2;
            let _e314 = q_7;
            let _e315 = (_e312.xz - _e314);
            let _e321 = edge_3;
            at_9 = (vec4<f32>(_e311.x, _e311.y, _e315.x, _e315.y) + vec4(_e321));
            let _e324 = turn;
            let _e325 = turn;
            let _e326 = -(_e325);
            let _e332 = wider;
            by = (vec4<f32>(_e324.x, _e324.y, _e326.x, _e326.y) + vec4(_e332));
            let _e335 = (*limit_4);
            part_3 = vec2<f32>(0f, _e335);
            let _e338 = (*ray_12)[1u];
            if (abs(_e338) > 0.000001f) {
                let _e342 = (*ray_12)[1u];
                if (_e342 > 0f) {
                    let _e344 = (*limit_4);
                    let _e345 = h_4;
                    let _e347 = (*ray_12)[1u];
                    local_45 = vec2<f32>(0f, min(_e344, (_e345 / _e347)));
                } else {
                    let _e351 = h_4;
                    let _e353 = (*ray_12)[1u];
                    let _e356 = (*limit_4);
                    local_45 = vec2<f32>(max(0f, (_e351 / _e353)), _e356);
                }
                let _e358 = local_45;
                part_3 = _e358;
            } else {
                let _e359 = h_4;
                if (_e359 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e361 = k_5;
                if (_e361 < 4i) {
                    let _e363 = k_5;
                    let _e365 = by[_e363];
                    if (abs(_e365) > 0.000001f) {
                        let _e368 = k_5;
                        let _e370 = by[_e368];
                        if (_e370 > 0f) {
                            let _e373 = part_3[0u];
                            let _e374 = k_5;
                            let _e376 = at_9[_e374];
                            let _e378 = k_5;
                            let _e380 = by[_e378];
                            let _e384 = part_3[1u];
                            local_46 = vec2<f32>(max(_e373, (-(_e376) / _e380)), _e384);
                        } else {
                            let _e387 = part_3[0u];
                            let _e389 = part_3[1u];
                            let _e390 = k_5;
                            let _e392 = at_9[_e390];
                            let _e394 = k_5;
                            let _e396 = by[_e394];
                            local_46 = vec2<f32>(_e387, min(_e389, (-(_e392) / _e396)));
                        }
                        let _e400 = local_46;
                        part_3 = _e400;
                    } else {
                        let _e401 = k_5;
                        let _e403 = at_9[_e401];
                        if (_e403 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e406 = k_5;
                    k_5 = (_e406 + 1i);
                }
            }
            let _e409 = part_3[1u];
            let _e411 = part_3[0u];
            if (_e409 > _e411) {
                let _e414 = span_4[0u];
                let _e416 = part_3[0u];
                let _e419 = span_4[1u];
                let _e421 = part_3[1u];
                span_4 = vec2<f32>(min(_e414, _e416), max(_e419, _e421));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e424 = i_7;
            i_7 = (_e424 + 1i);
        }
    }
    let _e426 = span_4;
    return _e426;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, offset_2: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_5: f32;
    var steps_1: i32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_47: f32;
    var param_142: f32;
    var param_143: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_48: vec2<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: f32;
    var haze: f32;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: f32;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: f32;
    var param_153: f32;
    var param_154: vec2<i32>;
    var param_155: f32;
    var param_156: f32;
    var param_157: vec2<f32>;
    var param_158: vec4<f32>;
    var param_159: vec4<f32>;
    var span_5: vec2<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: f32;
    var param_163: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_49: f32;
    var enter_1: f32;
    var local_50: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_5: f32;
    var dt_1: f32;
    var within: bool;
    var local_51: f32;
    var p_16: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_52: f32;
    var param_164: vec3<f32>;
    var param_165: i32;
    var local_53: f32;
    var param_166: vec3<f32>;
    var param_167: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_4: i32;
    var density_3: f32;
    var param_168: i32;
    var param_169: vec3<f32>;
    var param_170: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_54: f32;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec4<f32>;
    var param_176: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: vec2<i32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: f32;
    var param_185: f32;
    var param_186: vec2<i32>;
    var param_187: f32;
    var param_188: f32;
    var param_189: vec2<f32>;
    var param_190: vec4<f32>;
    var param_191: vec4<f32>;
    var phi_4335_: bool;
    var phi_4367_: bool;
    var phi_4385_: bool;
    var phi_4397_: bool;
    var phi_4429_: bool;
    var phi_4684_: bool;
    var phi_4845_: bool;

    let _e327 = unnamed_1.fogData[0i][3u];
    time_3 = _e327;
    let _e331 = unnamed_1.fogData[3i][2u];
    g_5 = _e331;
    let _e335 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e335), 1i);
    let _e341 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e341);
    let _e346 = unnamed_1.fogData[6i][1u];
    let _e347 = (_e346 > 0f);
    phi_4335_ = _e347;
    if _e347 {
        let _e351 = unnamed_1.fogData[7i][3u];
        phi_4335_ = (_e351 > 0f);
    }
    let _e354 = phi_4335_;
    clouds_2 = _e354;
    let _e355 = (*l_4);
    let _e356 = (*l_4);
    if (dot(_e355, _e356) > 0f) {
        let _e362 = unnamed_1.fogData[4i][0u];
        local_47 = _e362;
    } else {
        local_47 = 0f;
    }
    let _e363 = local_47;
    let _e365 = (*ray_13);
    let _e366 = (*l_4);
    let _e368 = g_5;
    param_142 = _e368;
    param_143 = dot(_e365, _e366);
    let _e369 = phase_u0028_f1_u003b_f1_u003b((&param_142), (&param_143));
    sunPhase = ((3.1415927f * _e363) * _e369);
    let _e371 = sunPhase;
    let _e372 = (_e371 > 0f);
    phi_4367_ = _e372;
    if _e372 {
        let _e375 = unnamed_1.fogData[48i];
        phi_4367_ = any((_e375.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e380 = phi_4367_;
    sunlit = _e380;
    let _e384 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e384);
    let _e389 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e389);
    let _e394 = unnamed_1.fogData[4i][1u];
    let _e395 = (_e394 > 0f);
    phi_4385_ = _e395;
    if _e395 {
        let _e399 = unnamed.localLights[0i][0u];
        phi_4385_ = (_e399 > 0.5f);
    }
    let _e402 = phi_4385_;
    lamps = _e402;
    let _e403 = lamps;
    phi_4397_ = _e403;
    if _e403 {
        let _e407 = unnamed_1.fogData[2i][3u];
        let _e408 = rainHaze_1;
        let _e410 = snowHaze_1;
        phi_4397_ = (((_e407 + _e408) + _e410) > 0f);
    }
    let _e414 = phi_4397_;
    halos = _e414;
    let _e415 = rainHaze_1;
    let _e416 = snowHaze_1;
    if ((_e415 + _e416) > 0f) {
        let _e419 = (*eye_8);
        param_144 = _e419;
        let _e420 = (*ray_13);
        param_145 = _e420;
        let _e421 = (*limit_5);
        param_146 = _e421;
        let _e422 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_144), (&param_145), (&param_146));
        local_48 = _e422;
    } else {
        let _e423 = (*limit_5);
        local_48 = vec2<f32>(_e423, 0f);
    }
    let _e425 = local_48;
    cover_3 = _e425;
    let _e426 = sunlit;
    let _e428 = volumes_1;
    let _e430 = (!(_e426) && (_e428 == 0i));
    phi_4429_ = _e430;
    if _e430 {
        let _e432 = cover_3[1u];
        let _e434 = cover_3[0u];
        phi_4429_ = (_e432 <= _e434);
    }
    let _e437 = phi_4429_;
    if _e437 {
        let _e438 = rainHaze_1;
        let _e439 = snowHaze_1;
        haze = (_e438 + _e439);
        let _e441 = (*eye_8);
        param_147 = _e441;
        let _e442 = (*ray_13);
        param_148 = _e442;
        let _e443 = (*limit_5);
        param_149 = _e443;
        let _e444 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_147), (&param_148), (&param_149));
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
            param_150 = _e472;
            let _e473 = (*ray_13);
            param_151 = _e473;
            let _e474 = (*limit_5);
            param_152 = _e474;
            let _e475 = (*offset_2);
            param_153 = _e475;
            let _e476 = (*tile_4);
            param_154 = _e476;
            let _e477 = rainHaze_1;
            param_155 = _e477;
            let _e478 = snowHaze_1;
            param_156 = _e478;
            let _e479 = cover_3;
            param_157 = _e479;
            param_158 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e464 * _e465));
            param_159 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e468 * _e469));
            let _e480 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155), (&param_156), (&param_157), (&param_158), (&param_159));
            let _e481 = (*scattered);
            (*scattered) = (_e481 + _e480);
        }
        return;
    }
    let _e483 = (*eye_8);
    param_160 = _e483;
    let _e484 = (*ray_13);
    param_161 = _e484;
    let _e485 = (*limit_5);
    param_162 = _e485;
    let _e486 = volumes_1;
    param_163 = _e486;
    let _e487 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_160), (&param_161), (&param_162), (&param_163));
    span_5 = _e487;
    let _e488 = (*limit_5);
    let _e489 = steps_1;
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
        local_49 = (_e515 + (_e516 / _e517));
    } else {
        let _e520 = sparse;
        local_49 = _e520;
    }
    let _e521 = local_49;
    dense = _e521;
    let _e522 = crossed;
    if (_e522 > 0f) {
        let _e525 = span_5[0u];
        let _e526 = sparse;
        local_50 = (_e525 * _e526);
    } else {
        local_50 = 2f;
    }
    let _e528 = local_50;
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
            let _e537 = steps_1;
            if (_e536 >= _e537) {
                break;
            }
            let _e539 = k_6;
            let _e541 = (*offset_2);
            let _e543 = steps_1;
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
                        local_51 = (_e564 + ((_e565 - _e566) / _e568));
                    } else {
                        let _e572 = span_5[1u];
                        let _e573 = share_3;
                        let _e574 = leave;
                        let _e576 = sparse;
                        local_51 = (_e572 + ((_e573 - _e574) / _e576));
                    }
                    let _e579 = local_51;
                    t_5 = _e579;
                }
                let _e580 = steps_1;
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
            phi_4684_ = _e617;
            if !(_e617) {
                let _e619 = t_5;
                let _e621 = cover_3[1u];
                phi_4684_ = (_e619 > _e621);
            }
            let _e624 = phi_4684_;
            open_1 = _e624;
            let _e625 = rainHaze_1;
            if (_e625 > 0f) {
                let _e627 = open_1;
                if _e627 {
                    let _e628 = rainHaze_1;
                    local_52 = _e628;
                } else {
                    let _e629 = rainHaze_1;
                    let _e630 = p_16;
                    param_164 = _e630;
                    param_165 = 0i;
                    let _e631 = airCover_u0028_vf3_u003b_i1_u003b((&param_164), (&param_165));
                    local_52 = (_e629 * (1f - _e631));
                }
                let _e634 = local_52;
                let _e635 = fog_1;
                fog_1 = (_e635 + _e634);
            }
            let _e637 = snowHaze_1;
            if (_e637 > 0f) {
                let _e639 = open_1;
                if _e639 {
                    let _e640 = snowHaze_1;
                    local_53 = _e640;
                } else {
                    let _e641 = snowHaze_1;
                    let _e642 = p_16;
                    param_166 = _e642;
                    param_167 = 1i;
                    let _e643 = airCover_u0028_vf3_u003b_i1_u003b((&param_166), (&param_167));
                    local_53 = (_e641 * (1f - _e643));
                }
                let _e646 = local_53;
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
                    param_168 = _e655;
                    let _e656 = p_16;
                    param_169 = _e656;
                    let _e657 = time_3;
                    param_170 = _e657;
                    let _e658 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_168), (&param_169), (&param_170));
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
                param_171 = _e682;
                let _e683 = sunShadow_u0028_vf3_u003b((&param_171));
                local_54 = _e683;
            } else {
                local_54 = 0f;
            }
            let _e684 = local_54;
            sun_2 = _e684;
            let _e685 = sun_2;
            if (_e685 > 0f) {
                let _e687 = p_16;
                param_172 = _e687;
                let _e688 = smokeSun_u0028_vf3_u003b((&param_172));
                let _e689 = sun_2;
                sun_2 = (_e689 * _e688);
            }
            let _e691 = clouds_2;
            let _e692 = sun_2;
            if (_e691 && (_e692 > 0f)) {
                let _e695 = p_16;
                param_173 = _e695;
                let _e696 = (*l_4);
                param_174 = _e696;
                let _e698 = unnamed.cloudLayer;
                param_175 = _e698;
                let _e700 = unnamed.cloudMap;
                param_176 = _e700;
                let _e701 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_173), (&param_174), (&param_175), (&param_176));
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
            phi_4845_ = _e727;
            if _e727 {
                let _e728 = smoke;
                phi_4845_ = any((_e728 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e732 = phi_4845_;
            if _e732 {
                let _e733 = smoke;
                let _e737 = unnamed_1.fogData[4i][1u];
                let _e739 = p_16;
                param_177 = _e739;
                let _e740 = t_5;
                param_178 = _e740;
                let _e741 = (*tile_4);
                param_179 = _e741;
                let _e742 = (*ray_13);
                param_180 = _e742;
                let _e743 = g_5;
                param_181 = _e743;
                let _e744 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_177), (&param_178), (&param_179), (&param_180), (&param_181));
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
        param_182 = _e798;
        let _e799 = (*ray_13);
        param_183 = _e799;
        let _e800 = (*limit_5);
        param_184 = _e800;
        let _e801 = (*offset_2);
        param_185 = _e801;
        let _e802 = (*tile_4);
        param_186 = _e802;
        let _e803 = rainHaze_1;
        param_187 = _e803;
        let _e804 = snowHaze_1;
        param_188 = _e804;
        let _e805 = cover_3;
        param_189 = _e805;
        let _e806 = early_1;
        param_190 = _e806;
        let _e807 = late_1;
        param_191 = _e807;
        let _e808 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_182), (&param_183), (&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
        let _e809 = (*scattered);
        (*scattered) = (_e809 + _e808);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_5: i32;
    var a_11: vec2<f32>;
    var param_192: i32;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var b_6: vec2<f32>;
    var param_196: i32;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var phi_5088_: bool;
    var phi_5105_: bool;

    let _e234 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e234);
    v_5 = 0i;
    loop {
        let _e236 = v_5;
        if (_e236 < 8i) {
            let _e238 = v_5;
            let _e239 = volumes_2;
            if (_e238 >= _e239) {
                break;
            }
            let _e241 = v_5;
            let _e248 = unnamed_1.fogData[((8i + (5i * _e241)) + 4i)][0u];
            if (_e248 <= 0f) {
                continue;
            }
            let _e250 = v_5;
            param_192 = _e250;
            let _e251 = (*eye_9);
            param_193 = _e251;
            let _e252 = (*ray_14);
            param_194 = _e252;
            let _e253 = (*limit_6);
            param_195 = _e253;
            let _e254 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_192), (&param_193), (&param_194), (&param_195));
            a_11 = _e254;
            let _e255 = v_5;
            param_196 = _e255;
            let _e256 = (*eye_9);
            param_197 = _e256;
            let _e257 = (*other);
            param_198 = _e257.xyz;
            let _e260 = (*other)[3u];
            param_199 = _e260;
            let _e261 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_196), (&param_197), (&param_198), (&param_199));
            b_6 = _e261;
            let _e263 = a_11[1u];
            let _e265 = a_11[0u];
            let _e266 = (_e263 <= _e265);
            phi_5088_ = _e266;
            if _e266 {
                let _e268 = b_6[1u];
                let _e270 = b_6[0u];
                phi_5088_ = (_e268 <= _e270);
            }
            let _e273 = phi_5088_;
            if _e273 {
                continue;
            }
            let _e275 = a_11[1u];
            let _e277 = a_11[0u];
            let _e278 = (_e275 <= _e277);
            phi_5105_ = _e278;
            if !(_e278) {
                let _e281 = b_6[1u];
                let _e283 = b_6[0u];
                phi_5105_ = (_e281 <= _e283);
            }
            let _e286 = phi_5105_;
            if _e286 {
                return false;
            }
            let _e288 = a_11[0u];
            let _e290 = b_6[0u];
            let _e294 = a_11[1u];
            let _e296 = b_6[1u];
            let _e300 = v_5;
            let _e307 = unnamed_1.fogData[((8i + (5i * _e300)) + 1i)][3u];
            if ((max(abs((_e288 - _e290)), abs((_e294 - _e296))) * _e307) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e310 = v_5;
            v_5 = (_e310 + 1i);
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
    var param_200: i32;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: f32;
    var sphere_1: vec4<f32>;
    var local_55: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_5290_: bool;

    let _e236 = (*eye_10)[1u];
    let _e238 = (*ray_15)[1u];
    let _e239 = (*near_1);
    let _e243 = (*eye_10)[1u];
    let _e245 = (*ray_15)[1u];
    let _e246 = (*far_2);
    low_3 = min((_e236 + (_e238 * _e239)), (_e243 + (_e245 * _e246)));
    let _e253 = unnamed_1.fogData[2i][3u];
    let _e257 = unnamed_1.fogData[3i][1u];
    let _e259 = low_3;
    let _e263 = unnamed_1.fogData[3i][0u];
    let _e272 = unnamed.weatherData[0i][3u];
    let _e278 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e253 * exp((-(_e257) * max((_e259 - _e263), 0f)))) + (0.012f * _e272)) + (0.03f * _e278));
    let _e284 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e284);
    v_6 = 0i;
    loop {
        let _e286 = v_6;
        if (_e286 < 8i) {
            let _e288 = v_6;
            let _e289 = volumes_3;
            if (_e288 >= _e289) {
                break;
            }
            let _e291 = v_6;
            let _e298 = unnamed_1.fogData[((8i + (5i * _e291)) + 4i)][0u];
            if (_e298 > 0f) {
                let _e300 = v_6;
                param_200 = _e300;
                let _e301 = (*eye_10);
                param_201 = _e301;
                let _e302 = (*ray_15);
                param_202 = _e302;
                let _e303 = (*far_2);
                param_203 = _e303;
                let _e304 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_200), (&param_201), (&param_202), (&param_203));
                part_4 = _e304;
                let _e306 = part_4[1u];
                let _e308 = part_4[0u];
                let _e309 = (*near_1);
                if (_e306 > max(_e308, _e309)) {
                    let _e312 = v_6;
                    let _e319 = unnamed_1.fogData[((8i + (5i * _e312)) + 1i)][3u];
                    let _e321 = sum_3;
                    sum_3 = (_e321 + (1.7f * _e319));
                }
                continue;
            }
            let _e323 = v_6;
            let _e329 = unnamed_1.fogData[((8i + (5i * _e323)) + 0i)];
            sphere_1 = _e329;
            let _e330 = sphere_1;
            let _e332 = (*eye_10);
            local_55 = (_e330.xyz - _e332);
            let _e334 = local_55;
            let _e335 = (*ray_15);
            middle_1 = dot(_e334, _e335);
            let _e338 = sphere_1[3u];
            let _e340 = sphere_1[3u];
            r2_3 = (_e338 * _e340);
            let _e342 = r2_3;
            let _e343 = local_55;
            let _e344 = local_55;
            let _e346 = middle_1;
            let _e347 = middle_1;
            inside_5 = (_e342 - (dot(_e343, _e344) - (_e346 * _e347)));
            let _e351 = inside_5;
            if (_e351 <= 0f) {
                continue;
            }
            let _e353 = inside_5;
            reach_2 = sqrt(_e353);
            let _e355 = inside_5;
            let _e356 = r2_3;
            depth_4 = (_e355 / _e356);
            let _e358 = middle_1;
            let _e359 = reach_2;
            let _e361 = (*far_2);
            let _e362 = ((_e358 - _e359) < _e361);
            phi_5290_ = _e362;
            if _e362 {
                let _e363 = middle_1;
                let _e364 = reach_2;
                let _e366 = (*near_1);
                phi_5290_ = ((_e363 + _e364) > _e366);
            }
            let _e369 = phi_5290_;
            if _e369 {
                let _e370 = depth_4;
                let _e372 = depth_4;
                let _e374 = v_6;
                let _e381 = unnamed_1.fogData[((8i + (5i * _e374)) + 1i)][3u];
                let _e383 = sum_3;
                sum_3 = (_e383 + (((1.7f * _e370) * _e372) * _e381));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e385 = v_6;
            v_6 = (_e385 + 1i);
        }
    }
    let _e387 = sum_3;
    return _e387;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_3: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e218 = (*position_1);
    let _e219 = (*size_3);
    ndc = (((_e218 / vec2<f32>(_e219)) * 2f) - vec2(1f));
    let _e226 = ndc[1u];
    ndc[1u] = -(_e226);
    let _e229 = ndc;
    return _e229;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_10: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_204: vec2<f32>;
    var param_205: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_56: vec4<f32>;

    let _e224 = (*at_10);
    texel_5 = (vec2(2i) * _e224);
    let _e229 = unnamed_1.fogMatrices[0i];
    let _e230 = texel_5;
    param_204 = (vec2<f32>(_e230) + vec2(1f));
    let _e234 = (*size_4);
    param_205 = _e234;
    let _e235 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_204), (&param_205));
    let _e236 = texel_5;
    let _e237 = textureLoad(sceneDepthTexture, _e236, 0i);
    hit = (_e229 * vec4<f32>(_e235.x, _e235.y, _e237.x, 1f));
    let _e243 = hit;
    let _e246 = hit[3u];
    let _e251 = unnamed_1.fogData[0i];
    path = ((_e243.xyz / vec3(_e246)) - _e251.xyz);
    let _e254 = path;
    dist_1 = length(_e254);
    let _e256 = dist_1;
    let _e258 = dist_1;
    if ((_e256 > 0.00001f) && (_e258 < 1000000000000000000000000000000f)) {
        let _e261 = path;
        let _e262 = dist_1;
        let _e264 = (_e261 / vec3(_e262));
        let _e265 = dist_1;
        let _e269 = unnamed_1.fogData[3i][3u];
        local_56 = vec4<f32>(_e264.x, _e264.y, _e264.z, min(_e265, _e269));
    } else {
        local_56 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e275 = local_56;
    return _e275;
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
    var param_206: vec2<i32>;
    var param_207: vec2<i32>;
    var b_7: vec4<f32>;
    var param_208: vec2<i32>;
    var param_209: vec2<i32>;
    var c_7: vec4<f32>;
    var param_210: vec2<i32>;
    var param_211: vec2<i32>;
    var d_3: vec4<f32>;
    var param_212: vec2<i32>;
    var param_213: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_3: f32;
    var density_4: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: f32;
    var param_217: f32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: vec4<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: f32;
    var param_225: vec4<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: f32;
    var param_229: vec4<f32>;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: vec4<f32>;
    var sum_4: f32;
    var phi_5467_: bool;

    let _e265 = (*size_5);
    last_1 = ((_e265 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e271 = (*texel_6);
    first_6 = ((_e271 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e277 = (*texel_6);
    f_6 = (vec2(0.75f) - (vec2<f32>((_e277 & vec2(1i))) * 0.5f));
    let _e285 = f_6[0u];
    let _e288 = f_6[1u];
    let _e292 = f_6[0u];
    let _e294 = f_6[1u];
    let _e298 = f_6[0u];
    let _e301 = f_6[1u];
    let _e304 = f_6[0u];
    let _e306 = f_6[1u];
    weights = vec4<f32>(((1f - _e285) * (1f - _e288)), (_e292 * (1f - _e294)), ((1f - _e298) * _e301), (_e304 * _e306));
    let _e309 = first_6;
    let _e312 = last_1;
    across_1 = min((_e309 + vec2(1i)), _e312);
    let _e314 = first_6;
    first_6 = max(_e314, vec2<i32>(0i, 0i));
    let _e317 = across_1[0u];
    let _e319 = first_6[1u];
    right = vec2<i32>(_e317, _e319);
    let _e322 = first_6[0u];
    let _e324 = across_1[1u];
    below_1 = vec2<i32>(_e322, _e324);
    let _e326 = first_6;
    param_206 = _e326;
    let _e327 = (*size_5);
    param_207 = _e327;
    let _e328 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_206), (&param_207));
    a_12 = _e328;
    let _e329 = right;
    param_208 = _e329;
    let _e330 = (*size_5);
    param_209 = _e330;
    let _e331 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_208), (&param_209));
    b_7 = _e331;
    let _e332 = below_1;
    param_210 = _e332;
    let _e333 = (*size_5);
    param_211 = _e333;
    let _e334 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_210), (&param_211));
    c_7 = _e334;
    let _e335 = across_1;
    param_212 = _e335;
    let _e336 = (*size_5);
    param_213 = _e336;
    let _e337 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_212), (&param_213));
    d_3 = _e337;
    let _e339 = a_12[3u];
    let _e341 = b_7[3u];
    let _e343 = c_7[3u];
    let _e345 = d_3[3u];
    ends = vec4<f32>(_e339, _e341, _e343, _e345);
    let _e347 = (*limit_7);
    let _e349 = ends[0u];
    let _e351 = ends[1u];
    let _e354 = ends[2u];
    let _e356 = ends[3u];
    near_2 = min(_e347, min(min(_e349, _e351), min(_e354, _e356)));
    let _e360 = (*limit_7);
    let _e362 = ends[0u];
    let _e364 = ends[1u];
    let _e367 = ends[2u];
    let _e369 = ends[3u];
    far_3 = max(_e360, max(max(_e362, _e364), max(_e367, _e369)));
    let _e373 = (*eye_11);
    param_214 = _e373;
    let _e374 = (*ray_16);
    param_215 = _e374;
    let _e375 = near_2;
    param_216 = _e375;
    let _e376 = far_3;
    param_217 = _e376;
    let _e377 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_214), (&param_215), (&param_216), (&param_217));
    density_4 = _e377;
    let _e378 = far_3;
    let _e379 = near_2;
    let _e381 = density_4;
    let _e383 = (((_e378 - _e379) * _e381) > 0.25f);
    phi_5467_ = _e383;
    if !(_e383) {
        let _e385 = weights;
        let _e386 = ends;
        let _e388 = (*limit_7);
        let _e391 = density_4;
        phi_5467_ = ((abs((dot(_e385, _e386) - _e388)) * _e391) > 0.02f);
    }
    let _e395 = phi_5467_;
    if _e395 {
        let _e396 = ends;
        let _e397 = (*limit_7);
        let _e401 = density_4;
        let _e405 = weights;
        weights = (_e405 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e396 - vec4(_e397))) * _e401) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e410 = unnamed_1.fogData[5i][3u];
    if (_e410 > 0f) {
        let _e412 = (*eye_11);
        param_218 = _e412;
        let _e413 = (*ray_16);
        param_219 = _e413;
        let _e414 = (*limit_7);
        param_220 = _e414;
        let _e415 = a_12;
        param_221 = _e415;
        let _e416 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_218), (&param_219), (&param_220), (&param_221));
        let _e418 = (*eye_11);
        param_222 = _e418;
        let _e419 = (*ray_16);
        param_223 = _e419;
        let _e420 = (*limit_7);
        param_224 = _e420;
        let _e421 = b_7;
        param_225 = _e421;
        let _e422 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_222), (&param_223), (&param_224), (&param_225));
        let _e424 = (*eye_11);
        param_226 = _e424;
        let _e425 = (*ray_16);
        param_227 = _e425;
        let _e426 = (*limit_7);
        param_228 = _e426;
        let _e427 = c_7;
        param_229 = _e427;
        let _e428 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_226), (&param_227), (&param_228), (&param_229));
        let _e430 = (*eye_11);
        param_230 = _e430;
        let _e431 = (*ray_16);
        param_231 = _e431;
        let _e432 = (*limit_7);
        param_232 = _e432;
        let _e433 = d_3;
        param_233 = _e433;
        let _e434 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_230), (&param_231), (&param_232), (&param_233));
        let _e437 = weights;
        weights = (_e437 * vec4<f32>(select(0f, 1f, _e416), select(0f, 1f, _e422), select(0f, 1f, _e428), select(0f, 1f, _e434)));
    }
    let _e439 = weights;
    sum_4 = dot(_e439, vec4<f32>(1f, 1f, 1f, 1f));
    let _e441 = sum_4;
    if (_e441 <= 0f) {
        return false;
    }
    let _e444 = weights[0u];
    let _e445 = first_6;
    let _e446 = textureLoad(marchedTexture, _e445, 0i);
    let _e449 = weights[1u];
    let _e450 = right;
    let _e451 = textureLoad(marchedTexture, _e450, 0i);
    let _e455 = weights[2u];
    let _e456 = below_1;
    let _e457 = textureLoad(marchedTexture, _e456, 0i);
    let _e461 = weights[3u];
    let _e462 = across_1;
    let _e463 = textureLoad(marchedTexture, _e462, 0i);
    let _e466 = sum_4;
    (*fog_2) = (((((_e446 * _e444) + (_e451 * _e449)) + (_e457 * _e455)) + (_e463 * _e461)) / vec4(_e466));
    return true;
}

fn dither_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> f32 {
    let _e216 = (*p_17);
    return fract((52.982918f * fract(dot(_e216, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_57: vec3<f32>;

    let _e219 = (*v_7);
    let _e220 = (*v_7);
    length2_ = dot(_e219, _e220);
    let _e222 = length2_;
    if (_e222 > 0.00000000000000000001f) {
        let _e224 = (*v_7);
        let _e225 = length2_;
        local_57 = (_e224 * inverseSqrt(_e225));
    } else {
        let _e228 = (*fallback);
        local_57 = _e228;
    }
    let _e229 = local_57;
    return _e229;
}

fn main_1() {
    var size_6: vec2<i32>;
    var texel_7: vec2<i32>;
    var local_58: vec2<i32>;
    var position_2: vec2<f32>;
    var local_59: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_234: vec2<f32>;
    var param_235: vec2<i32>;
    var d_4: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_12: vec3<f32>;
    var l_5: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var sunScale: f32;
    var local_60: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_17: vec3<f32>;
    var time_4: f32;
    var limit_8: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_61: i32;
    var offset_3: f32;
    var param_238: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_239: vec2<i32>;
    var param_240: vec2<i32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: f32;
    var param_244: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: f32;
    var param_249: f32;
    var param_250: vec2<i32>;
    var param_251: vec3<f32>;
    var param_252: f32;
    var clearing_1: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var cloud: vec4<f32>;
    var param_255: vec2<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec2<f32>;
    var param_259: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: f32;
    var param_263: f32;
    var param_264: vec3<f32>;
    var param_265: vec2<i32>;
    var param_266: bool;
    var param_267: f32;
    var param_268: f32;
    var param_269: f32;
    var param_270: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_62: vec3<f32>;
    var param_271: vec3<f32>;
    var added: vec3<f32>;
    var param_272: vec3<f32>;
    var veil: f32;
    var phi_5842_: bool;
    var phi_5927_: bool;
    var phi_5948_: bool;
    var phi_6042_: bool;
    var phi_6043_: bool;

    let _e295 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<i32>(_e295);
    let _e300 = unnamed_1.fogData[52i][3u];
    if (i32(_e300) == 1i) {
        let _e303 = gl_FragCoord_1;
        local_58 = (vec2(2i) * vec2<i32>(_e303.xy));
    } else {
        let _e308 = gl_FragCoord_1;
        local_58 = vec2<i32>(_e308.xy);
    }
    let _e311 = local_58;
    let _e312 = size_6;
    texel_7 = min(_e311, (_e312 - vec2(1i)));
    let _e319 = unnamed_1.fogData[52i][3u];
    if (i32(_e319) == 1i) {
        let _e322 = texel_7;
        local_59 = (vec2<f32>(_e322) + vec2(1f));
    } else {
        let _e326 = gl_FragCoord_1;
        local_59 = _e326.xy;
    }
    let _e328 = local_59;
    position_2 = _e328;
    let _e329 = position_2;
    param_234 = _e329;
    let _e330 = size_6;
    param_235 = _e330;
    let _e331 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_234), (&param_235));
    ndc_1 = _e331;
    let _e332 = texel_7;
    let _e333 = textureLoad(sceneDepthTexture, _e332, 0i);
    d_4 = _e333.x;
    let _e335 = d_4;
    sky_1 = (_e335 <= 0f);
    let _e339 = unnamed_1.fogMatrices[0i];
    let _e340 = ndc_1;
    let _e341 = d_4;
    hit_1 = (_e339 * vec4<f32>(_e340.x, _e340.y, _e341, 1f));
    let _e348 = unnamed_1.fogData[0i];
    eye_12 = _e348.xyz;
    let _e352 = unnamed_1.fogData[1i];
    param_236 = _e352.xyz;
    param_237 = vec3<f32>(0f, 0f, 0f);
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_236), (&param_237));
    l_5 = _e354;
    let _e355 = l_5;
    let _e356 = l_5;
    if (dot(_e355, _e356) > 0f) {
        let _e362 = unnamed_1.fogData[4i][0u];
        local_60 = _e362;
    } else {
        local_60 = 0f;
    }
    let _e363 = local_60;
    sunScale = _e363;
    let _e364 = hit_1;
    let _e367 = hit_1[3u];
    let _e370 = eye_12;
    path_1 = ((_e364.xyz / vec3(_e367)) - _e370);
    let _e372 = path_1;
    dist_2 = length(_e372);
    let _e374 = dist_2;
    let _e376 = !((_e374 > 0.00001f));
    phi_5842_ = _e376;
    if !(_e376) {
        let _e378 = dist_2;
        phi_5842_ = !((_e378 < 1000000000000000000000000000000f));
    }
    let _e382 = phi_5842_;
    if _e382 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e383 = path_1;
    let _e384 = dist_2;
    ray_17 = (_e383 / vec3(_e384));
    let _e390 = unnamed_1.fogData[0i][3u];
    time_4 = _e390;
    let _e391 = dist_2;
    let _e395 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e391, _e395);
    let _e400 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e400), 1i);
    let _e403 = gl_FragCoord_1;
    rows_1 = _e403.xy;
    let _e408 = unnamed_1.fogData[52i][3u];
    if (i32(_e408) == 1i) {
        let _e412 = size_6[1u];
        local_61 = ((_e412 + 1i) / 2i);
    } else {
        let _e416 = size_6[1u];
        local_61 = _e416;
    }
    let _e417 = local_61;
    let _e420 = rows_1[1u];
    rows_1[1u] = (f32(_e417) - _e420);
    let _e423 = rows_1;
    param_238 = _e423;
    let _e424 = dither_u0028_vf2_u003b((&param_238));
    let _e428 = unnamed_1.fogData[52i][3u];
    offset_3 = fract((_e424 + fract(_e428)));
    let _e434 = unnamed.localLights[1i];
    grid_2 = _e434;
    let _e435 = ndc_1;
    let _e439 = grid_2;
    let _e443 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e435 * 0.5f) + vec2(0.5f)) * _e439.xy)), vec2<f32>(0f, 0f), max((_e443.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e453 = unnamed_1.fogData[6i][1u];
    let _e454 = (_e453 > 0f);
    phi_5927_ = _e454;
    if _e454 {
        let _e458 = unnamed_1.fogData[7i][3u];
        phi_5927_ = (_e458 > 0f);
    }
    let _e461 = phi_5927_;
    clouds_3 = _e461;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e465 = unnamed_1.fogData[52i][3u];
    let _e467 = (i32(_e465) == 2i);
    phi_5948_ = _e467;
    if _e467 {
        let _e468 = texel_7;
        param_239 = _e468;
        let _e469 = size_6;
        param_240 = _e469;
        let _e470 = eye_12;
        param_241 = _e470;
        let _e471 = ray_17;
        param_242 = _e471;
        let _e472 = limit_8;
        param_243 = _e472;
        let _e473 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
        let _e474 = param_244;
        blended = _e474;
        phi_5948_ = _e473;
    }
    let _e476 = phi_5948_;
    if _e476 {
        let _e477 = blended;
        scattered_1 = _e477.xyz;
        let _e480 = blended[3u];
        transmittance_1 = _e480;
    } else {
        let _e481 = eye_12;
        param_245 = _e481;
        let _e482 = ray_17;
        param_246 = _e482;
        let _e483 = l_5;
        param_247 = _e483;
        let _e484 = limit_8;
        param_248 = _e484;
        let _e485 = offset_3;
        param_249 = _e485;
        let _e486 = tile_5;
        param_250 = _e486;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251), (&param_252));
        let _e487 = param_251;
        scattered_1 = _e487;
        let _e488 = param_252;
        transmittance_1 = _e488;
    }
    let _e492 = unnamed_1.fogData[52i][3u];
    if (i32(_e492) == 1i) {
        let _e495 = scattered_1;
        let _e498 = clamp(_e495, vec3(0f), vec3(65504f));
        let _e499 = transmittance_1;
        pixel = vec4<f32>(_e498.x, _e498.y, _e498.z, _e499);
        return;
    }
    let _e504 = transmittance_1;
    clearing_1 = _e504;
    let _e508 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e508 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e510 = layer_5;
    if _e510 {
        let _e511 = eye_12;
        param_253 = _e511;
        let _e512 = ray_17;
        param_254 = _e512;
        let _e513 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
        span_6 = _e513;
        let _e514 = sky_1;
        if !(_e514) {
            let _e517 = span_6[1u];
            let _e518 = dist_2;
            span_6[1u] = min(_e517, _e518);
        }
        let _e522 = span_6[1u];
        let _e524 = span_6[0u];
        if (_e522 > _e524) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e529 = unnamed_1.fogData[49i][3u];
            let _e530 = (_e529 > 0.5f);
            phi_6043_ = _e530;
            if _e530 {
                let _e531 = sky_1;
                phi_6042_ = _e531;
                if !(_e531) {
                    let _e533 = dist_2;
                    let _e535 = span_6[1u];
                    phi_6042_ = (_e533 > _e535);
                }
                let _e538 = phi_6042_;
                phi_6043_ = _e538;
            }
            let _e540 = phi_6043_;
            if _e540 {
                let _e541 = gl_FragCoord_1;
                let _e543 = size_6;
                param_255 = (_e541.xy / vec2<f32>(_e543));
                let _e546 = cloudPicture_u0028_vf2_u003b((&param_255));
                cloud = _e546;
            }
            let _e548 = cloud[3u];
            if (_e548 < 0f) {
                let _e550 = eye_12;
                param_256 = _e550;
                let _e551 = ray_17;
                param_257 = _e551;
                let _e552 = span_6;
                param_258 = _e552;
                let _e553 = offset_3;
                param_259 = _e553;
                let _e554 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259));
                cloud = _e554;
            }
            let _e555 = transmittance_1;
            let _e556 = cloud;
            let _e559 = scattered_1;
            scattered_1 = (_e559 + (_e556.xyz * _e555));
            let _e562 = cloud[3u];
            let _e563 = transmittance_1;
            transmittance_1 = (_e563 * _e562);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e568 = unnamed.weatherData[21i][0u];
    let _e572 = unnamed.weatherData[21i][1u];
    if ((_e568 + _e572) > 0f) {
        let _e578 = unnamed_1.fogMatrices[0i][0];
        let _e583 = size_6[0u];
        let _e586 = hit_1[3u];
        let _e588 = dist_2;
        pixelAngle_1 = ((2f * length(_e578.xyz)) / (f32(_e583) * max((abs(_e586) * _e588), 0.00000000000000000001f)));
        let _e593 = eye_12;
        param_260 = _e593;
        let _e594 = ray_17;
        param_261 = _e594;
        let _e595 = dist_2;
        param_262 = _e595;
        let _e596 = time_4;
        param_263 = _e596;
        let _e597 = l_5;
        param_264 = _e597;
        let _e598 = tile_5;
        param_265 = _e598;
        let _e599 = clouds_3;
        param_266 = _e599;
        let _e600 = clearing_1;
        param_267 = _e600;
        let _e601 = limit_8;
        param_268 = _e601;
        let _e602 = pixelAngle_1;
        param_269 = _e602;
        let _e603 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_260), (&param_261), (&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267), (&param_268), (&param_269), (&param_270));
        let _e604 = param_270;
        glow_1 = _e604;
        flakes = _e603;
        let _e605 = scattered_1;
        let _e607 = flakes[3u];
        let _e610 = flakes;
        scattered_1 = ((_e605 * (1f - _e607)) + _e610.xyz);
        let _e614 = flakes[3u];
        let _e616 = transmittance_1;
        transmittance_1 = (_e616 * (1f - _e614));
        let _e621 = unnamed_1.fogData[1i][3u];
        let _e622 = glow_1;
        glow_1 = (_e622 * _e621);
    }
    let _e624 = scattered_1;
    let _e628 = unnamed_1.fogData[1i][3u];
    radiance = (_e624 * _e628);
    let _e633 = unnamed_1.fogData[4i][3u];
    if (_e633 > 0.5f) {
        let _e635 = radiance;
        let _e636 = glow_1;
        let _e640 = clamp((_e635 + _e636), vec3(0f), vec3(65504f));
        let _e641 = transmittance_1;
        pixel = vec4<f32>(_e640.x, _e640.y, _e640.z, _e641);
        return;
    }
    let _e646 = transmittance_1;
    coverage = (1f - _e646);
    let _e648 = coverage;
    if (_e648 > 0.00001f) {
        let _e650 = radiance;
        let _e651 = coverage;
        param_271 = (_e650 / vec3(_e651));
        let _e654 = linearToSrgb_u0028_vf3_u003b((&param_271));
        let _e655 = coverage;
        local_62 = (_e654 * _e655);
    } else {
        local_62 = vec3<f32>(0f, 0f, 0f);
    }
    let _e657 = local_62;
    display = _e657;
    let _e658 = display;
    let _e659 = offset_3;
    let _e662 = coverage;
    display = max((_e658 + vec3((((_e659 - 0.5f) / 255f) * _e662))), vec3(0f));
    let _e668 = glow_1;
    param_272 = _e668;
    let _e669 = linearToSrgb_u0028_vf3_u003b((&param_272));
    added = (_e669 * 0.5f);
    let _e672 = added[0u];
    let _e674 = added[1u];
    let _e676 = added[2u];
    veil = min(_e672, min(_e674, _e676));
    let _e679 = display;
    let _e680 = veil;
    let _e683 = added;
    let _e684 = ((_e679 * (1f - _e680)) + _e683);
    let _e685 = transmittance_1;
    let _e686 = veil;
    pixel = vec4<f32>(_e684.x, _e684.y, _e684.z, (_e685 * (1f - _e686)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
