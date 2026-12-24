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
@group(2) @binding(12)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(13)
var cloudNoiseSampler: sampler;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e217 = (*c);
    (*c) = clamp(_e217, vec3(0f), vec3(1f));
    let _e221 = (*c);
    let _e226 = (*c);
    let _e228 = (*c);
    return select(((pow(_e221, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e226 * 12.92f), (_e228 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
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

    let _e231 = (*layer)[1u];
    let _e232 = (_e231 <= 0f);
    phi_362_ = _e232;
    if !(_e232) {
        let _e235 = (*map)[3u];
        phi_362_ = (_e235 <= 0f);
    }
    let _e238 = phi_362_;
    phi_370_ = _e238;
    if !(_e238) {
        let _e241 = (*l)[1u];
        phi_370_ = (_e241 <= 0.01f);
    }
    let _e244 = phi_370_;
    if _e244 {
        return 1f;
    }
    let _e246 = (*p)[1u];
    let _e248 = (*layer)[0u];
    let _e251 = (*layer)[1u];
    h = max(((_e246 - _e248) / _e251), 0f);
    let _e254 = h;
    if (_e254 >= 1f) {
        return 1f;
    }
    let _e256 = (*p);
    let _e258 = (*l);
    let _e261 = (*layer)[0u];
    let _e263 = (*p)[1u];
    let _e266 = (*l)[1u];
    let _e270 = (*layer);
    let _e274 = (*map)[0u];
    at = ((((_e256.xz + (_e258.xz * ((_e261 - _e263) / _e266))) - _e270.zw) * _e274) - vec2(0.5f));
    let _e278 = at;
    side = abs(((_e278 / vec2(127.5f)) - vec2(1f)));
    let _e285 = side[0u];
    let _e287 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e285, _e287)));
    let _e292 = (*map)[2u];
    light = _e292;
    let _e293 = inside;
    if (_e293 > 0f) {
        let _e295 = at;
        let _e298 = (*map)[1u];
        texel = (vec2<i32>(_e295) + vec2<i32>(i32(_e298), 0i));
        let _e302 = at;
        f = fract(_e302);
        let _e304 = texel;
        let _e305 = textureLoad(localLightDataTexture, _e304, 0i);
        let _e306 = texel;
        let _e308 = textureLoad(localLightDataTexture, (_e306 + vec2<i32>(1i, 0i)), 0i);
        let _e310 = f[0u];
        let _e313 = texel;
        let _e315 = textureLoad(localLightDataTexture, (_e313 + vec2<i32>(0i, 1i)), 0i);
        let _e316 = texel;
        let _e318 = textureLoad(localLightDataTexture, (_e316 + vec2<i32>(1i, 1i)), 0i);
        let _e320 = f[0u];
        let _e324 = f[1u];
        depth = mix(mix(_e305, _e308, vec4(_e310)), mix(_e315, _e318, vec4(_e320)), vec4(_e324));
        let _e327 = h;
        part = i32((4f * _e327));
        let _e330 = light;
        let _e331 = part;
        let _e333 = depth[_e331];
        let _e334 = part;
        if (_e334 < 3i) {
            let _e336 = part;
            let _e339 = depth[(_e336 + 1i)];
            local = _e339;
        } else {
            local = 0f;
        }
        let _e340 = local;
        let _e341 = h;
        let _e347 = inside;
        light = mix(_e330, exp(-(mix(_e333, _e340, fract((4f * _e341))))), _e347);
    }
    let _e349 = light;
    let _e351 = (*map)[3u];
    return mix(1f, _e349, _e351);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_1: f32;
    var local_2: f32;
    var smokeAfter: f32;
    var local_3: f32;

    let _e225 = (*at_1);
    (*at_1) = clamp(_e225, 0f, 8f);
    let _e227 = (*at_1);
    k = min(i32(_e227), 7i);
    let _e230 = k;
    if (_e230 == 0i) {
        local_1 = 0f;
    } else {
        let _e232 = k;
        if (_e232 <= 4i) {
            let _e234 = k;
            let _e237 = (*smokeNear)[(_e234 - 1i)];
            local_2 = _e237;
        } else {
            let _e238 = k;
            let _e241 = (*smokeFar)[(_e238 - 5i)];
            local_2 = _e241;
        }
        let _e242 = local_2;
        local_1 = _e242;
    }
    let _e243 = local_1;
    before = _e243;
    let _e244 = k;
    if (_e244 < 4i) {
        let _e246 = k;
        let _e248 = (*smokeNear)[_e246];
        local_3 = _e248;
    } else {
        let _e249 = k;
        let _e252 = (*smokeFar)[(_e249 - 4i)];
        local_3 = _e252;
    }
    let _e253 = local_3;
    smokeAfter = _e253;
    let _e254 = before;
    let _e255 = smokeAfter;
    let _e256 = (*at_1);
    let _e257 = k;
    return exp(-(mix(_e254, _e255, (_e256 - f32(_e257)))));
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
    var phi_1435_: bool;
    var phi_1474_: bool;
    var phi_1485_: bool;

    phi_1435_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e238 = unnamed.smokeMap[3i][2u];
        phi_1435_ = (_e238 < 0.5f);
    }
    let _e241 = phi_1435_;
    if _e241 {
        return 1f;
    }
    let _e244 = unnamed.smokeMap[2i];
    let _e245 = (*p_1);
    at_2 = dot(_e244, vec4<f32>(_e245.x, _e245.y, _e245.z, 1f));
    let _e253 = unnamed.smokeMap[0i];
    let _e254 = (*p_1);
    let _e262 = unnamed.smokeMap[1i];
    let _e263 = (*p_1);
    uv = vec2<f32>(dot(_e253, vec4<f32>(_e254.x, _e254.y, _e254.z, 1f)), dot(_e262, vec4<f32>(_e263.x, _e263.y, _e263.z, 1f)));
    let _e270 = at_2;
    let _e271 = (_e270 <= 0f);
    phi_1474_ = _e271;
    if !(_e271) {
        let _e273 = uv;
        phi_1474_ = any((_e273 < vec2<f32>(0f, 0f)));
    }
    let _e277 = phi_1474_;
    phi_1485_ = _e277;
    if !(_e277) {
        let _e279 = uv;
        let _e283 = unnamed.smokeMap[3i][1u];
        phi_1485_ = any((_e279 >= vec2((_e283 - 1f))));
    }
    let _e289 = phi_1485_;
    if _e289 {
        return 1f;
    }
    let _e290 = uv;
    a = vec2<i32>(_e290);
    side_1 = vec2<i32>(2i, 1i);
    let _e295 = unnamed.smokeMap[3i][0u];
    let _e298 = a;
    let _e299 = side_1;
    corner = (vec2<i32>(i32(_e295), 0i) + (_e298 * _e299));
    let _e302 = uv;
    let _e303 = a;
    f_1 = (_e302 - vec2<f32>(_e303));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e306 = n;
        if (_e306 < 4i) {
            let _e308 = n;
            let _e310 = n;
            smokeStep = vec2<i32>((_e308 & 1i), (_e310 >> u32(1i)));
            let _e314 = corner;
            let _e315 = smokeStep;
            let _e316 = side_1;
            texel_1 = (_e314 + (_e315 * _e316));
            let _e320 = smokeStep[0u];
            if (_e320 == 1i) {
                let _e323 = f_1[0u];
                local_4 = _e323;
            } else {
                let _e325 = f_1[0u];
                local_4 = (1f - _e325);
            }
            let _e327 = local_4;
            let _e329 = smokeStep[1u];
            if (_e329 == 1i) {
                let _e332 = f_1[1u];
                local_5 = _e332;
            } else {
                let _e334 = f_1[1u];
                local_5 = (1f - _e334);
            }
            let _e336 = local_5;
            share = (_e327 * _e336);
            let _e338 = share;
            let _e339 = texel_1;
            let _e340 = textureLoad(localLightDataTexture, _e339, 0i);
            let _e342 = smokeNear_1;
            smokeNear_1 = (_e342 + (_e340 * _e338));
            let _e344 = share;
            let _e345 = texel_1;
            let _e347 = textureLoad(localLightDataTexture, (_e345 + vec2<i32>(1i, 0i)), 0i);
            let _e349 = smokeFar_1;
            smokeFar_1 = (_e349 + (_e347 * _e344));
            continue;
        } else {
            break;
        }
        continuing {
            let _e351 = n;
            n = (_e351 + 1i);
        }
    }
    let _e353 = smokeNear_1;
    param = _e353;
    let _e354 = smokeFar_1;
    param_1 = _e354;
    let _e355 = at_2;
    param_2 = _e355;
    let _e356 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param), (&param_1), (&param_2));
    return _e356;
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

    let _e228 = unnamed.cascadeView[3u];
    count = i32(_e228);
    let _e230 = count;
    if (_e230 == 0i) {
        let _e234 = unnamed_1.fogMatrices[1i];
        let _e235 = (*p_2);
        c_1 = (_e234 * vec4<f32>(_e235.x, _e235.y, _e235.z, 1f));
        let _e241 = c_1;
        let _e244 = c_1[3u];
        q = (_e241.xyz / vec3(_e244));
        let _e247 = q;
        uv_1 = ((_e247.xy * 0.5f) + vec2(0.5f));
        let _e253 = uv_1[1u];
        uv_1[1u] = (1f - _e253);
        let _e256 = uv_1;
        let _e258 = any((_e256 < vec2<f32>(0f, 0f)));
        phi_1189_ = _e258;
        if !(_e258) {
            let _e260 = uv_1;
            phi_1189_ = any((_e260 > vec2<f32>(1f, 1f)));
        }
        let _e264 = phi_1189_;
        phi_1196_ = _e264;
        if !(_e264) {
            let _e267 = q[2u];
            phi_1196_ = (_e267 > 1f);
        }
        let _e270 = phi_1196_;
        if _e270 {
            return 1f;
        }
        let _e272 = q[2u];
        let _e274 = uv_1;
        let _e275 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e274, 0f);
        return step((_e272 - 0.0015f), _e275.x);
    }
    let _e278 = (*p_2);
    let _e281 = unnamed_1.fogData[0i];
    let _e285 = unnamed.cascadeView;
    depth_1 = dot((_e278 - _e281.xyz), _e285.xyz);
    i = 0i;
    loop {
        let _e288 = i;
        if (_e288 < 4i) {
            let _e290 = i;
            let _e291 = count;
            if (_e290 >= _e291) {
                break;
            }
            let _e293 = depth_1;
            let _e294 = i;
            let _e297 = unnamed.cascadeSplits[_e294];
            if (_e293 > _e297) {
                continue;
            }
            let _e299 = i;
            let _e302 = unnamed.cascadeMatrices[_e299];
            let _e303 = (*p_2);
            c_2 = (_e302 * vec4<f32>(_e303.x, _e303.y, _e303.z, 1f));
            let _e309 = c_2;
            uv_2 = ((_e309.xy * 0.5f) + vec2(0.5f));
            let _e315 = uv_2[1u];
            uv_2[1u] = (1f - _e315);
            let _e318 = uv_2;
            let _e320 = any((_e318 < vec2<f32>(0f, 0f)));
            phi_1275_ = _e320;
            if !(_e320) {
                let _e322 = uv_2;
                phi_1275_ = any((_e322 > vec2<f32>(1f, 1f)));
            }
            let _e326 = phi_1275_;
            phi_1282_ = _e326;
            if !(_e326) {
                let _e329 = c_2[2u];
                phi_1282_ = (_e329 > 1f);
            }
            let _e332 = phi_1282_;
            if _e332 {
                return 1f;
            }
            let _e334 = c_2[2u];
            let _e335 = i;
            let _e338 = unnamed.cascadeTexels[_e335];
            let _e340 = i;
            let _e343 = unnamed.cascadeDepths[_e340];
            z = (_e334 - ((1.5f * _e338) / _e343));
            let _e346 = z;
            let _e347 = i;
            let _e350 = uv_2[0u];
            let _e352 = count;
            let _e356 = uv_2[1u];
            let _e358 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e347) + _e350) / f32(_e352)), _e356), 0f);
            return step(_e346, _e358.x);
        } else {
            break;
        }
        continuing {
            let _e361 = i;
            i = (_e361 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1841_: bool;

    let _e218 = (*ray);
    a_1 = abs(_e218);
    let _e221 = a_1[0u];
    let _e223 = a_1[1u];
    let _e224 = (_e221 >= _e223);
    phi_1841_ = _e224;
    if _e224 {
        let _e226 = a_1[0u];
        let _e228 = a_1[2u];
        phi_1841_ = (_e226 >= _e228);
    }
    let _e231 = phi_1841_;
    if _e231 {
        let _e233 = (*ray)[0u];
        return select(1i, 0i, (_e233 >= 0f));
    }
    let _e237 = a_1[1u];
    let _e239 = a_1[2u];
    if (_e237 >= _e239) {
        let _e242 = (*ray)[1u];
        return select(3i, 2i, (_e242 >= 0f));
    }
    let _e246 = (*ray)[2u];
    return select(5i, 4i, (_e246 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e217 = (*index);
    let _e219 = (*index);
    let _e223 = textureLoad(localLightDataTexture, vec2<i32>((_e217 & 255i), (_e219 >> u32(8i))), 0i);
    return _e223;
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
    var phi_1758_: bool;
    var phi_1777_: bool;

    let _e244 = unnamed.localLights[1i][3u];
    let _e246 = (*i_1);
    let _e250 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e244) + (3i * (_e246 - i32(_e250))));
    let _e255 = (*ray_1);
    let _e257 = smokeMore;
    param_3 = (_e257 + 1i);
    let _e259 = lightTexel_u0028_i1_u003b((&param_3));
    let _e262 = smokeMore;
    param_4 = (_e262 + 2i);
    let _e264 = lightTexel_u0028_i1_u003b((&param_4));
    at_3 = ((length(_e255) - _e259.w) * _e264.w);
    let _e267 = at_3;
    if (_e267 <= 0f) {
        return 1f;
    }
    let _e269 = (*ray_1);
    let _e271 = (*ray_1)[0u];
    let _e274 = (*ray_1)[1u];
    let _e278 = (*ray_1)[2u];
    o = (_e269 / vec3(max(((abs(_e271) + abs(_e274)) + abs(_e278)), 0.000000001f)));
    let _e285 = o[2u];
    if (_e285 >= 0f) {
        let _e287 = o;
        local_6 = _e287.xy;
    } else {
        let _e289 = o;
        let _e295 = o[0u];
        let _e299 = o[1u];
        local_6 = ((vec2(1f) - abs(_e289.yx)) * vec2<f32>(select(-1f, 1f, (_e295 >= 0f)), select(-1f, 1f, (_e299 >= 0f))));
    }
    let _e304 = local_6;
    q_1 = _e304;
    let _e305 = q_1;
    uv_3 = ((((_e305 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e312 = uv_3;
    first = floor(_e312);
    let _e314 = uv_3;
    let _e315 = first;
    f_2 = (_e314 - _e315);
    let _e320 = unnamed.smokeMap[3i][0u];
    let _e322 = (*smokeSlot);
    let _e335 = unnamed.smokeMap[3i][1u];
    let _e337 = (*smokeSlot);
    origin = vec2<i32>((i32(_e320) + (128i * (_e322 - (i32(floor((f32(_e322) / f32(2i)))) * 2i)))), (i32(_e335) + (64i * (_e337 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e342 = n_1;
        if (_e342 < 4i) {
            let _e344 = n_1;
            let _e346 = n_1;
            smokeStep_1 = vec2<i32>((_e344 & 1i), (_e346 >> u32(1i)));
            let _e350 = first;
            let _e352 = smokeStep_1;
            texel_2 = (vec2<i32>(_e350) + _e352);
            let _e355 = smokeStep_1[0u];
            if (_e355 == 1i) {
                let _e358 = f_2[0u];
                local_7 = _e358;
            } else {
                let _e360 = f_2[0u];
                local_7 = (1f - _e360);
            }
            let _e362 = local_7;
            let _e364 = smokeStep_1[1u];
            if (_e364 == 1i) {
                let _e367 = f_2[1u];
                local_8 = _e367;
            } else {
                let _e369 = f_2[1u];
                local_8 = (1f - _e369);
            }
            let _e371 = local_8;
            share_1 = (_e362 * _e371);
            let _e374 = texel_2[0u];
            let _e375 = (_e374 < 0i);
            phi_1758_ = _e375;
            if !(_e375) {
                let _e378 = texel_2[0u];
                phi_1758_ = (_e378 > 63i);
            }
            let _e381 = phi_1758_;
            if _e381 {
                let _e383 = texel_2[0u];
                let _e386 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e383, 0i, 63i), (63i - _e386));
            }
            let _e390 = texel_2[1u];
            let _e391 = (_e390 < 0i);
            phi_1777_ = _e391;
            if !(_e391) {
                let _e394 = texel_2[1u];
                phi_1777_ = (_e394 > 63i);
            }
            let _e397 = phi_1777_;
            if _e397 {
                let _e399 = texel_2[0u];
                let _e402 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e399), clamp(_e402, 0i, 63i));
            }
            let _e405 = origin;
            let _e406 = texel_2;
            texel_2 = (_e405 + (clamp(_e406, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e410 = share_1;
            let _e411 = texel_2;
            let _e412 = textureLoad(localLightDataTexture, _e411, 0i);
            let _e414 = smokeNear_2;
            smokeNear_2 = (_e414 + (_e412 * _e410));
            let _e416 = share_1;
            let _e417 = texel_2;
            let _e419 = textureLoad(localLightDataTexture, (_e417 + vec2<i32>(1i, 0i)), 0i);
            let _e421 = smokeFar_2;
            smokeFar_2 = (_e421 + (_e419 * _e416));
            continue;
        } else {
            break;
        }
        continuing {
            let _e423 = n_1;
            n_1 = (_e423 + 1i);
        }
    }
    let _e425 = smokeNear_2;
    param_5 = _e425;
    let _e426 = smokeFar_2;
    param_6 = _e426;
    let _e427 = at_3;
    param_7 = _e427;
    let _e428 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_5), (&param_6), (&param_7));
    return _e428;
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
    var phi_1896_: bool;
    var phi_1949_: bool;
    var phi_2049_: bool;
    var phi_2060_: bool;

    let _e247 = (*kind);
    if (abs((_e247 - 0.5f)) > 1f) {
        let _e254 = unnamed.localLights[1i][3u];
        let _e256 = (*i_2);
        let _e260 = unnamed.localLights[0i][0u];
        param_8 = (i32(_e254) + (3i * (_e256 - i32(_e260))));
        let _e265 = lightTexel_u0028_i1_u003b((&param_8));
        local_9 = _e265;
    } else {
        local_9 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e266 = local_9;
    more = _e266;
    phi_1896_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e269 = more[3u];
        phi_1896_ = (_e269 <= 0.5f);
    }
    let _e272 = phi_1896_;
    if _e272 {
        local_10 = 1f;
    } else {
        let _e274 = more[3u];
        let _e277 = (*p_3);
        let _e278 = (*position);
        let _e280 = (*i_2);
        param_9 = _e280;
        param_10 = (i32(_e274) - 1i);
        param_11 = (_e277 - _e278);
        let _e281 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_9), (&param_10), (&param_11));
        local_10 = _e281;
    }
    let _e282 = local_10;
    seen = _e282;
    let _e283 = (*setting);
    if (_e283 <= 0.5f) {
        let _e285 = seen;
        return _e285;
    }
    let _e286 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e286);
    let _e289 = size[0u];
    edge = (_e289 / 6i);
    let _e291 = (*setting);
    slot = (i32(_e291) - 1i);
    let _e295 = size[1u];
    let _e296 = edge;
    rows = (_e295 / _e296);
    let _e298 = (*kind);
    let _e299 = (_e298 > 0.5f);
    phi_1949_ = _e299;
    if _e299 {
        let _e301 = more[2u];
        phi_1949_ = (_e301 <= 0f);
    }
    let _e304 = phi_1949_;
    if _e304 {
        local_11 = 0i;
    } else {
        let _e305 = (*p_3);
        let _e306 = (*position);
        param_12 = (_e305 - _e306);
        let _e308 = pointFace_u0028_vf3_u003b((&param_12));
        local_11 = _e308;
    }
    let _e309 = local_11;
    face = _e309;
    let _e310 = slot;
    let _e311 = rows;
    let _e313 = face;
    let _e315 = slot;
    let _e316 = rows;
    cell = vec2<i32>(((_e310 / _e311) + _e313), (_e315 - (i32(floor((f32(_e315) / f32(_e316)))) * _e316)));
    let _e328 = unnamed.localLights[0i][0u];
    let _e332 = cell[1u];
    let _e335 = cell[0u];
    at_4 = ((4i * i32(_e328)) + (4i * ((6i * _e332) + _e335)));
    let _e339 = at_4;
    param_13 = _e339;
    let _e340 = lightTexel_u0028_i1_u003b((&param_13));
    let _e341 = at_4;
    param_14 = (_e341 + 1i);
    let _e343 = lightTexel_u0028_i1_u003b((&param_14));
    let _e344 = at_4;
    param_15 = (_e344 + 2i);
    let _e346 = lightTexel_u0028_i1_u003b((&param_15));
    let _e347 = at_4;
    param_16 = (_e347 + 3i);
    let _e349 = lightTexel_u0028_i1_u003b((&param_16));
    let _e371 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e340.x, _e340.y, _e340.z, _e340.w), vec4<f32>(_e343.x, _e343.y, _e343.z, _e343.w), vec4<f32>(_e346.x, _e346.y, _e346.z, _e346.w), vec4<f32>(_e349.x, _e349.y, _e349.z, _e349.w)) * vec4<f32>(_e371.x, _e371.y, _e371.z, 1f));
    let _e378 = clip[3u];
    if (_e378 <= 0f) {
        let _e380 = seen;
        return _e380;
    }
    let _e381 = clip;
    let _e384 = clip[3u];
    q_2 = (_e381.xyz / vec3(_e384));
    let _e388 = q_2[2u];
    let _e389 = (_e388 < 0f);
    phi_2049_ = _e389;
    if !(_e389) {
        let _e392 = q_2[2u];
        phi_2049_ = (_e392 > 1f);
    }
    let _e395 = phi_2049_;
    phi_2060_ = _e395;
    if !(_e395) {
        let _e397 = q_2;
        phi_2060_ = any((abs(_e397.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e403 = phi_2060_;
    if _e403 {
        let _e404 = seen;
        return _e404;
    }
    let _e405 = q_2;
    uv_4 = ((_e405.xy * 0.5f) + vec2(0.5f));
    let _e411 = uv_4[1u];
    uv_4[1u] = (1f - _e411);
    let _e414 = uv_4;
    let _e415 = edge;
    let _e419 = edge;
    texel_3 = clamp(vec2<i32>((_e414 * f32(_e415))), vec2<i32>(0i, 0i), vec2((_e419 - 1i)));
    let _e424 = q_2[2u];
    let _e425 = edge;
    let _e426 = cell;
    let _e429 = texel_3;
    let _e431 = textureLoad(localShadowMapTexture, ((vec2(_e425) * _e426) + _e429), 0i);
    lit = step(_e424, _e431.x);
    let _e434 = seen;
    let _e435 = lit;
    let _e436 = (*setting);
    return (_e434 * mix(_e435, 1f, fract(_e436)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e219 = (*g);
    let _e220 = (*g);
    let _e223 = (*g);
    let _e225 = (*c_3);
    d = ((1f + (_e219 * _e220)) - ((2f * _e223) * _e225));
    let _e228 = (*g);
    let _e229 = (*g);
    let _e232 = d;
    let _e234 = d;
    return ((1f - (_e228 * _e229)) / ((12.566371f * _e232) * sqrt(_e234)));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_17: i32;
    var local_12: f32;

    let _e222 = (*kind_1);
    if (abs((_e222 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e229 = unnamed.localLights[1i][3u];
    let _e231 = (*i_3);
    let _e235 = unnamed.localLights[0i][0u];
    param_17 = (i32(_e229) + (3i * (_e231 - i32(_e235))));
    let _e240 = lightTexel_u0028_i1_u003b((&param_17));
    power = _e240.y;
    let _e242 = power;
    if (_e242 == 0f) {
        local_12 = 1f;
    } else {
        let _e244 = (*d2_);
        let _e246 = power;
        local_12 = pow(max(_e244, 0.0001f), _e246);
    }
    let _e248 = local_12;
    return _e248;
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
    var phi_2353_: bool;

    let _e266 = unnamed.localLights[0i][0u];
    if (_e266 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e270 = unnamed.localLights[1i];
    grid = _e270;
    let _e273 = unnamed.localLights[2i];
    slices = _e273;
    let _e274 = (*range);
    let _e276 = slices[0u];
    if (_e274 <= _e276) {
        local_13 = 0i;
    } else {
        let _e278 = (*range);
        let _e280 = slices[0u];
        let _e284 = slices[1u];
        local_13 = i32(floor((log((_e278 / _e280)) * _e284)));
    }
    let _e288 = local_13;
    slice = _e288;
    let _e289 = slice;
    let _e291 = grid[2u];
    if (_e289 >= i32(_e291)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e294 = slice;
    let _e296 = grid[1u];
    let _e300 = (*tile)[1u];
    let _e303 = grid[0u];
    let _e307 = (*tile)[0u];
    cluster = ((((_e294 * i32(_e296)) + _e300) * i32(_e303)) + _e307);
    let _e310 = grid[3u];
    let _e312 = cluster;
    param_18 = (i32(_e310) + (_e312 / 2i));
    let _e315 = lightTexel_u0028_i1_u003b((&param_18));
    ranges = _e315;
    let _e316 = cluster;
    if ((_e316 & 1i) == 0i) {
        let _e319 = ranges;
        local_14 = _e319.xy;
    } else {
        let _e321 = ranges;
        local_14 = _e321.zw;
    }
    let _e323 = local_14;
    entry = _e323;
    let _e325 = entry[0u];
    first_1 = i32(_e325);
    let _e328 = entry[1u];
    count_1 = i32(_e328);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e330 = k_1;
        let _e331 = count_1;
        if (_e330 < _e331) {
            let _e333 = first_1;
            let _e334 = k_1;
            item = (_e333 + _e334);
            let _e337 = slices[2u];
            let _e339 = item;
            param_19 = (i32(_e337) + (_e339 / 4i));
            let _e342 = lightTexel_u0028_i1_u003b((&param_19));
            let _e343 = item;
            let _e344 = (_e343 & 3i);
            i_4 = i32(select(select(select(_e342[0i], _e342[1i], (1i == _e344)), _e342[2i], (2i == _e344)), _e342[3i], (3i == _e344)));
            let _e360 = i_4;
            param_20 = (4i * _e360);
            let _e362 = lightTexel_u0028_i1_u003b((&param_20));
            source = _e362;
            let _e363 = i_4;
            param_21 = ((4i * _e363) + 1i);
            let _e366 = lightTexel_u0028_i1_u003b((&param_21));
            intensity = _e366;
            let _e367 = source;
            let _e369 = (*p_4);
            delta = (_e367.xyz - _e369);
            let _e371 = delta;
            let _e372 = delta;
            d2_1 = dot(_e371, _e372);
            let _e375 = source[3u];
            let _e377 = source[3u];
            r2_ = (_e375 * _e377);
            let _e379 = d2_1;
            let _e381 = d2_1;
            let _e382 = r2_;
            if ((_e379 <= 0.00000000000000000001f) || (_e381 >= _e382)) {
                continue;
            }
            let _e385 = delta;
            let _e386 = d2_1;
            toward = (_e385 * inverseSqrt(_e386));
            let _e389 = d2_1;
            let _e390 = r2_;
            ratio = (_e389 / _e390);
            let _e392 = ratio;
            let _e393 = ratio;
            cutoff = max(0f, (1f - (_e392 * _e393)));
            let _e397 = cutoff;
            let _e398 = cutoff;
            let _e400 = d2_1;
            let _e403 = i_4;
            param_22 = _e403;
            let _e405 = intensity[3u];
            param_23 = _e405;
            let _e406 = d2_1;
            param_24 = _e406;
            let _e407 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_22), (&param_23), (&param_24));
            attenuation = (((_e397 * _e398) / max(_e400, 0.01f)) * _e407);
            let _e409 = i_4;
            param_25 = ((4i * _e409) + 3i);
            let _e412 = lightTexel_u0028_i1_u003b((&param_25));
            settings = _e412;
            let _e414 = intensity[3u];
            if (_e414 > 0.5f) {
                let _e416 = i_4;
                param_26 = ((4i * _e416) + 2i);
                let _e419 = lightTexel_u0028_i1_u003b((&param_26));
                cone = _e419;
                let _e420 = cone;
                let _e422 = toward;
                angle = dot(_e420.xyz, -(_e422));
                let _e425 = angle;
                let _e427 = cone[3u];
                if (_e425 <= _e427) {
                    continue;
                }
                let _e430 = settings[0u];
                let _e432 = cone[3u];
                if (_e430 > _e432) {
                    let _e435 = cone[3u];
                    let _e437 = settings[0u];
                    let _e438 = angle;
                    let _e440 = attenuation;
                    attenuation = (_e440 * smoothstep(_e435, _e437, _e438));
                }
            }
            let _e443 = settings[2u];
            let _e444 = (*ray_2);
            let _e445 = toward;
            let _e447 = (*g_1);
            param_27 = _e447;
            param_28 = dot(_e444, _e445);
            let _e448 = phase_u0028_f1_u003b_f1_u003b((&param_27), (&param_28));
            let _e450 = attenuation;
            attenuation = (_e450 * (_e443 * _e448));
            let _e452 = attenuation;
            let _e453 = (_e452 > 0f);
            phi_2353_ = _e453;
            if _e453 {
                let _e455 = settings[1u];
                phi_2353_ = (_e455 > 0.5f);
            }
            let _e458 = phi_2353_;
            if _e458 {
                let _e459 = i_4;
                param_29 = _e459;
                let _e461 = settings[1u];
                param_30 = _e461;
                let _e463 = intensity[3u];
                param_31 = _e463;
                let _e464 = source;
                param_32 = _e464.xyz;
                let _e466 = (*p_4);
                param_33 = _e466;
                let _e467 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32), (&param_33));
                let _e468 = attenuation;
                attenuation = (_e468 * _e467);
            }
            let _e470 = intensity;
            let _e472 = attenuation;
            let _e474 = sum;
            sum = (_e474 + (_e470.xyz * _e472));
            continue;
        } else {
            break;
        }
        continuing {
            let _e476 = k_1;
            k_1 = (_e476 + 1i);
        }
    }
    let _e478 = sum;
    return _e478;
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

    let _e239 = unnamed_1.fogData[5i];
    let _e245 = unnamed.weatherData[1i][2u];
    let _e248 = unnamed.weatherData[3i];
    sky = ((_e239.xyz * 3.1415927f) + (_e248.xyz * _e245));
    let _e255 = unnamed_1.fogData[4i][1u];
    if (_e255 > 0f) {
        let _e260 = unnamed_1.fogData[4i][1u];
        let _e262 = (*p_5);
        param_34 = _e262;
        let _e263 = (*t);
        param_35 = _e263;
        let _e264 = (*tile_1);
        param_36 = _e264;
        let _e265 = (*ray_3);
        param_37 = _e265;
        param_38 = 0f;
        let _e266 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
        let _e268 = sky;
        sky = (_e268 + (_e266 * (_e260 * 4f)));
    }
    let _e271 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e271, 0f));
    let _e274 = lit_1;
    if (_e274 > 0f) {
        let _e276 = (*p_5);
        param_39 = _e276;
        let _e277 = sunShadow_u0028_vf3_u003b((&param_39));
        let _e278 = (*p_5);
        param_40 = _e278;
        let _e279 = smokeSun_u0028_vf3_u003b((&param_40));
        let _e281 = lit_1;
        lit_1 = (_e281 * (_e277 * _e279));
    }
    let _e283 = (*clouds);
    let _e284 = lit_1;
    if (_e283 && (_e284 > 0f)) {
        let _e287 = (*p_5);
        param_41 = _e287;
        let _e288 = (*l_1);
        param_42 = _e288;
        let _e290 = unnamed.cloudLayer;
        param_43 = _e290;
        let _e292 = unnamed.cloudMap;
        param_44 = _e292;
        let _e293 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_41), (&param_42), (&param_43), (&param_44));
        let _e294 = lit_1;
        lit_1 = (_e294 * _e293);
    }
    let _e298 = unnamed.weatherData[20i];
    let _e300 = sky;
    let _e301 = (*sun);
    let _e302 = lit_1;
    let _e306 = unnamed_1.fogData[48i];
    return (_e298.xyz * (_e300 + (_e306.xyz * (_e301 * _e302))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e222 = unnamed.rainMap[2i][1u];
    side_2 = i32(_e222);
    let _e224 = side_2;
    let _e226 = (*at_5);
    (*at_5) = (_e226 & vec2((_e224 - 1i)));
    let _e229 = (*layer_1);
    let _e230 = side_2;
    let _e236 = (*at_5)[0u];
    let _e241 = (*at_5)[1u];
    let _e243 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e229 * (_e230 >> u32(2i)))) + (_e236 >> u32(2i))), _e241), 0i);
    let _e245 = (*at_5)[0u];
    let _e246 = (_e245 & 3i);
    return select(select(select(_e243[0i], _e243[1i], (1i == _e246)), _e243[2i], (2i == _e246)), _e243[3i], (3i == _e246));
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

    let _e237 = (*layer_2);
    if (_e237 == 0i) {
        let _e242 = unnamed.rainMap[2i][2u];
        local_15 = _e242;
    } else {
        let _e246 = unnamed.rainMap[2i][3u];
        local_15 = _e246;
    }
    let _e247 = local_15;
    if (_e247 < 0.5f) {
        return 0f;
    }
    let _e249 = (*layer_2);
    let _e252 = unnamed.rainMap[_e249];
    window = _e252;
    let _e253 = (*p_6);
    let _e255 = window;
    let _e258 = (*p_6)[1u];
    let _e264 = unnamed.rainMap[2i][0u];
    let _e267 = (*n_2);
    at_6 = ((((_e253.xz + (_e255.zw * _e258)) / vec2(_e264)) + (_e267.xz * 1.5f)) - vec2(0.5f));
    let _e274 = (*p_6)[1u];
    let _e278 = unnamed.rainMap[2i][0u];
    let _e281 = (*n_2)[1u];
    height = (_e274 + ((1.5f * _e278) * _e281));
    let _e284 = at_6;
    first_2 = floor(_e284);
    let _e286 = first_2;
    let _e287 = window;
    inside_1 = (_e286 - _e287.xy);
    let _e290 = inside_1;
    let _e292 = any((_e290 < vec2<f32>(0f, 0f)));
    phi_771_ = _e292;
    if !(_e292) {
        let _e294 = inside_1;
        let _e298 = unnamed.rainMap[2i][1u];
        phi_771_ = any((_e294 >= vec2((_e298 - 1f))));
    }
    let _e304 = phi_771_;
    if _e304 {
        return 0f;
    }
    let _e305 = first_2;
    texel_4 = vec2<i32>(_e305);
    let _e307 = at_6;
    let _e308 = first_2;
    f_3 = (_e307 - _e308);
    let _e310 = texel_4;
    param_45 = _e310;
    let _e311 = (*layer_2);
    param_46 = _e311;
    let _e312 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_45), (&param_46));
    let _e313 = texel_4;
    param_47 = (_e313 + vec2<i32>(1i, 0i));
    let _e315 = (*layer_2);
    param_48 = _e315;
    let _e316 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_47), (&param_48));
    let _e317 = texel_4;
    param_49 = (_e317 + vec2<i32>(0i, 1i));
    let _e319 = (*layer_2);
    param_50 = _e319;
    let _e320 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_49), (&param_50));
    let _e321 = texel_4;
    param_51 = (_e321 + vec2<i32>(1i, 1i));
    let _e323 = (*layer_2);
    param_52 = _e323;
    let _e324 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_51), (&param_52));
    above = vec4<f32>(_e312, _e316, _e320, _e324);
    let _e326 = above;
    let _e327 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e326 > vec4(_e327)));
    let _e332 = covered[0u];
    let _e334 = covered[1u];
    let _e336 = f_3[0u];
    let _e339 = covered[2u];
    let _e341 = covered[3u];
    let _e343 = f_3[0u];
    let _e346 = f_3[1u];
    return mix(mix(_e332, _e334, _e336), mix(_e339, _e341, _e343), _e346);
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

    let _e230 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e230);
    let _e234 = unnamed.weatherData[2i];
    let _e239 = unnamed.weatherData[3i][3u];
    slant = (_e234.xy / vec2(max(_e239, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e243 = i_5;
        if (_e243 < 8i) {
            let _e245 = i_5;
            let _e246 = count_2;
            if (_e245 >= _e246) {
                break;
            }
            let _e248 = i_5;
            let _e253 = unnamed.weatherData[(4i + (2i * _e248))];
            lo = _e253.xyz;
            let _e255 = i_5;
            let _e260 = unnamed.weatherData[(5i + (2i * _e255))];
            hi = _e260.xyz;
            let _e263 = lo[1u];
            let _e265 = (*p_7)[1u];
            h_1 = (_e263 - _e265);
            let _e267 = h_1;
            if (_e267 < 0f) {
                continue;
            }
            let _e269 = (*p_7);
            let _e271 = slant;
            let _e272 = h_1;
            q_3 = (_e269.xz - (_e271 * _e272));
            let _e276 = q_3[0u];
            let _e278 = lo[0u];
            let _e281 = hi[0u];
            let _e283 = q_3[0u];
            let _e287 = q_3[1u];
            let _e289 = lo[2u];
            let _e292 = hi[2u];
            let _e294 = q_3[1u];
            inside_2 = min(min((_e276 - _e278), (_e281 - _e283)), min((_e287 - _e289), (_e292 - _e294)));
            let _e298 = h_1;
            edge_1 = (0.08f + (0.03f * _e298));
            let _e301 = cover;
            let _e302 = edge_1;
            let _e304 = edge_1;
            let _e305 = inside_2;
            cover = max(_e301, smoothstep(-(_e302), _e304, _e305));
            continue;
        } else {
            break;
        }
        continuing {
            let _e308 = i_5;
            i_5 = (_e308 + 1i);
        }
    }
    let _e310 = cover;
    return _e310;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: i32;

    let _e222 = (*p_8);
    param_53 = _e222;
    let _e223 = shelterCover_u0028_vf3_u003b((&param_53));
    let _e224 = (*p_8);
    param_54 = _e224;
    param_55 = vec3<f32>(0f, 1f, 0f);
    let _e225 = (*layer_3);
    param_56 = _e225;
    let _e226 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
    return max(_e223, _e226);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_2: vec3<f32>;

    let _e218 = (*p_9);
    a_2 = fract((_e218.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e222 = a_2;
    let _e223 = a_2;
    let _e228 = a_2;
    a_2 = (_e228 + vec3(dot(_e222, (_e223.yzx + vec3(33.33f)))));
    let _e232 = a_2[0u];
    let _e234 = a_2[1u];
    let _e237 = a_2[2u];
    return fract(((_e232 + _e234) * _e237));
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
    var phi_3047_: bool;
    var phi_3190_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e292 = unnamed.weatherData[21i][0u];
    rain = _e292;
    let _e296 = unnamed.weatherData[21i][1u];
    snow = _e296;
    let _e297 = (*ray_4);
    let _e299 = (*ray_4);
    flat2_ = dot(_e297.xz, _e299.xz);
    let _e302 = rain;
    let _e303 = snow;
    let _e306 = flat2_;
    if (((_e302 + _e303) <= 0f) || (_e306 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e309 = flat2_;
    flatLength = sqrt(_e309);
    let _e312 = (*ray_4)[2u];
    let _e314 = (*ray_4)[0u];
    angle_1 = atan2(_e312, _e314);
    let _e317 = (*ray_4)[2u];
    let _e320 = (*ray_4)[0u];
    let _e322 = flatLength;
    tangent = (vec2<f32>(-(_e317), _e320) / vec2(_e322));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e325 = layer_4;
        if (_e325 < 6i) {
            let _e327 = layer_4;
            radius = (1.5f * exp2(f32(_e327)));
            let _e331 = radius;
            let _e332 = flatLength;
            t_1 = (_e331 / _e332);
            let _e334 = t_1;
            let _e335 = (*dist);
            if (_e334 >= _e335) {
                break;
            }
            let _e337 = (*eye);
            let _e338 = (*ray_4);
            let _e339 = t_1;
            p_10 = (_e337 + (_e338 * _e339));
            let _e342 = angle_1;
            let _e343 = radius;
            u = (_e342 * _e343);
            let _e345 = layer_4;
            seed = (f32(_e345) * 13.7f);
            let _e348 = covered_1;
            let _e350 = (*clearing);
            let _e352 = t_1;
            let _e353 = (*limit);
            seen_1 = ((1f - _e348) * pow(max(_e350, 0.000001f), min((_e352 / _e353), 1f)));
            let _e358 = rain;
            if (_e358 > 0f) {
                let _e360 = radius;
                let _e362 = radius;
                around = floor(((6.2831855f * _e360) / (0.09f + (0.02f * _e362))));
                let _e367 = radius;
                let _e369 = around;
                width = ((6.2831855f * _e367) / _e369);
                let _e371 = u;
                let _e373 = p_10[1u];
                let _e376 = unnamed.weatherData[2i];
                let _e378 = tangent;
                let _e383 = width;
                x = ((_e371 + ((_e373 * dot(_e376.xy, _e378)) / 9f)) / _e383);
                let _e385 = x;
                let _e386 = floor(_e385);
                let _e387 = around;
                column = (_e386 - (floor((_e386 / _e387)) * _e387));
                let _e393 = p_10[1u];
                let _e394 = (*time_1);
                let _e398 = column;
                let _e399 = seed;
                param_57 = vec2<f32>(_e398, (_e399 + 5.3f));
                let _e402 = hash21_u0028_vf2_u003b((&param_57));
                y = (((_e393 + (9f * _e394)) / 1.2f) + _e402);
                let _e404 = column;
                let _e405 = y;
                let _e408 = seed;
                cell_1 = (vec2<f32>(_e404, floor(_e405)) + vec2(_e408));
                let _e411 = cell_1;
                param_58 = _e411;
                let _e412 = hash21_u0028_vf2_u003b((&param_58));
                let _e413 = rain;
                if (_e412 < _e413) {
                    let _e415 = radius;
                    real = (0.0015f + (0.0005f * _e415));
                    let _e418 = real;
                    let _e419 = (*pixelAngle);
                    let _e420 = t_1;
                    let _e423 = width;
                    drawn = min(max(_e418, (_e419 * _e420)), (0.2f * _e423));
                    let _e426 = x;
                    let _e429 = cell_1;
                    param_59 = (_e429 + vec2(3.1f));
                    let _e432 = hash21_u0028_vf2_u003b((&param_59));
                    let _e436 = width;
                    let _e438 = drawn;
                    across = ((abs(((fract(_e426) - 0.2f) - (0.6f * _e432))) * _e436) / _e438);
                    let _e440 = y;
                    let _e442 = cell_1;
                    param_60 = (_e442 + vec2(7.7f));
                    let _e445 = hash21_u0028_vf2_u003b((&param_60));
                    along = (((fract(_e440) - (_e445 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e450 = across;
                    let _e453 = along;
                    let _e455 = along;
                    let _e460 = real;
                    let _e461 = drawn;
                    a_3 = ((max((1f - _e450), 0f) * clamp(((5f * _e453) * (1f - _e455)), 0f, 1f)) * min((_e460 / _e461), 1f));
                    let _e465 = cell_1;
                    param_61 = (_e465 + vec2(11.9f));
                    let _e468 = hash21_u0028_vf2_u003b((&param_61));
                    let _e471 = radius;
                    let _e473 = (*dist);
                    let _e474 = t_1;
                    let _e478 = a_3;
                    a_3 = (_e478 * ((0.3f * (0.5f + _e468)) * smoothstep(0f, (0.1f * _e471), (_e473 - _e474))));
                    let _e480 = a_3;
                    let _e481 = (_e480 > 0f);
                    phi_3047_ = _e481;
                    if _e481 {
                        let _e482 = p_10;
                        param_62 = _e482;
                        param_63 = 0i;
                        let _e483 = airCover_u0028_vf3_u003b_i1_u003b((&param_62), (&param_63));
                        phi_3047_ = (_e483 <= 0.5f);
                    }
                    let _e486 = phi_3047_;
                    if _e486 {
                        let _e487 = a_3;
                        let _e488 = seen_1;
                        let _e490 = p_10;
                        param_64 = _e490;
                        let _e491 = t_1;
                        param_65 = _e491;
                        let _e492 = (*ray_4);
                        param_66 = _e492;
                        let _e493 = (*l_2);
                        param_67 = _e493;
                        let _e494 = (*time_1);
                        param_68 = _e494;
                        let _e495 = (*tile_2);
                        param_69 = _e495;
                        let _e496 = (*clouds_1);
                        param_70 = _e496;
                        param_71 = 0.6f;
                        let _e497 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70), (&param_71));
                        let _e499 = (*glow);
                        (*glow) = (_e499 + (_e497 * (_e487 * _e488)));
                    }
                }
            }
            let _e501 = snow;
            let _e503 = layer_4;
            if ((_e501 > 0f) && (_e503 < 4i)) {
                fall = 1.4f;
                let _e506 = u;
                let _e508 = p_10[1u];
                let _e511 = unnamed.weatherData[2i];
                let _e513 = tangent;
                let _e516 = fall;
                x_1 = (_e506 + ((_e508 * dot(_e511.xy, _e513)) / _e516));
                let _e520 = p_10[1u];
                let _e521 = fall;
                let _e522 = (*time_1);
                y_1 = (_e520 + (_e521 * _e522));
                let _e525 = x_1;
                let _e526 = y_1;
                let _e531 = seed;
                cell_2 = ((floor((vec2<f32>(_e525, _e526) / vec2(0.35f))) + vec2(_e531)) + vec2(41f));
                let _e536 = cell_2;
                param_72 = _e536;
                let _e537 = hash21_u0028_vf2_u003b((&param_72));
                let _e538 = snow;
                if (_e537 < _e538) {
                    let _e540 = x_1;
                    let _e541 = y_1;
                    let _e548 = cell_2;
                    param_73 = (_e548 + vec2(1.3f));
                    let _e551 = hash21_u0028_vf2_u003b((&param_73));
                    let _e552 = cell_2;
                    param_74 = (_e552 + vec2(9.1f));
                    let _e555 = hash21_u0028_vf2_u003b((&param_74));
                    center = (((floor((vec2<f32>(_e540, _e541) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e551, _e555) * 0.6f)) * 0.35f);
                    let _e560 = (*time_1);
                    let _e562 = cell_2;
                    param_75 = (_e562 + vec2(4.4f));
                    let _e565 = hash21_u0028_vf2_u003b((&param_75));
                    let _e571 = center[0u];
                    center[0u] = (_e571 + (0.06f * sin(((_e560 * 1.7f) + (6.28f * _e565)))));
                    let _e574 = x_1;
                    let _e575 = y_1;
                    let _e577 = center;
                    let _e580 = radius;
                    r = (length((vec2<f32>(_e574, _e575) - _e577)) / (0.012f + (0.004f * _e580)));
                    let _e584 = r;
                    a_4 = ((1f - smoothstep(0.5f, 1f, _e584)) * 0.85f);
                    let _e588 = a_4;
                    let _e589 = (_e588 > 0f);
                    phi_3190_ = _e589;
                    if _e589 {
                        let _e590 = p_10;
                        param_76 = _e590;
                        param_77 = 1i;
                        let _e591 = airCover_u0028_vf3_u003b_i1_u003b((&param_76), (&param_77));
                        phi_3190_ = (_e591 <= 0.5f);
                    }
                    let _e594 = phi_3190_;
                    if _e594 {
                        let _e595 = a_4;
                        let _e596 = covered_1;
                        let _e600 = p_10;
                        param_78 = _e600;
                        let _e601 = t_1;
                        param_79 = _e601;
                        let _e602 = (*ray_4);
                        param_80 = _e602;
                        let _e603 = (*l_2);
                        param_81 = _e603;
                        let _e604 = (*time_1);
                        param_82 = _e604;
                        let _e605 = (*tile_2);
                        param_83 = _e605;
                        let _e606 = (*clouds_1);
                        param_84 = _e606;
                        param_85 = 1f;
                        let _e607 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_78), (&param_79), (&param_80), (&param_81), (&param_82), (&param_83), (&param_84), (&param_85));
                        let _e609 = sum_1;
                        sum_1 = (_e609 + (_e607 * ((_e595 * (1f - _e596)) * 0.9f)));
                        let _e611 = a_4;
                        let _e612 = covered_1;
                        let _e615 = covered_1;
                        covered_1 = (_e615 + (_e611 * (1f - _e612)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e617 = layer_4;
            layer_4 = (_e617 + 1i);
        }
    }
    let _e619 = sum_1;
    let _e620 = covered_1;
    return vec4<f32>(_e619.x, _e619.y, _e619.z, _e620);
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

    let _e231 = (*p_11)[1u];
    let _e235 = unnamed_1.fogData[6i][0u];
    let _e240 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e231 - _e235) / _e240);
    let _e242 = h_2;
    let _e244 = h_2;
    if ((_e242 <= 0f) || (_e244 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e248 = (*p_11)[0u];
    let _e252 = unnamed_1.fogData[7i][0u];
    let _e255 = (*p_11)[1u];
    let _e259 = unnamed_1.fogData[6i][0u];
    let _e262 = (*p_11)[2u];
    let _e266 = unnamed_1.fogData[7i][1u];
    let _e272 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e248 - _e252), (_e255 - _e259), (_e262 - _e266)) / vec3(_e272));
    let _e275 = q_4;
    let _e277 = (_e275.xz * 0.23f);
    let _e281 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e277.x, _e277.y, 0.13f), 0f);
    let _e284 = q_4;
    let _e287 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e284.xz) * 0.57f);
    let _e291 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e287.x, _e287.y, 0.71f), 0f);
    field = ((0.62f * _e281.w) + (0.38f * _e291.w));
    let _e295 = field;
    let _e299 = unnamed_1.fogData[50i][0u];
    let _e304 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e295 - _e299) * _e304), 0f, 1f);
    let _e307 = place;
    if (_e307 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e309 = place;
    let _e313 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e309 * mix(0.25f, 0.75f, _e313)));
    let _e317 = h_2;
    let _e318 = top;
    y_2 = (_e317 / _e318);
    let _e320 = y_2;
    if (_e320 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e325 = unnamed_1.fogData[49i][0u];
    let _e327 = h_2;
    spread = (smoothstep(0.55f, 1f, _e325) * smoothstep(0.6f, 0.85f, _e327));
    let _e330 = h_2;
    let _e334 = unnamed_1.fogData[49i][0u];
    let _e339 = unnamed_1.fogData[49i][0u];
    let _e341 = q_4;
    let _e343 = (_e341.xz * 0.9f);
    let _e347 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e343.x, _e343.y, 0.37f), 0f);
    fold = (_e330 - (((0.1f * _e334) * _e339) * _e347.x));
    let _e351 = place;
    let _e353 = spread;
    let _e354 = place;
    let _e357 = y_2;
    let _e358 = y_2;
    let _e365 = unnamed_1.fogData[49i][0u];
    let _e370 = unnamed_1.fogData[49i][0u];
    let _e373 = fold;
    body = ((mix(sqrt(_e351), 1f, (_e353 * _e354)) * (1f - (_e357 * _e358))) * smoothstep(0f, (0.05f + ((0.12f * _e365) * _e370)), _e373));
    let _e376 = body;
    if (_e376 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e381 = unnamed_1.fogData[49i][1u];
    let _e384 = q_4[1u];
    q_4[1u] = (_e384 - (0.1f * _e381));
    let _e387 = body;
    let _e388 = q_4;
    let _e390 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e388 * 0.62f), 0f);
    left = (_e387 - (0.7f * (1f - _e390.x)));
    let _e395 = left;
    if (_e395 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e397 = (*detail);
    if (_e397 > 0i) {
        let _e399 = (*detail);
        if (_e399 > 1i) {
            let _e401 = q_4;
            let _e403 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e401 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_16 = (1f - _e403.y);
        } else {
            local_16 = 0.45f;
        }
        let _e406 = local_16;
        let _e408 = left;
        left = (_e408 - (0.3f * _e406));
    }
    let _e413 = unnamed_1.fogData[6i][3u];
    let _e414 = left;
    let _e421 = unnamed_1.fogData[49i][0u];
    let _e424 = h_2;
    density = ((_e413 * clamp((7f * _e414), 0f, 1f)) * mix((0.6f - (0.35f * _e421)), 1f, smoothstep(0f, 0.3f, _e424)));
    let _e428 = density;
    let _e433 = unnamed_1.fogData[6i][3u];
    let _e437 = unnamed_1.fogData[6i][1u];
    let _e439 = top;
    let _e440 = h_2;
    let _e443 = place;
    return vec2<f32>(max(_e428, 0f), (((_e433 * _e437) * (_e439 - _e440)) * _e443));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_2: ptr<function, f32>, c_4: ptr<function, f32>) -> f32 {
    var d_1: f32;

    let _e219 = (*g_2);
    let _e220 = (*g_2);
    let _e223 = (*g_2);
    let _e225 = (*c_4);
    d_1 = ((1f + (_e219 * _e220)) - ((2f * _e223) * _e225));
    let _e228 = (*g_2);
    let _e229 = (*g_2);
    let _e232 = d_1;
    let _e234 = d_1;
    return ((1f - (_e228 * _e229)) / ((12.566371f * _e232) * sqrt(_e234)));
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

    let _e269 = unnamed_1.fogData[1i];
    let _e273 = unnamed_1.fogData[1i];
    if (dot(_e269.xyz, _e273.xyz) > 0.000000000001f) {
        let _e279 = unnamed_1.fogData[1i];
        local_17 = normalize(_e279.xyz);
    } else {
        local_17 = vec3<f32>(0f, 0f, 0f);
    }
    let _e282 = local_17;
    l_3 = _e282;
    let _e286 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e286)));
    let _e290 = (*ray_5);
    let _e291 = l_3;
    facing = dot(_e290, _e291);
    let _e294 = l_3[1u];
    if (_e294 > 0f) {
        let _e299 = unnamed_1.fogData[4i][0u];
        let _e303 = unnamed_1.fogData[48i];
        let _e307 = l_3[1u];
        local_18 = ((_e303.xyz * (3.1415927f * _e299)) * smoothstep(0f, 0.02f, _e307));
    } else {
        local_18 = vec3<f32>(0f, 0f, 0f);
    }
    let _e310 = local_18;
    sun_1 = _e310;
    let _e312 = (*span)[1u];
    let _e314 = (*span)[0u];
    reach = (_e312 - _e314);
    let _e317 = (*span)[1u];
    let _e319 = (*span)[0u];
    let _e321 = (*span)[1u];
    ratio_1 = clamp((_e317 / max(_e319, (0.02f * _e321))), 1.01f, 50f);
    let _e327 = (*span)[0u];
    let _e328 = reach;
    let _e329 = ratio_1;
    behind = (_e327 - (_e328 / (_e329 - 1f)));
    let _e333 = ratio_1;
    let _e334 = steps;
    grow = (pow(_e333, (1f / _e334)) - 1f);
    let _e339 = (*span)[0u];
    let _e340 = (*offset);
    let _e342 = (*span)[0u];
    let _e343 = behind;
    let _e346 = grow;
    t_2 = (_e339 + ((_e340 * (_e342 - _e343)) * _e346));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_86 = 0.78f;
    let _e349 = facing;
    param_87 = _e349;
    let _e350 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_86), (&param_87));
    param_88 = -0.25f;
    let _e352 = facing;
    param_89 = _e352;
    let _e353 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_88), (&param_89));
    param_90 = 0.4f;
    let _e356 = facing;
    param_91 = _e356;
    let _e357 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_90), (&param_91));
    param_92 = -0.12f;
    let _e359 = facing;
    param_93 = _e359;
    let _e360 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_92), (&param_93));
    round_ = vec3<f32>(((0.68f * _e350) + (0.32f * _e353)), ((0.68f * _e357) + (0.32f * _e360)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e364 = k_2;
        if (_e364 < 640i) {
            let _e366 = t_2;
            let _e368 = (*span)[1u];
            let _e370 = clear;
            if ((_e366 >= _e368) || (_e370 < 0.01f)) {
                break;
            }
            let _e373 = t_2;
            let _e374 = behind;
            let _e376 = grow;
            dt = ((_e373 - _e374) * _e376);
            let _e378 = (*eye_1);
            let _e379 = (*ray_5);
            let _e380 = t_2;
            p_12 = (_e378 + (_e379 * _e380));
            let _e383 = inside_3;
            if (_e383 == 0i) {
                let _e385 = p_12;
                param_94 = _e385;
                param_95 = 0i;
                let _e386 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_94), (&param_95));
                if (_e386.x <= 0f) {
                    let _e389 = dt;
                    let _e390 = t_2;
                    t_2 = (_e390 + _e389);
                } else {
                    inside_3 = 8i;
                    let _e392 = t_2;
                    let _e393 = dt;
                    let _e397 = (*span)[0u];
                    let _e398 = (*offset);
                    let _e400 = dt;
                    t_2 = max((_e392 - (0.75f * _e393)), (_e397 + ((_e398 * 0.25f) * _e400)));
                }
                continue;
            }
            let _e404 = dt;
            let _e407 = (*span)[1u];
            let _e408 = t_2;
            dt = min((0.25f * _e404), (_e407 - _e408));
            let _e411 = t_2;
            let _e412 = behind;
            let _e415 = grow;
            let _e417 = t_2;
            t_2 = (_e417 + ((0.25f * (_e411 - _e412)) * _e415));
            let _e419 = p_12;
            param_96 = _e419;
            param_97 = 2i;
            let _e420 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_96), (&param_97));
            here = _e420;
            let _e422 = here[0u];
            density_1 = _e422;
            let _e423 = density_1;
            if (_e423 > 0f) {
                local_19 = 8i;
            } else {
                let _e425 = inside_3;
                local_19 = (_e425 - 1i);
            }
            let _e427 = local_19;
            inside_3 = _e427;
            let _e428 = density_1;
            if (_e428 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e433 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e433);
            let _e436 = sun_1[0u];
            let _e438 = sun_1[1u];
            let _e441 = sun_1[2u];
            if (((_e436 + _e438) + _e441) > 0f) {
                n_3 = 0i;
                loop {
                    let _e444 = n_3;
                    if (_e444 < 6i) {
                        let _e446 = p_12;
                        let _e447 = l_3;
                        let _e448 = at_7;
                        let _e449 = stride;
                        let _e454 = n_3;
                        param_98 = (_e446 + (_e447 * (_e448 + (0.5f * _e449))));
                        param_99 = select(1i, 2i, (_e454 < 2i));
                        let _e457 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_98), (&param_99));
                        let _e459 = stride;
                        let _e461 = depth_2;
                        depth_2 = (_e461 + (_e457.x * _e459));
                        let _e463 = stride;
                        let _e464 = at_7;
                        at_7 = (_e464 + _e463);
                        let _e466 = stride;
                        stride = (_e466 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e468 = n_3;
                        n_3 = (_e468 + 1i);
                    }
                }
            }
            let _e470 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e470))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e475 = sun_1;
            let _e476 = beam;
            let _e477 = round_;
            lit_2 = (_e475 * dot(_e476, _e477));
            let _e482 = unnamed_1.fogData[5i];
            let _e486 = unnamed_1.fogData[52i];
            let _e490 = here[1u];
            let _e496 = lit_2;
            lit_2 = (_e496 + ((_e482.xyz + _e486.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e490))))));
            let _e498 = density_1;
            let _e500 = dt;
            pass_ = exp((-(_e498) * _e500));
            let _e503 = clear;
            let _e504 = pass_;
            share_2 = (_e503 * (1f - _e504));
            let _e507 = share_2;
            let _e508 = lit_2;
            let _e510 = light_1;
            light_1 = (_e510 + (_e508 * _e507));
            let _e512 = share_2;
            let _e513 = p_12;
            let _e514 = (*eye_1);
            let _e517 = far;
            far = (_e517 + (_e512 * distance(_e513, _e514)));
            let _e519 = pass_;
            let _e520 = clear;
            clear = (_e520 * _e519);
            continue;
        } else {
            break;
        }
        continuing {
            let _e522 = k_2;
            k_2 = (_e522 + 1i);
        }
    }
    let _e524 = clear;
    cover_1 = (1f - _e524);
    let _e526 = cover_1;
    if (_e526 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e528 = far;
    let _e529 = cover_1;
    let _e534 = unnamed_1.fogData[49i][2u];
    away = ((_e528 / _e529) / _e534);
    let _e536 = away;
    let _e538 = away;
    let _e541 = away;
    seen_2 = (exp(((-6f * _e536) * _e538)) * (1f - smoothstep(0.75f, 1f, _e541)));
    let _e545 = light_1;
    let _e546 = seen_2;
    let _e547 = (_e545 * _e546);
    let _e548 = cover_1;
    let _e549 = seen_2;
    return vec4<f32>(_e547.x, _e547.y, _e547.z, (1f - (_e548 * _e549)));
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

    let _e229 = textureDimensions(cloudImageTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e229));
    let _e232 = (*uv_5);
    let _e233 = size_1;
    at_8 = ((_e232 * _e233) - vec2(0.5f));
    let _e237 = at_8;
    f_4 = fract(_e237);
    let _e239 = f_4;
    let _e240 = at_8;
    at_8 = (_e240 - _e239);
    let _e242 = f_4;
    g_3 = (vec2(1f) - _e242);
    let _e245 = g_3;
    let _e246 = g_3;
    let _e248 = g_3;
    a_5 = (((_e245 * _e246) * _e248) / vec2(6f));
    let _e252 = f_4;
    let _e254 = f_4;
    let _e256 = f_4;
    b = (vec2(0.6666667f) - (((_e252 * 0.5f) * _e254) * (vec2(2f) - _e256)));
    let _e262 = f_4;
    let _e263 = f_4;
    let _e265 = f_4;
    d_2 = (((_e262 * _e263) * _e265) / vec2(6f));
    let _e269 = a_5;
    let _e272 = b;
    let _e274 = d_2;
    c_5 = (((vec2(1f) - _e269) - _e272) - _e274);
    let _e276 = a_5;
    let _e277 = b;
    low = (_e276 + _e277);
    let _e279 = c_5;
    let _e280 = d_2;
    high = (_e279 + _e280);
    let _e282 = at_8;
    let _e285 = b;
    let _e286 = low;
    let _e289 = size_1;
    first_3 = (((_e282 - vec2(0.5f)) + (_e285 / _e286)) / _e289);
    let _e291 = at_8;
    let _e294 = d_2;
    let _e295 = high;
    let _e298 = size_1;
    second = (((_e291 + vec2(1.5f)) + (_e294 / _e295)) / _e298);
    let _e301 = low[1u];
    let _e303 = low[0u];
    let _e304 = first_3;
    let _e305 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e304, 0f);
    let _e308 = high[0u];
    let _e310 = second[0u];
    let _e312 = first_3[1u];
    let _e314 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e310, _e312), 0f);
    let _e319 = high[1u];
    let _e321 = low[0u];
    let _e323 = first_3[0u];
    let _e325 = second[1u];
    let _e327 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e323, _e325), 0f);
    let _e330 = high[0u];
    let _e331 = second;
    let _e332 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e331, 0f);
    return ((((_e305 * _e303) + (_e314 * _e308)) * _e301) + (((_e327 * _e321) + (_e332 * _e330)) * _e319));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_20: vec2<f32>;
    var a_6: f32;
    var b_1: f32;

    let _e226 = unnamed_1.fogData[6i][0u];
    let _e228 = (*eye_2)[1u];
    low_1 = (_e226 - _e228);
    let _e230 = low_1;
    let _e234 = unnamed_1.fogData[6i][1u];
    high_1 = (_e230 + _e234);
    let _e237 = (*ray_6)[1u];
    if (abs(_e237) < 0.00001f) {
        let _e240 = low_1;
        let _e242 = high_1;
        if ((_e240 < 0f) && (_e242 > 0f)) {
            let _e248 = unnamed_1.fogData[49i][2u];
            local_20 = vec2<f32>(0f, _e248);
        } else {
            local_20 = vec2<f32>(0f, 0f);
        }
        let _e250 = local_20;
        return _e250;
    }
    let _e251 = low_1;
    let _e253 = (*ray_6)[1u];
    a_6 = (_e251 / _e253);
    let _e255 = high_1;
    let _e257 = (*ray_6)[1u];
    b_1 = (_e255 / _e257);
    let _e259 = a_6;
    let _e260 = b_1;
    let _e263 = a_6;
    let _e264 = b_1;
    let _e269 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e259, _e260), 0f), min(max(_e263, _e264), _e269));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_100: vec2<f32>;
    var param_101: vec2<f32>;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;

    let _e223 = (*p_13);
    q_5 = floor(_e223);
    let _e225 = (*p_13);
    f_5 = fract(_e225);
    let _e227 = f_5;
    let _e228 = f_5;
    let _e230 = f_5;
    f_5 = ((_e227 * _e228) * (vec2(3f) - (_e230 * 2f)));
    let _e235 = q_5;
    param_100 = _e235;
    let _e236 = hash21_u0028_vf2_u003b((&param_100));
    let _e237 = q_5;
    param_101 = (_e237 + vec2<f32>(1f, 0f));
    let _e239 = hash21_u0028_vf2_u003b((&param_101));
    let _e241 = f_5[0u];
    let _e243 = q_5;
    param_102 = (_e243 + vec2<f32>(0f, 1f));
    let _e245 = hash21_u0028_vf2_u003b((&param_102));
    let _e246 = q_5;
    param_103 = (_e246 + vec2<f32>(1f, 1f));
    let _e248 = hash21_u0028_vf2_u003b((&param_103));
    let _e250 = f_5[0u];
    let _e253 = f_5[1u];
    return mix(mix(_e236, _e239, _e241), mix(_e245, _e248, _e250), _e253);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e218 = (*v);
    let _e219 = (*q_6);
    let _e221 = (*q_6);
    let _e223 = (*v);
    let _e226 = (*q_6)[3u];
    let _e227 = (*v);
    return (_e218 + (cross(_e219.xyz, (cross(_e221.xyz, _e223) + (_e227 * _e226))) * 2f));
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

    let _e233 = (*v_1);
    let _e239 = unnamed_1.fogData[((8i + (5i * _e233)) + 0i)];
    sphere = _e239;
    let _e240 = (*v_1);
    let _e246 = unnamed_1.fogData[((8i + (5i * _e240)) + 2i)];
    motion = _e246;
    let _e247 = (*v_1);
    let _e253 = unnamed_1.fogData[((8i + (5i * _e247)) + 4i)];
    box = _e253;
    let _e254 = (*p_14);
    let _e255 = sphere;
    local_21 = (_e254 - _e255.xyz);
    let _e258 = local_21;
    let _e259 = local_21;
    let _e262 = sphere[3u];
    let _e264 = sphere[3u];
    r2_1 = (dot(_e258, _e259) / (_e262 * _e264));
    let _e267 = (*v_1);
    let _e274 = unnamed_1.fogData[((8i + (5i * _e267)) + 1i)][3u];
    density_2 = _e274;
    let _e275 = r2_1;
    let _e277 = density_2;
    if ((_e275 >= 1f) || (_e277 <= 0f)) {
        return 0f;
    }
    let _e281 = box[0u];
    if (_e281 > 0f) {
        let _e283 = box;
        let _e285 = (*v_1);
        let _e291 = unnamed_1.fogData[((8i + (5i * _e285)) + 3i)];
        param_104 = _e291;
        let _e292 = local_21;
        param_105 = _e292;
        let _e293 = turn_u0028_vf4_u003b_vf3_u003b((&param_104), (&param_105));
        inside_4 = (_e283.xyz - abs(_e293));
        let _e296 = inside_4;
        if any((_e296 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e299 = box;
        let _e302 = box[3u];
        let _e307 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e299.xyz, vec3(_e302)), vec3(0.000001f)), _e307);
        let _e310 = edge_2[0u];
        let _e312 = edge_2[1u];
        let _e315 = edge_2[2u];
        let _e317 = density_2;
        density_2 = (_e317 * ((_e310 * _e312) * _e315));
    } else {
        let _e319 = r2_1;
        let _e321 = r2_1;
        let _e324 = density_2;
        density_2 = (_e324 * ((1f - _e319) * (1f - _e321)));
    }
    let _e327 = motion[3u];
    if (_e327 > 0f) {
        let _e329 = local_21;
        let _e330 = motion;
        let _e332 = (*time_2);
        let _e336 = sphere[3u];
        w = ((_e329 - (_e330.xyz * _e332)) * (3f / _e336));
        let _e339 = w;
        param_106 = (_e339.xz + vec2(1.7f));
        let _e343 = noise2_u0028_vf2_u003b((&param_106));
        let _e344 = w;
        param_107 = ((_e344.xy * 1.3f) + vec2(4.1f));
        let _e349 = noise2_u0028_vf2_u003b((&param_107));
        billow = (0.5f * (_e343 + _e349));
        let _e352 = billow;
        let _e356 = motion[3u];
        let _e358 = density_2;
        density_2 = (_e358 * mix(1f, (0.3f + (1.4f * _e352)), _e356));
    }
    let _e360 = density_2;
    return _e360;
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

    let _e231 = (*v_2);
    let _e237 = unnamed_1.fogData[((8i + (5i * _e231)) + 4i)];
    size_2 = _e237.xyz;
    let _e239 = (*v_2);
    let _e243 = (*eye_3);
    let _e244 = (*v_2);
    let _e250 = unnamed_1.fogData[((8i + (5i * _e244)) + 0i)];
    let _e255 = unnamed_1.fogData[((8i + (5i * _e239)) + 3i)];
    param_108 = _e255;
    param_109 = (_e243 - _e250.xyz);
    let _e256 = turn_u0028_vf4_u003b_vf3_u003b((&param_108), (&param_109));
    from_ = _e256;
    let _e257 = (*v_2);
    let _e263 = unnamed_1.fogData[((8i + (5i * _e257)) + 3i)];
    param_110 = _e263;
    let _e264 = (*ray_7);
    param_111 = _e264;
    let _e265 = turn_u0028_vf4_u003b_vf3_u003b((&param_110), (&param_111));
    along_1 = _e265;
    let _e266 = along_1;
    let _e267 = along_1;
    along_1 = select(_e266, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e267) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e271 = size_2;
    let _e273 = from_;
    let _e275 = along_1;
    a_7 = ((-(_e271) - _e273) / _e275);
    let _e277 = size_2;
    let _e278 = from_;
    let _e280 = along_1;
    b_2 = ((_e277 - _e278) / _e280);
    let _e282 = a_7;
    let _e283 = b_2;
    near = min(_e282, _e283);
    let _e285 = a_7;
    let _e286 = b_2;
    far_1 = max(_e285, _e286);
    let _e289 = near[0u];
    let _e291 = near[1u];
    let _e294 = near[2u];
    let _e298 = far_1[0u];
    let _e300 = far_1[1u];
    let _e303 = far_1[2u];
    let _e304 = (*limit_1);
    return vec2<f32>(max(max(_e289, _e291), max(_e294, 0f)), min(min(_e298, _e300), min(_e303, _e304)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_3: i32;
    var part_1: vec2<f32>;
    var param_112: i32;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;

    let _e227 = (*limit_2);
    span_1 = vec2<f32>(_e227, 0f);
    v_3 = 0i;
    loop {
        let _e229 = v_3;
        if (_e229 < 8i) {
            let _e231 = v_3;
            let _e232 = (*volumes);
            if (_e231 >= _e232) {
                break;
            }
            let _e234 = v_3;
            let _e241 = unnamed_1.fogData[((8i + (5i * _e234)) + 4i)][0u];
            if (_e241 <= 0f) {
                continue;
            }
            let _e243 = v_3;
            param_112 = _e243;
            let _e244 = (*eye_4);
            param_113 = _e244;
            let _e245 = (*ray_8);
            param_114 = _e245;
            let _e246 = (*limit_2);
            param_115 = _e246;
            let _e247 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_112), (&param_113), (&param_114), (&param_115));
            part_1 = _e247;
            let _e249 = part_1[1u];
            let _e251 = part_1[0u];
            if (_e249 > _e251) {
                let _e254 = span_1[0u];
                let _e256 = part_1[0u];
                let _e259 = span_1[1u];
                let _e261 = part_1[1u];
                span_1 = vec2<f32>(min(_e254, _e256), max(_e259, _e261));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e264 = v_3;
            v_3 = (_e264 + 1i);
        }
    }
    let _e266 = span_1;
    return _e266;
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

    let _e230 = unnamed_1.fogData[3i][1u];
    k_3 = _e230;
    let _e232 = (*eye_5)[1u];
    let _e236 = unnamed_1.fogData[3i][0u];
    from_1 = (_e232 - _e236);
    let _e239 = (*ray_9)[1u];
    let _e240 = (*t_3);
    rise = (_e239 * _e240);
    let _e242 = from_1;
    let _e243 = rise;
    to = (_e242 + _e243);
    let _e245 = rise;
    let _e247 = k_3;
    if ((abs(_e245) * _e247) < 0.01f) {
        let _e253 = unnamed_1.fogData[2i][3u];
        let _e254 = k_3;
        let _e256 = from_1;
        let _e257 = rise;
        let _e264 = (*t_3);
        return ((_e253 * exp((-(_e254) * max((_e256 + (0.5f * _e257)), 0f)))) * _e264);
    }
    let _e266 = from_1;
    if (_e266 > 0f) {
        let _e268 = k_3;
        let _e270 = from_1;
        let _e274 = k_3;
        local_22 = ((1f - exp((-(_e268) * _e270))) / _e274);
    } else {
        let _e276 = from_1;
        local_22 = _e276;
    }
    let _e277 = local_22;
    a_8 = _e277;
    let _e278 = to;
    if (_e278 > 0f) {
        let _e280 = k_3;
        let _e282 = to;
        let _e286 = k_3;
        local_23 = ((1f - exp((-(_e280) * _e282))) / _e286);
    } else {
        let _e288 = to;
        local_23 = _e288;
    }
    let _e289 = local_23;
    b_3 = _e289;
    let _e293 = unnamed_1.fogData[2i][3u];
    let _e294 = b_3;
    let _e295 = a_8;
    let _e299 = (*ray_9)[1u];
    return ((_e293 * (_e294 - _e295)) / _e299);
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

    let _e234 = (*axis);
    let _e235 = (*ray_10);
    along_2 = dot(_e234, _e235);
    let _e237 = (*axis);
    let _e238 = (*from_2);
    start = dot(_e237, _e238);
    let _e240 = (*cosine);
    let _e241 = (*cosine);
    c2_ = (_e240 * _e241);
    let _e243 = along_2;
    let _e244 = along_2;
    let _e246 = c2_;
    a_9 = ((_e243 * _e244) - _e246);
    let _e248 = along_2;
    let _e249 = start;
    let _e251 = c2_;
    let _e252 = (*ray_10);
    let _e253 = (*from_2);
    b_4 = ((_e248 * _e249) - (_e251 * dot(_e252, _e253)));
    let _e257 = start;
    let _e258 = start;
    let _e260 = c2_;
    let _e261 = (*from_2);
    let _e262 = (*from_2);
    c_6 = ((_e257 * _e258) - (_e260 * dot(_e261, _e262)));
    let _e266 = a_9;
    if (abs(_e266) < 0.00001f) {
        let _e269 = a_9;
        a_9 = select(0.00001f, -0.00001f, (_e269 < 0f));
    }
    let _e272 = b_4;
    let _e273 = b_4;
    let _e275 = a_9;
    let _e276 = c_6;
    root = ((_e272 * _e273) - (_e275 * _e276));
    let _e279 = root;
    if (_e279 <= 0f) {
        let _e281 = a_9;
        let _e283 = (*span_2);
        return select(_e283, vec2<f32>(1f, 0f), vec2((_e281 < 0f)));
    }
    let _e286 = root;
    root = sqrt(_e286);
    let _e288 = b_4;
    let _e290 = root;
    let _e292 = a_9;
    first_4 = ((-(_e288) - _e290) / _e292);
    let _e294 = b_4;
    let _e296 = root;
    let _e298 = a_9;
    second_1 = ((-(_e294) + _e296) / _e298);
    let _e300 = first_4;
    let _e301 = second_1;
    lo_1 = min(_e300, _e301);
    let _e303 = first_4;
    let _e304 = second_1;
    hi_1 = max(_e303, _e304);
    let _e306 = a_9;
    if (_e306 < 0f) {
        let _e308 = start;
        let _e309 = along_2;
        let _e311 = lo_1;
        let _e312 = hi_1;
        if ((_e308 + ((_e309 * 0.5f) * (_e311 + _e312))) > 0f) {
            let _e318 = (*span_2)[0u];
            let _e319 = lo_1;
            let _e322 = (*span_2)[1u];
            let _e323 = hi_1;
            local_24 = vec2<f32>(max(_e318, _e319), min(_e322, _e323));
        } else {
            local_24 = vec2<f32>(1f, 0f);
        }
        let _e326 = local_24;
        return _e326;
    }
    let _e327 = along_2;
    if (_e327 > 0f) {
        let _e330 = (*span_2)[0u];
        let _e331 = hi_1;
        let _e334 = (*span_2)[1u];
        local_25 = vec2<f32>(max(_e330, _e331), _e334);
    } else {
        let _e337 = (*span_2)[0u];
        let _e339 = (*span_2)[1u];
        let _e340 = lo_1;
        local_25 = vec2<f32>(_e337, min(_e339, _e340));
    }
    let _e343 = local_25;
    return _e343;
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
    var phi_3573_: bool;
    var phi_4126_: bool;

    let _e335 = unnamed.localLights[1i];
    grid_1 = _e335;
    let _e338 = unnamed.localLights[2i];
    slices_1 = _e338;
    let _e342 = unnamed_1.fogData[3i][2u];
    g_4 = _e342;
    let _e346 = unnamed_1.fogData[3i][1u];
    k_4 = _e346;
    let _e348 = (*eye_6)[1u];
    let _e352 = unnamed_1.fogData[3i][0u];
    low_2 = (_e348 - _e352);
    let _e354 = low_2;
    if (_e354 > 0f) {
        let _e356 = k_4;
        let _e358 = low_2;
        let _e362 = k_4;
        local_26 = ((1f - exp((-(_e356) * _e358))) / _e362);
    } else {
        let _e364 = low_2;
        local_26 = _e364;
    }
    let _e365 = local_26;
    below = _e365;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e369 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e369) / 2i)), 8i, 40i);
    let _e377 = unnamed.localLights[0i][0u];
    few = (_e377 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e379 = slice_1;
        let _e380 = few;
        if _e380 {
            local_27 = 1i;
        } else {
            let _e382 = grid_1[2u];
            local_27 = i32(_e382);
        }
        let _e384 = local_27;
        if (_e379 < _e384) {
            first_5 = 0i;
            let _e389 = unnamed.localLights[0i][0u];
            count_3 = i32(_e389);
            let _e391 = few;
            if !(_e391) {
                let _e393 = slice_1;
                let _e394 = (_e393 > 0i);
                phi_3573_ = _e394;
                if _e394 {
                    let _e396 = slices_1[0u];
                    let _e397 = slice_1;
                    let _e400 = slices_1[1u];
                    let _e404 = (*limit_3);
                    phi_3573_ = ((_e396 * exp((f32(_e397) / _e400))) > _e404);
                }
                let _e407 = phi_3573_;
                if _e407 {
                    break;
                }
                let _e408 = slice_1;
                let _e410 = grid_1[1u];
                let _e414 = (*tile_3)[1u];
                let _e417 = grid_1[0u];
                let _e421 = (*tile_3)[0u];
                cluster_1 = ((((_e408 * i32(_e410)) + _e414) * i32(_e417)) + _e421);
                let _e424 = grid_1[3u];
                let _e426 = cluster_1;
                param_116 = (i32(_e424) + (_e426 / 2i));
                let _e429 = lightTexel_u0028_i1_u003b((&param_116));
                ranges_1 = _e429;
                let _e430 = cluster_1;
                if ((_e430 & 1i) == 0i) {
                    let _e433 = ranges_1;
                    local_28 = _e433.xy;
                } else {
                    let _e435 = ranges_1;
                    local_28 = _e435.zw;
                }
                let _e437 = local_28;
                entry_1 = _e437;
                let _e439 = entry_1[0u];
                first_5 = i32(_e439);
                let _e442 = entry_1[1u];
                count_3 = i32(_e442);
            }
            m = 0i;
            loop {
                let _e444 = m;
                let _e445 = count_3;
                if (_e444 < _e445) {
                    let _e447 = first_5;
                    let _e448 = m;
                    item_1 = (_e447 + _e448);
                    let _e450 = few;
                    if _e450 {
                        let _e451 = item_1;
                        local_29 = _e451;
                    } else {
                        let _e453 = slices_1[2u];
                        let _e455 = item_1;
                        param_117 = (i32(_e453) + (_e455 / 4i));
                        let _e458 = lightTexel_u0028_i1_u003b((&param_117));
                        let _e459 = item_1;
                        let _e460 = (_e459 & 3i);
                        local_29 = i32(select(select(select(_e458[0i], _e458[1i], (1i == _e460)), _e458[2i], (2i == _e460)), _e458[3i], (3i == _e460)));
                    }
                    let _e476 = local_29;
                    i_6 = _e476;
                    let _e477 = i_6;
                    param_118 = (4i * _e477);
                    let _e479 = lightTexel_u0028_i1_u003b((&param_118));
                    source_1 = _e479;
                    let _e480 = (*eye_6);
                    let _e481 = source_1;
                    from_3 = (_e480 - _e481.xyz);
                    let _e484 = from_3;
                    let _e485 = (*ray_11);
                    middle = -(dot(_e484, _e485));
                    let _e489 = source_1[3u];
                    let _e491 = source_1[3u];
                    r2_2 = (_e489 * _e491);
                    let _e493 = from_3;
                    let _e494 = from_3;
                    let _e496 = middle;
                    let _e497 = middle;
                    near2_ = max((dot(_e493, _e494) - (_e496 * _e497)), 0f);
                    let _e501 = near2_;
                    let _e502 = r2_2;
                    if (_e501 >= _e502) {
                        continue;
                    }
                    let _e504 = r2_2;
                    let _e505 = near2_;
                    reach_1 = sqrt((_e504 - _e505));
                    let _e508 = middle;
                    let _e509 = reach_1;
                    let _e512 = middle;
                    let _e513 = reach_1;
                    let _e515 = (*limit_3);
                    span_3 = vec2<f32>(max((_e508 - _e509), 0f), min((_e512 + _e513), _e515));
                    let _e519 = span_3[1u];
                    let _e521 = span_3[0u];
                    if (_e519 <= _e521) {
                        continue;
                    }
                    let _e523 = few;
                    if !(_e523) {
                        let _e526 = span_3[0u];
                        let _e528 = span_3[1u];
                        enter = mix(_e526, _e528, 0.001f);
                        let _e530 = enter;
                        let _e532 = slices_1[0u];
                        if (_e530 <= _e532) {
                            local_30 = 0i;
                        } else {
                            let _e534 = enter;
                            let _e536 = slices_1[0u];
                            let _e540 = slices_1[1u];
                            local_30 = i32(floor((log((_e534 / _e536)) * _e540)));
                        }
                        let _e544 = local_30;
                        home = _e544;
                        let _e545 = home;
                        let _e546 = slice_1;
                        if (_e545 != _e546) {
                            continue;
                        }
                    }
                    let _e548 = i_6;
                    param_119 = ((4i * _e548) + 3i);
                    let _e551 = lightTexel_u0028_i1_u003b((&param_119));
                    settings_1 = _e551;
                    let _e552 = i_6;
                    param_120 = ((4i * _e552) + 1i);
                    let _e555 = lightTexel_u0028_i1_u003b((&param_120));
                    intensity_1 = _e555;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e557 = settings_1[2u];
                    if (_e557 <= 0f) {
                        continue;
                    }
                    let _e560 = intensity_1[3u];
                    spot = (_e560 > 0.5f);
                    let _e563 = intensity_1[3u];
                    if (abs((_e563 - 0.5f)) > 1f) {
                        let _e568 = grid_1[3u];
                        let _e570 = i_6;
                        let _e574 = unnamed.localLights[0i][0u];
                        param_121 = (i32(_e568) + (3i * (_e570 - i32(_e574))));
                        let _e579 = lightTexel_u0028_i1_u003b((&param_121));
                        local_31 = _e579.y;
                    } else {
                        local_31 = 0f;
                    }
                    let _e581 = local_31;
                    own = _e581;
                    let _e582 = spot;
                    if _e582 {
                        let _e583 = i_6;
                        param_122 = ((4i * _e583) + 2i);
                        let _e586 = lightTexel_u0028_i1_u003b((&param_122));
                        cone_1 = _e586;
                        let _e588 = cone_1[3u];
                        if (_e588 > 0f) {
                            let _e590 = span_3;
                            param_123 = _e590;
                            let _e591 = from_3;
                            param_124 = _e591;
                            let _e592 = (*ray_11);
                            param_125 = _e592;
                            let _e593 = cone_1;
                            param_126 = _e593.xyz;
                            let _e596 = cone_1[3u];
                            param_127 = _e596;
                            let _e597 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_123), (&param_124), (&param_125), (&param_126), (&param_127));
                            span_3 = _e597;
                        }
                        let _e599 = span_3[1u];
                        let _e601 = span_3[0u];
                        if (_e599 <= _e601) {
                            continue;
                        }
                    }
                    let _e603 = near2_;
                    h_3 = max(sqrt(_e603), 0.1f);
                    let _e607 = span_3[0u];
                    let _e608 = middle;
                    let _e610 = h_3;
                    a_10 = atan(((_e607 - _e608) / _e610));
                    let _e614 = span_3[1u];
                    let _e615 = middle;
                    let _e617 = h_3;
                    b_5 = atan(((_e614 - _e615) / _e617));
                    let _e620 = a_10;
                    let _e621 = b_5;
                    center_1 = tan((0.5f * (_e620 + _e621)));
                    let _e625 = b_5;
                    let _e626 = a_10;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e625 - _e626))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e632 = settings_1[1u];
                    if (_e632 > 0.5f) {
                        let _e634 = taps;
                        local_32 = (5i + _e634);
                    } else {
                        local_32 = 5i;
                    }
                    let _e636 = local_32;
                    last = _e636;
                    n_4 = 0i;
                    loop {
                        let _e637 = n_4;
                        let _e638 = last;
                        if (_e637 < _e638) {
                            let _e640 = n_4;
                            if (_e640 == 2i) {
                                local_33 = 0f;
                            } else {
                                let _e642 = n_4;
                                if (_e642 == 0i) {
                                    let _e645 = sides[1u];
                                    local_34 = -(_e645);
                                } else {
                                    let _e647 = n_4;
                                    if (_e647 == 1i) {
                                        let _e650 = sides[0u];
                                        local_35 = -(_e650);
                                    } else {
                                        let _e652 = n_4;
                                        if (_e652 == 3i) {
                                            let _e655 = sides[0u];
                                            local_36 = _e655;
                                        } else {
                                            let _e657 = sides[1u];
                                            local_36 = _e657;
                                        }
                                        let _e658 = local_36;
                                        local_35 = _e658;
                                    }
                                    let _e659 = local_35;
                                    local_34 = _e659;
                                }
                                let _e660 = local_34;
                                local_33 = _e660;
                            }
                            let _e661 = local_33;
                            side_3 = _e661;
                            let _e662 = n_4;
                            if (_e662 >= 5i) {
                                let _e664 = b_5;
                                let _e665 = a_10;
                                let _e667 = n_4;
                                let _e670 = (*offset_1);
                                let _e672 = taps;
                                side_3 = tan(((_e664 - _e665) * (((f32((_e667 - 5i)) + _e670) / f32(_e672)) - 0.5f)));
                            }
                            let _e678 = h_3;
                            let _e679 = center_1;
                            let _e680 = side_3;
                            let _e683 = center_1;
                            let _e684 = side_3;
                            x_2 = ((_e678 * (_e679 + _e680)) / (1f - (_e683 * _e684)));
                            let _e688 = middle;
                            let _e689 = x_2;
                            t_4 = (_e688 + _e689);
                            let _e691 = near2_;
                            let _e692 = x_2;
                            let _e693 = x_2;
                            d2_2 = max((_e691 + (_e692 * _e693)), 0.00000001f);
                            let _e697 = d2_2;
                            let _e698 = r2_2;
                            ratio_2 = min((_e697 / _e698), 1f);
                            let _e701 = x_2;
                            let _e703 = d2_2;
                            cosine_1 = (-(_e701) * inverseSqrt(_e703));
                            let _e706 = (*eye_6);
                            let _e707 = (*ray_11);
                            let _e708 = t_4;
                            p_15 = (_e706 + (_e707 * _e708));
                            let _e711 = ratio_2;
                            let _e712 = ratio_2;
                            let _e715 = ratio_2;
                            let _e716 = ratio_2;
                            let _e720 = h_3;
                            let _e721 = h_3;
                            let _e723 = x_2;
                            let _e724 = x_2;
                            let _e728 = h_3;
                            let _e729 = d2_2;
                            light_2 = ((((1f - (_e711 * _e712)) * (1f - (_e715 * _e716))) * ((_e720 * _e721) + (_e723 * _e724))) / (_e728 * max(_e729, 0.01f)));
                            let _e733 = own;
                            if (_e733 != 0f) {
                                let _e735 = d2_2;
                                let _e737 = own;
                                let _e739 = light_2;
                                light_2 = (_e739 * pow(max(_e735, 0.0001f), _e737));
                            }
                            let _e741 = spot;
                            if _e741 {
                                let _e742 = cone_1;
                                let _e744 = p_15;
                                let _e745 = source_1;
                                let _e749 = d2_2;
                                angle_2 = (dot(_e742.xyz, (_e744 - _e745.xyz)) * inverseSqrt(_e749));
                                let _e753 = settings_1[0u];
                                let _e755 = cone_1[3u];
                                if (_e753 > _e755) {
                                    let _e758 = cone_1[3u];
                                    let _e760 = settings_1[0u];
                                    let _e761 = angle_2;
                                    local_37 = smoothstep(_e758, _e760, _e761);
                                } else {
                                    let _e764 = cone_1[3u];
                                    let _e765 = angle_2;
                                    local_37 = step(_e764, _e765);
                                }
                                let _e767 = local_37;
                                let _e768 = light_2;
                                light_2 = (_e768 * _e767);
                            }
                            let _e771 = p_15[1u];
                            let _e775 = unnamed_1.fogData[3i][0u];
                            high_2 = (_e771 - _e775);
                            let _e777 = k_4;
                            let _e779 = high_2;
                            thin = exp((-(_e777) * max(_e779, 0f)));
                            let _e786 = unnamed_1.fogData[2i][3u];
                            let _e787 = thin;
                            fog = (_e786 * _e787);
                            let _e789 = high_2;
                            let _e790 = low_2;
                            let _e793 = k_4;
                            if ((abs((_e789 - _e790)) * _e793) < 0.01f) {
                                let _e796 = (*eye_6);
                                param_128 = _e796;
                                let _e797 = (*ray_11);
                                param_129 = _e797;
                                let _e798 = t_4;
                                param_130 = _e798;
                                let _e799 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_128), (&param_129), (&param_130));
                                local_38 = _e799;
                            } else {
                                let _e803 = unnamed_1.fogData[2i][3u];
                                let _e804 = high_2;
                                if (_e804 > 0f) {
                                    let _e806 = thin;
                                    let _e808 = k_4;
                                    local_39 = ((1f - _e806) / _e808);
                                } else {
                                    let _e810 = high_2;
                                    local_39 = _e810;
                                }
                                let _e811 = local_39;
                                let _e812 = below;
                                let _e816 = (*ray_11)[1u];
                                local_38 = ((_e803 * (_e811 - _e812)) / _e816);
                            }
                            let _e818 = local_38;
                            depth_3 = _e818;
                            let _e819 = t_4;
                            let _e821 = (*cover_2)[0u];
                            let _e822 = (_e819 < _e821);
                            phi_4126_ = _e822;
                            if !(_e822) {
                                let _e824 = t_4;
                                let _e826 = (*cover_2)[1u];
                                phi_4126_ = (_e824 > _e826);
                            }
                            let _e829 = phi_4126_;
                            open = _e829;
                            let _e830 = (*rainHaze);
                            if (_e830 > 0f) {
                                let _e832 = open;
                                if _e832 {
                                    let _e833 = (*rainHaze);
                                    local_40 = _e833;
                                } else {
                                    let _e834 = (*rainHaze);
                                    let _e835 = p_15;
                                    param_131 = _e835;
                                    param_132 = 0i;
                                    let _e836 = airCover_u0028_vf3_u003b_i1_u003b((&param_131), (&param_132));
                                    local_40 = (_e834 * (1f - _e836));
                                }
                                let _e839 = local_40;
                                let _e840 = fog;
                                fog = (_e840 + _e839);
                            }
                            let _e842 = (*snowHaze);
                            if (_e842 > 0f) {
                                let _e844 = open;
                                if _e844 {
                                    let _e845 = (*snowHaze);
                                    local_41 = _e845;
                                } else {
                                    let _e846 = (*snowHaze);
                                    let _e847 = p_15;
                                    param_133 = _e847;
                                    param_134 = 1i;
                                    let _e848 = airCover_u0028_vf3_u003b_i1_u003b((&param_133), (&param_134));
                                    local_41 = (_e846 * (1f - _e848));
                                }
                                let _e851 = local_41;
                                let _e852 = fog;
                                fog = (_e852 + _e851);
                            }
                            let _e854 = t_4;
                            let _e856 = (*limit_3);
                            eighth = clamp(((8f * _e854) / _e856), 0f, 7.999f);
                            let _e859 = eighth;
                            part_2 = i32(_e859);
                            let _e861 = part_2;
                            if (_e861 == 0i) {
                                local_42 = 0f;
                            } else {
                                let _e863 = part_2;
                                if (_e863 <= 4i) {
                                    let _e865 = part_2;
                                    let _e868 = (*early)[(_e865 - 1i)];
                                    local_43 = _e868;
                                } else {
                                    let _e869 = part_2;
                                    let _e872 = (*late)[(_e869 - 5i)];
                                    local_43 = _e872;
                                }
                                let _e873 = local_43;
                                local_42 = _e873;
                            }
                            let _e874 = local_42;
                            before_1 = _e874;
                            let _e875 = part_2;
                            if (_e875 < 4i) {
                                let _e877 = part_2;
                                let _e879 = (*early)[_e877];
                                local_44 = _e879;
                            } else {
                                let _e880 = part_2;
                                let _e883 = (*late)[(_e880 - 4i)];
                                local_44 = _e883;
                            }
                            let _e884 = local_44;
                            after = _e884;
                            let _e885 = before_1;
                            let _e886 = after;
                            let _e887 = eighth;
                            thicker = mix(_e885, _e886, fract(_e887));
                            let _e890 = fog;
                            let _e891 = depth_3;
                            let _e893 = thicker;
                            let _e897 = g_4;
                            param_135 = _e897;
                            let _e898 = cosine_1;
                            param_136 = _e898;
                            let _e899 = phase_u0028_f1_u003b_f1_u003b((&param_135), (&param_136));
                            let _e901 = light_2;
                            light_2 = (_e901 * ((_e890 * exp((-(_e891) - _e893))) * _e899));
                            let _e903 = n_4;
                            if (_e903 < 5i) {
                                let _e905 = n_4;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e907 = indexable[_e905];
                                let _e908 = light_2;
                                let _e910 = total;
                                total = (_e910 + (_e907 * _e908));
                            } else {
                                let _e912 = light_2;
                                if (_e912 > 0f) {
                                    let _e914 = light_2;
                                    let _e915 = whole;
                                    whole = (_e915 + _e914);
                                    let _e917 = light_2;
                                    let _e918 = i_6;
                                    param_137 = _e918;
                                    let _e920 = settings_1[1u];
                                    param_138 = _e920;
                                    let _e922 = intensity_1[3u];
                                    param_139 = _e922;
                                    let _e923 = source_1;
                                    param_140 = _e923.xyz;
                                    let _e925 = p_15;
                                    param_141 = _e925;
                                    let _e926 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141));
                                    let _e928 = lit_3;
                                    lit_3 = (_e928 + (_e917 * _e926));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e930 = n_4;
                            n_4 = (_e930 + 1i);
                        }
                    }
                    let _e932 = whole;
                    if (_e932 > 0f) {
                        let _e934 = lit_3;
                        let _e935 = whole;
                        let _e937 = total;
                        total = (_e937 * (_e934 / _e935));
                    }
                    let _e939 = intensity_1;
                    let _e942 = settings_1[2u];
                    let _e944 = total;
                    let _e947 = b_5;
                    let _e948 = a_10;
                    let _e951 = sum_2;
                    sum_2 = (_e951 + ((((_e939.xyz * _e942) * _e944) * 0.5f) * (_e947 - _e948)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e953 = m;
                    m = (_e953 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e955 = slice_1;
            slice_1 = (_e955 + 1i);
        }
    }
    let _e960 = unnamed_1.fogData[4i][1u];
    let _e963 = unnamed_1.fogData[2i];
    let _e966 = sum_2;
    return ((_e963.xyz * _e960) * _e966);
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

    let _e239 = unnamed.rainMap[2i][2u];
    let _e243 = unnamed.rainMap[2i][3u];
    if ((_e239 + _e243) > 0.5f) {
        let _e246 = (*limit_4);
        return vec2<f32>(0f, _e246);
    }
    let _e251 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e251);
    let _e255 = unnamed.weatherData[2i];
    let _e260 = unnamed.weatherData[3i][3u];
    slant_1 = (_e255.xy / vec2(max(_e260, 0.001f)));
    let _e264 = (*limit_4);
    span_4 = vec2<f32>(_e264, 0f);
    i_7 = 0i;
    loop {
        let _e266 = i_7;
        if (_e266 < 8i) {
            let _e268 = i_7;
            let _e269 = count_4;
            if (_e268 >= _e269) {
                break;
            }
            let _e271 = i_7;
            let _e276 = unnamed.weatherData[(4i + (2i * _e271))];
            lo_2 = _e276.xyz;
            let _e278 = i_7;
            let _e283 = unnamed.weatherData[(5i + (2i * _e278))];
            hi_2 = _e283.xyz;
            let _e286 = lo_2[1u];
            let _e288 = (*eye_7)[1u];
            h_4 = (_e286 - _e288);
            let _e290 = h_4;
            edge_3 = (0.081f + (0.03f * _e290));
            let _e294 = (*ray_12)[1u];
            wider = (-0.03f * _e294);
            let _e296 = (*eye_7);
            let _e298 = slant_1;
            let _e299 = h_4;
            q_7 = (_e296.xz - (_e298 * _e299));
            let _e302 = (*ray_12);
            let _e304 = slant_1;
            let _e306 = (*ray_12)[1u];
            turn = (_e302.xz + (_e304 * _e306));
            let _e309 = q_7;
            let _e310 = lo_2;
            let _e312 = (_e309 - _e310.xz);
            let _e313 = hi_2;
            let _e315 = q_7;
            let _e316 = (_e313.xz - _e315);
            let _e322 = edge_3;
            at_9 = (vec4<f32>(_e312.x, _e312.y, _e316.x, _e316.y) + vec4(_e322));
            let _e325 = turn;
            let _e326 = turn;
            let _e327 = -(_e326);
            let _e333 = wider;
            by = (vec4<f32>(_e325.x, _e325.y, _e327.x, _e327.y) + vec4(_e333));
            let _e336 = (*limit_4);
            part_3 = vec2<f32>(0f, _e336);
            let _e339 = (*ray_12)[1u];
            if (abs(_e339) > 0.000001f) {
                let _e343 = (*ray_12)[1u];
                if (_e343 > 0f) {
                    let _e345 = (*limit_4);
                    let _e346 = h_4;
                    let _e348 = (*ray_12)[1u];
                    local_45 = vec2<f32>(0f, min(_e345, (_e346 / _e348)));
                } else {
                    let _e352 = h_4;
                    let _e354 = (*ray_12)[1u];
                    let _e357 = (*limit_4);
                    local_45 = vec2<f32>(max(0f, (_e352 / _e354)), _e357);
                }
                let _e359 = local_45;
                part_3 = _e359;
            } else {
                let _e360 = h_4;
                if (_e360 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e362 = k_5;
                if (_e362 < 4i) {
                    let _e364 = k_5;
                    let _e366 = by[_e364];
                    if (abs(_e366) > 0.000001f) {
                        let _e369 = k_5;
                        let _e371 = by[_e369];
                        if (_e371 > 0f) {
                            let _e374 = part_3[0u];
                            let _e375 = k_5;
                            let _e377 = at_9[_e375];
                            let _e379 = k_5;
                            let _e381 = by[_e379];
                            let _e385 = part_3[1u];
                            local_46 = vec2<f32>(max(_e374, (-(_e377) / _e381)), _e385);
                        } else {
                            let _e388 = part_3[0u];
                            let _e390 = part_3[1u];
                            let _e391 = k_5;
                            let _e393 = at_9[_e391];
                            let _e395 = k_5;
                            let _e397 = by[_e395];
                            local_46 = vec2<f32>(_e388, min(_e390, (-(_e393) / _e397)));
                        }
                        let _e401 = local_46;
                        part_3 = _e401;
                    } else {
                        let _e402 = k_5;
                        let _e404 = at_9[_e402];
                        if (_e404 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e407 = k_5;
                    k_5 = (_e407 + 1i);
                }
            }
            let _e410 = part_3[1u];
            let _e412 = part_3[0u];
            if (_e410 > _e412) {
                let _e415 = span_4[0u];
                let _e417 = part_3[0u];
                let _e420 = span_4[1u];
                let _e422 = part_3[1u];
                span_4 = vec2<f32>(min(_e415, _e417), max(_e420, _e422));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e425 = i_7;
            i_7 = (_e425 + 1i);
        }
    }
    let _e427 = span_4;
    return _e427;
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
    var phi_4344_: bool;
    var phi_4376_: bool;
    var phi_4394_: bool;
    var phi_4406_: bool;
    var phi_4438_: bool;
    var phi_4693_: bool;
    var phi_4854_: bool;

    let _e328 = unnamed_1.fogData[0i][3u];
    time_3 = _e328;
    let _e332 = unnamed_1.fogData[3i][2u];
    g_5 = _e332;
    let _e336 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e336), 1i);
    let _e342 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e342);
    let _e347 = unnamed_1.fogData[6i][1u];
    let _e348 = (_e347 > 0f);
    phi_4344_ = _e348;
    if _e348 {
        let _e352 = unnamed_1.fogData[7i][3u];
        phi_4344_ = (_e352 > 0f);
    }
    let _e355 = phi_4344_;
    clouds_2 = _e355;
    let _e356 = (*l_4);
    let _e357 = (*l_4);
    if (dot(_e356, _e357) > 0f) {
        let _e363 = unnamed_1.fogData[4i][0u];
        local_47 = _e363;
    } else {
        local_47 = 0f;
    }
    let _e364 = local_47;
    let _e366 = (*ray_13);
    let _e367 = (*l_4);
    let _e369 = g_5;
    param_142 = _e369;
    param_143 = dot(_e366, _e367);
    let _e370 = phase_u0028_f1_u003b_f1_u003b((&param_142), (&param_143));
    sunPhase = ((3.1415927f * _e364) * _e370);
    let _e372 = sunPhase;
    let _e373 = (_e372 > 0f);
    phi_4376_ = _e373;
    if _e373 {
        let _e376 = unnamed_1.fogData[48i];
        phi_4376_ = any((_e376.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e381 = phi_4376_;
    sunlit = _e381;
    let _e385 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e385);
    let _e390 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e390);
    let _e395 = unnamed_1.fogData[4i][1u];
    let _e396 = (_e395 > 0f);
    phi_4394_ = _e396;
    if _e396 {
        let _e400 = unnamed.localLights[0i][0u];
        phi_4394_ = (_e400 > 0.5f);
    }
    let _e403 = phi_4394_;
    lamps = _e403;
    let _e404 = lamps;
    phi_4406_ = _e404;
    if _e404 {
        let _e408 = unnamed_1.fogData[2i][3u];
        let _e409 = rainHaze_1;
        let _e411 = snowHaze_1;
        phi_4406_ = (((_e408 + _e409) + _e411) > 0f);
    }
    let _e415 = phi_4406_;
    halos = _e415;
    let _e416 = rainHaze_1;
    let _e417 = snowHaze_1;
    if ((_e416 + _e417) > 0f) {
        let _e420 = (*eye_8);
        param_144 = _e420;
        let _e421 = (*ray_13);
        param_145 = _e421;
        let _e422 = (*limit_5);
        param_146 = _e422;
        let _e423 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_144), (&param_145), (&param_146));
        local_48 = _e423;
    } else {
        let _e424 = (*limit_5);
        local_48 = vec2<f32>(_e424, 0f);
    }
    let _e426 = local_48;
    cover_3 = _e426;
    let _e427 = sunlit;
    let _e429 = volumes_1;
    let _e431 = (!(_e427) && (_e429 == 0i));
    phi_4438_ = _e431;
    if _e431 {
        let _e433 = cover_3[1u];
        let _e435 = cover_3[0u];
        phi_4438_ = (_e433 <= _e435);
    }
    let _e438 = phi_4438_;
    if _e438 {
        let _e439 = rainHaze_1;
        let _e440 = snowHaze_1;
        haze = (_e439 + _e440);
        let _e442 = (*eye_8);
        param_147 = _e442;
        let _e443 = (*ray_13);
        param_148 = _e443;
        let _e444 = (*limit_5);
        param_149 = _e444;
        let _e445 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_147), (&param_148), (&param_149));
        let _e447 = haze;
        let _e448 = (*limit_5);
        (*transmittance) = exp((-(_e445) - (_e447 * _e448)));
        let _e454 = unnamed_1.fogData[2i];
        let _e458 = unnamed_1.fogData[5i];
        let _e461 = (*transmittance);
        (*scattered) = ((_e454.xyz * _e458.xyz) * (1f - _e461));
        let _e464 = halos;
        if _e464 {
            let _e465 = haze;
            let _e466 = (*limit_5);
            let _e469 = haze;
            let _e470 = (*limit_5);
            let _e473 = (*eye_8);
            param_150 = _e473;
            let _e474 = (*ray_13);
            param_151 = _e474;
            let _e475 = (*limit_5);
            param_152 = _e475;
            let _e476 = (*offset_2);
            param_153 = _e476;
            let _e477 = (*tile_4);
            param_154 = _e477;
            let _e478 = rainHaze_1;
            param_155 = _e478;
            let _e479 = snowHaze_1;
            param_156 = _e479;
            let _e480 = cover_3;
            param_157 = _e480;
            param_158 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e465 * _e466));
            param_159 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e469 * _e470));
            let _e481 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155), (&param_156), (&param_157), (&param_158), (&param_159));
            let _e482 = (*scattered);
            (*scattered) = (_e482 + _e481);
        }
        return;
    }
    let _e484 = (*eye_8);
    param_160 = _e484;
    let _e485 = (*ray_13);
    param_161 = _e485;
    let _e486 = (*limit_5);
    param_162 = _e486;
    let _e487 = volumes_1;
    param_163 = _e487;
    let _e488 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_160), (&param_161), (&param_162), (&param_163));
    span_5 = _e488;
    let _e489 = (*limit_5);
    let _e490 = steps_1;
    even = (_e489 / f32(_e490));
    let _e494 = span_5[1u];
    let _e496 = span_5[0u];
    crossed = max((_e494 - _e496), 0f);
    let _e499 = crossed;
    let _e500 = (*limit_5);
    let _e504 = crossed;
    let _e506 = crossed;
    let _e507 = even;
    extra = (((0.5f * (1f - (_e499 / _e500))) * _e504) / (_e506 + _e507));
    let _e510 = extra;
    let _e512 = (*limit_5);
    sparse = ((1f - _e510) / _e512);
    let _e514 = crossed;
    if (_e514 > 0f) {
        let _e516 = sparse;
        let _e517 = extra;
        let _e518 = crossed;
        local_49 = (_e516 + (_e517 / _e518));
    } else {
        let _e521 = sparse;
        local_49 = _e521;
    }
    let _e522 = local_49;
    dense = _e522;
    let _e523 = crossed;
    if (_e523 > 0f) {
        let _e526 = span_5[0u];
        let _e527 = sparse;
        local_50 = (_e526 * _e527);
    } else {
        local_50 = 2f;
    }
    let _e529 = local_50;
    enter_1 = _e529;
    let _e530 = enter_1;
    let _e531 = crossed;
    let _e532 = dense;
    leave = (_e530 + (_e531 * _e532));
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e535 = k_6;
        if (_e535 < 256i) {
            let _e537 = k_6;
            let _e538 = steps_1;
            if (_e537 >= _e538) {
                break;
            }
            let _e540 = k_6;
            let _e542 = (*offset_2);
            let _e544 = steps_1;
            share_3 = ((f32(_e540) + _e542) / f32(_e544));
            let _e547 = share_3;
            let _e548 = sparse;
            t_5 = (_e547 / _e548);
            let _e550 = even;
            dt_1 = _e550;
            let _e551 = extra;
            if (_e551 > 0f) {
                let _e553 = share_3;
                let _e554 = enter_1;
                let _e556 = share_3;
                let _e557 = leave;
                within = ((_e553 >= _e554) && (_e556 < _e557));
                let _e560 = share_3;
                let _e561 = enter_1;
                if (_e560 >= _e561) {
                    let _e563 = within;
                    if _e563 {
                        let _e565 = span_5[0u];
                        let _e566 = share_3;
                        let _e567 = enter_1;
                        let _e569 = dense;
                        local_51 = (_e565 + ((_e566 - _e567) / _e569));
                    } else {
                        let _e573 = span_5[1u];
                        let _e574 = share_3;
                        let _e575 = leave;
                        let _e577 = sparse;
                        local_51 = (_e573 + ((_e574 - _e575) / _e577));
                    }
                    let _e580 = local_51;
                    t_5 = _e580;
                }
                let _e581 = steps_1;
                let _e583 = within;
                let _e584 = dense;
                let _e585 = sparse;
                dt_1 = (1f / (f32(_e581) * select(_e585, _e584, _e583)));
            }
            let _e589 = (*eye_8);
            let _e590 = (*ray_13);
            let _e591 = t_5;
            p_16 = (_e589 + (_e590 * _e591));
            let _e597 = unnamed_1.fogData[2i][3u];
            let _e601 = unnamed_1.fogData[3i][1u];
            let _e604 = p_16[1u];
            let _e608 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e597 * exp((-(_e601) * max((_e604 - _e608), 0f))));
            let _e614 = fog_1;
            base = _e614;
            let _e615 = t_5;
            let _e617 = cover_3[0u];
            let _e618 = (_e615 < _e617);
            phi_4693_ = _e618;
            if !(_e618) {
                let _e620 = t_5;
                let _e622 = cover_3[1u];
                phi_4693_ = (_e620 > _e622);
            }
            let _e625 = phi_4693_;
            open_1 = _e625;
            let _e626 = rainHaze_1;
            if (_e626 > 0f) {
                let _e628 = open_1;
                if _e628 {
                    let _e629 = rainHaze_1;
                    local_52 = _e629;
                } else {
                    let _e630 = rainHaze_1;
                    let _e631 = p_16;
                    param_164 = _e631;
                    param_165 = 0i;
                    let _e632 = airCover_u0028_vf3_u003b_i1_u003b((&param_164), (&param_165));
                    local_52 = (_e630 * (1f - _e632));
                }
                let _e635 = local_52;
                let _e636 = fog_1;
                fog_1 = (_e636 + _e635);
            }
            let _e638 = snowHaze_1;
            if (_e638 > 0f) {
                let _e640 = open_1;
                if _e640 {
                    let _e641 = snowHaze_1;
                    local_53 = _e641;
                } else {
                    let _e642 = snowHaze_1;
                    let _e643 = p_16;
                    param_166 = _e643;
                    param_167 = 1i;
                    let _e644 = airCover_u0028_vf3_u003b_i1_u003b((&param_166), (&param_167));
                    local_53 = (_e642 * (1f - _e644));
                }
                let _e647 = local_53;
                let _e648 = fog_1;
                fog_1 = (_e648 + _e647);
            }
            let _e650 = fog_1;
            extinction = _e650;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_4 = 0i;
            loop {
                let _e651 = v_4;
                if (_e651 < 8i) {
                    let _e653 = v_4;
                    let _e654 = volumes_1;
                    if (_e653 >= _e654) {
                        break;
                    }
                    let _e656 = v_4;
                    param_168 = _e656;
                    let _e657 = p_16;
                    param_169 = _e657;
                    let _e658 = time_3;
                    param_170 = _e658;
                    let _e659 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_168), (&param_169), (&param_170));
                    density_3 = _e659;
                    let _e660 = density_3;
                    if (_e660 <= 0f) {
                        continue;
                    }
                    let _e662 = v_4;
                    let _e668 = unnamed_1.fogData[((8i + (5i * _e662)) + 1i)];
                    material = _e668;
                    let _e669 = density_3;
                    let _e670 = extinction;
                    extinction = (_e670 + _e669);
                    let _e672 = material;
                    let _e674 = density_3;
                    let _e676 = smoke;
                    smoke = (_e676 + (_e672.xyz * _e674));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e678 = v_4;
                    v_4 = (_e678 + 1i);
                }
            }
            let _e680 = extinction;
            if (_e680 <= 0.0000001f) {
                continue;
            }
            let _e682 = sunlit;
            if _e682 {
                let _e683 = p_16;
                param_171 = _e683;
                let _e684 = sunShadow_u0028_vf3_u003b((&param_171));
                local_54 = _e684;
            } else {
                local_54 = 0f;
            }
            let _e685 = local_54;
            sun_2 = _e685;
            let _e686 = sun_2;
            if (_e686 > 0f) {
                let _e688 = p_16;
                param_172 = _e688;
                let _e689 = smokeSun_u0028_vf3_u003b((&param_172));
                let _e690 = sun_2;
                sun_2 = (_e690 * _e689);
            }
            let _e692 = clouds_2;
            let _e693 = sun_2;
            if (_e692 && (_e693 > 0f)) {
                let _e696 = p_16;
                param_173 = _e696;
                let _e697 = (*l_4);
                param_174 = _e697;
                let _e699 = unnamed.cloudLayer;
                param_175 = _e699;
                let _e701 = unnamed.cloudMap;
                param_176 = _e701;
                let _e702 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_173), (&param_174), (&param_175), (&param_176));
                let _e703 = sun_2;
                sun_2 = (_e703 * _e702);
            }
            let _e705 = sunPhase;
            let _e706 = sun_2;
            let _e710 = unnamed_1.fogData[48i];
            let _e715 = unnamed_1.fogData[5i];
            light_3 = ((_e710.xyz * (_e705 * _e706)) + _e715.xyz);
            let _e720 = unnamed_1.fogData[2i];
            let _e722 = fog_1;
            let _e724 = smoke;
            let _e726 = light_3;
            source_2 = (((_e720.xyz * _e722) + _e724) * _e726);
            let _e728 = lamps;
            phi_4854_ = _e728;
            if _e728 {
                let _e729 = smoke;
                phi_4854_ = any((_e729 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e733 = phi_4854_;
            if _e733 {
                let _e734 = smoke;
                let _e738 = unnamed_1.fogData[4i][1u];
                let _e740 = p_16;
                param_177 = _e740;
                let _e741 = t_5;
                param_178 = _e741;
                let _e742 = (*tile_4);
                param_179 = _e742;
                let _e743 = (*ray_13);
                param_180 = _e743;
                let _e744 = g_5;
                param_181 = _e744;
                let _e745 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_177), (&param_178), (&param_179), (&param_180), (&param_181));
                let _e747 = source_2;
                source_2 = (_e747 + ((_e734 * _e738) * _e745));
            }
            let _e749 = extinction;
            let _e751 = dt_1;
            fade = exp((-(_e749) * _e751));
            let _e754 = (*transmittance);
            let _e755 = source_2;
            let _e757 = fade;
            let _e760 = extinction;
            let _e763 = (*scattered);
            (*scattered) = (_e763 + (((_e755 * _e754) * (1f - _e757)) / vec3(_e760)));
            let _e765 = fade;
            let _e766 = (*transmittance);
            (*transmittance) = (_e766 * _e765);
            let _e768 = extinction;
            let _e769 = base;
            let _e771 = dt_1;
            let _e773 = thicker_1;
            thicker_1 = (_e773 + ((_e768 - _e769) * _e771));
            let _e775 = t_5;
            let _e776 = dt_1;
            passed = vec4((_e775 + (0.5f * _e776)));
            let _e780 = early_1;
            let _e781 = thicker_1;
            let _e783 = (*limit_5);
            let _e785 = passed;
            early_1 = select(_e780, vec4(_e781), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e783) >= _e785));
            let _e788 = late_1;
            let _e789 = thicker_1;
            let _e791 = (*limit_5);
            let _e793 = passed;
            late_1 = select(_e788, vec4(_e789), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e791) >= _e793));
            continue;
        } else {
            break;
        }
        continuing {
            let _e796 = k_6;
            k_6 = (_e796 + 1i);
        }
    }
    let _e798 = halos;
    if _e798 {
        let _e799 = (*eye_8);
        param_182 = _e799;
        let _e800 = (*ray_13);
        param_183 = _e800;
        let _e801 = (*limit_5);
        param_184 = _e801;
        let _e802 = (*offset_2);
        param_185 = _e802;
        let _e803 = (*tile_4);
        param_186 = _e803;
        let _e804 = rainHaze_1;
        param_187 = _e804;
        let _e805 = snowHaze_1;
        param_188 = _e805;
        let _e806 = cover_3;
        param_189 = _e806;
        let _e807 = early_1;
        param_190 = _e807;
        let _e808 = late_1;
        param_191 = _e808;
        let _e809 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_182), (&param_183), (&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
        let _e810 = (*scattered);
        (*scattered) = (_e810 + _e809);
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
    var phi_5097_: bool;
    var phi_5114_: bool;

    let _e235 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e235);
    v_5 = 0i;
    loop {
        let _e237 = v_5;
        if (_e237 < 8i) {
            let _e239 = v_5;
            let _e240 = volumes_2;
            if (_e239 >= _e240) {
                break;
            }
            let _e242 = v_5;
            let _e249 = unnamed_1.fogData[((8i + (5i * _e242)) + 4i)][0u];
            if (_e249 <= 0f) {
                continue;
            }
            let _e251 = v_5;
            param_192 = _e251;
            let _e252 = (*eye_9);
            param_193 = _e252;
            let _e253 = (*ray_14);
            param_194 = _e253;
            let _e254 = (*limit_6);
            param_195 = _e254;
            let _e255 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_192), (&param_193), (&param_194), (&param_195));
            a_11 = _e255;
            let _e256 = v_5;
            param_196 = _e256;
            let _e257 = (*eye_9);
            param_197 = _e257;
            let _e258 = (*other);
            param_198 = _e258.xyz;
            let _e261 = (*other)[3u];
            param_199 = _e261;
            let _e262 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_196), (&param_197), (&param_198), (&param_199));
            b_6 = _e262;
            let _e264 = a_11[1u];
            let _e266 = a_11[0u];
            let _e267 = (_e264 <= _e266);
            phi_5097_ = _e267;
            if _e267 {
                let _e269 = b_6[1u];
                let _e271 = b_6[0u];
                phi_5097_ = (_e269 <= _e271);
            }
            let _e274 = phi_5097_;
            if _e274 {
                continue;
            }
            let _e276 = a_11[1u];
            let _e278 = a_11[0u];
            let _e279 = (_e276 <= _e278);
            phi_5114_ = _e279;
            if !(_e279) {
                let _e282 = b_6[1u];
                let _e284 = b_6[0u];
                phi_5114_ = (_e282 <= _e284);
            }
            let _e287 = phi_5114_;
            if _e287 {
                return false;
            }
            let _e289 = a_11[0u];
            let _e291 = b_6[0u];
            let _e295 = a_11[1u];
            let _e297 = b_6[1u];
            let _e301 = v_5;
            let _e308 = unnamed_1.fogData[((8i + (5i * _e301)) + 1i)][3u];
            if ((max(abs((_e289 - _e291)), abs((_e295 - _e297))) * _e308) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e311 = v_5;
            v_5 = (_e311 + 1i);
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
    var phi_5299_: bool;

    let _e237 = (*eye_10)[1u];
    let _e239 = (*ray_15)[1u];
    let _e240 = (*near_1);
    let _e244 = (*eye_10)[1u];
    let _e246 = (*ray_15)[1u];
    let _e247 = (*far_2);
    low_3 = min((_e237 + (_e239 * _e240)), (_e244 + (_e246 * _e247)));
    let _e254 = unnamed_1.fogData[2i][3u];
    let _e258 = unnamed_1.fogData[3i][1u];
    let _e260 = low_3;
    let _e264 = unnamed_1.fogData[3i][0u];
    let _e273 = unnamed.weatherData[0i][3u];
    let _e279 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e254 * exp((-(_e258) * max((_e260 - _e264), 0f)))) + (0.012f * _e273)) + (0.03f * _e279));
    let _e285 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e285);
    v_6 = 0i;
    loop {
        let _e287 = v_6;
        if (_e287 < 8i) {
            let _e289 = v_6;
            let _e290 = volumes_3;
            if (_e289 >= _e290) {
                break;
            }
            let _e292 = v_6;
            let _e299 = unnamed_1.fogData[((8i + (5i * _e292)) + 4i)][0u];
            if (_e299 > 0f) {
                let _e301 = v_6;
                param_200 = _e301;
                let _e302 = (*eye_10);
                param_201 = _e302;
                let _e303 = (*ray_15);
                param_202 = _e303;
                let _e304 = (*far_2);
                param_203 = _e304;
                let _e305 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_200), (&param_201), (&param_202), (&param_203));
                part_4 = _e305;
                let _e307 = part_4[1u];
                let _e309 = part_4[0u];
                let _e310 = (*near_1);
                if (_e307 > max(_e309, _e310)) {
                    let _e313 = v_6;
                    let _e320 = unnamed_1.fogData[((8i + (5i * _e313)) + 1i)][3u];
                    let _e322 = sum_3;
                    sum_3 = (_e322 + (1.7f * _e320));
                }
                continue;
            }
            let _e324 = v_6;
            let _e330 = unnamed_1.fogData[((8i + (5i * _e324)) + 0i)];
            sphere_1 = _e330;
            let _e331 = sphere_1;
            let _e333 = (*eye_10);
            local_55 = (_e331.xyz - _e333);
            let _e335 = local_55;
            let _e336 = (*ray_15);
            middle_1 = dot(_e335, _e336);
            let _e339 = sphere_1[3u];
            let _e341 = sphere_1[3u];
            r2_3 = (_e339 * _e341);
            let _e343 = r2_3;
            let _e344 = local_55;
            let _e345 = local_55;
            let _e347 = middle_1;
            let _e348 = middle_1;
            inside_5 = (_e343 - (dot(_e344, _e345) - (_e347 * _e348)));
            let _e352 = inside_5;
            if (_e352 <= 0f) {
                continue;
            }
            let _e354 = inside_5;
            reach_2 = sqrt(_e354);
            let _e356 = inside_5;
            let _e357 = r2_3;
            depth_4 = (_e356 / _e357);
            let _e359 = middle_1;
            let _e360 = reach_2;
            let _e362 = (*far_2);
            let _e363 = ((_e359 - _e360) < _e362);
            phi_5299_ = _e363;
            if _e363 {
                let _e364 = middle_1;
                let _e365 = reach_2;
                let _e367 = (*near_1);
                phi_5299_ = ((_e364 + _e365) > _e367);
            }
            let _e370 = phi_5299_;
            if _e370 {
                let _e371 = depth_4;
                let _e373 = depth_4;
                let _e375 = v_6;
                let _e382 = unnamed_1.fogData[((8i + (5i * _e375)) + 1i)][3u];
                let _e384 = sum_3;
                sum_3 = (_e384 + (((1.7f * _e371) * _e373) * _e382));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e386 = v_6;
            v_6 = (_e386 + 1i);
        }
    }
    let _e388 = sum_3;
    return _e388;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_3: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e219 = (*position_1);
    let _e220 = (*size_3);
    ndc = (((_e219 / vec2<f32>(_e220)) * 2f) - vec2(1f));
    let _e227 = ndc[1u];
    ndc[1u] = -(_e227);
    let _e230 = ndc;
    return _e230;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_10: ptr<function, vec2<i32>>, size_4: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_204: vec2<f32>;
    var param_205: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_56: vec4<f32>;

    let _e225 = (*at_10);
    texel_5 = (vec2(2i) * _e225);
    let _e230 = unnamed_1.fogMatrices[0i];
    let _e231 = texel_5;
    param_204 = (vec2<f32>(_e231) + vec2(1f));
    let _e235 = (*size_4);
    param_205 = _e235;
    let _e236 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_204), (&param_205));
    let _e237 = texel_5;
    let _e238 = textureLoad(sceneDepthTexture, _e237, 0i);
    hit = (_e230 * vec4<f32>(_e236.x, _e236.y, _e238.x, 1f));
    let _e244 = hit;
    let _e247 = hit[3u];
    let _e252 = unnamed_1.fogData[0i];
    path = ((_e244.xyz / vec3(_e247)) - _e252.xyz);
    let _e255 = path;
    dist_1 = length(_e255);
    let _e257 = dist_1;
    let _e259 = dist_1;
    if ((_e257 > 0.00001f) && (_e259 < 1000000000000000000000000000000f)) {
        let _e262 = path;
        let _e263 = dist_1;
        let _e265 = (_e262 / vec3(_e263));
        let _e266 = dist_1;
        let _e270 = unnamed_1.fogData[3i][3u];
        local_56 = vec4<f32>(_e265.x, _e265.y, _e265.z, min(_e266, _e270));
    } else {
        local_56 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e276 = local_56;
    return _e276;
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
    var phi_5476_: bool;

    let _e266 = (*size_5);
    last_1 = ((_e266 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e272 = (*texel_6);
    first_6 = ((_e272 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e278 = (*texel_6);
    f_6 = (vec2(0.75f) - (vec2<f32>((_e278 & vec2(1i))) * 0.5f));
    let _e286 = f_6[0u];
    let _e289 = f_6[1u];
    let _e293 = f_6[0u];
    let _e295 = f_6[1u];
    let _e299 = f_6[0u];
    let _e302 = f_6[1u];
    let _e305 = f_6[0u];
    let _e307 = f_6[1u];
    weights = vec4<f32>(((1f - _e286) * (1f - _e289)), (_e293 * (1f - _e295)), ((1f - _e299) * _e302), (_e305 * _e307));
    let _e310 = first_6;
    let _e313 = last_1;
    across_1 = min((_e310 + vec2(1i)), _e313);
    let _e315 = first_6;
    first_6 = max(_e315, vec2<i32>(0i, 0i));
    let _e318 = across_1[0u];
    let _e320 = first_6[1u];
    right = vec2<i32>(_e318, _e320);
    let _e323 = first_6[0u];
    let _e325 = across_1[1u];
    below_1 = vec2<i32>(_e323, _e325);
    let _e327 = first_6;
    param_206 = _e327;
    let _e328 = (*size_5);
    param_207 = _e328;
    let _e329 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_206), (&param_207));
    a_12 = _e329;
    let _e330 = right;
    param_208 = _e330;
    let _e331 = (*size_5);
    param_209 = _e331;
    let _e332 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_208), (&param_209));
    b_7 = _e332;
    let _e333 = below_1;
    param_210 = _e333;
    let _e334 = (*size_5);
    param_211 = _e334;
    let _e335 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_210), (&param_211));
    c_7 = _e335;
    let _e336 = across_1;
    param_212 = _e336;
    let _e337 = (*size_5);
    param_213 = _e337;
    let _e338 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_212), (&param_213));
    d_3 = _e338;
    let _e340 = a_12[3u];
    let _e342 = b_7[3u];
    let _e344 = c_7[3u];
    let _e346 = d_3[3u];
    ends = vec4<f32>(_e340, _e342, _e344, _e346);
    let _e348 = (*limit_7);
    let _e350 = ends[0u];
    let _e352 = ends[1u];
    let _e355 = ends[2u];
    let _e357 = ends[3u];
    near_2 = min(_e348, min(min(_e350, _e352), min(_e355, _e357)));
    let _e361 = (*limit_7);
    let _e363 = ends[0u];
    let _e365 = ends[1u];
    let _e368 = ends[2u];
    let _e370 = ends[3u];
    far_3 = max(_e361, max(max(_e363, _e365), max(_e368, _e370)));
    let _e374 = (*eye_11);
    param_214 = _e374;
    let _e375 = (*ray_16);
    param_215 = _e375;
    let _e376 = near_2;
    param_216 = _e376;
    let _e377 = far_3;
    param_217 = _e377;
    let _e378 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_214), (&param_215), (&param_216), (&param_217));
    density_4 = _e378;
    let _e379 = far_3;
    let _e380 = near_2;
    let _e382 = density_4;
    let _e384 = (((_e379 - _e380) * _e382) > 0.25f);
    phi_5476_ = _e384;
    if !(_e384) {
        let _e386 = weights;
        let _e387 = ends;
        let _e389 = (*limit_7);
        let _e392 = density_4;
        phi_5476_ = ((abs((dot(_e386, _e387) - _e389)) * _e392) > 0.02f);
    }
    let _e396 = phi_5476_;
    if _e396 {
        let _e397 = ends;
        let _e398 = (*limit_7);
        let _e402 = density_4;
        let _e406 = weights;
        weights = (_e406 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e397 - vec4(_e398))) * _e402) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e411 = unnamed_1.fogData[5i][3u];
    if (_e411 > 0f) {
        let _e413 = (*eye_11);
        param_218 = _e413;
        let _e414 = (*ray_16);
        param_219 = _e414;
        let _e415 = (*limit_7);
        param_220 = _e415;
        let _e416 = a_12;
        param_221 = _e416;
        let _e417 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_218), (&param_219), (&param_220), (&param_221));
        let _e419 = (*eye_11);
        param_222 = _e419;
        let _e420 = (*ray_16);
        param_223 = _e420;
        let _e421 = (*limit_7);
        param_224 = _e421;
        let _e422 = b_7;
        param_225 = _e422;
        let _e423 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_222), (&param_223), (&param_224), (&param_225));
        let _e425 = (*eye_11);
        param_226 = _e425;
        let _e426 = (*ray_16);
        param_227 = _e426;
        let _e427 = (*limit_7);
        param_228 = _e427;
        let _e428 = c_7;
        param_229 = _e428;
        let _e429 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_226), (&param_227), (&param_228), (&param_229));
        let _e431 = (*eye_11);
        param_230 = _e431;
        let _e432 = (*ray_16);
        param_231 = _e432;
        let _e433 = (*limit_7);
        param_232 = _e433;
        let _e434 = d_3;
        param_233 = _e434;
        let _e435 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_230), (&param_231), (&param_232), (&param_233));
        let _e438 = weights;
        weights = (_e438 * vec4<f32>(select(0f, 1f, _e417), select(0f, 1f, _e423), select(0f, 1f, _e429), select(0f, 1f, _e435)));
    }
    let _e440 = weights;
    sum_4 = dot(_e440, vec4<f32>(1f, 1f, 1f, 1f));
    let _e442 = sum_4;
    if (_e442 <= 0f) {
        return false;
    }
    let _e445 = weights[0u];
    let _e446 = first_6;
    let _e447 = textureLoad(marchedTexture, _e446, 0i);
    let _e450 = weights[1u];
    let _e451 = right;
    let _e452 = textureLoad(marchedTexture, _e451, 0i);
    let _e456 = weights[2u];
    let _e457 = below_1;
    let _e458 = textureLoad(marchedTexture, _e457, 0i);
    let _e462 = weights[3u];
    let _e463 = across_1;
    let _e464 = textureLoad(marchedTexture, _e463, 0i);
    let _e467 = sum_4;
    (*fog_2) = (((((_e447 * _e445) + (_e452 * _e450)) + (_e458 * _e456)) + (_e464 * _e462)) / vec4(_e467));
    return true;
}

fn dither_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> f32 {
    let _e217 = (*p_17);
    return fract((52.982918f * fract(dot(_e217, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_57: vec3<f32>;

    let _e220 = (*v_7);
    let _e221 = (*v_7);
    length2_ = dot(_e220, _e221);
    let _e223 = length2_;
    if (_e223 > 0.00000000000000000001f) {
        let _e225 = (*v_7);
        let _e226 = length2_;
        local_57 = (_e225 * inverseSqrt(_e226));
    } else {
        let _e229 = (*fallback);
        local_57 = _e229;
    }
    let _e230 = local_57;
    return _e230;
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
    var phi_5851_: bool;
    var phi_5936_: bool;
    var phi_5957_: bool;
    var phi_6051_: bool;
    var phi_6052_: bool;

    let _e296 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<i32>(_e296);
    let _e301 = unnamed_1.fogData[52i][3u];
    if (i32(_e301) == 1i) {
        let _e304 = gl_FragCoord_1;
        local_58 = (vec2(2i) * vec2<i32>(_e304.xy));
    } else {
        let _e309 = gl_FragCoord_1;
        local_58 = vec2<i32>(_e309.xy);
    }
    let _e312 = local_58;
    let _e313 = size_6;
    texel_7 = min(_e312, (_e313 - vec2(1i)));
    let _e320 = unnamed_1.fogData[52i][3u];
    if (i32(_e320) == 1i) {
        let _e323 = texel_7;
        local_59 = (vec2<f32>(_e323) + vec2(1f));
    } else {
        let _e327 = gl_FragCoord_1;
        local_59 = _e327.xy;
    }
    let _e329 = local_59;
    position_2 = _e329;
    let _e330 = position_2;
    param_234 = _e330;
    let _e331 = size_6;
    param_235 = _e331;
    let _e332 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_234), (&param_235));
    ndc_1 = _e332;
    let _e333 = texel_7;
    let _e334 = textureLoad(sceneDepthTexture, _e333, 0i);
    d_4 = _e334.x;
    let _e336 = d_4;
    sky_1 = (_e336 <= 0f);
    let _e340 = unnamed_1.fogMatrices[0i];
    let _e341 = ndc_1;
    let _e342 = d_4;
    hit_1 = (_e340 * vec4<f32>(_e341.x, _e341.y, _e342, 1f));
    let _e349 = unnamed_1.fogData[0i];
    eye_12 = _e349.xyz;
    let _e353 = unnamed_1.fogData[1i];
    param_236 = _e353.xyz;
    param_237 = vec3<f32>(0f, 0f, 0f);
    let _e355 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_236), (&param_237));
    l_5 = _e355;
    let _e356 = l_5;
    let _e357 = l_5;
    if (dot(_e356, _e357) > 0f) {
        let _e363 = unnamed_1.fogData[4i][0u];
        local_60 = _e363;
    } else {
        local_60 = 0f;
    }
    let _e364 = local_60;
    sunScale = _e364;
    let _e365 = hit_1;
    let _e368 = hit_1[3u];
    let _e371 = eye_12;
    path_1 = ((_e365.xyz / vec3(_e368)) - _e371);
    let _e373 = path_1;
    dist_2 = length(_e373);
    let _e375 = dist_2;
    let _e377 = !((_e375 > 0.00001f));
    phi_5851_ = _e377;
    if !(_e377) {
        let _e379 = dist_2;
        phi_5851_ = !((_e379 < 1000000000000000000000000000000f));
    }
    let _e383 = phi_5851_;
    if _e383 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e384 = path_1;
    let _e385 = dist_2;
    ray_17 = (_e384 / vec3(_e385));
    let _e391 = unnamed_1.fogData[0i][3u];
    time_4 = _e391;
    let _e392 = dist_2;
    let _e396 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e392, _e396);
    let _e401 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e401), 1i);
    let _e404 = gl_FragCoord_1;
    rows_1 = _e404.xy;
    let _e409 = unnamed_1.fogData[52i][3u];
    if (i32(_e409) == 1i) {
        let _e413 = size_6[1u];
        local_61 = ((_e413 + 1i) / 2i);
    } else {
        let _e417 = size_6[1u];
        local_61 = _e417;
    }
    let _e418 = local_61;
    let _e421 = rows_1[1u];
    rows_1[1u] = (f32(_e418) - _e421);
    let _e424 = rows_1;
    param_238 = _e424;
    let _e425 = dither_u0028_vf2_u003b((&param_238));
    let _e429 = unnamed_1.fogData[52i][3u];
    offset_3 = fract((_e425 + fract(_e429)));
    let _e435 = unnamed.localLights[1i];
    grid_2 = _e435;
    let _e436 = ndc_1;
    let _e440 = grid_2;
    let _e444 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e436 * 0.5f) + vec2(0.5f)) * _e440.xy)), vec2<f32>(0f, 0f), max((_e444.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e454 = unnamed_1.fogData[6i][1u];
    let _e455 = (_e454 > 0f);
    phi_5936_ = _e455;
    if _e455 {
        let _e459 = unnamed_1.fogData[7i][3u];
        phi_5936_ = (_e459 > 0f);
    }
    let _e462 = phi_5936_;
    clouds_3 = _e462;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e466 = unnamed_1.fogData[52i][3u];
    let _e468 = (i32(_e466) == 2i);
    phi_5957_ = _e468;
    if _e468 {
        let _e469 = texel_7;
        param_239 = _e469;
        let _e470 = size_6;
        param_240 = _e470;
        let _e471 = eye_12;
        param_241 = _e471;
        let _e472 = ray_17;
        param_242 = _e472;
        let _e473 = limit_8;
        param_243 = _e473;
        let _e474 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
        let _e475 = param_244;
        blended = _e475;
        phi_5957_ = _e474;
    }
    let _e477 = phi_5957_;
    if _e477 {
        let _e478 = blended;
        scattered_1 = _e478.xyz;
        let _e481 = blended[3u];
        transmittance_1 = _e481;
    } else {
        let _e482 = eye_12;
        param_245 = _e482;
        let _e483 = ray_17;
        param_246 = _e483;
        let _e484 = l_5;
        param_247 = _e484;
        let _e485 = limit_8;
        param_248 = _e485;
        let _e486 = offset_3;
        param_249 = _e486;
        let _e487 = tile_5;
        param_250 = _e487;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251), (&param_252));
        let _e488 = param_251;
        scattered_1 = _e488;
        let _e489 = param_252;
        transmittance_1 = _e489;
    }
    let _e493 = unnamed_1.fogData[52i][3u];
    if (i32(_e493) == 1i) {
        let _e496 = scattered_1;
        let _e499 = clamp(_e496, vec3(0f), vec3(65504f));
        let _e500 = transmittance_1;
        pixel = vec4<f32>(_e499.x, _e499.y, _e499.z, _e500);
        return;
    }
    let _e505 = transmittance_1;
    clearing_1 = _e505;
    let _e509 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e509 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e511 = layer_5;
    if _e511 {
        let _e512 = eye_12;
        param_253 = _e512;
        let _e513 = ray_17;
        param_254 = _e513;
        let _e514 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
        span_6 = _e514;
        let _e515 = sky_1;
        if !(_e515) {
            let _e518 = span_6[1u];
            let _e519 = dist_2;
            span_6[1u] = min(_e518, _e519);
        }
        let _e523 = span_6[1u];
        let _e525 = span_6[0u];
        if (_e523 > _e525) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e530 = unnamed_1.fogData[49i][3u];
            let _e531 = (_e530 > 0.5f);
            phi_6052_ = _e531;
            if _e531 {
                let _e532 = sky_1;
                phi_6051_ = _e532;
                if !(_e532) {
                    let _e534 = dist_2;
                    let _e536 = span_6[1u];
                    phi_6051_ = (_e534 > _e536);
                }
                let _e539 = phi_6051_;
                phi_6052_ = _e539;
            }
            let _e541 = phi_6052_;
            if _e541 {
                let _e542 = gl_FragCoord_1;
                let _e544 = size_6;
                param_255 = (_e542.xy / vec2<f32>(_e544));
                let _e547 = cloudPicture_u0028_vf2_u003b((&param_255));
                cloud = _e547;
            }
            let _e549 = cloud[3u];
            if (_e549 < 0f) {
                let _e551 = eye_12;
                param_256 = _e551;
                let _e552 = ray_17;
                param_257 = _e552;
                let _e553 = span_6;
                param_258 = _e553;
                let _e554 = offset_3;
                param_259 = _e554;
                let _e555 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259));
                cloud = _e555;
            }
            let _e556 = transmittance_1;
            let _e557 = cloud;
            let _e560 = scattered_1;
            scattered_1 = (_e560 + (_e557.xyz * _e556));
            let _e563 = cloud[3u];
            let _e564 = transmittance_1;
            transmittance_1 = (_e564 * _e563);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e569 = unnamed.weatherData[21i][0u];
    let _e573 = unnamed.weatherData[21i][1u];
    if ((_e569 + _e573) > 0f) {
        let _e579 = unnamed_1.fogMatrices[0i][0];
        let _e584 = size_6[0u];
        let _e587 = hit_1[3u];
        let _e589 = dist_2;
        pixelAngle_1 = ((2f * length(_e579.xyz)) / (f32(_e584) * max((abs(_e587) * _e589), 0.00000000000000000001f)));
        let _e594 = eye_12;
        param_260 = _e594;
        let _e595 = ray_17;
        param_261 = _e595;
        let _e596 = dist_2;
        param_262 = _e596;
        let _e597 = time_4;
        param_263 = _e597;
        let _e598 = l_5;
        param_264 = _e598;
        let _e599 = tile_5;
        param_265 = _e599;
        let _e600 = clouds_3;
        param_266 = _e600;
        let _e601 = clearing_1;
        param_267 = _e601;
        let _e602 = limit_8;
        param_268 = _e602;
        let _e603 = pixelAngle_1;
        param_269 = _e603;
        let _e604 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_260), (&param_261), (&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267), (&param_268), (&param_269), (&param_270));
        let _e605 = param_270;
        glow_1 = _e605;
        flakes = _e604;
        let _e606 = scattered_1;
        let _e608 = flakes[3u];
        let _e611 = flakes;
        scattered_1 = ((_e606 * (1f - _e608)) + _e611.xyz);
        let _e615 = flakes[3u];
        let _e617 = transmittance_1;
        transmittance_1 = (_e617 * (1f - _e615));
        let _e622 = unnamed_1.fogData[1i][3u];
        let _e623 = glow_1;
        glow_1 = (_e623 * _e622);
    }
    let _e625 = scattered_1;
    let _e629 = unnamed_1.fogData[1i][3u];
    radiance = (_e625 * _e629);
    let _e634 = unnamed_1.fogData[4i][3u];
    if (_e634 > 0.5f) {
        let _e636 = radiance;
        let _e637 = glow_1;
        let _e641 = clamp((_e636 + _e637), vec3(0f), vec3(65504f));
        let _e642 = transmittance_1;
        pixel = vec4<f32>(_e641.x, _e641.y, _e641.z, _e642);
        return;
    }
    let _e647 = transmittance_1;
    coverage = (1f - _e647);
    let _e649 = coverage;
    if (_e649 > 0.00001f) {
        let _e651 = radiance;
        let _e652 = coverage;
        param_271 = (_e651 / vec3(_e652));
        let _e655 = linearToSrgb_u0028_vf3_u003b((&param_271));
        let _e656 = coverage;
        local_62 = (_e655 * _e656);
    } else {
        local_62 = vec3<f32>(0f, 0f, 0f);
    }
    let _e658 = local_62;
    display = _e658;
    let _e659 = display;
    let _e660 = offset_3;
    let _e663 = coverage;
    display = max((_e659 + vec3((((_e660 - 0.5f) / 255f) * _e663))), vec3(0f));
    let _e669 = glow_1;
    param_272 = _e669;
    let _e670 = linearToSrgb_u0028_vf3_u003b((&param_272));
    added = (_e670 * 0.5f);
    let _e673 = added[0u];
    let _e675 = added[1u];
    let _e677 = added[2u];
    veil = min(_e673, min(_e675, _e677));
    let _e680 = display;
    let _e681 = veil;
    let _e684 = added;
    let _e685 = ((_e680 * (1f - _e681)) + _e684);
    let _e686 = transmittance_1;
    let _e687 = veil;
    pixel = vec4<f32>(_e685.x, _e685.y, _e685.z, (_e686 * (1f - _e687)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
