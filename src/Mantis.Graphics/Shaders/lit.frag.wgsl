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
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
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
    let _e383 = unnamed.hazeColors[1i];
    let _e385 = (*light);
    let _e388 = (*light);
    return (_e383.xyz * ((0.42f * pow(_e385, 38f)) + (0.29f * pow(_e388, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e384 = unnamed_1.sun;
    let _e387 = unnamed_1.sun;
    if (dot(_e384.xyz, _e387.xyz) > 0.00000000000000000001f) {
        let _e391 = (*light_1);
        local = (0.74f * (1f - pow(_e391, 4f)));
    } else {
        local = 0f;
    }
    let _e395 = local;
    away = _e395;
    let _e397 = unnamed_1.fog;
    let _e401 = unnamed.hazeColors[0i];
    let _e403 = away;
    return mix(_e397.xyz, _e401.xyz, vec3(_e403));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e382 = (*p);
    a = fract((_e382.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e386 = a;
    let _e387 = a;
    let _e392 = a;
    a = (_e392 + vec3(dot(_e386, (_e387.yzx + vec3(33.33f)))));
    let _e396 = a[0u];
    let _e398 = a[1u];
    let _e401 = a[2u];
    return fract(((_e396 + _e398) * _e401));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e387 = (*p_1);
    q = floor(_e387);
    let _e389 = (*p_1);
    f = fract(_e389);
    let _e391 = f;
    let _e392 = f;
    let _e394 = f;
    f = ((_e391 * _e392) * (vec2(3f) - (_e394 * 2f)));
    let _e399 = q;
    param = _e399;
    let _e400 = hash21_u0028_vf2_u003b((&param));
    let _e401 = q;
    param_1 = (_e401 + vec2<f32>(1f, 0f));
    let _e403 = hash21_u0028_vf2_u003b((&param_1));
    let _e405 = f[0u];
    let _e407 = q;
    param_2 = (_e407 + vec2<f32>(0f, 1f));
    let _e409 = hash21_u0028_vf2_u003b((&param_2));
    let _e410 = q;
    param_3 = (_e410 + vec2<f32>(1f, 1f));
    let _e412 = hash21_u0028_vf2_u003b((&param_3));
    let _e414 = f[0u];
    let _e417 = f[1u];
    return mix(mix(_e400, _e403, _e405), mix(_e409, _e412, _e414), _e417);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e381 = (*c);
    let _e387 = (*c);
    let _e390 = (*c);
    return select(pow(((_e381 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e387 / vec3(12.92f)), (_e390 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1340_: bool;
    var phi_1386_: bool;
    var phi_1518_: bool;
    var phi_1525_: bool;

    let _e413 = unnamed.cascadeSettings[2u];
    reach = _e413;
    let _e414 = reach;
    let _e416 = (NO_CONTACT_SHADOWS || (_e414 <= 0f));
    phi_1340_ = _e416;
    if !(_e416) {
        let _e418 = (*n);
        let _e419 = (*l);
        phi_1340_ = (dot(_e418, _e419) <= 0f);
    }
    let _e423 = phi_1340_;
    if _e423 {
        return 1f;
    }
    let _e424 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e424));
    let _e428 = unnamed.cameraViewProjection;
    let _e429 = (*p_2);
    origin = (_e428 * vec4<f32>(_e429.x, _e429.y, _e429.z, 1f));
    let _e436 = unnamed.cameraViewProjection;
    let _e437 = (*l);
    let _e438 = reach;
    let _e439 = (_e437 * _e438);
    delta = (_e436 * vec4<f32>(_e439.x, _e439.y, _e439.z, 0f));
    let _e445 = origin;
    let _e446 = delta;
    end = (_e445 + _e446);
    let _e449 = origin[3u];
    let _e450 = (_e449 <= 0f);
    phi_1386_ = _e450;
    if !(_e450) {
        let _e453 = end[3u];
        phi_1386_ = (_e453 <= 0f);
    }
    let _e456 = phi_1386_;
    if _e456 {
        return 1f;
    }
    let _e457 = origin;
    let _e460 = origin[3u];
    screen = (_e457.xy / vec2(_e460));
    let _e463 = end;
    let _e466 = end[3u];
    let _e469 = screen;
    let _e471 = size;
    pixels = length((((_e463.xy / vec2(_e466)) - _e469) * (_e471 * 0.5f)));
    let _e475 = pixels;
    if (_e475 <= 1f) {
        return 1f;
    }
    let _e477 = pixels;
    weight = smoothstep(1f, 4f, _e477);
    let _e479 = (*dpdx_);
    let _e480 = (*dpdy_);
    plane = cross(_e479, _e480);
    let _e482 = plane;
    let _e483 = plane;
    area = dot(_e482, _e483);
    let _e485 = area;
    if (_e485 > 0.00000000000000000001f) {
        let _e487 = plane;
        let _e488 = area;
        local_1 = (_e487 * inverseSqrt(_e488));
    } else {
        let _e491 = (*n);
        local_1 = _e491;
    }
    let _e492 = local_1;
    plane = _e492;
    let _e493 = plane;
    let _e494 = (*l);
    if (dot(_e493, _e494) < 0f) {
        let _e497 = plane;
        plane = -(_e497);
    }
    let _e499 = reach;
    let _e501 = (*dpdx_);
    let _e503 = (*dpdy_);
    clearance = max((0.01f * _e499), (0.1f * min(length(_e501), length(_e503))));
    let _e508 = origin;
    let _e510 = unnamed.cameraViewProjection;
    let _e511 = plane;
    let _e512 = reach;
    let _e514 = (_e511 * (0.02f * _e512));
    start = (_e508 + (_e510 * vec4<f32>(_e514.x, _e514.y, _e514.z, 0f)));
    k = 1i;
    loop {
        let _e521 = k;
        if (_e521 <= 8i) {
            let _e523 = k;
            t = (f32(_e523) / 8f);
            let _e526 = start;
            let _e527 = delta;
            let _e528 = t;
            clip = (_e526 + (_e527 * _e528));
            let _e532 = clip[3u];
            if (_e532 <= 0f) {
                break;
            }
            let _e534 = clip;
            let _e537 = clip[3u];
            ndc = (_e534.xyz / vec3(_e537));
            let _e540 = ndc;
            let _e544 = any((abs(_e540.xy) > vec2<f32>(1f, 1f)));
            phi_1518_ = _e544;
            if !(_e544) {
                let _e547 = ndc[2u];
                phi_1518_ = (_e547 < 0f);
            }
            let _e550 = phi_1518_;
            phi_1525_ = _e550;
            if !(_e550) {
                let _e553 = ndc[2u];
                phi_1525_ = (_e553 > 1f);
            }
            let _e556 = phi_1525_;
            if _e556 {
                break;
            }
            let _e557 = ndc;
            let _e562 = size;
            let _e564 = size;
            let _e571 = size;
            uv = ((floor(clamp((((_e557.xy * 0.5f) + vec2(0.5f)) * _e562), vec2<f32>(0f, 0f), (_e564 - vec2(1f)))) + vec2(0.5f)) / _e571);
            let _e573 = uv;
            center = ((_e573 * 2f) - vec2(1f));
            let _e578 = uv[1u];
            uv[1u] = (1f - _e578);
            let _e581 = uv;
            let _e582 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e581, 0f);
            d = _e582.x;
            let _e584 = d;
            let _e586 = ndc[2u];
            if (_e584 >= _e586) {
                continue;
            }
            let _e588 = uv;
            let _e589 = size;
            let _e591 = gl_FragCoord_1;
            offset = ((_e588 * _e589) - _e591.xy);
            let _e595 = gl_FragCoord_1[2u];
            let _e596 = (*depthSlope);
            let _e597 = offset;
            expected = (_e595 + dot(_e596, _e597));
            let _e600 = d;
            let _e601 = expected;
            let _e605 = offset[0u];
            let _e609 = offset[1u];
            if (abs((_e600 - _e601)) <= (0.0000004f * ((1f + abs(_e605)) + abs(_e609)))) {
                continue;
            }
            let _e615 = unnamed.cameraInverse;
            let _e616 = center;
            let _e617 = d;
            hit = (_e615 * vec4<f32>(_e616.x, _e616.y, _e617, 1f));
            let _e623 = hit[3u];
            let _e624 = hit;
            let _e627 = (_e624.xyz / vec3(_e623));
            hit[0u] = _e627.x;
            hit[1u] = _e627.y;
            hit[2u] = _e627.z;
            let _e634 = hit;
            let _e636 = (*p_2);
            let _e638 = plane;
            let _e640 = clearance;
            if (dot((_e634.xyz - _e636), _e638) <= _e640) {
                continue;
            }
            let _e642 = (*p_2);
            let _e643 = plane;
            let _e645 = (*l);
            let _e646 = t;
            let _e649 = reach;
            q_1 = (_e642 + (((_e643 * 0.02f) + (_e645 * _e646)) * _e649));
            let _e653 = unnamed_1.camera;
            let _e655 = q_1;
            let _e658 = unnamed_1.camera;
            let _e660 = hit;
            gap = (distance(_e653.xyz, _e655) - distance(_e658.xyz, _e660.xyz));
            let _e664 = gap;
            let _e665 = reach;
            let _e668 = gap;
            let _e669 = reach;
            if ((_e664 > (0.01f * _e665)) && (_e668 < _e669)) {
                let _e672 = k;
                let _e676 = weight;
                return mix(1f, (f32((_e672 - 1i)) / 8f), _e676);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e678 = k;
            k = (_e678 + 1i);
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

    let _e440 = (*i);
    let _e443 = unnamed.cascadeTexels[_e440];
    texel = _e443;
    let _e446 = unnamed.cascadeView[3u];
    count = _e446;
    let _e447 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e447).y);
    let _e453 = unnamed.cascadeSettings[1u];
    let _e454 = texel;
    let _e455 = size_1;
    let _e458 = size_1;
    radius = max((_e453 / (_e454 * _e455)), (1.5f / _e458));
    let _e461 = (*i);
    let _e464 = unnamed.cascadeMatrices[_e461];
    m = _e464;
    let _e465 = m;
    let _e466 = (*p_3);
    let _e467 = (*n_1);
    let _e468 = texel;
    let _e471 = (_e466 + (_e467 * (1.4f * _e468)));
    c_1 = (_e465 * vec4<f32>(_e471.x, _e471.y, _e471.z, 1f));
    let _e477 = m;
    let _e478 = (*dpdx_1);
    ex = (_e477 * vec4<f32>(_e478.x, _e478.y, _e478.z, 0f)).xyz;
    let _e485 = m;
    let _e486 = (*dpdy_1);
    ey = (_e485 * vec4<f32>(_e486.x, _e486.y, _e486.z, 0f)).xyz;
    let _e493 = ex;
    ux = (_e493.xy * 0.5f);
    let _e496 = ey;
    uy = (_e496.xy * 0.5f);
    let _e499 = c_1;
    uv_1 = ((_e499.xy * 0.5f) + vec2(0.5f));
    let _e505 = uv_1[1u];
    uv_1[1u] = (1f - _e505);
    let _e509 = ux[1u];
    ux[1u] = -(_e509);
    let _e513 = uy[1u];
    uy[1u] = -(_e513);
    let _e517 = ux[0u];
    let _e519 = uy[1u];
    let _e522 = ux[1u];
    let _e524 = uy[0u];
    det = ((_e517 * _e519) - (_e522 * _e524));
    let _e527 = det;
    if (abs(_e527) > 0.00000000000001f) {
        let _e531 = ex[2u];
        let _e533 = uy[1u];
        let _e536 = ey[2u];
        let _e538 = ux[1u];
        let _e542 = ey[2u];
        let _e544 = ux[0u];
        let _e547 = ex[2u];
        let _e549 = uy[0u];
        let _e553 = det;
        local_2 = (vec2<f32>(((_e531 * _e533) - (_e536 * _e538)), ((_e542 * _e544) - (_e547 * _e549))) / vec2(_e553));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e556 = local_2;
    slope = _e556;
    let _e557 = radius;
    let _e559 = texel;
    let _e561 = size_1;
    let _e563 = (*i);
    let _e566 = unnamed.cascadeDepths[_e563];
    limit = ((((4f * _e557) * _e559) * _e561) / _e566);
    let _e569 = c_1[2u];
    let _e570 = texel;
    let _e572 = (*i);
    let _e575 = unnamed.cascadeDepths[_e572];
    let _e578 = slope;
    let _e580 = size_1;
    let _e582 = limit;
    z = ((_e569 - ((0.6f * _e570) / _e575)) - min((length(_e578) / _e580), _e582));
    let _e585 = size_1;
    lo = vec2((0.5f / _e585));
    let _e588 = lo;
    hi = (vec2<f32>(1f, 1f) - _e588);
    v = 0f;
    let _e590 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e590);
    let _e592 = uv_1;
    let _e593 = offset_1;
    let _e595 = lo;
    let _e596 = hi;
    q_2 = clamp((_e592 + _e593), _e595, _e596);
    let _e598 = z;
    let _e599 = slope;
    let _e600 = offset_1;
    let _e602 = limit;
    let _e604 = limit;
    plane_1 = (_e598 + clamp(dot(_e599, _e600), -(_e602), _e604));
    let _e607 = plane_1;
    let _e608 = (*i);
    let _e611 = q_2[0u];
    let _e613 = count;
    let _e616 = q_2[1u];
    let _e618 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e608) + _e611) / _e613), _e616), 0f);
    let _e621 = v;
    v = (_e621 + step(_e607, _e618.x));
    let _e623 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e623);
    let _e625 = uv_1;
    let _e626 = offset_2;
    let _e628 = lo;
    let _e629 = hi;
    q_3 = clamp((_e625 + _e626), _e628, _e629);
    let _e631 = z;
    let _e632 = slope;
    let _e633 = offset_2;
    let _e635 = limit;
    let _e637 = limit;
    plane_2 = (_e631 + clamp(dot(_e632, _e633), -(_e635), _e637));
    let _e640 = plane_2;
    let _e641 = (*i);
    let _e644 = q_3[0u];
    let _e646 = count;
    let _e649 = q_3[1u];
    let _e651 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e641) + _e644) / _e646), _e649), 0f);
    let _e654 = v;
    v = (_e654 + step(_e640, _e651.x));
    let _e656 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e656);
    let _e658 = uv_1;
    let _e659 = offset_3;
    let _e661 = lo;
    let _e662 = hi;
    q_4 = clamp((_e658 + _e659), _e661, _e662);
    let _e664 = z;
    let _e665 = slope;
    let _e666 = offset_3;
    let _e668 = limit;
    let _e670 = limit;
    plane_3 = (_e664 + clamp(dot(_e665, _e666), -(_e668), _e670));
    let _e673 = plane_3;
    let _e674 = (*i);
    let _e677 = q_4[0u];
    let _e679 = count;
    let _e682 = q_4[1u];
    let _e684 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e674) + _e677) / _e679), _e682), 0f);
    let _e687 = v;
    v = (_e687 + step(_e673, _e684.x));
    let _e689 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e689);
    let _e691 = uv_1;
    let _e692 = offset_4;
    let _e694 = lo;
    let _e695 = hi;
    q_5 = clamp((_e691 + _e692), _e694, _e695);
    let _e697 = z;
    let _e698 = slope;
    let _e699 = offset_4;
    let _e701 = limit;
    let _e703 = limit;
    plane_4 = (_e697 + clamp(dot(_e698, _e699), -(_e701), _e703));
    let _e706 = plane_4;
    let _e707 = (*i);
    let _e710 = q_5[0u];
    let _e712 = count;
    let _e715 = q_5[1u];
    let _e717 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e707) + _e710) / _e712), _e715), 0f);
    let _e720 = v;
    v = (_e720 + step(_e706, _e717.x));
    let _e722 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e722);
    let _e724 = uv_1;
    let _e725 = offset_5;
    let _e727 = lo;
    let _e728 = hi;
    q_6 = clamp((_e724 + _e725), _e727, _e728);
    let _e730 = z;
    let _e731 = slope;
    let _e732 = offset_5;
    let _e734 = limit;
    let _e736 = limit;
    plane_5 = (_e730 + clamp(dot(_e731, _e732), -(_e734), _e736));
    let _e739 = plane_5;
    let _e740 = (*i);
    let _e743 = q_6[0u];
    let _e745 = count;
    let _e748 = q_6[1u];
    let _e750 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e740) + _e743) / _e745), _e748), 0f);
    let _e753 = v;
    v = (_e753 + step(_e739, _e750.x));
    let _e755 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e755);
    let _e757 = uv_1;
    let _e758 = offset_6;
    let _e760 = lo;
    let _e761 = hi;
    q_7 = clamp((_e757 + _e758), _e760, _e761);
    let _e763 = z;
    let _e764 = slope;
    let _e765 = offset_6;
    let _e767 = limit;
    let _e769 = limit;
    plane_6 = (_e763 + clamp(dot(_e764, _e765), -(_e767), _e769));
    let _e772 = plane_6;
    let _e773 = (*i);
    let _e776 = q_7[0u];
    let _e778 = count;
    let _e781 = q_7[1u];
    let _e783 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e773) + _e776) / _e778), _e781), 0f);
    let _e786 = v;
    v = (_e786 + step(_e772, _e783.x));
    let _e788 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e788);
    let _e790 = uv_1;
    let _e791 = offset_7;
    let _e793 = lo;
    let _e794 = hi;
    q_8 = clamp((_e790 + _e791), _e793, _e794);
    let _e796 = z;
    let _e797 = slope;
    let _e798 = offset_7;
    let _e800 = limit;
    let _e802 = limit;
    plane_7 = (_e796 + clamp(dot(_e797, _e798), -(_e800), _e802));
    let _e805 = plane_7;
    let _e806 = (*i);
    let _e809 = q_8[0u];
    let _e811 = count;
    let _e814 = q_8[1u];
    let _e816 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e806) + _e809) / _e811), _e814), 0f);
    let _e819 = v;
    v = (_e819 + step(_e805, _e816.x));
    let _e821 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e821);
    let _e823 = uv_1;
    let _e824 = offset_8;
    let _e826 = lo;
    let _e827 = hi;
    q_9 = clamp((_e823 + _e824), _e826, _e827);
    let _e829 = z;
    let _e830 = slope;
    let _e831 = offset_8;
    let _e833 = limit;
    let _e835 = limit;
    plane_8 = (_e829 + clamp(dot(_e830, _e831), -(_e833), _e835));
    let _e838 = plane_8;
    let _e839 = (*i);
    let _e842 = q_9[0u];
    let _e844 = count;
    let _e847 = q_9[1u];
    let _e849 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e839) + _e842) / _e844), _e847), 0f);
    let _e852 = v;
    v = (_e852 + step(_e838, _e849.x));
    let _e854 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e854);
    let _e856 = uv_1;
    let _e857 = offset_9;
    let _e859 = lo;
    let _e860 = hi;
    q_10 = clamp((_e856 + _e857), _e859, _e860);
    let _e862 = z;
    let _e863 = slope;
    let _e864 = offset_9;
    let _e866 = limit;
    let _e868 = limit;
    plane_9 = (_e862 + clamp(dot(_e863, _e864), -(_e866), _e868));
    let _e871 = plane_9;
    let _e872 = (*i);
    let _e875 = q_10[0u];
    let _e877 = count;
    let _e880 = q_10[1u];
    let _e882 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e872) + _e875) / _e877), _e880), 0f);
    let _e885 = v;
    v = (_e885 + step(_e871, _e882.x));
    let _e887 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e887);
    let _e889 = uv_1;
    let _e890 = offset_10;
    let _e892 = lo;
    let _e893 = hi;
    q_11 = clamp((_e889 + _e890), _e892, _e893);
    let _e895 = z;
    let _e896 = slope;
    let _e897 = offset_10;
    let _e899 = limit;
    let _e901 = limit;
    plane_10 = (_e895 + clamp(dot(_e896, _e897), -(_e899), _e901));
    let _e904 = plane_10;
    let _e905 = (*i);
    let _e908 = q_11[0u];
    let _e910 = count;
    let _e913 = q_11[1u];
    let _e915 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e905) + _e908) / _e910), _e913), 0f);
    let _e918 = v;
    v = (_e918 + step(_e904, _e915.x));
    let _e920 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e920);
    let _e922 = uv_1;
    let _e923 = offset_11;
    let _e925 = lo;
    let _e926 = hi;
    q_12 = clamp((_e922 + _e923), _e925, _e926);
    let _e928 = z;
    let _e929 = slope;
    let _e930 = offset_11;
    let _e932 = limit;
    let _e934 = limit;
    plane_11 = (_e928 + clamp(dot(_e929, _e930), -(_e932), _e934));
    let _e937 = plane_11;
    let _e938 = (*i);
    let _e941 = q_12[0u];
    let _e943 = count;
    let _e946 = q_12[1u];
    let _e948 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e938) + _e941) / _e943), _e946), 0f);
    let _e951 = v;
    v = (_e951 + step(_e937, _e948.x));
    let _e953 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e953);
    let _e955 = uv_1;
    let _e956 = offset_12;
    let _e958 = lo;
    let _e959 = hi;
    q_13 = clamp((_e955 + _e956), _e958, _e959);
    let _e961 = z;
    let _e962 = slope;
    let _e963 = offset_12;
    let _e965 = limit;
    let _e967 = limit;
    plane_12 = (_e961 + clamp(dot(_e962, _e963), -(_e965), _e967));
    let _e970 = plane_12;
    let _e971 = (*i);
    let _e974 = q_13[0u];
    let _e976 = count;
    let _e979 = q_13[1u];
    let _e981 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e971) + _e974) / _e976), _e979), 0f);
    let _e984 = v;
    v = (_e984 + step(_e970, _e981.x));
    let _e986 = v;
    return (_e986 / 12f);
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

    let _e404 = (*p_4);
    let _e406 = unnamed_1.camera;
    let _e410 = unnamed.cascadeView;
    depth = dot((_e404 - _e406.xyz), _e410.xyz);
    let _e415 = unnamed.cascadeView[3u];
    count_1 = i32(_e415);
    let _e419 = unnamed.cascadeSettings[3u];
    previous = _e419;
    i_1 = 0i;
    loop {
        let _e420 = i_1;
        if (_e420 < 4i) {
            let _e422 = i_1;
            let _e423 = count_1;
            if (_e422 >= _e423) {
                break;
            }
            let _e425 = i_1;
            let _e428 = unnamed.cascadeSplits[_e425];
            split = _e428;
            let _e429 = depth;
            let _e430 = split;
            if (_e429 <= _e430) {
                let _e432 = i_1;
                param_4 = _e432;
                let _e433 = (*p_4);
                param_5 = _e433;
                let _e434 = (*n_2);
                param_6 = _e434;
                let _e435 = (*dpdx_2);
                param_7 = _e435;
                let _e436 = (*dpdy_2);
                param_8 = _e436;
                let _e437 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e437;
                let _e438 = split;
                let _e439 = previous;
                let _e443 = unnamed.cascadeSettings[0u];
                band = ((_e438 - _e439) * _e443);
                let _e445 = band;
                if (_e445 > 0f) {
                    let _e447 = split;
                    let _e448 = band;
                    let _e450 = split;
                    let _e451 = depth;
                    local_3 = smoothstep((_e447 - _e448), _e450, _e451);
                } else {
                    local_3 = 0f;
                }
                let _e453 = local_3;
                f_1 = _e453;
                let _e454 = f_1;
                if (_e454 > 0f) {
                    let _e456 = v_1;
                    let _e457 = i_1;
                    let _e459 = count_1;
                    if ((_e457 + 1i) < _e459) {
                        let _e461 = i_1;
                        param_9 = (_e461 + 1i);
                        let _e463 = (*p_4);
                        param_10 = _e463;
                        let _e464 = (*n_2);
                        param_11 = _e464;
                        let _e465 = (*dpdx_2);
                        param_12 = _e465;
                        let _e466 = (*dpdy_2);
                        param_13 = _e466;
                        let _e467 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e467;
                    } else {
                        local_4 = 1f;
                    }
                    let _e468 = local_4;
                    let _e469 = f_1;
                    v_1 = mix(_e456, _e468, _e469);
                }
                let _e471 = v_1;
                return _e471;
            }
            let _e472 = split;
            previous = _e472;
            continue;
        } else {
            break;
        }
        continuing {
            let _e473 = i_1;
            i_1 = (_e473 + 1i);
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
    var phi_388_: bool;
    var phi_395_: bool;

    let _e388 = (*p_5);
    let _e390 = (*p_5);
    edge = min(_e388.xy, (vec2(1f) - _e390.xy));
    let _e396 = edge[0u];
    let _e398 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e396, _e398));
    let _e401 = fade;
    let _e402 = (_e401 == 0f);
    phi_388_ = _e402;
    if !(_e402) {
        let _e405 = (*p_5)[2u];
        phi_388_ = (_e405 < 0f);
    }
    let _e408 = phi_388_;
    phi_395_ = _e408;
    if !(_e408) {
        let _e411 = (*p_5)[2u];
        phi_395_ = (_e411 > 1f);
    }
    let _e414 = phi_395_;
    if _e414 {
        return 1f;
    }
    let _e415 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e415)));
    let _e421 = (*p_5)[2u];
    z_1 = (_e421 - 0.00024f);
    let _e423 = z_1;
    let _e424 = (*p_5);
    let _e426 = textureSample(shadowMapTexture, shadowMapSampler, _e424.xy);
    v_2 = step(_e423, _e426.x);
    let _e429 = d_1;
    a_1 = (_e429 * vec2<f32>(0.53f, 1.23f));
    let _e431 = d_1;
    b = (_e431 * vec2<f32>(1.23f, -0.53f));
    let _e433 = z_1;
    let _e434 = (*p_5);
    let _e436 = a_1;
    let _e438 = textureSample(shadowMapTexture, shadowMapSampler, (_e434.xy + _e436));
    let _e441 = z_1;
    let _e442 = (*p_5);
    let _e444 = a_1;
    let _e446 = textureSample(shadowMapTexture, shadowMapSampler, (_e442.xy - _e444));
    let _e450 = v_2;
    v_2 = (_e450 + (step(_e433, _e438.x) + step(_e441, _e446.x)));
    let _e452 = z_1;
    let _e453 = (*p_5);
    let _e455 = b;
    let _e457 = textureSample(shadowMapTexture, shadowMapSampler, (_e453.xy + _e455));
    let _e460 = z_1;
    let _e461 = (*p_5);
    let _e463 = b;
    let _e465 = textureSample(shadowMapTexture, shadowMapSampler, (_e461.xy - _e463));
    let _e469 = v_2;
    v_2 = (_e469 + (step(_e452, _e457.x) + step(_e460, _e465.x)));
    let _e471 = v_2;
    let _e473 = fade;
    return mix(1f, (_e471 * 0.2f), _e473);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e389 = (*xz);
    let _e390 = (*motion);
    let _e392 = (*time);
    let _e396 = (*motion)[2u];
    p_6 = ((_e389 - (_e390.xy * _e392)) / vec2(_e396));
    let _e399 = p_6;
    param_14 = _e399;
    let _e400 = noise2_u0028_vf2_u003b((&param_14));
    let _e402 = p_6;
    param_15 = ((_e402 * 2.03f) + vec2(7.1f));
    let _e406 = noise2_u0028_vf2_u003b((&param_15));
    let _e409 = p_6;
    param_16 = ((_e409 * 4.11f) + vec2(2.3f));
    let _e413 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e400) + (0.3f * _e406)) + (0.2f * _e413));
    let _e417 = (*layer)[2u];
    let _e421 = (*layer)[2u];
    let _e424 = n_3;
    return smoothstep(((1f - _e417) - 0.12f), ((1f - _e421) + 0.12f), _e424);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1827_: bool;
    var phi_1834_: bool;
    var phi_1841_: bool;

    phi_1827_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e393 = (*layer_1)[1u];
        phi_1827_ = (_e393 <= 0f);
    }
    let _e396 = phi_1827_;
    phi_1834_ = _e396;
    if !(_e396) {
        let _e399 = (*motion_1)[3u];
        phi_1834_ = (_e399 <= 0f);
    }
    let _e402 = phi_1834_;
    phi_1841_ = _e402;
    if !(_e402) {
        let _e405 = (*l_1)[1u];
        phi_1841_ = (_e405 <= 0.01f);
    }
    let _e408 = phi_1841_;
    if _e408 {
        return 1f;
    }
    let _e410 = (*layer_1)[0u];
    let _e412 = (*layer_1)[1u];
    let _e416 = (*p_7)[1u];
    let _e419 = (*l_1)[1u];
    t_1 = (((_e410 + (0.5f * _e412)) - _e416) / _e419);
    let _e421 = t_1;
    if (_e421 <= 0f) {
        return 1f;
    }
    let _e423 = (*p_7);
    let _e425 = (*l_1);
    let _e427 = t_1;
    param_17 = (_e423.xz + (_e425.xz * _e427));
    let _e430 = (*time_1);
    param_18 = _e430;
    let _e431 = (*layer_1);
    param_19 = _e431;
    let _e432 = (*motion_1);
    param_20 = _e432;
    let _e433 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e435 = (*layer_1)[3u];
    let _e438 = (*layer_1)[1u];
    let _e442 = (*l_1)[1u];
    depth_1 = ((((_e433 * _e435) * _e438) * 0.6f) / _e442);
    let _e444 = depth_1;
    let _e448 = (*motion_1)[3u];
    return mix(1f, exp(-(_e444)), _e448);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e384 = (*v_3);
    let _e385 = (*v_3);
    length2_ = dot(_e384, _e385);
    let _e387 = length2_;
    if (_e387 > 0.00000000000000000001f) {
        let _e389 = (*v_3);
        let _e390 = length2_;
        local_5 = (_e389 * inverseSqrt(_e390));
    } else {
        let _e393 = (*fallback);
        local_5 = _e393;
    }
    let _e394 = local_5;
    return _e394;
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
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec2<f32>;
    var phi_1947_: bool;

    let _e414 = unnamed_1.sun;
    param_21 = _e414.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e416 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e416;
    let _e417 = world_1;
    param_23 = _e417;
    let _e418 = l_2;
    param_24 = _e418;
    let _e421 = unnamed_1.camera[3u];
    param_25 = _e421;
    let _e423 = unnamed.cloudLayer;
    param_26 = _e423;
    let _e425 = unnamed.cloudMotion;
    param_27 = _e425;
    let _e426 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e426;
    phi_1947_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e430 = unnamed.cascadeView[3u];
        phi_1947_ = (_e430 < 0.5f);
    }
    let _e433 = phi_1947_;
    if _e433 {
        let _e435 = unnamed_1.drawLightProjection;
        let _e436 = world_1;
        let _e437 = surfaceNormal_1;
        let _e439 = (_e436 + (_e437 * 0.022f));
        shadowCoord = (_e435 * vec4<f32>(_e439.x, _e439.y, _e439.z, 1f)).xyz;
        let _e446 = shadowCoord;
        let _e450 = ((_e446.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e450.x;
        shadowCoord[1u] = _e450.y;
        let _e455 = (*through);
        if (_e455 > 0f) {
            let _e457 = shadowCoord;
            let _e459 = unnamed_1.drawLightProjection;
            let _e460 = l_2;
            let _e461 = (*through);
            let _e462 = (_e460 * _e461);
            param_28 = (_e457 + ((_e459 * vec4<f32>(_e462.x, _e462.y, _e462.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e471 = visibility_u0028_vf3_u003b((&param_28));
            let _e472 = clouds;
            return (_e471 * _e472);
        }
        let _e474 = shadowCoord;
        param_29 = _e474;
        let _e475 = visibility_u0028_vf3_u003b((&param_29));
        let _e476 = clouds;
        return (_e475 * _e476);
    }
    let _e478 = (*n_4);
    let _e479 = l_2;
    if (dot(_e478, _e479) < 0f) {
        let _e482 = (*n_4);
        local_6 = -(_e482);
    } else {
        let _e484 = (*n_4);
        local_6 = _e484;
    }
    let _e485 = local_6;
    b_1 = _e485;
    let _e486 = (*through);
    if (_e486 > 0f) {
        let _e488 = world_1;
        let _e489 = l_2;
        let _e490 = (*through);
        param_30 = (_e488 + (_e489 * _e490));
        let _e493 = b_1;
        param_31 = _e493;
        let _e494 = (*dpdx_3);
        param_32 = _e494;
        let _e495 = (*dpdy_3);
        param_33 = _e495;
        let _e496 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_30), (&param_31), (&param_32), (&param_33));
        let _e497 = clouds;
        return (_e496 * _e497);
    }
    let _e499 = world_1;
    param_34 = _e499;
    let _e500 = b_1;
    param_35 = _e500;
    let _e501 = (*dpdx_3);
    param_36 = _e501;
    let _e502 = (*dpdy_3);
    param_37 = _e502;
    let _e503 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_34), (&param_35), (&param_36), (&param_37));
    let _e504 = world_1;
    param_38 = _e504;
    let _e505 = b_1;
    param_39 = _e505;
    let _e506 = l_2;
    param_40 = _e506;
    let _e507 = (*dpdx_3);
    param_41 = _e507;
    let _e508 = (*dpdy_3);
    param_42 = _e508;
    let _e509 = (*depthSlope_1);
    param_43 = _e509;
    let _e510 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_38), (&param_39), (&param_40), (&param_41), (&param_42), (&param_43));
    let _e512 = clouds;
    return ((_e503 * _e510) * _e512);
}

fn debugDraw_u0028_() -> i32 {
    let _e381 = surfaceMode[2u];
    return i32(_e381);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e381 = (*c_2);
    (*c_2) = clamp(_e381, vec3(0f), vec3(1f));
    let _e385 = (*c_2);
    let _e390 = (*c_2);
    let _e392 = (*c_2);
    return select(((pow(_e385, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e390 * 12.92f), (_e392 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_44: vec3<f32>;
    var id: u32;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e394 = (*view);
    if (_e394 == 1i) {
        let _e396 = (*base);
        param_44 = _e396;
        let _e397 = linearToSrgb_u0028_vf3_u003b((&param_44));
        c_3 = _e397;
    } else {
        let _e398 = (*view);
        if (_e398 == 2i) {
            let _e400 = (*n_5);
            c_3 = clamp(((_e400 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e407 = (*view);
            if (_e407 == 3i) {
                let _e409 = (*roughness);
                c_3 = vec3(_e409);
            } else {
                let _e411 = (*view);
                if (_e411 == 4i) {
                    let _e413 = world_1;
                    let _e415 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e413, _e415.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e424 = (*view);
                    if (_e424 == 5i) {
                        let _e426 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e426 + 1i)) * 10368889u) & 16777215u);
                        let _e431 = id;
                        let _e435 = id;
                        let _e440 = id;
                        c_3 = (vec3<f32>(f32((_e431 >> u32(16i))), f32(((_e435 >> u32(8i)) & 255u)), f32((_e440 & 255u))) / vec3(255f));
                    } else {
                        let _e446 = (*view);
                        if (_e446 == 6i) {
                            let _e448 = (*direct);
                            param_45 = _e448;
                            let _e449 = linearToSrgb_u0028_vf3_u003b((&param_45));
                            c_3 = _e449;
                        } else {
                            let _e450 = (*view);
                            if (_e450 == 7i) {
                                let _e452 = (*indirect);
                                param_46 = _e452;
                                let _e453 = linearToSrgb_u0028_vf3_u003b((&param_46));
                                c_3 = _e453;
                            } else {
                                let _e454 = (*view);
                                if (_e454 == 8i) {
                                    let _e456 = (*reflection);
                                    param_47 = _e456;
                                    let _e457 = linearToSrgb_u0028_vf3_u003b((&param_47));
                                    c_3 = _e457;
                                } else {
                                    let _e458 = (*view);
                                    if (_e458 == 9i) {
                                        let _e460 = (*shadow);
                                        c_3 = vec3(_e460);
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
    let _e462 = c_3;
    return vec4<f32>(_e462.x, _e462.y, _e462.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e385 = unnamed_1.sun[3u];
    let _e386 = (*c_4);
    (*c_4) = (_e386 * _e385);
    let _e388 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e388 - vec3(0.68f)));
    let _e392 = (*c_4);
    let _e394 = toe;
    let _e396 = toe;
    (*c_4) = (min(_e392, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e394 * 0.34f) / (_e396 + vec3(0.34f))));
    let _e401 = (*c_4);
    (*c_4) = (((_e401 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e407 = (*c_4);
    let _e410 = (*c_4);
    (*c_4) = mix(vec3(dot(_e407, vec3<f32>(0.24f, 0.67f, 0.09f))), _e410, vec3(1.11f));
    let _e414 = (*c_4)[2u];
    let _e418 = (*c_4);
    (*c_4) = (_e418 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e414))));
    let _e420 = (*c_4);
    let _e421 = (*ndc_1);
    let _e422 = (*ndc_1);
    return (_e420 * (1f - (0.105f * dot(_e421, _e422))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_2: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_48: vec2<f32>;
    var param_49: vec2<f32>;
    var param_50: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e393 = (*dir)[1u];
    up = max(_e393, 0f);
    let _e396 = unnamed_1.fog;
    let _e398 = up;
    c_5 = mix(_e396.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e398)));
    let _e402 = c_5;
    let _e403 = up;
    c_5 = mix(_e402, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e403)));
    let _e407 = (*light_2);
    halo = pow(_e407, 9f);
    let _e409 = halo;
    let _e411 = c_5;
    c_5 = (_e411 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e409));
    let _e413 = (*dir);
    let _e415 = up;
    let _e421 = unnamed_1.camera[3u];
    st = ((_e413.xz * (1.65f / (_e415 + 0.085f))) + vec2<f32>((_e421 * 0.009f), 0f));
    let _e425 = st;
    param_48 = _e425;
    let _e426 = noise2_u0028_vf2_u003b((&param_48));
    let _e428 = st;
    param_49 = (_e428 * 2.15f);
    let _e430 = noise2_u0028_vf2_u003b((&param_49));
    let _e433 = st;
    param_50 = (_e433 * 5.2f);
    let _e435 = noise2_u0028_vf2_u003b((&param_50));
    cloud = (((0.55f * _e426) + (0.29f * _e430)) + (0.16f * _e435));
    let _e438 = cloud;
    let _e440 = up;
    cover = (smoothstep(0.48f, 0.72f, _e438) * smoothstep(0.015f, 0.19f, _e440));
    let _e443 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e443)));
    let _e447 = c_5;
    let _e448 = cloudTint;
    let _e449 = halo;
    let _e452 = cover;
    c_5 = mix(_e447, (_e448 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e449)), vec3((_e452 * 0.85f)));
    let _e456 = (*light_2);
    let _e459 = (*light_2);
    let _e464 = c_5;
    c_5 = (_e464 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e456, 74f) * 0.55f) + (0.62f * pow(_e459, 580f)))));
    let _e466 = c_5;
    let _e467 = (*light_2);
    return (_e466 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e467)));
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

    let _e389 = screenPosition[3u];
    reach_1 = _e389;
    let _e390 = reach_1;
    if (_e390 <= 0f) {
        return 1f;
    }
    let _e392 = screenPosition;
    let _e395 = screenPosition[2u];
    ndc_2 = (_e392.xy / vec2(_e395));
    let _e398 = ndc_2;
    uv_2 = ((_e398 * 0.5f) + vec2(0.5f));
    let _e403 = uv_2[1u];
    uv_2[1u] = (1f - _e403);
    let _e406 = uv_2;
    let _e407 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e406, 0f);
    d_2 = _e407.x;
    let _e409 = d_2;
    if (_e409 >= 0.9999998f) {
        return 1f;
    }
    let _e412 = unnamed.cameraInverse;
    let _e413 = ndc_2;
    let _e414 = d_2;
    hit_1 = (_e412 * vec4<f32>(_e413.x, _e413.y, _e414, 1f));
    let _e420 = hit_1[3u];
    let _e421 = hit_1;
    let _e424 = (_e421.xyz / vec3(_e420));
    hit_1[0u] = _e424.x;
    hit_1[1u] = _e424.y;
    hit_1[2u] = _e424.z;
    let _e431 = hit_1;
    let _e433 = world_1;
    behind = (_e431.xyz - _e433);
    let _e435 = behind;
    let _e436 = world_1;
    let _e438 = unnamed_1.camera;
    if (dot(_e435, (_e436 - _e438.xyz)) > 0f) {
        let _e443 = behind;
        local_7 = length(_e443);
    } else {
        local_7 = 0f;
    }
    let _e445 = local_7;
    gap_1 = _e445;
    let _e446 = reach_1;
    let _e447 = gap_1;
    return smoothstep(0f, _e446, _e447);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e381 = surfaceMode[3u];
    return i32(_e381);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_3: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_51: f32;
    var param_52: f32;
    var param_53: vec3<f32>;

    let _e391 = unnamed_1.fog[3u];
    if (_e391 <= 0f) {
        let _e393 = (*c_6);
        return _e393;
    }
    let _e394 = world_1;
    let _e396 = unnamed_1.camera;
    path = (_e394 - _e396.xyz);
    let _e399 = path;
    dist = length(_e399);
    let _e401 = path;
    let _e402 = dist;
    let _e407 = unnamed_1.sun;
    light_3 = max(0f, dot((_e401 / vec3(max(_e402, 0.001f))), _e407.xyz));
    let _e413 = unnamed_1.fog[3u];
    let _e415 = dist;
    let _e420 = world_1[1u];
    air = (1f - exp(((-(_e413) * max(0f, (_e415 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e420 * 0.05f)), 0f, 1f))))));
    let _e429 = light_3;
    param_51 = _e429;
    let _e430 = hazeColor_u0028_f1_u003b((&param_51));
    let _e431 = light_3;
    param_52 = _e431;
    let _e432 = hazeGlow_u0028_f1_u003b((&param_52));
    airColor = (_e430 + _e432);
    let _e434 = (*c_6);
    let _e435 = airColor;
    param_53 = _e435;
    let _e436 = srgbToLinear_u0028_vf3_u003b((&param_53));
    let _e437 = air;
    return mix(_e434, _e436, vec3(_e437));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e386 = unnamed.rainMap[2i][1u];
    side = i32(_e386);
    let _e388 = side;
    let _e390 = (*at);
    (*at) = (_e390 & vec2((_e388 - 1i)));
    let _e393 = (*layer_2);
    let _e394 = side;
    let _e400 = (*at)[0u];
    let _e405 = (*at)[1u];
    let _e407 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e393 * (_e394 >> u32(2i)))) + (_e400 >> u32(2i))), _e405), 0i);
    let _e409 = (*at)[0u];
    let _e410 = (_e409 & 3i);
    return select(select(select(_e407[0i], _e407[1i], (1i == _e410)), _e407[2i], (2i == _e410)), _e407[3i], (3i == _e410));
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
    var param_54: vec2<i32>;
    var param_55: i32;
    var param_56: vec2<i32>;
    var param_57: i32;
    var param_58: vec2<i32>;
    var param_59: i32;
    var param_60: vec2<i32>;
    var param_61: i32;
    var covered: vec4<f32>;
    var phi_2275_: bool;

    let _e401 = (*layer_3);
    if (_e401 == 0i) {
        let _e406 = unnamed.rainMap[2i][2u];
        local_8 = _e406;
    } else {
        let _e410 = unnamed.rainMap[2i][3u];
        local_8 = _e410;
    }
    let _e411 = local_8;
    if (_e411 < 0.5f) {
        return 0f;
    }
    let _e413 = (*layer_3);
    let _e416 = unnamed.rainMap[_e413];
    window = _e416;
    let _e417 = (*p_8);
    let _e419 = window;
    let _e422 = (*p_8)[1u];
    let _e428 = unnamed.rainMap[2i][0u];
    let _e431 = (*n_6);
    at_1 = ((((_e417.xz + (_e419.zw * _e422)) / vec2(_e428)) + (_e431.xz * 1.5f)) - vec2(0.5f));
    let _e438 = (*p_8)[1u];
    let _e442 = unnamed.rainMap[2i][0u];
    let _e445 = (*n_6)[1u];
    height = (_e438 + ((1.5f * _e442) * _e445));
    let _e448 = at_1;
    first = floor(_e448);
    let _e450 = first;
    let _e451 = window;
    inside = (_e450 - _e451.xy);
    let _e454 = inside;
    let _e456 = any((_e454 < vec2<f32>(0f, 0f)));
    phi_2275_ = _e456;
    if !(_e456) {
        let _e458 = inside;
        let _e462 = unnamed.rainMap[2i][1u];
        phi_2275_ = any((_e458 >= vec2((_e462 - 1f))));
    }
    let _e468 = phi_2275_;
    if _e468 {
        return 0f;
    }
    let _e469 = first;
    texel_1 = vec2<i32>(_e469);
    let _e471 = at_1;
    let _e472 = first;
    f_2 = (_e471 - _e472);
    let _e474 = texel_1;
    param_54 = _e474;
    let _e475 = (*layer_3);
    param_55 = _e475;
    let _e476 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_54), (&param_55));
    let _e477 = texel_1;
    param_56 = (_e477 + vec2<i32>(1i, 0i));
    let _e479 = (*layer_3);
    param_57 = _e479;
    let _e480 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_56), (&param_57));
    let _e481 = texel_1;
    param_58 = (_e481 + vec2<i32>(0i, 1i));
    let _e483 = (*layer_3);
    param_59 = _e483;
    let _e484 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_58), (&param_59));
    let _e485 = texel_1;
    param_60 = (_e485 + vec2<i32>(1i, 1i));
    let _e487 = (*layer_3);
    param_61 = _e487;
    let _e488 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_60), (&param_61));
    above = vec4<f32>(_e476, _e480, _e484, _e488);
    let _e490 = above;
    let _e491 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e490 > vec4(_e491)));
    let _e496 = covered[0u];
    let _e498 = covered[1u];
    let _e500 = f_2[0u];
    let _e503 = covered[2u];
    let _e505 = covered[3u];
    let _e507 = f_2[0u];
    let _e510 = f_2[1u];
    return mix(mix(_e496, _e498, _e500), mix(_e503, _e505, _e507), _e510);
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

    let _e394 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e394);
    let _e398 = unnamed.weatherData[2i];
    let _e403 = unnamed.weatherData[3i][3u];
    slant = (_e398.xy / vec2(max(_e403, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e407 = i_2;
        if (_e407 < 8i) {
            let _e409 = i_2;
            let _e410 = count_2;
            if (_e409 >= _e410) {
                break;
            }
            let _e412 = i_2;
            let _e417 = unnamed.weatherData[(4i + (2i * _e412))];
            lo_1 = _e417.xyz;
            let _e419 = i_2;
            let _e424 = unnamed.weatherData[(5i + (2i * _e419))];
            hi_1 = _e424.xyz;
            let _e427 = lo_1[1u];
            let _e429 = (*p_9)[1u];
            h = (_e427 - _e429);
            let _e431 = h;
            if (_e431 < 0f) {
                continue;
            }
            let _e433 = (*p_9);
            let _e435 = slant;
            let _e436 = h;
            q_14 = (_e433.xz - (_e435 * _e436));
            let _e440 = q_14[0u];
            let _e442 = lo_1[0u];
            let _e445 = hi_1[0u];
            let _e447 = q_14[0u];
            let _e451 = q_14[1u];
            let _e453 = lo_1[2u];
            let _e456 = hi_1[2u];
            let _e458 = q_14[1u];
            inside_1 = min(min((_e440 - _e442), (_e445 - _e447)), min((_e451 - _e453), (_e456 - _e458)));
            let _e462 = h;
            edge_1 = (0.08f + (0.03f * _e462));
            let _e465 = cover_1;
            let _e466 = edge_1;
            let _e468 = edge_1;
            let _e469 = inside_1;
            cover_1 = max(_e465, smoothstep(-(_e466), _e468, _e469));
            continue;
        } else {
            break;
        }
        continuing {
            let _e472 = i_2;
            i_2 = (_e472 + 1i);
        }
    }
    let _e474 = cover_1;
    return _e474;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: i32;
    var open: f32;

    let _e396 = unnamed.weatherData[1i][2u];
    flash = _e396;
    let _e397 = flash;
    if (NO_WEATHER || (_e397 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e400 = world_1;
    param_62 = _e400;
    let _e401 = shelterCover_u0028_vf3_u003b((&param_62));
    let _e402 = surfaceNormal_1;
    param_63 = _e402;
    param_64 = vec3<f32>(0f, 1f, 0f);
    let _e403 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_63), (&param_64));
    let _e404 = world_1;
    param_65 = _e404;
    param_66 = _e403;
    param_67 = 0i;
    let _e405 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_65), (&param_66), (&param_67));
    cover_2 = max(_e401, _e405);
    let _e407 = cover_2;
    open = (1f - (0.75f * _e407));
    let _e410 = flash;
    let _e411 = open;
    let _e415 = unnamed.weatherData[3i];
    let _e418 = (*base_1);
    let _e420 = (*metallic);
    let _e423 = (*ao);
    let _e426 = (*n_7)[1u];
    return (((((_e415.xyz * (_e410 * _e411)) * _e418) * (1f - _e420)) * _e423) * (0.35f + (0.65f * max(_e426, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e382 = (*uv_3);
    let _e383 = (*pitch);
    let _e388 = (*pitch);
    return ((vec2(1f) + (_e382 * (_e383 - 2f))) / vec2(_e388));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_3004_: bool;

    let _e382 = (*ray);
    a_2 = abs(_e382);
    let _e385 = a_2[0u];
    let _e387 = a_2[1u];
    let _e388 = (_e385 >= _e387);
    phi_3004_ = _e388;
    if _e388 {
        let _e390 = a_2[0u];
        let _e392 = a_2[2u];
        phi_3004_ = (_e390 >= _e392);
    }
    let _e395 = phi_3004_;
    if _e395 {
        let _e397 = (*ray)[0u];
        return select(1i, 0i, (_e397 >= 0f));
    }
    let _e401 = a_2[1u];
    let _e403 = a_2[2u];
    if (_e401 >= _e403) {
        let _e406 = (*ray)[1u];
        return select(3i, 2i, (_e406 >= 0f));
    }
    let _e410 = (*ray)[2u];
    return select(5i, 4i, (_e410 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_68: vec3<f32>;
    var st_1: vec2<f32>;
    var local_9: f32;
    var local_10: f32;
    var local_11: f32;
    var param_69: vec2<f32>;
    var param_70: f32;

    let _e390 = (*d_3);
    param_68 = _e390;
    let _e391 = pointFace_u0028_vf3_u003b((&param_68));
    face = _e391;
    let _e392 = face;
    if (_e392 < 2i) {
        let _e394 = face;
        if (_e394 == 0i) {
            let _e397 = (*d_3)[2u];
            local_9 = -(_e397);
        } else {
            let _e400 = (*d_3)[2u];
            local_9 = _e400;
        }
        let _e401 = local_9;
        let _e403 = (*d_3)[1u];
        let _e407 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e401, -(_e403)) / vec2(abs(_e407)));
    } else {
        let _e411 = face;
        if (_e411 < 4i) {
            let _e414 = (*d_3)[0u];
            let _e415 = face;
            if (_e415 == 2i) {
                let _e418 = (*d_3)[2u];
                local_10 = _e418;
            } else {
                let _e420 = (*d_3)[2u];
                local_10 = -(_e420);
            }
            let _e422 = local_10;
            let _e425 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e414, _e422) / vec2(abs(_e425)));
        } else {
            let _e429 = face;
            if (_e429 == 4i) {
                let _e432 = (*d_3)[0u];
                local_11 = _e432;
            } else {
                let _e434 = (*d_3)[0u];
                local_11 = -(_e434);
            }
            let _e436 = local_11;
            let _e438 = (*d_3)[1u];
            let _e442 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e436, -(_e438)) / vec2(abs(_e442)));
        }
    }
    let _e446 = face;
    let _e449 = st_1;
    param_69 = ((_e449 * 0.5f) + vec2(0.5f));
    let _e453 = (*pitch_1);
    param_70 = _e453;
    let _e454 = innerTile_u0028_vf2_u003b_f1_u003b((&param_69), (&param_70));
    return (vec2<f32>(f32(_e446), 0f) + _e454);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_71: vec3<f32>;
    var param_72: f32;

    let _e389 = unnamed.localLights[0i][2u];
    c_7 = _e389;
    let _e393 = unnamed.localLights[0i][3u];
    s = _e393;
    let _e394 = c_7;
    let _e396 = (*direction)[0u];
    let _e398 = s;
    let _e400 = (*direction)[2u];
    let _e404 = (*direction)[1u];
    let _e405 = s;
    let _e407 = (*direction)[0u];
    let _e409 = c_7;
    let _e411 = (*direction)[2u];
    param_71 = vec3<f32>(((_e394 * _e396) - (_e398 * _e400)), _e404, ((_e405 * _e407) + (_e409 * _e411)));
    let _e415 = (*pitch_2);
    param_72 = _e415;
    let _e416 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
    return _e416;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e383 = (*face_1);
    let _e384 = (*layer_4);
    let _e389 = (*grid);
    let _e391 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e383 + vec2<f32>(0f, (6f + (8f * _e384)))) / _e389), 0f);
    return _e391.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e387 = (*roughness_1);
    row = (_e387 * 5f);
    let _e389 = (*face_2);
    let _e390 = row;
    let _e392 = (*layer_5);
    lo_2 = (_e389 + vec2<f32>(0f, (floor(_e390) + (8f * _e392))));
    let _e397 = (*face_2);
    let _e398 = row;
    let _e400 = (*layer_5);
    hi_2 = (_e397 + vec2<f32>(0f, (ceil(_e398) + (8f * _e400))));
    let _e405 = lo_2;
    let _e406 = (*grid_1);
    let _e408 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e405 / _e406), 0f);
    let _e410 = hi_2;
    let _e411 = (*grid_1);
    let _e413 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e410 / _e411), 0f);
    let _e415 = row;
    return mix(_e408.xyz, _e413.xyz, vec3(fract(_e415)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e390 = (*i_3);
    let _e395 = unnamed.reflectionData[(4i + (2i * _e390))];
    center_1 = _e395.xyz;
    let _e397 = (*i_3);
    let _e402 = unnamed.reflectionData[(5i + (2i * _e397))];
    extents = _e402.xyz;
    let _e404 = center_1;
    let _e405 = extents;
    let _e407 = (*p_10);
    low = ((_e404 - _e405) - _e407);
    let _e409 = center_1;
    let _e410 = extents;
    let _e412 = (*p_10);
    high = ((_e409 + _e410) - _e412);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e414 = axis;
        if (_e414 < 3i) {
            let _e416 = axis;
            let _e418 = (*r)[_e416];
            if (abs(_e418) >= 0.000001f) {
                let _e421 = t_2;
                let _e422 = axis;
                let _e424 = low[_e422];
                let _e425 = axis;
                let _e427 = (*r)[_e425];
                let _e429 = axis;
                let _e431 = high[_e429];
                let _e432 = axis;
                let _e434 = (*r)[_e432];
                t_2 = min(_e421, max((_e424 / _e427), (_e431 / _e434)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e438 = axis;
            axis = (_e438 + 1i);
        }
    }
    let _e440 = t_2;
    if (_e440 < 100000000000000000000000000000f) {
        let _e442 = (*p_10);
        let _e443 = (*r);
        let _e444 = t_2;
        let _e448 = center_1;
        local_12 = ((_e442 + (_e443 * max(_e444, 0f))) - _e448);
    } else {
        let _e450 = (*r);
        local_12 = _e450;
    }
    let _e451 = local_12;
    return _e451;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_13: f32;

    let _e387 = (*i_4);
    let _e392 = unnamed.reflectionData[(4i + (2i * _e387))];
    shape = _e392;
    let _e393 = (*i_4);
    let _e398 = unnamed.reflectionData[(5i + (2i * _e393))];
    size_2 = _e398;
    let _e399 = size_2;
    let _e401 = (*p_11);
    let _e402 = shape;
    inside_2 = (_e399.xyz - abs((_e401 - _e402.xyz)));
    let _e408 = inside_2[0u];
    let _e410 = inside_2[1u];
    let _e412 = inside_2[2u];
    margin = min(_e408, min(_e410, _e412));
    let _e415 = margin;
    if (_e415 <= 0f) {
        return 0f;
    }
    let _e418 = shape[3u];
    if (_e418 > 0f) {
        let _e420 = margin;
        let _e422 = shape[3u];
        local_13 = min((_e420 / _e422), 1f);
    } else {
        local_13 = 1f;
    }
    let _e425 = local_13;
    return _e425;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e384 = unnamed.bakedLight[0i];
    let _e387 = (*x);
    let _e388 = (*y);
    let _e391 = textureLoad(environmentMapTexture, (vec2<i32>(_e384.xy) + vec2<i32>(_e387, _e388)), 0i);
    return _e391;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e383 = (*d_4);
    a_3 = abs(_e383);
    let _e385 = (*d_4);
    let _e388 = a_3[0u];
    let _e390 = a_3[1u];
    let _e393 = a_3[2u];
    p_12 = (_e385.xy / vec2(((_e388 + _e390) + _e393)));
    let _e398 = (*d_4)[2u];
    if (_e398 < 0f) {
        let _e400 = p_12;
        let _e406 = p_12[0u];
        let _e410 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e400.yx)) * vec2<f32>(select(-1f, 1f, (_e406 >= 0f)), select(-1f, 1f, (_e410 >= 0f))));
    }
    let _e415 = p_12;
    return ((_e415 * 0.5f) + vec2(0.5f));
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
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;
    var param_81: i32;
    var param_82: i32;
    var param_83: i32;
    var param_84: i32;
    var param_85: i32;

    let _e428 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e428.xyz);
    let _e432 = count_3[0u];
    if (_e432 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e436 = unnamed.bakedLight[2i];
    spacing = _e436.xyz;
    let _e438 = count_3;
    last = vec3<f32>((_e438 - vec3(1i)));
    let _e442 = world_1;
    let _e445 = unnamed.bakedLight[1i];
    let _e448 = spacing;
    cell = ((_e442 - _e445.xyz) / _e448);
    let _e450 = cell;
    let _e452 = cell;
    let _e453 = last;
    beyond = max(max(-(_e450), (_e452 - _e453)), vec3<f32>(0f, 0f, 0f));
    let _e458 = beyond[0u];
    let _e460 = beyond[1u];
    let _e462 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e458, max(_e460, _e462)))), 1f);
    let _e468 = inside_3;
    if (_e468 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e471 = spacing[0u];
    let _e473 = spacing[1u];
    let _e475 = spacing[2u];
    nearest = min(_e471, min(_e473, _e475));
    let _e478 = world_1;
    let _e479 = (*n_8);
    let _e481 = (*v_4);
    let _e485 = nearest;
    from_ = (_e478 + ((((_e479 * 0.6f) + (_e481 * 0.4f)) * 0.25f) * _e485));
    let _e488 = cell;
    let _e490 = last;
    low_1 = vec3<i32>(clamp(floor(_e488), vec3<f32>(0f, 0f, 0f), _e490));
    let _e493 = cell;
    let _e494 = low_1;
    part = clamp((_e493 - vec3<f32>(_e494)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e501 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e501) / 8i);
    let _e504 = (*n_8);
    across = vec4<f32>(1f, _e504.x, _e504.y, _e504.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e509 = i_5;
        if (_e509 < 8i) {
            let _e511 = i_5;
            let _e513 = i_5;
            let _e517 = i_5;
            corner = vec3<i32>((_e511 & 1i), ((_e513 >> u32(1i)) & 1i), (_e517 >> u32(2i)));
            let _e521 = part;
            let _e524 = part;
            let _e525 = corner;
            share = mix((vec3(1f) - _e521), _e524, vec3<f32>(_e525));
            let _e529 = share[0u];
            let _e531 = share[1u];
            let _e534 = share[2u];
            weight_1 = ((_e529 * _e531) * _e534);
            let _e536 = weight_1;
            if (_e536 < 0.0001f) {
                continue;
            }
            let _e538 = low_1;
            let _e539 = corner;
            let _e541 = count_3;
            at_2 = min((_e538 + _e539), (_e541 - vec3(1i)));
            let _e546 = at_2[2u];
            let _e548 = count_3[1u];
            let _e551 = at_2[1u];
            let _e554 = count_3[0u];
            let _e557 = at_2[0u];
            index = ((((_e546 * _e548) + _e551) * _e554) + _e557);
            let _e559 = index;
            let _e560 = columns;
            x_1 = ((_e559 - (i32(floor((f32(_e559) / f32(_e560)))) * _e560)) * 8i);
            let _e572 = unnamed.bakedLight[1i][3u];
            let _e574 = index;
            let _e575 = columns;
            y_1 = (i32(_e572) + ((_e574 / _e575) * 9i));
            let _e581 = unnamed.bakedLight[1i];
            let _e583 = at_2;
            let _e585 = spacing;
            probe = (_e581.xyz + (vec3<f32>(_e583) * _e585));
            let _e588 = probe;
            let _e589 = world_1;
            param_73 = (_e588 - _e589);
            let _e591 = (*n_8);
            param_74 = _e591;
            let _e592 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
            let _e593 = (*n_8);
            facing = ((0.5f * dot(_e592, _e593)) + 0.5f);
            let _e597 = facing;
            let _e598 = facing;
            let _e601 = weight_1;
            weight_1 = (_e601 * ((_e597 * _e598) + 0.05f));
            let _e603 = from_;
            let _e604 = probe;
            away_1 = (_e603 - _e604);
            let _e606 = away_1;
            range = length(_e606);
            let _e608 = x_1;
            let _e610 = y_1;
            let _e616 = away_1;
            param_75 = _e616;
            let _e617 = (*n_8);
            param_76 = _e617;
            let _e618 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_75), (&param_76));
            param_77 = _e618;
            let _e619 = octahedral_u0028_vf3_u003b((&param_77));
            tile = ((vec2<f32>(f32(_e608), f32((_e610 + 1i))) + vec2(1f)) + (_e619 * 6f));
            let _e624 = unnamed.bakedLight[0i];
            let _e626 = tile;
            let _e628 = textureDimensions(environmentMapTexture, 0i);
            let _e632 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e624.xy + _e626) / vec2<f32>(vec2<i32>(_e628))), 0f);
            moments = _e632.xy;
            let _e634 = range;
            let _e636 = moments[0u];
            if (_e634 > _e636) {
                let _e639 = moments[1u];
                let _e641 = moments[0u];
                let _e643 = moments[0u];
                variance = abs((_e639 - (_e641 * _e643)));
                let _e647 = range;
                let _e649 = moments[0u];
                past = (_e647 - _e649);
                let _e651 = variance;
                let _e652 = variance;
                let _e653 = past;
                let _e654 = past;
                seen = (_e651 / max((_e652 + (_e653 * _e654)), 0.00000001f));
                let _e659 = seen;
                let _e660 = seen;
                let _e662 = seen;
                let _e665 = weight_1;
                weight_1 = (_e665 * max(((_e659 * _e660) * _e662), 0.0001f));
            }
            let _e667 = x_1;
            param_78 = (_e667 + 3i);
            let _e669 = y_1;
            param_79 = _e669;
            let _e670 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_78), (&param_79));
            if (_e670.x < 0.5f) {
                let _e673 = weight_1;
                weight_1 = (_e673 * 0.001f);
            }
            let _e675 = weight_1;
            let _e676 = x_1;
            param_80 = _e676;
            let _e677 = y_1;
            param_81 = _e677;
            let _e678 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_80), (&param_81));
            let _e679 = across;
            let _e681 = x_1;
            param_82 = (_e681 + 1i);
            let _e683 = y_1;
            param_83 = _e683;
            let _e684 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
            let _e685 = across;
            let _e687 = x_1;
            param_84 = (_e687 + 2i);
            let _e689 = y_1;
            param_85 = _e689;
            let _e690 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e691 = across;
            let _e696 = light_4;
            light_4 = (_e696 + (max(vec3<f32>(dot(_e678, _e679), dot(_e684, _e685), dot(_e690, _e691)), vec3<f32>(0f, 0f, 0f)) * _e675));
            let _e698 = weight_1;
            let _e699 = total;
            total = (_e699 + _e698);
            continue;
        } else {
            break;
        }
        continuing {
            let _e701 = i_5;
            i_5 = (_e701 + 1i);
        }
    }
    let _e703 = light_4;
    let _e704 = total;
    let _e707 = (_e703 / vec3(max(_e704, 0.000000000001f)));
    let _e708 = inside_3;
    return vec4<f32>(_e707.x, _e707.y, _e707.z, _e708);
}

fn lightmapLight_u0028_vf3_u003b(n_9: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_86: i32;
    var param_87: i32;
    var at_3: vec2<f32>;
    var size_3: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;

    let _e394 = lightmapCoord_1[2u];
    chart = i32((_e394 + 0.5f));
    let _e400 = unnamed.bakedLight[0i][2u];
    width = i32(_e400);
    let _e402 = chart;
    let _e403 = width;
    let _e414 = unnamed.bakedLight[2i][3u];
    let _e416 = chart;
    let _e417 = width;
    param_86 = (_e402 - (i32(floor((f32(_e402) / f32(_e403)))) * _e403));
    param_87 = (i32(_e414) + (_e416 / _e417));
    let _e420 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
    place = _e420;
    let _e423 = unnamed.bakedLight[0i];
    let _e425 = place;
    let _e430 = lightmapCoord_1;
    let _e433 = place;
    at_3 = (((_e423.xy + _e425.xy) + vec2(0.5f)) + (clamp(_e430.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e433.zw - vec2(1f))));
    let _e439 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e439));
    let _e442 = at_3;
    let _e443 = size_3;
    let _e445 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e442 / _e443), 0f);
    light_5 = _e445.xyz;
    let _e447 = at_3;
    let _e451 = unnamed.bakedLight[0i][3u];
    let _e454 = size_3;
    let _e456 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e447 + vec2<f32>(0f, _e451)) / _e454), 0f);
    from_1 = _e456.xyz;
    let _e458 = from_1;
    let _e459 = surfaceNormal_1;
    param_88 = _e459;
    let _e460 = (*n_9);
    param_89 = _e460;
    let _e461 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_88), (&param_89));
    flatLight = (1f + max(dot(_e458, _e461), 0f));
    let _e465 = light_5;
    let _e466 = from_1;
    let _e467 = (*n_9);
    let _e470 = flatLight;
    return (_e465 * clamp(((1f + dot(_e466, _e467)) / _e470), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var phi_5241_: bool;

    phi_5241_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e390 = unnamed.bakedLight[0i][2u];
        phi_5241_ = (_e390 < 0.5f);
    }
    let _e393 = phi_5241_;
    if _e393 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e396 = unnamed.skyLight[1i];
    let _e397 = _e396.xyz;
    let _e403 = lightmapCoord_1[2u];
    if (_e403 > -0.5f) {
        let _e405 = (*n_10);
        param_90 = _e405;
        let _e406 = lightmapLight_u0028_vf3_u003b((&param_90));
        local_14 = vec4<f32>(_e406.x, _e406.y, _e406.z, 1f);
    } else {
        let _e411 = (*n_10);
        param_91 = _e411;
        let _e412 = (*v_5);
        param_92 = _e412;
        let _e413 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_91), (&param_92));
        local_14 = _e413;
    }
    let _e414 = local_14;
    return (vec4<f32>(_e397.x, _e397.y, _e397.z, 1f) * _e414);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4722_: bool;

    phi_4722_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e384 = unnamed.reflectionData[3i][0u];
        phi_4722_ = (_e384 < 0.5f);
    }
    let _e387 = phi_4722_;
    if _e387 {
        return 1f;
    }
    let _e388 = gl_FragCoord_1;
    let _e391 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e388.xy), 0i);
    return _e391.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e382 = (*ndc_3);
    uv_4 = ((_e382.xy * 0.5f) + vec2(0.5f));
    let _e388 = uv_4[1u];
    uv_4[1u] = (1f - _e388);
    let _e391 = uv_4;
    return _e391;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var last_1: f32;
    var found: f32;
    var k_1: i32;
    var f_3: f32;
    var t_3: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_5: f32;
    var param_93: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_94: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_95: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_96: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_97: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_4123_: bool;
    var phi_4130_: bool;
    var phi_4138_: bool;
    var phi_4145_: bool;
    var phi_4278_: bool;
    var phi_4299_: bool;

    let _e437 = unnamed.reflectionData[0i];
    settings = _e437;
    let _e440 = unnamed.reflectionData[1i];
    history = _e440;
    phi_4123_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e445 = unnamed.reflectionData[3i][1u];
        phi_4123_ = (_e445 < 0.5f);
    }
    let _e448 = phi_4123_;
    phi_4130_ = _e448;
    if !(_e448) {
        let _e451 = history[2u];
        phi_4130_ = (_e451 < 0.5f);
    }
    let _e454 = phi_4130_;
    phi_4138_ = _e454;
    if !(_e454) {
        let _e456 = (*roughness_2);
        let _e458 = history[0u];
        phi_4138_ = (_e456 >= _e458);
    }
    let _e461 = phi_4138_;
    phi_4145_ = _e461;
    if !(_e461) {
        let _e464 = settings[0u];
        phi_4145_ = (_e464 <= 0f);
    }
    let _e467 = phi_4145_;
    if _e467 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e468 = (*v_6);
    let _e470 = (*n_11);
    r_1 = reflect(-(_e468), _e470);
    let _e473 = history[0u];
    let _e476 = history[0u];
    let _e477 = (*roughness_2);
    let _e480 = r_1;
    let _e481 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e473), _e476, _e477)) * (1f - smoothstep(0.55f, 0.9f, dot(_e480, _e481))));
    let _e486 = fade_1;
    if (_e486 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e489 = settings[1u];
    reach_2 = _e489;
    let _e491 = settings[3u];
    thickness = _e491;
    let _e493 = settings[2u];
    steps = i32(_e493);
    let _e496 = unnamed_1.camera;
    let _e498 = world_1;
    eyeDistance = distance(_e496.xyz, _e498);
    let _e500 = world_1;
    let _e501 = (*n_11);
    let _e502 = eyeDistance;
    start_1 = (_e500 + (_e501 * max(0.01f, (0.002f * _e502))));
    let _e509 = unnamed.reflectionMatrices[0i];
    let _e510 = start_1;
    origin_1 = (_e509 * vec4<f32>(_e510.x, _e510.y, _e510.z, 1f));
    let _e518 = unnamed.reflectionMatrices[0i];
    let _e519 = r_1;
    along = (_e518 * vec4<f32>(_e519.x, _e519.y, _e519.z, 0f));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e525 = k_1;
        if (_e525 <= 64i) {
            let _e527 = k_1;
            let _e528 = steps;
            if (_e527 > _e528) {
                break;
            }
            let _e530 = k_1;
            let _e532 = steps;
            f_3 = (f32(_e530) / f32(_e532));
            let _e535 = reach_2;
            let _e536 = f_3;
            let _e538 = f_3;
            t_3 = ((_e535 * _e536) * _e538);
            let _e540 = origin_1;
            let _e541 = along;
            let _e542 = t_3;
            clip_1 = (_e540 + (_e541 * _e542));
            let _e546 = clip_1[3u];
            if (_e546 <= 0f) {
                break;
            }
            let _e548 = clip_1;
            let _e551 = clip_1[3u];
            ndc_4 = (_e548.xyz / vec3(_e551));
            let _e554 = ndc_4;
            let _e558 = any((abs(_e554.xy) > vec2<f32>(1f, 1f)));
            phi_4278_ = _e558;
            if !(_e558) {
                let _e561 = ndc_4[2u];
                phi_4278_ = (_e561 > 1f);
            }
            let _e564 = phi_4278_;
            if _e564 {
                break;
            }
            let _e565 = ndc_4;
            param_93 = _e565;
            let _e566 = historyUV_u0028_vf3_u003b((&param_93));
            let _e567 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e566, 0f);
            d_5 = _e567.x;
            let _e569 = d_5;
            let _e570 = (_e569 < 0.9999998f);
            phi_4299_ = _e570;
            if _e570 {
                let _e571 = d_5;
                let _e573 = ndc_4[2u];
                phi_4299_ = (_e571 < _e573);
            }
            let _e576 = phi_4299_;
            if _e576 {
                let _e579 = unnamed.reflectionMatrices[1i];
                let _e580 = ndc_4;
                let _e581 = _e580.xy;
                let _e582 = d_5;
                h_1 = (_e579 * vec4<f32>(_e581.x, _e581.y, _e582, 1f));
                let _e588 = unnamed_1.camera;
                let _e590 = start_1;
                let _e591 = r_1;
                let _e592 = t_3;
                let _e597 = unnamed_1.camera;
                let _e599 = h_1;
                let _e602 = h_1[3u];
                gap_2 = (distance(_e588.xyz, (_e590 + (_e591 * _e592))) - distance(_e597.xyz, (_e599.xyz / vec3(_e602))));
                let _e607 = gap_2;
                let _e608 = thickness;
                let _e609 = t_3;
                let _e610 = last_1;
                if (_e607 < (_e608 + (_e609 - _e610))) {
                    let _e614 = t_3;
                    found = _e614;
                    break;
                }
            }
            let _e615 = t_3;
            last_1 = _e615;
            continue;
        } else {
            break;
        }
        continuing {
            let _e616 = k_1;
            k_1 = (_e616 + 1i);
        }
    }
    let _e618 = found;
    if (_e618 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e620 = last_1;
    lo_3 = _e620;
    let _e621 = found;
    hi_3 = _e621;
    k_2 = 0i;
    loop {
        let _e622 = k_2;
        if (_e622 < 6i) {
            let _e624 = lo_3;
            let _e625 = hi_3;
            mid = (0.5f * (_e624 + _e625));
            let _e628 = origin_1;
            let _e629 = along;
            let _e630 = mid;
            clip_2 = (_e628 + (_e629 * _e630));
            let _e633 = clip_2;
            let _e636 = clip_2[3u];
            ndc_5 = (_e633.xyz / vec3(_e636));
            let _e639 = ndc_5;
            param_94 = _e639;
            let _e640 = historyUV_u0028_vf3_u003b((&param_94));
            let _e641 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e640, 0f);
            d_6 = _e641.x;
            let _e643 = d_6;
            let _e645 = ndc_5[2u];
            if (_e643 < _e645) {
                let _e647 = mid;
                hi_3 = _e647;
            } else {
                let _e648 = mid;
                lo_3 = _e648;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e649 = k_2;
            k_2 = (_e649 + 1i);
        }
    }
    let _e651 = origin_1;
    let _e652 = along;
    let _e653 = hi_3;
    clip_3 = (_e651 + (_e652 * _e653));
    let _e656 = clip_3;
    let _e659 = clip_3[3u];
    ndc_6 = (_e656.xyz / vec3(_e659));
    let _e662 = ndc_6;
    param_95 = _e662;
    let _e663 = historyUV_u0028_vf3_u003b((&param_95));
    uv_5 = _e663;
    let _e664 = uv_5;
    let _e665 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e664, 0f);
    d_7 = _e665.x;
    let _e667 = d_7;
    if (_e667 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e671 = unnamed.reflectionMatrices[1i];
    let _e672 = ndc_6;
    let _e673 = _e672.xy;
    let _e674 = d_7;
    h_2 = (_e671 * vec4<f32>(_e673.x, _e673.y, _e674, 1f));
    let _e679 = h_2;
    let _e682 = h_2[3u];
    hit_2 = (_e679.xyz / vec3(_e682));
    let _e687 = unnamed.reflectionMatrices[2i];
    let _e688 = hit_2;
    before = (_e687 * vec4<f32>(_e688.x, _e688.y, _e688.z, 1f));
    let _e695 = before[3u];
    if (_e695 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e697 = before;
    let _e700 = before[3u];
    previous_1 = (_e697.xyz / vec3(_e700));
    let _e703 = previous_1;
    if any((abs(_e703.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e708 = previous_1;
    param_96 = _e708;
    let _e709 = historyUV_u0028_vf3_u003b((&param_96));
    back = _e709;
    let _e710 = back;
    let _e711 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e710, 0f);
    pd = _e711.x;
    let _e713 = pd;
    if (_e713 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e717 = unnamed.reflectionMatrices[3i];
    let _e718 = previous_1;
    let _e719 = _e718.xy;
    let _e720 = pd;
    ph = (_e717 * vec4<f32>(_e719.x, _e719.y, _e720, 1f));
    let _e725 = thickness;
    let _e728 = unnamed_1.camera;
    let _e730 = hit_2;
    tolerance = max((0.5f * _e725), (0.02f * distance(_e728.xyz, _e730)));
    let _e734 = ph;
    let _e737 = ph[3u];
    let _e740 = hit_2;
    let _e742 = tolerance;
    if (distance((_e734.xyz / vec3(_e737)), _e740) > _e742) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e744 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e744));
    let _e747 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e747));
    let _e752 = back;
    let _e753 = size_4;
    let _e756 = limit_1;
    let _e758 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e752, (vec2(0.5f) / _e753), _e756), 0f);
    c_8 = _e758.xyz;
    let _e760 = (*roughness_2);
    let _e761 = (*roughness_2);
    let _e763 = hi_3;
    let _e766 = unnamed_1.camera;
    let _e768 = hit_2;
    spread = min((((_e760 * _e761) * _e763) / max(distance(_e766.xyz, _e768), 0.1f)), 0.05f);
    let _e773 = spread;
    let _e775 = size_4[1u];
    if ((_e773 * _e775) >= 1f) {
        let _e778 = spread;
        let _e780 = size_4[1u];
        let _e783 = size_4[0u];
        let _e785 = spread;
        o = vec2<f32>(((_e778 * _e780) / _e783), _e785);
        let _e787 = back;
        let _e788 = o;
        let _e790 = size_4;
        let _e793 = limit_1;
        let _e795 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e787 + _e788), (vec2(0.5f) / _e790), _e793), 0f);
        let _e797 = c_8;
        c_8 = (_e797 + _e795.xyz);
        let _e799 = back;
        let _e800 = o;
        let _e802 = size_4;
        let _e805 = limit_1;
        let _e807 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e799 - _e800), (vec2(0.5f) / _e802), _e805), 0f);
        let _e809 = c_8;
        c_8 = (_e809 + _e807.xyz);
        let _e811 = back;
        let _e813 = o[0u];
        let _e815 = o[1u];
        let _e819 = size_4;
        let _e822 = limit_1;
        let _e824 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e811 + vec2<f32>(_e813, -(_e815))), (vec2(0.5f) / _e819), _e822), 0f);
        let _e826 = c_8;
        c_8 = (_e826 + _e824.xyz);
        let _e828 = back;
        let _e830 = o[0u];
        let _e833 = o[1u];
        let _e836 = size_4;
        let _e839 = limit_1;
        let _e841 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e828 + vec2<f32>(-(_e830), _e833)), (vec2(0.5f) / _e836), _e839), 0f);
        let _e843 = c_8;
        c_8 = (_e843 + _e841.xyz);
        let _e845 = c_8;
        c_8 = (_e845 * 0.2f);
    }
    let _e848 = surfaceMode[1u];
    if (_e848 < 0.5f) {
        let _e850 = c_8;
        param_97 = _e850;
        let _e851 = srgbToLinear_u0028_vf3_u003b((&param_97));
        c_8 = _e851;
    }
    let _e854 = unnamed_1.sun[3u];
    let _e856 = c_8;
    c_8 = (_e856 / vec3(max(_e854, 0.000001f)));
    let _e859 = uv_5;
    let _e860 = uv_5;
    let _e864 = back;
    let _e865 = back;
    edge_2 = min(min(_e859, (vec2(1f) - _e860)), min(_e864, (vec2(1f) - _e865)));
    let _e870 = fade_1;
    let _e872 = edge_2[0u];
    let _e874 = edge_2[1u];
    confidence = (_e870 * smoothstep(0f, 0.06f, min(_e872, _e874)));
    let _e878 = hi_3;
    let _e879 = reach_2;
    let _e883 = confidence;
    confidence = (_e883 * (1f - smoothstep(0.75f, 1f, (_e878 / _e879))));
    let _e885 = c_8;
    let _e886 = max(_e885, vec3<f32>(0f, 0f, 0f));
    let _e887 = confidence;
    let _e889 = settings[0u];
    return vec4<f32>(_e886.x, _e886.y, _e886.z, (_e887 * _e889));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: f32;
    var baked: vec4<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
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
    var param_103: i32;
    var param_104: vec3<f32>;
    var scale: f32;
    var param_105: i32;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: f32;
    var param_110: vec2<f32>;
    var param_111: f32;
    var param_112: f32;
    var param_113: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<f32>;
    var param_117: f32;
    var param_118: vec2<f32>;
    var param_119: vec3<f32>;
    var param_120: f32;
    var param_121: vec2<f32>;
    var param_122: f32;
    var param_123: f32;
    var param_124: vec2<f32>;
    var param_125: vec3<f32>;
    var param_126: f32;
    var param_127: vec2<f32>;
    var param_128: f32;
    var param_129: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_130: vec2<f32>;
    var param_131: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_4: vec3<f32>;

    let _e450 = unnamed.localLights[0i][1u];
    intensity = _e450;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e451 = (*n_12);
    param_98 = _e451;
    let _e452 = (*v_7);
    param_99 = _e452;
    let _e453 = (*roughness_3);
    param_100 = _e453;
    let _e454 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_98), (&param_99), (&param_100));
    traced = _e454;
    let _e455 = screenOcclusion_u0028_();
    let _e456 = (*ao_1);
    (*ao_1) = (_e456 * _e455);
    let _e458 = (*n_12);
    param_101 = _e458;
    let _e459 = (*v_7);
    param_102 = _e459;
    let _e460 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    baked = _e460;
    let _e461 = intensity;
    if (_e461 < 0f) {
        let _e463 = baked;
        let _e466 = baked[3u];
        let _e469 = (*base_2);
        let _e471 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e463.xyz, vec3(_e466)) * _e469) * (1f - _e471));
        let _e475 = traced[3u];
        if (_e475 > 0f) {
            let _e477 = (*n_12);
            let _e478 = (*v_7);
            nv = clamp(dot(_e477, _e478), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e481 = (*roughness_3);
            let _e482 = c0_;
            let _e484 = c1_;
            q_15 = ((_e482 * _e481) + _e484);
            let _e487 = q_15[0u];
            let _e489 = q_15[0u];
            let _e491 = nv;
            let _e496 = q_15[0u];
            let _e499 = q_15[1u];
            a004_ = ((min((_e487 * _e489), exp2((-9.28f * _e491))) * _e496) + _e499);
            let _e501 = a004_;
            let _e503 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e501) + _e503.zw);
            let _e506 = traced;
            let _e509 = traced[3u];
            let _e511 = (*base_2);
            let _e512 = (*metallic_1);
            let _e516 = ab[0u];
            let _e519 = ab[1u];
            let _e523 = (*ao_1);
            (*reflection_1) = (((_e506.xyz * _e509) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e511, vec3(_e512)) * _e516) + vec3(_e519))) * _e523);
        }
        let _e525 = ambient;
        let _e526 = (*ao_1);
        let _e528 = (*reflection_1);
        return ((_e525 * _e526) + _e528);
    }
    let _e533 = unnamed.reflectionData[2i][1u];
    layers = max(_e533, 1f);
    let _e535 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e535));
    let _e538 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e538).x) / 6f);
    let _e546 = unnamed.bakedLight[3i][3u];
    if (_e546 > 0f) {
        let _e551 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e551;
        let _e552 = textureDimensions(environmentMapTexture, 0i);
        let _e555 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e552)) / vec2(_e555));
    }
    let _e558 = (*v_7);
    let _e560 = (*n_12);
    r_2 = reflect(-(_e558), _e560);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e565 = unnamed.reflectionData[2i][0u];
    probes = i32(_e565);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e567 = i_6;
        if (_e567 < 4i) {
            let _e569 = i_6;
            let _e570 = probes;
            let _e572 = rest;
            if ((_e569 >= _e570) || (_e572 <= 0f)) {
                break;
            }
            let _e575 = i_6;
            param_103 = _e575;
            let _e576 = world_1;
            param_104 = _e576;
            let _e577 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_103), (&param_104));
            let _e578 = rest;
            w = min(_e577, _e578);
            let _e580 = w;
            if (_e580 <= 0f) {
                continue;
            }
            let _e582 = w;
            let _e583 = i_6;
            let _e589 = unnamed.reflectionData[(5i + (2i * _e583))][3u];
            scale = (_e582 * _e589);
            let _e591 = scale;
            let _e592 = i_6;
            param_105 = _e592;
            let _e593 = world_1;
            param_106 = _e593;
            let _e594 = r_2;
            param_107 = _e594;
            let _e595 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_105), (&param_106), (&param_107));
            param_108 = _e595;
            let _e596 = pitch_3;
            param_109 = _e596;
            let _e597 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_108), (&param_109));
            let _e598 = i_6;
            param_110 = _e597;
            param_111 = f32((_e598 + 1i));
            let _e601 = (*roughness_3);
            param_112 = _e601;
            let _e602 = grid_2;
            param_113 = _e602;
            let _e603 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113));
            let _e605 = prefiltered;
            prefiltered = (_e605 + (_e603 * _e591));
            let _e607 = scale;
            let _e608 = (*n_12);
            param_114 = _e608;
            let _e609 = pitch_3;
            param_115 = _e609;
            let _e610 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
            let _e611 = i_6;
            param_116 = _e610;
            param_117 = f32((_e611 + 1i));
            let _e614 = grid_2;
            param_118 = _e614;
            let _e615 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118));
            let _e617 = irradianceOverPi;
            irradianceOverPi = (_e617 + (_e615 * _e607));
            let _e619 = w;
            let _e620 = rest;
            rest = (_e620 - _e619);
            continue;
        } else {
            break;
        }
        continuing {
            let _e622 = i_6;
            i_6 = (_e622 + 1i);
        }
    }
    let _e624 = rest;
    if (_e624 > 0f) {
        let _e626 = rest;
        let _e627 = intensity;
        let _e629 = r_2;
        param_119 = _e629;
        let _e630 = pitch_3;
        param_120 = _e630;
        let _e631 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_119), (&param_120));
        param_121 = _e631;
        param_122 = 0f;
        let _e632 = (*roughness_3);
        param_123 = _e632;
        let _e633 = grid_2;
        param_124 = _e633;
        let _e634 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_121), (&param_122), (&param_123), (&param_124));
        let _e636 = prefiltered;
        prefiltered = (_e636 + (_e634 * (_e626 * _e627)));
        let _e638 = rest;
        let _e639 = intensity;
        let _e641 = (*n_12);
        param_125 = _e641;
        let _e642 = pitch_3;
        param_126 = _e642;
        let _e643 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_125), (&param_126));
        param_127 = _e643;
        param_128 = 0f;
        let _e644 = grid_2;
        param_129 = _e644;
        let _e645 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_127), (&param_128), (&param_129));
        let _e647 = irradianceOverPi;
        irradianceOverPi = (_e647 + (_e645 * (_e638 * _e639)));
    }
    let _e650 = baked[3u];
    if (_e650 > 0f) {
        let _e652 = baked;
        let _e655 = irradianceOverPi;
        dark = min(1f, (dot(_e652.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e655, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e660 = dark;
        let _e662 = baked[3u];
        let _e664 = prefiltered;
        prefiltered = (_e664 * mix(1f, _e660, _e662));
        let _e666 = irradianceOverPi;
        let _e667 = baked;
        let _e670 = baked[3u];
        irradianceOverPi = mix(_e666, _e667.xyz, vec3(_e670));
    }
    let _e673 = prefiltered;
    let _e674 = traced;
    let _e677 = traced[3u];
    prefiltered = mix(_e673, _e674.xyz, vec3(_e677));
    let _e680 = (*n_12);
    let _e681 = (*v_7);
    let _e684 = (*roughness_3);
    param_130 = vec2<f32>(clamp(dot(_e680, _e681), 0f, 1f), _e684);
    let _e686 = pitch_3;
    param_131 = _e686;
    let _e687 = innerTile_u0028_vf2_u003b_f1_u003b((&param_130), (&param_131));
    lut = _e687;
    let _e688 = lut;
    let _e690 = grid_2;
    let _e692 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e688 + vec2<f32>(0f, 7f)) / _e690), 0f);
    ab_1 = _e692.xy;
    let _e694 = (*base_2);
    let _e695 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e694, vec3(_e695));
    let _e698 = f0_;
    let _e700 = ab_1[0u];
    let _e703 = ab_1[1u];
    f_4 = ((_e698 * _e700) + vec3(_e703));
    let _e706 = (*ao_1);
    let _e707 = prefiltered;
    let _e709 = f_4;
    (*reflection_1) = ((_e707 * _e706) * _e709);
    let _e711 = (*reflection_1);
    let _e712 = (*ao_1);
    let _e713 = irradianceOverPi;
    let _e715 = (*base_2);
    let _e717 = (*metallic_1);
    let _e720 = f_4;
    return (_e711 + ((((_e713 * _e712) * _e715) * (1f - _e717)) * (vec3(1f) - _e720)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e381 = (*index_1);
    let _e383 = (*index_1);
    let _e387 = textureLoad(localLightDataTexture, vec2<i32>((_e381 & 255i), (_e383 >> u32(8i))), 0i);
    return _e387;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_132: i32;
    var param_133: i32;
    var param_134: i32;
    var param_135: i32;

    let _e389 = unnamed.localLights[0i][0u];
    let _e392 = (*tile_1);
    at_4 = ((4i * i32(_e389)) + (4i * _e392));
    let _e395 = at_4;
    param_132 = _e395;
    let _e396 = lightTexel_u0028_i1_u003b((&param_132));
    let _e397 = at_4;
    param_133 = (_e397 + 1i);
    let _e399 = lightTexel_u0028_i1_u003b((&param_133));
    let _e400 = at_4;
    param_134 = (_e400 + 2i);
    let _e402 = lightTexel_u0028_i1_u003b((&param_134));
    let _e403 = at_4;
    param_135 = (_e403 + 3i);
    let _e405 = lightTexel_u0028_i1_u003b((&param_135));
    return mat4x4<f32>(vec4<f32>(_e396.x, _e396.y, _e396.z, _e396.w), vec4<f32>(_e399.x, _e399.y, _e399.z, _e399.w), vec4<f32>(_e402.x, _e402.y, _e402.z, _e402.w), vec4<f32>(_e405.x, _e405.y, _e405.z, _e405.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_15: i32;
    var param_138: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_139: i32;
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
    var phi_3228_: bool;
    var phi_3239_: bool;

    let _e415 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e415));
    let _e419 = size_5[0u];
    tile_2 = vec2((_e419 / 6f));
    let _e422 = (*setting);
    slot = (i32(_e422) - 1i);
    let _e426 = size_5[1u];
    let _e428 = tile_2[1u];
    rows = i32(((_e426 / _e428) + 0.5f));
    let _e432 = (*distanceToLight);
    let _e435 = tile_2[0u];
    footprint = ((2f * _e432) / _e435);
    let _e437 = (*spot);
    if _e437 {
        let _e438 = (*outerCos);
        let _e439 = (*outerCos);
        let _e444 = (*outerCos);
        let _e448 = footprint;
        footprint = (_e448 * min(1f, (sqrt(max(0f, (1f - (_e438 * _e439)))) / max(0.001f, _e444))));
    }
    let _e450 = surfaceNormal_1;
    param_136 = _e450;
    param_137 = vec3<f32>(0f, 1f, 0f);
    let _e451 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_136), (&param_137));
    normal = _e451;
    let _e452 = normal;
    let _e453 = (*l_3);
    nl = dot(_e452, _e453);
    let _e455 = nl;
    if (_e455 < 0f) {
        let _e457 = normal;
        normal = -(_e457);
    }
    let _e459 = world_1;
    let _e460 = footprint;
    let _e461 = normal;
    let _e462 = nl;
    let _e463 = nl;
    let _e469 = (*l_3);
    receiver = (_e459 + (((_e461 * sqrt(max(0f, (1f - (_e462 * _e463))))) + (_e469 * 0.125f)) * _e460));
    let _e474 = (*spot);
    if _e474 {
        local_15 = 0i;
    } else {
        let _e475 = receiver;
        let _e476 = (*position);
        param_138 = (_e475 - _e476);
        let _e478 = pointFace_u0028_vf3_u003b((&param_138));
        local_15 = _e478;
    }
    let _e479 = local_15;
    face_3 = _e479;
    let _e480 = slot;
    let _e481 = rows;
    let _e483 = face_3;
    let _e485 = slot;
    let _e486 = rows;
    cell_1 = vec2<i32>(((_e480 / _e481) + _e483), (_e485 - (i32(floor((f32(_e485) / f32(_e486)))) * _e486)));
    let _e496 = cell_1[1u];
    let _e499 = cell_1[0u];
    param_139 = ((6i * _e496) + _e499);
    let _e501 = localShadowMatrix_u0028_i1_u003b((&param_139));
    let _e502 = receiver;
    clip_4 = (_e501 * vec4<f32>(_e502.x, _e502.y, _e502.z, 1f));
    let _e509 = clip_4[3u];
    if (_e509 <= 0f) {
        return 1f;
    }
    let _e511 = clip_4;
    let _e514 = clip_4[3u];
    p_13 = (_e511.xyz / vec3(_e514));
    let _e518 = p_13[2u];
    let _e519 = (_e518 < 0f);
    phi_3228_ = _e519;
    if !(_e519) {
        let _e522 = p_13[2u];
        phi_3228_ = (_e522 > 1f);
    }
    let _e525 = phi_3228_;
    phi_3239_ = _e525;
    if !(_e525) {
        let _e527 = p_13;
        phi_3239_ = any((abs(_e527.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e533 = phi_3239_;
    if _e533 {
        return 1f;
    }
    let _e534 = p_13;
    uv_6 = ((_e534.xy * 0.5f) + vec2(0.5f));
    let _e540 = uv_6[1u];
    uv_6[1u] = (1f - _e540);
    let _e543 = uv_6;
    let _e544 = tile_2;
    texel_2 = ((_e543 * _e544) - vec2(0.5f));
    let _e548 = texel_2;
    first_1 = (floor(_e548) + vec2(0.5f));
    let _e552 = tile_2;
    let _e553 = cell_1;
    origin_2 = (_e552 * vec2<f32>(_e553));
    let _e556 = origin_2;
    let _e557 = first_1;
    let _e558 = tile_2;
    let _e563 = size_5;
    lo_4 = ((_e556 + clamp(_e557, vec2<f32>(0.5f, 0.5f), (_e558 - vec2(0.5f)))) / _e563);
    let _e565 = origin_2;
    let _e566 = first_1;
    let _e569 = tile_2;
    let _e574 = size_5;
    hi_4 = ((_e565 + clamp((_e566 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e569 - vec2(0.5f)))) / _e574);
    let _e576 = texel_2;
    f_5 = fract(_e576);
    let _e579 = p_13[2u];
    z_2 = (_e579 - 0.0000005f);
    let _e581 = z_2;
    let _e582 = lo_4;
    let _e583 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e582, 0f);
    a_4 = step(_e581, _e583.x);
    let _e586 = z_2;
    let _e588 = hi_4[0u];
    let _e590 = lo_4[1u];
    let _e592 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e588, _e590), 0f);
    b_2 = step(_e586, _e592.x);
    let _e595 = z_2;
    let _e597 = lo_4[0u];
    let _e599 = hi_4[1u];
    let _e601 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e597, _e599), 0f);
    c_9 = step(_e595, _e601.x);
    let _e604 = z_2;
    let _e605 = hi_4;
    let _e606 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e605, 0f);
    d_8 = step(_e604, _e606.x);
    let _e609 = a_4;
    let _e610 = b_2;
    let _e612 = f_5[0u];
    let _e614 = c_9;
    let _e615 = d_8;
    let _e617 = f_5[0u];
    let _e620 = f_5[1u];
    let _e622 = (*setting);
    return mix(mix(mix(_e609, _e610, _e612), mix(_e614, _e615, _e617), _e620), 1f, fract(_e622));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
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

    let _e404 = (*v_8);
    let _e405 = (*l_4);
    param_140 = (_e404 + _e405);
    let _e407 = (*n_13);
    param_141 = _e407;
    let _e408 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    h_3 = _e408;
    let _e409 = (*n_13);
    let _e410 = (*l_4);
    nl_1 = clamp(dot(_e409, _e410), 0f, 1f);
    let _e413 = (*n_13);
    let _e414 = (*v_8);
    nv_1 = clamp(dot(_e413, _e414), 0f, 1f);
    let _e417 = (*n_13);
    let _e418 = h_3;
    nh = clamp(dot(_e417, _e418), 0f, 1f);
    let _e421 = (*v_8);
    let _e422 = h_3;
    vh = clamp(dot(_e421, _e422), 0f, 1f);
    let _e425 = (*roughness_4);
    let _e426 = (*roughness_4);
    alpha = (_e425 * _e426);
    let _e428 = alpha;
    let _e429 = alpha;
    a2_ = (_e428 * _e429);
    let _e431 = nh;
    let _e432 = nh;
    let _e435 = a2_;
    let _e436 = nh;
    let _e438 = nh;
    f_6 = ((1f - (_e431 * _e432)) + ((_e435 * _e436) * _e438));
    let _e441 = a2_;
    let _e442 = f_6;
    let _e444 = f_6;
    distribution = (_e441 / ((3.1415927f * _e442) * _e444));
    let _e447 = nl_1;
    let _e448 = nv_1;
    let _e449 = nv_1;
    let _e451 = a2_;
    let _e454 = a2_;
    let _e458 = nv_1;
    let _e459 = nl_1;
    let _e460 = nl_1;
    let _e462 = a2_;
    let _e465 = a2_;
    smith = ((_e447 * sqrt((((_e448 * _e449) * (1f - _e451)) + _e454))) + (_e458 * sqrt((((_e459 * _e460) * (1f - _e462)) + _e465))));
    let _e470 = smith;
    if (_e470 > 0f) {
        let _e472 = (*highlight);
        let _e473 = distribution;
        let _e475 = smith;
        local_16 = ((_e472 * _e473) * (0.5f / _e475));
    } else {
        local_16 = 0f;
    }
    let _e478 = local_16;
    specular = _e478;
    let _e479 = vh;
    schlick = pow((1f - _e479), 5f);
    let _e482 = (*base_3);
    let _e485 = specular;
    let _e487 = schlick;
    dielectric = mix((_e482 / vec3(3.1415927f)), vec3(_e485), vec3((0.04f + (0.96f * _e487))));
    let _e492 = (*base_3);
    let _e493 = schlick;
    let _e496 = specular;
    metal = (mix(_e492, vec3<f32>(1f, 1f, 1f), vec3(_e493)) * _e496);
    let _e498 = nl_1;
    let _e500 = dielectric;
    let _e501 = metal;
    let _e502 = (*metallic_2);
    return (mix(_e500, _e501, vec3(_e502)) * (3.1415927f * _e498));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_142: vec2<f32>;
    var center_2: vec2<f32>;
    var param_143: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e396 = layer_6;
        if (_e396 < 2i) {
            let _e398 = (*xz_1);
            let _e400 = layer_6;
            let _e403 = layer_6;
            p_14 = ((_e398 * 3.1f) + vec2<f32>((f32(_e400) * 17.3f), (f32(_e403) * 7.9f)));
            let _e408 = p_14;
            cell_2 = floor(_e408);
            let _e410 = cell_2;
            let _e411 = layer_6;
            param_142 = (_e410 + vec2((f32(_e411) * 31f)));
            let _e416 = hash21_u0028_vf2_u003b((&param_142));
            seed = _e416;
            let _e417 = cell_2;
            let _e420 = seed;
            let _e421 = cell_2;
            param_143 = (_e421 + vec2(5.7f));
            let _e424 = hash21_u0028_vf2_u003b((&param_143));
            center_2 = ((_e417 + vec2(0.25f)) + (vec2<f32>(_e420, _e424) * 0.5f));
            let _e428 = (*time_2);
            let _e430 = seed;
            age = fract(((_e428 * 1.1f) + (_e430 * 7.3f)));
            let _e434 = p_14;
            let _e435 = center_2;
            d_9 = (_e434 - _e435);
            let _e437 = d_9;
            r_3 = length(_e437);
            let _e439 = r_3;
            let _e440 = age;
            ring = (_e439 - (_e440 * 0.45f));
            let _e443 = ring;
            let _e446 = ring;
            let _e448 = ring;
            let _e453 = age;
            wave = ((sin((_e443 * 42f)) * exp(((-(_e446) * _e448) * 160f))) * (1f - _e453));
            let _e456 = r_3;
            if (_e456 > 0.0001f) {
                let _e458 = d_9;
                let _e459 = r_3;
                let _e462 = wave;
                local_17 = ((_e458 / vec2(_e459)) * _e462);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e464 = local_17;
            let _e465 = slope_1;
            slope_1 = (_e465 + _e464);
            continue;
        } else {
            break;
        }
        continuing {
            let _e467 = layer_6;
            layer_6 = (_e467 + 1i);
        }
    }
    let _e469 = slope_1;
    return (_e469 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_144: vec3<f32>;
    var cover_3: f32;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: i32;
    var wet: f32;
    var snow: f32;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_151: vec2<f32>;
    var param_152: vec2<f32>;
    var param_153: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_18: vec2<f32>;
    var param_154: vec2<f32>;
    var param_155: f32;
    var level: f32;
    var lying: f32;
    var param_156: vec2<f32>;

    let _e414 = world_1;
    param_144 = _e414;
    let _e415 = shelterCover_u0028_vf3_u003b((&param_144));
    boxes = _e415;
    let _e416 = boxes;
    let _e417 = world_1;
    param_145 = _e417;
    let _e418 = (*geometric);
    param_146 = _e418;
    param_147 = 0i;
    let _e419 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_145), (&param_146), (&param_147));
    cover_3 = max(_e416, _e419);
    let _e424 = unnamed.weatherData[0i][0u];
    let _e428 = unnamed.weatherData[1i][0u];
    let _e429 = cover_3;
    wet = mix(_e424, _e428, _e429);
    snow = 0f;
    let _e434 = unnamed.weatherData[0i][2u];
    let _e438 = unnamed.weatherData[1i][1u];
    if ((_e434 + _e438) > 0f) {
        let _e444 = unnamed.weatherData[0i][2u];
        let _e448 = unnamed.weatherData[1i][1u];
        let _e449 = boxes;
        let _e450 = world_1;
        param_148 = _e450;
        let _e451 = (*geometric);
        param_149 = _e451;
        param_150 = 1i;
        let _e452 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_148), (&param_149), (&param_150));
        snow = mix(_e444, _e448, max(_e449, _e452));
    }
    let _e458 = unnamed.weatherData[0i][1u];
    let _e459 = cover_3;
    puddles = (_e458 * (1f - _e459));
    let _e465 = unnamed.weatherData[20i][3u];
    let _e466 = cover_3;
    rings = (_e465 * (1f - _e466));
    let _e470 = (*geometric)[1u];
    up_1 = clamp(_e470, 0f, 1f);
    let _e472 = world_1;
    let _e477 = unnamed.weatherData[2i][3u];
    xz_2 = (_e472.xz / vec2(max(_e477, 0.001f)));
    let _e481 = xz_2;
    param_151 = _e481;
    let _e482 = noise2_u0028_vf2_u003b((&param_151));
    let _e484 = xz_2;
    param_152 = ((_e484 * 2.7f) + vec2(3.1f));
    let _e488 = noise2_u0028_vf2_u003b((&param_152));
    let _e491 = xz_2;
    param_153 = ((_e491 * 7.3f) + vec2(1.7f));
    let _e495 = noise2_u0028_vf2_u003b((&param_153));
    pattern = (((0.62f * _e482) + (0.26f * _e488)) + (0.12f * _e495));
    let _e498 = wet;
    if (_e498 > 0f) {
        let _e500 = wet;
        let _e501 = up_1;
        let _e505 = pattern;
        w_1 = ((_e500 * (0.45f + (0.55f * _e501))) * (0.85f + (0.3f * _e505)));
        let _e509 = w_1;
        w_1 = clamp(_e509, 0f, 1f);
        let _e511 = w_1;
        let _e513 = (*metallic_3);
        let _e517 = (*base_4);
        (*base_4) = (_e517 * (1f - ((0.5f * _e511) * (1f - _e513))));
        let _e519 = (*roughness_5);
        let _e520 = (*roughness_5);
        let _e522 = w_1;
        (*roughness_5) = mix(_e519, min(_e520, 0.12f), _e522);
    }
    let _e524 = puddles;
    let _e526 = up_1;
    if ((_e524 > 0f) && (_e526 > 0.9f)) {
        let _e529 = puddles;
        let _e532 = puddles;
        let _e535 = pattern;
        let _e538 = up_1;
        water = (smoothstep(((1f - _e529) - 0.04f), ((1f - _e532) + 0.04f), (1f - _e535)) * smoothstep(0.9f, 0.97f, _e538));
        let _e541 = water;
        let _e543 = (*metallic_3);
        let _e547 = (*base_4);
        (*base_4) = (_e547 * (1f - ((0.35f * _e541) * (1f - _e543))));
        let _e549 = (*metallic_3);
        let _e550 = water;
        (*metallic_3) = mix(_e549, 0f, _e550);
        let _e552 = (*roughness_5);
        let _e553 = water;
        (*roughness_5) = mix(_e552, 0.02f, _e553);
        let _e555 = (*ao_2);
        let _e556 = water;
        (*ao_2) = mix(_e555, 1f, _e556);
        let _e558 = rings;
        if (_e558 > 0f) {
            let _e560 = rings;
            let _e561 = world_1;
            param_154 = _e561.xz;
            let _e565 = unnamed_1.camera[3u];
            param_155 = _e565;
            let _e566 = ripples_u0028_vf2_u003b_f1_u003b((&param_154), (&param_155));
            local_18 = (_e566 * _e560);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e568 = local_18;
        slope_2 = _e568;
        let _e569 = (*n_14);
        let _e571 = slope_2[0u];
        let _e574 = slope_2[1u];
        let _e578 = water;
        (*n_14) = normalize(mix(_e569, normalize(vec3<f32>(-(_e571), 1f, -(_e574))), vec3(_e578)));
    }
    let _e582 = snow;
    if (_e582 > 0f) {
        let _e584 = up_1;
        level = smoothstep(0.35f, 0.8f, _e584);
        let _e586 = level;
        let _e587 = snow;
        let _e590 = snow;
        let _e593 = pattern;
        let _e596 = world_1;
        param_156 = (_e596.xz * 9.1f);
        let _e599 = noise2_u0028_vf2_u003b((&param_156));
        lying = (_e586 * smoothstep(((1f - _e587) - 0.1f), ((1f - _e590) + 0.1f), ((1f - (0.5f * _e593)) - (0.5f * _e599))));
        let _e604 = lying;
        snowCover = _e604;
        let _e605 = (*base_4);
        let _e606 = lying;
        (*base_4) = mix(_e605, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e606));
        let _e609 = (*metallic_3);
        let _e610 = lying;
        (*metallic_3) = mix(_e609, 0f, _e610);
        let _e612 = (*roughness_5);
        let _e613 = lying;
        (*roughness_5) = mix(_e612, 0.7f, _e613);
        let _e615 = (*ao_2);
        let _e616 = lying;
        (*ao_2) = mix(_e615, 1f, _e616);
        let _e618 = (*n_14);
        let _e619 = (*geometric);
        let _e620 = lying;
        (*n_14) = normalize(mix(_e618, _e619, vec3(_e620)));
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
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;

    let _e395 = world_1;
    let _e396 = dpdx(_e395);
    dx = _e396;
    let _e397 = world_1;
    let _e398 = dpdy(_e397);
    dy = _e398;
    let _e399 = coord_1;
    let _e400 = dpdx(_e399);
    uvX = _e400;
    let _e401 = coord_1;
    let _e402 = dpdy(_e401);
    uvY = _e402;
    let _e404 = uvX[0u];
    let _e406 = uvY[1u];
    let _e409 = uvX[1u];
    let _e411 = uvY[0u];
    det_1 = ((_e404 * _e406) - (_e409 * _e411));
    let _e414 = det_1;
    let _e415 = det_1;
    let _e417 = uvX;
    let _e418 = uvX;
    let _e421 = uvY;
    let _e422 = uvY;
    if ((_e414 * _e415) <= ((0.0000000001f * dot(_e417, _e418)) * dot(_e421, _e422))) {
        let _e426 = (*n_15);
        return _e426;
    }
    let _e427 = dx;
    let _e429 = uvY[1u];
    let _e431 = dy;
    let _e433 = uvX[1u];
    let _e436 = det_1;
    du = (((_e427 * _e429) - (_e431 * _e433)) * sign(_e436));
    let _e439 = dy;
    let _e441 = uvX[0u];
    let _e443 = dx;
    let _e445 = uvY[0u];
    let _e448 = det_1;
    dv = (((_e439 * _e441) - (_e443 * _e445)) * sign(_e448));
    let _e451 = du;
    let _e452 = (*n_15);
    let _e453 = (*n_15);
    let _e454 = du;
    tangent = (_e451 - (_e452 * dot(_e453, _e454)));
    let _e458 = tangent;
    let _e459 = tangent;
    let _e461 = du;
    let _e462 = du;
    if (dot(_e458, _e459) <= (0.0000000001f * dot(_e461, _e462))) {
        let _e466 = (*n_15);
        return _e466;
    }
    let _e467 = tangent;
    tangent = normalize(_e467);
    let _e469 = (*n_15);
    let _e470 = tangent;
    bitangent = cross(_e469, _e470);
    let _e472 = bitangent;
    let _e473 = dv;
    handedness = dot(_e472, _e473);
    let _e475 = handedness;
    let _e476 = handedness;
    let _e478 = dv;
    let _e479 = dv;
    if ((_e475 * _e476) <= (0.0000000001f * dot(_e478, _e479))) {
        let _e483 = (*n_15);
        return _e483;
    }
    let _e484 = (*sampleRGB);
    local_19 = ((_e484 * 2f) - vec3(1f));
    let _e490 = unnamed_1.emissionNormal[3u];
    let _e491 = local_19;
    let _e493 = (_e491.xy * _e490);
    local_19[0u] = _e493.x;
    local_19[1u] = _e493.y;
    let _e498 = tangent;
    let _e500 = local_19[0u];
    let _e502 = bitangent;
    let _e503 = handedness;
    let _e507 = local_19[1u];
    let _e510 = (*n_15);
    let _e512 = local_19[2u];
    param_157 = (((_e498 * _e500) + ((_e502 * sign(_e503)) * _e507)) + (_e510 * _e512));
    let _e515 = (*n_15);
    param_158 = _e515;
    let _e516 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_157), (&param_158));
    return _e516;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: f32;
    var param_169: f32;
    var param_170: f32;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var l_5: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var local_20: f32;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec2<f32>;
    var param_183: f32;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var param_187: f32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_21: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_191: i32;
    var entry: vec2<f32>;
    var local_22: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_192: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_193: i32;
    var intensity_1: vec4<f32>;
    var param_194: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_195: i32;
    var settings_1: vec4<f32>;
    var param_196: i32;
    var angle: f32;
    var param_197: f32;
    var param_198: bool;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: f32;
    var param_202: f32;
    var reflected: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: f32;
    var param_205: f32;
    var param_206: f32;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: f32;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: f32;
    var param_219: f32;
    var param_220: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: f32;
    var param_227: vec3<f32>;
    var view_1: i32;
    var param_228: i32;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: f32;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var radiance: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var phi_5928_: bool;
    var phi_6017_: bool;
    var phi_6025_: bool;
    var phi_6033_: bool;
    var phi_6048_: bool;

    let _e524 = unnamed_1.baseFactor;
    let _e525 = albedo_1;
    base_5 = (_e524 * _e525);
    let _e528 = unnamed_1.emissionNormal;
    emission = _e528.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e530 = surfaceNormal_1;
    param_159 = _e530;
    param_160 = vec3<f32>(0f, 1f, 0f);
    let _e531 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
    n_16 = _e531;
    let _e532 = world_1;
    let _e533 = dpdx(_e532);
    dpdx_4 = _e533;
    let _e534 = world_1;
    let _e535 = dpdy(_e534);
    dpdy_4 = _e535;
    let _e537 = gl_FragCoord_1[2u];
    let _e538 = dpdx(_e537);
    let _e540 = gl_FragCoord_1[2u];
    let _e541 = dpdy(_e540);
    depthSlope_2 = vec2<f32>(_e538, _e541);
    let _e544 = metalRoughOcclusion[3u];
    if (_e544 > 0.5f) {
        let _e546 = mapRegion;
        tile_3 = (_e546.zw * 0.5f);
        let _e549 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e549)));
        let _e554 = mapRegion;
        let _e556 = coord_1;
        let _e557 = tile_3;
        let _e559 = edge_3;
        let _e560 = edge_3;
        let _e561 = tile_3;
        let _e562 = edge_3;
        uv_7 = (_e554.xy + clamp((_e556 * _e557), _e559, max(_e560, (_e561 - _e562))));
        let _e567 = uv_7;
        let _e568 = textureSample(atlasTexture, atlasSampler, _e567);
        colorMap = _e568;
        let _e569 = colorMap;
        param_161 = _e569.xyz;
        let _e571 = srgbToLinear_u0028_vf3_u003b((&param_161));
        let _e573 = colorMap[3u];
        let _e578 = base_5;
        base_5 = (_e578 * vec4<f32>(_e571.x, _e571.y, _e571.z, _e573));
        let _e580 = uv_7;
        let _e582 = tile_3[0u];
        let _e585 = textureSample(atlasTexture, atlasSampler, (_e580 + vec2<f32>(_e582, 0f)));
        let _e586 = n_16;
        param_162 = _e586;
        param_163 = _e585.xyz;
        let _e588 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_162), (&param_163));
        n_16 = _e588;
        let _e589 = uv_7;
        let _e591 = tile_3[1u];
        let _e594 = textureSample(atlasTexture, atlasSampler, (_e589 + vec2<f32>(0f, _e591)));
        orm = _e594.xyz;
        let _e596 = uv_7;
        let _e597 = tile_3;
        let _e599 = textureSample(atlasTexture, atlasSampler, (_e596 + _e597));
        param_164 = _e599.xyz;
        let _e601 = srgbToLinear_u0028_vf3_u003b((&param_164));
        let _e602 = emission;
        emission = (_e602 * _e601);
    }
    let _e605 = metalRoughOcclusion[0u];
    let _e607 = orm[2u];
    metallic_4 = clamp((_e605 * _e607), 0f, 1f);
    let _e611 = metalRoughOcclusion[1u];
    let _e613 = orm[1u];
    roughness_6 = clamp((_e611 * _e613), 0.045f, 1f);
    let _e617 = orm[0u];
    let _e619 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e617, _e619);
    let _e622 = unnamed_1.drawThin;
    thin = _e622.xyz;
    let _e627 = unnamed.weatherData[1i][3u];
    let _e628 = (_e627 > 0f);
    phi_5928_ = _e628;
    if !(_e628) {
        let _e632 = unnamed.weatherData[0i];
        let _e635 = unnamed.weatherData[0i];
        let _e640 = unnamed.weatherData[1i][0u];
        let _e645 = unnamed.weatherData[1i][1u];
        phi_5928_ = (((dot(_e632, _e635) + _e640) + _e645) > 0f);
    }
    let _e649 = phi_5928_;
    weather = _e649;
    if NO_WEATHER {
        weather = false;
    }
    let _e650 = weather;
    if _e650 {
        let _e651 = base_5;
        b_3 = _e651.xyz;
        let _e653 = surfaceNormal_1;
        param_165 = _e653;
        param_166 = vec3<f32>(0f, 1f, 0f);
        let _e654 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
        let _e655 = b_3;
        param_167 = _e655;
        let _e656 = metallic_4;
        param_168 = _e656;
        let _e657 = roughness_6;
        param_169 = _e657;
        let _e658 = ao_3;
        param_170 = _e658;
        let _e659 = n_16;
        param_171 = _e659;
        param_172 = _e654;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172));
        let _e660 = param_167;
        b_3 = _e660;
        let _e661 = param_168;
        metallic_4 = _e661;
        let _e662 = param_169;
        roughness_6 = _e662;
        let _e663 = param_170;
        ao_3 = _e663;
        let _e664 = param_171;
        n_16 = _e664;
        let _e665 = b_3;
        base_5[0u] = _e665.x;
        base_5[1u] = _e665.y;
        base_5[2u] = _e665.z;
    }
    let _e672 = base_5;
    shadedBase = _e672.xyz;
    let _e674 = metallic_4;
    let _e676 = snowCover;
    let _e679 = thin;
    thin = (_e679 * ((1f - _e674) * (1f - _e676)));
    let _e681 = thin;
    translucent = any((_e681 > vec3<f32>(0f, 0f, 0f)));
    let _e684 = shadedBase;
    let _e685 = thin;
    let _e690 = shadedBase;
    shadedBase = (_e690 / max(vec3<f32>(1f, 1f, 1f), (_e684 * (vec3(1f) + _e685))));
    let _e692 = shadedBase;
    let _e693 = thin;
    farBase = (_e692 * _e693);
    let _e696 = unnamed_1.camera;
    let _e698 = world_1;
    param_173 = (_e696.xyz - _e698);
    let _e700 = n_16;
    param_174 = _e700;
    let _e701 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_173), (&param_174));
    v_9 = _e701;
    let _e703 = unnamed_1.sun;
    param_175 = _e703.xyz;
    param_176 = vec3<f32>(0f, 0f, 0f);
    let _e705 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    l_5 = _e705;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6017_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e709 = unnamed.cascadeView[3u];
        phi_6017_ = (_e709 < 0.5f);
    }
    let _e712 = phi_6017_;
    phi_6025_ = _e712;
    if !(_e712) {
        let _e714 = n_16;
        let _e715 = l_5;
        phi_6025_ = (dot(_e714, _e715) > 0f);
    }
    let _e719 = phi_6025_;
    let _e720 = translucent;
    let _e721 = (_e719 || _e720);
    phi_6033_ = _e721;
    if !(_e721) {
        let _e723 = debugView_u0028_();
        phi_6033_ = (_e723 == 9i);
    }
    let _e726 = phi_6033_;
    if _e726 {
        let _e727 = surfaceNormal_1;
        param_177 = _e727;
        let _e728 = n_16;
        param_178 = _e728;
        let _e729 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
        let _e730 = translucent;
        phi_6048_ = _e730;
        if _e730 {
            let _e731 = n_16;
            let _e732 = l_5;
            phi_6048_ = (dot(_e731, _e732) < 0f);
        }
        let _e736 = phi_6048_;
        if _e736 {
            let _e739 = unnamed_1.drawThin[3u];
            local_20 = _e739;
        } else {
            local_20 = 0f;
        }
        param_179 = _e729;
        let _e740 = dpdx_4;
        param_180 = _e740;
        let _e741 = dpdy_4;
        param_181 = _e741;
        let _e742 = depthSlope_2;
        param_182 = _e742;
        let _e743 = local_20;
        param_183 = _e743;
        let _e744 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
        shadow_1 = _e744;
        let _e745 = shadow_1;
        if (_e745 > 0f) {
            let _e747 = shadedBase;
            param_184 = _e747;
            let _e748 = metallic_4;
            param_185 = _e748;
            let _e749 = roughness_6;
            param_186 = _e749;
            param_187 = 1f;
            let _e750 = n_16;
            param_188 = _e750;
            let _e751 = v_9;
            param_189 = _e751;
            let _e752 = l_5;
            param_190 = _e752;
            let _e753 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190));
            direct_1 = _e753;
            let _e754 = translucent;
            if _e754 {
                let _e755 = farBase;
                let _e756 = n_16;
                let _e757 = l_5;
                let _e763 = direct_1;
                direct_1 = (_e763 + (_e755 * (0.96f * max(-(dot(_e756, _e757)), 0f))));
            }
            let _e767 = unnamed.skyLight[0i];
            let _e769 = shadow_1;
            let _e771 = direct_1;
            direct_1 = (_e771 * (_e767.xyz * _e769));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e776 = unnamed.localLights[0i][0u];
    clustered = (_e776 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e778 = clustered;
    if _e778 {
        let _e781 = unnamed.localLights[1i];
        grid_3 = _e781;
        let _e784 = unnamed.localLights[2i];
        slices = _e784;
        let _e785 = screenPosition;
        let _e788 = screenPosition[2u];
        ndc_7 = (_e785.xy / vec2(_e788));
        let _e791 = ndc_7;
        let _e795 = grid_3;
        let _e799 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e791 * 0.5f) + vec2(0.5f)) * _e795.xy)), vec2<f32>(0f, 0f), (_e799.xy - vec2(1f))));
        let _e805 = world_1;
        let _e807 = unnamed_1.camera;
        range_1 = length((_e805 - _e807.xyz));
        let _e811 = range_1;
        let _e813 = slices[0u];
        if (_e811 <= _e813) {
            local_21 = 0i;
        } else {
            let _e815 = range_1;
            let _e817 = slices[0u];
            let _e821 = slices[1u];
            local_21 = i32(floor((log((_e815 / _e817)) * _e821)));
        }
        let _e825 = local_21;
        slice = _e825;
        let _e826 = slice;
        let _e828 = grid_3[2u];
        if (_e826 < i32(_e828)) {
            let _e831 = slice;
            let _e833 = grid_3[1u];
            let _e837 = tile_4[1u];
            let _e840 = grid_3[0u];
            let _e844 = tile_4[0u];
            cluster = ((((_e831 * i32(_e833)) + _e837) * i32(_e840)) + _e844);
            let _e847 = grid_3[3u];
            let _e849 = cluster;
            param_191 = (i32(_e847) + (_e849 / 2i));
            let _e852 = lightTexel_u0028_i1_u003b((&param_191));
            ranges = _e852;
            let _e853 = cluster;
            if ((_e853 & 1i) == 0i) {
                let _e856 = ranges;
                local_22 = _e856.xy;
            } else {
                let _e858 = ranges;
                local_22 = _e858.zw;
            }
            let _e860 = local_22;
            entry = _e860;
            let _e862 = entry[0u];
            first_2 = i32(_e862);
            let _e865 = entry[1u];
            count_4 = i32(_e865);
        }
    }
    k_3 = 0i;
    loop {
        let _e867 = k_3;
        let _e868 = count_4;
        if (_e867 < _e868) {
            let _e870 = first_2;
            let _e871 = k_3;
            item = (_e870 + _e871);
            let _e876 = unnamed.localLights[2i][2u];
            let _e878 = item;
            param_192 = (i32(_e876) + (_e878 / 4i));
            let _e881 = lightTexel_u0028_i1_u003b((&param_192));
            let _e882 = item;
            let _e883 = (_e882 & 3i);
            i_7 = i32(select(select(select(_e881[0i], _e881[1i], (1i == _e883)), _e881[2i], (2i == _e883)), _e881[3i], (3i == _e883)));
            let _e899 = i_7;
            offset_13 = (4i * _e899);
            let _e901 = offset_13;
            param_193 = _e901;
            let _e902 = lightTexel_u0028_i1_u003b((&param_193));
            source = _e902;
            let _e903 = offset_13;
            param_194 = (_e903 + 1i);
            let _e905 = lightTexel_u0028_i1_u003b((&param_194));
            intensity_1 = _e905;
            let _e906 = intensity_1;
            if !(any((_e906.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e911 = source;
            let _e913 = world_1;
            delta_1 = (_e911.xyz - _e913);
            let _e915 = delta_1;
            let _e916 = delta_1;
            d2_ = dot(_e915, _e916);
            let _e919 = source[3u];
            let _e921 = source[3u];
            r2_ = (_e919 * _e921);
            let _e923 = d2_;
            let _e925 = d2_;
            let _e926 = r2_;
            if ((_e923 <= 0.00000000000000000001f) || (_e925 >= _e926)) {
                continue;
            }
            let _e929 = delta_1;
            let _e930 = d2_;
            toward = (_e929 * inverseSqrt(_e930));
            let _e933 = n_16;
            let _e934 = toward;
            let _e937 = translucent;
            if ((dot(_e933, _e934) <= 0f) && !(_e937)) {
                continue;
            }
            let _e940 = d2_;
            let _e941 = r2_;
            ratio = (_e940 / _e941);
            let _e943 = ratio;
            let _e944 = ratio;
            cutoff = max(0f, (1f - (_e943 * _e944)));
            let _e948 = cutoff;
            let _e949 = cutoff;
            let _e951 = d2_;
            attenuation = ((_e948 * _e949) / max(_e951, 0.0001f));
            let _e955 = intensity_1[3u];
            spot_1 = (_e955 > 0.5f);
            let _e957 = offset_13;
            param_195 = (_e957 + 2i);
            let _e959 = lightTexel_u0028_i1_u003b((&param_195));
            cone = _e959;
            let _e960 = offset_13;
            param_196 = (_e960 + 3i);
            let _e962 = lightTexel_u0028_i1_u003b((&param_196));
            settings_1 = _e962;
            let _e963 = spot_1;
            if _e963 {
                let _e964 = cone;
                let _e966 = toward;
                angle = dot(_e964.xyz, -(_e966));
                let _e969 = angle;
                let _e971 = cone[3u];
                if (_e969 <= _e971) {
                    continue;
                }
                let _e974 = settings_1[0u];
                let _e976 = cone[3u];
                if (_e974 > _e976) {
                    let _e979 = cone[3u];
                    let _e981 = settings_1[0u];
                    let _e982 = angle;
                    let _e984 = attenuation;
                    attenuation = (_e984 * smoothstep(_e979, _e981, _e982));
                }
            }
            let _e987 = settings_1[1u];
            if (_e987 > 0.5f) {
                let _e989 = d2_;
                let _e992 = settings_1[1u];
                param_197 = _e992;
                let _e993 = spot_1;
                param_198 = _e993;
                let _e994 = source;
                param_199 = _e994.xyz;
                let _e996 = toward;
                param_200 = _e996;
                param_201 = sqrt(_e989);
                let _e998 = cone[3u];
                param_202 = _e998;
                let _e999 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201), (&param_202));
                let _e1000 = attenuation;
                attenuation = (_e1000 * _e999);
            }
            let _e1002 = shadedBase;
            param_203 = _e1002;
            let _e1003 = metallic_4;
            param_204 = _e1003;
            let _e1004 = roughness_6;
            param_205 = _e1004;
            let _e1006 = settings_1[3u];
            param_206 = _e1006;
            let _e1007 = n_16;
            param_207 = _e1007;
            let _e1008 = v_9;
            param_208 = _e1008;
            let _e1009 = toward;
            param_209 = _e1009;
            let _e1010 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
            reflected = _e1010;
            let _e1011 = translucent;
            if _e1011 {
                let _e1012 = farBase;
                let _e1013 = n_16;
                let _e1014 = toward;
                let _e1020 = reflected;
                reflected = (_e1020 + (_e1012 * (0.96f * max(-(dot(_e1013, _e1014)), 0f))));
            }
            let _e1022 = reflected;
            let _e1023 = intensity_1;
            let _e1026 = attenuation;
            let _e1029 = direct_1;
            direct_1 = (_e1029 + ((_e1022 * _e1023.xyz) * (_e1026 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1031 = k_3;
            k_3 = (_e1031 + 1i);
        }
    }
    let _e1033 = shadedBase;
    param_210 = _e1033;
    let _e1034 = metallic_4;
    param_211 = _e1034;
    let _e1035 = roughness_6;
    param_212 = _e1035;
    let _e1036 = ao_3;
    param_213 = _e1036;
    let _e1037 = n_16;
    param_214 = _e1037;
    let _e1038 = v_9;
    param_215 = _e1038;
    let _e1039 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
    let _e1040 = param_216;
    reflection_2 = _e1040;
    ambient_1 = _e1039;
    let _e1041 = translucent;
    if _e1041 {
        let _e1042 = n_16;
        let _e1044 = farBase;
        param_217 = _e1044;
        param_218 = 0f;
        param_219 = 1f;
        let _e1045 = ao_3;
        param_220 = _e1045;
        param_221 = -(_e1042);
        let _e1046 = v_9;
        param_222 = _e1046;
        let _e1047 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223));
        let _e1048 = param_223;
        mirrored = _e1048;
        behind_1 = _e1047;
        let _e1049 = behind_1;
        let _e1050 = mirrored;
        let _e1052 = ambient_1;
        ambient_1 = (_e1052 + (_e1049 - _e1050));
    }
    let _e1054 = shadedBase;
    param_224 = _e1054;
    let _e1055 = metallic_4;
    param_225 = _e1055;
    let _e1056 = ao_3;
    param_226 = _e1056;
    let _e1057 = n_16;
    param_227 = _e1057;
    let _e1058 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_224), (&param_225), (&param_226), (&param_227));
    flash_1 = _e1058;
    let _e1059 = debugView_u0028_();
    view_1 = _e1059;
    let _e1060 = view_1;
    if (_e1060 != 0i) {
        let _e1062 = direct_1;
        let _e1063 = flash_1;
        let _e1067 = unnamed_1.sun[3u];
        let _e1069 = ambient_1;
        let _e1070 = reflection_2;
        let _e1074 = unnamed_1.sun[3u];
        let _e1076 = reflection_2;
        let _e1079 = unnamed_1.sun[3u];
        let _e1081 = view_1;
        param_228 = _e1081;
        let _e1082 = base_5;
        param_229 = _e1082.xyz;
        let _e1084 = n_16;
        param_230 = _e1084;
        let _e1085 = roughness_6;
        param_231 = _e1085;
        param_232 = ((_e1062 + _e1063) * _e1067);
        param_233 = ((_e1069 - _e1070) * _e1074);
        param_234 = (_e1076 * _e1079);
        let _e1086 = shadow_1;
        param_235 = _e1086;
        let _e1087 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235));
        return _e1087;
    }
    let _e1088 = flash_1;
    let _e1089 = ambient_1;
    ambient_1 = (_e1089 + _e1088);
    let _e1091 = direct_1;
    let _e1092 = ambient_1;
    let _e1094 = emission;
    param_236 = ((_e1091 + _e1092) + _e1094);
    let _e1096 = applyHaze_u0028_vf3_u003b((&param_236));
    let _e1099 = unnamed_1.sun[3u];
    radiance = (_e1096 * _e1099);
    let _e1102 = surfaceMode[1u];
    if (_e1102 > 0.5f) {
        let _e1104 = radiance;
        let _e1107 = clamp(_e1104, vec3(0f), vec3(65504f));
        let _e1109 = base_5[3u];
        return vec4<f32>(_e1107.x, _e1107.y, _e1107.z, _e1109);
    }
    let _e1114 = radiance;
    param_237 = _e1114;
    let _e1115 = linearToSrgb_u0028_vf3_u003b((&param_237));
    let _e1117 = base_5[3u];
    return vec4<f32>(_e1115.x, _e1115.y, _e1115.z, _e1117);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_23: vec4<f32>;
    var param_238: vec3<f32>;
    var param_239: f32;
    var param_240: vec3<f32>;
    var param_241: vec2<f32>;
    var local_24: vec4<f32>;
    var param_242: i32;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: f32;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var base_6: vec4<f32>;
    var n_17: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec2<f32>;
    var param_254: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: i32;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: f32;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_266: vec2<f32>;
    var mottling: f32;
    var param_267: vec2<f32>;
    var local_25: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_268: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_269: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_270: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_271: f32;
    var param_272: f32;
    var param_273: vec3<f32>;
    var param_274: vec2<f32>;
    var phi_7061_: bool;

    snowCover = 0f;
    let _e454 = gl_FragCoord_1;
    let _e457 = unnamed_1.pixelToNdc;
    let _e461 = unnamed_1.pixelToNdc;
    let _e463 = ((_e454.xy * _e457.xy) + _e461.zw);
    let _e466 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e463.x, _e463.y, 1f, _e466);
    let _e471 = unnamed_1.drawMaterial;
    surfaceMode = _e471;
    let _e473 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e473;
    let _e475 = unnamed_1.drawRegion;
    mapRegion = _e475;
    let _e477 = surfaceMode[0u];
    kind = _e477;
    let _e478 = kind;
    if (_e478 == 8f) {
        let _e480 = physicalColor_u0028_();
        pixel = _e480;
        let _e481 = debugView_u0028_();
        if (_e481 == 0i) {
            let _e483 = softEdge_u0028_();
            let _e485 = pixel[3u];
            pixel[3u] = (_e485 * _e483);
        }
        return;
    }
    let _e488 = world_1;
    let _e490 = unnamed_1.camera;
    path_1 = (_e488 - _e490.xyz);
    let _e493 = path_1;
    dist_1 = max(0.001f, length(_e493));
    let _e496 = path_1;
    let _e497 = dist_1;
    ray_1 = (_e496 / vec3(_e497));
    let _e500 = ray_1;
    let _e502 = unnamed_1.sun;
    light_6 = max(0f, dot(_e500, _e502.xyz));
    let _e506 = screenPosition;
    let _e509 = screenPosition[2u];
    ndc_8 = (_e506.xy / vec2(_e509));
    let _e512 = debugView_u0028_();
    view_2 = _e512;
    let _e513 = kind;
    if (_e513 == 7f) {
        let _e515 = view_2;
        if (_e515 == 0i) {
            let _e517 = ray_1;
            param_238 = _e517;
            let _e518 = light_6;
            param_239 = _e518;
            let _e519 = sky_u0028_vf3_u003b_f1_u003b((&param_238), (&param_239));
            param_240 = _e519;
            let _e520 = ndc_8;
            param_241 = _e520;
            let _e521 = grade_u0028_vf3_u003b_vf2_u003b((&param_240), (&param_241));
            local_23 = vec4<f32>(_e521.x, _e521.y, _e521.z, 1f);
        } else {
            let _e526 = view_2;
            let _e528 = view_2;
            if ((_e526 == 5i) || (_e528 > 9i)) {
                let _e531 = view_2;
                param_242 = _e531;
                param_243 = vec3<f32>(0f, 0f, 0f);
                param_244 = vec3<f32>(0f, 0f, 0f);
                param_245 = 1f;
                param_246 = vec3<f32>(0f, 0f, 0f);
                param_247 = vec3<f32>(0f, 0f, 0f);
                param_248 = vec3<f32>(0f, 0f, 0f);
                param_249 = 1f;
                let _e532 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247), (&param_248), (&param_249));
                local_24 = _e532;
            } else {
                local_24 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e533 = local_24;
            local_23 = _e533;
        }
        let _e534 = local_23;
        pixel = _e534;
        return;
    }
    let _e535 = albedo_1;
    let _e536 = coord_1;
    let _e537 = textureSample(atlasTexture, atlasSampler, _e536);
    base_6 = (_e535 * _e537);
    let _e539 = surfaceNormal_1;
    n_17 = normalize(_e539);
    let _e542 = unnamed_1.sun;
    let _e544 = ray_1;
    h_4 = normalize((_e542.xyz - _e544));
    let _e547 = base_6;
    rgb = _e547.xyz;
    let _e549 = world_1;
    let _e550 = dpdx(_e549);
    let _e551 = world_1;
    let _e552 = dpdy(_e551);
    let _e554 = gl_FragCoord_1[2u];
    let _e555 = dpdx(_e554);
    let _e557 = gl_FragCoord_1[2u];
    let _e558 = dpdy(_e557);
    let _e560 = n_17;
    param_250 = _e560;
    param_251 = _e550;
    param_252 = _e552;
    param_253 = vec2<f32>(_e555, _e558);
    param_254 = 0f;
    let _e561 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_250), (&param_251), (&param_252), (&param_253), (&param_254));
    shadow_2 = _e561;
    let _e562 = n_17;
    let _e564 = unnamed_1.sun;
    daylight = max(0f, dot(_e562, _e564.xyz));
    let _e568 = view_2;
    if (_e568 != 0i) {
        let _e571 = n_17[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e571))));
        let _e576 = rgb;
        param_255 = _e576;
        let _e577 = srgbToLinear_u0028_vf3_u003b((&param_255));
        let _e578 = rgb;
        let _e580 = daylight;
        let _e582 = shadow_2;
        param_256 = clamp((((_e578 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e580) * _e582), vec3(0f), vec3(1f));
        let _e587 = srgbToLinear_u0028_vf3_u003b((&param_256));
        let _e588 = rgb;
        let _e589 = skyTerm;
        param_257 = clamp((_e588 * _e589), vec3(0f), vec3(1f));
        let _e594 = srgbToLinear_u0028_vf3_u003b((&param_257));
        let _e595 = view_2;
        param_258 = _e595;
        param_259 = _e577;
        let _e596 = n_17;
        param_260 = _e596;
        param_261 = 1f;
        param_262 = _e587;
        param_263 = _e594;
        param_264 = vec3<f32>(0f, 0f, 0f);
        let _e597 = shadow_2;
        param_265 = _e597;
        let _e598 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_258), (&param_259), (&param_260), (&param_261), (&param_262), (&param_263), (&param_264), (&param_265));
        pixel = _e598;
        return;
    }
    let _e601 = unnamed_1.camera[3u];
    time_3 = _e601;
    let _e602 = world_1;
    let _e605 = world_1[1u];
    plane_13 = (_e602.xz + (vec2<f32>(0.371f, 1.033f) * _e605));
    let _e608 = plane_13;
    param_266 = floor((_e608 * 24f));
    let _e611 = hash21_u0028_vf2_u003b((&param_266));
    detail = (_e611 - 0.5f);
    let _e613 = plane_13;
    param_267 = (_e613 * 2.4f);
    let _e615 = noise2_u0028_vf2_u003b((&param_267));
    mottling = (_e615 - 0.5f);
    let _e617 = detail;
    let _e620 = mottling;
    local_25 = ((1f + (0.094f * _e617)) + (0.115f * _e620));
    let _e623 = world_1;
    let _e625 = unnamed_1.drawFlash;
    flashDist = length((_e623 - _e625.xyz));
    let _e631 = unnamed_1.drawFlash[3u];
    let _e632 = flashDist;
    let _e633 = flashDist;
    heat = (_e631 / (1f + ((_e632 * _e633) * 0.11f)));
    let _e638 = kind;
    if (_e638 == 2f) {
        let _e640 = world_1;
        p_15 = _e640.xz;
        let _e642 = p_15;
        let _e644 = time_3;
        let _e646 = time_3;
        param_268 = ((_e642 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e644 * 0.55f), (_e646 * 0.87f)));
        let _e650 = noise2_u0028_vf2_u003b((&param_268));
        wave_1 = _e650;
        let _e652 = p_15[1u];
        let _e655 = p_15[0u];
        let _e658 = time_3;
        swell = sin((((_e652 * 5f) + (_e655 * 2.1f)) + (_e658 * 2.4f)));
        let _e662 = swell;
        let _e664 = wave_1;
        let _e668 = wave_1;
        let _e671 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e662) + (0.14f * (_e664 - 0.5f))), 1f, ((0.21f * (_e668 - 0.5f)) + (0.038f * _e671))));
        let _e676 = ray_1;
        let _e677 = wn;
        r_4 = reflect(_e676, _e677);
        let _e679 = wn;
        let _e680 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e679, -(_e680)), 0f, 1f)), 3f)));
        let _e688 = r_4;
        let _e690 = unnamed_1.sun;
        glint = pow(max(dot(_e688, _e690.xyz), 0f), 138f);
        let _e695 = rgb;
        let _e696 = wave_1;
        let _e701 = unnamed_1.fog;
        let _e704 = r_4[1u];
        let _e709 = fresnel;
        c_10 = mix((_e695 * (0.63f + (_e696 * 0.17f))), mix(_e701.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e704 * 1.9f), 0f, 1f))), vec3(_e709));
        let _e712 = c_10;
        let _e713 = shadow_2;
        let _e717 = glint;
        let _e719 = light_6;
        let _e724 = shadow_2;
        c_10 = ((_e712 * (0.55f + (0.45f * _e713))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e717 * 2.1f) + (0.22f * pow(_e719, 9f)))) * _e724));
    } else {
        let _e727 = kind;
        if (_e727 == 3f) {
            let _e729 = rgb;
            c_10 = ((_e729 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e732 = kind;
            if (_e732 == 5f) {
                let _e734 = rgb;
                let _e735 = shadow_2;
                let _e739 = heat;
                c_10 = ((_e734 * (0.76f + (0.24f * _e735))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e739) * 0.93f));
            } else {
                let _e743 = kind;
                if (_e743 == 6f) {
                    let _e745 = plane_13;
                    param_269 = (_e745 * vec2<f32>(3f, 29f));
                    let _e747 = noise2_u0028_vf2_u003b((&param_269));
                    let _e750 = local_25;
                    local_25 = (_e750 + (0.13f * (_e747 - 0.5f)));
                }
                let _e753 = n_17[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e753))));
                let _e759 = world_1[1u];
                let _e763 = ambient_2;
                ambient_2 = (_e763 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e759))));
                let _e765 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e765);
                let _e767 = kind;
                if (_e767 == 1f) {
                    let _e769 = light_6;
                    let _e772 = direct_2;
                    direct_2 = (_e772 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e769, 3.5f)));
                    let _e774 = ambient_2;
                    ambient_2 = (_e774 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e776 = ray_1;
                let _e778 = n_17;
                let _e782 = dist_1;
                let _e786 = ambient_2;
                ambient_2 = (_e786 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e776), _e778), 0f)) * (1f - smoothstep(1f, 8f, _e782))));
                let _e788 = rgb;
                let _e789 = ambient_2;
                let _e790 = shadow_2;
                let _e791 = direct_2;
                let _e795 = local_25;
                c_10 = ((_e788 * (_e789 + (_e791 * _e790))) * _e795);
                let _e797 = kind;
                let _e798 = (_e797 == 4f);
                phi_7061_ = _e798;
                if _e798 {
                    let _e800 = n_17[1u];
                    phi_7061_ = (_e800 > 0.8f);
                }
                let _e803 = phi_7061_;
                if _e803 {
                    let _e804 = world_1;
                    param_270 = (_e804.xz * 0.54f);
                    let _e807 = noise2_u0028_vf2_u003b((&param_270));
                    let _e808 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e807 + (_e808 * 0.16f)));
                    let _e812 = n_17;
                    let _e813 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e812, _e813)))), 3f);
                    let _e819 = wet_1;
                    let _e822 = c_10;
                    c_10 = (_e822 * (1f - (0.23f * _e819)));
                    let _e824 = wet_1;
                    let _e826 = sheen;
                    let _e828 = detail;
                    let _e832 = c_10;
                    c_10 = (_e832 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e824) * _e826) * (0.75f + (_e828 * 0.32f))));
                    let _e834 = shadow_2;
                    let _e836 = n_17;
                    let _e837 = h_4;
                    let _e839 = mottling;
                    let _e845 = wet_1;
                    let _e849 = c_10;
                    c_10 = (_e849 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e834) * pow(max((dot(_e836, _e837) + (0.022f * _e839)), 0f), 74f)) * (0.1f + (0.64f * _e845))));
                }
                let _e851 = heat;
                let _e852 = rgb;
                let _e856 = c_10;
                c_10 = (_e856 + (((_e852 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e851) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e858 = shadow_2;
                let _e860 = ray_1;
                let _e861 = n_17;
                let _e868 = light_6;
                let _e870 = c_10;
                c_10 = (_e870 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e858) * pow(max((1f - abs(dot(_e860, _e861))), 0f), 3f)) * _e868));
            }
        }
    }
    let _e874 = unnamed_1.fog[3u];
    let _e876 = dist_1;
    let _e881 = world_1[1u];
    air_1 = (1f - exp(((-(_e874) * max(0f, (_e876 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e881 * 0.05f)), 0f, 1f))))));
    let _e890 = light_6;
    param_271 = _e890;
    let _e891 = hazeColor_u0028_f1_u003b((&param_271));
    airColor_1 = _e891;
    let _e892 = c_10;
    let _e893 = airColor_1;
    let _e894 = air_1;
    c_10 = mix(_e892, _e893, vec3(_e894));
    let _e897 = light_6;
    param_272 = _e897;
    let _e898 = hazeGlow_u0028_f1_u003b((&param_272));
    let _e899 = air_1;
    let _e902 = c_10;
    c_10 = (_e902 + (_e898 * (_e899 + 0.055f)));
    let _e904 = c_10;
    param_273 = _e904;
    let _e905 = ndc_8;
    param_274 = _e905;
    let _e906 = grade_u0028_vf3_u003b_vf2_u003b((&param_273), (&param_274));
    let _e908 = base_6[3u];
    let _e909 = softEdge_u0028_();
    pixel = vec4<f32>(_e906.x, _e906.y, _e906.z, (_e908 * _e909));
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
