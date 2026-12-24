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
    let _e219 = (*c);
    (*c) = clamp(_e219, vec3(0f), vec3(1f));
    let _e223 = (*c);
    let _e228 = (*c);
    let _e230 = (*c);
    return select(((pow(_e223, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e228 * 12.92f), (_e230 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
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
    var phi_387_: bool;
    var phi_395_: bool;

    let _e233 = (*layer)[1u];
    let _e234 = (_e233 <= 0f);
    phi_387_ = _e234;
    if !(_e234) {
        let _e237 = (*map)[3u];
        phi_387_ = (_e237 <= 0f);
    }
    let _e240 = phi_387_;
    phi_395_ = _e240;
    if !(_e240) {
        let _e243 = (*l)[1u];
        phi_395_ = (_e243 <= 0.01f);
    }
    let _e246 = phi_395_;
    if _e246 {
        return 1f;
    }
    let _e248 = (*p)[1u];
    let _e250 = (*layer)[0u];
    let _e253 = (*layer)[1u];
    h = max(((_e248 - _e250) / _e253), 0f);
    let _e256 = h;
    if (_e256 >= 1f) {
        return 1f;
    }
    let _e258 = (*p);
    let _e260 = (*l);
    let _e263 = (*layer)[0u];
    let _e265 = (*p)[1u];
    let _e268 = (*l)[1u];
    let _e272 = (*layer);
    let _e276 = (*map)[0u];
    at = ((((_e258.xz + (_e260.xz * ((_e263 - _e265) / _e268))) - _e272.zw) * _e276) - vec2(0.5f));
    let _e280 = at;
    side = abs(((_e280 / vec2(127.5f)) - vec2(1f)));
    let _e287 = side[0u];
    let _e289 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e287, _e289)));
    let _e294 = (*map)[2u];
    light = _e294;
    let _e295 = inside;
    if (_e295 > 0f) {
        let _e297 = at;
        let _e300 = (*map)[1u];
        texel = (vec2<i32>(_e297) + vec2<i32>(i32(_e300), 0i));
        let _e304 = at;
        f = fract(_e304);
        let _e306 = texel;
        let _e307 = textureLoad(localLightDataTexture, _e306, 0i);
        let _e308 = texel;
        let _e310 = textureLoad(localLightDataTexture, (_e308 + vec2<i32>(1i, 0i)), 0i);
        let _e312 = f[0u];
        let _e315 = texel;
        let _e317 = textureLoad(localLightDataTexture, (_e315 + vec2<i32>(0i, 1i)), 0i);
        let _e318 = texel;
        let _e320 = textureLoad(localLightDataTexture, (_e318 + vec2<i32>(1i, 1i)), 0i);
        let _e322 = f[0u];
        let _e326 = f[1u];
        depth = mix(mix(_e307, _e310, vec4(_e312)), mix(_e317, _e320, vec4(_e322)), vec4(_e326));
        let _e329 = h;
        part = i32((4f * _e329));
        let _e332 = light;
        let _e333 = part;
        let _e335 = depth[_e333];
        let _e336 = part;
        if (_e336 < 3i) {
            let _e338 = part;
            let _e341 = depth[(_e338 + 1i)];
            local = _e341;
        } else {
            local = 0f;
        }
        let _e342 = local;
        let _e343 = h;
        let _e349 = inside;
        light = mix(_e332, exp(-(mix(_e335, _e342, fract((4f * _e343))))), _e349);
    }
    let _e351 = light;
    let _e353 = (*map)[3u];
    return mix(1f, _e351, _e353);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_1: f32;
    var local_2: f32;
    var smokeAfter: f32;
    var local_3: f32;

    let _e227 = (*at_1);
    (*at_1) = clamp(_e227, 0f, 8f);
    let _e229 = (*at_1);
    k = min(i32(_e229), 7i);
    let _e232 = k;
    if (_e232 == 0i) {
        local_1 = 0f;
    } else {
        let _e234 = k;
        if (_e234 <= 4i) {
            let _e236 = k;
            let _e239 = (*smokeNear)[(_e236 - 1i)];
            local_2 = _e239;
        } else {
            let _e240 = k;
            let _e243 = (*smokeFar)[(_e240 - 5i)];
            local_2 = _e243;
        }
        let _e244 = local_2;
        local_1 = _e244;
    }
    let _e245 = local_1;
    before = _e245;
    let _e246 = k;
    if (_e246 < 4i) {
        let _e248 = k;
        let _e250 = (*smokeNear)[_e248];
        local_3 = _e250;
    } else {
        let _e251 = k;
        let _e254 = (*smokeFar)[(_e251 - 4i)];
        local_3 = _e254;
    }
    let _e255 = local_3;
    smokeAfter = _e255;
    let _e256 = before;
    let _e257 = smokeAfter;
    let _e258 = (*at_1);
    let _e259 = k;
    return exp(-(mix(_e256, _e257, (_e258 - f32(_e259)))));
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
    var phi_1460_: bool;
    var phi_1499_: bool;
    var phi_1510_: bool;

    phi_1460_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e240 = unnamed.smokeMap[3i][2u];
        phi_1460_ = (_e240 < 0.5f);
    }
    let _e243 = phi_1460_;
    if _e243 {
        return 1f;
    }
    let _e246 = unnamed.smokeMap[2i];
    let _e247 = (*p_1);
    at_2 = dot(_e246, vec4<f32>(_e247.x, _e247.y, _e247.z, 1f));
    let _e255 = unnamed.smokeMap[0i];
    let _e256 = (*p_1);
    let _e264 = unnamed.smokeMap[1i];
    let _e265 = (*p_1);
    uv = vec2<f32>(dot(_e255, vec4<f32>(_e256.x, _e256.y, _e256.z, 1f)), dot(_e264, vec4<f32>(_e265.x, _e265.y, _e265.z, 1f)));
    let _e272 = at_2;
    let _e273 = (_e272 <= 0f);
    phi_1499_ = _e273;
    if !(_e273) {
        let _e275 = uv;
        phi_1499_ = any((_e275 < vec2<f32>(0f, 0f)));
    }
    let _e279 = phi_1499_;
    phi_1510_ = _e279;
    if !(_e279) {
        let _e281 = uv;
        let _e285 = unnamed.smokeMap[3i][1u];
        phi_1510_ = any((_e281 >= vec2((_e285 - 1f))));
    }
    let _e291 = phi_1510_;
    if _e291 {
        return 1f;
    }
    let _e292 = uv;
    a = vec2<i32>(_e292);
    side_1 = vec2<i32>(2i, 1i);
    let _e297 = unnamed.smokeMap[3i][0u];
    let _e300 = a;
    let _e301 = side_1;
    corner = (vec2<i32>(i32(_e297), 0i) + (_e300 * _e301));
    let _e304 = uv;
    let _e305 = a;
    f_1 = (_e304 - vec2<f32>(_e305));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e308 = n;
        if (_e308 < 4i) {
            let _e310 = n;
            let _e312 = n;
            smokeStep = vec2<i32>((_e310 & 1i), (_e312 >> u32(1i)));
            let _e316 = corner;
            let _e317 = smokeStep;
            let _e318 = side_1;
            texel_1 = (_e316 + (_e317 * _e318));
            let _e322 = smokeStep[0u];
            if (_e322 == 1i) {
                let _e325 = f_1[0u];
                local_4 = _e325;
            } else {
                let _e327 = f_1[0u];
                local_4 = (1f - _e327);
            }
            let _e329 = local_4;
            let _e331 = smokeStep[1u];
            if (_e331 == 1i) {
                let _e334 = f_1[1u];
                local_5 = _e334;
            } else {
                let _e336 = f_1[1u];
                local_5 = (1f - _e336);
            }
            let _e338 = local_5;
            share = (_e329 * _e338);
            let _e340 = share;
            let _e341 = texel_1;
            let _e342 = textureLoad(localLightDataTexture, _e341, 0i);
            let _e344 = smokeNear_1;
            smokeNear_1 = (_e344 + (_e342 * _e340));
            let _e346 = share;
            let _e347 = texel_1;
            let _e349 = textureLoad(localLightDataTexture, (_e347 + vec2<i32>(1i, 0i)), 0i);
            let _e351 = smokeFar_1;
            smokeFar_1 = (_e351 + (_e349 * _e346));
            continue;
        } else {
            break;
        }
        continuing {
            let _e353 = n;
            n = (_e353 + 1i);
        }
    }
    let _e355 = smokeNear_1;
    param = _e355;
    let _e356 = smokeFar_1;
    param_1 = _e356;
    let _e357 = at_2;
    param_2 = _e357;
    let _e358 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param), (&param_1), (&param_2));
    return _e358;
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
    var phi_1214_: bool;
    var phi_1221_: bool;
    var phi_1300_: bool;
    var phi_1307_: bool;

    let _e230 = unnamed.cascadeView[3u];
    count = i32(_e230);
    let _e232 = count;
    if (_e232 == 0i) {
        let _e236 = unnamed_1.fogMatrices[1i];
        let _e237 = (*p_2);
        c_1 = (_e236 * vec4<f32>(_e237.x, _e237.y, _e237.z, 1f));
        let _e243 = c_1;
        let _e246 = c_1[3u];
        q = (_e243.xyz / vec3(_e246));
        let _e249 = q;
        uv_1 = ((_e249.xy * 0.5f) + vec2(0.5f));
        let _e255 = uv_1[1u];
        uv_1[1u] = (1f - _e255);
        let _e258 = uv_1;
        let _e260 = any((_e258 < vec2<f32>(0f, 0f)));
        phi_1214_ = _e260;
        if !(_e260) {
            let _e262 = uv_1;
            phi_1214_ = any((_e262 > vec2<f32>(1f, 1f)));
        }
        let _e266 = phi_1214_;
        phi_1221_ = _e266;
        if !(_e266) {
            let _e269 = q[2u];
            phi_1221_ = (_e269 > 1f);
        }
        let _e272 = phi_1221_;
        if _e272 {
            return 1f;
        }
        let _e274 = q[2u];
        let _e276 = uv_1;
        let _e277 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e276, 0f);
        return step((_e274 - 0.0015f), _e277.x);
    }
    let _e280 = (*p_2);
    let _e283 = unnamed_1.fogData[0i];
    let _e287 = unnamed.cascadeView;
    depth_1 = dot((_e280 - _e283.xyz), _e287.xyz);
    i = 0i;
    loop {
        let _e290 = i;
        if (_e290 < 4i) {
            let _e292 = i;
            let _e293 = count;
            if (_e292 >= _e293) {
                break;
            }
            let _e295 = depth_1;
            let _e296 = i;
            let _e299 = unnamed.cascadeSplits[_e296];
            if (_e295 > _e299) {
                continue;
            }
            let _e301 = i;
            let _e304 = unnamed.cascadeMatrices[_e301];
            let _e305 = (*p_2);
            c_2 = (_e304 * vec4<f32>(_e305.x, _e305.y, _e305.z, 1f));
            let _e311 = c_2;
            uv_2 = ((_e311.xy * 0.5f) + vec2(0.5f));
            let _e317 = uv_2[1u];
            uv_2[1u] = (1f - _e317);
            let _e320 = uv_2;
            let _e322 = any((_e320 < vec2<f32>(0f, 0f)));
            phi_1300_ = _e322;
            if !(_e322) {
                let _e324 = uv_2;
                phi_1300_ = any((_e324 > vec2<f32>(1f, 1f)));
            }
            let _e328 = phi_1300_;
            phi_1307_ = _e328;
            if !(_e328) {
                let _e331 = c_2[2u];
                phi_1307_ = (_e331 > 1f);
            }
            let _e334 = phi_1307_;
            if _e334 {
                return 1f;
            }
            let _e336 = c_2[2u];
            let _e337 = i;
            let _e340 = unnamed.cascadeTexels[_e337];
            let _e342 = i;
            let _e345 = unnamed.cascadeDepths[_e342];
            z = (_e336 - ((1.5f * _e340) / _e345));
            let _e348 = z;
            let _e349 = i;
            let _e352 = uv_2[0u];
            let _e354 = count;
            let _e358 = uv_2[1u];
            let _e360 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e349) + _e352) / f32(_e354)), _e358), 0f);
            return step(_e348, _e360.x);
        } else {
            break;
        }
        continuing {
            let _e363 = i;
            i = (_e363 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1866_: bool;

    let _e220 = (*ray);
    a_1 = abs(_e220);
    let _e223 = a_1[0u];
    let _e225 = a_1[1u];
    let _e226 = (_e223 >= _e225);
    phi_1866_ = _e226;
    if _e226 {
        let _e228 = a_1[0u];
        let _e230 = a_1[2u];
        phi_1866_ = (_e228 >= _e230);
    }
    let _e233 = phi_1866_;
    if _e233 {
        let _e235 = (*ray)[0u];
        return select(1i, 0i, (_e235 >= 0f));
    }
    let _e239 = a_1[1u];
    let _e241 = a_1[2u];
    if (_e239 >= _e241) {
        let _e244 = (*ray)[1u];
        return select(3i, 2i, (_e244 >= 0f));
    }
    let _e248 = (*ray)[2u];
    return select(5i, 4i, (_e248 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e219 = (*index);
    let _e221 = (*index);
    let _e225 = textureLoad(localLightDataTexture, vec2<i32>((_e219 & 255i), (_e221 >> u32(8i))), 0i);
    return _e225;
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
    var phi_1783_: bool;
    var phi_1802_: bool;

    let _e246 = unnamed.localLights[1i][3u];
    let _e248 = (*i_1);
    let _e252 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e246) + (3i * (_e248 - i32(_e252))));
    let _e257 = (*ray_1);
    let _e259 = smokeMore;
    param_3 = (_e259 + 1i);
    let _e261 = lightTexel_u0028_i1_u003b((&param_3));
    let _e264 = smokeMore;
    param_4 = (_e264 + 2i);
    let _e266 = lightTexel_u0028_i1_u003b((&param_4));
    at_3 = ((length(_e257) - _e261.w) * _e266.w);
    let _e269 = at_3;
    if (_e269 <= 0f) {
        return 1f;
    }
    let _e271 = (*ray_1);
    let _e273 = (*ray_1)[0u];
    let _e276 = (*ray_1)[1u];
    let _e280 = (*ray_1)[2u];
    o = (_e271 / vec3(max(((abs(_e273) + abs(_e276)) + abs(_e280)), 0.000000001f)));
    let _e287 = o[2u];
    if (_e287 >= 0f) {
        let _e289 = o;
        local_6 = _e289.xy;
    } else {
        let _e291 = o;
        let _e297 = o[0u];
        let _e301 = o[1u];
        local_6 = ((vec2(1f) - abs(_e291.yx)) * vec2<f32>(select(-1f, 1f, (_e297 >= 0f)), select(-1f, 1f, (_e301 >= 0f))));
    }
    let _e306 = local_6;
    q_1 = _e306;
    let _e307 = q_1;
    uv_3 = ((((_e307 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e314 = uv_3;
    first = floor(_e314);
    let _e316 = uv_3;
    let _e317 = first;
    f_2 = (_e316 - _e317);
    let _e322 = unnamed.smokeMap[3i][0u];
    let _e324 = (*smokeSlot);
    let _e337 = unnamed.smokeMap[3i][1u];
    let _e339 = (*smokeSlot);
    origin = vec2<i32>((i32(_e322) + (128i * (_e324 - (i32(floor((f32(_e324) / f32(2i)))) * 2i)))), (i32(_e337) + (64i * (_e339 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e344 = n_1;
        if (_e344 < 4i) {
            let _e346 = n_1;
            let _e348 = n_1;
            smokeStep_1 = vec2<i32>((_e346 & 1i), (_e348 >> u32(1i)));
            let _e352 = first;
            let _e354 = smokeStep_1;
            texel_2 = (vec2<i32>(_e352) + _e354);
            let _e357 = smokeStep_1[0u];
            if (_e357 == 1i) {
                let _e360 = f_2[0u];
                local_7 = _e360;
            } else {
                let _e362 = f_2[0u];
                local_7 = (1f - _e362);
            }
            let _e364 = local_7;
            let _e366 = smokeStep_1[1u];
            if (_e366 == 1i) {
                let _e369 = f_2[1u];
                local_8 = _e369;
            } else {
                let _e371 = f_2[1u];
                local_8 = (1f - _e371);
            }
            let _e373 = local_8;
            share_1 = (_e364 * _e373);
            let _e376 = texel_2[0u];
            let _e377 = (_e376 < 0i);
            phi_1783_ = _e377;
            if !(_e377) {
                let _e380 = texel_2[0u];
                phi_1783_ = (_e380 > 63i);
            }
            let _e383 = phi_1783_;
            if _e383 {
                let _e385 = texel_2[0u];
                let _e388 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e385, 0i, 63i), (63i - _e388));
            }
            let _e392 = texel_2[1u];
            let _e393 = (_e392 < 0i);
            phi_1802_ = _e393;
            if !(_e393) {
                let _e396 = texel_2[1u];
                phi_1802_ = (_e396 > 63i);
            }
            let _e399 = phi_1802_;
            if _e399 {
                let _e401 = texel_2[0u];
                let _e404 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e401), clamp(_e404, 0i, 63i));
            }
            let _e407 = origin;
            let _e408 = texel_2;
            texel_2 = (_e407 + (clamp(_e408, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e412 = share_1;
            let _e413 = texel_2;
            let _e414 = textureLoad(localLightDataTexture, _e413, 0i);
            let _e416 = smokeNear_2;
            smokeNear_2 = (_e416 + (_e414 * _e412));
            let _e418 = share_1;
            let _e419 = texel_2;
            let _e421 = textureLoad(localLightDataTexture, (_e419 + vec2<i32>(1i, 0i)), 0i);
            let _e423 = smokeFar_2;
            smokeFar_2 = (_e423 + (_e421 * _e418));
            continue;
        } else {
            break;
        }
        continuing {
            let _e425 = n_1;
            n_1 = (_e425 + 1i);
        }
    }
    let _e427 = smokeNear_2;
    param_5 = _e427;
    let _e428 = smokeFar_2;
    param_6 = _e428;
    let _e429 = at_3;
    param_7 = _e429;
    let _e430 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_5), (&param_6), (&param_7));
    return _e430;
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
    var phi_1921_: bool;
    var phi_1974_: bool;
    var phi_2074_: bool;
    var phi_2085_: bool;

    let _e249 = (*kind);
    if (abs((_e249 - 0.5f)) > 1f) {
        let _e256 = unnamed.localLights[1i][3u];
        let _e258 = (*i_2);
        let _e262 = unnamed.localLights[0i][0u];
        param_8 = (i32(_e256) + (3i * (_e258 - i32(_e262))));
        let _e267 = lightTexel_u0028_i1_u003b((&param_8));
        local_9 = _e267;
    } else {
        local_9 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e268 = local_9;
    more = _e268;
    phi_1921_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e271 = more[3u];
        phi_1921_ = (_e271 <= 0.5f);
    }
    let _e274 = phi_1921_;
    if _e274 {
        local_10 = 1f;
    } else {
        let _e276 = more[3u];
        let _e279 = (*p_3);
        let _e280 = (*position);
        let _e282 = (*i_2);
        param_9 = _e282;
        param_10 = (i32(_e276) - 1i);
        param_11 = (_e279 - _e280);
        let _e283 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_9), (&param_10), (&param_11));
        local_10 = _e283;
    }
    let _e284 = local_10;
    seen = _e284;
    let _e285 = (*setting);
    if (_e285 <= 0.5f) {
        let _e287 = seen;
        return _e287;
    }
    let _e288 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e288);
    let _e291 = size[0u];
    edge = (_e291 / 6i);
    let _e293 = (*setting);
    slot = (i32(_e293) - 1i);
    let _e297 = size[1u];
    let _e298 = edge;
    rows = (_e297 / _e298);
    let _e300 = (*kind);
    let _e301 = (_e300 > 0.5f);
    phi_1974_ = _e301;
    if _e301 {
        let _e303 = more[2u];
        phi_1974_ = (_e303 <= 0f);
    }
    let _e306 = phi_1974_;
    if _e306 {
        local_11 = 0i;
    } else {
        let _e307 = (*p_3);
        let _e308 = (*position);
        param_12 = (_e307 - _e308);
        let _e310 = pointFace_u0028_vf3_u003b((&param_12));
        local_11 = _e310;
    }
    let _e311 = local_11;
    face = _e311;
    let _e312 = slot;
    let _e313 = rows;
    let _e315 = face;
    let _e317 = slot;
    let _e318 = rows;
    cell = vec2<i32>(((_e312 / _e313) + _e315), (_e317 - (i32(floor((f32(_e317) / f32(_e318)))) * _e318)));
    let _e330 = unnamed.localLights[0i][0u];
    let _e334 = cell[1u];
    let _e337 = cell[0u];
    at_4 = ((4i * i32(_e330)) + (4i * ((6i * _e334) + _e337)));
    let _e341 = at_4;
    param_13 = _e341;
    let _e342 = lightTexel_u0028_i1_u003b((&param_13));
    let _e343 = at_4;
    param_14 = (_e343 + 1i);
    let _e345 = lightTexel_u0028_i1_u003b((&param_14));
    let _e346 = at_4;
    param_15 = (_e346 + 2i);
    let _e348 = lightTexel_u0028_i1_u003b((&param_15));
    let _e349 = at_4;
    param_16 = (_e349 + 3i);
    let _e351 = lightTexel_u0028_i1_u003b((&param_16));
    let _e373 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e342.x, _e342.y, _e342.z, _e342.w), vec4<f32>(_e345.x, _e345.y, _e345.z, _e345.w), vec4<f32>(_e348.x, _e348.y, _e348.z, _e348.w), vec4<f32>(_e351.x, _e351.y, _e351.z, _e351.w)) * vec4<f32>(_e373.x, _e373.y, _e373.z, 1f));
    let _e380 = clip[3u];
    if (_e380 <= 0f) {
        let _e382 = seen;
        return _e382;
    }
    let _e383 = clip;
    let _e386 = clip[3u];
    q_2 = (_e383.xyz / vec3(_e386));
    let _e390 = q_2[2u];
    let _e391 = (_e390 < 0f);
    phi_2074_ = _e391;
    if !(_e391) {
        let _e394 = q_2[2u];
        phi_2074_ = (_e394 > 1f);
    }
    let _e397 = phi_2074_;
    phi_2085_ = _e397;
    if !(_e397) {
        let _e399 = q_2;
        phi_2085_ = any((abs(_e399.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e405 = phi_2085_;
    if _e405 {
        let _e406 = seen;
        return _e406;
    }
    let _e407 = q_2;
    uv_4 = ((_e407.xy * 0.5f) + vec2(0.5f));
    let _e413 = uv_4[1u];
    uv_4[1u] = (1f - _e413);
    let _e416 = uv_4;
    let _e417 = edge;
    let _e421 = edge;
    texel_3 = clamp(vec2<i32>((_e416 * f32(_e417))), vec2<i32>(0i, 0i), vec2((_e421 - 1i)));
    let _e426 = q_2[2u];
    let _e427 = edge;
    let _e428 = cell;
    let _e431 = texel_3;
    let _e433 = textureLoad(localShadowMapTexture, ((vec2(_e427) * _e428) + _e431), 0i);
    lit = step(_e426, _e433.x);
    let _e436 = seen;
    let _e437 = lit;
    let _e438 = (*setting);
    return (_e436 * mix(_e437, 1f, fract(_e438)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e221 = (*g);
    let _e222 = (*g);
    let _e225 = (*g);
    let _e227 = (*c_3);
    d = ((1f + (_e221 * _e222)) - ((2f * _e225) * _e227));
    let _e230 = (*g);
    let _e231 = (*g);
    let _e234 = d;
    let _e236 = d;
    return ((1f - (_e230 * _e231)) / ((12.566371f * _e234) * sqrt(_e236)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_17: f32;
    var param_18: f32;

    let _e224 = (*mean);
    even = length(_e224);
    let _e226 = (*g_1);
    let _e227 = even;
    let _e229 = (*ray_2);
    let _e230 = (*mean);
    let _e233 = even;
    param_17 = (_e226 * _e227);
    param_18 = (-(dot(_e229, _e230)) / max(_e233, 0.000001f));
    let _e236 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
    return _e236;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_12: vec3<f32>;

    let _e223 = (*a_2);
    let _e224 = (*b);
    across = cross(_e223, _e224);
    let _e226 = across;
    sine = length(_e226);
    let _e228 = sine;
    if (_e228 > 0.0000001f) {
        let _e230 = across;
        let _e231 = sine;
        let _e232 = (*a_2);
        let _e233 = (*b);
        let _e237 = sine;
        local_12 = (_e230 * ((0.5f * atan2(_e231, dot(_e232, _e233))) / _e237));
    } else {
        local_12 = vec3<f32>(0f, 0f, 0f);
    }
    let _e240 = local_12;
    return _e240;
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
    var param_19: vec3<f32>;
    var param_20: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;

    let _e248 = (*axis);
    let _e249 = (*offset);
    ahead = dot(_e248, _e249);
    let _e251 = (*offset);
    let _e252 = (*offset);
    d2_ = dot(_e251, _e252);
    let _e254 = ahead;
    if (_e254 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e256 = (*side_2);
    wide = length(_e256);
    let _e258 = (*rise);
    tall = length(_e258);
    let _e260 = d2_;
    let _e261 = wide;
    let _e262 = wide;
    let _e264 = tall;
    let _e265 = tall;
    if (_e260 > (400f * max((_e261 * _e262), (_e264 * _e265)))) {
        let _e270 = (*offset);
        let _e271 = ahead;
        let _e272 = d2_;
        let _e278 = d2_;
        return (vec4<f32>(_e270.x, _e270.y, _e270.z, (_e271 / _e272)) * inverseSqrt(_e278));
    }
    let _e281 = (*offset);
    let _e282 = (*side_2);
    let _e284 = wide;
    x = (dot(_e281, _e282) / _e284);
    let _e286 = (*offset);
    let _e287 = (*rise);
    let _e289 = tall;
    y = (dot(_e286, _e287) / _e289);
    let _e291 = x;
    let _e292 = wide;
    let _e294 = x;
    let _e295 = wide;
    u = vec2<f32>((_e291 - _e292), (_e294 + _e295));
    let _e298 = y;
    let _e299 = tall;
    let _e301 = y;
    let _e302 = tall;
    v = vec2<f32>((_e298 - _e299), (_e301 + _e302));
    let _e305 = u;
    across_1 = _e305.xyxy;
    let _e307 = v;
    up = _e307.xxyy;
    let _e309 = across_1;
    let _e310 = up;
    let _e312 = ahead;
    let _e313 = across_1;
    let _e314 = across_1;
    let _e316 = up;
    let _e317 = up;
    let _e320 = ahead;
    let _e321 = ahead;
    corner_1 = atan(((_e309 * _e310) / (sqrt((((_e313 * _e314) + (_e316 * _e317)) + vec4((_e320 * _e321)))) * _e312)));
    let _e330 = corner_1[0u];
    let _e332 = corner_1[1u];
    let _e335 = corner_1[2u];
    let _e338 = corner_1[3u];
    angle = max((((_e330 - _e332) - _e335) + _e338), 0.000000001f);
    let _e341 = (*offset);
    let _e342 = (*side_2);
    let _e344 = (*rise);
    a_3 = normalize(((_e341 - _e342) - _e344));
    let _e347 = (*offset);
    let _e348 = (*side_2);
    let _e350 = (*rise);
    b_1 = normalize(((_e347 + _e348) - _e350));
    let _e353 = (*offset);
    let _e354 = (*side_2);
    let _e356 = (*rise);
    c_4 = normalize(((_e353 + _e354) + _e356));
    let _e359 = (*offset);
    let _e360 = (*side_2);
    let _e362 = (*rise);
    d_1 = normalize(((_e359 - _e360) + _e362));
    let _e365 = a_3;
    param_19 = _e365;
    let _e366 = b_1;
    param_20 = _e366;
    let _e367 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_19), (&param_20));
    let _e368 = b_1;
    param_21 = _e368;
    let _e369 = c_4;
    param_22 = _e369;
    let _e370 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    let _e372 = c_4;
    param_23 = _e372;
    let _e373 = d_1;
    param_24 = _e373;
    let _e374 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_23), (&param_24));
    let _e376 = d_1;
    param_25 = _e376;
    let _e377 = a_3;
    param_26 = _e377;
    let _e378 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_25), (&param_26));
    flow = (((_e367 + _e370) + _e374) + _e378);
    let _e380 = flow;
    let _e381 = (*axis);
    let _e385 = flow;
    flow = (_e385 * select(1f, -1f, (dot(_e380, _e381) < 0f)));
    let _e387 = flow;
    let _e388 = angle;
    let _e389 = flow;
    let _e393 = (_e387 / vec3(max(_e388, length(_e389))));
    let _e394 = angle;
    let _e395 = (*size_1);
    return vec4<f32>(_e393.x, _e393.y, _e393.z, min((_e394 / _e395), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_27: i32;
    var local_13: f32;

    let _e224 = (*kind_1);
    if (abs((_e224 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e231 = unnamed.localLights[1i][3u];
    let _e233 = (*i_3);
    let _e237 = unnamed.localLights[0i][0u];
    param_27 = (i32(_e231) + (3i * (_e233 - i32(_e237))));
    let _e242 = lightTexel_u0028_i1_u003b((&param_27));
    power = _e242.y;
    let _e244 = power;
    if (_e244 == 0f) {
        local_13 = 1f;
    } else {
        let _e246 = (*d2_1);
        let _e248 = power;
        local_13 = pow(max(_e246, 0.0001f), _e248);
    }
    let _e250 = local_13;
    return _e250;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_4: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_3: ptr<function, vec3<f32>>, g_2: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_14: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_28: i32;
    var entry: vec2<f32>;
    var local_15: vec2<f32>;
    var first_1: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k_1: i32;
    var item: i32;
    var i_4: i32;
    var param_29: i32;
    var source: vec4<f32>;
    var param_30: i32;
    var intensity: vec4<f32>;
    var param_31: i32;
    var delta: vec3<f32>;
    var d2_2: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var scattered: f32;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_32: i32;
    var param_33: f32;
    var param_34: f32;
    var settings: vec4<f32>;
    var param_35: i32;
    var more_1: i32;
    var size_2: f32;
    var local_16: f32;
    var param_36: i32;
    var axis_1: vec3<f32>;
    var param_37: i32;
    var glow: vec4<f32>;
    var param_38: i32;
    var param_39: i32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: f32;
    var param_45: f32;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;
    var cone: vec4<f32>;
    var param_48: i32;
    var angle_1: f32;
    var local_17: f32;
    var param_49: f32;
    var param_50: f32;
    var param_51: i32;
    var param_52: f32;
    var param_53: f32;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_2762_: bool;

    let _e287 = unnamed.localLights[0i][0u];
    if (_e287 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e291 = unnamed.localLights[1i];
    grid = _e291;
    let _e294 = unnamed.localLights[2i];
    slices = _e294;
    let _e295 = (*range);
    let _e297 = slices[0u];
    if (_e295 <= _e297) {
        local_14 = 0i;
    } else {
        let _e299 = (*range);
        let _e301 = slices[0u];
        let _e305 = slices[1u];
        local_14 = i32(floor((log((_e299 / _e301)) * _e305)));
    }
    let _e309 = local_14;
    slice = _e309;
    let _e310 = slice;
    let _e312 = grid[2u];
    if (_e310 >= i32(_e312)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e315 = slice;
    let _e317 = grid[1u];
    let _e321 = (*tile)[1u];
    let _e324 = grid[0u];
    let _e328 = (*tile)[0u];
    cluster = ((((_e315 * i32(_e317)) + _e321) * i32(_e324)) + _e328);
    let _e331 = grid[3u];
    let _e333 = cluster;
    param_28 = (i32(_e331) + (_e333 / 2i));
    let _e336 = lightTexel_u0028_i1_u003b((&param_28));
    ranges = _e336;
    let _e337 = cluster;
    if ((_e337 & 1i) == 0i) {
        let _e340 = ranges;
        local_15 = _e340.xy;
    } else {
        let _e342 = ranges;
        local_15 = _e342.zw;
    }
    let _e344 = local_15;
    entry = _e344;
    let _e346 = entry[0u];
    first_1 = i32(_e346);
    let _e349 = entry[1u];
    count_1 = i32(_e349);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e351 = k_1;
        let _e352 = count_1;
        if (_e351 < _e352) {
            let _e354 = first_1;
            let _e355 = k_1;
            item = (_e354 + _e355);
            let _e358 = slices[2u];
            let _e360 = item;
            param_29 = (i32(_e358) + (_e360 / 4i));
            let _e363 = lightTexel_u0028_i1_u003b((&param_29));
            let _e364 = item;
            let _e365 = (_e364 & 3i);
            i_4 = i32(select(select(select(_e363[0i], _e363[1i], (1i == _e365)), _e363[2i], (2i == _e365)), _e363[3i], (3i == _e365)));
            let _e381 = i_4;
            param_30 = (4i * _e381);
            let _e383 = lightTexel_u0028_i1_u003b((&param_30));
            source = _e383;
            let _e384 = i_4;
            param_31 = ((4i * _e384) + 1i);
            let _e387 = lightTexel_u0028_i1_u003b((&param_31));
            intensity = _e387;
            let _e388 = source;
            let _e390 = (*p_4);
            delta = (_e388.xyz - _e390);
            let _e392 = delta;
            let _e393 = delta;
            d2_2 = dot(_e392, _e393);
            let _e396 = source[3u];
            let _e398 = source[3u];
            r2_ = (_e396 * _e398);
            let _e400 = d2_2;
            let _e402 = d2_2;
            let _e403 = r2_;
            if ((_e400 <= 0.00000000000000000001f) || (_e402 >= _e403)) {
                continue;
            }
            let _e406 = delta;
            let _e407 = d2_2;
            toward = (_e406 * inverseSqrt(_e407));
            scattered = 0f;
            let _e410 = d2_2;
            let _e411 = r2_;
            ratio = (_e410 / _e411);
            let _e413 = ratio;
            let _e414 = ratio;
            cutoff = max(0f, (1f - (_e413 * _e414)));
            let _e418 = cutoff;
            let _e419 = cutoff;
            let _e421 = d2_2;
            let _e424 = i_4;
            param_32 = _e424;
            let _e426 = intensity[3u];
            param_33 = _e426;
            let _e427 = d2_2;
            param_34 = _e427;
            let _e428 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_32), (&param_33), (&param_34));
            attenuation = (((_e418 * _e419) / max(_e421, 0.01f)) * _e428);
            let _e430 = i_4;
            param_35 = ((4i * _e430) + 3i);
            let _e433 = lightTexel_u0028_i1_u003b((&param_35));
            settings = _e433;
            let _e435 = grid[3u];
            let _e437 = i_4;
            let _e441 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e435) + (3i * (_e437 - i32(_e441))));
            let _e447 = intensity[3u];
            if (_e447 > 1.5f) {
                let _e449 = more_1;
                param_36 = _e449;
                let _e450 = lightTexel_u0028_i1_u003b((&param_36));
                local_16 = _e450.z;
            } else {
                local_16 = 0f;
            }
            let _e452 = local_16;
            size_2 = _e452;
            let _e453 = size_2;
            if (_e453 > 0f) {
                let _e455 = i_4;
                param_37 = ((4i * _e455) + 2i);
                let _e458 = lightTexel_u0028_i1_u003b((&param_37));
                axis_1 = _e458.xyz;
                let _e460 = delta;
                let _e462 = more_1;
                param_38 = (_e462 + 1i);
                let _e464 = lightTexel_u0028_i1_u003b((&param_38));
                let _e465 = more_1;
                param_39 = (_e465 + 2i);
                let _e467 = lightTexel_u0028_i1_u003b((&param_39));
                param_40 = -(_e460);
                let _e468 = axis_1;
                param_41 = _e468;
                param_42 = _e464.xyz;
                param_43 = _e467.xyz;
                let _e471 = size_2;
                param_44 = _e471;
                let _e472 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42), (&param_43), (&param_44));
                glow = _e472;
                let _e474 = glow[3u];
                if (_e474 <= 0f) {
                    continue;
                }
                let _e476 = d2_2;
                let _e479 = glow[3u];
                let _e481 = attenuation;
                attenuation = (_e481 * (max(_e476, 0.01f) * _e479));
                let _e483 = (*g_2);
                param_45 = _e483;
                let _e484 = (*ray_3);
                param_46 = _e484;
                let _e485 = glow;
                param_47 = _e485.xyz;
                let _e487 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_45), (&param_46), (&param_47));
                scattered = _e487;
            } else {
                let _e489 = intensity[3u];
                if (_e489 > 0.5f) {
                    let _e491 = i_4;
                    param_48 = ((4i * _e491) + 2i);
                    let _e494 = lightTexel_u0028_i1_u003b((&param_48));
                    cone = _e494;
                    let _e495 = cone;
                    let _e497 = toward;
                    angle_1 = dot(_e495.xyz, -(_e497));
                    let _e500 = angle_1;
                    let _e502 = cone[3u];
                    if (_e500 <= _e502) {
                        continue;
                    }
                    let _e505 = settings[0u];
                    let _e507 = cone[3u];
                    if (_e505 > _e507) {
                        let _e510 = cone[3u];
                        let _e512 = settings[0u];
                        let _e513 = angle_1;
                        let _e515 = attenuation;
                        attenuation = (_e515 * smoothstep(_e510, _e512, _e513));
                    }
                }
            }
            let _e518 = settings[2u];
            let _e519 = size_2;
            if (_e519 > 0f) {
                let _e521 = scattered;
                local_17 = _e521;
            } else {
                let _e522 = (*ray_3);
                let _e523 = toward;
                let _e525 = (*g_2);
                param_49 = _e525;
                param_50 = dot(_e522, _e523);
                let _e526 = phase_u0028_f1_u003b_f1_u003b((&param_49), (&param_50));
                local_17 = _e526;
            }
            let _e527 = local_17;
            let _e529 = attenuation;
            attenuation = (_e529 * (_e518 * _e527));
            let _e531 = attenuation;
            let _e532 = (_e531 > 0f);
            phi_2762_ = _e532;
            if _e532 {
                let _e534 = settings[1u];
                phi_2762_ = (_e534 > 0.5f);
            }
            let _e537 = phi_2762_;
            if _e537 {
                let _e538 = i_4;
                param_51 = _e538;
                let _e540 = settings[1u];
                param_52 = _e540;
                let _e542 = intensity[3u];
                param_53 = _e542;
                let _e543 = source;
                param_54 = _e543.xyz;
                let _e545 = (*p_4);
                param_55 = _e545;
                let _e546 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_51), (&param_52), (&param_53), (&param_54), (&param_55));
                let _e547 = attenuation;
                attenuation = (_e547 * _e546);
            }
            let _e549 = intensity;
            let _e551 = attenuation;
            let _e553 = sum;
            sum = (_e553 + (_e549.xyz * _e551));
            continue;
        } else {
            break;
        }
        continuing {
            let _e555 = k_1;
            k_1 = (_e555 + 1i);
        }
    }
    let _e557 = sum;
    return _e557;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, t: ptr<function, f32>, ray_4: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: f32;
    var param_58: vec2<i32>;
    var param_59: vec3<f32>;
    var param_60: f32;
    var lit_1: f32;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec4<f32>;
    var param_66: vec4<f32>;

    let _e241 = unnamed_1.fogData[5i];
    let _e247 = unnamed.weatherData[1i][2u];
    let _e250 = unnamed.weatherData[3i];
    sky = ((_e241.xyz * 3.1415927f) + (_e250.xyz * _e247));
    let _e257 = unnamed_1.fogData[4i][1u];
    if (_e257 > 0f) {
        let _e262 = unnamed_1.fogData[4i][1u];
        let _e264 = (*p_5);
        param_56 = _e264;
        let _e265 = (*t);
        param_57 = _e265;
        let _e266 = (*tile_1);
        param_58 = _e266;
        let _e267 = (*ray_4);
        param_59 = _e267;
        param_60 = 0f;
        let _e268 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_56), (&param_57), (&param_58), (&param_59), (&param_60));
        let _e270 = sky;
        sky = (_e270 + (_e268 * (_e262 * 4f)));
    }
    let _e273 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e273, 0f));
    let _e276 = lit_1;
    if (_e276 > 0f) {
        let _e278 = (*p_5);
        param_61 = _e278;
        let _e279 = sunShadow_u0028_vf3_u003b((&param_61));
        let _e280 = (*p_5);
        param_62 = _e280;
        let _e281 = smokeSun_u0028_vf3_u003b((&param_62));
        let _e283 = lit_1;
        lit_1 = (_e283 * (_e279 * _e281));
    }
    let _e285 = (*clouds);
    let _e286 = lit_1;
    if (_e285 && (_e286 > 0f)) {
        let _e289 = (*p_5);
        param_63 = _e289;
        let _e290 = (*l_1);
        param_64 = _e290;
        let _e292 = unnamed.cloudLayer;
        param_65 = _e292;
        let _e294 = unnamed.cloudMap;
        param_66 = _e294;
        let _e295 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_63), (&param_64), (&param_65), (&param_66));
        let _e296 = lit_1;
        lit_1 = (_e296 * _e295);
    }
    let _e300 = unnamed.weatherData[20i];
    let _e302 = sky;
    let _e303 = (*sun);
    let _e304 = lit_1;
    let _e308 = unnamed_1.fogData[48i];
    return (_e300.xyz * (_e302 + (_e308.xyz * (_e303 * _e304))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e224 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e224);
    let _e226 = side_3;
    let _e228 = (*at_5);
    (*at_5) = (_e228 & vec2((_e226 - 1i)));
    let _e231 = (*layer_1);
    let _e232 = side_3;
    let _e238 = (*at_5)[0u];
    let _e243 = (*at_5)[1u];
    let _e245 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e231 * (_e232 >> u32(2i)))) + (_e238 >> u32(2i))), _e243), 0i);
    let _e247 = (*at_5)[0u];
    let _e248 = (_e247 & 3i);
    return select(select(select(_e245[0i], _e245[1i], (1i == _e248)), _e245[2i], (2i == _e248)), _e245[3i], (3i == _e248));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_6: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_18: f32;
    var window: vec4<f32>;
    var at_6: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_4: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_67: vec2<i32>;
    var param_68: i32;
    var param_69: vec2<i32>;
    var param_70: i32;
    var param_71: vec2<i32>;
    var param_72: i32;
    var param_73: vec2<i32>;
    var param_74: i32;
    var covered: vec4<f32>;
    var phi_796_: bool;

    let _e239 = (*layer_2);
    if (_e239 == 0i) {
        let _e244 = unnamed.rainMap[2i][2u];
        local_18 = _e244;
    } else {
        let _e248 = unnamed.rainMap[2i][3u];
        local_18 = _e248;
    }
    let _e249 = local_18;
    if (_e249 < 0.5f) {
        return 0f;
    }
    let _e251 = (*layer_2);
    let _e254 = unnamed.rainMap[_e251];
    window = _e254;
    let _e255 = (*p_6);
    let _e257 = window;
    let _e260 = (*p_6)[1u];
    let _e266 = unnamed.rainMap[2i][0u];
    let _e269 = (*n_2);
    at_6 = ((((_e255.xz + (_e257.zw * _e260)) / vec2(_e266)) + (_e269.xz * 1.5f)) - vec2(0.5f));
    let _e276 = (*p_6)[1u];
    let _e280 = unnamed.rainMap[2i][0u];
    let _e283 = (*n_2)[1u];
    height = (_e276 + ((1.5f * _e280) * _e283));
    let _e286 = at_6;
    first_2 = floor(_e286);
    let _e288 = first_2;
    let _e289 = window;
    inside_1 = (_e288 - _e289.xy);
    let _e292 = inside_1;
    let _e294 = any((_e292 < vec2<f32>(0f, 0f)));
    phi_796_ = _e294;
    if !(_e294) {
        let _e296 = inside_1;
        let _e300 = unnamed.rainMap[2i][1u];
        phi_796_ = any((_e296 >= vec2((_e300 - 1f))));
    }
    let _e306 = phi_796_;
    if _e306 {
        return 0f;
    }
    let _e307 = first_2;
    texel_4 = vec2<i32>(_e307);
    let _e309 = at_6;
    let _e310 = first_2;
    f_3 = (_e309 - _e310);
    let _e312 = texel_4;
    param_67 = _e312;
    let _e313 = (*layer_2);
    param_68 = _e313;
    let _e314 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_67), (&param_68));
    let _e315 = texel_4;
    param_69 = (_e315 + vec2<i32>(1i, 0i));
    let _e317 = (*layer_2);
    param_70 = _e317;
    let _e318 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_69), (&param_70));
    let _e319 = texel_4;
    param_71 = (_e319 + vec2<i32>(0i, 1i));
    let _e321 = (*layer_2);
    param_72 = _e321;
    let _e322 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_71), (&param_72));
    let _e323 = texel_4;
    param_73 = (_e323 + vec2<i32>(1i, 1i));
    let _e325 = (*layer_2);
    param_74 = _e325;
    let _e326 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_73), (&param_74));
    above = vec4<f32>(_e314, _e318, _e322, _e326);
    let _e328 = above;
    let _e329 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e328 > vec4(_e329)));
    let _e334 = covered[0u];
    let _e336 = covered[1u];
    let _e338 = f_3[0u];
    let _e341 = covered[2u];
    let _e343 = covered[3u];
    let _e345 = f_3[0u];
    let _e348 = f_3[1u];
    return mix(mix(_e334, _e336, _e338), mix(_e341, _e343, _e345), _e348);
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

    let _e232 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e232);
    let _e236 = unnamed.weatherData[2i];
    let _e241 = unnamed.weatherData[3i][3u];
    slant = (_e236.xy / vec2(max(_e241, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e245 = i_5;
        if (_e245 < 8i) {
            let _e247 = i_5;
            let _e248 = count_2;
            if (_e247 >= _e248) {
                break;
            }
            let _e250 = i_5;
            let _e255 = unnamed.weatherData[(4i + (2i * _e250))];
            lo = _e255.xyz;
            let _e257 = i_5;
            let _e262 = unnamed.weatherData[(5i + (2i * _e257))];
            hi = _e262.xyz;
            let _e265 = lo[1u];
            let _e267 = (*p_7)[1u];
            h_1 = (_e265 - _e267);
            let _e269 = h_1;
            if (_e269 < 0f) {
                continue;
            }
            let _e271 = (*p_7);
            let _e273 = slant;
            let _e274 = h_1;
            q_3 = (_e271.xz - (_e273 * _e274));
            let _e278 = q_3[0u];
            let _e280 = lo[0u];
            let _e283 = hi[0u];
            let _e285 = q_3[0u];
            let _e289 = q_3[1u];
            let _e291 = lo[2u];
            let _e294 = hi[2u];
            let _e296 = q_3[1u];
            inside_2 = min(min((_e278 - _e280), (_e283 - _e285)), min((_e289 - _e291), (_e294 - _e296)));
            let _e300 = h_1;
            edge_1 = (0.08f + (0.03f * _e300));
            let _e303 = cover;
            let _e304 = edge_1;
            let _e306 = edge_1;
            let _e307 = inside_2;
            cover = max(_e303, smoothstep(-(_e304), _e306, _e307));
            continue;
        } else {
            break;
        }
        continuing {
            let _e310 = i_5;
            i_5 = (_e310 + 1i);
        }
    }
    let _e312 = cover;
    return _e312;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: i32;

    let _e224 = (*p_8);
    param_75 = _e224;
    let _e225 = shelterCover_u0028_vf3_u003b((&param_75));
    let _e226 = (*p_8);
    param_76 = _e226;
    param_77 = vec3<f32>(0f, 1f, 0f);
    let _e227 = (*layer_3);
    param_78 = _e227;
    let _e228 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_76), (&param_77), (&param_78));
    return max(_e225, _e228);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e220 = (*p_9);
    a_4 = fract((_e220.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e224 = a_4;
    let _e225 = a_4;
    let _e230 = a_4;
    a_4 = (_e230 + vec3(dot(_e224, (_e225.yzx + vec3(33.33f)))));
    let _e234 = a_4[0u];
    let _e236 = a_4[1u];
    let _e239 = a_4[2u];
    return fract(((_e234 + _e236) * _e239));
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
    var seen_1: f32;
    var around: f32;
    var width: f32;
    var x_1: f32;
    var column: f32;
    var y_1: f32;
    var param_79: vec2<f32>;
    var cell_1: vec2<f32>;
    var param_80: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across_2: f32;
    var param_81: vec2<f32>;
    var along: f32;
    var param_82: vec2<f32>;
    var a_5: f32;
    var param_83: vec2<f32>;
    var param_84: vec3<f32>;
    var param_85: i32;
    var param_86: vec3<f32>;
    var param_87: f32;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: f32;
    var param_91: vec2<i32>;
    var param_92: bool;
    var param_93: f32;
    var fall: f32;
    var x_2: f32;
    var y_2: f32;
    var cell_2: vec2<f32>;
    var param_94: vec2<f32>;
    var center: vec2<f32>;
    var param_95: vec2<f32>;
    var param_96: vec2<f32>;
    var param_97: vec2<f32>;
    var r: f32;
    var a_6: f32;
    var param_98: vec3<f32>;
    var param_99: i32;
    var param_100: vec3<f32>;
    var param_101: f32;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: f32;
    var param_105: vec2<i32>;
    var param_106: bool;
    var param_107: f32;
    var phi_3456_: bool;
    var phi_3599_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e294 = unnamed.weatherData[21i][0u];
    rain = _e294;
    let _e298 = unnamed.weatherData[21i][1u];
    snow = _e298;
    let _e299 = (*ray_5);
    let _e301 = (*ray_5);
    flat2_ = dot(_e299.xz, _e301.xz);
    let _e304 = rain;
    let _e305 = snow;
    let _e308 = flat2_;
    if (((_e304 + _e305) <= 0f) || (_e308 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e311 = flat2_;
    flatLength = sqrt(_e311);
    let _e314 = (*ray_5)[2u];
    let _e316 = (*ray_5)[0u];
    angle_2 = atan2(_e314, _e316);
    let _e319 = (*ray_5)[2u];
    let _e322 = (*ray_5)[0u];
    let _e324 = flatLength;
    tangent = (vec2<f32>(-(_e319), _e322) / vec2(_e324));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e327 = layer_4;
        if (_e327 < 6i) {
            let _e329 = layer_4;
            radius = (1.5f * exp2(f32(_e329)));
            let _e333 = radius;
            let _e334 = flatLength;
            t_1 = (_e333 / _e334);
            let _e336 = t_1;
            let _e337 = (*dist);
            if (_e336 >= _e337) {
                break;
            }
            let _e339 = (*eye);
            let _e340 = (*ray_5);
            let _e341 = t_1;
            p_10 = (_e339 + (_e340 * _e341));
            let _e344 = angle_2;
            let _e345 = radius;
            u_1 = (_e344 * _e345);
            let _e347 = layer_4;
            seed = (f32(_e347) * 13.7f);
            let _e350 = covered_1;
            let _e352 = (*clearing);
            let _e354 = t_1;
            let _e355 = (*limit);
            seen_1 = ((1f - _e350) * pow(max(_e352, 0.000001f), min((_e354 / _e355), 1f)));
            let _e360 = rain;
            if (_e360 > 0f) {
                let _e362 = radius;
                let _e364 = radius;
                around = floor(((6.2831855f * _e362) / (0.09f + (0.02f * _e364))));
                let _e369 = radius;
                let _e371 = around;
                width = ((6.2831855f * _e369) / _e371);
                let _e373 = u_1;
                let _e375 = p_10[1u];
                let _e378 = unnamed.weatherData[2i];
                let _e380 = tangent;
                let _e385 = width;
                x_1 = ((_e373 + ((_e375 * dot(_e378.xy, _e380)) / 9f)) / _e385);
                let _e387 = x_1;
                let _e388 = floor(_e387);
                let _e389 = around;
                column = (_e388 - (floor((_e388 / _e389)) * _e389));
                let _e395 = p_10[1u];
                let _e396 = (*time_1);
                let _e400 = column;
                let _e401 = seed;
                param_79 = vec2<f32>(_e400, (_e401 + 5.3f));
                let _e404 = hash21_u0028_vf2_u003b((&param_79));
                y_1 = (((_e395 + (9f * _e396)) / 1.2f) + _e404);
                let _e406 = column;
                let _e407 = y_1;
                let _e410 = seed;
                cell_1 = (vec2<f32>(_e406, floor(_e407)) + vec2(_e410));
                let _e413 = cell_1;
                param_80 = _e413;
                let _e414 = hash21_u0028_vf2_u003b((&param_80));
                let _e415 = rain;
                if (_e414 < _e415) {
                    let _e417 = radius;
                    real = (0.0015f + (0.0005f * _e417));
                    let _e420 = real;
                    let _e421 = (*pixelAngle);
                    let _e422 = t_1;
                    let _e425 = width;
                    drawn = min(max(_e420, (_e421 * _e422)), (0.2f * _e425));
                    let _e428 = x_1;
                    let _e431 = cell_1;
                    param_81 = (_e431 + vec2(3.1f));
                    let _e434 = hash21_u0028_vf2_u003b((&param_81));
                    let _e438 = width;
                    let _e440 = drawn;
                    across_2 = ((abs(((fract(_e428) - 0.2f) - (0.6f * _e434))) * _e438) / _e440);
                    let _e442 = y_1;
                    let _e444 = cell_1;
                    param_82 = (_e444 + vec2(7.7f));
                    let _e447 = hash21_u0028_vf2_u003b((&param_82));
                    along = (((fract(_e442) - (_e447 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e452 = across_2;
                    let _e455 = along;
                    let _e457 = along;
                    let _e462 = real;
                    let _e463 = drawn;
                    a_5 = ((max((1f - _e452), 0f) * clamp(((5f * _e455) * (1f - _e457)), 0f, 1f)) * min((_e462 / _e463), 1f));
                    let _e467 = cell_1;
                    param_83 = (_e467 + vec2(11.9f));
                    let _e470 = hash21_u0028_vf2_u003b((&param_83));
                    let _e473 = radius;
                    let _e475 = (*dist);
                    let _e476 = t_1;
                    let _e480 = a_5;
                    a_5 = (_e480 * ((0.3f * (0.5f + _e470)) * smoothstep(0f, (0.1f * _e473), (_e475 - _e476))));
                    let _e482 = a_5;
                    let _e483 = (_e482 > 0f);
                    phi_3456_ = _e483;
                    if _e483 {
                        let _e484 = p_10;
                        param_84 = _e484;
                        param_85 = 0i;
                        let _e485 = airCover_u0028_vf3_u003b_i1_u003b((&param_84), (&param_85));
                        phi_3456_ = (_e485 <= 0.5f);
                    }
                    let _e488 = phi_3456_;
                    if _e488 {
                        let _e489 = a_5;
                        let _e490 = seen_1;
                        let _e492 = p_10;
                        param_86 = _e492;
                        let _e493 = t_1;
                        param_87 = _e493;
                        let _e494 = (*ray_5);
                        param_88 = _e494;
                        let _e495 = (*l_2);
                        param_89 = _e495;
                        let _e496 = (*time_1);
                        param_90 = _e496;
                        let _e497 = (*tile_2);
                        param_91 = _e497;
                        let _e498 = (*clouds_1);
                        param_92 = _e498;
                        param_93 = 0.6f;
                        let _e499 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_86), (&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93));
                        let _e501 = (*glow_1);
                        (*glow_1) = (_e501 + (_e499 * (_e489 * _e490)));
                    }
                }
            }
            let _e503 = snow;
            let _e505 = layer_4;
            if ((_e503 > 0f) && (_e505 < 4i)) {
                fall = 1.4f;
                let _e508 = u_1;
                let _e510 = p_10[1u];
                let _e513 = unnamed.weatherData[2i];
                let _e515 = tangent;
                let _e518 = fall;
                x_2 = (_e508 + ((_e510 * dot(_e513.xy, _e515)) / _e518));
                let _e522 = p_10[1u];
                let _e523 = fall;
                let _e524 = (*time_1);
                y_2 = (_e522 + (_e523 * _e524));
                let _e527 = x_2;
                let _e528 = y_2;
                let _e533 = seed;
                cell_2 = ((floor((vec2<f32>(_e527, _e528) / vec2(0.35f))) + vec2(_e533)) + vec2(41f));
                let _e538 = cell_2;
                param_94 = _e538;
                let _e539 = hash21_u0028_vf2_u003b((&param_94));
                let _e540 = snow;
                if (_e539 < _e540) {
                    let _e542 = x_2;
                    let _e543 = y_2;
                    let _e550 = cell_2;
                    param_95 = (_e550 + vec2(1.3f));
                    let _e553 = hash21_u0028_vf2_u003b((&param_95));
                    let _e554 = cell_2;
                    param_96 = (_e554 + vec2(9.1f));
                    let _e557 = hash21_u0028_vf2_u003b((&param_96));
                    center = (((floor((vec2<f32>(_e542, _e543) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e553, _e557) * 0.6f)) * 0.35f);
                    let _e562 = (*time_1);
                    let _e564 = cell_2;
                    param_97 = (_e564 + vec2(4.4f));
                    let _e567 = hash21_u0028_vf2_u003b((&param_97));
                    let _e573 = center[0u];
                    center[0u] = (_e573 + (0.06f * sin(((_e562 * 1.7f) + (6.28f * _e567)))));
                    let _e576 = x_2;
                    let _e577 = y_2;
                    let _e579 = center;
                    let _e582 = radius;
                    r = (length((vec2<f32>(_e576, _e577) - _e579)) / (0.012f + (0.004f * _e582)));
                    let _e586 = r;
                    a_6 = ((1f - smoothstep(0.5f, 1f, _e586)) * 0.85f);
                    let _e590 = a_6;
                    let _e591 = (_e590 > 0f);
                    phi_3599_ = _e591;
                    if _e591 {
                        let _e592 = p_10;
                        param_98 = _e592;
                        param_99 = 1i;
                        let _e593 = airCover_u0028_vf3_u003b_i1_u003b((&param_98), (&param_99));
                        phi_3599_ = (_e593 <= 0.5f);
                    }
                    let _e596 = phi_3599_;
                    if _e596 {
                        let _e597 = a_6;
                        let _e598 = covered_1;
                        let _e602 = p_10;
                        param_100 = _e602;
                        let _e603 = t_1;
                        param_101 = _e603;
                        let _e604 = (*ray_5);
                        param_102 = _e604;
                        let _e605 = (*l_2);
                        param_103 = _e605;
                        let _e606 = (*time_1);
                        param_104 = _e606;
                        let _e607 = (*tile_2);
                        param_105 = _e607;
                        let _e608 = (*clouds_1);
                        param_106 = _e608;
                        param_107 = 1f;
                        let _e609 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107));
                        let _e611 = sum_1;
                        sum_1 = (_e611 + (_e609 * ((_e597 * (1f - _e598)) * 0.9f)));
                        let _e613 = a_6;
                        let _e614 = covered_1;
                        let _e617 = covered_1;
                        covered_1 = (_e617 + (_e613 * (1f - _e614)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e619 = layer_4;
            layer_4 = (_e619 + 1i);
        }
    }
    let _e621 = sum_1;
    let _e622 = covered_1;
    return vec4<f32>(_e621.x, _e621.y, _e621.z, _e622);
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
    var local_19: f32;
    var density: f32;

    let _e233 = (*p_11)[1u];
    let _e237 = unnamed_1.fogData[6i][0u];
    let _e242 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e233 - _e237) / _e242);
    let _e244 = h_2;
    let _e246 = h_2;
    if ((_e244 <= 0f) || (_e246 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e250 = (*p_11)[0u];
    let _e254 = unnamed_1.fogData[7i][0u];
    let _e257 = (*p_11)[1u];
    let _e261 = unnamed_1.fogData[6i][0u];
    let _e264 = (*p_11)[2u];
    let _e268 = unnamed_1.fogData[7i][1u];
    let _e274 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e250 - _e254), (_e257 - _e261), (_e264 - _e268)) / vec3(_e274));
    let _e277 = q_4;
    let _e279 = (_e277.xz * 0.23f);
    let _e283 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e279.x, _e279.y, 0.13f), 0f);
    let _e286 = q_4;
    let _e289 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e286.xz) * 0.57f);
    let _e293 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e289.x, _e289.y, 0.71f), 0f);
    field = ((0.62f * _e283.w) + (0.38f * _e293.w));
    let _e297 = field;
    let _e301 = unnamed_1.fogData[50i][0u];
    let _e306 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e297 - _e301) * _e306), 0f, 1f);
    let _e309 = place;
    if (_e309 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e311 = place;
    let _e315 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e311 * mix(0.25f, 0.75f, _e315)));
    let _e319 = h_2;
    let _e320 = top;
    y_3 = (_e319 / _e320);
    let _e322 = y_3;
    if (_e322 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e327 = unnamed_1.fogData[49i][0u];
    let _e329 = h_2;
    spread = (smoothstep(0.55f, 1f, _e327) * smoothstep(0.6f, 0.85f, _e329));
    let _e332 = h_2;
    let _e336 = unnamed_1.fogData[49i][0u];
    let _e341 = unnamed_1.fogData[49i][0u];
    let _e343 = q_4;
    let _e345 = (_e343.xz * 0.9f);
    let _e349 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e345.x, _e345.y, 0.37f), 0f);
    fold = (_e332 - (((0.1f * _e336) * _e341) * _e349.x));
    let _e353 = place;
    let _e355 = spread;
    let _e356 = place;
    let _e359 = y_3;
    let _e360 = y_3;
    let _e367 = unnamed_1.fogData[49i][0u];
    let _e372 = unnamed_1.fogData[49i][0u];
    let _e375 = fold;
    body = ((mix(sqrt(_e353), 1f, (_e355 * _e356)) * (1f - (_e359 * _e360))) * smoothstep(0f, (0.05f + ((0.12f * _e367) * _e372)), _e375));
    let _e378 = body;
    if (_e378 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e383 = unnamed_1.fogData[49i][1u];
    let _e386 = q_4[1u];
    q_4[1u] = (_e386 - (0.1f * _e383));
    let _e389 = body;
    let _e390 = q_4;
    let _e392 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e390 * 0.62f), 0f);
    left = (_e389 - (0.7f * (1f - _e392.x)));
    let _e397 = left;
    if (_e397 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e399 = (*detail);
    if (_e399 > 0i) {
        let _e401 = (*detail);
        if (_e401 > 1i) {
            let _e403 = q_4;
            let _e405 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e403 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_19 = (1f - _e405.y);
        } else {
            local_19 = 0.45f;
        }
        let _e408 = local_19;
        let _e410 = left;
        left = (_e410 - (0.3f * _e408));
    }
    let _e415 = unnamed_1.fogData[6i][3u];
    let _e416 = left;
    let _e423 = unnamed_1.fogData[49i][0u];
    let _e426 = h_2;
    density = ((_e415 * clamp((7f * _e416), 0f, 1f)) * mix((0.6f - (0.35f * _e423)), 1f, smoothstep(0f, 0.3f, _e426)));
    let _e430 = density;
    let _e435 = unnamed_1.fogData[6i][3u];
    let _e439 = unnamed_1.fogData[6i][1u];
    let _e441 = top;
    let _e442 = h_2;
    let _e445 = place;
    return vec2<f32>(max(_e430, 0f), (((_e435 * _e439) * (_e441 - _e442)) * _e445));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e221 = (*g_3);
    let _e222 = (*g_3);
    let _e225 = (*g_3);
    let _e227 = (*c_5);
    d_2 = ((1f + (_e221 * _e222)) - ((2f * _e225) * _e227));
    let _e230 = (*g_3);
    let _e231 = (*g_3);
    let _e234 = d_2;
    let _e236 = d_2;
    return ((1f - (_e230 * _e231)) / ((12.566371f * _e234) * sqrt(_e236)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset_1: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_20: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_21: vec3<f32>;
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
    var param_108: f32;
    var param_109: f32;
    var param_110: f32;
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: f32;
    var param_115: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: i32;
    var here: vec2<f32>;
    var param_118: vec3<f32>;
    var param_119: i32;
    var density_1: f32;
    var local_22: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_120: vec3<f32>;
    var param_121: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e271 = unnamed_1.fogData[1i];
    let _e275 = unnamed_1.fogData[1i];
    if (dot(_e271.xyz, _e275.xyz) > 0.000000000001f) {
        let _e281 = unnamed_1.fogData[1i];
        local_20 = normalize(_e281.xyz);
    } else {
        local_20 = vec3<f32>(0f, 0f, 0f);
    }
    let _e284 = local_20;
    l_3 = _e284;
    let _e288 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e288)));
    let _e292 = (*ray_6);
    let _e293 = l_3;
    facing = dot(_e292, _e293);
    let _e296 = l_3[1u];
    if (_e296 > 0f) {
        let _e301 = unnamed_1.fogData[4i][0u];
        let _e305 = unnamed_1.fogData[48i];
        let _e309 = l_3[1u];
        local_21 = ((_e305.xyz * (3.1415927f * _e301)) * smoothstep(0f, 0.02f, _e309));
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e312 = local_21;
    sun_1 = _e312;
    let _e314 = (*span)[1u];
    let _e316 = (*span)[0u];
    reach = (_e314 - _e316);
    let _e319 = (*span)[1u];
    let _e321 = (*span)[0u];
    let _e323 = (*span)[1u];
    ratio_1 = clamp((_e319 / max(_e321, (0.02f * _e323))), 1.01f, 50f);
    let _e329 = (*span)[0u];
    let _e330 = reach;
    let _e331 = ratio_1;
    behind = (_e329 - (_e330 / (_e331 - 1f)));
    let _e335 = ratio_1;
    let _e336 = steps;
    grow = (pow(_e335, (1f / _e336)) - 1f);
    let _e341 = (*span)[0u];
    let _e342 = (*offset_1);
    let _e344 = (*span)[0u];
    let _e345 = behind;
    let _e348 = grow;
    t_2 = (_e341 + ((_e342 * (_e344 - _e345)) * _e348));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_108 = 0.78f;
    let _e351 = facing;
    param_109 = _e351;
    let _e352 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_108), (&param_109));
    param_110 = -0.25f;
    let _e354 = facing;
    param_111 = _e354;
    let _e355 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
    param_112 = 0.4f;
    let _e358 = facing;
    param_113 = _e358;
    let _e359 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_112), (&param_113));
    param_114 = -0.12f;
    let _e361 = facing;
    param_115 = _e361;
    let _e362 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_114), (&param_115));
    round_ = vec3<f32>(((0.68f * _e352) + (0.32f * _e355)), ((0.68f * _e359) + (0.32f * _e362)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e366 = k_2;
        if (_e366 < 640i) {
            let _e368 = t_2;
            let _e370 = (*span)[1u];
            let _e372 = clear;
            if ((_e368 >= _e370) || (_e372 < 0.01f)) {
                break;
            }
            let _e375 = t_2;
            let _e376 = behind;
            let _e378 = grow;
            dt = ((_e375 - _e376) * _e378);
            let _e380 = (*eye_1);
            let _e381 = (*ray_6);
            let _e382 = t_2;
            p_12 = (_e380 + (_e381 * _e382));
            let _e385 = inside_3;
            if (_e385 == 0i) {
                let _e387 = p_12;
                param_116 = _e387;
                param_117 = 0i;
                let _e388 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_116), (&param_117));
                if (_e388.x <= 0f) {
                    let _e391 = dt;
                    let _e392 = t_2;
                    t_2 = (_e392 + _e391);
                } else {
                    inside_3 = 8i;
                    let _e394 = t_2;
                    let _e395 = dt;
                    let _e399 = (*span)[0u];
                    let _e400 = (*offset_1);
                    let _e402 = dt;
                    t_2 = max((_e394 - (0.75f * _e395)), (_e399 + ((_e400 * 0.25f) * _e402)));
                }
                continue;
            }
            let _e406 = dt;
            let _e409 = (*span)[1u];
            let _e410 = t_2;
            dt = min((0.25f * _e406), (_e409 - _e410));
            let _e413 = t_2;
            let _e414 = behind;
            let _e417 = grow;
            let _e419 = t_2;
            t_2 = (_e419 + ((0.25f * (_e413 - _e414)) * _e417));
            let _e421 = p_12;
            param_118 = _e421;
            param_119 = 2i;
            let _e422 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_118), (&param_119));
            here = _e422;
            let _e424 = here[0u];
            density_1 = _e424;
            let _e425 = density_1;
            if (_e425 > 0f) {
                local_22 = 8i;
            } else {
                let _e427 = inside_3;
                local_22 = (_e427 - 1i);
            }
            let _e429 = local_22;
            inside_3 = _e429;
            let _e430 = density_1;
            if (_e430 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e435 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e435);
            let _e438 = sun_1[0u];
            let _e440 = sun_1[1u];
            let _e443 = sun_1[2u];
            if (((_e438 + _e440) + _e443) > 0f) {
                n_3 = 0i;
                loop {
                    let _e446 = n_3;
                    if (_e446 < 6i) {
                        let _e448 = p_12;
                        let _e449 = l_3;
                        let _e450 = at_7;
                        let _e451 = stride;
                        let _e456 = n_3;
                        param_120 = (_e448 + (_e449 * (_e450 + (0.5f * _e451))));
                        param_121 = select(1i, 2i, (_e456 < 2i));
                        let _e459 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_120), (&param_121));
                        let _e461 = stride;
                        let _e463 = depth_2;
                        depth_2 = (_e463 + (_e459.x * _e461));
                        let _e465 = stride;
                        let _e466 = at_7;
                        at_7 = (_e466 + _e465);
                        let _e468 = stride;
                        stride = (_e468 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e470 = n_3;
                        n_3 = (_e470 + 1i);
                    }
                }
            }
            let _e472 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e472))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e477 = sun_1;
            let _e478 = beam;
            let _e479 = round_;
            lit_2 = (_e477 * dot(_e478, _e479));
            let _e484 = unnamed_1.fogData[5i];
            let _e488 = unnamed_1.fogData[52i];
            let _e492 = here[1u];
            let _e498 = lit_2;
            lit_2 = (_e498 + ((_e484.xyz + _e488.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e492))))));
            let _e500 = density_1;
            let _e502 = dt;
            pass_ = exp((-(_e500) * _e502));
            let _e505 = clear;
            let _e506 = pass_;
            share_2 = (_e505 * (1f - _e506));
            let _e509 = share_2;
            let _e510 = lit_2;
            let _e512 = light_1;
            light_1 = (_e512 + (_e510 * _e509));
            let _e514 = share_2;
            let _e515 = p_12;
            let _e516 = (*eye_1);
            let _e519 = far;
            far = (_e519 + (_e514 * distance(_e515, _e516)));
            let _e521 = pass_;
            let _e522 = clear;
            clear = (_e522 * _e521);
            continue;
        } else {
            break;
        }
        continuing {
            let _e524 = k_2;
            k_2 = (_e524 + 1i);
        }
    }
    let _e526 = clear;
    cover_1 = (1f - _e526);
    let _e528 = cover_1;
    if (_e528 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e530 = far;
    let _e531 = cover_1;
    let _e536 = unnamed_1.fogData[49i][2u];
    away = ((_e530 / _e531) / _e536);
    let _e538 = away;
    let _e540 = away;
    let _e543 = away;
    seen_2 = (exp(((-6f * _e538) * _e540)) * (1f - smoothstep(0.75f, 1f, _e543)));
    let _e547 = light_1;
    let _e548 = seen_2;
    let _e549 = (_e547 * _e548);
    let _e550 = cover_1;
    let _e551 = seen_2;
    return vec4<f32>(_e549.x, _e549.y, _e549.z, (1f - (_e550 * _e551)));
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

    let _e231 = textureDimensions(cloudImageTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e231));
    let _e234 = (*uv_5);
    let _e235 = size_3;
    at_8 = ((_e234 * _e235) - vec2(0.5f));
    let _e239 = at_8;
    f_4 = fract(_e239);
    let _e241 = f_4;
    let _e242 = at_8;
    at_8 = (_e242 - _e241);
    let _e244 = f_4;
    g_4 = (vec2(1f) - _e244);
    let _e247 = g_4;
    let _e248 = g_4;
    let _e250 = g_4;
    a_7 = (((_e247 * _e248) * _e250) / vec2(6f));
    let _e254 = f_4;
    let _e256 = f_4;
    let _e258 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e254 * 0.5f) * _e256) * (vec2(2f) - _e258)));
    let _e264 = f_4;
    let _e265 = f_4;
    let _e267 = f_4;
    d_3 = (((_e264 * _e265) * _e267) / vec2(6f));
    let _e271 = a_7;
    let _e274 = b_2;
    let _e276 = d_3;
    c_6 = (((vec2(1f) - _e271) - _e274) - _e276);
    let _e278 = a_7;
    let _e279 = b_2;
    low = (_e278 + _e279);
    let _e281 = c_6;
    let _e282 = d_3;
    high = (_e281 + _e282);
    let _e284 = at_8;
    let _e287 = b_2;
    let _e288 = low;
    let _e291 = size_3;
    first_3 = (((_e284 - vec2(0.5f)) + (_e287 / _e288)) / _e291);
    let _e293 = at_8;
    let _e296 = d_3;
    let _e297 = high;
    let _e300 = size_3;
    second = (((_e293 + vec2(1.5f)) + (_e296 / _e297)) / _e300);
    let _e303 = low[1u];
    let _e305 = low[0u];
    let _e306 = first_3;
    let _e307 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e306, 0f);
    let _e310 = high[0u];
    let _e312 = second[0u];
    let _e314 = first_3[1u];
    let _e316 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e312, _e314), 0f);
    let _e321 = high[1u];
    let _e323 = low[0u];
    let _e325 = first_3[0u];
    let _e327 = second[1u];
    let _e329 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e325, _e327), 0f);
    let _e332 = high[0u];
    let _e333 = second;
    let _e334 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e333, 0f);
    return ((((_e307 * _e305) + (_e316 * _e310)) * _e303) + (((_e329 * _e323) + (_e334 * _e332)) * _e321));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_23: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e228 = unnamed_1.fogData[6i][0u];
    let _e230 = (*eye_2)[1u];
    low_1 = (_e228 - _e230);
    let _e232 = low_1;
    let _e236 = unnamed_1.fogData[6i][1u];
    high_1 = (_e232 + _e236);
    let _e239 = (*ray_7)[1u];
    if (abs(_e239) < 0.00001f) {
        let _e242 = low_1;
        let _e244 = high_1;
        if ((_e242 < 0f) && (_e244 > 0f)) {
            let _e250 = unnamed_1.fogData[49i][2u];
            local_23 = vec2<f32>(0f, _e250);
        } else {
            local_23 = vec2<f32>(0f, 0f);
        }
        let _e252 = local_23;
        return _e252;
    }
    let _e253 = low_1;
    let _e255 = (*ray_7)[1u];
    a_8 = (_e253 / _e255);
    let _e257 = high_1;
    let _e259 = (*ray_7)[1u];
    b_3 = (_e257 / _e259);
    let _e261 = a_8;
    let _e262 = b_3;
    let _e265 = a_8;
    let _e266 = b_3;
    let _e271 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e261, _e262), 0f), min(max(_e265, _e266), _e271));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_122: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: vec2<f32>;

    let _e225 = (*p_13);
    q_5 = floor(_e225);
    let _e227 = (*p_13);
    f_5 = fract(_e227);
    let _e229 = f_5;
    let _e230 = f_5;
    let _e232 = f_5;
    f_5 = ((_e229 * _e230) * (vec2(3f) - (_e232 * 2f)));
    let _e237 = q_5;
    param_122 = _e237;
    let _e238 = hash21_u0028_vf2_u003b((&param_122));
    let _e239 = q_5;
    param_123 = (_e239 + vec2<f32>(1f, 0f));
    let _e241 = hash21_u0028_vf2_u003b((&param_123));
    let _e243 = f_5[0u];
    let _e245 = q_5;
    param_124 = (_e245 + vec2<f32>(0f, 1f));
    let _e247 = hash21_u0028_vf2_u003b((&param_124));
    let _e248 = q_5;
    param_125 = (_e248 + vec2<f32>(1f, 1f));
    let _e250 = hash21_u0028_vf2_u003b((&param_125));
    let _e252 = f_5[0u];
    let _e255 = f_5[1u];
    return mix(mix(_e238, _e241, _e243), mix(_e247, _e250, _e252), _e255);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e220 = (*v_1);
    let _e221 = (*q_6);
    let _e223 = (*q_6);
    let _e225 = (*v_1);
    let _e228 = (*q_6)[3u];
    let _e229 = (*v_1);
    return (_e220 + (cross(_e221.xyz, (cross(_e223.xyz, _e225) + (_e229 * _e228))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_24: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_126: vec4<f32>;
    var param_127: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_128: vec2<f32>;
    var param_129: vec2<f32>;

    let _e235 = (*v_2);
    let _e241 = unnamed_1.fogData[((8i + (5i * _e235)) + 0i)];
    sphere = _e241;
    let _e242 = (*v_2);
    let _e248 = unnamed_1.fogData[((8i + (5i * _e242)) + 2i)];
    motion = _e248;
    let _e249 = (*v_2);
    let _e255 = unnamed_1.fogData[((8i + (5i * _e249)) + 4i)];
    box = _e255;
    let _e256 = (*p_14);
    let _e257 = sphere;
    local_24 = (_e256 - _e257.xyz);
    let _e260 = local_24;
    let _e261 = local_24;
    let _e264 = sphere[3u];
    let _e266 = sphere[3u];
    r2_1 = (dot(_e260, _e261) / (_e264 * _e266));
    let _e269 = (*v_2);
    let _e276 = unnamed_1.fogData[((8i + (5i * _e269)) + 1i)][3u];
    density_2 = _e276;
    let _e277 = r2_1;
    let _e279 = density_2;
    if ((_e277 >= 1f) || (_e279 <= 0f)) {
        return 0f;
    }
    let _e283 = box[0u];
    if (_e283 > 0f) {
        let _e285 = box;
        let _e287 = (*v_2);
        let _e293 = unnamed_1.fogData[((8i + (5i * _e287)) + 3i)];
        param_126 = _e293;
        let _e294 = local_24;
        param_127 = _e294;
        let _e295 = turn_u0028_vf4_u003b_vf3_u003b((&param_126), (&param_127));
        inside_4 = (_e285.xyz - abs(_e295));
        let _e298 = inside_4;
        if any((_e298 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e301 = box;
        let _e304 = box[3u];
        let _e309 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e301.xyz, vec3(_e304)), vec3(0.000001f)), _e309);
        let _e312 = edge_2[0u];
        let _e314 = edge_2[1u];
        let _e317 = edge_2[2u];
        let _e319 = density_2;
        density_2 = (_e319 * ((_e312 * _e314) * _e317));
    } else {
        let _e321 = r2_1;
        let _e323 = r2_1;
        let _e326 = density_2;
        density_2 = (_e326 * ((1f - _e321) * (1f - _e323)));
    }
    let _e329 = motion[3u];
    if (_e329 > 0f) {
        let _e331 = local_24;
        let _e332 = motion;
        let _e334 = (*time_2);
        let _e338 = sphere[3u];
        w = ((_e331 - (_e332.xyz * _e334)) * (3f / _e338));
        let _e341 = w;
        param_128 = (_e341.xz + vec2(1.7f));
        let _e345 = noise2_u0028_vf2_u003b((&param_128));
        let _e346 = w;
        param_129 = ((_e346.xy * 1.3f) + vec2(4.1f));
        let _e351 = noise2_u0028_vf2_u003b((&param_129));
        billow = (0.5f * (_e345 + _e351));
        let _e354 = billow;
        let _e358 = motion[3u];
        let _e360 = density_2;
        density_2 = (_e360 * mix(1f, (0.3f + (1.4f * _e354)), _e358));
    }
    let _e362 = density_2;
    return _e362;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_4: vec3<f32>;
    var from_: vec3<f32>;
    var param_130: vec4<f32>;
    var param_131: vec3<f32>;
    var along_1: vec3<f32>;
    var param_132: vec4<f32>;
    var param_133: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near: vec3<f32>;
    var far_1: vec3<f32>;

    let _e233 = (*v_3);
    let _e239 = unnamed_1.fogData[((8i + (5i * _e233)) + 4i)];
    size_4 = _e239.xyz;
    let _e241 = (*v_3);
    let _e245 = (*eye_3);
    let _e246 = (*v_3);
    let _e252 = unnamed_1.fogData[((8i + (5i * _e246)) + 0i)];
    let _e257 = unnamed_1.fogData[((8i + (5i * _e241)) + 3i)];
    param_130 = _e257;
    param_131 = (_e245 - _e252.xyz);
    let _e258 = turn_u0028_vf4_u003b_vf3_u003b((&param_130), (&param_131));
    from_ = _e258;
    let _e259 = (*v_3);
    let _e265 = unnamed_1.fogData[((8i + (5i * _e259)) + 3i)];
    param_132 = _e265;
    let _e266 = (*ray_8);
    param_133 = _e266;
    let _e267 = turn_u0028_vf4_u003b_vf3_u003b((&param_132), (&param_133));
    along_1 = _e267;
    let _e268 = along_1;
    let _e269 = along_1;
    along_1 = select(_e268, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e269) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e273 = size_4;
    let _e275 = from_;
    let _e277 = along_1;
    a_9 = ((-(_e273) - _e275) / _e277);
    let _e279 = size_4;
    let _e280 = from_;
    let _e282 = along_1;
    b_4 = ((_e279 - _e280) / _e282);
    let _e284 = a_9;
    let _e285 = b_4;
    near = min(_e284, _e285);
    let _e287 = a_9;
    let _e288 = b_4;
    far_1 = max(_e287, _e288);
    let _e291 = near[0u];
    let _e293 = near[1u];
    let _e296 = near[2u];
    let _e300 = far_1[0u];
    let _e302 = far_1[1u];
    let _e305 = far_1[2u];
    let _e306 = (*limit_1);
    return vec2<f32>(max(max(_e291, _e293), max(_e296, 0f)), min(min(_e300, _e302), min(_e305, _e306)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_134: i32;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: f32;

    let _e229 = (*limit_2);
    span_1 = vec2<f32>(_e229, 0f);
    v_4 = 0i;
    loop {
        let _e231 = v_4;
        if (_e231 < 8i) {
            let _e233 = v_4;
            let _e234 = (*volumes);
            if (_e233 >= _e234) {
                break;
            }
            let _e236 = v_4;
            let _e243 = unnamed_1.fogData[((8i + (5i * _e236)) + 4i)][0u];
            if (_e243 <= 0f) {
                continue;
            }
            let _e245 = v_4;
            param_134 = _e245;
            let _e246 = (*eye_4);
            param_135 = _e246;
            let _e247 = (*ray_9);
            param_136 = _e247;
            let _e248 = (*limit_2);
            param_137 = _e248;
            let _e249 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_134), (&param_135), (&param_136), (&param_137));
            part_1 = _e249;
            let _e251 = part_1[1u];
            let _e253 = part_1[0u];
            if (_e251 > _e253) {
                let _e256 = span_1[0u];
                let _e258 = part_1[0u];
                let _e261 = span_1[1u];
                let _e263 = part_1[1u];
                span_1 = vec2<f32>(min(_e256, _e258), max(_e261, _e263));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e266 = v_4;
            v_4 = (_e266 + 1i);
        }
    }
    let _e268 = span_1;
    return _e268;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_1: f32;
    var rise_1: f32;
    var to: f32;
    var a_10: f32;
    var local_25: f32;
    var b_5: f32;
    var local_26: f32;

    let _e232 = unnamed_1.fogData[3i][1u];
    k_3 = _e232;
    let _e234 = (*eye_5)[1u];
    let _e238 = unnamed_1.fogData[3i][0u];
    from_1 = (_e234 - _e238);
    let _e241 = (*ray_10)[1u];
    let _e242 = (*t_3);
    rise_1 = (_e241 * _e242);
    let _e244 = from_1;
    let _e245 = rise_1;
    to = (_e244 + _e245);
    let _e247 = rise_1;
    let _e249 = k_3;
    if ((abs(_e247) * _e249) < 0.01f) {
        let _e255 = unnamed_1.fogData[2i][3u];
        let _e256 = k_3;
        let _e258 = from_1;
        let _e259 = rise_1;
        let _e266 = (*t_3);
        return ((_e255 * exp((-(_e256) * max((_e258 + (0.5f * _e259)), 0f)))) * _e266);
    }
    let _e268 = from_1;
    if (_e268 > 0f) {
        let _e270 = k_3;
        let _e272 = from_1;
        let _e276 = k_3;
        local_25 = ((1f - exp((-(_e270) * _e272))) / _e276);
    } else {
        let _e278 = from_1;
        local_25 = _e278;
    }
    let _e279 = local_25;
    a_10 = _e279;
    let _e280 = to;
    if (_e280 > 0f) {
        let _e282 = k_3;
        let _e284 = to;
        let _e288 = k_3;
        local_26 = ((1f - exp((-(_e282) * _e284))) / _e288);
    } else {
        let _e290 = to;
        local_26 = _e290;
    }
    let _e291 = local_26;
    b_5 = _e291;
    let _e295 = unnamed_1.fogData[2i][3u];
    let _e296 = b_5;
    let _e297 = a_10;
    let _e301 = (*ray_10)[1u];
    return ((_e295 * (_e296 - _e297)) / _e301);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_2: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_4: f32;
    var apart: f32;
    var n_4: i32;
    var p_15: vec3<f32>;
    var q_7: vec3<f32>;

    let _e227 = (*from_2);
    let _e228 = (*ray_11);
    t_4 = -(dot(_e227, _e228));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e231 = n_4;
        if (_e231 < 3i) {
            let _e233 = (*from_2);
            let _e234 = (*ray_11);
            let _e235 = t_4;
            p_15 = (_e233 + (_e234 * _e235));
            let _e238 = (*side_4);
            let _e239 = p_15;
            let _e240 = (*side_4);
            let _e242 = (*side_4);
            let _e243 = (*side_4);
            let _e248 = (*rise_2);
            let _e249 = p_15;
            let _e250 = (*rise_2);
            let _e252 = (*rise_2);
            let _e253 = (*rise_2);
            q_7 = ((_e238 * clamp((dot(_e239, _e240) / dot(_e242, _e243)), -1f, 1f)) + (_e248 * clamp((dot(_e249, _e250) / dot(_e252, _e253)), -1f, 1f)));
            let _e259 = q_7;
            let _e260 = (*from_2);
            let _e262 = (*ray_11);
            t_4 = dot((_e259 - _e260), _e262);
            let _e264 = (*from_2);
            let _e265 = (*ray_11);
            let _e266 = t_4;
            let _e269 = q_7;
            apart = length(((_e264 + (_e265 * _e266)) - _e269));
            continue;
        } else {
            break;
        }
        continuing {
            let _e272 = n_4;
            n_4 = (_e272 + 1i);
        }
    }
    let _e274 = t_4;
    let _e275 = apart;
    return vec2<f32>(_e274, _e275);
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
    var local_27: vec2<f32>;
    var local_28: vec2<f32>;

    let _e236 = (*axis_2);
    let _e237 = (*ray_12);
    along_2 = dot(_e236, _e237);
    let _e239 = (*axis_2);
    let _e240 = (*from_3);
    start = dot(_e239, _e240);
    let _e242 = (*cosine);
    let _e243 = (*cosine);
    c2_ = (_e242 * _e243);
    let _e245 = along_2;
    let _e246 = along_2;
    let _e248 = c2_;
    a_11 = ((_e245 * _e246) - _e248);
    let _e250 = along_2;
    let _e251 = start;
    let _e253 = c2_;
    let _e254 = (*ray_12);
    let _e255 = (*from_3);
    b_6 = ((_e250 * _e251) - (_e253 * dot(_e254, _e255)));
    let _e259 = start;
    let _e260 = start;
    let _e262 = c2_;
    let _e263 = (*from_3);
    let _e264 = (*from_3);
    c_7 = ((_e259 * _e260) - (_e262 * dot(_e263, _e264)));
    let _e268 = a_11;
    if (abs(_e268) < 0.00001f) {
        let _e271 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e271 < 0f));
    }
    let _e274 = b_6;
    let _e275 = b_6;
    let _e277 = a_11;
    let _e278 = c_7;
    root = ((_e274 * _e275) - (_e277 * _e278));
    let _e281 = root;
    if (_e281 <= 0f) {
        let _e283 = a_11;
        let _e285 = (*span_2);
        return select(_e285, vec2<f32>(1f, 0f), vec2((_e283 < 0f)));
    }
    let _e288 = root;
    root = sqrt(_e288);
    let _e290 = b_6;
    let _e292 = root;
    let _e294 = a_11;
    first_4 = ((-(_e290) - _e292) / _e294);
    let _e296 = b_6;
    let _e298 = root;
    let _e300 = a_11;
    second_1 = ((-(_e296) + _e298) / _e300);
    let _e302 = first_4;
    let _e303 = second_1;
    lo_1 = min(_e302, _e303);
    let _e305 = first_4;
    let _e306 = second_1;
    hi_1 = max(_e305, _e306);
    let _e308 = a_11;
    if (_e308 < 0f) {
        let _e310 = start;
        let _e311 = along_2;
        let _e313 = lo_1;
        let _e314 = hi_1;
        if ((_e310 + ((_e311 * 0.5f) * (_e313 + _e314))) > 0f) {
            let _e320 = (*span_2)[0u];
            let _e321 = lo_1;
            let _e324 = (*span_2)[1u];
            let _e325 = hi_1;
            local_27 = vec2<f32>(max(_e320, _e321), min(_e324, _e325));
        } else {
            local_27 = vec2<f32>(1f, 0f);
        }
        let _e328 = local_27;
        return _e328;
    }
    let _e329 = along_2;
    if (_e329 > 0f) {
        let _e332 = (*span_2)[0u];
        let _e333 = hi_1;
        let _e336 = (*span_2)[1u];
        local_28 = vec2<f32>(max(_e332, _e333), _e336);
    } else {
        let _e339 = (*span_2)[0u];
        let _e341 = (*span_2)[1u];
        let _e342 = lo_1;
        local_28 = vec2<f32>(_e339, min(_e341, _e342));
    }
    let _e345 = local_28;
    return _e345;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_2: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_2: f32;
    var below: f32;
    var local_29: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_30: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_138: i32;
    var entry_1: vec2<f32>;
    var local_31: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_6: i32;
    var local_32: i32;
    var param_139: i32;
    var source_1: vec4<f32>;
    var param_140: i32;
    var from_4: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_33: i32;
    var settings_1: vec4<f32>;
    var param_141: i32;
    var intensity_1: vec4<f32>;
    var param_142: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_34: vec4<f32>;
    var param_143: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_144: i32;
    var param_145: vec2<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: f32;
    var h_3: f32;
    var shift: f32;
    var along_3: f32;
    var plane: f32;
    var param_150: i32;
    var param_151: i32;
    var nearest: vec2<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var a_12: f32;
    var b_7: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var last: i32;
    var local_35: i32;
    var n_5: i32;
    var place_1: f32;
    var local_36: f32;
    var local_37: f32;
    var local_38: f32;
    var local_39: f32;
    var x_3: f32;
    var t_5: f32;
    var y_4: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_16: vec3<f32>;
    var light_2: f32;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: f32;
    var angle_3: f32;
    var local_40: f32;
    var high_2: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_41: f32;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var local_42: f32;
    var open: bool;
    var local_43: f32;
    var param_164: vec3<f32>;
    var param_165: i32;
    var local_44: f32;
    var param_166: vec3<f32>;
    var param_167: i32;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_45: f32;
    var local_46: f32;
    var after: f32;
    var local_47: f32;
    var thicker: f32;
    var local_48: f32;
    var param_168: f32;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: f32;
    var param_172: f32;
    var indexable: array<f32, 5>;
    var param_173: i32;
    var param_174: f32;
    var param_175: f32;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var phi_3981_: bool;
    var phi_4216_: bool;
    var phi_4668_: bool;

    let _e363 = unnamed.localLights[1i];
    grid_1 = _e363;
    let _e366 = unnamed.localLights[2i];
    slices_1 = _e366;
    let _e370 = unnamed_1.fogData[3i][2u];
    g_5 = _e370;
    let _e374 = unnamed_1.fogData[3i][1u];
    k_4 = _e374;
    let _e376 = (*eye_6)[1u];
    let _e380 = unnamed_1.fogData[3i][0u];
    low_2 = (_e376 - _e380);
    let _e382 = low_2;
    if (_e382 > 0f) {
        let _e384 = k_4;
        let _e386 = low_2;
        let _e390 = k_4;
        local_29 = ((1f - exp((-(_e384) * _e386))) / _e390);
    } else {
        let _e392 = low_2;
        local_29 = _e392;
    }
    let _e393 = local_29;
    below = _e393;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e397 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e397) / 2i)), 8i, 40i);
    let _e405 = unnamed.localLights[0i][0u];
    few = (_e405 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e407 = slice_1;
        let _e408 = few;
        if _e408 {
            local_30 = 1i;
        } else {
            let _e410 = grid_1[2u];
            local_30 = i32(_e410);
        }
        let _e412 = local_30;
        if (_e407 < _e412) {
            first_5 = 0i;
            let _e417 = unnamed.localLights[0i][0u];
            count_3 = i32(_e417);
            let _e419 = few;
            if !(_e419) {
                let _e421 = slice_1;
                let _e422 = (_e421 > 0i);
                phi_3981_ = _e422;
                if _e422 {
                    let _e424 = slices_1[0u];
                    let _e425 = slice_1;
                    let _e428 = slices_1[1u];
                    let _e432 = (*limit_3);
                    phi_3981_ = ((_e424 * exp((f32(_e425) / _e428))) > _e432);
                }
                let _e435 = phi_3981_;
                if _e435 {
                    break;
                }
                let _e436 = slice_1;
                let _e438 = grid_1[1u];
                let _e442 = (*tile_3)[1u];
                let _e445 = grid_1[0u];
                let _e449 = (*tile_3)[0u];
                cluster_1 = ((((_e436 * i32(_e438)) + _e442) * i32(_e445)) + _e449);
                let _e452 = grid_1[3u];
                let _e454 = cluster_1;
                param_138 = (i32(_e452) + (_e454 / 2i));
                let _e457 = lightTexel_u0028_i1_u003b((&param_138));
                ranges_1 = _e457;
                let _e458 = cluster_1;
                if ((_e458 & 1i) == 0i) {
                    let _e461 = ranges_1;
                    local_31 = _e461.xy;
                } else {
                    let _e463 = ranges_1;
                    local_31 = _e463.zw;
                }
                let _e465 = local_31;
                entry_1 = _e465;
                let _e467 = entry_1[0u];
                first_5 = i32(_e467);
                let _e470 = entry_1[1u];
                count_3 = i32(_e470);
            }
            m = 0i;
            loop {
                let _e472 = m;
                let _e473 = count_3;
                if (_e472 < _e473) {
                    let _e475 = first_5;
                    let _e476 = m;
                    item_1 = (_e475 + _e476);
                    let _e478 = few;
                    if _e478 {
                        let _e479 = item_1;
                        local_32 = _e479;
                    } else {
                        let _e481 = slices_1[2u];
                        let _e483 = item_1;
                        param_139 = (i32(_e481) + (_e483 / 4i));
                        let _e486 = lightTexel_u0028_i1_u003b((&param_139));
                        let _e487 = item_1;
                        let _e488 = (_e487 & 3i);
                        local_32 = i32(select(select(select(_e486[0i], _e486[1i], (1i == _e488)), _e486[2i], (2i == _e488)), _e486[3i], (3i == _e488)));
                    }
                    let _e504 = local_32;
                    i_6 = _e504;
                    let _e505 = i_6;
                    param_140 = (4i * _e505);
                    let _e507 = lightTexel_u0028_i1_u003b((&param_140));
                    source_1 = _e507;
                    let _e508 = (*eye_6);
                    let _e509 = source_1;
                    from_4 = (_e508 - _e509.xyz);
                    let _e512 = from_4;
                    let _e513 = (*ray_13);
                    middle = -(dot(_e512, _e513));
                    let _e517 = source_1[3u];
                    let _e519 = source_1[3u];
                    r2_2 = (_e517 * _e519);
                    let _e521 = from_4;
                    let _e522 = from_4;
                    let _e524 = middle;
                    let _e525 = middle;
                    near2_ = max((dot(_e521, _e522) - (_e524 * _e525)), 0f);
                    let _e529 = near2_;
                    let _e530 = r2_2;
                    if (_e529 >= _e530) {
                        continue;
                    }
                    let _e532 = r2_2;
                    let _e533 = near2_;
                    reach_1 = sqrt((_e532 - _e533));
                    let _e536 = middle;
                    let _e537 = reach_1;
                    let _e540 = middle;
                    let _e541 = reach_1;
                    let _e543 = (*limit_3);
                    span_3 = vec2<f32>(max((_e536 - _e537), 0f), min((_e540 + _e541), _e543));
                    let _e547 = span_3[1u];
                    let _e549 = span_3[0u];
                    if (_e547 <= _e549) {
                        continue;
                    }
                    let _e551 = few;
                    if !(_e551) {
                        let _e554 = span_3[0u];
                        let _e556 = span_3[1u];
                        enter = mix(_e554, _e556, 0.001f);
                        let _e558 = enter;
                        let _e560 = slices_1[0u];
                        if (_e558 <= _e560) {
                            local_33 = 0i;
                        } else {
                            let _e562 = enter;
                            let _e564 = slices_1[0u];
                            let _e568 = slices_1[1u];
                            local_33 = i32(floor((log((_e562 / _e564)) * _e568)));
                        }
                        let _e572 = local_33;
                        home = _e572;
                        let _e573 = home;
                        let _e574 = slice_1;
                        if (_e573 != _e574) {
                            continue;
                        }
                    }
                    let _e576 = i_6;
                    param_141 = ((4i * _e576) + 3i);
                    let _e579 = lightTexel_u0028_i1_u003b((&param_141));
                    settings_1 = _e579;
                    let _e580 = i_6;
                    param_142 = ((4i * _e580) + 1i);
                    let _e583 = lightTexel_u0028_i1_u003b((&param_142));
                    intensity_1 = _e583;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e585 = settings_1[2u];
                    if (_e585 <= 0f) {
                        continue;
                    }
                    let _e588 = intensity_1[3u];
                    spot = (_e588 > 0.5f);
                    let _e591 = grid_1[3u];
                    let _e593 = i_6;
                    let _e597 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e591) + (3i * (_e593 - i32(_e597))));
                    let _e603 = intensity_1[3u];
                    if (abs((_e603 - 0.5f)) > 1f) {
                        let _e607 = moreAt;
                        param_143 = _e607;
                        let _e608 = lightTexel_u0028_i1_u003b((&param_143));
                        local_34 = _e608;
                    } else {
                        local_34 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e609 = local_34;
                    more_2 = _e609;
                    let _e611 = more_2[1u];
                    own = _e611;
                    let _e612 = spot;
                    phi_4216_ = _e612;
                    if _e612 {
                        let _e614 = more_2[2u];
                        phi_4216_ = (_e614 > 0f);
                    }
                    let _e617 = phi_4216_;
                    area = _e617;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e618 = spot;
                    if _e618 {
                        let _e619 = i_6;
                        param_144 = ((4i * _e619) + 2i);
                        let _e622 = lightTexel_u0028_i1_u003b((&param_144));
                        cone_1 = _e622;
                        let _e624 = cone_1[3u];
                        if (_e624 > 0f) {
                            let _e626 = span_3;
                            param_145 = _e626;
                            let _e627 = from_4;
                            param_146 = _e627;
                            let _e628 = (*ray_13);
                            param_147 = _e628;
                            let _e629 = cone_1;
                            param_148 = _e629.xyz;
                            let _e632 = cone_1[3u];
                            param_149 = _e632;
                            let _e633 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                            span_3 = _e633;
                        }
                        let _e635 = span_3[1u];
                        let _e637 = span_3[0u];
                        if (_e635 <= _e637) {
                            continue;
                        }
                    }
                    let _e639 = near2_;
                    h_3 = max(sqrt(_e639), 0.1f);
                    shift = 0f;
                    let _e642 = area;
                    if _e642 {
                        let _e643 = cone_1;
                        let _e645 = (*ray_13);
                        along_3 = dot(_e643.xyz, _e645);
                        let _e647 = cone_1;
                        let _e649 = from_4;
                        plane = -(dot(_e647.xyz, _e649));
                        let _e652 = along_3;
                        if (abs(_e652) < 0.00001f) {
                            let _e655 = plane;
                            if (_e655 > 0f) {
                                continue;
                            }
                        } else {
                            let _e657 = along_3;
                            if (_e657 > 0f) {
                                let _e660 = span_3[0u];
                                let _e661 = plane;
                                let _e662 = along_3;
                                span_3[0u] = max(_e660, (_e661 / _e662));
                            } else {
                                let _e667 = span_3[1u];
                                let _e668 = plane;
                                let _e669 = along_3;
                                span_3[1u] = min(_e667, (_e668 / _e669));
                            }
                        }
                        let _e674 = span_3[1u];
                        let _e676 = span_3[0u];
                        if (_e674 <= _e676) {
                            continue;
                        }
                        let _e678 = moreAt;
                        param_150 = (_e678 + 1i);
                        let _e680 = lightTexel_u0028_i1_u003b((&param_150));
                        side_5 = _e680.xyz;
                        let _e682 = moreAt;
                        param_151 = (_e682 + 2i);
                        let _e684 = lightTexel_u0028_i1_u003b((&param_151));
                        rise_3 = _e684.xyz;
                        let _e686 = from_4;
                        param_152 = _e686;
                        let _e687 = (*ray_13);
                        param_153 = _e687;
                        let _e688 = side_5;
                        param_154 = _e688;
                        let _e689 = rise_3;
                        param_155 = _e689;
                        let _e690 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_152), (&param_153), (&param_154), (&param_155));
                        nearest = _e690;
                        let _e692 = nearest[0u];
                        let _e693 = middle;
                        shift = (_e692 - _e693);
                        let _e696 = nearest[0u];
                        middle = _e696;
                        let _e698 = nearest[1u];
                        let _e699 = side_5;
                        let _e701 = rise_3;
                        h_3 = max(max(_e698, min(length(_e699), length(_e701))), 0.1f);
                    }
                    let _e707 = span_3[0u];
                    let _e708 = middle;
                    let _e710 = h_3;
                    a_12 = atan(((_e707 - _e708) / _e710));
                    let _e714 = span_3[1u];
                    let _e715 = middle;
                    let _e717 = h_3;
                    b_7 = atan(((_e714 - _e715) / _e717));
                    let _e720 = a_12;
                    let _e721 = b_7;
                    center_1 = tan((0.5f * (_e720 + _e721)));
                    let _e725 = b_7;
                    let _e726 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e725 - _e726))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e732 = settings_1[1u];
                    if (_e732 > 0.5f) {
                        let _e734 = taps;
                        local_35 = (5i + _e734);
                    } else {
                        local_35 = 5i;
                    }
                    let _e736 = local_35;
                    last = _e736;
                    n_5 = 0i;
                    loop {
                        let _e737 = n_5;
                        let _e738 = last;
                        if (_e737 < _e738) {
                            let _e740 = n_5;
                            if (_e740 == 2i) {
                                local_36 = 0f;
                            } else {
                                let _e742 = n_5;
                                if (_e742 == 0i) {
                                    let _e745 = sides[1u];
                                    local_37 = -(_e745);
                                } else {
                                    let _e747 = n_5;
                                    if (_e747 == 1i) {
                                        let _e750 = sides[0u];
                                        local_38 = -(_e750);
                                    } else {
                                        let _e752 = n_5;
                                        if (_e752 == 3i) {
                                            let _e755 = sides[0u];
                                            local_39 = _e755;
                                        } else {
                                            let _e757 = sides[1u];
                                            local_39 = _e757;
                                        }
                                        let _e758 = local_39;
                                        local_38 = _e758;
                                    }
                                    let _e759 = local_38;
                                    local_37 = _e759;
                                }
                                let _e760 = local_37;
                                local_36 = _e760;
                            }
                            let _e761 = local_36;
                            place_1 = _e761;
                            let _e762 = n_5;
                            if (_e762 >= 5i) {
                                let _e764 = b_7;
                                let _e765 = a_12;
                                let _e767 = n_5;
                                let _e770 = (*offset_2);
                                let _e772 = taps;
                                place_1 = tan(((_e764 - _e765) * (((f32((_e767 - 5i)) + _e770) / f32(_e772)) - 0.5f)));
                            }
                            let _e778 = h_3;
                            let _e779 = center_1;
                            let _e780 = place_1;
                            let _e783 = center_1;
                            let _e784 = place_1;
                            x_3 = ((_e778 * (_e779 + _e780)) / (1f - (_e783 * _e784)));
                            let _e788 = middle;
                            let _e789 = x_3;
                            t_5 = (_e788 + _e789);
                            let _e791 = x_3;
                            let _e792 = shift;
                            y_4 = (_e791 + _e792);
                            let _e794 = near2_;
                            let _e795 = y_4;
                            let _e796 = y_4;
                            d2_3 = max((_e794 + (_e795 * _e796)), 0.00000001f);
                            let _e800 = d2_3;
                            let _e801 = r2_2;
                            ratio_2 = min((_e800 / _e801), 1f);
                            let _e804 = y_4;
                            let _e806 = d2_3;
                            cosine_1 = (-(_e804) * inverseSqrt(_e806));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e809 = (*eye_6);
                            let _e810 = (*ray_13);
                            let _e811 = t_5;
                            p_16 = (_e809 + (_e810 * _e811));
                            let _e814 = ratio_2;
                            let _e815 = ratio_2;
                            let _e818 = ratio_2;
                            let _e819 = ratio_2;
                            let _e823 = h_3;
                            let _e824 = h_3;
                            let _e826 = x_3;
                            let _e827 = x_3;
                            let _e831 = h_3;
                            let _e832 = d2_3;
                            light_2 = ((((1f - (_e814 * _e815)) * (1f - (_e818 * _e819))) * ((_e823 * _e824) + (_e826 * _e827))) / (_e831 * max(_e832, 0.01f)));
                            let _e836 = own;
                            if (_e836 != 0f) {
                                let _e838 = d2_3;
                                let _e840 = own;
                                let _e842 = light_2;
                                light_2 = (_e842 * pow(max(_e838, 0.0001f), _e840));
                            }
                            let _e844 = area;
                            if _e844 {
                                let _e845 = p_16;
                                let _e846 = source_1;
                                param_156 = (_e845 - _e846.xyz);
                                let _e849 = cone_1;
                                param_157 = _e849.xyz;
                                let _e851 = side_5;
                                param_158 = _e851;
                                let _e852 = rise_3;
                                param_159 = _e852;
                                let _e854 = more_2[2u];
                                param_160 = _e854;
                                let _e855 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_156), (&param_157), (&param_158), (&param_159), (&param_160));
                                glow_2 = _e855;
                                let _e856 = d2_3;
                                let _e859 = glow_2[3u];
                                let _e861 = light_2;
                                light_2 = (_e861 * (max(_e856, 0.01f) * _e859));
                            } else {
                                let _e863 = spot;
                                if _e863 {
                                    let _e864 = cone_1;
                                    let _e866 = p_16;
                                    let _e867 = source_1;
                                    let _e871 = d2_3;
                                    angle_3 = (dot(_e864.xyz, (_e866 - _e867.xyz)) * inverseSqrt(_e871));
                                    let _e875 = settings_1[0u];
                                    let _e877 = cone_1[3u];
                                    if (_e875 > _e877) {
                                        let _e880 = cone_1[3u];
                                        let _e882 = settings_1[0u];
                                        let _e883 = angle_3;
                                        local_40 = smoothstep(_e880, _e882, _e883);
                                    } else {
                                        let _e886 = cone_1[3u];
                                        let _e887 = angle_3;
                                        local_40 = step(_e886, _e887);
                                    }
                                    let _e889 = local_40;
                                    let _e890 = light_2;
                                    light_2 = (_e890 * _e889);
                                }
                            }
                            let _e893 = p_16[1u];
                            let _e897 = unnamed_1.fogData[3i][0u];
                            high_2 = (_e893 - _e897);
                            let _e899 = k_4;
                            let _e901 = high_2;
                            thin = exp((-(_e899) * max(_e901, 0f)));
                            let _e908 = unnamed_1.fogData[2i][3u];
                            let _e909 = thin;
                            fog = (_e908 * _e909);
                            let _e911 = high_2;
                            let _e912 = low_2;
                            let _e915 = k_4;
                            if ((abs((_e911 - _e912)) * _e915) < 0.01f) {
                                let _e918 = (*eye_6);
                                param_161 = _e918;
                                let _e919 = (*ray_13);
                                param_162 = _e919;
                                let _e920 = t_5;
                                param_163 = _e920;
                                let _e921 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_161), (&param_162), (&param_163));
                                local_41 = _e921;
                            } else {
                                let _e925 = unnamed_1.fogData[2i][3u];
                                let _e926 = high_2;
                                if (_e926 > 0f) {
                                    let _e928 = thin;
                                    let _e930 = k_4;
                                    local_42 = ((1f - _e928) / _e930);
                                } else {
                                    let _e932 = high_2;
                                    local_42 = _e932;
                                }
                                let _e933 = local_42;
                                let _e934 = below;
                                let _e938 = (*ray_13)[1u];
                                local_41 = ((_e925 * (_e933 - _e934)) / _e938);
                            }
                            let _e940 = local_41;
                            depth_3 = _e940;
                            let _e941 = t_5;
                            let _e943 = (*cover_2)[0u];
                            let _e944 = (_e941 < _e943);
                            phi_4668_ = _e944;
                            if !(_e944) {
                                let _e946 = t_5;
                                let _e948 = (*cover_2)[1u];
                                phi_4668_ = (_e946 > _e948);
                            }
                            let _e951 = phi_4668_;
                            open = _e951;
                            let _e952 = (*rainHaze);
                            if (_e952 > 0f) {
                                let _e954 = open;
                                if _e954 {
                                    let _e955 = (*rainHaze);
                                    local_43 = _e955;
                                } else {
                                    let _e956 = (*rainHaze);
                                    let _e957 = p_16;
                                    param_164 = _e957;
                                    param_165 = 0i;
                                    let _e958 = airCover_u0028_vf3_u003b_i1_u003b((&param_164), (&param_165));
                                    local_43 = (_e956 * (1f - _e958));
                                }
                                let _e961 = local_43;
                                let _e962 = fog;
                                fog = (_e962 + _e961);
                            }
                            let _e964 = (*snowHaze);
                            if (_e964 > 0f) {
                                let _e966 = open;
                                if _e966 {
                                    let _e967 = (*snowHaze);
                                    local_44 = _e967;
                                } else {
                                    let _e968 = (*snowHaze);
                                    let _e969 = p_16;
                                    param_166 = _e969;
                                    param_167 = 1i;
                                    let _e970 = airCover_u0028_vf3_u003b_i1_u003b((&param_166), (&param_167));
                                    local_44 = (_e968 * (1f - _e970));
                                }
                                let _e973 = local_44;
                                let _e974 = fog;
                                fog = (_e974 + _e973);
                            }
                            let _e976 = t_5;
                            let _e978 = (*limit_3);
                            eighth = clamp(((8f * _e976) / _e978), 0f, 7.999f);
                            let _e981 = eighth;
                            part_2 = i32(_e981);
                            let _e983 = part_2;
                            if (_e983 == 0i) {
                                local_45 = 0f;
                            } else {
                                let _e985 = part_2;
                                if (_e985 <= 4i) {
                                    let _e987 = part_2;
                                    let _e990 = (*early)[(_e987 - 1i)];
                                    local_46 = _e990;
                                } else {
                                    let _e991 = part_2;
                                    let _e994 = (*late)[(_e991 - 5i)];
                                    local_46 = _e994;
                                }
                                let _e995 = local_46;
                                local_45 = _e995;
                            }
                            let _e996 = local_45;
                            before_1 = _e996;
                            let _e997 = part_2;
                            if (_e997 < 4i) {
                                let _e999 = part_2;
                                let _e1001 = (*early)[_e999];
                                local_47 = _e1001;
                            } else {
                                let _e1002 = part_2;
                                let _e1005 = (*late)[(_e1002 - 4i)];
                                local_47 = _e1005;
                            }
                            let _e1006 = local_47;
                            after = _e1006;
                            let _e1007 = before_1;
                            let _e1008 = after;
                            let _e1009 = eighth;
                            thicker = mix(_e1007, _e1008, fract(_e1009));
                            let _e1012 = fog;
                            let _e1013 = depth_3;
                            let _e1015 = thicker;
                            let _e1019 = area;
                            if _e1019 {
                                let _e1020 = g_5;
                                param_168 = _e1020;
                                let _e1021 = (*ray_13);
                                param_169 = _e1021;
                                let _e1022 = glow_2;
                                param_170 = _e1022.xyz;
                                let _e1024 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_168), (&param_169), (&param_170));
                                local_48 = _e1024;
                            } else {
                                let _e1025 = g_5;
                                param_171 = _e1025;
                                let _e1026 = cosine_1;
                                param_172 = _e1026;
                                let _e1027 = phase_u0028_f1_u003b_f1_u003b((&param_171), (&param_172));
                                local_48 = _e1027;
                            }
                            let _e1028 = local_48;
                            let _e1030 = light_2;
                            light_2 = (_e1030 * ((_e1012 * exp((-(_e1013) - _e1015))) * _e1028));
                            let _e1032 = n_5;
                            if (_e1032 < 5i) {
                                let _e1034 = n_5;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e1036 = indexable[_e1034];
                                let _e1037 = light_2;
                                let _e1039 = total;
                                total = (_e1039 + (_e1036 * _e1037));
                            } else {
                                let _e1041 = light_2;
                                if (_e1041 > 0f) {
                                    let _e1043 = light_2;
                                    let _e1044 = whole;
                                    whole = (_e1044 + _e1043);
                                    let _e1046 = light_2;
                                    let _e1047 = i_6;
                                    param_173 = _e1047;
                                    let _e1049 = settings_1[1u];
                                    param_174 = _e1049;
                                    let _e1051 = intensity_1[3u];
                                    param_175 = _e1051;
                                    let _e1052 = source_1;
                                    param_176 = _e1052.xyz;
                                    let _e1054 = p_16;
                                    param_177 = _e1054;
                                    let _e1055 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_173), (&param_174), (&param_175), (&param_176), (&param_177));
                                    let _e1057 = lit_3;
                                    lit_3 = (_e1057 + (_e1046 * _e1055));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1059 = n_5;
                            n_5 = (_e1059 + 1i);
                        }
                    }
                    let _e1061 = whole;
                    if (_e1061 > 0f) {
                        let _e1063 = lit_3;
                        let _e1064 = whole;
                        let _e1066 = total;
                        total = (_e1066 * (_e1063 / _e1064));
                    }
                    let _e1068 = intensity_1;
                    let _e1071 = settings_1[2u];
                    let _e1073 = total;
                    let _e1076 = b_7;
                    let _e1077 = a_12;
                    let _e1080 = sum_2;
                    sum_2 = (_e1080 + ((((_e1068.xyz * _e1071) * _e1073) * 0.5f) * (_e1076 - _e1077)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1082 = m;
                    m = (_e1082 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1084 = slice_1;
            slice_1 = (_e1084 + 1i);
        }
    }
    let _e1089 = unnamed_1.fogData[4i][1u];
    let _e1092 = unnamed_1.fogData[2i];
    let _e1095 = sum_2;
    return ((_e1092.xyz * _e1089) * _e1095);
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
    var turn: vec2<f32>;
    var at_9: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_49: vec2<f32>;
    var k_5: i32;
    var local_50: vec2<f32>;

    let _e241 = unnamed.rainMap[2i][2u];
    let _e245 = unnamed.rainMap[2i][3u];
    if ((_e241 + _e245) > 0.5f) {
        let _e248 = (*limit_4);
        return vec2<f32>(0f, _e248);
    }
    let _e253 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e253);
    let _e257 = unnamed.weatherData[2i];
    let _e262 = unnamed.weatherData[3i][3u];
    slant_1 = (_e257.xy / vec2(max(_e262, 0.001f)));
    let _e266 = (*limit_4);
    span_4 = vec2<f32>(_e266, 0f);
    i_7 = 0i;
    loop {
        let _e268 = i_7;
        if (_e268 < 8i) {
            let _e270 = i_7;
            let _e271 = count_4;
            if (_e270 >= _e271) {
                break;
            }
            let _e273 = i_7;
            let _e278 = unnamed.weatherData[(4i + (2i * _e273))];
            lo_2 = _e278.xyz;
            let _e280 = i_7;
            let _e285 = unnamed.weatherData[(5i + (2i * _e280))];
            hi_2 = _e285.xyz;
            let _e288 = lo_2[1u];
            let _e290 = (*eye_7)[1u];
            h_4 = (_e288 - _e290);
            let _e292 = h_4;
            edge_3 = (0.081f + (0.03f * _e292));
            let _e296 = (*ray_14)[1u];
            wider = (-0.03f * _e296);
            let _e298 = (*eye_7);
            let _e300 = slant_1;
            let _e301 = h_4;
            q_8 = (_e298.xz - (_e300 * _e301));
            let _e304 = (*ray_14);
            let _e306 = slant_1;
            let _e308 = (*ray_14)[1u];
            turn = (_e304.xz + (_e306 * _e308));
            let _e311 = q_8;
            let _e312 = lo_2;
            let _e314 = (_e311 - _e312.xz);
            let _e315 = hi_2;
            let _e317 = q_8;
            let _e318 = (_e315.xz - _e317);
            let _e324 = edge_3;
            at_9 = (vec4<f32>(_e314.x, _e314.y, _e318.x, _e318.y) + vec4(_e324));
            let _e327 = turn;
            let _e328 = turn;
            let _e329 = -(_e328);
            let _e335 = wider;
            by = (vec4<f32>(_e327.x, _e327.y, _e329.x, _e329.y) + vec4(_e335));
            let _e338 = (*limit_4);
            part_3 = vec2<f32>(0f, _e338);
            let _e341 = (*ray_14)[1u];
            if (abs(_e341) > 0.000001f) {
                let _e345 = (*ray_14)[1u];
                if (_e345 > 0f) {
                    let _e347 = (*limit_4);
                    let _e348 = h_4;
                    let _e350 = (*ray_14)[1u];
                    local_49 = vec2<f32>(0f, min(_e347, (_e348 / _e350)));
                } else {
                    let _e354 = h_4;
                    let _e356 = (*ray_14)[1u];
                    let _e359 = (*limit_4);
                    local_49 = vec2<f32>(max(0f, (_e354 / _e356)), _e359);
                }
                let _e361 = local_49;
                part_3 = _e361;
            } else {
                let _e362 = h_4;
                if (_e362 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e364 = k_5;
                if (_e364 < 4i) {
                    let _e366 = k_5;
                    let _e368 = by[_e366];
                    if (abs(_e368) > 0.000001f) {
                        let _e371 = k_5;
                        let _e373 = by[_e371];
                        if (_e373 > 0f) {
                            let _e376 = part_3[0u];
                            let _e377 = k_5;
                            let _e379 = at_9[_e377];
                            let _e381 = k_5;
                            let _e383 = by[_e381];
                            let _e387 = part_3[1u];
                            local_50 = vec2<f32>(max(_e376, (-(_e379) / _e383)), _e387);
                        } else {
                            let _e390 = part_3[0u];
                            let _e392 = part_3[1u];
                            let _e393 = k_5;
                            let _e395 = at_9[_e393];
                            let _e397 = k_5;
                            let _e399 = by[_e397];
                            local_50 = vec2<f32>(_e390, min(_e392, (-(_e395) / _e399)));
                        }
                        let _e403 = local_50;
                        part_3 = _e403;
                    } else {
                        let _e404 = k_5;
                        let _e406 = at_9[_e404];
                        if (_e406 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e409 = k_5;
                    k_5 = (_e409 + 1i);
                }
            }
            let _e412 = part_3[1u];
            let _e414 = part_3[0u];
            if (_e412 > _e414) {
                let _e417 = span_4[0u];
                let _e419 = part_3[0u];
                let _e422 = span_4[1u];
                let _e424 = part_3[1u];
                span_4 = vec2<f32>(min(_e417, _e419), max(_e422, _e424));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e427 = i_7;
            i_7 = (_e427 + 1i);
        }
    }
    let _e429 = span_4;
    return _e429;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var steps_1: i32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_51: f32;
    var param_178: f32;
    var param_179: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_52: vec2<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: f32;
    var haze: f32;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: f32;
    var param_189: f32;
    var param_190: vec2<i32>;
    var param_191: f32;
    var param_192: f32;
    var param_193: vec2<f32>;
    var param_194: vec4<f32>;
    var param_195: vec4<f32>;
    var span_5: vec2<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: f32;
    var param_199: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_53: f32;
    var enter_1: f32;
    var local_54: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_6: f32;
    var dt_1: f32;
    var within: bool;
    var local_55: f32;
    var p_17: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_56: f32;
    var param_200: vec3<f32>;
    var param_201: i32;
    var local_57: f32;
    var param_202: vec3<f32>;
    var param_203: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_3: f32;
    var param_204: i32;
    var param_205: vec3<f32>;
    var param_206: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_58: f32;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec4<f32>;
    var param_212: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var param_215: vec2<i32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec2<i32>;
    var param_223: f32;
    var param_224: f32;
    var param_225: vec2<f32>;
    var param_226: vec4<f32>;
    var param_227: vec4<f32>;
    var phi_4900_: bool;
    var phi_4932_: bool;
    var phi_4950_: bool;
    var phi_4962_: bool;
    var phi_4994_: bool;
    var phi_5249_: bool;
    var phi_5409_: bool;

    let _e330 = unnamed_1.fogData[0i][3u];
    time_3 = _e330;
    let _e334 = unnamed_1.fogData[3i][2u];
    g_6 = _e334;
    let _e338 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e338), 1i);
    let _e344 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e344);
    let _e349 = unnamed_1.fogData[6i][1u];
    let _e350 = (_e349 > 0f);
    phi_4900_ = _e350;
    if _e350 {
        let _e354 = unnamed_1.fogData[7i][3u];
        phi_4900_ = (_e354 > 0f);
    }
    let _e357 = phi_4900_;
    clouds_2 = _e357;
    let _e358 = (*l_4);
    let _e359 = (*l_4);
    if (dot(_e358, _e359) > 0f) {
        let _e365 = unnamed_1.fogData[4i][0u];
        local_51 = _e365;
    } else {
        local_51 = 0f;
    }
    let _e366 = local_51;
    let _e368 = (*ray_15);
    let _e369 = (*l_4);
    let _e371 = g_6;
    param_178 = _e371;
    param_179 = dot(_e368, _e369);
    let _e372 = phase_u0028_f1_u003b_f1_u003b((&param_178), (&param_179));
    sunPhase = ((3.1415927f * _e366) * _e372);
    let _e374 = sunPhase;
    let _e375 = (_e374 > 0f);
    phi_4932_ = _e375;
    if _e375 {
        let _e378 = unnamed_1.fogData[48i];
        phi_4932_ = any((_e378.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e383 = phi_4932_;
    sunlit = _e383;
    let _e387 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e387);
    let _e392 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e392);
    let _e397 = unnamed_1.fogData[4i][1u];
    let _e398 = (_e397 > 0f);
    phi_4950_ = _e398;
    if _e398 {
        let _e402 = unnamed.localLights[0i][0u];
        phi_4950_ = (_e402 > 0.5f);
    }
    let _e405 = phi_4950_;
    lamps = _e405;
    let _e406 = lamps;
    phi_4962_ = _e406;
    if _e406 {
        let _e410 = unnamed_1.fogData[2i][3u];
        let _e411 = rainHaze_1;
        let _e413 = snowHaze_1;
        phi_4962_ = (((_e410 + _e411) + _e413) > 0f);
    }
    let _e417 = phi_4962_;
    halos = _e417;
    let _e418 = rainHaze_1;
    let _e419 = snowHaze_1;
    if ((_e418 + _e419) > 0f) {
        let _e422 = (*eye_8);
        param_180 = _e422;
        let _e423 = (*ray_15);
        param_181 = _e423;
        let _e424 = (*limit_5);
        param_182 = _e424;
        let _e425 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_180), (&param_181), (&param_182));
        local_52 = _e425;
    } else {
        let _e426 = (*limit_5);
        local_52 = vec2<f32>(_e426, 0f);
    }
    let _e428 = local_52;
    cover_3 = _e428;
    let _e429 = sunlit;
    let _e431 = volumes_1;
    let _e433 = (!(_e429) && (_e431 == 0i));
    phi_4994_ = _e433;
    if _e433 {
        let _e435 = cover_3[1u];
        let _e437 = cover_3[0u];
        phi_4994_ = (_e435 <= _e437);
    }
    let _e440 = phi_4994_;
    if _e440 {
        let _e441 = rainHaze_1;
        let _e442 = snowHaze_1;
        haze = (_e441 + _e442);
        let _e444 = (*eye_8);
        param_183 = _e444;
        let _e445 = (*ray_15);
        param_184 = _e445;
        let _e446 = (*limit_5);
        param_185 = _e446;
        let _e447 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_183), (&param_184), (&param_185));
        let _e449 = haze;
        let _e450 = (*limit_5);
        (*transmittance) = exp((-(_e447) - (_e449 * _e450)));
        let _e456 = unnamed_1.fogData[2i];
        let _e460 = unnamed_1.fogData[5i];
        let _e463 = (*transmittance);
        (*scattered_1) = ((_e456.xyz * _e460.xyz) * (1f - _e463));
        let _e466 = halos;
        if _e466 {
            let _e467 = haze;
            let _e468 = (*limit_5);
            let _e471 = haze;
            let _e472 = (*limit_5);
            let _e475 = (*eye_8);
            param_186 = _e475;
            let _e476 = (*ray_15);
            param_187 = _e476;
            let _e477 = (*limit_5);
            param_188 = _e477;
            let _e478 = (*offset_3);
            param_189 = _e478;
            let _e479 = (*tile_4);
            param_190 = _e479;
            let _e480 = rainHaze_1;
            param_191 = _e480;
            let _e481 = snowHaze_1;
            param_192 = _e481;
            let _e482 = cover_3;
            param_193 = _e482;
            param_194 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e467 * _e468));
            param_195 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e471 * _e472));
            let _e483 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
            let _e484 = (*scattered_1);
            (*scattered_1) = (_e484 + _e483);
        }
        return;
    }
    let _e486 = (*eye_8);
    param_196 = _e486;
    let _e487 = (*ray_15);
    param_197 = _e487;
    let _e488 = (*limit_5);
    param_198 = _e488;
    let _e489 = volumes_1;
    param_199 = _e489;
    let _e490 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_196), (&param_197), (&param_198), (&param_199));
    span_5 = _e490;
    let _e491 = (*limit_5);
    let _e492 = steps_1;
    even_1 = (_e491 / f32(_e492));
    let _e496 = span_5[1u];
    let _e498 = span_5[0u];
    crossed = max((_e496 - _e498), 0f);
    let _e501 = crossed;
    let _e502 = (*limit_5);
    let _e506 = crossed;
    let _e508 = crossed;
    let _e509 = even_1;
    extra = (((0.5f * (1f - (_e501 / _e502))) * _e506) / (_e508 + _e509));
    let _e512 = extra;
    let _e514 = (*limit_5);
    sparse = ((1f - _e512) / _e514);
    let _e516 = crossed;
    if (_e516 > 0f) {
        let _e518 = sparse;
        let _e519 = extra;
        let _e520 = crossed;
        local_53 = (_e518 + (_e519 / _e520));
    } else {
        let _e523 = sparse;
        local_53 = _e523;
    }
    let _e524 = local_53;
    dense = _e524;
    let _e525 = crossed;
    if (_e525 > 0f) {
        let _e528 = span_5[0u];
        let _e529 = sparse;
        local_54 = (_e528 * _e529);
    } else {
        local_54 = 2f;
    }
    let _e531 = local_54;
    enter_1 = _e531;
    let _e532 = enter_1;
    let _e533 = crossed;
    let _e534 = dense;
    leave = (_e532 + (_e533 * _e534));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e537 = k_6;
        if (_e537 < 256i) {
            let _e539 = k_6;
            let _e540 = steps_1;
            if (_e539 >= _e540) {
                break;
            }
            let _e542 = k_6;
            let _e544 = (*offset_3);
            let _e546 = steps_1;
            share_3 = ((f32(_e542) + _e544) / f32(_e546));
            let _e549 = share_3;
            let _e550 = sparse;
            t_6 = (_e549 / _e550);
            let _e552 = even_1;
            dt_1 = _e552;
            let _e553 = extra;
            if (_e553 > 0f) {
                let _e555 = share_3;
                let _e556 = enter_1;
                let _e558 = share_3;
                let _e559 = leave;
                within = ((_e555 >= _e556) && (_e558 < _e559));
                let _e562 = share_3;
                let _e563 = enter_1;
                if (_e562 >= _e563) {
                    let _e565 = within;
                    if _e565 {
                        let _e567 = span_5[0u];
                        let _e568 = share_3;
                        let _e569 = enter_1;
                        let _e571 = dense;
                        local_55 = (_e567 + ((_e568 - _e569) / _e571));
                    } else {
                        let _e575 = span_5[1u];
                        let _e576 = share_3;
                        let _e577 = leave;
                        let _e579 = sparse;
                        local_55 = (_e575 + ((_e576 - _e577) / _e579));
                    }
                    let _e582 = local_55;
                    t_6 = _e582;
                }
                let _e583 = steps_1;
                let _e585 = within;
                let _e586 = dense;
                let _e587 = sparse;
                dt_1 = (1f / (f32(_e583) * select(_e587, _e586, _e585)));
            }
            let _e591 = (*eye_8);
            let _e592 = (*ray_15);
            let _e593 = t_6;
            p_17 = (_e591 + (_e592 * _e593));
            let _e599 = unnamed_1.fogData[2i][3u];
            let _e603 = unnamed_1.fogData[3i][1u];
            let _e606 = p_17[1u];
            let _e610 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e599 * exp((-(_e603) * max((_e606 - _e610), 0f))));
            let _e616 = fog_1;
            base = _e616;
            let _e617 = t_6;
            let _e619 = cover_3[0u];
            let _e620 = (_e617 < _e619);
            phi_5249_ = _e620;
            if !(_e620) {
                let _e622 = t_6;
                let _e624 = cover_3[1u];
                phi_5249_ = (_e622 > _e624);
            }
            let _e627 = phi_5249_;
            open_1 = _e627;
            let _e628 = rainHaze_1;
            if (_e628 > 0f) {
                let _e630 = open_1;
                if _e630 {
                    let _e631 = rainHaze_1;
                    local_56 = _e631;
                } else {
                    let _e632 = rainHaze_1;
                    let _e633 = p_17;
                    param_200 = _e633;
                    param_201 = 0i;
                    let _e634 = airCover_u0028_vf3_u003b_i1_u003b((&param_200), (&param_201));
                    local_56 = (_e632 * (1f - _e634));
                }
                let _e637 = local_56;
                let _e638 = fog_1;
                fog_1 = (_e638 + _e637);
            }
            let _e640 = snowHaze_1;
            if (_e640 > 0f) {
                let _e642 = open_1;
                if _e642 {
                    let _e643 = snowHaze_1;
                    local_57 = _e643;
                } else {
                    let _e644 = snowHaze_1;
                    let _e645 = p_17;
                    param_202 = _e645;
                    param_203 = 1i;
                    let _e646 = airCover_u0028_vf3_u003b_i1_u003b((&param_202), (&param_203));
                    local_57 = (_e644 * (1f - _e646));
                }
                let _e649 = local_57;
                let _e650 = fog_1;
                fog_1 = (_e650 + _e649);
            }
            let _e652 = fog_1;
            extinction = _e652;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e653 = v_5;
                if (_e653 < 8i) {
                    let _e655 = v_5;
                    let _e656 = volumes_1;
                    if (_e655 >= _e656) {
                        break;
                    }
                    let _e658 = v_5;
                    param_204 = _e658;
                    let _e659 = p_17;
                    param_205 = _e659;
                    let _e660 = time_3;
                    param_206 = _e660;
                    let _e661 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_204), (&param_205), (&param_206));
                    density_3 = _e661;
                    let _e662 = density_3;
                    if (_e662 <= 0f) {
                        continue;
                    }
                    let _e664 = v_5;
                    let _e670 = unnamed_1.fogData[((8i + (5i * _e664)) + 1i)];
                    material = _e670;
                    let _e671 = density_3;
                    let _e672 = extinction;
                    extinction = (_e672 + _e671);
                    let _e674 = material;
                    let _e676 = density_3;
                    let _e678 = smoke;
                    smoke = (_e678 + (_e674.xyz * _e676));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e680 = v_5;
                    v_5 = (_e680 + 1i);
                }
            }
            let _e682 = extinction;
            if (_e682 <= 0.0000001f) {
                continue;
            }
            let _e684 = sunlit;
            if _e684 {
                let _e685 = p_17;
                param_207 = _e685;
                let _e686 = sunShadow_u0028_vf3_u003b((&param_207));
                local_58 = _e686;
            } else {
                local_58 = 0f;
            }
            let _e687 = local_58;
            sun_2 = _e687;
            let _e688 = sun_2;
            if (_e688 > 0f) {
                let _e690 = p_17;
                param_208 = _e690;
                let _e691 = smokeSun_u0028_vf3_u003b((&param_208));
                let _e692 = sun_2;
                sun_2 = (_e692 * _e691);
            }
            let _e694 = clouds_2;
            let _e695 = sun_2;
            if (_e694 && (_e695 > 0f)) {
                let _e698 = p_17;
                param_209 = _e698;
                let _e699 = (*l_4);
                param_210 = _e699;
                let _e701 = unnamed.cloudLayer;
                param_211 = _e701;
                let _e703 = unnamed.cloudMap;
                param_212 = _e703;
                let _e704 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_209), (&param_210), (&param_211), (&param_212));
                let _e705 = sun_2;
                sun_2 = (_e705 * _e704);
            }
            let _e707 = sunPhase;
            let _e708 = sun_2;
            let _e712 = unnamed_1.fogData[48i];
            let _e717 = unnamed_1.fogData[5i];
            light_3 = ((_e712.xyz * (_e707 * _e708)) + _e717.xyz);
            let _e722 = unnamed_1.fogData[2i];
            let _e724 = fog_1;
            let _e726 = smoke;
            let _e728 = light_3;
            source_2 = (((_e722.xyz * _e724) + _e726) * _e728);
            let _e730 = lamps;
            phi_5409_ = _e730;
            if _e730 {
                let _e731 = smoke;
                phi_5409_ = any((_e731 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e735 = phi_5409_;
            if _e735 {
                let _e736 = smoke;
                let _e740 = unnamed_1.fogData[4i][1u];
                let _e742 = p_17;
                param_213 = _e742;
                let _e743 = t_6;
                param_214 = _e743;
                let _e744 = (*tile_4);
                param_215 = _e744;
                let _e745 = (*ray_15);
                param_216 = _e745;
                let _e746 = g_6;
                param_217 = _e746;
                let _e747 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
                let _e749 = source_2;
                source_2 = (_e749 + ((_e736 * _e740) * _e747));
            }
            let _e751 = extinction;
            let _e753 = dt_1;
            fade = exp((-(_e751) * _e753));
            let _e756 = (*transmittance);
            let _e757 = source_2;
            let _e759 = fade;
            let _e762 = extinction;
            let _e765 = (*scattered_1);
            (*scattered_1) = (_e765 + (((_e757 * _e756) * (1f - _e759)) / vec3(_e762)));
            let _e767 = fade;
            let _e768 = (*transmittance);
            (*transmittance) = (_e768 * _e767);
            let _e770 = extinction;
            let _e771 = base;
            let _e773 = dt_1;
            let _e775 = thicker_1;
            thicker_1 = (_e775 + ((_e770 - _e771) * _e773));
            let _e777 = t_6;
            let _e778 = dt_1;
            passed = vec4((_e777 + (0.5f * _e778)));
            let _e782 = early_1;
            let _e783 = thicker_1;
            let _e785 = (*limit_5);
            let _e787 = passed;
            early_1 = select(_e782, vec4(_e783), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e785) >= _e787));
            let _e790 = late_1;
            let _e791 = thicker_1;
            let _e793 = (*limit_5);
            let _e795 = passed;
            late_1 = select(_e790, vec4(_e791), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e793) >= _e795));
            continue;
        } else {
            break;
        }
        continuing {
            let _e798 = k_6;
            k_6 = (_e798 + 1i);
        }
    }
    let _e800 = halos;
    if _e800 {
        let _e801 = (*eye_8);
        param_218 = _e801;
        let _e802 = (*ray_15);
        param_219 = _e802;
        let _e803 = (*limit_5);
        param_220 = _e803;
        let _e804 = (*offset_3);
        param_221 = _e804;
        let _e805 = (*tile_4);
        param_222 = _e805;
        let _e806 = rainHaze_1;
        param_223 = _e806;
        let _e807 = snowHaze_1;
        param_224 = _e807;
        let _e808 = cover_3;
        param_225 = _e808;
        let _e809 = early_1;
        param_226 = _e809;
        let _e810 = late_1;
        param_227 = _e810;
        let _e811 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226), (&param_227));
        let _e812 = (*scattered_1);
        (*scattered_1) = (_e812 + _e811);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_228: i32;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: f32;
    var b_8: vec2<f32>;
    var param_232: i32;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var phi_5652_: bool;
    var phi_5669_: bool;

    let _e237 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e237);
    v_6 = 0i;
    loop {
        let _e239 = v_6;
        if (_e239 < 8i) {
            let _e241 = v_6;
            let _e242 = volumes_2;
            if (_e241 >= _e242) {
                break;
            }
            let _e244 = v_6;
            let _e251 = unnamed_1.fogData[((8i + (5i * _e244)) + 4i)][0u];
            if (_e251 <= 0f) {
                continue;
            }
            let _e253 = v_6;
            param_228 = _e253;
            let _e254 = (*eye_9);
            param_229 = _e254;
            let _e255 = (*ray_16);
            param_230 = _e255;
            let _e256 = (*limit_6);
            param_231 = _e256;
            let _e257 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_228), (&param_229), (&param_230), (&param_231));
            a_13 = _e257;
            let _e258 = v_6;
            param_232 = _e258;
            let _e259 = (*eye_9);
            param_233 = _e259;
            let _e260 = (*other);
            param_234 = _e260.xyz;
            let _e263 = (*other)[3u];
            param_235 = _e263;
            let _e264 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_232), (&param_233), (&param_234), (&param_235));
            b_8 = _e264;
            let _e266 = a_13[1u];
            let _e268 = a_13[0u];
            let _e269 = (_e266 <= _e268);
            phi_5652_ = _e269;
            if _e269 {
                let _e271 = b_8[1u];
                let _e273 = b_8[0u];
                phi_5652_ = (_e271 <= _e273);
            }
            let _e276 = phi_5652_;
            if _e276 {
                continue;
            }
            let _e278 = a_13[1u];
            let _e280 = a_13[0u];
            let _e281 = (_e278 <= _e280);
            phi_5669_ = _e281;
            if !(_e281) {
                let _e284 = b_8[1u];
                let _e286 = b_8[0u];
                phi_5669_ = (_e284 <= _e286);
            }
            let _e289 = phi_5669_;
            if _e289 {
                return false;
            }
            let _e291 = a_13[0u];
            let _e293 = b_8[0u];
            let _e297 = a_13[1u];
            let _e299 = b_8[1u];
            let _e303 = v_6;
            let _e310 = unnamed_1.fogData[((8i + (5i * _e303)) + 1i)][3u];
            if ((max(abs((_e291 - _e293)), abs((_e297 - _e299))) * _e310) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e313 = v_6;
            v_6 = (_e313 + 1i);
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
    var param_236: i32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: f32;
    var sphere_1: vec4<f32>;
    var local_59: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_5854_: bool;

    let _e239 = (*eye_10)[1u];
    let _e241 = (*ray_17)[1u];
    let _e242 = (*near_1);
    let _e246 = (*eye_10)[1u];
    let _e248 = (*ray_17)[1u];
    let _e249 = (*far_2);
    low_3 = min((_e239 + (_e241 * _e242)), (_e246 + (_e248 * _e249)));
    let _e256 = unnamed_1.fogData[2i][3u];
    let _e260 = unnamed_1.fogData[3i][1u];
    let _e262 = low_3;
    let _e266 = unnamed_1.fogData[3i][0u];
    let _e275 = unnamed.weatherData[0i][3u];
    let _e281 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e256 * exp((-(_e260) * max((_e262 - _e266), 0f)))) + (0.012f * _e275)) + (0.03f * _e281));
    let _e287 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e287);
    v_7 = 0i;
    loop {
        let _e289 = v_7;
        if (_e289 < 8i) {
            let _e291 = v_7;
            let _e292 = volumes_3;
            if (_e291 >= _e292) {
                break;
            }
            let _e294 = v_7;
            let _e301 = unnamed_1.fogData[((8i + (5i * _e294)) + 4i)][0u];
            if (_e301 > 0f) {
                let _e303 = v_7;
                param_236 = _e303;
                let _e304 = (*eye_10);
                param_237 = _e304;
                let _e305 = (*ray_17);
                param_238 = _e305;
                let _e306 = (*far_2);
                param_239 = _e306;
                let _e307 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_236), (&param_237), (&param_238), (&param_239));
                part_4 = _e307;
                let _e309 = part_4[1u];
                let _e311 = part_4[0u];
                let _e312 = (*near_1);
                if (_e309 > max(_e311, _e312)) {
                    let _e315 = v_7;
                    let _e322 = unnamed_1.fogData[((8i + (5i * _e315)) + 1i)][3u];
                    let _e324 = sum_3;
                    sum_3 = (_e324 + (1.7f * _e322));
                }
                continue;
            }
            let _e326 = v_7;
            let _e332 = unnamed_1.fogData[((8i + (5i * _e326)) + 0i)];
            sphere_1 = _e332;
            let _e333 = sphere_1;
            let _e335 = (*eye_10);
            local_59 = (_e333.xyz - _e335);
            let _e337 = local_59;
            let _e338 = (*ray_17);
            middle_1 = dot(_e337, _e338);
            let _e341 = sphere_1[3u];
            let _e343 = sphere_1[3u];
            r2_3 = (_e341 * _e343);
            let _e345 = r2_3;
            let _e346 = local_59;
            let _e347 = local_59;
            let _e349 = middle_1;
            let _e350 = middle_1;
            inside_5 = (_e345 - (dot(_e346, _e347) - (_e349 * _e350)));
            let _e354 = inside_5;
            if (_e354 <= 0f) {
                continue;
            }
            let _e356 = inside_5;
            reach_2 = sqrt(_e356);
            let _e358 = inside_5;
            let _e359 = r2_3;
            depth_4 = (_e358 / _e359);
            let _e361 = middle_1;
            let _e362 = reach_2;
            let _e364 = (*far_2);
            let _e365 = ((_e361 - _e362) < _e364);
            phi_5854_ = _e365;
            if _e365 {
                let _e366 = middle_1;
                let _e367 = reach_2;
                let _e369 = (*near_1);
                phi_5854_ = ((_e366 + _e367) > _e369);
            }
            let _e372 = phi_5854_;
            if _e372 {
                let _e373 = depth_4;
                let _e375 = depth_4;
                let _e377 = v_7;
                let _e384 = unnamed_1.fogData[((8i + (5i * _e377)) + 1i)][3u];
                let _e386 = sum_3;
                sum_3 = (_e386 + (((1.7f * _e373) * _e375) * _e384));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e388 = v_7;
            v_7 = (_e388 + 1i);
        }
    }
    let _e390 = sum_3;
    return _e390;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_5: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e221 = (*position_1);
    let _e222 = (*size_5);
    ndc = (((_e221 / vec2<f32>(_e222)) * 2f) - vec2(1f));
    let _e229 = ndc[1u];
    ndc[1u] = -(_e229);
    let _e232 = ndc;
    return _e232;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_10: ptr<function, vec2<i32>>, size_6: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_240: vec2<f32>;
    var param_241: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_60: vec4<f32>;

    let _e227 = (*at_10);
    texel_5 = (vec2(2i) * _e227);
    let _e232 = unnamed_1.fogMatrices[0i];
    let _e233 = texel_5;
    param_240 = (vec2<f32>(_e233) + vec2(1f));
    let _e237 = (*size_6);
    param_241 = _e237;
    let _e238 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_240), (&param_241));
    let _e239 = texel_5;
    let _e240 = textureLoad(sceneDepthTexture, _e239, 0i);
    hit = (_e232 * vec4<f32>(_e238.x, _e238.y, _e240.x, 1f));
    let _e246 = hit;
    let _e249 = hit[3u];
    let _e254 = unnamed_1.fogData[0i];
    path = ((_e246.xyz / vec3(_e249)) - _e254.xyz);
    let _e257 = path;
    dist_1 = length(_e257);
    let _e259 = dist_1;
    let _e261 = dist_1;
    if ((_e259 > 0.00001f) && (_e261 < 1000000000000000000000000000000f)) {
        let _e264 = path;
        let _e265 = dist_1;
        let _e267 = (_e264 / vec3(_e265));
        let _e268 = dist_1;
        let _e272 = unnamed_1.fogData[3i][3u];
        local_60 = vec4<f32>(_e267.x, _e267.y, _e267.z, min(_e268, _e272));
    } else {
        local_60 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e278 = local_60;
    return _e278;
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
    var param_242: vec2<i32>;
    var param_243: vec2<i32>;
    var b_9: vec4<f32>;
    var param_244: vec2<i32>;
    var param_245: vec2<i32>;
    var c_8: vec4<f32>;
    var param_246: vec2<i32>;
    var param_247: vec2<i32>;
    var d_4: vec4<f32>;
    var param_248: vec2<i32>;
    var param_249: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_3: f32;
    var density_4: f32;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: f32;
    var param_253: f32;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: f32;
    var param_257: vec4<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: f32;
    var param_261: vec4<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: f32;
    var param_265: vec4<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: f32;
    var param_269: vec4<f32>;
    var sum_4: f32;
    var phi_6031_: bool;

    let _e268 = (*size_7);
    last_1 = ((_e268 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e274 = (*texel_6);
    first_6 = ((_e274 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e280 = (*texel_6);
    f_6 = (vec2(0.75f) - (vec2<f32>((_e280 & vec2(1i))) * 0.5f));
    let _e288 = f_6[0u];
    let _e291 = f_6[1u];
    let _e295 = f_6[0u];
    let _e297 = f_6[1u];
    let _e301 = f_6[0u];
    let _e304 = f_6[1u];
    let _e307 = f_6[0u];
    let _e309 = f_6[1u];
    weights = vec4<f32>(((1f - _e288) * (1f - _e291)), (_e295 * (1f - _e297)), ((1f - _e301) * _e304), (_e307 * _e309));
    let _e312 = first_6;
    let _e315 = last_1;
    across_3 = min((_e312 + vec2(1i)), _e315);
    let _e317 = first_6;
    first_6 = max(_e317, vec2<i32>(0i, 0i));
    let _e320 = across_3[0u];
    let _e322 = first_6[1u];
    right = vec2<i32>(_e320, _e322);
    let _e325 = first_6[0u];
    let _e327 = across_3[1u];
    below_1 = vec2<i32>(_e325, _e327);
    let _e329 = first_6;
    param_242 = _e329;
    let _e330 = (*size_7);
    param_243 = _e330;
    let _e331 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_242), (&param_243));
    a_14 = _e331;
    let _e332 = right;
    param_244 = _e332;
    let _e333 = (*size_7);
    param_245 = _e333;
    let _e334 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_244), (&param_245));
    b_9 = _e334;
    let _e335 = below_1;
    param_246 = _e335;
    let _e336 = (*size_7);
    param_247 = _e336;
    let _e337 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_246), (&param_247));
    c_8 = _e337;
    let _e338 = across_3;
    param_248 = _e338;
    let _e339 = (*size_7);
    param_249 = _e339;
    let _e340 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_248), (&param_249));
    d_4 = _e340;
    let _e342 = a_14[3u];
    let _e344 = b_9[3u];
    let _e346 = c_8[3u];
    let _e348 = d_4[3u];
    ends = vec4<f32>(_e342, _e344, _e346, _e348);
    let _e350 = (*limit_7);
    let _e352 = ends[0u];
    let _e354 = ends[1u];
    let _e357 = ends[2u];
    let _e359 = ends[3u];
    near_2 = min(_e350, min(min(_e352, _e354), min(_e357, _e359)));
    let _e363 = (*limit_7);
    let _e365 = ends[0u];
    let _e367 = ends[1u];
    let _e370 = ends[2u];
    let _e372 = ends[3u];
    far_3 = max(_e363, max(max(_e365, _e367), max(_e370, _e372)));
    let _e376 = (*eye_11);
    param_250 = _e376;
    let _e377 = (*ray_18);
    param_251 = _e377;
    let _e378 = near_2;
    param_252 = _e378;
    let _e379 = far_3;
    param_253 = _e379;
    let _e380 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_250), (&param_251), (&param_252), (&param_253));
    density_4 = _e380;
    let _e381 = far_3;
    let _e382 = near_2;
    let _e384 = density_4;
    let _e386 = (((_e381 - _e382) * _e384) > 0.25f);
    phi_6031_ = _e386;
    if !(_e386) {
        let _e388 = weights;
        let _e389 = ends;
        let _e391 = (*limit_7);
        let _e394 = density_4;
        phi_6031_ = ((abs((dot(_e388, _e389) - _e391)) * _e394) > 0.02f);
    }
    let _e398 = phi_6031_;
    if _e398 {
        let _e399 = ends;
        let _e400 = (*limit_7);
        let _e404 = density_4;
        let _e408 = weights;
        weights = (_e408 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e399 - vec4(_e400))) * _e404) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e413 = unnamed_1.fogData[5i][3u];
    if (_e413 > 0f) {
        let _e415 = (*eye_11);
        param_254 = _e415;
        let _e416 = (*ray_18);
        param_255 = _e416;
        let _e417 = (*limit_7);
        param_256 = _e417;
        let _e418 = a_14;
        param_257 = _e418;
        let _e419 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_254), (&param_255), (&param_256), (&param_257));
        let _e421 = (*eye_11);
        param_258 = _e421;
        let _e422 = (*ray_18);
        param_259 = _e422;
        let _e423 = (*limit_7);
        param_260 = _e423;
        let _e424 = b_9;
        param_261 = _e424;
        let _e425 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_258), (&param_259), (&param_260), (&param_261));
        let _e427 = (*eye_11);
        param_262 = _e427;
        let _e428 = (*ray_18);
        param_263 = _e428;
        let _e429 = (*limit_7);
        param_264 = _e429;
        let _e430 = c_8;
        param_265 = _e430;
        let _e431 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_262), (&param_263), (&param_264), (&param_265));
        let _e433 = (*eye_11);
        param_266 = _e433;
        let _e434 = (*ray_18);
        param_267 = _e434;
        let _e435 = (*limit_7);
        param_268 = _e435;
        let _e436 = d_4;
        param_269 = _e436;
        let _e437 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_266), (&param_267), (&param_268), (&param_269));
        let _e440 = weights;
        weights = (_e440 * vec4<f32>(select(0f, 1f, _e419), select(0f, 1f, _e425), select(0f, 1f, _e431), select(0f, 1f, _e437)));
    }
    let _e442 = weights;
    sum_4 = dot(_e442, vec4<f32>(1f, 1f, 1f, 1f));
    let _e444 = sum_4;
    if (_e444 <= 0f) {
        return false;
    }
    let _e447 = weights[0u];
    let _e448 = first_6;
    let _e449 = textureLoad(marchedTexture, _e448, 0i);
    let _e452 = weights[1u];
    let _e453 = right;
    let _e454 = textureLoad(marchedTexture, _e453, 0i);
    let _e458 = weights[2u];
    let _e459 = below_1;
    let _e460 = textureLoad(marchedTexture, _e459, 0i);
    let _e464 = weights[3u];
    let _e465 = across_3;
    let _e466 = textureLoad(marchedTexture, _e465, 0i);
    let _e469 = sum_4;
    (*fog_2) = (((((_e449 * _e447) + (_e454 * _e452)) + (_e460 * _e458)) + (_e466 * _e464)) / vec4(_e469));
    return true;
}

fn dither_u0028_vf2_u003b(p_18: ptr<function, vec2<f32>>) -> f32 {
    let _e219 = (*p_18);
    return fract((52.982918f * fract(dot(_e219, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_61: vec3<f32>;

    let _e222 = (*v_8);
    let _e223 = (*v_8);
    length2_ = dot(_e222, _e223);
    let _e225 = length2_;
    if (_e225 > 0.00000000000000000001f) {
        let _e227 = (*v_8);
        let _e228 = length2_;
        local_61 = (_e227 * inverseSqrt(_e228));
    } else {
        let _e231 = (*fallback);
        local_61 = _e231;
    }
    let _e232 = local_61;
    return _e232;
}

fn main_1() {
    var size_8: vec2<i32>;
    var texel_7: vec2<i32>;
    var local_62: vec2<i32>;
    var position_2: vec2<f32>;
    var local_63: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_12: vec3<f32>;
    var l_5: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var sunScale: f32;
    var local_64: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_19: vec3<f32>;
    var time_4: f32;
    var limit_8: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_65: i32;
    var offset_4: f32;
    var param_274: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_275: vec2<i32>;
    var param_276: vec2<i32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: f32;
    var param_280: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: f32;
    var param_285: f32;
    var param_286: vec2<i32>;
    var param_287: vec3<f32>;
    var param_288: f32;
    var clearing_1: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var cloud: vec4<f32>;
    var param_291: vec2<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec2<f32>;
    var param_295: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: f32;
    var param_299: f32;
    var param_300: vec3<f32>;
    var param_301: vec2<i32>;
    var param_302: bool;
    var param_303: f32;
    var param_304: f32;
    var param_305: f32;
    var param_306: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_66: vec3<f32>;
    var param_307: vec3<f32>;
    var added: vec3<f32>;
    var param_308: vec3<f32>;
    var veil: f32;
    var phi_6406_: bool;
    var phi_6491_: bool;
    var phi_6512_: bool;
    var phi_6606_: bool;
    var phi_6607_: bool;

    let _e298 = textureDimensions(sceneDepthTexture, 0i);
    size_8 = vec2<i32>(_e298);
    let _e303 = unnamed_1.fogData[52i][3u];
    if (i32(_e303) == 1i) {
        let _e306 = gl_FragCoord_1;
        local_62 = (vec2(2i) * vec2<i32>(_e306.xy));
    } else {
        let _e311 = gl_FragCoord_1;
        local_62 = vec2<i32>(_e311.xy);
    }
    let _e314 = local_62;
    let _e315 = size_8;
    texel_7 = min(_e314, (_e315 - vec2(1i)));
    let _e322 = unnamed_1.fogData[52i][3u];
    if (i32(_e322) == 1i) {
        let _e325 = texel_7;
        local_63 = (vec2<f32>(_e325) + vec2(1f));
    } else {
        let _e329 = gl_FragCoord_1;
        local_63 = _e329.xy;
    }
    let _e331 = local_63;
    position_2 = _e331;
    let _e332 = position_2;
    param_270 = _e332;
    let _e333 = size_8;
    param_271 = _e333;
    let _e334 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_270), (&param_271));
    ndc_1 = _e334;
    let _e335 = texel_7;
    let _e336 = textureLoad(sceneDepthTexture, _e335, 0i);
    d_5 = _e336.x;
    let _e338 = d_5;
    sky_1 = (_e338 <= 0f);
    let _e342 = unnamed_1.fogMatrices[0i];
    let _e343 = ndc_1;
    let _e344 = d_5;
    hit_1 = (_e342 * vec4<f32>(_e343.x, _e343.y, _e344, 1f));
    let _e351 = unnamed_1.fogData[0i];
    eye_12 = _e351.xyz;
    let _e355 = unnamed_1.fogData[1i];
    param_272 = _e355.xyz;
    param_273 = vec3<f32>(0f, 0f, 0f);
    let _e357 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    l_5 = _e357;
    let _e358 = l_5;
    let _e359 = l_5;
    if (dot(_e358, _e359) > 0f) {
        let _e365 = unnamed_1.fogData[4i][0u];
        local_64 = _e365;
    } else {
        local_64 = 0f;
    }
    let _e366 = local_64;
    sunScale = _e366;
    let _e367 = hit_1;
    let _e370 = hit_1[3u];
    let _e373 = eye_12;
    path_1 = ((_e367.xyz / vec3(_e370)) - _e373);
    let _e375 = path_1;
    dist_2 = length(_e375);
    let _e377 = dist_2;
    let _e379 = !((_e377 > 0.00001f));
    phi_6406_ = _e379;
    if !(_e379) {
        let _e381 = dist_2;
        phi_6406_ = !((_e381 < 1000000000000000000000000000000f));
    }
    let _e385 = phi_6406_;
    if _e385 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e386 = path_1;
    let _e387 = dist_2;
    ray_19 = (_e386 / vec3(_e387));
    let _e393 = unnamed_1.fogData[0i][3u];
    time_4 = _e393;
    let _e394 = dist_2;
    let _e398 = unnamed_1.fogData[3i][3u];
    limit_8 = min(_e394, _e398);
    let _e403 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e403), 1i);
    let _e406 = gl_FragCoord_1;
    rows_1 = _e406.xy;
    let _e411 = unnamed_1.fogData[52i][3u];
    if (i32(_e411) == 1i) {
        let _e415 = size_8[1u];
        local_65 = ((_e415 + 1i) / 2i);
    } else {
        let _e419 = size_8[1u];
        local_65 = _e419;
    }
    let _e420 = local_65;
    let _e423 = rows_1[1u];
    rows_1[1u] = (f32(_e420) - _e423);
    let _e426 = rows_1;
    param_274 = _e426;
    let _e427 = dither_u0028_vf2_u003b((&param_274));
    let _e431 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e427 + fract(_e431)));
    let _e437 = unnamed.localLights[1i];
    grid_2 = _e437;
    let _e438 = ndc_1;
    let _e442 = grid_2;
    let _e446 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e438 * 0.5f) + vec2(0.5f)) * _e442.xy)), vec2<f32>(0f, 0f), max((_e446.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e456 = unnamed_1.fogData[6i][1u];
    let _e457 = (_e456 > 0f);
    phi_6491_ = _e457;
    if _e457 {
        let _e461 = unnamed_1.fogData[7i][3u];
        phi_6491_ = (_e461 > 0f);
    }
    let _e464 = phi_6491_;
    clouds_3 = _e464;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e468 = unnamed_1.fogData[52i][3u];
    let _e470 = (i32(_e468) == 2i);
    phi_6512_ = _e470;
    if _e470 {
        let _e471 = texel_7;
        param_275 = _e471;
        let _e472 = size_8;
        param_276 = _e472;
        let _e473 = eye_12;
        param_277 = _e473;
        let _e474 = ray_19;
        param_278 = _e474;
        let _e475 = limit_8;
        param_279 = _e475;
        let _e476 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_275), (&param_276), (&param_277), (&param_278), (&param_279), (&param_280));
        let _e477 = param_280;
        blended = _e477;
        phi_6512_ = _e476;
    }
    let _e479 = phi_6512_;
    if _e479 {
        let _e480 = blended;
        scattered_2 = _e480.xyz;
        let _e483 = blended[3u];
        transmittance_1 = _e483;
    } else {
        let _e484 = eye_12;
        param_281 = _e484;
        let _e485 = ray_19;
        param_282 = _e485;
        let _e486 = l_5;
        param_283 = _e486;
        let _e487 = limit_8;
        param_284 = _e487;
        let _e488 = offset_4;
        param_285 = _e488;
        let _e489 = tile_5;
        param_286 = _e489;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_281), (&param_282), (&param_283), (&param_284), (&param_285), (&param_286), (&param_287), (&param_288));
        let _e490 = param_287;
        scattered_2 = _e490;
        let _e491 = param_288;
        transmittance_1 = _e491;
    }
    let _e495 = unnamed_1.fogData[52i][3u];
    if (i32(_e495) == 1i) {
        let _e498 = scattered_2;
        let _e501 = clamp(_e498, vec3(0f), vec3(65504f));
        let _e502 = transmittance_1;
        pixel = vec4<f32>(_e501.x, _e501.y, _e501.z, _e502);
        return;
    }
    let _e507 = transmittance_1;
    clearing_1 = _e507;
    let _e511 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e511 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e513 = layer_5;
    if _e513 {
        let _e514 = eye_12;
        param_289 = _e514;
        let _e515 = ray_19;
        param_290 = _e515;
        let _e516 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_289), (&param_290));
        span_6 = _e516;
        let _e517 = sky_1;
        if !(_e517) {
            let _e520 = span_6[1u];
            let _e521 = dist_2;
            span_6[1u] = min(_e520, _e521);
        }
        let _e525 = span_6[1u];
        let _e527 = span_6[0u];
        if (_e525 > _e527) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e532 = unnamed_1.fogData[49i][3u];
            let _e533 = (_e532 > 0.5f);
            phi_6607_ = _e533;
            if _e533 {
                let _e534 = sky_1;
                phi_6606_ = _e534;
                if !(_e534) {
                    let _e536 = dist_2;
                    let _e538 = span_6[1u];
                    phi_6606_ = (_e536 > _e538);
                }
                let _e541 = phi_6606_;
                phi_6607_ = _e541;
            }
            let _e543 = phi_6607_;
            if _e543 {
                let _e544 = gl_FragCoord_1;
                let _e546 = size_8;
                param_291 = (_e544.xy / vec2<f32>(_e546));
                let _e549 = cloudPicture_u0028_vf2_u003b((&param_291));
                cloud = _e549;
            }
            let _e551 = cloud[3u];
            if (_e551 < 0f) {
                let _e553 = eye_12;
                param_292 = _e553;
                let _e554 = ray_19;
                param_293 = _e554;
                let _e555 = span_6;
                param_294 = _e555;
                let _e556 = offset_4;
                param_295 = _e556;
                let _e557 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_292), (&param_293), (&param_294), (&param_295));
                cloud = _e557;
            }
            let _e558 = transmittance_1;
            let _e559 = cloud;
            let _e562 = scattered_2;
            scattered_2 = (_e562 + (_e559.xyz * _e558));
            let _e565 = cloud[3u];
            let _e566 = transmittance_1;
            transmittance_1 = (_e566 * _e565);
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e571 = unnamed.weatherData[21i][0u];
    let _e575 = unnamed.weatherData[21i][1u];
    if ((_e571 + _e575) > 0f) {
        let _e581 = unnamed_1.fogMatrices[0i][0];
        let _e586 = size_8[0u];
        let _e589 = hit_1[3u];
        let _e591 = dist_2;
        pixelAngle_1 = ((2f * length(_e581.xyz)) / (f32(_e586) * max((abs(_e589) * _e591), 0.00000000000000000001f)));
        let _e596 = eye_12;
        param_296 = _e596;
        let _e597 = ray_19;
        param_297 = _e597;
        let _e598 = dist_2;
        param_298 = _e598;
        let _e599 = time_4;
        param_299 = _e599;
        let _e600 = l_5;
        param_300 = _e600;
        let _e601 = tile_5;
        param_301 = _e601;
        let _e602 = clouds_3;
        param_302 = _e602;
        let _e603 = clearing_1;
        param_303 = _e603;
        let _e604 = limit_8;
        param_304 = _e604;
        let _e605 = pixelAngle_1;
        param_305 = _e605;
        let _e606 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303), (&param_304), (&param_305), (&param_306));
        let _e607 = param_306;
        glow_3 = _e607;
        flakes = _e606;
        let _e608 = scattered_2;
        let _e610 = flakes[3u];
        let _e613 = flakes;
        scattered_2 = ((_e608 * (1f - _e610)) + _e613.xyz);
        let _e617 = flakes[3u];
        let _e619 = transmittance_1;
        transmittance_1 = (_e619 * (1f - _e617));
        let _e624 = unnamed_1.fogData[1i][3u];
        let _e625 = glow_3;
        glow_3 = (_e625 * _e624);
    }
    let _e627 = scattered_2;
    let _e631 = unnamed_1.fogData[1i][3u];
    radiance = (_e627 * _e631);
    let _e636 = unnamed_1.fogData[4i][3u];
    if (_e636 > 0.5f) {
        let _e638 = radiance;
        let _e639 = glow_3;
        let _e643 = clamp((_e638 + _e639), vec3(0f), vec3(65504f));
        let _e644 = transmittance_1;
        pixel = vec4<f32>(_e643.x, _e643.y, _e643.z, _e644);
        return;
    }
    let _e649 = transmittance_1;
    coverage = (1f - _e649);
    let _e651 = coverage;
    if (_e651 > 0.00001f) {
        let _e653 = radiance;
        let _e654 = coverage;
        param_307 = (_e653 / vec3(_e654));
        let _e657 = linearToSrgb_u0028_vf3_u003b((&param_307));
        let _e658 = coverage;
        local_66 = (_e657 * _e658);
    } else {
        local_66 = vec3<f32>(0f, 0f, 0f);
    }
    let _e660 = local_66;
    display = _e660;
    let _e661 = display;
    let _e662 = offset_4;
    let _e665 = coverage;
    display = max((_e661 + vec3((((_e662 - 0.5f) / 255f) * _e665))), vec3(0f));
    let _e671 = glow_3;
    param_308 = _e671;
    let _e672 = linearToSrgb_u0028_vf3_u003b((&param_308));
    added = (_e672 * 0.5f);
    let _e675 = added[0u];
    let _e677 = added[1u];
    let _e679 = added[2u];
    veil = min(_e675, min(_e677, _e679));
    let _e682 = display;
    let _e683 = veil;
    let _e686 = added;
    let _e687 = ((_e682 * (1f - _e683)) + _e686);
    let _e688 = transmittance_1;
    let _e689 = veil;
    pixel = vec4<f32>(_e687.x, _e687.y, _e687.z, (_e688 * (1f - _e689)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
