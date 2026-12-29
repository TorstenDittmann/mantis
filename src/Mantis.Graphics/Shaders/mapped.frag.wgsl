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
    liveProbes: array<vec4<f32>, 16>,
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
@id(15) override NO_SPECULAR_ANTIALIASING: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;

var<private> lightDepth: f32;
var<private> shadowOffset: vec3<f32>;
var<private> smokeBall: vec4<f32>;
var<private> snowCover: f32;
var<private> mirrorShare: f32;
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

    let _e340 = screenPosition[3u];
    reach = _e340;
    let _e341 = reach;
    if (_e341 <= 0f) {
        return 1f;
    }
    let _e343 = screenPosition;
    let _e346 = screenPosition[2u];
    ndc = (_e343.xy / vec2(_e346));
    let _e349 = ndc;
    uv = ((_e349 * 0.5f) + vec2(0.5f));
    let _e354 = uv[1u];
    uv[1u] = (1f - _e354);
    let _e357 = uv;
    let _e358 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e357, 0f);
    d = _e358.x;
    let _e360 = d;
    if (_e360 <= 0f) {
        return 1f;
    }
    let _e363 = unnamed_1.cameraInverse;
    let _e364 = ndc;
    let _e365 = d;
    hit = (_e363 * vec4<f32>(_e364.x, _e364.y, _e365, 1f));
    let _e371 = hit[3u];
    let _e372 = hit;
    let _e375 = (_e372.xyz / vec3(_e371));
    hit[0u] = _e375.x;
    hit[1u] = _e375.y;
    hit[2u] = _e375.z;
    let _e382 = hit;
    let _e384 = world_1;
    behind = (_e382.xyz - _e384);
    let _e386 = behind;
    let _e387 = world_1;
    let _e389 = unnamed.camera;
    if (dot(_e386, (_e387 - _e389.xyz)) > 0f) {
        let _e394 = behind;
        local = length(_e394);
    } else {
        local = 0f;
    }
    let _e396 = local;
    gap = _e396;
    let _e397 = reach;
    let _e398 = gap;
    return smoothstep(0f, _e397, _e398);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e332 = mapRegion_1[3u];
    return ((i32(_e332) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e332 = (*c);
    (*c) = clamp(_e332, vec3(0f), vec3(1f));
    let _e336 = (*c);
    let _e341 = (*c);
    let _e343 = (*c);
    return select(((pow(_e336, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e341 * 12.92f), (_e343 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e332 = (*c_1);
    let _e338 = (*c_1);
    let _e341 = (*c_1);
    return select(pow(((_e332 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e338 / vec3(12.92f)), (_e341 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_9112_: bool;

    let _e346 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e346));
    let _e349 = gl_FragCoord_1;
    let _e351 = size;
    uv_1 = (_e349.xy / _e351);
    let _e354 = surfaceMode[3u];
    if (_e354 > 0f) {
        let _e356 = (*v);
        let _e358 = (*n);
        let _e360 = surfaceMode[2u];
        ray = refract(-(_e356), _e358, (1f / max(_e360, 1f)));
        let _e365 = unnamed_1.cameraViewProjection;
        let _e366 = world_1;
        entry = (_e365 * vec4<f32>(_e366.x, _e366.y, _e366.z, 1f));
        let _e373 = unnamed_1.cameraViewProjection;
        let _e374 = world_1;
        let _e375 = ray;
        let _e377 = surfaceMode[3u];
        let _e379 = (_e374 + (_e375 * _e377));
        exitClip = (_e373 * vec4<f32>(_e379.x, _e379.y, _e379.z, 1f));
        let _e386 = entry[3u];
        let _e387 = (_e386 > 0f);
        phi_9112_ = _e387;
        if _e387 {
            let _e389 = exitClip[3u];
            phi_9112_ = (_e389 > 0f);
        }
        let _e392 = phi_9112_;
        if _e392 {
            let _e393 = exitClip;
            let _e396 = exitClip[3u];
            let _e399 = entry;
            let _e402 = entry[3u];
            screenShift = (((_e393.xy / vec2(_e396)) - (_e399.xy / vec2(_e402))) * 0.5f);
            let _e408 = screenShift[1u];
            screenShift[1u] = -(_e408);
            let _e411 = screenShift;
            let _e412 = uv_1;
            uv_1 = (_e412 + _e411);
        }
    }
    let _e414 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e414));
    let _e419 = uv_1;
    let _e420 = size;
    let _e423 = limit;
    let _e425 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e419, (vec2(0.5f) / _e420), _e423));
    c_2 = _e425.xyz;
    let _e427 = (*roughness);
    let _e428 = (*roughness);
    let _e432 = size[1u];
    blurTexels = (((_e427 * _e428) * 0.02f) * _e432);
    let _e434 = blurTexels;
    if (_e434 >= 1f) {
        let _e436 = blurTexels;
        let _e437 = size;
        step_ = (vec2(_e436) / _e437);
        let _e440 = uv_1;
        let _e442 = step_[0u];
        let _e444 = step_[1u];
        let _e447 = size;
        let _e450 = limit;
        let _e452 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e440 + vec2<f32>(_e442, _e444)), (vec2(0.5f) / _e447), _e450));
        let _e454 = c_2;
        c_2 = (_e454 + _e452.xyz);
        let _e456 = uv_1;
        let _e458 = step_[0u];
        let _e461 = step_[1u];
        let _e464 = size;
        let _e467 = limit;
        let _e469 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e456 + vec2<f32>(-(_e458), _e461)), (vec2(0.5f) / _e464), _e467));
        let _e471 = c_2;
        c_2 = (_e471 + _e469.xyz);
        let _e473 = uv_1;
        let _e475 = step_[0u];
        let _e477 = step_[1u];
        let _e481 = size;
        let _e484 = limit;
        let _e486 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e473 + vec2<f32>(_e475, -(_e477))), (vec2(0.5f) / _e481), _e484));
        let _e488 = c_2;
        c_2 = (_e488 + _e486.xyz);
        let _e490 = uv_1;
        let _e491 = step_;
        let _e493 = size;
        let _e496 = limit;
        let _e498 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e490 - _e491), (vec2(0.5f) / _e493), _e496));
        let _e500 = c_2;
        c_2 = (_e500 + _e498.xyz);
        let _e502 = c_2;
        c_2 = (_e502 * 0.2f);
    }
    let _e505 = surfaceMode[1u];
    if (_e505 > 0.5f) {
        let _e507 = c_2;
        local_1 = _e507;
    } else {
        let _e508 = c_2;
        param = _e508;
        let _e509 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e509;
    }
    let _e510 = local_1;
    return _e510;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e334 = unnamed_1.hazeColors[1i];
    let _e336 = (*light);
    let _e339 = (*light);
    return (_e334.xyz * ((0.42f * pow(_e336, 38f)) + (0.29f * pow(_e339, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e335 = unnamed.sun;
    let _e338 = unnamed.sun;
    if (dot(_e335.xyz, _e338.xyz) > 0.00000000000000000001f) {
        let _e342 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e342, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e346 = local_2;
    away = _e346;
    let _e348 = unnamed.fog;
    let _e352 = unnamed_1.hazeColors[0i];
    let _e354 = away;
    return mix(_e348.xyz, _e352.xyz, vec3(_e354));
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

    let _e342 = unnamed.fog[3u];
    if (_e342 <= 0f) {
        let _e344 = (*c_3);
        return _e344;
    }
    let _e345 = world_1;
    let _e347 = unnamed.camera;
    path = (_e345 - _e347.xyz);
    let _e350 = path;
    dist = length(_e350);
    let _e352 = path;
    let _e353 = dist;
    let _e358 = unnamed.sun;
    light_2 = max(0f, dot((_e352 / vec3(max(_e353, 0.001f))), _e358.xyz));
    let _e364 = unnamed.fog[3u];
    let _e366 = dist;
    let _e371 = world_1[1u];
    air = (1f - exp(((-(_e364) * max(0f, (_e366 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e371 * 0.05f)), 0f, 1f))))));
    let _e380 = light_2;
    param_1 = _e380;
    let _e381 = hazeColor_u0028_f1_u003b((&param_1));
    let _e382 = light_2;
    param_2 = _e382;
    let _e383 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e381 + _e383);
    let _e385 = (*c_3);
    let _e386 = airColor;
    param_3 = _e386;
    let _e387 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e388 = air;
    return mix(_e385, _e387, vec3(_e388));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e335 = unnamed_1.bakedLight[0i];
    let _e338 = (*x);
    let _e339 = (*y);
    let _e342 = textureLoad(environmentMapTexture, (vec2<i32>(_e335.xy) + vec2<i32>(_e338, _e339)), 0i);
    return _e342;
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
    var phi_5162_: bool;
    var phi_5169_: bool;

    let _e354 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e354.xyz);
    phi_5162_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e361 = unnamed_1.bakedLight[0i][2u];
        phi_5162_ = (_e361 < 0.5f);
    }
    let _e364 = phi_5162_;
    phi_5169_ = _e364;
    if !(_e364) {
        let _e367 = count[0u];
        phi_5169_ = (_e367 < 1i);
    }
    let _e370 = phi_5169_;
    if _e370 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e371 = world_1;
    let _e374 = unnamed_1.bakedLight[1i];
    let _e379 = unnamed_1.bakedLight[2i];
    cell = ((_e371 - _e374.xyz) / _e379.xyz);
    let _e382 = count;
    last = vec3<f32>((_e382 - vec3(1i)));
    let _e386 = cell;
    let _e388 = cell;
    let _e389 = last;
    beyond = max(-(_e386), (_e388 - _e389));
    let _e393 = beyond[0u];
    let _e395 = beyond[1u];
    let _e397 = beyond[2u];
    if (max(_e393, max(_e395, _e397)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e401 = cell;
    let _e405 = last;
    at = vec3<i32>(clamp(floor((_e401 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e405));
    let _e411 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e411) / 8i);
    let _e415 = at[2u];
    let _e417 = count[1u];
    let _e420 = at[1u];
    let _e423 = count[0u];
    let _e426 = at[0u];
    index = ((((_e415 * _e417) + _e420) * _e423) + _e426);
    let _e428 = index;
    let _e429 = columns;
    x_1 = ((_e428 - (i32(floor((f32(_e428) / f32(_e429)))) * _e429)) * 8i);
    let _e441 = unnamed_1.bakedLight[1i][3u];
    let _e443 = index;
    let _e444 = columns;
    y_1 = (i32(_e441) + ((_e443 / _e444) * 9i));
    let _e448 = x_1;
    param_4 = (_e448 + 3i);
    let _e450 = y_1;
    param_5 = _e450;
    let _e451 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e451.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e454 = (*n_1);
    across = vec4<f32>(1f, _e454.x, _e454.y, _e454.z);
    let _e459 = x_1;
    param_6 = _e459;
    let _e460 = y_1;
    param_7 = _e460;
    let _e461 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e462 = across;
    let _e464 = x_1;
    param_8 = (_e464 + 1i);
    let _e466 = y_1;
    param_9 = _e466;
    let _e467 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e468 = across;
    let _e470 = x_1;
    param_10 = (_e470 + 2i);
    let _e472 = y_1;
    param_11 = _e472;
    let _e473 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e474 = across;
    light_3 = vec3<f32>(dot(_e461, _e462), dot(_e467, _e468), dot(_e473, _e474));
    let _e477 = light_3;
    let _e481 = unnamed_1.skyLight[1i];
    let _e486 = unnamed.sun[3u];
    param_12 = ((max(_e477, vec3<f32>(0f, 0f, 0f)) * _e481.xyz) * _e486);
    let _e488 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e488;
}

fn debugDraw_u0028_() -> i32 {
    let _e332 = mapRegion_1[3u];
    return (i32(_e332) >> u32(10i));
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
    let _e346 = (*view);
    if (_e346 == 1i) {
        let _e348 = (*base);
        param_13 = _e348;
        let _e349 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e349;
    } else {
        let _e350 = (*view);
        if (_e350 == 2i) {
            let _e352 = (*n_2);
            c_4 = clamp(((_e352 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e359 = (*view);
            if (_e359 == 3i) {
                let _e361 = (*roughness_1);
                c_4 = vec3(_e361);
            } else {
                let _e363 = (*view);
                if (_e363 == 4i) {
                    let _e365 = world_1;
                    let _e367 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e365, _e367.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e376 = (*view);
                    if (_e376 == 5i) {
                        let _e378 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e378 + 1i)) * 10368889u) & 16777215u);
                        let _e383 = id;
                        let _e387 = id;
                        let _e392 = id;
                        c_4 = (vec3<f32>(f32((_e383 >> u32(16i))), f32(((_e387 >> u32(8i)) & 255u)), f32((_e392 & 255u))) / vec3(255f));
                    } else {
                        let _e398 = (*view);
                        if (_e398 == 6i) {
                            let _e400 = (*direct);
                            param_14 = _e400;
                            let _e401 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e401;
                        } else {
                            let _e402 = (*view);
                            if (_e402 == 7i) {
                                let _e404 = (*indirect);
                                param_15 = _e404;
                                let _e405 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e405;
                            } else {
                                let _e406 = (*view);
                                if (_e406 == 8i) {
                                    let _e408 = (*reflection);
                                    param_16 = _e408;
                                    let _e409 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e409;
                                } else {
                                    let _e410 = (*view);
                                    if (_e410 == 9i) {
                                        let _e412 = (*shadow);
                                        c_4 = vec3(_e412);
                                    } else {
                                        let _e414 = (*view);
                                        if (_e414 == 12i) {
                                            let _e416 = (*n_2);
                                            param_17 = _e416;
                                            let _e417 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e417;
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
    let _e418 = c_4;
    return vec4<f32>(_e418.x, _e418.y, _e418.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e337 = unnamed_1.rainMap[2i][1u];
    side = i32(_e337);
    let _e339 = side;
    let _e341 = (*at_1);
    (*at_1) = (_e341 & vec2((_e339 - 1i)));
    let _e344 = (*layer);
    let _e345 = side;
    let _e351 = (*at_1)[0u];
    let _e356 = (*at_1)[1u];
    let _e358 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e344 * (_e345 >> u32(2i)))) + (_e351 >> u32(2i))), _e356), 0i);
    let _e360 = (*at_1)[0u];
    let _e361 = (_e360 & 3i);
    return select(select(select(_e358[0i], _e358[1i], (1i == _e361)), _e358[2i], (2i == _e361)), _e358[3i], (3i == _e361));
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
    var phi_3360_: bool;

    let _e352 = (*layer_1);
    if (_e352 == 0i) {
        let _e357 = unnamed_1.rainMap[2i][2u];
        local_3 = _e357;
    } else {
        let _e361 = unnamed_1.rainMap[2i][3u];
        local_3 = _e361;
    }
    let _e362 = local_3;
    if (_e362 < 0.5f) {
        return 0f;
    }
    let _e364 = (*layer_1);
    let _e367 = unnamed_1.rainMap[_e364];
    window = _e367;
    let _e368 = (*p);
    let _e370 = window;
    let _e373 = (*p)[1u];
    let _e379 = unnamed_1.rainMap[2i][0u];
    let _e382 = (*n_3);
    at_2 = ((((_e368.xz + (_e370.zw * _e373)) / vec2(_e379)) + (_e382.xz * 1.5f)) - vec2(0.5f));
    let _e389 = (*p)[1u];
    let _e393 = unnamed_1.rainMap[2i][0u];
    let _e396 = (*n_3)[1u];
    height = (_e389 + ((1.5f * _e393) * _e396));
    let _e399 = at_2;
    first = floor(_e399);
    let _e401 = first;
    let _e402 = window;
    inside = (_e401 - _e402.xy);
    let _e405 = inside;
    let _e407 = any((_e405 < vec2<f32>(0f, 0f)));
    phi_3360_ = _e407;
    if !(_e407) {
        let _e409 = inside;
        let _e413 = unnamed_1.rainMap[2i][1u];
        phi_3360_ = any((_e409 >= vec2((_e413 - 1f))));
    }
    let _e419 = phi_3360_;
    if _e419 {
        return 0f;
    }
    let _e420 = first;
    texel = vec2<i32>(_e420);
    let _e422 = at_2;
    let _e423 = first;
    f = (_e422 - _e423);
    let _e425 = texel;
    param_18 = _e425;
    let _e426 = (*layer_1);
    param_19 = _e426;
    let _e427 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e428 = texel;
    param_20 = (_e428 + vec2<i32>(1i, 0i));
    let _e430 = (*layer_1);
    param_21 = _e430;
    let _e431 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e432 = texel;
    param_22 = (_e432 + vec2<i32>(0i, 1i));
    let _e434 = (*layer_1);
    param_23 = _e434;
    let _e435 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e436 = texel;
    param_24 = (_e436 + vec2<i32>(1i, 1i));
    let _e438 = (*layer_1);
    param_25 = _e438;
    let _e439 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e427, _e431, _e435, _e439);
    let _e441 = above;
    let _e442 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e441 > vec4(_e442)));
    let _e447 = covered[0u];
    let _e449 = covered[1u];
    let _e451 = f[0u];
    let _e454 = covered[2u];
    let _e456 = covered[3u];
    let _e458 = f[0u];
    let _e461 = f[1u];
    return mix(mix(_e447, _e449, _e451), mix(_e454, _e456, _e458), _e461);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e335 = (*v_1);
    let _e336 = (*v_1);
    length2_ = dot(_e335, _e336);
    let _e338 = length2_;
    if (_e338 > 0.00000000000000000001f) {
        let _e340 = (*v_1);
        let _e341 = length2_;
        local_4 = (_e340 * inverseSqrt(_e341));
    } else {
        let _e344 = (*fallback);
        local_4 = _e344;
    }
    let _e345 = local_4;
    return _e345;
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

    let _e345 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e345);
    let _e349 = unnamed_1.weatherData[2i];
    let _e354 = unnamed_1.weatherData[3i][3u];
    slant = (_e349.xy / vec2(max(_e354, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e358 = i;
        if (_e358 < 8i) {
            let _e360 = i;
            let _e361 = count_1;
            if (_e360 >= _e361) {
                break;
            }
            let _e363 = i;
            let _e368 = unnamed_1.weatherData[(4i + (2i * _e363))];
            lo = _e368.xyz;
            let _e370 = i;
            let _e375 = unnamed_1.weatherData[(5i + (2i * _e370))];
            hi = _e375.xyz;
            let _e378 = lo[1u];
            let _e380 = (*p_1)[1u];
            h = (_e378 - _e380);
            let _e382 = h;
            if (_e382 < 0f) {
                continue;
            }
            let _e384 = (*p_1);
            let _e386 = slant;
            let _e387 = h;
            q = (_e384.xz - (_e386 * _e387));
            let _e391 = q[0u];
            let _e393 = lo[0u];
            let _e396 = hi[0u];
            let _e398 = q[0u];
            let _e402 = q[1u];
            let _e404 = lo[2u];
            let _e407 = hi[2u];
            let _e409 = q[1u];
            inside_1 = min(min((_e391 - _e393), (_e396 - _e398)), min((_e402 - _e404), (_e407 - _e409)));
            let _e413 = h;
            edge = (0.08f + (0.03f * _e413));
            let _e416 = cover;
            let _e417 = edge;
            let _e419 = edge;
            let _e420 = inside_1;
            cover = max(_e416, smoothstep(-(_e417), _e419, _e420));
            continue;
        } else {
            break;
        }
        continuing {
            let _e423 = i;
            i = (_e423 + 1i);
        }
    }
    let _e425 = cover;
    return _e425;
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

    let _e347 = unnamed_1.weatherData[1i][2u];
    flash = _e347;
    let _e348 = flash;
    if (NO_WEATHER || (_e348 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e351 = world_1;
    param_26 = _e351;
    let _e352 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e353 = surfaceNormal_1;
    param_27 = _e353;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e355 = world_1;
    param_29 = _e355;
    param_30 = _e354;
    param_31 = 0i;
    let _e356 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e352, _e356);
    let _e358 = cover_1;
    open = (1f - (0.75f * _e358));
    let _e361 = flash;
    let _e362 = open;
    let _e366 = unnamed_1.weatherData[3i];
    let _e369 = (*base_1);
    let _e371 = (*metallic);
    let _e374 = (*ao);
    let _e377 = (*n_4)[1u];
    return (((((_e366.xyz * (_e361 * _e362)) * _e369) * (1f - _e371)) * _e374) * (0.35f + (0.65f * max(_e377, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e333 = (*uv_2);
    let _e334 = (*pitch);
    let _e339 = (*pitch);
    return ((vec2(1f) + (_e333 * (_e334 - 2f))) / vec2(_e339));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4219_: bool;

    let _e333 = (*ray_1);
    a = abs(_e333);
    let _e336 = a[0u];
    let _e338 = a[1u];
    let _e339 = (_e336 >= _e338);
    phi_4219_ = _e339;
    if _e339 {
        let _e341 = a[0u];
        let _e343 = a[2u];
        phi_4219_ = (_e341 >= _e343);
    }
    let _e346 = phi_4219_;
    if _e346 {
        let _e348 = (*ray_1)[0u];
        return select(1i, 0i, (_e348 >= 0f));
    }
    let _e352 = a[1u];
    let _e354 = a[2u];
    if (_e352 >= _e354) {
        let _e357 = (*ray_1)[1u];
        return select(3i, 2i, (_e357 >= 0f));
    }
    let _e361 = (*ray_1)[2u];
    return select(5i, 4i, (_e361 >= 0f));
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

    let _e341 = (*d_1);
    param_32 = _e341;
    let _e342 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e342;
    let _e343 = face;
    if (_e343 < 2i) {
        let _e345 = face;
        if (_e345 == 0i) {
            let _e348 = (*d_1)[2u];
            local_5 = -(_e348);
        } else {
            let _e351 = (*d_1)[2u];
            local_5 = _e351;
        }
        let _e352 = local_5;
        let _e354 = (*d_1)[1u];
        let _e358 = (*d_1)[0u];
        st = (vec2<f32>(_e352, -(_e354)) / vec2(abs(_e358)));
    } else {
        let _e362 = face;
        if (_e362 < 4i) {
            let _e365 = (*d_1)[0u];
            let _e366 = face;
            if (_e366 == 2i) {
                let _e369 = (*d_1)[2u];
                local_6 = _e369;
            } else {
                let _e371 = (*d_1)[2u];
                local_6 = -(_e371);
            }
            let _e373 = local_6;
            let _e376 = (*d_1)[1u];
            st = (vec2<f32>(_e365, _e373) / vec2(abs(_e376)));
        } else {
            let _e380 = face;
            if (_e380 == 4i) {
                let _e383 = (*d_1)[0u];
                local_7 = _e383;
            } else {
                let _e385 = (*d_1)[0u];
                local_7 = -(_e385);
            }
            let _e387 = local_7;
            let _e389 = (*d_1)[1u];
            let _e393 = (*d_1)[2u];
            st = (vec2<f32>(_e387, -(_e389)) / vec2(abs(_e393)));
        }
    }
    let _e397 = face;
    let _e400 = st;
    param_33 = ((_e400 * 0.5f) + vec2(0.5f));
    let _e404 = (*pitch_1);
    param_34 = _e404;
    let _e405 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e397), 0f) + _e405);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e341 = (*area)[2u];
    side_1 = _e341;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e342 = i_1;
        let _e343 = (*level);
        if (_e342 < _e343) {
            let _e345 = side_1;
            let _e347 = firstRow;
            firstRow = (_e347 + (_e345 + 2f));
            let _e349 = side_1;
            side_1 = max((0.5f * _e349), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e352 = i_1;
            i_1 = (_e352 + 1i);
        }
    }
    let _e354 = side_1;
    let _e356 = (*d_2);
    param_35 = _e356;
    param_36 = (_e354 + 2f);
    let _e357 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    let _e358 = side_1;
    at_3 = (_e357 * (_e358 + 2f));
    let _e361 = (*area);
    let _e364 = at_3[0u];
    let _e366 = at_3[1u];
    let _e367 = firstRow;
    let _e371 = textureDimensions(environmentMapTexture, 0i);
    let _e375 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e361.xy + vec2<f32>(_e364, (_e366 + _e367))) / vec2<f32>(vec2<i32>(_e371))), 0f);
    return _e375;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e338 = (*area_1)[2u];
    let _e339 = (*level_1);
    side_2 = (_e338 * exp2(-(f32(_e339))));
    let _e345 = (*area_1)[2u];
    let _e346 = side_2;
    let _e348 = (*level_1);
    firstRow_1 = (2f * ((_e345 - _e346) + f32(_e348)));
    let _e352 = (*spot);
    let _e359 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e352) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e359) + vec2(1f));
    let _e363 = (*area_1);
    let _e366 = at_4[0u];
    let _e368 = at_4[1u];
    let _e369 = firstRow_1;
    let _e373 = textureDimensions(environmentMapTexture, 0i);
    let _e377 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e363.xy + vec2<f32>(_e366, (_e368 + _e369))) / vec2<f32>(vec2<i32>(_e373))), 0f);
    return _e377;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_5: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_2: i32;
    var i_2: i32;
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var area_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var w: f32;
    var local_8: f32;
    var eyeDepth: f32;
    var eyeDistance: f32;
    var rayRun: f32;
    var spot_1: vec2<f32>;
    var k: i32;
    var param_37: vec4<f32>;
    var param_38: vec2<f32>;
    var param_39: i32;
    var seenAt: vec4<f32>;
    var spread: f32;
    var level_2: f32;
    var local_9: f32;
    var light_4: vec3<f32>;
    var param_40: vec4<f32>;
    var param_41: vec2<f32>;
    var param_42: i32;
    var param_43: vec4<f32>;
    var param_44: vec2<f32>;
    var param_45: i32;
    var from_: vec3<f32>;
    var start: vec3<f32>;
    var away_1: f32;
    var side_3: vec3<f32>;
    var across_1: vec3<f32>;
    var rayBend: f32;
    var rayArc: f32;
    var open_1: bool;
    var param_46: vec4<f32>;
    var param_47: vec3<f32>;
    var param_48: i32;
    var rayHidden: bool;
    var last_1: f32;
    var hit_1: f32;
    var texel_1: f32;
    var edge_1: f32;
    var gap_1: f32;
    var edgeFar: f32;
    var rayRun_1: f32;
    var at_5: vec3<f32>;
    var angle: f32;
    var stride: f32;
    var k_1: i32;
    var d_3: vec3<f32>;
    var rayFar: f32;
    var reach_1: f32;
    var param_49: vec4<f32>;
    var param_50: vec3<f32>;
    var param_51: i32;
    var local_10: f32;
    var lo_1: f32;
    var hi_1: f32;
    var b: i32;
    var mid: f32;
    var param_52: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: i32;
    var beyond_1: f32;
    var param_55: vec4<f32>;
    var param_56: vec3<f32>;
    var param_57: i32;
    var before: f32;
    var param_58: vec4<f32>;
    var param_59: vec3<f32>;
    var param_60: i32;
    var jump: bool;
    var further: f32;
    var param_61: vec4<f32>;
    var param_62: vec3<f32>;
    var param_63: i32;
    var earlier: f32;
    var param_64: vec4<f32>;
    var param_65: vec3<f32>;
    var param_66: i32;
    var coneWidth: f32;
    var local_11: f32;
    var param_67: vec4<f32>;
    var param_68: vec3<f32>;
    var param_69: i32;
    var level_3: f32;
    var light_5: vec3<f32>;
    var param_70: vec4<f32>;
    var param_71: vec3<f32>;
    var param_72: i32;
    var param_73: vec4<f32>;
    var param_74: vec3<f32>;
    var param_75: i32;
    var phi_7780_: bool;
    var phi_8328_: bool;
    var phi_8432_: bool;
    var phi_8463_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e430 = liveSum;
        return _e430;
    }
    let _e434 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e434);
    i_2 = 0i;
    loop {
        let _e436 = i_2;
        if (_e436 < 4i) {
            let _e438 = i_2;
            let _e439 = count_2;
            let _e440 = (_e438 >= _e439);
            phi_7780_ = _e440;
            if !(_e440) {
                let _e443 = liveSum[3u];
                phi_7780_ = (_e443 >= 1f);
            }
            let _e446 = phi_7780_;
            if _e446 {
                break;
            }
            let _e447 = i_2;
            let _e452 = unnamed_1.liveProbes[(1i + (3i * _e447))];
            shape = _e452;
            let _e453 = i_2;
            let _e458 = unnamed_1.liveProbes[(2i + (3i * _e453))];
            size_1 = _e458;
            let _e459 = i_2;
            let _e464 = unnamed_1.liveProbes[(3i + (3i * _e459))];
            area_2 = _e464;
            let _e465 = size_1;
            let _e467 = world_1;
            let _e468 = shape;
            inside_2 = (_e465.xyz - abs((_e467 - _e468.xyz)));
            let _e474 = inside_2[0u];
            let _e476 = inside_2[2u];
            margin = min(_e474, _e476);
            let _e479 = area_2[3u];
            if (_e479 < 0.5f) {
                let _e481 = margin;
                let _e483 = inside_2[1u];
                margin = min(_e481, _e483);
            }
            let _e485 = margin;
            let _e487 = inside_2[1u];
            if (min(_e485, _e487) <= 0f) {
                continue;
            }
            let _e491 = shape[3u];
            if (_e491 > 0f) {
                let _e493 = margin;
                let _e495 = shape[3u];
                local_8 = min((_e493 / _e495), 1f);
            } else {
                local_8 = 1f;
            }
            let _e498 = local_8;
            let _e500 = liveSum[3u];
            w = min(_e498, (1f - _e500));
            let _e504 = area_2[3u];
            if (_e504 > 0.5f) {
                let _e507 = (*n_5)[1u];
                let _e509 = w;
                w = (_e509 * smoothstep(0.9f, 0.97f, _e507));
                let _e511 = w;
                if (_e511 <= 0f) {
                    continue;
                }
                let _e515 = unnamed_1.liveProbes[15i];
                let _e516 = world_1;
                eyeDepth = dot(_e515, vec4<f32>(_e516.x, _e516.y, _e516.z, 1f));
                let _e523 = unnamed.camera;
                let _e525 = world_1;
                eyeDistance = distance(_e523.xyz, _e525);
                rayRun = 0f;
                let _e529 = unnamed_1.liveProbes[13i];
                let _e530 = world_1;
                let _e538 = unnamed_1.liveProbes[14i];
                let _e539 = world_1;
                let _e546 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e529, vec4<f32>(_e530.x, _e530.y, _e530.z, 1f)), dot(_e538, vec4<f32>(_e539.x, _e539.y, _e539.z, 1f))) / vec2(_e546));
                k = 0i;
                loop {
                    let _e549 = k;
                    if (_e549 < 2i) {
                        let _e551 = eyeDistance;
                        let _e552 = area_2;
                        param_37 = _e552;
                        let _e553 = spot_1;
                        param_38 = _e553;
                        param_39 = 0i;
                        let _e554 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_37), (&param_38), (&param_39));
                        let _e556 = eyeDepth;
                        rayRun = clamp((_e551 * ((1f / max((_e554.w * _e556), 0.0001f)) - 1f)), 0f, 500f);
                        let _e563 = world_1;
                        let _e564 = rayRun;
                        let _e565 = (*r);
                        let _e567 = (_e563 + (_e565 * _e564));
                        seenAt = vec4<f32>(_e567.x, _e567.y, _e567.z, 1f);
                        let _e573 = world_1[1u];
                        let _e576 = seenAt[1u];
                        seenAt[1u] = ((2f * _e573) - _e576);
                        let _e581 = unnamed_1.liveProbes[13i];
                        let _e582 = seenAt;
                        let _e586 = unnamed_1.liveProbes[14i];
                        let _e587 = seenAt;
                        let _e592 = unnamed_1.liveProbes[15i];
                        let _e593 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e581, _e582), dot(_e586, _e587)) / vec2(max(dot(_e592, _e593), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e598 = k;
                        k = (_e598 + 1i);
                    }
                }
                let _e601 = area_2[2u];
                let _e603 = (*roughness_2);
                let _e604 = (*roughness_2);
                let _e609 = rayRun;
                let _e611 = eyeDistance;
                let _e612 = rayRun;
                let _e617 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e601) * max(((_e603 * _e604) - 0.002025f), 0f)) * _e609) / (_e611 + _e612)) * length(_e617.xyz)) / 1.8f);
                let _e622 = spread;
                if (_e622 < 1f) {
                    let _e624 = spread;
                    let _e625 = spread;
                    local_9 = (_e624 * _e625);
                } else {
                    let _e627 = spread;
                    let _e631 = area_2[2u];
                    local_9 = min((1f + log2(_e627)), (log2(_e631) - 3f));
                }
                let _e635 = local_9;
                level_2 = _e635;
                let _e636 = level_2;
                if (_e636 > 1f) {
                    let _e638 = level_2;
                    let _e640 = level_2;
                    level_2 = (floor(_e638) + ((exp2((2f * fract(_e640))) - 1f) / 3f));
                }
                let _e647 = level_2;
                let _e650 = area_2;
                param_40 = _e650;
                let _e651 = spot_1;
                param_41 = _e651;
                param_42 = i32(floor(_e647));
                let _e652 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_40), (&param_41), (&param_42));
                let _e654 = level_2;
                let _e657 = area_2;
                param_43 = _e657;
                let _e658 = spot_1;
                param_44 = _e658;
                param_45 = i32(ceil(_e654));
                let _e659 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
                let _e661 = level_2;
                light_4 = mix(_e652.xyz, _e659.xyz, vec3(fract(_e661)));
                let _e665 = light_4;
                let _e667 = size_1[3u];
                let _e668 = (_e665 * _e667);
                let _e673 = w;
                let _e675 = liveSum;
                liveSum = (_e675 + (vec4<f32>(_e668.x, _e668.y, _e668.z, 1f) * _e673));
                let _e677 = w;
                let _e678 = mirrorShare;
                mirrorShare = (_e678 + _e677);
                continue;
            }
            let _e680 = world_1;
            let _e681 = shape;
            from_ = (_e680 - _e681.xyz);
            let _e684 = from_;
            let _e685 = (*n_5);
            let _e686 = from_;
            start = (_e684 + (_e685 * (0.02f + (0.01f * length(_e686)))));
            let _e692 = start;
            away_1 = length(_e692);
            let _e694 = start;
            let _e695 = away_1;
            side_3 = (_e694 / vec3(_e695));
            let _e698 = (*r);
            let _e699 = (*r);
            let _e700 = side_3;
            let _e702 = side_3;
            across_1 = (_e698 - (_e702 * dot(_e699, _e700)));
            let _e705 = across_1;
            rayBend = length(_e705);
            let _e707 = rayBend;
            let _e708 = (*r);
            let _e709 = side_3;
            rayArc = atan2(_e707, dot(_e708, _e709));
            let _e712 = rayBend;
            let _e714 = across_1;
            across_1 = (_e714 / vec3(max(_e712, 0.0001f)));
            let _e717 = away_1;
            let _e718 = area_2;
            param_46 = _e718;
            let _e719 = side_3;
            param_47 = _e719;
            param_48 = 0i;
            let _e720 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_46), (&param_47), (&param_48));
            open_1 = ((_e717 * _e720.w) < 1.04f);
            let _e724 = open_1;
            rayHidden = !(_e724);
            last_1 = 0f;
            hit_1 = -1f;
            let _e727 = area_2[2u];
            texel_1 = (3f / _e727);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e729 = (*r);
            at_5 = _e729;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e730 = k_1;
                if (_e730 < 56i) {
                    let _e732 = last_1;
                    let _e733 = rayArc;
                    if (_e732 >= _e733) {
                        break;
                    }
                    let _e735 = last_1;
                    let _e736 = stride;
                    let _e737 = rayArc;
                    let _e738 = last_1;
                    let _e740 = k_1;
                    let _e746 = rayArc;
                    angle = min((_e735 + max(_e736, ((_e737 - _e738) / f32((56i - _e740))))), _e746);
                    let _e748 = angle;
                    let _e750 = side_3;
                    let _e752 = angle;
                    let _e754 = across_1;
                    d_3 = ((_e750 * cos(_e748)) + (_e754 * sin(_e752)));
                    let _e757 = away_1;
                    let _e758 = rayBend;
                    let _e760 = rayArc;
                    let _e761 = angle;
                    rayFar = ((_e757 * _e758) / max(sin((_e760 - _e761)), 0.00001f));
                    let _e766 = rayFar;
                    let _e767 = area_2;
                    param_49 = _e767;
                    let _e768 = d_3;
                    param_50 = _e768;
                    param_51 = 0i;
                    let _e769 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_49), (&param_50), (&param_51));
                    reach_1 = (_e766 * _e769.w);
                    let _e772 = reach_1;
                    if (_e772 > 1.02f) {
                        local_10 = 0.036f;
                    } else {
                        let _e774 = reach_1;
                        local_10 = clamp((0.36f * (1f - _e774)), 0.0125f, 0.0714f);
                    }
                    let _e778 = local_10;
                    stride = _e778;
                    let _e779 = reach_1;
                    if (_e779 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e781 = d_3;
                        at_5 = _e781;
                    } else {
                        let _e782 = open_1;
                        if _e782 {
                            let _e783 = last_1;
                            lo_1 = _e783;
                            let _e784 = angle;
                            hi_1 = _e784;
                            b = 0i;
                            loop {
                                let _e785 = b;
                                if (_e785 < 5i) {
                                    let _e787 = lo_1;
                                    let _e788 = hi_1;
                                    mid = (0.5f * (_e787 + _e788));
                                    let _e791 = mid;
                                    let _e793 = side_3;
                                    let _e795 = mid;
                                    let _e797 = across_1;
                                    d_3 = ((_e793 * cos(_e791)) + (_e797 * sin(_e795)));
                                    let _e800 = away_1;
                                    let _e801 = rayBend;
                                    let _e803 = area_2;
                                    param_52 = _e803;
                                    let _e804 = d_3;
                                    param_53 = _e804;
                                    param_54 = 0i;
                                    let _e805 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_52), (&param_53), (&param_54));
                                    let _e808 = rayArc;
                                    let _e809 = mid;
                                    if (((_e800 * _e801) * _e805.w) > sin((_e808 - _e809))) {
                                        let _e813 = mid;
                                        hi_1 = _e813;
                                    } else {
                                        let _e814 = mid;
                                        lo_1 = _e814;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e815 = b;
                                    b = (_e815 + 1i);
                                }
                            }
                            let _e817 = hi_1;
                            let _e818 = texel_1;
                            let _e821 = side_3;
                            let _e823 = hi_1;
                            let _e824 = texel_1;
                            let _e827 = across_1;
                            let _e830 = area_2;
                            param_55 = _e830;
                            param_56 = ((_e821 * cos((_e817 + _e818))) + (_e827 * sin((_e823 + _e824))));
                            param_57 = 0i;
                            let _e831 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
                            beyond_1 = _e831.w;
                            let _e833 = away_1;
                            let _e834 = hi_1;
                            let _e837 = rayArc;
                            let _e838 = hi_1;
                            rayRun_1 = ((_e833 * sin(_e834)) / max(sin((_e837 - _e838)), 0.00001f));
                            let _e843 = hi_1;
                            let _e844 = texel_1;
                            let _e847 = side_3;
                            let _e849 = hi_1;
                            let _e850 = texel_1;
                            let _e853 = across_1;
                            at_5 = ((_e847 * cos((_e843 - _e844))) + (_e853 * sin((_e849 - _e850))));
                            let _e856 = area_2;
                            param_58 = _e856;
                            let _e857 = at_5;
                            param_59 = _e857;
                            param_60 = 0i;
                            let _e858 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_58), (&param_59), (&param_60));
                            before = _e858.w;
                            let _e860 = before;
                            let _e861 = beyond_1;
                            jump = (_e860 <= (0.85f * _e861));
                            let _e864 = jump;
                            let _e865 = !(_e864);
                            phi_8328_ = _e865;
                            if _e865 {
                                let _e866 = before;
                                let _e867 = beyond_1;
                                phi_8328_ = (_e866 < (0.97f * _e867));
                            }
                            let _e871 = phi_8328_;
                            if _e871 {
                                let _e872 = hi_1;
                                let _e873 = texel_1;
                                let _e877 = side_3;
                                let _e879 = hi_1;
                                let _e880 = texel_1;
                                let _e884 = across_1;
                                let _e887 = area_2;
                                param_61 = _e887;
                                param_62 = ((_e877 * cos((_e872 + (2f * _e873)))) + (_e884 * sin((_e879 + (2f * _e880)))));
                                param_63 = 0i;
                                let _e888 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_61), (&param_62), (&param_63));
                                further = _e888.w;
                                let _e890 = hi_1;
                                let _e891 = texel_1;
                                let _e895 = side_3;
                                let _e897 = hi_1;
                                let _e898 = texel_1;
                                let _e902 = across_1;
                                let _e905 = area_2;
                                param_64 = _e905;
                                param_65 = ((_e895 * cos((_e890 - (2f * _e891)))) + (_e902 * sin((_e897 - (2f * _e898)))));
                                param_66 = 0i;
                                let _e906 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_64), (&param_65), (&param_66));
                                earlier = _e906.w;
                                let _e908 = beyond_1;
                                let _e909 = before;
                                let _e911 = further;
                                let _e912 = beyond_1;
                                let _e915 = before;
                                let _e916 = earlier;
                                jump = ((_e908 - _e909) > (3f * max(abs((_e911 - _e912)), abs((_e915 - _e916)))));
                            }
                            let _e922 = jump;
                            if !(_e922) {
                                let _e924 = hi_1;
                                let _e926 = side_3;
                                let _e928 = hi_1;
                                let _e930 = across_1;
                                at_5 = ((_e926 * cos(_e924)) + (_e930 * sin(_e928)));
                                let _e933 = rayRun_1;
                                hit_1 = _e933;
                                break;
                            }
                            open_1 = false;
                            let _e934 = hi_1;
                            edge_1 = _e934;
                            let _e935 = beyond_1;
                            edgeFar = (1f / max(_e935, 0.0001f));
                            let _e938 = away_1;
                            let _e939 = rayBend;
                            let _e941 = rayArc;
                            let _e942 = hi_1;
                            let _e947 = edgeFar;
                            gap_1 = (((_e938 * _e939) / max(sin((_e941 - _e942)), 0.00001f)) - _e947);
                        }
                    }
                    let _e949 = open_1;
                    let _e950 = !(_e949);
                    phi_8432_ = _e950;
                    if _e950 {
                        let _e951 = gap_1;
                        let _e952 = angle;
                        let _e953 = edge_1;
                        let _e956 = edgeFar;
                        phi_8432_ = (_e951 < min(((0.7f * (_e952 - _e953)) * _e956), 1f));
                    }
                    let _e961 = phi_8432_;
                    if _e961 {
                        let _e962 = edge_1;
                        let _e963 = texel_1;
                        let _e966 = side_3;
                        let _e968 = edge_1;
                        let _e969 = texel_1;
                        let _e972 = across_1;
                        at_5 = ((_e966 * cos((_e962 + _e963))) + (_e972 * sin((_e968 + _e969))));
                        let _e975 = rayRun_1;
                        hit_1 = _e975;
                        break;
                    }
                    let _e976 = angle;
                    last_1 = _e976;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e977 = k_1;
                    k_1 = (_e977 + 1i);
                }
            }
            let _e979 = rayHidden;
            phi_8463_ = _e979;
            if !(_e979) {
                let _e981 = open_1;
                let _e983 = hit_1;
                phi_8463_ = (!(_e981) && (_e983 < 0f));
            }
            let _e987 = phi_8463_;
            if _e987 {
                let _e988 = (*roughness_2);
                local_11 = max(_e988, 0.5f);
            } else {
                let _e990 = (*roughness_2);
                local_11 = _e990;
            }
            let _e991 = local_11;
            coneWidth = _e991;
            let _e992 = hit_1;
            if (_e992 >= 0f) {
                let _e994 = (*roughness_2);
                let _e995 = hit_1;
                let _e996 = area_2;
                param_67 = _e996;
                let _e997 = at_5;
                param_68 = _e997;
                param_69 = 0i;
                let _e998 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_67), (&param_68), (&param_69));
                coneWidth = min((_e994 * sqrt(min((_e995 * _e998.w), 4f))), 1f);
            }
            let _e1005 = coneWidth;
            level_3 = (5f * _e1005);
            let _e1007 = level_3;
            let _e1010 = area_2;
            param_70 = _e1010;
            let _e1011 = at_5;
            param_71 = _e1011;
            param_72 = i32(floor(_e1007));
            let _e1012 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_70), (&param_71), (&param_72));
            let _e1014 = level_3;
            let _e1017 = area_2;
            param_73 = _e1017;
            let _e1018 = at_5;
            param_74 = _e1018;
            param_75 = i32(ceil(_e1014));
            let _e1019 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_73), (&param_74), (&param_75));
            let _e1021 = level_3;
            light_5 = mix(_e1012.xyz, _e1019.xyz, vec3(fract(_e1021)));
            let _e1025 = light_5;
            let _e1027 = size_1[3u];
            let _e1028 = (_e1025 * _e1027);
            let _e1033 = w;
            let _e1035 = liveSum;
            liveSum = (_e1035 + (vec4<f32>(_e1028.x, _e1028.y, _e1028.z, 1f) * _e1033));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1037 = i_2;
            i_2 = (_e1037 + 1i);
        }
    }
    let _e1039 = liveSum;
    return _e1039;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_76: vec3<f32>;
    var param_77: f32;

    let _e340 = unnamed_1.localLights[0i][2u];
    c_5 = _e340;
    let _e344 = unnamed_1.localLights[0i][3u];
    s = _e344;
    let _e345 = c_5;
    let _e347 = (*direction)[0u];
    let _e349 = s;
    let _e351 = (*direction)[2u];
    let _e355 = (*direction)[1u];
    let _e356 = s;
    let _e358 = (*direction)[0u];
    let _e360 = c_5;
    let _e362 = (*direction)[2u];
    param_76 = vec3<f32>(((_e345 * _e347) - (_e349 * _e351)), _e355, ((_e356 * _e358) + (_e360 * _e362)));
    let _e366 = (*pitch_2);
    param_77 = _e366;
    let _e367 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_76), (&param_77));
    return _e367;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e334 = (*face_1);
    let _e335 = (*layer_2);
    let _e340 = (*grid);
    let _e342 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e334 + vec2<f32>(0f, (6f + (8f * _e335)))) / _e340), 0f);
    return _e342.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_3: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e338 = (*roughness_3);
    row = (_e338 * 5f);
    let _e340 = (*face_2);
    let _e341 = row;
    let _e343 = (*layer_3);
    lo_2 = (_e340 + vec2<f32>(0f, (floor(_e341) + (8f * _e343))));
    let _e348 = (*face_2);
    let _e349 = row;
    let _e351 = (*layer_3);
    hi_2 = (_e348 + vec2<f32>(0f, (ceil(_e349) + (8f * _e351))));
    let _e356 = lo_2;
    let _e357 = (*grid_1);
    let _e359 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e356 / _e357), 0f);
    let _e361 = hi_2;
    let _e362 = (*grid_1);
    let _e364 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e361 / _e362), 0f);
    let _e366 = row;
    return mix(_e359.xyz, _e364.xyz, vec3(fract(_e366)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e341 = (*i_3);
    let _e346 = unnamed_1.reflectionData[(4i + (2i * _e341))];
    center = _e346.xyz;
    let _e348 = (*i_3);
    let _e353 = unnamed_1.reflectionData[(5i + (2i * _e348))];
    extents = _e353.xyz;
    let _e355 = center;
    let _e356 = extents;
    let _e358 = (*p_2);
    low = ((_e355 - _e356) - _e358);
    let _e360 = center;
    let _e361 = extents;
    let _e363 = (*p_2);
    high = ((_e360 + _e361) - _e363);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e365 = axis;
        if (_e365 < 3i) {
            let _e367 = axis;
            let _e369 = (*r_1)[_e367];
            if (abs(_e369) >= 0.000001f) {
                let _e372 = t;
                let _e373 = axis;
                let _e375 = low[_e373];
                let _e376 = axis;
                let _e378 = (*r_1)[_e376];
                let _e380 = axis;
                let _e382 = high[_e380];
                let _e383 = axis;
                let _e385 = (*r_1)[_e383];
                t = min(_e372, max((_e375 / _e378), (_e382 / _e385)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e389 = axis;
            axis = (_e389 + 1i);
        }
    }
    let _e391 = t;
    if (_e391 < 100000000000000000000000000000f) {
        let _e393 = (*p_2);
        let _e394 = (*r_1);
        let _e395 = t;
        let _e399 = center;
        local_12 = ((_e393 + (_e394 * max(_e395, 0f))) - _e399);
    } else {
        let _e401 = (*r_1);
        local_12 = _e401;
    }
    let _e402 = local_12;
    return _e402;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_13: f32;

    let _e338 = (*i_4);
    let _e343 = unnamed_1.reflectionData[(4i + (2i * _e338))];
    shape_1 = _e343;
    let _e344 = (*i_4);
    let _e349 = unnamed_1.reflectionData[(5i + (2i * _e344))];
    size_2 = _e349;
    let _e350 = size_2;
    let _e352 = (*p_3);
    let _e353 = shape_1;
    inside_3 = (_e350.xyz - abs((_e352 - _e353.xyz)));
    let _e359 = inside_3[0u];
    let _e361 = inside_3[1u];
    let _e363 = inside_3[2u];
    margin_1 = min(_e359, min(_e361, _e363));
    let _e366 = margin_1;
    if (_e366 <= 0f) {
        return 0f;
    }
    let _e369 = shape_1[3u];
    if (_e369 > 0f) {
        let _e371 = margin_1;
        let _e373 = shape_1[3u];
        local_13 = min((_e371 / _e373), 1f);
    } else {
        local_13 = 1f;
    }
    let _e376 = local_13;
    return _e376;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e334 = (*d_4);
    a_1 = abs(_e334);
    let _e336 = (*d_4);
    let _e339 = a_1[0u];
    let _e341 = a_1[1u];
    let _e344 = a_1[2u];
    p_4 = (_e336.xy / vec2(((_e339 + _e341) + _e344)));
    let _e349 = (*d_4)[2u];
    if (_e349 < 0f) {
        let _e351 = p_4;
        let _e357 = p_4[0u];
        let _e361 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e351.yx)) * vec2<f32>(select(-1f, 1f, (_e357 >= 0f)), select(-1f, 1f, (_e361 >= 0f))));
    }
    let _e366 = p_4;
    return ((_e366 * 0.5f) + vec2(0.5f));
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
    var rowShift: i32;
    var across_2: vec4<f32>;
    var light_6: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_6: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var away_2: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_83: i32;
    var param_84: i32;
    var param_85: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;
    var param_89: i32;
    var param_90: i32;

    let _e380 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e380.xyz);
    let _e384 = count_3[0u];
    if (_e384 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e388 = unnamed_1.bakedLight[2i];
    spacing = _e388.xyz;
    let _e390 = count_3;
    last_2 = vec3<f32>((_e390 - vec3(1i)));
    let _e394 = world_1;
    let _e397 = unnamed_1.bakedLight[1i];
    let _e400 = spacing;
    cell_1 = ((_e394 - _e397.xyz) / _e400);
    let _e402 = cell_1;
    let _e404 = cell_1;
    let _e405 = last_2;
    beyond_2 = max(max(-(_e402), (_e404 - _e405)), vec3<f32>(0f, 0f, 0f));
    let _e410 = beyond_2[0u];
    let _e412 = beyond_2[1u];
    let _e414 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e410, max(_e412, _e414)))), 1f);
    let _e420 = inside_4;
    if (_e420 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e423 = spacing[0u];
    let _e425 = spacing[1u];
    let _e427 = spacing[2u];
    nearest = min(_e423, min(_e425, _e427));
    let _e430 = world_1;
    let _e431 = (*n_6);
    let _e433 = (*v_2);
    let _e437 = nearest;
    from_1 = (_e430 + ((((_e431 * 0.6f) + (_e433 * 0.4f)) * 0.25f) * _e437));
    let _e440 = cell_1;
    let _e442 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e440), vec3<f32>(0f, 0f, 0f), _e442));
    let _e445 = cell_1;
    let _e446 = low_1;
    part = clamp((_e445 - vec3<f32>(_e446)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e453 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e453) / 8i);
    let _e456 = columns_1;
    rowShift = firstLeadingBit(_e456);
    let _e458 = (*n_6);
    across_2 = vec4<f32>(1f, _e458.x, _e458.y, _e458.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e463 = i_5;
        if (_e463 < 8i) {
            let _e465 = i_5;
            let _e467 = i_5;
            let _e471 = i_5;
            corner = vec3<i32>((_e465 & 1i), ((_e467 >> u32(1i)) & 1i), (_e471 >> u32(2i)));
            let _e475 = part;
            let _e478 = part;
            let _e479 = corner;
            share = mix((vec3(1f) - _e475), _e478, vec3<f32>(_e479));
            let _e483 = share[0u];
            let _e485 = share[1u];
            let _e488 = share[2u];
            weight = ((_e483 * _e485) * _e488);
            let _e490 = weight;
            if (_e490 < 0.0001f) {
                continue;
            }
            let _e492 = low_1;
            let _e493 = corner;
            let _e495 = count_3;
            at_6 = min((_e492 + _e493), (_e495 - vec3(1i)));
            let _e500 = at_6[2u];
            let _e502 = count_3[1u];
            let _e505 = at_6[1u];
            let _e508 = count_3[0u];
            let _e511 = at_6[0u];
            index_1 = ((((_e500 * _e502) + _e505) * _e508) + _e511);
            let _e513 = index_1;
            let _e514 = columns_1;
            x_2 = ((_e513 & (_e514 - 1i)) * 8i);
            let _e521 = unnamed_1.bakedLight[1i][3u];
            let _e523 = index_1;
            let _e524 = rowShift;
            y_2 = (i32(_e521) + ((_e523 >> u32(_e524)) * 9i));
            let _e531 = unnamed_1.bakedLight[1i];
            let _e533 = at_6;
            let _e535 = spacing;
            probe = (_e531.xyz + (vec3<f32>(_e533) * _e535));
            let _e538 = probe;
            let _e539 = world_1;
            param_78 = (_e538 - _e539);
            let _e541 = (*n_6);
            param_79 = _e541;
            let _e542 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_78), (&param_79));
            let _e543 = (*n_6);
            facing = ((0.5f * dot(_e542, _e543)) + 0.5f);
            let _e547 = facing;
            let _e548 = facing;
            let _e551 = weight;
            weight = (_e551 * ((_e547 * _e548) + 0.05f));
            let _e553 = from_1;
            let _e554 = probe;
            away_2 = (_e553 - _e554);
            let _e556 = away_2;
            range = length(_e556);
            let _e558 = x_2;
            let _e560 = y_2;
            let _e566 = away_2;
            param_80 = _e566;
            let _e567 = (*n_6);
            param_81 = _e567;
            let _e568 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_80), (&param_81));
            param_82 = _e568;
            let _e569 = octahedral_u0028_vf3_u003b((&param_82));
            tile = ((vec2<f32>(f32(_e558), f32((_e560 + 1i))) + vec2(1f)) + (_e569 * 6f));
            let _e574 = unnamed_1.bakedLight[0i];
            let _e576 = tile;
            let _e578 = textureDimensions(environmentMapTexture, 0i);
            let _e582 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e574.xy + _e576) / vec2<f32>(vec2<i32>(_e578))), 0f);
            moments = _e582.xy;
            let _e584 = range;
            let _e586 = moments[0u];
            if (_e584 > _e586) {
                let _e589 = moments[1u];
                let _e591 = moments[0u];
                let _e593 = moments[0u];
                variance = abs((_e589 - (_e591 * _e593)));
                let _e597 = range;
                let _e599 = moments[0u];
                past = (_e597 - _e599);
                let _e601 = variance;
                let _e602 = variance;
                let _e603 = past;
                let _e604 = past;
                seen = (_e601 / max((_e602 + (_e603 * _e604)), 0.00000001f));
                let _e609 = seen;
                let _e610 = seen;
                let _e612 = seen;
                let _e615 = weight;
                weight = (_e615 * max(((_e609 * _e610) * _e612), 0.0001f));
            }
            let _e618 = moments[0u];
            if (_e618 == 0f) {
                let _e620 = x_2;
                param_83 = (_e620 + 3i);
                let _e622 = y_2;
                param_84 = _e622;
                let _e623 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
                if (_e623.x < 0.5f) {
                    let _e626 = weight;
                    weight = (_e626 * 0.001f);
                }
            }
            let _e628 = weight;
            let _e629 = x_2;
            param_85 = _e629;
            let _e630 = y_2;
            param_86 = _e630;
            let _e631 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_85), (&param_86));
            let _e632 = across_2;
            let _e634 = x_2;
            param_87 = (_e634 + 1i);
            let _e636 = y_2;
            param_88 = _e636;
            let _e637 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_87), (&param_88));
            let _e638 = across_2;
            let _e640 = x_2;
            param_89 = (_e640 + 2i);
            let _e642 = y_2;
            param_90 = _e642;
            let _e643 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_89), (&param_90));
            let _e644 = across_2;
            let _e649 = light_6;
            light_6 = (_e649 + (max(vec3<f32>(dot(_e631, _e632), dot(_e637, _e638), dot(_e643, _e644)), vec3<f32>(0f, 0f, 0f)) * _e628));
            let _e651 = weight;
            let _e652 = total;
            total = (_e652 + _e651);
            continue;
        } else {
            break;
        }
        continuing {
            let _e654 = i_5;
            i_5 = (_e654 + 1i);
        }
    }
    let _e656 = light_6;
    let _e657 = total;
    let _e660 = (_e656 / vec3(max(_e657, 0.000000000001f)));
    let _e661 = inside_4;
    return vec4<f32>(_e660.x, _e660.y, _e660.z, _e661);
}

fn lightmapLight_u0028_vf3_u003b(n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_91: i32;
    var param_92: i32;
    var at_7: vec2<f32>;
    var size_3: vec2<f32>;
    var light_7: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;

    let _e345 = lightmapCoord_1[2u];
    chart = i32((_e345 + 0.5f));
    let _e351 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e351);
    let _e353 = chart;
    let _e354 = width;
    let _e365 = unnamed_1.bakedLight[2i][3u];
    let _e367 = chart;
    let _e368 = width;
    param_91 = (_e353 - (i32(floor((f32(_e353) / f32(_e354)))) * _e354));
    param_92 = (i32(_e365) + (_e367 / _e368));
    let _e371 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_91), (&param_92));
    place = _e371;
    let _e374 = unnamed_1.bakedLight[0i];
    let _e376 = place;
    let _e381 = lightmapCoord_1;
    let _e384 = place;
    at_7 = (((_e374.xy + _e376.xy) + vec2(0.5f)) + (clamp(_e381.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e384.zw - vec2(1f))));
    let _e390 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e390));
    let _e393 = at_7;
    let _e394 = size_3;
    let _e396 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e393 / _e394), 0f);
    light_7 = _e396.xyz;
    let _e398 = at_7;
    let _e402 = unnamed_1.bakedLight[0i][3u];
    let _e405 = size_3;
    let _e407 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e398 + vec2<f32>(0f, _e402)) / _e405), 0f);
    from_2 = _e407.xyz;
    let _e409 = from_2;
    let _e410 = surfaceNormal_1;
    param_93 = _e410;
    let _e411 = (*n_7);
    param_94 = _e411;
    let _e412 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_93), (&param_94));
    flatLight = (1f + max(dot(_e409, _e412), 0f));
    let _e416 = light_7;
    let _e417 = from_2;
    let _e418 = (*n_7);
    let _e421 = flatLight;
    return (_e416 * clamp(((1f + dot(_e417, _e418)) / _e421), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var phi_7610_: bool;

    phi_7610_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e341 = unnamed_1.bakedLight[0i][2u];
        phi_7610_ = (_e341 < 0.5f);
    }
    let _e344 = phi_7610_;
    if _e344 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e347 = unnamed_1.skyLight[1i];
    let _e348 = _e347.xyz;
    let _e354 = lightmapCoord_1[2u];
    if (_e354 > -0.5f) {
        let _e356 = (*n_8);
        param_95 = _e356;
        let _e357 = lightmapLight_u0028_vf3_u003b((&param_95));
        local_14 = vec4<f32>(_e357.x, _e357.y, _e357.z, 1f);
    } else {
        let _e362 = (*n_8);
        param_96 = _e362;
        let _e363 = (*v_3);
        param_97 = _e363;
        let _e364 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
        local_14 = _e364;
    }
    let _e365 = local_14;
    return (vec4<f32>(_e348.x, _e348.y, _e348.z, 1f) * _e365);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7086_: bool;

    phi_7086_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e335 = unnamed_1.reflectionData[3i][0u];
        phi_7086_ = (_e335 < 0.5f);
    }
    let _e338 = phi_7086_;
    if _e338 {
        return 1f;
    }
    let _e339 = gl_FragCoord_1;
    let _e342 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e339.xy), 0i);
    return _e342.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e333 = (*ndc_1);
    uv_3 = ((_e333.xy * 0.5f) + vec2(0.5f));
    let _e339 = uv_3[1u];
    uv_3[1u] = (1f - _e339);
    let _e342 = uv_3;
    return _e342;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_4: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance_1: f32;
    var start_1: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_15: f32;
    var last_3: f32;
    var found: f32;
    var k_2: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_5: f32;
    var param_98: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid_1: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_6: f32;
    var param_99: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_100: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before_1: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_101: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread_1: f32;
    var o: vec2<f32>;
    var param_102: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6463_: bool;
    var phi_6470_: bool;
    var phi_6478_: bool;
    var phi_6485_: bool;
    var phi_6642_: bool;
    var phi_6663_: bool;

    let _e390 = unnamed_1.reflectionData[0i];
    settings = _e390;
    let _e393 = unnamed_1.reflectionData[1i];
    history = _e393;
    phi_6463_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e398 = unnamed_1.reflectionData[3i][1u];
        phi_6463_ = (_e398 < 0.5f);
    }
    let _e401 = phi_6463_;
    phi_6470_ = _e401;
    if !(_e401) {
        let _e404 = history[2u];
        phi_6470_ = (_e404 < 0.5f);
    }
    let _e407 = phi_6470_;
    phi_6478_ = _e407;
    if !(_e407) {
        let _e409 = (*roughness_4);
        let _e411 = history[0u];
        phi_6478_ = (_e409 >= _e411);
    }
    let _e414 = phi_6478_;
    phi_6485_ = _e414;
    if !(_e414) {
        let _e417 = settings[0u];
        phi_6485_ = (_e417 <= 0f);
    }
    let _e420 = phi_6485_;
    if _e420 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e421 = (*v_4);
    let _e423 = (*n_9);
    r_2 = reflect(-(_e421), _e423);
    let _e426 = history[0u];
    let _e429 = history[0u];
    let _e430 = (*roughness_4);
    let _e433 = r_2;
    let _e434 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e426), _e429, _e430)) * (1f - smoothstep(0.55f, 0.9f, dot(_e433, _e434))));
    let _e439 = fade;
    if (_e439 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e442 = settings[1u];
    reach_2 = _e442;
    let _e444 = settings[3u];
    thickness = _e444;
    let _e446 = settings[2u];
    steps = i32(_e446);
    let _e449 = unnamed.camera;
    let _e451 = world_1;
    eyeDistance_1 = distance(_e449.xyz, _e451);
    let _e453 = world_1;
    let _e454 = (*n_9);
    let _e455 = eyeDistance_1;
    start_1 = (_e453 + (_e454 * max(0.01f, (0.002f * _e455))));
    let _e462 = unnamed_1.reflectionMatrices[0i];
    let _e463 = start_1;
    origin = (_e462 * vec4<f32>(_e463.x, _e463.y, _e463.z, 1f));
    let _e471 = unnamed_1.reflectionMatrices[0i];
    let _e472 = r_2;
    along = (_e471 * vec4<f32>(_e472.x, _e472.y, _e472.z, 0f));
    let _e479 = history[1u];
    if (_e479 < 0f) {
        local_15 = 0f;
    } else {
        let _e481 = gl_FragCoord_1;
        let _e484 = history[1u];
        local_15 = fract((52.982918f * fract(dot((_e481.xy + vec2((5.588238f * _e484))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e492 = local_15;
    early = _e492;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e493 = k_2;
        if (_e493 <= 64i) {
            let _e495 = k_2;
            let _e496 = steps;
            if (_e495 > _e496) {
                break;
            }
            let _e498 = k_2;
            let _e500 = early;
            let _e502 = steps;
            f_1 = ((f32(_e498) - _e500) / f32(_e502));
            let _e505 = reach_2;
            let _e506 = f_1;
            let _e508 = f_1;
            t_1 = ((_e505 * _e506) * _e508);
            let _e510 = origin;
            let _e511 = along;
            let _e512 = t_1;
            clip = (_e510 + (_e511 * _e512));
            let _e516 = clip[3u];
            if (_e516 <= 0f) {
                break;
            }
            let _e518 = clip;
            let _e521 = clip[3u];
            ndc_2 = (_e518.xyz / vec3(_e521));
            let _e524 = ndc_2;
            let _e528 = any((abs(_e524.xy) > vec2<f32>(1f, 1f)));
            phi_6642_ = _e528;
            if !(_e528) {
                let _e531 = ndc_2[2u];
                phi_6642_ = (_e531 < 0f);
            }
            let _e534 = phi_6642_;
            if _e534 {
                break;
            }
            let _e535 = ndc_2;
            param_98 = _e535;
            let _e536 = historyUV_u0028_vf3_u003b((&param_98));
            let _e537 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e536, 0f);
            d_5 = _e537.x;
            let _e539 = d_5;
            let _e540 = (_e539 > 0f);
            phi_6663_ = _e540;
            if _e540 {
                let _e541 = d_5;
                let _e543 = ndc_2[2u];
                phi_6663_ = (_e541 > _e543);
            }
            let _e546 = phi_6663_;
            if _e546 {
                let _e549 = unnamed_1.reflectionMatrices[1i];
                let _e550 = ndc_2;
                let _e551 = _e550.xy;
                let _e552 = d_5;
                h_1 = (_e549 * vec4<f32>(_e551.x, _e551.y, _e552, 1f));
                let _e558 = unnamed.camera;
                let _e560 = start_1;
                let _e561 = r_2;
                let _e562 = t_1;
                let _e567 = unnamed.camera;
                let _e569 = h_1;
                let _e572 = h_1[3u];
                gap_2 = (distance(_e558.xyz, (_e560 + (_e561 * _e562))) - distance(_e567.xyz, (_e569.xyz / vec3(_e572))));
                let _e577 = gap_2;
                let _e578 = thickness;
                let _e579 = t_1;
                let _e580 = last_3;
                if (_e577 < (_e578 + (_e579 - _e580))) {
                    let _e584 = t_1;
                    found = _e584;
                    break;
                }
            }
            let _e585 = t_1;
            last_3 = _e585;
            continue;
        } else {
            break;
        }
        continuing {
            let _e586 = k_2;
            k_2 = (_e586 + 1i);
        }
    }
    let _e588 = found;
    if (_e588 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e590 = last_3;
    lo_3 = _e590;
    let _e591 = found;
    hi_3 = _e591;
    k_3 = 0i;
    loop {
        let _e592 = k_3;
        if (_e592 < 6i) {
            let _e594 = lo_3;
            let _e595 = hi_3;
            mid_1 = (0.5f * (_e594 + _e595));
            let _e598 = origin;
            let _e599 = along;
            let _e600 = mid_1;
            clip_1 = (_e598 + (_e599 * _e600));
            let _e603 = clip_1;
            let _e606 = clip_1[3u];
            ndc_3 = (_e603.xyz / vec3(_e606));
            let _e609 = ndc_3;
            param_99 = _e609;
            let _e610 = historyUV_u0028_vf3_u003b((&param_99));
            let _e611 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e610, 0f);
            d_6 = _e611.x;
            let _e613 = d_6;
            let _e615 = ndc_3[2u];
            if (_e613 > _e615) {
                let _e617 = mid_1;
                hi_3 = _e617;
            } else {
                let _e618 = mid_1;
                lo_3 = _e618;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e619 = k_3;
            k_3 = (_e619 + 1i);
        }
    }
    let _e621 = origin;
    let _e622 = along;
    let _e623 = hi_3;
    clip_2 = (_e621 + (_e622 * _e623));
    let _e626 = clip_2;
    let _e629 = clip_2[3u];
    ndc_4 = (_e626.xyz / vec3(_e629));
    let _e632 = ndc_4;
    param_100 = _e632;
    let _e633 = historyUV_u0028_vf3_u003b((&param_100));
    uv_4 = _e633;
    let _e634 = uv_4;
    let _e635 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e634, 0f);
    d_7 = _e635.x;
    let _e637 = d_7;
    if (_e637 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e641 = unnamed_1.reflectionMatrices[1i];
    let _e642 = ndc_4;
    let _e643 = _e642.xy;
    let _e644 = d_7;
    h_2 = (_e641 * vec4<f32>(_e643.x, _e643.y, _e644, 1f));
    let _e649 = h_2;
    let _e652 = h_2[3u];
    hit_2 = (_e649.xyz / vec3(_e652));
    let _e657 = unnamed_1.reflectionMatrices[2i];
    let _e658 = hit_2;
    before_1 = (_e657 * vec4<f32>(_e658.x, _e658.y, _e658.z, 1f));
    let _e665 = before_1[3u];
    if (_e665 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e667 = before_1;
    let _e670 = before_1[3u];
    previous = (_e667.xyz / vec3(_e670));
    let _e673 = previous;
    if any((abs(_e673.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e678 = previous;
    param_101 = _e678;
    let _e679 = historyUV_u0028_vf3_u003b((&param_101));
    back = _e679;
    let _e680 = back;
    let _e681 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e680, 0f);
    pd = _e681.x;
    let _e683 = pd;
    if (_e683 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e687 = unnamed_1.reflectionMatrices[3i];
    let _e688 = previous;
    let _e689 = _e688.xy;
    let _e690 = pd;
    ph = (_e687 * vec4<f32>(_e689.x, _e689.y, _e690, 1f));
    let _e695 = thickness;
    let _e698 = unnamed.camera;
    let _e700 = hit_2;
    tolerance = max((0.5f * _e695), (0.02f * distance(_e698.xyz, _e700)));
    let _e704 = ph;
    let _e707 = ph[3u];
    let _e710 = hit_2;
    let _e712 = tolerance;
    if (distance((_e704.xyz / vec3(_e707)), _e710) > _e712) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e714 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e714));
    let _e717 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e717));
    let _e722 = back;
    let _e723 = size_4;
    let _e726 = limit_1;
    let _e728 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e722, (vec2(0.5f) / _e723), _e726), 0f);
    c_6 = _e728.xyz;
    let _e730 = (*roughness_4);
    let _e731 = (*roughness_4);
    let _e733 = hi_3;
    let _e736 = unnamed.camera;
    let _e738 = hit_2;
    spread_1 = min((((_e730 * _e731) * _e733) / max(distance(_e736.xyz, _e738), 0.1f)), 0.05f);
    let _e743 = spread_1;
    let _e745 = size_4[1u];
    if ((_e743 * _e745) >= 1f) {
        let _e748 = spread_1;
        let _e750 = size_4[1u];
        let _e753 = size_4[0u];
        let _e755 = spread_1;
        o = vec2<f32>(((_e748 * _e750) / _e753), _e755);
        let _e757 = back;
        let _e758 = o;
        let _e760 = size_4;
        let _e763 = limit_1;
        let _e765 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e757 + _e758), (vec2(0.5f) / _e760), _e763), 0f);
        let _e767 = c_6;
        c_6 = (_e767 + _e765.xyz);
        let _e769 = back;
        let _e770 = o;
        let _e772 = size_4;
        let _e775 = limit_1;
        let _e777 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e769 - _e770), (vec2(0.5f) / _e772), _e775), 0f);
        let _e779 = c_6;
        c_6 = (_e779 + _e777.xyz);
        let _e781 = back;
        let _e783 = o[0u];
        let _e785 = o[1u];
        let _e789 = size_4;
        let _e792 = limit_1;
        let _e794 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e781 + vec2<f32>(_e783, -(_e785))), (vec2(0.5f) / _e789), _e792), 0f);
        let _e796 = c_6;
        c_6 = (_e796 + _e794.xyz);
        let _e798 = back;
        let _e800 = o[0u];
        let _e803 = o[1u];
        let _e806 = size_4;
        let _e809 = limit_1;
        let _e811 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e798 + vec2<f32>(-(_e800), _e803)), (vec2(0.5f) / _e806), _e809), 0f);
        let _e813 = c_6;
        c_6 = (_e813 + _e811.xyz);
        let _e815 = c_6;
        c_6 = (_e815 * 0.2f);
    }
    let _e818 = surfaceMode[1u];
    if (_e818 < 0.5f) {
        let _e820 = c_6;
        param_102 = _e820;
        let _e821 = srgbToLinear_u0028_vf3_u003b((&param_102));
        c_6 = _e821;
    }
    let _e824 = unnamed.sun[3u];
    let _e826 = c_6;
    c_6 = (_e826 / vec3(max(_e824, 0.000001f)));
    let _e829 = uv_4;
    let _e830 = uv_4;
    let _e834 = back;
    let _e835 = back;
    edge_2 = min(min(_e829, (vec2(1f) - _e830)), min(_e834, (vec2(1f) - _e835)));
    let _e840 = fade;
    let _e842 = edge_2[0u];
    let _e844 = edge_2[1u];
    confidence = (_e840 * smoothstep(0f, 0.06f, min(_e842, _e844)));
    let _e848 = hi_3;
    let _e849 = reach_2;
    let _e853 = confidence;
    confidence = (_e853 * (1f - smoothstep(0.75f, 1f, (_e848 / _e849))));
    let _e855 = c_6;
    let _e856 = max(_e855, vec3<f32>(0f, 0f, 0f));
    let _e857 = confidence;
    let _e859 = settings[0u];
    return vec4<f32>(_e856.x, _e856.y, _e856.z, (_e857 * _e859));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_1: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var baked: vec4<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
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
    var param_108: i32;
    var param_109: vec3<f32>;
    var scale: f32;
    var param_110: i32;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: f32;
    var param_115: vec2<f32>;
    var param_116: f32;
    var param_117: f32;
    var param_118: vec2<f32>;
    var param_119: vec3<f32>;
    var param_120: f32;
    var param_121: vec2<f32>;
    var param_122: f32;
    var param_123: vec2<f32>;
    var param_124: vec3<f32>;
    var param_125: f32;
    var param_126: vec2<f32>;
    var param_127: f32;
    var param_128: f32;
    var param_129: vec2<f32>;
    var param_130: vec3<f32>;
    var param_131: f32;
    var param_132: vec2<f32>;
    var param_133: f32;
    var param_134: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: f32;
    var lut: vec2<f32>;
    var param_138: vec2<f32>;
    var param_139: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e405 = unnamed_1.localLights[0i][1u];
    intensity = _e405;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e406 = (*n_10);
    param_103 = _e406;
    let _e407 = (*v_5);
    param_104 = _e407;
    let _e408 = (*roughness_5);
    param_105 = _e408;
    let _e409 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_103), (&param_104), (&param_105));
    traced = _e409;
    let _e410 = screenOcclusion_u0028_();
    let _e411 = (*ao_1);
    (*ao_1) = (_e411 * _e410);
    let _e413 = (*n_10);
    param_106 = _e413;
    let _e414 = (*v_5);
    param_107 = _e414;
    let _e415 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    baked = _e415;
    let _e416 = intensity;
    if (_e416 < 0f) {
        let _e418 = baked;
        let _e421 = baked[3u];
        let _e424 = (*base_2);
        let _e426 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e418.xyz, vec3(_e421)) * _e424) * (1f - _e426));
        let _e430 = traced[3u];
        if (_e430 > 0f) {
            let _e432 = (*n_10);
            let _e433 = (*v_5);
            nv = clamp(dot(_e432, _e433), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e436 = (*roughness_5);
            let _e437 = c0_;
            let _e439 = c1_;
            q_1 = ((_e437 * _e436) + _e439);
            let _e442 = q_1[0u];
            let _e444 = q_1[0u];
            let _e446 = nv;
            let _e451 = q_1[0u];
            let _e454 = q_1[1u];
            a004_ = ((min((_e442 * _e444), exp2((-9.28f * _e446))) * _e451) + _e454);
            let _e456 = a004_;
            let _e458 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e456) + _e458.zw);
            let _e461 = traced;
            let _e464 = traced[3u];
            let _e466 = (*base_2);
            let _e467 = (*metallic_1);
            let _e471 = ab[0u];
            let _e474 = ab[1u];
            let _e475 = (*metallic_1);
            let _e481 = (*ao_1);
            (*reflection_1) = (((_e461.xyz * _e464) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e466, vec3(_e467)) * _e471) + vec3((_e474 * mix(1f, 1f, _e475))))) * _e481);
        }
        let _e483 = ambient;
        let _e484 = (*ao_1);
        let _e486 = (*reflection_1);
        return ((_e483 * _e484) + _e486);
    }
    let _e491 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e491, 1f);
    let _e493 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e493));
    let _e496 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e496).x) / 6f);
    let _e504 = unnamed_1.bakedLight[3i][3u];
    if (_e504 > 0f) {
        let _e509 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e509;
        let _e510 = textureDimensions(environmentMapTexture, 0i);
        let _e513 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e510)) / vec2(_e513));
    }
    let _e516 = (*v_5);
    let _e518 = (*n_10);
    r_3 = reflect(-(_e516), _e518);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e523 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e523);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e525 = i_6;
        if (_e525 < 4i) {
            let _e527 = i_6;
            let _e528 = probes;
            let _e530 = rest;
            if ((_e527 >= _e528) || (_e530 <= 0f)) {
                break;
            }
            let _e533 = i_6;
            param_108 = _e533;
            let _e534 = world_1;
            param_109 = _e534;
            let _e535 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_108), (&param_109));
            let _e536 = rest;
            w_1 = min(_e535, _e536);
            let _e538 = w_1;
            if (_e538 <= 0f) {
                continue;
            }
            let _e540 = w_1;
            let _e541 = i_6;
            let _e547 = unnamed_1.reflectionData[(5i + (2i * _e541))][3u];
            scale = (_e540 * _e547);
            let _e549 = scale;
            let _e550 = i_6;
            param_110 = _e550;
            let _e551 = world_1;
            param_111 = _e551;
            let _e552 = r_3;
            param_112 = _e552;
            let _e553 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112));
            param_113 = _e553;
            let _e554 = pitch_3;
            param_114 = _e554;
            let _e555 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_113), (&param_114));
            let _e556 = i_6;
            param_115 = _e555;
            param_116 = f32((_e556 + 1i));
            let _e559 = (*roughness_5);
            param_117 = _e559;
            let _e560 = grid_2;
            param_118 = _e560;
            let _e561 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_115), (&param_116), (&param_117), (&param_118));
            let _e563 = prefiltered;
            prefiltered = (_e563 + (_e561 * _e549));
            let _e565 = scale;
            let _e566 = (*n_10);
            param_119 = _e566;
            let _e567 = pitch_3;
            param_120 = _e567;
            let _e568 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_119), (&param_120));
            let _e569 = i_6;
            param_121 = _e568;
            param_122 = f32((_e569 + 1i));
            let _e572 = grid_2;
            param_123 = _e572;
            let _e573 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_121), (&param_122), (&param_123));
            let _e575 = irradianceOverPi;
            irradianceOverPi = (_e575 + (_e573 * _e565));
            let _e577 = w_1;
            let _e578 = rest;
            rest = (_e578 - _e577);
            continue;
        } else {
            break;
        }
        continuing {
            let _e580 = i_6;
            i_6 = (_e580 + 1i);
        }
    }
    let _e582 = rest;
    if (_e582 > 0f) {
        let _e584 = rest;
        let _e585 = intensity;
        let _e590 = unnamed_1.hazeColors[0i][3u];
        let _e593 = r_3;
        param_124 = _e593;
        let _e594 = pitch_3;
        param_125 = _e594;
        let _e595 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_124), (&param_125));
        param_126 = _e595;
        param_127 = 0f;
        let _e596 = (*roughness_5);
        param_128 = _e596;
        let _e597 = grid_2;
        param_129 = _e597;
        let _e598 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_126), (&param_127), (&param_128), (&param_129));
        let _e600 = prefiltered;
        prefiltered = (_e600 + (_e598 * ((_e584 * _e585) * (1f - _e590))));
        let _e602 = rest;
        let _e603 = intensity;
        let _e605 = (*n_10);
        param_130 = _e605;
        let _e606 = pitch_3;
        param_131 = _e606;
        let _e607 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_130), (&param_131));
        param_132 = _e607;
        param_133 = 0f;
        let _e608 = grid_2;
        param_134 = _e608;
        let _e609 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_132), (&param_133), (&param_134));
        let _e611 = irradianceOverPi;
        irradianceOverPi = (_e611 + (_e609 * (_e602 * _e603)));
    }
    let _e614 = baked[3u];
    if (_e614 > 0f) {
        let _e616 = baked;
        let _e619 = irradianceOverPi;
        dark = min(1f, (dot(_e616.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e619, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e624 = dark;
        let _e626 = baked[3u];
        let _e628 = prefiltered;
        prefiltered = (_e628 * mix(1f, _e624, _e626));
        let _e630 = irradianceOverPi;
        let _e631 = baked;
        let _e634 = baked[3u];
        irradianceOverPi = mix(_e630, _e631.xyz, vec3(_e634));
    }
    let _e637 = (*n_10);
    param_135 = _e637;
    let _e638 = r_3;
    param_136 = _e638;
    let _e639 = (*roughness_5);
    param_137 = _e639;
    let _e640 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_135), (&param_136), (&param_137));
    liveLight = _e640;
    let _e641 = mirrorShare;
    let _e644 = traced[3u];
    traced[3u] = (_e644 * (1f - _e641));
    let _e647 = prefiltered;
    let _e649 = liveLight[3u];
    let _e652 = liveLight;
    let _e655 = traced;
    let _e658 = traced[3u];
    prefiltered = mix(((_e647 * (1f - _e649)) + _e652.xyz), _e655.xyz, vec3(_e658));
    let _e661 = (*n_10);
    let _e662 = (*v_5);
    let _e665 = (*roughness_5);
    param_138 = vec2<f32>(clamp(dot(_e661, _e662), 0f, 1f), _e665);
    let _e667 = pitch_3;
    param_139 = _e667;
    let _e668 = innerTile_u0028_vf2_u003b_f1_u003b((&param_138), (&param_139));
    lut = _e668;
    let _e669 = lut;
    let _e671 = grid_2;
    let _e673 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e669 + vec2<f32>(0f, 7f)) / _e671), 0f);
    ab_1 = _e673.xy;
    let _e675 = (*base_2);
    let _e676 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e675, vec3(_e676));
    let _e679 = f0_;
    let _e681 = ab_1[0u];
    let _e684 = ab_1[1u];
    let _e685 = (*metallic_1);
    f_2 = ((_e679 * _e681) + vec3((_e684 * mix(1f, 1f, _e685))));
    let _e690 = (*ao_1);
    let _e691 = prefiltered;
    let _e693 = f_2;
    (*reflection_1) = ((_e691 * _e690) * _e693);
    let _e695 = (*reflection_1);
    let _e696 = (*ao_1);
    let _e697 = irradianceOverPi;
    let _e699 = (*base_2);
    let _e701 = (*metallic_1);
    let _e704 = f_2;
    return (_e695 + ((((_e697 * _e696) * _e699) * (1f - _e701)) * (vec3(1f) - _e704)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e338 = (*areaShare);
    (*areaShare) = clamp(_e338, 0.000001f, 0.9999f);
    let _e340 = (*upright);
    let _e341 = (*upright);
    let _e343 = (*areaShare);
    if ((_e340 * _e341) > _e343) {
        let _e345 = (*upright);
        return max(_e345, 0f);
    }
    let _e347 = (*upright);
    let _e348 = (*upright);
    areaSlope = sqrt(max((1f - (_e347 * _e348)), 0.000001f));
    let _e353 = (*areaShare);
    areaCot = sqrt(((1f / _e353) - 1f));
    let _e357 = areaCot;
    let _e359 = (*upright);
    let _e361 = areaSlope;
    areaCut = clamp(((-(_e357) * _e359) / _e361), -1f, 1f);
    let _e364 = areaSlope;
    let _e365 = areaCut;
    let _e366 = areaCut;
    areaChord = (_e364 * sqrt((1f - (_e365 * _e366))));
    let _e371 = (*upright);
    let _e372 = areaCut;
    let _e375 = areaCot;
    let _e376 = areaChord;
    let _e379 = (*areaShare);
    let _e381 = areaChord;
    let _e382 = areaCot;
    areaSum = ((((_e371 * acos(_e372)) - (_e375 * _e376)) * _e379) + atan2(_e381, _e382));
    let _e385 = areaSum;
    let _e386 = (*areaShare);
    return max(0f, (_e385 / (3.1415927f * _e386)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_16: f32;

    let _e336 = (*a_2);
    let _e337 = (*b_1);
    areaPerp = cross(_e336, _e337);
    let _e339 = areaPerp;
    areaSine = length(_e339);
    let _e341 = areaPerp;
    let _e342 = areaSine;
    if (_e342 > 0.0001f) {
        let _e344 = areaSine;
        let _e345 = (*a_2);
        let _e346 = (*b_1);
        let _e349 = areaSine;
        local_16 = (atan2(_e344, dot(_e345, _e346)) / _e349);
    } else {
        local_16 = 1f;
    }
    let _e351 = local_16;
    return (_e341 * _e351);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_2: vec3<f32>;
    var c_7: vec3<f32>;
    var d_8: vec3<f32>;
    var total_1: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var local_17: vec3<f32>;

    let _e348 = (*areaCenter);
    let _e349 = (*areaSide);
    let _e351 = (*areaRise);
    a_3 = normalize(((_e348 - _e349) - _e351));
    let _e354 = (*areaCenter);
    let _e355 = (*areaSide);
    let _e357 = (*areaRise);
    b_2 = normalize(((_e354 + _e355) - _e357));
    let _e360 = (*areaCenter);
    let _e361 = (*areaSide);
    let _e363 = (*areaRise);
    c_7 = normalize(((_e360 + _e361) + _e363));
    let _e366 = (*areaCenter);
    let _e367 = (*areaSide);
    let _e369 = (*areaRise);
    d_8 = normalize(((_e366 - _e367) + _e369));
    let _e372 = a_3;
    param_140 = _e372;
    let _e373 = b_2;
    param_141 = _e373;
    let _e374 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    let _e375 = b_2;
    param_142 = _e375;
    let _e376 = c_7;
    param_143 = _e376;
    let _e377 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_142), (&param_143));
    let _e379 = c_7;
    param_144 = _e379;
    let _e380 = d_8;
    param_145 = _e380;
    let _e381 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    let _e383 = d_8;
    param_146 = _e383;
    let _e384 = a_3;
    param_147 = _e384;
    let _e385 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
    total_1 = ((((_e374 + _e377) + _e381) + _e385) * 0.5f);
    let _e388 = total_1;
    let _e389 = (*areaCenter);
    if (dot(_e388, _e389) < 0f) {
        let _e392 = total_1;
        local_17 = -(_e392);
    } else {
        let _e394 = total_1;
        local_17 = _e394;
    }
    let _e395 = local_17;
    return _e395;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_18: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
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
    var local_19: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_20: f32;
    var param_155: f32;
    var param_156: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e384 = (*v_6);
    let _e386 = (*n_11);
    areaMirror = reflect(-(_e384), _e386);
    let _e388 = areaMirror;
    let _e389 = (*areaFacing);
    slant_1 = dot(_e388, _e389);
    let _e391 = (*areaCenter_1);
    let _e392 = (*areaFacing);
    areaAhead = dot(_e391, _e392);
    let _e394 = slant_1;
    if (_e394 < -0.0001f) {
        let _e396 = areaAhead;
        let _e397 = slant_1;
        local_18 = (_e396 / _e397);
    } else {
        let _e399 = (*areaCenter_1);
        local_18 = (10000f * length(_e399));
    }
    let _e402 = local_18;
    reach_3 = _e402;
    let _e403 = areaMirror;
    let _e404 = reach_3;
    let _e406 = (*areaCenter_1);
    areaPoint = ((_e403 * _e404) - _e406);
    let _e408 = (*areaCenter_1);
    let _e409 = (*areaSide_1);
    let _e410 = areaPoint;
    let _e411 = (*areaSide_1);
    let _e413 = (*areaSide_1);
    let _e414 = (*areaSide_1);
    let _e420 = (*areaRise_1);
    let _e421 = areaPoint;
    let _e422 = (*areaRise_1);
    let _e424 = (*areaRise_1);
    let _e425 = (*areaRise_1);
    nearest_1 = ((_e408 + (_e409 * clamp((dot(_e410, _e411) / dot(_e413, _e414)), -1f, 1f))) + (_e420 * clamp((dot(_e421, _e422) / dot(_e424, _e425)), -1f, 1f)));
    let _e431 = nearest_1;
    l = normalize(_e431);
    let _e433 = (*v_6);
    let _e434 = l;
    param_148 = (_e433 + _e434);
    let _e436 = (*n_11);
    param_149 = _e436;
    let _e437 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    h_3 = _e437;
    let _e438 = (*n_11);
    let _e439 = l;
    nl = clamp(dot(_e438, _e439), 0f, 1f);
    let _e442 = (*n_11);
    let _e443 = (*v_6);
    nv_1 = clamp(dot(_e442, _e443), 0f, 1f);
    let _e446 = (*n_11);
    let _e447 = h_3;
    nh = clamp(dot(_e446, _e447), 0f, 1f);
    let _e450 = (*v_6);
    let _e451 = h_3;
    vh = clamp(dot(_e450, _e451), 0f, 1f);
    let _e454 = (*roughness_6);
    let _e455 = (*roughness_6);
    let _e457 = (*roughness_6);
    let _e459 = (*roughness_6);
    a2_ = (((_e454 * _e455) * _e457) * _e459);
    let _e461 = nh;
    let _e462 = nh;
    let _e465 = a2_;
    let _e466 = nh;
    let _e468 = nh;
    f_3 = ((1f - (_e461 * _e462)) + ((_e465 * _e466) * _e468));
    let _e471 = nl;
    let _e472 = nv_1;
    let _e473 = nv_1;
    let _e475 = a2_;
    let _e478 = a2_;
    let _e482 = nv_1;
    let _e483 = nl;
    let _e484 = nl;
    let _e486 = a2_;
    let _e489 = a2_;
    smith = ((_e471 * sqrt((((_e472 * _e473) * (1f - _e475)) + _e478))) + (_e482 * sqrt((((_e483 * _e484) * (1f - _e486)) + _e489))));
    let _e494 = smith;
    if (_e494 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e496 = a2_;
    let _e497 = f_3;
    let _e499 = f_3;
    let _e502 = smith;
    let _e505 = nl;
    areaLobe = (((_e496 / ((3.1415927f * _e497) * _e499)) * (0.5f / _e502)) * _e505);
    let _e507 = areaLobe;
    let _e508 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e507 * _e508), 50f))));
    let _e514 = (*roughness_6);
    areaRough = smoothstep(0.65f, 0.9f, _e514);
    let _e516 = areaRough;
    if (_e516 < 1f) {
        let _e518 = (*v_6);
        let _e519 = (*n_11);
        let _e522 = (*n_11)[0u];
        if (abs(_e522) < 0.9f) {
            let _e525 = (*n_11);
            local_19 = normalize(cross(_e525, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e528 = (*n_11);
            local_19 = normalize(cross(_e528, vec3<f32>(0f, 1f, 0f)));
        }
        param_150 = cross(_e518, _e519);
        let _e531 = local_19;
        param_151 = _e531;
        let _e532 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
        areaAcross = _e532;
        let _e533 = (*roughness_6);
        let _e535 = (*roughness_6);
        areaWide = ((2f * _e533) * _e535);
        let _e537 = areaWide;
        let _e538 = nv_1;
        areaNarrow = (_e537 * max(_e538, 0.05f));
        let _e541 = areaAcross;
        let _e542 = areaWide;
        let _e544 = (_e541 / vec3(_e542));
        let _e545 = areaAcross;
        let _e546 = areaMirror;
        let _e548 = areaNarrow;
        let _e550 = (cross(_e545, _e546) / vec3(_e548));
        let _e551 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e544.x, _e544.y, _e544.z), vec3<f32>(_e550.x, _e550.y, _e550.z), vec3<f32>(_e551.x, _e551.y, _e551.z)));
        let _e566 = areaSqueeze;
        let _e567 = (*areaCenter_1);
        let _e569 = areaSqueeze;
        let _e570 = (*areaSide_1);
        let _e572 = areaSqueeze;
        let _e573 = (*areaRise_1);
        param_152 = (_e566 * _e567);
        param_153 = (_e569 * _e570);
        param_154 = (_e572 * _e573);
        let _e575 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_152), (&param_153), (&param_154));
        areaGathered = _e575;
        let _e576 = areaGathered;
        areaShare_1 = length(_e576);
        let _e578 = areaSqueeze;
        let _e579 = l;
        areaToward = (_e578 * _e579);
        let _e581 = areaToward;
        let _e582 = areaToward;
        areaSpread = dot(_e581, _e582);
        let _e585 = areaToward[2u];
        let _e587 = areaWide;
        let _e589 = areaNarrow;
        let _e591 = areaSpread;
        let _e593 = areaSpread;
        areaDensity = (max(_e585, 0f) / ((((3.1415927f * _e587) * _e589) * _e591) * _e593));
        let _e596 = areaShare_1;
        if (_e596 > 0.000000001f) {
            let _e598 = areaShare_1;
            let _e601 = areaGathered[2u];
            let _e602 = areaShare_1;
            let _e604 = areaShare_1;
            param_155 = (_e601 / _e602);
            param_156 = (_e604 / 3.1415927f);
            let _e606 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_155), (&param_156));
            let _e608 = areaLobe;
            let _e609 = areaDensity;
            local_20 = (((_e598 / 3.1415927f) * _e606) * min((_e608 / max(_e609, 0.000000001f)), 1.5f));
        } else {
            local_20 = 0f;
        }
        let _e614 = local_20;
        areaInLobe = _e614;
        let _e615 = areaInLobe;
        let _e616 = areaFilled;
        let _e617 = areaRough;
        areaFilled = mix(_e615, _e616, _e617);
    }
    let _e619 = vh;
    schlick = pow((1f - _e619), 5f);
    let _e622 = schlick;
    let _e627 = (*base_3);
    let _e628 = schlick;
    let _e631 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e622)))), mix(_e627, vec3<f32>(1f, 1f, 1f), vec3(_e628)), vec3(_e631));
    let _e634 = areaFresnel;
    let _e635 = (*highlight);
    let _e636 = areaFilled;
    let _e639 = (*solidAngle);
    return (_e634 * (((_e635 * _e636) * 3.1415927f) / max(_e639, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_21: f32;
    var local_22: f32;
    var smokeAfter: f32;
    var local_23: f32;

    let _e340 = (*at_8);
    (*at_8) = clamp(_e340, 0f, 8f);
    let _e342 = (*at_8);
    k_4 = min(i32(_e342), 7i);
    let _e345 = k_4;
    if (_e345 == 0i) {
        local_21 = 0f;
    } else {
        let _e347 = k_4;
        if (_e347 <= 4i) {
            let _e349 = k_4;
            let _e352 = (*smokeNear)[(_e349 - 1i)];
            local_22 = _e352;
        } else {
            let _e353 = k_4;
            let _e356 = (*smokeFar)[(_e353 - 5i)];
            local_22 = _e356;
        }
        let _e357 = local_22;
        local_21 = _e357;
    }
    let _e358 = local_21;
    before_2 = _e358;
    let _e359 = k_4;
    if (_e359 < 4i) {
        let _e361 = k_4;
        let _e363 = (*smokeNear)[_e361];
        local_23 = _e363;
    } else {
        let _e364 = k_4;
        let _e367 = (*smokeFar)[(_e364 - 4i)];
        local_23 = _e367;
    }
    let _e368 = local_23;
    smokeAfter = _e368;
    let _e369 = before_2;
    let _e370 = smokeAfter;
    let _e371 = (*at_8);
    let _e372 = k_4;
    return exp(-(mix(_e369, _e370, (_e371 - f32(_e372)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e332 = (*index_2);
    let _e334 = (*index_2);
    let _e338 = textureLoad(localLightDataTexture, vec2<i32>((_e332 & 255i), (_e334 >> u32(8i))), 0i);
    return _e338;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_2: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_9: f32;
    var param_157: i32;
    var param_158: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_24: vec2<f32>;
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
    var local_25: f32;
    var local_26: f32;
    var param_159: vec4<f32>;
    var param_160: vec4<f32>;
    var param_161: f32;
    var phi_2892_: bool;
    var phi_2911_: bool;

    let _e359 = unnamed_1.localLights[1i][3u];
    let _e361 = (*i_7);
    let _e365 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e359) + (3i * (_e361 - i32(_e365))));
    let _e370 = (*ray_2);
    let _e372 = smokeMore;
    param_157 = (_e372 + 1i);
    let _e374 = lightTexel_u0028_i1_u003b((&param_157));
    let _e377 = smokeMore;
    param_158 = (_e377 + 2i);
    let _e379 = lightTexel_u0028_i1_u003b((&param_158));
    at_9 = ((length(_e370) - _e374.w) * _e379.w);
    let _e382 = at_9;
    if (_e382 <= 0f) {
        return 1f;
    }
    let _e384 = (*ray_2);
    let _e386 = (*ray_2)[0u];
    let _e389 = (*ray_2)[1u];
    let _e393 = (*ray_2)[2u];
    o_1 = (_e384 / vec3(max(((abs(_e386) + abs(_e389)) + abs(_e393)), 0.000000001f)));
    let _e400 = o_1[2u];
    if (_e400 >= 0f) {
        let _e402 = o_1;
        local_24 = _e402.xy;
    } else {
        let _e404 = o_1;
        let _e410 = o_1[0u];
        let _e414 = o_1[1u];
        local_24 = ((vec2(1f) - abs(_e404.yx)) * vec2<f32>(select(-1f, 1f, (_e410 >= 0f)), select(-1f, 1f, (_e414 >= 0f))));
    }
    let _e419 = local_24;
    q_2 = _e419;
    let _e420 = q_2;
    uv_5 = ((((_e420 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e427 = uv_5;
    first_1 = floor(_e427);
    let _e429 = uv_5;
    let _e430 = first_1;
    f_4 = (_e429 - _e430);
    let _e435 = unnamed_1.smokeMap[3i][0u];
    let _e437 = (*smokeSlot);
    let _e450 = unnamed_1.smokeMap[3i][1u];
    let _e452 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e435) + (128i * (_e437 - (i32(floor((f32(_e437) / f32(2i)))) * 2i)))), (i32(_e450) + (64i * (_e452 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_12 = 0i;
    loop {
        let _e457 = n_12;
        if (_e457 < 4i) {
            let _e459 = n_12;
            let _e461 = n_12;
            smokeStep = vec2<i32>((_e459 & 1i), (_e461 >> u32(1i)));
            let _e465 = first_1;
            let _e467 = smokeStep;
            texel_2 = (vec2<i32>(_e465) + _e467);
            let _e470 = smokeStep[0u];
            if (_e470 == 1i) {
                let _e473 = f_4[0u];
                local_25 = _e473;
            } else {
                let _e475 = f_4[0u];
                local_25 = (1f - _e475);
            }
            let _e477 = local_25;
            let _e479 = smokeStep[1u];
            if (_e479 == 1i) {
                let _e482 = f_4[1u];
                local_26 = _e482;
            } else {
                let _e484 = f_4[1u];
                local_26 = (1f - _e484);
            }
            let _e486 = local_26;
            share_1 = (_e477 * _e486);
            let _e489 = texel_2[0u];
            let _e490 = (_e489 < 0i);
            phi_2892_ = _e490;
            if !(_e490) {
                let _e493 = texel_2[0u];
                phi_2892_ = (_e493 > 63i);
            }
            let _e496 = phi_2892_;
            if _e496 {
                let _e498 = texel_2[0u];
                let _e501 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e498, 0i, 63i), (63i - _e501));
            }
            let _e505 = texel_2[1u];
            let _e506 = (_e505 < 0i);
            phi_2911_ = _e506;
            if !(_e506) {
                let _e509 = texel_2[1u];
                phi_2911_ = (_e509 > 63i);
            }
            let _e512 = phi_2911_;
            if _e512 {
                let _e514 = texel_2[0u];
                let _e517 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e514), clamp(_e517, 0i, 63i));
            }
            let _e520 = origin_1;
            let _e521 = texel_2;
            texel_2 = (_e520 + (clamp(_e521, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e525 = share_1;
            let _e526 = texel_2;
            let _e527 = textureLoad(localLightDataTexture, _e526, 0i);
            let _e529 = smokeNear_1;
            smokeNear_1 = (_e529 + (_e527 * _e525));
            let _e531 = share_1;
            let _e532 = texel_2;
            let _e534 = textureLoad(localLightDataTexture, (_e532 + vec2<i32>(1i, 0i)), 0i);
            let _e536 = smokeFar_1;
            smokeFar_1 = (_e536 + (_e534 * _e531));
            continue;
        } else {
            break;
        }
        continuing {
            let _e538 = n_12;
            n_12 = (_e538 + 1i);
        }
    }
    let _e540 = smokeNear_1;
    param_159 = _e540;
    let _e541 = smokeFar_1;
    param_160 = _e541;
    let _e542 = at_9;
    param_161 = _e542;
    let _e543 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_159), (&param_160), (&param_161));
    return _e543;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_27: f32;

    let _e333 = (*gap_3);
    if (_e333 <= 0f) {
        local_27 = 1f;
    } else {
        let _e335 = (*gap_3);
        let _e337 = lightDepth;
        local_27 = exp((-(_e335) / max(_e337, 0.000001f)));
    }
    let _e341 = local_27;
    return _e341;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e331 = lightDepth;
    return (_e331 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;
    var param_165: i32;

    let _e340 = unnamed_1.localLights[0i][0u];
    let _e343 = (*tile_1);
    at_10 = ((4i * i32(_e340)) + (4i * _e343));
    let _e346 = at_10;
    param_162 = _e346;
    let _e347 = lightTexel_u0028_i1_u003b((&param_162));
    let _e348 = at_10;
    param_163 = (_e348 + 1i);
    let _e350 = lightTexel_u0028_i1_u003b((&param_163));
    let _e351 = at_10;
    param_164 = (_e351 + 2i);
    let _e353 = lightTexel_u0028_i1_u003b((&param_164));
    let _e354 = at_10;
    param_165 = (_e354 + 3i);
    let _e356 = lightTexel_u0028_i1_u003b((&param_165));
    return mat4x4<f32>(vec4<f32>(_e347.x, _e347.y, _e347.z, _e347.w), vec4<f32>(_e350.x, _e350.y, _e350.z, _e350.w), vec4<f32>(_e353.x, _e353.y, _e353.z, _e353.w), vec4<f32>(_e356.x, _e356.y, _e356.z, _e356.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot_2: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_28: i32;
    var param_168: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_169: i32;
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
    var param_170: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_171: f32;
    var b_3: f32;
    var param_172: f32;
    var c_8: f32;
    var param_173: f32;
    var d_9: f32;
    var param_174: f32;
    var phi_4425_: bool;
    var phi_4436_: bool;

    let _e380 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e380));
    let _e384 = size_5[0u];
    tile_2 = vec2((_e384 / 6f));
    let _e387 = (*setting);
    slot = (i32(_e387) - 1i);
    let _e391 = size_5[1u];
    let _e393 = tile_2[1u];
    rows = i32(((_e391 / _e393) + 0.5f));
    let _e397 = (*distanceToLight);
    let _e400 = tile_2[0u];
    footprint = ((2f * _e397) / _e400);
    let _e402 = (*shadowSpread);
    let _e403 = footprint;
    footprint = (_e403 * _e402);
    let _e405 = surfaceNormal_1;
    param_166 = _e405;
    param_167 = vec3<f32>(0f, 1f, 0f);
    let _e406 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
    normal = _e406;
    let _e407 = normal;
    let _e408 = (*l_1);
    nl_1 = dot(_e407, _e408);
    let _e410 = nl_1;
    if (_e410 < 0f) {
        let _e412 = normal;
        normal = -(_e412);
    }
    let _e414 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e414 > 1f));
    let _e417 = world_1;
    let _e418 = shadowOffset;
    let _e420 = footprint;
    let _e421 = normal;
    let _e422 = nl_1;
    let _e423 = nl_1;
    let _e429 = towardLight;
    let _e430 = (*l_1);
    receiver = ((_e417 + _e418) + (((_e421 * sqrt(max(0f, (1f - (_e422 * _e423))))) + (_e430 * _e429)) * _e420));
    let _e435 = (*spot_2);
    if _e435 {
        local_28 = 0i;
    } else {
        let _e436 = receiver;
        let _e437 = (*position);
        param_168 = (_e436 - _e437);
        let _e439 = pointFace_u0028_vf3_u003b((&param_168));
        local_28 = _e439;
    }
    let _e440 = local_28;
    face_3 = _e440;
    let _e441 = slot;
    let _e442 = rows;
    let _e444 = face_3;
    let _e446 = slot;
    let _e447 = rows;
    cell_2 = vec2<i32>(((_e441 / _e442) + _e444), (_e446 - (i32(floor((f32(_e446) / f32(_e447)))) * _e447)));
    let _e457 = cell_2[1u];
    let _e460 = cell_2[0u];
    param_169 = ((6i * _e457) + _e460);
    let _e462 = localShadowMatrix_u0028_i1_u003b((&param_169));
    let _e463 = receiver;
    clip_3 = (_e462 * vec4<f32>(_e463.x, _e463.y, _e463.z, 1f));
    let _e470 = clip_3[3u];
    if (_e470 <= 0f) {
        return 1f;
    }
    let _e472 = clip_3;
    let _e475 = clip_3[3u];
    p_5 = (_e472.xyz / vec3(_e475));
    let _e479 = p_5[2u];
    let _e480 = (_e479 < 0f);
    phi_4425_ = _e480;
    if !(_e480) {
        let _e483 = p_5[2u];
        phi_4425_ = (_e483 > 1f);
    }
    let _e486 = phi_4425_;
    phi_4436_ = _e486;
    if !(_e486) {
        let _e488 = p_5;
        phi_4436_ = any((abs(_e488.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e494 = phi_4436_;
    if _e494 {
        return 1f;
    }
    let _e495 = p_5;
    uv_6 = ((_e495.xy * 0.5f) + vec2(0.5f));
    let _e501 = uv_6[1u];
    uv_6[1u] = (1f - _e501);
    let _e504 = uv_6;
    let _e505 = tile_2;
    texel_3 = ((_e504 * _e505) - vec2(0.5f));
    let _e509 = texel_3;
    first_2 = (floor(_e509) + vec2(0.5f));
    let _e513 = tile_2;
    let _e514 = cell_2;
    origin_2 = (_e513 * vec2<f32>(_e514));
    let _e517 = origin_2;
    let _e518 = first_2;
    let _e519 = tile_2;
    let _e524 = size_5;
    lo_4 = ((_e517 + clamp(_e518, vec2<f32>(0.5f, 0.5f), (_e519 - vec2(0.5f)))) / _e524);
    let _e526 = origin_2;
    let _e527 = first_2;
    let _e530 = tile_2;
    let _e535 = size_5;
    hi_4 = ((_e526 + clamp((_e527 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e530 - vec2(0.5f)))) / _e535);
    let _e537 = texel_3;
    f_5 = fract(_e537);
    let _e540 = p_5[2u];
    z = (_e540 - 0.0000005f);
    let _e542 = lo_4;
    let _e543 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e542, 0f);
    let _e546 = hi_4[0u];
    let _e548 = lo_4[1u];
    let _e550 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e546, _e548), 0f);
    let _e553 = lo_4[0u];
    let _e555 = hi_4[1u];
    let _e557 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e553, _e555), 0f);
    let _e559 = hi_4;
    let _e560 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e559, 0f);
    storedDepth = vec4<f32>(_e543.x, _e550.x, _e557.x, _e560.x);
    let _e563 = entersSurface_u0028_();
    lightEnters = _e563;
    let _e564 = lightEnters;
    if _e564 {
        let _e566 = cell_2[1u];
        let _e569 = cell_2[0u];
        param_170 = ((6i * _e566) + _e569);
        let _e571 = localShadowMatrix_u0028_i1_u003b((&param_170));
        m = _e571;
        let _e574 = m[0][2u];
        let _e577 = m[1][2u];
        let _e580 = m[2][2u];
        alongZ = vec3<f32>(_e574, _e577, _e580);
        let _e584 = m[0][3u];
        let _e587 = m[1][3u];
        let _e590 = m[2][3u];
        alongW = vec3<f32>(_e584, _e587, _e590);
        let _e592 = alongZ;
        let _e593 = alongW;
        let _e595 = alongW;
        let _e596 = alongW;
        slope = (dot(_e592, _e593) / dot(_e595, _e596));
        let _e601 = m[3][2u];
        let _e602 = slope;
        let _e605 = m[3][3u];
        start_2 = (_e601 - (_e602 * _e605));
        let _e609 = clip_3[3u];
        let _e610 = start_2;
        let _e611 = storedDepth;
        let _e612 = slope;
        gap_4 = (vec4(_e609) - (vec4(_e610) / min((_e611 - vec4(_e612)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e621 = gap_4[0u];
        param_171 = _e621;
        let _e622 = pastOccluder_u0028_f1_u003b((&param_171));
        a_4 = _e622;
        let _e624 = gap_4[1u];
        param_172 = _e624;
        let _e625 = pastOccluder_u0028_f1_u003b((&param_172));
        b_3 = _e625;
        let _e627 = gap_4[2u];
        param_173 = _e627;
        let _e628 = pastOccluder_u0028_f1_u003b((&param_173));
        c_8 = _e628;
        let _e630 = gap_4[3u];
        param_174 = _e630;
        let _e631 = pastOccluder_u0028_f1_u003b((&param_174));
        d_9 = _e631;
    } else {
        let _e632 = z;
        let _e634 = storedDepth[0u];
        a_4 = step(_e632, _e634);
        let _e636 = z;
        let _e638 = storedDepth[1u];
        b_3 = step(_e636, _e638);
        let _e640 = z;
        let _e642 = storedDepth[2u];
        c_8 = step(_e640, _e642);
        let _e644 = z;
        let _e646 = storedDepth[3u];
        d_9 = step(_e644, _e646);
    }
    let _e648 = a_4;
    let _e649 = b_3;
    let _e651 = f_5[0u];
    let _e653 = c_8;
    let _e654 = d_9;
    let _e656 = f_5[0u];
    let _e659 = f_5[1u];
    let _e661 = (*setting);
    return mix(mix(mix(_e648, _e649, _e651), mix(_e653, _e654, _e656), _e659), 1f, fract(_e661));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, a2_1: ptr<function, f32>, highlight_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var f_6: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_29: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e353 = (*v_7);
    let _e354 = (*l_2);
    param_175 = (_e353 + _e354);
    let _e356 = (*n_13);
    param_176 = _e356;
    let _e357 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    h_4 = _e357;
    let _e358 = (*n_13);
    let _e359 = (*l_2);
    nl_2 = clamp(dot(_e358, _e359), 0f, 1f);
    let _e362 = (*n_13);
    let _e363 = (*v_7);
    nv_2 = clamp(dot(_e362, _e363), 0f, 1f);
    let _e366 = (*n_13);
    let _e367 = h_4;
    nh_1 = clamp(dot(_e366, _e367), 0f, 1f);
    let _e370 = (*v_7);
    let _e371 = h_4;
    vh_1 = clamp(dot(_e370, _e371), 0f, 1f);
    let _e374 = nh_1;
    let _e375 = nh_1;
    let _e378 = (*a2_1);
    let _e379 = nh_1;
    let _e381 = nh_1;
    f_6 = ((1f - (_e374 * _e375)) + ((_e378 * _e379) * _e381));
    let _e384 = (*a2_1);
    let _e385 = f_6;
    let _e387 = f_6;
    distribution = (_e384 / ((3.1415927f * _e385) * _e387));
    let _e390 = nl_2;
    let _e391 = nv_2;
    let _e392 = nv_2;
    let _e394 = (*a2_1);
    let _e397 = (*a2_1);
    let _e401 = nv_2;
    let _e402 = nl_2;
    let _e403 = nl_2;
    let _e405 = (*a2_1);
    let _e408 = (*a2_1);
    smith_1 = ((_e390 * sqrt((((_e391 * _e392) * (1f - _e394)) + _e397))) + (_e401 * sqrt((((_e402 * _e403) * (1f - _e405)) + _e408))));
    let _e413 = smith_1;
    if (_e413 > 0f) {
        let _e415 = (*highlight_1);
        let _e416 = distribution;
        let _e418 = smith_1;
        local_29 = ((_e415 * _e416) * (0.5f / _e418));
    } else {
        local_29 = 0f;
    }
    let _e421 = local_29;
    specular = _e421;
    let _e422 = vh_1;
    schlick_1 = pow((1f - _e422), 5f);
    let _e425 = (*base_4);
    let _e428 = specular;
    let _e430 = schlick_1;
    dielectric = mix((_e425 / vec3(3.1415927f)), vec3(_e428), vec3((1f * (0.04f + (0.96f * _e430)))));
    let _e436 = (*base_4);
    let _e437 = schlick_1;
    let _e440 = specular;
    metal = (mix(_e436, vec3<f32>(1f, 1f, 1f), vec3(_e437)) * _e440);
    let _e442 = nl_2;
    let _e444 = dielectric;
    let _e445 = metal;
    let _e446 = (*metallic_3);
    return (mix(_e444, _e445, vec3(_e446)) * (3.1415927f * _e442));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e335 = (*scatter)[0u];
    let _e337 = (*scatter)[1u];
    let _e339 = (*scatter)[2u];
    mostScatter = max(_e335, max(_e337, _e339));
    let _e342 = (*shadow_1);
    let _e345 = mostScatter;
    let _e346 = (*scatter);
    return pow(vec3(max(_e342, 0.00001f)), clamp((vec3(_e345) / max(_e346, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, a2_2: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_179: vec3<f32>;
    var param_180: f32;
    var param_181: f32;
    var param_182: f32;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;

    let _e353 = (*v_8);
    let _e354 = (*l_3);
    param_177 = (_e353 + _e354);
    let _e356 = (*n_14);
    param_178 = _e356;
    let _e357 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    h_5 = _e357;
    let _e358 = (*n_14);
    let _e359 = (*l_3);
    let _e362 = (*smoothNormal);
    let _e363 = (*l_3);
    let _e366 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e358, _e359)), vec3(dot(_e362, _e363)), min((_e366 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e370 = facing_1;
    let _e371 = (*scatter_1);
    let _e373 = (*scatter_1);
    wrapLight = clamp(((_e370 + _e371) / (vec3(1f) + _e373)), vec3(0f), vec3(1f));
    let _e380 = wrapLight;
    let _e382 = (*scatter_1);
    let _e386 = (*scatter_1);
    let _e390 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e380, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e382)) * (vec3(2f) + _e386)) / (vec3(2f) + (_e390 * 2f)));
    let _e395 = (*v_8);
    let _e396 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e395, _e396), 0f, 1f)), 5f))));
    let _e404 = (*base_5);
    let _e405 = fresnel;
    let _e408 = wrapDiffuse;
    param_179 = vec3<f32>(0f, 0f, 0f);
    param_180 = 0f;
    let _e410 = (*a2_2);
    param_181 = _e410;
    let _e411 = (*highlight_2);
    param_182 = _e411;
    let _e412 = (*n_14);
    param_183 = _e412;
    let _e413 = (*v_8);
    param_184 = _e413;
    let _e414 = (*l_3);
    param_185 = _e414;
    let _e415 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185));
    return (((_e404 * (1f - _e405)) * _e408) + _e415);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e333 = (*width_1);
    let _e335 = (*offset);
    let _e337 = (*offset);
    let _e339 = (*width_1);
    let _e340 = (*width_1);
    return ((0.3989423f / _e333) * exp((((-0.5f * _e335) * _e337) / (_e339 * _e340))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_3: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var light_8: vec3<f32>;
    var param_186: f32;
    var param_187: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_188: f32;
    var param_189: f32;
    var edge_3: f32;
    var param_190: f32;
    var param_191: f32;
    var facing_2: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e367 = (*highlight_3);
    (*highlight_3) = (_e367 * 1f);
    let _e369 = (*t_2);
    let _e370 = (*l_4);
    sinL = clamp(dot(_e369, _e370), -1f, 1f);
    let _e373 = (*t_2);
    let _e374 = (*v_9);
    sinV = clamp(dot(_e373, _e374), -1f, 1f);
    let _e377 = sinV;
    let _e379 = sinL;
    cosD = cos((0.5f * abs((asin(_e377) - asin(_e379)))));
    let _e385 = (*l_4);
    let _e386 = sinL;
    let _e387 = (*t_2);
    lAcross = (_e385 - (_e387 * _e386));
    let _e390 = (*v_9);
    let _e391 = sinV;
    let _e392 = (*t_2);
    vAcross = (_e390 - (_e392 * _e391));
    let _e395 = lAcross;
    let _e396 = vAcross;
    let _e398 = lAcross;
    let _e399 = lAcross;
    let _e401 = vAcross;
    let _e402 = vAcross;
    cosPhi = (dot(_e395, _e396) * inverseSqrt(((dot(_e398, _e399) * dot(_e401, _e402)) + 0.000001f)));
    let _e408 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e408)), 0f, 1f));
    let _e413 = (*roughness_7);
    let _e414 = (*roughness_7);
    width_2 = max((_e413 * _e414), 0.03f);
    let _e419 = unnamed.drawFiber[1u];
    scaleLean = _e419;
    let _e420 = sinL;
    let _e421 = sinV;
    sinSum = (_e420 + _e421);
    let _e423 = (*v_9);
    let _e424 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e423, _e424))), 0f, 1f))), 5f);
    let _e432 = (*base_6);
    hairPigment = clamp(_e432, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e434 = (*highlight_3);
    let _e435 = sinSum;
    let _e436 = scaleLean;
    let _e439 = width_2;
    param_186 = _e439;
    param_187 = (_e435 + (2f * _e436));
    let _e440 = strandLobe_u0028_f1_u003b_f1_u003b((&param_186), (&param_187));
    let _e443 = cosHalf;
    let _e445 = grazeWeight;
    light_8 = vec3(((((_e434 * _e440) * 0.25f) * _e443) * (0.0465f + (0.9535f * _e445))));
    let _e450 = cosD;
    let _e452 = cosD;
    bentIndex = ((1.19f / _e450) + (0.36f * _e452));
    let _e455 = cosPhi;
    let _e458 = bentIndex;
    let _e461 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e455)) / _e458)) * _e461);
    let _e463 = cosD;
    let _e464 = h_6;
    let _e465 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e463 * sqrt(clamp((1f - (_e464 * _e465)), 0f, 1f)))), 5f))));
    let _e476 = hairPigment;
    let _e477 = h_6;
    let _e478 = h_6;
    let _e480 = bentIndex;
    let _e481 = bentIndex;
    let _e488 = cosD;
    passOnce = pow(_e476, vec3(((0.5f * sqrt(clamp((1f - ((_e477 * _e478) / (_e480 * _e481))), 0f, 1f))) / _e488)));
    let _e494 = unnamed.drawFiber[0u];
    let _e495 = width_2;
    let _e497 = sinSum;
    let _e498 = scaleLean;
    param_188 = (0.5f * _e495);
    param_189 = (_e497 - _e498);
    let _e500 = strandLobe_u0028_f1_u003b_f1_u003b((&param_188), (&param_189));
    let _e502 = cosPhi;
    let _e507 = passIn;
    let _e509 = passIn;
    let _e511 = passOnce;
    let _e513 = light_8;
    light_8 = (_e513 + (_e511 * ((((_e494 * _e500) * exp(((-3.65f * _e502) - 3.98f))) * _e507) * _e509)));
    let _e515 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e515)), 5f))));
    let _e522 = (*highlight_3);
    let _e523 = width_2;
    let _e525 = sinSum;
    let _e526 = scaleLean;
    param_190 = (2f * _e523);
    param_191 = (_e525 - (4f * _e526));
    let _e529 = strandLobe_u0028_f1_u003b_f1_u003b((&param_190), (&param_191));
    let _e531 = cosPhi;
    let _e536 = edge_3;
    let _e538 = edge_3;
    let _e540 = edge_3;
    let _e543 = hairPigment;
    let _e544 = cosD;
    let _e549 = light_8;
    light_8 = (_e549 + (pow(_e543, vec3((0.8f / _e544))) * (((((_e522 * _e529) * exp(((17f * _e531) - 16.78f))) * _e536) * _e538) * (1f - _e540))));
    let _e551 = vAcross;
    param_192 = _e551;
    let _e552 = (*v_9);
    param_193 = _e552;
    let _e553 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_192), (&param_193));
    facing_2 = _e553;
    let _e554 = facing_2;
    let _e555 = (*l_4);
    wrapLight_1 = clamp(((dot(_e554, _e555) + 1f) * 0.25f), 0f, 1f);
    let _e560 = hairPigment;
    pigmentLuma = max(dot(_e560, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e563 = hairPigment;
    let _e565 = wrapLight_1;
    let _e569 = hairPigment;
    let _e570 = pigmentLuma;
    let _e573 = (*shadow_2);
    let _e578 = light_8;
    light_8 = (_e578 + (((sqrt(_e563) * _e565) / vec3(3.1415927f)) * pow((_e569 / vec3(_e570)), vec3((1f - _e573)))));
    let _e580 = light_8;
    return (max(_e580, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_4: f32;
    var size_6: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area_3: f32;
    var local_30: vec3<f32>;
    var clearance: f32;
    var start_3: vec4<f32>;
    var k_5: i32;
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
    var phi_1838_: bool;
    var phi_1846_: bool;
    var phi_1892_: bool;
    var phi_2033_: bool;
    var phi_2040_: bool;
    var phi_2093_: bool;

    let _e364 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e364;
    let _e367 = unnamed.drawThin[3u];
    let _e368 = reach_4;
    if (_e367 >= _e368) {
        return 1f;
    }
    let _e370 = reach_4;
    let _e372 = (NO_CONTACT_SHADOWS || (_e370 <= 0f));
    phi_1838_ = _e372;
    if !(_e372) {
        let _e376 = unnamed.drawLayers[1u];
        phi_1838_ = (_e376 > 0.5f);
    }
    let _e379 = phi_1838_;
    phi_1846_ = _e379;
    if !(_e379) {
        let _e381 = (*n_15);
        let _e382 = (*l_5);
        phi_1846_ = (dot(_e381, _e382) <= 0f);
    }
    let _e386 = phi_1846_;
    if _e386 {
        return 1f;
    }
    let _e387 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e387));
    let _e391 = unnamed_1.cameraViewProjection;
    let _e392 = (*p_6);
    origin_3 = (_e391 * vec4<f32>(_e392.x, _e392.y, _e392.z, 1f));
    let _e399 = unnamed_1.cameraViewProjection;
    let _e400 = (*l_5);
    let _e401 = reach_4;
    let _e402 = (_e400 * _e401);
    delta = (_e399 * vec4<f32>(_e402.x, _e402.y, _e402.z, 0f));
    let _e408 = origin_3;
    let _e409 = delta;
    end = (_e408 + _e409);
    let _e412 = origin_3[3u];
    let _e413 = (_e412 <= 0f);
    phi_1892_ = _e413;
    if !(_e413) {
        let _e416 = end[3u];
        phi_1892_ = (_e416 <= 0f);
    }
    let _e419 = phi_1892_;
    if _e419 {
        return 1f;
    }
    let _e420 = origin_3;
    let _e423 = origin_3[3u];
    screen = (_e420.xy / vec2(_e423));
    let _e426 = end;
    let _e429 = end[3u];
    let _e432 = screen;
    let _e434 = size_6;
    pixels = length((((_e426.xy / vec2(_e429)) - _e432) * (_e434 * 0.5f)));
    let _e438 = pixels;
    if (_e438 <= 1f) {
        return 1f;
    }
    let _e440 = pixels;
    weight_1 = smoothstep(1f, 4f, _e440);
    let _e442 = (*dpdx_);
    let _e443 = (*dpdy_);
    plane = cross(_e442, _e443);
    let _e445 = plane;
    let _e446 = plane;
    area_3 = dot(_e445, _e446);
    let _e448 = area_3;
    if (_e448 > 0.00000000000000000001f) {
        let _e450 = plane;
        let _e451 = area_3;
        local_30 = (_e450 * inverseSqrt(_e451));
    } else {
        let _e454 = (*n_15);
        local_30 = _e454;
    }
    let _e455 = local_30;
    plane = _e455;
    let _e456 = plane;
    let _e457 = (*l_5);
    if (dot(_e456, _e457) < 0f) {
        let _e460 = plane;
        plane = -(_e460);
    }
    let _e462 = reach_4;
    let _e464 = (*dpdx_);
    let _e466 = (*dpdy_);
    clearance = max((0.01f * _e462), (0.1f * min(length(_e464), length(_e466))));
    let _e471 = origin_3;
    let _e473 = unnamed_1.cameraViewProjection;
    let _e474 = plane;
    let _e475 = reach_4;
    let _e477 = (_e474 * (0.02f * _e475));
    start_3 = (_e471 + (_e473 * vec4<f32>(_e477.x, _e477.y, _e477.z, 0f)));
    k_5 = 1i;
    loop {
        let _e484 = k_5;
        if (_e484 <= 8i) {
            let _e486 = k_5;
            t_3 = (f32(_e486) / 8f);
            let _e489 = t_3;
            let _e490 = reach_4;
            let _e494 = unnamed.drawThin[3u];
            if ((_e489 * _e490) <= _e494) {
                continue;
            }
            let _e496 = start_3;
            let _e497 = delta;
            let _e498 = t_3;
            clip_4 = (_e496 + (_e497 * _e498));
            let _e502 = clip_4[3u];
            if (_e502 <= 0f) {
                break;
            }
            let _e504 = clip_4;
            let _e507 = clip_4[3u];
            ndc_5 = (_e504.xyz / vec3(_e507));
            let _e510 = ndc_5;
            let _e514 = any((abs(_e510.xy) > vec2<f32>(1f, 1f)));
            phi_2033_ = _e514;
            if !(_e514) {
                let _e517 = ndc_5[2u];
                phi_2033_ = (_e517 < 0f);
            }
            let _e520 = phi_2033_;
            phi_2040_ = _e520;
            if !(_e520) {
                let _e523 = ndc_5[2u];
                phi_2040_ = (_e523 > 1f);
            }
            let _e526 = phi_2040_;
            if _e526 {
                break;
            }
            let _e527 = ndc_5;
            let _e532 = size_6;
            let _e534 = size_6;
            let _e541 = size_6;
            uv_7 = ((floor(clamp((((_e527.xy * 0.5f) + vec2(0.5f)) * _e532), vec2<f32>(0f, 0f), (_e534 - vec2(1f)))) + vec2(0.5f)) / _e541);
            let _e543 = uv_7;
            center_1 = ((_e543 * 2f) - vec2(1f));
            let _e548 = uv_7[1u];
            uv_7[1u] = (1f - _e548);
            let _e551 = uv_7;
            let _e552 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e551, 0f);
            d_10 = _e552.x;
            let _e554 = d_10;
            let _e556 = ndc_5[2u];
            if (_e554 <= _e556) {
                continue;
            }
            let _e560 = unnamed.drawLayers[3u];
            let _e561 = (_e560 > 0.5f);
            phi_2093_ = _e561;
            if _e561 {
                let _e562 = d_10;
                phi_2093_ = ((bitcast<u32>(_e562) & 1u) != 0u);
            }
            let _e567 = phi_2093_;
            if _e567 {
                continue;
            }
            let _e568 = uv_7;
            let _e569 = size_6;
            let _e571 = gl_FragCoord_1;
            offset_1 = ((_e568 * _e569) - _e571.xy);
            let _e575 = gl_FragCoord_1[2u];
            let _e576 = (*depthSlope);
            let _e577 = offset_1;
            expected = (_e575 + dot(_e576, _e577));
            let _e580 = d_10;
            let _e581 = expected;
            let _e585 = gl_FragCoord_1[2u];
            let _e589 = offset_1[0u];
            let _e593 = offset_1[1u];
            if (abs((_e580 - _e581)) <= ((0.0000001f + (0.000002f * _e585)) * ((1f + abs(_e589)) + abs(_e593)))) {
                continue;
            }
            let _e599 = unnamed_1.cameraInverse;
            let _e600 = center_1;
            let _e601 = d_10;
            hit_3 = (_e599 * vec4<f32>(_e600.x, _e600.y, _e601, 1f));
            let _e607 = hit_3[3u];
            let _e608 = hit_3;
            let _e611 = (_e608.xyz / vec3(_e607));
            hit_3[0u] = _e611.x;
            hit_3[1u] = _e611.y;
            hit_3[2u] = _e611.z;
            let _e618 = hit_3;
            let _e620 = (*p_6);
            let _e622 = plane;
            let _e624 = clearance;
            if (dot((_e618.xyz - _e620), _e622) <= _e624) {
                continue;
            }
            let _e626 = (*p_6);
            let _e627 = plane;
            let _e629 = (*l_5);
            let _e630 = t_3;
            let _e633 = reach_4;
            q_3 = (_e626 + (((_e627 * 0.02f) + (_e629 * _e630)) * _e633));
            let _e637 = unnamed.camera;
            let _e639 = q_3;
            let _e642 = unnamed.camera;
            let _e644 = hit_3;
            gap_5 = (distance(_e637.xyz, _e639) - distance(_e642.xyz, _e644.xyz));
            let _e648 = gap_5;
            let _e649 = reach_4;
            let _e652 = gap_5;
            let _e653 = reach_4;
            if ((_e648 > (0.01f * _e649)) && (_e652 < _e653)) {
                let _e656 = k_5;
                let _e660 = weight_1;
                return mix(1f, (f32((_e656 - 1i)) / 8f), _e660);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e662 = k_5;
            k_5 = (_e662 + 1i);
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
    var local_31: vec2<f32>;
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
    var local_32: f32;
    var param_194: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_33: f32;
    var param_195: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_34: f32;
    var param_196: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_35: f32;
    var param_197: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_36: f32;
    var param_198: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_37: f32;
    var param_199: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_38: f32;
    var param_200: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_39: f32;
    var param_201: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_40: f32;
    var param_202: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_41: f32;
    var param_203: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_42: f32;
    var param_204: f32;
    var offset_13: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;
    var d_22: f32;
    var local_43: f32;
    var param_205: f32;

    let _e428 = (*i_8);
    let _e431 = unnamed_1.cascadeTexels[_e428];
    texel_4 = _e431;
    let _e434 = unnamed_1.cascadeView[3u];
    count_4 = _e434;
    let _e435 = textureDimensions(shadowMapTexture, 0i);
    size_7 = f32(vec2<i32>(_e435).y);
    let _e441 = unnamed_1.cascadeSettings[1u];
    let _e442 = texel_4;
    let _e443 = size_7;
    let _e446 = size_7;
    radius = max((_e441 / (_e442 * _e443)), (1.5f / _e446));
    let _e449 = (*i_8);
    let _e452 = unnamed_1.cascadeMatrices[_e449];
    m_1 = _e452;
    let _e453 = m_1;
    let _e454 = (*p_7);
    let _e455 = (*n_16);
    let _e456 = texel_4;
    let _e459 = (_e454 + (_e455 * (1.4f * _e456)));
    c_9 = (_e453 * vec4<f32>(_e459.x, _e459.y, _e459.z, 1f));
    let _e465 = m_1;
    let _e466 = (*dpdx_1);
    ex = (_e465 * vec4<f32>(_e466.x, _e466.y, _e466.z, 0f)).xyz;
    let _e473 = m_1;
    let _e474 = (*dpdy_1);
    ey = (_e473 * vec4<f32>(_e474.x, _e474.y, _e474.z, 0f)).xyz;
    let _e481 = ex;
    ux = (_e481.xy * 0.5f);
    let _e484 = ey;
    uy = (_e484.xy * 0.5f);
    let _e487 = c_9;
    uv_8 = ((_e487.xy * 0.5f) + vec2(0.5f));
    let _e493 = uv_8[1u];
    uv_8[1u] = (1f - _e493);
    let _e497 = ux[1u];
    ux[1u] = -(_e497);
    let _e501 = uy[1u];
    uy[1u] = -(_e501);
    let _e505 = ux[0u];
    let _e507 = uy[1u];
    let _e510 = ux[1u];
    let _e512 = uy[0u];
    det = ((_e505 * _e507) - (_e510 * _e512));
    let _e515 = det;
    if (abs(_e515) > 0.00000000000001f) {
        let _e519 = ex[2u];
        let _e521 = uy[1u];
        let _e524 = ey[2u];
        let _e526 = ux[1u];
        let _e530 = ey[2u];
        let _e532 = ux[0u];
        let _e535 = ex[2u];
        let _e537 = uy[0u];
        let _e541 = det;
        local_31 = (vec2<f32>(((_e519 * _e521) - (_e524 * _e526)), ((_e530 * _e532) - (_e535 * _e537))) / vec2(_e541));
    } else {
        local_31 = vec2<f32>(0f, 0f);
    }
    let _e544 = local_31;
    slope_1 = _e544;
    let _e545 = radius;
    let _e547 = texel_4;
    let _e549 = size_7;
    let _e551 = (*i_8);
    let _e554 = unnamed_1.cascadeDepths[_e551];
    limit_2 = ((((4f * _e545) * _e547) * _e549) / _e554);
    let _e557 = c_9[2u];
    let _e558 = texel_4;
    let _e560 = (*i_8);
    let _e563 = unnamed_1.cascadeDepths[_e560];
    let _e566 = slope_1;
    let _e568 = size_7;
    let _e570 = limit_2;
    z_1 = ((_e557 - ((0.6f * _e558) / _e563)) - min((length(_e566) / _e568), _e570));
    let _e573 = size_7;
    lo_5 = vec2((0.5f / _e573));
    let _e576 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e576);
    v_10 = 0f;
    let _e578 = entersSurface_u0028_();
    lightEnters_1 = _e578;
    let _e579 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e579);
    let _e581 = uv_8;
    let _e582 = offset_2;
    let _e584 = lo_5;
    let _e585 = hi_5;
    q_4 = clamp((_e581 + _e582), _e584, _e585);
    let _e587 = z_1;
    let _e588 = slope_1;
    let _e589 = offset_2;
    let _e591 = limit_2;
    let _e593 = limit_2;
    plane_1 = (_e587 + clamp(dot(_e588, _e589), -(_e591), _e593));
    let _e596 = (*i_8);
    let _e599 = q_4[0u];
    let _e601 = count_4;
    let _e604 = q_4[1u];
    let _e606 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e596) + _e599) / _e601), _e604), 0f);
    d_11 = _e606.x;
    let _e608 = lightEnters_1;
    if _e608 {
        let _e609 = plane_1;
        let _e610 = d_11;
        let _e612 = (*i_8);
        let _e615 = unnamed_1.cascadeDepths[_e612];
        param_194 = ((_e609 - _e610) * _e615);
        let _e617 = pastOccluder_u0028_f1_u003b((&param_194));
        local_32 = _e617;
    } else {
        let _e618 = plane_1;
        let _e619 = d_11;
        local_32 = step(_e618, _e619);
    }
    let _e621 = local_32;
    let _e622 = v_10;
    v_10 = (_e622 + _e621);
    let _e624 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e624);
    let _e626 = uv_8;
    let _e627 = offset_3;
    let _e629 = lo_5;
    let _e630 = hi_5;
    q_5 = clamp((_e626 + _e627), _e629, _e630);
    let _e632 = z_1;
    let _e633 = slope_1;
    let _e634 = offset_3;
    let _e636 = limit_2;
    let _e638 = limit_2;
    plane_2 = (_e632 + clamp(dot(_e633, _e634), -(_e636), _e638));
    let _e641 = (*i_8);
    let _e644 = q_5[0u];
    let _e646 = count_4;
    let _e649 = q_5[1u];
    let _e651 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e641) + _e644) / _e646), _e649), 0f);
    d_12 = _e651.x;
    let _e653 = lightEnters_1;
    if _e653 {
        let _e654 = plane_2;
        let _e655 = d_12;
        let _e657 = (*i_8);
        let _e660 = unnamed_1.cascadeDepths[_e657];
        param_195 = ((_e654 - _e655) * _e660);
        let _e662 = pastOccluder_u0028_f1_u003b((&param_195));
        local_33 = _e662;
    } else {
        let _e663 = plane_2;
        let _e664 = d_12;
        local_33 = step(_e663, _e664);
    }
    let _e666 = local_33;
    let _e667 = v_10;
    v_10 = (_e667 + _e666);
    let _e669 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e669);
    let _e671 = uv_8;
    let _e672 = offset_4;
    let _e674 = lo_5;
    let _e675 = hi_5;
    q_6 = clamp((_e671 + _e672), _e674, _e675);
    let _e677 = z_1;
    let _e678 = slope_1;
    let _e679 = offset_4;
    let _e681 = limit_2;
    let _e683 = limit_2;
    plane_3 = (_e677 + clamp(dot(_e678, _e679), -(_e681), _e683));
    let _e686 = (*i_8);
    let _e689 = q_6[0u];
    let _e691 = count_4;
    let _e694 = q_6[1u];
    let _e696 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e686) + _e689) / _e691), _e694), 0f);
    d_13 = _e696.x;
    let _e698 = lightEnters_1;
    if _e698 {
        let _e699 = plane_3;
        let _e700 = d_13;
        let _e702 = (*i_8);
        let _e705 = unnamed_1.cascadeDepths[_e702];
        param_196 = ((_e699 - _e700) * _e705);
        let _e707 = pastOccluder_u0028_f1_u003b((&param_196));
        local_34 = _e707;
    } else {
        let _e708 = plane_3;
        let _e709 = d_13;
        local_34 = step(_e708, _e709);
    }
    let _e711 = local_34;
    let _e712 = v_10;
    v_10 = (_e712 + _e711);
    let _e714 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e714);
    let _e716 = uv_8;
    let _e717 = offset_5;
    let _e719 = lo_5;
    let _e720 = hi_5;
    q_7 = clamp((_e716 + _e717), _e719, _e720);
    let _e722 = z_1;
    let _e723 = slope_1;
    let _e724 = offset_5;
    let _e726 = limit_2;
    let _e728 = limit_2;
    plane_4 = (_e722 + clamp(dot(_e723, _e724), -(_e726), _e728));
    let _e731 = (*i_8);
    let _e734 = q_7[0u];
    let _e736 = count_4;
    let _e739 = q_7[1u];
    let _e741 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e731) + _e734) / _e736), _e739), 0f);
    d_14 = _e741.x;
    let _e743 = lightEnters_1;
    if _e743 {
        let _e744 = plane_4;
        let _e745 = d_14;
        let _e747 = (*i_8);
        let _e750 = unnamed_1.cascadeDepths[_e747];
        param_197 = ((_e744 - _e745) * _e750);
        let _e752 = pastOccluder_u0028_f1_u003b((&param_197));
        local_35 = _e752;
    } else {
        let _e753 = plane_4;
        let _e754 = d_14;
        local_35 = step(_e753, _e754);
    }
    let _e756 = local_35;
    let _e757 = v_10;
    v_10 = (_e757 + _e756);
    let _e759 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e759);
    let _e761 = uv_8;
    let _e762 = offset_6;
    let _e764 = lo_5;
    let _e765 = hi_5;
    q_8 = clamp((_e761 + _e762), _e764, _e765);
    let _e767 = z_1;
    let _e768 = slope_1;
    let _e769 = offset_6;
    let _e771 = limit_2;
    let _e773 = limit_2;
    plane_5 = (_e767 + clamp(dot(_e768, _e769), -(_e771), _e773));
    let _e776 = (*i_8);
    let _e779 = q_8[0u];
    let _e781 = count_4;
    let _e784 = q_8[1u];
    let _e786 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e776) + _e779) / _e781), _e784), 0f);
    d_15 = _e786.x;
    let _e788 = lightEnters_1;
    if _e788 {
        let _e789 = plane_5;
        let _e790 = d_15;
        let _e792 = (*i_8);
        let _e795 = unnamed_1.cascadeDepths[_e792];
        param_198 = ((_e789 - _e790) * _e795);
        let _e797 = pastOccluder_u0028_f1_u003b((&param_198));
        local_36 = _e797;
    } else {
        let _e798 = plane_5;
        let _e799 = d_15;
        local_36 = step(_e798, _e799);
    }
    let _e801 = local_36;
    let _e802 = v_10;
    v_10 = (_e802 + _e801);
    let _e804 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e804);
    let _e806 = uv_8;
    let _e807 = offset_7;
    let _e809 = lo_5;
    let _e810 = hi_5;
    q_9 = clamp((_e806 + _e807), _e809, _e810);
    let _e812 = z_1;
    let _e813 = slope_1;
    let _e814 = offset_7;
    let _e816 = limit_2;
    let _e818 = limit_2;
    plane_6 = (_e812 + clamp(dot(_e813, _e814), -(_e816), _e818));
    let _e821 = (*i_8);
    let _e824 = q_9[0u];
    let _e826 = count_4;
    let _e829 = q_9[1u];
    let _e831 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e821) + _e824) / _e826), _e829), 0f);
    d_16 = _e831.x;
    let _e833 = lightEnters_1;
    if _e833 {
        let _e834 = plane_6;
        let _e835 = d_16;
        let _e837 = (*i_8);
        let _e840 = unnamed_1.cascadeDepths[_e837];
        param_199 = ((_e834 - _e835) * _e840);
        let _e842 = pastOccluder_u0028_f1_u003b((&param_199));
        local_37 = _e842;
    } else {
        let _e843 = plane_6;
        let _e844 = d_16;
        local_37 = step(_e843, _e844);
    }
    let _e846 = local_37;
    let _e847 = v_10;
    v_10 = (_e847 + _e846);
    let _e849 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e849);
    let _e851 = uv_8;
    let _e852 = offset_8;
    let _e854 = lo_5;
    let _e855 = hi_5;
    q_10 = clamp((_e851 + _e852), _e854, _e855);
    let _e857 = z_1;
    let _e858 = slope_1;
    let _e859 = offset_8;
    let _e861 = limit_2;
    let _e863 = limit_2;
    plane_7 = (_e857 + clamp(dot(_e858, _e859), -(_e861), _e863));
    let _e866 = (*i_8);
    let _e869 = q_10[0u];
    let _e871 = count_4;
    let _e874 = q_10[1u];
    let _e876 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e866) + _e869) / _e871), _e874), 0f);
    d_17 = _e876.x;
    let _e878 = lightEnters_1;
    if _e878 {
        let _e879 = plane_7;
        let _e880 = d_17;
        let _e882 = (*i_8);
        let _e885 = unnamed_1.cascadeDepths[_e882];
        param_200 = ((_e879 - _e880) * _e885);
        let _e887 = pastOccluder_u0028_f1_u003b((&param_200));
        local_38 = _e887;
    } else {
        let _e888 = plane_7;
        let _e889 = d_17;
        local_38 = step(_e888, _e889);
    }
    let _e891 = local_38;
    let _e892 = v_10;
    v_10 = (_e892 + _e891);
    let _e894 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e894);
    let _e896 = uv_8;
    let _e897 = offset_9;
    let _e899 = lo_5;
    let _e900 = hi_5;
    q_11 = clamp((_e896 + _e897), _e899, _e900);
    let _e902 = z_1;
    let _e903 = slope_1;
    let _e904 = offset_9;
    let _e906 = limit_2;
    let _e908 = limit_2;
    plane_8 = (_e902 + clamp(dot(_e903, _e904), -(_e906), _e908));
    let _e911 = (*i_8);
    let _e914 = q_11[0u];
    let _e916 = count_4;
    let _e919 = q_11[1u];
    let _e921 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e911) + _e914) / _e916), _e919), 0f);
    d_18 = _e921.x;
    let _e923 = lightEnters_1;
    if _e923 {
        let _e924 = plane_8;
        let _e925 = d_18;
        let _e927 = (*i_8);
        let _e930 = unnamed_1.cascadeDepths[_e927];
        param_201 = ((_e924 - _e925) * _e930);
        let _e932 = pastOccluder_u0028_f1_u003b((&param_201));
        local_39 = _e932;
    } else {
        let _e933 = plane_8;
        let _e934 = d_18;
        local_39 = step(_e933, _e934);
    }
    let _e936 = local_39;
    let _e937 = v_10;
    v_10 = (_e937 + _e936);
    let _e939 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e939);
    let _e941 = uv_8;
    let _e942 = offset_10;
    let _e944 = lo_5;
    let _e945 = hi_5;
    q_12 = clamp((_e941 + _e942), _e944, _e945);
    let _e947 = z_1;
    let _e948 = slope_1;
    let _e949 = offset_10;
    let _e951 = limit_2;
    let _e953 = limit_2;
    plane_9 = (_e947 + clamp(dot(_e948, _e949), -(_e951), _e953));
    let _e956 = (*i_8);
    let _e959 = q_12[0u];
    let _e961 = count_4;
    let _e964 = q_12[1u];
    let _e966 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e956) + _e959) / _e961), _e964), 0f);
    d_19 = _e966.x;
    let _e968 = lightEnters_1;
    if _e968 {
        let _e969 = plane_9;
        let _e970 = d_19;
        let _e972 = (*i_8);
        let _e975 = unnamed_1.cascadeDepths[_e972];
        param_202 = ((_e969 - _e970) * _e975);
        let _e977 = pastOccluder_u0028_f1_u003b((&param_202));
        local_40 = _e977;
    } else {
        let _e978 = plane_9;
        let _e979 = d_19;
        local_40 = step(_e978, _e979);
    }
    let _e981 = local_40;
    let _e982 = v_10;
    v_10 = (_e982 + _e981);
    let _e984 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e984);
    let _e986 = uv_8;
    let _e987 = offset_11;
    let _e989 = lo_5;
    let _e990 = hi_5;
    q_13 = clamp((_e986 + _e987), _e989, _e990);
    let _e992 = z_1;
    let _e993 = slope_1;
    let _e994 = offset_11;
    let _e996 = limit_2;
    let _e998 = limit_2;
    plane_10 = (_e992 + clamp(dot(_e993, _e994), -(_e996), _e998));
    let _e1001 = (*i_8);
    let _e1004 = q_13[0u];
    let _e1006 = count_4;
    let _e1009 = q_13[1u];
    let _e1011 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1001) + _e1004) / _e1006), _e1009), 0f);
    d_20 = _e1011.x;
    let _e1013 = lightEnters_1;
    if _e1013 {
        let _e1014 = plane_10;
        let _e1015 = d_20;
        let _e1017 = (*i_8);
        let _e1020 = unnamed_1.cascadeDepths[_e1017];
        param_203 = ((_e1014 - _e1015) * _e1020);
        let _e1022 = pastOccluder_u0028_f1_u003b((&param_203));
        local_41 = _e1022;
    } else {
        let _e1023 = plane_10;
        let _e1024 = d_20;
        local_41 = step(_e1023, _e1024);
    }
    let _e1026 = local_41;
    let _e1027 = v_10;
    v_10 = (_e1027 + _e1026);
    let _e1029 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1029);
    let _e1031 = uv_8;
    let _e1032 = offset_12;
    let _e1034 = lo_5;
    let _e1035 = hi_5;
    q_14 = clamp((_e1031 + _e1032), _e1034, _e1035);
    let _e1037 = z_1;
    let _e1038 = slope_1;
    let _e1039 = offset_12;
    let _e1041 = limit_2;
    let _e1043 = limit_2;
    plane_11 = (_e1037 + clamp(dot(_e1038, _e1039), -(_e1041), _e1043));
    let _e1046 = (*i_8);
    let _e1049 = q_14[0u];
    let _e1051 = count_4;
    let _e1054 = q_14[1u];
    let _e1056 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1046) + _e1049) / _e1051), _e1054), 0f);
    d_21 = _e1056.x;
    let _e1058 = lightEnters_1;
    if _e1058 {
        let _e1059 = plane_11;
        let _e1060 = d_21;
        let _e1062 = (*i_8);
        let _e1065 = unnamed_1.cascadeDepths[_e1062];
        param_204 = ((_e1059 - _e1060) * _e1065);
        let _e1067 = pastOccluder_u0028_f1_u003b((&param_204));
        local_42 = _e1067;
    } else {
        let _e1068 = plane_11;
        let _e1069 = d_21;
        local_42 = step(_e1068, _e1069);
    }
    let _e1071 = local_42;
    let _e1072 = v_10;
    v_10 = (_e1072 + _e1071);
    let _e1074 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1074);
    let _e1076 = uv_8;
    let _e1077 = offset_13;
    let _e1079 = lo_5;
    let _e1080 = hi_5;
    q_15 = clamp((_e1076 + _e1077), _e1079, _e1080);
    let _e1082 = z_1;
    let _e1083 = slope_1;
    let _e1084 = offset_13;
    let _e1086 = limit_2;
    let _e1088 = limit_2;
    plane_12 = (_e1082 + clamp(dot(_e1083, _e1084), -(_e1086), _e1088));
    let _e1091 = (*i_8);
    let _e1094 = q_15[0u];
    let _e1096 = count_4;
    let _e1099 = q_15[1u];
    let _e1101 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1091) + _e1094) / _e1096), _e1099), 0f);
    d_22 = _e1101.x;
    let _e1103 = lightEnters_1;
    if _e1103 {
        let _e1104 = plane_12;
        let _e1105 = d_22;
        let _e1107 = (*i_8);
        let _e1110 = unnamed_1.cascadeDepths[_e1107];
        param_205 = ((_e1104 - _e1105) * _e1110);
        let _e1112 = pastOccluder_u0028_f1_u003b((&param_205));
        local_43 = _e1112;
    } else {
        let _e1113 = plane_12;
        let _e1114 = d_22;
        local_43 = step(_e1113, _e1114);
    }
    let _e1116 = local_43;
    let _e1117 = v_10;
    v_10 = (_e1117 + _e1116);
    let _e1119 = v_10;
    return (_e1119 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_11: f32;
    var param_206: i32;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_44: f32;
    var local_45: f32;
    var param_211: i32;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;

    let _e355 = (*p_8);
    let _e357 = unnamed.camera;
    let _e361 = unnamed_1.cascadeView;
    depth = dot((_e355 - _e357.xyz), _e361.xyz);
    let _e366 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e366);
    let _e370 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e370;
    i_9 = 0i;
    loop {
        let _e371 = i_9;
        if (_e371 < 4i) {
            let _e373 = i_9;
            let _e374 = count_5;
            if (_e373 >= _e374) {
                break;
            }
            let _e376 = i_9;
            let _e379 = unnamed_1.cascadeSplits[_e376];
            split = _e379;
            let _e380 = depth;
            let _e381 = split;
            if (_e380 <= _e381) {
                let _e383 = i_9;
                param_206 = _e383;
                let _e384 = (*p_8);
                param_207 = _e384;
                let _e385 = (*n_17);
                param_208 = _e385;
                let _e386 = (*dpdx_2);
                param_209 = _e386;
                let _e387 = (*dpdy_2);
                param_210 = _e387;
                let _e388 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
                v_11 = _e388;
                let _e389 = split;
                let _e390 = previous_1;
                let _e394 = unnamed_1.cascadeSettings[0u];
                band = ((_e389 - _e390) * _e394);
                let _e396 = band;
                if (_e396 > 0f) {
                    let _e398 = split;
                    let _e399 = band;
                    let _e401 = split;
                    let _e402 = depth;
                    local_44 = smoothstep((_e398 - _e399), _e401, _e402);
                } else {
                    local_44 = 0f;
                }
                let _e404 = local_44;
                f_7 = _e404;
                let _e405 = f_7;
                if (_e405 > 0f) {
                    let _e407 = v_11;
                    let _e408 = i_9;
                    let _e410 = count_5;
                    if ((_e408 + 1i) < _e410) {
                        let _e412 = i_9;
                        param_211 = (_e412 + 1i);
                        let _e414 = (*p_8);
                        param_212 = _e414;
                        let _e415 = (*n_17);
                        param_213 = _e415;
                        let _e416 = (*dpdx_2);
                        param_214 = _e416;
                        let _e417 = (*dpdy_2);
                        param_215 = _e417;
                        let _e418 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214), (&param_215));
                        local_45 = _e418;
                    } else {
                        local_45 = 1f;
                    }
                    let _e419 = local_45;
                    let _e420 = f_7;
                    v_11 = mix(_e407, _e419, _e420);
                }
                let _e422 = v_11;
                return _e422;
            }
            let _e423 = split;
            previous_1 = _e423;
            continue;
        } else {
            break;
        }
        continuing {
            let _e424 = i_9;
            i_9 = (_e424 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_23: f32;
    var local_46: f32;
    var param_216: f32;

    let _e337 = (*uv_9);
    let _e338 = textureSample(shadowMapTexture, shadowMapSampler, _e337);
    d_23 = _e338.x;
    let _e340 = entersSurface_u0028_();
    if _e340 {
        let _e341 = (*z_2);
        let _e342 = d_23;
        let _e344 = (*range_1);
        param_216 = ((_e341 - _e342) * _e344);
        let _e346 = pastOccluder_u0028_f1_u003b((&param_216));
        local_46 = _e346;
    } else {
        let _e347 = (*z_2);
        let _e348 = d_23;
        local_46 = step(_e347, _e348);
    }
    let _e350 = local_46;
    return _e350;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_24: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_12: f32;
    var param_217: f32;
    var param_218: vec2<f32>;
    var param_219: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_220: f32;
    var param_221: vec2<f32>;
    var param_222: f32;
    var param_223: f32;
    var param_224: vec2<f32>;
    var param_225: f32;
    var param_226: f32;
    var param_227: vec2<f32>;
    var param_228: f32;
    var param_229: f32;
    var param_230: vec2<f32>;
    var param_231: f32;
    var phi_680_: bool;
    var phi_687_: bool;

    let _e355 = (*p_9);
    let _e357 = (*p_9);
    edge_4 = min(_e355.xy, (vec2(1f) - _e357.xy));
    let _e363 = edge_4[0u];
    let _e365 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e363, _e365));
    let _e368 = fade_1;
    let _e369 = (_e368 == 0f);
    phi_680_ = _e369;
    if !(_e369) {
        let _e372 = (*p_9)[2u];
        phi_680_ = (_e372 < 0f);
    }
    let _e375 = phi_680_;
    phi_687_ = _e375;
    if !(_e375) {
        let _e378 = (*p_9)[2u];
        phi_687_ = (_e378 > 1f);
    }
    let _e381 = phi_687_;
    if _e381 {
        return 1f;
    }
    let _e382 = textureDimensions(shadowMapTexture, 0i);
    d_24 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e382)));
    let _e388 = (*p_9)[2u];
    z_3 = (_e388 - 0.00024f);
    range_2 = 0f;
    let _e393 = unnamed.drawLightProjection[0][2u];
    let _e397 = unnamed.drawLightProjection[1][2u];
    let _e401 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e393, _e397, _e401)), 0.000001f));
    let _e406 = z_3;
    param_217 = _e406;
    let _e407 = (*p_9);
    param_218 = _e407.xy;
    let _e409 = range_2;
    param_219 = _e409;
    let _e410 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_217), (&param_218), (&param_219));
    v_12 = _e410;
    let _e411 = d_24;
    a_5 = (_e411 * vec2<f32>(0.53f, 1.23f));
    let _e413 = d_24;
    b_4 = (_e413 * vec2<f32>(1.23f, -0.53f));
    let _e415 = (*p_9);
    let _e417 = a_5;
    let _e419 = z_3;
    param_220 = _e419;
    param_221 = (_e415.xy + _e417);
    let _e420 = range_2;
    param_222 = _e420;
    let _e421 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_220), (&param_221), (&param_222));
    let _e422 = (*p_9);
    let _e424 = a_5;
    let _e426 = z_3;
    param_223 = _e426;
    param_224 = (_e422.xy - _e424);
    let _e427 = range_2;
    param_225 = _e427;
    let _e428 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_223), (&param_224), (&param_225));
    let _e430 = v_12;
    v_12 = (_e430 + (_e421 + _e428));
    let _e432 = (*p_9);
    let _e434 = b_4;
    let _e436 = z_3;
    param_226 = _e436;
    param_227 = (_e432.xy + _e434);
    let _e437 = range_2;
    param_228 = _e437;
    let _e438 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_226), (&param_227), (&param_228));
    let _e439 = (*p_9);
    let _e441 = b_4;
    let _e443 = z_3;
    param_229 = _e443;
    param_230 = (_e439.xy - _e441);
    let _e444 = range_2;
    param_231 = _e444;
    let _e445 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_229), (&param_230), (&param_231));
    let _e447 = v_12;
    v_12 = (_e447 + (_e438 + _e445));
    let _e449 = v_12;
    let _e451 = fade_1;
    return mix(1f, (_e449 * 0.2f), _e451);
}

fn smokeSun_u0028_vf3_u003b(p_10: ptr<function, vec3<f32>>) -> f32 {
    var at_11: f32;
    var uv_10: vec2<f32>;
    var a_6: vec2<i32>;
    var side_4: vec2<i32>;
    var corner_1: vec2<i32>;
    var f_8: vec2<f32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_18: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_47: f32;
    var local_48: f32;
    var param_232: vec4<f32>;
    var param_233: vec4<f32>;
    var param_234: f32;
    var phi_2569_: bool;
    var phi_2608_: bool;
    var phi_2619_: bool;

    phi_2569_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e353 = unnamed_1.smokeMap[3i][2u];
        phi_2569_ = (_e353 < 0.5f);
    }
    let _e356 = phi_2569_;
    if _e356 {
        return 1f;
    }
    let _e359 = unnamed_1.smokeMap[2i];
    let _e360 = (*p_10);
    at_11 = dot(_e359, vec4<f32>(_e360.x, _e360.y, _e360.z, 1f));
    let _e368 = unnamed_1.smokeMap[0i];
    let _e369 = (*p_10);
    let _e377 = unnamed_1.smokeMap[1i];
    let _e378 = (*p_10);
    uv_10 = vec2<f32>(dot(_e368, vec4<f32>(_e369.x, _e369.y, _e369.z, 1f)), dot(_e377, vec4<f32>(_e378.x, _e378.y, _e378.z, 1f)));
    let _e385 = at_11;
    let _e386 = (_e385 <= 0f);
    phi_2608_ = _e386;
    if !(_e386) {
        let _e388 = uv_10;
        phi_2608_ = any((_e388 < vec2<f32>(0f, 0f)));
    }
    let _e392 = phi_2608_;
    phi_2619_ = _e392;
    if !(_e392) {
        let _e394 = uv_10;
        let _e398 = unnamed_1.smokeMap[3i][1u];
        phi_2619_ = any((_e394 >= vec2((_e398 - 1f))));
    }
    let _e404 = phi_2619_;
    if _e404 {
        return 1f;
    }
    let _e405 = uv_10;
    a_6 = vec2<i32>(_e405);
    side_4 = vec2<i32>(2i, 1i);
    let _e410 = unnamed_1.smokeMap[3i][0u];
    let _e413 = a_6;
    let _e414 = side_4;
    corner_1 = (vec2<i32>(i32(_e410), 0i) + (_e413 * _e414));
    let _e417 = uv_10;
    let _e418 = a_6;
    f_8 = (_e417 - vec2<f32>(_e418));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_18 = 0i;
    loop {
        let _e421 = n_18;
        if (_e421 < 4i) {
            let _e423 = n_18;
            let _e425 = n_18;
            smokeStep_1 = vec2<i32>((_e423 & 1i), (_e425 >> u32(1i)));
            let _e429 = corner_1;
            let _e430 = smokeStep_1;
            let _e431 = side_4;
            texel_5 = (_e429 + (_e430 * _e431));
            let _e435 = smokeStep_1[0u];
            if (_e435 == 1i) {
                let _e438 = f_8[0u];
                local_47 = _e438;
            } else {
                let _e440 = f_8[0u];
                local_47 = (1f - _e440);
            }
            let _e442 = local_47;
            let _e444 = smokeStep_1[1u];
            if (_e444 == 1i) {
                let _e447 = f_8[1u];
                local_48 = _e447;
            } else {
                let _e449 = f_8[1u];
                local_48 = (1f - _e449);
            }
            let _e451 = local_48;
            share_2 = (_e442 * _e451);
            let _e453 = share_2;
            let _e454 = texel_5;
            let _e455 = textureLoad(localLightDataTexture, _e454, 0i);
            let _e457 = smokeNear_2;
            smokeNear_2 = (_e457 + (_e455 * _e453));
            let _e459 = share_2;
            let _e460 = texel_5;
            let _e462 = textureLoad(localLightDataTexture, (_e460 + vec2<i32>(1i, 0i)), 0i);
            let _e464 = smokeFar_2;
            smokeFar_2 = (_e464 + (_e462 * _e459));
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = n_18;
            n_18 = (_e466 + 1i);
        }
    }
    let _e468 = smokeNear_2;
    param_232 = _e468;
    let _e469 = smokeFar_2;
    param_233 = _e469;
    let _e470 = at_11;
    param_234 = _e470;
    let _e471 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_232), (&param_233), (&param_234));
    return _e471;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_12: vec2<f32>;
    var side_5: vec2<f32>;
    var inside_5: f32;
    var light_9: f32;
    var texel_6: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_49: f32;
    var phi_2305_: bool;
    var phi_2312_: bool;
    var phi_2319_: bool;

    phi_2305_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e347 = (*layer_4)[1u];
        phi_2305_ = (_e347 <= 0f);
    }
    let _e350 = phi_2305_;
    phi_2312_ = _e350;
    if !(_e350) {
        let _e353 = (*map)[3u];
        phi_2312_ = (_e353 <= 0f);
    }
    let _e356 = phi_2312_;
    phi_2319_ = _e356;
    if !(_e356) {
        let _e359 = (*l_6)[1u];
        phi_2319_ = (_e359 <= 0.01f);
    }
    let _e362 = phi_2319_;
    if _e362 {
        return 1f;
    }
    let _e364 = (*p_11)[1u];
    let _e366 = (*layer_4)[0u];
    let _e369 = (*layer_4)[1u];
    h_7 = max(((_e364 - _e366) / _e369), 0f);
    let _e372 = h_7;
    if (_e372 >= 1f) {
        return 1f;
    }
    let _e374 = (*p_11);
    let _e376 = (*l_6);
    let _e379 = (*layer_4)[0u];
    let _e381 = (*p_11)[1u];
    let _e384 = (*l_6)[1u];
    let _e388 = (*layer_4);
    let _e392 = (*map)[0u];
    at_12 = ((((_e374.xz + (_e376.xz * ((_e379 - _e381) / _e384))) - _e388.zw) * _e392) - vec2(0.5f));
    let _e396 = at_12;
    side_5 = abs(((_e396 / vec2(127.5f)) - vec2(1f)));
    let _e403 = side_5[0u];
    let _e405 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e403, _e405)));
    let _e410 = (*map)[2u];
    light_9 = _e410;
    let _e411 = inside_5;
    if (_e411 > 0f) {
        let _e413 = at_12;
        let _e416 = (*map)[1u];
        texel_6 = (vec2<i32>(_e413) + vec2<i32>(i32(_e416), 0i));
        let _e420 = at_12;
        f_9 = fract(_e420);
        let _e422 = texel_6;
        let _e423 = textureLoad(localLightDataTexture, _e422, 0i);
        let _e424 = texel_6;
        let _e426 = textureLoad(localLightDataTexture, (_e424 + vec2<i32>(1i, 0i)), 0i);
        let _e428 = f_9[0u];
        let _e431 = texel_6;
        let _e433 = textureLoad(localLightDataTexture, (_e431 + vec2<i32>(0i, 1i)), 0i);
        let _e434 = texel_6;
        let _e436 = textureLoad(localLightDataTexture, (_e434 + vec2<i32>(1i, 1i)), 0i);
        let _e438 = f_9[0u];
        let _e442 = f_9[1u];
        depth_1 = mix(mix(_e423, _e426, vec4(_e428)), mix(_e433, _e436, vec4(_e438)), vec4(_e442));
        let _e445 = h_7;
        part_1 = i32((4f * _e445));
        let _e448 = light_9;
        let _e449 = part_1;
        let _e451 = depth_1[_e449];
        let _e452 = part_1;
        if (_e452 < 3i) {
            let _e454 = part_1;
            let _e457 = depth_1[(_e454 + 1i)];
            local_49 = _e457;
        } else {
            local_49 = 0f;
        }
        let _e458 = local_49;
        let _e459 = h_7;
        let _e465 = inside_5;
        light_9 = mix(_e448, exp(-(mix(_e451, _e458, fract((4f * _e459))))), _e465);
    }
    let _e467 = light_9;
    let _e469 = (*map)[3u];
    return mix(1f, _e467, _e469);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_19: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_7: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var clouds: f32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec4<f32>;
    var param_240: vec4<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var b_5: vec3<f32>;
    var local_50: vec3<f32>;
    var lightEnters_2: bool;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var mapped: f32;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var local_51: f32;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec2<f32>;
    var phi_3008_: bool;

    let _e372 = unnamed.sun;
    param_235 = _e372.xyz;
    param_236 = vec3<f32>(0f, 0f, 0f);
    let _e374 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
    l_7 = _e374;
    let _e375 = world_1;
    param_237 = _e375;
    let _e376 = l_7;
    param_238 = _e376;
    let _e378 = unnamed_1.cloudLayer;
    param_239 = _e378;
    let _e380 = unnamed_1.cloudMap;
    param_240 = _e380;
    let _e381 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_237), (&param_238), (&param_239), (&param_240));
    clouds = _e381;
    let _e382 = world_1;
    let _e383 = smokeBall;
    let _e387 = smokeBall[3u];
    let _e388 = l_7;
    param_241 = ((_e382 + _e383.xyz) + (_e388 * _e387));
    let _e391 = smokeSun_u0028_vf3_u003b((&param_241));
    let _e392 = clouds;
    clouds = (_e392 * _e391);
    let _e396 = unnamed.drawLayers[2u];
    if (_e396 > 0.5f) {
        let _e398 = clouds;
        return _e398;
    }
    phi_3008_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e402 = unnamed_1.cascadeView[3u];
        phi_3008_ = (_e402 < 0.5f);
    }
    let _e405 = phi_3008_;
    if _e405 {
        let _e406 = entersSurface_u0028_();
        if _e406 {
            let _e408 = unnamed.drawLightProjection;
            let _e409 = world_1;
            let _e410 = shadowOffset;
            let _e411 = (_e409 + _e410);
            param_242 = (((_e408 * vec4<f32>(_e411.x, _e411.y, _e411.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e420 = visibility_u0028_vf3_u003b((&param_242));
            let _e421 = clouds;
            return (_e420 * _e421);
        }
        let _e423 = (*through);
        if (_e423 > 0f) {
            let _e425 = shadowCoord_1;
            let _e427 = unnamed.drawLightProjection;
            let _e428 = l_7;
            let _e429 = (*through);
            let _e430 = (_e428 * _e429);
            param_243 = (_e425 + ((_e427 * vec4<f32>(_e430.x, _e430.y, _e430.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e439 = visibility_u0028_vf3_u003b((&param_243));
            let _e440 = clouds;
            return (_e439 * _e440);
        }
        let _e442 = shadowCoord_1;
        param_244 = _e442;
        let _e443 = visibility_u0028_vf3_u003b((&param_244));
        let _e444 = clouds;
        return (_e443 * _e444);
    }
    let _e446 = (*n_19);
    let _e447 = l_7;
    if (dot(_e446, _e447) < 0f) {
        let _e450 = (*n_19);
        local_50 = -(_e450);
    } else {
        let _e452 = (*n_19);
        local_50 = _e452;
    }
    let _e453 = local_50;
    b_5 = _e453;
    let _e454 = entersSurface_u0028_();
    lightEnters_2 = _e454;
    let _e455 = lightEnters_2;
    if _e455 {
        let _e456 = world_1;
        let _e457 = shadowOffset;
        param_245 = (_e456 + _e457);
        let _e459 = l_7;
        param_246 = _e459;
        let _e460 = (*dpdx_3);
        param_247 = _e460;
        let _e461 = (*dpdy_3);
        param_248 = _e461;
        let _e462 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_245), (&param_246), (&param_247), (&param_248));
        let _e463 = clouds;
        return (_e462 * _e463);
    }
    let _e465 = (*through);
    if (_e465 > 0f) {
        let _e467 = world_1;
        let _e468 = l_7;
        let _e469 = (*through);
        param_249 = (_e467 + (_e468 * _e469));
        let _e472 = b_5;
        param_250 = _e472;
        let _e473 = (*dpdx_3);
        param_251 = _e473;
        let _e474 = (*dpdy_3);
        param_252 = _e474;
        let _e475 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_249), (&param_250), (&param_251), (&param_252));
        let _e476 = clouds;
        return (_e475 * _e476);
    }
    let _e478 = world_1;
    param_253 = _e478;
    let _e479 = b_5;
    param_254 = _e479;
    let _e480 = (*dpdx_3);
    param_255 = _e480;
    let _e481 = (*dpdy_3);
    param_256 = _e481;
    let _e482 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_253), (&param_254), (&param_255), (&param_256));
    mapped = _e482;
    let _e483 = mapped;
    if (_e483 > 0f) {
        let _e485 = mapped;
        let _e486 = world_1;
        param_257 = _e486;
        let _e487 = b_5;
        param_258 = _e487;
        let _e488 = l_7;
        param_259 = _e488;
        let _e489 = (*dpdx_3);
        param_260 = _e489;
        let _e490 = (*dpdy_3);
        param_261 = _e490;
        let _e491 = (*depthSlope_1);
        param_262 = _e491;
        let _e492 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262));
        let _e494 = clouds;
        local_51 = ((_e485 * _e492) * _e494);
    } else {
        local_51 = 0f;
    }
    let _e496 = local_51;
    return _e496;
}

fn snowTrack_u0028_vf3_u003b(p_12: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_6: f32;
    var at_13: vec2<f32>;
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
    var level_4: vec2<f32>;
    var local_52: vec2<f32>;

    let _e353 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e353;
    let _e354 = (*p_12);
    let _e359 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e354.xz / vec2(_e359));
    let _e362 = at_13;
    let _e365 = unnamed_1.snowTracks[0i];
    inside_6 = (_e362 - _e365.xy);
    let _e368 = inside_6;
    let _e369 = side_6;
    let _e370 = inside_6;
    border = min(_e368, (vec2(_e369) - _e370));
    let _e375 = border[0u];
    let _e377 = border[1u];
    if (min(_e375, _e377) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e380 = at_13;
    center_2 = floor(_e380);
    let _e382 = at_13;
    let _e383 = center_2;
    f_10 = (_e382 - _e383);
    let _e386 = f_10[0u];
    let _e390 = f_10[0u];
    let _e394 = f_10[0u];
    let _e397 = f_10[0u];
    let _e399 = f_10[0u];
    let _e403 = f_10[0u];
    let _e406 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e386)) * (1f - _e390)), ((0.5f + _e394) - (_e397 * _e399)), ((0.5f * _e403) * _e406));
    let _e410 = f_10[1u];
    let _e414 = f_10[1u];
    let _e418 = f_10[1u];
    let _e421 = f_10[1u];
    let _e423 = f_10[1u];
    let _e427 = f_10[1u];
    let _e430 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e410)) * (1f - _e414)), ((0.5f + _e418) - (_e421 * _e423)), ((0.5f * _e427) * _e430));
    let _e434 = f_10[0u];
    let _e437 = f_10[0u];
    let _e441 = f_10[0u];
    dx = vec3<f32>((_e434 - 1f), (1f - (2f * _e437)), _e441);
    let _e444 = f_10[1u];
    let _e447 = f_10[1u];
    let _e451 = f_10[1u];
    dz = vec3<f32>((_e444 - 1f), (1f - (2f * _e447)), _e451);
    let _e453 = center_2;
    first_3 = (vec2<i32>(_e453) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e457 = z_4;
        if (_e457 < 3i) {
            x_3 = 0i;
            loop {
                let _e459 = x_3;
                if (_e459 < 3i) {
                    let _e461 = first_3;
                    let _e462 = x_3;
                    let _e463 = z_4;
                    let _e466 = side_6;
                    texel_7 = ((_e461 + vec2<i32>(_e462, _e463)) & vec2((i32(_e466) - 1i)));
                    let _e474 = unnamed_1.snowTracks[1i][1u];
                    let _e477 = texel_7[0u];
                    let _e482 = texel_7[1u];
                    let _e484 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e474) + (_e477 >> u32(1i))), _e482), 0i);
                    pair = _e484;
                    let _e486 = texel_7[0u];
                    if ((_e486 & 1i) == 0i) {
                        let _e489 = pair;
                        local_52 = _e489.xy;
                    } else {
                        let _e491 = pair;
                        local_52 = _e491.zw;
                    }
                    let _e493 = local_52;
                    level_4 = _e493;
                    let _e495 = level_4[1u];
                    let _e497 = (*p_12)[1u];
                    if (abs((_e495 - _e497)) > 0.6f) {
                        continue;
                    }
                    let _e502 = level_4[0u];
                    let _e506 = unnamed_1.snowTracks[1i][0u];
                    let _e509 = x_3;
                    let _e511 = dx[_e509];
                    let _e512 = z_4;
                    let _e514 = wz[_e512];
                    let _e516 = x_3;
                    let _e518 = wx[_e516];
                    let _e519 = z_4;
                    let _e521 = dz[_e519];
                    let _e523 = x_3;
                    let _e525 = wx[_e523];
                    let _e526 = z_4;
                    let _e528 = wz[_e526];
                    let _e532 = track;
                    track = (_e532 + (vec3<f32>((_e511 * _e514), (_e518 * _e521), (_e525 * _e528)) * max((_e502 - _e506), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e534 = x_3;
                    x_3 = (_e534 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e536 = z_4;
            z_4 = (_e536 + 1i);
        }
    }
    let _e541 = unnamed_1.snowTracks[0i][2u];
    let _e542 = track;
    let _e545 = (_e542.xy / vec2(_e541));
    track[0u] = _e545.x;
    track[1u] = _e545.y;
    let _e550 = track;
    let _e551 = side_6;
    let _e554 = border[0u];
    let _e556 = border[1u];
    return (_e550 * smoothstep(2f, (0.1f * _e551), min(_e554, _e556)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e333 = (*p_13);
    a_7 = fract((_e333.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e337 = a_7;
    let _e338 = a_7;
    let _e343 = a_7;
    a_7 = (_e343 + vec3(dot(_e337, (_e338.yzx + vec3(33.33f)))));
    let _e347 = a_7[0u];
    let _e349 = a_7[1u];
    let _e352 = a_7[2u];
    return fract(((_e347 + _e349) * _e352));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_263: vec2<f32>;
    var center_3: vec2<f32>;
    var param_264: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_53: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e347 = layer_5;
        if (_e347 < 2i) {
            let _e349 = (*xz);
            let _e351 = layer_5;
            let _e354 = layer_5;
            p_14 = ((_e349 * 3.1f) + vec2<f32>((f32(_e351) * 17.3f), (f32(_e354) * 7.9f)));
            let _e359 = p_14;
            cell_3 = floor(_e359);
            let _e361 = cell_3;
            let _e362 = layer_5;
            param_263 = (_e361 + vec2((f32(_e362) * 31f)));
            let _e367 = hash21_u0028_vf2_u003b((&param_263));
            seed = _e367;
            let _e368 = cell_3;
            let _e371 = seed;
            let _e372 = cell_3;
            param_264 = (_e372 + vec2(5.7f));
            let _e375 = hash21_u0028_vf2_u003b((&param_264));
            center_3 = ((_e368 + vec2(0.25f)) + (vec2<f32>(_e371, _e375) * 0.5f));
            let _e379 = (*time);
            let _e381 = seed;
            age = fract(((_e379 * 1.1f) + (_e381 * 7.3f)));
            let _e385 = p_14;
            let _e386 = center_3;
            d_25 = (_e385 - _e386);
            let _e388 = d_25;
            r_4 = length(_e388);
            let _e390 = r_4;
            let _e391 = age;
            ring = (_e390 - (_e391 * 0.45f));
            let _e394 = ring;
            let _e397 = ring;
            let _e399 = ring;
            let _e404 = age;
            wave = ((sin((_e394 * 42f)) * exp(((-(_e397) * _e399) * 160f))) * (1f - _e404));
            let _e407 = r_4;
            if (_e407 > 0.0001f) {
                let _e409 = d_25;
                let _e410 = r_4;
                let _e413 = wave;
                local_53 = ((_e409 / vec2(_e410)) * _e413);
            } else {
                local_53 = vec2<f32>(0f, 0f);
            }
            let _e415 = local_53;
            let _e416 = slope_2;
            slope_2 = (_e416 + _e415);
            continue;
        } else {
            break;
        }
        continuing {
            let _e418 = layer_5;
            layer_5 = (_e418 + 1i);
        }
    }
    let _e420 = slope_2;
    return (_e420 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_265: vec2<f32>;
    var param_266: vec2<f32>;
    var param_267: vec2<f32>;
    var param_268: vec2<f32>;

    let _e338 = (*p_15);
    q_16 = floor(_e338);
    let _e340 = (*p_15);
    f_11 = fract(_e340);
    let _e342 = f_11;
    let _e343 = f_11;
    let _e345 = f_11;
    f_11 = ((_e342 * _e343) * (vec2(3f) - (_e345 * 2f)));
    let _e350 = q_16;
    param_265 = _e350;
    let _e351 = hash21_u0028_vf2_u003b((&param_265));
    let _e352 = q_16;
    param_266 = (_e352 + vec2<f32>(1f, 0f));
    let _e354 = hash21_u0028_vf2_u003b((&param_266));
    let _e356 = f_11[0u];
    let _e358 = q_16;
    param_267 = (_e358 + vec2<f32>(0f, 1f));
    let _e360 = hash21_u0028_vf2_u003b((&param_267));
    let _e361 = q_16;
    param_268 = (_e361 + vec2<f32>(1f, 1f));
    let _e363 = hash21_u0028_vf2_u003b((&param_268));
    let _e365 = f_11[0u];
    let _e368 = f_11[1u];
    return mix(mix(_e351, _e354, _e356), mix(_e360, _e363, _e365), _e368);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_20: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_269: vec3<f32>;
    var cover_2: f32;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: i32;
    var wet: f32;
    var up: f32;
    var level_5: f32;
    var snow: f32;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: i32;
    var puddles: f32;
    var local_54: f32;
    var rings: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_276: vec2<f32>;
    var param_277: vec2<f32>;
    var param_278: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_55: vec2<f32>;
    var param_279: vec2<f32>;
    var param_280: f32;
    var track_1: vec3<f32>;
    var local_56: vec3<f32>;
    var param_281: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_282: vec2<f32>;
    var phi_3834_: bool;

    let _e370 = world_1;
    param_269 = _e370;
    let _e371 = shelterCover_u0028_vf3_u003b((&param_269));
    boxes = _e371;
    let _e372 = boxes;
    cover_2 = _e372;
    let _e376 = unnamed_1.weatherData[0i][0u];
    let _e380 = unnamed_1.weatherData[1i][0u];
    let _e385 = unnamed_1.weatherData[0i][1u];
    let _e390 = unnamed_1.weatherData[20i][3u];
    if ((((_e376 + _e380) + _e385) + _e390) > 0f) {
        let _e393 = boxes;
        let _e394 = world_1;
        param_270 = _e394;
        let _e395 = (*geometric);
        param_271 = _e395;
        param_272 = 0i;
        let _e396 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_270), (&param_271), (&param_272));
        cover_2 = max(_e393, _e396);
    }
    let _e401 = unnamed_1.weatherData[0i][0u];
    let _e405 = unnamed_1.weatherData[1i][0u];
    let _e406 = cover_2;
    wet = (mix(_e401, _e405, _e406) * 1f);
    let _e410 = (*geometric)[1u];
    up = clamp(_e410, 0f, 1f);
    let _e412 = up;
    level_5 = smoothstep(0.35f, 0.8f, _e412);
    let _e414 = level_5;
    level_5 = (_e414 * 1f);
    snow = 0f;
    let _e416 = level_5;
    let _e417 = (_e416 > 0f);
    phi_3834_ = _e417;
    if _e417 {
        let _e421 = unnamed_1.weatherData[0i][2u];
        let _e425 = unnamed_1.weatherData[1i][1u];
        phi_3834_ = ((_e421 + _e425) > 0f);
    }
    let _e429 = phi_3834_;
    if _e429 {
        let _e433 = unnamed_1.weatherData[0i][2u];
        let _e437 = unnamed_1.weatherData[1i][1u];
        let _e438 = boxes;
        let _e439 = world_1;
        param_273 = _e439;
        let _e440 = (*geometric);
        param_274 = _e440;
        param_275 = 1i;
        let _e441 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_273), (&param_274), (&param_275));
        snow = mix(_e433, _e437, max(_e438, _e441));
    }
    if true {
        let _e447 = unnamed_1.weatherData[0i][1u];
        let _e448 = cover_2;
        local_54 = (_e447 * (1f - _e448));
    } else {
        local_54 = 0f;
    }
    let _e451 = local_54;
    puddles = _e451;
    let _e455 = unnamed_1.weatherData[20i][3u];
    let _e456 = cover_2;
    rings = (_e455 * (1f - _e456));
    let _e459 = wet;
    let _e460 = snow;
    let _e462 = puddles;
    if (max(max(_e459, _e460), _e462) <= 0f) {
        return;
    }
    let _e465 = world_1;
    let _e470 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e465.xz / vec2(max(_e470, 0.001f)));
    let _e474 = xz_1;
    param_276 = _e474;
    let _e475 = noise2_u0028_vf2_u003b((&param_276));
    let _e477 = xz_1;
    param_277 = ((_e477 * 2.7f) + vec2(3.1f));
    let _e481 = noise2_u0028_vf2_u003b((&param_277));
    let _e484 = xz_1;
    param_278 = ((_e484 * 7.3f) + vec2(1.7f));
    let _e488 = noise2_u0028_vf2_u003b((&param_278));
    pattern = (((0.62f * _e475) + (0.26f * _e481)) + (0.12f * _e488));
    let _e491 = wet;
    if (_e491 > 0f) {
        let _e493 = wet;
        let _e494 = up;
        let _e498 = pattern;
        w_2 = ((_e493 * (0.45f + (0.55f * _e494))) * (0.85f + (0.3f * _e498)));
        let _e502 = w_2;
        w_2 = clamp(_e502, 0f, 1f);
        let _e504 = w_2;
        let _e506 = (*metallic_4);
        let _e510 = (*base_7);
        (*base_7) = (_e510 * (1f - ((0.5f * _e504) * (1f - _e506))));
        let _e512 = (*roughness_8);
        let _e513 = (*roughness_8);
        let _e515 = w_2;
        (*roughness_8) = mix(_e512, min(_e513, 0.12f), _e515);
    }
    let _e517 = puddles;
    let _e519 = up;
    if ((_e517 > 0f) && (_e519 > 0.9f)) {
        let _e522 = puddles;
        let _e525 = puddles;
        let _e528 = pattern;
        let _e531 = up;
        water = ((smoothstep(((1f - _e522) - 0.04f), ((1f - _e525) + 0.04f), (1f - _e528)) * smoothstep(0.9f, 0.97f, _e531)) * 1f);
        let _e535 = water;
        let _e537 = (*metallic_4);
        let _e541 = (*base_7);
        (*base_7) = (_e541 * (1f - ((0.35f * _e535) * (1f - _e537))));
        let _e543 = (*metallic_4);
        let _e544 = water;
        (*metallic_4) = mix(_e543, 0f, _e544);
        let _e546 = (*roughness_8);
        let _e547 = water;
        (*roughness_8) = mix(_e546, 0.02f, _e547);
        let _e549 = (*ao_2);
        let _e550 = water;
        (*ao_2) = mix(_e549, 1f, _e550);
        let _e552 = rings;
        if (_e552 > 0f) {
            let _e554 = rings;
            let _e555 = world_1;
            param_279 = _e555.xz;
            let _e559 = unnamed.camera[3u];
            param_280 = _e559;
            let _e560 = ripples_u0028_vf2_u003b_f1_u003b((&param_279), (&param_280));
            local_55 = (_e560 * _e554);
        } else {
            local_55 = vec2<f32>(0f, 0f);
        }
        let _e562 = local_55;
        slope_3 = _e562;
        let _e563 = (*n_20);
        let _e565 = slope_3[0u];
        let _e568 = slope_3[1u];
        let _e572 = water;
        (*n_20) = normalize(mix(_e563, normalize(vec3<f32>(-(_e565), 1f, -(_e568))), vec3(_e572)));
    }
    let _e576 = snow;
    if (_e576 > 0f) {
        let _e581 = unnamed_1.snowTracks[1i][3u];
        if (_e581 > 0.5f) {
            let _e583 = world_1;
            param_281 = _e583;
            let _e584 = snowTrack_u0028_vf3_u003b((&param_281));
            local_56 = _e584;
        } else {
            local_56 = vec3<f32>(0f, 0f, 0f);
        }
        let _e585 = local_56;
        track_1 = _e585;
        let _e586 = snow;
        let _e590 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e586 * _e590);
        let _e593 = track_1[2u];
        let _e596 = snow;
        snow = (_e596 * (1f - smoothstep(0.75f, 1f, _e593)));
        let _e598 = level_5;
        let _e599 = snow;
        let _e602 = snow;
        let _e605 = pattern;
        let _e608 = world_1;
        param_282 = (_e608.xz * 9.1f);
        let _e611 = noise2_u0028_vf2_u003b((&param_282));
        lying = ((_e598 * smoothstep(((1f - _e599) - 0.1f), ((1f - _e602) + 0.1f), ((1f - (0.5f * _e605)) - (0.5f * _e611)))) * 1f);
        let _e617 = lying;
        snowCover = _e617;
        let _e618 = (*base_7);
        let _e620 = track_1[2u];
        let _e624 = lying;
        (*base_7) = mix(_e618, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e620))), vec3(_e624));
        let _e627 = (*metallic_4);
        let _e628 = lying;
        (*metallic_4) = mix(_e627, 0f, _e628);
        let _e630 = (*roughness_8);
        let _e631 = lying;
        (*roughness_8) = mix(_e630, 0.7f, _e631);
        let _e633 = (*ao_2);
        let _e634 = lying;
        let _e637 = track_1[2u];
        let _e639 = level_5;
        (*ao_2) = (mix(_e633, 1f, _e634) * (1f - ((0.45f * _e637) * _e639)));
        let _e643 = (*n_20);
        let _e644 = (*geometric);
        let _e645 = lying;
        let _e648 = level_5;
        let _e649 = thickness_1;
        let _e652 = track_1[0u];
        let _e654 = track_1[1u];
        (*n_20) = normalize((mix(_e643, _e644, vec3(_e645)) + (vec3<f32>(_e652, 0f, _e654) * (_e648 * _e649))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;

    let _e338 = coord_1;
    let _e340 = dpdx(_e338.xy);
    uvX = _e340;
    let _e341 = coord_1;
    let _e343 = dpdy(_e341.xy);
    uvY = _e343;
    let _e345 = uvX[0u];
    let _e347 = uvY[1u];
    let _e350 = uvX[1u];
    let _e352 = uvY[0u];
    det_1 = ((_e345 * _e347) - (_e350 * _e352));
    let _e355 = (*dpdy_4);
    let _e357 = uvX[0u];
    let _e359 = (*dpdx_4);
    let _e361 = uvY[0u];
    let _e364 = det_1;
    param_283 = (((_e355 * _e357) - (_e359 * _e361)) * select(1f, -1f, (_e364 < 0f)));
    param_284 = vec3<f32>(0f, 1f, 0f);
    let _e368 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_283), (&param_284));
    return _e368;
}

fn backFace_u0028_() -> bool {
    let _e331 = gl_FrontFacing_1;
    let _e333 = mapRegion_1[3u];
    return (_e331 == ((i32(_e333) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_57: vec2<f32>;

    let _e334 = mapRegion_1[1u];
    let _e336 = (*bit);
    if ((i32(_e334) & _e336) != 0i) {
        let _e339 = coord_1;
        local_57 = _e339.zw;
    } else {
        let _e341 = coord_1;
        local_57 = _e341.xy;
    }
    let _e343 = local_57;
    return _e343;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e333 = mapRegion_1[0u];
    let _e335 = (*bit_1);
    return ((i32(_e333) & _e335) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_285: i32;
    var param_286: i32;
    var flags: i32;
    var mode: i32;
    var phi_498_: bool;
    var phi_512_: bool;

    let _e337 = unnamed.baseFactor;
    let _e338 = albedo_1;
    base_8 = (_e337 * _e338);
    param_285 = 1i;
    let _e340 = hasMap_u0028_i1_u003b((&param_285));
    if _e340 {
        param_286 = 1i;
        let _e341 = mapUV_u0028_i1_u003b((&param_286));
        let _e342 = textureSample(baseMapTexture, baseMapSampler, _e341);
        let _e343 = base_8;
        base_8 = (_e343 * _e342);
    }
    let _e346 = mapRegion_1[3u];
    flags = i32(_e346);
    let _e348 = flags;
    mode = (_e348 & 3i);
    let _e350 = flags;
    let _e352 = ((_e350 & 4i) == 0i);
    phi_498_ = _e352;
    if _e352 {
        let _e353 = backFace_u0028_();
        phi_498_ = _e353;
    }
    let _e355 = phi_498_;
    if _e355 {
        discard;
    }
    let _e356 = mode;
    let _e357 = (_e356 == 1i);
    phi_512_ = _e357;
    if _e357 {
        let _e359 = base_8[3u];
        let _e361 = mapRegion_1[2u];
        phi_512_ = (_e359 < _e361);
    }
    let _e364 = phi_512_;
    if _e364 {
        discard;
    }
    let _e365 = mode;
    if (_e365 != 2i) {
        base_8[3u] = 1f;
    }
    let _e368 = base_8;
    return _e368;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_21: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_1: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_287: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_58: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;

    let _e348 = world_1;
    let _e349 = dpdx(_e348);
    dx_1 = _e349;
    let _e350 = world_1;
    let _e351 = dpdy(_e350);
    dy = _e351;
    param_287 = 2i;
    let _e352 = mapUV_u0028_i1_u003b((&param_287));
    normalUV = _e352;
    let _e353 = normalUV;
    let _e354 = dpdx(_e353);
    uvX_1 = _e354;
    let _e355 = normalUV;
    let _e356 = dpdy(_e355);
    uvY_1 = _e356;
    let _e358 = uvX_1[0u];
    let _e360 = uvY_1[1u];
    let _e363 = uvX_1[1u];
    let _e365 = uvY_1[0u];
    det_2 = ((_e358 * _e360) - (_e363 * _e365));
    let _e368 = det_2;
    let _e369 = det_2;
    let _e371 = uvX_1;
    let _e372 = uvX_1;
    let _e375 = uvY_1;
    let _e376 = uvY_1;
    if ((_e368 * _e369) <= ((0.0000000001f * dot(_e371, _e372)) * dot(_e375, _e376))) {
        let _e380 = (*n_21);
        return _e380;
    }
    let _e381 = dx_1;
    let _e383 = uvY_1[1u];
    let _e385 = dy;
    let _e387 = uvX_1[1u];
    let _e390 = det_2;
    du = (((_e381 * _e383) - (_e385 * _e387)) * sign(_e390));
    let _e393 = dy;
    let _e395 = uvX_1[0u];
    let _e397 = dx_1;
    let _e399 = uvY_1[0u];
    let _e402 = det_2;
    dv = (((_e393 * _e395) - (_e397 * _e399)) * sign(_e402));
    let _e405 = du;
    let _e406 = (*n_21);
    let _e407 = (*n_21);
    let _e408 = du;
    tangent = (_e405 - (_e406 * dot(_e407, _e408)));
    let _e412 = tangent;
    let _e413 = tangent;
    let _e415 = du;
    let _e416 = du;
    if (dot(_e412, _e413) <= (0.0000000001f * dot(_e415, _e416))) {
        let _e420 = (*n_21);
        return _e420;
    }
    let _e421 = tangent;
    tangent = normalize(_e421);
    let _e423 = (*n_21);
    let _e424 = tangent;
    bitangent = cross(_e423, _e424);
    let _e426 = bitangent;
    let _e427 = dv;
    handedness = dot(_e426, _e427);
    let _e429 = handedness;
    let _e430 = handedness;
    let _e432 = dv;
    let _e433 = dv;
    if ((_e429 * _e430) <= (0.0000000001f * dot(_e432, _e433))) {
        let _e437 = (*n_21);
        return _e437;
    }
    let _e438 = (*sampleRGB);
    local_58 = ((_e438 * 2f) - vec3(1f));
    let _e444 = unnamed.emissionNormal[3u];
    let _e445 = local_58;
    let _e447 = (_e445.xy * _e444);
    local_58[0u] = _e447.x;
    local_58[1u] = _e447.y;
    let _e452 = tangent;
    let _e454 = local_58[0u];
    let _e456 = bitangent;
    let _e457 = handedness;
    let _e461 = local_58[1u];
    let _e464 = (*n_21);
    let _e466 = local_58[2u];
    param_288 = (((_e452 * _e454) + ((_e456 * sign(_e457)) * _e461)) + (_e464 * _e466));
    let _e469 = (*n_21);
    param_289 = _e469;
    let _e470 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
    return _e470;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_22: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_292: i32;
    var encoded: vec3<f32>;
    var param_293: i32;
    var xy: vec2<f32>;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: i32;
    var param_297: i32;
    var param_298: i32;
    var param_299: i32;
    var param_300: i32;
    var param_301: i32;
    var filterGloss: bool;
    var minAlphaSquared: f32;
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_59: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: f32;
    var param_310: f32;
    var param_311: f32;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var alpha: f32;
    var a2_3: f32;
    var transmittedFraction: f32;
    var local_60: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var toSun: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var slant_2: f32;
    var lean: f32;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var l_8: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var local_61: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var local_62: f32;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec2<f32>;
    var param_332: f32;
    var param_333: vec3<f32>;
    var param_334: f32;
    var param_335: f32;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: f32;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: vec3<f32>;
    var param_348: f32;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: f32;
    var param_352: f32;
    var param_353: f32;
    var param_354: vec3<f32>;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_63: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_357: i32;
    var entry_1: vec2<f32>;
    var local_64: vec2<f32>;
    var k_6: i32;
    var item: i32;
    var i_10: i32;
    var param_358: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_359: i32;
    var intensity_1: vec4<f32>;
    var param_360: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_3: bool;
    var isArea: bool;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var moreAt: i32;
    var param_361: i32;
    var param_362: i32;
    var param_363: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_364: i32;
    var settings_1: vec4<f32>;
    var param_365: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_366: f32;
    var param_367: bool;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: f32;
    var local_65: f32;
    var param_372: i32;
    var param_373: i32;
    var param_374: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_378: f32;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: f32;
    var param_382: f32;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: f32;
    var param_394: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: f32;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: f32;
    var param_401: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: f32;
    var param_407: vec3<f32>;
    var param_408: vec3<f32>;
    var param_409: f32;
    var param_410: f32;
    var param_411: f32;
    var param_412: vec3<f32>;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_66: f32;
    var reflection_2: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: f32;
    var param_417: f32;
    var param_418: f32;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_422: vec3<f32>;
    var param_423: f32;
    var param_424: f32;
    var param_425: f32;
    var param_426: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_429: vec3<f32>;
    var param_430: f32;
    var param_431: f32;
    var param_432: vec3<f32>;
    var view_1: i32;
    var param_433: i32;
    var param_434: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: f32;
    var param_437: vec3<f32>;
    var param_438: vec3<f32>;
    var param_439: vec3<f32>;
    var param_440: f32;
    var radiance: vec3<f32>;
    var param_441: vec3<f32>;
    var fresnelLoss: f32;
    var param_442: vec3<f32>;
    var param_443: vec3<f32>;
    var param_444: f32;
    var param_445: vec3<f32>;
    var phi_9482_: bool;
    var phi_9573_: bool;
    var phi_9733_: bool;
    var phi_9741_: bool;
    var phi_9753_: bool;
    var phi_9768_: bool;
    var phi_10255_: bool;

    let _e586 = unnamed.emissionNormal;
    emission = _e586.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e588 = surfaceNormal_1;
    param_290 = _e588;
    param_291 = vec3<f32>(0f, 1f, 0f);
    let _e589 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
    n_22 = _e589;
    let _e590 = world_1;
    let _e591 = dpdx(_e590);
    dpdx_5 = _e591;
    let _e592 = world_1;
    let _e593 = dpdy(_e592);
    dpdy_5 = _e593;
    let _e595 = gl_FragCoord_1[2u];
    let _e596 = dpdx(_e595);
    let _e598 = gl_FragCoord_1[2u];
    let _e599 = dpdy(_e598);
    depthSlope_2 = vec2<f32>(_e596, _e599);
    param_292 = 2i;
    let _e601 = hasMap_u0028_i1_u003b((&param_292));
    if _e601 {
        param_293 = 2i;
        let _e602 = mapUV_u0028_i1_u003b((&param_293));
        let _e603 = textureSample(normalMapTexture, normalMapSampler, _e602);
        encoded = _e603.xyz;
        let _e606 = mapRegion_1[3u];
        if ((i32(_e606) & 16i) != 0i) {
            let _e610 = encoded;
            xy = ((_e610.xy * 2f) - vec2(1f));
            let _e615 = xy;
            let _e616 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e615, _e616))))));
        }
        let _e624 = n_22;
        param_294 = _e624;
        let _e625 = encoded;
        param_295 = _e625;
        let _e626 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_294), (&param_295));
        n_22 = _e626;
    }
    param_296 = 4i;
    let _e627 = hasMap_u0028_i1_u003b((&param_296));
    if _e627 {
        param_297 = 4i;
        let _e628 = mapUV_u0028_i1_u003b((&param_297));
        let _e629 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e628);
        let _e630 = _e629.yz;
        orm[1u] = _e630.x;
        orm[2u] = _e630.y;
    }
    param_298 = 8i;
    let _e635 = hasMap_u0028_i1_u003b((&param_298));
    if _e635 {
        param_299 = 8i;
        let _e636 = mapUV_u0028_i1_u003b((&param_299));
        let _e637 = textureSample(occlusionMapTexture, occlusionMapSampler, _e636);
        orm[0u] = _e637.x;
    }
    param_300 = 16i;
    let _e640 = hasMap_u0028_i1_u003b((&param_300));
    if _e640 {
        param_301 = 16i;
        let _e641 = mapUV_u0028_i1_u003b((&param_301));
        let _e642 = textureSample(emissiveMapTexture, emissiveMapSampler, _e641);
        let _e644 = emission;
        emission = (_e644 * _e642.xyz);
    }
    let _e649 = unnamed_1.skyLight[0i][3u];
    filterGloss = (_e649 > 0.5f);
    if NO_SPECULAR_ANTIALIASING {
        filterGloss = false;
    }
    minAlphaSquared = 0f;
    let _e651 = filterGloss;
    if _e651 {
        let _e652 = n_22;
        let _e653 = dpdx(_e652);
        dx_2 = _e653;
        let _e654 = n_22;
        let _e655 = dpdy(_e654);
        dy_1 = _e655;
        let _e656 = dx_2;
        let _e657 = dx_2;
        let _e659 = dy_1;
        let _e660 = dy_1;
        minAlphaSquared = min(0.04f, (0.125f * (dot(_e656, _e657) + dot(_e659, _e660))));
    }
    let _e665 = mappedBase_u0028_();
    base_9 = _e665;
    let _e666 = backFace_u0028_();
    if _e666 {
        let _e667 = n_22;
        n_22 = -(_e667);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e671 = unnamed.drawFiber[3u];
    isStrand = (_e671 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e673 = isStrand;
    if _e673 {
        let _e676 = unnamed.drawFiber[3u];
        if (_e676 > 1.5f) {
            let _e678 = surfaceNormal_1;
            param_302 = _e678;
            param_303 = vec3<f32>(0f, 1f, 0f);
            let _e679 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
            local_59 = _e679;
        } else {
            let _e680 = dpdx_5;
            param_304 = _e680;
            let _e681 = dpdy_5;
            param_305 = _e681;
            let _e682 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_304), (&param_305));
            local_59 = _e682;
        }
        let _e683 = local_59;
        strand = _e683;
    }
    let _e685 = unnamed.drawScatter;
    scatter_2 = _e685.xyz;
    let _e688 = metalRoughOcclusion[0u];
    let _e690 = orm[2u];
    metallic_5 = clamp((_e688 * _e690), 0f, 1f);
    let _e694 = metalRoughOcclusion[1u];
    let _e696 = orm[1u];
    roughness_9 = clamp((_e694 * _e696), 0.045f, 1f);
    let _e700 = orm[0u];
    let _e702 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e700, _e702);
    let _e705 = unnamed.drawThin;
    thin = _e705.xyz;
    let _e710 = unnamed_1.weatherData[1i][3u];
    let _e711 = (_e710 > 0f);
    phi_9482_ = _e711;
    if !(_e711) {
        let _e715 = unnamed_1.weatherData[0i];
        let _e718 = unnamed_1.weatherData[0i];
        let _e723 = unnamed_1.weatherData[1i][0u];
        let _e728 = unnamed_1.weatherData[1i][1u];
        phi_9482_ = (((dot(_e715, _e718) + _e723) + _e728) > 0f);
    }
    let _e732 = phi_9482_;
    weather = _e732;
    if NO_WEATHER {
        weather = false;
    }
    let _e733 = weather;
    if _e733 {
        let _e734 = base_9;
        b_6 = _e734.xyz;
        let _e736 = surfaceNormal_1;
        param_306 = _e736;
        param_307 = vec3<f32>(0f, 1f, 0f);
        let _e737 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
        let _e738 = b_6;
        param_308 = _e738;
        let _e739 = metallic_5;
        param_309 = _e739;
        let _e740 = roughness_9;
        param_310 = _e740;
        let _e741 = ao_3;
        param_311 = _e741;
        let _e742 = n_22;
        param_312 = _e742;
        param_313 = _e737;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_308), (&param_309), (&param_310), (&param_311), (&param_312), (&param_313));
        let _e743 = param_308;
        b_6 = _e743;
        let _e744 = param_309;
        metallic_5 = _e744;
        let _e745 = param_310;
        roughness_9 = _e745;
        let _e746 = param_311;
        ao_3 = _e746;
        let _e747 = param_312;
        n_22 = _e747;
        let _e748 = b_6;
        base_9[0u] = _e748.x;
        base_9[1u] = _e748.y;
        base_9[2u] = _e748.z;
    }
    let _e755 = roughness_9;
    let _e756 = roughness_9;
    alpha = (_e755 * _e756);
    let _e758 = alpha;
    let _e759 = alpha;
    a2_3 = (_e758 * _e759);
    let _e761 = filterGloss;
    if _e761 {
        let _e762 = a2_3;
        let _e763 = minAlphaSquared;
        a2_3 = max(_e762, _e763);
    }
    let _e768 = unnamed_1.localLights[2i][3u];
    if (_e768 > 0.5f) {
        let _e771 = metalRoughOcclusion[3u];
        let _e773 = metallic_5;
        local_60 = (clamp(_e771, 0f, 1f) * (1f - _e773));
    } else {
        local_60 = 0f;
    }
    let _e776 = local_60;
    transmittedFraction = _e776;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e777 = base_9;
    let _e779 = transmittedFraction;
    shadedBase = (_e777.xyz * (1f - _e779));
    let _e782 = metallic_5;
    let _e784 = snowCover;
    let _e787 = scatter_2;
    scatter_2 = (_e787 * ((1f - _e782) * (1f - _e784)));
    let _e791 = unnamed.drawScatter[3u];
    let _e792 = (_e791 > 0f);
    phi_9573_ = _e792;
    if _e792 {
        let _e793 = scatter_2;
        phi_9573_ = any((_e793 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e797 = phi_9573_;
    isSoft = _e797;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e798 = surfaceNormal_1;
    param_314 = _e798;
    let _e799 = n_22;
    param_315 = _e799;
    let _e800 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
    smoothNormal_1 = _e800;
    let _e801 = backFace_u0028_();
    if _e801 {
        let _e802 = smoothNormal_1;
        smoothNormal_1 = -(_e802);
    }
    let _e804 = snowCover;
    if (_e804 > 0.5f) {
        isStrand = false;
    }
    let _e806 = isSoft;
    if _e806 {
        let _e809 = unnamed.drawScatter[3u];
        lightDepth = _e809;
        let _e810 = smoothNormal_1;
        let _e813 = unnamed.drawScatter[3u];
        shadowOffset = (_e810 * _e813);
        let _e816 = unnamed.sun;
        param_316 = _e816.xyz;
        param_317 = vec3<f32>(0f, 0f, 0f);
        let _e818 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
        toSun = _e818;
        let _e819 = smoothNormal_1;
        let _e820 = toSun;
        slant_2 = dot(_e819, _e820);
        let _e822 = slant_2;
        let _e823 = slant_2;
        let _e824 = slant_2;
        lean = (_e822 / ((_e823 * _e824) + 0.03f));
        let _e828 = toSun;
        let _e829 = dpdx_5;
        let _e830 = toSun;
        let _e833 = dpdx_5;
        dpdx_5 = (_e833 - (_e828 * dot(_e829, _e830)));
        let _e835 = toSun;
        let _e836 = dpdy_5;
        let _e837 = toSun;
        let _e840 = dpdy_5;
        dpdy_5 = (_e840 - (_e835 * dot(_e836, _e837)));
        let _e842 = toSun;
        let _e843 = dpdx_5;
        let _e844 = smoothNormal_1;
        let _e847 = lean;
        let _e849 = dpdx_5;
        dpdx_5 = (_e849 - ((_e842 * dot(_e843, _e844)) * _e847));
        let _e851 = toSun;
        let _e852 = dpdy_5;
        let _e853 = smoothNormal_1;
        let _e856 = lean;
        let _e858 = dpdy_5;
        dpdy_5 = (_e858 - ((_e851 * dot(_e852, _e853)) * _e856));
    }
    let _e860 = isStrand;
    if _e860 {
        isSoft = false;
        let _e863 = unnamed.drawFiber[2u];
        lightDepth = _e863;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e864 = metallic_5;
    let _e866 = snowCover;
    let _e869 = thin;
    thin = (_e869 * ((1f - _e864) * (1f - _e866)));
    let _e871 = thin;
    translucent = any((_e871 > vec3<f32>(0f, 0f, 0f)));
    let _e874 = shadedBase;
    let _e875 = thin;
    let _e880 = shadedBase;
    shadedBase = (_e880 / max(vec3<f32>(1f, 1f, 1f), (_e874 * (vec3(1f) + _e875))));
    let _e882 = shadedBase;
    let _e883 = thin;
    farBase = (_e882 * _e883);
    let _e886 = unnamed.camera;
    let _e888 = world_1;
    param_318 = (_e886.xyz - _e888);
    let _e890 = n_22;
    param_319 = _e890;
    let _e891 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
    v_13 = _e891;
    let _e893 = unnamed.sun;
    param_320 = _e893.xyz;
    param_321 = vec3<f32>(0f, 0f, 0f);
    let _e895 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
    l_8 = _e895;
    let _e896 = isStrand;
    if _e896 {
        let _e899 = unnamed.drawFiber[3u];
        if (_e899 > 1.5f) {
            let _e901 = strand;
            let _e902 = v_13;
            param_322 = (_e901 + (_e902 * 0.5f));
            let _e905 = strand;
            param_323 = _e905;
            let _e906 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_322), (&param_323));
            local_61 = _e906;
        } else {
            let _e907 = v_13;
            let _e908 = strand;
            let _e909 = v_13;
            let _e910 = strand;
            param_324 = (_e907 - (_e908 * dot(_e909, _e910)));
            let _e914 = n_22;
            param_325 = _e914;
            let _e915 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_324), (&param_325));
            local_61 = _e915;
        }
        let _e916 = local_61;
        n_22 = _e916;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9733_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e920 = unnamed_1.cascadeView[3u];
        phi_9733_ = (_e920 < 0.5f);
    }
    let _e923 = phi_9733_;
    phi_9741_ = _e923;
    if !(_e923) {
        let _e925 = n_22;
        let _e926 = l_8;
        phi_9741_ = (dot(_e925, _e926) > 0f);
    }
    let _e930 = phi_9741_;
    let _e931 = translucent;
    let _e933 = isSoft;
    let _e935 = isStrand;
    let _e936 = (((_e930 || _e931) || _e933) || _e935);
    phi_9753_ = _e936;
    if !(_e936) {
        let _e938 = debugView_u0028_();
        phi_9753_ = (_e938 == 9i);
    }
    let _e941 = phi_9753_;
    if _e941 {
        let _e942 = surfaceNormal_1;
        param_326 = _e942;
        let _e943 = n_22;
        param_327 = _e943;
        let _e944 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_326), (&param_327));
        let _e945 = translucent;
        phi_9768_ = _e945;
        if _e945 {
            let _e946 = n_22;
            let _e947 = l_8;
            phi_9768_ = (dot(_e946, _e947) < 0f);
        }
        let _e951 = phi_9768_;
        if _e951 {
            let _e954 = unnamed.drawThin[3u];
            local_62 = _e954;
        } else {
            local_62 = 0f;
        }
        param_328 = _e944;
        let _e955 = dpdx_5;
        param_329 = _e955;
        let _e956 = dpdy_5;
        param_330 = _e956;
        let _e957 = depthSlope_2;
        param_331 = _e957;
        let _e958 = local_62;
        param_332 = _e958;
        let _e959 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
        shadow_3 = _e959;
        let _e960 = shadow_3;
        if (_e960 > 0f) {
            let _e962 = isStrand;
            if _e962 {
                let _e963 = shadedBase;
                param_333 = _e963;
                let _e964 = roughness_9;
                param_334 = _e964;
                param_335 = 1f;
                let _e965 = strand;
                param_336 = _e965;
                let _e966 = v_13;
                param_337 = _e966;
                let _e967 = l_8;
                param_338 = _e967;
                let _e968 = shadow_3;
                param_339 = _e968;
                let _e969 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
                direct_1 = _e969;
            } else {
                let _e970 = isSoft;
                if _e970 {
                    let _e971 = shadedBase;
                    param_340 = _e971;
                    let _e972 = a2_3;
                    param_341 = _e972;
                    param_342 = 1f;
                    let _e973 = scatter_2;
                    param_343 = _e973;
                    let _e974 = n_22;
                    param_344 = _e974;
                    let _e975 = smoothNormal_1;
                    param_345 = _e975;
                    let _e976 = v_13;
                    param_346 = _e976;
                    let _e977 = l_8;
                    param_347 = _e977;
                    let _e978 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
                    let _e979 = shadow_3;
                    param_348 = _e979;
                    let _e980 = scatter_2;
                    param_349 = _e980;
                    let _e981 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_348), (&param_349));
                    let _e982 = shadow_3;
                    direct_1 = (_e978 * (_e981 / vec3(_e982)));
                } else {
                    let _e986 = shadedBase;
                    param_350 = _e986;
                    let _e987 = metallic_5;
                    param_351 = _e987;
                    let _e988 = a2_3;
                    param_352 = _e988;
                    param_353 = 1f;
                    let _e989 = n_22;
                    param_354 = _e989;
                    let _e990 = v_13;
                    param_355 = _e990;
                    let _e991 = l_8;
                    param_356 = _e991;
                    let _e992 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_350), (&param_351), (&param_352), (&param_353), (&param_354), (&param_355), (&param_356));
                    direct_1 = _e992;
                }
            }
            let _e993 = translucent;
            if _e993 {
                let _e994 = farBase;
                let _e995 = n_22;
                let _e996 = l_8;
                let _e1002 = direct_1;
                direct_1 = (_e1002 + (_e994 * (0.96f * max(-(dot(_e995, _e996)), 0f))));
            }
            let _e1006 = unnamed_1.skyLight[0i];
            let _e1008 = shadow_3;
            let _e1010 = direct_1;
            direct_1 = (_e1010 * (_e1006.xyz * _e1008));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1015 = unnamed_1.localLights[0i][0u];
    clustered = (_e1015 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1017 = clustered;
    if _e1017 {
        let _e1020 = unnamed_1.localLights[1i];
        grid_3 = _e1020;
        let _e1023 = unnamed_1.localLights[2i];
        slices = _e1023;
        let _e1024 = screenPosition;
        let _e1027 = screenPosition[2u];
        ndc_6 = (_e1024.xy / vec2(_e1027));
        let _e1030 = ndc_6;
        let _e1034 = grid_3;
        let _e1038 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e1030 * 0.5f) + vec2(0.5f)) * _e1034.xy)), vec2<f32>(0f, 0f), (_e1038.xy - vec2(1f))));
        let _e1044 = world_1;
        let _e1046 = unnamed.camera;
        range_3 = length((_e1044 - _e1046.xyz));
        let _e1050 = range_3;
        let _e1052 = slices[0u];
        if (_e1050 <= _e1052) {
            local_63 = 0i;
        } else {
            let _e1054 = range_3;
            let _e1056 = slices[0u];
            let _e1060 = slices[1u];
            local_63 = i32(floor((log((_e1054 / _e1056)) * _e1060)));
        }
        let _e1064 = local_63;
        slice = _e1064;
        let _e1065 = slice;
        let _e1067 = grid_3[2u];
        if (_e1065 < i32(_e1067)) {
            let _e1070 = slice;
            let _e1072 = grid_3[1u];
            let _e1076 = tile_3[1u];
            let _e1079 = grid_3[0u];
            let _e1083 = tile_3[0u];
            cluster = ((((_e1070 * i32(_e1072)) + _e1076) * i32(_e1079)) + _e1083);
            let _e1086 = grid_3[3u];
            let _e1088 = cluster;
            param_357 = (i32(_e1086) + (_e1088 / 2i));
            let _e1091 = lightTexel_u0028_i1_u003b((&param_357));
            ranges = _e1091;
            let _e1092 = cluster;
            if ((_e1092 & 1i) == 0i) {
                let _e1095 = ranges;
                local_64 = _e1095.xy;
            } else {
                let _e1097 = ranges;
                local_64 = _e1097.zw;
            }
            let _e1099 = local_64;
            entry_1 = _e1099;
            let _e1101 = entry_1[0u];
            first_4 = i32(_e1101);
            let _e1104 = entry_1[1u];
            count_6 = i32(_e1104);
        }
    }
    k_6 = 0i;
    loop {
        let _e1106 = k_6;
        let _e1107 = count_6;
        if (_e1106 < _e1107) {
            let _e1109 = first_4;
            let _e1110 = k_6;
            item = (_e1109 + _e1110);
            let _e1115 = unnamed_1.localLights[2i][2u];
            let _e1117 = item;
            param_358 = (i32(_e1115) + (_e1117 / 4i));
            let _e1120 = lightTexel_u0028_i1_u003b((&param_358));
            let _e1121 = item;
            let _e1122 = (_e1121 & 3i);
            i_10 = i32(select(select(select(_e1120[0i], _e1120[1i], (1i == _e1122)), _e1120[2i], (2i == _e1122)), _e1120[3i], (3i == _e1122)));
            let _e1138 = i_10;
            offset_14 = (4i * _e1138);
            let _e1140 = offset_14;
            param_359 = _e1140;
            let _e1141 = lightTexel_u0028_i1_u003b((&param_359));
            source = _e1141;
            let _e1142 = offset_14;
            param_360 = (_e1142 + 1i);
            let _e1144 = lightTexel_u0028_i1_u003b((&param_360));
            intensity_1 = _e1144;
            let _e1145 = intensity_1;
            if !(any((_e1145.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1150 = source;
            let _e1152 = world_1;
            delta_1 = (_e1150.xyz - _e1152);
            let _e1154 = delta_1;
            let _e1155 = delta_1;
            d2_ = dot(_e1154, _e1155);
            let _e1158 = source[3u];
            let _e1160 = source[3u];
            r2_ = (_e1158 * _e1160);
            let _e1162 = d2_;
            let _e1164 = d2_;
            let _e1165 = r2_;
            if ((_e1162 <= 0.00000000000000000001f) || (_e1164 >= _e1165)) {
                continue;
            }
            let _e1168 = delta_1;
            let _e1169 = d2_;
            toward = (_e1168 * inverseSqrt(_e1169));
            let _e1173 = intensity_1[3u];
            spot_3 = (_e1173 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1176 = intensity_1[3u];
            if (abs((_e1176 - 0.5f)) > 1f) {
                let _e1183 = unnamed_1.localLights[1i][3u];
                let _e1185 = i_10;
                let _e1189 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1183) + (3i * (_e1185 - i32(_e1189))));
                let _e1194 = moreAt;
                param_361 = _e1194;
                let _e1195 = lightTexel_u0028_i1_u003b((&param_361));
                lampMore = _e1195;
                let _e1197 = lampMore[0u];
                let _e1201 = unnamed.drawLayers[0u];
                if ((i32(_e1197) & i32(_e1201)) == 0i) {
                    continue;
                }
                let _e1206 = lampMore[2u];
                isArea = (_e1206 > 0f);
                let _e1208 = isArea;
                if _e1208 {
                    spot_3 = false;
                    let _e1209 = moreAt;
                    param_362 = (_e1209 + 1i);
                    let _e1211 = lightTexel_u0028_i1_u003b((&param_362));
                    areaSide_2 = _e1211;
                    let _e1212 = moreAt;
                    param_363 = (_e1212 + 2i);
                    let _e1214 = lightTexel_u0028_i1_u003b((&param_363));
                    areaRise_2 = _e1214;
                }
            }
            let _e1215 = translucent;
            let _e1216 = isSoft;
            let _e1218 = isStrand;
            litThrough = ((_e1215 || _e1216) || _e1218);
            let _e1220 = n_22;
            let _e1221 = toward;
            let _e1224 = litThrough;
            let _e1227 = isArea;
            if (((dot(_e1220, _e1221) <= 0f) && !(_e1224)) && !(_e1227)) {
                continue;
            }
            let _e1230 = d2_;
            let _e1231 = r2_;
            ratio = (_e1230 / _e1231);
            let _e1233 = ratio;
            let _e1234 = ratio;
            cutoff = max(0f, (1f - (_e1233 * _e1234)));
            let _e1238 = cutoff;
            let _e1239 = cutoff;
            let _e1241 = d2_;
            attenuation = ((_e1238 * _e1239) / max(_e1241, 0.0001f));
            let _e1245 = lampMore[1u];
            if (_e1245 != 0f) {
                let _e1247 = d2_;
                let _e1250 = lampMore[1u];
                let _e1252 = attenuation;
                attenuation = (_e1252 * pow(max(_e1247, 0.0001f), _e1250));
            }
            let _e1254 = offset_14;
            param_364 = (_e1254 + 2i);
            let _e1256 = lightTexel_u0028_i1_u003b((&param_364));
            cone = _e1256;
            let _e1257 = offset_14;
            param_365 = (_e1257 + 3i);
            let _e1259 = lightTexel_u0028_i1_u003b((&param_365));
            settings_1 = _e1259;
            shadowSpread_1 = 1f;
            let _e1260 = spot_3;
            if _e1260 {
                let _e1261 = cone;
                let _e1263 = toward;
                angle_1 = dot(_e1261.xyz, -(_e1263));
                let _e1266 = angle_1;
                let _e1268 = cone[3u];
                if (_e1266 <= _e1268) {
                    continue;
                }
                let _e1271 = settings_1[0u];
                let _e1273 = cone[3u];
                if (_e1271 > _e1273) {
                    let _e1276 = cone[3u];
                    let _e1278 = settings_1[0u];
                    let _e1279 = angle_1;
                    let _e1281 = attenuation;
                    attenuation = (_e1281 * smoothstep(_e1276, _e1278, _e1279));
                }
                let _e1284 = cone[3u];
                let _e1286 = cone[3u];
                let _e1292 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1284 * _e1286)))) / max(0.001f, _e1292));
                let _e1295 = shadowSpread_1;
                if (_e1295 > 1f) {
                    let _e1297 = shadowSpread_1;
                    let _e1298 = angle_1;
                    shadowSpread_1 = max(1f, (_e1297 * _e1298));
                }
            }
            seen_1 = 1f;
            let _e1302 = settings_1[1u];
            if (_e1302 > 0.5f) {
                let _e1304 = d2_;
                let _e1307 = settings_1[1u];
                param_366 = _e1307;
                let _e1308 = spot_3;
                param_367 = _e1308;
                let _e1309 = source;
                param_368 = _e1309.xyz;
                let _e1311 = toward;
                param_369 = _e1311;
                param_370 = sqrt(_e1304);
                let _e1312 = shadowSpread_1;
                param_371 = _e1312;
                let _e1313 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371));
                seen_1 = _e1313;
            }
            phi_10255_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1316 = lampMore[3u];
                phi_10255_ = (_e1316 <= 0.5f);
            }
            let _e1319 = phi_10255_;
            if _e1319 {
                local_65 = 1f;
            } else {
                let _e1321 = lampMore[3u];
                let _e1324 = world_1;
                let _e1325 = smokeBall;
                let _e1329 = smokeBall[3u];
                let _e1330 = toward;
                let _e1333 = source;
                let _e1336 = i_10;
                param_372 = _e1336;
                param_373 = (i32(_e1321) - 1i);
                param_374 = (((_e1324 + _e1325.xyz) + (_e1330 * _e1329)) - _e1333.xyz);
                let _e1337 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_372), (&param_373), (&param_374));
                local_65 = _e1337;
            }
            let _e1338 = local_65;
            let _e1339 = seen_1;
            seen_1 = (_e1339 * _e1338);
            let _e1341 = seen_1;
            let _e1342 = attenuation;
            attenuation = (_e1342 * _e1341);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1344 = isArea;
            if _e1344 {
                let _e1345 = cone;
                let _e1347 = toward;
                if (dot(_e1345.xyz, _e1347) >= 0f) {
                    continue;
                }
                let _e1350 = delta_1;
                param_375 = _e1350;
                let _e1351 = areaSide_2;
                param_376 = _e1351.xyz;
                let _e1353 = areaRise_2;
                param_377 = _e1353.xyz;
                let _e1355 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_375), (&param_376), (&param_377));
                areaArriving = _e1355;
                let _e1356 = areaArriving;
                solidAngle_1 = length(_e1356);
                let _e1358 = solidAngle_1;
                if (_e1358 <= 0.000000001f) {
                    continue;
                }
                let _e1360 = areaArriving;
                let _e1361 = solidAngle_1;
                toward = (_e1360 / vec3(_e1361));
                let _e1364 = d2_;
                let _e1366 = solidAngle_1;
                let _e1369 = lampMore[2u];
                let _e1371 = attenuation;
                attenuation = (_e1371 * ((max(_e1364, 0.0001f) * _e1366) / _e1369));
                let _e1373 = n_22;
                let _e1374 = toward;
                areaUpright = dot(_e1373, _e1374);
                let _e1376 = litThrough;
                if !(_e1376) {
                    let _e1378 = solidAngle_1;
                    let _e1380 = areaUpright;
                    param_378 = _e1380;
                    param_379 = (_e1378 / 3.1415927f);
                    let _e1381 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_378), (&param_379));
                    areaRisen = _e1381;
                    let _e1382 = shadedBase;
                    param_380 = _e1382;
                    let _e1383 = metallic_5;
                    param_381 = _e1383;
                    let _e1384 = roughness_9;
                    param_382 = _e1384;
                    let _e1386 = settings_1[3u];
                    param_383 = _e1386;
                    let _e1387 = n_22;
                    param_384 = _e1387;
                    let _e1388 = v_13;
                    param_385 = _e1388;
                    let _e1389 = delta_1;
                    param_386 = _e1389;
                    let _e1390 = areaSide_2;
                    param_387 = _e1390.xyz;
                    let _e1392 = areaRise_2;
                    param_388 = _e1392.xyz;
                    let _e1394 = cone;
                    param_389 = _e1394.xyz;
                    let _e1396 = solidAngle_1;
                    param_390 = _e1396;
                    let _e1397 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
                    lampHighlight = _e1397;
                    let _e1398 = toward;
                    let _e1399 = n_22;
                    let _e1400 = areaUpright;
                    areaLeaning = (_e1398 - (_e1399 * _e1400));
                    let _e1403 = areaLeaning;
                    areaTilt = length(_e1403);
                    let _e1405 = areaTilt;
                    if (_e1405 > 0.00001f) {
                        let _e1407 = n_22;
                        let _e1408 = areaRisen;
                        let _e1410 = areaLeaning;
                        let _e1411 = areaRisen;
                        let _e1412 = areaRisen;
                        let _e1417 = areaTilt;
                        toward = ((_e1407 * _e1408) + (_e1410 * (sqrt(max(0f, (1f - (_e1411 * _e1412)))) / _e1417)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1422 = isStrand;
            if _e1422 {
                let _e1423 = shadedBase;
                param_391 = _e1423;
                let _e1424 = roughness_9;
                param_392 = _e1424;
                let _e1426 = settings_1[3u];
                param_393 = _e1426;
                let _e1427 = strand;
                param_394 = _e1427;
                let _e1428 = v_13;
                param_395 = _e1428;
                let _e1429 = toward;
                param_396 = _e1429;
                let _e1430 = seen_1;
                param_397 = _e1430;
                let _e1431 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397));
                reflected = _e1431;
            } else {
                let _e1432 = isSoft;
                if _e1432 {
                    let _e1433 = shadedBase;
                    param_398 = _e1433;
                    let _e1434 = a2_3;
                    param_399 = _e1434;
                    let _e1436 = settings_1[3u];
                    param_400 = _e1436;
                    let _e1437 = scatter_2;
                    param_401 = _e1437;
                    let _e1438 = n_22;
                    param_402 = _e1438;
                    let _e1439 = smoothNormal_1;
                    param_403 = _e1439;
                    let _e1440 = v_13;
                    param_404 = _e1440;
                    let _e1441 = toward;
                    param_405 = _e1441;
                    let _e1442 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405));
                    let _e1443 = seen_1;
                    param_406 = _e1443;
                    let _e1444 = scatter_2;
                    param_407 = _e1444;
                    let _e1445 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_406), (&param_407));
                    let _e1446 = seen_1;
                    reflected = (_e1442 * (_e1445 / vec3(max(_e1446, 0.00001f))));
                } else {
                    let _e1451 = shadedBase;
                    param_408 = _e1451;
                    let _e1452 = metallic_5;
                    param_409 = _e1452;
                    let _e1453 = a2_3;
                    param_410 = _e1453;
                    let _e1455 = settings_1[3u];
                    param_411 = _e1455;
                    let _e1456 = n_22;
                    param_412 = _e1456;
                    let _e1457 = v_13;
                    param_413 = _e1457;
                    let _e1458 = toward;
                    param_414 = _e1458;
                    let _e1459 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_408), (&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414));
                    reflected = _e1459;
                }
            }
            let _e1460 = lampHighlight;
            let _e1461 = reflected;
            reflected = (_e1461 + _e1460);
            let _e1463 = translucent;
            if _e1463 {
                let _e1464 = farBase;
                let _e1465 = n_22;
                let _e1466 = toward;
                let _e1472 = reflected;
                reflected = (_e1472 + (_e1464 * (0.96f * max(-(dot(_e1465, _e1466)), 0f))));
            }
            let _e1474 = reflected;
            let _e1475 = intensity_1;
            let _e1478 = attenuation;
            let _e1481 = direct_1;
            direct_1 = (_e1481 + ((_e1474 * _e1475.xyz) * (_e1478 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1483 = k_6;
            k_6 = (_e1483 + 1i);
        }
    }
    let _e1485 = isStrand;
    if _e1485 {
        let _e1486 = roughness_9;
        local_66 = max(_e1486, 0.8f);
    } else {
        let _e1488 = roughness_9;
        local_66 = _e1488;
    }
    let _e1489 = shadedBase;
    param_415 = _e1489;
    let _e1490 = metallic_5;
    param_416 = _e1490;
    let _e1491 = local_66;
    param_417 = _e1491;
    let _e1492 = ao_3;
    param_418 = _e1492;
    let _e1493 = n_22;
    param_419 = _e1493;
    let _e1494 = v_13;
    param_420 = _e1494;
    let _e1495 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421));
    let _e1496 = param_421;
    reflection_2 = _e1496;
    ambient_1 = _e1495;
    let _e1497 = translucent;
    if _e1497 {
        let _e1498 = n_22;
        let _e1500 = farBase;
        param_422 = _e1500;
        param_423 = 0f;
        param_424 = 1f;
        let _e1501 = ao_3;
        param_425 = _e1501;
        param_426 = -(_e1498);
        let _e1502 = v_13;
        param_427 = _e1502;
        let _e1503 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_422), (&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428));
        let _e1504 = param_428;
        mirrored = _e1504;
        behind_1 = _e1503;
        let _e1505 = behind_1;
        let _e1506 = mirrored;
        let _e1508 = ambient_1;
        ambient_1 = (_e1508 + (_e1505 - _e1506));
    }
    let _e1510 = shadedBase;
    param_429 = _e1510;
    let _e1511 = metallic_5;
    param_430 = _e1511;
    let _e1512 = ao_3;
    param_431 = _e1512;
    let _e1513 = n_22;
    param_432 = _e1513;
    let _e1514 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_429), (&param_430), (&param_431), (&param_432));
    flash_1 = _e1514;
    let _e1515 = debugView_u0028_();
    view_1 = _e1515;
    let _e1516 = view_1;
    if (_e1516 != 0i) {
        let _e1518 = direct_1;
        let _e1519 = flash_1;
        let _e1523 = unnamed.sun[3u];
        let _e1525 = ambient_1;
        let _e1526 = reflection_2;
        let _e1530 = unnamed.sun[3u];
        let _e1532 = reflection_2;
        let _e1535 = unnamed.sun[3u];
        let _e1537 = view_1;
        param_433 = _e1537;
        let _e1538 = base_9;
        param_434 = _e1538.xyz;
        let _e1540 = n_22;
        param_435 = _e1540;
        let _e1541 = roughness_9;
        param_436 = _e1541;
        param_437 = ((_e1518 + _e1519) * _e1523);
        param_438 = ((_e1525 - _e1526) * _e1530);
        param_439 = (_e1532 * _e1535);
        let _e1542 = shadow_3;
        param_440 = _e1542;
        let _e1543 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_433), (&param_434), (&param_435), (&param_436), (&param_437), (&param_438), (&param_439), (&param_440));
        return _e1543;
    }
    let _e1544 = flash_1;
    let _e1545 = ambient_1;
    ambient_1 = (_e1545 + _e1544);
    let _e1547 = direct_1;
    let _e1548 = ambient_1;
    let _e1550 = emission;
    param_441 = ((_e1547 + _e1548) + _e1550);
    let _e1552 = applyHaze_u0028_vf3_u003b((&param_441));
    let _e1555 = unnamed.sun[3u];
    radiance = (_e1552 * _e1555);
    let _e1557 = transmittedFraction;
    if (_e1557 > 0f) {
        let _e1559 = n_22;
        let _e1560 = v_13;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1559, _e1560), 0f, 1f)), 5f))));
        let _e1568 = n_22;
        param_442 = _e1568;
        let _e1569 = v_13;
        param_443 = _e1569;
        let _e1570 = roughness_9;
        param_444 = _e1570;
        let _e1571 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_442), (&param_443), (&param_444));
        let _e1572 = base_9;
        let _e1575 = transmittedFraction;
        let _e1576 = fresnelLoss;
        let _e1580 = radiance;
        radiance = (_e1580 + ((_e1571 * _e1572.xyz) * (_e1575 * (1f - _e1576))));
    }
    let _e1583 = surfaceMode[1u];
    if (_e1583 > 0.5f) {
        let _e1585 = radiance;
        let _e1588 = clamp(_e1585, vec3(0f), vec3(65504f));
        let _e1590 = base_9[3u];
        return vec4<f32>(_e1588.x, _e1588.y, _e1588.z, _e1590);
    }
    let _e1595 = radiance;
    param_445 = _e1595;
    let _e1596 = linearToSrgb_u0028_vf3_u003b((&param_445));
    let _e1598 = base_9[3u];
    return vec4<f32>(_e1596.x, _e1596.y, _e1596.z, _e1598);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e331 = gl_FragCoord_1;
    let _e334 = unnamed.pixelToNdc;
    let _e338 = unnamed.pixelToNdc;
    let _e340 = ((_e331.xy * _e334.xy) + _e338.zw);
    let _e343 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e340.x, _e340.y, 1f, _e343);
    let _e348 = unnamed.drawMaterial;
    let _e349 = _e348.xy;
    let _e351 = unnamed.drawTransmission;
    let _e352 = _e351.yz;
    surfaceMode = vec4<f32>(_e349.x, _e349.y, _e352.x, _e352.y);
    let _e359 = unnamed.drawFactors;
    let _e360 = _e359.xyz;
    let _e363 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e360.x, _e360.y, _e360.z, _e363);
    let _e368 = physicalColor_u0028_();
    pixel = _e368;
    let _e369 = debugView_u0028_();
    if (_e369 == 0i) {
        let _e371 = softEdge_u0028_();
        let _e373 = pixel[3u];
        pixel[3u] = (_e373 * _e371);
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
