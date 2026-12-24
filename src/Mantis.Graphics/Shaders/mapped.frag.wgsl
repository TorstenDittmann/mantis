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

    let _e337 = screenPosition[3u];
    reach = _e337;
    let _e338 = reach;
    if (_e338 <= 0f) {
        return 1f;
    }
    let _e340 = screenPosition;
    let _e343 = screenPosition[2u];
    ndc = (_e340.xy / vec2(_e343));
    let _e346 = ndc;
    uv = ((_e346 * 0.5f) + vec2(0.5f));
    let _e351 = uv[1u];
    uv[1u] = (1f - _e351);
    let _e354 = uv;
    let _e355 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e354, 0f);
    d = _e355.x;
    let _e357 = d;
    if (_e357 <= 0f) {
        return 1f;
    }
    let _e360 = unnamed_1.cameraInverse;
    let _e361 = ndc;
    let _e362 = d;
    hit = (_e360 * vec4<f32>(_e361.x, _e361.y, _e362, 1f));
    let _e368 = hit[3u];
    let _e369 = hit;
    let _e372 = (_e369.xyz / vec3(_e368));
    hit[0u] = _e372.x;
    hit[1u] = _e372.y;
    hit[2u] = _e372.z;
    let _e379 = hit;
    let _e381 = world_1;
    behind = (_e379.xyz - _e381);
    let _e383 = behind;
    let _e384 = world_1;
    let _e386 = unnamed.camera;
    if (dot(_e383, (_e384 - _e386.xyz)) > 0f) {
        let _e391 = behind;
        local = length(_e391);
    } else {
        local = 0f;
    }
    let _e393 = local;
    gap = _e393;
    let _e394 = reach;
    let _e395 = gap;
    return smoothstep(0f, _e394, _e395);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e329 = mapRegion_1[3u];
    return ((i32(_e329) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e329 = (*c);
    (*c) = clamp(_e329, vec3(0f), vec3(1f));
    let _e333 = (*c);
    let _e338 = (*c);
    let _e340 = (*c);
    return select(((pow(_e333, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e338 * 12.92f), (_e340 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e329 = (*c_1);
    let _e335 = (*c_1);
    let _e338 = (*c_1);
    return select(pow(((_e329 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e335 / vec3(12.92f)), (_e338 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_8804_: bool;

    let _e343 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e343));
    let _e346 = gl_FragCoord_1;
    let _e348 = size;
    uv_1 = (_e346.xy / _e348);
    let _e351 = surfaceMode[3u];
    if (_e351 > 0f) {
        let _e353 = (*v);
        let _e355 = (*n);
        let _e357 = surfaceMode[2u];
        ray = refract(-(_e353), _e355, (1f / max(_e357, 1f)));
        let _e362 = unnamed_1.cameraViewProjection;
        let _e363 = world_1;
        entry = (_e362 * vec4<f32>(_e363.x, _e363.y, _e363.z, 1f));
        let _e370 = unnamed_1.cameraViewProjection;
        let _e371 = world_1;
        let _e372 = ray;
        let _e374 = surfaceMode[3u];
        let _e376 = (_e371 + (_e372 * _e374));
        exitClip = (_e370 * vec4<f32>(_e376.x, _e376.y, _e376.z, 1f));
        let _e383 = entry[3u];
        let _e384 = (_e383 > 0f);
        phi_8804_ = _e384;
        if _e384 {
            let _e386 = exitClip[3u];
            phi_8804_ = (_e386 > 0f);
        }
        let _e389 = phi_8804_;
        if _e389 {
            let _e390 = exitClip;
            let _e393 = exitClip[3u];
            let _e396 = entry;
            let _e399 = entry[3u];
            screenShift = (((_e390.xy / vec2(_e393)) - (_e396.xy / vec2(_e399))) * 0.5f);
            let _e405 = screenShift[1u];
            screenShift[1u] = -(_e405);
            let _e408 = screenShift;
            let _e409 = uv_1;
            uv_1 = (_e409 + _e408);
        }
    }
    let _e411 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e411));
    let _e416 = uv_1;
    let _e417 = size;
    let _e420 = limit;
    let _e422 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e416, (vec2(0.5f) / _e417), _e420));
    c_2 = _e422.xyz;
    let _e424 = (*roughness);
    let _e425 = (*roughness);
    let _e429 = size[1u];
    blurTexels = (((_e424 * _e425) * 0.02f) * _e429);
    let _e431 = blurTexels;
    if (_e431 >= 1f) {
        let _e433 = blurTexels;
        let _e434 = size;
        step_ = (vec2(_e433) / _e434);
        let _e437 = uv_1;
        let _e439 = step_[0u];
        let _e441 = step_[1u];
        let _e444 = size;
        let _e447 = limit;
        let _e449 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e437 + vec2<f32>(_e439, _e441)), (vec2(0.5f) / _e444), _e447));
        let _e451 = c_2;
        c_2 = (_e451 + _e449.xyz);
        let _e453 = uv_1;
        let _e455 = step_[0u];
        let _e458 = step_[1u];
        let _e461 = size;
        let _e464 = limit;
        let _e466 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e453 + vec2<f32>(-(_e455), _e458)), (vec2(0.5f) / _e461), _e464));
        let _e468 = c_2;
        c_2 = (_e468 + _e466.xyz);
        let _e470 = uv_1;
        let _e472 = step_[0u];
        let _e474 = step_[1u];
        let _e478 = size;
        let _e481 = limit;
        let _e483 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e470 + vec2<f32>(_e472, -(_e474))), (vec2(0.5f) / _e478), _e481));
        let _e485 = c_2;
        c_2 = (_e485 + _e483.xyz);
        let _e487 = uv_1;
        let _e488 = step_;
        let _e490 = size;
        let _e493 = limit;
        let _e495 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e487 - _e488), (vec2(0.5f) / _e490), _e493));
        let _e497 = c_2;
        c_2 = (_e497 + _e495.xyz);
        let _e499 = c_2;
        c_2 = (_e499 * 0.2f);
    }
    let _e502 = surfaceMode[1u];
    if (_e502 > 0.5f) {
        let _e504 = c_2;
        local_1 = _e504;
    } else {
        let _e505 = c_2;
        param = _e505;
        let _e506 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e506;
    }
    let _e507 = local_1;
    return _e507;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e331 = unnamed_1.hazeColors[1i];
    let _e333 = (*light);
    let _e336 = (*light);
    return (_e331.xyz * ((0.42f * pow(_e333, 38f)) + (0.29f * pow(_e336, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e332 = unnamed.sun;
    let _e335 = unnamed.sun;
    if (dot(_e332.xyz, _e335.xyz) > 0.00000000000000000001f) {
        let _e339 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e339, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e343 = local_2;
    away = _e343;
    let _e345 = unnamed.fog;
    let _e349 = unnamed_1.hazeColors[0i];
    let _e351 = away;
    return mix(_e345.xyz, _e349.xyz, vec3(_e351));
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

    let _e339 = unnamed.fog[3u];
    if (_e339 <= 0f) {
        let _e341 = (*c_3);
        return _e341;
    }
    let _e342 = world_1;
    let _e344 = unnamed.camera;
    path = (_e342 - _e344.xyz);
    let _e347 = path;
    dist = length(_e347);
    let _e349 = path;
    let _e350 = dist;
    let _e355 = unnamed.sun;
    light_2 = max(0f, dot((_e349 / vec3(max(_e350, 0.001f))), _e355.xyz));
    let _e361 = unnamed.fog[3u];
    let _e363 = dist;
    let _e368 = world_1[1u];
    air = (1f - exp(((-(_e361) * max(0f, (_e363 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e368 * 0.05f)), 0f, 1f))))));
    let _e377 = light_2;
    param_1 = _e377;
    let _e378 = hazeColor_u0028_f1_u003b((&param_1));
    let _e379 = light_2;
    param_2 = _e379;
    let _e380 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e378 + _e380);
    let _e382 = (*c_3);
    let _e383 = airColor;
    param_3 = _e383;
    let _e384 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e385 = air;
    return mix(_e382, _e384, vec3(_e385));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e332 = unnamed_1.bakedLight[0i];
    let _e335 = (*x);
    let _e336 = (*y);
    let _e339 = textureLoad(environmentMapTexture, (vec2<i32>(_e332.xy) + vec2<i32>(_e335, _e336)), 0i);
    return _e339;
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

    let _e351 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e351.xyz);
    phi_5078_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e358 = unnamed_1.bakedLight[0i][2u];
        phi_5078_ = (_e358 < 0.5f);
    }
    let _e361 = phi_5078_;
    phi_5085_ = _e361;
    if !(_e361) {
        let _e364 = count[0u];
        phi_5085_ = (_e364 < 1i);
    }
    let _e367 = phi_5085_;
    if _e367 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e368 = world_1;
    let _e371 = unnamed_1.bakedLight[1i];
    let _e376 = unnamed_1.bakedLight[2i];
    cell = ((_e368 - _e371.xyz) / _e376.xyz);
    let _e379 = count;
    last = vec3<f32>((_e379 - vec3(1i)));
    let _e383 = cell;
    let _e385 = cell;
    let _e386 = last;
    beyond = max(-(_e383), (_e385 - _e386));
    let _e390 = beyond[0u];
    let _e392 = beyond[1u];
    let _e394 = beyond[2u];
    if (max(_e390, max(_e392, _e394)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e398 = cell;
    let _e402 = last;
    at = vec3<i32>(clamp(floor((_e398 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e402));
    let _e408 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e408) / 8i);
    let _e412 = at[2u];
    let _e414 = count[1u];
    let _e417 = at[1u];
    let _e420 = count[0u];
    let _e423 = at[0u];
    index = ((((_e412 * _e414) + _e417) * _e420) + _e423);
    let _e425 = index;
    let _e426 = columns;
    x_1 = ((_e425 - (i32(floor((f32(_e425) / f32(_e426)))) * _e426)) * 8i);
    let _e438 = unnamed_1.bakedLight[1i][3u];
    let _e440 = index;
    let _e441 = columns;
    y_1 = (i32(_e438) + ((_e440 / _e441) * 9i));
    let _e445 = x_1;
    param_4 = (_e445 + 3i);
    let _e447 = y_1;
    param_5 = _e447;
    let _e448 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e448.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e451 = (*n_1);
    across = vec4<f32>(1f, _e451.x, _e451.y, _e451.z);
    let _e456 = x_1;
    param_6 = _e456;
    let _e457 = y_1;
    param_7 = _e457;
    let _e458 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e459 = across;
    let _e461 = x_1;
    param_8 = (_e461 + 1i);
    let _e463 = y_1;
    param_9 = _e463;
    let _e464 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e465 = across;
    let _e467 = x_1;
    param_10 = (_e467 + 2i);
    let _e469 = y_1;
    param_11 = _e469;
    let _e470 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e471 = across;
    light_3 = vec3<f32>(dot(_e458, _e459), dot(_e464, _e465), dot(_e470, _e471));
    let _e474 = light_3;
    let _e478 = unnamed_1.skyLight[1i];
    let _e483 = unnamed.sun[3u];
    param_12 = ((max(_e474, vec3<f32>(0f, 0f, 0f)) * _e478.xyz) * _e483);
    let _e485 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e485;
}

fn debugDraw_u0028_() -> i32 {
    let _e329 = mapRegion_1[3u];
    return (i32(_e329) >> u32(10i));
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
    let _e343 = (*view);
    if (_e343 == 1i) {
        let _e345 = (*base);
        param_13 = _e345;
        let _e346 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e346;
    } else {
        let _e347 = (*view);
        if (_e347 == 2i) {
            let _e349 = (*n_2);
            c_4 = clamp(((_e349 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e356 = (*view);
            if (_e356 == 3i) {
                let _e358 = (*roughness_1);
                c_4 = vec3(_e358);
            } else {
                let _e360 = (*view);
                if (_e360 == 4i) {
                    let _e362 = world_1;
                    let _e364 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e362, _e364.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e373 = (*view);
                    if (_e373 == 5i) {
                        let _e375 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e375 + 1i)) * 10368889u) & 16777215u);
                        let _e380 = id;
                        let _e384 = id;
                        let _e389 = id;
                        c_4 = (vec3<f32>(f32((_e380 >> u32(16i))), f32(((_e384 >> u32(8i)) & 255u)), f32((_e389 & 255u))) / vec3(255f));
                    } else {
                        let _e395 = (*view);
                        if (_e395 == 6i) {
                            let _e397 = (*direct);
                            param_14 = _e397;
                            let _e398 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e398;
                        } else {
                            let _e399 = (*view);
                            if (_e399 == 7i) {
                                let _e401 = (*indirect);
                                param_15 = _e401;
                                let _e402 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e402;
                            } else {
                                let _e403 = (*view);
                                if (_e403 == 8i) {
                                    let _e405 = (*reflection);
                                    param_16 = _e405;
                                    let _e406 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e406;
                                } else {
                                    let _e407 = (*view);
                                    if (_e407 == 9i) {
                                        let _e409 = (*shadow);
                                        c_4 = vec3(_e409);
                                    } else {
                                        let _e411 = (*view);
                                        if (_e411 == 12i) {
                                            let _e413 = (*n_2);
                                            param_17 = _e413;
                                            let _e414 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e414;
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
    let _e415 = c_4;
    return vec4<f32>(_e415.x, _e415.y, _e415.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e334 = unnamed_1.rainMap[2i][1u];
    side = i32(_e334);
    let _e336 = side;
    let _e338 = (*at_1);
    (*at_1) = (_e338 & vec2((_e336 - 1i)));
    let _e341 = (*layer);
    let _e342 = side;
    let _e348 = (*at_1)[0u];
    let _e353 = (*at_1)[1u];
    let _e355 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e341 * (_e342 >> u32(2i)))) + (_e348 >> u32(2i))), _e353), 0i);
    let _e357 = (*at_1)[0u];
    let _e358 = (_e357 & 3i);
    return select(select(select(_e355[0i], _e355[1i], (1i == _e358)), _e355[2i], (2i == _e358)), _e355[3i], (3i == _e358));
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

    let _e349 = (*layer_1);
    if (_e349 == 0i) {
        let _e354 = unnamed_1.rainMap[2i][2u];
        local_3 = _e354;
    } else {
        let _e358 = unnamed_1.rainMap[2i][3u];
        local_3 = _e358;
    }
    let _e359 = local_3;
    if (_e359 < 0.5f) {
        return 0f;
    }
    let _e361 = (*layer_1);
    let _e364 = unnamed_1.rainMap[_e361];
    window = _e364;
    let _e365 = (*p);
    let _e367 = window;
    let _e370 = (*p)[1u];
    let _e376 = unnamed_1.rainMap[2i][0u];
    let _e379 = (*n_3);
    at_2 = ((((_e365.xz + (_e367.zw * _e370)) / vec2(_e376)) + (_e379.xz * 1.5f)) - vec2(0.5f));
    let _e386 = (*p)[1u];
    let _e390 = unnamed_1.rainMap[2i][0u];
    let _e393 = (*n_3)[1u];
    height = (_e386 + ((1.5f * _e390) * _e393));
    let _e396 = at_2;
    first = floor(_e396);
    let _e398 = first;
    let _e399 = window;
    inside = (_e398 - _e399.xy);
    let _e402 = inside;
    let _e404 = any((_e402 < vec2<f32>(0f, 0f)));
    phi_3316_ = _e404;
    if !(_e404) {
        let _e406 = inside;
        let _e410 = unnamed_1.rainMap[2i][1u];
        phi_3316_ = any((_e406 >= vec2((_e410 - 1f))));
    }
    let _e416 = phi_3316_;
    if _e416 {
        return 0f;
    }
    let _e417 = first;
    texel = vec2<i32>(_e417);
    let _e419 = at_2;
    let _e420 = first;
    f = (_e419 - _e420);
    let _e422 = texel;
    param_18 = _e422;
    let _e423 = (*layer_1);
    param_19 = _e423;
    let _e424 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e425 = texel;
    param_20 = (_e425 + vec2<i32>(1i, 0i));
    let _e427 = (*layer_1);
    param_21 = _e427;
    let _e428 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e429 = texel;
    param_22 = (_e429 + vec2<i32>(0i, 1i));
    let _e431 = (*layer_1);
    param_23 = _e431;
    let _e432 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e433 = texel;
    param_24 = (_e433 + vec2<i32>(1i, 1i));
    let _e435 = (*layer_1);
    param_25 = _e435;
    let _e436 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e424, _e428, _e432, _e436);
    let _e438 = above;
    let _e439 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e438 > vec4(_e439)));
    let _e444 = covered[0u];
    let _e446 = covered[1u];
    let _e448 = f[0u];
    let _e451 = covered[2u];
    let _e453 = covered[3u];
    let _e455 = f[0u];
    let _e458 = f[1u];
    return mix(mix(_e444, _e446, _e448), mix(_e451, _e453, _e455), _e458);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e332 = (*v_1);
    let _e333 = (*v_1);
    length2_ = dot(_e332, _e333);
    let _e335 = length2_;
    if (_e335 > 0.00000000000000000001f) {
        let _e337 = (*v_1);
        let _e338 = length2_;
        local_4 = (_e337 * inverseSqrt(_e338));
    } else {
        let _e341 = (*fallback);
        local_4 = _e341;
    }
    let _e342 = local_4;
    return _e342;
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

    let _e342 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e342);
    let _e346 = unnamed_1.weatherData[2i];
    let _e351 = unnamed_1.weatherData[3i][3u];
    slant = (_e346.xy / vec2(max(_e351, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e355 = i;
        if (_e355 < 8i) {
            let _e357 = i;
            let _e358 = count_1;
            if (_e357 >= _e358) {
                break;
            }
            let _e360 = i;
            let _e365 = unnamed_1.weatherData[(4i + (2i * _e360))];
            lo = _e365.xyz;
            let _e367 = i;
            let _e372 = unnamed_1.weatherData[(5i + (2i * _e367))];
            hi = _e372.xyz;
            let _e375 = lo[1u];
            let _e377 = (*p_1)[1u];
            h = (_e375 - _e377);
            let _e379 = h;
            if (_e379 < 0f) {
                continue;
            }
            let _e381 = (*p_1);
            let _e383 = slant;
            let _e384 = h;
            q = (_e381.xz - (_e383 * _e384));
            let _e388 = q[0u];
            let _e390 = lo[0u];
            let _e393 = hi[0u];
            let _e395 = q[0u];
            let _e399 = q[1u];
            let _e401 = lo[2u];
            let _e404 = hi[2u];
            let _e406 = q[1u];
            inside_1 = min(min((_e388 - _e390), (_e393 - _e395)), min((_e399 - _e401), (_e404 - _e406)));
            let _e410 = h;
            edge = (0.08f + (0.03f * _e410));
            let _e413 = cover;
            let _e414 = edge;
            let _e416 = edge;
            let _e417 = inside_1;
            cover = max(_e413, smoothstep(-(_e414), _e416, _e417));
            continue;
        } else {
            break;
        }
        continuing {
            let _e420 = i;
            i = (_e420 + 1i);
        }
    }
    let _e422 = cover;
    return _e422;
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

    let _e344 = unnamed_1.weatherData[1i][2u];
    flash = _e344;
    let _e345 = flash;
    if (NO_WEATHER || (_e345 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e348 = world_1;
    param_26 = _e348;
    let _e349 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e350 = surfaceNormal_1;
    param_27 = _e350;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e351 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e352 = world_1;
    param_29 = _e352;
    param_30 = _e351;
    param_31 = 0i;
    let _e353 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e349, _e353);
    let _e355 = cover_1;
    open = (1f - (0.75f * _e355));
    let _e358 = flash;
    let _e359 = open;
    let _e363 = unnamed_1.weatherData[3i];
    let _e366 = (*base_1);
    let _e368 = (*metallic);
    let _e371 = (*ao);
    let _e374 = (*n_4)[1u];
    return (((((_e363.xyz * (_e358 * _e359)) * _e366) * (1f - _e368)) * _e371) * (0.35f + (0.65f * max(_e374, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e330 = (*uv_2);
    let _e331 = (*pitch);
    let _e336 = (*pitch);
    return ((vec2(1f) + (_e330 * (_e331 - 2f))) / vec2(_e336));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4135_: bool;

    let _e330 = (*ray_1);
    a = abs(_e330);
    let _e333 = a[0u];
    let _e335 = a[1u];
    let _e336 = (_e333 >= _e335);
    phi_4135_ = _e336;
    if _e336 {
        let _e338 = a[0u];
        let _e340 = a[2u];
        phi_4135_ = (_e338 >= _e340);
    }
    let _e343 = phi_4135_;
    if _e343 {
        let _e345 = (*ray_1)[0u];
        return select(1i, 0i, (_e345 >= 0f));
    }
    let _e349 = a[1u];
    let _e351 = a[2u];
    if (_e349 >= _e351) {
        let _e354 = (*ray_1)[1u];
        return select(3i, 2i, (_e354 >= 0f));
    }
    let _e358 = (*ray_1)[2u];
    return select(5i, 4i, (_e358 >= 0f));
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

    let _e338 = (*d_1);
    param_32 = _e338;
    let _e339 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e339;
    let _e340 = face;
    if (_e340 < 2i) {
        let _e342 = face;
        if (_e342 == 0i) {
            let _e345 = (*d_1)[2u];
            local_5 = -(_e345);
        } else {
            let _e348 = (*d_1)[2u];
            local_5 = _e348;
        }
        let _e349 = local_5;
        let _e351 = (*d_1)[1u];
        let _e355 = (*d_1)[0u];
        st = (vec2<f32>(_e349, -(_e351)) / vec2(abs(_e355)));
    } else {
        let _e359 = face;
        if (_e359 < 4i) {
            let _e362 = (*d_1)[0u];
            let _e363 = face;
            if (_e363 == 2i) {
                let _e366 = (*d_1)[2u];
                local_6 = _e366;
            } else {
                let _e368 = (*d_1)[2u];
                local_6 = -(_e368);
            }
            let _e370 = local_6;
            let _e373 = (*d_1)[1u];
            st = (vec2<f32>(_e362, _e370) / vec2(abs(_e373)));
        } else {
            let _e377 = face;
            if (_e377 == 4i) {
                let _e380 = (*d_1)[0u];
                local_7 = _e380;
            } else {
                let _e382 = (*d_1)[0u];
                local_7 = -(_e382);
            }
            let _e384 = local_7;
            let _e386 = (*d_1)[1u];
            let _e390 = (*d_1)[2u];
            st = (vec2<f32>(_e384, -(_e386)) / vec2(abs(_e390)));
        }
    }
    let _e394 = face;
    let _e397 = st;
    param_33 = ((_e397 * 0.5f) + vec2(0.5f));
    let _e401 = (*pitch_1);
    param_34 = _e401;
    let _e402 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e394), 0f) + _e402);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e338 = (*area)[2u];
    side_1 = _e338;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e339 = i_1;
        let _e340 = (*level);
        if (_e339 < _e340) {
            let _e342 = side_1;
            let _e344 = firstRow;
            firstRow = (_e344 + (_e342 + 2f));
            let _e346 = side_1;
            side_1 = max((0.5f * _e346), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e349 = i_1;
            i_1 = (_e349 + 1i);
        }
    }
    let _e351 = side_1;
    let _e353 = (*d_2);
    param_35 = _e353;
    param_36 = (_e351 + 2f);
    let _e354 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    let _e355 = side_1;
    at_3 = (_e354 * (_e355 + 2f));
    let _e358 = (*area);
    let _e361 = at_3[0u];
    let _e363 = at_3[1u];
    let _e364 = firstRow;
    let _e368 = textureDimensions(environmentMapTexture, 0i);
    let _e372 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e358.xy + vec2<f32>(_e361, (_e363 + _e364))) / vec2<f32>(vec2<i32>(_e368))), 0f);
    return _e372;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_5: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_2: i32;
    var shake: vec3<f32>;
    var early: f32;
    var mirrored: vec3<f32>;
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
    var angle: f32;
    var stride: f32;
    var k: i32;
    var d_3: vec3<f32>;
    var rayFar: f32;
    var reach_1: f32;
    var param_40: vec4<f32>;
    var param_41: vec3<f32>;
    var param_42: i32;
    var local_9: f32;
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
    var before: f32;
    var param_49: vec4<f32>;
    var param_50: vec3<f32>;
    var param_51: i32;
    var jump: bool;
    var further: f32;
    var param_52: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: i32;
    var earlier: f32;
    var param_55: vec4<f32>;
    var param_56: vec3<f32>;
    var param_57: i32;
    var coneWidth: f32;
    var local_10: f32;
    var param_58: vec4<f32>;
    var param_59: vec3<f32>;
    var param_60: i32;
    var level_1: f32;
    var light_4: vec3<f32>;
    var param_61: vec4<f32>;
    var param_62: vec3<f32>;
    var param_63: i32;
    var param_64: vec4<f32>;
    var param_65: vec3<f32>;
    var param_66: i32;
    var phi_7676_: bool;
    var phi_8030_: bool;
    var phi_8134_: bool;
    var phi_8165_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e411 = liveSum;
        return _e411;
    }
    let _e415 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e415);
    shake = vec3<f32>(0f, 0f, 0f);
    let _e420 = unnamed_1.liveProbes[0i][1u];
    if (_e420 > 0.5f) {
        let _e422 = gl_FragCoord_1;
        let _e427 = unnamed_1.liveProbes[0i][1u];
        early = fract((52.982918f * fract(dot((_e422.xy + vec2((5.588238f * _e427))), vec2<f32>(0.06711056f, 0.00583715f)))));
        let _e435 = early;
        let _e439 = unnamed_1.liveProbes[0i][1u];
        shake = ((fract((vec3(_e435) + (vec3<f32>(0f, 0.7548777f, 0.5698403f) * _e439))) * 2f) - vec3(1f));
    }
    let _e447 = (*r);
    mirrored = _e447;
    i_2 = 0i;
    loop {
        let _e448 = i_2;
        if (_e448 < 4i) {
            let _e450 = i_2;
            let _e451 = count_2;
            let _e452 = (_e450 >= _e451);
            phi_7676_ = _e452;
            if !(_e452) {
                let _e455 = liveSum[3u];
                phi_7676_ = (_e455 >= 1f);
            }
            let _e458 = phi_7676_;
            if _e458 {
                break;
            }
            let _e459 = i_2;
            let _e464 = unnamed_1.liveProbes[(1i + (3i * _e459))];
            shape = _e464;
            let _e465 = i_2;
            let _e470 = unnamed_1.liveProbes[(2i + (3i * _e465))];
            size_1 = _e470;
            let _e471 = i_2;
            let _e476 = unnamed_1.liveProbes[(3i + (3i * _e471))];
            area_1 = _e476;
            let _e477 = size_1;
            let _e479 = world_1;
            let _e480 = shape;
            inside_2 = (_e477.xyz - abs((_e479 - _e480.xyz)));
            let _e486 = inside_2[0u];
            let _e488 = inside_2[1u];
            let _e490 = inside_2[2u];
            margin = min(_e486, min(_e488, _e490));
            let _e493 = margin;
            if (_e493 <= 0f) {
                continue;
            }
            let _e496 = shape[3u];
            if (_e496 > 0f) {
                let _e498 = margin;
                let _e500 = shape[3u];
                local_8 = min((_e498 / _e500), 1f);
            } else {
                local_8 = 1f;
            }
            let _e503 = local_8;
            let _e505 = liveSum[3u];
            w = min(_e503, (1f - _e505));
            let _e508 = world_1;
            let _e509 = shape;
            from_ = (_e508 - _e509.xyz);
            let _e512 = from_;
            let _e513 = (*n_5);
            let _e514 = from_;
            start = (_e512 + (_e513 * (0.02f + (0.01f * length(_e514)))));
            let _e520 = mirrored;
            let _e521 = shake;
            let _e524 = area_1[2u];
            (*r) = (_e520 + ((_e521 * 1.5f) / vec3(_e524)));
            let _e528 = (*r);
            let _e529 = (*n_5);
            let _e530 = mirrored;
            let _e531 = (*n_5);
            let _e534 = (*r);
            let _e535 = (*n_5);
            (*r) = normalize((_e528 + (_e529 * max((min(dot(_e530, _e531), 0.002f) - dot(_e534, _e535)), 0f))));
            let _e542 = start;
            away_1 = length(_e542);
            let _e544 = start;
            let _e545 = away_1;
            side_2 = (_e544 / vec3(_e545));
            let _e548 = (*r);
            let _e549 = (*r);
            let _e550 = side_2;
            let _e552 = side_2;
            across_1 = (_e548 - (_e552 * dot(_e549, _e550)));
            let _e555 = across_1;
            rayBend = length(_e555);
            let _e557 = rayBend;
            let _e558 = (*r);
            let _e559 = side_2;
            rayArc = atan2(_e557, dot(_e558, _e559));
            let _e562 = rayBend;
            let _e564 = across_1;
            across_1 = (_e564 / vec3(max(_e562, 0.0001f)));
            let _e567 = away_1;
            let _e568 = area_1;
            param_37 = _e568;
            let _e569 = side_2;
            param_38 = _e569;
            param_39 = 0i;
            let _e570 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_37), (&param_38), (&param_39));
            open_1 = ((_e567 * _e570.w) < 1.04f);
            let _e574 = open_1;
            rayHidden = !(_e574);
            last_1 = 0f;
            hit_1 = -1f;
            let _e577 = area_1[2u];
            texel_1 = (3f / _e577);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun = 0f;
            let _e579 = (*r);
            at_4 = _e579;
            angle = 0f;
            stride = 0.0125f;
            k = 0i;
            loop {
                let _e580 = k;
                if (_e580 < 56i) {
                    let _e582 = last_1;
                    let _e583 = rayArc;
                    if (_e582 >= _e583) {
                        break;
                    }
                    let _e585 = last_1;
                    let _e586 = stride;
                    let _e587 = rayArc;
                    let _e588 = last_1;
                    let _e590 = k;
                    let _e596 = rayArc;
                    angle = min((_e585 + max(_e586, ((_e587 - _e588) / f32((56i - _e590))))), _e596);
                    let _e598 = angle;
                    let _e600 = side_2;
                    let _e602 = angle;
                    let _e604 = across_1;
                    d_3 = ((_e600 * cos(_e598)) + (_e604 * sin(_e602)));
                    let _e607 = away_1;
                    let _e608 = rayBend;
                    let _e610 = rayArc;
                    let _e611 = angle;
                    rayFar = ((_e607 * _e608) / max(sin((_e610 - _e611)), 0.00001f));
                    let _e616 = rayFar;
                    let _e617 = area_1;
                    param_40 = _e617;
                    let _e618 = d_3;
                    param_41 = _e618;
                    param_42 = 0i;
                    let _e619 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_40), (&param_41), (&param_42));
                    reach_1 = (_e616 * _e619.w);
                    let _e622 = reach_1;
                    if (_e622 > 1.02f) {
                        local_9 = 0.036f;
                    } else {
                        let _e624 = reach_1;
                        local_9 = clamp((0.36f * (1f - _e624)), 0.0125f, 0.0714f);
                    }
                    let _e628 = local_9;
                    stride = _e628;
                    let _e629 = reach_1;
                    if (_e629 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e631 = d_3;
                        at_4 = _e631;
                    } else {
                        let _e632 = open_1;
                        if _e632 {
                            let _e633 = last_1;
                            lo_1 = _e633;
                            let _e634 = angle;
                            hi_1 = _e634;
                            b = 0i;
                            loop {
                                let _e635 = b;
                                if (_e635 < 5i) {
                                    let _e637 = lo_1;
                                    let _e638 = hi_1;
                                    mid = (0.5f * (_e637 + _e638));
                                    let _e641 = mid;
                                    let _e643 = side_2;
                                    let _e645 = mid;
                                    let _e647 = across_1;
                                    d_3 = ((_e643 * cos(_e641)) + (_e647 * sin(_e645)));
                                    let _e650 = away_1;
                                    let _e651 = rayBend;
                                    let _e653 = area_1;
                                    param_43 = _e653;
                                    let _e654 = d_3;
                                    param_44 = _e654;
                                    param_45 = 0i;
                                    let _e655 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_43), (&param_44), (&param_45));
                                    let _e658 = rayArc;
                                    let _e659 = mid;
                                    if (((_e650 * _e651) * _e655.w) > sin((_e658 - _e659))) {
                                        let _e663 = mid;
                                        hi_1 = _e663;
                                    } else {
                                        let _e664 = mid;
                                        lo_1 = _e664;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e665 = b;
                                    b = (_e665 + 1i);
                                }
                            }
                            let _e667 = hi_1;
                            let _e668 = texel_1;
                            let _e671 = side_2;
                            let _e673 = hi_1;
                            let _e674 = texel_1;
                            let _e677 = across_1;
                            let _e680 = area_1;
                            param_46 = _e680;
                            param_47 = ((_e671 * cos((_e667 + _e668))) + (_e677 * sin((_e673 + _e674))));
                            param_48 = 0i;
                            let _e681 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_46), (&param_47), (&param_48));
                            beyond_1 = _e681.w;
                            let _e683 = away_1;
                            let _e684 = hi_1;
                            let _e687 = rayArc;
                            let _e688 = hi_1;
                            rayRun = ((_e683 * sin(_e684)) / max(sin((_e687 - _e688)), 0.00001f));
                            let _e693 = hi_1;
                            let _e694 = texel_1;
                            let _e697 = side_2;
                            let _e699 = hi_1;
                            let _e700 = texel_1;
                            let _e703 = across_1;
                            at_4 = ((_e697 * cos((_e693 - _e694))) + (_e703 * sin((_e699 - _e700))));
                            let _e706 = area_1;
                            param_49 = _e706;
                            let _e707 = at_4;
                            param_50 = _e707;
                            param_51 = 0i;
                            let _e708 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_49), (&param_50), (&param_51));
                            before = _e708.w;
                            let _e710 = before;
                            let _e711 = beyond_1;
                            jump = (_e710 <= (0.85f * _e711));
                            let _e714 = jump;
                            let _e715 = !(_e714);
                            phi_8030_ = _e715;
                            if _e715 {
                                let _e716 = before;
                                let _e717 = beyond_1;
                                phi_8030_ = (_e716 < (0.97f * _e717));
                            }
                            let _e721 = phi_8030_;
                            if _e721 {
                                let _e722 = hi_1;
                                let _e723 = texel_1;
                                let _e727 = side_2;
                                let _e729 = hi_1;
                                let _e730 = texel_1;
                                let _e734 = across_1;
                                let _e737 = area_1;
                                param_52 = _e737;
                                param_53 = ((_e727 * cos((_e722 + (2f * _e723)))) + (_e734 * sin((_e729 + (2f * _e730)))));
                                param_54 = 0i;
                                let _e738 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_52), (&param_53), (&param_54));
                                further = _e738.w;
                                let _e740 = hi_1;
                                let _e741 = texel_1;
                                let _e745 = side_2;
                                let _e747 = hi_1;
                                let _e748 = texel_1;
                                let _e752 = across_1;
                                let _e755 = area_1;
                                param_55 = _e755;
                                param_56 = ((_e745 * cos((_e740 - (2f * _e741)))) + (_e752 * sin((_e747 - (2f * _e748)))));
                                param_57 = 0i;
                                let _e756 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_55), (&param_56), (&param_57));
                                earlier = _e756.w;
                                let _e758 = beyond_1;
                                let _e759 = before;
                                let _e761 = further;
                                let _e762 = beyond_1;
                                let _e765 = before;
                                let _e766 = earlier;
                                jump = ((_e758 - _e759) > (3f * max(abs((_e761 - _e762)), abs((_e765 - _e766)))));
                            }
                            let _e772 = jump;
                            if !(_e772) {
                                let _e774 = hi_1;
                                let _e776 = side_2;
                                let _e778 = hi_1;
                                let _e780 = across_1;
                                at_4 = ((_e776 * cos(_e774)) + (_e780 * sin(_e778)));
                                let _e783 = rayRun;
                                hit_1 = _e783;
                                break;
                            }
                            open_1 = false;
                            let _e784 = hi_1;
                            edge_1 = _e784;
                            let _e785 = beyond_1;
                            edgeFar = (1f / max(_e785, 0.0001f));
                            let _e788 = away_1;
                            let _e789 = rayBend;
                            let _e791 = rayArc;
                            let _e792 = hi_1;
                            let _e797 = edgeFar;
                            gap_1 = (((_e788 * _e789) / max(sin((_e791 - _e792)), 0.00001f)) - _e797);
                        }
                    }
                    let _e799 = open_1;
                    let _e800 = !(_e799);
                    phi_8134_ = _e800;
                    if _e800 {
                        let _e801 = gap_1;
                        let _e802 = angle;
                        let _e803 = edge_1;
                        let _e806 = edgeFar;
                        phi_8134_ = (_e801 < min(((0.7f * (_e802 - _e803)) * _e806), 1f));
                    }
                    let _e811 = phi_8134_;
                    if _e811 {
                        let _e812 = edge_1;
                        let _e813 = texel_1;
                        let _e816 = side_2;
                        let _e818 = edge_1;
                        let _e819 = texel_1;
                        let _e822 = across_1;
                        at_4 = ((_e816 * cos((_e812 + _e813))) + (_e822 * sin((_e818 + _e819))));
                        let _e825 = rayRun;
                        hit_1 = _e825;
                        break;
                    }
                    let _e826 = angle;
                    last_1 = _e826;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e827 = k;
                    k = (_e827 + 1i);
                }
            }
            let _e829 = rayHidden;
            phi_8165_ = _e829;
            if !(_e829) {
                let _e831 = open_1;
                let _e833 = hit_1;
                phi_8165_ = (!(_e831) && (_e833 < 0f));
            }
            let _e837 = phi_8165_;
            if _e837 {
                let _e838 = (*roughness_2);
                local_10 = max(_e838, 0.5f);
            } else {
                let _e840 = (*roughness_2);
                local_10 = _e840;
            }
            let _e841 = local_10;
            coneWidth = _e841;
            let _e842 = hit_1;
            if (_e842 >= 0f) {
                let _e844 = (*roughness_2);
                let _e845 = hit_1;
                let _e846 = area_1;
                param_58 = _e846;
                let _e847 = at_4;
                param_59 = _e847;
                param_60 = 0i;
                let _e848 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_58), (&param_59), (&param_60));
                coneWidth = min((_e844 * sqrt(min((_e845 * _e848.w), 4f))), 1f);
            }
            let _e855 = coneWidth;
            level_1 = (5f * _e855);
            let _e857 = level_1;
            let _e860 = area_1;
            param_61 = _e860;
            let _e861 = at_4;
            param_62 = _e861;
            param_63 = i32(floor(_e857));
            let _e862 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_61), (&param_62), (&param_63));
            let _e864 = level_1;
            let _e867 = area_1;
            param_64 = _e867;
            let _e868 = at_4;
            param_65 = _e868;
            param_66 = i32(ceil(_e864));
            let _e869 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_64), (&param_65), (&param_66));
            let _e871 = level_1;
            light_4 = mix(_e862.xyz, _e869.xyz, vec3(fract(_e871)));
            let _e875 = light_4;
            let _e877 = size_1[3u];
            let _e878 = (_e875 * _e877);
            let _e883 = w;
            let _e885 = liveSum;
            liveSum = (_e885 + (vec4<f32>(_e878.x, _e878.y, _e878.z, 1f) * _e883));
            continue;
        } else {
            break;
        }
        continuing {
            let _e887 = i_2;
            i_2 = (_e887 + 1i);
        }
    }
    let _e889 = liveSum;
    return _e889;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_67: vec3<f32>;
    var param_68: f32;

    let _e337 = unnamed_1.localLights[0i][2u];
    c_5 = _e337;
    let _e341 = unnamed_1.localLights[0i][3u];
    s = _e341;
    let _e342 = c_5;
    let _e344 = (*direction)[0u];
    let _e346 = s;
    let _e348 = (*direction)[2u];
    let _e352 = (*direction)[1u];
    let _e353 = s;
    let _e355 = (*direction)[0u];
    let _e357 = c_5;
    let _e359 = (*direction)[2u];
    param_67 = vec3<f32>(((_e342 * _e344) - (_e346 * _e348)), _e352, ((_e353 * _e355) + (_e357 * _e359)));
    let _e363 = (*pitch_2);
    param_68 = _e363;
    let _e364 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_67), (&param_68));
    return _e364;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e331 = (*face_1);
    let _e332 = (*layer_2);
    let _e337 = (*grid);
    let _e339 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e331 + vec2<f32>(0f, (6f + (8f * _e332)))) / _e337), 0f);
    return _e339.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_3: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e335 = (*roughness_3);
    row = (_e335 * 5f);
    let _e337 = (*face_2);
    let _e338 = row;
    let _e340 = (*layer_3);
    lo_2 = (_e337 + vec2<f32>(0f, (floor(_e338) + (8f * _e340))));
    let _e345 = (*face_2);
    let _e346 = row;
    let _e348 = (*layer_3);
    hi_2 = (_e345 + vec2<f32>(0f, (ceil(_e346) + (8f * _e348))));
    let _e353 = lo_2;
    let _e354 = (*grid_1);
    let _e356 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e353 / _e354), 0f);
    let _e358 = hi_2;
    let _e359 = (*grid_1);
    let _e361 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e358 / _e359), 0f);
    let _e363 = row;
    return mix(_e356.xyz, _e361.xyz, vec3(fract(_e363)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e338 = (*i_3);
    let _e343 = unnamed_1.reflectionData[(4i + (2i * _e338))];
    center = _e343.xyz;
    let _e345 = (*i_3);
    let _e350 = unnamed_1.reflectionData[(5i + (2i * _e345))];
    extents = _e350.xyz;
    let _e352 = center;
    let _e353 = extents;
    let _e355 = (*p_2);
    low = ((_e352 - _e353) - _e355);
    let _e357 = center;
    let _e358 = extents;
    let _e360 = (*p_2);
    high = ((_e357 + _e358) - _e360);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e362 = axis;
        if (_e362 < 3i) {
            let _e364 = axis;
            let _e366 = (*r_1)[_e364];
            if (abs(_e366) >= 0.000001f) {
                let _e369 = t;
                let _e370 = axis;
                let _e372 = low[_e370];
                let _e373 = axis;
                let _e375 = (*r_1)[_e373];
                let _e377 = axis;
                let _e379 = high[_e377];
                let _e380 = axis;
                let _e382 = (*r_1)[_e380];
                t = min(_e369, max((_e372 / _e375), (_e379 / _e382)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e386 = axis;
            axis = (_e386 + 1i);
        }
    }
    let _e388 = t;
    if (_e388 < 100000000000000000000000000000f) {
        let _e390 = (*p_2);
        let _e391 = (*r_1);
        let _e392 = t;
        let _e396 = center;
        local_11 = ((_e390 + (_e391 * max(_e392, 0f))) - _e396);
    } else {
        let _e398 = (*r_1);
        local_11 = _e398;
    }
    let _e399 = local_11;
    return _e399;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_12: f32;

    let _e335 = (*i_4);
    let _e340 = unnamed_1.reflectionData[(4i + (2i * _e335))];
    shape_1 = _e340;
    let _e341 = (*i_4);
    let _e346 = unnamed_1.reflectionData[(5i + (2i * _e341))];
    size_2 = _e346;
    let _e347 = size_2;
    let _e349 = (*p_3);
    let _e350 = shape_1;
    inside_3 = (_e347.xyz - abs((_e349 - _e350.xyz)));
    let _e356 = inside_3[0u];
    let _e358 = inside_3[1u];
    let _e360 = inside_3[2u];
    margin_1 = min(_e356, min(_e358, _e360));
    let _e363 = margin_1;
    if (_e363 <= 0f) {
        return 0f;
    }
    let _e366 = shape_1[3u];
    if (_e366 > 0f) {
        let _e368 = margin_1;
        let _e370 = shape_1[3u];
        local_12 = min((_e368 / _e370), 1f);
    } else {
        local_12 = 1f;
    }
    let _e373 = local_12;
    return _e373;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e331 = (*d_4);
    a_1 = abs(_e331);
    let _e333 = (*d_4);
    let _e336 = a_1[0u];
    let _e338 = a_1[1u];
    let _e341 = a_1[2u];
    p_4 = (_e333.xy / vec2(((_e336 + _e338) + _e341)));
    let _e346 = (*d_4)[2u];
    if (_e346 < 0f) {
        let _e348 = p_4;
        let _e354 = p_4[0u];
        let _e358 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e348.yx)) * vec2<f32>(select(-1f, 1f, (_e354 >= 0f)), select(-1f, 1f, (_e358 >= 0f))));
    }
    let _e363 = p_4;
    return ((_e363 * 0.5f) + vec2(0.5f));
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
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;
    var away_2: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_74: i32;
    var param_75: i32;
    var param_76: i32;
    var param_77: i32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;
    var param_81: i32;

    let _e376 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e376.xyz);
    let _e380 = count_3[0u];
    if (_e380 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e384 = unnamed_1.bakedLight[2i];
    spacing = _e384.xyz;
    let _e386 = count_3;
    last_2 = vec3<f32>((_e386 - vec3(1i)));
    let _e390 = world_1;
    let _e393 = unnamed_1.bakedLight[1i];
    let _e396 = spacing;
    cell_1 = ((_e390 - _e393.xyz) / _e396);
    let _e398 = cell_1;
    let _e400 = cell_1;
    let _e401 = last_2;
    beyond_2 = max(max(-(_e398), (_e400 - _e401)), vec3<f32>(0f, 0f, 0f));
    let _e406 = beyond_2[0u];
    let _e408 = beyond_2[1u];
    let _e410 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e406, max(_e408, _e410)))), 1f);
    let _e416 = inside_4;
    if (_e416 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e419 = spacing[0u];
    let _e421 = spacing[1u];
    let _e423 = spacing[2u];
    nearest = min(_e419, min(_e421, _e423));
    let _e426 = world_1;
    let _e427 = (*n_6);
    let _e429 = (*v_2);
    let _e433 = nearest;
    from_1 = (_e426 + ((((_e427 * 0.6f) + (_e429 * 0.4f)) * 0.25f) * _e433));
    let _e436 = cell_1;
    let _e438 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e436), vec3<f32>(0f, 0f, 0f), _e438));
    let _e441 = cell_1;
    let _e442 = low_1;
    part = clamp((_e441 - vec3<f32>(_e442)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e449 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e449) / 8i);
    let _e452 = (*n_6);
    across_2 = vec4<f32>(1f, _e452.x, _e452.y, _e452.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e457 = i_5;
        if (_e457 < 8i) {
            let _e459 = i_5;
            let _e461 = i_5;
            let _e465 = i_5;
            corner = vec3<i32>((_e459 & 1i), ((_e461 >> u32(1i)) & 1i), (_e465 >> u32(2i)));
            let _e469 = part;
            let _e472 = part;
            let _e473 = corner;
            share = mix((vec3(1f) - _e469), _e472, vec3<f32>(_e473));
            let _e477 = share[0u];
            let _e479 = share[1u];
            let _e482 = share[2u];
            weight = ((_e477 * _e479) * _e482);
            let _e484 = weight;
            if (_e484 < 0.0001f) {
                continue;
            }
            let _e486 = low_1;
            let _e487 = corner;
            let _e489 = count_3;
            at_5 = min((_e486 + _e487), (_e489 - vec3(1i)));
            let _e494 = at_5[2u];
            let _e496 = count_3[1u];
            let _e499 = at_5[1u];
            let _e502 = count_3[0u];
            let _e505 = at_5[0u];
            index_1 = ((((_e494 * _e496) + _e499) * _e502) + _e505);
            let _e507 = index_1;
            let _e508 = columns_1;
            x_2 = ((_e507 - (i32(floor((f32(_e507) / f32(_e508)))) * _e508)) * 8i);
            let _e520 = unnamed_1.bakedLight[1i][3u];
            let _e522 = index_1;
            let _e523 = columns_1;
            y_2 = (i32(_e520) + ((_e522 / _e523) * 9i));
            let _e529 = unnamed_1.bakedLight[1i];
            let _e531 = at_5;
            let _e533 = spacing;
            probe = (_e529.xyz + (vec3<f32>(_e531) * _e533));
            let _e536 = probe;
            let _e537 = world_1;
            param_69 = (_e536 - _e537);
            let _e539 = (*n_6);
            param_70 = _e539;
            let _e540 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_69), (&param_70));
            let _e541 = (*n_6);
            facing = ((0.5f * dot(_e540, _e541)) + 0.5f);
            let _e545 = facing;
            let _e546 = facing;
            let _e549 = weight;
            weight = (_e549 * ((_e545 * _e546) + 0.05f));
            let _e551 = from_1;
            let _e552 = probe;
            away_2 = (_e551 - _e552);
            let _e554 = away_2;
            range = length(_e554);
            let _e556 = x_2;
            let _e558 = y_2;
            let _e564 = away_2;
            param_71 = _e564;
            let _e565 = (*n_6);
            param_72 = _e565;
            let _e566 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_71), (&param_72));
            param_73 = _e566;
            let _e567 = octahedral_u0028_vf3_u003b((&param_73));
            tile = ((vec2<f32>(f32(_e556), f32((_e558 + 1i))) + vec2(1f)) + (_e567 * 6f));
            let _e572 = unnamed_1.bakedLight[0i];
            let _e574 = tile;
            let _e576 = textureDimensions(environmentMapTexture, 0i);
            let _e580 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e572.xy + _e574) / vec2<f32>(vec2<i32>(_e576))), 0f);
            moments = _e580.xy;
            let _e582 = range;
            let _e584 = moments[0u];
            if (_e582 > _e584) {
                let _e587 = moments[1u];
                let _e589 = moments[0u];
                let _e591 = moments[0u];
                variance = abs((_e587 - (_e589 * _e591)));
                let _e595 = range;
                let _e597 = moments[0u];
                past = (_e595 - _e597);
                let _e599 = variance;
                let _e600 = variance;
                let _e601 = past;
                let _e602 = past;
                seen = (_e599 / max((_e600 + (_e601 * _e602)), 0.00000001f));
                let _e607 = seen;
                let _e608 = seen;
                let _e610 = seen;
                let _e613 = weight;
                weight = (_e613 * max(((_e607 * _e608) * _e610), 0.0001f));
            }
            let _e615 = x_2;
            param_74 = (_e615 + 3i);
            let _e617 = y_2;
            param_75 = _e617;
            let _e618 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_74), (&param_75));
            if (_e618.x < 0.5f) {
                let _e621 = weight;
                weight = (_e621 * 0.001f);
            }
            let _e623 = weight;
            let _e624 = x_2;
            param_76 = _e624;
            let _e625 = y_2;
            param_77 = _e625;
            let _e626 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_76), (&param_77));
            let _e627 = across_2;
            let _e629 = x_2;
            param_78 = (_e629 + 1i);
            let _e631 = y_2;
            param_79 = _e631;
            let _e632 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_78), (&param_79));
            let _e633 = across_2;
            let _e635 = x_2;
            param_80 = (_e635 + 2i);
            let _e637 = y_2;
            param_81 = _e637;
            let _e638 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_80), (&param_81));
            let _e639 = across_2;
            let _e644 = light_5;
            light_5 = (_e644 + (max(vec3<f32>(dot(_e626, _e627), dot(_e632, _e633), dot(_e638, _e639)), vec3<f32>(0f, 0f, 0f)) * _e623));
            let _e646 = weight;
            let _e647 = total;
            total = (_e647 + _e646);
            continue;
        } else {
            break;
        }
        continuing {
            let _e649 = i_5;
            i_5 = (_e649 + 1i);
        }
    }
    let _e651 = light_5;
    let _e652 = total;
    let _e655 = (_e651 / vec3(max(_e652, 0.000000000001f)));
    let _e656 = inside_4;
    return vec4<f32>(_e655.x, _e655.y, _e655.z, _e656);
}

fn lightmapLight_u0028_vf3_u003b(n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_82: i32;
    var param_83: i32;
    var at_6: vec2<f32>;
    var size_3: vec2<f32>;
    var light_6: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;

    let _e342 = lightmapCoord_1[2u];
    chart = i32((_e342 + 0.5f));
    let _e348 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e348);
    let _e350 = chart;
    let _e351 = width;
    let _e362 = unnamed_1.bakedLight[2i][3u];
    let _e364 = chart;
    let _e365 = width;
    param_82 = (_e350 - (i32(floor((f32(_e350) / f32(_e351)))) * _e351));
    param_83 = (i32(_e362) + (_e364 / _e365));
    let _e368 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
    place = _e368;
    let _e371 = unnamed_1.bakedLight[0i];
    let _e373 = place;
    let _e378 = lightmapCoord_1;
    let _e381 = place;
    at_6 = (((_e371.xy + _e373.xy) + vec2(0.5f)) + (clamp(_e378.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e381.zw - vec2(1f))));
    let _e387 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e387));
    let _e390 = at_6;
    let _e391 = size_3;
    let _e393 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e390 / _e391), 0f);
    light_6 = _e393.xyz;
    let _e395 = at_6;
    let _e399 = unnamed_1.bakedLight[0i][3u];
    let _e402 = size_3;
    let _e404 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e395 + vec2<f32>(0f, _e399)) / _e402), 0f);
    from_2 = _e404.xyz;
    let _e406 = from_2;
    let _e407 = surfaceNormal_1;
    param_84 = _e407;
    let _e408 = (*n_7);
    param_85 = _e408;
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_84), (&param_85));
    flatLight = (1f + max(dot(_e406, _e409), 0f));
    let _e413 = light_6;
    let _e414 = from_2;
    let _e415 = (*n_7);
    let _e418 = flatLight;
    return (_e413 * clamp(((1f + dot(_e414, _e415)) / _e418), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var phi_7526_: bool;

    phi_7526_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e338 = unnamed_1.bakedLight[0i][2u];
        phi_7526_ = (_e338 < 0.5f);
    }
    let _e341 = phi_7526_;
    if _e341 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e344 = unnamed_1.skyLight[1i];
    let _e345 = _e344.xyz;
    let _e351 = lightmapCoord_1[2u];
    if (_e351 > -0.5f) {
        let _e353 = (*n_8);
        param_86 = _e353;
        let _e354 = lightmapLight_u0028_vf3_u003b((&param_86));
        local_13 = vec4<f32>(_e354.x, _e354.y, _e354.z, 1f);
    } else {
        let _e359 = (*n_8);
        param_87 = _e359;
        let _e360 = (*v_3);
        param_88 = _e360;
        let _e361 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_87), (&param_88));
        local_13 = _e361;
    }
    let _e362 = local_13;
    return (vec4<f32>(_e345.x, _e345.y, _e345.z, 1f) * _e362);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7011_: bool;

    phi_7011_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e332 = unnamed_1.reflectionData[3i][0u];
        phi_7011_ = (_e332 < 0.5f);
    }
    let _e335 = phi_7011_;
    if _e335 {
        return 1f;
    }
    let _e336 = gl_FragCoord_1;
    let _e339 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e336.xy), 0i);
    return _e339.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e330 = (*ndc_1);
    uv_3 = ((_e330.xy * 0.5f) + vec2(0.5f));
    let _e336 = uv_3[1u];
    uv_3[1u] = (1f - _e336);
    let _e339 = uv_3;
    return _e339;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_4: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early_1: f32;
    var local_14: f32;
    var last_3: f32;
    var found: f32;
    var k_1: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_5: f32;
    var param_89: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid_1: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_6: f32;
    var param_90: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_91: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before_1: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_92: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_93: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6387_: bool;
    var phi_6394_: bool;
    var phi_6402_: bool;
    var phi_6409_: bool;
    var phi_6567_: bool;
    var phi_6588_: bool;

    let _e387 = unnamed_1.reflectionData[0i];
    settings = _e387;
    let _e390 = unnamed_1.reflectionData[1i];
    history = _e390;
    phi_6387_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e395 = unnamed_1.reflectionData[3i][1u];
        phi_6387_ = (_e395 < 0.5f);
    }
    let _e398 = phi_6387_;
    phi_6394_ = _e398;
    if !(_e398) {
        let _e401 = history[2u];
        phi_6394_ = (_e401 < 0.5f);
    }
    let _e404 = phi_6394_;
    phi_6402_ = _e404;
    if !(_e404) {
        let _e406 = (*roughness_4);
        let _e408 = history[0u];
        phi_6402_ = (_e406 >= _e408);
    }
    let _e411 = phi_6402_;
    phi_6409_ = _e411;
    if !(_e411) {
        let _e414 = settings[0u];
        phi_6409_ = (_e414 <= 0f);
    }
    let _e417 = phi_6409_;
    if _e417 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e418 = (*v_4);
    let _e420 = (*n_9);
    r_2 = reflect(-(_e418), _e420);
    let _e423 = history[0u];
    let _e426 = history[0u];
    let _e427 = (*roughness_4);
    let _e430 = r_2;
    let _e431 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e423), _e426, _e427)) * (1f - smoothstep(0.55f, 0.9f, dot(_e430, _e431))));
    let _e436 = fade;
    if (_e436 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e439 = settings[1u];
    reach_2 = _e439;
    let _e441 = settings[3u];
    thickness = _e441;
    let _e443 = settings[2u];
    steps = i32(_e443);
    let _e446 = unnamed.camera;
    let _e448 = world_1;
    eyeDistance = distance(_e446.xyz, _e448);
    let _e450 = world_1;
    let _e451 = (*n_9);
    let _e452 = eyeDistance;
    start_1 = (_e450 + (_e451 * max(0.01f, (0.002f * _e452))));
    let _e459 = unnamed_1.reflectionMatrices[0i];
    let _e460 = start_1;
    origin = (_e459 * vec4<f32>(_e460.x, _e460.y, _e460.z, 1f));
    let _e468 = unnamed_1.reflectionMatrices[0i];
    let _e469 = r_2;
    along = (_e468 * vec4<f32>(_e469.x, _e469.y, _e469.z, 0f));
    let _e476 = history[1u];
    if (_e476 < 0f) {
        local_14 = 0f;
    } else {
        let _e478 = gl_FragCoord_1;
        let _e481 = history[1u];
        local_14 = fract((52.982918f * fract(dot((_e478.xy + vec2((5.588238f * _e481))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e489 = local_14;
    early_1 = _e489;
    last_3 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e490 = k_1;
        if (_e490 <= 64i) {
            let _e492 = k_1;
            let _e493 = steps;
            if (_e492 > _e493) {
                break;
            }
            let _e495 = k_1;
            let _e497 = early_1;
            let _e499 = steps;
            f_1 = ((f32(_e495) - _e497) / f32(_e499));
            let _e502 = reach_2;
            let _e503 = f_1;
            let _e505 = f_1;
            t_1 = ((_e502 * _e503) * _e505);
            let _e507 = origin;
            let _e508 = along;
            let _e509 = t_1;
            clip = (_e507 + (_e508 * _e509));
            let _e513 = clip[3u];
            if (_e513 <= 0f) {
                break;
            }
            let _e515 = clip;
            let _e518 = clip[3u];
            ndc_2 = (_e515.xyz / vec3(_e518));
            let _e521 = ndc_2;
            let _e525 = any((abs(_e521.xy) > vec2<f32>(1f, 1f)));
            phi_6567_ = _e525;
            if !(_e525) {
                let _e528 = ndc_2[2u];
                phi_6567_ = (_e528 < 0f);
            }
            let _e531 = phi_6567_;
            if _e531 {
                break;
            }
            let _e532 = ndc_2;
            param_89 = _e532;
            let _e533 = historyUV_u0028_vf3_u003b((&param_89));
            let _e534 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e533, 0f);
            d_5 = _e534.x;
            let _e536 = d_5;
            let _e537 = (_e536 > 0f);
            phi_6588_ = _e537;
            if _e537 {
                let _e538 = d_5;
                let _e540 = ndc_2[2u];
                phi_6588_ = (_e538 > _e540);
            }
            let _e543 = phi_6588_;
            if _e543 {
                let _e546 = unnamed_1.reflectionMatrices[1i];
                let _e547 = ndc_2;
                let _e548 = _e547.xy;
                let _e549 = d_5;
                h_1 = (_e546 * vec4<f32>(_e548.x, _e548.y, _e549, 1f));
                let _e555 = unnamed.camera;
                let _e557 = start_1;
                let _e558 = r_2;
                let _e559 = t_1;
                let _e564 = unnamed.camera;
                let _e566 = h_1;
                let _e569 = h_1[3u];
                gap_2 = (distance(_e555.xyz, (_e557 + (_e558 * _e559))) - distance(_e564.xyz, (_e566.xyz / vec3(_e569))));
                let _e574 = gap_2;
                let _e575 = thickness;
                let _e576 = t_1;
                let _e577 = last_3;
                if (_e574 < (_e575 + (_e576 - _e577))) {
                    let _e581 = t_1;
                    found = _e581;
                    break;
                }
            }
            let _e582 = t_1;
            last_3 = _e582;
            continue;
        } else {
            break;
        }
        continuing {
            let _e583 = k_1;
            k_1 = (_e583 + 1i);
        }
    }
    let _e585 = found;
    if (_e585 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e587 = last_3;
    lo_3 = _e587;
    let _e588 = found;
    hi_3 = _e588;
    k_2 = 0i;
    loop {
        let _e589 = k_2;
        if (_e589 < 6i) {
            let _e591 = lo_3;
            let _e592 = hi_3;
            mid_1 = (0.5f * (_e591 + _e592));
            let _e595 = origin;
            let _e596 = along;
            let _e597 = mid_1;
            clip_1 = (_e595 + (_e596 * _e597));
            let _e600 = clip_1;
            let _e603 = clip_1[3u];
            ndc_3 = (_e600.xyz / vec3(_e603));
            let _e606 = ndc_3;
            param_90 = _e606;
            let _e607 = historyUV_u0028_vf3_u003b((&param_90));
            let _e608 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e607, 0f);
            d_6 = _e608.x;
            let _e610 = d_6;
            let _e612 = ndc_3[2u];
            if (_e610 > _e612) {
                let _e614 = mid_1;
                hi_3 = _e614;
            } else {
                let _e615 = mid_1;
                lo_3 = _e615;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e616 = k_2;
            k_2 = (_e616 + 1i);
        }
    }
    let _e618 = origin;
    let _e619 = along;
    let _e620 = hi_3;
    clip_2 = (_e618 + (_e619 * _e620));
    let _e623 = clip_2;
    let _e626 = clip_2[3u];
    ndc_4 = (_e623.xyz / vec3(_e626));
    let _e629 = ndc_4;
    param_91 = _e629;
    let _e630 = historyUV_u0028_vf3_u003b((&param_91));
    uv_4 = _e630;
    let _e631 = uv_4;
    let _e632 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e631, 0f);
    d_7 = _e632.x;
    let _e634 = d_7;
    if (_e634 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e638 = unnamed_1.reflectionMatrices[1i];
    let _e639 = ndc_4;
    let _e640 = _e639.xy;
    let _e641 = d_7;
    h_2 = (_e638 * vec4<f32>(_e640.x, _e640.y, _e641, 1f));
    let _e646 = h_2;
    let _e649 = h_2[3u];
    hit_2 = (_e646.xyz / vec3(_e649));
    let _e654 = unnamed_1.reflectionMatrices[2i];
    let _e655 = hit_2;
    before_1 = (_e654 * vec4<f32>(_e655.x, _e655.y, _e655.z, 1f));
    let _e662 = before_1[3u];
    if (_e662 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e664 = before_1;
    let _e667 = before_1[3u];
    previous = (_e664.xyz / vec3(_e667));
    let _e670 = previous;
    if any((abs(_e670.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e675 = previous;
    param_92 = _e675;
    let _e676 = historyUV_u0028_vf3_u003b((&param_92));
    back = _e676;
    let _e677 = back;
    let _e678 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e677, 0f);
    pd = _e678.x;
    let _e680 = pd;
    if (_e680 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e684 = unnamed_1.reflectionMatrices[3i];
    let _e685 = previous;
    let _e686 = _e685.xy;
    let _e687 = pd;
    ph = (_e684 * vec4<f32>(_e686.x, _e686.y, _e687, 1f));
    let _e692 = thickness;
    let _e695 = unnamed.camera;
    let _e697 = hit_2;
    tolerance = max((0.5f * _e692), (0.02f * distance(_e695.xyz, _e697)));
    let _e701 = ph;
    let _e704 = ph[3u];
    let _e707 = hit_2;
    let _e709 = tolerance;
    if (distance((_e701.xyz / vec3(_e704)), _e707) > _e709) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e711 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e711));
    let _e714 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e714));
    let _e719 = back;
    let _e720 = size_4;
    let _e723 = limit_1;
    let _e725 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e719, (vec2(0.5f) / _e720), _e723), 0f);
    c_6 = _e725.xyz;
    let _e727 = (*roughness_4);
    let _e728 = (*roughness_4);
    let _e730 = hi_3;
    let _e733 = unnamed.camera;
    let _e735 = hit_2;
    spread = min((((_e727 * _e728) * _e730) / max(distance(_e733.xyz, _e735), 0.1f)), 0.05f);
    let _e740 = spread;
    let _e742 = size_4[1u];
    if ((_e740 * _e742) >= 1f) {
        let _e745 = spread;
        let _e747 = size_4[1u];
        let _e750 = size_4[0u];
        let _e752 = spread;
        o = vec2<f32>(((_e745 * _e747) / _e750), _e752);
        let _e754 = back;
        let _e755 = o;
        let _e757 = size_4;
        let _e760 = limit_1;
        let _e762 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e754 + _e755), (vec2(0.5f) / _e757), _e760), 0f);
        let _e764 = c_6;
        c_6 = (_e764 + _e762.xyz);
        let _e766 = back;
        let _e767 = o;
        let _e769 = size_4;
        let _e772 = limit_1;
        let _e774 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e766 - _e767), (vec2(0.5f) / _e769), _e772), 0f);
        let _e776 = c_6;
        c_6 = (_e776 + _e774.xyz);
        let _e778 = back;
        let _e780 = o[0u];
        let _e782 = o[1u];
        let _e786 = size_4;
        let _e789 = limit_1;
        let _e791 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e778 + vec2<f32>(_e780, -(_e782))), (vec2(0.5f) / _e786), _e789), 0f);
        let _e793 = c_6;
        c_6 = (_e793 + _e791.xyz);
        let _e795 = back;
        let _e797 = o[0u];
        let _e800 = o[1u];
        let _e803 = size_4;
        let _e806 = limit_1;
        let _e808 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e795 + vec2<f32>(-(_e797), _e800)), (vec2(0.5f) / _e803), _e806), 0f);
        let _e810 = c_6;
        c_6 = (_e810 + _e808.xyz);
        let _e812 = c_6;
        c_6 = (_e812 * 0.2f);
    }
    let _e815 = surfaceMode[1u];
    if (_e815 < 0.5f) {
        let _e817 = c_6;
        param_93 = _e817;
        let _e818 = srgbToLinear_u0028_vf3_u003b((&param_93));
        c_6 = _e818;
    }
    let _e821 = unnamed.sun[3u];
    let _e823 = c_6;
    c_6 = (_e823 / vec3(max(_e821, 0.000001f)));
    let _e826 = uv_4;
    let _e827 = uv_4;
    let _e831 = back;
    let _e832 = back;
    edge_2 = min(min(_e826, (vec2(1f) - _e827)), min(_e831, (vec2(1f) - _e832)));
    let _e837 = fade;
    let _e839 = edge_2[0u];
    let _e841 = edge_2[1u];
    confidence = (_e837 * smoothstep(0f, 0.06f, min(_e839, _e841)));
    let _e845 = hi_3;
    let _e846 = reach_2;
    let _e850 = confidence;
    confidence = (_e850 * (1f - smoothstep(0.75f, 1f, (_e845 / _e846))));
    let _e852 = c_6;
    let _e853 = max(_e852, vec3<f32>(0f, 0f, 0f));
    let _e854 = confidence;
    let _e856 = settings[0u];
    return vec4<f32>(_e853.x, _e853.y, _e853.z, (_e854 * _e856));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_1: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: f32;
    var baked: vec4<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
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
    var param_99: i32;
    var param_100: vec3<f32>;
    var scale: f32;
    var param_101: i32;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var param_106: vec2<f32>;
    var param_107: f32;
    var param_108: f32;
    var param_109: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;
    var param_112: vec2<f32>;
    var param_113: f32;
    var param_114: vec2<f32>;
    var param_115: vec3<f32>;
    var param_116: f32;
    var param_117: vec2<f32>;
    var param_118: f32;
    var param_119: f32;
    var param_120: vec2<f32>;
    var param_121: vec3<f32>;
    var param_122: f32;
    var param_123: vec2<f32>;
    var param_124: f32;
    var param_125: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: f32;
    var lut: vec2<f32>;
    var param_129: vec2<f32>;
    var param_130: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e402 = unnamed_1.localLights[0i][1u];
    intensity = _e402;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e403 = (*n_10);
    param_94 = _e403;
    let _e404 = (*v_5);
    param_95 = _e404;
    let _e405 = (*roughness_5);
    param_96 = _e405;
    let _e406 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_94), (&param_95), (&param_96));
    traced = _e406;
    let _e407 = screenOcclusion_u0028_();
    let _e408 = (*ao_1);
    (*ao_1) = (_e408 * _e407);
    let _e410 = (*n_10);
    param_97 = _e410;
    let _e411 = (*v_5);
    param_98 = _e411;
    let _e412 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_97), (&param_98));
    baked = _e412;
    let _e413 = intensity;
    if (_e413 < 0f) {
        let _e415 = baked;
        let _e418 = baked[3u];
        let _e421 = (*base_2);
        let _e423 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e415.xyz, vec3(_e418)) * _e421) * (1f - _e423));
        let _e427 = traced[3u];
        if (_e427 > 0f) {
            let _e429 = (*n_10);
            let _e430 = (*v_5);
            nv = clamp(dot(_e429, _e430), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e433 = (*roughness_5);
            let _e434 = c0_;
            let _e436 = c1_;
            q_1 = ((_e434 * _e433) + _e436);
            let _e439 = q_1[0u];
            let _e441 = q_1[0u];
            let _e443 = nv;
            let _e448 = q_1[0u];
            let _e451 = q_1[1u];
            a004_ = ((min((_e439 * _e441), exp2((-9.28f * _e443))) * _e448) + _e451);
            let _e453 = a004_;
            let _e455 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e453) + _e455.zw);
            let _e458 = traced;
            let _e461 = traced[3u];
            let _e463 = (*base_2);
            let _e464 = (*metallic_1);
            let _e468 = ab[0u];
            let _e471 = ab[1u];
            let _e472 = (*metallic_1);
            let _e478 = (*ao_1);
            (*reflection_1) = (((_e458.xyz * _e461) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e463, vec3(_e464)) * _e468) + vec3((_e471 * mix(1f, 1f, _e472))))) * _e478);
        }
        let _e480 = ambient;
        let _e481 = (*ao_1);
        let _e483 = (*reflection_1);
        return ((_e480 * _e481) + _e483);
    }
    let _e488 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e488, 1f);
    let _e490 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e490));
    let _e493 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e493).x) / 6f);
    let _e501 = unnamed_1.bakedLight[3i][3u];
    if (_e501 > 0f) {
        let _e506 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e506;
        let _e507 = textureDimensions(environmentMapTexture, 0i);
        let _e510 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e507)) / vec2(_e510));
    }
    let _e513 = (*v_5);
    let _e515 = (*n_10);
    r_3 = reflect(-(_e513), _e515);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e520 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e520);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e522 = i_6;
        if (_e522 < 4i) {
            let _e524 = i_6;
            let _e525 = probes;
            let _e527 = rest;
            if ((_e524 >= _e525) || (_e527 <= 0f)) {
                break;
            }
            let _e530 = i_6;
            param_99 = _e530;
            let _e531 = world_1;
            param_100 = _e531;
            let _e532 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_99), (&param_100));
            let _e533 = rest;
            w_1 = min(_e532, _e533);
            let _e535 = w_1;
            if (_e535 <= 0f) {
                continue;
            }
            let _e537 = w_1;
            let _e538 = i_6;
            let _e544 = unnamed_1.reflectionData[(5i + (2i * _e538))][3u];
            scale = (_e537 * _e544);
            let _e546 = scale;
            let _e547 = i_6;
            param_101 = _e547;
            let _e548 = world_1;
            param_102 = _e548;
            let _e549 = r_3;
            param_103 = _e549;
            let _e550 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_101), (&param_102), (&param_103));
            param_104 = _e550;
            let _e551 = pitch_3;
            param_105 = _e551;
            let _e552 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_104), (&param_105));
            let _e553 = i_6;
            param_106 = _e552;
            param_107 = f32((_e553 + 1i));
            let _e556 = (*roughness_5);
            param_108 = _e556;
            let _e557 = grid_2;
            param_109 = _e557;
            let _e558 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_106), (&param_107), (&param_108), (&param_109));
            let _e560 = prefiltered;
            prefiltered = (_e560 + (_e558 * _e546));
            let _e562 = scale;
            let _e563 = (*n_10);
            param_110 = _e563;
            let _e564 = pitch_3;
            param_111 = _e564;
            let _e565 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
            let _e566 = i_6;
            param_112 = _e565;
            param_113 = f32((_e566 + 1i));
            let _e569 = grid_2;
            param_114 = _e569;
            let _e570 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_112), (&param_113), (&param_114));
            let _e572 = irradianceOverPi;
            irradianceOverPi = (_e572 + (_e570 * _e562));
            let _e574 = w_1;
            let _e575 = rest;
            rest = (_e575 - _e574);
            continue;
        } else {
            break;
        }
        continuing {
            let _e577 = i_6;
            i_6 = (_e577 + 1i);
        }
    }
    let _e579 = rest;
    if (_e579 > 0f) {
        let _e581 = rest;
        let _e582 = intensity;
        let _e584 = r_3;
        param_115 = _e584;
        let _e585 = pitch_3;
        param_116 = _e585;
        let _e586 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_115), (&param_116));
        param_117 = _e586;
        param_118 = 0f;
        let _e587 = (*roughness_5);
        param_119 = _e587;
        let _e588 = grid_2;
        param_120 = _e588;
        let _e589 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_117), (&param_118), (&param_119), (&param_120));
        let _e591 = prefiltered;
        prefiltered = (_e591 + (_e589 * (_e581 * _e582)));
        let _e593 = rest;
        let _e594 = intensity;
        let _e596 = (*n_10);
        param_121 = _e596;
        let _e597 = pitch_3;
        param_122 = _e597;
        let _e598 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_121), (&param_122));
        param_123 = _e598;
        param_124 = 0f;
        let _e599 = grid_2;
        param_125 = _e599;
        let _e600 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_123), (&param_124), (&param_125));
        let _e602 = irradianceOverPi;
        irradianceOverPi = (_e602 + (_e600 * (_e593 * _e594)));
    }
    let _e605 = baked[3u];
    if (_e605 > 0f) {
        let _e607 = baked;
        let _e610 = irradianceOverPi;
        dark = min(1f, (dot(_e607.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e610, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e615 = dark;
        let _e617 = baked[3u];
        let _e619 = prefiltered;
        prefiltered = (_e619 * mix(1f, _e615, _e617));
        let _e621 = irradianceOverPi;
        let _e622 = baked;
        let _e625 = baked[3u];
        irradianceOverPi = mix(_e621, _e622.xyz, vec3(_e625));
    }
    let _e628 = (*n_10);
    param_126 = _e628;
    let _e629 = r_3;
    param_127 = _e629;
    let _e630 = (*roughness_5);
    param_128 = _e630;
    let _e631 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_126), (&param_127), (&param_128));
    liveLight = _e631;
    let _e632 = prefiltered;
    let _e634 = liveLight[3u];
    let _e637 = liveLight;
    let _e640 = traced;
    let _e643 = traced[3u];
    prefiltered = mix(((_e632 * (1f - _e634)) + _e637.xyz), _e640.xyz, vec3(_e643));
    let _e646 = (*n_10);
    let _e647 = (*v_5);
    let _e650 = (*roughness_5);
    param_129 = vec2<f32>(clamp(dot(_e646, _e647), 0f, 1f), _e650);
    let _e652 = pitch_3;
    param_130 = _e652;
    let _e653 = innerTile_u0028_vf2_u003b_f1_u003b((&param_129), (&param_130));
    lut = _e653;
    let _e654 = lut;
    let _e656 = grid_2;
    let _e658 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e654 + vec2<f32>(0f, 7f)) / _e656), 0f);
    ab_1 = _e658.xy;
    let _e660 = (*base_2);
    let _e661 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e660, vec3(_e661));
    let _e664 = f0_;
    let _e666 = ab_1[0u];
    let _e669 = ab_1[1u];
    let _e670 = (*metallic_1);
    f_2 = ((_e664 * _e666) + vec3((_e669 * mix(1f, 1f, _e670))));
    let _e675 = (*ao_1);
    let _e676 = prefiltered;
    let _e678 = f_2;
    (*reflection_1) = ((_e676 * _e675) * _e678);
    let _e680 = (*reflection_1);
    let _e681 = (*ao_1);
    let _e682 = irradianceOverPi;
    let _e684 = (*base_2);
    let _e686 = (*metallic_1);
    let _e689 = f_2;
    return (_e680 + ((((_e682 * _e681) * _e684) * (1f - _e686)) * (vec3(1f) - _e689)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e335 = (*areaShare);
    (*areaShare) = clamp(_e335, 0.000001f, 0.9999f);
    let _e337 = (*upright);
    let _e338 = (*upright);
    let _e340 = (*areaShare);
    if ((_e337 * _e338) > _e340) {
        let _e342 = (*upright);
        return max(_e342, 0f);
    }
    let _e344 = (*upright);
    let _e345 = (*upright);
    areaSlope = sqrt(max((1f - (_e344 * _e345)), 0.000001f));
    let _e350 = (*areaShare);
    areaCot = sqrt(((1f / _e350) - 1f));
    let _e354 = areaCot;
    let _e356 = (*upright);
    let _e358 = areaSlope;
    areaCut = clamp(((-(_e354) * _e356) / _e358), -1f, 1f);
    let _e361 = areaSlope;
    let _e362 = areaCut;
    let _e363 = areaCut;
    areaChord = (_e361 * sqrt((1f - (_e362 * _e363))));
    let _e368 = (*upright);
    let _e369 = areaCut;
    let _e372 = areaCot;
    let _e373 = areaChord;
    let _e376 = (*areaShare);
    let _e378 = areaChord;
    let _e379 = areaCot;
    areaSum = ((((_e368 * acos(_e369)) - (_e372 * _e373)) * _e376) + atan2(_e378, _e379));
    let _e382 = areaSum;
    let _e383 = (*areaShare);
    return max(0f, (_e382 / (3.1415927f * _e383)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_15: f32;

    let _e333 = (*a_2);
    let _e334 = (*b_1);
    areaPerp = cross(_e333, _e334);
    let _e336 = areaPerp;
    areaSine = length(_e336);
    let _e338 = areaPerp;
    let _e339 = areaSine;
    if (_e339 > 0.0001f) {
        let _e341 = areaSine;
        let _e342 = (*a_2);
        let _e343 = (*b_1);
        let _e346 = areaSine;
        local_15 = (atan2(_e341, dot(_e342, _e343)) / _e346);
    } else {
        local_15 = 1f;
    }
    let _e348 = local_15;
    return (_e338 * _e348);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_2: vec3<f32>;
    var c_7: vec3<f32>;
    var d_8: vec3<f32>;
    var total_1: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var local_16: vec3<f32>;

    let _e345 = (*areaCenter);
    let _e346 = (*areaSide);
    let _e348 = (*areaRise);
    a_3 = normalize(((_e345 - _e346) - _e348));
    let _e351 = (*areaCenter);
    let _e352 = (*areaSide);
    let _e354 = (*areaRise);
    b_2 = normalize(((_e351 + _e352) - _e354));
    let _e357 = (*areaCenter);
    let _e358 = (*areaSide);
    let _e360 = (*areaRise);
    c_7 = normalize(((_e357 + _e358) + _e360));
    let _e363 = (*areaCenter);
    let _e364 = (*areaSide);
    let _e366 = (*areaRise);
    d_8 = normalize(((_e363 - _e364) + _e366));
    let _e369 = a_3;
    param_131 = _e369;
    let _e370 = b_2;
    param_132 = _e370;
    let _e371 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    let _e372 = b_2;
    param_133 = _e372;
    let _e373 = c_7;
    param_134 = _e373;
    let _e374 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    let _e376 = c_7;
    param_135 = _e376;
    let _e377 = d_8;
    param_136 = _e377;
    let _e378 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
    let _e380 = d_8;
    param_137 = _e380;
    let _e381 = a_3;
    param_138 = _e381;
    let _e382 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_137), (&param_138));
    total_1 = ((((_e371 + _e374) + _e378) + _e382) * 0.5f);
    let _e385 = total_1;
    let _e386 = (*areaCenter);
    if (dot(_e385, _e386) < 0f) {
        let _e389 = total_1;
        local_16 = -(_e389);
    } else {
        let _e391 = total_1;
        local_16 = _e391;
    }
    let _e392 = local_16;
    return _e392;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_17: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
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
    var local_18: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_19: f32;
    var param_146: f32;
    var param_147: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e381 = (*v_6);
    let _e383 = (*n_11);
    areaMirror = reflect(-(_e381), _e383);
    let _e385 = areaMirror;
    let _e386 = (*areaFacing);
    slant_1 = dot(_e385, _e386);
    let _e388 = (*areaCenter_1);
    let _e389 = (*areaFacing);
    areaAhead = dot(_e388, _e389);
    let _e391 = slant_1;
    if (_e391 < -0.0001f) {
        let _e393 = areaAhead;
        let _e394 = slant_1;
        local_17 = (_e393 / _e394);
    } else {
        let _e396 = (*areaCenter_1);
        local_17 = (10000f * length(_e396));
    }
    let _e399 = local_17;
    reach_3 = _e399;
    let _e400 = areaMirror;
    let _e401 = reach_3;
    let _e403 = (*areaCenter_1);
    areaPoint = ((_e400 * _e401) - _e403);
    let _e405 = (*areaCenter_1);
    let _e406 = (*areaSide_1);
    let _e407 = areaPoint;
    let _e408 = (*areaSide_1);
    let _e410 = (*areaSide_1);
    let _e411 = (*areaSide_1);
    let _e417 = (*areaRise_1);
    let _e418 = areaPoint;
    let _e419 = (*areaRise_1);
    let _e421 = (*areaRise_1);
    let _e422 = (*areaRise_1);
    nearest_1 = ((_e405 + (_e406 * clamp((dot(_e407, _e408) / dot(_e410, _e411)), -1f, 1f))) + (_e417 * clamp((dot(_e418, _e419) / dot(_e421, _e422)), -1f, 1f)));
    let _e428 = nearest_1;
    l = normalize(_e428);
    let _e430 = (*v_6);
    let _e431 = l;
    param_139 = (_e430 + _e431);
    let _e433 = (*n_11);
    param_140 = _e433;
    let _e434 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_139), (&param_140));
    h_3 = _e434;
    let _e435 = (*n_11);
    let _e436 = l;
    nl = clamp(dot(_e435, _e436), 0f, 1f);
    let _e439 = (*n_11);
    let _e440 = (*v_6);
    nv_1 = clamp(dot(_e439, _e440), 0f, 1f);
    let _e443 = (*n_11);
    let _e444 = h_3;
    nh = clamp(dot(_e443, _e444), 0f, 1f);
    let _e447 = (*v_6);
    let _e448 = h_3;
    vh = clamp(dot(_e447, _e448), 0f, 1f);
    let _e451 = (*roughness_6);
    let _e452 = (*roughness_6);
    let _e454 = (*roughness_6);
    let _e456 = (*roughness_6);
    a2_ = (((_e451 * _e452) * _e454) * _e456);
    let _e458 = nh;
    let _e459 = nh;
    let _e462 = a2_;
    let _e463 = nh;
    let _e465 = nh;
    f_3 = ((1f - (_e458 * _e459)) + ((_e462 * _e463) * _e465));
    let _e468 = nl;
    let _e469 = nv_1;
    let _e470 = nv_1;
    let _e472 = a2_;
    let _e475 = a2_;
    let _e479 = nv_1;
    let _e480 = nl;
    let _e481 = nl;
    let _e483 = a2_;
    let _e486 = a2_;
    smith = ((_e468 * sqrt((((_e469 * _e470) * (1f - _e472)) + _e475))) + (_e479 * sqrt((((_e480 * _e481) * (1f - _e483)) + _e486))));
    let _e491 = smith;
    if (_e491 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e493 = a2_;
    let _e494 = f_3;
    let _e496 = f_3;
    let _e499 = smith;
    let _e502 = nl;
    areaLobe = (((_e493 / ((3.1415927f * _e494) * _e496)) * (0.5f / _e499)) * _e502);
    let _e504 = areaLobe;
    let _e505 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e504 * _e505), 50f))));
    let _e511 = (*roughness_6);
    areaRough = smoothstep(0.65f, 0.9f, _e511);
    let _e513 = areaRough;
    if (_e513 < 1f) {
        let _e515 = (*v_6);
        let _e516 = (*n_11);
        let _e519 = (*n_11)[0u];
        if (abs(_e519) < 0.9f) {
            let _e522 = (*n_11);
            local_18 = normalize(cross(_e522, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e525 = (*n_11);
            local_18 = normalize(cross(_e525, vec3<f32>(0f, 1f, 0f)));
        }
        param_141 = cross(_e515, _e516);
        let _e528 = local_18;
        param_142 = _e528;
        let _e529 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
        areaAcross = _e529;
        let _e530 = (*roughness_6);
        let _e532 = (*roughness_6);
        areaWide = ((2f * _e530) * _e532);
        let _e534 = areaWide;
        let _e535 = nv_1;
        areaNarrow = (_e534 * max(_e535, 0.05f));
        let _e538 = areaAcross;
        let _e539 = areaWide;
        let _e541 = (_e538 / vec3(_e539));
        let _e542 = areaAcross;
        let _e543 = areaMirror;
        let _e545 = areaNarrow;
        let _e547 = (cross(_e542, _e543) / vec3(_e545));
        let _e548 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e541.x, _e541.y, _e541.z), vec3<f32>(_e547.x, _e547.y, _e547.z), vec3<f32>(_e548.x, _e548.y, _e548.z)));
        let _e563 = areaSqueeze;
        let _e564 = (*areaCenter_1);
        let _e566 = areaSqueeze;
        let _e567 = (*areaSide_1);
        let _e569 = areaSqueeze;
        let _e570 = (*areaRise_1);
        param_143 = (_e563 * _e564);
        param_144 = (_e566 * _e567);
        param_145 = (_e569 * _e570);
        let _e572 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_143), (&param_144), (&param_145));
        areaGathered = _e572;
        let _e573 = areaGathered;
        areaShare_1 = length(_e573);
        let _e575 = areaSqueeze;
        let _e576 = l;
        areaToward = (_e575 * _e576);
        let _e578 = areaToward;
        let _e579 = areaToward;
        areaSpread = dot(_e578, _e579);
        let _e582 = areaToward[2u];
        let _e584 = areaWide;
        let _e586 = areaNarrow;
        let _e588 = areaSpread;
        let _e590 = areaSpread;
        areaDensity = (max(_e582, 0f) / ((((3.1415927f * _e584) * _e586) * _e588) * _e590));
        let _e593 = areaShare_1;
        if (_e593 > 0.000000001f) {
            let _e595 = areaShare_1;
            let _e598 = areaGathered[2u];
            let _e599 = areaShare_1;
            let _e601 = areaShare_1;
            param_146 = (_e598 / _e599);
            param_147 = (_e601 / 3.1415927f);
            let _e603 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_146), (&param_147));
            let _e605 = areaLobe;
            let _e606 = areaDensity;
            local_19 = (((_e595 / 3.1415927f) * _e603) * min((_e605 / max(_e606, 0.000000001f)), 1.5f));
        } else {
            local_19 = 0f;
        }
        let _e611 = local_19;
        areaInLobe = _e611;
        let _e612 = areaInLobe;
        let _e613 = areaFilled;
        let _e614 = areaRough;
        areaFilled = mix(_e612, _e613, _e614);
    }
    let _e616 = vh;
    schlick = pow((1f - _e616), 5f);
    let _e619 = schlick;
    let _e624 = (*base_3);
    let _e625 = schlick;
    let _e628 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e619)))), mix(_e624, vec3<f32>(1f, 1f, 1f), vec3(_e625)), vec3(_e628));
    let _e631 = areaFresnel;
    let _e632 = (*highlight);
    let _e633 = areaFilled;
    let _e636 = (*solidAngle);
    return (_e631 * (((_e632 * _e633) * 3.1415927f) / max(_e636, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_7: ptr<function, f32>) -> f32 {
    var k_3: i32;
    var before_2: f32;
    var local_20: f32;
    var local_21: f32;
    var smokeAfter: f32;
    var local_22: f32;

    let _e337 = (*at_7);
    (*at_7) = clamp(_e337, 0f, 8f);
    let _e339 = (*at_7);
    k_3 = min(i32(_e339), 7i);
    let _e342 = k_3;
    if (_e342 == 0i) {
        local_20 = 0f;
    } else {
        let _e344 = k_3;
        if (_e344 <= 4i) {
            let _e346 = k_3;
            let _e349 = (*smokeNear)[(_e346 - 1i)];
            local_21 = _e349;
        } else {
            let _e350 = k_3;
            let _e353 = (*smokeFar)[(_e350 - 5i)];
            local_21 = _e353;
        }
        let _e354 = local_21;
        local_20 = _e354;
    }
    let _e355 = local_20;
    before_2 = _e355;
    let _e356 = k_3;
    if (_e356 < 4i) {
        let _e358 = k_3;
        let _e360 = (*smokeNear)[_e358];
        local_22 = _e360;
    } else {
        let _e361 = k_3;
        let _e364 = (*smokeFar)[(_e361 - 4i)];
        local_22 = _e364;
    }
    let _e365 = local_22;
    smokeAfter = _e365;
    let _e366 = before_2;
    let _e367 = smokeAfter;
    let _e368 = (*at_7);
    let _e369 = k_3;
    return exp(-(mix(_e366, _e367, (_e368 - f32(_e369)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e329 = (*index_2);
    let _e331 = (*index_2);
    let _e335 = textureLoad(localLightDataTexture, vec2<i32>((_e329 & 255i), (_e331 >> u32(8i))), 0i);
    return _e335;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_2: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_8: f32;
    var param_148: i32;
    var param_149: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_23: vec2<f32>;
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
    var local_24: f32;
    var local_25: f32;
    var param_150: vec4<f32>;
    var param_151: vec4<f32>;
    var param_152: f32;
    var phi_2855_: bool;
    var phi_2874_: bool;

    let _e356 = unnamed_1.localLights[1i][3u];
    let _e358 = (*i_7);
    let _e362 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e356) + (3i * (_e358 - i32(_e362))));
    let _e367 = (*ray_2);
    let _e369 = smokeMore;
    param_148 = (_e369 + 1i);
    let _e371 = lightTexel_u0028_i1_u003b((&param_148));
    let _e374 = smokeMore;
    param_149 = (_e374 + 2i);
    let _e376 = lightTexel_u0028_i1_u003b((&param_149));
    at_8 = ((length(_e367) - _e371.w) * _e376.w);
    let _e379 = at_8;
    if (_e379 <= 0f) {
        return 1f;
    }
    let _e381 = (*ray_2);
    let _e383 = (*ray_2)[0u];
    let _e386 = (*ray_2)[1u];
    let _e390 = (*ray_2)[2u];
    o_1 = (_e381 / vec3(max(((abs(_e383) + abs(_e386)) + abs(_e390)), 0.000000001f)));
    let _e397 = o_1[2u];
    if (_e397 >= 0f) {
        let _e399 = o_1;
        local_23 = _e399.xy;
    } else {
        let _e401 = o_1;
        let _e407 = o_1[0u];
        let _e411 = o_1[1u];
        local_23 = ((vec2(1f) - abs(_e401.yx)) * vec2<f32>(select(-1f, 1f, (_e407 >= 0f)), select(-1f, 1f, (_e411 >= 0f))));
    }
    let _e416 = local_23;
    q_2 = _e416;
    let _e417 = q_2;
    uv_5 = ((((_e417 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e424 = uv_5;
    first_1 = floor(_e424);
    let _e426 = uv_5;
    let _e427 = first_1;
    f_4 = (_e426 - _e427);
    let _e432 = unnamed_1.smokeMap[3i][0u];
    let _e434 = (*smokeSlot);
    let _e447 = unnamed_1.smokeMap[3i][1u];
    let _e449 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e432) + (128i * (_e434 - (i32(floor((f32(_e434) / f32(2i)))) * 2i)))), (i32(_e447) + (64i * (_e449 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_12 = 0i;
    loop {
        let _e454 = n_12;
        if (_e454 < 4i) {
            let _e456 = n_12;
            let _e458 = n_12;
            smokeStep = vec2<i32>((_e456 & 1i), (_e458 >> u32(1i)));
            let _e462 = first_1;
            let _e464 = smokeStep;
            texel_2 = (vec2<i32>(_e462) + _e464);
            let _e467 = smokeStep[0u];
            if (_e467 == 1i) {
                let _e470 = f_4[0u];
                local_24 = _e470;
            } else {
                let _e472 = f_4[0u];
                local_24 = (1f - _e472);
            }
            let _e474 = local_24;
            let _e476 = smokeStep[1u];
            if (_e476 == 1i) {
                let _e479 = f_4[1u];
                local_25 = _e479;
            } else {
                let _e481 = f_4[1u];
                local_25 = (1f - _e481);
            }
            let _e483 = local_25;
            share_1 = (_e474 * _e483);
            let _e486 = texel_2[0u];
            let _e487 = (_e486 < 0i);
            phi_2855_ = _e487;
            if !(_e487) {
                let _e490 = texel_2[0u];
                phi_2855_ = (_e490 > 63i);
            }
            let _e493 = phi_2855_;
            if _e493 {
                let _e495 = texel_2[0u];
                let _e498 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e495, 0i, 63i), (63i - _e498));
            }
            let _e502 = texel_2[1u];
            let _e503 = (_e502 < 0i);
            phi_2874_ = _e503;
            if !(_e503) {
                let _e506 = texel_2[1u];
                phi_2874_ = (_e506 > 63i);
            }
            let _e509 = phi_2874_;
            if _e509 {
                let _e511 = texel_2[0u];
                let _e514 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e511), clamp(_e514, 0i, 63i));
            }
            let _e517 = origin_1;
            let _e518 = texel_2;
            texel_2 = (_e517 + (clamp(_e518, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e522 = share_1;
            let _e523 = texel_2;
            let _e524 = textureLoad(localLightDataTexture, _e523, 0i);
            let _e526 = smokeNear_1;
            smokeNear_1 = (_e526 + (_e524 * _e522));
            let _e528 = share_1;
            let _e529 = texel_2;
            let _e531 = textureLoad(localLightDataTexture, (_e529 + vec2<i32>(1i, 0i)), 0i);
            let _e533 = smokeFar_1;
            smokeFar_1 = (_e533 + (_e531 * _e528));
            continue;
        } else {
            break;
        }
        continuing {
            let _e535 = n_12;
            n_12 = (_e535 + 1i);
        }
    }
    let _e537 = smokeNear_1;
    param_150 = _e537;
    let _e538 = smokeFar_1;
    param_151 = _e538;
    let _e539 = at_8;
    param_152 = _e539;
    let _e540 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_150), (&param_151), (&param_152));
    return _e540;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_26: f32;

    let _e330 = (*gap_3);
    if (_e330 <= 0f) {
        local_26 = 1f;
    } else {
        let _e332 = (*gap_3);
        let _e334 = lightDepth;
        local_26 = exp((-(_e332) / max(_e334, 0.000001f)));
    }
    let _e338 = local_26;
    return _e338;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e328 = lightDepth;
    return (_e328 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_153: i32;
    var param_154: i32;
    var param_155: i32;
    var param_156: i32;

    let _e337 = unnamed_1.localLights[0i][0u];
    let _e340 = (*tile_1);
    at_9 = ((4i * i32(_e337)) + (4i * _e340));
    let _e343 = at_9;
    param_153 = _e343;
    let _e344 = lightTexel_u0028_i1_u003b((&param_153));
    let _e345 = at_9;
    param_154 = (_e345 + 1i);
    let _e347 = lightTexel_u0028_i1_u003b((&param_154));
    let _e348 = at_9;
    param_155 = (_e348 + 2i);
    let _e350 = lightTexel_u0028_i1_u003b((&param_155));
    let _e351 = at_9;
    param_156 = (_e351 + 3i);
    let _e353 = lightTexel_u0028_i1_u003b((&param_156));
    return mat4x4<f32>(vec4<f32>(_e344.x, _e344.y, _e344.z, _e344.w), vec4<f32>(_e347.x, _e347.y, _e347.z, _e347.w), vec4<f32>(_e350.x, _e350.y, _e350.z, _e350.w), vec4<f32>(_e353.x, _e353.y, _e353.z, _e353.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_27: i32;
    var param_159: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_160: i32;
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
    var param_161: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_162: f32;
    var b_3: f32;
    var param_163: f32;
    var c_8: f32;
    var param_164: f32;
    var d_9: f32;
    var param_165: f32;
    var phi_4341_: bool;
    var phi_4352_: bool;

    let _e377 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e377));
    let _e381 = size_5[0u];
    tile_2 = vec2((_e381 / 6f));
    let _e384 = (*setting);
    slot = (i32(_e384) - 1i);
    let _e388 = size_5[1u];
    let _e390 = tile_2[1u];
    rows = i32(((_e388 / _e390) + 0.5f));
    let _e394 = (*distanceToLight);
    let _e397 = tile_2[0u];
    footprint = ((2f * _e394) / _e397);
    let _e399 = (*shadowSpread);
    let _e400 = footprint;
    footprint = (_e400 * _e399);
    let _e402 = surfaceNormal_1;
    param_157 = _e402;
    param_158 = vec3<f32>(0f, 1f, 0f);
    let _e403 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_157), (&param_158));
    normal = _e403;
    let _e404 = normal;
    let _e405 = (*l_1);
    nl_1 = dot(_e404, _e405);
    let _e407 = nl_1;
    if (_e407 < 0f) {
        let _e409 = normal;
        normal = -(_e409);
    }
    let _e411 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e411 > 1f));
    let _e414 = world_1;
    let _e415 = shadowOffset;
    let _e417 = footprint;
    let _e418 = normal;
    let _e419 = nl_1;
    let _e420 = nl_1;
    let _e426 = towardLight;
    let _e427 = (*l_1);
    receiver = ((_e414 + _e415) + (((_e418 * sqrt(max(0f, (1f - (_e419 * _e420))))) + (_e427 * _e426)) * _e417));
    let _e432 = (*spot);
    if _e432 {
        local_27 = 0i;
    } else {
        let _e433 = receiver;
        let _e434 = (*position);
        param_159 = (_e433 - _e434);
        let _e436 = pointFace_u0028_vf3_u003b((&param_159));
        local_27 = _e436;
    }
    let _e437 = local_27;
    face_3 = _e437;
    let _e438 = slot;
    let _e439 = rows;
    let _e441 = face_3;
    let _e443 = slot;
    let _e444 = rows;
    cell_2 = vec2<i32>(((_e438 / _e439) + _e441), (_e443 - (i32(floor((f32(_e443) / f32(_e444)))) * _e444)));
    let _e454 = cell_2[1u];
    let _e457 = cell_2[0u];
    param_160 = ((6i * _e454) + _e457);
    let _e459 = localShadowMatrix_u0028_i1_u003b((&param_160));
    let _e460 = receiver;
    clip_3 = (_e459 * vec4<f32>(_e460.x, _e460.y, _e460.z, 1f));
    let _e467 = clip_3[3u];
    if (_e467 <= 0f) {
        return 1f;
    }
    let _e469 = clip_3;
    let _e472 = clip_3[3u];
    p_5 = (_e469.xyz / vec3(_e472));
    let _e476 = p_5[2u];
    let _e477 = (_e476 < 0f);
    phi_4341_ = _e477;
    if !(_e477) {
        let _e480 = p_5[2u];
        phi_4341_ = (_e480 > 1f);
    }
    let _e483 = phi_4341_;
    phi_4352_ = _e483;
    if !(_e483) {
        let _e485 = p_5;
        phi_4352_ = any((abs(_e485.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e491 = phi_4352_;
    if _e491 {
        return 1f;
    }
    let _e492 = p_5;
    uv_6 = ((_e492.xy * 0.5f) + vec2(0.5f));
    let _e498 = uv_6[1u];
    uv_6[1u] = (1f - _e498);
    let _e501 = uv_6;
    let _e502 = tile_2;
    texel_3 = ((_e501 * _e502) - vec2(0.5f));
    let _e506 = texel_3;
    first_2 = (floor(_e506) + vec2(0.5f));
    let _e510 = tile_2;
    let _e511 = cell_2;
    origin_2 = (_e510 * vec2<f32>(_e511));
    let _e514 = origin_2;
    let _e515 = first_2;
    let _e516 = tile_2;
    let _e521 = size_5;
    lo_4 = ((_e514 + clamp(_e515, vec2<f32>(0.5f, 0.5f), (_e516 - vec2(0.5f)))) / _e521);
    let _e523 = origin_2;
    let _e524 = first_2;
    let _e527 = tile_2;
    let _e532 = size_5;
    hi_4 = ((_e523 + clamp((_e524 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e527 - vec2(0.5f)))) / _e532);
    let _e534 = texel_3;
    f_5 = fract(_e534);
    let _e537 = p_5[2u];
    z = (_e537 - 0.0000005f);
    let _e539 = lo_4;
    let _e540 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e539, 0f);
    let _e543 = hi_4[0u];
    let _e545 = lo_4[1u];
    let _e547 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e543, _e545), 0f);
    let _e550 = lo_4[0u];
    let _e552 = hi_4[1u];
    let _e554 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e550, _e552), 0f);
    let _e556 = hi_4;
    let _e557 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e556, 0f);
    storedDepth = vec4<f32>(_e540.x, _e547.x, _e554.x, _e557.x);
    let _e560 = entersSurface_u0028_();
    lightEnters = _e560;
    let _e561 = lightEnters;
    if _e561 {
        let _e563 = cell_2[1u];
        let _e566 = cell_2[0u];
        param_161 = ((6i * _e563) + _e566);
        let _e568 = localShadowMatrix_u0028_i1_u003b((&param_161));
        m = _e568;
        let _e571 = m[0][2u];
        let _e574 = m[1][2u];
        let _e577 = m[2][2u];
        alongZ = vec3<f32>(_e571, _e574, _e577);
        let _e581 = m[0][3u];
        let _e584 = m[1][3u];
        let _e587 = m[2][3u];
        alongW = vec3<f32>(_e581, _e584, _e587);
        let _e589 = alongZ;
        let _e590 = alongW;
        let _e592 = alongW;
        let _e593 = alongW;
        slope = (dot(_e589, _e590) / dot(_e592, _e593));
        let _e598 = m[3][2u];
        let _e599 = slope;
        let _e602 = m[3][3u];
        start_2 = (_e598 - (_e599 * _e602));
        let _e606 = clip_3[3u];
        let _e607 = start_2;
        let _e608 = storedDepth;
        let _e609 = slope;
        gap_4 = (vec4(_e606) - (vec4(_e607) / min((_e608 - vec4(_e609)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e618 = gap_4[0u];
        param_162 = _e618;
        let _e619 = pastOccluder_u0028_f1_u003b((&param_162));
        a_4 = _e619;
        let _e621 = gap_4[1u];
        param_163 = _e621;
        let _e622 = pastOccluder_u0028_f1_u003b((&param_163));
        b_3 = _e622;
        let _e624 = gap_4[2u];
        param_164 = _e624;
        let _e625 = pastOccluder_u0028_f1_u003b((&param_164));
        c_8 = _e625;
        let _e627 = gap_4[3u];
        param_165 = _e627;
        let _e628 = pastOccluder_u0028_f1_u003b((&param_165));
        d_9 = _e628;
    } else {
        let _e629 = z;
        let _e631 = storedDepth[0u];
        a_4 = step(_e629, _e631);
        let _e633 = z;
        let _e635 = storedDepth[1u];
        b_3 = step(_e633, _e635);
        let _e637 = z;
        let _e639 = storedDepth[2u];
        c_8 = step(_e637, _e639);
        let _e641 = z;
        let _e643 = storedDepth[3u];
        d_9 = step(_e641, _e643);
    }
    let _e645 = a_4;
    let _e646 = b_3;
    let _e648 = f_5[0u];
    let _e650 = c_8;
    let _e651 = d_9;
    let _e653 = f_5[0u];
    let _e656 = f_5[1u];
    let _e658 = (*setting);
    return mix(mix(mix(_e645, _e646, _e648), mix(_e650, _e651, _e653), _e656), 1f, fract(_e658));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_7: ptr<function, f32>, highlight_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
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
    var local_28: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e352 = (*v_7);
    let _e353 = (*l_2);
    param_166 = (_e352 + _e353);
    let _e355 = (*n_13);
    param_167 = _e355;
    let _e356 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
    h_4 = _e356;
    let _e357 = (*n_13);
    let _e358 = (*l_2);
    nl_2 = clamp(dot(_e357, _e358), 0f, 1f);
    let _e361 = (*n_13);
    let _e362 = (*v_7);
    nv_2 = clamp(dot(_e361, _e362), 0f, 1f);
    let _e365 = (*n_13);
    let _e366 = h_4;
    nh_1 = clamp(dot(_e365, _e366), 0f, 1f);
    let _e369 = (*v_7);
    let _e370 = h_4;
    vh_1 = clamp(dot(_e369, _e370), 0f, 1f);
    let _e373 = (*roughness_7);
    let _e374 = (*roughness_7);
    alpha = (_e373 * _e374);
    let _e376 = alpha;
    let _e377 = alpha;
    a2_1 = (_e376 * _e377);
    let _e379 = nh_1;
    let _e380 = nh_1;
    let _e383 = a2_1;
    let _e384 = nh_1;
    let _e386 = nh_1;
    f_6 = ((1f - (_e379 * _e380)) + ((_e383 * _e384) * _e386));
    let _e389 = a2_1;
    let _e390 = f_6;
    let _e392 = f_6;
    distribution = (_e389 / ((3.1415927f * _e390) * _e392));
    let _e395 = nl_2;
    let _e396 = nv_2;
    let _e397 = nv_2;
    let _e399 = a2_1;
    let _e402 = a2_1;
    let _e406 = nv_2;
    let _e407 = nl_2;
    let _e408 = nl_2;
    let _e410 = a2_1;
    let _e413 = a2_1;
    smith_1 = ((_e395 * sqrt((((_e396 * _e397) * (1f - _e399)) + _e402))) + (_e406 * sqrt((((_e407 * _e408) * (1f - _e410)) + _e413))));
    let _e418 = smith_1;
    if (_e418 > 0f) {
        let _e420 = (*highlight_1);
        let _e421 = distribution;
        let _e423 = smith_1;
        local_28 = ((_e420 * _e421) * (0.5f / _e423));
    } else {
        local_28 = 0f;
    }
    let _e426 = local_28;
    specular = _e426;
    let _e427 = vh_1;
    schlick_1 = pow((1f - _e427), 5f);
    let _e430 = (*base_4);
    let _e433 = specular;
    let _e435 = schlick_1;
    dielectric = mix((_e430 / vec3(3.1415927f)), vec3(_e433), vec3((1f * (0.04f + (0.96f * _e435)))));
    let _e441 = (*base_4);
    let _e442 = schlick_1;
    let _e445 = specular;
    metal = (mix(_e441, vec3<f32>(1f, 1f, 1f), vec3(_e442)) * _e445);
    let _e447 = nl_2;
    let _e449 = dielectric;
    let _e450 = metal;
    let _e451 = (*metallic_3);
    return (mix(_e449, _e450, vec3(_e451)) * (3.1415927f * _e447));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e332 = (*scatter)[0u];
    let _e334 = (*scatter)[1u];
    let _e336 = (*scatter)[2u];
    mostScatter = max(_e332, max(_e334, _e336));
    let _e339 = (*shadow_1);
    let _e342 = mostScatter;
    let _e343 = (*scatter);
    return pow(vec3(max(_e339, 0.00001f)), clamp((vec3(_e342) / max(_e343, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_8: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_170: vec3<f32>;
    var param_171: f32;
    var param_172: f32;
    var param_173: f32;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;

    let _e350 = (*v_8);
    let _e351 = (*l_3);
    param_168 = (_e350 + _e351);
    let _e353 = (*n_14);
    param_169 = _e353;
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    h_5 = _e354;
    let _e355 = (*n_14);
    let _e356 = (*l_3);
    let _e359 = (*smoothNormal);
    let _e360 = (*l_3);
    let _e363 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e355, _e356)), vec3(dot(_e359, _e360)), min((_e363 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e367 = facing_1;
    let _e368 = (*scatter_1);
    let _e370 = (*scatter_1);
    wrapLight = clamp(((_e367 + _e368) / (vec3(1f) + _e370)), vec3(0f), vec3(1f));
    let _e377 = wrapLight;
    let _e379 = (*scatter_1);
    let _e383 = (*scatter_1);
    let _e387 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e377, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e379)) * (vec3(2f) + _e383)) / (vec3(2f) + (_e387 * 2f)));
    let _e392 = (*v_8);
    let _e393 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e392, _e393), 0f, 1f)), 5f))));
    let _e401 = (*base_5);
    let _e402 = fresnel;
    let _e405 = wrapDiffuse;
    param_170 = vec3<f32>(0f, 0f, 0f);
    param_171 = 0f;
    let _e407 = (*roughness_8);
    param_172 = _e407;
    let _e408 = (*highlight_2);
    param_173 = _e408;
    let _e409 = (*n_14);
    param_174 = _e409;
    let _e410 = (*v_8);
    param_175 = _e410;
    let _e411 = (*l_3);
    param_176 = _e411;
    let _e412 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_170), (&param_171), (&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
    return (((_e401 * (1f - _e402)) * _e405) + _e412);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e330 = (*width_1);
    let _e332 = (*offset);
    let _e334 = (*offset);
    let _e336 = (*width_1);
    let _e337 = (*width_1);
    return ((0.3989423f / _e330) * exp((((-0.5f * _e332) * _e334) / (_e336 * _e337))));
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
    var param_177: f32;
    var param_178: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var edge_3: f32;
    var param_181: f32;
    var param_182: f32;
    var facing_2: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e364 = (*highlight_3);
    (*highlight_3) = (_e364 * 1f);
    let _e366 = (*t_2);
    let _e367 = (*l_4);
    sinL = clamp(dot(_e366, _e367), -1f, 1f);
    let _e370 = (*t_2);
    let _e371 = (*v_9);
    sinV = clamp(dot(_e370, _e371), -1f, 1f);
    let _e374 = sinV;
    let _e376 = sinL;
    cosD = cos((0.5f * abs((asin(_e374) - asin(_e376)))));
    let _e382 = (*l_4);
    let _e383 = sinL;
    let _e384 = (*t_2);
    lAcross = (_e382 - (_e384 * _e383));
    let _e387 = (*v_9);
    let _e388 = sinV;
    let _e389 = (*t_2);
    vAcross = (_e387 - (_e389 * _e388));
    let _e392 = lAcross;
    let _e393 = vAcross;
    let _e395 = lAcross;
    let _e396 = lAcross;
    let _e398 = vAcross;
    let _e399 = vAcross;
    cosPhi = (dot(_e392, _e393) * inverseSqrt(((dot(_e395, _e396) * dot(_e398, _e399)) + 0.000001f)));
    let _e405 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e405)), 0f, 1f));
    let _e410 = (*roughness_9);
    let _e411 = (*roughness_9);
    width_2 = max((_e410 * _e411), 0.03f);
    let _e416 = unnamed.drawFiber[1u];
    scaleLean = _e416;
    let _e417 = sinL;
    let _e418 = sinV;
    sinSum = (_e417 + _e418);
    let _e420 = (*v_9);
    let _e421 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e420, _e421))), 0f, 1f))), 5f);
    let _e429 = (*base_6);
    hairPigment = clamp(_e429, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e431 = (*highlight_3);
    let _e432 = sinSum;
    let _e433 = scaleLean;
    let _e436 = width_2;
    param_177 = _e436;
    param_178 = (_e432 + (2f * _e433));
    let _e437 = strandLobe_u0028_f1_u003b_f1_u003b((&param_177), (&param_178));
    let _e440 = cosHalf;
    let _e442 = grazeWeight;
    light_7 = vec3(((((_e431 * _e437) * 0.25f) * _e440) * (0.0465f + (0.9535f * _e442))));
    let _e447 = cosD;
    let _e449 = cosD;
    bentIndex = ((1.19f / _e447) + (0.36f * _e449));
    let _e452 = cosPhi;
    let _e455 = bentIndex;
    let _e458 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e452)) / _e455)) * _e458);
    let _e460 = cosD;
    let _e461 = h_6;
    let _e462 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e460 * sqrt(clamp((1f - (_e461 * _e462)), 0f, 1f)))), 5f))));
    let _e473 = hairPigment;
    let _e474 = h_6;
    let _e475 = h_6;
    let _e477 = bentIndex;
    let _e478 = bentIndex;
    let _e485 = cosD;
    passOnce = pow(_e473, vec3(((0.5f * sqrt(clamp((1f - ((_e474 * _e475) / (_e477 * _e478))), 0f, 1f))) / _e485)));
    let _e491 = unnamed.drawFiber[0u];
    let _e492 = width_2;
    let _e494 = sinSum;
    let _e495 = scaleLean;
    param_179 = (0.5f * _e492);
    param_180 = (_e494 - _e495);
    let _e497 = strandLobe_u0028_f1_u003b_f1_u003b((&param_179), (&param_180));
    let _e499 = cosPhi;
    let _e504 = passIn;
    let _e506 = passIn;
    let _e508 = passOnce;
    let _e510 = light_7;
    light_7 = (_e510 + (_e508 * ((((_e491 * _e497) * exp(((-3.65f * _e499) - 3.98f))) * _e504) * _e506)));
    let _e512 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e512)), 5f))));
    let _e519 = (*highlight_3);
    let _e520 = width_2;
    let _e522 = sinSum;
    let _e523 = scaleLean;
    param_181 = (2f * _e520);
    param_182 = (_e522 - (4f * _e523));
    let _e526 = strandLobe_u0028_f1_u003b_f1_u003b((&param_181), (&param_182));
    let _e528 = cosPhi;
    let _e533 = edge_3;
    let _e535 = edge_3;
    let _e537 = edge_3;
    let _e540 = hairPigment;
    let _e541 = cosD;
    let _e546 = light_7;
    light_7 = (_e546 + (pow(_e540, vec3((0.8f / _e541))) * (((((_e519 * _e526) * exp(((17f * _e528) - 16.78f))) * _e533) * _e535) * (1f - _e537))));
    let _e548 = vAcross;
    param_183 = _e548;
    let _e549 = (*v_9);
    param_184 = _e549;
    let _e550 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_183), (&param_184));
    facing_2 = _e550;
    let _e551 = facing_2;
    let _e552 = (*l_4);
    wrapLight_1 = clamp(((dot(_e551, _e552) + 1f) * 0.25f), 0f, 1f);
    let _e557 = hairPigment;
    pigmentLuma = max(dot(_e557, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e560 = hairPigment;
    let _e562 = wrapLight_1;
    let _e566 = hairPigment;
    let _e567 = pigmentLuma;
    let _e570 = (*shadow_2);
    let _e575 = light_7;
    light_7 = (_e575 + (((sqrt(_e560) * _e562) / vec3(3.1415927f)) * pow((_e566 / vec3(_e567)), vec3((1f - _e570)))));
    let _e577 = light_7;
    return (max(_e577, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var area_2: f32;
    var local_29: vec3<f32>;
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

    let _e361 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e361;
    let _e362 = reach_4;
    let _e364 = (NO_CONTACT_SHADOWS || (_e362 <= 0f));
    phi_1823_ = _e364;
    if !(_e364) {
        let _e368 = unnamed.drawLayers[1u];
        phi_1823_ = (_e368 > 0.5f);
    }
    let _e371 = phi_1823_;
    phi_1831_ = _e371;
    if !(_e371) {
        let _e373 = (*n_15);
        let _e374 = (*l_5);
        phi_1831_ = (dot(_e373, _e374) <= 0f);
    }
    let _e378 = phi_1831_;
    if _e378 {
        return 1f;
    }
    let _e379 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e379));
    let _e383 = unnamed_1.cameraViewProjection;
    let _e384 = (*p_6);
    origin_3 = (_e383 * vec4<f32>(_e384.x, _e384.y, _e384.z, 1f));
    let _e391 = unnamed_1.cameraViewProjection;
    let _e392 = (*l_5);
    let _e393 = reach_4;
    let _e394 = (_e392 * _e393);
    delta = (_e391 * vec4<f32>(_e394.x, _e394.y, _e394.z, 0f));
    let _e400 = origin_3;
    let _e401 = delta;
    end = (_e400 + _e401);
    let _e404 = origin_3[3u];
    let _e405 = (_e404 <= 0f);
    phi_1877_ = _e405;
    if !(_e405) {
        let _e408 = end[3u];
        phi_1877_ = (_e408 <= 0f);
    }
    let _e411 = phi_1877_;
    if _e411 {
        return 1f;
    }
    let _e412 = origin_3;
    let _e415 = origin_3[3u];
    screen = (_e412.xy / vec2(_e415));
    let _e418 = end;
    let _e421 = end[3u];
    let _e424 = screen;
    let _e426 = size_6;
    pixels = length((((_e418.xy / vec2(_e421)) - _e424) * (_e426 * 0.5f)));
    let _e430 = pixels;
    if (_e430 <= 1f) {
        return 1f;
    }
    let _e432 = pixels;
    weight_1 = smoothstep(1f, 4f, _e432);
    let _e434 = (*dpdx_);
    let _e435 = (*dpdy_);
    plane = cross(_e434, _e435);
    let _e437 = plane;
    let _e438 = plane;
    area_2 = dot(_e437, _e438);
    let _e440 = area_2;
    if (_e440 > 0.00000000000000000001f) {
        let _e442 = plane;
        let _e443 = area_2;
        local_29 = (_e442 * inverseSqrt(_e443));
    } else {
        let _e446 = (*n_15);
        local_29 = _e446;
    }
    let _e447 = local_29;
    plane = _e447;
    let _e448 = plane;
    let _e449 = (*l_5);
    if (dot(_e448, _e449) < 0f) {
        let _e452 = plane;
        plane = -(_e452);
    }
    let _e454 = reach_4;
    let _e456 = (*dpdx_);
    let _e458 = (*dpdy_);
    clearance = max((0.01f * _e454), (0.1f * min(length(_e456), length(_e458))));
    let _e463 = origin_3;
    let _e465 = unnamed_1.cameraViewProjection;
    let _e466 = plane;
    let _e467 = reach_4;
    let _e469 = (_e466 * (0.02f * _e467));
    start_3 = (_e463 + (_e465 * vec4<f32>(_e469.x, _e469.y, _e469.z, 0f)));
    k_4 = 1i;
    loop {
        let _e476 = k_4;
        if (_e476 <= 8i) {
            let _e478 = k_4;
            t_3 = (f32(_e478) / 8f);
            let _e481 = start_3;
            let _e482 = delta;
            let _e483 = t_3;
            clip_4 = (_e481 + (_e482 * _e483));
            let _e487 = clip_4[3u];
            if (_e487 <= 0f) {
                break;
            }
            let _e489 = clip_4;
            let _e492 = clip_4[3u];
            ndc_5 = (_e489.xyz / vec3(_e492));
            let _e495 = ndc_5;
            let _e499 = any((abs(_e495.xy) > vec2<f32>(1f, 1f)));
            phi_2009_ = _e499;
            if !(_e499) {
                let _e502 = ndc_5[2u];
                phi_2009_ = (_e502 < 0f);
            }
            let _e505 = phi_2009_;
            phi_2016_ = _e505;
            if !(_e505) {
                let _e508 = ndc_5[2u];
                phi_2016_ = (_e508 > 1f);
            }
            let _e511 = phi_2016_;
            if _e511 {
                break;
            }
            let _e512 = ndc_5;
            let _e517 = size_6;
            let _e519 = size_6;
            let _e526 = size_6;
            uv_7 = ((floor(clamp((((_e512.xy * 0.5f) + vec2(0.5f)) * _e517), vec2<f32>(0f, 0f), (_e519 - vec2(1f)))) + vec2(0.5f)) / _e526);
            let _e528 = uv_7;
            center_1 = ((_e528 * 2f) - vec2(1f));
            let _e533 = uv_7[1u];
            uv_7[1u] = (1f - _e533);
            let _e536 = uv_7;
            let _e537 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e536, 0f);
            d_10 = _e537.x;
            let _e539 = d_10;
            let _e541 = ndc_5[2u];
            if (_e539 <= _e541) {
                continue;
            }
            let _e543 = uv_7;
            let _e544 = size_6;
            let _e546 = gl_FragCoord_1;
            offset_1 = ((_e543 * _e544) - _e546.xy);
            let _e550 = gl_FragCoord_1[2u];
            let _e551 = (*depthSlope);
            let _e552 = offset_1;
            expected = (_e550 + dot(_e551, _e552));
            let _e555 = d_10;
            let _e556 = expected;
            let _e560 = gl_FragCoord_1[2u];
            let _e564 = offset_1[0u];
            let _e568 = offset_1[1u];
            if (abs((_e555 - _e556)) <= ((0.0000001f + (0.000002f * _e560)) * ((1f + abs(_e564)) + abs(_e568)))) {
                continue;
            }
            let _e574 = unnamed_1.cameraInverse;
            let _e575 = center_1;
            let _e576 = d_10;
            hit_3 = (_e574 * vec4<f32>(_e575.x, _e575.y, _e576, 1f));
            let _e582 = hit_3[3u];
            let _e583 = hit_3;
            let _e586 = (_e583.xyz / vec3(_e582));
            hit_3[0u] = _e586.x;
            hit_3[1u] = _e586.y;
            hit_3[2u] = _e586.z;
            let _e593 = hit_3;
            let _e595 = (*p_6);
            let _e597 = plane;
            let _e599 = clearance;
            if (dot((_e593.xyz - _e595), _e597) <= _e599) {
                continue;
            }
            let _e601 = (*p_6);
            let _e602 = plane;
            let _e604 = (*l_5);
            let _e605 = t_3;
            let _e608 = reach_4;
            q_3 = (_e601 + (((_e602 * 0.02f) + (_e604 * _e605)) * _e608));
            let _e612 = unnamed.camera;
            let _e614 = q_3;
            let _e617 = unnamed.camera;
            let _e619 = hit_3;
            gap_5 = (distance(_e612.xyz, _e614) - distance(_e617.xyz, _e619.xyz));
            let _e623 = gap_5;
            let _e624 = reach_4;
            let _e627 = gap_5;
            let _e628 = reach_4;
            if ((_e623 > (0.01f * _e624)) && (_e627 < _e628)) {
                let _e631 = k_4;
                let _e635 = weight_1;
                return mix(1f, (f32((_e631 - 1i)) / 8f), _e635);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e637 = k_4;
            k_4 = (_e637 + 1i);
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
    var local_30: vec2<f32>;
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
    var local_31: f32;
    var param_185: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_32: f32;
    var param_186: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_33: f32;
    var param_187: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_34: f32;
    var param_188: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_35: f32;
    var param_189: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_36: f32;
    var param_190: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_37: f32;
    var param_191: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_38: f32;
    var param_192: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_39: f32;
    var param_193: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_40: f32;
    var param_194: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_41: f32;
    var param_195: f32;
    var offset_13: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;
    var d_22: f32;
    var local_42: f32;
    var param_196: f32;

    let _e425 = (*i_8);
    let _e428 = unnamed_1.cascadeTexels[_e425];
    texel_4 = _e428;
    let _e431 = unnamed_1.cascadeView[3u];
    count_4 = _e431;
    let _e432 = textureDimensions(shadowMapTexture, 0i);
    size_7 = f32(vec2<i32>(_e432).y);
    let _e438 = unnamed_1.cascadeSettings[1u];
    let _e439 = texel_4;
    let _e440 = size_7;
    let _e443 = size_7;
    radius = max((_e438 / (_e439 * _e440)), (1.5f / _e443));
    let _e446 = (*i_8);
    let _e449 = unnamed_1.cascadeMatrices[_e446];
    m_1 = _e449;
    let _e450 = m_1;
    let _e451 = (*p_7);
    let _e452 = (*n_16);
    let _e453 = texel_4;
    let _e456 = (_e451 + (_e452 * (1.4f * _e453)));
    c_9 = (_e450 * vec4<f32>(_e456.x, _e456.y, _e456.z, 1f));
    let _e462 = m_1;
    let _e463 = (*dpdx_1);
    ex = (_e462 * vec4<f32>(_e463.x, _e463.y, _e463.z, 0f)).xyz;
    let _e470 = m_1;
    let _e471 = (*dpdy_1);
    ey = (_e470 * vec4<f32>(_e471.x, _e471.y, _e471.z, 0f)).xyz;
    let _e478 = ex;
    ux = (_e478.xy * 0.5f);
    let _e481 = ey;
    uy = (_e481.xy * 0.5f);
    let _e484 = c_9;
    uv_8 = ((_e484.xy * 0.5f) + vec2(0.5f));
    let _e490 = uv_8[1u];
    uv_8[1u] = (1f - _e490);
    let _e494 = ux[1u];
    ux[1u] = -(_e494);
    let _e498 = uy[1u];
    uy[1u] = -(_e498);
    let _e502 = ux[0u];
    let _e504 = uy[1u];
    let _e507 = ux[1u];
    let _e509 = uy[0u];
    det = ((_e502 * _e504) - (_e507 * _e509));
    let _e512 = det;
    if (abs(_e512) > 0.00000000000001f) {
        let _e516 = ex[2u];
        let _e518 = uy[1u];
        let _e521 = ey[2u];
        let _e523 = ux[1u];
        let _e527 = ey[2u];
        let _e529 = ux[0u];
        let _e532 = ex[2u];
        let _e534 = uy[0u];
        let _e538 = det;
        local_30 = (vec2<f32>(((_e516 * _e518) - (_e521 * _e523)), ((_e527 * _e529) - (_e532 * _e534))) / vec2(_e538));
    } else {
        local_30 = vec2<f32>(0f, 0f);
    }
    let _e541 = local_30;
    slope_1 = _e541;
    let _e542 = radius;
    let _e544 = texel_4;
    let _e546 = size_7;
    let _e548 = (*i_8);
    let _e551 = unnamed_1.cascadeDepths[_e548];
    limit_2 = ((((4f * _e542) * _e544) * _e546) / _e551);
    let _e554 = c_9[2u];
    let _e555 = texel_4;
    let _e557 = (*i_8);
    let _e560 = unnamed_1.cascadeDepths[_e557];
    let _e563 = slope_1;
    let _e565 = size_7;
    let _e567 = limit_2;
    z_1 = ((_e554 - ((0.6f * _e555) / _e560)) - min((length(_e563) / _e565), _e567));
    let _e570 = size_7;
    lo_5 = vec2((0.5f / _e570));
    let _e573 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e573);
    v_10 = 0f;
    let _e575 = entersSurface_u0028_();
    lightEnters_1 = _e575;
    let _e576 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e576);
    let _e578 = uv_8;
    let _e579 = offset_2;
    let _e581 = lo_5;
    let _e582 = hi_5;
    q_4 = clamp((_e578 + _e579), _e581, _e582);
    let _e584 = z_1;
    let _e585 = slope_1;
    let _e586 = offset_2;
    let _e588 = limit_2;
    let _e590 = limit_2;
    plane_1 = (_e584 + clamp(dot(_e585, _e586), -(_e588), _e590));
    let _e593 = (*i_8);
    let _e596 = q_4[0u];
    let _e598 = count_4;
    let _e601 = q_4[1u];
    let _e603 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e593) + _e596) / _e598), _e601), 0f);
    d_11 = _e603.x;
    let _e605 = lightEnters_1;
    if _e605 {
        let _e606 = plane_1;
        let _e607 = d_11;
        let _e609 = (*i_8);
        let _e612 = unnamed_1.cascadeDepths[_e609];
        param_185 = ((_e606 - _e607) * _e612);
        let _e614 = pastOccluder_u0028_f1_u003b((&param_185));
        local_31 = _e614;
    } else {
        let _e615 = plane_1;
        let _e616 = d_11;
        local_31 = step(_e615, _e616);
    }
    let _e618 = local_31;
    let _e619 = v_10;
    v_10 = (_e619 + _e618);
    let _e621 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e621);
    let _e623 = uv_8;
    let _e624 = offset_3;
    let _e626 = lo_5;
    let _e627 = hi_5;
    q_5 = clamp((_e623 + _e624), _e626, _e627);
    let _e629 = z_1;
    let _e630 = slope_1;
    let _e631 = offset_3;
    let _e633 = limit_2;
    let _e635 = limit_2;
    plane_2 = (_e629 + clamp(dot(_e630, _e631), -(_e633), _e635));
    let _e638 = (*i_8);
    let _e641 = q_5[0u];
    let _e643 = count_4;
    let _e646 = q_5[1u];
    let _e648 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e638) + _e641) / _e643), _e646), 0f);
    d_12 = _e648.x;
    let _e650 = lightEnters_1;
    if _e650 {
        let _e651 = plane_2;
        let _e652 = d_12;
        let _e654 = (*i_8);
        let _e657 = unnamed_1.cascadeDepths[_e654];
        param_186 = ((_e651 - _e652) * _e657);
        let _e659 = pastOccluder_u0028_f1_u003b((&param_186));
        local_32 = _e659;
    } else {
        let _e660 = plane_2;
        let _e661 = d_12;
        local_32 = step(_e660, _e661);
    }
    let _e663 = local_32;
    let _e664 = v_10;
    v_10 = (_e664 + _e663);
    let _e666 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e666);
    let _e668 = uv_8;
    let _e669 = offset_4;
    let _e671 = lo_5;
    let _e672 = hi_5;
    q_6 = clamp((_e668 + _e669), _e671, _e672);
    let _e674 = z_1;
    let _e675 = slope_1;
    let _e676 = offset_4;
    let _e678 = limit_2;
    let _e680 = limit_2;
    plane_3 = (_e674 + clamp(dot(_e675, _e676), -(_e678), _e680));
    let _e683 = (*i_8);
    let _e686 = q_6[0u];
    let _e688 = count_4;
    let _e691 = q_6[1u];
    let _e693 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e683) + _e686) / _e688), _e691), 0f);
    d_13 = _e693.x;
    let _e695 = lightEnters_1;
    if _e695 {
        let _e696 = plane_3;
        let _e697 = d_13;
        let _e699 = (*i_8);
        let _e702 = unnamed_1.cascadeDepths[_e699];
        param_187 = ((_e696 - _e697) * _e702);
        let _e704 = pastOccluder_u0028_f1_u003b((&param_187));
        local_33 = _e704;
    } else {
        let _e705 = plane_3;
        let _e706 = d_13;
        local_33 = step(_e705, _e706);
    }
    let _e708 = local_33;
    let _e709 = v_10;
    v_10 = (_e709 + _e708);
    let _e711 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e711);
    let _e713 = uv_8;
    let _e714 = offset_5;
    let _e716 = lo_5;
    let _e717 = hi_5;
    q_7 = clamp((_e713 + _e714), _e716, _e717);
    let _e719 = z_1;
    let _e720 = slope_1;
    let _e721 = offset_5;
    let _e723 = limit_2;
    let _e725 = limit_2;
    plane_4 = (_e719 + clamp(dot(_e720, _e721), -(_e723), _e725));
    let _e728 = (*i_8);
    let _e731 = q_7[0u];
    let _e733 = count_4;
    let _e736 = q_7[1u];
    let _e738 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e728) + _e731) / _e733), _e736), 0f);
    d_14 = _e738.x;
    let _e740 = lightEnters_1;
    if _e740 {
        let _e741 = plane_4;
        let _e742 = d_14;
        let _e744 = (*i_8);
        let _e747 = unnamed_1.cascadeDepths[_e744];
        param_188 = ((_e741 - _e742) * _e747);
        let _e749 = pastOccluder_u0028_f1_u003b((&param_188));
        local_34 = _e749;
    } else {
        let _e750 = plane_4;
        let _e751 = d_14;
        local_34 = step(_e750, _e751);
    }
    let _e753 = local_34;
    let _e754 = v_10;
    v_10 = (_e754 + _e753);
    let _e756 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e756);
    let _e758 = uv_8;
    let _e759 = offset_6;
    let _e761 = lo_5;
    let _e762 = hi_5;
    q_8 = clamp((_e758 + _e759), _e761, _e762);
    let _e764 = z_1;
    let _e765 = slope_1;
    let _e766 = offset_6;
    let _e768 = limit_2;
    let _e770 = limit_2;
    plane_5 = (_e764 + clamp(dot(_e765, _e766), -(_e768), _e770));
    let _e773 = (*i_8);
    let _e776 = q_8[0u];
    let _e778 = count_4;
    let _e781 = q_8[1u];
    let _e783 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e773) + _e776) / _e778), _e781), 0f);
    d_15 = _e783.x;
    let _e785 = lightEnters_1;
    if _e785 {
        let _e786 = plane_5;
        let _e787 = d_15;
        let _e789 = (*i_8);
        let _e792 = unnamed_1.cascadeDepths[_e789];
        param_189 = ((_e786 - _e787) * _e792);
        let _e794 = pastOccluder_u0028_f1_u003b((&param_189));
        local_35 = _e794;
    } else {
        let _e795 = plane_5;
        let _e796 = d_15;
        local_35 = step(_e795, _e796);
    }
    let _e798 = local_35;
    let _e799 = v_10;
    v_10 = (_e799 + _e798);
    let _e801 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e801);
    let _e803 = uv_8;
    let _e804 = offset_7;
    let _e806 = lo_5;
    let _e807 = hi_5;
    q_9 = clamp((_e803 + _e804), _e806, _e807);
    let _e809 = z_1;
    let _e810 = slope_1;
    let _e811 = offset_7;
    let _e813 = limit_2;
    let _e815 = limit_2;
    plane_6 = (_e809 + clamp(dot(_e810, _e811), -(_e813), _e815));
    let _e818 = (*i_8);
    let _e821 = q_9[0u];
    let _e823 = count_4;
    let _e826 = q_9[1u];
    let _e828 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e818) + _e821) / _e823), _e826), 0f);
    d_16 = _e828.x;
    let _e830 = lightEnters_1;
    if _e830 {
        let _e831 = plane_6;
        let _e832 = d_16;
        let _e834 = (*i_8);
        let _e837 = unnamed_1.cascadeDepths[_e834];
        param_190 = ((_e831 - _e832) * _e837);
        let _e839 = pastOccluder_u0028_f1_u003b((&param_190));
        local_36 = _e839;
    } else {
        let _e840 = plane_6;
        let _e841 = d_16;
        local_36 = step(_e840, _e841);
    }
    let _e843 = local_36;
    let _e844 = v_10;
    v_10 = (_e844 + _e843);
    let _e846 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e846);
    let _e848 = uv_8;
    let _e849 = offset_8;
    let _e851 = lo_5;
    let _e852 = hi_5;
    q_10 = clamp((_e848 + _e849), _e851, _e852);
    let _e854 = z_1;
    let _e855 = slope_1;
    let _e856 = offset_8;
    let _e858 = limit_2;
    let _e860 = limit_2;
    plane_7 = (_e854 + clamp(dot(_e855, _e856), -(_e858), _e860));
    let _e863 = (*i_8);
    let _e866 = q_10[0u];
    let _e868 = count_4;
    let _e871 = q_10[1u];
    let _e873 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e863) + _e866) / _e868), _e871), 0f);
    d_17 = _e873.x;
    let _e875 = lightEnters_1;
    if _e875 {
        let _e876 = plane_7;
        let _e877 = d_17;
        let _e879 = (*i_8);
        let _e882 = unnamed_1.cascadeDepths[_e879];
        param_191 = ((_e876 - _e877) * _e882);
        let _e884 = pastOccluder_u0028_f1_u003b((&param_191));
        local_37 = _e884;
    } else {
        let _e885 = plane_7;
        let _e886 = d_17;
        local_37 = step(_e885, _e886);
    }
    let _e888 = local_37;
    let _e889 = v_10;
    v_10 = (_e889 + _e888);
    let _e891 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e891);
    let _e893 = uv_8;
    let _e894 = offset_9;
    let _e896 = lo_5;
    let _e897 = hi_5;
    q_11 = clamp((_e893 + _e894), _e896, _e897);
    let _e899 = z_1;
    let _e900 = slope_1;
    let _e901 = offset_9;
    let _e903 = limit_2;
    let _e905 = limit_2;
    plane_8 = (_e899 + clamp(dot(_e900, _e901), -(_e903), _e905));
    let _e908 = (*i_8);
    let _e911 = q_11[0u];
    let _e913 = count_4;
    let _e916 = q_11[1u];
    let _e918 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e908) + _e911) / _e913), _e916), 0f);
    d_18 = _e918.x;
    let _e920 = lightEnters_1;
    if _e920 {
        let _e921 = plane_8;
        let _e922 = d_18;
        let _e924 = (*i_8);
        let _e927 = unnamed_1.cascadeDepths[_e924];
        param_192 = ((_e921 - _e922) * _e927);
        let _e929 = pastOccluder_u0028_f1_u003b((&param_192));
        local_38 = _e929;
    } else {
        let _e930 = plane_8;
        let _e931 = d_18;
        local_38 = step(_e930, _e931);
    }
    let _e933 = local_38;
    let _e934 = v_10;
    v_10 = (_e934 + _e933);
    let _e936 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e936);
    let _e938 = uv_8;
    let _e939 = offset_10;
    let _e941 = lo_5;
    let _e942 = hi_5;
    q_12 = clamp((_e938 + _e939), _e941, _e942);
    let _e944 = z_1;
    let _e945 = slope_1;
    let _e946 = offset_10;
    let _e948 = limit_2;
    let _e950 = limit_2;
    plane_9 = (_e944 + clamp(dot(_e945, _e946), -(_e948), _e950));
    let _e953 = (*i_8);
    let _e956 = q_12[0u];
    let _e958 = count_4;
    let _e961 = q_12[1u];
    let _e963 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e953) + _e956) / _e958), _e961), 0f);
    d_19 = _e963.x;
    let _e965 = lightEnters_1;
    if _e965 {
        let _e966 = plane_9;
        let _e967 = d_19;
        let _e969 = (*i_8);
        let _e972 = unnamed_1.cascadeDepths[_e969];
        param_193 = ((_e966 - _e967) * _e972);
        let _e974 = pastOccluder_u0028_f1_u003b((&param_193));
        local_39 = _e974;
    } else {
        let _e975 = plane_9;
        let _e976 = d_19;
        local_39 = step(_e975, _e976);
    }
    let _e978 = local_39;
    let _e979 = v_10;
    v_10 = (_e979 + _e978);
    let _e981 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e981);
    let _e983 = uv_8;
    let _e984 = offset_11;
    let _e986 = lo_5;
    let _e987 = hi_5;
    q_13 = clamp((_e983 + _e984), _e986, _e987);
    let _e989 = z_1;
    let _e990 = slope_1;
    let _e991 = offset_11;
    let _e993 = limit_2;
    let _e995 = limit_2;
    plane_10 = (_e989 + clamp(dot(_e990, _e991), -(_e993), _e995));
    let _e998 = (*i_8);
    let _e1001 = q_13[0u];
    let _e1003 = count_4;
    let _e1006 = q_13[1u];
    let _e1008 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e998) + _e1001) / _e1003), _e1006), 0f);
    d_20 = _e1008.x;
    let _e1010 = lightEnters_1;
    if _e1010 {
        let _e1011 = plane_10;
        let _e1012 = d_20;
        let _e1014 = (*i_8);
        let _e1017 = unnamed_1.cascadeDepths[_e1014];
        param_194 = ((_e1011 - _e1012) * _e1017);
        let _e1019 = pastOccluder_u0028_f1_u003b((&param_194));
        local_40 = _e1019;
    } else {
        let _e1020 = plane_10;
        let _e1021 = d_20;
        local_40 = step(_e1020, _e1021);
    }
    let _e1023 = local_40;
    let _e1024 = v_10;
    v_10 = (_e1024 + _e1023);
    let _e1026 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1026);
    let _e1028 = uv_8;
    let _e1029 = offset_12;
    let _e1031 = lo_5;
    let _e1032 = hi_5;
    q_14 = clamp((_e1028 + _e1029), _e1031, _e1032);
    let _e1034 = z_1;
    let _e1035 = slope_1;
    let _e1036 = offset_12;
    let _e1038 = limit_2;
    let _e1040 = limit_2;
    plane_11 = (_e1034 + clamp(dot(_e1035, _e1036), -(_e1038), _e1040));
    let _e1043 = (*i_8);
    let _e1046 = q_14[0u];
    let _e1048 = count_4;
    let _e1051 = q_14[1u];
    let _e1053 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1043) + _e1046) / _e1048), _e1051), 0f);
    d_21 = _e1053.x;
    let _e1055 = lightEnters_1;
    if _e1055 {
        let _e1056 = plane_11;
        let _e1057 = d_21;
        let _e1059 = (*i_8);
        let _e1062 = unnamed_1.cascadeDepths[_e1059];
        param_195 = ((_e1056 - _e1057) * _e1062);
        let _e1064 = pastOccluder_u0028_f1_u003b((&param_195));
        local_41 = _e1064;
    } else {
        let _e1065 = plane_11;
        let _e1066 = d_21;
        local_41 = step(_e1065, _e1066);
    }
    let _e1068 = local_41;
    let _e1069 = v_10;
    v_10 = (_e1069 + _e1068);
    let _e1071 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1071);
    let _e1073 = uv_8;
    let _e1074 = offset_13;
    let _e1076 = lo_5;
    let _e1077 = hi_5;
    q_15 = clamp((_e1073 + _e1074), _e1076, _e1077);
    let _e1079 = z_1;
    let _e1080 = slope_1;
    let _e1081 = offset_13;
    let _e1083 = limit_2;
    let _e1085 = limit_2;
    plane_12 = (_e1079 + clamp(dot(_e1080, _e1081), -(_e1083), _e1085));
    let _e1088 = (*i_8);
    let _e1091 = q_15[0u];
    let _e1093 = count_4;
    let _e1096 = q_15[1u];
    let _e1098 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1088) + _e1091) / _e1093), _e1096), 0f);
    d_22 = _e1098.x;
    let _e1100 = lightEnters_1;
    if _e1100 {
        let _e1101 = plane_12;
        let _e1102 = d_22;
        let _e1104 = (*i_8);
        let _e1107 = unnamed_1.cascadeDepths[_e1104];
        param_196 = ((_e1101 - _e1102) * _e1107);
        let _e1109 = pastOccluder_u0028_f1_u003b((&param_196));
        local_42 = _e1109;
    } else {
        let _e1110 = plane_12;
        let _e1111 = d_22;
        local_42 = step(_e1110, _e1111);
    }
    let _e1113 = local_42;
    let _e1114 = v_10;
    v_10 = (_e1114 + _e1113);
    let _e1116 = v_10;
    return (_e1116 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_11: f32;
    var param_197: i32;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_43: f32;
    var local_44: f32;
    var param_202: i32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;

    let _e352 = (*p_8);
    let _e354 = unnamed.camera;
    let _e358 = unnamed_1.cascadeView;
    depth = dot((_e352 - _e354.xyz), _e358.xyz);
    let _e363 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e363);
    let _e367 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e367;
    i_9 = 0i;
    loop {
        let _e368 = i_9;
        if (_e368 < 4i) {
            let _e370 = i_9;
            let _e371 = count_5;
            if (_e370 >= _e371) {
                break;
            }
            let _e373 = i_9;
            let _e376 = unnamed_1.cascadeSplits[_e373];
            split = _e376;
            let _e377 = depth;
            let _e378 = split;
            if (_e377 <= _e378) {
                let _e380 = i_9;
                param_197 = _e380;
                let _e381 = (*p_8);
                param_198 = _e381;
                let _e382 = (*n_17);
                param_199 = _e382;
                let _e383 = (*dpdx_2);
                param_200 = _e383;
                let _e384 = (*dpdy_2);
                param_201 = _e384;
                let _e385 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201));
                v_11 = _e385;
                let _e386 = split;
                let _e387 = previous_1;
                let _e391 = unnamed_1.cascadeSettings[0u];
                band = ((_e386 - _e387) * _e391);
                let _e393 = band;
                if (_e393 > 0f) {
                    let _e395 = split;
                    let _e396 = band;
                    let _e398 = split;
                    let _e399 = depth;
                    local_43 = smoothstep((_e395 - _e396), _e398, _e399);
                } else {
                    local_43 = 0f;
                }
                let _e401 = local_43;
                f_7 = _e401;
                let _e402 = f_7;
                if (_e402 > 0f) {
                    let _e404 = v_11;
                    let _e405 = i_9;
                    let _e407 = count_5;
                    if ((_e405 + 1i) < _e407) {
                        let _e409 = i_9;
                        param_202 = (_e409 + 1i);
                        let _e411 = (*p_8);
                        param_203 = _e411;
                        let _e412 = (*n_17);
                        param_204 = _e412;
                        let _e413 = (*dpdx_2);
                        param_205 = _e413;
                        let _e414 = (*dpdy_2);
                        param_206 = _e414;
                        let _e415 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_202), (&param_203), (&param_204), (&param_205), (&param_206));
                        local_44 = _e415;
                    } else {
                        local_44 = 1f;
                    }
                    let _e416 = local_44;
                    let _e417 = f_7;
                    v_11 = mix(_e404, _e416, _e417);
                }
                let _e419 = v_11;
                return _e419;
            }
            let _e420 = split;
            previous_1 = _e420;
            continue;
        } else {
            break;
        }
        continuing {
            let _e421 = i_9;
            i_9 = (_e421 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_23: f32;
    var local_45: f32;
    var param_207: f32;

    let _e334 = (*uv_9);
    let _e335 = textureSample(shadowMapTexture, shadowMapSampler, _e334);
    d_23 = _e335.x;
    let _e337 = entersSurface_u0028_();
    if _e337 {
        let _e338 = (*z_2);
        let _e339 = d_23;
        let _e341 = (*range_1);
        param_207 = ((_e338 - _e339) * _e341);
        let _e343 = pastOccluder_u0028_f1_u003b((&param_207));
        local_45 = _e343;
    } else {
        let _e344 = (*z_2);
        let _e345 = d_23;
        local_45 = step(_e344, _e345);
    }
    let _e347 = local_45;
    return _e347;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_24: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_12: f32;
    var param_208: f32;
    var param_209: vec2<f32>;
    var param_210: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_211: f32;
    var param_212: vec2<f32>;
    var param_213: f32;
    var param_214: f32;
    var param_215: vec2<f32>;
    var param_216: f32;
    var param_217: f32;
    var param_218: vec2<f32>;
    var param_219: f32;
    var param_220: f32;
    var param_221: vec2<f32>;
    var param_222: f32;
    var phi_673_: bool;
    var phi_680_: bool;

    let _e352 = (*p_9);
    let _e354 = (*p_9);
    edge_4 = min(_e352.xy, (vec2(1f) - _e354.xy));
    let _e360 = edge_4[0u];
    let _e362 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e360, _e362));
    let _e365 = fade_1;
    let _e366 = (_e365 == 0f);
    phi_673_ = _e366;
    if !(_e366) {
        let _e369 = (*p_9)[2u];
        phi_673_ = (_e369 < 0f);
    }
    let _e372 = phi_673_;
    phi_680_ = _e372;
    if !(_e372) {
        let _e375 = (*p_9)[2u];
        phi_680_ = (_e375 > 1f);
    }
    let _e378 = phi_680_;
    if _e378 {
        return 1f;
    }
    let _e379 = textureDimensions(shadowMapTexture, 0i);
    d_24 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e379)));
    let _e385 = (*p_9)[2u];
    z_3 = (_e385 - 0.00024f);
    range_2 = 0f;
    let _e390 = unnamed.drawLightProjection[0][2u];
    let _e394 = unnamed.drawLightProjection[1][2u];
    let _e398 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e390, _e394, _e398)), 0.000001f));
    let _e403 = z_3;
    param_208 = _e403;
    let _e404 = (*p_9);
    param_209 = _e404.xy;
    let _e406 = range_2;
    param_210 = _e406;
    let _e407 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_208), (&param_209), (&param_210));
    v_12 = _e407;
    let _e408 = d_24;
    a_5 = (_e408 * vec2<f32>(0.53f, 1.23f));
    let _e410 = d_24;
    b_4 = (_e410 * vec2<f32>(1.23f, -0.53f));
    let _e412 = (*p_9);
    let _e414 = a_5;
    let _e416 = z_3;
    param_211 = _e416;
    param_212 = (_e412.xy + _e414);
    let _e417 = range_2;
    param_213 = _e417;
    let _e418 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_211), (&param_212), (&param_213));
    let _e419 = (*p_9);
    let _e421 = a_5;
    let _e423 = z_3;
    param_214 = _e423;
    param_215 = (_e419.xy - _e421);
    let _e424 = range_2;
    param_216 = _e424;
    let _e425 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_214), (&param_215), (&param_216));
    let _e427 = v_12;
    v_12 = (_e427 + (_e418 + _e425));
    let _e429 = (*p_9);
    let _e431 = b_4;
    let _e433 = z_3;
    param_217 = _e433;
    param_218 = (_e429.xy + _e431);
    let _e434 = range_2;
    param_219 = _e434;
    let _e435 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_217), (&param_218), (&param_219));
    let _e436 = (*p_9);
    let _e438 = b_4;
    let _e440 = z_3;
    param_220 = _e440;
    param_221 = (_e436.xy - _e438);
    let _e441 = range_2;
    param_222 = _e441;
    let _e442 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_220), (&param_221), (&param_222));
    let _e444 = v_12;
    v_12 = (_e444 + (_e435 + _e442));
    let _e446 = v_12;
    let _e448 = fade_1;
    return mix(1f, (_e446 * 0.2f), _e448);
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
    var local_46: f32;
    var local_47: f32;
    var param_223: vec4<f32>;
    var param_224: vec4<f32>;
    var param_225: f32;
    var phi_2532_: bool;
    var phi_2571_: bool;
    var phi_2582_: bool;

    phi_2532_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e350 = unnamed_1.smokeMap[3i][2u];
        phi_2532_ = (_e350 < 0.5f);
    }
    let _e353 = phi_2532_;
    if _e353 {
        return 1f;
    }
    let _e356 = unnamed_1.smokeMap[2i];
    let _e357 = (*p_10);
    at_10 = dot(_e356, vec4<f32>(_e357.x, _e357.y, _e357.z, 1f));
    let _e365 = unnamed_1.smokeMap[0i];
    let _e366 = (*p_10);
    let _e374 = unnamed_1.smokeMap[1i];
    let _e375 = (*p_10);
    uv_10 = vec2<f32>(dot(_e365, vec4<f32>(_e366.x, _e366.y, _e366.z, 1f)), dot(_e374, vec4<f32>(_e375.x, _e375.y, _e375.z, 1f)));
    let _e382 = at_10;
    let _e383 = (_e382 <= 0f);
    phi_2571_ = _e383;
    if !(_e383) {
        let _e385 = uv_10;
        phi_2571_ = any((_e385 < vec2<f32>(0f, 0f)));
    }
    let _e389 = phi_2571_;
    phi_2582_ = _e389;
    if !(_e389) {
        let _e391 = uv_10;
        let _e395 = unnamed_1.smokeMap[3i][1u];
        phi_2582_ = any((_e391 >= vec2((_e395 - 1f))));
    }
    let _e401 = phi_2582_;
    if _e401 {
        return 1f;
    }
    let _e402 = uv_10;
    a_6 = vec2<i32>(_e402);
    side_3 = vec2<i32>(2i, 1i);
    let _e407 = unnamed_1.smokeMap[3i][0u];
    let _e410 = a_6;
    let _e411 = side_3;
    corner_1 = (vec2<i32>(i32(_e407), 0i) + (_e410 * _e411));
    let _e414 = uv_10;
    let _e415 = a_6;
    f_8 = (_e414 - vec2<f32>(_e415));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_18 = 0i;
    loop {
        let _e418 = n_18;
        if (_e418 < 4i) {
            let _e420 = n_18;
            let _e422 = n_18;
            smokeStep_1 = vec2<i32>((_e420 & 1i), (_e422 >> u32(1i)));
            let _e426 = corner_1;
            let _e427 = smokeStep_1;
            let _e428 = side_3;
            texel_5 = (_e426 + (_e427 * _e428));
            let _e432 = smokeStep_1[0u];
            if (_e432 == 1i) {
                let _e435 = f_8[0u];
                local_46 = _e435;
            } else {
                let _e437 = f_8[0u];
                local_46 = (1f - _e437);
            }
            let _e439 = local_46;
            let _e441 = smokeStep_1[1u];
            if (_e441 == 1i) {
                let _e444 = f_8[1u];
                local_47 = _e444;
            } else {
                let _e446 = f_8[1u];
                local_47 = (1f - _e446);
            }
            let _e448 = local_47;
            share_2 = (_e439 * _e448);
            let _e450 = share_2;
            let _e451 = texel_5;
            let _e452 = textureLoad(localLightDataTexture, _e451, 0i);
            let _e454 = smokeNear_2;
            smokeNear_2 = (_e454 + (_e452 * _e450));
            let _e456 = share_2;
            let _e457 = texel_5;
            let _e459 = textureLoad(localLightDataTexture, (_e457 + vec2<i32>(1i, 0i)), 0i);
            let _e461 = smokeFar_2;
            smokeFar_2 = (_e461 + (_e459 * _e456));
            continue;
        } else {
            break;
        }
        continuing {
            let _e463 = n_18;
            n_18 = (_e463 + 1i);
        }
    }
    let _e465 = smokeNear_2;
    param_223 = _e465;
    let _e466 = smokeFar_2;
    param_224 = _e466;
    let _e467 = at_10;
    param_225 = _e467;
    let _e468 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_223), (&param_224), (&param_225));
    return _e468;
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
    var local_48: f32;
    var phi_2268_: bool;
    var phi_2275_: bool;
    var phi_2282_: bool;

    phi_2268_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e344 = (*layer_4)[1u];
        phi_2268_ = (_e344 <= 0f);
    }
    let _e347 = phi_2268_;
    phi_2275_ = _e347;
    if !(_e347) {
        let _e350 = (*map)[3u];
        phi_2275_ = (_e350 <= 0f);
    }
    let _e353 = phi_2275_;
    phi_2282_ = _e353;
    if !(_e353) {
        let _e356 = (*l_6)[1u];
        phi_2282_ = (_e356 <= 0.01f);
    }
    let _e359 = phi_2282_;
    if _e359 {
        return 1f;
    }
    let _e361 = (*p_11)[1u];
    let _e363 = (*layer_4)[0u];
    let _e366 = (*layer_4)[1u];
    h_7 = max(((_e361 - _e363) / _e366), 0f);
    let _e369 = h_7;
    if (_e369 >= 1f) {
        return 1f;
    }
    let _e371 = (*p_11);
    let _e373 = (*l_6);
    let _e376 = (*layer_4)[0u];
    let _e378 = (*p_11)[1u];
    let _e381 = (*l_6)[1u];
    let _e385 = (*layer_4);
    let _e389 = (*map)[0u];
    at_11 = ((((_e371.xz + (_e373.xz * ((_e376 - _e378) / _e381))) - _e385.zw) * _e389) - vec2(0.5f));
    let _e393 = at_11;
    side_4 = abs(((_e393 / vec2(127.5f)) - vec2(1f)));
    let _e400 = side_4[0u];
    let _e402 = side_4[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e400, _e402)));
    let _e407 = (*map)[2u];
    light_8 = _e407;
    let _e408 = inside_5;
    if (_e408 > 0f) {
        let _e410 = at_11;
        let _e413 = (*map)[1u];
        texel_6 = (vec2<i32>(_e410) + vec2<i32>(i32(_e413), 0i));
        let _e417 = at_11;
        f_9 = fract(_e417);
        let _e419 = texel_6;
        let _e420 = textureLoad(localLightDataTexture, _e419, 0i);
        let _e421 = texel_6;
        let _e423 = textureLoad(localLightDataTexture, (_e421 + vec2<i32>(1i, 0i)), 0i);
        let _e425 = f_9[0u];
        let _e428 = texel_6;
        let _e430 = textureLoad(localLightDataTexture, (_e428 + vec2<i32>(0i, 1i)), 0i);
        let _e431 = texel_6;
        let _e433 = textureLoad(localLightDataTexture, (_e431 + vec2<i32>(1i, 1i)), 0i);
        let _e435 = f_9[0u];
        let _e439 = f_9[1u];
        depth_1 = mix(mix(_e420, _e423, vec4(_e425)), mix(_e430, _e433, vec4(_e435)), vec4(_e439));
        let _e442 = h_7;
        part_1 = i32((4f * _e442));
        let _e445 = light_8;
        let _e446 = part_1;
        let _e448 = depth_1[_e446];
        let _e449 = part_1;
        if (_e449 < 3i) {
            let _e451 = part_1;
            let _e454 = depth_1[(_e451 + 1i)];
            local_48 = _e454;
        } else {
            local_48 = 0f;
        }
        let _e455 = local_48;
        let _e456 = h_7;
        let _e462 = inside_5;
        light_8 = mix(_e445, exp(-(mix(_e448, _e455, fract((4f * _e456))))), _e462);
    }
    let _e464 = light_8;
    let _e466 = (*map)[3u];
    return mix(1f, _e464, _e466);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_19: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_7: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var clouds: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec4<f32>;
    var param_231: vec4<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var b_5: vec3<f32>;
    var local_49: vec3<f32>;
    var lightEnters_2: bool;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var mapped: f32;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var local_50: f32;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec2<f32>;
    var phi_2964_: bool;

    let _e369 = unnamed.sun;
    param_226 = _e369.xyz;
    param_227 = vec3<f32>(0f, 0f, 0f);
    let _e371 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_226), (&param_227));
    l_7 = _e371;
    let _e372 = world_1;
    param_228 = _e372;
    let _e373 = l_7;
    param_229 = _e373;
    let _e375 = unnamed_1.cloudLayer;
    param_230 = _e375;
    let _e377 = unnamed_1.cloudMap;
    param_231 = _e377;
    let _e378 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_228), (&param_229), (&param_230), (&param_231));
    clouds = _e378;
    let _e379 = world_1;
    let _e380 = smokeBall;
    let _e384 = smokeBall[3u];
    let _e385 = l_7;
    param_232 = ((_e379 + _e380.xyz) + (_e385 * _e384));
    let _e388 = smokeSun_u0028_vf3_u003b((&param_232));
    let _e389 = clouds;
    clouds = (_e389 * _e388);
    phi_2964_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e394 = unnamed_1.cascadeView[3u];
        phi_2964_ = (_e394 < 0.5f);
    }
    let _e397 = phi_2964_;
    if _e397 {
        let _e398 = entersSurface_u0028_();
        if _e398 {
            let _e400 = unnamed.drawLightProjection;
            let _e401 = world_1;
            let _e402 = shadowOffset;
            let _e403 = (_e401 + _e402);
            param_233 = (((_e400 * vec4<f32>(_e403.x, _e403.y, _e403.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e412 = visibility_u0028_vf3_u003b((&param_233));
            let _e413 = clouds;
            return (_e412 * _e413);
        }
        let _e415 = (*through);
        if (_e415 > 0f) {
            let _e417 = shadowCoord_1;
            let _e419 = unnamed.drawLightProjection;
            let _e420 = l_7;
            let _e421 = (*through);
            let _e422 = (_e420 * _e421);
            param_234 = (_e417 + ((_e419 * vec4<f32>(_e422.x, _e422.y, _e422.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e431 = visibility_u0028_vf3_u003b((&param_234));
            let _e432 = clouds;
            return (_e431 * _e432);
        }
        let _e434 = shadowCoord_1;
        param_235 = _e434;
        let _e435 = visibility_u0028_vf3_u003b((&param_235));
        let _e436 = clouds;
        return (_e435 * _e436);
    }
    let _e438 = (*n_19);
    let _e439 = l_7;
    if (dot(_e438, _e439) < 0f) {
        let _e442 = (*n_19);
        local_49 = -(_e442);
    } else {
        let _e444 = (*n_19);
        local_49 = _e444;
    }
    let _e445 = local_49;
    b_5 = _e445;
    let _e446 = entersSurface_u0028_();
    lightEnters_2 = _e446;
    let _e447 = lightEnters_2;
    if _e447 {
        let _e448 = world_1;
        let _e449 = shadowOffset;
        param_236 = (_e448 + _e449);
        let _e451 = l_7;
        param_237 = _e451;
        let _e452 = (*dpdx_3);
        param_238 = _e452;
        let _e453 = (*dpdy_3);
        param_239 = _e453;
        let _e454 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_236), (&param_237), (&param_238), (&param_239));
        let _e455 = clouds;
        return (_e454 * _e455);
    }
    let _e457 = (*through);
    if (_e457 > 0f) {
        let _e459 = world_1;
        let _e460 = l_7;
        let _e461 = (*through);
        param_240 = (_e459 + (_e460 * _e461));
        let _e464 = b_5;
        param_241 = _e464;
        let _e465 = (*dpdx_3);
        param_242 = _e465;
        let _e466 = (*dpdy_3);
        param_243 = _e466;
        let _e467 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_240), (&param_241), (&param_242), (&param_243));
        let _e468 = clouds;
        return (_e467 * _e468);
    }
    let _e470 = world_1;
    param_244 = _e470;
    let _e471 = b_5;
    param_245 = _e471;
    let _e472 = (*dpdx_3);
    param_246 = _e472;
    let _e473 = (*dpdy_3);
    param_247 = _e473;
    let _e474 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_244), (&param_245), (&param_246), (&param_247));
    mapped = _e474;
    let _e475 = mapped;
    if (_e475 > 0f) {
        let _e477 = mapped;
        let _e478 = world_1;
        param_248 = _e478;
        let _e479 = b_5;
        param_249 = _e479;
        let _e480 = l_7;
        param_250 = _e480;
        let _e481 = (*dpdx_3);
        param_251 = _e481;
        let _e482 = (*dpdy_3);
        param_252 = _e482;
        let _e483 = (*depthSlope_1);
        param_253 = _e483;
        let _e484 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_248), (&param_249), (&param_250), (&param_251), (&param_252), (&param_253));
        let _e486 = clouds;
        local_50 = ((_e477 * _e484) * _e486);
    } else {
        local_50 = 0f;
    }
    let _e488 = local_50;
    return _e488;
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
    var local_51: vec2<f32>;

    let _e350 = unnamed_1.snowTracks[0i][3u];
    side_5 = _e350;
    let _e351 = (*p_12);
    let _e356 = unnamed_1.snowTracks[0i][2u];
    at_12 = (_e351.xz / vec2(_e356));
    let _e359 = at_12;
    let _e362 = unnamed_1.snowTracks[0i];
    inside_6 = (_e359 - _e362.xy);
    let _e365 = inside_6;
    let _e366 = side_5;
    let _e367 = inside_6;
    border = min(_e365, (vec2(_e366) - _e367));
    let _e372 = border[0u];
    let _e374 = border[1u];
    if (min(_e372, _e374) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e377 = at_12;
    center_2 = floor(_e377);
    let _e379 = at_12;
    let _e380 = center_2;
    f_10 = (_e379 - _e380);
    let _e383 = f_10[0u];
    let _e387 = f_10[0u];
    let _e391 = f_10[0u];
    let _e394 = f_10[0u];
    let _e396 = f_10[0u];
    let _e400 = f_10[0u];
    let _e403 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e383)) * (1f - _e387)), ((0.5f + _e391) - (_e394 * _e396)), ((0.5f * _e400) * _e403));
    let _e407 = f_10[1u];
    let _e411 = f_10[1u];
    let _e415 = f_10[1u];
    let _e418 = f_10[1u];
    let _e420 = f_10[1u];
    let _e424 = f_10[1u];
    let _e427 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e407)) * (1f - _e411)), ((0.5f + _e415) - (_e418 * _e420)), ((0.5f * _e424) * _e427));
    let _e431 = f_10[0u];
    let _e434 = f_10[0u];
    let _e438 = f_10[0u];
    dx = vec3<f32>((_e431 - 1f), (1f - (2f * _e434)), _e438);
    let _e441 = f_10[1u];
    let _e444 = f_10[1u];
    let _e448 = f_10[1u];
    dz = vec3<f32>((_e441 - 1f), (1f - (2f * _e444)), _e448);
    let _e450 = center_2;
    first_3 = (vec2<i32>(_e450) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e454 = z_4;
        if (_e454 < 3i) {
            x_3 = 0i;
            loop {
                let _e456 = x_3;
                if (_e456 < 3i) {
                    let _e458 = first_3;
                    let _e459 = x_3;
                    let _e460 = z_4;
                    let _e463 = side_5;
                    texel_7 = ((_e458 + vec2<i32>(_e459, _e460)) & vec2((i32(_e463) - 1i)));
                    let _e471 = unnamed_1.snowTracks[1i][1u];
                    let _e474 = texel_7[0u];
                    let _e479 = texel_7[1u];
                    let _e481 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e471) + (_e474 >> u32(1i))), _e479), 0i);
                    pair = _e481;
                    let _e483 = texel_7[0u];
                    if ((_e483 & 1i) == 0i) {
                        let _e486 = pair;
                        local_51 = _e486.xy;
                    } else {
                        let _e488 = pair;
                        local_51 = _e488.zw;
                    }
                    let _e490 = local_51;
                    level_2 = _e490;
                    let _e492 = level_2[1u];
                    let _e494 = (*p_12)[1u];
                    if (abs((_e492 - _e494)) > 0.6f) {
                        continue;
                    }
                    let _e499 = level_2[0u];
                    let _e503 = unnamed_1.snowTracks[1i][0u];
                    let _e506 = x_3;
                    let _e508 = dx[_e506];
                    let _e509 = z_4;
                    let _e511 = wz[_e509];
                    let _e513 = x_3;
                    let _e515 = wx[_e513];
                    let _e516 = z_4;
                    let _e518 = dz[_e516];
                    let _e520 = x_3;
                    let _e522 = wx[_e520];
                    let _e523 = z_4;
                    let _e525 = wz[_e523];
                    let _e529 = track;
                    track = (_e529 + (vec3<f32>((_e508 * _e511), (_e515 * _e518), (_e522 * _e525)) * max((_e499 - _e503), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e531 = x_3;
                    x_3 = (_e531 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e533 = z_4;
            z_4 = (_e533 + 1i);
        }
    }
    let _e538 = unnamed_1.snowTracks[0i][2u];
    let _e539 = track;
    let _e542 = (_e539.xy / vec2(_e538));
    track[0u] = _e542.x;
    track[1u] = _e542.y;
    let _e547 = track;
    let _e548 = side_5;
    let _e551 = border[0u];
    let _e553 = border[1u];
    return (_e547 * smoothstep(2f, (0.1f * _e548), min(_e551, _e553)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e330 = (*p_13);
    a_7 = fract((_e330.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e334 = a_7;
    let _e335 = a_7;
    let _e340 = a_7;
    a_7 = (_e340 + vec3(dot(_e334, (_e335.yzx + vec3(33.33f)))));
    let _e344 = a_7[0u];
    let _e346 = a_7[1u];
    let _e349 = a_7[2u];
    return fract(((_e344 + _e346) * _e349));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_254: vec2<f32>;
    var center_3: vec2<f32>;
    var param_255: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_52: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e344 = layer_5;
        if (_e344 < 2i) {
            let _e346 = (*xz);
            let _e348 = layer_5;
            let _e351 = layer_5;
            p_14 = ((_e346 * 3.1f) + vec2<f32>((f32(_e348) * 17.3f), (f32(_e351) * 7.9f)));
            let _e356 = p_14;
            cell_3 = floor(_e356);
            let _e358 = cell_3;
            let _e359 = layer_5;
            param_254 = (_e358 + vec2((f32(_e359) * 31f)));
            let _e364 = hash21_u0028_vf2_u003b((&param_254));
            seed = _e364;
            let _e365 = cell_3;
            let _e368 = seed;
            let _e369 = cell_3;
            param_255 = (_e369 + vec2(5.7f));
            let _e372 = hash21_u0028_vf2_u003b((&param_255));
            center_3 = ((_e365 + vec2(0.25f)) + (vec2<f32>(_e368, _e372) * 0.5f));
            let _e376 = (*time);
            let _e378 = seed;
            age = fract(((_e376 * 1.1f) + (_e378 * 7.3f)));
            let _e382 = p_14;
            let _e383 = center_3;
            d_25 = (_e382 - _e383);
            let _e385 = d_25;
            r_4 = length(_e385);
            let _e387 = r_4;
            let _e388 = age;
            ring = (_e387 - (_e388 * 0.45f));
            let _e391 = ring;
            let _e394 = ring;
            let _e396 = ring;
            let _e401 = age;
            wave = ((sin((_e391 * 42f)) * exp(((-(_e394) * _e396) * 160f))) * (1f - _e401));
            let _e404 = r_4;
            if (_e404 > 0.0001f) {
                let _e406 = d_25;
                let _e407 = r_4;
                let _e410 = wave;
                local_52 = ((_e406 / vec2(_e407)) * _e410);
            } else {
                local_52 = vec2<f32>(0f, 0f);
            }
            let _e412 = local_52;
            let _e413 = slope_2;
            slope_2 = (_e413 + _e412);
            continue;
        } else {
            break;
        }
        continuing {
            let _e415 = layer_5;
            layer_5 = (_e415 + 1i);
        }
    }
    let _e417 = slope_2;
    return (_e417 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_256: vec2<f32>;
    var param_257: vec2<f32>;
    var param_258: vec2<f32>;
    var param_259: vec2<f32>;

    let _e335 = (*p_15);
    q_16 = floor(_e335);
    let _e337 = (*p_15);
    f_11 = fract(_e337);
    let _e339 = f_11;
    let _e340 = f_11;
    let _e342 = f_11;
    f_11 = ((_e339 * _e340) * (vec2(3f) - (_e342 * 2f)));
    let _e347 = q_16;
    param_256 = _e347;
    let _e348 = hash21_u0028_vf2_u003b((&param_256));
    let _e349 = q_16;
    param_257 = (_e349 + vec2<f32>(1f, 0f));
    let _e351 = hash21_u0028_vf2_u003b((&param_257));
    let _e353 = f_11[0u];
    let _e355 = q_16;
    param_258 = (_e355 + vec2<f32>(0f, 1f));
    let _e357 = hash21_u0028_vf2_u003b((&param_258));
    let _e358 = q_16;
    param_259 = (_e358 + vec2<f32>(1f, 1f));
    let _e360 = hash21_u0028_vf2_u003b((&param_259));
    let _e362 = f_11[0u];
    let _e365 = f_11[1u];
    return mix(mix(_e348, _e351, _e353), mix(_e357, _e360, _e362), _e365);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_10: ptr<function, f32>, ao_2: ptr<function, f32>, n_20: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_260: vec3<f32>;
    var cover_2: f32;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: i32;
    var wet: f32;
    var snow: f32;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_267: vec2<f32>;
    var param_268: vec2<f32>;
    var param_269: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_53: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: f32;
    var level_3: f32;
    var track_1: vec3<f32>;
    var local_54: vec3<f32>;
    var param_272: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_273: vec2<f32>;

    let _e366 = world_1;
    param_260 = _e366;
    let _e367 = shelterCover_u0028_vf3_u003b((&param_260));
    boxes = _e367;
    let _e368 = boxes;
    let _e369 = world_1;
    param_261 = _e369;
    let _e370 = (*geometric);
    param_262 = _e370;
    param_263 = 0i;
    let _e371 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_261), (&param_262), (&param_263));
    cover_2 = max(_e368, _e371);
    let _e376 = unnamed_1.weatherData[0i][0u];
    let _e380 = unnamed_1.weatherData[1i][0u];
    let _e381 = cover_2;
    wet = mix(_e376, _e380, _e381);
    snow = 0f;
    let _e386 = unnamed_1.weatherData[0i][2u];
    let _e390 = unnamed_1.weatherData[1i][1u];
    if ((_e386 + _e390) > 0f) {
        let _e396 = unnamed_1.weatherData[0i][2u];
        let _e400 = unnamed_1.weatherData[1i][1u];
        let _e401 = boxes;
        let _e402 = world_1;
        param_264 = _e402;
        let _e403 = (*geometric);
        param_265 = _e403;
        param_266 = 1i;
        let _e404 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_264), (&param_265), (&param_266));
        snow = mix(_e396, _e400, max(_e401, _e404));
    }
    let _e410 = unnamed_1.weatherData[0i][1u];
    let _e411 = cover_2;
    puddles = (_e410 * (1f - _e411));
    let _e417 = unnamed_1.weatherData[20i][3u];
    let _e418 = cover_2;
    rings = (_e417 * (1f - _e418));
    let _e422 = (*geometric)[1u];
    up = clamp(_e422, 0f, 1f);
    let _e424 = world_1;
    let _e429 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e424.xz / vec2(max(_e429, 0.001f)));
    let _e433 = xz_1;
    param_267 = _e433;
    let _e434 = noise2_u0028_vf2_u003b((&param_267));
    let _e436 = xz_1;
    param_268 = ((_e436 * 2.7f) + vec2(3.1f));
    let _e440 = noise2_u0028_vf2_u003b((&param_268));
    let _e443 = xz_1;
    param_269 = ((_e443 * 7.3f) + vec2(1.7f));
    let _e447 = noise2_u0028_vf2_u003b((&param_269));
    pattern = (((0.62f * _e434) + (0.26f * _e440)) + (0.12f * _e447));
    let _e450 = wet;
    if (_e450 > 0f) {
        let _e452 = wet;
        let _e453 = up;
        let _e457 = pattern;
        w_2 = ((_e452 * (0.45f + (0.55f * _e453))) * (0.85f + (0.3f * _e457)));
        let _e461 = w_2;
        w_2 = clamp(_e461, 0f, 1f);
        let _e463 = w_2;
        let _e465 = (*metallic_4);
        let _e469 = (*base_7);
        (*base_7) = (_e469 * (1f - ((0.5f * _e463) * (1f - _e465))));
        let _e471 = (*roughness_10);
        let _e472 = (*roughness_10);
        let _e474 = w_2;
        (*roughness_10) = mix(_e471, min(_e472, 0.12f), _e474);
    }
    let _e476 = puddles;
    let _e478 = up;
    if ((_e476 > 0f) && (_e478 > 0.9f)) {
        let _e481 = puddles;
        let _e484 = puddles;
        let _e487 = pattern;
        let _e490 = up;
        water = (smoothstep(((1f - _e481) - 0.04f), ((1f - _e484) + 0.04f), (1f - _e487)) * smoothstep(0.9f, 0.97f, _e490));
        let _e493 = water;
        let _e495 = (*metallic_4);
        let _e499 = (*base_7);
        (*base_7) = (_e499 * (1f - ((0.35f * _e493) * (1f - _e495))));
        let _e501 = (*metallic_4);
        let _e502 = water;
        (*metallic_4) = mix(_e501, 0f, _e502);
        let _e504 = (*roughness_10);
        let _e505 = water;
        (*roughness_10) = mix(_e504, 0.02f, _e505);
        let _e507 = (*ao_2);
        let _e508 = water;
        (*ao_2) = mix(_e507, 1f, _e508);
        let _e510 = rings;
        if (_e510 > 0f) {
            let _e512 = rings;
            let _e513 = world_1;
            param_270 = _e513.xz;
            let _e517 = unnamed.camera[3u];
            param_271 = _e517;
            let _e518 = ripples_u0028_vf2_u003b_f1_u003b((&param_270), (&param_271));
            local_53 = (_e518 * _e512);
        } else {
            local_53 = vec2<f32>(0f, 0f);
        }
        let _e520 = local_53;
        slope_3 = _e520;
        let _e521 = (*n_20);
        let _e523 = slope_3[0u];
        let _e526 = slope_3[1u];
        let _e530 = water;
        (*n_20) = normalize(mix(_e521, normalize(vec3<f32>(-(_e523), 1f, -(_e526))), vec3(_e530)));
    }
    let _e534 = snow;
    if (_e534 > 0f) {
        let _e536 = up;
        level_3 = smoothstep(0.35f, 0.8f, _e536);
        let _e541 = unnamed_1.snowTracks[1i][3u];
        if (_e541 > 0.5f) {
            let _e543 = world_1;
            param_272 = _e543;
            let _e544 = snowTrack_u0028_vf3_u003b((&param_272));
            local_54 = _e544;
        } else {
            local_54 = vec3<f32>(0f, 0f, 0f);
        }
        let _e545 = local_54;
        track_1 = _e545;
        let _e546 = snow;
        let _e550 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e546 * _e550);
        let _e553 = track_1[2u];
        let _e556 = snow;
        snow = (_e556 * (1f - smoothstep(0.75f, 1f, _e553)));
        let _e558 = level_3;
        let _e559 = snow;
        let _e562 = snow;
        let _e565 = pattern;
        let _e568 = world_1;
        param_273 = (_e568.xz * 9.1f);
        let _e571 = noise2_u0028_vf2_u003b((&param_273));
        lying = (_e558 * smoothstep(((1f - _e559) - 0.1f), ((1f - _e562) + 0.1f), ((1f - (0.5f * _e565)) - (0.5f * _e571))));
        let _e576 = lying;
        snowCover = _e576;
        let _e577 = (*base_7);
        let _e579 = track_1[2u];
        let _e583 = lying;
        (*base_7) = mix(_e577, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e579))), vec3(_e583));
        let _e586 = (*metallic_4);
        let _e587 = lying;
        (*metallic_4) = mix(_e586, 0f, _e587);
        let _e589 = (*roughness_10);
        let _e590 = lying;
        (*roughness_10) = mix(_e589, 0.7f, _e590);
        let _e592 = (*ao_2);
        let _e593 = lying;
        let _e596 = track_1[2u];
        let _e598 = level_3;
        (*ao_2) = (mix(_e592, 1f, _e593) * (1f - ((0.45f * _e596) * _e598)));
        let _e602 = (*n_20);
        let _e603 = (*geometric);
        let _e604 = lying;
        let _e607 = level_3;
        let _e608 = thickness_1;
        let _e611 = track_1[0u];
        let _e613 = track_1[1u];
        (*n_20) = normalize((mix(_e602, _e603, vec3(_e604)) + (vec3<f32>(_e611, 0f, _e613) * (_e607 * _e608))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;

    let _e335 = coord_1;
    let _e337 = dpdx(_e335.xy);
    uvX = _e337;
    let _e338 = coord_1;
    let _e340 = dpdy(_e338.xy);
    uvY = _e340;
    let _e342 = uvX[0u];
    let _e344 = uvY[1u];
    let _e347 = uvX[1u];
    let _e349 = uvY[0u];
    det_1 = ((_e342 * _e344) - (_e347 * _e349));
    let _e352 = (*dpdy_4);
    let _e354 = uvX[0u];
    let _e356 = (*dpdx_4);
    let _e358 = uvY[0u];
    let _e361 = det_1;
    param_274 = (((_e352 * _e354) - (_e356 * _e358)) * select(1f, -1f, (_e361 < 0f)));
    param_275 = vec3<f32>(0f, 1f, 0f);
    let _e365 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    return _e365;
}

fn backFace_u0028_() -> bool {
    let _e328 = gl_FrontFacing_1;
    let _e330 = mapRegion_1[3u];
    return (_e328 == ((i32(_e330) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_55: vec2<f32>;

    let _e331 = mapRegion_1[1u];
    let _e333 = (*bit);
    if ((i32(_e331) & _e333) != 0i) {
        let _e336 = coord_1;
        local_55 = _e336.zw;
    } else {
        let _e338 = coord_1;
        local_55 = _e338.xy;
    }
    let _e340 = local_55;
    return _e340;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e330 = mapRegion_1[0u];
    let _e332 = (*bit_1);
    return ((i32(_e330) & _e332) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_276: i32;
    var param_277: i32;
    var flags: i32;
    var mode: i32;
    var phi_491_: bool;
    var phi_505_: bool;

    let _e334 = unnamed.baseFactor;
    let _e335 = albedo_1;
    base_8 = (_e334 * _e335);
    param_276 = 1i;
    let _e337 = hasMap_u0028_i1_u003b((&param_276));
    if _e337 {
        param_277 = 1i;
        let _e338 = mapUV_u0028_i1_u003b((&param_277));
        let _e339 = textureSample(baseMapTexture, baseMapSampler, _e338);
        let _e340 = base_8;
        base_8 = (_e340 * _e339);
    }
    let _e343 = mapRegion_1[3u];
    flags = i32(_e343);
    let _e345 = flags;
    mode = (_e345 & 3i);
    let _e347 = flags;
    let _e349 = ((_e347 & 4i) == 0i);
    phi_491_ = _e349;
    if _e349 {
        let _e350 = backFace_u0028_();
        phi_491_ = _e350;
    }
    let _e352 = phi_491_;
    if _e352 {
        discard;
    }
    let _e353 = mode;
    let _e354 = (_e353 == 1i);
    phi_505_ = _e354;
    if _e354 {
        let _e356 = base_8[3u];
        let _e358 = mapRegion_1[2u];
        phi_505_ = (_e356 < _e358);
    }
    let _e361 = phi_505_;
    if _e361 {
        discard;
    }
    let _e362 = mode;
    if (_e362 != 2i) {
        base_8[3u] = 1f;
    }
    let _e365 = base_8;
    return _e365;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_21: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_1: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_278: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_56: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;

    let _e345 = world_1;
    let _e346 = dpdx(_e345);
    dx_1 = _e346;
    let _e347 = world_1;
    let _e348 = dpdy(_e347);
    dy = _e348;
    param_278 = 2i;
    let _e349 = mapUV_u0028_i1_u003b((&param_278));
    normalUV = _e349;
    let _e350 = normalUV;
    let _e351 = dpdx(_e350);
    uvX_1 = _e351;
    let _e352 = normalUV;
    let _e353 = dpdy(_e352);
    uvY_1 = _e353;
    let _e355 = uvX_1[0u];
    let _e357 = uvY_1[1u];
    let _e360 = uvX_1[1u];
    let _e362 = uvY_1[0u];
    det_2 = ((_e355 * _e357) - (_e360 * _e362));
    let _e365 = det_2;
    let _e366 = det_2;
    let _e368 = uvX_1;
    let _e369 = uvX_1;
    let _e372 = uvY_1;
    let _e373 = uvY_1;
    if ((_e365 * _e366) <= ((0.0000000001f * dot(_e368, _e369)) * dot(_e372, _e373))) {
        let _e377 = (*n_21);
        return _e377;
    }
    let _e378 = dx_1;
    let _e380 = uvY_1[1u];
    let _e382 = dy;
    let _e384 = uvX_1[1u];
    let _e387 = det_2;
    du = (((_e378 * _e380) - (_e382 * _e384)) * sign(_e387));
    let _e390 = dy;
    let _e392 = uvX_1[0u];
    let _e394 = dx_1;
    let _e396 = uvY_1[0u];
    let _e399 = det_2;
    dv = (((_e390 * _e392) - (_e394 * _e396)) * sign(_e399));
    let _e402 = du;
    let _e403 = (*n_21);
    let _e404 = (*n_21);
    let _e405 = du;
    tangent = (_e402 - (_e403 * dot(_e404, _e405)));
    let _e409 = tangent;
    let _e410 = tangent;
    let _e412 = du;
    let _e413 = du;
    if (dot(_e409, _e410) <= (0.0000000001f * dot(_e412, _e413))) {
        let _e417 = (*n_21);
        return _e417;
    }
    let _e418 = tangent;
    tangent = normalize(_e418);
    let _e420 = (*n_21);
    let _e421 = tangent;
    bitangent = cross(_e420, _e421);
    let _e423 = bitangent;
    let _e424 = dv;
    handedness = dot(_e423, _e424);
    let _e426 = handedness;
    let _e427 = handedness;
    let _e429 = dv;
    let _e430 = dv;
    if ((_e426 * _e427) <= (0.0000000001f * dot(_e429, _e430))) {
        let _e434 = (*n_21);
        return _e434;
    }
    let _e435 = (*sampleRGB);
    local_56 = ((_e435 * 2f) - vec3(1f));
    let _e441 = unnamed.emissionNormal[3u];
    let _e442 = local_56;
    let _e444 = (_e442.xy * _e441);
    local_56[0u] = _e444.x;
    local_56[1u] = _e444.y;
    let _e449 = tangent;
    let _e451 = local_56[0u];
    let _e453 = bitangent;
    let _e454 = handedness;
    let _e458 = local_56[1u];
    let _e461 = (*n_21);
    let _e463 = local_56[2u];
    param_279 = (((_e449 * _e451) + ((_e453 * sign(_e454)) * _e458)) + (_e461 * _e463));
    let _e466 = (*n_21);
    param_280 = _e466;
    let _e467 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
    return _e467;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_22: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_283: i32;
    var encoded: vec3<f32>;
    var param_284: i32;
    var xy: vec2<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: i32;
    var param_288: i32;
    var param_289: i32;
    var param_290: i32;
    var param_291: i32;
    var param_292: i32;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_57: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_11: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: f32;
    var param_301: f32;
    var param_302: f32;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var transmittedFraction: f32;
    var local_58: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var l_8: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var local_59: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var local_60: f32;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec2<f32>;
    var param_321: f32;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: f32;
    var param_329: vec3<f32>;
    var param_330: f32;
    var param_331: f32;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: f32;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: f32;
    var param_341: f32;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_61: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_346: i32;
    var entry_1: vec2<f32>;
    var local_62: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_347: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_348: i32;
    var intensity_1: vec4<f32>;
    var param_349: i32;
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
    var param_350: i32;
    var param_351: i32;
    var param_352: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_353: i32;
    var settings_1: vec4<f32>;
    var param_354: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_355: f32;
    var param_356: bool;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: f32;
    var param_360: f32;
    var local_63: f32;
    var param_361: i32;
    var param_362: i32;
    var param_363: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_367: f32;
    var param_368: f32;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: f32;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: f32;
    var param_382: f32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: f32;
    var param_387: vec3<f32>;
    var param_388: f32;
    var param_389: f32;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: vec3<f32>;
    var param_394: vec3<f32>;
    var param_395: f32;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: f32;
    var param_400: f32;
    var param_401: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_64: f32;
    var reflection_2: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: f32;
    var param_406: f32;
    var param_407: f32;
    var param_408: vec3<f32>;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored_1: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: f32;
    var param_414: f32;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_418: vec3<f32>;
    var param_419: f32;
    var param_420: f32;
    var param_421: vec3<f32>;
    var view_1: i32;
    var param_422: i32;
    var param_423: vec3<f32>;
    var param_424: vec3<f32>;
    var param_425: f32;
    var param_426: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var param_429: f32;
    var radiance: vec3<f32>;
    var param_430: vec3<f32>;
    var fresnelLoss: f32;
    var param_431: vec3<f32>;
    var param_432: vec3<f32>;
    var param_433: f32;
    var param_434: vec3<f32>;
    var phi_9148_: bool;
    var phi_9225_: bool;
    var phi_9335_: bool;
    var phi_9343_: bool;
    var phi_9355_: bool;
    var phi_9370_: bool;
    var phi_9857_: bool;

    let _e572 = unnamed.emissionNormal;
    emission = _e572.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e574 = surfaceNormal_1;
    param_281 = _e574;
    param_282 = vec3<f32>(0f, 1f, 0f);
    let _e575 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_281), (&param_282));
    n_22 = _e575;
    let _e576 = world_1;
    let _e577 = dpdx(_e576);
    dpdx_5 = _e577;
    let _e578 = world_1;
    let _e579 = dpdy(_e578);
    dpdy_5 = _e579;
    let _e581 = gl_FragCoord_1[2u];
    let _e582 = dpdx(_e581);
    let _e584 = gl_FragCoord_1[2u];
    let _e585 = dpdy(_e584);
    depthSlope_2 = vec2<f32>(_e582, _e585);
    param_283 = 2i;
    let _e587 = hasMap_u0028_i1_u003b((&param_283));
    if _e587 {
        param_284 = 2i;
        let _e588 = mapUV_u0028_i1_u003b((&param_284));
        let _e589 = textureSample(normalMapTexture, normalMapSampler, _e588);
        encoded = _e589.xyz;
        let _e592 = mapRegion_1[3u];
        if ((i32(_e592) & 16i) != 0i) {
            let _e596 = encoded;
            xy = ((_e596.xy * 2f) - vec2(1f));
            let _e601 = xy;
            let _e602 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e601, _e602))))));
        }
        let _e610 = n_22;
        param_285 = _e610;
        let _e611 = encoded;
        param_286 = _e611;
        let _e612 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_285), (&param_286));
        n_22 = _e612;
    }
    param_287 = 4i;
    let _e613 = hasMap_u0028_i1_u003b((&param_287));
    if _e613 {
        param_288 = 4i;
        let _e614 = mapUV_u0028_i1_u003b((&param_288));
        let _e615 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e614);
        let _e616 = _e615.yz;
        orm[1u] = _e616.x;
        orm[2u] = _e616.y;
    }
    param_289 = 8i;
    let _e621 = hasMap_u0028_i1_u003b((&param_289));
    if _e621 {
        param_290 = 8i;
        let _e622 = mapUV_u0028_i1_u003b((&param_290));
        let _e623 = textureSample(occlusionMapTexture, occlusionMapSampler, _e622);
        orm[0u] = _e623.x;
    }
    param_291 = 16i;
    let _e626 = hasMap_u0028_i1_u003b((&param_291));
    if _e626 {
        param_292 = 16i;
        let _e627 = mapUV_u0028_i1_u003b((&param_292));
        let _e628 = textureSample(emissiveMapTexture, emissiveMapSampler, _e627);
        let _e630 = emission;
        emission = (_e630 * _e628.xyz);
    }
    let _e632 = mappedBase_u0028_();
    base_9 = _e632;
    let _e633 = backFace_u0028_();
    if _e633 {
        let _e634 = n_22;
        n_22 = -(_e634);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e638 = unnamed.drawFiber[3u];
    isStrand = (_e638 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e640 = isStrand;
    if _e640 {
        let _e643 = unnamed.drawFiber[3u];
        if (_e643 > 1.5f) {
            let _e645 = surfaceNormal_1;
            param_293 = _e645;
            param_294 = vec3<f32>(0f, 1f, 0f);
            let _e646 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
            local_57 = _e646;
        } else {
            let _e647 = dpdx_5;
            param_295 = _e647;
            let _e648 = dpdy_5;
            param_296 = _e648;
            let _e649 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_295), (&param_296));
            local_57 = _e649;
        }
        let _e650 = local_57;
        strand = _e650;
    }
    let _e652 = unnamed.drawScatter;
    scatter_2 = _e652.xyz;
    let _e655 = metalRoughOcclusion[0u];
    let _e657 = orm[2u];
    metallic_5 = clamp((_e655 * _e657), 0f, 1f);
    let _e661 = metalRoughOcclusion[1u];
    let _e663 = orm[1u];
    roughness_11 = clamp((_e661 * _e663), 0.045f, 1f);
    let _e667 = orm[0u];
    let _e669 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e667, _e669);
    let _e672 = unnamed.drawThin;
    thin = _e672.xyz;
    let _e677 = unnamed_1.weatherData[1i][3u];
    let _e678 = (_e677 > 0f);
    phi_9148_ = _e678;
    if !(_e678) {
        let _e682 = unnamed_1.weatherData[0i];
        let _e685 = unnamed_1.weatherData[0i];
        let _e690 = unnamed_1.weatherData[1i][0u];
        let _e695 = unnamed_1.weatherData[1i][1u];
        phi_9148_ = (((dot(_e682, _e685) + _e690) + _e695) > 0f);
    }
    let _e699 = phi_9148_;
    weather = _e699;
    if NO_WEATHER {
        weather = false;
    }
    let _e700 = weather;
    if _e700 {
        let _e701 = base_9;
        b_6 = _e701.xyz;
        let _e703 = surfaceNormal_1;
        param_297 = _e703;
        param_298 = vec3<f32>(0f, 1f, 0f);
        let _e704 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_297), (&param_298));
        let _e705 = b_6;
        param_299 = _e705;
        let _e706 = metallic_5;
        param_300 = _e706;
        let _e707 = roughness_11;
        param_301 = _e707;
        let _e708 = ao_3;
        param_302 = _e708;
        let _e709 = n_22;
        param_303 = _e709;
        param_304 = _e704;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_299), (&param_300), (&param_301), (&param_302), (&param_303), (&param_304));
        let _e710 = param_299;
        b_6 = _e710;
        let _e711 = param_300;
        metallic_5 = _e711;
        let _e712 = param_301;
        roughness_11 = _e712;
        let _e713 = param_302;
        ao_3 = _e713;
        let _e714 = param_303;
        n_22 = _e714;
        let _e715 = b_6;
        base_9[0u] = _e715.x;
        base_9[1u] = _e715.y;
        base_9[2u] = _e715.z;
    }
    let _e725 = unnamed_1.localLights[2i][3u];
    if (_e725 > 0.5f) {
        let _e728 = metalRoughOcclusion[3u];
        let _e730 = metallic_5;
        local_58 = (clamp(_e728, 0f, 1f) * (1f - _e730));
    } else {
        local_58 = 0f;
    }
    let _e733 = local_58;
    transmittedFraction = _e733;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e734 = base_9;
    let _e736 = transmittedFraction;
    shadedBase = (_e734.xyz * (1f - _e736));
    let _e739 = metallic_5;
    let _e741 = snowCover;
    let _e744 = scatter_2;
    scatter_2 = (_e744 * ((1f - _e739) * (1f - _e741)));
    let _e748 = unnamed.drawScatter[3u];
    let _e749 = (_e748 > 0f);
    phi_9225_ = _e749;
    if _e749 {
        let _e750 = scatter_2;
        phi_9225_ = any((_e750 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e754 = phi_9225_;
    isSoft = _e754;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e755 = surfaceNormal_1;
    param_305 = _e755;
    let _e756 = n_22;
    param_306 = _e756;
    let _e757 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_305), (&param_306));
    smoothNormal_1 = _e757;
    let _e758 = backFace_u0028_();
    if _e758 {
        let _e759 = smoothNormal_1;
        smoothNormal_1 = -(_e759);
    }
    let _e761 = snowCover;
    if (_e761 > 0.5f) {
        isStrand = false;
    }
    let _e763 = isSoft;
    if _e763 {
        let _e766 = unnamed.drawScatter[3u];
        lightDepth = _e766;
        let _e767 = smoothNormal_1;
        let _e770 = unnamed.drawScatter[3u];
        shadowOffset = (_e767 * _e770);
    }
    let _e772 = isStrand;
    if _e772 {
        isSoft = false;
        let _e775 = unnamed.drawFiber[2u];
        lightDepth = _e775;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e776 = metallic_5;
    let _e778 = snowCover;
    let _e781 = thin;
    thin = (_e781 * ((1f - _e776) * (1f - _e778)));
    let _e783 = thin;
    translucent = any((_e783 > vec3<f32>(0f, 0f, 0f)));
    let _e786 = shadedBase;
    let _e787 = thin;
    let _e792 = shadedBase;
    shadedBase = (_e792 / max(vec3<f32>(1f, 1f, 1f), (_e786 * (vec3(1f) + _e787))));
    let _e794 = shadedBase;
    let _e795 = thin;
    farBase = (_e794 * _e795);
    let _e798 = unnamed.camera;
    let _e800 = world_1;
    param_307 = (_e798.xyz - _e800);
    let _e802 = n_22;
    param_308 = _e802;
    let _e803 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
    v_13 = _e803;
    let _e805 = unnamed.sun;
    param_309 = _e805.xyz;
    param_310 = vec3<f32>(0f, 0f, 0f);
    let _e807 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_309), (&param_310));
    l_8 = _e807;
    let _e808 = isStrand;
    if _e808 {
        let _e811 = unnamed.drawFiber[3u];
        if (_e811 > 1.5f) {
            let _e813 = strand;
            let _e814 = v_13;
            param_311 = (_e813 + (_e814 * 0.5f));
            let _e817 = strand;
            param_312 = _e817;
            let _e818 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_311), (&param_312));
            local_59 = _e818;
        } else {
            let _e819 = v_13;
            let _e820 = strand;
            let _e821 = v_13;
            let _e822 = strand;
            param_313 = (_e819 - (_e820 * dot(_e821, _e822)));
            let _e826 = n_22;
            param_314 = _e826;
            let _e827 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_313), (&param_314));
            local_59 = _e827;
        }
        let _e828 = local_59;
        n_22 = _e828;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9335_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e832 = unnamed_1.cascadeView[3u];
        phi_9335_ = (_e832 < 0.5f);
    }
    let _e835 = phi_9335_;
    phi_9343_ = _e835;
    if !(_e835) {
        let _e837 = n_22;
        let _e838 = l_8;
        phi_9343_ = (dot(_e837, _e838) > 0f);
    }
    let _e842 = phi_9343_;
    let _e843 = translucent;
    let _e845 = isSoft;
    let _e847 = isStrand;
    let _e848 = (((_e842 || _e843) || _e845) || _e847);
    phi_9355_ = _e848;
    if !(_e848) {
        let _e850 = debugView_u0028_();
        phi_9355_ = (_e850 == 9i);
    }
    let _e853 = phi_9355_;
    if _e853 {
        let _e854 = surfaceNormal_1;
        param_315 = _e854;
        let _e855 = n_22;
        param_316 = _e855;
        let _e856 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_315), (&param_316));
        let _e857 = translucent;
        phi_9370_ = _e857;
        if _e857 {
            let _e858 = n_22;
            let _e859 = l_8;
            phi_9370_ = (dot(_e858, _e859) < 0f);
        }
        let _e863 = phi_9370_;
        if _e863 {
            let _e866 = unnamed.drawThin[3u];
            local_60 = _e866;
        } else {
            local_60 = 0f;
        }
        param_317 = _e856;
        let _e867 = dpdx_5;
        param_318 = _e867;
        let _e868 = dpdy_5;
        param_319 = _e868;
        let _e869 = depthSlope_2;
        param_320 = _e869;
        let _e870 = local_60;
        param_321 = _e870;
        let _e871 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_317), (&param_318), (&param_319), (&param_320), (&param_321));
        shadow_3 = _e871;
        let _e872 = shadow_3;
        if (_e872 > 0f) {
            let _e874 = isStrand;
            if _e874 {
                let _e875 = shadedBase;
                param_322 = _e875;
                let _e876 = roughness_11;
                param_323 = _e876;
                param_324 = 1f;
                let _e877 = strand;
                param_325 = _e877;
                let _e878 = v_13;
                param_326 = _e878;
                let _e879 = l_8;
                param_327 = _e879;
                let _e880 = shadow_3;
                param_328 = _e880;
                let _e881 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328));
                direct_1 = _e881;
            } else {
                let _e882 = isSoft;
                if _e882 {
                    let _e883 = shadedBase;
                    param_329 = _e883;
                    let _e884 = roughness_11;
                    param_330 = _e884;
                    param_331 = 1f;
                    let _e885 = scatter_2;
                    param_332 = _e885;
                    let _e886 = n_22;
                    param_333 = _e886;
                    let _e887 = smoothNormal_1;
                    param_334 = _e887;
                    let _e888 = v_13;
                    param_335 = _e888;
                    let _e889 = l_8;
                    param_336 = _e889;
                    let _e890 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336));
                    let _e891 = shadow_3;
                    param_337 = _e891;
                    let _e892 = scatter_2;
                    param_338 = _e892;
                    let _e893 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_337), (&param_338));
                    let _e894 = shadow_3;
                    direct_1 = (_e890 * (_e893 / vec3(_e894)));
                } else {
                    let _e898 = shadedBase;
                    param_339 = _e898;
                    let _e899 = metallic_5;
                    param_340 = _e899;
                    let _e900 = roughness_11;
                    param_341 = _e900;
                    param_342 = 1f;
                    let _e901 = n_22;
                    param_343 = _e901;
                    let _e902 = v_13;
                    param_344 = _e902;
                    let _e903 = l_8;
                    param_345 = _e903;
                    let _e904 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345));
                    direct_1 = _e904;
                }
            }
            let _e905 = translucent;
            if _e905 {
                let _e906 = farBase;
                let _e907 = n_22;
                let _e908 = l_8;
                let _e914 = direct_1;
                direct_1 = (_e914 + (_e906 * (0.96f * max(-(dot(_e907, _e908)), 0f))));
            }
            let _e918 = unnamed_1.skyLight[0i];
            let _e920 = shadow_3;
            let _e922 = direct_1;
            direct_1 = (_e922 * (_e918.xyz * _e920));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e927 = unnamed_1.localLights[0i][0u];
    clustered = (_e927 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e929 = clustered;
    if _e929 {
        let _e932 = unnamed_1.localLights[1i];
        grid_3 = _e932;
        let _e935 = unnamed_1.localLights[2i];
        slices = _e935;
        let _e936 = screenPosition;
        let _e939 = screenPosition[2u];
        ndc_6 = (_e936.xy / vec2(_e939));
        let _e942 = ndc_6;
        let _e946 = grid_3;
        let _e950 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e942 * 0.5f) + vec2(0.5f)) * _e946.xy)), vec2<f32>(0f, 0f), (_e950.xy - vec2(1f))));
        let _e956 = world_1;
        let _e958 = unnamed.camera;
        range_3 = length((_e956 - _e958.xyz));
        let _e962 = range_3;
        let _e964 = slices[0u];
        if (_e962 <= _e964) {
            local_61 = 0i;
        } else {
            let _e966 = range_3;
            let _e968 = slices[0u];
            let _e972 = slices[1u];
            local_61 = i32(floor((log((_e966 / _e968)) * _e972)));
        }
        let _e976 = local_61;
        slice = _e976;
        let _e977 = slice;
        let _e979 = grid_3[2u];
        if (_e977 < i32(_e979)) {
            let _e982 = slice;
            let _e984 = grid_3[1u];
            let _e988 = tile_3[1u];
            let _e991 = grid_3[0u];
            let _e995 = tile_3[0u];
            cluster = ((((_e982 * i32(_e984)) + _e988) * i32(_e991)) + _e995);
            let _e998 = grid_3[3u];
            let _e1000 = cluster;
            param_346 = (i32(_e998) + (_e1000 / 2i));
            let _e1003 = lightTexel_u0028_i1_u003b((&param_346));
            ranges = _e1003;
            let _e1004 = cluster;
            if ((_e1004 & 1i) == 0i) {
                let _e1007 = ranges;
                local_62 = _e1007.xy;
            } else {
                let _e1009 = ranges;
                local_62 = _e1009.zw;
            }
            let _e1011 = local_62;
            entry_1 = _e1011;
            let _e1013 = entry_1[0u];
            first_4 = i32(_e1013);
            let _e1016 = entry_1[1u];
            count_6 = i32(_e1016);
        }
    }
    k_5 = 0i;
    loop {
        let _e1018 = k_5;
        let _e1019 = count_6;
        if (_e1018 < _e1019) {
            let _e1021 = first_4;
            let _e1022 = k_5;
            item = (_e1021 + _e1022);
            let _e1027 = unnamed_1.localLights[2i][2u];
            let _e1029 = item;
            param_347 = (i32(_e1027) + (_e1029 / 4i));
            let _e1032 = lightTexel_u0028_i1_u003b((&param_347));
            let _e1033 = item;
            let _e1034 = (_e1033 & 3i);
            i_10 = i32(select(select(select(_e1032[0i], _e1032[1i], (1i == _e1034)), _e1032[2i], (2i == _e1034)), _e1032[3i], (3i == _e1034)));
            let _e1050 = i_10;
            offset_14 = (4i * _e1050);
            let _e1052 = offset_14;
            param_348 = _e1052;
            let _e1053 = lightTexel_u0028_i1_u003b((&param_348));
            source = _e1053;
            let _e1054 = offset_14;
            param_349 = (_e1054 + 1i);
            let _e1056 = lightTexel_u0028_i1_u003b((&param_349));
            intensity_1 = _e1056;
            let _e1057 = intensity_1;
            if !(any((_e1057.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1062 = source;
            let _e1064 = world_1;
            delta_1 = (_e1062.xyz - _e1064);
            let _e1066 = delta_1;
            let _e1067 = delta_1;
            d2_ = dot(_e1066, _e1067);
            let _e1070 = source[3u];
            let _e1072 = source[3u];
            r2_ = (_e1070 * _e1072);
            let _e1074 = d2_;
            let _e1076 = d2_;
            let _e1077 = r2_;
            if ((_e1074 <= 0.00000000000000000001f) || (_e1076 >= _e1077)) {
                continue;
            }
            let _e1080 = delta_1;
            let _e1081 = d2_;
            toward = (_e1080 * inverseSqrt(_e1081));
            let _e1085 = intensity_1[3u];
            spot_1 = (_e1085 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1088 = intensity_1[3u];
            if (abs((_e1088 - 0.5f)) > 1f) {
                let _e1095 = unnamed_1.localLights[1i][3u];
                let _e1097 = i_10;
                let _e1101 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1095) + (3i * (_e1097 - i32(_e1101))));
                let _e1106 = moreAt;
                param_350 = _e1106;
                let _e1107 = lightTexel_u0028_i1_u003b((&param_350));
                lampMore = _e1107;
                let _e1109 = lampMore[0u];
                let _e1113 = unnamed.drawLayers[0u];
                if ((i32(_e1109) & i32(_e1113)) == 0i) {
                    continue;
                }
                let _e1118 = lampMore[2u];
                isArea = (_e1118 > 0f);
                let _e1120 = isArea;
                if _e1120 {
                    spot_1 = false;
                    let _e1121 = moreAt;
                    param_351 = (_e1121 + 1i);
                    let _e1123 = lightTexel_u0028_i1_u003b((&param_351));
                    areaSide_2 = _e1123;
                    let _e1124 = moreAt;
                    param_352 = (_e1124 + 2i);
                    let _e1126 = lightTexel_u0028_i1_u003b((&param_352));
                    areaRise_2 = _e1126;
                }
            }
            let _e1127 = translucent;
            let _e1128 = isSoft;
            let _e1130 = isStrand;
            litThrough = ((_e1127 || _e1128) || _e1130);
            let _e1132 = n_22;
            let _e1133 = toward;
            let _e1136 = litThrough;
            let _e1139 = isArea;
            if (((dot(_e1132, _e1133) <= 0f) && !(_e1136)) && !(_e1139)) {
                continue;
            }
            let _e1142 = d2_;
            let _e1143 = r2_;
            ratio = (_e1142 / _e1143);
            let _e1145 = ratio;
            let _e1146 = ratio;
            cutoff = max(0f, (1f - (_e1145 * _e1146)));
            let _e1150 = cutoff;
            let _e1151 = cutoff;
            let _e1153 = d2_;
            attenuation = ((_e1150 * _e1151) / max(_e1153, 0.0001f));
            let _e1157 = lampMore[1u];
            if (_e1157 != 0f) {
                let _e1159 = d2_;
                let _e1162 = lampMore[1u];
                let _e1164 = attenuation;
                attenuation = (_e1164 * pow(max(_e1159, 0.0001f), _e1162));
            }
            let _e1166 = offset_14;
            param_353 = (_e1166 + 2i);
            let _e1168 = lightTexel_u0028_i1_u003b((&param_353));
            cone = _e1168;
            let _e1169 = offset_14;
            param_354 = (_e1169 + 3i);
            let _e1171 = lightTexel_u0028_i1_u003b((&param_354));
            settings_1 = _e1171;
            shadowSpread_1 = 1f;
            let _e1172 = spot_1;
            if _e1172 {
                let _e1173 = cone;
                let _e1175 = toward;
                angle_1 = dot(_e1173.xyz, -(_e1175));
                let _e1178 = angle_1;
                let _e1180 = cone[3u];
                if (_e1178 <= _e1180) {
                    continue;
                }
                let _e1183 = settings_1[0u];
                let _e1185 = cone[3u];
                if (_e1183 > _e1185) {
                    let _e1188 = cone[3u];
                    let _e1190 = settings_1[0u];
                    let _e1191 = angle_1;
                    let _e1193 = attenuation;
                    attenuation = (_e1193 * smoothstep(_e1188, _e1190, _e1191));
                }
                let _e1196 = cone[3u];
                let _e1198 = cone[3u];
                let _e1204 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1196 * _e1198)))) / max(0.001f, _e1204));
                let _e1207 = shadowSpread_1;
                if (_e1207 > 1f) {
                    let _e1209 = shadowSpread_1;
                    let _e1210 = angle_1;
                    shadowSpread_1 = max(1f, (_e1209 * _e1210));
                }
            }
            seen_1 = 1f;
            let _e1214 = settings_1[1u];
            if (_e1214 > 0.5f) {
                let _e1216 = d2_;
                let _e1219 = settings_1[1u];
                param_355 = _e1219;
                let _e1220 = spot_1;
                param_356 = _e1220;
                let _e1221 = source;
                param_357 = _e1221.xyz;
                let _e1223 = toward;
                param_358 = _e1223;
                param_359 = sqrt(_e1216);
                let _e1224 = shadowSpread_1;
                param_360 = _e1224;
                let _e1225 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360));
                seen_1 = _e1225;
            }
            phi_9857_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1228 = lampMore[3u];
                phi_9857_ = (_e1228 <= 0.5f);
            }
            let _e1231 = phi_9857_;
            if _e1231 {
                local_63 = 1f;
            } else {
                let _e1233 = lampMore[3u];
                let _e1236 = world_1;
                let _e1237 = smokeBall;
                let _e1241 = smokeBall[3u];
                let _e1242 = toward;
                let _e1245 = source;
                let _e1248 = i_10;
                param_361 = _e1248;
                param_362 = (i32(_e1233) - 1i);
                param_363 = (((_e1236 + _e1237.xyz) + (_e1242 * _e1241)) - _e1245.xyz);
                let _e1249 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_361), (&param_362), (&param_363));
                local_63 = _e1249;
            }
            let _e1250 = local_63;
            let _e1251 = seen_1;
            seen_1 = (_e1251 * _e1250);
            let _e1253 = seen_1;
            let _e1254 = attenuation;
            attenuation = (_e1254 * _e1253);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1256 = isArea;
            if _e1256 {
                let _e1257 = cone;
                let _e1259 = toward;
                if (dot(_e1257.xyz, _e1259) >= 0f) {
                    continue;
                }
                let _e1262 = delta_1;
                param_364 = _e1262;
                let _e1263 = areaSide_2;
                param_365 = _e1263.xyz;
                let _e1265 = areaRise_2;
                param_366 = _e1265.xyz;
                let _e1267 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_364), (&param_365), (&param_366));
                areaArriving = _e1267;
                let _e1268 = areaArriving;
                solidAngle_1 = length(_e1268);
                let _e1270 = solidAngle_1;
                if (_e1270 <= 0.000000001f) {
                    continue;
                }
                let _e1272 = areaArriving;
                let _e1273 = solidAngle_1;
                toward = (_e1272 / vec3(_e1273));
                let _e1276 = d2_;
                let _e1278 = solidAngle_1;
                let _e1281 = lampMore[2u];
                let _e1283 = attenuation;
                attenuation = (_e1283 * ((max(_e1276, 0.0001f) * _e1278) / _e1281));
                let _e1285 = n_22;
                let _e1286 = toward;
                areaUpright = dot(_e1285, _e1286);
                let _e1288 = litThrough;
                if !(_e1288) {
                    let _e1290 = solidAngle_1;
                    let _e1292 = areaUpright;
                    param_367 = _e1292;
                    param_368 = (_e1290 / 3.1415927f);
                    let _e1293 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_367), (&param_368));
                    areaRisen = _e1293;
                    let _e1294 = shadedBase;
                    param_369 = _e1294;
                    let _e1295 = metallic_5;
                    param_370 = _e1295;
                    let _e1296 = roughness_11;
                    param_371 = _e1296;
                    let _e1298 = settings_1[3u];
                    param_372 = _e1298;
                    let _e1299 = n_22;
                    param_373 = _e1299;
                    let _e1300 = v_13;
                    param_374 = _e1300;
                    let _e1301 = delta_1;
                    param_375 = _e1301;
                    let _e1302 = areaSide_2;
                    param_376 = _e1302.xyz;
                    let _e1304 = areaRise_2;
                    param_377 = _e1304.xyz;
                    let _e1306 = cone;
                    param_378 = _e1306.xyz;
                    let _e1308 = solidAngle_1;
                    param_379 = _e1308;
                    let _e1309 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379));
                    lampHighlight = _e1309;
                    let _e1310 = toward;
                    let _e1311 = n_22;
                    let _e1312 = areaUpright;
                    areaLeaning = (_e1310 - (_e1311 * _e1312));
                    let _e1315 = areaLeaning;
                    areaTilt = length(_e1315);
                    let _e1317 = areaTilt;
                    if (_e1317 > 0.00001f) {
                        let _e1319 = n_22;
                        let _e1320 = areaRisen;
                        let _e1322 = areaLeaning;
                        let _e1323 = areaRisen;
                        let _e1324 = areaRisen;
                        let _e1329 = areaTilt;
                        toward = ((_e1319 * _e1320) + (_e1322 * (sqrt(max(0f, (1f - (_e1323 * _e1324)))) / _e1329)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1334 = isStrand;
            if _e1334 {
                let _e1335 = shadedBase;
                param_380 = _e1335;
                let _e1336 = roughness_11;
                param_381 = _e1336;
                let _e1338 = settings_1[3u];
                param_382 = _e1338;
                let _e1339 = strand;
                param_383 = _e1339;
                let _e1340 = v_13;
                param_384 = _e1340;
                let _e1341 = toward;
                param_385 = _e1341;
                let _e1342 = seen_1;
                param_386 = _e1342;
                let _e1343 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386));
                reflected = _e1343;
            } else {
                let _e1344 = isSoft;
                if _e1344 {
                    let _e1345 = shadedBase;
                    param_387 = _e1345;
                    let _e1346 = roughness_11;
                    param_388 = _e1346;
                    let _e1348 = settings_1[3u];
                    param_389 = _e1348;
                    let _e1349 = scatter_2;
                    param_390 = _e1349;
                    let _e1350 = n_22;
                    param_391 = _e1350;
                    let _e1351 = smoothNormal_1;
                    param_392 = _e1351;
                    let _e1352 = v_13;
                    param_393 = _e1352;
                    let _e1353 = toward;
                    param_394 = _e1353;
                    let _e1354 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_387), (&param_388), (&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394));
                    let _e1355 = seen_1;
                    param_395 = _e1355;
                    let _e1356 = scatter_2;
                    param_396 = _e1356;
                    let _e1357 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_395), (&param_396));
                    let _e1358 = seen_1;
                    reflected = (_e1354 * (_e1357 / vec3(max(_e1358, 0.00001f))));
                } else {
                    let _e1363 = shadedBase;
                    param_397 = _e1363;
                    let _e1364 = metallic_5;
                    param_398 = _e1364;
                    let _e1365 = roughness_11;
                    param_399 = _e1365;
                    let _e1367 = settings_1[3u];
                    param_400 = _e1367;
                    let _e1368 = n_22;
                    param_401 = _e1368;
                    let _e1369 = v_13;
                    param_402 = _e1369;
                    let _e1370 = toward;
                    param_403 = _e1370;
                    let _e1371 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_397), (&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403));
                    reflected = _e1371;
                }
            }
            let _e1372 = lampHighlight;
            let _e1373 = reflected;
            reflected = (_e1373 + _e1372);
            let _e1375 = translucent;
            if _e1375 {
                let _e1376 = farBase;
                let _e1377 = n_22;
                let _e1378 = toward;
                let _e1384 = reflected;
                reflected = (_e1384 + (_e1376 * (0.96f * max(-(dot(_e1377, _e1378)), 0f))));
            }
            let _e1386 = reflected;
            let _e1387 = intensity_1;
            let _e1390 = attenuation;
            let _e1393 = direct_1;
            direct_1 = (_e1393 + ((_e1386 * _e1387.xyz) * (_e1390 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1395 = k_5;
            k_5 = (_e1395 + 1i);
        }
    }
    let _e1397 = isStrand;
    if _e1397 {
        let _e1398 = roughness_11;
        local_64 = max(_e1398, 0.8f);
    } else {
        let _e1400 = roughness_11;
        local_64 = _e1400;
    }
    let _e1401 = shadedBase;
    param_404 = _e1401;
    let _e1402 = metallic_5;
    param_405 = _e1402;
    let _e1403 = local_64;
    param_406 = _e1403;
    let _e1404 = ao_3;
    param_407 = _e1404;
    let _e1405 = n_22;
    param_408 = _e1405;
    let _e1406 = v_13;
    param_409 = _e1406;
    let _e1407 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_404), (&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410));
    let _e1408 = param_410;
    reflection_2 = _e1408;
    ambient_1 = _e1407;
    let _e1409 = translucent;
    if _e1409 {
        let _e1410 = n_22;
        let _e1412 = farBase;
        param_411 = _e1412;
        param_412 = 0f;
        param_413 = 1f;
        let _e1413 = ao_3;
        param_414 = _e1413;
        param_415 = -(_e1410);
        let _e1414 = v_13;
        param_416 = _e1414;
        let _e1415 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416), (&param_417));
        let _e1416 = param_417;
        mirrored_1 = _e1416;
        behind_1 = _e1415;
        let _e1417 = behind_1;
        let _e1418 = mirrored_1;
        let _e1420 = ambient_1;
        ambient_1 = (_e1420 + (_e1417 - _e1418));
    }
    let _e1422 = shadedBase;
    param_418 = _e1422;
    let _e1423 = metallic_5;
    param_419 = _e1423;
    let _e1424 = ao_3;
    param_420 = _e1424;
    let _e1425 = n_22;
    param_421 = _e1425;
    let _e1426 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_418), (&param_419), (&param_420), (&param_421));
    flash_1 = _e1426;
    let _e1427 = debugView_u0028_();
    view_1 = _e1427;
    let _e1428 = view_1;
    if (_e1428 != 0i) {
        let _e1430 = direct_1;
        let _e1431 = flash_1;
        let _e1435 = unnamed.sun[3u];
        let _e1437 = ambient_1;
        let _e1438 = reflection_2;
        let _e1442 = unnamed.sun[3u];
        let _e1444 = reflection_2;
        let _e1447 = unnamed.sun[3u];
        let _e1449 = view_1;
        param_422 = _e1449;
        let _e1450 = base_9;
        param_423 = _e1450.xyz;
        let _e1452 = n_22;
        param_424 = _e1452;
        let _e1453 = roughness_11;
        param_425 = _e1453;
        param_426 = ((_e1430 + _e1431) * _e1435);
        param_427 = ((_e1437 - _e1438) * _e1442);
        param_428 = (_e1444 * _e1447);
        let _e1454 = shadow_3;
        param_429 = _e1454;
        let _e1455 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_422), (&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428), (&param_429));
        return _e1455;
    }
    let _e1456 = flash_1;
    let _e1457 = ambient_1;
    ambient_1 = (_e1457 + _e1456);
    let _e1459 = direct_1;
    let _e1460 = ambient_1;
    let _e1462 = emission;
    param_430 = ((_e1459 + _e1460) + _e1462);
    let _e1464 = applyHaze_u0028_vf3_u003b((&param_430));
    let _e1467 = unnamed.sun[3u];
    radiance = (_e1464 * _e1467);
    let _e1469 = transmittedFraction;
    if (_e1469 > 0f) {
        let _e1471 = n_22;
        let _e1472 = v_13;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1471, _e1472), 0f, 1f)), 5f))));
        let _e1480 = n_22;
        param_431 = _e1480;
        let _e1481 = v_13;
        param_432 = _e1481;
        let _e1482 = roughness_11;
        param_433 = _e1482;
        let _e1483 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_431), (&param_432), (&param_433));
        let _e1484 = base_9;
        let _e1487 = transmittedFraction;
        let _e1488 = fresnelLoss;
        let _e1492 = radiance;
        radiance = (_e1492 + ((_e1483 * _e1484.xyz) * (_e1487 * (1f - _e1488))));
    }
    let _e1495 = surfaceMode[1u];
    if (_e1495 > 0.5f) {
        let _e1497 = radiance;
        let _e1500 = clamp(_e1497, vec3(0f), vec3(65504f));
        let _e1502 = base_9[3u];
        return vec4<f32>(_e1500.x, _e1500.y, _e1500.z, _e1502);
    }
    let _e1507 = radiance;
    param_434 = _e1507;
    let _e1508 = linearToSrgb_u0028_vf3_u003b((&param_434));
    let _e1510 = base_9[3u];
    return vec4<f32>(_e1508.x, _e1508.y, _e1508.z, _e1510);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e328 = gl_FragCoord_1;
    let _e331 = unnamed.pixelToNdc;
    let _e335 = unnamed.pixelToNdc;
    let _e337 = ((_e328.xy * _e331.xy) + _e335.zw);
    let _e340 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e337.x, _e337.y, 1f, _e340);
    let _e345 = unnamed.drawMaterial;
    let _e346 = _e345.xy;
    let _e348 = unnamed.drawTransmission;
    let _e349 = _e348.yz;
    surfaceMode = vec4<f32>(_e346.x, _e346.y, _e349.x, _e349.y);
    let _e356 = unnamed.drawFactors;
    let _e357 = _e356.xyz;
    let _e360 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e357.x, _e357.y, _e357.z, _e360);
    let _e365 = physicalColor_u0028_();
    pixel = _e365;
    let _e366 = debugView_u0028_();
    if (_e366 == 0i) {
        let _e368 = softEdge_u0028_();
        let _e370 = pixel[3u];
        pixel[3u] = (_e370 * _e368);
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
