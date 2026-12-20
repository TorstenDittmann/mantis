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
    cloudMotion: vec4<f32>,
    weatherData: array<vec4<f32>, 20>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
}

struct MantisDraw {
    drawViewProjection: mat4x4<f32>,
    drawLightProjection: mat4x4<f32>,
    camera: vec4<f32>,
    sun: vec4<f32>,
    drawFlash: vec4<f32>,
    fog: vec4<f32>,
    drawMaterial: vec4<f32>,
    baseFactor: vec4<f32>,
    emissionNormal: vec4<f32>,
    drawFactors: vec4<f32>,
    drawRegion: vec4<f32>,
    drawTransmission: vec4<f32>,
    pixelToNdc: vec4<f32>,
}

@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(1) @binding(0)
var<uniform> unnamed_1: MantisDraw;
@group(2) @binding(10)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(11)
var sceneDepthSampler: sampler;
var<private> screenPosition: vec4<f32>;
var<private> world_1: vec3<f32>;
var<private> surfaceNormal_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceMode: vec4<f32>;
var<private> coord_1: vec2<f32>;
@group(2) @binding(6)
var environmentMapTexture: texture_2d<f32>;
@group(2) @binding(7)
var environmentMapSampler: sampler;
@group(2) @binding(16)
var previousDepthTexture: texture_2d<f32>;
@group(2) @binding(17)
var previousDepthSampler: sampler;
@group(2) @binding(14)
var reflectionHistoryTexture: texture_2d<f32>;
@group(2) @binding(15)
var reflectionHistorySampler: sampler;
@group(2) @binding(12)
var ambientOcclusionTexture: texture_2d<f32>;
@group(2) @binding(13)
var ambientOcclusionSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> albedo_1: vec4<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> mapRegion: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> pixel: vec4<f32>;

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e366 = unnamed_1.sun;
    let _e369 = unnamed_1.sun;
    if (dot(_e366.xyz, _e369.xyz) > 0.00000000000000000001f) {
        let _e373 = (*light);
        local = (0.74f * (1f - pow(_e373, 4f)));
    } else {
        local = 0f;
    }
    let _e377 = local;
    away = _e377;
    let _e379 = unnamed_1.fog;
    let _e381 = away;
    return mix(_e379.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e381));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e364 = (*p);
    a = fract((_e364.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e368 = a;
    let _e369 = a;
    let _e374 = a;
    a = (_e374 + vec3(dot(_e368, (_e369.yzx + vec3(33.33f)))));
    let _e378 = a[0u];
    let _e380 = a[1u];
    let _e383 = a[2u];
    return fract(((_e378 + _e380) * _e383));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e369 = (*p_1);
    q = floor(_e369);
    let _e371 = (*p_1);
    f = fract(_e371);
    let _e373 = f;
    let _e374 = f;
    let _e376 = f;
    f = ((_e373 * _e374) * (vec2(3f) - (_e376 * 2f)));
    let _e381 = q;
    param = _e381;
    let _e382 = hash21_u0028_vf2_u003b((&param));
    let _e383 = q;
    param_1 = (_e383 + vec2<f32>(1f, 0f));
    let _e385 = hash21_u0028_vf2_u003b((&param_1));
    let _e387 = f[0u];
    let _e389 = q;
    param_2 = (_e389 + vec2<f32>(0f, 1f));
    let _e391 = hash21_u0028_vf2_u003b((&param_2));
    let _e392 = q;
    param_3 = (_e392 + vec2<f32>(1f, 1f));
    let _e394 = hash21_u0028_vf2_u003b((&param_3));
    let _e396 = f[0u];
    let _e399 = f[1u];
    return mix(mix(_e382, _e385, _e387), mix(_e391, _e394, _e396), _e399);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e363 = (*c);
    let _e369 = (*c);
    let _e372 = (*c);
    return select(pow(((_e363 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e369 / vec3(12.92f)), (_e372 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b(p_2: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>) -> f32 {
    var reach: f32;
    var start: vec3<f32>;
    var k: i32;
    var q_1: vec3<f32>;
    var clip: vec4<f32>;
    var ndc: vec3<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var gap: f32;
    var phi_878_: bool;
    var phi_943_: bool;
    var phi_950_: bool;

    let _e377 = unnamed.cascadeSettings[2u];
    reach = _e377;
    let _e378 = reach;
    let _e380 = (NO_CONTACT_SHADOWS || (_e378 <= 0f));
    phi_878_ = _e380;
    if !(_e380) {
        let _e382 = (*n);
        let _e383 = (*l);
        phi_878_ = (dot(_e382, _e383) <= 0f);
    }
    let _e387 = phi_878_;
    if _e387 {
        return 1f;
    }
    let _e388 = (*p_2);
    let _e389 = (*n);
    let _e390 = reach;
    start = (_e388 + (_e389 * (0.02f * _e390)));
    k = 1i;
    loop {
        let _e394 = k;
        if (_e394 <= 8i) {
            let _e396 = start;
            let _e397 = (*l);
            let _e398 = reach;
            let _e399 = k;
            q_1 = (_e396 + (_e397 * ((_e398 * f32(_e399)) / 8f)));
            let _e406 = unnamed.cameraViewProjection;
            let _e407 = q_1;
            clip = (_e406 * vec4<f32>(_e407.x, _e407.y, _e407.z, 1f));
            let _e414 = clip[3u];
            if (_e414 <= 0f) {
                break;
            }
            let _e416 = clip;
            let _e419 = clip[3u];
            ndc = (_e416.xyz / vec3(_e419));
            let _e422 = ndc;
            let _e426 = any((abs(_e422.xy) > vec2<f32>(1f, 1f)));
            phi_943_ = _e426;
            if !(_e426) {
                let _e429 = ndc[2u];
                phi_943_ = (_e429 < 0f);
            }
            let _e432 = phi_943_;
            phi_950_ = _e432;
            if !(_e432) {
                let _e435 = ndc[2u];
                phi_950_ = (_e435 > 1f);
            }
            let _e438 = phi_950_;
            if _e438 {
                break;
            }
            let _e439 = ndc;
            uv = ((_e439.xy * 0.5f) + vec2(0.5f));
            let _e445 = uv[1u];
            uv[1u] = (1f - _e445);
            let _e448 = uv;
            let _e449 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e448, 0f);
            d = _e449.x;
            let _e451 = d;
            let _e453 = ndc[2u];
            if (_e451 >= _e453) {
                continue;
            }
            let _e456 = unnamed.cameraInverse;
            let _e457 = ndc;
            let _e458 = _e457.xy;
            let _e459 = d;
            hit = (_e456 * vec4<f32>(_e458.x, _e458.y, _e459, 1f));
            let _e465 = hit[3u];
            let _e466 = hit;
            let _e469 = (_e466.xyz / vec3(_e465));
            hit[0u] = _e469.x;
            hit[1u] = _e469.y;
            hit[2u] = _e469.z;
            let _e477 = unnamed_1.camera;
            let _e479 = q_1;
            let _e482 = unnamed_1.camera;
            let _e484 = hit;
            gap = (distance(_e477.xyz, _e479) - distance(_e482.xyz, _e484.xyz));
            let _e488 = gap;
            let _e489 = reach;
            let _e492 = gap;
            let _e493 = reach;
            if ((_e488 > (0.01f * _e489)) && (_e492 < _e493)) {
                let _e496 = k;
                return (f32((_e496 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e500 = k;
            k = (_e500 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i: ptr<function, i32>, p_3: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel: f32;
    var count: f32;
    var size: f32;
    var radius: f32;
    var m: mat4x4<f32>;
    var c_1: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_1: vec2<f32>;
    var det: f32;
    var slope: vec2<f32>;
    var local_1: vec2<f32>;
    var limit: f32;
    var z: f32;
    var lo: vec2<f32>;
    var hi: vec2<f32>;
    var v: f32;
    var k_1: i32;
    var offset: vec2<f32>;
    var indexable: array<vec2<f32>, 12>;
    var q_2: vec2<f32>;
    var plane: f32;

    let _e391 = (*i);
    let _e394 = unnamed.cascadeTexels[_e391];
    texel = _e394;
    let _e397 = unnamed.cascadeView[3u];
    count = _e397;
    let _e398 = textureDimensions(shadowMapTexture, 0i);
    size = f32(vec2<i32>(_e398).y);
    let _e404 = unnamed.cascadeSettings[1u];
    let _e405 = texel;
    let _e406 = size;
    let _e409 = size;
    radius = max((_e404 / (_e405 * _e406)), (1.5f / _e409));
    let _e412 = (*i);
    let _e415 = unnamed.cascadeMatrices[_e412];
    m = _e415;
    let _e416 = m;
    let _e417 = (*p_3);
    let _e418 = (*n_1);
    let _e419 = texel;
    let _e422 = (_e417 + (_e418 * (1.4f * _e419)));
    c_1 = (_e416 * vec4<f32>(_e422.x, _e422.y, _e422.z, 1f));
    let _e428 = m;
    let _e429 = (*dpdx_);
    ex = (_e428 * vec4<f32>(_e429.x, _e429.y, _e429.z, 0f)).xyz;
    let _e436 = m;
    let _e437 = (*dpdy_);
    ey = (_e436 * vec4<f32>(_e437.x, _e437.y, _e437.z, 0f)).xyz;
    let _e444 = ex;
    ux = (_e444.xy * 0.5f);
    let _e447 = ey;
    uy = (_e447.xy * 0.5f);
    let _e450 = c_1;
    uv_1 = ((_e450.xy * 0.5f) + vec2(0.5f));
    let _e456 = uv_1[1u];
    uv_1[1u] = (1f - _e456);
    let _e460 = ux[1u];
    ux[1u] = -(_e460);
    let _e464 = uy[1u];
    uy[1u] = -(_e464);
    let _e468 = ux[0u];
    let _e470 = uy[1u];
    let _e473 = ux[1u];
    let _e475 = uy[0u];
    det = ((_e468 * _e470) - (_e473 * _e475));
    let _e478 = det;
    if (abs(_e478) > 0.00000000000001f) {
        let _e482 = ex[2u];
        let _e484 = uy[1u];
        let _e487 = ey[2u];
        let _e489 = ux[1u];
        let _e493 = ey[2u];
        let _e495 = ux[0u];
        let _e498 = ex[2u];
        let _e500 = uy[0u];
        let _e504 = det;
        local_1 = (vec2<f32>(((_e482 * _e484) - (_e487 * _e489)), ((_e493 * _e495) - (_e498 * _e500))) / vec2(_e504));
    } else {
        local_1 = vec2<f32>(0f, 0f);
    }
    let _e507 = local_1;
    slope = _e507;
    let _e508 = radius;
    let _e510 = texel;
    let _e512 = size;
    let _e514 = (*i);
    let _e517 = unnamed.cascadeDepths[_e514];
    limit = ((((4f * _e508) * _e510) * _e512) / _e517);
    let _e520 = c_1[2u];
    let _e521 = texel;
    let _e523 = (*i);
    let _e526 = unnamed.cascadeDepths[_e523];
    let _e529 = slope;
    let _e531 = size;
    let _e533 = limit;
    z = ((_e520 - ((0.6f * _e521) / _e526)) - min((length(_e529) / _e531), _e533));
    let _e536 = size;
    lo = vec2((0.5f / _e536));
    let _e539 = lo;
    hi = (vec2<f32>(1f, 1f) - _e539);
    v = 0f;
    k_1 = 0i;
    loop {
        let _e541 = k_1;
        if (_e541 < 12i) {
            let _e543 = k_1;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e545 = indexable[_e543];
            let _e546 = radius;
            offset = (_e545 * _e546);
            let _e548 = uv_1;
            let _e549 = offset;
            let _e551 = lo;
            let _e552 = hi;
            q_2 = clamp((_e548 + _e549), _e551, _e552);
            let _e554 = z;
            let _e555 = slope;
            let _e556 = offset;
            let _e558 = limit;
            let _e560 = limit;
            plane = (_e554 + clamp(dot(_e555, _e556), -(_e558), _e560));
            let _e563 = plane;
            let _e564 = (*i);
            let _e567 = q_2[0u];
            let _e569 = count;
            let _e572 = q_2[1u];
            let _e574 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e564) + _e567) / _e569), _e572), 0f);
            let _e577 = v;
            v = (_e577 + step(_e563, _e574.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e579 = k_1;
            k_1 = (_e579 + 1i);
        }
    }
    let _e581 = v;
    return (_e581 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_1: i32;
    var previous: f32;
    var i_1: i32;
    var split: f32;
    var v_1: f32;
    var param_4: i32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;
    var param_8: vec3<f32>;
    var band: f32;
    var f_1: f32;
    var local_2: f32;
    var local_3: f32;
    var param_9: i32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var param_12: vec3<f32>;
    var param_13: vec3<f32>;

    let _e386 = (*p_4);
    let _e388 = unnamed_1.camera;
    let _e392 = unnamed.cascadeView;
    depth = dot((_e386 - _e388.xyz), _e392.xyz);
    let _e397 = unnamed.cascadeView[3u];
    count_1 = i32(_e397);
    let _e401 = unnamed.cascadeSettings[3u];
    previous = _e401;
    i_1 = 0i;
    loop {
        let _e402 = i_1;
        if (_e402 < 4i) {
            let _e404 = i_1;
            let _e405 = count_1;
            if (_e404 >= _e405) {
                break;
            }
            let _e407 = i_1;
            let _e410 = unnamed.cascadeSplits[_e407];
            split = _e410;
            let _e411 = depth;
            let _e412 = split;
            if (_e411 <= _e412) {
                let _e414 = i_1;
                param_4 = _e414;
                let _e415 = (*p_4);
                param_5 = _e415;
                let _e416 = (*n_2);
                param_6 = _e416;
                let _e417 = (*dpdx_1);
                param_7 = _e417;
                let _e418 = (*dpdy_1);
                param_8 = _e418;
                let _e419 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e419;
                let _e420 = split;
                let _e421 = previous;
                let _e425 = unnamed.cascadeSettings[0u];
                band = ((_e420 - _e421) * _e425);
                let _e427 = band;
                if (_e427 > 0f) {
                    let _e429 = split;
                    let _e430 = band;
                    let _e432 = split;
                    let _e433 = depth;
                    local_2 = smoothstep((_e429 - _e430), _e432, _e433);
                } else {
                    local_2 = 0f;
                }
                let _e435 = local_2;
                f_1 = _e435;
                let _e436 = f_1;
                if (_e436 > 0f) {
                    let _e438 = v_1;
                    let _e439 = i_1;
                    let _e441 = count_1;
                    if ((_e439 + 1i) < _e441) {
                        let _e443 = i_1;
                        param_9 = (_e443 + 1i);
                        let _e445 = (*p_4);
                        param_10 = _e445;
                        let _e446 = (*n_2);
                        param_11 = _e446;
                        let _e447 = (*dpdx_1);
                        param_12 = _e447;
                        let _e448 = (*dpdy_1);
                        param_13 = _e448;
                        let _e449 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_3 = _e449;
                    } else {
                        local_3 = 1f;
                    }
                    let _e450 = local_3;
                    let _e451 = f_1;
                    v_1 = mix(_e438, _e450, _e451);
                }
                let _e453 = v_1;
                return _e453;
            }
            let _e454 = split;
            previous = _e454;
            continue;
        } else {
            break;
        }
        continuing {
            let _e455 = i_1;
            i_1 = (_e455 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_5: ptr<function, vec3<f32>>) -> f32 {
    var edge: vec2<f32>;
    var fade: f32;
    var d_1: vec2<f32>;
    var z_1: f32;
    var v_2: f32;
    var a_1: vec2<f32>;
    var b: vec2<f32>;
    var phi_339_: bool;
    var phi_346_: bool;

    let _e370 = (*p_5);
    let _e372 = (*p_5);
    edge = min(_e370.xy, (vec2(1f) - _e372.xy));
    let _e378 = edge[0u];
    let _e380 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e378, _e380));
    let _e383 = fade;
    let _e384 = (_e383 == 0f);
    phi_339_ = _e384;
    if !(_e384) {
        let _e387 = (*p_5)[2u];
        phi_339_ = (_e387 < 0f);
    }
    let _e390 = phi_339_;
    phi_346_ = _e390;
    if !(_e390) {
        let _e393 = (*p_5)[2u];
        phi_346_ = (_e393 > 1f);
    }
    let _e396 = phi_346_;
    if _e396 {
        return 1f;
    }
    let _e397 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e397)));
    let _e403 = (*p_5)[2u];
    z_1 = (_e403 - 0.00024f);
    let _e405 = z_1;
    let _e406 = (*p_5);
    let _e408 = textureSample(shadowMapTexture, shadowMapSampler, _e406.xy);
    v_2 = step(_e405, _e408.x);
    let _e411 = d_1;
    a_1 = (_e411 * vec2<f32>(0.53f, 1.23f));
    let _e413 = d_1;
    b = (_e413 * vec2<f32>(1.23f, -0.53f));
    let _e415 = z_1;
    let _e416 = (*p_5);
    let _e418 = a_1;
    let _e420 = textureSample(shadowMapTexture, shadowMapSampler, (_e416.xy + _e418));
    let _e423 = z_1;
    let _e424 = (*p_5);
    let _e426 = a_1;
    let _e428 = textureSample(shadowMapTexture, shadowMapSampler, (_e424.xy - _e426));
    let _e432 = v_2;
    v_2 = (_e432 + (step(_e415, _e420.x) + step(_e423, _e428.x)));
    let _e434 = z_1;
    let _e435 = (*p_5);
    let _e437 = b;
    let _e439 = textureSample(shadowMapTexture, shadowMapSampler, (_e435.xy + _e437));
    let _e442 = z_1;
    let _e443 = (*p_5);
    let _e445 = b;
    let _e447 = textureSample(shadowMapTexture, shadowMapSampler, (_e443.xy - _e445));
    let _e451 = v_2;
    v_2 = (_e451 + (step(_e434, _e439.x) + step(_e442, _e447.x)));
    let _e453 = v_2;
    let _e455 = fade;
    return mix(1f, (_e453 * 0.2f), _e455);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e371 = (*xz);
    let _e372 = (*motion);
    let _e374 = (*time);
    let _e378 = (*motion)[2u];
    p_6 = ((_e371 - (_e372.xy * _e374)) / vec2(_e378));
    let _e381 = p_6;
    param_14 = _e381;
    let _e382 = noise2_u0028_vf2_u003b((&param_14));
    let _e384 = p_6;
    param_15 = ((_e384 * 2.03f) + vec2(7.1f));
    let _e388 = noise2_u0028_vf2_u003b((&param_15));
    let _e391 = p_6;
    param_16 = ((_e391 * 4.11f) + vec2(2.3f));
    let _e395 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e382) + (0.3f * _e388)) + (0.2f * _e395));
    let _e399 = (*layer)[2u];
    let _e403 = (*layer)[2u];
    let _e406 = n_3;
    return smoothstep(((1f - _e399) - 0.12f), ((1f - _e403) + 0.12f), _e406);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1182_: bool;
    var phi_1189_: bool;
    var phi_1196_: bool;

    phi_1182_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e375 = (*layer_1)[1u];
        phi_1182_ = (_e375 <= 0f);
    }
    let _e378 = phi_1182_;
    phi_1189_ = _e378;
    if !(_e378) {
        let _e381 = (*motion_1)[3u];
        phi_1189_ = (_e381 <= 0f);
    }
    let _e384 = phi_1189_;
    phi_1196_ = _e384;
    if !(_e384) {
        let _e387 = (*l_1)[1u];
        phi_1196_ = (_e387 <= 0.01f);
    }
    let _e390 = phi_1196_;
    if _e390 {
        return 1f;
    }
    let _e392 = (*layer_1)[0u];
    let _e394 = (*layer_1)[1u];
    let _e398 = (*p_7)[1u];
    let _e401 = (*l_1)[1u];
    t = (((_e392 + (0.5f * _e394)) - _e398) / _e401);
    let _e403 = t;
    if (_e403 <= 0f) {
        return 1f;
    }
    let _e405 = (*p_7);
    let _e407 = (*l_1);
    let _e409 = t;
    param_17 = (_e405.xz + (_e407.xz * _e409));
    let _e412 = (*time_1);
    param_18 = _e412;
    let _e413 = (*layer_1);
    param_19 = _e413;
    let _e414 = (*motion_1);
    param_20 = _e414;
    let _e415 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e417 = (*layer_1)[3u];
    let _e420 = (*layer_1)[1u];
    let _e424 = (*l_1)[1u];
    depth_1 = ((((_e415 * _e417) * _e420) * 0.6f) / _e424);
    let _e426 = depth_1;
    let _e430 = (*motion_1)[3u];
    return mix(1f, exp(-(_e426)), _e430);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b(n_4: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var clouds: f32;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: f32;
    var param_24: vec4<f32>;
    var param_25: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_26: vec3<f32>;
    var l_2: vec3<f32>;
    var b_1: vec3<f32>;
    var local_4: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var phi_1279_: bool;

    let _e384 = unnamed_1.sun;
    let _e387 = world_1;
    param_21 = _e387;
    param_22 = normalize(_e384.xyz);
    let _e390 = unnamed_1.camera[3u];
    param_23 = _e390;
    let _e392 = unnamed.cloudLayer;
    param_24 = _e392;
    let _e394 = unnamed.cloudMotion;
    param_25 = _e394;
    let _e395 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
    clouds = _e395;
    phi_1279_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e399 = unnamed.cascadeView[3u];
        phi_1279_ = (_e399 < 0.5f);
    }
    let _e402 = phi_1279_;
    if _e402 {
        let _e404 = unnamed_1.drawLightProjection;
        let _e405 = world_1;
        let _e406 = surfaceNormal_1;
        let _e408 = (_e405 + (_e406 * 0.022f));
        shadowCoord = (_e404 * vec4<f32>(_e408.x, _e408.y, _e408.z, 1f)).xyz;
        let _e415 = shadowCoord;
        let _e419 = ((_e415.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e419.x;
        shadowCoord[1u] = _e419.y;
        let _e424 = shadowCoord;
        param_26 = _e424;
        let _e425 = visibility_u0028_vf3_u003b((&param_26));
        let _e426 = clouds;
        return (_e425 * _e426);
    }
    let _e429 = unnamed_1.sun;
    l_2 = normalize(_e429.xyz);
    let _e432 = (*n_4);
    let _e433 = l_2;
    if (dot(_e432, _e433) < 0f) {
        let _e436 = (*n_4);
        local_4 = -(_e436);
    } else {
        let _e438 = (*n_4);
        local_4 = _e438;
    }
    let _e439 = local_4;
    b_1 = _e439;
    let _e440 = world_1;
    param_27 = _e440;
    let _e441 = b_1;
    param_28 = _e441;
    let _e442 = (*dpdx_2);
    param_29 = _e442;
    let _e443 = (*dpdy_2);
    param_30 = _e443;
    let _e444 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_27), (&param_28), (&param_29), (&param_30));
    let _e445 = world_1;
    param_31 = _e445;
    let _e446 = b_1;
    param_32 = _e446;
    let _e447 = l_2;
    param_33 = _e447;
    let _e448 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_31), (&param_32), (&param_33));
    let _e450 = clouds;
    return ((_e444 * _e448) * _e450);
}

fn debugDraw_u0028_() -> i32 {
    let _e363 = surfaceMode[2u];
    return i32(_e363);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e363 = (*c_2);
    (*c_2) = clamp(_e363, vec3(0f), vec3(1f));
    let _e367 = (*c_2);
    let _e372 = (*c_2);
    let _e374 = (*c_2);
    return select(((pow(_e367, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e372 * 12.92f), (_e374 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_34: vec3<f32>;
    var id: u32;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e376 = (*view);
    if (_e376 == 1i) {
        let _e378 = (*base);
        param_34 = _e378;
        let _e379 = linearToSrgb_u0028_vf3_u003b((&param_34));
        c_3 = _e379;
    } else {
        let _e380 = (*view);
        if (_e380 == 2i) {
            let _e382 = (*n_5);
            c_3 = clamp(((_e382 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e389 = (*view);
            if (_e389 == 3i) {
                let _e391 = (*roughness);
                c_3 = vec3(_e391);
            } else {
                let _e393 = (*view);
                if (_e393 == 4i) {
                    let _e395 = world_1;
                    let _e397 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e395, _e397.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e406 = (*view);
                    if (_e406 == 5i) {
                        let _e408 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e408 + 1i)) * 10368889u) & 16777215u);
                        let _e413 = id;
                        let _e417 = id;
                        let _e422 = id;
                        c_3 = (vec3<f32>(f32((_e413 >> u32(16i))), f32(((_e417 >> u32(8i)) & 255u)), f32((_e422 & 255u))) / vec3(255f));
                    } else {
                        let _e428 = (*view);
                        if (_e428 == 6i) {
                            let _e430 = (*direct);
                            param_35 = _e430;
                            let _e431 = linearToSrgb_u0028_vf3_u003b((&param_35));
                            c_3 = _e431;
                        } else {
                            let _e432 = (*view);
                            if (_e432 == 7i) {
                                let _e434 = (*indirect);
                                param_36 = _e434;
                                let _e435 = linearToSrgb_u0028_vf3_u003b((&param_36));
                                c_3 = _e435;
                            } else {
                                let _e436 = (*view);
                                if (_e436 == 8i) {
                                    let _e438 = (*reflection);
                                    param_37 = _e438;
                                    let _e439 = linearToSrgb_u0028_vf3_u003b((&param_37));
                                    c_3 = _e439;
                                } else {
                                    let _e440 = (*view);
                                    if (_e440 == 9i) {
                                        let _e442 = (*shadow);
                                        c_3 = vec3(_e442);
                                    } else {
                                        return vec4<f32>(0.015686275f, 0.015686275f, 0.015686275f, 0f);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
    let _e444 = c_3;
    return vec4<f32>(_e444.x, _e444.y, _e444.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e367 = unnamed_1.sun[3u];
    let _e368 = (*c_4);
    (*c_4) = (_e368 * _e367);
    let _e370 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e370 - vec3(0.68f)));
    let _e374 = (*c_4);
    let _e376 = toe;
    let _e378 = toe;
    (*c_4) = (min(_e374, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e376 * 0.34f) / (_e378 + vec3(0.34f))));
    let _e383 = (*c_4);
    (*c_4) = (((_e383 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e389 = (*c_4);
    let _e392 = (*c_4);
    (*c_4) = mix(vec3(dot(_e389, vec3<f32>(0.24f, 0.67f, 0.09f))), _e392, vec3(1.11f));
    let _e396 = (*c_4)[2u];
    let _e400 = (*c_4);
    (*c_4) = (_e400 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e396))));
    let _e402 = (*c_4);
    let _e403 = (*ndc_1);
    let _e404 = (*ndc_1);
    return (_e402 * (1f - (0.105f * dot(_e403, _e404))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_1: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_38: vec2<f32>;
    var param_39: vec2<f32>;
    var param_40: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e375 = (*dir)[1u];
    up = max(_e375, 0f);
    let _e378 = unnamed_1.fog;
    let _e380 = up;
    c_5 = mix(_e378.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e380)));
    let _e384 = c_5;
    let _e385 = up;
    c_5 = mix(_e384, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e385)));
    let _e389 = (*light_1);
    halo = pow(_e389, 9f);
    let _e391 = halo;
    let _e393 = c_5;
    c_5 = (_e393 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e391));
    let _e395 = (*dir);
    let _e397 = up;
    let _e403 = unnamed_1.camera[3u];
    st = ((_e395.xz * (1.65f / (_e397 + 0.085f))) + vec2<f32>((_e403 * 0.009f), 0f));
    let _e407 = st;
    param_38 = _e407;
    let _e408 = noise2_u0028_vf2_u003b((&param_38));
    let _e410 = st;
    param_39 = (_e410 * 2.15f);
    let _e412 = noise2_u0028_vf2_u003b((&param_39));
    let _e415 = st;
    param_40 = (_e415 * 5.2f);
    let _e417 = noise2_u0028_vf2_u003b((&param_40));
    cloud = (((0.55f * _e408) + (0.29f * _e412)) + (0.16f * _e417));
    let _e420 = cloud;
    let _e422 = up;
    cover = (smoothstep(0.48f, 0.72f, _e420) * smoothstep(0.015f, 0.19f, _e422));
    let _e425 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e425)));
    let _e429 = c_5;
    let _e430 = cloudTint;
    let _e431 = halo;
    let _e434 = cover;
    c_5 = mix(_e429, (_e430 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e431)), vec3((_e434 * 0.85f)));
    let _e438 = (*light_1);
    let _e441 = (*light_1);
    let _e446 = c_5;
    c_5 = (_e446 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e438, 74f) * 0.55f) + (0.62f * pow(_e441, 580f)))));
    let _e448 = c_5;
    let _e449 = (*light_1);
    return (_e448 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e449)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_5: f32;

    let _e371 = screenPosition[3u];
    reach_1 = _e371;
    let _e372 = reach_1;
    if (_e372 <= 0f) {
        return 1f;
    }
    let _e374 = screenPosition;
    let _e377 = screenPosition[2u];
    ndc_2 = (_e374.xy / vec2(_e377));
    let _e380 = ndc_2;
    uv_2 = ((_e380 * 0.5f) + vec2(0.5f));
    let _e385 = uv_2[1u];
    uv_2[1u] = (1f - _e385);
    let _e388 = uv_2;
    let _e389 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e388, 0f);
    d_2 = _e389.x;
    let _e391 = d_2;
    if (_e391 >= 0.9999998f) {
        return 1f;
    }
    let _e394 = unnamed.cameraInverse;
    let _e395 = ndc_2;
    let _e396 = d_2;
    hit_1 = (_e394 * vec4<f32>(_e395.x, _e395.y, _e396, 1f));
    let _e402 = hit_1[3u];
    let _e403 = hit_1;
    let _e406 = (_e403.xyz / vec3(_e402));
    hit_1[0u] = _e406.x;
    hit_1[1u] = _e406.y;
    hit_1[2u] = _e406.z;
    let _e413 = hit_1;
    let _e415 = world_1;
    behind = (_e413.xyz - _e415);
    let _e417 = behind;
    let _e418 = world_1;
    let _e420 = unnamed_1.camera;
    if (dot(_e417, (_e418 - _e420.xyz)) > 0f) {
        let _e425 = behind;
        local_5 = length(_e425);
    } else {
        local_5 = 0f;
    }
    let _e427 = local_5;
    gap_1 = _e427;
    let _e428 = reach_1;
    let _e429 = gap_1;
    return smoothstep(0f, _e428, _e429);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e363 = surfaceMode[3u];
    return i32(_e363);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_41: f32;
    var param_42: vec3<f32>;

    let _e372 = unnamed_1.fog[3u];
    if (_e372 <= 0f) {
        let _e374 = (*c_6);
        return _e374;
    }
    let _e375 = world_1;
    let _e377 = unnamed_1.camera;
    path = (_e375 - _e377.xyz);
    let _e380 = path;
    dist = length(_e380);
    let _e382 = path;
    let _e383 = dist;
    let _e388 = unnamed_1.sun;
    light_2 = max(0f, dot((_e382 / vec3(max(_e383, 0.001f))), _e388.xyz));
    let _e394 = unnamed_1.fog[3u];
    let _e396 = dist;
    let _e401 = world_1[1u];
    air = (1f - exp(((-(_e394) * max(0f, (_e396 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e401 * 0.05f)), 0f, 1f))))));
    let _e410 = light_2;
    param_41 = _e410;
    let _e411 = hazeColor_u0028_f1_u003b((&param_41));
    airColor = _e411;
    let _e412 = light_2;
    let _e415 = light_2;
    let _e420 = airColor;
    airColor = (_e420 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e412, 38f)) + (0.29f * pow(_e415, 7f)))));
    let _e422 = (*c_6);
    let _e423 = airColor;
    param_42 = _e423;
    let _e424 = srgbToLinear_u0028_vf3_u003b((&param_42));
    let _e425 = air;
    return mix(_e422, _e424, vec3(_e425));
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_3: vec2<f32>;
    var inside: f32;
    var edge_1: f32;

    let _e376 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e376);
    let _e380 = unnamed.weatherData[2i];
    let _e385 = unnamed.weatherData[3i][3u];
    slant = (_e380.xy / vec2(max(_e385, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e389 = i_2;
        if (_e389 < 8i) {
            let _e391 = i_2;
            let _e392 = count_2;
            if (_e391 >= _e392) {
                break;
            }
            let _e394 = i_2;
            let _e399 = unnamed.weatherData[(4i + (2i * _e394))];
            lo_1 = _e399.xyz;
            let _e401 = i_2;
            let _e406 = unnamed.weatherData[(5i + (2i * _e401))];
            hi_1 = _e406.xyz;
            let _e409 = lo_1[1u];
            let _e411 = (*p_8)[1u];
            h = (_e409 - _e411);
            let _e413 = h;
            if (_e413 < 0f) {
                continue;
            }
            let _e415 = (*p_8);
            let _e417 = slant;
            let _e418 = h;
            q_3 = (_e415.xz - (_e417 * _e418));
            let _e422 = q_3[0u];
            let _e424 = lo_1[0u];
            let _e427 = hi_1[0u];
            let _e429 = q_3[0u];
            let _e433 = q_3[1u];
            let _e435 = lo_1[2u];
            let _e438 = hi_1[2u];
            let _e440 = q_3[1u];
            inside = min(min((_e422 - _e424), (_e427 - _e429)), min((_e433 - _e435), (_e438 - _e440)));
            let _e444 = h;
            edge_1 = (0.08f + (0.03f * _e444));
            let _e447 = cover_1;
            let _e448 = edge_1;
            let _e450 = edge_1;
            let _e451 = inside;
            cover_1 = max(_e447, smoothstep(-(_e448), _e450, _e451));
            continue;
        } else {
            break;
        }
        continuing {
            let _e454 = i_2;
            i_2 = (_e454 + 1i);
        }
    }
    let _e456 = cover_1;
    return _e456;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_43: vec3<f32>;

    let _e372 = unnamed.weatherData[1i][2u];
    flash = _e372;
    let _e373 = flash;
    if (NO_WEATHER || (_e373 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e376 = world_1;
    param_43 = _e376;
    let _e377 = shelterCover_u0028_vf3_u003b((&param_43));
    open = (1f - (0.75f * _e377));
    let _e380 = flash;
    let _e381 = open;
    let _e385 = unnamed.weatherData[3i];
    let _e388 = (*base_1);
    let _e390 = (*metallic);
    let _e393 = (*ao);
    let _e396 = (*n_6)[1u];
    return (((((_e385.xyz * (_e380 * _e381)) * _e388) * (1f - _e390)) * _e393) * (0.35f + (0.65f * max(_e396, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e364 = (*uv_3);
    let _e365 = (*pitch);
    let _e370 = (*pitch);
    return ((vec2(1f) + (_e364 * (_e365 - 2f))) / vec2(_e370));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2098_: bool;

    let _e364 = (*ray);
    a_2 = abs(_e364);
    let _e367 = a_2[0u];
    let _e369 = a_2[1u];
    let _e370 = (_e367 >= _e369);
    phi_2098_ = _e370;
    if _e370 {
        let _e372 = a_2[0u];
        let _e374 = a_2[2u];
        phi_2098_ = (_e372 >= _e374);
    }
    let _e377 = phi_2098_;
    if _e377 {
        let _e379 = (*ray)[0u];
        return select(1i, 0i, (_e379 >= 0f));
    }
    let _e383 = a_2[1u];
    let _e385 = a_2[2u];
    if (_e383 >= _e385) {
        let _e388 = (*ray)[1u];
        return select(3i, 2i, (_e388 >= 0f));
    }
    let _e392 = (*ray)[2u];
    return select(5i, 4i, (_e392 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_44: vec3<f32>;
    var st_1: vec2<f32>;
    var local_6: f32;
    var local_7: f32;
    var local_8: f32;
    var param_45: vec2<f32>;
    var param_46: f32;

    let _e372 = (*d_3);
    param_44 = _e372;
    let _e373 = pointFace_u0028_vf3_u003b((&param_44));
    face = _e373;
    let _e374 = face;
    if (_e374 < 2i) {
        let _e376 = face;
        if (_e376 == 0i) {
            let _e379 = (*d_3)[2u];
            local_6 = -(_e379);
        } else {
            let _e382 = (*d_3)[2u];
            local_6 = _e382;
        }
        let _e383 = local_6;
        let _e385 = (*d_3)[1u];
        let _e389 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e383, -(_e385)) / vec2(abs(_e389)));
    } else {
        let _e393 = face;
        if (_e393 < 4i) {
            let _e396 = (*d_3)[0u];
            let _e397 = face;
            if (_e397 == 2i) {
                let _e400 = (*d_3)[2u];
                local_7 = _e400;
            } else {
                let _e402 = (*d_3)[2u];
                local_7 = -(_e402);
            }
            let _e404 = local_7;
            let _e407 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e396, _e404) / vec2(abs(_e407)));
        } else {
            let _e411 = face;
            if (_e411 == 4i) {
                let _e414 = (*d_3)[0u];
                local_8 = _e414;
            } else {
                let _e416 = (*d_3)[0u];
                local_8 = -(_e416);
            }
            let _e418 = local_8;
            let _e420 = (*d_3)[1u];
            let _e424 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e418, -(_e420)) / vec2(abs(_e424)));
        }
    }
    let _e428 = face;
    let _e431 = st_1;
    param_45 = ((_e431 * 0.5f) + vec2(0.5f));
    let _e435 = (*pitch_1);
    param_46 = _e435;
    let _e436 = innerTile_u0028_vf2_u003b_f1_u003b((&param_45), (&param_46));
    return (vec2<f32>(f32(_e428), 0f) + _e436);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_47: vec3<f32>;
    var param_48: f32;

    let _e371 = unnamed.localLights[0i][2u];
    c_7 = _e371;
    let _e375 = unnamed.localLights[0i][3u];
    s = _e375;
    let _e376 = c_7;
    let _e378 = (*direction)[0u];
    let _e380 = s;
    let _e382 = (*direction)[2u];
    let _e386 = (*direction)[1u];
    let _e387 = s;
    let _e389 = (*direction)[0u];
    let _e391 = c_7;
    let _e393 = (*direction)[2u];
    param_47 = vec3<f32>(((_e376 * _e378) - (_e380 * _e382)), _e386, ((_e387 * _e389) + (_e391 * _e393)));
    let _e397 = (*pitch_2);
    param_48 = _e397;
    let _e398 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_47), (&param_48));
    return _e398;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e365 = (*face_1);
    let _e366 = (*layer_2);
    let _e371 = (*grid);
    let _e373 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e365 + vec2<f32>(0f, (6f + (8f * _e366)))) / _e371), 0f);
    return _e373.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e369 = (*roughness_1);
    row = (_e369 * 5f);
    let _e371 = (*face_2);
    let _e372 = row;
    let _e374 = (*layer_3);
    lo_2 = (_e371 + vec2<f32>(0f, (floor(_e372) + (8f * _e374))));
    let _e379 = (*face_2);
    let _e380 = row;
    let _e382 = (*layer_3);
    hi_2 = (_e379 + vec2<f32>(0f, (ceil(_e380) + (8f * _e382))));
    let _e387 = lo_2;
    let _e388 = (*grid_1);
    let _e390 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e387 / _e388), 0f);
    let _e392 = hi_2;
    let _e393 = (*grid_1);
    let _e395 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e392 / _e393), 0f);
    let _e397 = row;
    return mix(_e390.xyz, _e395.xyz, vec3(fract(_e397)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_9: vec3<f32>;

    let _e372 = (*i_3);
    let _e377 = unnamed.reflectionData[(4i + (2i * _e372))];
    center = _e377.xyz;
    let _e379 = (*i_3);
    let _e384 = unnamed.reflectionData[(5i + (2i * _e379))];
    extents = _e384.xyz;
    let _e386 = center;
    let _e387 = extents;
    let _e389 = (*p_9);
    low = ((_e386 - _e387) - _e389);
    let _e391 = center;
    let _e392 = extents;
    let _e394 = (*p_9);
    high = ((_e391 + _e392) - _e394);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e396 = axis;
        if (_e396 < 3i) {
            let _e398 = axis;
            let _e400 = (*r)[_e398];
            if (abs(_e400) >= 0.000001f) {
                let _e403 = t_1;
                let _e404 = axis;
                let _e406 = low[_e404];
                let _e407 = axis;
                let _e409 = (*r)[_e407];
                let _e411 = axis;
                let _e413 = high[_e411];
                let _e414 = axis;
                let _e416 = (*r)[_e414];
                t_1 = min(_e403, max((_e406 / _e409), (_e413 / _e416)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e420 = axis;
            axis = (_e420 + 1i);
        }
    }
    let _e422 = t_1;
    if (_e422 < 100000000000000000000000000000f) {
        let _e424 = (*p_9);
        let _e425 = (*r);
        let _e426 = t_1;
        let _e430 = center;
        local_9 = ((_e424 + (_e425 * max(_e426, 0f))) - _e430);
    } else {
        let _e432 = (*r);
        local_9 = _e432;
    }
    let _e433 = local_9;
    return _e433;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_10: f32;

    let _e369 = (*i_4);
    let _e374 = unnamed.reflectionData[(4i + (2i * _e369))];
    shape = _e374;
    let _e375 = (*i_4);
    let _e380 = unnamed.reflectionData[(5i + (2i * _e375))];
    size_1 = _e380;
    let _e381 = size_1;
    let _e383 = (*p_10);
    let _e384 = shape;
    inside_1 = (_e381.xyz - abs((_e383 - _e384.xyz)));
    let _e390 = inside_1[0u];
    let _e392 = inside_1[1u];
    let _e394 = inside_1[2u];
    margin = min(_e390, min(_e392, _e394));
    let _e397 = margin;
    if (_e397 <= 0f) {
        return 0f;
    }
    let _e400 = shape[3u];
    if (_e400 > 0f) {
        let _e402 = margin;
        let _e404 = shape[3u];
        local_10 = min((_e402 / _e404), 1f);
    } else {
        local_10 = 1f;
    }
    let _e407 = local_10;
    return _e407;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3743_: bool;

    phi_3743_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e366 = unnamed.reflectionData[3i][0u];
        phi_3743_ = (_e366 < 0.5f);
    }
    let _e369 = phi_3743_;
    if _e369 {
        return 1f;
    }
    let _e370 = gl_FragCoord_1;
    let _e373 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e370.xy), 0i);
    return _e373.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e364 = (*ndc_3);
    uv_4 = ((_e364.xy * 0.5f) + vec2(0.5f));
    let _e370 = uv_4[1u];
    uv_4[1u] = (1f - _e370);
    let _e373 = uv_4;
    return _e373;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var last: f32;
    var found: f32;
    var k_2: i32;
    var f_2: f32;
    var t_2: f32;
    var q_4: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_4: f32;
    var param_49: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_5: f32;
    var param_50: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_51: vec3<f32>;
    var d_6: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_52: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_53: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3147_: bool;
    var phi_3154_: bool;
    var phi_3162_: bool;
    var phi_3169_: bool;
    var phi_3274_: bool;
    var phi_3295_: bool;

    let _e417 = unnamed.reflectionData[0i];
    settings = _e417;
    let _e420 = unnamed.reflectionData[1i];
    history = _e420;
    phi_3147_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e425 = unnamed.reflectionData[3i][1u];
        phi_3147_ = (_e425 < 0.5f);
    }
    let _e428 = phi_3147_;
    phi_3154_ = _e428;
    if !(_e428) {
        let _e431 = history[2u];
        phi_3154_ = (_e431 < 0.5f);
    }
    let _e434 = phi_3154_;
    phi_3162_ = _e434;
    if !(_e434) {
        let _e436 = (*roughness_2);
        let _e438 = history[0u];
        phi_3162_ = (_e436 >= _e438);
    }
    let _e441 = phi_3162_;
    phi_3169_ = _e441;
    if !(_e441) {
        let _e444 = settings[0u];
        phi_3169_ = (_e444 <= 0f);
    }
    let _e447 = phi_3169_;
    if _e447 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e448 = (*v_3);
    let _e450 = (*n_7);
    r_1 = reflect(-(_e448), _e450);
    let _e453 = settings[1u];
    reach_2 = _e453;
    let _e455 = settings[3u];
    thickness = _e455;
    let _e457 = settings[2u];
    steps = i32(_e457);
    let _e460 = unnamed_1.camera;
    let _e462 = world_1;
    eyeDistance = distance(_e460.xyz, _e462);
    let _e464 = world_1;
    let _e465 = (*n_7);
    let _e466 = eyeDistance;
    start_1 = (_e464 + (_e465 * max(0.01f, (0.002f * _e466))));
    last = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e471 = k_2;
        if (_e471 <= 64i) {
            let _e473 = k_2;
            let _e474 = steps;
            if (_e473 > _e474) {
                break;
            }
            let _e476 = k_2;
            let _e478 = steps;
            f_2 = (f32(_e476) / f32(_e478));
            let _e481 = reach_2;
            let _e482 = f_2;
            let _e484 = f_2;
            t_2 = ((_e481 * _e482) * _e484);
            let _e486 = start_1;
            let _e487 = r_1;
            let _e488 = t_2;
            q_4 = (_e486 + (_e487 * _e488));
            let _e493 = unnamed.reflectionMatrices[0i];
            let _e494 = q_4;
            clip_1 = (_e493 * vec4<f32>(_e494.x, _e494.y, _e494.z, 1f));
            let _e501 = clip_1[3u];
            if (_e501 <= 0f) {
                break;
            }
            let _e503 = clip_1;
            let _e506 = clip_1[3u];
            ndc_4 = (_e503.xyz / vec3(_e506));
            let _e509 = ndc_4;
            let _e513 = any((abs(_e509.xy) > vec2<f32>(1f, 1f)));
            phi_3274_ = _e513;
            if !(_e513) {
                let _e516 = ndc_4[2u];
                phi_3274_ = (_e516 > 1f);
            }
            let _e519 = phi_3274_;
            if _e519 {
                break;
            }
            let _e520 = ndc_4;
            param_49 = _e520;
            let _e521 = historyUV_u0028_vf3_u003b((&param_49));
            let _e522 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e521, 0f);
            d_4 = _e522.x;
            let _e524 = d_4;
            let _e525 = (_e524 < 0.9999998f);
            phi_3295_ = _e525;
            if _e525 {
                let _e526 = d_4;
                let _e528 = ndc_4[2u];
                phi_3295_ = (_e526 < _e528);
            }
            let _e531 = phi_3295_;
            if _e531 {
                let _e534 = unnamed.reflectionMatrices[1i];
                let _e535 = ndc_4;
                let _e536 = _e535.xy;
                let _e537 = d_4;
                h_1 = (_e534 * vec4<f32>(_e536.x, _e536.y, _e537, 1f));
                let _e543 = unnamed_1.camera;
                let _e545 = q_4;
                let _e548 = unnamed_1.camera;
                let _e550 = h_1;
                let _e553 = h_1[3u];
                gap_2 = (distance(_e543.xyz, _e545) - distance(_e548.xyz, (_e550.xyz / vec3(_e553))));
                let _e558 = gap_2;
                let _e559 = thickness;
                let _e560 = t_2;
                let _e561 = last;
                if (_e558 < (_e559 + (_e560 - _e561))) {
                    let _e565 = t_2;
                    found = _e565;
                    break;
                }
            }
            let _e566 = t_2;
            last = _e566;
            continue;
        } else {
            break;
        }
        continuing {
            let _e567 = k_2;
            k_2 = (_e567 + 1i);
        }
    }
    let _e569 = found;
    if (_e569 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e571 = last;
    lo_3 = _e571;
    let _e572 = found;
    hi_3 = _e572;
    k_3 = 0i;
    loop {
        let _e573 = k_3;
        if (_e573 < 6i) {
            let _e575 = lo_3;
            let _e576 = hi_3;
            mid = (0.5f * (_e575 + _e576));
            let _e581 = unnamed.reflectionMatrices[0i];
            let _e582 = start_1;
            let _e583 = r_1;
            let _e584 = mid;
            let _e586 = (_e582 + (_e583 * _e584));
            clip_2 = (_e581 * vec4<f32>(_e586.x, _e586.y, _e586.z, 1f));
            let _e592 = clip_2;
            let _e595 = clip_2[3u];
            ndc_5 = (_e592.xyz / vec3(_e595));
            let _e598 = ndc_5;
            param_50 = _e598;
            let _e599 = historyUV_u0028_vf3_u003b((&param_50));
            let _e600 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e599, 0f);
            d_5 = _e600.x;
            let _e602 = d_5;
            let _e604 = ndc_5[2u];
            if (_e602 < _e604) {
                let _e606 = mid;
                hi_3 = _e606;
            } else {
                let _e607 = mid;
                lo_3 = _e607;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e608 = k_3;
            k_3 = (_e608 + 1i);
        }
    }
    let _e612 = unnamed.reflectionMatrices[0i];
    let _e613 = start_1;
    let _e614 = r_1;
    let _e615 = hi_3;
    let _e617 = (_e613 + (_e614 * _e615));
    clip_3 = (_e612 * vec4<f32>(_e617.x, _e617.y, _e617.z, 1f));
    let _e623 = clip_3;
    let _e626 = clip_3[3u];
    ndc_6 = (_e623.xyz / vec3(_e626));
    let _e629 = ndc_6;
    param_51 = _e629;
    let _e630 = historyUV_u0028_vf3_u003b((&param_51));
    uv_5 = _e630;
    let _e631 = uv_5;
    let _e632 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e631, 0f);
    d_6 = _e632.x;
    let _e634 = d_6;
    if (_e634 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e638 = unnamed.reflectionMatrices[1i];
    let _e639 = ndc_6;
    let _e640 = _e639.xy;
    let _e641 = d_6;
    h_2 = (_e638 * vec4<f32>(_e640.x, _e640.y, _e641, 1f));
    let _e646 = h_2;
    let _e649 = h_2[3u];
    hit_2 = (_e646.xyz / vec3(_e649));
    let _e654 = unnamed.reflectionMatrices[2i];
    let _e655 = hit_2;
    before = (_e654 * vec4<f32>(_e655.x, _e655.y, _e655.z, 1f));
    let _e662 = before[3u];
    if (_e662 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e664 = before;
    let _e667 = before[3u];
    previous_1 = (_e664.xyz / vec3(_e667));
    let _e670 = previous_1;
    if any((abs(_e670.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e675 = previous_1;
    param_52 = _e675;
    let _e676 = historyUV_u0028_vf3_u003b((&param_52));
    back = _e676;
    let _e677 = back;
    let _e678 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e677, 0f);
    pd = _e678.x;
    let _e680 = pd;
    if (_e680 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e684 = unnamed.reflectionMatrices[3i];
    let _e685 = previous_1;
    let _e686 = _e685.xy;
    let _e687 = pd;
    ph = (_e684 * vec4<f32>(_e686.x, _e686.y, _e687, 1f));
    let _e692 = thickness;
    let _e695 = unnamed_1.camera;
    let _e697 = hit_2;
    tolerance = max((0.5f * _e692), (0.02f * distance(_e695.xyz, _e697)));
    let _e701 = ph;
    let _e704 = ph[3u];
    let _e707 = hit_2;
    let _e709 = tolerance;
    if (distance((_e701.xyz / vec3(_e704)), _e707) > _e709) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e711 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e711));
    let _e714 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e714));
    let _e719 = back;
    let _e720 = size_2;
    let _e723 = limit_1;
    let _e725 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e719, (vec2(0.5f) / _e720), _e723), 0f);
    c_8 = _e725.xyz;
    let _e727 = (*roughness_2);
    let _e728 = (*roughness_2);
    let _e730 = hi_3;
    let _e733 = unnamed_1.camera;
    let _e735 = hit_2;
    spread = min((((_e727 * _e728) * _e730) / max(distance(_e733.xyz, _e735), 0.1f)), 0.05f);
    let _e740 = spread;
    let _e742 = size_2[1u];
    if ((_e740 * _e742) >= 1f) {
        let _e745 = spread;
        let _e747 = size_2[1u];
        let _e750 = size_2[0u];
        let _e752 = spread;
        o = vec2<f32>(((_e745 * _e747) / _e750), _e752);
        let _e754 = back;
        let _e755 = o;
        let _e757 = size_2;
        let _e760 = limit_1;
        let _e762 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e754 + _e755), (vec2(0.5f) / _e757), _e760), 0f);
        let _e764 = c_8;
        c_8 = (_e764 + _e762.xyz);
        let _e766 = back;
        let _e767 = o;
        let _e769 = size_2;
        let _e772 = limit_1;
        let _e774 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e766 - _e767), (vec2(0.5f) / _e769), _e772), 0f);
        let _e776 = c_8;
        c_8 = (_e776 + _e774.xyz);
        let _e778 = back;
        let _e780 = o[0u];
        let _e782 = o[1u];
        let _e786 = size_2;
        let _e789 = limit_1;
        let _e791 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e778 + vec2<f32>(_e780, -(_e782))), (vec2(0.5f) / _e786), _e789), 0f);
        let _e793 = c_8;
        c_8 = (_e793 + _e791.xyz);
        let _e795 = back;
        let _e797 = o[0u];
        let _e800 = o[1u];
        let _e803 = size_2;
        let _e806 = limit_1;
        let _e808 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e795 + vec2<f32>(-(_e797), _e800)), (vec2(0.5f) / _e803), _e806), 0f);
        let _e810 = c_8;
        c_8 = (_e810 + _e808.xyz);
        let _e812 = c_8;
        c_8 = (_e812 * 0.2f);
    }
    let _e815 = surfaceMode[1u];
    if (_e815 < 0.5f) {
        let _e817 = c_8;
        param_53 = _e817;
        let _e818 = srgbToLinear_u0028_vf3_u003b((&param_53));
        c_8 = _e818;
    }
    let _e821 = unnamed_1.sun[3u];
    let _e823 = c_8;
    c_8 = (_e823 / vec3(max(_e821, 0.000001f)));
    let _e826 = uv_5;
    let _e827 = uv_5;
    let _e831 = back;
    let _e832 = back;
    edge_2 = min(min(_e826, (vec2(1f) - _e827)), min(_e831, (vec2(1f) - _e832)));
    let _e838 = edge_2[0u];
    let _e840 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e838, _e840));
    let _e843 = hi_3;
    let _e844 = reach_2;
    let _e848 = confidence;
    confidence = (_e848 * (1f - smoothstep(0.75f, 1f, (_e843 / _e844))));
    let _e851 = history[0u];
    let _e854 = history[0u];
    let _e855 = (*roughness_2);
    let _e858 = confidence;
    confidence = (_e858 * (1f - smoothstep((0.7f * _e851), _e854, _e855)));
    let _e860 = r_1;
    let _e861 = (*v_3);
    let _e865 = confidence;
    confidence = (_e865 * (1f - smoothstep(0.55f, 0.9f, dot(_e860, _e861))));
    let _e867 = c_8;
    let _e868 = max(_e867, vec3<f32>(0f, 0f, 0f));
    let _e869 = confidence;
    let _e871 = settings[0u];
    return vec4<f32>(_e868.x, _e868.y, _e868.z, (_e869 * _e871));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: f32;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_5: vec4<f32>;
    var a004_: f32;
    var ab: vec2<f32>;
    var layers: f32;
    var grid_2: vec2<f32>;
    var pitch_3: f32;
    var r_2: vec3<f32>;
    var prefiltered: vec3<f32>;
    var irradianceOverPi: vec3<f32>;
    var rest: f32;
    var probes: i32;
    var i_5: i32;
    var w: f32;
    var param_57: i32;
    var param_58: vec3<f32>;
    var scale: f32;
    var param_59: i32;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: f32;
    var param_64: vec2<f32>;
    var param_65: f32;
    var param_66: f32;
    var param_67: vec2<f32>;
    var param_68: vec3<f32>;
    var param_69: f32;
    var param_70: vec2<f32>;
    var param_71: f32;
    var param_72: vec2<f32>;
    var param_73: vec3<f32>;
    var param_74: f32;
    var param_75: vec2<f32>;
    var param_76: f32;
    var param_77: f32;
    var param_78: vec2<f32>;
    var param_79: vec3<f32>;
    var param_80: f32;
    var param_81: vec2<f32>;
    var param_82: f32;
    var param_83: vec2<f32>;
    var lut: vec2<f32>;
    var param_84: vec2<f32>;
    var param_85: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_3: vec3<f32>;

    let _e428 = unnamed.localLights[0i][1u];
    intensity = _e428;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e429 = (*n_8);
    param_54 = _e429;
    let _e430 = (*v_4);
    param_55 = _e430;
    let _e431 = (*roughness_3);
    param_56 = _e431;
    let _e432 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_54), (&param_55), (&param_56));
    traced = _e432;
    let _e433 = screenOcclusion_u0028_();
    let _e434 = (*ao_1);
    (*ao_1) = (_e434 * _e433);
    let _e436 = intensity;
    if (_e436 < 0f) {
        let _e438 = (*base_2);
        let _e440 = (*metallic_1);
        ambient = ((_e438 * 0.12f) * (1f - _e440));
        let _e444 = traced[3u];
        if (_e444 > 0f) {
            let _e446 = (*n_8);
            let _e447 = (*v_4);
            nv = clamp(dot(_e446, _e447), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e450 = (*roughness_3);
            let _e451 = c0_;
            let _e453 = c1_;
            q_5 = ((_e451 * _e450) + _e453);
            let _e456 = q_5[0u];
            let _e458 = q_5[0u];
            let _e460 = nv;
            let _e465 = q_5[0u];
            let _e468 = q_5[1u];
            a004_ = ((min((_e456 * _e458), exp2((-9.28f * _e460))) * _e465) + _e468);
            let _e470 = a004_;
            let _e472 = q_5;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e470) + _e472.zw);
            let _e475 = traced;
            let _e478 = traced[3u];
            let _e480 = (*base_2);
            let _e481 = (*metallic_1);
            let _e485 = ab[0u];
            let _e488 = ab[1u];
            let _e492 = (*ao_1);
            (*reflection_1) = (((_e475.xyz * _e478) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e480, vec3(_e481)) * _e485) + vec3(_e488))) * _e492);
        }
        let _e494 = ambient;
        let _e495 = (*ao_1);
        let _e497 = (*reflection_1);
        return ((_e494 * _e495) + _e497);
    }
    let _e502 = unnamed.reflectionData[2i][1u];
    layers = max(_e502, 1f);
    let _e504 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e504));
    let _e507 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e507).x) / 6f);
    let _e512 = (*v_4);
    let _e514 = (*n_8);
    r_2 = reflect(-(_e512), _e514);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e519 = unnamed.reflectionData[2i][0u];
    probes = i32(_e519);
    if NO_PROBES {
        probes = 0i;
    }
    i_5 = 0i;
    loop {
        let _e521 = i_5;
        if (_e521 < 4i) {
            let _e523 = i_5;
            let _e524 = probes;
            let _e526 = rest;
            if ((_e523 >= _e524) || (_e526 <= 0f)) {
                break;
            }
            let _e529 = i_5;
            param_57 = _e529;
            let _e530 = world_1;
            param_58 = _e530;
            let _e531 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e532 = rest;
            w = min(_e531, _e532);
            let _e534 = w;
            if (_e534 <= 0f) {
                continue;
            }
            let _e536 = w;
            let _e537 = i_5;
            let _e543 = unnamed.reflectionData[(5i + (2i * _e537))][3u];
            scale = (_e536 * _e543);
            let _e545 = scale;
            let _e546 = i_5;
            param_59 = _e546;
            let _e547 = world_1;
            param_60 = _e547;
            let _e548 = r_2;
            param_61 = _e548;
            let _e549 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e549;
            let _e550 = pitch_3;
            param_63 = _e550;
            let _e551 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e552 = i_5;
            param_64 = _e551;
            param_65 = f32((_e552 + 1i));
            let _e555 = (*roughness_3);
            param_66 = _e555;
            let _e556 = grid_2;
            param_67 = _e556;
            let _e557 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e559 = prefiltered;
            prefiltered = (_e559 + (_e557 * _e545));
            let _e561 = scale;
            let _e562 = (*n_8);
            param_68 = _e562;
            let _e563 = pitch_3;
            param_69 = _e563;
            let _e564 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e565 = i_5;
            param_70 = _e564;
            param_71 = f32((_e565 + 1i));
            let _e568 = grid_2;
            param_72 = _e568;
            let _e569 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e571 = irradianceOverPi;
            irradianceOverPi = (_e571 + (_e569 * _e561));
            let _e573 = w;
            let _e574 = rest;
            rest = (_e574 - _e573);
            continue;
        } else {
            break;
        }
        continuing {
            let _e576 = i_5;
            i_5 = (_e576 + 1i);
        }
    }
    let _e578 = rest;
    if (_e578 > 0f) {
        let _e580 = rest;
        let _e581 = intensity;
        let _e583 = r_2;
        param_73 = _e583;
        let _e584 = pitch_3;
        param_74 = _e584;
        let _e585 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e585;
        param_76 = 0f;
        let _e586 = (*roughness_3);
        param_77 = _e586;
        let _e587 = grid_2;
        param_78 = _e587;
        let _e588 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e590 = prefiltered;
        prefiltered = (_e590 + (_e588 * (_e580 * _e581)));
        let _e592 = rest;
        let _e593 = intensity;
        let _e595 = (*n_8);
        param_79 = _e595;
        let _e596 = pitch_3;
        param_80 = _e596;
        let _e597 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e597;
        param_82 = 0f;
        let _e598 = grid_2;
        param_83 = _e598;
        let _e599 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e601 = irradianceOverPi;
        irradianceOverPi = (_e601 + (_e599 * (_e592 * _e593)));
    }
    let _e603 = prefiltered;
    let _e604 = traced;
    let _e607 = traced[3u];
    prefiltered = mix(_e603, _e604.xyz, vec3(_e607));
    let _e610 = (*n_8);
    let _e611 = (*v_4);
    let _e614 = (*roughness_3);
    param_84 = vec2<f32>(clamp(dot(_e610, _e611), 0f, 1f), _e614);
    let _e616 = pitch_3;
    param_85 = _e616;
    let _e617 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e617;
    let _e618 = lut;
    let _e620 = grid_2;
    let _e622 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e618 + vec2<f32>(0f, 7f)) / _e620), 0f);
    ab_1 = _e622.xy;
    let _e624 = (*base_2);
    let _e625 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e624, vec3(_e625));
    let _e628 = f0_;
    let _e630 = ab_1[0u];
    let _e633 = ab_1[1u];
    f_3 = ((_e628 * _e630) + vec3(_e633));
    let _e636 = (*ao_1);
    let _e637 = prefiltered;
    let _e639 = f_3;
    (*reflection_1) = ((_e637 * _e636) * _e639);
    let _e641 = (*reflection_1);
    let _e642 = (*ao_1);
    let _e643 = irradianceOverPi;
    let _e645 = (*base_2);
    let _e647 = (*metallic_1);
    let _e650 = f_3;
    return (_e641 + ((((_e643 * _e642) * _e645) * (1f - _e647)) * (vec3(1f) - _e650)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_5: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_11: vec3<f32>;

    let _e366 = (*v_5);
    let _e367 = (*v_5);
    length2_ = dot(_e366, _e367);
    let _e369 = length2_;
    if (_e369 > 0.00000000000000000001f) {
        let _e371 = (*v_5);
        let _e372 = length2_;
        local_11 = (_e371 * inverseSqrt(_e372));
    } else {
        let _e375 = (*fallback);
        local_11 = _e375;
    }
    let _e376 = local_11;
    return _e376;
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_12: i32;
    var param_88: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_11: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_1: vec2<f32>;
    var first: vec2<f32>;
    var origin: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_4: vec2<f32>;
    var z_2: f32;
    var a_3: f32;
    var b_2: f32;
    var c_9: f32;
    var d_7: f32;
    var phi_2254_: bool;
    var phi_2265_: bool;

    let _e393 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e393));
    let _e396 = size_3;
    tile = (_e396 / vec2<f32>(6f, 4f));
    let _e398 = (*distanceToLight);
    let _e401 = tile[0u];
    footprint = ((2f * _e398) / _e401);
    let _e403 = (*spot);
    if _e403 {
        let _e404 = (*outerCos);
        let _e405 = (*outerCos);
        let _e410 = (*outerCos);
        let _e414 = footprint;
        footprint = (_e414 * min(1f, (sqrt(max(0f, (1f - (_e404 * _e405)))) / max(0.001f, _e410))));
    }
    let _e416 = surfaceNormal_1;
    param_86 = _e416;
    param_87 = vec3<f32>(0f, 1f, 0f);
    let _e417 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
    normal = _e417;
    let _e418 = normal;
    let _e419 = (*l_3);
    nl = dot(_e418, _e419);
    let _e421 = nl;
    if (_e421 < 0f) {
        let _e423 = normal;
        normal = -(_e423);
    }
    let _e425 = world_1;
    let _e426 = footprint;
    let _e427 = normal;
    let _e428 = nl;
    let _e429 = nl;
    let _e435 = (*l_3);
    receiver = (_e425 + (((_e427 * sqrt(max(0f, (1f - (_e428 * _e429))))) + (_e435 * 0.125f)) * _e426));
    let _e440 = (*spot);
    if _e440 {
        local_12 = 0i;
    } else {
        let _e441 = receiver;
        let _e442 = (*position);
        param_88 = (_e441 - _e442);
        let _e444 = pointFace_u0028_vf3_u003b((&param_88));
        local_12 = _e444;
    }
    let _e445 = local_12;
    face_3 = _e445;
    let _e446 = (*slot);
    let _e448 = face_3;
    let _e452 = unnamed.localMatrices[((6i * _e446) + _e448)];
    let _e453 = receiver;
    clip_4 = (_e452 * vec4<f32>(_e453.x, _e453.y, _e453.z, 1f));
    let _e460 = clip_4[3u];
    if (_e460 <= 0f) {
        return 1f;
    }
    let _e462 = clip_4;
    let _e465 = clip_4[3u];
    p_11 = (_e462.xyz / vec3(_e465));
    let _e469 = p_11[2u];
    let _e470 = (_e469 < 0f);
    phi_2254_ = _e470;
    if !(_e470) {
        let _e473 = p_11[2u];
        phi_2254_ = (_e473 > 1f);
    }
    let _e476 = phi_2254_;
    phi_2265_ = _e476;
    if !(_e476) {
        let _e478 = p_11;
        phi_2265_ = any((abs(_e478.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e484 = phi_2265_;
    if _e484 {
        return 1f;
    }
    let _e485 = p_11;
    uv_6 = ((_e485.xy * 0.5f) + vec2(0.5f));
    let _e491 = uv_6[1u];
    uv_6[1u] = (1f - _e491);
    let _e494 = uv_6;
    let _e495 = tile;
    texel_1 = ((_e494 * _e495) - vec2(0.5f));
    let _e499 = texel_1;
    first = (floor(_e499) + vec2(0.5f));
    let _e503 = tile;
    let _e504 = face_3;
    let _e506 = (*slot);
    origin = (_e503 * vec2<f32>(f32(_e504), f32(_e506)));
    let _e510 = origin;
    let _e511 = first;
    let _e512 = tile;
    let _e517 = size_3;
    lo_4 = ((_e510 + clamp(_e511, vec2<f32>(0.5f, 0.5f), (_e512 - vec2(0.5f)))) / _e517);
    let _e519 = origin;
    let _e520 = first;
    let _e523 = tile;
    let _e528 = size_3;
    hi_4 = ((_e519 + clamp((_e520 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e523 - vec2(0.5f)))) / _e528);
    let _e530 = texel_1;
    f_4 = fract(_e530);
    let _e533 = p_11[2u];
    z_2 = (_e533 - 0.0000005f);
    let _e535 = z_2;
    let _e536 = lo_4;
    let _e537 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e536, 0f);
    a_3 = step(_e535, _e537.x);
    let _e540 = z_2;
    let _e542 = hi_4[0u];
    let _e544 = lo_4[1u];
    let _e546 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e542, _e544), 0f);
    b_2 = step(_e540, _e546.x);
    let _e549 = z_2;
    let _e551 = lo_4[0u];
    let _e553 = hi_4[1u];
    let _e555 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e551, _e553), 0f);
    c_9 = step(_e549, _e555.x);
    let _e558 = z_2;
    let _e559 = hi_4;
    let _e560 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e559, 0f);
    d_7 = step(_e558, _e560.x);
    let _e563 = a_3;
    let _e564 = b_2;
    let _e566 = f_4[0u];
    let _e568 = c_9;
    let _e569 = d_7;
    let _e571 = f_4[0u];
    let _e574 = f_4[1u];
    return mix(mix(_e563, _e564, _e566), mix(_e568, _e569, _e571), _e574);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e363 = (*index);
    let _e365 = (*index);
    let _e369 = textureLoad(localLightDataTexture, vec2<i32>((_e363 & 255i), (_e365 >> u32(8i))), 0i);
    return _e369;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_5: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_13: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e385 = (*v_6);
    let _e386 = (*l_4);
    param_89 = (_e385 + _e386);
    let _e388 = (*n_9);
    param_90 = _e388;
    let _e389 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    h_3 = _e389;
    let _e390 = (*n_9);
    let _e391 = (*l_4);
    nl_1 = clamp(dot(_e390, _e391), 0f, 1f);
    let _e394 = (*n_9);
    let _e395 = (*v_6);
    nv_1 = clamp(dot(_e394, _e395), 0f, 1f);
    let _e398 = (*n_9);
    let _e399 = h_3;
    nh = clamp(dot(_e398, _e399), 0f, 1f);
    let _e402 = (*v_6);
    let _e403 = h_3;
    vh = clamp(dot(_e402, _e403), 0f, 1f);
    let _e406 = (*roughness_4);
    let _e407 = (*roughness_4);
    alpha = (_e406 * _e407);
    let _e409 = alpha;
    let _e410 = alpha;
    a2_ = (_e409 * _e410);
    let _e412 = nh;
    let _e413 = nh;
    let _e416 = a2_;
    let _e417 = nh;
    let _e419 = nh;
    f_5 = ((1f - (_e412 * _e413)) + ((_e416 * _e417) * _e419));
    let _e422 = a2_;
    let _e423 = f_5;
    let _e425 = f_5;
    distribution = (_e422 / ((3.1415927f * _e423) * _e425));
    let _e428 = nl_1;
    let _e429 = nv_1;
    let _e430 = nv_1;
    let _e432 = a2_;
    let _e435 = a2_;
    let _e439 = nv_1;
    let _e440 = nl_1;
    let _e441 = nl_1;
    let _e443 = a2_;
    let _e446 = a2_;
    smith = ((_e428 * sqrt((((_e429 * _e430) * (1f - _e432)) + _e435))) + (_e439 * sqrt((((_e440 * _e441) * (1f - _e443)) + _e446))));
    let _e451 = smith;
    if (_e451 > 0f) {
        let _e453 = distribution;
        let _e454 = smith;
        local_13 = (_e453 * (0.5f / _e454));
    } else {
        local_13 = 0f;
    }
    let _e457 = local_13;
    specular = _e457;
    let _e458 = vh;
    schlick = pow((1f - _e458), 5f);
    let _e461 = (*base_3);
    let _e464 = specular;
    let _e466 = schlick;
    dielectric = mix((_e461 / vec3(3.1415927f)), vec3(_e464), vec3((0.04f + (0.96f * _e466))));
    let _e471 = (*base_3);
    let _e472 = schlick;
    let _e475 = specular;
    metal = (mix(_e471, vec3<f32>(1f, 1f, 1f), vec3(_e472)) * _e475);
    let _e477 = nl_1;
    let _e479 = dielectric;
    let _e480 = metal;
    let _e481 = (*metallic_2);
    return (mix(_e479, _e480, vec3(_e481)) * (3.1415927f * _e477));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_12: vec2<f32>;
    var cell: vec2<f32>;
    var seed: f32;
    var param_91: vec2<f32>;
    var center_1: vec2<f32>;
    var param_92: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_14: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e378 = layer_4;
        if (_e378 < 2i) {
            let _e380 = (*xz_1);
            let _e382 = layer_4;
            let _e385 = layer_4;
            p_12 = ((_e380 * 3.1f) + vec2<f32>((f32(_e382) * 17.3f), (f32(_e385) * 7.9f)));
            let _e390 = p_12;
            cell = floor(_e390);
            let _e392 = cell;
            let _e393 = layer_4;
            param_91 = (_e392 + vec2((f32(_e393) * 31f)));
            let _e398 = hash21_u0028_vf2_u003b((&param_91));
            seed = _e398;
            let _e399 = cell;
            let _e402 = seed;
            let _e403 = cell;
            param_92 = (_e403 + vec2(5.7f));
            let _e406 = hash21_u0028_vf2_u003b((&param_92));
            center_1 = ((_e399 + vec2(0.25f)) + (vec2<f32>(_e402, _e406) * 0.5f));
            let _e410 = (*time_2);
            let _e412 = seed;
            age = fract(((_e410 * 1.1f) + (_e412 * 7.3f)));
            let _e416 = p_12;
            let _e417 = center_1;
            d_8 = (_e416 - _e417);
            let _e419 = d_8;
            r_3 = length(_e419);
            let _e421 = r_3;
            let _e422 = age;
            ring = (_e421 - (_e422 * 0.45f));
            let _e425 = ring;
            let _e428 = ring;
            let _e430 = ring;
            let _e435 = age;
            wave = ((sin((_e425 * 42f)) * exp(((-(_e428) * _e430) * 160f))) * (1f - _e435));
            let _e438 = r_3;
            if (_e438 > 0.0001f) {
                let _e440 = d_8;
                let _e441 = r_3;
                let _e444 = wave;
                local_14 = ((_e440 / vec2(_e441)) * _e444);
            } else {
                local_14 = vec2<f32>(0f, 0f);
            }
            let _e446 = local_14;
            let _e447 = slope_1;
            slope_1 = (_e447 + _e446);
            continue;
        } else {
            break;
        }
        continuing {
            let _e449 = layer_4;
            layer_4 = (_e449 + 1i);
        }
    }
    let _e451 = slope_1;
    return (_e451 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_93: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_94: vec2<f32>;
    var param_95: vec2<f32>;
    var param_96: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_15: vec2<f32>;
    var param_97: vec2<f32>;
    var param_98: f32;
    var lying: f32;
    var param_99: vec2<f32>;

    let _e388 = world_1;
    param_93 = _e388;
    let _e389 = shelterCover_u0028_vf3_u003b((&param_93));
    cover_2 = _e389;
    let _e393 = unnamed.weatherData[0i][0u];
    let _e397 = unnamed.weatherData[1i][0u];
    let _e398 = cover_2;
    wet = mix(_e393, _e397, _e398);
    let _e403 = unnamed.weatherData[0i][2u];
    let _e407 = unnamed.weatherData[1i][1u];
    let _e408 = cover_2;
    snow = mix(_e403, _e407, _e408);
    let _e413 = unnamed.weatherData[0i][1u];
    let _e414 = cover_2;
    puddles = (_e413 * (1f - _e414));
    let _e420 = unnamed.weatherData[0i][3u];
    let _e421 = cover_2;
    rain = (_e420 * (1f - _e421));
    let _e425 = (*geometric)[1u];
    up_1 = clamp(_e425, 0f, 1f);
    let _e427 = world_1;
    let _e432 = unnamed.weatherData[2i][3u];
    xz_2 = (_e427.xz / vec2(max(_e432, 0.001f)));
    let _e436 = xz_2;
    param_94 = _e436;
    let _e437 = noise2_u0028_vf2_u003b((&param_94));
    let _e439 = xz_2;
    param_95 = ((_e439 * 2.7f) + vec2(3.1f));
    let _e443 = noise2_u0028_vf2_u003b((&param_95));
    let _e446 = xz_2;
    param_96 = ((_e446 * 7.3f) + vec2(1.7f));
    let _e450 = noise2_u0028_vf2_u003b((&param_96));
    pattern = (((0.62f * _e437) + (0.26f * _e443)) + (0.12f * _e450));
    let _e453 = wet;
    if (_e453 > 0f) {
        let _e455 = wet;
        let _e456 = up_1;
        let _e460 = pattern;
        w_1 = ((_e455 * (0.45f + (0.55f * _e456))) * (0.85f + (0.3f * _e460)));
        let _e464 = w_1;
        w_1 = clamp(_e464, 0f, 1f);
        let _e466 = w_1;
        let _e468 = (*metallic_3);
        let _e472 = (*base_4);
        (*base_4) = (_e472 * (1f - ((0.5f * _e466) * (1f - _e468))));
        let _e474 = (*roughness_5);
        let _e475 = (*roughness_5);
        let _e477 = w_1;
        (*roughness_5) = mix(_e474, min(_e475, 0.12f), _e477);
    }
    let _e479 = puddles;
    let _e481 = up_1;
    if ((_e479 > 0f) && (_e481 > 0.9f)) {
        let _e484 = puddles;
        let _e487 = puddles;
        let _e490 = pattern;
        let _e493 = up_1;
        water = (smoothstep(((1f - _e484) - 0.04f), ((1f - _e487) + 0.04f), (1f - _e490)) * smoothstep(0.9f, 0.97f, _e493));
        let _e496 = water;
        let _e498 = (*metallic_3);
        let _e502 = (*base_4);
        (*base_4) = (_e502 * (1f - ((0.35f * _e496) * (1f - _e498))));
        let _e504 = (*metallic_3);
        let _e505 = water;
        (*metallic_3) = mix(_e504, 0f, _e505);
        let _e507 = (*roughness_5);
        let _e508 = water;
        (*roughness_5) = mix(_e507, 0.02f, _e508);
        let _e510 = (*ao_2);
        let _e511 = water;
        (*ao_2) = mix(_e510, 1f, _e511);
        let _e513 = rain;
        if (_e513 > 0f) {
            let _e515 = rain;
            let _e516 = world_1;
            param_97 = _e516.xz;
            let _e520 = unnamed_1.camera[3u];
            param_98 = _e520;
            let _e521 = ripples_u0028_vf2_u003b_f1_u003b((&param_97), (&param_98));
            local_15 = (_e521 * _e515);
        } else {
            local_15 = vec2<f32>(0f, 0f);
        }
        let _e523 = local_15;
        slope_2 = _e523;
        let _e524 = (*n_10);
        let _e526 = slope_2[0u];
        let _e529 = slope_2[1u];
        let _e533 = water;
        (*n_10) = normalize(mix(_e524, normalize(vec3<f32>(-(_e526), 1f, -(_e529))), vec3(_e533)));
    }
    let _e537 = snow;
    if (_e537 > 0f) {
        let _e539 = up_1;
        let _e541 = snow;
        let _e544 = snow;
        let _e547 = pattern;
        let _e550 = world_1;
        param_99 = (_e550.xz * 9.1f);
        let _e553 = noise2_u0028_vf2_u003b((&param_99));
        lying = (smoothstep(0.35f, 0.8f, _e539) * smoothstep(((1f - _e541) - 0.1f), ((1f - _e544) + 0.1f), ((1f - (0.5f * _e547)) - (0.5f * _e553))));
        let _e558 = (*base_4);
        let _e559 = lying;
        (*base_4) = mix(_e558, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e559));
        let _e562 = (*metallic_3);
        let _e563 = lying;
        (*metallic_3) = mix(_e562, 0f, _e563);
        let _e565 = (*roughness_5);
        let _e566 = lying;
        (*roughness_5) = mix(_e565, 0.7f, _e566);
        let _e568 = (*ao_2);
        let _e569 = lying;
        (*ao_2) = mix(_e568, 1f, _e569);
        let _e571 = (*n_10);
        let _e572 = (*geometric);
        let _e573 = lying;
        (*n_10) = normalize(mix(_e571, _e572, vec3(_e573)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_16: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;

    let _e377 = world_1;
    let _e378 = dpdx(_e377);
    dx = _e378;
    let _e379 = world_1;
    let _e380 = dpdy(_e379);
    dy = _e380;
    let _e381 = coord_1;
    let _e382 = dpdx(_e381);
    uvX = _e382;
    let _e383 = coord_1;
    let _e384 = dpdy(_e383);
    uvY = _e384;
    let _e386 = uvX[0u];
    let _e388 = uvY[1u];
    let _e391 = uvX[1u];
    let _e393 = uvY[0u];
    det_1 = ((_e386 * _e388) - (_e391 * _e393));
    let _e396 = det_1;
    let _e397 = det_1;
    let _e399 = uvX;
    let _e400 = uvX;
    let _e403 = uvY;
    let _e404 = uvY;
    if ((_e396 * _e397) <= ((0.0000000001f * dot(_e399, _e400)) * dot(_e403, _e404))) {
        let _e408 = (*n_11);
        return _e408;
    }
    let _e409 = dx;
    let _e411 = uvY[1u];
    let _e413 = dy;
    let _e415 = uvX[1u];
    let _e418 = det_1;
    du = (((_e409 * _e411) - (_e413 * _e415)) * sign(_e418));
    let _e421 = dy;
    let _e423 = uvX[0u];
    let _e425 = dx;
    let _e427 = uvY[0u];
    let _e430 = det_1;
    dv = (((_e421 * _e423) - (_e425 * _e427)) * sign(_e430));
    let _e433 = du;
    let _e434 = (*n_11);
    let _e435 = (*n_11);
    let _e436 = du;
    tangent = (_e433 - (_e434 * dot(_e435, _e436)));
    let _e440 = tangent;
    let _e441 = tangent;
    let _e443 = du;
    let _e444 = du;
    if (dot(_e440, _e441) <= (0.0000000001f * dot(_e443, _e444))) {
        let _e448 = (*n_11);
        return _e448;
    }
    let _e449 = tangent;
    tangent = normalize(_e449);
    let _e451 = (*n_11);
    let _e452 = tangent;
    bitangent = cross(_e451, _e452);
    let _e454 = bitangent;
    let _e455 = dv;
    handedness = dot(_e454, _e455);
    let _e457 = handedness;
    let _e458 = handedness;
    let _e460 = dv;
    let _e461 = dv;
    if ((_e457 * _e458) <= (0.0000000001f * dot(_e460, _e461))) {
        let _e465 = (*n_11);
        return _e465;
    }
    let _e466 = (*sampleRGB);
    local_16 = ((_e466 * 2f) - vec3(1f));
    let _e472 = unnamed_1.emissionNormal[3u];
    let _e473 = local_16;
    let _e475 = (_e473.xy * _e472);
    local_16[0u] = _e475.x;
    local_16[1u] = _e475.y;
    let _e480 = tangent;
    let _e482 = local_16[0u];
    let _e484 = bitangent;
    let _e485 = handedness;
    let _e489 = local_16[1u];
    let _e492 = (*n_11);
    let _e494 = local_16[2u];
    param_100 = (((_e480 * _e482) + ((_e484 * sign(_e485)) * _e489)) + (_e492 * _e494));
    let _e497 = (*n_11);
    param_101 = _e497;
    let _e498 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    return _e498;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_12: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var tile_1: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_7: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var l_5: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var shadow_1: f32;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var direct_1: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: f32;
    var param_127: f32;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var first_1: i32;
    var count_3: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_2: vec2<i32>;
    var range: f32;
    var slice: i32;
    var local_17: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_131: i32;
    var entry: vec2<f32>;
    var local_18: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_6: i32;
    var param_132: i32;
    var offset_1: i32;
    var source: vec4<f32>;
    var param_133: i32;
    var intensity_1: vec4<f32>;
    var param_134: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_135: i32;
    var settings_1: vec4<f32>;
    var param_136: i32;
    var angle: f32;
    var param_137: i32;
    var param_138: bool;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: f32;
    var param_142: f32;
    var param_143: vec3<f32>;
    var param_144: f32;
    var param_145: f32;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: f32;
    var param_151: f32;
    var param_152: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: f32;
    var param_158: f32;
    var param_159: vec3<f32>;
    var view_1: i32;
    var param_160: i32;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var radiance: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var phi_4336_: bool;

    let _e487 = unnamed_1.baseFactor;
    let _e488 = albedo_1;
    base_5 = (_e487 * _e488);
    let _e491 = unnamed_1.emissionNormal;
    emission = _e491.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e493 = surfaceNormal_1;
    param_102 = _e493;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e494 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    n_12 = _e494;
    let _e495 = world_1;
    let _e496 = dpdx(_e495);
    dpdx_3 = _e496;
    let _e497 = world_1;
    let _e498 = dpdy(_e497);
    dpdy_3 = _e498;
    let _e500 = metalRoughOcclusion[3u];
    if (_e500 > 0.5f) {
        let _e502 = mapRegion;
        tile_1 = (_e502.zw * 0.5f);
        let _e505 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e505)));
        let _e510 = mapRegion;
        let _e512 = coord_1;
        let _e513 = tile_1;
        let _e515 = edge_3;
        let _e516 = edge_3;
        let _e517 = tile_1;
        let _e518 = edge_3;
        uv_7 = (_e510.xy + clamp((_e512 * _e513), _e515, max(_e516, (_e517 - _e518))));
        let _e523 = uv_7;
        let _e524 = textureSample(atlasTexture, atlasSampler, _e523);
        colorMap = _e524;
        let _e525 = colorMap;
        param_104 = _e525.xyz;
        let _e527 = srgbToLinear_u0028_vf3_u003b((&param_104));
        let _e529 = colorMap[3u];
        let _e534 = base_5;
        base_5 = (_e534 * vec4<f32>(_e527.x, _e527.y, _e527.z, _e529));
        let _e536 = uv_7;
        let _e538 = tile_1[0u];
        let _e541 = textureSample(atlasTexture, atlasSampler, (_e536 + vec2<f32>(_e538, 0f)));
        let _e542 = n_12;
        param_105 = _e542;
        param_106 = _e541.xyz;
        let _e544 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        n_12 = _e544;
        let _e545 = uv_7;
        let _e547 = tile_1[1u];
        let _e550 = textureSample(atlasTexture, atlasSampler, (_e545 + vec2<f32>(0f, _e547)));
        orm = _e550.xyz;
        let _e552 = uv_7;
        let _e553 = tile_1;
        let _e555 = textureSample(atlasTexture, atlasSampler, (_e552 + _e553));
        param_107 = _e555.xyz;
        let _e557 = srgbToLinear_u0028_vf3_u003b((&param_107));
        let _e558 = emission;
        emission = (_e558 * _e557);
    }
    let _e561 = metalRoughOcclusion[0u];
    let _e563 = orm[2u];
    metallic_4 = clamp((_e561 * _e563), 0f, 1f);
    let _e567 = metalRoughOcclusion[1u];
    let _e569 = orm[1u];
    roughness_6 = clamp((_e567 * _e569), 0.045f, 1f);
    let _e573 = orm[0u];
    let _e575 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e573, _e575);
    let _e580 = unnamed.weatherData[1i][3u];
    let _e581 = (_e580 > 0f);
    phi_4336_ = _e581;
    if !(_e581) {
        let _e585 = unnamed.weatherData[0i];
        let _e588 = unnamed.weatherData[0i];
        let _e593 = unnamed.weatherData[1i][0u];
        let _e598 = unnamed.weatherData[1i][1u];
        phi_4336_ = (((dot(_e585, _e588) + _e593) + _e598) > 0f);
    }
    let _e602 = phi_4336_;
    weather = _e602;
    if NO_WEATHER {
        weather = false;
    }
    let _e603 = weather;
    if _e603 {
        let _e604 = base_5;
        b_3 = _e604.xyz;
        let _e606 = surfaceNormal_1;
        param_108 = _e606;
        param_109 = vec3<f32>(0f, 1f, 0f);
        let _e607 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
        let _e608 = b_3;
        param_110 = _e608;
        let _e609 = metallic_4;
        param_111 = _e609;
        let _e610 = roughness_6;
        param_112 = _e610;
        let _e611 = ao_3;
        param_113 = _e611;
        let _e612 = n_12;
        param_114 = _e612;
        param_115 = _e607;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
        let _e613 = param_110;
        b_3 = _e613;
        let _e614 = param_111;
        metallic_4 = _e614;
        let _e615 = param_112;
        roughness_6 = _e615;
        let _e616 = param_113;
        ao_3 = _e616;
        let _e617 = param_114;
        n_12 = _e617;
        let _e618 = b_3;
        base_5[0u] = _e618.x;
        base_5[1u] = _e618.y;
        base_5[2u] = _e618.z;
    }
    let _e625 = base_5;
    shadedBase = _e625.xyz;
    let _e628 = unnamed_1.camera;
    let _e630 = world_1;
    param_116 = (_e628.xyz - _e630);
    let _e632 = n_12;
    param_117 = _e632;
    let _e633 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    v_7 = _e633;
    let _e635 = unnamed_1.sun;
    param_118 = _e635.xyz;
    param_119 = vec3<f32>(0f, 0f, 0f);
    let _e637 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
    l_5 = _e637;
    let _e638 = surfaceNormal_1;
    param_120 = _e638;
    let _e639 = n_12;
    param_121 = _e639;
    let _e640 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_120), (&param_121));
    param_122 = _e640;
    let _e641 = dpdx_3;
    param_123 = _e641;
    let _e642 = dpdy_3;
    param_124 = _e642;
    let _e643 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_122), (&param_123), (&param_124));
    shadow_1 = _e643;
    let _e644 = shadedBase;
    param_125 = _e644;
    let _e645 = metallic_4;
    param_126 = _e645;
    let _e646 = roughness_6;
    param_127 = _e646;
    let _e647 = n_12;
    param_128 = _e647;
    let _e648 = v_7;
    param_129 = _e648;
    let _e649 = l_5;
    param_130 = _e649;
    let _e650 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128), (&param_129), (&param_130));
    let _e651 = shadow_1;
    direct_1 = (_e650 * _e651);
    first_1 = 0i;
    count_3 = 0i;
    let _e656 = unnamed.localLights[0i][0u];
    clustered = (_e656 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e658 = clustered;
    if _e658 {
        let _e661 = unnamed.localLights[1i];
        grid_3 = _e661;
        let _e664 = unnamed.localLights[2i];
        slices = _e664;
        let _e665 = screenPosition;
        let _e668 = screenPosition[2u];
        ndc_7 = (_e665.xy / vec2(_e668));
        let _e671 = ndc_7;
        let _e675 = grid_3;
        let _e679 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e671 * 0.5f) + vec2(0.5f)) * _e675.xy)), vec2<f32>(0f, 0f), (_e679.xy - vec2(1f))));
        let _e685 = world_1;
        let _e687 = unnamed_1.camera;
        range = length((_e685 - _e687.xyz));
        let _e691 = range;
        let _e693 = slices[0u];
        if (_e691 <= _e693) {
            local_17 = 0i;
        } else {
            let _e695 = range;
            let _e697 = slices[0u];
            let _e701 = slices[1u];
            local_17 = i32(floor((log((_e695 / _e697)) * _e701)));
        }
        let _e705 = local_17;
        slice = _e705;
        let _e706 = slice;
        let _e708 = grid_3[2u];
        if (_e706 < i32(_e708)) {
            let _e711 = slice;
            let _e713 = grid_3[1u];
            let _e717 = tile_2[1u];
            let _e720 = grid_3[0u];
            let _e724 = tile_2[0u];
            cluster = ((((_e711 * i32(_e713)) + _e717) * i32(_e720)) + _e724);
            let _e727 = grid_3[3u];
            let _e729 = cluster;
            param_131 = (i32(_e727) + (_e729 / 2i));
            let _e732 = lightTexel_u0028_i1_u003b((&param_131));
            ranges = _e732;
            let _e733 = cluster;
            if ((_e733 & 1i) == 0i) {
                let _e736 = ranges;
                local_18 = _e736.xy;
            } else {
                let _e738 = ranges;
                local_18 = _e738.zw;
            }
            let _e740 = local_18;
            entry = _e740;
            let _e742 = entry[0u];
            first_1 = i32(_e742);
            let _e745 = entry[1u];
            count_3 = i32(_e745);
        }
    }
    k_4 = 0i;
    loop {
        let _e747 = k_4;
        let _e748 = count_3;
        if (_e747 < _e748) {
            let _e750 = first_1;
            let _e751 = k_4;
            item = (_e750 + _e751);
            let _e756 = unnamed.localLights[2i][2u];
            let _e758 = item;
            param_132 = (i32(_e756) + (_e758 / 4i));
            let _e761 = lightTexel_u0028_i1_u003b((&param_132));
            let _e762 = item;
            let _e763 = (_e762 & 3i);
            i_6 = i32(select(select(select(_e761[0i], _e761[1i], (1i == _e763)), _e761[2i], (2i == _e763)), _e761[3i], (3i == _e763)));
            let _e779 = i_6;
            offset_1 = (4i * _e779);
            let _e781 = offset_1;
            param_133 = _e781;
            let _e782 = lightTexel_u0028_i1_u003b((&param_133));
            source = _e782;
            let _e783 = offset_1;
            param_134 = (_e783 + 1i);
            let _e785 = lightTexel_u0028_i1_u003b((&param_134));
            intensity_1 = _e785;
            let _e786 = intensity_1;
            if !(any((_e786.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e791 = source;
            let _e793 = world_1;
            delta = (_e791.xyz - _e793);
            let _e795 = delta;
            let _e796 = delta;
            d2_ = dot(_e795, _e796);
            let _e799 = source[3u];
            let _e801 = source[3u];
            r2_ = (_e799 * _e801);
            let _e803 = d2_;
            let _e805 = d2_;
            let _e806 = r2_;
            if ((_e803 <= 0.00000000000000000001f) || (_e805 >= _e806)) {
                continue;
            }
            let _e809 = delta;
            let _e810 = d2_;
            toward = (_e809 * inverseSqrt(_e810));
            let _e813 = n_12;
            let _e814 = toward;
            if (dot(_e813, _e814) <= 0f) {
                continue;
            }
            let _e817 = d2_;
            let _e818 = r2_;
            ratio = (_e817 / _e818);
            let _e820 = ratio;
            let _e821 = ratio;
            cutoff = max(0f, (1f - (_e820 * _e821)));
            let _e825 = cutoff;
            let _e826 = cutoff;
            let _e828 = d2_;
            attenuation = ((_e825 * _e826) / max(_e828, 0.0001f));
            let _e832 = intensity_1[3u];
            spot_1 = (_e832 > 0.5f);
            let _e834 = offset_1;
            param_135 = (_e834 + 2i);
            let _e836 = lightTexel_u0028_i1_u003b((&param_135));
            cone = _e836;
            let _e837 = offset_1;
            param_136 = (_e837 + 3i);
            let _e839 = lightTexel_u0028_i1_u003b((&param_136));
            settings_1 = _e839;
            let _e840 = spot_1;
            if _e840 {
                let _e841 = cone;
                let _e843 = toward;
                angle = dot(_e841.xyz, -(_e843));
                let _e846 = angle;
                let _e848 = cone[3u];
                if (_e846 <= _e848) {
                    continue;
                }
                let _e851 = settings_1[0u];
                let _e853 = cone[3u];
                if (_e851 > _e853) {
                    let _e856 = cone[3u];
                    let _e858 = settings_1[0u];
                    let _e859 = angle;
                    let _e861 = attenuation;
                    attenuation = (_e861 * smoothstep(_e856, _e858, _e859));
                }
            }
            let _e864 = settings_1[1u];
            if (_e864 > 0.5f) {
                let _e867 = settings_1[1u];
                let _e870 = d2_;
                param_137 = (i32(_e867) - 1i);
                let _e872 = spot_1;
                param_138 = _e872;
                let _e873 = source;
                param_139 = _e873.xyz;
                let _e875 = toward;
                param_140 = _e875;
                param_141 = sqrt(_e870);
                let _e877 = cone[3u];
                param_142 = _e877;
                let _e878 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
                let _e879 = attenuation;
                attenuation = (_e879 * _e878);
            }
            let _e881 = shadedBase;
            param_143 = _e881;
            let _e882 = metallic_4;
            param_144 = _e882;
            let _e883 = roughness_6;
            param_145 = _e883;
            let _e884 = n_12;
            param_146 = _e884;
            let _e885 = v_7;
            param_147 = _e885;
            let _e886 = toward;
            param_148 = _e886;
            let _e887 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_143), (&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
            let _e888 = intensity_1;
            let _e891 = attenuation;
            let _e894 = direct_1;
            direct_1 = (_e894 + ((_e887 * _e888.xyz) * (_e891 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e896 = k_4;
            k_4 = (_e896 + 1i);
        }
    }
    let _e898 = shadedBase;
    param_149 = _e898;
    let _e899 = metallic_4;
    param_150 = _e899;
    let _e900 = roughness_6;
    param_151 = _e900;
    let _e901 = ao_3;
    param_152 = _e901;
    let _e902 = n_12;
    param_153 = _e902;
    let _e903 = v_7;
    param_154 = _e903;
    let _e904 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_149), (&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
    let _e905 = param_155;
    reflection_2 = _e905;
    ambient_1 = _e904;
    let _e906 = shadedBase;
    param_156 = _e906;
    let _e907 = metallic_4;
    param_157 = _e907;
    let _e908 = ao_3;
    param_158 = _e908;
    let _e909 = n_12;
    param_159 = _e909;
    let _e910 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159));
    flash_1 = _e910;
    let _e911 = debugView_u0028_();
    view_1 = _e911;
    let _e912 = view_1;
    if (_e912 != 0i) {
        let _e914 = direct_1;
        let _e915 = flash_1;
        let _e919 = unnamed_1.sun[3u];
        let _e921 = ambient_1;
        let _e922 = reflection_2;
        let _e926 = unnamed_1.sun[3u];
        let _e928 = reflection_2;
        let _e931 = unnamed_1.sun[3u];
        let _e933 = view_1;
        param_160 = _e933;
        let _e934 = base_5;
        param_161 = _e934.xyz;
        let _e936 = n_12;
        param_162 = _e936;
        let _e937 = roughness_6;
        param_163 = _e937;
        param_164 = ((_e914 + _e915) * _e919);
        param_165 = ((_e921 - _e922) * _e926);
        param_166 = (_e928 * _e931);
        let _e938 = shadow_1;
        param_167 = _e938;
        let _e939 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
        return _e939;
    }
    let _e940 = flash_1;
    let _e941 = ambient_1;
    ambient_1 = (_e941 + _e940);
    let _e943 = direct_1;
    let _e944 = ambient_1;
    let _e946 = emission;
    param_168 = ((_e943 + _e944) + _e946);
    let _e948 = applyHaze_u0028_vf3_u003b((&param_168));
    let _e951 = unnamed_1.sun[3u];
    radiance = (_e948 * _e951);
    let _e954 = surfaceMode[1u];
    if (_e954 > 0.5f) {
        let _e956 = radiance;
        let _e959 = clamp(_e956, vec3(0f), vec3(65504f));
        let _e961 = base_5[3u];
        return vec4<f32>(_e959.x, _e959.y, _e959.z, _e961);
    }
    let _e966 = radiance;
    param_169 = _e966;
    let _e967 = linearToSrgb_u0028_vf3_u003b((&param_169));
    let _e969 = base_5[3u];
    return vec4<f32>(_e967.x, _e967.y, _e967.z, _e969);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_3: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_19: vec4<f32>;
    var param_170: vec3<f32>;
    var param_171: f32;
    var param_172: vec3<f32>;
    var param_173: vec2<f32>;
    var local_20: vec4<f32>;
    var param_174: i32;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: f32;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var base_6: vec4<f32>;
    var n_13: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: i32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: f32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var time_3: f32;
    var plane_1: vec2<f32>;
    var detail: f32;
    var param_196: vec2<f32>;
    var mottling: f32;
    var param_197: vec2<f32>;
    var local_21: f32;
    var flashDist: f32;
    var heat: f32;
    var p_13: vec2<f32>;
    var wave_1: f32;
    var param_198: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_199: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_200: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_201: f32;
    var param_202: vec3<f32>;
    var param_203: vec2<f32>;
    var phi_5329_: bool;

    let _e433 = gl_FragCoord_1;
    let _e436 = unnamed_1.pixelToNdc;
    let _e440 = unnamed_1.pixelToNdc;
    let _e442 = ((_e433.xy * _e436.xy) + _e440.zw);
    let _e445 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e442.x, _e442.y, 1f, _e445);
    let _e450 = unnamed_1.drawMaterial;
    surfaceMode = _e450;
    let _e452 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e452;
    let _e454 = unnamed_1.drawRegion;
    mapRegion = _e454;
    let _e456 = surfaceMode[0u];
    kind = _e456;
    let _e457 = kind;
    if (_e457 == 8f) {
        let _e459 = physicalColor_u0028_();
        pixel = _e459;
        let _e460 = debugView_u0028_();
        if (_e460 == 0i) {
            let _e462 = softEdge_u0028_();
            let _e464 = pixel[3u];
            pixel[3u] = (_e464 * _e462);
        }
        return;
    }
    let _e467 = world_1;
    let _e469 = unnamed_1.camera;
    path_1 = (_e467 - _e469.xyz);
    let _e472 = path_1;
    dist_1 = max(0.001f, length(_e472));
    let _e475 = path_1;
    let _e476 = dist_1;
    ray_1 = (_e475 / vec3(_e476));
    let _e479 = ray_1;
    let _e481 = unnamed_1.sun;
    light_3 = max(0f, dot(_e479, _e481.xyz));
    let _e485 = screenPosition;
    let _e488 = screenPosition[2u];
    ndc_8 = (_e485.xy / vec2(_e488));
    let _e491 = debugView_u0028_();
    view_2 = _e491;
    let _e492 = kind;
    if (_e492 == 7f) {
        let _e494 = view_2;
        if (_e494 == 0i) {
            let _e496 = ray_1;
            param_170 = _e496;
            let _e497 = light_3;
            param_171 = _e497;
            let _e498 = sky_u0028_vf3_u003b_f1_u003b((&param_170), (&param_171));
            param_172 = _e498;
            let _e499 = ndc_8;
            param_173 = _e499;
            let _e500 = grade_u0028_vf3_u003b_vf2_u003b((&param_172), (&param_173));
            local_19 = vec4<f32>(_e500.x, _e500.y, _e500.z, 1f);
        } else {
            let _e505 = view_2;
            let _e507 = view_2;
            if ((_e505 == 5i) || (_e507 > 9i)) {
                let _e510 = view_2;
                param_174 = _e510;
                param_175 = vec3<f32>(0f, 0f, 0f);
                param_176 = vec3<f32>(0f, 0f, 0f);
                param_177 = 1f;
                param_178 = vec3<f32>(0f, 0f, 0f);
                param_179 = vec3<f32>(0f, 0f, 0f);
                param_180 = vec3<f32>(0f, 0f, 0f);
                param_181 = 1f;
                let _e511 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179), (&param_180), (&param_181));
                local_20 = _e511;
            } else {
                local_20 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e512 = local_20;
            local_19 = _e512;
        }
        let _e513 = local_19;
        pixel = _e513;
        return;
    }
    let _e514 = albedo_1;
    let _e515 = coord_1;
    let _e516 = textureSample(atlasTexture, atlasSampler, _e515);
    base_6 = (_e514 * _e516);
    let _e518 = surfaceNormal_1;
    n_13 = normalize(_e518);
    let _e521 = unnamed_1.sun;
    let _e523 = ray_1;
    h_4 = normalize((_e521.xyz - _e523));
    let _e526 = base_6;
    rgb = _e526.xyz;
    let _e528 = world_1;
    let _e529 = dpdx(_e528);
    let _e530 = world_1;
    let _e531 = dpdy(_e530);
    let _e532 = n_13;
    param_182 = _e532;
    param_183 = _e529;
    param_184 = _e531;
    let _e533 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_182), (&param_183), (&param_184));
    shadow_2 = _e533;
    let _e534 = n_13;
    let _e536 = unnamed_1.sun;
    daylight = max(0f, dot(_e534, _e536.xyz));
    let _e540 = view_2;
    if (_e540 != 0i) {
        let _e543 = n_13[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e543))));
        let _e548 = rgb;
        param_185 = _e548;
        let _e549 = srgbToLinear_u0028_vf3_u003b((&param_185));
        let _e550 = rgb;
        let _e552 = daylight;
        let _e554 = shadow_2;
        param_186 = clamp((((_e550 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e552) * _e554), vec3(0f), vec3(1f));
        let _e559 = srgbToLinear_u0028_vf3_u003b((&param_186));
        let _e560 = rgb;
        let _e561 = skyTerm;
        param_187 = clamp((_e560 * _e561), vec3(0f), vec3(1f));
        let _e566 = srgbToLinear_u0028_vf3_u003b((&param_187));
        let _e567 = view_2;
        param_188 = _e567;
        param_189 = _e549;
        let _e568 = n_13;
        param_190 = _e568;
        param_191 = 1f;
        param_192 = _e559;
        param_193 = _e566;
        param_194 = vec3<f32>(0f, 0f, 0f);
        let _e569 = shadow_2;
        param_195 = _e569;
        let _e570 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
        pixel = _e570;
        return;
    }
    let _e573 = unnamed_1.camera[3u];
    time_3 = _e573;
    let _e574 = world_1;
    let _e577 = world_1[1u];
    plane_1 = (_e574.xz + (vec2<f32>(0.371f, 1.033f) * _e577));
    let _e580 = plane_1;
    param_196 = floor((_e580 * 24f));
    let _e583 = hash21_u0028_vf2_u003b((&param_196));
    detail = (_e583 - 0.5f);
    let _e585 = plane_1;
    param_197 = (_e585 * 2.4f);
    let _e587 = noise2_u0028_vf2_u003b((&param_197));
    mottling = (_e587 - 0.5f);
    let _e589 = detail;
    let _e592 = mottling;
    local_21 = ((1f + (0.094f * _e589)) + (0.115f * _e592));
    let _e595 = world_1;
    let _e597 = unnamed_1.drawFlash;
    flashDist = length((_e595 - _e597.xyz));
    let _e603 = unnamed_1.drawFlash[3u];
    let _e604 = flashDist;
    let _e605 = flashDist;
    heat = (_e603 / (1f + ((_e604 * _e605) * 0.11f)));
    let _e610 = kind;
    if (_e610 == 2f) {
        let _e612 = world_1;
        p_13 = _e612.xz;
        let _e614 = p_13;
        let _e616 = time_3;
        let _e618 = time_3;
        param_198 = ((_e614 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e616 * 0.55f), (_e618 * 0.87f)));
        let _e622 = noise2_u0028_vf2_u003b((&param_198));
        wave_1 = _e622;
        let _e624 = p_13[1u];
        let _e627 = p_13[0u];
        let _e630 = time_3;
        swell = sin((((_e624 * 5f) + (_e627 * 2.1f)) + (_e630 * 2.4f)));
        let _e634 = swell;
        let _e636 = wave_1;
        let _e640 = wave_1;
        let _e643 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e634) + (0.14f * (_e636 - 0.5f))), 1f, ((0.21f * (_e640 - 0.5f)) + (0.038f * _e643))));
        let _e648 = ray_1;
        let _e649 = wn;
        r_4 = reflect(_e648, _e649);
        let _e651 = wn;
        let _e652 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e651, -(_e652)), 0f, 1f)), 3f)));
        let _e660 = r_4;
        let _e662 = unnamed_1.sun;
        glint = pow(max(dot(_e660, _e662.xyz), 0f), 138f);
        let _e667 = rgb;
        let _e668 = wave_1;
        let _e673 = unnamed_1.fog;
        let _e676 = r_4[1u];
        let _e681 = fresnel;
        c_10 = mix((_e667 * (0.63f + (_e668 * 0.17f))), mix(_e673.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e676 * 1.9f), 0f, 1f))), vec3(_e681));
        let _e684 = c_10;
        let _e685 = shadow_2;
        let _e689 = glint;
        let _e691 = light_3;
        let _e696 = shadow_2;
        c_10 = ((_e684 * (0.55f + (0.45f * _e685))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e689 * 2.1f) + (0.22f * pow(_e691, 9f)))) * _e696));
    } else {
        let _e699 = kind;
        if (_e699 == 3f) {
            let _e701 = rgb;
            c_10 = ((_e701 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e704 = kind;
            if (_e704 == 5f) {
                let _e706 = rgb;
                let _e707 = shadow_2;
                let _e711 = heat;
                c_10 = ((_e706 * (0.76f + (0.24f * _e707))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e711) * 0.93f));
            } else {
                let _e715 = kind;
                if (_e715 == 6f) {
                    let _e717 = plane_1;
                    param_199 = (_e717 * vec2<f32>(3f, 29f));
                    let _e719 = noise2_u0028_vf2_u003b((&param_199));
                    let _e722 = local_21;
                    local_21 = (_e722 + (0.13f * (_e719 - 0.5f)));
                }
                let _e725 = n_13[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e725))));
                let _e731 = world_1[1u];
                let _e735 = ambient_2;
                ambient_2 = (_e735 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e731))));
                let _e737 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e737);
                let _e739 = kind;
                if (_e739 == 1f) {
                    let _e741 = light_3;
                    let _e744 = direct_2;
                    direct_2 = (_e744 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e741, 3.5f)));
                    let _e746 = ambient_2;
                    ambient_2 = (_e746 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e748 = ray_1;
                let _e750 = n_13;
                let _e754 = dist_1;
                let _e758 = ambient_2;
                ambient_2 = (_e758 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e748), _e750), 0f)) * (1f - smoothstep(1f, 8f, _e754))));
                let _e760 = rgb;
                let _e761 = ambient_2;
                let _e762 = shadow_2;
                let _e763 = direct_2;
                let _e767 = local_21;
                c_10 = ((_e760 * (_e761 + (_e763 * _e762))) * _e767);
                let _e769 = kind;
                let _e770 = (_e769 == 4f);
                phi_5329_ = _e770;
                if _e770 {
                    let _e772 = n_13[1u];
                    phi_5329_ = (_e772 > 0.8f);
                }
                let _e775 = phi_5329_;
                if _e775 {
                    let _e776 = world_1;
                    param_200 = (_e776.xz * 0.54f);
                    let _e779 = noise2_u0028_vf2_u003b((&param_200));
                    let _e780 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e779 + (_e780 * 0.16f)));
                    let _e784 = n_13;
                    let _e785 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e784, _e785)))), 3f);
                    let _e791 = wet_1;
                    let _e794 = c_10;
                    c_10 = (_e794 * (1f - (0.23f * _e791)));
                    let _e796 = wet_1;
                    let _e798 = sheen;
                    let _e800 = detail;
                    let _e804 = c_10;
                    c_10 = (_e804 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e796) * _e798) * (0.75f + (_e800 * 0.32f))));
                    let _e806 = shadow_2;
                    let _e808 = n_13;
                    let _e809 = h_4;
                    let _e811 = mottling;
                    let _e817 = wet_1;
                    let _e821 = c_10;
                    c_10 = (_e821 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e806) * pow(max((dot(_e808, _e809) + (0.022f * _e811)), 0f), 74f)) * (0.1f + (0.64f * _e817))));
                }
                let _e823 = heat;
                let _e824 = rgb;
                let _e828 = c_10;
                c_10 = (_e828 + (((_e824 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e823) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e830 = shadow_2;
                let _e832 = ray_1;
                let _e833 = n_13;
                let _e840 = light_3;
                let _e842 = c_10;
                c_10 = (_e842 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e830) * pow(max((1f - abs(dot(_e832, _e833))), 0f), 3f)) * _e840));
            }
        }
    }
    let _e846 = unnamed_1.fog[3u];
    let _e848 = dist_1;
    let _e853 = world_1[1u];
    air_1 = (1f - exp(((-(_e846) * max(0f, (_e848 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e853 * 0.05f)), 0f, 1f))))));
    let _e862 = light_3;
    param_201 = _e862;
    let _e863 = hazeColor_u0028_f1_u003b((&param_201));
    airColor_1 = _e863;
    let _e864 = c_10;
    let _e865 = airColor_1;
    let _e866 = air_1;
    c_10 = mix(_e864, _e865, vec3(_e866));
    let _e869 = light_3;
    let _e872 = light_3;
    let _e877 = air_1;
    let _e880 = c_10;
    c_10 = (_e880 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e869, 38f)) + (0.29f * pow(_e872, 7f)))) * (_e877 + 0.055f)));
    let _e882 = c_10;
    param_202 = _e882;
    let _e883 = ndc_8;
    param_203 = _e883;
    let _e884 = grade_u0028_vf3_u003b_vf2_u003b((&param_202), (&param_203));
    let _e886 = base_6[3u];
    let _e887 = softEdge_u0028_();
    pixel = vec4<f32>(_e884.x, _e884.y, _e884.z, (_e886 * _e887));
    return;
}

@fragment
fn main(@location(2) world: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(1) coord: vec2<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(0) albedo: vec4<f32>) -> @location(0) vec4<f32> {
    world_1 = world;
    surfaceNormal_1 = surfaceNormal;
    coord_1 = coord;
    gl_FragCoord_1 = gl_FragCoord;
    albedo_1 = albedo;
    main_1();
    let _e11 = pixel;
    return _e11;
}
