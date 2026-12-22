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

    let _e378 = unnamed_1.sun;
    let _e381 = unnamed_1.sun;
    if (dot(_e378.xyz, _e381.xyz) > 0.00000000000000000001f) {
        let _e385 = (*light);
        local = (0.74f * (1f - pow(_e385, 4f)));
    } else {
        local = 0f;
    }
    let _e389 = local;
    away = _e389;
    let _e391 = unnamed_1.fog;
    let _e393 = away;
    return mix(_e391.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e393));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e376 = (*p);
    a = fract((_e376.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e380 = a;
    let _e381 = a;
    let _e386 = a;
    a = (_e386 + vec3(dot(_e380, (_e381.yzx + vec3(33.33f)))));
    let _e390 = a[0u];
    let _e392 = a[1u];
    let _e395 = a[2u];
    return fract(((_e390 + _e392) * _e395));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e381 = (*p_1);
    q = floor(_e381);
    let _e383 = (*p_1);
    f = fract(_e383);
    let _e385 = f;
    let _e386 = f;
    let _e388 = f;
    f = ((_e385 * _e386) * (vec2(3f) - (_e388 * 2f)));
    let _e393 = q;
    param = _e393;
    let _e394 = hash21_u0028_vf2_u003b((&param));
    let _e395 = q;
    param_1 = (_e395 + vec2<f32>(1f, 0f));
    let _e397 = hash21_u0028_vf2_u003b((&param_1));
    let _e399 = f[0u];
    let _e401 = q;
    param_2 = (_e401 + vec2<f32>(0f, 1f));
    let _e403 = hash21_u0028_vf2_u003b((&param_2));
    let _e404 = q;
    param_3 = (_e404 + vec2<f32>(1f, 1f));
    let _e406 = hash21_u0028_vf2_u003b((&param_3));
    let _e408 = f[0u];
    let _e411 = f[1u];
    return mix(mix(_e394, _e397, _e399), mix(_e403, _e406, _e408), _e411);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e375 = (*c);
    let _e381 = (*c);
    let _e384 = (*c);
    return select(pow(((_e375 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e381 / vec3(12.92f)), (_e384 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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

    let _e407 = unnamed.cascadeSettings[2u];
    reach = _e407;
    let _e408 = reach;
    let _e410 = (NO_CONTACT_SHADOWS || (_e408 <= 0f));
    phi_1316_ = _e410;
    if !(_e410) {
        let _e412 = (*n);
        let _e413 = (*l);
        phi_1316_ = (dot(_e412, _e413) <= 0f);
    }
    let _e417 = phi_1316_;
    if _e417 {
        return 1f;
    }
    let _e418 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e418));
    let _e422 = unnamed.cameraViewProjection;
    let _e423 = (*p_2);
    origin = (_e422 * vec4<f32>(_e423.x, _e423.y, _e423.z, 1f));
    let _e430 = unnamed.cameraViewProjection;
    let _e431 = (*l);
    let _e432 = reach;
    let _e433 = (_e431 * _e432);
    delta = (_e430 * vec4<f32>(_e433.x, _e433.y, _e433.z, 0f));
    let _e439 = origin;
    let _e440 = delta;
    end = (_e439 + _e440);
    let _e443 = origin[3u];
    let _e444 = (_e443 <= 0f);
    phi_1362_ = _e444;
    if !(_e444) {
        let _e447 = end[3u];
        phi_1362_ = (_e447 <= 0f);
    }
    let _e450 = phi_1362_;
    if _e450 {
        return 1f;
    }
    let _e451 = origin;
    let _e454 = origin[3u];
    screen = (_e451.xy / vec2(_e454));
    let _e457 = end;
    let _e460 = end[3u];
    let _e463 = screen;
    let _e465 = size;
    pixels = length((((_e457.xy / vec2(_e460)) - _e463) * (_e465 * 0.5f)));
    let _e469 = pixels;
    if (_e469 <= 1f) {
        return 1f;
    }
    let _e471 = pixels;
    weight = smoothstep(1f, 4f, _e471);
    let _e473 = (*dpdx_);
    let _e474 = (*dpdy_);
    plane = cross(_e473, _e474);
    let _e476 = plane;
    let _e477 = plane;
    area = dot(_e476, _e477);
    let _e479 = area;
    if (_e479 > 0.00000000000000000001f) {
        let _e481 = plane;
        let _e482 = area;
        local_1 = (_e481 * inverseSqrt(_e482));
    } else {
        let _e485 = (*n);
        local_1 = _e485;
    }
    let _e486 = local_1;
    plane = _e486;
    let _e487 = plane;
    let _e488 = (*l);
    if (dot(_e487, _e488) < 0f) {
        let _e491 = plane;
        plane = -(_e491);
    }
    let _e493 = reach;
    let _e495 = (*dpdx_);
    let _e497 = (*dpdy_);
    clearance = max((0.01f * _e493), (0.1f * min(length(_e495), length(_e497))));
    let _e502 = origin;
    let _e504 = unnamed.cameraViewProjection;
    let _e505 = plane;
    let _e506 = reach;
    let _e508 = (_e505 * (0.02f * _e506));
    start = (_e502 + (_e504 * vec4<f32>(_e508.x, _e508.y, _e508.z, 0f)));
    k = 1i;
    loop {
        let _e515 = k;
        if (_e515 <= 8i) {
            let _e517 = k;
            t = (f32(_e517) / 8f);
            let _e520 = start;
            let _e521 = delta;
            let _e522 = t;
            clip = (_e520 + (_e521 * _e522));
            let _e526 = clip[3u];
            if (_e526 <= 0f) {
                break;
            }
            let _e528 = clip;
            let _e531 = clip[3u];
            ndc = (_e528.xyz / vec3(_e531));
            let _e534 = ndc;
            let _e538 = any((abs(_e534.xy) > vec2<f32>(1f, 1f)));
            phi_1494_ = _e538;
            if !(_e538) {
                let _e541 = ndc[2u];
                phi_1494_ = (_e541 < 0f);
            }
            let _e544 = phi_1494_;
            phi_1501_ = _e544;
            if !(_e544) {
                let _e547 = ndc[2u];
                phi_1501_ = (_e547 > 1f);
            }
            let _e550 = phi_1501_;
            if _e550 {
                break;
            }
            let _e551 = ndc;
            let _e556 = size;
            let _e558 = size;
            let _e565 = size;
            uv = ((floor(clamp((((_e551.xy * 0.5f) + vec2(0.5f)) * _e556), vec2<f32>(0f, 0f), (_e558 - vec2(1f)))) + vec2(0.5f)) / _e565);
            let _e567 = uv;
            center = ((_e567 * 2f) - vec2(1f));
            let _e572 = uv[1u];
            uv[1u] = (1f - _e572);
            let _e575 = uv;
            let _e576 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e575, 0f);
            d = _e576.x;
            let _e578 = d;
            let _e580 = ndc[2u];
            if (_e578 >= _e580) {
                continue;
            }
            let _e582 = uv;
            let _e583 = size;
            let _e585 = gl_FragCoord_1;
            offset = ((_e582 * _e583) - _e585.xy);
            let _e589 = gl_FragCoord_1[2u];
            let _e590 = (*depthSlope);
            let _e591 = offset;
            expected = (_e589 + dot(_e590, _e591));
            let _e594 = d;
            let _e595 = expected;
            let _e599 = offset[0u];
            let _e603 = offset[1u];
            if (abs((_e594 - _e595)) <= (0.0000004f * ((1f + abs(_e599)) + abs(_e603)))) {
                continue;
            }
            let _e609 = unnamed.cameraInverse;
            let _e610 = center;
            let _e611 = d;
            hit = (_e609 * vec4<f32>(_e610.x, _e610.y, _e611, 1f));
            let _e617 = hit[3u];
            let _e618 = hit;
            let _e621 = (_e618.xyz / vec3(_e617));
            hit[0u] = _e621.x;
            hit[1u] = _e621.y;
            hit[2u] = _e621.z;
            let _e628 = hit;
            let _e630 = (*p_2);
            let _e632 = plane;
            let _e634 = clearance;
            if (dot((_e628.xyz - _e630), _e632) <= _e634) {
                continue;
            }
            let _e636 = (*p_2);
            let _e637 = plane;
            let _e639 = (*l);
            let _e640 = t;
            let _e643 = reach;
            q_1 = (_e636 + (((_e637 * 0.02f) + (_e639 * _e640)) * _e643));
            let _e647 = unnamed_1.camera;
            let _e649 = q_1;
            let _e652 = unnamed_1.camera;
            let _e654 = hit;
            gap = (distance(_e647.xyz, _e649) - distance(_e652.xyz, _e654.xyz));
            let _e658 = gap;
            let _e659 = reach;
            let _e662 = gap;
            let _e663 = reach;
            if ((_e658 > (0.01f * _e659)) && (_e662 < _e663)) {
                let _e666 = k;
                let _e670 = weight;
                return mix(1f, (f32((_e666 - 1i)) / 8f), _e670);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e672 = k;
            k = (_e672 + 1i);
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

    let _e434 = (*i);
    let _e437 = unnamed.cascadeTexels[_e434];
    texel = _e437;
    let _e440 = unnamed.cascadeView[3u];
    count = _e440;
    let _e441 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e441).y);
    let _e447 = unnamed.cascadeSettings[1u];
    let _e448 = texel;
    let _e449 = size_1;
    let _e452 = size_1;
    radius = max((_e447 / (_e448 * _e449)), (1.5f / _e452));
    let _e455 = (*i);
    let _e458 = unnamed.cascadeMatrices[_e455];
    m = _e458;
    let _e459 = m;
    let _e460 = (*p_3);
    let _e461 = (*n_1);
    let _e462 = texel;
    let _e465 = (_e460 + (_e461 * (1.4f * _e462)));
    c_1 = (_e459 * vec4<f32>(_e465.x, _e465.y, _e465.z, 1f));
    let _e471 = m;
    let _e472 = (*dpdx_1);
    ex = (_e471 * vec4<f32>(_e472.x, _e472.y, _e472.z, 0f)).xyz;
    let _e479 = m;
    let _e480 = (*dpdy_1);
    ey = (_e479 * vec4<f32>(_e480.x, _e480.y, _e480.z, 0f)).xyz;
    let _e487 = ex;
    ux = (_e487.xy * 0.5f);
    let _e490 = ey;
    uy = (_e490.xy * 0.5f);
    let _e493 = c_1;
    uv_1 = ((_e493.xy * 0.5f) + vec2(0.5f));
    let _e499 = uv_1[1u];
    uv_1[1u] = (1f - _e499);
    let _e503 = ux[1u];
    ux[1u] = -(_e503);
    let _e507 = uy[1u];
    uy[1u] = -(_e507);
    let _e511 = ux[0u];
    let _e513 = uy[1u];
    let _e516 = ux[1u];
    let _e518 = uy[0u];
    det = ((_e511 * _e513) - (_e516 * _e518));
    let _e521 = det;
    if (abs(_e521) > 0.00000000000001f) {
        let _e525 = ex[2u];
        let _e527 = uy[1u];
        let _e530 = ey[2u];
        let _e532 = ux[1u];
        let _e536 = ey[2u];
        let _e538 = ux[0u];
        let _e541 = ex[2u];
        let _e543 = uy[0u];
        let _e547 = det;
        local_2 = (vec2<f32>(((_e525 * _e527) - (_e530 * _e532)), ((_e536 * _e538) - (_e541 * _e543))) / vec2(_e547));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e550 = local_2;
    slope = _e550;
    let _e551 = radius;
    let _e553 = texel;
    let _e555 = size_1;
    let _e557 = (*i);
    let _e560 = unnamed.cascadeDepths[_e557];
    limit = ((((4f * _e551) * _e553) * _e555) / _e560);
    let _e563 = c_1[2u];
    let _e564 = texel;
    let _e566 = (*i);
    let _e569 = unnamed.cascadeDepths[_e566];
    let _e572 = slope;
    let _e574 = size_1;
    let _e576 = limit;
    z = ((_e563 - ((0.6f * _e564) / _e569)) - min((length(_e572) / _e574), _e576));
    let _e579 = size_1;
    lo = vec2((0.5f / _e579));
    let _e582 = lo;
    hi = (vec2<f32>(1f, 1f) - _e582);
    v = 0f;
    let _e584 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e584);
    let _e586 = uv_1;
    let _e587 = offset_1;
    let _e589 = lo;
    let _e590 = hi;
    q_2 = clamp((_e586 + _e587), _e589, _e590);
    let _e592 = z;
    let _e593 = slope;
    let _e594 = offset_1;
    let _e596 = limit;
    let _e598 = limit;
    plane_1 = (_e592 + clamp(dot(_e593, _e594), -(_e596), _e598));
    let _e601 = plane_1;
    let _e602 = (*i);
    let _e605 = q_2[0u];
    let _e607 = count;
    let _e610 = q_2[1u];
    let _e612 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e602) + _e605) / _e607), _e610), 0f);
    let _e615 = v;
    v = (_e615 + step(_e601, _e612.x));
    let _e617 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e617);
    let _e619 = uv_1;
    let _e620 = offset_2;
    let _e622 = lo;
    let _e623 = hi;
    q_3 = clamp((_e619 + _e620), _e622, _e623);
    let _e625 = z;
    let _e626 = slope;
    let _e627 = offset_2;
    let _e629 = limit;
    let _e631 = limit;
    plane_2 = (_e625 + clamp(dot(_e626, _e627), -(_e629), _e631));
    let _e634 = plane_2;
    let _e635 = (*i);
    let _e638 = q_3[0u];
    let _e640 = count;
    let _e643 = q_3[1u];
    let _e645 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e635) + _e638) / _e640), _e643), 0f);
    let _e648 = v;
    v = (_e648 + step(_e634, _e645.x));
    let _e650 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e650);
    let _e652 = uv_1;
    let _e653 = offset_3;
    let _e655 = lo;
    let _e656 = hi;
    q_4 = clamp((_e652 + _e653), _e655, _e656);
    let _e658 = z;
    let _e659 = slope;
    let _e660 = offset_3;
    let _e662 = limit;
    let _e664 = limit;
    plane_3 = (_e658 + clamp(dot(_e659, _e660), -(_e662), _e664));
    let _e667 = plane_3;
    let _e668 = (*i);
    let _e671 = q_4[0u];
    let _e673 = count;
    let _e676 = q_4[1u];
    let _e678 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e668) + _e671) / _e673), _e676), 0f);
    let _e681 = v;
    v = (_e681 + step(_e667, _e678.x));
    let _e683 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e683);
    let _e685 = uv_1;
    let _e686 = offset_4;
    let _e688 = lo;
    let _e689 = hi;
    q_5 = clamp((_e685 + _e686), _e688, _e689);
    let _e691 = z;
    let _e692 = slope;
    let _e693 = offset_4;
    let _e695 = limit;
    let _e697 = limit;
    plane_4 = (_e691 + clamp(dot(_e692, _e693), -(_e695), _e697));
    let _e700 = plane_4;
    let _e701 = (*i);
    let _e704 = q_5[0u];
    let _e706 = count;
    let _e709 = q_5[1u];
    let _e711 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e701) + _e704) / _e706), _e709), 0f);
    let _e714 = v;
    v = (_e714 + step(_e700, _e711.x));
    let _e716 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e716);
    let _e718 = uv_1;
    let _e719 = offset_5;
    let _e721 = lo;
    let _e722 = hi;
    q_6 = clamp((_e718 + _e719), _e721, _e722);
    let _e724 = z;
    let _e725 = slope;
    let _e726 = offset_5;
    let _e728 = limit;
    let _e730 = limit;
    plane_5 = (_e724 + clamp(dot(_e725, _e726), -(_e728), _e730));
    let _e733 = plane_5;
    let _e734 = (*i);
    let _e737 = q_6[0u];
    let _e739 = count;
    let _e742 = q_6[1u];
    let _e744 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e734) + _e737) / _e739), _e742), 0f);
    let _e747 = v;
    v = (_e747 + step(_e733, _e744.x));
    let _e749 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e749);
    let _e751 = uv_1;
    let _e752 = offset_6;
    let _e754 = lo;
    let _e755 = hi;
    q_7 = clamp((_e751 + _e752), _e754, _e755);
    let _e757 = z;
    let _e758 = slope;
    let _e759 = offset_6;
    let _e761 = limit;
    let _e763 = limit;
    plane_6 = (_e757 + clamp(dot(_e758, _e759), -(_e761), _e763));
    let _e766 = plane_6;
    let _e767 = (*i);
    let _e770 = q_7[0u];
    let _e772 = count;
    let _e775 = q_7[1u];
    let _e777 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e767) + _e770) / _e772), _e775), 0f);
    let _e780 = v;
    v = (_e780 + step(_e766, _e777.x));
    let _e782 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e782);
    let _e784 = uv_1;
    let _e785 = offset_7;
    let _e787 = lo;
    let _e788 = hi;
    q_8 = clamp((_e784 + _e785), _e787, _e788);
    let _e790 = z;
    let _e791 = slope;
    let _e792 = offset_7;
    let _e794 = limit;
    let _e796 = limit;
    plane_7 = (_e790 + clamp(dot(_e791, _e792), -(_e794), _e796));
    let _e799 = plane_7;
    let _e800 = (*i);
    let _e803 = q_8[0u];
    let _e805 = count;
    let _e808 = q_8[1u];
    let _e810 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e800) + _e803) / _e805), _e808), 0f);
    let _e813 = v;
    v = (_e813 + step(_e799, _e810.x));
    let _e815 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e815);
    let _e817 = uv_1;
    let _e818 = offset_8;
    let _e820 = lo;
    let _e821 = hi;
    q_9 = clamp((_e817 + _e818), _e820, _e821);
    let _e823 = z;
    let _e824 = slope;
    let _e825 = offset_8;
    let _e827 = limit;
    let _e829 = limit;
    plane_8 = (_e823 + clamp(dot(_e824, _e825), -(_e827), _e829));
    let _e832 = plane_8;
    let _e833 = (*i);
    let _e836 = q_9[0u];
    let _e838 = count;
    let _e841 = q_9[1u];
    let _e843 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e833) + _e836) / _e838), _e841), 0f);
    let _e846 = v;
    v = (_e846 + step(_e832, _e843.x));
    let _e848 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e848);
    let _e850 = uv_1;
    let _e851 = offset_9;
    let _e853 = lo;
    let _e854 = hi;
    q_10 = clamp((_e850 + _e851), _e853, _e854);
    let _e856 = z;
    let _e857 = slope;
    let _e858 = offset_9;
    let _e860 = limit;
    let _e862 = limit;
    plane_9 = (_e856 + clamp(dot(_e857, _e858), -(_e860), _e862));
    let _e865 = plane_9;
    let _e866 = (*i);
    let _e869 = q_10[0u];
    let _e871 = count;
    let _e874 = q_10[1u];
    let _e876 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e866) + _e869) / _e871), _e874), 0f);
    let _e879 = v;
    v = (_e879 + step(_e865, _e876.x));
    let _e881 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e881);
    let _e883 = uv_1;
    let _e884 = offset_10;
    let _e886 = lo;
    let _e887 = hi;
    q_11 = clamp((_e883 + _e884), _e886, _e887);
    let _e889 = z;
    let _e890 = slope;
    let _e891 = offset_10;
    let _e893 = limit;
    let _e895 = limit;
    plane_10 = (_e889 + clamp(dot(_e890, _e891), -(_e893), _e895));
    let _e898 = plane_10;
    let _e899 = (*i);
    let _e902 = q_11[0u];
    let _e904 = count;
    let _e907 = q_11[1u];
    let _e909 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e899) + _e902) / _e904), _e907), 0f);
    let _e912 = v;
    v = (_e912 + step(_e898, _e909.x));
    let _e914 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e914);
    let _e916 = uv_1;
    let _e917 = offset_11;
    let _e919 = lo;
    let _e920 = hi;
    q_12 = clamp((_e916 + _e917), _e919, _e920);
    let _e922 = z;
    let _e923 = slope;
    let _e924 = offset_11;
    let _e926 = limit;
    let _e928 = limit;
    plane_11 = (_e922 + clamp(dot(_e923, _e924), -(_e926), _e928));
    let _e931 = plane_11;
    let _e932 = (*i);
    let _e935 = q_12[0u];
    let _e937 = count;
    let _e940 = q_12[1u];
    let _e942 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e932) + _e935) / _e937), _e940), 0f);
    let _e945 = v;
    v = (_e945 + step(_e931, _e942.x));
    let _e947 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e947);
    let _e949 = uv_1;
    let _e950 = offset_12;
    let _e952 = lo;
    let _e953 = hi;
    q_13 = clamp((_e949 + _e950), _e952, _e953);
    let _e955 = z;
    let _e956 = slope;
    let _e957 = offset_12;
    let _e959 = limit;
    let _e961 = limit;
    plane_12 = (_e955 + clamp(dot(_e956, _e957), -(_e959), _e961));
    let _e964 = plane_12;
    let _e965 = (*i);
    let _e968 = q_13[0u];
    let _e970 = count;
    let _e973 = q_13[1u];
    let _e975 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e965) + _e968) / _e970), _e973), 0f);
    let _e978 = v;
    v = (_e978 + step(_e964, _e975.x));
    let _e980 = v;
    return (_e980 / 12f);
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

    let _e398 = (*p_4);
    let _e400 = unnamed_1.camera;
    let _e404 = unnamed.cascadeView;
    depth = dot((_e398 - _e400.xyz), _e404.xyz);
    let _e409 = unnamed.cascadeView[3u];
    count_1 = i32(_e409);
    let _e413 = unnamed.cascadeSettings[3u];
    previous = _e413;
    i_1 = 0i;
    loop {
        let _e414 = i_1;
        if (_e414 < 4i) {
            let _e416 = i_1;
            let _e417 = count_1;
            if (_e416 >= _e417) {
                break;
            }
            let _e419 = i_1;
            let _e422 = unnamed.cascadeSplits[_e419];
            split = _e422;
            let _e423 = depth;
            let _e424 = split;
            if (_e423 <= _e424) {
                let _e426 = i_1;
                param_4 = _e426;
                let _e427 = (*p_4);
                param_5 = _e427;
                let _e428 = (*n_2);
                param_6 = _e428;
                let _e429 = (*dpdx_2);
                param_7 = _e429;
                let _e430 = (*dpdy_2);
                param_8 = _e430;
                let _e431 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e431;
                let _e432 = split;
                let _e433 = previous;
                let _e437 = unnamed.cascadeSettings[0u];
                band = ((_e432 - _e433) * _e437);
                let _e439 = band;
                if (_e439 > 0f) {
                    let _e441 = split;
                    let _e442 = band;
                    let _e444 = split;
                    let _e445 = depth;
                    local_3 = smoothstep((_e441 - _e442), _e444, _e445);
                } else {
                    local_3 = 0f;
                }
                let _e447 = local_3;
                f_1 = _e447;
                let _e448 = f_1;
                if (_e448 > 0f) {
                    let _e450 = v_1;
                    let _e451 = i_1;
                    let _e453 = count_1;
                    if ((_e451 + 1i) < _e453) {
                        let _e455 = i_1;
                        param_9 = (_e455 + 1i);
                        let _e457 = (*p_4);
                        param_10 = _e457;
                        let _e458 = (*n_2);
                        param_11 = _e458;
                        let _e459 = (*dpdx_2);
                        param_12 = _e459;
                        let _e460 = (*dpdy_2);
                        param_13 = _e460;
                        let _e461 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e461;
                    } else {
                        local_4 = 1f;
                    }
                    let _e462 = local_4;
                    let _e463 = f_1;
                    v_1 = mix(_e450, _e462, _e463);
                }
                let _e465 = v_1;
                return _e465;
            }
            let _e466 = split;
            previous = _e466;
            continue;
        } else {
            break;
        }
        continuing {
            let _e467 = i_1;
            i_1 = (_e467 + 1i);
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

    let _e382 = (*p_5);
    let _e384 = (*p_5);
    edge = min(_e382.xy, (vec2(1f) - _e384.xy));
    let _e390 = edge[0u];
    let _e392 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e390, _e392));
    let _e395 = fade;
    let _e396 = (_e395 == 0f);
    phi_364_ = _e396;
    if !(_e396) {
        let _e399 = (*p_5)[2u];
        phi_364_ = (_e399 < 0f);
    }
    let _e402 = phi_364_;
    phi_371_ = _e402;
    if !(_e402) {
        let _e405 = (*p_5)[2u];
        phi_371_ = (_e405 > 1f);
    }
    let _e408 = phi_371_;
    if _e408 {
        return 1f;
    }
    let _e409 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e409)));
    let _e415 = (*p_5)[2u];
    z_1 = (_e415 - 0.00024f);
    let _e417 = z_1;
    let _e418 = (*p_5);
    let _e420 = textureSample(shadowMapTexture, shadowMapSampler, _e418.xy);
    v_2 = step(_e417, _e420.x);
    let _e423 = d_1;
    a_1 = (_e423 * vec2<f32>(0.53f, 1.23f));
    let _e425 = d_1;
    b = (_e425 * vec2<f32>(1.23f, -0.53f));
    let _e427 = z_1;
    let _e428 = (*p_5);
    let _e430 = a_1;
    let _e432 = textureSample(shadowMapTexture, shadowMapSampler, (_e428.xy + _e430));
    let _e435 = z_1;
    let _e436 = (*p_5);
    let _e438 = a_1;
    let _e440 = textureSample(shadowMapTexture, shadowMapSampler, (_e436.xy - _e438));
    let _e444 = v_2;
    v_2 = (_e444 + (step(_e427, _e432.x) + step(_e435, _e440.x)));
    let _e446 = z_1;
    let _e447 = (*p_5);
    let _e449 = b;
    let _e451 = textureSample(shadowMapTexture, shadowMapSampler, (_e447.xy + _e449));
    let _e454 = z_1;
    let _e455 = (*p_5);
    let _e457 = b;
    let _e459 = textureSample(shadowMapTexture, shadowMapSampler, (_e455.xy - _e457));
    let _e463 = v_2;
    v_2 = (_e463 + (step(_e446, _e451.x) + step(_e454, _e459.x)));
    let _e465 = v_2;
    let _e467 = fade;
    return mix(1f, (_e465 * 0.2f), _e467);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e383 = (*xz);
    let _e384 = (*motion);
    let _e386 = (*time);
    let _e390 = (*motion)[2u];
    p_6 = ((_e383 - (_e384.xy * _e386)) / vec2(_e390));
    let _e393 = p_6;
    param_14 = _e393;
    let _e394 = noise2_u0028_vf2_u003b((&param_14));
    let _e396 = p_6;
    param_15 = ((_e396 * 2.03f) + vec2(7.1f));
    let _e400 = noise2_u0028_vf2_u003b((&param_15));
    let _e403 = p_6;
    param_16 = ((_e403 * 4.11f) + vec2(2.3f));
    let _e407 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e394) + (0.3f * _e400)) + (0.2f * _e407));
    let _e411 = (*layer)[2u];
    let _e415 = (*layer)[2u];
    let _e418 = n_3;
    return smoothstep(((1f - _e411) - 0.12f), ((1f - _e415) + 0.12f), _e418);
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
        let _e387 = (*layer_1)[1u];
        phi_1804_ = (_e387 <= 0f);
    }
    let _e390 = phi_1804_;
    phi_1811_ = _e390;
    if !(_e390) {
        let _e393 = (*motion_1)[3u];
        phi_1811_ = (_e393 <= 0f);
    }
    let _e396 = phi_1811_;
    phi_1818_ = _e396;
    if !(_e396) {
        let _e399 = (*l_1)[1u];
        phi_1818_ = (_e399 <= 0.01f);
    }
    let _e402 = phi_1818_;
    if _e402 {
        return 1f;
    }
    let _e404 = (*layer_1)[0u];
    let _e406 = (*layer_1)[1u];
    let _e410 = (*p_7)[1u];
    let _e413 = (*l_1)[1u];
    t_1 = (((_e404 + (0.5f * _e406)) - _e410) / _e413);
    let _e415 = t_1;
    if (_e415 <= 0f) {
        return 1f;
    }
    let _e417 = (*p_7);
    let _e419 = (*l_1);
    let _e421 = t_1;
    param_17 = (_e417.xz + (_e419.xz * _e421));
    let _e424 = (*time_1);
    param_18 = _e424;
    let _e425 = (*layer_1);
    param_19 = _e425;
    let _e426 = (*motion_1);
    param_20 = _e426;
    let _e427 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e429 = (*layer_1)[3u];
    let _e432 = (*layer_1)[1u];
    let _e436 = (*l_1)[1u];
    depth_1 = ((((_e427 * _e429) * _e432) * 0.6f) / _e436);
    let _e438 = depth_1;
    let _e442 = (*motion_1)[3u];
    return mix(1f, exp(-(_e438)), _e442);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e378 = (*v_3);
    let _e379 = (*v_3);
    length2_ = dot(_e378, _e379);
    let _e381 = length2_;
    if (_e381 > 0.00000000000000000001f) {
        let _e383 = (*v_3);
        let _e384 = length2_;
        local_5 = (_e383 * inverseSqrt(_e384));
    } else {
        let _e387 = (*fallback);
        local_5 = _e387;
    }
    let _e388 = local_5;
    return _e388;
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

    let _e402 = unnamed_1.sun;
    param_21 = _e402.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e404 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e404;
    let _e405 = world_1;
    param_23 = _e405;
    let _e406 = l_2;
    param_24 = _e406;
    let _e409 = unnamed_1.camera[3u];
    param_25 = _e409;
    let _e411 = unnamed.cloudLayer;
    param_26 = _e411;
    let _e413 = unnamed.cloudMotion;
    param_27 = _e413;
    let _e414 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e414;
    phi_1924_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e418 = unnamed.cascadeView[3u];
        phi_1924_ = (_e418 < 0.5f);
    }
    let _e421 = phi_1924_;
    if _e421 {
        let _e423 = unnamed_1.drawLightProjection;
        let _e424 = world_1;
        let _e425 = surfaceNormal_1;
        let _e427 = (_e424 + (_e425 * 0.022f));
        shadowCoord = (_e423 * vec4<f32>(_e427.x, _e427.y, _e427.z, 1f)).xyz;
        let _e434 = shadowCoord;
        let _e438 = ((_e434.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e438.x;
        shadowCoord[1u] = _e438.y;
        let _e443 = shadowCoord;
        param_28 = _e443;
        let _e444 = visibility_u0028_vf3_u003b((&param_28));
        let _e445 = clouds;
        return (_e444 * _e445);
    }
    let _e447 = (*n_4);
    let _e448 = l_2;
    if (dot(_e447, _e448) < 0f) {
        let _e451 = (*n_4);
        local_6 = -(_e451);
    } else {
        let _e453 = (*n_4);
        local_6 = _e453;
    }
    let _e454 = local_6;
    b_1 = _e454;
    let _e455 = world_1;
    param_29 = _e455;
    let _e456 = b_1;
    param_30 = _e456;
    let _e457 = (*dpdx_3);
    param_31 = _e457;
    let _e458 = (*dpdy_3);
    param_32 = _e458;
    let _e459 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32));
    let _e460 = world_1;
    param_33 = _e460;
    let _e461 = b_1;
    param_34 = _e461;
    let _e462 = l_2;
    param_35 = _e462;
    let _e463 = (*dpdx_3);
    param_36 = _e463;
    let _e464 = (*dpdy_3);
    param_37 = _e464;
    let _e465 = (*depthSlope_1);
    param_38 = _e465;
    let _e466 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_33), (&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
    let _e468 = clouds;
    return ((_e459 * _e466) * _e468);
}

fn debugDraw_u0028_() -> i32 {
    let _e375 = surfaceMode[2u];
    return i32(_e375);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e375 = (*c_2);
    (*c_2) = clamp(_e375, vec3(0f), vec3(1f));
    let _e379 = (*c_2);
    let _e384 = (*c_2);
    let _e386 = (*c_2);
    return select(((pow(_e379, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e384 * 12.92f), (_e386 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_39: vec3<f32>;
    var id: u32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e388 = (*view);
    if (_e388 == 1i) {
        let _e390 = (*base);
        param_39 = _e390;
        let _e391 = linearToSrgb_u0028_vf3_u003b((&param_39));
        c_3 = _e391;
    } else {
        let _e392 = (*view);
        if (_e392 == 2i) {
            let _e394 = (*n_5);
            c_3 = clamp(((_e394 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e401 = (*view);
            if (_e401 == 3i) {
                let _e403 = (*roughness);
                c_3 = vec3(_e403);
            } else {
                let _e405 = (*view);
                if (_e405 == 4i) {
                    let _e407 = world_1;
                    let _e409 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e407, _e409.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e418 = (*view);
                    if (_e418 == 5i) {
                        let _e420 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e420 + 1i)) * 10368889u) & 16777215u);
                        let _e425 = id;
                        let _e429 = id;
                        let _e434 = id;
                        c_3 = (vec3<f32>(f32((_e425 >> u32(16i))), f32(((_e429 >> u32(8i)) & 255u)), f32((_e434 & 255u))) / vec3(255f));
                    } else {
                        let _e440 = (*view);
                        if (_e440 == 6i) {
                            let _e442 = (*direct);
                            param_40 = _e442;
                            let _e443 = linearToSrgb_u0028_vf3_u003b((&param_40));
                            c_3 = _e443;
                        } else {
                            let _e444 = (*view);
                            if (_e444 == 7i) {
                                let _e446 = (*indirect);
                                param_41 = _e446;
                                let _e447 = linearToSrgb_u0028_vf3_u003b((&param_41));
                                c_3 = _e447;
                            } else {
                                let _e448 = (*view);
                                if (_e448 == 8i) {
                                    let _e450 = (*reflection);
                                    param_42 = _e450;
                                    let _e451 = linearToSrgb_u0028_vf3_u003b((&param_42));
                                    c_3 = _e451;
                                } else {
                                    let _e452 = (*view);
                                    if (_e452 == 9i) {
                                        let _e454 = (*shadow);
                                        c_3 = vec3(_e454);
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
    let _e456 = c_3;
    return vec4<f32>(_e456.x, _e456.y, _e456.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e379 = unnamed_1.sun[3u];
    let _e380 = (*c_4);
    (*c_4) = (_e380 * _e379);
    let _e382 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e382 - vec3(0.68f)));
    let _e386 = (*c_4);
    let _e388 = toe;
    let _e390 = toe;
    (*c_4) = (min(_e386, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e388 * 0.34f) / (_e390 + vec3(0.34f))));
    let _e395 = (*c_4);
    (*c_4) = (((_e395 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e401 = (*c_4);
    let _e404 = (*c_4);
    (*c_4) = mix(vec3(dot(_e401, vec3<f32>(0.24f, 0.67f, 0.09f))), _e404, vec3(1.11f));
    let _e408 = (*c_4)[2u];
    let _e412 = (*c_4);
    (*c_4) = (_e412 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e408))));
    let _e414 = (*c_4);
    let _e415 = (*ndc_1);
    let _e416 = (*ndc_1);
    return (_e414 * (1f - (0.105f * dot(_e415, _e416))));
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

    let _e387 = (*dir)[1u];
    up = max(_e387, 0f);
    let _e390 = unnamed_1.fog;
    let _e392 = up;
    c_5 = mix(_e390.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e392)));
    let _e396 = c_5;
    let _e397 = up;
    c_5 = mix(_e396, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e397)));
    let _e401 = (*light_1);
    halo = pow(_e401, 9f);
    let _e403 = halo;
    let _e405 = c_5;
    c_5 = (_e405 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e403));
    let _e407 = (*dir);
    let _e409 = up;
    let _e415 = unnamed_1.camera[3u];
    st = ((_e407.xz * (1.65f / (_e409 + 0.085f))) + vec2<f32>((_e415 * 0.009f), 0f));
    let _e419 = st;
    param_43 = _e419;
    let _e420 = noise2_u0028_vf2_u003b((&param_43));
    let _e422 = st;
    param_44 = (_e422 * 2.15f);
    let _e424 = noise2_u0028_vf2_u003b((&param_44));
    let _e427 = st;
    param_45 = (_e427 * 5.2f);
    let _e429 = noise2_u0028_vf2_u003b((&param_45));
    cloud = (((0.55f * _e420) + (0.29f * _e424)) + (0.16f * _e429));
    let _e432 = cloud;
    let _e434 = up;
    cover = (smoothstep(0.48f, 0.72f, _e432) * smoothstep(0.015f, 0.19f, _e434));
    let _e437 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e437)));
    let _e441 = c_5;
    let _e442 = cloudTint;
    let _e443 = halo;
    let _e446 = cover;
    c_5 = mix(_e441, (_e442 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e443)), vec3((_e446 * 0.85f)));
    let _e450 = (*light_1);
    let _e453 = (*light_1);
    let _e458 = c_5;
    c_5 = (_e458 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e450, 74f) * 0.55f) + (0.62f * pow(_e453, 580f)))));
    let _e460 = c_5;
    let _e461 = (*light_1);
    return (_e460 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e461)));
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

    let _e383 = screenPosition[3u];
    reach_1 = _e383;
    let _e384 = reach_1;
    if (_e384 <= 0f) {
        return 1f;
    }
    let _e386 = screenPosition;
    let _e389 = screenPosition[2u];
    ndc_2 = (_e386.xy / vec2(_e389));
    let _e392 = ndc_2;
    uv_2 = ((_e392 * 0.5f) + vec2(0.5f));
    let _e397 = uv_2[1u];
    uv_2[1u] = (1f - _e397);
    let _e400 = uv_2;
    let _e401 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e400, 0f);
    d_2 = _e401.x;
    let _e403 = d_2;
    if (_e403 >= 0.9999998f) {
        return 1f;
    }
    let _e406 = unnamed.cameraInverse;
    let _e407 = ndc_2;
    let _e408 = d_2;
    hit_1 = (_e406 * vec4<f32>(_e407.x, _e407.y, _e408, 1f));
    let _e414 = hit_1[3u];
    let _e415 = hit_1;
    let _e418 = (_e415.xyz / vec3(_e414));
    hit_1[0u] = _e418.x;
    hit_1[1u] = _e418.y;
    hit_1[2u] = _e418.z;
    let _e425 = hit_1;
    let _e427 = world_1;
    behind = (_e425.xyz - _e427);
    let _e429 = behind;
    let _e430 = world_1;
    let _e432 = unnamed_1.camera;
    if (dot(_e429, (_e430 - _e432.xyz)) > 0f) {
        let _e437 = behind;
        local_7 = length(_e437);
    } else {
        local_7 = 0f;
    }
    let _e439 = local_7;
    gap_1 = _e439;
    let _e440 = reach_1;
    let _e441 = gap_1;
    return smoothstep(0f, _e440, _e441);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e375 = surfaceMode[3u];
    return i32(_e375);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_46: f32;
    var param_47: vec3<f32>;

    let _e384 = unnamed_1.fog[3u];
    if (_e384 <= 0f) {
        let _e386 = (*c_6);
        return _e386;
    }
    let _e387 = world_1;
    let _e389 = unnamed_1.camera;
    path = (_e387 - _e389.xyz);
    let _e392 = path;
    dist = length(_e392);
    let _e394 = path;
    let _e395 = dist;
    let _e400 = unnamed_1.sun;
    light_2 = max(0f, dot((_e394 / vec3(max(_e395, 0.001f))), _e400.xyz));
    let _e406 = unnamed_1.fog[3u];
    let _e408 = dist;
    let _e413 = world_1[1u];
    air = (1f - exp(((-(_e406) * max(0f, (_e408 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e413 * 0.05f)), 0f, 1f))))));
    let _e422 = light_2;
    param_46 = _e422;
    let _e423 = hazeColor_u0028_f1_u003b((&param_46));
    airColor = _e423;
    let _e424 = light_2;
    let _e427 = light_2;
    let _e432 = airColor;
    airColor = (_e432 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e424, 38f)) + (0.29f * pow(_e427, 7f)))));
    let _e434 = (*c_6);
    let _e435 = airColor;
    param_47 = _e435;
    let _e436 = srgbToLinear_u0028_vf3_u003b((&param_47));
    let _e437 = air;
    return mix(_e434, _e436, vec3(_e437));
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

    let _e388 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e388);
    let _e392 = unnamed.weatherData[2i];
    let _e397 = unnamed.weatherData[3i][3u];
    slant = (_e392.xy / vec2(max(_e397, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e401 = i_2;
        if (_e401 < 8i) {
            let _e403 = i_2;
            let _e404 = count_2;
            if (_e403 >= _e404) {
                break;
            }
            let _e406 = i_2;
            let _e411 = unnamed.weatherData[(4i + (2i * _e406))];
            lo_1 = _e411.xyz;
            let _e413 = i_2;
            let _e418 = unnamed.weatherData[(5i + (2i * _e413))];
            hi_1 = _e418.xyz;
            let _e421 = lo_1[1u];
            let _e423 = (*p_8)[1u];
            h = (_e421 - _e423);
            let _e425 = h;
            if (_e425 < 0f) {
                continue;
            }
            let _e427 = (*p_8);
            let _e429 = slant;
            let _e430 = h;
            q_14 = (_e427.xz - (_e429 * _e430));
            let _e434 = q_14[0u];
            let _e436 = lo_1[0u];
            let _e439 = hi_1[0u];
            let _e441 = q_14[0u];
            let _e445 = q_14[1u];
            let _e447 = lo_1[2u];
            let _e450 = hi_1[2u];
            let _e452 = q_14[1u];
            inside = min(min((_e434 - _e436), (_e439 - _e441)), min((_e445 - _e447), (_e450 - _e452)));
            let _e456 = h;
            edge_1 = (0.08f + (0.03f * _e456));
            let _e459 = cover_1;
            let _e460 = edge_1;
            let _e462 = edge_1;
            let _e463 = inside;
            cover_1 = max(_e459, smoothstep(-(_e460), _e462, _e463));
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = i_2;
            i_2 = (_e466 + 1i);
        }
    }
    let _e468 = cover_1;
    return _e468;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_48: vec3<f32>;

    let _e384 = unnamed.weatherData[1i][2u];
    flash = _e384;
    let _e385 = flash;
    if (NO_WEATHER || (_e385 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e388 = world_1;
    param_48 = _e388;
    let _e389 = shelterCover_u0028_vf3_u003b((&param_48));
    open = (1f - (0.75f * _e389));
    let _e392 = flash;
    let _e393 = open;
    let _e397 = unnamed.weatherData[3i];
    let _e400 = (*base_1);
    let _e402 = (*metallic);
    let _e405 = (*ao);
    let _e408 = (*n_6)[1u];
    return (((((_e397.xyz * (_e392 * _e393)) * _e400) * (1f - _e402)) * _e405) * (0.35f + (0.65f * max(_e408, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e376 = (*uv_3);
    let _e377 = (*pitch);
    let _e382 = (*pitch);
    return ((vec2(1f) + (_e376 * (_e377 - 2f))) / vec2(_e382));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2724_: bool;

    let _e376 = (*ray);
    a_2 = abs(_e376);
    let _e379 = a_2[0u];
    let _e381 = a_2[1u];
    let _e382 = (_e379 >= _e381);
    phi_2724_ = _e382;
    if _e382 {
        let _e384 = a_2[0u];
        let _e386 = a_2[2u];
        phi_2724_ = (_e384 >= _e386);
    }
    let _e389 = phi_2724_;
    if _e389 {
        let _e391 = (*ray)[0u];
        return select(1i, 0i, (_e391 >= 0f));
    }
    let _e395 = a_2[1u];
    let _e397 = a_2[2u];
    if (_e395 >= _e397) {
        let _e400 = (*ray)[1u];
        return select(3i, 2i, (_e400 >= 0f));
    }
    let _e404 = (*ray)[2u];
    return select(5i, 4i, (_e404 >= 0f));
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

    let _e384 = (*d_3);
    param_49 = _e384;
    let _e385 = pointFace_u0028_vf3_u003b((&param_49));
    face = _e385;
    let _e386 = face;
    if (_e386 < 2i) {
        let _e388 = face;
        if (_e388 == 0i) {
            let _e391 = (*d_3)[2u];
            local_8 = -(_e391);
        } else {
            let _e394 = (*d_3)[2u];
            local_8 = _e394;
        }
        let _e395 = local_8;
        let _e397 = (*d_3)[1u];
        let _e401 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e395, -(_e397)) / vec2(abs(_e401)));
    } else {
        let _e405 = face;
        if (_e405 < 4i) {
            let _e408 = (*d_3)[0u];
            let _e409 = face;
            if (_e409 == 2i) {
                let _e412 = (*d_3)[2u];
                local_9 = _e412;
            } else {
                let _e414 = (*d_3)[2u];
                local_9 = -(_e414);
            }
            let _e416 = local_9;
            let _e419 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e408, _e416) / vec2(abs(_e419)));
        } else {
            let _e423 = face;
            if (_e423 == 4i) {
                let _e426 = (*d_3)[0u];
                local_10 = _e426;
            } else {
                let _e428 = (*d_3)[0u];
                local_10 = -(_e428);
            }
            let _e430 = local_10;
            let _e432 = (*d_3)[1u];
            let _e436 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e430, -(_e432)) / vec2(abs(_e436)));
        }
    }
    let _e440 = face;
    let _e443 = st_1;
    param_50 = ((_e443 * 0.5f) + vec2(0.5f));
    let _e447 = (*pitch_1);
    param_51 = _e447;
    let _e448 = innerTile_u0028_vf2_u003b_f1_u003b((&param_50), (&param_51));
    return (vec2<f32>(f32(_e440), 0f) + _e448);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_52: vec3<f32>;
    var param_53: f32;

    let _e383 = unnamed.localLights[0i][2u];
    c_7 = _e383;
    let _e387 = unnamed.localLights[0i][3u];
    s = _e387;
    let _e388 = c_7;
    let _e390 = (*direction)[0u];
    let _e392 = s;
    let _e394 = (*direction)[2u];
    let _e398 = (*direction)[1u];
    let _e399 = s;
    let _e401 = (*direction)[0u];
    let _e403 = c_7;
    let _e405 = (*direction)[2u];
    param_52 = vec3<f32>(((_e388 * _e390) - (_e392 * _e394)), _e398, ((_e399 * _e401) + (_e403 * _e405)));
    let _e409 = (*pitch_2);
    param_53 = _e409;
    let _e410 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_52), (&param_53));
    return _e410;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e377 = (*face_1);
    let _e378 = (*layer_2);
    let _e383 = (*grid);
    let _e385 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e377 + vec2<f32>(0f, (6f + (8f * _e378)))) / _e383), 0f);
    return _e385.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e381 = (*roughness_1);
    row = (_e381 * 5f);
    let _e383 = (*face_2);
    let _e384 = row;
    let _e386 = (*layer_3);
    lo_2 = (_e383 + vec2<f32>(0f, (floor(_e384) + (8f * _e386))));
    let _e391 = (*face_2);
    let _e392 = row;
    let _e394 = (*layer_3);
    hi_2 = (_e391 + vec2<f32>(0f, (ceil(_e392) + (8f * _e394))));
    let _e399 = lo_2;
    let _e400 = (*grid_1);
    let _e402 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e399 / _e400), 0f);
    let _e404 = hi_2;
    let _e405 = (*grid_1);
    let _e407 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e404 / _e405), 0f);
    let _e409 = row;
    return mix(_e402.xyz, _e407.xyz, vec3(fract(_e409)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e384 = (*i_3);
    let _e389 = unnamed.reflectionData[(4i + (2i * _e384))];
    center_1 = _e389.xyz;
    let _e391 = (*i_3);
    let _e396 = unnamed.reflectionData[(5i + (2i * _e391))];
    extents = _e396.xyz;
    let _e398 = center_1;
    let _e399 = extents;
    let _e401 = (*p_9);
    low = ((_e398 - _e399) - _e401);
    let _e403 = center_1;
    let _e404 = extents;
    let _e406 = (*p_9);
    high = ((_e403 + _e404) - _e406);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e408 = axis;
        if (_e408 < 3i) {
            let _e410 = axis;
            let _e412 = (*r)[_e410];
            if (abs(_e412) >= 0.000001f) {
                let _e415 = t_2;
                let _e416 = axis;
                let _e418 = low[_e416];
                let _e419 = axis;
                let _e421 = (*r)[_e419];
                let _e423 = axis;
                let _e425 = high[_e423];
                let _e426 = axis;
                let _e428 = (*r)[_e426];
                t_2 = min(_e415, max((_e418 / _e421), (_e425 / _e428)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e432 = axis;
            axis = (_e432 + 1i);
        }
    }
    let _e434 = t_2;
    if (_e434 < 100000000000000000000000000000f) {
        let _e436 = (*p_9);
        let _e437 = (*r);
        let _e438 = t_2;
        let _e442 = center_1;
        local_11 = ((_e436 + (_e437 * max(_e438, 0f))) - _e442);
    } else {
        let _e444 = (*r);
        local_11 = _e444;
    }
    let _e445 = local_11;
    return _e445;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_12: f32;

    let _e381 = (*i_4);
    let _e386 = unnamed.reflectionData[(4i + (2i * _e381))];
    shape = _e386;
    let _e387 = (*i_4);
    let _e392 = unnamed.reflectionData[(5i + (2i * _e387))];
    size_2 = _e392;
    let _e393 = size_2;
    let _e395 = (*p_10);
    let _e396 = shape;
    inside_1 = (_e393.xyz - abs((_e395 - _e396.xyz)));
    let _e402 = inside_1[0u];
    let _e404 = inside_1[1u];
    let _e406 = inside_1[2u];
    margin = min(_e402, min(_e404, _e406));
    let _e409 = margin;
    if (_e409 <= 0f) {
        return 0f;
    }
    let _e412 = shape[3u];
    if (_e412 > 0f) {
        let _e414 = margin;
        let _e416 = shape[3u];
        local_12 = min((_e414 / _e416), 1f);
    } else {
        local_12 = 1f;
    }
    let _e419 = local_12;
    return _e419;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e378 = unnamed.bakedLight[0i];
    let _e381 = (*x);
    let _e382 = (*y);
    let _e385 = textureLoad(environmentMapTexture, (vec2<i32>(_e378.xy) + vec2<i32>(_e381, _e382)), 0i);
    return _e385;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_11: vec2<f32>;

    let _e377 = (*d_4);
    a_3 = abs(_e377);
    let _e379 = (*d_4);
    let _e382 = a_3[0u];
    let _e384 = a_3[1u];
    let _e387 = a_3[2u];
    p_11 = (_e379.xy / vec2(((_e382 + _e384) + _e387)));
    let _e392 = (*d_4)[2u];
    if (_e392 < 0f) {
        let _e394 = p_11;
        let _e400 = p_11[0u];
        let _e404 = p_11[1u];
        p_11 = ((vec2(1f) - abs(_e394.yx)) * vec2<f32>(select(-1f, 1f, (_e400 >= 0f)), select(-1f, 1f, (_e404 >= 0f))));
    }
    let _e409 = p_11;
    return ((_e409 * 0.5f) + vec2(0.5f));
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

    let _e422 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e422.xyz);
    let _e426 = count_3[0u];
    if (_e426 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e430 = unnamed.bakedLight[2i];
    spacing = _e430.xyz;
    let _e432 = count_3;
    last = vec3<f32>((_e432 - vec3(1i)));
    let _e436 = world_1;
    let _e439 = unnamed.bakedLight[1i];
    let _e442 = spacing;
    cell = ((_e436 - _e439.xyz) / _e442);
    let _e444 = cell;
    let _e446 = cell;
    let _e447 = last;
    beyond = max(max(-(_e444), (_e446 - _e447)), vec3<f32>(0f, 0f, 0f));
    let _e452 = beyond[0u];
    let _e454 = beyond[1u];
    let _e456 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e452, max(_e454, _e456)))), 1f);
    let _e462 = inside_2;
    if (_e462 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e465 = spacing[0u];
    let _e467 = spacing[1u];
    let _e469 = spacing[2u];
    nearest = min(_e465, min(_e467, _e469));
    let _e472 = world_1;
    let _e473 = (*n_7);
    let _e475 = (*v_4);
    let _e479 = nearest;
    from_ = (_e472 + ((((_e473 * 0.6f) + (_e475 * 0.4f)) * 0.25f) * _e479));
    let _e482 = cell;
    let _e484 = last;
    low_1 = vec3<i32>(clamp(floor(_e482), vec3<f32>(0f, 0f, 0f), _e484));
    let _e487 = cell;
    let _e488 = low_1;
    part = clamp((_e487 - vec3<f32>(_e488)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e495 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e495) / 8i);
    let _e498 = (*n_7);
    across = vec4<f32>(1f, _e498.x, _e498.y, _e498.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e503 = i_5;
        if (_e503 < 8i) {
            let _e505 = i_5;
            let _e507 = i_5;
            let _e511 = i_5;
            corner = vec3<i32>((_e505 & 1i), ((_e507 >> u32(1i)) & 1i), (_e511 >> u32(2i)));
            let _e515 = part;
            let _e518 = part;
            let _e519 = corner;
            share = mix((vec3(1f) - _e515), _e518, vec3<f32>(_e519));
            let _e523 = share[0u];
            let _e525 = share[1u];
            let _e528 = share[2u];
            weight_1 = ((_e523 * _e525) * _e528);
            let _e530 = weight_1;
            if (_e530 < 0.0001f) {
                continue;
            }
            let _e532 = low_1;
            let _e533 = corner;
            let _e535 = count_3;
            at = min((_e532 + _e533), (_e535 - vec3(1i)));
            let _e540 = at[2u];
            let _e542 = count_3[1u];
            let _e545 = at[1u];
            let _e548 = count_3[0u];
            let _e551 = at[0u];
            index = ((((_e540 * _e542) + _e545) * _e548) + _e551);
            let _e553 = index;
            let _e554 = columns;
            x_1 = ((_e553 - (i32(floor((f32(_e553) / f32(_e554)))) * _e554)) * 8i);
            let _e566 = unnamed.bakedLight[1i][3u];
            let _e568 = index;
            let _e569 = columns;
            y_1 = (i32(_e566) + ((_e568 / _e569) * 9i));
            let _e575 = unnamed.bakedLight[1i];
            let _e577 = at;
            let _e579 = spacing;
            probe = (_e575.xyz + (vec3<f32>(_e577) * _e579));
            let _e582 = probe;
            let _e583 = world_1;
            param_54 = (_e582 - _e583);
            let _e585 = (*n_7);
            param_55 = _e585;
            let _e586 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
            let _e587 = (*n_7);
            facing = ((0.5f * dot(_e586, _e587)) + 0.5f);
            let _e591 = facing;
            let _e592 = facing;
            let _e595 = weight_1;
            weight_1 = (_e595 * ((_e591 * _e592) + 0.05f));
            let _e597 = from_;
            let _e598 = probe;
            away_1 = (_e597 - _e598);
            let _e600 = away_1;
            range = length(_e600);
            let _e602 = x_1;
            let _e604 = y_1;
            let _e610 = away_1;
            param_56 = _e610;
            let _e611 = (*n_7);
            param_57 = _e611;
            let _e612 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_56), (&param_57));
            param_58 = _e612;
            let _e613 = octahedral_u0028_vf3_u003b((&param_58));
            tile = ((vec2<f32>(f32(_e602), f32((_e604 + 1i))) + vec2(1f)) + (_e613 * 6f));
            let _e618 = unnamed.bakedLight[0i];
            let _e620 = tile;
            let _e622 = textureDimensions(environmentMapTexture, 0i);
            let _e626 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e618.xy + _e620) / vec2<f32>(vec2<i32>(_e622))), 0f);
            moments = _e626.xy;
            let _e628 = range;
            let _e630 = moments[0u];
            if (_e628 > _e630) {
                let _e633 = moments[1u];
                let _e635 = moments[0u];
                let _e637 = moments[0u];
                variance = abs((_e633 - (_e635 * _e637)));
                let _e641 = range;
                let _e643 = moments[0u];
                past = (_e641 - _e643);
                let _e645 = variance;
                let _e646 = variance;
                let _e647 = past;
                let _e648 = past;
                seen = (_e645 / max((_e646 + (_e647 * _e648)), 0.00000001f));
                let _e653 = seen;
                let _e654 = seen;
                let _e656 = seen;
                let _e659 = weight_1;
                weight_1 = (_e659 * max(((_e653 * _e654) * _e656), 0.0001f));
            }
            let _e661 = x_1;
            param_59 = (_e661 + 3i);
            let _e663 = y_1;
            param_60 = _e663;
            let _e664 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_59), (&param_60));
            if (_e664.x < 0.5f) {
                let _e667 = weight_1;
                weight_1 = (_e667 * 0.001f);
            }
            let _e669 = weight_1;
            let _e670 = x_1;
            param_61 = _e670;
            let _e671 = y_1;
            param_62 = _e671;
            let _e672 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_61), (&param_62));
            let _e673 = across;
            let _e675 = x_1;
            param_63 = (_e675 + 1i);
            let _e677 = y_1;
            param_64 = _e677;
            let _e678 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_63), (&param_64));
            let _e679 = across;
            let _e681 = x_1;
            param_65 = (_e681 + 2i);
            let _e683 = y_1;
            param_66 = _e683;
            let _e684 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_65), (&param_66));
            let _e685 = across;
            let _e690 = light_3;
            light_3 = (_e690 + (max(vec3<f32>(dot(_e672, _e673), dot(_e678, _e679), dot(_e684, _e685)), vec3<f32>(0f, 0f, 0f)) * _e669));
            let _e692 = weight_1;
            let _e693 = total;
            total = (_e693 + _e692);
            continue;
        } else {
            break;
        }
        continuing {
            let _e695 = i_5;
            i_5 = (_e695 + 1i);
        }
    }
    let _e697 = light_3;
    let _e698 = total;
    let _e701 = (_e697 / vec3(max(_e698, 0.000000000001f)));
    let _e702 = inside_2;
    return vec4<f32>(_e701.x, _e701.y, _e701.z, _e702);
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

    let _e388 = lightmapCoord_1[2u];
    chart = i32((_e388 + 0.5f));
    let _e394 = unnamed.bakedLight[0i][2u];
    width = i32(_e394);
    let _e396 = chart;
    let _e397 = width;
    let _e408 = unnamed.bakedLight[2i][3u];
    let _e410 = chart;
    let _e411 = width;
    param_67 = (_e396 - (i32(floor((f32(_e396) / f32(_e397)))) * _e397));
    param_68 = (i32(_e408) + (_e410 / _e411));
    let _e414 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_67), (&param_68));
    place = _e414;
    let _e417 = unnamed.bakedLight[0i];
    let _e419 = place;
    let _e424 = lightmapCoord_1;
    let _e427 = place;
    at_1 = (((_e417.xy + _e419.xy) + vec2(0.5f)) + (clamp(_e424.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e427.zw - vec2(1f))));
    let _e433 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e433));
    let _e436 = at_1;
    let _e437 = size_3;
    let _e439 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e436 / _e437), 0f);
    light_4 = _e439.xyz;
    let _e441 = at_1;
    let _e445 = unnamed.bakedLight[0i][3u];
    let _e448 = size_3;
    let _e450 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e441 + vec2<f32>(0f, _e445)) / _e448), 0f);
    from_1 = _e450.xyz;
    let _e452 = from_1;
    let _e453 = surfaceNormal_1;
    param_69 = _e453;
    let _e454 = (*n_8);
    param_70 = _e454;
    let _e455 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_69), (&param_70));
    flatLight = (1f + max(dot(_e452, _e455), 0f));
    let _e459 = light_4;
    let _e460 = from_1;
    let _e461 = (*n_8);
    let _e464 = flatLight;
    return (_e459 * clamp(((1f + dot(_e460, _e461)) / _e464), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var phi_4888_: bool;

    phi_4888_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e384 = unnamed.bakedLight[0i][2u];
        phi_4888_ = (_e384 < 0.5f);
    }
    let _e387 = phi_4888_;
    if _e387 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e390 = unnamed.skyLight[1i];
    let _e391 = _e390.xyz;
    let _e397 = lightmapCoord_1[2u];
    if (_e397 > -0.5f) {
        let _e399 = (*n_9);
        param_71 = _e399;
        let _e400 = lightmapLight_u0028_vf3_u003b((&param_71));
        local_13 = vec4<f32>(_e400.x, _e400.y, _e400.z, 1f);
    } else {
        let _e405 = (*n_9);
        param_72 = _e405;
        let _e406 = (*v_5);
        param_73 = _e406;
        let _e407 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_72), (&param_73));
        local_13 = _e407;
    }
    let _e408 = local_13;
    return (vec4<f32>(_e391.x, _e391.y, _e391.z, 1f) * _e408);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4369_: bool;

    phi_4369_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e378 = unnamed.reflectionData[3i][0u];
        phi_4369_ = (_e378 < 0.5f);
    }
    let _e381 = phi_4369_;
    if _e381 {
        return 1f;
    }
    let _e382 = gl_FragCoord_1;
    let _e385 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e382.xy), 0i);
    return _e385.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e376 = (*ndc_3);
    uv_4 = ((_e376.xy * 0.5f) + vec2(0.5f));
    let _e382 = uv_4[1u];
    uv_4[1u] = (1f - _e382);
    let _e385 = uv_4;
    return _e385;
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
    var phi_3773_: bool;
    var phi_3780_: bool;
    var phi_3788_: bool;
    var phi_3795_: bool;
    var phi_3900_: bool;
    var phi_3921_: bool;

    let _e429 = unnamed.reflectionData[0i];
    settings = _e429;
    let _e432 = unnamed.reflectionData[1i];
    history = _e432;
    phi_3773_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e437 = unnamed.reflectionData[3i][1u];
        phi_3773_ = (_e437 < 0.5f);
    }
    let _e440 = phi_3773_;
    phi_3780_ = _e440;
    if !(_e440) {
        let _e443 = history[2u];
        phi_3780_ = (_e443 < 0.5f);
    }
    let _e446 = phi_3780_;
    phi_3788_ = _e446;
    if !(_e446) {
        let _e448 = (*roughness_2);
        let _e450 = history[0u];
        phi_3788_ = (_e448 >= _e450);
    }
    let _e453 = phi_3788_;
    phi_3795_ = _e453;
    if !(_e453) {
        let _e456 = settings[0u];
        phi_3795_ = (_e456 <= 0f);
    }
    let _e459 = phi_3795_;
    if _e459 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e460 = (*v_6);
    let _e462 = (*n_10);
    r_1 = reflect(-(_e460), _e462);
    let _e465 = settings[1u];
    reach_2 = _e465;
    let _e467 = settings[3u];
    thickness = _e467;
    let _e469 = settings[2u];
    steps = i32(_e469);
    let _e472 = unnamed_1.camera;
    let _e474 = world_1;
    eyeDistance = distance(_e472.xyz, _e474);
    let _e476 = world_1;
    let _e477 = (*n_10);
    let _e478 = eyeDistance;
    start_1 = (_e476 + (_e477 * max(0.01f, (0.002f * _e478))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e483 = k_1;
        if (_e483 <= 64i) {
            let _e485 = k_1;
            let _e486 = steps;
            if (_e485 > _e486) {
                break;
            }
            let _e488 = k_1;
            let _e490 = steps;
            f_2 = (f32(_e488) / f32(_e490));
            let _e493 = reach_2;
            let _e494 = f_2;
            let _e496 = f_2;
            t_3 = ((_e493 * _e494) * _e496);
            let _e498 = start_1;
            let _e499 = r_1;
            let _e500 = t_3;
            q_15 = (_e498 + (_e499 * _e500));
            let _e505 = unnamed.reflectionMatrices[0i];
            let _e506 = q_15;
            clip_1 = (_e505 * vec4<f32>(_e506.x, _e506.y, _e506.z, 1f));
            let _e513 = clip_1[3u];
            if (_e513 <= 0f) {
                break;
            }
            let _e515 = clip_1;
            let _e518 = clip_1[3u];
            ndc_4 = (_e515.xyz / vec3(_e518));
            let _e521 = ndc_4;
            let _e525 = any((abs(_e521.xy) > vec2<f32>(1f, 1f)));
            phi_3900_ = _e525;
            if !(_e525) {
                let _e528 = ndc_4[2u];
                phi_3900_ = (_e528 > 1f);
            }
            let _e531 = phi_3900_;
            if _e531 {
                break;
            }
            let _e532 = ndc_4;
            param_74 = _e532;
            let _e533 = historyUV_u0028_vf3_u003b((&param_74));
            let _e534 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e533, 0f);
            d_5 = _e534.x;
            let _e536 = d_5;
            let _e537 = (_e536 < 0.9999998f);
            phi_3921_ = _e537;
            if _e537 {
                let _e538 = d_5;
                let _e540 = ndc_4[2u];
                phi_3921_ = (_e538 < _e540);
            }
            let _e543 = phi_3921_;
            if _e543 {
                let _e546 = unnamed.reflectionMatrices[1i];
                let _e547 = ndc_4;
                let _e548 = _e547.xy;
                let _e549 = d_5;
                h_1 = (_e546 * vec4<f32>(_e548.x, _e548.y, _e549, 1f));
                let _e555 = unnamed_1.camera;
                let _e557 = q_15;
                let _e560 = unnamed_1.camera;
                let _e562 = h_1;
                let _e565 = h_1[3u];
                gap_2 = (distance(_e555.xyz, _e557) - distance(_e560.xyz, (_e562.xyz / vec3(_e565))));
                let _e570 = gap_2;
                let _e571 = thickness;
                let _e572 = t_3;
                let _e573 = last_1;
                if (_e570 < (_e571 + (_e572 - _e573))) {
                    let _e577 = t_3;
                    found = _e577;
                    break;
                }
            }
            let _e578 = t_3;
            last_1 = _e578;
            continue;
        } else {
            break;
        }
        continuing {
            let _e579 = k_1;
            k_1 = (_e579 + 1i);
        }
    }
    let _e581 = found;
    if (_e581 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e583 = last_1;
    lo_3 = _e583;
    let _e584 = found;
    hi_3 = _e584;
    k_2 = 0i;
    loop {
        let _e585 = k_2;
        if (_e585 < 6i) {
            let _e587 = lo_3;
            let _e588 = hi_3;
            mid = (0.5f * (_e587 + _e588));
            let _e593 = unnamed.reflectionMatrices[0i];
            let _e594 = start_1;
            let _e595 = r_1;
            let _e596 = mid;
            let _e598 = (_e594 + (_e595 * _e596));
            clip_2 = (_e593 * vec4<f32>(_e598.x, _e598.y, _e598.z, 1f));
            let _e604 = clip_2;
            let _e607 = clip_2[3u];
            ndc_5 = (_e604.xyz / vec3(_e607));
            let _e610 = ndc_5;
            param_75 = _e610;
            let _e611 = historyUV_u0028_vf3_u003b((&param_75));
            let _e612 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e611, 0f);
            d_6 = _e612.x;
            let _e614 = d_6;
            let _e616 = ndc_5[2u];
            if (_e614 < _e616) {
                let _e618 = mid;
                hi_3 = _e618;
            } else {
                let _e619 = mid;
                lo_3 = _e619;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e620 = k_2;
            k_2 = (_e620 + 1i);
        }
    }
    let _e624 = unnamed.reflectionMatrices[0i];
    let _e625 = start_1;
    let _e626 = r_1;
    let _e627 = hi_3;
    let _e629 = (_e625 + (_e626 * _e627));
    clip_3 = (_e624 * vec4<f32>(_e629.x, _e629.y, _e629.z, 1f));
    let _e635 = clip_3;
    let _e638 = clip_3[3u];
    ndc_6 = (_e635.xyz / vec3(_e638));
    let _e641 = ndc_6;
    param_76 = _e641;
    let _e642 = historyUV_u0028_vf3_u003b((&param_76));
    uv_5 = _e642;
    let _e643 = uv_5;
    let _e644 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e643, 0f);
    d_7 = _e644.x;
    let _e646 = d_7;
    if (_e646 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e650 = unnamed.reflectionMatrices[1i];
    let _e651 = ndc_6;
    let _e652 = _e651.xy;
    let _e653 = d_7;
    h_2 = (_e650 * vec4<f32>(_e652.x, _e652.y, _e653, 1f));
    let _e658 = h_2;
    let _e661 = h_2[3u];
    hit_2 = (_e658.xyz / vec3(_e661));
    let _e666 = unnamed.reflectionMatrices[2i];
    let _e667 = hit_2;
    before = (_e666 * vec4<f32>(_e667.x, _e667.y, _e667.z, 1f));
    let _e674 = before[3u];
    if (_e674 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e676 = before;
    let _e679 = before[3u];
    previous_1 = (_e676.xyz / vec3(_e679));
    let _e682 = previous_1;
    if any((abs(_e682.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e687 = previous_1;
    param_77 = _e687;
    let _e688 = historyUV_u0028_vf3_u003b((&param_77));
    back = _e688;
    let _e689 = back;
    let _e690 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e689, 0f);
    pd = _e690.x;
    let _e692 = pd;
    if (_e692 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e696 = unnamed.reflectionMatrices[3i];
    let _e697 = previous_1;
    let _e698 = _e697.xy;
    let _e699 = pd;
    ph = (_e696 * vec4<f32>(_e698.x, _e698.y, _e699, 1f));
    let _e704 = thickness;
    let _e707 = unnamed_1.camera;
    let _e709 = hit_2;
    tolerance = max((0.5f * _e704), (0.02f * distance(_e707.xyz, _e709)));
    let _e713 = ph;
    let _e716 = ph[3u];
    let _e719 = hit_2;
    let _e721 = tolerance;
    if (distance((_e713.xyz / vec3(_e716)), _e719) > _e721) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e723 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e723));
    let _e726 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e726));
    let _e731 = back;
    let _e732 = size_4;
    let _e735 = limit_1;
    let _e737 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e731, (vec2(0.5f) / _e732), _e735), 0f);
    c_8 = _e737.xyz;
    let _e739 = (*roughness_2);
    let _e740 = (*roughness_2);
    let _e742 = hi_3;
    let _e745 = unnamed_1.camera;
    let _e747 = hit_2;
    spread = min((((_e739 * _e740) * _e742) / max(distance(_e745.xyz, _e747), 0.1f)), 0.05f);
    let _e752 = spread;
    let _e754 = size_4[1u];
    if ((_e752 * _e754) >= 1f) {
        let _e757 = spread;
        let _e759 = size_4[1u];
        let _e762 = size_4[0u];
        let _e764 = spread;
        o = vec2<f32>(((_e757 * _e759) / _e762), _e764);
        let _e766 = back;
        let _e767 = o;
        let _e769 = size_4;
        let _e772 = limit_1;
        let _e774 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e766 + _e767), (vec2(0.5f) / _e769), _e772), 0f);
        let _e776 = c_8;
        c_8 = (_e776 + _e774.xyz);
        let _e778 = back;
        let _e779 = o;
        let _e781 = size_4;
        let _e784 = limit_1;
        let _e786 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e778 - _e779), (vec2(0.5f) / _e781), _e784), 0f);
        let _e788 = c_8;
        c_8 = (_e788 + _e786.xyz);
        let _e790 = back;
        let _e792 = o[0u];
        let _e794 = o[1u];
        let _e798 = size_4;
        let _e801 = limit_1;
        let _e803 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e790 + vec2<f32>(_e792, -(_e794))), (vec2(0.5f) / _e798), _e801), 0f);
        let _e805 = c_8;
        c_8 = (_e805 + _e803.xyz);
        let _e807 = back;
        let _e809 = o[0u];
        let _e812 = o[1u];
        let _e815 = size_4;
        let _e818 = limit_1;
        let _e820 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e807 + vec2<f32>(-(_e809), _e812)), (vec2(0.5f) / _e815), _e818), 0f);
        let _e822 = c_8;
        c_8 = (_e822 + _e820.xyz);
        let _e824 = c_8;
        c_8 = (_e824 * 0.2f);
    }
    let _e827 = surfaceMode[1u];
    if (_e827 < 0.5f) {
        let _e829 = c_8;
        param_78 = _e829;
        let _e830 = srgbToLinear_u0028_vf3_u003b((&param_78));
        c_8 = _e830;
    }
    let _e833 = unnamed_1.sun[3u];
    let _e835 = c_8;
    c_8 = (_e835 / vec3(max(_e833, 0.000001f)));
    let _e838 = uv_5;
    let _e839 = uv_5;
    let _e843 = back;
    let _e844 = back;
    edge_2 = min(min(_e838, (vec2(1f) - _e839)), min(_e843, (vec2(1f) - _e844)));
    let _e850 = edge_2[0u];
    let _e852 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e850, _e852));
    let _e855 = hi_3;
    let _e856 = reach_2;
    let _e860 = confidence;
    confidence = (_e860 * (1f - smoothstep(0.75f, 1f, (_e855 / _e856))));
    let _e863 = history[0u];
    let _e866 = history[0u];
    let _e867 = (*roughness_2);
    let _e870 = confidence;
    confidence = (_e870 * (1f - smoothstep((0.7f * _e863), _e866, _e867)));
    let _e872 = r_1;
    let _e873 = (*v_6);
    let _e877 = confidence;
    confidence = (_e877 * (1f - smoothstep(0.55f, 0.9f, dot(_e872, _e873))));
    let _e879 = c_8;
    let _e880 = max(_e879, vec3<f32>(0f, 0f, 0f));
    let _e881 = confidence;
    let _e883 = settings[0u];
    return vec4<f32>(_e880.x, _e880.y, _e880.z, (_e881 * _e883));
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

    let _e444 = unnamed.localLights[0i][1u];
    intensity = _e444;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e445 = (*n_11);
    param_79 = _e445;
    let _e446 = (*v_7);
    param_80 = _e446;
    let _e447 = (*roughness_3);
    param_81 = _e447;
    let _e448 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_79), (&param_80), (&param_81));
    traced = _e448;
    let _e449 = screenOcclusion_u0028_();
    let _e450 = (*ao_1);
    (*ao_1) = (_e450 * _e449);
    let _e452 = (*n_11);
    param_82 = _e452;
    let _e453 = (*v_7);
    param_83 = _e453;
    let _e454 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_82), (&param_83));
    baked = _e454;
    let _e455 = intensity;
    if (_e455 < 0f) {
        let _e457 = baked;
        let _e460 = baked[3u];
        let _e463 = (*base_2);
        let _e465 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e457.xyz, vec3(_e460)) * _e463) * (1f - _e465));
        let _e469 = traced[3u];
        if (_e469 > 0f) {
            let _e471 = (*n_11);
            let _e472 = (*v_7);
            nv = clamp(dot(_e471, _e472), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e475 = (*roughness_3);
            let _e476 = c0_;
            let _e478 = c1_;
            q_16 = ((_e476 * _e475) + _e478);
            let _e481 = q_16[0u];
            let _e483 = q_16[0u];
            let _e485 = nv;
            let _e490 = q_16[0u];
            let _e493 = q_16[1u];
            a004_ = ((min((_e481 * _e483), exp2((-9.28f * _e485))) * _e490) + _e493);
            let _e495 = a004_;
            let _e497 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e495) + _e497.zw);
            let _e500 = traced;
            let _e503 = traced[3u];
            let _e505 = (*base_2);
            let _e506 = (*metallic_1);
            let _e510 = ab[0u];
            let _e513 = ab[1u];
            let _e517 = (*ao_1);
            (*reflection_1) = (((_e500.xyz * _e503) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e505, vec3(_e506)) * _e510) + vec3(_e513))) * _e517);
        }
        let _e519 = ambient;
        let _e520 = (*ao_1);
        let _e522 = (*reflection_1);
        return ((_e519 * _e520) + _e522);
    }
    let _e527 = unnamed.reflectionData[2i][1u];
    layers = max(_e527, 1f);
    let _e529 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e529));
    let _e532 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e532).x) / 6f);
    let _e540 = unnamed.bakedLight[3i][3u];
    if (_e540 > 0f) {
        let _e545 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e545;
        let _e546 = textureDimensions(environmentMapTexture, 0i);
        let _e549 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e546)) / vec2(_e549));
    }
    let _e552 = (*v_7);
    let _e554 = (*n_11);
    r_2 = reflect(-(_e552), _e554);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e559 = unnamed.reflectionData[2i][0u];
    probes = i32(_e559);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e561 = i_6;
        if (_e561 < 4i) {
            let _e563 = i_6;
            let _e564 = probes;
            let _e566 = rest;
            if ((_e563 >= _e564) || (_e566 <= 0f)) {
                break;
            }
            let _e569 = i_6;
            param_84 = _e569;
            let _e570 = world_1;
            param_85 = _e570;
            let _e571 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_84), (&param_85));
            let _e572 = rest;
            w = min(_e571, _e572);
            let _e574 = w;
            if (_e574 <= 0f) {
                continue;
            }
            let _e576 = w;
            let _e577 = i_6;
            let _e583 = unnamed.reflectionData[(5i + (2i * _e577))][3u];
            scale = (_e576 * _e583);
            let _e585 = scale;
            let _e586 = i_6;
            param_86 = _e586;
            let _e587 = world_1;
            param_87 = _e587;
            let _e588 = r_2;
            param_88 = _e588;
            let _e589 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_86), (&param_87), (&param_88));
            param_89 = _e589;
            let _e590 = pitch_3;
            param_90 = _e590;
            let _e591 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
            let _e592 = i_6;
            param_91 = _e591;
            param_92 = f32((_e592 + 1i));
            let _e595 = (*roughness_3);
            param_93 = _e595;
            let _e596 = grid_2;
            param_94 = _e596;
            let _e597 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93), (&param_94));
            let _e599 = prefiltered;
            prefiltered = (_e599 + (_e597 * _e585));
            let _e601 = scale;
            let _e602 = (*n_11);
            param_95 = _e602;
            let _e603 = pitch_3;
            param_96 = _e603;
            let _e604 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_95), (&param_96));
            let _e605 = i_6;
            param_97 = _e604;
            param_98 = f32((_e605 + 1i));
            let _e608 = grid_2;
            param_99 = _e608;
            let _e609 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_97), (&param_98), (&param_99));
            let _e611 = irradianceOverPi;
            irradianceOverPi = (_e611 + (_e609 * _e601));
            let _e613 = w;
            let _e614 = rest;
            rest = (_e614 - _e613);
            continue;
        } else {
            break;
        }
        continuing {
            let _e616 = i_6;
            i_6 = (_e616 + 1i);
        }
    }
    let _e618 = rest;
    if (_e618 > 0f) {
        let _e620 = rest;
        let _e621 = intensity;
        let _e623 = r_2;
        param_100 = _e623;
        let _e624 = pitch_3;
        param_101 = _e624;
        let _e625 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_100), (&param_101));
        param_102 = _e625;
        param_103 = 0f;
        let _e626 = (*roughness_3);
        param_104 = _e626;
        let _e627 = grid_2;
        param_105 = _e627;
        let _e628 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_102), (&param_103), (&param_104), (&param_105));
        let _e630 = prefiltered;
        prefiltered = (_e630 + (_e628 * (_e620 * _e621)));
        let _e632 = rest;
        let _e633 = intensity;
        let _e635 = (*n_11);
        param_106 = _e635;
        let _e636 = pitch_3;
        param_107 = _e636;
        let _e637 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_106), (&param_107));
        param_108 = _e637;
        param_109 = 0f;
        let _e638 = grid_2;
        param_110 = _e638;
        let _e639 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_108), (&param_109), (&param_110));
        let _e641 = irradianceOverPi;
        irradianceOverPi = (_e641 + (_e639 * (_e632 * _e633)));
    }
    let _e644 = baked[3u];
    if (_e644 > 0f) {
        let _e646 = baked;
        let _e649 = irradianceOverPi;
        dark = min(1f, (dot(_e646.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e649, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e654 = dark;
        let _e656 = baked[3u];
        let _e658 = prefiltered;
        prefiltered = (_e658 * mix(1f, _e654, _e656));
        let _e660 = irradianceOverPi;
        let _e661 = baked;
        let _e664 = baked[3u];
        irradianceOverPi = mix(_e660, _e661.xyz, vec3(_e664));
    }
    let _e667 = prefiltered;
    let _e668 = traced;
    let _e671 = traced[3u];
    prefiltered = mix(_e667, _e668.xyz, vec3(_e671));
    let _e674 = (*n_11);
    let _e675 = (*v_7);
    let _e678 = (*roughness_3);
    param_111 = vec2<f32>(clamp(dot(_e674, _e675), 0f, 1f), _e678);
    let _e680 = pitch_3;
    param_112 = _e680;
    let _e681 = innerTile_u0028_vf2_u003b_f1_u003b((&param_111), (&param_112));
    lut = _e681;
    let _e682 = lut;
    let _e684 = grid_2;
    let _e686 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e682 + vec2<f32>(0f, 7f)) / _e684), 0f);
    ab_1 = _e686.xy;
    let _e688 = (*base_2);
    let _e689 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e688, vec3(_e689));
    let _e692 = f0_;
    let _e694 = ab_1[0u];
    let _e697 = ab_1[1u];
    f_3 = ((_e692 * _e694) + vec3(_e697));
    let _e700 = (*ao_1);
    let _e701 = prefiltered;
    let _e703 = f_3;
    (*reflection_1) = ((_e701 * _e700) * _e703);
    let _e705 = (*reflection_1);
    let _e706 = (*ao_1);
    let _e707 = irradianceOverPi;
    let _e709 = (*base_2);
    let _e711 = (*metallic_1);
    let _e714 = f_3;
    return (_e705 + ((((_e707 * _e706) * _e709) * (1f - _e711)) * (vec3(1f) - _e714)));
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
    var phi_2880_: bool;
    var phi_2891_: bool;

    let _e405 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e405));
    let _e408 = size_5;
    tile_1 = (_e408 / vec2<f32>(6f, 4f));
    let _e410 = (*distanceToLight);
    let _e413 = tile_1[0u];
    footprint = ((2f * _e410) / _e413);
    let _e415 = (*spot);
    if _e415 {
        let _e416 = (*outerCos);
        let _e417 = (*outerCos);
        let _e422 = (*outerCos);
        let _e426 = footprint;
        footprint = (_e426 * min(1f, (sqrt(max(0f, (1f - (_e416 * _e417)))) / max(0.001f, _e422))));
    }
    let _e428 = surfaceNormal_1;
    param_113 = _e428;
    param_114 = vec3<f32>(0f, 1f, 0f);
    let _e429 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_113), (&param_114));
    normal = _e429;
    let _e430 = normal;
    let _e431 = (*l_3);
    nl = dot(_e430, _e431);
    let _e433 = nl;
    if (_e433 < 0f) {
        let _e435 = normal;
        normal = -(_e435);
    }
    let _e437 = world_1;
    let _e438 = footprint;
    let _e439 = normal;
    let _e440 = nl;
    let _e441 = nl;
    let _e447 = (*l_3);
    receiver = (_e437 + (((_e439 * sqrt(max(0f, (1f - (_e440 * _e441))))) + (_e447 * 0.125f)) * _e438));
    let _e452 = (*spot);
    if _e452 {
        local_14 = 0i;
    } else {
        let _e453 = receiver;
        let _e454 = (*position);
        param_115 = (_e453 - _e454);
        let _e456 = pointFace_u0028_vf3_u003b((&param_115));
        local_14 = _e456;
    }
    let _e457 = local_14;
    face_3 = _e457;
    let _e458 = (*slot);
    let _e460 = face_3;
    let _e464 = unnamed.localMatrices[((6i * _e458) + _e460)];
    let _e465 = receiver;
    clip_4 = (_e464 * vec4<f32>(_e465.x, _e465.y, _e465.z, 1f));
    let _e472 = clip_4[3u];
    if (_e472 <= 0f) {
        return 1f;
    }
    let _e474 = clip_4;
    let _e477 = clip_4[3u];
    p_12 = (_e474.xyz / vec3(_e477));
    let _e481 = p_12[2u];
    let _e482 = (_e481 < 0f);
    phi_2880_ = _e482;
    if !(_e482) {
        let _e485 = p_12[2u];
        phi_2880_ = (_e485 > 1f);
    }
    let _e488 = phi_2880_;
    phi_2891_ = _e488;
    if !(_e488) {
        let _e490 = p_12;
        phi_2891_ = any((abs(_e490.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e496 = phi_2891_;
    if _e496 {
        return 1f;
    }
    let _e497 = p_12;
    uv_6 = ((_e497.xy * 0.5f) + vec2(0.5f));
    let _e503 = uv_6[1u];
    uv_6[1u] = (1f - _e503);
    let _e506 = uv_6;
    let _e507 = tile_1;
    texel_1 = ((_e506 * _e507) - vec2(0.5f));
    let _e511 = texel_1;
    first = (floor(_e511) + vec2(0.5f));
    let _e515 = tile_1;
    let _e516 = face_3;
    let _e518 = (*slot);
    origin_1 = (_e515 * vec2<f32>(f32(_e516), f32(_e518)));
    let _e522 = origin_1;
    let _e523 = first;
    let _e524 = tile_1;
    let _e529 = size_5;
    lo_4 = ((_e522 + clamp(_e523, vec2<f32>(0.5f, 0.5f), (_e524 - vec2(0.5f)))) / _e529);
    let _e531 = origin_1;
    let _e532 = first;
    let _e535 = tile_1;
    let _e540 = size_5;
    hi_4 = ((_e531 + clamp((_e532 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e535 - vec2(0.5f)))) / _e540);
    let _e542 = texel_1;
    f_4 = fract(_e542);
    let _e545 = p_12[2u];
    z_2 = (_e545 - 0.0000005f);
    let _e547 = z_2;
    let _e548 = lo_4;
    let _e549 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e548, 0f);
    a_4 = step(_e547, _e549.x);
    let _e552 = z_2;
    let _e554 = hi_4[0u];
    let _e556 = lo_4[1u];
    let _e558 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e554, _e556), 0f);
    b_2 = step(_e552, _e558.x);
    let _e561 = z_2;
    let _e563 = lo_4[0u];
    let _e565 = hi_4[1u];
    let _e567 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e563, _e565), 0f);
    c_9 = step(_e561, _e567.x);
    let _e570 = z_2;
    let _e571 = hi_4;
    let _e572 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e571, 0f);
    d_8 = step(_e570, _e572.x);
    let _e575 = a_4;
    let _e576 = b_2;
    let _e578 = f_4[0u];
    let _e580 = c_9;
    let _e581 = d_8;
    let _e583 = f_4[0u];
    let _e586 = f_4[1u];
    return mix(mix(_e575, _e576, _e578), mix(_e580, _e581, _e583), _e586);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e375 = (*index_1);
    let _e377 = (*index_1);
    let _e381 = textureLoad(localLightDataTexture, vec2<i32>((_e375 & 255i), (_e377 >> u32(8i))), 0i);
    return _e381;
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

    let _e397 = (*v_8);
    let _e398 = (*l_4);
    param_116 = (_e397 + _e398);
    let _e400 = (*n_12);
    param_117 = _e400;
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    h_3 = _e401;
    let _e402 = (*n_12);
    let _e403 = (*l_4);
    nl_1 = clamp(dot(_e402, _e403), 0f, 1f);
    let _e406 = (*n_12);
    let _e407 = (*v_8);
    nv_1 = clamp(dot(_e406, _e407), 0f, 1f);
    let _e410 = (*n_12);
    let _e411 = h_3;
    nh = clamp(dot(_e410, _e411), 0f, 1f);
    let _e414 = (*v_8);
    let _e415 = h_3;
    vh = clamp(dot(_e414, _e415), 0f, 1f);
    let _e418 = (*roughness_4);
    let _e419 = (*roughness_4);
    alpha = (_e418 * _e419);
    let _e421 = alpha;
    let _e422 = alpha;
    a2_ = (_e421 * _e422);
    let _e424 = nh;
    let _e425 = nh;
    let _e428 = a2_;
    let _e429 = nh;
    let _e431 = nh;
    f_5 = ((1f - (_e424 * _e425)) + ((_e428 * _e429) * _e431));
    let _e434 = a2_;
    let _e435 = f_5;
    let _e437 = f_5;
    distribution = (_e434 / ((3.1415927f * _e435) * _e437));
    let _e440 = nl_1;
    let _e441 = nv_1;
    let _e442 = nv_1;
    let _e444 = a2_;
    let _e447 = a2_;
    let _e451 = nv_1;
    let _e452 = nl_1;
    let _e453 = nl_1;
    let _e455 = a2_;
    let _e458 = a2_;
    smith = ((_e440 * sqrt((((_e441 * _e442) * (1f - _e444)) + _e447))) + (_e451 * sqrt((((_e452 * _e453) * (1f - _e455)) + _e458))));
    let _e463 = smith;
    if (_e463 > 0f) {
        let _e465 = distribution;
        let _e466 = smith;
        local_15 = (_e465 * (0.5f / _e466));
    } else {
        local_15 = 0f;
    }
    let _e469 = local_15;
    specular = _e469;
    let _e470 = vh;
    schlick = pow((1f - _e470), 5f);
    let _e473 = (*base_3);
    let _e476 = specular;
    let _e478 = schlick;
    dielectric = mix((_e473 / vec3(3.1415927f)), vec3(_e476), vec3((0.04f + (0.96f * _e478))));
    let _e483 = (*base_3);
    let _e484 = schlick;
    let _e487 = specular;
    metal = (mix(_e483, vec3<f32>(1f, 1f, 1f), vec3(_e484)) * _e487);
    let _e489 = nl_1;
    let _e491 = dielectric;
    let _e492 = metal;
    let _e493 = (*metallic_2);
    return (mix(_e491, _e492, vec3(_e493)) * (3.1415927f * _e489));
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
        let _e390 = layer_4;
        if (_e390 < 2i) {
            let _e392 = (*xz_1);
            let _e394 = layer_4;
            let _e397 = layer_4;
            p_13 = ((_e392 * 3.1f) + vec2<f32>((f32(_e394) * 17.3f), (f32(_e397) * 7.9f)));
            let _e402 = p_13;
            cell_1 = floor(_e402);
            let _e404 = cell_1;
            let _e405 = layer_4;
            param_118 = (_e404 + vec2((f32(_e405) * 31f)));
            let _e410 = hash21_u0028_vf2_u003b((&param_118));
            seed = _e410;
            let _e411 = cell_1;
            let _e414 = seed;
            let _e415 = cell_1;
            param_119 = (_e415 + vec2(5.7f));
            let _e418 = hash21_u0028_vf2_u003b((&param_119));
            center_2 = ((_e411 + vec2(0.25f)) + (vec2<f32>(_e414, _e418) * 0.5f));
            let _e422 = (*time_2);
            let _e424 = seed;
            age = fract(((_e422 * 1.1f) + (_e424 * 7.3f)));
            let _e428 = p_13;
            let _e429 = center_2;
            d_9 = (_e428 - _e429);
            let _e431 = d_9;
            r_3 = length(_e431);
            let _e433 = r_3;
            let _e434 = age;
            ring = (_e433 - (_e434 * 0.45f));
            let _e437 = ring;
            let _e440 = ring;
            let _e442 = ring;
            let _e447 = age;
            wave = ((sin((_e437 * 42f)) * exp(((-(_e440) * _e442) * 160f))) * (1f - _e447));
            let _e450 = r_3;
            if (_e450 > 0.0001f) {
                let _e452 = d_9;
                let _e453 = r_3;
                let _e456 = wave;
                local_16 = ((_e452 / vec2(_e453)) * _e456);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e458 = local_16;
            let _e459 = slope_1;
            slope_1 = (_e459 + _e458);
            continue;
        } else {
            break;
        }
        continuing {
            let _e461 = layer_4;
            layer_4 = (_e461 + 1i);
        }
    }
    let _e463 = slope_1;
    return (_e463 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_120: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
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

    let _e400 = world_1;
    param_120 = _e400;
    let _e401 = shelterCover_u0028_vf3_u003b((&param_120));
    cover_2 = _e401;
    let _e405 = unnamed.weatherData[0i][0u];
    let _e409 = unnamed.weatherData[1i][0u];
    let _e410 = cover_2;
    wet = mix(_e405, _e409, _e410);
    let _e415 = unnamed.weatherData[0i][2u];
    let _e419 = unnamed.weatherData[1i][1u];
    let _e420 = cover_2;
    snow = mix(_e415, _e419, _e420);
    let _e425 = unnamed.weatherData[0i][1u];
    let _e426 = cover_2;
    puddles = (_e425 * (1f - _e426));
    let _e432 = unnamed.weatherData[0i][3u];
    let _e433 = cover_2;
    rain = (_e432 * (1f - _e433));
    let _e437 = (*geometric)[1u];
    up_1 = clamp(_e437, 0f, 1f);
    let _e439 = world_1;
    let _e444 = unnamed.weatherData[2i][3u];
    xz_2 = (_e439.xz / vec2(max(_e444, 0.001f)));
    let _e448 = xz_2;
    param_121 = _e448;
    let _e449 = noise2_u0028_vf2_u003b((&param_121));
    let _e451 = xz_2;
    param_122 = ((_e451 * 2.7f) + vec2(3.1f));
    let _e455 = noise2_u0028_vf2_u003b((&param_122));
    let _e458 = xz_2;
    param_123 = ((_e458 * 7.3f) + vec2(1.7f));
    let _e462 = noise2_u0028_vf2_u003b((&param_123));
    pattern = (((0.62f * _e449) + (0.26f * _e455)) + (0.12f * _e462));
    let _e465 = wet;
    if (_e465 > 0f) {
        let _e467 = wet;
        let _e468 = up_1;
        let _e472 = pattern;
        w_1 = ((_e467 * (0.45f + (0.55f * _e468))) * (0.85f + (0.3f * _e472)));
        let _e476 = w_1;
        w_1 = clamp(_e476, 0f, 1f);
        let _e478 = w_1;
        let _e480 = (*metallic_3);
        let _e484 = (*base_4);
        (*base_4) = (_e484 * (1f - ((0.5f * _e478) * (1f - _e480))));
        let _e486 = (*roughness_5);
        let _e487 = (*roughness_5);
        let _e489 = w_1;
        (*roughness_5) = mix(_e486, min(_e487, 0.12f), _e489);
    }
    let _e491 = puddles;
    let _e493 = up_1;
    if ((_e491 > 0f) && (_e493 > 0.9f)) {
        let _e496 = puddles;
        let _e499 = puddles;
        let _e502 = pattern;
        let _e505 = up_1;
        water = (smoothstep(((1f - _e496) - 0.04f), ((1f - _e499) + 0.04f), (1f - _e502)) * smoothstep(0.9f, 0.97f, _e505));
        let _e508 = water;
        let _e510 = (*metallic_3);
        let _e514 = (*base_4);
        (*base_4) = (_e514 * (1f - ((0.35f * _e508) * (1f - _e510))));
        let _e516 = (*metallic_3);
        let _e517 = water;
        (*metallic_3) = mix(_e516, 0f, _e517);
        let _e519 = (*roughness_5);
        let _e520 = water;
        (*roughness_5) = mix(_e519, 0.02f, _e520);
        let _e522 = (*ao_2);
        let _e523 = water;
        (*ao_2) = mix(_e522, 1f, _e523);
        let _e525 = rain;
        if (_e525 > 0f) {
            let _e527 = rain;
            let _e528 = world_1;
            param_124 = _e528.xz;
            let _e532 = unnamed_1.camera[3u];
            param_125 = _e532;
            let _e533 = ripples_u0028_vf2_u003b_f1_u003b((&param_124), (&param_125));
            local_17 = (_e533 * _e527);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e535 = local_17;
        slope_2 = _e535;
        let _e536 = (*n_13);
        let _e538 = slope_2[0u];
        let _e541 = slope_2[1u];
        let _e545 = water;
        (*n_13) = normalize(mix(_e536, normalize(vec3<f32>(-(_e538), 1f, -(_e541))), vec3(_e545)));
    }
    let _e549 = snow;
    if (_e549 > 0f) {
        let _e551 = up_1;
        let _e553 = snow;
        let _e556 = snow;
        let _e559 = pattern;
        let _e562 = world_1;
        param_126 = (_e562.xz * 9.1f);
        let _e565 = noise2_u0028_vf2_u003b((&param_126));
        lying = (smoothstep(0.35f, 0.8f, _e551) * smoothstep(((1f - _e553) - 0.1f), ((1f - _e556) + 0.1f), ((1f - (0.5f * _e559)) - (0.5f * _e565))));
        let _e570 = (*base_4);
        let _e571 = lying;
        (*base_4) = mix(_e570, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e571));
        let _e574 = (*metallic_3);
        let _e575 = lying;
        (*metallic_3) = mix(_e574, 0f, _e575);
        let _e577 = (*roughness_5);
        let _e578 = lying;
        (*roughness_5) = mix(_e577, 0.7f, _e578);
        let _e580 = (*ao_2);
        let _e581 = lying;
        (*ao_2) = mix(_e580, 1f, _e581);
        let _e583 = (*n_13);
        let _e584 = (*geometric);
        let _e585 = lying;
        (*n_13) = normalize(mix(_e583, _e584, vec3(_e585)));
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

    let _e389 = world_1;
    let _e390 = dpdx(_e389);
    dx = _e390;
    let _e391 = world_1;
    let _e392 = dpdy(_e391);
    dy = _e392;
    let _e393 = coord_1;
    let _e394 = dpdx(_e393);
    uvX = _e394;
    let _e395 = coord_1;
    let _e396 = dpdy(_e395);
    uvY = _e396;
    let _e398 = uvX[0u];
    let _e400 = uvY[1u];
    let _e403 = uvX[1u];
    let _e405 = uvY[0u];
    det_1 = ((_e398 * _e400) - (_e403 * _e405));
    let _e408 = det_1;
    let _e409 = det_1;
    let _e411 = uvX;
    let _e412 = uvX;
    let _e415 = uvY;
    let _e416 = uvY;
    if ((_e408 * _e409) <= ((0.0000000001f * dot(_e411, _e412)) * dot(_e415, _e416))) {
        let _e420 = (*n_14);
        return _e420;
    }
    let _e421 = dx;
    let _e423 = uvY[1u];
    let _e425 = dy;
    let _e427 = uvX[1u];
    let _e430 = det_1;
    du = (((_e421 * _e423) - (_e425 * _e427)) * sign(_e430));
    let _e433 = dy;
    let _e435 = uvX[0u];
    let _e437 = dx;
    let _e439 = uvY[0u];
    let _e442 = det_1;
    dv = (((_e433 * _e435) - (_e437 * _e439)) * sign(_e442));
    let _e445 = du;
    let _e446 = (*n_14);
    let _e447 = (*n_14);
    let _e448 = du;
    tangent = (_e445 - (_e446 * dot(_e447, _e448)));
    let _e452 = tangent;
    let _e453 = tangent;
    let _e455 = du;
    let _e456 = du;
    if (dot(_e452, _e453) <= (0.0000000001f * dot(_e455, _e456))) {
        let _e460 = (*n_14);
        return _e460;
    }
    let _e461 = tangent;
    tangent = normalize(_e461);
    let _e463 = (*n_14);
    let _e464 = tangent;
    bitangent = cross(_e463, _e464);
    let _e466 = bitangent;
    let _e467 = dv;
    handedness = dot(_e466, _e467);
    let _e469 = handedness;
    let _e470 = handedness;
    let _e472 = dv;
    let _e473 = dv;
    if ((_e469 * _e470) <= (0.0000000001f * dot(_e472, _e473))) {
        let _e477 = (*n_14);
        return _e477;
    }
    let _e478 = (*sampleRGB);
    local_18 = ((_e478 * 2f) - vec3(1f));
    let _e484 = unnamed_1.emissionNormal[3u];
    let _e485 = local_18;
    let _e487 = (_e485.xy * _e484);
    local_18[0u] = _e487.x;
    local_18[1u] = _e487.y;
    let _e492 = tangent;
    let _e494 = local_18[0u];
    let _e496 = bitangent;
    let _e497 = handedness;
    let _e501 = local_18[1u];
    let _e504 = (*n_14);
    let _e506 = local_18[2u];
    param_127 = (((_e492 * _e494) + ((_e496 * sign(_e497)) * _e501)) + (_e504 * _e506));
    let _e509 = (*n_14);
    param_128 = _e509;
    let _e510 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    return _e510;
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
    var phi_5563_: bool;
    var phi_5629_: bool;
    var phi_5637_: bool;
    var phi_5643_: bool;

    let _e501 = unnamed_1.baseFactor;
    let _e502 = albedo_1;
    base_5 = (_e501 * _e502);
    let _e505 = unnamed_1.emissionNormal;
    emission = _e505.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e507 = surfaceNormal_1;
    param_129 = _e507;
    param_130 = vec3<f32>(0f, 1f, 0f);
    let _e508 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_129), (&param_130));
    n_15 = _e508;
    let _e509 = world_1;
    let _e510 = dpdx(_e509);
    dpdx_4 = _e510;
    let _e511 = world_1;
    let _e512 = dpdy(_e511);
    dpdy_4 = _e512;
    let _e514 = gl_FragCoord_1[2u];
    let _e515 = dpdx(_e514);
    let _e517 = gl_FragCoord_1[2u];
    let _e518 = dpdy(_e517);
    depthSlope_2 = vec2<f32>(_e515, _e518);
    let _e521 = metalRoughOcclusion[3u];
    if (_e521 > 0.5f) {
        let _e523 = mapRegion;
        tile_2 = (_e523.zw * 0.5f);
        let _e526 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e526)));
        let _e531 = mapRegion;
        let _e533 = coord_1;
        let _e534 = tile_2;
        let _e536 = edge_3;
        let _e537 = edge_3;
        let _e538 = tile_2;
        let _e539 = edge_3;
        uv_7 = (_e531.xy + clamp((_e533 * _e534), _e536, max(_e537, (_e538 - _e539))));
        let _e544 = uv_7;
        let _e545 = textureSample(atlasTexture, atlasSampler, _e544);
        colorMap = _e545;
        let _e546 = colorMap;
        param_131 = _e546.xyz;
        let _e548 = srgbToLinear_u0028_vf3_u003b((&param_131));
        let _e550 = colorMap[3u];
        let _e555 = base_5;
        base_5 = (_e555 * vec4<f32>(_e548.x, _e548.y, _e548.z, _e550));
        let _e557 = uv_7;
        let _e559 = tile_2[0u];
        let _e562 = textureSample(atlasTexture, atlasSampler, (_e557 + vec2<f32>(_e559, 0f)));
        let _e563 = n_15;
        param_132 = _e563;
        param_133 = _e562.xyz;
        let _e565 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
        n_15 = _e565;
        let _e566 = uv_7;
        let _e568 = tile_2[1u];
        let _e571 = textureSample(atlasTexture, atlasSampler, (_e566 + vec2<f32>(0f, _e568)));
        orm = _e571.xyz;
        let _e573 = uv_7;
        let _e574 = tile_2;
        let _e576 = textureSample(atlasTexture, atlasSampler, (_e573 + _e574));
        param_134 = _e576.xyz;
        let _e578 = srgbToLinear_u0028_vf3_u003b((&param_134));
        let _e579 = emission;
        emission = (_e579 * _e578);
    }
    let _e582 = metalRoughOcclusion[0u];
    let _e584 = orm[2u];
    metallic_4 = clamp((_e582 * _e584), 0f, 1f);
    let _e588 = metalRoughOcclusion[1u];
    let _e590 = orm[1u];
    roughness_6 = clamp((_e588 * _e590), 0.045f, 1f);
    let _e594 = orm[0u];
    let _e596 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e594, _e596);
    let _e601 = unnamed.weatherData[1i][3u];
    let _e602 = (_e601 > 0f);
    phi_5563_ = _e602;
    if !(_e602) {
        let _e606 = unnamed.weatherData[0i];
        let _e609 = unnamed.weatherData[0i];
        let _e614 = unnamed.weatherData[1i][0u];
        let _e619 = unnamed.weatherData[1i][1u];
        phi_5563_ = (((dot(_e606, _e609) + _e614) + _e619) > 0f);
    }
    let _e623 = phi_5563_;
    weather = _e623;
    if NO_WEATHER {
        weather = false;
    }
    let _e624 = weather;
    if _e624 {
        let _e625 = base_5;
        b_3 = _e625.xyz;
        let _e627 = surfaceNormal_1;
        param_135 = _e627;
        param_136 = vec3<f32>(0f, 1f, 0f);
        let _e628 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
        let _e629 = b_3;
        param_137 = _e629;
        let _e630 = metallic_4;
        param_138 = _e630;
        let _e631 = roughness_6;
        param_139 = _e631;
        let _e632 = ao_3;
        param_140 = _e632;
        let _e633 = n_15;
        param_141 = _e633;
        param_142 = _e628;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
        let _e634 = param_137;
        b_3 = _e634;
        let _e635 = param_138;
        metallic_4 = _e635;
        let _e636 = param_139;
        roughness_6 = _e636;
        let _e637 = param_140;
        ao_3 = _e637;
        let _e638 = param_141;
        n_15 = _e638;
        let _e639 = b_3;
        base_5[0u] = _e639.x;
        base_5[1u] = _e639.y;
        base_5[2u] = _e639.z;
    }
    let _e646 = base_5;
    shadedBase = _e646.xyz;
    let _e649 = unnamed_1.camera;
    let _e651 = world_1;
    param_143 = (_e649.xyz - _e651);
    let _e653 = n_15;
    param_144 = _e653;
    let _e654 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    v_9 = _e654;
    let _e656 = unnamed_1.sun;
    param_145 = _e656.xyz;
    param_146 = vec3<f32>(0f, 0f, 0f);
    let _e658 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    l_5 = _e658;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5629_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e662 = unnamed.cascadeView[3u];
        phi_5629_ = (_e662 < 0.5f);
    }
    let _e665 = phi_5629_;
    phi_5637_ = _e665;
    if !(_e665) {
        let _e667 = n_15;
        let _e668 = l_5;
        phi_5637_ = (dot(_e667, _e668) > 0f);
    }
    let _e672 = phi_5637_;
    phi_5643_ = _e672;
    if !(_e672) {
        let _e674 = debugView_u0028_();
        phi_5643_ = (_e674 == 9i);
    }
    let _e677 = phi_5643_;
    if _e677 {
        let _e678 = surfaceNormal_1;
        param_147 = _e678;
        let _e679 = n_15;
        param_148 = _e679;
        let _e680 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
        param_149 = _e680;
        let _e681 = dpdx_4;
        param_150 = _e681;
        let _e682 = dpdy_4;
        param_151 = _e682;
        let _e683 = depthSlope_2;
        param_152 = _e683;
        let _e684 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_149), (&param_150), (&param_151), (&param_152));
        shadow_1 = _e684;
        let _e685 = shadow_1;
        if (_e685 > 0f) {
            let _e689 = unnamed.skyLight[0i];
            let _e691 = shadedBase;
            param_153 = _e691;
            let _e692 = metallic_4;
            param_154 = _e692;
            let _e693 = roughness_6;
            param_155 = _e693;
            let _e694 = n_15;
            param_156 = _e694;
            let _e695 = v_9;
            param_157 = _e695;
            let _e696 = l_5;
            param_158 = _e696;
            let _e697 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_153), (&param_154), (&param_155), (&param_156), (&param_157), (&param_158));
            let _e699 = shadow_1;
            direct_1 = ((_e689.xyz * _e697) * _e699);
        }
    }
    first_1 = 0i;
    count_4 = 0i;
    let _e704 = unnamed.localLights[0i][0u];
    clustered = (_e704 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e706 = clustered;
    if _e706 {
        let _e709 = unnamed.localLights[1i];
        grid_3 = _e709;
        let _e712 = unnamed.localLights[2i];
        slices = _e712;
        let _e713 = screenPosition;
        let _e716 = screenPosition[2u];
        ndc_7 = (_e713.xy / vec2(_e716));
        let _e719 = ndc_7;
        let _e723 = grid_3;
        let _e727 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e719 * 0.5f) + vec2(0.5f)) * _e723.xy)), vec2<f32>(0f, 0f), (_e727.xy - vec2(1f))));
        let _e733 = world_1;
        let _e735 = unnamed_1.camera;
        range_1 = length((_e733 - _e735.xyz));
        let _e739 = range_1;
        let _e741 = slices[0u];
        if (_e739 <= _e741) {
            local_19 = 0i;
        } else {
            let _e743 = range_1;
            let _e745 = slices[0u];
            let _e749 = slices[1u];
            local_19 = i32(floor((log((_e743 / _e745)) * _e749)));
        }
        let _e753 = local_19;
        slice = _e753;
        let _e754 = slice;
        let _e756 = grid_3[2u];
        if (_e754 < i32(_e756)) {
            let _e759 = slice;
            let _e761 = grid_3[1u];
            let _e765 = tile_3[1u];
            let _e768 = grid_3[0u];
            let _e772 = tile_3[0u];
            cluster = ((((_e759 * i32(_e761)) + _e765) * i32(_e768)) + _e772);
            let _e775 = grid_3[3u];
            let _e777 = cluster;
            param_159 = (i32(_e775) + (_e777 / 2i));
            let _e780 = lightTexel_u0028_i1_u003b((&param_159));
            ranges = _e780;
            let _e781 = cluster;
            if ((_e781 & 1i) == 0i) {
                let _e784 = ranges;
                local_20 = _e784.xy;
            } else {
                let _e786 = ranges;
                local_20 = _e786.zw;
            }
            let _e788 = local_20;
            entry = _e788;
            let _e790 = entry[0u];
            first_1 = i32(_e790);
            let _e793 = entry[1u];
            count_4 = i32(_e793);
        }
    }
    k_3 = 0i;
    loop {
        let _e795 = k_3;
        let _e796 = count_4;
        if (_e795 < _e796) {
            let _e798 = first_1;
            let _e799 = k_3;
            item = (_e798 + _e799);
            let _e804 = unnamed.localLights[2i][2u];
            let _e806 = item;
            param_160 = (i32(_e804) + (_e806 / 4i));
            let _e809 = lightTexel_u0028_i1_u003b((&param_160));
            let _e810 = item;
            let _e811 = (_e810 & 3i);
            i_7 = i32(select(select(select(_e809[0i], _e809[1i], (1i == _e811)), _e809[2i], (2i == _e811)), _e809[3i], (3i == _e811)));
            let _e827 = i_7;
            offset_13 = (4i * _e827);
            let _e829 = offset_13;
            param_161 = _e829;
            let _e830 = lightTexel_u0028_i1_u003b((&param_161));
            source = _e830;
            let _e831 = offset_13;
            param_162 = (_e831 + 1i);
            let _e833 = lightTexel_u0028_i1_u003b((&param_162));
            intensity_1 = _e833;
            let _e834 = intensity_1;
            if !(any((_e834.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e839 = source;
            let _e841 = world_1;
            delta_1 = (_e839.xyz - _e841);
            let _e843 = delta_1;
            let _e844 = delta_1;
            d2_ = dot(_e843, _e844);
            let _e847 = source[3u];
            let _e849 = source[3u];
            r2_ = (_e847 * _e849);
            let _e851 = d2_;
            let _e853 = d2_;
            let _e854 = r2_;
            if ((_e851 <= 0.00000000000000000001f) || (_e853 >= _e854)) {
                continue;
            }
            let _e857 = delta_1;
            let _e858 = d2_;
            toward = (_e857 * inverseSqrt(_e858));
            let _e861 = n_15;
            let _e862 = toward;
            if (dot(_e861, _e862) <= 0f) {
                continue;
            }
            let _e865 = d2_;
            let _e866 = r2_;
            ratio = (_e865 / _e866);
            let _e868 = ratio;
            let _e869 = ratio;
            cutoff = max(0f, (1f - (_e868 * _e869)));
            let _e873 = cutoff;
            let _e874 = cutoff;
            let _e876 = d2_;
            attenuation = ((_e873 * _e874) / max(_e876, 0.0001f));
            let _e880 = intensity_1[3u];
            spot_1 = (_e880 > 0.5f);
            let _e882 = offset_13;
            param_163 = (_e882 + 2i);
            let _e884 = lightTexel_u0028_i1_u003b((&param_163));
            cone = _e884;
            let _e885 = offset_13;
            param_164 = (_e885 + 3i);
            let _e887 = lightTexel_u0028_i1_u003b((&param_164));
            settings_1 = _e887;
            let _e888 = spot_1;
            if _e888 {
                let _e889 = cone;
                let _e891 = toward;
                angle = dot(_e889.xyz, -(_e891));
                let _e894 = angle;
                let _e896 = cone[3u];
                if (_e894 <= _e896) {
                    continue;
                }
                let _e899 = settings_1[0u];
                let _e901 = cone[3u];
                if (_e899 > _e901) {
                    let _e904 = cone[3u];
                    let _e906 = settings_1[0u];
                    let _e907 = angle;
                    let _e909 = attenuation;
                    attenuation = (_e909 * smoothstep(_e904, _e906, _e907));
                }
            }
            let _e912 = settings_1[1u];
            if (_e912 > 0.5f) {
                let _e915 = settings_1[1u];
                let _e918 = d2_;
                param_165 = (i32(_e915) - 1i);
                let _e920 = spot_1;
                param_166 = _e920;
                let _e921 = source;
                param_167 = _e921.xyz;
                let _e923 = toward;
                param_168 = _e923;
                param_169 = sqrt(_e918);
                let _e925 = cone[3u];
                param_170 = _e925;
                let _e926 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_165), (&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
                let _e927 = attenuation;
                attenuation = (_e927 * _e926);
            }
            let _e929 = shadedBase;
            param_171 = _e929;
            let _e930 = metallic_4;
            param_172 = _e930;
            let _e931 = roughness_6;
            param_173 = _e931;
            let _e932 = n_15;
            param_174 = _e932;
            let _e933 = v_9;
            param_175 = _e933;
            let _e934 = toward;
            param_176 = _e934;
            let _e935 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_171), (&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
            let _e936 = intensity_1;
            let _e939 = attenuation;
            let _e942 = direct_1;
            direct_1 = (_e942 + ((_e935 * _e936.xyz) * (_e939 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e944 = k_3;
            k_3 = (_e944 + 1i);
        }
    }
    let _e946 = shadedBase;
    param_177 = _e946;
    let _e947 = metallic_4;
    param_178 = _e947;
    let _e948 = roughness_6;
    param_179 = _e948;
    let _e949 = ao_3;
    param_180 = _e949;
    let _e950 = n_15;
    param_181 = _e950;
    let _e951 = v_9;
    param_182 = _e951;
    let _e952 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_177), (&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
    let _e953 = param_183;
    reflection_2 = _e953;
    ambient_1 = _e952;
    let _e954 = shadedBase;
    param_184 = _e954;
    let _e955 = metallic_4;
    param_185 = _e955;
    let _e956 = ao_3;
    param_186 = _e956;
    let _e957 = n_15;
    param_187 = _e957;
    let _e958 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187));
    flash_1 = _e958;
    let _e959 = debugView_u0028_();
    view_1 = _e959;
    let _e960 = view_1;
    if (_e960 != 0i) {
        let _e962 = direct_1;
        let _e963 = flash_1;
        let _e967 = unnamed_1.sun[3u];
        let _e969 = ambient_1;
        let _e970 = reflection_2;
        let _e974 = unnamed_1.sun[3u];
        let _e976 = reflection_2;
        let _e979 = unnamed_1.sun[3u];
        let _e981 = view_1;
        param_188 = _e981;
        let _e982 = base_5;
        param_189 = _e982.xyz;
        let _e984 = n_15;
        param_190 = _e984;
        let _e985 = roughness_6;
        param_191 = _e985;
        param_192 = ((_e962 + _e963) * _e967);
        param_193 = ((_e969 - _e970) * _e974);
        param_194 = (_e976 * _e979);
        let _e986 = shadow_1;
        param_195 = _e986;
        let _e987 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
        return _e987;
    }
    let _e988 = flash_1;
    let _e989 = ambient_1;
    ambient_1 = (_e989 + _e988);
    let _e991 = direct_1;
    let _e992 = ambient_1;
    let _e994 = emission;
    param_196 = ((_e991 + _e992) + _e994);
    let _e996 = applyHaze_u0028_vf3_u003b((&param_196));
    let _e999 = unnamed_1.sun[3u];
    radiance = (_e996 * _e999);
    let _e1002 = surfaceMode[1u];
    if (_e1002 > 0.5f) {
        let _e1004 = radiance;
        let _e1007 = clamp(_e1004, vec3(0f), vec3(65504f));
        let _e1009 = base_5[3u];
        return vec4<f32>(_e1007.x, _e1007.y, _e1007.z, _e1009);
    }
    let _e1014 = radiance;
    param_197 = _e1014;
    let _e1015 = linearToSrgb_u0028_vf3_u003b((&param_197));
    let _e1017 = base_5[3u];
    return vec4<f32>(_e1015.x, _e1015.y, _e1015.z, _e1017);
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
    var phi_6597_: bool;

    let _e446 = gl_FragCoord_1;
    let _e449 = unnamed_1.pixelToNdc;
    let _e453 = unnamed_1.pixelToNdc;
    let _e455 = ((_e446.xy * _e449.xy) + _e453.zw);
    let _e458 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e455.x, _e455.y, 1f, _e458);
    let _e463 = unnamed_1.drawMaterial;
    surfaceMode = _e463;
    let _e465 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e465;
    let _e467 = unnamed_1.drawRegion;
    mapRegion = _e467;
    let _e469 = surfaceMode[0u];
    kind = _e469;
    let _e470 = kind;
    if (_e470 == 8f) {
        let _e472 = physicalColor_u0028_();
        pixel = _e472;
        let _e473 = debugView_u0028_();
        if (_e473 == 0i) {
            let _e475 = softEdge_u0028_();
            let _e477 = pixel[3u];
            pixel[3u] = (_e477 * _e475);
        }
        return;
    }
    let _e480 = world_1;
    let _e482 = unnamed_1.camera;
    path_1 = (_e480 - _e482.xyz);
    let _e485 = path_1;
    dist_1 = max(0.001f, length(_e485));
    let _e488 = path_1;
    let _e489 = dist_1;
    ray_1 = (_e488 / vec3(_e489));
    let _e492 = ray_1;
    let _e494 = unnamed_1.sun;
    light_5 = max(0f, dot(_e492, _e494.xyz));
    let _e498 = screenPosition;
    let _e501 = screenPosition[2u];
    ndc_8 = (_e498.xy / vec2(_e501));
    let _e504 = debugView_u0028_();
    view_2 = _e504;
    let _e505 = kind;
    if (_e505 == 7f) {
        let _e507 = view_2;
        if (_e507 == 0i) {
            let _e509 = ray_1;
            param_198 = _e509;
            let _e510 = light_5;
            param_199 = _e510;
            let _e511 = sky_u0028_vf3_u003b_f1_u003b((&param_198), (&param_199));
            param_200 = _e511;
            let _e512 = ndc_8;
            param_201 = _e512;
            let _e513 = grade_u0028_vf3_u003b_vf2_u003b((&param_200), (&param_201));
            local_21 = vec4<f32>(_e513.x, _e513.y, _e513.z, 1f);
        } else {
            let _e518 = view_2;
            let _e520 = view_2;
            if ((_e518 == 5i) || (_e520 > 9i)) {
                let _e523 = view_2;
                param_202 = _e523;
                param_203 = vec3<f32>(0f, 0f, 0f);
                param_204 = vec3<f32>(0f, 0f, 0f);
                param_205 = 1f;
                param_206 = vec3<f32>(0f, 0f, 0f);
                param_207 = vec3<f32>(0f, 0f, 0f);
                param_208 = vec3<f32>(0f, 0f, 0f);
                param_209 = 1f;
                let _e524 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_202), (&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                local_22 = _e524;
            } else {
                local_22 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e525 = local_22;
            local_21 = _e525;
        }
        let _e526 = local_21;
        pixel = _e526;
        return;
    }
    let _e527 = albedo_1;
    let _e528 = coord_1;
    let _e529 = textureSample(atlasTexture, atlasSampler, _e528);
    base_6 = (_e527 * _e529);
    let _e531 = surfaceNormal_1;
    n_16 = normalize(_e531);
    let _e534 = unnamed_1.sun;
    let _e536 = ray_1;
    h_4 = normalize((_e534.xyz - _e536));
    let _e539 = base_6;
    rgb = _e539.xyz;
    let _e541 = world_1;
    let _e542 = dpdx(_e541);
    let _e543 = world_1;
    let _e544 = dpdy(_e543);
    let _e546 = gl_FragCoord_1[2u];
    let _e547 = dpdx(_e546);
    let _e549 = gl_FragCoord_1[2u];
    let _e550 = dpdy(_e549);
    let _e552 = n_16;
    param_210 = _e552;
    param_211 = _e542;
    param_212 = _e544;
    param_213 = vec2<f32>(_e547, _e550);
    let _e553 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_210), (&param_211), (&param_212), (&param_213));
    shadow_2 = _e553;
    let _e554 = n_16;
    let _e556 = unnamed_1.sun;
    daylight = max(0f, dot(_e554, _e556.xyz));
    let _e560 = view_2;
    if (_e560 != 0i) {
        let _e563 = n_16[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e563))));
        let _e568 = rgb;
        param_214 = _e568;
        let _e569 = srgbToLinear_u0028_vf3_u003b((&param_214));
        let _e570 = rgb;
        let _e572 = daylight;
        let _e574 = shadow_2;
        param_215 = clamp((((_e570 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e572) * _e574), vec3(0f), vec3(1f));
        let _e579 = srgbToLinear_u0028_vf3_u003b((&param_215));
        let _e580 = rgb;
        let _e581 = skyTerm;
        param_216 = clamp((_e580 * _e581), vec3(0f), vec3(1f));
        let _e586 = srgbToLinear_u0028_vf3_u003b((&param_216));
        let _e587 = view_2;
        param_217 = _e587;
        param_218 = _e569;
        let _e588 = n_16;
        param_219 = _e588;
        param_220 = 1f;
        param_221 = _e579;
        param_222 = _e586;
        param_223 = vec3<f32>(0f, 0f, 0f);
        let _e589 = shadow_2;
        param_224 = _e589;
        let _e590 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        pixel = _e590;
        return;
    }
    let _e593 = unnamed_1.camera[3u];
    time_3 = _e593;
    let _e594 = world_1;
    let _e597 = world_1[1u];
    plane_13 = (_e594.xz + (vec2<f32>(0.371f, 1.033f) * _e597));
    let _e600 = plane_13;
    param_225 = floor((_e600 * 24f));
    let _e603 = hash21_u0028_vf2_u003b((&param_225));
    detail = (_e603 - 0.5f);
    let _e605 = plane_13;
    param_226 = (_e605 * 2.4f);
    let _e607 = noise2_u0028_vf2_u003b((&param_226));
    mottling = (_e607 - 0.5f);
    let _e609 = detail;
    let _e612 = mottling;
    local_23 = ((1f + (0.094f * _e609)) + (0.115f * _e612));
    let _e615 = world_1;
    let _e617 = unnamed_1.drawFlash;
    flashDist = length((_e615 - _e617.xyz));
    let _e623 = unnamed_1.drawFlash[3u];
    let _e624 = flashDist;
    let _e625 = flashDist;
    heat = (_e623 / (1f + ((_e624 * _e625) * 0.11f)));
    let _e630 = kind;
    if (_e630 == 2f) {
        let _e632 = world_1;
        p_14 = _e632.xz;
        let _e634 = p_14;
        let _e636 = time_3;
        let _e638 = time_3;
        param_227 = ((_e634 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e636 * 0.55f), (_e638 * 0.87f)));
        let _e642 = noise2_u0028_vf2_u003b((&param_227));
        wave_1 = _e642;
        let _e644 = p_14[1u];
        let _e647 = p_14[0u];
        let _e650 = time_3;
        swell = sin((((_e644 * 5f) + (_e647 * 2.1f)) + (_e650 * 2.4f)));
        let _e654 = swell;
        let _e656 = wave_1;
        let _e660 = wave_1;
        let _e663 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e654) + (0.14f * (_e656 - 0.5f))), 1f, ((0.21f * (_e660 - 0.5f)) + (0.038f * _e663))));
        let _e668 = ray_1;
        let _e669 = wn;
        r_4 = reflect(_e668, _e669);
        let _e671 = wn;
        let _e672 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e671, -(_e672)), 0f, 1f)), 3f)));
        let _e680 = r_4;
        let _e682 = unnamed_1.sun;
        glint = pow(max(dot(_e680, _e682.xyz), 0f), 138f);
        let _e687 = rgb;
        let _e688 = wave_1;
        let _e693 = unnamed_1.fog;
        let _e696 = r_4[1u];
        let _e701 = fresnel;
        c_10 = mix((_e687 * (0.63f + (_e688 * 0.17f))), mix(_e693.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e696 * 1.9f), 0f, 1f))), vec3(_e701));
        let _e704 = c_10;
        let _e705 = shadow_2;
        let _e709 = glint;
        let _e711 = light_5;
        let _e716 = shadow_2;
        c_10 = ((_e704 * (0.55f + (0.45f * _e705))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e709 * 2.1f) + (0.22f * pow(_e711, 9f)))) * _e716));
    } else {
        let _e719 = kind;
        if (_e719 == 3f) {
            let _e721 = rgb;
            c_10 = ((_e721 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e724 = kind;
            if (_e724 == 5f) {
                let _e726 = rgb;
                let _e727 = shadow_2;
                let _e731 = heat;
                c_10 = ((_e726 * (0.76f + (0.24f * _e727))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e731) * 0.93f));
            } else {
                let _e735 = kind;
                if (_e735 == 6f) {
                    let _e737 = plane_13;
                    param_228 = (_e737 * vec2<f32>(3f, 29f));
                    let _e739 = noise2_u0028_vf2_u003b((&param_228));
                    let _e742 = local_23;
                    local_23 = (_e742 + (0.13f * (_e739 - 0.5f)));
                }
                let _e745 = n_16[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e745))));
                let _e751 = world_1[1u];
                let _e755 = ambient_2;
                ambient_2 = (_e755 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e751))));
                let _e757 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e757);
                let _e759 = kind;
                if (_e759 == 1f) {
                    let _e761 = light_5;
                    let _e764 = direct_2;
                    direct_2 = (_e764 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e761, 3.5f)));
                    let _e766 = ambient_2;
                    ambient_2 = (_e766 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e768 = ray_1;
                let _e770 = n_16;
                let _e774 = dist_1;
                let _e778 = ambient_2;
                ambient_2 = (_e778 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e768), _e770), 0f)) * (1f - smoothstep(1f, 8f, _e774))));
                let _e780 = rgb;
                let _e781 = ambient_2;
                let _e782 = shadow_2;
                let _e783 = direct_2;
                let _e787 = local_23;
                c_10 = ((_e780 * (_e781 + (_e783 * _e782))) * _e787);
                let _e789 = kind;
                let _e790 = (_e789 == 4f);
                phi_6597_ = _e790;
                if _e790 {
                    let _e792 = n_16[1u];
                    phi_6597_ = (_e792 > 0.8f);
                }
                let _e795 = phi_6597_;
                if _e795 {
                    let _e796 = world_1;
                    param_229 = (_e796.xz * 0.54f);
                    let _e799 = noise2_u0028_vf2_u003b((&param_229));
                    let _e800 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e799 + (_e800 * 0.16f)));
                    let _e804 = n_16;
                    let _e805 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e804, _e805)))), 3f);
                    let _e811 = wet_1;
                    let _e814 = c_10;
                    c_10 = (_e814 * (1f - (0.23f * _e811)));
                    let _e816 = wet_1;
                    let _e818 = sheen;
                    let _e820 = detail;
                    let _e824 = c_10;
                    c_10 = (_e824 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e816) * _e818) * (0.75f + (_e820 * 0.32f))));
                    let _e826 = shadow_2;
                    let _e828 = n_16;
                    let _e829 = h_4;
                    let _e831 = mottling;
                    let _e837 = wet_1;
                    let _e841 = c_10;
                    c_10 = (_e841 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e826) * pow(max((dot(_e828, _e829) + (0.022f * _e831)), 0f), 74f)) * (0.1f + (0.64f * _e837))));
                }
                let _e843 = heat;
                let _e844 = rgb;
                let _e848 = c_10;
                c_10 = (_e848 + (((_e844 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e843) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e850 = shadow_2;
                let _e852 = ray_1;
                let _e853 = n_16;
                let _e860 = light_5;
                let _e862 = c_10;
                c_10 = (_e862 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e850) * pow(max((1f - abs(dot(_e852, _e853))), 0f), 3f)) * _e860));
            }
        }
    }
    let _e866 = unnamed_1.fog[3u];
    let _e868 = dist_1;
    let _e873 = world_1[1u];
    air_1 = (1f - exp(((-(_e866) * max(0f, (_e868 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e873 * 0.05f)), 0f, 1f))))));
    let _e882 = light_5;
    param_230 = _e882;
    let _e883 = hazeColor_u0028_f1_u003b((&param_230));
    airColor_1 = _e883;
    let _e884 = c_10;
    let _e885 = airColor_1;
    let _e886 = air_1;
    c_10 = mix(_e884, _e885, vec3(_e886));
    let _e889 = light_5;
    let _e892 = light_5;
    let _e897 = air_1;
    let _e900 = c_10;
    c_10 = (_e900 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e889, 38f)) + (0.29f * pow(_e892, 7f)))) * (_e897 + 0.055f)));
    let _e902 = c_10;
    param_231 = _e902;
    let _e903 = ndc_8;
    param_232 = _e903;
    let _e904 = grade_u0028_vf3_u003b_vf2_u003b((&param_231), (&param_232));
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
