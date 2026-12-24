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
var<private> shadowCoord_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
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

    let _e318 = screenPosition[3u];
    reach = _e318;
    let _e319 = reach;
    if (_e319 <= 0f) {
        return 1f;
    }
    let _e321 = screenPosition;
    let _e324 = screenPosition[2u];
    ndc = (_e321.xy / vec2(_e324));
    let _e327 = ndc;
    uv = ((_e327 * 0.5f) + vec2(0.5f));
    let _e332 = uv[1u];
    uv[1u] = (1f - _e332);
    let _e335 = uv;
    let _e336 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e335, 0f);
    d = _e336.x;
    let _e338 = d;
    if (_e338 >= 0.9999998f) {
        return 1f;
    }
    let _e341 = unnamed_1.cameraInverse;
    let _e342 = ndc;
    let _e343 = d;
    hit = (_e341 * vec4<f32>(_e342.x, _e342.y, _e343, 1f));
    let _e349 = hit[3u];
    let _e350 = hit;
    let _e353 = (_e350.xyz / vec3(_e349));
    hit[0u] = _e353.x;
    hit[1u] = _e353.y;
    hit[2u] = _e353.z;
    let _e360 = hit;
    let _e362 = world_1;
    behind = (_e360.xyz - _e362);
    let _e364 = behind;
    let _e365 = world_1;
    let _e367 = unnamed.camera;
    if (dot(_e364, (_e365 - _e367.xyz)) > 0f) {
        let _e372 = behind;
        local = length(_e372);
    } else {
        local = 0f;
    }
    let _e374 = local;
    gap = _e374;
    let _e375 = reach;
    let _e376 = gap;
    return smoothstep(0f, _e375, _e376);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e310 = mapRegion_1[3u];
    return ((i32(_e310) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e310 = (*c);
    (*c) = clamp(_e310, vec3(0f), vec3(1f));
    let _e314 = (*c);
    let _e319 = (*c);
    let _e321 = (*c);
    return select(((pow(_e314, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e319 * 12.92f), (_e321 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e310 = (*c_1);
    let _e316 = (*c_1);
    let _e319 = (*c_1);
    return select(pow(((_e310 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e316 / vec3(12.92f)), (_e319 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_7272_: bool;

    let _e324 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e324));
    let _e327 = gl_FragCoord_1;
    let _e329 = size;
    uv_1 = (_e327.xy / _e329);
    let _e332 = surfaceMode[3u];
    if (_e332 > 0f) {
        let _e334 = (*v);
        let _e336 = (*n);
        let _e338 = surfaceMode[2u];
        ray = refract(-(_e334), _e336, (1f / max(_e338, 1f)));
        let _e343 = unnamed_1.cameraViewProjection;
        let _e344 = world_1;
        entry = (_e343 * vec4<f32>(_e344.x, _e344.y, _e344.z, 1f));
        let _e351 = unnamed_1.cameraViewProjection;
        let _e352 = world_1;
        let _e353 = ray;
        let _e355 = surfaceMode[3u];
        let _e357 = (_e352 + (_e353 * _e355));
        exitClip = (_e351 * vec4<f32>(_e357.x, _e357.y, _e357.z, 1f));
        let _e364 = entry[3u];
        let _e365 = (_e364 > 0f);
        phi_7272_ = _e365;
        if _e365 {
            let _e367 = exitClip[3u];
            phi_7272_ = (_e367 > 0f);
        }
        let _e370 = phi_7272_;
        if _e370 {
            let _e371 = exitClip;
            let _e374 = exitClip[3u];
            let _e377 = entry;
            let _e380 = entry[3u];
            screenShift = (((_e371.xy / vec2(_e374)) - (_e377.xy / vec2(_e380))) * 0.5f);
            let _e386 = screenShift[1u];
            screenShift[1u] = -(_e386);
            let _e389 = screenShift;
            let _e390 = uv_1;
            uv_1 = (_e390 + _e389);
        }
    }
    let _e392 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e392));
    let _e397 = uv_1;
    let _e398 = size;
    let _e401 = limit;
    let _e403 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e397, (vec2(0.5f) / _e398), _e401));
    c_2 = _e403.xyz;
    let _e405 = (*roughness);
    let _e406 = (*roughness);
    let _e410 = size[1u];
    blurTexels = (((_e405 * _e406) * 0.02f) * _e410);
    let _e412 = blurTexels;
    if (_e412 >= 1f) {
        let _e414 = blurTexels;
        let _e415 = size;
        step_ = (vec2(_e414) / _e415);
        let _e418 = uv_1;
        let _e420 = step_[0u];
        let _e422 = step_[1u];
        let _e425 = size;
        let _e428 = limit;
        let _e430 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e418 + vec2<f32>(_e420, _e422)), (vec2(0.5f) / _e425), _e428));
        let _e432 = c_2;
        c_2 = (_e432 + _e430.xyz);
        let _e434 = uv_1;
        let _e436 = step_[0u];
        let _e439 = step_[1u];
        let _e442 = size;
        let _e445 = limit;
        let _e447 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e434 + vec2<f32>(-(_e436), _e439)), (vec2(0.5f) / _e442), _e445));
        let _e449 = c_2;
        c_2 = (_e449 + _e447.xyz);
        let _e451 = uv_1;
        let _e453 = step_[0u];
        let _e455 = step_[1u];
        let _e459 = size;
        let _e462 = limit;
        let _e464 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e451 + vec2<f32>(_e453, -(_e455))), (vec2(0.5f) / _e459), _e462));
        let _e466 = c_2;
        c_2 = (_e466 + _e464.xyz);
        let _e468 = uv_1;
        let _e469 = step_;
        let _e471 = size;
        let _e474 = limit;
        let _e476 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e468 - _e469), (vec2(0.5f) / _e471), _e474));
        let _e478 = c_2;
        c_2 = (_e478 + _e476.xyz);
        let _e480 = c_2;
        c_2 = (_e480 * 0.2f);
    }
    let _e483 = surfaceMode[1u];
    if (_e483 > 0.5f) {
        let _e485 = c_2;
        local_1 = _e485;
    } else {
        let _e486 = c_2;
        param = _e486;
        let _e487 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e487;
    }
    let _e488 = local_1;
    return _e488;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e312 = unnamed_1.hazeColors[1i];
    let _e314 = (*light);
    let _e317 = (*light);
    return (_e312.xyz * ((0.42f * pow(_e314, 38f)) + (0.29f * pow(_e317, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e313 = unnamed.sun;
    let _e316 = unnamed.sun;
    if (dot(_e313.xyz, _e316.xyz) > 0.00000000000000000001f) {
        let _e320 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e320, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e324 = local_2;
    away = _e324;
    let _e326 = unnamed.fog;
    let _e330 = unnamed_1.hazeColors[0i];
    let _e332 = away;
    return mix(_e326.xyz, _e330.xyz, vec3(_e332));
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

    let _e320 = unnamed.fog[3u];
    if (_e320 <= 0f) {
        let _e322 = (*c_3);
        return _e322;
    }
    let _e323 = world_1;
    let _e325 = unnamed.camera;
    path = (_e323 - _e325.xyz);
    let _e328 = path;
    dist = length(_e328);
    let _e330 = path;
    let _e331 = dist;
    let _e336 = unnamed.sun;
    light_2 = max(0f, dot((_e330 / vec3(max(_e331, 0.001f))), _e336.xyz));
    let _e342 = unnamed.fog[3u];
    let _e344 = dist;
    let _e349 = world_1[1u];
    air = (1f - exp(((-(_e342) * max(0f, (_e344 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e349 * 0.05f)), 0f, 1f))))));
    let _e358 = light_2;
    param_1 = _e358;
    let _e359 = hazeColor_u0028_f1_u003b((&param_1));
    let _e360 = light_2;
    param_2 = _e360;
    let _e361 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e359 + _e361);
    let _e363 = (*c_3);
    let _e364 = airColor;
    param_3 = _e364;
    let _e365 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e366 = air;
    return mix(_e363, _e365, vec3(_e366));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e313 = unnamed_1.bakedLight[0i];
    let _e316 = (*x);
    let _e317 = (*y);
    let _e320 = textureLoad(environmentMapTexture, (vec2<i32>(_e313.xy) + vec2<i32>(_e316, _e317)), 0i);
    return _e320;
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
    var phi_4245_: bool;
    var phi_4252_: bool;

    let _e332 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e332.xyz);
    phi_4245_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e339 = unnamed_1.bakedLight[0i][2u];
        phi_4245_ = (_e339 < 0.5f);
    }
    let _e342 = phi_4245_;
    phi_4252_ = _e342;
    if !(_e342) {
        let _e345 = count[0u];
        phi_4252_ = (_e345 < 1i);
    }
    let _e348 = phi_4252_;
    if _e348 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e349 = world_1;
    let _e352 = unnamed_1.bakedLight[1i];
    let _e357 = unnamed_1.bakedLight[2i];
    cell = ((_e349 - _e352.xyz) / _e357.xyz);
    let _e360 = count;
    last = vec3<f32>((_e360 - vec3(1i)));
    let _e364 = cell;
    let _e366 = cell;
    let _e367 = last;
    beyond = max(-(_e364), (_e366 - _e367));
    let _e371 = beyond[0u];
    let _e373 = beyond[1u];
    let _e375 = beyond[2u];
    if (max(_e371, max(_e373, _e375)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e379 = cell;
    let _e383 = last;
    at = vec3<i32>(clamp(floor((_e379 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e383));
    let _e389 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e389) / 8i);
    let _e393 = at[2u];
    let _e395 = count[1u];
    let _e398 = at[1u];
    let _e401 = count[0u];
    let _e404 = at[0u];
    index = ((((_e393 * _e395) + _e398) * _e401) + _e404);
    let _e406 = index;
    let _e407 = columns;
    x_1 = ((_e406 - (i32(floor((f32(_e406) / f32(_e407)))) * _e407)) * 8i);
    let _e419 = unnamed_1.bakedLight[1i][3u];
    let _e421 = index;
    let _e422 = columns;
    y_1 = (i32(_e419) + ((_e421 / _e422) * 9i));
    let _e426 = x_1;
    param_4 = (_e426 + 3i);
    let _e428 = y_1;
    param_5 = _e428;
    let _e429 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e429.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e432 = (*n_1);
    across = vec4<f32>(1f, _e432.x, _e432.y, _e432.z);
    let _e437 = x_1;
    param_6 = _e437;
    let _e438 = y_1;
    param_7 = _e438;
    let _e439 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e440 = across;
    let _e442 = x_1;
    param_8 = (_e442 + 1i);
    let _e444 = y_1;
    param_9 = _e444;
    let _e445 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e446 = across;
    let _e448 = x_1;
    param_10 = (_e448 + 2i);
    let _e450 = y_1;
    param_11 = _e450;
    let _e451 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e452 = across;
    light_3 = vec3<f32>(dot(_e439, _e440), dot(_e445, _e446), dot(_e451, _e452));
    let _e455 = light_3;
    let _e459 = unnamed_1.skyLight[1i];
    let _e464 = unnamed.sun[3u];
    param_12 = ((max(_e455, vec3<f32>(0f, 0f, 0f)) * _e459.xyz) * _e464);
    let _e466 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e466;
}

fn debugDraw_u0028_() -> i32 {
    let _e310 = mapRegion_1[3u];
    return (i32(_e310) >> u32(10i));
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
    let _e324 = (*view);
    if (_e324 == 1i) {
        let _e326 = (*base);
        param_13 = _e326;
        let _e327 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e327;
    } else {
        let _e328 = (*view);
        if (_e328 == 2i) {
            let _e330 = (*n_2);
            c_4 = clamp(((_e330 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e337 = (*view);
            if (_e337 == 3i) {
                let _e339 = (*roughness_1);
                c_4 = vec3(_e339);
            } else {
                let _e341 = (*view);
                if (_e341 == 4i) {
                    let _e343 = world_1;
                    let _e345 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e343, _e345.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e354 = (*view);
                    if (_e354 == 5i) {
                        let _e356 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e356 + 1i)) * 10368889u) & 16777215u);
                        let _e361 = id;
                        let _e365 = id;
                        let _e370 = id;
                        c_4 = (vec3<f32>(f32((_e361 >> u32(16i))), f32(((_e365 >> u32(8i)) & 255u)), f32((_e370 & 255u))) / vec3(255f));
                    } else {
                        let _e376 = (*view);
                        if (_e376 == 6i) {
                            let _e378 = (*direct);
                            param_14 = _e378;
                            let _e379 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e379;
                        } else {
                            let _e380 = (*view);
                            if (_e380 == 7i) {
                                let _e382 = (*indirect);
                                param_15 = _e382;
                                let _e383 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e383;
                            } else {
                                let _e384 = (*view);
                                if (_e384 == 8i) {
                                    let _e386 = (*reflection);
                                    param_16 = _e386;
                                    let _e387 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e387;
                                } else {
                                    let _e388 = (*view);
                                    if (_e388 == 9i) {
                                        let _e390 = (*shadow);
                                        c_4 = vec3(_e390);
                                    } else {
                                        let _e392 = (*view);
                                        if (_e392 == 12i) {
                                            let _e394 = (*n_2);
                                            param_17 = _e394;
                                            let _e395 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e395;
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
    let _e396 = c_4;
    return vec4<f32>(_e396.x, _e396.y, _e396.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e315 = unnamed_1.rainMap[2i][1u];
    side = i32(_e315);
    let _e317 = side;
    let _e319 = (*at_1);
    (*at_1) = (_e319 & vec2((_e317 - 1i)));
    let _e322 = (*layer);
    let _e323 = side;
    let _e329 = (*at_1)[0u];
    let _e334 = (*at_1)[1u];
    let _e336 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e322 * (_e323 >> u32(2i)))) + (_e329 >> u32(2i))), _e334), 0i);
    let _e338 = (*at_1)[0u];
    let _e339 = (_e338 & 3i);
    return select(select(select(_e336[0i], _e336[1i], (1i == _e339)), _e336[2i], (2i == _e339)), _e336[3i], (3i == _e339));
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
    var phi_2752_: bool;

    let _e330 = (*layer_1);
    if (_e330 == 0i) {
        let _e335 = unnamed_1.rainMap[2i][2u];
        local_3 = _e335;
    } else {
        let _e339 = unnamed_1.rainMap[2i][3u];
        local_3 = _e339;
    }
    let _e340 = local_3;
    if (_e340 < 0.5f) {
        return 0f;
    }
    let _e342 = (*layer_1);
    let _e345 = unnamed_1.rainMap[_e342];
    window = _e345;
    let _e346 = (*p);
    let _e348 = window;
    let _e351 = (*p)[1u];
    let _e357 = unnamed_1.rainMap[2i][0u];
    let _e360 = (*n_3);
    at_2 = ((((_e346.xz + (_e348.zw * _e351)) / vec2(_e357)) + (_e360.xz * 1.5f)) - vec2(0.5f));
    let _e367 = (*p)[1u];
    let _e371 = unnamed_1.rainMap[2i][0u];
    let _e374 = (*n_3)[1u];
    height = (_e367 + ((1.5f * _e371) * _e374));
    let _e377 = at_2;
    first = floor(_e377);
    let _e379 = first;
    let _e380 = window;
    inside = (_e379 - _e380.xy);
    let _e383 = inside;
    let _e385 = any((_e383 < vec2<f32>(0f, 0f)));
    phi_2752_ = _e385;
    if !(_e385) {
        let _e387 = inside;
        let _e391 = unnamed_1.rainMap[2i][1u];
        phi_2752_ = any((_e387 >= vec2((_e391 - 1f))));
    }
    let _e397 = phi_2752_;
    if _e397 {
        return 0f;
    }
    let _e398 = first;
    texel = vec2<i32>(_e398);
    let _e400 = at_2;
    let _e401 = first;
    f = (_e400 - _e401);
    let _e403 = texel;
    param_18 = _e403;
    let _e404 = (*layer_1);
    param_19 = _e404;
    let _e405 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e406 = texel;
    param_20 = (_e406 + vec2<i32>(1i, 0i));
    let _e408 = (*layer_1);
    param_21 = _e408;
    let _e409 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e410 = texel;
    param_22 = (_e410 + vec2<i32>(0i, 1i));
    let _e412 = (*layer_1);
    param_23 = _e412;
    let _e413 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e414 = texel;
    param_24 = (_e414 + vec2<i32>(1i, 1i));
    let _e416 = (*layer_1);
    param_25 = _e416;
    let _e417 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e405, _e409, _e413, _e417);
    let _e419 = above;
    let _e420 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e419 > vec4(_e420)));
    let _e425 = covered[0u];
    let _e427 = covered[1u];
    let _e429 = f[0u];
    let _e432 = covered[2u];
    let _e434 = covered[3u];
    let _e436 = f[0u];
    let _e439 = f[1u];
    return mix(mix(_e425, _e427, _e429), mix(_e432, _e434, _e436), _e439);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e313 = (*v_1);
    let _e314 = (*v_1);
    length2_ = dot(_e313, _e314);
    let _e316 = length2_;
    if (_e316 > 0.00000000000000000001f) {
        let _e318 = (*v_1);
        let _e319 = length2_;
        local_4 = (_e318 * inverseSqrt(_e319));
    } else {
        let _e322 = (*fallback);
        local_4 = _e322;
    }
    let _e323 = local_4;
    return _e323;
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

    let _e323 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e323);
    let _e327 = unnamed_1.weatherData[2i];
    let _e332 = unnamed_1.weatherData[3i][3u];
    slant = (_e327.xy / vec2(max(_e332, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e336 = i;
        if (_e336 < 8i) {
            let _e338 = i;
            let _e339 = count_1;
            if (_e338 >= _e339) {
                break;
            }
            let _e341 = i;
            let _e346 = unnamed_1.weatherData[(4i + (2i * _e341))];
            lo = _e346.xyz;
            let _e348 = i;
            let _e353 = unnamed_1.weatherData[(5i + (2i * _e348))];
            hi = _e353.xyz;
            let _e356 = lo[1u];
            let _e358 = (*p_1)[1u];
            h = (_e356 - _e358);
            let _e360 = h;
            if (_e360 < 0f) {
                continue;
            }
            let _e362 = (*p_1);
            let _e364 = slant;
            let _e365 = h;
            q = (_e362.xz - (_e364 * _e365));
            let _e369 = q[0u];
            let _e371 = lo[0u];
            let _e374 = hi[0u];
            let _e376 = q[0u];
            let _e380 = q[1u];
            let _e382 = lo[2u];
            let _e385 = hi[2u];
            let _e387 = q[1u];
            inside_1 = min(min((_e369 - _e371), (_e374 - _e376)), min((_e380 - _e382), (_e385 - _e387)));
            let _e391 = h;
            edge = (0.08f + (0.03f * _e391));
            let _e394 = cover;
            let _e395 = edge;
            let _e397 = edge;
            let _e398 = inside_1;
            cover = max(_e394, smoothstep(-(_e395), _e397, _e398));
            continue;
        } else {
            break;
        }
        continuing {
            let _e401 = i;
            i = (_e401 + 1i);
        }
    }
    let _e403 = cover;
    return _e403;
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

    let _e325 = unnamed_1.weatherData[1i][2u];
    flash = _e325;
    let _e326 = flash;
    if (NO_WEATHER || (_e326 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e329 = world_1;
    param_26 = _e329;
    let _e330 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e331 = surfaceNormal_1;
    param_27 = _e331;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e332 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e333 = world_1;
    param_29 = _e333;
    param_30 = _e332;
    param_31 = 0i;
    let _e334 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e330, _e334);
    let _e336 = cover_1;
    open = (1f - (0.75f * _e336));
    let _e339 = flash;
    let _e340 = open;
    let _e344 = unnamed_1.weatherData[3i];
    let _e347 = (*base_1);
    let _e349 = (*metallic);
    let _e352 = (*ao);
    let _e355 = (*n_4)[1u];
    return (((((_e344.xyz * (_e339 * _e340)) * _e347) * (1f - _e349)) * _e352) * (0.35f + (0.65f * max(_e355, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e311 = (*uv_2);
    let _e312 = (*pitch);
    let _e317 = (*pitch);
    return ((vec2(1f) + (_e311 * (_e312 - 2f))) / vec2(_e317));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3288_: bool;

    let _e311 = (*ray_1);
    a = abs(_e311);
    let _e314 = a[0u];
    let _e316 = a[1u];
    let _e317 = (_e314 >= _e316);
    phi_3288_ = _e317;
    if _e317 {
        let _e319 = a[0u];
        let _e321 = a[2u];
        phi_3288_ = (_e319 >= _e321);
    }
    let _e324 = phi_3288_;
    if _e324 {
        let _e326 = (*ray_1)[0u];
        return select(1i, 0i, (_e326 >= 0f));
    }
    let _e330 = a[1u];
    let _e332 = a[2u];
    if (_e330 >= _e332) {
        let _e335 = (*ray_1)[1u];
        return select(3i, 2i, (_e335 >= 0f));
    }
    let _e339 = (*ray_1)[2u];
    return select(5i, 4i, (_e339 >= 0f));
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

    let _e319 = (*d_1);
    param_32 = _e319;
    let _e320 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e320;
    let _e321 = face;
    if (_e321 < 2i) {
        let _e323 = face;
        if (_e323 == 0i) {
            let _e326 = (*d_1)[2u];
            local_5 = -(_e326);
        } else {
            let _e329 = (*d_1)[2u];
            local_5 = _e329;
        }
        let _e330 = local_5;
        let _e332 = (*d_1)[1u];
        let _e336 = (*d_1)[0u];
        st = (vec2<f32>(_e330, -(_e332)) / vec2(abs(_e336)));
    } else {
        let _e340 = face;
        if (_e340 < 4i) {
            let _e343 = (*d_1)[0u];
            let _e344 = face;
            if (_e344 == 2i) {
                let _e347 = (*d_1)[2u];
                local_6 = _e347;
            } else {
                let _e349 = (*d_1)[2u];
                local_6 = -(_e349);
            }
            let _e351 = local_6;
            let _e354 = (*d_1)[1u];
            st = (vec2<f32>(_e343, _e351) / vec2(abs(_e354)));
        } else {
            let _e358 = face;
            if (_e358 == 4i) {
                let _e361 = (*d_1)[0u];
                local_7 = _e361;
            } else {
                let _e363 = (*d_1)[0u];
                local_7 = -(_e363);
            }
            let _e365 = local_7;
            let _e367 = (*d_1)[1u];
            let _e371 = (*d_1)[2u];
            st = (vec2<f32>(_e365, -(_e367)) / vec2(abs(_e371)));
        }
    }
    let _e375 = face;
    let _e378 = st;
    param_33 = ((_e378 * 0.5f) + vec2(0.5f));
    let _e382 = (*pitch_1);
    param_34 = _e382;
    let _e383 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e375), 0f) + _e383);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e318 = unnamed_1.localLights[0i][2u];
    c_5 = _e318;
    let _e322 = unnamed_1.localLights[0i][3u];
    s = _e322;
    let _e323 = c_5;
    let _e325 = (*direction)[0u];
    let _e327 = s;
    let _e329 = (*direction)[2u];
    let _e333 = (*direction)[1u];
    let _e334 = s;
    let _e336 = (*direction)[0u];
    let _e338 = c_5;
    let _e340 = (*direction)[2u];
    param_35 = vec3<f32>(((_e323 * _e325) - (_e327 * _e329)), _e333, ((_e334 * _e336) + (_e338 * _e340)));
    let _e344 = (*pitch_2);
    param_36 = _e344;
    let _e345 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e345;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e312 = (*face_1);
    let _e313 = (*layer_2);
    let _e318 = (*grid);
    let _e320 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e312 + vec2<f32>(0f, (6f + (8f * _e313)))) / _e318), 0f);
    return _e320.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e316 = (*roughness_2);
    row = (_e316 * 5f);
    let _e318 = (*face_2);
    let _e319 = row;
    let _e321 = (*layer_3);
    lo_1 = (_e318 + vec2<f32>(0f, (floor(_e319) + (8f * _e321))));
    let _e326 = (*face_2);
    let _e327 = row;
    let _e329 = (*layer_3);
    hi_1 = (_e326 + vec2<f32>(0f, (ceil(_e327) + (8f * _e329))));
    let _e334 = lo_1;
    let _e335 = (*grid_1);
    let _e337 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e334 / _e335), 0f);
    let _e339 = hi_1;
    let _e340 = (*grid_1);
    let _e342 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e339 / _e340), 0f);
    let _e344 = row;
    return mix(_e337.xyz, _e342.xyz, vec3(fract(_e344)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e319 = (*i_1);
    let _e324 = unnamed_1.reflectionData[(4i + (2i * _e319))];
    center = _e324.xyz;
    let _e326 = (*i_1);
    let _e331 = unnamed_1.reflectionData[(5i + (2i * _e326))];
    extents = _e331.xyz;
    let _e333 = center;
    let _e334 = extents;
    let _e336 = (*p_2);
    low = ((_e333 - _e334) - _e336);
    let _e338 = center;
    let _e339 = extents;
    let _e341 = (*p_2);
    high = ((_e338 + _e339) - _e341);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e343 = axis;
        if (_e343 < 3i) {
            let _e345 = axis;
            let _e347 = (*r)[_e345];
            if (abs(_e347) >= 0.000001f) {
                let _e350 = t;
                let _e351 = axis;
                let _e353 = low[_e351];
                let _e354 = axis;
                let _e356 = (*r)[_e354];
                let _e358 = axis;
                let _e360 = high[_e358];
                let _e361 = axis;
                let _e363 = (*r)[_e361];
                t = min(_e350, max((_e353 / _e356), (_e360 / _e363)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e367 = axis;
            axis = (_e367 + 1i);
        }
    }
    let _e369 = t;
    if (_e369 < 100000000000000000000000000000f) {
        let _e371 = (*p_2);
        let _e372 = (*r);
        let _e373 = t;
        let _e377 = center;
        local_8 = ((_e371 + (_e372 * max(_e373, 0f))) - _e377);
    } else {
        let _e379 = (*r);
        local_8 = _e379;
    }
    let _e380 = local_8;
    return _e380;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e316 = (*i_2);
    let _e321 = unnamed_1.reflectionData[(4i + (2i * _e316))];
    shape = _e321;
    let _e322 = (*i_2);
    let _e327 = unnamed_1.reflectionData[(5i + (2i * _e322))];
    size_1 = _e327;
    let _e328 = size_1;
    let _e330 = (*p_3);
    let _e331 = shape;
    inside_2 = (_e328.xyz - abs((_e330 - _e331.xyz)));
    let _e337 = inside_2[0u];
    let _e339 = inside_2[1u];
    let _e341 = inside_2[2u];
    margin = min(_e337, min(_e339, _e341));
    let _e344 = margin;
    if (_e344 <= 0f) {
        return 0f;
    }
    let _e347 = shape[3u];
    if (_e347 > 0f) {
        let _e349 = margin;
        let _e351 = shape[3u];
        local_9 = min((_e349 / _e351), 1f);
    } else {
        local_9 = 1f;
    }
    let _e354 = local_9;
    return _e354;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e312 = (*d_2);
    a_1 = abs(_e312);
    let _e314 = (*d_2);
    let _e317 = a_1[0u];
    let _e319 = a_1[1u];
    let _e322 = a_1[2u];
    p_4 = (_e314.xy / vec2(((_e317 + _e319) + _e322)));
    let _e327 = (*d_2)[2u];
    if (_e327 < 0f) {
        let _e329 = p_4;
        let _e335 = p_4[0u];
        let _e339 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e329.yx)) * vec2<f32>(select(-1f, 1f, (_e335 >= 0f)), select(-1f, 1f, (_e339 >= 0f))));
    }
    let _e344 = p_4;
    return ((_e344 * 0.5f) + vec2(0.5f));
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

    let _e357 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e357.xyz);
    let _e361 = count_2[0u];
    if (_e361 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e365 = unnamed_1.bakedLight[2i];
    spacing = _e365.xyz;
    let _e367 = count_2;
    last_1 = vec3<f32>((_e367 - vec3(1i)));
    let _e371 = world_1;
    let _e374 = unnamed_1.bakedLight[1i];
    let _e377 = spacing;
    cell_1 = ((_e371 - _e374.xyz) / _e377);
    let _e379 = cell_1;
    let _e381 = cell_1;
    let _e382 = last_1;
    beyond_1 = max(max(-(_e379), (_e381 - _e382)), vec3<f32>(0f, 0f, 0f));
    let _e387 = beyond_1[0u];
    let _e389 = beyond_1[1u];
    let _e391 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e387, max(_e389, _e391)))), 1f);
    let _e397 = inside_3;
    if (_e397 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e400 = spacing[0u];
    let _e402 = spacing[1u];
    let _e404 = spacing[2u];
    nearest = min(_e400, min(_e402, _e404));
    let _e407 = world_1;
    let _e408 = (*n_5);
    let _e410 = (*v_2);
    let _e414 = nearest;
    from_ = (_e407 + ((((_e408 * 0.6f) + (_e410 * 0.4f)) * 0.25f) * _e414));
    let _e417 = cell_1;
    let _e419 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e417), vec3<f32>(0f, 0f, 0f), _e419));
    let _e422 = cell_1;
    let _e423 = low_1;
    part = clamp((_e422 - vec3<f32>(_e423)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e430 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e430) / 8i);
    let _e433 = (*n_5);
    across_1 = vec4<f32>(1f, _e433.x, _e433.y, _e433.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e438 = i_3;
        if (_e438 < 8i) {
            let _e440 = i_3;
            let _e442 = i_3;
            let _e446 = i_3;
            corner = vec3<i32>((_e440 & 1i), ((_e442 >> u32(1i)) & 1i), (_e446 >> u32(2i)));
            let _e450 = part;
            let _e453 = part;
            let _e454 = corner;
            share = mix((vec3(1f) - _e450), _e453, vec3<f32>(_e454));
            let _e458 = share[0u];
            let _e460 = share[1u];
            let _e463 = share[2u];
            weight = ((_e458 * _e460) * _e463);
            let _e465 = weight;
            if (_e465 < 0.0001f) {
                continue;
            }
            let _e467 = low_1;
            let _e468 = corner;
            let _e470 = count_2;
            at_3 = min((_e467 + _e468), (_e470 - vec3(1i)));
            let _e475 = at_3[2u];
            let _e477 = count_2[1u];
            let _e480 = at_3[1u];
            let _e483 = count_2[0u];
            let _e486 = at_3[0u];
            index_1 = ((((_e475 * _e477) + _e480) * _e483) + _e486);
            let _e488 = index_1;
            let _e489 = columns_1;
            x_2 = ((_e488 - (i32(floor((f32(_e488) / f32(_e489)))) * _e489)) * 8i);
            let _e501 = unnamed_1.bakedLight[1i][3u];
            let _e503 = index_1;
            let _e504 = columns_1;
            y_2 = (i32(_e501) + ((_e503 / _e504) * 9i));
            let _e510 = unnamed_1.bakedLight[1i];
            let _e512 = at_3;
            let _e514 = spacing;
            probe = (_e510.xyz + (vec3<f32>(_e512) * _e514));
            let _e517 = probe;
            let _e518 = world_1;
            param_37 = (_e517 - _e518);
            let _e520 = (*n_5);
            param_38 = _e520;
            let _e521 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e522 = (*n_5);
            facing = ((0.5f * dot(_e521, _e522)) + 0.5f);
            let _e526 = facing;
            let _e527 = facing;
            let _e530 = weight;
            weight = (_e530 * ((_e526 * _e527) + 0.05f));
            let _e532 = from_;
            let _e533 = probe;
            away_1 = (_e532 - _e533);
            let _e535 = away_1;
            range = length(_e535);
            let _e537 = x_2;
            let _e539 = y_2;
            let _e545 = away_1;
            param_39 = _e545;
            let _e546 = (*n_5);
            param_40 = _e546;
            let _e547 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e547;
            let _e548 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e537), f32((_e539 + 1i))) + vec2(1f)) + (_e548 * 6f));
            let _e553 = unnamed_1.bakedLight[0i];
            let _e555 = tile;
            let _e557 = textureDimensions(environmentMapTexture, 0i);
            let _e561 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e553.xy + _e555) / vec2<f32>(vec2<i32>(_e557))), 0f);
            moments = _e561.xy;
            let _e563 = range;
            let _e565 = moments[0u];
            if (_e563 > _e565) {
                let _e568 = moments[1u];
                let _e570 = moments[0u];
                let _e572 = moments[0u];
                variance = abs((_e568 - (_e570 * _e572)));
                let _e576 = range;
                let _e578 = moments[0u];
                past = (_e576 - _e578);
                let _e580 = variance;
                let _e581 = variance;
                let _e582 = past;
                let _e583 = past;
                seen = (_e580 / max((_e581 + (_e582 * _e583)), 0.00000001f));
                let _e588 = seen;
                let _e589 = seen;
                let _e591 = seen;
                let _e594 = weight;
                weight = (_e594 * max(((_e588 * _e589) * _e591), 0.0001f));
            }
            let _e596 = x_2;
            param_42 = (_e596 + 3i);
            let _e598 = y_2;
            param_43 = _e598;
            let _e599 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e599.x < 0.5f) {
                let _e602 = weight;
                weight = (_e602 * 0.001f);
            }
            let _e604 = weight;
            let _e605 = x_2;
            param_44 = _e605;
            let _e606 = y_2;
            param_45 = _e606;
            let _e607 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e608 = across_1;
            let _e610 = x_2;
            param_46 = (_e610 + 1i);
            let _e612 = y_2;
            param_47 = _e612;
            let _e613 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e614 = across_1;
            let _e616 = x_2;
            param_48 = (_e616 + 2i);
            let _e618 = y_2;
            param_49 = _e618;
            let _e619 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e620 = across_1;
            let _e625 = light_4;
            light_4 = (_e625 + (max(vec3<f32>(dot(_e607, _e608), dot(_e613, _e614), dot(_e619, _e620)), vec3<f32>(0f, 0f, 0f)) * _e604));
            let _e627 = weight;
            let _e628 = total;
            total = (_e628 + _e627);
            continue;
        } else {
            break;
        }
        continuing {
            let _e630 = i_3;
            i_3 = (_e630 + 1i);
        }
    }
    let _e632 = light_4;
    let _e633 = total;
    let _e636 = (_e632 / vec3(max(_e633, 0.000000000001f)));
    let _e637 = inside_3;
    return vec4<f32>(_e636.x, _e636.y, _e636.z, _e637);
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

    let _e323 = lightmapCoord_1[2u];
    chart = i32((_e323 + 0.5f));
    let _e329 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e329);
    let _e331 = chart;
    let _e332 = width;
    let _e343 = unnamed_1.bakedLight[2i][3u];
    let _e345 = chart;
    let _e346 = width;
    param_50 = (_e331 - (i32(floor((f32(_e331) / f32(_e332)))) * _e332));
    param_51 = (i32(_e343) + (_e345 / _e346));
    let _e349 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e349;
    let _e352 = unnamed_1.bakedLight[0i];
    let _e354 = place;
    let _e359 = lightmapCoord_1;
    let _e362 = place;
    at_4 = (((_e352.xy + _e354.xy) + vec2(0.5f)) + (clamp(_e359.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e362.zw - vec2(1f))));
    let _e368 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e368));
    let _e371 = at_4;
    let _e372 = size_2;
    let _e374 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e371 / _e372), 0f);
    light_5 = _e374.xyz;
    let _e376 = at_4;
    let _e380 = unnamed_1.bakedLight[0i][3u];
    let _e383 = size_2;
    let _e385 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e376 + vec2<f32>(0f, _e380)) / _e383), 0f);
    from_1 = _e385.xyz;
    let _e387 = from_1;
    let _e388 = surfaceNormal_1;
    param_52 = _e388;
    let _e389 = (*n_6);
    param_53 = _e389;
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e387, _e390), 0f));
    let _e394 = light_5;
    let _e395 = from_1;
    let _e396 = (*n_6);
    let _e399 = flatLight;
    return (_e394 * clamp(((1f + dot(_e395, _e396)) / _e399), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_6691_: bool;

    phi_6691_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e319 = unnamed_1.bakedLight[0i][2u];
        phi_6691_ = (_e319 < 0.5f);
    }
    let _e322 = phi_6691_;
    if _e322 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e325 = unnamed_1.skyLight[1i];
    let _e326 = _e325.xyz;
    let _e332 = lightmapCoord_1[2u];
    if (_e332 > -0.5f) {
        let _e334 = (*n_7);
        param_54 = _e334;
        let _e335 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e335.x, _e335.y, _e335.z, 1f);
    } else {
        let _e340 = (*n_7);
        param_55 = _e340;
        let _e341 = (*v_3);
        param_56 = _e341;
        let _e342 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e342;
    }
    let _e343 = local_10;
    return (vec4<f32>(_e326.x, _e326.y, _e326.z, 1f) * _e343);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6176_: bool;

    phi_6176_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e313 = unnamed_1.reflectionData[3i][0u];
        phi_6176_ = (_e313 < 0.5f);
    }
    let _e316 = phi_6176_;
    if _e316 {
        return 1f;
    }
    let _e317 = gl_FragCoord_1;
    let _e320 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e317.xy), 0i);
    return _e320.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e311 = (*ndc_1);
    uv_3 = ((_e311.xy * 0.5f) + vec2(0.5f));
    let _e317 = uv_3[1u];
    uv_3[1u] = (1f - _e317);
    let _e320 = uv_3;
    return _e320;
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
    var phi_5551_: bool;
    var phi_5558_: bool;
    var phi_5566_: bool;
    var phi_5573_: bool;
    var phi_5732_: bool;
    var phi_5753_: bool;

    let _e368 = unnamed_1.reflectionData[0i];
    settings = _e368;
    let _e371 = unnamed_1.reflectionData[1i];
    history = _e371;
    phi_5551_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e376 = unnamed_1.reflectionData[3i][1u];
        phi_5551_ = (_e376 < 0.5f);
    }
    let _e379 = phi_5551_;
    phi_5558_ = _e379;
    if !(_e379) {
        let _e382 = history[2u];
        phi_5558_ = (_e382 < 0.5f);
    }
    let _e385 = phi_5558_;
    phi_5566_ = _e385;
    if !(_e385) {
        let _e387 = (*roughness_3);
        let _e389 = history[0u];
        phi_5566_ = (_e387 >= _e389);
    }
    let _e392 = phi_5566_;
    phi_5573_ = _e392;
    if !(_e392) {
        let _e395 = settings[0u];
        phi_5573_ = (_e395 <= 0f);
    }
    let _e398 = phi_5573_;
    if _e398 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e399 = (*v_4);
    let _e401 = (*n_8);
    r_1 = reflect(-(_e399), _e401);
    let _e404 = history[0u];
    let _e407 = history[0u];
    let _e408 = (*roughness_3);
    let _e411 = r_1;
    let _e412 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e404), _e407, _e408)) * (1f - smoothstep(0.55f, 0.9f, dot(_e411, _e412))));
    let _e417 = fade;
    if (_e417 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e420 = settings[1u];
    reach_1 = _e420;
    let _e422 = settings[3u];
    thickness = _e422;
    let _e424 = settings[2u];
    steps = i32(_e424);
    let _e427 = unnamed.camera;
    let _e429 = world_1;
    eyeDistance = distance(_e427.xyz, _e429);
    let _e431 = world_1;
    let _e432 = (*n_8);
    let _e433 = eyeDistance;
    start = (_e431 + (_e432 * max(0.01f, (0.002f * _e433))));
    let _e440 = unnamed_1.reflectionMatrices[0i];
    let _e441 = start;
    origin = (_e440 * vec4<f32>(_e441.x, _e441.y, _e441.z, 1f));
    let _e449 = unnamed_1.reflectionMatrices[0i];
    let _e450 = r_1;
    along = (_e449 * vec4<f32>(_e450.x, _e450.y, _e450.z, 0f));
    let _e457 = history[1u];
    if (_e457 < 0f) {
        local_11 = 0f;
    } else {
        let _e459 = gl_FragCoord_1;
        let _e462 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e459.xy + vec2((5.588238f * _e462))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e470 = local_11;
    early = _e470;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e471 = k;
        if (_e471 <= 64i) {
            let _e473 = k;
            let _e474 = steps;
            if (_e473 > _e474) {
                break;
            }
            let _e476 = k;
            let _e478 = early;
            let _e480 = steps;
            f_1 = ((f32(_e476) - _e478) / f32(_e480));
            let _e483 = reach_1;
            let _e484 = f_1;
            let _e486 = f_1;
            t_1 = ((_e483 * _e484) * _e486);
            let _e488 = origin;
            let _e489 = along;
            let _e490 = t_1;
            clip = (_e488 + (_e489 * _e490));
            let _e494 = clip[3u];
            if (_e494 <= 0f) {
                break;
            }
            let _e496 = clip;
            let _e499 = clip[3u];
            ndc_2 = (_e496.xyz / vec3(_e499));
            let _e502 = ndc_2;
            let _e506 = any((abs(_e502.xy) > vec2<f32>(1f, 1f)));
            phi_5732_ = _e506;
            if !(_e506) {
                let _e509 = ndc_2[2u];
                phi_5732_ = (_e509 > 1f);
            }
            let _e512 = phi_5732_;
            if _e512 {
                break;
            }
            let _e513 = ndc_2;
            param_57 = _e513;
            let _e514 = historyUV_u0028_vf3_u003b((&param_57));
            let _e515 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e514, 0f);
            d_3 = _e515.x;
            let _e517 = d_3;
            let _e518 = (_e517 < 0.9999998f);
            phi_5753_ = _e518;
            if _e518 {
                let _e519 = d_3;
                let _e521 = ndc_2[2u];
                phi_5753_ = (_e519 < _e521);
            }
            let _e524 = phi_5753_;
            if _e524 {
                let _e527 = unnamed_1.reflectionMatrices[1i];
                let _e528 = ndc_2;
                let _e529 = _e528.xy;
                let _e530 = d_3;
                h_1 = (_e527 * vec4<f32>(_e529.x, _e529.y, _e530, 1f));
                let _e536 = unnamed.camera;
                let _e538 = start;
                let _e539 = r_1;
                let _e540 = t_1;
                let _e545 = unnamed.camera;
                let _e547 = h_1;
                let _e550 = h_1[3u];
                gap_1 = (distance(_e536.xyz, (_e538 + (_e539 * _e540))) - distance(_e545.xyz, (_e547.xyz / vec3(_e550))));
                let _e555 = gap_1;
                let _e556 = thickness;
                let _e557 = t_1;
                let _e558 = last_2;
                if (_e555 < (_e556 + (_e557 - _e558))) {
                    let _e562 = t_1;
                    found = _e562;
                    break;
                }
            }
            let _e563 = t_1;
            last_2 = _e563;
            continue;
        } else {
            break;
        }
        continuing {
            let _e564 = k;
            k = (_e564 + 1i);
        }
    }
    let _e566 = found;
    if (_e566 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e568 = last_2;
    lo_2 = _e568;
    let _e569 = found;
    hi_2 = _e569;
    k_1 = 0i;
    loop {
        let _e570 = k_1;
        if (_e570 < 6i) {
            let _e572 = lo_2;
            let _e573 = hi_2;
            mid = (0.5f * (_e572 + _e573));
            let _e576 = origin;
            let _e577 = along;
            let _e578 = mid;
            clip_1 = (_e576 + (_e577 * _e578));
            let _e581 = clip_1;
            let _e584 = clip_1[3u];
            ndc_3 = (_e581.xyz / vec3(_e584));
            let _e587 = ndc_3;
            param_58 = _e587;
            let _e588 = historyUV_u0028_vf3_u003b((&param_58));
            let _e589 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e588, 0f);
            d_4 = _e589.x;
            let _e591 = d_4;
            let _e593 = ndc_3[2u];
            if (_e591 < _e593) {
                let _e595 = mid;
                hi_2 = _e595;
            } else {
                let _e596 = mid;
                lo_2 = _e596;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e597 = k_1;
            k_1 = (_e597 + 1i);
        }
    }
    let _e599 = origin;
    let _e600 = along;
    let _e601 = hi_2;
    clip_2 = (_e599 + (_e600 * _e601));
    let _e604 = clip_2;
    let _e607 = clip_2[3u];
    ndc_4 = (_e604.xyz / vec3(_e607));
    let _e610 = ndc_4;
    param_59 = _e610;
    let _e611 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e611;
    let _e612 = uv_4;
    let _e613 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e612, 0f);
    d_5 = _e613.x;
    let _e615 = d_5;
    if (_e615 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e619 = unnamed_1.reflectionMatrices[1i];
    let _e620 = ndc_4;
    let _e621 = _e620.xy;
    let _e622 = d_5;
    h_2 = (_e619 * vec4<f32>(_e621.x, _e621.y, _e622, 1f));
    let _e627 = h_2;
    let _e630 = h_2[3u];
    hit_1 = (_e627.xyz / vec3(_e630));
    let _e635 = unnamed_1.reflectionMatrices[2i];
    let _e636 = hit_1;
    before = (_e635 * vec4<f32>(_e636.x, _e636.y, _e636.z, 1f));
    let _e643 = before[3u];
    if (_e643 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e645 = before;
    let _e648 = before[3u];
    previous = (_e645.xyz / vec3(_e648));
    let _e651 = previous;
    if any((abs(_e651.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e656 = previous;
    param_60 = _e656;
    let _e657 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e657;
    let _e658 = back;
    let _e659 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e658, 0f);
    pd = _e659.x;
    let _e661 = pd;
    if (_e661 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e665 = unnamed_1.reflectionMatrices[3i];
    let _e666 = previous;
    let _e667 = _e666.xy;
    let _e668 = pd;
    ph = (_e665 * vec4<f32>(_e667.x, _e667.y, _e668, 1f));
    let _e673 = thickness;
    let _e676 = unnamed.camera;
    let _e678 = hit_1;
    tolerance = max((0.5f * _e673), (0.02f * distance(_e676.xyz, _e678)));
    let _e682 = ph;
    let _e685 = ph[3u];
    let _e688 = hit_1;
    let _e690 = tolerance;
    if (distance((_e682.xyz / vec3(_e685)), _e688) > _e690) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e692 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e692));
    let _e695 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e695));
    let _e700 = back;
    let _e701 = size_3;
    let _e704 = limit_1;
    let _e706 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e700, (vec2(0.5f) / _e701), _e704), 0f);
    c_6 = _e706.xyz;
    let _e708 = (*roughness_3);
    let _e709 = (*roughness_3);
    let _e711 = hi_2;
    let _e714 = unnamed.camera;
    let _e716 = hit_1;
    spread = min((((_e708 * _e709) * _e711) / max(distance(_e714.xyz, _e716), 0.1f)), 0.05f);
    let _e721 = spread;
    let _e723 = size_3[1u];
    if ((_e721 * _e723) >= 1f) {
        let _e726 = spread;
        let _e728 = size_3[1u];
        let _e731 = size_3[0u];
        let _e733 = spread;
        o = vec2<f32>(((_e726 * _e728) / _e731), _e733);
        let _e735 = back;
        let _e736 = o;
        let _e738 = size_3;
        let _e741 = limit_1;
        let _e743 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e735 + _e736), (vec2(0.5f) / _e738), _e741), 0f);
        let _e745 = c_6;
        c_6 = (_e745 + _e743.xyz);
        let _e747 = back;
        let _e748 = o;
        let _e750 = size_3;
        let _e753 = limit_1;
        let _e755 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e747 - _e748), (vec2(0.5f) / _e750), _e753), 0f);
        let _e757 = c_6;
        c_6 = (_e757 + _e755.xyz);
        let _e759 = back;
        let _e761 = o[0u];
        let _e763 = o[1u];
        let _e767 = size_3;
        let _e770 = limit_1;
        let _e772 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e759 + vec2<f32>(_e761, -(_e763))), (vec2(0.5f) / _e767), _e770), 0f);
        let _e774 = c_6;
        c_6 = (_e774 + _e772.xyz);
        let _e776 = back;
        let _e778 = o[0u];
        let _e781 = o[1u];
        let _e784 = size_3;
        let _e787 = limit_1;
        let _e789 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e776 + vec2<f32>(-(_e778), _e781)), (vec2(0.5f) / _e784), _e787), 0f);
        let _e791 = c_6;
        c_6 = (_e791 + _e789.xyz);
        let _e793 = c_6;
        c_6 = (_e793 * 0.2f);
    }
    let _e796 = surfaceMode[1u];
    if (_e796 < 0.5f) {
        let _e798 = c_6;
        param_61 = _e798;
        let _e799 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e799;
    }
    let _e802 = unnamed.sun[3u];
    let _e804 = c_6;
    c_6 = (_e804 / vec3(max(_e802, 0.000001f)));
    let _e807 = uv_4;
    let _e808 = uv_4;
    let _e812 = back;
    let _e813 = back;
    edge_1 = min(min(_e807, (vec2(1f) - _e808)), min(_e812, (vec2(1f) - _e813)));
    let _e818 = fade;
    let _e820 = edge_1[0u];
    let _e822 = edge_1[1u];
    confidence = (_e818 * smoothstep(0f, 0.06f, min(_e820, _e822)));
    let _e826 = hi_2;
    let _e827 = reach_1;
    let _e831 = confidence;
    confidence = (_e831 * (1f - smoothstep(0.75f, 1f, (_e826 / _e827))));
    let _e833 = c_6;
    let _e834 = max(_e833, vec3<f32>(0f, 0f, 0f));
    let _e835 = confidence;
    let _e837 = settings[0u];
    return vec4<f32>(_e834.x, _e834.y, _e834.z, (_e835 * _e837));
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

    let _e379 = unnamed_1.localLights[0i][1u];
    intensity = _e379;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e380 = (*n_9);
    param_62 = _e380;
    let _e381 = (*v_5);
    param_63 = _e381;
    let _e382 = (*roughness_4);
    param_64 = _e382;
    let _e383 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e383;
    let _e384 = screenOcclusion_u0028_();
    let _e385 = (*ao_1);
    (*ao_1) = (_e385 * _e384);
    let _e387 = (*n_9);
    param_65 = _e387;
    let _e388 = (*v_5);
    param_66 = _e388;
    let _e389 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e389;
    let _e390 = intensity;
    if (_e390 < 0f) {
        let _e392 = baked;
        let _e395 = baked[3u];
        let _e398 = (*base_2);
        let _e400 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e392.xyz, vec3(_e395)) * _e398) * (1f - _e400));
        let _e404 = traced[3u];
        if (_e404 > 0f) {
            let _e406 = (*n_9);
            let _e407 = (*v_5);
            nv = clamp(dot(_e406, _e407), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e410 = (*roughness_4);
            let _e411 = c0_;
            let _e413 = c1_;
            q_1 = ((_e411 * _e410) + _e413);
            let _e416 = q_1[0u];
            let _e418 = q_1[0u];
            let _e420 = nv;
            let _e425 = q_1[0u];
            let _e428 = q_1[1u];
            a004_ = ((min((_e416 * _e418), exp2((-9.28f * _e420))) * _e425) + _e428);
            let _e430 = a004_;
            let _e432 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e430) + _e432.zw);
            let _e435 = traced;
            let _e438 = traced[3u];
            let _e440 = (*base_2);
            let _e441 = (*metallic_1);
            let _e445 = ab[0u];
            let _e448 = ab[1u];
            let _e452 = (*ao_1);
            (*reflection_1) = (((_e435.xyz * _e438) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e440, vec3(_e441)) * _e445) + vec3(_e448))) * _e452);
        }
        let _e454 = ambient;
        let _e455 = (*ao_1);
        let _e457 = (*reflection_1);
        return ((_e454 * _e455) + _e457);
    }
    let _e462 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e462, 1f);
    let _e464 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e464));
    let _e467 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e467).x) / 6f);
    let _e475 = unnamed_1.bakedLight[3i][3u];
    if (_e475 > 0f) {
        let _e480 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e480;
        let _e481 = textureDimensions(environmentMapTexture, 0i);
        let _e484 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e481)) / vec2(_e484));
    }
    let _e487 = (*v_5);
    let _e489 = (*n_9);
    r_2 = reflect(-(_e487), _e489);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e494 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e494);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e496 = i_4;
        if (_e496 < 4i) {
            let _e498 = i_4;
            let _e499 = probes;
            let _e501 = rest;
            if ((_e498 >= _e499) || (_e501 <= 0f)) {
                break;
            }
            let _e504 = i_4;
            param_67 = _e504;
            let _e505 = world_1;
            param_68 = _e505;
            let _e506 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e507 = rest;
            w = min(_e506, _e507);
            let _e509 = w;
            if (_e509 <= 0f) {
                continue;
            }
            let _e511 = w;
            let _e512 = i_4;
            let _e518 = unnamed_1.reflectionData[(5i + (2i * _e512))][3u];
            scale = (_e511 * _e518);
            let _e520 = scale;
            let _e521 = i_4;
            param_69 = _e521;
            let _e522 = world_1;
            param_70 = _e522;
            let _e523 = r_2;
            param_71 = _e523;
            let _e524 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e524;
            let _e525 = pitch_3;
            param_73 = _e525;
            let _e526 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e527 = i_4;
            param_74 = _e526;
            param_75 = f32((_e527 + 1i));
            let _e530 = (*roughness_4);
            param_76 = _e530;
            let _e531 = grid_2;
            param_77 = _e531;
            let _e532 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e534 = prefiltered;
            prefiltered = (_e534 + (_e532 * _e520));
            let _e536 = scale;
            let _e537 = (*n_9);
            param_78 = _e537;
            let _e538 = pitch_3;
            param_79 = _e538;
            let _e539 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e540 = i_4;
            param_80 = _e539;
            param_81 = f32((_e540 + 1i));
            let _e543 = grid_2;
            param_82 = _e543;
            let _e544 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e546 = irradianceOverPi;
            irradianceOverPi = (_e546 + (_e544 * _e536));
            let _e548 = w;
            let _e549 = rest;
            rest = (_e549 - _e548);
            continue;
        } else {
            break;
        }
        continuing {
            let _e551 = i_4;
            i_4 = (_e551 + 1i);
        }
    }
    let _e553 = rest;
    if (_e553 > 0f) {
        let _e555 = rest;
        let _e556 = intensity;
        let _e558 = r_2;
        param_83 = _e558;
        let _e559 = pitch_3;
        param_84 = _e559;
        let _e560 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e560;
        param_86 = 0f;
        let _e561 = (*roughness_4);
        param_87 = _e561;
        let _e562 = grid_2;
        param_88 = _e562;
        let _e563 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e565 = prefiltered;
        prefiltered = (_e565 + (_e563 * (_e555 * _e556)));
        let _e567 = rest;
        let _e568 = intensity;
        let _e570 = (*n_9);
        param_89 = _e570;
        let _e571 = pitch_3;
        param_90 = _e571;
        let _e572 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e572;
        param_92 = 0f;
        let _e573 = grid_2;
        param_93 = _e573;
        let _e574 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e576 = irradianceOverPi;
        irradianceOverPi = (_e576 + (_e574 * (_e567 * _e568)));
    }
    let _e579 = baked[3u];
    if (_e579 > 0f) {
        let _e581 = baked;
        let _e584 = irradianceOverPi;
        dark = min(1f, (dot(_e581.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e584, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e589 = dark;
        let _e591 = baked[3u];
        let _e593 = prefiltered;
        prefiltered = (_e593 * mix(1f, _e589, _e591));
        let _e595 = irradianceOverPi;
        let _e596 = baked;
        let _e599 = baked[3u];
        irradianceOverPi = mix(_e595, _e596.xyz, vec3(_e599));
    }
    let _e602 = prefiltered;
    let _e603 = traced;
    let _e606 = traced[3u];
    prefiltered = mix(_e602, _e603.xyz, vec3(_e606));
    let _e609 = (*n_9);
    let _e610 = (*v_5);
    let _e613 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e609, _e610), 0f, 1f), _e613);
    let _e615 = pitch_3;
    param_95 = _e615;
    let _e616 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e616;
    let _e617 = lut;
    let _e619 = grid_2;
    let _e621 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e617 + vec2<f32>(0f, 7f)) / _e619), 0f);
    ab_1 = _e621.xy;
    let _e623 = (*base_2);
    let _e624 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e623, vec3(_e624));
    let _e627 = f0_;
    let _e629 = ab_1[0u];
    let _e632 = ab_1[1u];
    f_2 = ((_e627 * _e629) + vec3(_e632));
    let _e635 = (*ao_1);
    let _e636 = prefiltered;
    let _e638 = f_2;
    (*reflection_1) = ((_e636 * _e635) * _e638);
    let _e640 = (*reflection_1);
    let _e641 = (*ao_1);
    let _e642 = irradianceOverPi;
    let _e644 = (*base_2);
    let _e646 = (*metallic_1);
    let _e649 = f_2;
    return (_e640 + ((((_e642 * _e641) * _e644) * (1f - _e646)) * (vec3(1f) - _e649)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e316 = (*areaShare);
    (*areaShare) = clamp(_e316, 0.000001f, 0.9999f);
    let _e318 = (*upright);
    let _e319 = (*upright);
    let _e321 = (*areaShare);
    if ((_e318 * _e319) > _e321) {
        let _e323 = (*upright);
        return max(_e323, 0f);
    }
    let _e325 = (*upright);
    let _e326 = (*upright);
    areaSlope = sqrt(max((1f - (_e325 * _e326)), 0.000001f));
    let _e331 = (*areaShare);
    areaCot = sqrt(((1f / _e331) - 1f));
    let _e335 = areaCot;
    let _e337 = (*upright);
    let _e339 = areaSlope;
    areaCut = clamp(((-(_e335) * _e337) / _e339), -1f, 1f);
    let _e342 = areaSlope;
    let _e343 = areaCut;
    let _e344 = areaCut;
    areaChord = (_e342 * sqrt((1f - (_e343 * _e344))));
    let _e349 = (*upright);
    let _e350 = areaCut;
    let _e353 = areaCot;
    let _e354 = areaChord;
    let _e357 = (*areaShare);
    let _e359 = areaChord;
    let _e360 = areaCot;
    areaSum = ((((_e349 * acos(_e350)) - (_e353 * _e354)) * _e357) + atan2(_e359, _e360));
    let _e363 = areaSum;
    let _e364 = (*areaShare);
    return max(0f, (_e363 / (3.1415927f * _e364)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_12: f32;

    let _e314 = (*a_2);
    let _e315 = (*b);
    areaPerp = cross(_e314, _e315);
    let _e317 = areaPerp;
    areaSine = length(_e317);
    let _e319 = areaPerp;
    let _e320 = areaSine;
    if (_e320 > 0.0001f) {
        let _e322 = areaSine;
        let _e323 = (*a_2);
        let _e324 = (*b);
        let _e327 = areaSine;
        local_12 = (atan2(_e322, dot(_e323, _e324)) / _e327);
    } else {
        local_12 = 1f;
    }
    let _e329 = local_12;
    return (_e319 * _e329);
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

    let _e326 = (*areaCenter);
    let _e327 = (*areaSide);
    let _e329 = (*areaRise);
    a_3 = normalize(((_e326 - _e327) - _e329));
    let _e332 = (*areaCenter);
    let _e333 = (*areaSide);
    let _e335 = (*areaRise);
    b_1 = normalize(((_e332 + _e333) - _e335));
    let _e338 = (*areaCenter);
    let _e339 = (*areaSide);
    let _e341 = (*areaRise);
    c_7 = normalize(((_e338 + _e339) + _e341));
    let _e344 = (*areaCenter);
    let _e345 = (*areaSide);
    let _e347 = (*areaRise);
    d_6 = normalize(((_e344 - _e345) + _e347));
    let _e350 = a_3;
    param_96 = _e350;
    let _e351 = b_1;
    param_97 = _e351;
    let _e352 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    let _e353 = b_1;
    param_98 = _e353;
    let _e354 = c_7;
    param_99 = _e354;
    let _e355 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    let _e357 = c_7;
    param_100 = _e357;
    let _e358 = d_6;
    param_101 = _e358;
    let _e359 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    let _e361 = d_6;
    param_102 = _e361;
    let _e362 = a_3;
    param_103 = _e362;
    let _e363 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    total_1 = ((((_e352 + _e355) + _e359) + _e363) * 0.5f);
    let _e366 = total_1;
    let _e367 = (*areaCenter);
    if (dot(_e366, _e367) < 0f) {
        let _e370 = total_1;
        local_13 = -(_e370);
    } else {
        let _e372 = total_1;
        local_13 = _e372;
    }
    let _e373 = local_13;
    return _e373;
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

    let _e362 = (*v_6);
    let _e364 = (*n_10);
    areaMirror = reflect(-(_e362), _e364);
    let _e366 = areaMirror;
    let _e367 = (*areaFacing);
    slant_1 = dot(_e366, _e367);
    let _e369 = (*areaCenter_1);
    let _e370 = (*areaFacing);
    areaAhead = dot(_e369, _e370);
    let _e372 = slant_1;
    if (_e372 < -0.0001f) {
        let _e374 = areaAhead;
        let _e375 = slant_1;
        local_14 = (_e374 / _e375);
    } else {
        let _e377 = (*areaCenter_1);
        local_14 = (10000f * length(_e377));
    }
    let _e380 = local_14;
    reach_2 = _e380;
    let _e381 = areaMirror;
    let _e382 = reach_2;
    let _e384 = (*areaCenter_1);
    areaPoint = ((_e381 * _e382) - _e384);
    let _e386 = (*areaCenter_1);
    let _e387 = (*areaSide_1);
    let _e388 = areaPoint;
    let _e389 = (*areaSide_1);
    let _e391 = (*areaSide_1);
    let _e392 = (*areaSide_1);
    let _e398 = (*areaRise_1);
    let _e399 = areaPoint;
    let _e400 = (*areaRise_1);
    let _e402 = (*areaRise_1);
    let _e403 = (*areaRise_1);
    nearest_1 = ((_e386 + (_e387 * clamp((dot(_e388, _e389) / dot(_e391, _e392)), -1f, 1f))) + (_e398 * clamp((dot(_e399, _e400) / dot(_e402, _e403)), -1f, 1f)));
    let _e409 = nearest_1;
    l = normalize(_e409);
    let _e411 = (*v_6);
    let _e412 = l;
    param_104 = (_e411 + _e412);
    let _e414 = (*n_10);
    param_105 = _e414;
    let _e415 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    h_3 = _e415;
    let _e416 = (*n_10);
    let _e417 = l;
    nl = clamp(dot(_e416, _e417), 0f, 1f);
    let _e420 = (*n_10);
    let _e421 = (*v_6);
    nv_1 = clamp(dot(_e420, _e421), 0f, 1f);
    let _e424 = (*n_10);
    let _e425 = h_3;
    nh = clamp(dot(_e424, _e425), 0f, 1f);
    let _e428 = (*v_6);
    let _e429 = h_3;
    vh = clamp(dot(_e428, _e429), 0f, 1f);
    let _e432 = (*roughness_5);
    let _e433 = (*roughness_5);
    let _e435 = (*roughness_5);
    let _e437 = (*roughness_5);
    a2_ = (((_e432 * _e433) * _e435) * _e437);
    let _e439 = nh;
    let _e440 = nh;
    let _e443 = a2_;
    let _e444 = nh;
    let _e446 = nh;
    f_3 = ((1f - (_e439 * _e440)) + ((_e443 * _e444) * _e446));
    let _e449 = nl;
    let _e450 = nv_1;
    let _e451 = nv_1;
    let _e453 = a2_;
    let _e456 = a2_;
    let _e460 = nv_1;
    let _e461 = nl;
    let _e462 = nl;
    let _e464 = a2_;
    let _e467 = a2_;
    smith = ((_e449 * sqrt((((_e450 * _e451) * (1f - _e453)) + _e456))) + (_e460 * sqrt((((_e461 * _e462) * (1f - _e464)) + _e467))));
    let _e472 = smith;
    if (_e472 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e474 = a2_;
    let _e475 = f_3;
    let _e477 = f_3;
    let _e480 = smith;
    let _e483 = nl;
    areaLobe = (((_e474 / ((3.1415927f * _e475) * _e477)) * (0.5f / _e480)) * _e483);
    let _e485 = areaLobe;
    let _e486 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e485 * _e486), 50f))));
    let _e492 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e492);
    let _e494 = areaRough;
    if (_e494 < 1f) {
        let _e496 = (*v_6);
        let _e497 = (*n_10);
        let _e500 = (*n_10)[0u];
        if (abs(_e500) < 0.9f) {
            let _e503 = (*n_10);
            local_15 = normalize(cross(_e503, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e506 = (*n_10);
            local_15 = normalize(cross(_e506, vec3<f32>(0f, 1f, 0f)));
        }
        param_106 = cross(_e496, _e497);
        let _e509 = local_15;
        param_107 = _e509;
        let _e510 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
        areaAcross = _e510;
        let _e511 = (*roughness_5);
        let _e513 = (*roughness_5);
        areaWide = ((2f * _e511) * _e513);
        let _e515 = areaWide;
        let _e516 = nv_1;
        areaNarrow = (_e515 * max(_e516, 0.05f));
        let _e519 = areaAcross;
        let _e520 = areaWide;
        let _e522 = (_e519 / vec3(_e520));
        let _e523 = areaAcross;
        let _e524 = areaMirror;
        let _e526 = areaNarrow;
        let _e528 = (cross(_e523, _e524) / vec3(_e526));
        let _e529 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e522.x, _e522.y, _e522.z), vec3<f32>(_e528.x, _e528.y, _e528.z), vec3<f32>(_e529.x, _e529.y, _e529.z)));
        let _e544 = areaSqueeze;
        let _e545 = (*areaCenter_1);
        let _e547 = areaSqueeze;
        let _e548 = (*areaSide_1);
        let _e550 = areaSqueeze;
        let _e551 = (*areaRise_1);
        param_108 = (_e544 * _e545);
        param_109 = (_e547 * _e548);
        param_110 = (_e550 * _e551);
        let _e553 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_108), (&param_109), (&param_110));
        areaGathered = _e553;
        let _e554 = areaGathered;
        areaShare_1 = length(_e554);
        let _e556 = areaSqueeze;
        let _e557 = l;
        areaToward = (_e556 * _e557);
        let _e559 = areaToward;
        let _e560 = areaToward;
        areaSpread = dot(_e559, _e560);
        let _e563 = areaToward[2u];
        let _e565 = areaWide;
        let _e567 = areaNarrow;
        let _e569 = areaSpread;
        let _e571 = areaSpread;
        areaDensity = (max(_e563, 0f) / ((((3.1415927f * _e565) * _e567) * _e569) * _e571));
        let _e574 = areaShare_1;
        if (_e574 > 0.000000001f) {
            let _e576 = areaShare_1;
            let _e579 = areaGathered[2u];
            let _e580 = areaShare_1;
            let _e582 = areaShare_1;
            param_111 = (_e579 / _e580);
            param_112 = (_e582 / 3.1415927f);
            let _e584 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
            let _e586 = areaLobe;
            let _e587 = areaDensity;
            local_16 = (((_e576 / 3.1415927f) * _e584) * min((_e586 / max(_e587, 0.000000001f)), 1.5f));
        } else {
            local_16 = 0f;
        }
        let _e592 = local_16;
        areaInLobe = _e592;
        let _e593 = areaInLobe;
        let _e594 = areaFilled;
        let _e595 = areaRough;
        areaFilled = mix(_e593, _e594, _e595);
    }
    let _e597 = vh;
    schlick = pow((1f - _e597), 5f);
    let _e600 = schlick;
    let _e604 = (*base_3);
    let _e605 = schlick;
    let _e608 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e600))), mix(_e604, vec3<f32>(1f, 1f, 1f), vec3(_e605)), vec3(_e608));
    let _e611 = areaFresnel;
    let _e612 = (*highlight);
    let _e613 = areaFilled;
    let _e616 = (*solidAngle);
    return (_e611 * (((_e612 * _e613) * 3.1415927f) / max(_e616, 0.000000001f)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_17: f32;

    let _e311 = (*gap_2);
    if (_e311 <= 0f) {
        local_17 = 1f;
    } else {
        let _e313 = (*gap_2);
        let _e315 = lightDepth;
        local_17 = exp((-(_e313) / max(_e315, 0.000001f)));
    }
    let _e319 = local_17;
    return _e319;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e309 = lightDepth;
    return (_e309 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e310 = (*index_2);
    let _e312 = (*index_2);
    let _e316 = textureLoad(localLightDataTexture, vec2<i32>((_e310 & 255i), (_e312 >> u32(8i))), 0i);
    return _e316;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_113: i32;
    var param_114: i32;
    var param_115: i32;
    var param_116: i32;

    let _e318 = unnamed_1.localLights[0i][0u];
    let _e321 = (*tile_1);
    at_5 = ((4i * i32(_e318)) + (4i * _e321));
    let _e324 = at_5;
    param_113 = _e324;
    let _e325 = lightTexel_u0028_i1_u003b((&param_113));
    let _e326 = at_5;
    param_114 = (_e326 + 1i);
    let _e328 = lightTexel_u0028_i1_u003b((&param_114));
    let _e329 = at_5;
    param_115 = (_e329 + 2i);
    let _e331 = lightTexel_u0028_i1_u003b((&param_115));
    let _e332 = at_5;
    param_116 = (_e332 + 3i);
    let _e334 = lightTexel_u0028_i1_u003b((&param_116));
    return mat4x4<f32>(vec4<f32>(_e325.x, _e325.y, _e325.z, _e325.w), vec4<f32>(_e328.x, _e328.y, _e328.z, _e328.w), vec4<f32>(_e331.x, _e331.y, _e331.z, _e331.w), vec4<f32>(_e334.x, _e334.y, _e334.z, _e334.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_18: i32;
    var param_119: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_120: i32;
    var p_5: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_4: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_121: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_1: f32;
    var gap_3: vec4<f32>;
    var a_4: f32;
    var param_122: f32;
    var b_2: f32;
    var param_123: f32;
    var c_8: f32;
    var param_124: f32;
    var d_7: f32;
    var param_125: f32;
    var phi_3507_: bool;
    var phi_3518_: bool;

    let _e358 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e358));
    let _e362 = size_4[0u];
    tile_2 = vec2((_e362 / 6f));
    let _e365 = (*setting);
    slot = (i32(_e365) - 1i);
    let _e369 = size_4[1u];
    let _e371 = tile_2[1u];
    rows = i32(((_e369 / _e371) + 0.5f));
    let _e375 = (*distanceToLight);
    let _e378 = tile_2[0u];
    footprint = ((2f * _e375) / _e378);
    let _e380 = (*shadowSpread);
    let _e381 = footprint;
    footprint = (_e381 * _e380);
    let _e383 = surfaceNormal_1;
    param_117 = _e383;
    param_118 = vec3<f32>(0f, 1f, 0f);
    let _e384 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_117), (&param_118));
    normal = _e384;
    let _e385 = normal;
    let _e386 = (*l_1);
    nl_1 = dot(_e385, _e386);
    let _e388 = nl_1;
    if (_e388 < 0f) {
        let _e390 = normal;
        normal = -(_e390);
    }
    let _e392 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e392 > 1f));
    let _e395 = world_1;
    let _e396 = shadowOffset;
    let _e398 = footprint;
    let _e399 = normal;
    let _e400 = nl_1;
    let _e401 = nl_1;
    let _e407 = towardLight;
    let _e408 = (*l_1);
    receiver = ((_e395 + _e396) + (((_e399 * sqrt(max(0f, (1f - (_e400 * _e401))))) + (_e408 * _e407)) * _e398));
    let _e413 = (*spot);
    if _e413 {
        local_18 = 0i;
    } else {
        let _e414 = receiver;
        let _e415 = (*position);
        param_119 = (_e414 - _e415);
        let _e417 = pointFace_u0028_vf3_u003b((&param_119));
        local_18 = _e417;
    }
    let _e418 = local_18;
    face_3 = _e418;
    let _e419 = slot;
    let _e420 = rows;
    let _e422 = face_3;
    let _e424 = slot;
    let _e425 = rows;
    cell_2 = vec2<i32>(((_e419 / _e420) + _e422), (_e424 - (i32(floor((f32(_e424) / f32(_e425)))) * _e425)));
    let _e435 = cell_2[1u];
    let _e438 = cell_2[0u];
    param_120 = ((6i * _e435) + _e438);
    let _e440 = localShadowMatrix_u0028_i1_u003b((&param_120));
    let _e441 = receiver;
    clip_3 = (_e440 * vec4<f32>(_e441.x, _e441.y, _e441.z, 1f));
    let _e448 = clip_3[3u];
    if (_e448 <= 0f) {
        return 1f;
    }
    let _e450 = clip_3;
    let _e453 = clip_3[3u];
    p_5 = (_e450.xyz / vec3(_e453));
    let _e457 = p_5[2u];
    let _e458 = (_e457 < 0f);
    phi_3507_ = _e458;
    if !(_e458) {
        let _e461 = p_5[2u];
        phi_3507_ = (_e461 > 1f);
    }
    let _e464 = phi_3507_;
    phi_3518_ = _e464;
    if !(_e464) {
        let _e466 = p_5;
        phi_3518_ = any((abs(_e466.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e472 = phi_3518_;
    if _e472 {
        return 1f;
    }
    let _e473 = p_5;
    uv_5 = ((_e473.xy * 0.5f) + vec2(0.5f));
    let _e479 = uv_5[1u];
    uv_5[1u] = (1f - _e479);
    let _e482 = uv_5;
    let _e483 = tile_2;
    texel_1 = ((_e482 * _e483) - vec2(0.5f));
    let _e487 = texel_1;
    first_1 = (floor(_e487) + vec2(0.5f));
    let _e491 = tile_2;
    let _e492 = cell_2;
    origin_1 = (_e491 * vec2<f32>(_e492));
    let _e495 = origin_1;
    let _e496 = first_1;
    let _e497 = tile_2;
    let _e502 = size_4;
    lo_3 = ((_e495 + clamp(_e496, vec2<f32>(0.5f, 0.5f), (_e497 - vec2(0.5f)))) / _e502);
    let _e504 = origin_1;
    let _e505 = first_1;
    let _e508 = tile_2;
    let _e513 = size_4;
    hi_3 = ((_e504 + clamp((_e505 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e508 - vec2(0.5f)))) / _e513);
    let _e515 = texel_1;
    f_4 = fract(_e515);
    let _e518 = p_5[2u];
    z = (_e518 - 0.0000005f);
    let _e520 = lo_3;
    let _e521 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e520, 0f);
    let _e524 = hi_3[0u];
    let _e526 = lo_3[1u];
    let _e528 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e524, _e526), 0f);
    let _e531 = lo_3[0u];
    let _e533 = hi_3[1u];
    let _e535 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e531, _e533), 0f);
    let _e537 = hi_3;
    let _e538 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e537, 0f);
    storedDepth = vec4<f32>(_e521.x, _e528.x, _e535.x, _e538.x);
    let _e541 = entersSurface_u0028_();
    lightEnters = _e541;
    let _e542 = lightEnters;
    if _e542 {
        let _e544 = cell_2[1u];
        let _e547 = cell_2[0u];
        param_121 = ((6i * _e544) + _e547);
        let _e549 = localShadowMatrix_u0028_i1_u003b((&param_121));
        m = _e549;
        let _e552 = m[0][2u];
        let _e555 = m[1][2u];
        let _e558 = m[2][2u];
        alongZ = vec3<f32>(_e552, _e555, _e558);
        let _e562 = m[0][3u];
        let _e565 = m[1][3u];
        let _e568 = m[2][3u];
        alongW = vec3<f32>(_e562, _e565, _e568);
        let _e570 = alongZ;
        let _e571 = alongW;
        let _e573 = alongW;
        let _e574 = alongW;
        slope = (dot(_e570, _e571) / dot(_e573, _e574));
        let _e579 = m[3][2u];
        let _e580 = slope;
        let _e583 = m[3][3u];
        start_1 = (_e579 - (_e580 * _e583));
        let _e587 = clip_3[3u];
        let _e588 = start_1;
        let _e589 = storedDepth;
        let _e590 = slope;
        gap_3 = (vec4(_e587) - (vec4(_e588) / min((_e589 - vec4(_e590)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e599 = gap_3[0u];
        param_122 = _e599;
        let _e600 = pastOccluder_u0028_f1_u003b((&param_122));
        a_4 = _e600;
        let _e602 = gap_3[1u];
        param_123 = _e602;
        let _e603 = pastOccluder_u0028_f1_u003b((&param_123));
        b_2 = _e603;
        let _e605 = gap_3[2u];
        param_124 = _e605;
        let _e606 = pastOccluder_u0028_f1_u003b((&param_124));
        c_8 = _e606;
        let _e608 = gap_3[3u];
        param_125 = _e608;
        let _e609 = pastOccluder_u0028_f1_u003b((&param_125));
        d_7 = _e609;
    } else {
        let _e610 = z;
        let _e612 = storedDepth[0u];
        a_4 = step(_e610, _e612);
        let _e614 = z;
        let _e616 = storedDepth[1u];
        b_2 = step(_e614, _e616);
        let _e618 = z;
        let _e620 = storedDepth[2u];
        c_8 = step(_e618, _e620);
        let _e622 = z;
        let _e624 = storedDepth[3u];
        d_7 = step(_e622, _e624);
    }
    let _e626 = a_4;
    let _e627 = b_2;
    let _e629 = f_4[0u];
    let _e631 = c_8;
    let _e632 = d_7;
    let _e634 = f_4[0u];
    let _e637 = f_4[1u];
    let _e639 = (*setting);
    return mix(mix(mix(_e626, _e627, _e629), mix(_e631, _e632, _e634), _e637), 1f, fract(_e639));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_5: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_19: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e333 = (*v_7);
    let _e334 = (*l_2);
    param_126 = (_e333 + _e334);
    let _e336 = (*n_11);
    param_127 = _e336;
    let _e337 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    h_4 = _e337;
    let _e338 = (*n_11);
    let _e339 = (*l_2);
    nl_2 = clamp(dot(_e338, _e339), 0f, 1f);
    let _e342 = (*n_11);
    let _e343 = (*v_7);
    nv_2 = clamp(dot(_e342, _e343), 0f, 1f);
    let _e346 = (*n_11);
    let _e347 = h_4;
    nh_1 = clamp(dot(_e346, _e347), 0f, 1f);
    let _e350 = (*v_7);
    let _e351 = h_4;
    vh_1 = clamp(dot(_e350, _e351), 0f, 1f);
    let _e354 = (*roughness_6);
    let _e355 = (*roughness_6);
    alpha = (_e354 * _e355);
    let _e357 = alpha;
    let _e358 = alpha;
    a2_1 = (_e357 * _e358);
    let _e360 = nh_1;
    let _e361 = nh_1;
    let _e364 = a2_1;
    let _e365 = nh_1;
    let _e367 = nh_1;
    f_5 = ((1f - (_e360 * _e361)) + ((_e364 * _e365) * _e367));
    let _e370 = a2_1;
    let _e371 = f_5;
    let _e373 = f_5;
    distribution = (_e370 / ((3.1415927f * _e371) * _e373));
    let _e376 = nl_2;
    let _e377 = nv_2;
    let _e378 = nv_2;
    let _e380 = a2_1;
    let _e383 = a2_1;
    let _e387 = nv_2;
    let _e388 = nl_2;
    let _e389 = nl_2;
    let _e391 = a2_1;
    let _e394 = a2_1;
    smith_1 = ((_e376 * sqrt((((_e377 * _e378) * (1f - _e380)) + _e383))) + (_e387 * sqrt((((_e388 * _e389) * (1f - _e391)) + _e394))));
    let _e399 = smith_1;
    if (_e399 > 0f) {
        let _e401 = (*highlight_1);
        let _e402 = distribution;
        let _e404 = smith_1;
        local_19 = ((_e401 * _e402) * (0.5f / _e404));
    } else {
        local_19 = 0f;
    }
    let _e407 = local_19;
    specular = _e407;
    let _e408 = vh_1;
    schlick_1 = pow((1f - _e408), 5f);
    let _e411 = (*base_4);
    let _e414 = specular;
    let _e416 = schlick_1;
    dielectric = mix((_e411 / vec3(3.1415927f)), vec3(_e414), vec3((0.04f + (0.96f * _e416))));
    let _e421 = (*base_4);
    let _e422 = schlick_1;
    let _e425 = specular;
    metal = (mix(_e421, vec3<f32>(1f, 1f, 1f), vec3(_e422)) * _e425);
    let _e427 = nl_2;
    let _e429 = dielectric;
    let _e430 = metal;
    let _e431 = (*metallic_3);
    return (mix(_e429, _e430, vec3(_e431)) * (3.1415927f * _e427));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e313 = (*scatter)[0u];
    let _e315 = (*scatter)[1u];
    let _e317 = (*scatter)[2u];
    mostScatter = max(_e313, max(_e315, _e317));
    let _e320 = (*shadow_1);
    let _e323 = mostScatter;
    let _e324 = (*scatter);
    return pow(vec3(max(_e320, 0.00001f)), clamp((vec3(_e323) / max(_e324, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_130: vec3<f32>;
    var param_131: f32;
    var param_132: f32;
    var param_133: f32;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;

    let _e331 = (*v_8);
    let _e332 = (*l_3);
    param_128 = (_e331 + _e332);
    let _e334 = (*n_12);
    param_129 = _e334;
    let _e335 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    h_5 = _e335;
    let _e336 = (*n_12);
    let _e337 = (*l_3);
    let _e340 = (*smoothNormal);
    let _e341 = (*l_3);
    let _e344 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e336, _e337)), vec3(dot(_e340, _e341)), min((_e344 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e348 = facing_1;
    let _e349 = (*scatter_1);
    let _e351 = (*scatter_1);
    wrapLight = clamp(((_e348 + _e349) / (vec3(1f) + _e351)), vec3(0f), vec3(1f));
    let _e358 = wrapLight;
    let _e360 = (*scatter_1);
    let _e364 = (*scatter_1);
    let _e368 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e358, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e360)) * (vec3(2f) + _e364)) / (vec3(2f) + (_e368 * 2f)));
    let _e373 = (*v_8);
    let _e374 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e373, _e374), 0f, 1f)), 5f)));
    let _e381 = (*base_5);
    let _e382 = fresnel;
    let _e385 = wrapDiffuse;
    param_130 = vec3<f32>(0f, 0f, 0f);
    param_131 = 0f;
    let _e387 = (*roughness_7);
    param_132 = _e387;
    let _e388 = (*highlight_2);
    param_133 = _e388;
    let _e389 = (*n_12);
    param_134 = _e389;
    let _e390 = (*v_8);
    param_135 = _e390;
    let _e391 = (*l_3);
    param_136 = _e391;
    let _e392 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_130), (&param_131), (&param_132), (&param_133), (&param_134), (&param_135), (&param_136));
    return (((_e381 * (1f - _e382)) * _e385) + _e392);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e311 = (*width_1);
    let _e313 = (*offset);
    let _e315 = (*offset);
    let _e317 = (*width_1);
    let _e318 = (*width_1);
    return ((0.3989423f / _e311) * exp((((-0.5f * _e313) * _e315) / (_e317 * _e318))));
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
    var param_137: f32;
    var param_138: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_139: f32;
    var param_140: f32;
    var edge_2: f32;
    var param_141: f32;
    var param_142: f32;
    var facing_2: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e345 = (*t_2);
    let _e346 = (*l_4);
    sinL = clamp(dot(_e345, _e346), -1f, 1f);
    let _e349 = (*t_2);
    let _e350 = (*v_9);
    sinV = clamp(dot(_e349, _e350), -1f, 1f);
    let _e353 = sinV;
    let _e355 = sinL;
    cosD = cos((0.5f * abs((asin(_e353) - asin(_e355)))));
    let _e361 = (*l_4);
    let _e362 = sinL;
    let _e363 = (*t_2);
    lAcross = (_e361 - (_e363 * _e362));
    let _e366 = (*v_9);
    let _e367 = sinV;
    let _e368 = (*t_2);
    vAcross = (_e366 - (_e368 * _e367));
    let _e371 = lAcross;
    let _e372 = vAcross;
    let _e374 = lAcross;
    let _e375 = lAcross;
    let _e377 = vAcross;
    let _e378 = vAcross;
    cosPhi = (dot(_e371, _e372) * inverseSqrt(((dot(_e374, _e375) * dot(_e377, _e378)) + 0.000001f)));
    let _e384 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e384)), 0f, 1f));
    let _e389 = (*roughness_8);
    let _e390 = (*roughness_8);
    width_2 = max((_e389 * _e390), 0.03f);
    let _e395 = unnamed.drawFiber[1u];
    scaleLean = _e395;
    let _e396 = sinL;
    let _e397 = sinV;
    sinSum = (_e396 + _e397);
    let _e399 = (*v_9);
    let _e400 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e399, _e400))), 0f, 1f))), 5f);
    let _e408 = (*base_6);
    hairPigment = clamp(_e408, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e410 = (*highlight_3);
    let _e411 = sinSum;
    let _e412 = scaleLean;
    let _e415 = width_2;
    param_137 = _e415;
    param_138 = (_e411 + (2f * _e412));
    let _e416 = strandLobe_u0028_f1_u003b_f1_u003b((&param_137), (&param_138));
    let _e419 = cosHalf;
    let _e421 = grazeWeight;
    light_6 = vec3(((((_e410 * _e416) * 0.25f) * _e419) * (0.0465f + (0.9535f * _e421))));
    let _e426 = cosD;
    let _e428 = cosD;
    bentIndex = ((1.19f / _e426) + (0.36f * _e428));
    let _e431 = cosPhi;
    let _e434 = bentIndex;
    let _e437 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e431)) / _e434)) * _e437);
    let _e439 = cosD;
    let _e440 = h_6;
    let _e441 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e439 * sqrt(clamp((1f - (_e440 * _e441)), 0f, 1f)))), 5f))));
    let _e452 = hairPigment;
    let _e453 = h_6;
    let _e454 = h_6;
    let _e456 = bentIndex;
    let _e457 = bentIndex;
    let _e464 = cosD;
    passOnce = pow(_e452, vec3(((0.5f * sqrt(clamp((1f - ((_e453 * _e454) / (_e456 * _e457))), 0f, 1f))) / _e464)));
    let _e470 = unnamed.drawFiber[0u];
    let _e471 = width_2;
    let _e473 = sinSum;
    let _e474 = scaleLean;
    param_139 = (0.5f * _e471);
    param_140 = (_e473 - _e474);
    let _e476 = strandLobe_u0028_f1_u003b_f1_u003b((&param_139), (&param_140));
    let _e478 = cosPhi;
    let _e483 = passIn;
    let _e485 = passIn;
    let _e487 = passOnce;
    let _e489 = light_6;
    light_6 = (_e489 + (_e487 * ((((_e470 * _e476) * exp(((-3.65f * _e478) - 3.98f))) * _e483) * _e485)));
    let _e491 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e491)), 5f))));
    let _e498 = (*highlight_3);
    let _e499 = width_2;
    let _e501 = sinSum;
    let _e502 = scaleLean;
    param_141 = (2f * _e499);
    param_142 = (_e501 - (4f * _e502));
    let _e505 = strandLobe_u0028_f1_u003b_f1_u003b((&param_141), (&param_142));
    let _e507 = cosPhi;
    let _e512 = edge_2;
    let _e514 = edge_2;
    let _e516 = edge_2;
    let _e519 = hairPigment;
    let _e520 = cosD;
    let _e525 = light_6;
    light_6 = (_e525 + (pow(_e519, vec3((0.8f / _e520))) * (((((_e498 * _e505) * exp(((17f * _e507) - 16.78f))) * _e512) * _e514) * (1f - _e516))));
    let _e527 = vAcross;
    param_143 = _e527;
    let _e528 = (*v_9);
    param_144 = _e528;
    let _e529 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    facing_2 = _e529;
    let _e530 = facing_2;
    let _e531 = (*l_4);
    wrapLight_1 = clamp(((dot(_e530, _e531) + 1f) * 0.25f), 0f, 1f);
    let _e536 = hairPigment;
    pigmentLuma = max(dot(_e536, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e539 = hairPigment;
    let _e541 = wrapLight_1;
    let _e545 = hairPigment;
    let _e546 = pigmentLuma;
    let _e549 = (*shadow_2);
    let _e554 = light_6;
    light_6 = (_e554 + (((sqrt(_e539) * _e541) / vec3(3.1415927f)) * pow((_e545 / vec3(_e546)), vec3((1f - _e549)))));
    let _e556 = light_6;
    return (max(_e556, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_3: f32;
    var size_5: vec2<f32>;
    var origin_2: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_20: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_2: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var center_1: vec2<f32>;
    var d_8: f32;
    var offset_1: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_2: vec3<f32>;
    var gap_4: f32;
    var phi_1795_: bool;
    var phi_1841_: bool;
    var phi_1973_: bool;
    var phi_1980_: bool;

    let _e342 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e342;
    let _e343 = reach_3;
    let _e345 = (NO_CONTACT_SHADOWS || (_e343 <= 0f));
    phi_1795_ = _e345;
    if !(_e345) {
        let _e347 = (*n_13);
        let _e348 = (*l_5);
        phi_1795_ = (dot(_e347, _e348) <= 0f);
    }
    let _e352 = phi_1795_;
    if _e352 {
        return 1f;
    }
    let _e353 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e353));
    let _e357 = unnamed_1.cameraViewProjection;
    let _e358 = (*p_6);
    origin_2 = (_e357 * vec4<f32>(_e358.x, _e358.y, _e358.z, 1f));
    let _e365 = unnamed_1.cameraViewProjection;
    let _e366 = (*l_5);
    let _e367 = reach_3;
    let _e368 = (_e366 * _e367);
    delta = (_e365 * vec4<f32>(_e368.x, _e368.y, _e368.z, 0f));
    let _e374 = origin_2;
    let _e375 = delta;
    end = (_e374 + _e375);
    let _e378 = origin_2[3u];
    let _e379 = (_e378 <= 0f);
    phi_1841_ = _e379;
    if !(_e379) {
        let _e382 = end[3u];
        phi_1841_ = (_e382 <= 0f);
    }
    let _e385 = phi_1841_;
    if _e385 {
        return 1f;
    }
    let _e386 = origin_2;
    let _e389 = origin_2[3u];
    screen = (_e386.xy / vec2(_e389));
    let _e392 = end;
    let _e395 = end[3u];
    let _e398 = screen;
    let _e400 = size_5;
    pixels = length((((_e392.xy / vec2(_e395)) - _e398) * (_e400 * 0.5f)));
    let _e404 = pixels;
    if (_e404 <= 1f) {
        return 1f;
    }
    let _e406 = pixels;
    weight_1 = smoothstep(1f, 4f, _e406);
    let _e408 = (*dpdx_);
    let _e409 = (*dpdy_);
    plane = cross(_e408, _e409);
    let _e411 = plane;
    let _e412 = plane;
    area = dot(_e411, _e412);
    let _e414 = area;
    if (_e414 > 0.00000000000000000001f) {
        let _e416 = plane;
        let _e417 = area;
        local_20 = (_e416 * inverseSqrt(_e417));
    } else {
        let _e420 = (*n_13);
        local_20 = _e420;
    }
    let _e421 = local_20;
    plane = _e421;
    let _e422 = plane;
    let _e423 = (*l_5);
    if (dot(_e422, _e423) < 0f) {
        let _e426 = plane;
        plane = -(_e426);
    }
    let _e428 = reach_3;
    let _e430 = (*dpdx_);
    let _e432 = (*dpdy_);
    clearance = max((0.01f * _e428), (0.1f * min(length(_e430), length(_e432))));
    let _e437 = origin_2;
    let _e439 = unnamed_1.cameraViewProjection;
    let _e440 = plane;
    let _e441 = reach_3;
    let _e443 = (_e440 * (0.02f * _e441));
    start_2 = (_e437 + (_e439 * vec4<f32>(_e443.x, _e443.y, _e443.z, 0f)));
    k_2 = 1i;
    loop {
        let _e450 = k_2;
        if (_e450 <= 8i) {
            let _e452 = k_2;
            t_3 = (f32(_e452) / 8f);
            let _e455 = start_2;
            let _e456 = delta;
            let _e457 = t_3;
            clip_4 = (_e455 + (_e456 * _e457));
            let _e461 = clip_4[3u];
            if (_e461 <= 0f) {
                break;
            }
            let _e463 = clip_4;
            let _e466 = clip_4[3u];
            ndc_5 = (_e463.xyz / vec3(_e466));
            let _e469 = ndc_5;
            let _e473 = any((abs(_e469.xy) > vec2<f32>(1f, 1f)));
            phi_1973_ = _e473;
            if !(_e473) {
                let _e476 = ndc_5[2u];
                phi_1973_ = (_e476 < 0f);
            }
            let _e479 = phi_1973_;
            phi_1980_ = _e479;
            if !(_e479) {
                let _e482 = ndc_5[2u];
                phi_1980_ = (_e482 > 1f);
            }
            let _e485 = phi_1980_;
            if _e485 {
                break;
            }
            let _e486 = ndc_5;
            let _e491 = size_5;
            let _e493 = size_5;
            let _e500 = size_5;
            uv_6 = ((floor(clamp((((_e486.xy * 0.5f) + vec2(0.5f)) * _e491), vec2<f32>(0f, 0f), (_e493 - vec2(1f)))) + vec2(0.5f)) / _e500);
            let _e502 = uv_6;
            center_1 = ((_e502 * 2f) - vec2(1f));
            let _e507 = uv_6[1u];
            uv_6[1u] = (1f - _e507);
            let _e510 = uv_6;
            let _e511 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e510, 0f);
            d_8 = _e511.x;
            let _e513 = d_8;
            let _e515 = ndc_5[2u];
            if (_e513 >= _e515) {
                continue;
            }
            let _e517 = uv_6;
            let _e518 = size_5;
            let _e520 = gl_FragCoord_1;
            offset_1 = ((_e517 * _e518) - _e520.xy);
            let _e524 = gl_FragCoord_1[2u];
            let _e525 = (*depthSlope);
            let _e526 = offset_1;
            expected = (_e524 + dot(_e525, _e526));
            let _e529 = d_8;
            let _e530 = expected;
            let _e534 = offset_1[0u];
            let _e538 = offset_1[1u];
            if (abs((_e529 - _e530)) <= (0.0000004f * ((1f + abs(_e534)) + abs(_e538)))) {
                continue;
            }
            let _e544 = unnamed_1.cameraInverse;
            let _e545 = center_1;
            let _e546 = d_8;
            hit_2 = (_e544 * vec4<f32>(_e545.x, _e545.y, _e546, 1f));
            let _e552 = hit_2[3u];
            let _e553 = hit_2;
            let _e556 = (_e553.xyz / vec3(_e552));
            hit_2[0u] = _e556.x;
            hit_2[1u] = _e556.y;
            hit_2[2u] = _e556.z;
            let _e563 = hit_2;
            let _e565 = (*p_6);
            let _e567 = plane;
            let _e569 = clearance;
            if (dot((_e563.xyz - _e565), _e567) <= _e569) {
                continue;
            }
            let _e571 = (*p_6);
            let _e572 = plane;
            let _e574 = (*l_5);
            let _e575 = t_3;
            let _e578 = reach_3;
            q_2 = (_e571 + (((_e572 * 0.02f) + (_e574 * _e575)) * _e578));
            let _e582 = unnamed.camera;
            let _e584 = q_2;
            let _e587 = unnamed.camera;
            let _e589 = hit_2;
            gap_4 = (distance(_e582.xyz, _e584) - distance(_e587.xyz, _e589.xyz));
            let _e593 = gap_4;
            let _e594 = reach_3;
            let _e597 = gap_4;
            let _e598 = reach_3;
            if ((_e593 > (0.01f * _e594)) && (_e597 < _e598)) {
                let _e601 = k_2;
                let _e605 = weight_1;
                return mix(1f, (f32((_e601 - 1i)) / 8f), _e605);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e607 = k_2;
            k_2 = (_e607 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_3: f32;
    var size_6: f32;
    var radius: f32;
    var m_1: mat4x4<f32>;
    var c_9: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_7: vec2<f32>;
    var det: f32;
    var slope_1: vec2<f32>;
    var local_21: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_10: f32;
    var lightEnters_1: bool;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_1: f32;
    var d_9: f32;
    var local_22: f32;
    var param_145: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_2: f32;
    var d_10: f32;
    var local_23: f32;
    var param_146: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_3: f32;
    var d_11: f32;
    var local_24: f32;
    var param_147: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_4: f32;
    var d_12: f32;
    var local_25: f32;
    var param_148: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_5: f32;
    var d_13: f32;
    var local_26: f32;
    var param_149: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_6: f32;
    var d_14: f32;
    var local_27: f32;
    var param_150: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_7: f32;
    var d_15: f32;
    var local_28: f32;
    var param_151: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_8: f32;
    var d_16: f32;
    var local_29: f32;
    var param_152: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_9: f32;
    var d_17: f32;
    var local_30: f32;
    var param_153: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_10: f32;
    var d_18: f32;
    var local_31: f32;
    var param_154: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_11: f32;
    var d_19: f32;
    var local_32: f32;
    var param_155: f32;
    var offset_13: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_12: f32;
    var d_20: f32;
    var local_33: f32;
    var param_156: f32;

    let _e406 = (*i_5);
    let _e409 = unnamed_1.cascadeTexels[_e406];
    texel_2 = _e409;
    let _e412 = unnamed_1.cascadeView[3u];
    count_3 = _e412;
    let _e413 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e413).y);
    let _e419 = unnamed_1.cascadeSettings[1u];
    let _e420 = texel_2;
    let _e421 = size_6;
    let _e424 = size_6;
    radius = max((_e419 / (_e420 * _e421)), (1.5f / _e424));
    let _e427 = (*i_5);
    let _e430 = unnamed_1.cascadeMatrices[_e427];
    m_1 = _e430;
    let _e431 = m_1;
    let _e432 = (*p_7);
    let _e433 = (*n_14);
    let _e434 = texel_2;
    let _e437 = (_e432 + (_e433 * (1.4f * _e434)));
    c_9 = (_e431 * vec4<f32>(_e437.x, _e437.y, _e437.z, 1f));
    let _e443 = m_1;
    let _e444 = (*dpdx_1);
    ex = (_e443 * vec4<f32>(_e444.x, _e444.y, _e444.z, 0f)).xyz;
    let _e451 = m_1;
    let _e452 = (*dpdy_1);
    ey = (_e451 * vec4<f32>(_e452.x, _e452.y, _e452.z, 0f)).xyz;
    let _e459 = ex;
    ux = (_e459.xy * 0.5f);
    let _e462 = ey;
    uy = (_e462.xy * 0.5f);
    let _e465 = c_9;
    uv_7 = ((_e465.xy * 0.5f) + vec2(0.5f));
    let _e471 = uv_7[1u];
    uv_7[1u] = (1f - _e471);
    let _e475 = ux[1u];
    ux[1u] = -(_e475);
    let _e479 = uy[1u];
    uy[1u] = -(_e479);
    let _e483 = ux[0u];
    let _e485 = uy[1u];
    let _e488 = ux[1u];
    let _e490 = uy[0u];
    det = ((_e483 * _e485) - (_e488 * _e490));
    let _e493 = det;
    if (abs(_e493) > 0.00000000000001f) {
        let _e497 = ex[2u];
        let _e499 = uy[1u];
        let _e502 = ey[2u];
        let _e504 = ux[1u];
        let _e508 = ey[2u];
        let _e510 = ux[0u];
        let _e513 = ex[2u];
        let _e515 = uy[0u];
        let _e519 = det;
        local_21 = (vec2<f32>(((_e497 * _e499) - (_e502 * _e504)), ((_e508 * _e510) - (_e513 * _e515))) / vec2(_e519));
    } else {
        local_21 = vec2<f32>(0f, 0f);
    }
    let _e522 = local_21;
    slope_1 = _e522;
    let _e523 = radius;
    let _e525 = texel_2;
    let _e527 = size_6;
    let _e529 = (*i_5);
    let _e532 = unnamed_1.cascadeDepths[_e529];
    limit_2 = ((((4f * _e523) * _e525) * _e527) / _e532);
    let _e535 = c_9[2u];
    let _e536 = texel_2;
    let _e538 = (*i_5);
    let _e541 = unnamed_1.cascadeDepths[_e538];
    let _e544 = slope_1;
    let _e546 = size_6;
    let _e548 = limit_2;
    z_1 = ((_e535 - ((0.6f * _e536) / _e541)) - min((length(_e544) / _e546), _e548));
    let _e551 = size_6;
    lo_4 = vec2((0.5f / _e551));
    let _e554 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e554);
    v_10 = 0f;
    let _e556 = entersSurface_u0028_();
    lightEnters_1 = _e556;
    let _e557 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e557);
    let _e559 = uv_7;
    let _e560 = offset_2;
    let _e562 = lo_4;
    let _e563 = hi_4;
    q_3 = clamp((_e559 + _e560), _e562, _e563);
    let _e565 = z_1;
    let _e566 = slope_1;
    let _e567 = offset_2;
    let _e569 = limit_2;
    let _e571 = limit_2;
    plane_1 = (_e565 + clamp(dot(_e566, _e567), -(_e569), _e571));
    let _e574 = (*i_5);
    let _e577 = q_3[0u];
    let _e579 = count_3;
    let _e582 = q_3[1u];
    let _e584 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e574) + _e577) / _e579), _e582), 0f);
    d_9 = _e584.x;
    let _e586 = lightEnters_1;
    if _e586 {
        let _e587 = plane_1;
        let _e588 = d_9;
        let _e590 = (*i_5);
        let _e593 = unnamed_1.cascadeDepths[_e590];
        param_145 = ((_e587 - _e588) * _e593);
        let _e595 = pastOccluder_u0028_f1_u003b((&param_145));
        local_22 = _e595;
    } else {
        let _e596 = plane_1;
        let _e597 = d_9;
        local_22 = step(_e596, _e597);
    }
    let _e599 = local_22;
    let _e600 = v_10;
    v_10 = (_e600 + _e599);
    let _e602 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e602);
    let _e604 = uv_7;
    let _e605 = offset_3;
    let _e607 = lo_4;
    let _e608 = hi_4;
    q_4 = clamp((_e604 + _e605), _e607, _e608);
    let _e610 = z_1;
    let _e611 = slope_1;
    let _e612 = offset_3;
    let _e614 = limit_2;
    let _e616 = limit_2;
    plane_2 = (_e610 + clamp(dot(_e611, _e612), -(_e614), _e616));
    let _e619 = (*i_5);
    let _e622 = q_4[0u];
    let _e624 = count_3;
    let _e627 = q_4[1u];
    let _e629 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e619) + _e622) / _e624), _e627), 0f);
    d_10 = _e629.x;
    let _e631 = lightEnters_1;
    if _e631 {
        let _e632 = plane_2;
        let _e633 = d_10;
        let _e635 = (*i_5);
        let _e638 = unnamed_1.cascadeDepths[_e635];
        param_146 = ((_e632 - _e633) * _e638);
        let _e640 = pastOccluder_u0028_f1_u003b((&param_146));
        local_23 = _e640;
    } else {
        let _e641 = plane_2;
        let _e642 = d_10;
        local_23 = step(_e641, _e642);
    }
    let _e644 = local_23;
    let _e645 = v_10;
    v_10 = (_e645 + _e644);
    let _e647 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e647);
    let _e649 = uv_7;
    let _e650 = offset_4;
    let _e652 = lo_4;
    let _e653 = hi_4;
    q_5 = clamp((_e649 + _e650), _e652, _e653);
    let _e655 = z_1;
    let _e656 = slope_1;
    let _e657 = offset_4;
    let _e659 = limit_2;
    let _e661 = limit_2;
    plane_3 = (_e655 + clamp(dot(_e656, _e657), -(_e659), _e661));
    let _e664 = (*i_5);
    let _e667 = q_5[0u];
    let _e669 = count_3;
    let _e672 = q_5[1u];
    let _e674 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e664) + _e667) / _e669), _e672), 0f);
    d_11 = _e674.x;
    let _e676 = lightEnters_1;
    if _e676 {
        let _e677 = plane_3;
        let _e678 = d_11;
        let _e680 = (*i_5);
        let _e683 = unnamed_1.cascadeDepths[_e680];
        param_147 = ((_e677 - _e678) * _e683);
        let _e685 = pastOccluder_u0028_f1_u003b((&param_147));
        local_24 = _e685;
    } else {
        let _e686 = plane_3;
        let _e687 = d_11;
        local_24 = step(_e686, _e687);
    }
    let _e689 = local_24;
    let _e690 = v_10;
    v_10 = (_e690 + _e689);
    let _e692 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e692);
    let _e694 = uv_7;
    let _e695 = offset_5;
    let _e697 = lo_4;
    let _e698 = hi_4;
    q_6 = clamp((_e694 + _e695), _e697, _e698);
    let _e700 = z_1;
    let _e701 = slope_1;
    let _e702 = offset_5;
    let _e704 = limit_2;
    let _e706 = limit_2;
    plane_4 = (_e700 + clamp(dot(_e701, _e702), -(_e704), _e706));
    let _e709 = (*i_5);
    let _e712 = q_6[0u];
    let _e714 = count_3;
    let _e717 = q_6[1u];
    let _e719 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e709) + _e712) / _e714), _e717), 0f);
    d_12 = _e719.x;
    let _e721 = lightEnters_1;
    if _e721 {
        let _e722 = plane_4;
        let _e723 = d_12;
        let _e725 = (*i_5);
        let _e728 = unnamed_1.cascadeDepths[_e725];
        param_148 = ((_e722 - _e723) * _e728);
        let _e730 = pastOccluder_u0028_f1_u003b((&param_148));
        local_25 = _e730;
    } else {
        let _e731 = plane_4;
        let _e732 = d_12;
        local_25 = step(_e731, _e732);
    }
    let _e734 = local_25;
    let _e735 = v_10;
    v_10 = (_e735 + _e734);
    let _e737 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e737);
    let _e739 = uv_7;
    let _e740 = offset_6;
    let _e742 = lo_4;
    let _e743 = hi_4;
    q_7 = clamp((_e739 + _e740), _e742, _e743);
    let _e745 = z_1;
    let _e746 = slope_1;
    let _e747 = offset_6;
    let _e749 = limit_2;
    let _e751 = limit_2;
    plane_5 = (_e745 + clamp(dot(_e746, _e747), -(_e749), _e751));
    let _e754 = (*i_5);
    let _e757 = q_7[0u];
    let _e759 = count_3;
    let _e762 = q_7[1u];
    let _e764 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e754) + _e757) / _e759), _e762), 0f);
    d_13 = _e764.x;
    let _e766 = lightEnters_1;
    if _e766 {
        let _e767 = plane_5;
        let _e768 = d_13;
        let _e770 = (*i_5);
        let _e773 = unnamed_1.cascadeDepths[_e770];
        param_149 = ((_e767 - _e768) * _e773);
        let _e775 = pastOccluder_u0028_f1_u003b((&param_149));
        local_26 = _e775;
    } else {
        let _e776 = plane_5;
        let _e777 = d_13;
        local_26 = step(_e776, _e777);
    }
    let _e779 = local_26;
    let _e780 = v_10;
    v_10 = (_e780 + _e779);
    let _e782 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e782);
    let _e784 = uv_7;
    let _e785 = offset_7;
    let _e787 = lo_4;
    let _e788 = hi_4;
    q_8 = clamp((_e784 + _e785), _e787, _e788);
    let _e790 = z_1;
    let _e791 = slope_1;
    let _e792 = offset_7;
    let _e794 = limit_2;
    let _e796 = limit_2;
    plane_6 = (_e790 + clamp(dot(_e791, _e792), -(_e794), _e796));
    let _e799 = (*i_5);
    let _e802 = q_8[0u];
    let _e804 = count_3;
    let _e807 = q_8[1u];
    let _e809 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e799) + _e802) / _e804), _e807), 0f);
    d_14 = _e809.x;
    let _e811 = lightEnters_1;
    if _e811 {
        let _e812 = plane_6;
        let _e813 = d_14;
        let _e815 = (*i_5);
        let _e818 = unnamed_1.cascadeDepths[_e815];
        param_150 = ((_e812 - _e813) * _e818);
        let _e820 = pastOccluder_u0028_f1_u003b((&param_150));
        local_27 = _e820;
    } else {
        let _e821 = plane_6;
        let _e822 = d_14;
        local_27 = step(_e821, _e822);
    }
    let _e824 = local_27;
    let _e825 = v_10;
    v_10 = (_e825 + _e824);
    let _e827 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e827);
    let _e829 = uv_7;
    let _e830 = offset_8;
    let _e832 = lo_4;
    let _e833 = hi_4;
    q_9 = clamp((_e829 + _e830), _e832, _e833);
    let _e835 = z_1;
    let _e836 = slope_1;
    let _e837 = offset_8;
    let _e839 = limit_2;
    let _e841 = limit_2;
    plane_7 = (_e835 + clamp(dot(_e836, _e837), -(_e839), _e841));
    let _e844 = (*i_5);
    let _e847 = q_9[0u];
    let _e849 = count_3;
    let _e852 = q_9[1u];
    let _e854 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e844) + _e847) / _e849), _e852), 0f);
    d_15 = _e854.x;
    let _e856 = lightEnters_1;
    if _e856 {
        let _e857 = plane_7;
        let _e858 = d_15;
        let _e860 = (*i_5);
        let _e863 = unnamed_1.cascadeDepths[_e860];
        param_151 = ((_e857 - _e858) * _e863);
        let _e865 = pastOccluder_u0028_f1_u003b((&param_151));
        local_28 = _e865;
    } else {
        let _e866 = plane_7;
        let _e867 = d_15;
        local_28 = step(_e866, _e867);
    }
    let _e869 = local_28;
    let _e870 = v_10;
    v_10 = (_e870 + _e869);
    let _e872 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e872);
    let _e874 = uv_7;
    let _e875 = offset_9;
    let _e877 = lo_4;
    let _e878 = hi_4;
    q_10 = clamp((_e874 + _e875), _e877, _e878);
    let _e880 = z_1;
    let _e881 = slope_1;
    let _e882 = offset_9;
    let _e884 = limit_2;
    let _e886 = limit_2;
    plane_8 = (_e880 + clamp(dot(_e881, _e882), -(_e884), _e886));
    let _e889 = (*i_5);
    let _e892 = q_10[0u];
    let _e894 = count_3;
    let _e897 = q_10[1u];
    let _e899 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e889) + _e892) / _e894), _e897), 0f);
    d_16 = _e899.x;
    let _e901 = lightEnters_1;
    if _e901 {
        let _e902 = plane_8;
        let _e903 = d_16;
        let _e905 = (*i_5);
        let _e908 = unnamed_1.cascadeDepths[_e905];
        param_152 = ((_e902 - _e903) * _e908);
        let _e910 = pastOccluder_u0028_f1_u003b((&param_152));
        local_29 = _e910;
    } else {
        let _e911 = plane_8;
        let _e912 = d_16;
        local_29 = step(_e911, _e912);
    }
    let _e914 = local_29;
    let _e915 = v_10;
    v_10 = (_e915 + _e914);
    let _e917 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e917);
    let _e919 = uv_7;
    let _e920 = offset_10;
    let _e922 = lo_4;
    let _e923 = hi_4;
    q_11 = clamp((_e919 + _e920), _e922, _e923);
    let _e925 = z_1;
    let _e926 = slope_1;
    let _e927 = offset_10;
    let _e929 = limit_2;
    let _e931 = limit_2;
    plane_9 = (_e925 + clamp(dot(_e926, _e927), -(_e929), _e931));
    let _e934 = (*i_5);
    let _e937 = q_11[0u];
    let _e939 = count_3;
    let _e942 = q_11[1u];
    let _e944 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e934) + _e937) / _e939), _e942), 0f);
    d_17 = _e944.x;
    let _e946 = lightEnters_1;
    if _e946 {
        let _e947 = plane_9;
        let _e948 = d_17;
        let _e950 = (*i_5);
        let _e953 = unnamed_1.cascadeDepths[_e950];
        param_153 = ((_e947 - _e948) * _e953);
        let _e955 = pastOccluder_u0028_f1_u003b((&param_153));
        local_30 = _e955;
    } else {
        let _e956 = plane_9;
        let _e957 = d_17;
        local_30 = step(_e956, _e957);
    }
    let _e959 = local_30;
    let _e960 = v_10;
    v_10 = (_e960 + _e959);
    let _e962 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e962);
    let _e964 = uv_7;
    let _e965 = offset_11;
    let _e967 = lo_4;
    let _e968 = hi_4;
    q_12 = clamp((_e964 + _e965), _e967, _e968);
    let _e970 = z_1;
    let _e971 = slope_1;
    let _e972 = offset_11;
    let _e974 = limit_2;
    let _e976 = limit_2;
    plane_10 = (_e970 + clamp(dot(_e971, _e972), -(_e974), _e976));
    let _e979 = (*i_5);
    let _e982 = q_12[0u];
    let _e984 = count_3;
    let _e987 = q_12[1u];
    let _e989 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e979) + _e982) / _e984), _e987), 0f);
    d_18 = _e989.x;
    let _e991 = lightEnters_1;
    if _e991 {
        let _e992 = plane_10;
        let _e993 = d_18;
        let _e995 = (*i_5);
        let _e998 = unnamed_1.cascadeDepths[_e995];
        param_154 = ((_e992 - _e993) * _e998);
        let _e1000 = pastOccluder_u0028_f1_u003b((&param_154));
        local_31 = _e1000;
    } else {
        let _e1001 = plane_10;
        let _e1002 = d_18;
        local_31 = step(_e1001, _e1002);
    }
    let _e1004 = local_31;
    let _e1005 = v_10;
    v_10 = (_e1005 + _e1004);
    let _e1007 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1007);
    let _e1009 = uv_7;
    let _e1010 = offset_12;
    let _e1012 = lo_4;
    let _e1013 = hi_4;
    q_13 = clamp((_e1009 + _e1010), _e1012, _e1013);
    let _e1015 = z_1;
    let _e1016 = slope_1;
    let _e1017 = offset_12;
    let _e1019 = limit_2;
    let _e1021 = limit_2;
    plane_11 = (_e1015 + clamp(dot(_e1016, _e1017), -(_e1019), _e1021));
    let _e1024 = (*i_5);
    let _e1027 = q_13[0u];
    let _e1029 = count_3;
    let _e1032 = q_13[1u];
    let _e1034 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1024) + _e1027) / _e1029), _e1032), 0f);
    d_19 = _e1034.x;
    let _e1036 = lightEnters_1;
    if _e1036 {
        let _e1037 = plane_11;
        let _e1038 = d_19;
        let _e1040 = (*i_5);
        let _e1043 = unnamed_1.cascadeDepths[_e1040];
        param_155 = ((_e1037 - _e1038) * _e1043);
        let _e1045 = pastOccluder_u0028_f1_u003b((&param_155));
        local_32 = _e1045;
    } else {
        let _e1046 = plane_11;
        let _e1047 = d_19;
        local_32 = step(_e1046, _e1047);
    }
    let _e1049 = local_32;
    let _e1050 = v_10;
    v_10 = (_e1050 + _e1049);
    let _e1052 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1052);
    let _e1054 = uv_7;
    let _e1055 = offset_13;
    let _e1057 = lo_4;
    let _e1058 = hi_4;
    q_14 = clamp((_e1054 + _e1055), _e1057, _e1058);
    let _e1060 = z_1;
    let _e1061 = slope_1;
    let _e1062 = offset_13;
    let _e1064 = limit_2;
    let _e1066 = limit_2;
    plane_12 = (_e1060 + clamp(dot(_e1061, _e1062), -(_e1064), _e1066));
    let _e1069 = (*i_5);
    let _e1072 = q_14[0u];
    let _e1074 = count_3;
    let _e1077 = q_14[1u];
    let _e1079 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1069) + _e1072) / _e1074), _e1077), 0f);
    d_20 = _e1079.x;
    let _e1081 = lightEnters_1;
    if _e1081 {
        let _e1082 = plane_12;
        let _e1083 = d_20;
        let _e1085 = (*i_5);
        let _e1088 = unnamed_1.cascadeDepths[_e1085];
        param_156 = ((_e1082 - _e1083) * _e1088);
        let _e1090 = pastOccluder_u0028_f1_u003b((&param_156));
        local_33 = _e1090;
    } else {
        let _e1091 = plane_12;
        let _e1092 = d_20;
        local_33 = step(_e1091, _e1092);
    }
    let _e1094 = local_33;
    let _e1095 = v_10;
    v_10 = (_e1095 + _e1094);
    let _e1097 = v_10;
    return (_e1097 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_11: f32;
    var param_157: i32;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var band: f32;
    var f_6: f32;
    var local_34: f32;
    var local_35: f32;
    var param_162: i32;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;

    let _e333 = (*p_8);
    let _e335 = unnamed.camera;
    let _e339 = unnamed_1.cascadeView;
    depth = dot((_e333 - _e335.xyz), _e339.xyz);
    let _e344 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e344);
    let _e348 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e348;
    i_6 = 0i;
    loop {
        let _e349 = i_6;
        if (_e349 < 4i) {
            let _e351 = i_6;
            let _e352 = count_4;
            if (_e351 >= _e352) {
                break;
            }
            let _e354 = i_6;
            let _e357 = unnamed_1.cascadeSplits[_e354];
            split = _e357;
            let _e358 = depth;
            let _e359 = split;
            if (_e358 <= _e359) {
                let _e361 = i_6;
                param_157 = _e361;
                let _e362 = (*p_8);
                param_158 = _e362;
                let _e363 = (*n_15);
                param_159 = _e363;
                let _e364 = (*dpdx_2);
                param_160 = _e364;
                let _e365 = (*dpdy_2);
                param_161 = _e365;
                let _e366 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_157), (&param_158), (&param_159), (&param_160), (&param_161));
                v_11 = _e366;
                let _e367 = split;
                let _e368 = previous_1;
                let _e372 = unnamed_1.cascadeSettings[0u];
                band = ((_e367 - _e368) * _e372);
                let _e374 = band;
                if (_e374 > 0f) {
                    let _e376 = split;
                    let _e377 = band;
                    let _e379 = split;
                    let _e380 = depth;
                    local_34 = smoothstep((_e376 - _e377), _e379, _e380);
                } else {
                    local_34 = 0f;
                }
                let _e382 = local_34;
                f_6 = _e382;
                let _e383 = f_6;
                if (_e383 > 0f) {
                    let _e385 = v_11;
                    let _e386 = i_6;
                    let _e388 = count_4;
                    if ((_e386 + 1i) < _e388) {
                        let _e390 = i_6;
                        param_162 = (_e390 + 1i);
                        let _e392 = (*p_8);
                        param_163 = _e392;
                        let _e393 = (*n_15);
                        param_164 = _e393;
                        let _e394 = (*dpdx_2);
                        param_165 = _e394;
                        let _e395 = (*dpdy_2);
                        param_166 = _e395;
                        let _e396 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
                        local_35 = _e396;
                    } else {
                        local_35 = 1f;
                    }
                    let _e397 = local_35;
                    let _e398 = f_6;
                    v_11 = mix(_e385, _e397, _e398);
                }
                let _e400 = v_11;
                return _e400;
            }
            let _e401 = split;
            previous_1 = _e401;
            continue;
        } else {
            break;
        }
        continuing {
            let _e402 = i_6;
            i_6 = (_e402 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_8: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_21: f32;
    var local_36: f32;
    var param_167: f32;

    let _e315 = (*uv_8);
    let _e316 = textureSample(shadowMapTexture, shadowMapSampler, _e315);
    d_21 = _e316.x;
    let _e318 = entersSurface_u0028_();
    if _e318 {
        let _e319 = (*z_2);
        let _e320 = d_21;
        let _e322 = (*range_1);
        param_167 = ((_e319 - _e320) * _e322);
        let _e324 = pastOccluder_u0028_f1_u003b((&param_167));
        local_36 = _e324;
    } else {
        let _e325 = (*z_2);
        let _e326 = d_21;
        local_36 = step(_e325, _e326);
    }
    let _e328 = local_36;
    return _e328;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_3: vec2<f32>;
    var fade_1: f32;
    var d_22: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_12: f32;
    var param_168: f32;
    var param_169: vec2<f32>;
    var param_170: f32;
    var a_5: vec2<f32>;
    var b_3: vec2<f32>;
    var param_171: f32;
    var param_172: vec2<f32>;
    var param_173: f32;
    var param_174: f32;
    var param_175: vec2<f32>;
    var param_176: f32;
    var param_177: f32;
    var param_178: vec2<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: vec2<f32>;
    var param_182: f32;
    var phi_649_: bool;
    var phi_656_: bool;

    let _e333 = (*p_9);
    let _e335 = (*p_9);
    edge_3 = min(_e333.xy, (vec2(1f) - _e335.xy));
    let _e341 = edge_3[0u];
    let _e343 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e341, _e343));
    let _e346 = fade_1;
    let _e347 = (_e346 == 0f);
    phi_649_ = _e347;
    if !(_e347) {
        let _e350 = (*p_9)[2u];
        phi_649_ = (_e350 < 0f);
    }
    let _e353 = phi_649_;
    phi_656_ = _e353;
    if !(_e353) {
        let _e356 = (*p_9)[2u];
        phi_656_ = (_e356 > 1f);
    }
    let _e359 = phi_656_;
    if _e359 {
        return 1f;
    }
    let _e360 = textureDimensions(shadowMapTexture, 0i);
    d_22 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e360)));
    let _e366 = (*p_9)[2u];
    z_3 = (_e366 - 0.00024f);
    range_2 = 0f;
    let _e371 = unnamed.drawLightProjection[0][2u];
    let _e375 = unnamed.drawLightProjection[1][2u];
    let _e379 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e371, _e375, _e379)), 0.000001f));
    let _e384 = z_3;
    param_168 = _e384;
    let _e385 = (*p_9);
    param_169 = _e385.xy;
    let _e387 = range_2;
    param_170 = _e387;
    let _e388 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_168), (&param_169), (&param_170));
    v_12 = _e388;
    let _e389 = d_22;
    a_5 = (_e389 * vec2<f32>(0.53f, 1.23f));
    let _e391 = d_22;
    b_3 = (_e391 * vec2<f32>(1.23f, -0.53f));
    let _e393 = (*p_9);
    let _e395 = a_5;
    let _e397 = z_3;
    param_171 = _e397;
    param_172 = (_e393.xy + _e395);
    let _e398 = range_2;
    param_173 = _e398;
    let _e399 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_171), (&param_172), (&param_173));
    let _e400 = (*p_9);
    let _e402 = a_5;
    let _e404 = z_3;
    param_174 = _e404;
    param_175 = (_e400.xy - _e402);
    let _e405 = range_2;
    param_176 = _e405;
    let _e406 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_174), (&param_175), (&param_176));
    let _e408 = v_12;
    v_12 = (_e408 + (_e399 + _e406));
    let _e410 = (*p_9);
    let _e412 = b_3;
    let _e414 = z_3;
    param_177 = _e414;
    param_178 = (_e410.xy + _e412);
    let _e415 = range_2;
    param_179 = _e415;
    let _e416 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_177), (&param_178), (&param_179));
    let _e417 = (*p_9);
    let _e419 = b_3;
    let _e421 = z_3;
    param_180 = _e421;
    param_181 = (_e417.xy - _e419);
    let _e422 = range_2;
    param_182 = _e422;
    let _e423 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_180), (&param_181), (&param_182));
    let _e425 = v_12;
    v_12 = (_e425 + (_e416 + _e423));
    let _e427 = v_12;
    let _e429 = fade_1;
    return mix(1f, (_e427 * 0.2f), _e429);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_6: vec3<f32>;

    let _e311 = (*p_10);
    a_6 = fract((_e311.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e315 = a_6;
    let _e316 = a_6;
    let _e321 = a_6;
    a_6 = (_e321 + vec3(dot(_e315, (_e316.yzx + vec3(33.33f)))));
    let _e325 = a_6[0u];
    let _e327 = a_6[1u];
    let _e330 = a_6[2u];
    return fract(((_e325 + _e327) * _e330));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_7: vec2<f32>;
    var param_183: vec2<f32>;
    var param_184: vec2<f32>;
    var param_185: vec2<f32>;
    var param_186: vec2<f32>;

    let _e316 = (*p_11);
    q_15 = floor(_e316);
    let _e318 = (*p_11);
    f_7 = fract(_e318);
    let _e320 = f_7;
    let _e321 = f_7;
    let _e323 = f_7;
    f_7 = ((_e320 * _e321) * (vec2(3f) - (_e323 * 2f)));
    let _e328 = q_15;
    param_183 = _e328;
    let _e329 = hash21_u0028_vf2_u003b((&param_183));
    let _e330 = q_15;
    param_184 = (_e330 + vec2<f32>(1f, 0f));
    let _e332 = hash21_u0028_vf2_u003b((&param_184));
    let _e334 = f_7[0u];
    let _e336 = q_15;
    param_185 = (_e336 + vec2<f32>(0f, 1f));
    let _e338 = hash21_u0028_vf2_u003b((&param_185));
    let _e339 = q_15;
    param_186 = (_e339 + vec2<f32>(1f, 1f));
    let _e341 = hash21_u0028_vf2_u003b((&param_186));
    let _e343 = f_7[0u];
    let _e346 = f_7[1u];
    return mix(mix(_e329, _e332, _e334), mix(_e338, _e341, _e343), _e346);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_16: f32;
    var param_187: vec2<f32>;
    var param_188: vec2<f32>;
    var param_189: vec2<f32>;

    let _e318 = (*xz);
    let _e319 = (*motion);
    let _e321 = (*time);
    let _e325 = (*motion)[2u];
    p_12 = ((_e318 - (_e319.xy * _e321)) / vec2(_e325));
    let _e328 = p_12;
    param_187 = _e328;
    let _e329 = noise2_u0028_vf2_u003b((&param_187));
    let _e331 = p_12;
    param_188 = ((_e331 * 2.03f) + vec2(7.1f));
    let _e335 = noise2_u0028_vf2_u003b((&param_188));
    let _e338 = p_12;
    param_189 = ((_e338 * 4.11f) + vec2(2.3f));
    let _e342 = noise2_u0028_vf2_u003b((&param_189));
    n_16 = (((0.5f * _e329) + (0.3f * _e335)) + (0.2f * _e342));
    let _e346 = (*layer_4)[2u];
    let _e350 = (*layer_4)[2u];
    let _e353 = n_16;
    return smoothstep(((1f - _e346) - 0.12f), ((1f - _e350) + 0.12f), _e353);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_4: f32;
    var depth_1: f32;
    var param_190: vec2<f32>;
    var param_191: f32;
    var param_192: vec4<f32>;
    var param_193: vec4<f32>;
    var phi_2279_: bool;
    var phi_2286_: bool;
    var phi_2293_: bool;

    phi_2279_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e322 = (*layer_5)[1u];
        phi_2279_ = (_e322 <= 0f);
    }
    let _e325 = phi_2279_;
    phi_2286_ = _e325;
    if !(_e325) {
        let _e328 = (*motion_1)[3u];
        phi_2286_ = (_e328 <= 0f);
    }
    let _e331 = phi_2286_;
    phi_2293_ = _e331;
    if !(_e331) {
        let _e334 = (*l_6)[1u];
        phi_2293_ = (_e334 <= 0.01f);
    }
    let _e337 = phi_2293_;
    if _e337 {
        return 1f;
    }
    let _e339 = (*layer_5)[0u];
    let _e341 = (*layer_5)[1u];
    let _e345 = (*p_13)[1u];
    let _e348 = (*l_6)[1u];
    t_4 = (((_e339 + (0.5f * _e341)) - _e345) / _e348);
    let _e350 = t_4;
    if (_e350 <= 0f) {
        return 1f;
    }
    let _e352 = (*p_13);
    let _e354 = (*l_6);
    let _e356 = t_4;
    param_190 = (_e352.xz + (_e354.xz * _e356));
    let _e359 = (*time_1);
    param_191 = _e359;
    let _e360 = (*layer_5);
    param_192 = _e360;
    let _e361 = (*motion_1);
    param_193 = _e361;
    let _e362 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_190), (&param_191), (&param_192), (&param_193));
    let _e364 = (*layer_5)[3u];
    let _e367 = (*layer_5)[1u];
    let _e371 = (*l_6)[1u];
    depth_1 = ((((_e362 * _e364) * _e367) * 0.6f) / _e371);
    let _e373 = depth_1;
    let _e377 = (*motion_1)[3u];
    return mix(1f, exp(-(_e373)), _e377);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_17: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_7: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var clouds: f32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: f32;
    var param_199: vec4<f32>;
    var param_200: vec4<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var b_4: vec3<f32>;
    var local_37: vec3<f32>;
    var lightEnters_2: bool;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var mapped: f32;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var local_38: f32;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec2<f32>;
    var phi_2398_: bool;

    let _e350 = unnamed.sun;
    param_194 = _e350.xyz;
    param_195 = vec3<f32>(0f, 0f, 0f);
    let _e352 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_194), (&param_195));
    l_7 = _e352;
    let _e353 = world_1;
    param_196 = _e353;
    let _e354 = l_7;
    param_197 = _e354;
    let _e357 = unnamed.camera[3u];
    param_198 = _e357;
    let _e359 = unnamed_1.cloudLayer;
    param_199 = _e359;
    let _e361 = unnamed_1.cloudMotion;
    param_200 = _e361;
    let _e362 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
    clouds = _e362;
    phi_2398_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e366 = unnamed_1.cascadeView[3u];
        phi_2398_ = (_e366 < 0.5f);
    }
    let _e369 = phi_2398_;
    if _e369 {
        let _e370 = entersSurface_u0028_();
        if _e370 {
            let _e372 = unnamed.drawLightProjection;
            let _e373 = world_1;
            let _e374 = shadowOffset;
            let _e375 = (_e373 + _e374);
            param_201 = (((_e372 * vec4<f32>(_e375.x, _e375.y, _e375.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e384 = visibility_u0028_vf3_u003b((&param_201));
            let _e385 = clouds;
            return (_e384 * _e385);
        }
        let _e387 = (*through);
        if (_e387 > 0f) {
            let _e389 = shadowCoord_1;
            let _e391 = unnamed.drawLightProjection;
            let _e392 = l_7;
            let _e393 = (*through);
            let _e394 = (_e392 * _e393);
            param_202 = (_e389 + ((_e391 * vec4<f32>(_e394.x, _e394.y, _e394.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e403 = visibility_u0028_vf3_u003b((&param_202));
            let _e404 = clouds;
            return (_e403 * _e404);
        }
        let _e406 = shadowCoord_1;
        param_203 = _e406;
        let _e407 = visibility_u0028_vf3_u003b((&param_203));
        let _e408 = clouds;
        return (_e407 * _e408);
    }
    let _e410 = (*n_17);
    let _e411 = l_7;
    if (dot(_e410, _e411) < 0f) {
        let _e414 = (*n_17);
        local_37 = -(_e414);
    } else {
        let _e416 = (*n_17);
        local_37 = _e416;
    }
    let _e417 = local_37;
    b_4 = _e417;
    let _e418 = entersSurface_u0028_();
    lightEnters_2 = _e418;
    let _e419 = lightEnters_2;
    if _e419 {
        let _e420 = world_1;
        let _e421 = shadowOffset;
        param_204 = (_e420 + _e421);
        let _e423 = l_7;
        param_205 = _e423;
        let _e424 = (*dpdx_3);
        param_206 = _e424;
        let _e425 = (*dpdy_3);
        param_207 = _e425;
        let _e426 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207));
        let _e427 = clouds;
        return (_e426 * _e427);
    }
    let _e429 = (*through);
    if (_e429 > 0f) {
        let _e431 = world_1;
        let _e432 = l_7;
        let _e433 = (*through);
        param_208 = (_e431 + (_e432 * _e433));
        let _e436 = b_4;
        param_209 = _e436;
        let _e437 = (*dpdx_3);
        param_210 = _e437;
        let _e438 = (*dpdy_3);
        param_211 = _e438;
        let _e439 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_208), (&param_209), (&param_210), (&param_211));
        let _e440 = clouds;
        return (_e439 * _e440);
    }
    let _e442 = world_1;
    param_212 = _e442;
    let _e443 = b_4;
    param_213 = _e443;
    let _e444 = (*dpdx_3);
    param_214 = _e444;
    let _e445 = (*dpdy_3);
    param_215 = _e445;
    let _e446 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_212), (&param_213), (&param_214), (&param_215));
    mapped = _e446;
    let _e447 = mapped;
    if (_e447 > 0f) {
        let _e449 = mapped;
        let _e450 = world_1;
        param_216 = _e450;
        let _e451 = b_4;
        param_217 = _e451;
        let _e452 = l_7;
        param_218 = _e452;
        let _e453 = (*dpdx_3);
        param_219 = _e453;
        let _e454 = (*dpdy_3);
        param_220 = _e454;
        let _e455 = (*depthSlope_1);
        param_221 = _e455;
        let _e456 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221));
        let _e458 = clouds;
        local_38 = ((_e449 * _e456) * _e458);
    } else {
        local_38 = 0f;
    }
    let _e460 = local_38;
    return _e460;
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_222: vec2<f32>;
    var center_2: vec2<f32>;
    var param_223: vec2<f32>;
    var age: f32;
    var d_23: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_39: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e325 = layer_6;
        if (_e325 < 2i) {
            let _e327 = (*xz_1);
            let _e329 = layer_6;
            let _e332 = layer_6;
            p_14 = ((_e327 * 3.1f) + vec2<f32>((f32(_e329) * 17.3f), (f32(_e332) * 7.9f)));
            let _e337 = p_14;
            cell_3 = floor(_e337);
            let _e339 = cell_3;
            let _e340 = layer_6;
            param_222 = (_e339 + vec2((f32(_e340) * 31f)));
            let _e345 = hash21_u0028_vf2_u003b((&param_222));
            seed = _e345;
            let _e346 = cell_3;
            let _e349 = seed;
            let _e350 = cell_3;
            param_223 = (_e350 + vec2(5.7f));
            let _e353 = hash21_u0028_vf2_u003b((&param_223));
            center_2 = ((_e346 + vec2(0.25f)) + (vec2<f32>(_e349, _e353) * 0.5f));
            let _e357 = (*time_2);
            let _e359 = seed;
            age = fract(((_e357 * 1.1f) + (_e359 * 7.3f)));
            let _e363 = p_14;
            let _e364 = center_2;
            d_23 = (_e363 - _e364);
            let _e366 = d_23;
            r_3 = length(_e366);
            let _e368 = r_3;
            let _e369 = age;
            ring = (_e368 - (_e369 * 0.45f));
            let _e372 = ring;
            let _e375 = ring;
            let _e377 = ring;
            let _e382 = age;
            wave = ((sin((_e372 * 42f)) * exp(((-(_e375) * _e377) * 160f))) * (1f - _e382));
            let _e385 = r_3;
            if (_e385 > 0.0001f) {
                let _e387 = d_23;
                let _e388 = r_3;
                let _e391 = wave;
                local_39 = ((_e387 / vec2(_e388)) * _e391);
            } else {
                local_39 = vec2<f32>(0f, 0f);
            }
            let _e393 = local_39;
            let _e394 = slope_2;
            slope_2 = (_e394 + _e393);
            continue;
        } else {
            break;
        }
        continuing {
            let _e396 = layer_6;
            layer_6 = (_e396 + 1i);
        }
    }
    let _e398 = slope_2;
    return (_e398 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_224: vec3<f32>;
    var cover_2: f32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: i32;
    var wet: f32;
    var snow: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_231: vec2<f32>;
    var param_232: vec2<f32>;
    var param_233: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_40: vec2<f32>;
    var param_234: vec2<f32>;
    var param_235: f32;
    var level: f32;
    var lying: f32;
    var param_236: vec2<f32>;

    let _e343 = world_1;
    param_224 = _e343;
    let _e344 = shelterCover_u0028_vf3_u003b((&param_224));
    boxes = _e344;
    let _e345 = boxes;
    let _e346 = world_1;
    param_225 = _e346;
    let _e347 = (*geometric);
    param_226 = _e347;
    param_227 = 0i;
    let _e348 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_225), (&param_226), (&param_227));
    cover_2 = max(_e345, _e348);
    let _e353 = unnamed_1.weatherData[0i][0u];
    let _e357 = unnamed_1.weatherData[1i][0u];
    let _e358 = cover_2;
    wet = mix(_e353, _e357, _e358);
    snow = 0f;
    let _e363 = unnamed_1.weatherData[0i][2u];
    let _e367 = unnamed_1.weatherData[1i][1u];
    if ((_e363 + _e367) > 0f) {
        let _e373 = unnamed_1.weatherData[0i][2u];
        let _e377 = unnamed_1.weatherData[1i][1u];
        let _e378 = boxes;
        let _e379 = world_1;
        param_228 = _e379;
        let _e380 = (*geometric);
        param_229 = _e380;
        param_230 = 1i;
        let _e381 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_228), (&param_229), (&param_230));
        snow = mix(_e373, _e377, max(_e378, _e381));
    }
    let _e387 = unnamed_1.weatherData[0i][1u];
    let _e388 = cover_2;
    puddles = (_e387 * (1f - _e388));
    let _e394 = unnamed_1.weatherData[20i][3u];
    let _e395 = cover_2;
    rings = (_e394 * (1f - _e395));
    let _e399 = (*geometric)[1u];
    up = clamp(_e399, 0f, 1f);
    let _e401 = world_1;
    let _e406 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e401.xz / vec2(max(_e406, 0.001f)));
    let _e410 = xz_2;
    param_231 = _e410;
    let _e411 = noise2_u0028_vf2_u003b((&param_231));
    let _e413 = xz_2;
    param_232 = ((_e413 * 2.7f) + vec2(3.1f));
    let _e417 = noise2_u0028_vf2_u003b((&param_232));
    let _e420 = xz_2;
    param_233 = ((_e420 * 7.3f) + vec2(1.7f));
    let _e424 = noise2_u0028_vf2_u003b((&param_233));
    pattern = (((0.62f * _e411) + (0.26f * _e417)) + (0.12f * _e424));
    let _e427 = wet;
    if (_e427 > 0f) {
        let _e429 = wet;
        let _e430 = up;
        let _e434 = pattern;
        w_1 = ((_e429 * (0.45f + (0.55f * _e430))) * (0.85f + (0.3f * _e434)));
        let _e438 = w_1;
        w_1 = clamp(_e438, 0f, 1f);
        let _e440 = w_1;
        let _e442 = (*metallic_4);
        let _e446 = (*base_7);
        (*base_7) = (_e446 * (1f - ((0.5f * _e440) * (1f - _e442))));
        let _e448 = (*roughness_9);
        let _e449 = (*roughness_9);
        let _e451 = w_1;
        (*roughness_9) = mix(_e448, min(_e449, 0.12f), _e451);
    }
    let _e453 = puddles;
    let _e455 = up;
    if ((_e453 > 0f) && (_e455 > 0.9f)) {
        let _e458 = puddles;
        let _e461 = puddles;
        let _e464 = pattern;
        let _e467 = up;
        water = (smoothstep(((1f - _e458) - 0.04f), ((1f - _e461) + 0.04f), (1f - _e464)) * smoothstep(0.9f, 0.97f, _e467));
        let _e470 = water;
        let _e472 = (*metallic_4);
        let _e476 = (*base_7);
        (*base_7) = (_e476 * (1f - ((0.35f * _e470) * (1f - _e472))));
        let _e478 = (*metallic_4);
        let _e479 = water;
        (*metallic_4) = mix(_e478, 0f, _e479);
        let _e481 = (*roughness_9);
        let _e482 = water;
        (*roughness_9) = mix(_e481, 0.02f, _e482);
        let _e484 = (*ao_2);
        let _e485 = water;
        (*ao_2) = mix(_e484, 1f, _e485);
        let _e487 = rings;
        if (_e487 > 0f) {
            let _e489 = rings;
            let _e490 = world_1;
            param_234 = _e490.xz;
            let _e494 = unnamed.camera[3u];
            param_235 = _e494;
            let _e495 = ripples_u0028_vf2_u003b_f1_u003b((&param_234), (&param_235));
            local_40 = (_e495 * _e489);
        } else {
            local_40 = vec2<f32>(0f, 0f);
        }
        let _e497 = local_40;
        slope_3 = _e497;
        let _e498 = (*n_18);
        let _e500 = slope_3[0u];
        let _e503 = slope_3[1u];
        let _e507 = water;
        (*n_18) = normalize(mix(_e498, normalize(vec3<f32>(-(_e500), 1f, -(_e503))), vec3(_e507)));
    }
    let _e511 = snow;
    if (_e511 > 0f) {
        let _e513 = up;
        level = smoothstep(0.35f, 0.8f, _e513);
        let _e515 = level;
        let _e516 = snow;
        let _e519 = snow;
        let _e522 = pattern;
        let _e525 = world_1;
        param_236 = (_e525.xz * 9.1f);
        let _e528 = noise2_u0028_vf2_u003b((&param_236));
        lying = (_e515 * smoothstep(((1f - _e516) - 0.1f), ((1f - _e519) + 0.1f), ((1f - (0.5f * _e522)) - (0.5f * _e528))));
        let _e533 = lying;
        snowCover = _e533;
        let _e534 = (*base_7);
        let _e535 = lying;
        (*base_7) = mix(_e534, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e535));
        let _e538 = (*metallic_4);
        let _e539 = lying;
        (*metallic_4) = mix(_e538, 0f, _e539);
        let _e541 = (*roughness_9);
        let _e542 = lying;
        (*roughness_9) = mix(_e541, 0.7f, _e542);
        let _e544 = (*ao_2);
        let _e545 = lying;
        (*ao_2) = mix(_e544, 1f, _e545);
        let _e547 = (*n_18);
        let _e548 = (*geometric);
        let _e549 = lying;
        (*n_18) = normalize(mix(_e547, _e548, vec3(_e549)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;

    let _e316 = coord_1;
    let _e318 = dpdx(_e316.xy);
    uvX = _e318;
    let _e319 = coord_1;
    let _e321 = dpdy(_e319.xy);
    uvY = _e321;
    let _e323 = uvX[0u];
    let _e325 = uvY[1u];
    let _e328 = uvX[1u];
    let _e330 = uvY[0u];
    det_1 = ((_e323 * _e325) - (_e328 * _e330));
    let _e333 = (*dpdy_4);
    let _e335 = uvX[0u];
    let _e337 = (*dpdx_4);
    let _e339 = uvY[0u];
    let _e342 = det_1;
    param_237 = (((_e333 * _e335) - (_e337 * _e339)) * select(1f, -1f, (_e342 < 0f)));
    param_238 = vec3<f32>(0f, 1f, 0f);
    let _e346 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
    return _e346;
}

fn backFace_u0028_() -> bool {
    let _e309 = gl_FrontFacing_1;
    let _e311 = mapRegion_1[3u];
    return (_e309 == ((i32(_e311) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_41: vec2<f32>;

    let _e312 = mapRegion_1[1u];
    let _e314 = (*bit);
    if ((i32(_e312) & _e314) != 0i) {
        let _e317 = coord_1;
        local_41 = _e317.zw;
    } else {
        let _e319 = coord_1;
        local_41 = _e319.xy;
    }
    let _e321 = local_41;
    return _e321;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e311 = mapRegion_1[0u];
    let _e313 = (*bit_1);
    return ((i32(_e311) & _e313) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_239: i32;
    var param_240: i32;
    var flags: i32;
    var mode: i32;
    var phi_467_: bool;
    var phi_481_: bool;

    let _e315 = unnamed.baseFactor;
    let _e316 = albedo_1;
    base_8 = (_e315 * _e316);
    param_239 = 1i;
    let _e318 = hasMap_u0028_i1_u003b((&param_239));
    if _e318 {
        param_240 = 1i;
        let _e319 = mapUV_u0028_i1_u003b((&param_240));
        let _e320 = textureSample(baseMapTexture, baseMapSampler, _e319);
        let _e321 = base_8;
        base_8 = (_e321 * _e320);
    }
    let _e324 = mapRegion_1[3u];
    flags = i32(_e324);
    let _e326 = flags;
    mode = (_e326 & 3i);
    let _e328 = flags;
    let _e330 = ((_e328 & 4i) == 0i);
    phi_467_ = _e330;
    if _e330 {
        let _e331 = backFace_u0028_();
        phi_467_ = _e331;
    }
    let _e333 = phi_467_;
    if _e333 {
        discard;
    }
    let _e334 = mode;
    let _e335 = (_e334 == 1i);
    phi_481_ = _e335;
    if _e335 {
        let _e337 = base_8[3u];
        let _e339 = mapRegion_1[2u];
        phi_481_ = (_e337 < _e339);
    }
    let _e342 = phi_481_;
    if _e342 {
        discard;
    }
    let _e343 = mode;
    if (_e343 != 2i) {
        base_8[3u] = 1f;
    }
    let _e346 = base_8;
    return _e346;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_19: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_241: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_42: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;

    let _e326 = world_1;
    let _e327 = dpdx(_e326);
    dx = _e327;
    let _e328 = world_1;
    let _e329 = dpdy(_e328);
    dy = _e329;
    param_241 = 2i;
    let _e330 = mapUV_u0028_i1_u003b((&param_241));
    normalUV = _e330;
    let _e331 = normalUV;
    let _e332 = dpdx(_e331);
    uvX_1 = _e332;
    let _e333 = normalUV;
    let _e334 = dpdy(_e333);
    uvY_1 = _e334;
    let _e336 = uvX_1[0u];
    let _e338 = uvY_1[1u];
    let _e341 = uvX_1[1u];
    let _e343 = uvY_1[0u];
    det_2 = ((_e336 * _e338) - (_e341 * _e343));
    let _e346 = det_2;
    let _e347 = det_2;
    let _e349 = uvX_1;
    let _e350 = uvX_1;
    let _e353 = uvY_1;
    let _e354 = uvY_1;
    if ((_e346 * _e347) <= ((0.0000000001f * dot(_e349, _e350)) * dot(_e353, _e354))) {
        let _e358 = (*n_19);
        return _e358;
    }
    let _e359 = dx;
    let _e361 = uvY_1[1u];
    let _e363 = dy;
    let _e365 = uvX_1[1u];
    let _e368 = det_2;
    du = (((_e359 * _e361) - (_e363 * _e365)) * sign(_e368));
    let _e371 = dy;
    let _e373 = uvX_1[0u];
    let _e375 = dx;
    let _e377 = uvY_1[0u];
    let _e380 = det_2;
    dv = (((_e371 * _e373) - (_e375 * _e377)) * sign(_e380));
    let _e383 = du;
    let _e384 = (*n_19);
    let _e385 = (*n_19);
    let _e386 = du;
    tangent = (_e383 - (_e384 * dot(_e385, _e386)));
    let _e390 = tangent;
    let _e391 = tangent;
    let _e393 = du;
    let _e394 = du;
    if (dot(_e390, _e391) <= (0.0000000001f * dot(_e393, _e394))) {
        let _e398 = (*n_19);
        return _e398;
    }
    let _e399 = tangent;
    tangent = normalize(_e399);
    let _e401 = (*n_19);
    let _e402 = tangent;
    bitangent = cross(_e401, _e402);
    let _e404 = bitangent;
    let _e405 = dv;
    handedness = dot(_e404, _e405);
    let _e407 = handedness;
    let _e408 = handedness;
    let _e410 = dv;
    let _e411 = dv;
    if ((_e407 * _e408) <= (0.0000000001f * dot(_e410, _e411))) {
        let _e415 = (*n_19);
        return _e415;
    }
    let _e416 = (*sampleRGB);
    local_42 = ((_e416 * 2f) - vec3(1f));
    let _e422 = unnamed.emissionNormal[3u];
    let _e423 = local_42;
    let _e425 = (_e423.xy * _e422);
    local_42[0u] = _e425.x;
    local_42[1u] = _e425.y;
    let _e430 = tangent;
    let _e432 = local_42[0u];
    let _e434 = bitangent;
    let _e435 = handedness;
    let _e439 = local_42[1u];
    let _e442 = (*n_19);
    let _e444 = local_42[2u];
    param_242 = (((_e430 * _e432) + ((_e434 * sign(_e435)) * _e439)) + (_e442 * _e444));
    let _e447 = (*n_19);
    param_243 = _e447;
    let _e448 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_242), (&param_243));
    return _e448;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_246: i32;
    var encoded: vec3<f32>;
    var param_247: i32;
    var xy: vec2<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: i32;
    var param_251: i32;
    var param_252: i32;
    var param_253: i32;
    var param_254: i32;
    var param_255: i32;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_43: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: f32;
    var param_264: f32;
    var param_265: f32;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var transmittedFraction: f32;
    var local_44: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var l_8: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var local_45: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var local_46: f32;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: vec2<f32>;
    var param_284: f32;
    var param_285: vec3<f32>;
    var param_286: f32;
    var param_287: f32;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: f32;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: f32;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: f32;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: f32;
    var param_305: f32;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_47: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_309: i32;
    var entry_1: vec2<f32>;
    var local_48: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_310: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_311: i32;
    var intensity_1: vec4<f32>;
    var param_312: i32;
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
    var param_313: i32;
    var param_314: i32;
    var param_315: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_316: i32;
    var settings_1: vec4<f32>;
    var param_317: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_318: f32;
    var param_319: bool;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var param_323: f32;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_327: f32;
    var param_328: f32;
    var param_329: vec3<f32>;
    var param_330: f32;
    var param_331: f32;
    var param_332: f32;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: vec3<f32>;
    var param_348: f32;
    var param_349: f32;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: vec3<f32>;
    var param_355: f32;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: f32;
    var param_359: f32;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_49: f32;
    var reflection_2: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: f32;
    var param_366: f32;
    var param_367: f32;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var param_373: f32;
    var param_374: f32;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: f32;
    var param_380: f32;
    var param_381: vec3<f32>;
    var view_1: i32;
    var param_382: i32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: f32;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: f32;
    var radiance: vec3<f32>;
    var param_390: vec3<f32>;
    var fresnelLoss: f32;
    var param_391: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: f32;
    var param_394: vec3<f32>;
    var phi_7616_: bool;
    var phi_7693_: bool;
    var phi_7803_: bool;
    var phi_7811_: bool;
    var phi_7823_: bool;
    var phi_7838_: bool;

    let _e549 = unnamed.emissionNormal;
    emission = _e549.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e551 = surfaceNormal_1;
    param_244 = _e551;
    param_245 = vec3<f32>(0f, 1f, 0f);
    let _e552 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    n_20 = _e552;
    let _e553 = world_1;
    let _e554 = dpdx(_e553);
    dpdx_5 = _e554;
    let _e555 = world_1;
    let _e556 = dpdy(_e555);
    dpdy_5 = _e556;
    let _e558 = gl_FragCoord_1[2u];
    let _e559 = dpdx(_e558);
    let _e561 = gl_FragCoord_1[2u];
    let _e562 = dpdy(_e561);
    depthSlope_2 = vec2<f32>(_e559, _e562);
    param_246 = 2i;
    let _e564 = hasMap_u0028_i1_u003b((&param_246));
    if _e564 {
        param_247 = 2i;
        let _e565 = mapUV_u0028_i1_u003b((&param_247));
        let _e566 = textureSample(normalMapTexture, normalMapSampler, _e565);
        encoded = _e566.xyz;
        let _e569 = mapRegion_1[3u];
        if ((i32(_e569) & 16i) != 0i) {
            let _e573 = encoded;
            xy = ((_e573.xy * 2f) - vec2(1f));
            let _e578 = xy;
            let _e579 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e578, _e579))))));
        }
        let _e587 = n_20;
        param_248 = _e587;
        let _e588 = encoded;
        param_249 = _e588;
        let _e589 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
        n_20 = _e589;
    }
    param_250 = 4i;
    let _e590 = hasMap_u0028_i1_u003b((&param_250));
    if _e590 {
        param_251 = 4i;
        let _e591 = mapUV_u0028_i1_u003b((&param_251));
        let _e592 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e591);
        let _e593 = _e592.yz;
        orm[1u] = _e593.x;
        orm[2u] = _e593.y;
    }
    param_252 = 8i;
    let _e598 = hasMap_u0028_i1_u003b((&param_252));
    if _e598 {
        param_253 = 8i;
        let _e599 = mapUV_u0028_i1_u003b((&param_253));
        let _e600 = textureSample(occlusionMapTexture, occlusionMapSampler, _e599);
        orm[0u] = _e600.x;
    }
    param_254 = 16i;
    let _e603 = hasMap_u0028_i1_u003b((&param_254));
    if _e603 {
        param_255 = 16i;
        let _e604 = mapUV_u0028_i1_u003b((&param_255));
        let _e605 = textureSample(emissiveMapTexture, emissiveMapSampler, _e604);
        let _e607 = emission;
        emission = (_e607 * _e605.xyz);
    }
    let _e609 = mappedBase_u0028_();
    base_9 = _e609;
    let _e610 = backFace_u0028_();
    if _e610 {
        let _e611 = n_20;
        n_20 = -(_e611);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e615 = unnamed.drawFiber[3u];
    isStrand = (_e615 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e617 = isStrand;
    if _e617 {
        let _e620 = unnamed.drawFiber[3u];
        if (_e620 > 1.5f) {
            let _e622 = surfaceNormal_1;
            param_256 = _e622;
            param_257 = vec3<f32>(0f, 1f, 0f);
            let _e623 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_256), (&param_257));
            local_43 = _e623;
        } else {
            let _e624 = dpdx_5;
            param_258 = _e624;
            let _e625 = dpdy_5;
            param_259 = _e625;
            let _e626 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_258), (&param_259));
            local_43 = _e626;
        }
        let _e627 = local_43;
        strand = _e627;
    }
    let _e629 = unnamed.drawScatter;
    scatter_2 = _e629.xyz;
    let _e632 = metalRoughOcclusion[0u];
    let _e634 = orm[2u];
    metallic_5 = clamp((_e632 * _e634), 0f, 1f);
    let _e638 = metalRoughOcclusion[1u];
    let _e640 = orm[1u];
    roughness_10 = clamp((_e638 * _e640), 0.045f, 1f);
    let _e644 = orm[0u];
    let _e646 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e644, _e646);
    let _e649 = unnamed.drawThin;
    thin = _e649.xyz;
    let _e654 = unnamed_1.weatherData[1i][3u];
    let _e655 = (_e654 > 0f);
    phi_7616_ = _e655;
    if !(_e655) {
        let _e659 = unnamed_1.weatherData[0i];
        let _e662 = unnamed_1.weatherData[0i];
        let _e667 = unnamed_1.weatherData[1i][0u];
        let _e672 = unnamed_1.weatherData[1i][1u];
        phi_7616_ = (((dot(_e659, _e662) + _e667) + _e672) > 0f);
    }
    let _e676 = phi_7616_;
    weather = _e676;
    if NO_WEATHER {
        weather = false;
    }
    let _e677 = weather;
    if _e677 {
        let _e678 = base_9;
        b_5 = _e678.xyz;
        let _e680 = surfaceNormal_1;
        param_260 = _e680;
        param_261 = vec3<f32>(0f, 1f, 0f);
        let _e681 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_260), (&param_261));
        let _e682 = b_5;
        param_262 = _e682;
        let _e683 = metallic_5;
        param_263 = _e683;
        let _e684 = roughness_10;
        param_264 = _e684;
        let _e685 = ao_3;
        param_265 = _e685;
        let _e686 = n_20;
        param_266 = _e686;
        param_267 = _e681;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267));
        let _e687 = param_262;
        b_5 = _e687;
        let _e688 = param_263;
        metallic_5 = _e688;
        let _e689 = param_264;
        roughness_10 = _e689;
        let _e690 = param_265;
        ao_3 = _e690;
        let _e691 = param_266;
        n_20 = _e691;
        let _e692 = b_5;
        base_9[0u] = _e692.x;
        base_9[1u] = _e692.y;
        base_9[2u] = _e692.z;
    }
    let _e702 = unnamed_1.localLights[2i][3u];
    if (_e702 > 0.5f) {
        let _e705 = metalRoughOcclusion[3u];
        let _e707 = metallic_5;
        local_44 = (clamp(_e705, 0f, 1f) * (1f - _e707));
    } else {
        local_44 = 0f;
    }
    let _e710 = local_44;
    transmittedFraction = _e710;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e711 = base_9;
    let _e713 = transmittedFraction;
    shadedBase = (_e711.xyz * (1f - _e713));
    let _e716 = metallic_5;
    let _e718 = snowCover;
    let _e721 = scatter_2;
    scatter_2 = (_e721 * ((1f - _e716) * (1f - _e718)));
    let _e725 = unnamed.drawScatter[3u];
    let _e726 = (_e725 > 0f);
    phi_7693_ = _e726;
    if _e726 {
        let _e727 = scatter_2;
        phi_7693_ = any((_e727 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e731 = phi_7693_;
    isSoft = _e731;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e732 = surfaceNormal_1;
    param_268 = _e732;
    let _e733 = n_20;
    param_269 = _e733;
    let _e734 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_268), (&param_269));
    smoothNormal_1 = _e734;
    let _e735 = backFace_u0028_();
    if _e735 {
        let _e736 = smoothNormal_1;
        smoothNormal_1 = -(_e736);
    }
    let _e738 = snowCover;
    if (_e738 > 0.5f) {
        isStrand = false;
    }
    let _e740 = isSoft;
    if _e740 {
        let _e743 = unnamed.drawScatter[3u];
        lightDepth = _e743;
        let _e744 = smoothNormal_1;
        let _e747 = unnamed.drawScatter[3u];
        shadowOffset = (_e744 * _e747);
    }
    let _e749 = isStrand;
    if _e749 {
        isSoft = false;
        let _e752 = unnamed.drawFiber[2u];
        lightDepth = _e752;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e753 = metallic_5;
    let _e755 = snowCover;
    let _e758 = thin;
    thin = (_e758 * ((1f - _e753) * (1f - _e755)));
    let _e760 = thin;
    translucent = any((_e760 > vec3<f32>(0f, 0f, 0f)));
    let _e763 = shadedBase;
    let _e764 = thin;
    let _e769 = shadedBase;
    shadedBase = (_e769 / max(vec3<f32>(1f, 1f, 1f), (_e763 * (vec3(1f) + _e764))));
    let _e771 = shadedBase;
    let _e772 = thin;
    farBase = (_e771 * _e772);
    let _e775 = unnamed.camera;
    let _e777 = world_1;
    param_270 = (_e775.xyz - _e777);
    let _e779 = n_20;
    param_271 = _e779;
    let _e780 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
    v_13 = _e780;
    let _e782 = unnamed.sun;
    param_272 = _e782.xyz;
    param_273 = vec3<f32>(0f, 0f, 0f);
    let _e784 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    l_8 = _e784;
    let _e785 = isStrand;
    if _e785 {
        let _e788 = unnamed.drawFiber[3u];
        if (_e788 > 1.5f) {
            let _e790 = strand;
            let _e791 = v_13;
            param_274 = (_e790 + (_e791 * 0.5f));
            let _e794 = strand;
            param_275 = _e794;
            let _e795 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
            local_45 = _e795;
        } else {
            let _e796 = v_13;
            let _e797 = strand;
            let _e798 = v_13;
            let _e799 = strand;
            param_276 = (_e796 - (_e797 * dot(_e798, _e799)));
            let _e803 = n_20;
            param_277 = _e803;
            let _e804 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_276), (&param_277));
            local_45 = _e804;
        }
        let _e805 = local_45;
        n_20 = _e805;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7803_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e809 = unnamed_1.cascadeView[3u];
        phi_7803_ = (_e809 < 0.5f);
    }
    let _e812 = phi_7803_;
    phi_7811_ = _e812;
    if !(_e812) {
        let _e814 = n_20;
        let _e815 = l_8;
        phi_7811_ = (dot(_e814, _e815) > 0f);
    }
    let _e819 = phi_7811_;
    let _e820 = translucent;
    let _e822 = isSoft;
    let _e824 = isStrand;
    let _e825 = (((_e819 || _e820) || _e822) || _e824);
    phi_7823_ = _e825;
    if !(_e825) {
        let _e827 = debugView_u0028_();
        phi_7823_ = (_e827 == 9i);
    }
    let _e830 = phi_7823_;
    if _e830 {
        let _e831 = surfaceNormal_1;
        param_278 = _e831;
        let _e832 = n_20;
        param_279 = _e832;
        let _e833 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
        let _e834 = translucent;
        phi_7838_ = _e834;
        if _e834 {
            let _e835 = n_20;
            let _e836 = l_8;
            phi_7838_ = (dot(_e835, _e836) < 0f);
        }
        let _e840 = phi_7838_;
        if _e840 {
            let _e843 = unnamed.drawThin[3u];
            local_46 = _e843;
        } else {
            local_46 = 0f;
        }
        param_280 = _e833;
        let _e844 = dpdx_5;
        param_281 = _e844;
        let _e845 = dpdy_5;
        param_282 = _e845;
        let _e846 = depthSlope_2;
        param_283 = _e846;
        let _e847 = local_46;
        param_284 = _e847;
        let _e848 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_280), (&param_281), (&param_282), (&param_283), (&param_284));
        shadow_3 = _e848;
        let _e849 = shadow_3;
        if (_e849 > 0f) {
            let _e851 = isStrand;
            if _e851 {
                let _e852 = shadedBase;
                param_285 = _e852;
                let _e853 = roughness_10;
                param_286 = _e853;
                param_287 = 1f;
                let _e854 = strand;
                param_288 = _e854;
                let _e855 = v_13;
                param_289 = _e855;
                let _e856 = l_8;
                param_290 = _e856;
                let _e857 = shadow_3;
                param_291 = _e857;
                let _e858 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291));
                direct_1 = _e858;
            } else {
                let _e859 = isSoft;
                if _e859 {
                    let _e860 = shadedBase;
                    param_292 = _e860;
                    let _e861 = roughness_10;
                    param_293 = _e861;
                    param_294 = 1f;
                    let _e862 = scatter_2;
                    param_295 = _e862;
                    let _e863 = n_20;
                    param_296 = _e863;
                    let _e864 = smoothNormal_1;
                    param_297 = _e864;
                    let _e865 = v_13;
                    param_298 = _e865;
                    let _e866 = l_8;
                    param_299 = _e866;
                    let _e867 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299));
                    let _e868 = shadow_3;
                    param_300 = _e868;
                    let _e869 = scatter_2;
                    param_301 = _e869;
                    let _e870 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_300), (&param_301));
                    let _e871 = shadow_3;
                    direct_1 = (_e867 * (_e870 / vec3(_e871)));
                } else {
                    let _e875 = shadedBase;
                    param_302 = _e875;
                    let _e876 = metallic_5;
                    param_303 = _e876;
                    let _e877 = roughness_10;
                    param_304 = _e877;
                    param_305 = 1f;
                    let _e878 = n_20;
                    param_306 = _e878;
                    let _e879 = v_13;
                    param_307 = _e879;
                    let _e880 = l_8;
                    param_308 = _e880;
                    let _e881 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307), (&param_308));
                    direct_1 = _e881;
                }
            }
            let _e882 = translucent;
            if _e882 {
                let _e883 = farBase;
                let _e884 = n_20;
                let _e885 = l_8;
                let _e891 = direct_1;
                direct_1 = (_e891 + (_e883 * (0.96f * max(-(dot(_e884, _e885)), 0f))));
            }
            let _e895 = unnamed_1.skyLight[0i];
            let _e897 = shadow_3;
            let _e899 = direct_1;
            direct_1 = (_e899 * (_e895.xyz * _e897));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e904 = unnamed_1.localLights[0i][0u];
    clustered = (_e904 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e906 = clustered;
    if _e906 {
        let _e909 = unnamed_1.localLights[1i];
        grid_3 = _e909;
        let _e912 = unnamed_1.localLights[2i];
        slices = _e912;
        let _e913 = screenPosition;
        let _e916 = screenPosition[2u];
        ndc_6 = (_e913.xy / vec2(_e916));
        let _e919 = ndc_6;
        let _e923 = grid_3;
        let _e927 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e919 * 0.5f) + vec2(0.5f)) * _e923.xy)), vec2<f32>(0f, 0f), (_e927.xy - vec2(1f))));
        let _e933 = world_1;
        let _e935 = unnamed.camera;
        range_3 = length((_e933 - _e935.xyz));
        let _e939 = range_3;
        let _e941 = slices[0u];
        if (_e939 <= _e941) {
            local_47 = 0i;
        } else {
            let _e943 = range_3;
            let _e945 = slices[0u];
            let _e949 = slices[1u];
            local_47 = i32(floor((log((_e943 / _e945)) * _e949)));
        }
        let _e953 = local_47;
        slice = _e953;
        let _e954 = slice;
        let _e956 = grid_3[2u];
        if (_e954 < i32(_e956)) {
            let _e959 = slice;
            let _e961 = grid_3[1u];
            let _e965 = tile_3[1u];
            let _e968 = grid_3[0u];
            let _e972 = tile_3[0u];
            cluster = ((((_e959 * i32(_e961)) + _e965) * i32(_e968)) + _e972);
            let _e975 = grid_3[3u];
            let _e977 = cluster;
            param_309 = (i32(_e975) + (_e977 / 2i));
            let _e980 = lightTexel_u0028_i1_u003b((&param_309));
            ranges = _e980;
            let _e981 = cluster;
            if ((_e981 & 1i) == 0i) {
                let _e984 = ranges;
                local_48 = _e984.xy;
            } else {
                let _e986 = ranges;
                local_48 = _e986.zw;
            }
            let _e988 = local_48;
            entry_1 = _e988;
            let _e990 = entry_1[0u];
            first_2 = i32(_e990);
            let _e993 = entry_1[1u];
            count_5 = i32(_e993);
        }
    }
    k_3 = 0i;
    loop {
        let _e995 = k_3;
        let _e996 = count_5;
        if (_e995 < _e996) {
            let _e998 = first_2;
            let _e999 = k_3;
            item = (_e998 + _e999);
            let _e1004 = unnamed_1.localLights[2i][2u];
            let _e1006 = item;
            param_310 = (i32(_e1004) + (_e1006 / 4i));
            let _e1009 = lightTexel_u0028_i1_u003b((&param_310));
            let _e1010 = item;
            let _e1011 = (_e1010 & 3i);
            i_7 = i32(select(select(select(_e1009[0i], _e1009[1i], (1i == _e1011)), _e1009[2i], (2i == _e1011)), _e1009[3i], (3i == _e1011)));
            let _e1027 = i_7;
            offset_14 = (4i * _e1027);
            let _e1029 = offset_14;
            param_311 = _e1029;
            let _e1030 = lightTexel_u0028_i1_u003b((&param_311));
            source = _e1030;
            let _e1031 = offset_14;
            param_312 = (_e1031 + 1i);
            let _e1033 = lightTexel_u0028_i1_u003b((&param_312));
            intensity_1 = _e1033;
            let _e1034 = intensity_1;
            if !(any((_e1034.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1039 = source;
            let _e1041 = world_1;
            delta_1 = (_e1039.xyz - _e1041);
            let _e1043 = delta_1;
            let _e1044 = delta_1;
            d2_ = dot(_e1043, _e1044);
            let _e1047 = source[3u];
            let _e1049 = source[3u];
            r2_ = (_e1047 * _e1049);
            let _e1051 = d2_;
            let _e1053 = d2_;
            let _e1054 = r2_;
            if ((_e1051 <= 0.00000000000000000001f) || (_e1053 >= _e1054)) {
                continue;
            }
            let _e1057 = delta_1;
            let _e1058 = d2_;
            toward = (_e1057 * inverseSqrt(_e1058));
            let _e1062 = intensity_1[3u];
            spot_1 = (_e1062 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1065 = intensity_1[3u];
            if (abs((_e1065 - 0.5f)) > 1f) {
                let _e1072 = unnamed_1.localLights[1i][3u];
                let _e1074 = i_7;
                let _e1078 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1072) + (3i * (_e1074 - i32(_e1078))));
                let _e1083 = moreAt;
                param_313 = _e1083;
                let _e1084 = lightTexel_u0028_i1_u003b((&param_313));
                lampMore = _e1084;
                let _e1086 = lampMore[0u];
                let _e1090 = unnamed.drawLayers[0u];
                if ((i32(_e1086) & i32(_e1090)) == 0i) {
                    continue;
                }
                let _e1095 = lampMore[2u];
                isArea = (_e1095 > 0f);
                let _e1097 = isArea;
                if _e1097 {
                    spot_1 = false;
                    let _e1098 = moreAt;
                    param_314 = (_e1098 + 1i);
                    let _e1100 = lightTexel_u0028_i1_u003b((&param_314));
                    areaSide_2 = _e1100;
                    let _e1101 = moreAt;
                    param_315 = (_e1101 + 2i);
                    let _e1103 = lightTexel_u0028_i1_u003b((&param_315));
                    areaRise_2 = _e1103;
                }
            }
            let _e1104 = translucent;
            let _e1105 = isSoft;
            let _e1107 = isStrand;
            litThrough = ((_e1104 || _e1105) || _e1107);
            let _e1109 = n_20;
            let _e1110 = toward;
            let _e1113 = litThrough;
            let _e1116 = isArea;
            if (((dot(_e1109, _e1110) <= 0f) && !(_e1113)) && !(_e1116)) {
                continue;
            }
            let _e1119 = d2_;
            let _e1120 = r2_;
            ratio = (_e1119 / _e1120);
            let _e1122 = ratio;
            let _e1123 = ratio;
            cutoff = max(0f, (1f - (_e1122 * _e1123)));
            let _e1127 = cutoff;
            let _e1128 = cutoff;
            let _e1130 = d2_;
            attenuation = ((_e1127 * _e1128) / max(_e1130, 0.0001f));
            let _e1134 = lampMore[1u];
            if (_e1134 != 0f) {
                let _e1136 = d2_;
                let _e1139 = lampMore[1u];
                let _e1141 = attenuation;
                attenuation = (_e1141 * pow(max(_e1136, 0.0001f), _e1139));
            }
            let _e1143 = offset_14;
            param_316 = (_e1143 + 2i);
            let _e1145 = lightTexel_u0028_i1_u003b((&param_316));
            cone = _e1145;
            let _e1146 = offset_14;
            param_317 = (_e1146 + 3i);
            let _e1148 = lightTexel_u0028_i1_u003b((&param_317));
            settings_1 = _e1148;
            shadowSpread_1 = 1f;
            let _e1149 = spot_1;
            if _e1149 {
                let _e1150 = cone;
                let _e1152 = toward;
                angle = dot(_e1150.xyz, -(_e1152));
                let _e1155 = angle;
                let _e1157 = cone[3u];
                if (_e1155 <= _e1157) {
                    continue;
                }
                let _e1160 = settings_1[0u];
                let _e1162 = cone[3u];
                if (_e1160 > _e1162) {
                    let _e1165 = cone[3u];
                    let _e1167 = settings_1[0u];
                    let _e1168 = angle;
                    let _e1170 = attenuation;
                    attenuation = (_e1170 * smoothstep(_e1165, _e1167, _e1168));
                }
                let _e1173 = cone[3u];
                let _e1175 = cone[3u];
                let _e1181 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1173 * _e1175)))) / max(0.001f, _e1181));
                let _e1184 = shadowSpread_1;
                if (_e1184 > 1f) {
                    let _e1186 = shadowSpread_1;
                    let _e1187 = angle;
                    shadowSpread_1 = max(1f, (_e1186 * _e1187));
                }
            }
            seen_1 = 1f;
            let _e1191 = settings_1[1u];
            if (_e1191 > 0.5f) {
                let _e1193 = d2_;
                let _e1196 = settings_1[1u];
                param_318 = _e1196;
                let _e1197 = spot_1;
                param_319 = _e1197;
                let _e1198 = source;
                param_320 = _e1198.xyz;
                let _e1200 = toward;
                param_321 = _e1200;
                param_322 = sqrt(_e1193);
                let _e1201 = shadowSpread_1;
                param_323 = _e1201;
                let _e1202 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323));
                seen_1 = _e1202;
            }
            let _e1203 = seen_1;
            let _e1204 = attenuation;
            attenuation = (_e1204 * _e1203);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1206 = isArea;
            if _e1206 {
                let _e1207 = cone;
                let _e1209 = toward;
                if (dot(_e1207.xyz, _e1209) >= 0f) {
                    continue;
                }
                let _e1212 = delta_1;
                param_324 = _e1212;
                let _e1213 = areaSide_2;
                param_325 = _e1213.xyz;
                let _e1215 = areaRise_2;
                param_326 = _e1215.xyz;
                let _e1217 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_324), (&param_325), (&param_326));
                areaArriving = _e1217;
                let _e1218 = areaArriving;
                solidAngle_1 = length(_e1218);
                let _e1220 = solidAngle_1;
                if (_e1220 <= 0.000000001f) {
                    continue;
                }
                let _e1222 = areaArriving;
                let _e1223 = solidAngle_1;
                toward = (_e1222 / vec3(_e1223));
                let _e1226 = d2_;
                let _e1228 = solidAngle_1;
                let _e1231 = lampMore[2u];
                let _e1233 = attenuation;
                attenuation = (_e1233 * ((max(_e1226, 0.0001f) * _e1228) / _e1231));
                let _e1235 = n_20;
                let _e1236 = toward;
                areaUpright = dot(_e1235, _e1236);
                let _e1238 = litThrough;
                if !(_e1238) {
                    let _e1240 = solidAngle_1;
                    let _e1242 = areaUpright;
                    param_327 = _e1242;
                    param_328 = (_e1240 / 3.1415927f);
                    let _e1243 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_327), (&param_328));
                    areaRisen = _e1243;
                    let _e1244 = shadedBase;
                    param_329 = _e1244;
                    let _e1245 = metallic_5;
                    param_330 = _e1245;
                    let _e1246 = roughness_10;
                    param_331 = _e1246;
                    let _e1248 = settings_1[3u];
                    param_332 = _e1248;
                    let _e1249 = n_20;
                    param_333 = _e1249;
                    let _e1250 = v_13;
                    param_334 = _e1250;
                    let _e1251 = delta_1;
                    param_335 = _e1251;
                    let _e1252 = areaSide_2;
                    param_336 = _e1252.xyz;
                    let _e1254 = areaRise_2;
                    param_337 = _e1254.xyz;
                    let _e1256 = cone;
                    param_338 = _e1256.xyz;
                    let _e1258 = solidAngle_1;
                    param_339 = _e1258;
                    let _e1259 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
                    lampHighlight = _e1259;
                    let _e1260 = toward;
                    let _e1261 = n_20;
                    let _e1262 = areaUpright;
                    areaLeaning = (_e1260 - (_e1261 * _e1262));
                    let _e1265 = areaLeaning;
                    areaTilt = length(_e1265);
                    let _e1267 = areaTilt;
                    if (_e1267 > 0.00001f) {
                        let _e1269 = n_20;
                        let _e1270 = areaRisen;
                        let _e1272 = areaLeaning;
                        let _e1273 = areaRisen;
                        let _e1274 = areaRisen;
                        let _e1279 = areaTilt;
                        toward = ((_e1269 * _e1270) + (_e1272 * (sqrt(max(0f, (1f - (_e1273 * _e1274)))) / _e1279)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1284 = isStrand;
            if _e1284 {
                let _e1285 = shadedBase;
                param_340 = _e1285;
                let _e1286 = roughness_10;
                param_341 = _e1286;
                let _e1288 = settings_1[3u];
                param_342 = _e1288;
                let _e1289 = strand;
                param_343 = _e1289;
                let _e1290 = v_13;
                param_344 = _e1290;
                let _e1291 = toward;
                param_345 = _e1291;
                let _e1292 = seen_1;
                param_346 = _e1292;
                let _e1293 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
                reflected = _e1293;
            } else {
                let _e1294 = isSoft;
                if _e1294 {
                    let _e1295 = shadedBase;
                    param_347 = _e1295;
                    let _e1296 = roughness_10;
                    param_348 = _e1296;
                    let _e1298 = settings_1[3u];
                    param_349 = _e1298;
                    let _e1299 = scatter_2;
                    param_350 = _e1299;
                    let _e1300 = n_20;
                    param_351 = _e1300;
                    let _e1301 = smoothNormal_1;
                    param_352 = _e1301;
                    let _e1302 = v_13;
                    param_353 = _e1302;
                    let _e1303 = toward;
                    param_354 = _e1303;
                    let _e1304 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353), (&param_354));
                    let _e1305 = seen_1;
                    param_355 = _e1305;
                    let _e1306 = scatter_2;
                    param_356 = _e1306;
                    let _e1307 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_355), (&param_356));
                    let _e1308 = seen_1;
                    reflected = (_e1304 * (_e1307 / vec3(max(_e1308, 0.00001f))));
                } else {
                    let _e1313 = shadedBase;
                    param_357 = _e1313;
                    let _e1314 = metallic_5;
                    param_358 = _e1314;
                    let _e1315 = roughness_10;
                    param_359 = _e1315;
                    let _e1317 = settings_1[3u];
                    param_360 = _e1317;
                    let _e1318 = n_20;
                    param_361 = _e1318;
                    let _e1319 = v_13;
                    param_362 = _e1319;
                    let _e1320 = toward;
                    param_363 = _e1320;
                    let _e1321 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363));
                    reflected = _e1321;
                }
            }
            let _e1322 = lampHighlight;
            let _e1323 = reflected;
            reflected = (_e1323 + _e1322);
            let _e1325 = translucent;
            if _e1325 {
                let _e1326 = farBase;
                let _e1327 = n_20;
                let _e1328 = toward;
                let _e1334 = reflected;
                reflected = (_e1334 + (_e1326 * (0.96f * max(-(dot(_e1327, _e1328)), 0f))));
            }
            let _e1336 = reflected;
            let _e1337 = intensity_1;
            let _e1340 = attenuation;
            let _e1343 = direct_1;
            direct_1 = (_e1343 + ((_e1336 * _e1337.xyz) * (_e1340 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1345 = k_3;
            k_3 = (_e1345 + 1i);
        }
    }
    let _e1347 = isStrand;
    if _e1347 {
        let _e1348 = roughness_10;
        local_49 = max(_e1348, 0.8f);
    } else {
        let _e1350 = roughness_10;
        local_49 = _e1350;
    }
    let _e1351 = shadedBase;
    param_364 = _e1351;
    let _e1352 = metallic_5;
    param_365 = _e1352;
    let _e1353 = local_49;
    param_366 = _e1353;
    let _e1354 = ao_3;
    param_367 = _e1354;
    let _e1355 = n_20;
    param_368 = _e1355;
    let _e1356 = v_13;
    param_369 = _e1356;
    let _e1357 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370));
    let _e1358 = param_370;
    reflection_2 = _e1358;
    ambient_1 = _e1357;
    let _e1359 = translucent;
    if _e1359 {
        let _e1360 = n_20;
        let _e1362 = farBase;
        param_371 = _e1362;
        param_372 = 0f;
        param_373 = 1f;
        let _e1363 = ao_3;
        param_374 = _e1363;
        param_375 = -(_e1360);
        let _e1364 = v_13;
        param_376 = _e1364;
        let _e1365 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_371), (&param_372), (&param_373), (&param_374), (&param_375), (&param_376), (&param_377));
        let _e1366 = param_377;
        mirrored = _e1366;
        behind_1 = _e1365;
        let _e1367 = behind_1;
        let _e1368 = mirrored;
        let _e1370 = ambient_1;
        ambient_1 = (_e1370 + (_e1367 - _e1368));
    }
    let _e1372 = shadedBase;
    param_378 = _e1372;
    let _e1373 = metallic_5;
    param_379 = _e1373;
    let _e1374 = ao_3;
    param_380 = _e1374;
    let _e1375 = n_20;
    param_381 = _e1375;
    let _e1376 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_378), (&param_379), (&param_380), (&param_381));
    flash_1 = _e1376;
    let _e1377 = debugView_u0028_();
    view_1 = _e1377;
    let _e1378 = view_1;
    if (_e1378 != 0i) {
        let _e1380 = direct_1;
        let _e1381 = flash_1;
        let _e1385 = unnamed.sun[3u];
        let _e1387 = ambient_1;
        let _e1388 = reflection_2;
        let _e1392 = unnamed.sun[3u];
        let _e1394 = reflection_2;
        let _e1397 = unnamed.sun[3u];
        let _e1399 = view_1;
        param_382 = _e1399;
        let _e1400 = base_9;
        param_383 = _e1400.xyz;
        let _e1402 = n_20;
        param_384 = _e1402;
        let _e1403 = roughness_10;
        param_385 = _e1403;
        param_386 = ((_e1380 + _e1381) * _e1385);
        param_387 = ((_e1387 - _e1388) * _e1392);
        param_388 = (_e1394 * _e1397);
        let _e1404 = shadow_3;
        param_389 = _e1404;
        let _e1405 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389));
        return _e1405;
    }
    let _e1406 = flash_1;
    let _e1407 = ambient_1;
    ambient_1 = (_e1407 + _e1406);
    let _e1409 = direct_1;
    let _e1410 = ambient_1;
    let _e1412 = emission;
    param_390 = ((_e1409 + _e1410) + _e1412);
    let _e1414 = applyHaze_u0028_vf3_u003b((&param_390));
    let _e1417 = unnamed.sun[3u];
    radiance = (_e1414 * _e1417);
    let _e1419 = transmittedFraction;
    if (_e1419 > 0f) {
        let _e1421 = n_20;
        let _e1422 = v_13;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1421, _e1422), 0f, 1f)), 5f)));
        let _e1429 = n_20;
        param_391 = _e1429;
        let _e1430 = v_13;
        param_392 = _e1430;
        let _e1431 = roughness_10;
        param_393 = _e1431;
        let _e1432 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_391), (&param_392), (&param_393));
        let _e1433 = base_9;
        let _e1436 = transmittedFraction;
        let _e1437 = fresnelLoss;
        let _e1441 = radiance;
        radiance = (_e1441 + ((_e1432 * _e1433.xyz) * (_e1436 * (1f - _e1437))));
    }
    let _e1444 = surfaceMode[1u];
    if (_e1444 > 0.5f) {
        let _e1446 = radiance;
        let _e1449 = clamp(_e1446, vec3(0f), vec3(65504f));
        let _e1451 = base_9[3u];
        return vec4<f32>(_e1449.x, _e1449.y, _e1449.z, _e1451);
    }
    let _e1456 = radiance;
    param_394 = _e1456;
    let _e1457 = linearToSrgb_u0028_vf3_u003b((&param_394));
    let _e1459 = base_9[3u];
    return vec4<f32>(_e1457.x, _e1457.y, _e1457.z, _e1459);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e309 = gl_FragCoord_1;
    let _e312 = unnamed.pixelToNdc;
    let _e316 = unnamed.pixelToNdc;
    let _e318 = ((_e309.xy * _e312.xy) + _e316.zw);
    let _e321 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e318.x, _e318.y, 1f, _e321);
    let _e326 = unnamed.drawMaterial;
    let _e327 = _e326.xy;
    let _e329 = unnamed.drawTransmission;
    let _e330 = _e329.yz;
    surfaceMode = vec4<f32>(_e327.x, _e327.y, _e330.x, _e330.y);
    let _e337 = unnamed.drawFactors;
    let _e338 = _e337.xyz;
    let _e341 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e338.x, _e338.y, _e338.z, _e341);
    let _e346 = physicalColor_u0028_();
    pixel = _e346;
    let _e347 = debugView_u0028_();
    if (_e347 == 0i) {
        let _e349 = softEdge_u0028_();
        let _e351 = pixel[3u];
        pixel[3u] = (_e351 * _e349);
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
