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
    let _e375 = unnamed.hazeColors[1i];
    let _e377 = (*light);
    let _e380 = (*light);
    return (_e375.xyz * ((0.42f * pow(_e377, 38f)) + (0.29f * pow(_e380, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e376 = unnamed_1.sun;
    let _e379 = unnamed_1.sun;
    if (dot(_e376.xyz, _e379.xyz) > 0.00000000000000000001f) {
        let _e383 = (*light_1);
        local = (0.74f * (1f - pow(_e383, 4f)));
    } else {
        local = 0f;
    }
    let _e387 = local;
    away = _e387;
    let _e389 = unnamed_1.fog;
    let _e393 = unnamed.hazeColors[0i];
    let _e395 = away;
    return mix(_e389.xyz, _e393.xyz, vec3(_e395));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e374 = (*p);
    a = fract((_e374.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e378 = a;
    let _e379 = a;
    let _e384 = a;
    a = (_e384 + vec3(dot(_e378, (_e379.yzx + vec3(33.33f)))));
    let _e388 = a[0u];
    let _e390 = a[1u];
    let _e393 = a[2u];
    return fract(((_e388 + _e390) * _e393));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e379 = (*p_1);
    q = floor(_e379);
    let _e381 = (*p_1);
    f = fract(_e381);
    let _e383 = f;
    let _e384 = f;
    let _e386 = f;
    f = ((_e383 * _e384) * (vec2(3f) - (_e386 * 2f)));
    let _e391 = q;
    param = _e391;
    let _e392 = hash21_u0028_vf2_u003b((&param));
    let _e393 = q;
    param_1 = (_e393 + vec2<f32>(1f, 0f));
    let _e395 = hash21_u0028_vf2_u003b((&param_1));
    let _e397 = f[0u];
    let _e399 = q;
    param_2 = (_e399 + vec2<f32>(0f, 1f));
    let _e401 = hash21_u0028_vf2_u003b((&param_2));
    let _e402 = q;
    param_3 = (_e402 + vec2<f32>(1f, 1f));
    let _e404 = hash21_u0028_vf2_u003b((&param_3));
    let _e406 = f[0u];
    let _e409 = f[1u];
    return mix(mix(_e392, _e395, _e397), mix(_e401, _e404, _e406), _e409);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e373 = (*c);
    let _e379 = (*c);
    let _e382 = (*c);
    return select(pow(((_e373 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e379 / vec3(12.92f)), (_e382 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1324_: bool;
    var phi_1370_: bool;
    var phi_1502_: bool;
    var phi_1509_: bool;

    let _e405 = unnamed.cascadeSettings[2u];
    reach = _e405;
    let _e406 = reach;
    let _e408 = (NO_CONTACT_SHADOWS || (_e406 <= 0f));
    phi_1324_ = _e408;
    if !(_e408) {
        let _e410 = (*n);
        let _e411 = (*l);
        phi_1324_ = (dot(_e410, _e411) <= 0f);
    }
    let _e415 = phi_1324_;
    if _e415 {
        return 1f;
    }
    let _e416 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e416));
    let _e420 = unnamed.cameraViewProjection;
    let _e421 = (*p_2);
    origin = (_e420 * vec4<f32>(_e421.x, _e421.y, _e421.z, 1f));
    let _e428 = unnamed.cameraViewProjection;
    let _e429 = (*l);
    let _e430 = reach;
    let _e431 = (_e429 * _e430);
    delta = (_e428 * vec4<f32>(_e431.x, _e431.y, _e431.z, 0f));
    let _e437 = origin;
    let _e438 = delta;
    end = (_e437 + _e438);
    let _e441 = origin[3u];
    let _e442 = (_e441 <= 0f);
    phi_1370_ = _e442;
    if !(_e442) {
        let _e445 = end[3u];
        phi_1370_ = (_e445 <= 0f);
    }
    let _e448 = phi_1370_;
    if _e448 {
        return 1f;
    }
    let _e449 = origin;
    let _e452 = origin[3u];
    screen = (_e449.xy / vec2(_e452));
    let _e455 = end;
    let _e458 = end[3u];
    let _e461 = screen;
    let _e463 = size;
    pixels = length((((_e455.xy / vec2(_e458)) - _e461) * (_e463 * 0.5f)));
    let _e467 = pixels;
    if (_e467 <= 1f) {
        return 1f;
    }
    let _e469 = pixels;
    weight = smoothstep(1f, 4f, _e469);
    let _e471 = (*dpdx_);
    let _e472 = (*dpdy_);
    plane = cross(_e471, _e472);
    let _e474 = plane;
    let _e475 = plane;
    area = dot(_e474, _e475);
    let _e477 = area;
    if (_e477 > 0.00000000000000000001f) {
        let _e479 = plane;
        let _e480 = area;
        local_1 = (_e479 * inverseSqrt(_e480));
    } else {
        let _e483 = (*n);
        local_1 = _e483;
    }
    let _e484 = local_1;
    plane = _e484;
    let _e485 = plane;
    let _e486 = (*l);
    if (dot(_e485, _e486) < 0f) {
        let _e489 = plane;
        plane = -(_e489);
    }
    let _e491 = reach;
    let _e493 = (*dpdx_);
    let _e495 = (*dpdy_);
    clearance = max((0.01f * _e491), (0.1f * min(length(_e493), length(_e495))));
    let _e500 = origin;
    let _e502 = unnamed.cameraViewProjection;
    let _e503 = plane;
    let _e504 = reach;
    let _e506 = (_e503 * (0.02f * _e504));
    start = (_e500 + (_e502 * vec4<f32>(_e506.x, _e506.y, _e506.z, 0f)));
    k = 1i;
    loop {
        let _e513 = k;
        if (_e513 <= 8i) {
            let _e515 = k;
            t = (f32(_e515) / 8f);
            let _e518 = start;
            let _e519 = delta;
            let _e520 = t;
            clip = (_e518 + (_e519 * _e520));
            let _e524 = clip[3u];
            if (_e524 <= 0f) {
                break;
            }
            let _e526 = clip;
            let _e529 = clip[3u];
            ndc = (_e526.xyz / vec3(_e529));
            let _e532 = ndc;
            let _e536 = any((abs(_e532.xy) > vec2<f32>(1f, 1f)));
            phi_1502_ = _e536;
            if !(_e536) {
                let _e539 = ndc[2u];
                phi_1502_ = (_e539 < 0f);
            }
            let _e542 = phi_1502_;
            phi_1509_ = _e542;
            if !(_e542) {
                let _e545 = ndc[2u];
                phi_1509_ = (_e545 > 1f);
            }
            let _e548 = phi_1509_;
            if _e548 {
                break;
            }
            let _e549 = ndc;
            let _e554 = size;
            let _e556 = size;
            let _e563 = size;
            uv = ((floor(clamp((((_e549.xy * 0.5f) + vec2(0.5f)) * _e554), vec2<f32>(0f, 0f), (_e556 - vec2(1f)))) + vec2(0.5f)) / _e563);
            let _e565 = uv;
            center = ((_e565 * 2f) - vec2(1f));
            let _e570 = uv[1u];
            uv[1u] = (1f - _e570);
            let _e573 = uv;
            let _e574 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e573, 0f);
            d = _e574.x;
            let _e576 = d;
            let _e578 = ndc[2u];
            if (_e576 >= _e578) {
                continue;
            }
            let _e580 = uv;
            let _e581 = size;
            let _e583 = gl_FragCoord_1;
            offset = ((_e580 * _e581) - _e583.xy);
            let _e587 = gl_FragCoord_1[2u];
            let _e588 = (*depthSlope);
            let _e589 = offset;
            expected = (_e587 + dot(_e588, _e589));
            let _e592 = d;
            let _e593 = expected;
            let _e597 = offset[0u];
            let _e601 = offset[1u];
            if (abs((_e592 - _e593)) <= (0.0000004f * ((1f + abs(_e597)) + abs(_e601)))) {
                continue;
            }
            let _e607 = unnamed.cameraInverse;
            let _e608 = center;
            let _e609 = d;
            hit = (_e607 * vec4<f32>(_e608.x, _e608.y, _e609, 1f));
            let _e615 = hit[3u];
            let _e616 = hit;
            let _e619 = (_e616.xyz / vec3(_e615));
            hit[0u] = _e619.x;
            hit[1u] = _e619.y;
            hit[2u] = _e619.z;
            let _e626 = hit;
            let _e628 = (*p_2);
            let _e630 = plane;
            let _e632 = clearance;
            if (dot((_e626.xyz - _e628), _e630) <= _e632) {
                continue;
            }
            let _e634 = (*p_2);
            let _e635 = plane;
            let _e637 = (*l);
            let _e638 = t;
            let _e641 = reach;
            q_1 = (_e634 + (((_e635 * 0.02f) + (_e637 * _e638)) * _e641));
            let _e645 = unnamed_1.camera;
            let _e647 = q_1;
            let _e650 = unnamed_1.camera;
            let _e652 = hit;
            gap = (distance(_e645.xyz, _e647) - distance(_e650.xyz, _e652.xyz));
            let _e656 = gap;
            let _e657 = reach;
            let _e660 = gap;
            let _e661 = reach;
            if ((_e656 > (0.01f * _e657)) && (_e660 < _e661)) {
                let _e664 = k;
                let _e668 = weight;
                return mix(1f, (f32((_e664 - 1i)) / 8f), _e668);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e670 = k;
            k = (_e670 + 1i);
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

    let _e432 = (*i);
    let _e435 = unnamed.cascadeTexels[_e432];
    texel = _e435;
    let _e438 = unnamed.cascadeView[3u];
    count = _e438;
    let _e439 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e439).y);
    let _e445 = unnamed.cascadeSettings[1u];
    let _e446 = texel;
    let _e447 = size_1;
    let _e450 = size_1;
    radius = max((_e445 / (_e446 * _e447)), (1.5f / _e450));
    let _e453 = (*i);
    let _e456 = unnamed.cascadeMatrices[_e453];
    m = _e456;
    let _e457 = m;
    let _e458 = (*p_3);
    let _e459 = (*n_1);
    let _e460 = texel;
    let _e463 = (_e458 + (_e459 * (1.4f * _e460)));
    c_1 = (_e457 * vec4<f32>(_e463.x, _e463.y, _e463.z, 1f));
    let _e469 = m;
    let _e470 = (*dpdx_1);
    ex = (_e469 * vec4<f32>(_e470.x, _e470.y, _e470.z, 0f)).xyz;
    let _e477 = m;
    let _e478 = (*dpdy_1);
    ey = (_e477 * vec4<f32>(_e478.x, _e478.y, _e478.z, 0f)).xyz;
    let _e485 = ex;
    ux = (_e485.xy * 0.5f);
    let _e488 = ey;
    uy = (_e488.xy * 0.5f);
    let _e491 = c_1;
    uv_1 = ((_e491.xy * 0.5f) + vec2(0.5f));
    let _e497 = uv_1[1u];
    uv_1[1u] = (1f - _e497);
    let _e501 = ux[1u];
    ux[1u] = -(_e501);
    let _e505 = uy[1u];
    uy[1u] = -(_e505);
    let _e509 = ux[0u];
    let _e511 = uy[1u];
    let _e514 = ux[1u];
    let _e516 = uy[0u];
    det = ((_e509 * _e511) - (_e514 * _e516));
    let _e519 = det;
    if (abs(_e519) > 0.00000000000001f) {
        let _e523 = ex[2u];
        let _e525 = uy[1u];
        let _e528 = ey[2u];
        let _e530 = ux[1u];
        let _e534 = ey[2u];
        let _e536 = ux[0u];
        let _e539 = ex[2u];
        let _e541 = uy[0u];
        let _e545 = det;
        local_2 = (vec2<f32>(((_e523 * _e525) - (_e528 * _e530)), ((_e534 * _e536) - (_e539 * _e541))) / vec2(_e545));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e548 = local_2;
    slope = _e548;
    let _e549 = radius;
    let _e551 = texel;
    let _e553 = size_1;
    let _e555 = (*i);
    let _e558 = unnamed.cascadeDepths[_e555];
    limit = ((((4f * _e549) * _e551) * _e553) / _e558);
    let _e561 = c_1[2u];
    let _e562 = texel;
    let _e564 = (*i);
    let _e567 = unnamed.cascadeDepths[_e564];
    let _e570 = slope;
    let _e572 = size_1;
    let _e574 = limit;
    z = ((_e561 - ((0.6f * _e562) / _e567)) - min((length(_e570) / _e572), _e574));
    let _e577 = size_1;
    lo = vec2((0.5f / _e577));
    let _e580 = lo;
    hi = (vec2<f32>(1f, 1f) - _e580);
    v = 0f;
    let _e582 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e582);
    let _e584 = uv_1;
    let _e585 = offset_1;
    let _e587 = lo;
    let _e588 = hi;
    q_2 = clamp((_e584 + _e585), _e587, _e588);
    let _e590 = z;
    let _e591 = slope;
    let _e592 = offset_1;
    let _e594 = limit;
    let _e596 = limit;
    plane_1 = (_e590 + clamp(dot(_e591, _e592), -(_e594), _e596));
    let _e599 = plane_1;
    let _e600 = (*i);
    let _e603 = q_2[0u];
    let _e605 = count;
    let _e608 = q_2[1u];
    let _e610 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e600) + _e603) / _e605), _e608), 0f);
    let _e613 = v;
    v = (_e613 + step(_e599, _e610.x));
    let _e615 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e615);
    let _e617 = uv_1;
    let _e618 = offset_2;
    let _e620 = lo;
    let _e621 = hi;
    q_3 = clamp((_e617 + _e618), _e620, _e621);
    let _e623 = z;
    let _e624 = slope;
    let _e625 = offset_2;
    let _e627 = limit;
    let _e629 = limit;
    plane_2 = (_e623 + clamp(dot(_e624, _e625), -(_e627), _e629));
    let _e632 = plane_2;
    let _e633 = (*i);
    let _e636 = q_3[0u];
    let _e638 = count;
    let _e641 = q_3[1u];
    let _e643 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e633) + _e636) / _e638), _e641), 0f);
    let _e646 = v;
    v = (_e646 + step(_e632, _e643.x));
    let _e648 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e648);
    let _e650 = uv_1;
    let _e651 = offset_3;
    let _e653 = lo;
    let _e654 = hi;
    q_4 = clamp((_e650 + _e651), _e653, _e654);
    let _e656 = z;
    let _e657 = slope;
    let _e658 = offset_3;
    let _e660 = limit;
    let _e662 = limit;
    plane_3 = (_e656 + clamp(dot(_e657, _e658), -(_e660), _e662));
    let _e665 = plane_3;
    let _e666 = (*i);
    let _e669 = q_4[0u];
    let _e671 = count;
    let _e674 = q_4[1u];
    let _e676 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e666) + _e669) / _e671), _e674), 0f);
    let _e679 = v;
    v = (_e679 + step(_e665, _e676.x));
    let _e681 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e681);
    let _e683 = uv_1;
    let _e684 = offset_4;
    let _e686 = lo;
    let _e687 = hi;
    q_5 = clamp((_e683 + _e684), _e686, _e687);
    let _e689 = z;
    let _e690 = slope;
    let _e691 = offset_4;
    let _e693 = limit;
    let _e695 = limit;
    plane_4 = (_e689 + clamp(dot(_e690, _e691), -(_e693), _e695));
    let _e698 = plane_4;
    let _e699 = (*i);
    let _e702 = q_5[0u];
    let _e704 = count;
    let _e707 = q_5[1u];
    let _e709 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e699) + _e702) / _e704), _e707), 0f);
    let _e712 = v;
    v = (_e712 + step(_e698, _e709.x));
    let _e714 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e714);
    let _e716 = uv_1;
    let _e717 = offset_5;
    let _e719 = lo;
    let _e720 = hi;
    q_6 = clamp((_e716 + _e717), _e719, _e720);
    let _e722 = z;
    let _e723 = slope;
    let _e724 = offset_5;
    let _e726 = limit;
    let _e728 = limit;
    plane_5 = (_e722 + clamp(dot(_e723, _e724), -(_e726), _e728));
    let _e731 = plane_5;
    let _e732 = (*i);
    let _e735 = q_6[0u];
    let _e737 = count;
    let _e740 = q_6[1u];
    let _e742 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e732) + _e735) / _e737), _e740), 0f);
    let _e745 = v;
    v = (_e745 + step(_e731, _e742.x));
    let _e747 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e747);
    let _e749 = uv_1;
    let _e750 = offset_6;
    let _e752 = lo;
    let _e753 = hi;
    q_7 = clamp((_e749 + _e750), _e752, _e753);
    let _e755 = z;
    let _e756 = slope;
    let _e757 = offset_6;
    let _e759 = limit;
    let _e761 = limit;
    plane_6 = (_e755 + clamp(dot(_e756, _e757), -(_e759), _e761));
    let _e764 = plane_6;
    let _e765 = (*i);
    let _e768 = q_7[0u];
    let _e770 = count;
    let _e773 = q_7[1u];
    let _e775 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e765) + _e768) / _e770), _e773), 0f);
    let _e778 = v;
    v = (_e778 + step(_e764, _e775.x));
    let _e780 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e780);
    let _e782 = uv_1;
    let _e783 = offset_7;
    let _e785 = lo;
    let _e786 = hi;
    q_8 = clamp((_e782 + _e783), _e785, _e786);
    let _e788 = z;
    let _e789 = slope;
    let _e790 = offset_7;
    let _e792 = limit;
    let _e794 = limit;
    plane_7 = (_e788 + clamp(dot(_e789, _e790), -(_e792), _e794));
    let _e797 = plane_7;
    let _e798 = (*i);
    let _e801 = q_8[0u];
    let _e803 = count;
    let _e806 = q_8[1u];
    let _e808 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e798) + _e801) / _e803), _e806), 0f);
    let _e811 = v;
    v = (_e811 + step(_e797, _e808.x));
    let _e813 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e813);
    let _e815 = uv_1;
    let _e816 = offset_8;
    let _e818 = lo;
    let _e819 = hi;
    q_9 = clamp((_e815 + _e816), _e818, _e819);
    let _e821 = z;
    let _e822 = slope;
    let _e823 = offset_8;
    let _e825 = limit;
    let _e827 = limit;
    plane_8 = (_e821 + clamp(dot(_e822, _e823), -(_e825), _e827));
    let _e830 = plane_8;
    let _e831 = (*i);
    let _e834 = q_9[0u];
    let _e836 = count;
    let _e839 = q_9[1u];
    let _e841 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e831) + _e834) / _e836), _e839), 0f);
    let _e844 = v;
    v = (_e844 + step(_e830, _e841.x));
    let _e846 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e846);
    let _e848 = uv_1;
    let _e849 = offset_9;
    let _e851 = lo;
    let _e852 = hi;
    q_10 = clamp((_e848 + _e849), _e851, _e852);
    let _e854 = z;
    let _e855 = slope;
    let _e856 = offset_9;
    let _e858 = limit;
    let _e860 = limit;
    plane_9 = (_e854 + clamp(dot(_e855, _e856), -(_e858), _e860));
    let _e863 = plane_9;
    let _e864 = (*i);
    let _e867 = q_10[0u];
    let _e869 = count;
    let _e872 = q_10[1u];
    let _e874 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e864) + _e867) / _e869), _e872), 0f);
    let _e877 = v;
    v = (_e877 + step(_e863, _e874.x));
    let _e879 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e879);
    let _e881 = uv_1;
    let _e882 = offset_10;
    let _e884 = lo;
    let _e885 = hi;
    q_11 = clamp((_e881 + _e882), _e884, _e885);
    let _e887 = z;
    let _e888 = slope;
    let _e889 = offset_10;
    let _e891 = limit;
    let _e893 = limit;
    plane_10 = (_e887 + clamp(dot(_e888, _e889), -(_e891), _e893));
    let _e896 = plane_10;
    let _e897 = (*i);
    let _e900 = q_11[0u];
    let _e902 = count;
    let _e905 = q_11[1u];
    let _e907 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e897) + _e900) / _e902), _e905), 0f);
    let _e910 = v;
    v = (_e910 + step(_e896, _e907.x));
    let _e912 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e912);
    let _e914 = uv_1;
    let _e915 = offset_11;
    let _e917 = lo;
    let _e918 = hi;
    q_12 = clamp((_e914 + _e915), _e917, _e918);
    let _e920 = z;
    let _e921 = slope;
    let _e922 = offset_11;
    let _e924 = limit;
    let _e926 = limit;
    plane_11 = (_e920 + clamp(dot(_e921, _e922), -(_e924), _e926));
    let _e929 = plane_11;
    let _e930 = (*i);
    let _e933 = q_12[0u];
    let _e935 = count;
    let _e938 = q_12[1u];
    let _e940 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e930) + _e933) / _e935), _e938), 0f);
    let _e943 = v;
    v = (_e943 + step(_e929, _e940.x));
    let _e945 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e945);
    let _e947 = uv_1;
    let _e948 = offset_12;
    let _e950 = lo;
    let _e951 = hi;
    q_13 = clamp((_e947 + _e948), _e950, _e951);
    let _e953 = z;
    let _e954 = slope;
    let _e955 = offset_12;
    let _e957 = limit;
    let _e959 = limit;
    plane_12 = (_e953 + clamp(dot(_e954, _e955), -(_e957), _e959));
    let _e962 = plane_12;
    let _e963 = (*i);
    let _e966 = q_13[0u];
    let _e968 = count;
    let _e971 = q_13[1u];
    let _e973 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e963) + _e966) / _e968), _e971), 0f);
    let _e976 = v;
    v = (_e976 + step(_e962, _e973.x));
    let _e978 = v;
    return (_e978 / 12f);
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

    let _e396 = (*p_4);
    let _e398 = unnamed_1.camera;
    let _e402 = unnamed.cascadeView;
    depth = dot((_e396 - _e398.xyz), _e402.xyz);
    let _e407 = unnamed.cascadeView[3u];
    count_1 = i32(_e407);
    let _e411 = unnamed.cascadeSettings[3u];
    previous = _e411;
    i_1 = 0i;
    loop {
        let _e412 = i_1;
        if (_e412 < 4i) {
            let _e414 = i_1;
            let _e415 = count_1;
            if (_e414 >= _e415) {
                break;
            }
            let _e417 = i_1;
            let _e420 = unnamed.cascadeSplits[_e417];
            split = _e420;
            let _e421 = depth;
            let _e422 = split;
            if (_e421 <= _e422) {
                let _e424 = i_1;
                param_4 = _e424;
                let _e425 = (*p_4);
                param_5 = _e425;
                let _e426 = (*n_2);
                param_6 = _e426;
                let _e427 = (*dpdx_2);
                param_7 = _e427;
                let _e428 = (*dpdy_2);
                param_8 = _e428;
                let _e429 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e429;
                let _e430 = split;
                let _e431 = previous;
                let _e435 = unnamed.cascadeSettings[0u];
                band = ((_e430 - _e431) * _e435);
                let _e437 = band;
                if (_e437 > 0f) {
                    let _e439 = split;
                    let _e440 = band;
                    let _e442 = split;
                    let _e443 = depth;
                    local_3 = smoothstep((_e439 - _e440), _e442, _e443);
                } else {
                    local_3 = 0f;
                }
                let _e445 = local_3;
                f_1 = _e445;
                let _e446 = f_1;
                if (_e446 > 0f) {
                    let _e448 = v_1;
                    let _e449 = i_1;
                    let _e451 = count_1;
                    if ((_e449 + 1i) < _e451) {
                        let _e453 = i_1;
                        param_9 = (_e453 + 1i);
                        let _e455 = (*p_4);
                        param_10 = _e455;
                        let _e456 = (*n_2);
                        param_11 = _e456;
                        let _e457 = (*dpdx_2);
                        param_12 = _e457;
                        let _e458 = (*dpdy_2);
                        param_13 = _e458;
                        let _e459 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e459;
                    } else {
                        local_4 = 1f;
                    }
                    let _e460 = local_4;
                    let _e461 = f_1;
                    v_1 = mix(_e448, _e460, _e461);
                }
                let _e463 = v_1;
                return _e463;
            }
            let _e464 = split;
            previous = _e464;
            continue;
        } else {
            break;
        }
        continuing {
            let _e465 = i_1;
            i_1 = (_e465 + 1i);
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
    var phi_372_: bool;
    var phi_379_: bool;

    let _e380 = (*p_5);
    let _e382 = (*p_5);
    edge = min(_e380.xy, (vec2(1f) - _e382.xy));
    let _e388 = edge[0u];
    let _e390 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e388, _e390));
    let _e393 = fade;
    let _e394 = (_e393 == 0f);
    phi_372_ = _e394;
    if !(_e394) {
        let _e397 = (*p_5)[2u];
        phi_372_ = (_e397 < 0f);
    }
    let _e400 = phi_372_;
    phi_379_ = _e400;
    if !(_e400) {
        let _e403 = (*p_5)[2u];
        phi_379_ = (_e403 > 1f);
    }
    let _e406 = phi_379_;
    if _e406 {
        return 1f;
    }
    let _e407 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e407)));
    let _e413 = (*p_5)[2u];
    z_1 = (_e413 - 0.00024f);
    let _e415 = z_1;
    let _e416 = (*p_5);
    let _e418 = textureSample(shadowMapTexture, shadowMapSampler, _e416.xy);
    v_2 = step(_e415, _e418.x);
    let _e421 = d_1;
    a_1 = (_e421 * vec2<f32>(0.53f, 1.23f));
    let _e423 = d_1;
    b = (_e423 * vec2<f32>(1.23f, -0.53f));
    let _e425 = z_1;
    let _e426 = (*p_5);
    let _e428 = a_1;
    let _e430 = textureSample(shadowMapTexture, shadowMapSampler, (_e426.xy + _e428));
    let _e433 = z_1;
    let _e434 = (*p_5);
    let _e436 = a_1;
    let _e438 = textureSample(shadowMapTexture, shadowMapSampler, (_e434.xy - _e436));
    let _e442 = v_2;
    v_2 = (_e442 + (step(_e425, _e430.x) + step(_e433, _e438.x)));
    let _e444 = z_1;
    let _e445 = (*p_5);
    let _e447 = b;
    let _e449 = textureSample(shadowMapTexture, shadowMapSampler, (_e445.xy + _e447));
    let _e452 = z_1;
    let _e453 = (*p_5);
    let _e455 = b;
    let _e457 = textureSample(shadowMapTexture, shadowMapSampler, (_e453.xy - _e455));
    let _e461 = v_2;
    v_2 = (_e461 + (step(_e444, _e449.x) + step(_e452, _e457.x)));
    let _e463 = v_2;
    let _e465 = fade;
    return mix(1f, (_e463 * 0.2f), _e465);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e381 = (*xz);
    let _e382 = (*motion);
    let _e384 = (*time);
    let _e388 = (*motion)[2u];
    p_6 = ((_e381 - (_e382.xy * _e384)) / vec2(_e388));
    let _e391 = p_6;
    param_14 = _e391;
    let _e392 = noise2_u0028_vf2_u003b((&param_14));
    let _e394 = p_6;
    param_15 = ((_e394 * 2.03f) + vec2(7.1f));
    let _e398 = noise2_u0028_vf2_u003b((&param_15));
    let _e401 = p_6;
    param_16 = ((_e401 * 4.11f) + vec2(2.3f));
    let _e405 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e392) + (0.3f * _e398)) + (0.2f * _e405));
    let _e409 = (*layer)[2u];
    let _e413 = (*layer)[2u];
    let _e416 = n_3;
    return smoothstep(((1f - _e409) - 0.12f), ((1f - _e413) + 0.12f), _e416);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1812_: bool;
    var phi_1819_: bool;
    var phi_1826_: bool;

    phi_1812_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e385 = (*layer_1)[1u];
        phi_1812_ = (_e385 <= 0f);
    }
    let _e388 = phi_1812_;
    phi_1819_ = _e388;
    if !(_e388) {
        let _e391 = (*motion_1)[3u];
        phi_1819_ = (_e391 <= 0f);
    }
    let _e394 = phi_1819_;
    phi_1826_ = _e394;
    if !(_e394) {
        let _e397 = (*l_1)[1u];
        phi_1826_ = (_e397 <= 0.01f);
    }
    let _e400 = phi_1826_;
    if _e400 {
        return 1f;
    }
    let _e402 = (*layer_1)[0u];
    let _e404 = (*layer_1)[1u];
    let _e408 = (*p_7)[1u];
    let _e411 = (*l_1)[1u];
    t_1 = (((_e402 + (0.5f * _e404)) - _e408) / _e411);
    let _e413 = t_1;
    if (_e413 <= 0f) {
        return 1f;
    }
    let _e415 = (*p_7);
    let _e417 = (*l_1);
    let _e419 = t_1;
    param_17 = (_e415.xz + (_e417.xz * _e419));
    let _e422 = (*time_1);
    param_18 = _e422;
    let _e423 = (*layer_1);
    param_19 = _e423;
    let _e424 = (*motion_1);
    param_20 = _e424;
    let _e425 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e427 = (*layer_1)[3u];
    let _e430 = (*layer_1)[1u];
    let _e434 = (*l_1)[1u];
    depth_1 = ((((_e425 * _e427) * _e430) * 0.6f) / _e434);
    let _e436 = depth_1;
    let _e440 = (*motion_1)[3u];
    return mix(1f, exp(-(_e436)), _e440);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e376 = (*v_3);
    let _e377 = (*v_3);
    length2_ = dot(_e376, _e377);
    let _e379 = length2_;
    if (_e379 > 0.00000000000000000001f) {
        let _e381 = (*v_3);
        let _e382 = length2_;
        local_5 = (_e381 * inverseSqrt(_e382));
    } else {
        let _e385 = (*fallback);
        local_5 = _e385;
    }
    let _e386 = local_5;
    return _e386;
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
    var phi_1932_: bool;

    let _e400 = unnamed_1.sun;
    param_21 = _e400.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e402 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e402;
    let _e403 = world_1;
    param_23 = _e403;
    let _e404 = l_2;
    param_24 = _e404;
    let _e407 = unnamed_1.camera[3u];
    param_25 = _e407;
    let _e409 = unnamed.cloudLayer;
    param_26 = _e409;
    let _e411 = unnamed.cloudMotion;
    param_27 = _e411;
    let _e412 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e412;
    phi_1932_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e416 = unnamed.cascadeView[3u];
        phi_1932_ = (_e416 < 0.5f);
    }
    let _e419 = phi_1932_;
    if _e419 {
        let _e421 = unnamed_1.drawLightProjection;
        let _e422 = world_1;
        let _e423 = surfaceNormal_1;
        let _e425 = (_e422 + (_e423 * 0.022f));
        shadowCoord = (_e421 * vec4<f32>(_e425.x, _e425.y, _e425.z, 1f)).xyz;
        let _e432 = shadowCoord;
        let _e436 = ((_e432.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e436.x;
        shadowCoord[1u] = _e436.y;
        let _e441 = shadowCoord;
        param_28 = _e441;
        let _e442 = visibility_u0028_vf3_u003b((&param_28));
        let _e443 = clouds;
        return (_e442 * _e443);
    }
    let _e445 = (*n_4);
    let _e446 = l_2;
    if (dot(_e445, _e446) < 0f) {
        let _e449 = (*n_4);
        local_6 = -(_e449);
    } else {
        let _e451 = (*n_4);
        local_6 = _e451;
    }
    let _e452 = local_6;
    b_1 = _e452;
    let _e453 = world_1;
    param_29 = _e453;
    let _e454 = b_1;
    param_30 = _e454;
    let _e455 = (*dpdx_3);
    param_31 = _e455;
    let _e456 = (*dpdy_3);
    param_32 = _e456;
    let _e457 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32));
    let _e458 = world_1;
    param_33 = _e458;
    let _e459 = b_1;
    param_34 = _e459;
    let _e460 = l_2;
    param_35 = _e460;
    let _e461 = (*dpdx_3);
    param_36 = _e461;
    let _e462 = (*dpdy_3);
    param_37 = _e462;
    let _e463 = (*depthSlope_1);
    param_38 = _e463;
    let _e464 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_33), (&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
    let _e466 = clouds;
    return ((_e457 * _e464) * _e466);
}

fn debugDraw_u0028_() -> i32 {
    let _e373 = surfaceMode[2u];
    return i32(_e373);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e373 = (*c_2);
    (*c_2) = clamp(_e373, vec3(0f), vec3(1f));
    let _e377 = (*c_2);
    let _e382 = (*c_2);
    let _e384 = (*c_2);
    return select(((pow(_e377, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e382 * 12.92f), (_e384 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_39: vec3<f32>;
    var id: u32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e386 = (*view);
    if (_e386 == 1i) {
        let _e388 = (*base);
        param_39 = _e388;
        let _e389 = linearToSrgb_u0028_vf3_u003b((&param_39));
        c_3 = _e389;
    } else {
        let _e390 = (*view);
        if (_e390 == 2i) {
            let _e392 = (*n_5);
            c_3 = clamp(((_e392 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e399 = (*view);
            if (_e399 == 3i) {
                let _e401 = (*roughness);
                c_3 = vec3(_e401);
            } else {
                let _e403 = (*view);
                if (_e403 == 4i) {
                    let _e405 = world_1;
                    let _e407 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e405, _e407.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e416 = (*view);
                    if (_e416 == 5i) {
                        let _e418 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e418 + 1i)) * 10368889u) & 16777215u);
                        let _e423 = id;
                        let _e427 = id;
                        let _e432 = id;
                        c_3 = (vec3<f32>(f32((_e423 >> u32(16i))), f32(((_e427 >> u32(8i)) & 255u)), f32((_e432 & 255u))) / vec3(255f));
                    } else {
                        let _e438 = (*view);
                        if (_e438 == 6i) {
                            let _e440 = (*direct);
                            param_40 = _e440;
                            let _e441 = linearToSrgb_u0028_vf3_u003b((&param_40));
                            c_3 = _e441;
                        } else {
                            let _e442 = (*view);
                            if (_e442 == 7i) {
                                let _e444 = (*indirect);
                                param_41 = _e444;
                                let _e445 = linearToSrgb_u0028_vf3_u003b((&param_41));
                                c_3 = _e445;
                            } else {
                                let _e446 = (*view);
                                if (_e446 == 8i) {
                                    let _e448 = (*reflection);
                                    param_42 = _e448;
                                    let _e449 = linearToSrgb_u0028_vf3_u003b((&param_42));
                                    c_3 = _e449;
                                } else {
                                    let _e450 = (*view);
                                    if (_e450 == 9i) {
                                        let _e452 = (*shadow);
                                        c_3 = vec3(_e452);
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
    let _e454 = c_3;
    return vec4<f32>(_e454.x, _e454.y, _e454.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e377 = unnamed_1.sun[3u];
    let _e378 = (*c_4);
    (*c_4) = (_e378 * _e377);
    let _e380 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e380 - vec3(0.68f)));
    let _e384 = (*c_4);
    let _e386 = toe;
    let _e388 = toe;
    (*c_4) = (min(_e384, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e386 * 0.34f) / (_e388 + vec3(0.34f))));
    let _e393 = (*c_4);
    (*c_4) = (((_e393 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e399 = (*c_4);
    let _e402 = (*c_4);
    (*c_4) = mix(vec3(dot(_e399, vec3<f32>(0.24f, 0.67f, 0.09f))), _e402, vec3(1.11f));
    let _e406 = (*c_4)[2u];
    let _e410 = (*c_4);
    (*c_4) = (_e410 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e406))));
    let _e412 = (*c_4);
    let _e413 = (*ndc_1);
    let _e414 = (*ndc_1);
    return (_e412 * (1f - (0.105f * dot(_e413, _e414))));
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

    let _e385 = (*dir)[1u];
    up = max(_e385, 0f);
    let _e388 = unnamed_1.fog;
    let _e390 = up;
    c_5 = mix(_e388.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e390)));
    let _e394 = c_5;
    let _e395 = up;
    c_5 = mix(_e394, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e395)));
    let _e399 = (*light_2);
    halo = pow(_e399, 9f);
    let _e401 = halo;
    let _e403 = c_5;
    c_5 = (_e403 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e401));
    let _e405 = (*dir);
    let _e407 = up;
    let _e413 = unnamed_1.camera[3u];
    st = ((_e405.xz * (1.65f / (_e407 + 0.085f))) + vec2<f32>((_e413 * 0.009f), 0f));
    let _e417 = st;
    param_43 = _e417;
    let _e418 = noise2_u0028_vf2_u003b((&param_43));
    let _e420 = st;
    param_44 = (_e420 * 2.15f);
    let _e422 = noise2_u0028_vf2_u003b((&param_44));
    let _e425 = st;
    param_45 = (_e425 * 5.2f);
    let _e427 = noise2_u0028_vf2_u003b((&param_45));
    cloud = (((0.55f * _e418) + (0.29f * _e422)) + (0.16f * _e427));
    let _e430 = cloud;
    let _e432 = up;
    cover = (smoothstep(0.48f, 0.72f, _e430) * smoothstep(0.015f, 0.19f, _e432));
    let _e435 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e435)));
    let _e439 = c_5;
    let _e440 = cloudTint;
    let _e441 = halo;
    let _e444 = cover;
    c_5 = mix(_e439, (_e440 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e441)), vec3((_e444 * 0.85f)));
    let _e448 = (*light_2);
    let _e451 = (*light_2);
    let _e456 = c_5;
    c_5 = (_e456 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e448, 74f) * 0.55f) + (0.62f * pow(_e451, 580f)))));
    let _e458 = c_5;
    let _e459 = (*light_2);
    return (_e458 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e459)));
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

    let _e381 = screenPosition[3u];
    reach_1 = _e381;
    let _e382 = reach_1;
    if (_e382 <= 0f) {
        return 1f;
    }
    let _e384 = screenPosition;
    let _e387 = screenPosition[2u];
    ndc_2 = (_e384.xy / vec2(_e387));
    let _e390 = ndc_2;
    uv_2 = ((_e390 * 0.5f) + vec2(0.5f));
    let _e395 = uv_2[1u];
    uv_2[1u] = (1f - _e395);
    let _e398 = uv_2;
    let _e399 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e398, 0f);
    d_2 = _e399.x;
    let _e401 = d_2;
    if (_e401 >= 0.9999998f) {
        return 1f;
    }
    let _e404 = unnamed.cameraInverse;
    let _e405 = ndc_2;
    let _e406 = d_2;
    hit_1 = (_e404 * vec4<f32>(_e405.x, _e405.y, _e406, 1f));
    let _e412 = hit_1[3u];
    let _e413 = hit_1;
    let _e416 = (_e413.xyz / vec3(_e412));
    hit_1[0u] = _e416.x;
    hit_1[1u] = _e416.y;
    hit_1[2u] = _e416.z;
    let _e423 = hit_1;
    let _e425 = world_1;
    behind = (_e423.xyz - _e425);
    let _e427 = behind;
    let _e428 = world_1;
    let _e430 = unnamed_1.camera;
    if (dot(_e427, (_e428 - _e430.xyz)) > 0f) {
        let _e435 = behind;
        local_7 = length(_e435);
    } else {
        local_7 = 0f;
    }
    let _e437 = local_7;
    gap_1 = _e437;
    let _e438 = reach_1;
    let _e439 = gap_1;
    return smoothstep(0f, _e438, _e439);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e373 = surfaceMode[3u];
    return i32(_e373);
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

    let _e383 = unnamed_1.fog[3u];
    if (_e383 <= 0f) {
        let _e385 = (*c_6);
        return _e385;
    }
    let _e386 = world_1;
    let _e388 = unnamed_1.camera;
    path = (_e386 - _e388.xyz);
    let _e391 = path;
    dist = length(_e391);
    let _e393 = path;
    let _e394 = dist;
    let _e399 = unnamed_1.sun;
    light_3 = max(0f, dot((_e393 / vec3(max(_e394, 0.001f))), _e399.xyz));
    let _e405 = unnamed_1.fog[3u];
    let _e407 = dist;
    let _e412 = world_1[1u];
    air = (1f - exp(((-(_e405) * max(0f, (_e407 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e412 * 0.05f)), 0f, 1f))))));
    let _e421 = light_3;
    param_46 = _e421;
    let _e422 = hazeColor_u0028_f1_u003b((&param_46));
    let _e423 = light_3;
    param_47 = _e423;
    let _e424 = hazeGlow_u0028_f1_u003b((&param_47));
    airColor = (_e422 + _e424);
    let _e426 = (*c_6);
    let _e427 = airColor;
    param_48 = _e427;
    let _e428 = srgbToLinear_u0028_vf3_u003b((&param_48));
    let _e429 = air;
    return mix(_e426, _e428, vec3(_e429));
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

    let _e386 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e386);
    let _e390 = unnamed.weatherData[2i];
    let _e395 = unnamed.weatherData[3i][3u];
    slant = (_e390.xy / vec2(max(_e395, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e399 = i_2;
        if (_e399 < 8i) {
            let _e401 = i_2;
            let _e402 = count_2;
            if (_e401 >= _e402) {
                break;
            }
            let _e404 = i_2;
            let _e409 = unnamed.weatherData[(4i + (2i * _e404))];
            lo_1 = _e409.xyz;
            let _e411 = i_2;
            let _e416 = unnamed.weatherData[(5i + (2i * _e411))];
            hi_1 = _e416.xyz;
            let _e419 = lo_1[1u];
            let _e421 = (*p_8)[1u];
            h = (_e419 - _e421);
            let _e423 = h;
            if (_e423 < 0f) {
                continue;
            }
            let _e425 = (*p_8);
            let _e427 = slant;
            let _e428 = h;
            q_14 = (_e425.xz - (_e427 * _e428));
            let _e432 = q_14[0u];
            let _e434 = lo_1[0u];
            let _e437 = hi_1[0u];
            let _e439 = q_14[0u];
            let _e443 = q_14[1u];
            let _e445 = lo_1[2u];
            let _e448 = hi_1[2u];
            let _e450 = q_14[1u];
            inside = min(min((_e432 - _e434), (_e437 - _e439)), min((_e443 - _e445), (_e448 - _e450)));
            let _e454 = h;
            edge_1 = (0.08f + (0.03f * _e454));
            let _e457 = cover_1;
            let _e458 = edge_1;
            let _e460 = edge_1;
            let _e461 = inside;
            cover_1 = max(_e457, smoothstep(-(_e458), _e460, _e461));
            continue;
        } else {
            break;
        }
        continuing {
            let _e464 = i_2;
            i_2 = (_e464 + 1i);
        }
    }
    let _e466 = cover_1;
    return _e466;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_49: vec3<f32>;

    let _e382 = unnamed.weatherData[1i][2u];
    flash = _e382;
    let _e383 = flash;
    if (NO_WEATHER || (_e383 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e386 = world_1;
    param_49 = _e386;
    let _e387 = shelterCover_u0028_vf3_u003b((&param_49));
    open = (1f - (0.75f * _e387));
    let _e390 = flash;
    let _e391 = open;
    let _e395 = unnamed.weatherData[3i];
    let _e398 = (*base_1);
    let _e400 = (*metallic);
    let _e403 = (*ao);
    let _e406 = (*n_6)[1u];
    return (((((_e395.xyz * (_e390 * _e391)) * _e398) * (1f - _e400)) * _e403) * (0.35f + (0.65f * max(_e406, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e374 = (*uv_3);
    let _e375 = (*pitch);
    let _e380 = (*pitch);
    return ((vec2(1f) + (_e374 * (_e375 - 2f))) / vec2(_e380));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2733_: bool;

    let _e374 = (*ray);
    a_2 = abs(_e374);
    let _e377 = a_2[0u];
    let _e379 = a_2[1u];
    let _e380 = (_e377 >= _e379);
    phi_2733_ = _e380;
    if _e380 {
        let _e382 = a_2[0u];
        let _e384 = a_2[2u];
        phi_2733_ = (_e382 >= _e384);
    }
    let _e387 = phi_2733_;
    if _e387 {
        let _e389 = (*ray)[0u];
        return select(1i, 0i, (_e389 >= 0f));
    }
    let _e393 = a_2[1u];
    let _e395 = a_2[2u];
    if (_e393 >= _e395) {
        let _e398 = (*ray)[1u];
        return select(3i, 2i, (_e398 >= 0f));
    }
    let _e402 = (*ray)[2u];
    return select(5i, 4i, (_e402 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_50: vec3<f32>;
    var st_1: vec2<f32>;
    var local_8: f32;
    var local_9: f32;
    var local_10: f32;
    var param_51: vec2<f32>;
    var param_52: f32;

    let _e382 = (*d_3);
    param_50 = _e382;
    let _e383 = pointFace_u0028_vf3_u003b((&param_50));
    face = _e383;
    let _e384 = face;
    if (_e384 < 2i) {
        let _e386 = face;
        if (_e386 == 0i) {
            let _e389 = (*d_3)[2u];
            local_8 = -(_e389);
        } else {
            let _e392 = (*d_3)[2u];
            local_8 = _e392;
        }
        let _e393 = local_8;
        let _e395 = (*d_3)[1u];
        let _e399 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e393, -(_e395)) / vec2(abs(_e399)));
    } else {
        let _e403 = face;
        if (_e403 < 4i) {
            let _e406 = (*d_3)[0u];
            let _e407 = face;
            if (_e407 == 2i) {
                let _e410 = (*d_3)[2u];
                local_9 = _e410;
            } else {
                let _e412 = (*d_3)[2u];
                local_9 = -(_e412);
            }
            let _e414 = local_9;
            let _e417 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e406, _e414) / vec2(abs(_e417)));
        } else {
            let _e421 = face;
            if (_e421 == 4i) {
                let _e424 = (*d_3)[0u];
                local_10 = _e424;
            } else {
                let _e426 = (*d_3)[0u];
                local_10 = -(_e426);
            }
            let _e428 = local_10;
            let _e430 = (*d_3)[1u];
            let _e434 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e428, -(_e430)) / vec2(abs(_e434)));
        }
    }
    let _e438 = face;
    let _e441 = st_1;
    param_51 = ((_e441 * 0.5f) + vec2(0.5f));
    let _e445 = (*pitch_1);
    param_52 = _e445;
    let _e446 = innerTile_u0028_vf2_u003b_f1_u003b((&param_51), (&param_52));
    return (vec2<f32>(f32(_e438), 0f) + _e446);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_53: vec3<f32>;
    var param_54: f32;

    let _e381 = unnamed.localLights[0i][2u];
    c_7 = _e381;
    let _e385 = unnamed.localLights[0i][3u];
    s = _e385;
    let _e386 = c_7;
    let _e388 = (*direction)[0u];
    let _e390 = s;
    let _e392 = (*direction)[2u];
    let _e396 = (*direction)[1u];
    let _e397 = s;
    let _e399 = (*direction)[0u];
    let _e401 = c_7;
    let _e403 = (*direction)[2u];
    param_53 = vec3<f32>(((_e386 * _e388) - (_e390 * _e392)), _e396, ((_e397 * _e399) + (_e401 * _e403)));
    let _e407 = (*pitch_2);
    param_54 = _e407;
    let _e408 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_53), (&param_54));
    return _e408;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e375 = (*face_1);
    let _e376 = (*layer_2);
    let _e381 = (*grid);
    let _e383 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e375 + vec2<f32>(0f, (6f + (8f * _e376)))) / _e381), 0f);
    return _e383.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e379 = (*roughness_1);
    row = (_e379 * 5f);
    let _e381 = (*face_2);
    let _e382 = row;
    let _e384 = (*layer_3);
    lo_2 = (_e381 + vec2<f32>(0f, (floor(_e382) + (8f * _e384))));
    let _e389 = (*face_2);
    let _e390 = row;
    let _e392 = (*layer_3);
    hi_2 = (_e389 + vec2<f32>(0f, (ceil(_e390) + (8f * _e392))));
    let _e397 = lo_2;
    let _e398 = (*grid_1);
    let _e400 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e397 / _e398), 0f);
    let _e402 = hi_2;
    let _e403 = (*grid_1);
    let _e405 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e402 / _e403), 0f);
    let _e407 = row;
    return mix(_e400.xyz, _e405.xyz, vec3(fract(_e407)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e382 = (*i_3);
    let _e387 = unnamed.reflectionData[(4i + (2i * _e382))];
    center_1 = _e387.xyz;
    let _e389 = (*i_3);
    let _e394 = unnamed.reflectionData[(5i + (2i * _e389))];
    extents = _e394.xyz;
    let _e396 = center_1;
    let _e397 = extents;
    let _e399 = (*p_9);
    low = ((_e396 - _e397) - _e399);
    let _e401 = center_1;
    let _e402 = extents;
    let _e404 = (*p_9);
    high = ((_e401 + _e402) - _e404);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e406 = axis;
        if (_e406 < 3i) {
            let _e408 = axis;
            let _e410 = (*r)[_e408];
            if (abs(_e410) >= 0.000001f) {
                let _e413 = t_2;
                let _e414 = axis;
                let _e416 = low[_e414];
                let _e417 = axis;
                let _e419 = (*r)[_e417];
                let _e421 = axis;
                let _e423 = high[_e421];
                let _e424 = axis;
                let _e426 = (*r)[_e424];
                t_2 = min(_e413, max((_e416 / _e419), (_e423 / _e426)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = axis;
            axis = (_e430 + 1i);
        }
    }
    let _e432 = t_2;
    if (_e432 < 100000000000000000000000000000f) {
        let _e434 = (*p_9);
        let _e435 = (*r);
        let _e436 = t_2;
        let _e440 = center_1;
        local_11 = ((_e434 + (_e435 * max(_e436, 0f))) - _e440);
    } else {
        let _e442 = (*r);
        local_11 = _e442;
    }
    let _e443 = local_11;
    return _e443;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_12: f32;

    let _e379 = (*i_4);
    let _e384 = unnamed.reflectionData[(4i + (2i * _e379))];
    shape = _e384;
    let _e385 = (*i_4);
    let _e390 = unnamed.reflectionData[(5i + (2i * _e385))];
    size_2 = _e390;
    let _e391 = size_2;
    let _e393 = (*p_10);
    let _e394 = shape;
    inside_1 = (_e391.xyz - abs((_e393 - _e394.xyz)));
    let _e400 = inside_1[0u];
    let _e402 = inside_1[1u];
    let _e404 = inside_1[2u];
    margin = min(_e400, min(_e402, _e404));
    let _e407 = margin;
    if (_e407 <= 0f) {
        return 0f;
    }
    let _e410 = shape[3u];
    if (_e410 > 0f) {
        let _e412 = margin;
        let _e414 = shape[3u];
        local_12 = min((_e412 / _e414), 1f);
    } else {
        local_12 = 1f;
    }
    let _e417 = local_12;
    return _e417;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e376 = unnamed.bakedLight[0i];
    let _e379 = (*x);
    let _e380 = (*y);
    let _e383 = textureLoad(environmentMapTexture, (vec2<i32>(_e376.xy) + vec2<i32>(_e379, _e380)), 0i);
    return _e383;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_11: vec2<f32>;

    let _e375 = (*d_4);
    a_3 = abs(_e375);
    let _e377 = (*d_4);
    let _e380 = a_3[0u];
    let _e382 = a_3[1u];
    let _e385 = a_3[2u];
    p_11 = (_e377.xy / vec2(((_e380 + _e382) + _e385)));
    let _e390 = (*d_4)[2u];
    if (_e390 < 0f) {
        let _e392 = p_11;
        let _e398 = p_11[0u];
        let _e402 = p_11[1u];
        p_11 = ((vec2(1f) - abs(_e392.yx)) * vec2<f32>(select(-1f, 1f, (_e398 >= 0f)), select(-1f, 1f, (_e402 >= 0f))));
    }
    let _e407 = p_11;
    return ((_e407 * 0.5f) + vec2(0.5f));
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
    var light_4: vec3<f32>;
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
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_60: i32;
    var param_61: i32;
    var param_62: i32;
    var param_63: i32;
    var param_64: i32;
    var param_65: i32;
    var param_66: i32;
    var param_67: i32;

    let _e420 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e420.xyz);
    let _e424 = count_3[0u];
    if (_e424 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e428 = unnamed.bakedLight[2i];
    spacing = _e428.xyz;
    let _e430 = count_3;
    last = vec3<f32>((_e430 - vec3(1i)));
    let _e434 = world_1;
    let _e437 = unnamed.bakedLight[1i];
    let _e440 = spacing;
    cell = ((_e434 - _e437.xyz) / _e440);
    let _e442 = cell;
    let _e444 = cell;
    let _e445 = last;
    beyond = max(max(-(_e442), (_e444 - _e445)), vec3<f32>(0f, 0f, 0f));
    let _e450 = beyond[0u];
    let _e452 = beyond[1u];
    let _e454 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e450, max(_e452, _e454)))), 1f);
    let _e460 = inside_2;
    if (_e460 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e463 = spacing[0u];
    let _e465 = spacing[1u];
    let _e467 = spacing[2u];
    nearest = min(_e463, min(_e465, _e467));
    let _e470 = world_1;
    let _e471 = (*n_7);
    let _e473 = (*v_4);
    let _e477 = nearest;
    from_ = (_e470 + ((((_e471 * 0.6f) + (_e473 * 0.4f)) * 0.25f) * _e477));
    let _e480 = cell;
    let _e482 = last;
    low_1 = vec3<i32>(clamp(floor(_e480), vec3<f32>(0f, 0f, 0f), _e482));
    let _e485 = cell;
    let _e486 = low_1;
    part = clamp((_e485 - vec3<f32>(_e486)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e493 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e493) / 8i);
    let _e496 = (*n_7);
    across = vec4<f32>(1f, _e496.x, _e496.y, _e496.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e501 = i_5;
        if (_e501 < 8i) {
            let _e503 = i_5;
            let _e505 = i_5;
            let _e509 = i_5;
            corner = vec3<i32>((_e503 & 1i), ((_e505 >> u32(1i)) & 1i), (_e509 >> u32(2i)));
            let _e513 = part;
            let _e516 = part;
            let _e517 = corner;
            share = mix((vec3(1f) - _e513), _e516, vec3<f32>(_e517));
            let _e521 = share[0u];
            let _e523 = share[1u];
            let _e526 = share[2u];
            weight_1 = ((_e521 * _e523) * _e526);
            let _e528 = weight_1;
            if (_e528 < 0.0001f) {
                continue;
            }
            let _e530 = low_1;
            let _e531 = corner;
            let _e533 = count_3;
            at = min((_e530 + _e531), (_e533 - vec3(1i)));
            let _e538 = at[2u];
            let _e540 = count_3[1u];
            let _e543 = at[1u];
            let _e546 = count_3[0u];
            let _e549 = at[0u];
            index = ((((_e538 * _e540) + _e543) * _e546) + _e549);
            let _e551 = index;
            let _e552 = columns;
            x_1 = ((_e551 - (i32(floor((f32(_e551) / f32(_e552)))) * _e552)) * 8i);
            let _e564 = unnamed.bakedLight[1i][3u];
            let _e566 = index;
            let _e567 = columns;
            y_1 = (i32(_e564) + ((_e566 / _e567) * 9i));
            let _e573 = unnamed.bakedLight[1i];
            let _e575 = at;
            let _e577 = spacing;
            probe = (_e573.xyz + (vec3<f32>(_e575) * _e577));
            let _e580 = probe;
            let _e581 = world_1;
            param_55 = (_e580 - _e581);
            let _e583 = (*n_7);
            param_56 = _e583;
            let _e584 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
            let _e585 = (*n_7);
            facing = ((0.5f * dot(_e584, _e585)) + 0.5f);
            let _e589 = facing;
            let _e590 = facing;
            let _e593 = weight_1;
            weight_1 = (_e593 * ((_e589 * _e590) + 0.05f));
            let _e595 = from_;
            let _e596 = probe;
            away_1 = (_e595 - _e596);
            let _e598 = away_1;
            range = length(_e598);
            let _e600 = x_1;
            let _e602 = y_1;
            let _e608 = away_1;
            param_57 = _e608;
            let _e609 = (*n_7);
            param_58 = _e609;
            let _e610 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_57), (&param_58));
            param_59 = _e610;
            let _e611 = octahedral_u0028_vf3_u003b((&param_59));
            tile = ((vec2<f32>(f32(_e600), f32((_e602 + 1i))) + vec2(1f)) + (_e611 * 6f));
            let _e616 = unnamed.bakedLight[0i];
            let _e618 = tile;
            let _e620 = textureDimensions(environmentMapTexture, 0i);
            let _e624 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e616.xy + _e618) / vec2<f32>(vec2<i32>(_e620))), 0f);
            moments = _e624.xy;
            let _e626 = range;
            let _e628 = moments[0u];
            if (_e626 > _e628) {
                let _e631 = moments[1u];
                let _e633 = moments[0u];
                let _e635 = moments[0u];
                variance = abs((_e631 - (_e633 * _e635)));
                let _e639 = range;
                let _e641 = moments[0u];
                past = (_e639 - _e641);
                let _e643 = variance;
                let _e644 = variance;
                let _e645 = past;
                let _e646 = past;
                seen = (_e643 / max((_e644 + (_e645 * _e646)), 0.00000001f));
                let _e651 = seen;
                let _e652 = seen;
                let _e654 = seen;
                let _e657 = weight_1;
                weight_1 = (_e657 * max(((_e651 * _e652) * _e654), 0.0001f));
            }
            let _e659 = x_1;
            param_60 = (_e659 + 3i);
            let _e661 = y_1;
            param_61 = _e661;
            let _e662 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_60), (&param_61));
            if (_e662.x < 0.5f) {
                let _e665 = weight_1;
                weight_1 = (_e665 * 0.001f);
            }
            let _e667 = weight_1;
            let _e668 = x_1;
            param_62 = _e668;
            let _e669 = y_1;
            param_63 = _e669;
            let _e670 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_62), (&param_63));
            let _e671 = across;
            let _e673 = x_1;
            param_64 = (_e673 + 1i);
            let _e675 = y_1;
            param_65 = _e675;
            let _e676 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_64), (&param_65));
            let _e677 = across;
            let _e679 = x_1;
            param_66 = (_e679 + 2i);
            let _e681 = y_1;
            param_67 = _e681;
            let _e682 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_66), (&param_67));
            let _e683 = across;
            let _e688 = light_4;
            light_4 = (_e688 + (max(vec3<f32>(dot(_e670, _e671), dot(_e676, _e677), dot(_e682, _e683)), vec3<f32>(0f, 0f, 0f)) * _e667));
            let _e690 = weight_1;
            let _e691 = total;
            total = (_e691 + _e690);
            continue;
        } else {
            break;
        }
        continuing {
            let _e693 = i_5;
            i_5 = (_e693 + 1i);
        }
    }
    let _e695 = light_4;
    let _e696 = total;
    let _e699 = (_e695 / vec3(max(_e696, 0.000000000001f)));
    let _e700 = inside_2;
    return vec4<f32>(_e699.x, _e699.y, _e699.z, _e700);
}

fn lightmapLight_u0028_vf3_u003b(n_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_68: i32;
    var param_69: i32;
    var at_1: vec2<f32>;
    var size_3: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;

    let _e386 = lightmapCoord_1[2u];
    chart = i32((_e386 + 0.5f));
    let _e392 = unnamed.bakedLight[0i][2u];
    width = i32(_e392);
    let _e394 = chart;
    let _e395 = width;
    let _e406 = unnamed.bakedLight[2i][3u];
    let _e408 = chart;
    let _e409 = width;
    param_68 = (_e394 - (i32(floor((f32(_e394) / f32(_e395)))) * _e395));
    param_69 = (i32(_e406) + (_e408 / _e409));
    let _e412 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_68), (&param_69));
    place = _e412;
    let _e415 = unnamed.bakedLight[0i];
    let _e417 = place;
    let _e422 = lightmapCoord_1;
    let _e425 = place;
    at_1 = (((_e415.xy + _e417.xy) + vec2(0.5f)) + (clamp(_e422.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e425.zw - vec2(1f))));
    let _e431 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e431));
    let _e434 = at_1;
    let _e435 = size_3;
    let _e437 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e434 / _e435), 0f);
    light_5 = _e437.xyz;
    let _e439 = at_1;
    let _e443 = unnamed.bakedLight[0i][3u];
    let _e446 = size_3;
    let _e448 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e439 + vec2<f32>(0f, _e443)) / _e446), 0f);
    from_1 = _e448.xyz;
    let _e450 = from_1;
    let _e451 = surfaceNormal_1;
    param_70 = _e451;
    let _e452 = (*n_8);
    param_71 = _e452;
    let _e453 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_70), (&param_71));
    flatLight = (1f + max(dot(_e450, _e453), 0f));
    let _e457 = light_5;
    let _e458 = from_1;
    let _e459 = (*n_8);
    let _e462 = flatLight;
    return (_e457 * clamp(((1f + dot(_e458, _e459)) / _e462), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var phi_4971_: bool;

    phi_4971_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e382 = unnamed.bakedLight[0i][2u];
        phi_4971_ = (_e382 < 0.5f);
    }
    let _e385 = phi_4971_;
    if _e385 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e388 = unnamed.skyLight[1i];
    let _e389 = _e388.xyz;
    let _e395 = lightmapCoord_1[2u];
    if (_e395 > -0.5f) {
        let _e397 = (*n_9);
        param_72 = _e397;
        let _e398 = lightmapLight_u0028_vf3_u003b((&param_72));
        local_13 = vec4<f32>(_e398.x, _e398.y, _e398.z, 1f);
    } else {
        let _e403 = (*n_9);
        param_73 = _e403;
        let _e404 = (*v_5);
        param_74 = _e404;
        let _e405 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
        local_13 = _e405;
    }
    let _e406 = local_13;
    return (vec4<f32>(_e389.x, _e389.y, _e389.z, 1f) * _e406);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4452_: bool;

    phi_4452_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e376 = unnamed.reflectionData[3i][0u];
        phi_4452_ = (_e376 < 0.5f);
    }
    let _e379 = phi_4452_;
    if _e379 {
        return 1f;
    }
    let _e380 = gl_FragCoord_1;
    let _e383 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e380.xy), 0i);
    return _e383.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e374 = (*ndc_3);
    uv_4 = ((_e374.xy * 0.5f) + vec2(0.5f));
    let _e380 = uv_4[1u];
    uv_4[1u] = (1f - _e380);
    let _e383 = uv_4;
    return _e383;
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
    var param_75: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_76: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_77: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_78: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_79: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3856_: bool;
    var phi_3863_: bool;
    var phi_3871_: bool;
    var phi_3878_: bool;
    var phi_3983_: bool;
    var phi_4004_: bool;

    let _e427 = unnamed.reflectionData[0i];
    settings = _e427;
    let _e430 = unnamed.reflectionData[1i];
    history = _e430;
    phi_3856_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e435 = unnamed.reflectionData[3i][1u];
        phi_3856_ = (_e435 < 0.5f);
    }
    let _e438 = phi_3856_;
    phi_3863_ = _e438;
    if !(_e438) {
        let _e441 = history[2u];
        phi_3863_ = (_e441 < 0.5f);
    }
    let _e444 = phi_3863_;
    phi_3871_ = _e444;
    if !(_e444) {
        let _e446 = (*roughness_2);
        let _e448 = history[0u];
        phi_3871_ = (_e446 >= _e448);
    }
    let _e451 = phi_3871_;
    phi_3878_ = _e451;
    if !(_e451) {
        let _e454 = settings[0u];
        phi_3878_ = (_e454 <= 0f);
    }
    let _e457 = phi_3878_;
    if _e457 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e458 = (*v_6);
    let _e460 = (*n_10);
    r_1 = reflect(-(_e458), _e460);
    let _e463 = settings[1u];
    reach_2 = _e463;
    let _e465 = settings[3u];
    thickness = _e465;
    let _e467 = settings[2u];
    steps = i32(_e467);
    let _e470 = unnamed_1.camera;
    let _e472 = world_1;
    eyeDistance = distance(_e470.xyz, _e472);
    let _e474 = world_1;
    let _e475 = (*n_10);
    let _e476 = eyeDistance;
    start_1 = (_e474 + (_e475 * max(0.01f, (0.002f * _e476))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e481 = k_1;
        if (_e481 <= 64i) {
            let _e483 = k_1;
            let _e484 = steps;
            if (_e483 > _e484) {
                break;
            }
            let _e486 = k_1;
            let _e488 = steps;
            f_2 = (f32(_e486) / f32(_e488));
            let _e491 = reach_2;
            let _e492 = f_2;
            let _e494 = f_2;
            t_3 = ((_e491 * _e492) * _e494);
            let _e496 = start_1;
            let _e497 = r_1;
            let _e498 = t_3;
            q_15 = (_e496 + (_e497 * _e498));
            let _e503 = unnamed.reflectionMatrices[0i];
            let _e504 = q_15;
            clip_1 = (_e503 * vec4<f32>(_e504.x, _e504.y, _e504.z, 1f));
            let _e511 = clip_1[3u];
            if (_e511 <= 0f) {
                break;
            }
            let _e513 = clip_1;
            let _e516 = clip_1[3u];
            ndc_4 = (_e513.xyz / vec3(_e516));
            let _e519 = ndc_4;
            let _e523 = any((abs(_e519.xy) > vec2<f32>(1f, 1f)));
            phi_3983_ = _e523;
            if !(_e523) {
                let _e526 = ndc_4[2u];
                phi_3983_ = (_e526 > 1f);
            }
            let _e529 = phi_3983_;
            if _e529 {
                break;
            }
            let _e530 = ndc_4;
            param_75 = _e530;
            let _e531 = historyUV_u0028_vf3_u003b((&param_75));
            let _e532 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e531, 0f);
            d_5 = _e532.x;
            let _e534 = d_5;
            let _e535 = (_e534 < 0.9999998f);
            phi_4004_ = _e535;
            if _e535 {
                let _e536 = d_5;
                let _e538 = ndc_4[2u];
                phi_4004_ = (_e536 < _e538);
            }
            let _e541 = phi_4004_;
            if _e541 {
                let _e544 = unnamed.reflectionMatrices[1i];
                let _e545 = ndc_4;
                let _e546 = _e545.xy;
                let _e547 = d_5;
                h_1 = (_e544 * vec4<f32>(_e546.x, _e546.y, _e547, 1f));
                let _e553 = unnamed_1.camera;
                let _e555 = q_15;
                let _e558 = unnamed_1.camera;
                let _e560 = h_1;
                let _e563 = h_1[3u];
                gap_2 = (distance(_e553.xyz, _e555) - distance(_e558.xyz, (_e560.xyz / vec3(_e563))));
                let _e568 = gap_2;
                let _e569 = thickness;
                let _e570 = t_3;
                let _e571 = last_1;
                if (_e568 < (_e569 + (_e570 - _e571))) {
                    let _e575 = t_3;
                    found = _e575;
                    break;
                }
            }
            let _e576 = t_3;
            last_1 = _e576;
            continue;
        } else {
            break;
        }
        continuing {
            let _e577 = k_1;
            k_1 = (_e577 + 1i);
        }
    }
    let _e579 = found;
    if (_e579 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e581 = last_1;
    lo_3 = _e581;
    let _e582 = found;
    hi_3 = _e582;
    k_2 = 0i;
    loop {
        let _e583 = k_2;
        if (_e583 < 6i) {
            let _e585 = lo_3;
            let _e586 = hi_3;
            mid = (0.5f * (_e585 + _e586));
            let _e591 = unnamed.reflectionMatrices[0i];
            let _e592 = start_1;
            let _e593 = r_1;
            let _e594 = mid;
            let _e596 = (_e592 + (_e593 * _e594));
            clip_2 = (_e591 * vec4<f32>(_e596.x, _e596.y, _e596.z, 1f));
            let _e602 = clip_2;
            let _e605 = clip_2[3u];
            ndc_5 = (_e602.xyz / vec3(_e605));
            let _e608 = ndc_5;
            param_76 = _e608;
            let _e609 = historyUV_u0028_vf3_u003b((&param_76));
            let _e610 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e609, 0f);
            d_6 = _e610.x;
            let _e612 = d_6;
            let _e614 = ndc_5[2u];
            if (_e612 < _e614) {
                let _e616 = mid;
                hi_3 = _e616;
            } else {
                let _e617 = mid;
                lo_3 = _e617;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e618 = k_2;
            k_2 = (_e618 + 1i);
        }
    }
    let _e622 = unnamed.reflectionMatrices[0i];
    let _e623 = start_1;
    let _e624 = r_1;
    let _e625 = hi_3;
    let _e627 = (_e623 + (_e624 * _e625));
    clip_3 = (_e622 * vec4<f32>(_e627.x, _e627.y, _e627.z, 1f));
    let _e633 = clip_3;
    let _e636 = clip_3[3u];
    ndc_6 = (_e633.xyz / vec3(_e636));
    let _e639 = ndc_6;
    param_77 = _e639;
    let _e640 = historyUV_u0028_vf3_u003b((&param_77));
    uv_5 = _e640;
    let _e641 = uv_5;
    let _e642 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e641, 0f);
    d_7 = _e642.x;
    let _e644 = d_7;
    if (_e644 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e648 = unnamed.reflectionMatrices[1i];
    let _e649 = ndc_6;
    let _e650 = _e649.xy;
    let _e651 = d_7;
    h_2 = (_e648 * vec4<f32>(_e650.x, _e650.y, _e651, 1f));
    let _e656 = h_2;
    let _e659 = h_2[3u];
    hit_2 = (_e656.xyz / vec3(_e659));
    let _e664 = unnamed.reflectionMatrices[2i];
    let _e665 = hit_2;
    before = (_e664 * vec4<f32>(_e665.x, _e665.y, _e665.z, 1f));
    let _e672 = before[3u];
    if (_e672 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e674 = before;
    let _e677 = before[3u];
    previous_1 = (_e674.xyz / vec3(_e677));
    let _e680 = previous_1;
    if any((abs(_e680.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e685 = previous_1;
    param_78 = _e685;
    let _e686 = historyUV_u0028_vf3_u003b((&param_78));
    back = _e686;
    let _e687 = back;
    let _e688 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e687, 0f);
    pd = _e688.x;
    let _e690 = pd;
    if (_e690 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e694 = unnamed.reflectionMatrices[3i];
    let _e695 = previous_1;
    let _e696 = _e695.xy;
    let _e697 = pd;
    ph = (_e694 * vec4<f32>(_e696.x, _e696.y, _e697, 1f));
    let _e702 = thickness;
    let _e705 = unnamed_1.camera;
    let _e707 = hit_2;
    tolerance = max((0.5f * _e702), (0.02f * distance(_e705.xyz, _e707)));
    let _e711 = ph;
    let _e714 = ph[3u];
    let _e717 = hit_2;
    let _e719 = tolerance;
    if (distance((_e711.xyz / vec3(_e714)), _e717) > _e719) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e721 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e721));
    let _e724 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e724));
    let _e729 = back;
    let _e730 = size_4;
    let _e733 = limit_1;
    let _e735 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e729, (vec2(0.5f) / _e730), _e733), 0f);
    c_8 = _e735.xyz;
    let _e737 = (*roughness_2);
    let _e738 = (*roughness_2);
    let _e740 = hi_3;
    let _e743 = unnamed_1.camera;
    let _e745 = hit_2;
    spread = min((((_e737 * _e738) * _e740) / max(distance(_e743.xyz, _e745), 0.1f)), 0.05f);
    let _e750 = spread;
    let _e752 = size_4[1u];
    if ((_e750 * _e752) >= 1f) {
        let _e755 = spread;
        let _e757 = size_4[1u];
        let _e760 = size_4[0u];
        let _e762 = spread;
        o = vec2<f32>(((_e755 * _e757) / _e760), _e762);
        let _e764 = back;
        let _e765 = o;
        let _e767 = size_4;
        let _e770 = limit_1;
        let _e772 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e764 + _e765), (vec2(0.5f) / _e767), _e770), 0f);
        let _e774 = c_8;
        c_8 = (_e774 + _e772.xyz);
        let _e776 = back;
        let _e777 = o;
        let _e779 = size_4;
        let _e782 = limit_1;
        let _e784 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e776 - _e777), (vec2(0.5f) / _e779), _e782), 0f);
        let _e786 = c_8;
        c_8 = (_e786 + _e784.xyz);
        let _e788 = back;
        let _e790 = o[0u];
        let _e792 = o[1u];
        let _e796 = size_4;
        let _e799 = limit_1;
        let _e801 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e788 + vec2<f32>(_e790, -(_e792))), (vec2(0.5f) / _e796), _e799), 0f);
        let _e803 = c_8;
        c_8 = (_e803 + _e801.xyz);
        let _e805 = back;
        let _e807 = o[0u];
        let _e810 = o[1u];
        let _e813 = size_4;
        let _e816 = limit_1;
        let _e818 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e805 + vec2<f32>(-(_e807), _e810)), (vec2(0.5f) / _e813), _e816), 0f);
        let _e820 = c_8;
        c_8 = (_e820 + _e818.xyz);
        let _e822 = c_8;
        c_8 = (_e822 * 0.2f);
    }
    let _e825 = surfaceMode[1u];
    if (_e825 < 0.5f) {
        let _e827 = c_8;
        param_79 = _e827;
        let _e828 = srgbToLinear_u0028_vf3_u003b((&param_79));
        c_8 = _e828;
    }
    let _e831 = unnamed_1.sun[3u];
    let _e833 = c_8;
    c_8 = (_e833 / vec3(max(_e831, 0.000001f)));
    let _e836 = uv_5;
    let _e837 = uv_5;
    let _e841 = back;
    let _e842 = back;
    edge_2 = min(min(_e836, (vec2(1f) - _e837)), min(_e841, (vec2(1f) - _e842)));
    let _e848 = edge_2[0u];
    let _e850 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e848, _e850));
    let _e853 = hi_3;
    let _e854 = reach_2;
    let _e858 = confidence;
    confidence = (_e858 * (1f - smoothstep(0.75f, 1f, (_e853 / _e854))));
    let _e861 = history[0u];
    let _e864 = history[0u];
    let _e865 = (*roughness_2);
    let _e868 = confidence;
    confidence = (_e868 * (1f - smoothstep((0.7f * _e861), _e864, _e865)));
    let _e870 = r_1;
    let _e871 = (*v_6);
    let _e875 = confidence;
    confidence = (_e875 * (1f - smoothstep(0.55f, 0.9f, dot(_e870, _e871))));
    let _e877 = c_8;
    let _e878 = max(_e877, vec3<f32>(0f, 0f, 0f));
    let _e879 = confidence;
    let _e881 = settings[0u];
    return vec4<f32>(_e878.x, _e878.y, _e878.z, (_e879 * _e881));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: f32;
    var baked: vec4<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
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
    var param_85: i32;
    var param_86: vec3<f32>;
    var scale: f32;
    var param_87: i32;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: f32;
    var param_92: vec2<f32>;
    var param_93: f32;
    var param_94: f32;
    var param_95: vec2<f32>;
    var param_96: vec3<f32>;
    var param_97: f32;
    var param_98: vec2<f32>;
    var param_99: f32;
    var param_100: vec2<f32>;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: vec2<f32>;
    var param_104: f32;
    var param_105: f32;
    var param_106: vec2<f32>;
    var param_107: vec3<f32>;
    var param_108: f32;
    var param_109: vec2<f32>;
    var param_110: f32;
    var param_111: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_112: vec2<f32>;
    var param_113: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_3: vec3<f32>;

    let _e442 = unnamed.localLights[0i][1u];
    intensity = _e442;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e443 = (*n_11);
    param_80 = _e443;
    let _e444 = (*v_7);
    param_81 = _e444;
    let _e445 = (*roughness_3);
    param_82 = _e445;
    let _e446 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_80), (&param_81), (&param_82));
    traced = _e446;
    let _e447 = screenOcclusion_u0028_();
    let _e448 = (*ao_1);
    (*ao_1) = (_e448 * _e447);
    let _e450 = (*n_11);
    param_83 = _e450;
    let _e451 = (*v_7);
    param_84 = _e451;
    let _e452 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_83), (&param_84));
    baked = _e452;
    let _e453 = intensity;
    if (_e453 < 0f) {
        let _e455 = baked;
        let _e458 = baked[3u];
        let _e461 = (*base_2);
        let _e463 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e455.xyz, vec3(_e458)) * _e461) * (1f - _e463));
        let _e467 = traced[3u];
        if (_e467 > 0f) {
            let _e469 = (*n_11);
            let _e470 = (*v_7);
            nv = clamp(dot(_e469, _e470), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e473 = (*roughness_3);
            let _e474 = c0_;
            let _e476 = c1_;
            q_16 = ((_e474 * _e473) + _e476);
            let _e479 = q_16[0u];
            let _e481 = q_16[0u];
            let _e483 = nv;
            let _e488 = q_16[0u];
            let _e491 = q_16[1u];
            a004_ = ((min((_e479 * _e481), exp2((-9.28f * _e483))) * _e488) + _e491);
            let _e493 = a004_;
            let _e495 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e493) + _e495.zw);
            let _e498 = traced;
            let _e501 = traced[3u];
            let _e503 = (*base_2);
            let _e504 = (*metallic_1);
            let _e508 = ab[0u];
            let _e511 = ab[1u];
            let _e515 = (*ao_1);
            (*reflection_1) = (((_e498.xyz * _e501) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e503, vec3(_e504)) * _e508) + vec3(_e511))) * _e515);
        }
        let _e517 = ambient;
        let _e518 = (*ao_1);
        let _e520 = (*reflection_1);
        return ((_e517 * _e518) + _e520);
    }
    let _e525 = unnamed.reflectionData[2i][1u];
    layers = max(_e525, 1f);
    let _e527 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e527));
    let _e530 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e530).x) / 6f);
    let _e538 = unnamed.bakedLight[3i][3u];
    if (_e538 > 0f) {
        let _e543 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e543;
        let _e544 = textureDimensions(environmentMapTexture, 0i);
        let _e547 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e544)) / vec2(_e547));
    }
    let _e550 = (*v_7);
    let _e552 = (*n_11);
    r_2 = reflect(-(_e550), _e552);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e557 = unnamed.reflectionData[2i][0u];
    probes = i32(_e557);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e559 = i_6;
        if (_e559 < 4i) {
            let _e561 = i_6;
            let _e562 = probes;
            let _e564 = rest;
            if ((_e561 >= _e562) || (_e564 <= 0f)) {
                break;
            }
            let _e567 = i_6;
            param_85 = _e567;
            let _e568 = world_1;
            param_86 = _e568;
            let _e569 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_85), (&param_86));
            let _e570 = rest;
            w = min(_e569, _e570);
            let _e572 = w;
            if (_e572 <= 0f) {
                continue;
            }
            let _e574 = w;
            let _e575 = i_6;
            let _e581 = unnamed.reflectionData[(5i + (2i * _e575))][3u];
            scale = (_e574 * _e581);
            let _e583 = scale;
            let _e584 = i_6;
            param_87 = _e584;
            let _e585 = world_1;
            param_88 = _e585;
            let _e586 = r_2;
            param_89 = _e586;
            let _e587 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_87), (&param_88), (&param_89));
            param_90 = _e587;
            let _e588 = pitch_3;
            param_91 = _e588;
            let _e589 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_90), (&param_91));
            let _e590 = i_6;
            param_92 = _e589;
            param_93 = f32((_e590 + 1i));
            let _e593 = (*roughness_3);
            param_94 = _e593;
            let _e594 = grid_2;
            param_95 = _e594;
            let _e595 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_92), (&param_93), (&param_94), (&param_95));
            let _e597 = prefiltered;
            prefiltered = (_e597 + (_e595 * _e583));
            let _e599 = scale;
            let _e600 = (*n_11);
            param_96 = _e600;
            let _e601 = pitch_3;
            param_97 = _e601;
            let _e602 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_96), (&param_97));
            let _e603 = i_6;
            param_98 = _e602;
            param_99 = f32((_e603 + 1i));
            let _e606 = grid_2;
            param_100 = _e606;
            let _e607 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_98), (&param_99), (&param_100));
            let _e609 = irradianceOverPi;
            irradianceOverPi = (_e609 + (_e607 * _e599));
            let _e611 = w;
            let _e612 = rest;
            rest = (_e612 - _e611);
            continue;
        } else {
            break;
        }
        continuing {
            let _e614 = i_6;
            i_6 = (_e614 + 1i);
        }
    }
    let _e616 = rest;
    if (_e616 > 0f) {
        let _e618 = rest;
        let _e619 = intensity;
        let _e621 = r_2;
        param_101 = _e621;
        let _e622 = pitch_3;
        param_102 = _e622;
        let _e623 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_101), (&param_102));
        param_103 = _e623;
        param_104 = 0f;
        let _e624 = (*roughness_3);
        param_105 = _e624;
        let _e625 = grid_2;
        param_106 = _e625;
        let _e626 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_103), (&param_104), (&param_105), (&param_106));
        let _e628 = prefiltered;
        prefiltered = (_e628 + (_e626 * (_e618 * _e619)));
        let _e630 = rest;
        let _e631 = intensity;
        let _e633 = (*n_11);
        param_107 = _e633;
        let _e634 = pitch_3;
        param_108 = _e634;
        let _e635 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_107), (&param_108));
        param_109 = _e635;
        param_110 = 0f;
        let _e636 = grid_2;
        param_111 = _e636;
        let _e637 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_109), (&param_110), (&param_111));
        let _e639 = irradianceOverPi;
        irradianceOverPi = (_e639 + (_e637 * (_e630 * _e631)));
    }
    let _e642 = baked[3u];
    if (_e642 > 0f) {
        let _e644 = baked;
        let _e647 = irradianceOverPi;
        dark = min(1f, (dot(_e644.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e647, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e652 = dark;
        let _e654 = baked[3u];
        let _e656 = prefiltered;
        prefiltered = (_e656 * mix(1f, _e652, _e654));
        let _e658 = irradianceOverPi;
        let _e659 = baked;
        let _e662 = baked[3u];
        irradianceOverPi = mix(_e658, _e659.xyz, vec3(_e662));
    }
    let _e665 = prefiltered;
    let _e666 = traced;
    let _e669 = traced[3u];
    prefiltered = mix(_e665, _e666.xyz, vec3(_e669));
    let _e672 = (*n_11);
    let _e673 = (*v_7);
    let _e676 = (*roughness_3);
    param_112 = vec2<f32>(clamp(dot(_e672, _e673), 0f, 1f), _e676);
    let _e678 = pitch_3;
    param_113 = _e678;
    let _e679 = innerTile_u0028_vf2_u003b_f1_u003b((&param_112), (&param_113));
    lut = _e679;
    let _e680 = lut;
    let _e682 = grid_2;
    let _e684 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e680 + vec2<f32>(0f, 7f)) / _e682), 0f);
    ab_1 = _e684.xy;
    let _e686 = (*base_2);
    let _e687 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e686, vec3(_e687));
    let _e690 = f0_;
    let _e692 = ab_1[0u];
    let _e695 = ab_1[1u];
    f_3 = ((_e690 * _e692) + vec3(_e695));
    let _e698 = (*ao_1);
    let _e699 = prefiltered;
    let _e701 = f_3;
    (*reflection_1) = ((_e699 * _e698) * _e701);
    let _e703 = (*reflection_1);
    let _e704 = (*ao_1);
    let _e705 = irradianceOverPi;
    let _e707 = (*base_2);
    let _e709 = (*metallic_1);
    let _e712 = f_3;
    return (_e703 + ((((_e705 * _e704) * _e707) * (1f - _e709)) * (vec3(1f) - _e712)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e373 = (*index_1);
    let _e375 = (*index_1);
    let _e379 = textureLoad(localLightDataTexture, vec2<i32>((_e373 & 255i), (_e375 >> u32(8i))), 0i);
    return _e379;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_2: i32;
    var param_114: i32;
    var param_115: i32;
    var param_116: i32;
    var param_117: i32;

    let _e381 = unnamed.localLights[0i][0u];
    let _e384 = (*tile_1);
    at_2 = ((4i * i32(_e381)) + (4i * _e384));
    let _e387 = at_2;
    param_114 = _e387;
    let _e388 = lightTexel_u0028_i1_u003b((&param_114));
    let _e389 = at_2;
    param_115 = (_e389 + 1i);
    let _e391 = lightTexel_u0028_i1_u003b((&param_115));
    let _e392 = at_2;
    param_116 = (_e392 + 2i);
    let _e394 = lightTexel_u0028_i1_u003b((&param_116));
    let _e395 = at_2;
    param_117 = (_e395 + 3i);
    let _e397 = lightTexel_u0028_i1_u003b((&param_117));
    return mat4x4<f32>(vec4<f32>(_e388.x, _e388.y, _e388.z, _e388.w), vec4<f32>(_e391.x, _e391.y, _e391.z, _e391.w), vec4<f32>(_e394.x, _e394.y, _e394.z, _e394.w), vec4<f32>(_e397.x, _e397.y, _e397.z, _e397.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_14: i32;
    var param_120: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_121: i32;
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
    var phi_2961_: bool;
    var phi_2972_: bool;

    let _e407 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e407));
    let _e411 = size_5[0u];
    tile_2 = vec2((_e411 / 6f));
    let _e414 = (*setting);
    slot = (i32(_e414) - 1i);
    let _e418 = size_5[1u];
    let _e420 = tile_2[1u];
    rows = i32(((_e418 / _e420) + 0.5f));
    let _e424 = (*distanceToLight);
    let _e427 = tile_2[0u];
    footprint = ((2f * _e424) / _e427);
    let _e429 = (*spot);
    if _e429 {
        let _e430 = (*outerCos);
        let _e431 = (*outerCos);
        let _e436 = (*outerCos);
        let _e440 = footprint;
        footprint = (_e440 * min(1f, (sqrt(max(0f, (1f - (_e430 * _e431)))) / max(0.001f, _e436))));
    }
    let _e442 = surfaceNormal_1;
    param_118 = _e442;
    param_119 = vec3<f32>(0f, 1f, 0f);
    let _e443 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
    normal = _e443;
    let _e444 = normal;
    let _e445 = (*l_3);
    nl = dot(_e444, _e445);
    let _e447 = nl;
    if (_e447 < 0f) {
        let _e449 = normal;
        normal = -(_e449);
    }
    let _e451 = world_1;
    let _e452 = footprint;
    let _e453 = normal;
    let _e454 = nl;
    let _e455 = nl;
    let _e461 = (*l_3);
    receiver = (_e451 + (((_e453 * sqrt(max(0f, (1f - (_e454 * _e455))))) + (_e461 * 0.125f)) * _e452));
    let _e466 = (*spot);
    if _e466 {
        local_14 = 0i;
    } else {
        let _e467 = receiver;
        let _e468 = (*position);
        param_120 = (_e467 - _e468);
        let _e470 = pointFace_u0028_vf3_u003b((&param_120));
        local_14 = _e470;
    }
    let _e471 = local_14;
    face_3 = _e471;
    let _e472 = slot;
    let _e473 = rows;
    let _e475 = face_3;
    let _e477 = slot;
    let _e478 = rows;
    cell_1 = vec2<i32>(((_e472 / _e473) + _e475), (_e477 - (i32(floor((f32(_e477) / f32(_e478)))) * _e478)));
    let _e488 = cell_1[1u];
    let _e491 = cell_1[0u];
    param_121 = ((6i * _e488) + _e491);
    let _e493 = localShadowMatrix_u0028_i1_u003b((&param_121));
    let _e494 = receiver;
    clip_4 = (_e493 * vec4<f32>(_e494.x, _e494.y, _e494.z, 1f));
    let _e501 = clip_4[3u];
    if (_e501 <= 0f) {
        return 1f;
    }
    let _e503 = clip_4;
    let _e506 = clip_4[3u];
    p_12 = (_e503.xyz / vec3(_e506));
    let _e510 = p_12[2u];
    let _e511 = (_e510 < 0f);
    phi_2961_ = _e511;
    if !(_e511) {
        let _e514 = p_12[2u];
        phi_2961_ = (_e514 > 1f);
    }
    let _e517 = phi_2961_;
    phi_2972_ = _e517;
    if !(_e517) {
        let _e519 = p_12;
        phi_2972_ = any((abs(_e519.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e525 = phi_2972_;
    if _e525 {
        return 1f;
    }
    let _e526 = p_12;
    uv_6 = ((_e526.xy * 0.5f) + vec2(0.5f));
    let _e532 = uv_6[1u];
    uv_6[1u] = (1f - _e532);
    let _e535 = uv_6;
    let _e536 = tile_2;
    texel_1 = ((_e535 * _e536) - vec2(0.5f));
    let _e540 = texel_1;
    first = (floor(_e540) + vec2(0.5f));
    let _e544 = tile_2;
    let _e545 = cell_1;
    origin_1 = (_e544 * vec2<f32>(_e545));
    let _e548 = origin_1;
    let _e549 = first;
    let _e550 = tile_2;
    let _e555 = size_5;
    lo_4 = ((_e548 + clamp(_e549, vec2<f32>(0.5f, 0.5f), (_e550 - vec2(0.5f)))) / _e555);
    let _e557 = origin_1;
    let _e558 = first;
    let _e561 = tile_2;
    let _e566 = size_5;
    hi_4 = ((_e557 + clamp((_e558 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e561 - vec2(0.5f)))) / _e566);
    let _e568 = texel_1;
    f_4 = fract(_e568);
    let _e571 = p_12[2u];
    z_2 = (_e571 - 0.0000005f);
    let _e573 = z_2;
    let _e574 = lo_4;
    let _e575 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e574, 0f);
    a_4 = step(_e573, _e575.x);
    let _e578 = z_2;
    let _e580 = hi_4[0u];
    let _e582 = lo_4[1u];
    let _e584 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e580, _e582), 0f);
    b_2 = step(_e578, _e584.x);
    let _e587 = z_2;
    let _e589 = lo_4[0u];
    let _e591 = hi_4[1u];
    let _e593 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e589, _e591), 0f);
    c_9 = step(_e587, _e593.x);
    let _e596 = z_2;
    let _e597 = hi_4;
    let _e598 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e597, 0f);
    d_8 = step(_e596, _e598.x);
    let _e601 = a_4;
    let _e602 = b_2;
    let _e604 = f_4[0u];
    let _e606 = c_9;
    let _e607 = d_8;
    let _e609 = f_4[0u];
    let _e612 = f_4[1u];
    let _e614 = (*setting);
    return mix(mix(mix(_e601, _e602, _e604), mix(_e606, _e607, _e609), _e612), 1f, fract(_e614));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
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

    let _e396 = (*v_8);
    let _e397 = (*l_4);
    param_122 = (_e396 + _e397);
    let _e399 = (*n_12);
    param_123 = _e399;
    let _e400 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_122), (&param_123));
    h_3 = _e400;
    let _e401 = (*n_12);
    let _e402 = (*l_4);
    nl_1 = clamp(dot(_e401, _e402), 0f, 1f);
    let _e405 = (*n_12);
    let _e406 = (*v_8);
    nv_1 = clamp(dot(_e405, _e406), 0f, 1f);
    let _e409 = (*n_12);
    let _e410 = h_3;
    nh = clamp(dot(_e409, _e410), 0f, 1f);
    let _e413 = (*v_8);
    let _e414 = h_3;
    vh = clamp(dot(_e413, _e414), 0f, 1f);
    let _e417 = (*roughness_4);
    let _e418 = (*roughness_4);
    alpha = (_e417 * _e418);
    let _e420 = alpha;
    let _e421 = alpha;
    a2_ = (_e420 * _e421);
    let _e423 = nh;
    let _e424 = nh;
    let _e427 = a2_;
    let _e428 = nh;
    let _e430 = nh;
    f_5 = ((1f - (_e423 * _e424)) + ((_e427 * _e428) * _e430));
    let _e433 = a2_;
    let _e434 = f_5;
    let _e436 = f_5;
    distribution = (_e433 / ((3.1415927f * _e434) * _e436));
    let _e439 = nl_1;
    let _e440 = nv_1;
    let _e441 = nv_1;
    let _e443 = a2_;
    let _e446 = a2_;
    let _e450 = nv_1;
    let _e451 = nl_1;
    let _e452 = nl_1;
    let _e454 = a2_;
    let _e457 = a2_;
    smith = ((_e439 * sqrt((((_e440 * _e441) * (1f - _e443)) + _e446))) + (_e450 * sqrt((((_e451 * _e452) * (1f - _e454)) + _e457))));
    let _e462 = smith;
    if (_e462 > 0f) {
        let _e464 = (*highlight);
        let _e465 = distribution;
        let _e467 = smith;
        local_15 = ((_e464 * _e465) * (0.5f / _e467));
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
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_124: vec2<f32>;
    var center_2: vec2<f32>;
    var param_125: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_16: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e388 = layer_4;
        if (_e388 < 2i) {
            let _e390 = (*xz_1);
            let _e392 = layer_4;
            let _e395 = layer_4;
            p_13 = ((_e390 * 3.1f) + vec2<f32>((f32(_e392) * 17.3f), (f32(_e395) * 7.9f)));
            let _e400 = p_13;
            cell_2 = floor(_e400);
            let _e402 = cell_2;
            let _e403 = layer_4;
            param_124 = (_e402 + vec2((f32(_e403) * 31f)));
            let _e408 = hash21_u0028_vf2_u003b((&param_124));
            seed = _e408;
            let _e409 = cell_2;
            let _e412 = seed;
            let _e413 = cell_2;
            param_125 = (_e413 + vec2(5.7f));
            let _e416 = hash21_u0028_vf2_u003b((&param_125));
            center_2 = ((_e409 + vec2(0.25f)) + (vec2<f32>(_e412, _e416) * 0.5f));
            let _e420 = (*time_2);
            let _e422 = seed;
            age = fract(((_e420 * 1.1f) + (_e422 * 7.3f)));
            let _e426 = p_13;
            let _e427 = center_2;
            d_9 = (_e426 - _e427);
            let _e429 = d_9;
            r_3 = length(_e429);
            let _e431 = r_3;
            let _e432 = age;
            ring = (_e431 - (_e432 * 0.45f));
            let _e435 = ring;
            let _e438 = ring;
            let _e440 = ring;
            let _e445 = age;
            wave = ((sin((_e435 * 42f)) * exp(((-(_e438) * _e440) * 160f))) * (1f - _e445));
            let _e448 = r_3;
            if (_e448 > 0.0001f) {
                let _e450 = d_9;
                let _e451 = r_3;
                let _e454 = wave;
                local_16 = ((_e450 / vec2(_e451)) * _e454);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e456 = local_16;
            let _e457 = slope_1;
            slope_1 = (_e457 + _e456);
            continue;
        } else {
            break;
        }
        continuing {
            let _e459 = layer_4;
            layer_4 = (_e459 + 1i);
        }
    }
    let _e461 = slope_1;
    return (_e461 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_126: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_127: vec2<f32>;
    var param_128: vec2<f32>;
    var param_129: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_17: vec2<f32>;
    var param_130: vec2<f32>;
    var param_131: f32;
    var lying: f32;
    var param_132: vec2<f32>;

    let _e398 = world_1;
    param_126 = _e398;
    let _e399 = shelterCover_u0028_vf3_u003b((&param_126));
    cover_2 = _e399;
    let _e403 = unnamed.weatherData[0i][0u];
    let _e407 = unnamed.weatherData[1i][0u];
    let _e408 = cover_2;
    wet = mix(_e403, _e407, _e408);
    let _e413 = unnamed.weatherData[0i][2u];
    let _e417 = unnamed.weatherData[1i][1u];
    let _e418 = cover_2;
    snow = mix(_e413, _e417, _e418);
    let _e423 = unnamed.weatherData[0i][1u];
    let _e424 = cover_2;
    puddles = (_e423 * (1f - _e424));
    let _e430 = unnamed.weatherData[20i][3u];
    let _e431 = cover_2;
    rings = (_e430 * (1f - _e431));
    let _e435 = (*geometric)[1u];
    up_1 = clamp(_e435, 0f, 1f);
    let _e437 = world_1;
    let _e442 = unnamed.weatherData[2i][3u];
    xz_2 = (_e437.xz / vec2(max(_e442, 0.001f)));
    let _e446 = xz_2;
    param_127 = _e446;
    let _e447 = noise2_u0028_vf2_u003b((&param_127));
    let _e449 = xz_2;
    param_128 = ((_e449 * 2.7f) + vec2(3.1f));
    let _e453 = noise2_u0028_vf2_u003b((&param_128));
    let _e456 = xz_2;
    param_129 = ((_e456 * 7.3f) + vec2(1.7f));
    let _e460 = noise2_u0028_vf2_u003b((&param_129));
    pattern = (((0.62f * _e447) + (0.26f * _e453)) + (0.12f * _e460));
    let _e463 = wet;
    if (_e463 > 0f) {
        let _e465 = wet;
        let _e466 = up_1;
        let _e470 = pattern;
        w_1 = ((_e465 * (0.45f + (0.55f * _e466))) * (0.85f + (0.3f * _e470)));
        let _e474 = w_1;
        w_1 = clamp(_e474, 0f, 1f);
        let _e476 = w_1;
        let _e478 = (*metallic_3);
        let _e482 = (*base_4);
        (*base_4) = (_e482 * (1f - ((0.5f * _e476) * (1f - _e478))));
        let _e484 = (*roughness_5);
        let _e485 = (*roughness_5);
        let _e487 = w_1;
        (*roughness_5) = mix(_e484, min(_e485, 0.12f), _e487);
    }
    let _e489 = puddles;
    let _e491 = up_1;
    if ((_e489 > 0f) && (_e491 > 0.9f)) {
        let _e494 = puddles;
        let _e497 = puddles;
        let _e500 = pattern;
        let _e503 = up_1;
        water = (smoothstep(((1f - _e494) - 0.04f), ((1f - _e497) + 0.04f), (1f - _e500)) * smoothstep(0.9f, 0.97f, _e503));
        let _e506 = water;
        let _e508 = (*metallic_3);
        let _e512 = (*base_4);
        (*base_4) = (_e512 * (1f - ((0.35f * _e506) * (1f - _e508))));
        let _e514 = (*metallic_3);
        let _e515 = water;
        (*metallic_3) = mix(_e514, 0f, _e515);
        let _e517 = (*roughness_5);
        let _e518 = water;
        (*roughness_5) = mix(_e517, 0.02f, _e518);
        let _e520 = (*ao_2);
        let _e521 = water;
        (*ao_2) = mix(_e520, 1f, _e521);
        let _e523 = rings;
        if (_e523 > 0f) {
            let _e525 = rings;
            let _e526 = world_1;
            param_130 = _e526.xz;
            let _e530 = unnamed_1.camera[3u];
            param_131 = _e530;
            let _e531 = ripples_u0028_vf2_u003b_f1_u003b((&param_130), (&param_131));
            local_17 = (_e531 * _e525);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e533 = local_17;
        slope_2 = _e533;
        let _e534 = (*n_13);
        let _e536 = slope_2[0u];
        let _e539 = slope_2[1u];
        let _e543 = water;
        (*n_13) = normalize(mix(_e534, normalize(vec3<f32>(-(_e536), 1f, -(_e539))), vec3(_e543)));
    }
    let _e547 = snow;
    if (_e547 > 0f) {
        let _e549 = up_1;
        let _e551 = snow;
        let _e554 = snow;
        let _e557 = pattern;
        let _e560 = world_1;
        param_132 = (_e560.xz * 9.1f);
        let _e563 = noise2_u0028_vf2_u003b((&param_132));
        lying = (smoothstep(0.35f, 0.8f, _e549) * smoothstep(((1f - _e551) - 0.1f), ((1f - _e554) + 0.1f), ((1f - (0.5f * _e557)) - (0.5f * _e563))));
        let _e568 = (*base_4);
        let _e569 = lying;
        (*base_4) = mix(_e568, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e569));
        let _e572 = (*metallic_3);
        let _e573 = lying;
        (*metallic_3) = mix(_e572, 0f, _e573);
        let _e575 = (*roughness_5);
        let _e576 = lying;
        (*roughness_5) = mix(_e575, 0.7f, _e576);
        let _e578 = (*ao_2);
        let _e579 = lying;
        (*ao_2) = mix(_e578, 1f, _e579);
        let _e581 = (*n_13);
        let _e582 = (*geometric);
        let _e583 = lying;
        (*n_13) = normalize(mix(_e581, _e582, vec3(_e583)));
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
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;

    let _e387 = world_1;
    let _e388 = dpdx(_e387);
    dx = _e388;
    let _e389 = world_1;
    let _e390 = dpdy(_e389);
    dy = _e390;
    let _e391 = coord_1;
    let _e392 = dpdx(_e391);
    uvX = _e392;
    let _e393 = coord_1;
    let _e394 = dpdy(_e393);
    uvY = _e394;
    let _e396 = uvX[0u];
    let _e398 = uvY[1u];
    let _e401 = uvX[1u];
    let _e403 = uvY[0u];
    det_1 = ((_e396 * _e398) - (_e401 * _e403));
    let _e406 = det_1;
    let _e407 = det_1;
    let _e409 = uvX;
    let _e410 = uvX;
    let _e413 = uvY;
    let _e414 = uvY;
    if ((_e406 * _e407) <= ((0.0000000001f * dot(_e409, _e410)) * dot(_e413, _e414))) {
        let _e418 = (*n_14);
        return _e418;
    }
    let _e419 = dx;
    let _e421 = uvY[1u];
    let _e423 = dy;
    let _e425 = uvX[1u];
    let _e428 = det_1;
    du = (((_e419 * _e421) - (_e423 * _e425)) * sign(_e428));
    let _e431 = dy;
    let _e433 = uvX[0u];
    let _e435 = dx;
    let _e437 = uvY[0u];
    let _e440 = det_1;
    dv = (((_e431 * _e433) - (_e435 * _e437)) * sign(_e440));
    let _e443 = du;
    let _e444 = (*n_14);
    let _e445 = (*n_14);
    let _e446 = du;
    tangent = (_e443 - (_e444 * dot(_e445, _e446)));
    let _e450 = tangent;
    let _e451 = tangent;
    let _e453 = du;
    let _e454 = du;
    if (dot(_e450, _e451) <= (0.0000000001f * dot(_e453, _e454))) {
        let _e458 = (*n_14);
        return _e458;
    }
    let _e459 = tangent;
    tangent = normalize(_e459);
    let _e461 = (*n_14);
    let _e462 = tangent;
    bitangent = cross(_e461, _e462);
    let _e464 = bitangent;
    let _e465 = dv;
    handedness = dot(_e464, _e465);
    let _e467 = handedness;
    let _e468 = handedness;
    let _e470 = dv;
    let _e471 = dv;
    if ((_e467 * _e468) <= (0.0000000001f * dot(_e470, _e471))) {
        let _e475 = (*n_14);
        return _e475;
    }
    let _e476 = (*sampleRGB);
    local_18 = ((_e476 * 2f) - vec3(1f));
    let _e482 = unnamed_1.emissionNormal[3u];
    let _e483 = local_18;
    let _e485 = (_e483.xy * _e482);
    local_18[0u] = _e485.x;
    local_18[1u] = _e485.y;
    let _e490 = tangent;
    let _e492 = local_18[0u];
    let _e494 = bitangent;
    let _e495 = handedness;
    let _e499 = local_18[1u];
    let _e502 = (*n_14);
    let _e504 = local_18[2u];
    param_133 = (((_e490 * _e492) + ((_e494 * sign(_e495)) * _e499)) + (_e502 * _e504));
    let _e507 = (*n_14);
    param_134 = _e507;
    let _e508 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    return _e508;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_15: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: f32;
    var param_145: f32;
    var param_146: f32;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var l_5: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec2<f32>;
    var param_159: vec3<f32>;
    var param_160: f32;
    var param_161: f32;
    var param_162: f32;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var first_1: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_19: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_166: i32;
    var entry: vec2<f32>;
    var local_20: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_167: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_168: i32;
    var intensity_1: vec4<f32>;
    var param_169: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_170: i32;
    var settings_1: vec4<f32>;
    var param_171: i32;
    var angle: f32;
    var param_172: f32;
    var param_173: bool;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: f32;
    var param_177: f32;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: f32;
    var param_188: f32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: f32;
    var param_194: f32;
    var param_195: vec3<f32>;
    var view_1: i32;
    var param_196: i32;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: f32;
    var radiance: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var phi_5654_: bool;
    var phi_5720_: bool;
    var phi_5728_: bool;
    var phi_5734_: bool;

    let _e501 = unnamed_1.baseFactor;
    let _e502 = albedo_1;
    base_5 = (_e501 * _e502);
    let _e505 = unnamed_1.emissionNormal;
    emission = _e505.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e507 = surfaceNormal_1;
    param_135 = _e507;
    param_136 = vec3<f32>(0f, 1f, 0f);
    let _e508 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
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
        tile_3 = (_e523.zw * 0.5f);
        let _e526 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e526)));
        let _e531 = mapRegion;
        let _e533 = coord_1;
        let _e534 = tile_3;
        let _e536 = edge_3;
        let _e537 = edge_3;
        let _e538 = tile_3;
        let _e539 = edge_3;
        uv_7 = (_e531.xy + clamp((_e533 * _e534), _e536, max(_e537, (_e538 - _e539))));
        let _e544 = uv_7;
        let _e545 = textureSample(atlasTexture, atlasSampler, _e544);
        colorMap = _e545;
        let _e546 = colorMap;
        param_137 = _e546.xyz;
        let _e548 = srgbToLinear_u0028_vf3_u003b((&param_137));
        let _e550 = colorMap[3u];
        let _e555 = base_5;
        base_5 = (_e555 * vec4<f32>(_e548.x, _e548.y, _e548.z, _e550));
        let _e557 = uv_7;
        let _e559 = tile_3[0u];
        let _e562 = textureSample(atlasTexture, atlasSampler, (_e557 + vec2<f32>(_e559, 0f)));
        let _e563 = n_15;
        param_138 = _e563;
        param_139 = _e562.xyz;
        let _e565 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_138), (&param_139));
        n_15 = _e565;
        let _e566 = uv_7;
        let _e568 = tile_3[1u];
        let _e571 = textureSample(atlasTexture, atlasSampler, (_e566 + vec2<f32>(0f, _e568)));
        orm = _e571.xyz;
        let _e573 = uv_7;
        let _e574 = tile_3;
        let _e576 = textureSample(atlasTexture, atlasSampler, (_e573 + _e574));
        param_140 = _e576.xyz;
        let _e578 = srgbToLinear_u0028_vf3_u003b((&param_140));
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
    phi_5654_ = _e602;
    if !(_e602) {
        let _e606 = unnamed.weatherData[0i];
        let _e609 = unnamed.weatherData[0i];
        let _e614 = unnamed.weatherData[1i][0u];
        let _e619 = unnamed.weatherData[1i][1u];
        phi_5654_ = (((dot(_e606, _e609) + _e614) + _e619) > 0f);
    }
    let _e623 = phi_5654_;
    weather = _e623;
    if NO_WEATHER {
        weather = false;
    }
    let _e624 = weather;
    if _e624 {
        let _e625 = base_5;
        b_3 = _e625.xyz;
        let _e627 = surfaceNormal_1;
        param_141 = _e627;
        param_142 = vec3<f32>(0f, 1f, 0f);
        let _e628 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
        let _e629 = b_3;
        param_143 = _e629;
        let _e630 = metallic_4;
        param_144 = _e630;
        let _e631 = roughness_6;
        param_145 = _e631;
        let _e632 = ao_3;
        param_146 = _e632;
        let _e633 = n_15;
        param_147 = _e633;
        param_148 = _e628;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_143), (&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
        let _e634 = param_143;
        b_3 = _e634;
        let _e635 = param_144;
        metallic_4 = _e635;
        let _e636 = param_145;
        roughness_6 = _e636;
        let _e637 = param_146;
        ao_3 = _e637;
        let _e638 = param_147;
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
    param_149 = (_e649.xyz - _e651);
    let _e653 = n_15;
    param_150 = _e653;
    let _e654 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
    v_9 = _e654;
    let _e656 = unnamed_1.sun;
    param_151 = _e656.xyz;
    param_152 = vec3<f32>(0f, 0f, 0f);
    let _e658 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_151), (&param_152));
    l_5 = _e658;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5720_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e662 = unnamed.cascadeView[3u];
        phi_5720_ = (_e662 < 0.5f);
    }
    let _e665 = phi_5720_;
    phi_5728_ = _e665;
    if !(_e665) {
        let _e667 = n_15;
        let _e668 = l_5;
        phi_5728_ = (dot(_e667, _e668) > 0f);
    }
    let _e672 = phi_5728_;
    phi_5734_ = _e672;
    if !(_e672) {
        let _e674 = debugView_u0028_();
        phi_5734_ = (_e674 == 9i);
    }
    let _e677 = phi_5734_;
    if _e677 {
        let _e678 = surfaceNormal_1;
        param_153 = _e678;
        let _e679 = n_15;
        param_154 = _e679;
        let _e680 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
        param_155 = _e680;
        let _e681 = dpdx_4;
        param_156 = _e681;
        let _e682 = dpdy_4;
        param_157 = _e682;
        let _e683 = depthSlope_2;
        param_158 = _e683;
        let _e684 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_155), (&param_156), (&param_157), (&param_158));
        shadow_1 = _e684;
        let _e685 = shadow_1;
        if (_e685 > 0f) {
            let _e689 = unnamed.skyLight[0i];
            let _e691 = shadedBase;
            param_159 = _e691;
            let _e692 = metallic_4;
            param_160 = _e692;
            let _e693 = roughness_6;
            param_161 = _e693;
            param_162 = 1f;
            let _e694 = n_15;
            param_163 = _e694;
            let _e695 = v_9;
            param_164 = _e695;
            let _e696 = l_5;
            param_165 = _e696;
            let _e697 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_159), (&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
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
        tile_4 = vec2<i32>(clamp(floor((((_e719 * 0.5f) + vec2(0.5f)) * _e723.xy)), vec2<f32>(0f, 0f), (_e727.xy - vec2(1f))));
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
            let _e765 = tile_4[1u];
            let _e768 = grid_3[0u];
            let _e772 = tile_4[0u];
            cluster = ((((_e759 * i32(_e761)) + _e765) * i32(_e768)) + _e772);
            let _e775 = grid_3[3u];
            let _e777 = cluster;
            param_166 = (i32(_e775) + (_e777 / 2i));
            let _e780 = lightTexel_u0028_i1_u003b((&param_166));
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
            param_167 = (i32(_e804) + (_e806 / 4i));
            let _e809 = lightTexel_u0028_i1_u003b((&param_167));
            let _e810 = item;
            let _e811 = (_e810 & 3i);
            i_7 = i32(select(select(select(_e809[0i], _e809[1i], (1i == _e811)), _e809[2i], (2i == _e811)), _e809[3i], (3i == _e811)));
            let _e827 = i_7;
            offset_13 = (4i * _e827);
            let _e829 = offset_13;
            param_168 = _e829;
            let _e830 = lightTexel_u0028_i1_u003b((&param_168));
            source = _e830;
            let _e831 = offset_13;
            param_169 = (_e831 + 1i);
            let _e833 = lightTexel_u0028_i1_u003b((&param_169));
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
            param_170 = (_e882 + 2i);
            let _e884 = lightTexel_u0028_i1_u003b((&param_170));
            cone = _e884;
            let _e885 = offset_13;
            param_171 = (_e885 + 3i);
            let _e887 = lightTexel_u0028_i1_u003b((&param_171));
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
                let _e914 = d2_;
                let _e917 = settings_1[1u];
                param_172 = _e917;
                let _e918 = spot_1;
                param_173 = _e918;
                let _e919 = source;
                param_174 = _e919.xyz;
                let _e921 = toward;
                param_175 = _e921;
                param_176 = sqrt(_e914);
                let _e923 = cone[3u];
                param_177 = _e923;
                let _e924 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176), (&param_177));
                let _e925 = attenuation;
                attenuation = (_e925 * _e924);
            }
            let _e927 = shadedBase;
            param_178 = _e927;
            let _e928 = metallic_4;
            param_179 = _e928;
            let _e929 = roughness_6;
            param_180 = _e929;
            let _e931 = settings_1[3u];
            param_181 = _e931;
            let _e932 = n_15;
            param_182 = _e932;
            let _e933 = v_9;
            param_183 = _e933;
            let _e934 = toward;
            param_184 = _e934;
            let _e935 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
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
    param_185 = _e946;
    let _e947 = metallic_4;
    param_186 = _e947;
    let _e948 = roughness_6;
    param_187 = _e948;
    let _e949 = ao_3;
    param_188 = _e949;
    let _e950 = n_15;
    param_189 = _e950;
    let _e951 = v_9;
    param_190 = _e951;
    let _e952 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
    let _e953 = param_191;
    reflection_2 = _e953;
    ambient_1 = _e952;
    let _e954 = shadedBase;
    param_192 = _e954;
    let _e955 = metallic_4;
    param_193 = _e955;
    let _e956 = ao_3;
    param_194 = _e956;
    let _e957 = n_15;
    param_195 = _e957;
    let _e958 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195));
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
        param_196 = _e981;
        let _e982 = base_5;
        param_197 = _e982.xyz;
        let _e984 = n_15;
        param_198 = _e984;
        let _e985 = roughness_6;
        param_199 = _e985;
        param_200 = ((_e962 + _e963) * _e967);
        param_201 = ((_e969 - _e970) * _e974);
        param_202 = (_e976 * _e979);
        let _e986 = shadow_1;
        param_203 = _e986;
        let _e987 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_196), (&param_197), (&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203));
        return _e987;
    }
    let _e988 = flash_1;
    let _e989 = ambient_1;
    ambient_1 = (_e989 + _e988);
    let _e991 = direct_1;
    let _e992 = ambient_1;
    let _e994 = emission;
    param_204 = ((_e991 + _e992) + _e994);
    let _e996 = applyHaze_u0028_vf3_u003b((&param_204));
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
    param_205 = _e1014;
    let _e1015 = linearToSrgb_u0028_vf3_u003b((&param_205));
    let _e1017 = base_5[3u];
    return vec4<f32>(_e1015.x, _e1015.y, _e1015.z, _e1017);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_21: vec4<f32>;
    var param_206: vec3<f32>;
    var param_207: f32;
    var param_208: vec3<f32>;
    var param_209: vec2<f32>;
    var local_22: vec4<f32>;
    var param_210: i32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var base_6: vec4<f32>;
    var n_16: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec2<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: i32;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: f32;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_233: vec2<f32>;
    var mottling: f32;
    var param_234: vec2<f32>;
    var local_23: f32;
    var flashDist: f32;
    var heat: f32;
    var p_14: vec2<f32>;
    var wave_1: f32;
    var param_235: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_236: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_237: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_238: f32;
    var param_239: f32;
    var param_240: vec3<f32>;
    var param_241: vec2<f32>;
    var phi_6689_: bool;

    let _e445 = gl_FragCoord_1;
    let _e448 = unnamed_1.pixelToNdc;
    let _e452 = unnamed_1.pixelToNdc;
    let _e454 = ((_e445.xy * _e448.xy) + _e452.zw);
    let _e457 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e454.x, _e454.y, 1f, _e457);
    let _e462 = unnamed_1.drawMaterial;
    surfaceMode = _e462;
    let _e464 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e464;
    let _e466 = unnamed_1.drawRegion;
    mapRegion = _e466;
    let _e468 = surfaceMode[0u];
    kind = _e468;
    let _e469 = kind;
    if (_e469 == 8f) {
        let _e471 = physicalColor_u0028_();
        pixel = _e471;
        let _e472 = debugView_u0028_();
        if (_e472 == 0i) {
            let _e474 = softEdge_u0028_();
            let _e476 = pixel[3u];
            pixel[3u] = (_e476 * _e474);
        }
        return;
    }
    let _e479 = world_1;
    let _e481 = unnamed_1.camera;
    path_1 = (_e479 - _e481.xyz);
    let _e484 = path_1;
    dist_1 = max(0.001f, length(_e484));
    let _e487 = path_1;
    let _e488 = dist_1;
    ray_1 = (_e487 / vec3(_e488));
    let _e491 = ray_1;
    let _e493 = unnamed_1.sun;
    light_6 = max(0f, dot(_e491, _e493.xyz));
    let _e497 = screenPosition;
    let _e500 = screenPosition[2u];
    ndc_8 = (_e497.xy / vec2(_e500));
    let _e503 = debugView_u0028_();
    view_2 = _e503;
    let _e504 = kind;
    if (_e504 == 7f) {
        let _e506 = view_2;
        if (_e506 == 0i) {
            let _e508 = ray_1;
            param_206 = _e508;
            let _e509 = light_6;
            param_207 = _e509;
            let _e510 = sky_u0028_vf3_u003b_f1_u003b((&param_206), (&param_207));
            param_208 = _e510;
            let _e511 = ndc_8;
            param_209 = _e511;
            let _e512 = grade_u0028_vf3_u003b_vf2_u003b((&param_208), (&param_209));
            local_21 = vec4<f32>(_e512.x, _e512.y, _e512.z, 1f);
        } else {
            let _e517 = view_2;
            let _e519 = view_2;
            if ((_e517 == 5i) || (_e519 > 9i)) {
                let _e522 = view_2;
                param_210 = _e522;
                param_211 = vec3<f32>(0f, 0f, 0f);
                param_212 = vec3<f32>(0f, 0f, 0f);
                param_213 = 1f;
                param_214 = vec3<f32>(0f, 0f, 0f);
                param_215 = vec3<f32>(0f, 0f, 0f);
                param_216 = vec3<f32>(0f, 0f, 0f);
                param_217 = 1f;
                let _e523 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
                local_22 = _e523;
            } else {
                local_22 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e524 = local_22;
            local_21 = _e524;
        }
        let _e525 = local_21;
        pixel = _e525;
        return;
    }
    let _e526 = albedo_1;
    let _e527 = coord_1;
    let _e528 = textureSample(atlasTexture, atlasSampler, _e527);
    base_6 = (_e526 * _e528);
    let _e530 = surfaceNormal_1;
    n_16 = normalize(_e530);
    let _e533 = unnamed_1.sun;
    let _e535 = ray_1;
    h_4 = normalize((_e533.xyz - _e535));
    let _e538 = base_6;
    rgb = _e538.xyz;
    let _e540 = world_1;
    let _e541 = dpdx(_e540);
    let _e542 = world_1;
    let _e543 = dpdy(_e542);
    let _e545 = gl_FragCoord_1[2u];
    let _e546 = dpdx(_e545);
    let _e548 = gl_FragCoord_1[2u];
    let _e549 = dpdy(_e548);
    let _e551 = n_16;
    param_218 = _e551;
    param_219 = _e541;
    param_220 = _e543;
    param_221 = vec2<f32>(_e546, _e549);
    let _e552 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_218), (&param_219), (&param_220), (&param_221));
    shadow_2 = _e552;
    let _e553 = n_16;
    let _e555 = unnamed_1.sun;
    daylight = max(0f, dot(_e553, _e555.xyz));
    let _e559 = view_2;
    if (_e559 != 0i) {
        let _e562 = n_16[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e562))));
        let _e567 = rgb;
        param_222 = _e567;
        let _e568 = srgbToLinear_u0028_vf3_u003b((&param_222));
        let _e569 = rgb;
        let _e571 = daylight;
        let _e573 = shadow_2;
        param_223 = clamp((((_e569 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e571) * _e573), vec3(0f), vec3(1f));
        let _e578 = srgbToLinear_u0028_vf3_u003b((&param_223));
        let _e579 = rgb;
        let _e580 = skyTerm;
        param_224 = clamp((_e579 * _e580), vec3(0f), vec3(1f));
        let _e585 = srgbToLinear_u0028_vf3_u003b((&param_224));
        let _e586 = view_2;
        param_225 = _e586;
        param_226 = _e568;
        let _e587 = n_16;
        param_227 = _e587;
        param_228 = 1f;
        param_229 = _e578;
        param_230 = _e585;
        param_231 = vec3<f32>(0f, 0f, 0f);
        let _e588 = shadow_2;
        param_232 = _e588;
        let _e589 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230), (&param_231), (&param_232));
        pixel = _e589;
        return;
    }
    let _e592 = unnamed_1.camera[3u];
    time_3 = _e592;
    let _e593 = world_1;
    let _e596 = world_1[1u];
    plane_13 = (_e593.xz + (vec2<f32>(0.371f, 1.033f) * _e596));
    let _e599 = plane_13;
    param_233 = floor((_e599 * 24f));
    let _e602 = hash21_u0028_vf2_u003b((&param_233));
    detail = (_e602 - 0.5f);
    let _e604 = plane_13;
    param_234 = (_e604 * 2.4f);
    let _e606 = noise2_u0028_vf2_u003b((&param_234));
    mottling = (_e606 - 0.5f);
    let _e608 = detail;
    let _e611 = mottling;
    local_23 = ((1f + (0.094f * _e608)) + (0.115f * _e611));
    let _e614 = world_1;
    let _e616 = unnamed_1.drawFlash;
    flashDist = length((_e614 - _e616.xyz));
    let _e622 = unnamed_1.drawFlash[3u];
    let _e623 = flashDist;
    let _e624 = flashDist;
    heat = (_e622 / (1f + ((_e623 * _e624) * 0.11f)));
    let _e629 = kind;
    if (_e629 == 2f) {
        let _e631 = world_1;
        p_14 = _e631.xz;
        let _e633 = p_14;
        let _e635 = time_3;
        let _e637 = time_3;
        param_235 = ((_e633 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e635 * 0.55f), (_e637 * 0.87f)));
        let _e641 = noise2_u0028_vf2_u003b((&param_235));
        wave_1 = _e641;
        let _e643 = p_14[1u];
        let _e646 = p_14[0u];
        let _e649 = time_3;
        swell = sin((((_e643 * 5f) + (_e646 * 2.1f)) + (_e649 * 2.4f)));
        let _e653 = swell;
        let _e655 = wave_1;
        let _e659 = wave_1;
        let _e662 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e653) + (0.14f * (_e655 - 0.5f))), 1f, ((0.21f * (_e659 - 0.5f)) + (0.038f * _e662))));
        let _e667 = ray_1;
        let _e668 = wn;
        r_4 = reflect(_e667, _e668);
        let _e670 = wn;
        let _e671 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e670, -(_e671)), 0f, 1f)), 3f)));
        let _e679 = r_4;
        let _e681 = unnamed_1.sun;
        glint = pow(max(dot(_e679, _e681.xyz), 0f), 138f);
        let _e686 = rgb;
        let _e687 = wave_1;
        let _e692 = unnamed_1.fog;
        let _e695 = r_4[1u];
        let _e700 = fresnel;
        c_10 = mix((_e686 * (0.63f + (_e687 * 0.17f))), mix(_e692.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e695 * 1.9f), 0f, 1f))), vec3(_e700));
        let _e703 = c_10;
        let _e704 = shadow_2;
        let _e708 = glint;
        let _e710 = light_6;
        let _e715 = shadow_2;
        c_10 = ((_e703 * (0.55f + (0.45f * _e704))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e708 * 2.1f) + (0.22f * pow(_e710, 9f)))) * _e715));
    } else {
        let _e718 = kind;
        if (_e718 == 3f) {
            let _e720 = rgb;
            c_10 = ((_e720 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e723 = kind;
            if (_e723 == 5f) {
                let _e725 = rgb;
                let _e726 = shadow_2;
                let _e730 = heat;
                c_10 = ((_e725 * (0.76f + (0.24f * _e726))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e730) * 0.93f));
            } else {
                let _e734 = kind;
                if (_e734 == 6f) {
                    let _e736 = plane_13;
                    param_236 = (_e736 * vec2<f32>(3f, 29f));
                    let _e738 = noise2_u0028_vf2_u003b((&param_236));
                    let _e741 = local_23;
                    local_23 = (_e741 + (0.13f * (_e738 - 0.5f)));
                }
                let _e744 = n_16[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e744))));
                let _e750 = world_1[1u];
                let _e754 = ambient_2;
                ambient_2 = (_e754 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e750))));
                let _e756 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e756);
                let _e758 = kind;
                if (_e758 == 1f) {
                    let _e760 = light_6;
                    let _e763 = direct_2;
                    direct_2 = (_e763 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e760, 3.5f)));
                    let _e765 = ambient_2;
                    ambient_2 = (_e765 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e767 = ray_1;
                let _e769 = n_16;
                let _e773 = dist_1;
                let _e777 = ambient_2;
                ambient_2 = (_e777 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e767), _e769), 0f)) * (1f - smoothstep(1f, 8f, _e773))));
                let _e779 = rgb;
                let _e780 = ambient_2;
                let _e781 = shadow_2;
                let _e782 = direct_2;
                let _e786 = local_23;
                c_10 = ((_e779 * (_e780 + (_e782 * _e781))) * _e786);
                let _e788 = kind;
                let _e789 = (_e788 == 4f);
                phi_6689_ = _e789;
                if _e789 {
                    let _e791 = n_16[1u];
                    phi_6689_ = (_e791 > 0.8f);
                }
                let _e794 = phi_6689_;
                if _e794 {
                    let _e795 = world_1;
                    param_237 = (_e795.xz * 0.54f);
                    let _e798 = noise2_u0028_vf2_u003b((&param_237));
                    let _e799 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e798 + (_e799 * 0.16f)));
                    let _e803 = n_16;
                    let _e804 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e803, _e804)))), 3f);
                    let _e810 = wet_1;
                    let _e813 = c_10;
                    c_10 = (_e813 * (1f - (0.23f * _e810)));
                    let _e815 = wet_1;
                    let _e817 = sheen;
                    let _e819 = detail;
                    let _e823 = c_10;
                    c_10 = (_e823 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e815) * _e817) * (0.75f + (_e819 * 0.32f))));
                    let _e825 = shadow_2;
                    let _e827 = n_16;
                    let _e828 = h_4;
                    let _e830 = mottling;
                    let _e836 = wet_1;
                    let _e840 = c_10;
                    c_10 = (_e840 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e825) * pow(max((dot(_e827, _e828) + (0.022f * _e830)), 0f), 74f)) * (0.1f + (0.64f * _e836))));
                }
                let _e842 = heat;
                let _e843 = rgb;
                let _e847 = c_10;
                c_10 = (_e847 + (((_e843 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e842) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e849 = shadow_2;
                let _e851 = ray_1;
                let _e852 = n_16;
                let _e859 = light_6;
                let _e861 = c_10;
                c_10 = (_e861 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e849) * pow(max((1f - abs(dot(_e851, _e852))), 0f), 3f)) * _e859));
            }
        }
    }
    let _e865 = unnamed_1.fog[3u];
    let _e867 = dist_1;
    let _e872 = world_1[1u];
    air_1 = (1f - exp(((-(_e865) * max(0f, (_e867 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e872 * 0.05f)), 0f, 1f))))));
    let _e881 = light_6;
    param_238 = _e881;
    let _e882 = hazeColor_u0028_f1_u003b((&param_238));
    airColor_1 = _e882;
    let _e883 = c_10;
    let _e884 = airColor_1;
    let _e885 = air_1;
    c_10 = mix(_e883, _e884, vec3(_e885));
    let _e888 = light_6;
    param_239 = _e888;
    let _e889 = hazeGlow_u0028_f1_u003b((&param_239));
    let _e890 = air_1;
    let _e893 = c_10;
    c_10 = (_e893 + (_e889 * (_e890 + 0.055f)));
    let _e895 = c_10;
    param_240 = _e895;
    let _e896 = ndc_8;
    param_241 = _e896;
    let _e897 = grade_u0028_vf3_u003b_vf2_u003b((&param_240), (&param_241));
    let _e899 = base_6[3u];
    let _e900 = softEdge_u0028_();
    pixel = vec4<f32>(_e897.x, _e897.y, _e897.z, (_e899 * _e900));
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
