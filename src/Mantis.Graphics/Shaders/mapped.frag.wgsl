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
@id(16) override NO_CLEAR_COAT: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(17) override NO_LAMP_PATTERNS: bool = false;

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

    let _e348 = screenPosition[3u];
    reach = _e348;
    let _e349 = reach;
    if (_e349 <= 0f) {
        return 1f;
    }
    let _e351 = screenPosition;
    let _e354 = screenPosition[2u];
    ndc = (_e351.xy / vec2(_e354));
    let _e357 = ndc;
    uv = ((_e357 * 0.5f) + vec2(0.5f));
    let _e362 = uv[1u];
    uv[1u] = (1f - _e362);
    let _e365 = uv;
    let _e366 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e365, 0f);
    d = _e366.x;
    let _e368 = d;
    if (_e368 <= 0f) {
        return 1f;
    }
    let _e371 = unnamed_1.cameraInverse;
    let _e372 = ndc;
    let _e373 = d;
    hit = (_e371 * vec4<f32>(_e372.x, _e372.y, _e373, 1f));
    let _e379 = hit[3u];
    let _e380 = hit;
    let _e383 = (_e380.xyz / vec3(_e379));
    hit[0u] = _e383.x;
    hit[1u] = _e383.y;
    hit[2u] = _e383.z;
    let _e390 = hit;
    let _e392 = world_1;
    behind = (_e390.xyz - _e392);
    let _e394 = behind;
    let _e395 = world_1;
    let _e397 = unnamed.camera;
    if (dot(_e394, (_e395 - _e397.xyz)) > 0f) {
        let _e402 = behind;
        local = length(_e402);
    } else {
        local = 0f;
    }
    let _e404 = local;
    gap = _e404;
    let _e405 = reach;
    let _e406 = gap;
    return smoothstep(0f, _e405, _e406);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e340 = mapRegion_1[3u];
    return ((i32(_e340) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e340 = (*c);
    (*c) = clamp(_e340, vec3(0f), vec3(1f));
    let _e344 = (*c);
    let _e349 = (*c);
    let _e351 = (*c);
    return select(((pow(_e344, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e349 * 12.92f), (_e351 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e340 = (*c_1);
    let _e346 = (*c_1);
    let _e349 = (*c_1);
    return select(pow(((_e340 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e346 / vec3(12.92f)), (_e349 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_9605_: bool;

    let _e354 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e354));
    let _e357 = gl_FragCoord_1;
    let _e359 = size;
    uv_1 = (_e357.xy / _e359);
    let _e362 = surfaceMode[3u];
    if (_e362 > 0f) {
        let _e364 = (*v);
        let _e366 = (*n);
        let _e368 = surfaceMode[2u];
        ray = refract(-(_e364), _e366, (1f / max(_e368, 1f)));
        let _e373 = unnamed_1.cameraViewProjection;
        let _e374 = world_1;
        entry = (_e373 * vec4<f32>(_e374.x, _e374.y, _e374.z, 1f));
        let _e381 = unnamed_1.cameraViewProjection;
        let _e382 = world_1;
        let _e383 = ray;
        let _e385 = surfaceMode[3u];
        let _e387 = (_e382 + (_e383 * _e385));
        exitClip = (_e381 * vec4<f32>(_e387.x, _e387.y, _e387.z, 1f));
        let _e394 = entry[3u];
        let _e395 = (_e394 > 0f);
        phi_9605_ = _e395;
        if _e395 {
            let _e397 = exitClip[3u];
            phi_9605_ = (_e397 > 0f);
        }
        let _e400 = phi_9605_;
        if _e400 {
            let _e401 = exitClip;
            let _e404 = exitClip[3u];
            let _e407 = entry;
            let _e410 = entry[3u];
            screenShift = (((_e401.xy / vec2(_e404)) - (_e407.xy / vec2(_e410))) * 0.5f);
            let _e416 = screenShift[1u];
            screenShift[1u] = -(_e416);
            let _e419 = screenShift;
            let _e420 = uv_1;
            uv_1 = (_e420 + _e419);
        }
    }
    let _e422 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e422));
    let _e427 = uv_1;
    let _e428 = size;
    let _e431 = limit;
    let _e433 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e427, (vec2(0.5f) / _e428), _e431));
    c_2 = _e433.xyz;
    let _e435 = (*roughness);
    let _e436 = (*roughness);
    let _e440 = size[1u];
    blurTexels = (((_e435 * _e436) * 0.02f) * _e440);
    let _e442 = blurTexels;
    if (_e442 >= 1f) {
        let _e444 = blurTexels;
        let _e445 = size;
        step_ = (vec2(_e444) / _e445);
        let _e448 = uv_1;
        let _e450 = step_[0u];
        let _e452 = step_[1u];
        let _e455 = size;
        let _e458 = limit;
        let _e460 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e448 + vec2<f32>(_e450, _e452)), (vec2(0.5f) / _e455), _e458));
        let _e462 = c_2;
        c_2 = (_e462 + _e460.xyz);
        let _e464 = uv_1;
        let _e466 = step_[0u];
        let _e469 = step_[1u];
        let _e472 = size;
        let _e475 = limit;
        let _e477 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e464 + vec2<f32>(-(_e466), _e469)), (vec2(0.5f) / _e472), _e475));
        let _e479 = c_2;
        c_2 = (_e479 + _e477.xyz);
        let _e481 = uv_1;
        let _e483 = step_[0u];
        let _e485 = step_[1u];
        let _e489 = size;
        let _e492 = limit;
        let _e494 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e481 + vec2<f32>(_e483, -(_e485))), (vec2(0.5f) / _e489), _e492));
        let _e496 = c_2;
        c_2 = (_e496 + _e494.xyz);
        let _e498 = uv_1;
        let _e499 = step_;
        let _e501 = size;
        let _e504 = limit;
        let _e506 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e498 - _e499), (vec2(0.5f) / _e501), _e504));
        let _e508 = c_2;
        c_2 = (_e508 + _e506.xyz);
        let _e510 = c_2;
        c_2 = (_e510 * 0.2f);
    }
    let _e513 = surfaceMode[1u];
    if (_e513 > 0.5f) {
        let _e515 = c_2;
        local_1 = _e515;
    } else {
        let _e516 = c_2;
        param = _e516;
        let _e517 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e517;
    }
    let _e518 = local_1;
    return _e518;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e342 = unnamed_1.hazeColors[1i];
    let _e344 = (*light);
    let _e347 = (*light);
    return (_e342.xyz * ((0.42f * pow(_e344, 38f)) + (0.29f * pow(_e347, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e343 = unnamed.sun;
    let _e346 = unnamed.sun;
    if (dot(_e343.xyz, _e346.xyz) > 0.00000000000000000001f) {
        let _e350 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e350, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e354 = local_2;
    away = _e354;
    let _e356 = unnamed.fog;
    let _e360 = unnamed_1.hazeColors[0i];
    let _e362 = away;
    return mix(_e356.xyz, _e360.xyz, vec3(_e362));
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

    let _e350 = unnamed.fog[3u];
    if (_e350 <= 0f) {
        let _e352 = (*c_3);
        return _e352;
    }
    let _e353 = world_1;
    let _e355 = unnamed.camera;
    path = (_e353 - _e355.xyz);
    let _e358 = path;
    dist = length(_e358);
    let _e360 = path;
    let _e361 = dist;
    let _e366 = unnamed.sun;
    light_2 = max(0f, dot((_e360 / vec3(max(_e361, 0.001f))), _e366.xyz));
    let _e372 = unnamed.fog[3u];
    let _e374 = dist;
    let _e379 = world_1[1u];
    air = (1f - exp(((-(_e372) * max(0f, (_e374 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e379 * 0.05f)), 0f, 1f))))));
    let _e388 = light_2;
    param_1 = _e388;
    let _e389 = hazeColor_u0028_f1_u003b((&param_1));
    let _e390 = light_2;
    param_2 = _e390;
    let _e391 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e389 + _e391);
    let _e393 = (*c_3);
    let _e394 = airColor;
    param_3 = _e394;
    let _e395 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e396 = air;
    return mix(_e393, _e395, vec3(_e396));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e343 = unnamed_1.bakedLight[0i];
    let _e346 = (*x);
    let _e347 = (*y);
    let _e350 = textureLoad(environmentMapTexture, (vec2<i32>(_e343.xy) + vec2<i32>(_e346, _e347)), 0i);
    return _e350;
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
    var phi_5192_: bool;
    var phi_5199_: bool;

    let _e362 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e362.xyz);
    phi_5192_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e369 = unnamed_1.bakedLight[0i][2u];
        phi_5192_ = (_e369 < 0.5f);
    }
    let _e372 = phi_5192_;
    phi_5199_ = _e372;
    if !(_e372) {
        let _e375 = count[0u];
        phi_5199_ = (_e375 < 1i);
    }
    let _e378 = phi_5199_;
    if _e378 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e379 = world_1;
    let _e382 = unnamed_1.bakedLight[1i];
    let _e387 = unnamed_1.bakedLight[2i];
    cell = ((_e379 - _e382.xyz) / _e387.xyz);
    let _e390 = count;
    last = vec3<f32>((_e390 - vec3(1i)));
    let _e394 = cell;
    let _e396 = cell;
    let _e397 = last;
    beyond = max(-(_e394), (_e396 - _e397));
    let _e401 = beyond[0u];
    let _e403 = beyond[1u];
    let _e405 = beyond[2u];
    if (max(_e401, max(_e403, _e405)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e409 = cell;
    let _e413 = last;
    at = vec3<i32>(clamp(floor((_e409 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e413));
    let _e419 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e419) / 8i);
    let _e423 = at[2u];
    let _e425 = count[1u];
    let _e428 = at[1u];
    let _e431 = count[0u];
    let _e434 = at[0u];
    index = ((((_e423 * _e425) + _e428) * _e431) + _e434);
    let _e436 = index;
    let _e437 = columns;
    x_1 = ((_e436 - (i32(floor((f32(_e436) / f32(_e437)))) * _e437)) * 8i);
    let _e449 = unnamed_1.bakedLight[1i][3u];
    let _e451 = index;
    let _e452 = columns;
    y_1 = (i32(_e449) + ((_e451 / _e452) * 9i));
    let _e456 = x_1;
    param_4 = (_e456 + 3i);
    let _e458 = y_1;
    param_5 = _e458;
    let _e459 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e459.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e462 = (*n_1);
    across = vec4<f32>(1f, _e462.x, _e462.y, _e462.z);
    let _e467 = x_1;
    param_6 = _e467;
    let _e468 = y_1;
    param_7 = _e468;
    let _e469 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e470 = across;
    let _e472 = x_1;
    param_8 = (_e472 + 1i);
    let _e474 = y_1;
    param_9 = _e474;
    let _e475 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e476 = across;
    let _e478 = x_1;
    param_10 = (_e478 + 2i);
    let _e480 = y_1;
    param_11 = _e480;
    let _e481 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e482 = across;
    light_3 = vec3<f32>(dot(_e469, _e470), dot(_e475, _e476), dot(_e481, _e482));
    let _e485 = light_3;
    let _e489 = unnamed_1.skyLight[1i];
    let _e494 = unnamed.sun[3u];
    param_12 = ((max(_e485, vec3<f32>(0f, 0f, 0f)) * _e489.xyz) * _e494);
    let _e496 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e496;
}

fn debugDraw_u0028_() -> i32 {
    let _e340 = mapRegion_1[3u];
    return (i32(_e340) >> u32(10i));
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
    let _e354 = (*view);
    if (_e354 == 1i) {
        let _e356 = (*base);
        param_13 = _e356;
        let _e357 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e357;
    } else {
        let _e358 = (*view);
        if (_e358 == 2i) {
            let _e360 = (*n_2);
            c_4 = clamp(((_e360 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e367 = (*view);
            if (_e367 == 3i) {
                let _e369 = (*roughness_1);
                c_4 = vec3(_e369);
            } else {
                let _e371 = (*view);
                if (_e371 == 4i) {
                    let _e373 = world_1;
                    let _e375 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e373, _e375.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e384 = (*view);
                    if (_e384 == 5i) {
                        let _e386 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e386 + 1i)) * 10368889u) & 16777215u);
                        let _e391 = id;
                        let _e395 = id;
                        let _e400 = id;
                        c_4 = (vec3<f32>(f32((_e391 >> u32(16i))), f32(((_e395 >> u32(8i)) & 255u)), f32((_e400 & 255u))) / vec3(255f));
                    } else {
                        let _e406 = (*view);
                        if (_e406 == 6i) {
                            let _e408 = (*direct);
                            param_14 = _e408;
                            let _e409 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e409;
                        } else {
                            let _e410 = (*view);
                            if (_e410 == 7i) {
                                let _e412 = (*indirect);
                                param_15 = _e412;
                                let _e413 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e413;
                            } else {
                                let _e414 = (*view);
                                if (_e414 == 8i) {
                                    let _e416 = (*reflection);
                                    param_16 = _e416;
                                    let _e417 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e417;
                                } else {
                                    let _e418 = (*view);
                                    if (_e418 == 9i) {
                                        let _e420 = (*shadow);
                                        c_4 = vec3(_e420);
                                    } else {
                                        let _e422 = (*view);
                                        if (_e422 == 12i) {
                                            let _e424 = (*n_2);
                                            param_17 = _e424;
                                            let _e425 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e425;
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
    let _e426 = c_4;
    return vec4<f32>(_e426.x, _e426.y, _e426.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e345 = unnamed_1.rainMap[2i][1u];
    side = i32(_e345);
    let _e347 = side;
    let _e349 = (*at_1);
    (*at_1) = (_e349 & vec2((_e347 - 1i)));
    let _e352 = (*layer);
    let _e353 = side;
    let _e359 = (*at_1)[0u];
    let _e364 = (*at_1)[1u];
    let _e366 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e352 * (_e353 >> u32(2i)))) + (_e359 >> u32(2i))), _e364), 0i);
    let _e368 = (*at_1)[0u];
    let _e369 = (_e368 & 3i);
    return select(select(select(_e366[0i], _e366[1i], (1i == _e369)), _e366[2i], (2i == _e369)), _e366[3i], (3i == _e369));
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
    var phi_3390_: bool;

    let _e360 = (*layer_1);
    if (_e360 == 0i) {
        let _e365 = unnamed_1.rainMap[2i][2u];
        local_3 = _e365;
    } else {
        let _e369 = unnamed_1.rainMap[2i][3u];
        local_3 = _e369;
    }
    let _e370 = local_3;
    if (_e370 < 0.5f) {
        return 0f;
    }
    let _e372 = (*layer_1);
    let _e375 = unnamed_1.rainMap[_e372];
    window = _e375;
    let _e376 = (*p);
    let _e378 = window;
    let _e381 = (*p)[1u];
    let _e387 = unnamed_1.rainMap[2i][0u];
    let _e390 = (*n_3);
    at_2 = ((((_e376.xz + (_e378.zw * _e381)) / vec2(_e387)) + (_e390.xz * 1.5f)) - vec2(0.5f));
    let _e397 = (*p)[1u];
    let _e401 = unnamed_1.rainMap[2i][0u];
    let _e404 = (*n_3)[1u];
    height = (_e397 + ((1.5f * _e401) * _e404));
    let _e407 = at_2;
    first = floor(_e407);
    let _e409 = first;
    let _e410 = window;
    inside = (_e409 - _e410.xy);
    let _e413 = inside;
    let _e415 = any((_e413 < vec2<f32>(0f, 0f)));
    phi_3390_ = _e415;
    if !(_e415) {
        let _e417 = inside;
        let _e421 = unnamed_1.rainMap[2i][1u];
        phi_3390_ = any((_e417 >= vec2((_e421 - 1f))));
    }
    let _e427 = phi_3390_;
    if _e427 {
        return 0f;
    }
    let _e428 = first;
    texel = vec2<i32>(_e428);
    let _e430 = at_2;
    let _e431 = first;
    f = (_e430 - _e431);
    let _e433 = texel;
    param_18 = _e433;
    let _e434 = (*layer_1);
    param_19 = _e434;
    let _e435 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e436 = texel;
    param_20 = (_e436 + vec2<i32>(1i, 0i));
    let _e438 = (*layer_1);
    param_21 = _e438;
    let _e439 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e440 = texel;
    param_22 = (_e440 + vec2<i32>(0i, 1i));
    let _e442 = (*layer_1);
    param_23 = _e442;
    let _e443 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e444 = texel;
    param_24 = (_e444 + vec2<i32>(1i, 1i));
    let _e446 = (*layer_1);
    param_25 = _e446;
    let _e447 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e435, _e439, _e443, _e447);
    let _e449 = above;
    let _e450 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e449 > vec4(_e450)));
    let _e455 = covered[0u];
    let _e457 = covered[1u];
    let _e459 = f[0u];
    let _e462 = covered[2u];
    let _e464 = covered[3u];
    let _e466 = f[0u];
    let _e469 = f[1u];
    return mix(mix(_e455, _e457, _e459), mix(_e462, _e464, _e466), _e469);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e343 = (*v_1);
    let _e344 = (*v_1);
    length2_ = dot(_e343, _e344);
    let _e346 = length2_;
    if (_e346 > 0.00000000000000000001f) {
        let _e348 = (*v_1);
        let _e349 = length2_;
        local_4 = (_e348 * inverseSqrt(_e349));
    } else {
        let _e352 = (*fallback);
        local_4 = _e352;
    }
    let _e353 = local_4;
    return _e353;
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

    let _e353 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e353);
    let _e357 = unnamed_1.weatherData[2i];
    let _e362 = unnamed_1.weatherData[3i][3u];
    slant = (_e357.xy / vec2(max(_e362, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e366 = i;
        if (_e366 < 8i) {
            let _e368 = i;
            let _e369 = count_1;
            if (_e368 >= _e369) {
                break;
            }
            let _e371 = i;
            let _e376 = unnamed_1.weatherData[(4i + (2i * _e371))];
            lo = _e376.xyz;
            let _e378 = i;
            let _e383 = unnamed_1.weatherData[(5i + (2i * _e378))];
            hi = _e383.xyz;
            let _e386 = lo[1u];
            let _e388 = (*p_1)[1u];
            h = (_e386 - _e388);
            let _e390 = h;
            if (_e390 < 0f) {
                continue;
            }
            let _e392 = (*p_1);
            let _e394 = slant;
            let _e395 = h;
            q = (_e392.xz - (_e394 * _e395));
            let _e399 = q[0u];
            let _e401 = lo[0u];
            let _e404 = hi[0u];
            let _e406 = q[0u];
            let _e410 = q[1u];
            let _e412 = lo[2u];
            let _e415 = hi[2u];
            let _e417 = q[1u];
            inside_1 = min(min((_e399 - _e401), (_e404 - _e406)), min((_e410 - _e412), (_e415 - _e417)));
            let _e421 = h;
            edge = (0.08f + (0.03f * _e421));
            let _e424 = cover;
            let _e425 = edge;
            let _e427 = edge;
            let _e428 = inside_1;
            cover = max(_e424, smoothstep(-(_e425), _e427, _e428));
            continue;
        } else {
            break;
        }
        continuing {
            let _e431 = i;
            i = (_e431 + 1i);
        }
    }
    let _e433 = cover;
    return _e433;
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

    let _e355 = unnamed_1.weatherData[1i][2u];
    flash = _e355;
    let _e356 = flash;
    if (NO_WEATHER || (_e356 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e359 = world_1;
    param_26 = _e359;
    let _e360 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e361 = surfaceNormal_1;
    param_27 = _e361;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e362 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e363 = world_1;
    param_29 = _e363;
    param_30 = _e362;
    param_31 = 0i;
    let _e364 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e360, _e364);
    let _e366 = cover_1;
    open = (1f - (0.75f * _e366));
    let _e369 = flash;
    let _e370 = open;
    let _e374 = unnamed_1.weatherData[3i];
    let _e377 = (*base_1);
    let _e379 = (*metallic);
    let _e382 = (*ao);
    let _e385 = (*n_4)[1u];
    return (((((_e374.xyz * (_e369 * _e370)) * _e377) * (1f - _e379)) * _e382) * (0.35f + (0.65f * max(_e385, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e341 = (*uv_2);
    let _e342 = (*pitch);
    let _e347 = (*pitch);
    return ((vec2(1f) + (_e341 * (_e342 - 2f))) / vec2(_e347));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4249_: bool;

    let _e341 = (*ray_1);
    a = abs(_e341);
    let _e344 = a[0u];
    let _e346 = a[1u];
    let _e347 = (_e344 >= _e346);
    phi_4249_ = _e347;
    if _e347 {
        let _e349 = a[0u];
        let _e351 = a[2u];
        phi_4249_ = (_e349 >= _e351);
    }
    let _e354 = phi_4249_;
    if _e354 {
        let _e356 = (*ray_1)[0u];
        return select(1i, 0i, (_e356 >= 0f));
    }
    let _e360 = a[1u];
    let _e362 = a[2u];
    if (_e360 >= _e362) {
        let _e365 = (*ray_1)[1u];
        return select(3i, 2i, (_e365 >= 0f));
    }
    let _e369 = (*ray_1)[2u];
    return select(5i, 4i, (_e369 >= 0f));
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

    let _e349 = (*d_1);
    param_32 = _e349;
    let _e350 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e350;
    let _e351 = face;
    if (_e351 < 2i) {
        let _e353 = face;
        if (_e353 == 0i) {
            let _e356 = (*d_1)[2u];
            local_5 = -(_e356);
        } else {
            let _e359 = (*d_1)[2u];
            local_5 = _e359;
        }
        let _e360 = local_5;
        let _e362 = (*d_1)[1u];
        let _e366 = (*d_1)[0u];
        st = (vec2<f32>(_e360, -(_e362)) / vec2(abs(_e366)));
    } else {
        let _e370 = face;
        if (_e370 < 4i) {
            let _e373 = (*d_1)[0u];
            let _e374 = face;
            if (_e374 == 2i) {
                let _e377 = (*d_1)[2u];
                local_6 = _e377;
            } else {
                let _e379 = (*d_1)[2u];
                local_6 = -(_e379);
            }
            let _e381 = local_6;
            let _e384 = (*d_1)[1u];
            st = (vec2<f32>(_e373, _e381) / vec2(abs(_e384)));
        } else {
            let _e388 = face;
            if (_e388 == 4i) {
                let _e391 = (*d_1)[0u];
                local_7 = _e391;
            } else {
                let _e393 = (*d_1)[0u];
                local_7 = -(_e393);
            }
            let _e395 = local_7;
            let _e397 = (*d_1)[1u];
            let _e401 = (*d_1)[2u];
            st = (vec2<f32>(_e395, -(_e397)) / vec2(abs(_e401)));
        }
    }
    let _e405 = face;
    let _e408 = st;
    param_33 = ((_e408 * 0.5f) + vec2(0.5f));
    let _e412 = (*pitch_1);
    param_34 = _e412;
    let _e413 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e405), 0f) + _e413);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e349 = (*area)[2u];
    side_1 = _e349;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e350 = i_1;
        let _e351 = (*level);
        if (_e350 < _e351) {
            let _e353 = side_1;
            let _e355 = firstRow;
            firstRow = (_e355 + (_e353 + 2f));
            let _e357 = side_1;
            side_1 = max((0.5f * _e357), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e360 = i_1;
            i_1 = (_e360 + 1i);
        }
    }
    let _e362 = side_1;
    let _e364 = (*d_2);
    param_35 = _e364;
    param_36 = (_e362 + 2f);
    let _e365 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    let _e366 = side_1;
    at_3 = (_e365 * (_e366 + 2f));
    let _e369 = (*area);
    let _e372 = at_3[0u];
    let _e374 = at_3[1u];
    let _e375 = firstRow;
    let _e379 = textureDimensions(environmentMapTexture, 0i);
    let _e383 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e369.xy + vec2<f32>(_e372, (_e374 + _e375))) / vec2<f32>(vec2<i32>(_e379))), 0f);
    return _e383;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e346 = (*area_1)[2u];
    let _e347 = (*level_1);
    side_2 = (_e346 * exp2(-(f32(_e347))));
    let _e353 = (*area_1)[2u];
    let _e354 = side_2;
    let _e356 = (*level_1);
    firstRow_1 = (2f * ((_e353 - _e354) + f32(_e356)));
    let _e360 = (*spot);
    let _e367 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e360) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e367) + vec2(1f));
    let _e371 = (*area_1);
    let _e374 = at_4[0u];
    let _e376 = at_4[1u];
    let _e377 = firstRow_1;
    let _e381 = textureDimensions(environmentMapTexture, 0i);
    let _e385 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e371.xy + vec2<f32>(_e374, (_e376 + _e377))) / vec2<f32>(vec2<i32>(_e381))), 0f);
    return _e385;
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
    var phi_8274_: bool;
    var phi_8822_: bool;
    var phi_8926_: bool;
    var phi_8957_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e438 = liveSum;
        return _e438;
    }
    let _e442 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e442);
    i_2 = 0i;
    loop {
        let _e444 = i_2;
        if (_e444 < 4i) {
            let _e446 = i_2;
            let _e447 = count_2;
            let _e448 = (_e446 >= _e447);
            phi_8274_ = _e448;
            if !(_e448) {
                let _e451 = liveSum[3u];
                phi_8274_ = (_e451 >= 1f);
            }
            let _e454 = phi_8274_;
            if _e454 {
                break;
            }
            let _e455 = i_2;
            let _e460 = unnamed_1.liveProbes[(1i + (3i * _e455))];
            shape = _e460;
            let _e461 = i_2;
            let _e466 = unnamed_1.liveProbes[(2i + (3i * _e461))];
            size_1 = _e466;
            let _e467 = i_2;
            let _e472 = unnamed_1.liveProbes[(3i + (3i * _e467))];
            area_2 = _e472;
            let _e473 = size_1;
            let _e475 = world_1;
            let _e476 = shape;
            inside_2 = (_e473.xyz - abs((_e475 - _e476.xyz)));
            let _e482 = inside_2[0u];
            let _e484 = inside_2[2u];
            margin = min(_e482, _e484);
            let _e487 = area_2[3u];
            if (_e487 < 0.5f) {
                let _e489 = margin;
                let _e491 = inside_2[1u];
                margin = min(_e489, _e491);
            }
            let _e493 = margin;
            let _e495 = inside_2[1u];
            if (min(_e493, _e495) <= 0f) {
                continue;
            }
            let _e499 = shape[3u];
            if (_e499 > 0f) {
                let _e501 = margin;
                let _e503 = shape[3u];
                local_8 = min((_e501 / _e503), 1f);
            } else {
                local_8 = 1f;
            }
            let _e506 = local_8;
            let _e508 = liveSum[3u];
            w = min(_e506, (1f - _e508));
            let _e512 = area_2[3u];
            if (_e512 > 0.5f) {
                let _e515 = (*n_5)[1u];
                let _e517 = w;
                w = (_e517 * smoothstep(0.9f, 0.97f, _e515));
                let _e519 = w;
                if (_e519 <= 0f) {
                    continue;
                }
                let _e523 = unnamed_1.liveProbes[15i];
                let _e524 = world_1;
                eyeDepth = dot(_e523, vec4<f32>(_e524.x, _e524.y, _e524.z, 1f));
                let _e531 = unnamed.camera;
                let _e533 = world_1;
                eyeDistance = distance(_e531.xyz, _e533);
                rayRun = 0f;
                let _e537 = unnamed_1.liveProbes[13i];
                let _e538 = world_1;
                let _e546 = unnamed_1.liveProbes[14i];
                let _e547 = world_1;
                let _e554 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e537, vec4<f32>(_e538.x, _e538.y, _e538.z, 1f)), dot(_e546, vec4<f32>(_e547.x, _e547.y, _e547.z, 1f))) / vec2(_e554));
                k = 0i;
                loop {
                    let _e557 = k;
                    if (_e557 < 2i) {
                        let _e559 = eyeDistance;
                        let _e560 = area_2;
                        param_37 = _e560;
                        let _e561 = spot_1;
                        param_38 = _e561;
                        param_39 = 0i;
                        let _e562 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_37), (&param_38), (&param_39));
                        let _e564 = eyeDepth;
                        rayRun = clamp((_e559 * ((1f / max((_e562.w * _e564), 0.0001f)) - 1f)), 0f, 500f);
                        let _e571 = world_1;
                        let _e572 = rayRun;
                        let _e573 = (*r);
                        let _e575 = (_e571 + (_e573 * _e572));
                        seenAt = vec4<f32>(_e575.x, _e575.y, _e575.z, 1f);
                        let _e581 = world_1[1u];
                        let _e584 = seenAt[1u];
                        seenAt[1u] = ((2f * _e581) - _e584);
                        let _e589 = unnamed_1.liveProbes[13i];
                        let _e590 = seenAt;
                        let _e594 = unnamed_1.liveProbes[14i];
                        let _e595 = seenAt;
                        let _e600 = unnamed_1.liveProbes[15i];
                        let _e601 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e589, _e590), dot(_e594, _e595)) / vec2(max(dot(_e600, _e601), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e606 = k;
                        k = (_e606 + 1i);
                    }
                }
                let _e609 = area_2[2u];
                let _e611 = (*roughness_2);
                let _e612 = (*roughness_2);
                let _e617 = rayRun;
                let _e619 = eyeDistance;
                let _e620 = rayRun;
                let _e625 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e609) * max(((_e611 * _e612) - 0.002025f), 0f)) * _e617) / (_e619 + _e620)) * length(_e625.xyz)) / 1.8f);
                let _e630 = spread;
                if (_e630 < 1f) {
                    let _e632 = spread;
                    let _e633 = spread;
                    local_9 = (_e632 * _e633);
                } else {
                    let _e635 = spread;
                    let _e639 = area_2[2u];
                    local_9 = min((1f + log2(_e635)), (log2(_e639) - 3f));
                }
                let _e643 = local_9;
                level_2 = _e643;
                let _e644 = level_2;
                if (_e644 > 1f) {
                    let _e646 = level_2;
                    let _e648 = level_2;
                    level_2 = (floor(_e646) + ((exp2((2f * fract(_e648))) - 1f) / 3f));
                }
                let _e655 = level_2;
                let _e658 = area_2;
                param_40 = _e658;
                let _e659 = spot_1;
                param_41 = _e659;
                param_42 = i32(floor(_e655));
                let _e660 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_40), (&param_41), (&param_42));
                let _e662 = level_2;
                let _e665 = area_2;
                param_43 = _e665;
                let _e666 = spot_1;
                param_44 = _e666;
                param_45 = i32(ceil(_e662));
                let _e667 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
                let _e669 = level_2;
                light_4 = mix(_e660.xyz, _e667.xyz, vec3(fract(_e669)));
                let _e673 = light_4;
                let _e675 = size_1[3u];
                let _e676 = (_e673 * _e675);
                let _e681 = w;
                let _e683 = liveSum;
                liveSum = (_e683 + (vec4<f32>(_e676.x, _e676.y, _e676.z, 1f) * _e681));
                let _e685 = w;
                let _e686 = mirrorShare;
                mirrorShare = (_e686 + _e685);
                continue;
            }
            let _e688 = world_1;
            let _e689 = shape;
            from_ = (_e688 - _e689.xyz);
            let _e692 = from_;
            let _e693 = (*n_5);
            let _e694 = from_;
            start = (_e692 + (_e693 * (0.02f + (0.01f * length(_e694)))));
            let _e700 = start;
            away_1 = length(_e700);
            let _e702 = start;
            let _e703 = away_1;
            side_3 = (_e702 / vec3(_e703));
            let _e706 = (*r);
            let _e707 = (*r);
            let _e708 = side_3;
            let _e710 = side_3;
            across_1 = (_e706 - (_e710 * dot(_e707, _e708)));
            let _e713 = across_1;
            rayBend = length(_e713);
            let _e715 = rayBend;
            let _e716 = (*r);
            let _e717 = side_3;
            rayArc = atan2(_e715, dot(_e716, _e717));
            let _e720 = rayBend;
            let _e722 = across_1;
            across_1 = (_e722 / vec3(max(_e720, 0.0001f)));
            let _e725 = away_1;
            let _e726 = area_2;
            param_46 = _e726;
            let _e727 = side_3;
            param_47 = _e727;
            param_48 = 0i;
            let _e728 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_46), (&param_47), (&param_48));
            open_1 = ((_e725 * _e728.w) < 1.04f);
            let _e732 = open_1;
            rayHidden = !(_e732);
            last_1 = 0f;
            hit_1 = -1f;
            let _e735 = area_2[2u];
            texel_1 = (3f / _e735);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e737 = (*r);
            at_5 = _e737;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e738 = k_1;
                if (_e738 < 56i) {
                    let _e740 = last_1;
                    let _e741 = rayArc;
                    if (_e740 >= _e741) {
                        break;
                    }
                    let _e743 = last_1;
                    let _e744 = stride;
                    let _e745 = rayArc;
                    let _e746 = last_1;
                    let _e748 = k_1;
                    let _e754 = rayArc;
                    angle = min((_e743 + max(_e744, ((_e745 - _e746) / f32((56i - _e748))))), _e754);
                    let _e756 = angle;
                    let _e758 = side_3;
                    let _e760 = angle;
                    let _e762 = across_1;
                    d_3 = ((_e758 * cos(_e756)) + (_e762 * sin(_e760)));
                    let _e765 = away_1;
                    let _e766 = rayBend;
                    let _e768 = rayArc;
                    let _e769 = angle;
                    rayFar = ((_e765 * _e766) / max(sin((_e768 - _e769)), 0.00001f));
                    let _e774 = rayFar;
                    let _e775 = area_2;
                    param_49 = _e775;
                    let _e776 = d_3;
                    param_50 = _e776;
                    param_51 = 0i;
                    let _e777 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_49), (&param_50), (&param_51));
                    reach_1 = (_e774 * _e777.w);
                    let _e780 = reach_1;
                    if (_e780 > 1.02f) {
                        local_10 = 0.036f;
                    } else {
                        let _e782 = reach_1;
                        local_10 = clamp((0.36f * (1f - _e782)), 0.0125f, 0.0714f);
                    }
                    let _e786 = local_10;
                    stride = _e786;
                    let _e787 = reach_1;
                    if (_e787 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e789 = d_3;
                        at_5 = _e789;
                    } else {
                        let _e790 = open_1;
                        if _e790 {
                            let _e791 = last_1;
                            lo_1 = _e791;
                            let _e792 = angle;
                            hi_1 = _e792;
                            b = 0i;
                            loop {
                                let _e793 = b;
                                if (_e793 < 5i) {
                                    let _e795 = lo_1;
                                    let _e796 = hi_1;
                                    mid = (0.5f * (_e795 + _e796));
                                    let _e799 = mid;
                                    let _e801 = side_3;
                                    let _e803 = mid;
                                    let _e805 = across_1;
                                    d_3 = ((_e801 * cos(_e799)) + (_e805 * sin(_e803)));
                                    let _e808 = away_1;
                                    let _e809 = rayBend;
                                    let _e811 = area_2;
                                    param_52 = _e811;
                                    let _e812 = d_3;
                                    param_53 = _e812;
                                    param_54 = 0i;
                                    let _e813 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_52), (&param_53), (&param_54));
                                    let _e816 = rayArc;
                                    let _e817 = mid;
                                    if (((_e808 * _e809) * _e813.w) > sin((_e816 - _e817))) {
                                        let _e821 = mid;
                                        hi_1 = _e821;
                                    } else {
                                        let _e822 = mid;
                                        lo_1 = _e822;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e823 = b;
                                    b = (_e823 + 1i);
                                }
                            }
                            let _e825 = hi_1;
                            let _e826 = texel_1;
                            let _e829 = side_3;
                            let _e831 = hi_1;
                            let _e832 = texel_1;
                            let _e835 = across_1;
                            let _e838 = area_2;
                            param_55 = _e838;
                            param_56 = ((_e829 * cos((_e825 + _e826))) + (_e835 * sin((_e831 + _e832))));
                            param_57 = 0i;
                            let _e839 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
                            beyond_1 = _e839.w;
                            let _e841 = away_1;
                            let _e842 = hi_1;
                            let _e845 = rayArc;
                            let _e846 = hi_1;
                            rayRun_1 = ((_e841 * sin(_e842)) / max(sin((_e845 - _e846)), 0.00001f));
                            let _e851 = hi_1;
                            let _e852 = texel_1;
                            let _e855 = side_3;
                            let _e857 = hi_1;
                            let _e858 = texel_1;
                            let _e861 = across_1;
                            at_5 = ((_e855 * cos((_e851 - _e852))) + (_e861 * sin((_e857 - _e858))));
                            let _e864 = area_2;
                            param_58 = _e864;
                            let _e865 = at_5;
                            param_59 = _e865;
                            param_60 = 0i;
                            let _e866 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_58), (&param_59), (&param_60));
                            before = _e866.w;
                            let _e868 = before;
                            let _e869 = beyond_1;
                            jump = (_e868 <= (0.85f * _e869));
                            let _e872 = jump;
                            let _e873 = !(_e872);
                            phi_8822_ = _e873;
                            if _e873 {
                                let _e874 = before;
                                let _e875 = beyond_1;
                                phi_8822_ = (_e874 < (0.97f * _e875));
                            }
                            let _e879 = phi_8822_;
                            if _e879 {
                                let _e880 = hi_1;
                                let _e881 = texel_1;
                                let _e885 = side_3;
                                let _e887 = hi_1;
                                let _e888 = texel_1;
                                let _e892 = across_1;
                                let _e895 = area_2;
                                param_61 = _e895;
                                param_62 = ((_e885 * cos((_e880 + (2f * _e881)))) + (_e892 * sin((_e887 + (2f * _e888)))));
                                param_63 = 0i;
                                let _e896 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_61), (&param_62), (&param_63));
                                further = _e896.w;
                                let _e898 = hi_1;
                                let _e899 = texel_1;
                                let _e903 = side_3;
                                let _e905 = hi_1;
                                let _e906 = texel_1;
                                let _e910 = across_1;
                                let _e913 = area_2;
                                param_64 = _e913;
                                param_65 = ((_e903 * cos((_e898 - (2f * _e899)))) + (_e910 * sin((_e905 - (2f * _e906)))));
                                param_66 = 0i;
                                let _e914 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_64), (&param_65), (&param_66));
                                earlier = _e914.w;
                                let _e916 = beyond_1;
                                let _e917 = before;
                                let _e919 = further;
                                let _e920 = beyond_1;
                                let _e923 = before;
                                let _e924 = earlier;
                                jump = ((_e916 - _e917) > (3f * max(abs((_e919 - _e920)), abs((_e923 - _e924)))));
                            }
                            let _e930 = jump;
                            if !(_e930) {
                                let _e932 = hi_1;
                                let _e934 = side_3;
                                let _e936 = hi_1;
                                let _e938 = across_1;
                                at_5 = ((_e934 * cos(_e932)) + (_e938 * sin(_e936)));
                                let _e941 = rayRun_1;
                                hit_1 = _e941;
                                break;
                            }
                            open_1 = false;
                            let _e942 = hi_1;
                            edge_1 = _e942;
                            let _e943 = beyond_1;
                            edgeFar = (1f / max(_e943, 0.0001f));
                            let _e946 = away_1;
                            let _e947 = rayBend;
                            let _e949 = rayArc;
                            let _e950 = hi_1;
                            let _e955 = edgeFar;
                            gap_1 = (((_e946 * _e947) / max(sin((_e949 - _e950)), 0.00001f)) - _e955);
                        }
                    }
                    let _e957 = open_1;
                    let _e958 = !(_e957);
                    phi_8926_ = _e958;
                    if _e958 {
                        let _e959 = gap_1;
                        let _e960 = angle;
                        let _e961 = edge_1;
                        let _e964 = edgeFar;
                        phi_8926_ = (_e959 < min(((0.7f * (_e960 - _e961)) * _e964), 1f));
                    }
                    let _e969 = phi_8926_;
                    if _e969 {
                        let _e970 = edge_1;
                        let _e971 = texel_1;
                        let _e974 = side_3;
                        let _e976 = edge_1;
                        let _e977 = texel_1;
                        let _e980 = across_1;
                        at_5 = ((_e974 * cos((_e970 + _e971))) + (_e980 * sin((_e976 + _e977))));
                        let _e983 = rayRun_1;
                        hit_1 = _e983;
                        break;
                    }
                    let _e984 = angle;
                    last_1 = _e984;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e985 = k_1;
                    k_1 = (_e985 + 1i);
                }
            }
            let _e987 = rayHidden;
            phi_8957_ = _e987;
            if !(_e987) {
                let _e989 = open_1;
                let _e991 = hit_1;
                phi_8957_ = (!(_e989) && (_e991 < 0f));
            }
            let _e995 = phi_8957_;
            if _e995 {
                let _e996 = (*roughness_2);
                local_11 = max(_e996, 0.5f);
            } else {
                let _e998 = (*roughness_2);
                local_11 = _e998;
            }
            let _e999 = local_11;
            coneWidth = _e999;
            let _e1000 = hit_1;
            if (_e1000 >= 0f) {
                let _e1002 = (*roughness_2);
                let _e1003 = hit_1;
                let _e1004 = area_2;
                param_67 = _e1004;
                let _e1005 = at_5;
                param_68 = _e1005;
                param_69 = 0i;
                let _e1006 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_67), (&param_68), (&param_69));
                coneWidth = min((_e1002 * sqrt(min((_e1003 * _e1006.w), 4f))), 1f);
            }
            let _e1013 = coneWidth;
            level_3 = (5f * _e1013);
            let _e1015 = level_3;
            let _e1018 = area_2;
            param_70 = _e1018;
            let _e1019 = at_5;
            param_71 = _e1019;
            param_72 = i32(floor(_e1015));
            let _e1020 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_70), (&param_71), (&param_72));
            let _e1022 = level_3;
            let _e1025 = area_2;
            param_73 = _e1025;
            let _e1026 = at_5;
            param_74 = _e1026;
            param_75 = i32(ceil(_e1022));
            let _e1027 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_73), (&param_74), (&param_75));
            let _e1029 = level_3;
            light_5 = mix(_e1020.xyz, _e1027.xyz, vec3(fract(_e1029)));
            let _e1033 = light_5;
            let _e1035 = size_1[3u];
            let _e1036 = (_e1033 * _e1035);
            let _e1041 = w;
            let _e1043 = liveSum;
            liveSum = (_e1043 + (vec4<f32>(_e1036.x, _e1036.y, _e1036.z, 1f) * _e1041));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1045 = i_2;
            i_2 = (_e1045 + 1i);
        }
    }
    let _e1047 = liveSum;
    return _e1047;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_76: vec3<f32>;
    var param_77: f32;

    let _e348 = unnamed_1.localLights[0i][2u];
    c_5 = _e348;
    let _e352 = unnamed_1.localLights[0i][3u];
    s = _e352;
    let _e353 = c_5;
    let _e355 = (*direction)[0u];
    let _e357 = s;
    let _e359 = (*direction)[2u];
    let _e363 = (*direction)[1u];
    let _e364 = s;
    let _e366 = (*direction)[0u];
    let _e368 = c_5;
    let _e370 = (*direction)[2u];
    param_76 = vec3<f32>(((_e353 * _e355) - (_e357 * _e359)), _e363, ((_e364 * _e366) + (_e368 * _e370)));
    let _e374 = (*pitch_2);
    param_77 = _e374;
    let _e375 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_76), (&param_77));
    return _e375;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e342 = (*face_1);
    let _e343 = (*layer_2);
    let _e348 = (*grid);
    let _e350 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e342 + vec2<f32>(0f, (6f + (8f * _e343)))) / _e348), 0f);
    return _e350.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_3: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e346 = (*roughness_3);
    row = (_e346 * 5f);
    let _e348 = (*face_2);
    let _e349 = row;
    let _e351 = (*layer_3);
    lo_2 = (_e348 + vec2<f32>(0f, (floor(_e349) + (8f * _e351))));
    let _e356 = (*face_2);
    let _e357 = row;
    let _e359 = (*layer_3);
    hi_2 = (_e356 + vec2<f32>(0f, (ceil(_e357) + (8f * _e359))));
    let _e364 = lo_2;
    let _e365 = (*grid_1);
    let _e367 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e364 / _e365), 0f);
    let _e369 = hi_2;
    let _e370 = (*grid_1);
    let _e372 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e369 / _e370), 0f);
    let _e374 = row;
    return mix(_e367.xyz, _e372.xyz, vec3(fract(_e374)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e349 = (*i_3);
    let _e354 = unnamed_1.reflectionData[(4i + (2i * _e349))];
    center = _e354.xyz;
    let _e356 = (*i_3);
    let _e361 = unnamed_1.reflectionData[(5i + (2i * _e356))];
    extents = _e361.xyz;
    let _e363 = center;
    let _e364 = extents;
    let _e366 = (*p_2);
    low = ((_e363 - _e364) - _e366);
    let _e368 = center;
    let _e369 = extents;
    let _e371 = (*p_2);
    high = ((_e368 + _e369) - _e371);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e373 = axis;
        if (_e373 < 3i) {
            let _e375 = axis;
            let _e377 = (*r_1)[_e375];
            if (abs(_e377) >= 0.000001f) {
                let _e380 = t;
                let _e381 = axis;
                let _e383 = low[_e381];
                let _e384 = axis;
                let _e386 = (*r_1)[_e384];
                let _e388 = axis;
                let _e390 = high[_e388];
                let _e391 = axis;
                let _e393 = (*r_1)[_e391];
                t = min(_e380, max((_e383 / _e386), (_e390 / _e393)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e397 = axis;
            axis = (_e397 + 1i);
        }
    }
    let _e399 = t;
    if (_e399 < 100000000000000000000000000000f) {
        let _e401 = (*p_2);
        let _e402 = (*r_1);
        let _e403 = t;
        let _e407 = center;
        local_12 = ((_e401 + (_e402 * max(_e403, 0f))) - _e407);
    } else {
        let _e409 = (*r_1);
        local_12 = _e409;
    }
    let _e410 = local_12;
    return _e410;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_13: f32;

    let _e346 = (*i_4);
    let _e351 = unnamed_1.reflectionData[(4i + (2i * _e346))];
    shape_1 = _e351;
    let _e352 = (*i_4);
    let _e357 = unnamed_1.reflectionData[(5i + (2i * _e352))];
    size_2 = _e357;
    let _e358 = size_2;
    let _e360 = (*p_3);
    let _e361 = shape_1;
    inside_3 = (_e358.xyz - abs((_e360 - _e361.xyz)));
    let _e367 = inside_3[0u];
    let _e369 = inside_3[1u];
    let _e371 = inside_3[2u];
    margin_1 = min(_e367, min(_e369, _e371));
    let _e374 = margin_1;
    if (_e374 <= 0f) {
        return 0f;
    }
    let _e377 = shape_1[3u];
    if (_e377 > 0f) {
        let _e379 = margin_1;
        let _e381 = shape_1[3u];
        local_13 = min((_e379 / _e381), 1f);
    } else {
        local_13 = 1f;
    }
    let _e384 = local_13;
    return _e384;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e342 = (*d_4);
    a_1 = abs(_e342);
    let _e344 = (*d_4);
    let _e347 = a_1[0u];
    let _e349 = a_1[1u];
    let _e352 = a_1[2u];
    p_4 = (_e344.xy / vec2(((_e347 + _e349) + _e352)));
    let _e357 = (*d_4)[2u];
    if (_e357 < 0f) {
        let _e359 = p_4;
        let _e365 = p_4[0u];
        let _e369 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e359.yx)) * vec2<f32>(select(-1f, 1f, (_e365 >= 0f)), select(-1f, 1f, (_e369 >= 0f))));
    }
    let _e374 = p_4;
    return ((_e374 * 0.5f) + vec2(0.5f));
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

    let _e388 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e388.xyz);
    let _e392 = count_3[0u];
    if (_e392 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e396 = unnamed_1.bakedLight[2i];
    spacing = _e396.xyz;
    let _e398 = count_3;
    last_2 = vec3<f32>((_e398 - vec3(1i)));
    let _e402 = world_1;
    let _e405 = unnamed_1.bakedLight[1i];
    let _e408 = spacing;
    cell_1 = ((_e402 - _e405.xyz) / _e408);
    let _e410 = cell_1;
    let _e412 = cell_1;
    let _e413 = last_2;
    beyond_2 = max(max(-(_e410), (_e412 - _e413)), vec3<f32>(0f, 0f, 0f));
    let _e418 = beyond_2[0u];
    let _e420 = beyond_2[1u];
    let _e422 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e418, max(_e420, _e422)))), 1f);
    let _e428 = inside_4;
    if (_e428 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e431 = spacing[0u];
    let _e433 = spacing[1u];
    let _e435 = spacing[2u];
    nearest = min(_e431, min(_e433, _e435));
    let _e438 = world_1;
    let _e439 = (*n_6);
    let _e441 = (*v_2);
    let _e445 = nearest;
    from_1 = (_e438 + ((((_e439 * 0.6f) + (_e441 * 0.4f)) * 0.25f) * _e445));
    let _e448 = cell_1;
    let _e450 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e448), vec3<f32>(0f, 0f, 0f), _e450));
    let _e453 = cell_1;
    let _e454 = low_1;
    part = clamp((_e453 - vec3<f32>(_e454)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e461 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e461) / 8i);
    let _e464 = columns_1;
    rowShift = firstLeadingBit(_e464);
    let _e466 = (*n_6);
    across_2 = vec4<f32>(1f, _e466.x, _e466.y, _e466.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e471 = i_5;
        if (_e471 < 8i) {
            let _e473 = i_5;
            let _e475 = i_5;
            let _e479 = i_5;
            corner = vec3<i32>((_e473 & 1i), ((_e475 >> u32(1i)) & 1i), (_e479 >> u32(2i)));
            let _e483 = part;
            let _e486 = part;
            let _e487 = corner;
            share = mix((vec3(1f) - _e483), _e486, vec3<f32>(_e487));
            let _e491 = share[0u];
            let _e493 = share[1u];
            let _e496 = share[2u];
            weight = ((_e491 * _e493) * _e496);
            let _e498 = weight;
            if (_e498 < 0.0001f) {
                continue;
            }
            let _e500 = low_1;
            let _e501 = corner;
            let _e503 = count_3;
            at_6 = min((_e500 + _e501), (_e503 - vec3(1i)));
            let _e508 = at_6[2u];
            let _e510 = count_3[1u];
            let _e513 = at_6[1u];
            let _e516 = count_3[0u];
            let _e519 = at_6[0u];
            index_1 = ((((_e508 * _e510) + _e513) * _e516) + _e519);
            let _e521 = index_1;
            let _e522 = columns_1;
            x_2 = ((_e521 & (_e522 - 1i)) * 8i);
            let _e529 = unnamed_1.bakedLight[1i][3u];
            let _e531 = index_1;
            let _e532 = rowShift;
            y_2 = (i32(_e529) + ((_e531 >> u32(_e532)) * 9i));
            let _e539 = unnamed_1.bakedLight[1i];
            let _e541 = at_6;
            let _e543 = spacing;
            probe = (_e539.xyz + (vec3<f32>(_e541) * _e543));
            let _e546 = probe;
            let _e547 = world_1;
            param_78 = (_e546 - _e547);
            let _e549 = (*n_6);
            param_79 = _e549;
            let _e550 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_78), (&param_79));
            let _e551 = (*n_6);
            facing = ((0.5f * dot(_e550, _e551)) + 0.5f);
            let _e555 = facing;
            let _e556 = facing;
            let _e559 = weight;
            weight = (_e559 * ((_e555 * _e556) + 0.05f));
            let _e561 = from_1;
            let _e562 = probe;
            away_2 = (_e561 - _e562);
            let _e564 = away_2;
            range = length(_e564);
            let _e566 = x_2;
            let _e568 = y_2;
            let _e574 = away_2;
            param_80 = _e574;
            let _e575 = (*n_6);
            param_81 = _e575;
            let _e576 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_80), (&param_81));
            param_82 = _e576;
            let _e577 = octahedral_u0028_vf3_u003b((&param_82));
            tile = ((vec2<f32>(f32(_e566), f32((_e568 + 1i))) + vec2(1f)) + (_e577 * 6f));
            let _e582 = unnamed_1.bakedLight[0i];
            let _e584 = tile;
            let _e586 = textureDimensions(environmentMapTexture, 0i);
            let _e590 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e582.xy + _e584) / vec2<f32>(vec2<i32>(_e586))), 0f);
            moments = _e590.xy;
            let _e592 = range;
            let _e594 = moments[0u];
            if (_e592 > _e594) {
                let _e597 = moments[1u];
                let _e599 = moments[0u];
                let _e601 = moments[0u];
                variance = abs((_e597 - (_e599 * _e601)));
                let _e605 = range;
                let _e607 = moments[0u];
                past = (_e605 - _e607);
                let _e609 = variance;
                let _e610 = variance;
                let _e611 = past;
                let _e612 = past;
                seen = (_e609 / max((_e610 + (_e611 * _e612)), 0.00000001f));
                let _e617 = seen;
                let _e618 = seen;
                let _e620 = seen;
                let _e623 = weight;
                weight = (_e623 * max(((_e617 * _e618) * _e620), 0.0001f));
            }
            let _e626 = moments[0u];
            if (_e626 == 0f) {
                let _e628 = x_2;
                param_83 = (_e628 + 3i);
                let _e630 = y_2;
                param_84 = _e630;
                let _e631 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
                if (_e631.x < 0.5f) {
                    let _e634 = weight;
                    weight = (_e634 * 0.001f);
                }
            }
            let _e636 = weight;
            let _e637 = x_2;
            param_85 = _e637;
            let _e638 = y_2;
            param_86 = _e638;
            let _e639 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_85), (&param_86));
            let _e640 = across_2;
            let _e642 = x_2;
            param_87 = (_e642 + 1i);
            let _e644 = y_2;
            param_88 = _e644;
            let _e645 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_87), (&param_88));
            let _e646 = across_2;
            let _e648 = x_2;
            param_89 = (_e648 + 2i);
            let _e650 = y_2;
            param_90 = _e650;
            let _e651 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_89), (&param_90));
            let _e652 = across_2;
            let _e657 = light_6;
            light_6 = (_e657 + (max(vec3<f32>(dot(_e639, _e640), dot(_e645, _e646), dot(_e651, _e652)), vec3<f32>(0f, 0f, 0f)) * _e636));
            let _e659 = weight;
            let _e660 = total;
            total = (_e660 + _e659);
            continue;
        } else {
            break;
        }
        continuing {
            let _e662 = i_5;
            i_5 = (_e662 + 1i);
        }
    }
    let _e664 = light_6;
    let _e665 = total;
    let _e668 = (_e664 / vec3(max(_e665, 0.000000000001f)));
    let _e669 = inside_4;
    return vec4<f32>(_e668.x, _e668.y, _e668.z, _e669);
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

    let _e353 = lightmapCoord_1[2u];
    chart = i32((_e353 + 0.5f));
    let _e359 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e359);
    let _e361 = chart;
    let _e362 = width;
    let _e373 = unnamed_1.bakedLight[2i][3u];
    let _e375 = chart;
    let _e376 = width;
    param_91 = (_e361 - (i32(floor((f32(_e361) / f32(_e362)))) * _e362));
    param_92 = (i32(_e373) + (_e375 / _e376));
    let _e379 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_91), (&param_92));
    place = _e379;
    let _e382 = unnamed_1.bakedLight[0i];
    let _e384 = place;
    let _e389 = lightmapCoord_1;
    let _e392 = place;
    at_7 = (((_e382.xy + _e384.xy) + vec2(0.5f)) + (clamp(_e389.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e392.zw - vec2(1f))));
    let _e398 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e398));
    let _e401 = at_7;
    let _e402 = size_3;
    let _e404 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e401 / _e402), 0f);
    light_7 = _e404.xyz;
    let _e406 = at_7;
    let _e410 = unnamed_1.bakedLight[0i][3u];
    let _e413 = size_3;
    let _e415 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e406 + vec2<f32>(0f, _e410)) / _e413), 0f);
    from_2 = _e415.xyz;
    let _e417 = from_2;
    let _e418 = surfaceNormal_1;
    param_93 = _e418;
    let _e419 = (*n_7);
    param_94 = _e419;
    let _e420 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_93), (&param_94));
    flatLight = (1f + max(dot(_e417, _e420), 0f));
    let _e424 = light_7;
    let _e425 = from_2;
    let _e426 = (*n_7);
    let _e429 = flatLight;
    return (_e424 * clamp(((1f + dot(_e425, _e426)) / _e429), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var phi_8104_: bool;

    phi_8104_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e349 = unnamed_1.bakedLight[0i][2u];
        phi_8104_ = (_e349 < 0.5f);
    }
    let _e352 = phi_8104_;
    if _e352 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e355 = unnamed_1.skyLight[1i];
    let _e356 = _e355.xyz;
    let _e362 = lightmapCoord_1[2u];
    if (_e362 > -0.5f) {
        let _e364 = (*n_8);
        param_95 = _e364;
        let _e365 = lightmapLight_u0028_vf3_u003b((&param_95));
        local_14 = vec4<f32>(_e365.x, _e365.y, _e365.z, 1f);
    } else {
        let _e370 = (*n_8);
        param_96 = _e370;
        let _e371 = (*v_3);
        param_97 = _e371;
        let _e372 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
        local_14 = _e372;
    }
    let _e373 = local_14;
    return (vec4<f32>(_e356.x, _e356.y, _e356.z, 1f) * _e373);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7580_: bool;

    phi_7580_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e343 = unnamed_1.reflectionData[3i][0u];
        phi_7580_ = (_e343 < 0.5f);
    }
    let _e346 = phi_7580_;
    if _e346 {
        return 1f;
    }
    let _e347 = gl_FragCoord_1;
    let _e350 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e347.xy), 0i);
    return _e350.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e341 = (*ndc_1);
    uv_3 = ((_e341.xy * 0.5f) + vec2(0.5f));
    let _e347 = uv_3[1u];
    uv_3[1u] = (1f - _e347);
    let _e350 = uv_3;
    return _e350;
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
    var phi_6957_: bool;
    var phi_6964_: bool;
    var phi_6972_: bool;
    var phi_6979_: bool;
    var phi_7136_: bool;
    var phi_7157_: bool;

    let _e398 = unnamed_1.reflectionData[0i];
    settings = _e398;
    let _e401 = unnamed_1.reflectionData[1i];
    history = _e401;
    phi_6957_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e406 = unnamed_1.reflectionData[3i][1u];
        phi_6957_ = (_e406 < 0.5f);
    }
    let _e409 = phi_6957_;
    phi_6964_ = _e409;
    if !(_e409) {
        let _e412 = history[2u];
        phi_6964_ = (_e412 < 0.5f);
    }
    let _e415 = phi_6964_;
    phi_6972_ = _e415;
    if !(_e415) {
        let _e417 = (*roughness_4);
        let _e419 = history[0u];
        phi_6972_ = (_e417 >= _e419);
    }
    let _e422 = phi_6972_;
    phi_6979_ = _e422;
    if !(_e422) {
        let _e425 = settings[0u];
        phi_6979_ = (_e425 <= 0f);
    }
    let _e428 = phi_6979_;
    if _e428 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e429 = (*v_4);
    let _e431 = (*n_9);
    r_2 = reflect(-(_e429), _e431);
    let _e434 = history[0u];
    let _e437 = history[0u];
    let _e438 = (*roughness_4);
    let _e441 = r_2;
    let _e442 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e434), _e437, _e438)) * (1f - smoothstep(0.55f, 0.9f, dot(_e441, _e442))));
    let _e447 = fade;
    if (_e447 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e450 = settings[1u];
    reach_2 = _e450;
    let _e452 = settings[3u];
    thickness = _e452;
    let _e454 = settings[2u];
    steps = i32(_e454);
    let _e457 = unnamed.camera;
    let _e459 = world_1;
    eyeDistance_1 = distance(_e457.xyz, _e459);
    let _e461 = world_1;
    let _e462 = (*n_9);
    let _e463 = eyeDistance_1;
    start_1 = (_e461 + (_e462 * max(0.01f, (0.002f * _e463))));
    let _e470 = unnamed_1.reflectionMatrices[0i];
    let _e471 = start_1;
    origin = (_e470 * vec4<f32>(_e471.x, _e471.y, _e471.z, 1f));
    let _e479 = unnamed_1.reflectionMatrices[0i];
    let _e480 = r_2;
    along = (_e479 * vec4<f32>(_e480.x, _e480.y, _e480.z, 0f));
    let _e487 = history[1u];
    if (_e487 < 0f) {
        local_15 = 0f;
    } else {
        let _e489 = gl_FragCoord_1;
        let _e492 = history[1u];
        local_15 = fract((52.982918f * fract(dot((_e489.xy + vec2((5.588238f * _e492))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e500 = local_15;
    early = _e500;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e501 = k_2;
        if (_e501 <= 64i) {
            let _e503 = k_2;
            let _e504 = steps;
            if (_e503 > _e504) {
                break;
            }
            let _e506 = k_2;
            let _e508 = early;
            let _e510 = steps;
            f_1 = ((f32(_e506) - _e508) / f32(_e510));
            let _e513 = reach_2;
            let _e514 = f_1;
            let _e516 = f_1;
            t_1 = ((_e513 * _e514) * _e516);
            let _e518 = origin;
            let _e519 = along;
            let _e520 = t_1;
            clip = (_e518 + (_e519 * _e520));
            let _e524 = clip[3u];
            if (_e524 <= 0f) {
                break;
            }
            let _e526 = clip;
            let _e529 = clip[3u];
            ndc_2 = (_e526.xyz / vec3(_e529));
            let _e532 = ndc_2;
            let _e536 = any((abs(_e532.xy) > vec2<f32>(1f, 1f)));
            phi_7136_ = _e536;
            if !(_e536) {
                let _e539 = ndc_2[2u];
                phi_7136_ = (_e539 < 0f);
            }
            let _e542 = phi_7136_;
            if _e542 {
                break;
            }
            let _e543 = ndc_2;
            param_98 = _e543;
            let _e544 = historyUV_u0028_vf3_u003b((&param_98));
            let _e545 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e544, 0f);
            d_5 = _e545.x;
            let _e547 = d_5;
            let _e548 = (_e547 > 0f);
            phi_7157_ = _e548;
            if _e548 {
                let _e549 = d_5;
                let _e551 = ndc_2[2u];
                phi_7157_ = (_e549 > _e551);
            }
            let _e554 = phi_7157_;
            if _e554 {
                let _e557 = unnamed_1.reflectionMatrices[1i];
                let _e558 = ndc_2;
                let _e559 = _e558.xy;
                let _e560 = d_5;
                h_1 = (_e557 * vec4<f32>(_e559.x, _e559.y, _e560, 1f));
                let _e566 = unnamed.camera;
                let _e568 = start_1;
                let _e569 = r_2;
                let _e570 = t_1;
                let _e575 = unnamed.camera;
                let _e577 = h_1;
                let _e580 = h_1[3u];
                gap_2 = (distance(_e566.xyz, (_e568 + (_e569 * _e570))) - distance(_e575.xyz, (_e577.xyz / vec3(_e580))));
                let _e585 = gap_2;
                let _e586 = thickness;
                let _e587 = t_1;
                let _e588 = last_3;
                if (_e585 < (_e586 + (_e587 - _e588))) {
                    let _e592 = t_1;
                    found = _e592;
                    break;
                }
            }
            let _e593 = t_1;
            last_3 = _e593;
            continue;
        } else {
            break;
        }
        continuing {
            let _e594 = k_2;
            k_2 = (_e594 + 1i);
        }
    }
    let _e596 = found;
    if (_e596 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e598 = last_3;
    lo_3 = _e598;
    let _e599 = found;
    hi_3 = _e599;
    k_3 = 0i;
    loop {
        let _e600 = k_3;
        if (_e600 < 6i) {
            let _e602 = lo_3;
            let _e603 = hi_3;
            mid_1 = (0.5f * (_e602 + _e603));
            let _e606 = origin;
            let _e607 = along;
            let _e608 = mid_1;
            clip_1 = (_e606 + (_e607 * _e608));
            let _e611 = clip_1;
            let _e614 = clip_1[3u];
            ndc_3 = (_e611.xyz / vec3(_e614));
            let _e617 = ndc_3;
            param_99 = _e617;
            let _e618 = historyUV_u0028_vf3_u003b((&param_99));
            let _e619 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e618, 0f);
            d_6 = _e619.x;
            let _e621 = d_6;
            let _e623 = ndc_3[2u];
            if (_e621 > _e623) {
                let _e625 = mid_1;
                hi_3 = _e625;
            } else {
                let _e626 = mid_1;
                lo_3 = _e626;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e627 = k_3;
            k_3 = (_e627 + 1i);
        }
    }
    let _e629 = origin;
    let _e630 = along;
    let _e631 = hi_3;
    clip_2 = (_e629 + (_e630 * _e631));
    let _e634 = clip_2;
    let _e637 = clip_2[3u];
    ndc_4 = (_e634.xyz / vec3(_e637));
    let _e640 = ndc_4;
    param_100 = _e640;
    let _e641 = historyUV_u0028_vf3_u003b((&param_100));
    uv_4 = _e641;
    let _e642 = uv_4;
    let _e643 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e642, 0f);
    d_7 = _e643.x;
    let _e645 = d_7;
    if (_e645 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e649 = unnamed_1.reflectionMatrices[1i];
    let _e650 = ndc_4;
    let _e651 = _e650.xy;
    let _e652 = d_7;
    h_2 = (_e649 * vec4<f32>(_e651.x, _e651.y, _e652, 1f));
    let _e657 = h_2;
    let _e660 = h_2[3u];
    hit_2 = (_e657.xyz / vec3(_e660));
    let _e665 = unnamed_1.reflectionMatrices[2i];
    let _e666 = hit_2;
    before_1 = (_e665 * vec4<f32>(_e666.x, _e666.y, _e666.z, 1f));
    let _e673 = before_1[3u];
    if (_e673 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e675 = before_1;
    let _e678 = before_1[3u];
    previous = (_e675.xyz / vec3(_e678));
    let _e681 = previous;
    if any((abs(_e681.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e686 = previous;
    param_101 = _e686;
    let _e687 = historyUV_u0028_vf3_u003b((&param_101));
    back = _e687;
    let _e688 = back;
    let _e689 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e688, 0f);
    pd = _e689.x;
    let _e691 = pd;
    if (_e691 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e695 = unnamed_1.reflectionMatrices[3i];
    let _e696 = previous;
    let _e697 = _e696.xy;
    let _e698 = pd;
    ph = (_e695 * vec4<f32>(_e697.x, _e697.y, _e698, 1f));
    let _e703 = thickness;
    let _e706 = unnamed.camera;
    let _e708 = hit_2;
    tolerance = max((0.5f * _e703), (0.02f * distance(_e706.xyz, _e708)));
    let _e712 = ph;
    let _e715 = ph[3u];
    let _e718 = hit_2;
    let _e720 = tolerance;
    if (distance((_e712.xyz / vec3(_e715)), _e718) > _e720) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e722 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e722));
    let _e725 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e725));
    let _e730 = back;
    let _e731 = size_4;
    let _e734 = limit_1;
    let _e736 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e730, (vec2(0.5f) / _e731), _e734), 0f);
    c_6 = _e736.xyz;
    let _e738 = (*roughness_4);
    let _e739 = (*roughness_4);
    let _e741 = hi_3;
    let _e744 = unnamed.camera;
    let _e746 = hit_2;
    spread_1 = min((((_e738 * _e739) * _e741) / max(distance(_e744.xyz, _e746), 0.1f)), 0.05f);
    let _e751 = spread_1;
    let _e753 = size_4[1u];
    if ((_e751 * _e753) >= 1f) {
        let _e756 = spread_1;
        let _e758 = size_4[1u];
        let _e761 = size_4[0u];
        let _e763 = spread_1;
        o = vec2<f32>(((_e756 * _e758) / _e761), _e763);
        let _e765 = back;
        let _e766 = o;
        let _e768 = size_4;
        let _e771 = limit_1;
        let _e773 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e765 + _e766), (vec2(0.5f) / _e768), _e771), 0f);
        let _e775 = c_6;
        c_6 = (_e775 + _e773.xyz);
        let _e777 = back;
        let _e778 = o;
        let _e780 = size_4;
        let _e783 = limit_1;
        let _e785 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e777 - _e778), (vec2(0.5f) / _e780), _e783), 0f);
        let _e787 = c_6;
        c_6 = (_e787 + _e785.xyz);
        let _e789 = back;
        let _e791 = o[0u];
        let _e793 = o[1u];
        let _e797 = size_4;
        let _e800 = limit_1;
        let _e802 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e789 + vec2<f32>(_e791, -(_e793))), (vec2(0.5f) / _e797), _e800), 0f);
        let _e804 = c_6;
        c_6 = (_e804 + _e802.xyz);
        let _e806 = back;
        let _e808 = o[0u];
        let _e811 = o[1u];
        let _e814 = size_4;
        let _e817 = limit_1;
        let _e819 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e806 + vec2<f32>(-(_e808), _e811)), (vec2(0.5f) / _e814), _e817), 0f);
        let _e821 = c_6;
        c_6 = (_e821 + _e819.xyz);
        let _e823 = c_6;
        c_6 = (_e823 * 0.2f);
    }
    let _e826 = surfaceMode[1u];
    if (_e826 < 0.5f) {
        let _e828 = c_6;
        param_102 = _e828;
        let _e829 = srgbToLinear_u0028_vf3_u003b((&param_102));
        c_6 = _e829;
    }
    let _e832 = unnamed.sun[3u];
    let _e834 = c_6;
    c_6 = (_e834 / vec3(max(_e832, 0.000001f)));
    let _e837 = uv_4;
    let _e838 = uv_4;
    let _e842 = back;
    let _e843 = back;
    edge_2 = min(min(_e837, (vec2(1f) - _e838)), min(_e842, (vec2(1f) - _e843)));
    let _e848 = fade;
    let _e850 = edge_2[0u];
    let _e852 = edge_2[1u];
    confidence = (_e848 * smoothstep(0f, 0.06f, min(_e850, _e852)));
    let _e856 = hi_3;
    let _e857 = reach_2;
    let _e861 = confidence;
    confidence = (_e861 * (1f - smoothstep(0.75f, 1f, (_e856 / _e857))));
    let _e863 = c_6;
    let _e864 = max(_e863, vec3<f32>(0f, 0f, 0f));
    let _e865 = confidence;
    let _e867 = settings[0u];
    return vec4<f32>(_e864.x, _e864.y, _e864.z, (_e865 * _e867));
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

    let _e413 = unnamed_1.localLights[0i][1u];
    intensity = _e413;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e414 = (*n_10);
    param_103 = _e414;
    let _e415 = (*v_5);
    param_104 = _e415;
    let _e416 = (*roughness_5);
    param_105 = _e416;
    let _e417 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_103), (&param_104), (&param_105));
    traced = _e417;
    let _e418 = screenOcclusion_u0028_();
    let _e419 = (*ao_1);
    (*ao_1) = (_e419 * _e418);
    let _e421 = (*n_10);
    param_106 = _e421;
    let _e422 = (*v_5);
    param_107 = _e422;
    let _e423 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    baked = _e423;
    let _e424 = intensity;
    if (_e424 < 0f) {
        let _e426 = baked;
        let _e429 = baked[3u];
        let _e432 = (*base_2);
        let _e434 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e426.xyz, vec3(_e429)) * _e432) * (1f - _e434));
        let _e438 = traced[3u];
        if (_e438 > 0f) {
            let _e440 = (*n_10);
            let _e441 = (*v_5);
            nv = clamp(dot(_e440, _e441), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e444 = (*roughness_5);
            let _e445 = c0_;
            let _e447 = c1_;
            q_1 = ((_e445 * _e444) + _e447);
            let _e450 = q_1[0u];
            let _e452 = q_1[0u];
            let _e454 = nv;
            let _e459 = q_1[0u];
            let _e462 = q_1[1u];
            a004_ = ((min((_e450 * _e452), exp2((-9.28f * _e454))) * _e459) + _e462);
            let _e464 = a004_;
            let _e466 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e464) + _e466.zw);
            let _e469 = traced;
            let _e472 = traced[3u];
            let _e474 = (*base_2);
            let _e475 = (*metallic_1);
            let _e479 = ab[0u];
            let _e482 = ab[1u];
            let _e483 = (*metallic_1);
            let _e489 = (*ao_1);
            (*reflection_1) = (((_e469.xyz * _e472) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e474, vec3(_e475)) * _e479) + vec3((_e482 * mix(1f, 1f, _e483))))) * _e489);
        }
        let _e491 = ambient;
        let _e492 = (*ao_1);
        let _e494 = (*reflection_1);
        return ((_e491 * _e492) + _e494);
    }
    let _e499 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e499, 1f);
    let _e501 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e501));
    let _e504 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e504).x) / 6f);
    let _e512 = unnamed_1.bakedLight[3i][3u];
    if (_e512 > 0f) {
        let _e517 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e517;
        let _e518 = textureDimensions(environmentMapTexture, 0i);
        let _e521 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e518)) / vec2(_e521));
    }
    let _e524 = (*v_5);
    let _e526 = (*n_10);
    r_3 = reflect(-(_e524), _e526);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e531 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e531);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e533 = i_6;
        if (_e533 < 4i) {
            let _e535 = i_6;
            let _e536 = probes;
            let _e538 = rest;
            if ((_e535 >= _e536) || (_e538 <= 0f)) {
                break;
            }
            let _e541 = i_6;
            param_108 = _e541;
            let _e542 = world_1;
            param_109 = _e542;
            let _e543 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_108), (&param_109));
            let _e544 = rest;
            w_1 = min(_e543, _e544);
            let _e546 = w_1;
            if (_e546 <= 0f) {
                continue;
            }
            let _e548 = w_1;
            let _e549 = i_6;
            let _e555 = unnamed_1.reflectionData[(5i + (2i * _e549))][3u];
            scale = (_e548 * _e555);
            let _e557 = scale;
            let _e558 = i_6;
            param_110 = _e558;
            let _e559 = world_1;
            param_111 = _e559;
            let _e560 = r_3;
            param_112 = _e560;
            let _e561 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112));
            param_113 = _e561;
            let _e562 = pitch_3;
            param_114 = _e562;
            let _e563 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_113), (&param_114));
            let _e564 = i_6;
            param_115 = _e563;
            param_116 = f32((_e564 + 1i));
            let _e567 = (*roughness_5);
            param_117 = _e567;
            let _e568 = grid_2;
            param_118 = _e568;
            let _e569 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_115), (&param_116), (&param_117), (&param_118));
            let _e571 = prefiltered;
            prefiltered = (_e571 + (_e569 * _e557));
            let _e573 = scale;
            let _e574 = (*n_10);
            param_119 = _e574;
            let _e575 = pitch_3;
            param_120 = _e575;
            let _e576 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_119), (&param_120));
            let _e577 = i_6;
            param_121 = _e576;
            param_122 = f32((_e577 + 1i));
            let _e580 = grid_2;
            param_123 = _e580;
            let _e581 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_121), (&param_122), (&param_123));
            let _e583 = irradianceOverPi;
            irradianceOverPi = (_e583 + (_e581 * _e573));
            let _e585 = w_1;
            let _e586 = rest;
            rest = (_e586 - _e585);
            continue;
        } else {
            break;
        }
        continuing {
            let _e588 = i_6;
            i_6 = (_e588 + 1i);
        }
    }
    let _e590 = rest;
    if (_e590 > 0f) {
        let _e592 = rest;
        let _e593 = intensity;
        let _e598 = unnamed_1.hazeColors[0i][3u];
        let _e601 = r_3;
        param_124 = _e601;
        let _e602 = pitch_3;
        param_125 = _e602;
        let _e603 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_124), (&param_125));
        param_126 = _e603;
        param_127 = 0f;
        let _e604 = (*roughness_5);
        param_128 = _e604;
        let _e605 = grid_2;
        param_129 = _e605;
        let _e606 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_126), (&param_127), (&param_128), (&param_129));
        let _e608 = prefiltered;
        prefiltered = (_e608 + (_e606 * ((_e592 * _e593) * (1f - _e598))));
        let _e610 = rest;
        let _e611 = intensity;
        let _e613 = (*n_10);
        param_130 = _e613;
        let _e614 = pitch_3;
        param_131 = _e614;
        let _e615 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_130), (&param_131));
        param_132 = _e615;
        param_133 = 0f;
        let _e616 = grid_2;
        param_134 = _e616;
        let _e617 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_132), (&param_133), (&param_134));
        let _e619 = irradianceOverPi;
        irradianceOverPi = (_e619 + (_e617 * (_e610 * _e611)));
    }
    let _e622 = baked[3u];
    if (_e622 > 0f) {
        let _e624 = baked;
        let _e627 = irradianceOverPi;
        dark = min(1f, (dot(_e624.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e627, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e632 = dark;
        let _e634 = baked[3u];
        let _e636 = prefiltered;
        prefiltered = (_e636 * mix(1f, _e632, _e634));
        let _e638 = irradianceOverPi;
        let _e639 = baked;
        let _e642 = baked[3u];
        irradianceOverPi = mix(_e638, _e639.xyz, vec3(_e642));
    }
    let _e645 = (*n_10);
    param_135 = _e645;
    let _e646 = r_3;
    param_136 = _e646;
    let _e647 = (*roughness_5);
    param_137 = _e647;
    let _e648 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_135), (&param_136), (&param_137));
    liveLight = _e648;
    let _e649 = mirrorShare;
    let _e652 = traced[3u];
    traced[3u] = (_e652 * (1f - _e649));
    let _e655 = prefiltered;
    let _e657 = liveLight[3u];
    let _e660 = liveLight;
    let _e663 = traced;
    let _e666 = traced[3u];
    prefiltered = mix(((_e655 * (1f - _e657)) + _e660.xyz), _e663.xyz, vec3(_e666));
    let _e669 = (*n_10);
    let _e670 = (*v_5);
    let _e673 = (*roughness_5);
    param_138 = vec2<f32>(clamp(dot(_e669, _e670), 0f, 1f), _e673);
    let _e675 = pitch_3;
    param_139 = _e675;
    let _e676 = innerTile_u0028_vf2_u003b_f1_u003b((&param_138), (&param_139));
    lut = _e676;
    let _e677 = lut;
    let _e679 = grid_2;
    let _e681 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e677 + vec2<f32>(0f, 7f)) / _e679), 0f);
    ab_1 = _e681.xy;
    let _e683 = (*base_2);
    let _e684 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e683, vec3(_e684));
    let _e687 = f0_;
    let _e689 = ab_1[0u];
    let _e692 = ab_1[1u];
    let _e693 = (*metallic_1);
    f_2 = ((_e687 * _e689) + vec3((_e692 * mix(1f, 1f, _e693))));
    let _e698 = (*ao_1);
    let _e699 = prefiltered;
    let _e701 = f_2;
    (*reflection_1) = ((_e699 * _e698) * _e701);
    let _e703 = (*reflection_1);
    let _e704 = (*ao_1);
    let _e705 = irradianceOverPi;
    let _e707 = (*base_2);
    let _e709 = (*metallic_1);
    let _e712 = f_2;
    return (_e703 + ((((_e705 * _e704) * _e707) * (1f - _e709)) * (vec3(1f) - _e712)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e346 = (*areaShare);
    (*areaShare) = clamp(_e346, 0.000001f, 0.9999f);
    let _e348 = (*upright);
    let _e349 = (*upright);
    let _e351 = (*areaShare);
    if ((_e348 * _e349) > _e351) {
        let _e353 = (*upright);
        return max(_e353, 0f);
    }
    let _e355 = (*upright);
    let _e356 = (*upright);
    areaSlope = sqrt(max((1f - (_e355 * _e356)), 0.000001f));
    let _e361 = (*areaShare);
    areaCot = sqrt(((1f / _e361) - 1f));
    let _e365 = areaCot;
    let _e367 = (*upright);
    let _e369 = areaSlope;
    areaCut = clamp(((-(_e365) * _e367) / _e369), -1f, 1f);
    let _e372 = areaSlope;
    let _e373 = areaCut;
    let _e374 = areaCut;
    areaChord = (_e372 * sqrt((1f - (_e373 * _e374))));
    let _e379 = (*upright);
    let _e380 = areaCut;
    let _e383 = areaCot;
    let _e384 = areaChord;
    let _e387 = (*areaShare);
    let _e389 = areaChord;
    let _e390 = areaCot;
    areaSum = ((((_e379 * acos(_e380)) - (_e383 * _e384)) * _e387) + atan2(_e389, _e390));
    let _e393 = areaSum;
    let _e394 = (*areaShare);
    return max(0f, (_e393 / (3.1415927f * _e394)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_16: f32;

    let _e344 = (*a_2);
    let _e345 = (*b_1);
    areaPerp = cross(_e344, _e345);
    let _e347 = areaPerp;
    areaSine = length(_e347);
    let _e349 = areaPerp;
    let _e350 = areaSine;
    if (_e350 > 0.0001f) {
        let _e352 = areaSine;
        let _e353 = (*a_2);
        let _e354 = (*b_1);
        let _e357 = areaSine;
        local_16 = (atan2(_e352, dot(_e353, _e354)) / _e357);
    } else {
        local_16 = 1f;
    }
    let _e359 = local_16;
    return (_e349 * _e359);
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

    let _e356 = (*areaCenter);
    let _e357 = (*areaSide);
    let _e359 = (*areaRise);
    a_3 = normalize(((_e356 - _e357) - _e359));
    let _e362 = (*areaCenter);
    let _e363 = (*areaSide);
    let _e365 = (*areaRise);
    b_2 = normalize(((_e362 + _e363) - _e365));
    let _e368 = (*areaCenter);
    let _e369 = (*areaSide);
    let _e371 = (*areaRise);
    c_7 = normalize(((_e368 + _e369) + _e371));
    let _e374 = (*areaCenter);
    let _e375 = (*areaSide);
    let _e377 = (*areaRise);
    d_8 = normalize(((_e374 - _e375) + _e377));
    let _e380 = a_3;
    param_140 = _e380;
    let _e381 = b_2;
    param_141 = _e381;
    let _e382 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    let _e383 = b_2;
    param_142 = _e383;
    let _e384 = c_7;
    param_143 = _e384;
    let _e385 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_142), (&param_143));
    let _e387 = c_7;
    param_144 = _e387;
    let _e388 = d_8;
    param_145 = _e388;
    let _e389 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    let _e391 = d_8;
    param_146 = _e391;
    let _e392 = a_3;
    param_147 = _e392;
    let _e393 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
    total_1 = ((((_e382 + _e385) + _e389) + _e393) * 0.5f);
    let _e396 = total_1;
    let _e397 = (*areaCenter);
    if (dot(_e396, _e397) < 0f) {
        let _e400 = total_1;
        local_17 = -(_e400);
    } else {
        let _e402 = total_1;
        local_17 = _e402;
    }
    let _e403 = local_17;
    return _e403;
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

    let _e392 = (*v_6);
    let _e394 = (*n_11);
    areaMirror = reflect(-(_e392), _e394);
    let _e396 = areaMirror;
    let _e397 = (*areaFacing);
    slant_1 = dot(_e396, _e397);
    let _e399 = (*areaCenter_1);
    let _e400 = (*areaFacing);
    areaAhead = dot(_e399, _e400);
    let _e402 = slant_1;
    if (_e402 < -0.0001f) {
        let _e404 = areaAhead;
        let _e405 = slant_1;
        local_18 = (_e404 / _e405);
    } else {
        let _e407 = (*areaCenter_1);
        local_18 = (10000f * length(_e407));
    }
    let _e410 = local_18;
    reach_3 = _e410;
    let _e411 = areaMirror;
    let _e412 = reach_3;
    let _e414 = (*areaCenter_1);
    areaPoint = ((_e411 * _e412) - _e414);
    let _e416 = (*areaCenter_1);
    let _e417 = (*areaSide_1);
    let _e418 = areaPoint;
    let _e419 = (*areaSide_1);
    let _e421 = (*areaSide_1);
    let _e422 = (*areaSide_1);
    let _e428 = (*areaRise_1);
    let _e429 = areaPoint;
    let _e430 = (*areaRise_1);
    let _e432 = (*areaRise_1);
    let _e433 = (*areaRise_1);
    nearest_1 = ((_e416 + (_e417 * clamp((dot(_e418, _e419) / dot(_e421, _e422)), -1f, 1f))) + (_e428 * clamp((dot(_e429, _e430) / dot(_e432, _e433)), -1f, 1f)));
    let _e439 = nearest_1;
    l = normalize(_e439);
    let _e441 = (*v_6);
    let _e442 = l;
    param_148 = (_e441 + _e442);
    let _e444 = (*n_11);
    param_149 = _e444;
    let _e445 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    h_3 = _e445;
    let _e446 = (*n_11);
    let _e447 = l;
    nl = clamp(dot(_e446, _e447), 0f, 1f);
    let _e450 = (*n_11);
    let _e451 = (*v_6);
    nv_1 = clamp(dot(_e450, _e451), 0f, 1f);
    let _e454 = (*n_11);
    let _e455 = h_3;
    nh = clamp(dot(_e454, _e455), 0f, 1f);
    let _e458 = (*v_6);
    let _e459 = h_3;
    vh = clamp(dot(_e458, _e459), 0f, 1f);
    let _e462 = (*roughness_6);
    let _e463 = (*roughness_6);
    let _e465 = (*roughness_6);
    let _e467 = (*roughness_6);
    a2_ = (((_e462 * _e463) * _e465) * _e467);
    let _e469 = nh;
    let _e470 = nh;
    let _e473 = a2_;
    let _e474 = nh;
    let _e476 = nh;
    f_3 = ((1f - (_e469 * _e470)) + ((_e473 * _e474) * _e476));
    let _e479 = nl;
    let _e480 = nv_1;
    let _e481 = nv_1;
    let _e483 = a2_;
    let _e486 = a2_;
    let _e490 = nv_1;
    let _e491 = nl;
    let _e492 = nl;
    let _e494 = a2_;
    let _e497 = a2_;
    smith = ((_e479 * sqrt((((_e480 * _e481) * (1f - _e483)) + _e486))) + (_e490 * sqrt((((_e491 * _e492) * (1f - _e494)) + _e497))));
    let _e502 = smith;
    if (_e502 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e504 = a2_;
    let _e505 = f_3;
    let _e507 = f_3;
    let _e510 = smith;
    let _e513 = nl;
    areaLobe = (((_e504 / ((3.1415927f * _e505) * _e507)) * (0.5f / _e510)) * _e513);
    let _e515 = areaLobe;
    let _e516 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e515 * _e516), 50f))));
    let _e522 = (*roughness_6);
    areaRough = smoothstep(0.65f, 0.9f, _e522);
    let _e524 = areaRough;
    if (_e524 < 1f) {
        let _e526 = (*v_6);
        let _e527 = (*n_11);
        let _e530 = (*n_11)[0u];
        if (abs(_e530) < 0.9f) {
            let _e533 = (*n_11);
            local_19 = normalize(cross(_e533, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e536 = (*n_11);
            local_19 = normalize(cross(_e536, vec3<f32>(0f, 1f, 0f)));
        }
        param_150 = cross(_e526, _e527);
        let _e539 = local_19;
        param_151 = _e539;
        let _e540 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
        areaAcross = _e540;
        let _e541 = (*roughness_6);
        let _e543 = (*roughness_6);
        areaWide = ((2f * _e541) * _e543);
        let _e545 = areaWide;
        let _e546 = nv_1;
        areaNarrow = (_e545 * max(_e546, 0.05f));
        let _e549 = areaAcross;
        let _e550 = areaWide;
        let _e552 = (_e549 / vec3(_e550));
        let _e553 = areaAcross;
        let _e554 = areaMirror;
        let _e556 = areaNarrow;
        let _e558 = (cross(_e553, _e554) / vec3(_e556));
        let _e559 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e552.x, _e552.y, _e552.z), vec3<f32>(_e558.x, _e558.y, _e558.z), vec3<f32>(_e559.x, _e559.y, _e559.z)));
        let _e574 = areaSqueeze;
        let _e575 = (*areaCenter_1);
        let _e577 = areaSqueeze;
        let _e578 = (*areaSide_1);
        let _e580 = areaSqueeze;
        let _e581 = (*areaRise_1);
        param_152 = (_e574 * _e575);
        param_153 = (_e577 * _e578);
        param_154 = (_e580 * _e581);
        let _e583 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_152), (&param_153), (&param_154));
        areaGathered = _e583;
        let _e584 = areaGathered;
        areaShare_1 = length(_e584);
        let _e586 = areaSqueeze;
        let _e587 = l;
        areaToward = (_e586 * _e587);
        let _e589 = areaToward;
        let _e590 = areaToward;
        areaSpread = dot(_e589, _e590);
        let _e593 = areaToward[2u];
        let _e595 = areaWide;
        let _e597 = areaNarrow;
        let _e599 = areaSpread;
        let _e601 = areaSpread;
        areaDensity = (max(_e593, 0f) / ((((3.1415927f * _e595) * _e597) * _e599) * _e601));
        let _e604 = areaShare_1;
        if (_e604 > 0.000000001f) {
            let _e606 = areaShare_1;
            let _e609 = areaGathered[2u];
            let _e610 = areaShare_1;
            let _e612 = areaShare_1;
            param_155 = (_e609 / _e610);
            param_156 = (_e612 / 3.1415927f);
            let _e614 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_155), (&param_156));
            let _e616 = areaLobe;
            let _e617 = areaDensity;
            local_20 = (((_e606 / 3.1415927f) * _e614) * min((_e616 / max(_e617, 0.000000001f)), 1.5f));
        } else {
            local_20 = 0f;
        }
        let _e622 = local_20;
        areaInLobe = _e622;
        let _e623 = areaInLobe;
        let _e624 = areaFilled;
        let _e625 = areaRough;
        areaFilled = mix(_e623, _e624, _e625);
    }
    let _e627 = vh;
    schlick = pow((1f - _e627), 5f);
    let _e630 = schlick;
    let _e635 = (*base_3);
    let _e636 = schlick;
    let _e639 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e630)))), mix(_e635, vec3<f32>(1f, 1f, 1f), vec3(_e636)), vec3(_e639));
    let _e642 = areaFresnel;
    let _e643 = (*highlight);
    let _e644 = areaFilled;
    let _e647 = (*solidAngle);
    return (_e642 * (((_e643 * _e644) * 3.1415927f) / max(_e647, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_21: f32;
    var local_22: f32;
    var smokeAfter: f32;
    var local_23: f32;

    let _e348 = (*at_8);
    (*at_8) = clamp(_e348, 0f, 8f);
    let _e350 = (*at_8);
    k_4 = min(i32(_e350), 7i);
    let _e353 = k_4;
    if (_e353 == 0i) {
        local_21 = 0f;
    } else {
        let _e355 = k_4;
        if (_e355 <= 4i) {
            let _e357 = k_4;
            let _e360 = (*smokeNear)[(_e357 - 1i)];
            local_22 = _e360;
        } else {
            let _e361 = k_4;
            let _e364 = (*smokeFar)[(_e361 - 5i)];
            local_22 = _e364;
        }
        let _e365 = local_22;
        local_21 = _e365;
    }
    let _e366 = local_21;
    before_2 = _e366;
    let _e367 = k_4;
    if (_e367 < 4i) {
        let _e369 = k_4;
        let _e371 = (*smokeNear)[_e369];
        local_23 = _e371;
    } else {
        let _e372 = k_4;
        let _e375 = (*smokeFar)[(_e372 - 4i)];
        local_23 = _e375;
    }
    let _e376 = local_23;
    smokeAfter = _e376;
    let _e377 = before_2;
    let _e378 = smokeAfter;
    let _e379 = (*at_8);
    let _e380 = k_4;
    return exp(-(mix(_e377, _e378, (_e379 - f32(_e380)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e340 = (*index_2);
    let _e342 = (*index_2);
    let _e346 = textureLoad(localLightDataTexture, vec2<i32>((_e340 & 255i), (_e342 >> u32(8i))), 0i);
    return _e346;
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
    var phi_2922_: bool;
    var phi_2941_: bool;

    let _e367 = unnamed_1.localLights[1i][3u];
    let _e369 = (*i_7);
    let _e373 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e367) + (3i * (_e369 - i32(_e373))));
    let _e378 = (*ray_2);
    let _e380 = smokeMore;
    param_157 = (_e380 + 1i);
    let _e382 = lightTexel_u0028_i1_u003b((&param_157));
    let _e385 = smokeMore;
    param_158 = (_e385 + 2i);
    let _e387 = lightTexel_u0028_i1_u003b((&param_158));
    at_9 = ((length(_e378) - _e382.w) * _e387.w);
    let _e390 = at_9;
    if (_e390 <= 0f) {
        return 1f;
    }
    let _e392 = (*ray_2);
    let _e394 = (*ray_2)[0u];
    let _e397 = (*ray_2)[1u];
    let _e401 = (*ray_2)[2u];
    o_1 = (_e392 / vec3(max(((abs(_e394) + abs(_e397)) + abs(_e401)), 0.000000001f)));
    let _e408 = o_1[2u];
    if (_e408 >= 0f) {
        let _e410 = o_1;
        local_24 = _e410.xy;
    } else {
        let _e412 = o_1;
        let _e418 = o_1[0u];
        let _e422 = o_1[1u];
        local_24 = ((vec2(1f) - abs(_e412.yx)) * vec2<f32>(select(-1f, 1f, (_e418 >= 0f)), select(-1f, 1f, (_e422 >= 0f))));
    }
    let _e427 = local_24;
    q_2 = _e427;
    let _e428 = q_2;
    uv_5 = ((((_e428 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e435 = uv_5;
    first_1 = floor(_e435);
    let _e437 = uv_5;
    let _e438 = first_1;
    f_4 = (_e437 - _e438);
    let _e443 = unnamed_1.smokeMap[3i][0u];
    let _e445 = (*smokeSlot);
    let _e458 = unnamed_1.smokeMap[3i][1u];
    let _e460 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e443) + (128i * (_e445 - (i32(floor((f32(_e445) / f32(2i)))) * 2i)))), (i32(_e458) + (64i * (_e460 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_12 = 0i;
    loop {
        let _e465 = n_12;
        if (_e465 < 4i) {
            let _e467 = n_12;
            let _e469 = n_12;
            smokeStep = vec2<i32>((_e467 & 1i), (_e469 >> u32(1i)));
            let _e473 = first_1;
            let _e475 = smokeStep;
            texel_2 = (vec2<i32>(_e473) + _e475);
            let _e478 = smokeStep[0u];
            if (_e478 == 1i) {
                let _e481 = f_4[0u];
                local_25 = _e481;
            } else {
                let _e483 = f_4[0u];
                local_25 = (1f - _e483);
            }
            let _e485 = local_25;
            let _e487 = smokeStep[1u];
            if (_e487 == 1i) {
                let _e490 = f_4[1u];
                local_26 = _e490;
            } else {
                let _e492 = f_4[1u];
                local_26 = (1f - _e492);
            }
            let _e494 = local_26;
            share_1 = (_e485 * _e494);
            let _e497 = texel_2[0u];
            let _e498 = (_e497 < 0i);
            phi_2922_ = _e498;
            if !(_e498) {
                let _e501 = texel_2[0u];
                phi_2922_ = (_e501 > 63i);
            }
            let _e504 = phi_2922_;
            if _e504 {
                let _e506 = texel_2[0u];
                let _e509 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e506, 0i, 63i), (63i - _e509));
            }
            let _e513 = texel_2[1u];
            let _e514 = (_e513 < 0i);
            phi_2941_ = _e514;
            if !(_e514) {
                let _e517 = texel_2[1u];
                phi_2941_ = (_e517 > 63i);
            }
            let _e520 = phi_2941_;
            if _e520 {
                let _e522 = texel_2[0u];
                let _e525 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e522), clamp(_e525, 0i, 63i));
            }
            let _e528 = origin_1;
            let _e529 = texel_2;
            texel_2 = (_e528 + (clamp(_e529, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e533 = share_1;
            let _e534 = texel_2;
            let _e535 = textureLoad(localLightDataTexture, _e534, 0i);
            let _e537 = smokeNear_1;
            smokeNear_1 = (_e537 + (_e535 * _e533));
            let _e539 = share_1;
            let _e540 = texel_2;
            let _e542 = textureLoad(localLightDataTexture, (_e540 + vec2<i32>(1i, 0i)), 0i);
            let _e544 = smokeFar_1;
            smokeFar_1 = (_e544 + (_e542 * _e539));
            continue;
        } else {
            break;
        }
        continuing {
            let _e546 = n_12;
            n_12 = (_e546 + 1i);
        }
    }
    let _e548 = smokeNear_1;
    param_159 = _e548;
    let _e549 = smokeFar_1;
    param_160 = _e549;
    let _e550 = at_9;
    param_161 = _e550;
    let _e551 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_159), (&param_160), (&param_161));
    return _e551;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_27: f32;

    let _e341 = (*gap_3);
    if (_e341 <= 0f) {
        local_27 = 1f;
    } else {
        let _e343 = (*gap_3);
        let _e345 = lightDepth;
        local_27 = exp((-(_e343) / max(_e345, 0.000001f)));
    }
    let _e349 = local_27;
    return _e349;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e339 = lightDepth;
    return (_e339 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;
    var param_165: i32;

    let _e348 = unnamed_1.localLights[0i][0u];
    let _e351 = (*tile_1);
    at_10 = ((4i * i32(_e348)) + (4i * _e351));
    let _e354 = at_10;
    param_162 = _e354;
    let _e355 = lightTexel_u0028_i1_u003b((&param_162));
    let _e356 = at_10;
    param_163 = (_e356 + 1i);
    let _e358 = lightTexel_u0028_i1_u003b((&param_163));
    let _e359 = at_10;
    param_164 = (_e359 + 2i);
    let _e361 = lightTexel_u0028_i1_u003b((&param_164));
    let _e362 = at_10;
    param_165 = (_e362 + 3i);
    let _e364 = lightTexel_u0028_i1_u003b((&param_165));
    return mat4x4<f32>(vec4<f32>(_e355.x, _e355.y, _e355.z, _e355.w), vec4<f32>(_e358.x, _e358.y, _e358.z, _e358.w), vec4<f32>(_e361.x, _e361.y, _e361.z, _e361.w), vec4<f32>(_e364.x, _e364.y, _e364.z, _e364.w));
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
    var phi_4455_: bool;
    var phi_4466_: bool;

    let _e388 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e388));
    let _e392 = size_5[0u];
    tile_2 = vec2((_e392 / 6f));
    let _e395 = (*setting);
    slot = (i32(_e395) - 1i);
    let _e399 = size_5[1u];
    let _e401 = tile_2[1u];
    rows = i32(((_e399 / _e401) + 0.5f));
    let _e405 = (*distanceToLight);
    let _e408 = tile_2[0u];
    footprint = ((2f * _e405) / _e408);
    let _e410 = (*shadowSpread);
    let _e411 = footprint;
    footprint = (_e411 * _e410);
    let _e413 = surfaceNormal_1;
    param_166 = _e413;
    param_167 = vec3<f32>(0f, 1f, 0f);
    let _e414 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
    normal = _e414;
    let _e415 = normal;
    let _e416 = (*l_1);
    nl_1 = dot(_e415, _e416);
    let _e418 = nl_1;
    if (_e418 < 0f) {
        let _e420 = normal;
        normal = -(_e420);
    }
    let _e422 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e422 > 1f));
    let _e425 = world_1;
    let _e426 = shadowOffset;
    let _e428 = footprint;
    let _e429 = normal;
    let _e430 = nl_1;
    let _e431 = nl_1;
    let _e437 = towardLight;
    let _e438 = (*l_1);
    receiver = ((_e425 + _e426) + (((_e429 * sqrt(max(0f, (1f - (_e430 * _e431))))) + (_e438 * _e437)) * _e428));
    let _e443 = (*spot_2);
    if _e443 {
        local_28 = 0i;
    } else {
        let _e444 = receiver;
        let _e445 = (*position);
        param_168 = (_e444 - _e445);
        let _e447 = pointFace_u0028_vf3_u003b((&param_168));
        local_28 = _e447;
    }
    let _e448 = local_28;
    face_3 = _e448;
    let _e449 = slot;
    let _e450 = rows;
    let _e452 = face_3;
    let _e454 = slot;
    let _e455 = rows;
    cell_2 = vec2<i32>(((_e449 / _e450) + _e452), (_e454 - (i32(floor((f32(_e454) / f32(_e455)))) * _e455)));
    let _e465 = cell_2[1u];
    let _e468 = cell_2[0u];
    param_169 = ((6i * _e465) + _e468);
    let _e470 = localShadowMatrix_u0028_i1_u003b((&param_169));
    let _e471 = receiver;
    clip_3 = (_e470 * vec4<f32>(_e471.x, _e471.y, _e471.z, 1f));
    let _e478 = clip_3[3u];
    if (_e478 <= 0f) {
        return 1f;
    }
    let _e480 = clip_3;
    let _e483 = clip_3[3u];
    p_5 = (_e480.xyz / vec3(_e483));
    let _e487 = p_5[2u];
    let _e488 = (_e487 < 0f);
    phi_4455_ = _e488;
    if !(_e488) {
        let _e491 = p_5[2u];
        phi_4455_ = (_e491 > 1f);
    }
    let _e494 = phi_4455_;
    phi_4466_ = _e494;
    if !(_e494) {
        let _e496 = p_5;
        phi_4466_ = any((abs(_e496.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e502 = phi_4466_;
    if _e502 {
        return 1f;
    }
    let _e503 = p_5;
    uv_6 = ((_e503.xy * 0.5f) + vec2(0.5f));
    let _e509 = uv_6[1u];
    uv_6[1u] = (1f - _e509);
    let _e512 = uv_6;
    let _e513 = tile_2;
    texel_3 = ((_e512 * _e513) - vec2(0.5f));
    let _e517 = texel_3;
    first_2 = (floor(_e517) + vec2(0.5f));
    let _e521 = tile_2;
    let _e522 = cell_2;
    origin_2 = (_e521 * vec2<f32>(_e522));
    let _e525 = origin_2;
    let _e526 = first_2;
    let _e527 = tile_2;
    let _e532 = size_5;
    lo_4 = ((_e525 + clamp(_e526, vec2<f32>(0.5f, 0.5f), (_e527 - vec2(0.5f)))) / _e532);
    let _e534 = origin_2;
    let _e535 = first_2;
    let _e538 = tile_2;
    let _e543 = size_5;
    hi_4 = ((_e534 + clamp((_e535 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e538 - vec2(0.5f)))) / _e543);
    let _e545 = texel_3;
    f_5 = fract(_e545);
    let _e548 = p_5[2u];
    z = (_e548 - 0.0000005f);
    let _e550 = lo_4;
    let _e551 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e550, 0f);
    let _e554 = hi_4[0u];
    let _e556 = lo_4[1u];
    let _e558 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e554, _e556), 0f);
    let _e561 = lo_4[0u];
    let _e563 = hi_4[1u];
    let _e565 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e561, _e563), 0f);
    let _e567 = hi_4;
    let _e568 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e567, 0f);
    storedDepth = vec4<f32>(_e551.x, _e558.x, _e565.x, _e568.x);
    let _e571 = entersSurface_u0028_();
    lightEnters = _e571;
    let _e572 = lightEnters;
    if _e572 {
        let _e574 = cell_2[1u];
        let _e577 = cell_2[0u];
        param_170 = ((6i * _e574) + _e577);
        let _e579 = localShadowMatrix_u0028_i1_u003b((&param_170));
        m = _e579;
        let _e582 = m[0][2u];
        let _e585 = m[1][2u];
        let _e588 = m[2][2u];
        alongZ = vec3<f32>(_e582, _e585, _e588);
        let _e592 = m[0][3u];
        let _e595 = m[1][3u];
        let _e598 = m[2][3u];
        alongW = vec3<f32>(_e592, _e595, _e598);
        let _e600 = alongZ;
        let _e601 = alongW;
        let _e603 = alongW;
        let _e604 = alongW;
        slope = (dot(_e600, _e601) / dot(_e603, _e604));
        let _e609 = m[3][2u];
        let _e610 = slope;
        let _e613 = m[3][3u];
        start_2 = (_e609 - (_e610 * _e613));
        let _e617 = clip_3[3u];
        let _e618 = start_2;
        let _e619 = storedDepth;
        let _e620 = slope;
        gap_4 = (vec4(_e617) - (vec4(_e618) / min((_e619 - vec4(_e620)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e629 = gap_4[0u];
        param_171 = _e629;
        let _e630 = pastOccluder_u0028_f1_u003b((&param_171));
        a_4 = _e630;
        let _e632 = gap_4[1u];
        param_172 = _e632;
        let _e633 = pastOccluder_u0028_f1_u003b((&param_172));
        b_3 = _e633;
        let _e635 = gap_4[2u];
        param_173 = _e635;
        let _e636 = pastOccluder_u0028_f1_u003b((&param_173));
        c_8 = _e636;
        let _e638 = gap_4[3u];
        param_174 = _e638;
        let _e639 = pastOccluder_u0028_f1_u003b((&param_174));
        d_9 = _e639;
    } else {
        let _e640 = z;
        let _e642 = storedDepth[0u];
        a_4 = step(_e640, _e642);
        let _e644 = z;
        let _e646 = storedDepth[1u];
        b_3 = step(_e644, _e646);
        let _e648 = z;
        let _e650 = storedDepth[2u];
        c_8 = step(_e648, _e650);
        let _e652 = z;
        let _e654 = storedDepth[3u];
        d_9 = step(_e652, _e654);
    }
    let _e656 = a_4;
    let _e657 = b_3;
    let _e659 = f_5[0u];
    let _e661 = c_8;
    let _e662 = d_9;
    let _e664 = f_5[0u];
    let _e667 = f_5[1u];
    let _e669 = (*setting);
    return mix(mix(mix(_e656, _e657, _e659), mix(_e661, _e662, _e664), _e667), 1f, fract(_e669));
}

fn patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b(patternCorner: ptr<function, vec2<i32>>, patternSpot: ptr<function, vec2<f32>>, patternMip: ptr<function, i32>, patternPlain: ptr<function, bool>) -> vec3<f32> {
    var patternCount: i32;
    var patternAt: vec2<f32>;
    var patternEntry: vec2<i32>;
    var patternPart: vec2<f32>;
    var patternFour: vec4<f32>;
    var patternShare: vec4<f32>;
    var patternRed: vec4<f32>;
    var patternGreen: vec4<f32>;
    var patternBlue: vec4<f32>;

    let _e352 = (*patternMip);
    patternCount = (256i >> u32(_e352));
    let _e355 = (*patternSpot);
    let _e359 = patternCount;
    patternAt = ((clamp(_e355, vec2(0f), vec2(1f)) * f32((_e359 - 1i))) + vec2(0.5f));
    let _e365 = patternAt;
    let _e367 = patternCount;
    patternEntry = min(vec2<i32>(_e365), vec2((_e367 - 1i)));
    let _e371 = patternAt;
    let _e372 = patternEntry;
    patternPart = (_e371 - vec2<f32>(_e372));
    let _e375 = (*patternMip);
    if (_e375 > 0i) {
        let _e377 = (*patternMip);
        let _e382 = patternEntry;
        patternEntry = (_e382 + vec2<i32>(256i, (256i - (512i >> u32(_e377)))));
    }
    let _e384 = (*patternCorner);
    let _e385 = patternEntry;
    let _e387 = textureLoad(localLightDataTexture, (_e384 + _e385), 0i);
    patternFour = _e387;
    let _e389 = patternPart[0u];
    let _e392 = patternPart[1u];
    let _e396 = patternPart[0u];
    let _e398 = patternPart[1u];
    let _e402 = patternPart[0u];
    let _e405 = patternPart[1u];
    let _e408 = patternPart[0u];
    let _e410 = patternPart[1u];
    patternShare = vec4<f32>(((1f - _e389) * (1f - _e392)), (_e396 * (1f - _e398)), ((1f - _e402) * _e405), (_e408 * _e410));
    let _e413 = (*patternPlain);
    if _e413 {
        let _e414 = patternFour;
        let _e415 = patternShare;
        return vec3(dot(_e414, _e415));
    }
    let _e418 = patternFour;
    patternRed = floor((_e418 / vec4(65536f)));
    let _e422 = patternFour;
    let _e423 = patternRed;
    patternGreen = floor(((_e422 - (_e423 * 65536f)) / vec4(256f)));
    let _e429 = patternFour;
    let _e430 = patternRed;
    let _e433 = patternGreen;
    patternBlue = ((_e429 - (_e430 * 65536f)) - (_e433 * 256f));
    let _e436 = patternRed;
    let _e437 = patternRed;
    let _e439 = patternShare;
    let _e441 = patternGreen;
    let _e442 = patternGreen;
    let _e444 = patternShare;
    let _e446 = patternBlue;
    let _e447 = patternBlue;
    let _e449 = patternShare;
    return (vec3<f32>(dot((_e436 * _e437), _e439), dot((_e441 * _e442), _e444), dot((_e446 * _e447), _e449)) / vec3(65025f));
}

fn lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(patternRecord: ptr<function, i32>, patternAxis: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, dx: ptr<function, vec3<f32>>, dy: ptr<function, vec3<f32>>) -> vec3<f32> {
    var patternRight: vec3<f32>;
    var param_175: i32;
    var patternPlace: vec3<f32>;
    var param_176: i32;
    var patternRise: vec3<f32>;
    var patternFlat: vec2<f32>;
    var patternX: vec2<f32>;
    var patternY: vec2<f32>;
    var patternAhead: f32;
    var patternKind: i32;
    var patternSpot_1: vec2<f32>;
    var patternBlur: f32;
    var patternFar: f32;
    var patternOut: f32;
    var local_29: f32;
    var patternLine: vec3<f32>;
    var patternTurn: f32;
    var patternMip_1: f32;
    var patternSharp: i32;
    var patternMix: f32;
    var patternCorner_1: vec2<i32>;
    var patternPlain_1: bool;
    var patternLight: vec3<f32>;
    var param_177: vec2<i32>;
    var param_178: vec2<f32>;
    var param_179: i32;
    var param_180: bool;
    var param_181: vec2<i32>;
    var param_182: vec2<f32>;
    var param_183: i32;
    var param_184: bool;

    let _e375 = (*patternRecord);
    param_175 = (_e375 + 1i);
    let _e377 = lightTexel_u0028_i1_u003b((&param_175));
    patternRight = _e377.xyz;
    let _e379 = (*patternRecord);
    param_176 = (_e379 + 2i);
    let _e381 = lightTexel_u0028_i1_u003b((&param_176));
    patternPlace = _e381.xyz;
    let _e383 = patternRight;
    let _e384 = (*patternAxis);
    patternRise = cross(_e383, _e384);
    let _e386 = (*ray_3);
    let _e387 = patternRight;
    let _e389 = (*ray_3);
    let _e390 = patternRise;
    patternFlat = vec2<f32>(dot(_e386, _e387), dot(_e389, _e390));
    let _e393 = (*dx);
    let _e394 = patternRight;
    let _e396 = (*dx);
    let _e397 = patternRise;
    patternX = vec2<f32>(dot(_e393, _e394), dot(_e396, _e397));
    let _e400 = (*dy);
    let _e401 = patternRight;
    let _e403 = (*dy);
    let _e404 = patternRise;
    patternY = vec2<f32>(dot(_e400, _e401), dot(_e403, _e404));
    let _e407 = (*ray_3);
    let _e408 = (*patternAxis);
    patternAhead = dot(_e407, _e408);
    let _e411 = patternPlace[2u];
    patternKind = i32(_e411);
    let _e413 = patternKind;
    if ((_e413 & 1i) == 0i) {
        let _e416 = patternAhead;
        if (_e416 <= 0.00001f) {
            return vec3<f32>(0f, 0f, 0f);
        }
        let _e418 = patternAhead;
        let _e419 = patternFlat;
        patternFlat = (_e419 / vec2(_e418));
        let _e423 = patternFlat[0u];
        let _e425 = patternFlat[1u];
        patternSpot_1 = (vec2(0.5f) + (vec2<f32>(_e423, -(_e425)) * 0.5f));
        let _e431 = patternX;
        let _e432 = patternFlat;
        let _e433 = (*dx);
        let _e434 = (*patternAxis);
        let _e439 = patternAhead;
        patternX = (((_e431 - (_e432 * dot(_e433, _e434))) * 0.5f) / vec2(_e439));
        let _e442 = patternY;
        let _e443 = patternFlat;
        let _e444 = (*dy);
        let _e445 = (*patternAxis);
        let _e450 = patternAhead;
        patternY = (((_e442 - (_e443 * dot(_e444, _e445))) * 0.5f) / vec2(_e450));
        let _e453 = patternX;
        let _e454 = patternX;
        let _e456 = patternY;
        let _e457 = patternY;
        patternBlur = max(dot(_e453, _e454), dot(_e456, _e457));
    } else {
        let _e460 = (*ray_3);
        patternFar = max(length(_e460), 0.00001f);
        let _e463 = patternFlat;
        patternOut = length(_e463);
        let _e465 = patternOut;
        let _e466 = patternFar;
        if (_e465 > (0.000001f * _e466)) {
            let _e470 = patternFlat[0u];
            let _e472 = patternFlat[1u];
            local_29 = fract((atan2(_e470, _e472) / 6.2831855f));
        } else {
            local_29 = 0f;
        }
        let _e476 = local_29;
        let _e477 = patternAhead;
        let _e479 = patternFar;
        patternSpot_1 = vec2<f32>(_e476, (acos(clamp((-(_e477) / _e479), -1f, 1f)) / 3.1415927f));
        let _e485 = (*ray_3);
        let _e486 = patternFar;
        patternLine = (_e485 / vec3(_e486));
        let _e489 = patternLine;
        let _e490 = (*dx);
        let _e491 = patternLine;
        let _e494 = (*dx);
        (*dx) = (_e494 - (_e489 * dot(_e490, _e491)));
        let _e496 = patternLine;
        let _e497 = (*dy);
        let _e498 = patternLine;
        let _e501 = (*dy);
        (*dy) = (_e501 - (_e496 * dot(_e497, _e498)));
        let _e503 = patternFar;
        let _e505 = patternOut;
        let _e507 = patternFar;
        patternTurn = ((3.1415927f * _e503) * clamp(((2f * _e505) / _e507), 0.5f, 1f));
        let _e511 = (*dx);
        let _e512 = (*dx);
        let _e514 = (*dy);
        let _e515 = (*dy);
        let _e518 = patternTurn;
        let _e519 = patternTurn;
        patternBlur = (max(dot(_e511, _e512), dot(_e514, _e515)) / (_e518 * _e519));
    }
    let _e522 = patternBlur;
    patternMip_1 = clamp((0.5f * log2(max((_e522 * 65025f), 1f))), 0f, 7f);
    let _e528 = patternMip_1;
    patternSharp = i32(_e528);
    let _e530 = patternMip_1;
    let _e531 = patternSharp;
    patternMix = (_e530 - f32(_e531));
    let _e534 = patternPlace;
    patternCorner_1 = vec2<i32>(_e534.xy);
    let _e537 = patternKind;
    patternPlain_1 = ((_e537 & 2i) != 0i);
    let _e540 = patternCorner_1;
    param_177 = _e540;
    let _e541 = patternSpot_1;
    param_178 = _e541;
    let _e542 = patternSharp;
    param_179 = _e542;
    let _e543 = patternPlain_1;
    param_180 = _e543;
    let _e544 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_177), (&param_178), (&param_179), (&param_180));
    patternLight = _e544;
    let _e545 = patternMix;
    let _e547 = patternSharp;
    if ((_e545 > 0f) && (_e547 < 7i)) {
        let _e550 = patternLight;
        let _e551 = patternSharp;
        let _e553 = patternCorner_1;
        param_181 = _e553;
        let _e554 = patternSpot_1;
        param_182 = _e554;
        param_183 = (_e551 + 1i);
        let _e555 = patternPlain_1;
        param_184 = _e555;
        let _e556 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_181), (&param_182), (&param_183), (&param_184));
        let _e557 = patternMix;
        patternLight = mix(_e550, _e556, vec3(_e557));
    }
    let _e560 = patternLight;
    return _e560;
}

fn coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(a2_1: ptr<function, f32>, highlight_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var coatHalf: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var coatFall: f32;
    var smith_1: f32;

    let _e352 = (*v_7);
    let _e353 = (*l_2);
    param_185 = (_e352 + _e353);
    let _e355 = (*n_13);
    param_186 = _e355;
    let _e356 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_185), (&param_186));
    coatHalf = _e356;
    let _e357 = (*n_13);
    let _e358 = (*l_2);
    nl_2 = clamp(dot(_e357, _e358), 0f, 1f);
    let _e361 = (*n_13);
    let _e362 = (*v_7);
    nv_2 = clamp(dot(_e361, _e362), 0f, 1f);
    let _e365 = (*n_13);
    let _e366 = coatHalf;
    nh_1 = clamp(dot(_e365, _e366), 0f, 1f);
    let _e369 = nh_1;
    let _e370 = nh_1;
    let _e373 = (*a2_1);
    let _e374 = nh_1;
    let _e376 = nh_1;
    coatFall = ((1f - (_e369 * _e370)) + ((_e373 * _e374) * _e376));
    let _e379 = nl_2;
    let _e380 = nv_2;
    let _e381 = nv_2;
    let _e383 = (*a2_1);
    let _e386 = (*a2_1);
    let _e390 = nv_2;
    let _e391 = nl_2;
    let _e392 = nl_2;
    let _e394 = (*a2_1);
    let _e397 = (*a2_1);
    smith_1 = ((_e379 * sqrt((((_e380 * _e381) * (1f - _e383)) + _e386))) + (_e390 * sqrt((((_e391 * _e392) * (1f - _e394)) + _e397))));
    let _e402 = smith_1;
    if (_e402 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e404 = nl_2;
    let _e405 = (*highlight_1);
    let _e407 = (*a2_1);
    let _e409 = coatFall;
    let _e410 = coatFall;
    let _e413 = smith_1;
    let _e416 = (*v_7);
    let _e417 = coatHalf;
    return vec3((((((_e404 * _e405) * _e407) / (_e409 * _e410)) * (0.5f / _e413)) * (0.04f + (0.96f * pow((1f - clamp(dot(_e416, _e417), 0f, 1f)), 5f)))));
}

fn throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(coatShare: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> f32 {
    let _e343 = (*n_14);
    let _e344 = (*v_8);
    let _e351 = (*n_14);
    let _e352 = (*l_3);
    let _e360 = (*coatShare);
    return mix(1f, ((0.96f - (0.96f * pow((1f - clamp(dot(_e343, _e344), 0f, 1f)), 5f))) * (0.96f - (0.96f * pow((1f - clamp(dot(_e351, _e352), 0f, 1f)), 5f)))), _e360);
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, a2_2: ptr<function, f32>, highlight_2: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var nl_3: f32;
    var nv_3: f32;
    var nh_2: f32;
    var vh_1: f32;
    var f_6: f32;
    var distribution: f32;
    var smith_2: f32;
    var specular: f32;
    var local_30: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e361 = (*v_9);
    let _e362 = (*l_4);
    param_187 = (_e361 + _e362);
    let _e364 = (*n_15);
    param_188 = _e364;
    let _e365 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_187), (&param_188));
    h_4 = _e365;
    let _e366 = (*n_15);
    let _e367 = (*l_4);
    nl_3 = clamp(dot(_e366, _e367), 0f, 1f);
    let _e370 = (*n_15);
    let _e371 = (*v_9);
    nv_3 = clamp(dot(_e370, _e371), 0f, 1f);
    let _e374 = (*n_15);
    let _e375 = h_4;
    nh_2 = clamp(dot(_e374, _e375), 0f, 1f);
    let _e378 = (*v_9);
    let _e379 = h_4;
    vh_1 = clamp(dot(_e378, _e379), 0f, 1f);
    let _e382 = nh_2;
    let _e383 = nh_2;
    let _e386 = (*a2_2);
    let _e387 = nh_2;
    let _e389 = nh_2;
    f_6 = ((1f - (_e382 * _e383)) + ((_e386 * _e387) * _e389));
    let _e392 = (*a2_2);
    let _e393 = f_6;
    let _e395 = f_6;
    distribution = (_e392 / ((3.1415927f * _e393) * _e395));
    let _e398 = nl_3;
    let _e399 = nv_3;
    let _e400 = nv_3;
    let _e402 = (*a2_2);
    let _e405 = (*a2_2);
    let _e409 = nv_3;
    let _e410 = nl_3;
    let _e411 = nl_3;
    let _e413 = (*a2_2);
    let _e416 = (*a2_2);
    smith_2 = ((_e398 * sqrt((((_e399 * _e400) * (1f - _e402)) + _e405))) + (_e409 * sqrt((((_e410 * _e411) * (1f - _e413)) + _e416))));
    let _e421 = smith_2;
    if (_e421 > 0f) {
        let _e423 = (*highlight_2);
        let _e424 = distribution;
        let _e426 = smith_2;
        local_30 = ((_e423 * _e424) * (0.5f / _e426));
    } else {
        local_30 = 0f;
    }
    let _e429 = local_30;
    specular = _e429;
    let _e430 = vh_1;
    schlick_1 = pow((1f - _e430), 5f);
    let _e433 = (*base_4);
    let _e436 = specular;
    let _e438 = schlick_1;
    dielectric = mix((_e433 / vec3(3.1415927f)), vec3(_e436), vec3((1f * (0.04f + (0.96f * _e438)))));
    let _e444 = (*base_4);
    let _e445 = schlick_1;
    let _e448 = specular;
    metal = (mix(_e444, vec3<f32>(1f, 1f, 1f), vec3(_e445)) * _e448);
    let _e450 = nl_3;
    let _e452 = dielectric;
    let _e453 = metal;
    let _e454 = (*metallic_3);
    return (mix(_e452, _e453, vec3(_e454)) * (3.1415927f * _e450));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e343 = (*scatter)[0u];
    let _e345 = (*scatter)[1u];
    let _e347 = (*scatter)[2u];
    mostScatter = max(_e343, max(_e345, _e347));
    let _e350 = (*shadow_1);
    let _e353 = mostScatter;
    let _e354 = (*scatter);
    return pow(vec3(max(_e350, 0.00001f)), clamp((vec3(_e353) / max(_e354, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, a2_3: ptr<function, f32>, highlight_3: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_191: vec3<f32>;
    var param_192: f32;
    var param_193: f32;
    var param_194: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;

    let _e361 = (*v_10);
    let _e362 = (*l_5);
    param_189 = (_e361 + _e362);
    let _e364 = (*n_16);
    param_190 = _e364;
    let _e365 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_189), (&param_190));
    h_5 = _e365;
    let _e366 = (*n_16);
    let _e367 = (*l_5);
    let _e370 = (*smoothNormal);
    let _e371 = (*l_5);
    let _e374 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e366, _e367)), vec3(dot(_e370, _e371)), min((_e374 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e378 = facing_1;
    let _e379 = (*scatter_1);
    let _e381 = (*scatter_1);
    wrapLight = clamp(((_e378 + _e379) / (vec3(1f) + _e381)), vec3(0f), vec3(1f));
    let _e388 = wrapLight;
    let _e390 = (*scatter_1);
    let _e394 = (*scatter_1);
    let _e398 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e388, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e390)) * (vec3(2f) + _e394)) / (vec3(2f) + (_e398 * 2f)));
    let _e403 = (*v_10);
    let _e404 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e403, _e404), 0f, 1f)), 5f))));
    let _e412 = (*base_5);
    let _e413 = fresnel;
    let _e416 = wrapDiffuse;
    param_191 = vec3<f32>(0f, 0f, 0f);
    param_192 = 0f;
    let _e418 = (*a2_3);
    param_193 = _e418;
    let _e419 = (*highlight_3);
    param_194 = _e419;
    let _e420 = (*n_16);
    param_195 = _e420;
    let _e421 = (*v_10);
    param_196 = _e421;
    let _e422 = (*l_5);
    param_197 = _e422;
    let _e423 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197));
    return (((_e412 * (1f - _e413)) * _e416) + _e423);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e341 = (*width_1);
    let _e343 = (*offset);
    let _e345 = (*offset);
    let _e347 = (*width_1);
    let _e348 = (*width_1);
    return ((0.3989423f / _e341) * exp((((-0.5f * _e343) * _e345) / (_e347 * _e348))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_4: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_11: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var param_198: f32;
    var param_199: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_200: f32;
    var param_201: f32;
    var edge_3: f32;
    var param_202: f32;
    var param_203: f32;
    var facing_2: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e375 = (*highlight_4);
    (*highlight_4) = (_e375 * 1f);
    let _e377 = (*t_2);
    let _e378 = (*l_6);
    sinL = clamp(dot(_e377, _e378), -1f, 1f);
    let _e381 = (*t_2);
    let _e382 = (*v_11);
    sinV = clamp(dot(_e381, _e382), -1f, 1f);
    let _e385 = sinV;
    let _e387 = sinL;
    cosD = cos((0.5f * abs((asin(_e385) - asin(_e387)))));
    let _e393 = (*l_6);
    let _e394 = sinL;
    let _e395 = (*t_2);
    lAcross = (_e393 - (_e395 * _e394));
    let _e398 = (*v_11);
    let _e399 = sinV;
    let _e400 = (*t_2);
    vAcross = (_e398 - (_e400 * _e399));
    let _e403 = lAcross;
    let _e404 = vAcross;
    let _e406 = lAcross;
    let _e407 = lAcross;
    let _e409 = vAcross;
    let _e410 = vAcross;
    cosPhi = (dot(_e403, _e404) * inverseSqrt(((dot(_e406, _e407) * dot(_e409, _e410)) + 0.000001f)));
    let _e416 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e416)), 0f, 1f));
    let _e421 = (*roughness_7);
    let _e422 = (*roughness_7);
    width_2 = max((_e421 * _e422), 0.03f);
    let _e427 = unnamed.drawFiber[1u];
    scaleLean = _e427;
    let _e428 = sinL;
    let _e429 = sinV;
    sinSum = (_e428 + _e429);
    let _e431 = (*v_11);
    let _e432 = (*l_6);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e431, _e432))), 0f, 1f))), 5f);
    let _e440 = (*base_6);
    hairPigment = clamp(_e440, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e442 = (*highlight_4);
    let _e443 = sinSum;
    let _e444 = scaleLean;
    let _e447 = width_2;
    param_198 = _e447;
    param_199 = (_e443 + (2f * _e444));
    let _e448 = strandLobe_u0028_f1_u003b_f1_u003b((&param_198), (&param_199));
    let _e451 = cosHalf;
    let _e453 = grazeWeight;
    light_8 = vec3(((((_e442 * _e448) * 0.25f) * _e451) * (0.0465f + (0.9535f * _e453))));
    let _e458 = cosD;
    let _e460 = cosD;
    bentIndex = ((1.19f / _e458) + (0.36f * _e460));
    let _e463 = cosPhi;
    let _e466 = bentIndex;
    let _e469 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e463)) / _e466)) * _e469);
    let _e471 = cosD;
    let _e472 = h_6;
    let _e473 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e471 * sqrt(clamp((1f - (_e472 * _e473)), 0f, 1f)))), 5f))));
    let _e484 = hairPigment;
    let _e485 = h_6;
    let _e486 = h_6;
    let _e488 = bentIndex;
    let _e489 = bentIndex;
    let _e496 = cosD;
    passOnce = pow(_e484, vec3(((0.5f * sqrt(clamp((1f - ((_e485 * _e486) / (_e488 * _e489))), 0f, 1f))) / _e496)));
    let _e502 = unnamed.drawFiber[0u];
    let _e503 = width_2;
    let _e505 = sinSum;
    let _e506 = scaleLean;
    param_200 = (0.5f * _e503);
    param_201 = (_e505 - _e506);
    let _e508 = strandLobe_u0028_f1_u003b_f1_u003b((&param_200), (&param_201));
    let _e510 = cosPhi;
    let _e515 = passIn;
    let _e517 = passIn;
    let _e519 = passOnce;
    let _e521 = light_8;
    light_8 = (_e521 + (_e519 * ((((_e502 * _e508) * exp(((-3.65f * _e510) - 3.98f))) * _e515) * _e517)));
    let _e523 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e523)), 5f))));
    let _e530 = (*highlight_4);
    let _e531 = width_2;
    let _e533 = sinSum;
    let _e534 = scaleLean;
    param_202 = (2f * _e531);
    param_203 = (_e533 - (4f * _e534));
    let _e537 = strandLobe_u0028_f1_u003b_f1_u003b((&param_202), (&param_203));
    let _e539 = cosPhi;
    let _e544 = edge_3;
    let _e546 = edge_3;
    let _e548 = edge_3;
    let _e551 = hairPigment;
    let _e552 = cosD;
    let _e557 = light_8;
    light_8 = (_e557 + (pow(_e551, vec3((0.8f / _e552))) * (((((_e530 * _e537) * exp(((17f * _e539) - 16.78f))) * _e544) * _e546) * (1f - _e548))));
    let _e559 = vAcross;
    param_204 = _e559;
    let _e560 = (*v_11);
    param_205 = _e560;
    let _e561 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_204), (&param_205));
    facing_2 = _e561;
    let _e562 = facing_2;
    let _e563 = (*l_6);
    wrapLight_1 = clamp(((dot(_e562, _e563) + 1f) * 0.25f), 0f, 1f);
    let _e568 = hairPigment;
    pigmentLuma = max(dot(_e568, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e571 = hairPigment;
    let _e573 = wrapLight_1;
    let _e577 = hairPigment;
    let _e578 = pigmentLuma;
    let _e581 = (*shadow_2);
    let _e586 = light_8;
    light_8 = (_e586 + (((sqrt(_e571) * _e573) / vec3(3.1415927f)) * pow((_e577 / vec3(_e578)), vec3((1f - _e581)))));
    let _e588 = light_8;
    return (max(_e588, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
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
    var local_31: vec3<f32>;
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
    var phi_1868_: bool;
    var phi_1876_: bool;
    var phi_1922_: bool;
    var phi_2063_: bool;
    var phi_2070_: bool;
    var phi_2123_: bool;

    let _e372 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e372;
    let _e375 = unnamed.drawThin[3u];
    let _e376 = reach_4;
    if (_e375 >= _e376) {
        return 1f;
    }
    let _e378 = reach_4;
    let _e380 = (NO_CONTACT_SHADOWS || (_e378 <= 0f));
    phi_1868_ = _e380;
    if !(_e380) {
        let _e384 = unnamed.drawLayers[1u];
        phi_1868_ = (_e384 > 0.5f);
    }
    let _e387 = phi_1868_;
    phi_1876_ = _e387;
    if !(_e387) {
        let _e389 = (*n_17);
        let _e390 = (*l_7);
        phi_1876_ = (dot(_e389, _e390) <= 0f);
    }
    let _e394 = phi_1876_;
    if _e394 {
        return 1f;
    }
    let _e395 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e395));
    let _e399 = unnamed_1.cameraViewProjection;
    let _e400 = (*p_6);
    origin_3 = (_e399 * vec4<f32>(_e400.x, _e400.y, _e400.z, 1f));
    let _e407 = unnamed_1.cameraViewProjection;
    let _e408 = (*l_7);
    let _e409 = reach_4;
    let _e410 = (_e408 * _e409);
    delta = (_e407 * vec4<f32>(_e410.x, _e410.y, _e410.z, 0f));
    let _e416 = origin_3;
    let _e417 = delta;
    end = (_e416 + _e417);
    let _e420 = origin_3[3u];
    let _e421 = (_e420 <= 0f);
    phi_1922_ = _e421;
    if !(_e421) {
        let _e424 = end[3u];
        phi_1922_ = (_e424 <= 0f);
    }
    let _e427 = phi_1922_;
    if _e427 {
        return 1f;
    }
    let _e428 = origin_3;
    let _e431 = origin_3[3u];
    screen = (_e428.xy / vec2(_e431));
    let _e434 = end;
    let _e437 = end[3u];
    let _e440 = screen;
    let _e442 = size_6;
    pixels = length((((_e434.xy / vec2(_e437)) - _e440) * (_e442 * 0.5f)));
    let _e446 = pixels;
    if (_e446 <= 1f) {
        return 1f;
    }
    let _e448 = pixels;
    weight_1 = smoothstep(1f, 4f, _e448);
    let _e450 = (*dpdx_);
    let _e451 = (*dpdy_);
    plane = cross(_e450, _e451);
    let _e453 = plane;
    let _e454 = plane;
    area_3 = dot(_e453, _e454);
    let _e456 = area_3;
    if (_e456 > 0.00000000000000000001f) {
        let _e458 = plane;
        let _e459 = area_3;
        local_31 = (_e458 * inverseSqrt(_e459));
    } else {
        let _e462 = (*n_17);
        local_31 = _e462;
    }
    let _e463 = local_31;
    plane = _e463;
    let _e464 = plane;
    let _e465 = (*l_7);
    if (dot(_e464, _e465) < 0f) {
        let _e468 = plane;
        plane = -(_e468);
    }
    let _e470 = reach_4;
    let _e472 = (*dpdx_);
    let _e474 = (*dpdy_);
    clearance = max((0.01f * _e470), (0.1f * min(length(_e472), length(_e474))));
    let _e479 = origin_3;
    let _e481 = unnamed_1.cameraViewProjection;
    let _e482 = plane;
    let _e483 = reach_4;
    let _e485 = (_e482 * (0.02f * _e483));
    start_3 = (_e479 + (_e481 * vec4<f32>(_e485.x, _e485.y, _e485.z, 0f)));
    k_5 = 1i;
    loop {
        let _e492 = k_5;
        if (_e492 <= 8i) {
            let _e494 = k_5;
            t_3 = (f32(_e494) / 8f);
            let _e497 = t_3;
            let _e498 = reach_4;
            let _e502 = unnamed.drawThin[3u];
            if ((_e497 * _e498) <= _e502) {
                continue;
            }
            let _e504 = start_3;
            let _e505 = delta;
            let _e506 = t_3;
            clip_4 = (_e504 + (_e505 * _e506));
            let _e510 = clip_4[3u];
            if (_e510 <= 0f) {
                break;
            }
            let _e512 = clip_4;
            let _e515 = clip_4[3u];
            ndc_5 = (_e512.xyz / vec3(_e515));
            let _e518 = ndc_5;
            let _e522 = any((abs(_e518.xy) > vec2<f32>(1f, 1f)));
            phi_2063_ = _e522;
            if !(_e522) {
                let _e525 = ndc_5[2u];
                phi_2063_ = (_e525 < 0f);
            }
            let _e528 = phi_2063_;
            phi_2070_ = _e528;
            if !(_e528) {
                let _e531 = ndc_5[2u];
                phi_2070_ = (_e531 > 1f);
            }
            let _e534 = phi_2070_;
            if _e534 {
                break;
            }
            let _e535 = ndc_5;
            let _e540 = size_6;
            let _e542 = size_6;
            let _e549 = size_6;
            uv_7 = ((floor(clamp((((_e535.xy * 0.5f) + vec2(0.5f)) * _e540), vec2<f32>(0f, 0f), (_e542 - vec2(1f)))) + vec2(0.5f)) / _e549);
            let _e551 = uv_7;
            center_1 = ((_e551 * 2f) - vec2(1f));
            let _e556 = uv_7[1u];
            uv_7[1u] = (1f - _e556);
            let _e559 = uv_7;
            let _e560 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e559, 0f);
            d_10 = _e560.x;
            let _e562 = d_10;
            let _e564 = ndc_5[2u];
            if (_e562 <= _e564) {
                continue;
            }
            let _e568 = unnamed.drawLayers[3u];
            let _e569 = (_e568 > 0.5f);
            phi_2123_ = _e569;
            if _e569 {
                let _e570 = d_10;
                phi_2123_ = ((bitcast<u32>(_e570) & 1u) != 0u);
            }
            let _e575 = phi_2123_;
            if _e575 {
                continue;
            }
            let _e576 = uv_7;
            let _e577 = size_6;
            let _e579 = gl_FragCoord_1;
            offset_1 = ((_e576 * _e577) - _e579.xy);
            let _e583 = gl_FragCoord_1[2u];
            let _e584 = (*depthSlope);
            let _e585 = offset_1;
            expected = (_e583 + dot(_e584, _e585));
            let _e588 = d_10;
            let _e589 = expected;
            let _e593 = gl_FragCoord_1[2u];
            let _e597 = offset_1[0u];
            let _e601 = offset_1[1u];
            if (abs((_e588 - _e589)) <= ((0.0000001f + (0.000002f * _e593)) * ((1f + abs(_e597)) + abs(_e601)))) {
                continue;
            }
            let _e607 = unnamed_1.cameraInverse;
            let _e608 = center_1;
            let _e609 = d_10;
            hit_3 = (_e607 * vec4<f32>(_e608.x, _e608.y, _e609, 1f));
            let _e615 = hit_3[3u];
            let _e616 = hit_3;
            let _e619 = (_e616.xyz / vec3(_e615));
            hit_3[0u] = _e619.x;
            hit_3[1u] = _e619.y;
            hit_3[2u] = _e619.z;
            let _e626 = hit_3;
            let _e628 = (*p_6);
            let _e630 = plane;
            let _e632 = clearance;
            if (dot((_e626.xyz - _e628), _e630) <= _e632) {
                continue;
            }
            let _e634 = (*p_6);
            let _e635 = plane;
            let _e637 = (*l_7);
            let _e638 = t_3;
            let _e641 = reach_4;
            q_3 = (_e634 + (((_e635 * 0.02f) + (_e637 * _e638)) * _e641));
            let _e645 = unnamed.camera;
            let _e647 = q_3;
            let _e650 = unnamed.camera;
            let _e652 = hit_3;
            gap_5 = (distance(_e645.xyz, _e647) - distance(_e650.xyz, _e652.xyz));
            let _e656 = gap_5;
            let _e657 = reach_4;
            let _e660 = gap_5;
            let _e661 = reach_4;
            if ((_e656 > (0.01f * _e657)) && (_e660 < _e661)) {
                let _e664 = k_5;
                let _e668 = weight_1;
                return mix(1f, (f32((_e664 - 1i)) / 8f), _e668);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e670 = k_5;
            k_5 = (_e670 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_8: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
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
    var local_32: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_5: vec2<f32>;
    var hi_5: vec2<f32>;
    var v_12: f32;
    var lightEnters_1: bool;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_11: f32;
    var local_33: f32;
    var param_206: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_34: f32;
    var param_207: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_35: f32;
    var param_208: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_36: f32;
    var param_209: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_37: f32;
    var param_210: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_38: f32;
    var param_211: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_39: f32;
    var param_212: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_40: f32;
    var param_213: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_41: f32;
    var param_214: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_42: f32;
    var param_215: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_43: f32;
    var param_216: f32;
    var offset_13: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;
    var d_22: f32;
    var local_44: f32;
    var param_217: f32;

    let _e436 = (*i_8);
    let _e439 = unnamed_1.cascadeTexels[_e436];
    texel_4 = _e439;
    let _e442 = unnamed_1.cascadeView[3u];
    count_4 = _e442;
    let _e443 = textureDimensions(shadowMapTexture, 0i);
    size_7 = f32(vec2<i32>(_e443).y);
    let _e449 = unnamed_1.cascadeSettings[1u];
    let _e450 = texel_4;
    let _e451 = size_7;
    let _e454 = size_7;
    radius = max((_e449 / (_e450 * _e451)), (1.5f / _e454));
    let _e457 = (*i_8);
    let _e460 = unnamed_1.cascadeMatrices[_e457];
    m_1 = _e460;
    let _e461 = m_1;
    let _e462 = (*p_7);
    let _e463 = (*n_18);
    let _e464 = texel_4;
    let _e467 = (_e462 + (_e463 * (1.4f * _e464)));
    c_9 = (_e461 * vec4<f32>(_e467.x, _e467.y, _e467.z, 1f));
    let _e473 = m_1;
    let _e474 = (*dpdx_1);
    ex = (_e473 * vec4<f32>(_e474.x, _e474.y, _e474.z, 0f)).xyz;
    let _e481 = m_1;
    let _e482 = (*dpdy_1);
    ey = (_e481 * vec4<f32>(_e482.x, _e482.y, _e482.z, 0f)).xyz;
    let _e489 = ex;
    ux = (_e489.xy * 0.5f);
    let _e492 = ey;
    uy = (_e492.xy * 0.5f);
    let _e495 = c_9;
    uv_8 = ((_e495.xy * 0.5f) + vec2(0.5f));
    let _e501 = uv_8[1u];
    uv_8[1u] = (1f - _e501);
    let _e505 = ux[1u];
    ux[1u] = -(_e505);
    let _e509 = uy[1u];
    uy[1u] = -(_e509);
    let _e513 = ux[0u];
    let _e515 = uy[1u];
    let _e518 = ux[1u];
    let _e520 = uy[0u];
    det = ((_e513 * _e515) - (_e518 * _e520));
    let _e523 = det;
    if (abs(_e523) > 0.00000000000001f) {
        let _e527 = ex[2u];
        let _e529 = uy[1u];
        let _e532 = ey[2u];
        let _e534 = ux[1u];
        let _e538 = ey[2u];
        let _e540 = ux[0u];
        let _e543 = ex[2u];
        let _e545 = uy[0u];
        let _e549 = det;
        local_32 = (vec2<f32>(((_e527 * _e529) - (_e532 * _e534)), ((_e538 * _e540) - (_e543 * _e545))) / vec2(_e549));
    } else {
        local_32 = vec2<f32>(0f, 0f);
    }
    let _e552 = local_32;
    slope_1 = _e552;
    let _e553 = radius;
    let _e555 = texel_4;
    let _e557 = size_7;
    let _e559 = (*i_8);
    let _e562 = unnamed_1.cascadeDepths[_e559];
    limit_2 = ((((4f * _e553) * _e555) * _e557) / _e562);
    let _e565 = c_9[2u];
    let _e566 = texel_4;
    let _e568 = (*i_8);
    let _e571 = unnamed_1.cascadeDepths[_e568];
    let _e574 = slope_1;
    let _e576 = size_7;
    let _e578 = limit_2;
    z_1 = ((_e565 - ((0.6f * _e566) / _e571)) - min((length(_e574) / _e576), _e578));
    let _e581 = size_7;
    lo_5 = vec2((0.5f / _e581));
    let _e584 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e584);
    v_12 = 0f;
    let _e586 = entersSurface_u0028_();
    lightEnters_1 = _e586;
    let _e587 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e587);
    let _e589 = uv_8;
    let _e590 = offset_2;
    let _e592 = lo_5;
    let _e593 = hi_5;
    q_4 = clamp((_e589 + _e590), _e592, _e593);
    let _e595 = z_1;
    let _e596 = slope_1;
    let _e597 = offset_2;
    let _e599 = limit_2;
    let _e601 = limit_2;
    plane_1 = (_e595 + clamp(dot(_e596, _e597), -(_e599), _e601));
    let _e604 = (*i_8);
    let _e607 = q_4[0u];
    let _e609 = count_4;
    let _e612 = q_4[1u];
    let _e614 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e604) + _e607) / _e609), _e612), 0f);
    d_11 = _e614.x;
    let _e616 = lightEnters_1;
    if _e616 {
        let _e617 = plane_1;
        let _e618 = d_11;
        let _e620 = (*i_8);
        let _e623 = unnamed_1.cascadeDepths[_e620];
        param_206 = ((_e617 - _e618) * _e623);
        let _e625 = pastOccluder_u0028_f1_u003b((&param_206));
        local_33 = _e625;
    } else {
        let _e626 = plane_1;
        let _e627 = d_11;
        local_33 = step(_e626, _e627);
    }
    let _e629 = local_33;
    let _e630 = v_12;
    v_12 = (_e630 + _e629);
    let _e632 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e632);
    let _e634 = uv_8;
    let _e635 = offset_3;
    let _e637 = lo_5;
    let _e638 = hi_5;
    q_5 = clamp((_e634 + _e635), _e637, _e638);
    let _e640 = z_1;
    let _e641 = slope_1;
    let _e642 = offset_3;
    let _e644 = limit_2;
    let _e646 = limit_2;
    plane_2 = (_e640 + clamp(dot(_e641, _e642), -(_e644), _e646));
    let _e649 = (*i_8);
    let _e652 = q_5[0u];
    let _e654 = count_4;
    let _e657 = q_5[1u];
    let _e659 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e649) + _e652) / _e654), _e657), 0f);
    d_12 = _e659.x;
    let _e661 = lightEnters_1;
    if _e661 {
        let _e662 = plane_2;
        let _e663 = d_12;
        let _e665 = (*i_8);
        let _e668 = unnamed_1.cascadeDepths[_e665];
        param_207 = ((_e662 - _e663) * _e668);
        let _e670 = pastOccluder_u0028_f1_u003b((&param_207));
        local_34 = _e670;
    } else {
        let _e671 = plane_2;
        let _e672 = d_12;
        local_34 = step(_e671, _e672);
    }
    let _e674 = local_34;
    let _e675 = v_12;
    v_12 = (_e675 + _e674);
    let _e677 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e677);
    let _e679 = uv_8;
    let _e680 = offset_4;
    let _e682 = lo_5;
    let _e683 = hi_5;
    q_6 = clamp((_e679 + _e680), _e682, _e683);
    let _e685 = z_1;
    let _e686 = slope_1;
    let _e687 = offset_4;
    let _e689 = limit_2;
    let _e691 = limit_2;
    plane_3 = (_e685 + clamp(dot(_e686, _e687), -(_e689), _e691));
    let _e694 = (*i_8);
    let _e697 = q_6[0u];
    let _e699 = count_4;
    let _e702 = q_6[1u];
    let _e704 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e694) + _e697) / _e699), _e702), 0f);
    d_13 = _e704.x;
    let _e706 = lightEnters_1;
    if _e706 {
        let _e707 = plane_3;
        let _e708 = d_13;
        let _e710 = (*i_8);
        let _e713 = unnamed_1.cascadeDepths[_e710];
        param_208 = ((_e707 - _e708) * _e713);
        let _e715 = pastOccluder_u0028_f1_u003b((&param_208));
        local_35 = _e715;
    } else {
        let _e716 = plane_3;
        let _e717 = d_13;
        local_35 = step(_e716, _e717);
    }
    let _e719 = local_35;
    let _e720 = v_12;
    v_12 = (_e720 + _e719);
    let _e722 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e722);
    let _e724 = uv_8;
    let _e725 = offset_5;
    let _e727 = lo_5;
    let _e728 = hi_5;
    q_7 = clamp((_e724 + _e725), _e727, _e728);
    let _e730 = z_1;
    let _e731 = slope_1;
    let _e732 = offset_5;
    let _e734 = limit_2;
    let _e736 = limit_2;
    plane_4 = (_e730 + clamp(dot(_e731, _e732), -(_e734), _e736));
    let _e739 = (*i_8);
    let _e742 = q_7[0u];
    let _e744 = count_4;
    let _e747 = q_7[1u];
    let _e749 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e739) + _e742) / _e744), _e747), 0f);
    d_14 = _e749.x;
    let _e751 = lightEnters_1;
    if _e751 {
        let _e752 = plane_4;
        let _e753 = d_14;
        let _e755 = (*i_8);
        let _e758 = unnamed_1.cascadeDepths[_e755];
        param_209 = ((_e752 - _e753) * _e758);
        let _e760 = pastOccluder_u0028_f1_u003b((&param_209));
        local_36 = _e760;
    } else {
        let _e761 = plane_4;
        let _e762 = d_14;
        local_36 = step(_e761, _e762);
    }
    let _e764 = local_36;
    let _e765 = v_12;
    v_12 = (_e765 + _e764);
    let _e767 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e767);
    let _e769 = uv_8;
    let _e770 = offset_6;
    let _e772 = lo_5;
    let _e773 = hi_5;
    q_8 = clamp((_e769 + _e770), _e772, _e773);
    let _e775 = z_1;
    let _e776 = slope_1;
    let _e777 = offset_6;
    let _e779 = limit_2;
    let _e781 = limit_2;
    plane_5 = (_e775 + clamp(dot(_e776, _e777), -(_e779), _e781));
    let _e784 = (*i_8);
    let _e787 = q_8[0u];
    let _e789 = count_4;
    let _e792 = q_8[1u];
    let _e794 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e784) + _e787) / _e789), _e792), 0f);
    d_15 = _e794.x;
    let _e796 = lightEnters_1;
    if _e796 {
        let _e797 = plane_5;
        let _e798 = d_15;
        let _e800 = (*i_8);
        let _e803 = unnamed_1.cascadeDepths[_e800];
        param_210 = ((_e797 - _e798) * _e803);
        let _e805 = pastOccluder_u0028_f1_u003b((&param_210));
        local_37 = _e805;
    } else {
        let _e806 = plane_5;
        let _e807 = d_15;
        local_37 = step(_e806, _e807);
    }
    let _e809 = local_37;
    let _e810 = v_12;
    v_12 = (_e810 + _e809);
    let _e812 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e812);
    let _e814 = uv_8;
    let _e815 = offset_7;
    let _e817 = lo_5;
    let _e818 = hi_5;
    q_9 = clamp((_e814 + _e815), _e817, _e818);
    let _e820 = z_1;
    let _e821 = slope_1;
    let _e822 = offset_7;
    let _e824 = limit_2;
    let _e826 = limit_2;
    plane_6 = (_e820 + clamp(dot(_e821, _e822), -(_e824), _e826));
    let _e829 = (*i_8);
    let _e832 = q_9[0u];
    let _e834 = count_4;
    let _e837 = q_9[1u];
    let _e839 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e829) + _e832) / _e834), _e837), 0f);
    d_16 = _e839.x;
    let _e841 = lightEnters_1;
    if _e841 {
        let _e842 = plane_6;
        let _e843 = d_16;
        let _e845 = (*i_8);
        let _e848 = unnamed_1.cascadeDepths[_e845];
        param_211 = ((_e842 - _e843) * _e848);
        let _e850 = pastOccluder_u0028_f1_u003b((&param_211));
        local_38 = _e850;
    } else {
        let _e851 = plane_6;
        let _e852 = d_16;
        local_38 = step(_e851, _e852);
    }
    let _e854 = local_38;
    let _e855 = v_12;
    v_12 = (_e855 + _e854);
    let _e857 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e857);
    let _e859 = uv_8;
    let _e860 = offset_8;
    let _e862 = lo_5;
    let _e863 = hi_5;
    q_10 = clamp((_e859 + _e860), _e862, _e863);
    let _e865 = z_1;
    let _e866 = slope_1;
    let _e867 = offset_8;
    let _e869 = limit_2;
    let _e871 = limit_2;
    plane_7 = (_e865 + clamp(dot(_e866, _e867), -(_e869), _e871));
    let _e874 = (*i_8);
    let _e877 = q_10[0u];
    let _e879 = count_4;
    let _e882 = q_10[1u];
    let _e884 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e874) + _e877) / _e879), _e882), 0f);
    d_17 = _e884.x;
    let _e886 = lightEnters_1;
    if _e886 {
        let _e887 = plane_7;
        let _e888 = d_17;
        let _e890 = (*i_8);
        let _e893 = unnamed_1.cascadeDepths[_e890];
        param_212 = ((_e887 - _e888) * _e893);
        let _e895 = pastOccluder_u0028_f1_u003b((&param_212));
        local_39 = _e895;
    } else {
        let _e896 = plane_7;
        let _e897 = d_17;
        local_39 = step(_e896, _e897);
    }
    let _e899 = local_39;
    let _e900 = v_12;
    v_12 = (_e900 + _e899);
    let _e902 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e902);
    let _e904 = uv_8;
    let _e905 = offset_9;
    let _e907 = lo_5;
    let _e908 = hi_5;
    q_11 = clamp((_e904 + _e905), _e907, _e908);
    let _e910 = z_1;
    let _e911 = slope_1;
    let _e912 = offset_9;
    let _e914 = limit_2;
    let _e916 = limit_2;
    plane_8 = (_e910 + clamp(dot(_e911, _e912), -(_e914), _e916));
    let _e919 = (*i_8);
    let _e922 = q_11[0u];
    let _e924 = count_4;
    let _e927 = q_11[1u];
    let _e929 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e919) + _e922) / _e924), _e927), 0f);
    d_18 = _e929.x;
    let _e931 = lightEnters_1;
    if _e931 {
        let _e932 = plane_8;
        let _e933 = d_18;
        let _e935 = (*i_8);
        let _e938 = unnamed_1.cascadeDepths[_e935];
        param_213 = ((_e932 - _e933) * _e938);
        let _e940 = pastOccluder_u0028_f1_u003b((&param_213));
        local_40 = _e940;
    } else {
        let _e941 = plane_8;
        let _e942 = d_18;
        local_40 = step(_e941, _e942);
    }
    let _e944 = local_40;
    let _e945 = v_12;
    v_12 = (_e945 + _e944);
    let _e947 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e947);
    let _e949 = uv_8;
    let _e950 = offset_10;
    let _e952 = lo_5;
    let _e953 = hi_5;
    q_12 = clamp((_e949 + _e950), _e952, _e953);
    let _e955 = z_1;
    let _e956 = slope_1;
    let _e957 = offset_10;
    let _e959 = limit_2;
    let _e961 = limit_2;
    plane_9 = (_e955 + clamp(dot(_e956, _e957), -(_e959), _e961));
    let _e964 = (*i_8);
    let _e967 = q_12[0u];
    let _e969 = count_4;
    let _e972 = q_12[1u];
    let _e974 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e964) + _e967) / _e969), _e972), 0f);
    d_19 = _e974.x;
    let _e976 = lightEnters_1;
    if _e976 {
        let _e977 = plane_9;
        let _e978 = d_19;
        let _e980 = (*i_8);
        let _e983 = unnamed_1.cascadeDepths[_e980];
        param_214 = ((_e977 - _e978) * _e983);
        let _e985 = pastOccluder_u0028_f1_u003b((&param_214));
        local_41 = _e985;
    } else {
        let _e986 = plane_9;
        let _e987 = d_19;
        local_41 = step(_e986, _e987);
    }
    let _e989 = local_41;
    let _e990 = v_12;
    v_12 = (_e990 + _e989);
    let _e992 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e992);
    let _e994 = uv_8;
    let _e995 = offset_11;
    let _e997 = lo_5;
    let _e998 = hi_5;
    q_13 = clamp((_e994 + _e995), _e997, _e998);
    let _e1000 = z_1;
    let _e1001 = slope_1;
    let _e1002 = offset_11;
    let _e1004 = limit_2;
    let _e1006 = limit_2;
    plane_10 = (_e1000 + clamp(dot(_e1001, _e1002), -(_e1004), _e1006));
    let _e1009 = (*i_8);
    let _e1012 = q_13[0u];
    let _e1014 = count_4;
    let _e1017 = q_13[1u];
    let _e1019 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1009) + _e1012) / _e1014), _e1017), 0f);
    d_20 = _e1019.x;
    let _e1021 = lightEnters_1;
    if _e1021 {
        let _e1022 = plane_10;
        let _e1023 = d_20;
        let _e1025 = (*i_8);
        let _e1028 = unnamed_1.cascadeDepths[_e1025];
        param_215 = ((_e1022 - _e1023) * _e1028);
        let _e1030 = pastOccluder_u0028_f1_u003b((&param_215));
        local_42 = _e1030;
    } else {
        let _e1031 = plane_10;
        let _e1032 = d_20;
        local_42 = step(_e1031, _e1032);
    }
    let _e1034 = local_42;
    let _e1035 = v_12;
    v_12 = (_e1035 + _e1034);
    let _e1037 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1037);
    let _e1039 = uv_8;
    let _e1040 = offset_12;
    let _e1042 = lo_5;
    let _e1043 = hi_5;
    q_14 = clamp((_e1039 + _e1040), _e1042, _e1043);
    let _e1045 = z_1;
    let _e1046 = slope_1;
    let _e1047 = offset_12;
    let _e1049 = limit_2;
    let _e1051 = limit_2;
    plane_11 = (_e1045 + clamp(dot(_e1046, _e1047), -(_e1049), _e1051));
    let _e1054 = (*i_8);
    let _e1057 = q_14[0u];
    let _e1059 = count_4;
    let _e1062 = q_14[1u];
    let _e1064 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1054) + _e1057) / _e1059), _e1062), 0f);
    d_21 = _e1064.x;
    let _e1066 = lightEnters_1;
    if _e1066 {
        let _e1067 = plane_11;
        let _e1068 = d_21;
        let _e1070 = (*i_8);
        let _e1073 = unnamed_1.cascadeDepths[_e1070];
        param_216 = ((_e1067 - _e1068) * _e1073);
        let _e1075 = pastOccluder_u0028_f1_u003b((&param_216));
        local_43 = _e1075;
    } else {
        let _e1076 = plane_11;
        let _e1077 = d_21;
        local_43 = step(_e1076, _e1077);
    }
    let _e1079 = local_43;
    let _e1080 = v_12;
    v_12 = (_e1080 + _e1079);
    let _e1082 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1082);
    let _e1084 = uv_8;
    let _e1085 = offset_13;
    let _e1087 = lo_5;
    let _e1088 = hi_5;
    q_15 = clamp((_e1084 + _e1085), _e1087, _e1088);
    let _e1090 = z_1;
    let _e1091 = slope_1;
    let _e1092 = offset_13;
    let _e1094 = limit_2;
    let _e1096 = limit_2;
    plane_12 = (_e1090 + clamp(dot(_e1091, _e1092), -(_e1094), _e1096));
    let _e1099 = (*i_8);
    let _e1102 = q_15[0u];
    let _e1104 = count_4;
    let _e1107 = q_15[1u];
    let _e1109 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1099) + _e1102) / _e1104), _e1107), 0f);
    d_22 = _e1109.x;
    let _e1111 = lightEnters_1;
    if _e1111 {
        let _e1112 = plane_12;
        let _e1113 = d_22;
        let _e1115 = (*i_8);
        let _e1118 = unnamed_1.cascadeDepths[_e1115];
        param_217 = ((_e1112 - _e1113) * _e1118);
        let _e1120 = pastOccluder_u0028_f1_u003b((&param_217));
        local_44 = _e1120;
    } else {
        let _e1121 = plane_12;
        let _e1122 = d_22;
        local_44 = step(_e1121, _e1122);
    }
    let _e1124 = local_44;
    let _e1125 = v_12;
    v_12 = (_e1125 + _e1124);
    let _e1127 = v_12;
    return (_e1127 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_19: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_13: f32;
    var param_218: i32;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_45: f32;
    var local_46: f32;
    var param_223: i32;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;

    let _e363 = (*p_8);
    let _e365 = unnamed.camera;
    let _e369 = unnamed_1.cascadeView;
    depth = dot((_e363 - _e365.xyz), _e369.xyz);
    let _e374 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e374);
    let _e378 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e378;
    i_9 = 0i;
    loop {
        let _e379 = i_9;
        if (_e379 < 4i) {
            let _e381 = i_9;
            let _e382 = count_5;
            if (_e381 >= _e382) {
                break;
            }
            let _e384 = i_9;
            let _e387 = unnamed_1.cascadeSplits[_e384];
            split = _e387;
            let _e388 = depth;
            let _e389 = split;
            if (_e388 <= _e389) {
                let _e391 = i_9;
                param_218 = _e391;
                let _e392 = (*p_8);
                param_219 = _e392;
                let _e393 = (*n_19);
                param_220 = _e393;
                let _e394 = (*dpdx_2);
                param_221 = _e394;
                let _e395 = (*dpdy_2);
                param_222 = _e395;
                let _e396 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222));
                v_13 = _e396;
                let _e397 = split;
                let _e398 = previous_1;
                let _e402 = unnamed_1.cascadeSettings[0u];
                band = ((_e397 - _e398) * _e402);
                let _e404 = band;
                if (_e404 > 0f) {
                    let _e406 = split;
                    let _e407 = band;
                    let _e409 = split;
                    let _e410 = depth;
                    local_45 = smoothstep((_e406 - _e407), _e409, _e410);
                } else {
                    local_45 = 0f;
                }
                let _e412 = local_45;
                f_7 = _e412;
                let _e413 = f_7;
                if (_e413 > 0f) {
                    let _e415 = v_13;
                    let _e416 = i_9;
                    let _e418 = count_5;
                    if ((_e416 + 1i) < _e418) {
                        let _e420 = i_9;
                        param_223 = (_e420 + 1i);
                        let _e422 = (*p_8);
                        param_224 = _e422;
                        let _e423 = (*n_19);
                        param_225 = _e423;
                        let _e424 = (*dpdx_2);
                        param_226 = _e424;
                        let _e425 = (*dpdy_2);
                        param_227 = _e425;
                        let _e426 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_223), (&param_224), (&param_225), (&param_226), (&param_227));
                        local_46 = _e426;
                    } else {
                        local_46 = 1f;
                    }
                    let _e427 = local_46;
                    let _e428 = f_7;
                    v_13 = mix(_e415, _e427, _e428);
                }
                let _e430 = v_13;
                return _e430;
            }
            let _e431 = split;
            previous_1 = _e431;
            continue;
        } else {
            break;
        }
        continuing {
            let _e432 = i_9;
            i_9 = (_e432 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_23: f32;
    var local_47: f32;
    var param_228: f32;

    let _e345 = (*uv_9);
    let _e346 = textureSample(shadowMapTexture, shadowMapSampler, _e345);
    d_23 = _e346.x;
    let _e348 = entersSurface_u0028_();
    if _e348 {
        let _e349 = (*z_2);
        let _e350 = d_23;
        let _e352 = (*range_1);
        param_228 = ((_e349 - _e350) * _e352);
        let _e354 = pastOccluder_u0028_f1_u003b((&param_228));
        local_47 = _e354;
    } else {
        let _e355 = (*z_2);
        let _e356 = d_23;
        local_47 = step(_e355, _e356);
    }
    let _e358 = local_47;
    return _e358;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_24: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_14: f32;
    var param_229: f32;
    var param_230: vec2<f32>;
    var param_231: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_232: f32;
    var param_233: vec2<f32>;
    var param_234: f32;
    var param_235: f32;
    var param_236: vec2<f32>;
    var param_237: f32;
    var param_238: f32;
    var param_239: vec2<f32>;
    var param_240: f32;
    var param_241: f32;
    var param_242: vec2<f32>;
    var param_243: f32;
    var phi_710_: bool;
    var phi_717_: bool;

    let _e363 = (*p_9);
    let _e365 = (*p_9);
    edge_4 = min(_e363.xy, (vec2(1f) - _e365.xy));
    let _e371 = edge_4[0u];
    let _e373 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e371, _e373));
    let _e376 = fade_1;
    let _e377 = (_e376 == 0f);
    phi_710_ = _e377;
    if !(_e377) {
        let _e380 = (*p_9)[2u];
        phi_710_ = (_e380 < 0f);
    }
    let _e383 = phi_710_;
    phi_717_ = _e383;
    if !(_e383) {
        let _e386 = (*p_9)[2u];
        phi_717_ = (_e386 > 1f);
    }
    let _e389 = phi_717_;
    if _e389 {
        return 1f;
    }
    let _e390 = textureDimensions(shadowMapTexture, 0i);
    d_24 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e390)));
    let _e396 = (*p_9)[2u];
    z_3 = (_e396 - 0.00024f);
    range_2 = 0f;
    let _e401 = unnamed.drawLightProjection[0][2u];
    let _e405 = unnamed.drawLightProjection[1][2u];
    let _e409 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e401, _e405, _e409)), 0.000001f));
    let _e414 = z_3;
    param_229 = _e414;
    let _e415 = (*p_9);
    param_230 = _e415.xy;
    let _e417 = range_2;
    param_231 = _e417;
    let _e418 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_229), (&param_230), (&param_231));
    v_14 = _e418;
    let _e419 = d_24;
    a_5 = (_e419 * vec2<f32>(0.53f, 1.23f));
    let _e421 = d_24;
    b_4 = (_e421 * vec2<f32>(1.23f, -0.53f));
    let _e423 = (*p_9);
    let _e425 = a_5;
    let _e427 = z_3;
    param_232 = _e427;
    param_233 = (_e423.xy + _e425);
    let _e428 = range_2;
    param_234 = _e428;
    let _e429 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_232), (&param_233), (&param_234));
    let _e430 = (*p_9);
    let _e432 = a_5;
    let _e434 = z_3;
    param_235 = _e434;
    param_236 = (_e430.xy - _e432);
    let _e435 = range_2;
    param_237 = _e435;
    let _e436 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_235), (&param_236), (&param_237));
    let _e438 = v_14;
    v_14 = (_e438 + (_e429 + _e436));
    let _e440 = (*p_9);
    let _e442 = b_4;
    let _e444 = z_3;
    param_238 = _e444;
    param_239 = (_e440.xy + _e442);
    let _e445 = range_2;
    param_240 = _e445;
    let _e446 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_238), (&param_239), (&param_240));
    let _e447 = (*p_9);
    let _e449 = b_4;
    let _e451 = z_3;
    param_241 = _e451;
    param_242 = (_e447.xy - _e449);
    let _e452 = range_2;
    param_243 = _e452;
    let _e453 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_241), (&param_242), (&param_243));
    let _e455 = v_14;
    v_14 = (_e455 + (_e446 + _e453));
    let _e457 = v_14;
    let _e459 = fade_1;
    return mix(1f, (_e457 * 0.2f), _e459);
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
    var n_20: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_48: f32;
    var local_49: f32;
    var param_244: vec4<f32>;
    var param_245: vec4<f32>;
    var param_246: f32;
    var phi_2599_: bool;
    var phi_2638_: bool;
    var phi_2649_: bool;

    phi_2599_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e361 = unnamed_1.smokeMap[3i][2u];
        phi_2599_ = (_e361 < 0.5f);
    }
    let _e364 = phi_2599_;
    if _e364 {
        return 1f;
    }
    let _e367 = unnamed_1.smokeMap[2i];
    let _e368 = (*p_10);
    at_11 = dot(_e367, vec4<f32>(_e368.x, _e368.y, _e368.z, 1f));
    let _e376 = unnamed_1.smokeMap[0i];
    let _e377 = (*p_10);
    let _e385 = unnamed_1.smokeMap[1i];
    let _e386 = (*p_10);
    uv_10 = vec2<f32>(dot(_e376, vec4<f32>(_e377.x, _e377.y, _e377.z, 1f)), dot(_e385, vec4<f32>(_e386.x, _e386.y, _e386.z, 1f)));
    let _e393 = at_11;
    let _e394 = (_e393 <= 0f);
    phi_2638_ = _e394;
    if !(_e394) {
        let _e396 = uv_10;
        phi_2638_ = any((_e396 < vec2<f32>(0f, 0f)));
    }
    let _e400 = phi_2638_;
    phi_2649_ = _e400;
    if !(_e400) {
        let _e402 = uv_10;
        let _e406 = unnamed_1.smokeMap[3i][1u];
        phi_2649_ = any((_e402 >= vec2((_e406 - 1f))));
    }
    let _e412 = phi_2649_;
    if _e412 {
        return 1f;
    }
    let _e413 = uv_10;
    a_6 = vec2<i32>(_e413);
    side_4 = vec2<i32>(2i, 1i);
    let _e418 = unnamed_1.smokeMap[3i][0u];
    let _e421 = a_6;
    let _e422 = side_4;
    corner_1 = (vec2<i32>(i32(_e418), 0i) + (_e421 * _e422));
    let _e425 = uv_10;
    let _e426 = a_6;
    f_8 = (_e425 - vec2<f32>(_e426));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_20 = 0i;
    loop {
        let _e429 = n_20;
        if (_e429 < 4i) {
            let _e431 = n_20;
            let _e433 = n_20;
            smokeStep_1 = vec2<i32>((_e431 & 1i), (_e433 >> u32(1i)));
            let _e437 = corner_1;
            let _e438 = smokeStep_1;
            let _e439 = side_4;
            texel_5 = (_e437 + (_e438 * _e439));
            let _e443 = smokeStep_1[0u];
            if (_e443 == 1i) {
                let _e446 = f_8[0u];
                local_48 = _e446;
            } else {
                let _e448 = f_8[0u];
                local_48 = (1f - _e448);
            }
            let _e450 = local_48;
            let _e452 = smokeStep_1[1u];
            if (_e452 == 1i) {
                let _e455 = f_8[1u];
                local_49 = _e455;
            } else {
                let _e457 = f_8[1u];
                local_49 = (1f - _e457);
            }
            let _e459 = local_49;
            share_2 = (_e450 * _e459);
            let _e461 = share_2;
            let _e462 = texel_5;
            let _e463 = textureLoad(localLightDataTexture, _e462, 0i);
            let _e465 = smokeNear_2;
            smokeNear_2 = (_e465 + (_e463 * _e461));
            let _e467 = share_2;
            let _e468 = texel_5;
            let _e470 = textureLoad(localLightDataTexture, (_e468 + vec2<i32>(1i, 0i)), 0i);
            let _e472 = smokeFar_2;
            smokeFar_2 = (_e472 + (_e470 * _e467));
            continue;
        } else {
            break;
        }
        continuing {
            let _e474 = n_20;
            n_20 = (_e474 + 1i);
        }
    }
    let _e476 = smokeNear_2;
    param_244 = _e476;
    let _e477 = smokeFar_2;
    param_245 = _e477;
    let _e478 = at_11;
    param_246 = _e478;
    let _e479 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_244), (&param_245), (&param_246));
    return _e479;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_12: vec2<f32>;
    var side_5: vec2<f32>;
    var inside_5: f32;
    var light_9: f32;
    var texel_6: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_50: f32;
    var phi_2335_: bool;
    var phi_2342_: bool;
    var phi_2349_: bool;

    phi_2335_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e355 = (*layer_4)[1u];
        phi_2335_ = (_e355 <= 0f);
    }
    let _e358 = phi_2335_;
    phi_2342_ = _e358;
    if !(_e358) {
        let _e361 = (*map)[3u];
        phi_2342_ = (_e361 <= 0f);
    }
    let _e364 = phi_2342_;
    phi_2349_ = _e364;
    if !(_e364) {
        let _e367 = (*l_8)[1u];
        phi_2349_ = (_e367 <= 0.01f);
    }
    let _e370 = phi_2349_;
    if _e370 {
        return 1f;
    }
    let _e372 = (*p_11)[1u];
    let _e374 = (*layer_4)[0u];
    let _e377 = (*layer_4)[1u];
    h_7 = max(((_e372 - _e374) / _e377), 0f);
    let _e380 = h_7;
    if (_e380 >= 1f) {
        return 1f;
    }
    let _e382 = (*p_11);
    let _e384 = (*l_8);
    let _e387 = (*layer_4)[0u];
    let _e389 = (*p_11)[1u];
    let _e392 = (*l_8)[1u];
    let _e396 = (*layer_4);
    let _e400 = (*map)[0u];
    at_12 = ((((_e382.xz + (_e384.xz * ((_e387 - _e389) / _e392))) - _e396.zw) * _e400) - vec2(0.5f));
    let _e404 = at_12;
    side_5 = abs(((_e404 / vec2(127.5f)) - vec2(1f)));
    let _e411 = side_5[0u];
    let _e413 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e411, _e413)));
    let _e418 = (*map)[2u];
    light_9 = _e418;
    let _e419 = inside_5;
    if (_e419 > 0f) {
        let _e421 = at_12;
        let _e424 = (*map)[1u];
        texel_6 = (vec2<i32>(_e421) + vec2<i32>(i32(_e424), 0i));
        let _e428 = at_12;
        f_9 = fract(_e428);
        let _e430 = texel_6;
        let _e431 = textureLoad(localLightDataTexture, _e430, 0i);
        let _e432 = texel_6;
        let _e434 = textureLoad(localLightDataTexture, (_e432 + vec2<i32>(1i, 0i)), 0i);
        let _e436 = f_9[0u];
        let _e439 = texel_6;
        let _e441 = textureLoad(localLightDataTexture, (_e439 + vec2<i32>(0i, 1i)), 0i);
        let _e442 = texel_6;
        let _e444 = textureLoad(localLightDataTexture, (_e442 + vec2<i32>(1i, 1i)), 0i);
        let _e446 = f_9[0u];
        let _e450 = f_9[1u];
        depth_1 = mix(mix(_e431, _e434, vec4(_e436)), mix(_e441, _e444, vec4(_e446)), vec4(_e450));
        let _e453 = h_7;
        part_1 = i32((4f * _e453));
        let _e456 = light_9;
        let _e457 = part_1;
        let _e459 = depth_1[_e457];
        let _e460 = part_1;
        if (_e460 < 3i) {
            let _e462 = part_1;
            let _e465 = depth_1[(_e462 + 1i)];
            local_50 = _e465;
        } else {
            local_50 = 0f;
        }
        let _e466 = local_50;
        let _e467 = h_7;
        let _e473 = inside_5;
        light_9 = mix(_e456, exp(-(mix(_e459, _e466, fract((4f * _e467))))), _e473);
    }
    let _e475 = light_9;
    let _e477 = (*map)[3u];
    return mix(1f, _e475, _e477);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_21: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_9: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var clouds: f32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec4<f32>;
    var param_252: vec4<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var b_5: vec3<f32>;
    var local_51: vec3<f32>;
    var lightEnters_2: bool;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var mapped: f32;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var local_52: f32;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec2<f32>;
    var phi_3038_: bool;

    let _e380 = unnamed.sun;
    param_247 = _e380.xyz;
    param_248 = vec3<f32>(0f, 0f, 0f);
    let _e382 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_247), (&param_248));
    l_9 = _e382;
    let _e383 = world_1;
    param_249 = _e383;
    let _e384 = l_9;
    param_250 = _e384;
    let _e386 = unnamed_1.cloudLayer;
    param_251 = _e386;
    let _e388 = unnamed_1.cloudMap;
    param_252 = _e388;
    let _e389 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_249), (&param_250), (&param_251), (&param_252));
    clouds = _e389;
    let _e390 = world_1;
    let _e391 = smokeBall;
    let _e395 = smokeBall[3u];
    let _e396 = l_9;
    param_253 = ((_e390 + _e391.xyz) + (_e396 * _e395));
    let _e399 = smokeSun_u0028_vf3_u003b((&param_253));
    let _e400 = clouds;
    clouds = (_e400 * _e399);
    let _e404 = unnamed.drawLayers[2u];
    if (_e404 > 0.5f) {
        let _e406 = clouds;
        return _e406;
    }
    phi_3038_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e410 = unnamed_1.cascadeView[3u];
        phi_3038_ = (_e410 < 0.5f);
    }
    let _e413 = phi_3038_;
    if _e413 {
        let _e414 = entersSurface_u0028_();
        if _e414 {
            let _e416 = unnamed.drawLightProjection;
            let _e417 = world_1;
            let _e418 = shadowOffset;
            let _e419 = (_e417 + _e418);
            param_254 = (((_e416 * vec4<f32>(_e419.x, _e419.y, _e419.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e428 = visibility_u0028_vf3_u003b((&param_254));
            let _e429 = clouds;
            return (_e428 * _e429);
        }
        let _e431 = (*through);
        if (_e431 > 0f) {
            let _e433 = shadowCoord_1;
            let _e435 = unnamed.drawLightProjection;
            let _e436 = l_9;
            let _e437 = (*through);
            let _e438 = (_e436 * _e437);
            param_255 = (_e433 + ((_e435 * vec4<f32>(_e438.x, _e438.y, _e438.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e447 = visibility_u0028_vf3_u003b((&param_255));
            let _e448 = clouds;
            return (_e447 * _e448);
        }
        let _e450 = shadowCoord_1;
        param_256 = _e450;
        let _e451 = visibility_u0028_vf3_u003b((&param_256));
        let _e452 = clouds;
        return (_e451 * _e452);
    }
    let _e454 = (*n_21);
    let _e455 = l_9;
    if (dot(_e454, _e455) < 0f) {
        let _e458 = (*n_21);
        local_51 = -(_e458);
    } else {
        let _e460 = (*n_21);
        local_51 = _e460;
    }
    let _e461 = local_51;
    b_5 = _e461;
    let _e462 = entersSurface_u0028_();
    lightEnters_2 = _e462;
    let _e463 = lightEnters_2;
    if _e463 {
        let _e464 = world_1;
        let _e465 = shadowOffset;
        param_257 = (_e464 + _e465);
        let _e467 = l_9;
        param_258 = _e467;
        let _e468 = (*dpdx_3);
        param_259 = _e468;
        let _e469 = (*dpdy_3);
        param_260 = _e469;
        let _e470 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_257), (&param_258), (&param_259), (&param_260));
        let _e471 = clouds;
        return (_e470 * _e471);
    }
    let _e473 = (*through);
    if (_e473 > 0f) {
        let _e475 = world_1;
        let _e476 = l_9;
        let _e477 = (*through);
        param_261 = (_e475 + (_e476 * _e477));
        let _e480 = b_5;
        param_262 = _e480;
        let _e481 = (*dpdx_3);
        param_263 = _e481;
        let _e482 = (*dpdy_3);
        param_264 = _e482;
        let _e483 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_261), (&param_262), (&param_263), (&param_264));
        let _e484 = clouds;
        return (_e483 * _e484);
    }
    let _e486 = world_1;
    param_265 = _e486;
    let _e487 = b_5;
    param_266 = _e487;
    let _e488 = (*dpdx_3);
    param_267 = _e488;
    let _e489 = (*dpdy_3);
    param_268 = _e489;
    let _e490 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_265), (&param_266), (&param_267), (&param_268));
    mapped = _e490;
    let _e491 = mapped;
    if (_e491 > 0f) {
        let _e493 = mapped;
        let _e494 = world_1;
        param_269 = _e494;
        let _e495 = b_5;
        param_270 = _e495;
        let _e496 = l_9;
        param_271 = _e496;
        let _e497 = (*dpdx_3);
        param_272 = _e497;
        let _e498 = (*dpdy_3);
        param_273 = _e498;
        let _e499 = (*depthSlope_1);
        param_274 = _e499;
        let _e500 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274));
        let _e502 = clouds;
        local_52 = ((_e493 * _e500) * _e502);
    } else {
        local_52 = 0f;
    }
    let _e504 = local_52;
    return _e504;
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
    var dx_1: vec3<f32>;
    var dz: vec3<f32>;
    var first_3: vec2<i32>;
    var track: vec3<f32>;
    var z_4: i32;
    var x_3: i32;
    var texel_7: vec2<i32>;
    var pair: vec4<f32>;
    var level_4: vec2<f32>;
    var local_53: vec2<f32>;

    let _e361 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e361;
    let _e362 = (*p_12);
    let _e367 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e362.xz / vec2(_e367));
    let _e370 = at_13;
    let _e373 = unnamed_1.snowTracks[0i];
    inside_6 = (_e370 - _e373.xy);
    let _e376 = inside_6;
    let _e377 = side_6;
    let _e378 = inside_6;
    border = min(_e376, (vec2(_e377) - _e378));
    let _e383 = border[0u];
    let _e385 = border[1u];
    if (min(_e383, _e385) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e388 = at_13;
    center_2 = floor(_e388);
    let _e390 = at_13;
    let _e391 = center_2;
    f_10 = (_e390 - _e391);
    let _e394 = f_10[0u];
    let _e398 = f_10[0u];
    let _e402 = f_10[0u];
    let _e405 = f_10[0u];
    let _e407 = f_10[0u];
    let _e411 = f_10[0u];
    let _e414 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e394)) * (1f - _e398)), ((0.5f + _e402) - (_e405 * _e407)), ((0.5f * _e411) * _e414));
    let _e418 = f_10[1u];
    let _e422 = f_10[1u];
    let _e426 = f_10[1u];
    let _e429 = f_10[1u];
    let _e431 = f_10[1u];
    let _e435 = f_10[1u];
    let _e438 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e418)) * (1f - _e422)), ((0.5f + _e426) - (_e429 * _e431)), ((0.5f * _e435) * _e438));
    let _e442 = f_10[0u];
    let _e445 = f_10[0u];
    let _e449 = f_10[0u];
    dx_1 = vec3<f32>((_e442 - 1f), (1f - (2f * _e445)), _e449);
    let _e452 = f_10[1u];
    let _e455 = f_10[1u];
    let _e459 = f_10[1u];
    dz = vec3<f32>((_e452 - 1f), (1f - (2f * _e455)), _e459);
    let _e461 = center_2;
    first_3 = (vec2<i32>(_e461) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e465 = z_4;
        if (_e465 < 3i) {
            x_3 = 0i;
            loop {
                let _e467 = x_3;
                if (_e467 < 3i) {
                    let _e469 = first_3;
                    let _e470 = x_3;
                    let _e471 = z_4;
                    let _e474 = side_6;
                    texel_7 = ((_e469 + vec2<i32>(_e470, _e471)) & vec2((i32(_e474) - 1i)));
                    let _e482 = unnamed_1.snowTracks[1i][1u];
                    let _e485 = texel_7[0u];
                    let _e490 = texel_7[1u];
                    let _e492 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e482) + (_e485 >> u32(1i))), _e490), 0i);
                    pair = _e492;
                    let _e494 = texel_7[0u];
                    if ((_e494 & 1i) == 0i) {
                        let _e497 = pair;
                        local_53 = _e497.xy;
                    } else {
                        let _e499 = pair;
                        local_53 = _e499.zw;
                    }
                    let _e501 = local_53;
                    level_4 = _e501;
                    let _e503 = level_4[1u];
                    let _e505 = (*p_12)[1u];
                    if (abs((_e503 - _e505)) > 0.6f) {
                        continue;
                    }
                    let _e510 = level_4[0u];
                    let _e514 = unnamed_1.snowTracks[1i][0u];
                    let _e517 = x_3;
                    let _e519 = dx_1[_e517];
                    let _e520 = z_4;
                    let _e522 = wz[_e520];
                    let _e524 = x_3;
                    let _e526 = wx[_e524];
                    let _e527 = z_4;
                    let _e529 = dz[_e527];
                    let _e531 = x_3;
                    let _e533 = wx[_e531];
                    let _e534 = z_4;
                    let _e536 = wz[_e534];
                    let _e540 = track;
                    track = (_e540 + (vec3<f32>((_e519 * _e522), (_e526 * _e529), (_e533 * _e536)) * max((_e510 - _e514), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e542 = x_3;
                    x_3 = (_e542 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e544 = z_4;
            z_4 = (_e544 + 1i);
        }
    }
    let _e549 = unnamed_1.snowTracks[0i][2u];
    let _e550 = track;
    let _e553 = (_e550.xy / vec2(_e549));
    track[0u] = _e553.x;
    track[1u] = _e553.y;
    let _e558 = track;
    let _e559 = side_6;
    let _e562 = border[0u];
    let _e564 = border[1u];
    return (_e558 * smoothstep(2f, (0.1f * _e559), min(_e562, _e564)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e341 = (*p_13);
    a_7 = fract((_e341.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e345 = a_7;
    let _e346 = a_7;
    let _e351 = a_7;
    a_7 = (_e351 + vec3(dot(_e345, (_e346.yzx + vec3(33.33f)))));
    let _e355 = a_7[0u];
    let _e357 = a_7[1u];
    let _e360 = a_7[2u];
    return fract(((_e355 + _e357) * _e360));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_275: vec2<f32>;
    var center_3: vec2<f32>;
    var param_276: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_54: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e355 = layer_5;
        if (_e355 < 2i) {
            let _e357 = (*xz);
            let _e359 = layer_5;
            let _e362 = layer_5;
            p_14 = ((_e357 * 3.1f) + vec2<f32>((f32(_e359) * 17.3f), (f32(_e362) * 7.9f)));
            let _e367 = p_14;
            cell_3 = floor(_e367);
            let _e369 = cell_3;
            let _e370 = layer_5;
            param_275 = (_e369 + vec2((f32(_e370) * 31f)));
            let _e375 = hash21_u0028_vf2_u003b((&param_275));
            seed = _e375;
            let _e376 = cell_3;
            let _e379 = seed;
            let _e380 = cell_3;
            param_276 = (_e380 + vec2(5.7f));
            let _e383 = hash21_u0028_vf2_u003b((&param_276));
            center_3 = ((_e376 + vec2(0.25f)) + (vec2<f32>(_e379, _e383) * 0.5f));
            let _e387 = (*time);
            let _e389 = seed;
            age = fract(((_e387 * 1.1f) + (_e389 * 7.3f)));
            let _e393 = p_14;
            let _e394 = center_3;
            d_25 = (_e393 - _e394);
            let _e396 = d_25;
            r_4 = length(_e396);
            let _e398 = r_4;
            let _e399 = age;
            ring = (_e398 - (_e399 * 0.45f));
            let _e402 = ring;
            let _e405 = ring;
            let _e407 = ring;
            let _e412 = age;
            wave = ((sin((_e402 * 42f)) * exp(((-(_e405) * _e407) * 160f))) * (1f - _e412));
            let _e415 = r_4;
            if (_e415 > 0.0001f) {
                let _e417 = d_25;
                let _e418 = r_4;
                let _e421 = wave;
                local_54 = ((_e417 / vec2(_e418)) * _e421);
            } else {
                local_54 = vec2<f32>(0f, 0f);
            }
            let _e423 = local_54;
            let _e424 = slope_2;
            slope_2 = (_e424 + _e423);
            continue;
        } else {
            break;
        }
        continuing {
            let _e426 = layer_5;
            layer_5 = (_e426 + 1i);
        }
    }
    let _e428 = slope_2;
    return (_e428 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_277: vec2<f32>;
    var param_278: vec2<f32>;
    var param_279: vec2<f32>;
    var param_280: vec2<f32>;

    let _e346 = (*p_15);
    q_16 = floor(_e346);
    let _e348 = (*p_15);
    f_11 = fract(_e348);
    let _e350 = f_11;
    let _e351 = f_11;
    let _e353 = f_11;
    f_11 = ((_e350 * _e351) * (vec2(3f) - (_e353 * 2f)));
    let _e358 = q_16;
    param_277 = _e358;
    let _e359 = hash21_u0028_vf2_u003b((&param_277));
    let _e360 = q_16;
    param_278 = (_e360 + vec2<f32>(1f, 0f));
    let _e362 = hash21_u0028_vf2_u003b((&param_278));
    let _e364 = f_11[0u];
    let _e366 = q_16;
    param_279 = (_e366 + vec2<f32>(0f, 1f));
    let _e368 = hash21_u0028_vf2_u003b((&param_279));
    let _e369 = q_16;
    param_280 = (_e369 + vec2<f32>(1f, 1f));
    let _e371 = hash21_u0028_vf2_u003b((&param_280));
    let _e373 = f_11[0u];
    let _e376 = f_11[1u];
    return mix(mix(_e359, _e362, _e364), mix(_e368, _e371, _e373), _e376);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_22: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_281: vec3<f32>;
    var cover_2: f32;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: i32;
    var wet: f32;
    var up: f32;
    var level_5: f32;
    var snow: f32;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: i32;
    var puddles: f32;
    var local_55: f32;
    var rings: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_288: vec2<f32>;
    var param_289: vec2<f32>;
    var param_290: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_56: vec2<f32>;
    var param_291: vec2<f32>;
    var param_292: f32;
    var track_1: vec3<f32>;
    var local_57: vec3<f32>;
    var param_293: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_294: vec2<f32>;
    var phi_3864_: bool;

    let _e378 = world_1;
    param_281 = _e378;
    let _e379 = shelterCover_u0028_vf3_u003b((&param_281));
    boxes = _e379;
    let _e380 = boxes;
    cover_2 = _e380;
    let _e384 = unnamed_1.weatherData[0i][0u];
    let _e388 = unnamed_1.weatherData[1i][0u];
    let _e393 = unnamed_1.weatherData[0i][1u];
    let _e398 = unnamed_1.weatherData[20i][3u];
    if ((((_e384 + _e388) + _e393) + _e398) > 0f) {
        let _e401 = boxes;
        let _e402 = world_1;
        param_282 = _e402;
        let _e403 = (*geometric);
        param_283 = _e403;
        param_284 = 0i;
        let _e404 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_282), (&param_283), (&param_284));
        cover_2 = max(_e401, _e404);
    }
    let _e409 = unnamed_1.weatherData[0i][0u];
    let _e413 = unnamed_1.weatherData[1i][0u];
    let _e414 = cover_2;
    wet = (mix(_e409, _e413, _e414) * 1f);
    let _e418 = (*geometric)[1u];
    up = clamp(_e418, 0f, 1f);
    let _e420 = up;
    level_5 = smoothstep(0.35f, 0.8f, _e420);
    let _e422 = level_5;
    level_5 = (_e422 * 1f);
    snow = 0f;
    let _e424 = level_5;
    let _e425 = (_e424 > 0f);
    phi_3864_ = _e425;
    if _e425 {
        let _e429 = unnamed_1.weatherData[0i][2u];
        let _e433 = unnamed_1.weatherData[1i][1u];
        phi_3864_ = ((_e429 + _e433) > 0f);
    }
    let _e437 = phi_3864_;
    if _e437 {
        let _e441 = unnamed_1.weatherData[0i][2u];
        let _e445 = unnamed_1.weatherData[1i][1u];
        let _e446 = boxes;
        let _e447 = world_1;
        param_285 = _e447;
        let _e448 = (*geometric);
        param_286 = _e448;
        param_287 = 1i;
        let _e449 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_285), (&param_286), (&param_287));
        snow = mix(_e441, _e445, max(_e446, _e449));
    }
    if true {
        let _e455 = unnamed_1.weatherData[0i][1u];
        let _e456 = cover_2;
        local_55 = (_e455 * (1f - _e456));
    } else {
        local_55 = 0f;
    }
    let _e459 = local_55;
    puddles = _e459;
    let _e463 = unnamed_1.weatherData[20i][3u];
    let _e464 = cover_2;
    rings = (_e463 * (1f - _e464));
    let _e467 = wet;
    let _e468 = snow;
    let _e470 = puddles;
    if (max(max(_e467, _e468), _e470) <= 0f) {
        return;
    }
    let _e473 = world_1;
    let _e478 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e473.xz / vec2(max(_e478, 0.001f)));
    let _e482 = xz_1;
    param_288 = _e482;
    let _e483 = noise2_u0028_vf2_u003b((&param_288));
    let _e485 = xz_1;
    param_289 = ((_e485 * 2.7f) + vec2(3.1f));
    let _e489 = noise2_u0028_vf2_u003b((&param_289));
    let _e492 = xz_1;
    param_290 = ((_e492 * 7.3f) + vec2(1.7f));
    let _e496 = noise2_u0028_vf2_u003b((&param_290));
    pattern = (((0.62f * _e483) + (0.26f * _e489)) + (0.12f * _e496));
    let _e499 = wet;
    if (_e499 > 0f) {
        let _e501 = wet;
        let _e502 = up;
        let _e506 = pattern;
        w_2 = ((_e501 * (0.45f + (0.55f * _e502))) * (0.85f + (0.3f * _e506)));
        let _e510 = w_2;
        w_2 = clamp(_e510, 0f, 1f);
        let _e512 = w_2;
        let _e514 = (*metallic_4);
        let _e518 = (*base_7);
        (*base_7) = (_e518 * (1f - ((0.5f * _e512) * (1f - _e514))));
        let _e520 = (*roughness_8);
        let _e521 = (*roughness_8);
        let _e523 = w_2;
        (*roughness_8) = mix(_e520, min(_e521, 0.12f), _e523);
    }
    let _e525 = puddles;
    let _e527 = up;
    if ((_e525 > 0f) && (_e527 > 0.9f)) {
        let _e530 = puddles;
        let _e533 = puddles;
        let _e536 = pattern;
        let _e539 = up;
        water = ((smoothstep(((1f - _e530) - 0.04f), ((1f - _e533) + 0.04f), (1f - _e536)) * smoothstep(0.9f, 0.97f, _e539)) * 1f);
        let _e543 = water;
        let _e545 = (*metallic_4);
        let _e549 = (*base_7);
        (*base_7) = (_e549 * (1f - ((0.35f * _e543) * (1f - _e545))));
        let _e551 = (*metallic_4);
        let _e552 = water;
        (*metallic_4) = mix(_e551, 0f, _e552);
        let _e554 = (*roughness_8);
        let _e555 = water;
        (*roughness_8) = mix(_e554, 0.02f, _e555);
        let _e557 = (*ao_2);
        let _e558 = water;
        (*ao_2) = mix(_e557, 1f, _e558);
        let _e560 = rings;
        if (_e560 > 0f) {
            let _e562 = rings;
            let _e563 = world_1;
            param_291 = _e563.xz;
            let _e567 = unnamed.camera[3u];
            param_292 = _e567;
            let _e568 = ripples_u0028_vf2_u003b_f1_u003b((&param_291), (&param_292));
            local_56 = (_e568 * _e562);
        } else {
            local_56 = vec2<f32>(0f, 0f);
        }
        let _e570 = local_56;
        slope_3 = _e570;
        let _e571 = (*n_22);
        let _e573 = slope_3[0u];
        let _e576 = slope_3[1u];
        let _e580 = water;
        (*n_22) = normalize(mix(_e571, normalize(vec3<f32>(-(_e573), 1f, -(_e576))), vec3(_e580)));
    }
    let _e584 = snow;
    if (_e584 > 0f) {
        let _e589 = unnamed_1.snowTracks[1i][3u];
        if (_e589 > 0.5f) {
            let _e591 = world_1;
            param_293 = _e591;
            let _e592 = snowTrack_u0028_vf3_u003b((&param_293));
            local_57 = _e592;
        } else {
            local_57 = vec3<f32>(0f, 0f, 0f);
        }
        let _e593 = local_57;
        track_1 = _e593;
        let _e594 = snow;
        let _e598 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e594 * _e598);
        let _e601 = track_1[2u];
        let _e604 = snow;
        snow = (_e604 * (1f - smoothstep(0.75f, 1f, _e601)));
        let _e606 = level_5;
        let _e607 = snow;
        let _e610 = snow;
        let _e613 = pattern;
        let _e616 = world_1;
        param_294 = (_e616.xz * 9.1f);
        let _e619 = noise2_u0028_vf2_u003b((&param_294));
        lying = ((_e606 * smoothstep(((1f - _e607) - 0.1f), ((1f - _e610) + 0.1f), ((1f - (0.5f * _e613)) - (0.5f * _e619)))) * 1f);
        let _e625 = lying;
        snowCover = _e625;
        let _e626 = (*base_7);
        let _e628 = track_1[2u];
        let _e632 = lying;
        (*base_7) = mix(_e626, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e628))), vec3(_e632));
        let _e635 = (*metallic_4);
        let _e636 = lying;
        (*metallic_4) = mix(_e635, 0f, _e636);
        let _e638 = (*roughness_8);
        let _e639 = lying;
        (*roughness_8) = mix(_e638, 0.7f, _e639);
        let _e641 = (*ao_2);
        let _e642 = lying;
        let _e645 = track_1[2u];
        let _e647 = level_5;
        (*ao_2) = (mix(_e641, 1f, _e642) * (1f - ((0.45f * _e645) * _e647)));
        let _e651 = (*n_22);
        let _e652 = (*geometric);
        let _e653 = lying;
        let _e656 = level_5;
        let _e657 = thickness_1;
        let _e660 = track_1[0u];
        let _e662 = track_1[1u];
        (*n_22) = normalize((mix(_e651, _e652, vec3(_e653)) + (vec3<f32>(_e660, 0f, _e662) * (_e656 * _e657))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;

    let _e346 = coord_1;
    let _e348 = dpdx(_e346.xy);
    uvX = _e348;
    let _e349 = coord_1;
    let _e351 = dpdy(_e349.xy);
    uvY = _e351;
    let _e353 = uvX[0u];
    let _e355 = uvY[1u];
    let _e358 = uvX[1u];
    let _e360 = uvY[0u];
    det_1 = ((_e353 * _e355) - (_e358 * _e360));
    let _e363 = (*dpdy_4);
    let _e365 = uvX[0u];
    let _e367 = (*dpdx_4);
    let _e369 = uvY[0u];
    let _e372 = det_1;
    param_295 = (((_e363 * _e365) - (_e367 * _e369)) * select(1f, -1f, (_e372 < 0f)));
    param_296 = vec3<f32>(0f, 1f, 0f);
    let _e376 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_295), (&param_296));
    return _e376;
}

fn backFace_u0028_() -> bool {
    let _e339 = gl_FrontFacing_1;
    let _e341 = mapRegion_1[3u];
    return (_e339 == ((i32(_e341) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_58: vec2<f32>;

    let _e342 = mapRegion_1[1u];
    let _e344 = (*bit);
    if ((i32(_e342) & _e344) != 0i) {
        let _e347 = coord_1;
        local_58 = _e347.zw;
    } else {
        let _e349 = coord_1;
        local_58 = _e349.xy;
    }
    let _e351 = local_58;
    return _e351;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e341 = mapRegion_1[0u];
    let _e343 = (*bit_1);
    return ((i32(_e341) & _e343) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_297: i32;
    var param_298: i32;
    var flags: i32;
    var mode: i32;
    var phi_528_: bool;
    var phi_542_: bool;

    let _e345 = unnamed.baseFactor;
    let _e346 = albedo_1;
    base_8 = (_e345 * _e346);
    param_297 = 1i;
    let _e348 = hasMap_u0028_i1_u003b((&param_297));
    if _e348 {
        param_298 = 1i;
        let _e349 = mapUV_u0028_i1_u003b((&param_298));
        let _e350 = textureSample(baseMapTexture, baseMapSampler, _e349);
        let _e351 = base_8;
        base_8 = (_e351 * _e350);
    }
    let _e354 = mapRegion_1[3u];
    flags = i32(_e354);
    let _e356 = flags;
    mode = (_e356 & 3i);
    let _e358 = flags;
    let _e360 = ((_e358 & 4i) == 0i);
    phi_528_ = _e360;
    if _e360 {
        let _e361 = backFace_u0028_();
        phi_528_ = _e361;
    }
    let _e363 = phi_528_;
    if _e363 {
        discard;
    }
    let _e364 = mode;
    let _e365 = (_e364 == 1i);
    phi_542_ = _e365;
    if _e365 {
        let _e367 = base_8[3u];
        let _e369 = mapRegion_1[2u];
        phi_542_ = (_e367 < _e369);
    }
    let _e372 = phi_542_;
    if _e372 {
        discard;
    }
    let _e373 = mode;
    if (_e373 != 2i) {
        base_8[3u] = 1f;
    }
    let _e376 = base_8;
    return _e376;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_23: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_299: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_59: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;

    let _e356 = world_1;
    let _e357 = dpdx(_e356);
    dx_2 = _e357;
    let _e358 = world_1;
    let _e359 = dpdy(_e358);
    dy_1 = _e359;
    param_299 = 2i;
    let _e360 = mapUV_u0028_i1_u003b((&param_299));
    normalUV = _e360;
    let _e361 = normalUV;
    let _e362 = dpdx(_e361);
    uvX_1 = _e362;
    let _e363 = normalUV;
    let _e364 = dpdy(_e363);
    uvY_1 = _e364;
    let _e366 = uvX_1[0u];
    let _e368 = uvY_1[1u];
    let _e371 = uvX_1[1u];
    let _e373 = uvY_1[0u];
    det_2 = ((_e366 * _e368) - (_e371 * _e373));
    let _e376 = det_2;
    let _e377 = det_2;
    let _e379 = uvX_1;
    let _e380 = uvX_1;
    let _e383 = uvY_1;
    let _e384 = uvY_1;
    if ((_e376 * _e377) <= ((0.0000000001f * dot(_e379, _e380)) * dot(_e383, _e384))) {
        let _e388 = (*n_23);
        return _e388;
    }
    let _e389 = dx_2;
    let _e391 = uvY_1[1u];
    let _e393 = dy_1;
    let _e395 = uvX_1[1u];
    let _e398 = det_2;
    du = (((_e389 * _e391) - (_e393 * _e395)) * sign(_e398));
    let _e401 = dy_1;
    let _e403 = uvX_1[0u];
    let _e405 = dx_2;
    let _e407 = uvY_1[0u];
    let _e410 = det_2;
    dv = (((_e401 * _e403) - (_e405 * _e407)) * sign(_e410));
    let _e413 = du;
    let _e414 = (*n_23);
    let _e415 = (*n_23);
    let _e416 = du;
    tangent = (_e413 - (_e414 * dot(_e415, _e416)));
    let _e420 = tangent;
    let _e421 = tangent;
    let _e423 = du;
    let _e424 = du;
    if (dot(_e420, _e421) <= (0.0000000001f * dot(_e423, _e424))) {
        let _e428 = (*n_23);
        return _e428;
    }
    let _e429 = tangent;
    tangent = normalize(_e429);
    let _e431 = (*n_23);
    let _e432 = tangent;
    bitangent = cross(_e431, _e432);
    let _e434 = bitangent;
    let _e435 = dv;
    handedness = dot(_e434, _e435);
    let _e437 = handedness;
    let _e438 = handedness;
    let _e440 = dv;
    let _e441 = dv;
    if ((_e437 * _e438) <= (0.0000000001f * dot(_e440, _e441))) {
        let _e445 = (*n_23);
        return _e445;
    }
    let _e446 = (*sampleRGB);
    local_59 = ((_e446 * 2f) - vec3(1f));
    let _e452 = unnamed.emissionNormal[3u];
    let _e453 = local_59;
    let _e455 = (_e453.xy * _e452);
    local_59[0u] = _e455.x;
    local_59[1u] = _e455.y;
    let _e460 = tangent;
    let _e462 = local_59[0u];
    let _e464 = bitangent;
    let _e465 = handedness;
    let _e469 = local_59[1u];
    let _e472 = (*n_23);
    let _e474 = local_59[2u];
    param_300 = (((_e460 * _e462) + ((_e464 * sign(_e465)) * _e469)) + (_e472 * _e474));
    let _e477 = (*n_23);
    param_301 = _e477;
    let _e478 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
    return _e478;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_24: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var pixelX: vec3<f32>;
    var pixelY: vec3<f32>;
    var param_304: i32;
    var encoded: vec3<f32>;
    var param_305: i32;
    var xy: vec2<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: i32;
    var param_309: i32;
    var param_310: i32;
    var param_311: i32;
    var param_312: i32;
    var param_313: i32;
    var filterGloss: bool;
    var minAlphaSquared: f32;
    var dx_3: vec3<f32>;
    var dy_2: vec3<f32>;
    var minCoatSquared: f32;
    var filterCoat: bool;
    var coatShape: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var dx_4: vec3<f32>;
    var dy_3: vec3<f32>;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_60: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var coatShare_1: f32;
    var coatLobe: f32;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: f32;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var alpha: f32;
    var a2_4: f32;
    var transmittedFraction: f32;
    var local_61: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var isCoated: bool;
    var coatA2_: f32;
    var toSun: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var slant_2: f32;
    var lean: f32;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_15: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var l_10: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var local_62: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var local_63: f32;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec2<f32>;
    var param_346: f32;
    var param_347: vec3<f32>;
    var param_348: f32;
    var param_349: f32;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: vec3<f32>;
    var param_355: f32;
    var param_356: f32;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var param_361: vec3<f32>;
    var param_362: f32;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: f32;
    var param_366: f32;
    var param_367: f32;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: f32;
    var param_372: vec3<f32>;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: f32;
    var param_376: f32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_64: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_380: i32;
    var entry_1: vec2<f32>;
    var local_65: vec2<f32>;
    var k_6: i32;
    var item: i32;
    var i_10: i32;
    var param_381: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_382: i32;
    var intensity_1: vec4<f32>;
    var param_383: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_3: bool;
    var isArea: bool;
    var isPatterned: bool;
    var moreAt: i32;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var param_384: i32;
    var param_385: i32;
    var param_386: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_387: i32;
    var settings_1: vec4<f32>;
    var param_388: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var param_389: i32;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: vec3<f32>;
    var seen_1: f32;
    var param_394: f32;
    var param_395: bool;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: f32;
    var local_66: f32;
    var param_400: i32;
    var param_401: i32;
    var param_402: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var coatReflected: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: vec3<f32>;
    var solidAngle_1: f32;
    var param_406: vec3<f32>;
    var param_407: f32;
    var param_408: f32;
    var param_409: f32;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: vec3<f32>;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_417: f32;
    var param_418: f32;
    var param_419: vec3<f32>;
    var param_420: f32;
    var param_421: f32;
    var param_422: f32;
    var param_423: vec3<f32>;
    var param_424: vec3<f32>;
    var param_425: vec3<f32>;
    var param_426: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var param_429: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_430: vec3<f32>;
    var param_431: f32;
    var param_432: f32;
    var param_433: vec3<f32>;
    var param_434: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: f32;
    var param_437: vec3<f32>;
    var param_438: f32;
    var param_439: f32;
    var param_440: vec3<f32>;
    var param_441: vec3<f32>;
    var param_442: vec3<f32>;
    var param_443: vec3<f32>;
    var param_444: vec3<f32>;
    var param_445: f32;
    var param_446: vec3<f32>;
    var param_447: vec3<f32>;
    var param_448: f32;
    var param_449: f32;
    var param_450: f32;
    var param_451: vec3<f32>;
    var param_452: vec3<f32>;
    var param_453: vec3<f32>;
    var param_454: f32;
    var param_455: f32;
    var param_456: vec3<f32>;
    var param_457: vec3<f32>;
    var param_458: vec3<f32>;
    var param_459: f32;
    var param_460: vec3<f32>;
    var param_461: vec3<f32>;
    var param_462: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_67: f32;
    var reflection_2: vec3<f32>;
    var param_463: vec3<f32>;
    var param_464: f32;
    var param_465: f32;
    var param_466: f32;
    var param_467: vec3<f32>;
    var param_468: vec3<f32>;
    var param_469: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_470: vec3<f32>;
    var param_471: f32;
    var param_472: f32;
    var param_473: f32;
    var param_474: vec3<f32>;
    var param_475: vec3<f32>;
    var param_476: vec3<f32>;
    var coatFresnel: f32;
    var spread_2: vec3<f32>;
    var coatMirror: vec3<f32>;
    var param_477: vec3<f32>;
    var param_478: f32;
    var param_479: f32;
    var param_480: f32;
    var param_481: vec3<f32>;
    var param_482: vec3<f32>;
    var param_483: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_484: vec3<f32>;
    var param_485: f32;
    var param_486: f32;
    var param_487: vec3<f32>;
    var view_1: i32;
    var param_488: i32;
    var param_489: vec3<f32>;
    var param_490: vec3<f32>;
    var param_491: f32;
    var param_492: vec3<f32>;
    var param_493: vec3<f32>;
    var param_494: vec3<f32>;
    var param_495: f32;
    var radiance: vec3<f32>;
    var param_496: vec3<f32>;
    var fresnelLoss: f32;
    var param_497: vec3<f32>;
    var param_498: vec3<f32>;
    var param_499: f32;
    var param_500: vec3<f32>;
    var phi_10016_: bool;
    var phi_10107_: bool;
    var phi_10300_: bool;
    var phi_10308_: bool;
    var phi_10325_: bool;
    var phi_10326_: bool;
    var phi_10332_: bool;
    var phi_10347_: bool;
    var phi_10752_: bool;
    var phi_10754_: bool;
    var phi_10913_: bool;

    let _e653 = unnamed.emissionNormal;
    emission = _e653.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e655 = surfaceNormal_1;
    param_302 = _e655;
    param_303 = vec3<f32>(0f, 1f, 0f);
    let _e656 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
    n_24 = _e656;
    let _e657 = world_1;
    let _e658 = dpdx(_e657);
    dpdx_5 = _e658;
    let _e659 = world_1;
    let _e660 = dpdy(_e659);
    dpdy_5 = _e660;
    let _e662 = gl_FragCoord_1[2u];
    let _e663 = dpdx(_e662);
    let _e665 = gl_FragCoord_1[2u];
    let _e666 = dpdy(_e665);
    depthSlope_2 = vec2<f32>(_e663, _e666);
    let _e668 = dpdx_5;
    pixelX = _e668;
    let _e669 = dpdy_5;
    pixelY = _e669;
    param_304 = 2i;
    let _e670 = hasMap_u0028_i1_u003b((&param_304));
    if _e670 {
        param_305 = 2i;
        let _e671 = mapUV_u0028_i1_u003b((&param_305));
        let _e672 = textureSample(normalMapTexture, normalMapSampler, _e671);
        encoded = _e672.xyz;
        let _e675 = mapRegion_1[3u];
        if ((i32(_e675) & 16i) != 0i) {
            let _e679 = encoded;
            xy = ((_e679.xy * 2f) - vec2(1f));
            let _e684 = xy;
            let _e685 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e684, _e685))))));
        }
        let _e693 = n_24;
        param_306 = _e693;
        let _e694 = encoded;
        param_307 = _e694;
        let _e695 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
        n_24 = _e695;
    }
    param_308 = 4i;
    let _e696 = hasMap_u0028_i1_u003b((&param_308));
    if _e696 {
        param_309 = 4i;
        let _e697 = mapUV_u0028_i1_u003b((&param_309));
        let _e698 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e697);
        let _e699 = _e698.yz;
        orm[1u] = _e699.x;
        orm[2u] = _e699.y;
    }
    param_310 = 8i;
    let _e704 = hasMap_u0028_i1_u003b((&param_310));
    if _e704 {
        param_311 = 8i;
        let _e705 = mapUV_u0028_i1_u003b((&param_311));
        let _e706 = textureSample(occlusionMapTexture, occlusionMapSampler, _e705);
        orm[0u] = _e706.x;
    }
    param_312 = 16i;
    let _e709 = hasMap_u0028_i1_u003b((&param_312));
    if _e709 {
        param_313 = 16i;
        let _e710 = mapUV_u0028_i1_u003b((&param_313));
        let _e711 = textureSample(emissiveMapTexture, emissiveMapSampler, _e710);
        let _e713 = emission;
        emission = (_e713 * _e711.xyz);
    }
    let _e718 = unnamed_1.skyLight[0i][3u];
    filterGloss = (_e718 > 0.5f);
    if NO_SPECULAR_ANTIALIASING {
        filterGloss = false;
    }
    minAlphaSquared = 0f;
    let _e720 = filterGloss;
    if _e720 {
        let _e721 = n_24;
        let _e722 = dpdx(_e721);
        dx_3 = _e722;
        let _e723 = n_24;
        let _e724 = dpdy(_e723);
        dy_2 = _e724;
        let _e725 = dx_3;
        let _e726 = dx_3;
        let _e728 = dy_2;
        let _e729 = dy_2;
        minAlphaSquared = min(0.04f, (0.125f * (dot(_e725, _e726) + dot(_e728, _e729))));
    }
    minCoatSquared = 0f;
    let _e734 = filterGloss;
    filterCoat = _e734;
    if NO_CLEAR_COAT {
        filterCoat = false;
    }
    let _e735 = filterCoat;
    if _e735 {
        let _e736 = surfaceNormal_1;
        param_314 = _e736;
        let _e737 = n_24;
        param_315 = _e737;
        let _e738 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
        coatShape = _e738;
        let _e739 = coatShape;
        let _e740 = dpdx(_e739);
        dx_4 = _e740;
        let _e741 = coatShape;
        let _e742 = dpdy(_e741);
        dy_3 = _e742;
        let _e743 = dx_4;
        let _e744 = dx_4;
        let _e746 = dy_3;
        let _e747 = dy_3;
        minCoatSquared = min(0.04f, (0.125f * (dot(_e743, _e744) + dot(_e746, _e747))));
    }
    let _e752 = mappedBase_u0028_();
    base_9 = _e752;
    let _e753 = backFace_u0028_();
    if _e753 {
        let _e754 = n_24;
        n_24 = -(_e754);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e758 = unnamed.drawFiber[3u];
    isStrand = (_e758 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e760 = isStrand;
    if _e760 {
        let _e763 = unnamed.drawFiber[3u];
        if (_e763 > 1.5f) {
            let _e765 = surfaceNormal_1;
            param_316 = _e765;
            param_317 = vec3<f32>(0f, 1f, 0f);
            let _e766 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
            local_60 = _e766;
        } else {
            let _e767 = dpdx_5;
            param_318 = _e767;
            let _e768 = dpdy_5;
            param_319 = _e768;
            let _e769 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
            local_60 = _e769;
        }
        let _e770 = local_60;
        strand = _e770;
    }
    let _e772 = unnamed.drawScatter;
    scatter_2 = _e772.xyz;
    let _e775 = metalRoughOcclusion[0u];
    let _e777 = orm[2u];
    metallic_5 = clamp((_e775 * _e777), 0f, 1f);
    let _e781 = metalRoughOcclusion[1u];
    let _e783 = orm[1u];
    roughness_9 = clamp((_e781 * _e783), 0.045f, 1f);
    let _e787 = orm[0u];
    let _e789 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e787, _e789);
    let _e792 = unnamed.drawThin;
    thin = _e792.xyz;
    let _e796 = unnamed.drawFiber[0u];
    coatShare_1 = _e796;
    let _e799 = unnamed.drawFiber[1u];
    coatLobe = clamp(_e799, 0.045f, 1f);
    let _e804 = unnamed_1.weatherData[1i][3u];
    let _e805 = (_e804 > 0f);
    phi_10016_ = _e805;
    if !(_e805) {
        let _e809 = unnamed_1.weatherData[0i];
        let _e812 = unnamed_1.weatherData[0i];
        let _e817 = unnamed_1.weatherData[1i][0u];
        let _e822 = unnamed_1.weatherData[1i][1u];
        phi_10016_ = (((dot(_e809, _e812) + _e817) + _e822) > 0f);
    }
    let _e826 = phi_10016_;
    weather = _e826;
    if NO_WEATHER {
        weather = false;
    }
    let _e827 = weather;
    if _e827 {
        let _e828 = base_9;
        b_6 = _e828.xyz;
        let _e830 = surfaceNormal_1;
        param_320 = _e830;
        param_321 = vec3<f32>(0f, 1f, 0f);
        let _e831 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
        let _e832 = b_6;
        param_322 = _e832;
        let _e833 = metallic_5;
        param_323 = _e833;
        let _e834 = roughness_9;
        param_324 = _e834;
        let _e835 = ao_3;
        param_325 = _e835;
        let _e836 = n_24;
        param_326 = _e836;
        param_327 = _e831;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327));
        let _e837 = param_322;
        b_6 = _e837;
        let _e838 = param_323;
        metallic_5 = _e838;
        let _e839 = param_324;
        roughness_9 = _e839;
        let _e840 = param_325;
        ao_3 = _e840;
        let _e841 = param_326;
        n_24 = _e841;
        let _e842 = b_6;
        base_9[0u] = _e842.x;
        base_9[1u] = _e842.y;
        base_9[2u] = _e842.z;
    }
    let _e849 = roughness_9;
    let _e850 = roughness_9;
    alpha = (_e849 * _e850);
    let _e852 = alpha;
    let _e853 = alpha;
    a2_4 = (_e852 * _e853);
    let _e855 = filterGloss;
    if _e855 {
        let _e856 = a2_4;
        let _e857 = minAlphaSquared;
        a2_4 = max(_e856, _e857);
    }
    let _e862 = unnamed_1.localLights[2i][3u];
    if (_e862 > 0.5f) {
        let _e865 = metalRoughOcclusion[3u];
        let _e867 = metallic_5;
        local_61 = (clamp(_e865, 0f, 1f) * (1f - _e867));
    } else {
        local_61 = 0f;
    }
    let _e870 = local_61;
    transmittedFraction = _e870;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e871 = base_9;
    let _e873 = transmittedFraction;
    shadedBase = (_e871.xyz * (1f - _e873));
    let _e876 = metallic_5;
    let _e878 = snowCover;
    let _e881 = scatter_2;
    scatter_2 = (_e881 * ((1f - _e876) * (1f - _e878)));
    let _e885 = unnamed.drawScatter[3u];
    let _e886 = (_e885 > 0f);
    phi_10107_ = _e886;
    if _e886 {
        let _e887 = scatter_2;
        phi_10107_ = any((_e887 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e891 = phi_10107_;
    isSoft = _e891;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e892 = surfaceNormal_1;
    param_328 = _e892;
    let _e893 = n_24;
    param_329 = _e893;
    let _e894 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_328), (&param_329));
    smoothNormal_1 = _e894;
    let _e895 = backFace_u0028_();
    if _e895 {
        let _e896 = smoothNormal_1;
        smoothNormal_1 = -(_e896);
    }
    let _e900 = unnamed.drawFiber[3u];
    let _e902 = coatShare_1;
    let _e905 = snowCover;
    isCoated = (((_e900 < -0.5f) && (_e902 > 0f)) && (_e905 < 1f));
    if NO_CLEAR_COAT {
        isCoated = false;
    }
    coatA2_ = 1f;
    let _e908 = isCoated;
    if _e908 {
        let _e909 = snowCover;
        let _e911 = coatShare_1;
        coatShare_1 = (_e911 * (1f - _e909));
        let _e913 = coatLobe;
        let _e914 = coatLobe;
        let _e916 = coatLobe;
        let _e918 = coatLobe;
        coatA2_ = (((_e913 * _e914) * _e916) * _e918);
        let _e920 = filterGloss;
        if _e920 {
            let _e921 = coatA2_;
            let _e922 = minCoatSquared;
            coatA2_ = max(_e921, _e922);
        }
    }
    let _e924 = snowCover;
    if (_e924 > 0.5f) {
        isStrand = false;
    }
    let _e926 = isSoft;
    if _e926 {
        let _e929 = unnamed.drawScatter[3u];
        lightDepth = _e929;
        let _e930 = smoothNormal_1;
        let _e933 = unnamed.drawScatter[3u];
        shadowOffset = (_e930 * _e933);
        let _e936 = unnamed.sun;
        param_330 = _e936.xyz;
        param_331 = vec3<f32>(0f, 0f, 0f);
        let _e938 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_330), (&param_331));
        toSun = _e938;
        let _e939 = smoothNormal_1;
        let _e940 = toSun;
        slant_2 = dot(_e939, _e940);
        let _e942 = slant_2;
        let _e943 = slant_2;
        let _e944 = slant_2;
        lean = (_e942 / ((_e943 * _e944) + 0.03f));
        let _e948 = toSun;
        let _e949 = dpdx_5;
        let _e950 = toSun;
        let _e953 = dpdx_5;
        dpdx_5 = (_e953 - (_e948 * dot(_e949, _e950)));
        let _e955 = toSun;
        let _e956 = dpdy_5;
        let _e957 = toSun;
        let _e960 = dpdy_5;
        dpdy_5 = (_e960 - (_e955 * dot(_e956, _e957)));
        let _e962 = toSun;
        let _e963 = dpdx_5;
        let _e964 = smoothNormal_1;
        let _e967 = lean;
        let _e969 = dpdx_5;
        dpdx_5 = (_e969 - ((_e962 * dot(_e963, _e964)) * _e967));
        let _e971 = toSun;
        let _e972 = dpdy_5;
        let _e973 = smoothNormal_1;
        let _e976 = lean;
        let _e978 = dpdy_5;
        dpdy_5 = (_e978 - ((_e971 * dot(_e972, _e973)) * _e976));
    }
    let _e980 = isStrand;
    if _e980 {
        isSoft = false;
        let _e983 = unnamed.drawFiber[2u];
        lightDepth = _e983;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e984 = metallic_5;
    let _e986 = snowCover;
    let _e989 = thin;
    thin = (_e989 * ((1f - _e984) * (1f - _e986)));
    let _e991 = thin;
    translucent = any((_e991 > vec3<f32>(0f, 0f, 0f)));
    let _e994 = shadedBase;
    let _e995 = thin;
    let _e1000 = shadedBase;
    shadedBase = (_e1000 / max(vec3<f32>(1f, 1f, 1f), (_e994 * (vec3(1f) + _e995))));
    let _e1002 = shadedBase;
    let _e1003 = thin;
    farBase = (_e1002 * _e1003);
    let _e1006 = unnamed.camera;
    let _e1008 = world_1;
    param_332 = (_e1006.xyz - _e1008);
    let _e1010 = n_24;
    param_333 = _e1010;
    let _e1011 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_332), (&param_333));
    v_15 = _e1011;
    let _e1013 = unnamed.sun;
    param_334 = _e1013.xyz;
    param_335 = vec3<f32>(0f, 0f, 0f);
    let _e1015 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_334), (&param_335));
    l_10 = _e1015;
    let _e1016 = isStrand;
    if _e1016 {
        let _e1019 = unnamed.drawFiber[3u];
        if (_e1019 > 1.5f) {
            let _e1021 = strand;
            let _e1022 = v_15;
            param_336 = (_e1021 + (_e1022 * 0.5f));
            let _e1025 = strand;
            param_337 = _e1025;
            let _e1026 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_336), (&param_337));
            local_62 = _e1026;
        } else {
            let _e1027 = v_15;
            let _e1028 = strand;
            let _e1029 = v_15;
            let _e1030 = strand;
            param_338 = (_e1027 - (_e1028 * dot(_e1029, _e1030)));
            let _e1034 = n_24;
            param_339 = _e1034;
            let _e1035 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_338), (&param_339));
            local_62 = _e1035;
        }
        let _e1036 = local_62;
        n_24 = _e1036;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_10300_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e1040 = unnamed_1.cascadeView[3u];
        phi_10300_ = (_e1040 < 0.5f);
    }
    let _e1043 = phi_10300_;
    phi_10308_ = _e1043;
    if !(_e1043) {
        let _e1045 = n_24;
        let _e1046 = l_10;
        phi_10308_ = (dot(_e1045, _e1046) > 0f);
    }
    let _e1050 = phi_10308_;
    let _e1051 = translucent;
    let _e1053 = isSoft;
    let _e1055 = isStrand;
    let _e1056 = (((_e1050 || _e1051) || _e1053) || _e1055);
    phi_10326_ = _e1056;
    if !(_e1056) {
        let _e1058 = isCoated;
        phi_10325_ = _e1058;
        if _e1058 {
            let _e1059 = smoothNormal_1;
            let _e1060 = l_10;
            phi_10325_ = (dot(_e1059, _e1060) > 0f);
        }
        let _e1064 = phi_10325_;
        phi_10326_ = _e1064;
    }
    let _e1066 = phi_10326_;
    phi_10332_ = _e1066;
    if !(_e1066) {
        let _e1068 = debugView_u0028_();
        phi_10332_ = (_e1068 == 9i);
    }
    let _e1071 = phi_10332_;
    if _e1071 {
        let _e1072 = surfaceNormal_1;
        param_340 = _e1072;
        let _e1073 = n_24;
        param_341 = _e1073;
        let _e1074 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_340), (&param_341));
        let _e1075 = translucent;
        phi_10347_ = _e1075;
        if _e1075 {
            let _e1076 = n_24;
            let _e1077 = l_10;
            phi_10347_ = (dot(_e1076, _e1077) < 0f);
        }
        let _e1081 = phi_10347_;
        if _e1081 {
            let _e1084 = unnamed.drawThin[3u];
            local_63 = _e1084;
        } else {
            local_63 = 0f;
        }
        param_342 = _e1074;
        let _e1085 = dpdx_5;
        param_343 = _e1085;
        let _e1086 = dpdy_5;
        param_344 = _e1086;
        let _e1087 = depthSlope_2;
        param_345 = _e1087;
        let _e1088 = local_63;
        param_346 = _e1088;
        let _e1089 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
        shadow_3 = _e1089;
        let _e1090 = shadow_3;
        if (_e1090 > 0f) {
            let _e1092 = isStrand;
            if _e1092 {
                let _e1093 = shadedBase;
                param_347 = _e1093;
                let _e1094 = roughness_9;
                param_348 = _e1094;
                param_349 = 1f;
                let _e1095 = strand;
                param_350 = _e1095;
                let _e1096 = v_15;
                param_351 = _e1096;
                let _e1097 = l_10;
                param_352 = _e1097;
                let _e1098 = shadow_3;
                param_353 = _e1098;
                let _e1099 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
                direct_1 = _e1099;
            } else {
                let _e1100 = isSoft;
                if _e1100 {
                    let _e1101 = shadedBase;
                    param_354 = _e1101;
                    let _e1102 = a2_4;
                    param_355 = _e1102;
                    param_356 = 1f;
                    let _e1103 = scatter_2;
                    param_357 = _e1103;
                    let _e1104 = n_24;
                    param_358 = _e1104;
                    let _e1105 = smoothNormal_1;
                    param_359 = _e1105;
                    let _e1106 = v_15;
                    param_360 = _e1106;
                    let _e1107 = l_10;
                    param_361 = _e1107;
                    let _e1108 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361));
                    let _e1109 = shadow_3;
                    param_362 = _e1109;
                    let _e1110 = scatter_2;
                    param_363 = _e1110;
                    let _e1111 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_362), (&param_363));
                    let _e1112 = shadow_3;
                    direct_1 = (_e1108 * (_e1111 / vec3(_e1112)));
                } else {
                    let _e1116 = shadedBase;
                    param_364 = _e1116;
                    let _e1117 = metallic_5;
                    param_365 = _e1117;
                    let _e1118 = a2_4;
                    param_366 = _e1118;
                    param_367 = 1f;
                    let _e1119 = n_24;
                    param_368 = _e1119;
                    let _e1120 = v_15;
                    param_369 = _e1120;
                    let _e1121 = l_10;
                    param_370 = _e1121;
                    let _e1122 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370));
                    direct_1 = _e1122;
                }
            }
            let _e1123 = translucent;
            if _e1123 {
                let _e1124 = farBase;
                let _e1125 = n_24;
                let _e1126 = l_10;
                let _e1132 = direct_1;
                direct_1 = (_e1132 + (_e1124 * (0.96f * max(-(dot(_e1125, _e1126)), 0f))));
            }
            let _e1134 = isCoated;
            if _e1134 {
                let _e1135 = direct_1;
                let _e1136 = coatShare_1;
                param_371 = _e1136;
                let _e1137 = smoothNormal_1;
                param_372 = _e1137;
                let _e1138 = v_15;
                param_373 = _e1138;
                let _e1139 = l_10;
                param_374 = _e1139;
                let _e1140 = throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_371), (&param_372), (&param_373), (&param_374));
                let _e1142 = coatShare_1;
                let _e1143 = coatA2_;
                param_375 = _e1143;
                param_376 = 1f;
                let _e1144 = smoothNormal_1;
                param_377 = _e1144;
                let _e1145 = v_15;
                param_378 = _e1145;
                let _e1146 = l_10;
                param_379 = _e1146;
                let _e1147 = coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_375), (&param_376), (&param_377), (&param_378), (&param_379));
                direct_1 = ((_e1135 * _e1140) + (_e1147 * _e1142));
            }
            let _e1152 = unnamed_1.skyLight[0i];
            let _e1154 = shadow_3;
            let _e1156 = direct_1;
            direct_1 = (_e1156 * (_e1152.xyz * _e1154));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1161 = unnamed_1.localLights[0i][0u];
    clustered = (_e1161 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1163 = clustered;
    if _e1163 {
        let _e1166 = unnamed_1.localLights[1i];
        grid_3 = _e1166;
        let _e1169 = unnamed_1.localLights[2i];
        slices = _e1169;
        let _e1170 = screenPosition;
        let _e1173 = screenPosition[2u];
        ndc_6 = (_e1170.xy / vec2(_e1173));
        let _e1176 = ndc_6;
        let _e1180 = grid_3;
        let _e1184 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e1176 * 0.5f) + vec2(0.5f)) * _e1180.xy)), vec2<f32>(0f, 0f), (_e1184.xy - vec2(1f))));
        let _e1190 = world_1;
        let _e1192 = unnamed.camera;
        range_3 = length((_e1190 - _e1192.xyz));
        let _e1196 = range_3;
        let _e1198 = slices[0u];
        if (_e1196 <= _e1198) {
            local_64 = 0i;
        } else {
            let _e1200 = range_3;
            let _e1202 = slices[0u];
            let _e1206 = slices[1u];
            local_64 = i32(floor((log((_e1200 / _e1202)) * _e1206)));
        }
        let _e1210 = local_64;
        slice = _e1210;
        let _e1211 = slice;
        let _e1213 = grid_3[2u];
        if (_e1211 < i32(_e1213)) {
            let _e1216 = slice;
            let _e1218 = grid_3[1u];
            let _e1222 = tile_3[1u];
            let _e1225 = grid_3[0u];
            let _e1229 = tile_3[0u];
            cluster = ((((_e1216 * i32(_e1218)) + _e1222) * i32(_e1225)) + _e1229);
            let _e1232 = grid_3[3u];
            let _e1234 = cluster;
            param_380 = (i32(_e1232) + (_e1234 / 2i));
            let _e1237 = lightTexel_u0028_i1_u003b((&param_380));
            ranges = _e1237;
            let _e1238 = cluster;
            if ((_e1238 & 1i) == 0i) {
                let _e1241 = ranges;
                local_65 = _e1241.xy;
            } else {
                let _e1243 = ranges;
                local_65 = _e1243.zw;
            }
            let _e1245 = local_65;
            entry_1 = _e1245;
            let _e1247 = entry_1[0u];
            first_4 = i32(_e1247);
            let _e1250 = entry_1[1u];
            count_6 = i32(_e1250);
        }
    }
    k_6 = 0i;
    loop {
        let _e1252 = k_6;
        let _e1253 = count_6;
        if (_e1252 < _e1253) {
            let _e1255 = first_4;
            let _e1256 = k_6;
            item = (_e1255 + _e1256);
            let _e1261 = unnamed_1.localLights[2i][2u];
            let _e1263 = item;
            param_381 = (i32(_e1261) + (_e1263 / 4i));
            let _e1266 = lightTexel_u0028_i1_u003b((&param_381));
            let _e1267 = item;
            let _e1268 = (_e1267 & 3i);
            i_10 = i32(select(select(select(_e1266[0i], _e1266[1i], (1i == _e1268)), _e1266[2i], (2i == _e1268)), _e1266[3i], (3i == _e1268)));
            let _e1284 = i_10;
            offset_14 = (4i * _e1284);
            let _e1286 = offset_14;
            param_382 = _e1286;
            let _e1287 = lightTexel_u0028_i1_u003b((&param_382));
            source = _e1287;
            let _e1288 = offset_14;
            param_383 = (_e1288 + 1i);
            let _e1290 = lightTexel_u0028_i1_u003b((&param_383));
            intensity_1 = _e1290;
            let _e1291 = intensity_1;
            if !(any((_e1291.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1296 = source;
            let _e1298 = world_1;
            delta_1 = (_e1296.xyz - _e1298);
            let _e1300 = delta_1;
            let _e1301 = delta_1;
            d2_ = dot(_e1300, _e1301);
            let _e1304 = source[3u];
            let _e1306 = source[3u];
            r2_ = (_e1304 * _e1306);
            let _e1308 = d2_;
            let _e1310 = d2_;
            let _e1311 = r2_;
            if ((_e1308 <= 0.00000000000000000001f) || (_e1310 >= _e1311)) {
                continue;
            }
            let _e1314 = delta_1;
            let _e1315 = d2_;
            toward = (_e1314 * inverseSqrt(_e1315));
            let _e1319 = intensity_1[3u];
            spot_3 = (_e1319 > 0.5f);
            isArea = false;
            isPatterned = false;
            moreAt = 0i;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1322 = intensity_1[3u];
            if (abs((_e1322 - 0.5f)) > 1f) {
                let _e1329 = unnamed_1.localLights[1i][3u];
                let _e1331 = i_10;
                let _e1335 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1329) + (3i * (_e1331 - i32(_e1335))));
                let _e1340 = moreAt;
                param_384 = _e1340;
                let _e1341 = lightTexel_u0028_i1_u003b((&param_384));
                lampMore = _e1341;
                let _e1343 = lampMore[0u];
                let _e1347 = unnamed.drawLayers[0u];
                if ((i32(_e1343) & i32(_e1347)) == 0i) {
                    continue;
                }
                let _e1352 = lampMore[2u];
                isArea = (_e1352 > 0f);
                let _e1355 = lampMore[2u];
                isPatterned = (_e1355 < 0f);
                let _e1357 = isArea;
                if _e1357 {
                    spot_3 = false;
                    let _e1358 = moreAt;
                    param_385 = (_e1358 + 1i);
                    let _e1360 = lightTexel_u0028_i1_u003b((&param_385));
                    areaSide_2 = _e1360;
                    let _e1361 = moreAt;
                    param_386 = (_e1361 + 2i);
                    let _e1363 = lightTexel_u0028_i1_u003b((&param_386));
                    areaRise_2 = _e1363;
                }
            }
            let _e1364 = translucent;
            let _e1365 = isSoft;
            let _e1367 = isStrand;
            litThrough = ((_e1364 || _e1365) || _e1367);
            let _e1369 = n_24;
            let _e1370 = toward;
            let _e1373 = litThrough;
            let _e1376 = isArea;
            let _e1378 = (((dot(_e1369, _e1370) <= 0f) && !(_e1373)) && !(_e1376));
            phi_10754_ = _e1378;
            if _e1378 {
                let _e1379 = isCoated;
                phi_10752_ = _e1379;
                if _e1379 {
                    let _e1380 = smoothNormal_1;
                    let _e1381 = toward;
                    phi_10752_ = (dot(_e1380, _e1381) > 0f);
                }
                let _e1385 = phi_10752_;
                phi_10754_ = !(_e1385);
            }
            let _e1388 = phi_10754_;
            if _e1388 {
                continue;
            }
            let _e1389 = d2_;
            let _e1390 = r2_;
            ratio = (_e1389 / _e1390);
            let _e1392 = ratio;
            let _e1393 = ratio;
            cutoff = max(0f, (1f - (_e1392 * _e1393)));
            let _e1397 = cutoff;
            let _e1398 = cutoff;
            let _e1400 = d2_;
            attenuation = ((_e1397 * _e1398) / max(_e1400, 0.0001f));
            let _e1404 = lampMore[1u];
            if (_e1404 != 0f) {
                let _e1406 = d2_;
                let _e1409 = lampMore[1u];
                let _e1411 = attenuation;
                attenuation = (_e1411 * pow(max(_e1406, 0.0001f), _e1409));
            }
            let _e1413 = offset_14;
            param_387 = (_e1413 + 2i);
            let _e1415 = lightTexel_u0028_i1_u003b((&param_387));
            cone = _e1415;
            let _e1416 = offset_14;
            param_388 = (_e1416 + 3i);
            let _e1418 = lightTexel_u0028_i1_u003b((&param_388));
            settings_1 = _e1418;
            shadowSpread_1 = 1f;
            let _e1419 = spot_3;
            if _e1419 {
                let _e1420 = cone;
                let _e1422 = toward;
                angle_1 = dot(_e1420.xyz, -(_e1422));
                let _e1425 = angle_1;
                let _e1427 = cone[3u];
                if (_e1425 <= _e1427) {
                    continue;
                }
                let _e1430 = settings_1[0u];
                let _e1432 = cone[3u];
                if (_e1430 > _e1432) {
                    let _e1435 = cone[3u];
                    let _e1437 = settings_1[0u];
                    let _e1438 = angle_1;
                    let _e1440 = attenuation;
                    attenuation = (_e1440 * smoothstep(_e1435, _e1437, _e1438));
                }
                let _e1443 = cone[3u];
                let _e1445 = cone[3u];
                let _e1451 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1443 * _e1445)))) / max(0.001f, _e1451));
                let _e1454 = shadowSpread_1;
                if (_e1454 > 1f) {
                    let _e1456 = shadowSpread_1;
                    let _e1457 = angle_1;
                    shadowSpread_1 = max(1f, (_e1456 * _e1457));
                }
            }
            if NO_LAMP_PATTERNS {
                isPatterned = false;
            }
            let _e1460 = isPatterned;
            if _e1460 {
                let _e1461 = delta_1;
                let _e1463 = moreAt;
                param_389 = _e1463;
                let _e1464 = cone;
                param_390 = _e1464.xyz;
                param_391 = -(_e1461);
                let _e1466 = pixelX;
                param_392 = _e1466;
                let _e1467 = pixelY;
                param_393 = _e1467;
                let _e1468 = lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_389), (&param_390), (&param_391), (&param_392), (&param_393));
                let _e1469 = intensity_1;
                let _e1471 = (_e1469.xyz * _e1468);
                intensity_1[0u] = _e1471.x;
                intensity_1[1u] = _e1471.y;
                intensity_1[2u] = _e1471.z;
                let _e1478 = intensity_1;
                if !(any((_e1478.xyz > vec3<f32>(0f, 0f, 0f)))) {
                    continue;
                }
            }
            seen_1 = 1f;
            let _e1484 = settings_1[1u];
            if (_e1484 > 0.5f) {
                let _e1486 = d2_;
                let _e1489 = settings_1[1u];
                param_394 = _e1489;
                let _e1490 = spot_3;
                param_395 = _e1490;
                let _e1491 = source;
                param_396 = _e1491.xyz;
                let _e1493 = toward;
                param_397 = _e1493;
                param_398 = sqrt(_e1486);
                let _e1494 = shadowSpread_1;
                param_399 = _e1494;
                let _e1495 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399));
                seen_1 = _e1495;
            }
            phi_10913_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1498 = lampMore[3u];
                phi_10913_ = (_e1498 <= 0.5f);
            }
            let _e1501 = phi_10913_;
            if _e1501 {
                local_66 = 1f;
            } else {
                let _e1503 = lampMore[3u];
                let _e1506 = world_1;
                let _e1507 = smokeBall;
                let _e1511 = smokeBall[3u];
                let _e1512 = toward;
                let _e1515 = source;
                let _e1518 = i_10;
                param_400 = _e1518;
                param_401 = (i32(_e1503) - 1i);
                param_402 = (((_e1506 + _e1507.xyz) + (_e1512 * _e1511)) - _e1515.xyz);
                let _e1519 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_400), (&param_401), (&param_402));
                local_66 = _e1519;
            }
            let _e1520 = local_66;
            let _e1521 = seen_1;
            seen_1 = (_e1521 * _e1520);
            let _e1523 = seen_1;
            let _e1524 = attenuation;
            attenuation = (_e1524 * _e1523);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            coatReflected = vec3<f32>(0f, 0f, 0f);
            let _e1526 = isArea;
            if _e1526 {
                let _e1527 = cone;
                let _e1529 = toward;
                if (dot(_e1527.xyz, _e1529) >= 0f) {
                    continue;
                }
                let _e1532 = delta_1;
                param_403 = _e1532;
                let _e1533 = areaSide_2;
                param_404 = _e1533.xyz;
                let _e1535 = areaRise_2;
                param_405 = _e1535.xyz;
                let _e1537 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_403), (&param_404), (&param_405));
                areaArriving = _e1537;
                let _e1538 = areaArriving;
                solidAngle_1 = length(_e1538);
                let _e1540 = solidAngle_1;
                if (_e1540 <= 0.000000001f) {
                    continue;
                }
                let _e1542 = areaArriving;
                let _e1543 = solidAngle_1;
                toward = (_e1542 / vec3(_e1543));
                let _e1546 = d2_;
                let _e1548 = solidAngle_1;
                let _e1551 = lampMore[2u];
                let _e1553 = attenuation;
                attenuation = (_e1553 * ((max(_e1546, 0.0001f) * _e1548) / _e1551));
                let _e1555 = isCoated;
                if _e1555 {
                    param_406 = vec3<f32>(0f, 0f, 0f);
                    param_407 = 0f;
                    let _e1556 = coatLobe;
                    param_408 = _e1556;
                    let _e1558 = settings_1[3u];
                    param_409 = _e1558;
                    let _e1559 = smoothNormal_1;
                    param_410 = _e1559;
                    let _e1560 = v_15;
                    param_411 = _e1560;
                    let _e1561 = delta_1;
                    param_412 = _e1561;
                    let _e1562 = areaSide_2;
                    param_413 = _e1562.xyz;
                    let _e1564 = areaRise_2;
                    param_414 = _e1564.xyz;
                    let _e1566 = cone;
                    param_415 = _e1566.xyz;
                    let _e1568 = solidAngle_1;
                    param_416 = _e1568;
                    let _e1569 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_406), (&param_407), (&param_408), (&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416));
                    coatReflected = _e1569;
                }
                let _e1570 = n_24;
                let _e1571 = toward;
                areaUpright = dot(_e1570, _e1571);
                let _e1573 = litThrough;
                if !(_e1573) {
                    let _e1575 = solidAngle_1;
                    let _e1577 = areaUpright;
                    param_417 = _e1577;
                    param_418 = (_e1575 / 3.1415927f);
                    let _e1578 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_417), (&param_418));
                    areaRisen = _e1578;
                    let _e1579 = shadedBase;
                    param_419 = _e1579;
                    let _e1580 = metallic_5;
                    param_420 = _e1580;
                    let _e1581 = roughness_9;
                    param_421 = _e1581;
                    let _e1583 = settings_1[3u];
                    param_422 = _e1583;
                    let _e1584 = n_24;
                    param_423 = _e1584;
                    let _e1585 = v_15;
                    param_424 = _e1585;
                    let _e1586 = delta_1;
                    param_425 = _e1586;
                    let _e1587 = areaSide_2;
                    param_426 = _e1587.xyz;
                    let _e1589 = areaRise_2;
                    param_427 = _e1589.xyz;
                    let _e1591 = cone;
                    param_428 = _e1591.xyz;
                    let _e1593 = solidAngle_1;
                    param_429 = _e1593;
                    let _e1594 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_419), (&param_420), (&param_421), (&param_422), (&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428), (&param_429));
                    lampHighlight = _e1594;
                    let _e1595 = toward;
                    let _e1596 = n_24;
                    let _e1597 = areaUpright;
                    areaLeaning = (_e1595 - (_e1596 * _e1597));
                    let _e1600 = areaLeaning;
                    areaTilt = length(_e1600);
                    let _e1602 = areaTilt;
                    if (_e1602 > 0.00001f) {
                        let _e1604 = n_24;
                        let _e1605 = areaRisen;
                        let _e1607 = areaLeaning;
                        let _e1608 = areaRisen;
                        let _e1609 = areaRisen;
                        let _e1614 = areaTilt;
                        toward = ((_e1604 * _e1605) + (_e1607 * (sqrt(max(0f, (1f - (_e1608 * _e1609)))) / _e1614)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1619 = isStrand;
            if _e1619 {
                let _e1620 = shadedBase;
                param_430 = _e1620;
                let _e1621 = roughness_9;
                param_431 = _e1621;
                let _e1623 = settings_1[3u];
                param_432 = _e1623;
                let _e1624 = strand;
                param_433 = _e1624;
                let _e1625 = v_15;
                param_434 = _e1625;
                let _e1626 = toward;
                param_435 = _e1626;
                let _e1627 = seen_1;
                param_436 = _e1627;
                let _e1628 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_430), (&param_431), (&param_432), (&param_433), (&param_434), (&param_435), (&param_436));
                reflected = _e1628;
            } else {
                let _e1629 = isSoft;
                if _e1629 {
                    let _e1630 = shadedBase;
                    param_437 = _e1630;
                    let _e1631 = a2_4;
                    param_438 = _e1631;
                    let _e1633 = settings_1[3u];
                    param_439 = _e1633;
                    let _e1634 = scatter_2;
                    param_440 = _e1634;
                    let _e1635 = n_24;
                    param_441 = _e1635;
                    let _e1636 = smoothNormal_1;
                    param_442 = _e1636;
                    let _e1637 = v_15;
                    param_443 = _e1637;
                    let _e1638 = toward;
                    param_444 = _e1638;
                    let _e1639 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_437), (&param_438), (&param_439), (&param_440), (&param_441), (&param_442), (&param_443), (&param_444));
                    let _e1640 = seen_1;
                    param_445 = _e1640;
                    let _e1641 = scatter_2;
                    param_446 = _e1641;
                    let _e1642 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_445), (&param_446));
                    let _e1643 = seen_1;
                    reflected = (_e1639 * (_e1642 / vec3(max(_e1643, 0.00001f))));
                } else {
                    let _e1648 = shadedBase;
                    param_447 = _e1648;
                    let _e1649 = metallic_5;
                    param_448 = _e1649;
                    let _e1650 = a2_4;
                    param_449 = _e1650;
                    let _e1652 = settings_1[3u];
                    param_450 = _e1652;
                    let _e1653 = n_24;
                    param_451 = _e1653;
                    let _e1654 = v_15;
                    param_452 = _e1654;
                    let _e1655 = toward;
                    param_453 = _e1655;
                    let _e1656 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_447), (&param_448), (&param_449), (&param_450), (&param_451), (&param_452), (&param_453));
                    reflected = _e1656;
                }
            }
            let _e1657 = lampHighlight;
            let _e1658 = reflected;
            reflected = (_e1658 + _e1657);
            let _e1660 = translucent;
            if _e1660 {
                let _e1661 = farBase;
                let _e1662 = n_24;
                let _e1663 = toward;
                let _e1669 = reflected;
                reflected = (_e1669 + (_e1661 * (0.96f * max(-(dot(_e1662, _e1663)), 0f))));
            }
            let _e1671 = isCoated;
            if _e1671 {
                let _e1672 = isArea;
                if !(_e1672) {
                    let _e1674 = coatA2_;
                    param_454 = _e1674;
                    let _e1676 = settings_1[3u];
                    param_455 = _e1676;
                    let _e1677 = smoothNormal_1;
                    param_456 = _e1677;
                    let _e1678 = v_15;
                    param_457 = _e1678;
                    let _e1679 = toward;
                    param_458 = _e1679;
                    let _e1680 = coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_454), (&param_455), (&param_456), (&param_457), (&param_458));
                    coatReflected = _e1680;
                }
                let _e1681 = reflected;
                let _e1682 = coatShare_1;
                param_459 = _e1682;
                let _e1683 = smoothNormal_1;
                param_460 = _e1683;
                let _e1684 = v_15;
                param_461 = _e1684;
                let _e1685 = toward;
                param_462 = _e1685;
                let _e1686 = throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_459), (&param_460), (&param_461), (&param_462));
                let _e1688 = coatShare_1;
                let _e1689 = coatReflected;
                reflected = ((_e1681 * _e1686) + (_e1689 * _e1688));
            }
            let _e1692 = reflected;
            let _e1693 = intensity_1;
            let _e1696 = attenuation;
            let _e1699 = direct_1;
            direct_1 = (_e1699 + ((_e1692 * _e1693.xyz) * (_e1696 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1701 = k_6;
            k_6 = (_e1701 + 1i);
        }
    }
    let _e1703 = isStrand;
    if _e1703 {
        let _e1704 = roughness_9;
        local_67 = max(_e1704, 0.8f);
    } else {
        let _e1706 = roughness_9;
        local_67 = _e1706;
    }
    let _e1707 = shadedBase;
    param_463 = _e1707;
    let _e1708 = metallic_5;
    param_464 = _e1708;
    let _e1709 = local_67;
    param_465 = _e1709;
    let _e1710 = ao_3;
    param_466 = _e1710;
    let _e1711 = n_24;
    param_467 = _e1711;
    let _e1712 = v_15;
    param_468 = _e1712;
    let _e1713 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_463), (&param_464), (&param_465), (&param_466), (&param_467), (&param_468), (&param_469));
    let _e1714 = param_469;
    reflection_2 = _e1714;
    ambient_1 = _e1713;
    let _e1715 = translucent;
    if _e1715 {
        let _e1716 = n_24;
        let _e1718 = farBase;
        param_470 = _e1718;
        param_471 = 0f;
        param_472 = 1f;
        let _e1719 = ao_3;
        param_473 = _e1719;
        param_474 = -(_e1716);
        let _e1720 = v_15;
        param_475 = _e1720;
        let _e1721 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_470), (&param_471), (&param_472), (&param_473), (&param_474), (&param_475), (&param_476));
        let _e1722 = param_476;
        mirrored = _e1722;
        behind_1 = _e1721;
        let _e1723 = behind_1;
        let _e1724 = mirrored;
        let _e1726 = ambient_1;
        ambient_1 = (_e1726 + (_e1723 - _e1724));
    }
    let _e1728 = isCoated;
    if _e1728 {
        let _e1729 = smoothNormal_1;
        let _e1730 = v_15;
        coatFresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e1729, _e1730), 0f, 1f)), 5f)));
        let _e1737 = ambient_1;
        let _e1738 = reflection_2;
        let _e1740 = coatFresnel;
        let _e1743 = coatShare_1;
        spread_2 = ((_e1737 - _e1738) * mix(1f, ((1f - _e1740) * 0.9143f), _e1743));
        let _e1746 = coatFresnel;
        let _e1748 = coatFresnel;
        let _e1751 = coatShare_1;
        let _e1753 = reflection_2;
        reflection_2 = (_e1753 * mix(1f, ((1f - _e1746) * (1f - _e1748)), _e1751));
        let _e1755 = coatShare_1;
        let _e1756 = coatFresnel;
        let _e1759 = emission;
        emission = (_e1759 * (1f - (_e1755 * _e1756)));
        param_477 = vec3<f32>(0f, 0f, 0f);
        param_478 = 0f;
        let _e1761 = coatLobe;
        param_479 = _e1761;
        let _e1762 = ao_3;
        param_480 = _e1762;
        let _e1763 = smoothNormal_1;
        param_481 = _e1763;
        let _e1764 = v_15;
        param_482 = _e1764;
        let _e1765 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_477), (&param_478), (&param_479), (&param_480), (&param_481), (&param_482), (&param_483));
        let _e1766 = param_483;
        coatMirror = _e1766;
        let _e1767 = coatShare_1;
        let _e1768 = coatMirror;
        let _e1770 = reflection_2;
        reflection_2 = (_e1770 + (_e1768 * _e1767));
        let _e1772 = spread_2;
        let _e1773 = reflection_2;
        ambient_1 = (_e1772 + _e1773);
    }
    let _e1775 = shadedBase;
    param_484 = _e1775;
    let _e1776 = metallic_5;
    param_485 = _e1776;
    let _e1777 = ao_3;
    param_486 = _e1777;
    let _e1778 = n_24;
    param_487 = _e1778;
    let _e1779 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_484), (&param_485), (&param_486), (&param_487));
    flash_1 = _e1779;
    let _e1780 = debugView_u0028_();
    view_1 = _e1780;
    let _e1781 = view_1;
    if (_e1781 != 0i) {
        let _e1783 = direct_1;
        let _e1784 = flash_1;
        let _e1788 = unnamed.sun[3u];
        let _e1790 = ambient_1;
        let _e1791 = reflection_2;
        let _e1795 = unnamed.sun[3u];
        let _e1797 = reflection_2;
        let _e1800 = unnamed.sun[3u];
        let _e1802 = view_1;
        param_488 = _e1802;
        let _e1803 = base_9;
        param_489 = _e1803.xyz;
        let _e1805 = n_24;
        param_490 = _e1805;
        let _e1806 = roughness_9;
        param_491 = _e1806;
        param_492 = ((_e1783 + _e1784) * _e1788);
        param_493 = ((_e1790 - _e1791) * _e1795);
        param_494 = (_e1797 * _e1800);
        let _e1807 = shadow_3;
        param_495 = _e1807;
        let _e1808 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_488), (&param_489), (&param_490), (&param_491), (&param_492), (&param_493), (&param_494), (&param_495));
        return _e1808;
    }
    let _e1809 = flash_1;
    let _e1810 = ambient_1;
    ambient_1 = (_e1810 + _e1809);
    let _e1812 = direct_1;
    let _e1813 = ambient_1;
    let _e1815 = emission;
    param_496 = ((_e1812 + _e1813) + _e1815);
    let _e1817 = applyHaze_u0028_vf3_u003b((&param_496));
    let _e1820 = unnamed.sun[3u];
    radiance = (_e1817 * _e1820);
    let _e1822 = transmittedFraction;
    if (_e1822 > 0f) {
        let _e1824 = n_24;
        let _e1825 = v_15;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1824, _e1825), 0f, 1f)), 5f))));
        let _e1833 = isCoated;
        if _e1833 {
            let _e1834 = fresnelLoss;
            let _e1836 = coatShare_1;
            let _e1837 = smoothNormal_1;
            let _e1838 = v_15;
            fresnelLoss = (1f - ((1f - _e1834) * (1f - (_e1836 * (0.04f + (0.96f * pow((1f - clamp(dot(_e1837, _e1838), 0f, 1f)), 5f)))))));
        }
        let _e1849 = n_24;
        param_497 = _e1849;
        let _e1850 = v_15;
        param_498 = _e1850;
        let _e1851 = roughness_9;
        param_499 = _e1851;
        let _e1852 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_497), (&param_498), (&param_499));
        let _e1853 = base_9;
        let _e1856 = transmittedFraction;
        let _e1857 = fresnelLoss;
        let _e1861 = radiance;
        radiance = (_e1861 + ((_e1852 * _e1853.xyz) * (_e1856 * (1f - _e1857))));
    }
    let _e1864 = surfaceMode[1u];
    if (_e1864 > 0.5f) {
        let _e1866 = radiance;
        let _e1869 = clamp(_e1866, vec3(0f), vec3(65504f));
        let _e1871 = base_9[3u];
        return vec4<f32>(_e1869.x, _e1869.y, _e1869.z, _e1871);
    }
    let _e1876 = radiance;
    param_500 = _e1876;
    let _e1877 = linearToSrgb_u0028_vf3_u003b((&param_500));
    let _e1879 = base_9[3u];
    return vec4<f32>(_e1877.x, _e1877.y, _e1877.z, _e1879);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e339 = gl_FragCoord_1;
    let _e342 = unnamed.pixelToNdc;
    let _e346 = unnamed.pixelToNdc;
    let _e348 = ((_e339.xy * _e342.xy) + _e346.zw);
    let _e351 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e348.x, _e348.y, 1f, _e351);
    let _e356 = unnamed.drawMaterial;
    let _e357 = _e356.xy;
    let _e359 = unnamed.drawTransmission;
    let _e360 = _e359.yz;
    surfaceMode = vec4<f32>(_e357.x, _e357.y, _e360.x, _e360.y);
    let _e367 = unnamed.drawFactors;
    let _e368 = _e367.xyz;
    let _e371 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e368.x, _e368.y, _e368.z, _e371);
    let _e376 = physicalColor_u0028_();
    pixel = _e376;
    let _e377 = debugView_u0028_();
    if (_e377 == 0i) {
        let _e379 = softEdge_u0028_();
        let _e381 = pixel[3u];
        pixel[3u] = (_e381 * _e379);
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
