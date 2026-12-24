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

    let _e332 = screenPosition[3u];
    reach = _e332;
    let _e333 = reach;
    if (_e333 <= 0f) {
        return 1f;
    }
    let _e335 = screenPosition;
    let _e338 = screenPosition[2u];
    ndc = (_e335.xy / vec2(_e338));
    let _e341 = ndc;
    uv = ((_e341 * 0.5f) + vec2(0.5f));
    let _e346 = uv[1u];
    uv[1u] = (1f - _e346);
    let _e349 = uv;
    let _e350 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e349, 0f);
    d = _e350.x;
    let _e352 = d;
    if (_e352 <= 0f) {
        return 1f;
    }
    let _e355 = unnamed_1.cameraInverse;
    let _e356 = ndc;
    let _e357 = d;
    hit = (_e355 * vec4<f32>(_e356.x, _e356.y, _e357, 1f));
    let _e363 = hit[3u];
    let _e364 = hit;
    let _e367 = (_e364.xyz / vec3(_e363));
    hit[0u] = _e367.x;
    hit[1u] = _e367.y;
    hit[2u] = _e367.z;
    let _e374 = hit;
    let _e376 = world_1;
    behind = (_e374.xyz - _e376);
    let _e378 = behind;
    let _e379 = world_1;
    let _e381 = unnamed.camera;
    if (dot(_e378, (_e379 - _e381.xyz)) > 0f) {
        let _e386 = behind;
        local = length(_e386);
    } else {
        local = 0f;
    }
    let _e388 = local;
    gap = _e388;
    let _e389 = reach;
    let _e390 = gap;
    return smoothstep(0f, _e389, _e390);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e324 = mapRegion_1[3u];
    return ((i32(_e324) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e324 = (*c);
    (*c) = clamp(_e324, vec3(0f), vec3(1f));
    let _e328 = (*c);
    let _e333 = (*c);
    let _e335 = (*c);
    return select(((pow(_e328, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e333 * 12.92f), (_e335 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e324 = (*c_1);
    let _e330 = (*c_1);
    let _e333 = (*c_1);
    return select(pow(((_e324 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e330 / vec3(12.92f)), (_e333 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_8360_: bool;

    let _e338 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e338));
    let _e341 = gl_FragCoord_1;
    let _e343 = size;
    uv_1 = (_e341.xy / _e343);
    let _e346 = surfaceMode[3u];
    if (_e346 > 0f) {
        let _e348 = (*v);
        let _e350 = (*n);
        let _e352 = surfaceMode[2u];
        ray = refract(-(_e348), _e350, (1f / max(_e352, 1f)));
        let _e357 = unnamed_1.cameraViewProjection;
        let _e358 = world_1;
        entry = (_e357 * vec4<f32>(_e358.x, _e358.y, _e358.z, 1f));
        let _e365 = unnamed_1.cameraViewProjection;
        let _e366 = world_1;
        let _e367 = ray;
        let _e369 = surfaceMode[3u];
        let _e371 = (_e366 + (_e367 * _e369));
        exitClip = (_e365 * vec4<f32>(_e371.x, _e371.y, _e371.z, 1f));
        let _e378 = entry[3u];
        let _e379 = (_e378 > 0f);
        phi_8360_ = _e379;
        if _e379 {
            let _e381 = exitClip[3u];
            phi_8360_ = (_e381 > 0f);
        }
        let _e384 = phi_8360_;
        if _e384 {
            let _e385 = exitClip;
            let _e388 = exitClip[3u];
            let _e391 = entry;
            let _e394 = entry[3u];
            screenShift = (((_e385.xy / vec2(_e388)) - (_e391.xy / vec2(_e394))) * 0.5f);
            let _e400 = screenShift[1u];
            screenShift[1u] = -(_e400);
            let _e403 = screenShift;
            let _e404 = uv_1;
            uv_1 = (_e404 + _e403);
        }
    }
    let _e406 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e406));
    let _e411 = uv_1;
    let _e412 = size;
    let _e415 = limit;
    let _e417 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e411, (vec2(0.5f) / _e412), _e415));
    c_2 = _e417.xyz;
    let _e419 = (*roughness);
    let _e420 = (*roughness);
    let _e424 = size[1u];
    blurTexels = (((_e419 * _e420) * 0.02f) * _e424);
    let _e426 = blurTexels;
    if (_e426 >= 1f) {
        let _e428 = blurTexels;
        let _e429 = size;
        step_ = (vec2(_e428) / _e429);
        let _e432 = uv_1;
        let _e434 = step_[0u];
        let _e436 = step_[1u];
        let _e439 = size;
        let _e442 = limit;
        let _e444 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e432 + vec2<f32>(_e434, _e436)), (vec2(0.5f) / _e439), _e442));
        let _e446 = c_2;
        c_2 = (_e446 + _e444.xyz);
        let _e448 = uv_1;
        let _e450 = step_[0u];
        let _e453 = step_[1u];
        let _e456 = size;
        let _e459 = limit;
        let _e461 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e448 + vec2<f32>(-(_e450), _e453)), (vec2(0.5f) / _e456), _e459));
        let _e463 = c_2;
        c_2 = (_e463 + _e461.xyz);
        let _e465 = uv_1;
        let _e467 = step_[0u];
        let _e469 = step_[1u];
        let _e473 = size;
        let _e476 = limit;
        let _e478 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e465 + vec2<f32>(_e467, -(_e469))), (vec2(0.5f) / _e473), _e476));
        let _e480 = c_2;
        c_2 = (_e480 + _e478.xyz);
        let _e482 = uv_1;
        let _e483 = step_;
        let _e485 = size;
        let _e488 = limit;
        let _e490 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e482 - _e483), (vec2(0.5f) / _e485), _e488));
        let _e492 = c_2;
        c_2 = (_e492 + _e490.xyz);
        let _e494 = c_2;
        c_2 = (_e494 * 0.2f);
    }
    let _e497 = surfaceMode[1u];
    if (_e497 > 0.5f) {
        let _e499 = c_2;
        local_1 = _e499;
    } else {
        let _e500 = c_2;
        param = _e500;
        let _e501 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e501;
    }
    let _e502 = local_1;
    return _e502;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e326 = unnamed_1.hazeColors[1i];
    let _e328 = (*light);
    let _e331 = (*light);
    return (_e326.xyz * ((0.42f * pow(_e328, 38f)) + (0.29f * pow(_e331, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e327 = unnamed.sun;
    let _e330 = unnamed.sun;
    if (dot(_e327.xyz, _e330.xyz) > 0.00000000000000000001f) {
        let _e334 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e334, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e338 = local_2;
    away = _e338;
    let _e340 = unnamed.fog;
    let _e344 = unnamed_1.hazeColors[0i];
    let _e346 = away;
    return mix(_e340.xyz, _e344.xyz, vec3(_e346));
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

    let _e334 = unnamed.fog[3u];
    if (_e334 <= 0f) {
        let _e336 = (*c_3);
        return _e336;
    }
    let _e337 = world_1;
    let _e339 = unnamed.camera;
    path = (_e337 - _e339.xyz);
    let _e342 = path;
    dist = length(_e342);
    let _e344 = path;
    let _e345 = dist;
    let _e350 = unnamed.sun;
    light_2 = max(0f, dot((_e344 / vec3(max(_e345, 0.001f))), _e350.xyz));
    let _e356 = unnamed.fog[3u];
    let _e358 = dist;
    let _e363 = world_1[1u];
    air = (1f - exp(((-(_e356) * max(0f, (_e358 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e363 * 0.05f)), 0f, 1f))))));
    let _e372 = light_2;
    param_1 = _e372;
    let _e373 = hazeColor_u0028_f1_u003b((&param_1));
    let _e374 = light_2;
    param_2 = _e374;
    let _e375 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e373 + _e375);
    let _e377 = (*c_3);
    let _e378 = airColor;
    param_3 = _e378;
    let _e379 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e380 = air;
    return mix(_e377, _e379, vec3(_e380));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e327 = unnamed_1.bakedLight[0i];
    let _e330 = (*x);
    let _e331 = (*y);
    let _e334 = textureLoad(environmentMapTexture, (vec2<i32>(_e327.xy) + vec2<i32>(_e330, _e331)), 0i);
    return _e334;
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
    var phi_4788_: bool;
    var phi_4795_: bool;

    let _e346 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e346.xyz);
    phi_4788_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e353 = unnamed_1.bakedLight[0i][2u];
        phi_4788_ = (_e353 < 0.5f);
    }
    let _e356 = phi_4788_;
    phi_4795_ = _e356;
    if !(_e356) {
        let _e359 = count[0u];
        phi_4795_ = (_e359 < 1i);
    }
    let _e362 = phi_4795_;
    if _e362 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e363 = world_1;
    let _e366 = unnamed_1.bakedLight[1i];
    let _e371 = unnamed_1.bakedLight[2i];
    cell = ((_e363 - _e366.xyz) / _e371.xyz);
    let _e374 = count;
    last = vec3<f32>((_e374 - vec3(1i)));
    let _e378 = cell;
    let _e380 = cell;
    let _e381 = last;
    beyond = max(-(_e378), (_e380 - _e381));
    let _e385 = beyond[0u];
    let _e387 = beyond[1u];
    let _e389 = beyond[2u];
    if (max(_e385, max(_e387, _e389)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e393 = cell;
    let _e397 = last;
    at = vec3<i32>(clamp(floor((_e393 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e397));
    let _e403 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e403) / 8i);
    let _e407 = at[2u];
    let _e409 = count[1u];
    let _e412 = at[1u];
    let _e415 = count[0u];
    let _e418 = at[0u];
    index = ((((_e407 * _e409) + _e412) * _e415) + _e418);
    let _e420 = index;
    let _e421 = columns;
    x_1 = ((_e420 - (i32(floor((f32(_e420) / f32(_e421)))) * _e421)) * 8i);
    let _e433 = unnamed_1.bakedLight[1i][3u];
    let _e435 = index;
    let _e436 = columns;
    y_1 = (i32(_e433) + ((_e435 / _e436) * 9i));
    let _e440 = x_1;
    param_4 = (_e440 + 3i);
    let _e442 = y_1;
    param_5 = _e442;
    let _e443 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e443.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e446 = (*n_1);
    across = vec4<f32>(1f, _e446.x, _e446.y, _e446.z);
    let _e451 = x_1;
    param_6 = _e451;
    let _e452 = y_1;
    param_7 = _e452;
    let _e453 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e454 = across;
    let _e456 = x_1;
    param_8 = (_e456 + 1i);
    let _e458 = y_1;
    param_9 = _e458;
    let _e459 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e460 = across;
    let _e462 = x_1;
    param_10 = (_e462 + 2i);
    let _e464 = y_1;
    param_11 = _e464;
    let _e465 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e466 = across;
    light_3 = vec3<f32>(dot(_e453, _e454), dot(_e459, _e460), dot(_e465, _e466));
    let _e469 = light_3;
    let _e473 = unnamed_1.skyLight[1i];
    let _e478 = unnamed.sun[3u];
    param_12 = ((max(_e469, vec3<f32>(0f, 0f, 0f)) * _e473.xyz) * _e478);
    let _e480 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e480;
}

fn debugDraw_u0028_() -> i32 {
    let _e324 = mapRegion_1[3u];
    return (i32(_e324) >> u32(10i));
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
    let _e338 = (*view);
    if (_e338 == 1i) {
        let _e340 = (*base);
        param_13 = _e340;
        let _e341 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e341;
    } else {
        let _e342 = (*view);
        if (_e342 == 2i) {
            let _e344 = (*n_2);
            c_4 = clamp(((_e344 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e351 = (*view);
            if (_e351 == 3i) {
                let _e353 = (*roughness_1);
                c_4 = vec3(_e353);
            } else {
                let _e355 = (*view);
                if (_e355 == 4i) {
                    let _e357 = world_1;
                    let _e359 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e357, _e359.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e368 = (*view);
                    if (_e368 == 5i) {
                        let _e370 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e370 + 1i)) * 10368889u) & 16777215u);
                        let _e375 = id;
                        let _e379 = id;
                        let _e384 = id;
                        c_4 = (vec3<f32>(f32((_e375 >> u32(16i))), f32(((_e379 >> u32(8i)) & 255u)), f32((_e384 & 255u))) / vec3(255f));
                    } else {
                        let _e390 = (*view);
                        if (_e390 == 6i) {
                            let _e392 = (*direct);
                            param_14 = _e392;
                            let _e393 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e393;
                        } else {
                            let _e394 = (*view);
                            if (_e394 == 7i) {
                                let _e396 = (*indirect);
                                param_15 = _e396;
                                let _e397 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e397;
                            } else {
                                let _e398 = (*view);
                                if (_e398 == 8i) {
                                    let _e400 = (*reflection);
                                    param_16 = _e400;
                                    let _e401 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e401;
                                } else {
                                    let _e402 = (*view);
                                    if (_e402 == 9i) {
                                        let _e404 = (*shadow);
                                        c_4 = vec3(_e404);
                                    } else {
                                        let _e406 = (*view);
                                        if (_e406 == 12i) {
                                            let _e408 = (*n_2);
                                            param_17 = _e408;
                                            let _e409 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e409;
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
    let _e410 = c_4;
    return vec4<f32>(_e410.x, _e410.y, _e410.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e329 = unnamed_1.rainMap[2i][1u];
    side = i32(_e329);
    let _e331 = side;
    let _e333 = (*at_1);
    (*at_1) = (_e333 & vec2((_e331 - 1i)));
    let _e336 = (*layer);
    let _e337 = side;
    let _e343 = (*at_1)[0u];
    let _e348 = (*at_1)[1u];
    let _e350 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e336 * (_e337 >> u32(2i)))) + (_e343 >> u32(2i))), _e348), 0i);
    let _e352 = (*at_1)[0u];
    let _e353 = (_e352 & 3i);
    return select(select(select(_e350[0i], _e350[1i], (1i == _e353)), _e350[2i], (2i == _e353)), _e350[3i], (3i == _e353));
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
    var phi_3312_: bool;

    let _e344 = (*layer_1);
    if (_e344 == 0i) {
        let _e349 = unnamed_1.rainMap[2i][2u];
        local_3 = _e349;
    } else {
        let _e353 = unnamed_1.rainMap[2i][3u];
        local_3 = _e353;
    }
    let _e354 = local_3;
    if (_e354 < 0.5f) {
        return 0f;
    }
    let _e356 = (*layer_1);
    let _e359 = unnamed_1.rainMap[_e356];
    window = _e359;
    let _e360 = (*p);
    let _e362 = window;
    let _e365 = (*p)[1u];
    let _e371 = unnamed_1.rainMap[2i][0u];
    let _e374 = (*n_3);
    at_2 = ((((_e360.xz + (_e362.zw * _e365)) / vec2(_e371)) + (_e374.xz * 1.5f)) - vec2(0.5f));
    let _e381 = (*p)[1u];
    let _e385 = unnamed_1.rainMap[2i][0u];
    let _e388 = (*n_3)[1u];
    height = (_e381 + ((1.5f * _e385) * _e388));
    let _e391 = at_2;
    first = floor(_e391);
    let _e393 = first;
    let _e394 = window;
    inside = (_e393 - _e394.xy);
    let _e397 = inside;
    let _e399 = any((_e397 < vec2<f32>(0f, 0f)));
    phi_3312_ = _e399;
    if !(_e399) {
        let _e401 = inside;
        let _e405 = unnamed_1.rainMap[2i][1u];
        phi_3312_ = any((_e401 >= vec2((_e405 - 1f))));
    }
    let _e411 = phi_3312_;
    if _e411 {
        return 0f;
    }
    let _e412 = first;
    texel = vec2<i32>(_e412);
    let _e414 = at_2;
    let _e415 = first;
    f = (_e414 - _e415);
    let _e417 = texel;
    param_18 = _e417;
    let _e418 = (*layer_1);
    param_19 = _e418;
    let _e419 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e420 = texel;
    param_20 = (_e420 + vec2<i32>(1i, 0i));
    let _e422 = (*layer_1);
    param_21 = _e422;
    let _e423 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e424 = texel;
    param_22 = (_e424 + vec2<i32>(0i, 1i));
    let _e426 = (*layer_1);
    param_23 = _e426;
    let _e427 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e428 = texel;
    param_24 = (_e428 + vec2<i32>(1i, 1i));
    let _e430 = (*layer_1);
    param_25 = _e430;
    let _e431 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e419, _e423, _e427, _e431);
    let _e433 = above;
    let _e434 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e433 > vec4(_e434)));
    let _e439 = covered[0u];
    let _e441 = covered[1u];
    let _e443 = f[0u];
    let _e446 = covered[2u];
    let _e448 = covered[3u];
    let _e450 = f[0u];
    let _e453 = f[1u];
    return mix(mix(_e439, _e441, _e443), mix(_e446, _e448, _e450), _e453);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e327 = (*v_1);
    let _e328 = (*v_1);
    length2_ = dot(_e327, _e328);
    let _e330 = length2_;
    if (_e330 > 0.00000000000000000001f) {
        let _e332 = (*v_1);
        let _e333 = length2_;
        local_4 = (_e332 * inverseSqrt(_e333));
    } else {
        let _e336 = (*fallback);
        local_4 = _e336;
    }
    let _e337 = local_4;
    return _e337;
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

    let _e337 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e337);
    let _e341 = unnamed_1.weatherData[2i];
    let _e346 = unnamed_1.weatherData[3i][3u];
    slant = (_e341.xy / vec2(max(_e346, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e350 = i;
        if (_e350 < 8i) {
            let _e352 = i;
            let _e353 = count_1;
            if (_e352 >= _e353) {
                break;
            }
            let _e355 = i;
            let _e360 = unnamed_1.weatherData[(4i + (2i * _e355))];
            lo = _e360.xyz;
            let _e362 = i;
            let _e367 = unnamed_1.weatherData[(5i + (2i * _e362))];
            hi = _e367.xyz;
            let _e370 = lo[1u];
            let _e372 = (*p_1)[1u];
            h = (_e370 - _e372);
            let _e374 = h;
            if (_e374 < 0f) {
                continue;
            }
            let _e376 = (*p_1);
            let _e378 = slant;
            let _e379 = h;
            q = (_e376.xz - (_e378 * _e379));
            let _e383 = q[0u];
            let _e385 = lo[0u];
            let _e388 = hi[0u];
            let _e390 = q[0u];
            let _e394 = q[1u];
            let _e396 = lo[2u];
            let _e399 = hi[2u];
            let _e401 = q[1u];
            inside_1 = min(min((_e383 - _e385), (_e388 - _e390)), min((_e394 - _e396), (_e399 - _e401)));
            let _e405 = h;
            edge = (0.08f + (0.03f * _e405));
            let _e408 = cover;
            let _e409 = edge;
            let _e411 = edge;
            let _e412 = inside_1;
            cover = max(_e408, smoothstep(-(_e409), _e411, _e412));
            continue;
        } else {
            break;
        }
        continuing {
            let _e415 = i;
            i = (_e415 + 1i);
        }
    }
    let _e417 = cover;
    return _e417;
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

    let _e339 = unnamed_1.weatherData[1i][2u];
    flash = _e339;
    let _e340 = flash;
    if (NO_WEATHER || (_e340 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e343 = world_1;
    param_26 = _e343;
    let _e344 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e345 = surfaceNormal_1;
    param_27 = _e345;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e346 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e347 = world_1;
    param_29 = _e347;
    param_30 = _e346;
    param_31 = 0i;
    let _e348 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e344, _e348);
    let _e350 = cover_1;
    open = (1f - (0.75f * _e350));
    let _e353 = flash;
    let _e354 = open;
    let _e358 = unnamed_1.weatherData[3i];
    let _e361 = (*base_1);
    let _e363 = (*metallic);
    let _e366 = (*ao);
    let _e369 = (*n_4)[1u];
    return (((((_e358.xyz * (_e353 * _e354)) * _e361) * (1f - _e363)) * _e366) * (0.35f + (0.65f * max(_e369, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e325 = (*uv_2);
    let _e326 = (*pitch);
    let _e331 = (*pitch);
    return ((vec2(1f) + (_e325 * (_e326 - 2f))) / vec2(_e331));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3845_: bool;

    let _e325 = (*ray_1);
    a = abs(_e325);
    let _e328 = a[0u];
    let _e330 = a[1u];
    let _e331 = (_e328 >= _e330);
    phi_3845_ = _e331;
    if _e331 {
        let _e333 = a[0u];
        let _e335 = a[2u];
        phi_3845_ = (_e333 >= _e335);
    }
    let _e338 = phi_3845_;
    if _e338 {
        let _e340 = (*ray_1)[0u];
        return select(1i, 0i, (_e340 >= 0f));
    }
    let _e344 = a[1u];
    let _e346 = a[2u];
    if (_e344 >= _e346) {
        let _e349 = (*ray_1)[1u];
        return select(3i, 2i, (_e349 >= 0f));
    }
    let _e353 = (*ray_1)[2u];
    return select(5i, 4i, (_e353 >= 0f));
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

    let _e333 = (*d_1);
    param_32 = _e333;
    let _e334 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e334;
    let _e335 = face;
    if (_e335 < 2i) {
        let _e337 = face;
        if (_e337 == 0i) {
            let _e340 = (*d_1)[2u];
            local_5 = -(_e340);
        } else {
            let _e343 = (*d_1)[2u];
            local_5 = _e343;
        }
        let _e344 = local_5;
        let _e346 = (*d_1)[1u];
        let _e350 = (*d_1)[0u];
        st = (vec2<f32>(_e344, -(_e346)) / vec2(abs(_e350)));
    } else {
        let _e354 = face;
        if (_e354 < 4i) {
            let _e357 = (*d_1)[0u];
            let _e358 = face;
            if (_e358 == 2i) {
                let _e361 = (*d_1)[2u];
                local_6 = _e361;
            } else {
                let _e363 = (*d_1)[2u];
                local_6 = -(_e363);
            }
            let _e365 = local_6;
            let _e368 = (*d_1)[1u];
            st = (vec2<f32>(_e357, _e365) / vec2(abs(_e368)));
        } else {
            let _e372 = face;
            if (_e372 == 4i) {
                let _e375 = (*d_1)[0u];
                local_7 = _e375;
            } else {
                let _e377 = (*d_1)[0u];
                local_7 = -(_e377);
            }
            let _e379 = local_7;
            let _e381 = (*d_1)[1u];
            let _e385 = (*d_1)[2u];
            st = (vec2<f32>(_e379, -(_e381)) / vec2(abs(_e385)));
        }
    }
    let _e389 = face;
    let _e392 = st;
    param_33 = ((_e392 * 0.5f) + vec2(0.5f));
    let _e396 = (*pitch_1);
    param_34 = _e396;
    let _e397 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e389), 0f) + _e397);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var top: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e333 = (*area)[2u];
    side_1 = _e333;
    top = 0f;
    i_1 = 0i;
    loop {
        let _e334 = i_1;
        let _e335 = (*level);
        if (_e334 < _e335) {
            let _e337 = side_1;
            let _e339 = top;
            top = (_e339 + (_e337 + 2f));
            let _e341 = side_1;
            side_1 = max((0.5f * _e341), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e344 = i_1;
            i_1 = (_e344 + 1i);
        }
    }
    let _e346 = side_1;
    let _e348 = (*d_2);
    param_35 = _e348;
    param_36 = (_e346 + 2f);
    let _e349 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    let _e350 = side_1;
    at_3 = (_e349 * (_e350 + 2f));
    let _e353 = (*area);
    let _e356 = at_3[0u];
    let _e358 = at_3[1u];
    let _e359 = top;
    let _e363 = textureDimensions(environmentMapTexture, 0i);
    let _e367 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e353.xy + vec2<f32>(_e356, (_e358 + _e359))) / vec2<f32>(vec2<i32>(_e363))), 0f);
    return _e367;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_5: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var sum: vec4<f32>;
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
    var bend: f32;
    var arc: f32;
    var steps: i32;
    var open_1: bool;
    var param_37: vec4<f32>;
    var param_38: vec3<f32>;
    var param_39: i32;
    var hidden: bool;
    var last_1: f32;
    var hit_1: f32;
    var texel_1: f32;
    var edge_1: f32;
    var gap_1: f32;
    var there: f32;
    var run: f32;
    var at_4: vec3<f32>;
    var k: i32;
    var angle: f32;
    var d_3: vec3<f32>;
    var far: f32;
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
    var blur: f32;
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
    var phi_7352_: bool;
    var phi_7699_: bool;

    sum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e391 = sum;
        return _e391;
    }
    let _e395 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e395);
    i_2 = 0i;
    loop {
        let _e397 = i_2;
        if (_e397 < 4i) {
            let _e399 = i_2;
            let _e400 = count_2;
            let _e401 = (_e399 >= _e400);
            phi_7352_ = _e401;
            if !(_e401) {
                let _e404 = sum[3u];
                phi_7352_ = (_e404 >= 1f);
            }
            let _e407 = phi_7352_;
            if _e407 {
                break;
            }
            let _e408 = i_2;
            let _e413 = unnamed_1.liveProbes[(1i + (3i * _e408))];
            shape = _e413;
            let _e414 = i_2;
            let _e419 = unnamed_1.liveProbes[(2i + (3i * _e414))];
            size_1 = _e419;
            let _e420 = i_2;
            let _e425 = unnamed_1.liveProbes[(3i + (3i * _e420))];
            area_1 = _e425;
            let _e426 = size_1;
            let _e428 = world_1;
            let _e429 = shape;
            inside_2 = (_e426.xyz - abs((_e428 - _e429.xyz)));
            let _e435 = inside_2[0u];
            let _e437 = inside_2[1u];
            let _e439 = inside_2[2u];
            margin = min(_e435, min(_e437, _e439));
            let _e442 = margin;
            if (_e442 <= 0f) {
                continue;
            }
            let _e445 = shape[3u];
            if (_e445 > 0f) {
                let _e447 = margin;
                let _e449 = shape[3u];
                local_8 = min((_e447 / _e449), 1f);
            } else {
                local_8 = 1f;
            }
            let _e452 = local_8;
            let _e454 = sum[3u];
            w = min(_e452, (1f - _e454));
            let _e457 = world_1;
            let _e458 = shape;
            from_ = (_e457 - _e458.xyz);
            let _e461 = from_;
            let _e462 = (*n_5);
            let _e463 = from_;
            start = (_e461 + (_e462 * (0.02f + (0.01f * length(_e463)))));
            let _e469 = start;
            away_1 = length(_e469);
            let _e471 = start;
            let _e472 = away_1;
            side_2 = (_e471 / vec3(_e472));
            let _e475 = (*r);
            let _e476 = (*r);
            let _e477 = side_2;
            let _e479 = side_2;
            across_1 = (_e475 - (_e479 * dot(_e476, _e477)));
            let _e482 = across_1;
            bend = length(_e482);
            let _e484 = bend;
            let _e485 = (*r);
            let _e486 = side_2;
            arc = atan2(_e484, dot(_e485, _e486));
            let _e489 = bend;
            let _e491 = across_1;
            across_1 = (_e491 / vec3(max(_e489, 0.0001f)));
            let _e494 = arc;
            steps = i32(clamp(ceil((_e494 * 14f)), 2f, 40f));
            let _e499 = away_1;
            let _e500 = area_1;
            param_37 = _e500;
            let _e501 = side_2;
            param_38 = _e501;
            param_39 = 0i;
            let _e502 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_37), (&param_38), (&param_39));
            open_1 = ((_e499 * _e502.w) < 1.04f);
            let _e506 = open_1;
            hidden = !(_e506);
            last_1 = 0f;
            hit_1 = -1f;
            let _e509 = area_1[2u];
            texel_1 = (3f / _e509);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            there = 0f;
            run = 0f;
            let _e511 = (*r);
            at_4 = _e511;
            k = 1i;
            loop {
                let _e512 = k;
                if (_e512 <= 40i) {
                    let _e514 = k;
                    let _e515 = steps;
                    if (_e514 > _e515) {
                        break;
                    }
                    let _e517 = arc;
                    let _e518 = k;
                    let _e521 = steps;
                    angle = ((_e517 * f32(_e518)) / f32(_e521));
                    let _e524 = angle;
                    let _e526 = side_2;
                    let _e528 = angle;
                    let _e530 = across_1;
                    d_3 = ((_e526 * cos(_e524)) + (_e530 * sin(_e528)));
                    let _e533 = away_1;
                    let _e534 = bend;
                    let _e536 = arc;
                    let _e537 = angle;
                    far = ((_e533 * _e534) / max(sin((_e536 - _e537)), 0.00001f));
                    let _e542 = far;
                    let _e543 = area_1;
                    param_40 = _e543;
                    let _e544 = d_3;
                    param_41 = _e544;
                    param_42 = 0i;
                    let _e545 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_40), (&param_41), (&param_42));
                    if ((_e542 * _e545.w) <= 1.02f) {
                        open_1 = true;
                        hidden = false;
                        let _e549 = d_3;
                        at_4 = _e549;
                    } else {
                        let _e550 = open_1;
                        if _e550 {
                            let _e551 = last_1;
                            lo_1 = _e551;
                            let _e552 = angle;
                            hi_1 = _e552;
                            b = 0i;
                            loop {
                                let _e553 = b;
                                if (_e553 < 5i) {
                                    let _e555 = lo_1;
                                    let _e556 = hi_1;
                                    mid = (0.5f * (_e555 + _e556));
                                    let _e559 = mid;
                                    let _e561 = side_2;
                                    let _e563 = mid;
                                    let _e565 = across_1;
                                    d_3 = ((_e561 * cos(_e559)) + (_e565 * sin(_e563)));
                                    let _e568 = away_1;
                                    let _e569 = bend;
                                    let _e571 = area_1;
                                    param_43 = _e571;
                                    let _e572 = d_3;
                                    param_44 = _e572;
                                    param_45 = 0i;
                                    let _e573 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
                                    let _e576 = arc;
                                    let _e577 = mid;
                                    if (((_e568 * _e569) * _e573.w) > sin((_e576 - _e577))) {
                                        let _e581 = mid;
                                        hi_1 = _e581;
                                    } else {
                                        let _e582 = mid;
                                        lo_1 = _e582;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e583 = b;
                                    b = (_e583 + 1i);
                                }
                            }
                            let _e585 = hi_1;
                            let _e586 = texel_1;
                            let _e589 = side_2;
                            let _e591 = hi_1;
                            let _e592 = texel_1;
                            let _e595 = across_1;
                            let _e598 = area_1;
                            param_46 = _e598;
                            param_47 = ((_e589 * cos((_e585 + _e586))) + (_e595 * sin((_e591 + _e592))));
                            param_48 = 0i;
                            let _e599 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_46), (&param_47), (&param_48));
                            beyond_1 = _e599.w;
                            let _e601 = away_1;
                            let _e602 = hi_1;
                            let _e605 = arc;
                            let _e606 = hi_1;
                            run = ((_e601 * sin(_e602)) / max(sin((_e605 - _e606)), 0.00001f));
                            let _e611 = hi_1;
                            let _e612 = texel_1;
                            let _e615 = side_2;
                            let _e617 = hi_1;
                            let _e618 = texel_1;
                            let _e621 = across_1;
                            at_4 = ((_e615 * cos((_e611 - _e612))) + (_e621 * sin((_e617 - _e618))));
                            let _e624 = area_1;
                            param_49 = _e624;
                            let _e625 = at_4;
                            param_50 = _e625;
                            param_51 = 0i;
                            let _e626 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_49), (&param_50), (&param_51));
                            let _e628 = beyond_1;
                            if (_e626.w > (0.85f * _e628)) {
                                let _e631 = hi_1;
                                let _e633 = side_2;
                                let _e635 = hi_1;
                                let _e637 = across_1;
                                at_4 = ((_e633 * cos(_e631)) + (_e637 * sin(_e635)));
                                let _e640 = run;
                                hit_1 = _e640;
                                break;
                            }
                            open_1 = false;
                            let _e641 = hi_1;
                            edge_1 = _e641;
                            let _e642 = beyond_1;
                            there = (1f / max(_e642, 0.0001f));
                            let _e645 = away_1;
                            let _e646 = bend;
                            let _e648 = arc;
                            let _e649 = hi_1;
                            let _e654 = there;
                            gap_1 = (((_e645 * _e646) / max(sin((_e648 - _e649)), 0.00001f)) - _e654);
                        }
                    }
                    let _e656 = open_1;
                    let _e657 = !(_e656);
                    phi_7699_ = _e657;
                    if _e657 {
                        let _e658 = gap_1;
                        let _e659 = angle;
                        let _e660 = edge_1;
                        let _e663 = there;
                        phi_7699_ = (_e658 < min(((0.7f * (_e659 - _e660)) * _e663), 1f));
                    }
                    let _e668 = phi_7699_;
                    if _e668 {
                        let _e669 = edge_1;
                        let _e670 = texel_1;
                        let _e673 = side_2;
                        let _e675 = edge_1;
                        let _e676 = texel_1;
                        let _e679 = across_1;
                        at_4 = ((_e673 * cos((_e669 + _e670))) + (_e679 * sin((_e675 + _e676))));
                        let _e682 = run;
                        hit_1 = _e682;
                        break;
                    }
                    let _e683 = angle;
                    last_1 = _e683;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e684 = k;
                    k = (_e684 + 1i);
                }
            }
            let _e686 = hidden;
            if _e686 {
                let _e687 = (*roughness_2);
                local_9 = max(_e687, 0.5f);
            } else {
                let _e689 = (*roughness_2);
                local_9 = _e689;
            }
            let _e690 = local_9;
            blur = _e690;
            let _e691 = hit_1;
            if (_e691 >= 0f) {
                let _e693 = (*roughness_2);
                let _e694 = hit_1;
                let _e695 = area_1;
                param_52 = _e695;
                let _e696 = at_4;
                param_53 = _e696;
                param_54 = 0i;
                let _e697 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_52), (&param_53), (&param_54));
                blur = min((_e693 * sqrt(min((_e694 * _e697.w), 4f))), 1f);
            }
            let _e704 = blur;
            level_1 = (5f * _e704);
            let _e706 = level_1;
            let _e709 = area_1;
            param_55 = _e709;
            let _e710 = at_4;
            param_56 = _e710;
            param_57 = i32(floor(_e706));
            let _e711 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
            let _e713 = level_1;
            let _e716 = area_1;
            param_58 = _e716;
            let _e717 = at_4;
            param_59 = _e717;
            param_60 = i32(ceil(_e713));
            let _e718 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_58), (&param_59), (&param_60));
            let _e720 = level_1;
            light_4 = mix(_e711.xyz, _e718.xyz, vec3(fract(_e720)));
            let _e724 = light_4;
            let _e726 = size_1[3u];
            let _e727 = (_e724 * _e726);
            let _e732 = w;
            let _e734 = sum;
            sum = (_e734 + (vec4<f32>(_e727.x, _e727.y, _e727.z, 1f) * _e732));
            continue;
        } else {
            break;
        }
        continuing {
            let _e736 = i_2;
            i_2 = (_e736 + 1i);
        }
    }
    let _e738 = sum;
    return _e738;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_61: vec3<f32>;
    var param_62: f32;

    let _e332 = unnamed_1.localLights[0i][2u];
    c_5 = _e332;
    let _e336 = unnamed_1.localLights[0i][3u];
    s = _e336;
    let _e337 = c_5;
    let _e339 = (*direction)[0u];
    let _e341 = s;
    let _e343 = (*direction)[2u];
    let _e347 = (*direction)[1u];
    let _e348 = s;
    let _e350 = (*direction)[0u];
    let _e352 = c_5;
    let _e354 = (*direction)[2u];
    param_61 = vec3<f32>(((_e337 * _e339) - (_e341 * _e343)), _e347, ((_e348 * _e350) + (_e352 * _e354)));
    let _e358 = (*pitch_2);
    param_62 = _e358;
    let _e359 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_61), (&param_62));
    return _e359;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e326 = (*face_1);
    let _e327 = (*layer_2);
    let _e332 = (*grid);
    let _e334 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e326 + vec2<f32>(0f, (6f + (8f * _e327)))) / _e332), 0f);
    return _e334.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_3: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e330 = (*roughness_3);
    row = (_e330 * 5f);
    let _e332 = (*face_2);
    let _e333 = row;
    let _e335 = (*layer_3);
    lo_2 = (_e332 + vec2<f32>(0f, (floor(_e333) + (8f * _e335))));
    let _e340 = (*face_2);
    let _e341 = row;
    let _e343 = (*layer_3);
    hi_2 = (_e340 + vec2<f32>(0f, (ceil(_e341) + (8f * _e343))));
    let _e348 = lo_2;
    let _e349 = (*grid_1);
    let _e351 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e348 / _e349), 0f);
    let _e353 = hi_2;
    let _e354 = (*grid_1);
    let _e356 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e353 / _e354), 0f);
    let _e358 = row;
    return mix(_e351.xyz, _e356.xyz, vec3(fract(_e358)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_10: vec3<f32>;

    let _e333 = (*i_3);
    let _e338 = unnamed_1.reflectionData[(4i + (2i * _e333))];
    center = _e338.xyz;
    let _e340 = (*i_3);
    let _e345 = unnamed_1.reflectionData[(5i + (2i * _e340))];
    extents = _e345.xyz;
    let _e347 = center;
    let _e348 = extents;
    let _e350 = (*p_2);
    low = ((_e347 - _e348) - _e350);
    let _e352 = center;
    let _e353 = extents;
    let _e355 = (*p_2);
    high = ((_e352 + _e353) - _e355);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e357 = axis;
        if (_e357 < 3i) {
            let _e359 = axis;
            let _e361 = (*r_1)[_e359];
            if (abs(_e361) >= 0.000001f) {
                let _e364 = t;
                let _e365 = axis;
                let _e367 = low[_e365];
                let _e368 = axis;
                let _e370 = (*r_1)[_e368];
                let _e372 = axis;
                let _e374 = high[_e372];
                let _e375 = axis;
                let _e377 = (*r_1)[_e375];
                t = min(_e364, max((_e367 / _e370), (_e374 / _e377)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e381 = axis;
            axis = (_e381 + 1i);
        }
    }
    let _e383 = t;
    if (_e383 < 100000000000000000000000000000f) {
        let _e385 = (*p_2);
        let _e386 = (*r_1);
        let _e387 = t;
        let _e391 = center;
        local_10 = ((_e385 + (_e386 * max(_e387, 0f))) - _e391);
    } else {
        let _e393 = (*r_1);
        local_10 = _e393;
    }
    let _e394 = local_10;
    return _e394;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_11: f32;

    let _e330 = (*i_4);
    let _e335 = unnamed_1.reflectionData[(4i + (2i * _e330))];
    shape_1 = _e335;
    let _e336 = (*i_4);
    let _e341 = unnamed_1.reflectionData[(5i + (2i * _e336))];
    size_2 = _e341;
    let _e342 = size_2;
    let _e344 = (*p_3);
    let _e345 = shape_1;
    inside_3 = (_e342.xyz - abs((_e344 - _e345.xyz)));
    let _e351 = inside_3[0u];
    let _e353 = inside_3[1u];
    let _e355 = inside_3[2u];
    margin_1 = min(_e351, min(_e353, _e355));
    let _e358 = margin_1;
    if (_e358 <= 0f) {
        return 0f;
    }
    let _e361 = shape_1[3u];
    if (_e361 > 0f) {
        let _e363 = margin_1;
        let _e365 = shape_1[3u];
        local_11 = min((_e363 / _e365), 1f);
    } else {
        local_11 = 1f;
    }
    let _e368 = local_11;
    return _e368;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e326 = (*d_4);
    a_1 = abs(_e326);
    let _e328 = (*d_4);
    let _e331 = a_1[0u];
    let _e333 = a_1[1u];
    let _e336 = a_1[2u];
    p_4 = (_e328.xy / vec2(((_e331 + _e333) + _e336)));
    let _e341 = (*d_4)[2u];
    if (_e341 < 0f) {
        let _e343 = p_4;
        let _e349 = p_4[0u];
        let _e353 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e343.yx)) * vec2<f32>(select(-1f, 1f, (_e349 >= 0f)), select(-1f, 1f, (_e353 >= 0f))));
    }
    let _e358 = p_4;
    return ((_e358 * 0.5f) + vec2(0.5f));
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

    let _e371 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e371.xyz);
    let _e375 = count_3[0u];
    if (_e375 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e379 = unnamed_1.bakedLight[2i];
    spacing = _e379.xyz;
    let _e381 = count_3;
    last_2 = vec3<f32>((_e381 - vec3(1i)));
    let _e385 = world_1;
    let _e388 = unnamed_1.bakedLight[1i];
    let _e391 = spacing;
    cell_1 = ((_e385 - _e388.xyz) / _e391);
    let _e393 = cell_1;
    let _e395 = cell_1;
    let _e396 = last_2;
    beyond_2 = max(max(-(_e393), (_e395 - _e396)), vec3<f32>(0f, 0f, 0f));
    let _e401 = beyond_2[0u];
    let _e403 = beyond_2[1u];
    let _e405 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e401, max(_e403, _e405)))), 1f);
    let _e411 = inside_4;
    if (_e411 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e414 = spacing[0u];
    let _e416 = spacing[1u];
    let _e418 = spacing[2u];
    nearest = min(_e414, min(_e416, _e418));
    let _e421 = world_1;
    let _e422 = (*n_6);
    let _e424 = (*v_2);
    let _e428 = nearest;
    from_1 = (_e421 + ((((_e422 * 0.6f) + (_e424 * 0.4f)) * 0.25f) * _e428));
    let _e431 = cell_1;
    let _e433 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e431), vec3<f32>(0f, 0f, 0f), _e433));
    let _e436 = cell_1;
    let _e437 = low_1;
    part = clamp((_e436 - vec3<f32>(_e437)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e444 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e444) / 8i);
    let _e447 = (*n_6);
    across_2 = vec4<f32>(1f, _e447.x, _e447.y, _e447.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e452 = i_5;
        if (_e452 < 8i) {
            let _e454 = i_5;
            let _e456 = i_5;
            let _e460 = i_5;
            corner = vec3<i32>((_e454 & 1i), ((_e456 >> u32(1i)) & 1i), (_e460 >> u32(2i)));
            let _e464 = part;
            let _e467 = part;
            let _e468 = corner;
            share = mix((vec3(1f) - _e464), _e467, vec3<f32>(_e468));
            let _e472 = share[0u];
            let _e474 = share[1u];
            let _e477 = share[2u];
            weight = ((_e472 * _e474) * _e477);
            let _e479 = weight;
            if (_e479 < 0.0001f) {
                continue;
            }
            let _e481 = low_1;
            let _e482 = corner;
            let _e484 = count_3;
            at_5 = min((_e481 + _e482), (_e484 - vec3(1i)));
            let _e489 = at_5[2u];
            let _e491 = count_3[1u];
            let _e494 = at_5[1u];
            let _e497 = count_3[0u];
            let _e500 = at_5[0u];
            index_1 = ((((_e489 * _e491) + _e494) * _e497) + _e500);
            let _e502 = index_1;
            let _e503 = columns_1;
            x_2 = ((_e502 - (i32(floor((f32(_e502) / f32(_e503)))) * _e503)) * 8i);
            let _e515 = unnamed_1.bakedLight[1i][3u];
            let _e517 = index_1;
            let _e518 = columns_1;
            y_2 = (i32(_e515) + ((_e517 / _e518) * 9i));
            let _e524 = unnamed_1.bakedLight[1i];
            let _e526 = at_5;
            let _e528 = spacing;
            probe = (_e524.xyz + (vec3<f32>(_e526) * _e528));
            let _e531 = probe;
            let _e532 = world_1;
            param_63 = (_e531 - _e532);
            let _e534 = (*n_6);
            param_64 = _e534;
            let _e535 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_63), (&param_64));
            let _e536 = (*n_6);
            facing = ((0.5f * dot(_e535, _e536)) + 0.5f);
            let _e540 = facing;
            let _e541 = facing;
            let _e544 = weight;
            weight = (_e544 * ((_e540 * _e541) + 0.05f));
            let _e546 = from_1;
            let _e547 = probe;
            away_2 = (_e546 - _e547);
            let _e549 = away_2;
            range = length(_e549);
            let _e551 = x_2;
            let _e553 = y_2;
            let _e559 = away_2;
            param_65 = _e559;
            let _e560 = (*n_6);
            param_66 = _e560;
            let _e561 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
            param_67 = _e561;
            let _e562 = octahedral_u0028_vf3_u003b((&param_67));
            tile = ((vec2<f32>(f32(_e551), f32((_e553 + 1i))) + vec2(1f)) + (_e562 * 6f));
            let _e567 = unnamed_1.bakedLight[0i];
            let _e569 = tile;
            let _e571 = textureDimensions(environmentMapTexture, 0i);
            let _e575 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e567.xy + _e569) / vec2<f32>(vec2<i32>(_e571))), 0f);
            moments = _e575.xy;
            let _e577 = range;
            let _e579 = moments[0u];
            if (_e577 > _e579) {
                let _e582 = moments[1u];
                let _e584 = moments[0u];
                let _e586 = moments[0u];
                variance = abs((_e582 - (_e584 * _e586)));
                let _e590 = range;
                let _e592 = moments[0u];
                past = (_e590 - _e592);
                let _e594 = variance;
                let _e595 = variance;
                let _e596 = past;
                let _e597 = past;
                seen = (_e594 / max((_e595 + (_e596 * _e597)), 0.00000001f));
                let _e602 = seen;
                let _e603 = seen;
                let _e605 = seen;
                let _e608 = weight;
                weight = (_e608 * max(((_e602 * _e603) * _e605), 0.0001f));
            }
            let _e610 = x_2;
            param_68 = (_e610 + 3i);
            let _e612 = y_2;
            param_69 = _e612;
            let _e613 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_68), (&param_69));
            if (_e613.x < 0.5f) {
                let _e616 = weight;
                weight = (_e616 * 0.001f);
            }
            let _e618 = weight;
            let _e619 = x_2;
            param_70 = _e619;
            let _e620 = y_2;
            param_71 = _e620;
            let _e621 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_70), (&param_71));
            let _e622 = across_2;
            let _e624 = x_2;
            param_72 = (_e624 + 1i);
            let _e626 = y_2;
            param_73 = _e626;
            let _e627 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_72), (&param_73));
            let _e628 = across_2;
            let _e630 = x_2;
            param_74 = (_e630 + 2i);
            let _e632 = y_2;
            param_75 = _e632;
            let _e633 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_74), (&param_75));
            let _e634 = across_2;
            let _e639 = light_5;
            light_5 = (_e639 + (max(vec3<f32>(dot(_e621, _e622), dot(_e627, _e628), dot(_e633, _e634)), vec3<f32>(0f, 0f, 0f)) * _e618));
            let _e641 = weight;
            let _e642 = total;
            total = (_e642 + _e641);
            continue;
        } else {
            break;
        }
        continuing {
            let _e644 = i_5;
            i_5 = (_e644 + 1i);
        }
    }
    let _e646 = light_5;
    let _e647 = total;
    let _e650 = (_e646 / vec3(max(_e647, 0.000000000001f)));
    let _e651 = inside_4;
    return vec4<f32>(_e650.x, _e650.y, _e650.z, _e651);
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

    let _e337 = lightmapCoord_1[2u];
    chart = i32((_e337 + 0.5f));
    let _e343 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e343);
    let _e345 = chart;
    let _e346 = width;
    let _e357 = unnamed_1.bakedLight[2i][3u];
    let _e359 = chart;
    let _e360 = width;
    param_76 = (_e345 - (i32(floor((f32(_e345) / f32(_e346)))) * _e346));
    param_77 = (i32(_e357) + (_e359 / _e360));
    let _e363 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_76), (&param_77));
    place = _e363;
    let _e366 = unnamed_1.bakedLight[0i];
    let _e368 = place;
    let _e373 = lightmapCoord_1;
    let _e376 = place;
    at_6 = (((_e366.xy + _e368.xy) + vec2(0.5f)) + (clamp(_e373.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e376.zw - vec2(1f))));
    let _e382 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e382));
    let _e385 = at_6;
    let _e386 = size_3;
    let _e388 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e385 / _e386), 0f);
    light_6 = _e388.xyz;
    let _e390 = at_6;
    let _e394 = unnamed_1.bakedLight[0i][3u];
    let _e397 = size_3;
    let _e399 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e390 + vec2<f32>(0f, _e394)) / _e397), 0f);
    from_2 = _e399.xyz;
    let _e401 = from_2;
    let _e402 = surfaceNormal_1;
    param_78 = _e402;
    let _e403 = (*n_7);
    param_79 = _e403;
    let _e404 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_78), (&param_79));
    flatLight = (1f + max(dot(_e401, _e404), 0f));
    let _e408 = light_6;
    let _e409 = from_2;
    let _e410 = (*n_7);
    let _e413 = flatLight;
    return (_e408 * clamp(((1f + dot(_e409, _e410)) / _e413), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_12: vec4<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var phi_7236_: bool;

    phi_7236_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e333 = unnamed_1.bakedLight[0i][2u];
        phi_7236_ = (_e333 < 0.5f);
    }
    let _e336 = phi_7236_;
    if _e336 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e339 = unnamed_1.skyLight[1i];
    let _e340 = _e339.xyz;
    let _e346 = lightmapCoord_1[2u];
    if (_e346 > -0.5f) {
        let _e348 = (*n_8);
        param_80 = _e348;
        let _e349 = lightmapLight_u0028_vf3_u003b((&param_80));
        local_12 = vec4<f32>(_e349.x, _e349.y, _e349.z, 1f);
    } else {
        let _e354 = (*n_8);
        param_81 = _e354;
        let _e355 = (*v_3);
        param_82 = _e355;
        let _e356 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_81), (&param_82));
        local_12 = _e356;
    }
    let _e357 = local_12;
    return (vec4<f32>(_e340.x, _e340.y, _e340.z, 1f) * _e357);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6721_: bool;

    phi_6721_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e327 = unnamed_1.reflectionData[3i][0u];
        phi_6721_ = (_e327 < 0.5f);
    }
    let _e330 = phi_6721_;
    if _e330 {
        return 1f;
    }
    let _e331 = gl_FragCoord_1;
    let _e334 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e331.xy), 0i);
    return _e334.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e325 = (*ndc_1);
    uv_3 = ((_e325.xy * 0.5f) + vec2(0.5f));
    let _e331 = uv_3[1u];
    uv_3[1u] = (1f - _e331);
    let _e334 = uv_3;
    return _e334;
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
    var phi_6097_: bool;
    var phi_6104_: bool;
    var phi_6112_: bool;
    var phi_6119_: bool;
    var phi_6277_: bool;
    var phi_6298_: bool;

    let _e382 = unnamed_1.reflectionData[0i];
    settings = _e382;
    let _e385 = unnamed_1.reflectionData[1i];
    history = _e385;
    phi_6097_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e390 = unnamed_1.reflectionData[3i][1u];
        phi_6097_ = (_e390 < 0.5f);
    }
    let _e393 = phi_6097_;
    phi_6104_ = _e393;
    if !(_e393) {
        let _e396 = history[2u];
        phi_6104_ = (_e396 < 0.5f);
    }
    let _e399 = phi_6104_;
    phi_6112_ = _e399;
    if !(_e399) {
        let _e401 = (*roughness_4);
        let _e403 = history[0u];
        phi_6112_ = (_e401 >= _e403);
    }
    let _e406 = phi_6112_;
    phi_6119_ = _e406;
    if !(_e406) {
        let _e409 = settings[0u];
        phi_6119_ = (_e409 <= 0f);
    }
    let _e412 = phi_6119_;
    if _e412 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e413 = (*v_4);
    let _e415 = (*n_9);
    r_2 = reflect(-(_e413), _e415);
    let _e418 = history[0u];
    let _e421 = history[0u];
    let _e422 = (*roughness_4);
    let _e425 = r_2;
    let _e426 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e418), _e421, _e422)) * (1f - smoothstep(0.55f, 0.9f, dot(_e425, _e426))));
    let _e431 = fade;
    if (_e431 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e434 = settings[1u];
    reach_1 = _e434;
    let _e436 = settings[3u];
    thickness = _e436;
    let _e438 = settings[2u];
    steps_1 = i32(_e438);
    let _e441 = unnamed.camera;
    let _e443 = world_1;
    eyeDistance = distance(_e441.xyz, _e443);
    let _e445 = world_1;
    let _e446 = (*n_9);
    let _e447 = eyeDistance;
    start_1 = (_e445 + (_e446 * max(0.01f, (0.002f * _e447))));
    let _e454 = unnamed_1.reflectionMatrices[0i];
    let _e455 = start_1;
    origin = (_e454 * vec4<f32>(_e455.x, _e455.y, _e455.z, 1f));
    let _e463 = unnamed_1.reflectionMatrices[0i];
    let _e464 = r_2;
    along = (_e463 * vec4<f32>(_e464.x, _e464.y, _e464.z, 0f));
    let _e471 = history[1u];
    if (_e471 < 0f) {
        local_13 = 0f;
    } else {
        let _e473 = gl_FragCoord_1;
        let _e476 = history[1u];
        local_13 = fract((52.982918f * fract(dot((_e473.xy + vec2((5.588238f * _e476))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e484 = local_13;
    early = _e484;
    last_3 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e485 = k_1;
        if (_e485 <= 64i) {
            let _e487 = k_1;
            let _e488 = steps_1;
            if (_e487 > _e488) {
                break;
            }
            let _e490 = k_1;
            let _e492 = early;
            let _e494 = steps_1;
            f_1 = ((f32(_e490) - _e492) / f32(_e494));
            let _e497 = reach_1;
            let _e498 = f_1;
            let _e500 = f_1;
            t_1 = ((_e497 * _e498) * _e500);
            let _e502 = origin;
            let _e503 = along;
            let _e504 = t_1;
            clip = (_e502 + (_e503 * _e504));
            let _e508 = clip[3u];
            if (_e508 <= 0f) {
                break;
            }
            let _e510 = clip;
            let _e513 = clip[3u];
            ndc_2 = (_e510.xyz / vec3(_e513));
            let _e516 = ndc_2;
            let _e520 = any((abs(_e516.xy) > vec2<f32>(1f, 1f)));
            phi_6277_ = _e520;
            if !(_e520) {
                let _e523 = ndc_2[2u];
                phi_6277_ = (_e523 < 0f);
            }
            let _e526 = phi_6277_;
            if _e526 {
                break;
            }
            let _e527 = ndc_2;
            param_83 = _e527;
            let _e528 = historyUV_u0028_vf3_u003b((&param_83));
            let _e529 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e528, 0f);
            d_5 = _e529.x;
            let _e531 = d_5;
            let _e532 = (_e531 > 0f);
            phi_6298_ = _e532;
            if _e532 {
                let _e533 = d_5;
                let _e535 = ndc_2[2u];
                phi_6298_ = (_e533 > _e535);
            }
            let _e538 = phi_6298_;
            if _e538 {
                let _e541 = unnamed_1.reflectionMatrices[1i];
                let _e542 = ndc_2;
                let _e543 = _e542.xy;
                let _e544 = d_5;
                h_1 = (_e541 * vec4<f32>(_e543.x, _e543.y, _e544, 1f));
                let _e550 = unnamed.camera;
                let _e552 = start_1;
                let _e553 = r_2;
                let _e554 = t_1;
                let _e559 = unnamed.camera;
                let _e561 = h_1;
                let _e564 = h_1[3u];
                gap_2 = (distance(_e550.xyz, (_e552 + (_e553 * _e554))) - distance(_e559.xyz, (_e561.xyz / vec3(_e564))));
                let _e569 = gap_2;
                let _e570 = thickness;
                let _e571 = t_1;
                let _e572 = last_3;
                if (_e569 < (_e570 + (_e571 - _e572))) {
                    let _e576 = t_1;
                    found = _e576;
                    break;
                }
            }
            let _e577 = t_1;
            last_3 = _e577;
            continue;
        } else {
            break;
        }
        continuing {
            let _e578 = k_1;
            k_1 = (_e578 + 1i);
        }
    }
    let _e580 = found;
    if (_e580 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e582 = last_3;
    lo_3 = _e582;
    let _e583 = found;
    hi_3 = _e583;
    k_2 = 0i;
    loop {
        let _e584 = k_2;
        if (_e584 < 6i) {
            let _e586 = lo_3;
            let _e587 = hi_3;
            mid_1 = (0.5f * (_e586 + _e587));
            let _e590 = origin;
            let _e591 = along;
            let _e592 = mid_1;
            clip_1 = (_e590 + (_e591 * _e592));
            let _e595 = clip_1;
            let _e598 = clip_1[3u];
            ndc_3 = (_e595.xyz / vec3(_e598));
            let _e601 = ndc_3;
            param_84 = _e601;
            let _e602 = historyUV_u0028_vf3_u003b((&param_84));
            let _e603 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e602, 0f);
            d_6 = _e603.x;
            let _e605 = d_6;
            let _e607 = ndc_3[2u];
            if (_e605 > _e607) {
                let _e609 = mid_1;
                hi_3 = _e609;
            } else {
                let _e610 = mid_1;
                lo_3 = _e610;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e611 = k_2;
            k_2 = (_e611 + 1i);
        }
    }
    let _e613 = origin;
    let _e614 = along;
    let _e615 = hi_3;
    clip_2 = (_e613 + (_e614 * _e615));
    let _e618 = clip_2;
    let _e621 = clip_2[3u];
    ndc_4 = (_e618.xyz / vec3(_e621));
    let _e624 = ndc_4;
    param_85 = _e624;
    let _e625 = historyUV_u0028_vf3_u003b((&param_85));
    uv_4 = _e625;
    let _e626 = uv_4;
    let _e627 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e626, 0f);
    d_7 = _e627.x;
    let _e629 = d_7;
    if (_e629 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e633 = unnamed_1.reflectionMatrices[1i];
    let _e634 = ndc_4;
    let _e635 = _e634.xy;
    let _e636 = d_7;
    h_2 = (_e633 * vec4<f32>(_e635.x, _e635.y, _e636, 1f));
    let _e641 = h_2;
    let _e644 = h_2[3u];
    hit_2 = (_e641.xyz / vec3(_e644));
    let _e649 = unnamed_1.reflectionMatrices[2i];
    let _e650 = hit_2;
    before = (_e649 * vec4<f32>(_e650.x, _e650.y, _e650.z, 1f));
    let _e657 = before[3u];
    if (_e657 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e659 = before;
    let _e662 = before[3u];
    previous = (_e659.xyz / vec3(_e662));
    let _e665 = previous;
    if any((abs(_e665.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e670 = previous;
    param_86 = _e670;
    let _e671 = historyUV_u0028_vf3_u003b((&param_86));
    back = _e671;
    let _e672 = back;
    let _e673 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e672, 0f);
    pd = _e673.x;
    let _e675 = pd;
    if (_e675 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e679 = unnamed_1.reflectionMatrices[3i];
    let _e680 = previous;
    let _e681 = _e680.xy;
    let _e682 = pd;
    ph = (_e679 * vec4<f32>(_e681.x, _e681.y, _e682, 1f));
    let _e687 = thickness;
    let _e690 = unnamed.camera;
    let _e692 = hit_2;
    tolerance = max((0.5f * _e687), (0.02f * distance(_e690.xyz, _e692)));
    let _e696 = ph;
    let _e699 = ph[3u];
    let _e702 = hit_2;
    let _e704 = tolerance;
    if (distance((_e696.xyz / vec3(_e699)), _e702) > _e704) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e706 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e706));
    let _e709 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e709));
    let _e714 = back;
    let _e715 = size_4;
    let _e718 = limit_1;
    let _e720 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e714, (vec2(0.5f) / _e715), _e718), 0f);
    c_6 = _e720.xyz;
    let _e722 = (*roughness_4);
    let _e723 = (*roughness_4);
    let _e725 = hi_3;
    let _e728 = unnamed.camera;
    let _e730 = hit_2;
    spread = min((((_e722 * _e723) * _e725) / max(distance(_e728.xyz, _e730), 0.1f)), 0.05f);
    let _e735 = spread;
    let _e737 = size_4[1u];
    if ((_e735 * _e737) >= 1f) {
        let _e740 = spread;
        let _e742 = size_4[1u];
        let _e745 = size_4[0u];
        let _e747 = spread;
        o = vec2<f32>(((_e740 * _e742) / _e745), _e747);
        let _e749 = back;
        let _e750 = o;
        let _e752 = size_4;
        let _e755 = limit_1;
        let _e757 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e749 + _e750), (vec2(0.5f) / _e752), _e755), 0f);
        let _e759 = c_6;
        c_6 = (_e759 + _e757.xyz);
        let _e761 = back;
        let _e762 = o;
        let _e764 = size_4;
        let _e767 = limit_1;
        let _e769 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e761 - _e762), (vec2(0.5f) / _e764), _e767), 0f);
        let _e771 = c_6;
        c_6 = (_e771 + _e769.xyz);
        let _e773 = back;
        let _e775 = o[0u];
        let _e777 = o[1u];
        let _e781 = size_4;
        let _e784 = limit_1;
        let _e786 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e773 + vec2<f32>(_e775, -(_e777))), (vec2(0.5f) / _e781), _e784), 0f);
        let _e788 = c_6;
        c_6 = (_e788 + _e786.xyz);
        let _e790 = back;
        let _e792 = o[0u];
        let _e795 = o[1u];
        let _e798 = size_4;
        let _e801 = limit_1;
        let _e803 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e790 + vec2<f32>(-(_e792), _e795)), (vec2(0.5f) / _e798), _e801), 0f);
        let _e805 = c_6;
        c_6 = (_e805 + _e803.xyz);
        let _e807 = c_6;
        c_6 = (_e807 * 0.2f);
    }
    let _e810 = surfaceMode[1u];
    if (_e810 < 0.5f) {
        let _e812 = c_6;
        param_87 = _e812;
        let _e813 = srgbToLinear_u0028_vf3_u003b((&param_87));
        c_6 = _e813;
    }
    let _e816 = unnamed.sun[3u];
    let _e818 = c_6;
    c_6 = (_e818 / vec3(max(_e816, 0.000001f)));
    let _e821 = uv_4;
    let _e822 = uv_4;
    let _e826 = back;
    let _e827 = back;
    edge_2 = min(min(_e821, (vec2(1f) - _e822)), min(_e826, (vec2(1f) - _e827)));
    let _e832 = fade;
    let _e834 = edge_2[0u];
    let _e836 = edge_2[1u];
    confidence = (_e832 * smoothstep(0f, 0.06f, min(_e834, _e836)));
    let _e840 = hi_3;
    let _e841 = reach_1;
    let _e845 = confidence;
    confidence = (_e845 * (1f - smoothstep(0.75f, 1f, (_e840 / _e841))));
    let _e847 = c_6;
    let _e848 = max(_e847, vec3<f32>(0f, 0f, 0f));
    let _e849 = confidence;
    let _e851 = settings[0u];
    return vec4<f32>(_e848.x, _e848.y, _e848.z, (_e849 * _e851));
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
    var live: vec4<f32>;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: f32;
    var lut: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e397 = unnamed_1.localLights[0i][1u];
    intensity = _e397;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e398 = (*n_10);
    param_88 = _e398;
    let _e399 = (*v_5);
    param_89 = _e399;
    let _e400 = (*roughness_5);
    param_90 = _e400;
    let _e401 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_88), (&param_89), (&param_90));
    traced = _e401;
    let _e402 = screenOcclusion_u0028_();
    let _e403 = (*ao_1);
    (*ao_1) = (_e403 * _e402);
    let _e405 = (*n_10);
    param_91 = _e405;
    let _e406 = (*v_5);
    param_92 = _e406;
    let _e407 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_91), (&param_92));
    baked = _e407;
    let _e408 = intensity;
    if (_e408 < 0f) {
        let _e410 = baked;
        let _e413 = baked[3u];
        let _e416 = (*base_2);
        let _e418 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e410.xyz, vec3(_e413)) * _e416) * (1f - _e418));
        let _e422 = traced[3u];
        if (_e422 > 0f) {
            let _e424 = (*n_10);
            let _e425 = (*v_5);
            nv = clamp(dot(_e424, _e425), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e428 = (*roughness_5);
            let _e429 = c0_;
            let _e431 = c1_;
            q_1 = ((_e429 * _e428) + _e431);
            let _e434 = q_1[0u];
            let _e436 = q_1[0u];
            let _e438 = nv;
            let _e443 = q_1[0u];
            let _e446 = q_1[1u];
            a004_ = ((min((_e434 * _e436), exp2((-9.28f * _e438))) * _e443) + _e446);
            let _e448 = a004_;
            let _e450 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e448) + _e450.zw);
            let _e453 = traced;
            let _e456 = traced[3u];
            let _e458 = (*base_2);
            let _e459 = (*metallic_1);
            let _e463 = ab[0u];
            let _e466 = ab[1u];
            let _e467 = (*metallic_1);
            let _e473 = (*ao_1);
            (*reflection_1) = (((_e453.xyz * _e456) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e458, vec3(_e459)) * _e463) + vec3((_e466 * mix(1f, 1f, _e467))))) * _e473);
        }
        let _e475 = ambient;
        let _e476 = (*ao_1);
        let _e478 = (*reflection_1);
        return ((_e475 * _e476) + _e478);
    }
    let _e483 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e483, 1f);
    let _e485 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e485));
    let _e488 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e488).x) / 6f);
    let _e496 = unnamed_1.bakedLight[3i][3u];
    if (_e496 > 0f) {
        let _e501 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e501;
        let _e502 = textureDimensions(environmentMapTexture, 0i);
        let _e505 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e502)) / vec2(_e505));
    }
    let _e508 = (*v_5);
    let _e510 = (*n_10);
    r_3 = reflect(-(_e508), _e510);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e515 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e515);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e517 = i_6;
        if (_e517 < 4i) {
            let _e519 = i_6;
            let _e520 = probes;
            let _e522 = rest;
            if ((_e519 >= _e520) || (_e522 <= 0f)) {
                break;
            }
            let _e525 = i_6;
            param_93 = _e525;
            let _e526 = world_1;
            param_94 = _e526;
            let _e527 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_93), (&param_94));
            let _e528 = rest;
            w_1 = min(_e527, _e528);
            let _e530 = w_1;
            if (_e530 <= 0f) {
                continue;
            }
            let _e532 = w_1;
            let _e533 = i_6;
            let _e539 = unnamed_1.reflectionData[(5i + (2i * _e533))][3u];
            scale = (_e532 * _e539);
            let _e541 = scale;
            let _e542 = i_6;
            param_95 = _e542;
            let _e543 = world_1;
            param_96 = _e543;
            let _e544 = r_3;
            param_97 = _e544;
            let _e545 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_95), (&param_96), (&param_97));
            param_98 = _e545;
            let _e546 = pitch_3;
            param_99 = _e546;
            let _e547 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_98), (&param_99));
            let _e548 = i_6;
            param_100 = _e547;
            param_101 = f32((_e548 + 1i));
            let _e551 = (*roughness_5);
            param_102 = _e551;
            let _e552 = grid_2;
            param_103 = _e552;
            let _e553 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_100), (&param_101), (&param_102), (&param_103));
            let _e555 = prefiltered;
            prefiltered = (_e555 + (_e553 * _e541));
            let _e557 = scale;
            let _e558 = (*n_10);
            param_104 = _e558;
            let _e559 = pitch_3;
            param_105 = _e559;
            let _e560 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_104), (&param_105));
            let _e561 = i_6;
            param_106 = _e560;
            param_107 = f32((_e561 + 1i));
            let _e564 = grid_2;
            param_108 = _e564;
            let _e565 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_106), (&param_107), (&param_108));
            let _e567 = irradianceOverPi;
            irradianceOverPi = (_e567 + (_e565 * _e557));
            let _e569 = w_1;
            let _e570 = rest;
            rest = (_e570 - _e569);
            continue;
        } else {
            break;
        }
        continuing {
            let _e572 = i_6;
            i_6 = (_e572 + 1i);
        }
    }
    let _e574 = rest;
    if (_e574 > 0f) {
        let _e576 = rest;
        let _e577 = intensity;
        let _e579 = r_3;
        param_109 = _e579;
        let _e580 = pitch_3;
        param_110 = _e580;
        let _e581 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_109), (&param_110));
        param_111 = _e581;
        param_112 = 0f;
        let _e582 = (*roughness_5);
        param_113 = _e582;
        let _e583 = grid_2;
        param_114 = _e583;
        let _e584 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_111), (&param_112), (&param_113), (&param_114));
        let _e586 = prefiltered;
        prefiltered = (_e586 + (_e584 * (_e576 * _e577)));
        let _e588 = rest;
        let _e589 = intensity;
        let _e591 = (*n_10);
        param_115 = _e591;
        let _e592 = pitch_3;
        param_116 = _e592;
        let _e593 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_115), (&param_116));
        param_117 = _e593;
        param_118 = 0f;
        let _e594 = grid_2;
        param_119 = _e594;
        let _e595 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_117), (&param_118), (&param_119));
        let _e597 = irradianceOverPi;
        irradianceOverPi = (_e597 + (_e595 * (_e588 * _e589)));
    }
    let _e600 = baked[3u];
    if (_e600 > 0f) {
        let _e602 = baked;
        let _e605 = irradianceOverPi;
        dark = min(1f, (dot(_e602.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e605, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e610 = dark;
        let _e612 = baked[3u];
        let _e614 = prefiltered;
        prefiltered = (_e614 * mix(1f, _e610, _e612));
        let _e616 = irradianceOverPi;
        let _e617 = baked;
        let _e620 = baked[3u];
        irradianceOverPi = mix(_e616, _e617.xyz, vec3(_e620));
    }
    let _e623 = (*n_10);
    param_120 = _e623;
    let _e624 = r_3;
    param_121 = _e624;
    let _e625 = (*roughness_5);
    param_122 = _e625;
    let _e626 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_120), (&param_121), (&param_122));
    live = _e626;
    let _e627 = prefiltered;
    let _e629 = live[3u];
    let _e632 = live;
    let _e635 = traced;
    let _e638 = traced[3u];
    prefiltered = mix(((_e627 * (1f - _e629)) + _e632.xyz), _e635.xyz, vec3(_e638));
    let _e641 = (*n_10);
    let _e642 = (*v_5);
    let _e645 = (*roughness_5);
    param_123 = vec2<f32>(clamp(dot(_e641, _e642), 0f, 1f), _e645);
    let _e647 = pitch_3;
    param_124 = _e647;
    let _e648 = innerTile_u0028_vf2_u003b_f1_u003b((&param_123), (&param_124));
    lut = _e648;
    let _e649 = lut;
    let _e651 = grid_2;
    let _e653 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e649 + vec2<f32>(0f, 7f)) / _e651), 0f);
    ab_1 = _e653.xy;
    let _e655 = (*base_2);
    let _e656 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e655, vec3(_e656));
    let _e659 = f0_;
    let _e661 = ab_1[0u];
    let _e664 = ab_1[1u];
    let _e665 = (*metallic_1);
    f_2 = ((_e659 * _e661) + vec3((_e664 * mix(1f, 1f, _e665))));
    let _e670 = (*ao_1);
    let _e671 = prefiltered;
    let _e673 = f_2;
    (*reflection_1) = ((_e671 * _e670) * _e673);
    let _e675 = (*reflection_1);
    let _e676 = (*ao_1);
    let _e677 = irradianceOverPi;
    let _e679 = (*base_2);
    let _e681 = (*metallic_1);
    let _e684 = f_2;
    return (_e675 + ((((_e677 * _e676) * _e679) * (1f - _e681)) * (vec3(1f) - _e684)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e330 = (*areaShare);
    (*areaShare) = clamp(_e330, 0.000001f, 0.9999f);
    let _e332 = (*upright);
    let _e333 = (*upright);
    let _e335 = (*areaShare);
    if ((_e332 * _e333) > _e335) {
        let _e337 = (*upright);
        return max(_e337, 0f);
    }
    let _e339 = (*upright);
    let _e340 = (*upright);
    areaSlope = sqrt(max((1f - (_e339 * _e340)), 0.000001f));
    let _e345 = (*areaShare);
    areaCot = sqrt(((1f / _e345) - 1f));
    let _e349 = areaCot;
    let _e351 = (*upright);
    let _e353 = areaSlope;
    areaCut = clamp(((-(_e349) * _e351) / _e353), -1f, 1f);
    let _e356 = areaSlope;
    let _e357 = areaCut;
    let _e358 = areaCut;
    areaChord = (_e356 * sqrt((1f - (_e357 * _e358))));
    let _e363 = (*upright);
    let _e364 = areaCut;
    let _e367 = areaCot;
    let _e368 = areaChord;
    let _e371 = (*areaShare);
    let _e373 = areaChord;
    let _e374 = areaCot;
    areaSum = ((((_e363 * acos(_e364)) - (_e367 * _e368)) * _e371) + atan2(_e373, _e374));
    let _e377 = areaSum;
    let _e378 = (*areaShare);
    return max(0f, (_e377 / (3.1415927f * _e378)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_14: f32;

    let _e328 = (*a_2);
    let _e329 = (*b_1);
    areaPerp = cross(_e328, _e329);
    let _e331 = areaPerp;
    areaSine = length(_e331);
    let _e333 = areaPerp;
    let _e334 = areaSine;
    if (_e334 > 0.0001f) {
        let _e336 = areaSine;
        let _e337 = (*a_2);
        let _e338 = (*b_1);
        let _e341 = areaSine;
        local_14 = (atan2(_e336, dot(_e337, _e338)) / _e341);
    } else {
        local_14 = 1f;
    }
    let _e343 = local_14;
    return (_e333 * _e343);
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

    let _e340 = (*areaCenter);
    let _e341 = (*areaSide);
    let _e343 = (*areaRise);
    a_3 = normalize(((_e340 - _e341) - _e343));
    let _e346 = (*areaCenter);
    let _e347 = (*areaSide);
    let _e349 = (*areaRise);
    b_2 = normalize(((_e346 + _e347) - _e349));
    let _e352 = (*areaCenter);
    let _e353 = (*areaSide);
    let _e355 = (*areaRise);
    c_7 = normalize(((_e352 + _e353) + _e355));
    let _e358 = (*areaCenter);
    let _e359 = (*areaSide);
    let _e361 = (*areaRise);
    d_8 = normalize(((_e358 - _e359) + _e361));
    let _e364 = a_3;
    param_125 = _e364;
    let _e365 = b_2;
    param_126 = _e365;
    let _e366 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    let _e367 = b_2;
    param_127 = _e367;
    let _e368 = c_7;
    param_128 = _e368;
    let _e369 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    let _e371 = c_7;
    param_129 = _e371;
    let _e372 = d_8;
    param_130 = _e372;
    let _e373 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_129), (&param_130));
    let _e375 = d_8;
    param_131 = _e375;
    let _e376 = a_3;
    param_132 = _e376;
    let _e377 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    total_1 = ((((_e366 + _e369) + _e373) + _e377) * 0.5f);
    let _e380 = total_1;
    let _e381 = (*areaCenter);
    if (dot(_e380, _e381) < 0f) {
        let _e384 = total_1;
        local_15 = -(_e384);
    } else {
        let _e386 = total_1;
        local_15 = _e386;
    }
    let _e387 = local_15;
    return _e387;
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

    let _e376 = (*v_6);
    let _e378 = (*n_11);
    areaMirror = reflect(-(_e376), _e378);
    let _e380 = areaMirror;
    let _e381 = (*areaFacing);
    slant_1 = dot(_e380, _e381);
    let _e383 = (*areaCenter_1);
    let _e384 = (*areaFacing);
    areaAhead = dot(_e383, _e384);
    let _e386 = slant_1;
    if (_e386 < -0.0001f) {
        let _e388 = areaAhead;
        let _e389 = slant_1;
        local_16 = (_e388 / _e389);
    } else {
        let _e391 = (*areaCenter_1);
        local_16 = (10000f * length(_e391));
    }
    let _e394 = local_16;
    reach_2 = _e394;
    let _e395 = areaMirror;
    let _e396 = reach_2;
    let _e398 = (*areaCenter_1);
    areaPoint = ((_e395 * _e396) - _e398);
    let _e400 = (*areaCenter_1);
    let _e401 = (*areaSide_1);
    let _e402 = areaPoint;
    let _e403 = (*areaSide_1);
    let _e405 = (*areaSide_1);
    let _e406 = (*areaSide_1);
    let _e412 = (*areaRise_1);
    let _e413 = areaPoint;
    let _e414 = (*areaRise_1);
    let _e416 = (*areaRise_1);
    let _e417 = (*areaRise_1);
    nearest_1 = ((_e400 + (_e401 * clamp((dot(_e402, _e403) / dot(_e405, _e406)), -1f, 1f))) + (_e412 * clamp((dot(_e413, _e414) / dot(_e416, _e417)), -1f, 1f)));
    let _e423 = nearest_1;
    l = normalize(_e423);
    let _e425 = (*v_6);
    let _e426 = l;
    param_133 = (_e425 + _e426);
    let _e428 = (*n_11);
    param_134 = _e428;
    let _e429 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    h_3 = _e429;
    let _e430 = (*n_11);
    let _e431 = l;
    nl = clamp(dot(_e430, _e431), 0f, 1f);
    let _e434 = (*n_11);
    let _e435 = (*v_6);
    nv_1 = clamp(dot(_e434, _e435), 0f, 1f);
    let _e438 = (*n_11);
    let _e439 = h_3;
    nh = clamp(dot(_e438, _e439), 0f, 1f);
    let _e442 = (*v_6);
    let _e443 = h_3;
    vh = clamp(dot(_e442, _e443), 0f, 1f);
    let _e446 = (*roughness_6);
    let _e447 = (*roughness_6);
    let _e449 = (*roughness_6);
    let _e451 = (*roughness_6);
    a2_ = (((_e446 * _e447) * _e449) * _e451);
    let _e453 = nh;
    let _e454 = nh;
    let _e457 = a2_;
    let _e458 = nh;
    let _e460 = nh;
    f_3 = ((1f - (_e453 * _e454)) + ((_e457 * _e458) * _e460));
    let _e463 = nl;
    let _e464 = nv_1;
    let _e465 = nv_1;
    let _e467 = a2_;
    let _e470 = a2_;
    let _e474 = nv_1;
    let _e475 = nl;
    let _e476 = nl;
    let _e478 = a2_;
    let _e481 = a2_;
    smith = ((_e463 * sqrt((((_e464 * _e465) * (1f - _e467)) + _e470))) + (_e474 * sqrt((((_e475 * _e476) * (1f - _e478)) + _e481))));
    let _e486 = smith;
    if (_e486 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e488 = a2_;
    let _e489 = f_3;
    let _e491 = f_3;
    let _e494 = smith;
    let _e497 = nl;
    areaLobe = (((_e488 / ((3.1415927f * _e489) * _e491)) * (0.5f / _e494)) * _e497);
    let _e499 = areaLobe;
    let _e500 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e499 * _e500), 50f))));
    let _e506 = (*roughness_6);
    areaRough = smoothstep(0.65f, 0.9f, _e506);
    let _e508 = areaRough;
    if (_e508 < 1f) {
        let _e510 = (*v_6);
        let _e511 = (*n_11);
        let _e514 = (*n_11)[0u];
        if (abs(_e514) < 0.9f) {
            let _e517 = (*n_11);
            local_17 = normalize(cross(_e517, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e520 = (*n_11);
            local_17 = normalize(cross(_e520, vec3<f32>(0f, 1f, 0f)));
        }
        param_135 = cross(_e510, _e511);
        let _e523 = local_17;
        param_136 = _e523;
        let _e524 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
        areaAcross = _e524;
        let _e525 = (*roughness_6);
        let _e527 = (*roughness_6);
        areaWide = ((2f * _e525) * _e527);
        let _e529 = areaWide;
        let _e530 = nv_1;
        areaNarrow = (_e529 * max(_e530, 0.05f));
        let _e533 = areaAcross;
        let _e534 = areaWide;
        let _e536 = (_e533 / vec3(_e534));
        let _e537 = areaAcross;
        let _e538 = areaMirror;
        let _e540 = areaNarrow;
        let _e542 = (cross(_e537, _e538) / vec3(_e540));
        let _e543 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e536.x, _e536.y, _e536.z), vec3<f32>(_e542.x, _e542.y, _e542.z), vec3<f32>(_e543.x, _e543.y, _e543.z)));
        let _e558 = areaSqueeze;
        let _e559 = (*areaCenter_1);
        let _e561 = areaSqueeze;
        let _e562 = (*areaSide_1);
        let _e564 = areaSqueeze;
        let _e565 = (*areaRise_1);
        param_137 = (_e558 * _e559);
        param_138 = (_e561 * _e562);
        param_139 = (_e564 * _e565);
        let _e567 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_137), (&param_138), (&param_139));
        areaGathered = _e567;
        let _e568 = areaGathered;
        areaShare_1 = length(_e568);
        let _e570 = areaSqueeze;
        let _e571 = l;
        areaToward = (_e570 * _e571);
        let _e573 = areaToward;
        let _e574 = areaToward;
        areaSpread = dot(_e573, _e574);
        let _e577 = areaToward[2u];
        let _e579 = areaWide;
        let _e581 = areaNarrow;
        let _e583 = areaSpread;
        let _e585 = areaSpread;
        areaDensity = (max(_e577, 0f) / ((((3.1415927f * _e579) * _e581) * _e583) * _e585));
        let _e588 = areaShare_1;
        if (_e588 > 0.000000001f) {
            let _e590 = areaShare_1;
            let _e593 = areaGathered[2u];
            let _e594 = areaShare_1;
            let _e596 = areaShare_1;
            param_140 = (_e593 / _e594);
            param_141 = (_e596 / 3.1415927f);
            let _e598 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_140), (&param_141));
            let _e600 = areaLobe;
            let _e601 = areaDensity;
            local_18 = (((_e590 / 3.1415927f) * _e598) * min((_e600 / max(_e601, 0.000000001f)), 1.5f));
        } else {
            local_18 = 0f;
        }
        let _e606 = local_18;
        areaInLobe = _e606;
        let _e607 = areaInLobe;
        let _e608 = areaFilled;
        let _e609 = areaRough;
        areaFilled = mix(_e607, _e608, _e609);
    }
    let _e611 = vh;
    schlick = pow((1f - _e611), 5f);
    let _e614 = schlick;
    let _e619 = (*base_3);
    let _e620 = schlick;
    let _e623 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e614)))), mix(_e619, vec3<f32>(1f, 1f, 1f), vec3(_e620)), vec3(_e623));
    let _e626 = areaFresnel;
    let _e627 = (*highlight);
    let _e628 = areaFilled;
    let _e631 = (*solidAngle);
    return (_e626 * (((_e627 * _e628) * 3.1415927f) / max(_e631, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_7: ptr<function, f32>) -> f32 {
    var k_3: i32;
    var before_1: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e332 = (*at_7);
    (*at_7) = clamp(_e332, 0f, 8f);
    let _e334 = (*at_7);
    k_3 = min(i32(_e334), 7i);
    let _e337 = k_3;
    if (_e337 == 0i) {
        local_19 = 0f;
    } else {
        let _e339 = k_3;
        if (_e339 <= 4i) {
            let _e341 = k_3;
            let _e344 = (*smokeNear)[(_e341 - 1i)];
            local_20 = _e344;
        } else {
            let _e345 = k_3;
            let _e348 = (*smokeFar)[(_e345 - 5i)];
            local_20 = _e348;
        }
        let _e349 = local_20;
        local_19 = _e349;
    }
    let _e350 = local_19;
    before_1 = _e350;
    let _e351 = k_3;
    if (_e351 < 4i) {
        let _e353 = k_3;
        let _e355 = (*smokeNear)[_e353];
        local_21 = _e355;
    } else {
        let _e356 = k_3;
        let _e359 = (*smokeFar)[(_e356 - 4i)];
        local_21 = _e359;
    }
    let _e360 = local_21;
    smokeAfter = _e360;
    let _e361 = before_1;
    let _e362 = smokeAfter;
    let _e363 = (*at_7);
    let _e364 = k_3;
    return exp(-(mix(_e361, _e362, (_e363 - f32(_e364)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e324 = (*index_2);
    let _e326 = (*index_2);
    let _e330 = textureLoad(localLightDataTexture, vec2<i32>((_e324 & 255i), (_e326 >> u32(8i))), 0i);
    return _e330;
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
    var phi_2851_: bool;
    var phi_2870_: bool;

    let _e351 = unnamed_1.localLights[1i][3u];
    let _e353 = (*i_7);
    let _e357 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e351) + (3i * (_e353 - i32(_e357))));
    let _e362 = (*ray_2);
    let _e364 = smokeMore;
    param_142 = (_e364 + 1i);
    let _e366 = lightTexel_u0028_i1_u003b((&param_142));
    let _e369 = smokeMore;
    param_143 = (_e369 + 2i);
    let _e371 = lightTexel_u0028_i1_u003b((&param_143));
    at_8 = ((length(_e362) - _e366.w) * _e371.w);
    let _e374 = at_8;
    if (_e374 <= 0f) {
        return 1f;
    }
    let _e376 = (*ray_2);
    let _e378 = (*ray_2)[0u];
    let _e381 = (*ray_2)[1u];
    let _e385 = (*ray_2)[2u];
    o_1 = (_e376 / vec3(max(((abs(_e378) + abs(_e381)) + abs(_e385)), 0.000000001f)));
    let _e392 = o_1[2u];
    if (_e392 >= 0f) {
        let _e394 = o_1;
        local_22 = _e394.xy;
    } else {
        let _e396 = o_1;
        let _e402 = o_1[0u];
        let _e406 = o_1[1u];
        local_22 = ((vec2(1f) - abs(_e396.yx)) * vec2<f32>(select(-1f, 1f, (_e402 >= 0f)), select(-1f, 1f, (_e406 >= 0f))));
    }
    let _e411 = local_22;
    q_2 = _e411;
    let _e412 = q_2;
    uv_5 = ((((_e412 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e419 = uv_5;
    first_1 = floor(_e419);
    let _e421 = uv_5;
    let _e422 = first_1;
    f_4 = (_e421 - _e422);
    let _e427 = unnamed_1.smokeMap[3i][0u];
    let _e429 = (*smokeSlot);
    let _e442 = unnamed_1.smokeMap[3i][1u];
    let _e444 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e427) + (128i * (_e429 - (i32(floor((f32(_e429) / f32(2i)))) * 2i)))), (i32(_e442) + (64i * (_e444 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_12 = 0i;
    loop {
        let _e449 = n_12;
        if (_e449 < 4i) {
            let _e451 = n_12;
            let _e453 = n_12;
            smokeStep = vec2<i32>((_e451 & 1i), (_e453 >> u32(1i)));
            let _e457 = first_1;
            let _e459 = smokeStep;
            texel_2 = (vec2<i32>(_e457) + _e459);
            let _e462 = smokeStep[0u];
            if (_e462 == 1i) {
                let _e465 = f_4[0u];
                local_23 = _e465;
            } else {
                let _e467 = f_4[0u];
                local_23 = (1f - _e467);
            }
            let _e469 = local_23;
            let _e471 = smokeStep[1u];
            if (_e471 == 1i) {
                let _e474 = f_4[1u];
                local_24 = _e474;
            } else {
                let _e476 = f_4[1u];
                local_24 = (1f - _e476);
            }
            let _e478 = local_24;
            share_1 = (_e469 * _e478);
            let _e481 = texel_2[0u];
            let _e482 = (_e481 < 0i);
            phi_2851_ = _e482;
            if !(_e482) {
                let _e485 = texel_2[0u];
                phi_2851_ = (_e485 > 63i);
            }
            let _e488 = phi_2851_;
            if _e488 {
                let _e490 = texel_2[0u];
                let _e493 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e490, 0i, 63i), (63i - _e493));
            }
            let _e497 = texel_2[1u];
            let _e498 = (_e497 < 0i);
            phi_2870_ = _e498;
            if !(_e498) {
                let _e501 = texel_2[1u];
                phi_2870_ = (_e501 > 63i);
            }
            let _e504 = phi_2870_;
            if _e504 {
                let _e506 = texel_2[0u];
                let _e509 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e506), clamp(_e509, 0i, 63i));
            }
            let _e512 = origin_1;
            let _e513 = texel_2;
            texel_2 = (_e512 + (clamp(_e513, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e517 = share_1;
            let _e518 = texel_2;
            let _e519 = textureLoad(localLightDataTexture, _e518, 0i);
            let _e521 = smokeNear_1;
            smokeNear_1 = (_e521 + (_e519 * _e517));
            let _e523 = share_1;
            let _e524 = texel_2;
            let _e526 = textureLoad(localLightDataTexture, (_e524 + vec2<i32>(1i, 0i)), 0i);
            let _e528 = smokeFar_1;
            smokeFar_1 = (_e528 + (_e526 * _e523));
            continue;
        } else {
            break;
        }
        continuing {
            let _e530 = n_12;
            n_12 = (_e530 + 1i);
        }
    }
    let _e532 = smokeNear_1;
    param_144 = _e532;
    let _e533 = smokeFar_1;
    param_145 = _e533;
    let _e534 = at_8;
    param_146 = _e534;
    let _e535 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_144), (&param_145), (&param_146));
    return _e535;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_25: f32;

    let _e325 = (*gap_3);
    if (_e325 <= 0f) {
        local_25 = 1f;
    } else {
        let _e327 = (*gap_3);
        let _e329 = lightDepth;
        local_25 = exp((-(_e327) / max(_e329, 0.000001f)));
    }
    let _e333 = local_25;
    return _e333;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e323 = lightDepth;
    return (_e323 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_147: i32;
    var param_148: i32;
    var param_149: i32;
    var param_150: i32;

    let _e332 = unnamed_1.localLights[0i][0u];
    let _e335 = (*tile_1);
    at_9 = ((4i * i32(_e332)) + (4i * _e335));
    let _e338 = at_9;
    param_147 = _e338;
    let _e339 = lightTexel_u0028_i1_u003b((&param_147));
    let _e340 = at_9;
    param_148 = (_e340 + 1i);
    let _e342 = lightTexel_u0028_i1_u003b((&param_148));
    let _e343 = at_9;
    param_149 = (_e343 + 2i);
    let _e345 = lightTexel_u0028_i1_u003b((&param_149));
    let _e346 = at_9;
    param_150 = (_e346 + 3i);
    let _e348 = lightTexel_u0028_i1_u003b((&param_150));
    return mat4x4<f32>(vec4<f32>(_e339.x, _e339.y, _e339.z, _e339.w), vec4<f32>(_e342.x, _e342.y, _e342.z, _e342.w), vec4<f32>(_e345.x, _e345.y, _e345.z, _e345.w), vec4<f32>(_e348.x, _e348.y, _e348.z, _e348.w));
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
    var phi_4051_: bool;
    var phi_4062_: bool;

    let _e372 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e372));
    let _e376 = size_5[0u];
    tile_2 = vec2((_e376 / 6f));
    let _e379 = (*setting);
    slot = (i32(_e379) - 1i);
    let _e383 = size_5[1u];
    let _e385 = tile_2[1u];
    rows = i32(((_e383 / _e385) + 0.5f));
    let _e389 = (*distanceToLight);
    let _e392 = tile_2[0u];
    footprint = ((2f * _e389) / _e392);
    let _e394 = (*shadowSpread);
    let _e395 = footprint;
    footprint = (_e395 * _e394);
    let _e397 = surfaceNormal_1;
    param_151 = _e397;
    param_152 = vec3<f32>(0f, 1f, 0f);
    let _e398 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_151), (&param_152));
    normal = _e398;
    let _e399 = normal;
    let _e400 = (*l_1);
    nl_1 = dot(_e399, _e400);
    let _e402 = nl_1;
    if (_e402 < 0f) {
        let _e404 = normal;
        normal = -(_e404);
    }
    let _e406 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e406 > 1f));
    let _e409 = world_1;
    let _e410 = shadowOffset;
    let _e412 = footprint;
    let _e413 = normal;
    let _e414 = nl_1;
    let _e415 = nl_1;
    let _e421 = towardLight;
    let _e422 = (*l_1);
    receiver = ((_e409 + _e410) + (((_e413 * sqrt(max(0f, (1f - (_e414 * _e415))))) + (_e422 * _e421)) * _e412));
    let _e427 = (*spot);
    if _e427 {
        local_26 = 0i;
    } else {
        let _e428 = receiver;
        let _e429 = (*position);
        param_153 = (_e428 - _e429);
        let _e431 = pointFace_u0028_vf3_u003b((&param_153));
        local_26 = _e431;
    }
    let _e432 = local_26;
    face_3 = _e432;
    let _e433 = slot;
    let _e434 = rows;
    let _e436 = face_3;
    let _e438 = slot;
    let _e439 = rows;
    cell_2 = vec2<i32>(((_e433 / _e434) + _e436), (_e438 - (i32(floor((f32(_e438) / f32(_e439)))) * _e439)));
    let _e449 = cell_2[1u];
    let _e452 = cell_2[0u];
    param_154 = ((6i * _e449) + _e452);
    let _e454 = localShadowMatrix_u0028_i1_u003b((&param_154));
    let _e455 = receiver;
    clip_3 = (_e454 * vec4<f32>(_e455.x, _e455.y, _e455.z, 1f));
    let _e462 = clip_3[3u];
    if (_e462 <= 0f) {
        return 1f;
    }
    let _e464 = clip_3;
    let _e467 = clip_3[3u];
    p_5 = (_e464.xyz / vec3(_e467));
    let _e471 = p_5[2u];
    let _e472 = (_e471 < 0f);
    phi_4051_ = _e472;
    if !(_e472) {
        let _e475 = p_5[2u];
        phi_4051_ = (_e475 > 1f);
    }
    let _e478 = phi_4051_;
    phi_4062_ = _e478;
    if !(_e478) {
        let _e480 = p_5;
        phi_4062_ = any((abs(_e480.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e486 = phi_4062_;
    if _e486 {
        return 1f;
    }
    let _e487 = p_5;
    uv_6 = ((_e487.xy * 0.5f) + vec2(0.5f));
    let _e493 = uv_6[1u];
    uv_6[1u] = (1f - _e493);
    let _e496 = uv_6;
    let _e497 = tile_2;
    texel_3 = ((_e496 * _e497) - vec2(0.5f));
    let _e501 = texel_3;
    first_2 = (floor(_e501) + vec2(0.5f));
    let _e505 = tile_2;
    let _e506 = cell_2;
    origin_2 = (_e505 * vec2<f32>(_e506));
    let _e509 = origin_2;
    let _e510 = first_2;
    let _e511 = tile_2;
    let _e516 = size_5;
    lo_4 = ((_e509 + clamp(_e510, vec2<f32>(0.5f, 0.5f), (_e511 - vec2(0.5f)))) / _e516);
    let _e518 = origin_2;
    let _e519 = first_2;
    let _e522 = tile_2;
    let _e527 = size_5;
    hi_4 = ((_e518 + clamp((_e519 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e522 - vec2(0.5f)))) / _e527);
    let _e529 = texel_3;
    f_5 = fract(_e529);
    let _e532 = p_5[2u];
    z = (_e532 - 0.0000005f);
    let _e534 = lo_4;
    let _e535 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e534, 0f);
    let _e538 = hi_4[0u];
    let _e540 = lo_4[1u];
    let _e542 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e538, _e540), 0f);
    let _e545 = lo_4[0u];
    let _e547 = hi_4[1u];
    let _e549 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e545, _e547), 0f);
    let _e551 = hi_4;
    let _e552 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e551, 0f);
    storedDepth = vec4<f32>(_e535.x, _e542.x, _e549.x, _e552.x);
    let _e555 = entersSurface_u0028_();
    lightEnters = _e555;
    let _e556 = lightEnters;
    if _e556 {
        let _e558 = cell_2[1u];
        let _e561 = cell_2[0u];
        param_155 = ((6i * _e558) + _e561);
        let _e563 = localShadowMatrix_u0028_i1_u003b((&param_155));
        m = _e563;
        let _e566 = m[0][2u];
        let _e569 = m[1][2u];
        let _e572 = m[2][2u];
        alongZ = vec3<f32>(_e566, _e569, _e572);
        let _e576 = m[0][3u];
        let _e579 = m[1][3u];
        let _e582 = m[2][3u];
        alongW = vec3<f32>(_e576, _e579, _e582);
        let _e584 = alongZ;
        let _e585 = alongW;
        let _e587 = alongW;
        let _e588 = alongW;
        slope = (dot(_e584, _e585) / dot(_e587, _e588));
        let _e593 = m[3][2u];
        let _e594 = slope;
        let _e597 = m[3][3u];
        start_2 = (_e593 - (_e594 * _e597));
        let _e601 = clip_3[3u];
        let _e602 = start_2;
        let _e603 = storedDepth;
        let _e604 = slope;
        gap_4 = (vec4(_e601) - (vec4(_e602) / min((_e603 - vec4(_e604)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e613 = gap_4[0u];
        param_156 = _e613;
        let _e614 = pastOccluder_u0028_f1_u003b((&param_156));
        a_4 = _e614;
        let _e616 = gap_4[1u];
        param_157 = _e616;
        let _e617 = pastOccluder_u0028_f1_u003b((&param_157));
        b_3 = _e617;
        let _e619 = gap_4[2u];
        param_158 = _e619;
        let _e620 = pastOccluder_u0028_f1_u003b((&param_158));
        c_8 = _e620;
        let _e622 = gap_4[3u];
        param_159 = _e622;
        let _e623 = pastOccluder_u0028_f1_u003b((&param_159));
        d_9 = _e623;
    } else {
        let _e624 = z;
        let _e626 = storedDepth[0u];
        a_4 = step(_e624, _e626);
        let _e628 = z;
        let _e630 = storedDepth[1u];
        b_3 = step(_e628, _e630);
        let _e632 = z;
        let _e634 = storedDepth[2u];
        c_8 = step(_e632, _e634);
        let _e636 = z;
        let _e638 = storedDepth[3u];
        d_9 = step(_e636, _e638);
    }
    let _e640 = a_4;
    let _e641 = b_3;
    let _e643 = f_5[0u];
    let _e645 = c_8;
    let _e646 = d_9;
    let _e648 = f_5[0u];
    let _e651 = f_5[1u];
    let _e653 = (*setting);
    return mix(mix(mix(_e640, _e641, _e643), mix(_e645, _e646, _e648), _e651), 1f, fract(_e653));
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

    let _e347 = (*v_7);
    let _e348 = (*l_2);
    param_160 = (_e347 + _e348);
    let _e350 = (*n_13);
    param_161 = _e350;
    let _e351 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    h_4 = _e351;
    let _e352 = (*n_13);
    let _e353 = (*l_2);
    nl_2 = clamp(dot(_e352, _e353), 0f, 1f);
    let _e356 = (*n_13);
    let _e357 = (*v_7);
    nv_2 = clamp(dot(_e356, _e357), 0f, 1f);
    let _e360 = (*n_13);
    let _e361 = h_4;
    nh_1 = clamp(dot(_e360, _e361), 0f, 1f);
    let _e364 = (*v_7);
    let _e365 = h_4;
    vh_1 = clamp(dot(_e364, _e365), 0f, 1f);
    let _e368 = (*roughness_7);
    let _e369 = (*roughness_7);
    alpha = (_e368 * _e369);
    let _e371 = alpha;
    let _e372 = alpha;
    a2_1 = (_e371 * _e372);
    let _e374 = nh_1;
    let _e375 = nh_1;
    let _e378 = a2_1;
    let _e379 = nh_1;
    let _e381 = nh_1;
    f_6 = ((1f - (_e374 * _e375)) + ((_e378 * _e379) * _e381));
    let _e384 = a2_1;
    let _e385 = f_6;
    let _e387 = f_6;
    distribution = (_e384 / ((3.1415927f * _e385) * _e387));
    let _e390 = nl_2;
    let _e391 = nv_2;
    let _e392 = nv_2;
    let _e394 = a2_1;
    let _e397 = a2_1;
    let _e401 = nv_2;
    let _e402 = nl_2;
    let _e403 = nl_2;
    let _e405 = a2_1;
    let _e408 = a2_1;
    smith_1 = ((_e390 * sqrt((((_e391 * _e392) * (1f - _e394)) + _e397))) + (_e401 * sqrt((((_e402 * _e403) * (1f - _e405)) + _e408))));
    let _e413 = smith_1;
    if (_e413 > 0f) {
        let _e415 = (*highlight_1);
        let _e416 = distribution;
        let _e418 = smith_1;
        local_27 = ((_e415 * _e416) * (0.5f / _e418));
    } else {
        local_27 = 0f;
    }
    let _e421 = local_27;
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

    let _e327 = (*scatter)[0u];
    let _e329 = (*scatter)[1u];
    let _e331 = (*scatter)[2u];
    mostScatter = max(_e327, max(_e329, _e331));
    let _e334 = (*shadow_1);
    let _e337 = mostScatter;
    let _e338 = (*scatter);
    return pow(vec3(max(_e334, 0.00001f)), clamp((vec3(_e337) / max(_e338, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e345 = (*v_8);
    let _e346 = (*l_3);
    param_162 = (_e345 + _e346);
    let _e348 = (*n_14);
    param_163 = _e348;
    let _e349 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_162), (&param_163));
    h_5 = _e349;
    let _e350 = (*n_14);
    let _e351 = (*l_3);
    let _e354 = (*smoothNormal);
    let _e355 = (*l_3);
    let _e358 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e350, _e351)), vec3(dot(_e354, _e355)), min((_e358 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e362 = facing_1;
    let _e363 = (*scatter_1);
    let _e365 = (*scatter_1);
    wrapLight = clamp(((_e362 + _e363) / (vec3(1f) + _e365)), vec3(0f), vec3(1f));
    let _e372 = wrapLight;
    let _e374 = (*scatter_1);
    let _e378 = (*scatter_1);
    let _e382 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e372, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e374)) * (vec3(2f) + _e378)) / (vec3(2f) + (_e382 * 2f)));
    let _e387 = (*v_8);
    let _e388 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e387, _e388), 0f, 1f)), 5f))));
    let _e396 = (*base_5);
    let _e397 = fresnel;
    let _e400 = wrapDiffuse;
    param_164 = vec3<f32>(0f, 0f, 0f);
    param_165 = 0f;
    let _e402 = (*roughness_8);
    param_166 = _e402;
    let _e403 = (*highlight_2);
    param_167 = _e403;
    let _e404 = (*n_14);
    param_168 = _e404;
    let _e405 = (*v_8);
    param_169 = _e405;
    let _e406 = (*l_3);
    param_170 = _e406;
    let _e407 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_164), (&param_165), (&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
    return (((_e396 * (1f - _e397)) * _e400) + _e407);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e325 = (*width_1);
    let _e327 = (*offset);
    let _e329 = (*offset);
    let _e331 = (*width_1);
    let _e332 = (*width_1);
    return ((0.3989423f / _e325) * exp((((-0.5f * _e327) * _e329) / (_e331 * _e332))));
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

    let _e359 = (*highlight_3);
    (*highlight_3) = (_e359 * 1f);
    let _e361 = (*t_2);
    let _e362 = (*l_4);
    sinL = clamp(dot(_e361, _e362), -1f, 1f);
    let _e365 = (*t_2);
    let _e366 = (*v_9);
    sinV = clamp(dot(_e365, _e366), -1f, 1f);
    let _e369 = sinV;
    let _e371 = sinL;
    cosD = cos((0.5f * abs((asin(_e369) - asin(_e371)))));
    let _e377 = (*l_4);
    let _e378 = sinL;
    let _e379 = (*t_2);
    lAcross = (_e377 - (_e379 * _e378));
    let _e382 = (*v_9);
    let _e383 = sinV;
    let _e384 = (*t_2);
    vAcross = (_e382 - (_e384 * _e383));
    let _e387 = lAcross;
    let _e388 = vAcross;
    let _e390 = lAcross;
    let _e391 = lAcross;
    let _e393 = vAcross;
    let _e394 = vAcross;
    cosPhi = (dot(_e387, _e388) * inverseSqrt(((dot(_e390, _e391) * dot(_e393, _e394)) + 0.000001f)));
    let _e400 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e400)), 0f, 1f));
    let _e405 = (*roughness_9);
    let _e406 = (*roughness_9);
    width_2 = max((_e405 * _e406), 0.03f);
    let _e411 = unnamed.drawFiber[1u];
    scaleLean = _e411;
    let _e412 = sinL;
    let _e413 = sinV;
    sinSum = (_e412 + _e413);
    let _e415 = (*v_9);
    let _e416 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e415, _e416))), 0f, 1f))), 5f);
    let _e424 = (*base_6);
    hairPigment = clamp(_e424, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e426 = (*highlight_3);
    let _e427 = sinSum;
    let _e428 = scaleLean;
    let _e431 = width_2;
    param_171 = _e431;
    param_172 = (_e427 + (2f * _e428));
    let _e432 = strandLobe_u0028_f1_u003b_f1_u003b((&param_171), (&param_172));
    let _e435 = cosHalf;
    let _e437 = grazeWeight;
    light_7 = vec3(((((_e426 * _e432) * 0.25f) * _e435) * (0.0465f + (0.9535f * _e437))));
    let _e442 = cosD;
    let _e444 = cosD;
    bentIndex = ((1.19f / _e442) + (0.36f * _e444));
    let _e447 = cosPhi;
    let _e450 = bentIndex;
    let _e453 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e447)) / _e450)) * _e453);
    let _e455 = cosD;
    let _e456 = h_6;
    let _e457 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e455 * sqrt(clamp((1f - (_e456 * _e457)), 0f, 1f)))), 5f))));
    let _e468 = hairPigment;
    let _e469 = h_6;
    let _e470 = h_6;
    let _e472 = bentIndex;
    let _e473 = bentIndex;
    let _e480 = cosD;
    passOnce = pow(_e468, vec3(((0.5f * sqrt(clamp((1f - ((_e469 * _e470) / (_e472 * _e473))), 0f, 1f))) / _e480)));
    let _e486 = unnamed.drawFiber[0u];
    let _e487 = width_2;
    let _e489 = sinSum;
    let _e490 = scaleLean;
    param_173 = (0.5f * _e487);
    param_174 = (_e489 - _e490);
    let _e492 = strandLobe_u0028_f1_u003b_f1_u003b((&param_173), (&param_174));
    let _e494 = cosPhi;
    let _e499 = passIn;
    let _e501 = passIn;
    let _e503 = passOnce;
    let _e505 = light_7;
    light_7 = (_e505 + (_e503 * ((((_e486 * _e492) * exp(((-3.65f * _e494) - 3.98f))) * _e499) * _e501)));
    let _e507 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e507)), 5f))));
    let _e514 = (*highlight_3);
    let _e515 = width_2;
    let _e517 = sinSum;
    let _e518 = scaleLean;
    param_175 = (2f * _e515);
    param_176 = (_e517 - (4f * _e518));
    let _e521 = strandLobe_u0028_f1_u003b_f1_u003b((&param_175), (&param_176));
    let _e523 = cosPhi;
    let _e528 = edge_3;
    let _e530 = edge_3;
    let _e532 = edge_3;
    let _e535 = hairPigment;
    let _e536 = cosD;
    let _e541 = light_7;
    light_7 = (_e541 + (pow(_e535, vec3((0.8f / _e536))) * (((((_e514 * _e521) * exp(((17f * _e523) - 16.78f))) * _e528) * _e530) * (1f - _e532))));
    let _e543 = vAcross;
    param_177 = _e543;
    let _e544 = (*v_9);
    param_178 = _e544;
    let _e545 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    facing_2 = _e545;
    let _e546 = facing_2;
    let _e547 = (*l_4);
    wrapLight_1 = clamp(((dot(_e546, _e547) + 1f) * 0.25f), 0f, 1f);
    let _e552 = hairPigment;
    pigmentLuma = max(dot(_e552, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e555 = hairPigment;
    let _e557 = wrapLight_1;
    let _e561 = hairPigment;
    let _e562 = pigmentLuma;
    let _e565 = (*shadow_2);
    let _e570 = light_7;
    light_7 = (_e570 + (((sqrt(_e555) * _e557) / vec3(3.1415927f)) * pow((_e561 / vec3(_e562)), vec3((1f - _e565)))));
    let _e572 = light_7;
    return (max(_e572, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var phi_1819_: bool;
    var phi_1827_: bool;
    var phi_1873_: bool;
    var phi_2005_: bool;
    var phi_2012_: bool;

    let _e356 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e356;
    let _e357 = reach_3;
    let _e359 = (NO_CONTACT_SHADOWS || (_e357 <= 0f));
    phi_1819_ = _e359;
    if !(_e359) {
        let _e363 = unnamed.drawLayers[1u];
        phi_1819_ = (_e363 > 0.5f);
    }
    let _e366 = phi_1819_;
    phi_1827_ = _e366;
    if !(_e366) {
        let _e368 = (*n_15);
        let _e369 = (*l_5);
        phi_1827_ = (dot(_e368, _e369) <= 0f);
    }
    let _e373 = phi_1827_;
    if _e373 {
        return 1f;
    }
    let _e374 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e374));
    let _e378 = unnamed_1.cameraViewProjection;
    let _e379 = (*p_6);
    origin_3 = (_e378 * vec4<f32>(_e379.x, _e379.y, _e379.z, 1f));
    let _e386 = unnamed_1.cameraViewProjection;
    let _e387 = (*l_5);
    let _e388 = reach_3;
    let _e389 = (_e387 * _e388);
    delta = (_e386 * vec4<f32>(_e389.x, _e389.y, _e389.z, 0f));
    let _e395 = origin_3;
    let _e396 = delta;
    end = (_e395 + _e396);
    let _e399 = origin_3[3u];
    let _e400 = (_e399 <= 0f);
    phi_1873_ = _e400;
    if !(_e400) {
        let _e403 = end[3u];
        phi_1873_ = (_e403 <= 0f);
    }
    let _e406 = phi_1873_;
    if _e406 {
        return 1f;
    }
    let _e407 = origin_3;
    let _e410 = origin_3[3u];
    screen = (_e407.xy / vec2(_e410));
    let _e413 = end;
    let _e416 = end[3u];
    let _e419 = screen;
    let _e421 = size_6;
    pixels = length((((_e413.xy / vec2(_e416)) - _e419) * (_e421 * 0.5f)));
    let _e425 = pixels;
    if (_e425 <= 1f) {
        return 1f;
    }
    let _e427 = pixels;
    weight_1 = smoothstep(1f, 4f, _e427);
    let _e429 = (*dpdx_);
    let _e430 = (*dpdy_);
    plane = cross(_e429, _e430);
    let _e432 = plane;
    let _e433 = plane;
    area_2 = dot(_e432, _e433);
    let _e435 = area_2;
    if (_e435 > 0.00000000000000000001f) {
        let _e437 = plane;
        let _e438 = area_2;
        local_28 = (_e437 * inverseSqrt(_e438));
    } else {
        let _e441 = (*n_15);
        local_28 = _e441;
    }
    let _e442 = local_28;
    plane = _e442;
    let _e443 = plane;
    let _e444 = (*l_5);
    if (dot(_e443, _e444) < 0f) {
        let _e447 = plane;
        plane = -(_e447);
    }
    let _e449 = reach_3;
    let _e451 = (*dpdx_);
    let _e453 = (*dpdy_);
    clearance = max((0.01f * _e449), (0.1f * min(length(_e451), length(_e453))));
    let _e458 = origin_3;
    let _e460 = unnamed_1.cameraViewProjection;
    let _e461 = plane;
    let _e462 = reach_3;
    let _e464 = (_e461 * (0.02f * _e462));
    start_3 = (_e458 + (_e460 * vec4<f32>(_e464.x, _e464.y, _e464.z, 0f)));
    k_4 = 1i;
    loop {
        let _e471 = k_4;
        if (_e471 <= 8i) {
            let _e473 = k_4;
            t_3 = (f32(_e473) / 8f);
            let _e476 = start_3;
            let _e477 = delta;
            let _e478 = t_3;
            clip_4 = (_e476 + (_e477 * _e478));
            let _e482 = clip_4[3u];
            if (_e482 <= 0f) {
                break;
            }
            let _e484 = clip_4;
            let _e487 = clip_4[3u];
            ndc_5 = (_e484.xyz / vec3(_e487));
            let _e490 = ndc_5;
            let _e494 = any((abs(_e490.xy) > vec2<f32>(1f, 1f)));
            phi_2005_ = _e494;
            if !(_e494) {
                let _e497 = ndc_5[2u];
                phi_2005_ = (_e497 < 0f);
            }
            let _e500 = phi_2005_;
            phi_2012_ = _e500;
            if !(_e500) {
                let _e503 = ndc_5[2u];
                phi_2012_ = (_e503 > 1f);
            }
            let _e506 = phi_2012_;
            if _e506 {
                break;
            }
            let _e507 = ndc_5;
            let _e512 = size_6;
            let _e514 = size_6;
            let _e521 = size_6;
            uv_7 = ((floor(clamp((((_e507.xy * 0.5f) + vec2(0.5f)) * _e512), vec2<f32>(0f, 0f), (_e514 - vec2(1f)))) + vec2(0.5f)) / _e521);
            let _e523 = uv_7;
            center_1 = ((_e523 * 2f) - vec2(1f));
            let _e528 = uv_7[1u];
            uv_7[1u] = (1f - _e528);
            let _e531 = uv_7;
            let _e532 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e531, 0f);
            d_10 = _e532.x;
            let _e534 = d_10;
            let _e536 = ndc_5[2u];
            if (_e534 <= _e536) {
                continue;
            }
            let _e538 = uv_7;
            let _e539 = size_6;
            let _e541 = gl_FragCoord_1;
            offset_1 = ((_e538 * _e539) - _e541.xy);
            let _e545 = gl_FragCoord_1[2u];
            let _e546 = (*depthSlope);
            let _e547 = offset_1;
            expected = (_e545 + dot(_e546, _e547));
            let _e550 = d_10;
            let _e551 = expected;
            let _e555 = gl_FragCoord_1[2u];
            let _e559 = offset_1[0u];
            let _e563 = offset_1[1u];
            if (abs((_e550 - _e551)) <= ((0.0000001f + (0.000002f * _e555)) * ((1f + abs(_e559)) + abs(_e563)))) {
                continue;
            }
            let _e569 = unnamed_1.cameraInverse;
            let _e570 = center_1;
            let _e571 = d_10;
            hit_3 = (_e569 * vec4<f32>(_e570.x, _e570.y, _e571, 1f));
            let _e577 = hit_3[3u];
            let _e578 = hit_3;
            let _e581 = (_e578.xyz / vec3(_e577));
            hit_3[0u] = _e581.x;
            hit_3[1u] = _e581.y;
            hit_3[2u] = _e581.z;
            let _e588 = hit_3;
            let _e590 = (*p_6);
            let _e592 = plane;
            let _e594 = clearance;
            if (dot((_e588.xyz - _e590), _e592) <= _e594) {
                continue;
            }
            let _e596 = (*p_6);
            let _e597 = plane;
            let _e599 = (*l_5);
            let _e600 = t_3;
            let _e603 = reach_3;
            q_3 = (_e596 + (((_e597 * 0.02f) + (_e599 * _e600)) * _e603));
            let _e607 = unnamed.camera;
            let _e609 = q_3;
            let _e612 = unnamed.camera;
            let _e614 = hit_3;
            gap_5 = (distance(_e607.xyz, _e609) - distance(_e612.xyz, _e614.xyz));
            let _e618 = gap_5;
            let _e619 = reach_3;
            let _e622 = gap_5;
            let _e623 = reach_3;
            if ((_e618 > (0.01f * _e619)) && (_e622 < _e623)) {
                let _e626 = k_4;
                let _e630 = weight_1;
                return mix(1f, (f32((_e626 - 1i)) / 8f), _e630);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e632 = k_4;
            k_4 = (_e632 + 1i);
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

    let _e420 = (*i_8);
    let _e423 = unnamed_1.cascadeTexels[_e420];
    texel_4 = _e423;
    let _e426 = unnamed_1.cascadeView[3u];
    count_4 = _e426;
    let _e427 = textureDimensions(shadowMapTexture, 0i);
    size_7 = f32(vec2<i32>(_e427).y);
    let _e433 = unnamed_1.cascadeSettings[1u];
    let _e434 = texel_4;
    let _e435 = size_7;
    let _e438 = size_7;
    radius = max((_e433 / (_e434 * _e435)), (1.5f / _e438));
    let _e441 = (*i_8);
    let _e444 = unnamed_1.cascadeMatrices[_e441];
    m_1 = _e444;
    let _e445 = m_1;
    let _e446 = (*p_7);
    let _e447 = (*n_16);
    let _e448 = texel_4;
    let _e451 = (_e446 + (_e447 * (1.4f * _e448)));
    c_9 = (_e445 * vec4<f32>(_e451.x, _e451.y, _e451.z, 1f));
    let _e457 = m_1;
    let _e458 = (*dpdx_1);
    ex = (_e457 * vec4<f32>(_e458.x, _e458.y, _e458.z, 0f)).xyz;
    let _e465 = m_1;
    let _e466 = (*dpdy_1);
    ey = (_e465 * vec4<f32>(_e466.x, _e466.y, _e466.z, 0f)).xyz;
    let _e473 = ex;
    ux = (_e473.xy * 0.5f);
    let _e476 = ey;
    uy = (_e476.xy * 0.5f);
    let _e479 = c_9;
    uv_8 = ((_e479.xy * 0.5f) + vec2(0.5f));
    let _e485 = uv_8[1u];
    uv_8[1u] = (1f - _e485);
    let _e489 = ux[1u];
    ux[1u] = -(_e489);
    let _e493 = uy[1u];
    uy[1u] = -(_e493);
    let _e497 = ux[0u];
    let _e499 = uy[1u];
    let _e502 = ux[1u];
    let _e504 = uy[0u];
    det = ((_e497 * _e499) - (_e502 * _e504));
    let _e507 = det;
    if (abs(_e507) > 0.00000000000001f) {
        let _e511 = ex[2u];
        let _e513 = uy[1u];
        let _e516 = ey[2u];
        let _e518 = ux[1u];
        let _e522 = ey[2u];
        let _e524 = ux[0u];
        let _e527 = ex[2u];
        let _e529 = uy[0u];
        let _e533 = det;
        local_29 = (vec2<f32>(((_e511 * _e513) - (_e516 * _e518)), ((_e522 * _e524) - (_e527 * _e529))) / vec2(_e533));
    } else {
        local_29 = vec2<f32>(0f, 0f);
    }
    let _e536 = local_29;
    slope_1 = _e536;
    let _e537 = radius;
    let _e539 = texel_4;
    let _e541 = size_7;
    let _e543 = (*i_8);
    let _e546 = unnamed_1.cascadeDepths[_e543];
    limit_2 = ((((4f * _e537) * _e539) * _e541) / _e546);
    let _e549 = c_9[2u];
    let _e550 = texel_4;
    let _e552 = (*i_8);
    let _e555 = unnamed_1.cascadeDepths[_e552];
    let _e558 = slope_1;
    let _e560 = size_7;
    let _e562 = limit_2;
    z_1 = ((_e549 - ((0.6f * _e550) / _e555)) - min((length(_e558) / _e560), _e562));
    let _e565 = size_7;
    lo_5 = vec2((0.5f / _e565));
    let _e568 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e568);
    v_10 = 0f;
    let _e570 = entersSurface_u0028_();
    lightEnters_1 = _e570;
    let _e571 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e571);
    let _e573 = uv_8;
    let _e574 = offset_2;
    let _e576 = lo_5;
    let _e577 = hi_5;
    q_4 = clamp((_e573 + _e574), _e576, _e577);
    let _e579 = z_1;
    let _e580 = slope_1;
    let _e581 = offset_2;
    let _e583 = limit_2;
    let _e585 = limit_2;
    plane_1 = (_e579 + clamp(dot(_e580, _e581), -(_e583), _e585));
    let _e588 = (*i_8);
    let _e591 = q_4[0u];
    let _e593 = count_4;
    let _e596 = q_4[1u];
    let _e598 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e588) + _e591) / _e593), _e596), 0f);
    d_11 = _e598.x;
    let _e600 = lightEnters_1;
    if _e600 {
        let _e601 = plane_1;
        let _e602 = d_11;
        let _e604 = (*i_8);
        let _e607 = unnamed_1.cascadeDepths[_e604];
        param_179 = ((_e601 - _e602) * _e607);
        let _e609 = pastOccluder_u0028_f1_u003b((&param_179));
        local_30 = _e609;
    } else {
        let _e610 = plane_1;
        let _e611 = d_11;
        local_30 = step(_e610, _e611);
    }
    let _e613 = local_30;
    let _e614 = v_10;
    v_10 = (_e614 + _e613);
    let _e616 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e616);
    let _e618 = uv_8;
    let _e619 = offset_3;
    let _e621 = lo_5;
    let _e622 = hi_5;
    q_5 = clamp((_e618 + _e619), _e621, _e622);
    let _e624 = z_1;
    let _e625 = slope_1;
    let _e626 = offset_3;
    let _e628 = limit_2;
    let _e630 = limit_2;
    plane_2 = (_e624 + clamp(dot(_e625, _e626), -(_e628), _e630));
    let _e633 = (*i_8);
    let _e636 = q_5[0u];
    let _e638 = count_4;
    let _e641 = q_5[1u];
    let _e643 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e633) + _e636) / _e638), _e641), 0f);
    d_12 = _e643.x;
    let _e645 = lightEnters_1;
    if _e645 {
        let _e646 = plane_2;
        let _e647 = d_12;
        let _e649 = (*i_8);
        let _e652 = unnamed_1.cascadeDepths[_e649];
        param_180 = ((_e646 - _e647) * _e652);
        let _e654 = pastOccluder_u0028_f1_u003b((&param_180));
        local_31 = _e654;
    } else {
        let _e655 = plane_2;
        let _e656 = d_12;
        local_31 = step(_e655, _e656);
    }
    let _e658 = local_31;
    let _e659 = v_10;
    v_10 = (_e659 + _e658);
    let _e661 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e661);
    let _e663 = uv_8;
    let _e664 = offset_4;
    let _e666 = lo_5;
    let _e667 = hi_5;
    q_6 = clamp((_e663 + _e664), _e666, _e667);
    let _e669 = z_1;
    let _e670 = slope_1;
    let _e671 = offset_4;
    let _e673 = limit_2;
    let _e675 = limit_2;
    plane_3 = (_e669 + clamp(dot(_e670, _e671), -(_e673), _e675));
    let _e678 = (*i_8);
    let _e681 = q_6[0u];
    let _e683 = count_4;
    let _e686 = q_6[1u];
    let _e688 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e678) + _e681) / _e683), _e686), 0f);
    d_13 = _e688.x;
    let _e690 = lightEnters_1;
    if _e690 {
        let _e691 = plane_3;
        let _e692 = d_13;
        let _e694 = (*i_8);
        let _e697 = unnamed_1.cascadeDepths[_e694];
        param_181 = ((_e691 - _e692) * _e697);
        let _e699 = pastOccluder_u0028_f1_u003b((&param_181));
        local_32 = _e699;
    } else {
        let _e700 = plane_3;
        let _e701 = d_13;
        local_32 = step(_e700, _e701);
    }
    let _e703 = local_32;
    let _e704 = v_10;
    v_10 = (_e704 + _e703);
    let _e706 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e706);
    let _e708 = uv_8;
    let _e709 = offset_5;
    let _e711 = lo_5;
    let _e712 = hi_5;
    q_7 = clamp((_e708 + _e709), _e711, _e712);
    let _e714 = z_1;
    let _e715 = slope_1;
    let _e716 = offset_5;
    let _e718 = limit_2;
    let _e720 = limit_2;
    plane_4 = (_e714 + clamp(dot(_e715, _e716), -(_e718), _e720));
    let _e723 = (*i_8);
    let _e726 = q_7[0u];
    let _e728 = count_4;
    let _e731 = q_7[1u];
    let _e733 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e723) + _e726) / _e728), _e731), 0f);
    d_14 = _e733.x;
    let _e735 = lightEnters_1;
    if _e735 {
        let _e736 = plane_4;
        let _e737 = d_14;
        let _e739 = (*i_8);
        let _e742 = unnamed_1.cascadeDepths[_e739];
        param_182 = ((_e736 - _e737) * _e742);
        let _e744 = pastOccluder_u0028_f1_u003b((&param_182));
        local_33 = _e744;
    } else {
        let _e745 = plane_4;
        let _e746 = d_14;
        local_33 = step(_e745, _e746);
    }
    let _e748 = local_33;
    let _e749 = v_10;
    v_10 = (_e749 + _e748);
    let _e751 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e751);
    let _e753 = uv_8;
    let _e754 = offset_6;
    let _e756 = lo_5;
    let _e757 = hi_5;
    q_8 = clamp((_e753 + _e754), _e756, _e757);
    let _e759 = z_1;
    let _e760 = slope_1;
    let _e761 = offset_6;
    let _e763 = limit_2;
    let _e765 = limit_2;
    plane_5 = (_e759 + clamp(dot(_e760, _e761), -(_e763), _e765));
    let _e768 = (*i_8);
    let _e771 = q_8[0u];
    let _e773 = count_4;
    let _e776 = q_8[1u];
    let _e778 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e768) + _e771) / _e773), _e776), 0f);
    d_15 = _e778.x;
    let _e780 = lightEnters_1;
    if _e780 {
        let _e781 = plane_5;
        let _e782 = d_15;
        let _e784 = (*i_8);
        let _e787 = unnamed_1.cascadeDepths[_e784];
        param_183 = ((_e781 - _e782) * _e787);
        let _e789 = pastOccluder_u0028_f1_u003b((&param_183));
        local_34 = _e789;
    } else {
        let _e790 = plane_5;
        let _e791 = d_15;
        local_34 = step(_e790, _e791);
    }
    let _e793 = local_34;
    let _e794 = v_10;
    v_10 = (_e794 + _e793);
    let _e796 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e796);
    let _e798 = uv_8;
    let _e799 = offset_7;
    let _e801 = lo_5;
    let _e802 = hi_5;
    q_9 = clamp((_e798 + _e799), _e801, _e802);
    let _e804 = z_1;
    let _e805 = slope_1;
    let _e806 = offset_7;
    let _e808 = limit_2;
    let _e810 = limit_2;
    plane_6 = (_e804 + clamp(dot(_e805, _e806), -(_e808), _e810));
    let _e813 = (*i_8);
    let _e816 = q_9[0u];
    let _e818 = count_4;
    let _e821 = q_9[1u];
    let _e823 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e813) + _e816) / _e818), _e821), 0f);
    d_16 = _e823.x;
    let _e825 = lightEnters_1;
    if _e825 {
        let _e826 = plane_6;
        let _e827 = d_16;
        let _e829 = (*i_8);
        let _e832 = unnamed_1.cascadeDepths[_e829];
        param_184 = ((_e826 - _e827) * _e832);
        let _e834 = pastOccluder_u0028_f1_u003b((&param_184));
        local_35 = _e834;
    } else {
        let _e835 = plane_6;
        let _e836 = d_16;
        local_35 = step(_e835, _e836);
    }
    let _e838 = local_35;
    let _e839 = v_10;
    v_10 = (_e839 + _e838);
    let _e841 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e841);
    let _e843 = uv_8;
    let _e844 = offset_8;
    let _e846 = lo_5;
    let _e847 = hi_5;
    q_10 = clamp((_e843 + _e844), _e846, _e847);
    let _e849 = z_1;
    let _e850 = slope_1;
    let _e851 = offset_8;
    let _e853 = limit_2;
    let _e855 = limit_2;
    plane_7 = (_e849 + clamp(dot(_e850, _e851), -(_e853), _e855));
    let _e858 = (*i_8);
    let _e861 = q_10[0u];
    let _e863 = count_4;
    let _e866 = q_10[1u];
    let _e868 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e858) + _e861) / _e863), _e866), 0f);
    d_17 = _e868.x;
    let _e870 = lightEnters_1;
    if _e870 {
        let _e871 = plane_7;
        let _e872 = d_17;
        let _e874 = (*i_8);
        let _e877 = unnamed_1.cascadeDepths[_e874];
        param_185 = ((_e871 - _e872) * _e877);
        let _e879 = pastOccluder_u0028_f1_u003b((&param_185));
        local_36 = _e879;
    } else {
        let _e880 = plane_7;
        let _e881 = d_17;
        local_36 = step(_e880, _e881);
    }
    let _e883 = local_36;
    let _e884 = v_10;
    v_10 = (_e884 + _e883);
    let _e886 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e886);
    let _e888 = uv_8;
    let _e889 = offset_9;
    let _e891 = lo_5;
    let _e892 = hi_5;
    q_11 = clamp((_e888 + _e889), _e891, _e892);
    let _e894 = z_1;
    let _e895 = slope_1;
    let _e896 = offset_9;
    let _e898 = limit_2;
    let _e900 = limit_2;
    plane_8 = (_e894 + clamp(dot(_e895, _e896), -(_e898), _e900));
    let _e903 = (*i_8);
    let _e906 = q_11[0u];
    let _e908 = count_4;
    let _e911 = q_11[1u];
    let _e913 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e903) + _e906) / _e908), _e911), 0f);
    d_18 = _e913.x;
    let _e915 = lightEnters_1;
    if _e915 {
        let _e916 = plane_8;
        let _e917 = d_18;
        let _e919 = (*i_8);
        let _e922 = unnamed_1.cascadeDepths[_e919];
        param_186 = ((_e916 - _e917) * _e922);
        let _e924 = pastOccluder_u0028_f1_u003b((&param_186));
        local_37 = _e924;
    } else {
        let _e925 = plane_8;
        let _e926 = d_18;
        local_37 = step(_e925, _e926);
    }
    let _e928 = local_37;
    let _e929 = v_10;
    v_10 = (_e929 + _e928);
    let _e931 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e931);
    let _e933 = uv_8;
    let _e934 = offset_10;
    let _e936 = lo_5;
    let _e937 = hi_5;
    q_12 = clamp((_e933 + _e934), _e936, _e937);
    let _e939 = z_1;
    let _e940 = slope_1;
    let _e941 = offset_10;
    let _e943 = limit_2;
    let _e945 = limit_2;
    plane_9 = (_e939 + clamp(dot(_e940, _e941), -(_e943), _e945));
    let _e948 = (*i_8);
    let _e951 = q_12[0u];
    let _e953 = count_4;
    let _e956 = q_12[1u];
    let _e958 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e948) + _e951) / _e953), _e956), 0f);
    d_19 = _e958.x;
    let _e960 = lightEnters_1;
    if _e960 {
        let _e961 = plane_9;
        let _e962 = d_19;
        let _e964 = (*i_8);
        let _e967 = unnamed_1.cascadeDepths[_e964];
        param_187 = ((_e961 - _e962) * _e967);
        let _e969 = pastOccluder_u0028_f1_u003b((&param_187));
        local_38 = _e969;
    } else {
        let _e970 = plane_9;
        let _e971 = d_19;
        local_38 = step(_e970, _e971);
    }
    let _e973 = local_38;
    let _e974 = v_10;
    v_10 = (_e974 + _e973);
    let _e976 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e976);
    let _e978 = uv_8;
    let _e979 = offset_11;
    let _e981 = lo_5;
    let _e982 = hi_5;
    q_13 = clamp((_e978 + _e979), _e981, _e982);
    let _e984 = z_1;
    let _e985 = slope_1;
    let _e986 = offset_11;
    let _e988 = limit_2;
    let _e990 = limit_2;
    plane_10 = (_e984 + clamp(dot(_e985, _e986), -(_e988), _e990));
    let _e993 = (*i_8);
    let _e996 = q_13[0u];
    let _e998 = count_4;
    let _e1001 = q_13[1u];
    let _e1003 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e993) + _e996) / _e998), _e1001), 0f);
    d_20 = _e1003.x;
    let _e1005 = lightEnters_1;
    if _e1005 {
        let _e1006 = plane_10;
        let _e1007 = d_20;
        let _e1009 = (*i_8);
        let _e1012 = unnamed_1.cascadeDepths[_e1009];
        param_188 = ((_e1006 - _e1007) * _e1012);
        let _e1014 = pastOccluder_u0028_f1_u003b((&param_188));
        local_39 = _e1014;
    } else {
        let _e1015 = plane_10;
        let _e1016 = d_20;
        local_39 = step(_e1015, _e1016);
    }
    let _e1018 = local_39;
    let _e1019 = v_10;
    v_10 = (_e1019 + _e1018);
    let _e1021 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1021);
    let _e1023 = uv_8;
    let _e1024 = offset_12;
    let _e1026 = lo_5;
    let _e1027 = hi_5;
    q_14 = clamp((_e1023 + _e1024), _e1026, _e1027);
    let _e1029 = z_1;
    let _e1030 = slope_1;
    let _e1031 = offset_12;
    let _e1033 = limit_2;
    let _e1035 = limit_2;
    plane_11 = (_e1029 + clamp(dot(_e1030, _e1031), -(_e1033), _e1035));
    let _e1038 = (*i_8);
    let _e1041 = q_14[0u];
    let _e1043 = count_4;
    let _e1046 = q_14[1u];
    let _e1048 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1038) + _e1041) / _e1043), _e1046), 0f);
    d_21 = _e1048.x;
    let _e1050 = lightEnters_1;
    if _e1050 {
        let _e1051 = plane_11;
        let _e1052 = d_21;
        let _e1054 = (*i_8);
        let _e1057 = unnamed_1.cascadeDepths[_e1054];
        param_189 = ((_e1051 - _e1052) * _e1057);
        let _e1059 = pastOccluder_u0028_f1_u003b((&param_189));
        local_40 = _e1059;
    } else {
        let _e1060 = plane_11;
        let _e1061 = d_21;
        local_40 = step(_e1060, _e1061);
    }
    let _e1063 = local_40;
    let _e1064 = v_10;
    v_10 = (_e1064 + _e1063);
    let _e1066 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1066);
    let _e1068 = uv_8;
    let _e1069 = offset_13;
    let _e1071 = lo_5;
    let _e1072 = hi_5;
    q_15 = clamp((_e1068 + _e1069), _e1071, _e1072);
    let _e1074 = z_1;
    let _e1075 = slope_1;
    let _e1076 = offset_13;
    let _e1078 = limit_2;
    let _e1080 = limit_2;
    plane_12 = (_e1074 + clamp(dot(_e1075, _e1076), -(_e1078), _e1080));
    let _e1083 = (*i_8);
    let _e1086 = q_15[0u];
    let _e1088 = count_4;
    let _e1091 = q_15[1u];
    let _e1093 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1083) + _e1086) / _e1088), _e1091), 0f);
    d_22 = _e1093.x;
    let _e1095 = lightEnters_1;
    if _e1095 {
        let _e1096 = plane_12;
        let _e1097 = d_22;
        let _e1099 = (*i_8);
        let _e1102 = unnamed_1.cascadeDepths[_e1099];
        param_190 = ((_e1096 - _e1097) * _e1102);
        let _e1104 = pastOccluder_u0028_f1_u003b((&param_190));
        local_41 = _e1104;
    } else {
        let _e1105 = plane_12;
        let _e1106 = d_22;
        local_41 = step(_e1105, _e1106);
    }
    let _e1108 = local_41;
    let _e1109 = v_10;
    v_10 = (_e1109 + _e1108);
    let _e1111 = v_10;
    return (_e1111 / 12f);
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

    let _e347 = (*p_8);
    let _e349 = unnamed.camera;
    let _e353 = unnamed_1.cascadeView;
    depth = dot((_e347 - _e349.xyz), _e353.xyz);
    let _e358 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e358);
    let _e362 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e362;
    i_9 = 0i;
    loop {
        let _e363 = i_9;
        if (_e363 < 4i) {
            let _e365 = i_9;
            let _e366 = count_5;
            if (_e365 >= _e366) {
                break;
            }
            let _e368 = i_9;
            let _e371 = unnamed_1.cascadeSplits[_e368];
            split = _e371;
            let _e372 = depth;
            let _e373 = split;
            if (_e372 <= _e373) {
                let _e375 = i_9;
                param_191 = _e375;
                let _e376 = (*p_8);
                param_192 = _e376;
                let _e377 = (*n_17);
                param_193 = _e377;
                let _e378 = (*dpdx_2);
                param_194 = _e378;
                let _e379 = (*dpdy_2);
                param_195 = _e379;
                let _e380 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
                v_11 = _e380;
                let _e381 = split;
                let _e382 = previous_1;
                let _e386 = unnamed_1.cascadeSettings[0u];
                band = ((_e381 - _e382) * _e386);
                let _e388 = band;
                if (_e388 > 0f) {
                    let _e390 = split;
                    let _e391 = band;
                    let _e393 = split;
                    let _e394 = depth;
                    local_42 = smoothstep((_e390 - _e391), _e393, _e394);
                } else {
                    local_42 = 0f;
                }
                let _e396 = local_42;
                f_7 = _e396;
                let _e397 = f_7;
                if (_e397 > 0f) {
                    let _e399 = v_11;
                    let _e400 = i_9;
                    let _e402 = count_5;
                    if ((_e400 + 1i) < _e402) {
                        let _e404 = i_9;
                        param_196 = (_e404 + 1i);
                        let _e406 = (*p_8);
                        param_197 = _e406;
                        let _e407 = (*n_17);
                        param_198 = _e407;
                        let _e408 = (*dpdx_2);
                        param_199 = _e408;
                        let _e409 = (*dpdy_2);
                        param_200 = _e409;
                        let _e410 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
                        local_43 = _e410;
                    } else {
                        local_43 = 1f;
                    }
                    let _e411 = local_43;
                    let _e412 = f_7;
                    v_11 = mix(_e399, _e411, _e412);
                }
                let _e414 = v_11;
                return _e414;
            }
            let _e415 = split;
            previous_1 = _e415;
            continue;
        } else {
            break;
        }
        continuing {
            let _e416 = i_9;
            i_9 = (_e416 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_23: f32;
    var local_44: f32;
    var param_201: f32;

    let _e329 = (*uv_9);
    let _e330 = textureSample(shadowMapTexture, shadowMapSampler, _e329);
    d_23 = _e330.x;
    let _e332 = entersSurface_u0028_();
    if _e332 {
        let _e333 = (*z_2);
        let _e334 = d_23;
        let _e336 = (*range_1);
        param_201 = ((_e333 - _e334) * _e336);
        let _e338 = pastOccluder_u0028_f1_u003b((&param_201));
        local_44 = _e338;
    } else {
        let _e339 = (*z_2);
        let _e340 = d_23;
        local_44 = step(_e339, _e340);
    }
    let _e342 = local_44;
    return _e342;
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
    var phi_670_: bool;
    var phi_677_: bool;

    let _e347 = (*p_9);
    let _e349 = (*p_9);
    edge_4 = min(_e347.xy, (vec2(1f) - _e349.xy));
    let _e355 = edge_4[0u];
    let _e357 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e355, _e357));
    let _e360 = fade_1;
    let _e361 = (_e360 == 0f);
    phi_670_ = _e361;
    if !(_e361) {
        let _e364 = (*p_9)[2u];
        phi_670_ = (_e364 < 0f);
    }
    let _e367 = phi_670_;
    phi_677_ = _e367;
    if !(_e367) {
        let _e370 = (*p_9)[2u];
        phi_677_ = (_e370 > 1f);
    }
    let _e373 = phi_677_;
    if _e373 {
        return 1f;
    }
    let _e374 = textureDimensions(shadowMapTexture, 0i);
    d_24 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e374)));
    let _e380 = (*p_9)[2u];
    z_3 = (_e380 - 0.00024f);
    range_2 = 0f;
    let _e385 = unnamed.drawLightProjection[0][2u];
    let _e389 = unnamed.drawLightProjection[1][2u];
    let _e393 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e385, _e389, _e393)), 0.000001f));
    let _e398 = z_3;
    param_202 = _e398;
    let _e399 = (*p_9);
    param_203 = _e399.xy;
    let _e401 = range_2;
    param_204 = _e401;
    let _e402 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_202), (&param_203), (&param_204));
    v_12 = _e402;
    let _e403 = d_24;
    a_5 = (_e403 * vec2<f32>(0.53f, 1.23f));
    let _e405 = d_24;
    b_4 = (_e405 * vec2<f32>(1.23f, -0.53f));
    let _e407 = (*p_9);
    let _e409 = a_5;
    let _e411 = z_3;
    param_205 = _e411;
    param_206 = (_e407.xy + _e409);
    let _e412 = range_2;
    param_207 = _e412;
    let _e413 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_205), (&param_206), (&param_207));
    let _e414 = (*p_9);
    let _e416 = a_5;
    let _e418 = z_3;
    param_208 = _e418;
    param_209 = (_e414.xy - _e416);
    let _e419 = range_2;
    param_210 = _e419;
    let _e420 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_208), (&param_209), (&param_210));
    let _e422 = v_12;
    v_12 = (_e422 + (_e413 + _e420));
    let _e424 = (*p_9);
    let _e426 = b_4;
    let _e428 = z_3;
    param_211 = _e428;
    param_212 = (_e424.xy + _e426);
    let _e429 = range_2;
    param_213 = _e429;
    let _e430 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_211), (&param_212), (&param_213));
    let _e431 = (*p_9);
    let _e433 = b_4;
    let _e435 = z_3;
    param_214 = _e435;
    param_215 = (_e431.xy - _e433);
    let _e436 = range_2;
    param_216 = _e436;
    let _e437 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_214), (&param_215), (&param_216));
    let _e439 = v_12;
    v_12 = (_e439 + (_e430 + _e437));
    let _e441 = v_12;
    let _e443 = fade_1;
    return mix(1f, (_e441 * 0.2f), _e443);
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
    var phi_2528_: bool;
    var phi_2567_: bool;
    var phi_2578_: bool;

    phi_2528_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e345 = unnamed_1.smokeMap[3i][2u];
        phi_2528_ = (_e345 < 0.5f);
    }
    let _e348 = phi_2528_;
    if _e348 {
        return 1f;
    }
    let _e351 = unnamed_1.smokeMap[2i];
    let _e352 = (*p_10);
    at_10 = dot(_e351, vec4<f32>(_e352.x, _e352.y, _e352.z, 1f));
    let _e360 = unnamed_1.smokeMap[0i];
    let _e361 = (*p_10);
    let _e369 = unnamed_1.smokeMap[1i];
    let _e370 = (*p_10);
    uv_10 = vec2<f32>(dot(_e360, vec4<f32>(_e361.x, _e361.y, _e361.z, 1f)), dot(_e369, vec4<f32>(_e370.x, _e370.y, _e370.z, 1f)));
    let _e377 = at_10;
    let _e378 = (_e377 <= 0f);
    phi_2567_ = _e378;
    if !(_e378) {
        let _e380 = uv_10;
        phi_2567_ = any((_e380 < vec2<f32>(0f, 0f)));
    }
    let _e384 = phi_2567_;
    phi_2578_ = _e384;
    if !(_e384) {
        let _e386 = uv_10;
        let _e390 = unnamed_1.smokeMap[3i][1u];
        phi_2578_ = any((_e386 >= vec2((_e390 - 1f))));
    }
    let _e396 = phi_2578_;
    if _e396 {
        return 1f;
    }
    let _e397 = uv_10;
    a_6 = vec2<i32>(_e397);
    side_3 = vec2<i32>(2i, 1i);
    let _e402 = unnamed_1.smokeMap[3i][0u];
    let _e405 = a_6;
    let _e406 = side_3;
    corner_1 = (vec2<i32>(i32(_e402), 0i) + (_e405 * _e406));
    let _e409 = uv_10;
    let _e410 = a_6;
    f_8 = (_e409 - vec2<f32>(_e410));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_18 = 0i;
    loop {
        let _e413 = n_18;
        if (_e413 < 4i) {
            let _e415 = n_18;
            let _e417 = n_18;
            smokeStep_1 = vec2<i32>((_e415 & 1i), (_e417 >> u32(1i)));
            let _e421 = corner_1;
            let _e422 = smokeStep_1;
            let _e423 = side_3;
            texel_5 = (_e421 + (_e422 * _e423));
            let _e427 = smokeStep_1[0u];
            if (_e427 == 1i) {
                let _e430 = f_8[0u];
                local_45 = _e430;
            } else {
                let _e432 = f_8[0u];
                local_45 = (1f - _e432);
            }
            let _e434 = local_45;
            let _e436 = smokeStep_1[1u];
            if (_e436 == 1i) {
                let _e439 = f_8[1u];
                local_46 = _e439;
            } else {
                let _e441 = f_8[1u];
                local_46 = (1f - _e441);
            }
            let _e443 = local_46;
            share_2 = (_e434 * _e443);
            let _e445 = share_2;
            let _e446 = texel_5;
            let _e447 = textureLoad(localLightDataTexture, _e446, 0i);
            let _e449 = smokeNear_2;
            smokeNear_2 = (_e449 + (_e447 * _e445));
            let _e451 = share_2;
            let _e452 = texel_5;
            let _e454 = textureLoad(localLightDataTexture, (_e452 + vec2<i32>(1i, 0i)), 0i);
            let _e456 = smokeFar_2;
            smokeFar_2 = (_e456 + (_e454 * _e451));
            continue;
        } else {
            break;
        }
        continuing {
            let _e458 = n_18;
            n_18 = (_e458 + 1i);
        }
    }
    let _e460 = smokeNear_2;
    param_217 = _e460;
    let _e461 = smokeFar_2;
    param_218 = _e461;
    let _e462 = at_10;
    param_219 = _e462;
    let _e463 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_217), (&param_218), (&param_219));
    return _e463;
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
    var phi_2264_: bool;
    var phi_2271_: bool;
    var phi_2278_: bool;

    phi_2264_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e339 = (*layer_4)[1u];
        phi_2264_ = (_e339 <= 0f);
    }
    let _e342 = phi_2264_;
    phi_2271_ = _e342;
    if !(_e342) {
        let _e345 = (*map)[3u];
        phi_2271_ = (_e345 <= 0f);
    }
    let _e348 = phi_2271_;
    phi_2278_ = _e348;
    if !(_e348) {
        let _e351 = (*l_6)[1u];
        phi_2278_ = (_e351 <= 0.01f);
    }
    let _e354 = phi_2278_;
    if _e354 {
        return 1f;
    }
    let _e356 = (*p_11)[1u];
    let _e358 = (*layer_4)[0u];
    let _e361 = (*layer_4)[1u];
    h_7 = max(((_e356 - _e358) / _e361), 0f);
    let _e364 = h_7;
    if (_e364 >= 1f) {
        return 1f;
    }
    let _e366 = (*p_11);
    let _e368 = (*l_6);
    let _e371 = (*layer_4)[0u];
    let _e373 = (*p_11)[1u];
    let _e376 = (*l_6)[1u];
    let _e380 = (*layer_4);
    let _e384 = (*map)[0u];
    at_11 = ((((_e366.xz + (_e368.xz * ((_e371 - _e373) / _e376))) - _e380.zw) * _e384) - vec2(0.5f));
    let _e388 = at_11;
    side_4 = abs(((_e388 / vec2(127.5f)) - vec2(1f)));
    let _e395 = side_4[0u];
    let _e397 = side_4[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e395, _e397)));
    let _e402 = (*map)[2u];
    light_8 = _e402;
    let _e403 = inside_5;
    if (_e403 > 0f) {
        let _e405 = at_11;
        let _e408 = (*map)[1u];
        texel_6 = (vec2<i32>(_e405) + vec2<i32>(i32(_e408), 0i));
        let _e412 = at_11;
        f_9 = fract(_e412);
        let _e414 = texel_6;
        let _e415 = textureLoad(localLightDataTexture, _e414, 0i);
        let _e416 = texel_6;
        let _e418 = textureLoad(localLightDataTexture, (_e416 + vec2<i32>(1i, 0i)), 0i);
        let _e420 = f_9[0u];
        let _e423 = texel_6;
        let _e425 = textureLoad(localLightDataTexture, (_e423 + vec2<i32>(0i, 1i)), 0i);
        let _e426 = texel_6;
        let _e428 = textureLoad(localLightDataTexture, (_e426 + vec2<i32>(1i, 1i)), 0i);
        let _e430 = f_9[0u];
        let _e434 = f_9[1u];
        depth_1 = mix(mix(_e415, _e418, vec4(_e420)), mix(_e425, _e428, vec4(_e430)), vec4(_e434));
        let _e437 = h_7;
        part_1 = i32((4f * _e437));
        let _e440 = light_8;
        let _e441 = part_1;
        let _e443 = depth_1[_e441];
        let _e444 = part_1;
        if (_e444 < 3i) {
            let _e446 = part_1;
            let _e449 = depth_1[(_e446 + 1i)];
            local_47 = _e449;
        } else {
            local_47 = 0f;
        }
        let _e450 = local_47;
        let _e451 = h_7;
        let _e457 = inside_5;
        light_8 = mix(_e440, exp(-(mix(_e443, _e450, fract((4f * _e451))))), _e457);
    }
    let _e459 = light_8;
    let _e461 = (*map)[3u];
    return mix(1f, _e459, _e461);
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
    var phi_2960_: bool;

    let _e364 = unnamed.sun;
    param_220 = _e364.xyz;
    param_221 = vec3<f32>(0f, 0f, 0f);
    let _e366 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_220), (&param_221));
    l_7 = _e366;
    let _e367 = world_1;
    param_222 = _e367;
    let _e368 = l_7;
    param_223 = _e368;
    let _e370 = unnamed_1.cloudLayer;
    param_224 = _e370;
    let _e372 = unnamed_1.cloudMap;
    param_225 = _e372;
    let _e373 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_222), (&param_223), (&param_224), (&param_225));
    clouds = _e373;
    let _e374 = world_1;
    let _e375 = smokeBall;
    let _e379 = smokeBall[3u];
    let _e380 = l_7;
    param_226 = ((_e374 + _e375.xyz) + (_e380 * _e379));
    let _e383 = smokeSun_u0028_vf3_u003b((&param_226));
    let _e384 = clouds;
    clouds = (_e384 * _e383);
    phi_2960_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e389 = unnamed_1.cascadeView[3u];
        phi_2960_ = (_e389 < 0.5f);
    }
    let _e392 = phi_2960_;
    if _e392 {
        let _e393 = entersSurface_u0028_();
        if _e393 {
            let _e395 = unnamed.drawLightProjection;
            let _e396 = world_1;
            let _e397 = shadowOffset;
            let _e398 = (_e396 + _e397);
            param_227 = (((_e395 * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e407 = visibility_u0028_vf3_u003b((&param_227));
            let _e408 = clouds;
            return (_e407 * _e408);
        }
        let _e410 = (*through);
        if (_e410 > 0f) {
            let _e412 = shadowCoord_1;
            let _e414 = unnamed.drawLightProjection;
            let _e415 = l_7;
            let _e416 = (*through);
            let _e417 = (_e415 * _e416);
            param_228 = (_e412 + ((_e414 * vec4<f32>(_e417.x, _e417.y, _e417.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e426 = visibility_u0028_vf3_u003b((&param_228));
            let _e427 = clouds;
            return (_e426 * _e427);
        }
        let _e429 = shadowCoord_1;
        param_229 = _e429;
        let _e430 = visibility_u0028_vf3_u003b((&param_229));
        let _e431 = clouds;
        return (_e430 * _e431);
    }
    let _e433 = (*n_19);
    let _e434 = l_7;
    if (dot(_e433, _e434) < 0f) {
        let _e437 = (*n_19);
        local_48 = -(_e437);
    } else {
        let _e439 = (*n_19);
        local_48 = _e439;
    }
    let _e440 = local_48;
    b_5 = _e440;
    let _e441 = entersSurface_u0028_();
    lightEnters_2 = _e441;
    let _e442 = lightEnters_2;
    if _e442 {
        let _e443 = world_1;
        let _e444 = shadowOffset;
        param_230 = (_e443 + _e444);
        let _e446 = l_7;
        param_231 = _e446;
        let _e447 = (*dpdx_3);
        param_232 = _e447;
        let _e448 = (*dpdy_3);
        param_233 = _e448;
        let _e449 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_230), (&param_231), (&param_232), (&param_233));
        let _e450 = clouds;
        return (_e449 * _e450);
    }
    let _e452 = (*through);
    if (_e452 > 0f) {
        let _e454 = world_1;
        let _e455 = l_7;
        let _e456 = (*through);
        param_234 = (_e454 + (_e455 * _e456));
        let _e459 = b_5;
        param_235 = _e459;
        let _e460 = (*dpdx_3);
        param_236 = _e460;
        let _e461 = (*dpdy_3);
        param_237 = _e461;
        let _e462 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_234), (&param_235), (&param_236), (&param_237));
        let _e463 = clouds;
        return (_e462 * _e463);
    }
    let _e465 = world_1;
    param_238 = _e465;
    let _e466 = b_5;
    param_239 = _e466;
    let _e467 = (*dpdx_3);
    param_240 = _e467;
    let _e468 = (*dpdy_3);
    param_241 = _e468;
    let _e469 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_238), (&param_239), (&param_240), (&param_241));
    mapped = _e469;
    let _e470 = mapped;
    if (_e470 > 0f) {
        let _e472 = mapped;
        let _e473 = world_1;
        param_242 = _e473;
        let _e474 = b_5;
        param_243 = _e474;
        let _e475 = l_7;
        param_244 = _e475;
        let _e476 = (*dpdx_3);
        param_245 = _e476;
        let _e477 = (*dpdy_3);
        param_246 = _e477;
        let _e478 = (*depthSlope_1);
        param_247 = _e478;
        let _e479 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
        let _e481 = clouds;
        local_49 = ((_e472 * _e479) * _e481);
    } else {
        local_49 = 0f;
    }
    let _e483 = local_49;
    return _e483;
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e325 = (*p_12);
    a_7 = fract((_e325.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e329 = a_7;
    let _e330 = a_7;
    let _e335 = a_7;
    a_7 = (_e335 + vec3(dot(_e329, (_e330.yzx + vec3(33.33f)))));
    let _e339 = a_7[0u];
    let _e341 = a_7[1u];
    let _e344 = a_7[2u];
    return fract(((_e339 + _e341) * _e344));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_248: vec2<f32>;
    var center_2: vec2<f32>;
    var param_249: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_50: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e339 = layer_5;
        if (_e339 < 2i) {
            let _e341 = (*xz);
            let _e343 = layer_5;
            let _e346 = layer_5;
            p_13 = ((_e341 * 3.1f) + vec2<f32>((f32(_e343) * 17.3f), (f32(_e346) * 7.9f)));
            let _e351 = p_13;
            cell_3 = floor(_e351);
            let _e353 = cell_3;
            let _e354 = layer_5;
            param_248 = (_e353 + vec2((f32(_e354) * 31f)));
            let _e359 = hash21_u0028_vf2_u003b((&param_248));
            seed = _e359;
            let _e360 = cell_3;
            let _e363 = seed;
            let _e364 = cell_3;
            param_249 = (_e364 + vec2(5.7f));
            let _e367 = hash21_u0028_vf2_u003b((&param_249));
            center_2 = ((_e360 + vec2(0.25f)) + (vec2<f32>(_e363, _e367) * 0.5f));
            let _e371 = (*time);
            let _e373 = seed;
            age = fract(((_e371 * 1.1f) + (_e373 * 7.3f)));
            let _e377 = p_13;
            let _e378 = center_2;
            d_25 = (_e377 - _e378);
            let _e380 = d_25;
            r_4 = length(_e380);
            let _e382 = r_4;
            let _e383 = age;
            ring = (_e382 - (_e383 * 0.45f));
            let _e386 = ring;
            let _e389 = ring;
            let _e391 = ring;
            let _e396 = age;
            wave = ((sin((_e386 * 42f)) * exp(((-(_e389) * _e391) * 160f))) * (1f - _e396));
            let _e399 = r_4;
            if (_e399 > 0.0001f) {
                let _e401 = d_25;
                let _e402 = r_4;
                let _e405 = wave;
                local_50 = ((_e401 / vec2(_e402)) * _e405);
            } else {
                local_50 = vec2<f32>(0f, 0f);
            }
            let _e407 = local_50;
            let _e408 = slope_2;
            slope_2 = (_e408 + _e407);
            continue;
        } else {
            break;
        }
        continuing {
            let _e410 = layer_5;
            layer_5 = (_e410 + 1i);
        }
    }
    let _e412 = slope_2;
    return (_e412 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_10: vec2<f32>;
    var param_250: vec2<f32>;
    var param_251: vec2<f32>;
    var param_252: vec2<f32>;
    var param_253: vec2<f32>;

    let _e330 = (*p_14);
    q_16 = floor(_e330);
    let _e332 = (*p_14);
    f_10 = fract(_e332);
    let _e334 = f_10;
    let _e335 = f_10;
    let _e337 = f_10;
    f_10 = ((_e334 * _e335) * (vec2(3f) - (_e337 * 2f)));
    let _e342 = q_16;
    param_250 = _e342;
    let _e343 = hash21_u0028_vf2_u003b((&param_250));
    let _e344 = q_16;
    param_251 = (_e344 + vec2<f32>(1f, 0f));
    let _e346 = hash21_u0028_vf2_u003b((&param_251));
    let _e348 = f_10[0u];
    let _e350 = q_16;
    param_252 = (_e350 + vec2<f32>(0f, 1f));
    let _e352 = hash21_u0028_vf2_u003b((&param_252));
    let _e353 = q_16;
    param_253 = (_e353 + vec2<f32>(1f, 1f));
    let _e355 = hash21_u0028_vf2_u003b((&param_253));
    let _e357 = f_10[0u];
    let _e360 = f_10[1u];
    return mix(mix(_e343, _e346, _e348), mix(_e352, _e355, _e357), _e360);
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
    var local_51: vec2<f32>;
    var param_264: vec2<f32>;
    var param_265: f32;
    var level_2: f32;
    var lying: f32;
    var param_266: vec2<f32>;

    let _e357 = world_1;
    param_254 = _e357;
    let _e358 = shelterCover_u0028_vf3_u003b((&param_254));
    boxes = _e358;
    let _e359 = boxes;
    let _e360 = world_1;
    param_255 = _e360;
    let _e361 = (*geometric);
    param_256 = _e361;
    param_257 = 0i;
    let _e362 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_255), (&param_256), (&param_257));
    cover_2 = max(_e359, _e362);
    let _e367 = unnamed_1.weatherData[0i][0u];
    let _e371 = unnamed_1.weatherData[1i][0u];
    let _e372 = cover_2;
    wet = mix(_e367, _e371, _e372);
    snow = 0f;
    let _e377 = unnamed_1.weatherData[0i][2u];
    let _e381 = unnamed_1.weatherData[1i][1u];
    if ((_e377 + _e381) > 0f) {
        let _e387 = unnamed_1.weatherData[0i][2u];
        let _e391 = unnamed_1.weatherData[1i][1u];
        let _e392 = boxes;
        let _e393 = world_1;
        param_258 = _e393;
        let _e394 = (*geometric);
        param_259 = _e394;
        param_260 = 1i;
        let _e395 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_258), (&param_259), (&param_260));
        snow = mix(_e387, _e391, max(_e392, _e395));
    }
    let _e401 = unnamed_1.weatherData[0i][1u];
    let _e402 = cover_2;
    puddles = (_e401 * (1f - _e402));
    let _e408 = unnamed_1.weatherData[20i][3u];
    let _e409 = cover_2;
    rings = (_e408 * (1f - _e409));
    let _e413 = (*geometric)[1u];
    up = clamp(_e413, 0f, 1f);
    let _e415 = world_1;
    let _e420 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e415.xz / vec2(max(_e420, 0.001f)));
    let _e424 = xz_1;
    param_261 = _e424;
    let _e425 = noise2_u0028_vf2_u003b((&param_261));
    let _e427 = xz_1;
    param_262 = ((_e427 * 2.7f) + vec2(3.1f));
    let _e431 = noise2_u0028_vf2_u003b((&param_262));
    let _e434 = xz_1;
    param_263 = ((_e434 * 7.3f) + vec2(1.7f));
    let _e438 = noise2_u0028_vf2_u003b((&param_263));
    pattern = (((0.62f * _e425) + (0.26f * _e431)) + (0.12f * _e438));
    let _e441 = wet;
    if (_e441 > 0f) {
        let _e443 = wet;
        let _e444 = up;
        let _e448 = pattern;
        w_2 = ((_e443 * (0.45f + (0.55f * _e444))) * (0.85f + (0.3f * _e448)));
        let _e452 = w_2;
        w_2 = clamp(_e452, 0f, 1f);
        let _e454 = w_2;
        let _e456 = (*metallic_4);
        let _e460 = (*base_7);
        (*base_7) = (_e460 * (1f - ((0.5f * _e454) * (1f - _e456))));
        let _e462 = (*roughness_10);
        let _e463 = (*roughness_10);
        let _e465 = w_2;
        (*roughness_10) = mix(_e462, min(_e463, 0.12f), _e465);
    }
    let _e467 = puddles;
    let _e469 = up;
    if ((_e467 > 0f) && (_e469 > 0.9f)) {
        let _e472 = puddles;
        let _e475 = puddles;
        let _e478 = pattern;
        let _e481 = up;
        water = (smoothstep(((1f - _e472) - 0.04f), ((1f - _e475) + 0.04f), (1f - _e478)) * smoothstep(0.9f, 0.97f, _e481));
        let _e484 = water;
        let _e486 = (*metallic_4);
        let _e490 = (*base_7);
        (*base_7) = (_e490 * (1f - ((0.35f * _e484) * (1f - _e486))));
        let _e492 = (*metallic_4);
        let _e493 = water;
        (*metallic_4) = mix(_e492, 0f, _e493);
        let _e495 = (*roughness_10);
        let _e496 = water;
        (*roughness_10) = mix(_e495, 0.02f, _e496);
        let _e498 = (*ao_2);
        let _e499 = water;
        (*ao_2) = mix(_e498, 1f, _e499);
        let _e501 = rings;
        if (_e501 > 0f) {
            let _e503 = rings;
            let _e504 = world_1;
            param_264 = _e504.xz;
            let _e508 = unnamed.camera[3u];
            param_265 = _e508;
            let _e509 = ripples_u0028_vf2_u003b_f1_u003b((&param_264), (&param_265));
            local_51 = (_e509 * _e503);
        } else {
            local_51 = vec2<f32>(0f, 0f);
        }
        let _e511 = local_51;
        slope_3 = _e511;
        let _e512 = (*n_20);
        let _e514 = slope_3[0u];
        let _e517 = slope_3[1u];
        let _e521 = water;
        (*n_20) = normalize(mix(_e512, normalize(vec3<f32>(-(_e514), 1f, -(_e517))), vec3(_e521)));
    }
    let _e525 = snow;
    if (_e525 > 0f) {
        let _e527 = up;
        level_2 = smoothstep(0.35f, 0.8f, _e527);
        let _e529 = level_2;
        let _e530 = snow;
        let _e533 = snow;
        let _e536 = pattern;
        let _e539 = world_1;
        param_266 = (_e539.xz * 9.1f);
        let _e542 = noise2_u0028_vf2_u003b((&param_266));
        lying = (_e529 * smoothstep(((1f - _e530) - 0.1f), ((1f - _e533) + 0.1f), ((1f - (0.5f * _e536)) - (0.5f * _e542))));
        let _e547 = lying;
        snowCover = _e547;
        let _e548 = (*base_7);
        let _e549 = lying;
        (*base_7) = mix(_e548, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e549));
        let _e552 = (*metallic_4);
        let _e553 = lying;
        (*metallic_4) = mix(_e552, 0f, _e553);
        let _e555 = (*roughness_10);
        let _e556 = lying;
        (*roughness_10) = mix(_e555, 0.7f, _e556);
        let _e558 = (*ao_2);
        let _e559 = lying;
        (*ao_2) = mix(_e558, 1f, _e559);
        let _e561 = (*n_20);
        let _e562 = (*geometric);
        let _e563 = lying;
        (*n_20) = normalize(mix(_e561, _e562, vec3(_e563)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;

    let _e330 = coord_1;
    let _e332 = dpdx(_e330.xy);
    uvX = _e332;
    let _e333 = coord_1;
    let _e335 = dpdy(_e333.xy);
    uvY = _e335;
    let _e337 = uvX[0u];
    let _e339 = uvY[1u];
    let _e342 = uvX[1u];
    let _e344 = uvY[0u];
    det_1 = ((_e337 * _e339) - (_e342 * _e344));
    let _e347 = (*dpdy_4);
    let _e349 = uvX[0u];
    let _e351 = (*dpdx_4);
    let _e353 = uvY[0u];
    let _e356 = det_1;
    param_267 = (((_e347 * _e349) - (_e351 * _e353)) * select(1f, -1f, (_e356 < 0f)));
    param_268 = vec3<f32>(0f, 1f, 0f);
    let _e360 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
    return _e360;
}

fn backFace_u0028_() -> bool {
    let _e323 = gl_FrontFacing_1;
    let _e325 = mapRegion_1[3u];
    return (_e323 == ((i32(_e325) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_52: vec2<f32>;

    let _e326 = mapRegion_1[1u];
    let _e328 = (*bit);
    if ((i32(_e326) & _e328) != 0i) {
        let _e331 = coord_1;
        local_52 = _e331.zw;
    } else {
        let _e333 = coord_1;
        local_52 = _e333.xy;
    }
    let _e335 = local_52;
    return _e335;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e325 = mapRegion_1[0u];
    let _e327 = (*bit_1);
    return ((i32(_e325) & _e327) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_269: i32;
    var param_270: i32;
    var flags: i32;
    var mode: i32;
    var phi_488_: bool;
    var phi_502_: bool;

    let _e329 = unnamed.baseFactor;
    let _e330 = albedo_1;
    base_8 = (_e329 * _e330);
    param_269 = 1i;
    let _e332 = hasMap_u0028_i1_u003b((&param_269));
    if _e332 {
        param_270 = 1i;
        let _e333 = mapUV_u0028_i1_u003b((&param_270));
        let _e334 = textureSample(baseMapTexture, baseMapSampler, _e333);
        let _e335 = base_8;
        base_8 = (_e335 * _e334);
    }
    let _e338 = mapRegion_1[3u];
    flags = i32(_e338);
    let _e340 = flags;
    mode = (_e340 & 3i);
    let _e342 = flags;
    let _e344 = ((_e342 & 4i) == 0i);
    phi_488_ = _e344;
    if _e344 {
        let _e345 = backFace_u0028_();
        phi_488_ = _e345;
    }
    let _e347 = phi_488_;
    if _e347 {
        discard;
    }
    let _e348 = mode;
    let _e349 = (_e348 == 1i);
    phi_502_ = _e349;
    if _e349 {
        let _e351 = base_8[3u];
        let _e353 = mapRegion_1[2u];
        phi_502_ = (_e351 < _e353);
    }
    let _e356 = phi_502_;
    if _e356 {
        discard;
    }
    let _e357 = mode;
    if (_e357 != 2i) {
        base_8[3u] = 1f;
    }
    let _e360 = base_8;
    return _e360;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_21: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_271: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_53: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;

    let _e340 = world_1;
    let _e341 = dpdx(_e340);
    dx = _e341;
    let _e342 = world_1;
    let _e343 = dpdy(_e342);
    dy = _e343;
    param_271 = 2i;
    let _e344 = mapUV_u0028_i1_u003b((&param_271));
    normalUV = _e344;
    let _e345 = normalUV;
    let _e346 = dpdx(_e345);
    uvX_1 = _e346;
    let _e347 = normalUV;
    let _e348 = dpdy(_e347);
    uvY_1 = _e348;
    let _e350 = uvX_1[0u];
    let _e352 = uvY_1[1u];
    let _e355 = uvX_1[1u];
    let _e357 = uvY_1[0u];
    det_2 = ((_e350 * _e352) - (_e355 * _e357));
    let _e360 = det_2;
    let _e361 = det_2;
    let _e363 = uvX_1;
    let _e364 = uvX_1;
    let _e367 = uvY_1;
    let _e368 = uvY_1;
    if ((_e360 * _e361) <= ((0.0000000001f * dot(_e363, _e364)) * dot(_e367, _e368))) {
        let _e372 = (*n_21);
        return _e372;
    }
    let _e373 = dx;
    let _e375 = uvY_1[1u];
    let _e377 = dy;
    let _e379 = uvX_1[1u];
    let _e382 = det_2;
    du = (((_e373 * _e375) - (_e377 * _e379)) * sign(_e382));
    let _e385 = dy;
    let _e387 = uvX_1[0u];
    let _e389 = dx;
    let _e391 = uvY_1[0u];
    let _e394 = det_2;
    dv = (((_e385 * _e387) - (_e389 * _e391)) * sign(_e394));
    let _e397 = du;
    let _e398 = (*n_21);
    let _e399 = (*n_21);
    let _e400 = du;
    tangent = (_e397 - (_e398 * dot(_e399, _e400)));
    let _e404 = tangent;
    let _e405 = tangent;
    let _e407 = du;
    let _e408 = du;
    if (dot(_e404, _e405) <= (0.0000000001f * dot(_e407, _e408))) {
        let _e412 = (*n_21);
        return _e412;
    }
    let _e413 = tangent;
    tangent = normalize(_e413);
    let _e415 = (*n_21);
    let _e416 = tangent;
    bitangent = cross(_e415, _e416);
    let _e418 = bitangent;
    let _e419 = dv;
    handedness = dot(_e418, _e419);
    let _e421 = handedness;
    let _e422 = handedness;
    let _e424 = dv;
    let _e425 = dv;
    if ((_e421 * _e422) <= (0.0000000001f * dot(_e424, _e425))) {
        let _e429 = (*n_21);
        return _e429;
    }
    let _e430 = (*sampleRGB);
    local_53 = ((_e430 * 2f) - vec3(1f));
    let _e436 = unnamed.emissionNormal[3u];
    let _e437 = local_53;
    let _e439 = (_e437.xy * _e436);
    local_53[0u] = _e439.x;
    local_53[1u] = _e439.y;
    let _e444 = tangent;
    let _e446 = local_53[0u];
    let _e448 = bitangent;
    let _e449 = handedness;
    let _e453 = local_53[1u];
    let _e456 = (*n_21);
    let _e458 = local_53[2u];
    param_272 = (((_e444 * _e446) + ((_e448 * sign(_e449)) * _e453)) + (_e456 * _e458));
    let _e461 = (*n_21);
    param_273 = _e461;
    let _e462 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    return _e462;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_22: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_276: i32;
    var encoded: vec3<f32>;
    var param_277: i32;
    var xy: vec2<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: i32;
    var param_281: i32;
    var param_282: i32;
    var param_283: i32;
    var param_284: i32;
    var param_285: i32;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_54: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_11: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: f32;
    var param_295: f32;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var transmittedFraction: f32;
    var local_55: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var l_8: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var local_56: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var local_57: f32;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec2<f32>;
    var param_314: f32;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: f32;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: f32;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: f32;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: f32;
    var param_334: f32;
    var param_335: f32;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var first_3: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_58: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_339: i32;
    var entry_1: vec2<f32>;
    var local_59: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_340: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_341: i32;
    var intensity_1: vec4<f32>;
    var param_342: i32;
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
    var param_343: i32;
    var param_344: i32;
    var param_345: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_346: i32;
    var settings_1: vec4<f32>;
    var param_347: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_348: f32;
    var param_349: bool;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: f32;
    var param_353: f32;
    var local_60: f32;
    var param_354: i32;
    var param_355: i32;
    var param_356: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_360: f32;
    var param_361: f32;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: f32;
    var param_365: f32;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_373: vec3<f32>;
    var param_374: f32;
    var param_375: f32;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: f32;
    var param_382: f32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: f32;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: f32;
    var param_393: f32;
    var param_394: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_61: f32;
    var reflection_2: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: f32;
    var param_400: f32;
    var param_401: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: f32;
    var param_406: f32;
    var param_407: f32;
    var param_408: vec3<f32>;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: f32;
    var param_414: vec3<f32>;
    var view_1: i32;
    var param_415: i32;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: f32;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var param_422: f32;
    var radiance: vec3<f32>;
    var param_423: vec3<f32>;
    var fresnelLoss: f32;
    var param_424: vec3<f32>;
    var param_425: vec3<f32>;
    var param_426: f32;
    var param_427: vec3<f32>;
    var phi_8704_: bool;
    var phi_8781_: bool;
    var phi_8891_: bool;
    var phi_8899_: bool;
    var phi_8911_: bool;
    var phi_8926_: bool;
    var phi_9413_: bool;

    let _e567 = unnamed.emissionNormal;
    emission = _e567.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e569 = surfaceNormal_1;
    param_274 = _e569;
    param_275 = vec3<f32>(0f, 1f, 0f);
    let _e570 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    n_22 = _e570;
    let _e571 = world_1;
    let _e572 = dpdx(_e571);
    dpdx_5 = _e572;
    let _e573 = world_1;
    let _e574 = dpdy(_e573);
    dpdy_5 = _e574;
    let _e576 = gl_FragCoord_1[2u];
    let _e577 = dpdx(_e576);
    let _e579 = gl_FragCoord_1[2u];
    let _e580 = dpdy(_e579);
    depthSlope_2 = vec2<f32>(_e577, _e580);
    param_276 = 2i;
    let _e582 = hasMap_u0028_i1_u003b((&param_276));
    if _e582 {
        param_277 = 2i;
        let _e583 = mapUV_u0028_i1_u003b((&param_277));
        let _e584 = textureSample(normalMapTexture, normalMapSampler, _e583);
        encoded = _e584.xyz;
        let _e587 = mapRegion_1[3u];
        if ((i32(_e587) & 16i) != 0i) {
            let _e591 = encoded;
            xy = ((_e591.xy * 2f) - vec2(1f));
            let _e596 = xy;
            let _e597 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e596, _e597))))));
        }
        let _e605 = n_22;
        param_278 = _e605;
        let _e606 = encoded;
        param_279 = _e606;
        let _e607 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
        n_22 = _e607;
    }
    param_280 = 4i;
    let _e608 = hasMap_u0028_i1_u003b((&param_280));
    if _e608 {
        param_281 = 4i;
        let _e609 = mapUV_u0028_i1_u003b((&param_281));
        let _e610 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e609);
        let _e611 = _e610.yz;
        orm[1u] = _e611.x;
        orm[2u] = _e611.y;
    }
    param_282 = 8i;
    let _e616 = hasMap_u0028_i1_u003b((&param_282));
    if _e616 {
        param_283 = 8i;
        let _e617 = mapUV_u0028_i1_u003b((&param_283));
        let _e618 = textureSample(occlusionMapTexture, occlusionMapSampler, _e617);
        orm[0u] = _e618.x;
    }
    param_284 = 16i;
    let _e621 = hasMap_u0028_i1_u003b((&param_284));
    if _e621 {
        param_285 = 16i;
        let _e622 = mapUV_u0028_i1_u003b((&param_285));
        let _e623 = textureSample(emissiveMapTexture, emissiveMapSampler, _e622);
        let _e625 = emission;
        emission = (_e625 * _e623.xyz);
    }
    let _e627 = mappedBase_u0028_();
    base_9 = _e627;
    let _e628 = backFace_u0028_();
    if _e628 {
        let _e629 = n_22;
        n_22 = -(_e629);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e633 = unnamed.drawFiber[3u];
    isStrand = (_e633 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e635 = isStrand;
    if _e635 {
        let _e638 = unnamed.drawFiber[3u];
        if (_e638 > 1.5f) {
            let _e640 = surfaceNormal_1;
            param_286 = _e640;
            param_287 = vec3<f32>(0f, 1f, 0f);
            let _e641 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_286), (&param_287));
            local_54 = _e641;
        } else {
            let _e642 = dpdx_5;
            param_288 = _e642;
            let _e643 = dpdy_5;
            param_289 = _e643;
            let _e644 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
            local_54 = _e644;
        }
        let _e645 = local_54;
        strand = _e645;
    }
    let _e647 = unnamed.drawScatter;
    scatter_2 = _e647.xyz;
    let _e650 = metalRoughOcclusion[0u];
    let _e652 = orm[2u];
    metallic_5 = clamp((_e650 * _e652), 0f, 1f);
    let _e656 = metalRoughOcclusion[1u];
    let _e658 = orm[1u];
    roughness_11 = clamp((_e656 * _e658), 0.045f, 1f);
    let _e662 = orm[0u];
    let _e664 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e662, _e664);
    let _e667 = unnamed.drawThin;
    thin = _e667.xyz;
    let _e672 = unnamed_1.weatherData[1i][3u];
    let _e673 = (_e672 > 0f);
    phi_8704_ = _e673;
    if !(_e673) {
        let _e677 = unnamed_1.weatherData[0i];
        let _e680 = unnamed_1.weatherData[0i];
        let _e685 = unnamed_1.weatherData[1i][0u];
        let _e690 = unnamed_1.weatherData[1i][1u];
        phi_8704_ = (((dot(_e677, _e680) + _e685) + _e690) > 0f);
    }
    let _e694 = phi_8704_;
    weather = _e694;
    if NO_WEATHER {
        weather = false;
    }
    let _e695 = weather;
    if _e695 {
        let _e696 = base_9;
        b_6 = _e696.xyz;
        let _e698 = surfaceNormal_1;
        param_290 = _e698;
        param_291 = vec3<f32>(0f, 1f, 0f);
        let _e699 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
        let _e700 = b_6;
        param_292 = _e700;
        let _e701 = metallic_5;
        param_293 = _e701;
        let _e702 = roughness_11;
        param_294 = _e702;
        let _e703 = ao_3;
        param_295 = _e703;
        let _e704 = n_22;
        param_296 = _e704;
        param_297 = _e699;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297));
        let _e705 = param_292;
        b_6 = _e705;
        let _e706 = param_293;
        metallic_5 = _e706;
        let _e707 = param_294;
        roughness_11 = _e707;
        let _e708 = param_295;
        ao_3 = _e708;
        let _e709 = param_296;
        n_22 = _e709;
        let _e710 = b_6;
        base_9[0u] = _e710.x;
        base_9[1u] = _e710.y;
        base_9[2u] = _e710.z;
    }
    let _e720 = unnamed_1.localLights[2i][3u];
    if (_e720 > 0.5f) {
        let _e723 = metalRoughOcclusion[3u];
        let _e725 = metallic_5;
        local_55 = (clamp(_e723, 0f, 1f) * (1f - _e725));
    } else {
        local_55 = 0f;
    }
    let _e728 = local_55;
    transmittedFraction = _e728;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e729 = base_9;
    let _e731 = transmittedFraction;
    shadedBase = (_e729.xyz * (1f - _e731));
    let _e734 = metallic_5;
    let _e736 = snowCover;
    let _e739 = scatter_2;
    scatter_2 = (_e739 * ((1f - _e734) * (1f - _e736)));
    let _e743 = unnamed.drawScatter[3u];
    let _e744 = (_e743 > 0f);
    phi_8781_ = _e744;
    if _e744 {
        let _e745 = scatter_2;
        phi_8781_ = any((_e745 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e749 = phi_8781_;
    isSoft = _e749;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e750 = surfaceNormal_1;
    param_298 = _e750;
    let _e751 = n_22;
    param_299 = _e751;
    let _e752 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
    smoothNormal_1 = _e752;
    let _e753 = backFace_u0028_();
    if _e753 {
        let _e754 = smoothNormal_1;
        smoothNormal_1 = -(_e754);
    }
    let _e756 = snowCover;
    if (_e756 > 0.5f) {
        isStrand = false;
    }
    let _e758 = isSoft;
    if _e758 {
        let _e761 = unnamed.drawScatter[3u];
        lightDepth = _e761;
        let _e762 = smoothNormal_1;
        let _e765 = unnamed.drawScatter[3u];
        shadowOffset = (_e762 * _e765);
    }
    let _e767 = isStrand;
    if _e767 {
        isSoft = false;
        let _e770 = unnamed.drawFiber[2u];
        lightDepth = _e770;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e771 = metallic_5;
    let _e773 = snowCover;
    let _e776 = thin;
    thin = (_e776 * ((1f - _e771) * (1f - _e773)));
    let _e778 = thin;
    translucent = any((_e778 > vec3<f32>(0f, 0f, 0f)));
    let _e781 = shadedBase;
    let _e782 = thin;
    let _e787 = shadedBase;
    shadedBase = (_e787 / max(vec3<f32>(1f, 1f, 1f), (_e781 * (vec3(1f) + _e782))));
    let _e789 = shadedBase;
    let _e790 = thin;
    farBase = (_e789 * _e790);
    let _e793 = unnamed.camera;
    let _e795 = world_1;
    param_300 = (_e793.xyz - _e795);
    let _e797 = n_22;
    param_301 = _e797;
    let _e798 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
    v_13 = _e798;
    let _e800 = unnamed.sun;
    param_302 = _e800.xyz;
    param_303 = vec3<f32>(0f, 0f, 0f);
    let _e802 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
    l_8 = _e802;
    let _e803 = isStrand;
    if _e803 {
        let _e806 = unnamed.drawFiber[3u];
        if (_e806 > 1.5f) {
            let _e808 = strand;
            let _e809 = v_13;
            param_304 = (_e808 + (_e809 * 0.5f));
            let _e812 = strand;
            param_305 = _e812;
            let _e813 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_304), (&param_305));
            local_56 = _e813;
        } else {
            let _e814 = v_13;
            let _e815 = strand;
            let _e816 = v_13;
            let _e817 = strand;
            param_306 = (_e814 - (_e815 * dot(_e816, _e817)));
            let _e821 = n_22;
            param_307 = _e821;
            let _e822 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
            local_56 = _e822;
        }
        let _e823 = local_56;
        n_22 = _e823;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8891_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e827 = unnamed_1.cascadeView[3u];
        phi_8891_ = (_e827 < 0.5f);
    }
    let _e830 = phi_8891_;
    phi_8899_ = _e830;
    if !(_e830) {
        let _e832 = n_22;
        let _e833 = l_8;
        phi_8899_ = (dot(_e832, _e833) > 0f);
    }
    let _e837 = phi_8899_;
    let _e838 = translucent;
    let _e840 = isSoft;
    let _e842 = isStrand;
    let _e843 = (((_e837 || _e838) || _e840) || _e842);
    phi_8911_ = _e843;
    if !(_e843) {
        let _e845 = debugView_u0028_();
        phi_8911_ = (_e845 == 9i);
    }
    let _e848 = phi_8911_;
    if _e848 {
        let _e849 = surfaceNormal_1;
        param_308 = _e849;
        let _e850 = n_22;
        param_309 = _e850;
        let _e851 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
        let _e852 = translucent;
        phi_8926_ = _e852;
        if _e852 {
            let _e853 = n_22;
            let _e854 = l_8;
            phi_8926_ = (dot(_e853, _e854) < 0f);
        }
        let _e858 = phi_8926_;
        if _e858 {
            let _e861 = unnamed.drawThin[3u];
            local_57 = _e861;
        } else {
            local_57 = 0f;
        }
        param_310 = _e851;
        let _e862 = dpdx_5;
        param_311 = _e862;
        let _e863 = dpdy_5;
        param_312 = _e863;
        let _e864 = depthSlope_2;
        param_313 = _e864;
        let _e865 = local_57;
        param_314 = _e865;
        let _e866 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_310), (&param_311), (&param_312), (&param_313), (&param_314));
        shadow_3 = _e866;
        let _e867 = shadow_3;
        if (_e867 > 0f) {
            let _e869 = isStrand;
            if _e869 {
                let _e870 = shadedBase;
                param_315 = _e870;
                let _e871 = roughness_11;
                param_316 = _e871;
                param_317 = 1f;
                let _e872 = strand;
                param_318 = _e872;
                let _e873 = v_13;
                param_319 = _e873;
                let _e874 = l_8;
                param_320 = _e874;
                let _e875 = shadow_3;
                param_321 = _e875;
                let _e876 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321));
                direct_1 = _e876;
            } else {
                let _e877 = isSoft;
                if _e877 {
                    let _e878 = shadedBase;
                    param_322 = _e878;
                    let _e879 = roughness_11;
                    param_323 = _e879;
                    param_324 = 1f;
                    let _e880 = scatter_2;
                    param_325 = _e880;
                    let _e881 = n_22;
                    param_326 = _e881;
                    let _e882 = smoothNormal_1;
                    param_327 = _e882;
                    let _e883 = v_13;
                    param_328 = _e883;
                    let _e884 = l_8;
                    param_329 = _e884;
                    let _e885 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329));
                    let _e886 = shadow_3;
                    param_330 = _e886;
                    let _e887 = scatter_2;
                    param_331 = _e887;
                    let _e888 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_330), (&param_331));
                    let _e889 = shadow_3;
                    direct_1 = (_e885 * (_e888 / vec3(_e889)));
                } else {
                    let _e893 = shadedBase;
                    param_332 = _e893;
                    let _e894 = metallic_5;
                    param_333 = _e894;
                    let _e895 = roughness_11;
                    param_334 = _e895;
                    param_335 = 1f;
                    let _e896 = n_22;
                    param_336 = _e896;
                    let _e897 = v_13;
                    param_337 = _e897;
                    let _e898 = l_8;
                    param_338 = _e898;
                    let _e899 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338));
                    direct_1 = _e899;
                }
            }
            let _e900 = translucent;
            if _e900 {
                let _e901 = farBase;
                let _e902 = n_22;
                let _e903 = l_8;
                let _e909 = direct_1;
                direct_1 = (_e909 + (_e901 * (0.96f * max(-(dot(_e902, _e903)), 0f))));
            }
            let _e913 = unnamed_1.skyLight[0i];
            let _e915 = shadow_3;
            let _e917 = direct_1;
            direct_1 = (_e917 * (_e913.xyz * _e915));
        }
    }
    first_3 = 0i;
    count_6 = 0i;
    let _e922 = unnamed_1.localLights[0i][0u];
    clustered = (_e922 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e924 = clustered;
    if _e924 {
        let _e927 = unnamed_1.localLights[1i];
        grid_3 = _e927;
        let _e930 = unnamed_1.localLights[2i];
        slices = _e930;
        let _e931 = screenPosition;
        let _e934 = screenPosition[2u];
        ndc_6 = (_e931.xy / vec2(_e934));
        let _e937 = ndc_6;
        let _e941 = grid_3;
        let _e945 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e937 * 0.5f) + vec2(0.5f)) * _e941.xy)), vec2<f32>(0f, 0f), (_e945.xy - vec2(1f))));
        let _e951 = world_1;
        let _e953 = unnamed.camera;
        range_3 = length((_e951 - _e953.xyz));
        let _e957 = range_3;
        let _e959 = slices[0u];
        if (_e957 <= _e959) {
            local_58 = 0i;
        } else {
            let _e961 = range_3;
            let _e963 = slices[0u];
            let _e967 = slices[1u];
            local_58 = i32(floor((log((_e961 / _e963)) * _e967)));
        }
        let _e971 = local_58;
        slice = _e971;
        let _e972 = slice;
        let _e974 = grid_3[2u];
        if (_e972 < i32(_e974)) {
            let _e977 = slice;
            let _e979 = grid_3[1u];
            let _e983 = tile_3[1u];
            let _e986 = grid_3[0u];
            let _e990 = tile_3[0u];
            cluster = ((((_e977 * i32(_e979)) + _e983) * i32(_e986)) + _e990);
            let _e993 = grid_3[3u];
            let _e995 = cluster;
            param_339 = (i32(_e993) + (_e995 / 2i));
            let _e998 = lightTexel_u0028_i1_u003b((&param_339));
            ranges = _e998;
            let _e999 = cluster;
            if ((_e999 & 1i) == 0i) {
                let _e1002 = ranges;
                local_59 = _e1002.xy;
            } else {
                let _e1004 = ranges;
                local_59 = _e1004.zw;
            }
            let _e1006 = local_59;
            entry_1 = _e1006;
            let _e1008 = entry_1[0u];
            first_3 = i32(_e1008);
            let _e1011 = entry_1[1u];
            count_6 = i32(_e1011);
        }
    }
    k_5 = 0i;
    loop {
        let _e1013 = k_5;
        let _e1014 = count_6;
        if (_e1013 < _e1014) {
            let _e1016 = first_3;
            let _e1017 = k_5;
            item = (_e1016 + _e1017);
            let _e1022 = unnamed_1.localLights[2i][2u];
            let _e1024 = item;
            param_340 = (i32(_e1022) + (_e1024 / 4i));
            let _e1027 = lightTexel_u0028_i1_u003b((&param_340));
            let _e1028 = item;
            let _e1029 = (_e1028 & 3i);
            i_10 = i32(select(select(select(_e1027[0i], _e1027[1i], (1i == _e1029)), _e1027[2i], (2i == _e1029)), _e1027[3i], (3i == _e1029)));
            let _e1045 = i_10;
            offset_14 = (4i * _e1045);
            let _e1047 = offset_14;
            param_341 = _e1047;
            let _e1048 = lightTexel_u0028_i1_u003b((&param_341));
            source = _e1048;
            let _e1049 = offset_14;
            param_342 = (_e1049 + 1i);
            let _e1051 = lightTexel_u0028_i1_u003b((&param_342));
            intensity_1 = _e1051;
            let _e1052 = intensity_1;
            if !(any((_e1052.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1057 = source;
            let _e1059 = world_1;
            delta_1 = (_e1057.xyz - _e1059);
            let _e1061 = delta_1;
            let _e1062 = delta_1;
            d2_ = dot(_e1061, _e1062);
            let _e1065 = source[3u];
            let _e1067 = source[3u];
            r2_ = (_e1065 * _e1067);
            let _e1069 = d2_;
            let _e1071 = d2_;
            let _e1072 = r2_;
            if ((_e1069 <= 0.00000000000000000001f) || (_e1071 >= _e1072)) {
                continue;
            }
            let _e1075 = delta_1;
            let _e1076 = d2_;
            toward = (_e1075 * inverseSqrt(_e1076));
            let _e1080 = intensity_1[3u];
            spot_1 = (_e1080 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1083 = intensity_1[3u];
            if (abs((_e1083 - 0.5f)) > 1f) {
                let _e1090 = unnamed_1.localLights[1i][3u];
                let _e1092 = i_10;
                let _e1096 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1090) + (3i * (_e1092 - i32(_e1096))));
                let _e1101 = moreAt;
                param_343 = _e1101;
                let _e1102 = lightTexel_u0028_i1_u003b((&param_343));
                lampMore = _e1102;
                let _e1104 = lampMore[0u];
                let _e1108 = unnamed.drawLayers[0u];
                if ((i32(_e1104) & i32(_e1108)) == 0i) {
                    continue;
                }
                let _e1113 = lampMore[2u];
                isArea = (_e1113 > 0f);
                let _e1115 = isArea;
                if _e1115 {
                    spot_1 = false;
                    let _e1116 = moreAt;
                    param_344 = (_e1116 + 1i);
                    let _e1118 = lightTexel_u0028_i1_u003b((&param_344));
                    areaSide_2 = _e1118;
                    let _e1119 = moreAt;
                    param_345 = (_e1119 + 2i);
                    let _e1121 = lightTexel_u0028_i1_u003b((&param_345));
                    areaRise_2 = _e1121;
                }
            }
            let _e1122 = translucent;
            let _e1123 = isSoft;
            let _e1125 = isStrand;
            litThrough = ((_e1122 || _e1123) || _e1125);
            let _e1127 = n_22;
            let _e1128 = toward;
            let _e1131 = litThrough;
            let _e1134 = isArea;
            if (((dot(_e1127, _e1128) <= 0f) && !(_e1131)) && !(_e1134)) {
                continue;
            }
            let _e1137 = d2_;
            let _e1138 = r2_;
            ratio = (_e1137 / _e1138);
            let _e1140 = ratio;
            let _e1141 = ratio;
            cutoff = max(0f, (1f - (_e1140 * _e1141)));
            let _e1145 = cutoff;
            let _e1146 = cutoff;
            let _e1148 = d2_;
            attenuation = ((_e1145 * _e1146) / max(_e1148, 0.0001f));
            let _e1152 = lampMore[1u];
            if (_e1152 != 0f) {
                let _e1154 = d2_;
                let _e1157 = lampMore[1u];
                let _e1159 = attenuation;
                attenuation = (_e1159 * pow(max(_e1154, 0.0001f), _e1157));
            }
            let _e1161 = offset_14;
            param_346 = (_e1161 + 2i);
            let _e1163 = lightTexel_u0028_i1_u003b((&param_346));
            cone = _e1163;
            let _e1164 = offset_14;
            param_347 = (_e1164 + 3i);
            let _e1166 = lightTexel_u0028_i1_u003b((&param_347));
            settings_1 = _e1166;
            shadowSpread_1 = 1f;
            let _e1167 = spot_1;
            if _e1167 {
                let _e1168 = cone;
                let _e1170 = toward;
                angle_1 = dot(_e1168.xyz, -(_e1170));
                let _e1173 = angle_1;
                let _e1175 = cone[3u];
                if (_e1173 <= _e1175) {
                    continue;
                }
                let _e1178 = settings_1[0u];
                let _e1180 = cone[3u];
                if (_e1178 > _e1180) {
                    let _e1183 = cone[3u];
                    let _e1185 = settings_1[0u];
                    let _e1186 = angle_1;
                    let _e1188 = attenuation;
                    attenuation = (_e1188 * smoothstep(_e1183, _e1185, _e1186));
                }
                let _e1191 = cone[3u];
                let _e1193 = cone[3u];
                let _e1199 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1191 * _e1193)))) / max(0.001f, _e1199));
                let _e1202 = shadowSpread_1;
                if (_e1202 > 1f) {
                    let _e1204 = shadowSpread_1;
                    let _e1205 = angle_1;
                    shadowSpread_1 = max(1f, (_e1204 * _e1205));
                }
            }
            seen_1 = 1f;
            let _e1209 = settings_1[1u];
            if (_e1209 > 0.5f) {
                let _e1211 = d2_;
                let _e1214 = settings_1[1u];
                param_348 = _e1214;
                let _e1215 = spot_1;
                param_349 = _e1215;
                let _e1216 = source;
                param_350 = _e1216.xyz;
                let _e1218 = toward;
                param_351 = _e1218;
                param_352 = sqrt(_e1211);
                let _e1219 = shadowSpread_1;
                param_353 = _e1219;
                let _e1220 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
                seen_1 = _e1220;
            }
            phi_9413_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1223 = lampMore[3u];
                phi_9413_ = (_e1223 <= 0.5f);
            }
            let _e1226 = phi_9413_;
            if _e1226 {
                local_60 = 1f;
            } else {
                let _e1228 = lampMore[3u];
                let _e1231 = world_1;
                let _e1232 = smokeBall;
                let _e1236 = smokeBall[3u];
                let _e1237 = toward;
                let _e1240 = source;
                let _e1243 = i_10;
                param_354 = _e1243;
                param_355 = (i32(_e1228) - 1i);
                param_356 = (((_e1231 + _e1232.xyz) + (_e1237 * _e1236)) - _e1240.xyz);
                let _e1244 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_354), (&param_355), (&param_356));
                local_60 = _e1244;
            }
            let _e1245 = local_60;
            let _e1246 = seen_1;
            seen_1 = (_e1246 * _e1245);
            let _e1248 = seen_1;
            let _e1249 = attenuation;
            attenuation = (_e1249 * _e1248);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1251 = isArea;
            if _e1251 {
                let _e1252 = cone;
                let _e1254 = toward;
                if (dot(_e1252.xyz, _e1254) >= 0f) {
                    continue;
                }
                let _e1257 = delta_1;
                param_357 = _e1257;
                let _e1258 = areaSide_2;
                param_358 = _e1258.xyz;
                let _e1260 = areaRise_2;
                param_359 = _e1260.xyz;
                let _e1262 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_357), (&param_358), (&param_359));
                areaArriving = _e1262;
                let _e1263 = areaArriving;
                solidAngle_1 = length(_e1263);
                let _e1265 = solidAngle_1;
                if (_e1265 <= 0.000000001f) {
                    continue;
                }
                let _e1267 = areaArriving;
                let _e1268 = solidAngle_1;
                toward = (_e1267 / vec3(_e1268));
                let _e1271 = d2_;
                let _e1273 = solidAngle_1;
                let _e1276 = lampMore[2u];
                let _e1278 = attenuation;
                attenuation = (_e1278 * ((max(_e1271, 0.0001f) * _e1273) / _e1276));
                let _e1280 = n_22;
                let _e1281 = toward;
                areaUpright = dot(_e1280, _e1281);
                let _e1283 = litThrough;
                if !(_e1283) {
                    let _e1285 = solidAngle_1;
                    let _e1287 = areaUpright;
                    param_360 = _e1287;
                    param_361 = (_e1285 / 3.1415927f);
                    let _e1288 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_360), (&param_361));
                    areaRisen = _e1288;
                    let _e1289 = shadedBase;
                    param_362 = _e1289;
                    let _e1290 = metallic_5;
                    param_363 = _e1290;
                    let _e1291 = roughness_11;
                    param_364 = _e1291;
                    let _e1293 = settings_1[3u];
                    param_365 = _e1293;
                    let _e1294 = n_22;
                    param_366 = _e1294;
                    let _e1295 = v_13;
                    param_367 = _e1295;
                    let _e1296 = delta_1;
                    param_368 = _e1296;
                    let _e1297 = areaSide_2;
                    param_369 = _e1297.xyz;
                    let _e1299 = areaRise_2;
                    param_370 = _e1299.xyz;
                    let _e1301 = cone;
                    param_371 = _e1301.xyz;
                    let _e1303 = solidAngle_1;
                    param_372 = _e1303;
                    let _e1304 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372));
                    lampHighlight = _e1304;
                    let _e1305 = toward;
                    let _e1306 = n_22;
                    let _e1307 = areaUpright;
                    areaLeaning = (_e1305 - (_e1306 * _e1307));
                    let _e1310 = areaLeaning;
                    areaTilt = length(_e1310);
                    let _e1312 = areaTilt;
                    if (_e1312 > 0.00001f) {
                        let _e1314 = n_22;
                        let _e1315 = areaRisen;
                        let _e1317 = areaLeaning;
                        let _e1318 = areaRisen;
                        let _e1319 = areaRisen;
                        let _e1324 = areaTilt;
                        toward = ((_e1314 * _e1315) + (_e1317 * (sqrt(max(0f, (1f - (_e1318 * _e1319)))) / _e1324)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1329 = isStrand;
            if _e1329 {
                let _e1330 = shadedBase;
                param_373 = _e1330;
                let _e1331 = roughness_11;
                param_374 = _e1331;
                let _e1333 = settings_1[3u];
                param_375 = _e1333;
                let _e1334 = strand;
                param_376 = _e1334;
                let _e1335 = v_13;
                param_377 = _e1335;
                let _e1336 = toward;
                param_378 = _e1336;
                let _e1337 = seen_1;
                param_379 = _e1337;
                let _e1338 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_373), (&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379));
                reflected = _e1338;
            } else {
                let _e1339 = isSoft;
                if _e1339 {
                    let _e1340 = shadedBase;
                    param_380 = _e1340;
                    let _e1341 = roughness_11;
                    param_381 = _e1341;
                    let _e1343 = settings_1[3u];
                    param_382 = _e1343;
                    let _e1344 = scatter_2;
                    param_383 = _e1344;
                    let _e1345 = n_22;
                    param_384 = _e1345;
                    let _e1346 = smoothNormal_1;
                    param_385 = _e1346;
                    let _e1347 = v_13;
                    param_386 = _e1347;
                    let _e1348 = toward;
                    param_387 = _e1348;
                    let _e1349 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387));
                    let _e1350 = seen_1;
                    param_388 = _e1350;
                    let _e1351 = scatter_2;
                    param_389 = _e1351;
                    let _e1352 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_388), (&param_389));
                    let _e1353 = seen_1;
                    reflected = (_e1349 * (_e1352 / vec3(max(_e1353, 0.00001f))));
                } else {
                    let _e1358 = shadedBase;
                    param_390 = _e1358;
                    let _e1359 = metallic_5;
                    param_391 = _e1359;
                    let _e1360 = roughness_11;
                    param_392 = _e1360;
                    let _e1362 = settings_1[3u];
                    param_393 = _e1362;
                    let _e1363 = n_22;
                    param_394 = _e1363;
                    let _e1364 = v_13;
                    param_395 = _e1364;
                    let _e1365 = toward;
                    param_396 = _e1365;
                    let _e1366 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396));
                    reflected = _e1366;
                }
            }
            let _e1367 = lampHighlight;
            let _e1368 = reflected;
            reflected = (_e1368 + _e1367);
            let _e1370 = translucent;
            if _e1370 {
                let _e1371 = farBase;
                let _e1372 = n_22;
                let _e1373 = toward;
                let _e1379 = reflected;
                reflected = (_e1379 + (_e1371 * (0.96f * max(-(dot(_e1372, _e1373)), 0f))));
            }
            let _e1381 = reflected;
            let _e1382 = intensity_1;
            let _e1385 = attenuation;
            let _e1388 = direct_1;
            direct_1 = (_e1388 + ((_e1381 * _e1382.xyz) * (_e1385 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1390 = k_5;
            k_5 = (_e1390 + 1i);
        }
    }
    let _e1392 = isStrand;
    if _e1392 {
        let _e1393 = roughness_11;
        local_61 = max(_e1393, 0.8f);
    } else {
        let _e1395 = roughness_11;
        local_61 = _e1395;
    }
    let _e1396 = shadedBase;
    param_397 = _e1396;
    let _e1397 = metallic_5;
    param_398 = _e1397;
    let _e1398 = local_61;
    param_399 = _e1398;
    let _e1399 = ao_3;
    param_400 = _e1399;
    let _e1400 = n_22;
    param_401 = _e1400;
    let _e1401 = v_13;
    param_402 = _e1401;
    let _e1402 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_397), (&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403));
    let _e1403 = param_403;
    reflection_2 = _e1403;
    ambient_1 = _e1402;
    let _e1404 = translucent;
    if _e1404 {
        let _e1405 = n_22;
        let _e1407 = farBase;
        param_404 = _e1407;
        param_405 = 0f;
        param_406 = 1f;
        let _e1408 = ao_3;
        param_407 = _e1408;
        param_408 = -(_e1405);
        let _e1409 = v_13;
        param_409 = _e1409;
        let _e1410 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_404), (&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410));
        let _e1411 = param_410;
        mirrored = _e1411;
        behind_1 = _e1410;
        let _e1412 = behind_1;
        let _e1413 = mirrored;
        let _e1415 = ambient_1;
        ambient_1 = (_e1415 + (_e1412 - _e1413));
    }
    let _e1417 = shadedBase;
    param_411 = _e1417;
    let _e1418 = metallic_5;
    param_412 = _e1418;
    let _e1419 = ao_3;
    param_413 = _e1419;
    let _e1420 = n_22;
    param_414 = _e1420;
    let _e1421 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_411), (&param_412), (&param_413), (&param_414));
    flash_1 = _e1421;
    let _e1422 = debugView_u0028_();
    view_1 = _e1422;
    let _e1423 = view_1;
    if (_e1423 != 0i) {
        let _e1425 = direct_1;
        let _e1426 = flash_1;
        let _e1430 = unnamed.sun[3u];
        let _e1432 = ambient_1;
        let _e1433 = reflection_2;
        let _e1437 = unnamed.sun[3u];
        let _e1439 = reflection_2;
        let _e1442 = unnamed.sun[3u];
        let _e1444 = view_1;
        param_415 = _e1444;
        let _e1445 = base_9;
        param_416 = _e1445.xyz;
        let _e1447 = n_22;
        param_417 = _e1447;
        let _e1448 = roughness_11;
        param_418 = _e1448;
        param_419 = ((_e1425 + _e1426) * _e1430);
        param_420 = ((_e1432 - _e1433) * _e1437);
        param_421 = (_e1439 * _e1442);
        let _e1449 = shadow_3;
        param_422 = _e1449;
        let _e1450 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        return _e1450;
    }
    let _e1451 = flash_1;
    let _e1452 = ambient_1;
    ambient_1 = (_e1452 + _e1451);
    let _e1454 = direct_1;
    let _e1455 = ambient_1;
    let _e1457 = emission;
    param_423 = ((_e1454 + _e1455) + _e1457);
    let _e1459 = applyHaze_u0028_vf3_u003b((&param_423));
    let _e1462 = unnamed.sun[3u];
    radiance = (_e1459 * _e1462);
    let _e1464 = transmittedFraction;
    if (_e1464 > 0f) {
        let _e1466 = n_22;
        let _e1467 = v_13;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1466, _e1467), 0f, 1f)), 5f))));
        let _e1475 = n_22;
        param_424 = _e1475;
        let _e1476 = v_13;
        param_425 = _e1476;
        let _e1477 = roughness_11;
        param_426 = _e1477;
        let _e1478 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_424), (&param_425), (&param_426));
        let _e1479 = base_9;
        let _e1482 = transmittedFraction;
        let _e1483 = fresnelLoss;
        let _e1487 = radiance;
        radiance = (_e1487 + ((_e1478 * _e1479.xyz) * (_e1482 * (1f - _e1483))));
    }
    let _e1490 = surfaceMode[1u];
    if (_e1490 > 0.5f) {
        let _e1492 = radiance;
        let _e1495 = clamp(_e1492, vec3(0f), vec3(65504f));
        let _e1497 = base_9[3u];
        return vec4<f32>(_e1495.x, _e1495.y, _e1495.z, _e1497);
    }
    let _e1502 = radiance;
    param_427 = _e1502;
    let _e1503 = linearToSrgb_u0028_vf3_u003b((&param_427));
    let _e1505 = base_9[3u];
    return vec4<f32>(_e1503.x, _e1503.y, _e1503.z, _e1505);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e323 = gl_FragCoord_1;
    let _e326 = unnamed.pixelToNdc;
    let _e330 = unnamed.pixelToNdc;
    let _e332 = ((_e323.xy * _e326.xy) + _e330.zw);
    let _e335 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e332.x, _e332.y, 1f, _e335);
    let _e340 = unnamed.drawMaterial;
    let _e341 = _e340.xy;
    let _e343 = unnamed.drawTransmission;
    let _e344 = _e343.yz;
    surfaceMode = vec4<f32>(_e341.x, _e341.y, _e344.x, _e344.y);
    let _e351 = unnamed.drawFactors;
    let _e352 = _e351.xyz;
    let _e355 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e352.x, _e352.y, _e352.z, _e355);
    let _e360 = physicalColor_u0028_();
    pixel = _e360;
    let _e361 = debugView_u0028_();
    if (_e361 == 0i) {
        let _e363 = softEdge_u0028_();
        let _e365 = pixel[3u];
        pixel[3u] = (_e365 * _e363);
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
