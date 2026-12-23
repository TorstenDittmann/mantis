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
    weatherData: array<vec4<f32>, 22>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
    hazeColors: array<vec4<f32>, 2>,
    rainMap: array<vec4<f32>, 3>,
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
    drawThin: vec4<f32>,
}

@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

var<private> snowCover: f32;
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
var<private> lightmapCoord_1: vec3<f32>;
var<private> albedo_1: vec4<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> mapRegion: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> pixel: vec4<f32>;

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e389 = unnamed.hazeColors[1i];
    let _e391 = (*light);
    let _e394 = (*light);
    return (_e389.xyz * ((0.42f * pow(_e391, 38f)) + (0.29f * pow(_e394, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e390 = unnamed_1.sun;
    let _e393 = unnamed_1.sun;
    if (dot(_e390.xyz, _e393.xyz) > 0.00000000000000000001f) {
        let _e397 = (*light_1);
        local = (0.74f * (1f - pow(_e397, 4f)));
    } else {
        local = 0f;
    }
    let _e401 = local;
    away = _e401;
    let _e403 = unnamed_1.fog;
    let _e407 = unnamed.hazeColors[0i];
    let _e409 = away;
    return mix(_e403.xyz, _e407.xyz, vec3(_e409));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e388 = (*p);
    a = fract((_e388.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e392 = a;
    let _e393 = a;
    let _e398 = a;
    a = (_e398 + vec3(dot(_e392, (_e393.yzx + vec3(33.33f)))));
    let _e402 = a[0u];
    let _e404 = a[1u];
    let _e407 = a[2u];
    return fract(((_e402 + _e404) * _e407));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e393 = (*p_1);
    q = floor(_e393);
    let _e395 = (*p_1);
    f = fract(_e395);
    let _e397 = f;
    let _e398 = f;
    let _e400 = f;
    f = ((_e397 * _e398) * (vec2(3f) - (_e400 * 2f)));
    let _e405 = q;
    param = _e405;
    let _e406 = hash21_u0028_vf2_u003b((&param));
    let _e407 = q;
    param_1 = (_e407 + vec2<f32>(1f, 0f));
    let _e409 = hash21_u0028_vf2_u003b((&param_1));
    let _e411 = f[0u];
    let _e413 = q;
    param_2 = (_e413 + vec2<f32>(0f, 1f));
    let _e415 = hash21_u0028_vf2_u003b((&param_2));
    let _e416 = q;
    param_3 = (_e416 + vec2<f32>(1f, 1f));
    let _e418 = hash21_u0028_vf2_u003b((&param_3));
    let _e420 = f[0u];
    let _e423 = f[1u];
    return mix(mix(_e406, _e409, _e411), mix(_e415, _e418, _e420), _e423);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e387 = (*c);
    let _e393 = (*c);
    let _e396 = (*c);
    return select(pow(((_e387 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e393 / vec3(12.92f)), (_e396 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1343_: bool;
    var phi_1389_: bool;
    var phi_1521_: bool;
    var phi_1528_: bool;

    let _e419 = unnamed.cascadeSettings[2u];
    reach = _e419;
    let _e420 = reach;
    let _e422 = (NO_CONTACT_SHADOWS || (_e420 <= 0f));
    phi_1343_ = _e422;
    if !(_e422) {
        let _e424 = (*n);
        let _e425 = (*l);
        phi_1343_ = (dot(_e424, _e425) <= 0f);
    }
    let _e429 = phi_1343_;
    if _e429 {
        return 1f;
    }
    let _e430 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e430));
    let _e434 = unnamed.cameraViewProjection;
    let _e435 = (*p_2);
    origin = (_e434 * vec4<f32>(_e435.x, _e435.y, _e435.z, 1f));
    let _e442 = unnamed.cameraViewProjection;
    let _e443 = (*l);
    let _e444 = reach;
    let _e445 = (_e443 * _e444);
    delta = (_e442 * vec4<f32>(_e445.x, _e445.y, _e445.z, 0f));
    let _e451 = origin;
    let _e452 = delta;
    end = (_e451 + _e452);
    let _e455 = origin[3u];
    let _e456 = (_e455 <= 0f);
    phi_1389_ = _e456;
    if !(_e456) {
        let _e459 = end[3u];
        phi_1389_ = (_e459 <= 0f);
    }
    let _e462 = phi_1389_;
    if _e462 {
        return 1f;
    }
    let _e463 = origin;
    let _e466 = origin[3u];
    screen = (_e463.xy / vec2(_e466));
    let _e469 = end;
    let _e472 = end[3u];
    let _e475 = screen;
    let _e477 = size;
    pixels = length((((_e469.xy / vec2(_e472)) - _e475) * (_e477 * 0.5f)));
    let _e481 = pixels;
    if (_e481 <= 1f) {
        return 1f;
    }
    let _e483 = pixels;
    weight = smoothstep(1f, 4f, _e483);
    let _e485 = (*dpdx_);
    let _e486 = (*dpdy_);
    plane = cross(_e485, _e486);
    let _e488 = plane;
    let _e489 = plane;
    area = dot(_e488, _e489);
    let _e491 = area;
    if (_e491 > 0.00000000000000000001f) {
        let _e493 = plane;
        let _e494 = area;
        local_1 = (_e493 * inverseSqrt(_e494));
    } else {
        let _e497 = (*n);
        local_1 = _e497;
    }
    let _e498 = local_1;
    plane = _e498;
    let _e499 = plane;
    let _e500 = (*l);
    if (dot(_e499, _e500) < 0f) {
        let _e503 = plane;
        plane = -(_e503);
    }
    let _e505 = reach;
    let _e507 = (*dpdx_);
    let _e509 = (*dpdy_);
    clearance = max((0.01f * _e505), (0.1f * min(length(_e507), length(_e509))));
    let _e514 = origin;
    let _e516 = unnamed.cameraViewProjection;
    let _e517 = plane;
    let _e518 = reach;
    let _e520 = (_e517 * (0.02f * _e518));
    start = (_e514 + (_e516 * vec4<f32>(_e520.x, _e520.y, _e520.z, 0f)));
    k = 1i;
    loop {
        let _e527 = k;
        if (_e527 <= 8i) {
            let _e529 = k;
            t = (f32(_e529) / 8f);
            let _e532 = start;
            let _e533 = delta;
            let _e534 = t;
            clip = (_e532 + (_e533 * _e534));
            let _e538 = clip[3u];
            if (_e538 <= 0f) {
                break;
            }
            let _e540 = clip;
            let _e543 = clip[3u];
            ndc = (_e540.xyz / vec3(_e543));
            let _e546 = ndc;
            let _e550 = any((abs(_e546.xy) > vec2<f32>(1f, 1f)));
            phi_1521_ = _e550;
            if !(_e550) {
                let _e553 = ndc[2u];
                phi_1521_ = (_e553 < 0f);
            }
            let _e556 = phi_1521_;
            phi_1528_ = _e556;
            if !(_e556) {
                let _e559 = ndc[2u];
                phi_1528_ = (_e559 > 1f);
            }
            let _e562 = phi_1528_;
            if _e562 {
                break;
            }
            let _e563 = ndc;
            let _e568 = size;
            let _e570 = size;
            let _e577 = size;
            uv = ((floor(clamp((((_e563.xy * 0.5f) + vec2(0.5f)) * _e568), vec2<f32>(0f, 0f), (_e570 - vec2(1f)))) + vec2(0.5f)) / _e577);
            let _e579 = uv;
            center = ((_e579 * 2f) - vec2(1f));
            let _e584 = uv[1u];
            uv[1u] = (1f - _e584);
            let _e587 = uv;
            let _e588 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e587, 0f);
            d = _e588.x;
            let _e590 = d;
            let _e592 = ndc[2u];
            if (_e590 >= _e592) {
                continue;
            }
            let _e594 = uv;
            let _e595 = size;
            let _e597 = gl_FragCoord_1;
            offset = ((_e594 * _e595) - _e597.xy);
            let _e601 = gl_FragCoord_1[2u];
            let _e602 = (*depthSlope);
            let _e603 = offset;
            expected = (_e601 + dot(_e602, _e603));
            let _e606 = d;
            let _e607 = expected;
            let _e611 = offset[0u];
            let _e615 = offset[1u];
            if (abs((_e606 - _e607)) <= (0.0000004f * ((1f + abs(_e611)) + abs(_e615)))) {
                continue;
            }
            let _e621 = unnamed.cameraInverse;
            let _e622 = center;
            let _e623 = d;
            hit = (_e621 * vec4<f32>(_e622.x, _e622.y, _e623, 1f));
            let _e629 = hit[3u];
            let _e630 = hit;
            let _e633 = (_e630.xyz / vec3(_e629));
            hit[0u] = _e633.x;
            hit[1u] = _e633.y;
            hit[2u] = _e633.z;
            let _e640 = hit;
            let _e642 = (*p_2);
            let _e644 = plane;
            let _e646 = clearance;
            if (dot((_e640.xyz - _e642), _e644) <= _e646) {
                continue;
            }
            let _e648 = (*p_2);
            let _e649 = plane;
            let _e651 = (*l);
            let _e652 = t;
            let _e655 = reach;
            q_1 = (_e648 + (((_e649 * 0.02f) + (_e651 * _e652)) * _e655));
            let _e659 = unnamed_1.camera;
            let _e661 = q_1;
            let _e664 = unnamed_1.camera;
            let _e666 = hit;
            gap = (distance(_e659.xyz, _e661) - distance(_e664.xyz, _e666.xyz));
            let _e670 = gap;
            let _e671 = reach;
            let _e674 = gap;
            let _e675 = reach;
            if ((_e670 > (0.01f * _e671)) && (_e674 < _e675)) {
                let _e678 = k;
                let _e682 = weight;
                return mix(1f, (f32((_e678 - 1i)) / 8f), _e682);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e684 = k;
            k = (_e684 + 1i);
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
    var offset_1: vec2<f32>;
    var q_2: vec2<f32>;
    var plane_1: f32;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_2: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_3: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_4: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_5: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_6: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_7: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_8: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_9: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_10: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_11: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_12: f32;

    let _e446 = (*i);
    let _e449 = unnamed.cascadeTexels[_e446];
    texel = _e449;
    let _e452 = unnamed.cascadeView[3u];
    count = _e452;
    let _e453 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e453).y);
    let _e459 = unnamed.cascadeSettings[1u];
    let _e460 = texel;
    let _e461 = size_1;
    let _e464 = size_1;
    radius = max((_e459 / (_e460 * _e461)), (1.5f / _e464));
    let _e467 = (*i);
    let _e470 = unnamed.cascadeMatrices[_e467];
    m = _e470;
    let _e471 = m;
    let _e472 = (*p_3);
    let _e473 = (*n_1);
    let _e474 = texel;
    let _e477 = (_e472 + (_e473 * (1.4f * _e474)));
    c_1 = (_e471 * vec4<f32>(_e477.x, _e477.y, _e477.z, 1f));
    let _e483 = m;
    let _e484 = (*dpdx_1);
    ex = (_e483 * vec4<f32>(_e484.x, _e484.y, _e484.z, 0f)).xyz;
    let _e491 = m;
    let _e492 = (*dpdy_1);
    ey = (_e491 * vec4<f32>(_e492.x, _e492.y, _e492.z, 0f)).xyz;
    let _e499 = ex;
    ux = (_e499.xy * 0.5f);
    let _e502 = ey;
    uy = (_e502.xy * 0.5f);
    let _e505 = c_1;
    uv_1 = ((_e505.xy * 0.5f) + vec2(0.5f));
    let _e511 = uv_1[1u];
    uv_1[1u] = (1f - _e511);
    let _e515 = ux[1u];
    ux[1u] = -(_e515);
    let _e519 = uy[1u];
    uy[1u] = -(_e519);
    let _e523 = ux[0u];
    let _e525 = uy[1u];
    let _e528 = ux[1u];
    let _e530 = uy[0u];
    det = ((_e523 * _e525) - (_e528 * _e530));
    let _e533 = det;
    if (abs(_e533) > 0.00000000000001f) {
        let _e537 = ex[2u];
        let _e539 = uy[1u];
        let _e542 = ey[2u];
        let _e544 = ux[1u];
        let _e548 = ey[2u];
        let _e550 = ux[0u];
        let _e553 = ex[2u];
        let _e555 = uy[0u];
        let _e559 = det;
        local_2 = (vec2<f32>(((_e537 * _e539) - (_e542 * _e544)), ((_e548 * _e550) - (_e553 * _e555))) / vec2(_e559));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e562 = local_2;
    slope = _e562;
    let _e563 = radius;
    let _e565 = texel;
    let _e567 = size_1;
    let _e569 = (*i);
    let _e572 = unnamed.cascadeDepths[_e569];
    limit = ((((4f * _e563) * _e565) * _e567) / _e572);
    let _e575 = c_1[2u];
    let _e576 = texel;
    let _e578 = (*i);
    let _e581 = unnamed.cascadeDepths[_e578];
    let _e584 = slope;
    let _e586 = size_1;
    let _e588 = limit;
    z = ((_e575 - ((0.6f * _e576) / _e581)) - min((length(_e584) / _e586), _e588));
    let _e591 = size_1;
    lo = vec2((0.5f / _e591));
    let _e594 = lo;
    hi = (vec2<f32>(1f, 1f) - _e594);
    v = 0f;
    let _e596 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e596);
    let _e598 = uv_1;
    let _e599 = offset_1;
    let _e601 = lo;
    let _e602 = hi;
    q_2 = clamp((_e598 + _e599), _e601, _e602);
    let _e604 = z;
    let _e605 = slope;
    let _e606 = offset_1;
    let _e608 = limit;
    let _e610 = limit;
    plane_1 = (_e604 + clamp(dot(_e605, _e606), -(_e608), _e610));
    let _e613 = plane_1;
    let _e614 = (*i);
    let _e617 = q_2[0u];
    let _e619 = count;
    let _e622 = q_2[1u];
    let _e624 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e614) + _e617) / _e619), _e622), 0f);
    let _e627 = v;
    v = (_e627 + step(_e613, _e624.x));
    let _e629 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e629);
    let _e631 = uv_1;
    let _e632 = offset_2;
    let _e634 = lo;
    let _e635 = hi;
    q_3 = clamp((_e631 + _e632), _e634, _e635);
    let _e637 = z;
    let _e638 = slope;
    let _e639 = offset_2;
    let _e641 = limit;
    let _e643 = limit;
    plane_2 = (_e637 + clamp(dot(_e638, _e639), -(_e641), _e643));
    let _e646 = plane_2;
    let _e647 = (*i);
    let _e650 = q_3[0u];
    let _e652 = count;
    let _e655 = q_3[1u];
    let _e657 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e647) + _e650) / _e652), _e655), 0f);
    let _e660 = v;
    v = (_e660 + step(_e646, _e657.x));
    let _e662 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e662);
    let _e664 = uv_1;
    let _e665 = offset_3;
    let _e667 = lo;
    let _e668 = hi;
    q_4 = clamp((_e664 + _e665), _e667, _e668);
    let _e670 = z;
    let _e671 = slope;
    let _e672 = offset_3;
    let _e674 = limit;
    let _e676 = limit;
    plane_3 = (_e670 + clamp(dot(_e671, _e672), -(_e674), _e676));
    let _e679 = plane_3;
    let _e680 = (*i);
    let _e683 = q_4[0u];
    let _e685 = count;
    let _e688 = q_4[1u];
    let _e690 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e680) + _e683) / _e685), _e688), 0f);
    let _e693 = v;
    v = (_e693 + step(_e679, _e690.x));
    let _e695 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e695);
    let _e697 = uv_1;
    let _e698 = offset_4;
    let _e700 = lo;
    let _e701 = hi;
    q_5 = clamp((_e697 + _e698), _e700, _e701);
    let _e703 = z;
    let _e704 = slope;
    let _e705 = offset_4;
    let _e707 = limit;
    let _e709 = limit;
    plane_4 = (_e703 + clamp(dot(_e704, _e705), -(_e707), _e709));
    let _e712 = plane_4;
    let _e713 = (*i);
    let _e716 = q_5[0u];
    let _e718 = count;
    let _e721 = q_5[1u];
    let _e723 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e713) + _e716) / _e718), _e721), 0f);
    let _e726 = v;
    v = (_e726 + step(_e712, _e723.x));
    let _e728 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e728);
    let _e730 = uv_1;
    let _e731 = offset_5;
    let _e733 = lo;
    let _e734 = hi;
    q_6 = clamp((_e730 + _e731), _e733, _e734);
    let _e736 = z;
    let _e737 = slope;
    let _e738 = offset_5;
    let _e740 = limit;
    let _e742 = limit;
    plane_5 = (_e736 + clamp(dot(_e737, _e738), -(_e740), _e742));
    let _e745 = plane_5;
    let _e746 = (*i);
    let _e749 = q_6[0u];
    let _e751 = count;
    let _e754 = q_6[1u];
    let _e756 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e746) + _e749) / _e751), _e754), 0f);
    let _e759 = v;
    v = (_e759 + step(_e745, _e756.x));
    let _e761 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e761);
    let _e763 = uv_1;
    let _e764 = offset_6;
    let _e766 = lo;
    let _e767 = hi;
    q_7 = clamp((_e763 + _e764), _e766, _e767);
    let _e769 = z;
    let _e770 = slope;
    let _e771 = offset_6;
    let _e773 = limit;
    let _e775 = limit;
    plane_6 = (_e769 + clamp(dot(_e770, _e771), -(_e773), _e775));
    let _e778 = plane_6;
    let _e779 = (*i);
    let _e782 = q_7[0u];
    let _e784 = count;
    let _e787 = q_7[1u];
    let _e789 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e779) + _e782) / _e784), _e787), 0f);
    let _e792 = v;
    v = (_e792 + step(_e778, _e789.x));
    let _e794 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e794);
    let _e796 = uv_1;
    let _e797 = offset_7;
    let _e799 = lo;
    let _e800 = hi;
    q_8 = clamp((_e796 + _e797), _e799, _e800);
    let _e802 = z;
    let _e803 = slope;
    let _e804 = offset_7;
    let _e806 = limit;
    let _e808 = limit;
    plane_7 = (_e802 + clamp(dot(_e803, _e804), -(_e806), _e808));
    let _e811 = plane_7;
    let _e812 = (*i);
    let _e815 = q_8[0u];
    let _e817 = count;
    let _e820 = q_8[1u];
    let _e822 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e812) + _e815) / _e817), _e820), 0f);
    let _e825 = v;
    v = (_e825 + step(_e811, _e822.x));
    let _e827 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e827);
    let _e829 = uv_1;
    let _e830 = offset_8;
    let _e832 = lo;
    let _e833 = hi;
    q_9 = clamp((_e829 + _e830), _e832, _e833);
    let _e835 = z;
    let _e836 = slope;
    let _e837 = offset_8;
    let _e839 = limit;
    let _e841 = limit;
    plane_8 = (_e835 + clamp(dot(_e836, _e837), -(_e839), _e841));
    let _e844 = plane_8;
    let _e845 = (*i);
    let _e848 = q_9[0u];
    let _e850 = count;
    let _e853 = q_9[1u];
    let _e855 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e845) + _e848) / _e850), _e853), 0f);
    let _e858 = v;
    v = (_e858 + step(_e844, _e855.x));
    let _e860 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e860);
    let _e862 = uv_1;
    let _e863 = offset_9;
    let _e865 = lo;
    let _e866 = hi;
    q_10 = clamp((_e862 + _e863), _e865, _e866);
    let _e868 = z;
    let _e869 = slope;
    let _e870 = offset_9;
    let _e872 = limit;
    let _e874 = limit;
    plane_9 = (_e868 + clamp(dot(_e869, _e870), -(_e872), _e874));
    let _e877 = plane_9;
    let _e878 = (*i);
    let _e881 = q_10[0u];
    let _e883 = count;
    let _e886 = q_10[1u];
    let _e888 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e878) + _e881) / _e883), _e886), 0f);
    let _e891 = v;
    v = (_e891 + step(_e877, _e888.x));
    let _e893 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e893);
    let _e895 = uv_1;
    let _e896 = offset_10;
    let _e898 = lo;
    let _e899 = hi;
    q_11 = clamp((_e895 + _e896), _e898, _e899);
    let _e901 = z;
    let _e902 = slope;
    let _e903 = offset_10;
    let _e905 = limit;
    let _e907 = limit;
    plane_10 = (_e901 + clamp(dot(_e902, _e903), -(_e905), _e907));
    let _e910 = plane_10;
    let _e911 = (*i);
    let _e914 = q_11[0u];
    let _e916 = count;
    let _e919 = q_11[1u];
    let _e921 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e911) + _e914) / _e916), _e919), 0f);
    let _e924 = v;
    v = (_e924 + step(_e910, _e921.x));
    let _e926 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e926);
    let _e928 = uv_1;
    let _e929 = offset_11;
    let _e931 = lo;
    let _e932 = hi;
    q_12 = clamp((_e928 + _e929), _e931, _e932);
    let _e934 = z;
    let _e935 = slope;
    let _e936 = offset_11;
    let _e938 = limit;
    let _e940 = limit;
    plane_11 = (_e934 + clamp(dot(_e935, _e936), -(_e938), _e940));
    let _e943 = plane_11;
    let _e944 = (*i);
    let _e947 = q_12[0u];
    let _e949 = count;
    let _e952 = q_12[1u];
    let _e954 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e944) + _e947) / _e949), _e952), 0f);
    let _e957 = v;
    v = (_e957 + step(_e943, _e954.x));
    let _e959 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e959);
    let _e961 = uv_1;
    let _e962 = offset_12;
    let _e964 = lo;
    let _e965 = hi;
    q_13 = clamp((_e961 + _e962), _e964, _e965);
    let _e967 = z;
    let _e968 = slope;
    let _e969 = offset_12;
    let _e971 = limit;
    let _e973 = limit;
    plane_12 = (_e967 + clamp(dot(_e968, _e969), -(_e971), _e973));
    let _e976 = plane_12;
    let _e977 = (*i);
    let _e980 = q_13[0u];
    let _e982 = count;
    let _e985 = q_13[1u];
    let _e987 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e977) + _e980) / _e982), _e985), 0f);
    let _e990 = v;
    v = (_e990 + step(_e976, _e987.x));
    let _e992 = v;
    return (_e992 / 12f);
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

    let _e410 = (*p_4);
    let _e412 = unnamed_1.camera;
    let _e416 = unnamed.cascadeView;
    depth = dot((_e410 - _e412.xyz), _e416.xyz);
    let _e421 = unnamed.cascadeView[3u];
    count_1 = i32(_e421);
    let _e425 = unnamed.cascadeSettings[3u];
    previous = _e425;
    i_1 = 0i;
    loop {
        let _e426 = i_1;
        if (_e426 < 4i) {
            let _e428 = i_1;
            let _e429 = count_1;
            if (_e428 >= _e429) {
                break;
            }
            let _e431 = i_1;
            let _e434 = unnamed.cascadeSplits[_e431];
            split = _e434;
            let _e435 = depth;
            let _e436 = split;
            if (_e435 <= _e436) {
                let _e438 = i_1;
                param_4 = _e438;
                let _e439 = (*p_4);
                param_5 = _e439;
                let _e440 = (*n_2);
                param_6 = _e440;
                let _e441 = (*dpdx_2);
                param_7 = _e441;
                let _e442 = (*dpdy_2);
                param_8 = _e442;
                let _e443 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e443;
                let _e444 = split;
                let _e445 = previous;
                let _e449 = unnamed.cascadeSettings[0u];
                band = ((_e444 - _e445) * _e449);
                let _e451 = band;
                if (_e451 > 0f) {
                    let _e453 = split;
                    let _e454 = band;
                    let _e456 = split;
                    let _e457 = depth;
                    local_3 = smoothstep((_e453 - _e454), _e456, _e457);
                } else {
                    local_3 = 0f;
                }
                let _e459 = local_3;
                f_1 = _e459;
                let _e460 = f_1;
                if (_e460 > 0f) {
                    let _e462 = v_1;
                    let _e463 = i_1;
                    let _e465 = count_1;
                    if ((_e463 + 1i) < _e465) {
                        let _e467 = i_1;
                        param_9 = (_e467 + 1i);
                        let _e469 = (*p_4);
                        param_10 = _e469;
                        let _e470 = (*n_2);
                        param_11 = _e470;
                        let _e471 = (*dpdx_2);
                        param_12 = _e471;
                        let _e472 = (*dpdy_2);
                        param_13 = _e472;
                        let _e473 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e473;
                    } else {
                        local_4 = 1f;
                    }
                    let _e474 = local_4;
                    let _e475 = f_1;
                    v_1 = mix(_e462, _e474, _e475);
                }
                let _e477 = v_1;
                return _e477;
            }
            let _e478 = split;
            previous = _e478;
            continue;
        } else {
            break;
        }
        continuing {
            let _e479 = i_1;
            i_1 = (_e479 + 1i);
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
    var phi_391_: bool;
    var phi_398_: bool;

    let _e394 = (*p_5);
    let _e396 = (*p_5);
    edge = min(_e394.xy, (vec2(1f) - _e396.xy));
    let _e402 = edge[0u];
    let _e404 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e402, _e404));
    let _e407 = fade;
    let _e408 = (_e407 == 0f);
    phi_391_ = _e408;
    if !(_e408) {
        let _e411 = (*p_5)[2u];
        phi_391_ = (_e411 < 0f);
    }
    let _e414 = phi_391_;
    phi_398_ = _e414;
    if !(_e414) {
        let _e417 = (*p_5)[2u];
        phi_398_ = (_e417 > 1f);
    }
    let _e420 = phi_398_;
    if _e420 {
        return 1f;
    }
    let _e421 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e421)));
    let _e427 = (*p_5)[2u];
    z_1 = (_e427 - 0.00024f);
    let _e429 = z_1;
    let _e430 = (*p_5);
    let _e432 = textureSample(shadowMapTexture, shadowMapSampler, _e430.xy);
    v_2 = step(_e429, _e432.x);
    let _e435 = d_1;
    a_1 = (_e435 * vec2<f32>(0.53f, 1.23f));
    let _e437 = d_1;
    b = (_e437 * vec2<f32>(1.23f, -0.53f));
    let _e439 = z_1;
    let _e440 = (*p_5);
    let _e442 = a_1;
    let _e444 = textureSample(shadowMapTexture, shadowMapSampler, (_e440.xy + _e442));
    let _e447 = z_1;
    let _e448 = (*p_5);
    let _e450 = a_1;
    let _e452 = textureSample(shadowMapTexture, shadowMapSampler, (_e448.xy - _e450));
    let _e456 = v_2;
    v_2 = (_e456 + (step(_e439, _e444.x) + step(_e447, _e452.x)));
    let _e458 = z_1;
    let _e459 = (*p_5);
    let _e461 = b;
    let _e463 = textureSample(shadowMapTexture, shadowMapSampler, (_e459.xy + _e461));
    let _e466 = z_1;
    let _e467 = (*p_5);
    let _e469 = b;
    let _e471 = textureSample(shadowMapTexture, shadowMapSampler, (_e467.xy - _e469));
    let _e475 = v_2;
    v_2 = (_e475 + (step(_e458, _e463.x) + step(_e466, _e471.x)));
    let _e477 = v_2;
    let _e479 = fade;
    return mix(1f, (_e477 * 0.2f), _e479);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e395 = (*xz);
    let _e396 = (*motion);
    let _e398 = (*time);
    let _e402 = (*motion)[2u];
    p_6 = ((_e395 - (_e396.xy * _e398)) / vec2(_e402));
    let _e405 = p_6;
    param_14 = _e405;
    let _e406 = noise2_u0028_vf2_u003b((&param_14));
    let _e408 = p_6;
    param_15 = ((_e408 * 2.03f) + vec2(7.1f));
    let _e412 = noise2_u0028_vf2_u003b((&param_15));
    let _e415 = p_6;
    param_16 = ((_e415 * 4.11f) + vec2(2.3f));
    let _e419 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e406) + (0.3f * _e412)) + (0.2f * _e419));
    let _e423 = (*layer)[2u];
    let _e427 = (*layer)[2u];
    let _e430 = n_3;
    return smoothstep(((1f - _e423) - 0.12f), ((1f - _e427) + 0.12f), _e430);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1830_: bool;
    var phi_1837_: bool;
    var phi_1844_: bool;

    phi_1830_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e399 = (*layer_1)[1u];
        phi_1830_ = (_e399 <= 0f);
    }
    let _e402 = phi_1830_;
    phi_1837_ = _e402;
    if !(_e402) {
        let _e405 = (*motion_1)[3u];
        phi_1837_ = (_e405 <= 0f);
    }
    let _e408 = phi_1837_;
    phi_1844_ = _e408;
    if !(_e408) {
        let _e411 = (*l_1)[1u];
        phi_1844_ = (_e411 <= 0.01f);
    }
    let _e414 = phi_1844_;
    if _e414 {
        return 1f;
    }
    let _e416 = (*layer_1)[0u];
    let _e418 = (*layer_1)[1u];
    let _e422 = (*p_7)[1u];
    let _e425 = (*l_1)[1u];
    t_1 = (((_e416 + (0.5f * _e418)) - _e422) / _e425);
    let _e427 = t_1;
    if (_e427 <= 0f) {
        return 1f;
    }
    let _e429 = (*p_7);
    let _e431 = (*l_1);
    let _e433 = t_1;
    param_17 = (_e429.xz + (_e431.xz * _e433));
    let _e436 = (*time_1);
    param_18 = _e436;
    let _e437 = (*layer_1);
    param_19 = _e437;
    let _e438 = (*motion_1);
    param_20 = _e438;
    let _e439 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e441 = (*layer_1)[3u];
    let _e444 = (*layer_1)[1u];
    let _e448 = (*l_1)[1u];
    depth_1 = ((((_e439 * _e441) * _e444) * 0.6f) / _e448);
    let _e450 = depth_1;
    let _e454 = (*motion_1)[3u];
    return mix(1f, exp(-(_e450)), _e454);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e390 = (*v_3);
    let _e391 = (*v_3);
    length2_ = dot(_e390, _e391);
    let _e393 = length2_;
    if (_e393 > 0.00000000000000000001f) {
        let _e395 = (*v_3);
        let _e396 = length2_;
        local_5 = (_e395 * inverseSqrt(_e396));
    } else {
        let _e399 = (*fallback);
        local_5 = _e399;
    }
    let _e400 = local_5;
    return _e400;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_2: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var clouds: f32;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: f32;
    var param_26: vec4<f32>;
    var param_27: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var b_1: vec3<f32>;
    var local_6: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var mapped: f32;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var local_7: f32;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec2<f32>;
    var phi_1950_: bool;

    let _e422 = unnamed_1.sun;
    param_21 = _e422.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e424 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e424;
    let _e425 = world_1;
    param_23 = _e425;
    let _e426 = l_2;
    param_24 = _e426;
    let _e429 = unnamed_1.camera[3u];
    param_25 = _e429;
    let _e431 = unnamed.cloudLayer;
    param_26 = _e431;
    let _e433 = unnamed.cloudMotion;
    param_27 = _e433;
    let _e434 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e434;
    phi_1950_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e438 = unnamed.cascadeView[3u];
        phi_1950_ = (_e438 < 0.5f);
    }
    let _e441 = phi_1950_;
    if _e441 {
        let _e443 = unnamed_1.drawLightProjection;
        let _e444 = world_1;
        let _e445 = surfaceNormal_1;
        let _e447 = (_e444 + (_e445 * 0.022f));
        shadowCoord = (_e443 * vec4<f32>(_e447.x, _e447.y, _e447.z, 1f)).xyz;
        let _e454 = shadowCoord;
        let _e458 = ((_e454.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e458.x;
        shadowCoord[1u] = _e458.y;
        let _e463 = (*through);
        if (_e463 > 0f) {
            let _e465 = shadowCoord;
            let _e467 = unnamed_1.drawLightProjection;
            let _e468 = l_2;
            let _e469 = (*through);
            let _e470 = (_e468 * _e469);
            param_28 = (_e465 + ((_e467 * vec4<f32>(_e470.x, _e470.y, _e470.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e479 = visibility_u0028_vf3_u003b((&param_28));
            let _e480 = clouds;
            return (_e479 * _e480);
        }
        let _e482 = shadowCoord;
        param_29 = _e482;
        let _e483 = visibility_u0028_vf3_u003b((&param_29));
        let _e484 = clouds;
        return (_e483 * _e484);
    }
    let _e486 = (*n_4);
    let _e487 = l_2;
    if (dot(_e486, _e487) < 0f) {
        let _e490 = (*n_4);
        local_6 = -(_e490);
    } else {
        let _e492 = (*n_4);
        local_6 = _e492;
    }
    let _e493 = local_6;
    b_1 = _e493;
    let _e494 = (*through);
    if (_e494 > 0f) {
        let _e496 = world_1;
        let _e497 = l_2;
        let _e498 = (*through);
        param_30 = (_e496 + (_e497 * _e498));
        let _e501 = b_1;
        param_31 = _e501;
        let _e502 = (*dpdx_3);
        param_32 = _e502;
        let _e503 = (*dpdy_3);
        param_33 = _e503;
        let _e504 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_30), (&param_31), (&param_32), (&param_33));
        let _e505 = clouds;
        return (_e504 * _e505);
    }
    let _e507 = world_1;
    param_34 = _e507;
    let _e508 = b_1;
    param_35 = _e508;
    let _e509 = (*dpdx_3);
    param_36 = _e509;
    let _e510 = (*dpdy_3);
    param_37 = _e510;
    let _e511 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_34), (&param_35), (&param_36), (&param_37));
    mapped = _e511;
    let _e512 = mapped;
    if (_e512 > 0f) {
        let _e514 = mapped;
        let _e515 = world_1;
        param_38 = _e515;
        let _e516 = b_1;
        param_39 = _e516;
        let _e517 = l_2;
        param_40 = _e517;
        let _e518 = (*dpdx_3);
        param_41 = _e518;
        let _e519 = (*dpdy_3);
        param_42 = _e519;
        let _e520 = (*depthSlope_1);
        param_43 = _e520;
        let _e521 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_38), (&param_39), (&param_40), (&param_41), (&param_42), (&param_43));
        let _e523 = clouds;
        local_7 = ((_e514 * _e521) * _e523);
    } else {
        local_7 = 0f;
    }
    let _e525 = local_7;
    return _e525;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e387 = (*c_2);
    (*c_2) = clamp(_e387, vec3(0f), vec3(1f));
    let _e391 = (*c_2);
    let _e396 = (*c_2);
    let _e398 = (*c_2);
    return select(((pow(_e391, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e396 * 12.92f), (_e398 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e390 = unnamed.bakedLight[0i];
    let _e393 = (*x);
    let _e394 = (*y);
    let _e397 = textureLoad(environmentMapTexture, (vec2<i32>(_e390.xy) + vec2<i32>(_e393, _e394)), 0i);
    return _e397;
}

fn nearestProbe_u0028_vf3_u003b(n_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var count_2: vec3<i32>;
    var cell: vec3<f32>;
    var last: vec3<f32>;
    var beyond: vec3<f32>;
    var at: vec3<i32>;
    var columns: i32;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var param_44: i32;
    var param_45: i32;
    var across: vec4<f32>;
    var light_2: vec3<f32>;
    var param_46: i32;
    var param_47: i32;
    var param_48: i32;
    var param_49: i32;
    var param_50: i32;
    var param_51: i32;
    var param_52: vec3<f32>;
    var phi_3404_: bool;
    var phi_3411_: bool;

    let _e409 = unnamed.bakedLight[3i];
    count_2 = vec3<i32>(_e409.xyz);
    phi_3404_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e416 = unnamed.bakedLight[0i][2u];
        phi_3404_ = (_e416 < 0.5f);
    }
    let _e419 = phi_3404_;
    phi_3411_ = _e419;
    if !(_e419) {
        let _e422 = count_2[0u];
        phi_3411_ = (_e422 < 1i);
    }
    let _e425 = phi_3411_;
    if _e425 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e426 = world_1;
    let _e429 = unnamed.bakedLight[1i];
    let _e434 = unnamed.bakedLight[2i];
    cell = ((_e426 - _e429.xyz) / _e434.xyz);
    let _e437 = count_2;
    last = vec3<f32>((_e437 - vec3(1i)));
    let _e441 = cell;
    let _e443 = cell;
    let _e444 = last;
    beyond = max(-(_e441), (_e443 - _e444));
    let _e448 = beyond[0u];
    let _e450 = beyond[1u];
    let _e452 = beyond[2u];
    if (max(_e448, max(_e450, _e452)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e456 = cell;
    let _e460 = last;
    at = vec3<i32>(clamp(floor((_e456 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e460));
    let _e466 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e466) / 8i);
    let _e470 = at[2u];
    let _e472 = count_2[1u];
    let _e475 = at[1u];
    let _e478 = count_2[0u];
    let _e481 = at[0u];
    index = ((((_e470 * _e472) + _e475) * _e478) + _e481);
    let _e483 = index;
    let _e484 = columns;
    x_1 = ((_e483 - (i32(floor((f32(_e483) / f32(_e484)))) * _e484)) * 8i);
    let _e496 = unnamed.bakedLight[1i][3u];
    let _e498 = index;
    let _e499 = columns;
    y_1 = (i32(_e496) + ((_e498 / _e499) * 9i));
    let _e503 = x_1;
    param_44 = (_e503 + 3i);
    let _e505 = y_1;
    param_45 = _e505;
    let _e506 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
    if (_e506.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e509 = (*n_5);
    across = vec4<f32>(1f, _e509.x, _e509.y, _e509.z);
    let _e514 = x_1;
    param_46 = _e514;
    let _e515 = y_1;
    param_47 = _e515;
    let _e516 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
    let _e517 = across;
    let _e519 = x_1;
    param_48 = (_e519 + 1i);
    let _e521 = y_1;
    param_49 = _e521;
    let _e522 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
    let _e523 = across;
    let _e525 = x_1;
    param_50 = (_e525 + 2i);
    let _e527 = y_1;
    param_51 = _e527;
    let _e528 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    let _e529 = across;
    light_2 = vec3<f32>(dot(_e516, _e517), dot(_e522, _e523), dot(_e528, _e529));
    let _e532 = light_2;
    let _e536 = unnamed.skyLight[1i];
    let _e541 = unnamed_1.sun[3u];
    param_52 = ((max(_e532, vec3<f32>(0f, 0f, 0f)) * _e536.xyz) * _e541);
    let _e543 = linearToSrgb_u0028_vf3_u003b((&param_52));
    return _e543;
}

fn debugDraw_u0028_() -> i32 {
    let _e387 = surfaceMode[2u];
    return i32(_e387);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_53: vec3<f32>;
    var id: u32;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e401 = (*view);
    if (_e401 == 1i) {
        let _e403 = (*base);
        param_53 = _e403;
        let _e404 = linearToSrgb_u0028_vf3_u003b((&param_53));
        c_3 = _e404;
    } else {
        let _e405 = (*view);
        if (_e405 == 2i) {
            let _e407 = (*n_6);
            c_3 = clamp(((_e407 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e414 = (*view);
            if (_e414 == 3i) {
                let _e416 = (*roughness);
                c_3 = vec3(_e416);
            } else {
                let _e418 = (*view);
                if (_e418 == 4i) {
                    let _e420 = world_1;
                    let _e422 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e420, _e422.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e431 = (*view);
                    if (_e431 == 5i) {
                        let _e433 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e433 + 1i)) * 10368889u) & 16777215u);
                        let _e438 = id;
                        let _e442 = id;
                        let _e447 = id;
                        c_3 = (vec3<f32>(f32((_e438 >> u32(16i))), f32(((_e442 >> u32(8i)) & 255u)), f32((_e447 & 255u))) / vec3(255f));
                    } else {
                        let _e453 = (*view);
                        if (_e453 == 6i) {
                            let _e455 = (*direct);
                            param_54 = _e455;
                            let _e456 = linearToSrgb_u0028_vf3_u003b((&param_54));
                            c_3 = _e456;
                        } else {
                            let _e457 = (*view);
                            if (_e457 == 7i) {
                                let _e459 = (*indirect);
                                param_55 = _e459;
                                let _e460 = linearToSrgb_u0028_vf3_u003b((&param_55));
                                c_3 = _e460;
                            } else {
                                let _e461 = (*view);
                                if (_e461 == 8i) {
                                    let _e463 = (*reflection);
                                    param_56 = _e463;
                                    let _e464 = linearToSrgb_u0028_vf3_u003b((&param_56));
                                    c_3 = _e464;
                                } else {
                                    let _e465 = (*view);
                                    if (_e465 == 9i) {
                                        let _e467 = (*shadow);
                                        c_3 = vec3(_e467);
                                    } else {
                                        let _e469 = (*view);
                                        if (_e469 == 12i) {
                                            let _e471 = (*n_6);
                                            param_57 = _e471;
                                            let _e472 = nearestProbe_u0028_vf3_u003b((&param_57));
                                            c_3 = _e472;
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
    }
    let _e473 = c_3;
    return vec4<f32>(_e473.x, _e473.y, _e473.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e391 = unnamed_1.sun[3u];
    let _e392 = (*c_4);
    (*c_4) = (_e392 * _e391);
    let _e394 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e394 - vec3(0.68f)));
    let _e398 = (*c_4);
    let _e400 = toe;
    let _e402 = toe;
    (*c_4) = (min(_e398, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e400 * 0.34f) / (_e402 + vec3(0.34f))));
    let _e407 = (*c_4);
    (*c_4) = (((_e407 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e413 = (*c_4);
    let _e416 = (*c_4);
    (*c_4) = mix(vec3(dot(_e413, vec3<f32>(0.24f, 0.67f, 0.09f))), _e416, vec3(1.11f));
    let _e420 = (*c_4)[2u];
    let _e424 = (*c_4);
    (*c_4) = (_e424 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e420))));
    let _e426 = (*c_4);
    let _e427 = (*ndc_1);
    let _e428 = (*ndc_1);
    return (_e426 * (1f - (0.105f * dot(_e427, _e428))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_3: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_58: vec2<f32>;
    var param_59: vec2<f32>;
    var param_60: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e399 = (*dir)[1u];
    up = max(_e399, 0f);
    let _e402 = unnamed_1.fog;
    let _e404 = up;
    c_5 = mix(_e402.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e404)));
    let _e408 = c_5;
    let _e409 = up;
    c_5 = mix(_e408, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e409)));
    let _e413 = (*light_3);
    halo = pow(_e413, 9f);
    let _e415 = halo;
    let _e417 = c_5;
    c_5 = (_e417 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e415));
    let _e419 = (*dir);
    let _e421 = up;
    let _e427 = unnamed_1.camera[3u];
    st = ((_e419.xz * (1.65f / (_e421 + 0.085f))) + vec2<f32>((_e427 * 0.009f), 0f));
    let _e431 = st;
    param_58 = _e431;
    let _e432 = noise2_u0028_vf2_u003b((&param_58));
    let _e434 = st;
    param_59 = (_e434 * 2.15f);
    let _e436 = noise2_u0028_vf2_u003b((&param_59));
    let _e439 = st;
    param_60 = (_e439 * 5.2f);
    let _e441 = noise2_u0028_vf2_u003b((&param_60));
    cloud = (((0.55f * _e432) + (0.29f * _e436)) + (0.16f * _e441));
    let _e444 = cloud;
    let _e446 = up;
    cover = (smoothstep(0.48f, 0.72f, _e444) * smoothstep(0.015f, 0.19f, _e446));
    let _e449 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e449)));
    let _e453 = c_5;
    let _e454 = cloudTint;
    let _e455 = halo;
    let _e458 = cover;
    c_5 = mix(_e453, (_e454 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e455)), vec3((_e458 * 0.85f)));
    let _e462 = (*light_3);
    let _e465 = (*light_3);
    let _e470 = c_5;
    c_5 = (_e470 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e462, 74f) * 0.55f) + (0.62f * pow(_e465, 580f)))));
    let _e472 = c_5;
    let _e473 = (*light_3);
    return (_e472 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e473)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_8: f32;

    let _e395 = screenPosition[3u];
    reach_1 = _e395;
    let _e396 = reach_1;
    if (_e396 <= 0f) {
        return 1f;
    }
    let _e398 = screenPosition;
    let _e401 = screenPosition[2u];
    ndc_2 = (_e398.xy / vec2(_e401));
    let _e404 = ndc_2;
    uv_2 = ((_e404 * 0.5f) + vec2(0.5f));
    let _e409 = uv_2[1u];
    uv_2[1u] = (1f - _e409);
    let _e412 = uv_2;
    let _e413 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e412, 0f);
    d_2 = _e413.x;
    let _e415 = d_2;
    if (_e415 >= 0.9999998f) {
        return 1f;
    }
    let _e418 = unnamed.cameraInverse;
    let _e419 = ndc_2;
    let _e420 = d_2;
    hit_1 = (_e418 * vec4<f32>(_e419.x, _e419.y, _e420, 1f));
    let _e426 = hit_1[3u];
    let _e427 = hit_1;
    let _e430 = (_e427.xyz / vec3(_e426));
    hit_1[0u] = _e430.x;
    hit_1[1u] = _e430.y;
    hit_1[2u] = _e430.z;
    let _e437 = hit_1;
    let _e439 = world_1;
    behind = (_e437.xyz - _e439);
    let _e441 = behind;
    let _e442 = world_1;
    let _e444 = unnamed_1.camera;
    if (dot(_e441, (_e442 - _e444.xyz)) > 0f) {
        let _e449 = behind;
        local_8 = length(_e449);
    } else {
        local_8 = 0f;
    }
    let _e451 = local_8;
    gap_1 = _e451;
    let _e452 = reach_1;
    let _e453 = gap_1;
    return smoothstep(0f, _e452, _e453);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e387 = surfaceMode[3u];
    return i32(_e387);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_4: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_61: f32;
    var param_62: f32;
    var param_63: vec3<f32>;

    let _e397 = unnamed_1.fog[3u];
    if (_e397 <= 0f) {
        let _e399 = (*c_6);
        return _e399;
    }
    let _e400 = world_1;
    let _e402 = unnamed_1.camera;
    path = (_e400 - _e402.xyz);
    let _e405 = path;
    dist = length(_e405);
    let _e407 = path;
    let _e408 = dist;
    let _e413 = unnamed_1.sun;
    light_4 = max(0f, dot((_e407 / vec3(max(_e408, 0.001f))), _e413.xyz));
    let _e419 = unnamed_1.fog[3u];
    let _e421 = dist;
    let _e426 = world_1[1u];
    air = (1f - exp(((-(_e419) * max(0f, (_e421 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e426 * 0.05f)), 0f, 1f))))));
    let _e435 = light_4;
    param_61 = _e435;
    let _e436 = hazeColor_u0028_f1_u003b((&param_61));
    let _e437 = light_4;
    param_62 = _e437;
    let _e438 = hazeGlow_u0028_f1_u003b((&param_62));
    airColor = (_e436 + _e438);
    let _e440 = (*c_6);
    let _e441 = airColor;
    param_63 = _e441;
    let _e442 = srgbToLinear_u0028_vf3_u003b((&param_63));
    let _e443 = air;
    return mix(_e440, _e442, vec3(_e443));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e392 = unnamed.rainMap[2i][1u];
    side = i32(_e392);
    let _e394 = side;
    let _e396 = (*at_1);
    (*at_1) = (_e396 & vec2((_e394 - 1i)));
    let _e399 = (*layer_2);
    let _e400 = side;
    let _e406 = (*at_1)[0u];
    let _e411 = (*at_1)[1u];
    let _e413 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e399 * (_e400 >> u32(2i)))) + (_e406 >> u32(2i))), _e411), 0i);
    let _e415 = (*at_1)[0u];
    let _e416 = (_e415 & 3i);
    return select(select(select(_e413[0i], _e413[1i], (1i == _e416)), _e413[2i], (2i == _e416)), _e413[3i], (3i == _e416));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_9: f32;
    var window: vec4<f32>;
    var at_2: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel_1: vec2<i32>;
    var f_2: vec2<f32>;
    var above: vec4<f32>;
    var param_64: vec2<i32>;
    var param_65: i32;
    var param_66: vec2<i32>;
    var param_67: i32;
    var param_68: vec2<i32>;
    var param_69: i32;
    var param_70: vec2<i32>;
    var param_71: i32;
    var covered: vec4<f32>;
    var phi_2287_: bool;

    let _e407 = (*layer_3);
    if (_e407 == 0i) {
        let _e412 = unnamed.rainMap[2i][2u];
        local_9 = _e412;
    } else {
        let _e416 = unnamed.rainMap[2i][3u];
        local_9 = _e416;
    }
    let _e417 = local_9;
    if (_e417 < 0.5f) {
        return 0f;
    }
    let _e419 = (*layer_3);
    let _e422 = unnamed.rainMap[_e419];
    window = _e422;
    let _e423 = (*p_8);
    let _e425 = window;
    let _e428 = (*p_8)[1u];
    let _e434 = unnamed.rainMap[2i][0u];
    let _e437 = (*n_7);
    at_2 = ((((_e423.xz + (_e425.zw * _e428)) / vec2(_e434)) + (_e437.xz * 1.5f)) - vec2(0.5f));
    let _e444 = (*p_8)[1u];
    let _e448 = unnamed.rainMap[2i][0u];
    let _e451 = (*n_7)[1u];
    height = (_e444 + ((1.5f * _e448) * _e451));
    let _e454 = at_2;
    first = floor(_e454);
    let _e456 = first;
    let _e457 = window;
    inside = (_e456 - _e457.xy);
    let _e460 = inside;
    let _e462 = any((_e460 < vec2<f32>(0f, 0f)));
    phi_2287_ = _e462;
    if !(_e462) {
        let _e464 = inside;
        let _e468 = unnamed.rainMap[2i][1u];
        phi_2287_ = any((_e464 >= vec2((_e468 - 1f))));
    }
    let _e474 = phi_2287_;
    if _e474 {
        return 0f;
    }
    let _e475 = first;
    texel_1 = vec2<i32>(_e475);
    let _e477 = at_2;
    let _e478 = first;
    f_2 = (_e477 - _e478);
    let _e480 = texel_1;
    param_64 = _e480;
    let _e481 = (*layer_3);
    param_65 = _e481;
    let _e482 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_64), (&param_65));
    let _e483 = texel_1;
    param_66 = (_e483 + vec2<i32>(1i, 0i));
    let _e485 = (*layer_3);
    param_67 = _e485;
    let _e486 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_66), (&param_67));
    let _e487 = texel_1;
    param_68 = (_e487 + vec2<i32>(0i, 1i));
    let _e489 = (*layer_3);
    param_69 = _e489;
    let _e490 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e491 = texel_1;
    param_70 = (_e491 + vec2<i32>(1i, 1i));
    let _e493 = (*layer_3);
    param_71 = _e493;
    let _e494 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    above = vec4<f32>(_e482, _e486, _e490, _e494);
    let _e496 = above;
    let _e497 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e496 > vec4(_e497)));
    let _e502 = covered[0u];
    let _e504 = covered[1u];
    let _e506 = f_2[0u];
    let _e509 = covered[2u];
    let _e511 = covered[3u];
    let _e513 = f_2[0u];
    let _e516 = f_2[1u];
    return mix(mix(_e502, _e504, _e506), mix(_e509, _e511, _e513), _e516);
}

fn shelterCover_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var count_3: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_14: vec2<f32>;
    var inside_1: f32;
    var edge_1: f32;

    let _e400 = unnamed.weatherData[1i][3u];
    count_3 = i32(_e400);
    let _e404 = unnamed.weatherData[2i];
    let _e409 = unnamed.weatherData[3i][3u];
    slant = (_e404.xy / vec2(max(_e409, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e413 = i_2;
        if (_e413 < 8i) {
            let _e415 = i_2;
            let _e416 = count_3;
            if (_e415 >= _e416) {
                break;
            }
            let _e418 = i_2;
            let _e423 = unnamed.weatherData[(4i + (2i * _e418))];
            lo_1 = _e423.xyz;
            let _e425 = i_2;
            let _e430 = unnamed.weatherData[(5i + (2i * _e425))];
            hi_1 = _e430.xyz;
            let _e433 = lo_1[1u];
            let _e435 = (*p_9)[1u];
            h = (_e433 - _e435);
            let _e437 = h;
            if (_e437 < 0f) {
                continue;
            }
            let _e439 = (*p_9);
            let _e441 = slant;
            let _e442 = h;
            q_14 = (_e439.xz - (_e441 * _e442));
            let _e446 = q_14[0u];
            let _e448 = lo_1[0u];
            let _e451 = hi_1[0u];
            let _e453 = q_14[0u];
            let _e457 = q_14[1u];
            let _e459 = lo_1[2u];
            let _e462 = hi_1[2u];
            let _e464 = q_14[1u];
            inside_1 = min(min((_e446 - _e448), (_e451 - _e453)), min((_e457 - _e459), (_e462 - _e464)));
            let _e468 = h;
            edge_1 = (0.08f + (0.03f * _e468));
            let _e471 = cover_1;
            let _e472 = edge_1;
            let _e474 = edge_1;
            let _e475 = inside_1;
            cover_1 = max(_e471, smoothstep(-(_e472), _e474, _e475));
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = i_2;
            i_2 = (_e478 + 1i);
        }
    }
    let _e480 = cover_1;
    return _e480;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: i32;
    var open: f32;

    let _e402 = unnamed.weatherData[1i][2u];
    flash = _e402;
    let _e403 = flash;
    if (NO_WEATHER || (_e403 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e406 = world_1;
    param_72 = _e406;
    let _e407 = shelterCover_u0028_vf3_u003b((&param_72));
    let _e408 = surfaceNormal_1;
    param_73 = _e408;
    param_74 = vec3<f32>(0f, 1f, 0f);
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
    let _e410 = world_1;
    param_75 = _e410;
    param_76 = _e409;
    param_77 = 0i;
    let _e411 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_75), (&param_76), (&param_77));
    cover_2 = max(_e407, _e411);
    let _e413 = cover_2;
    open = (1f - (0.75f * _e413));
    let _e416 = flash;
    let _e417 = open;
    let _e421 = unnamed.weatherData[3i];
    let _e424 = (*base_1);
    let _e426 = (*metallic);
    let _e429 = (*ao);
    let _e432 = (*n_8)[1u];
    return (((((_e421.xyz * (_e416 * _e417)) * _e424) * (1f - _e426)) * _e429) * (0.35f + (0.65f * max(_e432, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e388 = (*uv_3);
    let _e389 = (*pitch);
    let _e394 = (*pitch);
    return ((vec2(1f) + (_e388 * (_e389 - 2f))) / vec2(_e394));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_3016_: bool;

    let _e388 = (*ray);
    a_2 = abs(_e388);
    let _e391 = a_2[0u];
    let _e393 = a_2[1u];
    let _e394 = (_e391 >= _e393);
    phi_3016_ = _e394;
    if _e394 {
        let _e396 = a_2[0u];
        let _e398 = a_2[2u];
        phi_3016_ = (_e396 >= _e398);
    }
    let _e401 = phi_3016_;
    if _e401 {
        let _e403 = (*ray)[0u];
        return select(1i, 0i, (_e403 >= 0f));
    }
    let _e407 = a_2[1u];
    let _e409 = a_2[2u];
    if (_e407 >= _e409) {
        let _e412 = (*ray)[1u];
        return select(3i, 2i, (_e412 >= 0f));
    }
    let _e416 = (*ray)[2u];
    return select(5i, 4i, (_e416 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_78: vec3<f32>;
    var st_1: vec2<f32>;
    var local_10: f32;
    var local_11: f32;
    var local_12: f32;
    var param_79: vec2<f32>;
    var param_80: f32;

    let _e396 = (*d_3);
    param_78 = _e396;
    let _e397 = pointFace_u0028_vf3_u003b((&param_78));
    face = _e397;
    let _e398 = face;
    if (_e398 < 2i) {
        let _e400 = face;
        if (_e400 == 0i) {
            let _e403 = (*d_3)[2u];
            local_10 = -(_e403);
        } else {
            let _e406 = (*d_3)[2u];
            local_10 = _e406;
        }
        let _e407 = local_10;
        let _e409 = (*d_3)[1u];
        let _e413 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e407, -(_e409)) / vec2(abs(_e413)));
    } else {
        let _e417 = face;
        if (_e417 < 4i) {
            let _e420 = (*d_3)[0u];
            let _e421 = face;
            if (_e421 == 2i) {
                let _e424 = (*d_3)[2u];
                local_11 = _e424;
            } else {
                let _e426 = (*d_3)[2u];
                local_11 = -(_e426);
            }
            let _e428 = local_11;
            let _e431 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e420, _e428) / vec2(abs(_e431)));
        } else {
            let _e435 = face;
            if (_e435 == 4i) {
                let _e438 = (*d_3)[0u];
                local_12 = _e438;
            } else {
                let _e440 = (*d_3)[0u];
                local_12 = -(_e440);
            }
            let _e442 = local_12;
            let _e444 = (*d_3)[1u];
            let _e448 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e442, -(_e444)) / vec2(abs(_e448)));
        }
    }
    let _e452 = face;
    let _e455 = st_1;
    param_79 = ((_e455 * 0.5f) + vec2(0.5f));
    let _e459 = (*pitch_1);
    param_80 = _e459;
    let _e460 = innerTile_u0028_vf2_u003b_f1_u003b((&param_79), (&param_80));
    return (vec2<f32>(f32(_e452), 0f) + _e460);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_81: vec3<f32>;
    var param_82: f32;

    let _e395 = unnamed.localLights[0i][2u];
    c_7 = _e395;
    let _e399 = unnamed.localLights[0i][3u];
    s = _e399;
    let _e400 = c_7;
    let _e402 = (*direction)[0u];
    let _e404 = s;
    let _e406 = (*direction)[2u];
    let _e410 = (*direction)[1u];
    let _e411 = s;
    let _e413 = (*direction)[0u];
    let _e415 = c_7;
    let _e417 = (*direction)[2u];
    param_81 = vec3<f32>(((_e400 * _e402) - (_e404 * _e406)), _e410, ((_e411 * _e413) + (_e415 * _e417)));
    let _e421 = (*pitch_2);
    param_82 = _e421;
    let _e422 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_81), (&param_82));
    return _e422;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e389 = (*face_1);
    let _e390 = (*layer_4);
    let _e395 = (*grid);
    let _e397 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e389 + vec2<f32>(0f, (6f + (8f * _e390)))) / _e395), 0f);
    return _e397.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e393 = (*roughness_1);
    row = (_e393 * 5f);
    let _e395 = (*face_2);
    let _e396 = row;
    let _e398 = (*layer_5);
    lo_2 = (_e395 + vec2<f32>(0f, (floor(_e396) + (8f * _e398))));
    let _e403 = (*face_2);
    let _e404 = row;
    let _e406 = (*layer_5);
    hi_2 = (_e403 + vec2<f32>(0f, (ceil(_e404) + (8f * _e406))));
    let _e411 = lo_2;
    let _e412 = (*grid_1);
    let _e414 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e411 / _e412), 0f);
    let _e416 = hi_2;
    let _e417 = (*grid_1);
    let _e419 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e416 / _e417), 0f);
    let _e421 = row;
    return mix(_e414.xyz, _e419.xyz, vec3(fract(_e421)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_13: vec3<f32>;

    let _e396 = (*i_3);
    let _e401 = unnamed.reflectionData[(4i + (2i * _e396))];
    center_1 = _e401.xyz;
    let _e403 = (*i_3);
    let _e408 = unnamed.reflectionData[(5i + (2i * _e403))];
    extents = _e408.xyz;
    let _e410 = center_1;
    let _e411 = extents;
    let _e413 = (*p_10);
    low = ((_e410 - _e411) - _e413);
    let _e415 = center_1;
    let _e416 = extents;
    let _e418 = (*p_10);
    high = ((_e415 + _e416) - _e418);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e420 = axis;
        if (_e420 < 3i) {
            let _e422 = axis;
            let _e424 = (*r)[_e422];
            if (abs(_e424) >= 0.000001f) {
                let _e427 = t_2;
                let _e428 = axis;
                let _e430 = low[_e428];
                let _e431 = axis;
                let _e433 = (*r)[_e431];
                let _e435 = axis;
                let _e437 = high[_e435];
                let _e438 = axis;
                let _e440 = (*r)[_e438];
                t_2 = min(_e427, max((_e430 / _e433), (_e437 / _e440)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e444 = axis;
            axis = (_e444 + 1i);
        }
    }
    let _e446 = t_2;
    if (_e446 < 100000000000000000000000000000f) {
        let _e448 = (*p_10);
        let _e449 = (*r);
        let _e450 = t_2;
        let _e454 = center_1;
        local_13 = ((_e448 + (_e449 * max(_e450, 0f))) - _e454);
    } else {
        let _e456 = (*r);
        local_13 = _e456;
    }
    let _e457 = local_13;
    return _e457;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_14: f32;

    let _e393 = (*i_4);
    let _e398 = unnamed.reflectionData[(4i + (2i * _e393))];
    shape = _e398;
    let _e399 = (*i_4);
    let _e404 = unnamed.reflectionData[(5i + (2i * _e399))];
    size_2 = _e404;
    let _e405 = size_2;
    let _e407 = (*p_11);
    let _e408 = shape;
    inside_2 = (_e405.xyz - abs((_e407 - _e408.xyz)));
    let _e414 = inside_2[0u];
    let _e416 = inside_2[1u];
    let _e418 = inside_2[2u];
    margin = min(_e414, min(_e416, _e418));
    let _e421 = margin;
    if (_e421 <= 0f) {
        return 0f;
    }
    let _e424 = shape[3u];
    if (_e424 > 0f) {
        let _e426 = margin;
        let _e428 = shape[3u];
        local_14 = min((_e426 / _e428), 1f);
    } else {
        local_14 = 1f;
    }
    let _e431 = local_14;
    return _e431;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e389 = (*d_4);
    a_3 = abs(_e389);
    let _e391 = (*d_4);
    let _e394 = a_3[0u];
    let _e396 = a_3[1u];
    let _e399 = a_3[2u];
    p_12 = (_e391.xy / vec2(((_e394 + _e396) + _e399)));
    let _e404 = (*d_4)[2u];
    if (_e404 < 0f) {
        let _e406 = p_12;
        let _e412 = p_12[0u];
        let _e416 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e406.yx)) * vec2<f32>(select(-1f, 1f, (_e412 >= 0f)), select(-1f, 1f, (_e416 >= 0f))));
    }
    let _e421 = p_12;
    return ((_e421 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_4: vec3<i32>;
    var spacing: vec3<f32>;
    var last_1: vec3<f32>;
    var cell_1: vec3<f32>;
    var beyond_1: vec3<f32>;
    var inside_3: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns_1: i32;
    var across_1: vec4<f32>;
    var light_5: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight_1: f32;
    var at_3: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_88: i32;
    var param_89: i32;
    var param_90: i32;
    var param_91: i32;
    var param_92: i32;
    var param_93: i32;
    var param_94: i32;
    var param_95: i32;

    let _e434 = unnamed.bakedLight[3i];
    count_4 = vec3<i32>(_e434.xyz);
    let _e438 = count_4[0u];
    if (_e438 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e442 = unnamed.bakedLight[2i];
    spacing = _e442.xyz;
    let _e444 = count_4;
    last_1 = vec3<f32>((_e444 - vec3(1i)));
    let _e448 = world_1;
    let _e451 = unnamed.bakedLight[1i];
    let _e454 = spacing;
    cell_1 = ((_e448 - _e451.xyz) / _e454);
    let _e456 = cell_1;
    let _e458 = cell_1;
    let _e459 = last_1;
    beyond_1 = max(max(-(_e456), (_e458 - _e459)), vec3<f32>(0f, 0f, 0f));
    let _e464 = beyond_1[0u];
    let _e466 = beyond_1[1u];
    let _e468 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e464, max(_e466, _e468)))), 1f);
    let _e474 = inside_3;
    if (_e474 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e477 = spacing[0u];
    let _e479 = spacing[1u];
    let _e481 = spacing[2u];
    nearest = min(_e477, min(_e479, _e481));
    let _e484 = world_1;
    let _e485 = (*n_9);
    let _e487 = (*v_4);
    let _e491 = nearest;
    from_ = (_e484 + ((((_e485 * 0.6f) + (_e487 * 0.4f)) * 0.25f) * _e491));
    let _e494 = cell_1;
    let _e496 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e494), vec3<f32>(0f, 0f, 0f), _e496));
    let _e499 = cell_1;
    let _e500 = low_1;
    part = clamp((_e499 - vec3<f32>(_e500)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e507 = unnamed.bakedLight[0i][2u];
    columns_1 = (i32(_e507) / 8i);
    let _e510 = (*n_9);
    across_1 = vec4<f32>(1f, _e510.x, _e510.y, _e510.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e515 = i_5;
        if (_e515 < 8i) {
            let _e517 = i_5;
            let _e519 = i_5;
            let _e523 = i_5;
            corner = vec3<i32>((_e517 & 1i), ((_e519 >> u32(1i)) & 1i), (_e523 >> u32(2i)));
            let _e527 = part;
            let _e530 = part;
            let _e531 = corner;
            share = mix((vec3(1f) - _e527), _e530, vec3<f32>(_e531));
            let _e535 = share[0u];
            let _e537 = share[1u];
            let _e540 = share[2u];
            weight_1 = ((_e535 * _e537) * _e540);
            let _e542 = weight_1;
            if (_e542 < 0.0001f) {
                continue;
            }
            let _e544 = low_1;
            let _e545 = corner;
            let _e547 = count_4;
            at_3 = min((_e544 + _e545), (_e547 - vec3(1i)));
            let _e552 = at_3[2u];
            let _e554 = count_4[1u];
            let _e557 = at_3[1u];
            let _e560 = count_4[0u];
            let _e563 = at_3[0u];
            index_1 = ((((_e552 * _e554) + _e557) * _e560) + _e563);
            let _e565 = index_1;
            let _e566 = columns_1;
            x_2 = ((_e565 - (i32(floor((f32(_e565) / f32(_e566)))) * _e566)) * 8i);
            let _e578 = unnamed.bakedLight[1i][3u];
            let _e580 = index_1;
            let _e581 = columns_1;
            y_2 = (i32(_e578) + ((_e580 / _e581) * 9i));
            let _e587 = unnamed.bakedLight[1i];
            let _e589 = at_3;
            let _e591 = spacing;
            probe = (_e587.xyz + (vec3<f32>(_e589) * _e591));
            let _e594 = probe;
            let _e595 = world_1;
            param_83 = (_e594 - _e595);
            let _e597 = (*n_9);
            param_84 = _e597;
            let _e598 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_83), (&param_84));
            let _e599 = (*n_9);
            facing = ((0.5f * dot(_e598, _e599)) + 0.5f);
            let _e603 = facing;
            let _e604 = facing;
            let _e607 = weight_1;
            weight_1 = (_e607 * ((_e603 * _e604) + 0.05f));
            let _e609 = from_;
            let _e610 = probe;
            away_1 = (_e609 - _e610);
            let _e612 = away_1;
            range = length(_e612);
            let _e614 = x_2;
            let _e616 = y_2;
            let _e622 = away_1;
            param_85 = _e622;
            let _e623 = (*n_9);
            param_86 = _e623;
            let _e624 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_85), (&param_86));
            param_87 = _e624;
            let _e625 = octahedral_u0028_vf3_u003b((&param_87));
            tile = ((vec2<f32>(f32(_e614), f32((_e616 + 1i))) + vec2(1f)) + (_e625 * 6f));
            let _e630 = unnamed.bakedLight[0i];
            let _e632 = tile;
            let _e634 = textureDimensions(environmentMapTexture, 0i);
            let _e638 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e630.xy + _e632) / vec2<f32>(vec2<i32>(_e634))), 0f);
            moments = _e638.xy;
            let _e640 = range;
            let _e642 = moments[0u];
            if (_e640 > _e642) {
                let _e645 = moments[1u];
                let _e647 = moments[0u];
                let _e649 = moments[0u];
                variance = abs((_e645 - (_e647 * _e649)));
                let _e653 = range;
                let _e655 = moments[0u];
                past = (_e653 - _e655);
                let _e657 = variance;
                let _e658 = variance;
                let _e659 = past;
                let _e660 = past;
                seen = (_e657 / max((_e658 + (_e659 * _e660)), 0.00000001f));
                let _e665 = seen;
                let _e666 = seen;
                let _e668 = seen;
                let _e671 = weight_1;
                weight_1 = (_e671 * max(((_e665 * _e666) * _e668), 0.0001f));
            }
            let _e673 = x_2;
            param_88 = (_e673 + 3i);
            let _e675 = y_2;
            param_89 = _e675;
            let _e676 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_88), (&param_89));
            if (_e676.x < 0.5f) {
                let _e679 = weight_1;
                weight_1 = (_e679 * 0.001f);
            }
            let _e681 = weight_1;
            let _e682 = x_2;
            param_90 = _e682;
            let _e683 = y_2;
            param_91 = _e683;
            let _e684 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_90), (&param_91));
            let _e685 = across_1;
            let _e687 = x_2;
            param_92 = (_e687 + 1i);
            let _e689 = y_2;
            param_93 = _e689;
            let _e690 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_92), (&param_93));
            let _e691 = across_1;
            let _e693 = x_2;
            param_94 = (_e693 + 2i);
            let _e695 = y_2;
            param_95 = _e695;
            let _e696 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_94), (&param_95));
            let _e697 = across_1;
            let _e702 = light_5;
            light_5 = (_e702 + (max(vec3<f32>(dot(_e684, _e685), dot(_e690, _e691), dot(_e696, _e697)), vec3<f32>(0f, 0f, 0f)) * _e681));
            let _e704 = weight_1;
            let _e705 = total;
            total = (_e705 + _e704);
            continue;
        } else {
            break;
        }
        continuing {
            let _e707 = i_5;
            i_5 = (_e707 + 1i);
        }
    }
    let _e709 = light_5;
    let _e710 = total;
    let _e713 = (_e709 / vec3(max(_e710, 0.000000000001f)));
    let _e714 = inside_3;
    return vec4<f32>(_e713.x, _e713.y, _e713.z, _e714);
}

fn lightmapLight_u0028_vf3_u003b(n_10: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_96: i32;
    var param_97: i32;
    var at_4: vec2<f32>;
    var size_3: vec2<f32>;
    var light_6: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;

    let _e400 = lightmapCoord_1[2u];
    chart = i32((_e400 + 0.5f));
    let _e406 = unnamed.bakedLight[0i][2u];
    width = i32(_e406);
    let _e408 = chart;
    let _e409 = width;
    let _e420 = unnamed.bakedLight[2i][3u];
    let _e422 = chart;
    let _e423 = width;
    param_96 = (_e408 - (i32(floor((f32(_e408) / f32(_e409)))) * _e409));
    param_97 = (i32(_e420) + (_e422 / _e423));
    let _e426 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_96), (&param_97));
    place = _e426;
    let _e429 = unnamed.bakedLight[0i];
    let _e431 = place;
    let _e436 = lightmapCoord_1;
    let _e439 = place;
    at_4 = (((_e429.xy + _e431.xy) + vec2(0.5f)) + (clamp(_e436.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e439.zw - vec2(1f))));
    let _e445 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e445));
    let _e448 = at_4;
    let _e449 = size_3;
    let _e451 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e448 / _e449), 0f);
    light_6 = _e451.xyz;
    let _e453 = at_4;
    let _e457 = unnamed.bakedLight[0i][3u];
    let _e460 = size_3;
    let _e462 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e453 + vec2<f32>(0f, _e457)) / _e460), 0f);
    from_1 = _e462.xyz;
    let _e464 = from_1;
    let _e465 = surfaceNormal_1;
    param_98 = _e465;
    let _e466 = (*n_10);
    param_99 = _e466;
    let _e467 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    flatLight = (1f + max(dot(_e464, _e467), 0f));
    let _e471 = light_6;
    let _e472 = from_1;
    let _e473 = (*n_10);
    let _e476 = flatLight;
    return (_e471 * clamp(((1f + dot(_e472, _e473)) / _e476), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_15: vec4<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var phi_5442_: bool;

    phi_5442_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e396 = unnamed.bakedLight[0i][2u];
        phi_5442_ = (_e396 < 0.5f);
    }
    let _e399 = phi_5442_;
    if _e399 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e402 = unnamed.skyLight[1i];
    let _e403 = _e402.xyz;
    let _e409 = lightmapCoord_1[2u];
    if (_e409 > -0.5f) {
        let _e411 = (*n_11);
        param_100 = _e411;
        let _e412 = lightmapLight_u0028_vf3_u003b((&param_100));
        local_15 = vec4<f32>(_e412.x, _e412.y, _e412.z, 1f);
    } else {
        let _e417 = (*n_11);
        param_101 = _e417;
        let _e418 = (*v_5);
        param_102 = _e418;
        let _e419 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
        local_15 = _e419;
    }
    let _e420 = local_15;
    return (vec4<f32>(_e403.x, _e403.y, _e403.z, 1f) * _e420);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4927_: bool;

    phi_4927_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e390 = unnamed.reflectionData[3i][0u];
        phi_4927_ = (_e390 < 0.5f);
    }
    let _e393 = phi_4927_;
    if _e393 {
        return 1f;
    }
    let _e394 = gl_FragCoord_1;
    let _e397 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e394.xy), 0i);
    return _e397.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e388 = (*ndc_3);
    uv_4 = ((_e388.xy * 0.5f) + vec2(0.5f));
    let _e394 = uv_4[1u];
    uv_4[1u] = (1f - _e394);
    let _e397 = uv_4;
    return _e397;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var fade_1: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var origin_1: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_16: f32;
    var last_2: f32;
    var found: f32;
    var k_1: i32;
    var f_3: f32;
    var t_3: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_5: f32;
    var param_103: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_104: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_105: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_106: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_107: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_4301_: bool;
    var phi_4308_: bool;
    var phi_4316_: bool;
    var phi_4323_: bool;
    var phi_4483_: bool;
    var phi_4504_: bool;

    let _e445 = unnamed.reflectionData[0i];
    settings = _e445;
    let _e448 = unnamed.reflectionData[1i];
    history = _e448;
    phi_4301_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e453 = unnamed.reflectionData[3i][1u];
        phi_4301_ = (_e453 < 0.5f);
    }
    let _e456 = phi_4301_;
    phi_4308_ = _e456;
    if !(_e456) {
        let _e459 = history[2u];
        phi_4308_ = (_e459 < 0.5f);
    }
    let _e462 = phi_4308_;
    phi_4316_ = _e462;
    if !(_e462) {
        let _e464 = (*roughness_2);
        let _e466 = history[0u];
        phi_4316_ = (_e464 >= _e466);
    }
    let _e469 = phi_4316_;
    phi_4323_ = _e469;
    if !(_e469) {
        let _e472 = settings[0u];
        phi_4323_ = (_e472 <= 0f);
    }
    let _e475 = phi_4323_;
    if _e475 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e476 = (*v_6);
    let _e478 = (*n_12);
    r_1 = reflect(-(_e476), _e478);
    let _e481 = history[0u];
    let _e484 = history[0u];
    let _e485 = (*roughness_2);
    let _e488 = r_1;
    let _e489 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e481), _e484, _e485)) * (1f - smoothstep(0.55f, 0.9f, dot(_e488, _e489))));
    let _e494 = fade_1;
    if (_e494 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e497 = settings[1u];
    reach_2 = _e497;
    let _e499 = settings[3u];
    thickness = _e499;
    let _e501 = settings[2u];
    steps = i32(_e501);
    let _e504 = unnamed_1.camera;
    let _e506 = world_1;
    eyeDistance = distance(_e504.xyz, _e506);
    let _e508 = world_1;
    let _e509 = (*n_12);
    let _e510 = eyeDistance;
    start_1 = (_e508 + (_e509 * max(0.01f, (0.002f * _e510))));
    let _e517 = unnamed.reflectionMatrices[0i];
    let _e518 = start_1;
    origin_1 = (_e517 * vec4<f32>(_e518.x, _e518.y, _e518.z, 1f));
    let _e526 = unnamed.reflectionMatrices[0i];
    let _e527 = r_1;
    along = (_e526 * vec4<f32>(_e527.x, _e527.y, _e527.z, 0f));
    let _e534 = history[1u];
    if (_e534 < 0f) {
        local_16 = 0f;
    } else {
        let _e536 = gl_FragCoord_1;
        let _e539 = history[1u];
        local_16 = fract((52.982918f * fract(dot((_e536.xy + vec2((5.588238f * _e539))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e547 = local_16;
    early = _e547;
    last_2 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e548 = k_1;
        if (_e548 <= 64i) {
            let _e550 = k_1;
            let _e551 = steps;
            if (_e550 > _e551) {
                break;
            }
            let _e553 = k_1;
            let _e555 = early;
            let _e557 = steps;
            f_3 = ((f32(_e553) - _e555) / f32(_e557));
            let _e560 = reach_2;
            let _e561 = f_3;
            let _e563 = f_3;
            t_3 = ((_e560 * _e561) * _e563);
            let _e565 = origin_1;
            let _e566 = along;
            let _e567 = t_3;
            clip_1 = (_e565 + (_e566 * _e567));
            let _e571 = clip_1[3u];
            if (_e571 <= 0f) {
                break;
            }
            let _e573 = clip_1;
            let _e576 = clip_1[3u];
            ndc_4 = (_e573.xyz / vec3(_e576));
            let _e579 = ndc_4;
            let _e583 = any((abs(_e579.xy) > vec2<f32>(1f, 1f)));
            phi_4483_ = _e583;
            if !(_e583) {
                let _e586 = ndc_4[2u];
                phi_4483_ = (_e586 > 1f);
            }
            let _e589 = phi_4483_;
            if _e589 {
                break;
            }
            let _e590 = ndc_4;
            param_103 = _e590;
            let _e591 = historyUV_u0028_vf3_u003b((&param_103));
            let _e592 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e591, 0f);
            d_5 = _e592.x;
            let _e594 = d_5;
            let _e595 = (_e594 < 0.9999998f);
            phi_4504_ = _e595;
            if _e595 {
                let _e596 = d_5;
                let _e598 = ndc_4[2u];
                phi_4504_ = (_e596 < _e598);
            }
            let _e601 = phi_4504_;
            if _e601 {
                let _e604 = unnamed.reflectionMatrices[1i];
                let _e605 = ndc_4;
                let _e606 = _e605.xy;
                let _e607 = d_5;
                h_1 = (_e604 * vec4<f32>(_e606.x, _e606.y, _e607, 1f));
                let _e613 = unnamed_1.camera;
                let _e615 = start_1;
                let _e616 = r_1;
                let _e617 = t_3;
                let _e622 = unnamed_1.camera;
                let _e624 = h_1;
                let _e627 = h_1[3u];
                gap_2 = (distance(_e613.xyz, (_e615 + (_e616 * _e617))) - distance(_e622.xyz, (_e624.xyz / vec3(_e627))));
                let _e632 = gap_2;
                let _e633 = thickness;
                let _e634 = t_3;
                let _e635 = last_2;
                if (_e632 < (_e633 + (_e634 - _e635))) {
                    let _e639 = t_3;
                    found = _e639;
                    break;
                }
            }
            let _e640 = t_3;
            last_2 = _e640;
            continue;
        } else {
            break;
        }
        continuing {
            let _e641 = k_1;
            k_1 = (_e641 + 1i);
        }
    }
    let _e643 = found;
    if (_e643 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e645 = last_2;
    lo_3 = _e645;
    let _e646 = found;
    hi_3 = _e646;
    k_2 = 0i;
    loop {
        let _e647 = k_2;
        if (_e647 < 6i) {
            let _e649 = lo_3;
            let _e650 = hi_3;
            mid = (0.5f * (_e649 + _e650));
            let _e653 = origin_1;
            let _e654 = along;
            let _e655 = mid;
            clip_2 = (_e653 + (_e654 * _e655));
            let _e658 = clip_2;
            let _e661 = clip_2[3u];
            ndc_5 = (_e658.xyz / vec3(_e661));
            let _e664 = ndc_5;
            param_104 = _e664;
            let _e665 = historyUV_u0028_vf3_u003b((&param_104));
            let _e666 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e665, 0f);
            d_6 = _e666.x;
            let _e668 = d_6;
            let _e670 = ndc_5[2u];
            if (_e668 < _e670) {
                let _e672 = mid;
                hi_3 = _e672;
            } else {
                let _e673 = mid;
                lo_3 = _e673;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e674 = k_2;
            k_2 = (_e674 + 1i);
        }
    }
    let _e676 = origin_1;
    let _e677 = along;
    let _e678 = hi_3;
    clip_3 = (_e676 + (_e677 * _e678));
    let _e681 = clip_3;
    let _e684 = clip_3[3u];
    ndc_6 = (_e681.xyz / vec3(_e684));
    let _e687 = ndc_6;
    param_105 = _e687;
    let _e688 = historyUV_u0028_vf3_u003b((&param_105));
    uv_5 = _e688;
    let _e689 = uv_5;
    let _e690 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e689, 0f);
    d_7 = _e690.x;
    let _e692 = d_7;
    if (_e692 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e696 = unnamed.reflectionMatrices[1i];
    let _e697 = ndc_6;
    let _e698 = _e697.xy;
    let _e699 = d_7;
    h_2 = (_e696 * vec4<f32>(_e698.x, _e698.y, _e699, 1f));
    let _e704 = h_2;
    let _e707 = h_2[3u];
    hit_2 = (_e704.xyz / vec3(_e707));
    let _e712 = unnamed.reflectionMatrices[2i];
    let _e713 = hit_2;
    before = (_e712 * vec4<f32>(_e713.x, _e713.y, _e713.z, 1f));
    let _e720 = before[3u];
    if (_e720 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e722 = before;
    let _e725 = before[3u];
    previous_1 = (_e722.xyz / vec3(_e725));
    let _e728 = previous_1;
    if any((abs(_e728.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e733 = previous_1;
    param_106 = _e733;
    let _e734 = historyUV_u0028_vf3_u003b((&param_106));
    back = _e734;
    let _e735 = back;
    let _e736 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e735, 0f);
    pd = _e736.x;
    let _e738 = pd;
    if (_e738 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e742 = unnamed.reflectionMatrices[3i];
    let _e743 = previous_1;
    let _e744 = _e743.xy;
    let _e745 = pd;
    ph = (_e742 * vec4<f32>(_e744.x, _e744.y, _e745, 1f));
    let _e750 = thickness;
    let _e753 = unnamed_1.camera;
    let _e755 = hit_2;
    tolerance = max((0.5f * _e750), (0.02f * distance(_e753.xyz, _e755)));
    let _e759 = ph;
    let _e762 = ph[3u];
    let _e765 = hit_2;
    let _e767 = tolerance;
    if (distance((_e759.xyz / vec3(_e762)), _e765) > _e767) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e769 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e769));
    let _e772 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e772));
    let _e777 = back;
    let _e778 = size_4;
    let _e781 = limit_1;
    let _e783 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e777, (vec2(0.5f) / _e778), _e781), 0f);
    c_8 = _e783.xyz;
    let _e785 = (*roughness_2);
    let _e786 = (*roughness_2);
    let _e788 = hi_3;
    let _e791 = unnamed_1.camera;
    let _e793 = hit_2;
    spread = min((((_e785 * _e786) * _e788) / max(distance(_e791.xyz, _e793), 0.1f)), 0.05f);
    let _e798 = spread;
    let _e800 = size_4[1u];
    if ((_e798 * _e800) >= 1f) {
        let _e803 = spread;
        let _e805 = size_4[1u];
        let _e808 = size_4[0u];
        let _e810 = spread;
        o = vec2<f32>(((_e803 * _e805) / _e808), _e810);
        let _e812 = back;
        let _e813 = o;
        let _e815 = size_4;
        let _e818 = limit_1;
        let _e820 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e812 + _e813), (vec2(0.5f) / _e815), _e818), 0f);
        let _e822 = c_8;
        c_8 = (_e822 + _e820.xyz);
        let _e824 = back;
        let _e825 = o;
        let _e827 = size_4;
        let _e830 = limit_1;
        let _e832 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e824 - _e825), (vec2(0.5f) / _e827), _e830), 0f);
        let _e834 = c_8;
        c_8 = (_e834 + _e832.xyz);
        let _e836 = back;
        let _e838 = o[0u];
        let _e840 = o[1u];
        let _e844 = size_4;
        let _e847 = limit_1;
        let _e849 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e836 + vec2<f32>(_e838, -(_e840))), (vec2(0.5f) / _e844), _e847), 0f);
        let _e851 = c_8;
        c_8 = (_e851 + _e849.xyz);
        let _e853 = back;
        let _e855 = o[0u];
        let _e858 = o[1u];
        let _e861 = size_4;
        let _e864 = limit_1;
        let _e866 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e853 + vec2<f32>(-(_e855), _e858)), (vec2(0.5f) / _e861), _e864), 0f);
        let _e868 = c_8;
        c_8 = (_e868 + _e866.xyz);
        let _e870 = c_8;
        c_8 = (_e870 * 0.2f);
    }
    let _e873 = surfaceMode[1u];
    if (_e873 < 0.5f) {
        let _e875 = c_8;
        param_107 = _e875;
        let _e876 = srgbToLinear_u0028_vf3_u003b((&param_107));
        c_8 = _e876;
    }
    let _e879 = unnamed_1.sun[3u];
    let _e881 = c_8;
    c_8 = (_e881 / vec3(max(_e879, 0.000001f)));
    let _e884 = uv_5;
    let _e885 = uv_5;
    let _e889 = back;
    let _e890 = back;
    edge_2 = min(min(_e884, (vec2(1f) - _e885)), min(_e889, (vec2(1f) - _e890)));
    let _e895 = fade_1;
    let _e897 = edge_2[0u];
    let _e899 = edge_2[1u];
    confidence = (_e895 * smoothstep(0f, 0.06f, min(_e897, _e899)));
    let _e903 = hi_3;
    let _e904 = reach_2;
    let _e908 = confidence;
    confidence = (_e908 * (1f - smoothstep(0.75f, 1f, (_e903 / _e904))));
    let _e910 = c_8;
    let _e911 = max(_e910, vec3<f32>(0f, 0f, 0f));
    let _e912 = confidence;
    let _e914 = settings[0u];
    return vec4<f32>(_e911.x, _e911.y, _e911.z, (_e912 * _e914));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var baked: vec4<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_15: vec4<f32>;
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
    var i_6: i32;
    var w: f32;
    var param_113: i32;
    var param_114: vec3<f32>;
    var scale: f32;
    var param_115: i32;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: f32;
    var param_120: vec2<f32>;
    var param_121: f32;
    var param_122: f32;
    var param_123: vec2<f32>;
    var param_124: vec3<f32>;
    var param_125: f32;
    var param_126: vec2<f32>;
    var param_127: f32;
    var param_128: vec2<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: vec2<f32>;
    var param_132: f32;
    var param_133: f32;
    var param_134: vec2<f32>;
    var param_135: vec3<f32>;
    var param_136: f32;
    var param_137: vec2<f32>;
    var param_138: f32;
    var param_139: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_140: vec2<f32>;
    var param_141: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_4: vec3<f32>;

    let _e456 = unnamed.localLights[0i][1u];
    intensity = _e456;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e457 = (*n_13);
    param_108 = _e457;
    let _e458 = (*v_7);
    param_109 = _e458;
    let _e459 = (*roughness_3);
    param_110 = _e459;
    let _e460 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_108), (&param_109), (&param_110));
    traced = _e460;
    let _e461 = screenOcclusion_u0028_();
    let _e462 = (*ao_1);
    (*ao_1) = (_e462 * _e461);
    let _e464 = (*n_13);
    param_111 = _e464;
    let _e465 = (*v_7);
    param_112 = _e465;
    let _e466 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_111), (&param_112));
    baked = _e466;
    let _e467 = intensity;
    if (_e467 < 0f) {
        let _e469 = baked;
        let _e472 = baked[3u];
        let _e475 = (*base_2);
        let _e477 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e469.xyz, vec3(_e472)) * _e475) * (1f - _e477));
        let _e481 = traced[3u];
        if (_e481 > 0f) {
            let _e483 = (*n_13);
            let _e484 = (*v_7);
            nv = clamp(dot(_e483, _e484), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e487 = (*roughness_3);
            let _e488 = c0_;
            let _e490 = c1_;
            q_15 = ((_e488 * _e487) + _e490);
            let _e493 = q_15[0u];
            let _e495 = q_15[0u];
            let _e497 = nv;
            let _e502 = q_15[0u];
            let _e505 = q_15[1u];
            a004_ = ((min((_e493 * _e495), exp2((-9.28f * _e497))) * _e502) + _e505);
            let _e507 = a004_;
            let _e509 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e507) + _e509.zw);
            let _e512 = traced;
            let _e515 = traced[3u];
            let _e517 = (*base_2);
            let _e518 = (*metallic_1);
            let _e522 = ab[0u];
            let _e525 = ab[1u];
            let _e529 = (*ao_1);
            (*reflection_1) = (((_e512.xyz * _e515) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e517, vec3(_e518)) * _e522) + vec3(_e525))) * _e529);
        }
        let _e531 = ambient;
        let _e532 = (*ao_1);
        let _e534 = (*reflection_1);
        return ((_e531 * _e532) + _e534);
    }
    let _e539 = unnamed.reflectionData[2i][1u];
    layers = max(_e539, 1f);
    let _e541 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e541));
    let _e544 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e544).x) / 6f);
    let _e552 = unnamed.bakedLight[3i][3u];
    if (_e552 > 0f) {
        let _e557 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e557;
        let _e558 = textureDimensions(environmentMapTexture, 0i);
        let _e561 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e558)) / vec2(_e561));
    }
    let _e564 = (*v_7);
    let _e566 = (*n_13);
    r_2 = reflect(-(_e564), _e566);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e571 = unnamed.reflectionData[2i][0u];
    probes = i32(_e571);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e573 = i_6;
        if (_e573 < 4i) {
            let _e575 = i_6;
            let _e576 = probes;
            let _e578 = rest;
            if ((_e575 >= _e576) || (_e578 <= 0f)) {
                break;
            }
            let _e581 = i_6;
            param_113 = _e581;
            let _e582 = world_1;
            param_114 = _e582;
            let _e583 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_113), (&param_114));
            let _e584 = rest;
            w = min(_e583, _e584);
            let _e586 = w;
            if (_e586 <= 0f) {
                continue;
            }
            let _e588 = w;
            let _e589 = i_6;
            let _e595 = unnamed.reflectionData[(5i + (2i * _e589))][3u];
            scale = (_e588 * _e595);
            let _e597 = scale;
            let _e598 = i_6;
            param_115 = _e598;
            let _e599 = world_1;
            param_116 = _e599;
            let _e600 = r_2;
            param_117 = _e600;
            let _e601 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_115), (&param_116), (&param_117));
            param_118 = _e601;
            let _e602 = pitch_3;
            param_119 = _e602;
            let _e603 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
            let _e604 = i_6;
            param_120 = _e603;
            param_121 = f32((_e604 + 1i));
            let _e607 = (*roughness_3);
            param_122 = _e607;
            let _e608 = grid_2;
            param_123 = _e608;
            let _e609 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_120), (&param_121), (&param_122), (&param_123));
            let _e611 = prefiltered;
            prefiltered = (_e611 + (_e609 * _e597));
            let _e613 = scale;
            let _e614 = (*n_13);
            param_124 = _e614;
            let _e615 = pitch_3;
            param_125 = _e615;
            let _e616 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_124), (&param_125));
            let _e617 = i_6;
            param_126 = _e616;
            param_127 = f32((_e617 + 1i));
            let _e620 = grid_2;
            param_128 = _e620;
            let _e621 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_126), (&param_127), (&param_128));
            let _e623 = irradianceOverPi;
            irradianceOverPi = (_e623 + (_e621 * _e613));
            let _e625 = w;
            let _e626 = rest;
            rest = (_e626 - _e625);
            continue;
        } else {
            break;
        }
        continuing {
            let _e628 = i_6;
            i_6 = (_e628 + 1i);
        }
    }
    let _e630 = rest;
    if (_e630 > 0f) {
        let _e632 = rest;
        let _e633 = intensity;
        let _e635 = r_2;
        param_129 = _e635;
        let _e636 = pitch_3;
        param_130 = _e636;
        let _e637 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_129), (&param_130));
        param_131 = _e637;
        param_132 = 0f;
        let _e638 = (*roughness_3);
        param_133 = _e638;
        let _e639 = grid_2;
        param_134 = _e639;
        let _e640 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_131), (&param_132), (&param_133), (&param_134));
        let _e642 = prefiltered;
        prefiltered = (_e642 + (_e640 * (_e632 * _e633)));
        let _e644 = rest;
        let _e645 = intensity;
        let _e647 = (*n_13);
        param_135 = _e647;
        let _e648 = pitch_3;
        param_136 = _e648;
        let _e649 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_135), (&param_136));
        param_137 = _e649;
        param_138 = 0f;
        let _e650 = grid_2;
        param_139 = _e650;
        let _e651 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_137), (&param_138), (&param_139));
        let _e653 = irradianceOverPi;
        irradianceOverPi = (_e653 + (_e651 * (_e644 * _e645)));
    }
    let _e656 = baked[3u];
    if (_e656 > 0f) {
        let _e658 = baked;
        let _e661 = irradianceOverPi;
        dark = min(1f, (dot(_e658.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e661, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e666 = dark;
        let _e668 = baked[3u];
        let _e670 = prefiltered;
        prefiltered = (_e670 * mix(1f, _e666, _e668));
        let _e672 = irradianceOverPi;
        let _e673 = baked;
        let _e676 = baked[3u];
        irradianceOverPi = mix(_e672, _e673.xyz, vec3(_e676));
    }
    let _e679 = prefiltered;
    let _e680 = traced;
    let _e683 = traced[3u];
    prefiltered = mix(_e679, _e680.xyz, vec3(_e683));
    let _e686 = (*n_13);
    let _e687 = (*v_7);
    let _e690 = (*roughness_3);
    param_140 = vec2<f32>(clamp(dot(_e686, _e687), 0f, 1f), _e690);
    let _e692 = pitch_3;
    param_141 = _e692;
    let _e693 = innerTile_u0028_vf2_u003b_f1_u003b((&param_140), (&param_141));
    lut = _e693;
    let _e694 = lut;
    let _e696 = grid_2;
    let _e698 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e694 + vec2<f32>(0f, 7f)) / _e696), 0f);
    ab_1 = _e698.xy;
    let _e700 = (*base_2);
    let _e701 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e700, vec3(_e701));
    let _e704 = f0_;
    let _e706 = ab_1[0u];
    let _e709 = ab_1[1u];
    f_4 = ((_e704 * _e706) + vec3(_e709));
    let _e712 = (*ao_1);
    let _e713 = prefiltered;
    let _e715 = f_4;
    (*reflection_1) = ((_e713 * _e712) * _e715);
    let _e717 = (*reflection_1);
    let _e718 = (*ao_1);
    let _e719 = irradianceOverPi;
    let _e721 = (*base_2);
    let _e723 = (*metallic_1);
    let _e726 = f_4;
    return (_e717 + ((((_e719 * _e718) * _e721) * (1f - _e723)) * (vec3(1f) - _e726)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e387 = (*index_2);
    let _e389 = (*index_2);
    let _e393 = textureLoad(localLightDataTexture, vec2<i32>((_e387 & 255i), (_e389 >> u32(8i))), 0i);
    return _e393;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_142: i32;
    var param_143: i32;
    var param_144: i32;
    var param_145: i32;

    let _e395 = unnamed.localLights[0i][0u];
    let _e398 = (*tile_1);
    at_5 = ((4i * i32(_e395)) + (4i * _e398));
    let _e401 = at_5;
    param_142 = _e401;
    let _e402 = lightTexel_u0028_i1_u003b((&param_142));
    let _e403 = at_5;
    param_143 = (_e403 + 1i);
    let _e405 = lightTexel_u0028_i1_u003b((&param_143));
    let _e406 = at_5;
    param_144 = (_e406 + 2i);
    let _e408 = lightTexel_u0028_i1_u003b((&param_144));
    let _e409 = at_5;
    param_145 = (_e409 + 3i);
    let _e411 = lightTexel_u0028_i1_u003b((&param_145));
    return mat4x4<f32>(vec4<f32>(_e402.x, _e402.y, _e402.z, _e402.w), vec4<f32>(_e405.x, _e405.y, _e405.z, _e405.w), vec4<f32>(_e408.x, _e408.y, _e408.z, _e408.w), vec4<f32>(_e411.x, _e411.y, _e411.z, _e411.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_17: i32;
    var param_148: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_149: i32;
    var p_13: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z_2: f32;
    var a_4: f32;
    var b_2: f32;
    var c_9: f32;
    var d_8: f32;
    var phi_3240_: bool;
    var phi_3251_: bool;

    let _e421 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e421));
    let _e425 = size_5[0u];
    tile_2 = vec2((_e425 / 6f));
    let _e428 = (*setting);
    slot = (i32(_e428) - 1i);
    let _e432 = size_5[1u];
    let _e434 = tile_2[1u];
    rows = i32(((_e432 / _e434) + 0.5f));
    let _e438 = (*distanceToLight);
    let _e441 = tile_2[0u];
    footprint = ((2f * _e438) / _e441);
    let _e443 = (*spot);
    if _e443 {
        let _e444 = (*outerCos);
        let _e445 = (*outerCos);
        let _e450 = (*outerCos);
        let _e454 = footprint;
        footprint = (_e454 * min(1f, (sqrt(max(0f, (1f - (_e444 * _e445)))) / max(0.001f, _e450))));
    }
    let _e456 = surfaceNormal_1;
    param_146 = _e456;
    param_147 = vec3<f32>(0f, 1f, 0f);
    let _e457 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
    normal = _e457;
    let _e458 = normal;
    let _e459 = (*l_3);
    nl = dot(_e458, _e459);
    let _e461 = nl;
    if (_e461 < 0f) {
        let _e463 = normal;
        normal = -(_e463);
    }
    let _e465 = world_1;
    let _e466 = footprint;
    let _e467 = normal;
    let _e468 = nl;
    let _e469 = nl;
    let _e475 = (*l_3);
    receiver = (_e465 + (((_e467 * sqrt(max(0f, (1f - (_e468 * _e469))))) + (_e475 * 0.125f)) * _e466));
    let _e480 = (*spot);
    if _e480 {
        local_17 = 0i;
    } else {
        let _e481 = receiver;
        let _e482 = (*position);
        param_148 = (_e481 - _e482);
        let _e484 = pointFace_u0028_vf3_u003b((&param_148));
        local_17 = _e484;
    }
    let _e485 = local_17;
    face_3 = _e485;
    let _e486 = slot;
    let _e487 = rows;
    let _e489 = face_3;
    let _e491 = slot;
    let _e492 = rows;
    cell_2 = vec2<i32>(((_e486 / _e487) + _e489), (_e491 - (i32(floor((f32(_e491) / f32(_e492)))) * _e492)));
    let _e502 = cell_2[1u];
    let _e505 = cell_2[0u];
    param_149 = ((6i * _e502) + _e505);
    let _e507 = localShadowMatrix_u0028_i1_u003b((&param_149));
    let _e508 = receiver;
    clip_4 = (_e507 * vec4<f32>(_e508.x, _e508.y, _e508.z, 1f));
    let _e515 = clip_4[3u];
    if (_e515 <= 0f) {
        return 1f;
    }
    let _e517 = clip_4;
    let _e520 = clip_4[3u];
    p_13 = (_e517.xyz / vec3(_e520));
    let _e524 = p_13[2u];
    let _e525 = (_e524 < 0f);
    phi_3240_ = _e525;
    if !(_e525) {
        let _e528 = p_13[2u];
        phi_3240_ = (_e528 > 1f);
    }
    let _e531 = phi_3240_;
    phi_3251_ = _e531;
    if !(_e531) {
        let _e533 = p_13;
        phi_3251_ = any((abs(_e533.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e539 = phi_3251_;
    if _e539 {
        return 1f;
    }
    let _e540 = p_13;
    uv_6 = ((_e540.xy * 0.5f) + vec2(0.5f));
    let _e546 = uv_6[1u];
    uv_6[1u] = (1f - _e546);
    let _e549 = uv_6;
    let _e550 = tile_2;
    texel_2 = ((_e549 * _e550) - vec2(0.5f));
    let _e554 = texel_2;
    first_1 = (floor(_e554) + vec2(0.5f));
    let _e558 = tile_2;
    let _e559 = cell_2;
    origin_2 = (_e558 * vec2<f32>(_e559));
    let _e562 = origin_2;
    let _e563 = first_1;
    let _e564 = tile_2;
    let _e569 = size_5;
    lo_4 = ((_e562 + clamp(_e563, vec2<f32>(0.5f, 0.5f), (_e564 - vec2(0.5f)))) / _e569);
    let _e571 = origin_2;
    let _e572 = first_1;
    let _e575 = tile_2;
    let _e580 = size_5;
    hi_4 = ((_e571 + clamp((_e572 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e575 - vec2(0.5f)))) / _e580);
    let _e582 = texel_2;
    f_5 = fract(_e582);
    let _e585 = p_13[2u];
    z_2 = (_e585 - 0.0000005f);
    let _e587 = z_2;
    let _e588 = lo_4;
    let _e589 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e588, 0f);
    a_4 = step(_e587, _e589.x);
    let _e592 = z_2;
    let _e594 = hi_4[0u];
    let _e596 = lo_4[1u];
    let _e598 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e594, _e596), 0f);
    b_2 = step(_e592, _e598.x);
    let _e601 = z_2;
    let _e603 = lo_4[0u];
    let _e605 = hi_4[1u];
    let _e607 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e603, _e605), 0f);
    c_9 = step(_e601, _e607.x);
    let _e610 = z_2;
    let _e611 = hi_4;
    let _e612 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e611, 0f);
    d_8 = step(_e610, _e612.x);
    let _e615 = a_4;
    let _e616 = b_2;
    let _e618 = f_5[0u];
    let _e620 = c_9;
    let _e621 = d_8;
    let _e623 = f_5[0u];
    let _e626 = f_5[1u];
    let _e628 = (*setting);
    return mix(mix(mix(_e615, _e616, _e618), mix(_e620, _e621, _e623), _e626), 1f, fract(_e628));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_6: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_18: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e410 = (*v_8);
    let _e411 = (*l_4);
    param_150 = (_e410 + _e411);
    let _e413 = (*n_14);
    param_151 = _e413;
    let _e414 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
    h_3 = _e414;
    let _e415 = (*n_14);
    let _e416 = (*l_4);
    nl_1 = clamp(dot(_e415, _e416), 0f, 1f);
    let _e419 = (*n_14);
    let _e420 = (*v_8);
    nv_1 = clamp(dot(_e419, _e420), 0f, 1f);
    let _e423 = (*n_14);
    let _e424 = h_3;
    nh = clamp(dot(_e423, _e424), 0f, 1f);
    let _e427 = (*v_8);
    let _e428 = h_3;
    vh = clamp(dot(_e427, _e428), 0f, 1f);
    let _e431 = (*roughness_4);
    let _e432 = (*roughness_4);
    alpha = (_e431 * _e432);
    let _e434 = alpha;
    let _e435 = alpha;
    a2_ = (_e434 * _e435);
    let _e437 = nh;
    let _e438 = nh;
    let _e441 = a2_;
    let _e442 = nh;
    let _e444 = nh;
    f_6 = ((1f - (_e437 * _e438)) + ((_e441 * _e442) * _e444));
    let _e447 = a2_;
    let _e448 = f_6;
    let _e450 = f_6;
    distribution = (_e447 / ((3.1415927f * _e448) * _e450));
    let _e453 = nl_1;
    let _e454 = nv_1;
    let _e455 = nv_1;
    let _e457 = a2_;
    let _e460 = a2_;
    let _e464 = nv_1;
    let _e465 = nl_1;
    let _e466 = nl_1;
    let _e468 = a2_;
    let _e471 = a2_;
    smith = ((_e453 * sqrt((((_e454 * _e455) * (1f - _e457)) + _e460))) + (_e464 * sqrt((((_e465 * _e466) * (1f - _e468)) + _e471))));
    let _e476 = smith;
    if (_e476 > 0f) {
        let _e478 = (*highlight);
        let _e479 = distribution;
        let _e481 = smith;
        local_18 = ((_e478 * _e479) * (0.5f / _e481));
    } else {
        local_18 = 0f;
    }
    let _e484 = local_18;
    specular = _e484;
    let _e485 = vh;
    schlick = pow((1f - _e485), 5f);
    let _e488 = (*base_3);
    let _e491 = specular;
    let _e493 = schlick;
    dielectric = mix((_e488 / vec3(3.1415927f)), vec3(_e491), vec3((0.04f + (0.96f * _e493))));
    let _e498 = (*base_3);
    let _e499 = schlick;
    let _e502 = specular;
    metal = (mix(_e498, vec3<f32>(1f, 1f, 1f), vec3(_e499)) * _e502);
    let _e504 = nl_1;
    let _e506 = dielectric;
    let _e507 = metal;
    let _e508 = (*metallic_2);
    return (mix(_e506, _e507, vec3(_e508)) * (3.1415927f * _e504));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_152: vec2<f32>;
    var center_2: vec2<f32>;
    var param_153: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_19: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e402 = layer_6;
        if (_e402 < 2i) {
            let _e404 = (*xz_1);
            let _e406 = layer_6;
            let _e409 = layer_6;
            p_14 = ((_e404 * 3.1f) + vec2<f32>((f32(_e406) * 17.3f), (f32(_e409) * 7.9f)));
            let _e414 = p_14;
            cell_3 = floor(_e414);
            let _e416 = cell_3;
            let _e417 = layer_6;
            param_152 = (_e416 + vec2((f32(_e417) * 31f)));
            let _e422 = hash21_u0028_vf2_u003b((&param_152));
            seed = _e422;
            let _e423 = cell_3;
            let _e426 = seed;
            let _e427 = cell_3;
            param_153 = (_e427 + vec2(5.7f));
            let _e430 = hash21_u0028_vf2_u003b((&param_153));
            center_2 = ((_e423 + vec2(0.25f)) + (vec2<f32>(_e426, _e430) * 0.5f));
            let _e434 = (*time_2);
            let _e436 = seed;
            age = fract(((_e434 * 1.1f) + (_e436 * 7.3f)));
            let _e440 = p_14;
            let _e441 = center_2;
            d_9 = (_e440 - _e441);
            let _e443 = d_9;
            r_3 = length(_e443);
            let _e445 = r_3;
            let _e446 = age;
            ring = (_e445 - (_e446 * 0.45f));
            let _e449 = ring;
            let _e452 = ring;
            let _e454 = ring;
            let _e459 = age;
            wave = ((sin((_e449 * 42f)) * exp(((-(_e452) * _e454) * 160f))) * (1f - _e459));
            let _e462 = r_3;
            if (_e462 > 0.0001f) {
                let _e464 = d_9;
                let _e465 = r_3;
                let _e468 = wave;
                local_19 = ((_e464 / vec2(_e465)) * _e468);
            } else {
                local_19 = vec2<f32>(0f, 0f);
            }
            let _e470 = local_19;
            let _e471 = slope_1;
            slope_1 = (_e471 + _e470);
            continue;
        } else {
            break;
        }
        continuing {
            let _e473 = layer_6;
            layer_6 = (_e473 + 1i);
        }
    }
    let _e475 = slope_1;
    return (_e475 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_154: vec3<f32>;
    var cover_3: f32;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: i32;
    var wet: f32;
    var snow: f32;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_161: vec2<f32>;
    var param_162: vec2<f32>;
    var param_163: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_20: vec2<f32>;
    var param_164: vec2<f32>;
    var param_165: f32;
    var level: f32;
    var lying: f32;
    var param_166: vec2<f32>;

    let _e420 = world_1;
    param_154 = _e420;
    let _e421 = shelterCover_u0028_vf3_u003b((&param_154));
    boxes = _e421;
    let _e422 = boxes;
    let _e423 = world_1;
    param_155 = _e423;
    let _e424 = (*geometric);
    param_156 = _e424;
    param_157 = 0i;
    let _e425 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_155), (&param_156), (&param_157));
    cover_3 = max(_e422, _e425);
    let _e430 = unnamed.weatherData[0i][0u];
    let _e434 = unnamed.weatherData[1i][0u];
    let _e435 = cover_3;
    wet = mix(_e430, _e434, _e435);
    snow = 0f;
    let _e440 = unnamed.weatherData[0i][2u];
    let _e444 = unnamed.weatherData[1i][1u];
    if ((_e440 + _e444) > 0f) {
        let _e450 = unnamed.weatherData[0i][2u];
        let _e454 = unnamed.weatherData[1i][1u];
        let _e455 = boxes;
        let _e456 = world_1;
        param_158 = _e456;
        let _e457 = (*geometric);
        param_159 = _e457;
        param_160 = 1i;
        let _e458 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_158), (&param_159), (&param_160));
        snow = mix(_e450, _e454, max(_e455, _e458));
    }
    let _e464 = unnamed.weatherData[0i][1u];
    let _e465 = cover_3;
    puddles = (_e464 * (1f - _e465));
    let _e471 = unnamed.weatherData[20i][3u];
    let _e472 = cover_3;
    rings = (_e471 * (1f - _e472));
    let _e476 = (*geometric)[1u];
    up_1 = clamp(_e476, 0f, 1f);
    let _e478 = world_1;
    let _e483 = unnamed.weatherData[2i][3u];
    xz_2 = (_e478.xz / vec2(max(_e483, 0.001f)));
    let _e487 = xz_2;
    param_161 = _e487;
    let _e488 = noise2_u0028_vf2_u003b((&param_161));
    let _e490 = xz_2;
    param_162 = ((_e490 * 2.7f) + vec2(3.1f));
    let _e494 = noise2_u0028_vf2_u003b((&param_162));
    let _e497 = xz_2;
    param_163 = ((_e497 * 7.3f) + vec2(1.7f));
    let _e501 = noise2_u0028_vf2_u003b((&param_163));
    pattern = (((0.62f * _e488) + (0.26f * _e494)) + (0.12f * _e501));
    let _e504 = wet;
    if (_e504 > 0f) {
        let _e506 = wet;
        let _e507 = up_1;
        let _e511 = pattern;
        w_1 = ((_e506 * (0.45f + (0.55f * _e507))) * (0.85f + (0.3f * _e511)));
        let _e515 = w_1;
        w_1 = clamp(_e515, 0f, 1f);
        let _e517 = w_1;
        let _e519 = (*metallic_3);
        let _e523 = (*base_4);
        (*base_4) = (_e523 * (1f - ((0.5f * _e517) * (1f - _e519))));
        let _e525 = (*roughness_5);
        let _e526 = (*roughness_5);
        let _e528 = w_1;
        (*roughness_5) = mix(_e525, min(_e526, 0.12f), _e528);
    }
    let _e530 = puddles;
    let _e532 = up_1;
    if ((_e530 > 0f) && (_e532 > 0.9f)) {
        let _e535 = puddles;
        let _e538 = puddles;
        let _e541 = pattern;
        let _e544 = up_1;
        water = (smoothstep(((1f - _e535) - 0.04f), ((1f - _e538) + 0.04f), (1f - _e541)) * smoothstep(0.9f, 0.97f, _e544));
        let _e547 = water;
        let _e549 = (*metallic_3);
        let _e553 = (*base_4);
        (*base_4) = (_e553 * (1f - ((0.35f * _e547) * (1f - _e549))));
        let _e555 = (*metallic_3);
        let _e556 = water;
        (*metallic_3) = mix(_e555, 0f, _e556);
        let _e558 = (*roughness_5);
        let _e559 = water;
        (*roughness_5) = mix(_e558, 0.02f, _e559);
        let _e561 = (*ao_2);
        let _e562 = water;
        (*ao_2) = mix(_e561, 1f, _e562);
        let _e564 = rings;
        if (_e564 > 0f) {
            let _e566 = rings;
            let _e567 = world_1;
            param_164 = _e567.xz;
            let _e571 = unnamed_1.camera[3u];
            param_165 = _e571;
            let _e572 = ripples_u0028_vf2_u003b_f1_u003b((&param_164), (&param_165));
            local_20 = (_e572 * _e566);
        } else {
            local_20 = vec2<f32>(0f, 0f);
        }
        let _e574 = local_20;
        slope_2 = _e574;
        let _e575 = (*n_15);
        let _e577 = slope_2[0u];
        let _e580 = slope_2[1u];
        let _e584 = water;
        (*n_15) = normalize(mix(_e575, normalize(vec3<f32>(-(_e577), 1f, -(_e580))), vec3(_e584)));
    }
    let _e588 = snow;
    if (_e588 > 0f) {
        let _e590 = up_1;
        level = smoothstep(0.35f, 0.8f, _e590);
        let _e592 = level;
        let _e593 = snow;
        let _e596 = snow;
        let _e599 = pattern;
        let _e602 = world_1;
        param_166 = (_e602.xz * 9.1f);
        let _e605 = noise2_u0028_vf2_u003b((&param_166));
        lying = (_e592 * smoothstep(((1f - _e593) - 0.1f), ((1f - _e596) + 0.1f), ((1f - (0.5f * _e599)) - (0.5f * _e605))));
        let _e610 = lying;
        snowCover = _e610;
        let _e611 = (*base_4);
        let _e612 = lying;
        (*base_4) = mix(_e611, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e612));
        let _e615 = (*metallic_3);
        let _e616 = lying;
        (*metallic_3) = mix(_e615, 0f, _e616);
        let _e618 = (*roughness_5);
        let _e619 = lying;
        (*roughness_5) = mix(_e618, 0.7f, _e619);
        let _e621 = (*ao_2);
        let _e622 = lying;
        (*ao_2) = mix(_e621, 1f, _e622);
        let _e624 = (*n_15);
        let _e625 = (*geometric);
        let _e626 = lying;
        (*n_15) = normalize(mix(_e624, _e625, vec3(_e626)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_16: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_21: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;

    let _e401 = world_1;
    let _e402 = dpdx(_e401);
    dx = _e402;
    let _e403 = world_1;
    let _e404 = dpdy(_e403);
    dy = _e404;
    let _e405 = coord_1;
    let _e406 = dpdx(_e405);
    uvX = _e406;
    let _e407 = coord_1;
    let _e408 = dpdy(_e407);
    uvY = _e408;
    let _e410 = uvX[0u];
    let _e412 = uvY[1u];
    let _e415 = uvX[1u];
    let _e417 = uvY[0u];
    det_1 = ((_e410 * _e412) - (_e415 * _e417));
    let _e420 = det_1;
    let _e421 = det_1;
    let _e423 = uvX;
    let _e424 = uvX;
    let _e427 = uvY;
    let _e428 = uvY;
    if ((_e420 * _e421) <= ((0.0000000001f * dot(_e423, _e424)) * dot(_e427, _e428))) {
        let _e432 = (*n_16);
        return _e432;
    }
    let _e433 = dx;
    let _e435 = uvY[1u];
    let _e437 = dy;
    let _e439 = uvX[1u];
    let _e442 = det_1;
    du = (((_e433 * _e435) - (_e437 * _e439)) * sign(_e442));
    let _e445 = dy;
    let _e447 = uvX[0u];
    let _e449 = dx;
    let _e451 = uvY[0u];
    let _e454 = det_1;
    dv = (((_e445 * _e447) - (_e449 * _e451)) * sign(_e454));
    let _e457 = du;
    let _e458 = (*n_16);
    let _e459 = (*n_16);
    let _e460 = du;
    tangent = (_e457 - (_e458 * dot(_e459, _e460)));
    let _e464 = tangent;
    let _e465 = tangent;
    let _e467 = du;
    let _e468 = du;
    if (dot(_e464, _e465) <= (0.0000000001f * dot(_e467, _e468))) {
        let _e472 = (*n_16);
        return _e472;
    }
    let _e473 = tangent;
    tangent = normalize(_e473);
    let _e475 = (*n_16);
    let _e476 = tangent;
    bitangent = cross(_e475, _e476);
    let _e478 = bitangent;
    let _e479 = dv;
    handedness = dot(_e478, _e479);
    let _e481 = handedness;
    let _e482 = handedness;
    let _e484 = dv;
    let _e485 = dv;
    if ((_e481 * _e482) <= (0.0000000001f * dot(_e484, _e485))) {
        let _e489 = (*n_16);
        return _e489;
    }
    let _e490 = (*sampleRGB);
    local_21 = ((_e490 * 2f) - vec3(1f));
    let _e496 = unnamed_1.emissionNormal[3u];
    let _e497 = local_21;
    let _e499 = (_e497.xy * _e496);
    local_21[0u] = _e499.x;
    local_21[1u] = _e499.y;
    let _e504 = tangent;
    let _e506 = local_21[0u];
    let _e508 = bitangent;
    let _e509 = handedness;
    let _e513 = local_21[1u];
    let _e516 = (*n_16);
    let _e518 = local_21[2u];
    param_167 = (((_e504 * _e506) + ((_e508 * sign(_e509)) * _e513)) + (_e516 * _e518));
    let _e521 = (*n_16);
    param_168 = _e521;
    let _e522 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_167), (&param_168));
    return _e522;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_17: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: f32;
    var param_180: f32;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var l_5: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var local_22: f32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec2<f32>;
    var param_193: f32;
    var param_194: vec3<f32>;
    var param_195: f32;
    var param_196: f32;
    var param_197: f32;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_23: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_201: i32;
    var entry: vec2<f32>;
    var local_24: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_202: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_203: i32;
    var intensity_1: vec4<f32>;
    var param_204: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_205: i32;
    var settings_1: vec4<f32>;
    var param_206: i32;
    var angle: f32;
    var param_207: f32;
    var param_208: bool;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: f32;
    var param_212: f32;
    var reflected: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var param_215: f32;
    var param_216: f32;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: f32;
    var param_222: f32;
    var param_223: f32;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: f32;
    var param_229: f32;
    var param_230: f32;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var param_236: f32;
    var param_237: vec3<f32>;
    var view_1: i32;
    var param_238: i32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: f32;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: f32;
    var radiance: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var phi_6129_: bool;
    var phi_6218_: bool;
    var phi_6226_: bool;
    var phi_6234_: bool;
    var phi_6249_: bool;

    let _e530 = unnamed_1.baseFactor;
    let _e531 = albedo_1;
    base_5 = (_e530 * _e531);
    let _e534 = unnamed_1.emissionNormal;
    emission = _e534.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e536 = surfaceNormal_1;
    param_169 = _e536;
    param_170 = vec3<f32>(0f, 1f, 0f);
    let _e537 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_169), (&param_170));
    n_17 = _e537;
    let _e538 = world_1;
    let _e539 = dpdx(_e538);
    dpdx_4 = _e539;
    let _e540 = world_1;
    let _e541 = dpdy(_e540);
    dpdy_4 = _e541;
    let _e543 = gl_FragCoord_1[2u];
    let _e544 = dpdx(_e543);
    let _e546 = gl_FragCoord_1[2u];
    let _e547 = dpdy(_e546);
    depthSlope_2 = vec2<f32>(_e544, _e547);
    let _e550 = metalRoughOcclusion[3u];
    if (_e550 > 0.5f) {
        let _e552 = mapRegion;
        tile_3 = (_e552.zw * 0.5f);
        let _e555 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e555)));
        let _e560 = mapRegion;
        let _e562 = coord_1;
        let _e563 = tile_3;
        let _e565 = edge_3;
        let _e566 = edge_3;
        let _e567 = tile_3;
        let _e568 = edge_3;
        uv_7 = (_e560.xy + clamp((_e562 * _e563), _e565, max(_e566, (_e567 - _e568))));
        let _e573 = uv_7;
        let _e574 = textureSample(atlasTexture, atlasSampler, _e573);
        colorMap = _e574;
        let _e575 = colorMap;
        param_171 = _e575.xyz;
        let _e577 = srgbToLinear_u0028_vf3_u003b((&param_171));
        let _e579 = colorMap[3u];
        let _e584 = base_5;
        base_5 = (_e584 * vec4<f32>(_e577.x, _e577.y, _e577.z, _e579));
        let _e586 = uv_7;
        let _e588 = tile_3[0u];
        let _e591 = textureSample(atlasTexture, atlasSampler, (_e586 + vec2<f32>(_e588, 0f)));
        let _e592 = n_17;
        param_172 = _e592;
        param_173 = _e591.xyz;
        let _e594 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
        n_17 = _e594;
        let _e595 = uv_7;
        let _e597 = tile_3[1u];
        let _e600 = textureSample(atlasTexture, atlasSampler, (_e595 + vec2<f32>(0f, _e597)));
        orm = _e600.xyz;
        let _e602 = uv_7;
        let _e603 = tile_3;
        let _e605 = textureSample(atlasTexture, atlasSampler, (_e602 + _e603));
        param_174 = _e605.xyz;
        let _e607 = srgbToLinear_u0028_vf3_u003b((&param_174));
        let _e608 = emission;
        emission = (_e608 * _e607);
    }
    let _e611 = metalRoughOcclusion[0u];
    let _e613 = orm[2u];
    metallic_4 = clamp((_e611 * _e613), 0f, 1f);
    let _e617 = metalRoughOcclusion[1u];
    let _e619 = orm[1u];
    roughness_6 = clamp((_e617 * _e619), 0.045f, 1f);
    let _e623 = orm[0u];
    let _e625 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e623, _e625);
    let _e628 = unnamed_1.drawThin;
    thin = _e628.xyz;
    let _e633 = unnamed.weatherData[1i][3u];
    let _e634 = (_e633 > 0f);
    phi_6129_ = _e634;
    if !(_e634) {
        let _e638 = unnamed.weatherData[0i];
        let _e641 = unnamed.weatherData[0i];
        let _e646 = unnamed.weatherData[1i][0u];
        let _e651 = unnamed.weatherData[1i][1u];
        phi_6129_ = (((dot(_e638, _e641) + _e646) + _e651) > 0f);
    }
    let _e655 = phi_6129_;
    weather = _e655;
    if NO_WEATHER {
        weather = false;
    }
    let _e656 = weather;
    if _e656 {
        let _e657 = base_5;
        b_3 = _e657.xyz;
        let _e659 = surfaceNormal_1;
        param_175 = _e659;
        param_176 = vec3<f32>(0f, 1f, 0f);
        let _e660 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
        let _e661 = b_3;
        param_177 = _e661;
        let _e662 = metallic_4;
        param_178 = _e662;
        let _e663 = roughness_6;
        param_179 = _e663;
        let _e664 = ao_3;
        param_180 = _e664;
        let _e665 = n_17;
        param_181 = _e665;
        param_182 = _e660;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_177), (&param_178), (&param_179), (&param_180), (&param_181), (&param_182));
        let _e666 = param_177;
        b_3 = _e666;
        let _e667 = param_178;
        metallic_4 = _e667;
        let _e668 = param_179;
        roughness_6 = _e668;
        let _e669 = param_180;
        ao_3 = _e669;
        let _e670 = param_181;
        n_17 = _e670;
        let _e671 = b_3;
        base_5[0u] = _e671.x;
        base_5[1u] = _e671.y;
        base_5[2u] = _e671.z;
    }
    let _e678 = base_5;
    shadedBase = _e678.xyz;
    let _e680 = metallic_4;
    let _e682 = snowCover;
    let _e685 = thin;
    thin = (_e685 * ((1f - _e680) * (1f - _e682)));
    let _e687 = thin;
    translucent = any((_e687 > vec3<f32>(0f, 0f, 0f)));
    let _e690 = shadedBase;
    let _e691 = thin;
    let _e696 = shadedBase;
    shadedBase = (_e696 / max(vec3<f32>(1f, 1f, 1f), (_e690 * (vec3(1f) + _e691))));
    let _e698 = shadedBase;
    let _e699 = thin;
    farBase = (_e698 * _e699);
    let _e702 = unnamed_1.camera;
    let _e704 = world_1;
    param_183 = (_e702.xyz - _e704);
    let _e706 = n_17;
    param_184 = _e706;
    let _e707 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_183), (&param_184));
    v_9 = _e707;
    let _e709 = unnamed_1.sun;
    param_185 = _e709.xyz;
    param_186 = vec3<f32>(0f, 0f, 0f);
    let _e711 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_185), (&param_186));
    l_5 = _e711;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6218_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e715 = unnamed.cascadeView[3u];
        phi_6218_ = (_e715 < 0.5f);
    }
    let _e718 = phi_6218_;
    phi_6226_ = _e718;
    if !(_e718) {
        let _e720 = n_17;
        let _e721 = l_5;
        phi_6226_ = (dot(_e720, _e721) > 0f);
    }
    let _e725 = phi_6226_;
    let _e726 = translucent;
    let _e727 = (_e725 || _e726);
    phi_6234_ = _e727;
    if !(_e727) {
        let _e729 = debugView_u0028_();
        phi_6234_ = (_e729 == 9i);
    }
    let _e732 = phi_6234_;
    if _e732 {
        let _e733 = surfaceNormal_1;
        param_187 = _e733;
        let _e734 = n_17;
        param_188 = _e734;
        let _e735 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_187), (&param_188));
        let _e736 = translucent;
        phi_6249_ = _e736;
        if _e736 {
            let _e737 = n_17;
            let _e738 = l_5;
            phi_6249_ = (dot(_e737, _e738) < 0f);
        }
        let _e742 = phi_6249_;
        if _e742 {
            let _e745 = unnamed_1.drawThin[3u];
            local_22 = _e745;
        } else {
            local_22 = 0f;
        }
        param_189 = _e735;
        let _e746 = dpdx_4;
        param_190 = _e746;
        let _e747 = dpdy_4;
        param_191 = _e747;
        let _e748 = depthSlope_2;
        param_192 = _e748;
        let _e749 = local_22;
        param_193 = _e749;
        let _e750 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_189), (&param_190), (&param_191), (&param_192), (&param_193));
        shadow_1 = _e750;
        let _e751 = shadow_1;
        if (_e751 > 0f) {
            let _e753 = shadedBase;
            param_194 = _e753;
            let _e754 = metallic_4;
            param_195 = _e754;
            let _e755 = roughness_6;
            param_196 = _e755;
            param_197 = 1f;
            let _e756 = n_17;
            param_198 = _e756;
            let _e757 = v_9;
            param_199 = _e757;
            let _e758 = l_5;
            param_200 = _e758;
            let _e759 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_194), (&param_195), (&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
            direct_1 = _e759;
            let _e760 = translucent;
            if _e760 {
                let _e761 = farBase;
                let _e762 = n_17;
                let _e763 = l_5;
                let _e769 = direct_1;
                direct_1 = (_e769 + (_e761 * (0.96f * max(-(dot(_e762, _e763)), 0f))));
            }
            let _e773 = unnamed.skyLight[0i];
            let _e775 = shadow_1;
            let _e777 = direct_1;
            direct_1 = (_e777 * (_e773.xyz * _e775));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e782 = unnamed.localLights[0i][0u];
    clustered = (_e782 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e784 = clustered;
    if _e784 {
        let _e787 = unnamed.localLights[1i];
        grid_3 = _e787;
        let _e790 = unnamed.localLights[2i];
        slices = _e790;
        let _e791 = screenPosition;
        let _e794 = screenPosition[2u];
        ndc_7 = (_e791.xy / vec2(_e794));
        let _e797 = ndc_7;
        let _e801 = grid_3;
        let _e805 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e797 * 0.5f) + vec2(0.5f)) * _e801.xy)), vec2<f32>(0f, 0f), (_e805.xy - vec2(1f))));
        let _e811 = world_1;
        let _e813 = unnamed_1.camera;
        range_1 = length((_e811 - _e813.xyz));
        let _e817 = range_1;
        let _e819 = slices[0u];
        if (_e817 <= _e819) {
            local_23 = 0i;
        } else {
            let _e821 = range_1;
            let _e823 = slices[0u];
            let _e827 = slices[1u];
            local_23 = i32(floor((log((_e821 / _e823)) * _e827)));
        }
        let _e831 = local_23;
        slice = _e831;
        let _e832 = slice;
        let _e834 = grid_3[2u];
        if (_e832 < i32(_e834)) {
            let _e837 = slice;
            let _e839 = grid_3[1u];
            let _e843 = tile_4[1u];
            let _e846 = grid_3[0u];
            let _e850 = tile_4[0u];
            cluster = ((((_e837 * i32(_e839)) + _e843) * i32(_e846)) + _e850);
            let _e853 = grid_3[3u];
            let _e855 = cluster;
            param_201 = (i32(_e853) + (_e855 / 2i));
            let _e858 = lightTexel_u0028_i1_u003b((&param_201));
            ranges = _e858;
            let _e859 = cluster;
            if ((_e859 & 1i) == 0i) {
                let _e862 = ranges;
                local_24 = _e862.xy;
            } else {
                let _e864 = ranges;
                local_24 = _e864.zw;
            }
            let _e866 = local_24;
            entry = _e866;
            let _e868 = entry[0u];
            first_2 = i32(_e868);
            let _e871 = entry[1u];
            count_5 = i32(_e871);
        }
    }
    k_3 = 0i;
    loop {
        let _e873 = k_3;
        let _e874 = count_5;
        if (_e873 < _e874) {
            let _e876 = first_2;
            let _e877 = k_3;
            item = (_e876 + _e877);
            let _e882 = unnamed.localLights[2i][2u];
            let _e884 = item;
            param_202 = (i32(_e882) + (_e884 / 4i));
            let _e887 = lightTexel_u0028_i1_u003b((&param_202));
            let _e888 = item;
            let _e889 = (_e888 & 3i);
            i_7 = i32(select(select(select(_e887[0i], _e887[1i], (1i == _e889)), _e887[2i], (2i == _e889)), _e887[3i], (3i == _e889)));
            let _e905 = i_7;
            offset_13 = (4i * _e905);
            let _e907 = offset_13;
            param_203 = _e907;
            let _e908 = lightTexel_u0028_i1_u003b((&param_203));
            source = _e908;
            let _e909 = offset_13;
            param_204 = (_e909 + 1i);
            let _e911 = lightTexel_u0028_i1_u003b((&param_204));
            intensity_1 = _e911;
            let _e912 = intensity_1;
            if !(any((_e912.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e917 = source;
            let _e919 = world_1;
            delta_1 = (_e917.xyz - _e919);
            let _e921 = delta_1;
            let _e922 = delta_1;
            d2_ = dot(_e921, _e922);
            let _e925 = source[3u];
            let _e927 = source[3u];
            r2_ = (_e925 * _e927);
            let _e929 = d2_;
            let _e931 = d2_;
            let _e932 = r2_;
            if ((_e929 <= 0.00000000000000000001f) || (_e931 >= _e932)) {
                continue;
            }
            let _e935 = delta_1;
            let _e936 = d2_;
            toward = (_e935 * inverseSqrt(_e936));
            let _e939 = n_17;
            let _e940 = toward;
            let _e943 = translucent;
            if ((dot(_e939, _e940) <= 0f) && !(_e943)) {
                continue;
            }
            let _e946 = d2_;
            let _e947 = r2_;
            ratio = (_e946 / _e947);
            let _e949 = ratio;
            let _e950 = ratio;
            cutoff = max(0f, (1f - (_e949 * _e950)));
            let _e954 = cutoff;
            let _e955 = cutoff;
            let _e957 = d2_;
            attenuation = ((_e954 * _e955) / max(_e957, 0.0001f));
            let _e961 = intensity_1[3u];
            spot_1 = (_e961 > 0.5f);
            let _e963 = offset_13;
            param_205 = (_e963 + 2i);
            let _e965 = lightTexel_u0028_i1_u003b((&param_205));
            cone = _e965;
            let _e966 = offset_13;
            param_206 = (_e966 + 3i);
            let _e968 = lightTexel_u0028_i1_u003b((&param_206));
            settings_1 = _e968;
            let _e969 = spot_1;
            if _e969 {
                let _e970 = cone;
                let _e972 = toward;
                angle = dot(_e970.xyz, -(_e972));
                let _e975 = angle;
                let _e977 = cone[3u];
                if (_e975 <= _e977) {
                    continue;
                }
                let _e980 = settings_1[0u];
                let _e982 = cone[3u];
                if (_e980 > _e982) {
                    let _e985 = cone[3u];
                    let _e987 = settings_1[0u];
                    let _e988 = angle;
                    let _e990 = attenuation;
                    attenuation = (_e990 * smoothstep(_e985, _e987, _e988));
                }
            }
            let _e993 = settings_1[1u];
            if (_e993 > 0.5f) {
                let _e995 = d2_;
                let _e998 = settings_1[1u];
                param_207 = _e998;
                let _e999 = spot_1;
                param_208 = _e999;
                let _e1000 = source;
                param_209 = _e1000.xyz;
                let _e1002 = toward;
                param_210 = _e1002;
                param_211 = sqrt(_e995);
                let _e1004 = cone[3u];
                param_212 = _e1004;
                let _e1005 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
                let _e1006 = attenuation;
                attenuation = (_e1006 * _e1005);
            }
            let _e1008 = shadedBase;
            param_213 = _e1008;
            let _e1009 = metallic_4;
            param_214 = _e1009;
            let _e1010 = roughness_6;
            param_215 = _e1010;
            let _e1012 = settings_1[3u];
            param_216 = _e1012;
            let _e1013 = n_17;
            param_217 = _e1013;
            let _e1014 = v_9;
            param_218 = _e1014;
            let _e1015 = toward;
            param_219 = _e1015;
            let _e1016 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219));
            reflected = _e1016;
            let _e1017 = translucent;
            if _e1017 {
                let _e1018 = farBase;
                let _e1019 = n_17;
                let _e1020 = toward;
                let _e1026 = reflected;
                reflected = (_e1026 + (_e1018 * (0.96f * max(-(dot(_e1019, _e1020)), 0f))));
            }
            let _e1028 = reflected;
            let _e1029 = intensity_1;
            let _e1032 = attenuation;
            let _e1035 = direct_1;
            direct_1 = (_e1035 + ((_e1028 * _e1029.xyz) * (_e1032 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1037 = k_3;
            k_3 = (_e1037 + 1i);
        }
    }
    let _e1039 = shadedBase;
    param_220 = _e1039;
    let _e1040 = metallic_4;
    param_221 = _e1040;
    let _e1041 = roughness_6;
    param_222 = _e1041;
    let _e1042 = ao_3;
    param_223 = _e1042;
    let _e1043 = n_17;
    param_224 = _e1043;
    let _e1044 = v_9;
    param_225 = _e1044;
    let _e1045 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226));
    let _e1046 = param_226;
    reflection_2 = _e1046;
    ambient_1 = _e1045;
    let _e1047 = translucent;
    if _e1047 {
        let _e1048 = n_17;
        let _e1050 = farBase;
        param_227 = _e1050;
        param_228 = 0f;
        param_229 = 1f;
        let _e1051 = ao_3;
        param_230 = _e1051;
        param_231 = -(_e1048);
        let _e1052 = v_9;
        param_232 = _e1052;
        let _e1053 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_227), (&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233));
        let _e1054 = param_233;
        mirrored = _e1054;
        behind_1 = _e1053;
        let _e1055 = behind_1;
        let _e1056 = mirrored;
        let _e1058 = ambient_1;
        ambient_1 = (_e1058 + (_e1055 - _e1056));
    }
    let _e1060 = shadedBase;
    param_234 = _e1060;
    let _e1061 = metallic_4;
    param_235 = _e1061;
    let _e1062 = ao_3;
    param_236 = _e1062;
    let _e1063 = n_17;
    param_237 = _e1063;
    let _e1064 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_234), (&param_235), (&param_236), (&param_237));
    flash_1 = _e1064;
    let _e1065 = debugView_u0028_();
    view_1 = _e1065;
    let _e1066 = view_1;
    if (_e1066 != 0i) {
        let _e1068 = direct_1;
        let _e1069 = flash_1;
        let _e1073 = unnamed_1.sun[3u];
        let _e1075 = ambient_1;
        let _e1076 = reflection_2;
        let _e1080 = unnamed_1.sun[3u];
        let _e1082 = reflection_2;
        let _e1085 = unnamed_1.sun[3u];
        let _e1087 = view_1;
        param_238 = _e1087;
        let _e1088 = base_5;
        param_239 = _e1088.xyz;
        let _e1090 = n_17;
        param_240 = _e1090;
        let _e1091 = roughness_6;
        param_241 = _e1091;
        param_242 = ((_e1068 + _e1069) * _e1073);
        param_243 = ((_e1075 - _e1076) * _e1080);
        param_244 = (_e1082 * _e1085);
        let _e1092 = shadow_1;
        param_245 = _e1092;
        let _e1093 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
        return _e1093;
    }
    let _e1094 = flash_1;
    let _e1095 = ambient_1;
    ambient_1 = (_e1095 + _e1094);
    let _e1097 = direct_1;
    let _e1098 = ambient_1;
    let _e1100 = emission;
    param_246 = ((_e1097 + _e1098) + _e1100);
    let _e1102 = applyHaze_u0028_vf3_u003b((&param_246));
    let _e1105 = unnamed_1.sun[3u];
    radiance = (_e1102 * _e1105);
    let _e1108 = surfaceMode[1u];
    if (_e1108 > 0.5f) {
        let _e1110 = radiance;
        let _e1113 = clamp(_e1110, vec3(0f), vec3(65504f));
        let _e1115 = base_5[3u];
        return vec4<f32>(_e1113.x, _e1113.y, _e1113.z, _e1115);
    }
    let _e1120 = radiance;
    param_247 = _e1120;
    let _e1121 = linearToSrgb_u0028_vf3_u003b((&param_247));
    let _e1123 = base_5[3u];
    return vec4<f32>(_e1121.x, _e1121.y, _e1121.z, _e1123);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_7: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_25: vec4<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var param_250: vec3<f32>;
    var param_251: vec2<f32>;
    var local_26: vec4<f32>;
    var param_252: i32;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: f32;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: f32;
    var base_6: vec4<f32>;
    var n_18: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec2<f32>;
    var param_264: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: i32;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: f32;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_276: vec2<f32>;
    var mottling: f32;
    var param_277: vec2<f32>;
    var local_27: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_278: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_279: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_280: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_281: f32;
    var param_282: f32;
    var param_283: vec3<f32>;
    var param_284: vec2<f32>;
    var phi_6871_: bool;
    var phi_7268_: bool;

    snowCover = 0f;
    let _e460 = gl_FragCoord_1;
    let _e463 = unnamed_1.pixelToNdc;
    let _e467 = unnamed_1.pixelToNdc;
    let _e469 = ((_e460.xy * _e463.xy) + _e467.zw);
    let _e472 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e469.x, _e469.y, 1f, _e472);
    let _e477 = unnamed_1.drawMaterial;
    surfaceMode = _e477;
    let _e479 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e479;
    let _e481 = unnamed_1.drawRegion;
    mapRegion = _e481;
    let _e483 = surfaceMode[0u];
    kind = _e483;
    let _e484 = kind;
    if (_e484 == 8f) {
        let _e486 = physicalColor_u0028_();
        pixel = _e486;
        let _e487 = debugView_u0028_();
        if (_e487 == 0i) {
            let _e489 = softEdge_u0028_();
            let _e491 = pixel[3u];
            pixel[3u] = (_e491 * _e489);
        }
        return;
    }
    let _e494 = world_1;
    let _e496 = unnamed_1.camera;
    path_1 = (_e494 - _e496.xyz);
    let _e499 = path_1;
    dist_1 = max(0.001f, length(_e499));
    let _e502 = path_1;
    let _e503 = dist_1;
    ray_1 = (_e502 / vec3(_e503));
    let _e506 = ray_1;
    let _e508 = unnamed_1.sun;
    light_7 = max(0f, dot(_e506, _e508.xyz));
    let _e512 = screenPosition;
    let _e515 = screenPosition[2u];
    ndc_8 = (_e512.xy / vec2(_e515));
    let _e518 = debugView_u0028_();
    view_2 = _e518;
    let _e519 = kind;
    if (_e519 == 7f) {
        let _e521 = view_2;
        if (_e521 == 0i) {
            let _e523 = ray_1;
            param_248 = _e523;
            let _e524 = light_7;
            param_249 = _e524;
            let _e525 = sky_u0028_vf3_u003b_f1_u003b((&param_248), (&param_249));
            param_250 = _e525;
            let _e526 = ndc_8;
            param_251 = _e526;
            let _e527 = grade_u0028_vf3_u003b_vf2_u003b((&param_250), (&param_251));
            local_25 = vec4<f32>(_e527.x, _e527.y, _e527.z, 1f);
        } else {
            let _e532 = view_2;
            let _e533 = (_e532 == 5i);
            phi_6871_ = _e533;
            if !(_e533) {
                let _e535 = view_2;
                let _e537 = view_2;
                phi_6871_ = ((_e535 > 9i) && (_e537 != 12i));
            }
            let _e541 = phi_6871_;
            if _e541 {
                let _e542 = view_2;
                param_252 = _e542;
                param_253 = vec3<f32>(0f, 0f, 0f);
                param_254 = vec3<f32>(0f, 0f, 0f);
                param_255 = 1f;
                param_256 = vec3<f32>(0f, 0f, 0f);
                param_257 = vec3<f32>(0f, 0f, 0f);
                param_258 = vec3<f32>(0f, 0f, 0f);
                param_259 = 1f;
                let _e543 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_252), (&param_253), (&param_254), (&param_255), (&param_256), (&param_257), (&param_258), (&param_259));
                local_26 = _e543;
            } else {
                local_26 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e544 = local_26;
            local_25 = _e544;
        }
        let _e545 = local_25;
        pixel = _e545;
        return;
    }
    let _e546 = albedo_1;
    let _e547 = coord_1;
    let _e548 = textureSample(atlasTexture, atlasSampler, _e547);
    base_6 = (_e546 * _e548);
    let _e550 = surfaceNormal_1;
    n_18 = normalize(_e550);
    let _e553 = unnamed_1.sun;
    let _e555 = ray_1;
    h_4 = normalize((_e553.xyz - _e555));
    let _e558 = base_6;
    rgb = _e558.xyz;
    let _e560 = world_1;
    let _e561 = dpdx(_e560);
    let _e562 = world_1;
    let _e563 = dpdy(_e562);
    let _e565 = gl_FragCoord_1[2u];
    let _e566 = dpdx(_e565);
    let _e568 = gl_FragCoord_1[2u];
    let _e569 = dpdy(_e568);
    let _e571 = n_18;
    param_260 = _e571;
    param_261 = _e561;
    param_262 = _e563;
    param_263 = vec2<f32>(_e566, _e569);
    param_264 = 0f;
    let _e572 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_260), (&param_261), (&param_262), (&param_263), (&param_264));
    shadow_2 = _e572;
    let _e573 = n_18;
    let _e575 = unnamed_1.sun;
    daylight = max(0f, dot(_e573, _e575.xyz));
    let _e579 = view_2;
    if (_e579 != 0i) {
        let _e582 = n_18[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e582))));
        let _e587 = rgb;
        param_265 = _e587;
        let _e588 = srgbToLinear_u0028_vf3_u003b((&param_265));
        let _e589 = rgb;
        let _e591 = daylight;
        let _e593 = shadow_2;
        param_266 = clamp((((_e589 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e591) * _e593), vec3(0f), vec3(1f));
        let _e598 = srgbToLinear_u0028_vf3_u003b((&param_266));
        let _e599 = rgb;
        let _e600 = skyTerm;
        param_267 = clamp((_e599 * _e600), vec3(0f), vec3(1f));
        let _e605 = srgbToLinear_u0028_vf3_u003b((&param_267));
        let _e606 = view_2;
        param_268 = _e606;
        param_269 = _e588;
        let _e607 = n_18;
        param_270 = _e607;
        param_271 = 1f;
        param_272 = _e598;
        param_273 = _e605;
        param_274 = vec3<f32>(0f, 0f, 0f);
        let _e608 = shadow_2;
        param_275 = _e608;
        let _e609 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_268), (&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275));
        pixel = _e609;
        return;
    }
    let _e612 = unnamed_1.camera[3u];
    time_3 = _e612;
    let _e613 = world_1;
    let _e616 = world_1[1u];
    plane_13 = (_e613.xz + (vec2<f32>(0.371f, 1.033f) * _e616));
    let _e619 = plane_13;
    param_276 = floor((_e619 * 24f));
    let _e622 = hash21_u0028_vf2_u003b((&param_276));
    detail = (_e622 - 0.5f);
    let _e624 = plane_13;
    param_277 = (_e624 * 2.4f);
    let _e626 = noise2_u0028_vf2_u003b((&param_277));
    mottling = (_e626 - 0.5f);
    let _e628 = detail;
    let _e631 = mottling;
    local_27 = ((1f + (0.094f * _e628)) + (0.115f * _e631));
    let _e634 = world_1;
    let _e636 = unnamed_1.drawFlash;
    flashDist = length((_e634 - _e636.xyz));
    let _e642 = unnamed_1.drawFlash[3u];
    let _e643 = flashDist;
    let _e644 = flashDist;
    heat = (_e642 / (1f + ((_e643 * _e644) * 0.11f)));
    let _e649 = kind;
    if (_e649 == 2f) {
        let _e651 = world_1;
        p_15 = _e651.xz;
        let _e653 = p_15;
        let _e655 = time_3;
        let _e657 = time_3;
        param_278 = ((_e653 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e655 * 0.55f), (_e657 * 0.87f)));
        let _e661 = noise2_u0028_vf2_u003b((&param_278));
        wave_1 = _e661;
        let _e663 = p_15[1u];
        let _e666 = p_15[0u];
        let _e669 = time_3;
        swell = sin((((_e663 * 5f) + (_e666 * 2.1f)) + (_e669 * 2.4f)));
        let _e673 = swell;
        let _e675 = wave_1;
        let _e679 = wave_1;
        let _e682 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e673) + (0.14f * (_e675 - 0.5f))), 1f, ((0.21f * (_e679 - 0.5f)) + (0.038f * _e682))));
        let _e687 = ray_1;
        let _e688 = wn;
        r_4 = reflect(_e687, _e688);
        let _e690 = wn;
        let _e691 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e690, -(_e691)), 0f, 1f)), 3f)));
        let _e699 = r_4;
        let _e701 = unnamed_1.sun;
        glint = pow(max(dot(_e699, _e701.xyz), 0f), 138f);
        let _e706 = rgb;
        let _e707 = wave_1;
        let _e712 = unnamed_1.fog;
        let _e715 = r_4[1u];
        let _e720 = fresnel;
        c_10 = mix((_e706 * (0.63f + (_e707 * 0.17f))), mix(_e712.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e715 * 1.9f), 0f, 1f))), vec3(_e720));
        let _e723 = c_10;
        let _e724 = shadow_2;
        let _e728 = glint;
        let _e730 = light_7;
        let _e735 = shadow_2;
        c_10 = ((_e723 * (0.55f + (0.45f * _e724))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e728 * 2.1f) + (0.22f * pow(_e730, 9f)))) * _e735));
    } else {
        let _e738 = kind;
        if (_e738 == 3f) {
            let _e740 = rgb;
            c_10 = ((_e740 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e743 = kind;
            if (_e743 == 5f) {
                let _e745 = rgb;
                let _e746 = shadow_2;
                let _e750 = heat;
                c_10 = ((_e745 * (0.76f + (0.24f * _e746))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e750) * 0.93f));
            } else {
                let _e754 = kind;
                if (_e754 == 6f) {
                    let _e756 = plane_13;
                    param_279 = (_e756 * vec2<f32>(3f, 29f));
                    let _e758 = noise2_u0028_vf2_u003b((&param_279));
                    let _e761 = local_27;
                    local_27 = (_e761 + (0.13f * (_e758 - 0.5f)));
                }
                let _e764 = n_18[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e764))));
                let _e770 = world_1[1u];
                let _e774 = ambient_2;
                ambient_2 = (_e774 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e770))));
                let _e776 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e776);
                let _e778 = kind;
                if (_e778 == 1f) {
                    let _e780 = light_7;
                    let _e783 = direct_2;
                    direct_2 = (_e783 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e780, 3.5f)));
                    let _e785 = ambient_2;
                    ambient_2 = (_e785 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e787 = ray_1;
                let _e789 = n_18;
                let _e793 = dist_1;
                let _e797 = ambient_2;
                ambient_2 = (_e797 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e787), _e789), 0f)) * (1f - smoothstep(1f, 8f, _e793))));
                let _e799 = rgb;
                let _e800 = ambient_2;
                let _e801 = shadow_2;
                let _e802 = direct_2;
                let _e806 = local_27;
                c_10 = ((_e799 * (_e800 + (_e802 * _e801))) * _e806);
                let _e808 = kind;
                let _e809 = (_e808 == 4f);
                phi_7268_ = _e809;
                if _e809 {
                    let _e811 = n_18[1u];
                    phi_7268_ = (_e811 > 0.8f);
                }
                let _e814 = phi_7268_;
                if _e814 {
                    let _e815 = world_1;
                    param_280 = (_e815.xz * 0.54f);
                    let _e818 = noise2_u0028_vf2_u003b((&param_280));
                    let _e819 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e818 + (_e819 * 0.16f)));
                    let _e823 = n_18;
                    let _e824 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e823, _e824)))), 3f);
                    let _e830 = wet_1;
                    let _e833 = c_10;
                    c_10 = (_e833 * (1f - (0.23f * _e830)));
                    let _e835 = wet_1;
                    let _e837 = sheen;
                    let _e839 = detail;
                    let _e843 = c_10;
                    c_10 = (_e843 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e835) * _e837) * (0.75f + (_e839 * 0.32f))));
                    let _e845 = shadow_2;
                    let _e847 = n_18;
                    let _e848 = h_4;
                    let _e850 = mottling;
                    let _e856 = wet_1;
                    let _e860 = c_10;
                    c_10 = (_e860 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e845) * pow(max((dot(_e847, _e848) + (0.022f * _e850)), 0f), 74f)) * (0.1f + (0.64f * _e856))));
                }
                let _e862 = heat;
                let _e863 = rgb;
                let _e867 = c_10;
                c_10 = (_e867 + (((_e863 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e862) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e869 = shadow_2;
                let _e871 = ray_1;
                let _e872 = n_18;
                let _e879 = light_7;
                let _e881 = c_10;
                c_10 = (_e881 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e869) * pow(max((1f - abs(dot(_e871, _e872))), 0f), 3f)) * _e879));
            }
        }
    }
    let _e885 = unnamed_1.fog[3u];
    let _e887 = dist_1;
    let _e892 = world_1[1u];
    air_1 = (1f - exp(((-(_e885) * max(0f, (_e887 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e892 * 0.05f)), 0f, 1f))))));
    let _e901 = light_7;
    param_281 = _e901;
    let _e902 = hazeColor_u0028_f1_u003b((&param_281));
    airColor_1 = _e902;
    let _e903 = c_10;
    let _e904 = airColor_1;
    let _e905 = air_1;
    c_10 = mix(_e903, _e904, vec3(_e905));
    let _e908 = light_7;
    param_282 = _e908;
    let _e909 = hazeGlow_u0028_f1_u003b((&param_282));
    let _e910 = air_1;
    let _e913 = c_10;
    c_10 = (_e913 + (_e909 * (_e910 + 0.055f)));
    let _e915 = c_10;
    param_283 = _e915;
    let _e916 = ndc_8;
    param_284 = _e916;
    let _e917 = grade_u0028_vf3_u003b_vf2_u003b((&param_283), (&param_284));
    let _e919 = base_6[3u];
    let _e920 = softEdge_u0028_();
    pixel = vec4<f32>(_e917.x, _e917.y, _e917.z, (_e919 * _e920));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(2) world: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(1) coord: vec2<f32>, @location(5) lightmapCoord: vec3<f32>, @location(0) albedo: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    world_1 = world;
    surfaceNormal_1 = surfaceNormal;
    coord_1 = coord;
    lightmapCoord_1 = lightmapCoord;
    albedo_1 = albedo;
    main_1();
    let _e13 = pixel;
    return _e13;
}
