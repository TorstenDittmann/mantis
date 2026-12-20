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
var<private> gl_FragCoord_1: vec4<f32>;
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

    let _e367 = unnamed_1.sun;
    let _e370 = unnamed_1.sun;
    if (dot(_e367.xyz, _e370.xyz) > 0.00000000000000000001f) {
        let _e374 = (*light);
        local = (0.74f * (1f - pow(_e374, 4f)));
    } else {
        local = 0f;
    }
    let _e378 = local;
    away = _e378;
    let _e380 = unnamed_1.fog;
    let _e382 = away;
    return mix(_e380.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e382));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e365 = (*p);
    a = fract((_e365.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e369 = a;
    let _e370 = a;
    let _e375 = a;
    a = (_e375 + vec3(dot(_e369, (_e370.yzx + vec3(33.33f)))));
    let _e379 = a[0u];
    let _e381 = a[1u];
    let _e384 = a[2u];
    return fract(((_e379 + _e381) * _e384));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e370 = (*p_1);
    q = floor(_e370);
    let _e372 = (*p_1);
    f = fract(_e372);
    let _e374 = f;
    let _e375 = f;
    let _e377 = f;
    f = ((_e374 * _e375) * (vec2(3f) - (_e377 * 2f)));
    let _e382 = q;
    param = _e382;
    let _e383 = hash21_u0028_vf2_u003b((&param));
    let _e384 = q;
    param_1 = (_e384 + vec2<f32>(1f, 0f));
    let _e386 = hash21_u0028_vf2_u003b((&param_1));
    let _e388 = f[0u];
    let _e390 = q;
    param_2 = (_e390 + vec2<f32>(0f, 1f));
    let _e392 = hash21_u0028_vf2_u003b((&param_2));
    let _e393 = q;
    param_3 = (_e393 + vec2<f32>(1f, 1f));
    let _e395 = hash21_u0028_vf2_u003b((&param_3));
    let _e397 = f[0u];
    let _e400 = f[1u];
    return mix(mix(_e383, _e386, _e388), mix(_e392, _e395, _e397), _e400);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e364 = (*c);
    let _e370 = (*c);
    let _e373 = (*c);
    return select(pow(((_e364 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e370 / vec3(12.92f)), (_e373 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_2: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach: f32;
    var size: vec2<f32>;
    var origin: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_1: vec3<f32>;
    var clearance: f32;
    var start: vec4<f32>;
    var k: i32;
    var t: f32;
    var clip: vec4<f32>;
    var ndc: vec3<f32>;
    var uv: vec2<f32>;
    var center: vec2<f32>;
    var d: f32;
    var offset: vec2<f32>;
    var expected: f32;
    var hit: vec4<f32>;
    var q_1: vec3<f32>;
    var gap: f32;
    var phi_883_: bool;
    var phi_929_: bool;
    var phi_1061_: bool;
    var phi_1068_: bool;

    let _e396 = unnamed.cascadeSettings[2u];
    reach = _e396;
    let _e397 = reach;
    let _e399 = (NO_CONTACT_SHADOWS || (_e397 <= 0f));
    phi_883_ = _e399;
    if !(_e399) {
        let _e401 = (*n);
        let _e402 = (*l);
        phi_883_ = (dot(_e401, _e402) <= 0f);
    }
    let _e406 = phi_883_;
    if _e406 {
        return 1f;
    }
    let _e407 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e407));
    let _e411 = unnamed.cameraViewProjection;
    let _e412 = (*p_2);
    origin = (_e411 * vec4<f32>(_e412.x, _e412.y, _e412.z, 1f));
    let _e419 = unnamed.cameraViewProjection;
    let _e420 = (*l);
    let _e421 = reach;
    let _e422 = (_e420 * _e421);
    delta = (_e419 * vec4<f32>(_e422.x, _e422.y, _e422.z, 0f));
    let _e428 = origin;
    let _e429 = delta;
    end = (_e428 + _e429);
    let _e432 = origin[3u];
    let _e433 = (_e432 <= 0f);
    phi_929_ = _e433;
    if !(_e433) {
        let _e436 = end[3u];
        phi_929_ = (_e436 <= 0f);
    }
    let _e439 = phi_929_;
    if _e439 {
        return 1f;
    }
    let _e440 = origin;
    let _e443 = origin[3u];
    screen = (_e440.xy / vec2(_e443));
    let _e446 = end;
    let _e449 = end[3u];
    let _e452 = screen;
    let _e454 = size;
    pixels = length((((_e446.xy / vec2(_e449)) - _e452) * (_e454 * 0.5f)));
    let _e458 = pixels;
    if (_e458 <= 1f) {
        return 1f;
    }
    let _e460 = pixels;
    weight = smoothstep(1f, 4f, _e460);
    let _e462 = (*dpdx_);
    let _e463 = (*dpdy_);
    plane = cross(_e462, _e463);
    let _e465 = plane;
    let _e466 = plane;
    area = dot(_e465, _e466);
    let _e468 = area;
    if (_e468 > 0.00000000000000000001f) {
        let _e470 = plane;
        let _e471 = area;
        local_1 = (_e470 * inverseSqrt(_e471));
    } else {
        let _e474 = (*n);
        local_1 = _e474;
    }
    let _e475 = local_1;
    plane = _e475;
    let _e476 = plane;
    let _e477 = (*l);
    if (dot(_e476, _e477) < 0f) {
        let _e480 = plane;
        plane = -(_e480);
    }
    let _e482 = reach;
    let _e484 = (*dpdx_);
    let _e486 = (*dpdy_);
    clearance = max((0.01f * _e482), (0.1f * min(length(_e484), length(_e486))));
    let _e491 = origin;
    let _e493 = unnamed.cameraViewProjection;
    let _e494 = plane;
    let _e495 = reach;
    let _e497 = (_e494 * (0.02f * _e495));
    start = (_e491 + (_e493 * vec4<f32>(_e497.x, _e497.y, _e497.z, 0f)));
    k = 1i;
    loop {
        let _e504 = k;
        if (_e504 <= 8i) {
            let _e506 = k;
            t = (f32(_e506) / 8f);
            let _e509 = start;
            let _e510 = delta;
            let _e511 = t;
            clip = (_e509 + (_e510 * _e511));
            let _e515 = clip[3u];
            if (_e515 <= 0f) {
                break;
            }
            let _e517 = clip;
            let _e520 = clip[3u];
            ndc = (_e517.xyz / vec3(_e520));
            let _e523 = ndc;
            let _e527 = any((abs(_e523.xy) > vec2<f32>(1f, 1f)));
            phi_1061_ = _e527;
            if !(_e527) {
                let _e530 = ndc[2u];
                phi_1061_ = (_e530 < 0f);
            }
            let _e533 = phi_1061_;
            phi_1068_ = _e533;
            if !(_e533) {
                let _e536 = ndc[2u];
                phi_1068_ = (_e536 > 1f);
            }
            let _e539 = phi_1068_;
            if _e539 {
                break;
            }
            let _e540 = ndc;
            let _e545 = size;
            let _e547 = size;
            let _e554 = size;
            uv = ((floor(clamp((((_e540.xy * 0.5f) + vec2(0.5f)) * _e545), vec2<f32>(0f, 0f), (_e547 - vec2(1f)))) + vec2(0.5f)) / _e554);
            let _e556 = uv;
            center = ((_e556 * 2f) - vec2(1f));
            let _e561 = uv[1u];
            uv[1u] = (1f - _e561);
            let _e564 = uv;
            let _e565 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e564, 0f);
            d = _e565.x;
            let _e567 = d;
            let _e569 = ndc[2u];
            if (_e567 >= _e569) {
                continue;
            }
            let _e571 = uv;
            let _e572 = size;
            let _e574 = gl_FragCoord_1;
            offset = ((_e571 * _e572) - _e574.xy);
            let _e578 = gl_FragCoord_1[2u];
            let _e579 = (*depthSlope);
            let _e580 = offset;
            expected = (_e578 + dot(_e579, _e580));
            let _e583 = d;
            let _e584 = expected;
            let _e588 = offset[0u];
            let _e592 = offset[1u];
            if (abs((_e583 - _e584)) <= (0.0000004f * ((1f + abs(_e588)) + abs(_e592)))) {
                continue;
            }
            let _e598 = unnamed.cameraInverse;
            let _e599 = center;
            let _e600 = d;
            hit = (_e598 * vec4<f32>(_e599.x, _e599.y, _e600, 1f));
            let _e606 = hit[3u];
            let _e607 = hit;
            let _e610 = (_e607.xyz / vec3(_e606));
            hit[0u] = _e610.x;
            hit[1u] = _e610.y;
            hit[2u] = _e610.z;
            let _e617 = hit;
            let _e619 = (*p_2);
            let _e621 = plane;
            let _e623 = clearance;
            if (dot((_e617.xyz - _e619), _e621) <= _e623) {
                continue;
            }
            let _e625 = (*p_2);
            let _e626 = plane;
            let _e628 = (*l);
            let _e629 = t;
            let _e632 = reach;
            q_1 = (_e625 + (((_e626 * 0.02f) + (_e628 * _e629)) * _e632));
            let _e636 = unnamed_1.camera;
            let _e638 = q_1;
            let _e641 = unnamed_1.camera;
            let _e643 = hit;
            gap = (distance(_e636.xyz, _e638) - distance(_e641.xyz, _e643.xyz));
            let _e647 = gap;
            let _e648 = reach;
            let _e651 = gap;
            let _e652 = reach;
            if ((_e647 > (0.01f * _e648)) && (_e651 < _e652)) {
                let _e655 = k;
                let _e659 = weight;
                return mix(1f, (f32((_e655 - 1i)) / 8f), _e659);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e661 = k;
            k = (_e661 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i: ptr<function, i32>, p_3: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel: f32;
    var count: f32;
    var size_1: f32;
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
    var local_2: vec2<f32>;
    var limit: f32;
    var z: f32;
    var lo: vec2<f32>;
    var hi: vec2<f32>;
    var v: f32;
    var k_1: i32;
    var offset_1: vec2<f32>;
    var indexable: array<vec2<f32>, 12>;
    var q_2: vec2<f32>;
    var plane_1: f32;

    let _e392 = (*i);
    let _e395 = unnamed.cascadeTexels[_e392];
    texel = _e395;
    let _e398 = unnamed.cascadeView[3u];
    count = _e398;
    let _e399 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e399).y);
    let _e405 = unnamed.cascadeSettings[1u];
    let _e406 = texel;
    let _e407 = size_1;
    let _e410 = size_1;
    radius = max((_e405 / (_e406 * _e407)), (1.5f / _e410));
    let _e413 = (*i);
    let _e416 = unnamed.cascadeMatrices[_e413];
    m = _e416;
    let _e417 = m;
    let _e418 = (*p_3);
    let _e419 = (*n_1);
    let _e420 = texel;
    let _e423 = (_e418 + (_e419 * (1.4f * _e420)));
    c_1 = (_e417 * vec4<f32>(_e423.x, _e423.y, _e423.z, 1f));
    let _e429 = m;
    let _e430 = (*dpdx_1);
    ex = (_e429 * vec4<f32>(_e430.x, _e430.y, _e430.z, 0f)).xyz;
    let _e437 = m;
    let _e438 = (*dpdy_1);
    ey = (_e437 * vec4<f32>(_e438.x, _e438.y, _e438.z, 0f)).xyz;
    let _e445 = ex;
    ux = (_e445.xy * 0.5f);
    let _e448 = ey;
    uy = (_e448.xy * 0.5f);
    let _e451 = c_1;
    uv_1 = ((_e451.xy * 0.5f) + vec2(0.5f));
    let _e457 = uv_1[1u];
    uv_1[1u] = (1f - _e457);
    let _e461 = ux[1u];
    ux[1u] = -(_e461);
    let _e465 = uy[1u];
    uy[1u] = -(_e465);
    let _e469 = ux[0u];
    let _e471 = uy[1u];
    let _e474 = ux[1u];
    let _e476 = uy[0u];
    det = ((_e469 * _e471) - (_e474 * _e476));
    let _e479 = det;
    if (abs(_e479) > 0.00000000000001f) {
        let _e483 = ex[2u];
        let _e485 = uy[1u];
        let _e488 = ey[2u];
        let _e490 = ux[1u];
        let _e494 = ey[2u];
        let _e496 = ux[0u];
        let _e499 = ex[2u];
        let _e501 = uy[0u];
        let _e505 = det;
        local_2 = (vec2<f32>(((_e483 * _e485) - (_e488 * _e490)), ((_e494 * _e496) - (_e499 * _e501))) / vec2(_e505));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e508 = local_2;
    slope = _e508;
    let _e509 = radius;
    let _e511 = texel;
    let _e513 = size_1;
    let _e515 = (*i);
    let _e518 = unnamed.cascadeDepths[_e515];
    limit = ((((4f * _e509) * _e511) * _e513) / _e518);
    let _e521 = c_1[2u];
    let _e522 = texel;
    let _e524 = (*i);
    let _e527 = unnamed.cascadeDepths[_e524];
    let _e530 = slope;
    let _e532 = size_1;
    let _e534 = limit;
    z = ((_e521 - ((0.6f * _e522) / _e527)) - min((length(_e530) / _e532), _e534));
    let _e537 = size_1;
    lo = vec2((0.5f / _e537));
    let _e540 = lo;
    hi = (vec2<f32>(1f, 1f) - _e540);
    v = 0f;
    k_1 = 0i;
    loop {
        let _e542 = k_1;
        if (_e542 < 12i) {
            let _e544 = k_1;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e546 = indexable[_e544];
            let _e547 = radius;
            offset_1 = (_e546 * _e547);
            let _e549 = uv_1;
            let _e550 = offset_1;
            let _e552 = lo;
            let _e553 = hi;
            q_2 = clamp((_e549 + _e550), _e552, _e553);
            let _e555 = z;
            let _e556 = slope;
            let _e557 = offset_1;
            let _e559 = limit;
            let _e561 = limit;
            plane_1 = (_e555 + clamp(dot(_e556, _e557), -(_e559), _e561));
            let _e564 = plane_1;
            let _e565 = (*i);
            let _e568 = q_2[0u];
            let _e570 = count;
            let _e573 = q_2[1u];
            let _e575 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e565) + _e568) / _e570), _e573), 0f);
            let _e578 = v;
            v = (_e578 + step(_e564, _e575.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e580 = k_1;
            k_1 = (_e580 + 1i);
        }
    }
    let _e582 = v;
    return (_e582 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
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
    var local_3: f32;
    var local_4: f32;
    var param_9: i32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var param_12: vec3<f32>;
    var param_13: vec3<f32>;

    let _e387 = (*p_4);
    let _e389 = unnamed_1.camera;
    let _e393 = unnamed.cascadeView;
    depth = dot((_e387 - _e389.xyz), _e393.xyz);
    let _e398 = unnamed.cascadeView[3u];
    count_1 = i32(_e398);
    let _e402 = unnamed.cascadeSettings[3u];
    previous = _e402;
    i_1 = 0i;
    loop {
        let _e403 = i_1;
        if (_e403 < 4i) {
            let _e405 = i_1;
            let _e406 = count_1;
            if (_e405 >= _e406) {
                break;
            }
            let _e408 = i_1;
            let _e411 = unnamed.cascadeSplits[_e408];
            split = _e411;
            let _e412 = depth;
            let _e413 = split;
            if (_e412 <= _e413) {
                let _e415 = i_1;
                param_4 = _e415;
                let _e416 = (*p_4);
                param_5 = _e416;
                let _e417 = (*n_2);
                param_6 = _e417;
                let _e418 = (*dpdx_2);
                param_7 = _e418;
                let _e419 = (*dpdy_2);
                param_8 = _e419;
                let _e420 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e420;
                let _e421 = split;
                let _e422 = previous;
                let _e426 = unnamed.cascadeSettings[0u];
                band = ((_e421 - _e422) * _e426);
                let _e428 = band;
                if (_e428 > 0f) {
                    let _e430 = split;
                    let _e431 = band;
                    let _e433 = split;
                    let _e434 = depth;
                    local_3 = smoothstep((_e430 - _e431), _e433, _e434);
                } else {
                    local_3 = 0f;
                }
                let _e436 = local_3;
                f_1 = _e436;
                let _e437 = f_1;
                if (_e437 > 0f) {
                    let _e439 = v_1;
                    let _e440 = i_1;
                    let _e442 = count_1;
                    if ((_e440 + 1i) < _e442) {
                        let _e444 = i_1;
                        param_9 = (_e444 + 1i);
                        let _e446 = (*p_4);
                        param_10 = _e446;
                        let _e447 = (*n_2);
                        param_11 = _e447;
                        let _e448 = (*dpdx_2);
                        param_12 = _e448;
                        let _e449 = (*dpdy_2);
                        param_13 = _e449;
                        let _e450 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e450;
                    } else {
                        local_4 = 1f;
                    }
                    let _e451 = local_4;
                    let _e452 = f_1;
                    v_1 = mix(_e439, _e451, _e452);
                }
                let _e454 = v_1;
                return _e454;
            }
            let _e455 = split;
            previous = _e455;
            continue;
        } else {
            break;
        }
        continuing {
            let _e456 = i_1;
            i_1 = (_e456 + 1i);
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
    var phi_344_: bool;
    var phi_351_: bool;

    let _e371 = (*p_5);
    let _e373 = (*p_5);
    edge = min(_e371.xy, (vec2(1f) - _e373.xy));
    let _e379 = edge[0u];
    let _e381 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e379, _e381));
    let _e384 = fade;
    let _e385 = (_e384 == 0f);
    phi_344_ = _e385;
    if !(_e385) {
        let _e388 = (*p_5)[2u];
        phi_344_ = (_e388 < 0f);
    }
    let _e391 = phi_344_;
    phi_351_ = _e391;
    if !(_e391) {
        let _e394 = (*p_5)[2u];
        phi_351_ = (_e394 > 1f);
    }
    let _e397 = phi_351_;
    if _e397 {
        return 1f;
    }
    let _e398 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e398)));
    let _e404 = (*p_5)[2u];
    z_1 = (_e404 - 0.00024f);
    let _e406 = z_1;
    let _e407 = (*p_5);
    let _e409 = textureSample(shadowMapTexture, shadowMapSampler, _e407.xy);
    v_2 = step(_e406, _e409.x);
    let _e412 = d_1;
    a_1 = (_e412 * vec2<f32>(0.53f, 1.23f));
    let _e414 = d_1;
    b = (_e414 * vec2<f32>(1.23f, -0.53f));
    let _e416 = z_1;
    let _e417 = (*p_5);
    let _e419 = a_1;
    let _e421 = textureSample(shadowMapTexture, shadowMapSampler, (_e417.xy + _e419));
    let _e424 = z_1;
    let _e425 = (*p_5);
    let _e427 = a_1;
    let _e429 = textureSample(shadowMapTexture, shadowMapSampler, (_e425.xy - _e427));
    let _e433 = v_2;
    v_2 = (_e433 + (step(_e416, _e421.x) + step(_e424, _e429.x)));
    let _e435 = z_1;
    let _e436 = (*p_5);
    let _e438 = b;
    let _e440 = textureSample(shadowMapTexture, shadowMapSampler, (_e436.xy + _e438));
    let _e443 = z_1;
    let _e444 = (*p_5);
    let _e446 = b;
    let _e448 = textureSample(shadowMapTexture, shadowMapSampler, (_e444.xy - _e446));
    let _e452 = v_2;
    v_2 = (_e452 + (step(_e435, _e440.x) + step(_e443, _e448.x)));
    let _e454 = v_2;
    let _e456 = fade;
    return mix(1f, (_e454 * 0.2f), _e456);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e372 = (*xz);
    let _e373 = (*motion);
    let _e375 = (*time);
    let _e379 = (*motion)[2u];
    p_6 = ((_e372 - (_e373.xy * _e375)) / vec2(_e379));
    let _e382 = p_6;
    param_14 = _e382;
    let _e383 = noise2_u0028_vf2_u003b((&param_14));
    let _e385 = p_6;
    param_15 = ((_e385 * 2.03f) + vec2(7.1f));
    let _e389 = noise2_u0028_vf2_u003b((&param_15));
    let _e392 = p_6;
    param_16 = ((_e392 * 4.11f) + vec2(2.3f));
    let _e396 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e383) + (0.3f * _e389)) + (0.2f * _e396));
    let _e400 = (*layer)[2u];
    let _e404 = (*layer)[2u];
    let _e407 = n_3;
    return smoothstep(((1f - _e400) - 0.12f), ((1f - _e404) + 0.12f), _e407);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1371_: bool;
    var phi_1378_: bool;
    var phi_1385_: bool;

    phi_1371_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e376 = (*layer_1)[1u];
        phi_1371_ = (_e376 <= 0f);
    }
    let _e379 = phi_1371_;
    phi_1378_ = _e379;
    if !(_e379) {
        let _e382 = (*motion_1)[3u];
        phi_1378_ = (_e382 <= 0f);
    }
    let _e385 = phi_1378_;
    phi_1385_ = _e385;
    if !(_e385) {
        let _e388 = (*l_1)[1u];
        phi_1385_ = (_e388 <= 0.01f);
    }
    let _e391 = phi_1385_;
    if _e391 {
        return 1f;
    }
    let _e393 = (*layer_1)[0u];
    let _e395 = (*layer_1)[1u];
    let _e399 = (*p_7)[1u];
    let _e402 = (*l_1)[1u];
    t_1 = (((_e393 + (0.5f * _e395)) - _e399) / _e402);
    let _e404 = t_1;
    if (_e404 <= 0f) {
        return 1f;
    }
    let _e406 = (*p_7);
    let _e408 = (*l_1);
    let _e410 = t_1;
    param_17 = (_e406.xz + (_e408.xz * _e410));
    let _e413 = (*time_1);
    param_18 = _e413;
    let _e414 = (*layer_1);
    param_19 = _e414;
    let _e415 = (*motion_1);
    param_20 = _e415;
    let _e416 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e418 = (*layer_1)[3u];
    let _e421 = (*layer_1)[1u];
    let _e425 = (*l_1)[1u];
    depth_1 = ((((_e416 * _e418) * _e421) * 0.6f) / _e425);
    let _e427 = depth_1;
    let _e431 = (*motion_1)[3u];
    return mix(1f, exp(-(_e427)), _e431);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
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
    var local_5: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec2<f32>;
    var phi_1468_: bool;

    let _e389 = unnamed_1.sun;
    let _e392 = world_1;
    param_21 = _e392;
    param_22 = normalize(_e389.xyz);
    let _e395 = unnamed_1.camera[3u];
    param_23 = _e395;
    let _e397 = unnamed.cloudLayer;
    param_24 = _e397;
    let _e399 = unnamed.cloudMotion;
    param_25 = _e399;
    let _e400 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
    clouds = _e400;
    phi_1468_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e404 = unnamed.cascadeView[3u];
        phi_1468_ = (_e404 < 0.5f);
    }
    let _e407 = phi_1468_;
    if _e407 {
        let _e409 = unnamed_1.drawLightProjection;
        let _e410 = world_1;
        let _e411 = surfaceNormal_1;
        let _e413 = (_e410 + (_e411 * 0.022f));
        shadowCoord = (_e409 * vec4<f32>(_e413.x, _e413.y, _e413.z, 1f)).xyz;
        let _e420 = shadowCoord;
        let _e424 = ((_e420.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e424.x;
        shadowCoord[1u] = _e424.y;
        let _e429 = shadowCoord;
        param_26 = _e429;
        let _e430 = visibility_u0028_vf3_u003b((&param_26));
        let _e431 = clouds;
        return (_e430 * _e431);
    }
    let _e434 = unnamed_1.sun;
    l_2 = normalize(_e434.xyz);
    let _e437 = (*n_4);
    let _e438 = l_2;
    if (dot(_e437, _e438) < 0f) {
        let _e441 = (*n_4);
        local_5 = -(_e441);
    } else {
        let _e443 = (*n_4);
        local_5 = _e443;
    }
    let _e444 = local_5;
    b_1 = _e444;
    let _e445 = world_1;
    param_27 = _e445;
    let _e446 = b_1;
    param_28 = _e446;
    let _e447 = (*dpdx_3);
    param_29 = _e447;
    let _e448 = (*dpdy_3);
    param_30 = _e448;
    let _e449 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_27), (&param_28), (&param_29), (&param_30));
    let _e450 = world_1;
    param_31 = _e450;
    let _e451 = b_1;
    param_32 = _e451;
    let _e452 = l_2;
    param_33 = _e452;
    let _e453 = (*dpdx_3);
    param_34 = _e453;
    let _e454 = (*dpdy_3);
    param_35 = _e454;
    let _e455 = (*depthSlope_1);
    param_36 = _e455;
    let _e456 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_31), (&param_32), (&param_33), (&param_34), (&param_35), (&param_36));
    let _e458 = clouds;
    return ((_e449 * _e456) * _e458);
}

fn debugDraw_u0028_() -> i32 {
    let _e364 = surfaceMode[2u];
    return i32(_e364);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e364 = (*c_2);
    (*c_2) = clamp(_e364, vec3(0f), vec3(1f));
    let _e368 = (*c_2);
    let _e373 = (*c_2);
    let _e375 = (*c_2);
    return select(((pow(_e368, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e373 * 12.92f), (_e375 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_37: vec3<f32>;
    var id: u32;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e377 = (*view);
    if (_e377 == 1i) {
        let _e379 = (*base);
        param_37 = _e379;
        let _e380 = linearToSrgb_u0028_vf3_u003b((&param_37));
        c_3 = _e380;
    } else {
        let _e381 = (*view);
        if (_e381 == 2i) {
            let _e383 = (*n_5);
            c_3 = clamp(((_e383 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e390 = (*view);
            if (_e390 == 3i) {
                let _e392 = (*roughness);
                c_3 = vec3(_e392);
            } else {
                let _e394 = (*view);
                if (_e394 == 4i) {
                    let _e396 = world_1;
                    let _e398 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e396, _e398.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e407 = (*view);
                    if (_e407 == 5i) {
                        let _e409 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e409 + 1i)) * 10368889u) & 16777215u);
                        let _e414 = id;
                        let _e418 = id;
                        let _e423 = id;
                        c_3 = (vec3<f32>(f32((_e414 >> u32(16i))), f32(((_e418 >> u32(8i)) & 255u)), f32((_e423 & 255u))) / vec3(255f));
                    } else {
                        let _e429 = (*view);
                        if (_e429 == 6i) {
                            let _e431 = (*direct);
                            param_38 = _e431;
                            let _e432 = linearToSrgb_u0028_vf3_u003b((&param_38));
                            c_3 = _e432;
                        } else {
                            let _e433 = (*view);
                            if (_e433 == 7i) {
                                let _e435 = (*indirect);
                                param_39 = _e435;
                                let _e436 = linearToSrgb_u0028_vf3_u003b((&param_39));
                                c_3 = _e436;
                            } else {
                                let _e437 = (*view);
                                if (_e437 == 8i) {
                                    let _e439 = (*reflection);
                                    param_40 = _e439;
                                    let _e440 = linearToSrgb_u0028_vf3_u003b((&param_40));
                                    c_3 = _e440;
                                } else {
                                    let _e441 = (*view);
                                    if (_e441 == 9i) {
                                        let _e443 = (*shadow);
                                        c_3 = vec3(_e443);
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
    let _e445 = c_3;
    return vec4<f32>(_e445.x, _e445.y, _e445.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e368 = unnamed_1.sun[3u];
    let _e369 = (*c_4);
    (*c_4) = (_e369 * _e368);
    let _e371 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e371 - vec3(0.68f)));
    let _e375 = (*c_4);
    let _e377 = toe;
    let _e379 = toe;
    (*c_4) = (min(_e375, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e377 * 0.34f) / (_e379 + vec3(0.34f))));
    let _e384 = (*c_4);
    (*c_4) = (((_e384 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e390 = (*c_4);
    let _e393 = (*c_4);
    (*c_4) = mix(vec3(dot(_e390, vec3<f32>(0.24f, 0.67f, 0.09f))), _e393, vec3(1.11f));
    let _e397 = (*c_4)[2u];
    let _e401 = (*c_4);
    (*c_4) = (_e401 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e397))));
    let _e403 = (*c_4);
    let _e404 = (*ndc_1);
    let _e405 = (*ndc_1);
    return (_e403 * (1f - (0.105f * dot(_e404, _e405))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_1: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_41: vec2<f32>;
    var param_42: vec2<f32>;
    var param_43: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e376 = (*dir)[1u];
    up = max(_e376, 0f);
    let _e379 = unnamed_1.fog;
    let _e381 = up;
    c_5 = mix(_e379.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e381)));
    let _e385 = c_5;
    let _e386 = up;
    c_5 = mix(_e385, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e386)));
    let _e390 = (*light_1);
    halo = pow(_e390, 9f);
    let _e392 = halo;
    let _e394 = c_5;
    c_5 = (_e394 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e392));
    let _e396 = (*dir);
    let _e398 = up;
    let _e404 = unnamed_1.camera[3u];
    st = ((_e396.xz * (1.65f / (_e398 + 0.085f))) + vec2<f32>((_e404 * 0.009f), 0f));
    let _e408 = st;
    param_41 = _e408;
    let _e409 = noise2_u0028_vf2_u003b((&param_41));
    let _e411 = st;
    param_42 = (_e411 * 2.15f);
    let _e413 = noise2_u0028_vf2_u003b((&param_42));
    let _e416 = st;
    param_43 = (_e416 * 5.2f);
    let _e418 = noise2_u0028_vf2_u003b((&param_43));
    cloud = (((0.55f * _e409) + (0.29f * _e413)) + (0.16f * _e418));
    let _e421 = cloud;
    let _e423 = up;
    cover = (smoothstep(0.48f, 0.72f, _e421) * smoothstep(0.015f, 0.19f, _e423));
    let _e426 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e426)));
    let _e430 = c_5;
    let _e431 = cloudTint;
    let _e432 = halo;
    let _e435 = cover;
    c_5 = mix(_e430, (_e431 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e432)), vec3((_e435 * 0.85f)));
    let _e439 = (*light_1);
    let _e442 = (*light_1);
    let _e447 = c_5;
    c_5 = (_e447 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e439, 74f) * 0.55f) + (0.62f * pow(_e442, 580f)))));
    let _e449 = c_5;
    let _e450 = (*light_1);
    return (_e449 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e450)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_6: f32;

    let _e372 = screenPosition[3u];
    reach_1 = _e372;
    let _e373 = reach_1;
    if (_e373 <= 0f) {
        return 1f;
    }
    let _e375 = screenPosition;
    let _e378 = screenPosition[2u];
    ndc_2 = (_e375.xy / vec2(_e378));
    let _e381 = ndc_2;
    uv_2 = ((_e381 * 0.5f) + vec2(0.5f));
    let _e386 = uv_2[1u];
    uv_2[1u] = (1f - _e386);
    let _e389 = uv_2;
    let _e390 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e389, 0f);
    d_2 = _e390.x;
    let _e392 = d_2;
    if (_e392 >= 0.9999998f) {
        return 1f;
    }
    let _e395 = unnamed.cameraInverse;
    let _e396 = ndc_2;
    let _e397 = d_2;
    hit_1 = (_e395 * vec4<f32>(_e396.x, _e396.y, _e397, 1f));
    let _e403 = hit_1[3u];
    let _e404 = hit_1;
    let _e407 = (_e404.xyz / vec3(_e403));
    hit_1[0u] = _e407.x;
    hit_1[1u] = _e407.y;
    hit_1[2u] = _e407.z;
    let _e414 = hit_1;
    let _e416 = world_1;
    behind = (_e414.xyz - _e416);
    let _e418 = behind;
    let _e419 = world_1;
    let _e421 = unnamed_1.camera;
    if (dot(_e418, (_e419 - _e421.xyz)) > 0f) {
        let _e426 = behind;
        local_6 = length(_e426);
    } else {
        local_6 = 0f;
    }
    let _e428 = local_6;
    gap_1 = _e428;
    let _e429 = reach_1;
    let _e430 = gap_1;
    return smoothstep(0f, _e429, _e430);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e364 = surfaceMode[3u];
    return i32(_e364);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_44: f32;
    var param_45: vec3<f32>;

    let _e373 = unnamed_1.fog[3u];
    if (_e373 <= 0f) {
        let _e375 = (*c_6);
        return _e375;
    }
    let _e376 = world_1;
    let _e378 = unnamed_1.camera;
    path = (_e376 - _e378.xyz);
    let _e381 = path;
    dist = length(_e381);
    let _e383 = path;
    let _e384 = dist;
    let _e389 = unnamed_1.sun;
    light_2 = max(0f, dot((_e383 / vec3(max(_e384, 0.001f))), _e389.xyz));
    let _e395 = unnamed_1.fog[3u];
    let _e397 = dist;
    let _e402 = world_1[1u];
    air = (1f - exp(((-(_e395) * max(0f, (_e397 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e402 * 0.05f)), 0f, 1f))))));
    let _e411 = light_2;
    param_44 = _e411;
    let _e412 = hazeColor_u0028_f1_u003b((&param_44));
    airColor = _e412;
    let _e413 = light_2;
    let _e416 = light_2;
    let _e421 = airColor;
    airColor = (_e421 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e413, 38f)) + (0.29f * pow(_e416, 7f)))));
    let _e423 = (*c_6);
    let _e424 = airColor;
    param_45 = _e424;
    let _e425 = srgbToLinear_u0028_vf3_u003b((&param_45));
    let _e426 = air;
    return mix(_e423, _e425, vec3(_e426));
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

    let _e377 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e377);
    let _e381 = unnamed.weatherData[2i];
    let _e386 = unnamed.weatherData[3i][3u];
    slant = (_e381.xy / vec2(max(_e386, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e390 = i_2;
        if (_e390 < 8i) {
            let _e392 = i_2;
            let _e393 = count_2;
            if (_e392 >= _e393) {
                break;
            }
            let _e395 = i_2;
            let _e400 = unnamed.weatherData[(4i + (2i * _e395))];
            lo_1 = _e400.xyz;
            let _e402 = i_2;
            let _e407 = unnamed.weatherData[(5i + (2i * _e402))];
            hi_1 = _e407.xyz;
            let _e410 = lo_1[1u];
            let _e412 = (*p_8)[1u];
            h = (_e410 - _e412);
            let _e414 = h;
            if (_e414 < 0f) {
                continue;
            }
            let _e416 = (*p_8);
            let _e418 = slant;
            let _e419 = h;
            q_3 = (_e416.xz - (_e418 * _e419));
            let _e423 = q_3[0u];
            let _e425 = lo_1[0u];
            let _e428 = hi_1[0u];
            let _e430 = q_3[0u];
            let _e434 = q_3[1u];
            let _e436 = lo_1[2u];
            let _e439 = hi_1[2u];
            let _e441 = q_3[1u];
            inside = min(min((_e423 - _e425), (_e428 - _e430)), min((_e434 - _e436), (_e439 - _e441)));
            let _e445 = h;
            edge_1 = (0.08f + (0.03f * _e445));
            let _e448 = cover_1;
            let _e449 = edge_1;
            let _e451 = edge_1;
            let _e452 = inside;
            cover_1 = max(_e448, smoothstep(-(_e449), _e451, _e452));
            continue;
        } else {
            break;
        }
        continuing {
            let _e455 = i_2;
            i_2 = (_e455 + 1i);
        }
    }
    let _e457 = cover_1;
    return _e457;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_46: vec3<f32>;

    let _e373 = unnamed.weatherData[1i][2u];
    flash = _e373;
    let _e374 = flash;
    if (NO_WEATHER || (_e374 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e377 = world_1;
    param_46 = _e377;
    let _e378 = shelterCover_u0028_vf3_u003b((&param_46));
    open = (1f - (0.75f * _e378));
    let _e381 = flash;
    let _e382 = open;
    let _e386 = unnamed.weatherData[3i];
    let _e389 = (*base_1);
    let _e391 = (*metallic);
    let _e394 = (*ao);
    let _e397 = (*n_6)[1u];
    return (((((_e386.xyz * (_e381 * _e382)) * _e389) * (1f - _e391)) * _e394) * (0.35f + (0.65f * max(_e397, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e365 = (*uv_3);
    let _e366 = (*pitch);
    let _e371 = (*pitch);
    return ((vec2(1f) + (_e365 * (_e366 - 2f))) / vec2(_e371));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2291_: bool;

    let _e365 = (*ray);
    a_2 = abs(_e365);
    let _e368 = a_2[0u];
    let _e370 = a_2[1u];
    let _e371 = (_e368 >= _e370);
    phi_2291_ = _e371;
    if _e371 {
        let _e373 = a_2[0u];
        let _e375 = a_2[2u];
        phi_2291_ = (_e373 >= _e375);
    }
    let _e378 = phi_2291_;
    if _e378 {
        let _e380 = (*ray)[0u];
        return select(1i, 0i, (_e380 >= 0f));
    }
    let _e384 = a_2[1u];
    let _e386 = a_2[2u];
    if (_e384 >= _e386) {
        let _e389 = (*ray)[1u];
        return select(3i, 2i, (_e389 >= 0f));
    }
    let _e393 = (*ray)[2u];
    return select(5i, 4i, (_e393 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_47: vec3<f32>;
    var st_1: vec2<f32>;
    var local_7: f32;
    var local_8: f32;
    var local_9: f32;
    var param_48: vec2<f32>;
    var param_49: f32;

    let _e373 = (*d_3);
    param_47 = _e373;
    let _e374 = pointFace_u0028_vf3_u003b((&param_47));
    face = _e374;
    let _e375 = face;
    if (_e375 < 2i) {
        let _e377 = face;
        if (_e377 == 0i) {
            let _e380 = (*d_3)[2u];
            local_7 = -(_e380);
        } else {
            let _e383 = (*d_3)[2u];
            local_7 = _e383;
        }
        let _e384 = local_7;
        let _e386 = (*d_3)[1u];
        let _e390 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e384, -(_e386)) / vec2(abs(_e390)));
    } else {
        let _e394 = face;
        if (_e394 < 4i) {
            let _e397 = (*d_3)[0u];
            let _e398 = face;
            if (_e398 == 2i) {
                let _e401 = (*d_3)[2u];
                local_8 = _e401;
            } else {
                let _e403 = (*d_3)[2u];
                local_8 = -(_e403);
            }
            let _e405 = local_8;
            let _e408 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e397, _e405) / vec2(abs(_e408)));
        } else {
            let _e412 = face;
            if (_e412 == 4i) {
                let _e415 = (*d_3)[0u];
                local_9 = _e415;
            } else {
                let _e417 = (*d_3)[0u];
                local_9 = -(_e417);
            }
            let _e419 = local_9;
            let _e421 = (*d_3)[1u];
            let _e425 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e419, -(_e421)) / vec2(abs(_e425)));
        }
    }
    let _e429 = face;
    let _e432 = st_1;
    param_48 = ((_e432 * 0.5f) + vec2(0.5f));
    let _e436 = (*pitch_1);
    param_49 = _e436;
    let _e437 = innerTile_u0028_vf2_u003b_f1_u003b((&param_48), (&param_49));
    return (vec2<f32>(f32(_e429), 0f) + _e437);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_50: vec3<f32>;
    var param_51: f32;

    let _e372 = unnamed.localLights[0i][2u];
    c_7 = _e372;
    let _e376 = unnamed.localLights[0i][3u];
    s = _e376;
    let _e377 = c_7;
    let _e379 = (*direction)[0u];
    let _e381 = s;
    let _e383 = (*direction)[2u];
    let _e387 = (*direction)[1u];
    let _e388 = s;
    let _e390 = (*direction)[0u];
    let _e392 = c_7;
    let _e394 = (*direction)[2u];
    param_50 = vec3<f32>(((_e377 * _e379) - (_e381 * _e383)), _e387, ((_e388 * _e390) + (_e392 * _e394)));
    let _e398 = (*pitch_2);
    param_51 = _e398;
    let _e399 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_50), (&param_51));
    return _e399;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e366 = (*face_1);
    let _e367 = (*layer_2);
    let _e372 = (*grid);
    let _e374 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e366 + vec2<f32>(0f, (6f + (8f * _e367)))) / _e372), 0f);
    return _e374.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e370 = (*roughness_1);
    row = (_e370 * 5f);
    let _e372 = (*face_2);
    let _e373 = row;
    let _e375 = (*layer_3);
    lo_2 = (_e372 + vec2<f32>(0f, (floor(_e373) + (8f * _e375))));
    let _e380 = (*face_2);
    let _e381 = row;
    let _e383 = (*layer_3);
    hi_2 = (_e380 + vec2<f32>(0f, (ceil(_e381) + (8f * _e383))));
    let _e388 = lo_2;
    let _e389 = (*grid_1);
    let _e391 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e388 / _e389), 0f);
    let _e393 = hi_2;
    let _e394 = (*grid_1);
    let _e396 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e393 / _e394), 0f);
    let _e398 = row;
    return mix(_e391.xyz, _e396.xyz, vec3(fract(_e398)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_10: vec3<f32>;

    let _e373 = (*i_3);
    let _e378 = unnamed.reflectionData[(4i + (2i * _e373))];
    center_1 = _e378.xyz;
    let _e380 = (*i_3);
    let _e385 = unnamed.reflectionData[(5i + (2i * _e380))];
    extents = _e385.xyz;
    let _e387 = center_1;
    let _e388 = extents;
    let _e390 = (*p_9);
    low = ((_e387 - _e388) - _e390);
    let _e392 = center_1;
    let _e393 = extents;
    let _e395 = (*p_9);
    high = ((_e392 + _e393) - _e395);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e397 = axis;
        if (_e397 < 3i) {
            let _e399 = axis;
            let _e401 = (*r)[_e399];
            if (abs(_e401) >= 0.000001f) {
                let _e404 = t_2;
                let _e405 = axis;
                let _e407 = low[_e405];
                let _e408 = axis;
                let _e410 = (*r)[_e408];
                let _e412 = axis;
                let _e414 = high[_e412];
                let _e415 = axis;
                let _e417 = (*r)[_e415];
                t_2 = min(_e404, max((_e407 / _e410), (_e414 / _e417)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e421 = axis;
            axis = (_e421 + 1i);
        }
    }
    let _e423 = t_2;
    if (_e423 < 100000000000000000000000000000f) {
        let _e425 = (*p_9);
        let _e426 = (*r);
        let _e427 = t_2;
        let _e431 = center_1;
        local_10 = ((_e425 + (_e426 * max(_e427, 0f))) - _e431);
    } else {
        let _e433 = (*r);
        local_10 = _e433;
    }
    let _e434 = local_10;
    return _e434;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_11: f32;

    let _e370 = (*i_4);
    let _e375 = unnamed.reflectionData[(4i + (2i * _e370))];
    shape = _e375;
    let _e376 = (*i_4);
    let _e381 = unnamed.reflectionData[(5i + (2i * _e376))];
    size_2 = _e381;
    let _e382 = size_2;
    let _e384 = (*p_10);
    let _e385 = shape;
    inside_1 = (_e382.xyz - abs((_e384 - _e385.xyz)));
    let _e391 = inside_1[0u];
    let _e393 = inside_1[1u];
    let _e395 = inside_1[2u];
    margin = min(_e391, min(_e393, _e395));
    let _e398 = margin;
    if (_e398 <= 0f) {
        return 0f;
    }
    let _e401 = shape[3u];
    if (_e401 > 0f) {
        let _e403 = margin;
        let _e405 = shape[3u];
        local_11 = min((_e403 / _e405), 1f);
    } else {
        local_11 = 1f;
    }
    let _e408 = local_11;
    return _e408;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3936_: bool;

    phi_3936_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e367 = unnamed.reflectionData[3i][0u];
        phi_3936_ = (_e367 < 0.5f);
    }
    let _e370 = phi_3936_;
    if _e370 {
        return 1f;
    }
    let _e371 = gl_FragCoord_1;
    let _e374 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e371.xy), 0i);
    return _e374.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e365 = (*ndc_3);
    uv_4 = ((_e365.xy * 0.5f) + vec2(0.5f));
    let _e371 = uv_4[1u];
    uv_4[1u] = (1f - _e371);
    let _e374 = uv_4;
    return _e374;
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
    var t_3: f32;
    var q_4: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_4: f32;
    var param_52: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_5: f32;
    var param_53: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_54: vec3<f32>;
    var d_6: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_55: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_56: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3340_: bool;
    var phi_3347_: bool;
    var phi_3355_: bool;
    var phi_3362_: bool;
    var phi_3467_: bool;
    var phi_3488_: bool;

    let _e418 = unnamed.reflectionData[0i];
    settings = _e418;
    let _e421 = unnamed.reflectionData[1i];
    history = _e421;
    phi_3340_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e426 = unnamed.reflectionData[3i][1u];
        phi_3340_ = (_e426 < 0.5f);
    }
    let _e429 = phi_3340_;
    phi_3347_ = _e429;
    if !(_e429) {
        let _e432 = history[2u];
        phi_3347_ = (_e432 < 0.5f);
    }
    let _e435 = phi_3347_;
    phi_3355_ = _e435;
    if !(_e435) {
        let _e437 = (*roughness_2);
        let _e439 = history[0u];
        phi_3355_ = (_e437 >= _e439);
    }
    let _e442 = phi_3355_;
    phi_3362_ = _e442;
    if !(_e442) {
        let _e445 = settings[0u];
        phi_3362_ = (_e445 <= 0f);
    }
    let _e448 = phi_3362_;
    if _e448 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e449 = (*v_3);
    let _e451 = (*n_7);
    r_1 = reflect(-(_e449), _e451);
    let _e454 = settings[1u];
    reach_2 = _e454;
    let _e456 = settings[3u];
    thickness = _e456;
    let _e458 = settings[2u];
    steps = i32(_e458);
    let _e461 = unnamed_1.camera;
    let _e463 = world_1;
    eyeDistance = distance(_e461.xyz, _e463);
    let _e465 = world_1;
    let _e466 = (*n_7);
    let _e467 = eyeDistance;
    start_1 = (_e465 + (_e466 * max(0.01f, (0.002f * _e467))));
    last = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e472 = k_2;
        if (_e472 <= 64i) {
            let _e474 = k_2;
            let _e475 = steps;
            if (_e474 > _e475) {
                break;
            }
            let _e477 = k_2;
            let _e479 = steps;
            f_2 = (f32(_e477) / f32(_e479));
            let _e482 = reach_2;
            let _e483 = f_2;
            let _e485 = f_2;
            t_3 = ((_e482 * _e483) * _e485);
            let _e487 = start_1;
            let _e488 = r_1;
            let _e489 = t_3;
            q_4 = (_e487 + (_e488 * _e489));
            let _e494 = unnamed.reflectionMatrices[0i];
            let _e495 = q_4;
            clip_1 = (_e494 * vec4<f32>(_e495.x, _e495.y, _e495.z, 1f));
            let _e502 = clip_1[3u];
            if (_e502 <= 0f) {
                break;
            }
            let _e504 = clip_1;
            let _e507 = clip_1[3u];
            ndc_4 = (_e504.xyz / vec3(_e507));
            let _e510 = ndc_4;
            let _e514 = any((abs(_e510.xy) > vec2<f32>(1f, 1f)));
            phi_3467_ = _e514;
            if !(_e514) {
                let _e517 = ndc_4[2u];
                phi_3467_ = (_e517 > 1f);
            }
            let _e520 = phi_3467_;
            if _e520 {
                break;
            }
            let _e521 = ndc_4;
            param_52 = _e521;
            let _e522 = historyUV_u0028_vf3_u003b((&param_52));
            let _e523 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e522, 0f);
            d_4 = _e523.x;
            let _e525 = d_4;
            let _e526 = (_e525 < 0.9999998f);
            phi_3488_ = _e526;
            if _e526 {
                let _e527 = d_4;
                let _e529 = ndc_4[2u];
                phi_3488_ = (_e527 < _e529);
            }
            let _e532 = phi_3488_;
            if _e532 {
                let _e535 = unnamed.reflectionMatrices[1i];
                let _e536 = ndc_4;
                let _e537 = _e536.xy;
                let _e538 = d_4;
                h_1 = (_e535 * vec4<f32>(_e537.x, _e537.y, _e538, 1f));
                let _e544 = unnamed_1.camera;
                let _e546 = q_4;
                let _e549 = unnamed_1.camera;
                let _e551 = h_1;
                let _e554 = h_1[3u];
                gap_2 = (distance(_e544.xyz, _e546) - distance(_e549.xyz, (_e551.xyz / vec3(_e554))));
                let _e559 = gap_2;
                let _e560 = thickness;
                let _e561 = t_3;
                let _e562 = last;
                if (_e559 < (_e560 + (_e561 - _e562))) {
                    let _e566 = t_3;
                    found = _e566;
                    break;
                }
            }
            let _e567 = t_3;
            last = _e567;
            continue;
        } else {
            break;
        }
        continuing {
            let _e568 = k_2;
            k_2 = (_e568 + 1i);
        }
    }
    let _e570 = found;
    if (_e570 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e572 = last;
    lo_3 = _e572;
    let _e573 = found;
    hi_3 = _e573;
    k_3 = 0i;
    loop {
        let _e574 = k_3;
        if (_e574 < 6i) {
            let _e576 = lo_3;
            let _e577 = hi_3;
            mid = (0.5f * (_e576 + _e577));
            let _e582 = unnamed.reflectionMatrices[0i];
            let _e583 = start_1;
            let _e584 = r_1;
            let _e585 = mid;
            let _e587 = (_e583 + (_e584 * _e585));
            clip_2 = (_e582 * vec4<f32>(_e587.x, _e587.y, _e587.z, 1f));
            let _e593 = clip_2;
            let _e596 = clip_2[3u];
            ndc_5 = (_e593.xyz / vec3(_e596));
            let _e599 = ndc_5;
            param_53 = _e599;
            let _e600 = historyUV_u0028_vf3_u003b((&param_53));
            let _e601 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e600, 0f);
            d_5 = _e601.x;
            let _e603 = d_5;
            let _e605 = ndc_5[2u];
            if (_e603 < _e605) {
                let _e607 = mid;
                hi_3 = _e607;
            } else {
                let _e608 = mid;
                lo_3 = _e608;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e609 = k_3;
            k_3 = (_e609 + 1i);
        }
    }
    let _e613 = unnamed.reflectionMatrices[0i];
    let _e614 = start_1;
    let _e615 = r_1;
    let _e616 = hi_3;
    let _e618 = (_e614 + (_e615 * _e616));
    clip_3 = (_e613 * vec4<f32>(_e618.x, _e618.y, _e618.z, 1f));
    let _e624 = clip_3;
    let _e627 = clip_3[3u];
    ndc_6 = (_e624.xyz / vec3(_e627));
    let _e630 = ndc_6;
    param_54 = _e630;
    let _e631 = historyUV_u0028_vf3_u003b((&param_54));
    uv_5 = _e631;
    let _e632 = uv_5;
    let _e633 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e632, 0f);
    d_6 = _e633.x;
    let _e635 = d_6;
    if (_e635 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e639 = unnamed.reflectionMatrices[1i];
    let _e640 = ndc_6;
    let _e641 = _e640.xy;
    let _e642 = d_6;
    h_2 = (_e639 * vec4<f32>(_e641.x, _e641.y, _e642, 1f));
    let _e647 = h_2;
    let _e650 = h_2[3u];
    hit_2 = (_e647.xyz / vec3(_e650));
    let _e655 = unnamed.reflectionMatrices[2i];
    let _e656 = hit_2;
    before = (_e655 * vec4<f32>(_e656.x, _e656.y, _e656.z, 1f));
    let _e663 = before[3u];
    if (_e663 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e665 = before;
    let _e668 = before[3u];
    previous_1 = (_e665.xyz / vec3(_e668));
    let _e671 = previous_1;
    if any((abs(_e671.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e676 = previous_1;
    param_55 = _e676;
    let _e677 = historyUV_u0028_vf3_u003b((&param_55));
    back = _e677;
    let _e678 = back;
    let _e679 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e678, 0f);
    pd = _e679.x;
    let _e681 = pd;
    if (_e681 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e685 = unnamed.reflectionMatrices[3i];
    let _e686 = previous_1;
    let _e687 = _e686.xy;
    let _e688 = pd;
    ph = (_e685 * vec4<f32>(_e687.x, _e687.y, _e688, 1f));
    let _e693 = thickness;
    let _e696 = unnamed_1.camera;
    let _e698 = hit_2;
    tolerance = max((0.5f * _e693), (0.02f * distance(_e696.xyz, _e698)));
    let _e702 = ph;
    let _e705 = ph[3u];
    let _e708 = hit_2;
    let _e710 = tolerance;
    if (distance((_e702.xyz / vec3(_e705)), _e708) > _e710) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e712 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e712));
    let _e715 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e715));
    let _e720 = back;
    let _e721 = size_3;
    let _e724 = limit_1;
    let _e726 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e720, (vec2(0.5f) / _e721), _e724), 0f);
    c_8 = _e726.xyz;
    let _e728 = (*roughness_2);
    let _e729 = (*roughness_2);
    let _e731 = hi_3;
    let _e734 = unnamed_1.camera;
    let _e736 = hit_2;
    spread = min((((_e728 * _e729) * _e731) / max(distance(_e734.xyz, _e736), 0.1f)), 0.05f);
    let _e741 = spread;
    let _e743 = size_3[1u];
    if ((_e741 * _e743) >= 1f) {
        let _e746 = spread;
        let _e748 = size_3[1u];
        let _e751 = size_3[0u];
        let _e753 = spread;
        o = vec2<f32>(((_e746 * _e748) / _e751), _e753);
        let _e755 = back;
        let _e756 = o;
        let _e758 = size_3;
        let _e761 = limit_1;
        let _e763 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e755 + _e756), (vec2(0.5f) / _e758), _e761), 0f);
        let _e765 = c_8;
        c_8 = (_e765 + _e763.xyz);
        let _e767 = back;
        let _e768 = o;
        let _e770 = size_3;
        let _e773 = limit_1;
        let _e775 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e767 - _e768), (vec2(0.5f) / _e770), _e773), 0f);
        let _e777 = c_8;
        c_8 = (_e777 + _e775.xyz);
        let _e779 = back;
        let _e781 = o[0u];
        let _e783 = o[1u];
        let _e787 = size_3;
        let _e790 = limit_1;
        let _e792 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e779 + vec2<f32>(_e781, -(_e783))), (vec2(0.5f) / _e787), _e790), 0f);
        let _e794 = c_8;
        c_8 = (_e794 + _e792.xyz);
        let _e796 = back;
        let _e798 = o[0u];
        let _e801 = o[1u];
        let _e804 = size_3;
        let _e807 = limit_1;
        let _e809 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e796 + vec2<f32>(-(_e798), _e801)), (vec2(0.5f) / _e804), _e807), 0f);
        let _e811 = c_8;
        c_8 = (_e811 + _e809.xyz);
        let _e813 = c_8;
        c_8 = (_e813 * 0.2f);
    }
    let _e816 = surfaceMode[1u];
    if (_e816 < 0.5f) {
        let _e818 = c_8;
        param_56 = _e818;
        let _e819 = srgbToLinear_u0028_vf3_u003b((&param_56));
        c_8 = _e819;
    }
    let _e822 = unnamed_1.sun[3u];
    let _e824 = c_8;
    c_8 = (_e824 / vec3(max(_e822, 0.000001f)));
    let _e827 = uv_5;
    let _e828 = uv_5;
    let _e832 = back;
    let _e833 = back;
    edge_2 = min(min(_e827, (vec2(1f) - _e828)), min(_e832, (vec2(1f) - _e833)));
    let _e839 = edge_2[0u];
    let _e841 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e839, _e841));
    let _e844 = hi_3;
    let _e845 = reach_2;
    let _e849 = confidence;
    confidence = (_e849 * (1f - smoothstep(0.75f, 1f, (_e844 / _e845))));
    let _e852 = history[0u];
    let _e855 = history[0u];
    let _e856 = (*roughness_2);
    let _e859 = confidence;
    confidence = (_e859 * (1f - smoothstep((0.7f * _e852), _e855, _e856)));
    let _e861 = r_1;
    let _e862 = (*v_3);
    let _e866 = confidence;
    confidence = (_e866 * (1f - smoothstep(0.55f, 0.9f, dot(_e861, _e862))));
    let _e868 = c_8;
    let _e869 = max(_e868, vec3<f32>(0f, 0f, 0f));
    let _e870 = confidence;
    let _e872 = settings[0u];
    return vec4<f32>(_e869.x, _e869.y, _e869.z, (_e870 * _e872));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: f32;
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
    var param_60: i32;
    var param_61: vec3<f32>;
    var scale: f32;
    var param_62: i32;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: f32;
    var param_67: vec2<f32>;
    var param_68: f32;
    var param_69: f32;
    var param_70: vec2<f32>;
    var param_71: vec3<f32>;
    var param_72: f32;
    var param_73: vec2<f32>;
    var param_74: f32;
    var param_75: vec2<f32>;
    var param_76: vec3<f32>;
    var param_77: f32;
    var param_78: vec2<f32>;
    var param_79: f32;
    var param_80: f32;
    var param_81: vec2<f32>;
    var param_82: vec3<f32>;
    var param_83: f32;
    var param_84: vec2<f32>;
    var param_85: f32;
    var param_86: vec2<f32>;
    var lut: vec2<f32>;
    var param_87: vec2<f32>;
    var param_88: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_3: vec3<f32>;

    let _e429 = unnamed.localLights[0i][1u];
    intensity = _e429;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e430 = (*n_8);
    param_57 = _e430;
    let _e431 = (*v_4);
    param_58 = _e431;
    let _e432 = (*roughness_3);
    param_59 = _e432;
    let _e433 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59));
    traced = _e433;
    let _e434 = screenOcclusion_u0028_();
    let _e435 = (*ao_1);
    (*ao_1) = (_e435 * _e434);
    let _e437 = intensity;
    if (_e437 < 0f) {
        let _e439 = (*base_2);
        let _e441 = (*metallic_1);
        ambient = ((_e439 * 0.12f) * (1f - _e441));
        let _e445 = traced[3u];
        if (_e445 > 0f) {
            let _e447 = (*n_8);
            let _e448 = (*v_4);
            nv = clamp(dot(_e447, _e448), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e451 = (*roughness_3);
            let _e452 = c0_;
            let _e454 = c1_;
            q_5 = ((_e452 * _e451) + _e454);
            let _e457 = q_5[0u];
            let _e459 = q_5[0u];
            let _e461 = nv;
            let _e466 = q_5[0u];
            let _e469 = q_5[1u];
            a004_ = ((min((_e457 * _e459), exp2((-9.28f * _e461))) * _e466) + _e469);
            let _e471 = a004_;
            let _e473 = q_5;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e471) + _e473.zw);
            let _e476 = traced;
            let _e479 = traced[3u];
            let _e481 = (*base_2);
            let _e482 = (*metallic_1);
            let _e486 = ab[0u];
            let _e489 = ab[1u];
            let _e493 = (*ao_1);
            (*reflection_1) = (((_e476.xyz * _e479) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e481, vec3(_e482)) * _e486) + vec3(_e489))) * _e493);
        }
        let _e495 = ambient;
        let _e496 = (*ao_1);
        let _e498 = (*reflection_1);
        return ((_e495 * _e496) + _e498);
    }
    let _e503 = unnamed.reflectionData[2i][1u];
    layers = max(_e503, 1f);
    let _e505 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e505));
    let _e508 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e508).x) / 6f);
    let _e513 = (*v_4);
    let _e515 = (*n_8);
    r_2 = reflect(-(_e513), _e515);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e520 = unnamed.reflectionData[2i][0u];
    probes = i32(_e520);
    if NO_PROBES {
        probes = 0i;
    }
    i_5 = 0i;
    loop {
        let _e522 = i_5;
        if (_e522 < 4i) {
            let _e524 = i_5;
            let _e525 = probes;
            let _e527 = rest;
            if ((_e524 >= _e525) || (_e527 <= 0f)) {
                break;
            }
            let _e530 = i_5;
            param_60 = _e530;
            let _e531 = world_1;
            param_61 = _e531;
            let _e532 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_60), (&param_61));
            let _e533 = rest;
            w = min(_e532, _e533);
            let _e535 = w;
            if (_e535 <= 0f) {
                continue;
            }
            let _e537 = w;
            let _e538 = i_5;
            let _e544 = unnamed.reflectionData[(5i + (2i * _e538))][3u];
            scale = (_e537 * _e544);
            let _e546 = scale;
            let _e547 = i_5;
            param_62 = _e547;
            let _e548 = world_1;
            param_63 = _e548;
            let _e549 = r_2;
            param_64 = _e549;
            let _e550 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_62), (&param_63), (&param_64));
            param_65 = _e550;
            let _e551 = pitch_3;
            param_66 = _e551;
            let _e552 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_65), (&param_66));
            let _e553 = i_5;
            param_67 = _e552;
            param_68 = f32((_e553 + 1i));
            let _e556 = (*roughness_3);
            param_69 = _e556;
            let _e557 = grid_2;
            param_70 = _e557;
            let _e558 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70));
            let _e560 = prefiltered;
            prefiltered = (_e560 + (_e558 * _e546));
            let _e562 = scale;
            let _e563 = (*n_8);
            param_71 = _e563;
            let _e564 = pitch_3;
            param_72 = _e564;
            let _e565 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e566 = i_5;
            param_73 = _e565;
            param_74 = f32((_e566 + 1i));
            let _e569 = grid_2;
            param_75 = _e569;
            let _e570 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75));
            let _e572 = irradianceOverPi;
            irradianceOverPi = (_e572 + (_e570 * _e562));
            let _e574 = w;
            let _e575 = rest;
            rest = (_e575 - _e574);
            continue;
        } else {
            break;
        }
        continuing {
            let _e577 = i_5;
            i_5 = (_e577 + 1i);
        }
    }
    let _e579 = rest;
    if (_e579 > 0f) {
        let _e581 = rest;
        let _e582 = intensity;
        let _e584 = r_2;
        param_76 = _e584;
        let _e585 = pitch_3;
        param_77 = _e585;
        let _e586 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_76), (&param_77));
        param_78 = _e586;
        param_79 = 0f;
        let _e587 = (*roughness_3);
        param_80 = _e587;
        let _e588 = grid_2;
        param_81 = _e588;
        let _e589 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_78), (&param_79), (&param_80), (&param_81));
        let _e591 = prefiltered;
        prefiltered = (_e591 + (_e589 * (_e581 * _e582)));
        let _e593 = rest;
        let _e594 = intensity;
        let _e596 = (*n_8);
        param_82 = _e596;
        let _e597 = pitch_3;
        param_83 = _e597;
        let _e598 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e598;
        param_85 = 0f;
        let _e599 = grid_2;
        param_86 = _e599;
        let _e600 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86));
        let _e602 = irradianceOverPi;
        irradianceOverPi = (_e602 + (_e600 * (_e593 * _e594)));
    }
    let _e604 = prefiltered;
    let _e605 = traced;
    let _e608 = traced[3u];
    prefiltered = mix(_e604, _e605.xyz, vec3(_e608));
    let _e611 = (*n_8);
    let _e612 = (*v_4);
    let _e615 = (*roughness_3);
    param_87 = vec2<f32>(clamp(dot(_e611, _e612), 0f, 1f), _e615);
    let _e617 = pitch_3;
    param_88 = _e617;
    let _e618 = innerTile_u0028_vf2_u003b_f1_u003b((&param_87), (&param_88));
    lut = _e618;
    let _e619 = lut;
    let _e621 = grid_2;
    let _e623 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e619 + vec2<f32>(0f, 7f)) / _e621), 0f);
    ab_1 = _e623.xy;
    let _e625 = (*base_2);
    let _e626 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e625, vec3(_e626));
    let _e629 = f0_;
    let _e631 = ab_1[0u];
    let _e634 = ab_1[1u];
    f_3 = ((_e629 * _e631) + vec3(_e634));
    let _e637 = (*ao_1);
    let _e638 = prefiltered;
    let _e640 = f_3;
    (*reflection_1) = ((_e638 * _e637) * _e640);
    let _e642 = (*reflection_1);
    let _e643 = (*ao_1);
    let _e644 = irradianceOverPi;
    let _e646 = (*base_2);
    let _e648 = (*metallic_1);
    let _e651 = f_3;
    return (_e642 + ((((_e644 * _e643) * _e646) * (1f - _e648)) * (vec3(1f) - _e651)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_5: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_12: vec3<f32>;

    let _e367 = (*v_5);
    let _e368 = (*v_5);
    length2_ = dot(_e367, _e368);
    let _e370 = length2_;
    if (_e370 > 0.00000000000000000001f) {
        let _e372 = (*v_5);
        let _e373 = length2_;
        local_12 = (_e372 * inverseSqrt(_e373));
    } else {
        let _e376 = (*fallback);
        local_12 = _e376;
    }
    let _e377 = local_12;
    return _e377;
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_13: i32;
    var param_91: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_11: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_1: vec2<f32>;
    var first: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_4: vec2<f32>;
    var z_2: f32;
    var a_3: f32;
    var b_2: f32;
    var c_9: f32;
    var d_7: f32;
    var phi_2447_: bool;
    var phi_2458_: bool;

    let _e394 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e394));
    let _e397 = size_4;
    tile = (_e397 / vec2<f32>(6f, 4f));
    let _e399 = (*distanceToLight);
    let _e402 = tile[0u];
    footprint = ((2f * _e399) / _e402);
    let _e404 = (*spot);
    if _e404 {
        let _e405 = (*outerCos);
        let _e406 = (*outerCos);
        let _e411 = (*outerCos);
        let _e415 = footprint;
        footprint = (_e415 * min(1f, (sqrt(max(0f, (1f - (_e405 * _e406)))) / max(0.001f, _e411))));
    }
    let _e417 = surfaceNormal_1;
    param_89 = _e417;
    param_90 = vec3<f32>(0f, 1f, 0f);
    let _e418 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    normal = _e418;
    let _e419 = normal;
    let _e420 = (*l_3);
    nl = dot(_e419, _e420);
    let _e422 = nl;
    if (_e422 < 0f) {
        let _e424 = normal;
        normal = -(_e424);
    }
    let _e426 = world_1;
    let _e427 = footprint;
    let _e428 = normal;
    let _e429 = nl;
    let _e430 = nl;
    let _e436 = (*l_3);
    receiver = (_e426 + (((_e428 * sqrt(max(0f, (1f - (_e429 * _e430))))) + (_e436 * 0.125f)) * _e427));
    let _e441 = (*spot);
    if _e441 {
        local_13 = 0i;
    } else {
        let _e442 = receiver;
        let _e443 = (*position);
        param_91 = (_e442 - _e443);
        let _e445 = pointFace_u0028_vf3_u003b((&param_91));
        local_13 = _e445;
    }
    let _e446 = local_13;
    face_3 = _e446;
    let _e447 = (*slot);
    let _e449 = face_3;
    let _e453 = unnamed.localMatrices[((6i * _e447) + _e449)];
    let _e454 = receiver;
    clip_4 = (_e453 * vec4<f32>(_e454.x, _e454.y, _e454.z, 1f));
    let _e461 = clip_4[3u];
    if (_e461 <= 0f) {
        return 1f;
    }
    let _e463 = clip_4;
    let _e466 = clip_4[3u];
    p_11 = (_e463.xyz / vec3(_e466));
    let _e470 = p_11[2u];
    let _e471 = (_e470 < 0f);
    phi_2447_ = _e471;
    if !(_e471) {
        let _e474 = p_11[2u];
        phi_2447_ = (_e474 > 1f);
    }
    let _e477 = phi_2447_;
    phi_2458_ = _e477;
    if !(_e477) {
        let _e479 = p_11;
        phi_2458_ = any((abs(_e479.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e485 = phi_2458_;
    if _e485 {
        return 1f;
    }
    let _e486 = p_11;
    uv_6 = ((_e486.xy * 0.5f) + vec2(0.5f));
    let _e492 = uv_6[1u];
    uv_6[1u] = (1f - _e492);
    let _e495 = uv_6;
    let _e496 = tile;
    texel_1 = ((_e495 * _e496) - vec2(0.5f));
    let _e500 = texel_1;
    first = (floor(_e500) + vec2(0.5f));
    let _e504 = tile;
    let _e505 = face_3;
    let _e507 = (*slot);
    origin_1 = (_e504 * vec2<f32>(f32(_e505), f32(_e507)));
    let _e511 = origin_1;
    let _e512 = first;
    let _e513 = tile;
    let _e518 = size_4;
    lo_4 = ((_e511 + clamp(_e512, vec2<f32>(0.5f, 0.5f), (_e513 - vec2(0.5f)))) / _e518);
    let _e520 = origin_1;
    let _e521 = first;
    let _e524 = tile;
    let _e529 = size_4;
    hi_4 = ((_e520 + clamp((_e521 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e524 - vec2(0.5f)))) / _e529);
    let _e531 = texel_1;
    f_4 = fract(_e531);
    let _e534 = p_11[2u];
    z_2 = (_e534 - 0.0000005f);
    let _e536 = z_2;
    let _e537 = lo_4;
    let _e538 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e537, 0f);
    a_3 = step(_e536, _e538.x);
    let _e541 = z_2;
    let _e543 = hi_4[0u];
    let _e545 = lo_4[1u];
    let _e547 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e543, _e545), 0f);
    b_2 = step(_e541, _e547.x);
    let _e550 = z_2;
    let _e552 = lo_4[0u];
    let _e554 = hi_4[1u];
    let _e556 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e552, _e554), 0f);
    c_9 = step(_e550, _e556.x);
    let _e559 = z_2;
    let _e560 = hi_4;
    let _e561 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e560, 0f);
    d_7 = step(_e559, _e561.x);
    let _e564 = a_3;
    let _e565 = b_2;
    let _e567 = f_4[0u];
    let _e569 = c_9;
    let _e570 = d_7;
    let _e572 = f_4[0u];
    let _e575 = f_4[1u];
    return mix(mix(_e564, _e565, _e567), mix(_e569, _e570, _e572), _e575);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e364 = (*index);
    let _e366 = (*index);
    let _e370 = textureLoad(localLightDataTexture, vec2<i32>((_e364 & 255i), (_e366 >> u32(8i))), 0i);
    return _e370;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_92: vec3<f32>;
    var param_93: vec3<f32>;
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
    var local_14: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e386 = (*v_6);
    let _e387 = (*l_4);
    param_92 = (_e386 + _e387);
    let _e389 = (*n_9);
    param_93 = _e389;
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_92), (&param_93));
    h_3 = _e390;
    let _e391 = (*n_9);
    let _e392 = (*l_4);
    nl_1 = clamp(dot(_e391, _e392), 0f, 1f);
    let _e395 = (*n_9);
    let _e396 = (*v_6);
    nv_1 = clamp(dot(_e395, _e396), 0f, 1f);
    let _e399 = (*n_9);
    let _e400 = h_3;
    nh = clamp(dot(_e399, _e400), 0f, 1f);
    let _e403 = (*v_6);
    let _e404 = h_3;
    vh = clamp(dot(_e403, _e404), 0f, 1f);
    let _e407 = (*roughness_4);
    let _e408 = (*roughness_4);
    alpha = (_e407 * _e408);
    let _e410 = alpha;
    let _e411 = alpha;
    a2_ = (_e410 * _e411);
    let _e413 = nh;
    let _e414 = nh;
    let _e417 = a2_;
    let _e418 = nh;
    let _e420 = nh;
    f_5 = ((1f - (_e413 * _e414)) + ((_e417 * _e418) * _e420));
    let _e423 = a2_;
    let _e424 = f_5;
    let _e426 = f_5;
    distribution = (_e423 / ((3.1415927f * _e424) * _e426));
    let _e429 = nl_1;
    let _e430 = nv_1;
    let _e431 = nv_1;
    let _e433 = a2_;
    let _e436 = a2_;
    let _e440 = nv_1;
    let _e441 = nl_1;
    let _e442 = nl_1;
    let _e444 = a2_;
    let _e447 = a2_;
    smith = ((_e429 * sqrt((((_e430 * _e431) * (1f - _e433)) + _e436))) + (_e440 * sqrt((((_e441 * _e442) * (1f - _e444)) + _e447))));
    let _e452 = smith;
    if (_e452 > 0f) {
        let _e454 = distribution;
        let _e455 = smith;
        local_14 = (_e454 * (0.5f / _e455));
    } else {
        local_14 = 0f;
    }
    let _e458 = local_14;
    specular = _e458;
    let _e459 = vh;
    schlick = pow((1f - _e459), 5f);
    let _e462 = (*base_3);
    let _e465 = specular;
    let _e467 = schlick;
    dielectric = mix((_e462 / vec3(3.1415927f)), vec3(_e465), vec3((0.04f + (0.96f * _e467))));
    let _e472 = (*base_3);
    let _e473 = schlick;
    let _e476 = specular;
    metal = (mix(_e472, vec3<f32>(1f, 1f, 1f), vec3(_e473)) * _e476);
    let _e478 = nl_1;
    let _e480 = dielectric;
    let _e481 = metal;
    let _e482 = (*metallic_2);
    return (mix(_e480, _e481, vec3(_e482)) * (3.1415927f * _e478));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_12: vec2<f32>;
    var cell: vec2<f32>;
    var seed: f32;
    var param_94: vec2<f32>;
    var center_2: vec2<f32>;
    var param_95: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_15: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e379 = layer_4;
        if (_e379 < 2i) {
            let _e381 = (*xz_1);
            let _e383 = layer_4;
            let _e386 = layer_4;
            p_12 = ((_e381 * 3.1f) + vec2<f32>((f32(_e383) * 17.3f), (f32(_e386) * 7.9f)));
            let _e391 = p_12;
            cell = floor(_e391);
            let _e393 = cell;
            let _e394 = layer_4;
            param_94 = (_e393 + vec2((f32(_e394) * 31f)));
            let _e399 = hash21_u0028_vf2_u003b((&param_94));
            seed = _e399;
            let _e400 = cell;
            let _e403 = seed;
            let _e404 = cell;
            param_95 = (_e404 + vec2(5.7f));
            let _e407 = hash21_u0028_vf2_u003b((&param_95));
            center_2 = ((_e400 + vec2(0.25f)) + (vec2<f32>(_e403, _e407) * 0.5f));
            let _e411 = (*time_2);
            let _e413 = seed;
            age = fract(((_e411 * 1.1f) + (_e413 * 7.3f)));
            let _e417 = p_12;
            let _e418 = center_2;
            d_8 = (_e417 - _e418);
            let _e420 = d_8;
            r_3 = length(_e420);
            let _e422 = r_3;
            let _e423 = age;
            ring = (_e422 - (_e423 * 0.45f));
            let _e426 = ring;
            let _e429 = ring;
            let _e431 = ring;
            let _e436 = age;
            wave = ((sin((_e426 * 42f)) * exp(((-(_e429) * _e431) * 160f))) * (1f - _e436));
            let _e439 = r_3;
            if (_e439 > 0.0001f) {
                let _e441 = d_8;
                let _e442 = r_3;
                let _e445 = wave;
                local_15 = ((_e441 / vec2(_e442)) * _e445);
            } else {
                local_15 = vec2<f32>(0f, 0f);
            }
            let _e447 = local_15;
            let _e448 = slope_1;
            slope_1 = (_e448 + _e447);
            continue;
        } else {
            break;
        }
        continuing {
            let _e450 = layer_4;
            layer_4 = (_e450 + 1i);
        }
    }
    let _e452 = slope_1;
    return (_e452 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_96: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_97: vec2<f32>;
    var param_98: vec2<f32>;
    var param_99: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_16: vec2<f32>;
    var param_100: vec2<f32>;
    var param_101: f32;
    var lying: f32;
    var param_102: vec2<f32>;

    let _e389 = world_1;
    param_96 = _e389;
    let _e390 = shelterCover_u0028_vf3_u003b((&param_96));
    cover_2 = _e390;
    let _e394 = unnamed.weatherData[0i][0u];
    let _e398 = unnamed.weatherData[1i][0u];
    let _e399 = cover_2;
    wet = mix(_e394, _e398, _e399);
    let _e404 = unnamed.weatherData[0i][2u];
    let _e408 = unnamed.weatherData[1i][1u];
    let _e409 = cover_2;
    snow = mix(_e404, _e408, _e409);
    let _e414 = unnamed.weatherData[0i][1u];
    let _e415 = cover_2;
    puddles = (_e414 * (1f - _e415));
    let _e421 = unnamed.weatherData[0i][3u];
    let _e422 = cover_2;
    rain = (_e421 * (1f - _e422));
    let _e426 = (*geometric)[1u];
    up_1 = clamp(_e426, 0f, 1f);
    let _e428 = world_1;
    let _e433 = unnamed.weatherData[2i][3u];
    xz_2 = (_e428.xz / vec2(max(_e433, 0.001f)));
    let _e437 = xz_2;
    param_97 = _e437;
    let _e438 = noise2_u0028_vf2_u003b((&param_97));
    let _e440 = xz_2;
    param_98 = ((_e440 * 2.7f) + vec2(3.1f));
    let _e444 = noise2_u0028_vf2_u003b((&param_98));
    let _e447 = xz_2;
    param_99 = ((_e447 * 7.3f) + vec2(1.7f));
    let _e451 = noise2_u0028_vf2_u003b((&param_99));
    pattern = (((0.62f * _e438) + (0.26f * _e444)) + (0.12f * _e451));
    let _e454 = wet;
    if (_e454 > 0f) {
        let _e456 = wet;
        let _e457 = up_1;
        let _e461 = pattern;
        w_1 = ((_e456 * (0.45f + (0.55f * _e457))) * (0.85f + (0.3f * _e461)));
        let _e465 = w_1;
        w_1 = clamp(_e465, 0f, 1f);
        let _e467 = w_1;
        let _e469 = (*metallic_3);
        let _e473 = (*base_4);
        (*base_4) = (_e473 * (1f - ((0.5f * _e467) * (1f - _e469))));
        let _e475 = (*roughness_5);
        let _e476 = (*roughness_5);
        let _e478 = w_1;
        (*roughness_5) = mix(_e475, min(_e476, 0.12f), _e478);
    }
    let _e480 = puddles;
    let _e482 = up_1;
    if ((_e480 > 0f) && (_e482 > 0.9f)) {
        let _e485 = puddles;
        let _e488 = puddles;
        let _e491 = pattern;
        let _e494 = up_1;
        water = (smoothstep(((1f - _e485) - 0.04f), ((1f - _e488) + 0.04f), (1f - _e491)) * smoothstep(0.9f, 0.97f, _e494));
        let _e497 = water;
        let _e499 = (*metallic_3);
        let _e503 = (*base_4);
        (*base_4) = (_e503 * (1f - ((0.35f * _e497) * (1f - _e499))));
        let _e505 = (*metallic_3);
        let _e506 = water;
        (*metallic_3) = mix(_e505, 0f, _e506);
        let _e508 = (*roughness_5);
        let _e509 = water;
        (*roughness_5) = mix(_e508, 0.02f, _e509);
        let _e511 = (*ao_2);
        let _e512 = water;
        (*ao_2) = mix(_e511, 1f, _e512);
        let _e514 = rain;
        if (_e514 > 0f) {
            let _e516 = rain;
            let _e517 = world_1;
            param_100 = _e517.xz;
            let _e521 = unnamed_1.camera[3u];
            param_101 = _e521;
            let _e522 = ripples_u0028_vf2_u003b_f1_u003b((&param_100), (&param_101));
            local_16 = (_e522 * _e516);
        } else {
            local_16 = vec2<f32>(0f, 0f);
        }
        let _e524 = local_16;
        slope_2 = _e524;
        let _e525 = (*n_10);
        let _e527 = slope_2[0u];
        let _e530 = slope_2[1u];
        let _e534 = water;
        (*n_10) = normalize(mix(_e525, normalize(vec3<f32>(-(_e527), 1f, -(_e530))), vec3(_e534)));
    }
    let _e538 = snow;
    if (_e538 > 0f) {
        let _e540 = up_1;
        let _e542 = snow;
        let _e545 = snow;
        let _e548 = pattern;
        let _e551 = world_1;
        param_102 = (_e551.xz * 9.1f);
        let _e554 = noise2_u0028_vf2_u003b((&param_102));
        lying = (smoothstep(0.35f, 0.8f, _e540) * smoothstep(((1f - _e542) - 0.1f), ((1f - _e545) + 0.1f), ((1f - (0.5f * _e548)) - (0.5f * _e554))));
        let _e559 = (*base_4);
        let _e560 = lying;
        (*base_4) = mix(_e559, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e560));
        let _e563 = (*metallic_3);
        let _e564 = lying;
        (*metallic_3) = mix(_e563, 0f, _e564);
        let _e566 = (*roughness_5);
        let _e567 = lying;
        (*roughness_5) = mix(_e566, 0.7f, _e567);
        let _e569 = (*ao_2);
        let _e570 = lying;
        (*ao_2) = mix(_e569, 1f, _e570);
        let _e572 = (*n_10);
        let _e573 = (*geometric);
        let _e574 = lying;
        (*n_10) = normalize(mix(_e572, _e573, vec3(_e574)));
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
    var local_17: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;

    let _e378 = world_1;
    let _e379 = dpdx(_e378);
    dx = _e379;
    let _e380 = world_1;
    let _e381 = dpdy(_e380);
    dy = _e381;
    let _e382 = coord_1;
    let _e383 = dpdx(_e382);
    uvX = _e383;
    let _e384 = coord_1;
    let _e385 = dpdy(_e384);
    uvY = _e385;
    let _e387 = uvX[0u];
    let _e389 = uvY[1u];
    let _e392 = uvX[1u];
    let _e394 = uvY[0u];
    det_1 = ((_e387 * _e389) - (_e392 * _e394));
    let _e397 = det_1;
    let _e398 = det_1;
    let _e400 = uvX;
    let _e401 = uvX;
    let _e404 = uvY;
    let _e405 = uvY;
    if ((_e397 * _e398) <= ((0.0000000001f * dot(_e400, _e401)) * dot(_e404, _e405))) {
        let _e409 = (*n_11);
        return _e409;
    }
    let _e410 = dx;
    let _e412 = uvY[1u];
    let _e414 = dy;
    let _e416 = uvX[1u];
    let _e419 = det_1;
    du = (((_e410 * _e412) - (_e414 * _e416)) * sign(_e419));
    let _e422 = dy;
    let _e424 = uvX[0u];
    let _e426 = dx;
    let _e428 = uvY[0u];
    let _e431 = det_1;
    dv = (((_e422 * _e424) - (_e426 * _e428)) * sign(_e431));
    let _e434 = du;
    let _e435 = (*n_11);
    let _e436 = (*n_11);
    let _e437 = du;
    tangent = (_e434 - (_e435 * dot(_e436, _e437)));
    let _e441 = tangent;
    let _e442 = tangent;
    let _e444 = du;
    let _e445 = du;
    if (dot(_e441, _e442) <= (0.0000000001f * dot(_e444, _e445))) {
        let _e449 = (*n_11);
        return _e449;
    }
    let _e450 = tangent;
    tangent = normalize(_e450);
    let _e452 = (*n_11);
    let _e453 = tangent;
    bitangent = cross(_e452, _e453);
    let _e455 = bitangent;
    let _e456 = dv;
    handedness = dot(_e455, _e456);
    let _e458 = handedness;
    let _e459 = handedness;
    let _e461 = dv;
    let _e462 = dv;
    if ((_e458 * _e459) <= (0.0000000001f * dot(_e461, _e462))) {
        let _e466 = (*n_11);
        return _e466;
    }
    let _e467 = (*sampleRGB);
    local_17 = ((_e467 * 2f) - vec3(1f));
    let _e473 = unnamed_1.emissionNormal[3u];
    let _e474 = local_17;
    let _e476 = (_e474.xy * _e473);
    local_17[0u] = _e476.x;
    local_17[1u] = _e476.y;
    let _e481 = tangent;
    let _e483 = local_17[0u];
    let _e485 = bitangent;
    let _e486 = handedness;
    let _e490 = local_17[1u];
    let _e493 = (*n_11);
    let _e495 = local_17[2u];
    param_103 = (((_e481 * _e483) + ((_e485 * sign(_e486)) * _e490)) + (_e493 * _e495));
    let _e498 = (*n_11);
    param_104 = _e498;
    let _e499 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    return _e499;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_12: vec3<f32>;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_1: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: f32;
    var param_115: f32;
    var param_116: f32;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_7: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var l_5: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var shadow_1: f32;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec2<f32>;
    var direct_1: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: f32;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var first_1: i32;
    var count_3: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_2: vec2<i32>;
    var range: f32;
    var slice: i32;
    var local_18: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_135: i32;
    var entry: vec2<f32>;
    var local_19: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_6: i32;
    var param_136: i32;
    var offset_2: i32;
    var source: vec4<f32>;
    var param_137: i32;
    var intensity_1: vec4<f32>;
    var param_138: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_139: i32;
    var settings_1: vec4<f32>;
    var param_140: i32;
    var angle: f32;
    var param_141: i32;
    var param_142: bool;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: f32;
    var param_146: f32;
    var param_147: vec3<f32>;
    var param_148: f32;
    var param_149: f32;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: f32;
    var param_155: f32;
    var param_156: f32;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: f32;
    var param_162: f32;
    var param_163: vec3<f32>;
    var view_1: i32;
    var param_164: i32;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: f32;
    var radiance: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var phi_4534_: bool;

    let _e490 = unnamed_1.baseFactor;
    let _e491 = albedo_1;
    base_5 = (_e490 * _e491);
    let _e494 = unnamed_1.emissionNormal;
    emission = _e494.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e496 = surfaceNormal_1;
    param_105 = _e496;
    param_106 = vec3<f32>(0f, 1f, 0f);
    let _e497 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
    n_12 = _e497;
    let _e498 = world_1;
    let _e499 = dpdx(_e498);
    dpdx_4 = _e499;
    let _e500 = world_1;
    let _e501 = dpdy(_e500);
    dpdy_4 = _e501;
    let _e503 = gl_FragCoord_1[2u];
    let _e504 = dpdx(_e503);
    let _e506 = gl_FragCoord_1[2u];
    let _e507 = dpdy(_e506);
    depthSlope_2 = vec2<f32>(_e504, _e507);
    let _e510 = metalRoughOcclusion[3u];
    if (_e510 > 0.5f) {
        let _e512 = mapRegion;
        tile_1 = (_e512.zw * 0.5f);
        let _e515 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e515)));
        let _e520 = mapRegion;
        let _e522 = coord_1;
        let _e523 = tile_1;
        let _e525 = edge_3;
        let _e526 = edge_3;
        let _e527 = tile_1;
        let _e528 = edge_3;
        uv_7 = (_e520.xy + clamp((_e522 * _e523), _e525, max(_e526, (_e527 - _e528))));
        let _e533 = uv_7;
        let _e534 = textureSample(atlasTexture, atlasSampler, _e533);
        colorMap = _e534;
        let _e535 = colorMap;
        param_107 = _e535.xyz;
        let _e537 = srgbToLinear_u0028_vf3_u003b((&param_107));
        let _e539 = colorMap[3u];
        let _e544 = base_5;
        base_5 = (_e544 * vec4<f32>(_e537.x, _e537.y, _e537.z, _e539));
        let _e546 = uv_7;
        let _e548 = tile_1[0u];
        let _e551 = textureSample(atlasTexture, atlasSampler, (_e546 + vec2<f32>(_e548, 0f)));
        let _e552 = n_12;
        param_108 = _e552;
        param_109 = _e551.xyz;
        let _e554 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
        n_12 = _e554;
        let _e555 = uv_7;
        let _e557 = tile_1[1u];
        let _e560 = textureSample(atlasTexture, atlasSampler, (_e555 + vec2<f32>(0f, _e557)));
        orm = _e560.xyz;
        let _e562 = uv_7;
        let _e563 = tile_1;
        let _e565 = textureSample(atlasTexture, atlasSampler, (_e562 + _e563));
        param_110 = _e565.xyz;
        let _e567 = srgbToLinear_u0028_vf3_u003b((&param_110));
        let _e568 = emission;
        emission = (_e568 * _e567);
    }
    let _e571 = metalRoughOcclusion[0u];
    let _e573 = orm[2u];
    metallic_4 = clamp((_e571 * _e573), 0f, 1f);
    let _e577 = metalRoughOcclusion[1u];
    let _e579 = orm[1u];
    roughness_6 = clamp((_e577 * _e579), 0.045f, 1f);
    let _e583 = orm[0u];
    let _e585 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e583, _e585);
    let _e590 = unnamed.weatherData[1i][3u];
    let _e591 = (_e590 > 0f);
    phi_4534_ = _e591;
    if !(_e591) {
        let _e595 = unnamed.weatherData[0i];
        let _e598 = unnamed.weatherData[0i];
        let _e603 = unnamed.weatherData[1i][0u];
        let _e608 = unnamed.weatherData[1i][1u];
        phi_4534_ = (((dot(_e595, _e598) + _e603) + _e608) > 0f);
    }
    let _e612 = phi_4534_;
    weather = _e612;
    if NO_WEATHER {
        weather = false;
    }
    let _e613 = weather;
    if _e613 {
        let _e614 = base_5;
        b_3 = _e614.xyz;
        let _e616 = surfaceNormal_1;
        param_111 = _e616;
        param_112 = vec3<f32>(0f, 1f, 0f);
        let _e617 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_111), (&param_112));
        let _e618 = b_3;
        param_113 = _e618;
        let _e619 = metallic_4;
        param_114 = _e619;
        let _e620 = roughness_6;
        param_115 = _e620;
        let _e621 = ao_3;
        param_116 = _e621;
        let _e622 = n_12;
        param_117 = _e622;
        param_118 = _e617;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
        let _e623 = param_113;
        b_3 = _e623;
        let _e624 = param_114;
        metallic_4 = _e624;
        let _e625 = param_115;
        roughness_6 = _e625;
        let _e626 = param_116;
        ao_3 = _e626;
        let _e627 = param_117;
        n_12 = _e627;
        let _e628 = b_3;
        base_5[0u] = _e628.x;
        base_5[1u] = _e628.y;
        base_5[2u] = _e628.z;
    }
    let _e635 = base_5;
    shadedBase = _e635.xyz;
    let _e638 = unnamed_1.camera;
    let _e640 = world_1;
    param_119 = (_e638.xyz - _e640);
    let _e642 = n_12;
    param_120 = _e642;
    let _e643 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_119), (&param_120));
    v_7 = _e643;
    let _e645 = unnamed_1.sun;
    param_121 = _e645.xyz;
    param_122 = vec3<f32>(0f, 0f, 0f);
    let _e647 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_121), (&param_122));
    l_5 = _e647;
    let _e648 = surfaceNormal_1;
    param_123 = _e648;
    let _e649 = n_12;
    param_124 = _e649;
    let _e650 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_123), (&param_124));
    param_125 = _e650;
    let _e651 = dpdx_4;
    param_126 = _e651;
    let _e652 = dpdy_4;
    param_127 = _e652;
    let _e653 = depthSlope_2;
    param_128 = _e653;
    let _e654 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_125), (&param_126), (&param_127), (&param_128));
    shadow_1 = _e654;
    let _e655 = shadedBase;
    param_129 = _e655;
    let _e656 = metallic_4;
    param_130 = _e656;
    let _e657 = roughness_6;
    param_131 = _e657;
    let _e658 = n_12;
    param_132 = _e658;
    let _e659 = v_7;
    param_133 = _e659;
    let _e660 = l_5;
    param_134 = _e660;
    let _e661 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131), (&param_132), (&param_133), (&param_134));
    let _e662 = shadow_1;
    direct_1 = (_e661 * _e662);
    first_1 = 0i;
    count_3 = 0i;
    let _e667 = unnamed.localLights[0i][0u];
    clustered = (_e667 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e669 = clustered;
    if _e669 {
        let _e672 = unnamed.localLights[1i];
        grid_3 = _e672;
        let _e675 = unnamed.localLights[2i];
        slices = _e675;
        let _e676 = screenPosition;
        let _e679 = screenPosition[2u];
        ndc_7 = (_e676.xy / vec2(_e679));
        let _e682 = ndc_7;
        let _e686 = grid_3;
        let _e690 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e682 * 0.5f) + vec2(0.5f)) * _e686.xy)), vec2<f32>(0f, 0f), (_e690.xy - vec2(1f))));
        let _e696 = world_1;
        let _e698 = unnamed_1.camera;
        range = length((_e696 - _e698.xyz));
        let _e702 = range;
        let _e704 = slices[0u];
        if (_e702 <= _e704) {
            local_18 = 0i;
        } else {
            let _e706 = range;
            let _e708 = slices[0u];
            let _e712 = slices[1u];
            local_18 = i32(floor((log((_e706 / _e708)) * _e712)));
        }
        let _e716 = local_18;
        slice = _e716;
        let _e717 = slice;
        let _e719 = grid_3[2u];
        if (_e717 < i32(_e719)) {
            let _e722 = slice;
            let _e724 = grid_3[1u];
            let _e728 = tile_2[1u];
            let _e731 = grid_3[0u];
            let _e735 = tile_2[0u];
            cluster = ((((_e722 * i32(_e724)) + _e728) * i32(_e731)) + _e735);
            let _e738 = grid_3[3u];
            let _e740 = cluster;
            param_135 = (i32(_e738) + (_e740 / 2i));
            let _e743 = lightTexel_u0028_i1_u003b((&param_135));
            ranges = _e743;
            let _e744 = cluster;
            if ((_e744 & 1i) == 0i) {
                let _e747 = ranges;
                local_19 = _e747.xy;
            } else {
                let _e749 = ranges;
                local_19 = _e749.zw;
            }
            let _e751 = local_19;
            entry = _e751;
            let _e753 = entry[0u];
            first_1 = i32(_e753);
            let _e756 = entry[1u];
            count_3 = i32(_e756);
        }
    }
    k_4 = 0i;
    loop {
        let _e758 = k_4;
        let _e759 = count_3;
        if (_e758 < _e759) {
            let _e761 = first_1;
            let _e762 = k_4;
            item = (_e761 + _e762);
            let _e767 = unnamed.localLights[2i][2u];
            let _e769 = item;
            param_136 = (i32(_e767) + (_e769 / 4i));
            let _e772 = lightTexel_u0028_i1_u003b((&param_136));
            let _e773 = item;
            let _e774 = (_e773 & 3i);
            i_6 = i32(select(select(select(_e772[0i], _e772[1i], (1i == _e774)), _e772[2i], (2i == _e774)), _e772[3i], (3i == _e774)));
            let _e790 = i_6;
            offset_2 = (4i * _e790);
            let _e792 = offset_2;
            param_137 = _e792;
            let _e793 = lightTexel_u0028_i1_u003b((&param_137));
            source = _e793;
            let _e794 = offset_2;
            param_138 = (_e794 + 1i);
            let _e796 = lightTexel_u0028_i1_u003b((&param_138));
            intensity_1 = _e796;
            let _e797 = intensity_1;
            if !(any((_e797.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e802 = source;
            let _e804 = world_1;
            delta_1 = (_e802.xyz - _e804);
            let _e806 = delta_1;
            let _e807 = delta_1;
            d2_ = dot(_e806, _e807);
            let _e810 = source[3u];
            let _e812 = source[3u];
            r2_ = (_e810 * _e812);
            let _e814 = d2_;
            let _e816 = d2_;
            let _e817 = r2_;
            if ((_e814 <= 0.00000000000000000001f) || (_e816 >= _e817)) {
                continue;
            }
            let _e820 = delta_1;
            let _e821 = d2_;
            toward = (_e820 * inverseSqrt(_e821));
            let _e824 = n_12;
            let _e825 = toward;
            if (dot(_e824, _e825) <= 0f) {
                continue;
            }
            let _e828 = d2_;
            let _e829 = r2_;
            ratio = (_e828 / _e829);
            let _e831 = ratio;
            let _e832 = ratio;
            cutoff = max(0f, (1f - (_e831 * _e832)));
            let _e836 = cutoff;
            let _e837 = cutoff;
            let _e839 = d2_;
            attenuation = ((_e836 * _e837) / max(_e839, 0.0001f));
            let _e843 = intensity_1[3u];
            spot_1 = (_e843 > 0.5f);
            let _e845 = offset_2;
            param_139 = (_e845 + 2i);
            let _e847 = lightTexel_u0028_i1_u003b((&param_139));
            cone = _e847;
            let _e848 = offset_2;
            param_140 = (_e848 + 3i);
            let _e850 = lightTexel_u0028_i1_u003b((&param_140));
            settings_1 = _e850;
            let _e851 = spot_1;
            if _e851 {
                let _e852 = cone;
                let _e854 = toward;
                angle = dot(_e852.xyz, -(_e854));
                let _e857 = angle;
                let _e859 = cone[3u];
                if (_e857 <= _e859) {
                    continue;
                }
                let _e862 = settings_1[0u];
                let _e864 = cone[3u];
                if (_e862 > _e864) {
                    let _e867 = cone[3u];
                    let _e869 = settings_1[0u];
                    let _e870 = angle;
                    let _e872 = attenuation;
                    attenuation = (_e872 * smoothstep(_e867, _e869, _e870));
                }
            }
            let _e875 = settings_1[1u];
            if (_e875 > 0.5f) {
                let _e878 = settings_1[1u];
                let _e881 = d2_;
                param_141 = (i32(_e878) - 1i);
                let _e883 = spot_1;
                param_142 = _e883;
                let _e884 = source;
                param_143 = _e884.xyz;
                let _e886 = toward;
                param_144 = _e886;
                param_145 = sqrt(_e881);
                let _e888 = cone[3u];
                param_146 = _e888;
                let _e889 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_141), (&param_142), (&param_143), (&param_144), (&param_145), (&param_146));
                let _e890 = attenuation;
                attenuation = (_e890 * _e889);
            }
            let _e892 = shadedBase;
            param_147 = _e892;
            let _e893 = metallic_4;
            param_148 = _e893;
            let _e894 = roughness_6;
            param_149 = _e894;
            let _e895 = n_12;
            param_150 = _e895;
            let _e896 = v_7;
            param_151 = _e896;
            let _e897 = toward;
            param_152 = _e897;
            let _e898 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_147), (&param_148), (&param_149), (&param_150), (&param_151), (&param_152));
            let _e899 = intensity_1;
            let _e902 = attenuation;
            let _e905 = direct_1;
            direct_1 = (_e905 + ((_e898 * _e899.xyz) * (_e902 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e907 = k_4;
            k_4 = (_e907 + 1i);
        }
    }
    let _e909 = shadedBase;
    param_153 = _e909;
    let _e910 = metallic_4;
    param_154 = _e910;
    let _e911 = roughness_6;
    param_155 = _e911;
    let _e912 = ao_3;
    param_156 = _e912;
    let _e913 = n_12;
    param_157 = _e913;
    let _e914 = v_7;
    param_158 = _e914;
    let _e915 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_153), (&param_154), (&param_155), (&param_156), (&param_157), (&param_158), (&param_159));
    let _e916 = param_159;
    reflection_2 = _e916;
    ambient_1 = _e915;
    let _e917 = shadedBase;
    param_160 = _e917;
    let _e918 = metallic_4;
    param_161 = _e918;
    let _e919 = ao_3;
    param_162 = _e919;
    let _e920 = n_12;
    param_163 = _e920;
    let _e921 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_160), (&param_161), (&param_162), (&param_163));
    flash_1 = _e921;
    let _e922 = debugView_u0028_();
    view_1 = _e922;
    let _e923 = view_1;
    if (_e923 != 0i) {
        let _e925 = direct_1;
        let _e926 = flash_1;
        let _e930 = unnamed_1.sun[3u];
        let _e932 = ambient_1;
        let _e933 = reflection_2;
        let _e937 = unnamed_1.sun[3u];
        let _e939 = reflection_2;
        let _e942 = unnamed_1.sun[3u];
        let _e944 = view_1;
        param_164 = _e944;
        let _e945 = base_5;
        param_165 = _e945.xyz;
        let _e947 = n_12;
        param_166 = _e947;
        let _e948 = roughness_6;
        param_167 = _e948;
        param_168 = ((_e925 + _e926) * _e930);
        param_169 = ((_e932 - _e933) * _e937);
        param_170 = (_e939 * _e942);
        let _e949 = shadow_1;
        param_171 = _e949;
        let _e950 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_164), (&param_165), (&param_166), (&param_167), (&param_168), (&param_169), (&param_170), (&param_171));
        return _e950;
    }
    let _e951 = flash_1;
    let _e952 = ambient_1;
    ambient_1 = (_e952 + _e951);
    let _e954 = direct_1;
    let _e955 = ambient_1;
    let _e957 = emission;
    param_172 = ((_e954 + _e955) + _e957);
    let _e959 = applyHaze_u0028_vf3_u003b((&param_172));
    let _e962 = unnamed_1.sun[3u];
    radiance = (_e959 * _e962);
    let _e965 = surfaceMode[1u];
    if (_e965 > 0.5f) {
        let _e967 = radiance;
        let _e970 = clamp(_e967, vec3(0f), vec3(65504f));
        let _e972 = base_5[3u];
        return vec4<f32>(_e970.x, _e970.y, _e970.z, _e972);
    }
    let _e977 = radiance;
    param_173 = _e977;
    let _e978 = linearToSrgb_u0028_vf3_u003b((&param_173));
    let _e980 = base_5[3u];
    return vec4<f32>(_e978.x, _e978.y, _e978.z, _e980);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_3: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_20: vec4<f32>;
    var param_174: vec3<f32>;
    var param_175: f32;
    var param_176: vec3<f32>;
    var param_177: vec2<f32>;
    var local_21: vec4<f32>;
    var param_178: i32;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var base_6: vec4<f32>;
    var n_13: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec2<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: i32;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var param_196: f32;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var time_3: f32;
    var plane_2: vec2<f32>;
    var detail: f32;
    var param_201: vec2<f32>;
    var mottling: f32;
    var param_202: vec2<f32>;
    var local_22: f32;
    var flashDist: f32;
    var heat: f32;
    var p_13: vec2<f32>;
    var wave_1: f32;
    var param_203: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_204: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_205: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_206: f32;
    var param_207: vec3<f32>;
    var param_208: vec2<f32>;
    var phi_5537_: bool;

    let _e435 = gl_FragCoord_1;
    let _e438 = unnamed_1.pixelToNdc;
    let _e442 = unnamed_1.pixelToNdc;
    let _e444 = ((_e435.xy * _e438.xy) + _e442.zw);
    let _e447 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e444.x, _e444.y, 1f, _e447);
    let _e452 = unnamed_1.drawMaterial;
    surfaceMode = _e452;
    let _e454 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e454;
    let _e456 = unnamed_1.drawRegion;
    mapRegion = _e456;
    let _e458 = surfaceMode[0u];
    kind = _e458;
    let _e459 = kind;
    if (_e459 == 8f) {
        let _e461 = physicalColor_u0028_();
        pixel = _e461;
        let _e462 = debugView_u0028_();
        if (_e462 == 0i) {
            let _e464 = softEdge_u0028_();
            let _e466 = pixel[3u];
            pixel[3u] = (_e466 * _e464);
        }
        return;
    }
    let _e469 = world_1;
    let _e471 = unnamed_1.camera;
    path_1 = (_e469 - _e471.xyz);
    let _e474 = path_1;
    dist_1 = max(0.001f, length(_e474));
    let _e477 = path_1;
    let _e478 = dist_1;
    ray_1 = (_e477 / vec3(_e478));
    let _e481 = ray_1;
    let _e483 = unnamed_1.sun;
    light_3 = max(0f, dot(_e481, _e483.xyz));
    let _e487 = screenPosition;
    let _e490 = screenPosition[2u];
    ndc_8 = (_e487.xy / vec2(_e490));
    let _e493 = debugView_u0028_();
    view_2 = _e493;
    let _e494 = kind;
    if (_e494 == 7f) {
        let _e496 = view_2;
        if (_e496 == 0i) {
            let _e498 = ray_1;
            param_174 = _e498;
            let _e499 = light_3;
            param_175 = _e499;
            let _e500 = sky_u0028_vf3_u003b_f1_u003b((&param_174), (&param_175));
            param_176 = _e500;
            let _e501 = ndc_8;
            param_177 = _e501;
            let _e502 = grade_u0028_vf3_u003b_vf2_u003b((&param_176), (&param_177));
            local_20 = vec4<f32>(_e502.x, _e502.y, _e502.z, 1f);
        } else {
            let _e507 = view_2;
            let _e509 = view_2;
            if ((_e507 == 5i) || (_e509 > 9i)) {
                let _e512 = view_2;
                param_178 = _e512;
                param_179 = vec3<f32>(0f, 0f, 0f);
                param_180 = vec3<f32>(0f, 0f, 0f);
                param_181 = 1f;
                param_182 = vec3<f32>(0f, 0f, 0f);
                param_183 = vec3<f32>(0f, 0f, 0f);
                param_184 = vec3<f32>(0f, 0f, 0f);
                param_185 = 1f;
                let _e513 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185));
                local_21 = _e513;
            } else {
                local_21 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e514 = local_21;
            local_20 = _e514;
        }
        let _e515 = local_20;
        pixel = _e515;
        return;
    }
    let _e516 = albedo_1;
    let _e517 = coord_1;
    let _e518 = textureSample(atlasTexture, atlasSampler, _e517);
    base_6 = (_e516 * _e518);
    let _e520 = surfaceNormal_1;
    n_13 = normalize(_e520);
    let _e523 = unnamed_1.sun;
    let _e525 = ray_1;
    h_4 = normalize((_e523.xyz - _e525));
    let _e528 = base_6;
    rgb = _e528.xyz;
    let _e530 = world_1;
    let _e531 = dpdx(_e530);
    let _e532 = world_1;
    let _e533 = dpdy(_e532);
    let _e535 = gl_FragCoord_1[2u];
    let _e536 = dpdx(_e535);
    let _e538 = gl_FragCoord_1[2u];
    let _e539 = dpdy(_e538);
    let _e541 = n_13;
    param_186 = _e541;
    param_187 = _e531;
    param_188 = _e533;
    param_189 = vec2<f32>(_e536, _e539);
    let _e542 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_186), (&param_187), (&param_188), (&param_189));
    shadow_2 = _e542;
    let _e543 = n_13;
    let _e545 = unnamed_1.sun;
    daylight = max(0f, dot(_e543, _e545.xyz));
    let _e549 = view_2;
    if (_e549 != 0i) {
        let _e552 = n_13[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e552))));
        let _e557 = rgb;
        param_190 = _e557;
        let _e558 = srgbToLinear_u0028_vf3_u003b((&param_190));
        let _e559 = rgb;
        let _e561 = daylight;
        let _e563 = shadow_2;
        param_191 = clamp((((_e559 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e561) * _e563), vec3(0f), vec3(1f));
        let _e568 = srgbToLinear_u0028_vf3_u003b((&param_191));
        let _e569 = rgb;
        let _e570 = skyTerm;
        param_192 = clamp((_e569 * _e570), vec3(0f), vec3(1f));
        let _e575 = srgbToLinear_u0028_vf3_u003b((&param_192));
        let _e576 = view_2;
        param_193 = _e576;
        param_194 = _e558;
        let _e577 = n_13;
        param_195 = _e577;
        param_196 = 1f;
        param_197 = _e568;
        param_198 = _e575;
        param_199 = vec3<f32>(0f, 0f, 0f);
        let _e578 = shadow_2;
        param_200 = _e578;
        let _e579 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
        pixel = _e579;
        return;
    }
    let _e582 = unnamed_1.camera[3u];
    time_3 = _e582;
    let _e583 = world_1;
    let _e586 = world_1[1u];
    plane_2 = (_e583.xz + (vec2<f32>(0.371f, 1.033f) * _e586));
    let _e589 = plane_2;
    param_201 = floor((_e589 * 24f));
    let _e592 = hash21_u0028_vf2_u003b((&param_201));
    detail = (_e592 - 0.5f);
    let _e594 = plane_2;
    param_202 = (_e594 * 2.4f);
    let _e596 = noise2_u0028_vf2_u003b((&param_202));
    mottling = (_e596 - 0.5f);
    let _e598 = detail;
    let _e601 = mottling;
    local_22 = ((1f + (0.094f * _e598)) + (0.115f * _e601));
    let _e604 = world_1;
    let _e606 = unnamed_1.drawFlash;
    flashDist = length((_e604 - _e606.xyz));
    let _e612 = unnamed_1.drawFlash[3u];
    let _e613 = flashDist;
    let _e614 = flashDist;
    heat = (_e612 / (1f + ((_e613 * _e614) * 0.11f)));
    let _e619 = kind;
    if (_e619 == 2f) {
        let _e621 = world_1;
        p_13 = _e621.xz;
        let _e623 = p_13;
        let _e625 = time_3;
        let _e627 = time_3;
        param_203 = ((_e623 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e625 * 0.55f), (_e627 * 0.87f)));
        let _e631 = noise2_u0028_vf2_u003b((&param_203));
        wave_1 = _e631;
        let _e633 = p_13[1u];
        let _e636 = p_13[0u];
        let _e639 = time_3;
        swell = sin((((_e633 * 5f) + (_e636 * 2.1f)) + (_e639 * 2.4f)));
        let _e643 = swell;
        let _e645 = wave_1;
        let _e649 = wave_1;
        let _e652 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e643) + (0.14f * (_e645 - 0.5f))), 1f, ((0.21f * (_e649 - 0.5f)) + (0.038f * _e652))));
        let _e657 = ray_1;
        let _e658 = wn;
        r_4 = reflect(_e657, _e658);
        let _e660 = wn;
        let _e661 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e660, -(_e661)), 0f, 1f)), 3f)));
        let _e669 = r_4;
        let _e671 = unnamed_1.sun;
        glint = pow(max(dot(_e669, _e671.xyz), 0f), 138f);
        let _e676 = rgb;
        let _e677 = wave_1;
        let _e682 = unnamed_1.fog;
        let _e685 = r_4[1u];
        let _e690 = fresnel;
        c_10 = mix((_e676 * (0.63f + (_e677 * 0.17f))), mix(_e682.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e685 * 1.9f), 0f, 1f))), vec3(_e690));
        let _e693 = c_10;
        let _e694 = shadow_2;
        let _e698 = glint;
        let _e700 = light_3;
        let _e705 = shadow_2;
        c_10 = ((_e693 * (0.55f + (0.45f * _e694))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e698 * 2.1f) + (0.22f * pow(_e700, 9f)))) * _e705));
    } else {
        let _e708 = kind;
        if (_e708 == 3f) {
            let _e710 = rgb;
            c_10 = ((_e710 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e713 = kind;
            if (_e713 == 5f) {
                let _e715 = rgb;
                let _e716 = shadow_2;
                let _e720 = heat;
                c_10 = ((_e715 * (0.76f + (0.24f * _e716))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e720) * 0.93f));
            } else {
                let _e724 = kind;
                if (_e724 == 6f) {
                    let _e726 = plane_2;
                    param_204 = (_e726 * vec2<f32>(3f, 29f));
                    let _e728 = noise2_u0028_vf2_u003b((&param_204));
                    let _e731 = local_22;
                    local_22 = (_e731 + (0.13f * (_e728 - 0.5f)));
                }
                let _e734 = n_13[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e734))));
                let _e740 = world_1[1u];
                let _e744 = ambient_2;
                ambient_2 = (_e744 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e740))));
                let _e746 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e746);
                let _e748 = kind;
                if (_e748 == 1f) {
                    let _e750 = light_3;
                    let _e753 = direct_2;
                    direct_2 = (_e753 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e750, 3.5f)));
                    let _e755 = ambient_2;
                    ambient_2 = (_e755 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e757 = ray_1;
                let _e759 = n_13;
                let _e763 = dist_1;
                let _e767 = ambient_2;
                ambient_2 = (_e767 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e757), _e759), 0f)) * (1f - smoothstep(1f, 8f, _e763))));
                let _e769 = rgb;
                let _e770 = ambient_2;
                let _e771 = shadow_2;
                let _e772 = direct_2;
                let _e776 = local_22;
                c_10 = ((_e769 * (_e770 + (_e772 * _e771))) * _e776);
                let _e778 = kind;
                let _e779 = (_e778 == 4f);
                phi_5537_ = _e779;
                if _e779 {
                    let _e781 = n_13[1u];
                    phi_5537_ = (_e781 > 0.8f);
                }
                let _e784 = phi_5537_;
                if _e784 {
                    let _e785 = world_1;
                    param_205 = (_e785.xz * 0.54f);
                    let _e788 = noise2_u0028_vf2_u003b((&param_205));
                    let _e789 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e788 + (_e789 * 0.16f)));
                    let _e793 = n_13;
                    let _e794 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e793, _e794)))), 3f);
                    let _e800 = wet_1;
                    let _e803 = c_10;
                    c_10 = (_e803 * (1f - (0.23f * _e800)));
                    let _e805 = wet_1;
                    let _e807 = sheen;
                    let _e809 = detail;
                    let _e813 = c_10;
                    c_10 = (_e813 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e805) * _e807) * (0.75f + (_e809 * 0.32f))));
                    let _e815 = shadow_2;
                    let _e817 = n_13;
                    let _e818 = h_4;
                    let _e820 = mottling;
                    let _e826 = wet_1;
                    let _e830 = c_10;
                    c_10 = (_e830 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e815) * pow(max((dot(_e817, _e818) + (0.022f * _e820)), 0f), 74f)) * (0.1f + (0.64f * _e826))));
                }
                let _e832 = heat;
                let _e833 = rgb;
                let _e837 = c_10;
                c_10 = (_e837 + (((_e833 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e832) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e839 = shadow_2;
                let _e841 = ray_1;
                let _e842 = n_13;
                let _e849 = light_3;
                let _e851 = c_10;
                c_10 = (_e851 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e839) * pow(max((1f - abs(dot(_e841, _e842))), 0f), 3f)) * _e849));
            }
        }
    }
    let _e855 = unnamed_1.fog[3u];
    let _e857 = dist_1;
    let _e862 = world_1[1u];
    air_1 = (1f - exp(((-(_e855) * max(0f, (_e857 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e862 * 0.05f)), 0f, 1f))))));
    let _e871 = light_3;
    param_206 = _e871;
    let _e872 = hazeColor_u0028_f1_u003b((&param_206));
    airColor_1 = _e872;
    let _e873 = c_10;
    let _e874 = airColor_1;
    let _e875 = air_1;
    c_10 = mix(_e873, _e874, vec3(_e875));
    let _e878 = light_3;
    let _e881 = light_3;
    let _e886 = air_1;
    let _e889 = c_10;
    c_10 = (_e889 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e878, 38f)) + (0.29f * pow(_e881, 7f)))) * (_e886 + 0.055f)));
    let _e891 = c_10;
    param_207 = _e891;
    let _e892 = ndc_8;
    param_208 = _e892;
    let _e893 = grade_u0028_vf3_u003b_vf2_u003b((&param_207), (&param_208));
    let _e895 = base_6[3u];
    let _e896 = softEdge_u0028_();
    pixel = vec4<f32>(_e893.x, _e893.y, _e893.z, (_e895 * _e896));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(2) world: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(1) coord: vec2<f32>, @location(0) albedo: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    world_1 = world;
    surfaceNormal_1 = surfaceNormal;
    coord_1 = coord;
    albedo_1 = albedo;
    main_1();
    let _e11 = pixel;
    return _e11;
}
