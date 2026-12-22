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
@id(10) override NO_BAKED_LIGHT: bool = false;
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
var<private> lightmapCoord_1: vec3<f32>;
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

    let _e379 = unnamed_1.sun;
    let _e382 = unnamed_1.sun;
    if (dot(_e379.xyz, _e382.xyz) > 0.00000000000000000001f) {
        let _e386 = (*light);
        local = (0.74f * (1f - pow(_e386, 4f)));
    } else {
        local = 0f;
    }
    let _e390 = local;
    away = _e390;
    let _e392 = unnamed_1.fog;
    let _e394 = away;
    return mix(_e392.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e394));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e377 = (*p);
    a = fract((_e377.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e381 = a;
    let _e382 = a;
    let _e387 = a;
    a = (_e387 + vec3(dot(_e381, (_e382.yzx + vec3(33.33f)))));
    let _e391 = a[0u];
    let _e393 = a[1u];
    let _e396 = a[2u];
    return fract(((_e391 + _e393) * _e396));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e382 = (*p_1);
    q = floor(_e382);
    let _e384 = (*p_1);
    f = fract(_e384);
    let _e386 = f;
    let _e387 = f;
    let _e389 = f;
    f = ((_e386 * _e387) * (vec2(3f) - (_e389 * 2f)));
    let _e394 = q;
    param = _e394;
    let _e395 = hash21_u0028_vf2_u003b((&param));
    let _e396 = q;
    param_1 = (_e396 + vec2<f32>(1f, 0f));
    let _e398 = hash21_u0028_vf2_u003b((&param_1));
    let _e400 = f[0u];
    let _e402 = q;
    param_2 = (_e402 + vec2<f32>(0f, 1f));
    let _e404 = hash21_u0028_vf2_u003b((&param_2));
    let _e405 = q;
    param_3 = (_e405 + vec2<f32>(1f, 1f));
    let _e407 = hash21_u0028_vf2_u003b((&param_3));
    let _e409 = f[0u];
    let _e412 = f[1u];
    return mix(mix(_e395, _e398, _e400), mix(_e404, _e407, _e409), _e412);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e376 = (*c);
    let _e382 = (*c);
    let _e385 = (*c);
    return select(pow(((_e376 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e382 / vec3(12.92f)), (_e385 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1316_: bool;
    var phi_1362_: bool;
    var phi_1494_: bool;
    var phi_1501_: bool;

    let _e408 = unnamed.cascadeSettings[2u];
    reach = _e408;
    let _e409 = reach;
    let _e411 = (NO_CONTACT_SHADOWS || (_e409 <= 0f));
    phi_1316_ = _e411;
    if !(_e411) {
        let _e413 = (*n);
        let _e414 = (*l);
        phi_1316_ = (dot(_e413, _e414) <= 0f);
    }
    let _e418 = phi_1316_;
    if _e418 {
        return 1f;
    }
    let _e419 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e419));
    let _e423 = unnamed.cameraViewProjection;
    let _e424 = (*p_2);
    origin = (_e423 * vec4<f32>(_e424.x, _e424.y, _e424.z, 1f));
    let _e431 = unnamed.cameraViewProjection;
    let _e432 = (*l);
    let _e433 = reach;
    let _e434 = (_e432 * _e433);
    delta = (_e431 * vec4<f32>(_e434.x, _e434.y, _e434.z, 0f));
    let _e440 = origin;
    let _e441 = delta;
    end = (_e440 + _e441);
    let _e444 = origin[3u];
    let _e445 = (_e444 <= 0f);
    phi_1362_ = _e445;
    if !(_e445) {
        let _e448 = end[3u];
        phi_1362_ = (_e448 <= 0f);
    }
    let _e451 = phi_1362_;
    if _e451 {
        return 1f;
    }
    let _e452 = origin;
    let _e455 = origin[3u];
    screen = (_e452.xy / vec2(_e455));
    let _e458 = end;
    let _e461 = end[3u];
    let _e464 = screen;
    let _e466 = size;
    pixels = length((((_e458.xy / vec2(_e461)) - _e464) * (_e466 * 0.5f)));
    let _e470 = pixels;
    if (_e470 <= 1f) {
        return 1f;
    }
    let _e472 = pixels;
    weight = smoothstep(1f, 4f, _e472);
    let _e474 = (*dpdx_);
    let _e475 = (*dpdy_);
    plane = cross(_e474, _e475);
    let _e477 = plane;
    let _e478 = plane;
    area = dot(_e477, _e478);
    let _e480 = area;
    if (_e480 > 0.00000000000000000001f) {
        let _e482 = plane;
        let _e483 = area;
        local_1 = (_e482 * inverseSqrt(_e483));
    } else {
        let _e486 = (*n);
        local_1 = _e486;
    }
    let _e487 = local_1;
    plane = _e487;
    let _e488 = plane;
    let _e489 = (*l);
    if (dot(_e488, _e489) < 0f) {
        let _e492 = plane;
        plane = -(_e492);
    }
    let _e494 = reach;
    let _e496 = (*dpdx_);
    let _e498 = (*dpdy_);
    clearance = max((0.01f * _e494), (0.1f * min(length(_e496), length(_e498))));
    let _e503 = origin;
    let _e505 = unnamed.cameraViewProjection;
    let _e506 = plane;
    let _e507 = reach;
    let _e509 = (_e506 * (0.02f * _e507));
    start = (_e503 + (_e505 * vec4<f32>(_e509.x, _e509.y, _e509.z, 0f)));
    k = 1i;
    loop {
        let _e516 = k;
        if (_e516 <= 8i) {
            let _e518 = k;
            t = (f32(_e518) / 8f);
            let _e521 = start;
            let _e522 = delta;
            let _e523 = t;
            clip = (_e521 + (_e522 * _e523));
            let _e527 = clip[3u];
            if (_e527 <= 0f) {
                break;
            }
            let _e529 = clip;
            let _e532 = clip[3u];
            ndc = (_e529.xyz / vec3(_e532));
            let _e535 = ndc;
            let _e539 = any((abs(_e535.xy) > vec2<f32>(1f, 1f)));
            phi_1494_ = _e539;
            if !(_e539) {
                let _e542 = ndc[2u];
                phi_1494_ = (_e542 < 0f);
            }
            let _e545 = phi_1494_;
            phi_1501_ = _e545;
            if !(_e545) {
                let _e548 = ndc[2u];
                phi_1501_ = (_e548 > 1f);
            }
            let _e551 = phi_1501_;
            if _e551 {
                break;
            }
            let _e552 = ndc;
            let _e557 = size;
            let _e559 = size;
            let _e566 = size;
            uv = ((floor(clamp((((_e552.xy * 0.5f) + vec2(0.5f)) * _e557), vec2<f32>(0f, 0f), (_e559 - vec2(1f)))) + vec2(0.5f)) / _e566);
            let _e568 = uv;
            center = ((_e568 * 2f) - vec2(1f));
            let _e573 = uv[1u];
            uv[1u] = (1f - _e573);
            let _e576 = uv;
            let _e577 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e576, 0f);
            d = _e577.x;
            let _e579 = d;
            let _e581 = ndc[2u];
            if (_e579 >= _e581) {
                continue;
            }
            let _e583 = uv;
            let _e584 = size;
            let _e586 = gl_FragCoord_1;
            offset = ((_e583 * _e584) - _e586.xy);
            let _e590 = gl_FragCoord_1[2u];
            let _e591 = (*depthSlope);
            let _e592 = offset;
            expected = (_e590 + dot(_e591, _e592));
            let _e595 = d;
            let _e596 = expected;
            let _e600 = offset[0u];
            let _e604 = offset[1u];
            if (abs((_e595 - _e596)) <= (0.0000004f * ((1f + abs(_e600)) + abs(_e604)))) {
                continue;
            }
            let _e610 = unnamed.cameraInverse;
            let _e611 = center;
            let _e612 = d;
            hit = (_e610 * vec4<f32>(_e611.x, _e611.y, _e612, 1f));
            let _e618 = hit[3u];
            let _e619 = hit;
            let _e622 = (_e619.xyz / vec3(_e618));
            hit[0u] = _e622.x;
            hit[1u] = _e622.y;
            hit[2u] = _e622.z;
            let _e629 = hit;
            let _e631 = (*p_2);
            let _e633 = plane;
            let _e635 = clearance;
            if (dot((_e629.xyz - _e631), _e633) <= _e635) {
                continue;
            }
            let _e637 = (*p_2);
            let _e638 = plane;
            let _e640 = (*l);
            let _e641 = t;
            let _e644 = reach;
            q_1 = (_e637 + (((_e638 * 0.02f) + (_e640 * _e641)) * _e644));
            let _e648 = unnamed_1.camera;
            let _e650 = q_1;
            let _e653 = unnamed_1.camera;
            let _e655 = hit;
            gap = (distance(_e648.xyz, _e650) - distance(_e653.xyz, _e655.xyz));
            let _e659 = gap;
            let _e660 = reach;
            let _e663 = gap;
            let _e664 = reach;
            if ((_e659 > (0.01f * _e660)) && (_e663 < _e664)) {
                let _e667 = k;
                let _e671 = weight;
                return mix(1f, (f32((_e667 - 1i)) / 8f), _e671);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e673 = k;
            k = (_e673 + 1i);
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

    let _e435 = (*i);
    let _e438 = unnamed.cascadeTexels[_e435];
    texel = _e438;
    let _e441 = unnamed.cascadeView[3u];
    count = _e441;
    let _e442 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e442).y);
    let _e448 = unnamed.cascadeSettings[1u];
    let _e449 = texel;
    let _e450 = size_1;
    let _e453 = size_1;
    radius = max((_e448 / (_e449 * _e450)), (1.5f / _e453));
    let _e456 = (*i);
    let _e459 = unnamed.cascadeMatrices[_e456];
    m = _e459;
    let _e460 = m;
    let _e461 = (*p_3);
    let _e462 = (*n_1);
    let _e463 = texel;
    let _e466 = (_e461 + (_e462 * (1.4f * _e463)));
    c_1 = (_e460 * vec4<f32>(_e466.x, _e466.y, _e466.z, 1f));
    let _e472 = m;
    let _e473 = (*dpdx_1);
    ex = (_e472 * vec4<f32>(_e473.x, _e473.y, _e473.z, 0f)).xyz;
    let _e480 = m;
    let _e481 = (*dpdy_1);
    ey = (_e480 * vec4<f32>(_e481.x, _e481.y, _e481.z, 0f)).xyz;
    let _e488 = ex;
    ux = (_e488.xy * 0.5f);
    let _e491 = ey;
    uy = (_e491.xy * 0.5f);
    let _e494 = c_1;
    uv_1 = ((_e494.xy * 0.5f) + vec2(0.5f));
    let _e500 = uv_1[1u];
    uv_1[1u] = (1f - _e500);
    let _e504 = ux[1u];
    ux[1u] = -(_e504);
    let _e508 = uy[1u];
    uy[1u] = -(_e508);
    let _e512 = ux[0u];
    let _e514 = uy[1u];
    let _e517 = ux[1u];
    let _e519 = uy[0u];
    det = ((_e512 * _e514) - (_e517 * _e519));
    let _e522 = det;
    if (abs(_e522) > 0.00000000000001f) {
        let _e526 = ex[2u];
        let _e528 = uy[1u];
        let _e531 = ey[2u];
        let _e533 = ux[1u];
        let _e537 = ey[2u];
        let _e539 = ux[0u];
        let _e542 = ex[2u];
        let _e544 = uy[0u];
        let _e548 = det;
        local_2 = (vec2<f32>(((_e526 * _e528) - (_e531 * _e533)), ((_e537 * _e539) - (_e542 * _e544))) / vec2(_e548));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e551 = local_2;
    slope = _e551;
    let _e552 = radius;
    let _e554 = texel;
    let _e556 = size_1;
    let _e558 = (*i);
    let _e561 = unnamed.cascadeDepths[_e558];
    limit = ((((4f * _e552) * _e554) * _e556) / _e561);
    let _e564 = c_1[2u];
    let _e565 = texel;
    let _e567 = (*i);
    let _e570 = unnamed.cascadeDepths[_e567];
    let _e573 = slope;
    let _e575 = size_1;
    let _e577 = limit;
    z = ((_e564 - ((0.6f * _e565) / _e570)) - min((length(_e573) / _e575), _e577));
    let _e580 = size_1;
    lo = vec2((0.5f / _e580));
    let _e583 = lo;
    hi = (vec2<f32>(1f, 1f) - _e583);
    v = 0f;
    let _e585 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e585);
    let _e587 = uv_1;
    let _e588 = offset_1;
    let _e590 = lo;
    let _e591 = hi;
    q_2 = clamp((_e587 + _e588), _e590, _e591);
    let _e593 = z;
    let _e594 = slope;
    let _e595 = offset_1;
    let _e597 = limit;
    let _e599 = limit;
    plane_1 = (_e593 + clamp(dot(_e594, _e595), -(_e597), _e599));
    let _e602 = plane_1;
    let _e603 = (*i);
    let _e606 = q_2[0u];
    let _e608 = count;
    let _e611 = q_2[1u];
    let _e613 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e603) + _e606) / _e608), _e611), 0f);
    let _e616 = v;
    v = (_e616 + step(_e602, _e613.x));
    let _e618 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e618);
    let _e620 = uv_1;
    let _e621 = offset_2;
    let _e623 = lo;
    let _e624 = hi;
    q_3 = clamp((_e620 + _e621), _e623, _e624);
    let _e626 = z;
    let _e627 = slope;
    let _e628 = offset_2;
    let _e630 = limit;
    let _e632 = limit;
    plane_2 = (_e626 + clamp(dot(_e627, _e628), -(_e630), _e632));
    let _e635 = plane_2;
    let _e636 = (*i);
    let _e639 = q_3[0u];
    let _e641 = count;
    let _e644 = q_3[1u];
    let _e646 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e636) + _e639) / _e641), _e644), 0f);
    let _e649 = v;
    v = (_e649 + step(_e635, _e646.x));
    let _e651 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e651);
    let _e653 = uv_1;
    let _e654 = offset_3;
    let _e656 = lo;
    let _e657 = hi;
    q_4 = clamp((_e653 + _e654), _e656, _e657);
    let _e659 = z;
    let _e660 = slope;
    let _e661 = offset_3;
    let _e663 = limit;
    let _e665 = limit;
    plane_3 = (_e659 + clamp(dot(_e660, _e661), -(_e663), _e665));
    let _e668 = plane_3;
    let _e669 = (*i);
    let _e672 = q_4[0u];
    let _e674 = count;
    let _e677 = q_4[1u];
    let _e679 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e669) + _e672) / _e674), _e677), 0f);
    let _e682 = v;
    v = (_e682 + step(_e668, _e679.x));
    let _e684 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e684);
    let _e686 = uv_1;
    let _e687 = offset_4;
    let _e689 = lo;
    let _e690 = hi;
    q_5 = clamp((_e686 + _e687), _e689, _e690);
    let _e692 = z;
    let _e693 = slope;
    let _e694 = offset_4;
    let _e696 = limit;
    let _e698 = limit;
    plane_4 = (_e692 + clamp(dot(_e693, _e694), -(_e696), _e698));
    let _e701 = plane_4;
    let _e702 = (*i);
    let _e705 = q_5[0u];
    let _e707 = count;
    let _e710 = q_5[1u];
    let _e712 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e702) + _e705) / _e707), _e710), 0f);
    let _e715 = v;
    v = (_e715 + step(_e701, _e712.x));
    let _e717 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e717);
    let _e719 = uv_1;
    let _e720 = offset_5;
    let _e722 = lo;
    let _e723 = hi;
    q_6 = clamp((_e719 + _e720), _e722, _e723);
    let _e725 = z;
    let _e726 = slope;
    let _e727 = offset_5;
    let _e729 = limit;
    let _e731 = limit;
    plane_5 = (_e725 + clamp(dot(_e726, _e727), -(_e729), _e731));
    let _e734 = plane_5;
    let _e735 = (*i);
    let _e738 = q_6[0u];
    let _e740 = count;
    let _e743 = q_6[1u];
    let _e745 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e735) + _e738) / _e740), _e743), 0f);
    let _e748 = v;
    v = (_e748 + step(_e734, _e745.x));
    let _e750 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e750);
    let _e752 = uv_1;
    let _e753 = offset_6;
    let _e755 = lo;
    let _e756 = hi;
    q_7 = clamp((_e752 + _e753), _e755, _e756);
    let _e758 = z;
    let _e759 = slope;
    let _e760 = offset_6;
    let _e762 = limit;
    let _e764 = limit;
    plane_6 = (_e758 + clamp(dot(_e759, _e760), -(_e762), _e764));
    let _e767 = plane_6;
    let _e768 = (*i);
    let _e771 = q_7[0u];
    let _e773 = count;
    let _e776 = q_7[1u];
    let _e778 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e768) + _e771) / _e773), _e776), 0f);
    let _e781 = v;
    v = (_e781 + step(_e767, _e778.x));
    let _e783 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e783);
    let _e785 = uv_1;
    let _e786 = offset_7;
    let _e788 = lo;
    let _e789 = hi;
    q_8 = clamp((_e785 + _e786), _e788, _e789);
    let _e791 = z;
    let _e792 = slope;
    let _e793 = offset_7;
    let _e795 = limit;
    let _e797 = limit;
    plane_7 = (_e791 + clamp(dot(_e792, _e793), -(_e795), _e797));
    let _e800 = plane_7;
    let _e801 = (*i);
    let _e804 = q_8[0u];
    let _e806 = count;
    let _e809 = q_8[1u];
    let _e811 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e801) + _e804) / _e806), _e809), 0f);
    let _e814 = v;
    v = (_e814 + step(_e800, _e811.x));
    let _e816 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e816);
    let _e818 = uv_1;
    let _e819 = offset_8;
    let _e821 = lo;
    let _e822 = hi;
    q_9 = clamp((_e818 + _e819), _e821, _e822);
    let _e824 = z;
    let _e825 = slope;
    let _e826 = offset_8;
    let _e828 = limit;
    let _e830 = limit;
    plane_8 = (_e824 + clamp(dot(_e825, _e826), -(_e828), _e830));
    let _e833 = plane_8;
    let _e834 = (*i);
    let _e837 = q_9[0u];
    let _e839 = count;
    let _e842 = q_9[1u];
    let _e844 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e834) + _e837) / _e839), _e842), 0f);
    let _e847 = v;
    v = (_e847 + step(_e833, _e844.x));
    let _e849 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e849);
    let _e851 = uv_1;
    let _e852 = offset_9;
    let _e854 = lo;
    let _e855 = hi;
    q_10 = clamp((_e851 + _e852), _e854, _e855);
    let _e857 = z;
    let _e858 = slope;
    let _e859 = offset_9;
    let _e861 = limit;
    let _e863 = limit;
    plane_9 = (_e857 + clamp(dot(_e858, _e859), -(_e861), _e863));
    let _e866 = plane_9;
    let _e867 = (*i);
    let _e870 = q_10[0u];
    let _e872 = count;
    let _e875 = q_10[1u];
    let _e877 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e867) + _e870) / _e872), _e875), 0f);
    let _e880 = v;
    v = (_e880 + step(_e866, _e877.x));
    let _e882 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e882);
    let _e884 = uv_1;
    let _e885 = offset_10;
    let _e887 = lo;
    let _e888 = hi;
    q_11 = clamp((_e884 + _e885), _e887, _e888);
    let _e890 = z;
    let _e891 = slope;
    let _e892 = offset_10;
    let _e894 = limit;
    let _e896 = limit;
    plane_10 = (_e890 + clamp(dot(_e891, _e892), -(_e894), _e896));
    let _e899 = plane_10;
    let _e900 = (*i);
    let _e903 = q_11[0u];
    let _e905 = count;
    let _e908 = q_11[1u];
    let _e910 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e900) + _e903) / _e905), _e908), 0f);
    let _e913 = v;
    v = (_e913 + step(_e899, _e910.x));
    let _e915 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e915);
    let _e917 = uv_1;
    let _e918 = offset_11;
    let _e920 = lo;
    let _e921 = hi;
    q_12 = clamp((_e917 + _e918), _e920, _e921);
    let _e923 = z;
    let _e924 = slope;
    let _e925 = offset_11;
    let _e927 = limit;
    let _e929 = limit;
    plane_11 = (_e923 + clamp(dot(_e924, _e925), -(_e927), _e929));
    let _e932 = plane_11;
    let _e933 = (*i);
    let _e936 = q_12[0u];
    let _e938 = count;
    let _e941 = q_12[1u];
    let _e943 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e933) + _e936) / _e938), _e941), 0f);
    let _e946 = v;
    v = (_e946 + step(_e932, _e943.x));
    let _e948 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e948);
    let _e950 = uv_1;
    let _e951 = offset_12;
    let _e953 = lo;
    let _e954 = hi;
    q_13 = clamp((_e950 + _e951), _e953, _e954);
    let _e956 = z;
    let _e957 = slope;
    let _e958 = offset_12;
    let _e960 = limit;
    let _e962 = limit;
    plane_12 = (_e956 + clamp(dot(_e957, _e958), -(_e960), _e962));
    let _e965 = plane_12;
    let _e966 = (*i);
    let _e969 = q_13[0u];
    let _e971 = count;
    let _e974 = q_13[1u];
    let _e976 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e966) + _e969) / _e971), _e974), 0f);
    let _e979 = v;
    v = (_e979 + step(_e965, _e976.x));
    let _e981 = v;
    return (_e981 / 12f);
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

    let _e399 = (*p_4);
    let _e401 = unnamed_1.camera;
    let _e405 = unnamed.cascadeView;
    depth = dot((_e399 - _e401.xyz), _e405.xyz);
    let _e410 = unnamed.cascadeView[3u];
    count_1 = i32(_e410);
    let _e414 = unnamed.cascadeSettings[3u];
    previous = _e414;
    i_1 = 0i;
    loop {
        let _e415 = i_1;
        if (_e415 < 4i) {
            let _e417 = i_1;
            let _e418 = count_1;
            if (_e417 >= _e418) {
                break;
            }
            let _e420 = i_1;
            let _e423 = unnamed.cascadeSplits[_e420];
            split = _e423;
            let _e424 = depth;
            let _e425 = split;
            if (_e424 <= _e425) {
                let _e427 = i_1;
                param_4 = _e427;
                let _e428 = (*p_4);
                param_5 = _e428;
                let _e429 = (*n_2);
                param_6 = _e429;
                let _e430 = (*dpdx_2);
                param_7 = _e430;
                let _e431 = (*dpdy_2);
                param_8 = _e431;
                let _e432 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e432;
                let _e433 = split;
                let _e434 = previous;
                let _e438 = unnamed.cascadeSettings[0u];
                band = ((_e433 - _e434) * _e438);
                let _e440 = band;
                if (_e440 > 0f) {
                    let _e442 = split;
                    let _e443 = band;
                    let _e445 = split;
                    let _e446 = depth;
                    local_3 = smoothstep((_e442 - _e443), _e445, _e446);
                } else {
                    local_3 = 0f;
                }
                let _e448 = local_3;
                f_1 = _e448;
                let _e449 = f_1;
                if (_e449 > 0f) {
                    let _e451 = v_1;
                    let _e452 = i_1;
                    let _e454 = count_1;
                    if ((_e452 + 1i) < _e454) {
                        let _e456 = i_1;
                        param_9 = (_e456 + 1i);
                        let _e458 = (*p_4);
                        param_10 = _e458;
                        let _e459 = (*n_2);
                        param_11 = _e459;
                        let _e460 = (*dpdx_2);
                        param_12 = _e460;
                        let _e461 = (*dpdy_2);
                        param_13 = _e461;
                        let _e462 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e462;
                    } else {
                        local_4 = 1f;
                    }
                    let _e463 = local_4;
                    let _e464 = f_1;
                    v_1 = mix(_e451, _e463, _e464);
                }
                let _e466 = v_1;
                return _e466;
            }
            let _e467 = split;
            previous = _e467;
            continue;
        } else {
            break;
        }
        continuing {
            let _e468 = i_1;
            i_1 = (_e468 + 1i);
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
    var phi_364_: bool;
    var phi_371_: bool;

    let _e383 = (*p_5);
    let _e385 = (*p_5);
    edge = min(_e383.xy, (vec2(1f) - _e385.xy));
    let _e391 = edge[0u];
    let _e393 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e391, _e393));
    let _e396 = fade;
    let _e397 = (_e396 == 0f);
    phi_364_ = _e397;
    if !(_e397) {
        let _e400 = (*p_5)[2u];
        phi_364_ = (_e400 < 0f);
    }
    let _e403 = phi_364_;
    phi_371_ = _e403;
    if !(_e403) {
        let _e406 = (*p_5)[2u];
        phi_371_ = (_e406 > 1f);
    }
    let _e409 = phi_371_;
    if _e409 {
        return 1f;
    }
    let _e410 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e410)));
    let _e416 = (*p_5)[2u];
    z_1 = (_e416 - 0.00024f);
    let _e418 = z_1;
    let _e419 = (*p_5);
    let _e421 = textureSample(shadowMapTexture, shadowMapSampler, _e419.xy);
    v_2 = step(_e418, _e421.x);
    let _e424 = d_1;
    a_1 = (_e424 * vec2<f32>(0.53f, 1.23f));
    let _e426 = d_1;
    b = (_e426 * vec2<f32>(1.23f, -0.53f));
    let _e428 = z_1;
    let _e429 = (*p_5);
    let _e431 = a_1;
    let _e433 = textureSample(shadowMapTexture, shadowMapSampler, (_e429.xy + _e431));
    let _e436 = z_1;
    let _e437 = (*p_5);
    let _e439 = a_1;
    let _e441 = textureSample(shadowMapTexture, shadowMapSampler, (_e437.xy - _e439));
    let _e445 = v_2;
    v_2 = (_e445 + (step(_e428, _e433.x) + step(_e436, _e441.x)));
    let _e447 = z_1;
    let _e448 = (*p_5);
    let _e450 = b;
    let _e452 = textureSample(shadowMapTexture, shadowMapSampler, (_e448.xy + _e450));
    let _e455 = z_1;
    let _e456 = (*p_5);
    let _e458 = b;
    let _e460 = textureSample(shadowMapTexture, shadowMapSampler, (_e456.xy - _e458));
    let _e464 = v_2;
    v_2 = (_e464 + (step(_e447, _e452.x) + step(_e455, _e460.x)));
    let _e466 = v_2;
    let _e468 = fade;
    return mix(1f, (_e466 * 0.2f), _e468);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e384 = (*xz);
    let _e385 = (*motion);
    let _e387 = (*time);
    let _e391 = (*motion)[2u];
    p_6 = ((_e384 - (_e385.xy * _e387)) / vec2(_e391));
    let _e394 = p_6;
    param_14 = _e394;
    let _e395 = noise2_u0028_vf2_u003b((&param_14));
    let _e397 = p_6;
    param_15 = ((_e397 * 2.03f) + vec2(7.1f));
    let _e401 = noise2_u0028_vf2_u003b((&param_15));
    let _e404 = p_6;
    param_16 = ((_e404 * 4.11f) + vec2(2.3f));
    let _e408 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e395) + (0.3f * _e401)) + (0.2f * _e408));
    let _e412 = (*layer)[2u];
    let _e416 = (*layer)[2u];
    let _e419 = n_3;
    return smoothstep(((1f - _e412) - 0.12f), ((1f - _e416) + 0.12f), _e419);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1804_: bool;
    var phi_1811_: bool;
    var phi_1818_: bool;

    phi_1804_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e388 = (*layer_1)[1u];
        phi_1804_ = (_e388 <= 0f);
    }
    let _e391 = phi_1804_;
    phi_1811_ = _e391;
    if !(_e391) {
        let _e394 = (*motion_1)[3u];
        phi_1811_ = (_e394 <= 0f);
    }
    let _e397 = phi_1811_;
    phi_1818_ = _e397;
    if !(_e397) {
        let _e400 = (*l_1)[1u];
        phi_1818_ = (_e400 <= 0.01f);
    }
    let _e403 = phi_1818_;
    if _e403 {
        return 1f;
    }
    let _e405 = (*layer_1)[0u];
    let _e407 = (*layer_1)[1u];
    let _e411 = (*p_7)[1u];
    let _e414 = (*l_1)[1u];
    t_1 = (((_e405 + (0.5f * _e407)) - _e411) / _e414);
    let _e416 = t_1;
    if (_e416 <= 0f) {
        return 1f;
    }
    let _e418 = (*p_7);
    let _e420 = (*l_1);
    let _e422 = t_1;
    param_17 = (_e418.xz + (_e420.xz * _e422));
    let _e425 = (*time_1);
    param_18 = _e425;
    let _e426 = (*layer_1);
    param_19 = _e426;
    let _e427 = (*motion_1);
    param_20 = _e427;
    let _e428 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e430 = (*layer_1)[3u];
    let _e433 = (*layer_1)[1u];
    let _e437 = (*l_1)[1u];
    depth_1 = ((((_e428 * _e430) * _e433) * 0.6f) / _e437);
    let _e439 = depth_1;
    let _e443 = (*motion_1)[3u];
    return mix(1f, exp(-(_e439)), _e443);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e379 = (*v_3);
    let _e380 = (*v_3);
    length2_ = dot(_e379, _e380);
    let _e382 = length2_;
    if (_e382 > 0.00000000000000000001f) {
        let _e384 = (*v_3);
        let _e385 = length2_;
        local_5 = (_e384 * inverseSqrt(_e385));
    } else {
        let _e388 = (*fallback);
        local_5 = _e388;
    }
    let _e389 = local_5;
    return _e389;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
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
    var b_1: vec3<f32>;
    var local_6: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var param_38: vec2<f32>;
    var phi_1924_: bool;

    let _e403 = unnamed_1.sun;
    param_21 = _e403.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e405 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e405;
    let _e406 = world_1;
    param_23 = _e406;
    let _e407 = l_2;
    param_24 = _e407;
    let _e410 = unnamed_1.camera[3u];
    param_25 = _e410;
    let _e412 = unnamed.cloudLayer;
    param_26 = _e412;
    let _e414 = unnamed.cloudMotion;
    param_27 = _e414;
    let _e415 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e415;
    phi_1924_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e419 = unnamed.cascadeView[3u];
        phi_1924_ = (_e419 < 0.5f);
    }
    let _e422 = phi_1924_;
    if _e422 {
        let _e424 = unnamed_1.drawLightProjection;
        let _e425 = world_1;
        let _e426 = surfaceNormal_1;
        let _e428 = (_e425 + (_e426 * 0.022f));
        shadowCoord = (_e424 * vec4<f32>(_e428.x, _e428.y, _e428.z, 1f)).xyz;
        let _e435 = shadowCoord;
        let _e439 = ((_e435.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e439.x;
        shadowCoord[1u] = _e439.y;
        let _e444 = shadowCoord;
        param_28 = _e444;
        let _e445 = visibility_u0028_vf3_u003b((&param_28));
        let _e446 = clouds;
        return (_e445 * _e446);
    }
    let _e448 = (*n_4);
    let _e449 = l_2;
    if (dot(_e448, _e449) < 0f) {
        let _e452 = (*n_4);
        local_6 = -(_e452);
    } else {
        let _e454 = (*n_4);
        local_6 = _e454;
    }
    let _e455 = local_6;
    b_1 = _e455;
    let _e456 = world_1;
    param_29 = _e456;
    let _e457 = b_1;
    param_30 = _e457;
    let _e458 = (*dpdx_3);
    param_31 = _e458;
    let _e459 = (*dpdy_3);
    param_32 = _e459;
    let _e460 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32));
    let _e461 = world_1;
    param_33 = _e461;
    let _e462 = b_1;
    param_34 = _e462;
    let _e463 = l_2;
    param_35 = _e463;
    let _e464 = (*dpdx_3);
    param_36 = _e464;
    let _e465 = (*dpdy_3);
    param_37 = _e465;
    let _e466 = (*depthSlope_1);
    param_38 = _e466;
    let _e467 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_33), (&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
    let _e469 = clouds;
    return ((_e460 * _e467) * _e469);
}

fn debugDraw_u0028_() -> i32 {
    let _e376 = surfaceMode[2u];
    return i32(_e376);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e376 = (*c_2);
    (*c_2) = clamp(_e376, vec3(0f), vec3(1f));
    let _e380 = (*c_2);
    let _e385 = (*c_2);
    let _e387 = (*c_2);
    return select(((pow(_e380, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e385 * 12.92f), (_e387 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_39: vec3<f32>;
    var id: u32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e389 = (*view);
    if (_e389 == 1i) {
        let _e391 = (*base);
        param_39 = _e391;
        let _e392 = linearToSrgb_u0028_vf3_u003b((&param_39));
        c_3 = _e392;
    } else {
        let _e393 = (*view);
        if (_e393 == 2i) {
            let _e395 = (*n_5);
            c_3 = clamp(((_e395 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e402 = (*view);
            if (_e402 == 3i) {
                let _e404 = (*roughness);
                c_3 = vec3(_e404);
            } else {
                let _e406 = (*view);
                if (_e406 == 4i) {
                    let _e408 = world_1;
                    let _e410 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e408, _e410.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e419 = (*view);
                    if (_e419 == 5i) {
                        let _e421 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e421 + 1i)) * 10368889u) & 16777215u);
                        let _e426 = id;
                        let _e430 = id;
                        let _e435 = id;
                        c_3 = (vec3<f32>(f32((_e426 >> u32(16i))), f32(((_e430 >> u32(8i)) & 255u)), f32((_e435 & 255u))) / vec3(255f));
                    } else {
                        let _e441 = (*view);
                        if (_e441 == 6i) {
                            let _e443 = (*direct);
                            param_40 = _e443;
                            let _e444 = linearToSrgb_u0028_vf3_u003b((&param_40));
                            c_3 = _e444;
                        } else {
                            let _e445 = (*view);
                            if (_e445 == 7i) {
                                let _e447 = (*indirect);
                                param_41 = _e447;
                                let _e448 = linearToSrgb_u0028_vf3_u003b((&param_41));
                                c_3 = _e448;
                            } else {
                                let _e449 = (*view);
                                if (_e449 == 8i) {
                                    let _e451 = (*reflection);
                                    param_42 = _e451;
                                    let _e452 = linearToSrgb_u0028_vf3_u003b((&param_42));
                                    c_3 = _e452;
                                } else {
                                    let _e453 = (*view);
                                    if (_e453 == 9i) {
                                        let _e455 = (*shadow);
                                        c_3 = vec3(_e455);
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
    let _e457 = c_3;
    return vec4<f32>(_e457.x, _e457.y, _e457.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e380 = unnamed_1.sun[3u];
    let _e381 = (*c_4);
    (*c_4) = (_e381 * _e380);
    let _e383 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e383 - vec3(0.68f)));
    let _e387 = (*c_4);
    let _e389 = toe;
    let _e391 = toe;
    (*c_4) = (min(_e387, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e389 * 0.34f) / (_e391 + vec3(0.34f))));
    let _e396 = (*c_4);
    (*c_4) = (((_e396 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e402 = (*c_4);
    let _e405 = (*c_4);
    (*c_4) = mix(vec3(dot(_e402, vec3<f32>(0.24f, 0.67f, 0.09f))), _e405, vec3(1.11f));
    let _e409 = (*c_4)[2u];
    let _e413 = (*c_4);
    (*c_4) = (_e413 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e409))));
    let _e415 = (*c_4);
    let _e416 = (*ndc_1);
    let _e417 = (*ndc_1);
    return (_e415 * (1f - (0.105f * dot(_e416, _e417))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_1: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_43: vec2<f32>;
    var param_44: vec2<f32>;
    var param_45: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e388 = (*dir)[1u];
    up = max(_e388, 0f);
    let _e391 = unnamed_1.fog;
    let _e393 = up;
    c_5 = mix(_e391.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e393)));
    let _e397 = c_5;
    let _e398 = up;
    c_5 = mix(_e397, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e398)));
    let _e402 = (*light_1);
    halo = pow(_e402, 9f);
    let _e404 = halo;
    let _e406 = c_5;
    c_5 = (_e406 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e404));
    let _e408 = (*dir);
    let _e410 = up;
    let _e416 = unnamed_1.camera[3u];
    st = ((_e408.xz * (1.65f / (_e410 + 0.085f))) + vec2<f32>((_e416 * 0.009f), 0f));
    let _e420 = st;
    param_43 = _e420;
    let _e421 = noise2_u0028_vf2_u003b((&param_43));
    let _e423 = st;
    param_44 = (_e423 * 2.15f);
    let _e425 = noise2_u0028_vf2_u003b((&param_44));
    let _e428 = st;
    param_45 = (_e428 * 5.2f);
    let _e430 = noise2_u0028_vf2_u003b((&param_45));
    cloud = (((0.55f * _e421) + (0.29f * _e425)) + (0.16f * _e430));
    let _e433 = cloud;
    let _e435 = up;
    cover = (smoothstep(0.48f, 0.72f, _e433) * smoothstep(0.015f, 0.19f, _e435));
    let _e438 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e438)));
    let _e442 = c_5;
    let _e443 = cloudTint;
    let _e444 = halo;
    let _e447 = cover;
    c_5 = mix(_e442, (_e443 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e444)), vec3((_e447 * 0.85f)));
    let _e451 = (*light_1);
    let _e454 = (*light_1);
    let _e459 = c_5;
    c_5 = (_e459 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e451, 74f) * 0.55f) + (0.62f * pow(_e454, 580f)))));
    let _e461 = c_5;
    let _e462 = (*light_1);
    return (_e461 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e462)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_7: f32;

    let _e384 = screenPosition[3u];
    reach_1 = _e384;
    let _e385 = reach_1;
    if (_e385 <= 0f) {
        return 1f;
    }
    let _e387 = screenPosition;
    let _e390 = screenPosition[2u];
    ndc_2 = (_e387.xy / vec2(_e390));
    let _e393 = ndc_2;
    uv_2 = ((_e393 * 0.5f) + vec2(0.5f));
    let _e398 = uv_2[1u];
    uv_2[1u] = (1f - _e398);
    let _e401 = uv_2;
    let _e402 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e401, 0f);
    d_2 = _e402.x;
    let _e404 = d_2;
    if (_e404 >= 0.9999998f) {
        return 1f;
    }
    let _e407 = unnamed.cameraInverse;
    let _e408 = ndc_2;
    let _e409 = d_2;
    hit_1 = (_e407 * vec4<f32>(_e408.x, _e408.y, _e409, 1f));
    let _e415 = hit_1[3u];
    let _e416 = hit_1;
    let _e419 = (_e416.xyz / vec3(_e415));
    hit_1[0u] = _e419.x;
    hit_1[1u] = _e419.y;
    hit_1[2u] = _e419.z;
    let _e426 = hit_1;
    let _e428 = world_1;
    behind = (_e426.xyz - _e428);
    let _e430 = behind;
    let _e431 = world_1;
    let _e433 = unnamed_1.camera;
    if (dot(_e430, (_e431 - _e433.xyz)) > 0f) {
        let _e438 = behind;
        local_7 = length(_e438);
    } else {
        local_7 = 0f;
    }
    let _e440 = local_7;
    gap_1 = _e440;
    let _e441 = reach_1;
    let _e442 = gap_1;
    return smoothstep(0f, _e441, _e442);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e376 = surfaceMode[3u];
    return i32(_e376);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_46: f32;
    var param_47: vec3<f32>;

    let _e385 = unnamed_1.fog[3u];
    if (_e385 <= 0f) {
        let _e387 = (*c_6);
        return _e387;
    }
    let _e388 = world_1;
    let _e390 = unnamed_1.camera;
    path = (_e388 - _e390.xyz);
    let _e393 = path;
    dist = length(_e393);
    let _e395 = path;
    let _e396 = dist;
    let _e401 = unnamed_1.sun;
    light_2 = max(0f, dot((_e395 / vec3(max(_e396, 0.001f))), _e401.xyz));
    let _e407 = unnamed_1.fog[3u];
    let _e409 = dist;
    let _e414 = world_1[1u];
    air = (1f - exp(((-(_e407) * max(0f, (_e409 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e414 * 0.05f)), 0f, 1f))))));
    let _e423 = light_2;
    param_46 = _e423;
    let _e424 = hazeColor_u0028_f1_u003b((&param_46));
    airColor = _e424;
    let _e425 = light_2;
    let _e428 = light_2;
    let _e433 = airColor;
    airColor = (_e433 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e425, 38f)) + (0.29f * pow(_e428, 7f)))));
    let _e435 = (*c_6);
    let _e436 = airColor;
    param_47 = _e436;
    let _e437 = srgbToLinear_u0028_vf3_u003b((&param_47));
    let _e438 = air;
    return mix(_e435, _e437, vec3(_e438));
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_14: vec2<f32>;
    var inside: f32;
    var edge_1: f32;

    let _e389 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e389);
    let _e393 = unnamed.weatherData[2i];
    let _e398 = unnamed.weatherData[3i][3u];
    slant = (_e393.xy / vec2(max(_e398, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e402 = i_2;
        if (_e402 < 8i) {
            let _e404 = i_2;
            let _e405 = count_2;
            if (_e404 >= _e405) {
                break;
            }
            let _e407 = i_2;
            let _e412 = unnamed.weatherData[(4i + (2i * _e407))];
            lo_1 = _e412.xyz;
            let _e414 = i_2;
            let _e419 = unnamed.weatherData[(5i + (2i * _e414))];
            hi_1 = _e419.xyz;
            let _e422 = lo_1[1u];
            let _e424 = (*p_8)[1u];
            h = (_e422 - _e424);
            let _e426 = h;
            if (_e426 < 0f) {
                continue;
            }
            let _e428 = (*p_8);
            let _e430 = slant;
            let _e431 = h;
            q_14 = (_e428.xz - (_e430 * _e431));
            let _e435 = q_14[0u];
            let _e437 = lo_1[0u];
            let _e440 = hi_1[0u];
            let _e442 = q_14[0u];
            let _e446 = q_14[1u];
            let _e448 = lo_1[2u];
            let _e451 = hi_1[2u];
            let _e453 = q_14[1u];
            inside = min(min((_e435 - _e437), (_e440 - _e442)), min((_e446 - _e448), (_e451 - _e453)));
            let _e457 = h;
            edge_1 = (0.08f + (0.03f * _e457));
            let _e460 = cover_1;
            let _e461 = edge_1;
            let _e463 = edge_1;
            let _e464 = inside;
            cover_1 = max(_e460, smoothstep(-(_e461), _e463, _e464));
            continue;
        } else {
            break;
        }
        continuing {
            let _e467 = i_2;
            i_2 = (_e467 + 1i);
        }
    }
    let _e469 = cover_1;
    return _e469;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_48: vec3<f32>;

    let _e385 = unnamed.weatherData[1i][2u];
    flash = _e385;
    let _e386 = flash;
    if (NO_WEATHER || (_e386 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e389 = world_1;
    param_48 = _e389;
    let _e390 = shelterCover_u0028_vf3_u003b((&param_48));
    open = (1f - (0.75f * _e390));
    let _e393 = flash;
    let _e394 = open;
    let _e398 = unnamed.weatherData[3i];
    let _e401 = (*base_1);
    let _e403 = (*metallic);
    let _e406 = (*ao);
    let _e409 = (*n_6)[1u];
    return (((((_e398.xyz * (_e393 * _e394)) * _e401) * (1f - _e403)) * _e406) * (0.35f + (0.65f * max(_e409, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e377 = (*uv_3);
    let _e378 = (*pitch);
    let _e383 = (*pitch);
    return ((vec2(1f) + (_e377 * (_e378 - 2f))) / vec2(_e383));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2725_: bool;

    let _e377 = (*ray);
    a_2 = abs(_e377);
    let _e380 = a_2[0u];
    let _e382 = a_2[1u];
    let _e383 = (_e380 >= _e382);
    phi_2725_ = _e383;
    if _e383 {
        let _e385 = a_2[0u];
        let _e387 = a_2[2u];
        phi_2725_ = (_e385 >= _e387);
    }
    let _e390 = phi_2725_;
    if _e390 {
        let _e392 = (*ray)[0u];
        return select(1i, 0i, (_e392 >= 0f));
    }
    let _e396 = a_2[1u];
    let _e398 = a_2[2u];
    if (_e396 >= _e398) {
        let _e401 = (*ray)[1u];
        return select(3i, 2i, (_e401 >= 0f));
    }
    let _e405 = (*ray)[2u];
    return select(5i, 4i, (_e405 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_49: vec3<f32>;
    var st_1: vec2<f32>;
    var local_8: f32;
    var local_9: f32;
    var local_10: f32;
    var param_50: vec2<f32>;
    var param_51: f32;

    let _e385 = (*d_3);
    param_49 = _e385;
    let _e386 = pointFace_u0028_vf3_u003b((&param_49));
    face = _e386;
    let _e387 = face;
    if (_e387 < 2i) {
        let _e389 = face;
        if (_e389 == 0i) {
            let _e392 = (*d_3)[2u];
            local_8 = -(_e392);
        } else {
            let _e395 = (*d_3)[2u];
            local_8 = _e395;
        }
        let _e396 = local_8;
        let _e398 = (*d_3)[1u];
        let _e402 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e396, -(_e398)) / vec2(abs(_e402)));
    } else {
        let _e406 = face;
        if (_e406 < 4i) {
            let _e409 = (*d_3)[0u];
            let _e410 = face;
            if (_e410 == 2i) {
                let _e413 = (*d_3)[2u];
                local_9 = _e413;
            } else {
                let _e415 = (*d_3)[2u];
                local_9 = -(_e415);
            }
            let _e417 = local_9;
            let _e420 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e409, _e417) / vec2(abs(_e420)));
        } else {
            let _e424 = face;
            if (_e424 == 4i) {
                let _e427 = (*d_3)[0u];
                local_10 = _e427;
            } else {
                let _e429 = (*d_3)[0u];
                local_10 = -(_e429);
            }
            let _e431 = local_10;
            let _e433 = (*d_3)[1u];
            let _e437 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e431, -(_e433)) / vec2(abs(_e437)));
        }
    }
    let _e441 = face;
    let _e444 = st_1;
    param_50 = ((_e444 * 0.5f) + vec2(0.5f));
    let _e448 = (*pitch_1);
    param_51 = _e448;
    let _e449 = innerTile_u0028_vf2_u003b_f1_u003b((&param_50), (&param_51));
    return (vec2<f32>(f32(_e441), 0f) + _e449);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_52: vec3<f32>;
    var param_53: f32;

    let _e384 = unnamed.localLights[0i][2u];
    c_7 = _e384;
    let _e388 = unnamed.localLights[0i][3u];
    s = _e388;
    let _e389 = c_7;
    let _e391 = (*direction)[0u];
    let _e393 = s;
    let _e395 = (*direction)[2u];
    let _e399 = (*direction)[1u];
    let _e400 = s;
    let _e402 = (*direction)[0u];
    let _e404 = c_7;
    let _e406 = (*direction)[2u];
    param_52 = vec3<f32>(((_e389 * _e391) - (_e393 * _e395)), _e399, ((_e400 * _e402) + (_e404 * _e406)));
    let _e410 = (*pitch_2);
    param_53 = _e410;
    let _e411 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_52), (&param_53));
    return _e411;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e378 = (*face_1);
    let _e379 = (*layer_2);
    let _e384 = (*grid);
    let _e386 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e378 + vec2<f32>(0f, (6f + (8f * _e379)))) / _e384), 0f);
    return _e386.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e382 = (*roughness_1);
    row = (_e382 * 5f);
    let _e384 = (*face_2);
    let _e385 = row;
    let _e387 = (*layer_3);
    lo_2 = (_e384 + vec2<f32>(0f, (floor(_e385) + (8f * _e387))));
    let _e392 = (*face_2);
    let _e393 = row;
    let _e395 = (*layer_3);
    hi_2 = (_e392 + vec2<f32>(0f, (ceil(_e393) + (8f * _e395))));
    let _e400 = lo_2;
    let _e401 = (*grid_1);
    let _e403 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e400 / _e401), 0f);
    let _e405 = hi_2;
    let _e406 = (*grid_1);
    let _e408 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e405 / _e406), 0f);
    let _e410 = row;
    return mix(_e403.xyz, _e408.xyz, vec3(fract(_e410)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e385 = (*i_3);
    let _e390 = unnamed.reflectionData[(4i + (2i * _e385))];
    center_1 = _e390.xyz;
    let _e392 = (*i_3);
    let _e397 = unnamed.reflectionData[(5i + (2i * _e392))];
    extents = _e397.xyz;
    let _e399 = center_1;
    let _e400 = extents;
    let _e402 = (*p_9);
    low = ((_e399 - _e400) - _e402);
    let _e404 = center_1;
    let _e405 = extents;
    let _e407 = (*p_9);
    high = ((_e404 + _e405) - _e407);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e409 = axis;
        if (_e409 < 3i) {
            let _e411 = axis;
            let _e413 = (*r)[_e411];
            if (abs(_e413) >= 0.000001f) {
                let _e416 = t_2;
                let _e417 = axis;
                let _e419 = low[_e417];
                let _e420 = axis;
                let _e422 = (*r)[_e420];
                let _e424 = axis;
                let _e426 = high[_e424];
                let _e427 = axis;
                let _e429 = (*r)[_e427];
                t_2 = min(_e416, max((_e419 / _e422), (_e426 / _e429)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e433 = axis;
            axis = (_e433 + 1i);
        }
    }
    let _e435 = t_2;
    if (_e435 < 100000000000000000000000000000f) {
        let _e437 = (*p_9);
        let _e438 = (*r);
        let _e439 = t_2;
        let _e443 = center_1;
        local_11 = ((_e437 + (_e438 * max(_e439, 0f))) - _e443);
    } else {
        let _e445 = (*r);
        local_11 = _e445;
    }
    let _e446 = local_11;
    return _e446;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_12: f32;

    let _e382 = (*i_4);
    let _e387 = unnamed.reflectionData[(4i + (2i * _e382))];
    shape = _e387;
    let _e388 = (*i_4);
    let _e393 = unnamed.reflectionData[(5i + (2i * _e388))];
    size_2 = _e393;
    let _e394 = size_2;
    let _e396 = (*p_10);
    let _e397 = shape;
    inside_1 = (_e394.xyz - abs((_e396 - _e397.xyz)));
    let _e403 = inside_1[0u];
    let _e405 = inside_1[1u];
    let _e407 = inside_1[2u];
    margin = min(_e403, min(_e405, _e407));
    let _e410 = margin;
    if (_e410 <= 0f) {
        return 0f;
    }
    let _e413 = shape[3u];
    if (_e413 > 0f) {
        let _e415 = margin;
        let _e417 = shape[3u];
        local_12 = min((_e415 / _e417), 1f);
    } else {
        local_12 = 1f;
    }
    let _e420 = local_12;
    return _e420;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e379 = unnamed.bakedLight[0i];
    let _e382 = (*x);
    let _e383 = (*y);
    let _e386 = textureLoad(environmentMapTexture, (vec2<i32>(_e379.xy) + vec2<i32>(_e382, _e383)), 0i);
    return _e386;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_11: vec2<f32>;

    let _e378 = (*d_4);
    a_3 = abs(_e378);
    let _e380 = (*d_4);
    let _e383 = a_3[0u];
    let _e385 = a_3[1u];
    let _e388 = a_3[2u];
    p_11 = (_e380.xy / vec2(((_e383 + _e385) + _e388)));
    let _e393 = (*d_4)[2u];
    if (_e393 < 0f) {
        let _e395 = p_11;
        let _e401 = p_11[0u];
        let _e405 = p_11[1u];
        p_11 = ((vec2(1f) - abs(_e395.yx)) * vec2<f32>(select(-1f, 1f, (_e401 >= 0f)), select(-1f, 1f, (_e405 >= 0f))));
    }
    let _e410 = p_11;
    return ((_e410 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_3: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_2: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns: i32;
    var across: vec4<f32>;
    var light_3: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight_1: f32;
    var at: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_56: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_59: i32;
    var param_60: i32;
    var param_61: i32;
    var param_62: i32;
    var param_63: i32;
    var param_64: i32;
    var param_65: i32;
    var param_66: i32;

    let _e423 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e423.xyz);
    let _e427 = count_3[0u];
    if (_e427 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e431 = unnamed.bakedLight[2i];
    spacing = _e431.xyz;
    let _e433 = count_3;
    last = vec3<f32>((_e433 - vec3(1i)));
    let _e437 = world_1;
    let _e440 = unnamed.bakedLight[1i];
    let _e443 = spacing;
    cell = ((_e437 - _e440.xyz) / _e443);
    let _e445 = cell;
    let _e447 = cell;
    let _e448 = last;
    beyond = max(max(-(_e445), (_e447 - _e448)), vec3<f32>(0f, 0f, 0f));
    let _e453 = beyond[0u];
    let _e455 = beyond[1u];
    let _e457 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e453, max(_e455, _e457)))), 1f);
    let _e463 = inside_2;
    if (_e463 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e466 = spacing[0u];
    let _e468 = spacing[1u];
    let _e470 = spacing[2u];
    nearest = min(_e466, min(_e468, _e470));
    let _e473 = world_1;
    let _e474 = (*n_7);
    let _e476 = (*v_4);
    let _e480 = nearest;
    from_ = (_e473 + ((((_e474 * 0.6f) + (_e476 * 0.4f)) * 0.25f) * _e480));
    let _e483 = cell;
    let _e485 = last;
    low_1 = vec3<i32>(clamp(floor(_e483), vec3<f32>(0f, 0f, 0f), _e485));
    let _e488 = cell;
    let _e489 = low_1;
    part = clamp((_e488 - vec3<f32>(_e489)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e496 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e496) / 8i);
    let _e499 = (*n_7);
    across = vec4<f32>(1f, _e499.x, _e499.y, _e499.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e504 = i_5;
        if (_e504 < 8i) {
            let _e506 = i_5;
            let _e508 = i_5;
            let _e512 = i_5;
            corner = vec3<i32>((_e506 & 1i), ((_e508 >> u32(1i)) & 1i), (_e512 >> u32(2i)));
            let _e516 = part;
            let _e519 = part;
            let _e520 = corner;
            share = mix((vec3(1f) - _e516), _e519, vec3<f32>(_e520));
            let _e524 = share[0u];
            let _e526 = share[1u];
            let _e529 = share[2u];
            weight_1 = ((_e524 * _e526) * _e529);
            let _e531 = weight_1;
            if (_e531 < 0.0001f) {
                continue;
            }
            let _e533 = low_1;
            let _e534 = corner;
            let _e536 = count_3;
            at = min((_e533 + _e534), (_e536 - vec3(1i)));
            let _e541 = at[2u];
            let _e543 = count_3[1u];
            let _e546 = at[1u];
            let _e549 = count_3[0u];
            let _e552 = at[0u];
            index = ((((_e541 * _e543) + _e546) * _e549) + _e552);
            let _e554 = index;
            let _e555 = columns;
            x_1 = ((_e554 - (i32(floor((f32(_e554) / f32(_e555)))) * _e555)) * 8i);
            let _e567 = unnamed.bakedLight[1i][3u];
            let _e569 = index;
            let _e570 = columns;
            y_1 = (i32(_e567) + ((_e569 / _e570) * 9i));
            let _e576 = unnamed.bakedLight[1i];
            let _e578 = at;
            let _e580 = spacing;
            probe = (_e576.xyz + (vec3<f32>(_e578) * _e580));
            let _e583 = probe;
            let _e584 = world_1;
            param_54 = (_e583 - _e584);
            let _e586 = (*n_7);
            param_55 = _e586;
            let _e587 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
            let _e588 = (*n_7);
            facing = ((0.5f * dot(_e587, _e588)) + 0.5f);
            let _e592 = facing;
            let _e593 = facing;
            let _e596 = weight_1;
            weight_1 = (_e596 * ((_e592 * _e593) + 0.05f));
            let _e598 = from_;
            let _e599 = probe;
            away_1 = (_e598 - _e599);
            let _e601 = away_1;
            range = length(_e601);
            let _e603 = x_1;
            let _e605 = y_1;
            let _e611 = away_1;
            param_56 = _e611;
            let _e612 = (*n_7);
            param_57 = _e612;
            let _e613 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_56), (&param_57));
            param_58 = _e613;
            let _e614 = octahedral_u0028_vf3_u003b((&param_58));
            tile = ((vec2<f32>(f32(_e603), f32((_e605 + 1i))) + vec2(1f)) + (_e614 * 6f));
            let _e619 = unnamed.bakedLight[0i];
            let _e621 = tile;
            let _e623 = textureDimensions(environmentMapTexture, 0i);
            let _e627 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e619.xy + _e621) / vec2<f32>(vec2<i32>(_e623))), 0f);
            moments = _e627.xy;
            let _e629 = range;
            let _e631 = moments[0u];
            if (_e629 > _e631) {
                let _e634 = moments[1u];
                let _e636 = moments[0u];
                let _e638 = moments[0u];
                variance = abs((_e634 - (_e636 * _e638)));
                let _e642 = range;
                let _e644 = moments[0u];
                past = (_e642 - _e644);
                let _e646 = variance;
                let _e647 = variance;
                let _e648 = past;
                let _e649 = past;
                seen = (_e646 / max((_e647 + (_e648 * _e649)), 0.00000001f));
                let _e654 = seen;
                let _e655 = seen;
                let _e657 = seen;
                let _e660 = weight_1;
                weight_1 = (_e660 * max(((_e654 * _e655) * _e657), 0.0001f));
            }
            let _e662 = x_1;
            param_59 = (_e662 + 3i);
            let _e664 = y_1;
            param_60 = _e664;
            let _e665 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_59), (&param_60));
            if (_e665.x < 0.5f) {
                let _e668 = weight_1;
                weight_1 = (_e668 * 0.001f);
            }
            let _e670 = weight_1;
            let _e671 = x_1;
            param_61 = _e671;
            let _e672 = y_1;
            param_62 = _e672;
            let _e673 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_61), (&param_62));
            let _e674 = across;
            let _e676 = x_1;
            param_63 = (_e676 + 1i);
            let _e678 = y_1;
            param_64 = _e678;
            let _e679 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_63), (&param_64));
            let _e680 = across;
            let _e682 = x_1;
            param_65 = (_e682 + 2i);
            let _e684 = y_1;
            param_66 = _e684;
            let _e685 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_65), (&param_66));
            let _e686 = across;
            let _e691 = light_3;
            light_3 = (_e691 + (max(vec3<f32>(dot(_e673, _e674), dot(_e679, _e680), dot(_e685, _e686)), vec3<f32>(0f, 0f, 0f)) * _e670));
            let _e693 = weight_1;
            let _e694 = total;
            total = (_e694 + _e693);
            continue;
        } else {
            break;
        }
        continuing {
            let _e696 = i_5;
            i_5 = (_e696 + 1i);
        }
    }
    let _e698 = light_3;
    let _e699 = total;
    let _e702 = (_e698 / vec3(max(_e699, 0.000000000001f)));
    let _e703 = inside_2;
    return vec4<f32>(_e702.x, _e702.y, _e702.z, _e703);
}

fn lightmapLight_u0028_vf3_u003b(n_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_67: i32;
    var param_68: i32;
    var at_1: vec2<f32>;
    var size_3: vec2<f32>;
    var light_4: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;

    let _e389 = lightmapCoord_1[2u];
    chart = i32((_e389 + 0.5f));
    let _e395 = unnamed.bakedLight[0i][2u];
    width = i32(_e395);
    let _e397 = chart;
    let _e398 = width;
    let _e409 = unnamed.bakedLight[2i][3u];
    let _e411 = chart;
    let _e412 = width;
    param_67 = (_e397 - (i32(floor((f32(_e397) / f32(_e398)))) * _e398));
    param_68 = (i32(_e409) + (_e411 / _e412));
    let _e415 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_67), (&param_68));
    place = _e415;
    let _e418 = unnamed.bakedLight[0i];
    let _e420 = place;
    let _e425 = lightmapCoord_1;
    let _e428 = place;
    at_1 = (((_e418.xy + _e420.xy) + vec2(0.5f)) + (clamp(_e425.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e428.zw - vec2(1f))));
    let _e434 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e434));
    let _e437 = at_1;
    let _e438 = size_3;
    let _e440 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e437 / _e438), 0f);
    light_4 = _e440.xyz;
    let _e442 = at_1;
    let _e446 = unnamed.bakedLight[0i][3u];
    let _e449 = size_3;
    let _e451 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e442 + vec2<f32>(0f, _e446)) / _e449), 0f);
    from_1 = _e451.xyz;
    let _e453 = from_1;
    let _e454 = surfaceNormal_1;
    param_69 = _e454;
    let _e455 = (*n_8);
    param_70 = _e455;
    let _e456 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_69), (&param_70));
    flatLight = (1f + max(dot(_e453, _e456), 0f));
    let _e460 = light_4;
    let _e461 = from_1;
    let _e462 = (*n_8);
    let _e465 = flatLight;
    return (_e460 * clamp(((1f + dot(_e461, _e462)) / _e465), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var phi_4889_: bool;

    phi_4889_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e385 = unnamed.bakedLight[0i][2u];
        phi_4889_ = (_e385 < 0.5f);
    }
    let _e388 = phi_4889_;
    if _e388 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e391 = unnamed.skyLight[1i];
    let _e392 = _e391.xyz;
    let _e398 = lightmapCoord_1[2u];
    if (_e398 > -0.5f) {
        let _e400 = (*n_9);
        param_71 = _e400;
        let _e401 = lightmapLight_u0028_vf3_u003b((&param_71));
        local_13 = vec4<f32>(_e401.x, _e401.y, _e401.z, 1f);
    } else {
        let _e406 = (*n_9);
        param_72 = _e406;
        let _e407 = (*v_5);
        param_73 = _e407;
        let _e408 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_72), (&param_73));
        local_13 = _e408;
    }
    let _e409 = local_13;
    return (vec4<f32>(_e392.x, _e392.y, _e392.z, 1f) * _e409);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4370_: bool;

    phi_4370_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e379 = unnamed.reflectionData[3i][0u];
        phi_4370_ = (_e379 < 0.5f);
    }
    let _e382 = phi_4370_;
    if _e382 {
        return 1f;
    }
    let _e383 = gl_FragCoord_1;
    let _e386 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e383.xy), 0i);
    return _e386.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e377 = (*ndc_3);
    uv_4 = ((_e377.xy * 0.5f) + vec2(0.5f));
    let _e383 = uv_4[1u];
    uv_4[1u] = (1f - _e383);
    let _e386 = uv_4;
    return _e386;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_10: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var last_1: f32;
    var found: f32;
    var k_1: i32;
    var f_2: f32;
    var t_3: f32;
    var q_15: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_5: f32;
    var param_74: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_75: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_76: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_77: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_78: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3774_: bool;
    var phi_3781_: bool;
    var phi_3789_: bool;
    var phi_3796_: bool;
    var phi_3901_: bool;
    var phi_3922_: bool;

    let _e430 = unnamed.reflectionData[0i];
    settings = _e430;
    let _e433 = unnamed.reflectionData[1i];
    history = _e433;
    phi_3774_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e438 = unnamed.reflectionData[3i][1u];
        phi_3774_ = (_e438 < 0.5f);
    }
    let _e441 = phi_3774_;
    phi_3781_ = _e441;
    if !(_e441) {
        let _e444 = history[2u];
        phi_3781_ = (_e444 < 0.5f);
    }
    let _e447 = phi_3781_;
    phi_3789_ = _e447;
    if !(_e447) {
        let _e449 = (*roughness_2);
        let _e451 = history[0u];
        phi_3789_ = (_e449 >= _e451);
    }
    let _e454 = phi_3789_;
    phi_3796_ = _e454;
    if !(_e454) {
        let _e457 = settings[0u];
        phi_3796_ = (_e457 <= 0f);
    }
    let _e460 = phi_3796_;
    if _e460 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e461 = (*v_6);
    let _e463 = (*n_10);
    r_1 = reflect(-(_e461), _e463);
    let _e466 = settings[1u];
    reach_2 = _e466;
    let _e468 = settings[3u];
    thickness = _e468;
    let _e470 = settings[2u];
    steps = i32(_e470);
    let _e473 = unnamed_1.camera;
    let _e475 = world_1;
    eyeDistance = distance(_e473.xyz, _e475);
    let _e477 = world_1;
    let _e478 = (*n_10);
    let _e479 = eyeDistance;
    start_1 = (_e477 + (_e478 * max(0.01f, (0.002f * _e479))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e484 = k_1;
        if (_e484 <= 64i) {
            let _e486 = k_1;
            let _e487 = steps;
            if (_e486 > _e487) {
                break;
            }
            let _e489 = k_1;
            let _e491 = steps;
            f_2 = (f32(_e489) / f32(_e491));
            let _e494 = reach_2;
            let _e495 = f_2;
            let _e497 = f_2;
            t_3 = ((_e494 * _e495) * _e497);
            let _e499 = start_1;
            let _e500 = r_1;
            let _e501 = t_3;
            q_15 = (_e499 + (_e500 * _e501));
            let _e506 = unnamed.reflectionMatrices[0i];
            let _e507 = q_15;
            clip_1 = (_e506 * vec4<f32>(_e507.x, _e507.y, _e507.z, 1f));
            let _e514 = clip_1[3u];
            if (_e514 <= 0f) {
                break;
            }
            let _e516 = clip_1;
            let _e519 = clip_1[3u];
            ndc_4 = (_e516.xyz / vec3(_e519));
            let _e522 = ndc_4;
            let _e526 = any((abs(_e522.xy) > vec2<f32>(1f, 1f)));
            phi_3901_ = _e526;
            if !(_e526) {
                let _e529 = ndc_4[2u];
                phi_3901_ = (_e529 > 1f);
            }
            let _e532 = phi_3901_;
            if _e532 {
                break;
            }
            let _e533 = ndc_4;
            param_74 = _e533;
            let _e534 = historyUV_u0028_vf3_u003b((&param_74));
            let _e535 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e534, 0f);
            d_5 = _e535.x;
            let _e537 = d_5;
            let _e538 = (_e537 < 0.9999998f);
            phi_3922_ = _e538;
            if _e538 {
                let _e539 = d_5;
                let _e541 = ndc_4[2u];
                phi_3922_ = (_e539 < _e541);
            }
            let _e544 = phi_3922_;
            if _e544 {
                let _e547 = unnamed.reflectionMatrices[1i];
                let _e548 = ndc_4;
                let _e549 = _e548.xy;
                let _e550 = d_5;
                h_1 = (_e547 * vec4<f32>(_e549.x, _e549.y, _e550, 1f));
                let _e556 = unnamed_1.camera;
                let _e558 = q_15;
                let _e561 = unnamed_1.camera;
                let _e563 = h_1;
                let _e566 = h_1[3u];
                gap_2 = (distance(_e556.xyz, _e558) - distance(_e561.xyz, (_e563.xyz / vec3(_e566))));
                let _e571 = gap_2;
                let _e572 = thickness;
                let _e573 = t_3;
                let _e574 = last_1;
                if (_e571 < (_e572 + (_e573 - _e574))) {
                    let _e578 = t_3;
                    found = _e578;
                    break;
                }
            }
            let _e579 = t_3;
            last_1 = _e579;
            continue;
        } else {
            break;
        }
        continuing {
            let _e580 = k_1;
            k_1 = (_e580 + 1i);
        }
    }
    let _e582 = found;
    if (_e582 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e584 = last_1;
    lo_3 = _e584;
    let _e585 = found;
    hi_3 = _e585;
    k_2 = 0i;
    loop {
        let _e586 = k_2;
        if (_e586 < 6i) {
            let _e588 = lo_3;
            let _e589 = hi_3;
            mid = (0.5f * (_e588 + _e589));
            let _e594 = unnamed.reflectionMatrices[0i];
            let _e595 = start_1;
            let _e596 = r_1;
            let _e597 = mid;
            let _e599 = (_e595 + (_e596 * _e597));
            clip_2 = (_e594 * vec4<f32>(_e599.x, _e599.y, _e599.z, 1f));
            let _e605 = clip_2;
            let _e608 = clip_2[3u];
            ndc_5 = (_e605.xyz / vec3(_e608));
            let _e611 = ndc_5;
            param_75 = _e611;
            let _e612 = historyUV_u0028_vf3_u003b((&param_75));
            let _e613 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e612, 0f);
            d_6 = _e613.x;
            let _e615 = d_6;
            let _e617 = ndc_5[2u];
            if (_e615 < _e617) {
                let _e619 = mid;
                hi_3 = _e619;
            } else {
                let _e620 = mid;
                lo_3 = _e620;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e621 = k_2;
            k_2 = (_e621 + 1i);
        }
    }
    let _e625 = unnamed.reflectionMatrices[0i];
    let _e626 = start_1;
    let _e627 = r_1;
    let _e628 = hi_3;
    let _e630 = (_e626 + (_e627 * _e628));
    clip_3 = (_e625 * vec4<f32>(_e630.x, _e630.y, _e630.z, 1f));
    let _e636 = clip_3;
    let _e639 = clip_3[3u];
    ndc_6 = (_e636.xyz / vec3(_e639));
    let _e642 = ndc_6;
    param_76 = _e642;
    let _e643 = historyUV_u0028_vf3_u003b((&param_76));
    uv_5 = _e643;
    let _e644 = uv_5;
    let _e645 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e644, 0f);
    d_7 = _e645.x;
    let _e647 = d_7;
    if (_e647 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e651 = unnamed.reflectionMatrices[1i];
    let _e652 = ndc_6;
    let _e653 = _e652.xy;
    let _e654 = d_7;
    h_2 = (_e651 * vec4<f32>(_e653.x, _e653.y, _e654, 1f));
    let _e659 = h_2;
    let _e662 = h_2[3u];
    hit_2 = (_e659.xyz / vec3(_e662));
    let _e667 = unnamed.reflectionMatrices[2i];
    let _e668 = hit_2;
    before = (_e667 * vec4<f32>(_e668.x, _e668.y, _e668.z, 1f));
    let _e675 = before[3u];
    if (_e675 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e677 = before;
    let _e680 = before[3u];
    previous_1 = (_e677.xyz / vec3(_e680));
    let _e683 = previous_1;
    if any((abs(_e683.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e688 = previous_1;
    param_77 = _e688;
    let _e689 = historyUV_u0028_vf3_u003b((&param_77));
    back = _e689;
    let _e690 = back;
    let _e691 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e690, 0f);
    pd = _e691.x;
    let _e693 = pd;
    if (_e693 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e697 = unnamed.reflectionMatrices[3i];
    let _e698 = previous_1;
    let _e699 = _e698.xy;
    let _e700 = pd;
    ph = (_e697 * vec4<f32>(_e699.x, _e699.y, _e700, 1f));
    let _e705 = thickness;
    let _e708 = unnamed_1.camera;
    let _e710 = hit_2;
    tolerance = max((0.5f * _e705), (0.02f * distance(_e708.xyz, _e710)));
    let _e714 = ph;
    let _e717 = ph[3u];
    let _e720 = hit_2;
    let _e722 = tolerance;
    if (distance((_e714.xyz / vec3(_e717)), _e720) > _e722) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e724 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e724));
    let _e727 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e727));
    let _e732 = back;
    let _e733 = size_4;
    let _e736 = limit_1;
    let _e738 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e732, (vec2(0.5f) / _e733), _e736), 0f);
    c_8 = _e738.xyz;
    let _e740 = (*roughness_2);
    let _e741 = (*roughness_2);
    let _e743 = hi_3;
    let _e746 = unnamed_1.camera;
    let _e748 = hit_2;
    spread = min((((_e740 * _e741) * _e743) / max(distance(_e746.xyz, _e748), 0.1f)), 0.05f);
    let _e753 = spread;
    let _e755 = size_4[1u];
    if ((_e753 * _e755) >= 1f) {
        let _e758 = spread;
        let _e760 = size_4[1u];
        let _e763 = size_4[0u];
        let _e765 = spread;
        o = vec2<f32>(((_e758 * _e760) / _e763), _e765);
        let _e767 = back;
        let _e768 = o;
        let _e770 = size_4;
        let _e773 = limit_1;
        let _e775 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e767 + _e768), (vec2(0.5f) / _e770), _e773), 0f);
        let _e777 = c_8;
        c_8 = (_e777 + _e775.xyz);
        let _e779 = back;
        let _e780 = o;
        let _e782 = size_4;
        let _e785 = limit_1;
        let _e787 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e779 - _e780), (vec2(0.5f) / _e782), _e785), 0f);
        let _e789 = c_8;
        c_8 = (_e789 + _e787.xyz);
        let _e791 = back;
        let _e793 = o[0u];
        let _e795 = o[1u];
        let _e799 = size_4;
        let _e802 = limit_1;
        let _e804 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e791 + vec2<f32>(_e793, -(_e795))), (vec2(0.5f) / _e799), _e802), 0f);
        let _e806 = c_8;
        c_8 = (_e806 + _e804.xyz);
        let _e808 = back;
        let _e810 = o[0u];
        let _e813 = o[1u];
        let _e816 = size_4;
        let _e819 = limit_1;
        let _e821 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e808 + vec2<f32>(-(_e810), _e813)), (vec2(0.5f) / _e816), _e819), 0f);
        let _e823 = c_8;
        c_8 = (_e823 + _e821.xyz);
        let _e825 = c_8;
        c_8 = (_e825 * 0.2f);
    }
    let _e828 = surfaceMode[1u];
    if (_e828 < 0.5f) {
        let _e830 = c_8;
        param_78 = _e830;
        let _e831 = srgbToLinear_u0028_vf3_u003b((&param_78));
        c_8 = _e831;
    }
    let _e834 = unnamed_1.sun[3u];
    let _e836 = c_8;
    c_8 = (_e836 / vec3(max(_e834, 0.000001f)));
    let _e839 = uv_5;
    let _e840 = uv_5;
    let _e844 = back;
    let _e845 = back;
    edge_2 = min(min(_e839, (vec2(1f) - _e840)), min(_e844, (vec2(1f) - _e845)));
    let _e851 = edge_2[0u];
    let _e853 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e851, _e853));
    let _e856 = hi_3;
    let _e857 = reach_2;
    let _e861 = confidence;
    confidence = (_e861 * (1f - smoothstep(0.75f, 1f, (_e856 / _e857))));
    let _e864 = history[0u];
    let _e867 = history[0u];
    let _e868 = (*roughness_2);
    let _e871 = confidence;
    confidence = (_e871 * (1f - smoothstep((0.7f * _e864), _e867, _e868)));
    let _e873 = r_1;
    let _e874 = (*v_6);
    let _e878 = confidence;
    confidence = (_e878 * (1f - smoothstep(0.55f, 0.9f, dot(_e873, _e874))));
    let _e880 = c_8;
    let _e881 = max(_e880, vec3<f32>(0f, 0f, 0f));
    let _e882 = confidence;
    let _e884 = settings[0u];
    return vec4<f32>(_e881.x, _e881.y, _e881.z, (_e882 * _e884));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: f32;
    var baked: vec4<f32>;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_16: vec4<f32>;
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
    var param_84: i32;
    var param_85: vec3<f32>;
    var scale: f32;
    var param_86: i32;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: f32;
    var param_91: vec2<f32>;
    var param_92: f32;
    var param_93: f32;
    var param_94: vec2<f32>;
    var param_95: vec3<f32>;
    var param_96: f32;
    var param_97: vec2<f32>;
    var param_98: f32;
    var param_99: vec2<f32>;
    var param_100: vec3<f32>;
    var param_101: f32;
    var param_102: vec2<f32>;
    var param_103: f32;
    var param_104: f32;
    var param_105: vec2<f32>;
    var param_106: vec3<f32>;
    var param_107: f32;
    var param_108: vec2<f32>;
    var param_109: f32;
    var param_110: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_111: vec2<f32>;
    var param_112: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_3: vec3<f32>;

    let _e445 = unnamed.localLights[0i][1u];
    intensity = _e445;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e446 = (*n_11);
    param_79 = _e446;
    let _e447 = (*v_7);
    param_80 = _e447;
    let _e448 = (*roughness_3);
    param_81 = _e448;
    let _e449 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_79), (&param_80), (&param_81));
    traced = _e449;
    let _e450 = screenOcclusion_u0028_();
    let _e451 = (*ao_1);
    (*ao_1) = (_e451 * _e450);
    let _e453 = (*n_11);
    param_82 = _e453;
    let _e454 = (*v_7);
    param_83 = _e454;
    let _e455 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_82), (&param_83));
    baked = _e455;
    let _e456 = intensity;
    if (_e456 < 0f) {
        let _e458 = baked;
        let _e461 = baked[3u];
        let _e464 = (*base_2);
        let _e466 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e458.xyz, vec3(_e461)) * _e464) * (1f - _e466));
        let _e470 = traced[3u];
        if (_e470 > 0f) {
            let _e472 = (*n_11);
            let _e473 = (*v_7);
            nv = clamp(dot(_e472, _e473), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e476 = (*roughness_3);
            let _e477 = c0_;
            let _e479 = c1_;
            q_16 = ((_e477 * _e476) + _e479);
            let _e482 = q_16[0u];
            let _e484 = q_16[0u];
            let _e486 = nv;
            let _e491 = q_16[0u];
            let _e494 = q_16[1u];
            a004_ = ((min((_e482 * _e484), exp2((-9.28f * _e486))) * _e491) + _e494);
            let _e496 = a004_;
            let _e498 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e496) + _e498.zw);
            let _e501 = traced;
            let _e504 = traced[3u];
            let _e506 = (*base_2);
            let _e507 = (*metallic_1);
            let _e511 = ab[0u];
            let _e514 = ab[1u];
            let _e518 = (*ao_1);
            (*reflection_1) = (((_e501.xyz * _e504) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e506, vec3(_e507)) * _e511) + vec3(_e514))) * _e518);
        }
        let _e520 = ambient;
        let _e521 = (*ao_1);
        let _e523 = (*reflection_1);
        return ((_e520 * _e521) + _e523);
    }
    let _e528 = unnamed.reflectionData[2i][1u];
    layers = max(_e528, 1f);
    let _e530 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e530));
    let _e533 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e533).x) / 6f);
    let _e541 = unnamed.bakedLight[3i][3u];
    if (_e541 > 0f) {
        let _e546 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e546;
        let _e547 = textureDimensions(environmentMapTexture, 0i);
        let _e550 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e547)) / vec2(_e550));
    }
    let _e553 = (*v_7);
    let _e555 = (*n_11);
    r_2 = reflect(-(_e553), _e555);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e560 = unnamed.reflectionData[2i][0u];
    probes = i32(_e560);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e562 = i_6;
        if (_e562 < 4i) {
            let _e564 = i_6;
            let _e565 = probes;
            let _e567 = rest;
            if ((_e564 >= _e565) || (_e567 <= 0f)) {
                break;
            }
            let _e570 = i_6;
            param_84 = _e570;
            let _e571 = world_1;
            param_85 = _e571;
            let _e572 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_84), (&param_85));
            let _e573 = rest;
            w = min(_e572, _e573);
            let _e575 = w;
            if (_e575 <= 0f) {
                continue;
            }
            let _e577 = w;
            let _e578 = i_6;
            let _e584 = unnamed.reflectionData[(5i + (2i * _e578))][3u];
            scale = (_e577 * _e584);
            let _e586 = scale;
            let _e587 = i_6;
            param_86 = _e587;
            let _e588 = world_1;
            param_87 = _e588;
            let _e589 = r_2;
            param_88 = _e589;
            let _e590 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_86), (&param_87), (&param_88));
            param_89 = _e590;
            let _e591 = pitch_3;
            param_90 = _e591;
            let _e592 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
            let _e593 = i_6;
            param_91 = _e592;
            param_92 = f32((_e593 + 1i));
            let _e596 = (*roughness_3);
            param_93 = _e596;
            let _e597 = grid_2;
            param_94 = _e597;
            let _e598 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93), (&param_94));
            let _e600 = prefiltered;
            prefiltered = (_e600 + (_e598 * _e586));
            let _e602 = scale;
            let _e603 = (*n_11);
            param_95 = _e603;
            let _e604 = pitch_3;
            param_96 = _e604;
            let _e605 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_95), (&param_96));
            let _e606 = i_6;
            param_97 = _e605;
            param_98 = f32((_e606 + 1i));
            let _e609 = grid_2;
            param_99 = _e609;
            let _e610 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_97), (&param_98), (&param_99));
            let _e612 = irradianceOverPi;
            irradianceOverPi = (_e612 + (_e610 * _e602));
            let _e614 = w;
            let _e615 = rest;
            rest = (_e615 - _e614);
            continue;
        } else {
            break;
        }
        continuing {
            let _e617 = i_6;
            i_6 = (_e617 + 1i);
        }
    }
    let _e619 = rest;
    if (_e619 > 0f) {
        let _e621 = rest;
        let _e622 = intensity;
        let _e624 = r_2;
        param_100 = _e624;
        let _e625 = pitch_3;
        param_101 = _e625;
        let _e626 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_100), (&param_101));
        param_102 = _e626;
        param_103 = 0f;
        let _e627 = (*roughness_3);
        param_104 = _e627;
        let _e628 = grid_2;
        param_105 = _e628;
        let _e629 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_102), (&param_103), (&param_104), (&param_105));
        let _e631 = prefiltered;
        prefiltered = (_e631 + (_e629 * (_e621 * _e622)));
        let _e633 = rest;
        let _e634 = intensity;
        let _e636 = (*n_11);
        param_106 = _e636;
        let _e637 = pitch_3;
        param_107 = _e637;
        let _e638 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_106), (&param_107));
        param_108 = _e638;
        param_109 = 0f;
        let _e639 = grid_2;
        param_110 = _e639;
        let _e640 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_108), (&param_109), (&param_110));
        let _e642 = irradianceOverPi;
        irradianceOverPi = (_e642 + (_e640 * (_e633 * _e634)));
    }
    let _e645 = baked[3u];
    if (_e645 > 0f) {
        let _e647 = baked;
        let _e650 = irradianceOverPi;
        dark = min(1f, (dot(_e647.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e650, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e655 = dark;
        let _e657 = baked[3u];
        let _e659 = prefiltered;
        prefiltered = (_e659 * mix(1f, _e655, _e657));
        let _e661 = irradianceOverPi;
        let _e662 = baked;
        let _e665 = baked[3u];
        irradianceOverPi = mix(_e661, _e662.xyz, vec3(_e665));
    }
    let _e668 = prefiltered;
    let _e669 = traced;
    let _e672 = traced[3u];
    prefiltered = mix(_e668, _e669.xyz, vec3(_e672));
    let _e675 = (*n_11);
    let _e676 = (*v_7);
    let _e679 = (*roughness_3);
    param_111 = vec2<f32>(clamp(dot(_e675, _e676), 0f, 1f), _e679);
    let _e681 = pitch_3;
    param_112 = _e681;
    let _e682 = innerTile_u0028_vf2_u003b_f1_u003b((&param_111), (&param_112));
    lut = _e682;
    let _e683 = lut;
    let _e685 = grid_2;
    let _e687 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e683 + vec2<f32>(0f, 7f)) / _e685), 0f);
    ab_1 = _e687.xy;
    let _e689 = (*base_2);
    let _e690 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e689, vec3(_e690));
    let _e693 = f0_;
    let _e695 = ab_1[0u];
    let _e698 = ab_1[1u];
    f_3 = ((_e693 * _e695) + vec3(_e698));
    let _e701 = (*ao_1);
    let _e702 = prefiltered;
    let _e704 = f_3;
    (*reflection_1) = ((_e702 * _e701) * _e704);
    let _e706 = (*reflection_1);
    let _e707 = (*ao_1);
    let _e708 = irradianceOverPi;
    let _e710 = (*base_2);
    let _e712 = (*metallic_1);
    let _e715 = f_3;
    return (_e706 + ((((_e708 * _e707) * _e710) * (1f - _e712)) * (vec3(1f) - _e715)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_14: i32;
    var param_115: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_12: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_1: vec2<f32>;
    var first: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_4: vec2<f32>;
    var z_2: f32;
    var a_4: f32;
    var b_2: f32;
    var c_9: f32;
    var d_8: f32;
    var phi_2881_: bool;
    var phi_2892_: bool;

    let _e406 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e406));
    let _e409 = size_5;
    tile_1 = (_e409 / vec2<f32>(6f, 4f));
    let _e411 = (*distanceToLight);
    let _e414 = tile_1[0u];
    footprint = ((2f * _e411) / _e414);
    let _e416 = (*spot);
    if _e416 {
        let _e417 = (*outerCos);
        let _e418 = (*outerCos);
        let _e423 = (*outerCos);
        let _e427 = footprint;
        footprint = (_e427 * min(1f, (sqrt(max(0f, (1f - (_e417 * _e418)))) / max(0.001f, _e423))));
    }
    let _e429 = surfaceNormal_1;
    param_113 = _e429;
    param_114 = vec3<f32>(0f, 1f, 0f);
    let _e430 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_113), (&param_114));
    normal = _e430;
    let _e431 = normal;
    let _e432 = (*l_3);
    nl = dot(_e431, _e432);
    let _e434 = nl;
    if (_e434 < 0f) {
        let _e436 = normal;
        normal = -(_e436);
    }
    let _e438 = world_1;
    let _e439 = footprint;
    let _e440 = normal;
    let _e441 = nl;
    let _e442 = nl;
    let _e448 = (*l_3);
    receiver = (_e438 + (((_e440 * sqrt(max(0f, (1f - (_e441 * _e442))))) + (_e448 * 0.125f)) * _e439));
    let _e453 = (*spot);
    if _e453 {
        local_14 = 0i;
    } else {
        let _e454 = receiver;
        let _e455 = (*position);
        param_115 = (_e454 - _e455);
        let _e457 = pointFace_u0028_vf3_u003b((&param_115));
        local_14 = _e457;
    }
    let _e458 = local_14;
    face_3 = _e458;
    let _e459 = (*slot);
    let _e461 = face_3;
    let _e465 = unnamed.localMatrices[((6i * _e459) + _e461)];
    let _e466 = receiver;
    clip_4 = (_e465 * vec4<f32>(_e466.x, _e466.y, _e466.z, 1f));
    let _e473 = clip_4[3u];
    if (_e473 <= 0f) {
        return 1f;
    }
    let _e475 = clip_4;
    let _e478 = clip_4[3u];
    p_12 = (_e475.xyz / vec3(_e478));
    let _e482 = p_12[2u];
    let _e483 = (_e482 < 0f);
    phi_2881_ = _e483;
    if !(_e483) {
        let _e486 = p_12[2u];
        phi_2881_ = (_e486 > 1f);
    }
    let _e489 = phi_2881_;
    phi_2892_ = _e489;
    if !(_e489) {
        let _e491 = p_12;
        phi_2892_ = any((abs(_e491.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e497 = phi_2892_;
    if _e497 {
        return 1f;
    }
    let _e498 = p_12;
    uv_6 = ((_e498.xy * 0.5f) + vec2(0.5f));
    let _e504 = uv_6[1u];
    uv_6[1u] = (1f - _e504);
    let _e507 = uv_6;
    let _e508 = tile_1;
    texel_1 = ((_e507 * _e508) - vec2(0.5f));
    let _e512 = texel_1;
    first = (floor(_e512) + vec2(0.5f));
    let _e516 = tile_1;
    let _e517 = face_3;
    let _e519 = (*slot);
    origin_1 = (_e516 * vec2<f32>(f32(_e517), f32(_e519)));
    let _e523 = origin_1;
    let _e524 = first;
    let _e525 = tile_1;
    let _e530 = size_5;
    lo_4 = ((_e523 + clamp(_e524, vec2<f32>(0.5f, 0.5f), (_e525 - vec2(0.5f)))) / _e530);
    let _e532 = origin_1;
    let _e533 = first;
    let _e536 = tile_1;
    let _e541 = size_5;
    hi_4 = ((_e532 + clamp((_e533 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e536 - vec2(0.5f)))) / _e541);
    let _e543 = texel_1;
    f_4 = fract(_e543);
    let _e546 = p_12[2u];
    z_2 = (_e546 - 0.0000005f);
    let _e548 = z_2;
    let _e549 = lo_4;
    let _e550 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e549, 0f);
    a_4 = step(_e548, _e550.x);
    let _e553 = z_2;
    let _e555 = hi_4[0u];
    let _e557 = lo_4[1u];
    let _e559 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e555, _e557), 0f);
    b_2 = step(_e553, _e559.x);
    let _e562 = z_2;
    let _e564 = lo_4[0u];
    let _e566 = hi_4[1u];
    let _e568 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e564, _e566), 0f);
    c_9 = step(_e562, _e568.x);
    let _e571 = z_2;
    let _e572 = hi_4;
    let _e573 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e572, 0f);
    d_8 = step(_e571, _e573.x);
    let _e576 = a_4;
    let _e577 = b_2;
    let _e579 = f_4[0u];
    let _e581 = c_9;
    let _e582 = d_8;
    let _e584 = f_4[0u];
    let _e587 = f_4[1u];
    return mix(mix(_e576, _e577, _e579), mix(_e581, _e582, _e584), _e587);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e376 = (*index_1);
    let _e378 = (*index_1);
    let _e382 = textureLoad(localLightDataTexture, vec2<i32>((_e376 & 255i), (_e378 >> u32(8i))), 0i);
    return _e382;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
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
    var local_15: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e398 = (*v_8);
    let _e399 = (*l_4);
    param_116 = (_e398 + _e399);
    let _e401 = (*n_12);
    param_117 = _e401;
    let _e402 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    h_3 = _e402;
    let _e403 = (*n_12);
    let _e404 = (*l_4);
    nl_1 = clamp(dot(_e403, _e404), 0f, 1f);
    let _e407 = (*n_12);
    let _e408 = (*v_8);
    nv_1 = clamp(dot(_e407, _e408), 0f, 1f);
    let _e411 = (*n_12);
    let _e412 = h_3;
    nh = clamp(dot(_e411, _e412), 0f, 1f);
    let _e415 = (*v_8);
    let _e416 = h_3;
    vh = clamp(dot(_e415, _e416), 0f, 1f);
    let _e419 = (*roughness_4);
    let _e420 = (*roughness_4);
    alpha = (_e419 * _e420);
    let _e422 = alpha;
    let _e423 = alpha;
    a2_ = (_e422 * _e423);
    let _e425 = nh;
    let _e426 = nh;
    let _e429 = a2_;
    let _e430 = nh;
    let _e432 = nh;
    f_5 = ((1f - (_e425 * _e426)) + ((_e429 * _e430) * _e432));
    let _e435 = a2_;
    let _e436 = f_5;
    let _e438 = f_5;
    distribution = (_e435 / ((3.1415927f * _e436) * _e438));
    let _e441 = nl_1;
    let _e442 = nv_1;
    let _e443 = nv_1;
    let _e445 = a2_;
    let _e448 = a2_;
    let _e452 = nv_1;
    let _e453 = nl_1;
    let _e454 = nl_1;
    let _e456 = a2_;
    let _e459 = a2_;
    smith = ((_e441 * sqrt((((_e442 * _e443) * (1f - _e445)) + _e448))) + (_e452 * sqrt((((_e453 * _e454) * (1f - _e456)) + _e459))));
    let _e464 = smith;
    if (_e464 > 0f) {
        let _e466 = distribution;
        let _e467 = smith;
        local_15 = (_e466 * (0.5f / _e467));
    } else {
        local_15 = 0f;
    }
    let _e470 = local_15;
    specular = _e470;
    let _e471 = vh;
    schlick = pow((1f - _e471), 5f);
    let _e474 = (*base_3);
    let _e477 = specular;
    let _e479 = schlick;
    dielectric = mix((_e474 / vec3(3.1415927f)), vec3(_e477), vec3((0.04f + (0.96f * _e479))));
    let _e484 = (*base_3);
    let _e485 = schlick;
    let _e488 = specular;
    metal = (mix(_e484, vec3<f32>(1f, 1f, 1f), vec3(_e485)) * _e488);
    let _e490 = nl_1;
    let _e492 = dielectric;
    let _e493 = metal;
    let _e494 = (*metallic_2);
    return (mix(_e492, _e493, vec3(_e494)) * (3.1415927f * _e490));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_13: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_118: vec2<f32>;
    var center_2: vec2<f32>;
    var param_119: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_16: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e391 = layer_4;
        if (_e391 < 2i) {
            let _e393 = (*xz_1);
            let _e395 = layer_4;
            let _e398 = layer_4;
            p_13 = ((_e393 * 3.1f) + vec2<f32>((f32(_e395) * 17.3f), (f32(_e398) * 7.9f)));
            let _e403 = p_13;
            cell_1 = floor(_e403);
            let _e405 = cell_1;
            let _e406 = layer_4;
            param_118 = (_e405 + vec2((f32(_e406) * 31f)));
            let _e411 = hash21_u0028_vf2_u003b((&param_118));
            seed = _e411;
            let _e412 = cell_1;
            let _e415 = seed;
            let _e416 = cell_1;
            param_119 = (_e416 + vec2(5.7f));
            let _e419 = hash21_u0028_vf2_u003b((&param_119));
            center_2 = ((_e412 + vec2(0.25f)) + (vec2<f32>(_e415, _e419) * 0.5f));
            let _e423 = (*time_2);
            let _e425 = seed;
            age = fract(((_e423 * 1.1f) + (_e425 * 7.3f)));
            let _e429 = p_13;
            let _e430 = center_2;
            d_9 = (_e429 - _e430);
            let _e432 = d_9;
            r_3 = length(_e432);
            let _e434 = r_3;
            let _e435 = age;
            ring = (_e434 - (_e435 * 0.45f));
            let _e438 = ring;
            let _e441 = ring;
            let _e443 = ring;
            let _e448 = age;
            wave = ((sin((_e438 * 42f)) * exp(((-(_e441) * _e443) * 160f))) * (1f - _e448));
            let _e451 = r_3;
            if (_e451 > 0.0001f) {
                let _e453 = d_9;
                let _e454 = r_3;
                let _e457 = wave;
                local_16 = ((_e453 / vec2(_e454)) * _e457);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e459 = local_16;
            let _e460 = slope_1;
            slope_1 = (_e460 + _e459);
            continue;
        } else {
            break;
        }
        continuing {
            let _e462 = layer_4;
            layer_4 = (_e462 + 1i);
        }
    }
    let _e464 = slope_1;
    return (_e464 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_120: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_121: vec2<f32>;
    var param_122: vec2<f32>;
    var param_123: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_17: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: f32;
    var lying: f32;
    var param_126: vec2<f32>;

    let _e401 = world_1;
    param_120 = _e401;
    let _e402 = shelterCover_u0028_vf3_u003b((&param_120));
    cover_2 = _e402;
    let _e406 = unnamed.weatherData[0i][0u];
    let _e410 = unnamed.weatherData[1i][0u];
    let _e411 = cover_2;
    wet = mix(_e406, _e410, _e411);
    let _e416 = unnamed.weatherData[0i][2u];
    let _e420 = unnamed.weatherData[1i][1u];
    let _e421 = cover_2;
    snow = mix(_e416, _e420, _e421);
    let _e426 = unnamed.weatherData[0i][1u];
    let _e427 = cover_2;
    puddles = (_e426 * (1f - _e427));
    let _e433 = unnamed.weatherData[20i][3u];
    let _e434 = cover_2;
    rings = (_e433 * (1f - _e434));
    let _e438 = (*geometric)[1u];
    up_1 = clamp(_e438, 0f, 1f);
    let _e440 = world_1;
    let _e445 = unnamed.weatherData[2i][3u];
    xz_2 = (_e440.xz / vec2(max(_e445, 0.001f)));
    let _e449 = xz_2;
    param_121 = _e449;
    let _e450 = noise2_u0028_vf2_u003b((&param_121));
    let _e452 = xz_2;
    param_122 = ((_e452 * 2.7f) + vec2(3.1f));
    let _e456 = noise2_u0028_vf2_u003b((&param_122));
    let _e459 = xz_2;
    param_123 = ((_e459 * 7.3f) + vec2(1.7f));
    let _e463 = noise2_u0028_vf2_u003b((&param_123));
    pattern = (((0.62f * _e450) + (0.26f * _e456)) + (0.12f * _e463));
    let _e466 = wet;
    if (_e466 > 0f) {
        let _e468 = wet;
        let _e469 = up_1;
        let _e473 = pattern;
        w_1 = ((_e468 * (0.45f + (0.55f * _e469))) * (0.85f + (0.3f * _e473)));
        let _e477 = w_1;
        w_1 = clamp(_e477, 0f, 1f);
        let _e479 = w_1;
        let _e481 = (*metallic_3);
        let _e485 = (*base_4);
        (*base_4) = (_e485 * (1f - ((0.5f * _e479) * (1f - _e481))));
        let _e487 = (*roughness_5);
        let _e488 = (*roughness_5);
        let _e490 = w_1;
        (*roughness_5) = mix(_e487, min(_e488, 0.12f), _e490);
    }
    let _e492 = puddles;
    let _e494 = up_1;
    if ((_e492 > 0f) && (_e494 > 0.9f)) {
        let _e497 = puddles;
        let _e500 = puddles;
        let _e503 = pattern;
        let _e506 = up_1;
        water = (smoothstep(((1f - _e497) - 0.04f), ((1f - _e500) + 0.04f), (1f - _e503)) * smoothstep(0.9f, 0.97f, _e506));
        let _e509 = water;
        let _e511 = (*metallic_3);
        let _e515 = (*base_4);
        (*base_4) = (_e515 * (1f - ((0.35f * _e509) * (1f - _e511))));
        let _e517 = (*metallic_3);
        let _e518 = water;
        (*metallic_3) = mix(_e517, 0f, _e518);
        let _e520 = (*roughness_5);
        let _e521 = water;
        (*roughness_5) = mix(_e520, 0.02f, _e521);
        let _e523 = (*ao_2);
        let _e524 = water;
        (*ao_2) = mix(_e523, 1f, _e524);
        let _e526 = rings;
        if (_e526 > 0f) {
            let _e528 = rings;
            let _e529 = world_1;
            param_124 = _e529.xz;
            let _e533 = unnamed_1.camera[3u];
            param_125 = _e533;
            let _e534 = ripples_u0028_vf2_u003b_f1_u003b((&param_124), (&param_125));
            local_17 = (_e534 * _e528);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e536 = local_17;
        slope_2 = _e536;
        let _e537 = (*n_13);
        let _e539 = slope_2[0u];
        let _e542 = slope_2[1u];
        let _e546 = water;
        (*n_13) = normalize(mix(_e537, normalize(vec3<f32>(-(_e539), 1f, -(_e542))), vec3(_e546)));
    }
    let _e550 = snow;
    if (_e550 > 0f) {
        let _e552 = up_1;
        let _e554 = snow;
        let _e557 = snow;
        let _e560 = pattern;
        let _e563 = world_1;
        param_126 = (_e563.xz * 9.1f);
        let _e566 = noise2_u0028_vf2_u003b((&param_126));
        lying = (smoothstep(0.35f, 0.8f, _e552) * smoothstep(((1f - _e554) - 0.1f), ((1f - _e557) + 0.1f), ((1f - (0.5f * _e560)) - (0.5f * _e566))));
        let _e571 = (*base_4);
        let _e572 = lying;
        (*base_4) = mix(_e571, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e572));
        let _e575 = (*metallic_3);
        let _e576 = lying;
        (*metallic_3) = mix(_e575, 0f, _e576);
        let _e578 = (*roughness_5);
        let _e579 = lying;
        (*roughness_5) = mix(_e578, 0.7f, _e579);
        let _e581 = (*ao_2);
        let _e582 = lying;
        (*ao_2) = mix(_e581, 1f, _e582);
        let _e584 = (*n_13);
        let _e585 = (*geometric);
        let _e586 = lying;
        (*n_13) = normalize(mix(_e584, _e585, vec3(_e586)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_14: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_18: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;

    let _e390 = world_1;
    let _e391 = dpdx(_e390);
    dx = _e391;
    let _e392 = world_1;
    let _e393 = dpdy(_e392);
    dy = _e393;
    let _e394 = coord_1;
    let _e395 = dpdx(_e394);
    uvX = _e395;
    let _e396 = coord_1;
    let _e397 = dpdy(_e396);
    uvY = _e397;
    let _e399 = uvX[0u];
    let _e401 = uvY[1u];
    let _e404 = uvX[1u];
    let _e406 = uvY[0u];
    det_1 = ((_e399 * _e401) - (_e404 * _e406));
    let _e409 = det_1;
    let _e410 = det_1;
    let _e412 = uvX;
    let _e413 = uvX;
    let _e416 = uvY;
    let _e417 = uvY;
    if ((_e409 * _e410) <= ((0.0000000001f * dot(_e412, _e413)) * dot(_e416, _e417))) {
        let _e421 = (*n_14);
        return _e421;
    }
    let _e422 = dx;
    let _e424 = uvY[1u];
    let _e426 = dy;
    let _e428 = uvX[1u];
    let _e431 = det_1;
    du = (((_e422 * _e424) - (_e426 * _e428)) * sign(_e431));
    let _e434 = dy;
    let _e436 = uvX[0u];
    let _e438 = dx;
    let _e440 = uvY[0u];
    let _e443 = det_1;
    dv = (((_e434 * _e436) - (_e438 * _e440)) * sign(_e443));
    let _e446 = du;
    let _e447 = (*n_14);
    let _e448 = (*n_14);
    let _e449 = du;
    tangent = (_e446 - (_e447 * dot(_e448, _e449)));
    let _e453 = tangent;
    let _e454 = tangent;
    let _e456 = du;
    let _e457 = du;
    if (dot(_e453, _e454) <= (0.0000000001f * dot(_e456, _e457))) {
        let _e461 = (*n_14);
        return _e461;
    }
    let _e462 = tangent;
    tangent = normalize(_e462);
    let _e464 = (*n_14);
    let _e465 = tangent;
    bitangent = cross(_e464, _e465);
    let _e467 = bitangent;
    let _e468 = dv;
    handedness = dot(_e467, _e468);
    let _e470 = handedness;
    let _e471 = handedness;
    let _e473 = dv;
    let _e474 = dv;
    if ((_e470 * _e471) <= (0.0000000001f * dot(_e473, _e474))) {
        let _e478 = (*n_14);
        return _e478;
    }
    let _e479 = (*sampleRGB);
    local_18 = ((_e479 * 2f) - vec3(1f));
    let _e485 = unnamed_1.emissionNormal[3u];
    let _e486 = local_18;
    let _e488 = (_e486.xy * _e485);
    local_18[0u] = _e488.x;
    local_18[1u] = _e488.y;
    let _e493 = tangent;
    let _e495 = local_18[0u];
    let _e497 = bitangent;
    let _e498 = handedness;
    let _e502 = local_18[1u];
    let _e505 = (*n_14);
    let _e507 = local_18[2u];
    param_127 = (((_e493 * _e495) + ((_e497 * sign(_e498)) * _e502)) + (_e505 * _e507));
    let _e510 = (*n_14);
    param_128 = _e510;
    let _e511 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    return _e511;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_15: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_2: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: f32;
    var param_139: f32;
    var param_140: f32;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var l_5: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec2<f32>;
    var param_153: vec3<f32>;
    var param_154: f32;
    var param_155: f32;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var first_1: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_19: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_159: i32;
    var entry: vec2<f32>;
    var local_20: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_160: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_161: i32;
    var intensity_1: vec4<f32>;
    var param_162: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_163: i32;
    var settings_1: vec4<f32>;
    var param_164: i32;
    var angle: f32;
    var param_165: i32;
    var param_166: bool;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: f32;
    var param_170: f32;
    var param_171: vec3<f32>;
    var param_172: f32;
    var param_173: f32;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: f32;
    var param_180: f32;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var param_187: vec3<f32>;
    var view_1: i32;
    var param_188: i32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: f32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var radiance: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var phi_5564_: bool;
    var phi_5630_: bool;
    var phi_5638_: bool;
    var phi_5644_: bool;

    let _e502 = unnamed_1.baseFactor;
    let _e503 = albedo_1;
    base_5 = (_e502 * _e503);
    let _e506 = unnamed_1.emissionNormal;
    emission = _e506.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e508 = surfaceNormal_1;
    param_129 = _e508;
    param_130 = vec3<f32>(0f, 1f, 0f);
    let _e509 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_129), (&param_130));
    n_15 = _e509;
    let _e510 = world_1;
    let _e511 = dpdx(_e510);
    dpdx_4 = _e511;
    let _e512 = world_1;
    let _e513 = dpdy(_e512);
    dpdy_4 = _e513;
    let _e515 = gl_FragCoord_1[2u];
    let _e516 = dpdx(_e515);
    let _e518 = gl_FragCoord_1[2u];
    let _e519 = dpdy(_e518);
    depthSlope_2 = vec2<f32>(_e516, _e519);
    let _e522 = metalRoughOcclusion[3u];
    if (_e522 > 0.5f) {
        let _e524 = mapRegion;
        tile_2 = (_e524.zw * 0.5f);
        let _e527 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e527)));
        let _e532 = mapRegion;
        let _e534 = coord_1;
        let _e535 = tile_2;
        let _e537 = edge_3;
        let _e538 = edge_3;
        let _e539 = tile_2;
        let _e540 = edge_3;
        uv_7 = (_e532.xy + clamp((_e534 * _e535), _e537, max(_e538, (_e539 - _e540))));
        let _e545 = uv_7;
        let _e546 = textureSample(atlasTexture, atlasSampler, _e545);
        colorMap = _e546;
        let _e547 = colorMap;
        param_131 = _e547.xyz;
        let _e549 = srgbToLinear_u0028_vf3_u003b((&param_131));
        let _e551 = colorMap[3u];
        let _e556 = base_5;
        base_5 = (_e556 * vec4<f32>(_e549.x, _e549.y, _e549.z, _e551));
        let _e558 = uv_7;
        let _e560 = tile_2[0u];
        let _e563 = textureSample(atlasTexture, atlasSampler, (_e558 + vec2<f32>(_e560, 0f)));
        let _e564 = n_15;
        param_132 = _e564;
        param_133 = _e563.xyz;
        let _e566 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
        n_15 = _e566;
        let _e567 = uv_7;
        let _e569 = tile_2[1u];
        let _e572 = textureSample(atlasTexture, atlasSampler, (_e567 + vec2<f32>(0f, _e569)));
        orm = _e572.xyz;
        let _e574 = uv_7;
        let _e575 = tile_2;
        let _e577 = textureSample(atlasTexture, atlasSampler, (_e574 + _e575));
        param_134 = _e577.xyz;
        let _e579 = srgbToLinear_u0028_vf3_u003b((&param_134));
        let _e580 = emission;
        emission = (_e580 * _e579);
    }
    let _e583 = metalRoughOcclusion[0u];
    let _e585 = orm[2u];
    metallic_4 = clamp((_e583 * _e585), 0f, 1f);
    let _e589 = metalRoughOcclusion[1u];
    let _e591 = orm[1u];
    roughness_6 = clamp((_e589 * _e591), 0.045f, 1f);
    let _e595 = orm[0u];
    let _e597 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e595, _e597);
    let _e602 = unnamed.weatherData[1i][3u];
    let _e603 = (_e602 > 0f);
    phi_5564_ = _e603;
    if !(_e603) {
        let _e607 = unnamed.weatherData[0i];
        let _e610 = unnamed.weatherData[0i];
        let _e615 = unnamed.weatherData[1i][0u];
        let _e620 = unnamed.weatherData[1i][1u];
        phi_5564_ = (((dot(_e607, _e610) + _e615) + _e620) > 0f);
    }
    let _e624 = phi_5564_;
    weather = _e624;
    if NO_WEATHER {
        weather = false;
    }
    let _e625 = weather;
    if _e625 {
        let _e626 = base_5;
        b_3 = _e626.xyz;
        let _e628 = surfaceNormal_1;
        param_135 = _e628;
        param_136 = vec3<f32>(0f, 1f, 0f);
        let _e629 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
        let _e630 = b_3;
        param_137 = _e630;
        let _e631 = metallic_4;
        param_138 = _e631;
        let _e632 = roughness_6;
        param_139 = _e632;
        let _e633 = ao_3;
        param_140 = _e633;
        let _e634 = n_15;
        param_141 = _e634;
        param_142 = _e629;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
        let _e635 = param_137;
        b_3 = _e635;
        let _e636 = param_138;
        metallic_4 = _e636;
        let _e637 = param_139;
        roughness_6 = _e637;
        let _e638 = param_140;
        ao_3 = _e638;
        let _e639 = param_141;
        n_15 = _e639;
        let _e640 = b_3;
        base_5[0u] = _e640.x;
        base_5[1u] = _e640.y;
        base_5[2u] = _e640.z;
    }
    let _e647 = base_5;
    shadedBase = _e647.xyz;
    let _e650 = unnamed_1.camera;
    let _e652 = world_1;
    param_143 = (_e650.xyz - _e652);
    let _e654 = n_15;
    param_144 = _e654;
    let _e655 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    v_9 = _e655;
    let _e657 = unnamed_1.sun;
    param_145 = _e657.xyz;
    param_146 = vec3<f32>(0f, 0f, 0f);
    let _e659 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    l_5 = _e659;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5630_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e663 = unnamed.cascadeView[3u];
        phi_5630_ = (_e663 < 0.5f);
    }
    let _e666 = phi_5630_;
    phi_5638_ = _e666;
    if !(_e666) {
        let _e668 = n_15;
        let _e669 = l_5;
        phi_5638_ = (dot(_e668, _e669) > 0f);
    }
    let _e673 = phi_5638_;
    phi_5644_ = _e673;
    if !(_e673) {
        let _e675 = debugView_u0028_();
        phi_5644_ = (_e675 == 9i);
    }
    let _e678 = phi_5644_;
    if _e678 {
        let _e679 = surfaceNormal_1;
        param_147 = _e679;
        let _e680 = n_15;
        param_148 = _e680;
        let _e681 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
        param_149 = _e681;
        let _e682 = dpdx_4;
        param_150 = _e682;
        let _e683 = dpdy_4;
        param_151 = _e683;
        let _e684 = depthSlope_2;
        param_152 = _e684;
        let _e685 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_149), (&param_150), (&param_151), (&param_152));
        shadow_1 = _e685;
        let _e686 = shadow_1;
        if (_e686 > 0f) {
            let _e690 = unnamed.skyLight[0i];
            let _e692 = shadedBase;
            param_153 = _e692;
            let _e693 = metallic_4;
            param_154 = _e693;
            let _e694 = roughness_6;
            param_155 = _e694;
            let _e695 = n_15;
            param_156 = _e695;
            let _e696 = v_9;
            param_157 = _e696;
            let _e697 = l_5;
            param_158 = _e697;
            let _e698 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_153), (&param_154), (&param_155), (&param_156), (&param_157), (&param_158));
            let _e700 = shadow_1;
            direct_1 = ((_e690.xyz * _e698) * _e700);
        }
    }
    first_1 = 0i;
    count_4 = 0i;
    let _e705 = unnamed.localLights[0i][0u];
    clustered = (_e705 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e707 = clustered;
    if _e707 {
        let _e710 = unnamed.localLights[1i];
        grid_3 = _e710;
        let _e713 = unnamed.localLights[2i];
        slices = _e713;
        let _e714 = screenPosition;
        let _e717 = screenPosition[2u];
        ndc_7 = (_e714.xy / vec2(_e717));
        let _e720 = ndc_7;
        let _e724 = grid_3;
        let _e728 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e720 * 0.5f) + vec2(0.5f)) * _e724.xy)), vec2<f32>(0f, 0f), (_e728.xy - vec2(1f))));
        let _e734 = world_1;
        let _e736 = unnamed_1.camera;
        range_1 = length((_e734 - _e736.xyz));
        let _e740 = range_1;
        let _e742 = slices[0u];
        if (_e740 <= _e742) {
            local_19 = 0i;
        } else {
            let _e744 = range_1;
            let _e746 = slices[0u];
            let _e750 = slices[1u];
            local_19 = i32(floor((log((_e744 / _e746)) * _e750)));
        }
        let _e754 = local_19;
        slice = _e754;
        let _e755 = slice;
        let _e757 = grid_3[2u];
        if (_e755 < i32(_e757)) {
            let _e760 = slice;
            let _e762 = grid_3[1u];
            let _e766 = tile_3[1u];
            let _e769 = grid_3[0u];
            let _e773 = tile_3[0u];
            cluster = ((((_e760 * i32(_e762)) + _e766) * i32(_e769)) + _e773);
            let _e776 = grid_3[3u];
            let _e778 = cluster;
            param_159 = (i32(_e776) + (_e778 / 2i));
            let _e781 = lightTexel_u0028_i1_u003b((&param_159));
            ranges = _e781;
            let _e782 = cluster;
            if ((_e782 & 1i) == 0i) {
                let _e785 = ranges;
                local_20 = _e785.xy;
            } else {
                let _e787 = ranges;
                local_20 = _e787.zw;
            }
            let _e789 = local_20;
            entry = _e789;
            let _e791 = entry[0u];
            first_1 = i32(_e791);
            let _e794 = entry[1u];
            count_4 = i32(_e794);
        }
    }
    k_3 = 0i;
    loop {
        let _e796 = k_3;
        let _e797 = count_4;
        if (_e796 < _e797) {
            let _e799 = first_1;
            let _e800 = k_3;
            item = (_e799 + _e800);
            let _e805 = unnamed.localLights[2i][2u];
            let _e807 = item;
            param_160 = (i32(_e805) + (_e807 / 4i));
            let _e810 = lightTexel_u0028_i1_u003b((&param_160));
            let _e811 = item;
            let _e812 = (_e811 & 3i);
            i_7 = i32(select(select(select(_e810[0i], _e810[1i], (1i == _e812)), _e810[2i], (2i == _e812)), _e810[3i], (3i == _e812)));
            let _e828 = i_7;
            offset_13 = (4i * _e828);
            let _e830 = offset_13;
            param_161 = _e830;
            let _e831 = lightTexel_u0028_i1_u003b((&param_161));
            source = _e831;
            let _e832 = offset_13;
            param_162 = (_e832 + 1i);
            let _e834 = lightTexel_u0028_i1_u003b((&param_162));
            intensity_1 = _e834;
            let _e835 = intensity_1;
            if !(any((_e835.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e840 = source;
            let _e842 = world_1;
            delta_1 = (_e840.xyz - _e842);
            let _e844 = delta_1;
            let _e845 = delta_1;
            d2_ = dot(_e844, _e845);
            let _e848 = source[3u];
            let _e850 = source[3u];
            r2_ = (_e848 * _e850);
            let _e852 = d2_;
            let _e854 = d2_;
            let _e855 = r2_;
            if ((_e852 <= 0.00000000000000000001f) || (_e854 >= _e855)) {
                continue;
            }
            let _e858 = delta_1;
            let _e859 = d2_;
            toward = (_e858 * inverseSqrt(_e859));
            let _e862 = n_15;
            let _e863 = toward;
            if (dot(_e862, _e863) <= 0f) {
                continue;
            }
            let _e866 = d2_;
            let _e867 = r2_;
            ratio = (_e866 / _e867);
            let _e869 = ratio;
            let _e870 = ratio;
            cutoff = max(0f, (1f - (_e869 * _e870)));
            let _e874 = cutoff;
            let _e875 = cutoff;
            let _e877 = d2_;
            attenuation = ((_e874 * _e875) / max(_e877, 0.0001f));
            let _e881 = intensity_1[3u];
            spot_1 = (_e881 > 0.5f);
            let _e883 = offset_13;
            param_163 = (_e883 + 2i);
            let _e885 = lightTexel_u0028_i1_u003b((&param_163));
            cone = _e885;
            let _e886 = offset_13;
            param_164 = (_e886 + 3i);
            let _e888 = lightTexel_u0028_i1_u003b((&param_164));
            settings_1 = _e888;
            let _e889 = spot_1;
            if _e889 {
                let _e890 = cone;
                let _e892 = toward;
                angle = dot(_e890.xyz, -(_e892));
                let _e895 = angle;
                let _e897 = cone[3u];
                if (_e895 <= _e897) {
                    continue;
                }
                let _e900 = settings_1[0u];
                let _e902 = cone[3u];
                if (_e900 > _e902) {
                    let _e905 = cone[3u];
                    let _e907 = settings_1[0u];
                    let _e908 = angle;
                    let _e910 = attenuation;
                    attenuation = (_e910 * smoothstep(_e905, _e907, _e908));
                }
            }
            let _e913 = settings_1[1u];
            if (_e913 > 0.5f) {
                let _e916 = settings_1[1u];
                let _e919 = d2_;
                param_165 = (i32(_e916) - 1i);
                let _e921 = spot_1;
                param_166 = _e921;
                let _e922 = source;
                param_167 = _e922.xyz;
                let _e924 = toward;
                param_168 = _e924;
                param_169 = sqrt(_e919);
                let _e926 = cone[3u];
                param_170 = _e926;
                let _e927 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_165), (&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
                let _e928 = attenuation;
                attenuation = (_e928 * _e927);
            }
            let _e930 = shadedBase;
            param_171 = _e930;
            let _e931 = metallic_4;
            param_172 = _e931;
            let _e932 = roughness_6;
            param_173 = _e932;
            let _e933 = n_15;
            param_174 = _e933;
            let _e934 = v_9;
            param_175 = _e934;
            let _e935 = toward;
            param_176 = _e935;
            let _e936 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_171), (&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
            let _e937 = intensity_1;
            let _e940 = attenuation;
            let _e943 = direct_1;
            direct_1 = (_e943 + ((_e936 * _e937.xyz) * (_e940 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e945 = k_3;
            k_3 = (_e945 + 1i);
        }
    }
    let _e947 = shadedBase;
    param_177 = _e947;
    let _e948 = metallic_4;
    param_178 = _e948;
    let _e949 = roughness_6;
    param_179 = _e949;
    let _e950 = ao_3;
    param_180 = _e950;
    let _e951 = n_15;
    param_181 = _e951;
    let _e952 = v_9;
    param_182 = _e952;
    let _e953 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_177), (&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
    let _e954 = param_183;
    reflection_2 = _e954;
    ambient_1 = _e953;
    let _e955 = shadedBase;
    param_184 = _e955;
    let _e956 = metallic_4;
    param_185 = _e956;
    let _e957 = ao_3;
    param_186 = _e957;
    let _e958 = n_15;
    param_187 = _e958;
    let _e959 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187));
    flash_1 = _e959;
    let _e960 = debugView_u0028_();
    view_1 = _e960;
    let _e961 = view_1;
    if (_e961 != 0i) {
        let _e963 = direct_1;
        let _e964 = flash_1;
        let _e968 = unnamed_1.sun[3u];
        let _e970 = ambient_1;
        let _e971 = reflection_2;
        let _e975 = unnamed_1.sun[3u];
        let _e977 = reflection_2;
        let _e980 = unnamed_1.sun[3u];
        let _e982 = view_1;
        param_188 = _e982;
        let _e983 = base_5;
        param_189 = _e983.xyz;
        let _e985 = n_15;
        param_190 = _e985;
        let _e986 = roughness_6;
        param_191 = _e986;
        param_192 = ((_e963 + _e964) * _e968);
        param_193 = ((_e970 - _e971) * _e975);
        param_194 = (_e977 * _e980);
        let _e987 = shadow_1;
        param_195 = _e987;
        let _e988 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
        return _e988;
    }
    let _e989 = flash_1;
    let _e990 = ambient_1;
    ambient_1 = (_e990 + _e989);
    let _e992 = direct_1;
    let _e993 = ambient_1;
    let _e995 = emission;
    param_196 = ((_e992 + _e993) + _e995);
    let _e997 = applyHaze_u0028_vf3_u003b((&param_196));
    let _e1000 = unnamed_1.sun[3u];
    radiance = (_e997 * _e1000);
    let _e1003 = surfaceMode[1u];
    if (_e1003 > 0.5f) {
        let _e1005 = radiance;
        let _e1008 = clamp(_e1005, vec3(0f), vec3(65504f));
        let _e1010 = base_5[3u];
        return vec4<f32>(_e1008.x, _e1008.y, _e1008.z, _e1010);
    }
    let _e1015 = radiance;
    param_197 = _e1015;
    let _e1016 = linearToSrgb_u0028_vf3_u003b((&param_197));
    let _e1018 = base_5[3u];
    return vec4<f32>(_e1016.x, _e1016.y, _e1016.z, _e1018);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_5: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_21: vec4<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var param_200: vec3<f32>;
    var param_201: vec2<f32>;
    var local_22: vec4<f32>;
    var param_202: i32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: f32;
    var base_6: vec4<f32>;
    var n_16: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: vec2<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: i32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_225: vec2<f32>;
    var mottling: f32;
    var param_226: vec2<f32>;
    var local_23: f32;
    var flashDist: f32;
    var heat: f32;
    var p_14: vec2<f32>;
    var wave_1: f32;
    var param_227: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_228: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_229: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_230: f32;
    var param_231: vec3<f32>;
    var param_232: vec2<f32>;
    var phi_6598_: bool;

    let _e447 = gl_FragCoord_1;
    let _e450 = unnamed_1.pixelToNdc;
    let _e454 = unnamed_1.pixelToNdc;
    let _e456 = ((_e447.xy * _e450.xy) + _e454.zw);
    let _e459 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e456.x, _e456.y, 1f, _e459);
    let _e464 = unnamed_1.drawMaterial;
    surfaceMode = _e464;
    let _e466 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e466;
    let _e468 = unnamed_1.drawRegion;
    mapRegion = _e468;
    let _e470 = surfaceMode[0u];
    kind = _e470;
    let _e471 = kind;
    if (_e471 == 8f) {
        let _e473 = physicalColor_u0028_();
        pixel = _e473;
        let _e474 = debugView_u0028_();
        if (_e474 == 0i) {
            let _e476 = softEdge_u0028_();
            let _e478 = pixel[3u];
            pixel[3u] = (_e478 * _e476);
        }
        return;
    }
    let _e481 = world_1;
    let _e483 = unnamed_1.camera;
    path_1 = (_e481 - _e483.xyz);
    let _e486 = path_1;
    dist_1 = max(0.001f, length(_e486));
    let _e489 = path_1;
    let _e490 = dist_1;
    ray_1 = (_e489 / vec3(_e490));
    let _e493 = ray_1;
    let _e495 = unnamed_1.sun;
    light_5 = max(0f, dot(_e493, _e495.xyz));
    let _e499 = screenPosition;
    let _e502 = screenPosition[2u];
    ndc_8 = (_e499.xy / vec2(_e502));
    let _e505 = debugView_u0028_();
    view_2 = _e505;
    let _e506 = kind;
    if (_e506 == 7f) {
        let _e508 = view_2;
        if (_e508 == 0i) {
            let _e510 = ray_1;
            param_198 = _e510;
            let _e511 = light_5;
            param_199 = _e511;
            let _e512 = sky_u0028_vf3_u003b_f1_u003b((&param_198), (&param_199));
            param_200 = _e512;
            let _e513 = ndc_8;
            param_201 = _e513;
            let _e514 = grade_u0028_vf3_u003b_vf2_u003b((&param_200), (&param_201));
            local_21 = vec4<f32>(_e514.x, _e514.y, _e514.z, 1f);
        } else {
            let _e519 = view_2;
            let _e521 = view_2;
            if ((_e519 == 5i) || (_e521 > 9i)) {
                let _e524 = view_2;
                param_202 = _e524;
                param_203 = vec3<f32>(0f, 0f, 0f);
                param_204 = vec3<f32>(0f, 0f, 0f);
                param_205 = 1f;
                param_206 = vec3<f32>(0f, 0f, 0f);
                param_207 = vec3<f32>(0f, 0f, 0f);
                param_208 = vec3<f32>(0f, 0f, 0f);
                param_209 = 1f;
                let _e525 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_202), (&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                local_22 = _e525;
            } else {
                local_22 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e526 = local_22;
            local_21 = _e526;
        }
        let _e527 = local_21;
        pixel = _e527;
        return;
    }
    let _e528 = albedo_1;
    let _e529 = coord_1;
    let _e530 = textureSample(atlasTexture, atlasSampler, _e529);
    base_6 = (_e528 * _e530);
    let _e532 = surfaceNormal_1;
    n_16 = normalize(_e532);
    let _e535 = unnamed_1.sun;
    let _e537 = ray_1;
    h_4 = normalize((_e535.xyz - _e537));
    let _e540 = base_6;
    rgb = _e540.xyz;
    let _e542 = world_1;
    let _e543 = dpdx(_e542);
    let _e544 = world_1;
    let _e545 = dpdy(_e544);
    let _e547 = gl_FragCoord_1[2u];
    let _e548 = dpdx(_e547);
    let _e550 = gl_FragCoord_1[2u];
    let _e551 = dpdy(_e550);
    let _e553 = n_16;
    param_210 = _e553;
    param_211 = _e543;
    param_212 = _e545;
    param_213 = vec2<f32>(_e548, _e551);
    let _e554 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_210), (&param_211), (&param_212), (&param_213));
    shadow_2 = _e554;
    let _e555 = n_16;
    let _e557 = unnamed_1.sun;
    daylight = max(0f, dot(_e555, _e557.xyz));
    let _e561 = view_2;
    if (_e561 != 0i) {
        let _e564 = n_16[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e564))));
        let _e569 = rgb;
        param_214 = _e569;
        let _e570 = srgbToLinear_u0028_vf3_u003b((&param_214));
        let _e571 = rgb;
        let _e573 = daylight;
        let _e575 = shadow_2;
        param_215 = clamp((((_e571 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e573) * _e575), vec3(0f), vec3(1f));
        let _e580 = srgbToLinear_u0028_vf3_u003b((&param_215));
        let _e581 = rgb;
        let _e582 = skyTerm;
        param_216 = clamp((_e581 * _e582), vec3(0f), vec3(1f));
        let _e587 = srgbToLinear_u0028_vf3_u003b((&param_216));
        let _e588 = view_2;
        param_217 = _e588;
        param_218 = _e570;
        let _e589 = n_16;
        param_219 = _e589;
        param_220 = 1f;
        param_221 = _e580;
        param_222 = _e587;
        param_223 = vec3<f32>(0f, 0f, 0f);
        let _e590 = shadow_2;
        param_224 = _e590;
        let _e591 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        pixel = _e591;
        return;
    }
    let _e594 = unnamed_1.camera[3u];
    time_3 = _e594;
    let _e595 = world_1;
    let _e598 = world_1[1u];
    plane_13 = (_e595.xz + (vec2<f32>(0.371f, 1.033f) * _e598));
    let _e601 = plane_13;
    param_225 = floor((_e601 * 24f));
    let _e604 = hash21_u0028_vf2_u003b((&param_225));
    detail = (_e604 - 0.5f);
    let _e606 = plane_13;
    param_226 = (_e606 * 2.4f);
    let _e608 = noise2_u0028_vf2_u003b((&param_226));
    mottling = (_e608 - 0.5f);
    let _e610 = detail;
    let _e613 = mottling;
    local_23 = ((1f + (0.094f * _e610)) + (0.115f * _e613));
    let _e616 = world_1;
    let _e618 = unnamed_1.drawFlash;
    flashDist = length((_e616 - _e618.xyz));
    let _e624 = unnamed_1.drawFlash[3u];
    let _e625 = flashDist;
    let _e626 = flashDist;
    heat = (_e624 / (1f + ((_e625 * _e626) * 0.11f)));
    let _e631 = kind;
    if (_e631 == 2f) {
        let _e633 = world_1;
        p_14 = _e633.xz;
        let _e635 = p_14;
        let _e637 = time_3;
        let _e639 = time_3;
        param_227 = ((_e635 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e637 * 0.55f), (_e639 * 0.87f)));
        let _e643 = noise2_u0028_vf2_u003b((&param_227));
        wave_1 = _e643;
        let _e645 = p_14[1u];
        let _e648 = p_14[0u];
        let _e651 = time_3;
        swell = sin((((_e645 * 5f) + (_e648 * 2.1f)) + (_e651 * 2.4f)));
        let _e655 = swell;
        let _e657 = wave_1;
        let _e661 = wave_1;
        let _e664 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e655) + (0.14f * (_e657 - 0.5f))), 1f, ((0.21f * (_e661 - 0.5f)) + (0.038f * _e664))));
        let _e669 = ray_1;
        let _e670 = wn;
        r_4 = reflect(_e669, _e670);
        let _e672 = wn;
        let _e673 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e672, -(_e673)), 0f, 1f)), 3f)));
        let _e681 = r_4;
        let _e683 = unnamed_1.sun;
        glint = pow(max(dot(_e681, _e683.xyz), 0f), 138f);
        let _e688 = rgb;
        let _e689 = wave_1;
        let _e694 = unnamed_1.fog;
        let _e697 = r_4[1u];
        let _e702 = fresnel;
        c_10 = mix((_e688 * (0.63f + (_e689 * 0.17f))), mix(_e694.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e697 * 1.9f), 0f, 1f))), vec3(_e702));
        let _e705 = c_10;
        let _e706 = shadow_2;
        let _e710 = glint;
        let _e712 = light_5;
        let _e717 = shadow_2;
        c_10 = ((_e705 * (0.55f + (0.45f * _e706))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e710 * 2.1f) + (0.22f * pow(_e712, 9f)))) * _e717));
    } else {
        let _e720 = kind;
        if (_e720 == 3f) {
            let _e722 = rgb;
            c_10 = ((_e722 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e725 = kind;
            if (_e725 == 5f) {
                let _e727 = rgb;
                let _e728 = shadow_2;
                let _e732 = heat;
                c_10 = ((_e727 * (0.76f + (0.24f * _e728))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e732) * 0.93f));
            } else {
                let _e736 = kind;
                if (_e736 == 6f) {
                    let _e738 = plane_13;
                    param_228 = (_e738 * vec2<f32>(3f, 29f));
                    let _e740 = noise2_u0028_vf2_u003b((&param_228));
                    let _e743 = local_23;
                    local_23 = (_e743 + (0.13f * (_e740 - 0.5f)));
                }
                let _e746 = n_16[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e746))));
                let _e752 = world_1[1u];
                let _e756 = ambient_2;
                ambient_2 = (_e756 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e752))));
                let _e758 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e758);
                let _e760 = kind;
                if (_e760 == 1f) {
                    let _e762 = light_5;
                    let _e765 = direct_2;
                    direct_2 = (_e765 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e762, 3.5f)));
                    let _e767 = ambient_2;
                    ambient_2 = (_e767 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e769 = ray_1;
                let _e771 = n_16;
                let _e775 = dist_1;
                let _e779 = ambient_2;
                ambient_2 = (_e779 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e769), _e771), 0f)) * (1f - smoothstep(1f, 8f, _e775))));
                let _e781 = rgb;
                let _e782 = ambient_2;
                let _e783 = shadow_2;
                let _e784 = direct_2;
                let _e788 = local_23;
                c_10 = ((_e781 * (_e782 + (_e784 * _e783))) * _e788);
                let _e790 = kind;
                let _e791 = (_e790 == 4f);
                phi_6598_ = _e791;
                if _e791 {
                    let _e793 = n_16[1u];
                    phi_6598_ = (_e793 > 0.8f);
                }
                let _e796 = phi_6598_;
                if _e796 {
                    let _e797 = world_1;
                    param_229 = (_e797.xz * 0.54f);
                    let _e800 = noise2_u0028_vf2_u003b((&param_229));
                    let _e801 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e800 + (_e801 * 0.16f)));
                    let _e805 = n_16;
                    let _e806 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e805, _e806)))), 3f);
                    let _e812 = wet_1;
                    let _e815 = c_10;
                    c_10 = (_e815 * (1f - (0.23f * _e812)));
                    let _e817 = wet_1;
                    let _e819 = sheen;
                    let _e821 = detail;
                    let _e825 = c_10;
                    c_10 = (_e825 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e817) * _e819) * (0.75f + (_e821 * 0.32f))));
                    let _e827 = shadow_2;
                    let _e829 = n_16;
                    let _e830 = h_4;
                    let _e832 = mottling;
                    let _e838 = wet_1;
                    let _e842 = c_10;
                    c_10 = (_e842 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e827) * pow(max((dot(_e829, _e830) + (0.022f * _e832)), 0f), 74f)) * (0.1f + (0.64f * _e838))));
                }
                let _e844 = heat;
                let _e845 = rgb;
                let _e849 = c_10;
                c_10 = (_e849 + (((_e845 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e844) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e851 = shadow_2;
                let _e853 = ray_1;
                let _e854 = n_16;
                let _e861 = light_5;
                let _e863 = c_10;
                c_10 = (_e863 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e851) * pow(max((1f - abs(dot(_e853, _e854))), 0f), 3f)) * _e861));
            }
        }
    }
    let _e867 = unnamed_1.fog[3u];
    let _e869 = dist_1;
    let _e874 = world_1[1u];
    air_1 = (1f - exp(((-(_e867) * max(0f, (_e869 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e874 * 0.05f)), 0f, 1f))))));
    let _e883 = light_5;
    param_230 = _e883;
    let _e884 = hazeColor_u0028_f1_u003b((&param_230));
    airColor_1 = _e884;
    let _e885 = c_10;
    let _e886 = airColor_1;
    let _e887 = air_1;
    c_10 = mix(_e885, _e886, vec3(_e887));
    let _e890 = light_5;
    let _e893 = light_5;
    let _e898 = air_1;
    let _e901 = c_10;
    c_10 = (_e901 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e890, 38f)) + (0.29f * pow(_e893, 7f)))) * (_e898 + 0.055f)));
    let _e903 = c_10;
    param_231 = _e903;
    let _e904 = ndc_8;
    param_232 = _e904;
    let _e905 = grade_u0028_vf3_u003b_vf2_u003b((&param_231), (&param_232));
    let _e907 = base_6[3u];
    let _e908 = softEdge_u0028_();
    pixel = vec4<f32>(_e905.x, _e905.y, _e905.z, (_e907 * _e908));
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
