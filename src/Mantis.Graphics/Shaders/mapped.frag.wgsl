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
    cloudMotion: vec4<f32>,
    weatherData: array<vec4<f32>, 22>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
    hazeColors: array<vec4<f32>, 2>,
    rainMap: array<vec4<f32>, 3>,
    smokeMap: array<vec4<f32>, 4>,
}

@id(11) override NO_SCATTER: bool = false;
@id(12) override NO_FIBER: bool = false;
@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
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

    let _e326 = screenPosition[3u];
    reach = _e326;
    let _e327 = reach;
    if (_e327 <= 0f) {
        return 1f;
    }
    let _e329 = screenPosition;
    let _e332 = screenPosition[2u];
    ndc = (_e329.xy / vec2(_e332));
    let _e335 = ndc;
    uv = ((_e335 * 0.5f) + vec2(0.5f));
    let _e340 = uv[1u];
    uv[1u] = (1f - _e340);
    let _e343 = uv;
    let _e344 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e343, 0f);
    d = _e344.x;
    let _e346 = d;
    if (_e346 >= 0.9999998f) {
        return 1f;
    }
    let _e349 = unnamed_1.cameraInverse;
    let _e350 = ndc;
    let _e351 = d;
    hit = (_e349 * vec4<f32>(_e350.x, _e350.y, _e351, 1f));
    let _e357 = hit[3u];
    let _e358 = hit;
    let _e361 = (_e358.xyz / vec3(_e357));
    hit[0u] = _e361.x;
    hit[1u] = _e361.y;
    hit[2u] = _e361.z;
    let _e368 = hit;
    let _e370 = world_1;
    behind = (_e368.xyz - _e370);
    let _e372 = behind;
    let _e373 = world_1;
    let _e375 = unnamed.camera;
    if (dot(_e372, (_e373 - _e375.xyz)) > 0f) {
        let _e380 = behind;
        local = length(_e380);
    } else {
        local = 0f;
    }
    let _e382 = local;
    gap = _e382;
    let _e383 = reach;
    let _e384 = gap;
    return smoothstep(0f, _e383, _e384);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e318 = mapRegion_1[3u];
    return ((i32(_e318) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e318 = (*c);
    (*c) = clamp(_e318, vec3(0f), vec3(1f));
    let _e322 = (*c);
    let _e327 = (*c);
    let _e329 = (*c);
    return select(((pow(_e322, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e327 * 12.92f), (_e329 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e318 = (*c_1);
    let _e324 = (*c_1);
    let _e327 = (*c_1);
    return select(pow(((_e318 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e324 / vec3(12.92f)), (_e327 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_7748_: bool;

    let _e332 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e332));
    let _e335 = gl_FragCoord_1;
    let _e337 = size;
    uv_1 = (_e335.xy / _e337);
    let _e340 = surfaceMode[3u];
    if (_e340 > 0f) {
        let _e342 = (*v);
        let _e344 = (*n);
        let _e346 = surfaceMode[2u];
        ray = refract(-(_e342), _e344, (1f / max(_e346, 1f)));
        let _e351 = unnamed_1.cameraViewProjection;
        let _e352 = world_1;
        entry = (_e351 * vec4<f32>(_e352.x, _e352.y, _e352.z, 1f));
        let _e359 = unnamed_1.cameraViewProjection;
        let _e360 = world_1;
        let _e361 = ray;
        let _e363 = surfaceMode[3u];
        let _e365 = (_e360 + (_e361 * _e363));
        exitClip = (_e359 * vec4<f32>(_e365.x, _e365.y, _e365.z, 1f));
        let _e372 = entry[3u];
        let _e373 = (_e372 > 0f);
        phi_7748_ = _e373;
        if _e373 {
            let _e375 = exitClip[3u];
            phi_7748_ = (_e375 > 0f);
        }
        let _e378 = phi_7748_;
        if _e378 {
            let _e379 = exitClip;
            let _e382 = exitClip[3u];
            let _e385 = entry;
            let _e388 = entry[3u];
            screenShift = (((_e379.xy / vec2(_e382)) - (_e385.xy / vec2(_e388))) * 0.5f);
            let _e394 = screenShift[1u];
            screenShift[1u] = -(_e394);
            let _e397 = screenShift;
            let _e398 = uv_1;
            uv_1 = (_e398 + _e397);
        }
    }
    let _e400 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e400));
    let _e405 = uv_1;
    let _e406 = size;
    let _e409 = limit;
    let _e411 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e405, (vec2(0.5f) / _e406), _e409));
    c_2 = _e411.xyz;
    let _e413 = (*roughness);
    let _e414 = (*roughness);
    let _e418 = size[1u];
    blurTexels = (((_e413 * _e414) * 0.02f) * _e418);
    let _e420 = blurTexels;
    if (_e420 >= 1f) {
        let _e422 = blurTexels;
        let _e423 = size;
        step_ = (vec2(_e422) / _e423);
        let _e426 = uv_1;
        let _e428 = step_[0u];
        let _e430 = step_[1u];
        let _e433 = size;
        let _e436 = limit;
        let _e438 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e426 + vec2<f32>(_e428, _e430)), (vec2(0.5f) / _e433), _e436));
        let _e440 = c_2;
        c_2 = (_e440 + _e438.xyz);
        let _e442 = uv_1;
        let _e444 = step_[0u];
        let _e447 = step_[1u];
        let _e450 = size;
        let _e453 = limit;
        let _e455 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e442 + vec2<f32>(-(_e444), _e447)), (vec2(0.5f) / _e450), _e453));
        let _e457 = c_2;
        c_2 = (_e457 + _e455.xyz);
        let _e459 = uv_1;
        let _e461 = step_[0u];
        let _e463 = step_[1u];
        let _e467 = size;
        let _e470 = limit;
        let _e472 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e459 + vec2<f32>(_e461, -(_e463))), (vec2(0.5f) / _e467), _e470));
        let _e474 = c_2;
        c_2 = (_e474 + _e472.xyz);
        let _e476 = uv_1;
        let _e477 = step_;
        let _e479 = size;
        let _e482 = limit;
        let _e484 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e476 - _e477), (vec2(0.5f) / _e479), _e482));
        let _e486 = c_2;
        c_2 = (_e486 + _e484.xyz);
        let _e488 = c_2;
        c_2 = (_e488 * 0.2f);
    }
    let _e491 = surfaceMode[1u];
    if (_e491 > 0.5f) {
        let _e493 = c_2;
        local_1 = _e493;
    } else {
        let _e494 = c_2;
        param = _e494;
        let _e495 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e495;
    }
    let _e496 = local_1;
    return _e496;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e320 = unnamed_1.hazeColors[1i];
    let _e322 = (*light);
    let _e325 = (*light);
    return (_e320.xyz * ((0.42f * pow(_e322, 38f)) + (0.29f * pow(_e325, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e321 = unnamed.sun;
    let _e324 = unnamed.sun;
    if (dot(_e321.xyz, _e324.xyz) > 0.00000000000000000001f) {
        let _e328 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e328, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e332 = local_2;
    away = _e332;
    let _e334 = unnamed.fog;
    let _e338 = unnamed_1.hazeColors[0i];
    let _e340 = away;
    return mix(_e334.xyz, _e338.xyz, vec3(_e340));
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

    let _e328 = unnamed.fog[3u];
    if (_e328 <= 0f) {
        let _e330 = (*c_3);
        return _e330;
    }
    let _e331 = world_1;
    let _e333 = unnamed.camera;
    path = (_e331 - _e333.xyz);
    let _e336 = path;
    dist = length(_e336);
    let _e338 = path;
    let _e339 = dist;
    let _e344 = unnamed.sun;
    light_2 = max(0f, dot((_e338 / vec3(max(_e339, 0.001f))), _e344.xyz));
    let _e350 = unnamed.fog[3u];
    let _e352 = dist;
    let _e357 = world_1[1u];
    air = (1f - exp(((-(_e350) * max(0f, (_e352 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e357 * 0.05f)), 0f, 1f))))));
    let _e366 = light_2;
    param_1 = _e366;
    let _e367 = hazeColor_u0028_f1_u003b((&param_1));
    let _e368 = light_2;
    param_2 = _e368;
    let _e369 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e367 + _e369);
    let _e371 = (*c_3);
    let _e372 = airColor;
    param_3 = _e372;
    let _e373 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e374 = air;
    return mix(_e371, _e373, vec3(_e374));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e321 = unnamed_1.bakedLight[0i];
    let _e324 = (*x);
    let _e325 = (*y);
    let _e328 = textureLoad(environmentMapTexture, (vec2<i32>(_e321.xy) + vec2<i32>(_e324, _e325)), 0i);
    return _e328;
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
    var phi_4722_: bool;
    var phi_4729_: bool;

    let _e340 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e340.xyz);
    phi_4722_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e347 = unnamed_1.bakedLight[0i][2u];
        phi_4722_ = (_e347 < 0.5f);
    }
    let _e350 = phi_4722_;
    phi_4729_ = _e350;
    if !(_e350) {
        let _e353 = count[0u];
        phi_4729_ = (_e353 < 1i);
    }
    let _e356 = phi_4729_;
    if _e356 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e357 = world_1;
    let _e360 = unnamed_1.bakedLight[1i];
    let _e365 = unnamed_1.bakedLight[2i];
    cell = ((_e357 - _e360.xyz) / _e365.xyz);
    let _e368 = count;
    last = vec3<f32>((_e368 - vec3(1i)));
    let _e372 = cell;
    let _e374 = cell;
    let _e375 = last;
    beyond = max(-(_e372), (_e374 - _e375));
    let _e379 = beyond[0u];
    let _e381 = beyond[1u];
    let _e383 = beyond[2u];
    if (max(_e379, max(_e381, _e383)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e387 = cell;
    let _e391 = last;
    at = vec3<i32>(clamp(floor((_e387 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e391));
    let _e397 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e397) / 8i);
    let _e401 = at[2u];
    let _e403 = count[1u];
    let _e406 = at[1u];
    let _e409 = count[0u];
    let _e412 = at[0u];
    index = ((((_e401 * _e403) + _e406) * _e409) + _e412);
    let _e414 = index;
    let _e415 = columns;
    x_1 = ((_e414 - (i32(floor((f32(_e414) / f32(_e415)))) * _e415)) * 8i);
    let _e427 = unnamed_1.bakedLight[1i][3u];
    let _e429 = index;
    let _e430 = columns;
    y_1 = (i32(_e427) + ((_e429 / _e430) * 9i));
    let _e434 = x_1;
    param_4 = (_e434 + 3i);
    let _e436 = y_1;
    param_5 = _e436;
    let _e437 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e437.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e440 = (*n_1);
    across = vec4<f32>(1f, _e440.x, _e440.y, _e440.z);
    let _e445 = x_1;
    param_6 = _e445;
    let _e446 = y_1;
    param_7 = _e446;
    let _e447 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e448 = across;
    let _e450 = x_1;
    param_8 = (_e450 + 1i);
    let _e452 = y_1;
    param_9 = _e452;
    let _e453 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e454 = across;
    let _e456 = x_1;
    param_10 = (_e456 + 2i);
    let _e458 = y_1;
    param_11 = _e458;
    let _e459 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e460 = across;
    light_3 = vec3<f32>(dot(_e447, _e448), dot(_e453, _e454), dot(_e459, _e460));
    let _e463 = light_3;
    let _e467 = unnamed_1.skyLight[1i];
    let _e472 = unnamed.sun[3u];
    param_12 = ((max(_e463, vec3<f32>(0f, 0f, 0f)) * _e467.xyz) * _e472);
    let _e474 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e474;
}

fn debugDraw_u0028_() -> i32 {
    let _e318 = mapRegion_1[3u];
    return (i32(_e318) >> u32(10i));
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
    let _e332 = (*view);
    if (_e332 == 1i) {
        let _e334 = (*base);
        param_13 = _e334;
        let _e335 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e335;
    } else {
        let _e336 = (*view);
        if (_e336 == 2i) {
            let _e338 = (*n_2);
            c_4 = clamp(((_e338 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e345 = (*view);
            if (_e345 == 3i) {
                let _e347 = (*roughness_1);
                c_4 = vec3(_e347);
            } else {
                let _e349 = (*view);
                if (_e349 == 4i) {
                    let _e351 = world_1;
                    let _e353 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e351, _e353.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e362 = (*view);
                    if (_e362 == 5i) {
                        let _e364 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e364 + 1i)) * 10368889u) & 16777215u);
                        let _e369 = id;
                        let _e373 = id;
                        let _e378 = id;
                        c_4 = (vec3<f32>(f32((_e369 >> u32(16i))), f32(((_e373 >> u32(8i)) & 255u)), f32((_e378 & 255u))) / vec3(255f));
                    } else {
                        let _e384 = (*view);
                        if (_e384 == 6i) {
                            let _e386 = (*direct);
                            param_14 = _e386;
                            let _e387 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e387;
                        } else {
                            let _e388 = (*view);
                            if (_e388 == 7i) {
                                let _e390 = (*indirect);
                                param_15 = _e390;
                                let _e391 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e391;
                            } else {
                                let _e392 = (*view);
                                if (_e392 == 8i) {
                                    let _e394 = (*reflection);
                                    param_16 = _e394;
                                    let _e395 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e395;
                                } else {
                                    let _e396 = (*view);
                                    if (_e396 == 9i) {
                                        let _e398 = (*shadow);
                                        c_4 = vec3(_e398);
                                    } else {
                                        let _e400 = (*view);
                                        if (_e400 == 12i) {
                                            let _e402 = (*n_2);
                                            param_17 = _e402;
                                            let _e403 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e403;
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
    let _e404 = c_4;
    return vec4<f32>(_e404.x, _e404.y, _e404.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e323 = unnamed_1.rainMap[2i][1u];
    side = i32(_e323);
    let _e325 = side;
    let _e327 = (*at_1);
    (*at_1) = (_e327 & vec2((_e325 - 1i)));
    let _e330 = (*layer);
    let _e331 = side;
    let _e337 = (*at_1)[0u];
    let _e342 = (*at_1)[1u];
    let _e344 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e330 * (_e331 >> u32(2i)))) + (_e337 >> u32(2i))), _e342), 0i);
    let _e346 = (*at_1)[0u];
    let _e347 = (_e346 & 3i);
    return select(select(select(_e344[0i], _e344[1i], (1i == _e347)), _e344[2i], (2i == _e347)), _e344[3i], (3i == _e347));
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
    var phi_3246_: bool;

    let _e338 = (*layer_1);
    if (_e338 == 0i) {
        let _e343 = unnamed_1.rainMap[2i][2u];
        local_3 = _e343;
    } else {
        let _e347 = unnamed_1.rainMap[2i][3u];
        local_3 = _e347;
    }
    let _e348 = local_3;
    if (_e348 < 0.5f) {
        return 0f;
    }
    let _e350 = (*layer_1);
    let _e353 = unnamed_1.rainMap[_e350];
    window = _e353;
    let _e354 = (*p);
    let _e356 = window;
    let _e359 = (*p)[1u];
    let _e365 = unnamed_1.rainMap[2i][0u];
    let _e368 = (*n_3);
    at_2 = ((((_e354.xz + (_e356.zw * _e359)) / vec2(_e365)) + (_e368.xz * 1.5f)) - vec2(0.5f));
    let _e375 = (*p)[1u];
    let _e379 = unnamed_1.rainMap[2i][0u];
    let _e382 = (*n_3)[1u];
    height = (_e375 + ((1.5f * _e379) * _e382));
    let _e385 = at_2;
    first = floor(_e385);
    let _e387 = first;
    let _e388 = window;
    inside = (_e387 - _e388.xy);
    let _e391 = inside;
    let _e393 = any((_e391 < vec2<f32>(0f, 0f)));
    phi_3246_ = _e393;
    if !(_e393) {
        let _e395 = inside;
        let _e399 = unnamed_1.rainMap[2i][1u];
        phi_3246_ = any((_e395 >= vec2((_e399 - 1f))));
    }
    let _e405 = phi_3246_;
    if _e405 {
        return 0f;
    }
    let _e406 = first;
    texel = vec2<i32>(_e406);
    let _e408 = at_2;
    let _e409 = first;
    f = (_e408 - _e409);
    let _e411 = texel;
    param_18 = _e411;
    let _e412 = (*layer_1);
    param_19 = _e412;
    let _e413 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e414 = texel;
    param_20 = (_e414 + vec2<i32>(1i, 0i));
    let _e416 = (*layer_1);
    param_21 = _e416;
    let _e417 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e418 = texel;
    param_22 = (_e418 + vec2<i32>(0i, 1i));
    let _e420 = (*layer_1);
    param_23 = _e420;
    let _e421 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e422 = texel;
    param_24 = (_e422 + vec2<i32>(1i, 1i));
    let _e424 = (*layer_1);
    param_25 = _e424;
    let _e425 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e413, _e417, _e421, _e425);
    let _e427 = above;
    let _e428 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e427 > vec4(_e428)));
    let _e433 = covered[0u];
    let _e435 = covered[1u];
    let _e437 = f[0u];
    let _e440 = covered[2u];
    let _e442 = covered[3u];
    let _e444 = f[0u];
    let _e447 = f[1u];
    return mix(mix(_e433, _e435, _e437), mix(_e440, _e442, _e444), _e447);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e321 = (*v_1);
    let _e322 = (*v_1);
    length2_ = dot(_e321, _e322);
    let _e324 = length2_;
    if (_e324 > 0.00000000000000000001f) {
        let _e326 = (*v_1);
        let _e327 = length2_;
        local_4 = (_e326 * inverseSqrt(_e327));
    } else {
        let _e330 = (*fallback);
        local_4 = _e330;
    }
    let _e331 = local_4;
    return _e331;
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

    let _e331 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e331);
    let _e335 = unnamed_1.weatherData[2i];
    let _e340 = unnamed_1.weatherData[3i][3u];
    slant = (_e335.xy / vec2(max(_e340, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e344 = i;
        if (_e344 < 8i) {
            let _e346 = i;
            let _e347 = count_1;
            if (_e346 >= _e347) {
                break;
            }
            let _e349 = i;
            let _e354 = unnamed_1.weatherData[(4i + (2i * _e349))];
            lo = _e354.xyz;
            let _e356 = i;
            let _e361 = unnamed_1.weatherData[(5i + (2i * _e356))];
            hi = _e361.xyz;
            let _e364 = lo[1u];
            let _e366 = (*p_1)[1u];
            h = (_e364 - _e366);
            let _e368 = h;
            if (_e368 < 0f) {
                continue;
            }
            let _e370 = (*p_1);
            let _e372 = slant;
            let _e373 = h;
            q = (_e370.xz - (_e372 * _e373));
            let _e377 = q[0u];
            let _e379 = lo[0u];
            let _e382 = hi[0u];
            let _e384 = q[0u];
            let _e388 = q[1u];
            let _e390 = lo[2u];
            let _e393 = hi[2u];
            let _e395 = q[1u];
            inside_1 = min(min((_e377 - _e379), (_e382 - _e384)), min((_e388 - _e390), (_e393 - _e395)));
            let _e399 = h;
            edge = (0.08f + (0.03f * _e399));
            let _e402 = cover;
            let _e403 = edge;
            let _e405 = edge;
            let _e406 = inside_1;
            cover = max(_e402, smoothstep(-(_e403), _e405, _e406));
            continue;
        } else {
            break;
        }
        continuing {
            let _e409 = i;
            i = (_e409 + 1i);
        }
    }
    let _e411 = cover;
    return _e411;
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

    let _e333 = unnamed_1.weatherData[1i][2u];
    flash = _e333;
    let _e334 = flash;
    if (NO_WEATHER || (_e334 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e337 = world_1;
    param_26 = _e337;
    let _e338 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e339 = surfaceNormal_1;
    param_27 = _e339;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e340 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e341 = world_1;
    param_29 = _e341;
    param_30 = _e340;
    param_31 = 0i;
    let _e342 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e338, _e342);
    let _e344 = cover_1;
    open = (1f - (0.75f * _e344));
    let _e347 = flash;
    let _e348 = open;
    let _e352 = unnamed_1.weatherData[3i];
    let _e355 = (*base_1);
    let _e357 = (*metallic);
    let _e360 = (*ao);
    let _e363 = (*n_4)[1u];
    return (((((_e352.xyz * (_e347 * _e348)) * _e355) * (1f - _e357)) * _e360) * (0.35f + (0.65f * max(_e363, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e319 = (*uv_2);
    let _e320 = (*pitch);
    let _e325 = (*pitch);
    return ((vec2(1f) + (_e319 * (_e320 - 2f))) / vec2(_e325));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3780_: bool;

    let _e319 = (*ray_1);
    a = abs(_e319);
    let _e322 = a[0u];
    let _e324 = a[1u];
    let _e325 = (_e322 >= _e324);
    phi_3780_ = _e325;
    if _e325 {
        let _e327 = a[0u];
        let _e329 = a[2u];
        phi_3780_ = (_e327 >= _e329);
    }
    let _e332 = phi_3780_;
    if _e332 {
        let _e334 = (*ray_1)[0u];
        return select(1i, 0i, (_e334 >= 0f));
    }
    let _e338 = a[1u];
    let _e340 = a[2u];
    if (_e338 >= _e340) {
        let _e343 = (*ray_1)[1u];
        return select(3i, 2i, (_e343 >= 0f));
    }
    let _e347 = (*ray_1)[2u];
    return select(5i, 4i, (_e347 >= 0f));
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

    let _e327 = (*d_1);
    param_32 = _e327;
    let _e328 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e328;
    let _e329 = face;
    if (_e329 < 2i) {
        let _e331 = face;
        if (_e331 == 0i) {
            let _e334 = (*d_1)[2u];
            local_5 = -(_e334);
        } else {
            let _e337 = (*d_1)[2u];
            local_5 = _e337;
        }
        let _e338 = local_5;
        let _e340 = (*d_1)[1u];
        let _e344 = (*d_1)[0u];
        st = (vec2<f32>(_e338, -(_e340)) / vec2(abs(_e344)));
    } else {
        let _e348 = face;
        if (_e348 < 4i) {
            let _e351 = (*d_1)[0u];
            let _e352 = face;
            if (_e352 == 2i) {
                let _e355 = (*d_1)[2u];
                local_6 = _e355;
            } else {
                let _e357 = (*d_1)[2u];
                local_6 = -(_e357);
            }
            let _e359 = local_6;
            let _e362 = (*d_1)[1u];
            st = (vec2<f32>(_e351, _e359) / vec2(abs(_e362)));
        } else {
            let _e366 = face;
            if (_e366 == 4i) {
                let _e369 = (*d_1)[0u];
                local_7 = _e369;
            } else {
                let _e371 = (*d_1)[0u];
                local_7 = -(_e371);
            }
            let _e373 = local_7;
            let _e375 = (*d_1)[1u];
            let _e379 = (*d_1)[2u];
            st = (vec2<f32>(_e373, -(_e375)) / vec2(abs(_e379)));
        }
    }
    let _e383 = face;
    let _e386 = st;
    param_33 = ((_e386 * 0.5f) + vec2(0.5f));
    let _e390 = (*pitch_1);
    param_34 = _e390;
    let _e391 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e383), 0f) + _e391);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e326 = unnamed_1.localLights[0i][2u];
    c_5 = _e326;
    let _e330 = unnamed_1.localLights[0i][3u];
    s = _e330;
    let _e331 = c_5;
    let _e333 = (*direction)[0u];
    let _e335 = s;
    let _e337 = (*direction)[2u];
    let _e341 = (*direction)[1u];
    let _e342 = s;
    let _e344 = (*direction)[0u];
    let _e346 = c_5;
    let _e348 = (*direction)[2u];
    param_35 = vec3<f32>(((_e331 * _e333) - (_e335 * _e337)), _e341, ((_e342 * _e344) + (_e346 * _e348)));
    let _e352 = (*pitch_2);
    param_36 = _e352;
    let _e353 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e353;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e320 = (*face_1);
    let _e321 = (*layer_2);
    let _e326 = (*grid);
    let _e328 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e320 + vec2<f32>(0f, (6f + (8f * _e321)))) / _e326), 0f);
    return _e328.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e324 = (*roughness_2);
    row = (_e324 * 5f);
    let _e326 = (*face_2);
    let _e327 = row;
    let _e329 = (*layer_3);
    lo_1 = (_e326 + vec2<f32>(0f, (floor(_e327) + (8f * _e329))));
    let _e334 = (*face_2);
    let _e335 = row;
    let _e337 = (*layer_3);
    hi_1 = (_e334 + vec2<f32>(0f, (ceil(_e335) + (8f * _e337))));
    let _e342 = lo_1;
    let _e343 = (*grid_1);
    let _e345 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e342 / _e343), 0f);
    let _e347 = hi_1;
    let _e348 = (*grid_1);
    let _e350 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e347 / _e348), 0f);
    let _e352 = row;
    return mix(_e345.xyz, _e350.xyz, vec3(fract(_e352)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e327 = (*i_1);
    let _e332 = unnamed_1.reflectionData[(4i + (2i * _e327))];
    center = _e332.xyz;
    let _e334 = (*i_1);
    let _e339 = unnamed_1.reflectionData[(5i + (2i * _e334))];
    extents = _e339.xyz;
    let _e341 = center;
    let _e342 = extents;
    let _e344 = (*p_2);
    low = ((_e341 - _e342) - _e344);
    let _e346 = center;
    let _e347 = extents;
    let _e349 = (*p_2);
    high = ((_e346 + _e347) - _e349);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e351 = axis;
        if (_e351 < 3i) {
            let _e353 = axis;
            let _e355 = (*r)[_e353];
            if (abs(_e355) >= 0.000001f) {
                let _e358 = t;
                let _e359 = axis;
                let _e361 = low[_e359];
                let _e362 = axis;
                let _e364 = (*r)[_e362];
                let _e366 = axis;
                let _e368 = high[_e366];
                let _e369 = axis;
                let _e371 = (*r)[_e369];
                t = min(_e358, max((_e361 / _e364), (_e368 / _e371)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e375 = axis;
            axis = (_e375 + 1i);
        }
    }
    let _e377 = t;
    if (_e377 < 100000000000000000000000000000f) {
        let _e379 = (*p_2);
        let _e380 = (*r);
        let _e381 = t;
        let _e385 = center;
        local_8 = ((_e379 + (_e380 * max(_e381, 0f))) - _e385);
    } else {
        let _e387 = (*r);
        local_8 = _e387;
    }
    let _e388 = local_8;
    return _e388;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e324 = (*i_2);
    let _e329 = unnamed_1.reflectionData[(4i + (2i * _e324))];
    shape = _e329;
    let _e330 = (*i_2);
    let _e335 = unnamed_1.reflectionData[(5i + (2i * _e330))];
    size_1 = _e335;
    let _e336 = size_1;
    let _e338 = (*p_3);
    let _e339 = shape;
    inside_2 = (_e336.xyz - abs((_e338 - _e339.xyz)));
    let _e345 = inside_2[0u];
    let _e347 = inside_2[1u];
    let _e349 = inside_2[2u];
    margin = min(_e345, min(_e347, _e349));
    let _e352 = margin;
    if (_e352 <= 0f) {
        return 0f;
    }
    let _e355 = shape[3u];
    if (_e355 > 0f) {
        let _e357 = margin;
        let _e359 = shape[3u];
        local_9 = min((_e357 / _e359), 1f);
    } else {
        local_9 = 1f;
    }
    let _e362 = local_9;
    return _e362;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e320 = (*d_2);
    a_1 = abs(_e320);
    let _e322 = (*d_2);
    let _e325 = a_1[0u];
    let _e327 = a_1[1u];
    let _e330 = a_1[2u];
    p_4 = (_e322.xy / vec2(((_e325 + _e327) + _e330)));
    let _e335 = (*d_2)[2u];
    if (_e335 < 0f) {
        let _e337 = p_4;
        let _e343 = p_4[0u];
        let _e347 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e337.yx)) * vec2<f32>(select(-1f, 1f, (_e343 >= 0f)), select(-1f, 1f, (_e347 >= 0f))));
    }
    let _e352 = p_4;
    return ((_e352 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_2: vec3<i32>;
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
    var light_4: vec3<f32>;
    var total: f32;
    var i_3: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_3: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_37: vec3<f32>;
    var param_38: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_42: i32;
    var param_43: i32;
    var param_44: i32;
    var param_45: i32;
    var param_46: i32;
    var param_47: i32;
    var param_48: i32;
    var param_49: i32;

    let _e365 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e365.xyz);
    let _e369 = count_2[0u];
    if (_e369 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e373 = unnamed_1.bakedLight[2i];
    spacing = _e373.xyz;
    let _e375 = count_2;
    last_1 = vec3<f32>((_e375 - vec3(1i)));
    let _e379 = world_1;
    let _e382 = unnamed_1.bakedLight[1i];
    let _e385 = spacing;
    cell_1 = ((_e379 - _e382.xyz) / _e385);
    let _e387 = cell_1;
    let _e389 = cell_1;
    let _e390 = last_1;
    beyond_1 = max(max(-(_e387), (_e389 - _e390)), vec3<f32>(0f, 0f, 0f));
    let _e395 = beyond_1[0u];
    let _e397 = beyond_1[1u];
    let _e399 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e395, max(_e397, _e399)))), 1f);
    let _e405 = inside_3;
    if (_e405 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e408 = spacing[0u];
    let _e410 = spacing[1u];
    let _e412 = spacing[2u];
    nearest = min(_e408, min(_e410, _e412));
    let _e415 = world_1;
    let _e416 = (*n_5);
    let _e418 = (*v_2);
    let _e422 = nearest;
    from_ = (_e415 + ((((_e416 * 0.6f) + (_e418 * 0.4f)) * 0.25f) * _e422));
    let _e425 = cell_1;
    let _e427 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e425), vec3<f32>(0f, 0f, 0f), _e427));
    let _e430 = cell_1;
    let _e431 = low_1;
    part = clamp((_e430 - vec3<f32>(_e431)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e438 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e438) / 8i);
    let _e441 = (*n_5);
    across_1 = vec4<f32>(1f, _e441.x, _e441.y, _e441.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e446 = i_3;
        if (_e446 < 8i) {
            let _e448 = i_3;
            let _e450 = i_3;
            let _e454 = i_3;
            corner = vec3<i32>((_e448 & 1i), ((_e450 >> u32(1i)) & 1i), (_e454 >> u32(2i)));
            let _e458 = part;
            let _e461 = part;
            let _e462 = corner;
            share = mix((vec3(1f) - _e458), _e461, vec3<f32>(_e462));
            let _e466 = share[0u];
            let _e468 = share[1u];
            let _e471 = share[2u];
            weight = ((_e466 * _e468) * _e471);
            let _e473 = weight;
            if (_e473 < 0.0001f) {
                continue;
            }
            let _e475 = low_1;
            let _e476 = corner;
            let _e478 = count_2;
            at_3 = min((_e475 + _e476), (_e478 - vec3(1i)));
            let _e483 = at_3[2u];
            let _e485 = count_2[1u];
            let _e488 = at_3[1u];
            let _e491 = count_2[0u];
            let _e494 = at_3[0u];
            index_1 = ((((_e483 * _e485) + _e488) * _e491) + _e494);
            let _e496 = index_1;
            let _e497 = columns_1;
            x_2 = ((_e496 - (i32(floor((f32(_e496) / f32(_e497)))) * _e497)) * 8i);
            let _e509 = unnamed_1.bakedLight[1i][3u];
            let _e511 = index_1;
            let _e512 = columns_1;
            y_2 = (i32(_e509) + ((_e511 / _e512) * 9i));
            let _e518 = unnamed_1.bakedLight[1i];
            let _e520 = at_3;
            let _e522 = spacing;
            probe = (_e518.xyz + (vec3<f32>(_e520) * _e522));
            let _e525 = probe;
            let _e526 = world_1;
            param_37 = (_e525 - _e526);
            let _e528 = (*n_5);
            param_38 = _e528;
            let _e529 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e530 = (*n_5);
            facing = ((0.5f * dot(_e529, _e530)) + 0.5f);
            let _e534 = facing;
            let _e535 = facing;
            let _e538 = weight;
            weight = (_e538 * ((_e534 * _e535) + 0.05f));
            let _e540 = from_;
            let _e541 = probe;
            away_1 = (_e540 - _e541);
            let _e543 = away_1;
            range = length(_e543);
            let _e545 = x_2;
            let _e547 = y_2;
            let _e553 = away_1;
            param_39 = _e553;
            let _e554 = (*n_5);
            param_40 = _e554;
            let _e555 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e555;
            let _e556 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e545), f32((_e547 + 1i))) + vec2(1f)) + (_e556 * 6f));
            let _e561 = unnamed_1.bakedLight[0i];
            let _e563 = tile;
            let _e565 = textureDimensions(environmentMapTexture, 0i);
            let _e569 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e561.xy + _e563) / vec2<f32>(vec2<i32>(_e565))), 0f);
            moments = _e569.xy;
            let _e571 = range;
            let _e573 = moments[0u];
            if (_e571 > _e573) {
                let _e576 = moments[1u];
                let _e578 = moments[0u];
                let _e580 = moments[0u];
                variance = abs((_e576 - (_e578 * _e580)));
                let _e584 = range;
                let _e586 = moments[0u];
                past = (_e584 - _e586);
                let _e588 = variance;
                let _e589 = variance;
                let _e590 = past;
                let _e591 = past;
                seen = (_e588 / max((_e589 + (_e590 * _e591)), 0.00000001f));
                let _e596 = seen;
                let _e597 = seen;
                let _e599 = seen;
                let _e602 = weight;
                weight = (_e602 * max(((_e596 * _e597) * _e599), 0.0001f));
            }
            let _e604 = x_2;
            param_42 = (_e604 + 3i);
            let _e606 = y_2;
            param_43 = _e606;
            let _e607 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e607.x < 0.5f) {
                let _e610 = weight;
                weight = (_e610 * 0.001f);
            }
            let _e612 = weight;
            let _e613 = x_2;
            param_44 = _e613;
            let _e614 = y_2;
            param_45 = _e614;
            let _e615 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e616 = across_1;
            let _e618 = x_2;
            param_46 = (_e618 + 1i);
            let _e620 = y_2;
            param_47 = _e620;
            let _e621 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e622 = across_1;
            let _e624 = x_2;
            param_48 = (_e624 + 2i);
            let _e626 = y_2;
            param_49 = _e626;
            let _e627 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e628 = across_1;
            let _e633 = light_4;
            light_4 = (_e633 + (max(vec3<f32>(dot(_e615, _e616), dot(_e621, _e622), dot(_e627, _e628)), vec3<f32>(0f, 0f, 0f)) * _e612));
            let _e635 = weight;
            let _e636 = total;
            total = (_e636 + _e635);
            continue;
        } else {
            break;
        }
        continuing {
            let _e638 = i_3;
            i_3 = (_e638 + 1i);
        }
    }
    let _e640 = light_4;
    let _e641 = total;
    let _e644 = (_e640 / vec3(max(_e641, 0.000000000001f)));
    let _e645 = inside_3;
    return vec4<f32>(_e644.x, _e644.y, _e644.z, _e645);
}

fn lightmapLight_u0028_vf3_u003b(n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_50: i32;
    var param_51: i32;
    var at_4: vec2<f32>;
    var size_2: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;

    let _e331 = lightmapCoord_1[2u];
    chart = i32((_e331 + 0.5f));
    let _e337 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e337);
    let _e339 = chart;
    let _e340 = width;
    let _e351 = unnamed_1.bakedLight[2i][3u];
    let _e353 = chart;
    let _e354 = width;
    param_50 = (_e339 - (i32(floor((f32(_e339) / f32(_e340)))) * _e340));
    param_51 = (i32(_e351) + (_e353 / _e354));
    let _e357 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e357;
    let _e360 = unnamed_1.bakedLight[0i];
    let _e362 = place;
    let _e367 = lightmapCoord_1;
    let _e370 = place;
    at_4 = (((_e360.xy + _e362.xy) + vec2(0.5f)) + (clamp(_e367.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e370.zw - vec2(1f))));
    let _e376 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e376));
    let _e379 = at_4;
    let _e380 = size_2;
    let _e382 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e379 / _e380), 0f);
    light_5 = _e382.xyz;
    let _e384 = at_4;
    let _e388 = unnamed_1.bakedLight[0i][3u];
    let _e391 = size_2;
    let _e393 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e384 + vec2<f32>(0f, _e388)) / _e391), 0f);
    from_1 = _e393.xyz;
    let _e395 = from_1;
    let _e396 = surfaceNormal_1;
    param_52 = _e396;
    let _e397 = (*n_6);
    param_53 = _e397;
    let _e398 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e395, _e398), 0f));
    let _e402 = light_5;
    let _e403 = from_1;
    let _e404 = (*n_6);
    let _e407 = flatLight;
    return (_e402 * clamp(((1f + dot(_e403, _e404)) / _e407), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_7167_: bool;

    phi_7167_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e327 = unnamed_1.bakedLight[0i][2u];
        phi_7167_ = (_e327 < 0.5f);
    }
    let _e330 = phi_7167_;
    if _e330 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e333 = unnamed_1.skyLight[1i];
    let _e334 = _e333.xyz;
    let _e340 = lightmapCoord_1[2u];
    if (_e340 > -0.5f) {
        let _e342 = (*n_7);
        param_54 = _e342;
        let _e343 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e343.x, _e343.y, _e343.z, 1f);
    } else {
        let _e348 = (*n_7);
        param_55 = _e348;
        let _e349 = (*v_3);
        param_56 = _e349;
        let _e350 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e350;
    }
    let _e351 = local_10;
    return (vec4<f32>(_e334.x, _e334.y, _e334.z, 1f) * _e351);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6652_: bool;

    phi_6652_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e321 = unnamed_1.reflectionData[3i][0u];
        phi_6652_ = (_e321 < 0.5f);
    }
    let _e324 = phi_6652_;
    if _e324 {
        return 1f;
    }
    let _e325 = gl_FragCoord_1;
    let _e328 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e325.xy), 0i);
    return _e328.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e319 = (*ndc_1);
    uv_3 = ((_e319.xy * 0.5f) + vec2(0.5f));
    let _e325 = uv_3[1u];
    uv_3[1u] = (1f - _e325);
    let _e328 = uv_3;
    return _e328;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var fade: f32;
    var reach_1: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_11: f32;
    var last_2: f32;
    var found: f32;
    var k: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_3: f32;
    var param_57: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_58: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_59: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_60: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_61: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_6028_: bool;
    var phi_6035_: bool;
    var phi_6043_: bool;
    var phi_6050_: bool;
    var phi_6208_: bool;
    var phi_6229_: bool;

    let _e376 = unnamed_1.reflectionData[0i];
    settings = _e376;
    let _e379 = unnamed_1.reflectionData[1i];
    history = _e379;
    phi_6028_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e384 = unnamed_1.reflectionData[3i][1u];
        phi_6028_ = (_e384 < 0.5f);
    }
    let _e387 = phi_6028_;
    phi_6035_ = _e387;
    if !(_e387) {
        let _e390 = history[2u];
        phi_6035_ = (_e390 < 0.5f);
    }
    let _e393 = phi_6035_;
    phi_6043_ = _e393;
    if !(_e393) {
        let _e395 = (*roughness_3);
        let _e397 = history[0u];
        phi_6043_ = (_e395 >= _e397);
    }
    let _e400 = phi_6043_;
    phi_6050_ = _e400;
    if !(_e400) {
        let _e403 = settings[0u];
        phi_6050_ = (_e403 <= 0f);
    }
    let _e406 = phi_6050_;
    if _e406 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e407 = (*v_4);
    let _e409 = (*n_8);
    r_1 = reflect(-(_e407), _e409);
    let _e412 = history[0u];
    let _e415 = history[0u];
    let _e416 = (*roughness_3);
    let _e419 = r_1;
    let _e420 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e412), _e415, _e416)) * (1f - smoothstep(0.55f, 0.9f, dot(_e419, _e420))));
    let _e425 = fade;
    if (_e425 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e428 = settings[1u];
    reach_1 = _e428;
    let _e430 = settings[3u];
    thickness = _e430;
    let _e432 = settings[2u];
    steps = i32(_e432);
    let _e435 = unnamed.camera;
    let _e437 = world_1;
    eyeDistance = distance(_e435.xyz, _e437);
    let _e439 = world_1;
    let _e440 = (*n_8);
    let _e441 = eyeDistance;
    start = (_e439 + (_e440 * max(0.01f, (0.002f * _e441))));
    let _e448 = unnamed_1.reflectionMatrices[0i];
    let _e449 = start;
    origin = (_e448 * vec4<f32>(_e449.x, _e449.y, _e449.z, 1f));
    let _e457 = unnamed_1.reflectionMatrices[0i];
    let _e458 = r_1;
    along = (_e457 * vec4<f32>(_e458.x, _e458.y, _e458.z, 0f));
    let _e465 = history[1u];
    if (_e465 < 0f) {
        local_11 = 0f;
    } else {
        let _e467 = gl_FragCoord_1;
        let _e470 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e467.xy + vec2((5.588238f * _e470))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e478 = local_11;
    early = _e478;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e479 = k;
        if (_e479 <= 64i) {
            let _e481 = k;
            let _e482 = steps;
            if (_e481 > _e482) {
                break;
            }
            let _e484 = k;
            let _e486 = early;
            let _e488 = steps;
            f_1 = ((f32(_e484) - _e486) / f32(_e488));
            let _e491 = reach_1;
            let _e492 = f_1;
            let _e494 = f_1;
            t_1 = ((_e491 * _e492) * _e494);
            let _e496 = origin;
            let _e497 = along;
            let _e498 = t_1;
            clip = (_e496 + (_e497 * _e498));
            let _e502 = clip[3u];
            if (_e502 <= 0f) {
                break;
            }
            let _e504 = clip;
            let _e507 = clip[3u];
            ndc_2 = (_e504.xyz / vec3(_e507));
            let _e510 = ndc_2;
            let _e514 = any((abs(_e510.xy) > vec2<f32>(1f, 1f)));
            phi_6208_ = _e514;
            if !(_e514) {
                let _e517 = ndc_2[2u];
                phi_6208_ = (_e517 > 1f);
            }
            let _e520 = phi_6208_;
            if _e520 {
                break;
            }
            let _e521 = ndc_2;
            param_57 = _e521;
            let _e522 = historyUV_u0028_vf3_u003b((&param_57));
            let _e523 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e522, 0f);
            d_3 = _e523.x;
            let _e525 = d_3;
            let _e526 = (_e525 < 0.9999998f);
            phi_6229_ = _e526;
            if _e526 {
                let _e527 = d_3;
                let _e529 = ndc_2[2u];
                phi_6229_ = (_e527 < _e529);
            }
            let _e532 = phi_6229_;
            if _e532 {
                let _e535 = unnamed_1.reflectionMatrices[1i];
                let _e536 = ndc_2;
                let _e537 = _e536.xy;
                let _e538 = d_3;
                h_1 = (_e535 * vec4<f32>(_e537.x, _e537.y, _e538, 1f));
                let _e544 = unnamed.camera;
                let _e546 = start;
                let _e547 = r_1;
                let _e548 = t_1;
                let _e553 = unnamed.camera;
                let _e555 = h_1;
                let _e558 = h_1[3u];
                gap_1 = (distance(_e544.xyz, (_e546 + (_e547 * _e548))) - distance(_e553.xyz, (_e555.xyz / vec3(_e558))));
                let _e563 = gap_1;
                let _e564 = thickness;
                let _e565 = t_1;
                let _e566 = last_2;
                if (_e563 < (_e564 + (_e565 - _e566))) {
                    let _e570 = t_1;
                    found = _e570;
                    break;
                }
            }
            let _e571 = t_1;
            last_2 = _e571;
            continue;
        } else {
            break;
        }
        continuing {
            let _e572 = k;
            k = (_e572 + 1i);
        }
    }
    let _e574 = found;
    if (_e574 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e576 = last_2;
    lo_2 = _e576;
    let _e577 = found;
    hi_2 = _e577;
    k_1 = 0i;
    loop {
        let _e578 = k_1;
        if (_e578 < 6i) {
            let _e580 = lo_2;
            let _e581 = hi_2;
            mid = (0.5f * (_e580 + _e581));
            let _e584 = origin;
            let _e585 = along;
            let _e586 = mid;
            clip_1 = (_e584 + (_e585 * _e586));
            let _e589 = clip_1;
            let _e592 = clip_1[3u];
            ndc_3 = (_e589.xyz / vec3(_e592));
            let _e595 = ndc_3;
            param_58 = _e595;
            let _e596 = historyUV_u0028_vf3_u003b((&param_58));
            let _e597 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e596, 0f);
            d_4 = _e597.x;
            let _e599 = d_4;
            let _e601 = ndc_3[2u];
            if (_e599 < _e601) {
                let _e603 = mid;
                hi_2 = _e603;
            } else {
                let _e604 = mid;
                lo_2 = _e604;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e605 = k_1;
            k_1 = (_e605 + 1i);
        }
    }
    let _e607 = origin;
    let _e608 = along;
    let _e609 = hi_2;
    clip_2 = (_e607 + (_e608 * _e609));
    let _e612 = clip_2;
    let _e615 = clip_2[3u];
    ndc_4 = (_e612.xyz / vec3(_e615));
    let _e618 = ndc_4;
    param_59 = _e618;
    let _e619 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e619;
    let _e620 = uv_4;
    let _e621 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e620, 0f);
    d_5 = _e621.x;
    let _e623 = d_5;
    if (_e623 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e627 = unnamed_1.reflectionMatrices[1i];
    let _e628 = ndc_4;
    let _e629 = _e628.xy;
    let _e630 = d_5;
    h_2 = (_e627 * vec4<f32>(_e629.x, _e629.y, _e630, 1f));
    let _e635 = h_2;
    let _e638 = h_2[3u];
    hit_1 = (_e635.xyz / vec3(_e638));
    let _e643 = unnamed_1.reflectionMatrices[2i];
    let _e644 = hit_1;
    before = (_e643 * vec4<f32>(_e644.x, _e644.y, _e644.z, 1f));
    let _e651 = before[3u];
    if (_e651 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e653 = before;
    let _e656 = before[3u];
    previous = (_e653.xyz / vec3(_e656));
    let _e659 = previous;
    if any((abs(_e659.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e664 = previous;
    param_60 = _e664;
    let _e665 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e665;
    let _e666 = back;
    let _e667 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e666, 0f);
    pd = _e667.x;
    let _e669 = pd;
    if (_e669 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e673 = unnamed_1.reflectionMatrices[3i];
    let _e674 = previous;
    let _e675 = _e674.xy;
    let _e676 = pd;
    ph = (_e673 * vec4<f32>(_e675.x, _e675.y, _e676, 1f));
    let _e681 = thickness;
    let _e684 = unnamed.camera;
    let _e686 = hit_1;
    tolerance = max((0.5f * _e681), (0.02f * distance(_e684.xyz, _e686)));
    let _e690 = ph;
    let _e693 = ph[3u];
    let _e696 = hit_1;
    let _e698 = tolerance;
    if (distance((_e690.xyz / vec3(_e693)), _e696) > _e698) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e700 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e700));
    let _e703 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e703));
    let _e708 = back;
    let _e709 = size_3;
    let _e712 = limit_1;
    let _e714 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e708, (vec2(0.5f) / _e709), _e712), 0f);
    c_6 = _e714.xyz;
    let _e716 = (*roughness_3);
    let _e717 = (*roughness_3);
    let _e719 = hi_2;
    let _e722 = unnamed.camera;
    let _e724 = hit_1;
    spread = min((((_e716 * _e717) * _e719) / max(distance(_e722.xyz, _e724), 0.1f)), 0.05f);
    let _e729 = spread;
    let _e731 = size_3[1u];
    if ((_e729 * _e731) >= 1f) {
        let _e734 = spread;
        let _e736 = size_3[1u];
        let _e739 = size_3[0u];
        let _e741 = spread;
        o = vec2<f32>(((_e734 * _e736) / _e739), _e741);
        let _e743 = back;
        let _e744 = o;
        let _e746 = size_3;
        let _e749 = limit_1;
        let _e751 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e743 + _e744), (vec2(0.5f) / _e746), _e749), 0f);
        let _e753 = c_6;
        c_6 = (_e753 + _e751.xyz);
        let _e755 = back;
        let _e756 = o;
        let _e758 = size_3;
        let _e761 = limit_1;
        let _e763 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e755 - _e756), (vec2(0.5f) / _e758), _e761), 0f);
        let _e765 = c_6;
        c_6 = (_e765 + _e763.xyz);
        let _e767 = back;
        let _e769 = o[0u];
        let _e771 = o[1u];
        let _e775 = size_3;
        let _e778 = limit_1;
        let _e780 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e767 + vec2<f32>(_e769, -(_e771))), (vec2(0.5f) / _e775), _e778), 0f);
        let _e782 = c_6;
        c_6 = (_e782 + _e780.xyz);
        let _e784 = back;
        let _e786 = o[0u];
        let _e789 = o[1u];
        let _e792 = size_3;
        let _e795 = limit_1;
        let _e797 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e784 + vec2<f32>(-(_e786), _e789)), (vec2(0.5f) / _e792), _e795), 0f);
        let _e799 = c_6;
        c_6 = (_e799 + _e797.xyz);
        let _e801 = c_6;
        c_6 = (_e801 * 0.2f);
    }
    let _e804 = surfaceMode[1u];
    if (_e804 < 0.5f) {
        let _e806 = c_6;
        param_61 = _e806;
        let _e807 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e807;
    }
    let _e810 = unnamed.sun[3u];
    let _e812 = c_6;
    c_6 = (_e812 / vec3(max(_e810, 0.000001f)));
    let _e815 = uv_4;
    let _e816 = uv_4;
    let _e820 = back;
    let _e821 = back;
    edge_1 = min(min(_e815, (vec2(1f) - _e816)), min(_e820, (vec2(1f) - _e821)));
    let _e826 = fade;
    let _e828 = edge_1[0u];
    let _e830 = edge_1[1u];
    confidence = (_e826 * smoothstep(0f, 0.06f, min(_e828, _e830)));
    let _e834 = hi_2;
    let _e835 = reach_1;
    let _e839 = confidence;
    confidence = (_e839 * (1f - smoothstep(0.75f, 1f, (_e834 / _e835))));
    let _e841 = c_6;
    let _e842 = max(_e841, vec3<f32>(0f, 0f, 0f));
    let _e843 = confidence;
    let _e845 = settings[0u];
    return vec4<f32>(_e842.x, _e842.y, _e842.z, (_e843 * _e845));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: f32;
    var baked: vec4<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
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
    var r_2: vec3<f32>;
    var prefiltered: vec3<f32>;
    var irradianceOverPi: vec3<f32>;
    var rest: f32;
    var probes: i32;
    var i_4: i32;
    var w: f32;
    var param_67: i32;
    var param_68: vec3<f32>;
    var scale: f32;
    var param_69: i32;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: f32;
    var param_74: vec2<f32>;
    var param_75: f32;
    var param_76: f32;
    var param_77: vec2<f32>;
    var param_78: vec3<f32>;
    var param_79: f32;
    var param_80: vec2<f32>;
    var param_81: f32;
    var param_82: vec2<f32>;
    var param_83: vec3<f32>;
    var param_84: f32;
    var param_85: vec2<f32>;
    var param_86: f32;
    var param_87: f32;
    var param_88: vec2<f32>;
    var param_89: vec3<f32>;
    var param_90: f32;
    var param_91: vec2<f32>;
    var param_92: f32;
    var param_93: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_94: vec2<f32>;
    var param_95: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e387 = unnamed_1.localLights[0i][1u];
    intensity = _e387;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e388 = (*n_9);
    param_62 = _e388;
    let _e389 = (*v_5);
    param_63 = _e389;
    let _e390 = (*roughness_4);
    param_64 = _e390;
    let _e391 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e391;
    let _e392 = screenOcclusion_u0028_();
    let _e393 = (*ao_1);
    (*ao_1) = (_e393 * _e392);
    let _e395 = (*n_9);
    param_65 = _e395;
    let _e396 = (*v_5);
    param_66 = _e396;
    let _e397 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e397;
    let _e398 = intensity;
    if (_e398 < 0f) {
        let _e400 = baked;
        let _e403 = baked[3u];
        let _e406 = (*base_2);
        let _e408 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e400.xyz, vec3(_e403)) * _e406) * (1f - _e408));
        let _e412 = traced[3u];
        if (_e412 > 0f) {
            let _e414 = (*n_9);
            let _e415 = (*v_5);
            nv = clamp(dot(_e414, _e415), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e418 = (*roughness_4);
            let _e419 = c0_;
            let _e421 = c1_;
            q_1 = ((_e419 * _e418) + _e421);
            let _e424 = q_1[0u];
            let _e426 = q_1[0u];
            let _e428 = nv;
            let _e433 = q_1[0u];
            let _e436 = q_1[1u];
            a004_ = ((min((_e424 * _e426), exp2((-9.28f * _e428))) * _e433) + _e436);
            let _e438 = a004_;
            let _e440 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e438) + _e440.zw);
            let _e443 = traced;
            let _e446 = traced[3u];
            let _e448 = (*base_2);
            let _e449 = (*metallic_1);
            let _e453 = ab[0u];
            let _e456 = ab[1u];
            let _e460 = (*ao_1);
            (*reflection_1) = (((_e443.xyz * _e446) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e448, vec3(_e449)) * _e453) + vec3(_e456))) * _e460);
        }
        let _e462 = ambient;
        let _e463 = (*ao_1);
        let _e465 = (*reflection_1);
        return ((_e462 * _e463) + _e465);
    }
    let _e470 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e470, 1f);
    let _e472 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e472));
    let _e475 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e475).x) / 6f);
    let _e483 = unnamed_1.bakedLight[3i][3u];
    if (_e483 > 0f) {
        let _e488 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e488;
        let _e489 = textureDimensions(environmentMapTexture, 0i);
        let _e492 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e489)) / vec2(_e492));
    }
    let _e495 = (*v_5);
    let _e497 = (*n_9);
    r_2 = reflect(-(_e495), _e497);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e502 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e502);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e504 = i_4;
        if (_e504 < 4i) {
            let _e506 = i_4;
            let _e507 = probes;
            let _e509 = rest;
            if ((_e506 >= _e507) || (_e509 <= 0f)) {
                break;
            }
            let _e512 = i_4;
            param_67 = _e512;
            let _e513 = world_1;
            param_68 = _e513;
            let _e514 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e515 = rest;
            w = min(_e514, _e515);
            let _e517 = w;
            if (_e517 <= 0f) {
                continue;
            }
            let _e519 = w;
            let _e520 = i_4;
            let _e526 = unnamed_1.reflectionData[(5i + (2i * _e520))][3u];
            scale = (_e519 * _e526);
            let _e528 = scale;
            let _e529 = i_4;
            param_69 = _e529;
            let _e530 = world_1;
            param_70 = _e530;
            let _e531 = r_2;
            param_71 = _e531;
            let _e532 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e532;
            let _e533 = pitch_3;
            param_73 = _e533;
            let _e534 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e535 = i_4;
            param_74 = _e534;
            param_75 = f32((_e535 + 1i));
            let _e538 = (*roughness_4);
            param_76 = _e538;
            let _e539 = grid_2;
            param_77 = _e539;
            let _e540 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e542 = prefiltered;
            prefiltered = (_e542 + (_e540 * _e528));
            let _e544 = scale;
            let _e545 = (*n_9);
            param_78 = _e545;
            let _e546 = pitch_3;
            param_79 = _e546;
            let _e547 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e548 = i_4;
            param_80 = _e547;
            param_81 = f32((_e548 + 1i));
            let _e551 = grid_2;
            param_82 = _e551;
            let _e552 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e554 = irradianceOverPi;
            irradianceOverPi = (_e554 + (_e552 * _e544));
            let _e556 = w;
            let _e557 = rest;
            rest = (_e557 - _e556);
            continue;
        } else {
            break;
        }
        continuing {
            let _e559 = i_4;
            i_4 = (_e559 + 1i);
        }
    }
    let _e561 = rest;
    if (_e561 > 0f) {
        let _e563 = rest;
        let _e564 = intensity;
        let _e566 = r_2;
        param_83 = _e566;
        let _e567 = pitch_3;
        param_84 = _e567;
        let _e568 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e568;
        param_86 = 0f;
        let _e569 = (*roughness_4);
        param_87 = _e569;
        let _e570 = grid_2;
        param_88 = _e570;
        let _e571 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e573 = prefiltered;
        prefiltered = (_e573 + (_e571 * (_e563 * _e564)));
        let _e575 = rest;
        let _e576 = intensity;
        let _e578 = (*n_9);
        param_89 = _e578;
        let _e579 = pitch_3;
        param_90 = _e579;
        let _e580 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e580;
        param_92 = 0f;
        let _e581 = grid_2;
        param_93 = _e581;
        let _e582 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e584 = irradianceOverPi;
        irradianceOverPi = (_e584 + (_e582 * (_e575 * _e576)));
    }
    let _e587 = baked[3u];
    if (_e587 > 0f) {
        let _e589 = baked;
        let _e592 = irradianceOverPi;
        dark = min(1f, (dot(_e589.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e592, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e597 = dark;
        let _e599 = baked[3u];
        let _e601 = prefiltered;
        prefiltered = (_e601 * mix(1f, _e597, _e599));
        let _e603 = irradianceOverPi;
        let _e604 = baked;
        let _e607 = baked[3u];
        irradianceOverPi = mix(_e603, _e604.xyz, vec3(_e607));
    }
    let _e610 = prefiltered;
    let _e611 = traced;
    let _e614 = traced[3u];
    prefiltered = mix(_e610, _e611.xyz, vec3(_e614));
    let _e617 = (*n_9);
    let _e618 = (*v_5);
    let _e621 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e617, _e618), 0f, 1f), _e621);
    let _e623 = pitch_3;
    param_95 = _e623;
    let _e624 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e624;
    let _e625 = lut;
    let _e627 = grid_2;
    let _e629 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e625 + vec2<f32>(0f, 7f)) / _e627), 0f);
    ab_1 = _e629.xy;
    let _e631 = (*base_2);
    let _e632 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e631, vec3(_e632));
    let _e635 = f0_;
    let _e637 = ab_1[0u];
    let _e640 = ab_1[1u];
    f_2 = ((_e635 * _e637) + vec3(_e640));
    let _e643 = (*ao_1);
    let _e644 = prefiltered;
    let _e646 = f_2;
    (*reflection_1) = ((_e644 * _e643) * _e646);
    let _e648 = (*reflection_1);
    let _e649 = (*ao_1);
    let _e650 = irradianceOverPi;
    let _e652 = (*base_2);
    let _e654 = (*metallic_1);
    let _e657 = f_2;
    return (_e648 + ((((_e650 * _e649) * _e652) * (1f - _e654)) * (vec3(1f) - _e657)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e324 = (*areaShare);
    (*areaShare) = clamp(_e324, 0.000001f, 0.9999f);
    let _e326 = (*upright);
    let _e327 = (*upright);
    let _e329 = (*areaShare);
    if ((_e326 * _e327) > _e329) {
        let _e331 = (*upright);
        return max(_e331, 0f);
    }
    let _e333 = (*upright);
    let _e334 = (*upright);
    areaSlope = sqrt(max((1f - (_e333 * _e334)), 0.000001f));
    let _e339 = (*areaShare);
    areaCot = sqrt(((1f / _e339) - 1f));
    let _e343 = areaCot;
    let _e345 = (*upright);
    let _e347 = areaSlope;
    areaCut = clamp(((-(_e343) * _e345) / _e347), -1f, 1f);
    let _e350 = areaSlope;
    let _e351 = areaCut;
    let _e352 = areaCut;
    areaChord = (_e350 * sqrt((1f - (_e351 * _e352))));
    let _e357 = (*upright);
    let _e358 = areaCut;
    let _e361 = areaCot;
    let _e362 = areaChord;
    let _e365 = (*areaShare);
    let _e367 = areaChord;
    let _e368 = areaCot;
    areaSum = ((((_e357 * acos(_e358)) - (_e361 * _e362)) * _e365) + atan2(_e367, _e368));
    let _e371 = areaSum;
    let _e372 = (*areaShare);
    return max(0f, (_e371 / (3.1415927f * _e372)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_12: f32;

    let _e322 = (*a_2);
    let _e323 = (*b);
    areaPerp = cross(_e322, _e323);
    let _e325 = areaPerp;
    areaSine = length(_e325);
    let _e327 = areaPerp;
    let _e328 = areaSine;
    if (_e328 > 0.0001f) {
        let _e330 = areaSine;
        let _e331 = (*a_2);
        let _e332 = (*b);
        let _e335 = areaSine;
        local_12 = (atan2(_e330, dot(_e331, _e332)) / _e335);
    } else {
        local_12 = 1f;
    }
    let _e337 = local_12;
    return (_e327 * _e337);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_1: vec3<f32>;
    var c_7: vec3<f32>;
    var d_6: vec3<f32>;
    var total_1: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var local_13: vec3<f32>;

    let _e334 = (*areaCenter);
    let _e335 = (*areaSide);
    let _e337 = (*areaRise);
    a_3 = normalize(((_e334 - _e335) - _e337));
    let _e340 = (*areaCenter);
    let _e341 = (*areaSide);
    let _e343 = (*areaRise);
    b_1 = normalize(((_e340 + _e341) - _e343));
    let _e346 = (*areaCenter);
    let _e347 = (*areaSide);
    let _e349 = (*areaRise);
    c_7 = normalize(((_e346 + _e347) + _e349));
    let _e352 = (*areaCenter);
    let _e353 = (*areaSide);
    let _e355 = (*areaRise);
    d_6 = normalize(((_e352 - _e353) + _e355));
    let _e358 = a_3;
    param_96 = _e358;
    let _e359 = b_1;
    param_97 = _e359;
    let _e360 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    let _e361 = b_1;
    param_98 = _e361;
    let _e362 = c_7;
    param_99 = _e362;
    let _e363 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    let _e365 = c_7;
    param_100 = _e365;
    let _e366 = d_6;
    param_101 = _e366;
    let _e367 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    let _e369 = d_6;
    param_102 = _e369;
    let _e370 = a_3;
    param_103 = _e370;
    let _e371 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    total_1 = ((((_e360 + _e363) + _e367) + _e371) * 0.5f);
    let _e374 = total_1;
    let _e375 = (*areaCenter);
    if (dot(_e374, _e375) < 0f) {
        let _e378 = total_1;
        local_13 = -(_e378);
    } else {
        let _e380 = total_1;
        local_13 = _e380;
    }
    let _e381 = local_13;
    return _e381;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_2: f32;
    var local_14: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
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
    var local_15: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_16: f32;
    var param_111: f32;
    var param_112: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e370 = (*v_6);
    let _e372 = (*n_10);
    areaMirror = reflect(-(_e370), _e372);
    let _e374 = areaMirror;
    let _e375 = (*areaFacing);
    slant_1 = dot(_e374, _e375);
    let _e377 = (*areaCenter_1);
    let _e378 = (*areaFacing);
    areaAhead = dot(_e377, _e378);
    let _e380 = slant_1;
    if (_e380 < -0.0001f) {
        let _e382 = areaAhead;
        let _e383 = slant_1;
        local_14 = (_e382 / _e383);
    } else {
        let _e385 = (*areaCenter_1);
        local_14 = (10000f * length(_e385));
    }
    let _e388 = local_14;
    reach_2 = _e388;
    let _e389 = areaMirror;
    let _e390 = reach_2;
    let _e392 = (*areaCenter_1);
    areaPoint = ((_e389 * _e390) - _e392);
    let _e394 = (*areaCenter_1);
    let _e395 = (*areaSide_1);
    let _e396 = areaPoint;
    let _e397 = (*areaSide_1);
    let _e399 = (*areaSide_1);
    let _e400 = (*areaSide_1);
    let _e406 = (*areaRise_1);
    let _e407 = areaPoint;
    let _e408 = (*areaRise_1);
    let _e410 = (*areaRise_1);
    let _e411 = (*areaRise_1);
    nearest_1 = ((_e394 + (_e395 * clamp((dot(_e396, _e397) / dot(_e399, _e400)), -1f, 1f))) + (_e406 * clamp((dot(_e407, _e408) / dot(_e410, _e411)), -1f, 1f)));
    let _e417 = nearest_1;
    l = normalize(_e417);
    let _e419 = (*v_6);
    let _e420 = l;
    param_104 = (_e419 + _e420);
    let _e422 = (*n_10);
    param_105 = _e422;
    let _e423 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    h_3 = _e423;
    let _e424 = (*n_10);
    let _e425 = l;
    nl = clamp(dot(_e424, _e425), 0f, 1f);
    let _e428 = (*n_10);
    let _e429 = (*v_6);
    nv_1 = clamp(dot(_e428, _e429), 0f, 1f);
    let _e432 = (*n_10);
    let _e433 = h_3;
    nh = clamp(dot(_e432, _e433), 0f, 1f);
    let _e436 = (*v_6);
    let _e437 = h_3;
    vh = clamp(dot(_e436, _e437), 0f, 1f);
    let _e440 = (*roughness_5);
    let _e441 = (*roughness_5);
    let _e443 = (*roughness_5);
    let _e445 = (*roughness_5);
    a2_ = (((_e440 * _e441) * _e443) * _e445);
    let _e447 = nh;
    let _e448 = nh;
    let _e451 = a2_;
    let _e452 = nh;
    let _e454 = nh;
    f_3 = ((1f - (_e447 * _e448)) + ((_e451 * _e452) * _e454));
    let _e457 = nl;
    let _e458 = nv_1;
    let _e459 = nv_1;
    let _e461 = a2_;
    let _e464 = a2_;
    let _e468 = nv_1;
    let _e469 = nl;
    let _e470 = nl;
    let _e472 = a2_;
    let _e475 = a2_;
    smith = ((_e457 * sqrt((((_e458 * _e459) * (1f - _e461)) + _e464))) + (_e468 * sqrt((((_e469 * _e470) * (1f - _e472)) + _e475))));
    let _e480 = smith;
    if (_e480 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e482 = a2_;
    let _e483 = f_3;
    let _e485 = f_3;
    let _e488 = smith;
    let _e491 = nl;
    areaLobe = (((_e482 / ((3.1415927f * _e483) * _e485)) * (0.5f / _e488)) * _e491);
    let _e493 = areaLobe;
    let _e494 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e493 * _e494), 50f))));
    let _e500 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e500);
    let _e502 = areaRough;
    if (_e502 < 1f) {
        let _e504 = (*v_6);
        let _e505 = (*n_10);
        let _e508 = (*n_10)[0u];
        if (abs(_e508) < 0.9f) {
            let _e511 = (*n_10);
            local_15 = normalize(cross(_e511, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e514 = (*n_10);
            local_15 = normalize(cross(_e514, vec3<f32>(0f, 1f, 0f)));
        }
        param_106 = cross(_e504, _e505);
        let _e517 = local_15;
        param_107 = _e517;
        let _e518 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
        areaAcross = _e518;
        let _e519 = (*roughness_5);
        let _e521 = (*roughness_5);
        areaWide = ((2f * _e519) * _e521);
        let _e523 = areaWide;
        let _e524 = nv_1;
        areaNarrow = (_e523 * max(_e524, 0.05f));
        let _e527 = areaAcross;
        let _e528 = areaWide;
        let _e530 = (_e527 / vec3(_e528));
        let _e531 = areaAcross;
        let _e532 = areaMirror;
        let _e534 = areaNarrow;
        let _e536 = (cross(_e531, _e532) / vec3(_e534));
        let _e537 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e530.x, _e530.y, _e530.z), vec3<f32>(_e536.x, _e536.y, _e536.z), vec3<f32>(_e537.x, _e537.y, _e537.z)));
        let _e552 = areaSqueeze;
        let _e553 = (*areaCenter_1);
        let _e555 = areaSqueeze;
        let _e556 = (*areaSide_1);
        let _e558 = areaSqueeze;
        let _e559 = (*areaRise_1);
        param_108 = (_e552 * _e553);
        param_109 = (_e555 * _e556);
        param_110 = (_e558 * _e559);
        let _e561 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_108), (&param_109), (&param_110));
        areaGathered = _e561;
        let _e562 = areaGathered;
        areaShare_1 = length(_e562);
        let _e564 = areaSqueeze;
        let _e565 = l;
        areaToward = (_e564 * _e565);
        let _e567 = areaToward;
        let _e568 = areaToward;
        areaSpread = dot(_e567, _e568);
        let _e571 = areaToward[2u];
        let _e573 = areaWide;
        let _e575 = areaNarrow;
        let _e577 = areaSpread;
        let _e579 = areaSpread;
        areaDensity = (max(_e571, 0f) / ((((3.1415927f * _e573) * _e575) * _e577) * _e579));
        let _e582 = areaShare_1;
        if (_e582 > 0.000000001f) {
            let _e584 = areaShare_1;
            let _e587 = areaGathered[2u];
            let _e588 = areaShare_1;
            let _e590 = areaShare_1;
            param_111 = (_e587 / _e588);
            param_112 = (_e590 / 3.1415927f);
            let _e592 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
            let _e594 = areaLobe;
            let _e595 = areaDensity;
            local_16 = (((_e584 / 3.1415927f) * _e592) * min((_e594 / max(_e595, 0.000000001f)), 1.5f));
        } else {
            local_16 = 0f;
        }
        let _e600 = local_16;
        areaInLobe = _e600;
        let _e601 = areaInLobe;
        let _e602 = areaFilled;
        let _e603 = areaRough;
        areaFilled = mix(_e601, _e602, _e603);
    }
    let _e605 = vh;
    schlick = pow((1f - _e605), 5f);
    let _e608 = schlick;
    let _e612 = (*base_3);
    let _e613 = schlick;
    let _e616 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e608))), mix(_e612, vec3<f32>(1f, 1f, 1f), vec3(_e613)), vec3(_e616));
    let _e619 = areaFresnel;
    let _e620 = (*highlight);
    let _e621 = areaFilled;
    let _e624 = (*solidAngle);
    return (_e619 * (((_e620 * _e621) * 3.1415927f) / max(_e624, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_5: ptr<function, f32>) -> f32 {
    var k_2: i32;
    var before_1: f32;
    var local_17: f32;
    var local_18: f32;
    var smokeAfter: f32;
    var local_19: f32;

    let _e326 = (*at_5);
    (*at_5) = clamp(_e326, 0f, 8f);
    let _e328 = (*at_5);
    k_2 = min(i32(_e328), 7i);
    let _e331 = k_2;
    if (_e331 == 0i) {
        local_17 = 0f;
    } else {
        let _e333 = k_2;
        if (_e333 <= 4i) {
            let _e335 = k_2;
            let _e338 = (*smokeNear)[(_e335 - 1i)];
            local_18 = _e338;
        } else {
            let _e339 = k_2;
            let _e342 = (*smokeFar)[(_e339 - 5i)];
            local_18 = _e342;
        }
        let _e343 = local_18;
        local_17 = _e343;
    }
    let _e344 = local_17;
    before_1 = _e344;
    let _e345 = k_2;
    if (_e345 < 4i) {
        let _e347 = k_2;
        let _e349 = (*smokeNear)[_e347];
        local_19 = _e349;
    } else {
        let _e350 = k_2;
        let _e353 = (*smokeFar)[(_e350 - 4i)];
        local_19 = _e353;
    }
    let _e354 = local_19;
    smokeAfter = _e354;
    let _e355 = before_1;
    let _e356 = smokeAfter;
    let _e357 = (*at_5);
    let _e358 = k_2;
    return exp(-(mix(_e355, _e356, (_e357 - f32(_e358)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e318 = (*index_2);
    let _e320 = (*index_2);
    let _e324 = textureLoad(localLightDataTexture, vec2<i32>((_e318 & 255i), (_e320 >> u32(8i))), 0i);
    return _e324;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_5: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_2: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_6: f32;
    var param_113: i32;
    var param_114: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_20: vec2<f32>;
    var uv_5: vec2<f32>;
    var first_1: vec2<f32>;
    var f_4: vec2<f32>;
    var origin_1: vec2<i32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n_11: i32;
    var smokeStep: vec2<i32>;
    var texel_1: vec2<i32>;
    var share_1: f32;
    var local_21: f32;
    var local_22: f32;
    var param_115: vec4<f32>;
    var param_116: vec4<f32>;
    var param_117: f32;
    var phi_2782_: bool;
    var phi_2801_: bool;

    let _e345 = unnamed_1.localLights[1i][3u];
    let _e347 = (*i_5);
    let _e351 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e345) + (3i * (_e347 - i32(_e351))));
    let _e356 = (*ray_2);
    let _e358 = smokeMore;
    param_113 = (_e358 + 1i);
    let _e360 = lightTexel_u0028_i1_u003b((&param_113));
    let _e363 = smokeMore;
    param_114 = (_e363 + 2i);
    let _e365 = lightTexel_u0028_i1_u003b((&param_114));
    at_6 = ((length(_e356) - _e360.w) * _e365.w);
    let _e368 = at_6;
    if (_e368 <= 0f) {
        return 1f;
    }
    let _e370 = (*ray_2);
    let _e372 = (*ray_2)[0u];
    let _e375 = (*ray_2)[1u];
    let _e379 = (*ray_2)[2u];
    o_1 = (_e370 / vec3(max(((abs(_e372) + abs(_e375)) + abs(_e379)), 0.000000001f)));
    let _e386 = o_1[2u];
    if (_e386 >= 0f) {
        let _e388 = o_1;
        local_20 = _e388.xy;
    } else {
        let _e390 = o_1;
        let _e396 = o_1[0u];
        let _e400 = o_1[1u];
        local_20 = ((vec2(1f) - abs(_e390.yx)) * vec2<f32>(select(-1f, 1f, (_e396 >= 0f)), select(-1f, 1f, (_e400 >= 0f))));
    }
    let _e405 = local_20;
    q_2 = _e405;
    let _e406 = q_2;
    uv_5 = ((((_e406 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e413 = uv_5;
    first_1 = floor(_e413);
    let _e415 = uv_5;
    let _e416 = first_1;
    f_4 = (_e415 - _e416);
    let _e421 = unnamed_1.smokeMap[3i][0u];
    let _e423 = (*smokeSlot);
    let _e436 = unnamed_1.smokeMap[3i][1u];
    let _e438 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e421) + (128i * (_e423 - (i32(floor((f32(_e423) / f32(2i)))) * 2i)))), (i32(_e436) + (64i * (_e438 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e443 = n_11;
        if (_e443 < 4i) {
            let _e445 = n_11;
            let _e447 = n_11;
            smokeStep = vec2<i32>((_e445 & 1i), (_e447 >> u32(1i)));
            let _e451 = first_1;
            let _e453 = smokeStep;
            texel_1 = (vec2<i32>(_e451) + _e453);
            let _e456 = smokeStep[0u];
            if (_e456 == 1i) {
                let _e459 = f_4[0u];
                local_21 = _e459;
            } else {
                let _e461 = f_4[0u];
                local_21 = (1f - _e461);
            }
            let _e463 = local_21;
            let _e465 = smokeStep[1u];
            if (_e465 == 1i) {
                let _e468 = f_4[1u];
                local_22 = _e468;
            } else {
                let _e470 = f_4[1u];
                local_22 = (1f - _e470);
            }
            let _e472 = local_22;
            share_1 = (_e463 * _e472);
            let _e475 = texel_1[0u];
            let _e476 = (_e475 < 0i);
            phi_2782_ = _e476;
            if !(_e476) {
                let _e479 = texel_1[0u];
                phi_2782_ = (_e479 > 63i);
            }
            let _e482 = phi_2782_;
            if _e482 {
                let _e484 = texel_1[0u];
                let _e487 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e484, 0i, 63i), (63i - _e487));
            }
            let _e491 = texel_1[1u];
            let _e492 = (_e491 < 0i);
            phi_2801_ = _e492;
            if !(_e492) {
                let _e495 = texel_1[1u];
                phi_2801_ = (_e495 > 63i);
            }
            let _e498 = phi_2801_;
            if _e498 {
                let _e500 = texel_1[0u];
                let _e503 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e500), clamp(_e503, 0i, 63i));
            }
            let _e506 = origin_1;
            let _e507 = texel_1;
            texel_1 = (_e506 + (clamp(_e507, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e511 = share_1;
            let _e512 = texel_1;
            let _e513 = textureLoad(localLightDataTexture, _e512, 0i);
            let _e515 = smokeNear_1;
            smokeNear_1 = (_e515 + (_e513 * _e511));
            let _e517 = share_1;
            let _e518 = texel_1;
            let _e520 = textureLoad(localLightDataTexture, (_e518 + vec2<i32>(1i, 0i)), 0i);
            let _e522 = smokeFar_1;
            smokeFar_1 = (_e522 + (_e520 * _e517));
            continue;
        } else {
            break;
        }
        continuing {
            let _e524 = n_11;
            n_11 = (_e524 + 1i);
        }
    }
    let _e526 = smokeNear_1;
    param_115 = _e526;
    let _e527 = smokeFar_1;
    param_116 = _e527;
    let _e528 = at_6;
    param_117 = _e528;
    let _e529 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_115), (&param_116), (&param_117));
    return _e529;
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_23: f32;

    let _e319 = (*gap_2);
    if (_e319 <= 0f) {
        local_23 = 1f;
    } else {
        let _e321 = (*gap_2);
        let _e323 = lightDepth;
        local_23 = exp((-(_e321) / max(_e323, 0.000001f)));
    }
    let _e327 = local_23;
    return _e327;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e317 = lightDepth;
    return (_e317 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_7: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;
    var param_121: i32;

    let _e326 = unnamed_1.localLights[0i][0u];
    let _e329 = (*tile_1);
    at_7 = ((4i * i32(_e326)) + (4i * _e329));
    let _e332 = at_7;
    param_118 = _e332;
    let _e333 = lightTexel_u0028_i1_u003b((&param_118));
    let _e334 = at_7;
    param_119 = (_e334 + 1i);
    let _e336 = lightTexel_u0028_i1_u003b((&param_119));
    let _e337 = at_7;
    param_120 = (_e337 + 2i);
    let _e339 = lightTexel_u0028_i1_u003b((&param_120));
    let _e340 = at_7;
    param_121 = (_e340 + 3i);
    let _e342 = lightTexel_u0028_i1_u003b((&param_121));
    return mat4x4<f32>(vec4<f32>(_e333.x, _e333.y, _e333.z, _e333.w), vec4<f32>(_e336.x, _e336.y, _e336.z, _e336.w), vec4<f32>(_e339.x, _e339.y, _e339.z, _e339.w), vec4<f32>(_e342.x, _e342.y, _e342.z, _e342.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_24: i32;
    var param_124: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_125: i32;
    var p_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_5: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_126: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_1: f32;
    var gap_3: vec4<f32>;
    var a_4: f32;
    var param_127: f32;
    var b_2: f32;
    var param_128: f32;
    var c_8: f32;
    var param_129: f32;
    var d_7: f32;
    var param_130: f32;
    var phi_3986_: bool;
    var phi_3997_: bool;

    let _e366 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e366));
    let _e370 = size_4[0u];
    tile_2 = vec2((_e370 / 6f));
    let _e373 = (*setting);
    slot = (i32(_e373) - 1i);
    let _e377 = size_4[1u];
    let _e379 = tile_2[1u];
    rows = i32(((_e377 / _e379) + 0.5f));
    let _e383 = (*distanceToLight);
    let _e386 = tile_2[0u];
    footprint = ((2f * _e383) / _e386);
    let _e388 = (*shadowSpread);
    let _e389 = footprint;
    footprint = (_e389 * _e388);
    let _e391 = surfaceNormal_1;
    param_122 = _e391;
    param_123 = vec3<f32>(0f, 1f, 0f);
    let _e392 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_122), (&param_123));
    normal = _e392;
    let _e393 = normal;
    let _e394 = (*l_1);
    nl_1 = dot(_e393, _e394);
    let _e396 = nl_1;
    if (_e396 < 0f) {
        let _e398 = normal;
        normal = -(_e398);
    }
    let _e400 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e400 > 1f));
    let _e403 = world_1;
    let _e404 = shadowOffset;
    let _e406 = footprint;
    let _e407 = normal;
    let _e408 = nl_1;
    let _e409 = nl_1;
    let _e415 = towardLight;
    let _e416 = (*l_1);
    receiver = ((_e403 + _e404) + (((_e407 * sqrt(max(0f, (1f - (_e408 * _e409))))) + (_e416 * _e415)) * _e406));
    let _e421 = (*spot);
    if _e421 {
        local_24 = 0i;
    } else {
        let _e422 = receiver;
        let _e423 = (*position);
        param_124 = (_e422 - _e423);
        let _e425 = pointFace_u0028_vf3_u003b((&param_124));
        local_24 = _e425;
    }
    let _e426 = local_24;
    face_3 = _e426;
    let _e427 = slot;
    let _e428 = rows;
    let _e430 = face_3;
    let _e432 = slot;
    let _e433 = rows;
    cell_2 = vec2<i32>(((_e427 / _e428) + _e430), (_e432 - (i32(floor((f32(_e432) / f32(_e433)))) * _e433)));
    let _e443 = cell_2[1u];
    let _e446 = cell_2[0u];
    param_125 = ((6i * _e443) + _e446);
    let _e448 = localShadowMatrix_u0028_i1_u003b((&param_125));
    let _e449 = receiver;
    clip_3 = (_e448 * vec4<f32>(_e449.x, _e449.y, _e449.z, 1f));
    let _e456 = clip_3[3u];
    if (_e456 <= 0f) {
        return 1f;
    }
    let _e458 = clip_3;
    let _e461 = clip_3[3u];
    p_5 = (_e458.xyz / vec3(_e461));
    let _e465 = p_5[2u];
    let _e466 = (_e465 < 0f);
    phi_3986_ = _e466;
    if !(_e466) {
        let _e469 = p_5[2u];
        phi_3986_ = (_e469 > 1f);
    }
    let _e472 = phi_3986_;
    phi_3997_ = _e472;
    if !(_e472) {
        let _e474 = p_5;
        phi_3997_ = any((abs(_e474.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e480 = phi_3997_;
    if _e480 {
        return 1f;
    }
    let _e481 = p_5;
    uv_6 = ((_e481.xy * 0.5f) + vec2(0.5f));
    let _e487 = uv_6[1u];
    uv_6[1u] = (1f - _e487);
    let _e490 = uv_6;
    let _e491 = tile_2;
    texel_2 = ((_e490 * _e491) - vec2(0.5f));
    let _e495 = texel_2;
    first_2 = (floor(_e495) + vec2(0.5f));
    let _e499 = tile_2;
    let _e500 = cell_2;
    origin_2 = (_e499 * vec2<f32>(_e500));
    let _e503 = origin_2;
    let _e504 = first_2;
    let _e505 = tile_2;
    let _e510 = size_4;
    lo_3 = ((_e503 + clamp(_e504, vec2<f32>(0.5f, 0.5f), (_e505 - vec2(0.5f)))) / _e510);
    let _e512 = origin_2;
    let _e513 = first_2;
    let _e516 = tile_2;
    let _e521 = size_4;
    hi_3 = ((_e512 + clamp((_e513 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e516 - vec2(0.5f)))) / _e521);
    let _e523 = texel_2;
    f_5 = fract(_e523);
    let _e526 = p_5[2u];
    z = (_e526 - 0.0000005f);
    let _e528 = lo_3;
    let _e529 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e528, 0f);
    let _e532 = hi_3[0u];
    let _e534 = lo_3[1u];
    let _e536 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e532, _e534), 0f);
    let _e539 = lo_3[0u];
    let _e541 = hi_3[1u];
    let _e543 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e539, _e541), 0f);
    let _e545 = hi_3;
    let _e546 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e545, 0f);
    storedDepth = vec4<f32>(_e529.x, _e536.x, _e543.x, _e546.x);
    let _e549 = entersSurface_u0028_();
    lightEnters = _e549;
    let _e550 = lightEnters;
    if _e550 {
        let _e552 = cell_2[1u];
        let _e555 = cell_2[0u];
        param_126 = ((6i * _e552) + _e555);
        let _e557 = localShadowMatrix_u0028_i1_u003b((&param_126));
        m = _e557;
        let _e560 = m[0][2u];
        let _e563 = m[1][2u];
        let _e566 = m[2][2u];
        alongZ = vec3<f32>(_e560, _e563, _e566);
        let _e570 = m[0][3u];
        let _e573 = m[1][3u];
        let _e576 = m[2][3u];
        alongW = vec3<f32>(_e570, _e573, _e576);
        let _e578 = alongZ;
        let _e579 = alongW;
        let _e581 = alongW;
        let _e582 = alongW;
        slope = (dot(_e578, _e579) / dot(_e581, _e582));
        let _e587 = m[3][2u];
        let _e588 = slope;
        let _e591 = m[3][3u];
        start_1 = (_e587 - (_e588 * _e591));
        let _e595 = clip_3[3u];
        let _e596 = start_1;
        let _e597 = storedDepth;
        let _e598 = slope;
        gap_3 = (vec4(_e595) - (vec4(_e596) / min((_e597 - vec4(_e598)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e607 = gap_3[0u];
        param_127 = _e607;
        let _e608 = pastOccluder_u0028_f1_u003b((&param_127));
        a_4 = _e608;
        let _e610 = gap_3[1u];
        param_128 = _e610;
        let _e611 = pastOccluder_u0028_f1_u003b((&param_128));
        b_2 = _e611;
        let _e613 = gap_3[2u];
        param_129 = _e613;
        let _e614 = pastOccluder_u0028_f1_u003b((&param_129));
        c_8 = _e614;
        let _e616 = gap_3[3u];
        param_130 = _e616;
        let _e617 = pastOccluder_u0028_f1_u003b((&param_130));
        d_7 = _e617;
    } else {
        let _e618 = z;
        let _e620 = storedDepth[0u];
        a_4 = step(_e618, _e620);
        let _e622 = z;
        let _e624 = storedDepth[1u];
        b_2 = step(_e622, _e624);
        let _e626 = z;
        let _e628 = storedDepth[2u];
        c_8 = step(_e626, _e628);
        let _e630 = z;
        let _e632 = storedDepth[3u];
        d_7 = step(_e630, _e632);
    }
    let _e634 = a_4;
    let _e635 = b_2;
    let _e637 = f_5[0u];
    let _e639 = c_8;
    let _e640 = d_7;
    let _e642 = f_5[0u];
    let _e645 = f_5[1u];
    let _e647 = (*setting);
    return mix(mix(mix(_e634, _e635, _e637), mix(_e639, _e640, _e642), _e645), 1f, fract(_e647));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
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
    var local_25: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e341 = (*v_7);
    let _e342 = (*l_2);
    param_131 = (_e341 + _e342);
    let _e344 = (*n_12);
    param_132 = _e344;
    let _e345 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    h_4 = _e345;
    let _e346 = (*n_12);
    let _e347 = (*l_2);
    nl_2 = clamp(dot(_e346, _e347), 0f, 1f);
    let _e350 = (*n_12);
    let _e351 = (*v_7);
    nv_2 = clamp(dot(_e350, _e351), 0f, 1f);
    let _e354 = (*n_12);
    let _e355 = h_4;
    nh_1 = clamp(dot(_e354, _e355), 0f, 1f);
    let _e358 = (*v_7);
    let _e359 = h_4;
    vh_1 = clamp(dot(_e358, _e359), 0f, 1f);
    let _e362 = (*roughness_6);
    let _e363 = (*roughness_6);
    alpha = (_e362 * _e363);
    let _e365 = alpha;
    let _e366 = alpha;
    a2_1 = (_e365 * _e366);
    let _e368 = nh_1;
    let _e369 = nh_1;
    let _e372 = a2_1;
    let _e373 = nh_1;
    let _e375 = nh_1;
    f_6 = ((1f - (_e368 * _e369)) + ((_e372 * _e373) * _e375));
    let _e378 = a2_1;
    let _e379 = f_6;
    let _e381 = f_6;
    distribution = (_e378 / ((3.1415927f * _e379) * _e381));
    let _e384 = nl_2;
    let _e385 = nv_2;
    let _e386 = nv_2;
    let _e388 = a2_1;
    let _e391 = a2_1;
    let _e395 = nv_2;
    let _e396 = nl_2;
    let _e397 = nl_2;
    let _e399 = a2_1;
    let _e402 = a2_1;
    smith_1 = ((_e384 * sqrt((((_e385 * _e386) * (1f - _e388)) + _e391))) + (_e395 * sqrt((((_e396 * _e397) * (1f - _e399)) + _e402))));
    let _e407 = smith_1;
    if (_e407 > 0f) {
        let _e409 = (*highlight_1);
        let _e410 = distribution;
        let _e412 = smith_1;
        local_25 = ((_e409 * _e410) * (0.5f / _e412));
    } else {
        local_25 = 0f;
    }
    let _e415 = local_25;
    specular = _e415;
    let _e416 = vh_1;
    schlick_1 = pow((1f - _e416), 5f);
    let _e419 = (*base_4);
    let _e422 = specular;
    let _e424 = schlick_1;
    dielectric = mix((_e419 / vec3(3.1415927f)), vec3(_e422), vec3((0.04f + (0.96f * _e424))));
    let _e429 = (*base_4);
    let _e430 = schlick_1;
    let _e433 = specular;
    metal = (mix(_e429, vec3<f32>(1f, 1f, 1f), vec3(_e430)) * _e433);
    let _e435 = nl_2;
    let _e437 = dielectric;
    let _e438 = metal;
    let _e439 = (*metallic_3);
    return (mix(_e437, _e438, vec3(_e439)) * (3.1415927f * _e435));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e321 = (*scatter)[0u];
    let _e323 = (*scatter)[1u];
    let _e325 = (*scatter)[2u];
    mostScatter = max(_e321, max(_e323, _e325));
    let _e328 = (*shadow_1);
    let _e331 = mostScatter;
    let _e332 = (*scatter);
    return pow(vec3(max(_e328, 0.00001f)), clamp((vec3(_e331) / max(_e332, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_135: vec3<f32>;
    var param_136: f32;
    var param_137: f32;
    var param_138: f32;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;

    let _e339 = (*v_8);
    let _e340 = (*l_3);
    param_133 = (_e339 + _e340);
    let _e342 = (*n_13);
    param_134 = _e342;
    let _e343 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    h_5 = _e343;
    let _e344 = (*n_13);
    let _e345 = (*l_3);
    let _e348 = (*smoothNormal);
    let _e349 = (*l_3);
    let _e352 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e344, _e345)), vec3(dot(_e348, _e349)), min((_e352 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e356 = facing_1;
    let _e357 = (*scatter_1);
    let _e359 = (*scatter_1);
    wrapLight = clamp(((_e356 + _e357) / (vec3(1f) + _e359)), vec3(0f), vec3(1f));
    let _e366 = wrapLight;
    let _e368 = (*scatter_1);
    let _e372 = (*scatter_1);
    let _e376 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e366, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e368)) * (vec3(2f) + _e372)) / (vec3(2f) + (_e376 * 2f)));
    let _e381 = (*v_8);
    let _e382 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e381, _e382), 0f, 1f)), 5f)));
    let _e389 = (*base_5);
    let _e390 = fresnel;
    let _e393 = wrapDiffuse;
    param_135 = vec3<f32>(0f, 0f, 0f);
    param_136 = 0f;
    let _e395 = (*roughness_7);
    param_137 = _e395;
    let _e396 = (*highlight_2);
    param_138 = _e396;
    let _e397 = (*n_13);
    param_139 = _e397;
    let _e398 = (*v_8);
    param_140 = _e398;
    let _e399 = (*l_3);
    param_141 = _e399;
    let _e400 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_135), (&param_136), (&param_137), (&param_138), (&param_139), (&param_140), (&param_141));
    return (((_e389 * (1f - _e390)) * _e393) + _e400);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e319 = (*width_1);
    let _e321 = (*offset);
    let _e323 = (*offset);
    let _e325 = (*width_1);
    let _e326 = (*width_1);
    return ((0.3989423f / _e319) * exp((((-0.5f * _e321) * _e323) / (_e325 * _e326))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_8: ptr<function, f32>, highlight_3: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var light_6: vec3<f32>;
    var param_142: f32;
    var param_143: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_144: f32;
    var param_145: f32;
    var edge_2: f32;
    var param_146: f32;
    var param_147: f32;
    var facing_2: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e353 = (*t_2);
    let _e354 = (*l_4);
    sinL = clamp(dot(_e353, _e354), -1f, 1f);
    let _e357 = (*t_2);
    let _e358 = (*v_9);
    sinV = clamp(dot(_e357, _e358), -1f, 1f);
    let _e361 = sinV;
    let _e363 = sinL;
    cosD = cos((0.5f * abs((asin(_e361) - asin(_e363)))));
    let _e369 = (*l_4);
    let _e370 = sinL;
    let _e371 = (*t_2);
    lAcross = (_e369 - (_e371 * _e370));
    let _e374 = (*v_9);
    let _e375 = sinV;
    let _e376 = (*t_2);
    vAcross = (_e374 - (_e376 * _e375));
    let _e379 = lAcross;
    let _e380 = vAcross;
    let _e382 = lAcross;
    let _e383 = lAcross;
    let _e385 = vAcross;
    let _e386 = vAcross;
    cosPhi = (dot(_e379, _e380) * inverseSqrt(((dot(_e382, _e383) * dot(_e385, _e386)) + 0.000001f)));
    let _e392 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e392)), 0f, 1f));
    let _e397 = (*roughness_8);
    let _e398 = (*roughness_8);
    width_2 = max((_e397 * _e398), 0.03f);
    let _e403 = unnamed.drawFiber[1u];
    scaleLean = _e403;
    let _e404 = sinL;
    let _e405 = sinV;
    sinSum = (_e404 + _e405);
    let _e407 = (*v_9);
    let _e408 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e407, _e408))), 0f, 1f))), 5f);
    let _e416 = (*base_6);
    hairPigment = clamp(_e416, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e418 = (*highlight_3);
    let _e419 = sinSum;
    let _e420 = scaleLean;
    let _e423 = width_2;
    param_142 = _e423;
    param_143 = (_e419 + (2f * _e420));
    let _e424 = strandLobe_u0028_f1_u003b_f1_u003b((&param_142), (&param_143));
    let _e427 = cosHalf;
    let _e429 = grazeWeight;
    light_6 = vec3(((((_e418 * _e424) * 0.25f) * _e427) * (0.0465f + (0.9535f * _e429))));
    let _e434 = cosD;
    let _e436 = cosD;
    bentIndex = ((1.19f / _e434) + (0.36f * _e436));
    let _e439 = cosPhi;
    let _e442 = bentIndex;
    let _e445 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e439)) / _e442)) * _e445);
    let _e447 = cosD;
    let _e448 = h_6;
    let _e449 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e447 * sqrt(clamp((1f - (_e448 * _e449)), 0f, 1f)))), 5f))));
    let _e460 = hairPigment;
    let _e461 = h_6;
    let _e462 = h_6;
    let _e464 = bentIndex;
    let _e465 = bentIndex;
    let _e472 = cosD;
    passOnce = pow(_e460, vec3(((0.5f * sqrt(clamp((1f - ((_e461 * _e462) / (_e464 * _e465))), 0f, 1f))) / _e472)));
    let _e478 = unnamed.drawFiber[0u];
    let _e479 = width_2;
    let _e481 = sinSum;
    let _e482 = scaleLean;
    param_144 = (0.5f * _e479);
    param_145 = (_e481 - _e482);
    let _e484 = strandLobe_u0028_f1_u003b_f1_u003b((&param_144), (&param_145));
    let _e486 = cosPhi;
    let _e491 = passIn;
    let _e493 = passIn;
    let _e495 = passOnce;
    let _e497 = light_6;
    light_6 = (_e497 + (_e495 * ((((_e478 * _e484) * exp(((-3.65f * _e486) - 3.98f))) * _e491) * _e493)));
    let _e499 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e499)), 5f))));
    let _e506 = (*highlight_3);
    let _e507 = width_2;
    let _e509 = sinSum;
    let _e510 = scaleLean;
    param_146 = (2f * _e507);
    param_147 = (_e509 - (4f * _e510));
    let _e513 = strandLobe_u0028_f1_u003b_f1_u003b((&param_146), (&param_147));
    let _e515 = cosPhi;
    let _e520 = edge_2;
    let _e522 = edge_2;
    let _e524 = edge_2;
    let _e527 = hairPigment;
    let _e528 = cosD;
    let _e533 = light_6;
    light_6 = (_e533 + (pow(_e527, vec3((0.8f / _e528))) * (((((_e506 * _e513) * exp(((17f * _e515) - 16.78f))) * _e520) * _e522) * (1f - _e524))));
    let _e535 = vAcross;
    param_148 = _e535;
    let _e536 = (*v_9);
    param_149 = _e536;
    let _e537 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    facing_2 = _e537;
    let _e538 = facing_2;
    let _e539 = (*l_4);
    wrapLight_1 = clamp(((dot(_e538, _e539) + 1f) * 0.25f), 0f, 1f);
    let _e544 = hairPigment;
    pigmentLuma = max(dot(_e544, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e547 = hairPigment;
    let _e549 = wrapLight_1;
    let _e553 = hairPigment;
    let _e554 = pigmentLuma;
    let _e557 = (*shadow_2);
    let _e562 = light_6;
    light_6 = (_e562 + (((sqrt(_e547) * _e549) / vec3(3.1415927f)) * pow((_e553 / vec3(_e554)), vec3((1f - _e557)))));
    let _e564 = light_6;
    return (max(_e564, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_3: f32;
    var size_5: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_26: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_3: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_7: vec2<f32>;
    var center_1: vec2<f32>;
    var d_8: f32;
    var offset_1: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_3: vec3<f32>;
    var gap_4: f32;
    var phi_1814_: bool;
    var phi_1860_: bool;
    var phi_1992_: bool;
    var phi_1999_: bool;

    let _e350 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e350;
    let _e351 = reach_3;
    let _e353 = (NO_CONTACT_SHADOWS || (_e351 <= 0f));
    phi_1814_ = _e353;
    if !(_e353) {
        let _e355 = (*n_14);
        let _e356 = (*l_5);
        phi_1814_ = (dot(_e355, _e356) <= 0f);
    }
    let _e360 = phi_1814_;
    if _e360 {
        return 1f;
    }
    let _e361 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e361));
    let _e365 = unnamed_1.cameraViewProjection;
    let _e366 = (*p_6);
    origin_3 = (_e365 * vec4<f32>(_e366.x, _e366.y, _e366.z, 1f));
    let _e373 = unnamed_1.cameraViewProjection;
    let _e374 = (*l_5);
    let _e375 = reach_3;
    let _e376 = (_e374 * _e375);
    delta = (_e373 * vec4<f32>(_e376.x, _e376.y, _e376.z, 0f));
    let _e382 = origin_3;
    let _e383 = delta;
    end = (_e382 + _e383);
    let _e386 = origin_3[3u];
    let _e387 = (_e386 <= 0f);
    phi_1860_ = _e387;
    if !(_e387) {
        let _e390 = end[3u];
        phi_1860_ = (_e390 <= 0f);
    }
    let _e393 = phi_1860_;
    if _e393 {
        return 1f;
    }
    let _e394 = origin_3;
    let _e397 = origin_3[3u];
    screen = (_e394.xy / vec2(_e397));
    let _e400 = end;
    let _e403 = end[3u];
    let _e406 = screen;
    let _e408 = size_5;
    pixels = length((((_e400.xy / vec2(_e403)) - _e406) * (_e408 * 0.5f)));
    let _e412 = pixels;
    if (_e412 <= 1f) {
        return 1f;
    }
    let _e414 = pixels;
    weight_1 = smoothstep(1f, 4f, _e414);
    let _e416 = (*dpdx_);
    let _e417 = (*dpdy_);
    plane = cross(_e416, _e417);
    let _e419 = plane;
    let _e420 = plane;
    area = dot(_e419, _e420);
    let _e422 = area;
    if (_e422 > 0.00000000000000000001f) {
        let _e424 = plane;
        let _e425 = area;
        local_26 = (_e424 * inverseSqrt(_e425));
    } else {
        let _e428 = (*n_14);
        local_26 = _e428;
    }
    let _e429 = local_26;
    plane = _e429;
    let _e430 = plane;
    let _e431 = (*l_5);
    if (dot(_e430, _e431) < 0f) {
        let _e434 = plane;
        plane = -(_e434);
    }
    let _e436 = reach_3;
    let _e438 = (*dpdx_);
    let _e440 = (*dpdy_);
    clearance = max((0.01f * _e436), (0.1f * min(length(_e438), length(_e440))));
    let _e445 = origin_3;
    let _e447 = unnamed_1.cameraViewProjection;
    let _e448 = plane;
    let _e449 = reach_3;
    let _e451 = (_e448 * (0.02f * _e449));
    start_2 = (_e445 + (_e447 * vec4<f32>(_e451.x, _e451.y, _e451.z, 0f)));
    k_3 = 1i;
    loop {
        let _e458 = k_3;
        if (_e458 <= 8i) {
            let _e460 = k_3;
            t_3 = (f32(_e460) / 8f);
            let _e463 = start_2;
            let _e464 = delta;
            let _e465 = t_3;
            clip_4 = (_e463 + (_e464 * _e465));
            let _e469 = clip_4[3u];
            if (_e469 <= 0f) {
                break;
            }
            let _e471 = clip_4;
            let _e474 = clip_4[3u];
            ndc_5 = (_e471.xyz / vec3(_e474));
            let _e477 = ndc_5;
            let _e481 = any((abs(_e477.xy) > vec2<f32>(1f, 1f)));
            phi_1992_ = _e481;
            if !(_e481) {
                let _e484 = ndc_5[2u];
                phi_1992_ = (_e484 < 0f);
            }
            let _e487 = phi_1992_;
            phi_1999_ = _e487;
            if !(_e487) {
                let _e490 = ndc_5[2u];
                phi_1999_ = (_e490 > 1f);
            }
            let _e493 = phi_1999_;
            if _e493 {
                break;
            }
            let _e494 = ndc_5;
            let _e499 = size_5;
            let _e501 = size_5;
            let _e508 = size_5;
            uv_7 = ((floor(clamp((((_e494.xy * 0.5f) + vec2(0.5f)) * _e499), vec2<f32>(0f, 0f), (_e501 - vec2(1f)))) + vec2(0.5f)) / _e508);
            let _e510 = uv_7;
            center_1 = ((_e510 * 2f) - vec2(1f));
            let _e515 = uv_7[1u];
            uv_7[1u] = (1f - _e515);
            let _e518 = uv_7;
            let _e519 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e518, 0f);
            d_8 = _e519.x;
            let _e521 = d_8;
            let _e523 = ndc_5[2u];
            if (_e521 >= _e523) {
                continue;
            }
            let _e525 = uv_7;
            let _e526 = size_5;
            let _e528 = gl_FragCoord_1;
            offset_1 = ((_e525 * _e526) - _e528.xy);
            let _e532 = gl_FragCoord_1[2u];
            let _e533 = (*depthSlope);
            let _e534 = offset_1;
            expected = (_e532 + dot(_e533, _e534));
            let _e537 = d_8;
            let _e538 = expected;
            let _e542 = offset_1[0u];
            let _e546 = offset_1[1u];
            if (abs((_e537 - _e538)) <= (0.0000004f * ((1f + abs(_e542)) + abs(_e546)))) {
                continue;
            }
            let _e552 = unnamed_1.cameraInverse;
            let _e553 = center_1;
            let _e554 = d_8;
            hit_2 = (_e552 * vec4<f32>(_e553.x, _e553.y, _e554, 1f));
            let _e560 = hit_2[3u];
            let _e561 = hit_2;
            let _e564 = (_e561.xyz / vec3(_e560));
            hit_2[0u] = _e564.x;
            hit_2[1u] = _e564.y;
            hit_2[2u] = _e564.z;
            let _e571 = hit_2;
            let _e573 = (*p_6);
            let _e575 = plane;
            let _e577 = clearance;
            if (dot((_e571.xyz - _e573), _e575) <= _e577) {
                continue;
            }
            let _e579 = (*p_6);
            let _e580 = plane;
            let _e582 = (*l_5);
            let _e583 = t_3;
            let _e586 = reach_3;
            q_3 = (_e579 + (((_e580 * 0.02f) + (_e582 * _e583)) * _e586));
            let _e590 = unnamed.camera;
            let _e592 = q_3;
            let _e595 = unnamed.camera;
            let _e597 = hit_2;
            gap_4 = (distance(_e590.xyz, _e592) - distance(_e595.xyz, _e597.xyz));
            let _e601 = gap_4;
            let _e602 = reach_3;
            let _e605 = gap_4;
            let _e606 = reach_3;
            if ((_e601 > (0.01f * _e602)) && (_e605 < _e606)) {
                let _e609 = k_3;
                let _e613 = weight_1;
                return mix(1f, (f32((_e609 - 1i)) / 8f), _e613);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e615 = k_3;
            k_3 = (_e615 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_6: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_3: f32;
    var count_3: f32;
    var size_6: f32;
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
    var local_27: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_10: f32;
    var lightEnters_1: bool;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_9: f32;
    var local_28: f32;
    var param_150: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_10: f32;
    var local_29: f32;
    var param_151: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_11: f32;
    var local_30: f32;
    var param_152: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_12: f32;
    var local_31: f32;
    var param_153: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_13: f32;
    var local_32: f32;
    var param_154: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_14: f32;
    var local_33: f32;
    var param_155: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_15: f32;
    var local_34: f32;
    var param_156: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_16: f32;
    var local_35: f32;
    var param_157: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_17: f32;
    var local_36: f32;
    var param_158: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_18: f32;
    var local_37: f32;
    var param_159: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_19: f32;
    var local_38: f32;
    var param_160: f32;
    var offset_13: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;
    var d_20: f32;
    var local_39: f32;
    var param_161: f32;

    let _e414 = (*i_6);
    let _e417 = unnamed_1.cascadeTexels[_e414];
    texel_3 = _e417;
    let _e420 = unnamed_1.cascadeView[3u];
    count_3 = _e420;
    let _e421 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e421).y);
    let _e427 = unnamed_1.cascadeSettings[1u];
    let _e428 = texel_3;
    let _e429 = size_6;
    let _e432 = size_6;
    radius = max((_e427 / (_e428 * _e429)), (1.5f / _e432));
    let _e435 = (*i_6);
    let _e438 = unnamed_1.cascadeMatrices[_e435];
    m_1 = _e438;
    let _e439 = m_1;
    let _e440 = (*p_7);
    let _e441 = (*n_15);
    let _e442 = texel_3;
    let _e445 = (_e440 + (_e441 * (1.4f * _e442)));
    c_9 = (_e439 * vec4<f32>(_e445.x, _e445.y, _e445.z, 1f));
    let _e451 = m_1;
    let _e452 = (*dpdx_1);
    ex = (_e451 * vec4<f32>(_e452.x, _e452.y, _e452.z, 0f)).xyz;
    let _e459 = m_1;
    let _e460 = (*dpdy_1);
    ey = (_e459 * vec4<f32>(_e460.x, _e460.y, _e460.z, 0f)).xyz;
    let _e467 = ex;
    ux = (_e467.xy * 0.5f);
    let _e470 = ey;
    uy = (_e470.xy * 0.5f);
    let _e473 = c_9;
    uv_8 = ((_e473.xy * 0.5f) + vec2(0.5f));
    let _e479 = uv_8[1u];
    uv_8[1u] = (1f - _e479);
    let _e483 = ux[1u];
    ux[1u] = -(_e483);
    let _e487 = uy[1u];
    uy[1u] = -(_e487);
    let _e491 = ux[0u];
    let _e493 = uy[1u];
    let _e496 = ux[1u];
    let _e498 = uy[0u];
    det = ((_e491 * _e493) - (_e496 * _e498));
    let _e501 = det;
    if (abs(_e501) > 0.00000000000001f) {
        let _e505 = ex[2u];
        let _e507 = uy[1u];
        let _e510 = ey[2u];
        let _e512 = ux[1u];
        let _e516 = ey[2u];
        let _e518 = ux[0u];
        let _e521 = ex[2u];
        let _e523 = uy[0u];
        let _e527 = det;
        local_27 = (vec2<f32>(((_e505 * _e507) - (_e510 * _e512)), ((_e516 * _e518) - (_e521 * _e523))) / vec2(_e527));
    } else {
        local_27 = vec2<f32>(0f, 0f);
    }
    let _e530 = local_27;
    slope_1 = _e530;
    let _e531 = radius;
    let _e533 = texel_3;
    let _e535 = size_6;
    let _e537 = (*i_6);
    let _e540 = unnamed_1.cascadeDepths[_e537];
    limit_2 = ((((4f * _e531) * _e533) * _e535) / _e540);
    let _e543 = c_9[2u];
    let _e544 = texel_3;
    let _e546 = (*i_6);
    let _e549 = unnamed_1.cascadeDepths[_e546];
    let _e552 = slope_1;
    let _e554 = size_6;
    let _e556 = limit_2;
    z_1 = ((_e543 - ((0.6f * _e544) / _e549)) - min((length(_e552) / _e554), _e556));
    let _e559 = size_6;
    lo_4 = vec2((0.5f / _e559));
    let _e562 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e562);
    v_10 = 0f;
    let _e564 = entersSurface_u0028_();
    lightEnters_1 = _e564;
    let _e565 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e565);
    let _e567 = uv_8;
    let _e568 = offset_2;
    let _e570 = lo_4;
    let _e571 = hi_4;
    q_4 = clamp((_e567 + _e568), _e570, _e571);
    let _e573 = z_1;
    let _e574 = slope_1;
    let _e575 = offset_2;
    let _e577 = limit_2;
    let _e579 = limit_2;
    plane_1 = (_e573 + clamp(dot(_e574, _e575), -(_e577), _e579));
    let _e582 = (*i_6);
    let _e585 = q_4[0u];
    let _e587 = count_3;
    let _e590 = q_4[1u];
    let _e592 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e582) + _e585) / _e587), _e590), 0f);
    d_9 = _e592.x;
    let _e594 = lightEnters_1;
    if _e594 {
        let _e595 = plane_1;
        let _e596 = d_9;
        let _e598 = (*i_6);
        let _e601 = unnamed_1.cascadeDepths[_e598];
        param_150 = ((_e595 - _e596) * _e601);
        let _e603 = pastOccluder_u0028_f1_u003b((&param_150));
        local_28 = _e603;
    } else {
        let _e604 = plane_1;
        let _e605 = d_9;
        local_28 = step(_e604, _e605);
    }
    let _e607 = local_28;
    let _e608 = v_10;
    v_10 = (_e608 + _e607);
    let _e610 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e610);
    let _e612 = uv_8;
    let _e613 = offset_3;
    let _e615 = lo_4;
    let _e616 = hi_4;
    q_5 = clamp((_e612 + _e613), _e615, _e616);
    let _e618 = z_1;
    let _e619 = slope_1;
    let _e620 = offset_3;
    let _e622 = limit_2;
    let _e624 = limit_2;
    plane_2 = (_e618 + clamp(dot(_e619, _e620), -(_e622), _e624));
    let _e627 = (*i_6);
    let _e630 = q_5[0u];
    let _e632 = count_3;
    let _e635 = q_5[1u];
    let _e637 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e627) + _e630) / _e632), _e635), 0f);
    d_10 = _e637.x;
    let _e639 = lightEnters_1;
    if _e639 {
        let _e640 = plane_2;
        let _e641 = d_10;
        let _e643 = (*i_6);
        let _e646 = unnamed_1.cascadeDepths[_e643];
        param_151 = ((_e640 - _e641) * _e646);
        let _e648 = pastOccluder_u0028_f1_u003b((&param_151));
        local_29 = _e648;
    } else {
        let _e649 = plane_2;
        let _e650 = d_10;
        local_29 = step(_e649, _e650);
    }
    let _e652 = local_29;
    let _e653 = v_10;
    v_10 = (_e653 + _e652);
    let _e655 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e655);
    let _e657 = uv_8;
    let _e658 = offset_4;
    let _e660 = lo_4;
    let _e661 = hi_4;
    q_6 = clamp((_e657 + _e658), _e660, _e661);
    let _e663 = z_1;
    let _e664 = slope_1;
    let _e665 = offset_4;
    let _e667 = limit_2;
    let _e669 = limit_2;
    plane_3 = (_e663 + clamp(dot(_e664, _e665), -(_e667), _e669));
    let _e672 = (*i_6);
    let _e675 = q_6[0u];
    let _e677 = count_3;
    let _e680 = q_6[1u];
    let _e682 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e672) + _e675) / _e677), _e680), 0f);
    d_11 = _e682.x;
    let _e684 = lightEnters_1;
    if _e684 {
        let _e685 = plane_3;
        let _e686 = d_11;
        let _e688 = (*i_6);
        let _e691 = unnamed_1.cascadeDepths[_e688];
        param_152 = ((_e685 - _e686) * _e691);
        let _e693 = pastOccluder_u0028_f1_u003b((&param_152));
        local_30 = _e693;
    } else {
        let _e694 = plane_3;
        let _e695 = d_11;
        local_30 = step(_e694, _e695);
    }
    let _e697 = local_30;
    let _e698 = v_10;
    v_10 = (_e698 + _e697);
    let _e700 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e700);
    let _e702 = uv_8;
    let _e703 = offset_5;
    let _e705 = lo_4;
    let _e706 = hi_4;
    q_7 = clamp((_e702 + _e703), _e705, _e706);
    let _e708 = z_1;
    let _e709 = slope_1;
    let _e710 = offset_5;
    let _e712 = limit_2;
    let _e714 = limit_2;
    plane_4 = (_e708 + clamp(dot(_e709, _e710), -(_e712), _e714));
    let _e717 = (*i_6);
    let _e720 = q_7[0u];
    let _e722 = count_3;
    let _e725 = q_7[1u];
    let _e727 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e717) + _e720) / _e722), _e725), 0f);
    d_12 = _e727.x;
    let _e729 = lightEnters_1;
    if _e729 {
        let _e730 = plane_4;
        let _e731 = d_12;
        let _e733 = (*i_6);
        let _e736 = unnamed_1.cascadeDepths[_e733];
        param_153 = ((_e730 - _e731) * _e736);
        let _e738 = pastOccluder_u0028_f1_u003b((&param_153));
        local_31 = _e738;
    } else {
        let _e739 = plane_4;
        let _e740 = d_12;
        local_31 = step(_e739, _e740);
    }
    let _e742 = local_31;
    let _e743 = v_10;
    v_10 = (_e743 + _e742);
    let _e745 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e745);
    let _e747 = uv_8;
    let _e748 = offset_6;
    let _e750 = lo_4;
    let _e751 = hi_4;
    q_8 = clamp((_e747 + _e748), _e750, _e751);
    let _e753 = z_1;
    let _e754 = slope_1;
    let _e755 = offset_6;
    let _e757 = limit_2;
    let _e759 = limit_2;
    plane_5 = (_e753 + clamp(dot(_e754, _e755), -(_e757), _e759));
    let _e762 = (*i_6);
    let _e765 = q_8[0u];
    let _e767 = count_3;
    let _e770 = q_8[1u];
    let _e772 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e762) + _e765) / _e767), _e770), 0f);
    d_13 = _e772.x;
    let _e774 = lightEnters_1;
    if _e774 {
        let _e775 = plane_5;
        let _e776 = d_13;
        let _e778 = (*i_6);
        let _e781 = unnamed_1.cascadeDepths[_e778];
        param_154 = ((_e775 - _e776) * _e781);
        let _e783 = pastOccluder_u0028_f1_u003b((&param_154));
        local_32 = _e783;
    } else {
        let _e784 = plane_5;
        let _e785 = d_13;
        local_32 = step(_e784, _e785);
    }
    let _e787 = local_32;
    let _e788 = v_10;
    v_10 = (_e788 + _e787);
    let _e790 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e790);
    let _e792 = uv_8;
    let _e793 = offset_7;
    let _e795 = lo_4;
    let _e796 = hi_4;
    q_9 = clamp((_e792 + _e793), _e795, _e796);
    let _e798 = z_1;
    let _e799 = slope_1;
    let _e800 = offset_7;
    let _e802 = limit_2;
    let _e804 = limit_2;
    plane_6 = (_e798 + clamp(dot(_e799, _e800), -(_e802), _e804));
    let _e807 = (*i_6);
    let _e810 = q_9[0u];
    let _e812 = count_3;
    let _e815 = q_9[1u];
    let _e817 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e807) + _e810) / _e812), _e815), 0f);
    d_14 = _e817.x;
    let _e819 = lightEnters_1;
    if _e819 {
        let _e820 = plane_6;
        let _e821 = d_14;
        let _e823 = (*i_6);
        let _e826 = unnamed_1.cascadeDepths[_e823];
        param_155 = ((_e820 - _e821) * _e826);
        let _e828 = pastOccluder_u0028_f1_u003b((&param_155));
        local_33 = _e828;
    } else {
        let _e829 = plane_6;
        let _e830 = d_14;
        local_33 = step(_e829, _e830);
    }
    let _e832 = local_33;
    let _e833 = v_10;
    v_10 = (_e833 + _e832);
    let _e835 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e835);
    let _e837 = uv_8;
    let _e838 = offset_8;
    let _e840 = lo_4;
    let _e841 = hi_4;
    q_10 = clamp((_e837 + _e838), _e840, _e841);
    let _e843 = z_1;
    let _e844 = slope_1;
    let _e845 = offset_8;
    let _e847 = limit_2;
    let _e849 = limit_2;
    plane_7 = (_e843 + clamp(dot(_e844, _e845), -(_e847), _e849));
    let _e852 = (*i_6);
    let _e855 = q_10[0u];
    let _e857 = count_3;
    let _e860 = q_10[1u];
    let _e862 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e852) + _e855) / _e857), _e860), 0f);
    d_15 = _e862.x;
    let _e864 = lightEnters_1;
    if _e864 {
        let _e865 = plane_7;
        let _e866 = d_15;
        let _e868 = (*i_6);
        let _e871 = unnamed_1.cascadeDepths[_e868];
        param_156 = ((_e865 - _e866) * _e871);
        let _e873 = pastOccluder_u0028_f1_u003b((&param_156));
        local_34 = _e873;
    } else {
        let _e874 = plane_7;
        let _e875 = d_15;
        local_34 = step(_e874, _e875);
    }
    let _e877 = local_34;
    let _e878 = v_10;
    v_10 = (_e878 + _e877);
    let _e880 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e880);
    let _e882 = uv_8;
    let _e883 = offset_9;
    let _e885 = lo_4;
    let _e886 = hi_4;
    q_11 = clamp((_e882 + _e883), _e885, _e886);
    let _e888 = z_1;
    let _e889 = slope_1;
    let _e890 = offset_9;
    let _e892 = limit_2;
    let _e894 = limit_2;
    plane_8 = (_e888 + clamp(dot(_e889, _e890), -(_e892), _e894));
    let _e897 = (*i_6);
    let _e900 = q_11[0u];
    let _e902 = count_3;
    let _e905 = q_11[1u];
    let _e907 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e897) + _e900) / _e902), _e905), 0f);
    d_16 = _e907.x;
    let _e909 = lightEnters_1;
    if _e909 {
        let _e910 = plane_8;
        let _e911 = d_16;
        let _e913 = (*i_6);
        let _e916 = unnamed_1.cascadeDepths[_e913];
        param_157 = ((_e910 - _e911) * _e916);
        let _e918 = pastOccluder_u0028_f1_u003b((&param_157));
        local_35 = _e918;
    } else {
        let _e919 = plane_8;
        let _e920 = d_16;
        local_35 = step(_e919, _e920);
    }
    let _e922 = local_35;
    let _e923 = v_10;
    v_10 = (_e923 + _e922);
    let _e925 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e925);
    let _e927 = uv_8;
    let _e928 = offset_10;
    let _e930 = lo_4;
    let _e931 = hi_4;
    q_12 = clamp((_e927 + _e928), _e930, _e931);
    let _e933 = z_1;
    let _e934 = slope_1;
    let _e935 = offset_10;
    let _e937 = limit_2;
    let _e939 = limit_2;
    plane_9 = (_e933 + clamp(dot(_e934, _e935), -(_e937), _e939));
    let _e942 = (*i_6);
    let _e945 = q_12[0u];
    let _e947 = count_3;
    let _e950 = q_12[1u];
    let _e952 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e942) + _e945) / _e947), _e950), 0f);
    d_17 = _e952.x;
    let _e954 = lightEnters_1;
    if _e954 {
        let _e955 = plane_9;
        let _e956 = d_17;
        let _e958 = (*i_6);
        let _e961 = unnamed_1.cascadeDepths[_e958];
        param_158 = ((_e955 - _e956) * _e961);
        let _e963 = pastOccluder_u0028_f1_u003b((&param_158));
        local_36 = _e963;
    } else {
        let _e964 = plane_9;
        let _e965 = d_17;
        local_36 = step(_e964, _e965);
    }
    let _e967 = local_36;
    let _e968 = v_10;
    v_10 = (_e968 + _e967);
    let _e970 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e970);
    let _e972 = uv_8;
    let _e973 = offset_11;
    let _e975 = lo_4;
    let _e976 = hi_4;
    q_13 = clamp((_e972 + _e973), _e975, _e976);
    let _e978 = z_1;
    let _e979 = slope_1;
    let _e980 = offset_11;
    let _e982 = limit_2;
    let _e984 = limit_2;
    plane_10 = (_e978 + clamp(dot(_e979, _e980), -(_e982), _e984));
    let _e987 = (*i_6);
    let _e990 = q_13[0u];
    let _e992 = count_3;
    let _e995 = q_13[1u];
    let _e997 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e987) + _e990) / _e992), _e995), 0f);
    d_18 = _e997.x;
    let _e999 = lightEnters_1;
    if _e999 {
        let _e1000 = plane_10;
        let _e1001 = d_18;
        let _e1003 = (*i_6);
        let _e1006 = unnamed_1.cascadeDepths[_e1003];
        param_159 = ((_e1000 - _e1001) * _e1006);
        let _e1008 = pastOccluder_u0028_f1_u003b((&param_159));
        local_37 = _e1008;
    } else {
        let _e1009 = plane_10;
        let _e1010 = d_18;
        local_37 = step(_e1009, _e1010);
    }
    let _e1012 = local_37;
    let _e1013 = v_10;
    v_10 = (_e1013 + _e1012);
    let _e1015 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1015);
    let _e1017 = uv_8;
    let _e1018 = offset_12;
    let _e1020 = lo_4;
    let _e1021 = hi_4;
    q_14 = clamp((_e1017 + _e1018), _e1020, _e1021);
    let _e1023 = z_1;
    let _e1024 = slope_1;
    let _e1025 = offset_12;
    let _e1027 = limit_2;
    let _e1029 = limit_2;
    plane_11 = (_e1023 + clamp(dot(_e1024, _e1025), -(_e1027), _e1029));
    let _e1032 = (*i_6);
    let _e1035 = q_14[0u];
    let _e1037 = count_3;
    let _e1040 = q_14[1u];
    let _e1042 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1032) + _e1035) / _e1037), _e1040), 0f);
    d_19 = _e1042.x;
    let _e1044 = lightEnters_1;
    if _e1044 {
        let _e1045 = plane_11;
        let _e1046 = d_19;
        let _e1048 = (*i_6);
        let _e1051 = unnamed_1.cascadeDepths[_e1048];
        param_160 = ((_e1045 - _e1046) * _e1051);
        let _e1053 = pastOccluder_u0028_f1_u003b((&param_160));
        local_38 = _e1053;
    } else {
        let _e1054 = plane_11;
        let _e1055 = d_19;
        local_38 = step(_e1054, _e1055);
    }
    let _e1057 = local_38;
    let _e1058 = v_10;
    v_10 = (_e1058 + _e1057);
    let _e1060 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1060);
    let _e1062 = uv_8;
    let _e1063 = offset_13;
    let _e1065 = lo_4;
    let _e1066 = hi_4;
    q_15 = clamp((_e1062 + _e1063), _e1065, _e1066);
    let _e1068 = z_1;
    let _e1069 = slope_1;
    let _e1070 = offset_13;
    let _e1072 = limit_2;
    let _e1074 = limit_2;
    plane_12 = (_e1068 + clamp(dot(_e1069, _e1070), -(_e1072), _e1074));
    let _e1077 = (*i_6);
    let _e1080 = q_15[0u];
    let _e1082 = count_3;
    let _e1085 = q_15[1u];
    let _e1087 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1077) + _e1080) / _e1082), _e1085), 0f);
    d_20 = _e1087.x;
    let _e1089 = lightEnters_1;
    if _e1089 {
        let _e1090 = plane_12;
        let _e1091 = d_20;
        let _e1093 = (*i_6);
        let _e1096 = unnamed_1.cascadeDepths[_e1093];
        param_161 = ((_e1090 - _e1091) * _e1096);
        let _e1098 = pastOccluder_u0028_f1_u003b((&param_161));
        local_39 = _e1098;
    } else {
        let _e1099 = plane_12;
        let _e1100 = d_20;
        local_39 = step(_e1099, _e1100);
    }
    let _e1102 = local_39;
    let _e1103 = v_10;
    v_10 = (_e1103 + _e1102);
    let _e1105 = v_10;
    return (_e1105 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_7: i32;
    var split: f32;
    var v_11: f32;
    var param_162: i32;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_40: f32;
    var local_41: f32;
    var param_167: i32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;

    let _e341 = (*p_8);
    let _e343 = unnamed.camera;
    let _e347 = unnamed_1.cascadeView;
    depth = dot((_e341 - _e343.xyz), _e347.xyz);
    let _e352 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e352);
    let _e356 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e356;
    i_7 = 0i;
    loop {
        let _e357 = i_7;
        if (_e357 < 4i) {
            let _e359 = i_7;
            let _e360 = count_4;
            if (_e359 >= _e360) {
                break;
            }
            let _e362 = i_7;
            let _e365 = unnamed_1.cascadeSplits[_e362];
            split = _e365;
            let _e366 = depth;
            let _e367 = split;
            if (_e366 <= _e367) {
                let _e369 = i_7;
                param_162 = _e369;
                let _e370 = (*p_8);
                param_163 = _e370;
                let _e371 = (*n_16);
                param_164 = _e371;
                let _e372 = (*dpdx_2);
                param_165 = _e372;
                let _e373 = (*dpdy_2);
                param_166 = _e373;
                let _e374 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
                v_11 = _e374;
                let _e375 = split;
                let _e376 = previous_1;
                let _e380 = unnamed_1.cascadeSettings[0u];
                band = ((_e375 - _e376) * _e380);
                let _e382 = band;
                if (_e382 > 0f) {
                    let _e384 = split;
                    let _e385 = band;
                    let _e387 = split;
                    let _e388 = depth;
                    local_40 = smoothstep((_e384 - _e385), _e387, _e388);
                } else {
                    local_40 = 0f;
                }
                let _e390 = local_40;
                f_7 = _e390;
                let _e391 = f_7;
                if (_e391 > 0f) {
                    let _e393 = v_11;
                    let _e394 = i_7;
                    let _e396 = count_4;
                    if ((_e394 + 1i) < _e396) {
                        let _e398 = i_7;
                        param_167 = (_e398 + 1i);
                        let _e400 = (*p_8);
                        param_168 = _e400;
                        let _e401 = (*n_16);
                        param_169 = _e401;
                        let _e402 = (*dpdx_2);
                        param_170 = _e402;
                        let _e403 = (*dpdy_2);
                        param_171 = _e403;
                        let _e404 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171));
                        local_41 = _e404;
                    } else {
                        local_41 = 1f;
                    }
                    let _e405 = local_41;
                    let _e406 = f_7;
                    v_11 = mix(_e393, _e405, _e406);
                }
                let _e408 = v_11;
                return _e408;
            }
            let _e409 = split;
            previous_1 = _e409;
            continue;
        } else {
            break;
        }
        continuing {
            let _e410 = i_7;
            i_7 = (_e410 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_21: f32;
    var local_42: f32;
    var param_172: f32;

    let _e323 = (*uv_9);
    let _e324 = textureSample(shadowMapTexture, shadowMapSampler, _e323);
    d_21 = _e324.x;
    let _e326 = entersSurface_u0028_();
    if _e326 {
        let _e327 = (*z_2);
        let _e328 = d_21;
        let _e330 = (*range_1);
        param_172 = ((_e327 - _e328) * _e330);
        let _e332 = pastOccluder_u0028_f1_u003b((&param_172));
        local_42 = _e332;
    } else {
        let _e333 = (*z_2);
        let _e334 = d_21;
        local_42 = step(_e333, _e334);
    }
    let _e336 = local_42;
    return _e336;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_3: vec2<f32>;
    var fade_1: f32;
    var d_22: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_12: f32;
    var param_173: f32;
    var param_174: vec2<f32>;
    var param_175: f32;
    var a_5: vec2<f32>;
    var b_3: vec2<f32>;
    var param_176: f32;
    var param_177: vec2<f32>;
    var param_178: f32;
    var param_179: f32;
    var param_180: vec2<f32>;
    var param_181: f32;
    var param_182: f32;
    var param_183: vec2<f32>;
    var param_184: f32;
    var param_185: f32;
    var param_186: vec2<f32>;
    var param_187: f32;
    var phi_667_: bool;
    var phi_674_: bool;

    let _e341 = (*p_9);
    let _e343 = (*p_9);
    edge_3 = min(_e341.xy, (vec2(1f) - _e343.xy));
    let _e349 = edge_3[0u];
    let _e351 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e349, _e351));
    let _e354 = fade_1;
    let _e355 = (_e354 == 0f);
    phi_667_ = _e355;
    if !(_e355) {
        let _e358 = (*p_9)[2u];
        phi_667_ = (_e358 < 0f);
    }
    let _e361 = phi_667_;
    phi_674_ = _e361;
    if !(_e361) {
        let _e364 = (*p_9)[2u];
        phi_674_ = (_e364 > 1f);
    }
    let _e367 = phi_674_;
    if _e367 {
        return 1f;
    }
    let _e368 = textureDimensions(shadowMapTexture, 0i);
    d_22 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e368)));
    let _e374 = (*p_9)[2u];
    z_3 = (_e374 - 0.00024f);
    range_2 = 0f;
    let _e379 = unnamed.drawLightProjection[0][2u];
    let _e383 = unnamed.drawLightProjection[1][2u];
    let _e387 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e379, _e383, _e387)), 0.000001f));
    let _e392 = z_3;
    param_173 = _e392;
    let _e393 = (*p_9);
    param_174 = _e393.xy;
    let _e395 = range_2;
    param_175 = _e395;
    let _e396 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_173), (&param_174), (&param_175));
    v_12 = _e396;
    let _e397 = d_22;
    a_5 = (_e397 * vec2<f32>(0.53f, 1.23f));
    let _e399 = d_22;
    b_3 = (_e399 * vec2<f32>(1.23f, -0.53f));
    let _e401 = (*p_9);
    let _e403 = a_5;
    let _e405 = z_3;
    param_176 = _e405;
    param_177 = (_e401.xy + _e403);
    let _e406 = range_2;
    param_178 = _e406;
    let _e407 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
    let _e408 = (*p_9);
    let _e410 = a_5;
    let _e412 = z_3;
    param_179 = _e412;
    param_180 = (_e408.xy - _e410);
    let _e413 = range_2;
    param_181 = _e413;
    let _e414 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_179), (&param_180), (&param_181));
    let _e416 = v_12;
    v_12 = (_e416 + (_e407 + _e414));
    let _e418 = (*p_9);
    let _e420 = b_3;
    let _e422 = z_3;
    param_182 = _e422;
    param_183 = (_e418.xy + _e420);
    let _e423 = range_2;
    param_184 = _e423;
    let _e424 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_182), (&param_183), (&param_184));
    let _e425 = (*p_9);
    let _e427 = b_3;
    let _e429 = z_3;
    param_185 = _e429;
    param_186 = (_e425.xy - _e427);
    let _e430 = range_2;
    param_187 = _e430;
    let _e431 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_185), (&param_186), (&param_187));
    let _e433 = v_12;
    v_12 = (_e433 + (_e424 + _e431));
    let _e435 = v_12;
    let _e437 = fade_1;
    return mix(1f, (_e435 * 0.2f), _e437);
}

fn smokeSun_u0028_vf3_u003b(p_10: ptr<function, vec3<f32>>) -> f32 {
    var at_8: f32;
    var uv_10: vec2<f32>;
    var a_6: vec2<i32>;
    var side_1: vec2<i32>;
    var corner_1: vec2<i32>;
    var f_8: vec2<f32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_17: i32;
    var smokeStep_1: vec2<i32>;
    var texel_4: vec2<i32>;
    var share_2: f32;
    var local_43: f32;
    var local_44: f32;
    var param_188: vec4<f32>;
    var param_189: vec4<f32>;
    var param_190: f32;
    var phi_2497_: bool;
    var phi_2508_: bool;

    let _e338 = unnamed_1.smokeMap[3i][2u];
    if (_e338 < 0.5f) {
        return 1f;
    }
    let _e342 = unnamed_1.smokeMap[2i];
    let _e343 = (*p_10);
    at_8 = dot(_e342, vec4<f32>(_e343.x, _e343.y, _e343.z, 1f));
    let _e351 = unnamed_1.smokeMap[0i];
    let _e352 = (*p_10);
    let _e360 = unnamed_1.smokeMap[1i];
    let _e361 = (*p_10);
    uv_10 = vec2<f32>(dot(_e351, vec4<f32>(_e352.x, _e352.y, _e352.z, 1f)), dot(_e360, vec4<f32>(_e361.x, _e361.y, _e361.z, 1f)));
    let _e368 = at_8;
    let _e369 = (_e368 <= 0f);
    phi_2497_ = _e369;
    if !(_e369) {
        let _e371 = uv_10;
        phi_2497_ = any((_e371 < vec2<f32>(0f, 0f)));
    }
    let _e375 = phi_2497_;
    phi_2508_ = _e375;
    if !(_e375) {
        let _e377 = uv_10;
        let _e381 = unnamed_1.smokeMap[3i][1u];
        phi_2508_ = any((_e377 >= vec2((_e381 - 1f))));
    }
    let _e387 = phi_2508_;
    if _e387 {
        return 1f;
    }
    let _e388 = uv_10;
    a_6 = vec2<i32>(_e388);
    side_1 = vec2<i32>(2i, 1i);
    let _e393 = unnamed_1.smokeMap[3i][0u];
    let _e396 = a_6;
    let _e397 = side_1;
    corner_1 = (vec2<i32>(i32(_e393), 0i) + (_e396 * _e397));
    let _e400 = uv_10;
    let _e401 = a_6;
    f_8 = (_e400 - vec2<f32>(_e401));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_17 = 0i;
    loop {
        let _e404 = n_17;
        if (_e404 < 4i) {
            let _e406 = n_17;
            let _e408 = n_17;
            smokeStep_1 = vec2<i32>((_e406 & 1i), (_e408 >> u32(1i)));
            let _e412 = corner_1;
            let _e413 = smokeStep_1;
            let _e414 = side_1;
            texel_4 = (_e412 + (_e413 * _e414));
            let _e418 = smokeStep_1[0u];
            if (_e418 == 1i) {
                let _e421 = f_8[0u];
                local_43 = _e421;
            } else {
                let _e423 = f_8[0u];
                local_43 = (1f - _e423);
            }
            let _e425 = local_43;
            let _e427 = smokeStep_1[1u];
            if (_e427 == 1i) {
                let _e430 = f_8[1u];
                local_44 = _e430;
            } else {
                let _e432 = f_8[1u];
                local_44 = (1f - _e432);
            }
            let _e434 = local_44;
            share_2 = (_e425 * _e434);
            let _e436 = share_2;
            let _e437 = texel_4;
            let _e438 = textureLoad(localLightDataTexture, _e437, 0i);
            let _e440 = smokeNear_2;
            smokeNear_2 = (_e440 + (_e438 * _e436));
            let _e442 = share_2;
            let _e443 = texel_4;
            let _e445 = textureLoad(localLightDataTexture, (_e443 + vec2<i32>(1i, 0i)), 0i);
            let _e447 = smokeFar_2;
            smokeFar_2 = (_e447 + (_e445 * _e442));
            continue;
        } else {
            break;
        }
        continuing {
            let _e449 = n_17;
            n_17 = (_e449 + 1i);
        }
    }
    let _e451 = smokeNear_2;
    param_188 = _e451;
    let _e452 = smokeFar_2;
    param_189 = _e452;
    let _e453 = at_8;
    param_190 = _e453;
    let _e454 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_188), (&param_189), (&param_190));
    return _e454;
}

fn hash21_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e319 = (*p_11);
    a_7 = fract((_e319.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e323 = a_7;
    let _e324 = a_7;
    let _e329 = a_7;
    a_7 = (_e329 + vec3(dot(_e323, (_e324.yzx + vec3(33.33f)))));
    let _e333 = a_7[0u];
    let _e335 = a_7[1u];
    let _e338 = a_7[2u];
    return fract(((_e333 + _e335) * _e338));
}

fn noise2_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_9: vec2<f32>;
    var param_191: vec2<f32>;
    var param_192: vec2<f32>;
    var param_193: vec2<f32>;
    var param_194: vec2<f32>;

    let _e324 = (*p_12);
    q_16 = floor(_e324);
    let _e326 = (*p_12);
    f_9 = fract(_e326);
    let _e328 = f_9;
    let _e329 = f_9;
    let _e331 = f_9;
    f_9 = ((_e328 * _e329) * (vec2(3f) - (_e331 * 2f)));
    let _e336 = q_16;
    param_191 = _e336;
    let _e337 = hash21_u0028_vf2_u003b((&param_191));
    let _e338 = q_16;
    param_192 = (_e338 + vec2<f32>(1f, 0f));
    let _e340 = hash21_u0028_vf2_u003b((&param_192));
    let _e342 = f_9[0u];
    let _e344 = q_16;
    param_193 = (_e344 + vec2<f32>(0f, 1f));
    let _e346 = hash21_u0028_vf2_u003b((&param_193));
    let _e347 = q_16;
    param_194 = (_e347 + vec2<f32>(1f, 1f));
    let _e349 = hash21_u0028_vf2_u003b((&param_194));
    let _e351 = f_9[0u];
    let _e354 = f_9[1u];
    return mix(mix(_e337, _e340, _e342), mix(_e346, _e349, _e351), _e354);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_13: vec2<f32>;
    var n_18: f32;
    var param_195: vec2<f32>;
    var param_196: vec2<f32>;
    var param_197: vec2<f32>;

    let _e326 = (*xz);
    let _e327 = (*motion);
    let _e329 = (*time);
    let _e333 = (*motion)[2u];
    p_13 = ((_e326 - (_e327.xy * _e329)) / vec2(_e333));
    let _e336 = p_13;
    param_195 = _e336;
    let _e337 = noise2_u0028_vf2_u003b((&param_195));
    let _e339 = p_13;
    param_196 = ((_e339 * 2.03f) + vec2(7.1f));
    let _e343 = noise2_u0028_vf2_u003b((&param_196));
    let _e346 = p_13;
    param_197 = ((_e346 * 4.11f) + vec2(2.3f));
    let _e350 = noise2_u0028_vf2_u003b((&param_197));
    n_18 = (((0.5f * _e337) + (0.3f * _e343)) + (0.2f * _e350));
    let _e354 = (*layer_4)[2u];
    let _e358 = (*layer_4)[2u];
    let _e361 = n_18;
    return smoothstep(((1f - _e354) - 0.12f), ((1f - _e358) + 0.12f), _e361);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_14: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_4: f32;
    var depth_1: f32;
    var param_198: vec2<f32>;
    var param_199: f32;
    var param_200: vec4<f32>;
    var param_201: vec4<f32>;
    var phi_2297_: bool;
    var phi_2304_: bool;
    var phi_2311_: bool;

    phi_2297_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e330 = (*layer_5)[1u];
        phi_2297_ = (_e330 <= 0f);
    }
    let _e333 = phi_2297_;
    phi_2304_ = _e333;
    if !(_e333) {
        let _e336 = (*motion_1)[3u];
        phi_2304_ = (_e336 <= 0f);
    }
    let _e339 = phi_2304_;
    phi_2311_ = _e339;
    if !(_e339) {
        let _e342 = (*l_6)[1u];
        phi_2311_ = (_e342 <= 0.01f);
    }
    let _e345 = phi_2311_;
    if _e345 {
        return 1f;
    }
    let _e347 = (*layer_5)[0u];
    let _e349 = (*layer_5)[1u];
    let _e353 = (*p_14)[1u];
    let _e356 = (*l_6)[1u];
    t_4 = (((_e347 + (0.5f * _e349)) - _e353) / _e356);
    let _e358 = t_4;
    if (_e358 <= 0f) {
        return 1f;
    }
    let _e360 = (*p_14);
    let _e362 = (*l_6);
    let _e364 = t_4;
    param_198 = (_e360.xz + (_e362.xz * _e364));
    let _e367 = (*time_1);
    param_199 = _e367;
    let _e368 = (*layer_5);
    param_200 = _e368;
    let _e369 = (*motion_1);
    param_201 = _e369;
    let _e370 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_198), (&param_199), (&param_200), (&param_201));
    let _e372 = (*layer_5)[3u];
    let _e375 = (*layer_5)[1u];
    let _e379 = (*l_6)[1u];
    depth_1 = ((((_e370 * _e372) * _e375) * 0.6f) / _e379);
    let _e381 = depth_1;
    let _e385 = (*motion_1)[3u];
    return mix(1f, exp(-(_e381)), _e385);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_19: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_7: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var clouds: f32;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: vec4<f32>;
    var param_208: vec4<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var b_4: vec3<f32>;
    var local_45: vec3<f32>;
    var lightEnters_2: bool;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var mapped: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var local_46: f32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec2<f32>;
    var phi_2894_: bool;

    let _e359 = unnamed.sun;
    param_202 = _e359.xyz;
    param_203 = vec3<f32>(0f, 0f, 0f);
    let _e361 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_202), (&param_203));
    l_7 = _e361;
    let _e362 = world_1;
    param_204 = _e362;
    let _e363 = l_7;
    param_205 = _e363;
    let _e366 = unnamed.camera[3u];
    param_206 = _e366;
    let _e368 = unnamed_1.cloudLayer;
    param_207 = _e368;
    let _e370 = unnamed_1.cloudMotion;
    param_208 = _e370;
    let _e371 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208));
    clouds = _e371;
    let _e372 = world_1;
    let _e373 = smokeBall;
    let _e377 = smokeBall[3u];
    let _e378 = l_7;
    param_209 = ((_e372 + _e373.xyz) + (_e378 * _e377));
    let _e381 = smokeSun_u0028_vf3_u003b((&param_209));
    let _e382 = clouds;
    clouds = (_e382 * _e381);
    phi_2894_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e387 = unnamed_1.cascadeView[3u];
        phi_2894_ = (_e387 < 0.5f);
    }
    let _e390 = phi_2894_;
    if _e390 {
        let _e391 = entersSurface_u0028_();
        if _e391 {
            let _e393 = unnamed.drawLightProjection;
            let _e394 = world_1;
            let _e395 = shadowOffset;
            let _e396 = (_e394 + _e395);
            param_210 = (((_e393 * vec4<f32>(_e396.x, _e396.y, _e396.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e405 = visibility_u0028_vf3_u003b((&param_210));
            let _e406 = clouds;
            return (_e405 * _e406);
        }
        let _e408 = (*through);
        if (_e408 > 0f) {
            let _e410 = shadowCoord_1;
            let _e412 = unnamed.drawLightProjection;
            let _e413 = l_7;
            let _e414 = (*through);
            let _e415 = (_e413 * _e414);
            param_211 = (_e410 + ((_e412 * vec4<f32>(_e415.x, _e415.y, _e415.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e424 = visibility_u0028_vf3_u003b((&param_211));
            let _e425 = clouds;
            return (_e424 * _e425);
        }
        let _e427 = shadowCoord_1;
        param_212 = _e427;
        let _e428 = visibility_u0028_vf3_u003b((&param_212));
        let _e429 = clouds;
        return (_e428 * _e429);
    }
    let _e431 = (*n_19);
    let _e432 = l_7;
    if (dot(_e431, _e432) < 0f) {
        let _e435 = (*n_19);
        local_45 = -(_e435);
    } else {
        let _e437 = (*n_19);
        local_45 = _e437;
    }
    let _e438 = local_45;
    b_4 = _e438;
    let _e439 = entersSurface_u0028_();
    lightEnters_2 = _e439;
    let _e440 = lightEnters_2;
    if _e440 {
        let _e441 = world_1;
        let _e442 = shadowOffset;
        param_213 = (_e441 + _e442);
        let _e444 = l_7;
        param_214 = _e444;
        let _e445 = (*dpdx_3);
        param_215 = _e445;
        let _e446 = (*dpdy_3);
        param_216 = _e446;
        let _e447 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_213), (&param_214), (&param_215), (&param_216));
        let _e448 = clouds;
        return (_e447 * _e448);
    }
    let _e450 = (*through);
    if (_e450 > 0f) {
        let _e452 = world_1;
        let _e453 = l_7;
        let _e454 = (*through);
        param_217 = (_e452 + (_e453 * _e454));
        let _e457 = b_4;
        param_218 = _e457;
        let _e458 = (*dpdx_3);
        param_219 = _e458;
        let _e459 = (*dpdy_3);
        param_220 = _e459;
        let _e460 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_217), (&param_218), (&param_219), (&param_220));
        let _e461 = clouds;
        return (_e460 * _e461);
    }
    let _e463 = world_1;
    param_221 = _e463;
    let _e464 = b_4;
    param_222 = _e464;
    let _e465 = (*dpdx_3);
    param_223 = _e465;
    let _e466 = (*dpdy_3);
    param_224 = _e466;
    let _e467 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_221), (&param_222), (&param_223), (&param_224));
    mapped = _e467;
    let _e468 = mapped;
    if (_e468 > 0f) {
        let _e470 = mapped;
        let _e471 = world_1;
        param_225 = _e471;
        let _e472 = b_4;
        param_226 = _e472;
        let _e473 = l_7;
        param_227 = _e473;
        let _e474 = (*dpdx_3);
        param_228 = _e474;
        let _e475 = (*dpdy_3);
        param_229 = _e475;
        let _e476 = (*depthSlope_1);
        param_230 = _e476;
        let _e477 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230));
        let _e479 = clouds;
        local_46 = ((_e470 * _e477) * _e479);
    } else {
        local_46 = 0f;
    }
    let _e481 = local_46;
    return _e481;
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_231: vec2<f32>;
    var center_2: vec2<f32>;
    var param_232: vec2<f32>;
    var age: f32;
    var d_23: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_47: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e333 = layer_6;
        if (_e333 < 2i) {
            let _e335 = (*xz_1);
            let _e337 = layer_6;
            let _e340 = layer_6;
            p_15 = ((_e335 * 3.1f) + vec2<f32>((f32(_e337) * 17.3f), (f32(_e340) * 7.9f)));
            let _e345 = p_15;
            cell_3 = floor(_e345);
            let _e347 = cell_3;
            let _e348 = layer_6;
            param_231 = (_e347 + vec2((f32(_e348) * 31f)));
            let _e353 = hash21_u0028_vf2_u003b((&param_231));
            seed = _e353;
            let _e354 = cell_3;
            let _e357 = seed;
            let _e358 = cell_3;
            param_232 = (_e358 + vec2(5.7f));
            let _e361 = hash21_u0028_vf2_u003b((&param_232));
            center_2 = ((_e354 + vec2(0.25f)) + (vec2<f32>(_e357, _e361) * 0.5f));
            let _e365 = (*time_2);
            let _e367 = seed;
            age = fract(((_e365 * 1.1f) + (_e367 * 7.3f)));
            let _e371 = p_15;
            let _e372 = center_2;
            d_23 = (_e371 - _e372);
            let _e374 = d_23;
            r_3 = length(_e374);
            let _e376 = r_3;
            let _e377 = age;
            ring = (_e376 - (_e377 * 0.45f));
            let _e380 = ring;
            let _e383 = ring;
            let _e385 = ring;
            let _e390 = age;
            wave = ((sin((_e380 * 42f)) * exp(((-(_e383) * _e385) * 160f))) * (1f - _e390));
            let _e393 = r_3;
            if (_e393 > 0.0001f) {
                let _e395 = d_23;
                let _e396 = r_3;
                let _e399 = wave;
                local_47 = ((_e395 / vec2(_e396)) * _e399);
            } else {
                local_47 = vec2<f32>(0f, 0f);
            }
            let _e401 = local_47;
            let _e402 = slope_2;
            slope_2 = (_e402 + _e401);
            continue;
        } else {
            break;
        }
        continuing {
            let _e404 = layer_6;
            layer_6 = (_e404 + 1i);
        }
    }
    let _e406 = slope_2;
    return (_e406 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_20: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_233: vec3<f32>;
    var cover_2: f32;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: i32;
    var wet: f32;
    var snow: f32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_240: vec2<f32>;
    var param_241: vec2<f32>;
    var param_242: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_48: vec2<f32>;
    var param_243: vec2<f32>;
    var param_244: f32;
    var level: f32;
    var lying: f32;
    var param_245: vec2<f32>;

    let _e351 = world_1;
    param_233 = _e351;
    let _e352 = shelterCover_u0028_vf3_u003b((&param_233));
    boxes = _e352;
    let _e353 = boxes;
    let _e354 = world_1;
    param_234 = _e354;
    let _e355 = (*geometric);
    param_235 = _e355;
    param_236 = 0i;
    let _e356 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_234), (&param_235), (&param_236));
    cover_2 = max(_e353, _e356);
    let _e361 = unnamed_1.weatherData[0i][0u];
    let _e365 = unnamed_1.weatherData[1i][0u];
    let _e366 = cover_2;
    wet = mix(_e361, _e365, _e366);
    snow = 0f;
    let _e371 = unnamed_1.weatherData[0i][2u];
    let _e375 = unnamed_1.weatherData[1i][1u];
    if ((_e371 + _e375) > 0f) {
        let _e381 = unnamed_1.weatherData[0i][2u];
        let _e385 = unnamed_1.weatherData[1i][1u];
        let _e386 = boxes;
        let _e387 = world_1;
        param_237 = _e387;
        let _e388 = (*geometric);
        param_238 = _e388;
        param_239 = 1i;
        let _e389 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_237), (&param_238), (&param_239));
        snow = mix(_e381, _e385, max(_e386, _e389));
    }
    let _e395 = unnamed_1.weatherData[0i][1u];
    let _e396 = cover_2;
    puddles = (_e395 * (1f - _e396));
    let _e402 = unnamed_1.weatherData[20i][3u];
    let _e403 = cover_2;
    rings = (_e402 * (1f - _e403));
    let _e407 = (*geometric)[1u];
    up = clamp(_e407, 0f, 1f);
    let _e409 = world_1;
    let _e414 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e409.xz / vec2(max(_e414, 0.001f)));
    let _e418 = xz_2;
    param_240 = _e418;
    let _e419 = noise2_u0028_vf2_u003b((&param_240));
    let _e421 = xz_2;
    param_241 = ((_e421 * 2.7f) + vec2(3.1f));
    let _e425 = noise2_u0028_vf2_u003b((&param_241));
    let _e428 = xz_2;
    param_242 = ((_e428 * 7.3f) + vec2(1.7f));
    let _e432 = noise2_u0028_vf2_u003b((&param_242));
    pattern = (((0.62f * _e419) + (0.26f * _e425)) + (0.12f * _e432));
    let _e435 = wet;
    if (_e435 > 0f) {
        let _e437 = wet;
        let _e438 = up;
        let _e442 = pattern;
        w_1 = ((_e437 * (0.45f + (0.55f * _e438))) * (0.85f + (0.3f * _e442)));
        let _e446 = w_1;
        w_1 = clamp(_e446, 0f, 1f);
        let _e448 = w_1;
        let _e450 = (*metallic_4);
        let _e454 = (*base_7);
        (*base_7) = (_e454 * (1f - ((0.5f * _e448) * (1f - _e450))));
        let _e456 = (*roughness_9);
        let _e457 = (*roughness_9);
        let _e459 = w_1;
        (*roughness_9) = mix(_e456, min(_e457, 0.12f), _e459);
    }
    let _e461 = puddles;
    let _e463 = up;
    if ((_e461 > 0f) && (_e463 > 0.9f)) {
        let _e466 = puddles;
        let _e469 = puddles;
        let _e472 = pattern;
        let _e475 = up;
        water = (smoothstep(((1f - _e466) - 0.04f), ((1f - _e469) + 0.04f), (1f - _e472)) * smoothstep(0.9f, 0.97f, _e475));
        let _e478 = water;
        let _e480 = (*metallic_4);
        let _e484 = (*base_7);
        (*base_7) = (_e484 * (1f - ((0.35f * _e478) * (1f - _e480))));
        let _e486 = (*metallic_4);
        let _e487 = water;
        (*metallic_4) = mix(_e486, 0f, _e487);
        let _e489 = (*roughness_9);
        let _e490 = water;
        (*roughness_9) = mix(_e489, 0.02f, _e490);
        let _e492 = (*ao_2);
        let _e493 = water;
        (*ao_2) = mix(_e492, 1f, _e493);
        let _e495 = rings;
        if (_e495 > 0f) {
            let _e497 = rings;
            let _e498 = world_1;
            param_243 = _e498.xz;
            let _e502 = unnamed.camera[3u];
            param_244 = _e502;
            let _e503 = ripples_u0028_vf2_u003b_f1_u003b((&param_243), (&param_244));
            local_48 = (_e503 * _e497);
        } else {
            local_48 = vec2<f32>(0f, 0f);
        }
        let _e505 = local_48;
        slope_3 = _e505;
        let _e506 = (*n_20);
        let _e508 = slope_3[0u];
        let _e511 = slope_3[1u];
        let _e515 = water;
        (*n_20) = normalize(mix(_e506, normalize(vec3<f32>(-(_e508), 1f, -(_e511))), vec3(_e515)));
    }
    let _e519 = snow;
    if (_e519 > 0f) {
        let _e521 = up;
        level = smoothstep(0.35f, 0.8f, _e521);
        let _e523 = level;
        let _e524 = snow;
        let _e527 = snow;
        let _e530 = pattern;
        let _e533 = world_1;
        param_245 = (_e533.xz * 9.1f);
        let _e536 = noise2_u0028_vf2_u003b((&param_245));
        lying = (_e523 * smoothstep(((1f - _e524) - 0.1f), ((1f - _e527) + 0.1f), ((1f - (0.5f * _e530)) - (0.5f * _e536))));
        let _e541 = lying;
        snowCover = _e541;
        let _e542 = (*base_7);
        let _e543 = lying;
        (*base_7) = mix(_e542, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e543));
        let _e546 = (*metallic_4);
        let _e547 = lying;
        (*metallic_4) = mix(_e546, 0f, _e547);
        let _e549 = (*roughness_9);
        let _e550 = lying;
        (*roughness_9) = mix(_e549, 0.7f, _e550);
        let _e552 = (*ao_2);
        let _e553 = lying;
        (*ao_2) = mix(_e552, 1f, _e553);
        let _e555 = (*n_20);
        let _e556 = (*geometric);
        let _e557 = lying;
        (*n_20) = normalize(mix(_e555, _e556, vec3(_e557)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;

    let _e324 = coord_1;
    let _e326 = dpdx(_e324.xy);
    uvX = _e326;
    let _e327 = coord_1;
    let _e329 = dpdy(_e327.xy);
    uvY = _e329;
    let _e331 = uvX[0u];
    let _e333 = uvY[1u];
    let _e336 = uvX[1u];
    let _e338 = uvY[0u];
    det_1 = ((_e331 * _e333) - (_e336 * _e338));
    let _e341 = (*dpdy_4);
    let _e343 = uvX[0u];
    let _e345 = (*dpdx_4);
    let _e347 = uvY[0u];
    let _e350 = det_1;
    param_246 = (((_e341 * _e343) - (_e345 * _e347)) * select(1f, -1f, (_e350 < 0f)));
    param_247 = vec3<f32>(0f, 1f, 0f);
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    return _e354;
}

fn backFace_u0028_() -> bool {
    let _e317 = gl_FrontFacing_1;
    let _e319 = mapRegion_1[3u];
    return (_e317 == ((i32(_e319) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_49: vec2<f32>;

    let _e320 = mapRegion_1[1u];
    let _e322 = (*bit);
    if ((i32(_e320) & _e322) != 0i) {
        let _e325 = coord_1;
        local_49 = _e325.zw;
    } else {
        let _e327 = coord_1;
        local_49 = _e327.xy;
    }
    let _e329 = local_49;
    return _e329;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e319 = mapRegion_1[0u];
    let _e321 = (*bit_1);
    return ((i32(_e319) & _e321) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_248: i32;
    var param_249: i32;
    var flags: i32;
    var mode: i32;
    var phi_485_: bool;
    var phi_499_: bool;

    let _e323 = unnamed.baseFactor;
    let _e324 = albedo_1;
    base_8 = (_e323 * _e324);
    param_248 = 1i;
    let _e326 = hasMap_u0028_i1_u003b((&param_248));
    if _e326 {
        param_249 = 1i;
        let _e327 = mapUV_u0028_i1_u003b((&param_249));
        let _e328 = textureSample(baseMapTexture, baseMapSampler, _e327);
        let _e329 = base_8;
        base_8 = (_e329 * _e328);
    }
    let _e332 = mapRegion_1[3u];
    flags = i32(_e332);
    let _e334 = flags;
    mode = (_e334 & 3i);
    let _e336 = flags;
    let _e338 = ((_e336 & 4i) == 0i);
    phi_485_ = _e338;
    if _e338 {
        let _e339 = backFace_u0028_();
        phi_485_ = _e339;
    }
    let _e341 = phi_485_;
    if _e341 {
        discard;
    }
    let _e342 = mode;
    let _e343 = (_e342 == 1i);
    phi_499_ = _e343;
    if _e343 {
        let _e345 = base_8[3u];
        let _e347 = mapRegion_1[2u];
        phi_499_ = (_e345 < _e347);
    }
    let _e350 = phi_499_;
    if _e350 {
        discard;
    }
    let _e351 = mode;
    if (_e351 != 2i) {
        base_8[3u] = 1f;
    }
    let _e354 = base_8;
    return _e354;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_21: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_250: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_50: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;

    let _e334 = world_1;
    let _e335 = dpdx(_e334);
    dx = _e335;
    let _e336 = world_1;
    let _e337 = dpdy(_e336);
    dy = _e337;
    param_250 = 2i;
    let _e338 = mapUV_u0028_i1_u003b((&param_250));
    normalUV = _e338;
    let _e339 = normalUV;
    let _e340 = dpdx(_e339);
    uvX_1 = _e340;
    let _e341 = normalUV;
    let _e342 = dpdy(_e341);
    uvY_1 = _e342;
    let _e344 = uvX_1[0u];
    let _e346 = uvY_1[1u];
    let _e349 = uvX_1[1u];
    let _e351 = uvY_1[0u];
    det_2 = ((_e344 * _e346) - (_e349 * _e351));
    let _e354 = det_2;
    let _e355 = det_2;
    let _e357 = uvX_1;
    let _e358 = uvX_1;
    let _e361 = uvY_1;
    let _e362 = uvY_1;
    if ((_e354 * _e355) <= ((0.0000000001f * dot(_e357, _e358)) * dot(_e361, _e362))) {
        let _e366 = (*n_21);
        return _e366;
    }
    let _e367 = dx;
    let _e369 = uvY_1[1u];
    let _e371 = dy;
    let _e373 = uvX_1[1u];
    let _e376 = det_2;
    du = (((_e367 * _e369) - (_e371 * _e373)) * sign(_e376));
    let _e379 = dy;
    let _e381 = uvX_1[0u];
    let _e383 = dx;
    let _e385 = uvY_1[0u];
    let _e388 = det_2;
    dv = (((_e379 * _e381) - (_e383 * _e385)) * sign(_e388));
    let _e391 = du;
    let _e392 = (*n_21);
    let _e393 = (*n_21);
    let _e394 = du;
    tangent = (_e391 - (_e392 * dot(_e393, _e394)));
    let _e398 = tangent;
    let _e399 = tangent;
    let _e401 = du;
    let _e402 = du;
    if (dot(_e398, _e399) <= (0.0000000001f * dot(_e401, _e402))) {
        let _e406 = (*n_21);
        return _e406;
    }
    let _e407 = tangent;
    tangent = normalize(_e407);
    let _e409 = (*n_21);
    let _e410 = tangent;
    bitangent = cross(_e409, _e410);
    let _e412 = bitangent;
    let _e413 = dv;
    handedness = dot(_e412, _e413);
    let _e415 = handedness;
    let _e416 = handedness;
    let _e418 = dv;
    let _e419 = dv;
    if ((_e415 * _e416) <= (0.0000000001f * dot(_e418, _e419))) {
        let _e423 = (*n_21);
        return _e423;
    }
    let _e424 = (*sampleRGB);
    local_50 = ((_e424 * 2f) - vec3(1f));
    let _e430 = unnamed.emissionNormal[3u];
    let _e431 = local_50;
    let _e433 = (_e431.xy * _e430);
    local_50[0u] = _e433.x;
    local_50[1u] = _e433.y;
    let _e438 = tangent;
    let _e440 = local_50[0u];
    let _e442 = bitangent;
    let _e443 = handedness;
    let _e447 = local_50[1u];
    let _e450 = (*n_21);
    let _e452 = local_50[2u];
    param_251 = (((_e438 * _e440) + ((_e442 * sign(_e443)) * _e447)) + (_e450 * _e452));
    let _e455 = (*n_21);
    param_252 = _e455;
    let _e456 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
    return _e456;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_22: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_255: i32;
    var encoded: vec3<f32>;
    var param_256: i32;
    var xy: vec2<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: i32;
    var param_260: i32;
    var param_261: i32;
    var param_262: i32;
    var param_263: i32;
    var param_264: i32;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_51: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: f32;
    var param_273: f32;
    var param_274: f32;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var transmittedFraction: f32;
    var local_52: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var l_8: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var local_53: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var local_54: f32;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec2<f32>;
    var param_293: f32;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: f32;
    var param_301: vec3<f32>;
    var param_302: f32;
    var param_303: f32;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: f32;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: f32;
    var param_313: f32;
    var param_314: f32;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var first_3: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_55: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_318: i32;
    var entry_1: vec2<f32>;
    var local_56: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_8: i32;
    var param_319: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_320: i32;
    var intensity_1: vec4<f32>;
    var param_321: i32;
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
    var param_322: i32;
    var param_323: i32;
    var param_324: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_325: i32;
    var settings_1: vec4<f32>;
    var param_326: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_327: f32;
    var param_328: bool;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: f32;
    var param_332: f32;
    var param_333: i32;
    var param_334: i32;
    var param_335: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_339: f32;
    var param_340: f32;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: f32;
    var param_344: f32;
    var param_345: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: f32;
    var param_359: vec3<f32>;
    var param_360: f32;
    var param_361: f32;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: f32;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: f32;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_57: f32;
    var reflection_2: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: f32;
    var param_378: f32;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var param_385: f32;
    var param_386: f32;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: f32;
    var param_393: vec3<f32>;
    var view_1: i32;
    var param_394: i32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: f32;
    var param_398: vec3<f32>;
    var param_399: vec3<f32>;
    var param_400: vec3<f32>;
    var param_401: f32;
    var radiance: vec3<f32>;
    var param_402: vec3<f32>;
    var fresnelLoss: f32;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: f32;
    var param_406: vec3<f32>;
    var phi_8092_: bool;
    var phi_8169_: bool;
    var phi_8279_: bool;
    var phi_8287_: bool;
    var phi_8299_: bool;
    var phi_8314_: bool;

    let _e560 = unnamed.emissionNormal;
    emission = _e560.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e562 = surfaceNormal_1;
    param_253 = _e562;
    param_254 = vec3<f32>(0f, 1f, 0f);
    let _e563 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
    n_22 = _e563;
    let _e564 = world_1;
    let _e565 = dpdx(_e564);
    dpdx_5 = _e565;
    let _e566 = world_1;
    let _e567 = dpdy(_e566);
    dpdy_5 = _e567;
    let _e569 = gl_FragCoord_1[2u];
    let _e570 = dpdx(_e569);
    let _e572 = gl_FragCoord_1[2u];
    let _e573 = dpdy(_e572);
    depthSlope_2 = vec2<f32>(_e570, _e573);
    param_255 = 2i;
    let _e575 = hasMap_u0028_i1_u003b((&param_255));
    if _e575 {
        param_256 = 2i;
        let _e576 = mapUV_u0028_i1_u003b((&param_256));
        let _e577 = textureSample(normalMapTexture, normalMapSampler, _e576);
        encoded = _e577.xyz;
        let _e580 = mapRegion_1[3u];
        if ((i32(_e580) & 16i) != 0i) {
            let _e584 = encoded;
            xy = ((_e584.xy * 2f) - vec2(1f));
            let _e589 = xy;
            let _e590 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e589, _e590))))));
        }
        let _e598 = n_22;
        param_257 = _e598;
        let _e599 = encoded;
        param_258 = _e599;
        let _e600 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_257), (&param_258));
        n_22 = _e600;
    }
    param_259 = 4i;
    let _e601 = hasMap_u0028_i1_u003b((&param_259));
    if _e601 {
        param_260 = 4i;
        let _e602 = mapUV_u0028_i1_u003b((&param_260));
        let _e603 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e602);
        let _e604 = _e603.yz;
        orm[1u] = _e604.x;
        orm[2u] = _e604.y;
    }
    param_261 = 8i;
    let _e609 = hasMap_u0028_i1_u003b((&param_261));
    if _e609 {
        param_262 = 8i;
        let _e610 = mapUV_u0028_i1_u003b((&param_262));
        let _e611 = textureSample(occlusionMapTexture, occlusionMapSampler, _e610);
        orm[0u] = _e611.x;
    }
    param_263 = 16i;
    let _e614 = hasMap_u0028_i1_u003b((&param_263));
    if _e614 {
        param_264 = 16i;
        let _e615 = mapUV_u0028_i1_u003b((&param_264));
        let _e616 = textureSample(emissiveMapTexture, emissiveMapSampler, _e615);
        let _e618 = emission;
        emission = (_e618 * _e616.xyz);
    }
    let _e620 = mappedBase_u0028_();
    base_9 = _e620;
    let _e621 = backFace_u0028_();
    if _e621 {
        let _e622 = n_22;
        n_22 = -(_e622);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e626 = unnamed.drawFiber[3u];
    isStrand = (_e626 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e628 = isStrand;
    if _e628 {
        let _e631 = unnamed.drawFiber[3u];
        if (_e631 > 1.5f) {
            let _e633 = surfaceNormal_1;
            param_265 = _e633;
            param_266 = vec3<f32>(0f, 1f, 0f);
            let _e634 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_265), (&param_266));
            local_51 = _e634;
        } else {
            let _e635 = dpdx_5;
            param_267 = _e635;
            let _e636 = dpdy_5;
            param_268 = _e636;
            let _e637 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
            local_51 = _e637;
        }
        let _e638 = local_51;
        strand = _e638;
    }
    let _e640 = unnamed.drawScatter;
    scatter_2 = _e640.xyz;
    let _e643 = metalRoughOcclusion[0u];
    let _e645 = orm[2u];
    metallic_5 = clamp((_e643 * _e645), 0f, 1f);
    let _e649 = metalRoughOcclusion[1u];
    let _e651 = orm[1u];
    roughness_10 = clamp((_e649 * _e651), 0.045f, 1f);
    let _e655 = orm[0u];
    let _e657 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e655, _e657);
    let _e660 = unnamed.drawThin;
    thin = _e660.xyz;
    let _e665 = unnamed_1.weatherData[1i][3u];
    let _e666 = (_e665 > 0f);
    phi_8092_ = _e666;
    if !(_e666) {
        let _e670 = unnamed_1.weatherData[0i];
        let _e673 = unnamed_1.weatherData[0i];
        let _e678 = unnamed_1.weatherData[1i][0u];
        let _e683 = unnamed_1.weatherData[1i][1u];
        phi_8092_ = (((dot(_e670, _e673) + _e678) + _e683) > 0f);
    }
    let _e687 = phi_8092_;
    weather = _e687;
    if NO_WEATHER {
        weather = false;
    }
    let _e688 = weather;
    if _e688 {
        let _e689 = base_9;
        b_5 = _e689.xyz;
        let _e691 = surfaceNormal_1;
        param_269 = _e691;
        param_270 = vec3<f32>(0f, 1f, 0f);
        let _e692 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_269), (&param_270));
        let _e693 = b_5;
        param_271 = _e693;
        let _e694 = metallic_5;
        param_272 = _e694;
        let _e695 = roughness_10;
        param_273 = _e695;
        let _e696 = ao_3;
        param_274 = _e696;
        let _e697 = n_22;
        param_275 = _e697;
        param_276 = _e692;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276));
        let _e698 = param_271;
        b_5 = _e698;
        let _e699 = param_272;
        metallic_5 = _e699;
        let _e700 = param_273;
        roughness_10 = _e700;
        let _e701 = param_274;
        ao_3 = _e701;
        let _e702 = param_275;
        n_22 = _e702;
        let _e703 = b_5;
        base_9[0u] = _e703.x;
        base_9[1u] = _e703.y;
        base_9[2u] = _e703.z;
    }
    let _e713 = unnamed_1.localLights[2i][3u];
    if (_e713 > 0.5f) {
        let _e716 = metalRoughOcclusion[3u];
        let _e718 = metallic_5;
        local_52 = (clamp(_e716, 0f, 1f) * (1f - _e718));
    } else {
        local_52 = 0f;
    }
    let _e721 = local_52;
    transmittedFraction = _e721;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e722 = base_9;
    let _e724 = transmittedFraction;
    shadedBase = (_e722.xyz * (1f - _e724));
    let _e727 = metallic_5;
    let _e729 = snowCover;
    let _e732 = scatter_2;
    scatter_2 = (_e732 * ((1f - _e727) * (1f - _e729)));
    let _e736 = unnamed.drawScatter[3u];
    let _e737 = (_e736 > 0f);
    phi_8169_ = _e737;
    if _e737 {
        let _e738 = scatter_2;
        phi_8169_ = any((_e738 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e742 = phi_8169_;
    isSoft = _e742;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e743 = surfaceNormal_1;
    param_277 = _e743;
    let _e744 = n_22;
    param_278 = _e744;
    let _e745 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_277), (&param_278));
    smoothNormal_1 = _e745;
    let _e746 = backFace_u0028_();
    if _e746 {
        let _e747 = smoothNormal_1;
        smoothNormal_1 = -(_e747);
    }
    let _e749 = snowCover;
    if (_e749 > 0.5f) {
        isStrand = false;
    }
    let _e751 = isSoft;
    if _e751 {
        let _e754 = unnamed.drawScatter[3u];
        lightDepth = _e754;
        let _e755 = smoothNormal_1;
        let _e758 = unnamed.drawScatter[3u];
        shadowOffset = (_e755 * _e758);
    }
    let _e760 = isStrand;
    if _e760 {
        isSoft = false;
        let _e763 = unnamed.drawFiber[2u];
        lightDepth = _e763;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e764 = metallic_5;
    let _e766 = snowCover;
    let _e769 = thin;
    thin = (_e769 * ((1f - _e764) * (1f - _e766)));
    let _e771 = thin;
    translucent = any((_e771 > vec3<f32>(0f, 0f, 0f)));
    let _e774 = shadedBase;
    let _e775 = thin;
    let _e780 = shadedBase;
    shadedBase = (_e780 / max(vec3<f32>(1f, 1f, 1f), (_e774 * (vec3(1f) + _e775))));
    let _e782 = shadedBase;
    let _e783 = thin;
    farBase = (_e782 * _e783);
    let _e786 = unnamed.camera;
    let _e788 = world_1;
    param_279 = (_e786.xyz - _e788);
    let _e790 = n_22;
    param_280 = _e790;
    let _e791 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
    v_13 = _e791;
    let _e793 = unnamed.sun;
    param_281 = _e793.xyz;
    param_282 = vec3<f32>(0f, 0f, 0f);
    let _e795 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_281), (&param_282));
    l_8 = _e795;
    let _e796 = isStrand;
    if _e796 {
        let _e799 = unnamed.drawFiber[3u];
        if (_e799 > 1.5f) {
            let _e801 = strand;
            let _e802 = v_13;
            param_283 = (_e801 + (_e802 * 0.5f));
            let _e805 = strand;
            param_284 = _e805;
            let _e806 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_283), (&param_284));
            local_53 = _e806;
        } else {
            let _e807 = v_13;
            let _e808 = strand;
            let _e809 = v_13;
            let _e810 = strand;
            param_285 = (_e807 - (_e808 * dot(_e809, _e810)));
            let _e814 = n_22;
            param_286 = _e814;
            let _e815 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_285), (&param_286));
            local_53 = _e815;
        }
        let _e816 = local_53;
        n_22 = _e816;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8279_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e820 = unnamed_1.cascadeView[3u];
        phi_8279_ = (_e820 < 0.5f);
    }
    let _e823 = phi_8279_;
    phi_8287_ = _e823;
    if !(_e823) {
        let _e825 = n_22;
        let _e826 = l_8;
        phi_8287_ = (dot(_e825, _e826) > 0f);
    }
    let _e830 = phi_8287_;
    let _e831 = translucent;
    let _e833 = isSoft;
    let _e835 = isStrand;
    let _e836 = (((_e830 || _e831) || _e833) || _e835);
    phi_8299_ = _e836;
    if !(_e836) {
        let _e838 = debugView_u0028_();
        phi_8299_ = (_e838 == 9i);
    }
    let _e841 = phi_8299_;
    if _e841 {
        let _e842 = surfaceNormal_1;
        param_287 = _e842;
        let _e843 = n_22;
        param_288 = _e843;
        let _e844 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_287), (&param_288));
        let _e845 = translucent;
        phi_8314_ = _e845;
        if _e845 {
            let _e846 = n_22;
            let _e847 = l_8;
            phi_8314_ = (dot(_e846, _e847) < 0f);
        }
        let _e851 = phi_8314_;
        if _e851 {
            let _e854 = unnamed.drawThin[3u];
            local_54 = _e854;
        } else {
            local_54 = 0f;
        }
        param_289 = _e844;
        let _e855 = dpdx_5;
        param_290 = _e855;
        let _e856 = dpdy_5;
        param_291 = _e856;
        let _e857 = depthSlope_2;
        param_292 = _e857;
        let _e858 = local_54;
        param_293 = _e858;
        let _e859 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_289), (&param_290), (&param_291), (&param_292), (&param_293));
        shadow_3 = _e859;
        let _e860 = shadow_3;
        if (_e860 > 0f) {
            let _e862 = isStrand;
            if _e862 {
                let _e863 = shadedBase;
                param_294 = _e863;
                let _e864 = roughness_10;
                param_295 = _e864;
                param_296 = 1f;
                let _e865 = strand;
                param_297 = _e865;
                let _e866 = v_13;
                param_298 = _e866;
                let _e867 = l_8;
                param_299 = _e867;
                let _e868 = shadow_3;
                param_300 = _e868;
                let _e869 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299), (&param_300));
                direct_1 = _e869;
            } else {
                let _e870 = isSoft;
                if _e870 {
                    let _e871 = shadedBase;
                    param_301 = _e871;
                    let _e872 = roughness_10;
                    param_302 = _e872;
                    param_303 = 1f;
                    let _e873 = scatter_2;
                    param_304 = _e873;
                    let _e874 = n_22;
                    param_305 = _e874;
                    let _e875 = smoothNormal_1;
                    param_306 = _e875;
                    let _e876 = v_13;
                    param_307 = _e876;
                    let _e877 = l_8;
                    param_308 = _e877;
                    let _e878 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_301), (&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307), (&param_308));
                    let _e879 = shadow_3;
                    param_309 = _e879;
                    let _e880 = scatter_2;
                    param_310 = _e880;
                    let _e881 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_309), (&param_310));
                    let _e882 = shadow_3;
                    direct_1 = (_e878 * (_e881 / vec3(_e882)));
                } else {
                    let _e886 = shadedBase;
                    param_311 = _e886;
                    let _e887 = metallic_5;
                    param_312 = _e887;
                    let _e888 = roughness_10;
                    param_313 = _e888;
                    param_314 = 1f;
                    let _e889 = n_22;
                    param_315 = _e889;
                    let _e890 = v_13;
                    param_316 = _e890;
                    let _e891 = l_8;
                    param_317 = _e891;
                    let _e892 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316), (&param_317));
                    direct_1 = _e892;
                }
            }
            let _e893 = translucent;
            if _e893 {
                let _e894 = farBase;
                let _e895 = n_22;
                let _e896 = l_8;
                let _e902 = direct_1;
                direct_1 = (_e902 + (_e894 * (0.96f * max(-(dot(_e895, _e896)), 0f))));
            }
            let _e906 = unnamed_1.skyLight[0i];
            let _e908 = shadow_3;
            let _e910 = direct_1;
            direct_1 = (_e910 * (_e906.xyz * _e908));
        }
    }
    first_3 = 0i;
    count_5 = 0i;
    let _e915 = unnamed_1.localLights[0i][0u];
    clustered = (_e915 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e917 = clustered;
    if _e917 {
        let _e920 = unnamed_1.localLights[1i];
        grid_3 = _e920;
        let _e923 = unnamed_1.localLights[2i];
        slices = _e923;
        let _e924 = screenPosition;
        let _e927 = screenPosition[2u];
        ndc_6 = (_e924.xy / vec2(_e927));
        let _e930 = ndc_6;
        let _e934 = grid_3;
        let _e938 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e930 * 0.5f) + vec2(0.5f)) * _e934.xy)), vec2<f32>(0f, 0f), (_e938.xy - vec2(1f))));
        let _e944 = world_1;
        let _e946 = unnamed.camera;
        range_3 = length((_e944 - _e946.xyz));
        let _e950 = range_3;
        let _e952 = slices[0u];
        if (_e950 <= _e952) {
            local_55 = 0i;
        } else {
            let _e954 = range_3;
            let _e956 = slices[0u];
            let _e960 = slices[1u];
            local_55 = i32(floor((log((_e954 / _e956)) * _e960)));
        }
        let _e964 = local_55;
        slice = _e964;
        let _e965 = slice;
        let _e967 = grid_3[2u];
        if (_e965 < i32(_e967)) {
            let _e970 = slice;
            let _e972 = grid_3[1u];
            let _e976 = tile_3[1u];
            let _e979 = grid_3[0u];
            let _e983 = tile_3[0u];
            cluster = ((((_e970 * i32(_e972)) + _e976) * i32(_e979)) + _e983);
            let _e986 = grid_3[3u];
            let _e988 = cluster;
            param_318 = (i32(_e986) + (_e988 / 2i));
            let _e991 = lightTexel_u0028_i1_u003b((&param_318));
            ranges = _e991;
            let _e992 = cluster;
            if ((_e992 & 1i) == 0i) {
                let _e995 = ranges;
                local_56 = _e995.xy;
            } else {
                let _e997 = ranges;
                local_56 = _e997.zw;
            }
            let _e999 = local_56;
            entry_1 = _e999;
            let _e1001 = entry_1[0u];
            first_3 = i32(_e1001);
            let _e1004 = entry_1[1u];
            count_5 = i32(_e1004);
        }
    }
    k_4 = 0i;
    loop {
        let _e1006 = k_4;
        let _e1007 = count_5;
        if (_e1006 < _e1007) {
            let _e1009 = first_3;
            let _e1010 = k_4;
            item = (_e1009 + _e1010);
            let _e1015 = unnamed_1.localLights[2i][2u];
            let _e1017 = item;
            param_319 = (i32(_e1015) + (_e1017 / 4i));
            let _e1020 = lightTexel_u0028_i1_u003b((&param_319));
            let _e1021 = item;
            let _e1022 = (_e1021 & 3i);
            i_8 = i32(select(select(select(_e1020[0i], _e1020[1i], (1i == _e1022)), _e1020[2i], (2i == _e1022)), _e1020[3i], (3i == _e1022)));
            let _e1038 = i_8;
            offset_14 = (4i * _e1038);
            let _e1040 = offset_14;
            param_320 = _e1040;
            let _e1041 = lightTexel_u0028_i1_u003b((&param_320));
            source = _e1041;
            let _e1042 = offset_14;
            param_321 = (_e1042 + 1i);
            let _e1044 = lightTexel_u0028_i1_u003b((&param_321));
            intensity_1 = _e1044;
            let _e1045 = intensity_1;
            if !(any((_e1045.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1050 = source;
            let _e1052 = world_1;
            delta_1 = (_e1050.xyz - _e1052);
            let _e1054 = delta_1;
            let _e1055 = delta_1;
            d2_ = dot(_e1054, _e1055);
            let _e1058 = source[3u];
            let _e1060 = source[3u];
            r2_ = (_e1058 * _e1060);
            let _e1062 = d2_;
            let _e1064 = d2_;
            let _e1065 = r2_;
            if ((_e1062 <= 0.00000000000000000001f) || (_e1064 >= _e1065)) {
                continue;
            }
            let _e1068 = delta_1;
            let _e1069 = d2_;
            toward = (_e1068 * inverseSqrt(_e1069));
            let _e1073 = intensity_1[3u];
            spot_1 = (_e1073 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1076 = intensity_1[3u];
            if (abs((_e1076 - 0.5f)) > 1f) {
                let _e1083 = unnamed_1.localLights[1i][3u];
                let _e1085 = i_8;
                let _e1089 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1083) + (3i * (_e1085 - i32(_e1089))));
                let _e1094 = moreAt;
                param_322 = _e1094;
                let _e1095 = lightTexel_u0028_i1_u003b((&param_322));
                lampMore = _e1095;
                let _e1097 = lampMore[0u];
                let _e1101 = unnamed.drawLayers[0u];
                if ((i32(_e1097) & i32(_e1101)) == 0i) {
                    continue;
                }
                let _e1106 = lampMore[2u];
                isArea = (_e1106 > 0f);
                let _e1108 = isArea;
                if _e1108 {
                    spot_1 = false;
                    let _e1109 = moreAt;
                    param_323 = (_e1109 + 1i);
                    let _e1111 = lightTexel_u0028_i1_u003b((&param_323));
                    areaSide_2 = _e1111;
                    let _e1112 = moreAt;
                    param_324 = (_e1112 + 2i);
                    let _e1114 = lightTexel_u0028_i1_u003b((&param_324));
                    areaRise_2 = _e1114;
                }
            }
            let _e1115 = translucent;
            let _e1116 = isSoft;
            let _e1118 = isStrand;
            litThrough = ((_e1115 || _e1116) || _e1118);
            let _e1120 = n_22;
            let _e1121 = toward;
            let _e1124 = litThrough;
            let _e1127 = isArea;
            if (((dot(_e1120, _e1121) <= 0f) && !(_e1124)) && !(_e1127)) {
                continue;
            }
            let _e1130 = d2_;
            let _e1131 = r2_;
            ratio = (_e1130 / _e1131);
            let _e1133 = ratio;
            let _e1134 = ratio;
            cutoff = max(0f, (1f - (_e1133 * _e1134)));
            let _e1138 = cutoff;
            let _e1139 = cutoff;
            let _e1141 = d2_;
            attenuation = ((_e1138 * _e1139) / max(_e1141, 0.0001f));
            let _e1145 = lampMore[1u];
            if (_e1145 != 0f) {
                let _e1147 = d2_;
                let _e1150 = lampMore[1u];
                let _e1152 = attenuation;
                attenuation = (_e1152 * pow(max(_e1147, 0.0001f), _e1150));
            }
            let _e1154 = offset_14;
            param_325 = (_e1154 + 2i);
            let _e1156 = lightTexel_u0028_i1_u003b((&param_325));
            cone = _e1156;
            let _e1157 = offset_14;
            param_326 = (_e1157 + 3i);
            let _e1159 = lightTexel_u0028_i1_u003b((&param_326));
            settings_1 = _e1159;
            shadowSpread_1 = 1f;
            let _e1160 = spot_1;
            if _e1160 {
                let _e1161 = cone;
                let _e1163 = toward;
                angle = dot(_e1161.xyz, -(_e1163));
                let _e1166 = angle;
                let _e1168 = cone[3u];
                if (_e1166 <= _e1168) {
                    continue;
                }
                let _e1171 = settings_1[0u];
                let _e1173 = cone[3u];
                if (_e1171 > _e1173) {
                    let _e1176 = cone[3u];
                    let _e1178 = settings_1[0u];
                    let _e1179 = angle;
                    let _e1181 = attenuation;
                    attenuation = (_e1181 * smoothstep(_e1176, _e1178, _e1179));
                }
                let _e1184 = cone[3u];
                let _e1186 = cone[3u];
                let _e1192 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1184 * _e1186)))) / max(0.001f, _e1192));
                let _e1195 = shadowSpread_1;
                if (_e1195 > 1f) {
                    let _e1197 = shadowSpread_1;
                    let _e1198 = angle;
                    shadowSpread_1 = max(1f, (_e1197 * _e1198));
                }
            }
            seen_1 = 1f;
            let _e1202 = settings_1[1u];
            if (_e1202 > 0.5f) {
                let _e1204 = d2_;
                let _e1207 = settings_1[1u];
                param_327 = _e1207;
                let _e1208 = spot_1;
                param_328 = _e1208;
                let _e1209 = source;
                param_329 = _e1209.xyz;
                let _e1211 = toward;
                param_330 = _e1211;
                param_331 = sqrt(_e1204);
                let _e1212 = shadowSpread_1;
                param_332 = _e1212;
                let _e1213 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                seen_1 = _e1213;
            }
            let _e1215 = lampMore[3u];
            if (_e1215 > 0.5f) {
                let _e1218 = lampMore[3u];
                let _e1221 = world_1;
                let _e1222 = smokeBall;
                let _e1226 = smokeBall[3u];
                let _e1227 = toward;
                let _e1230 = source;
                let _e1233 = i_8;
                param_333 = _e1233;
                param_334 = (i32(_e1218) - 1i);
                param_335 = (((_e1221 + _e1222.xyz) + (_e1227 * _e1226)) - _e1230.xyz);
                let _e1234 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_333), (&param_334), (&param_335));
                let _e1235 = seen_1;
                seen_1 = (_e1235 * _e1234);
            }
            let _e1237 = seen_1;
            let _e1238 = attenuation;
            attenuation = (_e1238 * _e1237);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1240 = isArea;
            if _e1240 {
                let _e1241 = cone;
                let _e1243 = toward;
                if (dot(_e1241.xyz, _e1243) >= 0f) {
                    continue;
                }
                let _e1246 = delta_1;
                param_336 = _e1246;
                let _e1247 = areaSide_2;
                param_337 = _e1247.xyz;
                let _e1249 = areaRise_2;
                param_338 = _e1249.xyz;
                let _e1251 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_336), (&param_337), (&param_338));
                areaArriving = _e1251;
                let _e1252 = areaArriving;
                solidAngle_1 = length(_e1252);
                let _e1254 = solidAngle_1;
                if (_e1254 <= 0.000000001f) {
                    continue;
                }
                let _e1256 = areaArriving;
                let _e1257 = solidAngle_1;
                toward = (_e1256 / vec3(_e1257));
                let _e1260 = d2_;
                let _e1262 = solidAngle_1;
                let _e1265 = lampMore[2u];
                let _e1267 = attenuation;
                attenuation = (_e1267 * ((max(_e1260, 0.0001f) * _e1262) / _e1265));
                let _e1269 = n_22;
                let _e1270 = toward;
                areaUpright = dot(_e1269, _e1270);
                let _e1272 = litThrough;
                if !(_e1272) {
                    let _e1274 = solidAngle_1;
                    let _e1276 = areaUpright;
                    param_339 = _e1276;
                    param_340 = (_e1274 / 3.1415927f);
                    let _e1277 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_339), (&param_340));
                    areaRisen = _e1277;
                    let _e1278 = shadedBase;
                    param_341 = _e1278;
                    let _e1279 = metallic_5;
                    param_342 = _e1279;
                    let _e1280 = roughness_10;
                    param_343 = _e1280;
                    let _e1282 = settings_1[3u];
                    param_344 = _e1282;
                    let _e1283 = n_22;
                    param_345 = _e1283;
                    let _e1284 = v_13;
                    param_346 = _e1284;
                    let _e1285 = delta_1;
                    param_347 = _e1285;
                    let _e1286 = areaSide_2;
                    param_348 = _e1286.xyz;
                    let _e1288 = areaRise_2;
                    param_349 = _e1288.xyz;
                    let _e1290 = cone;
                    param_350 = _e1290.xyz;
                    let _e1292 = solidAngle_1;
                    param_351 = _e1292;
                    let _e1293 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351));
                    lampHighlight = _e1293;
                    let _e1294 = toward;
                    let _e1295 = n_22;
                    let _e1296 = areaUpright;
                    areaLeaning = (_e1294 - (_e1295 * _e1296));
                    let _e1299 = areaLeaning;
                    areaTilt = length(_e1299);
                    let _e1301 = areaTilt;
                    if (_e1301 > 0.00001f) {
                        let _e1303 = n_22;
                        let _e1304 = areaRisen;
                        let _e1306 = areaLeaning;
                        let _e1307 = areaRisen;
                        let _e1308 = areaRisen;
                        let _e1313 = areaTilt;
                        toward = ((_e1303 * _e1304) + (_e1306 * (sqrt(max(0f, (1f - (_e1307 * _e1308)))) / _e1313)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1318 = isStrand;
            if _e1318 {
                let _e1319 = shadedBase;
                param_352 = _e1319;
                let _e1320 = roughness_10;
                param_353 = _e1320;
                let _e1322 = settings_1[3u];
                param_354 = _e1322;
                let _e1323 = strand;
                param_355 = _e1323;
                let _e1324 = v_13;
                param_356 = _e1324;
                let _e1325 = toward;
                param_357 = _e1325;
                let _e1326 = seen_1;
                param_358 = _e1326;
                let _e1327 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_352), (&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358));
                reflected = _e1327;
            } else {
                let _e1328 = isSoft;
                if _e1328 {
                    let _e1329 = shadedBase;
                    param_359 = _e1329;
                    let _e1330 = roughness_10;
                    param_360 = _e1330;
                    let _e1332 = settings_1[3u];
                    param_361 = _e1332;
                    let _e1333 = scatter_2;
                    param_362 = _e1333;
                    let _e1334 = n_22;
                    param_363 = _e1334;
                    let _e1335 = smoothNormal_1;
                    param_364 = _e1335;
                    let _e1336 = v_13;
                    param_365 = _e1336;
                    let _e1337 = toward;
                    param_366 = _e1337;
                    let _e1338 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366));
                    let _e1339 = seen_1;
                    param_367 = _e1339;
                    let _e1340 = scatter_2;
                    param_368 = _e1340;
                    let _e1341 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_367), (&param_368));
                    let _e1342 = seen_1;
                    reflected = (_e1338 * (_e1341 / vec3(max(_e1342, 0.00001f))));
                } else {
                    let _e1347 = shadedBase;
                    param_369 = _e1347;
                    let _e1348 = metallic_5;
                    param_370 = _e1348;
                    let _e1349 = roughness_10;
                    param_371 = _e1349;
                    let _e1351 = settings_1[3u];
                    param_372 = _e1351;
                    let _e1352 = n_22;
                    param_373 = _e1352;
                    let _e1353 = v_13;
                    param_374 = _e1353;
                    let _e1354 = toward;
                    param_375 = _e1354;
                    let _e1355 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
                    reflected = _e1355;
                }
            }
            let _e1356 = lampHighlight;
            let _e1357 = reflected;
            reflected = (_e1357 + _e1356);
            let _e1359 = translucent;
            if _e1359 {
                let _e1360 = farBase;
                let _e1361 = n_22;
                let _e1362 = toward;
                let _e1368 = reflected;
                reflected = (_e1368 + (_e1360 * (0.96f * max(-(dot(_e1361, _e1362)), 0f))));
            }
            let _e1370 = reflected;
            let _e1371 = intensity_1;
            let _e1374 = attenuation;
            let _e1377 = direct_1;
            direct_1 = (_e1377 + ((_e1370 * _e1371.xyz) * (_e1374 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1379 = k_4;
            k_4 = (_e1379 + 1i);
        }
    }
    let _e1381 = isStrand;
    if _e1381 {
        let _e1382 = roughness_10;
        local_57 = max(_e1382, 0.8f);
    } else {
        let _e1384 = roughness_10;
        local_57 = _e1384;
    }
    let _e1385 = shadedBase;
    param_376 = _e1385;
    let _e1386 = metallic_5;
    param_377 = _e1386;
    let _e1387 = local_57;
    param_378 = _e1387;
    let _e1388 = ao_3;
    param_379 = _e1388;
    let _e1389 = n_22;
    param_380 = _e1389;
    let _e1390 = v_13;
    param_381 = _e1390;
    let _e1391 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382));
    let _e1392 = param_382;
    reflection_2 = _e1392;
    ambient_1 = _e1391;
    let _e1393 = translucent;
    if _e1393 {
        let _e1394 = n_22;
        let _e1396 = farBase;
        param_383 = _e1396;
        param_384 = 0f;
        param_385 = 1f;
        let _e1397 = ao_3;
        param_386 = _e1397;
        param_387 = -(_e1394);
        let _e1398 = v_13;
        param_388 = _e1398;
        let _e1399 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389));
        let _e1400 = param_389;
        mirrored = _e1400;
        behind_1 = _e1399;
        let _e1401 = behind_1;
        let _e1402 = mirrored;
        let _e1404 = ambient_1;
        ambient_1 = (_e1404 + (_e1401 - _e1402));
    }
    let _e1406 = shadedBase;
    param_390 = _e1406;
    let _e1407 = metallic_5;
    param_391 = _e1407;
    let _e1408 = ao_3;
    param_392 = _e1408;
    let _e1409 = n_22;
    param_393 = _e1409;
    let _e1410 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_390), (&param_391), (&param_392), (&param_393));
    flash_1 = _e1410;
    let _e1411 = debugView_u0028_();
    view_1 = _e1411;
    let _e1412 = view_1;
    if (_e1412 != 0i) {
        let _e1414 = direct_1;
        let _e1415 = flash_1;
        let _e1419 = unnamed.sun[3u];
        let _e1421 = ambient_1;
        let _e1422 = reflection_2;
        let _e1426 = unnamed.sun[3u];
        let _e1428 = reflection_2;
        let _e1431 = unnamed.sun[3u];
        let _e1433 = view_1;
        param_394 = _e1433;
        let _e1434 = base_9;
        param_395 = _e1434.xyz;
        let _e1436 = n_22;
        param_396 = _e1436;
        let _e1437 = roughness_10;
        param_397 = _e1437;
        param_398 = ((_e1414 + _e1415) * _e1419);
        param_399 = ((_e1421 - _e1422) * _e1426);
        param_400 = (_e1428 * _e1431);
        let _e1438 = shadow_3;
        param_401 = _e1438;
        let _e1439 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399), (&param_400), (&param_401));
        return _e1439;
    }
    let _e1440 = flash_1;
    let _e1441 = ambient_1;
    ambient_1 = (_e1441 + _e1440);
    let _e1443 = direct_1;
    let _e1444 = ambient_1;
    let _e1446 = emission;
    param_402 = ((_e1443 + _e1444) + _e1446);
    let _e1448 = applyHaze_u0028_vf3_u003b((&param_402));
    let _e1451 = unnamed.sun[3u];
    radiance = (_e1448 * _e1451);
    let _e1453 = transmittedFraction;
    if (_e1453 > 0f) {
        let _e1455 = n_22;
        let _e1456 = v_13;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1455, _e1456), 0f, 1f)), 5f)));
        let _e1463 = n_22;
        param_403 = _e1463;
        let _e1464 = v_13;
        param_404 = _e1464;
        let _e1465 = roughness_10;
        param_405 = _e1465;
        let _e1466 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_403), (&param_404), (&param_405));
        let _e1467 = base_9;
        let _e1470 = transmittedFraction;
        let _e1471 = fresnelLoss;
        let _e1475 = radiance;
        radiance = (_e1475 + ((_e1466 * _e1467.xyz) * (_e1470 * (1f - _e1471))));
    }
    let _e1478 = surfaceMode[1u];
    if (_e1478 > 0.5f) {
        let _e1480 = radiance;
        let _e1483 = clamp(_e1480, vec3(0f), vec3(65504f));
        let _e1485 = base_9[3u];
        return vec4<f32>(_e1483.x, _e1483.y, _e1483.z, _e1485);
    }
    let _e1490 = radiance;
    param_406 = _e1490;
    let _e1491 = linearToSrgb_u0028_vf3_u003b((&param_406));
    let _e1493 = base_9[3u];
    return vec4<f32>(_e1491.x, _e1491.y, _e1491.z, _e1493);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e317 = gl_FragCoord_1;
    let _e320 = unnamed.pixelToNdc;
    let _e324 = unnamed.pixelToNdc;
    let _e326 = ((_e317.xy * _e320.xy) + _e324.zw);
    let _e329 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e326.x, _e326.y, 1f, _e329);
    let _e334 = unnamed.drawMaterial;
    let _e335 = _e334.xy;
    let _e337 = unnamed.drawTransmission;
    let _e338 = _e337.yz;
    surfaceMode = vec4<f32>(_e335.x, _e335.y, _e338.x, _e338.y);
    let _e345 = unnamed.drawFactors;
    let _e346 = _e345.xyz;
    let _e349 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e346.x, _e346.y, _e346.z, _e349);
    let _e354 = physicalColor_u0028_();
    pixel = _e354;
    let _e355 = debugView_u0028_();
    if (_e355 == 0i) {
        let _e357 = softEdge_u0028_();
        let _e359 = pixel[3u];
        pixel[3u] = (_e359 * _e357);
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
