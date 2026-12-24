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
    drawScatter: vec4<f32>,
    drawFiber: vec4<f32>,
    drawLayers: vec4<f32>,
}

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
    snowTracks: array<vec4<f32>, 2>,
    liveProbes: array<vec4<f32>, 13>,
}

@id(11) override NO_SCATTER: bool = false;
@id(12) override NO_FIBER: bool = false;
@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(13) override NO_SMOKE_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(14) override NO_LIVE_REFLECTIONS: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;

var<private> lightDepth: f32;
var<private> shadowOffset: vec3<f32>;
var<private> smokeBall: vec4<f32>;
var<private> snowCover: f32;
var<private> mapRegion_1: vec4<f32>;
var<private> coord_1: vec4<f32>;
var<private> gl_FrontFacing_1: bool;
@group(1) @binding(0)
var<uniform> unnamed: MantisDraw;
var<private> albedo_1: vec4<f32>;
@group(2) @binding(0)
var baseMapTexture: texture_2d<f32>;
@group(2) @binding(1)
var baseMapSampler: sampler;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed_1: LocalLighting;
@group(2) @binding(18)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(19)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> world_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
var<private> shadowCoord_1: vec3<f32>;
var<private> surfaceNormal_1: vec3<f32>;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
@group(2) @binding(6)
var environmentMapTexture: texture_2d<f32>;
@group(2) @binding(7)
var environmentMapSampler: sampler;
@group(2) @binding(26)
var previousDepthTexture: texture_2d<f32>;
@group(2) @binding(27)
var previousDepthSampler: sampler;
@group(2) @binding(24)
var reflectionHistoryTexture: texture_2d<f32>;
@group(2) @binding(25)
var reflectionHistorySampler: sampler;
var<private> surfaceMode: vec4<f32>;
@group(2) @binding(22)
var ambientOcclusionTexture: texture_2d<f32>;
@group(2) @binding(23)
var ambientOcclusionSampler: sampler;
var<private> lightmapCoord_1: vec3<f32>;
@group(2) @binding(20)
var refractionColorTexture: texture_2d<f32>;
@group(2) @binding(21)
var refractionColorSampler: sampler;
@group(2) @binding(10)
var normalMapTexture: texture_2d<f32>;
@group(2) @binding(11)
var normalMapSampler: sampler;
@group(2) @binding(12)
var metalRoughMapTexture: texture_2d<f32>;
@group(2) @binding(13)
var metalRoughMapSampler: sampler;
@group(2) @binding(14)
var occlusionMapTexture: texture_2d<f32>;
@group(2) @binding(15)
var occlusionMapSampler: sampler;
@group(2) @binding(16)
var emissiveMapTexture: texture_2d<f32>;
@group(2) @binding(17)
var emissiveMapSampler: sampler;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> pixel: vec4<f32>;
var<private> pointSource_1: vec4<f32>;

fn softEdge_u0028_() -> f32 {
    var reach: f32;
    var ndc: vec2<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var behind: vec3<f32>;
    var gap: f32;
    var local: f32;

    let _e333 = screenPosition[3u];
    reach = _e333;
    let _e334 = reach;
    if (_e334 <= 0f) {
        return 1f;
    }
    let _e336 = screenPosition;
    let _e339 = screenPosition[2u];
    ndc = (_e336.xy / vec2(_e339));
    let _e342 = ndc;
    uv = ((_e342 * 0.5f) + vec2(0.5f));
    let _e347 = uv[1u];
    uv[1u] = (1f - _e347);
    let _e350 = uv;
    let _e351 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e350, 0f);
    d = _e351.x;
    let _e353 = d;
    if (_e353 <= 0f) {
        return 1f;
    }
    let _e356 = unnamed_1.cameraInverse;
    let _e357 = ndc;
    let _e358 = d;
    hit = (_e356 * vec4<f32>(_e357.x, _e357.y, _e358, 1f));
    let _e364 = hit[3u];
    let _e365 = hit;
    let _e368 = (_e365.xyz / vec3(_e364));
    hit[0u] = _e368.x;
    hit[1u] = _e368.y;
    hit[2u] = _e368.z;
    let _e375 = hit;
    let _e377 = world_1;
    behind = (_e375.xyz - _e377);
    let _e379 = behind;
    let _e380 = world_1;
    let _e382 = unnamed.camera;
    if (dot(_e379, (_e380 - _e382.xyz)) > 0f) {
        let _e387 = behind;
        local = length(_e387);
    } else {
        local = 0f;
    }
    let _e389 = local;
    gap = _e389;
    let _e390 = reach;
    let _e391 = gap;
    return smoothstep(0f, _e390, _e391);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e325 = mapRegion_1[3u];
    return ((i32(_e325) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e325 = (*c);
    (*c) = clamp(_e325, vec3(0f), vec3(1f));
    let _e329 = (*c);
    let _e334 = (*c);
    let _e336 = (*c);
    return select(((pow(_e329, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e334 * 12.92f), (_e336 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e325 = (*c_1);
    let _e331 = (*c_1);
    let _e334 = (*c_1);
    return select(pow(((_e325 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e331 / vec3(12.92f)), (_e334 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b(n: ptr<function, vec3<f32>>, v: ptr<function, vec3<f32>>, roughness: ptr<function, f32>) -> vec3<f32> {
    var size: vec2<f32>;
    var uv_1: vec2<f32>;
    var ray: vec3<f32>;
    var entry: vec4<f32>;
    var exitClip: vec4<f32>;
    var screenShift: vec2<f32>;
    var limit: vec2<f32>;
    var c_2: vec3<f32>;
    var blurTexels: f32;
    var step_: vec2<f32>;
    var local_1: vec3<f32>;
    var param: vec3<f32>;
    var phi_8651_: bool;

    let _e339 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e339));
    let _e342 = gl_FragCoord_1;
    let _e344 = size;
    uv_1 = (_e342.xy / _e344);
    let _e347 = surfaceMode[3u];
    if (_e347 > 0f) {
        let _e349 = (*v);
        let _e351 = (*n);
        let _e353 = surfaceMode[2u];
        ray = refract(-(_e349), _e351, (1f / max(_e353, 1f)));
        let _e358 = unnamed_1.cameraViewProjection;
        let _e359 = world_1;
        entry = (_e358 * vec4<f32>(_e359.x, _e359.y, _e359.z, 1f));
        let _e366 = unnamed_1.cameraViewProjection;
        let _e367 = world_1;
        let _e368 = ray;
        let _e370 = surfaceMode[3u];
        let _e372 = (_e367 + (_e368 * _e370));
        exitClip = (_e366 * vec4<f32>(_e372.x, _e372.y, _e372.z, 1f));
        let _e379 = entry[3u];
        let _e380 = (_e379 > 0f);
        phi_8651_ = _e380;
        if _e380 {
            let _e382 = exitClip[3u];
            phi_8651_ = (_e382 > 0f);
        }
        let _e385 = phi_8651_;
        if _e385 {
            let _e386 = exitClip;
            let _e389 = exitClip[3u];
            let _e392 = entry;
            let _e395 = entry[3u];
            screenShift = (((_e386.xy / vec2(_e389)) - (_e392.xy / vec2(_e395))) * 0.5f);
            let _e401 = screenShift[1u];
            screenShift[1u] = -(_e401);
            let _e404 = screenShift;
            let _e405 = uv_1;
            uv_1 = (_e405 + _e404);
        }
    }
    let _e407 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e407));
    let _e412 = uv_1;
    let _e413 = size;
    let _e416 = limit;
    let _e418 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e412, (vec2(0.5f) / _e413), _e416));
    c_2 = _e418.xyz;
    let _e420 = (*roughness);
    let _e421 = (*roughness);
    let _e425 = size[1u];
    blurTexels = (((_e420 * _e421) * 0.02f) * _e425);
    let _e427 = blurTexels;
    if (_e427 >= 1f) {
        let _e429 = blurTexels;
        let _e430 = size;
        step_ = (vec2(_e429) / _e430);
        let _e433 = uv_1;
        let _e435 = step_[0u];
        let _e437 = step_[1u];
        let _e440 = size;
        let _e443 = limit;
        let _e445 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e433 + vec2<f32>(_e435, _e437)), (vec2(0.5f) / _e440), _e443));
        let _e447 = c_2;
        c_2 = (_e447 + _e445.xyz);
        let _e449 = uv_1;
        let _e451 = step_[0u];
        let _e454 = step_[1u];
        let _e457 = size;
        let _e460 = limit;
        let _e462 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e449 + vec2<f32>(-(_e451), _e454)), (vec2(0.5f) / _e457), _e460));
        let _e464 = c_2;
        c_2 = (_e464 + _e462.xyz);
        let _e466 = uv_1;
        let _e468 = step_[0u];
        let _e470 = step_[1u];
        let _e474 = size;
        let _e477 = limit;
        let _e479 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e466 + vec2<f32>(_e468, -(_e470))), (vec2(0.5f) / _e474), _e477));
        let _e481 = c_2;
        c_2 = (_e481 + _e479.xyz);
        let _e483 = uv_1;
        let _e484 = step_;
        let _e486 = size;
        let _e489 = limit;
        let _e491 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e483 - _e484), (vec2(0.5f) / _e486), _e489));
        let _e493 = c_2;
        c_2 = (_e493 + _e491.xyz);
        let _e495 = c_2;
        c_2 = (_e495 * 0.2f);
    }
    let _e498 = surfaceMode[1u];
    if (_e498 > 0.5f) {
        let _e500 = c_2;
        local_1 = _e500;
    } else {
        let _e501 = c_2;
        param = _e501;
        let _e502 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e502;
    }
    let _e503 = local_1;
    return _e503;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e327 = unnamed_1.hazeColors[1i];
    let _e329 = (*light);
    let _e332 = (*light);
    return (_e327.xyz * ((0.42f * pow(_e329, 38f)) + (0.29f * pow(_e332, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e328 = unnamed.sun;
    let _e331 = unnamed.sun;
    if (dot(_e328.xyz, _e331.xyz) > 0.00000000000000000001f) {
        let _e335 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e335, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e339 = local_2;
    away = _e339;
    let _e341 = unnamed.fog;
    let _e345 = unnamed_1.hazeColors[0i];
    let _e347 = away;
    return mix(_e341.xyz, _e345.xyz, vec3(_e347));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: f32;
    var param_3: vec3<f32>;

    let _e335 = unnamed.fog[3u];
    if (_e335 <= 0f) {
        let _e337 = (*c_3);
        return _e337;
    }
    let _e338 = world_1;
    let _e340 = unnamed.camera;
    path = (_e338 - _e340.xyz);
    let _e343 = path;
    dist = length(_e343);
    let _e345 = path;
    let _e346 = dist;
    let _e351 = unnamed.sun;
    light_2 = max(0f, dot((_e345 / vec3(max(_e346, 0.001f))), _e351.xyz));
    let _e357 = unnamed.fog[3u];
    let _e359 = dist;
    let _e364 = world_1[1u];
    air = (1f - exp(((-(_e357) * max(0f, (_e359 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e364 * 0.05f)), 0f, 1f))))));
    let _e373 = light_2;
    param_1 = _e373;
    let _e374 = hazeColor_u0028_f1_u003b((&param_1));
    let _e375 = light_2;
    param_2 = _e375;
    let _e376 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e374 + _e376);
    let _e378 = (*c_3);
    let _e379 = airColor;
    param_3 = _e379;
    let _e380 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e381 = air;
    return mix(_e378, _e380, vec3(_e381));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e328 = unnamed_1.bakedLight[0i];
    let _e331 = (*x);
    let _e332 = (*y);
    let _e335 = textureLoad(environmentMapTexture, (vec2<i32>(_e328.xy) + vec2<i32>(_e331, _e332)), 0i);
    return _e335;
}

fn nearestProbe_u0028_vf3_u003b(n_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var count: vec3<i32>;
    var cell: vec3<f32>;
    var last: vec3<f32>;
    var beyond: vec3<f32>;
    var at: vec3<i32>;
    var columns: i32;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var param_4: i32;
    var param_5: i32;
    var across: vec4<f32>;
    var light_3: vec3<f32>;
    var param_6: i32;
    var param_7: i32;
    var param_8: i32;
    var param_9: i32;
    var param_10: i32;
    var param_11: i32;
    var param_12: vec3<f32>;
    var phi_5078_: bool;
    var phi_5085_: bool;

    let _e347 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e347.xyz);
    phi_5078_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e354 = unnamed_1.bakedLight[0i][2u];
        phi_5078_ = (_e354 < 0.5f);
    }
    let _e357 = phi_5078_;
    phi_5085_ = _e357;
    if !(_e357) {
        let _e360 = count[0u];
        phi_5085_ = (_e360 < 1i);
    }
    let _e363 = phi_5085_;
    if _e363 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e364 = world_1;
    let _e367 = unnamed_1.bakedLight[1i];
    let _e372 = unnamed_1.bakedLight[2i];
    cell = ((_e364 - _e367.xyz) / _e372.xyz);
    let _e375 = count;
    last = vec3<f32>((_e375 - vec3(1i)));
    let _e379 = cell;
    let _e381 = cell;
    let _e382 = last;
    beyond = max(-(_e379), (_e381 - _e382));
    let _e386 = beyond[0u];
    let _e388 = beyond[1u];
    let _e390 = beyond[2u];
    if (max(_e386, max(_e388, _e390)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e394 = cell;
    let _e398 = last;
    at = vec3<i32>(clamp(floor((_e394 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e398));
    let _e404 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e404) / 8i);
    let _e408 = at[2u];
    let _e410 = count[1u];
    let _e413 = at[1u];
    let _e416 = count[0u];
    let _e419 = at[0u];
    index = ((((_e408 * _e410) + _e413) * _e416) + _e419);
    let _e421 = index;
    let _e422 = columns;
    x_1 = ((_e421 - (i32(floor((f32(_e421) / f32(_e422)))) * _e422)) * 8i);
    let _e434 = unnamed_1.bakedLight[1i][3u];
    let _e436 = index;
    let _e437 = columns;
    y_1 = (i32(_e434) + ((_e436 / _e437) * 9i));
    let _e441 = x_1;
    param_4 = (_e441 + 3i);
    let _e443 = y_1;
    param_5 = _e443;
    let _e444 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e444.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e447 = (*n_1);
    across = vec4<f32>(1f, _e447.x, _e447.y, _e447.z);
    let _e452 = x_1;
    param_6 = _e452;
    let _e453 = y_1;
    param_7 = _e453;
    let _e454 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e455 = across;
    let _e457 = x_1;
    param_8 = (_e457 + 1i);
    let _e459 = y_1;
    param_9 = _e459;
    let _e460 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e461 = across;
    let _e463 = x_1;
    param_10 = (_e463 + 2i);
    let _e465 = y_1;
    param_11 = _e465;
    let _e466 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e467 = across;
    light_3 = vec3<f32>(dot(_e454, _e455), dot(_e460, _e461), dot(_e466, _e467));
    let _e470 = light_3;
    let _e474 = unnamed_1.skyLight[1i];
    let _e479 = unnamed.sun[3u];
    param_12 = ((max(_e470, vec3<f32>(0f, 0f, 0f)) * _e474.xyz) * _e479);
    let _e481 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e481;
}

fn debugDraw_u0028_() -> i32 {
    let _e325 = mapRegion_1[3u];
    return (i32(_e325) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_13: vec3<f32>;
    var id: u32;
    var param_14: vec3<f32>;
    var param_15: vec3<f32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e339 = (*view);
    if (_e339 == 1i) {
        let _e341 = (*base);
        param_13 = _e341;
        let _e342 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e342;
    } else {
        let _e343 = (*view);
        if (_e343 == 2i) {
            let _e345 = (*n_2);
            c_4 = clamp(((_e345 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e352 = (*view);
            if (_e352 == 3i) {
                let _e354 = (*roughness_1);
                c_4 = vec3(_e354);
            } else {
                let _e356 = (*view);
                if (_e356 == 4i) {
                    let _e358 = world_1;
                    let _e360 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e358, _e360.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e369 = (*view);
                    if (_e369 == 5i) {
                        let _e371 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e371 + 1i)) * 10368889u) & 16777215u);
                        let _e376 = id;
                        let _e380 = id;
                        let _e385 = id;
                        c_4 = (vec3<f32>(f32((_e376 >> u32(16i))), f32(((_e380 >> u32(8i)) & 255u)), f32((_e385 & 255u))) / vec3(255f));
                    } else {
                        let _e391 = (*view);
                        if (_e391 == 6i) {
                            let _e393 = (*direct);
                            param_14 = _e393;
                            let _e394 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e394;
                        } else {
                            let _e395 = (*view);
                            if (_e395 == 7i) {
                                let _e397 = (*indirect);
                                param_15 = _e397;
                                let _e398 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e398;
                            } else {
                                let _e399 = (*view);
                                if (_e399 == 8i) {
                                    let _e401 = (*reflection);
                                    param_16 = _e401;
                                    let _e402 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e402;
                                } else {
                                    let _e403 = (*view);
                                    if (_e403 == 9i) {
                                        let _e405 = (*shadow);
                                        c_4 = vec3(_e405);
                                    } else {
                                        let _e407 = (*view);
                                        if (_e407 == 12i) {
                                            let _e409 = (*n_2);
                                            param_17 = _e409;
                                            let _e410 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e410;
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
    let _e411 = c_4;
    return vec4<f32>(_e411.x, _e411.y, _e411.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e330 = unnamed_1.rainMap[2i][1u];
    side = i32(_e330);
    let _e332 = side;
    let _e334 = (*at_1);
    (*at_1) = (_e334 & vec2((_e332 - 1i)));
    let _e337 = (*layer);
    let _e338 = side;
    let _e344 = (*at_1)[0u];
    let _e349 = (*at_1)[1u];
    let _e351 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e337 * (_e338 >> u32(2i)))) + (_e344 >> u32(2i))), _e349), 0i);
    let _e353 = (*at_1)[0u];
    let _e354 = (_e353 & 3i);
    return select(select(select(_e351[0i], _e351[1i], (1i == _e354)), _e351[2i], (2i == _e354)), _e351[3i], (3i == _e354));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, n_3: ptr<function, vec3<f32>>, layer_1: ptr<function, i32>) -> f32 {
    var local_3: f32;
    var window: vec4<f32>;
    var at_2: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var above: vec4<f32>;
    var param_18: vec2<i32>;
    var param_19: i32;
    var param_20: vec2<i32>;
    var param_21: i32;
    var param_22: vec2<i32>;
    var param_23: i32;
    var param_24: vec2<i32>;
    var param_25: i32;
    var covered: vec4<f32>;
    var phi_3316_: bool;

    let _e345 = (*layer_1);
    if (_e345 == 0i) {
        let _e350 = unnamed_1.rainMap[2i][2u];
        local_3 = _e350;
    } else {
        let _e354 = unnamed_1.rainMap[2i][3u];
        local_3 = _e354;
    }
    let _e355 = local_3;
    if (_e355 < 0.5f) {
        return 0f;
    }
    let _e357 = (*layer_1);
    let _e360 = unnamed_1.rainMap[_e357];
    window = _e360;
    let _e361 = (*p);
    let _e363 = window;
    let _e366 = (*p)[1u];
    let _e372 = unnamed_1.rainMap[2i][0u];
    let _e375 = (*n_3);
    at_2 = ((((_e361.xz + (_e363.zw * _e366)) / vec2(_e372)) + (_e375.xz * 1.5f)) - vec2(0.5f));
    let _e382 = (*p)[1u];
    let _e386 = unnamed_1.rainMap[2i][0u];
    let _e389 = (*n_3)[1u];
    height = (_e382 + ((1.5f * _e386) * _e389));
    let _e392 = at_2;
    first = floor(_e392);
    let _e394 = first;
    let _e395 = window;
    inside = (_e394 - _e395.xy);
    let _e398 = inside;
    let _e400 = any((_e398 < vec2<f32>(0f, 0f)));
    phi_3316_ = _e400;
    if !(_e400) {
        let _e402 = inside;
        let _e406 = unnamed_1.rainMap[2i][1u];
        phi_3316_ = any((_e402 >= vec2((_e406 - 1f))));
    }
    let _e412 = phi_3316_;
    if _e412 {
        return 0f;
    }
    let _e413 = first;
    texel = vec2<i32>(_e413);
    let _e415 = at_2;
    let _e416 = first;
    f = (_e415 - _e416);
    let _e418 = texel;
    param_18 = _e418;
    let _e419 = (*layer_1);
    param_19 = _e419;
    let _e420 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e421 = texel;
    param_20 = (_e421 + vec2<i32>(1i, 0i));
    let _e423 = (*layer_1);
    param_21 = _e423;
    let _e424 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e425 = texel;
    param_22 = (_e425 + vec2<i32>(0i, 1i));
    let _e427 = (*layer_1);
    param_23 = _e427;
    let _e428 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e429 = texel;
    param_24 = (_e429 + vec2<i32>(1i, 1i));
    let _e431 = (*layer_1);
    param_25 = _e431;
    let _e432 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e420, _e424, _e428, _e432);
    let _e434 = above;
    let _e435 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e434 > vec4(_e435)));
    let _e440 = covered[0u];
    let _e442 = covered[1u];
    let _e444 = f[0u];
    let _e447 = covered[2u];
    let _e449 = covered[3u];
    let _e451 = f[0u];
    let _e454 = f[1u];
    return mix(mix(_e440, _e442, _e444), mix(_e447, _e449, _e451), _e454);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e328 = (*v_1);
    let _e329 = (*v_1);
    length2_ = dot(_e328, _e329);
    let _e331 = length2_;
    if (_e331 > 0.00000000000000000001f) {
        let _e333 = (*v_1);
        let _e334 = length2_;
        local_4 = (_e333 * inverseSqrt(_e334));
    } else {
        let _e337 = (*fallback);
        local_4 = _e337;
    }
    let _e338 = local_4;
    return _e338;
}

fn shelterCover_u0028_vf3_u003b(p_1: ptr<function, vec3<f32>>) -> f32 {
    var count_1: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e338 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e338);
    let _e342 = unnamed_1.weatherData[2i];
    let _e347 = unnamed_1.weatherData[3i][3u];
    slant = (_e342.xy / vec2(max(_e347, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e351 = i;
        if (_e351 < 8i) {
            let _e353 = i;
            let _e354 = count_1;
            if (_e353 >= _e354) {
                break;
            }
            let _e356 = i;
            let _e361 = unnamed_1.weatherData[(4i + (2i * _e356))];
            lo = _e361.xyz;
            let _e363 = i;
            let _e368 = unnamed_1.weatherData[(5i + (2i * _e363))];
            hi = _e368.xyz;
            let _e371 = lo[1u];
            let _e373 = (*p_1)[1u];
            h = (_e371 - _e373);
            let _e375 = h;
            if (_e375 < 0f) {
                continue;
            }
            let _e377 = (*p_1);
            let _e379 = slant;
            let _e380 = h;
            q = (_e377.xz - (_e379 * _e380));
            let _e384 = q[0u];
            let _e386 = lo[0u];
            let _e389 = hi[0u];
            let _e391 = q[0u];
            let _e395 = q[1u];
            let _e397 = lo[2u];
            let _e400 = hi[2u];
            let _e402 = q[1u];
            inside_1 = min(min((_e384 - _e386), (_e389 - _e391)), min((_e395 - _e397), (_e400 - _e402)));
            let _e406 = h;
            edge = (0.08f + (0.03f * _e406));
            let _e409 = cover;
            let _e410 = edge;
            let _e412 = edge;
            let _e413 = inside_1;
            cover = max(_e409, smoothstep(-(_e410), _e412, _e413));
            continue;
        } else {
            break;
        }
        continuing {
            let _e416 = i;
            i = (_e416 + 1i);
        }
    }
    let _e418 = cover;
    return _e418;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_1: f32;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: i32;
    var open: f32;

    let _e340 = unnamed_1.weatherData[1i][2u];
    flash = _e340;
    let _e341 = flash;
    if (NO_WEATHER || (_e341 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e344 = world_1;
    param_26 = _e344;
    let _e345 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e346 = surfaceNormal_1;
    param_27 = _e346;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e347 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e348 = world_1;
    param_29 = _e348;
    param_30 = _e347;
    param_31 = 0i;
    let _e349 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e345, _e349);
    let _e351 = cover_1;
    open = (1f - (0.75f * _e351));
    let _e354 = flash;
    let _e355 = open;
    let _e359 = unnamed_1.weatherData[3i];
    let _e362 = (*base_1);
    let _e364 = (*metallic);
    let _e367 = (*ao);
    let _e370 = (*n_4)[1u];
    return (((((_e359.xyz * (_e354 * _e355)) * _e362) * (1f - _e364)) * _e367) * (0.35f + (0.65f * max(_e370, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e326 = (*uv_2);
    let _e327 = (*pitch);
    let _e332 = (*pitch);
    return ((vec2(1f) + (_e326 * (_e327 - 2f))) / vec2(_e332));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4135_: bool;

    let _e326 = (*ray_1);
    a = abs(_e326);
    let _e329 = a[0u];
    let _e331 = a[1u];
    let _e332 = (_e329 >= _e331);
    phi_4135_ = _e332;
    if _e332 {
        let _e334 = a[0u];
        let _e336 = a[2u];
        phi_4135_ = (_e334 >= _e336);
    }
    let _e339 = phi_4135_;
    if _e339 {
        let _e341 = (*ray_1)[0u];
        return select(1i, 0i, (_e341 >= 0f));
    }
    let _e345 = a[1u];
    let _e347 = a[2u];
    if (_e345 >= _e347) {
        let _e350 = (*ray_1)[1u];
        return select(3i, 2i, (_e350 >= 0f));
    }
    let _e354 = (*ray_1)[2u];
    return select(5i, 4i, (_e354 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_32: vec3<f32>;
    var st: vec2<f32>;
    var local_5: f32;
    var local_6: f32;
    var local_7: f32;
    var param_33: vec2<f32>;
    var param_34: f32;

    let _e334 = (*d_1);
    param_32 = _e334;
    let _e335 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e335;
    let _e336 = face;
    if (_e336 < 2i) {
        let _e338 = face;
        if (_e338 == 0i) {
            let _e341 = (*d_1)[2u];
            local_5 = -(_e341);
        } else {
            let _e344 = (*d_1)[2u];
            local_5 = _e344;
        }
        let _e345 = local_5;
        let _e347 = (*d_1)[1u];
        let _e351 = (*d_1)[0u];
        st = (vec2<f32>(_e345, -(_e347)) / vec2(abs(_e351)));
    } else {
        let _e355 = face;
        if (_e355 < 4i) {
            let _e358 = (*d_1)[0u];
            let _e359 = face;
            if (_e359 == 2i) {
                let _e362 = (*d_1)[2u];
                local_6 = _e362;
            } else {
                let _e364 = (*d_1)[2u];
                local_6 = -(_e364);
            }
            let _e366 = local_6;
            let _e369 = (*d_1)[1u];
            st = (vec2<f32>(_e358, _e366) / vec2(abs(_e369)));
        } else {
            let _e373 = face;
            if (_e373 == 4i) {
                let _e376 = (*d_1)[0u];
                local_7 = _e376;
            } else {
                let _e378 = (*d_1)[0u];
                local_7 = -(_e378);
            }
            let _e380 = local_7;
            let _e382 = (*d_1)[1u];
            let _e386 = (*d_1)[2u];
            st = (vec2<f32>(_e380, -(_e382)) / vec2(abs(_e386)));
        }
    }
    let _e390 = face;
    let _e393 = st;
    param_33 = ((_e393 * 0.5f) + vec2(0.5f));
    let _e397 = (*pitch_1);
    param_34 = _e397;
    let _e398 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e390), 0f) + _e398);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e334 = (*area)[2u];
    side_1 = _e334;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e335 = i_1;
        let _e336 = (*level);
        if (_e335 < _e336) {
            let _e338 = side_1;
            let _e340 = firstRow;
            firstRow = (_e340 + (_e338 + 2f));
            let _e342 = side_1;
            side_1 = max((0.5f * _e342), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e345 = i_1;
            i_1 = (_e345 + 1i);
        }
    }
    let _e347 = side_1;
    let _e349 = (*d_2);
    param_35 = _e349;
    param_36 = (_e347 + 2f);
    let _e350 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    let _e351 = side_1;
    at_3 = (_e350 * (_e351 + 2f));
    let _e354 = (*area);
    let _e357 = at_3[0u];
    let _e359 = at_3[1u];
    let _e360 = firstRow;
    let _e364 = textureDimensions(environmentMapTexture, 0i);
    let _e368 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e354.xy + vec2<f32>(_e357, (_e359 + _e360))) / vec2<f32>(vec2<i32>(_e364))), 0f);
    return _e368;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_5: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_2: i32;
    var i_2: i32;
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var area_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var w: f32;
    var local_8: f32;
    var from_: vec3<f32>;
    var start: vec3<f32>;
    var away_1: f32;
    var side_2: vec3<f32>;
    var across_1: vec3<f32>;
    var rayBend: f32;
    var rayArc: f32;
    var steps: i32;
    var open_1: bool;
    var param_37: vec4<f32>;
    var param_38: vec3<f32>;
    var param_39: i32;
    var rayHidden: bool;
    var last_1: f32;
    var hit_1: f32;
    var texel_1: f32;
    var edge_1: f32;
    var gap_1: f32;
    var edgeFar: f32;
    var rayRun: f32;
    var at_4: vec3<f32>;
    var k: i32;
    var angle: f32;
    var d_3: vec3<f32>;
    var rayFar: f32;
    var param_40: vec4<f32>;
    var param_41: vec3<f32>;
    var param_42: i32;
    var lo_1: f32;
    var hi_1: f32;
    var b: i32;
    var mid: f32;
    var param_43: vec4<f32>;
    var param_44: vec3<f32>;
    var param_45: i32;
    var beyond_1: f32;
    var param_46: vec4<f32>;
    var param_47: vec3<f32>;
    var param_48: i32;
    var param_49: vec4<f32>;
    var param_50: vec3<f32>;
    var param_51: i32;
    var coneWidth: f32;
    var local_9: f32;
    var param_52: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: i32;
    var level_1: f32;
    var light_4: vec3<f32>;
    var param_55: vec4<f32>;
    var param_56: vec3<f32>;
    var param_57: i32;
    var param_58: vec4<f32>;
    var param_59: vec3<f32>;
    var param_60: i32;
    var phi_7643_: bool;
    var phi_7990_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e392 = liveSum;
        return _e392;
    }
    let _e396 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e396);
    i_2 = 0i;
    loop {
        let _e398 = i_2;
        if (_e398 < 4i) {
            let _e400 = i_2;
            let _e401 = count_2;
            let _e402 = (_e400 >= _e401);
            phi_7643_ = _e402;
            if !(_e402) {
                let _e405 = liveSum[3u];
                phi_7643_ = (_e405 >= 1f);
            }
            let _e408 = phi_7643_;
            if _e408 {
                break;
            }
            let _e409 = i_2;
            let _e414 = unnamed_1.liveProbes[(1i + (3i * _e409))];
            shape = _e414;
            let _e415 = i_2;
            let _e420 = unnamed_1.liveProbes[(2i + (3i * _e415))];
            size_1 = _e420;
            let _e421 = i_2;
            let _e426 = unnamed_1.liveProbes[(3i + (3i * _e421))];
            area_1 = _e426;
            let _e427 = size_1;
            let _e429 = world_1;
            let _e430 = shape;
            inside_2 = (_e427.xyz - abs((_e429 - _e430.xyz)));
            let _e436 = inside_2[0u];
            let _e438 = inside_2[1u];
            let _e440 = inside_2[2u];
            margin = min(_e436, min(_e438, _e440));
            let _e443 = margin;
            if (_e443 <= 0f) {
                continue;
            }
            let _e446 = shape[3u];
            if (_e446 > 0f) {
                let _e448 = margin;
                let _e450 = shape[3u];
                local_8 = min((_e448 / _e450), 1f);
            } else {
                local_8 = 1f;
            }
            let _e453 = local_8;
            let _e455 = liveSum[3u];
            w = min(_e453, (1f - _e455));
            let _e458 = world_1;
            let _e459 = shape;
            from_ = (_e458 - _e459.xyz);
            let _e462 = from_;
            let _e463 = (*n_5);
            let _e464 = from_;
            start = (_e462 + (_e463 * (0.02f + (0.01f * length(_e464)))));
            let _e470 = start;
            away_1 = length(_e470);
            let _e472 = start;
            let _e473 = away_1;
            side_2 = (_e472 / vec3(_e473));
            let _e476 = (*r);
            let _e477 = (*r);
            let _e478 = side_2;
            let _e480 = side_2;
            across_1 = (_e476 - (_e480 * dot(_e477, _e478)));
            let _e483 = across_1;
            rayBend = length(_e483);
            let _e485 = rayBend;
            let _e486 = (*r);
            let _e487 = side_2;
            rayArc = atan2(_e485, dot(_e486, _e487));
            let _e490 = rayBend;
            let _e492 = across_1;
            across_1 = (_e492 / vec3(max(_e490, 0.0001f)));
            let _e495 = rayArc;
            steps = i32(clamp(ceil((_e495 * 14f)), 2f, 40f));
            let _e500 = away_1;
            let _e501 = area_1;
            param_37 = _e501;
            let _e502 = side_2;
            param_38 = _e502;
            param_39 = 0i;
            let _e503 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_37), (&param_38), (&param_39));
            open_1 = ((_e500 * _e503.w) < 1.04f);
            let _e507 = open_1;
            rayHidden = !(_e507);
            last_1 = 0f;
            hit_1 = -1f;
            let _e510 = area_1[2u];
            texel_1 = (3f / _e510);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun = 0f;
            let _e512 = (*r);
            at_4 = _e512;
            k = 1i;
            loop {
                let _e513 = k;
                if (_e513 <= 40i) {
                    let _e515 = k;
                    let _e516 = steps;
                    if (_e515 > _e516) {
                        break;
                    }
                    let _e518 = rayArc;
                    let _e519 = k;
                    let _e522 = steps;
                    angle = ((_e518 * f32(_e519)) / f32(_e522));
                    let _e525 = angle;
                    let _e527 = side_2;
                    let _e529 = angle;
                    let _e531 = across_1;
                    d_3 = ((_e527 * cos(_e525)) + (_e531 * sin(_e529)));
                    let _e534 = away_1;
                    let _e535 = rayBend;
                    let _e537 = rayArc;
                    let _e538 = angle;
                    rayFar = ((_e534 * _e535) / max(sin((_e537 - _e538)), 0.00001f));
                    let _e543 = rayFar;
                    let _e544 = area_1;
                    param_40 = _e544;
                    let _e545 = d_3;
                    param_41 = _e545;
                    param_42 = 0i;
                    let _e546 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_40), (&param_41), (&param_42));
                    if ((_e543 * _e546.w) <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e550 = d_3;
                        at_4 = _e550;
                    } else {
                        let _e551 = open_1;
                        if _e551 {
                            let _e552 = last_1;
                            lo_1 = _e552;
                            let _e553 = angle;
                            hi_1 = _e553;
                            b = 0i;
                            loop {
                                let _e554 = b;
                                if (_e554 < 5i) {
                                    let _e556 = lo_1;
                                    let _e557 = hi_1;
                                    mid = (0.5f * (_e556 + _e557));
                                    let _e560 = mid;
                                    let _e562 = side_2;
                                    let _e564 = mid;
                                    let _e566 = across_1;
                                    d_3 = ((_e562 * cos(_e560)) + (_e566 * sin(_e564)));
                                    let _e569 = away_1;
                                    let _e570 = rayBend;
                                    let _e572 = area_1;
                                    param_43 = _e572;
                                    let _e573 = d_3;
                                    param_44 = _e573;
                                    param_45 = 0i;
                                    let _e574 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
                                    let _e577 = rayArc;
                                    let _e578 = mid;
                                    if (((_e569 * _e570) * _e574.w) > sin((_e577 - _e578))) {
                                        let _e582 = mid;
                                        hi_1 = _e582;
                                    } else {
                                        let _e583 = mid;
                                        lo_1 = _e583;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e584 = b;
                                    b = (_e584 + 1i);
                                }
                            }
                            let _e586 = hi_1;
                            let _e587 = texel_1;
                            let _e590 = side_2;
                            let _e592 = hi_1;
                            let _e593 = texel_1;
                            let _e596 = across_1;
                            let _e599 = area_1;
                            param_46 = _e599;
                            param_47 = ((_e590 * cos((_e586 + _e587))) + (_e596 * sin((_e592 + _e593))));
                            param_48 = 0i;
                            let _e600 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_46), (&param_47), (&param_48));
                            beyond_1 = _e600.w;
                            let _e602 = away_1;
                            let _e603 = hi_1;
                            let _e606 = rayArc;
                            let _e607 = hi_1;
                            rayRun = ((_e602 * sin(_e603)) / max(sin((_e606 - _e607)), 0.00001f));
                            let _e612 = hi_1;
                            let _e613 = texel_1;
                            let _e616 = side_2;
                            let _e618 = hi_1;
                            let _e619 = texel_1;
                            let _e622 = across_1;
                            at_4 = ((_e616 * cos((_e612 - _e613))) + (_e622 * sin((_e618 - _e619))));
                            let _e625 = area_1;
                            param_49 = _e625;
                            let _e626 = at_4;
                            param_50 = _e626;
                            param_51 = 0i;
                            let _e627 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_49), (&param_50), (&param_51));
                            let _e629 = beyond_1;
                            if (_e627.w > (0.85f * _e629)) {
                                let _e632 = hi_1;
                                let _e634 = side_2;
                                let _e636 = hi_1;
                                let _e638 = across_1;
                                at_4 = ((_e634 * cos(_e632)) + (_e638 * sin(_e636)));
                                let _e641 = rayRun;
                                hit_1 = _e641;
                                break;
                            }
                            open_1 = false;
                            let _e642 = hi_1;
                            edge_1 = _e642;
                            let _e643 = beyond_1;
                            edgeFar = (1f / max(_e643, 0.0001f));
                            let _e646 = away_1;
                            let _e647 = rayBend;
                            let _e649 = rayArc;
                            let _e650 = hi_1;
                            let _e655 = edgeFar;
                            gap_1 = (((_e646 * _e647) / max(sin((_e649 - _e650)), 0.00001f)) - _e655);
                        }
                    }
                    let _e657 = open_1;
                    let _e658 = !(_e657);
                    phi_7990_ = _e658;
                    if _e658 {
                        let _e659 = gap_1;
                        let _e660 = angle;
                        let _e661 = edge_1;
                        let _e664 = edgeFar;
                        phi_7990_ = (_e659 < min(((0.7f * (_e660 - _e661)) * _e664), 1f));
                    }
                    let _e669 = phi_7990_;
                    if _e669 {
                        let _e670 = edge_1;
                        let _e671 = texel_1;
                        let _e674 = side_2;
                        let _e676 = edge_1;
                        let _e677 = texel_1;
                        let _e680 = across_1;
                        at_4 = ((_e674 * cos((_e670 + _e671))) + (_e680 * sin((_e676 + _e677))));
                        let _e683 = rayRun;
                        hit_1 = _e683;
                        break;
                    }
                    let _e684 = angle;
                    last_1 = _e684;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e685 = k;
                    k = (_e685 + 1i);
                }
            }
            let _e687 = rayHidden;
            if _e687 {
                let _e688 = (*roughness_2);
                local_9 = max(_e688, 0.5f);
            } else {
                let _e690 = (*roughness_2);
                local_9 = _e690;
            }
            let _e691 = local_9;
            coneWidth = _e691;
            let _e692 = hit_1;
            if (_e692 >= 0f) {
                let _e694 = (*roughness_2);
                let _e695 = hit_1;
                let _e696 = area_1;
                param_52 = _e696;
                let _e697 = at_4;
                param_53 = _e697;
                param_54 = 0i;
                let _e698 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_52), (&param_53), (&param_54));
                coneWidth = min((_e694 * sqrt(min((_e695 * _e698.w), 4f))), 1f);
            }
            let _e705 = coneWidth;
            level_1 = (5f * _e705);
            let _e707 = level_1;
            let _e710 = area_1;
            param_55 = _e710;
            let _e711 = at_4;
            param_56 = _e711;
            param_57 = i32(floor(_e707));
            let _e712 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
            let _e714 = level_1;
            let _e717 = area_1;
            param_58 = _e717;
            let _e718 = at_4;
            param_59 = _e718;
            param_60 = i32(ceil(_e714));
            let _e719 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_58), (&param_59), (&param_60));
            let _e721 = level_1;
            light_4 = mix(_e712.xyz, _e719.xyz, vec3(fract(_e721)));
            let _e725 = light_4;
            let _e727 = size_1[3u];
            let _e728 = (_e725 * _e727);
            let _e733 = w;
            let _e735 = liveSum;
            liveSum = (_e735 + (vec4<f32>(_e728.x, _e728.y, _e728.z, 1f) * _e733));
            continue;
        } else {
            break;
        }
        continuing {
            let _e737 = i_2;
            i_2 = (_e737 + 1i);
        }
    }
    let _e739 = liveSum;
    return _e739;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_61: vec3<f32>;
    var param_62: f32;

    let _e333 = unnamed_1.localLights[0i][2u];
    c_5 = _e333;
    let _e337 = unnamed_1.localLights[0i][3u];
    s = _e337;
    let _e338 = c_5;
    let _e340 = (*direction)[0u];
    let _e342 = s;
    let _e344 = (*direction)[2u];
    let _e348 = (*direction)[1u];
    let _e349 = s;
    let _e351 = (*direction)[0u];
    let _e353 = c_5;
    let _e355 = (*direction)[2u];
    param_61 = vec3<f32>(((_e338 * _e340) - (_e342 * _e344)), _e348, ((_e349 * _e351) + (_e353 * _e355)));
    let _e359 = (*pitch_2);
    param_62 = _e359;
    let _e360 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_61), (&param_62));
    return _e360;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e327 = (*face_1);
    let _e328 = (*layer_2);
    let _e333 = (*grid);
    let _e335 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e327 + vec2<f32>(0f, (6f + (8f * _e328)))) / _e333), 0f);
    return _e335.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_3: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e331 = (*roughness_3);
    row = (_e331 * 5f);
    let _e333 = (*face_2);
    let _e334 = row;
    let _e336 = (*layer_3);
    lo_2 = (_e333 + vec2<f32>(0f, (floor(_e334) + (8f * _e336))));
    let _e341 = (*face_2);
    let _e342 = row;
    let _e344 = (*layer_3);
    hi_2 = (_e341 + vec2<f32>(0f, (ceil(_e342) + (8f * _e344))));
    let _e349 = lo_2;
    let _e350 = (*grid_1);
    let _e352 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e349 / _e350), 0f);
    let _e354 = hi_2;
    let _e355 = (*grid_1);
    let _e357 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e354 / _e355), 0f);
    let _e359 = row;
    return mix(_e352.xyz, _e357.xyz, vec3(fract(_e359)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_10: vec3<f32>;

    let _e334 = (*i_3);
    let _e339 = unnamed_1.reflectionData[(4i + (2i * _e334))];
    center = _e339.xyz;
    let _e341 = (*i_3);
    let _e346 = unnamed_1.reflectionData[(5i + (2i * _e341))];
    extents = _e346.xyz;
    let _e348 = center;
    let _e349 = extents;
    let _e351 = (*p_2);
    low = ((_e348 - _e349) - _e351);
    let _e353 = center;
    let _e354 = extents;
    let _e356 = (*p_2);
    high = ((_e353 + _e354) - _e356);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e358 = axis;
        if (_e358 < 3i) {
            let _e360 = axis;
            let _e362 = (*r_1)[_e360];
            if (abs(_e362) >= 0.000001f) {
                let _e365 = t;
                let _e366 = axis;
                let _e368 = low[_e366];
                let _e369 = axis;
                let _e371 = (*r_1)[_e369];
                let _e373 = axis;
                let _e375 = high[_e373];
                let _e376 = axis;
                let _e378 = (*r_1)[_e376];
                t = min(_e365, max((_e368 / _e371), (_e375 / _e378)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e382 = axis;
            axis = (_e382 + 1i);
        }
    }
    let _e384 = t;
    if (_e384 < 100000000000000000000000000000f) {
        let _e386 = (*p_2);
        let _e387 = (*r_1);
        let _e388 = t;
        let _e392 = center;
        local_10 = ((_e386 + (_e387 * max(_e388, 0f))) - _e392);
    } else {
        let _e394 = (*r_1);
        local_10 = _e394;
    }
    let _e395 = local_10;
    return _e395;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_11: f32;

    let _e331 = (*i_4);
    let _e336 = unnamed_1.reflectionData[(4i + (2i * _e331))];
    shape_1 = _e336;
    let _e337 = (*i_4);
    let _e342 = unnamed_1.reflectionData[(5i + (2i * _e337))];
    size_2 = _e342;
    let _e343 = size_2;
    let _e345 = (*p_3);
    let _e346 = shape_1;
    inside_3 = (_e343.xyz - abs((_e345 - _e346.xyz)));
    let _e352 = inside_3[0u];
    let _e354 = inside_3[1u];
    let _e356 = inside_3[2u];
    margin_1 = min(_e352, min(_e354, _e356));
    let _e359 = margin_1;
    if (_e359 <= 0f) {
        return 0f;
    }
    let _e362 = shape_1[3u];
    if (_e362 > 0f) {
        let _e364 = margin_1;
        let _e366 = shape_1[3u];
        local_11 = min((_e364 / _e366), 1f);
    } else {
        local_11 = 1f;
    }
    let _e369 = local_11;
    return _e369;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e327 = (*d_4);
    a_1 = abs(_e327);
    let _e329 = (*d_4);
    let _e332 = a_1[0u];
    let _e334 = a_1[1u];
    let _e337 = a_1[2u];
    p_4 = (_e329.xy / vec2(((_e332 + _e334) + _e337)));
    let _e342 = (*d_4)[2u];
    if (_e342 < 0f) {
        let _e344 = p_4;
        let _e350 = p_4[0u];
        let _e354 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e344.yx)) * vec2<f32>(select(-1f, 1f, (_e350 >= 0f)), select(-1f, 1f, (_e354 >= 0f))));
    }
    let _e359 = p_4;
    return ((_e359 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_3: vec3<i32>;
    var spacing: vec3<f32>;
    var last_2: vec3<f32>;
    var cell_1: vec3<f32>;
    var beyond_2: vec3<f32>;
    var inside_4: f32;
    var nearest: f32;
    var from_1: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns_1: i32;
    var across_2: vec4<f32>;
    var light_5: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_5: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var away_2: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_68: i32;
    var param_69: i32;
    var param_70: i32;
    var param_71: i32;
    var param_72: i32;
    var param_73: i32;
    var param_74: i32;
    var param_75: i32;

    let _e372 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e372.xyz);
    let _e376 = count_3[0u];
    if (_e376 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e380 = unnamed_1.bakedLight[2i];
    spacing = _e380.xyz;
    let _e382 = count_3;
    last_2 = vec3<f32>((_e382 - vec3(1i)));
    let _e386 = world_1;
    let _e389 = unnamed_1.bakedLight[1i];
    let _e392 = spacing;
    cell_1 = ((_e386 - _e389.xyz) / _e392);
    let _e394 = cell_1;
    let _e396 = cell_1;
    let _e397 = last_2;
    beyond_2 = max(max(-(_e394), (_e396 - _e397)), vec3<f32>(0f, 0f, 0f));
    let _e402 = beyond_2[0u];
    let _e404 = beyond_2[1u];
    let _e406 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e402, max(_e404, _e406)))), 1f);
    let _e412 = inside_4;
    if (_e412 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e415 = spacing[0u];
    let _e417 = spacing[1u];
    let _e419 = spacing[2u];
    nearest = min(_e415, min(_e417, _e419));
    let _e422 = world_1;
    let _e423 = (*n_6);
    let _e425 = (*v_2);
    let _e429 = nearest;
    from_1 = (_e422 + ((((_e423 * 0.6f) + (_e425 * 0.4f)) * 0.25f) * _e429));
    let _e432 = cell_1;
    let _e434 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e432), vec3<f32>(0f, 0f, 0f), _e434));
    let _e437 = cell_1;
    let _e438 = low_1;
    part = clamp((_e437 - vec3<f32>(_e438)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e445 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e445) / 8i);
    let _e448 = (*n_6);
    across_2 = vec4<f32>(1f, _e448.x, _e448.y, _e448.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e453 = i_5;
        if (_e453 < 8i) {
            let _e455 = i_5;
            let _e457 = i_5;
            let _e461 = i_5;
            corner = vec3<i32>((_e455 & 1i), ((_e457 >> u32(1i)) & 1i), (_e461 >> u32(2i)));
            let _e465 = part;
            let _e468 = part;
            let _e469 = corner;
            share = mix((vec3(1f) - _e465), _e468, vec3<f32>(_e469));
            let _e473 = share[0u];
            let _e475 = share[1u];
            let _e478 = share[2u];
            weight = ((_e473 * _e475) * _e478);
            let _e480 = weight;
            if (_e480 < 0.0001f) {
                continue;
            }
            let _e482 = low_1;
            let _e483 = corner;
            let _e485 = count_3;
            at_5 = min((_e482 + _e483), (_e485 - vec3(1i)));
            let _e490 = at_5[2u];
            let _e492 = count_3[1u];
            let _e495 = at_5[1u];
            let _e498 = count_3[0u];
            let _e501 = at_5[0u];
            index_1 = ((((_e490 * _e492) + _e495) * _e498) + _e501);
            let _e503 = index_1;
            let _e504 = columns_1;
            x_2 = ((_e503 - (i32(floor((f32(_e503) / f32(_e504)))) * _e504)) * 8i);
            let _e516 = unnamed_1.bakedLight[1i][3u];
            let _e518 = index_1;
            let _e519 = columns_1;
            y_2 = (i32(_e516) + ((_e518 / _e519) * 9i));
            let _e525 = unnamed_1.bakedLight[1i];
            let _e527 = at_5;
            let _e529 = spacing;
            probe = (_e525.xyz + (vec3<f32>(_e527) * _e529));
            let _e532 = probe;
            let _e533 = world_1;
            param_63 = (_e532 - _e533);
            let _e535 = (*n_6);
            param_64 = _e535;
            let _e536 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_63), (&param_64));
            let _e537 = (*n_6);
            facing = ((0.5f * dot(_e536, _e537)) + 0.5f);
            let _e541 = facing;
            let _e542 = facing;
            let _e545 = weight;
            weight = (_e545 * ((_e541 * _e542) + 0.05f));
            let _e547 = from_1;
            let _e548 = probe;
            away_2 = (_e547 - _e548);
            let _e550 = away_2;
            range = length(_e550);
            let _e552 = x_2;
            let _e554 = y_2;
            let _e560 = away_2;
            param_65 = _e560;
            let _e561 = (*n_6);
            param_66 = _e561;
            let _e562 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
            param_67 = _e562;
            let _e563 = octahedral_u0028_vf3_u003b((&param_67));
            tile = ((vec2<f32>(f32(_e552), f32((_e554 + 1i))) + vec2(1f)) + (_e563 * 6f));
            let _e568 = unnamed_1.bakedLight[0i];
            let _e570 = tile;
            let _e572 = textureDimensions(environmentMapTexture, 0i);
            let _e576 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e568.xy + _e570) / vec2<f32>(vec2<i32>(_e572))), 0f);
            moments = _e576.xy;
            let _e578 = range;
            let _e580 = moments[0u];
            if (_e578 > _e580) {
                let _e583 = moments[1u];
                let _e585 = moments[0u];
                let _e587 = moments[0u];
                variance = abs((_e583 - (_e585 * _e587)));
                let _e591 = range;
                let _e593 = moments[0u];
                past = (_e591 - _e593);
                let _e595 = variance;
                let _e596 = variance;
                let _e597 = past;
                let _e598 = past;
                seen = (_e595 / max((_e596 + (_e597 * _e598)), 0.00000001f));
                let _e603 = seen;
                let _e604 = seen;
                let _e606 = seen;
                let _e609 = weight;
                weight = (_e609 * max(((_e603 * _e604) * _e606), 0.0001f));
            }
            let _e611 = x_2;
            param_68 = (_e611 + 3i);
            let _e613 = y_2;
            param_69 = _e613;
            let _e614 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_68), (&param_69));
            if (_e614.x < 0.5f) {
                let _e617 = weight;
                weight = (_e617 * 0.001f);
            }
            let _e619 = weight;
            let _e620 = x_2;
            param_70 = _e620;
            let _e621 = y_2;
            param_71 = _e621;
            let _e622 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_70), (&param_71));
            let _e623 = across_2;
            let _e625 = x_2;
            param_72 = (_e625 + 1i);
            let _e627 = y_2;
            param_73 = _e627;
            let _e628 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_72), (&param_73));
            let _e629 = across_2;
            let _e631 = x_2;
            param_74 = (_e631 + 2i);
            let _e633 = y_2;
            param_75 = _e633;
            let _e634 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_74), (&param_75));
            let _e635 = across_2;
            let _e640 = light_5;
            light_5 = (_e640 + (max(vec3<f32>(dot(_e622, _e623), dot(_e628, _e629), dot(_e634, _e635)), vec3<f32>(0f, 0f, 0f)) * _e619));
            let _e642 = weight;
            let _e643 = total;
            total = (_e643 + _e642);
            continue;
        } else {
            break;
        }
        continuing {
            let _e645 = i_5;
            i_5 = (_e645 + 1i);
        }
    }
    let _e647 = light_5;
    let _e648 = total;
    let _e651 = (_e647 / vec3(max(_e648, 0.000000000001f)));
    let _e652 = inside_4;
    return vec4<f32>(_e651.x, _e651.y, _e651.z, _e652);
}

fn lightmapLight_u0028_vf3_u003b(n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_76: i32;
    var param_77: i32;
    var at_6: vec2<f32>;
    var size_3: vec2<f32>;
    var light_6: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;

    let _e338 = lightmapCoord_1[2u];
    chart = i32((_e338 + 0.5f));
    let _e344 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e344);
    let _e346 = chart;
    let _e347 = width;
    let _e358 = unnamed_1.bakedLight[2i][3u];
    let _e360 = chart;
    let _e361 = width;
    param_76 = (_e346 - (i32(floor((f32(_e346) / f32(_e347)))) * _e347));
    param_77 = (i32(_e358) + (_e360 / _e361));
    let _e364 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_76), (&param_77));
    place = _e364;
    let _e367 = unnamed_1.bakedLight[0i];
    let _e369 = place;
    let _e374 = lightmapCoord_1;
    let _e377 = place;
    at_6 = (((_e367.xy + _e369.xy) + vec2(0.5f)) + (clamp(_e374.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e377.zw - vec2(1f))));
    let _e383 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e383));
    let _e386 = at_6;
    let _e387 = size_3;
    let _e389 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e386 / _e387), 0f);
    light_6 = _e389.xyz;
    let _e391 = at_6;
    let _e395 = unnamed_1.bakedLight[0i][3u];
    let _e398 = size_3;
    let _e400 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e391 + vec2<f32>(0f, _e395)) / _e398), 0f);
    from_2 = _e400.xyz;
    let _e402 = from_2;
    let _e403 = surfaceNormal_1;
    param_78 = _e403;
    let _e404 = (*n_7);
    param_79 = _e404;
    let _e405 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_78), (&param_79));
    flatLight = (1f + max(dot(_e402, _e405), 0f));
    let _e409 = light_6;
    let _e410 = from_2;
    let _e411 = (*n_7);
    let _e414 = flatLight;
    return (_e409 * clamp(((1f + dot(_e410, _e411)) / _e414), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_12: vec4<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var phi_7526_: bool;

    phi_7526_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e334 = unnamed_1.bakedLight[0i][2u];
        phi_7526_ = (_e334 < 0.5f);
    }
    let _e337 = phi_7526_;
    if _e337 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e340 = unnamed_1.skyLight[1i];
    let _e341 = _e340.xyz;
    let _e347 = lightmapCoord_1[2u];
    if (_e347 > -0.5f) {
        let _e349 = (*n_8);
        param_80 = _e349;
        let _e350 = lightmapLight_u0028_vf3_u003b((&param_80));
        local_12 = vec4<f32>(_e350.x, _e350.y, _e350.z, 1f);
    } else {
        let _e355 = (*n_8);
        param_81 = _e355;
        let _e356 = (*v_3);
        param_82 = _e356;
        let _e357 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_81), (&param_82));
        local_12 = _e357;
    }
    let _e358 = local_12;
    return (vec4<f32>(_e341.x, _e341.y, _e341.z, 1f) * _e358);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7011_: bool;

    phi_7011_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e328 = unnamed_1.reflectionData[3i][0u];
        phi_7011_ = (_e328 < 0.5f);
    }
    let _e331 = phi_7011_;
    if _e331 {
        return 1f;
    }
    let _e332 = gl_FragCoord_1;
    let _e335 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e332.xy), 0i);
    return _e335.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e326 = (*ndc_1);
    uv_3 = ((_e326.xy * 0.5f) + vec2(0.5f));
    let _e332 = uv_3[1u];
    uv_3[1u] = (1f - _e332);
    let _e335 = uv_3;
    return _e335;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_4: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade: f32;
    var reach_1: f32;
    var thickness: f32;
    var steps_1: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_13: f32;
    var last_3: f32;
    var found: f32;
    var k_1: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_5: f32;
    var param_83: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid_1: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_6: f32;
    var param_84: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_85: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_86: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_87: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6387_: bool;
    var phi_6394_: bool;
    var phi_6402_: bool;
    var phi_6409_: bool;
    var phi_6567_: bool;
    var phi_6588_: bool;

    let _e383 = unnamed_1.reflectionData[0i];
    settings = _e383;
    let _e386 = unnamed_1.reflectionData[1i];
    history = _e386;
    phi_6387_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e391 = unnamed_1.reflectionData[3i][1u];
        phi_6387_ = (_e391 < 0.5f);
    }
    let _e394 = phi_6387_;
    phi_6394_ = _e394;
    if !(_e394) {
        let _e397 = history[2u];
        phi_6394_ = (_e397 < 0.5f);
    }
    let _e400 = phi_6394_;
    phi_6402_ = _e400;
    if !(_e400) {
        let _e402 = (*roughness_4);
        let _e404 = history[0u];
        phi_6402_ = (_e402 >= _e404);
    }
    let _e407 = phi_6402_;
    phi_6409_ = _e407;
    if !(_e407) {
        let _e410 = settings[0u];
        phi_6409_ = (_e410 <= 0f);
    }
    let _e413 = phi_6409_;
    if _e413 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e414 = (*v_4);
    let _e416 = (*n_9);
    r_2 = reflect(-(_e414), _e416);
    let _e419 = history[0u];
    let _e422 = history[0u];
    let _e423 = (*roughness_4);
    let _e426 = r_2;
    let _e427 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e419), _e422, _e423)) * (1f - smoothstep(0.55f, 0.9f, dot(_e426, _e427))));
    let _e432 = fade;
    if (_e432 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e435 = settings[1u];
    reach_1 = _e435;
    let _e437 = settings[3u];
    thickness = _e437;
    let _e439 = settings[2u];
    steps_1 = i32(_e439);
    let _e442 = unnamed.camera;
    let _e444 = world_1;
    eyeDistance = distance(_e442.xyz, _e444);
    let _e446 = world_1;
    let _e447 = (*n_9);
    let _e448 = eyeDistance;
    start_1 = (_e446 + (_e447 * max(0.01f, (0.002f * _e448))));
    let _e455 = unnamed_1.reflectionMatrices[0i];
    let _e456 = start_1;
    origin = (_e455 * vec4<f32>(_e456.x, _e456.y, _e456.z, 1f));
    let _e464 = unnamed_1.reflectionMatrices[0i];
    let _e465 = r_2;
    along = (_e464 * vec4<f32>(_e465.x, _e465.y, _e465.z, 0f));
    let _e472 = history[1u];
    if (_e472 < 0f) {
        local_13 = 0f;
    } else {
        let _e474 = gl_FragCoord_1;
        let _e477 = history[1u];
        local_13 = fract((52.982918f * fract(dot((_e474.xy + vec2((5.588238f * _e477))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e485 = local_13;
    early = _e485;
    last_3 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e486 = k_1;
        if (_e486 <= 64i) {
            let _e488 = k_1;
            let _e489 = steps_1;
            if (_e488 > _e489) {
                break;
            }
            let _e491 = k_1;
            let _e493 = early;
            let _e495 = steps_1;
            f_1 = ((f32(_e491) - _e493) / f32(_e495));
            let _e498 = reach_1;
            let _e499 = f_1;
            let _e501 = f_1;
            t_1 = ((_e498 * _e499) * _e501);
            let _e503 = origin;
            let _e504 = along;
            let _e505 = t_1;
            clip = (_e503 + (_e504 * _e505));
            let _e509 = clip[3u];
            if (_e509 <= 0f) {
                break;
            }
            let _e511 = clip;
            let _e514 = clip[3u];
            ndc_2 = (_e511.xyz / vec3(_e514));
            let _e517 = ndc_2;
            let _e521 = any((abs(_e517.xy) > vec2<f32>(1f, 1f)));
            phi_6567_ = _e521;
            if !(_e521) {
                let _e524 = ndc_2[2u];
                phi_6567_ = (_e524 < 0f);
            }
            let _e527 = phi_6567_;
            if _e527 {
                break;
            }
            let _e528 = ndc_2;
            param_83 = _e528;
            let _e529 = historyUV_u0028_vf3_u003b((&param_83));
            let _e530 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e529, 0f);
            d_5 = _e530.x;
            let _e532 = d_5;
            let _e533 = (_e532 > 0f);
            phi_6588_ = _e533;
            if _e533 {
                let _e534 = d_5;
                let _e536 = ndc_2[2u];
                phi_6588_ = (_e534 > _e536);
            }
            let _e539 = phi_6588_;
            if _e539 {
                let _e542 = unnamed_1.reflectionMatrices[1i];
                let _e543 = ndc_2;
                let _e544 = _e543.xy;
                let _e545 = d_5;
                h_1 = (_e542 * vec4<f32>(_e544.x, _e544.y, _e545, 1f));
                let _e551 = unnamed.camera;
                let _e553 = start_1;
                let _e554 = r_2;
                let _e555 = t_1;
                let _e560 = unnamed.camera;
                let _e562 = h_1;
                let _e565 = h_1[3u];
                gap_2 = (distance(_e551.xyz, (_e553 + (_e554 * _e555))) - distance(_e560.xyz, (_e562.xyz / vec3(_e565))));
                let _e570 = gap_2;
                let _e571 = thickness;
                let _e572 = t_1;
                let _e573 = last_3;
                if (_e570 < (_e571 + (_e572 - _e573))) {
                    let _e577 = t_1;
                    found = _e577;
                    break;
                }
            }
            let _e578 = t_1;
            last_3 = _e578;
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
    let _e583 = last_3;
    lo_3 = _e583;
    let _e584 = found;
    hi_3 = _e584;
    k_2 = 0i;
    loop {
        let _e585 = k_2;
        if (_e585 < 6i) {
            let _e587 = lo_3;
            let _e588 = hi_3;
            mid_1 = (0.5f * (_e587 + _e588));
            let _e591 = origin;
            let _e592 = along;
            let _e593 = mid_1;
            clip_1 = (_e591 + (_e592 * _e593));
            let _e596 = clip_1;
            let _e599 = clip_1[3u];
            ndc_3 = (_e596.xyz / vec3(_e599));
            let _e602 = ndc_3;
            param_84 = _e602;
            let _e603 = historyUV_u0028_vf3_u003b((&param_84));
            let _e604 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e603, 0f);
            d_6 = _e604.x;
            let _e606 = d_6;
            let _e608 = ndc_3[2u];
            if (_e606 > _e608) {
                let _e610 = mid_1;
                hi_3 = _e610;
            } else {
                let _e611 = mid_1;
                lo_3 = _e611;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e612 = k_2;
            k_2 = (_e612 + 1i);
        }
    }
    let _e614 = origin;
    let _e615 = along;
    let _e616 = hi_3;
    clip_2 = (_e614 + (_e615 * _e616));
    let _e619 = clip_2;
    let _e622 = clip_2[3u];
    ndc_4 = (_e619.xyz / vec3(_e622));
    let _e625 = ndc_4;
    param_85 = _e625;
    let _e626 = historyUV_u0028_vf3_u003b((&param_85));
    uv_4 = _e626;
    let _e627 = uv_4;
    let _e628 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e627, 0f);
    d_7 = _e628.x;
    let _e630 = d_7;
    if (_e630 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e634 = unnamed_1.reflectionMatrices[1i];
    let _e635 = ndc_4;
    let _e636 = _e635.xy;
    let _e637 = d_7;
    h_2 = (_e634 * vec4<f32>(_e636.x, _e636.y, _e637, 1f));
    let _e642 = h_2;
    let _e645 = h_2[3u];
    hit_2 = (_e642.xyz / vec3(_e645));
    let _e650 = unnamed_1.reflectionMatrices[2i];
    let _e651 = hit_2;
    before = (_e650 * vec4<f32>(_e651.x, _e651.y, _e651.z, 1f));
    let _e658 = before[3u];
    if (_e658 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e660 = before;
    let _e663 = before[3u];
    previous = (_e660.xyz / vec3(_e663));
    let _e666 = previous;
    if any((abs(_e666.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e671 = previous;
    param_86 = _e671;
    let _e672 = historyUV_u0028_vf3_u003b((&param_86));
    back = _e672;
    let _e673 = back;
    let _e674 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e673, 0f);
    pd = _e674.x;
    let _e676 = pd;
    if (_e676 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e680 = unnamed_1.reflectionMatrices[3i];
    let _e681 = previous;
    let _e682 = _e681.xy;
    let _e683 = pd;
    ph = (_e680 * vec4<f32>(_e682.x, _e682.y, _e683, 1f));
    let _e688 = thickness;
    let _e691 = unnamed.camera;
    let _e693 = hit_2;
    tolerance = max((0.5f * _e688), (0.02f * distance(_e691.xyz, _e693)));
    let _e697 = ph;
    let _e700 = ph[3u];
    let _e703 = hit_2;
    let _e705 = tolerance;
    if (distance((_e697.xyz / vec3(_e700)), _e703) > _e705) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e707 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e707));
    let _e710 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e710));
    let _e715 = back;
    let _e716 = size_4;
    let _e719 = limit_1;
    let _e721 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e715, (vec2(0.5f) / _e716), _e719), 0f);
    c_6 = _e721.xyz;
    let _e723 = (*roughness_4);
    let _e724 = (*roughness_4);
    let _e726 = hi_3;
    let _e729 = unnamed.camera;
    let _e731 = hit_2;
    spread = min((((_e723 * _e724) * _e726) / max(distance(_e729.xyz, _e731), 0.1f)), 0.05f);
    let _e736 = spread;
    let _e738 = size_4[1u];
    if ((_e736 * _e738) >= 1f) {
        let _e741 = spread;
        let _e743 = size_4[1u];
        let _e746 = size_4[0u];
        let _e748 = spread;
        o = vec2<f32>(((_e741 * _e743) / _e746), _e748);
        let _e750 = back;
        let _e751 = o;
        let _e753 = size_4;
        let _e756 = limit_1;
        let _e758 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e750 + _e751), (vec2(0.5f) / _e753), _e756), 0f);
        let _e760 = c_6;
        c_6 = (_e760 + _e758.xyz);
        let _e762 = back;
        let _e763 = o;
        let _e765 = size_4;
        let _e768 = limit_1;
        let _e770 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e762 - _e763), (vec2(0.5f) / _e765), _e768), 0f);
        let _e772 = c_6;
        c_6 = (_e772 + _e770.xyz);
        let _e774 = back;
        let _e776 = o[0u];
        let _e778 = o[1u];
        let _e782 = size_4;
        let _e785 = limit_1;
        let _e787 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e774 + vec2<f32>(_e776, -(_e778))), (vec2(0.5f) / _e782), _e785), 0f);
        let _e789 = c_6;
        c_6 = (_e789 + _e787.xyz);
        let _e791 = back;
        let _e793 = o[0u];
        let _e796 = o[1u];
        let _e799 = size_4;
        let _e802 = limit_1;
        let _e804 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e791 + vec2<f32>(-(_e793), _e796)), (vec2(0.5f) / _e799), _e802), 0f);
        let _e806 = c_6;
        c_6 = (_e806 + _e804.xyz);
        let _e808 = c_6;
        c_6 = (_e808 * 0.2f);
    }
    let _e811 = surfaceMode[1u];
    if (_e811 < 0.5f) {
        let _e813 = c_6;
        param_87 = _e813;
        let _e814 = srgbToLinear_u0028_vf3_u003b((&param_87));
        c_6 = _e814;
    }
    let _e817 = unnamed.sun[3u];
    let _e819 = c_6;
    c_6 = (_e819 / vec3(max(_e817, 0.000001f)));
    let _e822 = uv_4;
    let _e823 = uv_4;
    let _e827 = back;
    let _e828 = back;
    edge_2 = min(min(_e822, (vec2(1f) - _e823)), min(_e827, (vec2(1f) - _e828)));
    let _e833 = fade;
    let _e835 = edge_2[0u];
    let _e837 = edge_2[1u];
    confidence = (_e833 * smoothstep(0f, 0.06f, min(_e835, _e837)));
    let _e841 = hi_3;
    let _e842 = reach_1;
    let _e846 = confidence;
    confidence = (_e846 * (1f - smoothstep(0.75f, 1f, (_e841 / _e842))));
    let _e848 = c_6;
    let _e849 = max(_e848, vec3<f32>(0f, 0f, 0f));
    let _e850 = confidence;
    let _e852 = settings[0u];
    return vec4<f32>(_e849.x, _e849.y, _e849.z, (_e850 * _e852));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_1: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: f32;
    var baked: vec4<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_1: vec4<f32>;
    var a004_: f32;
    var ab: vec2<f32>;
    var layers: f32;
    var grid_2: vec2<f32>;
    var pitch_3: f32;
    var r_3: vec3<f32>;
    var prefiltered: vec3<f32>;
    var irradianceOverPi: vec3<f32>;
    var rest: f32;
    var probes: i32;
    var i_6: i32;
    var w_1: f32;
    var param_93: i32;
    var param_94: vec3<f32>;
    var scale: f32;
    var param_95: i32;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: f32;
    var param_100: vec2<f32>;
    var param_101: f32;
    var param_102: f32;
    var param_103: vec2<f32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var param_106: vec2<f32>;
    var param_107: f32;
    var param_108: vec2<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var param_111: vec2<f32>;
    var param_112: f32;
    var param_113: f32;
    var param_114: vec2<f32>;
    var param_115: vec3<f32>;
    var param_116: f32;
    var param_117: vec2<f32>;
    var param_118: f32;
    var param_119: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: f32;
    var lut: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e398 = unnamed_1.localLights[0i][1u];
    intensity = _e398;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e399 = (*n_10);
    param_88 = _e399;
    let _e400 = (*v_5);
    param_89 = _e400;
    let _e401 = (*roughness_5);
    param_90 = _e401;
    let _e402 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_88), (&param_89), (&param_90));
    traced = _e402;
    let _e403 = screenOcclusion_u0028_();
    let _e404 = (*ao_1);
    (*ao_1) = (_e404 * _e403);
    let _e406 = (*n_10);
    param_91 = _e406;
    let _e407 = (*v_5);
    param_92 = _e407;
    let _e408 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_91), (&param_92));
    baked = _e408;
    let _e409 = intensity;
    if (_e409 < 0f) {
        let _e411 = baked;
        let _e414 = baked[3u];
        let _e417 = (*base_2);
        let _e419 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e411.xyz, vec3(_e414)) * _e417) * (1f - _e419));
        let _e423 = traced[3u];
        if (_e423 > 0f) {
            let _e425 = (*n_10);
            let _e426 = (*v_5);
            nv = clamp(dot(_e425, _e426), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e429 = (*roughness_5);
            let _e430 = c0_;
            let _e432 = c1_;
            q_1 = ((_e430 * _e429) + _e432);
            let _e435 = q_1[0u];
            let _e437 = q_1[0u];
            let _e439 = nv;
            let _e444 = q_1[0u];
            let _e447 = q_1[1u];
            a004_ = ((min((_e435 * _e437), exp2((-9.28f * _e439))) * _e444) + _e447);
            let _e449 = a004_;
            let _e451 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e449) + _e451.zw);
            let _e454 = traced;
            let _e457 = traced[3u];
            let _e459 = (*base_2);
            let _e460 = (*metallic_1);
            let _e464 = ab[0u];
            let _e467 = ab[1u];
            let _e468 = (*metallic_1);
            let _e474 = (*ao_1);
            (*reflection_1) = (((_e454.xyz * _e457) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e459, vec3(_e460)) * _e464) + vec3((_e467 * mix(1f, 1f, _e468))))) * _e474);
        }
        let _e476 = ambient;
        let _e477 = (*ao_1);
        let _e479 = (*reflection_1);
        return ((_e476 * _e477) + _e479);
    }
    let _e484 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e484, 1f);
    let _e486 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e486));
    let _e489 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e489).x) / 6f);
    let _e497 = unnamed_1.bakedLight[3i][3u];
    if (_e497 > 0f) {
        let _e502 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e502;
        let _e503 = textureDimensions(environmentMapTexture, 0i);
        let _e506 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e503)) / vec2(_e506));
    }
    let _e509 = (*v_5);
    let _e511 = (*n_10);
    r_3 = reflect(-(_e509), _e511);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e516 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e516);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e518 = i_6;
        if (_e518 < 4i) {
            let _e520 = i_6;
            let _e521 = probes;
            let _e523 = rest;
            if ((_e520 >= _e521) || (_e523 <= 0f)) {
                break;
            }
            let _e526 = i_6;
            param_93 = _e526;
            let _e527 = world_1;
            param_94 = _e527;
            let _e528 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_93), (&param_94));
            let _e529 = rest;
            w_1 = min(_e528, _e529);
            let _e531 = w_1;
            if (_e531 <= 0f) {
                continue;
            }
            let _e533 = w_1;
            let _e534 = i_6;
            let _e540 = unnamed_1.reflectionData[(5i + (2i * _e534))][3u];
            scale = (_e533 * _e540);
            let _e542 = scale;
            let _e543 = i_6;
            param_95 = _e543;
            let _e544 = world_1;
            param_96 = _e544;
            let _e545 = r_3;
            param_97 = _e545;
            let _e546 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_95), (&param_96), (&param_97));
            param_98 = _e546;
            let _e547 = pitch_3;
            param_99 = _e547;
            let _e548 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_98), (&param_99));
            let _e549 = i_6;
            param_100 = _e548;
            param_101 = f32((_e549 + 1i));
            let _e552 = (*roughness_5);
            param_102 = _e552;
            let _e553 = grid_2;
            param_103 = _e553;
            let _e554 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_100), (&param_101), (&param_102), (&param_103));
            let _e556 = prefiltered;
            prefiltered = (_e556 + (_e554 * _e542));
            let _e558 = scale;
            let _e559 = (*n_10);
            param_104 = _e559;
            let _e560 = pitch_3;
            param_105 = _e560;
            let _e561 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_104), (&param_105));
            let _e562 = i_6;
            param_106 = _e561;
            param_107 = f32((_e562 + 1i));
            let _e565 = grid_2;
            param_108 = _e565;
            let _e566 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_106), (&param_107), (&param_108));
            let _e568 = irradianceOverPi;
            irradianceOverPi = (_e568 + (_e566 * _e558));
            let _e570 = w_1;
            let _e571 = rest;
            rest = (_e571 - _e570);
            continue;
        } else {
            break;
        }
        continuing {
            let _e573 = i_6;
            i_6 = (_e573 + 1i);
        }
    }
    let _e575 = rest;
    if (_e575 > 0f) {
        let _e577 = rest;
        let _e578 = intensity;
        let _e580 = r_3;
        param_109 = _e580;
        let _e581 = pitch_3;
        param_110 = _e581;
        let _e582 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_109), (&param_110));
        param_111 = _e582;
        param_112 = 0f;
        let _e583 = (*roughness_5);
        param_113 = _e583;
        let _e584 = grid_2;
        param_114 = _e584;
        let _e585 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_111), (&param_112), (&param_113), (&param_114));
        let _e587 = prefiltered;
        prefiltered = (_e587 + (_e585 * (_e577 * _e578)));
        let _e589 = rest;
        let _e590 = intensity;
        let _e592 = (*n_10);
        param_115 = _e592;
        let _e593 = pitch_3;
        param_116 = _e593;
        let _e594 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_115), (&param_116));
        param_117 = _e594;
        param_118 = 0f;
        let _e595 = grid_2;
        param_119 = _e595;
        let _e596 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_117), (&param_118), (&param_119));
        let _e598 = irradianceOverPi;
        irradianceOverPi = (_e598 + (_e596 * (_e589 * _e590)));
    }
    let _e601 = baked[3u];
    if (_e601 > 0f) {
        let _e603 = baked;
        let _e606 = irradianceOverPi;
        dark = min(1f, (dot(_e603.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e606, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e611 = dark;
        let _e613 = baked[3u];
        let _e615 = prefiltered;
        prefiltered = (_e615 * mix(1f, _e611, _e613));
        let _e617 = irradianceOverPi;
        let _e618 = baked;
        let _e621 = baked[3u];
        irradianceOverPi = mix(_e617, _e618.xyz, vec3(_e621));
    }
    let _e624 = (*n_10);
    param_120 = _e624;
    let _e625 = r_3;
    param_121 = _e625;
    let _e626 = (*roughness_5);
    param_122 = _e626;
    let _e627 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_120), (&param_121), (&param_122));
    liveLight = _e627;
    let _e628 = prefiltered;
    let _e630 = liveLight[3u];
    let _e633 = liveLight;
    let _e636 = traced;
    let _e639 = traced[3u];
    prefiltered = mix(((_e628 * (1f - _e630)) + _e633.xyz), _e636.xyz, vec3(_e639));
    let _e642 = (*n_10);
    let _e643 = (*v_5);
    let _e646 = (*roughness_5);
    param_123 = vec2<f32>(clamp(dot(_e642, _e643), 0f, 1f), _e646);
    let _e648 = pitch_3;
    param_124 = _e648;
    let _e649 = innerTile_u0028_vf2_u003b_f1_u003b((&param_123), (&param_124));
    lut = _e649;
    let _e650 = lut;
    let _e652 = grid_2;
    let _e654 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e650 + vec2<f32>(0f, 7f)) / _e652), 0f);
    ab_1 = _e654.xy;
    let _e656 = (*base_2);
    let _e657 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e656, vec3(_e657));
    let _e660 = f0_;
    let _e662 = ab_1[0u];
    let _e665 = ab_1[1u];
    let _e666 = (*metallic_1);
    f_2 = ((_e660 * _e662) + vec3((_e665 * mix(1f, 1f, _e666))));
    let _e671 = (*ao_1);
    let _e672 = prefiltered;
    let _e674 = f_2;
    (*reflection_1) = ((_e672 * _e671) * _e674);
    let _e676 = (*reflection_1);
    let _e677 = (*ao_1);
    let _e678 = irradianceOverPi;
    let _e680 = (*base_2);
    let _e682 = (*metallic_1);
    let _e685 = f_2;
    return (_e676 + ((((_e678 * _e677) * _e680) * (1f - _e682)) * (vec3(1f) - _e685)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e331 = (*areaShare);
    (*areaShare) = clamp(_e331, 0.000001f, 0.9999f);
    let _e333 = (*upright);
    let _e334 = (*upright);
    let _e336 = (*areaShare);
    if ((_e333 * _e334) > _e336) {
        let _e338 = (*upright);
        return max(_e338, 0f);
    }
    let _e340 = (*upright);
    let _e341 = (*upright);
    areaSlope = sqrt(max((1f - (_e340 * _e341)), 0.000001f));
    let _e346 = (*areaShare);
    areaCot = sqrt(((1f / _e346) - 1f));
    let _e350 = areaCot;
    let _e352 = (*upright);
    let _e354 = areaSlope;
    areaCut = clamp(((-(_e350) * _e352) / _e354), -1f, 1f);
    let _e357 = areaSlope;
    let _e358 = areaCut;
    let _e359 = areaCut;
    areaChord = (_e357 * sqrt((1f - (_e358 * _e359))));
    let _e364 = (*upright);
    let _e365 = areaCut;
    let _e368 = areaCot;
    let _e369 = areaChord;
    let _e372 = (*areaShare);
    let _e374 = areaChord;
    let _e375 = areaCot;
    areaSum = ((((_e364 * acos(_e365)) - (_e368 * _e369)) * _e372) + atan2(_e374, _e375));
    let _e378 = areaSum;
    let _e379 = (*areaShare);
    return max(0f, (_e378 / (3.1415927f * _e379)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_14: f32;

    let _e329 = (*a_2);
    let _e330 = (*b_1);
    areaPerp = cross(_e329, _e330);
    let _e332 = areaPerp;
    areaSine = length(_e332);
    let _e334 = areaPerp;
    let _e335 = areaSine;
    if (_e335 > 0.0001f) {
        let _e337 = areaSine;
        let _e338 = (*a_2);
        let _e339 = (*b_1);
        let _e342 = areaSine;
        local_14 = (atan2(_e337, dot(_e338, _e339)) / _e342);
    } else {
        local_14 = 1f;
    }
    let _e344 = local_14;
    return (_e334 * _e344);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_2: vec3<f32>;
    var c_7: vec3<f32>;
    var d_8: vec3<f32>;
    var total_1: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var local_15: vec3<f32>;

    let _e341 = (*areaCenter);
    let _e342 = (*areaSide);
    let _e344 = (*areaRise);
    a_3 = normalize(((_e341 - _e342) - _e344));
    let _e347 = (*areaCenter);
    let _e348 = (*areaSide);
    let _e350 = (*areaRise);
    b_2 = normalize(((_e347 + _e348) - _e350));
    let _e353 = (*areaCenter);
    let _e354 = (*areaSide);
    let _e356 = (*areaRise);
    c_7 = normalize(((_e353 + _e354) + _e356));
    let _e359 = (*areaCenter);
    let _e360 = (*areaSide);
    let _e362 = (*areaRise);
    d_8 = normalize(((_e359 - _e360) + _e362));
    let _e365 = a_3;
    param_125 = _e365;
    let _e366 = b_2;
    param_126 = _e366;
    let _e367 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    let _e368 = b_2;
    param_127 = _e368;
    let _e369 = c_7;
    param_128 = _e369;
    let _e370 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    let _e372 = c_7;
    param_129 = _e372;
    let _e373 = d_8;
    param_130 = _e373;
    let _e374 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_129), (&param_130));
    let _e376 = d_8;
    param_131 = _e376;
    let _e377 = a_3;
    param_132 = _e377;
    let _e378 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    total_1 = ((((_e367 + _e370) + _e374) + _e378) * 0.5f);
    let _e381 = total_1;
    let _e382 = (*areaCenter);
    if (dot(_e381, _e382) < 0f) {
        let _e385 = total_1;
        local_15 = -(_e385);
    } else {
        let _e387 = total_1;
        local_15 = _e387;
    }
    let _e388 = local_15;
    return _e388;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_2: f32;
    var local_16: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var nl: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var a2_: f32;
    var f_3: f32;
    var smith: f32;
    var areaLobe: f32;
    var areaFilled: f32;
    var areaRough: f32;
    var areaAcross: vec3<f32>;
    var local_17: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_18: f32;
    var param_140: f32;
    var param_141: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e377 = (*v_6);
    let _e379 = (*n_11);
    areaMirror = reflect(-(_e377), _e379);
    let _e381 = areaMirror;
    let _e382 = (*areaFacing);
    slant_1 = dot(_e381, _e382);
    let _e384 = (*areaCenter_1);
    let _e385 = (*areaFacing);
    areaAhead = dot(_e384, _e385);
    let _e387 = slant_1;
    if (_e387 < -0.0001f) {
        let _e389 = areaAhead;
        let _e390 = slant_1;
        local_16 = (_e389 / _e390);
    } else {
        let _e392 = (*areaCenter_1);
        local_16 = (10000f * length(_e392));
    }
    let _e395 = local_16;
    reach_2 = _e395;
    let _e396 = areaMirror;
    let _e397 = reach_2;
    let _e399 = (*areaCenter_1);
    areaPoint = ((_e396 * _e397) - _e399);
    let _e401 = (*areaCenter_1);
    let _e402 = (*areaSide_1);
    let _e403 = areaPoint;
    let _e404 = (*areaSide_1);
    let _e406 = (*areaSide_1);
    let _e407 = (*areaSide_1);
    let _e413 = (*areaRise_1);
    let _e414 = areaPoint;
    let _e415 = (*areaRise_1);
    let _e417 = (*areaRise_1);
    let _e418 = (*areaRise_1);
    nearest_1 = ((_e401 + (_e402 * clamp((dot(_e403, _e404) / dot(_e406, _e407)), -1f, 1f))) + (_e413 * clamp((dot(_e414, _e415) / dot(_e417, _e418)), -1f, 1f)));
    let _e424 = nearest_1;
    l = normalize(_e424);
    let _e426 = (*v_6);
    let _e427 = l;
    param_133 = (_e426 + _e427);
    let _e429 = (*n_11);
    param_134 = _e429;
    let _e430 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    h_3 = _e430;
    let _e431 = (*n_11);
    let _e432 = l;
    nl = clamp(dot(_e431, _e432), 0f, 1f);
    let _e435 = (*n_11);
    let _e436 = (*v_6);
    nv_1 = clamp(dot(_e435, _e436), 0f, 1f);
    let _e439 = (*n_11);
    let _e440 = h_3;
    nh = clamp(dot(_e439, _e440), 0f, 1f);
    let _e443 = (*v_6);
    let _e444 = h_3;
    vh = clamp(dot(_e443, _e444), 0f, 1f);
    let _e447 = (*roughness_6);
    let _e448 = (*roughness_6);
    let _e450 = (*roughness_6);
    let _e452 = (*roughness_6);
    a2_ = (((_e447 * _e448) * _e450) * _e452);
    let _e454 = nh;
    let _e455 = nh;
    let _e458 = a2_;
    let _e459 = nh;
    let _e461 = nh;
    f_3 = ((1f - (_e454 * _e455)) + ((_e458 * _e459) * _e461));
    let _e464 = nl;
    let _e465 = nv_1;
    let _e466 = nv_1;
    let _e468 = a2_;
    let _e471 = a2_;
    let _e475 = nv_1;
    let _e476 = nl;
    let _e477 = nl;
    let _e479 = a2_;
    let _e482 = a2_;
    smith = ((_e464 * sqrt((((_e465 * _e466) * (1f - _e468)) + _e471))) + (_e475 * sqrt((((_e476 * _e477) * (1f - _e479)) + _e482))));
    let _e487 = smith;
    if (_e487 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e489 = a2_;
    let _e490 = f_3;
    let _e492 = f_3;
    let _e495 = smith;
    let _e498 = nl;
    areaLobe = (((_e489 / ((3.1415927f * _e490) * _e492)) * (0.5f / _e495)) * _e498);
    let _e500 = areaLobe;
    let _e501 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e500 * _e501), 50f))));
    let _e507 = (*roughness_6);
    areaRough = smoothstep(0.65f, 0.9f, _e507);
    let _e509 = areaRough;
    if (_e509 < 1f) {
        let _e511 = (*v_6);
        let _e512 = (*n_11);
        let _e515 = (*n_11)[0u];
        if (abs(_e515) < 0.9f) {
            let _e518 = (*n_11);
            local_17 = normalize(cross(_e518, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e521 = (*n_11);
            local_17 = normalize(cross(_e521, vec3<f32>(0f, 1f, 0f)));
        }
        param_135 = cross(_e511, _e512);
        let _e524 = local_17;
        param_136 = _e524;
        let _e525 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
        areaAcross = _e525;
        let _e526 = (*roughness_6);
        let _e528 = (*roughness_6);
        areaWide = ((2f * _e526) * _e528);
        let _e530 = areaWide;
        let _e531 = nv_1;
        areaNarrow = (_e530 * max(_e531, 0.05f));
        let _e534 = areaAcross;
        let _e535 = areaWide;
        let _e537 = (_e534 / vec3(_e535));
        let _e538 = areaAcross;
        let _e539 = areaMirror;
        let _e541 = areaNarrow;
        let _e543 = (cross(_e538, _e539) / vec3(_e541));
        let _e544 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e537.x, _e537.y, _e537.z), vec3<f32>(_e543.x, _e543.y, _e543.z), vec3<f32>(_e544.x, _e544.y, _e544.z)));
        let _e559 = areaSqueeze;
        let _e560 = (*areaCenter_1);
        let _e562 = areaSqueeze;
        let _e563 = (*areaSide_1);
        let _e565 = areaSqueeze;
        let _e566 = (*areaRise_1);
        param_137 = (_e559 * _e560);
        param_138 = (_e562 * _e563);
        param_139 = (_e565 * _e566);
        let _e568 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_137), (&param_138), (&param_139));
        areaGathered = _e568;
        let _e569 = areaGathered;
        areaShare_1 = length(_e569);
        let _e571 = areaSqueeze;
        let _e572 = l;
        areaToward = (_e571 * _e572);
        let _e574 = areaToward;
        let _e575 = areaToward;
        areaSpread = dot(_e574, _e575);
        let _e578 = areaToward[2u];
        let _e580 = areaWide;
        let _e582 = areaNarrow;
        let _e584 = areaSpread;
        let _e586 = areaSpread;
        areaDensity = (max(_e578, 0f) / ((((3.1415927f * _e580) * _e582) * _e584) * _e586));
        let _e589 = areaShare_1;
        if (_e589 > 0.000000001f) {
            let _e591 = areaShare_1;
            let _e594 = areaGathered[2u];
            let _e595 = areaShare_1;
            let _e597 = areaShare_1;
            param_140 = (_e594 / _e595);
            param_141 = (_e597 / 3.1415927f);
            let _e599 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_140), (&param_141));
            let _e601 = areaLobe;
            let _e602 = areaDensity;
            local_18 = (((_e591 / 3.1415927f) * _e599) * min((_e601 / max(_e602, 0.000000001f)), 1.5f));
        } else {
            local_18 = 0f;
        }
        let _e607 = local_18;
        areaInLobe = _e607;
        let _e608 = areaInLobe;
        let _e609 = areaFilled;
        let _e610 = areaRough;
        areaFilled = mix(_e608, _e609, _e610);
    }
    let _e612 = vh;
    schlick = pow((1f - _e612), 5f);
    let _e615 = schlick;
    let _e620 = (*base_3);
    let _e621 = schlick;
    let _e624 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e615)))), mix(_e620, vec3<f32>(1f, 1f, 1f), vec3(_e621)), vec3(_e624));
    let _e627 = areaFresnel;
    let _e628 = (*highlight);
    let _e629 = areaFilled;
    let _e632 = (*solidAngle);
    return (_e627 * (((_e628 * _e629) * 3.1415927f) / max(_e632, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_7: ptr<function, f32>) -> f32 {
    var k_3: i32;
    var before_1: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e333 = (*at_7);
    (*at_7) = clamp(_e333, 0f, 8f);
    let _e335 = (*at_7);
    k_3 = min(i32(_e335), 7i);
    let _e338 = k_3;
    if (_e338 == 0i) {
        local_19 = 0f;
    } else {
        let _e340 = k_3;
        if (_e340 <= 4i) {
            let _e342 = k_3;
            let _e345 = (*smokeNear)[(_e342 - 1i)];
            local_20 = _e345;
        } else {
            let _e346 = k_3;
            let _e349 = (*smokeFar)[(_e346 - 5i)];
            local_20 = _e349;
        }
        let _e350 = local_20;
        local_19 = _e350;
    }
    let _e351 = local_19;
    before_1 = _e351;
    let _e352 = k_3;
    if (_e352 < 4i) {
        let _e354 = k_3;
        let _e356 = (*smokeNear)[_e354];
        local_21 = _e356;
    } else {
        let _e357 = k_3;
        let _e360 = (*smokeFar)[(_e357 - 4i)];
        local_21 = _e360;
    }
    let _e361 = local_21;
    smokeAfter = _e361;
    let _e362 = before_1;
    let _e363 = smokeAfter;
    let _e364 = (*at_7);
    let _e365 = k_3;
    return exp(-(mix(_e362, _e363, (_e364 - f32(_e365)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e325 = (*index_2);
    let _e327 = (*index_2);
    let _e331 = textureLoad(localLightDataTexture, vec2<i32>((_e325 & 255i), (_e327 >> u32(8i))), 0i);
    return _e331;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_2: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_8: f32;
    var param_142: i32;
    var param_143: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_22: vec2<f32>;
    var uv_5: vec2<f32>;
    var first_1: vec2<f32>;
    var f_4: vec2<f32>;
    var origin_1: vec2<i32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n_12: i32;
    var smokeStep: vec2<i32>;
    var texel_2: vec2<i32>;
    var share_1: f32;
    var local_23: f32;
    var local_24: f32;
    var param_144: vec4<f32>;
    var param_145: vec4<f32>;
    var param_146: f32;
    var phi_2855_: bool;
    var phi_2874_: bool;

    let _e352 = unnamed_1.localLights[1i][3u];
    let _e354 = (*i_7);
    let _e358 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e352) + (3i * (_e354 - i32(_e358))));
    let _e363 = (*ray_2);
    let _e365 = smokeMore;
    param_142 = (_e365 + 1i);
    let _e367 = lightTexel_u0028_i1_u003b((&param_142));
    let _e370 = smokeMore;
    param_143 = (_e370 + 2i);
    let _e372 = lightTexel_u0028_i1_u003b((&param_143));
    at_8 = ((length(_e363) - _e367.w) * _e372.w);
    let _e375 = at_8;
    if (_e375 <= 0f) {
        return 1f;
    }
    let _e377 = (*ray_2);
    let _e379 = (*ray_2)[0u];
    let _e382 = (*ray_2)[1u];
    let _e386 = (*ray_2)[2u];
    o_1 = (_e377 / vec3(max(((abs(_e379) + abs(_e382)) + abs(_e386)), 0.000000001f)));
    let _e393 = o_1[2u];
    if (_e393 >= 0f) {
        let _e395 = o_1;
        local_22 = _e395.xy;
    } else {
        let _e397 = o_1;
        let _e403 = o_1[0u];
        let _e407 = o_1[1u];
        local_22 = ((vec2(1f) - abs(_e397.yx)) * vec2<f32>(select(-1f, 1f, (_e403 >= 0f)), select(-1f, 1f, (_e407 >= 0f))));
    }
    let _e412 = local_22;
    q_2 = _e412;
    let _e413 = q_2;
    uv_5 = ((((_e413 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e420 = uv_5;
    first_1 = floor(_e420);
    let _e422 = uv_5;
    let _e423 = first_1;
    f_4 = (_e422 - _e423);
    let _e428 = unnamed_1.smokeMap[3i][0u];
    let _e430 = (*smokeSlot);
    let _e443 = unnamed_1.smokeMap[3i][1u];
    let _e445 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e428) + (128i * (_e430 - (i32(floor((f32(_e430) / f32(2i)))) * 2i)))), (i32(_e443) + (64i * (_e445 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_12 = 0i;
    loop {
        let _e450 = n_12;
        if (_e450 < 4i) {
            let _e452 = n_12;
            let _e454 = n_12;
            smokeStep = vec2<i32>((_e452 & 1i), (_e454 >> u32(1i)));
            let _e458 = first_1;
            let _e460 = smokeStep;
            texel_2 = (vec2<i32>(_e458) + _e460);
            let _e463 = smokeStep[0u];
            if (_e463 == 1i) {
                let _e466 = f_4[0u];
                local_23 = _e466;
            } else {
                let _e468 = f_4[0u];
                local_23 = (1f - _e468);
            }
            let _e470 = local_23;
            let _e472 = smokeStep[1u];
            if (_e472 == 1i) {
                let _e475 = f_4[1u];
                local_24 = _e475;
            } else {
                let _e477 = f_4[1u];
                local_24 = (1f - _e477);
            }
            let _e479 = local_24;
            share_1 = (_e470 * _e479);
            let _e482 = texel_2[0u];
            let _e483 = (_e482 < 0i);
            phi_2855_ = _e483;
            if !(_e483) {
                let _e486 = texel_2[0u];
                phi_2855_ = (_e486 > 63i);
            }
            let _e489 = phi_2855_;
            if _e489 {
                let _e491 = texel_2[0u];
                let _e494 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e491, 0i, 63i), (63i - _e494));
            }
            let _e498 = texel_2[1u];
            let _e499 = (_e498 < 0i);
            phi_2874_ = _e499;
            if !(_e499) {
                let _e502 = texel_2[1u];
                phi_2874_ = (_e502 > 63i);
            }
            let _e505 = phi_2874_;
            if _e505 {
                let _e507 = texel_2[0u];
                let _e510 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e507), clamp(_e510, 0i, 63i));
            }
            let _e513 = origin_1;
            let _e514 = texel_2;
            texel_2 = (_e513 + (clamp(_e514, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e518 = share_1;
            let _e519 = texel_2;
            let _e520 = textureLoad(localLightDataTexture, _e519, 0i);
            let _e522 = smokeNear_1;
            smokeNear_1 = (_e522 + (_e520 * _e518));
            let _e524 = share_1;
            let _e525 = texel_2;
            let _e527 = textureLoad(localLightDataTexture, (_e525 + vec2<i32>(1i, 0i)), 0i);
            let _e529 = smokeFar_1;
            smokeFar_1 = (_e529 + (_e527 * _e524));
            continue;
        } else {
            break;
        }
        continuing {
            let _e531 = n_12;
            n_12 = (_e531 + 1i);
        }
    }
    let _e533 = smokeNear_1;
    param_144 = _e533;
    let _e534 = smokeFar_1;
    param_145 = _e534;
    let _e535 = at_8;
    param_146 = _e535;
    let _e536 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_144), (&param_145), (&param_146));
    return _e536;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_25: f32;

    let _e326 = (*gap_3);
    if (_e326 <= 0f) {
        local_25 = 1f;
    } else {
        let _e328 = (*gap_3);
        let _e330 = lightDepth;
        local_25 = exp((-(_e328) / max(_e330, 0.000001f)));
    }
    let _e334 = local_25;
    return _e334;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e324 = lightDepth;
    return (_e324 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_147: i32;
    var param_148: i32;
    var param_149: i32;
    var param_150: i32;

    let _e333 = unnamed_1.localLights[0i][0u];
    let _e336 = (*tile_1);
    at_9 = ((4i * i32(_e333)) + (4i * _e336));
    let _e339 = at_9;
    param_147 = _e339;
    let _e340 = lightTexel_u0028_i1_u003b((&param_147));
    let _e341 = at_9;
    param_148 = (_e341 + 1i);
    let _e343 = lightTexel_u0028_i1_u003b((&param_148));
    let _e344 = at_9;
    param_149 = (_e344 + 2i);
    let _e346 = lightTexel_u0028_i1_u003b((&param_149));
    let _e347 = at_9;
    param_150 = (_e347 + 3i);
    let _e349 = lightTexel_u0028_i1_u003b((&param_150));
    return mat4x4<f32>(vec4<f32>(_e340.x, _e340.y, _e340.z, _e340.w), vec4<f32>(_e343.x, _e343.y, _e343.z, _e343.w), vec4<f32>(_e346.x, _e346.y, _e346.z, _e346.w), vec4<f32>(_e349.x, _e349.y, _e349.z, _e349.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_26: i32;
    var param_153: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_154: i32;
    var p_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_3: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_155: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_156: f32;
    var b_3: f32;
    var param_157: f32;
    var c_8: f32;
    var param_158: f32;
    var d_9: f32;
    var param_159: f32;
    var phi_4341_: bool;
    var phi_4352_: bool;

    let _e373 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e373));
    let _e377 = size_5[0u];
    tile_2 = vec2((_e377 / 6f));
    let _e380 = (*setting);
    slot = (i32(_e380) - 1i);
    let _e384 = size_5[1u];
    let _e386 = tile_2[1u];
    rows = i32(((_e384 / _e386) + 0.5f));
    let _e390 = (*distanceToLight);
    let _e393 = tile_2[0u];
    footprint = ((2f * _e390) / _e393);
    let _e395 = (*shadowSpread);
    let _e396 = footprint;
    footprint = (_e396 * _e395);
    let _e398 = surfaceNormal_1;
    param_151 = _e398;
    param_152 = vec3<f32>(0f, 1f, 0f);
    let _e399 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_151), (&param_152));
    normal = _e399;
    let _e400 = normal;
    let _e401 = (*l_1);
    nl_1 = dot(_e400, _e401);
    let _e403 = nl_1;
    if (_e403 < 0f) {
        let _e405 = normal;
        normal = -(_e405);
    }
    let _e407 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e407 > 1f));
    let _e410 = world_1;
    let _e411 = shadowOffset;
    let _e413 = footprint;
    let _e414 = normal;
    let _e415 = nl_1;
    let _e416 = nl_1;
    let _e422 = towardLight;
    let _e423 = (*l_1);
    receiver = ((_e410 + _e411) + (((_e414 * sqrt(max(0f, (1f - (_e415 * _e416))))) + (_e423 * _e422)) * _e413));
    let _e428 = (*spot);
    if _e428 {
        local_26 = 0i;
    } else {
        let _e429 = receiver;
        let _e430 = (*position);
        param_153 = (_e429 - _e430);
        let _e432 = pointFace_u0028_vf3_u003b((&param_153));
        local_26 = _e432;
    }
    let _e433 = local_26;
    face_3 = _e433;
    let _e434 = slot;
    let _e435 = rows;
    let _e437 = face_3;
    let _e439 = slot;
    let _e440 = rows;
    cell_2 = vec2<i32>(((_e434 / _e435) + _e437), (_e439 - (i32(floor((f32(_e439) / f32(_e440)))) * _e440)));
    let _e450 = cell_2[1u];
    let _e453 = cell_2[0u];
    param_154 = ((6i * _e450) + _e453);
    let _e455 = localShadowMatrix_u0028_i1_u003b((&param_154));
    let _e456 = receiver;
    clip_3 = (_e455 * vec4<f32>(_e456.x, _e456.y, _e456.z, 1f));
    let _e463 = clip_3[3u];
    if (_e463 <= 0f) {
        return 1f;
    }
    let _e465 = clip_3;
    let _e468 = clip_3[3u];
    p_5 = (_e465.xyz / vec3(_e468));
    let _e472 = p_5[2u];
    let _e473 = (_e472 < 0f);
    phi_4341_ = _e473;
    if !(_e473) {
        let _e476 = p_5[2u];
        phi_4341_ = (_e476 > 1f);
    }
    let _e479 = phi_4341_;
    phi_4352_ = _e479;
    if !(_e479) {
        let _e481 = p_5;
        phi_4352_ = any((abs(_e481.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e487 = phi_4352_;
    if _e487 {
        return 1f;
    }
    let _e488 = p_5;
    uv_6 = ((_e488.xy * 0.5f) + vec2(0.5f));
    let _e494 = uv_6[1u];
    uv_6[1u] = (1f - _e494);
    let _e497 = uv_6;
    let _e498 = tile_2;
    texel_3 = ((_e497 * _e498) - vec2(0.5f));
    let _e502 = texel_3;
    first_2 = (floor(_e502) + vec2(0.5f));
    let _e506 = tile_2;
    let _e507 = cell_2;
    origin_2 = (_e506 * vec2<f32>(_e507));
    let _e510 = origin_2;
    let _e511 = first_2;
    let _e512 = tile_2;
    let _e517 = size_5;
    lo_4 = ((_e510 + clamp(_e511, vec2<f32>(0.5f, 0.5f), (_e512 - vec2(0.5f)))) / _e517);
    let _e519 = origin_2;
    let _e520 = first_2;
    let _e523 = tile_2;
    let _e528 = size_5;
    hi_4 = ((_e519 + clamp((_e520 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e523 - vec2(0.5f)))) / _e528);
    let _e530 = texel_3;
    f_5 = fract(_e530);
    let _e533 = p_5[2u];
    z = (_e533 - 0.0000005f);
    let _e535 = lo_4;
    let _e536 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e535, 0f);
    let _e539 = hi_4[0u];
    let _e541 = lo_4[1u];
    let _e543 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e539, _e541), 0f);
    let _e546 = lo_4[0u];
    let _e548 = hi_4[1u];
    let _e550 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e546, _e548), 0f);
    let _e552 = hi_4;
    let _e553 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e552, 0f);
    storedDepth = vec4<f32>(_e536.x, _e543.x, _e550.x, _e553.x);
    let _e556 = entersSurface_u0028_();
    lightEnters = _e556;
    let _e557 = lightEnters;
    if _e557 {
        let _e559 = cell_2[1u];
        let _e562 = cell_2[0u];
        param_155 = ((6i * _e559) + _e562);
        let _e564 = localShadowMatrix_u0028_i1_u003b((&param_155));
        m = _e564;
        let _e567 = m[0][2u];
        let _e570 = m[1][2u];
        let _e573 = m[2][2u];
        alongZ = vec3<f32>(_e567, _e570, _e573);
        let _e577 = m[0][3u];
        let _e580 = m[1][3u];
        let _e583 = m[2][3u];
        alongW = vec3<f32>(_e577, _e580, _e583);
        let _e585 = alongZ;
        let _e586 = alongW;
        let _e588 = alongW;
        let _e589 = alongW;
        slope = (dot(_e585, _e586) / dot(_e588, _e589));
        let _e594 = m[3][2u];
        let _e595 = slope;
        let _e598 = m[3][3u];
        start_2 = (_e594 - (_e595 * _e598));
        let _e602 = clip_3[3u];
        let _e603 = start_2;
        let _e604 = storedDepth;
        let _e605 = slope;
        gap_4 = (vec4(_e602) - (vec4(_e603) / min((_e604 - vec4(_e605)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e614 = gap_4[0u];
        param_156 = _e614;
        let _e615 = pastOccluder_u0028_f1_u003b((&param_156));
        a_4 = _e615;
        let _e617 = gap_4[1u];
        param_157 = _e617;
        let _e618 = pastOccluder_u0028_f1_u003b((&param_157));
        b_3 = _e618;
        let _e620 = gap_4[2u];
        param_158 = _e620;
        let _e621 = pastOccluder_u0028_f1_u003b((&param_158));
        c_8 = _e621;
        let _e623 = gap_4[3u];
        param_159 = _e623;
        let _e624 = pastOccluder_u0028_f1_u003b((&param_159));
        d_9 = _e624;
    } else {
        let _e625 = z;
        let _e627 = storedDepth[0u];
        a_4 = step(_e625, _e627);
        let _e629 = z;
        let _e631 = storedDepth[1u];
        b_3 = step(_e629, _e631);
        let _e633 = z;
        let _e635 = storedDepth[2u];
        c_8 = step(_e633, _e635);
        let _e637 = z;
        let _e639 = storedDepth[3u];
        d_9 = step(_e637, _e639);
    }
    let _e641 = a_4;
    let _e642 = b_3;
    let _e644 = f_5[0u];
    let _e646 = c_8;
    let _e647 = d_9;
    let _e649 = f_5[0u];
    let _e652 = f_5[1u];
    let _e654 = (*setting);
    return mix(mix(mix(_e641, _e642, _e644), mix(_e646, _e647, _e649), _e652), 1f, fract(_e654));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_7: ptr<function, f32>, highlight_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_6: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_27: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e348 = (*v_7);
    let _e349 = (*l_2);
    param_160 = (_e348 + _e349);
    let _e351 = (*n_13);
    param_161 = _e351;
    let _e352 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    h_4 = _e352;
    let _e353 = (*n_13);
    let _e354 = (*l_2);
    nl_2 = clamp(dot(_e353, _e354), 0f, 1f);
    let _e357 = (*n_13);
    let _e358 = (*v_7);
    nv_2 = clamp(dot(_e357, _e358), 0f, 1f);
    let _e361 = (*n_13);
    let _e362 = h_4;
    nh_1 = clamp(dot(_e361, _e362), 0f, 1f);
    let _e365 = (*v_7);
    let _e366 = h_4;
    vh_1 = clamp(dot(_e365, _e366), 0f, 1f);
    let _e369 = (*roughness_7);
    let _e370 = (*roughness_7);
    alpha = (_e369 * _e370);
    let _e372 = alpha;
    let _e373 = alpha;
    a2_1 = (_e372 * _e373);
    let _e375 = nh_1;
    let _e376 = nh_1;
    let _e379 = a2_1;
    let _e380 = nh_1;
    let _e382 = nh_1;
    f_6 = ((1f - (_e375 * _e376)) + ((_e379 * _e380) * _e382));
    let _e385 = a2_1;
    let _e386 = f_6;
    let _e388 = f_6;
    distribution = (_e385 / ((3.1415927f * _e386) * _e388));
    let _e391 = nl_2;
    let _e392 = nv_2;
    let _e393 = nv_2;
    let _e395 = a2_1;
    let _e398 = a2_1;
    let _e402 = nv_2;
    let _e403 = nl_2;
    let _e404 = nl_2;
    let _e406 = a2_1;
    let _e409 = a2_1;
    smith_1 = ((_e391 * sqrt((((_e392 * _e393) * (1f - _e395)) + _e398))) + (_e402 * sqrt((((_e403 * _e404) * (1f - _e406)) + _e409))));
    let _e414 = smith_1;
    if (_e414 > 0f) {
        let _e416 = (*highlight_1);
        let _e417 = distribution;
        let _e419 = smith_1;
        local_27 = ((_e416 * _e417) * (0.5f / _e419));
    } else {
        local_27 = 0f;
    }
    let _e422 = local_27;
    specular = _e422;
    let _e423 = vh_1;
    schlick_1 = pow((1f - _e423), 5f);
    let _e426 = (*base_4);
    let _e429 = specular;
    let _e431 = schlick_1;
    dielectric = mix((_e426 / vec3(3.1415927f)), vec3(_e429), vec3((1f * (0.04f + (0.96f * _e431)))));
    let _e437 = (*base_4);
    let _e438 = schlick_1;
    let _e441 = specular;
    metal = (mix(_e437, vec3<f32>(1f, 1f, 1f), vec3(_e438)) * _e441);
    let _e443 = nl_2;
    let _e445 = dielectric;
    let _e446 = metal;
    let _e447 = (*metallic_3);
    return (mix(_e445, _e446, vec3(_e447)) * (3.1415927f * _e443));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e328 = (*scatter)[0u];
    let _e330 = (*scatter)[1u];
    let _e332 = (*scatter)[2u];
    mostScatter = max(_e328, max(_e330, _e332));
    let _e335 = (*shadow_1);
    let _e338 = mostScatter;
    let _e339 = (*scatter);
    return pow(vec3(max(_e335, 0.00001f)), clamp((vec3(_e338) / max(_e339, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_8: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_164: vec3<f32>;
    var param_165: f32;
    var param_166: f32;
    var param_167: f32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;

    let _e346 = (*v_8);
    let _e347 = (*l_3);
    param_162 = (_e346 + _e347);
    let _e349 = (*n_14);
    param_163 = _e349;
    let _e350 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_162), (&param_163));
    h_5 = _e350;
    let _e351 = (*n_14);
    let _e352 = (*l_3);
    let _e355 = (*smoothNormal);
    let _e356 = (*l_3);
    let _e359 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e351, _e352)), vec3(dot(_e355, _e356)), min((_e359 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e363 = facing_1;
    let _e364 = (*scatter_1);
    let _e366 = (*scatter_1);
    wrapLight = clamp(((_e363 + _e364) / (vec3(1f) + _e366)), vec3(0f), vec3(1f));
    let _e373 = wrapLight;
    let _e375 = (*scatter_1);
    let _e379 = (*scatter_1);
    let _e383 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e373, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e375)) * (vec3(2f) + _e379)) / (vec3(2f) + (_e383 * 2f)));
    let _e388 = (*v_8);
    let _e389 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e388, _e389), 0f, 1f)), 5f))));
    let _e397 = (*base_5);
    let _e398 = fresnel;
    let _e401 = wrapDiffuse;
    param_164 = vec3<f32>(0f, 0f, 0f);
    param_165 = 0f;
    let _e403 = (*roughness_8);
    param_166 = _e403;
    let _e404 = (*highlight_2);
    param_167 = _e404;
    let _e405 = (*n_14);
    param_168 = _e405;
    let _e406 = (*v_8);
    param_169 = _e406;
    let _e407 = (*l_3);
    param_170 = _e407;
    let _e408 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_164), (&param_165), (&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
    return (((_e397 * (1f - _e398)) * _e401) + _e408);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e326 = (*width_1);
    let _e328 = (*offset);
    let _e330 = (*offset);
    let _e332 = (*width_1);
    let _e333 = (*width_1);
    return ((0.3989423f / _e326) * exp((((-0.5f * _e328) * _e330) / (_e332 * _e333))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_9: ptr<function, f32>, highlight_3: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
    var sinL: f32;
    var sinV: f32;
    var cosD: f32;
    var lAcross: vec3<f32>;
    var vAcross: vec3<f32>;
    var cosPhi: f32;
    var cosHalf: f32;
    var width_2: f32;
    var scaleLean: f32;
    var sinSum: f32;
    var grazeWeight: f32;
    var hairPigment: vec3<f32>;
    var light_7: vec3<f32>;
    var param_171: f32;
    var param_172: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_173: f32;
    var param_174: f32;
    var edge_3: f32;
    var param_175: f32;
    var param_176: f32;
    var facing_2: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e360 = (*highlight_3);
    (*highlight_3) = (_e360 * 1f);
    let _e362 = (*t_2);
    let _e363 = (*l_4);
    sinL = clamp(dot(_e362, _e363), -1f, 1f);
    let _e366 = (*t_2);
    let _e367 = (*v_9);
    sinV = clamp(dot(_e366, _e367), -1f, 1f);
    let _e370 = sinV;
    let _e372 = sinL;
    cosD = cos((0.5f * abs((asin(_e370) - asin(_e372)))));
    let _e378 = (*l_4);
    let _e379 = sinL;
    let _e380 = (*t_2);
    lAcross = (_e378 - (_e380 * _e379));
    let _e383 = (*v_9);
    let _e384 = sinV;
    let _e385 = (*t_2);
    vAcross = (_e383 - (_e385 * _e384));
    let _e388 = lAcross;
    let _e389 = vAcross;
    let _e391 = lAcross;
    let _e392 = lAcross;
    let _e394 = vAcross;
    let _e395 = vAcross;
    cosPhi = (dot(_e388, _e389) * inverseSqrt(((dot(_e391, _e392) * dot(_e394, _e395)) + 0.000001f)));
    let _e401 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e401)), 0f, 1f));
    let _e406 = (*roughness_9);
    let _e407 = (*roughness_9);
    width_2 = max((_e406 * _e407), 0.03f);
    let _e412 = unnamed.drawFiber[1u];
    scaleLean = _e412;
    let _e413 = sinL;
    let _e414 = sinV;
    sinSum = (_e413 + _e414);
    let _e416 = (*v_9);
    let _e417 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e416, _e417))), 0f, 1f))), 5f);
    let _e425 = (*base_6);
    hairPigment = clamp(_e425, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e427 = (*highlight_3);
    let _e428 = sinSum;
    let _e429 = scaleLean;
    let _e432 = width_2;
    param_171 = _e432;
    param_172 = (_e428 + (2f * _e429));
    let _e433 = strandLobe_u0028_f1_u003b_f1_u003b((&param_171), (&param_172));
    let _e436 = cosHalf;
    let _e438 = grazeWeight;
    light_7 = vec3(((((_e427 * _e433) * 0.25f) * _e436) * (0.0465f + (0.9535f * _e438))));
    let _e443 = cosD;
    let _e445 = cosD;
    bentIndex = ((1.19f / _e443) + (0.36f * _e445));
    let _e448 = cosPhi;
    let _e451 = bentIndex;
    let _e454 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e448)) / _e451)) * _e454);
    let _e456 = cosD;
    let _e457 = h_6;
    let _e458 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e456 * sqrt(clamp((1f - (_e457 * _e458)), 0f, 1f)))), 5f))));
    let _e469 = hairPigment;
    let _e470 = h_6;
    let _e471 = h_6;
    let _e473 = bentIndex;
    let _e474 = bentIndex;
    let _e481 = cosD;
    passOnce = pow(_e469, vec3(((0.5f * sqrt(clamp((1f - ((_e470 * _e471) / (_e473 * _e474))), 0f, 1f))) / _e481)));
    let _e487 = unnamed.drawFiber[0u];
    let _e488 = width_2;
    let _e490 = sinSum;
    let _e491 = scaleLean;
    param_173 = (0.5f * _e488);
    param_174 = (_e490 - _e491);
    let _e493 = strandLobe_u0028_f1_u003b_f1_u003b((&param_173), (&param_174));
    let _e495 = cosPhi;
    let _e500 = passIn;
    let _e502 = passIn;
    let _e504 = passOnce;
    let _e506 = light_7;
    light_7 = (_e506 + (_e504 * ((((_e487 * _e493) * exp(((-3.65f * _e495) - 3.98f))) * _e500) * _e502)));
    let _e508 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e508)), 5f))));
    let _e515 = (*highlight_3);
    let _e516 = width_2;
    let _e518 = sinSum;
    let _e519 = scaleLean;
    param_175 = (2f * _e516);
    param_176 = (_e518 - (4f * _e519));
    let _e522 = strandLobe_u0028_f1_u003b_f1_u003b((&param_175), (&param_176));
    let _e524 = cosPhi;
    let _e529 = edge_3;
    let _e531 = edge_3;
    let _e533 = edge_3;
    let _e536 = hairPigment;
    let _e537 = cosD;
    let _e542 = light_7;
    light_7 = (_e542 + (pow(_e536, vec3((0.8f / _e537))) * (((((_e515 * _e522) * exp(((17f * _e524) - 16.78f))) * _e529) * _e531) * (1f - _e533))));
    let _e544 = vAcross;
    param_177 = _e544;
    let _e545 = (*v_9);
    param_178 = _e545;
    let _e546 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    facing_2 = _e546;
    let _e547 = facing_2;
    let _e548 = (*l_4);
    wrapLight_1 = clamp(((dot(_e547, _e548) + 1f) * 0.25f), 0f, 1f);
    let _e553 = hairPigment;
    pigmentLuma = max(dot(_e553, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e556 = hairPigment;
    let _e558 = wrapLight_1;
    let _e562 = hairPigment;
    let _e563 = pigmentLuma;
    let _e566 = (*shadow_2);
    let _e571 = light_7;
    light_7 = (_e571 + (((sqrt(_e556) * _e558) / vec3(3.1415927f)) * pow((_e562 / vec3(_e563)), vec3((1f - _e566)))));
    let _e573 = light_7;
    return (max(_e573, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_3: f32;
    var size_6: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area_2: f32;
    var local_28: vec3<f32>;
    var clearance: f32;
    var start_3: vec4<f32>;
    var k_4: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_7: vec2<f32>;
    var center_1: vec2<f32>;
    var d_10: f32;
    var offset_1: vec2<f32>;
    var expected: f32;
    var hit_3: vec4<f32>;
    var q_3: vec3<f32>;
    var gap_5: f32;
    var phi_1823_: bool;
    var phi_1831_: bool;
    var phi_1877_: bool;
    var phi_2009_: bool;
    var phi_2016_: bool;

    let _e357 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e357;
    let _e358 = reach_3;
    let _e360 = (NO_CONTACT_SHADOWS || (_e358 <= 0f));
    phi_1823_ = _e360;
    if !(_e360) {
        let _e364 = unnamed.drawLayers[1u];
        phi_1823_ = (_e364 > 0.5f);
    }
    let _e367 = phi_1823_;
    phi_1831_ = _e367;
    if !(_e367) {
        let _e369 = (*n_15);
        let _e370 = (*l_5);
        phi_1831_ = (dot(_e369, _e370) <= 0f);
    }
    let _e374 = phi_1831_;
    if _e374 {
        return 1f;
    }
    let _e375 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e375));
    let _e379 = unnamed_1.cameraViewProjection;
    let _e380 = (*p_6);
    origin_3 = (_e379 * vec4<f32>(_e380.x, _e380.y, _e380.z, 1f));
    let _e387 = unnamed_1.cameraViewProjection;
    let _e388 = (*l_5);
    let _e389 = reach_3;
    let _e390 = (_e388 * _e389);
    delta = (_e387 * vec4<f32>(_e390.x, _e390.y, _e390.z, 0f));
    let _e396 = origin_3;
    let _e397 = delta;
    end = (_e396 + _e397);
    let _e400 = origin_3[3u];
    let _e401 = (_e400 <= 0f);
    phi_1877_ = _e401;
    if !(_e401) {
        let _e404 = end[3u];
        phi_1877_ = (_e404 <= 0f);
    }
    let _e407 = phi_1877_;
    if _e407 {
        return 1f;
    }
    let _e408 = origin_3;
    let _e411 = origin_3[3u];
    screen = (_e408.xy / vec2(_e411));
    let _e414 = end;
    let _e417 = end[3u];
    let _e420 = screen;
    let _e422 = size_6;
    pixels = length((((_e414.xy / vec2(_e417)) - _e420) * (_e422 * 0.5f)));
    let _e426 = pixels;
    if (_e426 <= 1f) {
        return 1f;
    }
    let _e428 = pixels;
    weight_1 = smoothstep(1f, 4f, _e428);
    let _e430 = (*dpdx_);
    let _e431 = (*dpdy_);
    plane = cross(_e430, _e431);
    let _e433 = plane;
    let _e434 = plane;
    area_2 = dot(_e433, _e434);
    let _e436 = area_2;
    if (_e436 > 0.00000000000000000001f) {
        let _e438 = plane;
        let _e439 = area_2;
        local_28 = (_e438 * inverseSqrt(_e439));
    } else {
        let _e442 = (*n_15);
        local_28 = _e442;
    }
    let _e443 = local_28;
    plane = _e443;
    let _e444 = plane;
    let _e445 = (*l_5);
    if (dot(_e444, _e445) < 0f) {
        let _e448 = plane;
        plane = -(_e448);
    }
    let _e450 = reach_3;
    let _e452 = (*dpdx_);
    let _e454 = (*dpdy_);
    clearance = max((0.01f * _e450), (0.1f * min(length(_e452), length(_e454))));
    let _e459 = origin_3;
    let _e461 = unnamed_1.cameraViewProjection;
    let _e462 = plane;
    let _e463 = reach_3;
    let _e465 = (_e462 * (0.02f * _e463));
    start_3 = (_e459 + (_e461 * vec4<f32>(_e465.x, _e465.y, _e465.z, 0f)));
    k_4 = 1i;
    loop {
        let _e472 = k_4;
        if (_e472 <= 8i) {
            let _e474 = k_4;
            t_3 = (f32(_e474) / 8f);
            let _e477 = start_3;
            let _e478 = delta;
            let _e479 = t_3;
            clip_4 = (_e477 + (_e478 * _e479));
            let _e483 = clip_4[3u];
            if (_e483 <= 0f) {
                break;
            }
            let _e485 = clip_4;
            let _e488 = clip_4[3u];
            ndc_5 = (_e485.xyz / vec3(_e488));
            let _e491 = ndc_5;
            let _e495 = any((abs(_e491.xy) > vec2<f32>(1f, 1f)));
            phi_2009_ = _e495;
            if !(_e495) {
                let _e498 = ndc_5[2u];
                phi_2009_ = (_e498 < 0f);
            }
            let _e501 = phi_2009_;
            phi_2016_ = _e501;
            if !(_e501) {
                let _e504 = ndc_5[2u];
                phi_2016_ = (_e504 > 1f);
            }
            let _e507 = phi_2016_;
            if _e507 {
                break;
            }
            let _e508 = ndc_5;
            let _e513 = size_6;
            let _e515 = size_6;
            let _e522 = size_6;
            uv_7 = ((floor(clamp((((_e508.xy * 0.5f) + vec2(0.5f)) * _e513), vec2<f32>(0f, 0f), (_e515 - vec2(1f)))) + vec2(0.5f)) / _e522);
            let _e524 = uv_7;
            center_1 = ((_e524 * 2f) - vec2(1f));
            let _e529 = uv_7[1u];
            uv_7[1u] = (1f - _e529);
            let _e532 = uv_7;
            let _e533 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e532, 0f);
            d_10 = _e533.x;
            let _e535 = d_10;
            let _e537 = ndc_5[2u];
            if (_e535 <= _e537) {
                continue;
            }
            let _e539 = uv_7;
            let _e540 = size_6;
            let _e542 = gl_FragCoord_1;
            offset_1 = ((_e539 * _e540) - _e542.xy);
            let _e546 = gl_FragCoord_1[2u];
            let _e547 = (*depthSlope);
            let _e548 = offset_1;
            expected = (_e546 + dot(_e547, _e548));
            let _e551 = d_10;
            let _e552 = expected;
            let _e556 = gl_FragCoord_1[2u];
            let _e560 = offset_1[0u];
            let _e564 = offset_1[1u];
            if (abs((_e551 - _e552)) <= ((0.0000001f + (0.000002f * _e556)) * ((1f + abs(_e560)) + abs(_e564)))) {
                continue;
            }
            let _e570 = unnamed_1.cameraInverse;
            let _e571 = center_1;
            let _e572 = d_10;
            hit_3 = (_e570 * vec4<f32>(_e571.x, _e571.y, _e572, 1f));
            let _e578 = hit_3[3u];
            let _e579 = hit_3;
            let _e582 = (_e579.xyz / vec3(_e578));
            hit_3[0u] = _e582.x;
            hit_3[1u] = _e582.y;
            hit_3[2u] = _e582.z;
            let _e589 = hit_3;
            let _e591 = (*p_6);
            let _e593 = plane;
            let _e595 = clearance;
            if (dot((_e589.xyz - _e591), _e593) <= _e595) {
                continue;
            }
            let _e597 = (*p_6);
            let _e598 = plane;
            let _e600 = (*l_5);
            let _e601 = t_3;
            let _e604 = reach_3;
            q_3 = (_e597 + (((_e598 * 0.02f) + (_e600 * _e601)) * _e604));
            let _e608 = unnamed.camera;
            let _e610 = q_3;
            let _e613 = unnamed.camera;
            let _e615 = hit_3;
            gap_5 = (distance(_e608.xyz, _e610) - distance(_e613.xyz, _e615.xyz));
            let _e619 = gap_5;
            let _e620 = reach_3;
            let _e623 = gap_5;
            let _e624 = reach_3;
            if ((_e619 > (0.01f * _e620)) && (_e623 < _e624)) {
                let _e627 = k_4;
                let _e631 = weight_1;
                return mix(1f, (f32((_e627 - 1i)) / 8f), _e631);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e633 = k_4;
            k_4 = (_e633 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_8: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_4: f32;
    var count_4: f32;
    var size_7: f32;
    var radius: f32;
    var m_1: mat4x4<f32>;
    var c_9: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_8: vec2<f32>;
    var det: f32;
    var slope_1: vec2<f32>;
    var local_29: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_5: vec2<f32>;
    var hi_5: vec2<f32>;
    var v_10: f32;
    var lightEnters_1: bool;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_11: f32;
    var local_30: f32;
    var param_179: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_31: f32;
    var param_180: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_32: f32;
    var param_181: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_33: f32;
    var param_182: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_34: f32;
    var param_183: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_35: f32;
    var param_184: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_36: f32;
    var param_185: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_37: f32;
    var param_186: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_38: f32;
    var param_187: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_39: f32;
    var param_188: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_40: f32;
    var param_189: f32;
    var offset_13: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;
    var d_22: f32;
    var local_41: f32;
    var param_190: f32;

    let _e421 = (*i_8);
    let _e424 = unnamed_1.cascadeTexels[_e421];
    texel_4 = _e424;
    let _e427 = unnamed_1.cascadeView[3u];
    count_4 = _e427;
    let _e428 = textureDimensions(shadowMapTexture, 0i);
    size_7 = f32(vec2<i32>(_e428).y);
    let _e434 = unnamed_1.cascadeSettings[1u];
    let _e435 = texel_4;
    let _e436 = size_7;
    let _e439 = size_7;
    radius = max((_e434 / (_e435 * _e436)), (1.5f / _e439));
    let _e442 = (*i_8);
    let _e445 = unnamed_1.cascadeMatrices[_e442];
    m_1 = _e445;
    let _e446 = m_1;
    let _e447 = (*p_7);
    let _e448 = (*n_16);
    let _e449 = texel_4;
    let _e452 = (_e447 + (_e448 * (1.4f * _e449)));
    c_9 = (_e446 * vec4<f32>(_e452.x, _e452.y, _e452.z, 1f));
    let _e458 = m_1;
    let _e459 = (*dpdx_1);
    ex = (_e458 * vec4<f32>(_e459.x, _e459.y, _e459.z, 0f)).xyz;
    let _e466 = m_1;
    let _e467 = (*dpdy_1);
    ey = (_e466 * vec4<f32>(_e467.x, _e467.y, _e467.z, 0f)).xyz;
    let _e474 = ex;
    ux = (_e474.xy * 0.5f);
    let _e477 = ey;
    uy = (_e477.xy * 0.5f);
    let _e480 = c_9;
    uv_8 = ((_e480.xy * 0.5f) + vec2(0.5f));
    let _e486 = uv_8[1u];
    uv_8[1u] = (1f - _e486);
    let _e490 = ux[1u];
    ux[1u] = -(_e490);
    let _e494 = uy[1u];
    uy[1u] = -(_e494);
    let _e498 = ux[0u];
    let _e500 = uy[1u];
    let _e503 = ux[1u];
    let _e505 = uy[0u];
    det = ((_e498 * _e500) - (_e503 * _e505));
    let _e508 = det;
    if (abs(_e508) > 0.00000000000001f) {
        let _e512 = ex[2u];
        let _e514 = uy[1u];
        let _e517 = ey[2u];
        let _e519 = ux[1u];
        let _e523 = ey[2u];
        let _e525 = ux[0u];
        let _e528 = ex[2u];
        let _e530 = uy[0u];
        let _e534 = det;
        local_29 = (vec2<f32>(((_e512 * _e514) - (_e517 * _e519)), ((_e523 * _e525) - (_e528 * _e530))) / vec2(_e534));
    } else {
        local_29 = vec2<f32>(0f, 0f);
    }
    let _e537 = local_29;
    slope_1 = _e537;
    let _e538 = radius;
    let _e540 = texel_4;
    let _e542 = size_7;
    let _e544 = (*i_8);
    let _e547 = unnamed_1.cascadeDepths[_e544];
    limit_2 = ((((4f * _e538) * _e540) * _e542) / _e547);
    let _e550 = c_9[2u];
    let _e551 = texel_4;
    let _e553 = (*i_8);
    let _e556 = unnamed_1.cascadeDepths[_e553];
    let _e559 = slope_1;
    let _e561 = size_7;
    let _e563 = limit_2;
    z_1 = ((_e550 - ((0.6f * _e551) / _e556)) - min((length(_e559) / _e561), _e563));
    let _e566 = size_7;
    lo_5 = vec2((0.5f / _e566));
    let _e569 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e569);
    v_10 = 0f;
    let _e571 = entersSurface_u0028_();
    lightEnters_1 = _e571;
    let _e572 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e572);
    let _e574 = uv_8;
    let _e575 = offset_2;
    let _e577 = lo_5;
    let _e578 = hi_5;
    q_4 = clamp((_e574 + _e575), _e577, _e578);
    let _e580 = z_1;
    let _e581 = slope_1;
    let _e582 = offset_2;
    let _e584 = limit_2;
    let _e586 = limit_2;
    plane_1 = (_e580 + clamp(dot(_e581, _e582), -(_e584), _e586));
    let _e589 = (*i_8);
    let _e592 = q_4[0u];
    let _e594 = count_4;
    let _e597 = q_4[1u];
    let _e599 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e589) + _e592) / _e594), _e597), 0f);
    d_11 = _e599.x;
    let _e601 = lightEnters_1;
    if _e601 {
        let _e602 = plane_1;
        let _e603 = d_11;
        let _e605 = (*i_8);
        let _e608 = unnamed_1.cascadeDepths[_e605];
        param_179 = ((_e602 - _e603) * _e608);
        let _e610 = pastOccluder_u0028_f1_u003b((&param_179));
        local_30 = _e610;
    } else {
        let _e611 = plane_1;
        let _e612 = d_11;
        local_30 = step(_e611, _e612);
    }
    let _e614 = local_30;
    let _e615 = v_10;
    v_10 = (_e615 + _e614);
    let _e617 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e617);
    let _e619 = uv_8;
    let _e620 = offset_3;
    let _e622 = lo_5;
    let _e623 = hi_5;
    q_5 = clamp((_e619 + _e620), _e622, _e623);
    let _e625 = z_1;
    let _e626 = slope_1;
    let _e627 = offset_3;
    let _e629 = limit_2;
    let _e631 = limit_2;
    plane_2 = (_e625 + clamp(dot(_e626, _e627), -(_e629), _e631));
    let _e634 = (*i_8);
    let _e637 = q_5[0u];
    let _e639 = count_4;
    let _e642 = q_5[1u];
    let _e644 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e634) + _e637) / _e639), _e642), 0f);
    d_12 = _e644.x;
    let _e646 = lightEnters_1;
    if _e646 {
        let _e647 = plane_2;
        let _e648 = d_12;
        let _e650 = (*i_8);
        let _e653 = unnamed_1.cascadeDepths[_e650];
        param_180 = ((_e647 - _e648) * _e653);
        let _e655 = pastOccluder_u0028_f1_u003b((&param_180));
        local_31 = _e655;
    } else {
        let _e656 = plane_2;
        let _e657 = d_12;
        local_31 = step(_e656, _e657);
    }
    let _e659 = local_31;
    let _e660 = v_10;
    v_10 = (_e660 + _e659);
    let _e662 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e662);
    let _e664 = uv_8;
    let _e665 = offset_4;
    let _e667 = lo_5;
    let _e668 = hi_5;
    q_6 = clamp((_e664 + _e665), _e667, _e668);
    let _e670 = z_1;
    let _e671 = slope_1;
    let _e672 = offset_4;
    let _e674 = limit_2;
    let _e676 = limit_2;
    plane_3 = (_e670 + clamp(dot(_e671, _e672), -(_e674), _e676));
    let _e679 = (*i_8);
    let _e682 = q_6[0u];
    let _e684 = count_4;
    let _e687 = q_6[1u];
    let _e689 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e679) + _e682) / _e684), _e687), 0f);
    d_13 = _e689.x;
    let _e691 = lightEnters_1;
    if _e691 {
        let _e692 = plane_3;
        let _e693 = d_13;
        let _e695 = (*i_8);
        let _e698 = unnamed_1.cascadeDepths[_e695];
        param_181 = ((_e692 - _e693) * _e698);
        let _e700 = pastOccluder_u0028_f1_u003b((&param_181));
        local_32 = _e700;
    } else {
        let _e701 = plane_3;
        let _e702 = d_13;
        local_32 = step(_e701, _e702);
    }
    let _e704 = local_32;
    let _e705 = v_10;
    v_10 = (_e705 + _e704);
    let _e707 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e707);
    let _e709 = uv_8;
    let _e710 = offset_5;
    let _e712 = lo_5;
    let _e713 = hi_5;
    q_7 = clamp((_e709 + _e710), _e712, _e713);
    let _e715 = z_1;
    let _e716 = slope_1;
    let _e717 = offset_5;
    let _e719 = limit_2;
    let _e721 = limit_2;
    plane_4 = (_e715 + clamp(dot(_e716, _e717), -(_e719), _e721));
    let _e724 = (*i_8);
    let _e727 = q_7[0u];
    let _e729 = count_4;
    let _e732 = q_7[1u];
    let _e734 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e724) + _e727) / _e729), _e732), 0f);
    d_14 = _e734.x;
    let _e736 = lightEnters_1;
    if _e736 {
        let _e737 = plane_4;
        let _e738 = d_14;
        let _e740 = (*i_8);
        let _e743 = unnamed_1.cascadeDepths[_e740];
        param_182 = ((_e737 - _e738) * _e743);
        let _e745 = pastOccluder_u0028_f1_u003b((&param_182));
        local_33 = _e745;
    } else {
        let _e746 = plane_4;
        let _e747 = d_14;
        local_33 = step(_e746, _e747);
    }
    let _e749 = local_33;
    let _e750 = v_10;
    v_10 = (_e750 + _e749);
    let _e752 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e752);
    let _e754 = uv_8;
    let _e755 = offset_6;
    let _e757 = lo_5;
    let _e758 = hi_5;
    q_8 = clamp((_e754 + _e755), _e757, _e758);
    let _e760 = z_1;
    let _e761 = slope_1;
    let _e762 = offset_6;
    let _e764 = limit_2;
    let _e766 = limit_2;
    plane_5 = (_e760 + clamp(dot(_e761, _e762), -(_e764), _e766));
    let _e769 = (*i_8);
    let _e772 = q_8[0u];
    let _e774 = count_4;
    let _e777 = q_8[1u];
    let _e779 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e769) + _e772) / _e774), _e777), 0f);
    d_15 = _e779.x;
    let _e781 = lightEnters_1;
    if _e781 {
        let _e782 = plane_5;
        let _e783 = d_15;
        let _e785 = (*i_8);
        let _e788 = unnamed_1.cascadeDepths[_e785];
        param_183 = ((_e782 - _e783) * _e788);
        let _e790 = pastOccluder_u0028_f1_u003b((&param_183));
        local_34 = _e790;
    } else {
        let _e791 = plane_5;
        let _e792 = d_15;
        local_34 = step(_e791, _e792);
    }
    let _e794 = local_34;
    let _e795 = v_10;
    v_10 = (_e795 + _e794);
    let _e797 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e797);
    let _e799 = uv_8;
    let _e800 = offset_7;
    let _e802 = lo_5;
    let _e803 = hi_5;
    q_9 = clamp((_e799 + _e800), _e802, _e803);
    let _e805 = z_1;
    let _e806 = slope_1;
    let _e807 = offset_7;
    let _e809 = limit_2;
    let _e811 = limit_2;
    plane_6 = (_e805 + clamp(dot(_e806, _e807), -(_e809), _e811));
    let _e814 = (*i_8);
    let _e817 = q_9[0u];
    let _e819 = count_4;
    let _e822 = q_9[1u];
    let _e824 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e814) + _e817) / _e819), _e822), 0f);
    d_16 = _e824.x;
    let _e826 = lightEnters_1;
    if _e826 {
        let _e827 = plane_6;
        let _e828 = d_16;
        let _e830 = (*i_8);
        let _e833 = unnamed_1.cascadeDepths[_e830];
        param_184 = ((_e827 - _e828) * _e833);
        let _e835 = pastOccluder_u0028_f1_u003b((&param_184));
        local_35 = _e835;
    } else {
        let _e836 = plane_6;
        let _e837 = d_16;
        local_35 = step(_e836, _e837);
    }
    let _e839 = local_35;
    let _e840 = v_10;
    v_10 = (_e840 + _e839);
    let _e842 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e842);
    let _e844 = uv_8;
    let _e845 = offset_8;
    let _e847 = lo_5;
    let _e848 = hi_5;
    q_10 = clamp((_e844 + _e845), _e847, _e848);
    let _e850 = z_1;
    let _e851 = slope_1;
    let _e852 = offset_8;
    let _e854 = limit_2;
    let _e856 = limit_2;
    plane_7 = (_e850 + clamp(dot(_e851, _e852), -(_e854), _e856));
    let _e859 = (*i_8);
    let _e862 = q_10[0u];
    let _e864 = count_4;
    let _e867 = q_10[1u];
    let _e869 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e859) + _e862) / _e864), _e867), 0f);
    d_17 = _e869.x;
    let _e871 = lightEnters_1;
    if _e871 {
        let _e872 = plane_7;
        let _e873 = d_17;
        let _e875 = (*i_8);
        let _e878 = unnamed_1.cascadeDepths[_e875];
        param_185 = ((_e872 - _e873) * _e878);
        let _e880 = pastOccluder_u0028_f1_u003b((&param_185));
        local_36 = _e880;
    } else {
        let _e881 = plane_7;
        let _e882 = d_17;
        local_36 = step(_e881, _e882);
    }
    let _e884 = local_36;
    let _e885 = v_10;
    v_10 = (_e885 + _e884);
    let _e887 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e887);
    let _e889 = uv_8;
    let _e890 = offset_9;
    let _e892 = lo_5;
    let _e893 = hi_5;
    q_11 = clamp((_e889 + _e890), _e892, _e893);
    let _e895 = z_1;
    let _e896 = slope_1;
    let _e897 = offset_9;
    let _e899 = limit_2;
    let _e901 = limit_2;
    plane_8 = (_e895 + clamp(dot(_e896, _e897), -(_e899), _e901));
    let _e904 = (*i_8);
    let _e907 = q_11[0u];
    let _e909 = count_4;
    let _e912 = q_11[1u];
    let _e914 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e904) + _e907) / _e909), _e912), 0f);
    d_18 = _e914.x;
    let _e916 = lightEnters_1;
    if _e916 {
        let _e917 = plane_8;
        let _e918 = d_18;
        let _e920 = (*i_8);
        let _e923 = unnamed_1.cascadeDepths[_e920];
        param_186 = ((_e917 - _e918) * _e923);
        let _e925 = pastOccluder_u0028_f1_u003b((&param_186));
        local_37 = _e925;
    } else {
        let _e926 = plane_8;
        let _e927 = d_18;
        local_37 = step(_e926, _e927);
    }
    let _e929 = local_37;
    let _e930 = v_10;
    v_10 = (_e930 + _e929);
    let _e932 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e932);
    let _e934 = uv_8;
    let _e935 = offset_10;
    let _e937 = lo_5;
    let _e938 = hi_5;
    q_12 = clamp((_e934 + _e935), _e937, _e938);
    let _e940 = z_1;
    let _e941 = slope_1;
    let _e942 = offset_10;
    let _e944 = limit_2;
    let _e946 = limit_2;
    plane_9 = (_e940 + clamp(dot(_e941, _e942), -(_e944), _e946));
    let _e949 = (*i_8);
    let _e952 = q_12[0u];
    let _e954 = count_4;
    let _e957 = q_12[1u];
    let _e959 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e949) + _e952) / _e954), _e957), 0f);
    d_19 = _e959.x;
    let _e961 = lightEnters_1;
    if _e961 {
        let _e962 = plane_9;
        let _e963 = d_19;
        let _e965 = (*i_8);
        let _e968 = unnamed_1.cascadeDepths[_e965];
        param_187 = ((_e962 - _e963) * _e968);
        let _e970 = pastOccluder_u0028_f1_u003b((&param_187));
        local_38 = _e970;
    } else {
        let _e971 = plane_9;
        let _e972 = d_19;
        local_38 = step(_e971, _e972);
    }
    let _e974 = local_38;
    let _e975 = v_10;
    v_10 = (_e975 + _e974);
    let _e977 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e977);
    let _e979 = uv_8;
    let _e980 = offset_11;
    let _e982 = lo_5;
    let _e983 = hi_5;
    q_13 = clamp((_e979 + _e980), _e982, _e983);
    let _e985 = z_1;
    let _e986 = slope_1;
    let _e987 = offset_11;
    let _e989 = limit_2;
    let _e991 = limit_2;
    plane_10 = (_e985 + clamp(dot(_e986, _e987), -(_e989), _e991));
    let _e994 = (*i_8);
    let _e997 = q_13[0u];
    let _e999 = count_4;
    let _e1002 = q_13[1u];
    let _e1004 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e994) + _e997) / _e999), _e1002), 0f);
    d_20 = _e1004.x;
    let _e1006 = lightEnters_1;
    if _e1006 {
        let _e1007 = plane_10;
        let _e1008 = d_20;
        let _e1010 = (*i_8);
        let _e1013 = unnamed_1.cascadeDepths[_e1010];
        param_188 = ((_e1007 - _e1008) * _e1013);
        let _e1015 = pastOccluder_u0028_f1_u003b((&param_188));
        local_39 = _e1015;
    } else {
        let _e1016 = plane_10;
        let _e1017 = d_20;
        local_39 = step(_e1016, _e1017);
    }
    let _e1019 = local_39;
    let _e1020 = v_10;
    v_10 = (_e1020 + _e1019);
    let _e1022 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1022);
    let _e1024 = uv_8;
    let _e1025 = offset_12;
    let _e1027 = lo_5;
    let _e1028 = hi_5;
    q_14 = clamp((_e1024 + _e1025), _e1027, _e1028);
    let _e1030 = z_1;
    let _e1031 = slope_1;
    let _e1032 = offset_12;
    let _e1034 = limit_2;
    let _e1036 = limit_2;
    plane_11 = (_e1030 + clamp(dot(_e1031, _e1032), -(_e1034), _e1036));
    let _e1039 = (*i_8);
    let _e1042 = q_14[0u];
    let _e1044 = count_4;
    let _e1047 = q_14[1u];
    let _e1049 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1039) + _e1042) / _e1044), _e1047), 0f);
    d_21 = _e1049.x;
    let _e1051 = lightEnters_1;
    if _e1051 {
        let _e1052 = plane_11;
        let _e1053 = d_21;
        let _e1055 = (*i_8);
        let _e1058 = unnamed_1.cascadeDepths[_e1055];
        param_189 = ((_e1052 - _e1053) * _e1058);
        let _e1060 = pastOccluder_u0028_f1_u003b((&param_189));
        local_40 = _e1060;
    } else {
        let _e1061 = plane_11;
        let _e1062 = d_21;
        local_40 = step(_e1061, _e1062);
    }
    let _e1064 = local_40;
    let _e1065 = v_10;
    v_10 = (_e1065 + _e1064);
    let _e1067 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1067);
    let _e1069 = uv_8;
    let _e1070 = offset_13;
    let _e1072 = lo_5;
    let _e1073 = hi_5;
    q_15 = clamp((_e1069 + _e1070), _e1072, _e1073);
    let _e1075 = z_1;
    let _e1076 = slope_1;
    let _e1077 = offset_13;
    let _e1079 = limit_2;
    let _e1081 = limit_2;
    plane_12 = (_e1075 + clamp(dot(_e1076, _e1077), -(_e1079), _e1081));
    let _e1084 = (*i_8);
    let _e1087 = q_15[0u];
    let _e1089 = count_4;
    let _e1092 = q_15[1u];
    let _e1094 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1084) + _e1087) / _e1089), _e1092), 0f);
    d_22 = _e1094.x;
    let _e1096 = lightEnters_1;
    if _e1096 {
        let _e1097 = plane_12;
        let _e1098 = d_22;
        let _e1100 = (*i_8);
        let _e1103 = unnamed_1.cascadeDepths[_e1100];
        param_190 = ((_e1097 - _e1098) * _e1103);
        let _e1105 = pastOccluder_u0028_f1_u003b((&param_190));
        local_41 = _e1105;
    } else {
        let _e1106 = plane_12;
        let _e1107 = d_22;
        local_41 = step(_e1106, _e1107);
    }
    let _e1109 = local_41;
    let _e1110 = v_10;
    v_10 = (_e1110 + _e1109);
    let _e1112 = v_10;
    return (_e1112 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_11: f32;
    var param_191: i32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_42: f32;
    var local_43: f32;
    var param_196: i32;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;

    let _e348 = (*p_8);
    let _e350 = unnamed.camera;
    let _e354 = unnamed_1.cascadeView;
    depth = dot((_e348 - _e350.xyz), _e354.xyz);
    let _e359 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e359);
    let _e363 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e363;
    i_9 = 0i;
    loop {
        let _e364 = i_9;
        if (_e364 < 4i) {
            let _e366 = i_9;
            let _e367 = count_5;
            if (_e366 >= _e367) {
                break;
            }
            let _e369 = i_9;
            let _e372 = unnamed_1.cascadeSplits[_e369];
            split = _e372;
            let _e373 = depth;
            let _e374 = split;
            if (_e373 <= _e374) {
                let _e376 = i_9;
                param_191 = _e376;
                let _e377 = (*p_8);
                param_192 = _e377;
                let _e378 = (*n_17);
                param_193 = _e378;
                let _e379 = (*dpdx_2);
                param_194 = _e379;
                let _e380 = (*dpdy_2);
                param_195 = _e380;
                let _e381 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
                v_11 = _e381;
                let _e382 = split;
                let _e383 = previous_1;
                let _e387 = unnamed_1.cascadeSettings[0u];
                band = ((_e382 - _e383) * _e387);
                let _e389 = band;
                if (_e389 > 0f) {
                    let _e391 = split;
                    let _e392 = band;
                    let _e394 = split;
                    let _e395 = depth;
                    local_42 = smoothstep((_e391 - _e392), _e394, _e395);
                } else {
                    local_42 = 0f;
                }
                let _e397 = local_42;
                f_7 = _e397;
                let _e398 = f_7;
                if (_e398 > 0f) {
                    let _e400 = v_11;
                    let _e401 = i_9;
                    let _e403 = count_5;
                    if ((_e401 + 1i) < _e403) {
                        let _e405 = i_9;
                        param_196 = (_e405 + 1i);
                        let _e407 = (*p_8);
                        param_197 = _e407;
                        let _e408 = (*n_17);
                        param_198 = _e408;
                        let _e409 = (*dpdx_2);
                        param_199 = _e409;
                        let _e410 = (*dpdy_2);
                        param_200 = _e410;
                        let _e411 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
                        local_43 = _e411;
                    } else {
                        local_43 = 1f;
                    }
                    let _e412 = local_43;
                    let _e413 = f_7;
                    v_11 = mix(_e400, _e412, _e413);
                }
                let _e415 = v_11;
                return _e415;
            }
            let _e416 = split;
            previous_1 = _e416;
            continue;
        } else {
            break;
        }
        continuing {
            let _e417 = i_9;
            i_9 = (_e417 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_23: f32;
    var local_44: f32;
    var param_201: f32;

    let _e330 = (*uv_9);
    let _e331 = textureSample(shadowMapTexture, shadowMapSampler, _e330);
    d_23 = _e331.x;
    let _e333 = entersSurface_u0028_();
    if _e333 {
        let _e334 = (*z_2);
        let _e335 = d_23;
        let _e337 = (*range_1);
        param_201 = ((_e334 - _e335) * _e337);
        let _e339 = pastOccluder_u0028_f1_u003b((&param_201));
        local_44 = _e339;
    } else {
        let _e340 = (*z_2);
        let _e341 = d_23;
        local_44 = step(_e340, _e341);
    }
    let _e343 = local_44;
    return _e343;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_24: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_12: f32;
    var param_202: f32;
    var param_203: vec2<f32>;
    var param_204: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_205: f32;
    var param_206: vec2<f32>;
    var param_207: f32;
    var param_208: f32;
    var param_209: vec2<f32>;
    var param_210: f32;
    var param_211: f32;
    var param_212: vec2<f32>;
    var param_213: f32;
    var param_214: f32;
    var param_215: vec2<f32>;
    var param_216: f32;
    var phi_673_: bool;
    var phi_680_: bool;

    let _e348 = (*p_9);
    let _e350 = (*p_9);
    edge_4 = min(_e348.xy, (vec2(1f) - _e350.xy));
    let _e356 = edge_4[0u];
    let _e358 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e356, _e358));
    let _e361 = fade_1;
    let _e362 = (_e361 == 0f);
    phi_673_ = _e362;
    if !(_e362) {
        let _e365 = (*p_9)[2u];
        phi_673_ = (_e365 < 0f);
    }
    let _e368 = phi_673_;
    phi_680_ = _e368;
    if !(_e368) {
        let _e371 = (*p_9)[2u];
        phi_680_ = (_e371 > 1f);
    }
    let _e374 = phi_680_;
    if _e374 {
        return 1f;
    }
    let _e375 = textureDimensions(shadowMapTexture, 0i);
    d_24 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e375)));
    let _e381 = (*p_9)[2u];
    z_3 = (_e381 - 0.00024f);
    range_2 = 0f;
    let _e386 = unnamed.drawLightProjection[0][2u];
    let _e390 = unnamed.drawLightProjection[1][2u];
    let _e394 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e386, _e390, _e394)), 0.000001f));
    let _e399 = z_3;
    param_202 = _e399;
    let _e400 = (*p_9);
    param_203 = _e400.xy;
    let _e402 = range_2;
    param_204 = _e402;
    let _e403 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_202), (&param_203), (&param_204));
    v_12 = _e403;
    let _e404 = d_24;
    a_5 = (_e404 * vec2<f32>(0.53f, 1.23f));
    let _e406 = d_24;
    b_4 = (_e406 * vec2<f32>(1.23f, -0.53f));
    let _e408 = (*p_9);
    let _e410 = a_5;
    let _e412 = z_3;
    param_205 = _e412;
    param_206 = (_e408.xy + _e410);
    let _e413 = range_2;
    param_207 = _e413;
    let _e414 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_205), (&param_206), (&param_207));
    let _e415 = (*p_9);
    let _e417 = a_5;
    let _e419 = z_3;
    param_208 = _e419;
    param_209 = (_e415.xy - _e417);
    let _e420 = range_2;
    param_210 = _e420;
    let _e421 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_208), (&param_209), (&param_210));
    let _e423 = v_12;
    v_12 = (_e423 + (_e414 + _e421));
    let _e425 = (*p_9);
    let _e427 = b_4;
    let _e429 = z_3;
    param_211 = _e429;
    param_212 = (_e425.xy + _e427);
    let _e430 = range_2;
    param_213 = _e430;
    let _e431 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_211), (&param_212), (&param_213));
    let _e432 = (*p_9);
    let _e434 = b_4;
    let _e436 = z_3;
    param_214 = _e436;
    param_215 = (_e432.xy - _e434);
    let _e437 = range_2;
    param_216 = _e437;
    let _e438 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_214), (&param_215), (&param_216));
    let _e440 = v_12;
    v_12 = (_e440 + (_e431 + _e438));
    let _e442 = v_12;
    let _e444 = fade_1;
    return mix(1f, (_e442 * 0.2f), _e444);
}

fn smokeSun_u0028_vf3_u003b(p_10: ptr<function, vec3<f32>>) -> f32 {
    var at_10: f32;
    var uv_10: vec2<f32>;
    var a_6: vec2<i32>;
    var side_3: vec2<i32>;
    var corner_1: vec2<i32>;
    var f_8: vec2<f32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_18: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_45: f32;
    var local_46: f32;
    var param_217: vec4<f32>;
    var param_218: vec4<f32>;
    var param_219: f32;
    var phi_2532_: bool;
    var phi_2571_: bool;
    var phi_2582_: bool;

    phi_2532_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e346 = unnamed_1.smokeMap[3i][2u];
        phi_2532_ = (_e346 < 0.5f);
    }
    let _e349 = phi_2532_;
    if _e349 {
        return 1f;
    }
    let _e352 = unnamed_1.smokeMap[2i];
    let _e353 = (*p_10);
    at_10 = dot(_e352, vec4<f32>(_e353.x, _e353.y, _e353.z, 1f));
    let _e361 = unnamed_1.smokeMap[0i];
    let _e362 = (*p_10);
    let _e370 = unnamed_1.smokeMap[1i];
    let _e371 = (*p_10);
    uv_10 = vec2<f32>(dot(_e361, vec4<f32>(_e362.x, _e362.y, _e362.z, 1f)), dot(_e370, vec4<f32>(_e371.x, _e371.y, _e371.z, 1f)));
    let _e378 = at_10;
    let _e379 = (_e378 <= 0f);
    phi_2571_ = _e379;
    if !(_e379) {
        let _e381 = uv_10;
        phi_2571_ = any((_e381 < vec2<f32>(0f, 0f)));
    }
    let _e385 = phi_2571_;
    phi_2582_ = _e385;
    if !(_e385) {
        let _e387 = uv_10;
        let _e391 = unnamed_1.smokeMap[3i][1u];
        phi_2582_ = any((_e387 >= vec2((_e391 - 1f))));
    }
    let _e397 = phi_2582_;
    if _e397 {
        return 1f;
    }
    let _e398 = uv_10;
    a_6 = vec2<i32>(_e398);
    side_3 = vec2<i32>(2i, 1i);
    let _e403 = unnamed_1.smokeMap[3i][0u];
    let _e406 = a_6;
    let _e407 = side_3;
    corner_1 = (vec2<i32>(i32(_e403), 0i) + (_e406 * _e407));
    let _e410 = uv_10;
    let _e411 = a_6;
    f_8 = (_e410 - vec2<f32>(_e411));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_18 = 0i;
    loop {
        let _e414 = n_18;
        if (_e414 < 4i) {
            let _e416 = n_18;
            let _e418 = n_18;
            smokeStep_1 = vec2<i32>((_e416 & 1i), (_e418 >> u32(1i)));
            let _e422 = corner_1;
            let _e423 = smokeStep_1;
            let _e424 = side_3;
            texel_5 = (_e422 + (_e423 * _e424));
            let _e428 = smokeStep_1[0u];
            if (_e428 == 1i) {
                let _e431 = f_8[0u];
                local_45 = _e431;
            } else {
                let _e433 = f_8[0u];
                local_45 = (1f - _e433);
            }
            let _e435 = local_45;
            let _e437 = smokeStep_1[1u];
            if (_e437 == 1i) {
                let _e440 = f_8[1u];
                local_46 = _e440;
            } else {
                let _e442 = f_8[1u];
                local_46 = (1f - _e442);
            }
            let _e444 = local_46;
            share_2 = (_e435 * _e444);
            let _e446 = share_2;
            let _e447 = texel_5;
            let _e448 = textureLoad(localLightDataTexture, _e447, 0i);
            let _e450 = smokeNear_2;
            smokeNear_2 = (_e450 + (_e448 * _e446));
            let _e452 = share_2;
            let _e453 = texel_5;
            let _e455 = textureLoad(localLightDataTexture, (_e453 + vec2<i32>(1i, 0i)), 0i);
            let _e457 = smokeFar_2;
            smokeFar_2 = (_e457 + (_e455 * _e452));
            continue;
        } else {
            break;
        }
        continuing {
            let _e459 = n_18;
            n_18 = (_e459 + 1i);
        }
    }
    let _e461 = smokeNear_2;
    param_217 = _e461;
    let _e462 = smokeFar_2;
    param_218 = _e462;
    let _e463 = at_10;
    param_219 = _e463;
    let _e464 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_217), (&param_218), (&param_219));
    return _e464;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_11: vec2<f32>;
    var side_4: vec2<f32>;
    var inside_5: f32;
    var light_8: f32;
    var texel_6: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_47: f32;
    var phi_2268_: bool;
    var phi_2275_: bool;
    var phi_2282_: bool;

    phi_2268_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e340 = (*layer_4)[1u];
        phi_2268_ = (_e340 <= 0f);
    }
    let _e343 = phi_2268_;
    phi_2275_ = _e343;
    if !(_e343) {
        let _e346 = (*map)[3u];
        phi_2275_ = (_e346 <= 0f);
    }
    let _e349 = phi_2275_;
    phi_2282_ = _e349;
    if !(_e349) {
        let _e352 = (*l_6)[1u];
        phi_2282_ = (_e352 <= 0.01f);
    }
    let _e355 = phi_2282_;
    if _e355 {
        return 1f;
    }
    let _e357 = (*p_11)[1u];
    let _e359 = (*layer_4)[0u];
    let _e362 = (*layer_4)[1u];
    h_7 = max(((_e357 - _e359) / _e362), 0f);
    let _e365 = h_7;
    if (_e365 >= 1f) {
        return 1f;
    }
    let _e367 = (*p_11);
    let _e369 = (*l_6);
    let _e372 = (*layer_4)[0u];
    let _e374 = (*p_11)[1u];
    let _e377 = (*l_6)[1u];
    let _e381 = (*layer_4);
    let _e385 = (*map)[0u];
    at_11 = ((((_e367.xz + (_e369.xz * ((_e372 - _e374) / _e377))) - _e381.zw) * _e385) - vec2(0.5f));
    let _e389 = at_11;
    side_4 = abs(((_e389 / vec2(127.5f)) - vec2(1f)));
    let _e396 = side_4[0u];
    let _e398 = side_4[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e396, _e398)));
    let _e403 = (*map)[2u];
    light_8 = _e403;
    let _e404 = inside_5;
    if (_e404 > 0f) {
        let _e406 = at_11;
        let _e409 = (*map)[1u];
        texel_6 = (vec2<i32>(_e406) + vec2<i32>(i32(_e409), 0i));
        let _e413 = at_11;
        f_9 = fract(_e413);
        let _e415 = texel_6;
        let _e416 = textureLoad(localLightDataTexture, _e415, 0i);
        let _e417 = texel_6;
        let _e419 = textureLoad(localLightDataTexture, (_e417 + vec2<i32>(1i, 0i)), 0i);
        let _e421 = f_9[0u];
        let _e424 = texel_6;
        let _e426 = textureLoad(localLightDataTexture, (_e424 + vec2<i32>(0i, 1i)), 0i);
        let _e427 = texel_6;
        let _e429 = textureLoad(localLightDataTexture, (_e427 + vec2<i32>(1i, 1i)), 0i);
        let _e431 = f_9[0u];
        let _e435 = f_9[1u];
        depth_1 = mix(mix(_e416, _e419, vec4(_e421)), mix(_e426, _e429, vec4(_e431)), vec4(_e435));
        let _e438 = h_7;
        part_1 = i32((4f * _e438));
        let _e441 = light_8;
        let _e442 = part_1;
        let _e444 = depth_1[_e442];
        let _e445 = part_1;
        if (_e445 < 3i) {
            let _e447 = part_1;
            let _e450 = depth_1[(_e447 + 1i)];
            local_47 = _e450;
        } else {
            local_47 = 0f;
        }
        let _e451 = local_47;
        let _e452 = h_7;
        let _e458 = inside_5;
        light_8 = mix(_e441, exp(-(mix(_e444, _e451, fract((4f * _e452))))), _e458);
    }
    let _e460 = light_8;
    let _e462 = (*map)[3u];
    return mix(1f, _e460, _e462);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_19: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_7: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var clouds: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec4<f32>;
    var param_225: vec4<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var b_5: vec3<f32>;
    var local_48: vec3<f32>;
    var lightEnters_2: bool;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var mapped: f32;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var local_49: f32;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec2<f32>;
    var phi_2964_: bool;

    let _e365 = unnamed.sun;
    param_220 = _e365.xyz;
    param_221 = vec3<f32>(0f, 0f, 0f);
    let _e367 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_220), (&param_221));
    l_7 = _e367;
    let _e368 = world_1;
    param_222 = _e368;
    let _e369 = l_7;
    param_223 = _e369;
    let _e371 = unnamed_1.cloudLayer;
    param_224 = _e371;
    let _e373 = unnamed_1.cloudMap;
    param_225 = _e373;
    let _e374 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_222), (&param_223), (&param_224), (&param_225));
    clouds = _e374;
    let _e375 = world_1;
    let _e376 = smokeBall;
    let _e380 = smokeBall[3u];
    let _e381 = l_7;
    param_226 = ((_e375 + _e376.xyz) + (_e381 * _e380));
    let _e384 = smokeSun_u0028_vf3_u003b((&param_226));
    let _e385 = clouds;
    clouds = (_e385 * _e384);
    phi_2964_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e390 = unnamed_1.cascadeView[3u];
        phi_2964_ = (_e390 < 0.5f);
    }
    let _e393 = phi_2964_;
    if _e393 {
        let _e394 = entersSurface_u0028_();
        if _e394 {
            let _e396 = unnamed.drawLightProjection;
            let _e397 = world_1;
            let _e398 = shadowOffset;
            let _e399 = (_e397 + _e398);
            param_227 = (((_e396 * vec4<f32>(_e399.x, _e399.y, _e399.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e408 = visibility_u0028_vf3_u003b((&param_227));
            let _e409 = clouds;
            return (_e408 * _e409);
        }
        let _e411 = (*through);
        if (_e411 > 0f) {
            let _e413 = shadowCoord_1;
            let _e415 = unnamed.drawLightProjection;
            let _e416 = l_7;
            let _e417 = (*through);
            let _e418 = (_e416 * _e417);
            param_228 = (_e413 + ((_e415 * vec4<f32>(_e418.x, _e418.y, _e418.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e427 = visibility_u0028_vf3_u003b((&param_228));
            let _e428 = clouds;
            return (_e427 * _e428);
        }
        let _e430 = shadowCoord_1;
        param_229 = _e430;
        let _e431 = visibility_u0028_vf3_u003b((&param_229));
        let _e432 = clouds;
        return (_e431 * _e432);
    }
    let _e434 = (*n_19);
    let _e435 = l_7;
    if (dot(_e434, _e435) < 0f) {
        let _e438 = (*n_19);
        local_48 = -(_e438);
    } else {
        let _e440 = (*n_19);
        local_48 = _e440;
    }
    let _e441 = local_48;
    b_5 = _e441;
    let _e442 = entersSurface_u0028_();
    lightEnters_2 = _e442;
    let _e443 = lightEnters_2;
    if _e443 {
        let _e444 = world_1;
        let _e445 = shadowOffset;
        param_230 = (_e444 + _e445);
        let _e447 = l_7;
        param_231 = _e447;
        let _e448 = (*dpdx_3);
        param_232 = _e448;
        let _e449 = (*dpdy_3);
        param_233 = _e449;
        let _e450 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_230), (&param_231), (&param_232), (&param_233));
        let _e451 = clouds;
        return (_e450 * _e451);
    }
    let _e453 = (*through);
    if (_e453 > 0f) {
        let _e455 = world_1;
        let _e456 = l_7;
        let _e457 = (*through);
        param_234 = (_e455 + (_e456 * _e457));
        let _e460 = b_5;
        param_235 = _e460;
        let _e461 = (*dpdx_3);
        param_236 = _e461;
        let _e462 = (*dpdy_3);
        param_237 = _e462;
        let _e463 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_234), (&param_235), (&param_236), (&param_237));
        let _e464 = clouds;
        return (_e463 * _e464);
    }
    let _e466 = world_1;
    param_238 = _e466;
    let _e467 = b_5;
    param_239 = _e467;
    let _e468 = (*dpdx_3);
    param_240 = _e468;
    let _e469 = (*dpdy_3);
    param_241 = _e469;
    let _e470 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_238), (&param_239), (&param_240), (&param_241));
    mapped = _e470;
    let _e471 = mapped;
    if (_e471 > 0f) {
        let _e473 = mapped;
        let _e474 = world_1;
        param_242 = _e474;
        let _e475 = b_5;
        param_243 = _e475;
        let _e476 = l_7;
        param_244 = _e476;
        let _e477 = (*dpdx_3);
        param_245 = _e477;
        let _e478 = (*dpdy_3);
        param_246 = _e478;
        let _e479 = (*depthSlope_1);
        param_247 = _e479;
        let _e480 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
        let _e482 = clouds;
        local_49 = ((_e473 * _e480) * _e482);
    } else {
        local_49 = 0f;
    }
    let _e484 = local_49;
    return _e484;
}

fn snowTrack_u0028_vf3_u003b(p_12: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_5: f32;
    var at_12: vec2<f32>;
    var inside_6: vec2<f32>;
    var border: vec2<f32>;
    var center_2: vec2<f32>;
    var f_10: vec2<f32>;
    var wx: vec3<f32>;
    var wz: vec3<f32>;
    var dx: vec3<f32>;
    var dz: vec3<f32>;
    var first_3: vec2<i32>;
    var track: vec3<f32>;
    var z_4: i32;
    var x_3: i32;
    var texel_7: vec2<i32>;
    var pair: vec4<f32>;
    var level_2: vec2<f32>;
    var local_50: vec2<f32>;

    let _e346 = unnamed_1.snowTracks[0i][3u];
    side_5 = _e346;
    let _e347 = (*p_12);
    let _e352 = unnamed_1.snowTracks[0i][2u];
    at_12 = (_e347.xz / vec2(_e352));
    let _e355 = at_12;
    let _e358 = unnamed_1.snowTracks[0i];
    inside_6 = (_e355 - _e358.xy);
    let _e361 = inside_6;
    let _e362 = side_5;
    let _e363 = inside_6;
    border = min(_e361, (vec2(_e362) - _e363));
    let _e368 = border[0u];
    let _e370 = border[1u];
    if (min(_e368, _e370) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e373 = at_12;
    center_2 = floor(_e373);
    let _e375 = at_12;
    let _e376 = center_2;
    f_10 = (_e375 - _e376);
    let _e379 = f_10[0u];
    let _e383 = f_10[0u];
    let _e387 = f_10[0u];
    let _e390 = f_10[0u];
    let _e392 = f_10[0u];
    let _e396 = f_10[0u];
    let _e399 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e379)) * (1f - _e383)), ((0.5f + _e387) - (_e390 * _e392)), ((0.5f * _e396) * _e399));
    let _e403 = f_10[1u];
    let _e407 = f_10[1u];
    let _e411 = f_10[1u];
    let _e414 = f_10[1u];
    let _e416 = f_10[1u];
    let _e420 = f_10[1u];
    let _e423 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e403)) * (1f - _e407)), ((0.5f + _e411) - (_e414 * _e416)), ((0.5f * _e420) * _e423));
    let _e427 = f_10[0u];
    let _e430 = f_10[0u];
    let _e434 = f_10[0u];
    dx = vec3<f32>((_e427 - 1f), (1f - (2f * _e430)), _e434);
    let _e437 = f_10[1u];
    let _e440 = f_10[1u];
    let _e444 = f_10[1u];
    dz = vec3<f32>((_e437 - 1f), (1f - (2f * _e440)), _e444);
    let _e446 = center_2;
    first_3 = (vec2<i32>(_e446) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e450 = z_4;
        if (_e450 < 3i) {
            x_3 = 0i;
            loop {
                let _e452 = x_3;
                if (_e452 < 3i) {
                    let _e454 = first_3;
                    let _e455 = x_3;
                    let _e456 = z_4;
                    let _e459 = side_5;
                    texel_7 = ((_e454 + vec2<i32>(_e455, _e456)) & vec2((i32(_e459) - 1i)));
                    let _e467 = unnamed_1.snowTracks[1i][1u];
                    let _e470 = texel_7[0u];
                    let _e475 = texel_7[1u];
                    let _e477 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e467) + (_e470 >> u32(1i))), _e475), 0i);
                    pair = _e477;
                    let _e479 = texel_7[0u];
                    if ((_e479 & 1i) == 0i) {
                        let _e482 = pair;
                        local_50 = _e482.xy;
                    } else {
                        let _e484 = pair;
                        local_50 = _e484.zw;
                    }
                    let _e486 = local_50;
                    level_2 = _e486;
                    let _e488 = level_2[1u];
                    let _e490 = (*p_12)[1u];
                    if (abs((_e488 - _e490)) > 0.6f) {
                        continue;
                    }
                    let _e495 = level_2[0u];
                    let _e499 = unnamed_1.snowTracks[1i][0u];
                    let _e502 = x_3;
                    let _e504 = dx[_e502];
                    let _e505 = z_4;
                    let _e507 = wz[_e505];
                    let _e509 = x_3;
                    let _e511 = wx[_e509];
                    let _e512 = z_4;
                    let _e514 = dz[_e512];
                    let _e516 = x_3;
                    let _e518 = wx[_e516];
                    let _e519 = z_4;
                    let _e521 = wz[_e519];
                    let _e525 = track;
                    track = (_e525 + (vec3<f32>((_e504 * _e507), (_e511 * _e514), (_e518 * _e521)) * max((_e495 - _e499), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e527 = x_3;
                    x_3 = (_e527 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e529 = z_4;
            z_4 = (_e529 + 1i);
        }
    }
    let _e534 = unnamed_1.snowTracks[0i][2u];
    let _e535 = track;
    let _e538 = (_e535.xy / vec2(_e534));
    track[0u] = _e538.x;
    track[1u] = _e538.y;
    let _e543 = track;
    let _e544 = side_5;
    let _e547 = border[0u];
    let _e549 = border[1u];
    return (_e543 * smoothstep(2f, (0.1f * _e544), min(_e547, _e549)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e326 = (*p_13);
    a_7 = fract((_e326.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e330 = a_7;
    let _e331 = a_7;
    let _e336 = a_7;
    a_7 = (_e336 + vec3(dot(_e330, (_e331.yzx + vec3(33.33f)))));
    let _e340 = a_7[0u];
    let _e342 = a_7[1u];
    let _e345 = a_7[2u];
    return fract(((_e340 + _e342) * _e345));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_248: vec2<f32>;
    var center_3: vec2<f32>;
    var param_249: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_51: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e340 = layer_5;
        if (_e340 < 2i) {
            let _e342 = (*xz);
            let _e344 = layer_5;
            let _e347 = layer_5;
            p_14 = ((_e342 * 3.1f) + vec2<f32>((f32(_e344) * 17.3f), (f32(_e347) * 7.9f)));
            let _e352 = p_14;
            cell_3 = floor(_e352);
            let _e354 = cell_3;
            let _e355 = layer_5;
            param_248 = (_e354 + vec2((f32(_e355) * 31f)));
            let _e360 = hash21_u0028_vf2_u003b((&param_248));
            seed = _e360;
            let _e361 = cell_3;
            let _e364 = seed;
            let _e365 = cell_3;
            param_249 = (_e365 + vec2(5.7f));
            let _e368 = hash21_u0028_vf2_u003b((&param_249));
            center_3 = ((_e361 + vec2(0.25f)) + (vec2<f32>(_e364, _e368) * 0.5f));
            let _e372 = (*time);
            let _e374 = seed;
            age = fract(((_e372 * 1.1f) + (_e374 * 7.3f)));
            let _e378 = p_14;
            let _e379 = center_3;
            d_25 = (_e378 - _e379);
            let _e381 = d_25;
            r_4 = length(_e381);
            let _e383 = r_4;
            let _e384 = age;
            ring = (_e383 - (_e384 * 0.45f));
            let _e387 = ring;
            let _e390 = ring;
            let _e392 = ring;
            let _e397 = age;
            wave = ((sin((_e387 * 42f)) * exp(((-(_e390) * _e392) * 160f))) * (1f - _e397));
            let _e400 = r_4;
            if (_e400 > 0.0001f) {
                let _e402 = d_25;
                let _e403 = r_4;
                let _e406 = wave;
                local_51 = ((_e402 / vec2(_e403)) * _e406);
            } else {
                local_51 = vec2<f32>(0f, 0f);
            }
            let _e408 = local_51;
            let _e409 = slope_2;
            slope_2 = (_e409 + _e408);
            continue;
        } else {
            break;
        }
        continuing {
            let _e411 = layer_5;
            layer_5 = (_e411 + 1i);
        }
    }
    let _e413 = slope_2;
    return (_e413 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_250: vec2<f32>;
    var param_251: vec2<f32>;
    var param_252: vec2<f32>;
    var param_253: vec2<f32>;

    let _e331 = (*p_15);
    q_16 = floor(_e331);
    let _e333 = (*p_15);
    f_11 = fract(_e333);
    let _e335 = f_11;
    let _e336 = f_11;
    let _e338 = f_11;
    f_11 = ((_e335 * _e336) * (vec2(3f) - (_e338 * 2f)));
    let _e343 = q_16;
    param_250 = _e343;
    let _e344 = hash21_u0028_vf2_u003b((&param_250));
    let _e345 = q_16;
    param_251 = (_e345 + vec2<f32>(1f, 0f));
    let _e347 = hash21_u0028_vf2_u003b((&param_251));
    let _e349 = f_11[0u];
    let _e351 = q_16;
    param_252 = (_e351 + vec2<f32>(0f, 1f));
    let _e353 = hash21_u0028_vf2_u003b((&param_252));
    let _e354 = q_16;
    param_253 = (_e354 + vec2<f32>(1f, 1f));
    let _e356 = hash21_u0028_vf2_u003b((&param_253));
    let _e358 = f_11[0u];
    let _e361 = f_11[1u];
    return mix(mix(_e344, _e347, _e349), mix(_e353, _e356, _e358), _e361);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_10: ptr<function, f32>, ao_2: ptr<function, f32>, n_20: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_254: vec3<f32>;
    var cover_2: f32;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: i32;
    var wet: f32;
    var snow: f32;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_261: vec2<f32>;
    var param_262: vec2<f32>;
    var param_263: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_52: vec2<f32>;
    var param_264: vec2<f32>;
    var param_265: f32;
    var level_3: f32;
    var track_1: vec3<f32>;
    var local_53: vec3<f32>;
    var param_266: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_267: vec2<f32>;

    let _e362 = world_1;
    param_254 = _e362;
    let _e363 = shelterCover_u0028_vf3_u003b((&param_254));
    boxes = _e363;
    let _e364 = boxes;
    let _e365 = world_1;
    param_255 = _e365;
    let _e366 = (*geometric);
    param_256 = _e366;
    param_257 = 0i;
    let _e367 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_255), (&param_256), (&param_257));
    cover_2 = max(_e364, _e367);
    let _e372 = unnamed_1.weatherData[0i][0u];
    let _e376 = unnamed_1.weatherData[1i][0u];
    let _e377 = cover_2;
    wet = mix(_e372, _e376, _e377);
    snow = 0f;
    let _e382 = unnamed_1.weatherData[0i][2u];
    let _e386 = unnamed_1.weatherData[1i][1u];
    if ((_e382 + _e386) > 0f) {
        let _e392 = unnamed_1.weatherData[0i][2u];
        let _e396 = unnamed_1.weatherData[1i][1u];
        let _e397 = boxes;
        let _e398 = world_1;
        param_258 = _e398;
        let _e399 = (*geometric);
        param_259 = _e399;
        param_260 = 1i;
        let _e400 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_258), (&param_259), (&param_260));
        snow = mix(_e392, _e396, max(_e397, _e400));
    }
    let _e406 = unnamed_1.weatherData[0i][1u];
    let _e407 = cover_2;
    puddles = (_e406 * (1f - _e407));
    let _e413 = unnamed_1.weatherData[20i][3u];
    let _e414 = cover_2;
    rings = (_e413 * (1f - _e414));
    let _e418 = (*geometric)[1u];
    up = clamp(_e418, 0f, 1f);
    let _e420 = world_1;
    let _e425 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e420.xz / vec2(max(_e425, 0.001f)));
    let _e429 = xz_1;
    param_261 = _e429;
    let _e430 = noise2_u0028_vf2_u003b((&param_261));
    let _e432 = xz_1;
    param_262 = ((_e432 * 2.7f) + vec2(3.1f));
    let _e436 = noise2_u0028_vf2_u003b((&param_262));
    let _e439 = xz_1;
    param_263 = ((_e439 * 7.3f) + vec2(1.7f));
    let _e443 = noise2_u0028_vf2_u003b((&param_263));
    pattern = (((0.62f * _e430) + (0.26f * _e436)) + (0.12f * _e443));
    let _e446 = wet;
    if (_e446 > 0f) {
        let _e448 = wet;
        let _e449 = up;
        let _e453 = pattern;
        w_2 = ((_e448 * (0.45f + (0.55f * _e449))) * (0.85f + (0.3f * _e453)));
        let _e457 = w_2;
        w_2 = clamp(_e457, 0f, 1f);
        let _e459 = w_2;
        let _e461 = (*metallic_4);
        let _e465 = (*base_7);
        (*base_7) = (_e465 * (1f - ((0.5f * _e459) * (1f - _e461))));
        let _e467 = (*roughness_10);
        let _e468 = (*roughness_10);
        let _e470 = w_2;
        (*roughness_10) = mix(_e467, min(_e468, 0.12f), _e470);
    }
    let _e472 = puddles;
    let _e474 = up;
    if ((_e472 > 0f) && (_e474 > 0.9f)) {
        let _e477 = puddles;
        let _e480 = puddles;
        let _e483 = pattern;
        let _e486 = up;
        water = (smoothstep(((1f - _e477) - 0.04f), ((1f - _e480) + 0.04f), (1f - _e483)) * smoothstep(0.9f, 0.97f, _e486));
        let _e489 = water;
        let _e491 = (*metallic_4);
        let _e495 = (*base_7);
        (*base_7) = (_e495 * (1f - ((0.35f * _e489) * (1f - _e491))));
        let _e497 = (*metallic_4);
        let _e498 = water;
        (*metallic_4) = mix(_e497, 0f, _e498);
        let _e500 = (*roughness_10);
        let _e501 = water;
        (*roughness_10) = mix(_e500, 0.02f, _e501);
        let _e503 = (*ao_2);
        let _e504 = water;
        (*ao_2) = mix(_e503, 1f, _e504);
        let _e506 = rings;
        if (_e506 > 0f) {
            let _e508 = rings;
            let _e509 = world_1;
            param_264 = _e509.xz;
            let _e513 = unnamed.camera[3u];
            param_265 = _e513;
            let _e514 = ripples_u0028_vf2_u003b_f1_u003b((&param_264), (&param_265));
            local_52 = (_e514 * _e508);
        } else {
            local_52 = vec2<f32>(0f, 0f);
        }
        let _e516 = local_52;
        slope_3 = _e516;
        let _e517 = (*n_20);
        let _e519 = slope_3[0u];
        let _e522 = slope_3[1u];
        let _e526 = water;
        (*n_20) = normalize(mix(_e517, normalize(vec3<f32>(-(_e519), 1f, -(_e522))), vec3(_e526)));
    }
    let _e530 = snow;
    if (_e530 > 0f) {
        let _e532 = up;
        level_3 = smoothstep(0.35f, 0.8f, _e532);
        let _e537 = unnamed_1.snowTracks[1i][3u];
        if (_e537 > 0.5f) {
            let _e539 = world_1;
            param_266 = _e539;
            let _e540 = snowTrack_u0028_vf3_u003b((&param_266));
            local_53 = _e540;
        } else {
            local_53 = vec3<f32>(0f, 0f, 0f);
        }
        let _e541 = local_53;
        track_1 = _e541;
        let _e542 = snow;
        let _e546 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e542 * _e546);
        let _e549 = track_1[2u];
        let _e552 = snow;
        snow = (_e552 * (1f - smoothstep(0.75f, 1f, _e549)));
        let _e554 = level_3;
        let _e555 = snow;
        let _e558 = snow;
        let _e561 = pattern;
        let _e564 = world_1;
        param_267 = (_e564.xz * 9.1f);
        let _e567 = noise2_u0028_vf2_u003b((&param_267));
        lying = (_e554 * smoothstep(((1f - _e555) - 0.1f), ((1f - _e558) + 0.1f), ((1f - (0.5f * _e561)) - (0.5f * _e567))));
        let _e572 = lying;
        snowCover = _e572;
        let _e573 = (*base_7);
        let _e575 = track_1[2u];
        let _e579 = lying;
        (*base_7) = mix(_e573, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e575))), vec3(_e579));
        let _e582 = (*metallic_4);
        let _e583 = lying;
        (*metallic_4) = mix(_e582, 0f, _e583);
        let _e585 = (*roughness_10);
        let _e586 = lying;
        (*roughness_10) = mix(_e585, 0.7f, _e586);
        let _e588 = (*ao_2);
        let _e589 = lying;
        let _e592 = track_1[2u];
        let _e594 = level_3;
        (*ao_2) = (mix(_e588, 1f, _e589) * (1f - ((0.45f * _e592) * _e594)));
        let _e598 = (*n_20);
        let _e599 = (*geometric);
        let _e600 = lying;
        let _e603 = level_3;
        let _e604 = thickness_1;
        let _e607 = track_1[0u];
        let _e609 = track_1[1u];
        (*n_20) = normalize((mix(_e598, _e599, vec3(_e600)) + (vec3<f32>(_e607, 0f, _e609) * (_e603 * _e604))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;

    let _e331 = coord_1;
    let _e333 = dpdx(_e331.xy);
    uvX = _e333;
    let _e334 = coord_1;
    let _e336 = dpdy(_e334.xy);
    uvY = _e336;
    let _e338 = uvX[0u];
    let _e340 = uvY[1u];
    let _e343 = uvX[1u];
    let _e345 = uvY[0u];
    det_1 = ((_e338 * _e340) - (_e343 * _e345));
    let _e348 = (*dpdy_4);
    let _e350 = uvX[0u];
    let _e352 = (*dpdx_4);
    let _e354 = uvY[0u];
    let _e357 = det_1;
    param_268 = (((_e348 * _e350) - (_e352 * _e354)) * select(1f, -1f, (_e357 < 0f)));
    param_269 = vec3<f32>(0f, 1f, 0f);
    let _e361 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_268), (&param_269));
    return _e361;
}

fn backFace_u0028_() -> bool {
    let _e324 = gl_FrontFacing_1;
    let _e326 = mapRegion_1[3u];
    return (_e324 == ((i32(_e326) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_54: vec2<f32>;

    let _e327 = mapRegion_1[1u];
    let _e329 = (*bit);
    if ((i32(_e327) & _e329) != 0i) {
        let _e332 = coord_1;
        local_54 = _e332.zw;
    } else {
        let _e334 = coord_1;
        local_54 = _e334.xy;
    }
    let _e336 = local_54;
    return _e336;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e326 = mapRegion_1[0u];
    let _e328 = (*bit_1);
    return ((i32(_e326) & _e328) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_270: i32;
    var param_271: i32;
    var flags: i32;
    var mode: i32;
    var phi_491_: bool;
    var phi_505_: bool;

    let _e330 = unnamed.baseFactor;
    let _e331 = albedo_1;
    base_8 = (_e330 * _e331);
    param_270 = 1i;
    let _e333 = hasMap_u0028_i1_u003b((&param_270));
    if _e333 {
        param_271 = 1i;
        let _e334 = mapUV_u0028_i1_u003b((&param_271));
        let _e335 = textureSample(baseMapTexture, baseMapSampler, _e334);
        let _e336 = base_8;
        base_8 = (_e336 * _e335);
    }
    let _e339 = mapRegion_1[3u];
    flags = i32(_e339);
    let _e341 = flags;
    mode = (_e341 & 3i);
    let _e343 = flags;
    let _e345 = ((_e343 & 4i) == 0i);
    phi_491_ = _e345;
    if _e345 {
        let _e346 = backFace_u0028_();
        phi_491_ = _e346;
    }
    let _e348 = phi_491_;
    if _e348 {
        discard;
    }
    let _e349 = mode;
    let _e350 = (_e349 == 1i);
    phi_505_ = _e350;
    if _e350 {
        let _e352 = base_8[3u];
        let _e354 = mapRegion_1[2u];
        phi_505_ = (_e352 < _e354);
    }
    let _e357 = phi_505_;
    if _e357 {
        discard;
    }
    let _e358 = mode;
    if (_e358 != 2i) {
        base_8[3u] = 1f;
    }
    let _e361 = base_8;
    return _e361;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_21: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_1: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_272: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_55: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;

    let _e341 = world_1;
    let _e342 = dpdx(_e341);
    dx_1 = _e342;
    let _e343 = world_1;
    let _e344 = dpdy(_e343);
    dy = _e344;
    param_272 = 2i;
    let _e345 = mapUV_u0028_i1_u003b((&param_272));
    normalUV = _e345;
    let _e346 = normalUV;
    let _e347 = dpdx(_e346);
    uvX_1 = _e347;
    let _e348 = normalUV;
    let _e349 = dpdy(_e348);
    uvY_1 = _e349;
    let _e351 = uvX_1[0u];
    let _e353 = uvY_1[1u];
    let _e356 = uvX_1[1u];
    let _e358 = uvY_1[0u];
    det_2 = ((_e351 * _e353) - (_e356 * _e358));
    let _e361 = det_2;
    let _e362 = det_2;
    let _e364 = uvX_1;
    let _e365 = uvX_1;
    let _e368 = uvY_1;
    let _e369 = uvY_1;
    if ((_e361 * _e362) <= ((0.0000000001f * dot(_e364, _e365)) * dot(_e368, _e369))) {
        let _e373 = (*n_21);
        return _e373;
    }
    let _e374 = dx_1;
    let _e376 = uvY_1[1u];
    let _e378 = dy;
    let _e380 = uvX_1[1u];
    let _e383 = det_2;
    du = (((_e374 * _e376) - (_e378 * _e380)) * sign(_e383));
    let _e386 = dy;
    let _e388 = uvX_1[0u];
    let _e390 = dx_1;
    let _e392 = uvY_1[0u];
    let _e395 = det_2;
    dv = (((_e386 * _e388) - (_e390 * _e392)) * sign(_e395));
    let _e398 = du;
    let _e399 = (*n_21);
    let _e400 = (*n_21);
    let _e401 = du;
    tangent = (_e398 - (_e399 * dot(_e400, _e401)));
    let _e405 = tangent;
    let _e406 = tangent;
    let _e408 = du;
    let _e409 = du;
    if (dot(_e405, _e406) <= (0.0000000001f * dot(_e408, _e409))) {
        let _e413 = (*n_21);
        return _e413;
    }
    let _e414 = tangent;
    tangent = normalize(_e414);
    let _e416 = (*n_21);
    let _e417 = tangent;
    bitangent = cross(_e416, _e417);
    let _e419 = bitangent;
    let _e420 = dv;
    handedness = dot(_e419, _e420);
    let _e422 = handedness;
    let _e423 = handedness;
    let _e425 = dv;
    let _e426 = dv;
    if ((_e422 * _e423) <= (0.0000000001f * dot(_e425, _e426))) {
        let _e430 = (*n_21);
        return _e430;
    }
    let _e431 = (*sampleRGB);
    local_55 = ((_e431 * 2f) - vec3(1f));
    let _e437 = unnamed.emissionNormal[3u];
    let _e438 = local_55;
    let _e440 = (_e438.xy * _e437);
    local_55[0u] = _e440.x;
    local_55[1u] = _e440.y;
    let _e445 = tangent;
    let _e447 = local_55[0u];
    let _e449 = bitangent;
    let _e450 = handedness;
    let _e454 = local_55[1u];
    let _e457 = (*n_21);
    let _e459 = local_55[2u];
    param_273 = (((_e445 * _e447) + ((_e449 * sign(_e450)) * _e454)) + (_e457 * _e459));
    let _e462 = (*n_21);
    param_274 = _e462;
    let _e463 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
    return _e463;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_22: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_277: i32;
    var encoded: vec3<f32>;
    var param_278: i32;
    var xy: vec2<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: i32;
    var param_282: i32;
    var param_283: i32;
    var param_284: i32;
    var param_285: i32;
    var param_286: i32;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_56: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_11: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: f32;
    var param_295: f32;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var transmittedFraction: f32;
    var local_57: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var l_8: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var local_58: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var local_59: f32;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec2<f32>;
    var param_315: f32;
    var param_316: vec3<f32>;
    var param_317: f32;
    var param_318: f32;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: f32;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: f32;
    var param_335: f32;
    var param_336: f32;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_60: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_340: i32;
    var entry_1: vec2<f32>;
    var local_61: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_341: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_342: i32;
    var intensity_1: vec4<f32>;
    var param_343: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_1: bool;
    var isArea: bool;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var moreAt: i32;
    var param_344: i32;
    var param_345: i32;
    var param_346: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_347: i32;
    var settings_1: vec4<f32>;
    var param_348: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_349: f32;
    var param_350: bool;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: f32;
    var local_62: f32;
    var param_355: i32;
    var param_356: i32;
    var param_357: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_361: f32;
    var param_362: f32;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: f32;
    var param_366: f32;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: f32;
    var param_376: f32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: f32;
    var param_381: vec3<f32>;
    var param_382: f32;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: f32;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: f32;
    var param_394: f32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_63: f32;
    var reflection_2: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: f32;
    var param_401: f32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: f32;
    var param_407: f32;
    var param_408: f32;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_412: vec3<f32>;
    var param_413: f32;
    var param_414: f32;
    var param_415: vec3<f32>;
    var view_1: i32;
    var param_416: i32;
    var param_417: vec3<f32>;
    var param_418: vec3<f32>;
    var param_419: f32;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var param_422: vec3<f32>;
    var param_423: f32;
    var radiance: vec3<f32>;
    var param_424: vec3<f32>;
    var fresnelLoss: f32;
    var param_425: vec3<f32>;
    var param_426: vec3<f32>;
    var param_427: f32;
    var param_428: vec3<f32>;
    var phi_8995_: bool;
    var phi_9072_: bool;
    var phi_9182_: bool;
    var phi_9190_: bool;
    var phi_9202_: bool;
    var phi_9217_: bool;
    var phi_9704_: bool;

    let _e568 = unnamed.emissionNormal;
    emission = _e568.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e570 = surfaceNormal_1;
    param_275 = _e570;
    param_276 = vec3<f32>(0f, 1f, 0f);
    let _e571 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_275), (&param_276));
    n_22 = _e571;
    let _e572 = world_1;
    let _e573 = dpdx(_e572);
    dpdx_5 = _e573;
    let _e574 = world_1;
    let _e575 = dpdy(_e574);
    dpdy_5 = _e575;
    let _e577 = gl_FragCoord_1[2u];
    let _e578 = dpdx(_e577);
    let _e580 = gl_FragCoord_1[2u];
    let _e581 = dpdy(_e580);
    depthSlope_2 = vec2<f32>(_e578, _e581);
    param_277 = 2i;
    let _e583 = hasMap_u0028_i1_u003b((&param_277));
    if _e583 {
        param_278 = 2i;
        let _e584 = mapUV_u0028_i1_u003b((&param_278));
        let _e585 = textureSample(normalMapTexture, normalMapSampler, _e584);
        encoded = _e585.xyz;
        let _e588 = mapRegion_1[3u];
        if ((i32(_e588) & 16i) != 0i) {
            let _e592 = encoded;
            xy = ((_e592.xy * 2f) - vec2(1f));
            let _e597 = xy;
            let _e598 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e597, _e598))))));
        }
        let _e606 = n_22;
        param_279 = _e606;
        let _e607 = encoded;
        param_280 = _e607;
        let _e608 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
        n_22 = _e608;
    }
    param_281 = 4i;
    let _e609 = hasMap_u0028_i1_u003b((&param_281));
    if _e609 {
        param_282 = 4i;
        let _e610 = mapUV_u0028_i1_u003b((&param_282));
        let _e611 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e610);
        let _e612 = _e611.yz;
        orm[1u] = _e612.x;
        orm[2u] = _e612.y;
    }
    param_283 = 8i;
    let _e617 = hasMap_u0028_i1_u003b((&param_283));
    if _e617 {
        param_284 = 8i;
        let _e618 = mapUV_u0028_i1_u003b((&param_284));
        let _e619 = textureSample(occlusionMapTexture, occlusionMapSampler, _e618);
        orm[0u] = _e619.x;
    }
    param_285 = 16i;
    let _e622 = hasMap_u0028_i1_u003b((&param_285));
    if _e622 {
        param_286 = 16i;
        let _e623 = mapUV_u0028_i1_u003b((&param_286));
        let _e624 = textureSample(emissiveMapTexture, emissiveMapSampler, _e623);
        let _e626 = emission;
        emission = (_e626 * _e624.xyz);
    }
    let _e628 = mappedBase_u0028_();
    base_9 = _e628;
    let _e629 = backFace_u0028_();
    if _e629 {
        let _e630 = n_22;
        n_22 = -(_e630);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e634 = unnamed.drawFiber[3u];
    isStrand = (_e634 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e636 = isStrand;
    if _e636 {
        let _e639 = unnamed.drawFiber[3u];
        if (_e639 > 1.5f) {
            let _e641 = surfaceNormal_1;
            param_287 = _e641;
            param_288 = vec3<f32>(0f, 1f, 0f);
            let _e642 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_287), (&param_288));
            local_56 = _e642;
        } else {
            let _e643 = dpdx_5;
            param_289 = _e643;
            let _e644 = dpdy_5;
            param_290 = _e644;
            let _e645 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_289), (&param_290));
            local_56 = _e645;
        }
        let _e646 = local_56;
        strand = _e646;
    }
    let _e648 = unnamed.drawScatter;
    scatter_2 = _e648.xyz;
    let _e651 = metalRoughOcclusion[0u];
    let _e653 = orm[2u];
    metallic_5 = clamp((_e651 * _e653), 0f, 1f);
    let _e657 = metalRoughOcclusion[1u];
    let _e659 = orm[1u];
    roughness_11 = clamp((_e657 * _e659), 0.045f, 1f);
    let _e663 = orm[0u];
    let _e665 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e663, _e665);
    let _e668 = unnamed.drawThin;
    thin = _e668.xyz;
    let _e673 = unnamed_1.weatherData[1i][3u];
    let _e674 = (_e673 > 0f);
    phi_8995_ = _e674;
    if !(_e674) {
        let _e678 = unnamed_1.weatherData[0i];
        let _e681 = unnamed_1.weatherData[0i];
        let _e686 = unnamed_1.weatherData[1i][0u];
        let _e691 = unnamed_1.weatherData[1i][1u];
        phi_8995_ = (((dot(_e678, _e681) + _e686) + _e691) > 0f);
    }
    let _e695 = phi_8995_;
    weather = _e695;
    if NO_WEATHER {
        weather = false;
    }
    let _e696 = weather;
    if _e696 {
        let _e697 = base_9;
        b_6 = _e697.xyz;
        let _e699 = surfaceNormal_1;
        param_291 = _e699;
        param_292 = vec3<f32>(0f, 1f, 0f);
        let _e700 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_291), (&param_292));
        let _e701 = b_6;
        param_293 = _e701;
        let _e702 = metallic_5;
        param_294 = _e702;
        let _e703 = roughness_11;
        param_295 = _e703;
        let _e704 = ao_3;
        param_296 = _e704;
        let _e705 = n_22;
        param_297 = _e705;
        param_298 = _e700;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_293), (&param_294), (&param_295), (&param_296), (&param_297), (&param_298));
        let _e706 = param_293;
        b_6 = _e706;
        let _e707 = param_294;
        metallic_5 = _e707;
        let _e708 = param_295;
        roughness_11 = _e708;
        let _e709 = param_296;
        ao_3 = _e709;
        let _e710 = param_297;
        n_22 = _e710;
        let _e711 = b_6;
        base_9[0u] = _e711.x;
        base_9[1u] = _e711.y;
        base_9[2u] = _e711.z;
    }
    let _e721 = unnamed_1.localLights[2i][3u];
    if (_e721 > 0.5f) {
        let _e724 = metalRoughOcclusion[3u];
        let _e726 = metallic_5;
        local_57 = (clamp(_e724, 0f, 1f) * (1f - _e726));
    } else {
        local_57 = 0f;
    }
    let _e729 = local_57;
    transmittedFraction = _e729;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e730 = base_9;
    let _e732 = transmittedFraction;
    shadedBase = (_e730.xyz * (1f - _e732));
    let _e735 = metallic_5;
    let _e737 = snowCover;
    let _e740 = scatter_2;
    scatter_2 = (_e740 * ((1f - _e735) * (1f - _e737)));
    let _e744 = unnamed.drawScatter[3u];
    let _e745 = (_e744 > 0f);
    phi_9072_ = _e745;
    if _e745 {
        let _e746 = scatter_2;
        phi_9072_ = any((_e746 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e750 = phi_9072_;
    isSoft = _e750;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e751 = surfaceNormal_1;
    param_299 = _e751;
    let _e752 = n_22;
    param_300 = _e752;
    let _e753 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
    smoothNormal_1 = _e753;
    let _e754 = backFace_u0028_();
    if _e754 {
        let _e755 = smoothNormal_1;
        smoothNormal_1 = -(_e755);
    }
    let _e757 = snowCover;
    if (_e757 > 0.5f) {
        isStrand = false;
    }
    let _e759 = isSoft;
    if _e759 {
        let _e762 = unnamed.drawScatter[3u];
        lightDepth = _e762;
        let _e763 = smoothNormal_1;
        let _e766 = unnamed.drawScatter[3u];
        shadowOffset = (_e763 * _e766);
    }
    let _e768 = isStrand;
    if _e768 {
        isSoft = false;
        let _e771 = unnamed.drawFiber[2u];
        lightDepth = _e771;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e772 = metallic_5;
    let _e774 = snowCover;
    let _e777 = thin;
    thin = (_e777 * ((1f - _e772) * (1f - _e774)));
    let _e779 = thin;
    translucent = any((_e779 > vec3<f32>(0f, 0f, 0f)));
    let _e782 = shadedBase;
    let _e783 = thin;
    let _e788 = shadedBase;
    shadedBase = (_e788 / max(vec3<f32>(1f, 1f, 1f), (_e782 * (vec3(1f) + _e783))));
    let _e790 = shadedBase;
    let _e791 = thin;
    farBase = (_e790 * _e791);
    let _e794 = unnamed.camera;
    let _e796 = world_1;
    param_301 = (_e794.xyz - _e796);
    let _e798 = n_22;
    param_302 = _e798;
    let _e799 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_301), (&param_302));
    v_13 = _e799;
    let _e801 = unnamed.sun;
    param_303 = _e801.xyz;
    param_304 = vec3<f32>(0f, 0f, 0f);
    let _e803 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_303), (&param_304));
    l_8 = _e803;
    let _e804 = isStrand;
    if _e804 {
        let _e807 = unnamed.drawFiber[3u];
        if (_e807 > 1.5f) {
            let _e809 = strand;
            let _e810 = v_13;
            param_305 = (_e809 + (_e810 * 0.5f));
            let _e813 = strand;
            param_306 = _e813;
            let _e814 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_305), (&param_306));
            local_58 = _e814;
        } else {
            let _e815 = v_13;
            let _e816 = strand;
            let _e817 = v_13;
            let _e818 = strand;
            param_307 = (_e815 - (_e816 * dot(_e817, _e818)));
            let _e822 = n_22;
            param_308 = _e822;
            let _e823 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
            local_58 = _e823;
        }
        let _e824 = local_58;
        n_22 = _e824;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9182_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e828 = unnamed_1.cascadeView[3u];
        phi_9182_ = (_e828 < 0.5f);
    }
    let _e831 = phi_9182_;
    phi_9190_ = _e831;
    if !(_e831) {
        let _e833 = n_22;
        let _e834 = l_8;
        phi_9190_ = (dot(_e833, _e834) > 0f);
    }
    let _e838 = phi_9190_;
    let _e839 = translucent;
    let _e841 = isSoft;
    let _e843 = isStrand;
    let _e844 = (((_e838 || _e839) || _e841) || _e843);
    phi_9202_ = _e844;
    if !(_e844) {
        let _e846 = debugView_u0028_();
        phi_9202_ = (_e846 == 9i);
    }
    let _e849 = phi_9202_;
    if _e849 {
        let _e850 = surfaceNormal_1;
        param_309 = _e850;
        let _e851 = n_22;
        param_310 = _e851;
        let _e852 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_309), (&param_310));
        let _e853 = translucent;
        phi_9217_ = _e853;
        if _e853 {
            let _e854 = n_22;
            let _e855 = l_8;
            phi_9217_ = (dot(_e854, _e855) < 0f);
        }
        let _e859 = phi_9217_;
        if _e859 {
            let _e862 = unnamed.drawThin[3u];
            local_59 = _e862;
        } else {
            local_59 = 0f;
        }
        param_311 = _e852;
        let _e863 = dpdx_5;
        param_312 = _e863;
        let _e864 = dpdy_5;
        param_313 = _e864;
        let _e865 = depthSlope_2;
        param_314 = _e865;
        let _e866 = local_59;
        param_315 = _e866;
        let _e867 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
        shadow_3 = _e867;
        let _e868 = shadow_3;
        if (_e868 > 0f) {
            let _e870 = isStrand;
            if _e870 {
                let _e871 = shadedBase;
                param_316 = _e871;
                let _e872 = roughness_11;
                param_317 = _e872;
                param_318 = 1f;
                let _e873 = strand;
                param_319 = _e873;
                let _e874 = v_13;
                param_320 = _e874;
                let _e875 = l_8;
                param_321 = _e875;
                let _e876 = shadow_3;
                param_322 = _e876;
                let _e877 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322));
                direct_1 = _e877;
            } else {
                let _e878 = isSoft;
                if _e878 {
                    let _e879 = shadedBase;
                    param_323 = _e879;
                    let _e880 = roughness_11;
                    param_324 = _e880;
                    param_325 = 1f;
                    let _e881 = scatter_2;
                    param_326 = _e881;
                    let _e882 = n_22;
                    param_327 = _e882;
                    let _e883 = smoothNormal_1;
                    param_328 = _e883;
                    let _e884 = v_13;
                    param_329 = _e884;
                    let _e885 = l_8;
                    param_330 = _e885;
                    let _e886 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330));
                    let _e887 = shadow_3;
                    param_331 = _e887;
                    let _e888 = scatter_2;
                    param_332 = _e888;
                    let _e889 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_331), (&param_332));
                    let _e890 = shadow_3;
                    direct_1 = (_e886 * (_e889 / vec3(_e890)));
                } else {
                    let _e894 = shadedBase;
                    param_333 = _e894;
                    let _e895 = metallic_5;
                    param_334 = _e895;
                    let _e896 = roughness_11;
                    param_335 = _e896;
                    param_336 = 1f;
                    let _e897 = n_22;
                    param_337 = _e897;
                    let _e898 = v_13;
                    param_338 = _e898;
                    let _e899 = l_8;
                    param_339 = _e899;
                    let _e900 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
                    direct_1 = _e900;
                }
            }
            let _e901 = translucent;
            if _e901 {
                let _e902 = farBase;
                let _e903 = n_22;
                let _e904 = l_8;
                let _e910 = direct_1;
                direct_1 = (_e910 + (_e902 * (0.96f * max(-(dot(_e903, _e904)), 0f))));
            }
            let _e914 = unnamed_1.skyLight[0i];
            let _e916 = shadow_3;
            let _e918 = direct_1;
            direct_1 = (_e918 * (_e914.xyz * _e916));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e923 = unnamed_1.localLights[0i][0u];
    clustered = (_e923 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e925 = clustered;
    if _e925 {
        let _e928 = unnamed_1.localLights[1i];
        grid_3 = _e928;
        let _e931 = unnamed_1.localLights[2i];
        slices = _e931;
        let _e932 = screenPosition;
        let _e935 = screenPosition[2u];
        ndc_6 = (_e932.xy / vec2(_e935));
        let _e938 = ndc_6;
        let _e942 = grid_3;
        let _e946 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e938 * 0.5f) + vec2(0.5f)) * _e942.xy)), vec2<f32>(0f, 0f), (_e946.xy - vec2(1f))));
        let _e952 = world_1;
        let _e954 = unnamed.camera;
        range_3 = length((_e952 - _e954.xyz));
        let _e958 = range_3;
        let _e960 = slices[0u];
        if (_e958 <= _e960) {
            local_60 = 0i;
        } else {
            let _e962 = range_3;
            let _e964 = slices[0u];
            let _e968 = slices[1u];
            local_60 = i32(floor((log((_e962 / _e964)) * _e968)));
        }
        let _e972 = local_60;
        slice = _e972;
        let _e973 = slice;
        let _e975 = grid_3[2u];
        if (_e973 < i32(_e975)) {
            let _e978 = slice;
            let _e980 = grid_3[1u];
            let _e984 = tile_3[1u];
            let _e987 = grid_3[0u];
            let _e991 = tile_3[0u];
            cluster = ((((_e978 * i32(_e980)) + _e984) * i32(_e987)) + _e991);
            let _e994 = grid_3[3u];
            let _e996 = cluster;
            param_340 = (i32(_e994) + (_e996 / 2i));
            let _e999 = lightTexel_u0028_i1_u003b((&param_340));
            ranges = _e999;
            let _e1000 = cluster;
            if ((_e1000 & 1i) == 0i) {
                let _e1003 = ranges;
                local_61 = _e1003.xy;
            } else {
                let _e1005 = ranges;
                local_61 = _e1005.zw;
            }
            let _e1007 = local_61;
            entry_1 = _e1007;
            let _e1009 = entry_1[0u];
            first_4 = i32(_e1009);
            let _e1012 = entry_1[1u];
            count_6 = i32(_e1012);
        }
    }
    k_5 = 0i;
    loop {
        let _e1014 = k_5;
        let _e1015 = count_6;
        if (_e1014 < _e1015) {
            let _e1017 = first_4;
            let _e1018 = k_5;
            item = (_e1017 + _e1018);
            let _e1023 = unnamed_1.localLights[2i][2u];
            let _e1025 = item;
            param_341 = (i32(_e1023) + (_e1025 / 4i));
            let _e1028 = lightTexel_u0028_i1_u003b((&param_341));
            let _e1029 = item;
            let _e1030 = (_e1029 & 3i);
            i_10 = i32(select(select(select(_e1028[0i], _e1028[1i], (1i == _e1030)), _e1028[2i], (2i == _e1030)), _e1028[3i], (3i == _e1030)));
            let _e1046 = i_10;
            offset_14 = (4i * _e1046);
            let _e1048 = offset_14;
            param_342 = _e1048;
            let _e1049 = lightTexel_u0028_i1_u003b((&param_342));
            source = _e1049;
            let _e1050 = offset_14;
            param_343 = (_e1050 + 1i);
            let _e1052 = lightTexel_u0028_i1_u003b((&param_343));
            intensity_1 = _e1052;
            let _e1053 = intensity_1;
            if !(any((_e1053.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1058 = source;
            let _e1060 = world_1;
            delta_1 = (_e1058.xyz - _e1060);
            let _e1062 = delta_1;
            let _e1063 = delta_1;
            d2_ = dot(_e1062, _e1063);
            let _e1066 = source[3u];
            let _e1068 = source[3u];
            r2_ = (_e1066 * _e1068);
            let _e1070 = d2_;
            let _e1072 = d2_;
            let _e1073 = r2_;
            if ((_e1070 <= 0.00000000000000000001f) || (_e1072 >= _e1073)) {
                continue;
            }
            let _e1076 = delta_1;
            let _e1077 = d2_;
            toward = (_e1076 * inverseSqrt(_e1077));
            let _e1081 = intensity_1[3u];
            spot_1 = (_e1081 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1084 = intensity_1[3u];
            if (abs((_e1084 - 0.5f)) > 1f) {
                let _e1091 = unnamed_1.localLights[1i][3u];
                let _e1093 = i_10;
                let _e1097 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1091) + (3i * (_e1093 - i32(_e1097))));
                let _e1102 = moreAt;
                param_344 = _e1102;
                let _e1103 = lightTexel_u0028_i1_u003b((&param_344));
                lampMore = _e1103;
                let _e1105 = lampMore[0u];
                let _e1109 = unnamed.drawLayers[0u];
                if ((i32(_e1105) & i32(_e1109)) == 0i) {
                    continue;
                }
                let _e1114 = lampMore[2u];
                isArea = (_e1114 > 0f);
                let _e1116 = isArea;
                if _e1116 {
                    spot_1 = false;
                    let _e1117 = moreAt;
                    param_345 = (_e1117 + 1i);
                    let _e1119 = lightTexel_u0028_i1_u003b((&param_345));
                    areaSide_2 = _e1119;
                    let _e1120 = moreAt;
                    param_346 = (_e1120 + 2i);
                    let _e1122 = lightTexel_u0028_i1_u003b((&param_346));
                    areaRise_2 = _e1122;
                }
            }
            let _e1123 = translucent;
            let _e1124 = isSoft;
            let _e1126 = isStrand;
            litThrough = ((_e1123 || _e1124) || _e1126);
            let _e1128 = n_22;
            let _e1129 = toward;
            let _e1132 = litThrough;
            let _e1135 = isArea;
            if (((dot(_e1128, _e1129) <= 0f) && !(_e1132)) && !(_e1135)) {
                continue;
            }
            let _e1138 = d2_;
            let _e1139 = r2_;
            ratio = (_e1138 / _e1139);
            let _e1141 = ratio;
            let _e1142 = ratio;
            cutoff = max(0f, (1f - (_e1141 * _e1142)));
            let _e1146 = cutoff;
            let _e1147 = cutoff;
            let _e1149 = d2_;
            attenuation = ((_e1146 * _e1147) / max(_e1149, 0.0001f));
            let _e1153 = lampMore[1u];
            if (_e1153 != 0f) {
                let _e1155 = d2_;
                let _e1158 = lampMore[1u];
                let _e1160 = attenuation;
                attenuation = (_e1160 * pow(max(_e1155, 0.0001f), _e1158));
            }
            let _e1162 = offset_14;
            param_347 = (_e1162 + 2i);
            let _e1164 = lightTexel_u0028_i1_u003b((&param_347));
            cone = _e1164;
            let _e1165 = offset_14;
            param_348 = (_e1165 + 3i);
            let _e1167 = lightTexel_u0028_i1_u003b((&param_348));
            settings_1 = _e1167;
            shadowSpread_1 = 1f;
            let _e1168 = spot_1;
            if _e1168 {
                let _e1169 = cone;
                let _e1171 = toward;
                angle_1 = dot(_e1169.xyz, -(_e1171));
                let _e1174 = angle_1;
                let _e1176 = cone[3u];
                if (_e1174 <= _e1176) {
                    continue;
                }
                let _e1179 = settings_1[0u];
                let _e1181 = cone[3u];
                if (_e1179 > _e1181) {
                    let _e1184 = cone[3u];
                    let _e1186 = settings_1[0u];
                    let _e1187 = angle_1;
                    let _e1189 = attenuation;
                    attenuation = (_e1189 * smoothstep(_e1184, _e1186, _e1187));
                }
                let _e1192 = cone[3u];
                let _e1194 = cone[3u];
                let _e1200 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1192 * _e1194)))) / max(0.001f, _e1200));
                let _e1203 = shadowSpread_1;
                if (_e1203 > 1f) {
                    let _e1205 = shadowSpread_1;
                    let _e1206 = angle_1;
                    shadowSpread_1 = max(1f, (_e1205 * _e1206));
                }
            }
            seen_1 = 1f;
            let _e1210 = settings_1[1u];
            if (_e1210 > 0.5f) {
                let _e1212 = d2_;
                let _e1215 = settings_1[1u];
                param_349 = _e1215;
                let _e1216 = spot_1;
                param_350 = _e1216;
                let _e1217 = source;
                param_351 = _e1217.xyz;
                let _e1219 = toward;
                param_352 = _e1219;
                param_353 = sqrt(_e1212);
                let _e1220 = shadowSpread_1;
                param_354 = _e1220;
                let _e1221 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_349), (&param_350), (&param_351), (&param_352), (&param_353), (&param_354));
                seen_1 = _e1221;
            }
            phi_9704_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1224 = lampMore[3u];
                phi_9704_ = (_e1224 <= 0.5f);
            }
            let _e1227 = phi_9704_;
            if _e1227 {
                local_62 = 1f;
            } else {
                let _e1229 = lampMore[3u];
                let _e1232 = world_1;
                let _e1233 = smokeBall;
                let _e1237 = smokeBall[3u];
                let _e1238 = toward;
                let _e1241 = source;
                let _e1244 = i_10;
                param_355 = _e1244;
                param_356 = (i32(_e1229) - 1i);
                param_357 = (((_e1232 + _e1233.xyz) + (_e1238 * _e1237)) - _e1241.xyz);
                let _e1245 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_355), (&param_356), (&param_357));
                local_62 = _e1245;
            }
            let _e1246 = local_62;
            let _e1247 = seen_1;
            seen_1 = (_e1247 * _e1246);
            let _e1249 = seen_1;
            let _e1250 = attenuation;
            attenuation = (_e1250 * _e1249);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1252 = isArea;
            if _e1252 {
                let _e1253 = cone;
                let _e1255 = toward;
                if (dot(_e1253.xyz, _e1255) >= 0f) {
                    continue;
                }
                let _e1258 = delta_1;
                param_358 = _e1258;
                let _e1259 = areaSide_2;
                param_359 = _e1259.xyz;
                let _e1261 = areaRise_2;
                param_360 = _e1261.xyz;
                let _e1263 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_358), (&param_359), (&param_360));
                areaArriving = _e1263;
                let _e1264 = areaArriving;
                solidAngle_1 = length(_e1264);
                let _e1266 = solidAngle_1;
                if (_e1266 <= 0.000000001f) {
                    continue;
                }
                let _e1268 = areaArriving;
                let _e1269 = solidAngle_1;
                toward = (_e1268 / vec3(_e1269));
                let _e1272 = d2_;
                let _e1274 = solidAngle_1;
                let _e1277 = lampMore[2u];
                let _e1279 = attenuation;
                attenuation = (_e1279 * ((max(_e1272, 0.0001f) * _e1274) / _e1277));
                let _e1281 = n_22;
                let _e1282 = toward;
                areaUpright = dot(_e1281, _e1282);
                let _e1284 = litThrough;
                if !(_e1284) {
                    let _e1286 = solidAngle_1;
                    let _e1288 = areaUpright;
                    param_361 = _e1288;
                    param_362 = (_e1286 / 3.1415927f);
                    let _e1289 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_361), (&param_362));
                    areaRisen = _e1289;
                    let _e1290 = shadedBase;
                    param_363 = _e1290;
                    let _e1291 = metallic_5;
                    param_364 = _e1291;
                    let _e1292 = roughness_11;
                    param_365 = _e1292;
                    let _e1294 = settings_1[3u];
                    param_366 = _e1294;
                    let _e1295 = n_22;
                    param_367 = _e1295;
                    let _e1296 = v_13;
                    param_368 = _e1296;
                    let _e1297 = delta_1;
                    param_369 = _e1297;
                    let _e1298 = areaSide_2;
                    param_370 = _e1298.xyz;
                    let _e1300 = areaRise_2;
                    param_371 = _e1300.xyz;
                    let _e1302 = cone;
                    param_372 = _e1302.xyz;
                    let _e1304 = solidAngle_1;
                    param_373 = _e1304;
                    let _e1305 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373));
                    lampHighlight = _e1305;
                    let _e1306 = toward;
                    let _e1307 = n_22;
                    let _e1308 = areaUpright;
                    areaLeaning = (_e1306 - (_e1307 * _e1308));
                    let _e1311 = areaLeaning;
                    areaTilt = length(_e1311);
                    let _e1313 = areaTilt;
                    if (_e1313 > 0.00001f) {
                        let _e1315 = n_22;
                        let _e1316 = areaRisen;
                        let _e1318 = areaLeaning;
                        let _e1319 = areaRisen;
                        let _e1320 = areaRisen;
                        let _e1325 = areaTilt;
                        toward = ((_e1315 * _e1316) + (_e1318 * (sqrt(max(0f, (1f - (_e1319 * _e1320)))) / _e1325)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1330 = isStrand;
            if _e1330 {
                let _e1331 = shadedBase;
                param_374 = _e1331;
                let _e1332 = roughness_11;
                param_375 = _e1332;
                let _e1334 = settings_1[3u];
                param_376 = _e1334;
                let _e1335 = strand;
                param_377 = _e1335;
                let _e1336 = v_13;
                param_378 = _e1336;
                let _e1337 = toward;
                param_379 = _e1337;
                let _e1338 = seen_1;
                param_380 = _e1338;
                let _e1339 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380));
                reflected = _e1339;
            } else {
                let _e1340 = isSoft;
                if _e1340 {
                    let _e1341 = shadedBase;
                    param_381 = _e1341;
                    let _e1342 = roughness_11;
                    param_382 = _e1342;
                    let _e1344 = settings_1[3u];
                    param_383 = _e1344;
                    let _e1345 = scatter_2;
                    param_384 = _e1345;
                    let _e1346 = n_22;
                    param_385 = _e1346;
                    let _e1347 = smoothNormal_1;
                    param_386 = _e1347;
                    let _e1348 = v_13;
                    param_387 = _e1348;
                    let _e1349 = toward;
                    param_388 = _e1349;
                    let _e1350 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388));
                    let _e1351 = seen_1;
                    param_389 = _e1351;
                    let _e1352 = scatter_2;
                    param_390 = _e1352;
                    let _e1353 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_389), (&param_390));
                    let _e1354 = seen_1;
                    reflected = (_e1350 * (_e1353 / vec3(max(_e1354, 0.00001f))));
                } else {
                    let _e1359 = shadedBase;
                    param_391 = _e1359;
                    let _e1360 = metallic_5;
                    param_392 = _e1360;
                    let _e1361 = roughness_11;
                    param_393 = _e1361;
                    let _e1363 = settings_1[3u];
                    param_394 = _e1363;
                    let _e1364 = n_22;
                    param_395 = _e1364;
                    let _e1365 = v_13;
                    param_396 = _e1365;
                    let _e1366 = toward;
                    param_397 = _e1366;
                    let _e1367 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397));
                    reflected = _e1367;
                }
            }
            let _e1368 = lampHighlight;
            let _e1369 = reflected;
            reflected = (_e1369 + _e1368);
            let _e1371 = translucent;
            if _e1371 {
                let _e1372 = farBase;
                let _e1373 = n_22;
                let _e1374 = toward;
                let _e1380 = reflected;
                reflected = (_e1380 + (_e1372 * (0.96f * max(-(dot(_e1373, _e1374)), 0f))));
            }
            let _e1382 = reflected;
            let _e1383 = intensity_1;
            let _e1386 = attenuation;
            let _e1389 = direct_1;
            direct_1 = (_e1389 + ((_e1382 * _e1383.xyz) * (_e1386 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1391 = k_5;
            k_5 = (_e1391 + 1i);
        }
    }
    let _e1393 = isStrand;
    if _e1393 {
        let _e1394 = roughness_11;
        local_63 = max(_e1394, 0.8f);
    } else {
        let _e1396 = roughness_11;
        local_63 = _e1396;
    }
    let _e1397 = shadedBase;
    param_398 = _e1397;
    let _e1398 = metallic_5;
    param_399 = _e1398;
    let _e1399 = local_63;
    param_400 = _e1399;
    let _e1400 = ao_3;
    param_401 = _e1400;
    let _e1401 = n_22;
    param_402 = _e1401;
    let _e1402 = v_13;
    param_403 = _e1402;
    let _e1403 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404));
    let _e1404 = param_404;
    reflection_2 = _e1404;
    ambient_1 = _e1403;
    let _e1405 = translucent;
    if _e1405 {
        let _e1406 = n_22;
        let _e1408 = farBase;
        param_405 = _e1408;
        param_406 = 0f;
        param_407 = 1f;
        let _e1409 = ao_3;
        param_408 = _e1409;
        param_409 = -(_e1406);
        let _e1410 = v_13;
        param_410 = _e1410;
        let _e1411 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410), (&param_411));
        let _e1412 = param_411;
        mirrored = _e1412;
        behind_1 = _e1411;
        let _e1413 = behind_1;
        let _e1414 = mirrored;
        let _e1416 = ambient_1;
        ambient_1 = (_e1416 + (_e1413 - _e1414));
    }
    let _e1418 = shadedBase;
    param_412 = _e1418;
    let _e1419 = metallic_5;
    param_413 = _e1419;
    let _e1420 = ao_3;
    param_414 = _e1420;
    let _e1421 = n_22;
    param_415 = _e1421;
    let _e1422 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_412), (&param_413), (&param_414), (&param_415));
    flash_1 = _e1422;
    let _e1423 = debugView_u0028_();
    view_1 = _e1423;
    let _e1424 = view_1;
    if (_e1424 != 0i) {
        let _e1426 = direct_1;
        let _e1427 = flash_1;
        let _e1431 = unnamed.sun[3u];
        let _e1433 = ambient_1;
        let _e1434 = reflection_2;
        let _e1438 = unnamed.sun[3u];
        let _e1440 = reflection_2;
        let _e1443 = unnamed.sun[3u];
        let _e1445 = view_1;
        param_416 = _e1445;
        let _e1446 = base_9;
        param_417 = _e1446.xyz;
        let _e1448 = n_22;
        param_418 = _e1448;
        let _e1449 = roughness_11;
        param_419 = _e1449;
        param_420 = ((_e1426 + _e1427) * _e1431);
        param_421 = ((_e1433 - _e1434) * _e1438);
        param_422 = (_e1440 * _e1443);
        let _e1450 = shadow_3;
        param_423 = _e1450;
        let _e1451 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422), (&param_423));
        return _e1451;
    }
    let _e1452 = flash_1;
    let _e1453 = ambient_1;
    ambient_1 = (_e1453 + _e1452);
    let _e1455 = direct_1;
    let _e1456 = ambient_1;
    let _e1458 = emission;
    param_424 = ((_e1455 + _e1456) + _e1458);
    let _e1460 = applyHaze_u0028_vf3_u003b((&param_424));
    let _e1463 = unnamed.sun[3u];
    radiance = (_e1460 * _e1463);
    let _e1465 = transmittedFraction;
    if (_e1465 > 0f) {
        let _e1467 = n_22;
        let _e1468 = v_13;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1467, _e1468), 0f, 1f)), 5f))));
        let _e1476 = n_22;
        param_425 = _e1476;
        let _e1477 = v_13;
        param_426 = _e1477;
        let _e1478 = roughness_11;
        param_427 = _e1478;
        let _e1479 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_425), (&param_426), (&param_427));
        let _e1480 = base_9;
        let _e1483 = transmittedFraction;
        let _e1484 = fresnelLoss;
        let _e1488 = radiance;
        radiance = (_e1488 + ((_e1479 * _e1480.xyz) * (_e1483 * (1f - _e1484))));
    }
    let _e1491 = surfaceMode[1u];
    if (_e1491 > 0.5f) {
        let _e1493 = radiance;
        let _e1496 = clamp(_e1493, vec3(0f), vec3(65504f));
        let _e1498 = base_9[3u];
        return vec4<f32>(_e1496.x, _e1496.y, _e1496.z, _e1498);
    }
    let _e1503 = radiance;
    param_428 = _e1503;
    let _e1504 = linearToSrgb_u0028_vf3_u003b((&param_428));
    let _e1506 = base_9[3u];
    return vec4<f32>(_e1504.x, _e1504.y, _e1504.z, _e1506);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e324 = gl_FragCoord_1;
    let _e327 = unnamed.pixelToNdc;
    let _e331 = unnamed.pixelToNdc;
    let _e333 = ((_e324.xy * _e327.xy) + _e331.zw);
    let _e336 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e333.x, _e333.y, 1f, _e336);
    let _e341 = unnamed.drawMaterial;
    let _e342 = _e341.xy;
    let _e344 = unnamed.drawTransmission;
    let _e345 = _e344.yz;
    surfaceMode = vec4<f32>(_e342.x, _e342.y, _e345.x, _e345.y);
    let _e352 = unnamed.drawFactors;
    let _e353 = _e352.xyz;
    let _e356 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e353.x, _e353.y, _e353.z, _e356);
    let _e361 = physicalColor_u0028_();
    pixel = _e361;
    let _e362 = debugView_u0028_();
    if (_e362 == 0i) {
        let _e364 = softEdge_u0028_();
        let _e366 = pixel[3u];
        pixel[3u] = (_e366 * _e364);
    }
    return;
}

@fragment
fn main(@location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(1) coord: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(0) albedo: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(2) world: vec3<f32>, @location(4) shadowCoord: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(5) lightmapCoord: vec3<f32>, @location(7) @interpolate(flat) pointSource: vec4<f32>) -> @location(0) vec4<f32> {
    mapRegion_1 = mapRegion;
    coord_1 = coord;
    gl_FrontFacing_1 = gl_FrontFacing;
    albedo_1 = albedo;
    gl_FragCoord_1 = gl_FragCoord;
    world_1 = world;
    shadowCoord_1 = shadowCoord;
    surfaceNormal_1 = surfaceNormal;
    lightmapCoord_1 = lightmapCoord;
    pointSource_1 = pointSource;
    main_1();
    let _e21 = pixel;
    return _e21;
}
