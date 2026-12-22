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

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e382 = unnamed.hazeColors[1i];
    let _e384 = (*light);
    let _e387 = (*light);
    return (_e382.xyz * ((0.42f * pow(_e384, 38f)) + (0.29f * pow(_e387, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e383 = unnamed_1.sun;
    let _e386 = unnamed_1.sun;
    if (dot(_e383.xyz, _e386.xyz) > 0.00000000000000000001f) {
        let _e390 = (*light_1);
        local = (0.74f * (1f - pow(_e390, 4f)));
    } else {
        local = 0f;
    }
    let _e394 = local;
    away = _e394;
    let _e396 = unnamed_1.fog;
    let _e400 = unnamed.hazeColors[0i];
    let _e402 = away;
    return mix(_e396.xyz, _e400.xyz, vec3(_e402));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e381 = (*p);
    a = fract((_e381.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e385 = a;
    let _e386 = a;
    let _e391 = a;
    a = (_e391 + vec3(dot(_e385, (_e386.yzx + vec3(33.33f)))));
    let _e395 = a[0u];
    let _e397 = a[1u];
    let _e400 = a[2u];
    return fract(((_e395 + _e397) * _e400));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e386 = (*p_1);
    q = floor(_e386);
    let _e388 = (*p_1);
    f = fract(_e388);
    let _e390 = f;
    let _e391 = f;
    let _e393 = f;
    f = ((_e390 * _e391) * (vec2(3f) - (_e393 * 2f)));
    let _e398 = q;
    param = _e398;
    let _e399 = hash21_u0028_vf2_u003b((&param));
    let _e400 = q;
    param_1 = (_e400 + vec2<f32>(1f, 0f));
    let _e402 = hash21_u0028_vf2_u003b((&param_1));
    let _e404 = f[0u];
    let _e406 = q;
    param_2 = (_e406 + vec2<f32>(0f, 1f));
    let _e408 = hash21_u0028_vf2_u003b((&param_2));
    let _e409 = q;
    param_3 = (_e409 + vec2<f32>(1f, 1f));
    let _e411 = hash21_u0028_vf2_u003b((&param_3));
    let _e413 = f[0u];
    let _e416 = f[1u];
    return mix(mix(_e399, _e402, _e404), mix(_e408, _e411, _e413), _e416);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e380 = (*c);
    let _e386 = (*c);
    let _e389 = (*c);
    return select(pow(((_e380 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e386 / vec3(12.92f)), (_e389 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1333_: bool;
    var phi_1379_: bool;
    var phi_1511_: bool;
    var phi_1518_: bool;

    let _e412 = unnamed.cascadeSettings[2u];
    reach = _e412;
    let _e413 = reach;
    let _e415 = (NO_CONTACT_SHADOWS || (_e413 <= 0f));
    phi_1333_ = _e415;
    if !(_e415) {
        let _e417 = (*n);
        let _e418 = (*l);
        phi_1333_ = (dot(_e417, _e418) <= 0f);
    }
    let _e422 = phi_1333_;
    if _e422 {
        return 1f;
    }
    let _e423 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e423));
    let _e427 = unnamed.cameraViewProjection;
    let _e428 = (*p_2);
    origin = (_e427 * vec4<f32>(_e428.x, _e428.y, _e428.z, 1f));
    let _e435 = unnamed.cameraViewProjection;
    let _e436 = (*l);
    let _e437 = reach;
    let _e438 = (_e436 * _e437);
    delta = (_e435 * vec4<f32>(_e438.x, _e438.y, _e438.z, 0f));
    let _e444 = origin;
    let _e445 = delta;
    end = (_e444 + _e445);
    let _e448 = origin[3u];
    let _e449 = (_e448 <= 0f);
    phi_1379_ = _e449;
    if !(_e449) {
        let _e452 = end[3u];
        phi_1379_ = (_e452 <= 0f);
    }
    let _e455 = phi_1379_;
    if _e455 {
        return 1f;
    }
    let _e456 = origin;
    let _e459 = origin[3u];
    screen = (_e456.xy / vec2(_e459));
    let _e462 = end;
    let _e465 = end[3u];
    let _e468 = screen;
    let _e470 = size;
    pixels = length((((_e462.xy / vec2(_e465)) - _e468) * (_e470 * 0.5f)));
    let _e474 = pixels;
    if (_e474 <= 1f) {
        return 1f;
    }
    let _e476 = pixels;
    weight = smoothstep(1f, 4f, _e476);
    let _e478 = (*dpdx_);
    let _e479 = (*dpdy_);
    plane = cross(_e478, _e479);
    let _e481 = plane;
    let _e482 = plane;
    area = dot(_e481, _e482);
    let _e484 = area;
    if (_e484 > 0.00000000000000000001f) {
        let _e486 = plane;
        let _e487 = area;
        local_1 = (_e486 * inverseSqrt(_e487));
    } else {
        let _e490 = (*n);
        local_1 = _e490;
    }
    let _e491 = local_1;
    plane = _e491;
    let _e492 = plane;
    let _e493 = (*l);
    if (dot(_e492, _e493) < 0f) {
        let _e496 = plane;
        plane = -(_e496);
    }
    let _e498 = reach;
    let _e500 = (*dpdx_);
    let _e502 = (*dpdy_);
    clearance = max((0.01f * _e498), (0.1f * min(length(_e500), length(_e502))));
    let _e507 = origin;
    let _e509 = unnamed.cameraViewProjection;
    let _e510 = plane;
    let _e511 = reach;
    let _e513 = (_e510 * (0.02f * _e511));
    start = (_e507 + (_e509 * vec4<f32>(_e513.x, _e513.y, _e513.z, 0f)));
    k = 1i;
    loop {
        let _e520 = k;
        if (_e520 <= 8i) {
            let _e522 = k;
            t = (f32(_e522) / 8f);
            let _e525 = start;
            let _e526 = delta;
            let _e527 = t;
            clip = (_e525 + (_e526 * _e527));
            let _e531 = clip[3u];
            if (_e531 <= 0f) {
                break;
            }
            let _e533 = clip;
            let _e536 = clip[3u];
            ndc = (_e533.xyz / vec3(_e536));
            let _e539 = ndc;
            let _e543 = any((abs(_e539.xy) > vec2<f32>(1f, 1f)));
            phi_1511_ = _e543;
            if !(_e543) {
                let _e546 = ndc[2u];
                phi_1511_ = (_e546 < 0f);
            }
            let _e549 = phi_1511_;
            phi_1518_ = _e549;
            if !(_e549) {
                let _e552 = ndc[2u];
                phi_1518_ = (_e552 > 1f);
            }
            let _e555 = phi_1518_;
            if _e555 {
                break;
            }
            let _e556 = ndc;
            let _e561 = size;
            let _e563 = size;
            let _e570 = size;
            uv = ((floor(clamp((((_e556.xy * 0.5f) + vec2(0.5f)) * _e561), vec2<f32>(0f, 0f), (_e563 - vec2(1f)))) + vec2(0.5f)) / _e570);
            let _e572 = uv;
            center = ((_e572 * 2f) - vec2(1f));
            let _e577 = uv[1u];
            uv[1u] = (1f - _e577);
            let _e580 = uv;
            let _e581 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e580, 0f);
            d = _e581.x;
            let _e583 = d;
            let _e585 = ndc[2u];
            if (_e583 >= _e585) {
                continue;
            }
            let _e587 = uv;
            let _e588 = size;
            let _e590 = gl_FragCoord_1;
            offset = ((_e587 * _e588) - _e590.xy);
            let _e594 = gl_FragCoord_1[2u];
            let _e595 = (*depthSlope);
            let _e596 = offset;
            expected = (_e594 + dot(_e595, _e596));
            let _e599 = d;
            let _e600 = expected;
            let _e604 = offset[0u];
            let _e608 = offset[1u];
            if (abs((_e599 - _e600)) <= (0.0000004f * ((1f + abs(_e604)) + abs(_e608)))) {
                continue;
            }
            let _e614 = unnamed.cameraInverse;
            let _e615 = center;
            let _e616 = d;
            hit = (_e614 * vec4<f32>(_e615.x, _e615.y, _e616, 1f));
            let _e622 = hit[3u];
            let _e623 = hit;
            let _e626 = (_e623.xyz / vec3(_e622));
            hit[0u] = _e626.x;
            hit[1u] = _e626.y;
            hit[2u] = _e626.z;
            let _e633 = hit;
            let _e635 = (*p_2);
            let _e637 = plane;
            let _e639 = clearance;
            if (dot((_e633.xyz - _e635), _e637) <= _e639) {
                continue;
            }
            let _e641 = (*p_2);
            let _e642 = plane;
            let _e644 = (*l);
            let _e645 = t;
            let _e648 = reach;
            q_1 = (_e641 + (((_e642 * 0.02f) + (_e644 * _e645)) * _e648));
            let _e652 = unnamed_1.camera;
            let _e654 = q_1;
            let _e657 = unnamed_1.camera;
            let _e659 = hit;
            gap = (distance(_e652.xyz, _e654) - distance(_e657.xyz, _e659.xyz));
            let _e663 = gap;
            let _e664 = reach;
            let _e667 = gap;
            let _e668 = reach;
            if ((_e663 > (0.01f * _e664)) && (_e667 < _e668)) {
                let _e671 = k;
                let _e675 = weight;
                return mix(1f, (f32((_e671 - 1i)) / 8f), _e675);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e677 = k;
            k = (_e677 + 1i);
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

    let _e439 = (*i);
    let _e442 = unnamed.cascadeTexels[_e439];
    texel = _e442;
    let _e445 = unnamed.cascadeView[3u];
    count = _e445;
    let _e446 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e446).y);
    let _e452 = unnamed.cascadeSettings[1u];
    let _e453 = texel;
    let _e454 = size_1;
    let _e457 = size_1;
    radius = max((_e452 / (_e453 * _e454)), (1.5f / _e457));
    let _e460 = (*i);
    let _e463 = unnamed.cascadeMatrices[_e460];
    m = _e463;
    let _e464 = m;
    let _e465 = (*p_3);
    let _e466 = (*n_1);
    let _e467 = texel;
    let _e470 = (_e465 + (_e466 * (1.4f * _e467)));
    c_1 = (_e464 * vec4<f32>(_e470.x, _e470.y, _e470.z, 1f));
    let _e476 = m;
    let _e477 = (*dpdx_1);
    ex = (_e476 * vec4<f32>(_e477.x, _e477.y, _e477.z, 0f)).xyz;
    let _e484 = m;
    let _e485 = (*dpdy_1);
    ey = (_e484 * vec4<f32>(_e485.x, _e485.y, _e485.z, 0f)).xyz;
    let _e492 = ex;
    ux = (_e492.xy * 0.5f);
    let _e495 = ey;
    uy = (_e495.xy * 0.5f);
    let _e498 = c_1;
    uv_1 = ((_e498.xy * 0.5f) + vec2(0.5f));
    let _e504 = uv_1[1u];
    uv_1[1u] = (1f - _e504);
    let _e508 = ux[1u];
    ux[1u] = -(_e508);
    let _e512 = uy[1u];
    uy[1u] = -(_e512);
    let _e516 = ux[0u];
    let _e518 = uy[1u];
    let _e521 = ux[1u];
    let _e523 = uy[0u];
    det = ((_e516 * _e518) - (_e521 * _e523));
    let _e526 = det;
    if (abs(_e526) > 0.00000000000001f) {
        let _e530 = ex[2u];
        let _e532 = uy[1u];
        let _e535 = ey[2u];
        let _e537 = ux[1u];
        let _e541 = ey[2u];
        let _e543 = ux[0u];
        let _e546 = ex[2u];
        let _e548 = uy[0u];
        let _e552 = det;
        local_2 = (vec2<f32>(((_e530 * _e532) - (_e535 * _e537)), ((_e541 * _e543) - (_e546 * _e548))) / vec2(_e552));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e555 = local_2;
    slope = _e555;
    let _e556 = radius;
    let _e558 = texel;
    let _e560 = size_1;
    let _e562 = (*i);
    let _e565 = unnamed.cascadeDepths[_e562];
    limit = ((((4f * _e556) * _e558) * _e560) / _e565);
    let _e568 = c_1[2u];
    let _e569 = texel;
    let _e571 = (*i);
    let _e574 = unnamed.cascadeDepths[_e571];
    let _e577 = slope;
    let _e579 = size_1;
    let _e581 = limit;
    z = ((_e568 - ((0.6f * _e569) / _e574)) - min((length(_e577) / _e579), _e581));
    let _e584 = size_1;
    lo = vec2((0.5f / _e584));
    let _e587 = lo;
    hi = (vec2<f32>(1f, 1f) - _e587);
    v = 0f;
    let _e589 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e589);
    let _e591 = uv_1;
    let _e592 = offset_1;
    let _e594 = lo;
    let _e595 = hi;
    q_2 = clamp((_e591 + _e592), _e594, _e595);
    let _e597 = z;
    let _e598 = slope;
    let _e599 = offset_1;
    let _e601 = limit;
    let _e603 = limit;
    plane_1 = (_e597 + clamp(dot(_e598, _e599), -(_e601), _e603));
    let _e606 = plane_1;
    let _e607 = (*i);
    let _e610 = q_2[0u];
    let _e612 = count;
    let _e615 = q_2[1u];
    let _e617 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e607) + _e610) / _e612), _e615), 0f);
    let _e620 = v;
    v = (_e620 + step(_e606, _e617.x));
    let _e622 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e622);
    let _e624 = uv_1;
    let _e625 = offset_2;
    let _e627 = lo;
    let _e628 = hi;
    q_3 = clamp((_e624 + _e625), _e627, _e628);
    let _e630 = z;
    let _e631 = slope;
    let _e632 = offset_2;
    let _e634 = limit;
    let _e636 = limit;
    plane_2 = (_e630 + clamp(dot(_e631, _e632), -(_e634), _e636));
    let _e639 = plane_2;
    let _e640 = (*i);
    let _e643 = q_3[0u];
    let _e645 = count;
    let _e648 = q_3[1u];
    let _e650 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e640) + _e643) / _e645), _e648), 0f);
    let _e653 = v;
    v = (_e653 + step(_e639, _e650.x));
    let _e655 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e655);
    let _e657 = uv_1;
    let _e658 = offset_3;
    let _e660 = lo;
    let _e661 = hi;
    q_4 = clamp((_e657 + _e658), _e660, _e661);
    let _e663 = z;
    let _e664 = slope;
    let _e665 = offset_3;
    let _e667 = limit;
    let _e669 = limit;
    plane_3 = (_e663 + clamp(dot(_e664, _e665), -(_e667), _e669));
    let _e672 = plane_3;
    let _e673 = (*i);
    let _e676 = q_4[0u];
    let _e678 = count;
    let _e681 = q_4[1u];
    let _e683 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e673) + _e676) / _e678), _e681), 0f);
    let _e686 = v;
    v = (_e686 + step(_e672, _e683.x));
    let _e688 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e688);
    let _e690 = uv_1;
    let _e691 = offset_4;
    let _e693 = lo;
    let _e694 = hi;
    q_5 = clamp((_e690 + _e691), _e693, _e694);
    let _e696 = z;
    let _e697 = slope;
    let _e698 = offset_4;
    let _e700 = limit;
    let _e702 = limit;
    plane_4 = (_e696 + clamp(dot(_e697, _e698), -(_e700), _e702));
    let _e705 = plane_4;
    let _e706 = (*i);
    let _e709 = q_5[0u];
    let _e711 = count;
    let _e714 = q_5[1u];
    let _e716 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e706) + _e709) / _e711), _e714), 0f);
    let _e719 = v;
    v = (_e719 + step(_e705, _e716.x));
    let _e721 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e721);
    let _e723 = uv_1;
    let _e724 = offset_5;
    let _e726 = lo;
    let _e727 = hi;
    q_6 = clamp((_e723 + _e724), _e726, _e727);
    let _e729 = z;
    let _e730 = slope;
    let _e731 = offset_5;
    let _e733 = limit;
    let _e735 = limit;
    plane_5 = (_e729 + clamp(dot(_e730, _e731), -(_e733), _e735));
    let _e738 = plane_5;
    let _e739 = (*i);
    let _e742 = q_6[0u];
    let _e744 = count;
    let _e747 = q_6[1u];
    let _e749 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e739) + _e742) / _e744), _e747), 0f);
    let _e752 = v;
    v = (_e752 + step(_e738, _e749.x));
    let _e754 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e754);
    let _e756 = uv_1;
    let _e757 = offset_6;
    let _e759 = lo;
    let _e760 = hi;
    q_7 = clamp((_e756 + _e757), _e759, _e760);
    let _e762 = z;
    let _e763 = slope;
    let _e764 = offset_6;
    let _e766 = limit;
    let _e768 = limit;
    plane_6 = (_e762 + clamp(dot(_e763, _e764), -(_e766), _e768));
    let _e771 = plane_6;
    let _e772 = (*i);
    let _e775 = q_7[0u];
    let _e777 = count;
    let _e780 = q_7[1u];
    let _e782 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e772) + _e775) / _e777), _e780), 0f);
    let _e785 = v;
    v = (_e785 + step(_e771, _e782.x));
    let _e787 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e787);
    let _e789 = uv_1;
    let _e790 = offset_7;
    let _e792 = lo;
    let _e793 = hi;
    q_8 = clamp((_e789 + _e790), _e792, _e793);
    let _e795 = z;
    let _e796 = slope;
    let _e797 = offset_7;
    let _e799 = limit;
    let _e801 = limit;
    plane_7 = (_e795 + clamp(dot(_e796, _e797), -(_e799), _e801));
    let _e804 = plane_7;
    let _e805 = (*i);
    let _e808 = q_8[0u];
    let _e810 = count;
    let _e813 = q_8[1u];
    let _e815 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e805) + _e808) / _e810), _e813), 0f);
    let _e818 = v;
    v = (_e818 + step(_e804, _e815.x));
    let _e820 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e820);
    let _e822 = uv_1;
    let _e823 = offset_8;
    let _e825 = lo;
    let _e826 = hi;
    q_9 = clamp((_e822 + _e823), _e825, _e826);
    let _e828 = z;
    let _e829 = slope;
    let _e830 = offset_8;
    let _e832 = limit;
    let _e834 = limit;
    plane_8 = (_e828 + clamp(dot(_e829, _e830), -(_e832), _e834));
    let _e837 = plane_8;
    let _e838 = (*i);
    let _e841 = q_9[0u];
    let _e843 = count;
    let _e846 = q_9[1u];
    let _e848 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e838) + _e841) / _e843), _e846), 0f);
    let _e851 = v;
    v = (_e851 + step(_e837, _e848.x));
    let _e853 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e853);
    let _e855 = uv_1;
    let _e856 = offset_9;
    let _e858 = lo;
    let _e859 = hi;
    q_10 = clamp((_e855 + _e856), _e858, _e859);
    let _e861 = z;
    let _e862 = slope;
    let _e863 = offset_9;
    let _e865 = limit;
    let _e867 = limit;
    plane_9 = (_e861 + clamp(dot(_e862, _e863), -(_e865), _e867));
    let _e870 = plane_9;
    let _e871 = (*i);
    let _e874 = q_10[0u];
    let _e876 = count;
    let _e879 = q_10[1u];
    let _e881 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e871) + _e874) / _e876), _e879), 0f);
    let _e884 = v;
    v = (_e884 + step(_e870, _e881.x));
    let _e886 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e886);
    let _e888 = uv_1;
    let _e889 = offset_10;
    let _e891 = lo;
    let _e892 = hi;
    q_11 = clamp((_e888 + _e889), _e891, _e892);
    let _e894 = z;
    let _e895 = slope;
    let _e896 = offset_10;
    let _e898 = limit;
    let _e900 = limit;
    plane_10 = (_e894 + clamp(dot(_e895, _e896), -(_e898), _e900));
    let _e903 = plane_10;
    let _e904 = (*i);
    let _e907 = q_11[0u];
    let _e909 = count;
    let _e912 = q_11[1u];
    let _e914 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e904) + _e907) / _e909), _e912), 0f);
    let _e917 = v;
    v = (_e917 + step(_e903, _e914.x));
    let _e919 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e919);
    let _e921 = uv_1;
    let _e922 = offset_11;
    let _e924 = lo;
    let _e925 = hi;
    q_12 = clamp((_e921 + _e922), _e924, _e925);
    let _e927 = z;
    let _e928 = slope;
    let _e929 = offset_11;
    let _e931 = limit;
    let _e933 = limit;
    plane_11 = (_e927 + clamp(dot(_e928, _e929), -(_e931), _e933));
    let _e936 = plane_11;
    let _e937 = (*i);
    let _e940 = q_12[0u];
    let _e942 = count;
    let _e945 = q_12[1u];
    let _e947 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e937) + _e940) / _e942), _e945), 0f);
    let _e950 = v;
    v = (_e950 + step(_e936, _e947.x));
    let _e952 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e952);
    let _e954 = uv_1;
    let _e955 = offset_12;
    let _e957 = lo;
    let _e958 = hi;
    q_13 = clamp((_e954 + _e955), _e957, _e958);
    let _e960 = z;
    let _e961 = slope;
    let _e962 = offset_12;
    let _e964 = limit;
    let _e966 = limit;
    plane_12 = (_e960 + clamp(dot(_e961, _e962), -(_e964), _e966));
    let _e969 = plane_12;
    let _e970 = (*i);
    let _e973 = q_13[0u];
    let _e975 = count;
    let _e978 = q_13[1u];
    let _e980 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e970) + _e973) / _e975), _e978), 0f);
    let _e983 = v;
    v = (_e983 + step(_e969, _e980.x));
    let _e985 = v;
    return (_e985 / 12f);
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

    let _e403 = (*p_4);
    let _e405 = unnamed_1.camera;
    let _e409 = unnamed.cascadeView;
    depth = dot((_e403 - _e405.xyz), _e409.xyz);
    let _e414 = unnamed.cascadeView[3u];
    count_1 = i32(_e414);
    let _e418 = unnamed.cascadeSettings[3u];
    previous = _e418;
    i_1 = 0i;
    loop {
        let _e419 = i_1;
        if (_e419 < 4i) {
            let _e421 = i_1;
            let _e422 = count_1;
            if (_e421 >= _e422) {
                break;
            }
            let _e424 = i_1;
            let _e427 = unnamed.cascadeSplits[_e424];
            split = _e427;
            let _e428 = depth;
            let _e429 = split;
            if (_e428 <= _e429) {
                let _e431 = i_1;
                param_4 = _e431;
                let _e432 = (*p_4);
                param_5 = _e432;
                let _e433 = (*n_2);
                param_6 = _e433;
                let _e434 = (*dpdx_2);
                param_7 = _e434;
                let _e435 = (*dpdy_2);
                param_8 = _e435;
                let _e436 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e436;
                let _e437 = split;
                let _e438 = previous;
                let _e442 = unnamed.cascadeSettings[0u];
                band = ((_e437 - _e438) * _e442);
                let _e444 = band;
                if (_e444 > 0f) {
                    let _e446 = split;
                    let _e447 = band;
                    let _e449 = split;
                    let _e450 = depth;
                    local_3 = smoothstep((_e446 - _e447), _e449, _e450);
                } else {
                    local_3 = 0f;
                }
                let _e452 = local_3;
                f_1 = _e452;
                let _e453 = f_1;
                if (_e453 > 0f) {
                    let _e455 = v_1;
                    let _e456 = i_1;
                    let _e458 = count_1;
                    if ((_e456 + 1i) < _e458) {
                        let _e460 = i_1;
                        param_9 = (_e460 + 1i);
                        let _e462 = (*p_4);
                        param_10 = _e462;
                        let _e463 = (*n_2);
                        param_11 = _e463;
                        let _e464 = (*dpdx_2);
                        param_12 = _e464;
                        let _e465 = (*dpdy_2);
                        param_13 = _e465;
                        let _e466 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e466;
                    } else {
                        local_4 = 1f;
                    }
                    let _e467 = local_4;
                    let _e468 = f_1;
                    v_1 = mix(_e455, _e467, _e468);
                }
                let _e470 = v_1;
                return _e470;
            }
            let _e471 = split;
            previous = _e471;
            continue;
        } else {
            break;
        }
        continuing {
            let _e472 = i_1;
            i_1 = (_e472 + 1i);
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
    var phi_380_: bool;
    var phi_387_: bool;

    let _e387 = (*p_5);
    let _e389 = (*p_5);
    edge = min(_e387.xy, (vec2(1f) - _e389.xy));
    let _e395 = edge[0u];
    let _e397 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e395, _e397));
    let _e400 = fade;
    let _e401 = (_e400 == 0f);
    phi_380_ = _e401;
    if !(_e401) {
        let _e404 = (*p_5)[2u];
        phi_380_ = (_e404 < 0f);
    }
    let _e407 = phi_380_;
    phi_387_ = _e407;
    if !(_e407) {
        let _e410 = (*p_5)[2u];
        phi_387_ = (_e410 > 1f);
    }
    let _e413 = phi_387_;
    if _e413 {
        return 1f;
    }
    let _e414 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e414)));
    let _e420 = (*p_5)[2u];
    z_1 = (_e420 - 0.00024f);
    let _e422 = z_1;
    let _e423 = (*p_5);
    let _e425 = textureSample(shadowMapTexture, shadowMapSampler, _e423.xy);
    v_2 = step(_e422, _e425.x);
    let _e428 = d_1;
    a_1 = (_e428 * vec2<f32>(0.53f, 1.23f));
    let _e430 = d_1;
    b = (_e430 * vec2<f32>(1.23f, -0.53f));
    let _e432 = z_1;
    let _e433 = (*p_5);
    let _e435 = a_1;
    let _e437 = textureSample(shadowMapTexture, shadowMapSampler, (_e433.xy + _e435));
    let _e440 = z_1;
    let _e441 = (*p_5);
    let _e443 = a_1;
    let _e445 = textureSample(shadowMapTexture, shadowMapSampler, (_e441.xy - _e443));
    let _e449 = v_2;
    v_2 = (_e449 + (step(_e432, _e437.x) + step(_e440, _e445.x)));
    let _e451 = z_1;
    let _e452 = (*p_5);
    let _e454 = b;
    let _e456 = textureSample(shadowMapTexture, shadowMapSampler, (_e452.xy + _e454));
    let _e459 = z_1;
    let _e460 = (*p_5);
    let _e462 = b;
    let _e464 = textureSample(shadowMapTexture, shadowMapSampler, (_e460.xy - _e462));
    let _e468 = v_2;
    v_2 = (_e468 + (step(_e451, _e456.x) + step(_e459, _e464.x)));
    let _e470 = v_2;
    let _e472 = fade;
    return mix(1f, (_e470 * 0.2f), _e472);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e388 = (*xz);
    let _e389 = (*motion);
    let _e391 = (*time);
    let _e395 = (*motion)[2u];
    p_6 = ((_e388 - (_e389.xy * _e391)) / vec2(_e395));
    let _e398 = p_6;
    param_14 = _e398;
    let _e399 = noise2_u0028_vf2_u003b((&param_14));
    let _e401 = p_6;
    param_15 = ((_e401 * 2.03f) + vec2(7.1f));
    let _e405 = noise2_u0028_vf2_u003b((&param_15));
    let _e408 = p_6;
    param_16 = ((_e408 * 4.11f) + vec2(2.3f));
    let _e412 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e399) + (0.3f * _e405)) + (0.2f * _e412));
    let _e416 = (*layer)[2u];
    let _e420 = (*layer)[2u];
    let _e423 = n_3;
    return smoothstep(((1f - _e416) - 0.12f), ((1f - _e420) + 0.12f), _e423);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1821_: bool;
    var phi_1828_: bool;
    var phi_1835_: bool;

    phi_1821_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e392 = (*layer_1)[1u];
        phi_1821_ = (_e392 <= 0f);
    }
    let _e395 = phi_1821_;
    phi_1828_ = _e395;
    if !(_e395) {
        let _e398 = (*motion_1)[3u];
        phi_1828_ = (_e398 <= 0f);
    }
    let _e401 = phi_1828_;
    phi_1835_ = _e401;
    if !(_e401) {
        let _e404 = (*l_1)[1u];
        phi_1835_ = (_e404 <= 0.01f);
    }
    let _e407 = phi_1835_;
    if _e407 {
        return 1f;
    }
    let _e409 = (*layer_1)[0u];
    let _e411 = (*layer_1)[1u];
    let _e415 = (*p_7)[1u];
    let _e418 = (*l_1)[1u];
    t_1 = (((_e409 + (0.5f * _e411)) - _e415) / _e418);
    let _e420 = t_1;
    if (_e420 <= 0f) {
        return 1f;
    }
    let _e422 = (*p_7);
    let _e424 = (*l_1);
    let _e426 = t_1;
    param_17 = (_e422.xz + (_e424.xz * _e426));
    let _e429 = (*time_1);
    param_18 = _e429;
    let _e430 = (*layer_1);
    param_19 = _e430;
    let _e431 = (*motion_1);
    param_20 = _e431;
    let _e432 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e434 = (*layer_1)[3u];
    let _e437 = (*layer_1)[1u];
    let _e441 = (*l_1)[1u];
    depth_1 = ((((_e432 * _e434) * _e437) * 0.6f) / _e441);
    let _e443 = depth_1;
    let _e447 = (*motion_1)[3u];
    return mix(1f, exp(-(_e443)), _e447);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e383 = (*v_3);
    let _e384 = (*v_3);
    length2_ = dot(_e383, _e384);
    let _e386 = length2_;
    if (_e386 > 0.00000000000000000001f) {
        let _e388 = (*v_3);
        let _e389 = length2_;
        local_5 = (_e388 * inverseSqrt(_e389));
    } else {
        let _e392 = (*fallback);
        local_5 = _e392;
    }
    let _e393 = local_5;
    return _e393;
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
    var phi_1941_: bool;

    let _e407 = unnamed_1.sun;
    param_21 = _e407.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e409;
    let _e410 = world_1;
    param_23 = _e410;
    let _e411 = l_2;
    param_24 = _e411;
    let _e414 = unnamed_1.camera[3u];
    param_25 = _e414;
    let _e416 = unnamed.cloudLayer;
    param_26 = _e416;
    let _e418 = unnamed.cloudMotion;
    param_27 = _e418;
    let _e419 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e419;
    phi_1941_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e423 = unnamed.cascadeView[3u];
        phi_1941_ = (_e423 < 0.5f);
    }
    let _e426 = phi_1941_;
    if _e426 {
        let _e428 = unnamed_1.drawLightProjection;
        let _e429 = world_1;
        let _e430 = surfaceNormal_1;
        let _e432 = (_e429 + (_e430 * 0.022f));
        shadowCoord = (_e428 * vec4<f32>(_e432.x, _e432.y, _e432.z, 1f)).xyz;
        let _e439 = shadowCoord;
        let _e443 = ((_e439.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e443.x;
        shadowCoord[1u] = _e443.y;
        let _e448 = shadowCoord;
        param_28 = _e448;
        let _e449 = visibility_u0028_vf3_u003b((&param_28));
        let _e450 = clouds;
        return (_e449 * _e450);
    }
    let _e452 = (*n_4);
    let _e453 = l_2;
    if (dot(_e452, _e453) < 0f) {
        let _e456 = (*n_4);
        local_6 = -(_e456);
    } else {
        let _e458 = (*n_4);
        local_6 = _e458;
    }
    let _e459 = local_6;
    b_1 = _e459;
    let _e460 = world_1;
    param_29 = _e460;
    let _e461 = b_1;
    param_30 = _e461;
    let _e462 = (*dpdx_3);
    param_31 = _e462;
    let _e463 = (*dpdy_3);
    param_32 = _e463;
    let _e464 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32));
    let _e465 = world_1;
    param_33 = _e465;
    let _e466 = b_1;
    param_34 = _e466;
    let _e467 = l_2;
    param_35 = _e467;
    let _e468 = (*dpdx_3);
    param_36 = _e468;
    let _e469 = (*dpdy_3);
    param_37 = _e469;
    let _e470 = (*depthSlope_1);
    param_38 = _e470;
    let _e471 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_33), (&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
    let _e473 = clouds;
    return ((_e464 * _e471) * _e473);
}

fn debugDraw_u0028_() -> i32 {
    let _e380 = surfaceMode[2u];
    return i32(_e380);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e380 = (*c_2);
    (*c_2) = clamp(_e380, vec3(0f), vec3(1f));
    let _e384 = (*c_2);
    let _e389 = (*c_2);
    let _e391 = (*c_2);
    return select(((pow(_e384, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e389 * 12.92f), (_e391 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_39: vec3<f32>;
    var id: u32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e393 = (*view);
    if (_e393 == 1i) {
        let _e395 = (*base);
        param_39 = _e395;
        let _e396 = linearToSrgb_u0028_vf3_u003b((&param_39));
        c_3 = _e396;
    } else {
        let _e397 = (*view);
        if (_e397 == 2i) {
            let _e399 = (*n_5);
            c_3 = clamp(((_e399 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e406 = (*view);
            if (_e406 == 3i) {
                let _e408 = (*roughness);
                c_3 = vec3(_e408);
            } else {
                let _e410 = (*view);
                if (_e410 == 4i) {
                    let _e412 = world_1;
                    let _e414 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e412, _e414.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e423 = (*view);
                    if (_e423 == 5i) {
                        let _e425 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e425 + 1i)) * 10368889u) & 16777215u);
                        let _e430 = id;
                        let _e434 = id;
                        let _e439 = id;
                        c_3 = (vec3<f32>(f32((_e430 >> u32(16i))), f32(((_e434 >> u32(8i)) & 255u)), f32((_e439 & 255u))) / vec3(255f));
                    } else {
                        let _e445 = (*view);
                        if (_e445 == 6i) {
                            let _e447 = (*direct);
                            param_40 = _e447;
                            let _e448 = linearToSrgb_u0028_vf3_u003b((&param_40));
                            c_3 = _e448;
                        } else {
                            let _e449 = (*view);
                            if (_e449 == 7i) {
                                let _e451 = (*indirect);
                                param_41 = _e451;
                                let _e452 = linearToSrgb_u0028_vf3_u003b((&param_41));
                                c_3 = _e452;
                            } else {
                                let _e453 = (*view);
                                if (_e453 == 8i) {
                                    let _e455 = (*reflection);
                                    param_42 = _e455;
                                    let _e456 = linearToSrgb_u0028_vf3_u003b((&param_42));
                                    c_3 = _e456;
                                } else {
                                    let _e457 = (*view);
                                    if (_e457 == 9i) {
                                        let _e459 = (*shadow);
                                        c_3 = vec3(_e459);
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
    let _e461 = c_3;
    return vec4<f32>(_e461.x, _e461.y, _e461.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e384 = unnamed_1.sun[3u];
    let _e385 = (*c_4);
    (*c_4) = (_e385 * _e384);
    let _e387 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e387 - vec3(0.68f)));
    let _e391 = (*c_4);
    let _e393 = toe;
    let _e395 = toe;
    (*c_4) = (min(_e391, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e393 * 0.34f) / (_e395 + vec3(0.34f))));
    let _e400 = (*c_4);
    (*c_4) = (((_e400 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e406 = (*c_4);
    let _e409 = (*c_4);
    (*c_4) = mix(vec3(dot(_e406, vec3<f32>(0.24f, 0.67f, 0.09f))), _e409, vec3(1.11f));
    let _e413 = (*c_4)[2u];
    let _e417 = (*c_4);
    (*c_4) = (_e417 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e413))));
    let _e419 = (*c_4);
    let _e420 = (*ndc_1);
    let _e421 = (*ndc_1);
    return (_e419 * (1f - (0.105f * dot(_e420, _e421))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_2: ptr<function, f32>) -> vec3<f32> {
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

    let _e392 = (*dir)[1u];
    up = max(_e392, 0f);
    let _e395 = unnamed_1.fog;
    let _e397 = up;
    c_5 = mix(_e395.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e397)));
    let _e401 = c_5;
    let _e402 = up;
    c_5 = mix(_e401, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e402)));
    let _e406 = (*light_2);
    halo = pow(_e406, 9f);
    let _e408 = halo;
    let _e410 = c_5;
    c_5 = (_e410 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e408));
    let _e412 = (*dir);
    let _e414 = up;
    let _e420 = unnamed_1.camera[3u];
    st = ((_e412.xz * (1.65f / (_e414 + 0.085f))) + vec2<f32>((_e420 * 0.009f), 0f));
    let _e424 = st;
    param_43 = _e424;
    let _e425 = noise2_u0028_vf2_u003b((&param_43));
    let _e427 = st;
    param_44 = (_e427 * 2.15f);
    let _e429 = noise2_u0028_vf2_u003b((&param_44));
    let _e432 = st;
    param_45 = (_e432 * 5.2f);
    let _e434 = noise2_u0028_vf2_u003b((&param_45));
    cloud = (((0.55f * _e425) + (0.29f * _e429)) + (0.16f * _e434));
    let _e437 = cloud;
    let _e439 = up;
    cover = (smoothstep(0.48f, 0.72f, _e437) * smoothstep(0.015f, 0.19f, _e439));
    let _e442 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e442)));
    let _e446 = c_5;
    let _e447 = cloudTint;
    let _e448 = halo;
    let _e451 = cover;
    c_5 = mix(_e446, (_e447 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e448)), vec3((_e451 * 0.85f)));
    let _e455 = (*light_2);
    let _e458 = (*light_2);
    let _e463 = c_5;
    c_5 = (_e463 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e455, 74f) * 0.55f) + (0.62f * pow(_e458, 580f)))));
    let _e465 = c_5;
    let _e466 = (*light_2);
    return (_e465 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e466)));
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

    let _e388 = screenPosition[3u];
    reach_1 = _e388;
    let _e389 = reach_1;
    if (_e389 <= 0f) {
        return 1f;
    }
    let _e391 = screenPosition;
    let _e394 = screenPosition[2u];
    ndc_2 = (_e391.xy / vec2(_e394));
    let _e397 = ndc_2;
    uv_2 = ((_e397 * 0.5f) + vec2(0.5f));
    let _e402 = uv_2[1u];
    uv_2[1u] = (1f - _e402);
    let _e405 = uv_2;
    let _e406 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e405, 0f);
    d_2 = _e406.x;
    let _e408 = d_2;
    if (_e408 >= 0.9999998f) {
        return 1f;
    }
    let _e411 = unnamed.cameraInverse;
    let _e412 = ndc_2;
    let _e413 = d_2;
    hit_1 = (_e411 * vec4<f32>(_e412.x, _e412.y, _e413, 1f));
    let _e419 = hit_1[3u];
    let _e420 = hit_1;
    let _e423 = (_e420.xyz / vec3(_e419));
    hit_1[0u] = _e423.x;
    hit_1[1u] = _e423.y;
    hit_1[2u] = _e423.z;
    let _e430 = hit_1;
    let _e432 = world_1;
    behind = (_e430.xyz - _e432);
    let _e434 = behind;
    let _e435 = world_1;
    let _e437 = unnamed_1.camera;
    if (dot(_e434, (_e435 - _e437.xyz)) > 0f) {
        let _e442 = behind;
        local_7 = length(_e442);
    } else {
        local_7 = 0f;
    }
    let _e444 = local_7;
    gap_1 = _e444;
    let _e445 = reach_1;
    let _e446 = gap_1;
    return smoothstep(0f, _e445, _e446);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e380 = surfaceMode[3u];
    return i32(_e380);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_3: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_46: f32;
    var param_47: f32;
    var param_48: vec3<f32>;

    let _e390 = unnamed_1.fog[3u];
    if (_e390 <= 0f) {
        let _e392 = (*c_6);
        return _e392;
    }
    let _e393 = world_1;
    let _e395 = unnamed_1.camera;
    path = (_e393 - _e395.xyz);
    let _e398 = path;
    dist = length(_e398);
    let _e400 = path;
    let _e401 = dist;
    let _e406 = unnamed_1.sun;
    light_3 = max(0f, dot((_e400 / vec3(max(_e401, 0.001f))), _e406.xyz));
    let _e412 = unnamed_1.fog[3u];
    let _e414 = dist;
    let _e419 = world_1[1u];
    air = (1f - exp(((-(_e412) * max(0f, (_e414 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e419 * 0.05f)), 0f, 1f))))));
    let _e428 = light_3;
    param_46 = _e428;
    let _e429 = hazeColor_u0028_f1_u003b((&param_46));
    let _e430 = light_3;
    param_47 = _e430;
    let _e431 = hazeGlow_u0028_f1_u003b((&param_47));
    airColor = (_e429 + _e431);
    let _e433 = (*c_6);
    let _e434 = airColor;
    param_48 = _e434;
    let _e435 = srgbToLinear_u0028_vf3_u003b((&param_48));
    let _e436 = air;
    return mix(_e433, _e435, vec3(_e436));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e385 = unnamed.rainMap[2i][1u];
    side = i32(_e385);
    let _e387 = side;
    let _e389 = (*at);
    (*at) = (_e389 & vec2((_e387 - 1i)));
    let _e392 = (*layer_2);
    let _e393 = side;
    let _e399 = (*at)[0u];
    let _e404 = (*at)[1u];
    let _e406 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e392 * (_e393 >> u32(2i)))) + (_e399 >> u32(2i))), _e404), 0i);
    let _e408 = (*at)[0u];
    let _e409 = (_e408 & 3i);
    return select(select(select(_e406[0i], _e406[1i], (1i == _e409)), _e406[2i], (2i == _e409)), _e406[3i], (3i == _e409));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_8: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel_1: vec2<i32>;
    var f_2: vec2<f32>;
    var above: vec4<f32>;
    var param_49: vec2<i32>;
    var param_50: i32;
    var param_51: vec2<i32>;
    var param_52: i32;
    var param_53: vec2<i32>;
    var param_54: i32;
    var param_55: vec2<i32>;
    var param_56: i32;
    var covered: vec4<f32>;
    var phi_2225_: bool;

    let _e400 = (*layer_3);
    if (_e400 == 0i) {
        let _e405 = unnamed.rainMap[2i][2u];
        local_8 = _e405;
    } else {
        let _e409 = unnamed.rainMap[2i][3u];
        local_8 = _e409;
    }
    let _e410 = local_8;
    if (_e410 < 0.5f) {
        return 0f;
    }
    let _e412 = (*layer_3);
    let _e415 = unnamed.rainMap[_e412];
    window = _e415;
    let _e416 = (*p_8);
    let _e418 = window;
    let _e421 = (*p_8)[1u];
    let _e427 = unnamed.rainMap[2i][0u];
    let _e430 = (*n_6);
    at_1 = ((((_e416.xz + (_e418.zw * _e421)) / vec2(_e427)) + (_e430.xz * 1.5f)) - vec2(0.5f));
    let _e437 = (*p_8)[1u];
    let _e441 = unnamed.rainMap[2i][0u];
    let _e444 = (*n_6)[1u];
    height = (_e437 + ((1.5f * _e441) * _e444));
    let _e447 = at_1;
    first = floor(_e447);
    let _e449 = first;
    let _e450 = window;
    inside = (_e449 - _e450.xy);
    let _e453 = inside;
    let _e455 = any((_e453 < vec2<f32>(0f, 0f)));
    phi_2225_ = _e455;
    if !(_e455) {
        let _e457 = inside;
        let _e461 = unnamed.rainMap[2i][1u];
        phi_2225_ = any((_e457 >= vec2((_e461 - 1f))));
    }
    let _e467 = phi_2225_;
    if _e467 {
        return 0f;
    }
    let _e468 = first;
    texel_1 = vec2<i32>(_e468);
    let _e470 = at_1;
    let _e471 = first;
    f_2 = (_e470 - _e471);
    let _e473 = texel_1;
    param_49 = _e473;
    let _e474 = (*layer_3);
    param_50 = _e474;
    let _e475 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_49), (&param_50));
    let _e476 = texel_1;
    param_51 = (_e476 + vec2<i32>(1i, 0i));
    let _e478 = (*layer_3);
    param_52 = _e478;
    let _e479 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_51), (&param_52));
    let _e480 = texel_1;
    param_53 = (_e480 + vec2<i32>(0i, 1i));
    let _e482 = (*layer_3);
    param_54 = _e482;
    let _e483 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_53), (&param_54));
    let _e484 = texel_1;
    param_55 = (_e484 + vec2<i32>(1i, 1i));
    let _e486 = (*layer_3);
    param_56 = _e486;
    let _e487 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_55), (&param_56));
    above = vec4<f32>(_e475, _e479, _e483, _e487);
    let _e489 = above;
    let _e490 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e489 > vec4(_e490)));
    let _e495 = covered[0u];
    let _e497 = covered[1u];
    let _e499 = f_2[0u];
    let _e502 = covered[2u];
    let _e504 = covered[3u];
    let _e506 = f_2[0u];
    let _e509 = f_2[1u];
    return mix(mix(_e495, _e497, _e499), mix(_e502, _e504, _e506), _e509);
}

fn shelterCover_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_14: vec2<f32>;
    var inside_1: f32;
    var edge_1: f32;

    let _e393 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e393);
    let _e397 = unnamed.weatherData[2i];
    let _e402 = unnamed.weatherData[3i][3u];
    slant = (_e397.xy / vec2(max(_e402, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e406 = i_2;
        if (_e406 < 8i) {
            let _e408 = i_2;
            let _e409 = count_2;
            if (_e408 >= _e409) {
                break;
            }
            let _e411 = i_2;
            let _e416 = unnamed.weatherData[(4i + (2i * _e411))];
            lo_1 = _e416.xyz;
            let _e418 = i_2;
            let _e423 = unnamed.weatherData[(5i + (2i * _e418))];
            hi_1 = _e423.xyz;
            let _e426 = lo_1[1u];
            let _e428 = (*p_9)[1u];
            h = (_e426 - _e428);
            let _e430 = h;
            if (_e430 < 0f) {
                continue;
            }
            let _e432 = (*p_9);
            let _e434 = slant;
            let _e435 = h;
            q_14 = (_e432.xz - (_e434 * _e435));
            let _e439 = q_14[0u];
            let _e441 = lo_1[0u];
            let _e444 = hi_1[0u];
            let _e446 = q_14[0u];
            let _e450 = q_14[1u];
            let _e452 = lo_1[2u];
            let _e455 = hi_1[2u];
            let _e457 = q_14[1u];
            inside_1 = min(min((_e439 - _e441), (_e444 - _e446)), min((_e450 - _e452), (_e455 - _e457)));
            let _e461 = h;
            edge_1 = (0.08f + (0.03f * _e461));
            let _e464 = cover_1;
            let _e465 = edge_1;
            let _e467 = edge_1;
            let _e468 = inside_1;
            cover_1 = max(_e464, smoothstep(-(_e465), _e467, _e468));
            continue;
        } else {
            break;
        }
        continuing {
            let _e471 = i_2;
            i_2 = (_e471 + 1i);
        }
    }
    let _e473 = cover_1;
    return _e473;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: i32;
    var open: f32;

    let _e395 = unnamed.weatherData[1i][2u];
    flash = _e395;
    let _e396 = flash;
    if (NO_WEATHER || (_e396 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e399 = world_1;
    param_57 = _e399;
    let _e400 = shelterCover_u0028_vf3_u003b((&param_57));
    let _e401 = surfaceNormal_1;
    param_58 = _e401;
    param_59 = vec3<f32>(0f, 1f, 0f);
    let _e402 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_58), (&param_59));
    let _e403 = world_1;
    param_60 = _e403;
    param_61 = _e402;
    param_62 = 0i;
    let _e404 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
    cover_2 = max(_e400, _e404);
    let _e406 = cover_2;
    open = (1f - (0.75f * _e406));
    let _e409 = flash;
    let _e410 = open;
    let _e414 = unnamed.weatherData[3i];
    let _e417 = (*base_1);
    let _e419 = (*metallic);
    let _e422 = (*ao);
    let _e425 = (*n_7)[1u];
    return (((((_e414.xyz * (_e409 * _e410)) * _e417) * (1f - _e419)) * _e422) * (0.35f + (0.65f * max(_e425, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e381 = (*uv_3);
    let _e382 = (*pitch);
    let _e387 = (*pitch);
    return ((vec2(1f) + (_e381 * (_e382 - 2f))) / vec2(_e387));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2951_: bool;

    let _e381 = (*ray);
    a_2 = abs(_e381);
    let _e384 = a_2[0u];
    let _e386 = a_2[1u];
    let _e387 = (_e384 >= _e386);
    phi_2951_ = _e387;
    if _e387 {
        let _e389 = a_2[0u];
        let _e391 = a_2[2u];
        phi_2951_ = (_e389 >= _e391);
    }
    let _e394 = phi_2951_;
    if _e394 {
        let _e396 = (*ray)[0u];
        return select(1i, 0i, (_e396 >= 0f));
    }
    let _e400 = a_2[1u];
    let _e402 = a_2[2u];
    if (_e400 >= _e402) {
        let _e405 = (*ray)[1u];
        return select(3i, 2i, (_e405 >= 0f));
    }
    let _e409 = (*ray)[2u];
    return select(5i, 4i, (_e409 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_63: vec3<f32>;
    var st_1: vec2<f32>;
    var local_9: f32;
    var local_10: f32;
    var local_11: f32;
    var param_64: vec2<f32>;
    var param_65: f32;

    let _e389 = (*d_3);
    param_63 = _e389;
    let _e390 = pointFace_u0028_vf3_u003b((&param_63));
    face = _e390;
    let _e391 = face;
    if (_e391 < 2i) {
        let _e393 = face;
        if (_e393 == 0i) {
            let _e396 = (*d_3)[2u];
            local_9 = -(_e396);
        } else {
            let _e399 = (*d_3)[2u];
            local_9 = _e399;
        }
        let _e400 = local_9;
        let _e402 = (*d_3)[1u];
        let _e406 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e400, -(_e402)) / vec2(abs(_e406)));
    } else {
        let _e410 = face;
        if (_e410 < 4i) {
            let _e413 = (*d_3)[0u];
            let _e414 = face;
            if (_e414 == 2i) {
                let _e417 = (*d_3)[2u];
                local_10 = _e417;
            } else {
                let _e419 = (*d_3)[2u];
                local_10 = -(_e419);
            }
            let _e421 = local_10;
            let _e424 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e413, _e421) / vec2(abs(_e424)));
        } else {
            let _e428 = face;
            if (_e428 == 4i) {
                let _e431 = (*d_3)[0u];
                local_11 = _e431;
            } else {
                let _e433 = (*d_3)[0u];
                local_11 = -(_e433);
            }
            let _e435 = local_11;
            let _e437 = (*d_3)[1u];
            let _e441 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e435, -(_e437)) / vec2(abs(_e441)));
        }
    }
    let _e445 = face;
    let _e448 = st_1;
    param_64 = ((_e448 * 0.5f) + vec2(0.5f));
    let _e452 = (*pitch_1);
    param_65 = _e452;
    let _e453 = innerTile_u0028_vf2_u003b_f1_u003b((&param_64), (&param_65));
    return (vec2<f32>(f32(_e445), 0f) + _e453);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_66: vec3<f32>;
    var param_67: f32;

    let _e388 = unnamed.localLights[0i][2u];
    c_7 = _e388;
    let _e392 = unnamed.localLights[0i][3u];
    s = _e392;
    let _e393 = c_7;
    let _e395 = (*direction)[0u];
    let _e397 = s;
    let _e399 = (*direction)[2u];
    let _e403 = (*direction)[1u];
    let _e404 = s;
    let _e406 = (*direction)[0u];
    let _e408 = c_7;
    let _e410 = (*direction)[2u];
    param_66 = vec3<f32>(((_e393 * _e395) - (_e397 * _e399)), _e403, ((_e404 * _e406) + (_e408 * _e410)));
    let _e414 = (*pitch_2);
    param_67 = _e414;
    let _e415 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_66), (&param_67));
    return _e415;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e382 = (*face_1);
    let _e383 = (*layer_4);
    let _e388 = (*grid);
    let _e390 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e382 + vec2<f32>(0f, (6f + (8f * _e383)))) / _e388), 0f);
    return _e390.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e386 = (*roughness_1);
    row = (_e386 * 5f);
    let _e388 = (*face_2);
    let _e389 = row;
    let _e391 = (*layer_5);
    lo_2 = (_e388 + vec2<f32>(0f, (floor(_e389) + (8f * _e391))));
    let _e396 = (*face_2);
    let _e397 = row;
    let _e399 = (*layer_5);
    hi_2 = (_e396 + vec2<f32>(0f, (ceil(_e397) + (8f * _e399))));
    let _e404 = lo_2;
    let _e405 = (*grid_1);
    let _e407 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e404 / _e405), 0f);
    let _e409 = hi_2;
    let _e410 = (*grid_1);
    let _e412 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e409 / _e410), 0f);
    let _e414 = row;
    return mix(_e407.xyz, _e412.xyz, vec3(fract(_e414)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e389 = (*i_3);
    let _e394 = unnamed.reflectionData[(4i + (2i * _e389))];
    center_1 = _e394.xyz;
    let _e396 = (*i_3);
    let _e401 = unnamed.reflectionData[(5i + (2i * _e396))];
    extents = _e401.xyz;
    let _e403 = center_1;
    let _e404 = extents;
    let _e406 = (*p_10);
    low = ((_e403 - _e404) - _e406);
    let _e408 = center_1;
    let _e409 = extents;
    let _e411 = (*p_10);
    high = ((_e408 + _e409) - _e411);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e413 = axis;
        if (_e413 < 3i) {
            let _e415 = axis;
            let _e417 = (*r)[_e415];
            if (abs(_e417) >= 0.000001f) {
                let _e420 = t_2;
                let _e421 = axis;
                let _e423 = low[_e421];
                let _e424 = axis;
                let _e426 = (*r)[_e424];
                let _e428 = axis;
                let _e430 = high[_e428];
                let _e431 = axis;
                let _e433 = (*r)[_e431];
                t_2 = min(_e420, max((_e423 / _e426), (_e430 / _e433)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e437 = axis;
            axis = (_e437 + 1i);
        }
    }
    let _e439 = t_2;
    if (_e439 < 100000000000000000000000000000f) {
        let _e441 = (*p_10);
        let _e442 = (*r);
        let _e443 = t_2;
        let _e447 = center_1;
        local_12 = ((_e441 + (_e442 * max(_e443, 0f))) - _e447);
    } else {
        let _e449 = (*r);
        local_12 = _e449;
    }
    let _e450 = local_12;
    return _e450;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_13: f32;

    let _e386 = (*i_4);
    let _e391 = unnamed.reflectionData[(4i + (2i * _e386))];
    shape = _e391;
    let _e392 = (*i_4);
    let _e397 = unnamed.reflectionData[(5i + (2i * _e392))];
    size_2 = _e397;
    let _e398 = size_2;
    let _e400 = (*p_11);
    let _e401 = shape;
    inside_2 = (_e398.xyz - abs((_e400 - _e401.xyz)));
    let _e407 = inside_2[0u];
    let _e409 = inside_2[1u];
    let _e411 = inside_2[2u];
    margin = min(_e407, min(_e409, _e411));
    let _e414 = margin;
    if (_e414 <= 0f) {
        return 0f;
    }
    let _e417 = shape[3u];
    if (_e417 > 0f) {
        let _e419 = margin;
        let _e421 = shape[3u];
        local_13 = min((_e419 / _e421), 1f);
    } else {
        local_13 = 1f;
    }
    let _e424 = local_13;
    return _e424;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e383 = unnamed.bakedLight[0i];
    let _e386 = (*x);
    let _e387 = (*y);
    let _e390 = textureLoad(environmentMapTexture, (vec2<i32>(_e383.xy) + vec2<i32>(_e386, _e387)), 0i);
    return _e390;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e382 = (*d_4);
    a_3 = abs(_e382);
    let _e384 = (*d_4);
    let _e387 = a_3[0u];
    let _e389 = a_3[1u];
    let _e392 = a_3[2u];
    p_12 = (_e384.xy / vec2(((_e387 + _e389) + _e392)));
    let _e397 = (*d_4)[2u];
    if (_e397 < 0f) {
        let _e399 = p_12;
        let _e405 = p_12[0u];
        let _e409 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e399.yx)) * vec2<f32>(select(-1f, 1f, (_e405 >= 0f)), select(-1f, 1f, (_e409 >= 0f))));
    }
    let _e414 = p_12;
    return ((_e414 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_3: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_3: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns: i32;
    var across: vec4<f32>;
    var light_4: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight_1: f32;
    var at_2: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_73: i32;
    var param_74: i32;
    var param_75: i32;
    var param_76: i32;
    var param_77: i32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;

    let _e427 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e427.xyz);
    let _e431 = count_3[0u];
    if (_e431 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e435 = unnamed.bakedLight[2i];
    spacing = _e435.xyz;
    let _e437 = count_3;
    last = vec3<f32>((_e437 - vec3(1i)));
    let _e441 = world_1;
    let _e444 = unnamed.bakedLight[1i];
    let _e447 = spacing;
    cell = ((_e441 - _e444.xyz) / _e447);
    let _e449 = cell;
    let _e451 = cell;
    let _e452 = last;
    beyond = max(max(-(_e449), (_e451 - _e452)), vec3<f32>(0f, 0f, 0f));
    let _e457 = beyond[0u];
    let _e459 = beyond[1u];
    let _e461 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e457, max(_e459, _e461)))), 1f);
    let _e467 = inside_3;
    if (_e467 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e470 = spacing[0u];
    let _e472 = spacing[1u];
    let _e474 = spacing[2u];
    nearest = min(_e470, min(_e472, _e474));
    let _e477 = world_1;
    let _e478 = (*n_8);
    let _e480 = (*v_4);
    let _e484 = nearest;
    from_ = (_e477 + ((((_e478 * 0.6f) + (_e480 * 0.4f)) * 0.25f) * _e484));
    let _e487 = cell;
    let _e489 = last;
    low_1 = vec3<i32>(clamp(floor(_e487), vec3<f32>(0f, 0f, 0f), _e489));
    let _e492 = cell;
    let _e493 = low_1;
    part = clamp((_e492 - vec3<f32>(_e493)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e500 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e500) / 8i);
    let _e503 = (*n_8);
    across = vec4<f32>(1f, _e503.x, _e503.y, _e503.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e508 = i_5;
        if (_e508 < 8i) {
            let _e510 = i_5;
            let _e512 = i_5;
            let _e516 = i_5;
            corner = vec3<i32>((_e510 & 1i), ((_e512 >> u32(1i)) & 1i), (_e516 >> u32(2i)));
            let _e520 = part;
            let _e523 = part;
            let _e524 = corner;
            share = mix((vec3(1f) - _e520), _e523, vec3<f32>(_e524));
            let _e528 = share[0u];
            let _e530 = share[1u];
            let _e533 = share[2u];
            weight_1 = ((_e528 * _e530) * _e533);
            let _e535 = weight_1;
            if (_e535 < 0.0001f) {
                continue;
            }
            let _e537 = low_1;
            let _e538 = corner;
            let _e540 = count_3;
            at_2 = min((_e537 + _e538), (_e540 - vec3(1i)));
            let _e545 = at_2[2u];
            let _e547 = count_3[1u];
            let _e550 = at_2[1u];
            let _e553 = count_3[0u];
            let _e556 = at_2[0u];
            index = ((((_e545 * _e547) + _e550) * _e553) + _e556);
            let _e558 = index;
            let _e559 = columns;
            x_1 = ((_e558 - (i32(floor((f32(_e558) / f32(_e559)))) * _e559)) * 8i);
            let _e571 = unnamed.bakedLight[1i][3u];
            let _e573 = index;
            let _e574 = columns;
            y_1 = (i32(_e571) + ((_e573 / _e574) * 9i));
            let _e580 = unnamed.bakedLight[1i];
            let _e582 = at_2;
            let _e584 = spacing;
            probe = (_e580.xyz + (vec3<f32>(_e582) * _e584));
            let _e587 = probe;
            let _e588 = world_1;
            param_68 = (_e587 - _e588);
            let _e590 = (*n_8);
            param_69 = _e590;
            let _e591 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_68), (&param_69));
            let _e592 = (*n_8);
            facing = ((0.5f * dot(_e591, _e592)) + 0.5f);
            let _e596 = facing;
            let _e597 = facing;
            let _e600 = weight_1;
            weight_1 = (_e600 * ((_e596 * _e597) + 0.05f));
            let _e602 = from_;
            let _e603 = probe;
            away_1 = (_e602 - _e603);
            let _e605 = away_1;
            range = length(_e605);
            let _e607 = x_1;
            let _e609 = y_1;
            let _e615 = away_1;
            param_70 = _e615;
            let _e616 = (*n_8);
            param_71 = _e616;
            let _e617 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_70), (&param_71));
            param_72 = _e617;
            let _e618 = octahedral_u0028_vf3_u003b((&param_72));
            tile = ((vec2<f32>(f32(_e607), f32((_e609 + 1i))) + vec2(1f)) + (_e618 * 6f));
            let _e623 = unnamed.bakedLight[0i];
            let _e625 = tile;
            let _e627 = textureDimensions(environmentMapTexture, 0i);
            let _e631 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e623.xy + _e625) / vec2<f32>(vec2<i32>(_e627))), 0f);
            moments = _e631.xy;
            let _e633 = range;
            let _e635 = moments[0u];
            if (_e633 > _e635) {
                let _e638 = moments[1u];
                let _e640 = moments[0u];
                let _e642 = moments[0u];
                variance = abs((_e638 - (_e640 * _e642)));
                let _e646 = range;
                let _e648 = moments[0u];
                past = (_e646 - _e648);
                let _e650 = variance;
                let _e651 = variance;
                let _e652 = past;
                let _e653 = past;
                seen = (_e650 / max((_e651 + (_e652 * _e653)), 0.00000001f));
                let _e658 = seen;
                let _e659 = seen;
                let _e661 = seen;
                let _e664 = weight_1;
                weight_1 = (_e664 * max(((_e658 * _e659) * _e661), 0.0001f));
            }
            let _e666 = x_1;
            param_73 = (_e666 + 3i);
            let _e668 = y_1;
            param_74 = _e668;
            let _e669 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
            if (_e669.x < 0.5f) {
                let _e672 = weight_1;
                weight_1 = (_e672 * 0.001f);
            }
            let _e674 = weight_1;
            let _e675 = x_1;
            param_75 = _e675;
            let _e676 = y_1;
            param_76 = _e676;
            let _e677 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
            let _e678 = across;
            let _e680 = x_1;
            param_77 = (_e680 + 1i);
            let _e682 = y_1;
            param_78 = _e682;
            let _e683 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
            let _e684 = across;
            let _e686 = x_1;
            param_79 = (_e686 + 2i);
            let _e688 = y_1;
            param_80 = _e688;
            let _e689 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
            let _e690 = across;
            let _e695 = light_4;
            light_4 = (_e695 + (max(vec3<f32>(dot(_e677, _e678), dot(_e683, _e684), dot(_e689, _e690)), vec3<f32>(0f, 0f, 0f)) * _e674));
            let _e697 = weight_1;
            let _e698 = total;
            total = (_e698 + _e697);
            continue;
        } else {
            break;
        }
        continuing {
            let _e700 = i_5;
            i_5 = (_e700 + 1i);
        }
    }
    let _e702 = light_4;
    let _e703 = total;
    let _e706 = (_e702 / vec3(max(_e703, 0.000000000001f)));
    let _e707 = inside_3;
    return vec4<f32>(_e706.x, _e706.y, _e706.z, _e707);
}

fn lightmapLight_u0028_vf3_u003b(n_9: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_81: i32;
    var param_82: i32;
    var at_3: vec2<f32>;
    var size_3: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;

    let _e393 = lightmapCoord_1[2u];
    chart = i32((_e393 + 0.5f));
    let _e399 = unnamed.bakedLight[0i][2u];
    width = i32(_e399);
    let _e401 = chart;
    let _e402 = width;
    let _e413 = unnamed.bakedLight[2i][3u];
    let _e415 = chart;
    let _e416 = width;
    param_81 = (_e401 - (i32(floor((f32(_e401) / f32(_e402)))) * _e402));
    param_82 = (i32(_e413) + (_e415 / _e416));
    let _e419 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    place = _e419;
    let _e422 = unnamed.bakedLight[0i];
    let _e424 = place;
    let _e429 = lightmapCoord_1;
    let _e432 = place;
    at_3 = (((_e422.xy + _e424.xy) + vec2(0.5f)) + (clamp(_e429.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e432.zw - vec2(1f))));
    let _e438 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e438));
    let _e441 = at_3;
    let _e442 = size_3;
    let _e444 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e441 / _e442), 0f);
    light_5 = _e444.xyz;
    let _e446 = at_3;
    let _e450 = unnamed.bakedLight[0i][3u];
    let _e453 = size_3;
    let _e455 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e446 + vec2<f32>(0f, _e450)) / _e453), 0f);
    from_1 = _e455.xyz;
    let _e457 = from_1;
    let _e458 = surfaceNormal_1;
    param_83 = _e458;
    let _e459 = (*n_9);
    param_84 = _e459;
    let _e460 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_83), (&param_84));
    flatLight = (1f + max(dot(_e457, _e460), 0f));
    let _e464 = light_5;
    let _e465 = from_1;
    let _e466 = (*n_9);
    let _e469 = flatLight;
    return (_e464 * clamp(((1f + dot(_e465, _e466)) / _e469), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var phi_5113_: bool;

    phi_5113_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e389 = unnamed.bakedLight[0i][2u];
        phi_5113_ = (_e389 < 0.5f);
    }
    let _e392 = phi_5113_;
    if _e392 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e395 = unnamed.skyLight[1i];
    let _e396 = _e395.xyz;
    let _e402 = lightmapCoord_1[2u];
    if (_e402 > -0.5f) {
        let _e404 = (*n_10);
        param_85 = _e404;
        let _e405 = lightmapLight_u0028_vf3_u003b((&param_85));
        local_14 = vec4<f32>(_e405.x, _e405.y, _e405.z, 1f);
    } else {
        let _e410 = (*n_10);
        param_86 = _e410;
        let _e411 = (*v_5);
        param_87 = _e411;
        let _e412 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
        local_14 = _e412;
    }
    let _e413 = local_14;
    return (vec4<f32>(_e396.x, _e396.y, _e396.z, 1f) * _e413);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4594_: bool;

    phi_4594_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e383 = unnamed.reflectionData[3i][0u];
        phi_4594_ = (_e383 < 0.5f);
    }
    let _e386 = phi_4594_;
    if _e386 {
        return 1f;
    }
    let _e387 = gl_FragCoord_1;
    let _e390 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e387.xy), 0i);
    return _e390.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e381 = (*ndc_3);
    uv_4 = ((_e381.xy * 0.5f) + vec2(0.5f));
    let _e387 = uv_4[1u];
    uv_4[1u] = (1f - _e387);
    let _e390 = uv_4;
    return _e390;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var f_3: f32;
    var t_3: f32;
    var q_15: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_5: f32;
    var param_88: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_89: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_90: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_91: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_92: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3999_: bool;
    var phi_4006_: bool;
    var phi_4014_: bool;
    var phi_4021_: bool;
    var phi_4125_: bool;
    var phi_4146_: bool;

    let _e434 = unnamed.reflectionData[0i];
    settings = _e434;
    let _e437 = unnamed.reflectionData[1i];
    history = _e437;
    phi_3999_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e442 = unnamed.reflectionData[3i][1u];
        phi_3999_ = (_e442 < 0.5f);
    }
    let _e445 = phi_3999_;
    phi_4006_ = _e445;
    if !(_e445) {
        let _e448 = history[2u];
        phi_4006_ = (_e448 < 0.5f);
    }
    let _e451 = phi_4006_;
    phi_4014_ = _e451;
    if !(_e451) {
        let _e453 = (*roughness_2);
        let _e455 = history[0u];
        phi_4014_ = (_e453 >= _e455);
    }
    let _e458 = phi_4014_;
    phi_4021_ = _e458;
    if !(_e458) {
        let _e461 = settings[0u];
        phi_4021_ = (_e461 <= 0f);
    }
    let _e464 = phi_4021_;
    if _e464 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e465 = (*v_6);
    let _e467 = (*n_11);
    r_1 = reflect(-(_e465), _e467);
    let _e470 = settings[1u];
    reach_2 = _e470;
    let _e472 = settings[3u];
    thickness = _e472;
    let _e474 = settings[2u];
    steps = i32(_e474);
    let _e477 = unnamed_1.camera;
    let _e479 = world_1;
    eyeDistance = distance(_e477.xyz, _e479);
    let _e481 = world_1;
    let _e482 = (*n_11);
    let _e483 = eyeDistance;
    start_1 = (_e481 + (_e482 * max(0.01f, (0.002f * _e483))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e488 = k_1;
        if (_e488 <= 64i) {
            let _e490 = k_1;
            let _e491 = steps;
            if (_e490 > _e491) {
                break;
            }
            let _e493 = k_1;
            let _e495 = steps;
            f_3 = (f32(_e493) / f32(_e495));
            let _e498 = reach_2;
            let _e499 = f_3;
            let _e501 = f_3;
            t_3 = ((_e498 * _e499) * _e501);
            let _e503 = start_1;
            let _e504 = r_1;
            let _e505 = t_3;
            q_15 = (_e503 + (_e504 * _e505));
            let _e510 = unnamed.reflectionMatrices[0i];
            let _e511 = q_15;
            clip_1 = (_e510 * vec4<f32>(_e511.x, _e511.y, _e511.z, 1f));
            let _e518 = clip_1[3u];
            if (_e518 <= 0f) {
                break;
            }
            let _e520 = clip_1;
            let _e523 = clip_1[3u];
            ndc_4 = (_e520.xyz / vec3(_e523));
            let _e526 = ndc_4;
            let _e530 = any((abs(_e526.xy) > vec2<f32>(1f, 1f)));
            phi_4125_ = _e530;
            if !(_e530) {
                let _e533 = ndc_4[2u];
                phi_4125_ = (_e533 > 1f);
            }
            let _e536 = phi_4125_;
            if _e536 {
                break;
            }
            let _e537 = ndc_4;
            param_88 = _e537;
            let _e538 = historyUV_u0028_vf3_u003b((&param_88));
            let _e539 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e538, 0f);
            d_5 = _e539.x;
            let _e541 = d_5;
            let _e542 = (_e541 < 0.9999998f);
            phi_4146_ = _e542;
            if _e542 {
                let _e543 = d_5;
                let _e545 = ndc_4[2u];
                phi_4146_ = (_e543 < _e545);
            }
            let _e548 = phi_4146_;
            if _e548 {
                let _e551 = unnamed.reflectionMatrices[1i];
                let _e552 = ndc_4;
                let _e553 = _e552.xy;
                let _e554 = d_5;
                h_1 = (_e551 * vec4<f32>(_e553.x, _e553.y, _e554, 1f));
                let _e560 = unnamed_1.camera;
                let _e562 = q_15;
                let _e565 = unnamed_1.camera;
                let _e567 = h_1;
                let _e570 = h_1[3u];
                gap_2 = (distance(_e560.xyz, _e562) - distance(_e565.xyz, (_e567.xyz / vec3(_e570))));
                let _e575 = gap_2;
                let _e576 = thickness;
                let _e577 = t_3;
                let _e578 = last_1;
                if (_e575 < (_e576 + (_e577 - _e578))) {
                    let _e582 = t_3;
                    found = _e582;
                    break;
                }
            }
            let _e583 = t_3;
            last_1 = _e583;
            continue;
        } else {
            break;
        }
        continuing {
            let _e584 = k_1;
            k_1 = (_e584 + 1i);
        }
    }
    let _e586 = found;
    if (_e586 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e588 = last_1;
    lo_3 = _e588;
    let _e589 = found;
    hi_3 = _e589;
    k_2 = 0i;
    loop {
        let _e590 = k_2;
        if (_e590 < 6i) {
            let _e592 = lo_3;
            let _e593 = hi_3;
            mid = (0.5f * (_e592 + _e593));
            let _e598 = unnamed.reflectionMatrices[0i];
            let _e599 = start_1;
            let _e600 = r_1;
            let _e601 = mid;
            let _e603 = (_e599 + (_e600 * _e601));
            clip_2 = (_e598 * vec4<f32>(_e603.x, _e603.y, _e603.z, 1f));
            let _e609 = clip_2;
            let _e612 = clip_2[3u];
            ndc_5 = (_e609.xyz / vec3(_e612));
            let _e615 = ndc_5;
            param_89 = _e615;
            let _e616 = historyUV_u0028_vf3_u003b((&param_89));
            let _e617 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e616, 0f);
            d_6 = _e617.x;
            let _e619 = d_6;
            let _e621 = ndc_5[2u];
            if (_e619 < _e621) {
                let _e623 = mid;
                hi_3 = _e623;
            } else {
                let _e624 = mid;
                lo_3 = _e624;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e625 = k_2;
            k_2 = (_e625 + 1i);
        }
    }
    let _e629 = unnamed.reflectionMatrices[0i];
    let _e630 = start_1;
    let _e631 = r_1;
    let _e632 = hi_3;
    let _e634 = (_e630 + (_e631 * _e632));
    clip_3 = (_e629 * vec4<f32>(_e634.x, _e634.y, _e634.z, 1f));
    let _e640 = clip_3;
    let _e643 = clip_3[3u];
    ndc_6 = (_e640.xyz / vec3(_e643));
    let _e646 = ndc_6;
    param_90 = _e646;
    let _e647 = historyUV_u0028_vf3_u003b((&param_90));
    uv_5 = _e647;
    let _e648 = uv_5;
    let _e649 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e648, 0f);
    d_7 = _e649.x;
    let _e651 = d_7;
    if (_e651 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e655 = unnamed.reflectionMatrices[1i];
    let _e656 = ndc_6;
    let _e657 = _e656.xy;
    let _e658 = d_7;
    h_2 = (_e655 * vec4<f32>(_e657.x, _e657.y, _e658, 1f));
    let _e663 = h_2;
    let _e666 = h_2[3u];
    hit_2 = (_e663.xyz / vec3(_e666));
    let _e671 = unnamed.reflectionMatrices[2i];
    let _e672 = hit_2;
    before = (_e671 * vec4<f32>(_e672.x, _e672.y, _e672.z, 1f));
    let _e679 = before[3u];
    if (_e679 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e681 = before;
    let _e684 = before[3u];
    previous_1 = (_e681.xyz / vec3(_e684));
    let _e687 = previous_1;
    if any((abs(_e687.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e692 = previous_1;
    param_91 = _e692;
    let _e693 = historyUV_u0028_vf3_u003b((&param_91));
    back = _e693;
    let _e694 = back;
    let _e695 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e694, 0f);
    pd = _e695.x;
    let _e697 = pd;
    if (_e697 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e701 = unnamed.reflectionMatrices[3i];
    let _e702 = previous_1;
    let _e703 = _e702.xy;
    let _e704 = pd;
    ph = (_e701 * vec4<f32>(_e703.x, _e703.y, _e704, 1f));
    let _e709 = thickness;
    let _e712 = unnamed_1.camera;
    let _e714 = hit_2;
    tolerance = max((0.5f * _e709), (0.02f * distance(_e712.xyz, _e714)));
    let _e718 = ph;
    let _e721 = ph[3u];
    let _e724 = hit_2;
    let _e726 = tolerance;
    if (distance((_e718.xyz / vec3(_e721)), _e724) > _e726) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e728 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e728));
    let _e731 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e731));
    let _e736 = back;
    let _e737 = size_4;
    let _e740 = limit_1;
    let _e742 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e736, (vec2(0.5f) / _e737), _e740), 0f);
    c_8 = _e742.xyz;
    let _e744 = (*roughness_2);
    let _e745 = (*roughness_2);
    let _e747 = hi_3;
    let _e750 = unnamed_1.camera;
    let _e752 = hit_2;
    spread = min((((_e744 * _e745) * _e747) / max(distance(_e750.xyz, _e752), 0.1f)), 0.05f);
    let _e757 = spread;
    let _e759 = size_4[1u];
    if ((_e757 * _e759) >= 1f) {
        let _e762 = spread;
        let _e764 = size_4[1u];
        let _e767 = size_4[0u];
        let _e769 = spread;
        o = vec2<f32>(((_e762 * _e764) / _e767), _e769);
        let _e771 = back;
        let _e772 = o;
        let _e774 = size_4;
        let _e777 = limit_1;
        let _e779 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e771 + _e772), (vec2(0.5f) / _e774), _e777), 0f);
        let _e781 = c_8;
        c_8 = (_e781 + _e779.xyz);
        let _e783 = back;
        let _e784 = o;
        let _e786 = size_4;
        let _e789 = limit_1;
        let _e791 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e783 - _e784), (vec2(0.5f) / _e786), _e789), 0f);
        let _e793 = c_8;
        c_8 = (_e793 + _e791.xyz);
        let _e795 = back;
        let _e797 = o[0u];
        let _e799 = o[1u];
        let _e803 = size_4;
        let _e806 = limit_1;
        let _e808 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e795 + vec2<f32>(_e797, -(_e799))), (vec2(0.5f) / _e803), _e806), 0f);
        let _e810 = c_8;
        c_8 = (_e810 + _e808.xyz);
        let _e812 = back;
        let _e814 = o[0u];
        let _e817 = o[1u];
        let _e820 = size_4;
        let _e823 = limit_1;
        let _e825 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e812 + vec2<f32>(-(_e814), _e817)), (vec2(0.5f) / _e820), _e823), 0f);
        let _e827 = c_8;
        c_8 = (_e827 + _e825.xyz);
        let _e829 = c_8;
        c_8 = (_e829 * 0.2f);
    }
    let _e832 = surfaceMode[1u];
    if (_e832 < 0.5f) {
        let _e834 = c_8;
        param_92 = _e834;
        let _e835 = srgbToLinear_u0028_vf3_u003b((&param_92));
        c_8 = _e835;
    }
    let _e838 = unnamed_1.sun[3u];
    let _e840 = c_8;
    c_8 = (_e840 / vec3(max(_e838, 0.000001f)));
    let _e843 = uv_5;
    let _e844 = uv_5;
    let _e848 = back;
    let _e849 = back;
    edge_2 = min(min(_e843, (vec2(1f) - _e844)), min(_e848, (vec2(1f) - _e849)));
    let _e855 = edge_2[0u];
    let _e857 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e855, _e857));
    let _e860 = hi_3;
    let _e861 = reach_2;
    let _e865 = confidence;
    confidence = (_e865 * (1f - smoothstep(0.75f, 1f, (_e860 / _e861))));
    let _e868 = history[0u];
    let _e871 = history[0u];
    let _e872 = (*roughness_2);
    let _e875 = confidence;
    confidence = (_e875 * (1f - smoothstep((0.7f * _e868), _e871, _e872)));
    let _e877 = r_1;
    let _e878 = (*v_6);
    let _e882 = confidence;
    confidence = (_e882 * (1f - smoothstep(0.55f, 0.9f, dot(_e877, _e878))));
    let _e884 = c_8;
    let _e885 = max(_e884, vec3<f32>(0f, 0f, 0f));
    let _e886 = confidence;
    let _e888 = settings[0u];
    return vec4<f32>(_e885.x, _e885.y, _e885.z, (_e886 * _e888));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: f32;
    var baked: vec4<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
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
    var param_98: i32;
    var param_99: vec3<f32>;
    var scale: f32;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: f32;
    var param_105: vec2<f32>;
    var param_106: f32;
    var param_107: f32;
    var param_108: vec2<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var param_111: vec2<f32>;
    var param_112: f32;
    var param_113: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<f32>;
    var param_117: f32;
    var param_118: f32;
    var param_119: vec2<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var param_122: vec2<f32>;
    var param_123: f32;
    var param_124: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_4: vec3<f32>;

    let _e449 = unnamed.localLights[0i][1u];
    intensity = _e449;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e450 = (*n_12);
    param_93 = _e450;
    let _e451 = (*v_7);
    param_94 = _e451;
    let _e452 = (*roughness_3);
    param_95 = _e452;
    let _e453 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_93), (&param_94), (&param_95));
    traced = _e453;
    let _e454 = screenOcclusion_u0028_();
    let _e455 = (*ao_1);
    (*ao_1) = (_e455 * _e454);
    let _e457 = (*n_12);
    param_96 = _e457;
    let _e458 = (*v_7);
    param_97 = _e458;
    let _e459 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    baked = _e459;
    let _e460 = intensity;
    if (_e460 < 0f) {
        let _e462 = baked;
        let _e465 = baked[3u];
        let _e468 = (*base_2);
        let _e470 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e462.xyz, vec3(_e465)) * _e468) * (1f - _e470));
        let _e474 = traced[3u];
        if (_e474 > 0f) {
            let _e476 = (*n_12);
            let _e477 = (*v_7);
            nv = clamp(dot(_e476, _e477), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e480 = (*roughness_3);
            let _e481 = c0_;
            let _e483 = c1_;
            q_16 = ((_e481 * _e480) + _e483);
            let _e486 = q_16[0u];
            let _e488 = q_16[0u];
            let _e490 = nv;
            let _e495 = q_16[0u];
            let _e498 = q_16[1u];
            a004_ = ((min((_e486 * _e488), exp2((-9.28f * _e490))) * _e495) + _e498);
            let _e500 = a004_;
            let _e502 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e500) + _e502.zw);
            let _e505 = traced;
            let _e508 = traced[3u];
            let _e510 = (*base_2);
            let _e511 = (*metallic_1);
            let _e515 = ab[0u];
            let _e518 = ab[1u];
            let _e522 = (*ao_1);
            (*reflection_1) = (((_e505.xyz * _e508) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e510, vec3(_e511)) * _e515) + vec3(_e518))) * _e522);
        }
        let _e524 = ambient;
        let _e525 = (*ao_1);
        let _e527 = (*reflection_1);
        return ((_e524 * _e525) + _e527);
    }
    let _e532 = unnamed.reflectionData[2i][1u];
    layers = max(_e532, 1f);
    let _e534 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e534));
    let _e537 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e537).x) / 6f);
    let _e545 = unnamed.bakedLight[3i][3u];
    if (_e545 > 0f) {
        let _e550 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e550;
        let _e551 = textureDimensions(environmentMapTexture, 0i);
        let _e554 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e551)) / vec2(_e554));
    }
    let _e557 = (*v_7);
    let _e559 = (*n_12);
    r_2 = reflect(-(_e557), _e559);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e564 = unnamed.reflectionData[2i][0u];
    probes = i32(_e564);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e566 = i_6;
        if (_e566 < 4i) {
            let _e568 = i_6;
            let _e569 = probes;
            let _e571 = rest;
            if ((_e568 >= _e569) || (_e571 <= 0f)) {
                break;
            }
            let _e574 = i_6;
            param_98 = _e574;
            let _e575 = world_1;
            param_99 = _e575;
            let _e576 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_98), (&param_99));
            let _e577 = rest;
            w = min(_e576, _e577);
            let _e579 = w;
            if (_e579 <= 0f) {
                continue;
            }
            let _e581 = w;
            let _e582 = i_6;
            let _e588 = unnamed.reflectionData[(5i + (2i * _e582))][3u];
            scale = (_e581 * _e588);
            let _e590 = scale;
            let _e591 = i_6;
            param_100 = _e591;
            let _e592 = world_1;
            param_101 = _e592;
            let _e593 = r_2;
            param_102 = _e593;
            let _e594 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_100), (&param_101), (&param_102));
            param_103 = _e594;
            let _e595 = pitch_3;
            param_104 = _e595;
            let _e596 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_103), (&param_104));
            let _e597 = i_6;
            param_105 = _e596;
            param_106 = f32((_e597 + 1i));
            let _e600 = (*roughness_3);
            param_107 = _e600;
            let _e601 = grid_2;
            param_108 = _e601;
            let _e602 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_105), (&param_106), (&param_107), (&param_108));
            let _e604 = prefiltered;
            prefiltered = (_e604 + (_e602 * _e590));
            let _e606 = scale;
            let _e607 = (*n_12);
            param_109 = _e607;
            let _e608 = pitch_3;
            param_110 = _e608;
            let _e609 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_109), (&param_110));
            let _e610 = i_6;
            param_111 = _e609;
            param_112 = f32((_e610 + 1i));
            let _e613 = grid_2;
            param_113 = _e613;
            let _e614 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_111), (&param_112), (&param_113));
            let _e616 = irradianceOverPi;
            irradianceOverPi = (_e616 + (_e614 * _e606));
            let _e618 = w;
            let _e619 = rest;
            rest = (_e619 - _e618);
            continue;
        } else {
            break;
        }
        continuing {
            let _e621 = i_6;
            i_6 = (_e621 + 1i);
        }
    }
    let _e623 = rest;
    if (_e623 > 0f) {
        let _e625 = rest;
        let _e626 = intensity;
        let _e628 = r_2;
        param_114 = _e628;
        let _e629 = pitch_3;
        param_115 = _e629;
        let _e630 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
        param_116 = _e630;
        param_117 = 0f;
        let _e631 = (*roughness_3);
        param_118 = _e631;
        let _e632 = grid_2;
        param_119 = _e632;
        let _e633 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118), (&param_119));
        let _e635 = prefiltered;
        prefiltered = (_e635 + (_e633 * (_e625 * _e626)));
        let _e637 = rest;
        let _e638 = intensity;
        let _e640 = (*n_12);
        param_120 = _e640;
        let _e641 = pitch_3;
        param_121 = _e641;
        let _e642 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_120), (&param_121));
        param_122 = _e642;
        param_123 = 0f;
        let _e643 = grid_2;
        param_124 = _e643;
        let _e644 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_122), (&param_123), (&param_124));
        let _e646 = irradianceOverPi;
        irradianceOverPi = (_e646 + (_e644 * (_e637 * _e638)));
    }
    let _e649 = baked[3u];
    if (_e649 > 0f) {
        let _e651 = baked;
        let _e654 = irradianceOverPi;
        dark = min(1f, (dot(_e651.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e654, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e659 = dark;
        let _e661 = baked[3u];
        let _e663 = prefiltered;
        prefiltered = (_e663 * mix(1f, _e659, _e661));
        let _e665 = irradianceOverPi;
        let _e666 = baked;
        let _e669 = baked[3u];
        irradianceOverPi = mix(_e665, _e666.xyz, vec3(_e669));
    }
    let _e672 = prefiltered;
    let _e673 = traced;
    let _e676 = traced[3u];
    prefiltered = mix(_e672, _e673.xyz, vec3(_e676));
    let _e679 = (*n_12);
    let _e680 = (*v_7);
    let _e683 = (*roughness_3);
    param_125 = vec2<f32>(clamp(dot(_e679, _e680), 0f, 1f), _e683);
    let _e685 = pitch_3;
    param_126 = _e685;
    let _e686 = innerTile_u0028_vf2_u003b_f1_u003b((&param_125), (&param_126));
    lut = _e686;
    let _e687 = lut;
    let _e689 = grid_2;
    let _e691 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e687 + vec2<f32>(0f, 7f)) / _e689), 0f);
    ab_1 = _e691.xy;
    let _e693 = (*base_2);
    let _e694 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e693, vec3(_e694));
    let _e697 = f0_;
    let _e699 = ab_1[0u];
    let _e702 = ab_1[1u];
    f_4 = ((_e697 * _e699) + vec3(_e702));
    let _e705 = (*ao_1);
    let _e706 = prefiltered;
    let _e708 = f_4;
    (*reflection_1) = ((_e706 * _e705) * _e708);
    let _e710 = (*reflection_1);
    let _e711 = (*ao_1);
    let _e712 = irradianceOverPi;
    let _e714 = (*base_2);
    let _e716 = (*metallic_1);
    let _e719 = f_4;
    return (_e710 + ((((_e712 * _e711) * _e714) * (1f - _e716)) * (vec3(1f) - _e719)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_15: i32;
    var param_129: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_13: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z_2: f32;
    var a_4: f32;
    var b_2: f32;
    var c_9: f32;
    var d_8: f32;
    var phi_3104_: bool;
    var phi_3115_: bool;

    let _e410 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e410));
    let _e413 = size_5;
    tile_1 = (_e413 / vec2<f32>(6f, 4f));
    let _e415 = (*distanceToLight);
    let _e418 = tile_1[0u];
    footprint = ((2f * _e415) / _e418);
    let _e420 = (*spot);
    if _e420 {
        let _e421 = (*outerCos);
        let _e422 = (*outerCos);
        let _e427 = (*outerCos);
        let _e431 = footprint;
        footprint = (_e431 * min(1f, (sqrt(max(0f, (1f - (_e421 * _e422)))) / max(0.001f, _e427))));
    }
    let _e433 = surfaceNormal_1;
    param_127 = _e433;
    param_128 = vec3<f32>(0f, 1f, 0f);
    let _e434 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    normal = _e434;
    let _e435 = normal;
    let _e436 = (*l_3);
    nl = dot(_e435, _e436);
    let _e438 = nl;
    if (_e438 < 0f) {
        let _e440 = normal;
        normal = -(_e440);
    }
    let _e442 = world_1;
    let _e443 = footprint;
    let _e444 = normal;
    let _e445 = nl;
    let _e446 = nl;
    let _e452 = (*l_3);
    receiver = (_e442 + (((_e444 * sqrt(max(0f, (1f - (_e445 * _e446))))) + (_e452 * 0.125f)) * _e443));
    let _e457 = (*spot);
    if _e457 {
        local_15 = 0i;
    } else {
        let _e458 = receiver;
        let _e459 = (*position);
        param_129 = (_e458 - _e459);
        let _e461 = pointFace_u0028_vf3_u003b((&param_129));
        local_15 = _e461;
    }
    let _e462 = local_15;
    face_3 = _e462;
    let _e463 = (*slot);
    let _e465 = face_3;
    let _e469 = unnamed.localMatrices[((6i * _e463) + _e465)];
    let _e470 = receiver;
    clip_4 = (_e469 * vec4<f32>(_e470.x, _e470.y, _e470.z, 1f));
    let _e477 = clip_4[3u];
    if (_e477 <= 0f) {
        return 1f;
    }
    let _e479 = clip_4;
    let _e482 = clip_4[3u];
    p_13 = (_e479.xyz / vec3(_e482));
    let _e486 = p_13[2u];
    let _e487 = (_e486 < 0f);
    phi_3104_ = _e487;
    if !(_e487) {
        let _e490 = p_13[2u];
        phi_3104_ = (_e490 > 1f);
    }
    let _e493 = phi_3104_;
    phi_3115_ = _e493;
    if !(_e493) {
        let _e495 = p_13;
        phi_3115_ = any((abs(_e495.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e501 = phi_3115_;
    if _e501 {
        return 1f;
    }
    let _e502 = p_13;
    uv_6 = ((_e502.xy * 0.5f) + vec2(0.5f));
    let _e508 = uv_6[1u];
    uv_6[1u] = (1f - _e508);
    let _e511 = uv_6;
    let _e512 = tile_1;
    texel_2 = ((_e511 * _e512) - vec2(0.5f));
    let _e516 = texel_2;
    first_1 = (floor(_e516) + vec2(0.5f));
    let _e520 = tile_1;
    let _e521 = face_3;
    let _e523 = (*slot);
    origin_1 = (_e520 * vec2<f32>(f32(_e521), f32(_e523)));
    let _e527 = origin_1;
    let _e528 = first_1;
    let _e529 = tile_1;
    let _e534 = size_5;
    lo_4 = ((_e527 + clamp(_e528, vec2<f32>(0.5f, 0.5f), (_e529 - vec2(0.5f)))) / _e534);
    let _e536 = origin_1;
    let _e537 = first_1;
    let _e540 = tile_1;
    let _e545 = size_5;
    hi_4 = ((_e536 + clamp((_e537 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e540 - vec2(0.5f)))) / _e545);
    let _e547 = texel_2;
    f_5 = fract(_e547);
    let _e550 = p_13[2u];
    z_2 = (_e550 - 0.0000005f);
    let _e552 = z_2;
    let _e553 = lo_4;
    let _e554 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e553, 0f);
    a_4 = step(_e552, _e554.x);
    let _e557 = z_2;
    let _e559 = hi_4[0u];
    let _e561 = lo_4[1u];
    let _e563 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e559, _e561), 0f);
    b_2 = step(_e557, _e563.x);
    let _e566 = z_2;
    let _e568 = lo_4[0u];
    let _e570 = hi_4[1u];
    let _e572 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e568, _e570), 0f);
    c_9 = step(_e566, _e572.x);
    let _e575 = z_2;
    let _e576 = hi_4;
    let _e577 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e576, 0f);
    d_8 = step(_e575, _e577.x);
    let _e580 = a_4;
    let _e581 = b_2;
    let _e583 = f_5[0u];
    let _e585 = c_9;
    let _e586 = d_8;
    let _e588 = f_5[0u];
    let _e591 = f_5[1u];
    return mix(mix(_e580, _e581, _e583), mix(_e585, _e586, _e588), _e591);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e380 = (*index_1);
    let _e382 = (*index_1);
    let _e386 = textureLoad(localLightDataTexture, vec2<i32>((_e380 & 255i), (_e382 >> u32(8i))), 0i);
    return _e386;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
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
    var local_16: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e403 = (*v_8);
    let _e404 = (*l_4);
    param_130 = (_e403 + _e404);
    let _e406 = (*n_13);
    param_131 = _e406;
    let _e407 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    h_3 = _e407;
    let _e408 = (*n_13);
    let _e409 = (*l_4);
    nl_1 = clamp(dot(_e408, _e409), 0f, 1f);
    let _e412 = (*n_13);
    let _e413 = (*v_8);
    nv_1 = clamp(dot(_e412, _e413), 0f, 1f);
    let _e416 = (*n_13);
    let _e417 = h_3;
    nh = clamp(dot(_e416, _e417), 0f, 1f);
    let _e420 = (*v_8);
    let _e421 = h_3;
    vh = clamp(dot(_e420, _e421), 0f, 1f);
    let _e424 = (*roughness_4);
    let _e425 = (*roughness_4);
    alpha = (_e424 * _e425);
    let _e427 = alpha;
    let _e428 = alpha;
    a2_ = (_e427 * _e428);
    let _e430 = nh;
    let _e431 = nh;
    let _e434 = a2_;
    let _e435 = nh;
    let _e437 = nh;
    f_6 = ((1f - (_e430 * _e431)) + ((_e434 * _e435) * _e437));
    let _e440 = a2_;
    let _e441 = f_6;
    let _e443 = f_6;
    distribution = (_e440 / ((3.1415927f * _e441) * _e443));
    let _e446 = nl_1;
    let _e447 = nv_1;
    let _e448 = nv_1;
    let _e450 = a2_;
    let _e453 = a2_;
    let _e457 = nv_1;
    let _e458 = nl_1;
    let _e459 = nl_1;
    let _e461 = a2_;
    let _e464 = a2_;
    smith = ((_e446 * sqrt((((_e447 * _e448) * (1f - _e450)) + _e453))) + (_e457 * sqrt((((_e458 * _e459) * (1f - _e461)) + _e464))));
    let _e469 = smith;
    if (_e469 > 0f) {
        let _e471 = (*highlight);
        let _e472 = distribution;
        let _e474 = smith;
        local_16 = ((_e471 * _e472) * (0.5f / _e474));
    } else {
        local_16 = 0f;
    }
    let _e477 = local_16;
    specular = _e477;
    let _e478 = vh;
    schlick = pow((1f - _e478), 5f);
    let _e481 = (*base_3);
    let _e484 = specular;
    let _e486 = schlick;
    dielectric = mix((_e481 / vec3(3.1415927f)), vec3(_e484), vec3((0.04f + (0.96f * _e486))));
    let _e491 = (*base_3);
    let _e492 = schlick;
    let _e495 = specular;
    metal = (mix(_e491, vec3<f32>(1f, 1f, 1f), vec3(_e492)) * _e495);
    let _e497 = nl_1;
    let _e499 = dielectric;
    let _e500 = metal;
    let _e501 = (*metallic_2);
    return (mix(_e499, _e500, vec3(_e501)) * (3.1415927f * _e497));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_132: vec2<f32>;
    var center_2: vec2<f32>;
    var param_133: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e395 = layer_6;
        if (_e395 < 2i) {
            let _e397 = (*xz_1);
            let _e399 = layer_6;
            let _e402 = layer_6;
            p_14 = ((_e397 * 3.1f) + vec2<f32>((f32(_e399) * 17.3f), (f32(_e402) * 7.9f)));
            let _e407 = p_14;
            cell_1 = floor(_e407);
            let _e409 = cell_1;
            let _e410 = layer_6;
            param_132 = (_e409 + vec2((f32(_e410) * 31f)));
            let _e415 = hash21_u0028_vf2_u003b((&param_132));
            seed = _e415;
            let _e416 = cell_1;
            let _e419 = seed;
            let _e420 = cell_1;
            param_133 = (_e420 + vec2(5.7f));
            let _e423 = hash21_u0028_vf2_u003b((&param_133));
            center_2 = ((_e416 + vec2(0.25f)) + (vec2<f32>(_e419, _e423) * 0.5f));
            let _e427 = (*time_2);
            let _e429 = seed;
            age = fract(((_e427 * 1.1f) + (_e429 * 7.3f)));
            let _e433 = p_14;
            let _e434 = center_2;
            d_9 = (_e433 - _e434);
            let _e436 = d_9;
            r_3 = length(_e436);
            let _e438 = r_3;
            let _e439 = age;
            ring = (_e438 - (_e439 * 0.45f));
            let _e442 = ring;
            let _e445 = ring;
            let _e447 = ring;
            let _e452 = age;
            wave = ((sin((_e442 * 42f)) * exp(((-(_e445) * _e447) * 160f))) * (1f - _e452));
            let _e455 = r_3;
            if (_e455 > 0.0001f) {
                let _e457 = d_9;
                let _e458 = r_3;
                let _e461 = wave;
                local_17 = ((_e457 / vec2(_e458)) * _e461);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e463 = local_17;
            let _e464 = slope_1;
            slope_1 = (_e464 + _e463);
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = layer_6;
            layer_6 = (_e466 + 1i);
        }
    }
    let _e468 = slope_1;
    return (_e468 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_134: vec3<f32>;
    var cover_3: f32;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: i32;
    var wet: f32;
    var snow: f32;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_141: vec2<f32>;
    var param_142: vec2<f32>;
    var param_143: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_18: vec2<f32>;
    var param_144: vec2<f32>;
    var param_145: f32;
    var lying: f32;
    var param_146: vec2<f32>;

    let _e412 = world_1;
    param_134 = _e412;
    let _e413 = shelterCover_u0028_vf3_u003b((&param_134));
    boxes = _e413;
    let _e414 = boxes;
    let _e415 = world_1;
    param_135 = _e415;
    let _e416 = (*geometric);
    param_136 = _e416;
    param_137 = 0i;
    let _e417 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_135), (&param_136), (&param_137));
    cover_3 = max(_e414, _e417);
    let _e422 = unnamed.weatherData[0i][0u];
    let _e426 = unnamed.weatherData[1i][0u];
    let _e427 = cover_3;
    wet = mix(_e422, _e426, _e427);
    snow = 0f;
    let _e432 = unnamed.weatherData[0i][2u];
    let _e436 = unnamed.weatherData[1i][1u];
    if ((_e432 + _e436) > 0f) {
        let _e442 = unnamed.weatherData[0i][2u];
        let _e446 = unnamed.weatherData[1i][1u];
        let _e447 = boxes;
        let _e448 = world_1;
        param_138 = _e448;
        let _e449 = (*geometric);
        param_139 = _e449;
        param_140 = 1i;
        let _e450 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_138), (&param_139), (&param_140));
        snow = mix(_e442, _e446, max(_e447, _e450));
    }
    let _e456 = unnamed.weatherData[0i][1u];
    let _e457 = cover_3;
    puddles = (_e456 * (1f - _e457));
    let _e463 = unnamed.weatherData[20i][3u];
    let _e464 = cover_3;
    rings = (_e463 * (1f - _e464));
    let _e468 = (*geometric)[1u];
    up_1 = clamp(_e468, 0f, 1f);
    let _e470 = world_1;
    let _e475 = unnamed.weatherData[2i][3u];
    xz_2 = (_e470.xz / vec2(max(_e475, 0.001f)));
    let _e479 = xz_2;
    param_141 = _e479;
    let _e480 = noise2_u0028_vf2_u003b((&param_141));
    let _e482 = xz_2;
    param_142 = ((_e482 * 2.7f) + vec2(3.1f));
    let _e486 = noise2_u0028_vf2_u003b((&param_142));
    let _e489 = xz_2;
    param_143 = ((_e489 * 7.3f) + vec2(1.7f));
    let _e493 = noise2_u0028_vf2_u003b((&param_143));
    pattern = (((0.62f * _e480) + (0.26f * _e486)) + (0.12f * _e493));
    let _e496 = wet;
    if (_e496 > 0f) {
        let _e498 = wet;
        let _e499 = up_1;
        let _e503 = pattern;
        w_1 = ((_e498 * (0.45f + (0.55f * _e499))) * (0.85f + (0.3f * _e503)));
        let _e507 = w_1;
        w_1 = clamp(_e507, 0f, 1f);
        let _e509 = w_1;
        let _e511 = (*metallic_3);
        let _e515 = (*base_4);
        (*base_4) = (_e515 * (1f - ((0.5f * _e509) * (1f - _e511))));
        let _e517 = (*roughness_5);
        let _e518 = (*roughness_5);
        let _e520 = w_1;
        (*roughness_5) = mix(_e517, min(_e518, 0.12f), _e520);
    }
    let _e522 = puddles;
    let _e524 = up_1;
    if ((_e522 > 0f) && (_e524 > 0.9f)) {
        let _e527 = puddles;
        let _e530 = puddles;
        let _e533 = pattern;
        let _e536 = up_1;
        water = (smoothstep(((1f - _e527) - 0.04f), ((1f - _e530) + 0.04f), (1f - _e533)) * smoothstep(0.9f, 0.97f, _e536));
        let _e539 = water;
        let _e541 = (*metallic_3);
        let _e545 = (*base_4);
        (*base_4) = (_e545 * (1f - ((0.35f * _e539) * (1f - _e541))));
        let _e547 = (*metallic_3);
        let _e548 = water;
        (*metallic_3) = mix(_e547, 0f, _e548);
        let _e550 = (*roughness_5);
        let _e551 = water;
        (*roughness_5) = mix(_e550, 0.02f, _e551);
        let _e553 = (*ao_2);
        let _e554 = water;
        (*ao_2) = mix(_e553, 1f, _e554);
        let _e556 = rings;
        if (_e556 > 0f) {
            let _e558 = rings;
            let _e559 = world_1;
            param_144 = _e559.xz;
            let _e563 = unnamed_1.camera[3u];
            param_145 = _e563;
            let _e564 = ripples_u0028_vf2_u003b_f1_u003b((&param_144), (&param_145));
            local_18 = (_e564 * _e558);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e566 = local_18;
        slope_2 = _e566;
        let _e567 = (*n_14);
        let _e569 = slope_2[0u];
        let _e572 = slope_2[1u];
        let _e576 = water;
        (*n_14) = normalize(mix(_e567, normalize(vec3<f32>(-(_e569), 1f, -(_e572))), vec3(_e576)));
    }
    let _e580 = snow;
    if (_e580 > 0f) {
        let _e582 = up_1;
        let _e584 = snow;
        let _e587 = snow;
        let _e590 = pattern;
        let _e593 = world_1;
        param_146 = (_e593.xz * 9.1f);
        let _e596 = noise2_u0028_vf2_u003b((&param_146));
        lying = (smoothstep(0.35f, 0.8f, _e582) * smoothstep(((1f - _e584) - 0.1f), ((1f - _e587) + 0.1f), ((1f - (0.5f * _e590)) - (0.5f * _e596))));
        let _e601 = (*base_4);
        let _e602 = lying;
        (*base_4) = mix(_e601, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e602));
        let _e605 = (*metallic_3);
        let _e606 = lying;
        (*metallic_3) = mix(_e605, 0f, _e606);
        let _e608 = (*roughness_5);
        let _e609 = lying;
        (*roughness_5) = mix(_e608, 0.7f, _e609);
        let _e611 = (*ao_2);
        let _e612 = lying;
        (*ao_2) = mix(_e611, 1f, _e612);
        let _e614 = (*n_14);
        let _e615 = (*geometric);
        let _e616 = lying;
        (*n_14) = normalize(mix(_e614, _e615, vec3(_e616)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_15: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_19: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;

    let _e394 = world_1;
    let _e395 = dpdx(_e394);
    dx = _e395;
    let _e396 = world_1;
    let _e397 = dpdy(_e396);
    dy = _e397;
    let _e398 = coord_1;
    let _e399 = dpdx(_e398);
    uvX = _e399;
    let _e400 = coord_1;
    let _e401 = dpdy(_e400);
    uvY = _e401;
    let _e403 = uvX[0u];
    let _e405 = uvY[1u];
    let _e408 = uvX[1u];
    let _e410 = uvY[0u];
    det_1 = ((_e403 * _e405) - (_e408 * _e410));
    let _e413 = det_1;
    let _e414 = det_1;
    let _e416 = uvX;
    let _e417 = uvX;
    let _e420 = uvY;
    let _e421 = uvY;
    if ((_e413 * _e414) <= ((0.0000000001f * dot(_e416, _e417)) * dot(_e420, _e421))) {
        let _e425 = (*n_15);
        return _e425;
    }
    let _e426 = dx;
    let _e428 = uvY[1u];
    let _e430 = dy;
    let _e432 = uvX[1u];
    let _e435 = det_1;
    du = (((_e426 * _e428) - (_e430 * _e432)) * sign(_e435));
    let _e438 = dy;
    let _e440 = uvX[0u];
    let _e442 = dx;
    let _e444 = uvY[0u];
    let _e447 = det_1;
    dv = (((_e438 * _e440) - (_e442 * _e444)) * sign(_e447));
    let _e450 = du;
    let _e451 = (*n_15);
    let _e452 = (*n_15);
    let _e453 = du;
    tangent = (_e450 - (_e451 * dot(_e452, _e453)));
    let _e457 = tangent;
    let _e458 = tangent;
    let _e460 = du;
    let _e461 = du;
    if (dot(_e457, _e458) <= (0.0000000001f * dot(_e460, _e461))) {
        let _e465 = (*n_15);
        return _e465;
    }
    let _e466 = tangent;
    tangent = normalize(_e466);
    let _e468 = (*n_15);
    let _e469 = tangent;
    bitangent = cross(_e468, _e469);
    let _e471 = bitangent;
    let _e472 = dv;
    handedness = dot(_e471, _e472);
    let _e474 = handedness;
    let _e475 = handedness;
    let _e477 = dv;
    let _e478 = dv;
    if ((_e474 * _e475) <= (0.0000000001f * dot(_e477, _e478))) {
        let _e482 = (*n_15);
        return _e482;
    }
    let _e483 = (*sampleRGB);
    local_19 = ((_e483 * 2f) - vec3(1f));
    let _e489 = unnamed_1.emissionNormal[3u];
    let _e490 = local_19;
    let _e492 = (_e490.xy * _e489);
    local_19[0u] = _e492.x;
    local_19[1u] = _e492.y;
    let _e497 = tangent;
    let _e499 = local_19[0u];
    let _e501 = bitangent;
    let _e502 = handedness;
    let _e506 = local_19[1u];
    let _e509 = (*n_15);
    let _e511 = local_19[2u];
    param_147 = (((_e497 * _e499) + ((_e501 * sign(_e502)) * _e506)) + (_e509 * _e511));
    let _e514 = (*n_15);
    param_148 = _e514;
    let _e515 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    return _e515;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_2: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: f32;
    var param_159: f32;
    var param_160: f32;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var l_5: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec2<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var param_175: f32;
    var param_176: f32;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_20: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_180: i32;
    var entry: vec2<f32>;
    var local_21: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_181: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_182: i32;
    var intensity_1: vec4<f32>;
    var param_183: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_184: i32;
    var settings_1: vec4<f32>;
    var param_185: i32;
    var angle: f32;
    var param_186: i32;
    var param_187: bool;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: f32;
    var param_191: f32;
    var param_192: vec3<f32>;
    var param_193: f32;
    var param_194: f32;
    var param_195: f32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var param_201: f32;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: f32;
    var param_208: f32;
    var param_209: vec3<f32>;
    var view_1: i32;
    var param_210: i32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var radiance: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var phi_5796_: bool;
    var phi_5862_: bool;
    var phi_5870_: bool;
    var phi_5876_: bool;

    let _e508 = unnamed_1.baseFactor;
    let _e509 = albedo_1;
    base_5 = (_e508 * _e509);
    let _e512 = unnamed_1.emissionNormal;
    emission = _e512.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e514 = surfaceNormal_1;
    param_149 = _e514;
    param_150 = vec3<f32>(0f, 1f, 0f);
    let _e515 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
    n_16 = _e515;
    let _e516 = world_1;
    let _e517 = dpdx(_e516);
    dpdx_4 = _e517;
    let _e518 = world_1;
    let _e519 = dpdy(_e518);
    dpdy_4 = _e519;
    let _e521 = gl_FragCoord_1[2u];
    let _e522 = dpdx(_e521);
    let _e524 = gl_FragCoord_1[2u];
    let _e525 = dpdy(_e524);
    depthSlope_2 = vec2<f32>(_e522, _e525);
    let _e528 = metalRoughOcclusion[3u];
    if (_e528 > 0.5f) {
        let _e530 = mapRegion;
        tile_2 = (_e530.zw * 0.5f);
        let _e533 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e533)));
        let _e538 = mapRegion;
        let _e540 = coord_1;
        let _e541 = tile_2;
        let _e543 = edge_3;
        let _e544 = edge_3;
        let _e545 = tile_2;
        let _e546 = edge_3;
        uv_7 = (_e538.xy + clamp((_e540 * _e541), _e543, max(_e544, (_e545 - _e546))));
        let _e551 = uv_7;
        let _e552 = textureSample(atlasTexture, atlasSampler, _e551);
        colorMap = _e552;
        let _e553 = colorMap;
        param_151 = _e553.xyz;
        let _e555 = srgbToLinear_u0028_vf3_u003b((&param_151));
        let _e557 = colorMap[3u];
        let _e562 = base_5;
        base_5 = (_e562 * vec4<f32>(_e555.x, _e555.y, _e555.z, _e557));
        let _e564 = uv_7;
        let _e566 = tile_2[0u];
        let _e569 = textureSample(atlasTexture, atlasSampler, (_e564 + vec2<f32>(_e566, 0f)));
        let _e570 = n_16;
        param_152 = _e570;
        param_153 = _e569.xyz;
        let _e572 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_152), (&param_153));
        n_16 = _e572;
        let _e573 = uv_7;
        let _e575 = tile_2[1u];
        let _e578 = textureSample(atlasTexture, atlasSampler, (_e573 + vec2<f32>(0f, _e575)));
        orm = _e578.xyz;
        let _e580 = uv_7;
        let _e581 = tile_2;
        let _e583 = textureSample(atlasTexture, atlasSampler, (_e580 + _e581));
        param_154 = _e583.xyz;
        let _e585 = srgbToLinear_u0028_vf3_u003b((&param_154));
        let _e586 = emission;
        emission = (_e586 * _e585);
    }
    let _e589 = metalRoughOcclusion[0u];
    let _e591 = orm[2u];
    metallic_4 = clamp((_e589 * _e591), 0f, 1f);
    let _e595 = metalRoughOcclusion[1u];
    let _e597 = orm[1u];
    roughness_6 = clamp((_e595 * _e597), 0.045f, 1f);
    let _e601 = orm[0u];
    let _e603 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e601, _e603);
    let _e608 = unnamed.weatherData[1i][3u];
    let _e609 = (_e608 > 0f);
    phi_5796_ = _e609;
    if !(_e609) {
        let _e613 = unnamed.weatherData[0i];
        let _e616 = unnamed.weatherData[0i];
        let _e621 = unnamed.weatherData[1i][0u];
        let _e626 = unnamed.weatherData[1i][1u];
        phi_5796_ = (((dot(_e613, _e616) + _e621) + _e626) > 0f);
    }
    let _e630 = phi_5796_;
    weather = _e630;
    if NO_WEATHER {
        weather = false;
    }
    let _e631 = weather;
    if _e631 {
        let _e632 = base_5;
        b_3 = _e632.xyz;
        let _e634 = surfaceNormal_1;
        param_155 = _e634;
        param_156 = vec3<f32>(0f, 1f, 0f);
        let _e635 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
        let _e636 = b_3;
        param_157 = _e636;
        let _e637 = metallic_4;
        param_158 = _e637;
        let _e638 = roughness_6;
        param_159 = _e638;
        let _e639 = ao_3;
        param_160 = _e639;
        let _e640 = n_16;
        param_161 = _e640;
        param_162 = _e635;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_157), (&param_158), (&param_159), (&param_160), (&param_161), (&param_162));
        let _e641 = param_157;
        b_3 = _e641;
        let _e642 = param_158;
        metallic_4 = _e642;
        let _e643 = param_159;
        roughness_6 = _e643;
        let _e644 = param_160;
        ao_3 = _e644;
        let _e645 = param_161;
        n_16 = _e645;
        let _e646 = b_3;
        base_5[0u] = _e646.x;
        base_5[1u] = _e646.y;
        base_5[2u] = _e646.z;
    }
    let _e653 = base_5;
    shadedBase = _e653.xyz;
    let _e656 = unnamed_1.camera;
    let _e658 = world_1;
    param_163 = (_e656.xyz - _e658);
    let _e660 = n_16;
    param_164 = _e660;
    let _e661 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_163), (&param_164));
    v_9 = _e661;
    let _e663 = unnamed_1.sun;
    param_165 = _e663.xyz;
    param_166 = vec3<f32>(0f, 0f, 0f);
    let _e665 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    l_5 = _e665;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5862_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e669 = unnamed.cascadeView[3u];
        phi_5862_ = (_e669 < 0.5f);
    }
    let _e672 = phi_5862_;
    phi_5870_ = _e672;
    if !(_e672) {
        let _e674 = n_16;
        let _e675 = l_5;
        phi_5870_ = (dot(_e674, _e675) > 0f);
    }
    let _e679 = phi_5870_;
    phi_5876_ = _e679;
    if !(_e679) {
        let _e681 = debugView_u0028_();
        phi_5876_ = (_e681 == 9i);
    }
    let _e684 = phi_5876_;
    if _e684 {
        let _e685 = surfaceNormal_1;
        param_167 = _e685;
        let _e686 = n_16;
        param_168 = _e686;
        let _e687 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_167), (&param_168));
        param_169 = _e687;
        let _e688 = dpdx_4;
        param_170 = _e688;
        let _e689 = dpdy_4;
        param_171 = _e689;
        let _e690 = depthSlope_2;
        param_172 = _e690;
        let _e691 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_169), (&param_170), (&param_171), (&param_172));
        shadow_1 = _e691;
        let _e692 = shadow_1;
        if (_e692 > 0f) {
            let _e696 = unnamed.skyLight[0i];
            let _e698 = shadedBase;
            param_173 = _e698;
            let _e699 = metallic_4;
            param_174 = _e699;
            let _e700 = roughness_6;
            param_175 = _e700;
            param_176 = 1f;
            let _e701 = n_16;
            param_177 = _e701;
            let _e702 = v_9;
            param_178 = _e702;
            let _e703 = l_5;
            param_179 = _e703;
            let _e704 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_173), (&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179));
            let _e706 = shadow_1;
            direct_1 = ((_e696.xyz * _e704) * _e706);
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e711 = unnamed.localLights[0i][0u];
    clustered = (_e711 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e713 = clustered;
    if _e713 {
        let _e716 = unnamed.localLights[1i];
        grid_3 = _e716;
        let _e719 = unnamed.localLights[2i];
        slices = _e719;
        let _e720 = screenPosition;
        let _e723 = screenPosition[2u];
        ndc_7 = (_e720.xy / vec2(_e723));
        let _e726 = ndc_7;
        let _e730 = grid_3;
        let _e734 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e726 * 0.5f) + vec2(0.5f)) * _e730.xy)), vec2<f32>(0f, 0f), (_e734.xy - vec2(1f))));
        let _e740 = world_1;
        let _e742 = unnamed_1.camera;
        range_1 = length((_e740 - _e742.xyz));
        let _e746 = range_1;
        let _e748 = slices[0u];
        if (_e746 <= _e748) {
            local_20 = 0i;
        } else {
            let _e750 = range_1;
            let _e752 = slices[0u];
            let _e756 = slices[1u];
            local_20 = i32(floor((log((_e750 / _e752)) * _e756)));
        }
        let _e760 = local_20;
        slice = _e760;
        let _e761 = slice;
        let _e763 = grid_3[2u];
        if (_e761 < i32(_e763)) {
            let _e766 = slice;
            let _e768 = grid_3[1u];
            let _e772 = tile_3[1u];
            let _e775 = grid_3[0u];
            let _e779 = tile_3[0u];
            cluster = ((((_e766 * i32(_e768)) + _e772) * i32(_e775)) + _e779);
            let _e782 = grid_3[3u];
            let _e784 = cluster;
            param_180 = (i32(_e782) + (_e784 / 2i));
            let _e787 = lightTexel_u0028_i1_u003b((&param_180));
            ranges = _e787;
            let _e788 = cluster;
            if ((_e788 & 1i) == 0i) {
                let _e791 = ranges;
                local_21 = _e791.xy;
            } else {
                let _e793 = ranges;
                local_21 = _e793.zw;
            }
            let _e795 = local_21;
            entry = _e795;
            let _e797 = entry[0u];
            first_2 = i32(_e797);
            let _e800 = entry[1u];
            count_4 = i32(_e800);
        }
    }
    k_3 = 0i;
    loop {
        let _e802 = k_3;
        let _e803 = count_4;
        if (_e802 < _e803) {
            let _e805 = first_2;
            let _e806 = k_3;
            item = (_e805 + _e806);
            let _e811 = unnamed.localLights[2i][2u];
            let _e813 = item;
            param_181 = (i32(_e811) + (_e813 / 4i));
            let _e816 = lightTexel_u0028_i1_u003b((&param_181));
            let _e817 = item;
            let _e818 = (_e817 & 3i);
            i_7 = i32(select(select(select(_e816[0i], _e816[1i], (1i == _e818)), _e816[2i], (2i == _e818)), _e816[3i], (3i == _e818)));
            let _e834 = i_7;
            offset_13 = (4i * _e834);
            let _e836 = offset_13;
            param_182 = _e836;
            let _e837 = lightTexel_u0028_i1_u003b((&param_182));
            source = _e837;
            let _e838 = offset_13;
            param_183 = (_e838 + 1i);
            let _e840 = lightTexel_u0028_i1_u003b((&param_183));
            intensity_1 = _e840;
            let _e841 = intensity_1;
            if !(any((_e841.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e846 = source;
            let _e848 = world_1;
            delta_1 = (_e846.xyz - _e848);
            let _e850 = delta_1;
            let _e851 = delta_1;
            d2_ = dot(_e850, _e851);
            let _e854 = source[3u];
            let _e856 = source[3u];
            r2_ = (_e854 * _e856);
            let _e858 = d2_;
            let _e860 = d2_;
            let _e861 = r2_;
            if ((_e858 <= 0.00000000000000000001f) || (_e860 >= _e861)) {
                continue;
            }
            let _e864 = delta_1;
            let _e865 = d2_;
            toward = (_e864 * inverseSqrt(_e865));
            let _e868 = n_16;
            let _e869 = toward;
            if (dot(_e868, _e869) <= 0f) {
                continue;
            }
            let _e872 = d2_;
            let _e873 = r2_;
            ratio = (_e872 / _e873);
            let _e875 = ratio;
            let _e876 = ratio;
            cutoff = max(0f, (1f - (_e875 * _e876)));
            let _e880 = cutoff;
            let _e881 = cutoff;
            let _e883 = d2_;
            attenuation = ((_e880 * _e881) / max(_e883, 0.0001f));
            let _e887 = intensity_1[3u];
            spot_1 = (_e887 > 0.5f);
            let _e889 = offset_13;
            param_184 = (_e889 + 2i);
            let _e891 = lightTexel_u0028_i1_u003b((&param_184));
            cone = _e891;
            let _e892 = offset_13;
            param_185 = (_e892 + 3i);
            let _e894 = lightTexel_u0028_i1_u003b((&param_185));
            settings_1 = _e894;
            let _e895 = spot_1;
            if _e895 {
                let _e896 = cone;
                let _e898 = toward;
                angle = dot(_e896.xyz, -(_e898));
                let _e901 = angle;
                let _e903 = cone[3u];
                if (_e901 <= _e903) {
                    continue;
                }
                let _e906 = settings_1[0u];
                let _e908 = cone[3u];
                if (_e906 > _e908) {
                    let _e911 = cone[3u];
                    let _e913 = settings_1[0u];
                    let _e914 = angle;
                    let _e916 = attenuation;
                    attenuation = (_e916 * smoothstep(_e911, _e913, _e914));
                }
            }
            let _e919 = settings_1[1u];
            if (_e919 > 0.5f) {
                let _e922 = settings_1[1u];
                let _e925 = d2_;
                param_186 = (i32(_e922) - 1i);
                let _e927 = spot_1;
                param_187 = _e927;
                let _e928 = source;
                param_188 = _e928.xyz;
                let _e930 = toward;
                param_189 = _e930;
                param_190 = sqrt(_e925);
                let _e932 = cone[3u];
                param_191 = _e932;
                let _e933 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
                let _e934 = attenuation;
                attenuation = (_e934 * _e933);
            }
            let _e936 = shadedBase;
            param_192 = _e936;
            let _e937 = metallic_4;
            param_193 = _e937;
            let _e938 = roughness_6;
            param_194 = _e938;
            let _e940 = settings_1[3u];
            param_195 = _e940;
            let _e941 = n_16;
            param_196 = _e941;
            let _e942 = v_9;
            param_197 = _e942;
            let _e943 = toward;
            param_198 = _e943;
            let _e944 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
            let _e945 = intensity_1;
            let _e948 = attenuation;
            let _e951 = direct_1;
            direct_1 = (_e951 + ((_e944 * _e945.xyz) * (_e948 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e953 = k_3;
            k_3 = (_e953 + 1i);
        }
    }
    let _e955 = shadedBase;
    param_199 = _e955;
    let _e956 = metallic_4;
    param_200 = _e956;
    let _e957 = roughness_6;
    param_201 = _e957;
    let _e958 = ao_3;
    param_202 = _e958;
    let _e959 = n_16;
    param_203 = _e959;
    let _e960 = v_9;
    param_204 = _e960;
    let _e961 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204), (&param_205));
    let _e962 = param_205;
    reflection_2 = _e962;
    ambient_1 = _e961;
    let _e963 = shadedBase;
    param_206 = _e963;
    let _e964 = metallic_4;
    param_207 = _e964;
    let _e965 = ao_3;
    param_208 = _e965;
    let _e966 = n_16;
    param_209 = _e966;
    let _e967 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_206), (&param_207), (&param_208), (&param_209));
    flash_1 = _e967;
    let _e968 = debugView_u0028_();
    view_1 = _e968;
    let _e969 = view_1;
    if (_e969 != 0i) {
        let _e971 = direct_1;
        let _e972 = flash_1;
        let _e976 = unnamed_1.sun[3u];
        let _e978 = ambient_1;
        let _e979 = reflection_2;
        let _e983 = unnamed_1.sun[3u];
        let _e985 = reflection_2;
        let _e988 = unnamed_1.sun[3u];
        let _e990 = view_1;
        param_210 = _e990;
        let _e991 = base_5;
        param_211 = _e991.xyz;
        let _e993 = n_16;
        param_212 = _e993;
        let _e994 = roughness_6;
        param_213 = _e994;
        param_214 = ((_e971 + _e972) * _e976);
        param_215 = ((_e978 - _e979) * _e983);
        param_216 = (_e985 * _e988);
        let _e995 = shadow_1;
        param_217 = _e995;
        let _e996 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
        return _e996;
    }
    let _e997 = flash_1;
    let _e998 = ambient_1;
    ambient_1 = (_e998 + _e997);
    let _e1000 = direct_1;
    let _e1001 = ambient_1;
    let _e1003 = emission;
    param_218 = ((_e1000 + _e1001) + _e1003);
    let _e1005 = applyHaze_u0028_vf3_u003b((&param_218));
    let _e1008 = unnamed_1.sun[3u];
    radiance = (_e1005 * _e1008);
    let _e1011 = surfaceMode[1u];
    if (_e1011 > 0.5f) {
        let _e1013 = radiance;
        let _e1016 = clamp(_e1013, vec3(0f), vec3(65504f));
        let _e1018 = base_5[3u];
        return vec4<f32>(_e1016.x, _e1016.y, _e1016.z, _e1018);
    }
    let _e1023 = radiance;
    param_219 = _e1023;
    let _e1024 = linearToSrgb_u0028_vf3_u003b((&param_219));
    let _e1026 = base_5[3u];
    return vec4<f32>(_e1024.x, _e1024.y, _e1024.z, _e1026);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_22: vec4<f32>;
    var param_220: vec3<f32>;
    var param_221: f32;
    var param_222: vec3<f32>;
    var param_223: vec2<f32>;
    var local_23: vec4<f32>;
    var param_224: i32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: f32;
    var base_6: vec4<f32>;
    var n_17: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec2<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: i32;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: f32;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_247: vec2<f32>;
    var mottling: f32;
    var param_248: vec2<f32>;
    var local_24: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_249: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_250: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_251: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_252: f32;
    var param_253: f32;
    var param_254: vec3<f32>;
    var param_255: vec2<f32>;
    var phi_6833_: bool;

    let _e452 = gl_FragCoord_1;
    let _e455 = unnamed_1.pixelToNdc;
    let _e459 = unnamed_1.pixelToNdc;
    let _e461 = ((_e452.xy * _e455.xy) + _e459.zw);
    let _e464 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e461.x, _e461.y, 1f, _e464);
    let _e469 = unnamed_1.drawMaterial;
    surfaceMode = _e469;
    let _e471 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e471;
    let _e473 = unnamed_1.drawRegion;
    mapRegion = _e473;
    let _e475 = surfaceMode[0u];
    kind = _e475;
    let _e476 = kind;
    if (_e476 == 8f) {
        let _e478 = physicalColor_u0028_();
        pixel = _e478;
        let _e479 = debugView_u0028_();
        if (_e479 == 0i) {
            let _e481 = softEdge_u0028_();
            let _e483 = pixel[3u];
            pixel[3u] = (_e483 * _e481);
        }
        return;
    }
    let _e486 = world_1;
    let _e488 = unnamed_1.camera;
    path_1 = (_e486 - _e488.xyz);
    let _e491 = path_1;
    dist_1 = max(0.001f, length(_e491));
    let _e494 = path_1;
    let _e495 = dist_1;
    ray_1 = (_e494 / vec3(_e495));
    let _e498 = ray_1;
    let _e500 = unnamed_1.sun;
    light_6 = max(0f, dot(_e498, _e500.xyz));
    let _e504 = screenPosition;
    let _e507 = screenPosition[2u];
    ndc_8 = (_e504.xy / vec2(_e507));
    let _e510 = debugView_u0028_();
    view_2 = _e510;
    let _e511 = kind;
    if (_e511 == 7f) {
        let _e513 = view_2;
        if (_e513 == 0i) {
            let _e515 = ray_1;
            param_220 = _e515;
            let _e516 = light_6;
            param_221 = _e516;
            let _e517 = sky_u0028_vf3_u003b_f1_u003b((&param_220), (&param_221));
            param_222 = _e517;
            let _e518 = ndc_8;
            param_223 = _e518;
            let _e519 = grade_u0028_vf3_u003b_vf2_u003b((&param_222), (&param_223));
            local_22 = vec4<f32>(_e519.x, _e519.y, _e519.z, 1f);
        } else {
            let _e524 = view_2;
            let _e526 = view_2;
            if ((_e524 == 5i) || (_e526 > 9i)) {
                let _e529 = view_2;
                param_224 = _e529;
                param_225 = vec3<f32>(0f, 0f, 0f);
                param_226 = vec3<f32>(0f, 0f, 0f);
                param_227 = 1f;
                param_228 = vec3<f32>(0f, 0f, 0f);
                param_229 = vec3<f32>(0f, 0f, 0f);
                param_230 = vec3<f32>(0f, 0f, 0f);
                param_231 = 1f;
                let _e530 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230), (&param_231));
                local_23 = _e530;
            } else {
                local_23 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e531 = local_23;
            local_22 = _e531;
        }
        let _e532 = local_22;
        pixel = _e532;
        return;
    }
    let _e533 = albedo_1;
    let _e534 = coord_1;
    let _e535 = textureSample(atlasTexture, atlasSampler, _e534);
    base_6 = (_e533 * _e535);
    let _e537 = surfaceNormal_1;
    n_17 = normalize(_e537);
    let _e540 = unnamed_1.sun;
    let _e542 = ray_1;
    h_4 = normalize((_e540.xyz - _e542));
    let _e545 = base_6;
    rgb = _e545.xyz;
    let _e547 = world_1;
    let _e548 = dpdx(_e547);
    let _e549 = world_1;
    let _e550 = dpdy(_e549);
    let _e552 = gl_FragCoord_1[2u];
    let _e553 = dpdx(_e552);
    let _e555 = gl_FragCoord_1[2u];
    let _e556 = dpdy(_e555);
    let _e558 = n_17;
    param_232 = _e558;
    param_233 = _e548;
    param_234 = _e550;
    param_235 = vec2<f32>(_e553, _e556);
    let _e559 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_232), (&param_233), (&param_234), (&param_235));
    shadow_2 = _e559;
    let _e560 = n_17;
    let _e562 = unnamed_1.sun;
    daylight = max(0f, dot(_e560, _e562.xyz));
    let _e566 = view_2;
    if (_e566 != 0i) {
        let _e569 = n_17[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e569))));
        let _e574 = rgb;
        param_236 = _e574;
        let _e575 = srgbToLinear_u0028_vf3_u003b((&param_236));
        let _e576 = rgb;
        let _e578 = daylight;
        let _e580 = shadow_2;
        param_237 = clamp((((_e576 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e578) * _e580), vec3(0f), vec3(1f));
        let _e585 = srgbToLinear_u0028_vf3_u003b((&param_237));
        let _e586 = rgb;
        let _e587 = skyTerm;
        param_238 = clamp((_e586 * _e587), vec3(0f), vec3(1f));
        let _e592 = srgbToLinear_u0028_vf3_u003b((&param_238));
        let _e593 = view_2;
        param_239 = _e593;
        param_240 = _e575;
        let _e594 = n_17;
        param_241 = _e594;
        param_242 = 1f;
        param_243 = _e585;
        param_244 = _e592;
        param_245 = vec3<f32>(0f, 0f, 0f);
        let _e595 = shadow_2;
        param_246 = _e595;
        let _e596 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246));
        pixel = _e596;
        return;
    }
    let _e599 = unnamed_1.camera[3u];
    time_3 = _e599;
    let _e600 = world_1;
    let _e603 = world_1[1u];
    plane_13 = (_e600.xz + (vec2<f32>(0.371f, 1.033f) * _e603));
    let _e606 = plane_13;
    param_247 = floor((_e606 * 24f));
    let _e609 = hash21_u0028_vf2_u003b((&param_247));
    detail = (_e609 - 0.5f);
    let _e611 = plane_13;
    param_248 = (_e611 * 2.4f);
    let _e613 = noise2_u0028_vf2_u003b((&param_248));
    mottling = (_e613 - 0.5f);
    let _e615 = detail;
    let _e618 = mottling;
    local_24 = ((1f + (0.094f * _e615)) + (0.115f * _e618));
    let _e621 = world_1;
    let _e623 = unnamed_1.drawFlash;
    flashDist = length((_e621 - _e623.xyz));
    let _e629 = unnamed_1.drawFlash[3u];
    let _e630 = flashDist;
    let _e631 = flashDist;
    heat = (_e629 / (1f + ((_e630 * _e631) * 0.11f)));
    let _e636 = kind;
    if (_e636 == 2f) {
        let _e638 = world_1;
        p_15 = _e638.xz;
        let _e640 = p_15;
        let _e642 = time_3;
        let _e644 = time_3;
        param_249 = ((_e640 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e642 * 0.55f), (_e644 * 0.87f)));
        let _e648 = noise2_u0028_vf2_u003b((&param_249));
        wave_1 = _e648;
        let _e650 = p_15[1u];
        let _e653 = p_15[0u];
        let _e656 = time_3;
        swell = sin((((_e650 * 5f) + (_e653 * 2.1f)) + (_e656 * 2.4f)));
        let _e660 = swell;
        let _e662 = wave_1;
        let _e666 = wave_1;
        let _e669 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e660) + (0.14f * (_e662 - 0.5f))), 1f, ((0.21f * (_e666 - 0.5f)) + (0.038f * _e669))));
        let _e674 = ray_1;
        let _e675 = wn;
        r_4 = reflect(_e674, _e675);
        let _e677 = wn;
        let _e678 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e677, -(_e678)), 0f, 1f)), 3f)));
        let _e686 = r_4;
        let _e688 = unnamed_1.sun;
        glint = pow(max(dot(_e686, _e688.xyz), 0f), 138f);
        let _e693 = rgb;
        let _e694 = wave_1;
        let _e699 = unnamed_1.fog;
        let _e702 = r_4[1u];
        let _e707 = fresnel;
        c_10 = mix((_e693 * (0.63f + (_e694 * 0.17f))), mix(_e699.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e702 * 1.9f), 0f, 1f))), vec3(_e707));
        let _e710 = c_10;
        let _e711 = shadow_2;
        let _e715 = glint;
        let _e717 = light_6;
        let _e722 = shadow_2;
        c_10 = ((_e710 * (0.55f + (0.45f * _e711))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e715 * 2.1f) + (0.22f * pow(_e717, 9f)))) * _e722));
    } else {
        let _e725 = kind;
        if (_e725 == 3f) {
            let _e727 = rgb;
            c_10 = ((_e727 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e730 = kind;
            if (_e730 == 5f) {
                let _e732 = rgb;
                let _e733 = shadow_2;
                let _e737 = heat;
                c_10 = ((_e732 * (0.76f + (0.24f * _e733))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e737) * 0.93f));
            } else {
                let _e741 = kind;
                if (_e741 == 6f) {
                    let _e743 = plane_13;
                    param_250 = (_e743 * vec2<f32>(3f, 29f));
                    let _e745 = noise2_u0028_vf2_u003b((&param_250));
                    let _e748 = local_24;
                    local_24 = (_e748 + (0.13f * (_e745 - 0.5f)));
                }
                let _e751 = n_17[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e751))));
                let _e757 = world_1[1u];
                let _e761 = ambient_2;
                ambient_2 = (_e761 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e757))));
                let _e763 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e763);
                let _e765 = kind;
                if (_e765 == 1f) {
                    let _e767 = light_6;
                    let _e770 = direct_2;
                    direct_2 = (_e770 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e767, 3.5f)));
                    let _e772 = ambient_2;
                    ambient_2 = (_e772 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e774 = ray_1;
                let _e776 = n_17;
                let _e780 = dist_1;
                let _e784 = ambient_2;
                ambient_2 = (_e784 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e774), _e776), 0f)) * (1f - smoothstep(1f, 8f, _e780))));
                let _e786 = rgb;
                let _e787 = ambient_2;
                let _e788 = shadow_2;
                let _e789 = direct_2;
                let _e793 = local_24;
                c_10 = ((_e786 * (_e787 + (_e789 * _e788))) * _e793);
                let _e795 = kind;
                let _e796 = (_e795 == 4f);
                phi_6833_ = _e796;
                if _e796 {
                    let _e798 = n_17[1u];
                    phi_6833_ = (_e798 > 0.8f);
                }
                let _e801 = phi_6833_;
                if _e801 {
                    let _e802 = world_1;
                    param_251 = (_e802.xz * 0.54f);
                    let _e805 = noise2_u0028_vf2_u003b((&param_251));
                    let _e806 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e805 + (_e806 * 0.16f)));
                    let _e810 = n_17;
                    let _e811 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e810, _e811)))), 3f);
                    let _e817 = wet_1;
                    let _e820 = c_10;
                    c_10 = (_e820 * (1f - (0.23f * _e817)));
                    let _e822 = wet_1;
                    let _e824 = sheen;
                    let _e826 = detail;
                    let _e830 = c_10;
                    c_10 = (_e830 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e822) * _e824) * (0.75f + (_e826 * 0.32f))));
                    let _e832 = shadow_2;
                    let _e834 = n_17;
                    let _e835 = h_4;
                    let _e837 = mottling;
                    let _e843 = wet_1;
                    let _e847 = c_10;
                    c_10 = (_e847 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e832) * pow(max((dot(_e834, _e835) + (0.022f * _e837)), 0f), 74f)) * (0.1f + (0.64f * _e843))));
                }
                let _e849 = heat;
                let _e850 = rgb;
                let _e854 = c_10;
                c_10 = (_e854 + (((_e850 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e849) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e856 = shadow_2;
                let _e858 = ray_1;
                let _e859 = n_17;
                let _e866 = light_6;
                let _e868 = c_10;
                c_10 = (_e868 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e856) * pow(max((1f - abs(dot(_e858, _e859))), 0f), 3f)) * _e866));
            }
        }
    }
    let _e872 = unnamed_1.fog[3u];
    let _e874 = dist_1;
    let _e879 = world_1[1u];
    air_1 = (1f - exp(((-(_e872) * max(0f, (_e874 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e879 * 0.05f)), 0f, 1f))))));
    let _e888 = light_6;
    param_252 = _e888;
    let _e889 = hazeColor_u0028_f1_u003b((&param_252));
    airColor_1 = _e889;
    let _e890 = c_10;
    let _e891 = airColor_1;
    let _e892 = air_1;
    c_10 = mix(_e890, _e891, vec3(_e892));
    let _e895 = light_6;
    param_253 = _e895;
    let _e896 = hazeGlow_u0028_f1_u003b((&param_253));
    let _e897 = air_1;
    let _e900 = c_10;
    c_10 = (_e900 + (_e896 * (_e897 + 0.055f)));
    let _e902 = c_10;
    param_254 = _e902;
    let _e903 = ndc_8;
    param_255 = _e903;
    let _e904 = grade_u0028_vf3_u003b_vf2_u003b((&param_254), (&param_255));
    let _e906 = base_6[3u];
    let _e907 = softEdge_u0028_();
    pixel = vec4<f32>(_e904.x, _e904.y, _e904.z, (_e906 * _e907));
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
