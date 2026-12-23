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

    let _e311 = screenPosition[3u];
    reach = _e311;
    let _e312 = reach;
    if (_e312 <= 0f) {
        return 1f;
    }
    let _e314 = screenPosition;
    let _e317 = screenPosition[2u];
    ndc = (_e314.xy / vec2(_e317));
    let _e320 = ndc;
    uv = ((_e320 * 0.5f) + vec2(0.5f));
    let _e325 = uv[1u];
    uv[1u] = (1f - _e325);
    let _e328 = uv;
    let _e329 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e328, 0f);
    d = _e329.x;
    let _e331 = d;
    if (_e331 >= 0.9999998f) {
        return 1f;
    }
    let _e334 = unnamed_1.cameraInverse;
    let _e335 = ndc;
    let _e336 = d;
    hit = (_e334 * vec4<f32>(_e335.x, _e335.y, _e336, 1f));
    let _e342 = hit[3u];
    let _e343 = hit;
    let _e346 = (_e343.xyz / vec3(_e342));
    hit[0u] = _e346.x;
    hit[1u] = _e346.y;
    hit[2u] = _e346.z;
    let _e353 = hit;
    let _e355 = world_1;
    behind = (_e353.xyz - _e355);
    let _e357 = behind;
    let _e358 = world_1;
    let _e360 = unnamed.camera;
    if (dot(_e357, (_e358 - _e360.xyz)) > 0f) {
        let _e365 = behind;
        local = length(_e365);
    } else {
        local = 0f;
    }
    let _e367 = local;
    gap = _e367;
    let _e368 = reach;
    let _e369 = gap;
    return smoothstep(0f, _e368, _e369);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e303 = mapRegion_1[3u];
    return ((i32(_e303) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e303 = (*c);
    (*c) = clamp(_e303, vec3(0f), vec3(1f));
    let _e307 = (*c);
    let _e312 = (*c);
    let _e314 = (*c);
    return select(((pow(_e307, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e312 * 12.92f), (_e314 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e303 = (*c_1);
    let _e309 = (*c_1);
    let _e312 = (*c_1);
    return select(pow(((_e303 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e309 / vec3(12.92f)), (_e312 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_6771_: bool;

    let _e317 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e317));
    let _e320 = gl_FragCoord_1;
    let _e322 = size;
    uv_1 = (_e320.xy / _e322);
    let _e325 = surfaceMode[3u];
    if (_e325 > 0f) {
        let _e327 = (*v);
        let _e329 = (*n);
        let _e331 = surfaceMode[2u];
        ray = refract(-(_e327), _e329, (1f / max(_e331, 1f)));
        let _e336 = unnamed_1.cameraViewProjection;
        let _e337 = world_1;
        entry = (_e336 * vec4<f32>(_e337.x, _e337.y, _e337.z, 1f));
        let _e344 = unnamed_1.cameraViewProjection;
        let _e345 = world_1;
        let _e346 = ray;
        let _e348 = surfaceMode[3u];
        let _e350 = (_e345 + (_e346 * _e348));
        exitClip = (_e344 * vec4<f32>(_e350.x, _e350.y, _e350.z, 1f));
        let _e357 = entry[3u];
        let _e358 = (_e357 > 0f);
        phi_6771_ = _e358;
        if _e358 {
            let _e360 = exitClip[3u];
            phi_6771_ = (_e360 > 0f);
        }
        let _e363 = phi_6771_;
        if _e363 {
            let _e364 = exitClip;
            let _e367 = exitClip[3u];
            let _e370 = entry;
            let _e373 = entry[3u];
            screenShift = (((_e364.xy / vec2(_e367)) - (_e370.xy / vec2(_e373))) * 0.5f);
            let _e379 = screenShift[1u];
            screenShift[1u] = -(_e379);
            let _e382 = screenShift;
            let _e383 = uv_1;
            uv_1 = (_e383 + _e382);
        }
    }
    let _e385 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e385));
    let _e390 = uv_1;
    let _e391 = size;
    let _e394 = limit;
    let _e396 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e390, (vec2(0.5f) / _e391), _e394));
    c_2 = _e396.xyz;
    let _e398 = (*roughness);
    let _e399 = (*roughness);
    let _e403 = size[1u];
    blurTexels = (((_e398 * _e399) * 0.02f) * _e403);
    let _e405 = blurTexels;
    if (_e405 >= 1f) {
        let _e407 = blurTexels;
        let _e408 = size;
        step_ = (vec2(_e407) / _e408);
        let _e411 = uv_1;
        let _e413 = step_[0u];
        let _e415 = step_[1u];
        let _e418 = size;
        let _e421 = limit;
        let _e423 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e411 + vec2<f32>(_e413, _e415)), (vec2(0.5f) / _e418), _e421));
        let _e425 = c_2;
        c_2 = (_e425 + _e423.xyz);
        let _e427 = uv_1;
        let _e429 = step_[0u];
        let _e432 = step_[1u];
        let _e435 = size;
        let _e438 = limit;
        let _e440 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e427 + vec2<f32>(-(_e429), _e432)), (vec2(0.5f) / _e435), _e438));
        let _e442 = c_2;
        c_2 = (_e442 + _e440.xyz);
        let _e444 = uv_1;
        let _e446 = step_[0u];
        let _e448 = step_[1u];
        let _e452 = size;
        let _e455 = limit;
        let _e457 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e444 + vec2<f32>(_e446, -(_e448))), (vec2(0.5f) / _e452), _e455));
        let _e459 = c_2;
        c_2 = (_e459 + _e457.xyz);
        let _e461 = uv_1;
        let _e462 = step_;
        let _e464 = size;
        let _e467 = limit;
        let _e469 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e461 - _e462), (vec2(0.5f) / _e464), _e467));
        let _e471 = c_2;
        c_2 = (_e471 + _e469.xyz);
        let _e473 = c_2;
        c_2 = (_e473 * 0.2f);
    }
    let _e476 = surfaceMode[1u];
    if (_e476 > 0.5f) {
        let _e478 = c_2;
        local_1 = _e478;
    } else {
        let _e479 = c_2;
        param = _e479;
        let _e480 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e480;
    }
    let _e481 = local_1;
    return _e481;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e305 = unnamed_1.hazeColors[1i];
    let _e307 = (*light);
    let _e310 = (*light);
    return (_e305.xyz * ((0.42f * pow(_e307, 38f)) + (0.29f * pow(_e310, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e306 = unnamed.sun;
    let _e309 = unnamed.sun;
    if (dot(_e306.xyz, _e309.xyz) > 0.00000000000000000001f) {
        let _e313 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e313, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e317 = local_2;
    away = _e317;
    let _e319 = unnamed.fog;
    let _e323 = unnamed_1.hazeColors[0i];
    let _e325 = away;
    return mix(_e319.xyz, _e323.xyz, vec3(_e325));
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

    let _e313 = unnamed.fog[3u];
    if (_e313 <= 0f) {
        let _e315 = (*c_3);
        return _e315;
    }
    let _e316 = world_1;
    let _e318 = unnamed.camera;
    path = (_e316 - _e318.xyz);
    let _e321 = path;
    dist = length(_e321);
    let _e323 = path;
    let _e324 = dist;
    let _e329 = unnamed.sun;
    light_2 = max(0f, dot((_e323 / vec3(max(_e324, 0.001f))), _e329.xyz));
    let _e335 = unnamed.fog[3u];
    let _e337 = dist;
    let _e342 = world_1[1u];
    air = (1f - exp(((-(_e335) * max(0f, (_e337 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e342 * 0.05f)), 0f, 1f))))));
    let _e351 = light_2;
    param_1 = _e351;
    let _e352 = hazeColor_u0028_f1_u003b((&param_1));
    let _e353 = light_2;
    param_2 = _e353;
    let _e354 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e352 + _e354);
    let _e356 = (*c_3);
    let _e357 = airColor;
    param_3 = _e357;
    let _e358 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e359 = air;
    return mix(_e356, _e358, vec3(_e359));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e306 = unnamed_1.bakedLight[0i];
    let _e309 = (*x);
    let _e310 = (*y);
    let _e313 = textureLoad(environmentMapTexture, (vec2<i32>(_e306.xy) + vec2<i32>(_e309, _e310)), 0i);
    return _e313;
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
    var phi_3738_: bool;
    var phi_3745_: bool;

    let _e325 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e325.xyz);
    phi_3738_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e332 = unnamed_1.bakedLight[0i][2u];
        phi_3738_ = (_e332 < 0.5f);
    }
    let _e335 = phi_3738_;
    phi_3745_ = _e335;
    if !(_e335) {
        let _e338 = count[0u];
        phi_3745_ = (_e338 < 1i);
    }
    let _e341 = phi_3745_;
    if _e341 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e342 = world_1;
    let _e345 = unnamed_1.bakedLight[1i];
    let _e350 = unnamed_1.bakedLight[2i];
    cell = ((_e342 - _e345.xyz) / _e350.xyz);
    let _e353 = count;
    last = vec3<f32>((_e353 - vec3(1i)));
    let _e357 = cell;
    let _e359 = cell;
    let _e360 = last;
    beyond = max(-(_e357), (_e359 - _e360));
    let _e364 = beyond[0u];
    let _e366 = beyond[1u];
    let _e368 = beyond[2u];
    if (max(_e364, max(_e366, _e368)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e372 = cell;
    let _e376 = last;
    at = vec3<i32>(clamp(floor((_e372 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e376));
    let _e382 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e382) / 8i);
    let _e386 = at[2u];
    let _e388 = count[1u];
    let _e391 = at[1u];
    let _e394 = count[0u];
    let _e397 = at[0u];
    index = ((((_e386 * _e388) + _e391) * _e394) + _e397);
    let _e399 = index;
    let _e400 = columns;
    x_1 = ((_e399 - (i32(floor((f32(_e399) / f32(_e400)))) * _e400)) * 8i);
    let _e412 = unnamed_1.bakedLight[1i][3u];
    let _e414 = index;
    let _e415 = columns;
    y_1 = (i32(_e412) + ((_e414 / _e415) * 9i));
    let _e419 = x_1;
    param_4 = (_e419 + 3i);
    let _e421 = y_1;
    param_5 = _e421;
    let _e422 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e422.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e425 = (*n_1);
    across = vec4<f32>(1f, _e425.x, _e425.y, _e425.z);
    let _e430 = x_1;
    param_6 = _e430;
    let _e431 = y_1;
    param_7 = _e431;
    let _e432 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e433 = across;
    let _e435 = x_1;
    param_8 = (_e435 + 1i);
    let _e437 = y_1;
    param_9 = _e437;
    let _e438 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e439 = across;
    let _e441 = x_1;
    param_10 = (_e441 + 2i);
    let _e443 = y_1;
    param_11 = _e443;
    let _e444 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e445 = across;
    light_3 = vec3<f32>(dot(_e432, _e433), dot(_e438, _e439), dot(_e444, _e445));
    let _e448 = light_3;
    let _e452 = unnamed_1.skyLight[1i];
    let _e457 = unnamed.sun[3u];
    param_12 = ((max(_e448, vec3<f32>(0f, 0f, 0f)) * _e452.xyz) * _e457);
    let _e459 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e459;
}

fn debugDraw_u0028_() -> i32 {
    let _e303 = mapRegion_1[3u];
    return (i32(_e303) >> u32(10i));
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
    let _e317 = (*view);
    if (_e317 == 1i) {
        let _e319 = (*base);
        param_13 = _e319;
        let _e320 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e320;
    } else {
        let _e321 = (*view);
        if (_e321 == 2i) {
            let _e323 = (*n_2);
            c_4 = clamp(((_e323 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e330 = (*view);
            if (_e330 == 3i) {
                let _e332 = (*roughness_1);
                c_4 = vec3(_e332);
            } else {
                let _e334 = (*view);
                if (_e334 == 4i) {
                    let _e336 = world_1;
                    let _e338 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e336, _e338.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e347 = (*view);
                    if (_e347 == 5i) {
                        let _e349 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e349 + 1i)) * 10368889u) & 16777215u);
                        let _e354 = id;
                        let _e358 = id;
                        let _e363 = id;
                        c_4 = (vec3<f32>(f32((_e354 >> u32(16i))), f32(((_e358 >> u32(8i)) & 255u)), f32((_e363 & 255u))) / vec3(255f));
                    } else {
                        let _e369 = (*view);
                        if (_e369 == 6i) {
                            let _e371 = (*direct);
                            param_14 = _e371;
                            let _e372 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e372;
                        } else {
                            let _e373 = (*view);
                            if (_e373 == 7i) {
                                let _e375 = (*indirect);
                                param_15 = _e375;
                                let _e376 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e376;
                            } else {
                                let _e377 = (*view);
                                if (_e377 == 8i) {
                                    let _e379 = (*reflection);
                                    param_16 = _e379;
                                    let _e380 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e380;
                                } else {
                                    let _e381 = (*view);
                                    if (_e381 == 9i) {
                                        let _e383 = (*shadow);
                                        c_4 = vec3(_e383);
                                    } else {
                                        let _e385 = (*view);
                                        if (_e385 == 12i) {
                                            let _e387 = (*n_2);
                                            param_17 = _e387;
                                            let _e388 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e388;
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
    let _e389 = c_4;
    return vec4<f32>(_e389.x, _e389.y, _e389.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e308 = unnamed_1.rainMap[2i][1u];
    side = i32(_e308);
    let _e310 = side;
    let _e312 = (*at_1);
    (*at_1) = (_e312 & vec2((_e310 - 1i)));
    let _e315 = (*layer);
    let _e316 = side;
    let _e322 = (*at_1)[0u];
    let _e327 = (*at_1)[1u];
    let _e329 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e315 * (_e316 >> u32(2i)))) + (_e322 >> u32(2i))), _e327), 0i);
    let _e331 = (*at_1)[0u];
    let _e332 = (_e331 & 3i);
    return select(select(select(_e329[0i], _e329[1i], (1i == _e332)), _e329[2i], (2i == _e332)), _e329[3i], (3i == _e332));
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
    var phi_2722_: bool;

    let _e323 = (*layer_1);
    if (_e323 == 0i) {
        let _e328 = unnamed_1.rainMap[2i][2u];
        local_3 = _e328;
    } else {
        let _e332 = unnamed_1.rainMap[2i][3u];
        local_3 = _e332;
    }
    let _e333 = local_3;
    if (_e333 < 0.5f) {
        return 0f;
    }
    let _e335 = (*layer_1);
    let _e338 = unnamed_1.rainMap[_e335];
    window = _e338;
    let _e339 = (*p);
    let _e341 = window;
    let _e344 = (*p)[1u];
    let _e350 = unnamed_1.rainMap[2i][0u];
    let _e353 = (*n_3);
    at_2 = ((((_e339.xz + (_e341.zw * _e344)) / vec2(_e350)) + (_e353.xz * 1.5f)) - vec2(0.5f));
    let _e360 = (*p)[1u];
    let _e364 = unnamed_1.rainMap[2i][0u];
    let _e367 = (*n_3)[1u];
    height = (_e360 + ((1.5f * _e364) * _e367));
    let _e370 = at_2;
    first = floor(_e370);
    let _e372 = first;
    let _e373 = window;
    inside = (_e372 - _e373.xy);
    let _e376 = inside;
    let _e378 = any((_e376 < vec2<f32>(0f, 0f)));
    phi_2722_ = _e378;
    if !(_e378) {
        let _e380 = inside;
        let _e384 = unnamed_1.rainMap[2i][1u];
        phi_2722_ = any((_e380 >= vec2((_e384 - 1f))));
    }
    let _e390 = phi_2722_;
    if _e390 {
        return 0f;
    }
    let _e391 = first;
    texel = vec2<i32>(_e391);
    let _e393 = at_2;
    let _e394 = first;
    f = (_e393 - _e394);
    let _e396 = texel;
    param_18 = _e396;
    let _e397 = (*layer_1);
    param_19 = _e397;
    let _e398 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e399 = texel;
    param_20 = (_e399 + vec2<i32>(1i, 0i));
    let _e401 = (*layer_1);
    param_21 = _e401;
    let _e402 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e403 = texel;
    param_22 = (_e403 + vec2<i32>(0i, 1i));
    let _e405 = (*layer_1);
    param_23 = _e405;
    let _e406 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e407 = texel;
    param_24 = (_e407 + vec2<i32>(1i, 1i));
    let _e409 = (*layer_1);
    param_25 = _e409;
    let _e410 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e398, _e402, _e406, _e410);
    let _e412 = above;
    let _e413 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e412 > vec4(_e413)));
    let _e418 = covered[0u];
    let _e420 = covered[1u];
    let _e422 = f[0u];
    let _e425 = covered[2u];
    let _e427 = covered[3u];
    let _e429 = f[0u];
    let _e432 = f[1u];
    return mix(mix(_e418, _e420, _e422), mix(_e425, _e427, _e429), _e432);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e306 = (*v_1);
    let _e307 = (*v_1);
    length2_ = dot(_e306, _e307);
    let _e309 = length2_;
    if (_e309 > 0.00000000000000000001f) {
        let _e311 = (*v_1);
        let _e312 = length2_;
        local_4 = (_e311 * inverseSqrt(_e312));
    } else {
        let _e315 = (*fallback);
        local_4 = _e315;
    }
    let _e316 = local_4;
    return _e316;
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

    let _e316 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e316);
    let _e320 = unnamed_1.weatherData[2i];
    let _e325 = unnamed_1.weatherData[3i][3u];
    slant = (_e320.xy / vec2(max(_e325, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e329 = i;
        if (_e329 < 8i) {
            let _e331 = i;
            let _e332 = count_1;
            if (_e331 >= _e332) {
                break;
            }
            let _e334 = i;
            let _e339 = unnamed_1.weatherData[(4i + (2i * _e334))];
            lo = _e339.xyz;
            let _e341 = i;
            let _e346 = unnamed_1.weatherData[(5i + (2i * _e341))];
            hi = _e346.xyz;
            let _e349 = lo[1u];
            let _e351 = (*p_1)[1u];
            h = (_e349 - _e351);
            let _e353 = h;
            if (_e353 < 0f) {
                continue;
            }
            let _e355 = (*p_1);
            let _e357 = slant;
            let _e358 = h;
            q = (_e355.xz - (_e357 * _e358));
            let _e362 = q[0u];
            let _e364 = lo[0u];
            let _e367 = hi[0u];
            let _e369 = q[0u];
            let _e373 = q[1u];
            let _e375 = lo[2u];
            let _e378 = hi[2u];
            let _e380 = q[1u];
            inside_1 = min(min((_e362 - _e364), (_e367 - _e369)), min((_e373 - _e375), (_e378 - _e380)));
            let _e384 = h;
            edge = (0.08f + (0.03f * _e384));
            let _e387 = cover;
            let _e388 = edge;
            let _e390 = edge;
            let _e391 = inside_1;
            cover = max(_e387, smoothstep(-(_e388), _e390, _e391));
            continue;
        } else {
            break;
        }
        continuing {
            let _e394 = i;
            i = (_e394 + 1i);
        }
    }
    let _e396 = cover;
    return _e396;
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

    let _e318 = unnamed_1.weatherData[1i][2u];
    flash = _e318;
    let _e319 = flash;
    if (NO_WEATHER || (_e319 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e322 = world_1;
    param_26 = _e322;
    let _e323 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e324 = surfaceNormal_1;
    param_27 = _e324;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e325 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e326 = world_1;
    param_29 = _e326;
    param_30 = _e325;
    param_31 = 0i;
    let _e327 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e323, _e327);
    let _e329 = cover_1;
    open = (1f - (0.75f * _e329));
    let _e332 = flash;
    let _e333 = open;
    let _e337 = unnamed_1.weatherData[3i];
    let _e340 = (*base_1);
    let _e342 = (*metallic);
    let _e345 = (*ao);
    let _e348 = (*n_4)[1u];
    return (((((_e337.xyz * (_e332 * _e333)) * _e340) * (1f - _e342)) * _e345) * (0.35f + (0.65f * max(_e348, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e304 = (*uv_2);
    let _e305 = (*pitch);
    let _e310 = (*pitch);
    return ((vec2(1f) + (_e304 * (_e305 - 2f))) / vec2(_e310));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3258_: bool;

    let _e304 = (*ray_1);
    a = abs(_e304);
    let _e307 = a[0u];
    let _e309 = a[1u];
    let _e310 = (_e307 >= _e309);
    phi_3258_ = _e310;
    if _e310 {
        let _e312 = a[0u];
        let _e314 = a[2u];
        phi_3258_ = (_e312 >= _e314);
    }
    let _e317 = phi_3258_;
    if _e317 {
        let _e319 = (*ray_1)[0u];
        return select(1i, 0i, (_e319 >= 0f));
    }
    let _e323 = a[1u];
    let _e325 = a[2u];
    if (_e323 >= _e325) {
        let _e328 = (*ray_1)[1u];
        return select(3i, 2i, (_e328 >= 0f));
    }
    let _e332 = (*ray_1)[2u];
    return select(5i, 4i, (_e332 >= 0f));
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

    let _e312 = (*d_1);
    param_32 = _e312;
    let _e313 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e313;
    let _e314 = face;
    if (_e314 < 2i) {
        let _e316 = face;
        if (_e316 == 0i) {
            let _e319 = (*d_1)[2u];
            local_5 = -(_e319);
        } else {
            let _e322 = (*d_1)[2u];
            local_5 = _e322;
        }
        let _e323 = local_5;
        let _e325 = (*d_1)[1u];
        let _e329 = (*d_1)[0u];
        st = (vec2<f32>(_e323, -(_e325)) / vec2(abs(_e329)));
    } else {
        let _e333 = face;
        if (_e333 < 4i) {
            let _e336 = (*d_1)[0u];
            let _e337 = face;
            if (_e337 == 2i) {
                let _e340 = (*d_1)[2u];
                local_6 = _e340;
            } else {
                let _e342 = (*d_1)[2u];
                local_6 = -(_e342);
            }
            let _e344 = local_6;
            let _e347 = (*d_1)[1u];
            st = (vec2<f32>(_e336, _e344) / vec2(abs(_e347)));
        } else {
            let _e351 = face;
            if (_e351 == 4i) {
                let _e354 = (*d_1)[0u];
                local_7 = _e354;
            } else {
                let _e356 = (*d_1)[0u];
                local_7 = -(_e356);
            }
            let _e358 = local_7;
            let _e360 = (*d_1)[1u];
            let _e364 = (*d_1)[2u];
            st = (vec2<f32>(_e358, -(_e360)) / vec2(abs(_e364)));
        }
    }
    let _e368 = face;
    let _e371 = st;
    param_33 = ((_e371 * 0.5f) + vec2(0.5f));
    let _e375 = (*pitch_1);
    param_34 = _e375;
    let _e376 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e368), 0f) + _e376);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e311 = unnamed_1.localLights[0i][2u];
    c_5 = _e311;
    let _e315 = unnamed_1.localLights[0i][3u];
    s = _e315;
    let _e316 = c_5;
    let _e318 = (*direction)[0u];
    let _e320 = s;
    let _e322 = (*direction)[2u];
    let _e326 = (*direction)[1u];
    let _e327 = s;
    let _e329 = (*direction)[0u];
    let _e331 = c_5;
    let _e333 = (*direction)[2u];
    param_35 = vec3<f32>(((_e316 * _e318) - (_e320 * _e322)), _e326, ((_e327 * _e329) + (_e331 * _e333)));
    let _e337 = (*pitch_2);
    param_36 = _e337;
    let _e338 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e338;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e305 = (*face_1);
    let _e306 = (*layer_2);
    let _e311 = (*grid);
    let _e313 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e305 + vec2<f32>(0f, (6f + (8f * _e306)))) / _e311), 0f);
    return _e313.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e309 = (*roughness_2);
    row = (_e309 * 5f);
    let _e311 = (*face_2);
    let _e312 = row;
    let _e314 = (*layer_3);
    lo_1 = (_e311 + vec2<f32>(0f, (floor(_e312) + (8f * _e314))));
    let _e319 = (*face_2);
    let _e320 = row;
    let _e322 = (*layer_3);
    hi_1 = (_e319 + vec2<f32>(0f, (ceil(_e320) + (8f * _e322))));
    let _e327 = lo_1;
    let _e328 = (*grid_1);
    let _e330 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e327 / _e328), 0f);
    let _e332 = hi_1;
    let _e333 = (*grid_1);
    let _e335 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e332 / _e333), 0f);
    let _e337 = row;
    return mix(_e330.xyz, _e335.xyz, vec3(fract(_e337)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e312 = (*i_1);
    let _e317 = unnamed_1.reflectionData[(4i + (2i * _e312))];
    center = _e317.xyz;
    let _e319 = (*i_1);
    let _e324 = unnamed_1.reflectionData[(5i + (2i * _e319))];
    extents = _e324.xyz;
    let _e326 = center;
    let _e327 = extents;
    let _e329 = (*p_2);
    low = ((_e326 - _e327) - _e329);
    let _e331 = center;
    let _e332 = extents;
    let _e334 = (*p_2);
    high = ((_e331 + _e332) - _e334);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e336 = axis;
        if (_e336 < 3i) {
            let _e338 = axis;
            let _e340 = (*r)[_e338];
            if (abs(_e340) >= 0.000001f) {
                let _e343 = t;
                let _e344 = axis;
                let _e346 = low[_e344];
                let _e347 = axis;
                let _e349 = (*r)[_e347];
                let _e351 = axis;
                let _e353 = high[_e351];
                let _e354 = axis;
                let _e356 = (*r)[_e354];
                t = min(_e343, max((_e346 / _e349), (_e353 / _e356)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e360 = axis;
            axis = (_e360 + 1i);
        }
    }
    let _e362 = t;
    if (_e362 < 100000000000000000000000000000f) {
        let _e364 = (*p_2);
        let _e365 = (*r);
        let _e366 = t;
        let _e370 = center;
        local_8 = ((_e364 + (_e365 * max(_e366, 0f))) - _e370);
    } else {
        let _e372 = (*r);
        local_8 = _e372;
    }
    let _e373 = local_8;
    return _e373;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e309 = (*i_2);
    let _e314 = unnamed_1.reflectionData[(4i + (2i * _e309))];
    shape = _e314;
    let _e315 = (*i_2);
    let _e320 = unnamed_1.reflectionData[(5i + (2i * _e315))];
    size_1 = _e320;
    let _e321 = size_1;
    let _e323 = (*p_3);
    let _e324 = shape;
    inside_2 = (_e321.xyz - abs((_e323 - _e324.xyz)));
    let _e330 = inside_2[0u];
    let _e332 = inside_2[1u];
    let _e334 = inside_2[2u];
    margin = min(_e330, min(_e332, _e334));
    let _e337 = margin;
    if (_e337 <= 0f) {
        return 0f;
    }
    let _e340 = shape[3u];
    if (_e340 > 0f) {
        let _e342 = margin;
        let _e344 = shape[3u];
        local_9 = min((_e342 / _e344), 1f);
    } else {
        local_9 = 1f;
    }
    let _e347 = local_9;
    return _e347;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e305 = (*d_2);
    a_1 = abs(_e305);
    let _e307 = (*d_2);
    let _e310 = a_1[0u];
    let _e312 = a_1[1u];
    let _e315 = a_1[2u];
    p_4 = (_e307.xy / vec2(((_e310 + _e312) + _e315)));
    let _e320 = (*d_2)[2u];
    if (_e320 < 0f) {
        let _e322 = p_4;
        let _e328 = p_4[0u];
        let _e332 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e322.yx)) * vec2<f32>(select(-1f, 1f, (_e328 >= 0f)), select(-1f, 1f, (_e332 >= 0f))));
    }
    let _e337 = p_4;
    return ((_e337 * 0.5f) + vec2(0.5f));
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

    let _e350 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e350.xyz);
    let _e354 = count_2[0u];
    if (_e354 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e358 = unnamed_1.bakedLight[2i];
    spacing = _e358.xyz;
    let _e360 = count_2;
    last_1 = vec3<f32>((_e360 - vec3(1i)));
    let _e364 = world_1;
    let _e367 = unnamed_1.bakedLight[1i];
    let _e370 = spacing;
    cell_1 = ((_e364 - _e367.xyz) / _e370);
    let _e372 = cell_1;
    let _e374 = cell_1;
    let _e375 = last_1;
    beyond_1 = max(max(-(_e372), (_e374 - _e375)), vec3<f32>(0f, 0f, 0f));
    let _e380 = beyond_1[0u];
    let _e382 = beyond_1[1u];
    let _e384 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e380, max(_e382, _e384)))), 1f);
    let _e390 = inside_3;
    if (_e390 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e393 = spacing[0u];
    let _e395 = spacing[1u];
    let _e397 = spacing[2u];
    nearest = min(_e393, min(_e395, _e397));
    let _e400 = world_1;
    let _e401 = (*n_5);
    let _e403 = (*v_2);
    let _e407 = nearest;
    from_ = (_e400 + ((((_e401 * 0.6f) + (_e403 * 0.4f)) * 0.25f) * _e407));
    let _e410 = cell_1;
    let _e412 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e410), vec3<f32>(0f, 0f, 0f), _e412));
    let _e415 = cell_1;
    let _e416 = low_1;
    part = clamp((_e415 - vec3<f32>(_e416)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e423 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e423) / 8i);
    let _e426 = (*n_5);
    across_1 = vec4<f32>(1f, _e426.x, _e426.y, _e426.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e431 = i_3;
        if (_e431 < 8i) {
            let _e433 = i_3;
            let _e435 = i_3;
            let _e439 = i_3;
            corner = vec3<i32>((_e433 & 1i), ((_e435 >> u32(1i)) & 1i), (_e439 >> u32(2i)));
            let _e443 = part;
            let _e446 = part;
            let _e447 = corner;
            share = mix((vec3(1f) - _e443), _e446, vec3<f32>(_e447));
            let _e451 = share[0u];
            let _e453 = share[1u];
            let _e456 = share[2u];
            weight = ((_e451 * _e453) * _e456);
            let _e458 = weight;
            if (_e458 < 0.0001f) {
                continue;
            }
            let _e460 = low_1;
            let _e461 = corner;
            let _e463 = count_2;
            at_3 = min((_e460 + _e461), (_e463 - vec3(1i)));
            let _e468 = at_3[2u];
            let _e470 = count_2[1u];
            let _e473 = at_3[1u];
            let _e476 = count_2[0u];
            let _e479 = at_3[0u];
            index_1 = ((((_e468 * _e470) + _e473) * _e476) + _e479);
            let _e481 = index_1;
            let _e482 = columns_1;
            x_2 = ((_e481 - (i32(floor((f32(_e481) / f32(_e482)))) * _e482)) * 8i);
            let _e494 = unnamed_1.bakedLight[1i][3u];
            let _e496 = index_1;
            let _e497 = columns_1;
            y_2 = (i32(_e494) + ((_e496 / _e497) * 9i));
            let _e503 = unnamed_1.bakedLight[1i];
            let _e505 = at_3;
            let _e507 = spacing;
            probe = (_e503.xyz + (vec3<f32>(_e505) * _e507));
            let _e510 = probe;
            let _e511 = world_1;
            param_37 = (_e510 - _e511);
            let _e513 = (*n_5);
            param_38 = _e513;
            let _e514 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e515 = (*n_5);
            facing = ((0.5f * dot(_e514, _e515)) + 0.5f);
            let _e519 = facing;
            let _e520 = facing;
            let _e523 = weight;
            weight = (_e523 * ((_e519 * _e520) + 0.05f));
            let _e525 = from_;
            let _e526 = probe;
            away_1 = (_e525 - _e526);
            let _e528 = away_1;
            range = length(_e528);
            let _e530 = x_2;
            let _e532 = y_2;
            let _e538 = away_1;
            param_39 = _e538;
            let _e539 = (*n_5);
            param_40 = _e539;
            let _e540 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e540;
            let _e541 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e530), f32((_e532 + 1i))) + vec2(1f)) + (_e541 * 6f));
            let _e546 = unnamed_1.bakedLight[0i];
            let _e548 = tile;
            let _e550 = textureDimensions(environmentMapTexture, 0i);
            let _e554 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e546.xy + _e548) / vec2<f32>(vec2<i32>(_e550))), 0f);
            moments = _e554.xy;
            let _e556 = range;
            let _e558 = moments[0u];
            if (_e556 > _e558) {
                let _e561 = moments[1u];
                let _e563 = moments[0u];
                let _e565 = moments[0u];
                variance = abs((_e561 - (_e563 * _e565)));
                let _e569 = range;
                let _e571 = moments[0u];
                past = (_e569 - _e571);
                let _e573 = variance;
                let _e574 = variance;
                let _e575 = past;
                let _e576 = past;
                seen = (_e573 / max((_e574 + (_e575 * _e576)), 0.00000001f));
                let _e581 = seen;
                let _e582 = seen;
                let _e584 = seen;
                let _e587 = weight;
                weight = (_e587 * max(((_e581 * _e582) * _e584), 0.0001f));
            }
            let _e589 = x_2;
            param_42 = (_e589 + 3i);
            let _e591 = y_2;
            param_43 = _e591;
            let _e592 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e592.x < 0.5f) {
                let _e595 = weight;
                weight = (_e595 * 0.001f);
            }
            let _e597 = weight;
            let _e598 = x_2;
            param_44 = _e598;
            let _e599 = y_2;
            param_45 = _e599;
            let _e600 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e601 = across_1;
            let _e603 = x_2;
            param_46 = (_e603 + 1i);
            let _e605 = y_2;
            param_47 = _e605;
            let _e606 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e607 = across_1;
            let _e609 = x_2;
            param_48 = (_e609 + 2i);
            let _e611 = y_2;
            param_49 = _e611;
            let _e612 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e613 = across_1;
            let _e618 = light_4;
            light_4 = (_e618 + (max(vec3<f32>(dot(_e600, _e601), dot(_e606, _e607), dot(_e612, _e613)), vec3<f32>(0f, 0f, 0f)) * _e597));
            let _e620 = weight;
            let _e621 = total;
            total = (_e621 + _e620);
            continue;
        } else {
            break;
        }
        continuing {
            let _e623 = i_3;
            i_3 = (_e623 + 1i);
        }
    }
    let _e625 = light_4;
    let _e626 = total;
    let _e629 = (_e625 / vec3(max(_e626, 0.000000000001f)));
    let _e630 = inside_3;
    return vec4<f32>(_e629.x, _e629.y, _e629.z, _e630);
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

    let _e316 = lightmapCoord_1[2u];
    chart = i32((_e316 + 0.5f));
    let _e322 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e322);
    let _e324 = chart;
    let _e325 = width;
    let _e336 = unnamed_1.bakedLight[2i][3u];
    let _e338 = chart;
    let _e339 = width;
    param_50 = (_e324 - (i32(floor((f32(_e324) / f32(_e325)))) * _e325));
    param_51 = (i32(_e336) + (_e338 / _e339));
    let _e342 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e342;
    let _e345 = unnamed_1.bakedLight[0i];
    let _e347 = place;
    let _e352 = lightmapCoord_1;
    let _e355 = place;
    at_4 = (((_e345.xy + _e347.xy) + vec2(0.5f)) + (clamp(_e352.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e355.zw - vec2(1f))));
    let _e361 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e361));
    let _e364 = at_4;
    let _e365 = size_2;
    let _e367 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e364 / _e365), 0f);
    light_5 = _e367.xyz;
    let _e369 = at_4;
    let _e373 = unnamed_1.bakedLight[0i][3u];
    let _e376 = size_2;
    let _e378 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e369 + vec2<f32>(0f, _e373)) / _e376), 0f);
    from_1 = _e378.xyz;
    let _e380 = from_1;
    let _e381 = surfaceNormal_1;
    param_52 = _e381;
    let _e382 = (*n_6);
    param_53 = _e382;
    let _e383 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e380, _e383), 0f));
    let _e387 = light_5;
    let _e388 = from_1;
    let _e389 = (*n_6);
    let _e392 = flatLight;
    return (_e387 * clamp(((1f + dot(_e388, _e389)) / _e392), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_6190_: bool;

    phi_6190_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e312 = unnamed_1.bakedLight[0i][2u];
        phi_6190_ = (_e312 < 0.5f);
    }
    let _e315 = phi_6190_;
    if _e315 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e318 = unnamed_1.skyLight[1i];
    let _e319 = _e318.xyz;
    let _e325 = lightmapCoord_1[2u];
    if (_e325 > -0.5f) {
        let _e327 = (*n_7);
        param_54 = _e327;
        let _e328 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e328.x, _e328.y, _e328.z, 1f);
    } else {
        let _e333 = (*n_7);
        param_55 = _e333;
        let _e334 = (*v_3);
        param_56 = _e334;
        let _e335 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e335;
    }
    let _e336 = local_10;
    return (vec4<f32>(_e319.x, _e319.y, _e319.z, 1f) * _e336);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5675_: bool;

    phi_5675_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e306 = unnamed_1.reflectionData[3i][0u];
        phi_5675_ = (_e306 < 0.5f);
    }
    let _e309 = phi_5675_;
    if _e309 {
        return 1f;
    }
    let _e310 = gl_FragCoord_1;
    let _e313 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e310.xy), 0i);
    return _e313.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e304 = (*ndc_1);
    uv_3 = ((_e304.xy * 0.5f) + vec2(0.5f));
    let _e310 = uv_3[1u];
    uv_3[1u] = (1f - _e310);
    let _e313 = uv_3;
    return _e313;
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
    var phi_5049_: bool;
    var phi_5056_: bool;
    var phi_5064_: bool;
    var phi_5071_: bool;
    var phi_5230_: bool;
    var phi_5251_: bool;

    let _e361 = unnamed_1.reflectionData[0i];
    settings = _e361;
    let _e364 = unnamed_1.reflectionData[1i];
    history = _e364;
    phi_5049_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e369 = unnamed_1.reflectionData[3i][1u];
        phi_5049_ = (_e369 < 0.5f);
    }
    let _e372 = phi_5049_;
    phi_5056_ = _e372;
    if !(_e372) {
        let _e375 = history[2u];
        phi_5056_ = (_e375 < 0.5f);
    }
    let _e378 = phi_5056_;
    phi_5064_ = _e378;
    if !(_e378) {
        let _e380 = (*roughness_3);
        let _e382 = history[0u];
        phi_5064_ = (_e380 >= _e382);
    }
    let _e385 = phi_5064_;
    phi_5071_ = _e385;
    if !(_e385) {
        let _e388 = settings[0u];
        phi_5071_ = (_e388 <= 0f);
    }
    let _e391 = phi_5071_;
    if _e391 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e392 = (*v_4);
    let _e394 = (*n_8);
    r_1 = reflect(-(_e392), _e394);
    let _e397 = history[0u];
    let _e400 = history[0u];
    let _e401 = (*roughness_3);
    let _e404 = r_1;
    let _e405 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e397), _e400, _e401)) * (1f - smoothstep(0.55f, 0.9f, dot(_e404, _e405))));
    let _e410 = fade;
    if (_e410 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e413 = settings[1u];
    reach_1 = _e413;
    let _e415 = settings[3u];
    thickness = _e415;
    let _e417 = settings[2u];
    steps = i32(_e417);
    let _e420 = unnamed.camera;
    let _e422 = world_1;
    eyeDistance = distance(_e420.xyz, _e422);
    let _e424 = world_1;
    let _e425 = (*n_8);
    let _e426 = eyeDistance;
    start = (_e424 + (_e425 * max(0.01f, (0.002f * _e426))));
    let _e433 = unnamed_1.reflectionMatrices[0i];
    let _e434 = start;
    origin = (_e433 * vec4<f32>(_e434.x, _e434.y, _e434.z, 1f));
    let _e442 = unnamed_1.reflectionMatrices[0i];
    let _e443 = r_1;
    along = (_e442 * vec4<f32>(_e443.x, _e443.y, _e443.z, 0f));
    let _e450 = history[1u];
    if (_e450 < 0f) {
        local_11 = 0f;
    } else {
        let _e452 = gl_FragCoord_1;
        let _e455 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e452.xy + vec2((5.588238f * _e455))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e463 = local_11;
    early = _e463;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e464 = k;
        if (_e464 <= 64i) {
            let _e466 = k;
            let _e467 = steps;
            if (_e466 > _e467) {
                break;
            }
            let _e469 = k;
            let _e471 = early;
            let _e473 = steps;
            f_1 = ((f32(_e469) - _e471) / f32(_e473));
            let _e476 = reach_1;
            let _e477 = f_1;
            let _e479 = f_1;
            t_1 = ((_e476 * _e477) * _e479);
            let _e481 = origin;
            let _e482 = along;
            let _e483 = t_1;
            clip = (_e481 + (_e482 * _e483));
            let _e487 = clip[3u];
            if (_e487 <= 0f) {
                break;
            }
            let _e489 = clip;
            let _e492 = clip[3u];
            ndc_2 = (_e489.xyz / vec3(_e492));
            let _e495 = ndc_2;
            let _e499 = any((abs(_e495.xy) > vec2<f32>(1f, 1f)));
            phi_5230_ = _e499;
            if !(_e499) {
                let _e502 = ndc_2[2u];
                phi_5230_ = (_e502 > 1f);
            }
            let _e505 = phi_5230_;
            if _e505 {
                break;
            }
            let _e506 = ndc_2;
            param_57 = _e506;
            let _e507 = historyUV_u0028_vf3_u003b((&param_57));
            let _e508 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e507, 0f);
            d_3 = _e508.x;
            let _e510 = d_3;
            let _e511 = (_e510 < 0.9999998f);
            phi_5251_ = _e511;
            if _e511 {
                let _e512 = d_3;
                let _e514 = ndc_2[2u];
                phi_5251_ = (_e512 < _e514);
            }
            let _e517 = phi_5251_;
            if _e517 {
                let _e520 = unnamed_1.reflectionMatrices[1i];
                let _e521 = ndc_2;
                let _e522 = _e521.xy;
                let _e523 = d_3;
                h_1 = (_e520 * vec4<f32>(_e522.x, _e522.y, _e523, 1f));
                let _e529 = unnamed.camera;
                let _e531 = start;
                let _e532 = r_1;
                let _e533 = t_1;
                let _e538 = unnamed.camera;
                let _e540 = h_1;
                let _e543 = h_1[3u];
                gap_1 = (distance(_e529.xyz, (_e531 + (_e532 * _e533))) - distance(_e538.xyz, (_e540.xyz / vec3(_e543))));
                let _e548 = gap_1;
                let _e549 = thickness;
                let _e550 = t_1;
                let _e551 = last_2;
                if (_e548 < (_e549 + (_e550 - _e551))) {
                    let _e555 = t_1;
                    found = _e555;
                    break;
                }
            }
            let _e556 = t_1;
            last_2 = _e556;
            continue;
        } else {
            break;
        }
        continuing {
            let _e557 = k;
            k = (_e557 + 1i);
        }
    }
    let _e559 = found;
    if (_e559 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e561 = last_2;
    lo_2 = _e561;
    let _e562 = found;
    hi_2 = _e562;
    k_1 = 0i;
    loop {
        let _e563 = k_1;
        if (_e563 < 6i) {
            let _e565 = lo_2;
            let _e566 = hi_2;
            mid = (0.5f * (_e565 + _e566));
            let _e569 = origin;
            let _e570 = along;
            let _e571 = mid;
            clip_1 = (_e569 + (_e570 * _e571));
            let _e574 = clip_1;
            let _e577 = clip_1[3u];
            ndc_3 = (_e574.xyz / vec3(_e577));
            let _e580 = ndc_3;
            param_58 = _e580;
            let _e581 = historyUV_u0028_vf3_u003b((&param_58));
            let _e582 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e581, 0f);
            d_4 = _e582.x;
            let _e584 = d_4;
            let _e586 = ndc_3[2u];
            if (_e584 < _e586) {
                let _e588 = mid;
                hi_2 = _e588;
            } else {
                let _e589 = mid;
                lo_2 = _e589;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e590 = k_1;
            k_1 = (_e590 + 1i);
        }
    }
    let _e592 = origin;
    let _e593 = along;
    let _e594 = hi_2;
    clip_2 = (_e592 + (_e593 * _e594));
    let _e597 = clip_2;
    let _e600 = clip_2[3u];
    ndc_4 = (_e597.xyz / vec3(_e600));
    let _e603 = ndc_4;
    param_59 = _e603;
    let _e604 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e604;
    let _e605 = uv_4;
    let _e606 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e605, 0f);
    d_5 = _e606.x;
    let _e608 = d_5;
    if (_e608 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e612 = unnamed_1.reflectionMatrices[1i];
    let _e613 = ndc_4;
    let _e614 = _e613.xy;
    let _e615 = d_5;
    h_2 = (_e612 * vec4<f32>(_e614.x, _e614.y, _e615, 1f));
    let _e620 = h_2;
    let _e623 = h_2[3u];
    hit_1 = (_e620.xyz / vec3(_e623));
    let _e628 = unnamed_1.reflectionMatrices[2i];
    let _e629 = hit_1;
    before = (_e628 * vec4<f32>(_e629.x, _e629.y, _e629.z, 1f));
    let _e636 = before[3u];
    if (_e636 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e638 = before;
    let _e641 = before[3u];
    previous = (_e638.xyz / vec3(_e641));
    let _e644 = previous;
    if any((abs(_e644.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e649 = previous;
    param_60 = _e649;
    let _e650 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e650;
    let _e651 = back;
    let _e652 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e651, 0f);
    pd = _e652.x;
    let _e654 = pd;
    if (_e654 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e658 = unnamed_1.reflectionMatrices[3i];
    let _e659 = previous;
    let _e660 = _e659.xy;
    let _e661 = pd;
    ph = (_e658 * vec4<f32>(_e660.x, _e660.y, _e661, 1f));
    let _e666 = thickness;
    let _e669 = unnamed.camera;
    let _e671 = hit_1;
    tolerance = max((0.5f * _e666), (0.02f * distance(_e669.xyz, _e671)));
    let _e675 = ph;
    let _e678 = ph[3u];
    let _e681 = hit_1;
    let _e683 = tolerance;
    if (distance((_e675.xyz / vec3(_e678)), _e681) > _e683) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e685 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e685));
    let _e688 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e688));
    let _e693 = back;
    let _e694 = size_3;
    let _e697 = limit_1;
    let _e699 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e693, (vec2(0.5f) / _e694), _e697), 0f);
    c_6 = _e699.xyz;
    let _e701 = (*roughness_3);
    let _e702 = (*roughness_3);
    let _e704 = hi_2;
    let _e707 = unnamed.camera;
    let _e709 = hit_1;
    spread = min((((_e701 * _e702) * _e704) / max(distance(_e707.xyz, _e709), 0.1f)), 0.05f);
    let _e714 = spread;
    let _e716 = size_3[1u];
    if ((_e714 * _e716) >= 1f) {
        let _e719 = spread;
        let _e721 = size_3[1u];
        let _e724 = size_3[0u];
        let _e726 = spread;
        o = vec2<f32>(((_e719 * _e721) / _e724), _e726);
        let _e728 = back;
        let _e729 = o;
        let _e731 = size_3;
        let _e734 = limit_1;
        let _e736 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e728 + _e729), (vec2(0.5f) / _e731), _e734), 0f);
        let _e738 = c_6;
        c_6 = (_e738 + _e736.xyz);
        let _e740 = back;
        let _e741 = o;
        let _e743 = size_3;
        let _e746 = limit_1;
        let _e748 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e740 - _e741), (vec2(0.5f) / _e743), _e746), 0f);
        let _e750 = c_6;
        c_6 = (_e750 + _e748.xyz);
        let _e752 = back;
        let _e754 = o[0u];
        let _e756 = o[1u];
        let _e760 = size_3;
        let _e763 = limit_1;
        let _e765 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e752 + vec2<f32>(_e754, -(_e756))), (vec2(0.5f) / _e760), _e763), 0f);
        let _e767 = c_6;
        c_6 = (_e767 + _e765.xyz);
        let _e769 = back;
        let _e771 = o[0u];
        let _e774 = o[1u];
        let _e777 = size_3;
        let _e780 = limit_1;
        let _e782 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e769 + vec2<f32>(-(_e771), _e774)), (vec2(0.5f) / _e777), _e780), 0f);
        let _e784 = c_6;
        c_6 = (_e784 + _e782.xyz);
        let _e786 = c_6;
        c_6 = (_e786 * 0.2f);
    }
    let _e789 = surfaceMode[1u];
    if (_e789 < 0.5f) {
        let _e791 = c_6;
        param_61 = _e791;
        let _e792 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e792;
    }
    let _e795 = unnamed.sun[3u];
    let _e797 = c_6;
    c_6 = (_e797 / vec3(max(_e795, 0.000001f)));
    let _e800 = uv_4;
    let _e801 = uv_4;
    let _e805 = back;
    let _e806 = back;
    edge_1 = min(min(_e800, (vec2(1f) - _e801)), min(_e805, (vec2(1f) - _e806)));
    let _e811 = fade;
    let _e813 = edge_1[0u];
    let _e815 = edge_1[1u];
    confidence = (_e811 * smoothstep(0f, 0.06f, min(_e813, _e815)));
    let _e819 = hi_2;
    let _e820 = reach_1;
    let _e824 = confidence;
    confidence = (_e824 * (1f - smoothstep(0.75f, 1f, (_e819 / _e820))));
    let _e826 = c_6;
    let _e827 = max(_e826, vec3<f32>(0f, 0f, 0f));
    let _e828 = confidence;
    let _e830 = settings[0u];
    return vec4<f32>(_e827.x, _e827.y, _e827.z, (_e828 * _e830));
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

    let _e372 = unnamed_1.localLights[0i][1u];
    intensity = _e372;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e373 = (*n_9);
    param_62 = _e373;
    let _e374 = (*v_5);
    param_63 = _e374;
    let _e375 = (*roughness_4);
    param_64 = _e375;
    let _e376 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e376;
    let _e377 = screenOcclusion_u0028_();
    let _e378 = (*ao_1);
    (*ao_1) = (_e378 * _e377);
    let _e380 = (*n_9);
    param_65 = _e380;
    let _e381 = (*v_5);
    param_66 = _e381;
    let _e382 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e382;
    let _e383 = intensity;
    if (_e383 < 0f) {
        let _e385 = baked;
        let _e388 = baked[3u];
        let _e391 = (*base_2);
        let _e393 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e385.xyz, vec3(_e388)) * _e391) * (1f - _e393));
        let _e397 = traced[3u];
        if (_e397 > 0f) {
            let _e399 = (*n_9);
            let _e400 = (*v_5);
            nv = clamp(dot(_e399, _e400), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e403 = (*roughness_4);
            let _e404 = c0_;
            let _e406 = c1_;
            q_1 = ((_e404 * _e403) + _e406);
            let _e409 = q_1[0u];
            let _e411 = q_1[0u];
            let _e413 = nv;
            let _e418 = q_1[0u];
            let _e421 = q_1[1u];
            a004_ = ((min((_e409 * _e411), exp2((-9.28f * _e413))) * _e418) + _e421);
            let _e423 = a004_;
            let _e425 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e423) + _e425.zw);
            let _e428 = traced;
            let _e431 = traced[3u];
            let _e433 = (*base_2);
            let _e434 = (*metallic_1);
            let _e438 = ab[0u];
            let _e441 = ab[1u];
            let _e445 = (*ao_1);
            (*reflection_1) = (((_e428.xyz * _e431) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e433, vec3(_e434)) * _e438) + vec3(_e441))) * _e445);
        }
        let _e447 = ambient;
        let _e448 = (*ao_1);
        let _e450 = (*reflection_1);
        return ((_e447 * _e448) + _e450);
    }
    let _e455 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e455, 1f);
    let _e457 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e457));
    let _e460 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e460).x) / 6f);
    let _e468 = unnamed_1.bakedLight[3i][3u];
    if (_e468 > 0f) {
        let _e473 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e473;
        let _e474 = textureDimensions(environmentMapTexture, 0i);
        let _e477 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e474)) / vec2(_e477));
    }
    let _e480 = (*v_5);
    let _e482 = (*n_9);
    r_2 = reflect(-(_e480), _e482);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e487 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e487);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e489 = i_4;
        if (_e489 < 4i) {
            let _e491 = i_4;
            let _e492 = probes;
            let _e494 = rest;
            if ((_e491 >= _e492) || (_e494 <= 0f)) {
                break;
            }
            let _e497 = i_4;
            param_67 = _e497;
            let _e498 = world_1;
            param_68 = _e498;
            let _e499 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e500 = rest;
            w = min(_e499, _e500);
            let _e502 = w;
            if (_e502 <= 0f) {
                continue;
            }
            let _e504 = w;
            let _e505 = i_4;
            let _e511 = unnamed_1.reflectionData[(5i + (2i * _e505))][3u];
            scale = (_e504 * _e511);
            let _e513 = scale;
            let _e514 = i_4;
            param_69 = _e514;
            let _e515 = world_1;
            param_70 = _e515;
            let _e516 = r_2;
            param_71 = _e516;
            let _e517 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e517;
            let _e518 = pitch_3;
            param_73 = _e518;
            let _e519 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e520 = i_4;
            param_74 = _e519;
            param_75 = f32((_e520 + 1i));
            let _e523 = (*roughness_4);
            param_76 = _e523;
            let _e524 = grid_2;
            param_77 = _e524;
            let _e525 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e527 = prefiltered;
            prefiltered = (_e527 + (_e525 * _e513));
            let _e529 = scale;
            let _e530 = (*n_9);
            param_78 = _e530;
            let _e531 = pitch_3;
            param_79 = _e531;
            let _e532 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e533 = i_4;
            param_80 = _e532;
            param_81 = f32((_e533 + 1i));
            let _e536 = grid_2;
            param_82 = _e536;
            let _e537 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e539 = irradianceOverPi;
            irradianceOverPi = (_e539 + (_e537 * _e529));
            let _e541 = w;
            let _e542 = rest;
            rest = (_e542 - _e541);
            continue;
        } else {
            break;
        }
        continuing {
            let _e544 = i_4;
            i_4 = (_e544 + 1i);
        }
    }
    let _e546 = rest;
    if (_e546 > 0f) {
        let _e548 = rest;
        let _e549 = intensity;
        let _e551 = r_2;
        param_83 = _e551;
        let _e552 = pitch_3;
        param_84 = _e552;
        let _e553 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e553;
        param_86 = 0f;
        let _e554 = (*roughness_4);
        param_87 = _e554;
        let _e555 = grid_2;
        param_88 = _e555;
        let _e556 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e558 = prefiltered;
        prefiltered = (_e558 + (_e556 * (_e548 * _e549)));
        let _e560 = rest;
        let _e561 = intensity;
        let _e563 = (*n_9);
        param_89 = _e563;
        let _e564 = pitch_3;
        param_90 = _e564;
        let _e565 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e565;
        param_92 = 0f;
        let _e566 = grid_2;
        param_93 = _e566;
        let _e567 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e569 = irradianceOverPi;
        irradianceOverPi = (_e569 + (_e567 * (_e560 * _e561)));
    }
    let _e572 = baked[3u];
    if (_e572 > 0f) {
        let _e574 = baked;
        let _e577 = irradianceOverPi;
        dark = min(1f, (dot(_e574.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e577, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e582 = dark;
        let _e584 = baked[3u];
        let _e586 = prefiltered;
        prefiltered = (_e586 * mix(1f, _e582, _e584));
        let _e588 = irradianceOverPi;
        let _e589 = baked;
        let _e592 = baked[3u];
        irradianceOverPi = mix(_e588, _e589.xyz, vec3(_e592));
    }
    let _e595 = prefiltered;
    let _e596 = traced;
    let _e599 = traced[3u];
    prefiltered = mix(_e595, _e596.xyz, vec3(_e599));
    let _e602 = (*n_9);
    let _e603 = (*v_5);
    let _e606 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e602, _e603), 0f, 1f), _e606);
    let _e608 = pitch_3;
    param_95 = _e608;
    let _e609 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e609;
    let _e610 = lut;
    let _e612 = grid_2;
    let _e614 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e610 + vec2<f32>(0f, 7f)) / _e612), 0f);
    ab_1 = _e614.xy;
    let _e616 = (*base_2);
    let _e617 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e616, vec3(_e617));
    let _e620 = f0_;
    let _e622 = ab_1[0u];
    let _e625 = ab_1[1u];
    f_2 = ((_e620 * _e622) + vec3(_e625));
    let _e628 = (*ao_1);
    let _e629 = prefiltered;
    let _e631 = f_2;
    (*reflection_1) = ((_e629 * _e628) * _e631);
    let _e633 = (*reflection_1);
    let _e634 = (*ao_1);
    let _e635 = irradianceOverPi;
    let _e637 = (*base_2);
    let _e639 = (*metallic_1);
    let _e642 = f_2;
    return (_e633 + ((((_e635 * _e634) * _e637) * (1f - _e639)) * (vec3(1f) - _e642)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_12: f32;

    let _e304 = (*gap_2);
    if (_e304 <= 0f) {
        local_12 = 1f;
    } else {
        let _e306 = (*gap_2);
        let _e308 = lightDepth;
        local_12 = exp((-(_e306) / max(_e308, 0.000001f)));
    }
    let _e312 = local_12;
    return _e312;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e302 = lightDepth;
    return (_e302 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e303 = (*index_2);
    let _e305 = (*index_2);
    let _e309 = textureLoad(localLightDataTexture, vec2<i32>((_e303 & 255i), (_e305 >> u32(8i))), 0i);
    return _e309;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;
    var param_99: i32;

    let _e311 = unnamed_1.localLights[0i][0u];
    let _e314 = (*tile_1);
    at_5 = ((4i * i32(_e311)) + (4i * _e314));
    let _e317 = at_5;
    param_96 = _e317;
    let _e318 = lightTexel_u0028_i1_u003b((&param_96));
    let _e319 = at_5;
    param_97 = (_e319 + 1i);
    let _e321 = lightTexel_u0028_i1_u003b((&param_97));
    let _e322 = at_5;
    param_98 = (_e322 + 2i);
    let _e324 = lightTexel_u0028_i1_u003b((&param_98));
    let _e325 = at_5;
    param_99 = (_e325 + 3i);
    let _e327 = lightTexel_u0028_i1_u003b((&param_99));
    return mat4x4<f32>(vec4<f32>(_e318.x, _e318.y, _e318.z, _e318.w), vec4<f32>(_e321.x, _e321.y, _e321.z, _e321.w), vec4<f32>(_e324.x, _e324.y, _e324.z, _e324.w), vec4<f32>(_e327.x, _e327.y, _e327.z, _e327.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var nl: f32;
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
    var phi_3484_: bool;
    var phi_3495_: bool;

    let _e350 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e350));
    let _e354 = size_4[0u];
    tile_2 = vec2((_e354 / 6f));
    let _e357 = (*setting);
    slot = (i32(_e357) - 1i);
    let _e361 = size_4[1u];
    let _e363 = tile_2[1u];
    rows = i32(((_e361 / _e363) + 0.5f));
    let _e367 = (*distanceToLight);
    let _e370 = tile_2[0u];
    footprint = ((2f * _e367) / _e370);
    let _e372 = (*spot);
    if _e372 {
        let _e373 = (*outerCos);
        let _e374 = (*outerCos);
        let _e379 = (*outerCos);
        let _e383 = footprint;
        footprint = (_e383 * min(1f, (sqrt(max(0f, (1f - (_e373 * _e374)))) / max(0.001f, _e379))));
    }
    let _e385 = surfaceNormal_1;
    param_100 = _e385;
    param_101 = vec3<f32>(0f, 1f, 0f);
    let _e386 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    normal = _e386;
    let _e387 = normal;
    let _e388 = (*l);
    nl = dot(_e387, _e388);
    let _e390 = nl;
    if (_e390 < 0f) {
        let _e392 = normal;
        normal = -(_e392);
    }
    let _e394 = world_1;
    let _e395 = shadowOffset;
    let _e397 = footprint;
    let _e398 = normal;
    let _e399 = nl;
    let _e400 = nl;
    let _e406 = (*l);
    receiver = ((_e394 + _e395) + (((_e398 * sqrt(max(0f, (1f - (_e399 * _e400))))) + (_e406 * 0.125f)) * _e397));
    let _e411 = (*spot);
    if _e411 {
        local_13 = 0i;
    } else {
        let _e412 = receiver;
        let _e413 = (*position);
        param_102 = (_e412 - _e413);
        let _e415 = pointFace_u0028_vf3_u003b((&param_102));
        local_13 = _e415;
    }
    let _e416 = local_13;
    face_3 = _e416;
    let _e417 = slot;
    let _e418 = rows;
    let _e420 = face_3;
    let _e422 = slot;
    let _e423 = rows;
    cell_2 = vec2<i32>(((_e417 / _e418) + _e420), (_e422 - (i32(floor((f32(_e422) / f32(_e423)))) * _e423)));
    let _e433 = cell_2[1u];
    let _e436 = cell_2[0u];
    param_103 = ((6i * _e433) + _e436);
    let _e438 = localShadowMatrix_u0028_i1_u003b((&param_103));
    let _e439 = receiver;
    clip_3 = (_e438 * vec4<f32>(_e439.x, _e439.y, _e439.z, 1f));
    let _e446 = clip_3[3u];
    if (_e446 <= 0f) {
        return 1f;
    }
    let _e448 = clip_3;
    let _e451 = clip_3[3u];
    p_5 = (_e448.xyz / vec3(_e451));
    let _e455 = p_5[2u];
    let _e456 = (_e455 < 0f);
    phi_3484_ = _e456;
    if !(_e456) {
        let _e459 = p_5[2u];
        phi_3484_ = (_e459 > 1f);
    }
    let _e462 = phi_3484_;
    phi_3495_ = _e462;
    if !(_e462) {
        let _e464 = p_5;
        phi_3495_ = any((abs(_e464.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e470 = phi_3495_;
    if _e470 {
        return 1f;
    }
    let _e471 = p_5;
    uv_5 = ((_e471.xy * 0.5f) + vec2(0.5f));
    let _e477 = uv_5[1u];
    uv_5[1u] = (1f - _e477);
    let _e480 = uv_5;
    let _e481 = tile_2;
    texel_1 = ((_e480 * _e481) - vec2(0.5f));
    let _e485 = texel_1;
    first_1 = (floor(_e485) + vec2(0.5f));
    let _e489 = tile_2;
    let _e490 = cell_2;
    origin_1 = (_e489 * vec2<f32>(_e490));
    let _e493 = origin_1;
    let _e494 = first_1;
    let _e495 = tile_2;
    let _e500 = size_4;
    lo_3 = ((_e493 + clamp(_e494, vec2<f32>(0.5f, 0.5f), (_e495 - vec2(0.5f)))) / _e500);
    let _e502 = origin_1;
    let _e503 = first_1;
    let _e506 = tile_2;
    let _e511 = size_4;
    hi_3 = ((_e502 + clamp((_e503 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e506 - vec2(0.5f)))) / _e511);
    let _e513 = texel_1;
    f_3 = fract(_e513);
    let _e516 = p_5[2u];
    z = (_e516 - 0.0000005f);
    let _e518 = lo_3;
    let _e519 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e518, 0f);
    let _e522 = hi_3[0u];
    let _e524 = lo_3[1u];
    let _e526 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e522, _e524), 0f);
    let _e529 = lo_3[0u];
    let _e531 = hi_3[1u];
    let _e533 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e529, _e531), 0f);
    let _e535 = hi_3;
    let _e536 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e535, 0f);
    storedDepth = vec4<f32>(_e519.x, _e526.x, _e533.x, _e536.x);
    let _e539 = entersSurface_u0028_();
    lightEnters = _e539;
    let _e540 = lightEnters;
    if _e540 {
        let _e542 = cell_2[1u];
        let _e545 = cell_2[0u];
        param_104 = ((6i * _e542) + _e545);
        let _e547 = localShadowMatrix_u0028_i1_u003b((&param_104));
        m = _e547;
        let _e550 = m[0][2u];
        let _e553 = m[1][2u];
        let _e556 = m[2][2u];
        alongZ = vec3<f32>(_e550, _e553, _e556);
        let _e560 = m[0][3u];
        let _e563 = m[1][3u];
        let _e566 = m[2][3u];
        alongW = vec3<f32>(_e560, _e563, _e566);
        let _e568 = alongZ;
        let _e569 = alongW;
        let _e571 = alongW;
        let _e572 = alongW;
        slope = (dot(_e568, _e569) / dot(_e571, _e572));
        let _e577 = m[3][2u];
        let _e578 = slope;
        let _e581 = m[3][3u];
        start_1 = (_e577 - (_e578 * _e581));
        let _e585 = clip_3[3u];
        let _e586 = start_1;
        let _e587 = storedDepth;
        let _e588 = slope;
        gap_3 = (vec4(_e585) - (vec4(_e586) / min((_e587 - vec4(_e588)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e597 = gap_3[0u];
        param_105 = _e597;
        let _e598 = pastOccluder_u0028_f1_u003b((&param_105));
        a_2 = _e598;
        let _e600 = gap_3[1u];
        param_106 = _e600;
        let _e601 = pastOccluder_u0028_f1_u003b((&param_106));
        b = _e601;
        let _e603 = gap_3[2u];
        param_107 = _e603;
        let _e604 = pastOccluder_u0028_f1_u003b((&param_107));
        c_7 = _e604;
        let _e606 = gap_3[3u];
        param_108 = _e606;
        let _e607 = pastOccluder_u0028_f1_u003b((&param_108));
        d_6 = _e607;
    } else {
        let _e608 = z;
        let _e610 = storedDepth[0u];
        a_2 = step(_e608, _e610);
        let _e612 = z;
        let _e614 = storedDepth[1u];
        b = step(_e612, _e614);
        let _e616 = z;
        let _e618 = storedDepth[2u];
        c_7 = step(_e616, _e618);
        let _e620 = z;
        let _e622 = storedDepth[3u];
        d_6 = step(_e620, _e622);
    }
    let _e624 = a_2;
    let _e625 = b;
    let _e627 = f_3[0u];
    let _e629 = c_7;
    let _e630 = d_6;
    let _e632 = f_3[0u];
    let _e635 = f_3[1u];
    let _e637 = (*setting);
    return mix(mix(mix(_e624, _e625, _e627), mix(_e629, _e630, _e632), _e635), 1f, fract(_e637));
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

    let _e326 = (*v_6);
    let _e327 = (*l_1);
    param_109 = (_e326 + _e327);
    let _e329 = (*n_10);
    param_110 = _e329;
    let _e330 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_109), (&param_110));
    h_3 = _e330;
    let _e331 = (*n_10);
    let _e332 = (*l_1);
    nl_1 = clamp(dot(_e331, _e332), 0f, 1f);
    let _e335 = (*n_10);
    let _e336 = (*v_6);
    nv_1 = clamp(dot(_e335, _e336), 0f, 1f);
    let _e339 = (*n_10);
    let _e340 = h_3;
    nh = clamp(dot(_e339, _e340), 0f, 1f);
    let _e343 = (*v_6);
    let _e344 = h_3;
    vh = clamp(dot(_e343, _e344), 0f, 1f);
    let _e347 = (*roughness_5);
    let _e348 = (*roughness_5);
    alpha = (_e347 * _e348);
    let _e350 = alpha;
    let _e351 = alpha;
    a2_ = (_e350 * _e351);
    let _e353 = nh;
    let _e354 = nh;
    let _e357 = a2_;
    let _e358 = nh;
    let _e360 = nh;
    f_4 = ((1f - (_e353 * _e354)) + ((_e357 * _e358) * _e360));
    let _e363 = a2_;
    let _e364 = f_4;
    let _e366 = f_4;
    distribution = (_e363 / ((3.1415927f * _e364) * _e366));
    let _e369 = nl_1;
    let _e370 = nv_1;
    let _e371 = nv_1;
    let _e373 = a2_;
    let _e376 = a2_;
    let _e380 = nv_1;
    let _e381 = nl_1;
    let _e382 = nl_1;
    let _e384 = a2_;
    let _e387 = a2_;
    smith = ((_e369 * sqrt((((_e370 * _e371) * (1f - _e373)) + _e376))) + (_e380 * sqrt((((_e381 * _e382) * (1f - _e384)) + _e387))));
    let _e392 = smith;
    if (_e392 > 0f) {
        let _e394 = (*highlight);
        let _e395 = distribution;
        let _e397 = smith;
        local_14 = ((_e394 * _e395) * (0.5f / _e397));
    } else {
        local_14 = 0f;
    }
    let _e400 = local_14;
    specular = _e400;
    let _e401 = vh;
    schlick = pow((1f - _e401), 5f);
    let _e404 = (*base_3);
    let _e407 = specular;
    let _e409 = schlick;
    dielectric = mix((_e404 / vec3(3.1415927f)), vec3(_e407), vec3((0.04f + (0.96f * _e409))));
    let _e414 = (*base_3);
    let _e415 = schlick;
    let _e418 = specular;
    metal = (mix(_e414, vec3<f32>(1f, 1f, 1f), vec3(_e415)) * _e418);
    let _e420 = nl_1;
    let _e422 = dielectric;
    let _e423 = metal;
    let _e424 = (*metallic_2);
    return (mix(_e422, _e423, vec3(_e424)) * (3.1415927f * _e420));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e306 = (*scatter)[0u];
    let _e308 = (*scatter)[1u];
    let _e310 = (*scatter)[2u];
    mostScatter = max(_e306, max(_e308, _e310));
    let _e313 = (*shadow_1);
    let _e316 = mostScatter;
    let _e317 = (*scatter);
    return pow(vec3(max(_e313, 0.00001f)), clamp((vec3(_e316) / max(_e317, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e324 = (*v_7);
    let _e325 = (*l_2);
    param_111 = (_e324 + _e325);
    let _e327 = (*n_11);
    param_112 = _e327;
    let _e328 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_111), (&param_112));
    h_4 = _e328;
    let _e329 = (*n_11);
    let _e330 = (*l_2);
    let _e333 = (*smoothNormal);
    let _e334 = (*l_2);
    let _e337 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e329, _e330)), vec3(dot(_e333, _e334)), min((_e337 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e341 = facing_1;
    let _e342 = (*scatter_1);
    let _e344 = (*scatter_1);
    wrapLight = clamp(((_e341 + _e342) / (vec3(1f) + _e344)), vec3(0f), vec3(1f));
    let _e351 = wrapLight;
    let _e353 = (*scatter_1);
    let _e357 = (*scatter_1);
    let _e361 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e351, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e353)) * (vec3(2f) + _e357)) / (vec3(2f) + (_e361 * 2f)));
    let _e366 = (*v_7);
    let _e367 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e366, _e367), 0f, 1f)), 5f)));
    let _e374 = (*base_4);
    let _e375 = fresnel;
    let _e378 = wrapDiffuse;
    param_113 = vec3<f32>(0f, 0f, 0f);
    param_114 = 0f;
    let _e380 = (*roughness_6);
    param_115 = _e380;
    let _e381 = (*highlight_1);
    param_116 = _e381;
    let _e382 = (*n_11);
    param_117 = _e382;
    let _e383 = (*v_7);
    param_118 = _e383;
    let _e384 = (*l_2);
    param_119 = _e384;
    let _e385 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
    return (((_e374 * (1f - _e375)) * _e378) + _e385);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e304 = (*width_1);
    let _e306 = (*offset);
    let _e308 = (*offset);
    let _e310 = (*width_1);
    let _e311 = (*width_1);
    return ((0.3989423f / _e304) * exp((((-0.5f * _e306) * _e308) / (_e310 * _e311))));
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

    let _e338 = (*t_2);
    let _e339 = (*l_3);
    sinL = clamp(dot(_e338, _e339), -1f, 1f);
    let _e342 = (*t_2);
    let _e343 = (*v_8);
    sinV = clamp(dot(_e342, _e343), -1f, 1f);
    let _e346 = sinV;
    let _e348 = sinL;
    cosD = cos((0.5f * abs((asin(_e346) - asin(_e348)))));
    let _e354 = (*l_3);
    let _e355 = sinL;
    let _e356 = (*t_2);
    lAcross = (_e354 - (_e356 * _e355));
    let _e359 = (*v_8);
    let _e360 = sinV;
    let _e361 = (*t_2);
    vAcross = (_e359 - (_e361 * _e360));
    let _e364 = lAcross;
    let _e365 = vAcross;
    let _e367 = lAcross;
    let _e368 = lAcross;
    let _e370 = vAcross;
    let _e371 = vAcross;
    cosPhi = (dot(_e364, _e365) * inverseSqrt(((dot(_e367, _e368) * dot(_e370, _e371)) + 0.000001f)));
    let _e377 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e377)), 0f, 1f));
    let _e382 = (*roughness_7);
    let _e383 = (*roughness_7);
    width_2 = max((_e382 * _e383), 0.03f);
    let _e388 = unnamed.drawFiber[1u];
    scaleLean = _e388;
    let _e389 = sinL;
    let _e390 = sinV;
    sinSum = (_e389 + _e390);
    let _e392 = (*v_8);
    let _e393 = (*l_3);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e392, _e393))), 0f, 1f))), 5f);
    let _e401 = (*base_5);
    hairPigment = clamp(_e401, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e403 = (*highlight_2);
    let _e404 = sinSum;
    let _e405 = scaleLean;
    let _e408 = width_2;
    param_120 = _e408;
    param_121 = (_e404 + (2f * _e405));
    let _e409 = strandLobe_u0028_f1_u003b_f1_u003b((&param_120), (&param_121));
    let _e412 = cosHalf;
    let _e414 = grazeWeight;
    light_6 = vec3(((((_e403 * _e409) * 0.25f) * _e412) * (0.0465f + (0.9535f * _e414))));
    let _e419 = cosD;
    let _e421 = cosD;
    bentIndex = ((1.19f / _e419) + (0.36f * _e421));
    let _e424 = cosPhi;
    let _e427 = bentIndex;
    let _e430 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e424)) / _e427)) * _e430);
    let _e432 = cosD;
    let _e433 = h_5;
    let _e434 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e432 * sqrt(clamp((1f - (_e433 * _e434)), 0f, 1f)))), 5f))));
    let _e445 = hairPigment;
    let _e446 = h_5;
    let _e447 = h_5;
    let _e449 = bentIndex;
    let _e450 = bentIndex;
    let _e457 = cosD;
    passOnce = pow(_e445, vec3(((0.5f * sqrt(clamp((1f - ((_e446 * _e447) / (_e449 * _e450))), 0f, 1f))) / _e457)));
    let _e463 = unnamed.drawFiber[0u];
    let _e464 = width_2;
    let _e466 = sinSum;
    let _e467 = scaleLean;
    param_122 = (0.5f * _e464);
    param_123 = (_e466 - _e467);
    let _e469 = strandLobe_u0028_f1_u003b_f1_u003b((&param_122), (&param_123));
    let _e471 = cosPhi;
    let _e476 = passIn;
    let _e478 = passIn;
    let _e480 = passOnce;
    let _e482 = light_6;
    light_6 = (_e482 + (_e480 * ((((_e463 * _e469) * exp(((-3.65f * _e471) - 3.98f))) * _e476) * _e478)));
    let _e484 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e484)), 5f))));
    let _e491 = (*highlight_2);
    let _e492 = width_2;
    let _e494 = sinSum;
    let _e495 = scaleLean;
    param_124 = (2f * _e492);
    param_125 = (_e494 - (4f * _e495));
    let _e498 = strandLobe_u0028_f1_u003b_f1_u003b((&param_124), (&param_125));
    let _e500 = cosPhi;
    let _e505 = edge_2;
    let _e507 = edge_2;
    let _e509 = edge_2;
    let _e512 = hairPigment;
    let _e513 = cosD;
    let _e518 = light_6;
    light_6 = (_e518 + (pow(_e512, vec3((0.8f / _e513))) * (((((_e491 * _e498) * exp(((17f * _e500) - 16.78f))) * _e505) * _e507) * (1f - _e509))));
    let _e520 = vAcross;
    param_126 = _e520;
    let _e521 = (*v_8);
    param_127 = _e521;
    let _e522 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    facing_2 = _e522;
    let _e523 = facing_2;
    let _e524 = (*l_3);
    wrapLight_1 = clamp(((dot(_e523, _e524) + 1f) * 0.25f), 0f, 1f);
    let _e529 = hairPigment;
    pigmentLuma = max(dot(_e529, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e532 = hairPigment;
    let _e534 = wrapLight_1;
    let _e538 = hairPigment;
    let _e539 = pigmentLuma;
    let _e542 = (*shadow_2);
    let _e547 = light_6;
    light_6 = (_e547 + (((sqrt(_e532) * _e534) / vec3(3.1415927f)) * pow((_e538 / vec3(_e539)), vec3((1f - _e542)))));
    let _e549 = light_6;
    return (max(_e549, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e335 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e335;
    let _e336 = reach_2;
    let _e338 = (NO_CONTACT_SHADOWS || (_e336 <= 0f));
    phi_1767_ = _e338;
    if !(_e338) {
        let _e340 = (*n_12);
        let _e341 = (*l_4);
        phi_1767_ = (dot(_e340, _e341) <= 0f);
    }
    let _e345 = phi_1767_;
    if _e345 {
        return 1f;
    }
    let _e346 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e346));
    let _e350 = unnamed_1.cameraViewProjection;
    let _e351 = (*p_6);
    origin_2 = (_e350 * vec4<f32>(_e351.x, _e351.y, _e351.z, 1f));
    let _e358 = unnamed_1.cameraViewProjection;
    let _e359 = (*l_4);
    let _e360 = reach_2;
    let _e361 = (_e359 * _e360);
    delta = (_e358 * vec4<f32>(_e361.x, _e361.y, _e361.z, 0f));
    let _e367 = origin_2;
    let _e368 = delta;
    end = (_e367 + _e368);
    let _e371 = origin_2[3u];
    let _e372 = (_e371 <= 0f);
    phi_1813_ = _e372;
    if !(_e372) {
        let _e375 = end[3u];
        phi_1813_ = (_e375 <= 0f);
    }
    let _e378 = phi_1813_;
    if _e378 {
        return 1f;
    }
    let _e379 = origin_2;
    let _e382 = origin_2[3u];
    screen = (_e379.xy / vec2(_e382));
    let _e385 = end;
    let _e388 = end[3u];
    let _e391 = screen;
    let _e393 = size_5;
    pixels = length((((_e385.xy / vec2(_e388)) - _e391) * (_e393 * 0.5f)));
    let _e397 = pixels;
    if (_e397 <= 1f) {
        return 1f;
    }
    let _e399 = pixels;
    weight_1 = smoothstep(1f, 4f, _e399);
    let _e401 = (*dpdx_);
    let _e402 = (*dpdy_);
    plane = cross(_e401, _e402);
    let _e404 = plane;
    let _e405 = plane;
    area = dot(_e404, _e405);
    let _e407 = area;
    if (_e407 > 0.00000000000000000001f) {
        let _e409 = plane;
        let _e410 = area;
        local_15 = (_e409 * inverseSqrt(_e410));
    } else {
        let _e413 = (*n_12);
        local_15 = _e413;
    }
    let _e414 = local_15;
    plane = _e414;
    let _e415 = plane;
    let _e416 = (*l_4);
    if (dot(_e415, _e416) < 0f) {
        let _e419 = plane;
        plane = -(_e419);
    }
    let _e421 = reach_2;
    let _e423 = (*dpdx_);
    let _e425 = (*dpdy_);
    clearance = max((0.01f * _e421), (0.1f * min(length(_e423), length(_e425))));
    let _e430 = origin_2;
    let _e432 = unnamed_1.cameraViewProjection;
    let _e433 = plane;
    let _e434 = reach_2;
    let _e436 = (_e433 * (0.02f * _e434));
    start_2 = (_e430 + (_e432 * vec4<f32>(_e436.x, _e436.y, _e436.z, 0f)));
    k_2 = 1i;
    loop {
        let _e443 = k_2;
        if (_e443 <= 8i) {
            let _e445 = k_2;
            t_3 = (f32(_e445) / 8f);
            let _e448 = start_2;
            let _e449 = delta;
            let _e450 = t_3;
            clip_4 = (_e448 + (_e449 * _e450));
            let _e454 = clip_4[3u];
            if (_e454 <= 0f) {
                break;
            }
            let _e456 = clip_4;
            let _e459 = clip_4[3u];
            ndc_5 = (_e456.xyz / vec3(_e459));
            let _e462 = ndc_5;
            let _e466 = any((abs(_e462.xy) > vec2<f32>(1f, 1f)));
            phi_1945_ = _e466;
            if !(_e466) {
                let _e469 = ndc_5[2u];
                phi_1945_ = (_e469 < 0f);
            }
            let _e472 = phi_1945_;
            phi_1952_ = _e472;
            if !(_e472) {
                let _e475 = ndc_5[2u];
                phi_1952_ = (_e475 > 1f);
            }
            let _e478 = phi_1952_;
            if _e478 {
                break;
            }
            let _e479 = ndc_5;
            let _e484 = size_5;
            let _e486 = size_5;
            let _e493 = size_5;
            uv_6 = ((floor(clamp((((_e479.xy * 0.5f) + vec2(0.5f)) * _e484), vec2<f32>(0f, 0f), (_e486 - vec2(1f)))) + vec2(0.5f)) / _e493);
            let _e495 = uv_6;
            center_1 = ((_e495 * 2f) - vec2(1f));
            let _e500 = uv_6[1u];
            uv_6[1u] = (1f - _e500);
            let _e503 = uv_6;
            let _e504 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e503, 0f);
            d_7 = _e504.x;
            let _e506 = d_7;
            let _e508 = ndc_5[2u];
            if (_e506 >= _e508) {
                continue;
            }
            let _e510 = uv_6;
            let _e511 = size_5;
            let _e513 = gl_FragCoord_1;
            offset_1 = ((_e510 * _e511) - _e513.xy);
            let _e517 = gl_FragCoord_1[2u];
            let _e518 = (*depthSlope);
            let _e519 = offset_1;
            expected = (_e517 + dot(_e518, _e519));
            let _e522 = d_7;
            let _e523 = expected;
            let _e527 = offset_1[0u];
            let _e531 = offset_1[1u];
            if (abs((_e522 - _e523)) <= (0.0000004f * ((1f + abs(_e527)) + abs(_e531)))) {
                continue;
            }
            let _e537 = unnamed_1.cameraInverse;
            let _e538 = center_1;
            let _e539 = d_7;
            hit_2 = (_e537 * vec4<f32>(_e538.x, _e538.y, _e539, 1f));
            let _e545 = hit_2[3u];
            let _e546 = hit_2;
            let _e549 = (_e546.xyz / vec3(_e545));
            hit_2[0u] = _e549.x;
            hit_2[1u] = _e549.y;
            hit_2[2u] = _e549.z;
            let _e556 = hit_2;
            let _e558 = (*p_6);
            let _e560 = plane;
            let _e562 = clearance;
            if (dot((_e556.xyz - _e558), _e560) <= _e562) {
                continue;
            }
            let _e564 = (*p_6);
            let _e565 = plane;
            let _e567 = (*l_4);
            let _e568 = t_3;
            let _e571 = reach_2;
            q_2 = (_e564 + (((_e565 * 0.02f) + (_e567 * _e568)) * _e571));
            let _e575 = unnamed.camera;
            let _e577 = q_2;
            let _e580 = unnamed.camera;
            let _e582 = hit_2;
            gap_4 = (distance(_e575.xyz, _e577) - distance(_e580.xyz, _e582.xyz));
            let _e586 = gap_4;
            let _e587 = reach_2;
            let _e590 = gap_4;
            let _e591 = reach_2;
            if ((_e586 > (0.01f * _e587)) && (_e590 < _e591)) {
                let _e594 = k_2;
                let _e598 = weight_1;
                return mix(1f, (f32((_e594 - 1i)) / 8f), _e598);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e600 = k_2;
            k_2 = (_e600 + 1i);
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

    let _e399 = (*i_5);
    let _e402 = unnamed_1.cascadeTexels[_e399];
    texel_2 = _e402;
    let _e405 = unnamed_1.cascadeView[3u];
    count_3 = _e405;
    let _e406 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e406).y);
    let _e412 = unnamed_1.cascadeSettings[1u];
    let _e413 = texel_2;
    let _e414 = size_6;
    let _e417 = size_6;
    radius = max((_e412 / (_e413 * _e414)), (1.5f / _e417));
    let _e420 = (*i_5);
    let _e423 = unnamed_1.cascadeMatrices[_e420];
    m_1 = _e423;
    let _e424 = m_1;
    let _e425 = (*p_7);
    let _e426 = (*n_13);
    let _e427 = texel_2;
    let _e430 = (_e425 + (_e426 * (1.4f * _e427)));
    c_8 = (_e424 * vec4<f32>(_e430.x, _e430.y, _e430.z, 1f));
    let _e436 = m_1;
    let _e437 = (*dpdx_1);
    ex = (_e436 * vec4<f32>(_e437.x, _e437.y, _e437.z, 0f)).xyz;
    let _e444 = m_1;
    let _e445 = (*dpdy_1);
    ey = (_e444 * vec4<f32>(_e445.x, _e445.y, _e445.z, 0f)).xyz;
    let _e452 = ex;
    ux = (_e452.xy * 0.5f);
    let _e455 = ey;
    uy = (_e455.xy * 0.5f);
    let _e458 = c_8;
    uv_7 = ((_e458.xy * 0.5f) + vec2(0.5f));
    let _e464 = uv_7[1u];
    uv_7[1u] = (1f - _e464);
    let _e468 = ux[1u];
    ux[1u] = -(_e468);
    let _e472 = uy[1u];
    uy[1u] = -(_e472);
    let _e476 = ux[0u];
    let _e478 = uy[1u];
    let _e481 = ux[1u];
    let _e483 = uy[0u];
    det = ((_e476 * _e478) - (_e481 * _e483));
    let _e486 = det;
    if (abs(_e486) > 0.00000000000001f) {
        let _e490 = ex[2u];
        let _e492 = uy[1u];
        let _e495 = ey[2u];
        let _e497 = ux[1u];
        let _e501 = ey[2u];
        let _e503 = ux[0u];
        let _e506 = ex[2u];
        let _e508 = uy[0u];
        let _e512 = det;
        local_16 = (vec2<f32>(((_e490 * _e492) - (_e495 * _e497)), ((_e501 * _e503) - (_e506 * _e508))) / vec2(_e512));
    } else {
        local_16 = vec2<f32>(0f, 0f);
    }
    let _e515 = local_16;
    slope_1 = _e515;
    let _e516 = radius;
    let _e518 = texel_2;
    let _e520 = size_6;
    let _e522 = (*i_5);
    let _e525 = unnamed_1.cascadeDepths[_e522];
    limit_2 = ((((4f * _e516) * _e518) * _e520) / _e525);
    let _e528 = c_8[2u];
    let _e529 = texel_2;
    let _e531 = (*i_5);
    let _e534 = unnamed_1.cascadeDepths[_e531];
    let _e537 = slope_1;
    let _e539 = size_6;
    let _e541 = limit_2;
    z_1 = ((_e528 - ((0.6f * _e529) / _e534)) - min((length(_e537) / _e539), _e541));
    let _e544 = size_6;
    lo_4 = vec2((0.5f / _e544));
    let _e547 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e547);
    v_9 = 0f;
    let _e549 = entersSurface_u0028_();
    lightEnters_1 = _e549;
    let _e550 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e550);
    let _e552 = uv_7;
    let _e553 = offset_2;
    let _e555 = lo_4;
    let _e556 = hi_4;
    q_3 = clamp((_e552 + _e553), _e555, _e556);
    let _e558 = z_1;
    let _e559 = slope_1;
    let _e560 = offset_2;
    let _e562 = limit_2;
    let _e564 = limit_2;
    plane_1 = (_e558 + clamp(dot(_e559, _e560), -(_e562), _e564));
    let _e567 = (*i_5);
    let _e570 = q_3[0u];
    let _e572 = count_3;
    let _e575 = q_3[1u];
    let _e577 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e567) + _e570) / _e572), _e575), 0f);
    d_8 = _e577.x;
    let _e579 = lightEnters_1;
    if _e579 {
        let _e580 = plane_1;
        let _e581 = d_8;
        let _e583 = (*i_5);
        let _e586 = unnamed_1.cascadeDepths[_e583];
        param_128 = ((_e580 - _e581) * _e586);
        let _e588 = pastOccluder_u0028_f1_u003b((&param_128));
        local_17 = _e588;
    } else {
        let _e589 = plane_1;
        let _e590 = d_8;
        local_17 = step(_e589, _e590);
    }
    let _e592 = local_17;
    let _e593 = v_9;
    v_9 = (_e593 + _e592);
    let _e595 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e595);
    let _e597 = uv_7;
    let _e598 = offset_3;
    let _e600 = lo_4;
    let _e601 = hi_4;
    q_4 = clamp((_e597 + _e598), _e600, _e601);
    let _e603 = z_1;
    let _e604 = slope_1;
    let _e605 = offset_3;
    let _e607 = limit_2;
    let _e609 = limit_2;
    plane_2 = (_e603 + clamp(dot(_e604, _e605), -(_e607), _e609));
    let _e612 = (*i_5);
    let _e615 = q_4[0u];
    let _e617 = count_3;
    let _e620 = q_4[1u];
    let _e622 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e612) + _e615) / _e617), _e620), 0f);
    d_9 = _e622.x;
    let _e624 = lightEnters_1;
    if _e624 {
        let _e625 = plane_2;
        let _e626 = d_9;
        let _e628 = (*i_5);
        let _e631 = unnamed_1.cascadeDepths[_e628];
        param_129 = ((_e625 - _e626) * _e631);
        let _e633 = pastOccluder_u0028_f1_u003b((&param_129));
        local_18 = _e633;
    } else {
        let _e634 = plane_2;
        let _e635 = d_9;
        local_18 = step(_e634, _e635);
    }
    let _e637 = local_18;
    let _e638 = v_9;
    v_9 = (_e638 + _e637);
    let _e640 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e640);
    let _e642 = uv_7;
    let _e643 = offset_4;
    let _e645 = lo_4;
    let _e646 = hi_4;
    q_5 = clamp((_e642 + _e643), _e645, _e646);
    let _e648 = z_1;
    let _e649 = slope_1;
    let _e650 = offset_4;
    let _e652 = limit_2;
    let _e654 = limit_2;
    plane_3 = (_e648 + clamp(dot(_e649, _e650), -(_e652), _e654));
    let _e657 = (*i_5);
    let _e660 = q_5[0u];
    let _e662 = count_3;
    let _e665 = q_5[1u];
    let _e667 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e657) + _e660) / _e662), _e665), 0f);
    d_10 = _e667.x;
    let _e669 = lightEnters_1;
    if _e669 {
        let _e670 = plane_3;
        let _e671 = d_10;
        let _e673 = (*i_5);
        let _e676 = unnamed_1.cascadeDepths[_e673];
        param_130 = ((_e670 - _e671) * _e676);
        let _e678 = pastOccluder_u0028_f1_u003b((&param_130));
        local_19 = _e678;
    } else {
        let _e679 = plane_3;
        let _e680 = d_10;
        local_19 = step(_e679, _e680);
    }
    let _e682 = local_19;
    let _e683 = v_9;
    v_9 = (_e683 + _e682);
    let _e685 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e685);
    let _e687 = uv_7;
    let _e688 = offset_5;
    let _e690 = lo_4;
    let _e691 = hi_4;
    q_6 = clamp((_e687 + _e688), _e690, _e691);
    let _e693 = z_1;
    let _e694 = slope_1;
    let _e695 = offset_5;
    let _e697 = limit_2;
    let _e699 = limit_2;
    plane_4 = (_e693 + clamp(dot(_e694, _e695), -(_e697), _e699));
    let _e702 = (*i_5);
    let _e705 = q_6[0u];
    let _e707 = count_3;
    let _e710 = q_6[1u];
    let _e712 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e702) + _e705) / _e707), _e710), 0f);
    d_11 = _e712.x;
    let _e714 = lightEnters_1;
    if _e714 {
        let _e715 = plane_4;
        let _e716 = d_11;
        let _e718 = (*i_5);
        let _e721 = unnamed_1.cascadeDepths[_e718];
        param_131 = ((_e715 - _e716) * _e721);
        let _e723 = pastOccluder_u0028_f1_u003b((&param_131));
        local_20 = _e723;
    } else {
        let _e724 = plane_4;
        let _e725 = d_11;
        local_20 = step(_e724, _e725);
    }
    let _e727 = local_20;
    let _e728 = v_9;
    v_9 = (_e728 + _e727);
    let _e730 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e730);
    let _e732 = uv_7;
    let _e733 = offset_6;
    let _e735 = lo_4;
    let _e736 = hi_4;
    q_7 = clamp((_e732 + _e733), _e735, _e736);
    let _e738 = z_1;
    let _e739 = slope_1;
    let _e740 = offset_6;
    let _e742 = limit_2;
    let _e744 = limit_2;
    plane_5 = (_e738 + clamp(dot(_e739, _e740), -(_e742), _e744));
    let _e747 = (*i_5);
    let _e750 = q_7[0u];
    let _e752 = count_3;
    let _e755 = q_7[1u];
    let _e757 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e747) + _e750) / _e752), _e755), 0f);
    d_12 = _e757.x;
    let _e759 = lightEnters_1;
    if _e759 {
        let _e760 = plane_5;
        let _e761 = d_12;
        let _e763 = (*i_5);
        let _e766 = unnamed_1.cascadeDepths[_e763];
        param_132 = ((_e760 - _e761) * _e766);
        let _e768 = pastOccluder_u0028_f1_u003b((&param_132));
        local_21 = _e768;
    } else {
        let _e769 = plane_5;
        let _e770 = d_12;
        local_21 = step(_e769, _e770);
    }
    let _e772 = local_21;
    let _e773 = v_9;
    v_9 = (_e773 + _e772);
    let _e775 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e775);
    let _e777 = uv_7;
    let _e778 = offset_7;
    let _e780 = lo_4;
    let _e781 = hi_4;
    q_8 = clamp((_e777 + _e778), _e780, _e781);
    let _e783 = z_1;
    let _e784 = slope_1;
    let _e785 = offset_7;
    let _e787 = limit_2;
    let _e789 = limit_2;
    plane_6 = (_e783 + clamp(dot(_e784, _e785), -(_e787), _e789));
    let _e792 = (*i_5);
    let _e795 = q_8[0u];
    let _e797 = count_3;
    let _e800 = q_8[1u];
    let _e802 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e792) + _e795) / _e797), _e800), 0f);
    d_13 = _e802.x;
    let _e804 = lightEnters_1;
    if _e804 {
        let _e805 = plane_6;
        let _e806 = d_13;
        let _e808 = (*i_5);
        let _e811 = unnamed_1.cascadeDepths[_e808];
        param_133 = ((_e805 - _e806) * _e811);
        let _e813 = pastOccluder_u0028_f1_u003b((&param_133));
        local_22 = _e813;
    } else {
        let _e814 = plane_6;
        let _e815 = d_13;
        local_22 = step(_e814, _e815);
    }
    let _e817 = local_22;
    let _e818 = v_9;
    v_9 = (_e818 + _e817);
    let _e820 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e820);
    let _e822 = uv_7;
    let _e823 = offset_8;
    let _e825 = lo_4;
    let _e826 = hi_4;
    q_9 = clamp((_e822 + _e823), _e825, _e826);
    let _e828 = z_1;
    let _e829 = slope_1;
    let _e830 = offset_8;
    let _e832 = limit_2;
    let _e834 = limit_2;
    plane_7 = (_e828 + clamp(dot(_e829, _e830), -(_e832), _e834));
    let _e837 = (*i_5);
    let _e840 = q_9[0u];
    let _e842 = count_3;
    let _e845 = q_9[1u];
    let _e847 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e837) + _e840) / _e842), _e845), 0f);
    d_14 = _e847.x;
    let _e849 = lightEnters_1;
    if _e849 {
        let _e850 = plane_7;
        let _e851 = d_14;
        let _e853 = (*i_5);
        let _e856 = unnamed_1.cascadeDepths[_e853];
        param_134 = ((_e850 - _e851) * _e856);
        let _e858 = pastOccluder_u0028_f1_u003b((&param_134));
        local_23 = _e858;
    } else {
        let _e859 = plane_7;
        let _e860 = d_14;
        local_23 = step(_e859, _e860);
    }
    let _e862 = local_23;
    let _e863 = v_9;
    v_9 = (_e863 + _e862);
    let _e865 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e865);
    let _e867 = uv_7;
    let _e868 = offset_9;
    let _e870 = lo_4;
    let _e871 = hi_4;
    q_10 = clamp((_e867 + _e868), _e870, _e871);
    let _e873 = z_1;
    let _e874 = slope_1;
    let _e875 = offset_9;
    let _e877 = limit_2;
    let _e879 = limit_2;
    plane_8 = (_e873 + clamp(dot(_e874, _e875), -(_e877), _e879));
    let _e882 = (*i_5);
    let _e885 = q_10[0u];
    let _e887 = count_3;
    let _e890 = q_10[1u];
    let _e892 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e882) + _e885) / _e887), _e890), 0f);
    d_15 = _e892.x;
    let _e894 = lightEnters_1;
    if _e894 {
        let _e895 = plane_8;
        let _e896 = d_15;
        let _e898 = (*i_5);
        let _e901 = unnamed_1.cascadeDepths[_e898];
        param_135 = ((_e895 - _e896) * _e901);
        let _e903 = pastOccluder_u0028_f1_u003b((&param_135));
        local_24 = _e903;
    } else {
        let _e904 = plane_8;
        let _e905 = d_15;
        local_24 = step(_e904, _e905);
    }
    let _e907 = local_24;
    let _e908 = v_9;
    v_9 = (_e908 + _e907);
    let _e910 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e910);
    let _e912 = uv_7;
    let _e913 = offset_10;
    let _e915 = lo_4;
    let _e916 = hi_4;
    q_11 = clamp((_e912 + _e913), _e915, _e916);
    let _e918 = z_1;
    let _e919 = slope_1;
    let _e920 = offset_10;
    let _e922 = limit_2;
    let _e924 = limit_2;
    plane_9 = (_e918 + clamp(dot(_e919, _e920), -(_e922), _e924));
    let _e927 = (*i_5);
    let _e930 = q_11[0u];
    let _e932 = count_3;
    let _e935 = q_11[1u];
    let _e937 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e927) + _e930) / _e932), _e935), 0f);
    d_16 = _e937.x;
    let _e939 = lightEnters_1;
    if _e939 {
        let _e940 = plane_9;
        let _e941 = d_16;
        let _e943 = (*i_5);
        let _e946 = unnamed_1.cascadeDepths[_e943];
        param_136 = ((_e940 - _e941) * _e946);
        let _e948 = pastOccluder_u0028_f1_u003b((&param_136));
        local_25 = _e948;
    } else {
        let _e949 = plane_9;
        let _e950 = d_16;
        local_25 = step(_e949, _e950);
    }
    let _e952 = local_25;
    let _e953 = v_9;
    v_9 = (_e953 + _e952);
    let _e955 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e955);
    let _e957 = uv_7;
    let _e958 = offset_11;
    let _e960 = lo_4;
    let _e961 = hi_4;
    q_12 = clamp((_e957 + _e958), _e960, _e961);
    let _e963 = z_1;
    let _e964 = slope_1;
    let _e965 = offset_11;
    let _e967 = limit_2;
    let _e969 = limit_2;
    plane_10 = (_e963 + clamp(dot(_e964, _e965), -(_e967), _e969));
    let _e972 = (*i_5);
    let _e975 = q_12[0u];
    let _e977 = count_3;
    let _e980 = q_12[1u];
    let _e982 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e972) + _e975) / _e977), _e980), 0f);
    d_17 = _e982.x;
    let _e984 = lightEnters_1;
    if _e984 {
        let _e985 = plane_10;
        let _e986 = d_17;
        let _e988 = (*i_5);
        let _e991 = unnamed_1.cascadeDepths[_e988];
        param_137 = ((_e985 - _e986) * _e991);
        let _e993 = pastOccluder_u0028_f1_u003b((&param_137));
        local_26 = _e993;
    } else {
        let _e994 = plane_10;
        let _e995 = d_17;
        local_26 = step(_e994, _e995);
    }
    let _e997 = local_26;
    let _e998 = v_9;
    v_9 = (_e998 + _e997);
    let _e1000 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1000);
    let _e1002 = uv_7;
    let _e1003 = offset_12;
    let _e1005 = lo_4;
    let _e1006 = hi_4;
    q_13 = clamp((_e1002 + _e1003), _e1005, _e1006);
    let _e1008 = z_1;
    let _e1009 = slope_1;
    let _e1010 = offset_12;
    let _e1012 = limit_2;
    let _e1014 = limit_2;
    plane_11 = (_e1008 + clamp(dot(_e1009, _e1010), -(_e1012), _e1014));
    let _e1017 = (*i_5);
    let _e1020 = q_13[0u];
    let _e1022 = count_3;
    let _e1025 = q_13[1u];
    let _e1027 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1017) + _e1020) / _e1022), _e1025), 0f);
    d_18 = _e1027.x;
    let _e1029 = lightEnters_1;
    if _e1029 {
        let _e1030 = plane_11;
        let _e1031 = d_18;
        let _e1033 = (*i_5);
        let _e1036 = unnamed_1.cascadeDepths[_e1033];
        param_138 = ((_e1030 - _e1031) * _e1036);
        let _e1038 = pastOccluder_u0028_f1_u003b((&param_138));
        local_27 = _e1038;
    } else {
        let _e1039 = plane_11;
        let _e1040 = d_18;
        local_27 = step(_e1039, _e1040);
    }
    let _e1042 = local_27;
    let _e1043 = v_9;
    v_9 = (_e1043 + _e1042);
    let _e1045 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1045);
    let _e1047 = uv_7;
    let _e1048 = offset_13;
    let _e1050 = lo_4;
    let _e1051 = hi_4;
    q_14 = clamp((_e1047 + _e1048), _e1050, _e1051);
    let _e1053 = z_1;
    let _e1054 = slope_1;
    let _e1055 = offset_13;
    let _e1057 = limit_2;
    let _e1059 = limit_2;
    plane_12 = (_e1053 + clamp(dot(_e1054, _e1055), -(_e1057), _e1059));
    let _e1062 = (*i_5);
    let _e1065 = q_14[0u];
    let _e1067 = count_3;
    let _e1070 = q_14[1u];
    let _e1072 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1062) + _e1065) / _e1067), _e1070), 0f);
    d_19 = _e1072.x;
    let _e1074 = lightEnters_1;
    if _e1074 {
        let _e1075 = plane_12;
        let _e1076 = d_19;
        let _e1078 = (*i_5);
        let _e1081 = unnamed_1.cascadeDepths[_e1078];
        param_139 = ((_e1075 - _e1076) * _e1081);
        let _e1083 = pastOccluder_u0028_f1_u003b((&param_139));
        local_28 = _e1083;
    } else {
        let _e1084 = plane_12;
        let _e1085 = d_19;
        local_28 = step(_e1084, _e1085);
    }
    let _e1087 = local_28;
    let _e1088 = v_9;
    v_9 = (_e1088 + _e1087);
    let _e1090 = v_9;
    return (_e1090 / 12f);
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

    let _e326 = (*p_8);
    let _e328 = unnamed.camera;
    let _e332 = unnamed_1.cascadeView;
    depth = dot((_e326 - _e328.xyz), _e332.xyz);
    let _e337 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e337);
    let _e341 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e341;
    i_6 = 0i;
    loop {
        let _e342 = i_6;
        if (_e342 < 4i) {
            let _e344 = i_6;
            let _e345 = count_4;
            if (_e344 >= _e345) {
                break;
            }
            let _e347 = i_6;
            let _e350 = unnamed_1.cascadeSplits[_e347];
            split = _e350;
            let _e351 = depth;
            let _e352 = split;
            if (_e351 <= _e352) {
                let _e354 = i_6;
                param_140 = _e354;
                let _e355 = (*p_8);
                param_141 = _e355;
                let _e356 = (*n_14);
                param_142 = _e356;
                let _e357 = (*dpdx_2);
                param_143 = _e357;
                let _e358 = (*dpdy_2);
                param_144 = _e358;
                let _e359 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_140), (&param_141), (&param_142), (&param_143), (&param_144));
                v_10 = _e359;
                let _e360 = split;
                let _e361 = previous_1;
                let _e365 = unnamed_1.cascadeSettings[0u];
                band = ((_e360 - _e361) * _e365);
                let _e367 = band;
                if (_e367 > 0f) {
                    let _e369 = split;
                    let _e370 = band;
                    let _e372 = split;
                    let _e373 = depth;
                    local_29 = smoothstep((_e369 - _e370), _e372, _e373);
                } else {
                    local_29 = 0f;
                }
                let _e375 = local_29;
                f_5 = _e375;
                let _e376 = f_5;
                if (_e376 > 0f) {
                    let _e378 = v_10;
                    let _e379 = i_6;
                    let _e381 = count_4;
                    if ((_e379 + 1i) < _e381) {
                        let _e383 = i_6;
                        param_145 = (_e383 + 1i);
                        let _e385 = (*p_8);
                        param_146 = _e385;
                        let _e386 = (*n_14);
                        param_147 = _e386;
                        let _e387 = (*dpdx_2);
                        param_148 = _e387;
                        let _e388 = (*dpdy_2);
                        param_149 = _e388;
                        let _e389 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                        local_30 = _e389;
                    } else {
                        local_30 = 1f;
                    }
                    let _e390 = local_30;
                    let _e391 = f_5;
                    v_10 = mix(_e378, _e390, _e391);
                }
                let _e393 = v_10;
                return _e393;
            }
            let _e394 = split;
            previous_1 = _e394;
            continue;
        } else {
            break;
        }
        continuing {
            let _e395 = i_6;
            i_6 = (_e395 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_8: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_20: f32;
    var local_31: f32;
    var param_150: f32;

    let _e308 = (*uv_8);
    let _e309 = textureSample(shadowMapTexture, shadowMapSampler, _e308);
    d_20 = _e309.x;
    let _e311 = entersSurface_u0028_();
    if _e311 {
        let _e312 = (*z_2);
        let _e313 = d_20;
        let _e315 = (*range_1);
        param_150 = ((_e312 - _e313) * _e315);
        let _e317 = pastOccluder_u0028_f1_u003b((&param_150));
        local_31 = _e317;
    } else {
        let _e318 = (*z_2);
        let _e319 = d_20;
        local_31 = step(_e318, _e319);
    }
    let _e321 = local_31;
    return _e321;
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

    let _e326 = (*p_9);
    let _e328 = (*p_9);
    edge_3 = min(_e326.xy, (vec2(1f) - _e328.xy));
    let _e334 = edge_3[0u];
    let _e336 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e334, _e336));
    let _e339 = fade_1;
    let _e340 = (_e339 == 0f);
    phi_621_ = _e340;
    if !(_e340) {
        let _e343 = (*p_9)[2u];
        phi_621_ = (_e343 < 0f);
    }
    let _e346 = phi_621_;
    phi_628_ = _e346;
    if !(_e346) {
        let _e349 = (*p_9)[2u];
        phi_628_ = (_e349 > 1f);
    }
    let _e352 = phi_628_;
    if _e352 {
        return 1f;
    }
    let _e353 = textureDimensions(shadowMapTexture, 0i);
    d_21 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e353)));
    let _e359 = (*p_9)[2u];
    z_3 = (_e359 - 0.00024f);
    range_2 = 0f;
    let _e364 = unnamed.drawLightProjection[0][2u];
    let _e368 = unnamed.drawLightProjection[1][2u];
    let _e372 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e364, _e368, _e372)), 0.000001f));
    let _e377 = z_3;
    param_151 = _e377;
    let _e378 = (*p_9);
    param_152 = _e378.xy;
    let _e380 = range_2;
    param_153 = _e380;
    let _e381 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_151), (&param_152), (&param_153));
    v_11 = _e381;
    let _e382 = d_21;
    a_3 = (_e382 * vec2<f32>(0.53f, 1.23f));
    let _e384 = d_21;
    b_1 = (_e384 * vec2<f32>(1.23f, -0.53f));
    let _e386 = (*p_9);
    let _e388 = a_3;
    let _e390 = z_3;
    param_154 = _e390;
    param_155 = (_e386.xy + _e388);
    let _e391 = range_2;
    param_156 = _e391;
    let _e392 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_154), (&param_155), (&param_156));
    let _e393 = (*p_9);
    let _e395 = a_3;
    let _e397 = z_3;
    param_157 = _e397;
    param_158 = (_e393.xy - _e395);
    let _e398 = range_2;
    param_159 = _e398;
    let _e399 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_157), (&param_158), (&param_159));
    let _e401 = v_11;
    v_11 = (_e401 + (_e392 + _e399));
    let _e403 = (*p_9);
    let _e405 = b_1;
    let _e407 = z_3;
    param_160 = _e407;
    param_161 = (_e403.xy + _e405);
    let _e408 = range_2;
    param_162 = _e408;
    let _e409 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_160), (&param_161), (&param_162));
    let _e410 = (*p_9);
    let _e412 = b_1;
    let _e414 = z_3;
    param_163 = _e414;
    param_164 = (_e410.xy - _e412);
    let _e415 = range_2;
    param_165 = _e415;
    let _e416 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_163), (&param_164), (&param_165));
    let _e418 = v_11;
    v_11 = (_e418 + (_e409 + _e416));
    let _e420 = v_11;
    let _e422 = fade_1;
    return mix(1f, (_e420 * 0.2f), _e422);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e304 = (*p_10);
    a_4 = fract((_e304.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e308 = a_4;
    let _e309 = a_4;
    let _e314 = a_4;
    a_4 = (_e314 + vec3(dot(_e308, (_e309.yzx + vec3(33.33f)))));
    let _e318 = a_4[0u];
    let _e320 = a_4[1u];
    let _e323 = a_4[2u];
    return fract(((_e318 + _e320) * _e323));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_6: vec2<f32>;
    var param_166: vec2<f32>;
    var param_167: vec2<f32>;
    var param_168: vec2<f32>;
    var param_169: vec2<f32>;

    let _e309 = (*p_11);
    q_15 = floor(_e309);
    let _e311 = (*p_11);
    f_6 = fract(_e311);
    let _e313 = f_6;
    let _e314 = f_6;
    let _e316 = f_6;
    f_6 = ((_e313 * _e314) * (vec2(3f) - (_e316 * 2f)));
    let _e321 = q_15;
    param_166 = _e321;
    let _e322 = hash21_u0028_vf2_u003b((&param_166));
    let _e323 = q_15;
    param_167 = (_e323 + vec2<f32>(1f, 0f));
    let _e325 = hash21_u0028_vf2_u003b((&param_167));
    let _e327 = f_6[0u];
    let _e329 = q_15;
    param_168 = (_e329 + vec2<f32>(0f, 1f));
    let _e331 = hash21_u0028_vf2_u003b((&param_168));
    let _e332 = q_15;
    param_169 = (_e332 + vec2<f32>(1f, 1f));
    let _e334 = hash21_u0028_vf2_u003b((&param_169));
    let _e336 = f_6[0u];
    let _e339 = f_6[1u];
    return mix(mix(_e322, _e325, _e327), mix(_e331, _e334, _e336), _e339);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_15: f32;
    var param_170: vec2<f32>;
    var param_171: vec2<f32>;
    var param_172: vec2<f32>;

    let _e311 = (*xz);
    let _e312 = (*motion);
    let _e314 = (*time);
    let _e318 = (*motion)[2u];
    p_12 = ((_e311 - (_e312.xy * _e314)) / vec2(_e318));
    let _e321 = p_12;
    param_170 = _e321;
    let _e322 = noise2_u0028_vf2_u003b((&param_170));
    let _e324 = p_12;
    param_171 = ((_e324 * 2.03f) + vec2(7.1f));
    let _e328 = noise2_u0028_vf2_u003b((&param_171));
    let _e331 = p_12;
    param_172 = ((_e331 * 4.11f) + vec2(2.3f));
    let _e335 = noise2_u0028_vf2_u003b((&param_172));
    n_15 = (((0.5f * _e322) + (0.3f * _e328)) + (0.2f * _e335));
    let _e339 = (*layer_4)[2u];
    let _e343 = (*layer_4)[2u];
    let _e346 = n_15;
    return smoothstep(((1f - _e339) - 0.12f), ((1f - _e343) + 0.12f), _e346);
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
        let _e315 = (*layer_5)[1u];
        phi_2251_ = (_e315 <= 0f);
    }
    let _e318 = phi_2251_;
    phi_2258_ = _e318;
    if !(_e318) {
        let _e321 = (*motion_1)[3u];
        phi_2258_ = (_e321 <= 0f);
    }
    let _e324 = phi_2258_;
    phi_2265_ = _e324;
    if !(_e324) {
        let _e327 = (*l_5)[1u];
        phi_2265_ = (_e327 <= 0.01f);
    }
    let _e330 = phi_2265_;
    if _e330 {
        return 1f;
    }
    let _e332 = (*layer_5)[0u];
    let _e334 = (*layer_5)[1u];
    let _e338 = (*p_13)[1u];
    let _e341 = (*l_5)[1u];
    t_4 = (((_e332 + (0.5f * _e334)) - _e338) / _e341);
    let _e343 = t_4;
    if (_e343 <= 0f) {
        return 1f;
    }
    let _e345 = (*p_13);
    let _e347 = (*l_5);
    let _e349 = t_4;
    param_173 = (_e345.xz + (_e347.xz * _e349));
    let _e352 = (*time_1);
    param_174 = _e352;
    let _e353 = (*layer_5);
    param_175 = _e353;
    let _e354 = (*motion_1);
    param_176 = _e354;
    let _e355 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_173), (&param_174), (&param_175), (&param_176));
    let _e357 = (*layer_5)[3u];
    let _e360 = (*layer_5)[1u];
    let _e364 = (*l_5)[1u];
    depth_1 = ((((_e355 * _e357) * _e360) * 0.6f) / _e364);
    let _e366 = depth_1;
    let _e370 = (*motion_1)[3u];
    return mix(1f, exp(-(_e366)), _e370);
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

    let _e343 = unnamed.sun;
    param_177 = _e343.xyz;
    param_178 = vec3<f32>(0f, 0f, 0f);
    let _e345 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    l_6 = _e345;
    let _e346 = world_1;
    param_179 = _e346;
    let _e347 = l_6;
    param_180 = _e347;
    let _e350 = unnamed.camera[3u];
    param_181 = _e350;
    let _e352 = unnamed_1.cloudLayer;
    param_182 = _e352;
    let _e354 = unnamed_1.cloudMotion;
    param_183 = _e354;
    let _e355 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
    clouds = _e355;
    phi_2370_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e359 = unnamed_1.cascadeView[3u];
        phi_2370_ = (_e359 < 0.5f);
    }
    let _e362 = phi_2370_;
    if _e362 {
        let _e363 = entersSurface_u0028_();
        if _e363 {
            let _e364 = shadowCoord_1;
            let _e366 = unnamed.drawLightProjection;
            let _e367 = shadowOffset;
            param_184 = (_e364 + ((_e366 * vec4<f32>(_e367.x, _e367.y, _e367.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e376 = visibility_u0028_vf3_u003b((&param_184));
            let _e377 = clouds;
            return (_e376 * _e377);
        }
        let _e379 = (*through);
        if (_e379 > 0f) {
            let _e381 = shadowCoord_1;
            let _e383 = unnamed.drawLightProjection;
            let _e384 = l_6;
            let _e385 = (*through);
            let _e386 = (_e384 * _e385);
            param_185 = (_e381 + ((_e383 * vec4<f32>(_e386.x, _e386.y, _e386.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e395 = visibility_u0028_vf3_u003b((&param_185));
            let _e396 = clouds;
            return (_e395 * _e396);
        }
        let _e398 = shadowCoord_1;
        param_186 = _e398;
        let _e399 = visibility_u0028_vf3_u003b((&param_186));
        let _e400 = clouds;
        return (_e399 * _e400);
    }
    let _e402 = (*n_16);
    let _e403 = l_6;
    if (dot(_e402, _e403) < 0f) {
        let _e406 = (*n_16);
        local_32 = -(_e406);
    } else {
        let _e408 = (*n_16);
        local_32 = _e408;
    }
    let _e409 = local_32;
    b_2 = _e409;
    let _e410 = entersSurface_u0028_();
    lightEnters_2 = _e410;
    let _e411 = lightEnters_2;
    if _e411 {
        let _e412 = world_1;
        let _e413 = shadowOffset;
        param_187 = (_e412 + _e413);
        let _e415 = l_6;
        param_188 = _e415;
        let _e416 = (*dpdx_3);
        param_189 = _e416;
        let _e417 = (*dpdy_3);
        param_190 = _e417;
        let _e418 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_187), (&param_188), (&param_189), (&param_190));
        let _e419 = clouds;
        return (_e418 * _e419);
    }
    let _e421 = (*through);
    if (_e421 > 0f) {
        let _e423 = world_1;
        let _e424 = l_6;
        let _e425 = (*through);
        param_191 = (_e423 + (_e424 * _e425));
        let _e428 = b_2;
        param_192 = _e428;
        let _e429 = (*dpdx_3);
        param_193 = _e429;
        let _e430 = (*dpdy_3);
        param_194 = _e430;
        let _e431 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194));
        let _e432 = clouds;
        return (_e431 * _e432);
    }
    let _e434 = world_1;
    param_195 = _e434;
    let _e435 = b_2;
    param_196 = _e435;
    let _e436 = (*dpdx_3);
    param_197 = _e436;
    let _e437 = (*dpdy_3);
    param_198 = _e437;
    let _e438 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_195), (&param_196), (&param_197), (&param_198));
    mapped = _e438;
    let _e439 = mapped;
    if (_e439 > 0f) {
        let _e441 = mapped;
        let _e442 = world_1;
        param_199 = _e442;
        let _e443 = b_2;
        param_200 = _e443;
        let _e444 = l_6;
        param_201 = _e444;
        let _e445 = (*dpdx_3);
        param_202 = _e445;
        let _e446 = (*dpdy_3);
        param_203 = _e446;
        let _e447 = (*depthSlope_1);
        param_204 = _e447;
        let _e448 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204));
        let _e450 = clouds;
        local_33 = ((_e441 * _e448) * _e450);
    } else {
        local_33 = 0f;
    }
    let _e452 = local_33;
    return _e452;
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
        let _e318 = layer_6;
        if (_e318 < 2i) {
            let _e320 = (*xz_1);
            let _e322 = layer_6;
            let _e325 = layer_6;
            p_14 = ((_e320 * 3.1f) + vec2<f32>((f32(_e322) * 17.3f), (f32(_e325) * 7.9f)));
            let _e330 = p_14;
            cell_3 = floor(_e330);
            let _e332 = cell_3;
            let _e333 = layer_6;
            param_205 = (_e332 + vec2((f32(_e333) * 31f)));
            let _e338 = hash21_u0028_vf2_u003b((&param_205));
            seed = _e338;
            let _e339 = cell_3;
            let _e342 = seed;
            let _e343 = cell_3;
            param_206 = (_e343 + vec2(5.7f));
            let _e346 = hash21_u0028_vf2_u003b((&param_206));
            center_2 = ((_e339 + vec2(0.25f)) + (vec2<f32>(_e342, _e346) * 0.5f));
            let _e350 = (*time_2);
            let _e352 = seed;
            age = fract(((_e350 * 1.1f) + (_e352 * 7.3f)));
            let _e356 = p_14;
            let _e357 = center_2;
            d_22 = (_e356 - _e357);
            let _e359 = d_22;
            r_3 = length(_e359);
            let _e361 = r_3;
            let _e362 = age;
            ring = (_e361 - (_e362 * 0.45f));
            let _e365 = ring;
            let _e368 = ring;
            let _e370 = ring;
            let _e375 = age;
            wave = ((sin((_e365 * 42f)) * exp(((-(_e368) * _e370) * 160f))) * (1f - _e375));
            let _e378 = r_3;
            if (_e378 > 0.0001f) {
                let _e380 = d_22;
                let _e381 = r_3;
                let _e384 = wave;
                local_34 = ((_e380 / vec2(_e381)) * _e384);
            } else {
                local_34 = vec2<f32>(0f, 0f);
            }
            let _e386 = local_34;
            let _e387 = slope_2;
            slope_2 = (_e387 + _e386);
            continue;
        } else {
            break;
        }
        continuing {
            let _e389 = layer_6;
            layer_6 = (_e389 + 1i);
        }
    }
    let _e391 = slope_2;
    return (_e391 * 0.5f);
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

    let _e336 = world_1;
    param_207 = _e336;
    let _e337 = shelterCover_u0028_vf3_u003b((&param_207));
    boxes = _e337;
    let _e338 = boxes;
    let _e339 = world_1;
    param_208 = _e339;
    let _e340 = (*geometric);
    param_209 = _e340;
    param_210 = 0i;
    let _e341 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_208), (&param_209), (&param_210));
    cover_2 = max(_e338, _e341);
    let _e346 = unnamed_1.weatherData[0i][0u];
    let _e350 = unnamed_1.weatherData[1i][0u];
    let _e351 = cover_2;
    wet = mix(_e346, _e350, _e351);
    snow = 0f;
    let _e356 = unnamed_1.weatherData[0i][2u];
    let _e360 = unnamed_1.weatherData[1i][1u];
    if ((_e356 + _e360) > 0f) {
        let _e366 = unnamed_1.weatherData[0i][2u];
        let _e370 = unnamed_1.weatherData[1i][1u];
        let _e371 = boxes;
        let _e372 = world_1;
        param_211 = _e372;
        let _e373 = (*geometric);
        param_212 = _e373;
        param_213 = 1i;
        let _e374 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_211), (&param_212), (&param_213));
        snow = mix(_e366, _e370, max(_e371, _e374));
    }
    let _e380 = unnamed_1.weatherData[0i][1u];
    let _e381 = cover_2;
    puddles = (_e380 * (1f - _e381));
    let _e387 = unnamed_1.weatherData[20i][3u];
    let _e388 = cover_2;
    rings = (_e387 * (1f - _e388));
    let _e392 = (*geometric)[1u];
    up = clamp(_e392, 0f, 1f);
    let _e394 = world_1;
    let _e399 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e394.xz / vec2(max(_e399, 0.001f)));
    let _e403 = xz_2;
    param_214 = _e403;
    let _e404 = noise2_u0028_vf2_u003b((&param_214));
    let _e406 = xz_2;
    param_215 = ((_e406 * 2.7f) + vec2(3.1f));
    let _e410 = noise2_u0028_vf2_u003b((&param_215));
    let _e413 = xz_2;
    param_216 = ((_e413 * 7.3f) + vec2(1.7f));
    let _e417 = noise2_u0028_vf2_u003b((&param_216));
    pattern = (((0.62f * _e404) + (0.26f * _e410)) + (0.12f * _e417));
    let _e420 = wet;
    if (_e420 > 0f) {
        let _e422 = wet;
        let _e423 = up;
        let _e427 = pattern;
        w_1 = ((_e422 * (0.45f + (0.55f * _e423))) * (0.85f + (0.3f * _e427)));
        let _e431 = w_1;
        w_1 = clamp(_e431, 0f, 1f);
        let _e433 = w_1;
        let _e435 = (*metallic_3);
        let _e439 = (*base_6);
        (*base_6) = (_e439 * (1f - ((0.5f * _e433) * (1f - _e435))));
        let _e441 = (*roughness_8);
        let _e442 = (*roughness_8);
        let _e444 = w_1;
        (*roughness_8) = mix(_e441, min(_e442, 0.12f), _e444);
    }
    let _e446 = puddles;
    let _e448 = up;
    if ((_e446 > 0f) && (_e448 > 0.9f)) {
        let _e451 = puddles;
        let _e454 = puddles;
        let _e457 = pattern;
        let _e460 = up;
        water = (smoothstep(((1f - _e451) - 0.04f), ((1f - _e454) + 0.04f), (1f - _e457)) * smoothstep(0.9f, 0.97f, _e460));
        let _e463 = water;
        let _e465 = (*metallic_3);
        let _e469 = (*base_6);
        (*base_6) = (_e469 * (1f - ((0.35f * _e463) * (1f - _e465))));
        let _e471 = (*metallic_3);
        let _e472 = water;
        (*metallic_3) = mix(_e471, 0f, _e472);
        let _e474 = (*roughness_8);
        let _e475 = water;
        (*roughness_8) = mix(_e474, 0.02f, _e475);
        let _e477 = (*ao_2);
        let _e478 = water;
        (*ao_2) = mix(_e477, 1f, _e478);
        let _e480 = rings;
        if (_e480 > 0f) {
            let _e482 = rings;
            let _e483 = world_1;
            param_217 = _e483.xz;
            let _e487 = unnamed.camera[3u];
            param_218 = _e487;
            let _e488 = ripples_u0028_vf2_u003b_f1_u003b((&param_217), (&param_218));
            local_35 = (_e488 * _e482);
        } else {
            local_35 = vec2<f32>(0f, 0f);
        }
        let _e490 = local_35;
        slope_3 = _e490;
        let _e491 = (*n_17);
        let _e493 = slope_3[0u];
        let _e496 = slope_3[1u];
        let _e500 = water;
        (*n_17) = normalize(mix(_e491, normalize(vec3<f32>(-(_e493), 1f, -(_e496))), vec3(_e500)));
    }
    let _e504 = snow;
    if (_e504 > 0f) {
        let _e506 = up;
        level = smoothstep(0.35f, 0.8f, _e506);
        let _e508 = level;
        let _e509 = snow;
        let _e512 = snow;
        let _e515 = pattern;
        let _e518 = world_1;
        param_219 = (_e518.xz * 9.1f);
        let _e521 = noise2_u0028_vf2_u003b((&param_219));
        lying = (_e508 * smoothstep(((1f - _e509) - 0.1f), ((1f - _e512) + 0.1f), ((1f - (0.5f * _e515)) - (0.5f * _e521))));
        let _e526 = lying;
        snowCover = _e526;
        let _e527 = (*base_6);
        let _e528 = lying;
        (*base_6) = mix(_e527, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e528));
        let _e531 = (*metallic_3);
        let _e532 = lying;
        (*metallic_3) = mix(_e531, 0f, _e532);
        let _e534 = (*roughness_8);
        let _e535 = lying;
        (*roughness_8) = mix(_e534, 0.7f, _e535);
        let _e537 = (*ao_2);
        let _e538 = lying;
        (*ao_2) = mix(_e537, 1f, _e538);
        let _e540 = (*n_17);
        let _e541 = (*geometric);
        let _e542 = lying;
        (*n_17) = normalize(mix(_e540, _e541, vec3(_e542)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;

    let _e309 = coord_1;
    let _e311 = dpdx(_e309.xy);
    uvX = _e311;
    let _e312 = coord_1;
    let _e314 = dpdy(_e312.xy);
    uvY = _e314;
    let _e316 = uvX[0u];
    let _e318 = uvY[1u];
    let _e321 = uvX[1u];
    let _e323 = uvY[0u];
    det_1 = ((_e316 * _e318) - (_e321 * _e323));
    let _e326 = (*dpdy_4);
    let _e328 = uvX[0u];
    let _e330 = (*dpdx_4);
    let _e332 = uvY[0u];
    let _e335 = det_1;
    param_220 = (((_e326 * _e328) - (_e330 * _e332)) * select(1f, -1f, (_e335 < 0f)));
    param_221 = vec3<f32>(0f, 1f, 0f);
    let _e339 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_220), (&param_221));
    return _e339;
}

fn backFace_u0028_() -> bool {
    let _e302 = gl_FrontFacing_1;
    let _e304 = mapRegion_1[3u];
    return (_e302 == ((i32(_e304) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_36: vec2<f32>;

    let _e305 = mapRegion_1[1u];
    let _e307 = (*bit);
    if ((i32(_e305) & _e307) != 0i) {
        let _e310 = coord_1;
        local_36 = _e310.zw;
    } else {
        let _e312 = coord_1;
        local_36 = _e312.xy;
    }
    let _e314 = local_36;
    return _e314;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e304 = mapRegion_1[0u];
    let _e306 = (*bit_1);
    return ((i32(_e304) & _e306) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_7: vec4<f32>;
    var param_222: i32;
    var param_223: i32;
    var flags: i32;
    var mode: i32;
    var phi_439_: bool;
    var phi_453_: bool;

    let _e308 = unnamed.baseFactor;
    let _e309 = albedo_1;
    base_7 = (_e308 * _e309);
    param_222 = 1i;
    let _e311 = hasMap_u0028_i1_u003b((&param_222));
    if _e311 {
        param_223 = 1i;
        let _e312 = mapUV_u0028_i1_u003b((&param_223));
        let _e313 = textureSample(baseMapTexture, baseMapSampler, _e312);
        let _e314 = base_7;
        base_7 = (_e314 * _e313);
    }
    let _e317 = mapRegion_1[3u];
    flags = i32(_e317);
    let _e319 = flags;
    mode = (_e319 & 3i);
    let _e321 = flags;
    let _e323 = ((_e321 & 4i) == 0i);
    phi_439_ = _e323;
    if _e323 {
        let _e324 = backFace_u0028_();
        phi_439_ = _e324;
    }
    let _e326 = phi_439_;
    if _e326 {
        discard;
    }
    let _e327 = mode;
    let _e328 = (_e327 == 1i);
    phi_453_ = _e328;
    if _e328 {
        let _e330 = base_7[3u];
        let _e332 = mapRegion_1[2u];
        phi_453_ = (_e330 < _e332);
    }
    let _e335 = phi_453_;
    if _e335 {
        discard;
    }
    let _e336 = mode;
    if (_e336 != 2i) {
        base_7[3u] = 1f;
    }
    let _e339 = base_7;
    return _e339;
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

    let _e319 = world_1;
    let _e320 = dpdx(_e319);
    dx = _e320;
    let _e321 = world_1;
    let _e322 = dpdy(_e321);
    dy = _e322;
    param_224 = 2i;
    let _e323 = mapUV_u0028_i1_u003b((&param_224));
    normalUV = _e323;
    let _e324 = normalUV;
    let _e325 = dpdx(_e324);
    uvX_1 = _e325;
    let _e326 = normalUV;
    let _e327 = dpdy(_e326);
    uvY_1 = _e327;
    let _e329 = uvX_1[0u];
    let _e331 = uvY_1[1u];
    let _e334 = uvX_1[1u];
    let _e336 = uvY_1[0u];
    det_2 = ((_e329 * _e331) - (_e334 * _e336));
    let _e339 = det_2;
    let _e340 = det_2;
    let _e342 = uvX_1;
    let _e343 = uvX_1;
    let _e346 = uvY_1;
    let _e347 = uvY_1;
    if ((_e339 * _e340) <= ((0.0000000001f * dot(_e342, _e343)) * dot(_e346, _e347))) {
        let _e351 = (*n_18);
        return _e351;
    }
    let _e352 = dx;
    let _e354 = uvY_1[1u];
    let _e356 = dy;
    let _e358 = uvX_1[1u];
    let _e361 = det_2;
    du = (((_e352 * _e354) - (_e356 * _e358)) * sign(_e361));
    let _e364 = dy;
    let _e366 = uvX_1[0u];
    let _e368 = dx;
    let _e370 = uvY_1[0u];
    let _e373 = det_2;
    dv = (((_e364 * _e366) - (_e368 * _e370)) * sign(_e373));
    let _e376 = du;
    let _e377 = (*n_18);
    let _e378 = (*n_18);
    let _e379 = du;
    tangent = (_e376 - (_e377 * dot(_e378, _e379)));
    let _e383 = tangent;
    let _e384 = tangent;
    let _e386 = du;
    let _e387 = du;
    if (dot(_e383, _e384) <= (0.0000000001f * dot(_e386, _e387))) {
        let _e391 = (*n_18);
        return _e391;
    }
    let _e392 = tangent;
    tangent = normalize(_e392);
    let _e394 = (*n_18);
    let _e395 = tangent;
    bitangent = cross(_e394, _e395);
    let _e397 = bitangent;
    let _e398 = dv;
    handedness = dot(_e397, _e398);
    let _e400 = handedness;
    let _e401 = handedness;
    let _e403 = dv;
    let _e404 = dv;
    if ((_e400 * _e401) <= (0.0000000001f * dot(_e403, _e404))) {
        let _e408 = (*n_18);
        return _e408;
    }
    let _e409 = (*sampleRGB);
    local_37 = ((_e409 * 2f) - vec3(1f));
    let _e415 = unnamed.emissionNormal[3u];
    let _e416 = local_37;
    let _e418 = (_e416.xy * _e415);
    local_37[0u] = _e418.x;
    local_37[1u] = _e418.y;
    let _e423 = tangent;
    let _e425 = local_37[0u];
    let _e427 = bitangent;
    let _e428 = handedness;
    let _e432 = local_37[1u];
    let _e435 = (*n_18);
    let _e437 = local_37[2u];
    param_225 = (((_e423 * _e425) + ((_e427 * sign(_e428)) * _e432)) + (_e435 * _e437));
    let _e440 = (*n_18);
    param_226 = _e440;
    let _e441 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
    return _e441;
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
    var phi_7115_: bool;
    var phi_7192_: bool;
    var phi_7302_: bool;
    var phi_7310_: bool;
    var phi_7322_: bool;
    var phi_7337_: bool;

    let _e509 = unnamed.emissionNormal;
    emission = _e509.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e511 = surfaceNormal_1;
    param_227 = _e511;
    param_228 = vec3<f32>(0f, 1f, 0f);
    let _e512 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_227), (&param_228));
    n_19 = _e512;
    let _e513 = world_1;
    let _e514 = dpdx(_e513);
    dpdx_5 = _e514;
    let _e515 = world_1;
    let _e516 = dpdy(_e515);
    dpdy_5 = _e516;
    let _e518 = gl_FragCoord_1[2u];
    let _e519 = dpdx(_e518);
    let _e521 = gl_FragCoord_1[2u];
    let _e522 = dpdy(_e521);
    depthSlope_2 = vec2<f32>(_e519, _e522);
    param_229 = 2i;
    let _e524 = hasMap_u0028_i1_u003b((&param_229));
    if _e524 {
        param_230 = 2i;
        let _e525 = mapUV_u0028_i1_u003b((&param_230));
        let _e526 = textureSample(normalMapTexture, normalMapSampler, _e525);
        encoded = _e526.xyz;
        let _e529 = mapRegion_1[3u];
        if ((i32(_e529) & 16i) != 0i) {
            let _e533 = encoded;
            xy = ((_e533.xy * 2f) - vec2(1f));
            let _e538 = xy;
            let _e539 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e538, _e539))))));
        }
        let _e547 = n_19;
        param_231 = _e547;
        let _e548 = encoded;
        param_232 = _e548;
        let _e549 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_231), (&param_232));
        n_19 = _e549;
    }
    param_233 = 4i;
    let _e550 = hasMap_u0028_i1_u003b((&param_233));
    if _e550 {
        param_234 = 4i;
        let _e551 = mapUV_u0028_i1_u003b((&param_234));
        let _e552 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e551);
        let _e553 = _e552.yz;
        orm[1u] = _e553.x;
        orm[2u] = _e553.y;
    }
    param_235 = 8i;
    let _e558 = hasMap_u0028_i1_u003b((&param_235));
    if _e558 {
        param_236 = 8i;
        let _e559 = mapUV_u0028_i1_u003b((&param_236));
        let _e560 = textureSample(occlusionMapTexture, occlusionMapSampler, _e559);
        orm[0u] = _e560.x;
    }
    param_237 = 16i;
    let _e563 = hasMap_u0028_i1_u003b((&param_237));
    if _e563 {
        param_238 = 16i;
        let _e564 = mapUV_u0028_i1_u003b((&param_238));
        let _e565 = textureSample(emissiveMapTexture, emissiveMapSampler, _e564);
        let _e567 = emission;
        emission = (_e567 * _e565.xyz);
    }
    let _e569 = mappedBase_u0028_();
    base_8 = _e569;
    let _e570 = backFace_u0028_();
    if _e570 {
        let _e571 = n_19;
        n_19 = -(_e571);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e575 = unnamed.drawFiber[3u];
    isStrand = (_e575 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e577 = isStrand;
    if _e577 {
        let _e580 = unnamed.drawFiber[3u];
        if (_e580 > 1.5f) {
            let _e582 = surfaceNormal_1;
            param_239 = _e582;
            param_240 = vec3<f32>(0f, 1f, 0f);
            let _e583 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_239), (&param_240));
            local_38 = _e583;
        } else {
            let _e584 = dpdx_5;
            param_241 = _e584;
            let _e585 = dpdy_5;
            param_242 = _e585;
            let _e586 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
            local_38 = _e586;
        }
        let _e587 = local_38;
        strand = _e587;
    }
    let _e589 = unnamed.drawScatter;
    scatter_2 = _e589.xyz;
    let _e592 = metalRoughOcclusion[0u];
    let _e594 = orm[2u];
    metallic_4 = clamp((_e592 * _e594), 0f, 1f);
    let _e598 = metalRoughOcclusion[1u];
    let _e600 = orm[1u];
    roughness_9 = clamp((_e598 * _e600), 0.045f, 1f);
    let _e604 = orm[0u];
    let _e606 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e604, _e606);
    let _e609 = unnamed.drawThin;
    thin = _e609.xyz;
    let _e614 = unnamed_1.weatherData[1i][3u];
    let _e615 = (_e614 > 0f);
    phi_7115_ = _e615;
    if !(_e615) {
        let _e619 = unnamed_1.weatherData[0i];
        let _e622 = unnamed_1.weatherData[0i];
        let _e627 = unnamed_1.weatherData[1i][0u];
        let _e632 = unnamed_1.weatherData[1i][1u];
        phi_7115_ = (((dot(_e619, _e622) + _e627) + _e632) > 0f);
    }
    let _e636 = phi_7115_;
    weather = _e636;
    if NO_WEATHER {
        weather = false;
    }
    let _e637 = weather;
    if _e637 {
        let _e638 = base_8;
        b_3 = _e638.xyz;
        let _e640 = surfaceNormal_1;
        param_243 = _e640;
        param_244 = vec3<f32>(0f, 1f, 0f);
        let _e641 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
        let _e642 = b_3;
        param_245 = _e642;
        let _e643 = metallic_4;
        param_246 = _e643;
        let _e644 = roughness_9;
        param_247 = _e644;
        let _e645 = ao_3;
        param_248 = _e645;
        let _e646 = n_19;
        param_249 = _e646;
        param_250 = _e641;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250));
        let _e647 = param_245;
        b_3 = _e647;
        let _e648 = param_246;
        metallic_4 = _e648;
        let _e649 = param_247;
        roughness_9 = _e649;
        let _e650 = param_248;
        ao_3 = _e650;
        let _e651 = param_249;
        n_19 = _e651;
        let _e652 = b_3;
        base_8[0u] = _e652.x;
        base_8[1u] = _e652.y;
        base_8[2u] = _e652.z;
    }
    let _e662 = unnamed_1.localLights[2i][3u];
    if (_e662 > 0.5f) {
        let _e665 = metalRoughOcclusion[3u];
        let _e667 = metallic_4;
        local_39 = (clamp(_e665, 0f, 1f) * (1f - _e667));
    } else {
        local_39 = 0f;
    }
    let _e670 = local_39;
    transmittedFraction = _e670;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e671 = base_8;
    let _e673 = transmittedFraction;
    shadedBase = (_e671.xyz * (1f - _e673));
    let _e676 = metallic_4;
    let _e678 = snowCover;
    let _e681 = scatter_2;
    scatter_2 = (_e681 * ((1f - _e676) * (1f - _e678)));
    let _e685 = unnamed.drawScatter[3u];
    let _e686 = (_e685 > 0f);
    phi_7192_ = _e686;
    if _e686 {
        let _e687 = scatter_2;
        phi_7192_ = any((_e687 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e691 = phi_7192_;
    isSoft = _e691;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e692 = surfaceNormal_1;
    param_251 = _e692;
    let _e693 = n_19;
    param_252 = _e693;
    let _e694 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
    smoothNormal_1 = _e694;
    let _e695 = backFace_u0028_();
    if _e695 {
        let _e696 = smoothNormal_1;
        smoothNormal_1 = -(_e696);
    }
    let _e698 = snowCover;
    if (_e698 > 0.5f) {
        isStrand = false;
    }
    let _e700 = isSoft;
    if _e700 {
        let _e703 = unnamed.drawScatter[3u];
        lightDepth = _e703;
        let _e704 = smoothNormal_1;
        let _e707 = unnamed.drawScatter[3u];
        shadowOffset = (_e704 * _e707);
    }
    let _e709 = isStrand;
    if _e709 {
        isSoft = false;
        let _e712 = unnamed.drawFiber[2u];
        lightDepth = _e712;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e713 = metallic_4;
    let _e715 = snowCover;
    let _e718 = thin;
    thin = (_e718 * ((1f - _e713) * (1f - _e715)));
    let _e720 = thin;
    translucent = any((_e720 > vec3<f32>(0f, 0f, 0f)));
    let _e723 = shadedBase;
    let _e724 = thin;
    let _e729 = shadedBase;
    shadedBase = (_e729 / max(vec3<f32>(1f, 1f, 1f), (_e723 * (vec3(1f) + _e724))));
    let _e731 = shadedBase;
    let _e732 = thin;
    farBase = (_e731 * _e732);
    let _e735 = unnamed.camera;
    let _e737 = world_1;
    param_253 = (_e735.xyz - _e737);
    let _e739 = n_19;
    param_254 = _e739;
    let _e740 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
    v_12 = _e740;
    let _e742 = unnamed.sun;
    param_255 = _e742.xyz;
    param_256 = vec3<f32>(0f, 0f, 0f);
    let _e744 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
    l_7 = _e744;
    let _e745 = isStrand;
    if _e745 {
        let _e748 = unnamed.drawFiber[3u];
        if (_e748 > 1.5f) {
            let _e750 = strand;
            let _e751 = v_12;
            param_257 = (_e750 + (_e751 * 0.5f));
            let _e754 = strand;
            param_258 = _e754;
            let _e755 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_257), (&param_258));
            local_40 = _e755;
        } else {
            let _e756 = v_12;
            let _e757 = strand;
            let _e758 = v_12;
            let _e759 = strand;
            param_259 = (_e756 - (_e757 * dot(_e758, _e759)));
            let _e763 = n_19;
            param_260 = _e763;
            let _e764 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_259), (&param_260));
            local_40 = _e764;
        }
        let _e765 = local_40;
        n_19 = _e765;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7302_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e769 = unnamed_1.cascadeView[3u];
        phi_7302_ = (_e769 < 0.5f);
    }
    let _e772 = phi_7302_;
    phi_7310_ = _e772;
    if !(_e772) {
        let _e774 = n_19;
        let _e775 = l_7;
        phi_7310_ = (dot(_e774, _e775) > 0f);
    }
    let _e779 = phi_7310_;
    let _e780 = translucent;
    let _e782 = isSoft;
    let _e784 = isStrand;
    let _e785 = (((_e779 || _e780) || _e782) || _e784);
    phi_7322_ = _e785;
    if !(_e785) {
        let _e787 = debugView_u0028_();
        phi_7322_ = (_e787 == 9i);
    }
    let _e790 = phi_7322_;
    if _e790 {
        let _e791 = surfaceNormal_1;
        param_261 = _e791;
        let _e792 = n_19;
        param_262 = _e792;
        let _e793 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_261), (&param_262));
        let _e794 = translucent;
        phi_7337_ = _e794;
        if _e794 {
            let _e795 = n_19;
            let _e796 = l_7;
            phi_7337_ = (dot(_e795, _e796) < 0f);
        }
        let _e800 = phi_7337_;
        if _e800 {
            let _e803 = unnamed.drawThin[3u];
            local_41 = _e803;
        } else {
            local_41 = 0f;
        }
        param_263 = _e793;
        let _e804 = dpdx_5;
        param_264 = _e804;
        let _e805 = dpdy_5;
        param_265 = _e805;
        let _e806 = depthSlope_2;
        param_266 = _e806;
        let _e807 = local_41;
        param_267 = _e807;
        let _e808 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_263), (&param_264), (&param_265), (&param_266), (&param_267));
        shadow_3 = _e808;
        let _e809 = shadow_3;
        if (_e809 > 0f) {
            let _e811 = isStrand;
            if _e811 {
                let _e812 = shadedBase;
                param_268 = _e812;
                let _e813 = roughness_9;
                param_269 = _e813;
                param_270 = 1f;
                let _e814 = strand;
                param_271 = _e814;
                let _e815 = v_12;
                param_272 = _e815;
                let _e816 = l_7;
                param_273 = _e816;
                let _e817 = shadow_3;
                param_274 = _e817;
                let _e818 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_268), (&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274));
                direct_1 = _e818;
            } else {
                let _e819 = isSoft;
                if _e819 {
                    let _e820 = shadedBase;
                    param_275 = _e820;
                    let _e821 = roughness_9;
                    param_276 = _e821;
                    param_277 = 1f;
                    let _e822 = scatter_2;
                    param_278 = _e822;
                    let _e823 = n_19;
                    param_279 = _e823;
                    let _e824 = smoothNormal_1;
                    param_280 = _e824;
                    let _e825 = v_12;
                    param_281 = _e825;
                    let _e826 = l_7;
                    param_282 = _e826;
                    let _e827 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_275), (&param_276), (&param_277), (&param_278), (&param_279), (&param_280), (&param_281), (&param_282));
                    let _e828 = shadow_3;
                    param_283 = _e828;
                    let _e829 = scatter_2;
                    param_284 = _e829;
                    let _e830 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_283), (&param_284));
                    let _e831 = shadow_3;
                    direct_1 = (_e827 * (_e830 / vec3(_e831)));
                } else {
                    let _e835 = shadedBase;
                    param_285 = _e835;
                    let _e836 = metallic_4;
                    param_286 = _e836;
                    let _e837 = roughness_9;
                    param_287 = _e837;
                    param_288 = 1f;
                    let _e838 = n_19;
                    param_289 = _e838;
                    let _e839 = v_12;
                    param_290 = _e839;
                    let _e840 = l_7;
                    param_291 = _e840;
                    let _e841 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291));
                    direct_1 = _e841;
                }
            }
            let _e842 = translucent;
            if _e842 {
                let _e843 = farBase;
                let _e844 = n_19;
                let _e845 = l_7;
                let _e851 = direct_1;
                direct_1 = (_e851 + (_e843 * (0.96f * max(-(dot(_e844, _e845)), 0f))));
            }
            let _e855 = unnamed_1.skyLight[0i];
            let _e857 = shadow_3;
            let _e859 = direct_1;
            direct_1 = (_e859 * (_e855.xyz * _e857));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e864 = unnamed_1.localLights[0i][0u];
    clustered = (_e864 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e866 = clustered;
    if _e866 {
        let _e869 = unnamed_1.localLights[1i];
        grid_3 = _e869;
        let _e872 = unnamed_1.localLights[2i];
        slices = _e872;
        let _e873 = screenPosition;
        let _e876 = screenPosition[2u];
        ndc_6 = (_e873.xy / vec2(_e876));
        let _e879 = ndc_6;
        let _e883 = grid_3;
        let _e887 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e879 * 0.5f) + vec2(0.5f)) * _e883.xy)), vec2<f32>(0f, 0f), (_e887.xy - vec2(1f))));
        let _e893 = world_1;
        let _e895 = unnamed.camera;
        range_3 = length((_e893 - _e895.xyz));
        let _e899 = range_3;
        let _e901 = slices[0u];
        if (_e899 <= _e901) {
            local_42 = 0i;
        } else {
            let _e903 = range_3;
            let _e905 = slices[0u];
            let _e909 = slices[1u];
            local_42 = i32(floor((log((_e903 / _e905)) * _e909)));
        }
        let _e913 = local_42;
        slice = _e913;
        let _e914 = slice;
        let _e916 = grid_3[2u];
        if (_e914 < i32(_e916)) {
            let _e919 = slice;
            let _e921 = grid_3[1u];
            let _e925 = tile_3[1u];
            let _e928 = grid_3[0u];
            let _e932 = tile_3[0u];
            cluster = ((((_e919 * i32(_e921)) + _e925) * i32(_e928)) + _e932);
            let _e935 = grid_3[3u];
            let _e937 = cluster;
            param_292 = (i32(_e935) + (_e937 / 2i));
            let _e940 = lightTexel_u0028_i1_u003b((&param_292));
            ranges = _e940;
            let _e941 = cluster;
            if ((_e941 & 1i) == 0i) {
                let _e944 = ranges;
                local_43 = _e944.xy;
            } else {
                let _e946 = ranges;
                local_43 = _e946.zw;
            }
            let _e948 = local_43;
            entry_1 = _e948;
            let _e950 = entry_1[0u];
            first_2 = i32(_e950);
            let _e953 = entry_1[1u];
            count_5 = i32(_e953);
        }
    }
    k_3 = 0i;
    loop {
        let _e955 = k_3;
        let _e956 = count_5;
        if (_e955 < _e956) {
            let _e958 = first_2;
            let _e959 = k_3;
            item = (_e958 + _e959);
            let _e964 = unnamed_1.localLights[2i][2u];
            let _e966 = item;
            param_293 = (i32(_e964) + (_e966 / 4i));
            let _e969 = lightTexel_u0028_i1_u003b((&param_293));
            let _e970 = item;
            let _e971 = (_e970 & 3i);
            i_7 = i32(select(select(select(_e969[0i], _e969[1i], (1i == _e971)), _e969[2i], (2i == _e971)), _e969[3i], (3i == _e971)));
            let _e987 = i_7;
            offset_14 = (4i * _e987);
            let _e989 = offset_14;
            param_294 = _e989;
            let _e990 = lightTexel_u0028_i1_u003b((&param_294));
            source = _e990;
            let _e991 = offset_14;
            param_295 = (_e991 + 1i);
            let _e993 = lightTexel_u0028_i1_u003b((&param_295));
            intensity_1 = _e993;
            let _e994 = intensity_1;
            if !(any((_e994.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e999 = source;
            let _e1001 = world_1;
            delta_1 = (_e999.xyz - _e1001);
            let _e1003 = delta_1;
            let _e1004 = delta_1;
            d2_ = dot(_e1003, _e1004);
            let _e1007 = source[3u];
            let _e1009 = source[3u];
            r2_ = (_e1007 * _e1009);
            let _e1011 = d2_;
            let _e1013 = d2_;
            let _e1014 = r2_;
            if ((_e1011 <= 0.00000000000000000001f) || (_e1013 >= _e1014)) {
                continue;
            }
            let _e1017 = delta_1;
            let _e1018 = d2_;
            toward = (_e1017 * inverseSqrt(_e1018));
            let _e1021 = n_19;
            let _e1022 = toward;
            let _e1025 = translucent;
            let _e1028 = isSoft;
            let _e1031 = isStrand;
            if ((((dot(_e1021, _e1022) <= 0f) && !(_e1025)) && !(_e1028)) && !(_e1031)) {
                continue;
            }
            let _e1034 = d2_;
            let _e1035 = r2_;
            ratio = (_e1034 / _e1035);
            let _e1037 = ratio;
            let _e1038 = ratio;
            cutoff = max(0f, (1f - (_e1037 * _e1038)));
            let _e1042 = cutoff;
            let _e1043 = cutoff;
            let _e1045 = d2_;
            attenuation = ((_e1042 * _e1043) / max(_e1045, 0.0001f));
            let _e1049 = intensity_1[3u];
            spot_1 = (_e1049 > 0.5f);
            let _e1051 = offset_14;
            param_296 = (_e1051 + 2i);
            let _e1053 = lightTexel_u0028_i1_u003b((&param_296));
            cone = _e1053;
            let _e1054 = offset_14;
            param_297 = (_e1054 + 3i);
            let _e1056 = lightTexel_u0028_i1_u003b((&param_297));
            settings_1 = _e1056;
            let _e1057 = spot_1;
            if _e1057 {
                let _e1058 = cone;
                let _e1060 = toward;
                angle = dot(_e1058.xyz, -(_e1060));
                let _e1063 = angle;
                let _e1065 = cone[3u];
                if (_e1063 <= _e1065) {
                    continue;
                }
                let _e1068 = settings_1[0u];
                let _e1070 = cone[3u];
                if (_e1068 > _e1070) {
                    let _e1073 = cone[3u];
                    let _e1075 = settings_1[0u];
                    let _e1076 = angle;
                    let _e1078 = attenuation;
                    attenuation = (_e1078 * smoothstep(_e1073, _e1075, _e1076));
                }
            }
            seen_1 = 1f;
            let _e1081 = settings_1[1u];
            if (_e1081 > 0.5f) {
                let _e1083 = d2_;
                let _e1086 = settings_1[1u];
                param_298 = _e1086;
                let _e1087 = spot_1;
                param_299 = _e1087;
                let _e1088 = source;
                param_300 = _e1088.xyz;
                let _e1090 = toward;
                param_301 = _e1090;
                param_302 = sqrt(_e1083);
                let _e1092 = cone[3u];
                param_303 = _e1092;
                let _e1093 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                seen_1 = _e1093;
            }
            let _e1094 = seen_1;
            let _e1095 = attenuation;
            attenuation = (_e1095 * _e1094);
            let _e1097 = isStrand;
            if _e1097 {
                let _e1098 = shadedBase;
                param_304 = _e1098;
                let _e1099 = roughness_9;
                param_305 = _e1099;
                let _e1101 = settings_1[3u];
                param_306 = _e1101;
                let _e1102 = strand;
                param_307 = _e1102;
                let _e1103 = v_12;
                param_308 = _e1103;
                let _e1104 = toward;
                param_309 = _e1104;
                let _e1105 = seen_1;
                param_310 = _e1105;
                let _e1106 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310));
                reflected = _e1106;
            } else {
                let _e1107 = isSoft;
                if _e1107 {
                    let _e1108 = shadedBase;
                    param_311 = _e1108;
                    let _e1109 = roughness_9;
                    param_312 = _e1109;
                    let _e1111 = settings_1[3u];
                    param_313 = _e1111;
                    let _e1112 = scatter_2;
                    param_314 = _e1112;
                    let _e1113 = n_19;
                    param_315 = _e1113;
                    let _e1114 = smoothNormal_1;
                    param_316 = _e1114;
                    let _e1115 = v_12;
                    param_317 = _e1115;
                    let _e1116 = toward;
                    param_318 = _e1116;
                    let _e1117 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316), (&param_317), (&param_318));
                    let _e1118 = seen_1;
                    param_319 = _e1118;
                    let _e1119 = scatter_2;
                    param_320 = _e1119;
                    let _e1120 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_319), (&param_320));
                    let _e1121 = seen_1;
                    reflected = (_e1117 * (_e1120 / vec3(max(_e1121, 0.00001f))));
                } else {
                    let _e1126 = shadedBase;
                    param_321 = _e1126;
                    let _e1127 = metallic_4;
                    param_322 = _e1127;
                    let _e1128 = roughness_9;
                    param_323 = _e1128;
                    let _e1130 = settings_1[3u];
                    param_324 = _e1130;
                    let _e1131 = n_19;
                    param_325 = _e1131;
                    let _e1132 = v_12;
                    param_326 = _e1132;
                    let _e1133 = toward;
                    param_327 = _e1133;
                    let _e1134 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327));
                    reflected = _e1134;
                }
            }
            let _e1135 = translucent;
            if _e1135 {
                let _e1136 = farBase;
                let _e1137 = n_19;
                let _e1138 = toward;
                let _e1144 = reflected;
                reflected = (_e1144 + (_e1136 * (0.96f * max(-(dot(_e1137, _e1138)), 0f))));
            }
            let _e1146 = reflected;
            let _e1147 = intensity_1;
            let _e1150 = attenuation;
            let _e1153 = direct_1;
            direct_1 = (_e1153 + ((_e1146 * _e1147.xyz) * (_e1150 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1155 = k_3;
            k_3 = (_e1155 + 1i);
        }
    }
    let _e1157 = isStrand;
    if _e1157 {
        let _e1158 = roughness_9;
        local_44 = max(_e1158, 0.8f);
    } else {
        let _e1160 = roughness_9;
        local_44 = _e1160;
    }
    let _e1161 = shadedBase;
    param_328 = _e1161;
    let _e1162 = metallic_4;
    param_329 = _e1162;
    let _e1163 = local_44;
    param_330 = _e1163;
    let _e1164 = ao_3;
    param_331 = _e1164;
    let _e1165 = n_19;
    param_332 = _e1165;
    let _e1166 = v_12;
    param_333 = _e1166;
    let _e1167 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334));
    let _e1168 = param_334;
    reflection_2 = _e1168;
    ambient_1 = _e1167;
    let _e1169 = translucent;
    if _e1169 {
        let _e1170 = n_19;
        let _e1172 = farBase;
        param_335 = _e1172;
        param_336 = 0f;
        param_337 = 1f;
        let _e1173 = ao_3;
        param_338 = _e1173;
        param_339 = -(_e1170);
        let _e1174 = v_12;
        param_340 = _e1174;
        let _e1175 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
        let _e1176 = param_341;
        mirrored = _e1176;
        behind_1 = _e1175;
        let _e1177 = behind_1;
        let _e1178 = mirrored;
        let _e1180 = ambient_1;
        ambient_1 = (_e1180 + (_e1177 - _e1178));
    }
    let _e1182 = shadedBase;
    param_342 = _e1182;
    let _e1183 = metallic_4;
    param_343 = _e1183;
    let _e1184 = ao_3;
    param_344 = _e1184;
    let _e1185 = n_19;
    param_345 = _e1185;
    let _e1186 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_342), (&param_343), (&param_344), (&param_345));
    flash_1 = _e1186;
    let _e1187 = debugView_u0028_();
    view_1 = _e1187;
    let _e1188 = view_1;
    if (_e1188 != 0i) {
        let _e1190 = direct_1;
        let _e1191 = flash_1;
        let _e1195 = unnamed.sun[3u];
        let _e1197 = ambient_1;
        let _e1198 = reflection_2;
        let _e1202 = unnamed.sun[3u];
        let _e1204 = reflection_2;
        let _e1207 = unnamed.sun[3u];
        let _e1209 = view_1;
        param_346 = _e1209;
        let _e1210 = base_8;
        param_347 = _e1210.xyz;
        let _e1212 = n_19;
        param_348 = _e1212;
        let _e1213 = roughness_9;
        param_349 = _e1213;
        param_350 = ((_e1190 + _e1191) * _e1195);
        param_351 = ((_e1197 - _e1198) * _e1202);
        param_352 = (_e1204 * _e1207);
        let _e1214 = shadow_3;
        param_353 = _e1214;
        let _e1215 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
        return _e1215;
    }
    let _e1216 = flash_1;
    let _e1217 = ambient_1;
    ambient_1 = (_e1217 + _e1216);
    let _e1219 = direct_1;
    let _e1220 = ambient_1;
    let _e1222 = emission;
    param_354 = ((_e1219 + _e1220) + _e1222);
    let _e1224 = applyHaze_u0028_vf3_u003b((&param_354));
    let _e1227 = unnamed.sun[3u];
    radiance = (_e1224 * _e1227);
    let _e1229 = transmittedFraction;
    if (_e1229 > 0f) {
        let _e1231 = n_19;
        let _e1232 = v_12;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1231, _e1232), 0f, 1f)), 5f)));
        let _e1239 = n_19;
        param_355 = _e1239;
        let _e1240 = v_12;
        param_356 = _e1240;
        let _e1241 = roughness_9;
        param_357 = _e1241;
        let _e1242 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_355), (&param_356), (&param_357));
        let _e1243 = base_8;
        let _e1246 = transmittedFraction;
        let _e1247 = fresnelLoss;
        let _e1251 = radiance;
        radiance = (_e1251 + ((_e1242 * _e1243.xyz) * (_e1246 * (1f - _e1247))));
    }
    let _e1254 = surfaceMode[1u];
    if (_e1254 > 0.5f) {
        let _e1256 = radiance;
        let _e1259 = clamp(_e1256, vec3(0f), vec3(65504f));
        let _e1261 = base_8[3u];
        return vec4<f32>(_e1259.x, _e1259.y, _e1259.z, _e1261);
    }
    let _e1266 = radiance;
    param_358 = _e1266;
    let _e1267 = linearToSrgb_u0028_vf3_u003b((&param_358));
    let _e1269 = base_8[3u];
    return vec4<f32>(_e1267.x, _e1267.y, _e1267.z, _e1269);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e302 = gl_FragCoord_1;
    let _e305 = unnamed.pixelToNdc;
    let _e309 = unnamed.pixelToNdc;
    let _e311 = ((_e302.xy * _e305.xy) + _e309.zw);
    let _e314 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e311.x, _e311.y, 1f, _e314);
    let _e319 = unnamed.drawMaterial;
    let _e320 = _e319.xy;
    let _e322 = unnamed.drawTransmission;
    let _e323 = _e322.yz;
    surfaceMode = vec4<f32>(_e320.x, _e320.y, _e323.x, _e323.y);
    let _e330 = unnamed.drawFactors;
    let _e331 = _e330.xyz;
    let _e334 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e331.x, _e331.y, _e331.z, _e334);
    let _e339 = physicalColor_u0028_();
    pixel = _e339;
    let _e340 = debugView_u0028_();
    if (_e340 == 0i) {
        let _e342 = softEdge_u0028_();
        let _e344 = pixel[3u];
        pixel[3u] = (_e344 * _e342);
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
