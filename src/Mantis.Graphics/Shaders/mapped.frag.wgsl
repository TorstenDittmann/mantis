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

    let _e339 = screenPosition[3u];
    reach = _e339;
    let _e340 = reach;
    if (_e340 <= 0f) {
        return 1f;
    }
    let _e342 = screenPosition;
    let _e345 = screenPosition[2u];
    ndc = (_e342.xy / vec2(_e345));
    let _e348 = ndc;
    uv = ((_e348 * 0.5f) + vec2(0.5f));
    let _e353 = uv[1u];
    uv[1u] = (1f - _e353);
    let _e356 = uv;
    let _e357 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e356, 0f);
    d = _e357.x;
    let _e359 = d;
    if (_e359 <= 0f) {
        return 1f;
    }
    let _e362 = unnamed_1.cameraInverse;
    let _e363 = ndc;
    let _e364 = d;
    hit = (_e362 * vec4<f32>(_e363.x, _e363.y, _e364, 1f));
    let _e370 = hit[3u];
    let _e371 = hit;
    let _e374 = (_e371.xyz / vec3(_e370));
    hit[0u] = _e374.x;
    hit[1u] = _e374.y;
    hit[2u] = _e374.z;
    let _e381 = hit;
    let _e383 = world_1;
    behind = (_e381.xyz - _e383);
    let _e385 = behind;
    let _e386 = world_1;
    let _e388 = unnamed.camera;
    if (dot(_e385, (_e386 - _e388.xyz)) > 0f) {
        let _e393 = behind;
        local = length(_e393);
    } else {
        local = 0f;
    }
    let _e395 = local;
    gap = _e395;
    let _e396 = reach;
    let _e397 = gap;
    return smoothstep(0f, _e396, _e397);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e331 = mapRegion_1[3u];
    return ((i32(_e331) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e331 = (*c);
    (*c) = clamp(_e331, vec3(0f), vec3(1f));
    let _e335 = (*c);
    let _e340 = (*c);
    let _e342 = (*c);
    return select(((pow(_e335, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e340 * 12.92f), (_e342 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e331 = (*c_1);
    let _e337 = (*c_1);
    let _e340 = (*c_1);
    return select(pow(((_e331 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e337 / vec3(12.92f)), (_e340 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_9120_: bool;

    let _e345 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e345));
    let _e348 = gl_FragCoord_1;
    let _e350 = size;
    uv_1 = (_e348.xy / _e350);
    let _e353 = surfaceMode[3u];
    if (_e353 > 0f) {
        let _e355 = (*v);
        let _e357 = (*n);
        let _e359 = surfaceMode[2u];
        ray = refract(-(_e355), _e357, (1f / max(_e359, 1f)));
        let _e364 = unnamed_1.cameraViewProjection;
        let _e365 = world_1;
        entry = (_e364 * vec4<f32>(_e365.x, _e365.y, _e365.z, 1f));
        let _e372 = unnamed_1.cameraViewProjection;
        let _e373 = world_1;
        let _e374 = ray;
        let _e376 = surfaceMode[3u];
        let _e378 = (_e373 + (_e374 * _e376));
        exitClip = (_e372 * vec4<f32>(_e378.x, _e378.y, _e378.z, 1f));
        let _e385 = entry[3u];
        let _e386 = (_e385 > 0f);
        phi_9120_ = _e386;
        if _e386 {
            let _e388 = exitClip[3u];
            phi_9120_ = (_e388 > 0f);
        }
        let _e391 = phi_9120_;
        if _e391 {
            let _e392 = exitClip;
            let _e395 = exitClip[3u];
            let _e398 = entry;
            let _e401 = entry[3u];
            screenShift = (((_e392.xy / vec2(_e395)) - (_e398.xy / vec2(_e401))) * 0.5f);
            let _e407 = screenShift[1u];
            screenShift[1u] = -(_e407);
            let _e410 = screenShift;
            let _e411 = uv_1;
            uv_1 = (_e411 + _e410);
        }
    }
    let _e413 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e413));
    let _e418 = uv_1;
    let _e419 = size;
    let _e422 = limit;
    let _e424 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e418, (vec2(0.5f) / _e419), _e422));
    c_2 = _e424.xyz;
    let _e426 = (*roughness);
    let _e427 = (*roughness);
    let _e431 = size[1u];
    blurTexels = (((_e426 * _e427) * 0.02f) * _e431);
    let _e433 = blurTexels;
    if (_e433 >= 1f) {
        let _e435 = blurTexels;
        let _e436 = size;
        step_ = (vec2(_e435) / _e436);
        let _e439 = uv_1;
        let _e441 = step_[0u];
        let _e443 = step_[1u];
        let _e446 = size;
        let _e449 = limit;
        let _e451 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e439 + vec2<f32>(_e441, _e443)), (vec2(0.5f) / _e446), _e449));
        let _e453 = c_2;
        c_2 = (_e453 + _e451.xyz);
        let _e455 = uv_1;
        let _e457 = step_[0u];
        let _e460 = step_[1u];
        let _e463 = size;
        let _e466 = limit;
        let _e468 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e455 + vec2<f32>(-(_e457), _e460)), (vec2(0.5f) / _e463), _e466));
        let _e470 = c_2;
        c_2 = (_e470 + _e468.xyz);
        let _e472 = uv_1;
        let _e474 = step_[0u];
        let _e476 = step_[1u];
        let _e480 = size;
        let _e483 = limit;
        let _e485 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e472 + vec2<f32>(_e474, -(_e476))), (vec2(0.5f) / _e480), _e483));
        let _e487 = c_2;
        c_2 = (_e487 + _e485.xyz);
        let _e489 = uv_1;
        let _e490 = step_;
        let _e492 = size;
        let _e495 = limit;
        let _e497 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e489 - _e490), (vec2(0.5f) / _e492), _e495));
        let _e499 = c_2;
        c_2 = (_e499 + _e497.xyz);
        let _e501 = c_2;
        c_2 = (_e501 * 0.2f);
    }
    let _e504 = surfaceMode[1u];
    if (_e504 > 0.5f) {
        let _e506 = c_2;
        local_1 = _e506;
    } else {
        let _e507 = c_2;
        param = _e507;
        let _e508 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e508;
    }
    let _e509 = local_1;
    return _e509;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e333 = unnamed_1.hazeColors[1i];
    let _e335 = (*light);
    let _e338 = (*light);
    return (_e333.xyz * ((0.42f * pow(_e335, 38f)) + (0.29f * pow(_e338, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e334 = unnamed.sun;
    let _e337 = unnamed.sun;
    if (dot(_e334.xyz, _e337.xyz) > 0.00000000000000000001f) {
        let _e341 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e341, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e345 = local_2;
    away = _e345;
    let _e347 = unnamed.fog;
    let _e351 = unnamed_1.hazeColors[0i];
    let _e353 = away;
    return mix(_e347.xyz, _e351.xyz, vec3(_e353));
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

    let _e341 = unnamed.fog[3u];
    if (_e341 <= 0f) {
        let _e343 = (*c_3);
        return _e343;
    }
    let _e344 = world_1;
    let _e346 = unnamed.camera;
    path = (_e344 - _e346.xyz);
    let _e349 = path;
    dist = length(_e349);
    let _e351 = path;
    let _e352 = dist;
    let _e357 = unnamed.sun;
    light_2 = max(0f, dot((_e351 / vec3(max(_e352, 0.001f))), _e357.xyz));
    let _e363 = unnamed.fog[3u];
    let _e365 = dist;
    let _e370 = world_1[1u];
    air = (1f - exp(((-(_e363) * max(0f, (_e365 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e370 * 0.05f)), 0f, 1f))))));
    let _e379 = light_2;
    param_1 = _e379;
    let _e380 = hazeColor_u0028_f1_u003b((&param_1));
    let _e381 = light_2;
    param_2 = _e381;
    let _e382 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e380 + _e382);
    let _e384 = (*c_3);
    let _e385 = airColor;
    param_3 = _e385;
    let _e386 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e387 = air;
    return mix(_e384, _e386, vec3(_e387));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e334 = unnamed_1.bakedLight[0i];
    let _e337 = (*x);
    let _e338 = (*y);
    let _e341 = textureLoad(environmentMapTexture, (vec2<i32>(_e334.xy) + vec2<i32>(_e337, _e338)), 0i);
    return _e341;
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

    let _e353 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e353.xyz);
    phi_5162_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e360 = unnamed_1.bakedLight[0i][2u];
        phi_5162_ = (_e360 < 0.5f);
    }
    let _e363 = phi_5162_;
    phi_5169_ = _e363;
    if !(_e363) {
        let _e366 = count[0u];
        phi_5169_ = (_e366 < 1i);
    }
    let _e369 = phi_5169_;
    if _e369 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e370 = world_1;
    let _e373 = unnamed_1.bakedLight[1i];
    let _e378 = unnamed_1.bakedLight[2i];
    cell = ((_e370 - _e373.xyz) / _e378.xyz);
    let _e381 = count;
    last = vec3<f32>((_e381 - vec3(1i)));
    let _e385 = cell;
    let _e387 = cell;
    let _e388 = last;
    beyond = max(-(_e385), (_e387 - _e388));
    let _e392 = beyond[0u];
    let _e394 = beyond[1u];
    let _e396 = beyond[2u];
    if (max(_e392, max(_e394, _e396)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e400 = cell;
    let _e404 = last;
    at = vec3<i32>(clamp(floor((_e400 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e404));
    let _e410 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e410) / 8i);
    let _e414 = at[2u];
    let _e416 = count[1u];
    let _e419 = at[1u];
    let _e422 = count[0u];
    let _e425 = at[0u];
    index = ((((_e414 * _e416) + _e419) * _e422) + _e425);
    let _e427 = index;
    let _e428 = columns;
    x_1 = ((_e427 - (i32(floor((f32(_e427) / f32(_e428)))) * _e428)) * 8i);
    let _e440 = unnamed_1.bakedLight[1i][3u];
    let _e442 = index;
    let _e443 = columns;
    y_1 = (i32(_e440) + ((_e442 / _e443) * 9i));
    let _e447 = x_1;
    param_4 = (_e447 + 3i);
    let _e449 = y_1;
    param_5 = _e449;
    let _e450 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e450.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e453 = (*n_1);
    across = vec4<f32>(1f, _e453.x, _e453.y, _e453.z);
    let _e458 = x_1;
    param_6 = _e458;
    let _e459 = y_1;
    param_7 = _e459;
    let _e460 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e461 = across;
    let _e463 = x_1;
    param_8 = (_e463 + 1i);
    let _e465 = y_1;
    param_9 = _e465;
    let _e466 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e467 = across;
    let _e469 = x_1;
    param_10 = (_e469 + 2i);
    let _e471 = y_1;
    param_11 = _e471;
    let _e472 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e473 = across;
    light_3 = vec3<f32>(dot(_e460, _e461), dot(_e466, _e467), dot(_e472, _e473));
    let _e476 = light_3;
    let _e480 = unnamed_1.skyLight[1i];
    let _e485 = unnamed.sun[3u];
    param_12 = ((max(_e476, vec3<f32>(0f, 0f, 0f)) * _e480.xyz) * _e485);
    let _e487 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e487;
}

fn debugDraw_u0028_() -> i32 {
    let _e331 = mapRegion_1[3u];
    return (i32(_e331) >> u32(10i));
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
    let _e345 = (*view);
    if (_e345 == 1i) {
        let _e347 = (*base);
        param_13 = _e347;
        let _e348 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e348;
    } else {
        let _e349 = (*view);
        if (_e349 == 2i) {
            let _e351 = (*n_2);
            c_4 = clamp(((_e351 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e358 = (*view);
            if (_e358 == 3i) {
                let _e360 = (*roughness_1);
                c_4 = vec3(_e360);
            } else {
                let _e362 = (*view);
                if (_e362 == 4i) {
                    let _e364 = world_1;
                    let _e366 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e364, _e366.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e375 = (*view);
                    if (_e375 == 5i) {
                        let _e377 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e377 + 1i)) * 10368889u) & 16777215u);
                        let _e382 = id;
                        let _e386 = id;
                        let _e391 = id;
                        c_4 = (vec3<f32>(f32((_e382 >> u32(16i))), f32(((_e386 >> u32(8i)) & 255u)), f32((_e391 & 255u))) / vec3(255f));
                    } else {
                        let _e397 = (*view);
                        if (_e397 == 6i) {
                            let _e399 = (*direct);
                            param_14 = _e399;
                            let _e400 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e400;
                        } else {
                            let _e401 = (*view);
                            if (_e401 == 7i) {
                                let _e403 = (*indirect);
                                param_15 = _e403;
                                let _e404 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e404;
                            } else {
                                let _e405 = (*view);
                                if (_e405 == 8i) {
                                    let _e407 = (*reflection);
                                    param_16 = _e407;
                                    let _e408 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e408;
                                } else {
                                    let _e409 = (*view);
                                    if (_e409 == 9i) {
                                        let _e411 = (*shadow);
                                        c_4 = vec3(_e411);
                                    } else {
                                        let _e413 = (*view);
                                        if (_e413 == 12i) {
                                            let _e415 = (*n_2);
                                            param_17 = _e415;
                                            let _e416 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e416;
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
    let _e417 = c_4;
    return vec4<f32>(_e417.x, _e417.y, _e417.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e336 = unnamed_1.rainMap[2i][1u];
    side = i32(_e336);
    let _e338 = side;
    let _e340 = (*at_1);
    (*at_1) = (_e340 & vec2((_e338 - 1i)));
    let _e343 = (*layer);
    let _e344 = side;
    let _e350 = (*at_1)[0u];
    let _e355 = (*at_1)[1u];
    let _e357 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e343 * (_e344 >> u32(2i)))) + (_e350 >> u32(2i))), _e355), 0i);
    let _e359 = (*at_1)[0u];
    let _e360 = (_e359 & 3i);
    return select(select(select(_e357[0i], _e357[1i], (1i == _e360)), _e357[2i], (2i == _e360)), _e357[3i], (3i == _e360));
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

    let _e351 = (*layer_1);
    if (_e351 == 0i) {
        let _e356 = unnamed_1.rainMap[2i][2u];
        local_3 = _e356;
    } else {
        let _e360 = unnamed_1.rainMap[2i][3u];
        local_3 = _e360;
    }
    let _e361 = local_3;
    if (_e361 < 0.5f) {
        return 0f;
    }
    let _e363 = (*layer_1);
    let _e366 = unnamed_1.rainMap[_e363];
    window = _e366;
    let _e367 = (*p);
    let _e369 = window;
    let _e372 = (*p)[1u];
    let _e378 = unnamed_1.rainMap[2i][0u];
    let _e381 = (*n_3);
    at_2 = ((((_e367.xz + (_e369.zw * _e372)) / vec2(_e378)) + (_e381.xz * 1.5f)) - vec2(0.5f));
    let _e388 = (*p)[1u];
    let _e392 = unnamed_1.rainMap[2i][0u];
    let _e395 = (*n_3)[1u];
    height = (_e388 + ((1.5f * _e392) * _e395));
    let _e398 = at_2;
    first = floor(_e398);
    let _e400 = first;
    let _e401 = window;
    inside = (_e400 - _e401.xy);
    let _e404 = inside;
    let _e406 = any((_e404 < vec2<f32>(0f, 0f)));
    phi_3360_ = _e406;
    if !(_e406) {
        let _e408 = inside;
        let _e412 = unnamed_1.rainMap[2i][1u];
        phi_3360_ = any((_e408 >= vec2((_e412 - 1f))));
    }
    let _e418 = phi_3360_;
    if _e418 {
        return 0f;
    }
    let _e419 = first;
    texel = vec2<i32>(_e419);
    let _e421 = at_2;
    let _e422 = first;
    f = (_e421 - _e422);
    let _e424 = texel;
    param_18 = _e424;
    let _e425 = (*layer_1);
    param_19 = _e425;
    let _e426 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e427 = texel;
    param_20 = (_e427 + vec2<i32>(1i, 0i));
    let _e429 = (*layer_1);
    param_21 = _e429;
    let _e430 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e431 = texel;
    param_22 = (_e431 + vec2<i32>(0i, 1i));
    let _e433 = (*layer_1);
    param_23 = _e433;
    let _e434 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e435 = texel;
    param_24 = (_e435 + vec2<i32>(1i, 1i));
    let _e437 = (*layer_1);
    param_25 = _e437;
    let _e438 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e426, _e430, _e434, _e438);
    let _e440 = above;
    let _e441 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e440 > vec4(_e441)));
    let _e446 = covered[0u];
    let _e448 = covered[1u];
    let _e450 = f[0u];
    let _e453 = covered[2u];
    let _e455 = covered[3u];
    let _e457 = f[0u];
    let _e460 = f[1u];
    return mix(mix(_e446, _e448, _e450), mix(_e453, _e455, _e457), _e460);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e334 = (*v_1);
    let _e335 = (*v_1);
    length2_ = dot(_e334, _e335);
    let _e337 = length2_;
    if (_e337 > 0.00000000000000000001f) {
        let _e339 = (*v_1);
        let _e340 = length2_;
        local_4 = (_e339 * inverseSqrt(_e340));
    } else {
        let _e343 = (*fallback);
        local_4 = _e343;
    }
    let _e344 = local_4;
    return _e344;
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

    let _e344 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e344);
    let _e348 = unnamed_1.weatherData[2i];
    let _e353 = unnamed_1.weatherData[3i][3u];
    slant = (_e348.xy / vec2(max(_e353, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e357 = i;
        if (_e357 < 8i) {
            let _e359 = i;
            let _e360 = count_1;
            if (_e359 >= _e360) {
                break;
            }
            let _e362 = i;
            let _e367 = unnamed_1.weatherData[(4i + (2i * _e362))];
            lo = _e367.xyz;
            let _e369 = i;
            let _e374 = unnamed_1.weatherData[(5i + (2i * _e369))];
            hi = _e374.xyz;
            let _e377 = lo[1u];
            let _e379 = (*p_1)[1u];
            h = (_e377 - _e379);
            let _e381 = h;
            if (_e381 < 0f) {
                continue;
            }
            let _e383 = (*p_1);
            let _e385 = slant;
            let _e386 = h;
            q = (_e383.xz - (_e385 * _e386));
            let _e390 = q[0u];
            let _e392 = lo[0u];
            let _e395 = hi[0u];
            let _e397 = q[0u];
            let _e401 = q[1u];
            let _e403 = lo[2u];
            let _e406 = hi[2u];
            let _e408 = q[1u];
            inside_1 = min(min((_e390 - _e392), (_e395 - _e397)), min((_e401 - _e403), (_e406 - _e408)));
            let _e412 = h;
            edge = (0.08f + (0.03f * _e412));
            let _e415 = cover;
            let _e416 = edge;
            let _e418 = edge;
            let _e419 = inside_1;
            cover = max(_e415, smoothstep(-(_e416), _e418, _e419));
            continue;
        } else {
            break;
        }
        continuing {
            let _e422 = i;
            i = (_e422 + 1i);
        }
    }
    let _e424 = cover;
    return _e424;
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

    let _e346 = unnamed_1.weatherData[1i][2u];
    flash = _e346;
    let _e347 = flash;
    if (NO_WEATHER || (_e347 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e350 = world_1;
    param_26 = _e350;
    let _e351 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e352 = surfaceNormal_1;
    param_27 = _e352;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e353 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e354 = world_1;
    param_29 = _e354;
    param_30 = _e353;
    param_31 = 0i;
    let _e355 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e351, _e355);
    let _e357 = cover_1;
    open = (1f - (0.75f * _e357));
    let _e360 = flash;
    let _e361 = open;
    let _e365 = unnamed_1.weatherData[3i];
    let _e368 = (*base_1);
    let _e370 = (*metallic);
    let _e373 = (*ao);
    let _e376 = (*n_4)[1u];
    return (((((_e365.xyz * (_e360 * _e361)) * _e368) * (1f - _e370)) * _e373) * (0.35f + (0.65f * max(_e376, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e332 = (*uv_2);
    let _e333 = (*pitch);
    let _e338 = (*pitch);
    return ((vec2(1f) + (_e332 * (_e333 - 2f))) / vec2(_e338));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4219_: bool;

    let _e332 = (*ray_1);
    a = abs(_e332);
    let _e335 = a[0u];
    let _e337 = a[1u];
    let _e338 = (_e335 >= _e337);
    phi_4219_ = _e338;
    if _e338 {
        let _e340 = a[0u];
        let _e342 = a[2u];
        phi_4219_ = (_e340 >= _e342);
    }
    let _e345 = phi_4219_;
    if _e345 {
        let _e347 = (*ray_1)[0u];
        return select(1i, 0i, (_e347 >= 0f));
    }
    let _e351 = a[1u];
    let _e353 = a[2u];
    if (_e351 >= _e353) {
        let _e356 = (*ray_1)[1u];
        return select(3i, 2i, (_e356 >= 0f));
    }
    let _e360 = (*ray_1)[2u];
    return select(5i, 4i, (_e360 >= 0f));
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

    let _e340 = (*d_1);
    param_32 = _e340;
    let _e341 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e341;
    let _e342 = face;
    if (_e342 < 2i) {
        let _e344 = face;
        if (_e344 == 0i) {
            let _e347 = (*d_1)[2u];
            local_5 = -(_e347);
        } else {
            let _e350 = (*d_1)[2u];
            local_5 = _e350;
        }
        let _e351 = local_5;
        let _e353 = (*d_1)[1u];
        let _e357 = (*d_1)[0u];
        st = (vec2<f32>(_e351, -(_e353)) / vec2(abs(_e357)));
    } else {
        let _e361 = face;
        if (_e361 < 4i) {
            let _e364 = (*d_1)[0u];
            let _e365 = face;
            if (_e365 == 2i) {
                let _e368 = (*d_1)[2u];
                local_6 = _e368;
            } else {
                let _e370 = (*d_1)[2u];
                local_6 = -(_e370);
            }
            let _e372 = local_6;
            let _e375 = (*d_1)[1u];
            st = (vec2<f32>(_e364, _e372) / vec2(abs(_e375)));
        } else {
            let _e379 = face;
            if (_e379 == 4i) {
                let _e382 = (*d_1)[0u];
                local_7 = _e382;
            } else {
                let _e384 = (*d_1)[0u];
                local_7 = -(_e384);
            }
            let _e386 = local_7;
            let _e388 = (*d_1)[1u];
            let _e392 = (*d_1)[2u];
            st = (vec2<f32>(_e386, -(_e388)) / vec2(abs(_e392)));
        }
    }
    let _e396 = face;
    let _e399 = st;
    param_33 = ((_e399 * 0.5f) + vec2(0.5f));
    let _e403 = (*pitch_1);
    param_34 = _e403;
    let _e404 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e396), 0f) + _e404);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e340 = (*area)[2u];
    side_1 = _e340;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e341 = i_1;
        let _e342 = (*level);
        if (_e341 < _e342) {
            let _e344 = side_1;
            let _e346 = firstRow;
            firstRow = (_e346 + (_e344 + 2f));
            let _e348 = side_1;
            side_1 = max((0.5f * _e348), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e351 = i_1;
            i_1 = (_e351 + 1i);
        }
    }
    let _e353 = side_1;
    let _e355 = (*d_2);
    param_35 = _e355;
    param_36 = (_e353 + 2f);
    let _e356 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    let _e357 = side_1;
    at_3 = (_e356 * (_e357 + 2f));
    let _e360 = (*area);
    let _e363 = at_3[0u];
    let _e365 = at_3[1u];
    let _e366 = firstRow;
    let _e370 = textureDimensions(environmentMapTexture, 0i);
    let _e374 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e360.xy + vec2<f32>(_e363, (_e365 + _e366))) / vec2<f32>(vec2<i32>(_e370))), 0f);
    return _e374;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e337 = (*area_1)[2u];
    let _e338 = (*level_1);
    side_2 = (_e337 * exp2(-(f32(_e338))));
    let _e344 = (*area_1)[2u];
    let _e345 = side_2;
    let _e347 = (*level_1);
    firstRow_1 = (2f * ((_e344 - _e345) + f32(_e347)));
    let _e351 = (*spot);
    let _e358 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e351) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e358) + vec2(1f));
    let _e362 = (*area_1);
    let _e365 = at_4[0u];
    let _e367 = at_4[1u];
    let _e368 = firstRow_1;
    let _e372 = textureDimensions(environmentMapTexture, 0i);
    let _e376 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e362.xy + vec2<f32>(_e365, (_e367 + _e368))) / vec2<f32>(vec2<i32>(_e372))), 0f);
    return _e376;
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
    var phi_7788_: bool;
    var phi_8336_: bool;
    var phi_8440_: bool;
    var phi_8471_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e429 = liveSum;
        return _e429;
    }
    let _e433 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e433);
    i_2 = 0i;
    loop {
        let _e435 = i_2;
        if (_e435 < 4i) {
            let _e437 = i_2;
            let _e438 = count_2;
            let _e439 = (_e437 >= _e438);
            phi_7788_ = _e439;
            if !(_e439) {
                let _e442 = liveSum[3u];
                phi_7788_ = (_e442 >= 1f);
            }
            let _e445 = phi_7788_;
            if _e445 {
                break;
            }
            let _e446 = i_2;
            let _e451 = unnamed_1.liveProbes[(1i + (3i * _e446))];
            shape = _e451;
            let _e452 = i_2;
            let _e457 = unnamed_1.liveProbes[(2i + (3i * _e452))];
            size_1 = _e457;
            let _e458 = i_2;
            let _e463 = unnamed_1.liveProbes[(3i + (3i * _e458))];
            area_2 = _e463;
            let _e464 = size_1;
            let _e466 = world_1;
            let _e467 = shape;
            inside_2 = (_e464.xyz - abs((_e466 - _e467.xyz)));
            let _e473 = inside_2[0u];
            let _e475 = inside_2[2u];
            margin = min(_e473, _e475);
            let _e478 = area_2[3u];
            if (_e478 < 0.5f) {
                let _e480 = margin;
                let _e482 = inside_2[1u];
                margin = min(_e480, _e482);
            }
            let _e484 = margin;
            let _e486 = inside_2[1u];
            if (min(_e484, _e486) <= 0f) {
                continue;
            }
            let _e490 = shape[3u];
            if (_e490 > 0f) {
                let _e492 = margin;
                let _e494 = shape[3u];
                local_8 = min((_e492 / _e494), 1f);
            } else {
                local_8 = 1f;
            }
            let _e497 = local_8;
            let _e499 = liveSum[3u];
            w = min(_e497, (1f - _e499));
            let _e503 = area_2[3u];
            if (_e503 > 0.5f) {
                let _e506 = (*n_5)[1u];
                let _e508 = w;
                w = (_e508 * smoothstep(0.9f, 0.97f, _e506));
                let _e510 = w;
                if (_e510 <= 0f) {
                    continue;
                }
                let _e514 = unnamed_1.liveProbes[15i];
                let _e515 = world_1;
                eyeDepth = dot(_e514, vec4<f32>(_e515.x, _e515.y, _e515.z, 1f));
                let _e522 = unnamed.camera;
                let _e524 = world_1;
                eyeDistance = distance(_e522.xyz, _e524);
                rayRun = 0f;
                let _e528 = unnamed_1.liveProbes[13i];
                let _e529 = world_1;
                let _e537 = unnamed_1.liveProbes[14i];
                let _e538 = world_1;
                let _e545 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e528, vec4<f32>(_e529.x, _e529.y, _e529.z, 1f)), dot(_e537, vec4<f32>(_e538.x, _e538.y, _e538.z, 1f))) / vec2(_e545));
                k = 0i;
                loop {
                    let _e548 = k;
                    if (_e548 < 2i) {
                        let _e550 = eyeDistance;
                        let _e551 = area_2;
                        param_37 = _e551;
                        let _e552 = spot_1;
                        param_38 = _e552;
                        param_39 = 0i;
                        let _e553 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_37), (&param_38), (&param_39));
                        let _e555 = eyeDepth;
                        rayRun = clamp((_e550 * ((1f / max((_e553.w * _e555), 0.0001f)) - 1f)), 0f, 500f);
                        let _e562 = world_1;
                        let _e563 = rayRun;
                        let _e564 = (*r);
                        let _e566 = (_e562 + (_e564 * _e563));
                        seenAt = vec4<f32>(_e566.x, _e566.y, _e566.z, 1f);
                        let _e572 = world_1[1u];
                        let _e575 = seenAt[1u];
                        seenAt[1u] = ((2f * _e572) - _e575);
                        let _e580 = unnamed_1.liveProbes[13i];
                        let _e581 = seenAt;
                        let _e585 = unnamed_1.liveProbes[14i];
                        let _e586 = seenAt;
                        let _e591 = unnamed_1.liveProbes[15i];
                        let _e592 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e580, _e581), dot(_e585, _e586)) / vec2(max(dot(_e591, _e592), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e597 = k;
                        k = (_e597 + 1i);
                    }
                }
                let _e600 = area_2[2u];
                let _e602 = (*roughness_2);
                let _e603 = (*roughness_2);
                let _e608 = rayRun;
                let _e610 = eyeDistance;
                let _e611 = rayRun;
                let _e616 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e600) * max(((_e602 * _e603) - 0.002025f), 0f)) * _e608) / (_e610 + _e611)) * length(_e616.xyz)) / 1.8f);
                let _e621 = spread;
                if (_e621 < 1f) {
                    let _e623 = spread;
                    let _e624 = spread;
                    local_9 = (_e623 * _e624);
                } else {
                    let _e626 = spread;
                    let _e630 = area_2[2u];
                    local_9 = min((1f + log2(_e626)), (log2(_e630) - 3f));
                }
                let _e634 = local_9;
                level_2 = _e634;
                let _e635 = level_2;
                if (_e635 > 1f) {
                    let _e637 = level_2;
                    let _e639 = level_2;
                    level_2 = (floor(_e637) + ((exp2((2f * fract(_e639))) - 1f) / 3f));
                }
                let _e646 = level_2;
                let _e649 = area_2;
                param_40 = _e649;
                let _e650 = spot_1;
                param_41 = _e650;
                param_42 = i32(floor(_e646));
                let _e651 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_40), (&param_41), (&param_42));
                let _e653 = level_2;
                let _e656 = area_2;
                param_43 = _e656;
                let _e657 = spot_1;
                param_44 = _e657;
                param_45 = i32(ceil(_e653));
                let _e658 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
                let _e660 = level_2;
                light_4 = mix(_e651.xyz, _e658.xyz, vec3(fract(_e660)));
                let _e664 = light_4;
                let _e666 = size_1[3u];
                let _e667 = (_e664 * _e666);
                let _e672 = w;
                let _e674 = liveSum;
                liveSum = (_e674 + (vec4<f32>(_e667.x, _e667.y, _e667.z, 1f) * _e672));
                let _e676 = w;
                let _e677 = mirrorShare;
                mirrorShare = (_e677 + _e676);
                continue;
            }
            let _e679 = world_1;
            let _e680 = shape;
            from_ = (_e679 - _e680.xyz);
            let _e683 = from_;
            let _e684 = (*n_5);
            let _e685 = from_;
            start = (_e683 + (_e684 * (0.02f + (0.01f * length(_e685)))));
            let _e691 = start;
            away_1 = length(_e691);
            let _e693 = start;
            let _e694 = away_1;
            side_3 = (_e693 / vec3(_e694));
            let _e697 = (*r);
            let _e698 = (*r);
            let _e699 = side_3;
            let _e701 = side_3;
            across_1 = (_e697 - (_e701 * dot(_e698, _e699)));
            let _e704 = across_1;
            rayBend = length(_e704);
            let _e706 = rayBend;
            let _e707 = (*r);
            let _e708 = side_3;
            rayArc = atan2(_e706, dot(_e707, _e708));
            let _e711 = rayBend;
            let _e713 = across_1;
            across_1 = (_e713 / vec3(max(_e711, 0.0001f)));
            let _e716 = away_1;
            let _e717 = area_2;
            param_46 = _e717;
            let _e718 = side_3;
            param_47 = _e718;
            param_48 = 0i;
            let _e719 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_46), (&param_47), (&param_48));
            open_1 = ((_e716 * _e719.w) < 1.04f);
            let _e723 = open_1;
            rayHidden = !(_e723);
            last_1 = 0f;
            hit_1 = -1f;
            let _e726 = area_2[2u];
            texel_1 = (3f / _e726);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e728 = (*r);
            at_5 = _e728;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e729 = k_1;
                if (_e729 < 56i) {
                    let _e731 = last_1;
                    let _e732 = rayArc;
                    if (_e731 >= _e732) {
                        break;
                    }
                    let _e734 = last_1;
                    let _e735 = stride;
                    let _e736 = rayArc;
                    let _e737 = last_1;
                    let _e739 = k_1;
                    let _e745 = rayArc;
                    angle = min((_e734 + max(_e735, ((_e736 - _e737) / f32((56i - _e739))))), _e745);
                    let _e747 = angle;
                    let _e749 = side_3;
                    let _e751 = angle;
                    let _e753 = across_1;
                    d_3 = ((_e749 * cos(_e747)) + (_e753 * sin(_e751)));
                    let _e756 = away_1;
                    let _e757 = rayBend;
                    let _e759 = rayArc;
                    let _e760 = angle;
                    rayFar = ((_e756 * _e757) / max(sin((_e759 - _e760)), 0.00001f));
                    let _e765 = rayFar;
                    let _e766 = area_2;
                    param_49 = _e766;
                    let _e767 = d_3;
                    param_50 = _e767;
                    param_51 = 0i;
                    let _e768 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_49), (&param_50), (&param_51));
                    reach_1 = (_e765 * _e768.w);
                    let _e771 = reach_1;
                    if (_e771 > 1.02f) {
                        local_10 = 0.036f;
                    } else {
                        let _e773 = reach_1;
                        local_10 = clamp((0.36f * (1f - _e773)), 0.0125f, 0.0714f);
                    }
                    let _e777 = local_10;
                    stride = _e777;
                    let _e778 = reach_1;
                    if (_e778 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e780 = d_3;
                        at_5 = _e780;
                    } else {
                        let _e781 = open_1;
                        if _e781 {
                            let _e782 = last_1;
                            lo_1 = _e782;
                            let _e783 = angle;
                            hi_1 = _e783;
                            b = 0i;
                            loop {
                                let _e784 = b;
                                if (_e784 < 5i) {
                                    let _e786 = lo_1;
                                    let _e787 = hi_1;
                                    mid = (0.5f * (_e786 + _e787));
                                    let _e790 = mid;
                                    let _e792 = side_3;
                                    let _e794 = mid;
                                    let _e796 = across_1;
                                    d_3 = ((_e792 * cos(_e790)) + (_e796 * sin(_e794)));
                                    let _e799 = away_1;
                                    let _e800 = rayBend;
                                    let _e802 = area_2;
                                    param_52 = _e802;
                                    let _e803 = d_3;
                                    param_53 = _e803;
                                    param_54 = 0i;
                                    let _e804 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_52), (&param_53), (&param_54));
                                    let _e807 = rayArc;
                                    let _e808 = mid;
                                    if (((_e799 * _e800) * _e804.w) > sin((_e807 - _e808))) {
                                        let _e812 = mid;
                                        hi_1 = _e812;
                                    } else {
                                        let _e813 = mid;
                                        lo_1 = _e813;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e814 = b;
                                    b = (_e814 + 1i);
                                }
                            }
                            let _e816 = hi_1;
                            let _e817 = texel_1;
                            let _e820 = side_3;
                            let _e822 = hi_1;
                            let _e823 = texel_1;
                            let _e826 = across_1;
                            let _e829 = area_2;
                            param_55 = _e829;
                            param_56 = ((_e820 * cos((_e816 + _e817))) + (_e826 * sin((_e822 + _e823))));
                            param_57 = 0i;
                            let _e830 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
                            beyond_1 = _e830.w;
                            let _e832 = away_1;
                            let _e833 = hi_1;
                            let _e836 = rayArc;
                            let _e837 = hi_1;
                            rayRun_1 = ((_e832 * sin(_e833)) / max(sin((_e836 - _e837)), 0.00001f));
                            let _e842 = hi_1;
                            let _e843 = texel_1;
                            let _e846 = side_3;
                            let _e848 = hi_1;
                            let _e849 = texel_1;
                            let _e852 = across_1;
                            at_5 = ((_e846 * cos((_e842 - _e843))) + (_e852 * sin((_e848 - _e849))));
                            let _e855 = area_2;
                            param_58 = _e855;
                            let _e856 = at_5;
                            param_59 = _e856;
                            param_60 = 0i;
                            let _e857 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_58), (&param_59), (&param_60));
                            before = _e857.w;
                            let _e859 = before;
                            let _e860 = beyond_1;
                            jump = (_e859 <= (0.85f * _e860));
                            let _e863 = jump;
                            let _e864 = !(_e863);
                            phi_8336_ = _e864;
                            if _e864 {
                                let _e865 = before;
                                let _e866 = beyond_1;
                                phi_8336_ = (_e865 < (0.97f * _e866));
                            }
                            let _e870 = phi_8336_;
                            if _e870 {
                                let _e871 = hi_1;
                                let _e872 = texel_1;
                                let _e876 = side_3;
                                let _e878 = hi_1;
                                let _e879 = texel_1;
                                let _e883 = across_1;
                                let _e886 = area_2;
                                param_61 = _e886;
                                param_62 = ((_e876 * cos((_e871 + (2f * _e872)))) + (_e883 * sin((_e878 + (2f * _e879)))));
                                param_63 = 0i;
                                let _e887 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_61), (&param_62), (&param_63));
                                further = _e887.w;
                                let _e889 = hi_1;
                                let _e890 = texel_1;
                                let _e894 = side_3;
                                let _e896 = hi_1;
                                let _e897 = texel_1;
                                let _e901 = across_1;
                                let _e904 = area_2;
                                param_64 = _e904;
                                param_65 = ((_e894 * cos((_e889 - (2f * _e890)))) + (_e901 * sin((_e896 - (2f * _e897)))));
                                param_66 = 0i;
                                let _e905 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_64), (&param_65), (&param_66));
                                earlier = _e905.w;
                                let _e907 = beyond_1;
                                let _e908 = before;
                                let _e910 = further;
                                let _e911 = beyond_1;
                                let _e914 = before;
                                let _e915 = earlier;
                                jump = ((_e907 - _e908) > (3f * max(abs((_e910 - _e911)), abs((_e914 - _e915)))));
                            }
                            let _e921 = jump;
                            if !(_e921) {
                                let _e923 = hi_1;
                                let _e925 = side_3;
                                let _e927 = hi_1;
                                let _e929 = across_1;
                                at_5 = ((_e925 * cos(_e923)) + (_e929 * sin(_e927)));
                                let _e932 = rayRun_1;
                                hit_1 = _e932;
                                break;
                            }
                            open_1 = false;
                            let _e933 = hi_1;
                            edge_1 = _e933;
                            let _e934 = beyond_1;
                            edgeFar = (1f / max(_e934, 0.0001f));
                            let _e937 = away_1;
                            let _e938 = rayBend;
                            let _e940 = rayArc;
                            let _e941 = hi_1;
                            let _e946 = edgeFar;
                            gap_1 = (((_e937 * _e938) / max(sin((_e940 - _e941)), 0.00001f)) - _e946);
                        }
                    }
                    let _e948 = open_1;
                    let _e949 = !(_e948);
                    phi_8440_ = _e949;
                    if _e949 {
                        let _e950 = gap_1;
                        let _e951 = angle;
                        let _e952 = edge_1;
                        let _e955 = edgeFar;
                        phi_8440_ = (_e950 < min(((0.7f * (_e951 - _e952)) * _e955), 1f));
                    }
                    let _e960 = phi_8440_;
                    if _e960 {
                        let _e961 = edge_1;
                        let _e962 = texel_1;
                        let _e965 = side_3;
                        let _e967 = edge_1;
                        let _e968 = texel_1;
                        let _e971 = across_1;
                        at_5 = ((_e965 * cos((_e961 + _e962))) + (_e971 * sin((_e967 + _e968))));
                        let _e974 = rayRun_1;
                        hit_1 = _e974;
                        break;
                    }
                    let _e975 = angle;
                    last_1 = _e975;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e976 = k_1;
                    k_1 = (_e976 + 1i);
                }
            }
            let _e978 = rayHidden;
            phi_8471_ = _e978;
            if !(_e978) {
                let _e980 = open_1;
                let _e982 = hit_1;
                phi_8471_ = (!(_e980) && (_e982 < 0f));
            }
            let _e986 = phi_8471_;
            if _e986 {
                let _e987 = (*roughness_2);
                local_11 = max(_e987, 0.5f);
            } else {
                let _e989 = (*roughness_2);
                local_11 = _e989;
            }
            let _e990 = local_11;
            coneWidth = _e990;
            let _e991 = hit_1;
            if (_e991 >= 0f) {
                let _e993 = (*roughness_2);
                let _e994 = hit_1;
                let _e995 = area_2;
                param_67 = _e995;
                let _e996 = at_5;
                param_68 = _e996;
                param_69 = 0i;
                let _e997 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_67), (&param_68), (&param_69));
                coneWidth = min((_e993 * sqrt(min((_e994 * _e997.w), 4f))), 1f);
            }
            let _e1004 = coneWidth;
            level_3 = (5f * _e1004);
            let _e1006 = level_3;
            let _e1009 = area_2;
            param_70 = _e1009;
            let _e1010 = at_5;
            param_71 = _e1010;
            param_72 = i32(floor(_e1006));
            let _e1011 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_70), (&param_71), (&param_72));
            let _e1013 = level_3;
            let _e1016 = area_2;
            param_73 = _e1016;
            let _e1017 = at_5;
            param_74 = _e1017;
            param_75 = i32(ceil(_e1013));
            let _e1018 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_73), (&param_74), (&param_75));
            let _e1020 = level_3;
            light_5 = mix(_e1011.xyz, _e1018.xyz, vec3(fract(_e1020)));
            let _e1024 = light_5;
            let _e1026 = size_1[3u];
            let _e1027 = (_e1024 * _e1026);
            let _e1032 = w;
            let _e1034 = liveSum;
            liveSum = (_e1034 + (vec4<f32>(_e1027.x, _e1027.y, _e1027.z, 1f) * _e1032));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1036 = i_2;
            i_2 = (_e1036 + 1i);
        }
    }
    let _e1038 = liveSum;
    return _e1038;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_76: vec3<f32>;
    var param_77: f32;

    let _e339 = unnamed_1.localLights[0i][2u];
    c_5 = _e339;
    let _e343 = unnamed_1.localLights[0i][3u];
    s = _e343;
    let _e344 = c_5;
    let _e346 = (*direction)[0u];
    let _e348 = s;
    let _e350 = (*direction)[2u];
    let _e354 = (*direction)[1u];
    let _e355 = s;
    let _e357 = (*direction)[0u];
    let _e359 = c_5;
    let _e361 = (*direction)[2u];
    param_76 = vec3<f32>(((_e344 * _e346) - (_e348 * _e350)), _e354, ((_e355 * _e357) + (_e359 * _e361)));
    let _e365 = (*pitch_2);
    param_77 = _e365;
    let _e366 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_76), (&param_77));
    return _e366;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e333 = (*face_1);
    let _e334 = (*layer_2);
    let _e339 = (*grid);
    let _e341 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e333 + vec2<f32>(0f, (6f + (8f * _e334)))) / _e339), 0f);
    return _e341.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_3: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e337 = (*roughness_3);
    row = (_e337 * 5f);
    let _e339 = (*face_2);
    let _e340 = row;
    let _e342 = (*layer_3);
    lo_2 = (_e339 + vec2<f32>(0f, (floor(_e340) + (8f * _e342))));
    let _e347 = (*face_2);
    let _e348 = row;
    let _e350 = (*layer_3);
    hi_2 = (_e347 + vec2<f32>(0f, (ceil(_e348) + (8f * _e350))));
    let _e355 = lo_2;
    let _e356 = (*grid_1);
    let _e358 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e355 / _e356), 0f);
    let _e360 = hi_2;
    let _e361 = (*grid_1);
    let _e363 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e360 / _e361), 0f);
    let _e365 = row;
    return mix(_e358.xyz, _e363.xyz, vec3(fract(_e365)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e340 = (*i_3);
    let _e345 = unnamed_1.reflectionData[(4i + (2i * _e340))];
    center = _e345.xyz;
    let _e347 = (*i_3);
    let _e352 = unnamed_1.reflectionData[(5i + (2i * _e347))];
    extents = _e352.xyz;
    let _e354 = center;
    let _e355 = extents;
    let _e357 = (*p_2);
    low = ((_e354 - _e355) - _e357);
    let _e359 = center;
    let _e360 = extents;
    let _e362 = (*p_2);
    high = ((_e359 + _e360) - _e362);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e364 = axis;
        if (_e364 < 3i) {
            let _e366 = axis;
            let _e368 = (*r_1)[_e366];
            if (abs(_e368) >= 0.000001f) {
                let _e371 = t;
                let _e372 = axis;
                let _e374 = low[_e372];
                let _e375 = axis;
                let _e377 = (*r_1)[_e375];
                let _e379 = axis;
                let _e381 = high[_e379];
                let _e382 = axis;
                let _e384 = (*r_1)[_e382];
                t = min(_e371, max((_e374 / _e377), (_e381 / _e384)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e388 = axis;
            axis = (_e388 + 1i);
        }
    }
    let _e390 = t;
    if (_e390 < 100000000000000000000000000000f) {
        let _e392 = (*p_2);
        let _e393 = (*r_1);
        let _e394 = t;
        let _e398 = center;
        local_12 = ((_e392 + (_e393 * max(_e394, 0f))) - _e398);
    } else {
        let _e400 = (*r_1);
        local_12 = _e400;
    }
    let _e401 = local_12;
    return _e401;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_13: f32;

    let _e337 = (*i_4);
    let _e342 = unnamed_1.reflectionData[(4i + (2i * _e337))];
    shape_1 = _e342;
    let _e343 = (*i_4);
    let _e348 = unnamed_1.reflectionData[(5i + (2i * _e343))];
    size_2 = _e348;
    let _e349 = size_2;
    let _e351 = (*p_3);
    let _e352 = shape_1;
    inside_3 = (_e349.xyz - abs((_e351 - _e352.xyz)));
    let _e358 = inside_3[0u];
    let _e360 = inside_3[1u];
    let _e362 = inside_3[2u];
    margin_1 = min(_e358, min(_e360, _e362));
    let _e365 = margin_1;
    if (_e365 <= 0f) {
        return 0f;
    }
    let _e368 = shape_1[3u];
    if (_e368 > 0f) {
        let _e370 = margin_1;
        let _e372 = shape_1[3u];
        local_13 = min((_e370 / _e372), 1f);
    } else {
        local_13 = 1f;
    }
    let _e375 = local_13;
    return _e375;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e333 = (*d_4);
    a_1 = abs(_e333);
    let _e335 = (*d_4);
    let _e338 = a_1[0u];
    let _e340 = a_1[1u];
    let _e343 = a_1[2u];
    p_4 = (_e335.xy / vec2(((_e338 + _e340) + _e343)));
    let _e348 = (*d_4)[2u];
    if (_e348 < 0f) {
        let _e350 = p_4;
        let _e356 = p_4[0u];
        let _e360 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e350.yx)) * vec2<f32>(select(-1f, 1f, (_e356 >= 0f)), select(-1f, 1f, (_e360 >= 0f))));
    }
    let _e365 = p_4;
    return ((_e365 * 0.5f) + vec2(0.5f));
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

    let _e379 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e379.xyz);
    let _e383 = count_3[0u];
    if (_e383 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e387 = unnamed_1.bakedLight[2i];
    spacing = _e387.xyz;
    let _e389 = count_3;
    last_2 = vec3<f32>((_e389 - vec3(1i)));
    let _e393 = world_1;
    let _e396 = unnamed_1.bakedLight[1i];
    let _e399 = spacing;
    cell_1 = ((_e393 - _e396.xyz) / _e399);
    let _e401 = cell_1;
    let _e403 = cell_1;
    let _e404 = last_2;
    beyond_2 = max(max(-(_e401), (_e403 - _e404)), vec3<f32>(0f, 0f, 0f));
    let _e409 = beyond_2[0u];
    let _e411 = beyond_2[1u];
    let _e413 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e409, max(_e411, _e413)))), 1f);
    let _e419 = inside_4;
    if (_e419 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e422 = spacing[0u];
    let _e424 = spacing[1u];
    let _e426 = spacing[2u];
    nearest = min(_e422, min(_e424, _e426));
    let _e429 = world_1;
    let _e430 = (*n_6);
    let _e432 = (*v_2);
    let _e436 = nearest;
    from_1 = (_e429 + ((((_e430 * 0.6f) + (_e432 * 0.4f)) * 0.25f) * _e436));
    let _e439 = cell_1;
    let _e441 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e439), vec3<f32>(0f, 0f, 0f), _e441));
    let _e444 = cell_1;
    let _e445 = low_1;
    part = clamp((_e444 - vec3<f32>(_e445)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e452 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e452) / 8i);
    let _e455 = columns_1;
    rowShift = firstLeadingBit(_e455);
    let _e457 = (*n_6);
    across_2 = vec4<f32>(1f, _e457.x, _e457.y, _e457.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e462 = i_5;
        if (_e462 < 8i) {
            let _e464 = i_5;
            let _e466 = i_5;
            let _e470 = i_5;
            corner = vec3<i32>((_e464 & 1i), ((_e466 >> u32(1i)) & 1i), (_e470 >> u32(2i)));
            let _e474 = part;
            let _e477 = part;
            let _e478 = corner;
            share = mix((vec3(1f) - _e474), _e477, vec3<f32>(_e478));
            let _e482 = share[0u];
            let _e484 = share[1u];
            let _e487 = share[2u];
            weight = ((_e482 * _e484) * _e487);
            let _e489 = weight;
            if (_e489 < 0.0001f) {
                continue;
            }
            let _e491 = low_1;
            let _e492 = corner;
            let _e494 = count_3;
            at_6 = min((_e491 + _e492), (_e494 - vec3(1i)));
            let _e499 = at_6[2u];
            let _e501 = count_3[1u];
            let _e504 = at_6[1u];
            let _e507 = count_3[0u];
            let _e510 = at_6[0u];
            index_1 = ((((_e499 * _e501) + _e504) * _e507) + _e510);
            let _e512 = index_1;
            let _e513 = columns_1;
            x_2 = ((_e512 & (_e513 - 1i)) * 8i);
            let _e520 = unnamed_1.bakedLight[1i][3u];
            let _e522 = index_1;
            let _e523 = rowShift;
            y_2 = (i32(_e520) + ((_e522 >> u32(_e523)) * 9i));
            let _e530 = unnamed_1.bakedLight[1i];
            let _e532 = at_6;
            let _e534 = spacing;
            probe = (_e530.xyz + (vec3<f32>(_e532) * _e534));
            let _e537 = probe;
            let _e538 = world_1;
            param_78 = (_e537 - _e538);
            let _e540 = (*n_6);
            param_79 = _e540;
            let _e541 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_78), (&param_79));
            let _e542 = (*n_6);
            facing = ((0.5f * dot(_e541, _e542)) + 0.5f);
            let _e546 = facing;
            let _e547 = facing;
            let _e550 = weight;
            weight = (_e550 * ((_e546 * _e547) + 0.05f));
            let _e552 = from_1;
            let _e553 = probe;
            away_2 = (_e552 - _e553);
            let _e555 = away_2;
            range = length(_e555);
            let _e557 = x_2;
            let _e559 = y_2;
            let _e565 = away_2;
            param_80 = _e565;
            let _e566 = (*n_6);
            param_81 = _e566;
            let _e567 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_80), (&param_81));
            param_82 = _e567;
            let _e568 = octahedral_u0028_vf3_u003b((&param_82));
            tile = ((vec2<f32>(f32(_e557), f32((_e559 + 1i))) + vec2(1f)) + (_e568 * 6f));
            let _e573 = unnamed_1.bakedLight[0i];
            let _e575 = tile;
            let _e577 = textureDimensions(environmentMapTexture, 0i);
            let _e581 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e573.xy + _e575) / vec2<f32>(vec2<i32>(_e577))), 0f);
            moments = _e581.xy;
            let _e583 = range;
            let _e585 = moments[0u];
            if (_e583 > _e585) {
                let _e588 = moments[1u];
                let _e590 = moments[0u];
                let _e592 = moments[0u];
                variance = abs((_e588 - (_e590 * _e592)));
                let _e596 = range;
                let _e598 = moments[0u];
                past = (_e596 - _e598);
                let _e600 = variance;
                let _e601 = variance;
                let _e602 = past;
                let _e603 = past;
                seen = (_e600 / max((_e601 + (_e602 * _e603)), 0.00000001f));
                let _e608 = seen;
                let _e609 = seen;
                let _e611 = seen;
                let _e614 = weight;
                weight = (_e614 * max(((_e608 * _e609) * _e611), 0.0001f));
            }
            let _e617 = moments[0u];
            if (_e617 == 0f) {
                let _e619 = x_2;
                param_83 = (_e619 + 3i);
                let _e621 = y_2;
                param_84 = _e621;
                let _e622 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
                if (_e622.x < 0.5f) {
                    let _e625 = weight;
                    weight = (_e625 * 0.001f);
                }
            }
            let _e627 = weight;
            let _e628 = x_2;
            param_85 = _e628;
            let _e629 = y_2;
            param_86 = _e629;
            let _e630 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_85), (&param_86));
            let _e631 = across_2;
            let _e633 = x_2;
            param_87 = (_e633 + 1i);
            let _e635 = y_2;
            param_88 = _e635;
            let _e636 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_87), (&param_88));
            let _e637 = across_2;
            let _e639 = x_2;
            param_89 = (_e639 + 2i);
            let _e641 = y_2;
            param_90 = _e641;
            let _e642 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_89), (&param_90));
            let _e643 = across_2;
            let _e648 = light_6;
            light_6 = (_e648 + (max(vec3<f32>(dot(_e630, _e631), dot(_e636, _e637), dot(_e642, _e643)), vec3<f32>(0f, 0f, 0f)) * _e627));
            let _e650 = weight;
            let _e651 = total;
            total = (_e651 + _e650);
            continue;
        } else {
            break;
        }
        continuing {
            let _e653 = i_5;
            i_5 = (_e653 + 1i);
        }
    }
    let _e655 = light_6;
    let _e656 = total;
    let _e659 = (_e655 / vec3(max(_e656, 0.000000000001f)));
    let _e660 = inside_4;
    return vec4<f32>(_e659.x, _e659.y, _e659.z, _e660);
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

    let _e344 = lightmapCoord_1[2u];
    chart = i32((_e344 + 0.5f));
    let _e350 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e350);
    let _e352 = chart;
    let _e353 = width;
    let _e364 = unnamed_1.bakedLight[2i][3u];
    let _e366 = chart;
    let _e367 = width;
    param_91 = (_e352 - (i32(floor((f32(_e352) / f32(_e353)))) * _e353));
    param_92 = (i32(_e364) + (_e366 / _e367));
    let _e370 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_91), (&param_92));
    place = _e370;
    let _e373 = unnamed_1.bakedLight[0i];
    let _e375 = place;
    let _e380 = lightmapCoord_1;
    let _e383 = place;
    at_7 = (((_e373.xy + _e375.xy) + vec2(0.5f)) + (clamp(_e380.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e383.zw - vec2(1f))));
    let _e389 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e389));
    let _e392 = at_7;
    let _e393 = size_3;
    let _e395 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e392 / _e393), 0f);
    light_7 = _e395.xyz;
    let _e397 = at_7;
    let _e401 = unnamed_1.bakedLight[0i][3u];
    let _e404 = size_3;
    let _e406 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e397 + vec2<f32>(0f, _e401)) / _e404), 0f);
    from_2 = _e406.xyz;
    let _e408 = from_2;
    let _e409 = surfaceNormal_1;
    param_93 = _e409;
    let _e410 = (*n_7);
    param_94 = _e410;
    let _e411 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_93), (&param_94));
    flatLight = (1f + max(dot(_e408, _e411), 0f));
    let _e415 = light_7;
    let _e416 = from_2;
    let _e417 = (*n_7);
    let _e420 = flatLight;
    return (_e415 * clamp(((1f + dot(_e416, _e417)) / _e420), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var phi_7618_: bool;

    phi_7618_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e340 = unnamed_1.bakedLight[0i][2u];
        phi_7618_ = (_e340 < 0.5f);
    }
    let _e343 = phi_7618_;
    if _e343 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e346 = unnamed_1.skyLight[1i];
    let _e347 = _e346.xyz;
    let _e353 = lightmapCoord_1[2u];
    if (_e353 > -0.5f) {
        let _e355 = (*n_8);
        param_95 = _e355;
        let _e356 = lightmapLight_u0028_vf3_u003b((&param_95));
        local_14 = vec4<f32>(_e356.x, _e356.y, _e356.z, 1f);
    } else {
        let _e361 = (*n_8);
        param_96 = _e361;
        let _e362 = (*v_3);
        param_97 = _e362;
        let _e363 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
        local_14 = _e363;
    }
    let _e364 = local_14;
    return (vec4<f32>(_e347.x, _e347.y, _e347.z, 1f) * _e364);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7094_: bool;

    phi_7094_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e334 = unnamed_1.reflectionData[3i][0u];
        phi_7094_ = (_e334 < 0.5f);
    }
    let _e337 = phi_7094_;
    if _e337 {
        return 1f;
    }
    let _e338 = gl_FragCoord_1;
    let _e341 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e338.xy), 0i);
    return _e341.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e332 = (*ndc_1);
    uv_3 = ((_e332.xy * 0.5f) + vec2(0.5f));
    let _e338 = uv_3[1u];
    uv_3[1u] = (1f - _e338);
    let _e341 = uv_3;
    return _e341;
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
    var phi_6471_: bool;
    var phi_6478_: bool;
    var phi_6486_: bool;
    var phi_6493_: bool;
    var phi_6650_: bool;
    var phi_6671_: bool;

    let _e389 = unnamed_1.reflectionData[0i];
    settings = _e389;
    let _e392 = unnamed_1.reflectionData[1i];
    history = _e392;
    phi_6471_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e397 = unnamed_1.reflectionData[3i][1u];
        phi_6471_ = (_e397 < 0.5f);
    }
    let _e400 = phi_6471_;
    phi_6478_ = _e400;
    if !(_e400) {
        let _e403 = history[2u];
        phi_6478_ = (_e403 < 0.5f);
    }
    let _e406 = phi_6478_;
    phi_6486_ = _e406;
    if !(_e406) {
        let _e408 = (*roughness_4);
        let _e410 = history[0u];
        phi_6486_ = (_e408 >= _e410);
    }
    let _e413 = phi_6486_;
    phi_6493_ = _e413;
    if !(_e413) {
        let _e416 = settings[0u];
        phi_6493_ = (_e416 <= 0f);
    }
    let _e419 = phi_6493_;
    if _e419 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e420 = (*v_4);
    let _e422 = (*n_9);
    r_2 = reflect(-(_e420), _e422);
    let _e425 = history[0u];
    let _e428 = history[0u];
    let _e429 = (*roughness_4);
    let _e432 = r_2;
    let _e433 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e425), _e428, _e429)) * (1f - smoothstep(0.55f, 0.9f, dot(_e432, _e433))));
    let _e438 = fade;
    if (_e438 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e441 = settings[1u];
    reach_2 = _e441;
    let _e443 = settings[3u];
    thickness = _e443;
    let _e445 = settings[2u];
    steps = i32(_e445);
    let _e448 = unnamed.camera;
    let _e450 = world_1;
    eyeDistance_1 = distance(_e448.xyz, _e450);
    let _e452 = world_1;
    let _e453 = (*n_9);
    let _e454 = eyeDistance_1;
    start_1 = (_e452 + (_e453 * max(0.01f, (0.002f * _e454))));
    let _e461 = unnamed_1.reflectionMatrices[0i];
    let _e462 = start_1;
    origin = (_e461 * vec4<f32>(_e462.x, _e462.y, _e462.z, 1f));
    let _e470 = unnamed_1.reflectionMatrices[0i];
    let _e471 = r_2;
    along = (_e470 * vec4<f32>(_e471.x, _e471.y, _e471.z, 0f));
    let _e478 = history[1u];
    if (_e478 < 0f) {
        local_15 = 0f;
    } else {
        let _e480 = gl_FragCoord_1;
        let _e483 = history[1u];
        local_15 = fract((52.982918f * fract(dot((_e480.xy + vec2((5.588238f * _e483))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e491 = local_15;
    early = _e491;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e492 = k_2;
        if (_e492 <= 64i) {
            let _e494 = k_2;
            let _e495 = steps;
            if (_e494 > _e495) {
                break;
            }
            let _e497 = k_2;
            let _e499 = early;
            let _e501 = steps;
            f_1 = ((f32(_e497) - _e499) / f32(_e501));
            let _e504 = reach_2;
            let _e505 = f_1;
            let _e507 = f_1;
            t_1 = ((_e504 * _e505) * _e507);
            let _e509 = origin;
            let _e510 = along;
            let _e511 = t_1;
            clip = (_e509 + (_e510 * _e511));
            let _e515 = clip[3u];
            if (_e515 <= 0f) {
                break;
            }
            let _e517 = clip;
            let _e520 = clip[3u];
            ndc_2 = (_e517.xyz / vec3(_e520));
            let _e523 = ndc_2;
            let _e527 = any((abs(_e523.xy) > vec2<f32>(1f, 1f)));
            phi_6650_ = _e527;
            if !(_e527) {
                let _e530 = ndc_2[2u];
                phi_6650_ = (_e530 < 0f);
            }
            let _e533 = phi_6650_;
            if _e533 {
                break;
            }
            let _e534 = ndc_2;
            param_98 = _e534;
            let _e535 = historyUV_u0028_vf3_u003b((&param_98));
            let _e536 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e535, 0f);
            d_5 = _e536.x;
            let _e538 = d_5;
            let _e539 = (_e538 > 0f);
            phi_6671_ = _e539;
            if _e539 {
                let _e540 = d_5;
                let _e542 = ndc_2[2u];
                phi_6671_ = (_e540 > _e542);
            }
            let _e545 = phi_6671_;
            if _e545 {
                let _e548 = unnamed_1.reflectionMatrices[1i];
                let _e549 = ndc_2;
                let _e550 = _e549.xy;
                let _e551 = d_5;
                h_1 = (_e548 * vec4<f32>(_e550.x, _e550.y, _e551, 1f));
                let _e557 = unnamed.camera;
                let _e559 = start_1;
                let _e560 = r_2;
                let _e561 = t_1;
                let _e566 = unnamed.camera;
                let _e568 = h_1;
                let _e571 = h_1[3u];
                gap_2 = (distance(_e557.xyz, (_e559 + (_e560 * _e561))) - distance(_e566.xyz, (_e568.xyz / vec3(_e571))));
                let _e576 = gap_2;
                let _e577 = thickness;
                let _e578 = t_1;
                let _e579 = last_3;
                if (_e576 < (_e577 + (_e578 - _e579))) {
                    let _e583 = t_1;
                    found = _e583;
                    break;
                }
            }
            let _e584 = t_1;
            last_3 = _e584;
            continue;
        } else {
            break;
        }
        continuing {
            let _e585 = k_2;
            k_2 = (_e585 + 1i);
        }
    }
    let _e587 = found;
    if (_e587 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e589 = last_3;
    lo_3 = _e589;
    let _e590 = found;
    hi_3 = _e590;
    k_3 = 0i;
    loop {
        let _e591 = k_3;
        if (_e591 < 6i) {
            let _e593 = lo_3;
            let _e594 = hi_3;
            mid_1 = (0.5f * (_e593 + _e594));
            let _e597 = origin;
            let _e598 = along;
            let _e599 = mid_1;
            clip_1 = (_e597 + (_e598 * _e599));
            let _e602 = clip_1;
            let _e605 = clip_1[3u];
            ndc_3 = (_e602.xyz / vec3(_e605));
            let _e608 = ndc_3;
            param_99 = _e608;
            let _e609 = historyUV_u0028_vf3_u003b((&param_99));
            let _e610 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e609, 0f);
            d_6 = _e610.x;
            let _e612 = d_6;
            let _e614 = ndc_3[2u];
            if (_e612 > _e614) {
                let _e616 = mid_1;
                hi_3 = _e616;
            } else {
                let _e617 = mid_1;
                lo_3 = _e617;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e618 = k_3;
            k_3 = (_e618 + 1i);
        }
    }
    let _e620 = origin;
    let _e621 = along;
    let _e622 = hi_3;
    clip_2 = (_e620 + (_e621 * _e622));
    let _e625 = clip_2;
    let _e628 = clip_2[3u];
    ndc_4 = (_e625.xyz / vec3(_e628));
    let _e631 = ndc_4;
    param_100 = _e631;
    let _e632 = historyUV_u0028_vf3_u003b((&param_100));
    uv_4 = _e632;
    let _e633 = uv_4;
    let _e634 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e633, 0f);
    d_7 = _e634.x;
    let _e636 = d_7;
    if (_e636 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e640 = unnamed_1.reflectionMatrices[1i];
    let _e641 = ndc_4;
    let _e642 = _e641.xy;
    let _e643 = d_7;
    h_2 = (_e640 * vec4<f32>(_e642.x, _e642.y, _e643, 1f));
    let _e648 = h_2;
    let _e651 = h_2[3u];
    hit_2 = (_e648.xyz / vec3(_e651));
    let _e656 = unnamed_1.reflectionMatrices[2i];
    let _e657 = hit_2;
    before_1 = (_e656 * vec4<f32>(_e657.x, _e657.y, _e657.z, 1f));
    let _e664 = before_1[3u];
    if (_e664 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e666 = before_1;
    let _e669 = before_1[3u];
    previous = (_e666.xyz / vec3(_e669));
    let _e672 = previous;
    if any((abs(_e672.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e677 = previous;
    param_101 = _e677;
    let _e678 = historyUV_u0028_vf3_u003b((&param_101));
    back = _e678;
    let _e679 = back;
    let _e680 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e679, 0f);
    pd = _e680.x;
    let _e682 = pd;
    if (_e682 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e686 = unnamed_1.reflectionMatrices[3i];
    let _e687 = previous;
    let _e688 = _e687.xy;
    let _e689 = pd;
    ph = (_e686 * vec4<f32>(_e688.x, _e688.y, _e689, 1f));
    let _e694 = thickness;
    let _e697 = unnamed.camera;
    let _e699 = hit_2;
    tolerance = max((0.5f * _e694), (0.02f * distance(_e697.xyz, _e699)));
    let _e703 = ph;
    let _e706 = ph[3u];
    let _e709 = hit_2;
    let _e711 = tolerance;
    if (distance((_e703.xyz / vec3(_e706)), _e709) > _e711) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e713 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e713));
    let _e716 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e716));
    let _e721 = back;
    let _e722 = size_4;
    let _e725 = limit_1;
    let _e727 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e721, (vec2(0.5f) / _e722), _e725), 0f);
    c_6 = _e727.xyz;
    let _e729 = (*roughness_4);
    let _e730 = (*roughness_4);
    let _e732 = hi_3;
    let _e735 = unnamed.camera;
    let _e737 = hit_2;
    spread_1 = min((((_e729 * _e730) * _e732) / max(distance(_e735.xyz, _e737), 0.1f)), 0.05f);
    let _e742 = spread_1;
    let _e744 = size_4[1u];
    if ((_e742 * _e744) >= 1f) {
        let _e747 = spread_1;
        let _e749 = size_4[1u];
        let _e752 = size_4[0u];
        let _e754 = spread_1;
        o = vec2<f32>(((_e747 * _e749) / _e752), _e754);
        let _e756 = back;
        let _e757 = o;
        let _e759 = size_4;
        let _e762 = limit_1;
        let _e764 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e756 + _e757), (vec2(0.5f) / _e759), _e762), 0f);
        let _e766 = c_6;
        c_6 = (_e766 + _e764.xyz);
        let _e768 = back;
        let _e769 = o;
        let _e771 = size_4;
        let _e774 = limit_1;
        let _e776 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e768 - _e769), (vec2(0.5f) / _e771), _e774), 0f);
        let _e778 = c_6;
        c_6 = (_e778 + _e776.xyz);
        let _e780 = back;
        let _e782 = o[0u];
        let _e784 = o[1u];
        let _e788 = size_4;
        let _e791 = limit_1;
        let _e793 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e780 + vec2<f32>(_e782, -(_e784))), (vec2(0.5f) / _e788), _e791), 0f);
        let _e795 = c_6;
        c_6 = (_e795 + _e793.xyz);
        let _e797 = back;
        let _e799 = o[0u];
        let _e802 = o[1u];
        let _e805 = size_4;
        let _e808 = limit_1;
        let _e810 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e797 + vec2<f32>(-(_e799), _e802)), (vec2(0.5f) / _e805), _e808), 0f);
        let _e812 = c_6;
        c_6 = (_e812 + _e810.xyz);
        let _e814 = c_6;
        c_6 = (_e814 * 0.2f);
    }
    let _e817 = surfaceMode[1u];
    if (_e817 < 0.5f) {
        let _e819 = c_6;
        param_102 = _e819;
        let _e820 = srgbToLinear_u0028_vf3_u003b((&param_102));
        c_6 = _e820;
    }
    let _e823 = unnamed.sun[3u];
    let _e825 = c_6;
    c_6 = (_e825 / vec3(max(_e823, 0.000001f)));
    let _e828 = uv_4;
    let _e829 = uv_4;
    let _e833 = back;
    let _e834 = back;
    edge_2 = min(min(_e828, (vec2(1f) - _e829)), min(_e833, (vec2(1f) - _e834)));
    let _e839 = fade;
    let _e841 = edge_2[0u];
    let _e843 = edge_2[1u];
    confidence = (_e839 * smoothstep(0f, 0.06f, min(_e841, _e843)));
    let _e847 = hi_3;
    let _e848 = reach_2;
    let _e852 = confidence;
    confidence = (_e852 * (1f - smoothstep(0.75f, 1f, (_e847 / _e848))));
    let _e854 = c_6;
    let _e855 = max(_e854, vec3<f32>(0f, 0f, 0f));
    let _e856 = confidence;
    let _e858 = settings[0u];
    return vec4<f32>(_e855.x, _e855.y, _e855.z, (_e856 * _e858));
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

    let _e404 = unnamed_1.localLights[0i][1u];
    intensity = _e404;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e405 = (*n_10);
    param_103 = _e405;
    let _e406 = (*v_5);
    param_104 = _e406;
    let _e407 = (*roughness_5);
    param_105 = _e407;
    let _e408 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_103), (&param_104), (&param_105));
    traced = _e408;
    let _e409 = screenOcclusion_u0028_();
    let _e410 = (*ao_1);
    (*ao_1) = (_e410 * _e409);
    let _e412 = (*n_10);
    param_106 = _e412;
    let _e413 = (*v_5);
    param_107 = _e413;
    let _e414 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    baked = _e414;
    let _e415 = intensity;
    if (_e415 < 0f) {
        let _e417 = baked;
        let _e420 = baked[3u];
        let _e423 = (*base_2);
        let _e425 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e417.xyz, vec3(_e420)) * _e423) * (1f - _e425));
        let _e429 = traced[3u];
        if (_e429 > 0f) {
            let _e431 = (*n_10);
            let _e432 = (*v_5);
            nv = clamp(dot(_e431, _e432), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e435 = (*roughness_5);
            let _e436 = c0_;
            let _e438 = c1_;
            q_1 = ((_e436 * _e435) + _e438);
            let _e441 = q_1[0u];
            let _e443 = q_1[0u];
            let _e445 = nv;
            let _e450 = q_1[0u];
            let _e453 = q_1[1u];
            a004_ = ((min((_e441 * _e443), exp2((-9.28f * _e445))) * _e450) + _e453);
            let _e455 = a004_;
            let _e457 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e455) + _e457.zw);
            let _e460 = traced;
            let _e463 = traced[3u];
            let _e465 = (*base_2);
            let _e466 = (*metallic_1);
            let _e470 = ab[0u];
            let _e473 = ab[1u];
            let _e474 = (*metallic_1);
            let _e480 = (*ao_1);
            (*reflection_1) = (((_e460.xyz * _e463) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e465, vec3(_e466)) * _e470) + vec3((_e473 * mix(1f, 1f, _e474))))) * _e480);
        }
        let _e482 = ambient;
        let _e483 = (*ao_1);
        let _e485 = (*reflection_1);
        return ((_e482 * _e483) + _e485);
    }
    let _e490 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e490, 1f);
    let _e492 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e492));
    let _e495 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e495).x) / 6f);
    let _e503 = unnamed_1.bakedLight[3i][3u];
    if (_e503 > 0f) {
        let _e508 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e508;
        let _e509 = textureDimensions(environmentMapTexture, 0i);
        let _e512 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e509)) / vec2(_e512));
    }
    let _e515 = (*v_5);
    let _e517 = (*n_10);
    r_3 = reflect(-(_e515), _e517);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e522 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e522);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e524 = i_6;
        if (_e524 < 4i) {
            let _e526 = i_6;
            let _e527 = probes;
            let _e529 = rest;
            if ((_e526 >= _e527) || (_e529 <= 0f)) {
                break;
            }
            let _e532 = i_6;
            param_108 = _e532;
            let _e533 = world_1;
            param_109 = _e533;
            let _e534 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_108), (&param_109));
            let _e535 = rest;
            w_1 = min(_e534, _e535);
            let _e537 = w_1;
            if (_e537 <= 0f) {
                continue;
            }
            let _e539 = w_1;
            let _e540 = i_6;
            let _e546 = unnamed_1.reflectionData[(5i + (2i * _e540))][3u];
            scale = (_e539 * _e546);
            let _e548 = scale;
            let _e549 = i_6;
            param_110 = _e549;
            let _e550 = world_1;
            param_111 = _e550;
            let _e551 = r_3;
            param_112 = _e551;
            let _e552 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112));
            param_113 = _e552;
            let _e553 = pitch_3;
            param_114 = _e553;
            let _e554 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_113), (&param_114));
            let _e555 = i_6;
            param_115 = _e554;
            param_116 = f32((_e555 + 1i));
            let _e558 = (*roughness_5);
            param_117 = _e558;
            let _e559 = grid_2;
            param_118 = _e559;
            let _e560 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_115), (&param_116), (&param_117), (&param_118));
            let _e562 = prefiltered;
            prefiltered = (_e562 + (_e560 * _e548));
            let _e564 = scale;
            let _e565 = (*n_10);
            param_119 = _e565;
            let _e566 = pitch_3;
            param_120 = _e566;
            let _e567 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_119), (&param_120));
            let _e568 = i_6;
            param_121 = _e567;
            param_122 = f32((_e568 + 1i));
            let _e571 = grid_2;
            param_123 = _e571;
            let _e572 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_121), (&param_122), (&param_123));
            let _e574 = irradianceOverPi;
            irradianceOverPi = (_e574 + (_e572 * _e564));
            let _e576 = w_1;
            let _e577 = rest;
            rest = (_e577 - _e576);
            continue;
        } else {
            break;
        }
        continuing {
            let _e579 = i_6;
            i_6 = (_e579 + 1i);
        }
    }
    let _e581 = rest;
    if (_e581 > 0f) {
        let _e583 = rest;
        let _e584 = intensity;
        let _e589 = unnamed_1.hazeColors[0i][3u];
        let _e592 = r_3;
        param_124 = _e592;
        let _e593 = pitch_3;
        param_125 = _e593;
        let _e594 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_124), (&param_125));
        param_126 = _e594;
        param_127 = 0f;
        let _e595 = (*roughness_5);
        param_128 = _e595;
        let _e596 = grid_2;
        param_129 = _e596;
        let _e597 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_126), (&param_127), (&param_128), (&param_129));
        let _e599 = prefiltered;
        prefiltered = (_e599 + (_e597 * ((_e583 * _e584) * (1f - _e589))));
        let _e601 = rest;
        let _e602 = intensity;
        let _e604 = (*n_10);
        param_130 = _e604;
        let _e605 = pitch_3;
        param_131 = _e605;
        let _e606 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_130), (&param_131));
        param_132 = _e606;
        param_133 = 0f;
        let _e607 = grid_2;
        param_134 = _e607;
        let _e608 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_132), (&param_133), (&param_134));
        let _e610 = irradianceOverPi;
        irradianceOverPi = (_e610 + (_e608 * (_e601 * _e602)));
    }
    let _e613 = baked[3u];
    if (_e613 > 0f) {
        let _e615 = baked;
        let _e618 = irradianceOverPi;
        dark = min(1f, (dot(_e615.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e618, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e623 = dark;
        let _e625 = baked[3u];
        let _e627 = prefiltered;
        prefiltered = (_e627 * mix(1f, _e623, _e625));
        let _e629 = irradianceOverPi;
        let _e630 = baked;
        let _e633 = baked[3u];
        irradianceOverPi = mix(_e629, _e630.xyz, vec3(_e633));
    }
    let _e636 = (*n_10);
    param_135 = _e636;
    let _e637 = r_3;
    param_136 = _e637;
    let _e638 = (*roughness_5);
    param_137 = _e638;
    let _e639 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_135), (&param_136), (&param_137));
    liveLight = _e639;
    let _e640 = mirrorShare;
    let _e643 = traced[3u];
    traced[3u] = (_e643 * (1f - _e640));
    let _e646 = prefiltered;
    let _e648 = liveLight[3u];
    let _e651 = liveLight;
    let _e654 = traced;
    let _e657 = traced[3u];
    prefiltered = mix(((_e646 * (1f - _e648)) + _e651.xyz), _e654.xyz, vec3(_e657));
    let _e660 = (*n_10);
    let _e661 = (*v_5);
    let _e664 = (*roughness_5);
    param_138 = vec2<f32>(clamp(dot(_e660, _e661), 0f, 1f), _e664);
    let _e666 = pitch_3;
    param_139 = _e666;
    let _e667 = innerTile_u0028_vf2_u003b_f1_u003b((&param_138), (&param_139));
    lut = _e667;
    let _e668 = lut;
    let _e670 = grid_2;
    let _e672 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e668 + vec2<f32>(0f, 7f)) / _e670), 0f);
    ab_1 = _e672.xy;
    let _e674 = (*base_2);
    let _e675 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e674, vec3(_e675));
    let _e678 = f0_;
    let _e680 = ab_1[0u];
    let _e683 = ab_1[1u];
    let _e684 = (*metallic_1);
    f_2 = ((_e678 * _e680) + vec3((_e683 * mix(1f, 1f, _e684))));
    let _e689 = (*ao_1);
    let _e690 = prefiltered;
    let _e692 = f_2;
    (*reflection_1) = ((_e690 * _e689) * _e692);
    let _e694 = (*reflection_1);
    let _e695 = (*ao_1);
    let _e696 = irradianceOverPi;
    let _e698 = (*base_2);
    let _e700 = (*metallic_1);
    let _e703 = f_2;
    return (_e694 + ((((_e696 * _e695) * _e698) * (1f - _e700)) * (vec3(1f) - _e703)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e337 = (*areaShare);
    (*areaShare) = clamp(_e337, 0.000001f, 0.9999f);
    let _e339 = (*upright);
    let _e340 = (*upright);
    let _e342 = (*areaShare);
    if ((_e339 * _e340) > _e342) {
        let _e344 = (*upright);
        return max(_e344, 0f);
    }
    let _e346 = (*upright);
    let _e347 = (*upright);
    areaSlope = sqrt(max((1f - (_e346 * _e347)), 0.000001f));
    let _e352 = (*areaShare);
    areaCot = sqrt(((1f / _e352) - 1f));
    let _e356 = areaCot;
    let _e358 = (*upright);
    let _e360 = areaSlope;
    areaCut = clamp(((-(_e356) * _e358) / _e360), -1f, 1f);
    let _e363 = areaSlope;
    let _e364 = areaCut;
    let _e365 = areaCut;
    areaChord = (_e363 * sqrt((1f - (_e364 * _e365))));
    let _e370 = (*upright);
    let _e371 = areaCut;
    let _e374 = areaCot;
    let _e375 = areaChord;
    let _e378 = (*areaShare);
    let _e380 = areaChord;
    let _e381 = areaCot;
    areaSum = ((((_e370 * acos(_e371)) - (_e374 * _e375)) * _e378) + atan2(_e380, _e381));
    let _e384 = areaSum;
    let _e385 = (*areaShare);
    return max(0f, (_e384 / (3.1415927f * _e385)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_16: f32;

    let _e335 = (*a_2);
    let _e336 = (*b_1);
    areaPerp = cross(_e335, _e336);
    let _e338 = areaPerp;
    areaSine = length(_e338);
    let _e340 = areaPerp;
    let _e341 = areaSine;
    if (_e341 > 0.0001f) {
        let _e343 = areaSine;
        let _e344 = (*a_2);
        let _e345 = (*b_1);
        let _e348 = areaSine;
        local_16 = (atan2(_e343, dot(_e344, _e345)) / _e348);
    } else {
        local_16 = 1f;
    }
    let _e350 = local_16;
    return (_e340 * _e350);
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

    let _e347 = (*areaCenter);
    let _e348 = (*areaSide);
    let _e350 = (*areaRise);
    a_3 = normalize(((_e347 - _e348) - _e350));
    let _e353 = (*areaCenter);
    let _e354 = (*areaSide);
    let _e356 = (*areaRise);
    b_2 = normalize(((_e353 + _e354) - _e356));
    let _e359 = (*areaCenter);
    let _e360 = (*areaSide);
    let _e362 = (*areaRise);
    c_7 = normalize(((_e359 + _e360) + _e362));
    let _e365 = (*areaCenter);
    let _e366 = (*areaSide);
    let _e368 = (*areaRise);
    d_8 = normalize(((_e365 - _e366) + _e368));
    let _e371 = a_3;
    param_140 = _e371;
    let _e372 = b_2;
    param_141 = _e372;
    let _e373 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    let _e374 = b_2;
    param_142 = _e374;
    let _e375 = c_7;
    param_143 = _e375;
    let _e376 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_142), (&param_143));
    let _e378 = c_7;
    param_144 = _e378;
    let _e379 = d_8;
    param_145 = _e379;
    let _e380 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    let _e382 = d_8;
    param_146 = _e382;
    let _e383 = a_3;
    param_147 = _e383;
    let _e384 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
    total_1 = ((((_e373 + _e376) + _e380) + _e384) * 0.5f);
    let _e387 = total_1;
    let _e388 = (*areaCenter);
    if (dot(_e387, _e388) < 0f) {
        let _e391 = total_1;
        local_17 = -(_e391);
    } else {
        let _e393 = total_1;
        local_17 = _e393;
    }
    let _e394 = local_17;
    return _e394;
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

    let _e383 = (*v_6);
    let _e385 = (*n_11);
    areaMirror = reflect(-(_e383), _e385);
    let _e387 = areaMirror;
    let _e388 = (*areaFacing);
    slant_1 = dot(_e387, _e388);
    let _e390 = (*areaCenter_1);
    let _e391 = (*areaFacing);
    areaAhead = dot(_e390, _e391);
    let _e393 = slant_1;
    if (_e393 < -0.0001f) {
        let _e395 = areaAhead;
        let _e396 = slant_1;
        local_18 = (_e395 / _e396);
    } else {
        let _e398 = (*areaCenter_1);
        local_18 = (10000f * length(_e398));
    }
    let _e401 = local_18;
    reach_3 = _e401;
    let _e402 = areaMirror;
    let _e403 = reach_3;
    let _e405 = (*areaCenter_1);
    areaPoint = ((_e402 * _e403) - _e405);
    let _e407 = (*areaCenter_1);
    let _e408 = (*areaSide_1);
    let _e409 = areaPoint;
    let _e410 = (*areaSide_1);
    let _e412 = (*areaSide_1);
    let _e413 = (*areaSide_1);
    let _e419 = (*areaRise_1);
    let _e420 = areaPoint;
    let _e421 = (*areaRise_1);
    let _e423 = (*areaRise_1);
    let _e424 = (*areaRise_1);
    nearest_1 = ((_e407 + (_e408 * clamp((dot(_e409, _e410) / dot(_e412, _e413)), -1f, 1f))) + (_e419 * clamp((dot(_e420, _e421) / dot(_e423, _e424)), -1f, 1f)));
    let _e430 = nearest_1;
    l = normalize(_e430);
    let _e432 = (*v_6);
    let _e433 = l;
    param_148 = (_e432 + _e433);
    let _e435 = (*n_11);
    param_149 = _e435;
    let _e436 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    h_3 = _e436;
    let _e437 = (*n_11);
    let _e438 = l;
    nl = clamp(dot(_e437, _e438), 0f, 1f);
    let _e441 = (*n_11);
    let _e442 = (*v_6);
    nv_1 = clamp(dot(_e441, _e442), 0f, 1f);
    let _e445 = (*n_11);
    let _e446 = h_3;
    nh = clamp(dot(_e445, _e446), 0f, 1f);
    let _e449 = (*v_6);
    let _e450 = h_3;
    vh = clamp(dot(_e449, _e450), 0f, 1f);
    let _e453 = (*roughness_6);
    let _e454 = (*roughness_6);
    let _e456 = (*roughness_6);
    let _e458 = (*roughness_6);
    a2_ = (((_e453 * _e454) * _e456) * _e458);
    let _e460 = nh;
    let _e461 = nh;
    let _e464 = a2_;
    let _e465 = nh;
    let _e467 = nh;
    f_3 = ((1f - (_e460 * _e461)) + ((_e464 * _e465) * _e467));
    let _e470 = nl;
    let _e471 = nv_1;
    let _e472 = nv_1;
    let _e474 = a2_;
    let _e477 = a2_;
    let _e481 = nv_1;
    let _e482 = nl;
    let _e483 = nl;
    let _e485 = a2_;
    let _e488 = a2_;
    smith = ((_e470 * sqrt((((_e471 * _e472) * (1f - _e474)) + _e477))) + (_e481 * sqrt((((_e482 * _e483) * (1f - _e485)) + _e488))));
    let _e493 = smith;
    if (_e493 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e495 = a2_;
    let _e496 = f_3;
    let _e498 = f_3;
    let _e501 = smith;
    let _e504 = nl;
    areaLobe = (((_e495 / ((3.1415927f * _e496) * _e498)) * (0.5f / _e501)) * _e504);
    let _e506 = areaLobe;
    let _e507 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e506 * _e507), 50f))));
    let _e513 = (*roughness_6);
    areaRough = smoothstep(0.65f, 0.9f, _e513);
    let _e515 = areaRough;
    if (_e515 < 1f) {
        let _e517 = (*v_6);
        let _e518 = (*n_11);
        let _e521 = (*n_11)[0u];
        if (abs(_e521) < 0.9f) {
            let _e524 = (*n_11);
            local_19 = normalize(cross(_e524, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e527 = (*n_11);
            local_19 = normalize(cross(_e527, vec3<f32>(0f, 1f, 0f)));
        }
        param_150 = cross(_e517, _e518);
        let _e530 = local_19;
        param_151 = _e530;
        let _e531 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
        areaAcross = _e531;
        let _e532 = (*roughness_6);
        let _e534 = (*roughness_6);
        areaWide = ((2f * _e532) * _e534);
        let _e536 = areaWide;
        let _e537 = nv_1;
        areaNarrow = (_e536 * max(_e537, 0.05f));
        let _e540 = areaAcross;
        let _e541 = areaWide;
        let _e543 = (_e540 / vec3(_e541));
        let _e544 = areaAcross;
        let _e545 = areaMirror;
        let _e547 = areaNarrow;
        let _e549 = (cross(_e544, _e545) / vec3(_e547));
        let _e550 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e543.x, _e543.y, _e543.z), vec3<f32>(_e549.x, _e549.y, _e549.z), vec3<f32>(_e550.x, _e550.y, _e550.z)));
        let _e565 = areaSqueeze;
        let _e566 = (*areaCenter_1);
        let _e568 = areaSqueeze;
        let _e569 = (*areaSide_1);
        let _e571 = areaSqueeze;
        let _e572 = (*areaRise_1);
        param_152 = (_e565 * _e566);
        param_153 = (_e568 * _e569);
        param_154 = (_e571 * _e572);
        let _e574 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_152), (&param_153), (&param_154));
        areaGathered = _e574;
        let _e575 = areaGathered;
        areaShare_1 = length(_e575);
        let _e577 = areaSqueeze;
        let _e578 = l;
        areaToward = (_e577 * _e578);
        let _e580 = areaToward;
        let _e581 = areaToward;
        areaSpread = dot(_e580, _e581);
        let _e584 = areaToward[2u];
        let _e586 = areaWide;
        let _e588 = areaNarrow;
        let _e590 = areaSpread;
        let _e592 = areaSpread;
        areaDensity = (max(_e584, 0f) / ((((3.1415927f * _e586) * _e588) * _e590) * _e592));
        let _e595 = areaShare_1;
        if (_e595 > 0.000000001f) {
            let _e597 = areaShare_1;
            let _e600 = areaGathered[2u];
            let _e601 = areaShare_1;
            let _e603 = areaShare_1;
            param_155 = (_e600 / _e601);
            param_156 = (_e603 / 3.1415927f);
            let _e605 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_155), (&param_156));
            let _e607 = areaLobe;
            let _e608 = areaDensity;
            local_20 = (((_e597 / 3.1415927f) * _e605) * min((_e607 / max(_e608, 0.000000001f)), 1.5f));
        } else {
            local_20 = 0f;
        }
        let _e613 = local_20;
        areaInLobe = _e613;
        let _e614 = areaInLobe;
        let _e615 = areaFilled;
        let _e616 = areaRough;
        areaFilled = mix(_e614, _e615, _e616);
    }
    let _e618 = vh;
    schlick = pow((1f - _e618), 5f);
    let _e621 = schlick;
    let _e626 = (*base_3);
    let _e627 = schlick;
    let _e630 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e621)))), mix(_e626, vec3<f32>(1f, 1f, 1f), vec3(_e627)), vec3(_e630));
    let _e633 = areaFresnel;
    let _e634 = (*highlight);
    let _e635 = areaFilled;
    let _e638 = (*solidAngle);
    return (_e633 * (((_e634 * _e635) * 3.1415927f) / max(_e638, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_21: f32;
    var local_22: f32;
    var smokeAfter: f32;
    var local_23: f32;

    let _e339 = (*at_8);
    (*at_8) = clamp(_e339, 0f, 8f);
    let _e341 = (*at_8);
    k_4 = min(i32(_e341), 7i);
    let _e344 = k_4;
    if (_e344 == 0i) {
        local_21 = 0f;
    } else {
        let _e346 = k_4;
        if (_e346 <= 4i) {
            let _e348 = k_4;
            let _e351 = (*smokeNear)[(_e348 - 1i)];
            local_22 = _e351;
        } else {
            let _e352 = k_4;
            let _e355 = (*smokeFar)[(_e352 - 5i)];
            local_22 = _e355;
        }
        let _e356 = local_22;
        local_21 = _e356;
    }
    let _e357 = local_21;
    before_2 = _e357;
    let _e358 = k_4;
    if (_e358 < 4i) {
        let _e360 = k_4;
        let _e362 = (*smokeNear)[_e360];
        local_23 = _e362;
    } else {
        let _e363 = k_4;
        let _e366 = (*smokeFar)[(_e363 - 4i)];
        local_23 = _e366;
    }
    let _e367 = local_23;
    smokeAfter = _e367;
    let _e368 = before_2;
    let _e369 = smokeAfter;
    let _e370 = (*at_8);
    let _e371 = k_4;
    return exp(-(mix(_e368, _e369, (_e370 - f32(_e371)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e331 = (*index_2);
    let _e333 = (*index_2);
    let _e337 = textureLoad(localLightDataTexture, vec2<i32>((_e331 & 255i), (_e333 >> u32(8i))), 0i);
    return _e337;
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

    let _e358 = unnamed_1.localLights[1i][3u];
    let _e360 = (*i_7);
    let _e364 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e358) + (3i * (_e360 - i32(_e364))));
    let _e369 = (*ray_2);
    let _e371 = smokeMore;
    param_157 = (_e371 + 1i);
    let _e373 = lightTexel_u0028_i1_u003b((&param_157));
    let _e376 = smokeMore;
    param_158 = (_e376 + 2i);
    let _e378 = lightTexel_u0028_i1_u003b((&param_158));
    at_9 = ((length(_e369) - _e373.w) * _e378.w);
    let _e381 = at_9;
    if (_e381 <= 0f) {
        return 1f;
    }
    let _e383 = (*ray_2);
    let _e385 = (*ray_2)[0u];
    let _e388 = (*ray_2)[1u];
    let _e392 = (*ray_2)[2u];
    o_1 = (_e383 / vec3(max(((abs(_e385) + abs(_e388)) + abs(_e392)), 0.000000001f)));
    let _e399 = o_1[2u];
    if (_e399 >= 0f) {
        let _e401 = o_1;
        local_24 = _e401.xy;
    } else {
        let _e403 = o_1;
        let _e409 = o_1[0u];
        let _e413 = o_1[1u];
        local_24 = ((vec2(1f) - abs(_e403.yx)) * vec2<f32>(select(-1f, 1f, (_e409 >= 0f)), select(-1f, 1f, (_e413 >= 0f))));
    }
    let _e418 = local_24;
    q_2 = _e418;
    let _e419 = q_2;
    uv_5 = ((((_e419 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e426 = uv_5;
    first_1 = floor(_e426);
    let _e428 = uv_5;
    let _e429 = first_1;
    f_4 = (_e428 - _e429);
    let _e434 = unnamed_1.smokeMap[3i][0u];
    let _e436 = (*smokeSlot);
    let _e449 = unnamed_1.smokeMap[3i][1u];
    let _e451 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e434) + (128i * (_e436 - (i32(floor((f32(_e436) / f32(2i)))) * 2i)))), (i32(_e449) + (64i * (_e451 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_12 = 0i;
    loop {
        let _e456 = n_12;
        if (_e456 < 4i) {
            let _e458 = n_12;
            let _e460 = n_12;
            smokeStep = vec2<i32>((_e458 & 1i), (_e460 >> u32(1i)));
            let _e464 = first_1;
            let _e466 = smokeStep;
            texel_2 = (vec2<i32>(_e464) + _e466);
            let _e469 = smokeStep[0u];
            if (_e469 == 1i) {
                let _e472 = f_4[0u];
                local_25 = _e472;
            } else {
                let _e474 = f_4[0u];
                local_25 = (1f - _e474);
            }
            let _e476 = local_25;
            let _e478 = smokeStep[1u];
            if (_e478 == 1i) {
                let _e481 = f_4[1u];
                local_26 = _e481;
            } else {
                let _e483 = f_4[1u];
                local_26 = (1f - _e483);
            }
            let _e485 = local_26;
            share_1 = (_e476 * _e485);
            let _e488 = texel_2[0u];
            let _e489 = (_e488 < 0i);
            phi_2892_ = _e489;
            if !(_e489) {
                let _e492 = texel_2[0u];
                phi_2892_ = (_e492 > 63i);
            }
            let _e495 = phi_2892_;
            if _e495 {
                let _e497 = texel_2[0u];
                let _e500 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e497, 0i, 63i), (63i - _e500));
            }
            let _e504 = texel_2[1u];
            let _e505 = (_e504 < 0i);
            phi_2911_ = _e505;
            if !(_e505) {
                let _e508 = texel_2[1u];
                phi_2911_ = (_e508 > 63i);
            }
            let _e511 = phi_2911_;
            if _e511 {
                let _e513 = texel_2[0u];
                let _e516 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e513), clamp(_e516, 0i, 63i));
            }
            let _e519 = origin_1;
            let _e520 = texel_2;
            texel_2 = (_e519 + (clamp(_e520, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e524 = share_1;
            let _e525 = texel_2;
            let _e526 = textureLoad(localLightDataTexture, _e525, 0i);
            let _e528 = smokeNear_1;
            smokeNear_1 = (_e528 + (_e526 * _e524));
            let _e530 = share_1;
            let _e531 = texel_2;
            let _e533 = textureLoad(localLightDataTexture, (_e531 + vec2<i32>(1i, 0i)), 0i);
            let _e535 = smokeFar_1;
            smokeFar_1 = (_e535 + (_e533 * _e530));
            continue;
        } else {
            break;
        }
        continuing {
            let _e537 = n_12;
            n_12 = (_e537 + 1i);
        }
    }
    let _e539 = smokeNear_1;
    param_159 = _e539;
    let _e540 = smokeFar_1;
    param_160 = _e540;
    let _e541 = at_9;
    param_161 = _e541;
    let _e542 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_159), (&param_160), (&param_161));
    return _e542;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_27: f32;

    let _e332 = (*gap_3);
    if (_e332 <= 0f) {
        local_27 = 1f;
    } else {
        let _e334 = (*gap_3);
        let _e336 = lightDepth;
        local_27 = exp((-(_e334) / max(_e336, 0.000001f)));
    }
    let _e340 = local_27;
    return _e340;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e330 = lightDepth;
    return (_e330 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;
    var param_165: i32;

    let _e339 = unnamed_1.localLights[0i][0u];
    let _e342 = (*tile_1);
    at_10 = ((4i * i32(_e339)) + (4i * _e342));
    let _e345 = at_10;
    param_162 = _e345;
    let _e346 = lightTexel_u0028_i1_u003b((&param_162));
    let _e347 = at_10;
    param_163 = (_e347 + 1i);
    let _e349 = lightTexel_u0028_i1_u003b((&param_163));
    let _e350 = at_10;
    param_164 = (_e350 + 2i);
    let _e352 = lightTexel_u0028_i1_u003b((&param_164));
    let _e353 = at_10;
    param_165 = (_e353 + 3i);
    let _e355 = lightTexel_u0028_i1_u003b((&param_165));
    return mat4x4<f32>(vec4<f32>(_e346.x, _e346.y, _e346.z, _e346.w), vec4<f32>(_e349.x, _e349.y, _e349.z, _e349.w), vec4<f32>(_e352.x, _e352.y, _e352.z, _e352.w), vec4<f32>(_e355.x, _e355.y, _e355.z, _e355.w));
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

    let _e379 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e379));
    let _e383 = size_5[0u];
    tile_2 = vec2((_e383 / 6f));
    let _e386 = (*setting);
    slot = (i32(_e386) - 1i);
    let _e390 = size_5[1u];
    let _e392 = tile_2[1u];
    rows = i32(((_e390 / _e392) + 0.5f));
    let _e396 = (*distanceToLight);
    let _e399 = tile_2[0u];
    footprint = ((2f * _e396) / _e399);
    let _e401 = (*shadowSpread);
    let _e402 = footprint;
    footprint = (_e402 * _e401);
    let _e404 = surfaceNormal_1;
    param_166 = _e404;
    param_167 = vec3<f32>(0f, 1f, 0f);
    let _e405 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
    normal = _e405;
    let _e406 = normal;
    let _e407 = (*l_1);
    nl_1 = dot(_e406, _e407);
    let _e409 = nl_1;
    if (_e409 < 0f) {
        let _e411 = normal;
        normal = -(_e411);
    }
    let _e413 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e413 > 1f));
    let _e416 = world_1;
    let _e417 = shadowOffset;
    let _e419 = footprint;
    let _e420 = normal;
    let _e421 = nl_1;
    let _e422 = nl_1;
    let _e428 = towardLight;
    let _e429 = (*l_1);
    receiver = ((_e416 + _e417) + (((_e420 * sqrt(max(0f, (1f - (_e421 * _e422))))) + (_e429 * _e428)) * _e419));
    let _e434 = (*spot_2);
    if _e434 {
        local_28 = 0i;
    } else {
        let _e435 = receiver;
        let _e436 = (*position);
        param_168 = (_e435 - _e436);
        let _e438 = pointFace_u0028_vf3_u003b((&param_168));
        local_28 = _e438;
    }
    let _e439 = local_28;
    face_3 = _e439;
    let _e440 = slot;
    let _e441 = rows;
    let _e443 = face_3;
    let _e445 = slot;
    let _e446 = rows;
    cell_2 = vec2<i32>(((_e440 / _e441) + _e443), (_e445 - (i32(floor((f32(_e445) / f32(_e446)))) * _e446)));
    let _e456 = cell_2[1u];
    let _e459 = cell_2[0u];
    param_169 = ((6i * _e456) + _e459);
    let _e461 = localShadowMatrix_u0028_i1_u003b((&param_169));
    let _e462 = receiver;
    clip_3 = (_e461 * vec4<f32>(_e462.x, _e462.y, _e462.z, 1f));
    let _e469 = clip_3[3u];
    if (_e469 <= 0f) {
        return 1f;
    }
    let _e471 = clip_3;
    let _e474 = clip_3[3u];
    p_5 = (_e471.xyz / vec3(_e474));
    let _e478 = p_5[2u];
    let _e479 = (_e478 < 0f);
    phi_4425_ = _e479;
    if !(_e479) {
        let _e482 = p_5[2u];
        phi_4425_ = (_e482 > 1f);
    }
    let _e485 = phi_4425_;
    phi_4436_ = _e485;
    if !(_e485) {
        let _e487 = p_5;
        phi_4436_ = any((abs(_e487.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e493 = phi_4436_;
    if _e493 {
        return 1f;
    }
    let _e494 = p_5;
    uv_6 = ((_e494.xy * 0.5f) + vec2(0.5f));
    let _e500 = uv_6[1u];
    uv_6[1u] = (1f - _e500);
    let _e503 = uv_6;
    let _e504 = tile_2;
    texel_3 = ((_e503 * _e504) - vec2(0.5f));
    let _e508 = texel_3;
    first_2 = (floor(_e508) + vec2(0.5f));
    let _e512 = tile_2;
    let _e513 = cell_2;
    origin_2 = (_e512 * vec2<f32>(_e513));
    let _e516 = origin_2;
    let _e517 = first_2;
    let _e518 = tile_2;
    let _e523 = size_5;
    lo_4 = ((_e516 + clamp(_e517, vec2<f32>(0.5f, 0.5f), (_e518 - vec2(0.5f)))) / _e523);
    let _e525 = origin_2;
    let _e526 = first_2;
    let _e529 = tile_2;
    let _e534 = size_5;
    hi_4 = ((_e525 + clamp((_e526 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e529 - vec2(0.5f)))) / _e534);
    let _e536 = texel_3;
    f_5 = fract(_e536);
    let _e539 = p_5[2u];
    z = (_e539 - 0.0000005f);
    let _e541 = lo_4;
    let _e542 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e541, 0f);
    let _e545 = hi_4[0u];
    let _e547 = lo_4[1u];
    let _e549 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e545, _e547), 0f);
    let _e552 = lo_4[0u];
    let _e554 = hi_4[1u];
    let _e556 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e552, _e554), 0f);
    let _e558 = hi_4;
    let _e559 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e558, 0f);
    storedDepth = vec4<f32>(_e542.x, _e549.x, _e556.x, _e559.x);
    let _e562 = entersSurface_u0028_();
    lightEnters = _e562;
    let _e563 = lightEnters;
    if _e563 {
        let _e565 = cell_2[1u];
        let _e568 = cell_2[0u];
        param_170 = ((6i * _e565) + _e568);
        let _e570 = localShadowMatrix_u0028_i1_u003b((&param_170));
        m = _e570;
        let _e573 = m[0][2u];
        let _e576 = m[1][2u];
        let _e579 = m[2][2u];
        alongZ = vec3<f32>(_e573, _e576, _e579);
        let _e583 = m[0][3u];
        let _e586 = m[1][3u];
        let _e589 = m[2][3u];
        alongW = vec3<f32>(_e583, _e586, _e589);
        let _e591 = alongZ;
        let _e592 = alongW;
        let _e594 = alongW;
        let _e595 = alongW;
        slope = (dot(_e591, _e592) / dot(_e594, _e595));
        let _e600 = m[3][2u];
        let _e601 = slope;
        let _e604 = m[3][3u];
        start_2 = (_e600 - (_e601 * _e604));
        let _e608 = clip_3[3u];
        let _e609 = start_2;
        let _e610 = storedDepth;
        let _e611 = slope;
        gap_4 = (vec4(_e608) - (vec4(_e609) / min((_e610 - vec4(_e611)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e620 = gap_4[0u];
        param_171 = _e620;
        let _e621 = pastOccluder_u0028_f1_u003b((&param_171));
        a_4 = _e621;
        let _e623 = gap_4[1u];
        param_172 = _e623;
        let _e624 = pastOccluder_u0028_f1_u003b((&param_172));
        b_3 = _e624;
        let _e626 = gap_4[2u];
        param_173 = _e626;
        let _e627 = pastOccluder_u0028_f1_u003b((&param_173));
        c_8 = _e627;
        let _e629 = gap_4[3u];
        param_174 = _e629;
        let _e630 = pastOccluder_u0028_f1_u003b((&param_174));
        d_9 = _e630;
    } else {
        let _e631 = z;
        let _e633 = storedDepth[0u];
        a_4 = step(_e631, _e633);
        let _e635 = z;
        let _e637 = storedDepth[1u];
        b_3 = step(_e635, _e637);
        let _e639 = z;
        let _e641 = storedDepth[2u];
        c_8 = step(_e639, _e641);
        let _e643 = z;
        let _e645 = storedDepth[3u];
        d_9 = step(_e643, _e645);
    }
    let _e647 = a_4;
    let _e648 = b_3;
    let _e650 = f_5[0u];
    let _e652 = c_8;
    let _e653 = d_9;
    let _e655 = f_5[0u];
    let _e658 = f_5[1u];
    let _e660 = (*setting);
    return mix(mix(mix(_e647, _e648, _e650), mix(_e652, _e653, _e655), _e658), 1f, fract(_e660));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_7: ptr<function, f32>, highlight_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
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
    var local_29: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e354 = (*v_7);
    let _e355 = (*l_2);
    param_175 = (_e354 + _e355);
    let _e357 = (*n_13);
    param_176 = _e357;
    let _e358 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    h_4 = _e358;
    let _e359 = (*n_13);
    let _e360 = (*l_2);
    nl_2 = clamp(dot(_e359, _e360), 0f, 1f);
    let _e363 = (*n_13);
    let _e364 = (*v_7);
    nv_2 = clamp(dot(_e363, _e364), 0f, 1f);
    let _e367 = (*n_13);
    let _e368 = h_4;
    nh_1 = clamp(dot(_e367, _e368), 0f, 1f);
    let _e371 = (*v_7);
    let _e372 = h_4;
    vh_1 = clamp(dot(_e371, _e372), 0f, 1f);
    let _e375 = (*roughness_7);
    let _e376 = (*roughness_7);
    alpha = (_e375 * _e376);
    let _e378 = alpha;
    let _e379 = alpha;
    a2_1 = (_e378 * _e379);
    let _e381 = nh_1;
    let _e382 = nh_1;
    let _e385 = a2_1;
    let _e386 = nh_1;
    let _e388 = nh_1;
    f_6 = ((1f - (_e381 * _e382)) + ((_e385 * _e386) * _e388));
    let _e391 = a2_1;
    let _e392 = f_6;
    let _e394 = f_6;
    distribution = (_e391 / ((3.1415927f * _e392) * _e394));
    let _e397 = nl_2;
    let _e398 = nv_2;
    let _e399 = nv_2;
    let _e401 = a2_1;
    let _e404 = a2_1;
    let _e408 = nv_2;
    let _e409 = nl_2;
    let _e410 = nl_2;
    let _e412 = a2_1;
    let _e415 = a2_1;
    smith_1 = ((_e397 * sqrt((((_e398 * _e399) * (1f - _e401)) + _e404))) + (_e408 * sqrt((((_e409 * _e410) * (1f - _e412)) + _e415))));
    let _e420 = smith_1;
    if (_e420 > 0f) {
        let _e422 = (*highlight_1);
        let _e423 = distribution;
        let _e425 = smith_1;
        local_29 = ((_e422 * _e423) * (0.5f / _e425));
    } else {
        local_29 = 0f;
    }
    let _e428 = local_29;
    specular = _e428;
    let _e429 = vh_1;
    schlick_1 = pow((1f - _e429), 5f);
    let _e432 = (*base_4);
    let _e435 = specular;
    let _e437 = schlick_1;
    dielectric = mix((_e432 / vec3(3.1415927f)), vec3(_e435), vec3((1f * (0.04f + (0.96f * _e437)))));
    let _e443 = (*base_4);
    let _e444 = schlick_1;
    let _e447 = specular;
    metal = (mix(_e443, vec3<f32>(1f, 1f, 1f), vec3(_e444)) * _e447);
    let _e449 = nl_2;
    let _e451 = dielectric;
    let _e452 = metal;
    let _e453 = (*metallic_3);
    return (mix(_e451, _e452, vec3(_e453)) * (3.1415927f * _e449));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e334 = (*scatter)[0u];
    let _e336 = (*scatter)[1u];
    let _e338 = (*scatter)[2u];
    mostScatter = max(_e334, max(_e336, _e338));
    let _e341 = (*shadow_1);
    let _e344 = mostScatter;
    let _e345 = (*scatter);
    return pow(vec3(max(_e341, 0.00001f)), clamp((vec3(_e344) / max(_e345, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_8: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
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

    let _e352 = (*v_8);
    let _e353 = (*l_3);
    param_177 = (_e352 + _e353);
    let _e355 = (*n_14);
    param_178 = _e355;
    let _e356 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    h_5 = _e356;
    let _e357 = (*n_14);
    let _e358 = (*l_3);
    let _e361 = (*smoothNormal);
    let _e362 = (*l_3);
    let _e365 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e357, _e358)), vec3(dot(_e361, _e362)), min((_e365 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e369 = facing_1;
    let _e370 = (*scatter_1);
    let _e372 = (*scatter_1);
    wrapLight = clamp(((_e369 + _e370) / (vec3(1f) + _e372)), vec3(0f), vec3(1f));
    let _e379 = wrapLight;
    let _e381 = (*scatter_1);
    let _e385 = (*scatter_1);
    let _e389 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e379, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e381)) * (vec3(2f) + _e385)) / (vec3(2f) + (_e389 * 2f)));
    let _e394 = (*v_8);
    let _e395 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e394, _e395), 0f, 1f)), 5f))));
    let _e403 = (*base_5);
    let _e404 = fresnel;
    let _e407 = wrapDiffuse;
    param_179 = vec3<f32>(0f, 0f, 0f);
    param_180 = 0f;
    let _e409 = (*roughness_8);
    param_181 = _e409;
    let _e410 = (*highlight_2);
    param_182 = _e410;
    let _e411 = (*n_14);
    param_183 = _e411;
    let _e412 = (*v_8);
    param_184 = _e412;
    let _e413 = (*l_3);
    param_185 = _e413;
    let _e414 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185));
    return (((_e403 * (1f - _e404)) * _e407) + _e414);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e332 = (*width_1);
    let _e334 = (*offset);
    let _e336 = (*offset);
    let _e338 = (*width_1);
    let _e339 = (*width_1);
    return ((0.3989423f / _e332) * exp((((-0.5f * _e334) * _e336) / (_e338 * _e339))));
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

    let _e366 = (*highlight_3);
    (*highlight_3) = (_e366 * 1f);
    let _e368 = (*t_2);
    let _e369 = (*l_4);
    sinL = clamp(dot(_e368, _e369), -1f, 1f);
    let _e372 = (*t_2);
    let _e373 = (*v_9);
    sinV = clamp(dot(_e372, _e373), -1f, 1f);
    let _e376 = sinV;
    let _e378 = sinL;
    cosD = cos((0.5f * abs((asin(_e376) - asin(_e378)))));
    let _e384 = (*l_4);
    let _e385 = sinL;
    let _e386 = (*t_2);
    lAcross = (_e384 - (_e386 * _e385));
    let _e389 = (*v_9);
    let _e390 = sinV;
    let _e391 = (*t_2);
    vAcross = (_e389 - (_e391 * _e390));
    let _e394 = lAcross;
    let _e395 = vAcross;
    let _e397 = lAcross;
    let _e398 = lAcross;
    let _e400 = vAcross;
    let _e401 = vAcross;
    cosPhi = (dot(_e394, _e395) * inverseSqrt(((dot(_e397, _e398) * dot(_e400, _e401)) + 0.000001f)));
    let _e407 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e407)), 0f, 1f));
    let _e412 = (*roughness_9);
    let _e413 = (*roughness_9);
    width_2 = max((_e412 * _e413), 0.03f);
    let _e418 = unnamed.drawFiber[1u];
    scaleLean = _e418;
    let _e419 = sinL;
    let _e420 = sinV;
    sinSum = (_e419 + _e420);
    let _e422 = (*v_9);
    let _e423 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e422, _e423))), 0f, 1f))), 5f);
    let _e431 = (*base_6);
    hairPigment = clamp(_e431, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e433 = (*highlight_3);
    let _e434 = sinSum;
    let _e435 = scaleLean;
    let _e438 = width_2;
    param_186 = _e438;
    param_187 = (_e434 + (2f * _e435));
    let _e439 = strandLobe_u0028_f1_u003b_f1_u003b((&param_186), (&param_187));
    let _e442 = cosHalf;
    let _e444 = grazeWeight;
    light_8 = vec3(((((_e433 * _e439) * 0.25f) * _e442) * (0.0465f + (0.9535f * _e444))));
    let _e449 = cosD;
    let _e451 = cosD;
    bentIndex = ((1.19f / _e449) + (0.36f * _e451));
    let _e454 = cosPhi;
    let _e457 = bentIndex;
    let _e460 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e454)) / _e457)) * _e460);
    let _e462 = cosD;
    let _e463 = h_6;
    let _e464 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e462 * sqrt(clamp((1f - (_e463 * _e464)), 0f, 1f)))), 5f))));
    let _e475 = hairPigment;
    let _e476 = h_6;
    let _e477 = h_6;
    let _e479 = bentIndex;
    let _e480 = bentIndex;
    let _e487 = cosD;
    passOnce = pow(_e475, vec3(((0.5f * sqrt(clamp((1f - ((_e476 * _e477) / (_e479 * _e480))), 0f, 1f))) / _e487)));
    let _e493 = unnamed.drawFiber[0u];
    let _e494 = width_2;
    let _e496 = sinSum;
    let _e497 = scaleLean;
    param_188 = (0.5f * _e494);
    param_189 = (_e496 - _e497);
    let _e499 = strandLobe_u0028_f1_u003b_f1_u003b((&param_188), (&param_189));
    let _e501 = cosPhi;
    let _e506 = passIn;
    let _e508 = passIn;
    let _e510 = passOnce;
    let _e512 = light_8;
    light_8 = (_e512 + (_e510 * ((((_e493 * _e499) * exp(((-3.65f * _e501) - 3.98f))) * _e506) * _e508)));
    let _e514 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e514)), 5f))));
    let _e521 = (*highlight_3);
    let _e522 = width_2;
    let _e524 = sinSum;
    let _e525 = scaleLean;
    param_190 = (2f * _e522);
    param_191 = (_e524 - (4f * _e525));
    let _e528 = strandLobe_u0028_f1_u003b_f1_u003b((&param_190), (&param_191));
    let _e530 = cosPhi;
    let _e535 = edge_3;
    let _e537 = edge_3;
    let _e539 = edge_3;
    let _e542 = hairPigment;
    let _e543 = cosD;
    let _e548 = light_8;
    light_8 = (_e548 + (pow(_e542, vec3((0.8f / _e543))) * (((((_e521 * _e528) * exp(((17f * _e530) - 16.78f))) * _e535) * _e537) * (1f - _e539))));
    let _e550 = vAcross;
    param_192 = _e550;
    let _e551 = (*v_9);
    param_193 = _e551;
    let _e552 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_192), (&param_193));
    facing_2 = _e552;
    let _e553 = facing_2;
    let _e554 = (*l_4);
    wrapLight_1 = clamp(((dot(_e553, _e554) + 1f) * 0.25f), 0f, 1f);
    let _e559 = hairPigment;
    pigmentLuma = max(dot(_e559, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e562 = hairPigment;
    let _e564 = wrapLight_1;
    let _e568 = hairPigment;
    let _e569 = pigmentLuma;
    let _e572 = (*shadow_2);
    let _e577 = light_8;
    light_8 = (_e577 + (((sqrt(_e562) * _e564) / vec3(3.1415927f)) * pow((_e568 / vec3(_e569)), vec3((1f - _e572)))));
    let _e579 = light_8;
    return (max(_e579, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e363 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e363;
    let _e366 = unnamed.drawThin[3u];
    let _e367 = reach_4;
    if (_e366 >= _e367) {
        return 1f;
    }
    let _e369 = reach_4;
    let _e371 = (NO_CONTACT_SHADOWS || (_e369 <= 0f));
    phi_1838_ = _e371;
    if !(_e371) {
        let _e375 = unnamed.drawLayers[1u];
        phi_1838_ = (_e375 > 0.5f);
    }
    let _e378 = phi_1838_;
    phi_1846_ = _e378;
    if !(_e378) {
        let _e380 = (*n_15);
        let _e381 = (*l_5);
        phi_1846_ = (dot(_e380, _e381) <= 0f);
    }
    let _e385 = phi_1846_;
    if _e385 {
        return 1f;
    }
    let _e386 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e386));
    let _e390 = unnamed_1.cameraViewProjection;
    let _e391 = (*p_6);
    origin_3 = (_e390 * vec4<f32>(_e391.x, _e391.y, _e391.z, 1f));
    let _e398 = unnamed_1.cameraViewProjection;
    let _e399 = (*l_5);
    let _e400 = reach_4;
    let _e401 = (_e399 * _e400);
    delta = (_e398 * vec4<f32>(_e401.x, _e401.y, _e401.z, 0f));
    let _e407 = origin_3;
    let _e408 = delta;
    end = (_e407 + _e408);
    let _e411 = origin_3[3u];
    let _e412 = (_e411 <= 0f);
    phi_1892_ = _e412;
    if !(_e412) {
        let _e415 = end[3u];
        phi_1892_ = (_e415 <= 0f);
    }
    let _e418 = phi_1892_;
    if _e418 {
        return 1f;
    }
    let _e419 = origin_3;
    let _e422 = origin_3[3u];
    screen = (_e419.xy / vec2(_e422));
    let _e425 = end;
    let _e428 = end[3u];
    let _e431 = screen;
    let _e433 = size_6;
    pixels = length((((_e425.xy / vec2(_e428)) - _e431) * (_e433 * 0.5f)));
    let _e437 = pixels;
    if (_e437 <= 1f) {
        return 1f;
    }
    let _e439 = pixels;
    weight_1 = smoothstep(1f, 4f, _e439);
    let _e441 = (*dpdx_);
    let _e442 = (*dpdy_);
    plane = cross(_e441, _e442);
    let _e444 = plane;
    let _e445 = plane;
    area_3 = dot(_e444, _e445);
    let _e447 = area_3;
    if (_e447 > 0.00000000000000000001f) {
        let _e449 = plane;
        let _e450 = area_3;
        local_30 = (_e449 * inverseSqrt(_e450));
    } else {
        let _e453 = (*n_15);
        local_30 = _e453;
    }
    let _e454 = local_30;
    plane = _e454;
    let _e455 = plane;
    let _e456 = (*l_5);
    if (dot(_e455, _e456) < 0f) {
        let _e459 = plane;
        plane = -(_e459);
    }
    let _e461 = reach_4;
    let _e463 = (*dpdx_);
    let _e465 = (*dpdy_);
    clearance = max((0.01f * _e461), (0.1f * min(length(_e463), length(_e465))));
    let _e470 = origin_3;
    let _e472 = unnamed_1.cameraViewProjection;
    let _e473 = plane;
    let _e474 = reach_4;
    let _e476 = (_e473 * (0.02f * _e474));
    start_3 = (_e470 + (_e472 * vec4<f32>(_e476.x, _e476.y, _e476.z, 0f)));
    k_5 = 1i;
    loop {
        let _e483 = k_5;
        if (_e483 <= 8i) {
            let _e485 = k_5;
            t_3 = (f32(_e485) / 8f);
            let _e488 = t_3;
            let _e489 = reach_4;
            let _e493 = unnamed.drawThin[3u];
            if ((_e488 * _e489) <= _e493) {
                continue;
            }
            let _e495 = start_3;
            let _e496 = delta;
            let _e497 = t_3;
            clip_4 = (_e495 + (_e496 * _e497));
            let _e501 = clip_4[3u];
            if (_e501 <= 0f) {
                break;
            }
            let _e503 = clip_4;
            let _e506 = clip_4[3u];
            ndc_5 = (_e503.xyz / vec3(_e506));
            let _e509 = ndc_5;
            let _e513 = any((abs(_e509.xy) > vec2<f32>(1f, 1f)));
            phi_2033_ = _e513;
            if !(_e513) {
                let _e516 = ndc_5[2u];
                phi_2033_ = (_e516 < 0f);
            }
            let _e519 = phi_2033_;
            phi_2040_ = _e519;
            if !(_e519) {
                let _e522 = ndc_5[2u];
                phi_2040_ = (_e522 > 1f);
            }
            let _e525 = phi_2040_;
            if _e525 {
                break;
            }
            let _e526 = ndc_5;
            let _e531 = size_6;
            let _e533 = size_6;
            let _e540 = size_6;
            uv_7 = ((floor(clamp((((_e526.xy * 0.5f) + vec2(0.5f)) * _e531), vec2<f32>(0f, 0f), (_e533 - vec2(1f)))) + vec2(0.5f)) / _e540);
            let _e542 = uv_7;
            center_1 = ((_e542 * 2f) - vec2(1f));
            let _e547 = uv_7[1u];
            uv_7[1u] = (1f - _e547);
            let _e550 = uv_7;
            let _e551 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e550, 0f);
            d_10 = _e551.x;
            let _e553 = d_10;
            let _e555 = ndc_5[2u];
            if (_e553 <= _e555) {
                continue;
            }
            let _e559 = unnamed.drawLayers[3u];
            let _e560 = (_e559 > 0.5f);
            phi_2093_ = _e560;
            if _e560 {
                let _e561 = d_10;
                phi_2093_ = ((bitcast<u32>(_e561) & 1u) != 0u);
            }
            let _e566 = phi_2093_;
            if _e566 {
                continue;
            }
            let _e567 = uv_7;
            let _e568 = size_6;
            let _e570 = gl_FragCoord_1;
            offset_1 = ((_e567 * _e568) - _e570.xy);
            let _e574 = gl_FragCoord_1[2u];
            let _e575 = (*depthSlope);
            let _e576 = offset_1;
            expected = (_e574 + dot(_e575, _e576));
            let _e579 = d_10;
            let _e580 = expected;
            let _e584 = gl_FragCoord_1[2u];
            let _e588 = offset_1[0u];
            let _e592 = offset_1[1u];
            if (abs((_e579 - _e580)) <= ((0.0000001f + (0.000002f * _e584)) * ((1f + abs(_e588)) + abs(_e592)))) {
                continue;
            }
            let _e598 = unnamed_1.cameraInverse;
            let _e599 = center_1;
            let _e600 = d_10;
            hit_3 = (_e598 * vec4<f32>(_e599.x, _e599.y, _e600, 1f));
            let _e606 = hit_3[3u];
            let _e607 = hit_3;
            let _e610 = (_e607.xyz / vec3(_e606));
            hit_3[0u] = _e610.x;
            hit_3[1u] = _e610.y;
            hit_3[2u] = _e610.z;
            let _e617 = hit_3;
            let _e619 = (*p_6);
            let _e621 = plane;
            let _e623 = clearance;
            if (dot((_e617.xyz - _e619), _e621) <= _e623) {
                continue;
            }
            let _e625 = (*p_6);
            let _e626 = plane;
            let _e628 = (*l_5);
            let _e629 = t_3;
            let _e632 = reach_4;
            q_3 = (_e625 + (((_e626 * 0.02f) + (_e628 * _e629)) * _e632));
            let _e636 = unnamed.camera;
            let _e638 = q_3;
            let _e641 = unnamed.camera;
            let _e643 = hit_3;
            gap_5 = (distance(_e636.xyz, _e638) - distance(_e641.xyz, _e643.xyz));
            let _e647 = gap_5;
            let _e648 = reach_4;
            let _e651 = gap_5;
            let _e652 = reach_4;
            if ((_e647 > (0.01f * _e648)) && (_e651 < _e652)) {
                let _e655 = k_5;
                let _e659 = weight_1;
                return mix(1f, (f32((_e655 - 1i)) / 8f), _e659);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e661 = k_5;
            k_5 = (_e661 + 1i);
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

    let _e427 = (*i_8);
    let _e430 = unnamed_1.cascadeTexels[_e427];
    texel_4 = _e430;
    let _e433 = unnamed_1.cascadeView[3u];
    count_4 = _e433;
    let _e434 = textureDimensions(shadowMapTexture, 0i);
    size_7 = f32(vec2<i32>(_e434).y);
    let _e440 = unnamed_1.cascadeSettings[1u];
    let _e441 = texel_4;
    let _e442 = size_7;
    let _e445 = size_7;
    radius = max((_e440 / (_e441 * _e442)), (1.5f / _e445));
    let _e448 = (*i_8);
    let _e451 = unnamed_1.cascadeMatrices[_e448];
    m_1 = _e451;
    let _e452 = m_1;
    let _e453 = (*p_7);
    let _e454 = (*n_16);
    let _e455 = texel_4;
    let _e458 = (_e453 + (_e454 * (1.4f * _e455)));
    c_9 = (_e452 * vec4<f32>(_e458.x, _e458.y, _e458.z, 1f));
    let _e464 = m_1;
    let _e465 = (*dpdx_1);
    ex = (_e464 * vec4<f32>(_e465.x, _e465.y, _e465.z, 0f)).xyz;
    let _e472 = m_1;
    let _e473 = (*dpdy_1);
    ey = (_e472 * vec4<f32>(_e473.x, _e473.y, _e473.z, 0f)).xyz;
    let _e480 = ex;
    ux = (_e480.xy * 0.5f);
    let _e483 = ey;
    uy = (_e483.xy * 0.5f);
    let _e486 = c_9;
    uv_8 = ((_e486.xy * 0.5f) + vec2(0.5f));
    let _e492 = uv_8[1u];
    uv_8[1u] = (1f - _e492);
    let _e496 = ux[1u];
    ux[1u] = -(_e496);
    let _e500 = uy[1u];
    uy[1u] = -(_e500);
    let _e504 = ux[0u];
    let _e506 = uy[1u];
    let _e509 = ux[1u];
    let _e511 = uy[0u];
    det = ((_e504 * _e506) - (_e509 * _e511));
    let _e514 = det;
    if (abs(_e514) > 0.00000000000001f) {
        let _e518 = ex[2u];
        let _e520 = uy[1u];
        let _e523 = ey[2u];
        let _e525 = ux[1u];
        let _e529 = ey[2u];
        let _e531 = ux[0u];
        let _e534 = ex[2u];
        let _e536 = uy[0u];
        let _e540 = det;
        local_31 = (vec2<f32>(((_e518 * _e520) - (_e523 * _e525)), ((_e529 * _e531) - (_e534 * _e536))) / vec2(_e540));
    } else {
        local_31 = vec2<f32>(0f, 0f);
    }
    let _e543 = local_31;
    slope_1 = _e543;
    let _e544 = radius;
    let _e546 = texel_4;
    let _e548 = size_7;
    let _e550 = (*i_8);
    let _e553 = unnamed_1.cascadeDepths[_e550];
    limit_2 = ((((4f * _e544) * _e546) * _e548) / _e553);
    let _e556 = c_9[2u];
    let _e557 = texel_4;
    let _e559 = (*i_8);
    let _e562 = unnamed_1.cascadeDepths[_e559];
    let _e565 = slope_1;
    let _e567 = size_7;
    let _e569 = limit_2;
    z_1 = ((_e556 - ((0.6f * _e557) / _e562)) - min((length(_e565) / _e567), _e569));
    let _e572 = size_7;
    lo_5 = vec2((0.5f / _e572));
    let _e575 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e575);
    v_10 = 0f;
    let _e577 = entersSurface_u0028_();
    lightEnters_1 = _e577;
    let _e578 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e578);
    let _e580 = uv_8;
    let _e581 = offset_2;
    let _e583 = lo_5;
    let _e584 = hi_5;
    q_4 = clamp((_e580 + _e581), _e583, _e584);
    let _e586 = z_1;
    let _e587 = slope_1;
    let _e588 = offset_2;
    let _e590 = limit_2;
    let _e592 = limit_2;
    plane_1 = (_e586 + clamp(dot(_e587, _e588), -(_e590), _e592));
    let _e595 = (*i_8);
    let _e598 = q_4[0u];
    let _e600 = count_4;
    let _e603 = q_4[1u];
    let _e605 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e595) + _e598) / _e600), _e603), 0f);
    d_11 = _e605.x;
    let _e607 = lightEnters_1;
    if _e607 {
        let _e608 = plane_1;
        let _e609 = d_11;
        let _e611 = (*i_8);
        let _e614 = unnamed_1.cascadeDepths[_e611];
        param_194 = ((_e608 - _e609) * _e614);
        let _e616 = pastOccluder_u0028_f1_u003b((&param_194));
        local_32 = _e616;
    } else {
        let _e617 = plane_1;
        let _e618 = d_11;
        local_32 = step(_e617, _e618);
    }
    let _e620 = local_32;
    let _e621 = v_10;
    v_10 = (_e621 + _e620);
    let _e623 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e623);
    let _e625 = uv_8;
    let _e626 = offset_3;
    let _e628 = lo_5;
    let _e629 = hi_5;
    q_5 = clamp((_e625 + _e626), _e628, _e629);
    let _e631 = z_1;
    let _e632 = slope_1;
    let _e633 = offset_3;
    let _e635 = limit_2;
    let _e637 = limit_2;
    plane_2 = (_e631 + clamp(dot(_e632, _e633), -(_e635), _e637));
    let _e640 = (*i_8);
    let _e643 = q_5[0u];
    let _e645 = count_4;
    let _e648 = q_5[1u];
    let _e650 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e640) + _e643) / _e645), _e648), 0f);
    d_12 = _e650.x;
    let _e652 = lightEnters_1;
    if _e652 {
        let _e653 = plane_2;
        let _e654 = d_12;
        let _e656 = (*i_8);
        let _e659 = unnamed_1.cascadeDepths[_e656];
        param_195 = ((_e653 - _e654) * _e659);
        let _e661 = pastOccluder_u0028_f1_u003b((&param_195));
        local_33 = _e661;
    } else {
        let _e662 = plane_2;
        let _e663 = d_12;
        local_33 = step(_e662, _e663);
    }
    let _e665 = local_33;
    let _e666 = v_10;
    v_10 = (_e666 + _e665);
    let _e668 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e668);
    let _e670 = uv_8;
    let _e671 = offset_4;
    let _e673 = lo_5;
    let _e674 = hi_5;
    q_6 = clamp((_e670 + _e671), _e673, _e674);
    let _e676 = z_1;
    let _e677 = slope_1;
    let _e678 = offset_4;
    let _e680 = limit_2;
    let _e682 = limit_2;
    plane_3 = (_e676 + clamp(dot(_e677, _e678), -(_e680), _e682));
    let _e685 = (*i_8);
    let _e688 = q_6[0u];
    let _e690 = count_4;
    let _e693 = q_6[1u];
    let _e695 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e685) + _e688) / _e690), _e693), 0f);
    d_13 = _e695.x;
    let _e697 = lightEnters_1;
    if _e697 {
        let _e698 = plane_3;
        let _e699 = d_13;
        let _e701 = (*i_8);
        let _e704 = unnamed_1.cascadeDepths[_e701];
        param_196 = ((_e698 - _e699) * _e704);
        let _e706 = pastOccluder_u0028_f1_u003b((&param_196));
        local_34 = _e706;
    } else {
        let _e707 = plane_3;
        let _e708 = d_13;
        local_34 = step(_e707, _e708);
    }
    let _e710 = local_34;
    let _e711 = v_10;
    v_10 = (_e711 + _e710);
    let _e713 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e713);
    let _e715 = uv_8;
    let _e716 = offset_5;
    let _e718 = lo_5;
    let _e719 = hi_5;
    q_7 = clamp((_e715 + _e716), _e718, _e719);
    let _e721 = z_1;
    let _e722 = slope_1;
    let _e723 = offset_5;
    let _e725 = limit_2;
    let _e727 = limit_2;
    plane_4 = (_e721 + clamp(dot(_e722, _e723), -(_e725), _e727));
    let _e730 = (*i_8);
    let _e733 = q_7[0u];
    let _e735 = count_4;
    let _e738 = q_7[1u];
    let _e740 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e730) + _e733) / _e735), _e738), 0f);
    d_14 = _e740.x;
    let _e742 = lightEnters_1;
    if _e742 {
        let _e743 = plane_4;
        let _e744 = d_14;
        let _e746 = (*i_8);
        let _e749 = unnamed_1.cascadeDepths[_e746];
        param_197 = ((_e743 - _e744) * _e749);
        let _e751 = pastOccluder_u0028_f1_u003b((&param_197));
        local_35 = _e751;
    } else {
        let _e752 = plane_4;
        let _e753 = d_14;
        local_35 = step(_e752, _e753);
    }
    let _e755 = local_35;
    let _e756 = v_10;
    v_10 = (_e756 + _e755);
    let _e758 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e758);
    let _e760 = uv_8;
    let _e761 = offset_6;
    let _e763 = lo_5;
    let _e764 = hi_5;
    q_8 = clamp((_e760 + _e761), _e763, _e764);
    let _e766 = z_1;
    let _e767 = slope_1;
    let _e768 = offset_6;
    let _e770 = limit_2;
    let _e772 = limit_2;
    plane_5 = (_e766 + clamp(dot(_e767, _e768), -(_e770), _e772));
    let _e775 = (*i_8);
    let _e778 = q_8[0u];
    let _e780 = count_4;
    let _e783 = q_8[1u];
    let _e785 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e775) + _e778) / _e780), _e783), 0f);
    d_15 = _e785.x;
    let _e787 = lightEnters_1;
    if _e787 {
        let _e788 = plane_5;
        let _e789 = d_15;
        let _e791 = (*i_8);
        let _e794 = unnamed_1.cascadeDepths[_e791];
        param_198 = ((_e788 - _e789) * _e794);
        let _e796 = pastOccluder_u0028_f1_u003b((&param_198));
        local_36 = _e796;
    } else {
        let _e797 = plane_5;
        let _e798 = d_15;
        local_36 = step(_e797, _e798);
    }
    let _e800 = local_36;
    let _e801 = v_10;
    v_10 = (_e801 + _e800);
    let _e803 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e803);
    let _e805 = uv_8;
    let _e806 = offset_7;
    let _e808 = lo_5;
    let _e809 = hi_5;
    q_9 = clamp((_e805 + _e806), _e808, _e809);
    let _e811 = z_1;
    let _e812 = slope_1;
    let _e813 = offset_7;
    let _e815 = limit_2;
    let _e817 = limit_2;
    plane_6 = (_e811 + clamp(dot(_e812, _e813), -(_e815), _e817));
    let _e820 = (*i_8);
    let _e823 = q_9[0u];
    let _e825 = count_4;
    let _e828 = q_9[1u];
    let _e830 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e820) + _e823) / _e825), _e828), 0f);
    d_16 = _e830.x;
    let _e832 = lightEnters_1;
    if _e832 {
        let _e833 = plane_6;
        let _e834 = d_16;
        let _e836 = (*i_8);
        let _e839 = unnamed_1.cascadeDepths[_e836];
        param_199 = ((_e833 - _e834) * _e839);
        let _e841 = pastOccluder_u0028_f1_u003b((&param_199));
        local_37 = _e841;
    } else {
        let _e842 = plane_6;
        let _e843 = d_16;
        local_37 = step(_e842, _e843);
    }
    let _e845 = local_37;
    let _e846 = v_10;
    v_10 = (_e846 + _e845);
    let _e848 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e848);
    let _e850 = uv_8;
    let _e851 = offset_8;
    let _e853 = lo_5;
    let _e854 = hi_5;
    q_10 = clamp((_e850 + _e851), _e853, _e854);
    let _e856 = z_1;
    let _e857 = slope_1;
    let _e858 = offset_8;
    let _e860 = limit_2;
    let _e862 = limit_2;
    plane_7 = (_e856 + clamp(dot(_e857, _e858), -(_e860), _e862));
    let _e865 = (*i_8);
    let _e868 = q_10[0u];
    let _e870 = count_4;
    let _e873 = q_10[1u];
    let _e875 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e865) + _e868) / _e870), _e873), 0f);
    d_17 = _e875.x;
    let _e877 = lightEnters_1;
    if _e877 {
        let _e878 = plane_7;
        let _e879 = d_17;
        let _e881 = (*i_8);
        let _e884 = unnamed_1.cascadeDepths[_e881];
        param_200 = ((_e878 - _e879) * _e884);
        let _e886 = pastOccluder_u0028_f1_u003b((&param_200));
        local_38 = _e886;
    } else {
        let _e887 = plane_7;
        let _e888 = d_17;
        local_38 = step(_e887, _e888);
    }
    let _e890 = local_38;
    let _e891 = v_10;
    v_10 = (_e891 + _e890);
    let _e893 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e893);
    let _e895 = uv_8;
    let _e896 = offset_9;
    let _e898 = lo_5;
    let _e899 = hi_5;
    q_11 = clamp((_e895 + _e896), _e898, _e899);
    let _e901 = z_1;
    let _e902 = slope_1;
    let _e903 = offset_9;
    let _e905 = limit_2;
    let _e907 = limit_2;
    plane_8 = (_e901 + clamp(dot(_e902, _e903), -(_e905), _e907));
    let _e910 = (*i_8);
    let _e913 = q_11[0u];
    let _e915 = count_4;
    let _e918 = q_11[1u];
    let _e920 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e910) + _e913) / _e915), _e918), 0f);
    d_18 = _e920.x;
    let _e922 = lightEnters_1;
    if _e922 {
        let _e923 = plane_8;
        let _e924 = d_18;
        let _e926 = (*i_8);
        let _e929 = unnamed_1.cascadeDepths[_e926];
        param_201 = ((_e923 - _e924) * _e929);
        let _e931 = pastOccluder_u0028_f1_u003b((&param_201));
        local_39 = _e931;
    } else {
        let _e932 = plane_8;
        let _e933 = d_18;
        local_39 = step(_e932, _e933);
    }
    let _e935 = local_39;
    let _e936 = v_10;
    v_10 = (_e936 + _e935);
    let _e938 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e938);
    let _e940 = uv_8;
    let _e941 = offset_10;
    let _e943 = lo_5;
    let _e944 = hi_5;
    q_12 = clamp((_e940 + _e941), _e943, _e944);
    let _e946 = z_1;
    let _e947 = slope_1;
    let _e948 = offset_10;
    let _e950 = limit_2;
    let _e952 = limit_2;
    plane_9 = (_e946 + clamp(dot(_e947, _e948), -(_e950), _e952));
    let _e955 = (*i_8);
    let _e958 = q_12[0u];
    let _e960 = count_4;
    let _e963 = q_12[1u];
    let _e965 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e955) + _e958) / _e960), _e963), 0f);
    d_19 = _e965.x;
    let _e967 = lightEnters_1;
    if _e967 {
        let _e968 = plane_9;
        let _e969 = d_19;
        let _e971 = (*i_8);
        let _e974 = unnamed_1.cascadeDepths[_e971];
        param_202 = ((_e968 - _e969) * _e974);
        let _e976 = pastOccluder_u0028_f1_u003b((&param_202));
        local_40 = _e976;
    } else {
        let _e977 = plane_9;
        let _e978 = d_19;
        local_40 = step(_e977, _e978);
    }
    let _e980 = local_40;
    let _e981 = v_10;
    v_10 = (_e981 + _e980);
    let _e983 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e983);
    let _e985 = uv_8;
    let _e986 = offset_11;
    let _e988 = lo_5;
    let _e989 = hi_5;
    q_13 = clamp((_e985 + _e986), _e988, _e989);
    let _e991 = z_1;
    let _e992 = slope_1;
    let _e993 = offset_11;
    let _e995 = limit_2;
    let _e997 = limit_2;
    plane_10 = (_e991 + clamp(dot(_e992, _e993), -(_e995), _e997));
    let _e1000 = (*i_8);
    let _e1003 = q_13[0u];
    let _e1005 = count_4;
    let _e1008 = q_13[1u];
    let _e1010 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1000) + _e1003) / _e1005), _e1008), 0f);
    d_20 = _e1010.x;
    let _e1012 = lightEnters_1;
    if _e1012 {
        let _e1013 = plane_10;
        let _e1014 = d_20;
        let _e1016 = (*i_8);
        let _e1019 = unnamed_1.cascadeDepths[_e1016];
        param_203 = ((_e1013 - _e1014) * _e1019);
        let _e1021 = pastOccluder_u0028_f1_u003b((&param_203));
        local_41 = _e1021;
    } else {
        let _e1022 = plane_10;
        let _e1023 = d_20;
        local_41 = step(_e1022, _e1023);
    }
    let _e1025 = local_41;
    let _e1026 = v_10;
    v_10 = (_e1026 + _e1025);
    let _e1028 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1028);
    let _e1030 = uv_8;
    let _e1031 = offset_12;
    let _e1033 = lo_5;
    let _e1034 = hi_5;
    q_14 = clamp((_e1030 + _e1031), _e1033, _e1034);
    let _e1036 = z_1;
    let _e1037 = slope_1;
    let _e1038 = offset_12;
    let _e1040 = limit_2;
    let _e1042 = limit_2;
    plane_11 = (_e1036 + clamp(dot(_e1037, _e1038), -(_e1040), _e1042));
    let _e1045 = (*i_8);
    let _e1048 = q_14[0u];
    let _e1050 = count_4;
    let _e1053 = q_14[1u];
    let _e1055 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1045) + _e1048) / _e1050), _e1053), 0f);
    d_21 = _e1055.x;
    let _e1057 = lightEnters_1;
    if _e1057 {
        let _e1058 = plane_11;
        let _e1059 = d_21;
        let _e1061 = (*i_8);
        let _e1064 = unnamed_1.cascadeDepths[_e1061];
        param_204 = ((_e1058 - _e1059) * _e1064);
        let _e1066 = pastOccluder_u0028_f1_u003b((&param_204));
        local_42 = _e1066;
    } else {
        let _e1067 = plane_11;
        let _e1068 = d_21;
        local_42 = step(_e1067, _e1068);
    }
    let _e1070 = local_42;
    let _e1071 = v_10;
    v_10 = (_e1071 + _e1070);
    let _e1073 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1073);
    let _e1075 = uv_8;
    let _e1076 = offset_13;
    let _e1078 = lo_5;
    let _e1079 = hi_5;
    q_15 = clamp((_e1075 + _e1076), _e1078, _e1079);
    let _e1081 = z_1;
    let _e1082 = slope_1;
    let _e1083 = offset_13;
    let _e1085 = limit_2;
    let _e1087 = limit_2;
    plane_12 = (_e1081 + clamp(dot(_e1082, _e1083), -(_e1085), _e1087));
    let _e1090 = (*i_8);
    let _e1093 = q_15[0u];
    let _e1095 = count_4;
    let _e1098 = q_15[1u];
    let _e1100 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1090) + _e1093) / _e1095), _e1098), 0f);
    d_22 = _e1100.x;
    let _e1102 = lightEnters_1;
    if _e1102 {
        let _e1103 = plane_12;
        let _e1104 = d_22;
        let _e1106 = (*i_8);
        let _e1109 = unnamed_1.cascadeDepths[_e1106];
        param_205 = ((_e1103 - _e1104) * _e1109);
        let _e1111 = pastOccluder_u0028_f1_u003b((&param_205));
        local_43 = _e1111;
    } else {
        let _e1112 = plane_12;
        let _e1113 = d_22;
        local_43 = step(_e1112, _e1113);
    }
    let _e1115 = local_43;
    let _e1116 = v_10;
    v_10 = (_e1116 + _e1115);
    let _e1118 = v_10;
    return (_e1118 / 12f);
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

    let _e354 = (*p_8);
    let _e356 = unnamed.camera;
    let _e360 = unnamed_1.cascadeView;
    depth = dot((_e354 - _e356.xyz), _e360.xyz);
    let _e365 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e365);
    let _e369 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e369;
    i_9 = 0i;
    loop {
        let _e370 = i_9;
        if (_e370 < 4i) {
            let _e372 = i_9;
            let _e373 = count_5;
            if (_e372 >= _e373) {
                break;
            }
            let _e375 = i_9;
            let _e378 = unnamed_1.cascadeSplits[_e375];
            split = _e378;
            let _e379 = depth;
            let _e380 = split;
            if (_e379 <= _e380) {
                let _e382 = i_9;
                param_206 = _e382;
                let _e383 = (*p_8);
                param_207 = _e383;
                let _e384 = (*n_17);
                param_208 = _e384;
                let _e385 = (*dpdx_2);
                param_209 = _e385;
                let _e386 = (*dpdy_2);
                param_210 = _e386;
                let _e387 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
                v_11 = _e387;
                let _e388 = split;
                let _e389 = previous_1;
                let _e393 = unnamed_1.cascadeSettings[0u];
                band = ((_e388 - _e389) * _e393);
                let _e395 = band;
                if (_e395 > 0f) {
                    let _e397 = split;
                    let _e398 = band;
                    let _e400 = split;
                    let _e401 = depth;
                    local_44 = smoothstep((_e397 - _e398), _e400, _e401);
                } else {
                    local_44 = 0f;
                }
                let _e403 = local_44;
                f_7 = _e403;
                let _e404 = f_7;
                if (_e404 > 0f) {
                    let _e406 = v_11;
                    let _e407 = i_9;
                    let _e409 = count_5;
                    if ((_e407 + 1i) < _e409) {
                        let _e411 = i_9;
                        param_211 = (_e411 + 1i);
                        let _e413 = (*p_8);
                        param_212 = _e413;
                        let _e414 = (*n_17);
                        param_213 = _e414;
                        let _e415 = (*dpdx_2);
                        param_214 = _e415;
                        let _e416 = (*dpdy_2);
                        param_215 = _e416;
                        let _e417 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214), (&param_215));
                        local_45 = _e417;
                    } else {
                        local_45 = 1f;
                    }
                    let _e418 = local_45;
                    let _e419 = f_7;
                    v_11 = mix(_e406, _e418, _e419);
                }
                let _e421 = v_11;
                return _e421;
            }
            let _e422 = split;
            previous_1 = _e422;
            continue;
        } else {
            break;
        }
        continuing {
            let _e423 = i_9;
            i_9 = (_e423 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_23: f32;
    var local_46: f32;
    var param_216: f32;

    let _e336 = (*uv_9);
    let _e337 = textureSample(shadowMapTexture, shadowMapSampler, _e336);
    d_23 = _e337.x;
    let _e339 = entersSurface_u0028_();
    if _e339 {
        let _e340 = (*z_2);
        let _e341 = d_23;
        let _e343 = (*range_1);
        param_216 = ((_e340 - _e341) * _e343);
        let _e345 = pastOccluder_u0028_f1_u003b((&param_216));
        local_46 = _e345;
    } else {
        let _e346 = (*z_2);
        let _e347 = d_23;
        local_46 = step(_e346, _e347);
    }
    let _e349 = local_46;
    return _e349;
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

    let _e354 = (*p_9);
    let _e356 = (*p_9);
    edge_4 = min(_e354.xy, (vec2(1f) - _e356.xy));
    let _e362 = edge_4[0u];
    let _e364 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e362, _e364));
    let _e367 = fade_1;
    let _e368 = (_e367 == 0f);
    phi_680_ = _e368;
    if !(_e368) {
        let _e371 = (*p_9)[2u];
        phi_680_ = (_e371 < 0f);
    }
    let _e374 = phi_680_;
    phi_687_ = _e374;
    if !(_e374) {
        let _e377 = (*p_9)[2u];
        phi_687_ = (_e377 > 1f);
    }
    let _e380 = phi_687_;
    if _e380 {
        return 1f;
    }
    let _e381 = textureDimensions(shadowMapTexture, 0i);
    d_24 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e381)));
    let _e387 = (*p_9)[2u];
    z_3 = (_e387 - 0.00024f);
    range_2 = 0f;
    let _e392 = unnamed.drawLightProjection[0][2u];
    let _e396 = unnamed.drawLightProjection[1][2u];
    let _e400 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e392, _e396, _e400)), 0.000001f));
    let _e405 = z_3;
    param_217 = _e405;
    let _e406 = (*p_9);
    param_218 = _e406.xy;
    let _e408 = range_2;
    param_219 = _e408;
    let _e409 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_217), (&param_218), (&param_219));
    v_12 = _e409;
    let _e410 = d_24;
    a_5 = (_e410 * vec2<f32>(0.53f, 1.23f));
    let _e412 = d_24;
    b_4 = (_e412 * vec2<f32>(1.23f, -0.53f));
    let _e414 = (*p_9);
    let _e416 = a_5;
    let _e418 = z_3;
    param_220 = _e418;
    param_221 = (_e414.xy + _e416);
    let _e419 = range_2;
    param_222 = _e419;
    let _e420 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_220), (&param_221), (&param_222));
    let _e421 = (*p_9);
    let _e423 = a_5;
    let _e425 = z_3;
    param_223 = _e425;
    param_224 = (_e421.xy - _e423);
    let _e426 = range_2;
    param_225 = _e426;
    let _e427 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_223), (&param_224), (&param_225));
    let _e429 = v_12;
    v_12 = (_e429 + (_e420 + _e427));
    let _e431 = (*p_9);
    let _e433 = b_4;
    let _e435 = z_3;
    param_226 = _e435;
    param_227 = (_e431.xy + _e433);
    let _e436 = range_2;
    param_228 = _e436;
    let _e437 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_226), (&param_227), (&param_228));
    let _e438 = (*p_9);
    let _e440 = b_4;
    let _e442 = z_3;
    param_229 = _e442;
    param_230 = (_e438.xy - _e440);
    let _e443 = range_2;
    param_231 = _e443;
    let _e444 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_229), (&param_230), (&param_231));
    let _e446 = v_12;
    v_12 = (_e446 + (_e437 + _e444));
    let _e448 = v_12;
    let _e450 = fade_1;
    return mix(1f, (_e448 * 0.2f), _e450);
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
        let _e352 = unnamed_1.smokeMap[3i][2u];
        phi_2569_ = (_e352 < 0.5f);
    }
    let _e355 = phi_2569_;
    if _e355 {
        return 1f;
    }
    let _e358 = unnamed_1.smokeMap[2i];
    let _e359 = (*p_10);
    at_11 = dot(_e358, vec4<f32>(_e359.x, _e359.y, _e359.z, 1f));
    let _e367 = unnamed_1.smokeMap[0i];
    let _e368 = (*p_10);
    let _e376 = unnamed_1.smokeMap[1i];
    let _e377 = (*p_10);
    uv_10 = vec2<f32>(dot(_e367, vec4<f32>(_e368.x, _e368.y, _e368.z, 1f)), dot(_e376, vec4<f32>(_e377.x, _e377.y, _e377.z, 1f)));
    let _e384 = at_11;
    let _e385 = (_e384 <= 0f);
    phi_2608_ = _e385;
    if !(_e385) {
        let _e387 = uv_10;
        phi_2608_ = any((_e387 < vec2<f32>(0f, 0f)));
    }
    let _e391 = phi_2608_;
    phi_2619_ = _e391;
    if !(_e391) {
        let _e393 = uv_10;
        let _e397 = unnamed_1.smokeMap[3i][1u];
        phi_2619_ = any((_e393 >= vec2((_e397 - 1f))));
    }
    let _e403 = phi_2619_;
    if _e403 {
        return 1f;
    }
    let _e404 = uv_10;
    a_6 = vec2<i32>(_e404);
    side_4 = vec2<i32>(2i, 1i);
    let _e409 = unnamed_1.smokeMap[3i][0u];
    let _e412 = a_6;
    let _e413 = side_4;
    corner_1 = (vec2<i32>(i32(_e409), 0i) + (_e412 * _e413));
    let _e416 = uv_10;
    let _e417 = a_6;
    f_8 = (_e416 - vec2<f32>(_e417));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_18 = 0i;
    loop {
        let _e420 = n_18;
        if (_e420 < 4i) {
            let _e422 = n_18;
            let _e424 = n_18;
            smokeStep_1 = vec2<i32>((_e422 & 1i), (_e424 >> u32(1i)));
            let _e428 = corner_1;
            let _e429 = smokeStep_1;
            let _e430 = side_4;
            texel_5 = (_e428 + (_e429 * _e430));
            let _e434 = smokeStep_1[0u];
            if (_e434 == 1i) {
                let _e437 = f_8[0u];
                local_47 = _e437;
            } else {
                let _e439 = f_8[0u];
                local_47 = (1f - _e439);
            }
            let _e441 = local_47;
            let _e443 = smokeStep_1[1u];
            if (_e443 == 1i) {
                let _e446 = f_8[1u];
                local_48 = _e446;
            } else {
                let _e448 = f_8[1u];
                local_48 = (1f - _e448);
            }
            let _e450 = local_48;
            share_2 = (_e441 * _e450);
            let _e452 = share_2;
            let _e453 = texel_5;
            let _e454 = textureLoad(localLightDataTexture, _e453, 0i);
            let _e456 = smokeNear_2;
            smokeNear_2 = (_e456 + (_e454 * _e452));
            let _e458 = share_2;
            let _e459 = texel_5;
            let _e461 = textureLoad(localLightDataTexture, (_e459 + vec2<i32>(1i, 0i)), 0i);
            let _e463 = smokeFar_2;
            smokeFar_2 = (_e463 + (_e461 * _e458));
            continue;
        } else {
            break;
        }
        continuing {
            let _e465 = n_18;
            n_18 = (_e465 + 1i);
        }
    }
    let _e467 = smokeNear_2;
    param_232 = _e467;
    let _e468 = smokeFar_2;
    param_233 = _e468;
    let _e469 = at_11;
    param_234 = _e469;
    let _e470 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_232), (&param_233), (&param_234));
    return _e470;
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
        let _e346 = (*layer_4)[1u];
        phi_2305_ = (_e346 <= 0f);
    }
    let _e349 = phi_2305_;
    phi_2312_ = _e349;
    if !(_e349) {
        let _e352 = (*map)[3u];
        phi_2312_ = (_e352 <= 0f);
    }
    let _e355 = phi_2312_;
    phi_2319_ = _e355;
    if !(_e355) {
        let _e358 = (*l_6)[1u];
        phi_2319_ = (_e358 <= 0.01f);
    }
    let _e361 = phi_2319_;
    if _e361 {
        return 1f;
    }
    let _e363 = (*p_11)[1u];
    let _e365 = (*layer_4)[0u];
    let _e368 = (*layer_4)[1u];
    h_7 = max(((_e363 - _e365) / _e368), 0f);
    let _e371 = h_7;
    if (_e371 >= 1f) {
        return 1f;
    }
    let _e373 = (*p_11);
    let _e375 = (*l_6);
    let _e378 = (*layer_4)[0u];
    let _e380 = (*p_11)[1u];
    let _e383 = (*l_6)[1u];
    let _e387 = (*layer_4);
    let _e391 = (*map)[0u];
    at_12 = ((((_e373.xz + (_e375.xz * ((_e378 - _e380) / _e383))) - _e387.zw) * _e391) - vec2(0.5f));
    let _e395 = at_12;
    side_5 = abs(((_e395 / vec2(127.5f)) - vec2(1f)));
    let _e402 = side_5[0u];
    let _e404 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e402, _e404)));
    let _e409 = (*map)[2u];
    light_9 = _e409;
    let _e410 = inside_5;
    if (_e410 > 0f) {
        let _e412 = at_12;
        let _e415 = (*map)[1u];
        texel_6 = (vec2<i32>(_e412) + vec2<i32>(i32(_e415), 0i));
        let _e419 = at_12;
        f_9 = fract(_e419);
        let _e421 = texel_6;
        let _e422 = textureLoad(localLightDataTexture, _e421, 0i);
        let _e423 = texel_6;
        let _e425 = textureLoad(localLightDataTexture, (_e423 + vec2<i32>(1i, 0i)), 0i);
        let _e427 = f_9[0u];
        let _e430 = texel_6;
        let _e432 = textureLoad(localLightDataTexture, (_e430 + vec2<i32>(0i, 1i)), 0i);
        let _e433 = texel_6;
        let _e435 = textureLoad(localLightDataTexture, (_e433 + vec2<i32>(1i, 1i)), 0i);
        let _e437 = f_9[0u];
        let _e441 = f_9[1u];
        depth_1 = mix(mix(_e422, _e425, vec4(_e427)), mix(_e432, _e435, vec4(_e437)), vec4(_e441));
        let _e444 = h_7;
        part_1 = i32((4f * _e444));
        let _e447 = light_9;
        let _e448 = part_1;
        let _e450 = depth_1[_e448];
        let _e451 = part_1;
        if (_e451 < 3i) {
            let _e453 = part_1;
            let _e456 = depth_1[(_e453 + 1i)];
            local_49 = _e456;
        } else {
            local_49 = 0f;
        }
        let _e457 = local_49;
        let _e458 = h_7;
        let _e464 = inside_5;
        light_9 = mix(_e447, exp(-(mix(_e450, _e457, fract((4f * _e458))))), _e464);
    }
    let _e466 = light_9;
    let _e468 = (*map)[3u];
    return mix(1f, _e466, _e468);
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

    let _e371 = unnamed.sun;
    param_235 = _e371.xyz;
    param_236 = vec3<f32>(0f, 0f, 0f);
    let _e373 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
    l_7 = _e373;
    let _e374 = world_1;
    param_237 = _e374;
    let _e375 = l_7;
    param_238 = _e375;
    let _e377 = unnamed_1.cloudLayer;
    param_239 = _e377;
    let _e379 = unnamed_1.cloudMap;
    param_240 = _e379;
    let _e380 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_237), (&param_238), (&param_239), (&param_240));
    clouds = _e380;
    let _e381 = world_1;
    let _e382 = smokeBall;
    let _e386 = smokeBall[3u];
    let _e387 = l_7;
    param_241 = ((_e381 + _e382.xyz) + (_e387 * _e386));
    let _e390 = smokeSun_u0028_vf3_u003b((&param_241));
    let _e391 = clouds;
    clouds = (_e391 * _e390);
    let _e395 = unnamed.drawLayers[2u];
    if (_e395 > 0.5f) {
        let _e397 = clouds;
        return _e397;
    }
    phi_3008_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e401 = unnamed_1.cascadeView[3u];
        phi_3008_ = (_e401 < 0.5f);
    }
    let _e404 = phi_3008_;
    if _e404 {
        let _e405 = entersSurface_u0028_();
        if _e405 {
            let _e407 = unnamed.drawLightProjection;
            let _e408 = world_1;
            let _e409 = shadowOffset;
            let _e410 = (_e408 + _e409);
            param_242 = (((_e407 * vec4<f32>(_e410.x, _e410.y, _e410.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e419 = visibility_u0028_vf3_u003b((&param_242));
            let _e420 = clouds;
            return (_e419 * _e420);
        }
        let _e422 = (*through);
        if (_e422 > 0f) {
            let _e424 = shadowCoord_1;
            let _e426 = unnamed.drawLightProjection;
            let _e427 = l_7;
            let _e428 = (*through);
            let _e429 = (_e427 * _e428);
            param_243 = (_e424 + ((_e426 * vec4<f32>(_e429.x, _e429.y, _e429.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e438 = visibility_u0028_vf3_u003b((&param_243));
            let _e439 = clouds;
            return (_e438 * _e439);
        }
        let _e441 = shadowCoord_1;
        param_244 = _e441;
        let _e442 = visibility_u0028_vf3_u003b((&param_244));
        let _e443 = clouds;
        return (_e442 * _e443);
    }
    let _e445 = (*n_19);
    let _e446 = l_7;
    if (dot(_e445, _e446) < 0f) {
        let _e449 = (*n_19);
        local_50 = -(_e449);
    } else {
        let _e451 = (*n_19);
        local_50 = _e451;
    }
    let _e452 = local_50;
    b_5 = _e452;
    let _e453 = entersSurface_u0028_();
    lightEnters_2 = _e453;
    let _e454 = lightEnters_2;
    if _e454 {
        let _e455 = world_1;
        let _e456 = shadowOffset;
        param_245 = (_e455 + _e456);
        let _e458 = l_7;
        param_246 = _e458;
        let _e459 = (*dpdx_3);
        param_247 = _e459;
        let _e460 = (*dpdy_3);
        param_248 = _e460;
        let _e461 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_245), (&param_246), (&param_247), (&param_248));
        let _e462 = clouds;
        return (_e461 * _e462);
    }
    let _e464 = (*through);
    if (_e464 > 0f) {
        let _e466 = world_1;
        let _e467 = l_7;
        let _e468 = (*through);
        param_249 = (_e466 + (_e467 * _e468));
        let _e471 = b_5;
        param_250 = _e471;
        let _e472 = (*dpdx_3);
        param_251 = _e472;
        let _e473 = (*dpdy_3);
        param_252 = _e473;
        let _e474 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_249), (&param_250), (&param_251), (&param_252));
        let _e475 = clouds;
        return (_e474 * _e475);
    }
    let _e477 = world_1;
    param_253 = _e477;
    let _e478 = b_5;
    param_254 = _e478;
    let _e479 = (*dpdx_3);
    param_255 = _e479;
    let _e480 = (*dpdy_3);
    param_256 = _e480;
    let _e481 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_253), (&param_254), (&param_255), (&param_256));
    mapped = _e481;
    let _e482 = mapped;
    if (_e482 > 0f) {
        let _e484 = mapped;
        let _e485 = world_1;
        param_257 = _e485;
        let _e486 = b_5;
        param_258 = _e486;
        let _e487 = l_7;
        param_259 = _e487;
        let _e488 = (*dpdx_3);
        param_260 = _e488;
        let _e489 = (*dpdy_3);
        param_261 = _e489;
        let _e490 = (*depthSlope_1);
        param_262 = _e490;
        let _e491 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262));
        let _e493 = clouds;
        local_51 = ((_e484 * _e491) * _e493);
    } else {
        local_51 = 0f;
    }
    let _e495 = local_51;
    return _e495;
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

    let _e352 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e352;
    let _e353 = (*p_12);
    let _e358 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e353.xz / vec2(_e358));
    let _e361 = at_13;
    let _e364 = unnamed_1.snowTracks[0i];
    inside_6 = (_e361 - _e364.xy);
    let _e367 = inside_6;
    let _e368 = side_6;
    let _e369 = inside_6;
    border = min(_e367, (vec2(_e368) - _e369));
    let _e374 = border[0u];
    let _e376 = border[1u];
    if (min(_e374, _e376) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e379 = at_13;
    center_2 = floor(_e379);
    let _e381 = at_13;
    let _e382 = center_2;
    f_10 = (_e381 - _e382);
    let _e385 = f_10[0u];
    let _e389 = f_10[0u];
    let _e393 = f_10[0u];
    let _e396 = f_10[0u];
    let _e398 = f_10[0u];
    let _e402 = f_10[0u];
    let _e405 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e385)) * (1f - _e389)), ((0.5f + _e393) - (_e396 * _e398)), ((0.5f * _e402) * _e405));
    let _e409 = f_10[1u];
    let _e413 = f_10[1u];
    let _e417 = f_10[1u];
    let _e420 = f_10[1u];
    let _e422 = f_10[1u];
    let _e426 = f_10[1u];
    let _e429 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e409)) * (1f - _e413)), ((0.5f + _e417) - (_e420 * _e422)), ((0.5f * _e426) * _e429));
    let _e433 = f_10[0u];
    let _e436 = f_10[0u];
    let _e440 = f_10[0u];
    dx = vec3<f32>((_e433 - 1f), (1f - (2f * _e436)), _e440);
    let _e443 = f_10[1u];
    let _e446 = f_10[1u];
    let _e450 = f_10[1u];
    dz = vec3<f32>((_e443 - 1f), (1f - (2f * _e446)), _e450);
    let _e452 = center_2;
    first_3 = (vec2<i32>(_e452) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e456 = z_4;
        if (_e456 < 3i) {
            x_3 = 0i;
            loop {
                let _e458 = x_3;
                if (_e458 < 3i) {
                    let _e460 = first_3;
                    let _e461 = x_3;
                    let _e462 = z_4;
                    let _e465 = side_6;
                    texel_7 = ((_e460 + vec2<i32>(_e461, _e462)) & vec2((i32(_e465) - 1i)));
                    let _e473 = unnamed_1.snowTracks[1i][1u];
                    let _e476 = texel_7[0u];
                    let _e481 = texel_7[1u];
                    let _e483 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e473) + (_e476 >> u32(1i))), _e481), 0i);
                    pair = _e483;
                    let _e485 = texel_7[0u];
                    if ((_e485 & 1i) == 0i) {
                        let _e488 = pair;
                        local_52 = _e488.xy;
                    } else {
                        let _e490 = pair;
                        local_52 = _e490.zw;
                    }
                    let _e492 = local_52;
                    level_4 = _e492;
                    let _e494 = level_4[1u];
                    let _e496 = (*p_12)[1u];
                    if (abs((_e494 - _e496)) > 0.6f) {
                        continue;
                    }
                    let _e501 = level_4[0u];
                    let _e505 = unnamed_1.snowTracks[1i][0u];
                    let _e508 = x_3;
                    let _e510 = dx[_e508];
                    let _e511 = z_4;
                    let _e513 = wz[_e511];
                    let _e515 = x_3;
                    let _e517 = wx[_e515];
                    let _e518 = z_4;
                    let _e520 = dz[_e518];
                    let _e522 = x_3;
                    let _e524 = wx[_e522];
                    let _e525 = z_4;
                    let _e527 = wz[_e525];
                    let _e531 = track;
                    track = (_e531 + (vec3<f32>((_e510 * _e513), (_e517 * _e520), (_e524 * _e527)) * max((_e501 - _e505), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e533 = x_3;
                    x_3 = (_e533 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e535 = z_4;
            z_4 = (_e535 + 1i);
        }
    }
    let _e540 = unnamed_1.snowTracks[0i][2u];
    let _e541 = track;
    let _e544 = (_e541.xy / vec2(_e540));
    track[0u] = _e544.x;
    track[1u] = _e544.y;
    let _e549 = track;
    let _e550 = side_6;
    let _e553 = border[0u];
    let _e555 = border[1u];
    return (_e549 * smoothstep(2f, (0.1f * _e550), min(_e553, _e555)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e332 = (*p_13);
    a_7 = fract((_e332.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e336 = a_7;
    let _e337 = a_7;
    let _e342 = a_7;
    a_7 = (_e342 + vec3(dot(_e336, (_e337.yzx + vec3(33.33f)))));
    let _e346 = a_7[0u];
    let _e348 = a_7[1u];
    let _e351 = a_7[2u];
    return fract(((_e346 + _e348) * _e351));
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
        let _e346 = layer_5;
        if (_e346 < 2i) {
            let _e348 = (*xz);
            let _e350 = layer_5;
            let _e353 = layer_5;
            p_14 = ((_e348 * 3.1f) + vec2<f32>((f32(_e350) * 17.3f), (f32(_e353) * 7.9f)));
            let _e358 = p_14;
            cell_3 = floor(_e358);
            let _e360 = cell_3;
            let _e361 = layer_5;
            param_263 = (_e360 + vec2((f32(_e361) * 31f)));
            let _e366 = hash21_u0028_vf2_u003b((&param_263));
            seed = _e366;
            let _e367 = cell_3;
            let _e370 = seed;
            let _e371 = cell_3;
            param_264 = (_e371 + vec2(5.7f));
            let _e374 = hash21_u0028_vf2_u003b((&param_264));
            center_3 = ((_e367 + vec2(0.25f)) + (vec2<f32>(_e370, _e374) * 0.5f));
            let _e378 = (*time);
            let _e380 = seed;
            age = fract(((_e378 * 1.1f) + (_e380 * 7.3f)));
            let _e384 = p_14;
            let _e385 = center_3;
            d_25 = (_e384 - _e385);
            let _e387 = d_25;
            r_4 = length(_e387);
            let _e389 = r_4;
            let _e390 = age;
            ring = (_e389 - (_e390 * 0.45f));
            let _e393 = ring;
            let _e396 = ring;
            let _e398 = ring;
            let _e403 = age;
            wave = ((sin((_e393 * 42f)) * exp(((-(_e396) * _e398) * 160f))) * (1f - _e403));
            let _e406 = r_4;
            if (_e406 > 0.0001f) {
                let _e408 = d_25;
                let _e409 = r_4;
                let _e412 = wave;
                local_53 = ((_e408 / vec2(_e409)) * _e412);
            } else {
                local_53 = vec2<f32>(0f, 0f);
            }
            let _e414 = local_53;
            let _e415 = slope_2;
            slope_2 = (_e415 + _e414);
            continue;
        } else {
            break;
        }
        continuing {
            let _e417 = layer_5;
            layer_5 = (_e417 + 1i);
        }
    }
    let _e419 = slope_2;
    return (_e419 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_265: vec2<f32>;
    var param_266: vec2<f32>;
    var param_267: vec2<f32>;
    var param_268: vec2<f32>;

    let _e337 = (*p_15);
    q_16 = floor(_e337);
    let _e339 = (*p_15);
    f_11 = fract(_e339);
    let _e341 = f_11;
    let _e342 = f_11;
    let _e344 = f_11;
    f_11 = ((_e341 * _e342) * (vec2(3f) - (_e344 * 2f)));
    let _e349 = q_16;
    param_265 = _e349;
    let _e350 = hash21_u0028_vf2_u003b((&param_265));
    let _e351 = q_16;
    param_266 = (_e351 + vec2<f32>(1f, 0f));
    let _e353 = hash21_u0028_vf2_u003b((&param_266));
    let _e355 = f_11[0u];
    let _e357 = q_16;
    param_267 = (_e357 + vec2<f32>(0f, 1f));
    let _e359 = hash21_u0028_vf2_u003b((&param_267));
    let _e360 = q_16;
    param_268 = (_e360 + vec2<f32>(1f, 1f));
    let _e362 = hash21_u0028_vf2_u003b((&param_268));
    let _e364 = f_11[0u];
    let _e367 = f_11[1u];
    return mix(mix(_e350, _e353, _e355), mix(_e359, _e362, _e364), _e367);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_10: ptr<function, f32>, ao_2: ptr<function, f32>, n_20: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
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

    let _e369 = world_1;
    param_269 = _e369;
    let _e370 = shelterCover_u0028_vf3_u003b((&param_269));
    boxes = _e370;
    let _e371 = boxes;
    cover_2 = _e371;
    let _e375 = unnamed_1.weatherData[0i][0u];
    let _e379 = unnamed_1.weatherData[1i][0u];
    let _e384 = unnamed_1.weatherData[0i][1u];
    let _e389 = unnamed_1.weatherData[20i][3u];
    if ((((_e375 + _e379) + _e384) + _e389) > 0f) {
        let _e392 = boxes;
        let _e393 = world_1;
        param_270 = _e393;
        let _e394 = (*geometric);
        param_271 = _e394;
        param_272 = 0i;
        let _e395 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_270), (&param_271), (&param_272));
        cover_2 = max(_e392, _e395);
    }
    let _e400 = unnamed_1.weatherData[0i][0u];
    let _e404 = unnamed_1.weatherData[1i][0u];
    let _e405 = cover_2;
    wet = (mix(_e400, _e404, _e405) * 1f);
    let _e409 = (*geometric)[1u];
    up = clamp(_e409, 0f, 1f);
    let _e411 = up;
    level_5 = smoothstep(0.35f, 0.8f, _e411);
    let _e413 = level_5;
    level_5 = (_e413 * 1f);
    snow = 0f;
    let _e415 = level_5;
    let _e416 = (_e415 > 0f);
    phi_3834_ = _e416;
    if _e416 {
        let _e420 = unnamed_1.weatherData[0i][2u];
        let _e424 = unnamed_1.weatherData[1i][1u];
        phi_3834_ = ((_e420 + _e424) > 0f);
    }
    let _e428 = phi_3834_;
    if _e428 {
        let _e432 = unnamed_1.weatherData[0i][2u];
        let _e436 = unnamed_1.weatherData[1i][1u];
        let _e437 = boxes;
        let _e438 = world_1;
        param_273 = _e438;
        let _e439 = (*geometric);
        param_274 = _e439;
        param_275 = 1i;
        let _e440 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_273), (&param_274), (&param_275));
        snow = mix(_e432, _e436, max(_e437, _e440));
    }
    if true {
        let _e446 = unnamed_1.weatherData[0i][1u];
        let _e447 = cover_2;
        local_54 = (_e446 * (1f - _e447));
    } else {
        local_54 = 0f;
    }
    let _e450 = local_54;
    puddles = _e450;
    let _e454 = unnamed_1.weatherData[20i][3u];
    let _e455 = cover_2;
    rings = (_e454 * (1f - _e455));
    let _e458 = wet;
    let _e459 = snow;
    let _e461 = puddles;
    if (max(max(_e458, _e459), _e461) <= 0f) {
        return;
    }
    let _e464 = world_1;
    let _e469 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e464.xz / vec2(max(_e469, 0.001f)));
    let _e473 = xz_1;
    param_276 = _e473;
    let _e474 = noise2_u0028_vf2_u003b((&param_276));
    let _e476 = xz_1;
    param_277 = ((_e476 * 2.7f) + vec2(3.1f));
    let _e480 = noise2_u0028_vf2_u003b((&param_277));
    let _e483 = xz_1;
    param_278 = ((_e483 * 7.3f) + vec2(1.7f));
    let _e487 = noise2_u0028_vf2_u003b((&param_278));
    pattern = (((0.62f * _e474) + (0.26f * _e480)) + (0.12f * _e487));
    let _e490 = wet;
    if (_e490 > 0f) {
        let _e492 = wet;
        let _e493 = up;
        let _e497 = pattern;
        w_2 = ((_e492 * (0.45f + (0.55f * _e493))) * (0.85f + (0.3f * _e497)));
        let _e501 = w_2;
        w_2 = clamp(_e501, 0f, 1f);
        let _e503 = w_2;
        let _e505 = (*metallic_4);
        let _e509 = (*base_7);
        (*base_7) = (_e509 * (1f - ((0.5f * _e503) * (1f - _e505))));
        let _e511 = (*roughness_10);
        let _e512 = (*roughness_10);
        let _e514 = w_2;
        (*roughness_10) = mix(_e511, min(_e512, 0.12f), _e514);
    }
    let _e516 = puddles;
    let _e518 = up;
    if ((_e516 > 0f) && (_e518 > 0.9f)) {
        let _e521 = puddles;
        let _e524 = puddles;
        let _e527 = pattern;
        let _e530 = up;
        water = ((smoothstep(((1f - _e521) - 0.04f), ((1f - _e524) + 0.04f), (1f - _e527)) * smoothstep(0.9f, 0.97f, _e530)) * 1f);
        let _e534 = water;
        let _e536 = (*metallic_4);
        let _e540 = (*base_7);
        (*base_7) = (_e540 * (1f - ((0.35f * _e534) * (1f - _e536))));
        let _e542 = (*metallic_4);
        let _e543 = water;
        (*metallic_4) = mix(_e542, 0f, _e543);
        let _e545 = (*roughness_10);
        let _e546 = water;
        (*roughness_10) = mix(_e545, 0.02f, _e546);
        let _e548 = (*ao_2);
        let _e549 = water;
        (*ao_2) = mix(_e548, 1f, _e549);
        let _e551 = rings;
        if (_e551 > 0f) {
            let _e553 = rings;
            let _e554 = world_1;
            param_279 = _e554.xz;
            let _e558 = unnamed.camera[3u];
            param_280 = _e558;
            let _e559 = ripples_u0028_vf2_u003b_f1_u003b((&param_279), (&param_280));
            local_55 = (_e559 * _e553);
        } else {
            local_55 = vec2<f32>(0f, 0f);
        }
        let _e561 = local_55;
        slope_3 = _e561;
        let _e562 = (*n_20);
        let _e564 = slope_3[0u];
        let _e567 = slope_3[1u];
        let _e571 = water;
        (*n_20) = normalize(mix(_e562, normalize(vec3<f32>(-(_e564), 1f, -(_e567))), vec3(_e571)));
    }
    let _e575 = snow;
    if (_e575 > 0f) {
        let _e580 = unnamed_1.snowTracks[1i][3u];
        if (_e580 > 0.5f) {
            let _e582 = world_1;
            param_281 = _e582;
            let _e583 = snowTrack_u0028_vf3_u003b((&param_281));
            local_56 = _e583;
        } else {
            local_56 = vec3<f32>(0f, 0f, 0f);
        }
        let _e584 = local_56;
        track_1 = _e584;
        let _e585 = snow;
        let _e589 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e585 * _e589);
        let _e592 = track_1[2u];
        let _e595 = snow;
        snow = (_e595 * (1f - smoothstep(0.75f, 1f, _e592)));
        let _e597 = level_5;
        let _e598 = snow;
        let _e601 = snow;
        let _e604 = pattern;
        let _e607 = world_1;
        param_282 = (_e607.xz * 9.1f);
        let _e610 = noise2_u0028_vf2_u003b((&param_282));
        lying = ((_e597 * smoothstep(((1f - _e598) - 0.1f), ((1f - _e601) + 0.1f), ((1f - (0.5f * _e604)) - (0.5f * _e610)))) * 1f);
        let _e616 = lying;
        snowCover = _e616;
        let _e617 = (*base_7);
        let _e619 = track_1[2u];
        let _e623 = lying;
        (*base_7) = mix(_e617, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e619))), vec3(_e623));
        let _e626 = (*metallic_4);
        let _e627 = lying;
        (*metallic_4) = mix(_e626, 0f, _e627);
        let _e629 = (*roughness_10);
        let _e630 = lying;
        (*roughness_10) = mix(_e629, 0.7f, _e630);
        let _e632 = (*ao_2);
        let _e633 = lying;
        let _e636 = track_1[2u];
        let _e638 = level_5;
        (*ao_2) = (mix(_e632, 1f, _e633) * (1f - ((0.45f * _e636) * _e638)));
        let _e642 = (*n_20);
        let _e643 = (*geometric);
        let _e644 = lying;
        let _e647 = level_5;
        let _e648 = thickness_1;
        let _e651 = track_1[0u];
        let _e653 = track_1[1u];
        (*n_20) = normalize((mix(_e642, _e643, vec3(_e644)) + (vec3<f32>(_e651, 0f, _e653) * (_e647 * _e648))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;

    let _e337 = coord_1;
    let _e339 = dpdx(_e337.xy);
    uvX = _e339;
    let _e340 = coord_1;
    let _e342 = dpdy(_e340.xy);
    uvY = _e342;
    let _e344 = uvX[0u];
    let _e346 = uvY[1u];
    let _e349 = uvX[1u];
    let _e351 = uvY[0u];
    det_1 = ((_e344 * _e346) - (_e349 * _e351));
    let _e354 = (*dpdy_4);
    let _e356 = uvX[0u];
    let _e358 = (*dpdx_4);
    let _e360 = uvY[0u];
    let _e363 = det_1;
    param_283 = (((_e354 * _e356) - (_e358 * _e360)) * select(1f, -1f, (_e363 < 0f)));
    param_284 = vec3<f32>(0f, 1f, 0f);
    let _e367 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_283), (&param_284));
    return _e367;
}

fn backFace_u0028_() -> bool {
    let _e330 = gl_FrontFacing_1;
    let _e332 = mapRegion_1[3u];
    return (_e330 == ((i32(_e332) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_57: vec2<f32>;

    let _e333 = mapRegion_1[1u];
    let _e335 = (*bit);
    if ((i32(_e333) & _e335) != 0i) {
        let _e338 = coord_1;
        local_57 = _e338.zw;
    } else {
        let _e340 = coord_1;
        local_57 = _e340.xy;
    }
    let _e342 = local_57;
    return _e342;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e332 = mapRegion_1[0u];
    let _e334 = (*bit_1);
    return ((i32(_e332) & _e334) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_285: i32;
    var param_286: i32;
    var flags: i32;
    var mode: i32;
    var phi_498_: bool;
    var phi_512_: bool;

    let _e336 = unnamed.baseFactor;
    let _e337 = albedo_1;
    base_8 = (_e336 * _e337);
    param_285 = 1i;
    let _e339 = hasMap_u0028_i1_u003b((&param_285));
    if _e339 {
        param_286 = 1i;
        let _e340 = mapUV_u0028_i1_u003b((&param_286));
        let _e341 = textureSample(baseMapTexture, baseMapSampler, _e340);
        let _e342 = base_8;
        base_8 = (_e342 * _e341);
    }
    let _e345 = mapRegion_1[3u];
    flags = i32(_e345);
    let _e347 = flags;
    mode = (_e347 & 3i);
    let _e349 = flags;
    let _e351 = ((_e349 & 4i) == 0i);
    phi_498_ = _e351;
    if _e351 {
        let _e352 = backFace_u0028_();
        phi_498_ = _e352;
    }
    let _e354 = phi_498_;
    if _e354 {
        discard;
    }
    let _e355 = mode;
    let _e356 = (_e355 == 1i);
    phi_512_ = _e356;
    if _e356 {
        let _e358 = base_8[3u];
        let _e360 = mapRegion_1[2u];
        phi_512_ = (_e358 < _e360);
    }
    let _e363 = phi_512_;
    if _e363 {
        discard;
    }
    let _e364 = mode;
    if (_e364 != 2i) {
        base_8[3u] = 1f;
    }
    let _e367 = base_8;
    return _e367;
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

    let _e347 = world_1;
    let _e348 = dpdx(_e347);
    dx_1 = _e348;
    let _e349 = world_1;
    let _e350 = dpdy(_e349);
    dy = _e350;
    param_287 = 2i;
    let _e351 = mapUV_u0028_i1_u003b((&param_287));
    normalUV = _e351;
    let _e352 = normalUV;
    let _e353 = dpdx(_e352);
    uvX_1 = _e353;
    let _e354 = normalUV;
    let _e355 = dpdy(_e354);
    uvY_1 = _e355;
    let _e357 = uvX_1[0u];
    let _e359 = uvY_1[1u];
    let _e362 = uvX_1[1u];
    let _e364 = uvY_1[0u];
    det_2 = ((_e357 * _e359) - (_e362 * _e364));
    let _e367 = det_2;
    let _e368 = det_2;
    let _e370 = uvX_1;
    let _e371 = uvX_1;
    let _e374 = uvY_1;
    let _e375 = uvY_1;
    if ((_e367 * _e368) <= ((0.0000000001f * dot(_e370, _e371)) * dot(_e374, _e375))) {
        let _e379 = (*n_21);
        return _e379;
    }
    let _e380 = dx_1;
    let _e382 = uvY_1[1u];
    let _e384 = dy;
    let _e386 = uvX_1[1u];
    let _e389 = det_2;
    du = (((_e380 * _e382) - (_e384 * _e386)) * sign(_e389));
    let _e392 = dy;
    let _e394 = uvX_1[0u];
    let _e396 = dx_1;
    let _e398 = uvY_1[0u];
    let _e401 = det_2;
    dv = (((_e392 * _e394) - (_e396 * _e398)) * sign(_e401));
    let _e404 = du;
    let _e405 = (*n_21);
    let _e406 = (*n_21);
    let _e407 = du;
    tangent = (_e404 - (_e405 * dot(_e406, _e407)));
    let _e411 = tangent;
    let _e412 = tangent;
    let _e414 = du;
    let _e415 = du;
    if (dot(_e411, _e412) <= (0.0000000001f * dot(_e414, _e415))) {
        let _e419 = (*n_21);
        return _e419;
    }
    let _e420 = tangent;
    tangent = normalize(_e420);
    let _e422 = (*n_21);
    let _e423 = tangent;
    bitangent = cross(_e422, _e423);
    let _e425 = bitangent;
    let _e426 = dv;
    handedness = dot(_e425, _e426);
    let _e428 = handedness;
    let _e429 = handedness;
    let _e431 = dv;
    let _e432 = dv;
    if ((_e428 * _e429) <= (0.0000000001f * dot(_e431, _e432))) {
        let _e436 = (*n_21);
        return _e436;
    }
    let _e437 = (*sampleRGB);
    local_58 = ((_e437 * 2f) - vec3(1f));
    let _e443 = unnamed.emissionNormal[3u];
    let _e444 = local_58;
    let _e446 = (_e444.xy * _e443);
    local_58[0u] = _e446.x;
    local_58[1u] = _e446.y;
    let _e451 = tangent;
    let _e453 = local_58[0u];
    let _e455 = bitangent;
    let _e456 = handedness;
    let _e460 = local_58[1u];
    let _e463 = (*n_21);
    let _e465 = local_58[2u];
    param_288 = (((_e451 * _e453) + ((_e455 * sign(_e456)) * _e460)) + (_e463 * _e465));
    let _e468 = (*n_21);
    param_289 = _e468;
    let _e469 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
    return _e469;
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
    var roughness_11: f32;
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
    var phi_9464_: bool;
    var phi_9541_: bool;
    var phi_9701_: bool;
    var phi_9709_: bool;
    var phi_9721_: bool;
    var phi_9736_: bool;
    var phi_10223_: bool;

    let _e579 = unnamed.emissionNormal;
    emission = _e579.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e581 = surfaceNormal_1;
    param_290 = _e581;
    param_291 = vec3<f32>(0f, 1f, 0f);
    let _e582 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
    n_22 = _e582;
    let _e583 = world_1;
    let _e584 = dpdx(_e583);
    dpdx_5 = _e584;
    let _e585 = world_1;
    let _e586 = dpdy(_e585);
    dpdy_5 = _e586;
    let _e588 = gl_FragCoord_1[2u];
    let _e589 = dpdx(_e588);
    let _e591 = gl_FragCoord_1[2u];
    let _e592 = dpdy(_e591);
    depthSlope_2 = vec2<f32>(_e589, _e592);
    param_292 = 2i;
    let _e594 = hasMap_u0028_i1_u003b((&param_292));
    if _e594 {
        param_293 = 2i;
        let _e595 = mapUV_u0028_i1_u003b((&param_293));
        let _e596 = textureSample(normalMapTexture, normalMapSampler, _e595);
        encoded = _e596.xyz;
        let _e599 = mapRegion_1[3u];
        if ((i32(_e599) & 16i) != 0i) {
            let _e603 = encoded;
            xy = ((_e603.xy * 2f) - vec2(1f));
            let _e608 = xy;
            let _e609 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e608, _e609))))));
        }
        let _e617 = n_22;
        param_294 = _e617;
        let _e618 = encoded;
        param_295 = _e618;
        let _e619 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_294), (&param_295));
        n_22 = _e619;
    }
    param_296 = 4i;
    let _e620 = hasMap_u0028_i1_u003b((&param_296));
    if _e620 {
        param_297 = 4i;
        let _e621 = mapUV_u0028_i1_u003b((&param_297));
        let _e622 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e621);
        let _e623 = _e622.yz;
        orm[1u] = _e623.x;
        orm[2u] = _e623.y;
    }
    param_298 = 8i;
    let _e628 = hasMap_u0028_i1_u003b((&param_298));
    if _e628 {
        param_299 = 8i;
        let _e629 = mapUV_u0028_i1_u003b((&param_299));
        let _e630 = textureSample(occlusionMapTexture, occlusionMapSampler, _e629);
        orm[0u] = _e630.x;
    }
    param_300 = 16i;
    let _e633 = hasMap_u0028_i1_u003b((&param_300));
    if _e633 {
        param_301 = 16i;
        let _e634 = mapUV_u0028_i1_u003b((&param_301));
        let _e635 = textureSample(emissiveMapTexture, emissiveMapSampler, _e634);
        let _e637 = emission;
        emission = (_e637 * _e635.xyz);
    }
    let _e639 = mappedBase_u0028_();
    base_9 = _e639;
    let _e640 = backFace_u0028_();
    if _e640 {
        let _e641 = n_22;
        n_22 = -(_e641);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e645 = unnamed.drawFiber[3u];
    isStrand = (_e645 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e647 = isStrand;
    if _e647 {
        let _e650 = unnamed.drawFiber[3u];
        if (_e650 > 1.5f) {
            let _e652 = surfaceNormal_1;
            param_302 = _e652;
            param_303 = vec3<f32>(0f, 1f, 0f);
            let _e653 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
            local_59 = _e653;
        } else {
            let _e654 = dpdx_5;
            param_304 = _e654;
            let _e655 = dpdy_5;
            param_305 = _e655;
            let _e656 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_304), (&param_305));
            local_59 = _e656;
        }
        let _e657 = local_59;
        strand = _e657;
    }
    let _e659 = unnamed.drawScatter;
    scatter_2 = _e659.xyz;
    let _e662 = metalRoughOcclusion[0u];
    let _e664 = orm[2u];
    metallic_5 = clamp((_e662 * _e664), 0f, 1f);
    let _e668 = metalRoughOcclusion[1u];
    let _e670 = orm[1u];
    roughness_11 = clamp((_e668 * _e670), 0.045f, 1f);
    let _e674 = orm[0u];
    let _e676 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e674, _e676);
    let _e679 = unnamed.drawThin;
    thin = _e679.xyz;
    let _e684 = unnamed_1.weatherData[1i][3u];
    let _e685 = (_e684 > 0f);
    phi_9464_ = _e685;
    if !(_e685) {
        let _e689 = unnamed_1.weatherData[0i];
        let _e692 = unnamed_1.weatherData[0i];
        let _e697 = unnamed_1.weatherData[1i][0u];
        let _e702 = unnamed_1.weatherData[1i][1u];
        phi_9464_ = (((dot(_e689, _e692) + _e697) + _e702) > 0f);
    }
    let _e706 = phi_9464_;
    weather = _e706;
    if NO_WEATHER {
        weather = false;
    }
    let _e707 = weather;
    if _e707 {
        let _e708 = base_9;
        b_6 = _e708.xyz;
        let _e710 = surfaceNormal_1;
        param_306 = _e710;
        param_307 = vec3<f32>(0f, 1f, 0f);
        let _e711 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
        let _e712 = b_6;
        param_308 = _e712;
        let _e713 = metallic_5;
        param_309 = _e713;
        let _e714 = roughness_11;
        param_310 = _e714;
        let _e715 = ao_3;
        param_311 = _e715;
        let _e716 = n_22;
        param_312 = _e716;
        param_313 = _e711;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_308), (&param_309), (&param_310), (&param_311), (&param_312), (&param_313));
        let _e717 = param_308;
        b_6 = _e717;
        let _e718 = param_309;
        metallic_5 = _e718;
        let _e719 = param_310;
        roughness_11 = _e719;
        let _e720 = param_311;
        ao_3 = _e720;
        let _e721 = param_312;
        n_22 = _e721;
        let _e722 = b_6;
        base_9[0u] = _e722.x;
        base_9[1u] = _e722.y;
        base_9[2u] = _e722.z;
    }
    let _e732 = unnamed_1.localLights[2i][3u];
    if (_e732 > 0.5f) {
        let _e735 = metalRoughOcclusion[3u];
        let _e737 = metallic_5;
        local_60 = (clamp(_e735, 0f, 1f) * (1f - _e737));
    } else {
        local_60 = 0f;
    }
    let _e740 = local_60;
    transmittedFraction = _e740;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e741 = base_9;
    let _e743 = transmittedFraction;
    shadedBase = (_e741.xyz * (1f - _e743));
    let _e746 = metallic_5;
    let _e748 = snowCover;
    let _e751 = scatter_2;
    scatter_2 = (_e751 * ((1f - _e746) * (1f - _e748)));
    let _e755 = unnamed.drawScatter[3u];
    let _e756 = (_e755 > 0f);
    phi_9541_ = _e756;
    if _e756 {
        let _e757 = scatter_2;
        phi_9541_ = any((_e757 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e761 = phi_9541_;
    isSoft = _e761;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e762 = surfaceNormal_1;
    param_314 = _e762;
    let _e763 = n_22;
    param_315 = _e763;
    let _e764 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
    smoothNormal_1 = _e764;
    let _e765 = backFace_u0028_();
    if _e765 {
        let _e766 = smoothNormal_1;
        smoothNormal_1 = -(_e766);
    }
    let _e768 = snowCover;
    if (_e768 > 0.5f) {
        isStrand = false;
    }
    let _e770 = isSoft;
    if _e770 {
        let _e773 = unnamed.drawScatter[3u];
        lightDepth = _e773;
        let _e774 = smoothNormal_1;
        let _e777 = unnamed.drawScatter[3u];
        shadowOffset = (_e774 * _e777);
        let _e780 = unnamed.sun;
        param_316 = _e780.xyz;
        param_317 = vec3<f32>(0f, 0f, 0f);
        let _e782 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
        toSun = _e782;
        let _e783 = smoothNormal_1;
        let _e784 = toSun;
        slant_2 = dot(_e783, _e784);
        let _e786 = slant_2;
        let _e787 = slant_2;
        let _e788 = slant_2;
        lean = (_e786 / ((_e787 * _e788) + 0.03f));
        let _e792 = toSun;
        let _e793 = dpdx_5;
        let _e794 = toSun;
        let _e797 = dpdx_5;
        dpdx_5 = (_e797 - (_e792 * dot(_e793, _e794)));
        let _e799 = toSun;
        let _e800 = dpdy_5;
        let _e801 = toSun;
        let _e804 = dpdy_5;
        dpdy_5 = (_e804 - (_e799 * dot(_e800, _e801)));
        let _e806 = toSun;
        let _e807 = dpdx_5;
        let _e808 = smoothNormal_1;
        let _e811 = lean;
        let _e813 = dpdx_5;
        dpdx_5 = (_e813 - ((_e806 * dot(_e807, _e808)) * _e811));
        let _e815 = toSun;
        let _e816 = dpdy_5;
        let _e817 = smoothNormal_1;
        let _e820 = lean;
        let _e822 = dpdy_5;
        dpdy_5 = (_e822 - ((_e815 * dot(_e816, _e817)) * _e820));
    }
    let _e824 = isStrand;
    if _e824 {
        isSoft = false;
        let _e827 = unnamed.drawFiber[2u];
        lightDepth = _e827;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e828 = metallic_5;
    let _e830 = snowCover;
    let _e833 = thin;
    thin = (_e833 * ((1f - _e828) * (1f - _e830)));
    let _e835 = thin;
    translucent = any((_e835 > vec3<f32>(0f, 0f, 0f)));
    let _e838 = shadedBase;
    let _e839 = thin;
    let _e844 = shadedBase;
    shadedBase = (_e844 / max(vec3<f32>(1f, 1f, 1f), (_e838 * (vec3(1f) + _e839))));
    let _e846 = shadedBase;
    let _e847 = thin;
    farBase = (_e846 * _e847);
    let _e850 = unnamed.camera;
    let _e852 = world_1;
    param_318 = (_e850.xyz - _e852);
    let _e854 = n_22;
    param_319 = _e854;
    let _e855 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
    v_13 = _e855;
    let _e857 = unnamed.sun;
    param_320 = _e857.xyz;
    param_321 = vec3<f32>(0f, 0f, 0f);
    let _e859 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
    l_8 = _e859;
    let _e860 = isStrand;
    if _e860 {
        let _e863 = unnamed.drawFiber[3u];
        if (_e863 > 1.5f) {
            let _e865 = strand;
            let _e866 = v_13;
            param_322 = (_e865 + (_e866 * 0.5f));
            let _e869 = strand;
            param_323 = _e869;
            let _e870 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_322), (&param_323));
            local_61 = _e870;
        } else {
            let _e871 = v_13;
            let _e872 = strand;
            let _e873 = v_13;
            let _e874 = strand;
            param_324 = (_e871 - (_e872 * dot(_e873, _e874)));
            let _e878 = n_22;
            param_325 = _e878;
            let _e879 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_324), (&param_325));
            local_61 = _e879;
        }
        let _e880 = local_61;
        n_22 = _e880;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9701_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e884 = unnamed_1.cascadeView[3u];
        phi_9701_ = (_e884 < 0.5f);
    }
    let _e887 = phi_9701_;
    phi_9709_ = _e887;
    if !(_e887) {
        let _e889 = n_22;
        let _e890 = l_8;
        phi_9709_ = (dot(_e889, _e890) > 0f);
    }
    let _e894 = phi_9709_;
    let _e895 = translucent;
    let _e897 = isSoft;
    let _e899 = isStrand;
    let _e900 = (((_e894 || _e895) || _e897) || _e899);
    phi_9721_ = _e900;
    if !(_e900) {
        let _e902 = debugView_u0028_();
        phi_9721_ = (_e902 == 9i);
    }
    let _e905 = phi_9721_;
    if _e905 {
        let _e906 = surfaceNormal_1;
        param_326 = _e906;
        let _e907 = n_22;
        param_327 = _e907;
        let _e908 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_326), (&param_327));
        let _e909 = translucent;
        phi_9736_ = _e909;
        if _e909 {
            let _e910 = n_22;
            let _e911 = l_8;
            phi_9736_ = (dot(_e910, _e911) < 0f);
        }
        let _e915 = phi_9736_;
        if _e915 {
            let _e918 = unnamed.drawThin[3u];
            local_62 = _e918;
        } else {
            local_62 = 0f;
        }
        param_328 = _e908;
        let _e919 = dpdx_5;
        param_329 = _e919;
        let _e920 = dpdy_5;
        param_330 = _e920;
        let _e921 = depthSlope_2;
        param_331 = _e921;
        let _e922 = local_62;
        param_332 = _e922;
        let _e923 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
        shadow_3 = _e923;
        let _e924 = shadow_3;
        if (_e924 > 0f) {
            let _e926 = isStrand;
            if _e926 {
                let _e927 = shadedBase;
                param_333 = _e927;
                let _e928 = roughness_11;
                param_334 = _e928;
                param_335 = 1f;
                let _e929 = strand;
                param_336 = _e929;
                let _e930 = v_13;
                param_337 = _e930;
                let _e931 = l_8;
                param_338 = _e931;
                let _e932 = shadow_3;
                param_339 = _e932;
                let _e933 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
                direct_1 = _e933;
            } else {
                let _e934 = isSoft;
                if _e934 {
                    let _e935 = shadedBase;
                    param_340 = _e935;
                    let _e936 = roughness_11;
                    param_341 = _e936;
                    param_342 = 1f;
                    let _e937 = scatter_2;
                    param_343 = _e937;
                    let _e938 = n_22;
                    param_344 = _e938;
                    let _e939 = smoothNormal_1;
                    param_345 = _e939;
                    let _e940 = v_13;
                    param_346 = _e940;
                    let _e941 = l_8;
                    param_347 = _e941;
                    let _e942 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
                    let _e943 = shadow_3;
                    param_348 = _e943;
                    let _e944 = scatter_2;
                    param_349 = _e944;
                    let _e945 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_348), (&param_349));
                    let _e946 = shadow_3;
                    direct_1 = (_e942 * (_e945 / vec3(_e946)));
                } else {
                    let _e950 = shadedBase;
                    param_350 = _e950;
                    let _e951 = metallic_5;
                    param_351 = _e951;
                    let _e952 = roughness_11;
                    param_352 = _e952;
                    param_353 = 1f;
                    let _e953 = n_22;
                    param_354 = _e953;
                    let _e954 = v_13;
                    param_355 = _e954;
                    let _e955 = l_8;
                    param_356 = _e955;
                    let _e956 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_350), (&param_351), (&param_352), (&param_353), (&param_354), (&param_355), (&param_356));
                    direct_1 = _e956;
                }
            }
            let _e957 = translucent;
            if _e957 {
                let _e958 = farBase;
                let _e959 = n_22;
                let _e960 = l_8;
                let _e966 = direct_1;
                direct_1 = (_e966 + (_e958 * (0.96f * max(-(dot(_e959, _e960)), 0f))));
            }
            let _e970 = unnamed_1.skyLight[0i];
            let _e972 = shadow_3;
            let _e974 = direct_1;
            direct_1 = (_e974 * (_e970.xyz * _e972));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e979 = unnamed_1.localLights[0i][0u];
    clustered = (_e979 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e981 = clustered;
    if _e981 {
        let _e984 = unnamed_1.localLights[1i];
        grid_3 = _e984;
        let _e987 = unnamed_1.localLights[2i];
        slices = _e987;
        let _e988 = screenPosition;
        let _e991 = screenPosition[2u];
        ndc_6 = (_e988.xy / vec2(_e991));
        let _e994 = ndc_6;
        let _e998 = grid_3;
        let _e1002 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e994 * 0.5f) + vec2(0.5f)) * _e998.xy)), vec2<f32>(0f, 0f), (_e1002.xy - vec2(1f))));
        let _e1008 = world_1;
        let _e1010 = unnamed.camera;
        range_3 = length((_e1008 - _e1010.xyz));
        let _e1014 = range_3;
        let _e1016 = slices[0u];
        if (_e1014 <= _e1016) {
            local_63 = 0i;
        } else {
            let _e1018 = range_3;
            let _e1020 = slices[0u];
            let _e1024 = slices[1u];
            local_63 = i32(floor((log((_e1018 / _e1020)) * _e1024)));
        }
        let _e1028 = local_63;
        slice = _e1028;
        let _e1029 = slice;
        let _e1031 = grid_3[2u];
        if (_e1029 < i32(_e1031)) {
            let _e1034 = slice;
            let _e1036 = grid_3[1u];
            let _e1040 = tile_3[1u];
            let _e1043 = grid_3[0u];
            let _e1047 = tile_3[0u];
            cluster = ((((_e1034 * i32(_e1036)) + _e1040) * i32(_e1043)) + _e1047);
            let _e1050 = grid_3[3u];
            let _e1052 = cluster;
            param_357 = (i32(_e1050) + (_e1052 / 2i));
            let _e1055 = lightTexel_u0028_i1_u003b((&param_357));
            ranges = _e1055;
            let _e1056 = cluster;
            if ((_e1056 & 1i) == 0i) {
                let _e1059 = ranges;
                local_64 = _e1059.xy;
            } else {
                let _e1061 = ranges;
                local_64 = _e1061.zw;
            }
            let _e1063 = local_64;
            entry_1 = _e1063;
            let _e1065 = entry_1[0u];
            first_4 = i32(_e1065);
            let _e1068 = entry_1[1u];
            count_6 = i32(_e1068);
        }
    }
    k_6 = 0i;
    loop {
        let _e1070 = k_6;
        let _e1071 = count_6;
        if (_e1070 < _e1071) {
            let _e1073 = first_4;
            let _e1074 = k_6;
            item = (_e1073 + _e1074);
            let _e1079 = unnamed_1.localLights[2i][2u];
            let _e1081 = item;
            param_358 = (i32(_e1079) + (_e1081 / 4i));
            let _e1084 = lightTexel_u0028_i1_u003b((&param_358));
            let _e1085 = item;
            let _e1086 = (_e1085 & 3i);
            i_10 = i32(select(select(select(_e1084[0i], _e1084[1i], (1i == _e1086)), _e1084[2i], (2i == _e1086)), _e1084[3i], (3i == _e1086)));
            let _e1102 = i_10;
            offset_14 = (4i * _e1102);
            let _e1104 = offset_14;
            param_359 = _e1104;
            let _e1105 = lightTexel_u0028_i1_u003b((&param_359));
            source = _e1105;
            let _e1106 = offset_14;
            param_360 = (_e1106 + 1i);
            let _e1108 = lightTexel_u0028_i1_u003b((&param_360));
            intensity_1 = _e1108;
            let _e1109 = intensity_1;
            if !(any((_e1109.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1114 = source;
            let _e1116 = world_1;
            delta_1 = (_e1114.xyz - _e1116);
            let _e1118 = delta_1;
            let _e1119 = delta_1;
            d2_ = dot(_e1118, _e1119);
            let _e1122 = source[3u];
            let _e1124 = source[3u];
            r2_ = (_e1122 * _e1124);
            let _e1126 = d2_;
            let _e1128 = d2_;
            let _e1129 = r2_;
            if ((_e1126 <= 0.00000000000000000001f) || (_e1128 >= _e1129)) {
                continue;
            }
            let _e1132 = delta_1;
            let _e1133 = d2_;
            toward = (_e1132 * inverseSqrt(_e1133));
            let _e1137 = intensity_1[3u];
            spot_3 = (_e1137 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1140 = intensity_1[3u];
            if (abs((_e1140 - 0.5f)) > 1f) {
                let _e1147 = unnamed_1.localLights[1i][3u];
                let _e1149 = i_10;
                let _e1153 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1147) + (3i * (_e1149 - i32(_e1153))));
                let _e1158 = moreAt;
                param_361 = _e1158;
                let _e1159 = lightTexel_u0028_i1_u003b((&param_361));
                lampMore = _e1159;
                let _e1161 = lampMore[0u];
                let _e1165 = unnamed.drawLayers[0u];
                if ((i32(_e1161) & i32(_e1165)) == 0i) {
                    continue;
                }
                let _e1170 = lampMore[2u];
                isArea = (_e1170 > 0f);
                let _e1172 = isArea;
                if _e1172 {
                    spot_3 = false;
                    let _e1173 = moreAt;
                    param_362 = (_e1173 + 1i);
                    let _e1175 = lightTexel_u0028_i1_u003b((&param_362));
                    areaSide_2 = _e1175;
                    let _e1176 = moreAt;
                    param_363 = (_e1176 + 2i);
                    let _e1178 = lightTexel_u0028_i1_u003b((&param_363));
                    areaRise_2 = _e1178;
                }
            }
            let _e1179 = translucent;
            let _e1180 = isSoft;
            let _e1182 = isStrand;
            litThrough = ((_e1179 || _e1180) || _e1182);
            let _e1184 = n_22;
            let _e1185 = toward;
            let _e1188 = litThrough;
            let _e1191 = isArea;
            if (((dot(_e1184, _e1185) <= 0f) && !(_e1188)) && !(_e1191)) {
                continue;
            }
            let _e1194 = d2_;
            let _e1195 = r2_;
            ratio = (_e1194 / _e1195);
            let _e1197 = ratio;
            let _e1198 = ratio;
            cutoff = max(0f, (1f - (_e1197 * _e1198)));
            let _e1202 = cutoff;
            let _e1203 = cutoff;
            let _e1205 = d2_;
            attenuation = ((_e1202 * _e1203) / max(_e1205, 0.0001f));
            let _e1209 = lampMore[1u];
            if (_e1209 != 0f) {
                let _e1211 = d2_;
                let _e1214 = lampMore[1u];
                let _e1216 = attenuation;
                attenuation = (_e1216 * pow(max(_e1211, 0.0001f), _e1214));
            }
            let _e1218 = offset_14;
            param_364 = (_e1218 + 2i);
            let _e1220 = lightTexel_u0028_i1_u003b((&param_364));
            cone = _e1220;
            let _e1221 = offset_14;
            param_365 = (_e1221 + 3i);
            let _e1223 = lightTexel_u0028_i1_u003b((&param_365));
            settings_1 = _e1223;
            shadowSpread_1 = 1f;
            let _e1224 = spot_3;
            if _e1224 {
                let _e1225 = cone;
                let _e1227 = toward;
                angle_1 = dot(_e1225.xyz, -(_e1227));
                let _e1230 = angle_1;
                let _e1232 = cone[3u];
                if (_e1230 <= _e1232) {
                    continue;
                }
                let _e1235 = settings_1[0u];
                let _e1237 = cone[3u];
                if (_e1235 > _e1237) {
                    let _e1240 = cone[3u];
                    let _e1242 = settings_1[0u];
                    let _e1243 = angle_1;
                    let _e1245 = attenuation;
                    attenuation = (_e1245 * smoothstep(_e1240, _e1242, _e1243));
                }
                let _e1248 = cone[3u];
                let _e1250 = cone[3u];
                let _e1256 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1248 * _e1250)))) / max(0.001f, _e1256));
                let _e1259 = shadowSpread_1;
                if (_e1259 > 1f) {
                    let _e1261 = shadowSpread_1;
                    let _e1262 = angle_1;
                    shadowSpread_1 = max(1f, (_e1261 * _e1262));
                }
            }
            seen_1 = 1f;
            let _e1266 = settings_1[1u];
            if (_e1266 > 0.5f) {
                let _e1268 = d2_;
                let _e1271 = settings_1[1u];
                param_366 = _e1271;
                let _e1272 = spot_3;
                param_367 = _e1272;
                let _e1273 = source;
                param_368 = _e1273.xyz;
                let _e1275 = toward;
                param_369 = _e1275;
                param_370 = sqrt(_e1268);
                let _e1276 = shadowSpread_1;
                param_371 = _e1276;
                let _e1277 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371));
                seen_1 = _e1277;
            }
            phi_10223_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1280 = lampMore[3u];
                phi_10223_ = (_e1280 <= 0.5f);
            }
            let _e1283 = phi_10223_;
            if _e1283 {
                local_65 = 1f;
            } else {
                let _e1285 = lampMore[3u];
                let _e1288 = world_1;
                let _e1289 = smokeBall;
                let _e1293 = smokeBall[3u];
                let _e1294 = toward;
                let _e1297 = source;
                let _e1300 = i_10;
                param_372 = _e1300;
                param_373 = (i32(_e1285) - 1i);
                param_374 = (((_e1288 + _e1289.xyz) + (_e1294 * _e1293)) - _e1297.xyz);
                let _e1301 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_372), (&param_373), (&param_374));
                local_65 = _e1301;
            }
            let _e1302 = local_65;
            let _e1303 = seen_1;
            seen_1 = (_e1303 * _e1302);
            let _e1305 = seen_1;
            let _e1306 = attenuation;
            attenuation = (_e1306 * _e1305);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1308 = isArea;
            if _e1308 {
                let _e1309 = cone;
                let _e1311 = toward;
                if (dot(_e1309.xyz, _e1311) >= 0f) {
                    continue;
                }
                let _e1314 = delta_1;
                param_375 = _e1314;
                let _e1315 = areaSide_2;
                param_376 = _e1315.xyz;
                let _e1317 = areaRise_2;
                param_377 = _e1317.xyz;
                let _e1319 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_375), (&param_376), (&param_377));
                areaArriving = _e1319;
                let _e1320 = areaArriving;
                solidAngle_1 = length(_e1320);
                let _e1322 = solidAngle_1;
                if (_e1322 <= 0.000000001f) {
                    continue;
                }
                let _e1324 = areaArriving;
                let _e1325 = solidAngle_1;
                toward = (_e1324 / vec3(_e1325));
                let _e1328 = d2_;
                let _e1330 = solidAngle_1;
                let _e1333 = lampMore[2u];
                let _e1335 = attenuation;
                attenuation = (_e1335 * ((max(_e1328, 0.0001f) * _e1330) / _e1333));
                let _e1337 = n_22;
                let _e1338 = toward;
                areaUpright = dot(_e1337, _e1338);
                let _e1340 = litThrough;
                if !(_e1340) {
                    let _e1342 = solidAngle_1;
                    let _e1344 = areaUpright;
                    param_378 = _e1344;
                    param_379 = (_e1342 / 3.1415927f);
                    let _e1345 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_378), (&param_379));
                    areaRisen = _e1345;
                    let _e1346 = shadedBase;
                    param_380 = _e1346;
                    let _e1347 = metallic_5;
                    param_381 = _e1347;
                    let _e1348 = roughness_11;
                    param_382 = _e1348;
                    let _e1350 = settings_1[3u];
                    param_383 = _e1350;
                    let _e1351 = n_22;
                    param_384 = _e1351;
                    let _e1352 = v_13;
                    param_385 = _e1352;
                    let _e1353 = delta_1;
                    param_386 = _e1353;
                    let _e1354 = areaSide_2;
                    param_387 = _e1354.xyz;
                    let _e1356 = areaRise_2;
                    param_388 = _e1356.xyz;
                    let _e1358 = cone;
                    param_389 = _e1358.xyz;
                    let _e1360 = solidAngle_1;
                    param_390 = _e1360;
                    let _e1361 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
                    lampHighlight = _e1361;
                    let _e1362 = toward;
                    let _e1363 = n_22;
                    let _e1364 = areaUpright;
                    areaLeaning = (_e1362 - (_e1363 * _e1364));
                    let _e1367 = areaLeaning;
                    areaTilt = length(_e1367);
                    let _e1369 = areaTilt;
                    if (_e1369 > 0.00001f) {
                        let _e1371 = n_22;
                        let _e1372 = areaRisen;
                        let _e1374 = areaLeaning;
                        let _e1375 = areaRisen;
                        let _e1376 = areaRisen;
                        let _e1381 = areaTilt;
                        toward = ((_e1371 * _e1372) + (_e1374 * (sqrt(max(0f, (1f - (_e1375 * _e1376)))) / _e1381)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1386 = isStrand;
            if _e1386 {
                let _e1387 = shadedBase;
                param_391 = _e1387;
                let _e1388 = roughness_11;
                param_392 = _e1388;
                let _e1390 = settings_1[3u];
                param_393 = _e1390;
                let _e1391 = strand;
                param_394 = _e1391;
                let _e1392 = v_13;
                param_395 = _e1392;
                let _e1393 = toward;
                param_396 = _e1393;
                let _e1394 = seen_1;
                param_397 = _e1394;
                let _e1395 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397));
                reflected = _e1395;
            } else {
                let _e1396 = isSoft;
                if _e1396 {
                    let _e1397 = shadedBase;
                    param_398 = _e1397;
                    let _e1398 = roughness_11;
                    param_399 = _e1398;
                    let _e1400 = settings_1[3u];
                    param_400 = _e1400;
                    let _e1401 = scatter_2;
                    param_401 = _e1401;
                    let _e1402 = n_22;
                    param_402 = _e1402;
                    let _e1403 = smoothNormal_1;
                    param_403 = _e1403;
                    let _e1404 = v_13;
                    param_404 = _e1404;
                    let _e1405 = toward;
                    param_405 = _e1405;
                    let _e1406 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405));
                    let _e1407 = seen_1;
                    param_406 = _e1407;
                    let _e1408 = scatter_2;
                    param_407 = _e1408;
                    let _e1409 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_406), (&param_407));
                    let _e1410 = seen_1;
                    reflected = (_e1406 * (_e1409 / vec3(max(_e1410, 0.00001f))));
                } else {
                    let _e1415 = shadedBase;
                    param_408 = _e1415;
                    let _e1416 = metallic_5;
                    param_409 = _e1416;
                    let _e1417 = roughness_11;
                    param_410 = _e1417;
                    let _e1419 = settings_1[3u];
                    param_411 = _e1419;
                    let _e1420 = n_22;
                    param_412 = _e1420;
                    let _e1421 = v_13;
                    param_413 = _e1421;
                    let _e1422 = toward;
                    param_414 = _e1422;
                    let _e1423 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_408), (&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414));
                    reflected = _e1423;
                }
            }
            let _e1424 = lampHighlight;
            let _e1425 = reflected;
            reflected = (_e1425 + _e1424);
            let _e1427 = translucent;
            if _e1427 {
                let _e1428 = farBase;
                let _e1429 = n_22;
                let _e1430 = toward;
                let _e1436 = reflected;
                reflected = (_e1436 + (_e1428 * (0.96f * max(-(dot(_e1429, _e1430)), 0f))));
            }
            let _e1438 = reflected;
            let _e1439 = intensity_1;
            let _e1442 = attenuation;
            let _e1445 = direct_1;
            direct_1 = (_e1445 + ((_e1438 * _e1439.xyz) * (_e1442 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1447 = k_6;
            k_6 = (_e1447 + 1i);
        }
    }
    let _e1449 = isStrand;
    if _e1449 {
        let _e1450 = roughness_11;
        local_66 = max(_e1450, 0.8f);
    } else {
        let _e1452 = roughness_11;
        local_66 = _e1452;
    }
    let _e1453 = shadedBase;
    param_415 = _e1453;
    let _e1454 = metallic_5;
    param_416 = _e1454;
    let _e1455 = local_66;
    param_417 = _e1455;
    let _e1456 = ao_3;
    param_418 = _e1456;
    let _e1457 = n_22;
    param_419 = _e1457;
    let _e1458 = v_13;
    param_420 = _e1458;
    let _e1459 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421));
    let _e1460 = param_421;
    reflection_2 = _e1460;
    ambient_1 = _e1459;
    let _e1461 = translucent;
    if _e1461 {
        let _e1462 = n_22;
        let _e1464 = farBase;
        param_422 = _e1464;
        param_423 = 0f;
        param_424 = 1f;
        let _e1465 = ao_3;
        param_425 = _e1465;
        param_426 = -(_e1462);
        let _e1466 = v_13;
        param_427 = _e1466;
        let _e1467 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_422), (&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428));
        let _e1468 = param_428;
        mirrored = _e1468;
        behind_1 = _e1467;
        let _e1469 = behind_1;
        let _e1470 = mirrored;
        let _e1472 = ambient_1;
        ambient_1 = (_e1472 + (_e1469 - _e1470));
    }
    let _e1474 = shadedBase;
    param_429 = _e1474;
    let _e1475 = metallic_5;
    param_430 = _e1475;
    let _e1476 = ao_3;
    param_431 = _e1476;
    let _e1477 = n_22;
    param_432 = _e1477;
    let _e1478 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_429), (&param_430), (&param_431), (&param_432));
    flash_1 = _e1478;
    let _e1479 = debugView_u0028_();
    view_1 = _e1479;
    let _e1480 = view_1;
    if (_e1480 != 0i) {
        let _e1482 = direct_1;
        let _e1483 = flash_1;
        let _e1487 = unnamed.sun[3u];
        let _e1489 = ambient_1;
        let _e1490 = reflection_2;
        let _e1494 = unnamed.sun[3u];
        let _e1496 = reflection_2;
        let _e1499 = unnamed.sun[3u];
        let _e1501 = view_1;
        param_433 = _e1501;
        let _e1502 = base_9;
        param_434 = _e1502.xyz;
        let _e1504 = n_22;
        param_435 = _e1504;
        let _e1505 = roughness_11;
        param_436 = _e1505;
        param_437 = ((_e1482 + _e1483) * _e1487);
        param_438 = ((_e1489 - _e1490) * _e1494);
        param_439 = (_e1496 * _e1499);
        let _e1506 = shadow_3;
        param_440 = _e1506;
        let _e1507 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_433), (&param_434), (&param_435), (&param_436), (&param_437), (&param_438), (&param_439), (&param_440));
        return _e1507;
    }
    let _e1508 = flash_1;
    let _e1509 = ambient_1;
    ambient_1 = (_e1509 + _e1508);
    let _e1511 = direct_1;
    let _e1512 = ambient_1;
    let _e1514 = emission;
    param_441 = ((_e1511 + _e1512) + _e1514);
    let _e1516 = applyHaze_u0028_vf3_u003b((&param_441));
    let _e1519 = unnamed.sun[3u];
    radiance = (_e1516 * _e1519);
    let _e1521 = transmittedFraction;
    if (_e1521 > 0f) {
        let _e1523 = n_22;
        let _e1524 = v_13;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1523, _e1524), 0f, 1f)), 5f))));
        let _e1532 = n_22;
        param_442 = _e1532;
        let _e1533 = v_13;
        param_443 = _e1533;
        let _e1534 = roughness_11;
        param_444 = _e1534;
        let _e1535 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_442), (&param_443), (&param_444));
        let _e1536 = base_9;
        let _e1539 = transmittedFraction;
        let _e1540 = fresnelLoss;
        let _e1544 = radiance;
        radiance = (_e1544 + ((_e1535 * _e1536.xyz) * (_e1539 * (1f - _e1540))));
    }
    let _e1547 = surfaceMode[1u];
    if (_e1547 > 0.5f) {
        let _e1549 = radiance;
        let _e1552 = clamp(_e1549, vec3(0f), vec3(65504f));
        let _e1554 = base_9[3u];
        return vec4<f32>(_e1552.x, _e1552.y, _e1552.z, _e1554);
    }
    let _e1559 = radiance;
    param_445 = _e1559;
    let _e1560 = linearToSrgb_u0028_vf3_u003b((&param_445));
    let _e1562 = base_9[3u];
    return vec4<f32>(_e1560.x, _e1560.y, _e1560.z, _e1562);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e330 = gl_FragCoord_1;
    let _e333 = unnamed.pixelToNdc;
    let _e337 = unnamed.pixelToNdc;
    let _e339 = ((_e330.xy * _e333.xy) + _e337.zw);
    let _e342 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e339.x, _e339.y, 1f, _e342);
    let _e347 = unnamed.drawMaterial;
    let _e348 = _e347.xy;
    let _e350 = unnamed.drawTransmission;
    let _e351 = _e350.yz;
    surfaceMode = vec4<f32>(_e348.x, _e348.y, _e351.x, _e351.y);
    let _e358 = unnamed.drawFactors;
    let _e359 = _e358.xyz;
    let _e362 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e359.x, _e359.y, _e359.z, _e362);
    let _e367 = physicalColor_u0028_();
    pixel = _e367;
    let _e368 = debugView_u0028_();
    if (_e368 == 0i) {
        let _e370 = softEdge_u0028_();
        let _e372 = pixel[3u];
        pixel[3u] = (_e372 * _e370);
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
