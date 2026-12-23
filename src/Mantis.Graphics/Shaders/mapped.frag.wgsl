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

    let _e312 = screenPosition[3u];
    reach = _e312;
    let _e313 = reach;
    if (_e313 <= 0f) {
        return 1f;
    }
    let _e315 = screenPosition;
    let _e318 = screenPosition[2u];
    ndc = (_e315.xy / vec2(_e318));
    let _e321 = ndc;
    uv = ((_e321 * 0.5f) + vec2(0.5f));
    let _e326 = uv[1u];
    uv[1u] = (1f - _e326);
    let _e329 = uv;
    let _e330 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e329, 0f);
    d = _e330.x;
    let _e332 = d;
    if (_e332 >= 0.9999998f) {
        return 1f;
    }
    let _e335 = unnamed_1.cameraInverse;
    let _e336 = ndc;
    let _e337 = d;
    hit = (_e335 * vec4<f32>(_e336.x, _e336.y, _e337, 1f));
    let _e343 = hit[3u];
    let _e344 = hit;
    let _e347 = (_e344.xyz / vec3(_e343));
    hit[0u] = _e347.x;
    hit[1u] = _e347.y;
    hit[2u] = _e347.z;
    let _e354 = hit;
    let _e356 = world_1;
    behind = (_e354.xyz - _e356);
    let _e358 = behind;
    let _e359 = world_1;
    let _e361 = unnamed.camera;
    if (dot(_e358, (_e359 - _e361.xyz)) > 0f) {
        let _e366 = behind;
        local = length(_e366);
    } else {
        local = 0f;
    }
    let _e368 = local;
    gap = _e368;
    let _e369 = reach;
    let _e370 = gap;
    return smoothstep(0f, _e369, _e370);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e304 = mapRegion_1[3u];
    return ((i32(_e304) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e304 = (*c);
    (*c) = clamp(_e304, vec3(0f), vec3(1f));
    let _e308 = (*c);
    let _e313 = (*c);
    let _e315 = (*c);
    return select(((pow(_e308, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e313 * 12.92f), (_e315 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e304 = (*c_1);
    let _e310 = (*c_1);
    let _e313 = (*c_1);
    return select(pow(((_e304 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e310 / vec3(12.92f)), (_e313 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_6766_: bool;

    let _e318 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e318));
    let _e321 = gl_FragCoord_1;
    let _e323 = size;
    uv_1 = (_e321.xy / _e323);
    let _e326 = surfaceMode[3u];
    if (_e326 > 0f) {
        let _e328 = (*v);
        let _e330 = (*n);
        let _e332 = surfaceMode[2u];
        ray = refract(-(_e328), _e330, (1f / max(_e332, 1f)));
        let _e337 = unnamed_1.cameraViewProjection;
        let _e338 = world_1;
        entry = (_e337 * vec4<f32>(_e338.x, _e338.y, _e338.z, 1f));
        let _e345 = unnamed_1.cameraViewProjection;
        let _e346 = world_1;
        let _e347 = ray;
        let _e349 = surfaceMode[3u];
        let _e351 = (_e346 + (_e347 * _e349));
        exitClip = (_e345 * vec4<f32>(_e351.x, _e351.y, _e351.z, 1f));
        let _e358 = entry[3u];
        let _e359 = (_e358 > 0f);
        phi_6766_ = _e359;
        if _e359 {
            let _e361 = exitClip[3u];
            phi_6766_ = (_e361 > 0f);
        }
        let _e364 = phi_6766_;
        if _e364 {
            let _e365 = exitClip;
            let _e368 = exitClip[3u];
            let _e371 = entry;
            let _e374 = entry[3u];
            screenShift = (((_e365.xy / vec2(_e368)) - (_e371.xy / vec2(_e374))) * 0.5f);
            let _e380 = screenShift[1u];
            screenShift[1u] = -(_e380);
            let _e383 = screenShift;
            let _e384 = uv_1;
            uv_1 = (_e384 + _e383);
        }
    }
    let _e386 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e386));
    let _e391 = uv_1;
    let _e392 = size;
    let _e395 = limit;
    let _e397 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e391, (vec2(0.5f) / _e392), _e395));
    c_2 = _e397.xyz;
    let _e399 = (*roughness);
    let _e400 = (*roughness);
    let _e404 = size[1u];
    blurTexels = (((_e399 * _e400) * 0.02f) * _e404);
    let _e406 = blurTexels;
    if (_e406 >= 1f) {
        let _e408 = blurTexels;
        let _e409 = size;
        step_ = (vec2(_e408) / _e409);
        let _e412 = uv_1;
        let _e414 = step_[0u];
        let _e416 = step_[1u];
        let _e419 = size;
        let _e422 = limit;
        let _e424 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e412 + vec2<f32>(_e414, _e416)), (vec2(0.5f) / _e419), _e422));
        let _e426 = c_2;
        c_2 = (_e426 + _e424.xyz);
        let _e428 = uv_1;
        let _e430 = step_[0u];
        let _e433 = step_[1u];
        let _e436 = size;
        let _e439 = limit;
        let _e441 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e428 + vec2<f32>(-(_e430), _e433)), (vec2(0.5f) / _e436), _e439));
        let _e443 = c_2;
        c_2 = (_e443 + _e441.xyz);
        let _e445 = uv_1;
        let _e447 = step_[0u];
        let _e449 = step_[1u];
        let _e453 = size;
        let _e456 = limit;
        let _e458 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e445 + vec2<f32>(_e447, -(_e449))), (vec2(0.5f) / _e453), _e456));
        let _e460 = c_2;
        c_2 = (_e460 + _e458.xyz);
        let _e462 = uv_1;
        let _e463 = step_;
        let _e465 = size;
        let _e468 = limit;
        let _e470 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e462 - _e463), (vec2(0.5f) / _e465), _e468));
        let _e472 = c_2;
        c_2 = (_e472 + _e470.xyz);
        let _e474 = c_2;
        c_2 = (_e474 * 0.2f);
    }
    let _e477 = surfaceMode[1u];
    if (_e477 > 0.5f) {
        let _e479 = c_2;
        local_1 = _e479;
    } else {
        let _e480 = c_2;
        param = _e480;
        let _e481 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e481;
    }
    let _e482 = local_1;
    return _e482;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e306 = unnamed_1.hazeColors[1i];
    let _e308 = (*light);
    let _e311 = (*light);
    return (_e306.xyz * ((0.42f * pow(_e308, 38f)) + (0.29f * pow(_e311, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e307 = unnamed.sun;
    let _e310 = unnamed.sun;
    if (dot(_e307.xyz, _e310.xyz) > 0.00000000000000000001f) {
        let _e314 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e314, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e318 = local_2;
    away = _e318;
    let _e320 = unnamed.fog;
    let _e324 = unnamed_1.hazeColors[0i];
    let _e326 = away;
    return mix(_e320.xyz, _e324.xyz, vec3(_e326));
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

    let _e314 = unnamed.fog[3u];
    if (_e314 <= 0f) {
        let _e316 = (*c_3);
        return _e316;
    }
    let _e317 = world_1;
    let _e319 = unnamed.camera;
    path = (_e317 - _e319.xyz);
    let _e322 = path;
    dist = length(_e322);
    let _e324 = path;
    let _e325 = dist;
    let _e330 = unnamed.sun;
    light_2 = max(0f, dot((_e324 / vec3(max(_e325, 0.001f))), _e330.xyz));
    let _e336 = unnamed.fog[3u];
    let _e338 = dist;
    let _e343 = world_1[1u];
    air = (1f - exp(((-(_e336) * max(0f, (_e338 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e343 * 0.05f)), 0f, 1f))))));
    let _e352 = light_2;
    param_1 = _e352;
    let _e353 = hazeColor_u0028_f1_u003b((&param_1));
    let _e354 = light_2;
    param_2 = _e354;
    let _e355 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e353 + _e355);
    let _e357 = (*c_3);
    let _e358 = airColor;
    param_3 = _e358;
    let _e359 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e360 = air;
    return mix(_e357, _e359, vec3(_e360));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e307 = unnamed_1.bakedLight[0i];
    let _e310 = (*x);
    let _e311 = (*y);
    let _e314 = textureLoad(environmentMapTexture, (vec2<i32>(_e307.xy) + vec2<i32>(_e310, _e311)), 0i);
    return _e314;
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
    var phi_3733_: bool;
    var phi_3740_: bool;

    let _e326 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e326.xyz);
    phi_3733_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e333 = unnamed_1.bakedLight[0i][2u];
        phi_3733_ = (_e333 < 0.5f);
    }
    let _e336 = phi_3733_;
    phi_3740_ = _e336;
    if !(_e336) {
        let _e339 = count[0u];
        phi_3740_ = (_e339 < 1i);
    }
    let _e342 = phi_3740_;
    if _e342 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e343 = world_1;
    let _e346 = unnamed_1.bakedLight[1i];
    let _e351 = unnamed_1.bakedLight[2i];
    cell = ((_e343 - _e346.xyz) / _e351.xyz);
    let _e354 = count;
    last = vec3<f32>((_e354 - vec3(1i)));
    let _e358 = cell;
    let _e360 = cell;
    let _e361 = last;
    beyond = max(-(_e358), (_e360 - _e361));
    let _e365 = beyond[0u];
    let _e367 = beyond[1u];
    let _e369 = beyond[2u];
    if (max(_e365, max(_e367, _e369)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e373 = cell;
    let _e377 = last;
    at = vec3<i32>(clamp(floor((_e373 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e377));
    let _e383 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e383) / 8i);
    let _e387 = at[2u];
    let _e389 = count[1u];
    let _e392 = at[1u];
    let _e395 = count[0u];
    let _e398 = at[0u];
    index = ((((_e387 * _e389) + _e392) * _e395) + _e398);
    let _e400 = index;
    let _e401 = columns;
    x_1 = ((_e400 - (i32(floor((f32(_e400) / f32(_e401)))) * _e401)) * 8i);
    let _e413 = unnamed_1.bakedLight[1i][3u];
    let _e415 = index;
    let _e416 = columns;
    y_1 = (i32(_e413) + ((_e415 / _e416) * 9i));
    let _e420 = x_1;
    param_4 = (_e420 + 3i);
    let _e422 = y_1;
    param_5 = _e422;
    let _e423 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e423.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e426 = (*n_1);
    across = vec4<f32>(1f, _e426.x, _e426.y, _e426.z);
    let _e431 = x_1;
    param_6 = _e431;
    let _e432 = y_1;
    param_7 = _e432;
    let _e433 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e434 = across;
    let _e436 = x_1;
    param_8 = (_e436 + 1i);
    let _e438 = y_1;
    param_9 = _e438;
    let _e439 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e440 = across;
    let _e442 = x_1;
    param_10 = (_e442 + 2i);
    let _e444 = y_1;
    param_11 = _e444;
    let _e445 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e446 = across;
    light_3 = vec3<f32>(dot(_e433, _e434), dot(_e439, _e440), dot(_e445, _e446));
    let _e449 = light_3;
    let _e453 = unnamed_1.skyLight[1i];
    let _e458 = unnamed.sun[3u];
    param_12 = ((max(_e449, vec3<f32>(0f, 0f, 0f)) * _e453.xyz) * _e458);
    let _e460 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e460;
}

fn debugDraw_u0028_() -> i32 {
    let _e304 = mapRegion_1[3u];
    return (i32(_e304) >> u32(10i));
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
    let _e318 = (*view);
    if (_e318 == 1i) {
        let _e320 = (*base);
        param_13 = _e320;
        let _e321 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e321;
    } else {
        let _e322 = (*view);
        if (_e322 == 2i) {
            let _e324 = (*n_2);
            c_4 = clamp(((_e324 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e331 = (*view);
            if (_e331 == 3i) {
                let _e333 = (*roughness_1);
                c_4 = vec3(_e333);
            } else {
                let _e335 = (*view);
                if (_e335 == 4i) {
                    let _e337 = world_1;
                    let _e339 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e337, _e339.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e348 = (*view);
                    if (_e348 == 5i) {
                        let _e350 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e350 + 1i)) * 10368889u) & 16777215u);
                        let _e355 = id;
                        let _e359 = id;
                        let _e364 = id;
                        c_4 = (vec3<f32>(f32((_e355 >> u32(16i))), f32(((_e359 >> u32(8i)) & 255u)), f32((_e364 & 255u))) / vec3(255f));
                    } else {
                        let _e370 = (*view);
                        if (_e370 == 6i) {
                            let _e372 = (*direct);
                            param_14 = _e372;
                            let _e373 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e373;
                        } else {
                            let _e374 = (*view);
                            if (_e374 == 7i) {
                                let _e376 = (*indirect);
                                param_15 = _e376;
                                let _e377 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e377;
                            } else {
                                let _e378 = (*view);
                                if (_e378 == 8i) {
                                    let _e380 = (*reflection);
                                    param_16 = _e380;
                                    let _e381 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e381;
                                } else {
                                    let _e382 = (*view);
                                    if (_e382 == 9i) {
                                        let _e384 = (*shadow);
                                        c_4 = vec3(_e384);
                                    } else {
                                        let _e386 = (*view);
                                        if (_e386 == 12i) {
                                            let _e388 = (*n_2);
                                            param_17 = _e388;
                                            let _e389 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e389;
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
    let _e390 = c_4;
    return vec4<f32>(_e390.x, _e390.y, _e390.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e309 = unnamed_1.rainMap[2i][1u];
    side = i32(_e309);
    let _e311 = side;
    let _e313 = (*at_1);
    (*at_1) = (_e313 & vec2((_e311 - 1i)));
    let _e316 = (*layer);
    let _e317 = side;
    let _e323 = (*at_1)[0u];
    let _e328 = (*at_1)[1u];
    let _e330 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e316 * (_e317 >> u32(2i)))) + (_e323 >> u32(2i))), _e328), 0i);
    let _e332 = (*at_1)[0u];
    let _e333 = (_e332 & 3i);
    return select(select(select(_e330[0i], _e330[1i], (1i == _e333)), _e330[2i], (2i == _e333)), _e330[3i], (3i == _e333));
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
    var phi_2724_: bool;

    let _e324 = (*layer_1);
    if (_e324 == 0i) {
        let _e329 = unnamed_1.rainMap[2i][2u];
        local_3 = _e329;
    } else {
        let _e333 = unnamed_1.rainMap[2i][3u];
        local_3 = _e333;
    }
    let _e334 = local_3;
    if (_e334 < 0.5f) {
        return 0f;
    }
    let _e336 = (*layer_1);
    let _e339 = unnamed_1.rainMap[_e336];
    window = _e339;
    let _e340 = (*p);
    let _e342 = window;
    let _e345 = (*p)[1u];
    let _e351 = unnamed_1.rainMap[2i][0u];
    let _e354 = (*n_3);
    at_2 = ((((_e340.xz + (_e342.zw * _e345)) / vec2(_e351)) + (_e354.xz * 1.5f)) - vec2(0.5f));
    let _e361 = (*p)[1u];
    let _e365 = unnamed_1.rainMap[2i][0u];
    let _e368 = (*n_3)[1u];
    height = (_e361 + ((1.5f * _e365) * _e368));
    let _e371 = at_2;
    first = floor(_e371);
    let _e373 = first;
    let _e374 = window;
    inside = (_e373 - _e374.xy);
    let _e377 = inside;
    let _e379 = any((_e377 < vec2<f32>(0f, 0f)));
    phi_2724_ = _e379;
    if !(_e379) {
        let _e381 = inside;
        let _e385 = unnamed_1.rainMap[2i][1u];
        phi_2724_ = any((_e381 >= vec2((_e385 - 1f))));
    }
    let _e391 = phi_2724_;
    if _e391 {
        return 0f;
    }
    let _e392 = first;
    texel = vec2<i32>(_e392);
    let _e394 = at_2;
    let _e395 = first;
    f = (_e394 - _e395);
    let _e397 = texel;
    param_18 = _e397;
    let _e398 = (*layer_1);
    param_19 = _e398;
    let _e399 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e400 = texel;
    param_20 = (_e400 + vec2<i32>(1i, 0i));
    let _e402 = (*layer_1);
    param_21 = _e402;
    let _e403 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e404 = texel;
    param_22 = (_e404 + vec2<i32>(0i, 1i));
    let _e406 = (*layer_1);
    param_23 = _e406;
    let _e407 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e408 = texel;
    param_24 = (_e408 + vec2<i32>(1i, 1i));
    let _e410 = (*layer_1);
    param_25 = _e410;
    let _e411 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e399, _e403, _e407, _e411);
    let _e413 = above;
    let _e414 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e413 > vec4(_e414)));
    let _e419 = covered[0u];
    let _e421 = covered[1u];
    let _e423 = f[0u];
    let _e426 = covered[2u];
    let _e428 = covered[3u];
    let _e430 = f[0u];
    let _e433 = f[1u];
    return mix(mix(_e419, _e421, _e423), mix(_e426, _e428, _e430), _e433);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e307 = (*v_1);
    let _e308 = (*v_1);
    length2_ = dot(_e307, _e308);
    let _e310 = length2_;
    if (_e310 > 0.00000000000000000001f) {
        let _e312 = (*v_1);
        let _e313 = length2_;
        local_4 = (_e312 * inverseSqrt(_e313));
    } else {
        let _e316 = (*fallback);
        local_4 = _e316;
    }
    let _e317 = local_4;
    return _e317;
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

    let _e317 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e317);
    let _e321 = unnamed_1.weatherData[2i];
    let _e326 = unnamed_1.weatherData[3i][3u];
    slant = (_e321.xy / vec2(max(_e326, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e330 = i;
        if (_e330 < 8i) {
            let _e332 = i;
            let _e333 = count_1;
            if (_e332 >= _e333) {
                break;
            }
            let _e335 = i;
            let _e340 = unnamed_1.weatherData[(4i + (2i * _e335))];
            lo = _e340.xyz;
            let _e342 = i;
            let _e347 = unnamed_1.weatherData[(5i + (2i * _e342))];
            hi = _e347.xyz;
            let _e350 = lo[1u];
            let _e352 = (*p_1)[1u];
            h = (_e350 - _e352);
            let _e354 = h;
            if (_e354 < 0f) {
                continue;
            }
            let _e356 = (*p_1);
            let _e358 = slant;
            let _e359 = h;
            q = (_e356.xz - (_e358 * _e359));
            let _e363 = q[0u];
            let _e365 = lo[0u];
            let _e368 = hi[0u];
            let _e370 = q[0u];
            let _e374 = q[1u];
            let _e376 = lo[2u];
            let _e379 = hi[2u];
            let _e381 = q[1u];
            inside_1 = min(min((_e363 - _e365), (_e368 - _e370)), min((_e374 - _e376), (_e379 - _e381)));
            let _e385 = h;
            edge = (0.08f + (0.03f * _e385));
            let _e388 = cover;
            let _e389 = edge;
            let _e391 = edge;
            let _e392 = inside_1;
            cover = max(_e388, smoothstep(-(_e389), _e391, _e392));
            continue;
        } else {
            break;
        }
        continuing {
            let _e395 = i;
            i = (_e395 + 1i);
        }
    }
    let _e397 = cover;
    return _e397;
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

    let _e319 = unnamed_1.weatherData[1i][2u];
    flash = _e319;
    let _e320 = flash;
    if (NO_WEATHER || (_e320 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e323 = world_1;
    param_26 = _e323;
    let _e324 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e325 = surfaceNormal_1;
    param_27 = _e325;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e326 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e327 = world_1;
    param_29 = _e327;
    param_30 = _e326;
    param_31 = 0i;
    let _e328 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e324, _e328);
    let _e330 = cover_1;
    open = (1f - (0.75f * _e330));
    let _e333 = flash;
    let _e334 = open;
    let _e338 = unnamed_1.weatherData[3i];
    let _e341 = (*base_1);
    let _e343 = (*metallic);
    let _e346 = (*ao);
    let _e349 = (*n_4)[1u];
    return (((((_e338.xyz * (_e333 * _e334)) * _e341) * (1f - _e343)) * _e346) * (0.35f + (0.65f * max(_e349, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e305 = (*uv_2);
    let _e306 = (*pitch);
    let _e311 = (*pitch);
    return ((vec2(1f) + (_e305 * (_e306 - 2f))) / vec2(_e311));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3260_: bool;

    let _e305 = (*ray_1);
    a = abs(_e305);
    let _e308 = a[0u];
    let _e310 = a[1u];
    let _e311 = (_e308 >= _e310);
    phi_3260_ = _e311;
    if _e311 {
        let _e313 = a[0u];
        let _e315 = a[2u];
        phi_3260_ = (_e313 >= _e315);
    }
    let _e318 = phi_3260_;
    if _e318 {
        let _e320 = (*ray_1)[0u];
        return select(1i, 0i, (_e320 >= 0f));
    }
    let _e324 = a[1u];
    let _e326 = a[2u];
    if (_e324 >= _e326) {
        let _e329 = (*ray_1)[1u];
        return select(3i, 2i, (_e329 >= 0f));
    }
    let _e333 = (*ray_1)[2u];
    return select(5i, 4i, (_e333 >= 0f));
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

    let _e313 = (*d_1);
    param_32 = _e313;
    let _e314 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e314;
    let _e315 = face;
    if (_e315 < 2i) {
        let _e317 = face;
        if (_e317 == 0i) {
            let _e320 = (*d_1)[2u];
            local_5 = -(_e320);
        } else {
            let _e323 = (*d_1)[2u];
            local_5 = _e323;
        }
        let _e324 = local_5;
        let _e326 = (*d_1)[1u];
        let _e330 = (*d_1)[0u];
        st = (vec2<f32>(_e324, -(_e326)) / vec2(abs(_e330)));
    } else {
        let _e334 = face;
        if (_e334 < 4i) {
            let _e337 = (*d_1)[0u];
            let _e338 = face;
            if (_e338 == 2i) {
                let _e341 = (*d_1)[2u];
                local_6 = _e341;
            } else {
                let _e343 = (*d_1)[2u];
                local_6 = -(_e343);
            }
            let _e345 = local_6;
            let _e348 = (*d_1)[1u];
            st = (vec2<f32>(_e337, _e345) / vec2(abs(_e348)));
        } else {
            let _e352 = face;
            if (_e352 == 4i) {
                let _e355 = (*d_1)[0u];
                local_7 = _e355;
            } else {
                let _e357 = (*d_1)[0u];
                local_7 = -(_e357);
            }
            let _e359 = local_7;
            let _e361 = (*d_1)[1u];
            let _e365 = (*d_1)[2u];
            st = (vec2<f32>(_e359, -(_e361)) / vec2(abs(_e365)));
        }
    }
    let _e369 = face;
    let _e372 = st;
    param_33 = ((_e372 * 0.5f) + vec2(0.5f));
    let _e376 = (*pitch_1);
    param_34 = _e376;
    let _e377 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e369), 0f) + _e377);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e312 = unnamed_1.localLights[0i][2u];
    c_5 = _e312;
    let _e316 = unnamed_1.localLights[0i][3u];
    s = _e316;
    let _e317 = c_5;
    let _e319 = (*direction)[0u];
    let _e321 = s;
    let _e323 = (*direction)[2u];
    let _e327 = (*direction)[1u];
    let _e328 = s;
    let _e330 = (*direction)[0u];
    let _e332 = c_5;
    let _e334 = (*direction)[2u];
    param_35 = vec3<f32>(((_e317 * _e319) - (_e321 * _e323)), _e327, ((_e328 * _e330) + (_e332 * _e334)));
    let _e338 = (*pitch_2);
    param_36 = _e338;
    let _e339 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e339;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e306 = (*face_1);
    let _e307 = (*layer_2);
    let _e312 = (*grid);
    let _e314 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e306 + vec2<f32>(0f, (6f + (8f * _e307)))) / _e312), 0f);
    return _e314.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e310 = (*roughness_2);
    row = (_e310 * 5f);
    let _e312 = (*face_2);
    let _e313 = row;
    let _e315 = (*layer_3);
    lo_1 = (_e312 + vec2<f32>(0f, (floor(_e313) + (8f * _e315))));
    let _e320 = (*face_2);
    let _e321 = row;
    let _e323 = (*layer_3);
    hi_1 = (_e320 + vec2<f32>(0f, (ceil(_e321) + (8f * _e323))));
    let _e328 = lo_1;
    let _e329 = (*grid_1);
    let _e331 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e328 / _e329), 0f);
    let _e333 = hi_1;
    let _e334 = (*grid_1);
    let _e336 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e333 / _e334), 0f);
    let _e338 = row;
    return mix(_e331.xyz, _e336.xyz, vec3(fract(_e338)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e313 = (*i_1);
    let _e318 = unnamed_1.reflectionData[(4i + (2i * _e313))];
    center = _e318.xyz;
    let _e320 = (*i_1);
    let _e325 = unnamed_1.reflectionData[(5i + (2i * _e320))];
    extents = _e325.xyz;
    let _e327 = center;
    let _e328 = extents;
    let _e330 = (*p_2);
    low = ((_e327 - _e328) - _e330);
    let _e332 = center;
    let _e333 = extents;
    let _e335 = (*p_2);
    high = ((_e332 + _e333) - _e335);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e337 = axis;
        if (_e337 < 3i) {
            let _e339 = axis;
            let _e341 = (*r)[_e339];
            if (abs(_e341) >= 0.000001f) {
                let _e344 = t;
                let _e345 = axis;
                let _e347 = low[_e345];
                let _e348 = axis;
                let _e350 = (*r)[_e348];
                let _e352 = axis;
                let _e354 = high[_e352];
                let _e355 = axis;
                let _e357 = (*r)[_e355];
                t = min(_e344, max((_e347 / _e350), (_e354 / _e357)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e361 = axis;
            axis = (_e361 + 1i);
        }
    }
    let _e363 = t;
    if (_e363 < 100000000000000000000000000000f) {
        let _e365 = (*p_2);
        let _e366 = (*r);
        let _e367 = t;
        let _e371 = center;
        local_8 = ((_e365 + (_e366 * max(_e367, 0f))) - _e371);
    } else {
        let _e373 = (*r);
        local_8 = _e373;
    }
    let _e374 = local_8;
    return _e374;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e310 = (*i_2);
    let _e315 = unnamed_1.reflectionData[(4i + (2i * _e310))];
    shape = _e315;
    let _e316 = (*i_2);
    let _e321 = unnamed_1.reflectionData[(5i + (2i * _e316))];
    size_1 = _e321;
    let _e322 = size_1;
    let _e324 = (*p_3);
    let _e325 = shape;
    inside_2 = (_e322.xyz - abs((_e324 - _e325.xyz)));
    let _e331 = inside_2[0u];
    let _e333 = inside_2[1u];
    let _e335 = inside_2[2u];
    margin = min(_e331, min(_e333, _e335));
    let _e338 = margin;
    if (_e338 <= 0f) {
        return 0f;
    }
    let _e341 = shape[3u];
    if (_e341 > 0f) {
        let _e343 = margin;
        let _e345 = shape[3u];
        local_9 = min((_e343 / _e345), 1f);
    } else {
        local_9 = 1f;
    }
    let _e348 = local_9;
    return _e348;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e306 = (*d_2);
    a_1 = abs(_e306);
    let _e308 = (*d_2);
    let _e311 = a_1[0u];
    let _e313 = a_1[1u];
    let _e316 = a_1[2u];
    p_4 = (_e308.xy / vec2(((_e311 + _e313) + _e316)));
    let _e321 = (*d_2)[2u];
    if (_e321 < 0f) {
        let _e323 = p_4;
        let _e329 = p_4[0u];
        let _e333 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e323.yx)) * vec2<f32>(select(-1f, 1f, (_e329 >= 0f)), select(-1f, 1f, (_e333 >= 0f))));
    }
    let _e338 = p_4;
    return ((_e338 * 0.5f) + vec2(0.5f));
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

    let _e351 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e351.xyz);
    let _e355 = count_2[0u];
    if (_e355 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e359 = unnamed_1.bakedLight[2i];
    spacing = _e359.xyz;
    let _e361 = count_2;
    last_1 = vec3<f32>((_e361 - vec3(1i)));
    let _e365 = world_1;
    let _e368 = unnamed_1.bakedLight[1i];
    let _e371 = spacing;
    cell_1 = ((_e365 - _e368.xyz) / _e371);
    let _e373 = cell_1;
    let _e375 = cell_1;
    let _e376 = last_1;
    beyond_1 = max(max(-(_e373), (_e375 - _e376)), vec3<f32>(0f, 0f, 0f));
    let _e381 = beyond_1[0u];
    let _e383 = beyond_1[1u];
    let _e385 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e381, max(_e383, _e385)))), 1f);
    let _e391 = inside_3;
    if (_e391 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e394 = spacing[0u];
    let _e396 = spacing[1u];
    let _e398 = spacing[2u];
    nearest = min(_e394, min(_e396, _e398));
    let _e401 = world_1;
    let _e402 = (*n_5);
    let _e404 = (*v_2);
    let _e408 = nearest;
    from_ = (_e401 + ((((_e402 * 0.6f) + (_e404 * 0.4f)) * 0.25f) * _e408));
    let _e411 = cell_1;
    let _e413 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e411), vec3<f32>(0f, 0f, 0f), _e413));
    let _e416 = cell_1;
    let _e417 = low_1;
    part = clamp((_e416 - vec3<f32>(_e417)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e424 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e424) / 8i);
    let _e427 = (*n_5);
    across_1 = vec4<f32>(1f, _e427.x, _e427.y, _e427.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e432 = i_3;
        if (_e432 < 8i) {
            let _e434 = i_3;
            let _e436 = i_3;
            let _e440 = i_3;
            corner = vec3<i32>((_e434 & 1i), ((_e436 >> u32(1i)) & 1i), (_e440 >> u32(2i)));
            let _e444 = part;
            let _e447 = part;
            let _e448 = corner;
            share = mix((vec3(1f) - _e444), _e447, vec3<f32>(_e448));
            let _e452 = share[0u];
            let _e454 = share[1u];
            let _e457 = share[2u];
            weight = ((_e452 * _e454) * _e457);
            let _e459 = weight;
            if (_e459 < 0.0001f) {
                continue;
            }
            let _e461 = low_1;
            let _e462 = corner;
            let _e464 = count_2;
            at_3 = min((_e461 + _e462), (_e464 - vec3(1i)));
            let _e469 = at_3[2u];
            let _e471 = count_2[1u];
            let _e474 = at_3[1u];
            let _e477 = count_2[0u];
            let _e480 = at_3[0u];
            index_1 = ((((_e469 * _e471) + _e474) * _e477) + _e480);
            let _e482 = index_1;
            let _e483 = columns_1;
            x_2 = ((_e482 - (i32(floor((f32(_e482) / f32(_e483)))) * _e483)) * 8i);
            let _e495 = unnamed_1.bakedLight[1i][3u];
            let _e497 = index_1;
            let _e498 = columns_1;
            y_2 = (i32(_e495) + ((_e497 / _e498) * 9i));
            let _e504 = unnamed_1.bakedLight[1i];
            let _e506 = at_3;
            let _e508 = spacing;
            probe = (_e504.xyz + (vec3<f32>(_e506) * _e508));
            let _e511 = probe;
            let _e512 = world_1;
            param_37 = (_e511 - _e512);
            let _e514 = (*n_5);
            param_38 = _e514;
            let _e515 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e516 = (*n_5);
            facing = ((0.5f * dot(_e515, _e516)) + 0.5f);
            let _e520 = facing;
            let _e521 = facing;
            let _e524 = weight;
            weight = (_e524 * ((_e520 * _e521) + 0.05f));
            let _e526 = from_;
            let _e527 = probe;
            away_1 = (_e526 - _e527);
            let _e529 = away_1;
            range = length(_e529);
            let _e531 = x_2;
            let _e533 = y_2;
            let _e539 = away_1;
            param_39 = _e539;
            let _e540 = (*n_5);
            param_40 = _e540;
            let _e541 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e541;
            let _e542 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e531), f32((_e533 + 1i))) + vec2(1f)) + (_e542 * 6f));
            let _e547 = unnamed_1.bakedLight[0i];
            let _e549 = tile;
            let _e551 = textureDimensions(environmentMapTexture, 0i);
            let _e555 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e547.xy + _e549) / vec2<f32>(vec2<i32>(_e551))), 0f);
            moments = _e555.xy;
            let _e557 = range;
            let _e559 = moments[0u];
            if (_e557 > _e559) {
                let _e562 = moments[1u];
                let _e564 = moments[0u];
                let _e566 = moments[0u];
                variance = abs((_e562 - (_e564 * _e566)));
                let _e570 = range;
                let _e572 = moments[0u];
                past = (_e570 - _e572);
                let _e574 = variance;
                let _e575 = variance;
                let _e576 = past;
                let _e577 = past;
                seen = (_e574 / max((_e575 + (_e576 * _e577)), 0.00000001f));
                let _e582 = seen;
                let _e583 = seen;
                let _e585 = seen;
                let _e588 = weight;
                weight = (_e588 * max(((_e582 * _e583) * _e585), 0.0001f));
            }
            let _e590 = x_2;
            param_42 = (_e590 + 3i);
            let _e592 = y_2;
            param_43 = _e592;
            let _e593 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e593.x < 0.5f) {
                let _e596 = weight;
                weight = (_e596 * 0.001f);
            }
            let _e598 = weight;
            let _e599 = x_2;
            param_44 = _e599;
            let _e600 = y_2;
            param_45 = _e600;
            let _e601 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e602 = across_1;
            let _e604 = x_2;
            param_46 = (_e604 + 1i);
            let _e606 = y_2;
            param_47 = _e606;
            let _e607 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e608 = across_1;
            let _e610 = x_2;
            param_48 = (_e610 + 2i);
            let _e612 = y_2;
            param_49 = _e612;
            let _e613 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e614 = across_1;
            let _e619 = light_4;
            light_4 = (_e619 + (max(vec3<f32>(dot(_e601, _e602), dot(_e607, _e608), dot(_e613, _e614)), vec3<f32>(0f, 0f, 0f)) * _e598));
            let _e621 = weight;
            let _e622 = total;
            total = (_e622 + _e621);
            continue;
        } else {
            break;
        }
        continuing {
            let _e624 = i_3;
            i_3 = (_e624 + 1i);
        }
    }
    let _e626 = light_4;
    let _e627 = total;
    let _e630 = (_e626 / vec3(max(_e627, 0.000000000001f)));
    let _e631 = inside_3;
    return vec4<f32>(_e630.x, _e630.y, _e630.z, _e631);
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

    let _e317 = lightmapCoord_1[2u];
    chart = i32((_e317 + 0.5f));
    let _e323 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e323);
    let _e325 = chart;
    let _e326 = width;
    let _e337 = unnamed_1.bakedLight[2i][3u];
    let _e339 = chart;
    let _e340 = width;
    param_50 = (_e325 - (i32(floor((f32(_e325) / f32(_e326)))) * _e326));
    param_51 = (i32(_e337) + (_e339 / _e340));
    let _e343 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e343;
    let _e346 = unnamed_1.bakedLight[0i];
    let _e348 = place;
    let _e353 = lightmapCoord_1;
    let _e356 = place;
    at_4 = (((_e346.xy + _e348.xy) + vec2(0.5f)) + (clamp(_e353.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e356.zw - vec2(1f))));
    let _e362 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e362));
    let _e365 = at_4;
    let _e366 = size_2;
    let _e368 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e365 / _e366), 0f);
    light_5 = _e368.xyz;
    let _e370 = at_4;
    let _e374 = unnamed_1.bakedLight[0i][3u];
    let _e377 = size_2;
    let _e379 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e370 + vec2<f32>(0f, _e374)) / _e377), 0f);
    from_1 = _e379.xyz;
    let _e381 = from_1;
    let _e382 = surfaceNormal_1;
    param_52 = _e382;
    let _e383 = (*n_6);
    param_53 = _e383;
    let _e384 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e381, _e384), 0f));
    let _e388 = light_5;
    let _e389 = from_1;
    let _e390 = (*n_6);
    let _e393 = flatLight;
    return (_e388 * clamp(((1f + dot(_e389, _e390)) / _e393), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_6185_: bool;

    phi_6185_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e313 = unnamed_1.bakedLight[0i][2u];
        phi_6185_ = (_e313 < 0.5f);
    }
    let _e316 = phi_6185_;
    if _e316 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e319 = unnamed_1.skyLight[1i];
    let _e320 = _e319.xyz;
    let _e326 = lightmapCoord_1[2u];
    if (_e326 > -0.5f) {
        let _e328 = (*n_7);
        param_54 = _e328;
        let _e329 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e329.x, _e329.y, _e329.z, 1f);
    } else {
        let _e334 = (*n_7);
        param_55 = _e334;
        let _e335 = (*v_3);
        param_56 = _e335;
        let _e336 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e336;
    }
    let _e337 = local_10;
    return (vec4<f32>(_e320.x, _e320.y, _e320.z, 1f) * _e337);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5670_: bool;

    phi_5670_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e307 = unnamed_1.reflectionData[3i][0u];
        phi_5670_ = (_e307 < 0.5f);
    }
    let _e310 = phi_5670_;
    if _e310 {
        return 1f;
    }
    let _e311 = gl_FragCoord_1;
    let _e314 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e311.xy), 0i);
    return _e314.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e305 = (*ndc_1);
    uv_3 = ((_e305.xy * 0.5f) + vec2(0.5f));
    let _e311 = uv_3[1u];
    uv_3[1u] = (1f - _e311);
    let _e314 = uv_3;
    return _e314;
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
    var phi_5044_: bool;
    var phi_5051_: bool;
    var phi_5059_: bool;
    var phi_5066_: bool;
    var phi_5225_: bool;
    var phi_5246_: bool;

    let _e362 = unnamed_1.reflectionData[0i];
    settings = _e362;
    let _e365 = unnamed_1.reflectionData[1i];
    history = _e365;
    phi_5044_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e370 = unnamed_1.reflectionData[3i][1u];
        phi_5044_ = (_e370 < 0.5f);
    }
    let _e373 = phi_5044_;
    phi_5051_ = _e373;
    if !(_e373) {
        let _e376 = history[2u];
        phi_5051_ = (_e376 < 0.5f);
    }
    let _e379 = phi_5051_;
    phi_5059_ = _e379;
    if !(_e379) {
        let _e381 = (*roughness_3);
        let _e383 = history[0u];
        phi_5059_ = (_e381 >= _e383);
    }
    let _e386 = phi_5059_;
    phi_5066_ = _e386;
    if !(_e386) {
        let _e389 = settings[0u];
        phi_5066_ = (_e389 <= 0f);
    }
    let _e392 = phi_5066_;
    if _e392 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e393 = (*v_4);
    let _e395 = (*n_8);
    r_1 = reflect(-(_e393), _e395);
    let _e398 = history[0u];
    let _e401 = history[0u];
    let _e402 = (*roughness_3);
    let _e405 = r_1;
    let _e406 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e398), _e401, _e402)) * (1f - smoothstep(0.55f, 0.9f, dot(_e405, _e406))));
    let _e411 = fade;
    if (_e411 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e414 = settings[1u];
    reach_1 = _e414;
    let _e416 = settings[3u];
    thickness = _e416;
    let _e418 = settings[2u];
    steps = i32(_e418);
    let _e421 = unnamed.camera;
    let _e423 = world_1;
    eyeDistance = distance(_e421.xyz, _e423);
    let _e425 = world_1;
    let _e426 = (*n_8);
    let _e427 = eyeDistance;
    start = (_e425 + (_e426 * max(0.01f, (0.002f * _e427))));
    let _e434 = unnamed_1.reflectionMatrices[0i];
    let _e435 = start;
    origin = (_e434 * vec4<f32>(_e435.x, _e435.y, _e435.z, 1f));
    let _e443 = unnamed_1.reflectionMatrices[0i];
    let _e444 = r_1;
    along = (_e443 * vec4<f32>(_e444.x, _e444.y, _e444.z, 0f));
    let _e451 = history[1u];
    if (_e451 < 0f) {
        local_11 = 0f;
    } else {
        let _e453 = gl_FragCoord_1;
        let _e456 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e453.xy + vec2((5.588238f * _e456))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e464 = local_11;
    early = _e464;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e465 = k;
        if (_e465 <= 64i) {
            let _e467 = k;
            let _e468 = steps;
            if (_e467 > _e468) {
                break;
            }
            let _e470 = k;
            let _e472 = early;
            let _e474 = steps;
            f_1 = ((f32(_e470) - _e472) / f32(_e474));
            let _e477 = reach_1;
            let _e478 = f_1;
            let _e480 = f_1;
            t_1 = ((_e477 * _e478) * _e480);
            let _e482 = origin;
            let _e483 = along;
            let _e484 = t_1;
            clip = (_e482 + (_e483 * _e484));
            let _e488 = clip[3u];
            if (_e488 <= 0f) {
                break;
            }
            let _e490 = clip;
            let _e493 = clip[3u];
            ndc_2 = (_e490.xyz / vec3(_e493));
            let _e496 = ndc_2;
            let _e500 = any((abs(_e496.xy) > vec2<f32>(1f, 1f)));
            phi_5225_ = _e500;
            if !(_e500) {
                let _e503 = ndc_2[2u];
                phi_5225_ = (_e503 > 1f);
            }
            let _e506 = phi_5225_;
            if _e506 {
                break;
            }
            let _e507 = ndc_2;
            param_57 = _e507;
            let _e508 = historyUV_u0028_vf3_u003b((&param_57));
            let _e509 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e508, 0f);
            d_3 = _e509.x;
            let _e511 = d_3;
            let _e512 = (_e511 < 0.9999998f);
            phi_5246_ = _e512;
            if _e512 {
                let _e513 = d_3;
                let _e515 = ndc_2[2u];
                phi_5246_ = (_e513 < _e515);
            }
            let _e518 = phi_5246_;
            if _e518 {
                let _e521 = unnamed_1.reflectionMatrices[1i];
                let _e522 = ndc_2;
                let _e523 = _e522.xy;
                let _e524 = d_3;
                h_1 = (_e521 * vec4<f32>(_e523.x, _e523.y, _e524, 1f));
                let _e530 = unnamed.camera;
                let _e532 = start;
                let _e533 = r_1;
                let _e534 = t_1;
                let _e539 = unnamed.camera;
                let _e541 = h_1;
                let _e544 = h_1[3u];
                gap_1 = (distance(_e530.xyz, (_e532 + (_e533 * _e534))) - distance(_e539.xyz, (_e541.xyz / vec3(_e544))));
                let _e549 = gap_1;
                let _e550 = thickness;
                let _e551 = t_1;
                let _e552 = last_2;
                if (_e549 < (_e550 + (_e551 - _e552))) {
                    let _e556 = t_1;
                    found = _e556;
                    break;
                }
            }
            let _e557 = t_1;
            last_2 = _e557;
            continue;
        } else {
            break;
        }
        continuing {
            let _e558 = k;
            k = (_e558 + 1i);
        }
    }
    let _e560 = found;
    if (_e560 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e562 = last_2;
    lo_2 = _e562;
    let _e563 = found;
    hi_2 = _e563;
    k_1 = 0i;
    loop {
        let _e564 = k_1;
        if (_e564 < 6i) {
            let _e566 = lo_2;
            let _e567 = hi_2;
            mid = (0.5f * (_e566 + _e567));
            let _e570 = origin;
            let _e571 = along;
            let _e572 = mid;
            clip_1 = (_e570 + (_e571 * _e572));
            let _e575 = clip_1;
            let _e578 = clip_1[3u];
            ndc_3 = (_e575.xyz / vec3(_e578));
            let _e581 = ndc_3;
            param_58 = _e581;
            let _e582 = historyUV_u0028_vf3_u003b((&param_58));
            let _e583 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e582, 0f);
            d_4 = _e583.x;
            let _e585 = d_4;
            let _e587 = ndc_3[2u];
            if (_e585 < _e587) {
                let _e589 = mid;
                hi_2 = _e589;
            } else {
                let _e590 = mid;
                lo_2 = _e590;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e591 = k_1;
            k_1 = (_e591 + 1i);
        }
    }
    let _e593 = origin;
    let _e594 = along;
    let _e595 = hi_2;
    clip_2 = (_e593 + (_e594 * _e595));
    let _e598 = clip_2;
    let _e601 = clip_2[3u];
    ndc_4 = (_e598.xyz / vec3(_e601));
    let _e604 = ndc_4;
    param_59 = _e604;
    let _e605 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e605;
    let _e606 = uv_4;
    let _e607 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e606, 0f);
    d_5 = _e607.x;
    let _e609 = d_5;
    if (_e609 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e613 = unnamed_1.reflectionMatrices[1i];
    let _e614 = ndc_4;
    let _e615 = _e614.xy;
    let _e616 = d_5;
    h_2 = (_e613 * vec4<f32>(_e615.x, _e615.y, _e616, 1f));
    let _e621 = h_2;
    let _e624 = h_2[3u];
    hit_1 = (_e621.xyz / vec3(_e624));
    let _e629 = unnamed_1.reflectionMatrices[2i];
    let _e630 = hit_1;
    before = (_e629 * vec4<f32>(_e630.x, _e630.y, _e630.z, 1f));
    let _e637 = before[3u];
    if (_e637 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e639 = before;
    let _e642 = before[3u];
    previous = (_e639.xyz / vec3(_e642));
    let _e645 = previous;
    if any((abs(_e645.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e650 = previous;
    param_60 = _e650;
    let _e651 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e651;
    let _e652 = back;
    let _e653 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e652, 0f);
    pd = _e653.x;
    let _e655 = pd;
    if (_e655 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e659 = unnamed_1.reflectionMatrices[3i];
    let _e660 = previous;
    let _e661 = _e660.xy;
    let _e662 = pd;
    ph = (_e659 * vec4<f32>(_e661.x, _e661.y, _e662, 1f));
    let _e667 = thickness;
    let _e670 = unnamed.camera;
    let _e672 = hit_1;
    tolerance = max((0.5f * _e667), (0.02f * distance(_e670.xyz, _e672)));
    let _e676 = ph;
    let _e679 = ph[3u];
    let _e682 = hit_1;
    let _e684 = tolerance;
    if (distance((_e676.xyz / vec3(_e679)), _e682) > _e684) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e686 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e686));
    let _e689 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e689));
    let _e694 = back;
    let _e695 = size_3;
    let _e698 = limit_1;
    let _e700 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e694, (vec2(0.5f) / _e695), _e698), 0f);
    c_6 = _e700.xyz;
    let _e702 = (*roughness_3);
    let _e703 = (*roughness_3);
    let _e705 = hi_2;
    let _e708 = unnamed.camera;
    let _e710 = hit_1;
    spread = min((((_e702 * _e703) * _e705) / max(distance(_e708.xyz, _e710), 0.1f)), 0.05f);
    let _e715 = spread;
    let _e717 = size_3[1u];
    if ((_e715 * _e717) >= 1f) {
        let _e720 = spread;
        let _e722 = size_3[1u];
        let _e725 = size_3[0u];
        let _e727 = spread;
        o = vec2<f32>(((_e720 * _e722) / _e725), _e727);
        let _e729 = back;
        let _e730 = o;
        let _e732 = size_3;
        let _e735 = limit_1;
        let _e737 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e729 + _e730), (vec2(0.5f) / _e732), _e735), 0f);
        let _e739 = c_6;
        c_6 = (_e739 + _e737.xyz);
        let _e741 = back;
        let _e742 = o;
        let _e744 = size_3;
        let _e747 = limit_1;
        let _e749 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e741 - _e742), (vec2(0.5f) / _e744), _e747), 0f);
        let _e751 = c_6;
        c_6 = (_e751 + _e749.xyz);
        let _e753 = back;
        let _e755 = o[0u];
        let _e757 = o[1u];
        let _e761 = size_3;
        let _e764 = limit_1;
        let _e766 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e753 + vec2<f32>(_e755, -(_e757))), (vec2(0.5f) / _e761), _e764), 0f);
        let _e768 = c_6;
        c_6 = (_e768 + _e766.xyz);
        let _e770 = back;
        let _e772 = o[0u];
        let _e775 = o[1u];
        let _e778 = size_3;
        let _e781 = limit_1;
        let _e783 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e770 + vec2<f32>(-(_e772), _e775)), (vec2(0.5f) / _e778), _e781), 0f);
        let _e785 = c_6;
        c_6 = (_e785 + _e783.xyz);
        let _e787 = c_6;
        c_6 = (_e787 * 0.2f);
    }
    let _e790 = surfaceMode[1u];
    if (_e790 < 0.5f) {
        let _e792 = c_6;
        param_61 = _e792;
        let _e793 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e793;
    }
    let _e796 = unnamed.sun[3u];
    let _e798 = c_6;
    c_6 = (_e798 / vec3(max(_e796, 0.000001f)));
    let _e801 = uv_4;
    let _e802 = uv_4;
    let _e806 = back;
    let _e807 = back;
    edge_1 = min(min(_e801, (vec2(1f) - _e802)), min(_e806, (vec2(1f) - _e807)));
    let _e812 = fade;
    let _e814 = edge_1[0u];
    let _e816 = edge_1[1u];
    confidence = (_e812 * smoothstep(0f, 0.06f, min(_e814, _e816)));
    let _e820 = hi_2;
    let _e821 = reach_1;
    let _e825 = confidence;
    confidence = (_e825 * (1f - smoothstep(0.75f, 1f, (_e820 / _e821))));
    let _e827 = c_6;
    let _e828 = max(_e827, vec3<f32>(0f, 0f, 0f));
    let _e829 = confidence;
    let _e831 = settings[0u];
    return vec4<f32>(_e828.x, _e828.y, _e828.z, (_e829 * _e831));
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

    let _e373 = unnamed_1.localLights[0i][1u];
    intensity = _e373;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e374 = (*n_9);
    param_62 = _e374;
    let _e375 = (*v_5);
    param_63 = _e375;
    let _e376 = (*roughness_4);
    param_64 = _e376;
    let _e377 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e377;
    let _e378 = screenOcclusion_u0028_();
    let _e379 = (*ao_1);
    (*ao_1) = (_e379 * _e378);
    let _e381 = (*n_9);
    param_65 = _e381;
    let _e382 = (*v_5);
    param_66 = _e382;
    let _e383 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e383;
    let _e384 = intensity;
    if (_e384 < 0f) {
        let _e386 = baked;
        let _e389 = baked[3u];
        let _e392 = (*base_2);
        let _e394 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e386.xyz, vec3(_e389)) * _e392) * (1f - _e394));
        let _e398 = traced[3u];
        if (_e398 > 0f) {
            let _e400 = (*n_9);
            let _e401 = (*v_5);
            nv = clamp(dot(_e400, _e401), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e404 = (*roughness_4);
            let _e405 = c0_;
            let _e407 = c1_;
            q_1 = ((_e405 * _e404) + _e407);
            let _e410 = q_1[0u];
            let _e412 = q_1[0u];
            let _e414 = nv;
            let _e419 = q_1[0u];
            let _e422 = q_1[1u];
            a004_ = ((min((_e410 * _e412), exp2((-9.28f * _e414))) * _e419) + _e422);
            let _e424 = a004_;
            let _e426 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e424) + _e426.zw);
            let _e429 = traced;
            let _e432 = traced[3u];
            let _e434 = (*base_2);
            let _e435 = (*metallic_1);
            let _e439 = ab[0u];
            let _e442 = ab[1u];
            let _e446 = (*ao_1);
            (*reflection_1) = (((_e429.xyz * _e432) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e434, vec3(_e435)) * _e439) + vec3(_e442))) * _e446);
        }
        let _e448 = ambient;
        let _e449 = (*ao_1);
        let _e451 = (*reflection_1);
        return ((_e448 * _e449) + _e451);
    }
    let _e456 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e456, 1f);
    let _e458 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e458));
    let _e461 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e461).x) / 6f);
    let _e469 = unnamed_1.bakedLight[3i][3u];
    if (_e469 > 0f) {
        let _e474 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e474;
        let _e475 = textureDimensions(environmentMapTexture, 0i);
        let _e478 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e475)) / vec2(_e478));
    }
    let _e481 = (*v_5);
    let _e483 = (*n_9);
    r_2 = reflect(-(_e481), _e483);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e488 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e488);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e490 = i_4;
        if (_e490 < 4i) {
            let _e492 = i_4;
            let _e493 = probes;
            let _e495 = rest;
            if ((_e492 >= _e493) || (_e495 <= 0f)) {
                break;
            }
            let _e498 = i_4;
            param_67 = _e498;
            let _e499 = world_1;
            param_68 = _e499;
            let _e500 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e501 = rest;
            w = min(_e500, _e501);
            let _e503 = w;
            if (_e503 <= 0f) {
                continue;
            }
            let _e505 = w;
            let _e506 = i_4;
            let _e512 = unnamed_1.reflectionData[(5i + (2i * _e506))][3u];
            scale = (_e505 * _e512);
            let _e514 = scale;
            let _e515 = i_4;
            param_69 = _e515;
            let _e516 = world_1;
            param_70 = _e516;
            let _e517 = r_2;
            param_71 = _e517;
            let _e518 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e518;
            let _e519 = pitch_3;
            param_73 = _e519;
            let _e520 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e521 = i_4;
            param_74 = _e520;
            param_75 = f32((_e521 + 1i));
            let _e524 = (*roughness_4);
            param_76 = _e524;
            let _e525 = grid_2;
            param_77 = _e525;
            let _e526 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e528 = prefiltered;
            prefiltered = (_e528 + (_e526 * _e514));
            let _e530 = scale;
            let _e531 = (*n_9);
            param_78 = _e531;
            let _e532 = pitch_3;
            param_79 = _e532;
            let _e533 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e534 = i_4;
            param_80 = _e533;
            param_81 = f32((_e534 + 1i));
            let _e537 = grid_2;
            param_82 = _e537;
            let _e538 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e540 = irradianceOverPi;
            irradianceOverPi = (_e540 + (_e538 * _e530));
            let _e542 = w;
            let _e543 = rest;
            rest = (_e543 - _e542);
            continue;
        } else {
            break;
        }
        continuing {
            let _e545 = i_4;
            i_4 = (_e545 + 1i);
        }
    }
    let _e547 = rest;
    if (_e547 > 0f) {
        let _e549 = rest;
        let _e550 = intensity;
        let _e552 = r_2;
        param_83 = _e552;
        let _e553 = pitch_3;
        param_84 = _e553;
        let _e554 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e554;
        param_86 = 0f;
        let _e555 = (*roughness_4);
        param_87 = _e555;
        let _e556 = grid_2;
        param_88 = _e556;
        let _e557 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e559 = prefiltered;
        prefiltered = (_e559 + (_e557 * (_e549 * _e550)));
        let _e561 = rest;
        let _e562 = intensity;
        let _e564 = (*n_9);
        param_89 = _e564;
        let _e565 = pitch_3;
        param_90 = _e565;
        let _e566 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e566;
        param_92 = 0f;
        let _e567 = grid_2;
        param_93 = _e567;
        let _e568 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e570 = irradianceOverPi;
        irradianceOverPi = (_e570 + (_e568 * (_e561 * _e562)));
    }
    let _e573 = baked[3u];
    if (_e573 > 0f) {
        let _e575 = baked;
        let _e578 = irradianceOverPi;
        dark = min(1f, (dot(_e575.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e578, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e583 = dark;
        let _e585 = baked[3u];
        let _e587 = prefiltered;
        prefiltered = (_e587 * mix(1f, _e583, _e585));
        let _e589 = irradianceOverPi;
        let _e590 = baked;
        let _e593 = baked[3u];
        irradianceOverPi = mix(_e589, _e590.xyz, vec3(_e593));
    }
    let _e596 = prefiltered;
    let _e597 = traced;
    let _e600 = traced[3u];
    prefiltered = mix(_e596, _e597.xyz, vec3(_e600));
    let _e603 = (*n_9);
    let _e604 = (*v_5);
    let _e607 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e603, _e604), 0f, 1f), _e607);
    let _e609 = pitch_3;
    param_95 = _e609;
    let _e610 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e610;
    let _e611 = lut;
    let _e613 = grid_2;
    let _e615 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e611 + vec2<f32>(0f, 7f)) / _e613), 0f);
    ab_1 = _e615.xy;
    let _e617 = (*base_2);
    let _e618 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e617, vec3(_e618));
    let _e621 = f0_;
    let _e623 = ab_1[0u];
    let _e626 = ab_1[1u];
    f_2 = ((_e621 * _e623) + vec3(_e626));
    let _e629 = (*ao_1);
    let _e630 = prefiltered;
    let _e632 = f_2;
    (*reflection_1) = ((_e630 * _e629) * _e632);
    let _e634 = (*reflection_1);
    let _e635 = (*ao_1);
    let _e636 = irradianceOverPi;
    let _e638 = (*base_2);
    let _e640 = (*metallic_1);
    let _e643 = f_2;
    return (_e634 + ((((_e636 * _e635) * _e638) * (1f - _e640)) * (vec3(1f) - _e643)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_12: f32;

    let _e305 = (*gap_2);
    if (_e305 <= 0f) {
        local_12 = 1f;
    } else {
        let _e307 = (*gap_2);
        let _e309 = lightDepth;
        local_12 = exp((-(_e307) / max(_e309, 0.000001f)));
    }
    let _e313 = local_12;
    return _e313;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e303 = lightDepth;
    return (_e303 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e304 = (*index_2);
    let _e306 = (*index_2);
    let _e310 = textureLoad(localLightDataTexture, vec2<i32>((_e304 & 255i), (_e306 >> u32(8i))), 0i);
    return _e310;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;
    var param_99: i32;

    let _e312 = unnamed_1.localLights[0i][0u];
    let _e315 = (*tile_1);
    at_5 = ((4i * i32(_e312)) + (4i * _e315));
    let _e318 = at_5;
    param_96 = _e318;
    let _e319 = lightTexel_u0028_i1_u003b((&param_96));
    let _e320 = at_5;
    param_97 = (_e320 + 1i);
    let _e322 = lightTexel_u0028_i1_u003b((&param_97));
    let _e323 = at_5;
    param_98 = (_e323 + 2i);
    let _e325 = lightTexel_u0028_i1_u003b((&param_98));
    let _e326 = at_5;
    param_99 = (_e326 + 3i);
    let _e328 = lightTexel_u0028_i1_u003b((&param_99));
    return mat4x4<f32>(vec4<f32>(_e319.x, _e319.y, _e319.z, _e319.w), vec4<f32>(_e322.x, _e322.y, _e322.z, _e322.w), vec4<f32>(_e325.x, _e325.y, _e325.z, _e325.w), vec4<f32>(_e328.x, _e328.y, _e328.z, _e328.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var nl: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_13: i32;
    var param_102: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_103: i32;
    var p_5: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_3: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_104: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_1: f32;
    var gap_3: vec4<f32>;
    var a_2: f32;
    var param_105: f32;
    var b: f32;
    var param_106: f32;
    var c_7: f32;
    var param_107: f32;
    var d_6: f32;
    var param_108: f32;
    var phi_3479_: bool;
    var phi_3490_: bool;

    let _e352 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e352));
    let _e356 = size_4[0u];
    tile_2 = vec2((_e356 / 6f));
    let _e359 = (*setting);
    slot = (i32(_e359) - 1i);
    let _e363 = size_4[1u];
    let _e365 = tile_2[1u];
    rows = i32(((_e363 / _e365) + 0.5f));
    let _e369 = (*distanceToLight);
    let _e372 = tile_2[0u];
    footprint = ((2f * _e369) / _e372);
    let _e374 = (*shadowSpread);
    let _e375 = footprint;
    footprint = (_e375 * _e374);
    let _e377 = surfaceNormal_1;
    param_100 = _e377;
    param_101 = vec3<f32>(0f, 1f, 0f);
    let _e378 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    normal = _e378;
    let _e379 = normal;
    let _e380 = (*l);
    nl = dot(_e379, _e380);
    let _e382 = nl;
    if (_e382 < 0f) {
        let _e384 = normal;
        normal = -(_e384);
    }
    let _e386 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e386 > 1f));
    let _e389 = world_1;
    let _e390 = shadowOffset;
    let _e392 = footprint;
    let _e393 = normal;
    let _e394 = nl;
    let _e395 = nl;
    let _e401 = towardLight;
    let _e402 = (*l);
    receiver = ((_e389 + _e390) + (((_e393 * sqrt(max(0f, (1f - (_e394 * _e395))))) + (_e402 * _e401)) * _e392));
    let _e407 = (*spot);
    if _e407 {
        local_13 = 0i;
    } else {
        let _e408 = receiver;
        let _e409 = (*position);
        param_102 = (_e408 - _e409);
        let _e411 = pointFace_u0028_vf3_u003b((&param_102));
        local_13 = _e411;
    }
    let _e412 = local_13;
    face_3 = _e412;
    let _e413 = slot;
    let _e414 = rows;
    let _e416 = face_3;
    let _e418 = slot;
    let _e419 = rows;
    cell_2 = vec2<i32>(((_e413 / _e414) + _e416), (_e418 - (i32(floor((f32(_e418) / f32(_e419)))) * _e419)));
    let _e429 = cell_2[1u];
    let _e432 = cell_2[0u];
    param_103 = ((6i * _e429) + _e432);
    let _e434 = localShadowMatrix_u0028_i1_u003b((&param_103));
    let _e435 = receiver;
    clip_3 = (_e434 * vec4<f32>(_e435.x, _e435.y, _e435.z, 1f));
    let _e442 = clip_3[3u];
    if (_e442 <= 0f) {
        return 1f;
    }
    let _e444 = clip_3;
    let _e447 = clip_3[3u];
    p_5 = (_e444.xyz / vec3(_e447));
    let _e451 = p_5[2u];
    let _e452 = (_e451 < 0f);
    phi_3479_ = _e452;
    if !(_e452) {
        let _e455 = p_5[2u];
        phi_3479_ = (_e455 > 1f);
    }
    let _e458 = phi_3479_;
    phi_3490_ = _e458;
    if !(_e458) {
        let _e460 = p_5;
        phi_3490_ = any((abs(_e460.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e466 = phi_3490_;
    if _e466 {
        return 1f;
    }
    let _e467 = p_5;
    uv_5 = ((_e467.xy * 0.5f) + vec2(0.5f));
    let _e473 = uv_5[1u];
    uv_5[1u] = (1f - _e473);
    let _e476 = uv_5;
    let _e477 = tile_2;
    texel_1 = ((_e476 * _e477) - vec2(0.5f));
    let _e481 = texel_1;
    first_1 = (floor(_e481) + vec2(0.5f));
    let _e485 = tile_2;
    let _e486 = cell_2;
    origin_1 = (_e485 * vec2<f32>(_e486));
    let _e489 = origin_1;
    let _e490 = first_1;
    let _e491 = tile_2;
    let _e496 = size_4;
    lo_3 = ((_e489 + clamp(_e490, vec2<f32>(0.5f, 0.5f), (_e491 - vec2(0.5f)))) / _e496);
    let _e498 = origin_1;
    let _e499 = first_1;
    let _e502 = tile_2;
    let _e507 = size_4;
    hi_3 = ((_e498 + clamp((_e499 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e502 - vec2(0.5f)))) / _e507);
    let _e509 = texel_1;
    f_3 = fract(_e509);
    let _e512 = p_5[2u];
    z = (_e512 - 0.0000005f);
    let _e514 = lo_3;
    let _e515 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e514, 0f);
    let _e518 = hi_3[0u];
    let _e520 = lo_3[1u];
    let _e522 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e518, _e520), 0f);
    let _e525 = lo_3[0u];
    let _e527 = hi_3[1u];
    let _e529 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e525, _e527), 0f);
    let _e531 = hi_3;
    let _e532 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e531, 0f);
    storedDepth = vec4<f32>(_e515.x, _e522.x, _e529.x, _e532.x);
    let _e535 = entersSurface_u0028_();
    lightEnters = _e535;
    let _e536 = lightEnters;
    if _e536 {
        let _e538 = cell_2[1u];
        let _e541 = cell_2[0u];
        param_104 = ((6i * _e538) + _e541);
        let _e543 = localShadowMatrix_u0028_i1_u003b((&param_104));
        m = _e543;
        let _e546 = m[0][2u];
        let _e549 = m[1][2u];
        let _e552 = m[2][2u];
        alongZ = vec3<f32>(_e546, _e549, _e552);
        let _e556 = m[0][3u];
        let _e559 = m[1][3u];
        let _e562 = m[2][3u];
        alongW = vec3<f32>(_e556, _e559, _e562);
        let _e564 = alongZ;
        let _e565 = alongW;
        let _e567 = alongW;
        let _e568 = alongW;
        slope = (dot(_e564, _e565) / dot(_e567, _e568));
        let _e573 = m[3][2u];
        let _e574 = slope;
        let _e577 = m[3][3u];
        start_1 = (_e573 - (_e574 * _e577));
        let _e581 = clip_3[3u];
        let _e582 = start_1;
        let _e583 = storedDepth;
        let _e584 = slope;
        gap_3 = (vec4(_e581) - (vec4(_e582) / min((_e583 - vec4(_e584)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e593 = gap_3[0u];
        param_105 = _e593;
        let _e594 = pastOccluder_u0028_f1_u003b((&param_105));
        a_2 = _e594;
        let _e596 = gap_3[1u];
        param_106 = _e596;
        let _e597 = pastOccluder_u0028_f1_u003b((&param_106));
        b = _e597;
        let _e599 = gap_3[2u];
        param_107 = _e599;
        let _e600 = pastOccluder_u0028_f1_u003b((&param_107));
        c_7 = _e600;
        let _e602 = gap_3[3u];
        param_108 = _e602;
        let _e603 = pastOccluder_u0028_f1_u003b((&param_108));
        d_6 = _e603;
    } else {
        let _e604 = z;
        let _e606 = storedDepth[0u];
        a_2 = step(_e604, _e606);
        let _e608 = z;
        let _e610 = storedDepth[1u];
        b = step(_e608, _e610);
        let _e612 = z;
        let _e614 = storedDepth[2u];
        c_7 = step(_e612, _e614);
        let _e616 = z;
        let _e618 = storedDepth[3u];
        d_6 = step(_e616, _e618);
    }
    let _e620 = a_2;
    let _e621 = b;
    let _e623 = f_3[0u];
    let _e625 = c_7;
    let _e626 = d_6;
    let _e628 = f_3[0u];
    let _e631 = f_3[1u];
    let _e633 = (*setting);
    return mix(mix(mix(_e620, _e621, _e623), mix(_e625, _e626, _e628), _e631), 1f, fract(_e633));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_4: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_14: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e327 = (*v_6);
    let _e328 = (*l_1);
    param_109 = (_e327 + _e328);
    let _e330 = (*n_10);
    param_110 = _e330;
    let _e331 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_109), (&param_110));
    h_3 = _e331;
    let _e332 = (*n_10);
    let _e333 = (*l_1);
    nl_1 = clamp(dot(_e332, _e333), 0f, 1f);
    let _e336 = (*n_10);
    let _e337 = (*v_6);
    nv_1 = clamp(dot(_e336, _e337), 0f, 1f);
    let _e340 = (*n_10);
    let _e341 = h_3;
    nh = clamp(dot(_e340, _e341), 0f, 1f);
    let _e344 = (*v_6);
    let _e345 = h_3;
    vh = clamp(dot(_e344, _e345), 0f, 1f);
    let _e348 = (*roughness_5);
    let _e349 = (*roughness_5);
    alpha = (_e348 * _e349);
    let _e351 = alpha;
    let _e352 = alpha;
    a2_ = (_e351 * _e352);
    let _e354 = nh;
    let _e355 = nh;
    let _e358 = a2_;
    let _e359 = nh;
    let _e361 = nh;
    f_4 = ((1f - (_e354 * _e355)) + ((_e358 * _e359) * _e361));
    let _e364 = a2_;
    let _e365 = f_4;
    let _e367 = f_4;
    distribution = (_e364 / ((3.1415927f * _e365) * _e367));
    let _e370 = nl_1;
    let _e371 = nv_1;
    let _e372 = nv_1;
    let _e374 = a2_;
    let _e377 = a2_;
    let _e381 = nv_1;
    let _e382 = nl_1;
    let _e383 = nl_1;
    let _e385 = a2_;
    let _e388 = a2_;
    smith = ((_e370 * sqrt((((_e371 * _e372) * (1f - _e374)) + _e377))) + (_e381 * sqrt((((_e382 * _e383) * (1f - _e385)) + _e388))));
    let _e393 = smith;
    if (_e393 > 0f) {
        let _e395 = (*highlight);
        let _e396 = distribution;
        let _e398 = smith;
        local_14 = ((_e395 * _e396) * (0.5f / _e398));
    } else {
        local_14 = 0f;
    }
    let _e401 = local_14;
    specular = _e401;
    let _e402 = vh;
    schlick = pow((1f - _e402), 5f);
    let _e405 = (*base_3);
    let _e408 = specular;
    let _e410 = schlick;
    dielectric = mix((_e405 / vec3(3.1415927f)), vec3(_e408), vec3((0.04f + (0.96f * _e410))));
    let _e415 = (*base_3);
    let _e416 = schlick;
    let _e419 = specular;
    metal = (mix(_e415, vec3<f32>(1f, 1f, 1f), vec3(_e416)) * _e419);
    let _e421 = nl_1;
    let _e423 = dielectric;
    let _e424 = metal;
    let _e425 = (*metallic_2);
    return (mix(_e423, _e424, vec3(_e425)) * (3.1415927f * _e421));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e307 = (*scatter)[0u];
    let _e309 = (*scatter)[1u];
    let _e311 = (*scatter)[2u];
    mostScatter = max(_e307, max(_e309, _e311));
    let _e314 = (*shadow_1);
    let _e317 = mostScatter;
    let _e318 = (*scatter);
    return pow(vec3(max(_e314, 0.00001f)), clamp((vec3(_e317) / max(_e318, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_113: vec3<f32>;
    var param_114: f32;
    var param_115: f32;
    var param_116: f32;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;

    let _e325 = (*v_7);
    let _e326 = (*l_2);
    param_111 = (_e325 + _e326);
    let _e328 = (*n_11);
    param_112 = _e328;
    let _e329 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_111), (&param_112));
    h_4 = _e329;
    let _e330 = (*n_11);
    let _e331 = (*l_2);
    let _e334 = (*smoothNormal);
    let _e335 = (*l_2);
    let _e338 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e330, _e331)), vec3(dot(_e334, _e335)), min((_e338 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e342 = facing_1;
    let _e343 = (*scatter_1);
    let _e345 = (*scatter_1);
    wrapLight = clamp(((_e342 + _e343) / (vec3(1f) + _e345)), vec3(0f), vec3(1f));
    let _e352 = wrapLight;
    let _e354 = (*scatter_1);
    let _e358 = (*scatter_1);
    let _e362 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e352, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e354)) * (vec3(2f) + _e358)) / (vec3(2f) + (_e362 * 2f)));
    let _e367 = (*v_7);
    let _e368 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e367, _e368), 0f, 1f)), 5f)));
    let _e375 = (*base_4);
    let _e376 = fresnel;
    let _e379 = wrapDiffuse;
    param_113 = vec3<f32>(0f, 0f, 0f);
    param_114 = 0f;
    let _e381 = (*roughness_6);
    param_115 = _e381;
    let _e382 = (*highlight_1);
    param_116 = _e382;
    let _e383 = (*n_11);
    param_117 = _e383;
    let _e384 = (*v_7);
    param_118 = _e384;
    let _e385 = (*l_2);
    param_119 = _e385;
    let _e386 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
    return (((_e375 * (1f - _e376)) * _e379) + _e386);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e305 = (*width_1);
    let _e307 = (*offset);
    let _e309 = (*offset);
    let _e311 = (*width_1);
    let _e312 = (*width_1);
    return ((0.3989423f / _e305) * exp((((-0.5f * _e307) * _e309) / (_e311 * _e312))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var param_120: f32;
    var param_121: f32;
    var bentIndex: f32;
    var h_5: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_122: f32;
    var param_123: f32;
    var edge_2: f32;
    var param_124: f32;
    var param_125: f32;
    var facing_2: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e339 = (*t_2);
    let _e340 = (*l_3);
    sinL = clamp(dot(_e339, _e340), -1f, 1f);
    let _e343 = (*t_2);
    let _e344 = (*v_8);
    sinV = clamp(dot(_e343, _e344), -1f, 1f);
    let _e347 = sinV;
    let _e349 = sinL;
    cosD = cos((0.5f * abs((asin(_e347) - asin(_e349)))));
    let _e355 = (*l_3);
    let _e356 = sinL;
    let _e357 = (*t_2);
    lAcross = (_e355 - (_e357 * _e356));
    let _e360 = (*v_8);
    let _e361 = sinV;
    let _e362 = (*t_2);
    vAcross = (_e360 - (_e362 * _e361));
    let _e365 = lAcross;
    let _e366 = vAcross;
    let _e368 = lAcross;
    let _e369 = lAcross;
    let _e371 = vAcross;
    let _e372 = vAcross;
    cosPhi = (dot(_e365, _e366) * inverseSqrt(((dot(_e368, _e369) * dot(_e371, _e372)) + 0.000001f)));
    let _e378 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e378)), 0f, 1f));
    let _e383 = (*roughness_7);
    let _e384 = (*roughness_7);
    width_2 = max((_e383 * _e384), 0.03f);
    let _e389 = unnamed.drawFiber[1u];
    scaleLean = _e389;
    let _e390 = sinL;
    let _e391 = sinV;
    sinSum = (_e390 + _e391);
    let _e393 = (*v_8);
    let _e394 = (*l_3);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e393, _e394))), 0f, 1f))), 5f);
    let _e402 = (*base_5);
    hairPigment = clamp(_e402, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e404 = (*highlight_2);
    let _e405 = sinSum;
    let _e406 = scaleLean;
    let _e409 = width_2;
    param_120 = _e409;
    param_121 = (_e405 + (2f * _e406));
    let _e410 = strandLobe_u0028_f1_u003b_f1_u003b((&param_120), (&param_121));
    let _e413 = cosHalf;
    let _e415 = grazeWeight;
    light_6 = vec3(((((_e404 * _e410) * 0.25f) * _e413) * (0.0465f + (0.9535f * _e415))));
    let _e420 = cosD;
    let _e422 = cosD;
    bentIndex = ((1.19f / _e420) + (0.36f * _e422));
    let _e425 = cosPhi;
    let _e428 = bentIndex;
    let _e431 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e425)) / _e428)) * _e431);
    let _e433 = cosD;
    let _e434 = h_5;
    let _e435 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e433 * sqrt(clamp((1f - (_e434 * _e435)), 0f, 1f)))), 5f))));
    let _e446 = hairPigment;
    let _e447 = h_5;
    let _e448 = h_5;
    let _e450 = bentIndex;
    let _e451 = bentIndex;
    let _e458 = cosD;
    passOnce = pow(_e446, vec3(((0.5f * sqrt(clamp((1f - ((_e447 * _e448) / (_e450 * _e451))), 0f, 1f))) / _e458)));
    let _e464 = unnamed.drawFiber[0u];
    let _e465 = width_2;
    let _e467 = sinSum;
    let _e468 = scaleLean;
    param_122 = (0.5f * _e465);
    param_123 = (_e467 - _e468);
    let _e470 = strandLobe_u0028_f1_u003b_f1_u003b((&param_122), (&param_123));
    let _e472 = cosPhi;
    let _e477 = passIn;
    let _e479 = passIn;
    let _e481 = passOnce;
    let _e483 = light_6;
    light_6 = (_e483 + (_e481 * ((((_e464 * _e470) * exp(((-3.65f * _e472) - 3.98f))) * _e477) * _e479)));
    let _e485 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e485)), 5f))));
    let _e492 = (*highlight_2);
    let _e493 = width_2;
    let _e495 = sinSum;
    let _e496 = scaleLean;
    param_124 = (2f * _e493);
    param_125 = (_e495 - (4f * _e496));
    let _e499 = strandLobe_u0028_f1_u003b_f1_u003b((&param_124), (&param_125));
    let _e501 = cosPhi;
    let _e506 = edge_2;
    let _e508 = edge_2;
    let _e510 = edge_2;
    let _e513 = hairPigment;
    let _e514 = cosD;
    let _e519 = light_6;
    light_6 = (_e519 + (pow(_e513, vec3((0.8f / _e514))) * (((((_e492 * _e499) * exp(((17f * _e501) - 16.78f))) * _e506) * _e508) * (1f - _e510))));
    let _e521 = vAcross;
    param_126 = _e521;
    let _e522 = (*v_8);
    param_127 = _e522;
    let _e523 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    facing_2 = _e523;
    let _e524 = facing_2;
    let _e525 = (*l_3);
    wrapLight_1 = clamp(((dot(_e524, _e525) + 1f) * 0.25f), 0f, 1f);
    let _e530 = hairPigment;
    pigmentLuma = max(dot(_e530, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e533 = hairPigment;
    let _e535 = wrapLight_1;
    let _e539 = hairPigment;
    let _e540 = pigmentLuma;
    let _e543 = (*shadow_2);
    let _e548 = light_6;
    light_6 = (_e548 + (((sqrt(_e533) * _e535) / vec3(3.1415927f)) * pow((_e539 / vec3(_e540)), vec3((1f - _e543)))));
    let _e550 = light_6;
    return (max(_e550, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_2: f32;
    var size_5: vec2<f32>;
    var origin_2: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_15: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_2: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var center_1: vec2<f32>;
    var d_7: f32;
    var offset_1: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_2: vec3<f32>;
    var gap_4: f32;
    var phi_1767_: bool;
    var phi_1813_: bool;
    var phi_1945_: bool;
    var phi_1952_: bool;

    let _e336 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e336;
    let _e337 = reach_2;
    let _e339 = (NO_CONTACT_SHADOWS || (_e337 <= 0f));
    phi_1767_ = _e339;
    if !(_e339) {
        let _e341 = (*n_12);
        let _e342 = (*l_4);
        phi_1767_ = (dot(_e341, _e342) <= 0f);
    }
    let _e346 = phi_1767_;
    if _e346 {
        return 1f;
    }
    let _e347 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e347));
    let _e351 = unnamed_1.cameraViewProjection;
    let _e352 = (*p_6);
    origin_2 = (_e351 * vec4<f32>(_e352.x, _e352.y, _e352.z, 1f));
    let _e359 = unnamed_1.cameraViewProjection;
    let _e360 = (*l_4);
    let _e361 = reach_2;
    let _e362 = (_e360 * _e361);
    delta = (_e359 * vec4<f32>(_e362.x, _e362.y, _e362.z, 0f));
    let _e368 = origin_2;
    let _e369 = delta;
    end = (_e368 + _e369);
    let _e372 = origin_2[3u];
    let _e373 = (_e372 <= 0f);
    phi_1813_ = _e373;
    if !(_e373) {
        let _e376 = end[3u];
        phi_1813_ = (_e376 <= 0f);
    }
    let _e379 = phi_1813_;
    if _e379 {
        return 1f;
    }
    let _e380 = origin_2;
    let _e383 = origin_2[3u];
    screen = (_e380.xy / vec2(_e383));
    let _e386 = end;
    let _e389 = end[3u];
    let _e392 = screen;
    let _e394 = size_5;
    pixels = length((((_e386.xy / vec2(_e389)) - _e392) * (_e394 * 0.5f)));
    let _e398 = pixels;
    if (_e398 <= 1f) {
        return 1f;
    }
    let _e400 = pixels;
    weight_1 = smoothstep(1f, 4f, _e400);
    let _e402 = (*dpdx_);
    let _e403 = (*dpdy_);
    plane = cross(_e402, _e403);
    let _e405 = plane;
    let _e406 = plane;
    area = dot(_e405, _e406);
    let _e408 = area;
    if (_e408 > 0.00000000000000000001f) {
        let _e410 = plane;
        let _e411 = area;
        local_15 = (_e410 * inverseSqrt(_e411));
    } else {
        let _e414 = (*n_12);
        local_15 = _e414;
    }
    let _e415 = local_15;
    plane = _e415;
    let _e416 = plane;
    let _e417 = (*l_4);
    if (dot(_e416, _e417) < 0f) {
        let _e420 = plane;
        plane = -(_e420);
    }
    let _e422 = reach_2;
    let _e424 = (*dpdx_);
    let _e426 = (*dpdy_);
    clearance = max((0.01f * _e422), (0.1f * min(length(_e424), length(_e426))));
    let _e431 = origin_2;
    let _e433 = unnamed_1.cameraViewProjection;
    let _e434 = plane;
    let _e435 = reach_2;
    let _e437 = (_e434 * (0.02f * _e435));
    start_2 = (_e431 + (_e433 * vec4<f32>(_e437.x, _e437.y, _e437.z, 0f)));
    k_2 = 1i;
    loop {
        let _e444 = k_2;
        if (_e444 <= 8i) {
            let _e446 = k_2;
            t_3 = (f32(_e446) / 8f);
            let _e449 = start_2;
            let _e450 = delta;
            let _e451 = t_3;
            clip_4 = (_e449 + (_e450 * _e451));
            let _e455 = clip_4[3u];
            if (_e455 <= 0f) {
                break;
            }
            let _e457 = clip_4;
            let _e460 = clip_4[3u];
            ndc_5 = (_e457.xyz / vec3(_e460));
            let _e463 = ndc_5;
            let _e467 = any((abs(_e463.xy) > vec2<f32>(1f, 1f)));
            phi_1945_ = _e467;
            if !(_e467) {
                let _e470 = ndc_5[2u];
                phi_1945_ = (_e470 < 0f);
            }
            let _e473 = phi_1945_;
            phi_1952_ = _e473;
            if !(_e473) {
                let _e476 = ndc_5[2u];
                phi_1952_ = (_e476 > 1f);
            }
            let _e479 = phi_1952_;
            if _e479 {
                break;
            }
            let _e480 = ndc_5;
            let _e485 = size_5;
            let _e487 = size_5;
            let _e494 = size_5;
            uv_6 = ((floor(clamp((((_e480.xy * 0.5f) + vec2(0.5f)) * _e485), vec2<f32>(0f, 0f), (_e487 - vec2(1f)))) + vec2(0.5f)) / _e494);
            let _e496 = uv_6;
            center_1 = ((_e496 * 2f) - vec2(1f));
            let _e501 = uv_6[1u];
            uv_6[1u] = (1f - _e501);
            let _e504 = uv_6;
            let _e505 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e504, 0f);
            d_7 = _e505.x;
            let _e507 = d_7;
            let _e509 = ndc_5[2u];
            if (_e507 >= _e509) {
                continue;
            }
            let _e511 = uv_6;
            let _e512 = size_5;
            let _e514 = gl_FragCoord_1;
            offset_1 = ((_e511 * _e512) - _e514.xy);
            let _e518 = gl_FragCoord_1[2u];
            let _e519 = (*depthSlope);
            let _e520 = offset_1;
            expected = (_e518 + dot(_e519, _e520));
            let _e523 = d_7;
            let _e524 = expected;
            let _e528 = offset_1[0u];
            let _e532 = offset_1[1u];
            if (abs((_e523 - _e524)) <= (0.0000004f * ((1f + abs(_e528)) + abs(_e532)))) {
                continue;
            }
            let _e538 = unnamed_1.cameraInverse;
            let _e539 = center_1;
            let _e540 = d_7;
            hit_2 = (_e538 * vec4<f32>(_e539.x, _e539.y, _e540, 1f));
            let _e546 = hit_2[3u];
            let _e547 = hit_2;
            let _e550 = (_e547.xyz / vec3(_e546));
            hit_2[0u] = _e550.x;
            hit_2[1u] = _e550.y;
            hit_2[2u] = _e550.z;
            let _e557 = hit_2;
            let _e559 = (*p_6);
            let _e561 = plane;
            let _e563 = clearance;
            if (dot((_e557.xyz - _e559), _e561) <= _e563) {
                continue;
            }
            let _e565 = (*p_6);
            let _e566 = plane;
            let _e568 = (*l_4);
            let _e569 = t_3;
            let _e572 = reach_2;
            q_2 = (_e565 + (((_e566 * 0.02f) + (_e568 * _e569)) * _e572));
            let _e576 = unnamed.camera;
            let _e578 = q_2;
            let _e581 = unnamed.camera;
            let _e583 = hit_2;
            gap_4 = (distance(_e576.xyz, _e578) - distance(_e581.xyz, _e583.xyz));
            let _e587 = gap_4;
            let _e588 = reach_2;
            let _e591 = gap_4;
            let _e592 = reach_2;
            if ((_e587 > (0.01f * _e588)) && (_e591 < _e592)) {
                let _e595 = k_2;
                let _e599 = weight_1;
                return mix(1f, (f32((_e595 - 1i)) / 8f), _e599);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e601 = k_2;
            k_2 = (_e601 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_3: f32;
    var size_6: f32;
    var radius: f32;
    var m_1: mat4x4<f32>;
    var c_8: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_7: vec2<f32>;
    var det: f32;
    var slope_1: vec2<f32>;
    var local_16: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_9: f32;
    var lightEnters_1: bool;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_1: f32;
    var d_8: f32;
    var local_17: f32;
    var param_128: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_2: f32;
    var d_9: f32;
    var local_18: f32;
    var param_129: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_3: f32;
    var d_10: f32;
    var local_19: f32;
    var param_130: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_4: f32;
    var d_11: f32;
    var local_20: f32;
    var param_131: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_5: f32;
    var d_12: f32;
    var local_21: f32;
    var param_132: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_6: f32;
    var d_13: f32;
    var local_22: f32;
    var param_133: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_7: f32;
    var d_14: f32;
    var local_23: f32;
    var param_134: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_8: f32;
    var d_15: f32;
    var local_24: f32;
    var param_135: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_9: f32;
    var d_16: f32;
    var local_25: f32;
    var param_136: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_10: f32;
    var d_17: f32;
    var local_26: f32;
    var param_137: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_11: f32;
    var d_18: f32;
    var local_27: f32;
    var param_138: f32;
    var offset_13: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_12: f32;
    var d_19: f32;
    var local_28: f32;
    var param_139: f32;

    let _e400 = (*i_5);
    let _e403 = unnamed_1.cascadeTexels[_e400];
    texel_2 = _e403;
    let _e406 = unnamed_1.cascadeView[3u];
    count_3 = _e406;
    let _e407 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e407).y);
    let _e413 = unnamed_1.cascadeSettings[1u];
    let _e414 = texel_2;
    let _e415 = size_6;
    let _e418 = size_6;
    radius = max((_e413 / (_e414 * _e415)), (1.5f / _e418));
    let _e421 = (*i_5);
    let _e424 = unnamed_1.cascadeMatrices[_e421];
    m_1 = _e424;
    let _e425 = m_1;
    let _e426 = (*p_7);
    let _e427 = (*n_13);
    let _e428 = texel_2;
    let _e431 = (_e426 + (_e427 * (1.4f * _e428)));
    c_8 = (_e425 * vec4<f32>(_e431.x, _e431.y, _e431.z, 1f));
    let _e437 = m_1;
    let _e438 = (*dpdx_1);
    ex = (_e437 * vec4<f32>(_e438.x, _e438.y, _e438.z, 0f)).xyz;
    let _e445 = m_1;
    let _e446 = (*dpdy_1);
    ey = (_e445 * vec4<f32>(_e446.x, _e446.y, _e446.z, 0f)).xyz;
    let _e453 = ex;
    ux = (_e453.xy * 0.5f);
    let _e456 = ey;
    uy = (_e456.xy * 0.5f);
    let _e459 = c_8;
    uv_7 = ((_e459.xy * 0.5f) + vec2(0.5f));
    let _e465 = uv_7[1u];
    uv_7[1u] = (1f - _e465);
    let _e469 = ux[1u];
    ux[1u] = -(_e469);
    let _e473 = uy[1u];
    uy[1u] = -(_e473);
    let _e477 = ux[0u];
    let _e479 = uy[1u];
    let _e482 = ux[1u];
    let _e484 = uy[0u];
    det = ((_e477 * _e479) - (_e482 * _e484));
    let _e487 = det;
    if (abs(_e487) > 0.00000000000001f) {
        let _e491 = ex[2u];
        let _e493 = uy[1u];
        let _e496 = ey[2u];
        let _e498 = ux[1u];
        let _e502 = ey[2u];
        let _e504 = ux[0u];
        let _e507 = ex[2u];
        let _e509 = uy[0u];
        let _e513 = det;
        local_16 = (vec2<f32>(((_e491 * _e493) - (_e496 * _e498)), ((_e502 * _e504) - (_e507 * _e509))) / vec2(_e513));
    } else {
        local_16 = vec2<f32>(0f, 0f);
    }
    let _e516 = local_16;
    slope_1 = _e516;
    let _e517 = radius;
    let _e519 = texel_2;
    let _e521 = size_6;
    let _e523 = (*i_5);
    let _e526 = unnamed_1.cascadeDepths[_e523];
    limit_2 = ((((4f * _e517) * _e519) * _e521) / _e526);
    let _e529 = c_8[2u];
    let _e530 = texel_2;
    let _e532 = (*i_5);
    let _e535 = unnamed_1.cascadeDepths[_e532];
    let _e538 = slope_1;
    let _e540 = size_6;
    let _e542 = limit_2;
    z_1 = ((_e529 - ((0.6f * _e530) / _e535)) - min((length(_e538) / _e540), _e542));
    let _e545 = size_6;
    lo_4 = vec2((0.5f / _e545));
    let _e548 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e548);
    v_9 = 0f;
    let _e550 = entersSurface_u0028_();
    lightEnters_1 = _e550;
    let _e551 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e551);
    let _e553 = uv_7;
    let _e554 = offset_2;
    let _e556 = lo_4;
    let _e557 = hi_4;
    q_3 = clamp((_e553 + _e554), _e556, _e557);
    let _e559 = z_1;
    let _e560 = slope_1;
    let _e561 = offset_2;
    let _e563 = limit_2;
    let _e565 = limit_2;
    plane_1 = (_e559 + clamp(dot(_e560, _e561), -(_e563), _e565));
    let _e568 = (*i_5);
    let _e571 = q_3[0u];
    let _e573 = count_3;
    let _e576 = q_3[1u];
    let _e578 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e568) + _e571) / _e573), _e576), 0f);
    d_8 = _e578.x;
    let _e580 = lightEnters_1;
    if _e580 {
        let _e581 = plane_1;
        let _e582 = d_8;
        let _e584 = (*i_5);
        let _e587 = unnamed_1.cascadeDepths[_e584];
        param_128 = ((_e581 - _e582) * _e587);
        let _e589 = pastOccluder_u0028_f1_u003b((&param_128));
        local_17 = _e589;
    } else {
        let _e590 = plane_1;
        let _e591 = d_8;
        local_17 = step(_e590, _e591);
    }
    let _e593 = local_17;
    let _e594 = v_9;
    v_9 = (_e594 + _e593);
    let _e596 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e596);
    let _e598 = uv_7;
    let _e599 = offset_3;
    let _e601 = lo_4;
    let _e602 = hi_4;
    q_4 = clamp((_e598 + _e599), _e601, _e602);
    let _e604 = z_1;
    let _e605 = slope_1;
    let _e606 = offset_3;
    let _e608 = limit_2;
    let _e610 = limit_2;
    plane_2 = (_e604 + clamp(dot(_e605, _e606), -(_e608), _e610));
    let _e613 = (*i_5);
    let _e616 = q_4[0u];
    let _e618 = count_3;
    let _e621 = q_4[1u];
    let _e623 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e613) + _e616) / _e618), _e621), 0f);
    d_9 = _e623.x;
    let _e625 = lightEnters_1;
    if _e625 {
        let _e626 = plane_2;
        let _e627 = d_9;
        let _e629 = (*i_5);
        let _e632 = unnamed_1.cascadeDepths[_e629];
        param_129 = ((_e626 - _e627) * _e632);
        let _e634 = pastOccluder_u0028_f1_u003b((&param_129));
        local_18 = _e634;
    } else {
        let _e635 = plane_2;
        let _e636 = d_9;
        local_18 = step(_e635, _e636);
    }
    let _e638 = local_18;
    let _e639 = v_9;
    v_9 = (_e639 + _e638);
    let _e641 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e641);
    let _e643 = uv_7;
    let _e644 = offset_4;
    let _e646 = lo_4;
    let _e647 = hi_4;
    q_5 = clamp((_e643 + _e644), _e646, _e647);
    let _e649 = z_1;
    let _e650 = slope_1;
    let _e651 = offset_4;
    let _e653 = limit_2;
    let _e655 = limit_2;
    plane_3 = (_e649 + clamp(dot(_e650, _e651), -(_e653), _e655));
    let _e658 = (*i_5);
    let _e661 = q_5[0u];
    let _e663 = count_3;
    let _e666 = q_5[1u];
    let _e668 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e658) + _e661) / _e663), _e666), 0f);
    d_10 = _e668.x;
    let _e670 = lightEnters_1;
    if _e670 {
        let _e671 = plane_3;
        let _e672 = d_10;
        let _e674 = (*i_5);
        let _e677 = unnamed_1.cascadeDepths[_e674];
        param_130 = ((_e671 - _e672) * _e677);
        let _e679 = pastOccluder_u0028_f1_u003b((&param_130));
        local_19 = _e679;
    } else {
        let _e680 = plane_3;
        let _e681 = d_10;
        local_19 = step(_e680, _e681);
    }
    let _e683 = local_19;
    let _e684 = v_9;
    v_9 = (_e684 + _e683);
    let _e686 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e686);
    let _e688 = uv_7;
    let _e689 = offset_5;
    let _e691 = lo_4;
    let _e692 = hi_4;
    q_6 = clamp((_e688 + _e689), _e691, _e692);
    let _e694 = z_1;
    let _e695 = slope_1;
    let _e696 = offset_5;
    let _e698 = limit_2;
    let _e700 = limit_2;
    plane_4 = (_e694 + clamp(dot(_e695, _e696), -(_e698), _e700));
    let _e703 = (*i_5);
    let _e706 = q_6[0u];
    let _e708 = count_3;
    let _e711 = q_6[1u];
    let _e713 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e703) + _e706) / _e708), _e711), 0f);
    d_11 = _e713.x;
    let _e715 = lightEnters_1;
    if _e715 {
        let _e716 = plane_4;
        let _e717 = d_11;
        let _e719 = (*i_5);
        let _e722 = unnamed_1.cascadeDepths[_e719];
        param_131 = ((_e716 - _e717) * _e722);
        let _e724 = pastOccluder_u0028_f1_u003b((&param_131));
        local_20 = _e724;
    } else {
        let _e725 = plane_4;
        let _e726 = d_11;
        local_20 = step(_e725, _e726);
    }
    let _e728 = local_20;
    let _e729 = v_9;
    v_9 = (_e729 + _e728);
    let _e731 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e731);
    let _e733 = uv_7;
    let _e734 = offset_6;
    let _e736 = lo_4;
    let _e737 = hi_4;
    q_7 = clamp((_e733 + _e734), _e736, _e737);
    let _e739 = z_1;
    let _e740 = slope_1;
    let _e741 = offset_6;
    let _e743 = limit_2;
    let _e745 = limit_2;
    plane_5 = (_e739 + clamp(dot(_e740, _e741), -(_e743), _e745));
    let _e748 = (*i_5);
    let _e751 = q_7[0u];
    let _e753 = count_3;
    let _e756 = q_7[1u];
    let _e758 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e748) + _e751) / _e753), _e756), 0f);
    d_12 = _e758.x;
    let _e760 = lightEnters_1;
    if _e760 {
        let _e761 = plane_5;
        let _e762 = d_12;
        let _e764 = (*i_5);
        let _e767 = unnamed_1.cascadeDepths[_e764];
        param_132 = ((_e761 - _e762) * _e767);
        let _e769 = pastOccluder_u0028_f1_u003b((&param_132));
        local_21 = _e769;
    } else {
        let _e770 = plane_5;
        let _e771 = d_12;
        local_21 = step(_e770, _e771);
    }
    let _e773 = local_21;
    let _e774 = v_9;
    v_9 = (_e774 + _e773);
    let _e776 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e776);
    let _e778 = uv_7;
    let _e779 = offset_7;
    let _e781 = lo_4;
    let _e782 = hi_4;
    q_8 = clamp((_e778 + _e779), _e781, _e782);
    let _e784 = z_1;
    let _e785 = slope_1;
    let _e786 = offset_7;
    let _e788 = limit_2;
    let _e790 = limit_2;
    plane_6 = (_e784 + clamp(dot(_e785, _e786), -(_e788), _e790));
    let _e793 = (*i_5);
    let _e796 = q_8[0u];
    let _e798 = count_3;
    let _e801 = q_8[1u];
    let _e803 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e793) + _e796) / _e798), _e801), 0f);
    d_13 = _e803.x;
    let _e805 = lightEnters_1;
    if _e805 {
        let _e806 = plane_6;
        let _e807 = d_13;
        let _e809 = (*i_5);
        let _e812 = unnamed_1.cascadeDepths[_e809];
        param_133 = ((_e806 - _e807) * _e812);
        let _e814 = pastOccluder_u0028_f1_u003b((&param_133));
        local_22 = _e814;
    } else {
        let _e815 = plane_6;
        let _e816 = d_13;
        local_22 = step(_e815, _e816);
    }
    let _e818 = local_22;
    let _e819 = v_9;
    v_9 = (_e819 + _e818);
    let _e821 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e821);
    let _e823 = uv_7;
    let _e824 = offset_8;
    let _e826 = lo_4;
    let _e827 = hi_4;
    q_9 = clamp((_e823 + _e824), _e826, _e827);
    let _e829 = z_1;
    let _e830 = slope_1;
    let _e831 = offset_8;
    let _e833 = limit_2;
    let _e835 = limit_2;
    plane_7 = (_e829 + clamp(dot(_e830, _e831), -(_e833), _e835));
    let _e838 = (*i_5);
    let _e841 = q_9[0u];
    let _e843 = count_3;
    let _e846 = q_9[1u];
    let _e848 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e838) + _e841) / _e843), _e846), 0f);
    d_14 = _e848.x;
    let _e850 = lightEnters_1;
    if _e850 {
        let _e851 = plane_7;
        let _e852 = d_14;
        let _e854 = (*i_5);
        let _e857 = unnamed_1.cascadeDepths[_e854];
        param_134 = ((_e851 - _e852) * _e857);
        let _e859 = pastOccluder_u0028_f1_u003b((&param_134));
        local_23 = _e859;
    } else {
        let _e860 = plane_7;
        let _e861 = d_14;
        local_23 = step(_e860, _e861);
    }
    let _e863 = local_23;
    let _e864 = v_9;
    v_9 = (_e864 + _e863);
    let _e866 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e866);
    let _e868 = uv_7;
    let _e869 = offset_9;
    let _e871 = lo_4;
    let _e872 = hi_4;
    q_10 = clamp((_e868 + _e869), _e871, _e872);
    let _e874 = z_1;
    let _e875 = slope_1;
    let _e876 = offset_9;
    let _e878 = limit_2;
    let _e880 = limit_2;
    plane_8 = (_e874 + clamp(dot(_e875, _e876), -(_e878), _e880));
    let _e883 = (*i_5);
    let _e886 = q_10[0u];
    let _e888 = count_3;
    let _e891 = q_10[1u];
    let _e893 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e883) + _e886) / _e888), _e891), 0f);
    d_15 = _e893.x;
    let _e895 = lightEnters_1;
    if _e895 {
        let _e896 = plane_8;
        let _e897 = d_15;
        let _e899 = (*i_5);
        let _e902 = unnamed_1.cascadeDepths[_e899];
        param_135 = ((_e896 - _e897) * _e902);
        let _e904 = pastOccluder_u0028_f1_u003b((&param_135));
        local_24 = _e904;
    } else {
        let _e905 = plane_8;
        let _e906 = d_15;
        local_24 = step(_e905, _e906);
    }
    let _e908 = local_24;
    let _e909 = v_9;
    v_9 = (_e909 + _e908);
    let _e911 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e911);
    let _e913 = uv_7;
    let _e914 = offset_10;
    let _e916 = lo_4;
    let _e917 = hi_4;
    q_11 = clamp((_e913 + _e914), _e916, _e917);
    let _e919 = z_1;
    let _e920 = slope_1;
    let _e921 = offset_10;
    let _e923 = limit_2;
    let _e925 = limit_2;
    plane_9 = (_e919 + clamp(dot(_e920, _e921), -(_e923), _e925));
    let _e928 = (*i_5);
    let _e931 = q_11[0u];
    let _e933 = count_3;
    let _e936 = q_11[1u];
    let _e938 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e928) + _e931) / _e933), _e936), 0f);
    d_16 = _e938.x;
    let _e940 = lightEnters_1;
    if _e940 {
        let _e941 = plane_9;
        let _e942 = d_16;
        let _e944 = (*i_5);
        let _e947 = unnamed_1.cascadeDepths[_e944];
        param_136 = ((_e941 - _e942) * _e947);
        let _e949 = pastOccluder_u0028_f1_u003b((&param_136));
        local_25 = _e949;
    } else {
        let _e950 = plane_9;
        let _e951 = d_16;
        local_25 = step(_e950, _e951);
    }
    let _e953 = local_25;
    let _e954 = v_9;
    v_9 = (_e954 + _e953);
    let _e956 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e956);
    let _e958 = uv_7;
    let _e959 = offset_11;
    let _e961 = lo_4;
    let _e962 = hi_4;
    q_12 = clamp((_e958 + _e959), _e961, _e962);
    let _e964 = z_1;
    let _e965 = slope_1;
    let _e966 = offset_11;
    let _e968 = limit_2;
    let _e970 = limit_2;
    plane_10 = (_e964 + clamp(dot(_e965, _e966), -(_e968), _e970));
    let _e973 = (*i_5);
    let _e976 = q_12[0u];
    let _e978 = count_3;
    let _e981 = q_12[1u];
    let _e983 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e973) + _e976) / _e978), _e981), 0f);
    d_17 = _e983.x;
    let _e985 = lightEnters_1;
    if _e985 {
        let _e986 = plane_10;
        let _e987 = d_17;
        let _e989 = (*i_5);
        let _e992 = unnamed_1.cascadeDepths[_e989];
        param_137 = ((_e986 - _e987) * _e992);
        let _e994 = pastOccluder_u0028_f1_u003b((&param_137));
        local_26 = _e994;
    } else {
        let _e995 = plane_10;
        let _e996 = d_17;
        local_26 = step(_e995, _e996);
    }
    let _e998 = local_26;
    let _e999 = v_9;
    v_9 = (_e999 + _e998);
    let _e1001 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1001);
    let _e1003 = uv_7;
    let _e1004 = offset_12;
    let _e1006 = lo_4;
    let _e1007 = hi_4;
    q_13 = clamp((_e1003 + _e1004), _e1006, _e1007);
    let _e1009 = z_1;
    let _e1010 = slope_1;
    let _e1011 = offset_12;
    let _e1013 = limit_2;
    let _e1015 = limit_2;
    plane_11 = (_e1009 + clamp(dot(_e1010, _e1011), -(_e1013), _e1015));
    let _e1018 = (*i_5);
    let _e1021 = q_13[0u];
    let _e1023 = count_3;
    let _e1026 = q_13[1u];
    let _e1028 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1018) + _e1021) / _e1023), _e1026), 0f);
    d_18 = _e1028.x;
    let _e1030 = lightEnters_1;
    if _e1030 {
        let _e1031 = plane_11;
        let _e1032 = d_18;
        let _e1034 = (*i_5);
        let _e1037 = unnamed_1.cascadeDepths[_e1034];
        param_138 = ((_e1031 - _e1032) * _e1037);
        let _e1039 = pastOccluder_u0028_f1_u003b((&param_138));
        local_27 = _e1039;
    } else {
        let _e1040 = plane_11;
        let _e1041 = d_18;
        local_27 = step(_e1040, _e1041);
    }
    let _e1043 = local_27;
    let _e1044 = v_9;
    v_9 = (_e1044 + _e1043);
    let _e1046 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1046);
    let _e1048 = uv_7;
    let _e1049 = offset_13;
    let _e1051 = lo_4;
    let _e1052 = hi_4;
    q_14 = clamp((_e1048 + _e1049), _e1051, _e1052);
    let _e1054 = z_1;
    let _e1055 = slope_1;
    let _e1056 = offset_13;
    let _e1058 = limit_2;
    let _e1060 = limit_2;
    plane_12 = (_e1054 + clamp(dot(_e1055, _e1056), -(_e1058), _e1060));
    let _e1063 = (*i_5);
    let _e1066 = q_14[0u];
    let _e1068 = count_3;
    let _e1071 = q_14[1u];
    let _e1073 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1063) + _e1066) / _e1068), _e1071), 0f);
    d_19 = _e1073.x;
    let _e1075 = lightEnters_1;
    if _e1075 {
        let _e1076 = plane_12;
        let _e1077 = d_19;
        let _e1079 = (*i_5);
        let _e1082 = unnamed_1.cascadeDepths[_e1079];
        param_139 = ((_e1076 - _e1077) * _e1082);
        let _e1084 = pastOccluder_u0028_f1_u003b((&param_139));
        local_28 = _e1084;
    } else {
        let _e1085 = plane_12;
        let _e1086 = d_19;
        local_28 = step(_e1085, _e1086);
    }
    let _e1088 = local_28;
    let _e1089 = v_9;
    v_9 = (_e1089 + _e1088);
    let _e1091 = v_9;
    return (_e1091 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_10: f32;
    var param_140: i32;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_29: f32;
    var local_30: f32;
    var param_145: i32;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;

    let _e327 = (*p_8);
    let _e329 = unnamed.camera;
    let _e333 = unnamed_1.cascadeView;
    depth = dot((_e327 - _e329.xyz), _e333.xyz);
    let _e338 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e338);
    let _e342 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e342;
    i_6 = 0i;
    loop {
        let _e343 = i_6;
        if (_e343 < 4i) {
            let _e345 = i_6;
            let _e346 = count_4;
            if (_e345 >= _e346) {
                break;
            }
            let _e348 = i_6;
            let _e351 = unnamed_1.cascadeSplits[_e348];
            split = _e351;
            let _e352 = depth;
            let _e353 = split;
            if (_e352 <= _e353) {
                let _e355 = i_6;
                param_140 = _e355;
                let _e356 = (*p_8);
                param_141 = _e356;
                let _e357 = (*n_14);
                param_142 = _e357;
                let _e358 = (*dpdx_2);
                param_143 = _e358;
                let _e359 = (*dpdy_2);
                param_144 = _e359;
                let _e360 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_140), (&param_141), (&param_142), (&param_143), (&param_144));
                v_10 = _e360;
                let _e361 = split;
                let _e362 = previous_1;
                let _e366 = unnamed_1.cascadeSettings[0u];
                band = ((_e361 - _e362) * _e366);
                let _e368 = band;
                if (_e368 > 0f) {
                    let _e370 = split;
                    let _e371 = band;
                    let _e373 = split;
                    let _e374 = depth;
                    local_29 = smoothstep((_e370 - _e371), _e373, _e374);
                } else {
                    local_29 = 0f;
                }
                let _e376 = local_29;
                f_5 = _e376;
                let _e377 = f_5;
                if (_e377 > 0f) {
                    let _e379 = v_10;
                    let _e380 = i_6;
                    let _e382 = count_4;
                    if ((_e380 + 1i) < _e382) {
                        let _e384 = i_6;
                        param_145 = (_e384 + 1i);
                        let _e386 = (*p_8);
                        param_146 = _e386;
                        let _e387 = (*n_14);
                        param_147 = _e387;
                        let _e388 = (*dpdx_2);
                        param_148 = _e388;
                        let _e389 = (*dpdy_2);
                        param_149 = _e389;
                        let _e390 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                        local_30 = _e390;
                    } else {
                        local_30 = 1f;
                    }
                    let _e391 = local_30;
                    let _e392 = f_5;
                    v_10 = mix(_e379, _e391, _e392);
                }
                let _e394 = v_10;
                return _e394;
            }
            let _e395 = split;
            previous_1 = _e395;
            continue;
        } else {
            break;
        }
        continuing {
            let _e396 = i_6;
            i_6 = (_e396 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_8: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_20: f32;
    var local_31: f32;
    var param_150: f32;

    let _e309 = (*uv_8);
    let _e310 = textureSample(shadowMapTexture, shadowMapSampler, _e309);
    d_20 = _e310.x;
    let _e312 = entersSurface_u0028_();
    if _e312 {
        let _e313 = (*z_2);
        let _e314 = d_20;
        let _e316 = (*range_1);
        param_150 = ((_e313 - _e314) * _e316);
        let _e318 = pastOccluder_u0028_f1_u003b((&param_150));
        local_31 = _e318;
    } else {
        let _e319 = (*z_2);
        let _e320 = d_20;
        local_31 = step(_e319, _e320);
    }
    let _e322 = local_31;
    return _e322;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_3: vec2<f32>;
    var fade_1: f32;
    var d_21: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_11: f32;
    var param_151: f32;
    var param_152: vec2<f32>;
    var param_153: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var param_154: f32;
    var param_155: vec2<f32>;
    var param_156: f32;
    var param_157: f32;
    var param_158: vec2<f32>;
    var param_159: f32;
    var param_160: f32;
    var param_161: vec2<f32>;
    var param_162: f32;
    var param_163: f32;
    var param_164: vec2<f32>;
    var param_165: f32;
    var phi_621_: bool;
    var phi_628_: bool;

    let _e327 = (*p_9);
    let _e329 = (*p_9);
    edge_3 = min(_e327.xy, (vec2(1f) - _e329.xy));
    let _e335 = edge_3[0u];
    let _e337 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e335, _e337));
    let _e340 = fade_1;
    let _e341 = (_e340 == 0f);
    phi_621_ = _e341;
    if !(_e341) {
        let _e344 = (*p_9)[2u];
        phi_621_ = (_e344 < 0f);
    }
    let _e347 = phi_621_;
    phi_628_ = _e347;
    if !(_e347) {
        let _e350 = (*p_9)[2u];
        phi_628_ = (_e350 > 1f);
    }
    let _e353 = phi_628_;
    if _e353 {
        return 1f;
    }
    let _e354 = textureDimensions(shadowMapTexture, 0i);
    d_21 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e354)));
    let _e360 = (*p_9)[2u];
    z_3 = (_e360 - 0.00024f);
    range_2 = 0f;
    let _e365 = unnamed.drawLightProjection[0][2u];
    let _e369 = unnamed.drawLightProjection[1][2u];
    let _e373 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e365, _e369, _e373)), 0.000001f));
    let _e378 = z_3;
    param_151 = _e378;
    let _e379 = (*p_9);
    param_152 = _e379.xy;
    let _e381 = range_2;
    param_153 = _e381;
    let _e382 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_151), (&param_152), (&param_153));
    v_11 = _e382;
    let _e383 = d_21;
    a_3 = (_e383 * vec2<f32>(0.53f, 1.23f));
    let _e385 = d_21;
    b_1 = (_e385 * vec2<f32>(1.23f, -0.53f));
    let _e387 = (*p_9);
    let _e389 = a_3;
    let _e391 = z_3;
    param_154 = _e391;
    param_155 = (_e387.xy + _e389);
    let _e392 = range_2;
    param_156 = _e392;
    let _e393 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_154), (&param_155), (&param_156));
    let _e394 = (*p_9);
    let _e396 = a_3;
    let _e398 = z_3;
    param_157 = _e398;
    param_158 = (_e394.xy - _e396);
    let _e399 = range_2;
    param_159 = _e399;
    let _e400 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_157), (&param_158), (&param_159));
    let _e402 = v_11;
    v_11 = (_e402 + (_e393 + _e400));
    let _e404 = (*p_9);
    let _e406 = b_1;
    let _e408 = z_3;
    param_160 = _e408;
    param_161 = (_e404.xy + _e406);
    let _e409 = range_2;
    param_162 = _e409;
    let _e410 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_160), (&param_161), (&param_162));
    let _e411 = (*p_9);
    let _e413 = b_1;
    let _e415 = z_3;
    param_163 = _e415;
    param_164 = (_e411.xy - _e413);
    let _e416 = range_2;
    param_165 = _e416;
    let _e417 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_163), (&param_164), (&param_165));
    let _e419 = v_11;
    v_11 = (_e419 + (_e410 + _e417));
    let _e421 = v_11;
    let _e423 = fade_1;
    return mix(1f, (_e421 * 0.2f), _e423);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e305 = (*p_10);
    a_4 = fract((_e305.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e309 = a_4;
    let _e310 = a_4;
    let _e315 = a_4;
    a_4 = (_e315 + vec3(dot(_e309, (_e310.yzx + vec3(33.33f)))));
    let _e319 = a_4[0u];
    let _e321 = a_4[1u];
    let _e324 = a_4[2u];
    return fract(((_e319 + _e321) * _e324));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_6: vec2<f32>;
    var param_166: vec2<f32>;
    var param_167: vec2<f32>;
    var param_168: vec2<f32>;
    var param_169: vec2<f32>;

    let _e310 = (*p_11);
    q_15 = floor(_e310);
    let _e312 = (*p_11);
    f_6 = fract(_e312);
    let _e314 = f_6;
    let _e315 = f_6;
    let _e317 = f_6;
    f_6 = ((_e314 * _e315) * (vec2(3f) - (_e317 * 2f)));
    let _e322 = q_15;
    param_166 = _e322;
    let _e323 = hash21_u0028_vf2_u003b((&param_166));
    let _e324 = q_15;
    param_167 = (_e324 + vec2<f32>(1f, 0f));
    let _e326 = hash21_u0028_vf2_u003b((&param_167));
    let _e328 = f_6[0u];
    let _e330 = q_15;
    param_168 = (_e330 + vec2<f32>(0f, 1f));
    let _e332 = hash21_u0028_vf2_u003b((&param_168));
    let _e333 = q_15;
    param_169 = (_e333 + vec2<f32>(1f, 1f));
    let _e335 = hash21_u0028_vf2_u003b((&param_169));
    let _e337 = f_6[0u];
    let _e340 = f_6[1u];
    return mix(mix(_e323, _e326, _e328), mix(_e332, _e335, _e337), _e340);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_15: f32;
    var param_170: vec2<f32>;
    var param_171: vec2<f32>;
    var param_172: vec2<f32>;

    let _e312 = (*xz);
    let _e313 = (*motion);
    let _e315 = (*time);
    let _e319 = (*motion)[2u];
    p_12 = ((_e312 - (_e313.xy * _e315)) / vec2(_e319));
    let _e322 = p_12;
    param_170 = _e322;
    let _e323 = noise2_u0028_vf2_u003b((&param_170));
    let _e325 = p_12;
    param_171 = ((_e325 * 2.03f) + vec2(7.1f));
    let _e329 = noise2_u0028_vf2_u003b((&param_171));
    let _e332 = p_12;
    param_172 = ((_e332 * 4.11f) + vec2(2.3f));
    let _e336 = noise2_u0028_vf2_u003b((&param_172));
    n_15 = (((0.5f * _e323) + (0.3f * _e329)) + (0.2f * _e336));
    let _e340 = (*layer_4)[2u];
    let _e344 = (*layer_4)[2u];
    let _e347 = n_15;
    return smoothstep(((1f - _e340) - 0.12f), ((1f - _e344) + 0.12f), _e347);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_4: f32;
    var depth_1: f32;
    var param_173: vec2<f32>;
    var param_174: f32;
    var param_175: vec4<f32>;
    var param_176: vec4<f32>;
    var phi_2251_: bool;
    var phi_2258_: bool;
    var phi_2265_: bool;

    phi_2251_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e316 = (*layer_5)[1u];
        phi_2251_ = (_e316 <= 0f);
    }
    let _e319 = phi_2251_;
    phi_2258_ = _e319;
    if !(_e319) {
        let _e322 = (*motion_1)[3u];
        phi_2258_ = (_e322 <= 0f);
    }
    let _e325 = phi_2258_;
    phi_2265_ = _e325;
    if !(_e325) {
        let _e328 = (*l_5)[1u];
        phi_2265_ = (_e328 <= 0.01f);
    }
    let _e331 = phi_2265_;
    if _e331 {
        return 1f;
    }
    let _e333 = (*layer_5)[0u];
    let _e335 = (*layer_5)[1u];
    let _e339 = (*p_13)[1u];
    let _e342 = (*l_5)[1u];
    t_4 = (((_e333 + (0.5f * _e335)) - _e339) / _e342);
    let _e344 = t_4;
    if (_e344 <= 0f) {
        return 1f;
    }
    let _e346 = (*p_13);
    let _e348 = (*l_5);
    let _e350 = t_4;
    param_173 = (_e346.xz + (_e348.xz * _e350));
    let _e353 = (*time_1);
    param_174 = _e353;
    let _e354 = (*layer_5);
    param_175 = _e354;
    let _e355 = (*motion_1);
    param_176 = _e355;
    let _e356 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_173), (&param_174), (&param_175), (&param_176));
    let _e358 = (*layer_5)[3u];
    let _e361 = (*layer_5)[1u];
    let _e365 = (*l_5)[1u];
    depth_1 = ((((_e356 * _e358) * _e361) * 0.6f) / _e365);
    let _e367 = depth_1;
    let _e371 = (*motion_1)[3u];
    return mix(1f, exp(-(_e367)), _e371);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_16: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var clouds: f32;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var param_182: vec4<f32>;
    var param_183: vec4<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var b_2: vec3<f32>;
    var local_32: vec3<f32>;
    var lightEnters_2: bool;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var mapped: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var local_33: f32;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec2<f32>;
    var phi_2370_: bool;

    let _e344 = unnamed.sun;
    param_177 = _e344.xyz;
    param_178 = vec3<f32>(0f, 0f, 0f);
    let _e346 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    l_6 = _e346;
    let _e347 = world_1;
    param_179 = _e347;
    let _e348 = l_6;
    param_180 = _e348;
    let _e351 = unnamed.camera[3u];
    param_181 = _e351;
    let _e353 = unnamed_1.cloudLayer;
    param_182 = _e353;
    let _e355 = unnamed_1.cloudMotion;
    param_183 = _e355;
    let _e356 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
    clouds = _e356;
    phi_2370_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e360 = unnamed_1.cascadeView[3u];
        phi_2370_ = (_e360 < 0.5f);
    }
    let _e363 = phi_2370_;
    if _e363 {
        let _e364 = entersSurface_u0028_();
        if _e364 {
            let _e366 = unnamed.drawLightProjection;
            let _e367 = world_1;
            let _e368 = shadowOffset;
            let _e369 = (_e367 + _e368);
            param_184 = (((_e366 * vec4<f32>(_e369.x, _e369.y, _e369.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e378 = visibility_u0028_vf3_u003b((&param_184));
            let _e379 = clouds;
            return (_e378 * _e379);
        }
        let _e381 = (*through);
        if (_e381 > 0f) {
            let _e383 = shadowCoord_1;
            let _e385 = unnamed.drawLightProjection;
            let _e386 = l_6;
            let _e387 = (*through);
            let _e388 = (_e386 * _e387);
            param_185 = (_e383 + ((_e385 * vec4<f32>(_e388.x, _e388.y, _e388.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e397 = visibility_u0028_vf3_u003b((&param_185));
            let _e398 = clouds;
            return (_e397 * _e398);
        }
        let _e400 = shadowCoord_1;
        param_186 = _e400;
        let _e401 = visibility_u0028_vf3_u003b((&param_186));
        let _e402 = clouds;
        return (_e401 * _e402);
    }
    let _e404 = (*n_16);
    let _e405 = l_6;
    if (dot(_e404, _e405) < 0f) {
        let _e408 = (*n_16);
        local_32 = -(_e408);
    } else {
        let _e410 = (*n_16);
        local_32 = _e410;
    }
    let _e411 = local_32;
    b_2 = _e411;
    let _e412 = entersSurface_u0028_();
    lightEnters_2 = _e412;
    let _e413 = lightEnters_2;
    if _e413 {
        let _e414 = world_1;
        let _e415 = shadowOffset;
        param_187 = (_e414 + _e415);
        let _e417 = l_6;
        param_188 = _e417;
        let _e418 = (*dpdx_3);
        param_189 = _e418;
        let _e419 = (*dpdy_3);
        param_190 = _e419;
        let _e420 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_187), (&param_188), (&param_189), (&param_190));
        let _e421 = clouds;
        return (_e420 * _e421);
    }
    let _e423 = (*through);
    if (_e423 > 0f) {
        let _e425 = world_1;
        let _e426 = l_6;
        let _e427 = (*through);
        param_191 = (_e425 + (_e426 * _e427));
        let _e430 = b_2;
        param_192 = _e430;
        let _e431 = (*dpdx_3);
        param_193 = _e431;
        let _e432 = (*dpdy_3);
        param_194 = _e432;
        let _e433 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194));
        let _e434 = clouds;
        return (_e433 * _e434);
    }
    let _e436 = world_1;
    param_195 = _e436;
    let _e437 = b_2;
    param_196 = _e437;
    let _e438 = (*dpdx_3);
    param_197 = _e438;
    let _e439 = (*dpdy_3);
    param_198 = _e439;
    let _e440 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_195), (&param_196), (&param_197), (&param_198));
    mapped = _e440;
    let _e441 = mapped;
    if (_e441 > 0f) {
        let _e443 = mapped;
        let _e444 = world_1;
        param_199 = _e444;
        let _e445 = b_2;
        param_200 = _e445;
        let _e446 = l_6;
        param_201 = _e446;
        let _e447 = (*dpdx_3);
        param_202 = _e447;
        let _e448 = (*dpdy_3);
        param_203 = _e448;
        let _e449 = (*depthSlope_1);
        param_204 = _e449;
        let _e450 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204));
        let _e452 = clouds;
        local_33 = ((_e443 * _e450) * _e452);
    } else {
        local_33 = 0f;
    }
    let _e454 = local_33;
    return _e454;
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_205: vec2<f32>;
    var center_2: vec2<f32>;
    var param_206: vec2<f32>;
    var age: f32;
    var d_22: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_34: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e319 = layer_6;
        if (_e319 < 2i) {
            let _e321 = (*xz_1);
            let _e323 = layer_6;
            let _e326 = layer_6;
            p_14 = ((_e321 * 3.1f) + vec2<f32>((f32(_e323) * 17.3f), (f32(_e326) * 7.9f)));
            let _e331 = p_14;
            cell_3 = floor(_e331);
            let _e333 = cell_3;
            let _e334 = layer_6;
            param_205 = (_e333 + vec2((f32(_e334) * 31f)));
            let _e339 = hash21_u0028_vf2_u003b((&param_205));
            seed = _e339;
            let _e340 = cell_3;
            let _e343 = seed;
            let _e344 = cell_3;
            param_206 = (_e344 + vec2(5.7f));
            let _e347 = hash21_u0028_vf2_u003b((&param_206));
            center_2 = ((_e340 + vec2(0.25f)) + (vec2<f32>(_e343, _e347) * 0.5f));
            let _e351 = (*time_2);
            let _e353 = seed;
            age = fract(((_e351 * 1.1f) + (_e353 * 7.3f)));
            let _e357 = p_14;
            let _e358 = center_2;
            d_22 = (_e357 - _e358);
            let _e360 = d_22;
            r_3 = length(_e360);
            let _e362 = r_3;
            let _e363 = age;
            ring = (_e362 - (_e363 * 0.45f));
            let _e366 = ring;
            let _e369 = ring;
            let _e371 = ring;
            let _e376 = age;
            wave = ((sin((_e366 * 42f)) * exp(((-(_e369) * _e371) * 160f))) * (1f - _e376));
            let _e379 = r_3;
            if (_e379 > 0.0001f) {
                let _e381 = d_22;
                let _e382 = r_3;
                let _e385 = wave;
                local_34 = ((_e381 / vec2(_e382)) * _e385);
            } else {
                local_34 = vec2<f32>(0f, 0f);
            }
            let _e387 = local_34;
            let _e388 = slope_2;
            slope_2 = (_e388 + _e387);
            continue;
        } else {
            break;
        }
        continuing {
            let _e390 = layer_6;
            layer_6 = (_e390 + 1i);
        }
    }
    let _e392 = slope_2;
    return (_e392 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_6: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_207: vec3<f32>;
    var cover_2: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: i32;
    var wet: f32;
    var snow: f32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_214: vec2<f32>;
    var param_215: vec2<f32>;
    var param_216: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_35: vec2<f32>;
    var param_217: vec2<f32>;
    var param_218: f32;
    var level: f32;
    var lying: f32;
    var param_219: vec2<f32>;

    let _e337 = world_1;
    param_207 = _e337;
    let _e338 = shelterCover_u0028_vf3_u003b((&param_207));
    boxes = _e338;
    let _e339 = boxes;
    let _e340 = world_1;
    param_208 = _e340;
    let _e341 = (*geometric);
    param_209 = _e341;
    param_210 = 0i;
    let _e342 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_208), (&param_209), (&param_210));
    cover_2 = max(_e339, _e342);
    let _e347 = unnamed_1.weatherData[0i][0u];
    let _e351 = unnamed_1.weatherData[1i][0u];
    let _e352 = cover_2;
    wet = mix(_e347, _e351, _e352);
    snow = 0f;
    let _e357 = unnamed_1.weatherData[0i][2u];
    let _e361 = unnamed_1.weatherData[1i][1u];
    if ((_e357 + _e361) > 0f) {
        let _e367 = unnamed_1.weatherData[0i][2u];
        let _e371 = unnamed_1.weatherData[1i][1u];
        let _e372 = boxes;
        let _e373 = world_1;
        param_211 = _e373;
        let _e374 = (*geometric);
        param_212 = _e374;
        param_213 = 1i;
        let _e375 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_211), (&param_212), (&param_213));
        snow = mix(_e367, _e371, max(_e372, _e375));
    }
    let _e381 = unnamed_1.weatherData[0i][1u];
    let _e382 = cover_2;
    puddles = (_e381 * (1f - _e382));
    let _e388 = unnamed_1.weatherData[20i][3u];
    let _e389 = cover_2;
    rings = (_e388 * (1f - _e389));
    let _e393 = (*geometric)[1u];
    up = clamp(_e393, 0f, 1f);
    let _e395 = world_1;
    let _e400 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e395.xz / vec2(max(_e400, 0.001f)));
    let _e404 = xz_2;
    param_214 = _e404;
    let _e405 = noise2_u0028_vf2_u003b((&param_214));
    let _e407 = xz_2;
    param_215 = ((_e407 * 2.7f) + vec2(3.1f));
    let _e411 = noise2_u0028_vf2_u003b((&param_215));
    let _e414 = xz_2;
    param_216 = ((_e414 * 7.3f) + vec2(1.7f));
    let _e418 = noise2_u0028_vf2_u003b((&param_216));
    pattern = (((0.62f * _e405) + (0.26f * _e411)) + (0.12f * _e418));
    let _e421 = wet;
    if (_e421 > 0f) {
        let _e423 = wet;
        let _e424 = up;
        let _e428 = pattern;
        w_1 = ((_e423 * (0.45f + (0.55f * _e424))) * (0.85f + (0.3f * _e428)));
        let _e432 = w_1;
        w_1 = clamp(_e432, 0f, 1f);
        let _e434 = w_1;
        let _e436 = (*metallic_3);
        let _e440 = (*base_6);
        (*base_6) = (_e440 * (1f - ((0.5f * _e434) * (1f - _e436))));
        let _e442 = (*roughness_8);
        let _e443 = (*roughness_8);
        let _e445 = w_1;
        (*roughness_8) = mix(_e442, min(_e443, 0.12f), _e445);
    }
    let _e447 = puddles;
    let _e449 = up;
    if ((_e447 > 0f) && (_e449 > 0.9f)) {
        let _e452 = puddles;
        let _e455 = puddles;
        let _e458 = pattern;
        let _e461 = up;
        water = (smoothstep(((1f - _e452) - 0.04f), ((1f - _e455) + 0.04f), (1f - _e458)) * smoothstep(0.9f, 0.97f, _e461));
        let _e464 = water;
        let _e466 = (*metallic_3);
        let _e470 = (*base_6);
        (*base_6) = (_e470 * (1f - ((0.35f * _e464) * (1f - _e466))));
        let _e472 = (*metallic_3);
        let _e473 = water;
        (*metallic_3) = mix(_e472, 0f, _e473);
        let _e475 = (*roughness_8);
        let _e476 = water;
        (*roughness_8) = mix(_e475, 0.02f, _e476);
        let _e478 = (*ao_2);
        let _e479 = water;
        (*ao_2) = mix(_e478, 1f, _e479);
        let _e481 = rings;
        if (_e481 > 0f) {
            let _e483 = rings;
            let _e484 = world_1;
            param_217 = _e484.xz;
            let _e488 = unnamed.camera[3u];
            param_218 = _e488;
            let _e489 = ripples_u0028_vf2_u003b_f1_u003b((&param_217), (&param_218));
            local_35 = (_e489 * _e483);
        } else {
            local_35 = vec2<f32>(0f, 0f);
        }
        let _e491 = local_35;
        slope_3 = _e491;
        let _e492 = (*n_17);
        let _e494 = slope_3[0u];
        let _e497 = slope_3[1u];
        let _e501 = water;
        (*n_17) = normalize(mix(_e492, normalize(vec3<f32>(-(_e494), 1f, -(_e497))), vec3(_e501)));
    }
    let _e505 = snow;
    if (_e505 > 0f) {
        let _e507 = up;
        level = smoothstep(0.35f, 0.8f, _e507);
        let _e509 = level;
        let _e510 = snow;
        let _e513 = snow;
        let _e516 = pattern;
        let _e519 = world_1;
        param_219 = (_e519.xz * 9.1f);
        let _e522 = noise2_u0028_vf2_u003b((&param_219));
        lying = (_e509 * smoothstep(((1f - _e510) - 0.1f), ((1f - _e513) + 0.1f), ((1f - (0.5f * _e516)) - (0.5f * _e522))));
        let _e527 = lying;
        snowCover = _e527;
        let _e528 = (*base_6);
        let _e529 = lying;
        (*base_6) = mix(_e528, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e529));
        let _e532 = (*metallic_3);
        let _e533 = lying;
        (*metallic_3) = mix(_e532, 0f, _e533);
        let _e535 = (*roughness_8);
        let _e536 = lying;
        (*roughness_8) = mix(_e535, 0.7f, _e536);
        let _e538 = (*ao_2);
        let _e539 = lying;
        (*ao_2) = mix(_e538, 1f, _e539);
        let _e541 = (*n_17);
        let _e542 = (*geometric);
        let _e543 = lying;
        (*n_17) = normalize(mix(_e541, _e542, vec3(_e543)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;

    let _e310 = coord_1;
    let _e312 = dpdx(_e310.xy);
    uvX = _e312;
    let _e313 = coord_1;
    let _e315 = dpdy(_e313.xy);
    uvY = _e315;
    let _e317 = uvX[0u];
    let _e319 = uvY[1u];
    let _e322 = uvX[1u];
    let _e324 = uvY[0u];
    det_1 = ((_e317 * _e319) - (_e322 * _e324));
    let _e327 = (*dpdy_4);
    let _e329 = uvX[0u];
    let _e331 = (*dpdx_4);
    let _e333 = uvY[0u];
    let _e336 = det_1;
    param_220 = (((_e327 * _e329) - (_e331 * _e333)) * select(1f, -1f, (_e336 < 0f)));
    param_221 = vec3<f32>(0f, 1f, 0f);
    let _e340 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_220), (&param_221));
    return _e340;
}

fn backFace_u0028_() -> bool {
    let _e303 = gl_FrontFacing_1;
    let _e305 = mapRegion_1[3u];
    return (_e303 == ((i32(_e305) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_36: vec2<f32>;

    let _e306 = mapRegion_1[1u];
    let _e308 = (*bit);
    if ((i32(_e306) & _e308) != 0i) {
        let _e311 = coord_1;
        local_36 = _e311.zw;
    } else {
        let _e313 = coord_1;
        local_36 = _e313.xy;
    }
    let _e315 = local_36;
    return _e315;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e305 = mapRegion_1[0u];
    let _e307 = (*bit_1);
    return ((i32(_e305) & _e307) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_7: vec4<f32>;
    var param_222: i32;
    var param_223: i32;
    var flags: i32;
    var mode: i32;
    var phi_439_: bool;
    var phi_453_: bool;

    let _e309 = unnamed.baseFactor;
    let _e310 = albedo_1;
    base_7 = (_e309 * _e310);
    param_222 = 1i;
    let _e312 = hasMap_u0028_i1_u003b((&param_222));
    if _e312 {
        param_223 = 1i;
        let _e313 = mapUV_u0028_i1_u003b((&param_223));
        let _e314 = textureSample(baseMapTexture, baseMapSampler, _e313);
        let _e315 = base_7;
        base_7 = (_e315 * _e314);
    }
    let _e318 = mapRegion_1[3u];
    flags = i32(_e318);
    let _e320 = flags;
    mode = (_e320 & 3i);
    let _e322 = flags;
    let _e324 = ((_e322 & 4i) == 0i);
    phi_439_ = _e324;
    if _e324 {
        let _e325 = backFace_u0028_();
        phi_439_ = _e325;
    }
    let _e327 = phi_439_;
    if _e327 {
        discard;
    }
    let _e328 = mode;
    let _e329 = (_e328 == 1i);
    phi_453_ = _e329;
    if _e329 {
        let _e331 = base_7[3u];
        let _e333 = mapRegion_1[2u];
        phi_453_ = (_e331 < _e333);
    }
    let _e336 = phi_453_;
    if _e336 {
        discard;
    }
    let _e337 = mode;
    if (_e337 != 2i) {
        base_7[3u] = 1f;
    }
    let _e340 = base_7;
    return _e340;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_18: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_224: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_37: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;

    let _e320 = world_1;
    let _e321 = dpdx(_e320);
    dx = _e321;
    let _e322 = world_1;
    let _e323 = dpdy(_e322);
    dy = _e323;
    param_224 = 2i;
    let _e324 = mapUV_u0028_i1_u003b((&param_224));
    normalUV = _e324;
    let _e325 = normalUV;
    let _e326 = dpdx(_e325);
    uvX_1 = _e326;
    let _e327 = normalUV;
    let _e328 = dpdy(_e327);
    uvY_1 = _e328;
    let _e330 = uvX_1[0u];
    let _e332 = uvY_1[1u];
    let _e335 = uvX_1[1u];
    let _e337 = uvY_1[0u];
    det_2 = ((_e330 * _e332) - (_e335 * _e337));
    let _e340 = det_2;
    let _e341 = det_2;
    let _e343 = uvX_1;
    let _e344 = uvX_1;
    let _e347 = uvY_1;
    let _e348 = uvY_1;
    if ((_e340 * _e341) <= ((0.0000000001f * dot(_e343, _e344)) * dot(_e347, _e348))) {
        let _e352 = (*n_18);
        return _e352;
    }
    let _e353 = dx;
    let _e355 = uvY_1[1u];
    let _e357 = dy;
    let _e359 = uvX_1[1u];
    let _e362 = det_2;
    du = (((_e353 * _e355) - (_e357 * _e359)) * sign(_e362));
    let _e365 = dy;
    let _e367 = uvX_1[0u];
    let _e369 = dx;
    let _e371 = uvY_1[0u];
    let _e374 = det_2;
    dv = (((_e365 * _e367) - (_e369 * _e371)) * sign(_e374));
    let _e377 = du;
    let _e378 = (*n_18);
    let _e379 = (*n_18);
    let _e380 = du;
    tangent = (_e377 - (_e378 * dot(_e379, _e380)));
    let _e384 = tangent;
    let _e385 = tangent;
    let _e387 = du;
    let _e388 = du;
    if (dot(_e384, _e385) <= (0.0000000001f * dot(_e387, _e388))) {
        let _e392 = (*n_18);
        return _e392;
    }
    let _e393 = tangent;
    tangent = normalize(_e393);
    let _e395 = (*n_18);
    let _e396 = tangent;
    bitangent = cross(_e395, _e396);
    let _e398 = bitangent;
    let _e399 = dv;
    handedness = dot(_e398, _e399);
    let _e401 = handedness;
    let _e402 = handedness;
    let _e404 = dv;
    let _e405 = dv;
    if ((_e401 * _e402) <= (0.0000000001f * dot(_e404, _e405))) {
        let _e409 = (*n_18);
        return _e409;
    }
    let _e410 = (*sampleRGB);
    local_37 = ((_e410 * 2f) - vec3(1f));
    let _e416 = unnamed.emissionNormal[3u];
    let _e417 = local_37;
    let _e419 = (_e417.xy * _e416);
    local_37[0u] = _e419.x;
    local_37[1u] = _e419.y;
    let _e424 = tangent;
    let _e426 = local_37[0u];
    let _e428 = bitangent;
    let _e429 = handedness;
    let _e433 = local_37[1u];
    let _e436 = (*n_18);
    let _e438 = local_37[2u];
    param_225 = (((_e424 * _e426) + ((_e428 * sign(_e429)) * _e433)) + (_e436 * _e438));
    let _e441 = (*n_18);
    param_226 = _e441;
    let _e442 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
    return _e442;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_19: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_229: i32;
    var encoded: vec3<f32>;
    var param_230: i32;
    var xy: vec2<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: i32;
    var param_234: i32;
    var param_235: i32;
    var param_236: i32;
    var param_237: i32;
    var param_238: i32;
    var base_8: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_38: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_4: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: f32;
    var param_247: f32;
    var param_248: f32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var transmittedFraction: f32;
    var local_39: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var l_7: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var local_40: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var local_41: f32;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec2<f32>;
    var param_267: f32;
    var param_268: vec3<f32>;
    var param_269: f32;
    var param_270: f32;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: f32;
    var param_275: vec3<f32>;
    var param_276: f32;
    var param_277: f32;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: f32;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: f32;
    var param_287: f32;
    var param_288: f32;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_42: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_292: i32;
    var entry_1: vec2<f32>;
    var local_43: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_293: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_294: i32;
    var intensity_1: vec4<f32>;
    var param_295: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_296: i32;
    var settings_1: vec4<f32>;
    var param_297: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_298: f32;
    var param_299: bool;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: f32;
    var param_303: f32;
    var reflected: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: f32;
    var param_306: f32;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: f32;
    var param_311: vec3<f32>;
    var param_312: f32;
    var param_313: f32;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: f32;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var param_323: f32;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_44: f32;
    var reflection_2: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: f32;
    var param_330: f32;
    var param_331: f32;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: f32;
    var param_337: f32;
    var param_338: f32;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: f32;
    var param_344: f32;
    var param_345: vec3<f32>;
    var view_1: i32;
    var param_346: i32;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var param_349: f32;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var radiance: vec3<f32>;
    var param_354: vec3<f32>;
    var fresnelLoss: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: f32;
    var param_358: vec3<f32>;
    var phi_7110_: bool;
    var phi_7187_: bool;
    var phi_7297_: bool;
    var phi_7305_: bool;
    var phi_7317_: bool;
    var phi_7332_: bool;

    let _e511 = unnamed.emissionNormal;
    emission = _e511.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e513 = surfaceNormal_1;
    param_227 = _e513;
    param_228 = vec3<f32>(0f, 1f, 0f);
    let _e514 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_227), (&param_228));
    n_19 = _e514;
    let _e515 = world_1;
    let _e516 = dpdx(_e515);
    dpdx_5 = _e516;
    let _e517 = world_1;
    let _e518 = dpdy(_e517);
    dpdy_5 = _e518;
    let _e520 = gl_FragCoord_1[2u];
    let _e521 = dpdx(_e520);
    let _e523 = gl_FragCoord_1[2u];
    let _e524 = dpdy(_e523);
    depthSlope_2 = vec2<f32>(_e521, _e524);
    param_229 = 2i;
    let _e526 = hasMap_u0028_i1_u003b((&param_229));
    if _e526 {
        param_230 = 2i;
        let _e527 = mapUV_u0028_i1_u003b((&param_230));
        let _e528 = textureSample(normalMapTexture, normalMapSampler, _e527);
        encoded = _e528.xyz;
        let _e531 = mapRegion_1[3u];
        if ((i32(_e531) & 16i) != 0i) {
            let _e535 = encoded;
            xy = ((_e535.xy * 2f) - vec2(1f));
            let _e540 = xy;
            let _e541 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e540, _e541))))));
        }
        let _e549 = n_19;
        param_231 = _e549;
        let _e550 = encoded;
        param_232 = _e550;
        let _e551 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_231), (&param_232));
        n_19 = _e551;
    }
    param_233 = 4i;
    let _e552 = hasMap_u0028_i1_u003b((&param_233));
    if _e552 {
        param_234 = 4i;
        let _e553 = mapUV_u0028_i1_u003b((&param_234));
        let _e554 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e553);
        let _e555 = _e554.yz;
        orm[1u] = _e555.x;
        orm[2u] = _e555.y;
    }
    param_235 = 8i;
    let _e560 = hasMap_u0028_i1_u003b((&param_235));
    if _e560 {
        param_236 = 8i;
        let _e561 = mapUV_u0028_i1_u003b((&param_236));
        let _e562 = textureSample(occlusionMapTexture, occlusionMapSampler, _e561);
        orm[0u] = _e562.x;
    }
    param_237 = 16i;
    let _e565 = hasMap_u0028_i1_u003b((&param_237));
    if _e565 {
        param_238 = 16i;
        let _e566 = mapUV_u0028_i1_u003b((&param_238));
        let _e567 = textureSample(emissiveMapTexture, emissiveMapSampler, _e566);
        let _e569 = emission;
        emission = (_e569 * _e567.xyz);
    }
    let _e571 = mappedBase_u0028_();
    base_8 = _e571;
    let _e572 = backFace_u0028_();
    if _e572 {
        let _e573 = n_19;
        n_19 = -(_e573);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e577 = unnamed.drawFiber[3u];
    isStrand = (_e577 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e579 = isStrand;
    if _e579 {
        let _e582 = unnamed.drawFiber[3u];
        if (_e582 > 1.5f) {
            let _e584 = surfaceNormal_1;
            param_239 = _e584;
            param_240 = vec3<f32>(0f, 1f, 0f);
            let _e585 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_239), (&param_240));
            local_38 = _e585;
        } else {
            let _e586 = dpdx_5;
            param_241 = _e586;
            let _e587 = dpdy_5;
            param_242 = _e587;
            let _e588 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
            local_38 = _e588;
        }
        let _e589 = local_38;
        strand = _e589;
    }
    let _e591 = unnamed.drawScatter;
    scatter_2 = _e591.xyz;
    let _e594 = metalRoughOcclusion[0u];
    let _e596 = orm[2u];
    metallic_4 = clamp((_e594 * _e596), 0f, 1f);
    let _e600 = metalRoughOcclusion[1u];
    let _e602 = orm[1u];
    roughness_9 = clamp((_e600 * _e602), 0.045f, 1f);
    let _e606 = orm[0u];
    let _e608 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e606, _e608);
    let _e611 = unnamed.drawThin;
    thin = _e611.xyz;
    let _e616 = unnamed_1.weatherData[1i][3u];
    let _e617 = (_e616 > 0f);
    phi_7110_ = _e617;
    if !(_e617) {
        let _e621 = unnamed_1.weatherData[0i];
        let _e624 = unnamed_1.weatherData[0i];
        let _e629 = unnamed_1.weatherData[1i][0u];
        let _e634 = unnamed_1.weatherData[1i][1u];
        phi_7110_ = (((dot(_e621, _e624) + _e629) + _e634) > 0f);
    }
    let _e638 = phi_7110_;
    weather = _e638;
    if NO_WEATHER {
        weather = false;
    }
    let _e639 = weather;
    if _e639 {
        let _e640 = base_8;
        b_3 = _e640.xyz;
        let _e642 = surfaceNormal_1;
        param_243 = _e642;
        param_244 = vec3<f32>(0f, 1f, 0f);
        let _e643 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
        let _e644 = b_3;
        param_245 = _e644;
        let _e645 = metallic_4;
        param_246 = _e645;
        let _e646 = roughness_9;
        param_247 = _e646;
        let _e647 = ao_3;
        param_248 = _e647;
        let _e648 = n_19;
        param_249 = _e648;
        param_250 = _e643;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250));
        let _e649 = param_245;
        b_3 = _e649;
        let _e650 = param_246;
        metallic_4 = _e650;
        let _e651 = param_247;
        roughness_9 = _e651;
        let _e652 = param_248;
        ao_3 = _e652;
        let _e653 = param_249;
        n_19 = _e653;
        let _e654 = b_3;
        base_8[0u] = _e654.x;
        base_8[1u] = _e654.y;
        base_8[2u] = _e654.z;
    }
    let _e664 = unnamed_1.localLights[2i][3u];
    if (_e664 > 0.5f) {
        let _e667 = metalRoughOcclusion[3u];
        let _e669 = metallic_4;
        local_39 = (clamp(_e667, 0f, 1f) * (1f - _e669));
    } else {
        local_39 = 0f;
    }
    let _e672 = local_39;
    transmittedFraction = _e672;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e673 = base_8;
    let _e675 = transmittedFraction;
    shadedBase = (_e673.xyz * (1f - _e675));
    let _e678 = metallic_4;
    let _e680 = snowCover;
    let _e683 = scatter_2;
    scatter_2 = (_e683 * ((1f - _e678) * (1f - _e680)));
    let _e687 = unnamed.drawScatter[3u];
    let _e688 = (_e687 > 0f);
    phi_7187_ = _e688;
    if _e688 {
        let _e689 = scatter_2;
        phi_7187_ = any((_e689 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e693 = phi_7187_;
    isSoft = _e693;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e694 = surfaceNormal_1;
    param_251 = _e694;
    let _e695 = n_19;
    param_252 = _e695;
    let _e696 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
    smoothNormal_1 = _e696;
    let _e697 = backFace_u0028_();
    if _e697 {
        let _e698 = smoothNormal_1;
        smoothNormal_1 = -(_e698);
    }
    let _e700 = snowCover;
    if (_e700 > 0.5f) {
        isStrand = false;
    }
    let _e702 = isSoft;
    if _e702 {
        let _e705 = unnamed.drawScatter[3u];
        lightDepth = _e705;
        let _e706 = smoothNormal_1;
        let _e709 = unnamed.drawScatter[3u];
        shadowOffset = (_e706 * _e709);
    }
    let _e711 = isStrand;
    if _e711 {
        isSoft = false;
        let _e714 = unnamed.drawFiber[2u];
        lightDepth = _e714;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e715 = metallic_4;
    let _e717 = snowCover;
    let _e720 = thin;
    thin = (_e720 * ((1f - _e715) * (1f - _e717)));
    let _e722 = thin;
    translucent = any((_e722 > vec3<f32>(0f, 0f, 0f)));
    let _e725 = shadedBase;
    let _e726 = thin;
    let _e731 = shadedBase;
    shadedBase = (_e731 / max(vec3<f32>(1f, 1f, 1f), (_e725 * (vec3(1f) + _e726))));
    let _e733 = shadedBase;
    let _e734 = thin;
    farBase = (_e733 * _e734);
    let _e737 = unnamed.camera;
    let _e739 = world_1;
    param_253 = (_e737.xyz - _e739);
    let _e741 = n_19;
    param_254 = _e741;
    let _e742 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
    v_12 = _e742;
    let _e744 = unnamed.sun;
    param_255 = _e744.xyz;
    param_256 = vec3<f32>(0f, 0f, 0f);
    let _e746 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
    l_7 = _e746;
    let _e747 = isStrand;
    if _e747 {
        let _e750 = unnamed.drawFiber[3u];
        if (_e750 > 1.5f) {
            let _e752 = strand;
            let _e753 = v_12;
            param_257 = (_e752 + (_e753 * 0.5f));
            let _e756 = strand;
            param_258 = _e756;
            let _e757 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_257), (&param_258));
            local_40 = _e757;
        } else {
            let _e758 = v_12;
            let _e759 = strand;
            let _e760 = v_12;
            let _e761 = strand;
            param_259 = (_e758 - (_e759 * dot(_e760, _e761)));
            let _e765 = n_19;
            param_260 = _e765;
            let _e766 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_259), (&param_260));
            local_40 = _e766;
        }
        let _e767 = local_40;
        n_19 = _e767;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7297_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e771 = unnamed_1.cascadeView[3u];
        phi_7297_ = (_e771 < 0.5f);
    }
    let _e774 = phi_7297_;
    phi_7305_ = _e774;
    if !(_e774) {
        let _e776 = n_19;
        let _e777 = l_7;
        phi_7305_ = (dot(_e776, _e777) > 0f);
    }
    let _e781 = phi_7305_;
    let _e782 = translucent;
    let _e784 = isSoft;
    let _e786 = isStrand;
    let _e787 = (((_e781 || _e782) || _e784) || _e786);
    phi_7317_ = _e787;
    if !(_e787) {
        let _e789 = debugView_u0028_();
        phi_7317_ = (_e789 == 9i);
    }
    let _e792 = phi_7317_;
    if _e792 {
        let _e793 = surfaceNormal_1;
        param_261 = _e793;
        let _e794 = n_19;
        param_262 = _e794;
        let _e795 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_261), (&param_262));
        let _e796 = translucent;
        phi_7332_ = _e796;
        if _e796 {
            let _e797 = n_19;
            let _e798 = l_7;
            phi_7332_ = (dot(_e797, _e798) < 0f);
        }
        let _e802 = phi_7332_;
        if _e802 {
            let _e805 = unnamed.drawThin[3u];
            local_41 = _e805;
        } else {
            local_41 = 0f;
        }
        param_263 = _e795;
        let _e806 = dpdx_5;
        param_264 = _e806;
        let _e807 = dpdy_5;
        param_265 = _e807;
        let _e808 = depthSlope_2;
        param_266 = _e808;
        let _e809 = local_41;
        param_267 = _e809;
        let _e810 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_263), (&param_264), (&param_265), (&param_266), (&param_267));
        shadow_3 = _e810;
        let _e811 = shadow_3;
        if (_e811 > 0f) {
            let _e813 = isStrand;
            if _e813 {
                let _e814 = shadedBase;
                param_268 = _e814;
                let _e815 = roughness_9;
                param_269 = _e815;
                param_270 = 1f;
                let _e816 = strand;
                param_271 = _e816;
                let _e817 = v_12;
                param_272 = _e817;
                let _e818 = l_7;
                param_273 = _e818;
                let _e819 = shadow_3;
                param_274 = _e819;
                let _e820 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_268), (&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274));
                direct_1 = _e820;
            } else {
                let _e821 = isSoft;
                if _e821 {
                    let _e822 = shadedBase;
                    param_275 = _e822;
                    let _e823 = roughness_9;
                    param_276 = _e823;
                    param_277 = 1f;
                    let _e824 = scatter_2;
                    param_278 = _e824;
                    let _e825 = n_19;
                    param_279 = _e825;
                    let _e826 = smoothNormal_1;
                    param_280 = _e826;
                    let _e827 = v_12;
                    param_281 = _e827;
                    let _e828 = l_7;
                    param_282 = _e828;
                    let _e829 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_275), (&param_276), (&param_277), (&param_278), (&param_279), (&param_280), (&param_281), (&param_282));
                    let _e830 = shadow_3;
                    param_283 = _e830;
                    let _e831 = scatter_2;
                    param_284 = _e831;
                    let _e832 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_283), (&param_284));
                    let _e833 = shadow_3;
                    direct_1 = (_e829 * (_e832 / vec3(_e833)));
                } else {
                    let _e837 = shadedBase;
                    param_285 = _e837;
                    let _e838 = metallic_4;
                    param_286 = _e838;
                    let _e839 = roughness_9;
                    param_287 = _e839;
                    param_288 = 1f;
                    let _e840 = n_19;
                    param_289 = _e840;
                    let _e841 = v_12;
                    param_290 = _e841;
                    let _e842 = l_7;
                    param_291 = _e842;
                    let _e843 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291));
                    direct_1 = _e843;
                }
            }
            let _e844 = translucent;
            if _e844 {
                let _e845 = farBase;
                let _e846 = n_19;
                let _e847 = l_7;
                let _e853 = direct_1;
                direct_1 = (_e853 + (_e845 * (0.96f * max(-(dot(_e846, _e847)), 0f))));
            }
            let _e857 = unnamed_1.skyLight[0i];
            let _e859 = shadow_3;
            let _e861 = direct_1;
            direct_1 = (_e861 * (_e857.xyz * _e859));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e866 = unnamed_1.localLights[0i][0u];
    clustered = (_e866 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e868 = clustered;
    if _e868 {
        let _e871 = unnamed_1.localLights[1i];
        grid_3 = _e871;
        let _e874 = unnamed_1.localLights[2i];
        slices = _e874;
        let _e875 = screenPosition;
        let _e878 = screenPosition[2u];
        ndc_6 = (_e875.xy / vec2(_e878));
        let _e881 = ndc_6;
        let _e885 = grid_3;
        let _e889 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e881 * 0.5f) + vec2(0.5f)) * _e885.xy)), vec2<f32>(0f, 0f), (_e889.xy - vec2(1f))));
        let _e895 = world_1;
        let _e897 = unnamed.camera;
        range_3 = length((_e895 - _e897.xyz));
        let _e901 = range_3;
        let _e903 = slices[0u];
        if (_e901 <= _e903) {
            local_42 = 0i;
        } else {
            let _e905 = range_3;
            let _e907 = slices[0u];
            let _e911 = slices[1u];
            local_42 = i32(floor((log((_e905 / _e907)) * _e911)));
        }
        let _e915 = local_42;
        slice = _e915;
        let _e916 = slice;
        let _e918 = grid_3[2u];
        if (_e916 < i32(_e918)) {
            let _e921 = slice;
            let _e923 = grid_3[1u];
            let _e927 = tile_3[1u];
            let _e930 = grid_3[0u];
            let _e934 = tile_3[0u];
            cluster = ((((_e921 * i32(_e923)) + _e927) * i32(_e930)) + _e934);
            let _e937 = grid_3[3u];
            let _e939 = cluster;
            param_292 = (i32(_e937) + (_e939 / 2i));
            let _e942 = lightTexel_u0028_i1_u003b((&param_292));
            ranges = _e942;
            let _e943 = cluster;
            if ((_e943 & 1i) == 0i) {
                let _e946 = ranges;
                local_43 = _e946.xy;
            } else {
                let _e948 = ranges;
                local_43 = _e948.zw;
            }
            let _e950 = local_43;
            entry_1 = _e950;
            let _e952 = entry_1[0u];
            first_2 = i32(_e952);
            let _e955 = entry_1[1u];
            count_5 = i32(_e955);
        }
    }
    k_3 = 0i;
    loop {
        let _e957 = k_3;
        let _e958 = count_5;
        if (_e957 < _e958) {
            let _e960 = first_2;
            let _e961 = k_3;
            item = (_e960 + _e961);
            let _e966 = unnamed_1.localLights[2i][2u];
            let _e968 = item;
            param_293 = (i32(_e966) + (_e968 / 4i));
            let _e971 = lightTexel_u0028_i1_u003b((&param_293));
            let _e972 = item;
            let _e973 = (_e972 & 3i);
            i_7 = i32(select(select(select(_e971[0i], _e971[1i], (1i == _e973)), _e971[2i], (2i == _e973)), _e971[3i], (3i == _e973)));
            let _e989 = i_7;
            offset_14 = (4i * _e989);
            let _e991 = offset_14;
            param_294 = _e991;
            let _e992 = lightTexel_u0028_i1_u003b((&param_294));
            source = _e992;
            let _e993 = offset_14;
            param_295 = (_e993 + 1i);
            let _e995 = lightTexel_u0028_i1_u003b((&param_295));
            intensity_1 = _e995;
            let _e996 = intensity_1;
            if !(any((_e996.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1001 = source;
            let _e1003 = world_1;
            delta_1 = (_e1001.xyz - _e1003);
            let _e1005 = delta_1;
            let _e1006 = delta_1;
            d2_ = dot(_e1005, _e1006);
            let _e1009 = source[3u];
            let _e1011 = source[3u];
            r2_ = (_e1009 * _e1011);
            let _e1013 = d2_;
            let _e1015 = d2_;
            let _e1016 = r2_;
            if ((_e1013 <= 0.00000000000000000001f) || (_e1015 >= _e1016)) {
                continue;
            }
            let _e1019 = delta_1;
            let _e1020 = d2_;
            toward = (_e1019 * inverseSqrt(_e1020));
            let _e1023 = n_19;
            let _e1024 = toward;
            let _e1027 = translucent;
            let _e1030 = isSoft;
            let _e1033 = isStrand;
            if ((((dot(_e1023, _e1024) <= 0f) && !(_e1027)) && !(_e1030)) && !(_e1033)) {
                continue;
            }
            let _e1036 = d2_;
            let _e1037 = r2_;
            ratio = (_e1036 / _e1037);
            let _e1039 = ratio;
            let _e1040 = ratio;
            cutoff = max(0f, (1f - (_e1039 * _e1040)));
            let _e1044 = cutoff;
            let _e1045 = cutoff;
            let _e1047 = d2_;
            attenuation = ((_e1044 * _e1045) / max(_e1047, 0.0001f));
            let _e1051 = intensity_1[3u];
            spot_1 = (_e1051 > 0.5f);
            let _e1053 = offset_14;
            param_296 = (_e1053 + 2i);
            let _e1055 = lightTexel_u0028_i1_u003b((&param_296));
            cone = _e1055;
            let _e1056 = offset_14;
            param_297 = (_e1056 + 3i);
            let _e1058 = lightTexel_u0028_i1_u003b((&param_297));
            settings_1 = _e1058;
            shadowSpread_1 = 1f;
            let _e1059 = spot_1;
            if _e1059 {
                let _e1060 = cone;
                let _e1062 = toward;
                angle = dot(_e1060.xyz, -(_e1062));
                let _e1065 = angle;
                let _e1067 = cone[3u];
                if (_e1065 <= _e1067) {
                    continue;
                }
                let _e1070 = settings_1[0u];
                let _e1072 = cone[3u];
                if (_e1070 > _e1072) {
                    let _e1075 = cone[3u];
                    let _e1077 = settings_1[0u];
                    let _e1078 = angle;
                    let _e1080 = attenuation;
                    attenuation = (_e1080 * smoothstep(_e1075, _e1077, _e1078));
                }
                let _e1083 = cone[3u];
                let _e1085 = cone[3u];
                let _e1091 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1083 * _e1085)))) / max(0.001f, _e1091));
                let _e1094 = shadowSpread_1;
                if (_e1094 > 1f) {
                    let _e1096 = shadowSpread_1;
                    let _e1097 = angle;
                    shadowSpread_1 = max(1f, (_e1096 * _e1097));
                }
            }
            seen_1 = 1f;
            let _e1101 = settings_1[1u];
            if (_e1101 > 0.5f) {
                let _e1103 = d2_;
                let _e1106 = settings_1[1u];
                param_298 = _e1106;
                let _e1107 = spot_1;
                param_299 = _e1107;
                let _e1108 = source;
                param_300 = _e1108.xyz;
                let _e1110 = toward;
                param_301 = _e1110;
                param_302 = sqrt(_e1103);
                let _e1111 = shadowSpread_1;
                param_303 = _e1111;
                let _e1112 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                seen_1 = _e1112;
            }
            let _e1113 = seen_1;
            let _e1114 = attenuation;
            attenuation = (_e1114 * _e1113);
            let _e1116 = isStrand;
            if _e1116 {
                let _e1117 = shadedBase;
                param_304 = _e1117;
                let _e1118 = roughness_9;
                param_305 = _e1118;
                let _e1120 = settings_1[3u];
                param_306 = _e1120;
                let _e1121 = strand;
                param_307 = _e1121;
                let _e1122 = v_12;
                param_308 = _e1122;
                let _e1123 = toward;
                param_309 = _e1123;
                let _e1124 = seen_1;
                param_310 = _e1124;
                let _e1125 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310));
                reflected = _e1125;
            } else {
                let _e1126 = isSoft;
                if _e1126 {
                    let _e1127 = shadedBase;
                    param_311 = _e1127;
                    let _e1128 = roughness_9;
                    param_312 = _e1128;
                    let _e1130 = settings_1[3u];
                    param_313 = _e1130;
                    let _e1131 = scatter_2;
                    param_314 = _e1131;
                    let _e1132 = n_19;
                    param_315 = _e1132;
                    let _e1133 = smoothNormal_1;
                    param_316 = _e1133;
                    let _e1134 = v_12;
                    param_317 = _e1134;
                    let _e1135 = toward;
                    param_318 = _e1135;
                    let _e1136 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316), (&param_317), (&param_318));
                    let _e1137 = seen_1;
                    param_319 = _e1137;
                    let _e1138 = scatter_2;
                    param_320 = _e1138;
                    let _e1139 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_319), (&param_320));
                    let _e1140 = seen_1;
                    reflected = (_e1136 * (_e1139 / vec3(max(_e1140, 0.00001f))));
                } else {
                    let _e1145 = shadedBase;
                    param_321 = _e1145;
                    let _e1146 = metallic_4;
                    param_322 = _e1146;
                    let _e1147 = roughness_9;
                    param_323 = _e1147;
                    let _e1149 = settings_1[3u];
                    param_324 = _e1149;
                    let _e1150 = n_19;
                    param_325 = _e1150;
                    let _e1151 = v_12;
                    param_326 = _e1151;
                    let _e1152 = toward;
                    param_327 = _e1152;
                    let _e1153 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327));
                    reflected = _e1153;
                }
            }
            let _e1154 = translucent;
            if _e1154 {
                let _e1155 = farBase;
                let _e1156 = n_19;
                let _e1157 = toward;
                let _e1163 = reflected;
                reflected = (_e1163 + (_e1155 * (0.96f * max(-(dot(_e1156, _e1157)), 0f))));
            }
            let _e1165 = reflected;
            let _e1166 = intensity_1;
            let _e1169 = attenuation;
            let _e1172 = direct_1;
            direct_1 = (_e1172 + ((_e1165 * _e1166.xyz) * (_e1169 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1174 = k_3;
            k_3 = (_e1174 + 1i);
        }
    }
    let _e1176 = isStrand;
    if _e1176 {
        let _e1177 = roughness_9;
        local_44 = max(_e1177, 0.8f);
    } else {
        let _e1179 = roughness_9;
        local_44 = _e1179;
    }
    let _e1180 = shadedBase;
    param_328 = _e1180;
    let _e1181 = metallic_4;
    param_329 = _e1181;
    let _e1182 = local_44;
    param_330 = _e1182;
    let _e1183 = ao_3;
    param_331 = _e1183;
    let _e1184 = n_19;
    param_332 = _e1184;
    let _e1185 = v_12;
    param_333 = _e1185;
    let _e1186 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334));
    let _e1187 = param_334;
    reflection_2 = _e1187;
    ambient_1 = _e1186;
    let _e1188 = translucent;
    if _e1188 {
        let _e1189 = n_19;
        let _e1191 = farBase;
        param_335 = _e1191;
        param_336 = 0f;
        param_337 = 1f;
        let _e1192 = ao_3;
        param_338 = _e1192;
        param_339 = -(_e1189);
        let _e1193 = v_12;
        param_340 = _e1193;
        let _e1194 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
        let _e1195 = param_341;
        mirrored = _e1195;
        behind_1 = _e1194;
        let _e1196 = behind_1;
        let _e1197 = mirrored;
        let _e1199 = ambient_1;
        ambient_1 = (_e1199 + (_e1196 - _e1197));
    }
    let _e1201 = shadedBase;
    param_342 = _e1201;
    let _e1202 = metallic_4;
    param_343 = _e1202;
    let _e1203 = ao_3;
    param_344 = _e1203;
    let _e1204 = n_19;
    param_345 = _e1204;
    let _e1205 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_342), (&param_343), (&param_344), (&param_345));
    flash_1 = _e1205;
    let _e1206 = debugView_u0028_();
    view_1 = _e1206;
    let _e1207 = view_1;
    if (_e1207 != 0i) {
        let _e1209 = direct_1;
        let _e1210 = flash_1;
        let _e1214 = unnamed.sun[3u];
        let _e1216 = ambient_1;
        let _e1217 = reflection_2;
        let _e1221 = unnamed.sun[3u];
        let _e1223 = reflection_2;
        let _e1226 = unnamed.sun[3u];
        let _e1228 = view_1;
        param_346 = _e1228;
        let _e1229 = base_8;
        param_347 = _e1229.xyz;
        let _e1231 = n_19;
        param_348 = _e1231;
        let _e1232 = roughness_9;
        param_349 = _e1232;
        param_350 = ((_e1209 + _e1210) * _e1214);
        param_351 = ((_e1216 - _e1217) * _e1221);
        param_352 = (_e1223 * _e1226);
        let _e1233 = shadow_3;
        param_353 = _e1233;
        let _e1234 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
        return _e1234;
    }
    let _e1235 = flash_1;
    let _e1236 = ambient_1;
    ambient_1 = (_e1236 + _e1235);
    let _e1238 = direct_1;
    let _e1239 = ambient_1;
    let _e1241 = emission;
    param_354 = ((_e1238 + _e1239) + _e1241);
    let _e1243 = applyHaze_u0028_vf3_u003b((&param_354));
    let _e1246 = unnamed.sun[3u];
    radiance = (_e1243 * _e1246);
    let _e1248 = transmittedFraction;
    if (_e1248 > 0f) {
        let _e1250 = n_19;
        let _e1251 = v_12;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1250, _e1251), 0f, 1f)), 5f)));
        let _e1258 = n_19;
        param_355 = _e1258;
        let _e1259 = v_12;
        param_356 = _e1259;
        let _e1260 = roughness_9;
        param_357 = _e1260;
        let _e1261 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_355), (&param_356), (&param_357));
        let _e1262 = base_8;
        let _e1265 = transmittedFraction;
        let _e1266 = fresnelLoss;
        let _e1270 = radiance;
        radiance = (_e1270 + ((_e1261 * _e1262.xyz) * (_e1265 * (1f - _e1266))));
    }
    let _e1273 = surfaceMode[1u];
    if (_e1273 > 0.5f) {
        let _e1275 = radiance;
        let _e1278 = clamp(_e1275, vec3(0f), vec3(65504f));
        let _e1280 = base_8[3u];
        return vec4<f32>(_e1278.x, _e1278.y, _e1278.z, _e1280);
    }
    let _e1285 = radiance;
    param_358 = _e1285;
    let _e1286 = linearToSrgb_u0028_vf3_u003b((&param_358));
    let _e1288 = base_8[3u];
    return vec4<f32>(_e1286.x, _e1286.y, _e1286.z, _e1288);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e303 = gl_FragCoord_1;
    let _e306 = unnamed.pixelToNdc;
    let _e310 = unnamed.pixelToNdc;
    let _e312 = ((_e303.xy * _e306.xy) + _e310.zw);
    let _e315 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e312.x, _e312.y, 1f, _e315);
    let _e320 = unnamed.drawMaterial;
    let _e321 = _e320.xy;
    let _e323 = unnamed.drawTransmission;
    let _e324 = _e323.yz;
    surfaceMode = vec4<f32>(_e321.x, _e321.y, _e324.x, _e324.y);
    let _e331 = unnamed.drawFactors;
    let _e332 = _e331.xyz;
    let _e335 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e332.x, _e332.y, _e332.z, _e335);
    let _e340 = physicalColor_u0028_();
    pixel = _e340;
    let _e341 = debugView_u0028_();
    if (_e341 == 0i) {
        let _e343 = softEdge_u0028_();
        let _e345 = pixel[3u];
        pixel[3u] = (_e345 * _e343);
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
