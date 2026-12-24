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

    let _e325 = screenPosition[3u];
    reach = _e325;
    let _e326 = reach;
    if (_e326 <= 0f) {
        return 1f;
    }
    let _e328 = screenPosition;
    let _e331 = screenPosition[2u];
    ndc = (_e328.xy / vec2(_e331));
    let _e334 = ndc;
    uv = ((_e334 * 0.5f) + vec2(0.5f));
    let _e339 = uv[1u];
    uv[1u] = (1f - _e339);
    let _e342 = uv;
    let _e343 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e342, 0f);
    d = _e343.x;
    let _e345 = d;
    if (_e345 <= 0f) {
        return 1f;
    }
    let _e348 = unnamed_1.cameraInverse;
    let _e349 = ndc;
    let _e350 = d;
    hit = (_e348 * vec4<f32>(_e349.x, _e349.y, _e350, 1f));
    let _e356 = hit[3u];
    let _e357 = hit;
    let _e360 = (_e357.xyz / vec3(_e356));
    hit[0u] = _e360.x;
    hit[1u] = _e360.y;
    hit[2u] = _e360.z;
    let _e367 = hit;
    let _e369 = world_1;
    behind = (_e367.xyz - _e369);
    let _e371 = behind;
    let _e372 = world_1;
    let _e374 = unnamed.camera;
    if (dot(_e371, (_e372 - _e374.xyz)) > 0f) {
        let _e379 = behind;
        local = length(_e379);
    } else {
        local = 0f;
    }
    let _e381 = local;
    gap = _e381;
    let _e382 = reach;
    let _e383 = gap;
    return smoothstep(0f, _e382, _e383);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e317 = mapRegion_1[3u];
    return ((i32(_e317) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e317 = (*c);
    (*c) = clamp(_e317, vec3(0f), vec3(1f));
    let _e321 = (*c);
    let _e326 = (*c);
    let _e328 = (*c);
    return select(((pow(_e321, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e326 * 12.92f), (_e328 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e317 = (*c_1);
    let _e323 = (*c_1);
    let _e326 = (*c_1);
    return select(pow(((_e317 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e323 / vec3(12.92f)), (_e326 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_8100_: bool;

    let _e331 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e331));
    let _e334 = gl_FragCoord_1;
    let _e336 = size;
    uv_1 = (_e334.xy / _e336);
    let _e339 = surfaceMode[3u];
    if (_e339 > 0f) {
        let _e341 = (*v);
        let _e343 = (*n);
        let _e345 = surfaceMode[2u];
        ray = refract(-(_e341), _e343, (1f / max(_e345, 1f)));
        let _e350 = unnamed_1.cameraViewProjection;
        let _e351 = world_1;
        entry = (_e350 * vec4<f32>(_e351.x, _e351.y, _e351.z, 1f));
        let _e358 = unnamed_1.cameraViewProjection;
        let _e359 = world_1;
        let _e360 = ray;
        let _e362 = surfaceMode[3u];
        let _e364 = (_e359 + (_e360 * _e362));
        exitClip = (_e358 * vec4<f32>(_e364.x, _e364.y, _e364.z, 1f));
        let _e371 = entry[3u];
        let _e372 = (_e371 > 0f);
        phi_8100_ = _e372;
        if _e372 {
            let _e374 = exitClip[3u];
            phi_8100_ = (_e374 > 0f);
        }
        let _e377 = phi_8100_;
        if _e377 {
            let _e378 = exitClip;
            let _e381 = exitClip[3u];
            let _e384 = entry;
            let _e387 = entry[3u];
            screenShift = (((_e378.xy / vec2(_e381)) - (_e384.xy / vec2(_e387))) * 0.5f);
            let _e393 = screenShift[1u];
            screenShift[1u] = -(_e393);
            let _e396 = screenShift;
            let _e397 = uv_1;
            uv_1 = (_e397 + _e396);
        }
    }
    let _e399 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e399));
    let _e404 = uv_1;
    let _e405 = size;
    let _e408 = limit;
    let _e410 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e404, (vec2(0.5f) / _e405), _e408));
    c_2 = _e410.xyz;
    let _e412 = (*roughness);
    let _e413 = (*roughness);
    let _e417 = size[1u];
    blurTexels = (((_e412 * _e413) * 0.02f) * _e417);
    let _e419 = blurTexels;
    if (_e419 >= 1f) {
        let _e421 = blurTexels;
        let _e422 = size;
        step_ = (vec2(_e421) / _e422);
        let _e425 = uv_1;
        let _e427 = step_[0u];
        let _e429 = step_[1u];
        let _e432 = size;
        let _e435 = limit;
        let _e437 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e425 + vec2<f32>(_e427, _e429)), (vec2(0.5f) / _e432), _e435));
        let _e439 = c_2;
        c_2 = (_e439 + _e437.xyz);
        let _e441 = uv_1;
        let _e443 = step_[0u];
        let _e446 = step_[1u];
        let _e449 = size;
        let _e452 = limit;
        let _e454 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e441 + vec2<f32>(-(_e443), _e446)), (vec2(0.5f) / _e449), _e452));
        let _e456 = c_2;
        c_2 = (_e456 + _e454.xyz);
        let _e458 = uv_1;
        let _e460 = step_[0u];
        let _e462 = step_[1u];
        let _e466 = size;
        let _e469 = limit;
        let _e471 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e458 + vec2<f32>(_e460, -(_e462))), (vec2(0.5f) / _e466), _e469));
        let _e473 = c_2;
        c_2 = (_e473 + _e471.xyz);
        let _e475 = uv_1;
        let _e476 = step_;
        let _e478 = size;
        let _e481 = limit;
        let _e483 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e475 - _e476), (vec2(0.5f) / _e478), _e481));
        let _e485 = c_2;
        c_2 = (_e485 + _e483.xyz);
        let _e487 = c_2;
        c_2 = (_e487 * 0.2f);
    }
    let _e490 = surfaceMode[1u];
    if (_e490 > 0.5f) {
        let _e492 = c_2;
        local_1 = _e492;
    } else {
        let _e493 = c_2;
        param = _e493;
        let _e494 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e494;
    }
    let _e495 = local_1;
    return _e495;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e319 = unnamed_1.hazeColors[1i];
    let _e321 = (*light);
    let _e324 = (*light);
    return (_e319.xyz * ((0.42f * pow(_e321, 38f)) + (0.29f * pow(_e324, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e320 = unnamed.sun;
    let _e323 = unnamed.sun;
    if (dot(_e320.xyz, _e323.xyz) > 0.00000000000000000001f) {
        let _e327 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e327, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e331 = local_2;
    away = _e331;
    let _e333 = unnamed.fog;
    let _e337 = unnamed_1.hazeColors[0i];
    let _e339 = away;
    return mix(_e333.xyz, _e337.xyz, vec3(_e339));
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

    let _e327 = unnamed.fog[3u];
    if (_e327 <= 0f) {
        let _e329 = (*c_3);
        return _e329;
    }
    let _e330 = world_1;
    let _e332 = unnamed.camera;
    path = (_e330 - _e332.xyz);
    let _e335 = path;
    dist = length(_e335);
    let _e337 = path;
    let _e338 = dist;
    let _e343 = unnamed.sun;
    light_2 = max(0f, dot((_e337 / vec3(max(_e338, 0.001f))), _e343.xyz));
    let _e349 = unnamed.fog[3u];
    let _e351 = dist;
    let _e356 = world_1[1u];
    air = (1f - exp(((-(_e349) * max(0f, (_e351 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e356 * 0.05f)), 0f, 1f))))));
    let _e365 = light_2;
    param_1 = _e365;
    let _e366 = hazeColor_u0028_f1_u003b((&param_1));
    let _e367 = light_2;
    param_2 = _e367;
    let _e368 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e366 + _e368);
    let _e370 = (*c_3);
    let _e371 = airColor;
    param_3 = _e371;
    let _e372 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e373 = air;
    return mix(_e370, _e372, vec3(_e373));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e320 = unnamed_1.bakedLight[0i];
    let _e323 = (*x);
    let _e324 = (*y);
    let _e327 = textureLoad(environmentMapTexture, (vec2<i32>(_e320.xy) + vec2<i32>(_e323, _e324)), 0i);
    return _e327;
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
    var phi_5065_: bool;
    var phi_5072_: bool;

    let _e339 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e339.xyz);
    phi_5065_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e346 = unnamed_1.bakedLight[0i][2u];
        phi_5065_ = (_e346 < 0.5f);
    }
    let _e349 = phi_5065_;
    phi_5072_ = _e349;
    if !(_e349) {
        let _e352 = count[0u];
        phi_5072_ = (_e352 < 1i);
    }
    let _e355 = phi_5072_;
    if _e355 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e356 = world_1;
    let _e359 = unnamed_1.bakedLight[1i];
    let _e364 = unnamed_1.bakedLight[2i];
    cell = ((_e356 - _e359.xyz) / _e364.xyz);
    let _e367 = count;
    last = vec3<f32>((_e367 - vec3(1i)));
    let _e371 = cell;
    let _e373 = cell;
    let _e374 = last;
    beyond = max(-(_e371), (_e373 - _e374));
    let _e378 = beyond[0u];
    let _e380 = beyond[1u];
    let _e382 = beyond[2u];
    if (max(_e378, max(_e380, _e382)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e386 = cell;
    let _e390 = last;
    at = vec3<i32>(clamp(floor((_e386 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e390));
    let _e396 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e396) / 8i);
    let _e400 = at[2u];
    let _e402 = count[1u];
    let _e405 = at[1u];
    let _e408 = count[0u];
    let _e411 = at[0u];
    index = ((((_e400 * _e402) + _e405) * _e408) + _e411);
    let _e413 = index;
    let _e414 = columns;
    x_1 = ((_e413 - (i32(floor((f32(_e413) / f32(_e414)))) * _e414)) * 8i);
    let _e426 = unnamed_1.bakedLight[1i][3u];
    let _e428 = index;
    let _e429 = columns;
    y_1 = (i32(_e426) + ((_e428 / _e429) * 9i));
    let _e433 = x_1;
    param_4 = (_e433 + 3i);
    let _e435 = y_1;
    param_5 = _e435;
    let _e436 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e436.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e439 = (*n_1);
    across = vec4<f32>(1f, _e439.x, _e439.y, _e439.z);
    let _e444 = x_1;
    param_6 = _e444;
    let _e445 = y_1;
    param_7 = _e445;
    let _e446 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e447 = across;
    let _e449 = x_1;
    param_8 = (_e449 + 1i);
    let _e451 = y_1;
    param_9 = _e451;
    let _e452 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e453 = across;
    let _e455 = x_1;
    param_10 = (_e455 + 2i);
    let _e457 = y_1;
    param_11 = _e457;
    let _e458 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e459 = across;
    light_3 = vec3<f32>(dot(_e446, _e447), dot(_e452, _e453), dot(_e458, _e459));
    let _e462 = light_3;
    let _e466 = unnamed_1.skyLight[1i];
    let _e471 = unnamed.sun[3u];
    param_12 = ((max(_e462, vec3<f32>(0f, 0f, 0f)) * _e466.xyz) * _e471);
    let _e473 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e473;
}

fn debugDraw_u0028_() -> i32 {
    let _e317 = mapRegion_1[3u];
    return (i32(_e317) >> u32(10i));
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
    let _e331 = (*view);
    if (_e331 == 1i) {
        let _e333 = (*base);
        param_13 = _e333;
        let _e334 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e334;
    } else {
        let _e335 = (*view);
        if (_e335 == 2i) {
            let _e337 = (*n_2);
            c_4 = clamp(((_e337 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e344 = (*view);
            if (_e344 == 3i) {
                let _e346 = (*roughness_1);
                c_4 = vec3(_e346);
            } else {
                let _e348 = (*view);
                if (_e348 == 4i) {
                    let _e350 = world_1;
                    let _e352 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e350, _e352.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e361 = (*view);
                    if (_e361 == 5i) {
                        let _e363 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e363 + 1i)) * 10368889u) & 16777215u);
                        let _e368 = id;
                        let _e372 = id;
                        let _e377 = id;
                        c_4 = (vec3<f32>(f32((_e368 >> u32(16i))), f32(((_e372 >> u32(8i)) & 255u)), f32((_e377 & 255u))) / vec3(255f));
                    } else {
                        let _e383 = (*view);
                        if (_e383 == 6i) {
                            let _e385 = (*direct);
                            param_14 = _e385;
                            let _e386 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e386;
                        } else {
                            let _e387 = (*view);
                            if (_e387 == 7i) {
                                let _e389 = (*indirect);
                                param_15 = _e389;
                                let _e390 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e390;
                            } else {
                                let _e391 = (*view);
                                if (_e391 == 8i) {
                                    let _e393 = (*reflection);
                                    param_16 = _e393;
                                    let _e394 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e394;
                                } else {
                                    let _e395 = (*view);
                                    if (_e395 == 9i) {
                                        let _e397 = (*shadow);
                                        c_4 = vec3(_e397);
                                    } else {
                                        let _e399 = (*view);
                                        if (_e399 == 12i) {
                                            let _e401 = (*n_2);
                                            param_17 = _e401;
                                            let _e402 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e402;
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
    let _e403 = c_4;
    return vec4<f32>(_e403.x, _e403.y, _e403.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e322 = unnamed_1.rainMap[2i][1u];
    side = i32(_e322);
    let _e324 = side;
    let _e326 = (*at_1);
    (*at_1) = (_e326 & vec2((_e324 - 1i)));
    let _e329 = (*layer);
    let _e330 = side;
    let _e336 = (*at_1)[0u];
    let _e341 = (*at_1)[1u];
    let _e343 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e329 * (_e330 >> u32(2i)))) + (_e336 >> u32(2i))), _e341), 0i);
    let _e345 = (*at_1)[0u];
    let _e346 = (_e345 & 3i);
    return select(select(select(_e343[0i], _e343[1i], (1i == _e346)), _e343[2i], (2i == _e346)), _e343[3i], (3i == _e346));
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
    var phi_3303_: bool;

    let _e337 = (*layer_1);
    if (_e337 == 0i) {
        let _e342 = unnamed_1.rainMap[2i][2u];
        local_3 = _e342;
    } else {
        let _e346 = unnamed_1.rainMap[2i][3u];
        local_3 = _e346;
    }
    let _e347 = local_3;
    if (_e347 < 0.5f) {
        return 0f;
    }
    let _e349 = (*layer_1);
    let _e352 = unnamed_1.rainMap[_e349];
    window = _e352;
    let _e353 = (*p);
    let _e355 = window;
    let _e358 = (*p)[1u];
    let _e364 = unnamed_1.rainMap[2i][0u];
    let _e367 = (*n_3);
    at_2 = ((((_e353.xz + (_e355.zw * _e358)) / vec2(_e364)) + (_e367.xz * 1.5f)) - vec2(0.5f));
    let _e374 = (*p)[1u];
    let _e378 = unnamed_1.rainMap[2i][0u];
    let _e381 = (*n_3)[1u];
    height = (_e374 + ((1.5f * _e378) * _e381));
    let _e384 = at_2;
    first = floor(_e384);
    let _e386 = first;
    let _e387 = window;
    inside = (_e386 - _e387.xy);
    let _e390 = inside;
    let _e392 = any((_e390 < vec2<f32>(0f, 0f)));
    phi_3303_ = _e392;
    if !(_e392) {
        let _e394 = inside;
        let _e398 = unnamed_1.rainMap[2i][1u];
        phi_3303_ = any((_e394 >= vec2((_e398 - 1f))));
    }
    let _e404 = phi_3303_;
    if _e404 {
        return 0f;
    }
    let _e405 = first;
    texel = vec2<i32>(_e405);
    let _e407 = at_2;
    let _e408 = first;
    f = (_e407 - _e408);
    let _e410 = texel;
    param_18 = _e410;
    let _e411 = (*layer_1);
    param_19 = _e411;
    let _e412 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e413 = texel;
    param_20 = (_e413 + vec2<i32>(1i, 0i));
    let _e415 = (*layer_1);
    param_21 = _e415;
    let _e416 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e417 = texel;
    param_22 = (_e417 + vec2<i32>(0i, 1i));
    let _e419 = (*layer_1);
    param_23 = _e419;
    let _e420 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e421 = texel;
    param_24 = (_e421 + vec2<i32>(1i, 1i));
    let _e423 = (*layer_1);
    param_25 = _e423;
    let _e424 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e412, _e416, _e420, _e424);
    let _e426 = above;
    let _e427 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e426 > vec4(_e427)));
    let _e432 = covered[0u];
    let _e434 = covered[1u];
    let _e436 = f[0u];
    let _e439 = covered[2u];
    let _e441 = covered[3u];
    let _e443 = f[0u];
    let _e446 = f[1u];
    return mix(mix(_e432, _e434, _e436), mix(_e439, _e441, _e443), _e446);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e320 = (*v_1);
    let _e321 = (*v_1);
    length2_ = dot(_e320, _e321);
    let _e323 = length2_;
    if (_e323 > 0.00000000000000000001f) {
        let _e325 = (*v_1);
        let _e326 = length2_;
        local_4 = (_e325 * inverseSqrt(_e326));
    } else {
        let _e329 = (*fallback);
        local_4 = _e329;
    }
    let _e330 = local_4;
    return _e330;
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

    let _e330 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e330);
    let _e334 = unnamed_1.weatherData[2i];
    let _e339 = unnamed_1.weatherData[3i][3u];
    slant = (_e334.xy / vec2(max(_e339, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e343 = i;
        if (_e343 < 8i) {
            let _e345 = i;
            let _e346 = count_1;
            if (_e345 >= _e346) {
                break;
            }
            let _e348 = i;
            let _e353 = unnamed_1.weatherData[(4i + (2i * _e348))];
            lo = _e353.xyz;
            let _e355 = i;
            let _e360 = unnamed_1.weatherData[(5i + (2i * _e355))];
            hi = _e360.xyz;
            let _e363 = lo[1u];
            let _e365 = (*p_1)[1u];
            h = (_e363 - _e365);
            let _e367 = h;
            if (_e367 < 0f) {
                continue;
            }
            let _e369 = (*p_1);
            let _e371 = slant;
            let _e372 = h;
            q = (_e369.xz - (_e371 * _e372));
            let _e376 = q[0u];
            let _e378 = lo[0u];
            let _e381 = hi[0u];
            let _e383 = q[0u];
            let _e387 = q[1u];
            let _e389 = lo[2u];
            let _e392 = hi[2u];
            let _e394 = q[1u];
            inside_1 = min(min((_e376 - _e378), (_e381 - _e383)), min((_e387 - _e389), (_e392 - _e394)));
            let _e398 = h;
            edge = (0.08f + (0.03f * _e398));
            let _e401 = cover;
            let _e402 = edge;
            let _e404 = edge;
            let _e405 = inside_1;
            cover = max(_e401, smoothstep(-(_e402), _e404, _e405));
            continue;
        } else {
            break;
        }
        continuing {
            let _e408 = i;
            i = (_e408 + 1i);
        }
    }
    let _e410 = cover;
    return _e410;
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

    let _e332 = unnamed_1.weatherData[1i][2u];
    flash = _e332;
    let _e333 = flash;
    if (NO_WEATHER || (_e333 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e336 = world_1;
    param_26 = _e336;
    let _e337 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e338 = surfaceNormal_1;
    param_27 = _e338;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e339 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e340 = world_1;
    param_29 = _e340;
    param_30 = _e339;
    param_31 = 0i;
    let _e341 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e337, _e341);
    let _e343 = cover_1;
    open = (1f - (0.75f * _e343));
    let _e346 = flash;
    let _e347 = open;
    let _e351 = unnamed_1.weatherData[3i];
    let _e354 = (*base_1);
    let _e356 = (*metallic);
    let _e359 = (*ao);
    let _e362 = (*n_4)[1u];
    return (((((_e351.xyz * (_e346 * _e347)) * _e354) * (1f - _e356)) * _e359) * (0.35f + (0.65f * max(_e362, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e318 = (*uv_2);
    let _e319 = (*pitch);
    let _e324 = (*pitch);
    return ((vec2(1f) + (_e318 * (_e319 - 2f))) / vec2(_e324));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4122_: bool;

    let _e318 = (*ray_1);
    a = abs(_e318);
    let _e321 = a[0u];
    let _e323 = a[1u];
    let _e324 = (_e321 >= _e323);
    phi_4122_ = _e324;
    if _e324 {
        let _e326 = a[0u];
        let _e328 = a[2u];
        phi_4122_ = (_e326 >= _e328);
    }
    let _e331 = phi_4122_;
    if _e331 {
        let _e333 = (*ray_1)[0u];
        return select(1i, 0i, (_e333 >= 0f));
    }
    let _e337 = a[1u];
    let _e339 = a[2u];
    if (_e337 >= _e339) {
        let _e342 = (*ray_1)[1u];
        return select(3i, 2i, (_e342 >= 0f));
    }
    let _e346 = (*ray_1)[2u];
    return select(5i, 4i, (_e346 >= 0f));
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

    let _e326 = (*d_1);
    param_32 = _e326;
    let _e327 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e327;
    let _e328 = face;
    if (_e328 < 2i) {
        let _e330 = face;
        if (_e330 == 0i) {
            let _e333 = (*d_1)[2u];
            local_5 = -(_e333);
        } else {
            let _e336 = (*d_1)[2u];
            local_5 = _e336;
        }
        let _e337 = local_5;
        let _e339 = (*d_1)[1u];
        let _e343 = (*d_1)[0u];
        st = (vec2<f32>(_e337, -(_e339)) / vec2(abs(_e343)));
    } else {
        let _e347 = face;
        if (_e347 < 4i) {
            let _e350 = (*d_1)[0u];
            let _e351 = face;
            if (_e351 == 2i) {
                let _e354 = (*d_1)[2u];
                local_6 = _e354;
            } else {
                let _e356 = (*d_1)[2u];
                local_6 = -(_e356);
            }
            let _e358 = local_6;
            let _e361 = (*d_1)[1u];
            st = (vec2<f32>(_e350, _e358) / vec2(abs(_e361)));
        } else {
            let _e365 = face;
            if (_e365 == 4i) {
                let _e368 = (*d_1)[0u];
                local_7 = _e368;
            } else {
                let _e370 = (*d_1)[0u];
                local_7 = -(_e370);
            }
            let _e372 = local_7;
            let _e374 = (*d_1)[1u];
            let _e378 = (*d_1)[2u];
            st = (vec2<f32>(_e372, -(_e374)) / vec2(abs(_e378)));
        }
    }
    let _e382 = face;
    let _e385 = st;
    param_33 = ((_e385 * 0.5f) + vec2(0.5f));
    let _e389 = (*pitch_1);
    param_34 = _e389;
    let _e390 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e382), 0f) + _e390);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e325 = unnamed_1.localLights[0i][2u];
    c_5 = _e325;
    let _e329 = unnamed_1.localLights[0i][3u];
    s = _e329;
    let _e330 = c_5;
    let _e332 = (*direction)[0u];
    let _e334 = s;
    let _e336 = (*direction)[2u];
    let _e340 = (*direction)[1u];
    let _e341 = s;
    let _e343 = (*direction)[0u];
    let _e345 = c_5;
    let _e347 = (*direction)[2u];
    param_35 = vec3<f32>(((_e330 * _e332) - (_e334 * _e336)), _e340, ((_e341 * _e343) + (_e345 * _e347)));
    let _e351 = (*pitch_2);
    param_36 = _e351;
    let _e352 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e352;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e319 = (*face_1);
    let _e320 = (*layer_2);
    let _e325 = (*grid);
    let _e327 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e319 + vec2<f32>(0f, (6f + (8f * _e320)))) / _e325), 0f);
    return _e327.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e323 = (*roughness_2);
    row = (_e323 * 5f);
    let _e325 = (*face_2);
    let _e326 = row;
    let _e328 = (*layer_3);
    lo_1 = (_e325 + vec2<f32>(0f, (floor(_e326) + (8f * _e328))));
    let _e333 = (*face_2);
    let _e334 = row;
    let _e336 = (*layer_3);
    hi_1 = (_e333 + vec2<f32>(0f, (ceil(_e334) + (8f * _e336))));
    let _e341 = lo_1;
    let _e342 = (*grid_1);
    let _e344 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e341 / _e342), 0f);
    let _e346 = hi_1;
    let _e347 = (*grid_1);
    let _e349 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e346 / _e347), 0f);
    let _e351 = row;
    return mix(_e344.xyz, _e349.xyz, vec3(fract(_e351)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e326 = (*i_1);
    let _e331 = unnamed_1.reflectionData[(4i + (2i * _e326))];
    center = _e331.xyz;
    let _e333 = (*i_1);
    let _e338 = unnamed_1.reflectionData[(5i + (2i * _e333))];
    extents = _e338.xyz;
    let _e340 = center;
    let _e341 = extents;
    let _e343 = (*p_2);
    low = ((_e340 - _e341) - _e343);
    let _e345 = center;
    let _e346 = extents;
    let _e348 = (*p_2);
    high = ((_e345 + _e346) - _e348);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e350 = axis;
        if (_e350 < 3i) {
            let _e352 = axis;
            let _e354 = (*r)[_e352];
            if (abs(_e354) >= 0.000001f) {
                let _e357 = t;
                let _e358 = axis;
                let _e360 = low[_e358];
                let _e361 = axis;
                let _e363 = (*r)[_e361];
                let _e365 = axis;
                let _e367 = high[_e365];
                let _e368 = axis;
                let _e370 = (*r)[_e368];
                t = min(_e357, max((_e360 / _e363), (_e367 / _e370)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e374 = axis;
            axis = (_e374 + 1i);
        }
    }
    let _e376 = t;
    if (_e376 < 100000000000000000000000000000f) {
        let _e378 = (*p_2);
        let _e379 = (*r);
        let _e380 = t;
        let _e384 = center;
        local_8 = ((_e378 + (_e379 * max(_e380, 0f))) - _e384);
    } else {
        let _e386 = (*r);
        local_8 = _e386;
    }
    let _e387 = local_8;
    return _e387;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e323 = (*i_2);
    let _e328 = unnamed_1.reflectionData[(4i + (2i * _e323))];
    shape = _e328;
    let _e329 = (*i_2);
    let _e334 = unnamed_1.reflectionData[(5i + (2i * _e329))];
    size_1 = _e334;
    let _e335 = size_1;
    let _e337 = (*p_3);
    let _e338 = shape;
    inside_2 = (_e335.xyz - abs((_e337 - _e338.xyz)));
    let _e344 = inside_2[0u];
    let _e346 = inside_2[1u];
    let _e348 = inside_2[2u];
    margin = min(_e344, min(_e346, _e348));
    let _e351 = margin;
    if (_e351 <= 0f) {
        return 0f;
    }
    let _e354 = shape[3u];
    if (_e354 > 0f) {
        let _e356 = margin;
        let _e358 = shape[3u];
        local_9 = min((_e356 / _e358), 1f);
    } else {
        local_9 = 1f;
    }
    let _e361 = local_9;
    return _e361;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e319 = (*d_2);
    a_1 = abs(_e319);
    let _e321 = (*d_2);
    let _e324 = a_1[0u];
    let _e326 = a_1[1u];
    let _e329 = a_1[2u];
    p_4 = (_e321.xy / vec2(((_e324 + _e326) + _e329)));
    let _e334 = (*d_2)[2u];
    if (_e334 < 0f) {
        let _e336 = p_4;
        let _e342 = p_4[0u];
        let _e346 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e336.yx)) * vec2<f32>(select(-1f, 1f, (_e342 >= 0f)), select(-1f, 1f, (_e346 >= 0f))));
    }
    let _e351 = p_4;
    return ((_e351 * 0.5f) + vec2(0.5f));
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

    let _e364 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e364.xyz);
    let _e368 = count_2[0u];
    if (_e368 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e372 = unnamed_1.bakedLight[2i];
    spacing = _e372.xyz;
    let _e374 = count_2;
    last_1 = vec3<f32>((_e374 - vec3(1i)));
    let _e378 = world_1;
    let _e381 = unnamed_1.bakedLight[1i];
    let _e384 = spacing;
    cell_1 = ((_e378 - _e381.xyz) / _e384);
    let _e386 = cell_1;
    let _e388 = cell_1;
    let _e389 = last_1;
    beyond_1 = max(max(-(_e386), (_e388 - _e389)), vec3<f32>(0f, 0f, 0f));
    let _e394 = beyond_1[0u];
    let _e396 = beyond_1[1u];
    let _e398 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e394, max(_e396, _e398)))), 1f);
    let _e404 = inside_3;
    if (_e404 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e407 = spacing[0u];
    let _e409 = spacing[1u];
    let _e411 = spacing[2u];
    nearest = min(_e407, min(_e409, _e411));
    let _e414 = world_1;
    let _e415 = (*n_5);
    let _e417 = (*v_2);
    let _e421 = nearest;
    from_ = (_e414 + ((((_e415 * 0.6f) + (_e417 * 0.4f)) * 0.25f) * _e421));
    let _e424 = cell_1;
    let _e426 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e424), vec3<f32>(0f, 0f, 0f), _e426));
    let _e429 = cell_1;
    let _e430 = low_1;
    part = clamp((_e429 - vec3<f32>(_e430)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e437 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e437) / 8i);
    let _e440 = (*n_5);
    across_1 = vec4<f32>(1f, _e440.x, _e440.y, _e440.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e445 = i_3;
        if (_e445 < 8i) {
            let _e447 = i_3;
            let _e449 = i_3;
            let _e453 = i_3;
            corner = vec3<i32>((_e447 & 1i), ((_e449 >> u32(1i)) & 1i), (_e453 >> u32(2i)));
            let _e457 = part;
            let _e460 = part;
            let _e461 = corner;
            share = mix((vec3(1f) - _e457), _e460, vec3<f32>(_e461));
            let _e465 = share[0u];
            let _e467 = share[1u];
            let _e470 = share[2u];
            weight = ((_e465 * _e467) * _e470);
            let _e472 = weight;
            if (_e472 < 0.0001f) {
                continue;
            }
            let _e474 = low_1;
            let _e475 = corner;
            let _e477 = count_2;
            at_3 = min((_e474 + _e475), (_e477 - vec3(1i)));
            let _e482 = at_3[2u];
            let _e484 = count_2[1u];
            let _e487 = at_3[1u];
            let _e490 = count_2[0u];
            let _e493 = at_3[0u];
            index_1 = ((((_e482 * _e484) + _e487) * _e490) + _e493);
            let _e495 = index_1;
            let _e496 = columns_1;
            x_2 = ((_e495 - (i32(floor((f32(_e495) / f32(_e496)))) * _e496)) * 8i);
            let _e508 = unnamed_1.bakedLight[1i][3u];
            let _e510 = index_1;
            let _e511 = columns_1;
            y_2 = (i32(_e508) + ((_e510 / _e511) * 9i));
            let _e517 = unnamed_1.bakedLight[1i];
            let _e519 = at_3;
            let _e521 = spacing;
            probe = (_e517.xyz + (vec3<f32>(_e519) * _e521));
            let _e524 = probe;
            let _e525 = world_1;
            param_37 = (_e524 - _e525);
            let _e527 = (*n_5);
            param_38 = _e527;
            let _e528 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e529 = (*n_5);
            facing = ((0.5f * dot(_e528, _e529)) + 0.5f);
            let _e533 = facing;
            let _e534 = facing;
            let _e537 = weight;
            weight = (_e537 * ((_e533 * _e534) + 0.05f));
            let _e539 = from_;
            let _e540 = probe;
            away_1 = (_e539 - _e540);
            let _e542 = away_1;
            range = length(_e542);
            let _e544 = x_2;
            let _e546 = y_2;
            let _e552 = away_1;
            param_39 = _e552;
            let _e553 = (*n_5);
            param_40 = _e553;
            let _e554 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e554;
            let _e555 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e544), f32((_e546 + 1i))) + vec2(1f)) + (_e555 * 6f));
            let _e560 = unnamed_1.bakedLight[0i];
            let _e562 = tile;
            let _e564 = textureDimensions(environmentMapTexture, 0i);
            let _e568 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e560.xy + _e562) / vec2<f32>(vec2<i32>(_e564))), 0f);
            moments = _e568.xy;
            let _e570 = range;
            let _e572 = moments[0u];
            if (_e570 > _e572) {
                let _e575 = moments[1u];
                let _e577 = moments[0u];
                let _e579 = moments[0u];
                variance = abs((_e575 - (_e577 * _e579)));
                let _e583 = range;
                let _e585 = moments[0u];
                past = (_e583 - _e585);
                let _e587 = variance;
                let _e588 = variance;
                let _e589 = past;
                let _e590 = past;
                seen = (_e587 / max((_e588 + (_e589 * _e590)), 0.00000001f));
                let _e595 = seen;
                let _e596 = seen;
                let _e598 = seen;
                let _e601 = weight;
                weight = (_e601 * max(((_e595 * _e596) * _e598), 0.0001f));
            }
            let _e603 = x_2;
            param_42 = (_e603 + 3i);
            let _e605 = y_2;
            param_43 = _e605;
            let _e606 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e606.x < 0.5f) {
                let _e609 = weight;
                weight = (_e609 * 0.001f);
            }
            let _e611 = weight;
            let _e612 = x_2;
            param_44 = _e612;
            let _e613 = y_2;
            param_45 = _e613;
            let _e614 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e615 = across_1;
            let _e617 = x_2;
            param_46 = (_e617 + 1i);
            let _e619 = y_2;
            param_47 = _e619;
            let _e620 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e621 = across_1;
            let _e623 = x_2;
            param_48 = (_e623 + 2i);
            let _e625 = y_2;
            param_49 = _e625;
            let _e626 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e627 = across_1;
            let _e632 = light_4;
            light_4 = (_e632 + (max(vec3<f32>(dot(_e614, _e615), dot(_e620, _e621), dot(_e626, _e627)), vec3<f32>(0f, 0f, 0f)) * _e611));
            let _e634 = weight;
            let _e635 = total;
            total = (_e635 + _e634);
            continue;
        } else {
            break;
        }
        continuing {
            let _e637 = i_3;
            i_3 = (_e637 + 1i);
        }
    }
    let _e639 = light_4;
    let _e640 = total;
    let _e643 = (_e639 / vec3(max(_e640, 0.000000000001f)));
    let _e644 = inside_3;
    return vec4<f32>(_e643.x, _e643.y, _e643.z, _e644);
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

    let _e330 = lightmapCoord_1[2u];
    chart = i32((_e330 + 0.5f));
    let _e336 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e336);
    let _e338 = chart;
    let _e339 = width;
    let _e350 = unnamed_1.bakedLight[2i][3u];
    let _e352 = chart;
    let _e353 = width;
    param_50 = (_e338 - (i32(floor((f32(_e338) / f32(_e339)))) * _e339));
    param_51 = (i32(_e350) + (_e352 / _e353));
    let _e356 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e356;
    let _e359 = unnamed_1.bakedLight[0i];
    let _e361 = place;
    let _e366 = lightmapCoord_1;
    let _e369 = place;
    at_4 = (((_e359.xy + _e361.xy) + vec2(0.5f)) + (clamp(_e366.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e369.zw - vec2(1f))));
    let _e375 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e375));
    let _e378 = at_4;
    let _e379 = size_2;
    let _e381 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e378 / _e379), 0f);
    light_5 = _e381.xyz;
    let _e383 = at_4;
    let _e387 = unnamed_1.bakedLight[0i][3u];
    let _e390 = size_2;
    let _e392 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e383 + vec2<f32>(0f, _e387)) / _e390), 0f);
    from_1 = _e392.xyz;
    let _e394 = from_1;
    let _e395 = surfaceNormal_1;
    param_52 = _e395;
    let _e396 = (*n_6);
    param_53 = _e396;
    let _e397 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e394, _e397), 0f));
    let _e401 = light_5;
    let _e402 = from_1;
    let _e403 = (*n_6);
    let _e406 = flatLight;
    return (_e401 * clamp(((1f + dot(_e402, _e403)) / _e406), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_7513_: bool;

    phi_7513_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e326 = unnamed_1.bakedLight[0i][2u];
        phi_7513_ = (_e326 < 0.5f);
    }
    let _e329 = phi_7513_;
    if _e329 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e332 = unnamed_1.skyLight[1i];
    let _e333 = _e332.xyz;
    let _e339 = lightmapCoord_1[2u];
    if (_e339 > -0.5f) {
        let _e341 = (*n_7);
        param_54 = _e341;
        let _e342 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e342.x, _e342.y, _e342.z, 1f);
    } else {
        let _e347 = (*n_7);
        param_55 = _e347;
        let _e348 = (*v_3);
        param_56 = _e348;
        let _e349 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e349;
    }
    let _e350 = local_10;
    return (vec4<f32>(_e333.x, _e333.y, _e333.z, 1f) * _e350);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6998_: bool;

    phi_6998_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e320 = unnamed_1.reflectionData[3i][0u];
        phi_6998_ = (_e320 < 0.5f);
    }
    let _e323 = phi_6998_;
    if _e323 {
        return 1f;
    }
    let _e324 = gl_FragCoord_1;
    let _e327 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e324.xy), 0i);
    return _e327.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e318 = (*ndc_1);
    uv_3 = ((_e318.xy * 0.5f) + vec2(0.5f));
    let _e324 = uv_3[1u];
    uv_3[1u] = (1f - _e324);
    let _e327 = uv_3;
    return _e327;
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
    var phi_6374_: bool;
    var phi_6381_: bool;
    var phi_6389_: bool;
    var phi_6396_: bool;
    var phi_6554_: bool;
    var phi_6575_: bool;

    let _e375 = unnamed_1.reflectionData[0i];
    settings = _e375;
    let _e378 = unnamed_1.reflectionData[1i];
    history = _e378;
    phi_6374_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e383 = unnamed_1.reflectionData[3i][1u];
        phi_6374_ = (_e383 < 0.5f);
    }
    let _e386 = phi_6374_;
    phi_6381_ = _e386;
    if !(_e386) {
        let _e389 = history[2u];
        phi_6381_ = (_e389 < 0.5f);
    }
    let _e392 = phi_6381_;
    phi_6389_ = _e392;
    if !(_e392) {
        let _e394 = (*roughness_3);
        let _e396 = history[0u];
        phi_6389_ = (_e394 >= _e396);
    }
    let _e399 = phi_6389_;
    phi_6396_ = _e399;
    if !(_e399) {
        let _e402 = settings[0u];
        phi_6396_ = (_e402 <= 0f);
    }
    let _e405 = phi_6396_;
    if _e405 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e406 = (*v_4);
    let _e408 = (*n_8);
    r_1 = reflect(-(_e406), _e408);
    let _e411 = history[0u];
    let _e414 = history[0u];
    let _e415 = (*roughness_3);
    let _e418 = r_1;
    let _e419 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e411), _e414, _e415)) * (1f - smoothstep(0.55f, 0.9f, dot(_e418, _e419))));
    let _e424 = fade;
    if (_e424 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e427 = settings[1u];
    reach_1 = _e427;
    let _e429 = settings[3u];
    thickness = _e429;
    let _e431 = settings[2u];
    steps = i32(_e431);
    let _e434 = unnamed.camera;
    let _e436 = world_1;
    eyeDistance = distance(_e434.xyz, _e436);
    let _e438 = world_1;
    let _e439 = (*n_8);
    let _e440 = eyeDistance;
    start = (_e438 + (_e439 * max(0.01f, (0.002f * _e440))));
    let _e447 = unnamed_1.reflectionMatrices[0i];
    let _e448 = start;
    origin = (_e447 * vec4<f32>(_e448.x, _e448.y, _e448.z, 1f));
    let _e456 = unnamed_1.reflectionMatrices[0i];
    let _e457 = r_1;
    along = (_e456 * vec4<f32>(_e457.x, _e457.y, _e457.z, 0f));
    let _e464 = history[1u];
    if (_e464 < 0f) {
        local_11 = 0f;
    } else {
        let _e466 = gl_FragCoord_1;
        let _e469 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e466.xy + vec2((5.588238f * _e469))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e477 = local_11;
    early = _e477;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e478 = k;
        if (_e478 <= 64i) {
            let _e480 = k;
            let _e481 = steps;
            if (_e480 > _e481) {
                break;
            }
            let _e483 = k;
            let _e485 = early;
            let _e487 = steps;
            f_1 = ((f32(_e483) - _e485) / f32(_e487));
            let _e490 = reach_1;
            let _e491 = f_1;
            let _e493 = f_1;
            t_1 = ((_e490 * _e491) * _e493);
            let _e495 = origin;
            let _e496 = along;
            let _e497 = t_1;
            clip = (_e495 + (_e496 * _e497));
            let _e501 = clip[3u];
            if (_e501 <= 0f) {
                break;
            }
            let _e503 = clip;
            let _e506 = clip[3u];
            ndc_2 = (_e503.xyz / vec3(_e506));
            let _e509 = ndc_2;
            let _e513 = any((abs(_e509.xy) > vec2<f32>(1f, 1f)));
            phi_6554_ = _e513;
            if !(_e513) {
                let _e516 = ndc_2[2u];
                phi_6554_ = (_e516 < 0f);
            }
            let _e519 = phi_6554_;
            if _e519 {
                break;
            }
            let _e520 = ndc_2;
            param_57 = _e520;
            let _e521 = historyUV_u0028_vf3_u003b((&param_57));
            let _e522 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e521, 0f);
            d_3 = _e522.x;
            let _e524 = d_3;
            let _e525 = (_e524 > 0f);
            phi_6575_ = _e525;
            if _e525 {
                let _e526 = d_3;
                let _e528 = ndc_2[2u];
                phi_6575_ = (_e526 > _e528);
            }
            let _e531 = phi_6575_;
            if _e531 {
                let _e534 = unnamed_1.reflectionMatrices[1i];
                let _e535 = ndc_2;
                let _e536 = _e535.xy;
                let _e537 = d_3;
                h_1 = (_e534 * vec4<f32>(_e536.x, _e536.y, _e537, 1f));
                let _e543 = unnamed.camera;
                let _e545 = start;
                let _e546 = r_1;
                let _e547 = t_1;
                let _e552 = unnamed.camera;
                let _e554 = h_1;
                let _e557 = h_1[3u];
                gap_1 = (distance(_e543.xyz, (_e545 + (_e546 * _e547))) - distance(_e552.xyz, (_e554.xyz / vec3(_e557))));
                let _e562 = gap_1;
                let _e563 = thickness;
                let _e564 = t_1;
                let _e565 = last_2;
                if (_e562 < (_e563 + (_e564 - _e565))) {
                    let _e569 = t_1;
                    found = _e569;
                    break;
                }
            }
            let _e570 = t_1;
            last_2 = _e570;
            continue;
        } else {
            break;
        }
        continuing {
            let _e571 = k;
            k = (_e571 + 1i);
        }
    }
    let _e573 = found;
    if (_e573 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e575 = last_2;
    lo_2 = _e575;
    let _e576 = found;
    hi_2 = _e576;
    k_1 = 0i;
    loop {
        let _e577 = k_1;
        if (_e577 < 6i) {
            let _e579 = lo_2;
            let _e580 = hi_2;
            mid = (0.5f * (_e579 + _e580));
            let _e583 = origin;
            let _e584 = along;
            let _e585 = mid;
            clip_1 = (_e583 + (_e584 * _e585));
            let _e588 = clip_1;
            let _e591 = clip_1[3u];
            ndc_3 = (_e588.xyz / vec3(_e591));
            let _e594 = ndc_3;
            param_58 = _e594;
            let _e595 = historyUV_u0028_vf3_u003b((&param_58));
            let _e596 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e595, 0f);
            d_4 = _e596.x;
            let _e598 = d_4;
            let _e600 = ndc_3[2u];
            if (_e598 > _e600) {
                let _e602 = mid;
                hi_2 = _e602;
            } else {
                let _e603 = mid;
                lo_2 = _e603;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e604 = k_1;
            k_1 = (_e604 + 1i);
        }
    }
    let _e606 = origin;
    let _e607 = along;
    let _e608 = hi_2;
    clip_2 = (_e606 + (_e607 * _e608));
    let _e611 = clip_2;
    let _e614 = clip_2[3u];
    ndc_4 = (_e611.xyz / vec3(_e614));
    let _e617 = ndc_4;
    param_59 = _e617;
    let _e618 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e618;
    let _e619 = uv_4;
    let _e620 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e619, 0f);
    d_5 = _e620.x;
    let _e622 = d_5;
    if (_e622 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e626 = unnamed_1.reflectionMatrices[1i];
    let _e627 = ndc_4;
    let _e628 = _e627.xy;
    let _e629 = d_5;
    h_2 = (_e626 * vec4<f32>(_e628.x, _e628.y, _e629, 1f));
    let _e634 = h_2;
    let _e637 = h_2[3u];
    hit_1 = (_e634.xyz / vec3(_e637));
    let _e642 = unnamed_1.reflectionMatrices[2i];
    let _e643 = hit_1;
    before = (_e642 * vec4<f32>(_e643.x, _e643.y, _e643.z, 1f));
    let _e650 = before[3u];
    if (_e650 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e652 = before;
    let _e655 = before[3u];
    previous = (_e652.xyz / vec3(_e655));
    let _e658 = previous;
    if any((abs(_e658.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e663 = previous;
    param_60 = _e663;
    let _e664 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e664;
    let _e665 = back;
    let _e666 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e665, 0f);
    pd = _e666.x;
    let _e668 = pd;
    if (_e668 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e672 = unnamed_1.reflectionMatrices[3i];
    let _e673 = previous;
    let _e674 = _e673.xy;
    let _e675 = pd;
    ph = (_e672 * vec4<f32>(_e674.x, _e674.y, _e675, 1f));
    let _e680 = thickness;
    let _e683 = unnamed.camera;
    let _e685 = hit_1;
    tolerance = max((0.5f * _e680), (0.02f * distance(_e683.xyz, _e685)));
    let _e689 = ph;
    let _e692 = ph[3u];
    let _e695 = hit_1;
    let _e697 = tolerance;
    if (distance((_e689.xyz / vec3(_e692)), _e695) > _e697) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e699 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e699));
    let _e702 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e702));
    let _e707 = back;
    let _e708 = size_3;
    let _e711 = limit_1;
    let _e713 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e707, (vec2(0.5f) / _e708), _e711), 0f);
    c_6 = _e713.xyz;
    let _e715 = (*roughness_3);
    let _e716 = (*roughness_3);
    let _e718 = hi_2;
    let _e721 = unnamed.camera;
    let _e723 = hit_1;
    spread = min((((_e715 * _e716) * _e718) / max(distance(_e721.xyz, _e723), 0.1f)), 0.05f);
    let _e728 = spread;
    let _e730 = size_3[1u];
    if ((_e728 * _e730) >= 1f) {
        let _e733 = spread;
        let _e735 = size_3[1u];
        let _e738 = size_3[0u];
        let _e740 = spread;
        o = vec2<f32>(((_e733 * _e735) / _e738), _e740);
        let _e742 = back;
        let _e743 = o;
        let _e745 = size_3;
        let _e748 = limit_1;
        let _e750 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e742 + _e743), (vec2(0.5f) / _e745), _e748), 0f);
        let _e752 = c_6;
        c_6 = (_e752 + _e750.xyz);
        let _e754 = back;
        let _e755 = o;
        let _e757 = size_3;
        let _e760 = limit_1;
        let _e762 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e754 - _e755), (vec2(0.5f) / _e757), _e760), 0f);
        let _e764 = c_6;
        c_6 = (_e764 + _e762.xyz);
        let _e766 = back;
        let _e768 = o[0u];
        let _e770 = o[1u];
        let _e774 = size_3;
        let _e777 = limit_1;
        let _e779 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e766 + vec2<f32>(_e768, -(_e770))), (vec2(0.5f) / _e774), _e777), 0f);
        let _e781 = c_6;
        c_6 = (_e781 + _e779.xyz);
        let _e783 = back;
        let _e785 = o[0u];
        let _e788 = o[1u];
        let _e791 = size_3;
        let _e794 = limit_1;
        let _e796 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e783 + vec2<f32>(-(_e785), _e788)), (vec2(0.5f) / _e791), _e794), 0f);
        let _e798 = c_6;
        c_6 = (_e798 + _e796.xyz);
        let _e800 = c_6;
        c_6 = (_e800 * 0.2f);
    }
    let _e803 = surfaceMode[1u];
    if (_e803 < 0.5f) {
        let _e805 = c_6;
        param_61 = _e805;
        let _e806 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e806;
    }
    let _e809 = unnamed.sun[3u];
    let _e811 = c_6;
    c_6 = (_e811 / vec3(max(_e809, 0.000001f)));
    let _e814 = uv_4;
    let _e815 = uv_4;
    let _e819 = back;
    let _e820 = back;
    edge_1 = min(min(_e814, (vec2(1f) - _e815)), min(_e819, (vec2(1f) - _e820)));
    let _e825 = fade;
    let _e827 = edge_1[0u];
    let _e829 = edge_1[1u];
    confidence = (_e825 * smoothstep(0f, 0.06f, min(_e827, _e829)));
    let _e833 = hi_2;
    let _e834 = reach_1;
    let _e838 = confidence;
    confidence = (_e838 * (1f - smoothstep(0.75f, 1f, (_e833 / _e834))));
    let _e840 = c_6;
    let _e841 = max(_e840, vec3<f32>(0f, 0f, 0f));
    let _e842 = confidence;
    let _e844 = settings[0u];
    return vec4<f32>(_e841.x, _e841.y, _e841.z, (_e842 * _e844));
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

    let _e386 = unnamed_1.localLights[0i][1u];
    intensity = _e386;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e387 = (*n_9);
    param_62 = _e387;
    let _e388 = (*v_5);
    param_63 = _e388;
    let _e389 = (*roughness_4);
    param_64 = _e389;
    let _e390 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e390;
    let _e391 = screenOcclusion_u0028_();
    let _e392 = (*ao_1);
    (*ao_1) = (_e392 * _e391);
    let _e394 = (*n_9);
    param_65 = _e394;
    let _e395 = (*v_5);
    param_66 = _e395;
    let _e396 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e396;
    let _e397 = intensity;
    if (_e397 < 0f) {
        let _e399 = baked;
        let _e402 = baked[3u];
        let _e405 = (*base_2);
        let _e407 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e399.xyz, vec3(_e402)) * _e405) * (1f - _e407));
        let _e411 = traced[3u];
        if (_e411 > 0f) {
            let _e413 = (*n_9);
            let _e414 = (*v_5);
            nv = clamp(dot(_e413, _e414), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e417 = (*roughness_4);
            let _e418 = c0_;
            let _e420 = c1_;
            q_1 = ((_e418 * _e417) + _e420);
            let _e423 = q_1[0u];
            let _e425 = q_1[0u];
            let _e427 = nv;
            let _e432 = q_1[0u];
            let _e435 = q_1[1u];
            a004_ = ((min((_e423 * _e425), exp2((-9.28f * _e427))) * _e432) + _e435);
            let _e437 = a004_;
            let _e439 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e437) + _e439.zw);
            let _e442 = traced;
            let _e445 = traced[3u];
            let _e447 = (*base_2);
            let _e448 = (*metallic_1);
            let _e452 = ab[0u];
            let _e455 = ab[1u];
            let _e456 = (*metallic_1);
            let _e462 = (*ao_1);
            (*reflection_1) = (((_e442.xyz * _e445) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e447, vec3(_e448)) * _e452) + vec3((_e455 * mix(1f, 1f, _e456))))) * _e462);
        }
        let _e464 = ambient;
        let _e465 = (*ao_1);
        let _e467 = (*reflection_1);
        return ((_e464 * _e465) + _e467);
    }
    let _e472 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e472, 1f);
    let _e474 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e474));
    let _e477 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e477).x) / 6f);
    let _e485 = unnamed_1.bakedLight[3i][3u];
    if (_e485 > 0f) {
        let _e490 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e490;
        let _e491 = textureDimensions(environmentMapTexture, 0i);
        let _e494 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e491)) / vec2(_e494));
    }
    let _e497 = (*v_5);
    let _e499 = (*n_9);
    r_2 = reflect(-(_e497), _e499);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e504 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e504);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e506 = i_4;
        if (_e506 < 4i) {
            let _e508 = i_4;
            let _e509 = probes;
            let _e511 = rest;
            if ((_e508 >= _e509) || (_e511 <= 0f)) {
                break;
            }
            let _e514 = i_4;
            param_67 = _e514;
            let _e515 = world_1;
            param_68 = _e515;
            let _e516 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e517 = rest;
            w = min(_e516, _e517);
            let _e519 = w;
            if (_e519 <= 0f) {
                continue;
            }
            let _e521 = w;
            let _e522 = i_4;
            let _e528 = unnamed_1.reflectionData[(5i + (2i * _e522))][3u];
            scale = (_e521 * _e528);
            let _e530 = scale;
            let _e531 = i_4;
            param_69 = _e531;
            let _e532 = world_1;
            param_70 = _e532;
            let _e533 = r_2;
            param_71 = _e533;
            let _e534 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e534;
            let _e535 = pitch_3;
            param_73 = _e535;
            let _e536 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e537 = i_4;
            param_74 = _e536;
            param_75 = f32((_e537 + 1i));
            let _e540 = (*roughness_4);
            param_76 = _e540;
            let _e541 = grid_2;
            param_77 = _e541;
            let _e542 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e544 = prefiltered;
            prefiltered = (_e544 + (_e542 * _e530));
            let _e546 = scale;
            let _e547 = (*n_9);
            param_78 = _e547;
            let _e548 = pitch_3;
            param_79 = _e548;
            let _e549 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e550 = i_4;
            param_80 = _e549;
            param_81 = f32((_e550 + 1i));
            let _e553 = grid_2;
            param_82 = _e553;
            let _e554 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e556 = irradianceOverPi;
            irradianceOverPi = (_e556 + (_e554 * _e546));
            let _e558 = w;
            let _e559 = rest;
            rest = (_e559 - _e558);
            continue;
        } else {
            break;
        }
        continuing {
            let _e561 = i_4;
            i_4 = (_e561 + 1i);
        }
    }
    let _e563 = rest;
    if (_e563 > 0f) {
        let _e565 = rest;
        let _e566 = intensity;
        let _e568 = r_2;
        param_83 = _e568;
        let _e569 = pitch_3;
        param_84 = _e569;
        let _e570 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e570;
        param_86 = 0f;
        let _e571 = (*roughness_4);
        param_87 = _e571;
        let _e572 = grid_2;
        param_88 = _e572;
        let _e573 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e575 = prefiltered;
        prefiltered = (_e575 + (_e573 * (_e565 * _e566)));
        let _e577 = rest;
        let _e578 = intensity;
        let _e580 = (*n_9);
        param_89 = _e580;
        let _e581 = pitch_3;
        param_90 = _e581;
        let _e582 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e582;
        param_92 = 0f;
        let _e583 = grid_2;
        param_93 = _e583;
        let _e584 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e586 = irradianceOverPi;
        irradianceOverPi = (_e586 + (_e584 * (_e577 * _e578)));
    }
    let _e589 = baked[3u];
    if (_e589 > 0f) {
        let _e591 = baked;
        let _e594 = irradianceOverPi;
        dark = min(1f, (dot(_e591.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e594, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e599 = dark;
        let _e601 = baked[3u];
        let _e603 = prefiltered;
        prefiltered = (_e603 * mix(1f, _e599, _e601));
        let _e605 = irradianceOverPi;
        let _e606 = baked;
        let _e609 = baked[3u];
        irradianceOverPi = mix(_e605, _e606.xyz, vec3(_e609));
    }
    let _e612 = prefiltered;
    let _e613 = traced;
    let _e616 = traced[3u];
    prefiltered = mix(_e612, _e613.xyz, vec3(_e616));
    let _e619 = (*n_9);
    let _e620 = (*v_5);
    let _e623 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e619, _e620), 0f, 1f), _e623);
    let _e625 = pitch_3;
    param_95 = _e625;
    let _e626 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e626;
    let _e627 = lut;
    let _e629 = grid_2;
    let _e631 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e627 + vec2<f32>(0f, 7f)) / _e629), 0f);
    ab_1 = _e631.xy;
    let _e633 = (*base_2);
    let _e634 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e633, vec3(_e634));
    let _e637 = f0_;
    let _e639 = ab_1[0u];
    let _e642 = ab_1[1u];
    let _e643 = (*metallic_1);
    f_2 = ((_e637 * _e639) + vec3((_e642 * mix(1f, 1f, _e643))));
    let _e648 = (*ao_1);
    let _e649 = prefiltered;
    let _e651 = f_2;
    (*reflection_1) = ((_e649 * _e648) * _e651);
    let _e653 = (*reflection_1);
    let _e654 = (*ao_1);
    let _e655 = irradianceOverPi;
    let _e657 = (*base_2);
    let _e659 = (*metallic_1);
    let _e662 = f_2;
    return (_e653 + ((((_e655 * _e654) * _e657) * (1f - _e659)) * (vec3(1f) - _e662)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e323 = (*areaShare);
    (*areaShare) = clamp(_e323, 0.000001f, 0.9999f);
    let _e325 = (*upright);
    let _e326 = (*upright);
    let _e328 = (*areaShare);
    if ((_e325 * _e326) > _e328) {
        let _e330 = (*upright);
        return max(_e330, 0f);
    }
    let _e332 = (*upright);
    let _e333 = (*upright);
    areaSlope = sqrt(max((1f - (_e332 * _e333)), 0.000001f));
    let _e338 = (*areaShare);
    areaCot = sqrt(((1f / _e338) - 1f));
    let _e342 = areaCot;
    let _e344 = (*upright);
    let _e346 = areaSlope;
    areaCut = clamp(((-(_e342) * _e344) / _e346), -1f, 1f);
    let _e349 = areaSlope;
    let _e350 = areaCut;
    let _e351 = areaCut;
    areaChord = (_e349 * sqrt((1f - (_e350 * _e351))));
    let _e356 = (*upright);
    let _e357 = areaCut;
    let _e360 = areaCot;
    let _e361 = areaChord;
    let _e364 = (*areaShare);
    let _e366 = areaChord;
    let _e367 = areaCot;
    areaSum = ((((_e356 * acos(_e357)) - (_e360 * _e361)) * _e364) + atan2(_e366, _e367));
    let _e370 = areaSum;
    let _e371 = (*areaShare);
    return max(0f, (_e370 / (3.1415927f * _e371)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_12: f32;

    let _e321 = (*a_2);
    let _e322 = (*b);
    areaPerp = cross(_e321, _e322);
    let _e324 = areaPerp;
    areaSine = length(_e324);
    let _e326 = areaPerp;
    let _e327 = areaSine;
    if (_e327 > 0.0001f) {
        let _e329 = areaSine;
        let _e330 = (*a_2);
        let _e331 = (*b);
        let _e334 = areaSine;
        local_12 = (atan2(_e329, dot(_e330, _e331)) / _e334);
    } else {
        local_12 = 1f;
    }
    let _e336 = local_12;
    return (_e326 * _e336);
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

    let _e333 = (*areaCenter);
    let _e334 = (*areaSide);
    let _e336 = (*areaRise);
    a_3 = normalize(((_e333 - _e334) - _e336));
    let _e339 = (*areaCenter);
    let _e340 = (*areaSide);
    let _e342 = (*areaRise);
    b_1 = normalize(((_e339 + _e340) - _e342));
    let _e345 = (*areaCenter);
    let _e346 = (*areaSide);
    let _e348 = (*areaRise);
    c_7 = normalize(((_e345 + _e346) + _e348));
    let _e351 = (*areaCenter);
    let _e352 = (*areaSide);
    let _e354 = (*areaRise);
    d_6 = normalize(((_e351 - _e352) + _e354));
    let _e357 = a_3;
    param_96 = _e357;
    let _e358 = b_1;
    param_97 = _e358;
    let _e359 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    let _e360 = b_1;
    param_98 = _e360;
    let _e361 = c_7;
    param_99 = _e361;
    let _e362 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    let _e364 = c_7;
    param_100 = _e364;
    let _e365 = d_6;
    param_101 = _e365;
    let _e366 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    let _e368 = d_6;
    param_102 = _e368;
    let _e369 = a_3;
    param_103 = _e369;
    let _e370 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    total_1 = ((((_e359 + _e362) + _e366) + _e370) * 0.5f);
    let _e373 = total_1;
    let _e374 = (*areaCenter);
    if (dot(_e373, _e374) < 0f) {
        let _e377 = total_1;
        local_13 = -(_e377);
    } else {
        let _e379 = total_1;
        local_13 = _e379;
    }
    let _e380 = local_13;
    return _e380;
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

    let _e369 = (*v_6);
    let _e371 = (*n_10);
    areaMirror = reflect(-(_e369), _e371);
    let _e373 = areaMirror;
    let _e374 = (*areaFacing);
    slant_1 = dot(_e373, _e374);
    let _e376 = (*areaCenter_1);
    let _e377 = (*areaFacing);
    areaAhead = dot(_e376, _e377);
    let _e379 = slant_1;
    if (_e379 < -0.0001f) {
        let _e381 = areaAhead;
        let _e382 = slant_1;
        local_14 = (_e381 / _e382);
    } else {
        let _e384 = (*areaCenter_1);
        local_14 = (10000f * length(_e384));
    }
    let _e387 = local_14;
    reach_2 = _e387;
    let _e388 = areaMirror;
    let _e389 = reach_2;
    let _e391 = (*areaCenter_1);
    areaPoint = ((_e388 * _e389) - _e391);
    let _e393 = (*areaCenter_1);
    let _e394 = (*areaSide_1);
    let _e395 = areaPoint;
    let _e396 = (*areaSide_1);
    let _e398 = (*areaSide_1);
    let _e399 = (*areaSide_1);
    let _e405 = (*areaRise_1);
    let _e406 = areaPoint;
    let _e407 = (*areaRise_1);
    let _e409 = (*areaRise_1);
    let _e410 = (*areaRise_1);
    nearest_1 = ((_e393 + (_e394 * clamp((dot(_e395, _e396) / dot(_e398, _e399)), -1f, 1f))) + (_e405 * clamp((dot(_e406, _e407) / dot(_e409, _e410)), -1f, 1f)));
    let _e416 = nearest_1;
    l = normalize(_e416);
    let _e418 = (*v_6);
    let _e419 = l;
    param_104 = (_e418 + _e419);
    let _e421 = (*n_10);
    param_105 = _e421;
    let _e422 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    h_3 = _e422;
    let _e423 = (*n_10);
    let _e424 = l;
    nl = clamp(dot(_e423, _e424), 0f, 1f);
    let _e427 = (*n_10);
    let _e428 = (*v_6);
    nv_1 = clamp(dot(_e427, _e428), 0f, 1f);
    let _e431 = (*n_10);
    let _e432 = h_3;
    nh = clamp(dot(_e431, _e432), 0f, 1f);
    let _e435 = (*v_6);
    let _e436 = h_3;
    vh = clamp(dot(_e435, _e436), 0f, 1f);
    let _e439 = (*roughness_5);
    let _e440 = (*roughness_5);
    let _e442 = (*roughness_5);
    let _e444 = (*roughness_5);
    a2_ = (((_e439 * _e440) * _e442) * _e444);
    let _e446 = nh;
    let _e447 = nh;
    let _e450 = a2_;
    let _e451 = nh;
    let _e453 = nh;
    f_3 = ((1f - (_e446 * _e447)) + ((_e450 * _e451) * _e453));
    let _e456 = nl;
    let _e457 = nv_1;
    let _e458 = nv_1;
    let _e460 = a2_;
    let _e463 = a2_;
    let _e467 = nv_1;
    let _e468 = nl;
    let _e469 = nl;
    let _e471 = a2_;
    let _e474 = a2_;
    smith = ((_e456 * sqrt((((_e457 * _e458) * (1f - _e460)) + _e463))) + (_e467 * sqrt((((_e468 * _e469) * (1f - _e471)) + _e474))));
    let _e479 = smith;
    if (_e479 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e481 = a2_;
    let _e482 = f_3;
    let _e484 = f_3;
    let _e487 = smith;
    let _e490 = nl;
    areaLobe = (((_e481 / ((3.1415927f * _e482) * _e484)) * (0.5f / _e487)) * _e490);
    let _e492 = areaLobe;
    let _e493 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e492 * _e493), 50f))));
    let _e499 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e499);
    let _e501 = areaRough;
    if (_e501 < 1f) {
        let _e503 = (*v_6);
        let _e504 = (*n_10);
        let _e507 = (*n_10)[0u];
        if (abs(_e507) < 0.9f) {
            let _e510 = (*n_10);
            local_15 = normalize(cross(_e510, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e513 = (*n_10);
            local_15 = normalize(cross(_e513, vec3<f32>(0f, 1f, 0f)));
        }
        param_106 = cross(_e503, _e504);
        let _e516 = local_15;
        param_107 = _e516;
        let _e517 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
        areaAcross = _e517;
        let _e518 = (*roughness_5);
        let _e520 = (*roughness_5);
        areaWide = ((2f * _e518) * _e520);
        let _e522 = areaWide;
        let _e523 = nv_1;
        areaNarrow = (_e522 * max(_e523, 0.05f));
        let _e526 = areaAcross;
        let _e527 = areaWide;
        let _e529 = (_e526 / vec3(_e527));
        let _e530 = areaAcross;
        let _e531 = areaMirror;
        let _e533 = areaNarrow;
        let _e535 = (cross(_e530, _e531) / vec3(_e533));
        let _e536 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e529.x, _e529.y, _e529.z), vec3<f32>(_e535.x, _e535.y, _e535.z), vec3<f32>(_e536.x, _e536.y, _e536.z)));
        let _e551 = areaSqueeze;
        let _e552 = (*areaCenter_1);
        let _e554 = areaSqueeze;
        let _e555 = (*areaSide_1);
        let _e557 = areaSqueeze;
        let _e558 = (*areaRise_1);
        param_108 = (_e551 * _e552);
        param_109 = (_e554 * _e555);
        param_110 = (_e557 * _e558);
        let _e560 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_108), (&param_109), (&param_110));
        areaGathered = _e560;
        let _e561 = areaGathered;
        areaShare_1 = length(_e561);
        let _e563 = areaSqueeze;
        let _e564 = l;
        areaToward = (_e563 * _e564);
        let _e566 = areaToward;
        let _e567 = areaToward;
        areaSpread = dot(_e566, _e567);
        let _e570 = areaToward[2u];
        let _e572 = areaWide;
        let _e574 = areaNarrow;
        let _e576 = areaSpread;
        let _e578 = areaSpread;
        areaDensity = (max(_e570, 0f) / ((((3.1415927f * _e572) * _e574) * _e576) * _e578));
        let _e581 = areaShare_1;
        if (_e581 > 0.000000001f) {
            let _e583 = areaShare_1;
            let _e586 = areaGathered[2u];
            let _e587 = areaShare_1;
            let _e589 = areaShare_1;
            param_111 = (_e586 / _e587);
            param_112 = (_e589 / 3.1415927f);
            let _e591 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
            let _e593 = areaLobe;
            let _e594 = areaDensity;
            local_16 = (((_e583 / 3.1415927f) * _e591) * min((_e593 / max(_e594, 0.000000001f)), 1.5f));
        } else {
            local_16 = 0f;
        }
        let _e599 = local_16;
        areaInLobe = _e599;
        let _e600 = areaInLobe;
        let _e601 = areaFilled;
        let _e602 = areaRough;
        areaFilled = mix(_e600, _e601, _e602);
    }
    let _e604 = vh;
    schlick = pow((1f - _e604), 5f);
    let _e607 = schlick;
    let _e612 = (*base_3);
    let _e613 = schlick;
    let _e616 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e607)))), mix(_e612, vec3<f32>(1f, 1f, 1f), vec3(_e613)), vec3(_e616));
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

    let _e325 = (*at_5);
    (*at_5) = clamp(_e325, 0f, 8f);
    let _e327 = (*at_5);
    k_2 = min(i32(_e327), 7i);
    let _e330 = k_2;
    if (_e330 == 0i) {
        local_17 = 0f;
    } else {
        let _e332 = k_2;
        if (_e332 <= 4i) {
            let _e334 = k_2;
            let _e337 = (*smokeNear)[(_e334 - 1i)];
            local_18 = _e337;
        } else {
            let _e338 = k_2;
            let _e341 = (*smokeFar)[(_e338 - 5i)];
            local_18 = _e341;
        }
        let _e342 = local_18;
        local_17 = _e342;
    }
    let _e343 = local_17;
    before_1 = _e343;
    let _e344 = k_2;
    if (_e344 < 4i) {
        let _e346 = k_2;
        let _e348 = (*smokeNear)[_e346];
        local_19 = _e348;
    } else {
        let _e349 = k_2;
        let _e352 = (*smokeFar)[(_e349 - 4i)];
        local_19 = _e352;
    }
    let _e353 = local_19;
    smokeAfter = _e353;
    let _e354 = before_1;
    let _e355 = smokeAfter;
    let _e356 = (*at_5);
    let _e357 = k_2;
    return exp(-(mix(_e354, _e355, (_e356 - f32(_e357)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e317 = (*index_2);
    let _e319 = (*index_2);
    let _e323 = textureLoad(localLightDataTexture, vec2<i32>((_e317 & 255i), (_e319 >> u32(8i))), 0i);
    return _e323;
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
    var phi_2842_: bool;
    var phi_2861_: bool;

    let _e344 = unnamed_1.localLights[1i][3u];
    let _e346 = (*i_5);
    let _e350 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e344) + (3i * (_e346 - i32(_e350))));
    let _e355 = (*ray_2);
    let _e357 = smokeMore;
    param_113 = (_e357 + 1i);
    let _e359 = lightTexel_u0028_i1_u003b((&param_113));
    let _e362 = smokeMore;
    param_114 = (_e362 + 2i);
    let _e364 = lightTexel_u0028_i1_u003b((&param_114));
    at_6 = ((length(_e355) - _e359.w) * _e364.w);
    let _e367 = at_6;
    if (_e367 <= 0f) {
        return 1f;
    }
    let _e369 = (*ray_2);
    let _e371 = (*ray_2)[0u];
    let _e374 = (*ray_2)[1u];
    let _e378 = (*ray_2)[2u];
    o_1 = (_e369 / vec3(max(((abs(_e371) + abs(_e374)) + abs(_e378)), 0.000000001f)));
    let _e385 = o_1[2u];
    if (_e385 >= 0f) {
        let _e387 = o_1;
        local_20 = _e387.xy;
    } else {
        let _e389 = o_1;
        let _e395 = o_1[0u];
        let _e399 = o_1[1u];
        local_20 = ((vec2(1f) - abs(_e389.yx)) * vec2<f32>(select(-1f, 1f, (_e395 >= 0f)), select(-1f, 1f, (_e399 >= 0f))));
    }
    let _e404 = local_20;
    q_2 = _e404;
    let _e405 = q_2;
    uv_5 = ((((_e405 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e412 = uv_5;
    first_1 = floor(_e412);
    let _e414 = uv_5;
    let _e415 = first_1;
    f_4 = (_e414 - _e415);
    let _e420 = unnamed_1.smokeMap[3i][0u];
    let _e422 = (*smokeSlot);
    let _e435 = unnamed_1.smokeMap[3i][1u];
    let _e437 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e420) + (128i * (_e422 - (i32(floor((f32(_e422) / f32(2i)))) * 2i)))), (i32(_e435) + (64i * (_e437 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e442 = n_11;
        if (_e442 < 4i) {
            let _e444 = n_11;
            let _e446 = n_11;
            smokeStep = vec2<i32>((_e444 & 1i), (_e446 >> u32(1i)));
            let _e450 = first_1;
            let _e452 = smokeStep;
            texel_1 = (vec2<i32>(_e450) + _e452);
            let _e455 = smokeStep[0u];
            if (_e455 == 1i) {
                let _e458 = f_4[0u];
                local_21 = _e458;
            } else {
                let _e460 = f_4[0u];
                local_21 = (1f - _e460);
            }
            let _e462 = local_21;
            let _e464 = smokeStep[1u];
            if (_e464 == 1i) {
                let _e467 = f_4[1u];
                local_22 = _e467;
            } else {
                let _e469 = f_4[1u];
                local_22 = (1f - _e469);
            }
            let _e471 = local_22;
            share_1 = (_e462 * _e471);
            let _e474 = texel_1[0u];
            let _e475 = (_e474 < 0i);
            phi_2842_ = _e475;
            if !(_e475) {
                let _e478 = texel_1[0u];
                phi_2842_ = (_e478 > 63i);
            }
            let _e481 = phi_2842_;
            if _e481 {
                let _e483 = texel_1[0u];
                let _e486 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e483, 0i, 63i), (63i - _e486));
            }
            let _e490 = texel_1[1u];
            let _e491 = (_e490 < 0i);
            phi_2861_ = _e491;
            if !(_e491) {
                let _e494 = texel_1[1u];
                phi_2861_ = (_e494 > 63i);
            }
            let _e497 = phi_2861_;
            if _e497 {
                let _e499 = texel_1[0u];
                let _e502 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e499), clamp(_e502, 0i, 63i));
            }
            let _e505 = origin_1;
            let _e506 = texel_1;
            texel_1 = (_e505 + (clamp(_e506, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e510 = share_1;
            let _e511 = texel_1;
            let _e512 = textureLoad(localLightDataTexture, _e511, 0i);
            let _e514 = smokeNear_1;
            smokeNear_1 = (_e514 + (_e512 * _e510));
            let _e516 = share_1;
            let _e517 = texel_1;
            let _e519 = textureLoad(localLightDataTexture, (_e517 + vec2<i32>(1i, 0i)), 0i);
            let _e521 = smokeFar_1;
            smokeFar_1 = (_e521 + (_e519 * _e516));
            continue;
        } else {
            break;
        }
        continuing {
            let _e523 = n_11;
            n_11 = (_e523 + 1i);
        }
    }
    let _e525 = smokeNear_1;
    param_115 = _e525;
    let _e526 = smokeFar_1;
    param_116 = _e526;
    let _e527 = at_6;
    param_117 = _e527;
    let _e528 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_115), (&param_116), (&param_117));
    return _e528;
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_23: f32;

    let _e318 = (*gap_2);
    if (_e318 <= 0f) {
        local_23 = 1f;
    } else {
        let _e320 = (*gap_2);
        let _e322 = lightDepth;
        local_23 = exp((-(_e320) / max(_e322, 0.000001f)));
    }
    let _e326 = local_23;
    return _e326;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e316 = lightDepth;
    return (_e316 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_7: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;
    var param_121: i32;

    let _e325 = unnamed_1.localLights[0i][0u];
    let _e328 = (*tile_1);
    at_7 = ((4i * i32(_e325)) + (4i * _e328));
    let _e331 = at_7;
    param_118 = _e331;
    let _e332 = lightTexel_u0028_i1_u003b((&param_118));
    let _e333 = at_7;
    param_119 = (_e333 + 1i);
    let _e335 = lightTexel_u0028_i1_u003b((&param_119));
    let _e336 = at_7;
    param_120 = (_e336 + 2i);
    let _e338 = lightTexel_u0028_i1_u003b((&param_120));
    let _e339 = at_7;
    param_121 = (_e339 + 3i);
    let _e341 = lightTexel_u0028_i1_u003b((&param_121));
    return mat4x4<f32>(vec4<f32>(_e332.x, _e332.y, _e332.z, _e332.w), vec4<f32>(_e335.x, _e335.y, _e335.z, _e335.w), vec4<f32>(_e338.x, _e338.y, _e338.z, _e338.w), vec4<f32>(_e341.x, _e341.y, _e341.z, _e341.w));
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
    var phi_4328_: bool;
    var phi_4339_: bool;

    let _e365 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e365));
    let _e369 = size_4[0u];
    tile_2 = vec2((_e369 / 6f));
    let _e372 = (*setting);
    slot = (i32(_e372) - 1i);
    let _e376 = size_4[1u];
    let _e378 = tile_2[1u];
    rows = i32(((_e376 / _e378) + 0.5f));
    let _e382 = (*distanceToLight);
    let _e385 = tile_2[0u];
    footprint = ((2f * _e382) / _e385);
    let _e387 = (*shadowSpread);
    let _e388 = footprint;
    footprint = (_e388 * _e387);
    let _e390 = surfaceNormal_1;
    param_122 = _e390;
    param_123 = vec3<f32>(0f, 1f, 0f);
    let _e391 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_122), (&param_123));
    normal = _e391;
    let _e392 = normal;
    let _e393 = (*l_1);
    nl_1 = dot(_e392, _e393);
    let _e395 = nl_1;
    if (_e395 < 0f) {
        let _e397 = normal;
        normal = -(_e397);
    }
    let _e399 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e399 > 1f));
    let _e402 = world_1;
    let _e403 = shadowOffset;
    let _e405 = footprint;
    let _e406 = normal;
    let _e407 = nl_1;
    let _e408 = nl_1;
    let _e414 = towardLight;
    let _e415 = (*l_1);
    receiver = ((_e402 + _e403) + (((_e406 * sqrt(max(0f, (1f - (_e407 * _e408))))) + (_e415 * _e414)) * _e405));
    let _e420 = (*spot);
    if _e420 {
        local_24 = 0i;
    } else {
        let _e421 = receiver;
        let _e422 = (*position);
        param_124 = (_e421 - _e422);
        let _e424 = pointFace_u0028_vf3_u003b((&param_124));
        local_24 = _e424;
    }
    let _e425 = local_24;
    face_3 = _e425;
    let _e426 = slot;
    let _e427 = rows;
    let _e429 = face_3;
    let _e431 = slot;
    let _e432 = rows;
    cell_2 = vec2<i32>(((_e426 / _e427) + _e429), (_e431 - (i32(floor((f32(_e431) / f32(_e432)))) * _e432)));
    let _e442 = cell_2[1u];
    let _e445 = cell_2[0u];
    param_125 = ((6i * _e442) + _e445);
    let _e447 = localShadowMatrix_u0028_i1_u003b((&param_125));
    let _e448 = receiver;
    clip_3 = (_e447 * vec4<f32>(_e448.x, _e448.y, _e448.z, 1f));
    let _e455 = clip_3[3u];
    if (_e455 <= 0f) {
        return 1f;
    }
    let _e457 = clip_3;
    let _e460 = clip_3[3u];
    p_5 = (_e457.xyz / vec3(_e460));
    let _e464 = p_5[2u];
    let _e465 = (_e464 < 0f);
    phi_4328_ = _e465;
    if !(_e465) {
        let _e468 = p_5[2u];
        phi_4328_ = (_e468 > 1f);
    }
    let _e471 = phi_4328_;
    phi_4339_ = _e471;
    if !(_e471) {
        let _e473 = p_5;
        phi_4339_ = any((abs(_e473.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e479 = phi_4339_;
    if _e479 {
        return 1f;
    }
    let _e480 = p_5;
    uv_6 = ((_e480.xy * 0.5f) + vec2(0.5f));
    let _e486 = uv_6[1u];
    uv_6[1u] = (1f - _e486);
    let _e489 = uv_6;
    let _e490 = tile_2;
    texel_2 = ((_e489 * _e490) - vec2(0.5f));
    let _e494 = texel_2;
    first_2 = (floor(_e494) + vec2(0.5f));
    let _e498 = tile_2;
    let _e499 = cell_2;
    origin_2 = (_e498 * vec2<f32>(_e499));
    let _e502 = origin_2;
    let _e503 = first_2;
    let _e504 = tile_2;
    let _e509 = size_4;
    lo_3 = ((_e502 + clamp(_e503, vec2<f32>(0.5f, 0.5f), (_e504 - vec2(0.5f)))) / _e509);
    let _e511 = origin_2;
    let _e512 = first_2;
    let _e515 = tile_2;
    let _e520 = size_4;
    hi_3 = ((_e511 + clamp((_e512 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e515 - vec2(0.5f)))) / _e520);
    let _e522 = texel_2;
    f_5 = fract(_e522);
    let _e525 = p_5[2u];
    z = (_e525 - 0.0000005f);
    let _e527 = lo_3;
    let _e528 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e527, 0f);
    let _e531 = hi_3[0u];
    let _e533 = lo_3[1u];
    let _e535 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e531, _e533), 0f);
    let _e538 = lo_3[0u];
    let _e540 = hi_3[1u];
    let _e542 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e538, _e540), 0f);
    let _e544 = hi_3;
    let _e545 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e544, 0f);
    storedDepth = vec4<f32>(_e528.x, _e535.x, _e542.x, _e545.x);
    let _e548 = entersSurface_u0028_();
    lightEnters = _e548;
    let _e549 = lightEnters;
    if _e549 {
        let _e551 = cell_2[1u];
        let _e554 = cell_2[0u];
        param_126 = ((6i * _e551) + _e554);
        let _e556 = localShadowMatrix_u0028_i1_u003b((&param_126));
        m = _e556;
        let _e559 = m[0][2u];
        let _e562 = m[1][2u];
        let _e565 = m[2][2u];
        alongZ = vec3<f32>(_e559, _e562, _e565);
        let _e569 = m[0][3u];
        let _e572 = m[1][3u];
        let _e575 = m[2][3u];
        alongW = vec3<f32>(_e569, _e572, _e575);
        let _e577 = alongZ;
        let _e578 = alongW;
        let _e580 = alongW;
        let _e581 = alongW;
        slope = (dot(_e577, _e578) / dot(_e580, _e581));
        let _e586 = m[3][2u];
        let _e587 = slope;
        let _e590 = m[3][3u];
        start_1 = (_e586 - (_e587 * _e590));
        let _e594 = clip_3[3u];
        let _e595 = start_1;
        let _e596 = storedDepth;
        let _e597 = slope;
        gap_3 = (vec4(_e594) - (vec4(_e595) / min((_e596 - vec4(_e597)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e606 = gap_3[0u];
        param_127 = _e606;
        let _e607 = pastOccluder_u0028_f1_u003b((&param_127));
        a_4 = _e607;
        let _e609 = gap_3[1u];
        param_128 = _e609;
        let _e610 = pastOccluder_u0028_f1_u003b((&param_128));
        b_2 = _e610;
        let _e612 = gap_3[2u];
        param_129 = _e612;
        let _e613 = pastOccluder_u0028_f1_u003b((&param_129));
        c_8 = _e613;
        let _e615 = gap_3[3u];
        param_130 = _e615;
        let _e616 = pastOccluder_u0028_f1_u003b((&param_130));
        d_7 = _e616;
    } else {
        let _e617 = z;
        let _e619 = storedDepth[0u];
        a_4 = step(_e617, _e619);
        let _e621 = z;
        let _e623 = storedDepth[1u];
        b_2 = step(_e621, _e623);
        let _e625 = z;
        let _e627 = storedDepth[2u];
        c_8 = step(_e625, _e627);
        let _e629 = z;
        let _e631 = storedDepth[3u];
        d_7 = step(_e629, _e631);
    }
    let _e633 = a_4;
    let _e634 = b_2;
    let _e636 = f_5[0u];
    let _e638 = c_8;
    let _e639 = d_7;
    let _e641 = f_5[0u];
    let _e644 = f_5[1u];
    let _e646 = (*setting);
    return mix(mix(mix(_e633, _e634, _e636), mix(_e638, _e639, _e641), _e644), 1f, fract(_e646));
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

    let _e340 = (*v_7);
    let _e341 = (*l_2);
    param_131 = (_e340 + _e341);
    let _e343 = (*n_12);
    param_132 = _e343;
    let _e344 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    h_4 = _e344;
    let _e345 = (*n_12);
    let _e346 = (*l_2);
    nl_2 = clamp(dot(_e345, _e346), 0f, 1f);
    let _e349 = (*n_12);
    let _e350 = (*v_7);
    nv_2 = clamp(dot(_e349, _e350), 0f, 1f);
    let _e353 = (*n_12);
    let _e354 = h_4;
    nh_1 = clamp(dot(_e353, _e354), 0f, 1f);
    let _e357 = (*v_7);
    let _e358 = h_4;
    vh_1 = clamp(dot(_e357, _e358), 0f, 1f);
    let _e361 = (*roughness_6);
    let _e362 = (*roughness_6);
    alpha = (_e361 * _e362);
    let _e364 = alpha;
    let _e365 = alpha;
    a2_1 = (_e364 * _e365);
    let _e367 = nh_1;
    let _e368 = nh_1;
    let _e371 = a2_1;
    let _e372 = nh_1;
    let _e374 = nh_1;
    f_6 = ((1f - (_e367 * _e368)) + ((_e371 * _e372) * _e374));
    let _e377 = a2_1;
    let _e378 = f_6;
    let _e380 = f_6;
    distribution = (_e377 / ((3.1415927f * _e378) * _e380));
    let _e383 = nl_2;
    let _e384 = nv_2;
    let _e385 = nv_2;
    let _e387 = a2_1;
    let _e390 = a2_1;
    let _e394 = nv_2;
    let _e395 = nl_2;
    let _e396 = nl_2;
    let _e398 = a2_1;
    let _e401 = a2_1;
    smith_1 = ((_e383 * sqrt((((_e384 * _e385) * (1f - _e387)) + _e390))) + (_e394 * sqrt((((_e395 * _e396) * (1f - _e398)) + _e401))));
    let _e406 = smith_1;
    if (_e406 > 0f) {
        let _e408 = (*highlight_1);
        let _e409 = distribution;
        let _e411 = smith_1;
        local_25 = ((_e408 * _e409) * (0.5f / _e411));
    } else {
        local_25 = 0f;
    }
    let _e414 = local_25;
    specular = _e414;
    let _e415 = vh_1;
    schlick_1 = pow((1f - _e415), 5f);
    let _e418 = (*base_4);
    let _e421 = specular;
    let _e423 = schlick_1;
    dielectric = mix((_e418 / vec3(3.1415927f)), vec3(_e421), vec3((1f * (0.04f + (0.96f * _e423)))));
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

    let _e320 = (*scatter)[0u];
    let _e322 = (*scatter)[1u];
    let _e324 = (*scatter)[2u];
    mostScatter = max(_e320, max(_e322, _e324));
    let _e327 = (*shadow_1);
    let _e330 = mostScatter;
    let _e331 = (*scatter);
    return pow(vec3(max(_e327, 0.00001f)), clamp((vec3(_e330) / max(_e331, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e338 = (*v_8);
    let _e339 = (*l_3);
    param_133 = (_e338 + _e339);
    let _e341 = (*n_13);
    param_134 = _e341;
    let _e342 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    h_5 = _e342;
    let _e343 = (*n_13);
    let _e344 = (*l_3);
    let _e347 = (*smoothNormal);
    let _e348 = (*l_3);
    let _e351 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e343, _e344)), vec3(dot(_e347, _e348)), min((_e351 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e355 = facing_1;
    let _e356 = (*scatter_1);
    let _e358 = (*scatter_1);
    wrapLight = clamp(((_e355 + _e356) / (vec3(1f) + _e358)), vec3(0f), vec3(1f));
    let _e365 = wrapLight;
    let _e367 = (*scatter_1);
    let _e371 = (*scatter_1);
    let _e375 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e365, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e367)) * (vec3(2f) + _e371)) / (vec3(2f) + (_e375 * 2f)));
    let _e380 = (*v_8);
    let _e381 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e380, _e381), 0f, 1f)), 5f))));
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
    let _e318 = (*width_1);
    let _e320 = (*offset);
    let _e322 = (*offset);
    let _e324 = (*width_1);
    let _e325 = (*width_1);
    return ((0.3989423f / _e318) * exp((((-0.5f * _e320) * _e322) / (_e324 * _e325))));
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

    let _e352 = (*highlight_3);
    (*highlight_3) = (_e352 * 1f);
    let _e354 = (*t_2);
    let _e355 = (*l_4);
    sinL = clamp(dot(_e354, _e355), -1f, 1f);
    let _e358 = (*t_2);
    let _e359 = (*v_9);
    sinV = clamp(dot(_e358, _e359), -1f, 1f);
    let _e362 = sinV;
    let _e364 = sinL;
    cosD = cos((0.5f * abs((asin(_e362) - asin(_e364)))));
    let _e370 = (*l_4);
    let _e371 = sinL;
    let _e372 = (*t_2);
    lAcross = (_e370 - (_e372 * _e371));
    let _e375 = (*v_9);
    let _e376 = sinV;
    let _e377 = (*t_2);
    vAcross = (_e375 - (_e377 * _e376));
    let _e380 = lAcross;
    let _e381 = vAcross;
    let _e383 = lAcross;
    let _e384 = lAcross;
    let _e386 = vAcross;
    let _e387 = vAcross;
    cosPhi = (dot(_e380, _e381) * inverseSqrt(((dot(_e383, _e384) * dot(_e386, _e387)) + 0.000001f)));
    let _e393 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e393)), 0f, 1f));
    let _e398 = (*roughness_8);
    let _e399 = (*roughness_8);
    width_2 = max((_e398 * _e399), 0.03f);
    let _e404 = unnamed.drawFiber[1u];
    scaleLean = _e404;
    let _e405 = sinL;
    let _e406 = sinV;
    sinSum = (_e405 + _e406);
    let _e408 = (*v_9);
    let _e409 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e408, _e409))), 0f, 1f))), 5f);
    let _e417 = (*base_6);
    hairPigment = clamp(_e417, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e419 = (*highlight_3);
    let _e420 = sinSum;
    let _e421 = scaleLean;
    let _e424 = width_2;
    param_142 = _e424;
    param_143 = (_e420 + (2f * _e421));
    let _e425 = strandLobe_u0028_f1_u003b_f1_u003b((&param_142), (&param_143));
    let _e428 = cosHalf;
    let _e430 = grazeWeight;
    light_6 = vec3(((((_e419 * _e425) * 0.25f) * _e428) * (0.0465f + (0.9535f * _e430))));
    let _e435 = cosD;
    let _e437 = cosD;
    bentIndex = ((1.19f / _e435) + (0.36f * _e437));
    let _e440 = cosPhi;
    let _e443 = bentIndex;
    let _e446 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e440)) / _e443)) * _e446);
    let _e448 = cosD;
    let _e449 = h_6;
    let _e450 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e448 * sqrt(clamp((1f - (_e449 * _e450)), 0f, 1f)))), 5f))));
    let _e461 = hairPigment;
    let _e462 = h_6;
    let _e463 = h_6;
    let _e465 = bentIndex;
    let _e466 = bentIndex;
    let _e473 = cosD;
    passOnce = pow(_e461, vec3(((0.5f * sqrt(clamp((1f - ((_e462 * _e463) / (_e465 * _e466))), 0f, 1f))) / _e473)));
    let _e479 = unnamed.drawFiber[0u];
    let _e480 = width_2;
    let _e482 = sinSum;
    let _e483 = scaleLean;
    param_144 = (0.5f * _e480);
    param_145 = (_e482 - _e483);
    let _e485 = strandLobe_u0028_f1_u003b_f1_u003b((&param_144), (&param_145));
    let _e487 = cosPhi;
    let _e492 = passIn;
    let _e494 = passIn;
    let _e496 = passOnce;
    let _e498 = light_6;
    light_6 = (_e498 + (_e496 * ((((_e479 * _e485) * exp(((-3.65f * _e487) - 3.98f))) * _e492) * _e494)));
    let _e500 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e500)), 5f))));
    let _e507 = (*highlight_3);
    let _e508 = width_2;
    let _e510 = sinSum;
    let _e511 = scaleLean;
    param_146 = (2f * _e508);
    param_147 = (_e510 - (4f * _e511));
    let _e514 = strandLobe_u0028_f1_u003b_f1_u003b((&param_146), (&param_147));
    let _e516 = cosPhi;
    let _e521 = edge_2;
    let _e523 = edge_2;
    let _e525 = edge_2;
    let _e528 = hairPigment;
    let _e529 = cosD;
    let _e534 = light_6;
    light_6 = (_e534 + (pow(_e528, vec3((0.8f / _e529))) * (((((_e507 * _e514) * exp(((17f * _e516) - 16.78f))) * _e521) * _e523) * (1f - _e525))));
    let _e536 = vAcross;
    param_148 = _e536;
    let _e537 = (*v_9);
    param_149 = _e537;
    let _e538 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    facing_2 = _e538;
    let _e539 = facing_2;
    let _e540 = (*l_4);
    wrapLight_1 = clamp(((dot(_e539, _e540) + 1f) * 0.25f), 0f, 1f);
    let _e545 = hairPigment;
    pigmentLuma = max(dot(_e545, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e548 = hairPigment;
    let _e550 = wrapLight_1;
    let _e554 = hairPigment;
    let _e555 = pigmentLuma;
    let _e558 = (*shadow_2);
    let _e563 = light_6;
    light_6 = (_e563 + (((sqrt(_e548) * _e550) / vec3(3.1415927f)) * pow((_e554 / vec3(_e555)), vec3((1f - _e558)))));
    let _e565 = light_6;
    return (max(_e565, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var phi_1810_: bool;
    var phi_1818_: bool;
    var phi_1864_: bool;
    var phi_1996_: bool;
    var phi_2003_: bool;

    let _e349 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e349;
    let _e350 = reach_3;
    let _e352 = (NO_CONTACT_SHADOWS || (_e350 <= 0f));
    phi_1810_ = _e352;
    if !(_e352) {
        let _e356 = unnamed.drawLayers[1u];
        phi_1810_ = (_e356 > 0.5f);
    }
    let _e359 = phi_1810_;
    phi_1818_ = _e359;
    if !(_e359) {
        let _e361 = (*n_14);
        let _e362 = (*l_5);
        phi_1818_ = (dot(_e361, _e362) <= 0f);
    }
    let _e366 = phi_1818_;
    if _e366 {
        return 1f;
    }
    let _e367 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e367));
    let _e371 = unnamed_1.cameraViewProjection;
    let _e372 = (*p_6);
    origin_3 = (_e371 * vec4<f32>(_e372.x, _e372.y, _e372.z, 1f));
    let _e379 = unnamed_1.cameraViewProjection;
    let _e380 = (*l_5);
    let _e381 = reach_3;
    let _e382 = (_e380 * _e381);
    delta = (_e379 * vec4<f32>(_e382.x, _e382.y, _e382.z, 0f));
    let _e388 = origin_3;
    let _e389 = delta;
    end = (_e388 + _e389);
    let _e392 = origin_3[3u];
    let _e393 = (_e392 <= 0f);
    phi_1864_ = _e393;
    if !(_e393) {
        let _e396 = end[3u];
        phi_1864_ = (_e396 <= 0f);
    }
    let _e399 = phi_1864_;
    if _e399 {
        return 1f;
    }
    let _e400 = origin_3;
    let _e403 = origin_3[3u];
    screen = (_e400.xy / vec2(_e403));
    let _e406 = end;
    let _e409 = end[3u];
    let _e412 = screen;
    let _e414 = size_5;
    pixels = length((((_e406.xy / vec2(_e409)) - _e412) * (_e414 * 0.5f)));
    let _e418 = pixels;
    if (_e418 <= 1f) {
        return 1f;
    }
    let _e420 = pixels;
    weight_1 = smoothstep(1f, 4f, _e420);
    let _e422 = (*dpdx_);
    let _e423 = (*dpdy_);
    plane = cross(_e422, _e423);
    let _e425 = plane;
    let _e426 = plane;
    area = dot(_e425, _e426);
    let _e428 = area;
    if (_e428 > 0.00000000000000000001f) {
        let _e430 = plane;
        let _e431 = area;
        local_26 = (_e430 * inverseSqrt(_e431));
    } else {
        let _e434 = (*n_14);
        local_26 = _e434;
    }
    let _e435 = local_26;
    plane = _e435;
    let _e436 = plane;
    let _e437 = (*l_5);
    if (dot(_e436, _e437) < 0f) {
        let _e440 = plane;
        plane = -(_e440);
    }
    let _e442 = reach_3;
    let _e444 = (*dpdx_);
    let _e446 = (*dpdy_);
    clearance = max((0.01f * _e442), (0.1f * min(length(_e444), length(_e446))));
    let _e451 = origin_3;
    let _e453 = unnamed_1.cameraViewProjection;
    let _e454 = plane;
    let _e455 = reach_3;
    let _e457 = (_e454 * (0.02f * _e455));
    start_2 = (_e451 + (_e453 * vec4<f32>(_e457.x, _e457.y, _e457.z, 0f)));
    k_3 = 1i;
    loop {
        let _e464 = k_3;
        if (_e464 <= 8i) {
            let _e466 = k_3;
            t_3 = (f32(_e466) / 8f);
            let _e469 = start_2;
            let _e470 = delta;
            let _e471 = t_3;
            clip_4 = (_e469 + (_e470 * _e471));
            let _e475 = clip_4[3u];
            if (_e475 <= 0f) {
                break;
            }
            let _e477 = clip_4;
            let _e480 = clip_4[3u];
            ndc_5 = (_e477.xyz / vec3(_e480));
            let _e483 = ndc_5;
            let _e487 = any((abs(_e483.xy) > vec2<f32>(1f, 1f)));
            phi_1996_ = _e487;
            if !(_e487) {
                let _e490 = ndc_5[2u];
                phi_1996_ = (_e490 < 0f);
            }
            let _e493 = phi_1996_;
            phi_2003_ = _e493;
            if !(_e493) {
                let _e496 = ndc_5[2u];
                phi_2003_ = (_e496 > 1f);
            }
            let _e499 = phi_2003_;
            if _e499 {
                break;
            }
            let _e500 = ndc_5;
            let _e505 = size_5;
            let _e507 = size_5;
            let _e514 = size_5;
            uv_7 = ((floor(clamp((((_e500.xy * 0.5f) + vec2(0.5f)) * _e505), vec2<f32>(0f, 0f), (_e507 - vec2(1f)))) + vec2(0.5f)) / _e514);
            let _e516 = uv_7;
            center_1 = ((_e516 * 2f) - vec2(1f));
            let _e521 = uv_7[1u];
            uv_7[1u] = (1f - _e521);
            let _e524 = uv_7;
            let _e525 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e524, 0f);
            d_8 = _e525.x;
            let _e527 = d_8;
            let _e529 = ndc_5[2u];
            if (_e527 <= _e529) {
                continue;
            }
            let _e531 = uv_7;
            let _e532 = size_5;
            let _e534 = gl_FragCoord_1;
            offset_1 = ((_e531 * _e532) - _e534.xy);
            let _e538 = gl_FragCoord_1[2u];
            let _e539 = (*depthSlope);
            let _e540 = offset_1;
            expected = (_e538 + dot(_e539, _e540));
            let _e543 = d_8;
            let _e544 = expected;
            let _e548 = gl_FragCoord_1[2u];
            let _e552 = offset_1[0u];
            let _e556 = offset_1[1u];
            if (abs((_e543 - _e544)) <= ((0.0000001f + (0.000002f * _e548)) * ((1f + abs(_e552)) + abs(_e556)))) {
                continue;
            }
            let _e562 = unnamed_1.cameraInverse;
            let _e563 = center_1;
            let _e564 = d_8;
            hit_2 = (_e562 * vec4<f32>(_e563.x, _e563.y, _e564, 1f));
            let _e570 = hit_2[3u];
            let _e571 = hit_2;
            let _e574 = (_e571.xyz / vec3(_e570));
            hit_2[0u] = _e574.x;
            hit_2[1u] = _e574.y;
            hit_2[2u] = _e574.z;
            let _e581 = hit_2;
            let _e583 = (*p_6);
            let _e585 = plane;
            let _e587 = clearance;
            if (dot((_e581.xyz - _e583), _e585) <= _e587) {
                continue;
            }
            let _e589 = (*p_6);
            let _e590 = plane;
            let _e592 = (*l_5);
            let _e593 = t_3;
            let _e596 = reach_3;
            q_3 = (_e589 + (((_e590 * 0.02f) + (_e592 * _e593)) * _e596));
            let _e600 = unnamed.camera;
            let _e602 = q_3;
            let _e605 = unnamed.camera;
            let _e607 = hit_2;
            gap_4 = (distance(_e600.xyz, _e602) - distance(_e605.xyz, _e607.xyz));
            let _e611 = gap_4;
            let _e612 = reach_3;
            let _e615 = gap_4;
            let _e616 = reach_3;
            if ((_e611 > (0.01f * _e612)) && (_e615 < _e616)) {
                let _e619 = k_3;
                let _e623 = weight_1;
                return mix(1f, (f32((_e619 - 1i)) / 8f), _e623);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e625 = k_3;
            k_3 = (_e625 + 1i);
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

    let _e413 = (*i_6);
    let _e416 = unnamed_1.cascadeTexels[_e413];
    texel_3 = _e416;
    let _e419 = unnamed_1.cascadeView[3u];
    count_3 = _e419;
    let _e420 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e420).y);
    let _e426 = unnamed_1.cascadeSettings[1u];
    let _e427 = texel_3;
    let _e428 = size_6;
    let _e431 = size_6;
    radius = max((_e426 / (_e427 * _e428)), (1.5f / _e431));
    let _e434 = (*i_6);
    let _e437 = unnamed_1.cascadeMatrices[_e434];
    m_1 = _e437;
    let _e438 = m_1;
    let _e439 = (*p_7);
    let _e440 = (*n_15);
    let _e441 = texel_3;
    let _e444 = (_e439 + (_e440 * (1.4f * _e441)));
    c_9 = (_e438 * vec4<f32>(_e444.x, _e444.y, _e444.z, 1f));
    let _e450 = m_1;
    let _e451 = (*dpdx_1);
    ex = (_e450 * vec4<f32>(_e451.x, _e451.y, _e451.z, 0f)).xyz;
    let _e458 = m_1;
    let _e459 = (*dpdy_1);
    ey = (_e458 * vec4<f32>(_e459.x, _e459.y, _e459.z, 0f)).xyz;
    let _e466 = ex;
    ux = (_e466.xy * 0.5f);
    let _e469 = ey;
    uy = (_e469.xy * 0.5f);
    let _e472 = c_9;
    uv_8 = ((_e472.xy * 0.5f) + vec2(0.5f));
    let _e478 = uv_8[1u];
    uv_8[1u] = (1f - _e478);
    let _e482 = ux[1u];
    ux[1u] = -(_e482);
    let _e486 = uy[1u];
    uy[1u] = -(_e486);
    let _e490 = ux[0u];
    let _e492 = uy[1u];
    let _e495 = ux[1u];
    let _e497 = uy[0u];
    det = ((_e490 * _e492) - (_e495 * _e497));
    let _e500 = det;
    if (abs(_e500) > 0.00000000000001f) {
        let _e504 = ex[2u];
        let _e506 = uy[1u];
        let _e509 = ey[2u];
        let _e511 = ux[1u];
        let _e515 = ey[2u];
        let _e517 = ux[0u];
        let _e520 = ex[2u];
        let _e522 = uy[0u];
        let _e526 = det;
        local_27 = (vec2<f32>(((_e504 * _e506) - (_e509 * _e511)), ((_e515 * _e517) - (_e520 * _e522))) / vec2(_e526));
    } else {
        local_27 = vec2<f32>(0f, 0f);
    }
    let _e529 = local_27;
    slope_1 = _e529;
    let _e530 = radius;
    let _e532 = texel_3;
    let _e534 = size_6;
    let _e536 = (*i_6);
    let _e539 = unnamed_1.cascadeDepths[_e536];
    limit_2 = ((((4f * _e530) * _e532) * _e534) / _e539);
    let _e542 = c_9[2u];
    let _e543 = texel_3;
    let _e545 = (*i_6);
    let _e548 = unnamed_1.cascadeDepths[_e545];
    let _e551 = slope_1;
    let _e553 = size_6;
    let _e555 = limit_2;
    z_1 = ((_e542 - ((0.6f * _e543) / _e548)) - min((length(_e551) / _e553), _e555));
    let _e558 = size_6;
    lo_4 = vec2((0.5f / _e558));
    let _e561 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e561);
    v_10 = 0f;
    let _e563 = entersSurface_u0028_();
    lightEnters_1 = _e563;
    let _e564 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e564);
    let _e566 = uv_8;
    let _e567 = offset_2;
    let _e569 = lo_4;
    let _e570 = hi_4;
    q_4 = clamp((_e566 + _e567), _e569, _e570);
    let _e572 = z_1;
    let _e573 = slope_1;
    let _e574 = offset_2;
    let _e576 = limit_2;
    let _e578 = limit_2;
    plane_1 = (_e572 + clamp(dot(_e573, _e574), -(_e576), _e578));
    let _e581 = (*i_6);
    let _e584 = q_4[0u];
    let _e586 = count_3;
    let _e589 = q_4[1u];
    let _e591 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e581) + _e584) / _e586), _e589), 0f);
    d_9 = _e591.x;
    let _e593 = lightEnters_1;
    if _e593 {
        let _e594 = plane_1;
        let _e595 = d_9;
        let _e597 = (*i_6);
        let _e600 = unnamed_1.cascadeDepths[_e597];
        param_150 = ((_e594 - _e595) * _e600);
        let _e602 = pastOccluder_u0028_f1_u003b((&param_150));
        local_28 = _e602;
    } else {
        let _e603 = plane_1;
        let _e604 = d_9;
        local_28 = step(_e603, _e604);
    }
    let _e606 = local_28;
    let _e607 = v_10;
    v_10 = (_e607 + _e606);
    let _e609 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e609);
    let _e611 = uv_8;
    let _e612 = offset_3;
    let _e614 = lo_4;
    let _e615 = hi_4;
    q_5 = clamp((_e611 + _e612), _e614, _e615);
    let _e617 = z_1;
    let _e618 = slope_1;
    let _e619 = offset_3;
    let _e621 = limit_2;
    let _e623 = limit_2;
    plane_2 = (_e617 + clamp(dot(_e618, _e619), -(_e621), _e623));
    let _e626 = (*i_6);
    let _e629 = q_5[0u];
    let _e631 = count_3;
    let _e634 = q_5[1u];
    let _e636 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e626) + _e629) / _e631), _e634), 0f);
    d_10 = _e636.x;
    let _e638 = lightEnters_1;
    if _e638 {
        let _e639 = plane_2;
        let _e640 = d_10;
        let _e642 = (*i_6);
        let _e645 = unnamed_1.cascadeDepths[_e642];
        param_151 = ((_e639 - _e640) * _e645);
        let _e647 = pastOccluder_u0028_f1_u003b((&param_151));
        local_29 = _e647;
    } else {
        let _e648 = plane_2;
        let _e649 = d_10;
        local_29 = step(_e648, _e649);
    }
    let _e651 = local_29;
    let _e652 = v_10;
    v_10 = (_e652 + _e651);
    let _e654 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e654);
    let _e656 = uv_8;
    let _e657 = offset_4;
    let _e659 = lo_4;
    let _e660 = hi_4;
    q_6 = clamp((_e656 + _e657), _e659, _e660);
    let _e662 = z_1;
    let _e663 = slope_1;
    let _e664 = offset_4;
    let _e666 = limit_2;
    let _e668 = limit_2;
    plane_3 = (_e662 + clamp(dot(_e663, _e664), -(_e666), _e668));
    let _e671 = (*i_6);
    let _e674 = q_6[0u];
    let _e676 = count_3;
    let _e679 = q_6[1u];
    let _e681 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e671) + _e674) / _e676), _e679), 0f);
    d_11 = _e681.x;
    let _e683 = lightEnters_1;
    if _e683 {
        let _e684 = plane_3;
        let _e685 = d_11;
        let _e687 = (*i_6);
        let _e690 = unnamed_1.cascadeDepths[_e687];
        param_152 = ((_e684 - _e685) * _e690);
        let _e692 = pastOccluder_u0028_f1_u003b((&param_152));
        local_30 = _e692;
    } else {
        let _e693 = plane_3;
        let _e694 = d_11;
        local_30 = step(_e693, _e694);
    }
    let _e696 = local_30;
    let _e697 = v_10;
    v_10 = (_e697 + _e696);
    let _e699 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e699);
    let _e701 = uv_8;
    let _e702 = offset_5;
    let _e704 = lo_4;
    let _e705 = hi_4;
    q_7 = clamp((_e701 + _e702), _e704, _e705);
    let _e707 = z_1;
    let _e708 = slope_1;
    let _e709 = offset_5;
    let _e711 = limit_2;
    let _e713 = limit_2;
    plane_4 = (_e707 + clamp(dot(_e708, _e709), -(_e711), _e713));
    let _e716 = (*i_6);
    let _e719 = q_7[0u];
    let _e721 = count_3;
    let _e724 = q_7[1u];
    let _e726 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e716) + _e719) / _e721), _e724), 0f);
    d_12 = _e726.x;
    let _e728 = lightEnters_1;
    if _e728 {
        let _e729 = plane_4;
        let _e730 = d_12;
        let _e732 = (*i_6);
        let _e735 = unnamed_1.cascadeDepths[_e732];
        param_153 = ((_e729 - _e730) * _e735);
        let _e737 = pastOccluder_u0028_f1_u003b((&param_153));
        local_31 = _e737;
    } else {
        let _e738 = plane_4;
        let _e739 = d_12;
        local_31 = step(_e738, _e739);
    }
    let _e741 = local_31;
    let _e742 = v_10;
    v_10 = (_e742 + _e741);
    let _e744 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e744);
    let _e746 = uv_8;
    let _e747 = offset_6;
    let _e749 = lo_4;
    let _e750 = hi_4;
    q_8 = clamp((_e746 + _e747), _e749, _e750);
    let _e752 = z_1;
    let _e753 = slope_1;
    let _e754 = offset_6;
    let _e756 = limit_2;
    let _e758 = limit_2;
    plane_5 = (_e752 + clamp(dot(_e753, _e754), -(_e756), _e758));
    let _e761 = (*i_6);
    let _e764 = q_8[0u];
    let _e766 = count_3;
    let _e769 = q_8[1u];
    let _e771 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e761) + _e764) / _e766), _e769), 0f);
    d_13 = _e771.x;
    let _e773 = lightEnters_1;
    if _e773 {
        let _e774 = plane_5;
        let _e775 = d_13;
        let _e777 = (*i_6);
        let _e780 = unnamed_1.cascadeDepths[_e777];
        param_154 = ((_e774 - _e775) * _e780);
        let _e782 = pastOccluder_u0028_f1_u003b((&param_154));
        local_32 = _e782;
    } else {
        let _e783 = plane_5;
        let _e784 = d_13;
        local_32 = step(_e783, _e784);
    }
    let _e786 = local_32;
    let _e787 = v_10;
    v_10 = (_e787 + _e786);
    let _e789 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e789);
    let _e791 = uv_8;
    let _e792 = offset_7;
    let _e794 = lo_4;
    let _e795 = hi_4;
    q_9 = clamp((_e791 + _e792), _e794, _e795);
    let _e797 = z_1;
    let _e798 = slope_1;
    let _e799 = offset_7;
    let _e801 = limit_2;
    let _e803 = limit_2;
    plane_6 = (_e797 + clamp(dot(_e798, _e799), -(_e801), _e803));
    let _e806 = (*i_6);
    let _e809 = q_9[0u];
    let _e811 = count_3;
    let _e814 = q_9[1u];
    let _e816 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e806) + _e809) / _e811), _e814), 0f);
    d_14 = _e816.x;
    let _e818 = lightEnters_1;
    if _e818 {
        let _e819 = plane_6;
        let _e820 = d_14;
        let _e822 = (*i_6);
        let _e825 = unnamed_1.cascadeDepths[_e822];
        param_155 = ((_e819 - _e820) * _e825);
        let _e827 = pastOccluder_u0028_f1_u003b((&param_155));
        local_33 = _e827;
    } else {
        let _e828 = plane_6;
        let _e829 = d_14;
        local_33 = step(_e828, _e829);
    }
    let _e831 = local_33;
    let _e832 = v_10;
    v_10 = (_e832 + _e831);
    let _e834 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e834);
    let _e836 = uv_8;
    let _e837 = offset_8;
    let _e839 = lo_4;
    let _e840 = hi_4;
    q_10 = clamp((_e836 + _e837), _e839, _e840);
    let _e842 = z_1;
    let _e843 = slope_1;
    let _e844 = offset_8;
    let _e846 = limit_2;
    let _e848 = limit_2;
    plane_7 = (_e842 + clamp(dot(_e843, _e844), -(_e846), _e848));
    let _e851 = (*i_6);
    let _e854 = q_10[0u];
    let _e856 = count_3;
    let _e859 = q_10[1u];
    let _e861 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e851) + _e854) / _e856), _e859), 0f);
    d_15 = _e861.x;
    let _e863 = lightEnters_1;
    if _e863 {
        let _e864 = plane_7;
        let _e865 = d_15;
        let _e867 = (*i_6);
        let _e870 = unnamed_1.cascadeDepths[_e867];
        param_156 = ((_e864 - _e865) * _e870);
        let _e872 = pastOccluder_u0028_f1_u003b((&param_156));
        local_34 = _e872;
    } else {
        let _e873 = plane_7;
        let _e874 = d_15;
        local_34 = step(_e873, _e874);
    }
    let _e876 = local_34;
    let _e877 = v_10;
    v_10 = (_e877 + _e876);
    let _e879 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e879);
    let _e881 = uv_8;
    let _e882 = offset_9;
    let _e884 = lo_4;
    let _e885 = hi_4;
    q_11 = clamp((_e881 + _e882), _e884, _e885);
    let _e887 = z_1;
    let _e888 = slope_1;
    let _e889 = offset_9;
    let _e891 = limit_2;
    let _e893 = limit_2;
    plane_8 = (_e887 + clamp(dot(_e888, _e889), -(_e891), _e893));
    let _e896 = (*i_6);
    let _e899 = q_11[0u];
    let _e901 = count_3;
    let _e904 = q_11[1u];
    let _e906 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e896) + _e899) / _e901), _e904), 0f);
    d_16 = _e906.x;
    let _e908 = lightEnters_1;
    if _e908 {
        let _e909 = plane_8;
        let _e910 = d_16;
        let _e912 = (*i_6);
        let _e915 = unnamed_1.cascadeDepths[_e912];
        param_157 = ((_e909 - _e910) * _e915);
        let _e917 = pastOccluder_u0028_f1_u003b((&param_157));
        local_35 = _e917;
    } else {
        let _e918 = plane_8;
        let _e919 = d_16;
        local_35 = step(_e918, _e919);
    }
    let _e921 = local_35;
    let _e922 = v_10;
    v_10 = (_e922 + _e921);
    let _e924 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e924);
    let _e926 = uv_8;
    let _e927 = offset_10;
    let _e929 = lo_4;
    let _e930 = hi_4;
    q_12 = clamp((_e926 + _e927), _e929, _e930);
    let _e932 = z_1;
    let _e933 = slope_1;
    let _e934 = offset_10;
    let _e936 = limit_2;
    let _e938 = limit_2;
    plane_9 = (_e932 + clamp(dot(_e933, _e934), -(_e936), _e938));
    let _e941 = (*i_6);
    let _e944 = q_12[0u];
    let _e946 = count_3;
    let _e949 = q_12[1u];
    let _e951 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e941) + _e944) / _e946), _e949), 0f);
    d_17 = _e951.x;
    let _e953 = lightEnters_1;
    if _e953 {
        let _e954 = plane_9;
        let _e955 = d_17;
        let _e957 = (*i_6);
        let _e960 = unnamed_1.cascadeDepths[_e957];
        param_158 = ((_e954 - _e955) * _e960);
        let _e962 = pastOccluder_u0028_f1_u003b((&param_158));
        local_36 = _e962;
    } else {
        let _e963 = plane_9;
        let _e964 = d_17;
        local_36 = step(_e963, _e964);
    }
    let _e966 = local_36;
    let _e967 = v_10;
    v_10 = (_e967 + _e966);
    let _e969 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e969);
    let _e971 = uv_8;
    let _e972 = offset_11;
    let _e974 = lo_4;
    let _e975 = hi_4;
    q_13 = clamp((_e971 + _e972), _e974, _e975);
    let _e977 = z_1;
    let _e978 = slope_1;
    let _e979 = offset_11;
    let _e981 = limit_2;
    let _e983 = limit_2;
    plane_10 = (_e977 + clamp(dot(_e978, _e979), -(_e981), _e983));
    let _e986 = (*i_6);
    let _e989 = q_13[0u];
    let _e991 = count_3;
    let _e994 = q_13[1u];
    let _e996 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e986) + _e989) / _e991), _e994), 0f);
    d_18 = _e996.x;
    let _e998 = lightEnters_1;
    if _e998 {
        let _e999 = plane_10;
        let _e1000 = d_18;
        let _e1002 = (*i_6);
        let _e1005 = unnamed_1.cascadeDepths[_e1002];
        param_159 = ((_e999 - _e1000) * _e1005);
        let _e1007 = pastOccluder_u0028_f1_u003b((&param_159));
        local_37 = _e1007;
    } else {
        let _e1008 = plane_10;
        let _e1009 = d_18;
        local_37 = step(_e1008, _e1009);
    }
    let _e1011 = local_37;
    let _e1012 = v_10;
    v_10 = (_e1012 + _e1011);
    let _e1014 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1014);
    let _e1016 = uv_8;
    let _e1017 = offset_12;
    let _e1019 = lo_4;
    let _e1020 = hi_4;
    q_14 = clamp((_e1016 + _e1017), _e1019, _e1020);
    let _e1022 = z_1;
    let _e1023 = slope_1;
    let _e1024 = offset_12;
    let _e1026 = limit_2;
    let _e1028 = limit_2;
    plane_11 = (_e1022 + clamp(dot(_e1023, _e1024), -(_e1026), _e1028));
    let _e1031 = (*i_6);
    let _e1034 = q_14[0u];
    let _e1036 = count_3;
    let _e1039 = q_14[1u];
    let _e1041 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1031) + _e1034) / _e1036), _e1039), 0f);
    d_19 = _e1041.x;
    let _e1043 = lightEnters_1;
    if _e1043 {
        let _e1044 = plane_11;
        let _e1045 = d_19;
        let _e1047 = (*i_6);
        let _e1050 = unnamed_1.cascadeDepths[_e1047];
        param_160 = ((_e1044 - _e1045) * _e1050);
        let _e1052 = pastOccluder_u0028_f1_u003b((&param_160));
        local_38 = _e1052;
    } else {
        let _e1053 = plane_11;
        let _e1054 = d_19;
        local_38 = step(_e1053, _e1054);
    }
    let _e1056 = local_38;
    let _e1057 = v_10;
    v_10 = (_e1057 + _e1056);
    let _e1059 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1059);
    let _e1061 = uv_8;
    let _e1062 = offset_13;
    let _e1064 = lo_4;
    let _e1065 = hi_4;
    q_15 = clamp((_e1061 + _e1062), _e1064, _e1065);
    let _e1067 = z_1;
    let _e1068 = slope_1;
    let _e1069 = offset_13;
    let _e1071 = limit_2;
    let _e1073 = limit_2;
    plane_12 = (_e1067 + clamp(dot(_e1068, _e1069), -(_e1071), _e1073));
    let _e1076 = (*i_6);
    let _e1079 = q_15[0u];
    let _e1081 = count_3;
    let _e1084 = q_15[1u];
    let _e1086 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1076) + _e1079) / _e1081), _e1084), 0f);
    d_20 = _e1086.x;
    let _e1088 = lightEnters_1;
    if _e1088 {
        let _e1089 = plane_12;
        let _e1090 = d_20;
        let _e1092 = (*i_6);
        let _e1095 = unnamed_1.cascadeDepths[_e1092];
        param_161 = ((_e1089 - _e1090) * _e1095);
        let _e1097 = pastOccluder_u0028_f1_u003b((&param_161));
        local_39 = _e1097;
    } else {
        let _e1098 = plane_12;
        let _e1099 = d_20;
        local_39 = step(_e1098, _e1099);
    }
    let _e1101 = local_39;
    let _e1102 = v_10;
    v_10 = (_e1102 + _e1101);
    let _e1104 = v_10;
    return (_e1104 / 12f);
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

    let _e340 = (*p_8);
    let _e342 = unnamed.camera;
    let _e346 = unnamed_1.cascadeView;
    depth = dot((_e340 - _e342.xyz), _e346.xyz);
    let _e351 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e351);
    let _e355 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e355;
    i_7 = 0i;
    loop {
        let _e356 = i_7;
        if (_e356 < 4i) {
            let _e358 = i_7;
            let _e359 = count_4;
            if (_e358 >= _e359) {
                break;
            }
            let _e361 = i_7;
            let _e364 = unnamed_1.cascadeSplits[_e361];
            split = _e364;
            let _e365 = depth;
            let _e366 = split;
            if (_e365 <= _e366) {
                let _e368 = i_7;
                param_162 = _e368;
                let _e369 = (*p_8);
                param_163 = _e369;
                let _e370 = (*n_16);
                param_164 = _e370;
                let _e371 = (*dpdx_2);
                param_165 = _e371;
                let _e372 = (*dpdy_2);
                param_166 = _e372;
                let _e373 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
                v_11 = _e373;
                let _e374 = split;
                let _e375 = previous_1;
                let _e379 = unnamed_1.cascadeSettings[0u];
                band = ((_e374 - _e375) * _e379);
                let _e381 = band;
                if (_e381 > 0f) {
                    let _e383 = split;
                    let _e384 = band;
                    let _e386 = split;
                    let _e387 = depth;
                    local_40 = smoothstep((_e383 - _e384), _e386, _e387);
                } else {
                    local_40 = 0f;
                }
                let _e389 = local_40;
                f_7 = _e389;
                let _e390 = f_7;
                if (_e390 > 0f) {
                    let _e392 = v_11;
                    let _e393 = i_7;
                    let _e395 = count_4;
                    if ((_e393 + 1i) < _e395) {
                        let _e397 = i_7;
                        param_167 = (_e397 + 1i);
                        let _e399 = (*p_8);
                        param_168 = _e399;
                        let _e400 = (*n_16);
                        param_169 = _e400;
                        let _e401 = (*dpdx_2);
                        param_170 = _e401;
                        let _e402 = (*dpdy_2);
                        param_171 = _e402;
                        let _e403 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171));
                        local_41 = _e403;
                    } else {
                        local_41 = 1f;
                    }
                    let _e404 = local_41;
                    let _e405 = f_7;
                    v_11 = mix(_e392, _e404, _e405);
                }
                let _e407 = v_11;
                return _e407;
            }
            let _e408 = split;
            previous_1 = _e408;
            continue;
        } else {
            break;
        }
        continuing {
            let _e409 = i_7;
            i_7 = (_e409 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_21: f32;
    var local_42: f32;
    var param_172: f32;

    let _e322 = (*uv_9);
    let _e323 = textureSample(shadowMapTexture, shadowMapSampler, _e322);
    d_21 = _e323.x;
    let _e325 = entersSurface_u0028_();
    if _e325 {
        let _e326 = (*z_2);
        let _e327 = d_21;
        let _e329 = (*range_1);
        param_172 = ((_e326 - _e327) * _e329);
        let _e331 = pastOccluder_u0028_f1_u003b((&param_172));
        local_42 = _e331;
    } else {
        let _e332 = (*z_2);
        let _e333 = d_21;
        local_42 = step(_e332, _e333);
    }
    let _e335 = local_42;
    return _e335;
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
    var phi_662_: bool;
    var phi_669_: bool;

    let _e340 = (*p_9);
    let _e342 = (*p_9);
    edge_3 = min(_e340.xy, (vec2(1f) - _e342.xy));
    let _e348 = edge_3[0u];
    let _e350 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e348, _e350));
    let _e353 = fade_1;
    let _e354 = (_e353 == 0f);
    phi_662_ = _e354;
    if !(_e354) {
        let _e357 = (*p_9)[2u];
        phi_662_ = (_e357 < 0f);
    }
    let _e360 = phi_662_;
    phi_669_ = _e360;
    if !(_e360) {
        let _e363 = (*p_9)[2u];
        phi_669_ = (_e363 > 1f);
    }
    let _e366 = phi_669_;
    if _e366 {
        return 1f;
    }
    let _e367 = textureDimensions(shadowMapTexture, 0i);
    d_22 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e367)));
    let _e373 = (*p_9)[2u];
    z_3 = (_e373 - 0.00024f);
    range_2 = 0f;
    let _e378 = unnamed.drawLightProjection[0][2u];
    let _e382 = unnamed.drawLightProjection[1][2u];
    let _e386 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e378, _e382, _e386)), 0.000001f));
    let _e391 = z_3;
    param_173 = _e391;
    let _e392 = (*p_9);
    param_174 = _e392.xy;
    let _e394 = range_2;
    param_175 = _e394;
    let _e395 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_173), (&param_174), (&param_175));
    v_12 = _e395;
    let _e396 = d_22;
    a_5 = (_e396 * vec2<f32>(0.53f, 1.23f));
    let _e398 = d_22;
    b_3 = (_e398 * vec2<f32>(1.23f, -0.53f));
    let _e400 = (*p_9);
    let _e402 = a_5;
    let _e404 = z_3;
    param_176 = _e404;
    param_177 = (_e400.xy + _e402);
    let _e405 = range_2;
    param_178 = _e405;
    let _e406 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
    let _e407 = (*p_9);
    let _e409 = a_5;
    let _e411 = z_3;
    param_179 = _e411;
    param_180 = (_e407.xy - _e409);
    let _e412 = range_2;
    param_181 = _e412;
    let _e413 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_179), (&param_180), (&param_181));
    let _e415 = v_12;
    v_12 = (_e415 + (_e406 + _e413));
    let _e417 = (*p_9);
    let _e419 = b_3;
    let _e421 = z_3;
    param_182 = _e421;
    param_183 = (_e417.xy + _e419);
    let _e422 = range_2;
    param_184 = _e422;
    let _e423 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_182), (&param_183), (&param_184));
    let _e424 = (*p_9);
    let _e426 = b_3;
    let _e428 = z_3;
    param_185 = _e428;
    param_186 = (_e424.xy - _e426);
    let _e429 = range_2;
    param_187 = _e429;
    let _e430 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_185), (&param_186), (&param_187));
    let _e432 = v_12;
    v_12 = (_e432 + (_e423 + _e430));
    let _e434 = v_12;
    let _e436 = fade_1;
    return mix(1f, (_e434 * 0.2f), _e436);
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
    var phi_2519_: bool;
    var phi_2558_: bool;
    var phi_2569_: bool;

    phi_2519_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e338 = unnamed_1.smokeMap[3i][2u];
        phi_2519_ = (_e338 < 0.5f);
    }
    let _e341 = phi_2519_;
    if _e341 {
        return 1f;
    }
    let _e344 = unnamed_1.smokeMap[2i];
    let _e345 = (*p_10);
    at_8 = dot(_e344, vec4<f32>(_e345.x, _e345.y, _e345.z, 1f));
    let _e353 = unnamed_1.smokeMap[0i];
    let _e354 = (*p_10);
    let _e362 = unnamed_1.smokeMap[1i];
    let _e363 = (*p_10);
    uv_10 = vec2<f32>(dot(_e353, vec4<f32>(_e354.x, _e354.y, _e354.z, 1f)), dot(_e362, vec4<f32>(_e363.x, _e363.y, _e363.z, 1f)));
    let _e370 = at_8;
    let _e371 = (_e370 <= 0f);
    phi_2558_ = _e371;
    if !(_e371) {
        let _e373 = uv_10;
        phi_2558_ = any((_e373 < vec2<f32>(0f, 0f)));
    }
    let _e377 = phi_2558_;
    phi_2569_ = _e377;
    if !(_e377) {
        let _e379 = uv_10;
        let _e383 = unnamed_1.smokeMap[3i][1u];
        phi_2569_ = any((_e379 >= vec2((_e383 - 1f))));
    }
    let _e389 = phi_2569_;
    if _e389 {
        return 1f;
    }
    let _e390 = uv_10;
    a_6 = vec2<i32>(_e390);
    side_1 = vec2<i32>(2i, 1i);
    let _e395 = unnamed_1.smokeMap[3i][0u];
    let _e398 = a_6;
    let _e399 = side_1;
    corner_1 = (vec2<i32>(i32(_e395), 0i) + (_e398 * _e399));
    let _e402 = uv_10;
    let _e403 = a_6;
    f_8 = (_e402 - vec2<f32>(_e403));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_17 = 0i;
    loop {
        let _e406 = n_17;
        if (_e406 < 4i) {
            let _e408 = n_17;
            let _e410 = n_17;
            smokeStep_1 = vec2<i32>((_e408 & 1i), (_e410 >> u32(1i)));
            let _e414 = corner_1;
            let _e415 = smokeStep_1;
            let _e416 = side_1;
            texel_4 = (_e414 + (_e415 * _e416));
            let _e420 = smokeStep_1[0u];
            if (_e420 == 1i) {
                let _e423 = f_8[0u];
                local_43 = _e423;
            } else {
                let _e425 = f_8[0u];
                local_43 = (1f - _e425);
            }
            let _e427 = local_43;
            let _e429 = smokeStep_1[1u];
            if (_e429 == 1i) {
                let _e432 = f_8[1u];
                local_44 = _e432;
            } else {
                let _e434 = f_8[1u];
                local_44 = (1f - _e434);
            }
            let _e436 = local_44;
            share_2 = (_e427 * _e436);
            let _e438 = share_2;
            let _e439 = texel_4;
            let _e440 = textureLoad(localLightDataTexture, _e439, 0i);
            let _e442 = smokeNear_2;
            smokeNear_2 = (_e442 + (_e440 * _e438));
            let _e444 = share_2;
            let _e445 = texel_4;
            let _e447 = textureLoad(localLightDataTexture, (_e445 + vec2<i32>(1i, 0i)), 0i);
            let _e449 = smokeFar_2;
            smokeFar_2 = (_e449 + (_e447 * _e444));
            continue;
        } else {
            break;
        }
        continuing {
            let _e451 = n_17;
            n_17 = (_e451 + 1i);
        }
    }
    let _e453 = smokeNear_2;
    param_188 = _e453;
    let _e454 = smokeFar_2;
    param_189 = _e454;
    let _e455 = at_8;
    param_190 = _e455;
    let _e456 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_188), (&param_189), (&param_190));
    return _e456;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_9: vec2<f32>;
    var side_2: vec2<f32>;
    var inside_4: f32;
    var light_7: f32;
    var texel_5: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_45: f32;
    var phi_2255_: bool;
    var phi_2262_: bool;
    var phi_2269_: bool;

    phi_2255_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e332 = (*layer_4)[1u];
        phi_2255_ = (_e332 <= 0f);
    }
    let _e335 = phi_2255_;
    phi_2262_ = _e335;
    if !(_e335) {
        let _e338 = (*map)[3u];
        phi_2262_ = (_e338 <= 0f);
    }
    let _e341 = phi_2262_;
    phi_2269_ = _e341;
    if !(_e341) {
        let _e344 = (*l_6)[1u];
        phi_2269_ = (_e344 <= 0.01f);
    }
    let _e347 = phi_2269_;
    if _e347 {
        return 1f;
    }
    let _e349 = (*p_11)[1u];
    let _e351 = (*layer_4)[0u];
    let _e354 = (*layer_4)[1u];
    h_7 = max(((_e349 - _e351) / _e354), 0f);
    let _e357 = h_7;
    if (_e357 >= 1f) {
        return 1f;
    }
    let _e359 = (*p_11);
    let _e361 = (*l_6);
    let _e364 = (*layer_4)[0u];
    let _e366 = (*p_11)[1u];
    let _e369 = (*l_6)[1u];
    let _e373 = (*layer_4);
    let _e377 = (*map)[0u];
    at_9 = ((((_e359.xz + (_e361.xz * ((_e364 - _e366) / _e369))) - _e373.zw) * _e377) - vec2(0.5f));
    let _e381 = at_9;
    side_2 = abs(((_e381 / vec2(127.5f)) - vec2(1f)));
    let _e388 = side_2[0u];
    let _e390 = side_2[1u];
    inside_4 = (1f - smoothstep(0.85f, 0.99f, max(_e388, _e390)));
    let _e395 = (*map)[2u];
    light_7 = _e395;
    let _e396 = inside_4;
    if (_e396 > 0f) {
        let _e398 = at_9;
        let _e401 = (*map)[1u];
        texel_5 = (vec2<i32>(_e398) + vec2<i32>(i32(_e401), 0i));
        let _e405 = at_9;
        f_9 = fract(_e405);
        let _e407 = texel_5;
        let _e408 = textureLoad(localLightDataTexture, _e407, 0i);
        let _e409 = texel_5;
        let _e411 = textureLoad(localLightDataTexture, (_e409 + vec2<i32>(1i, 0i)), 0i);
        let _e413 = f_9[0u];
        let _e416 = texel_5;
        let _e418 = textureLoad(localLightDataTexture, (_e416 + vec2<i32>(0i, 1i)), 0i);
        let _e419 = texel_5;
        let _e421 = textureLoad(localLightDataTexture, (_e419 + vec2<i32>(1i, 1i)), 0i);
        let _e423 = f_9[0u];
        let _e427 = f_9[1u];
        depth_1 = mix(mix(_e408, _e411, vec4(_e413)), mix(_e418, _e421, vec4(_e423)), vec4(_e427));
        let _e430 = h_7;
        part_1 = i32((4f * _e430));
        let _e433 = light_7;
        let _e434 = part_1;
        let _e436 = depth_1[_e434];
        let _e437 = part_1;
        if (_e437 < 3i) {
            let _e439 = part_1;
            let _e442 = depth_1[(_e439 + 1i)];
            local_45 = _e442;
        } else {
            local_45 = 0f;
        }
        let _e443 = local_45;
        let _e444 = h_7;
        let _e450 = inside_4;
        light_7 = mix(_e433, exp(-(mix(_e436, _e443, fract((4f * _e444))))), _e450);
    }
    let _e452 = light_7;
    let _e454 = (*map)[3u];
    return mix(1f, _e452, _e454);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_18: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_7: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var clouds: f32;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: vec4<f32>;
    var param_196: vec4<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var b_4: vec3<f32>;
    var local_46: vec3<f32>;
    var lightEnters_2: bool;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var mapped: f32;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var local_47: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec2<f32>;
    var phi_2951_: bool;

    let _e357 = unnamed.sun;
    param_191 = _e357.xyz;
    param_192 = vec3<f32>(0f, 0f, 0f);
    let _e359 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_191), (&param_192));
    l_7 = _e359;
    let _e360 = world_1;
    param_193 = _e360;
    let _e361 = l_7;
    param_194 = _e361;
    let _e363 = unnamed_1.cloudLayer;
    param_195 = _e363;
    let _e365 = unnamed_1.cloudMap;
    param_196 = _e365;
    let _e366 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_193), (&param_194), (&param_195), (&param_196));
    clouds = _e366;
    let _e367 = world_1;
    let _e368 = smokeBall;
    let _e372 = smokeBall[3u];
    let _e373 = l_7;
    param_197 = ((_e367 + _e368.xyz) + (_e373 * _e372));
    let _e376 = smokeSun_u0028_vf3_u003b((&param_197));
    let _e377 = clouds;
    clouds = (_e377 * _e376);
    phi_2951_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e382 = unnamed_1.cascadeView[3u];
        phi_2951_ = (_e382 < 0.5f);
    }
    let _e385 = phi_2951_;
    if _e385 {
        let _e386 = entersSurface_u0028_();
        if _e386 {
            let _e388 = unnamed.drawLightProjection;
            let _e389 = world_1;
            let _e390 = shadowOffset;
            let _e391 = (_e389 + _e390);
            param_198 = (((_e388 * vec4<f32>(_e391.x, _e391.y, _e391.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e400 = visibility_u0028_vf3_u003b((&param_198));
            let _e401 = clouds;
            return (_e400 * _e401);
        }
        let _e403 = (*through);
        if (_e403 > 0f) {
            let _e405 = shadowCoord_1;
            let _e407 = unnamed.drawLightProjection;
            let _e408 = l_7;
            let _e409 = (*through);
            let _e410 = (_e408 * _e409);
            param_199 = (_e405 + ((_e407 * vec4<f32>(_e410.x, _e410.y, _e410.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e419 = visibility_u0028_vf3_u003b((&param_199));
            let _e420 = clouds;
            return (_e419 * _e420);
        }
        let _e422 = shadowCoord_1;
        param_200 = _e422;
        let _e423 = visibility_u0028_vf3_u003b((&param_200));
        let _e424 = clouds;
        return (_e423 * _e424);
    }
    let _e426 = (*n_18);
    let _e427 = l_7;
    if (dot(_e426, _e427) < 0f) {
        let _e430 = (*n_18);
        local_46 = -(_e430);
    } else {
        let _e432 = (*n_18);
        local_46 = _e432;
    }
    let _e433 = local_46;
    b_4 = _e433;
    let _e434 = entersSurface_u0028_();
    lightEnters_2 = _e434;
    let _e435 = lightEnters_2;
    if _e435 {
        let _e436 = world_1;
        let _e437 = shadowOffset;
        param_201 = (_e436 + _e437);
        let _e439 = l_7;
        param_202 = _e439;
        let _e440 = (*dpdx_3);
        param_203 = _e440;
        let _e441 = (*dpdy_3);
        param_204 = _e441;
        let _e442 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_201), (&param_202), (&param_203), (&param_204));
        let _e443 = clouds;
        return (_e442 * _e443);
    }
    let _e445 = (*through);
    if (_e445 > 0f) {
        let _e447 = world_1;
        let _e448 = l_7;
        let _e449 = (*through);
        param_205 = (_e447 + (_e448 * _e449));
        let _e452 = b_4;
        param_206 = _e452;
        let _e453 = (*dpdx_3);
        param_207 = _e453;
        let _e454 = (*dpdy_3);
        param_208 = _e454;
        let _e455 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208));
        let _e456 = clouds;
        return (_e455 * _e456);
    }
    let _e458 = world_1;
    param_209 = _e458;
    let _e459 = b_4;
    param_210 = _e459;
    let _e460 = (*dpdx_3);
    param_211 = _e460;
    let _e461 = (*dpdy_3);
    param_212 = _e461;
    let _e462 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_209), (&param_210), (&param_211), (&param_212));
    mapped = _e462;
    let _e463 = mapped;
    if (_e463 > 0f) {
        let _e465 = mapped;
        let _e466 = world_1;
        param_213 = _e466;
        let _e467 = b_4;
        param_214 = _e467;
        let _e468 = l_7;
        param_215 = _e468;
        let _e469 = (*dpdx_3);
        param_216 = _e469;
        let _e470 = (*dpdy_3);
        param_217 = _e470;
        let _e471 = (*depthSlope_1);
        param_218 = _e471;
        let _e472 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218));
        let _e474 = clouds;
        local_47 = ((_e465 * _e472) * _e474);
    } else {
        local_47 = 0f;
    }
    let _e476 = local_47;
    return _e476;
}

fn snowTrack_u0028_vf3_u003b(p_12: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_3: f32;
    var at_10: vec2<f32>;
    var inside_5: vec2<f32>;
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
    var texel_6: vec2<i32>;
    var pair: vec4<f32>;
    var level: vec2<f32>;
    var local_48: vec2<f32>;

    let _e338 = unnamed_1.snowTracks[0i][3u];
    side_3 = _e338;
    let _e339 = (*p_12);
    let _e344 = unnamed_1.snowTracks[0i][2u];
    at_10 = (_e339.xz / vec2(_e344));
    let _e347 = at_10;
    let _e350 = unnamed_1.snowTracks[0i];
    inside_5 = (_e347 - _e350.xy);
    let _e353 = inside_5;
    let _e354 = side_3;
    let _e355 = inside_5;
    border = min(_e353, (vec2(_e354) - _e355));
    let _e360 = border[0u];
    let _e362 = border[1u];
    if (min(_e360, _e362) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e365 = at_10;
    center_2 = floor(_e365);
    let _e367 = at_10;
    let _e368 = center_2;
    f_10 = (_e367 - _e368);
    let _e371 = f_10[0u];
    let _e375 = f_10[0u];
    let _e379 = f_10[0u];
    let _e382 = f_10[0u];
    let _e384 = f_10[0u];
    let _e388 = f_10[0u];
    let _e391 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e371)) * (1f - _e375)), ((0.5f + _e379) - (_e382 * _e384)), ((0.5f * _e388) * _e391));
    let _e395 = f_10[1u];
    let _e399 = f_10[1u];
    let _e403 = f_10[1u];
    let _e406 = f_10[1u];
    let _e408 = f_10[1u];
    let _e412 = f_10[1u];
    let _e415 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e395)) * (1f - _e399)), ((0.5f + _e403) - (_e406 * _e408)), ((0.5f * _e412) * _e415));
    let _e419 = f_10[0u];
    let _e422 = f_10[0u];
    let _e426 = f_10[0u];
    dx = vec3<f32>((_e419 - 1f), (1f - (2f * _e422)), _e426);
    let _e429 = f_10[1u];
    let _e432 = f_10[1u];
    let _e436 = f_10[1u];
    dz = vec3<f32>((_e429 - 1f), (1f - (2f * _e432)), _e436);
    let _e438 = center_2;
    first_3 = (vec2<i32>(_e438) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e442 = z_4;
        if (_e442 < 3i) {
            x_3 = 0i;
            loop {
                let _e444 = x_3;
                if (_e444 < 3i) {
                    let _e446 = first_3;
                    let _e447 = x_3;
                    let _e448 = z_4;
                    let _e451 = side_3;
                    texel_6 = ((_e446 + vec2<i32>(_e447, _e448)) & vec2((i32(_e451) - 1i)));
                    let _e459 = unnamed_1.snowTracks[1i][1u];
                    let _e462 = texel_6[0u];
                    let _e467 = texel_6[1u];
                    let _e469 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e459) + (_e462 >> u32(1i))), _e467), 0i);
                    pair = _e469;
                    let _e471 = texel_6[0u];
                    if ((_e471 & 1i) == 0i) {
                        let _e474 = pair;
                        local_48 = _e474.xy;
                    } else {
                        let _e476 = pair;
                        local_48 = _e476.zw;
                    }
                    let _e478 = local_48;
                    level = _e478;
                    let _e480 = level[1u];
                    let _e482 = (*p_12)[1u];
                    if (abs((_e480 - _e482)) > 0.6f) {
                        continue;
                    }
                    let _e487 = level[0u];
                    let _e491 = unnamed_1.snowTracks[1i][0u];
                    let _e494 = x_3;
                    let _e496 = dx[_e494];
                    let _e497 = z_4;
                    let _e499 = wz[_e497];
                    let _e501 = x_3;
                    let _e503 = wx[_e501];
                    let _e504 = z_4;
                    let _e506 = dz[_e504];
                    let _e508 = x_3;
                    let _e510 = wx[_e508];
                    let _e511 = z_4;
                    let _e513 = wz[_e511];
                    let _e517 = track;
                    track = (_e517 + (vec3<f32>((_e496 * _e499), (_e503 * _e506), (_e510 * _e513)) * max((_e487 - _e491), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e519 = x_3;
                    x_3 = (_e519 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e521 = z_4;
            z_4 = (_e521 + 1i);
        }
    }
    let _e526 = unnamed_1.snowTracks[0i][2u];
    let _e527 = track;
    let _e530 = (_e527.xy / vec2(_e526));
    track[0u] = _e530.x;
    track[1u] = _e530.y;
    let _e535 = track;
    let _e536 = side_3;
    let _e539 = border[0u];
    let _e541 = border[1u];
    return (_e535 * smoothstep(2f, (0.1f * _e536), min(_e539, _e541)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e318 = (*p_13);
    a_7 = fract((_e318.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e322 = a_7;
    let _e323 = a_7;
    let _e328 = a_7;
    a_7 = (_e328 + vec3(dot(_e322, (_e323.yzx + vec3(33.33f)))));
    let _e332 = a_7[0u];
    let _e334 = a_7[1u];
    let _e337 = a_7[2u];
    return fract(((_e332 + _e334) * _e337));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_219: vec2<f32>;
    var center_3: vec2<f32>;
    var param_220: vec2<f32>;
    var age: f32;
    var d_23: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_49: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e332 = layer_5;
        if (_e332 < 2i) {
            let _e334 = (*xz);
            let _e336 = layer_5;
            let _e339 = layer_5;
            p_14 = ((_e334 * 3.1f) + vec2<f32>((f32(_e336) * 17.3f), (f32(_e339) * 7.9f)));
            let _e344 = p_14;
            cell_3 = floor(_e344);
            let _e346 = cell_3;
            let _e347 = layer_5;
            param_219 = (_e346 + vec2((f32(_e347) * 31f)));
            let _e352 = hash21_u0028_vf2_u003b((&param_219));
            seed = _e352;
            let _e353 = cell_3;
            let _e356 = seed;
            let _e357 = cell_3;
            param_220 = (_e357 + vec2(5.7f));
            let _e360 = hash21_u0028_vf2_u003b((&param_220));
            center_3 = ((_e353 + vec2(0.25f)) + (vec2<f32>(_e356, _e360) * 0.5f));
            let _e364 = (*time);
            let _e366 = seed;
            age = fract(((_e364 * 1.1f) + (_e366 * 7.3f)));
            let _e370 = p_14;
            let _e371 = center_3;
            d_23 = (_e370 - _e371);
            let _e373 = d_23;
            r_3 = length(_e373);
            let _e375 = r_3;
            let _e376 = age;
            ring = (_e375 - (_e376 * 0.45f));
            let _e379 = ring;
            let _e382 = ring;
            let _e384 = ring;
            let _e389 = age;
            wave = ((sin((_e379 * 42f)) * exp(((-(_e382) * _e384) * 160f))) * (1f - _e389));
            let _e392 = r_3;
            if (_e392 > 0.0001f) {
                let _e394 = d_23;
                let _e395 = r_3;
                let _e398 = wave;
                local_49 = ((_e394 / vec2(_e395)) * _e398);
            } else {
                local_49 = vec2<f32>(0f, 0f);
            }
            let _e400 = local_49;
            let _e401 = slope_2;
            slope_2 = (_e401 + _e400);
            continue;
        } else {
            break;
        }
        continuing {
            let _e403 = layer_5;
            layer_5 = (_e403 + 1i);
        }
    }
    let _e405 = slope_2;
    return (_e405 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_221: vec2<f32>;
    var param_222: vec2<f32>;
    var param_223: vec2<f32>;
    var param_224: vec2<f32>;

    let _e323 = (*p_15);
    q_16 = floor(_e323);
    let _e325 = (*p_15);
    f_11 = fract(_e325);
    let _e327 = f_11;
    let _e328 = f_11;
    let _e330 = f_11;
    f_11 = ((_e327 * _e328) * (vec2(3f) - (_e330 * 2f)));
    let _e335 = q_16;
    param_221 = _e335;
    let _e336 = hash21_u0028_vf2_u003b((&param_221));
    let _e337 = q_16;
    param_222 = (_e337 + vec2<f32>(1f, 0f));
    let _e339 = hash21_u0028_vf2_u003b((&param_222));
    let _e341 = f_11[0u];
    let _e343 = q_16;
    param_223 = (_e343 + vec2<f32>(0f, 1f));
    let _e345 = hash21_u0028_vf2_u003b((&param_223));
    let _e346 = q_16;
    param_224 = (_e346 + vec2<f32>(1f, 1f));
    let _e348 = hash21_u0028_vf2_u003b((&param_224));
    let _e350 = f_11[0u];
    let _e353 = f_11[1u];
    return mix(mix(_e336, _e339, _e341), mix(_e345, _e348, _e350), _e353);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_225: vec3<f32>;
    var cover_2: f32;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: i32;
    var wet: f32;
    var snow: f32;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_232: vec2<f32>;
    var param_233: vec2<f32>;
    var param_234: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_50: vec2<f32>;
    var param_235: vec2<f32>;
    var param_236: f32;
    var level_1: f32;
    var track_1: vec3<f32>;
    var local_51: vec3<f32>;
    var param_237: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_238: vec2<f32>;

    let _e354 = world_1;
    param_225 = _e354;
    let _e355 = shelterCover_u0028_vf3_u003b((&param_225));
    boxes = _e355;
    let _e356 = boxes;
    let _e357 = world_1;
    param_226 = _e357;
    let _e358 = (*geometric);
    param_227 = _e358;
    param_228 = 0i;
    let _e359 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_226), (&param_227), (&param_228));
    cover_2 = max(_e356, _e359);
    let _e364 = unnamed_1.weatherData[0i][0u];
    let _e368 = unnamed_1.weatherData[1i][0u];
    let _e369 = cover_2;
    wet = mix(_e364, _e368, _e369);
    snow = 0f;
    let _e374 = unnamed_1.weatherData[0i][2u];
    let _e378 = unnamed_1.weatherData[1i][1u];
    if ((_e374 + _e378) > 0f) {
        let _e384 = unnamed_1.weatherData[0i][2u];
        let _e388 = unnamed_1.weatherData[1i][1u];
        let _e389 = boxes;
        let _e390 = world_1;
        param_229 = _e390;
        let _e391 = (*geometric);
        param_230 = _e391;
        param_231 = 1i;
        let _e392 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_229), (&param_230), (&param_231));
        snow = mix(_e384, _e388, max(_e389, _e392));
    }
    let _e398 = unnamed_1.weatherData[0i][1u];
    let _e399 = cover_2;
    puddles = (_e398 * (1f - _e399));
    let _e405 = unnamed_1.weatherData[20i][3u];
    let _e406 = cover_2;
    rings = (_e405 * (1f - _e406));
    let _e410 = (*geometric)[1u];
    up = clamp(_e410, 0f, 1f);
    let _e412 = world_1;
    let _e417 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e412.xz / vec2(max(_e417, 0.001f)));
    let _e421 = xz_1;
    param_232 = _e421;
    let _e422 = noise2_u0028_vf2_u003b((&param_232));
    let _e424 = xz_1;
    param_233 = ((_e424 * 2.7f) + vec2(3.1f));
    let _e428 = noise2_u0028_vf2_u003b((&param_233));
    let _e431 = xz_1;
    param_234 = ((_e431 * 7.3f) + vec2(1.7f));
    let _e435 = noise2_u0028_vf2_u003b((&param_234));
    pattern = (((0.62f * _e422) + (0.26f * _e428)) + (0.12f * _e435));
    let _e438 = wet;
    if (_e438 > 0f) {
        let _e440 = wet;
        let _e441 = up;
        let _e445 = pattern;
        w_1 = ((_e440 * (0.45f + (0.55f * _e441))) * (0.85f + (0.3f * _e445)));
        let _e449 = w_1;
        w_1 = clamp(_e449, 0f, 1f);
        let _e451 = w_1;
        let _e453 = (*metallic_4);
        let _e457 = (*base_7);
        (*base_7) = (_e457 * (1f - ((0.5f * _e451) * (1f - _e453))));
        let _e459 = (*roughness_9);
        let _e460 = (*roughness_9);
        let _e462 = w_1;
        (*roughness_9) = mix(_e459, min(_e460, 0.12f), _e462);
    }
    let _e464 = puddles;
    let _e466 = up;
    if ((_e464 > 0f) && (_e466 > 0.9f)) {
        let _e469 = puddles;
        let _e472 = puddles;
        let _e475 = pattern;
        let _e478 = up;
        water = (smoothstep(((1f - _e469) - 0.04f), ((1f - _e472) + 0.04f), (1f - _e475)) * smoothstep(0.9f, 0.97f, _e478));
        let _e481 = water;
        let _e483 = (*metallic_4);
        let _e487 = (*base_7);
        (*base_7) = (_e487 * (1f - ((0.35f * _e481) * (1f - _e483))));
        let _e489 = (*metallic_4);
        let _e490 = water;
        (*metallic_4) = mix(_e489, 0f, _e490);
        let _e492 = (*roughness_9);
        let _e493 = water;
        (*roughness_9) = mix(_e492, 0.02f, _e493);
        let _e495 = (*ao_2);
        let _e496 = water;
        (*ao_2) = mix(_e495, 1f, _e496);
        let _e498 = rings;
        if (_e498 > 0f) {
            let _e500 = rings;
            let _e501 = world_1;
            param_235 = _e501.xz;
            let _e505 = unnamed.camera[3u];
            param_236 = _e505;
            let _e506 = ripples_u0028_vf2_u003b_f1_u003b((&param_235), (&param_236));
            local_50 = (_e506 * _e500);
        } else {
            local_50 = vec2<f32>(0f, 0f);
        }
        let _e508 = local_50;
        slope_3 = _e508;
        let _e509 = (*n_19);
        let _e511 = slope_3[0u];
        let _e514 = slope_3[1u];
        let _e518 = water;
        (*n_19) = normalize(mix(_e509, normalize(vec3<f32>(-(_e511), 1f, -(_e514))), vec3(_e518)));
    }
    let _e522 = snow;
    if (_e522 > 0f) {
        let _e524 = up;
        level_1 = smoothstep(0.35f, 0.8f, _e524);
        let _e529 = unnamed_1.snowTracks[1i][3u];
        if (_e529 > 0.5f) {
            let _e531 = world_1;
            param_237 = _e531;
            let _e532 = snowTrack_u0028_vf3_u003b((&param_237));
            local_51 = _e532;
        } else {
            local_51 = vec3<f32>(0f, 0f, 0f);
        }
        let _e533 = local_51;
        track_1 = _e533;
        let _e534 = snow;
        let _e538 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e534 * _e538);
        let _e541 = track_1[2u];
        let _e544 = snow;
        snow = (_e544 * (1f - smoothstep(0.75f, 1f, _e541)));
        let _e546 = level_1;
        let _e547 = snow;
        let _e550 = snow;
        let _e553 = pattern;
        let _e556 = world_1;
        param_238 = (_e556.xz * 9.1f);
        let _e559 = noise2_u0028_vf2_u003b((&param_238));
        lying = (_e546 * smoothstep(((1f - _e547) - 0.1f), ((1f - _e550) + 0.1f), ((1f - (0.5f * _e553)) - (0.5f * _e559))));
        let _e564 = lying;
        snowCover = _e564;
        let _e565 = (*base_7);
        let _e567 = track_1[2u];
        let _e571 = lying;
        (*base_7) = mix(_e565, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e567))), vec3(_e571));
        let _e574 = (*metallic_4);
        let _e575 = lying;
        (*metallic_4) = mix(_e574, 0f, _e575);
        let _e577 = (*roughness_9);
        let _e578 = lying;
        (*roughness_9) = mix(_e577, 0.7f, _e578);
        let _e580 = (*ao_2);
        let _e581 = lying;
        let _e584 = track_1[2u];
        let _e586 = level_1;
        (*ao_2) = (mix(_e580, 1f, _e581) * (1f - ((0.45f * _e584) * _e586)));
        let _e590 = (*n_19);
        let _e591 = (*geometric);
        let _e592 = lying;
        let _e595 = level_1;
        let _e596 = thickness_1;
        let _e599 = track_1[0u];
        let _e601 = track_1[1u];
        (*n_19) = normalize((mix(_e590, _e591, vec3(_e592)) + (vec3<f32>(_e599, 0f, _e601) * (_e595 * _e596))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;

    let _e323 = coord_1;
    let _e325 = dpdx(_e323.xy);
    uvX = _e325;
    let _e326 = coord_1;
    let _e328 = dpdy(_e326.xy);
    uvY = _e328;
    let _e330 = uvX[0u];
    let _e332 = uvY[1u];
    let _e335 = uvX[1u];
    let _e337 = uvY[0u];
    det_1 = ((_e330 * _e332) - (_e335 * _e337));
    let _e340 = (*dpdy_4);
    let _e342 = uvX[0u];
    let _e344 = (*dpdx_4);
    let _e346 = uvY[0u];
    let _e349 = det_1;
    param_239 = (((_e340 * _e342) - (_e344 * _e346)) * select(1f, -1f, (_e349 < 0f)));
    param_240 = vec3<f32>(0f, 1f, 0f);
    let _e353 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_239), (&param_240));
    return _e353;
}

fn backFace_u0028_() -> bool {
    let _e316 = gl_FrontFacing_1;
    let _e318 = mapRegion_1[3u];
    return (_e316 == ((i32(_e318) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_52: vec2<f32>;

    let _e319 = mapRegion_1[1u];
    let _e321 = (*bit);
    if ((i32(_e319) & _e321) != 0i) {
        let _e324 = coord_1;
        local_52 = _e324.zw;
    } else {
        let _e326 = coord_1;
        local_52 = _e326.xy;
    }
    let _e328 = local_52;
    return _e328;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e318 = mapRegion_1[0u];
    let _e320 = (*bit_1);
    return ((i32(_e318) & _e320) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_241: i32;
    var param_242: i32;
    var flags: i32;
    var mode: i32;
    var phi_480_: bool;
    var phi_494_: bool;

    let _e322 = unnamed.baseFactor;
    let _e323 = albedo_1;
    base_8 = (_e322 * _e323);
    param_241 = 1i;
    let _e325 = hasMap_u0028_i1_u003b((&param_241));
    if _e325 {
        param_242 = 1i;
        let _e326 = mapUV_u0028_i1_u003b((&param_242));
        let _e327 = textureSample(baseMapTexture, baseMapSampler, _e326);
        let _e328 = base_8;
        base_8 = (_e328 * _e327);
    }
    let _e331 = mapRegion_1[3u];
    flags = i32(_e331);
    let _e333 = flags;
    mode = (_e333 & 3i);
    let _e335 = flags;
    let _e337 = ((_e335 & 4i) == 0i);
    phi_480_ = _e337;
    if _e337 {
        let _e338 = backFace_u0028_();
        phi_480_ = _e338;
    }
    let _e340 = phi_480_;
    if _e340 {
        discard;
    }
    let _e341 = mode;
    let _e342 = (_e341 == 1i);
    phi_494_ = _e342;
    if _e342 {
        let _e344 = base_8[3u];
        let _e346 = mapRegion_1[2u];
        phi_494_ = (_e344 < _e346);
    }
    let _e349 = phi_494_;
    if _e349 {
        discard;
    }
    let _e350 = mode;
    if (_e350 != 2i) {
        base_8[3u] = 1f;
    }
    let _e353 = base_8;
    return _e353;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_20: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_1: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_243: i32;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_53: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;

    let _e333 = world_1;
    let _e334 = dpdx(_e333);
    dx_1 = _e334;
    let _e335 = world_1;
    let _e336 = dpdy(_e335);
    dy = _e336;
    param_243 = 2i;
    let _e337 = mapUV_u0028_i1_u003b((&param_243));
    normalUV = _e337;
    let _e338 = normalUV;
    let _e339 = dpdx(_e338);
    uvX_1 = _e339;
    let _e340 = normalUV;
    let _e341 = dpdy(_e340);
    uvY_1 = _e341;
    let _e343 = uvX_1[0u];
    let _e345 = uvY_1[1u];
    let _e348 = uvX_1[1u];
    let _e350 = uvY_1[0u];
    det_2 = ((_e343 * _e345) - (_e348 * _e350));
    let _e353 = det_2;
    let _e354 = det_2;
    let _e356 = uvX_1;
    let _e357 = uvX_1;
    let _e360 = uvY_1;
    let _e361 = uvY_1;
    if ((_e353 * _e354) <= ((0.0000000001f * dot(_e356, _e357)) * dot(_e360, _e361))) {
        let _e365 = (*n_20);
        return _e365;
    }
    let _e366 = dx_1;
    let _e368 = uvY_1[1u];
    let _e370 = dy;
    let _e372 = uvX_1[1u];
    let _e375 = det_2;
    du = (((_e366 * _e368) - (_e370 * _e372)) * sign(_e375));
    let _e378 = dy;
    let _e380 = uvX_1[0u];
    let _e382 = dx_1;
    let _e384 = uvY_1[0u];
    let _e387 = det_2;
    dv = (((_e378 * _e380) - (_e382 * _e384)) * sign(_e387));
    let _e390 = du;
    let _e391 = (*n_20);
    let _e392 = (*n_20);
    let _e393 = du;
    tangent = (_e390 - (_e391 * dot(_e392, _e393)));
    let _e397 = tangent;
    let _e398 = tangent;
    let _e400 = du;
    let _e401 = du;
    if (dot(_e397, _e398) <= (0.0000000001f * dot(_e400, _e401))) {
        let _e405 = (*n_20);
        return _e405;
    }
    let _e406 = tangent;
    tangent = normalize(_e406);
    let _e408 = (*n_20);
    let _e409 = tangent;
    bitangent = cross(_e408, _e409);
    let _e411 = bitangent;
    let _e412 = dv;
    handedness = dot(_e411, _e412);
    let _e414 = handedness;
    let _e415 = handedness;
    let _e417 = dv;
    let _e418 = dv;
    if ((_e414 * _e415) <= (0.0000000001f * dot(_e417, _e418))) {
        let _e422 = (*n_20);
        return _e422;
    }
    let _e423 = (*sampleRGB);
    local_53 = ((_e423 * 2f) - vec3(1f));
    let _e429 = unnamed.emissionNormal[3u];
    let _e430 = local_53;
    let _e432 = (_e430.xy * _e429);
    local_53[0u] = _e432.x;
    local_53[1u] = _e432.y;
    let _e437 = tangent;
    let _e439 = local_53[0u];
    let _e441 = bitangent;
    let _e442 = handedness;
    let _e446 = local_53[1u];
    let _e449 = (*n_20);
    let _e451 = local_53[2u];
    param_244 = (((_e437 * _e439) + ((_e441 * sign(_e442)) * _e446)) + (_e449 * _e451));
    let _e454 = (*n_20);
    param_245 = _e454;
    let _e455 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    return _e455;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_21: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_248: i32;
    var encoded: vec3<f32>;
    var param_249: i32;
    var xy: vec2<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: i32;
    var param_253: i32;
    var param_254: i32;
    var param_255: i32;
    var param_256: i32;
    var param_257: i32;
    var base_9: vec4<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_54: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: f32;
    var param_266: f32;
    var param_267: f32;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var transmittedFraction: f32;
    var local_55: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_13: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var l_8: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var local_56: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var local_57: f32;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec2<f32>;
    var param_286: f32;
    var param_287: vec3<f32>;
    var param_288: f32;
    var param_289: f32;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: f32;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: f32;
    var param_306: f32;
    var param_307: f32;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var first_4: i32;
    var count_5: i32;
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
    var param_311: i32;
    var entry_1: vec2<f32>;
    var local_59: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_8: i32;
    var param_312: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_313: i32;
    var intensity_1: vec4<f32>;
    var param_314: i32;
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
    var param_315: i32;
    var param_316: i32;
    var param_317: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_318: i32;
    var settings_1: vec4<f32>;
    var param_319: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_320: f32;
    var param_321: bool;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: f32;
    var local_60: f32;
    var param_326: i32;
    var param_327: i32;
    var param_328: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_332: f32;
    var param_333: f32;
    var param_334: vec3<f32>;
    var param_335: f32;
    var param_336: f32;
    var param_337: f32;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: f32;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: f32;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: f32;
    var param_365: f32;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_61: f32;
    var reflection_2: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: f32;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: f32;
    var param_378: f32;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var param_385: f32;
    var param_386: vec3<f32>;
    var view_1: i32;
    var param_387: i32;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: f32;
    var param_391: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: vec3<f32>;
    var param_394: f32;
    var radiance: vec3<f32>;
    var param_395: vec3<f32>;
    var fresnelLoss: f32;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: vec3<f32>;
    var phi_8444_: bool;
    var phi_8521_: bool;
    var phi_8631_: bool;
    var phi_8639_: bool;
    var phi_8651_: bool;
    var phi_8666_: bool;
    var phi_9153_: bool;

    let _e560 = unnamed.emissionNormal;
    emission = _e560.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e562 = surfaceNormal_1;
    param_246 = _e562;
    param_247 = vec3<f32>(0f, 1f, 0f);
    let _e563 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    n_21 = _e563;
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
    param_248 = 2i;
    let _e575 = hasMap_u0028_i1_u003b((&param_248));
    if _e575 {
        param_249 = 2i;
        let _e576 = mapUV_u0028_i1_u003b((&param_249));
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
        let _e598 = n_21;
        param_250 = _e598;
        let _e599 = encoded;
        param_251 = _e599;
        let _e600 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
        n_21 = _e600;
    }
    param_252 = 4i;
    let _e601 = hasMap_u0028_i1_u003b((&param_252));
    if _e601 {
        param_253 = 4i;
        let _e602 = mapUV_u0028_i1_u003b((&param_253));
        let _e603 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e602);
        let _e604 = _e603.yz;
        orm[1u] = _e604.x;
        orm[2u] = _e604.y;
    }
    param_254 = 8i;
    let _e609 = hasMap_u0028_i1_u003b((&param_254));
    if _e609 {
        param_255 = 8i;
        let _e610 = mapUV_u0028_i1_u003b((&param_255));
        let _e611 = textureSample(occlusionMapTexture, occlusionMapSampler, _e610);
        orm[0u] = _e611.x;
    }
    param_256 = 16i;
    let _e614 = hasMap_u0028_i1_u003b((&param_256));
    if _e614 {
        param_257 = 16i;
        let _e615 = mapUV_u0028_i1_u003b((&param_257));
        let _e616 = textureSample(emissiveMapTexture, emissiveMapSampler, _e615);
        let _e618 = emission;
        emission = (_e618 * _e616.xyz);
    }
    let _e620 = mappedBase_u0028_();
    base_9 = _e620;
    let _e621 = backFace_u0028_();
    if _e621 {
        let _e622 = n_21;
        n_21 = -(_e622);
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
            param_258 = _e633;
            param_259 = vec3<f32>(0f, 1f, 0f);
            let _e634 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_258), (&param_259));
            local_54 = _e634;
        } else {
            let _e635 = dpdx_5;
            param_260 = _e635;
            let _e636 = dpdy_5;
            param_261 = _e636;
            let _e637 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_260), (&param_261));
            local_54 = _e637;
        }
        let _e638 = local_54;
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
    phi_8444_ = _e666;
    if !(_e666) {
        let _e670 = unnamed_1.weatherData[0i];
        let _e673 = unnamed_1.weatherData[0i];
        let _e678 = unnamed_1.weatherData[1i][0u];
        let _e683 = unnamed_1.weatherData[1i][1u];
        phi_8444_ = (((dot(_e670, _e673) + _e678) + _e683) > 0f);
    }
    let _e687 = phi_8444_;
    weather = _e687;
    if NO_WEATHER {
        weather = false;
    }
    let _e688 = weather;
    if _e688 {
        let _e689 = base_9;
        b_5 = _e689.xyz;
        let _e691 = surfaceNormal_1;
        param_262 = _e691;
        param_263 = vec3<f32>(0f, 1f, 0f);
        let _e692 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_262), (&param_263));
        let _e693 = b_5;
        param_264 = _e693;
        let _e694 = metallic_5;
        param_265 = _e694;
        let _e695 = roughness_10;
        param_266 = _e695;
        let _e696 = ao_3;
        param_267 = _e696;
        let _e697 = n_21;
        param_268 = _e697;
        param_269 = _e692;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_264), (&param_265), (&param_266), (&param_267), (&param_268), (&param_269));
        let _e698 = param_264;
        b_5 = _e698;
        let _e699 = param_265;
        metallic_5 = _e699;
        let _e700 = param_266;
        roughness_10 = _e700;
        let _e701 = param_267;
        ao_3 = _e701;
        let _e702 = param_268;
        n_21 = _e702;
        let _e703 = b_5;
        base_9[0u] = _e703.x;
        base_9[1u] = _e703.y;
        base_9[2u] = _e703.z;
    }
    let _e713 = unnamed_1.localLights[2i][3u];
    if (_e713 > 0.5f) {
        let _e716 = metalRoughOcclusion[3u];
        let _e718 = metallic_5;
        local_55 = (clamp(_e716, 0f, 1f) * (1f - _e718));
    } else {
        local_55 = 0f;
    }
    let _e721 = local_55;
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
    phi_8521_ = _e737;
    if _e737 {
        let _e738 = scatter_2;
        phi_8521_ = any((_e738 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e742 = phi_8521_;
    isSoft = _e742;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e743 = surfaceNormal_1;
    param_270 = _e743;
    let _e744 = n_21;
    param_271 = _e744;
    let _e745 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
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
    param_272 = (_e786.xyz - _e788);
    let _e790 = n_21;
    param_273 = _e790;
    let _e791 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    v_13 = _e791;
    let _e793 = unnamed.sun;
    param_274 = _e793.xyz;
    param_275 = vec3<f32>(0f, 0f, 0f);
    let _e795 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    l_8 = _e795;
    let _e796 = isStrand;
    if _e796 {
        let _e799 = unnamed.drawFiber[3u];
        if (_e799 > 1.5f) {
            let _e801 = strand;
            let _e802 = v_13;
            param_276 = (_e801 + (_e802 * 0.5f));
            let _e805 = strand;
            param_277 = _e805;
            let _e806 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_276), (&param_277));
            local_56 = _e806;
        } else {
            let _e807 = v_13;
            let _e808 = strand;
            let _e809 = v_13;
            let _e810 = strand;
            param_278 = (_e807 - (_e808 * dot(_e809, _e810)));
            let _e814 = n_21;
            param_279 = _e814;
            let _e815 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
            local_56 = _e815;
        }
        let _e816 = local_56;
        n_21 = _e816;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8631_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e820 = unnamed_1.cascadeView[3u];
        phi_8631_ = (_e820 < 0.5f);
    }
    let _e823 = phi_8631_;
    phi_8639_ = _e823;
    if !(_e823) {
        let _e825 = n_21;
        let _e826 = l_8;
        phi_8639_ = (dot(_e825, _e826) > 0f);
    }
    let _e830 = phi_8639_;
    let _e831 = translucent;
    let _e833 = isSoft;
    let _e835 = isStrand;
    let _e836 = (((_e830 || _e831) || _e833) || _e835);
    phi_8651_ = _e836;
    if !(_e836) {
        let _e838 = debugView_u0028_();
        phi_8651_ = (_e838 == 9i);
    }
    let _e841 = phi_8651_;
    if _e841 {
        let _e842 = surfaceNormal_1;
        param_280 = _e842;
        let _e843 = n_21;
        param_281 = _e843;
        let _e844 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_280), (&param_281));
        let _e845 = translucent;
        phi_8666_ = _e845;
        if _e845 {
            let _e846 = n_21;
            let _e847 = l_8;
            phi_8666_ = (dot(_e846, _e847) < 0f);
        }
        let _e851 = phi_8666_;
        if _e851 {
            let _e854 = unnamed.drawThin[3u];
            local_57 = _e854;
        } else {
            local_57 = 0f;
        }
        param_282 = _e844;
        let _e855 = dpdx_5;
        param_283 = _e855;
        let _e856 = dpdy_5;
        param_284 = _e856;
        let _e857 = depthSlope_2;
        param_285 = _e857;
        let _e858 = local_57;
        param_286 = _e858;
        let _e859 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
        shadow_3 = _e859;
        let _e860 = shadow_3;
        if (_e860 > 0f) {
            let _e862 = isStrand;
            if _e862 {
                let _e863 = shadedBase;
                param_287 = _e863;
                let _e864 = roughness_10;
                param_288 = _e864;
                param_289 = 1f;
                let _e865 = strand;
                param_290 = _e865;
                let _e866 = v_13;
                param_291 = _e866;
                let _e867 = l_8;
                param_292 = _e867;
                let _e868 = shadow_3;
                param_293 = _e868;
                let _e869 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293));
                direct_1 = _e869;
            } else {
                let _e870 = isSoft;
                if _e870 {
                    let _e871 = shadedBase;
                    param_294 = _e871;
                    let _e872 = roughness_10;
                    param_295 = _e872;
                    param_296 = 1f;
                    let _e873 = scatter_2;
                    param_297 = _e873;
                    let _e874 = n_21;
                    param_298 = _e874;
                    let _e875 = smoothNormal_1;
                    param_299 = _e875;
                    let _e876 = v_13;
                    param_300 = _e876;
                    let _e877 = l_8;
                    param_301 = _e877;
                    let _e878 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301));
                    let _e879 = shadow_3;
                    param_302 = _e879;
                    let _e880 = scatter_2;
                    param_303 = _e880;
                    let _e881 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_302), (&param_303));
                    let _e882 = shadow_3;
                    direct_1 = (_e878 * (_e881 / vec3(_e882)));
                } else {
                    let _e886 = shadedBase;
                    param_304 = _e886;
                    let _e887 = metallic_5;
                    param_305 = _e887;
                    let _e888 = roughness_10;
                    param_306 = _e888;
                    param_307 = 1f;
                    let _e889 = n_21;
                    param_308 = _e889;
                    let _e890 = v_13;
                    param_309 = _e890;
                    let _e891 = l_8;
                    param_310 = _e891;
                    let _e892 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310));
                    direct_1 = _e892;
                }
            }
            let _e893 = translucent;
            if _e893 {
                let _e894 = farBase;
                let _e895 = n_21;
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
    first_4 = 0i;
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
            local_58 = 0i;
        } else {
            let _e954 = range_3;
            let _e956 = slices[0u];
            let _e960 = slices[1u];
            local_58 = i32(floor((log((_e954 / _e956)) * _e960)));
        }
        let _e964 = local_58;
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
            param_311 = (i32(_e986) + (_e988 / 2i));
            let _e991 = lightTexel_u0028_i1_u003b((&param_311));
            ranges = _e991;
            let _e992 = cluster;
            if ((_e992 & 1i) == 0i) {
                let _e995 = ranges;
                local_59 = _e995.xy;
            } else {
                let _e997 = ranges;
                local_59 = _e997.zw;
            }
            let _e999 = local_59;
            entry_1 = _e999;
            let _e1001 = entry_1[0u];
            first_4 = i32(_e1001);
            let _e1004 = entry_1[1u];
            count_5 = i32(_e1004);
        }
    }
    k_4 = 0i;
    loop {
        let _e1006 = k_4;
        let _e1007 = count_5;
        if (_e1006 < _e1007) {
            let _e1009 = first_4;
            let _e1010 = k_4;
            item = (_e1009 + _e1010);
            let _e1015 = unnamed_1.localLights[2i][2u];
            let _e1017 = item;
            param_312 = (i32(_e1015) + (_e1017 / 4i));
            let _e1020 = lightTexel_u0028_i1_u003b((&param_312));
            let _e1021 = item;
            let _e1022 = (_e1021 & 3i);
            i_8 = i32(select(select(select(_e1020[0i], _e1020[1i], (1i == _e1022)), _e1020[2i], (2i == _e1022)), _e1020[3i], (3i == _e1022)));
            let _e1038 = i_8;
            offset_14 = (4i * _e1038);
            let _e1040 = offset_14;
            param_313 = _e1040;
            let _e1041 = lightTexel_u0028_i1_u003b((&param_313));
            source = _e1041;
            let _e1042 = offset_14;
            param_314 = (_e1042 + 1i);
            let _e1044 = lightTexel_u0028_i1_u003b((&param_314));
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
                param_315 = _e1094;
                let _e1095 = lightTexel_u0028_i1_u003b((&param_315));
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
                    param_316 = (_e1109 + 1i);
                    let _e1111 = lightTexel_u0028_i1_u003b((&param_316));
                    areaSide_2 = _e1111;
                    let _e1112 = moreAt;
                    param_317 = (_e1112 + 2i);
                    let _e1114 = lightTexel_u0028_i1_u003b((&param_317));
                    areaRise_2 = _e1114;
                }
            }
            let _e1115 = translucent;
            let _e1116 = isSoft;
            let _e1118 = isStrand;
            litThrough = ((_e1115 || _e1116) || _e1118);
            let _e1120 = n_21;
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
            param_318 = (_e1154 + 2i);
            let _e1156 = lightTexel_u0028_i1_u003b((&param_318));
            cone = _e1156;
            let _e1157 = offset_14;
            param_319 = (_e1157 + 3i);
            let _e1159 = lightTexel_u0028_i1_u003b((&param_319));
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
                param_320 = _e1207;
                let _e1208 = spot_1;
                param_321 = _e1208;
                let _e1209 = source;
                param_322 = _e1209.xyz;
                let _e1211 = toward;
                param_323 = _e1211;
                param_324 = sqrt(_e1204);
                let _e1212 = shadowSpread_1;
                param_325 = _e1212;
                let _e1213 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_320), (&param_321), (&param_322), (&param_323), (&param_324), (&param_325));
                seen_1 = _e1213;
            }
            phi_9153_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1216 = lampMore[3u];
                phi_9153_ = (_e1216 <= 0.5f);
            }
            let _e1219 = phi_9153_;
            if _e1219 {
                local_60 = 1f;
            } else {
                let _e1221 = lampMore[3u];
                let _e1224 = world_1;
                let _e1225 = smokeBall;
                let _e1229 = smokeBall[3u];
                let _e1230 = toward;
                let _e1233 = source;
                let _e1236 = i_8;
                param_326 = _e1236;
                param_327 = (i32(_e1221) - 1i);
                param_328 = (((_e1224 + _e1225.xyz) + (_e1230 * _e1229)) - _e1233.xyz);
                let _e1237 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_326), (&param_327), (&param_328));
                local_60 = _e1237;
            }
            let _e1238 = local_60;
            let _e1239 = seen_1;
            seen_1 = (_e1239 * _e1238);
            let _e1241 = seen_1;
            let _e1242 = attenuation;
            attenuation = (_e1242 * _e1241);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1244 = isArea;
            if _e1244 {
                let _e1245 = cone;
                let _e1247 = toward;
                if (dot(_e1245.xyz, _e1247) >= 0f) {
                    continue;
                }
                let _e1250 = delta_1;
                param_329 = _e1250;
                let _e1251 = areaSide_2;
                param_330 = _e1251.xyz;
                let _e1253 = areaRise_2;
                param_331 = _e1253.xyz;
                let _e1255 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331));
                areaArriving = _e1255;
                let _e1256 = areaArriving;
                solidAngle_1 = length(_e1256);
                let _e1258 = solidAngle_1;
                if (_e1258 <= 0.000000001f) {
                    continue;
                }
                let _e1260 = areaArriving;
                let _e1261 = solidAngle_1;
                toward = (_e1260 / vec3(_e1261));
                let _e1264 = d2_;
                let _e1266 = solidAngle_1;
                let _e1269 = lampMore[2u];
                let _e1271 = attenuation;
                attenuation = (_e1271 * ((max(_e1264, 0.0001f) * _e1266) / _e1269));
                let _e1273 = n_21;
                let _e1274 = toward;
                areaUpright = dot(_e1273, _e1274);
                let _e1276 = litThrough;
                if !(_e1276) {
                    let _e1278 = solidAngle_1;
                    let _e1280 = areaUpright;
                    param_332 = _e1280;
                    param_333 = (_e1278 / 3.1415927f);
                    let _e1281 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_332), (&param_333));
                    areaRisen = _e1281;
                    let _e1282 = shadedBase;
                    param_334 = _e1282;
                    let _e1283 = metallic_5;
                    param_335 = _e1283;
                    let _e1284 = roughness_10;
                    param_336 = _e1284;
                    let _e1286 = settings_1[3u];
                    param_337 = _e1286;
                    let _e1287 = n_21;
                    param_338 = _e1287;
                    let _e1288 = v_13;
                    param_339 = _e1288;
                    let _e1289 = delta_1;
                    param_340 = _e1289;
                    let _e1290 = areaSide_2;
                    param_341 = _e1290.xyz;
                    let _e1292 = areaRise_2;
                    param_342 = _e1292.xyz;
                    let _e1294 = cone;
                    param_343 = _e1294.xyz;
                    let _e1296 = solidAngle_1;
                    param_344 = _e1296;
                    let _e1297 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344));
                    lampHighlight = _e1297;
                    let _e1298 = toward;
                    let _e1299 = n_21;
                    let _e1300 = areaUpright;
                    areaLeaning = (_e1298 - (_e1299 * _e1300));
                    let _e1303 = areaLeaning;
                    areaTilt = length(_e1303);
                    let _e1305 = areaTilt;
                    if (_e1305 > 0.00001f) {
                        let _e1307 = n_21;
                        let _e1308 = areaRisen;
                        let _e1310 = areaLeaning;
                        let _e1311 = areaRisen;
                        let _e1312 = areaRisen;
                        let _e1317 = areaTilt;
                        toward = ((_e1307 * _e1308) + (_e1310 * (sqrt(max(0f, (1f - (_e1311 * _e1312)))) / _e1317)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1322 = isStrand;
            if _e1322 {
                let _e1323 = shadedBase;
                param_345 = _e1323;
                let _e1324 = roughness_10;
                param_346 = _e1324;
                let _e1326 = settings_1[3u];
                param_347 = _e1326;
                let _e1327 = strand;
                param_348 = _e1327;
                let _e1328 = v_13;
                param_349 = _e1328;
                let _e1329 = toward;
                param_350 = _e1329;
                let _e1330 = seen_1;
                param_351 = _e1330;
                let _e1331 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351));
                reflected = _e1331;
            } else {
                let _e1332 = isSoft;
                if _e1332 {
                    let _e1333 = shadedBase;
                    param_352 = _e1333;
                    let _e1334 = roughness_10;
                    param_353 = _e1334;
                    let _e1336 = settings_1[3u];
                    param_354 = _e1336;
                    let _e1337 = scatter_2;
                    param_355 = _e1337;
                    let _e1338 = n_21;
                    param_356 = _e1338;
                    let _e1339 = smoothNormal_1;
                    param_357 = _e1339;
                    let _e1340 = v_13;
                    param_358 = _e1340;
                    let _e1341 = toward;
                    param_359 = _e1341;
                    let _e1342 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_352), (&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359));
                    let _e1343 = seen_1;
                    param_360 = _e1343;
                    let _e1344 = scatter_2;
                    param_361 = _e1344;
                    let _e1345 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_360), (&param_361));
                    let _e1346 = seen_1;
                    reflected = (_e1342 * (_e1345 / vec3(max(_e1346, 0.00001f))));
                } else {
                    let _e1351 = shadedBase;
                    param_362 = _e1351;
                    let _e1352 = metallic_5;
                    param_363 = _e1352;
                    let _e1353 = roughness_10;
                    param_364 = _e1353;
                    let _e1355 = settings_1[3u];
                    param_365 = _e1355;
                    let _e1356 = n_21;
                    param_366 = _e1356;
                    let _e1357 = v_13;
                    param_367 = _e1357;
                    let _e1358 = toward;
                    param_368 = _e1358;
                    let _e1359 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368));
                    reflected = _e1359;
                }
            }
            let _e1360 = lampHighlight;
            let _e1361 = reflected;
            reflected = (_e1361 + _e1360);
            let _e1363 = translucent;
            if _e1363 {
                let _e1364 = farBase;
                let _e1365 = n_21;
                let _e1366 = toward;
                let _e1372 = reflected;
                reflected = (_e1372 + (_e1364 * (0.96f * max(-(dot(_e1365, _e1366)), 0f))));
            }
            let _e1374 = reflected;
            let _e1375 = intensity_1;
            let _e1378 = attenuation;
            let _e1381 = direct_1;
            direct_1 = (_e1381 + ((_e1374 * _e1375.xyz) * (_e1378 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1383 = k_4;
            k_4 = (_e1383 + 1i);
        }
    }
    let _e1385 = isStrand;
    if _e1385 {
        let _e1386 = roughness_10;
        local_61 = max(_e1386, 0.8f);
    } else {
        let _e1388 = roughness_10;
        local_61 = _e1388;
    }
    let _e1389 = shadedBase;
    param_369 = _e1389;
    let _e1390 = metallic_5;
    param_370 = _e1390;
    let _e1391 = local_61;
    param_371 = _e1391;
    let _e1392 = ao_3;
    param_372 = _e1392;
    let _e1393 = n_21;
    param_373 = _e1393;
    let _e1394 = v_13;
    param_374 = _e1394;
    let _e1395 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
    let _e1396 = param_375;
    reflection_2 = _e1396;
    ambient_1 = _e1395;
    let _e1397 = translucent;
    if _e1397 {
        let _e1398 = n_21;
        let _e1400 = farBase;
        param_376 = _e1400;
        param_377 = 0f;
        param_378 = 1f;
        let _e1401 = ao_3;
        param_379 = _e1401;
        param_380 = -(_e1398);
        let _e1402 = v_13;
        param_381 = _e1402;
        let _e1403 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382));
        let _e1404 = param_382;
        mirrored = _e1404;
        behind_1 = _e1403;
        let _e1405 = behind_1;
        let _e1406 = mirrored;
        let _e1408 = ambient_1;
        ambient_1 = (_e1408 + (_e1405 - _e1406));
    }
    let _e1410 = shadedBase;
    param_383 = _e1410;
    let _e1411 = metallic_5;
    param_384 = _e1411;
    let _e1412 = ao_3;
    param_385 = _e1412;
    let _e1413 = n_21;
    param_386 = _e1413;
    let _e1414 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_383), (&param_384), (&param_385), (&param_386));
    flash_1 = _e1414;
    let _e1415 = debugView_u0028_();
    view_1 = _e1415;
    let _e1416 = view_1;
    if (_e1416 != 0i) {
        let _e1418 = direct_1;
        let _e1419 = flash_1;
        let _e1423 = unnamed.sun[3u];
        let _e1425 = ambient_1;
        let _e1426 = reflection_2;
        let _e1430 = unnamed.sun[3u];
        let _e1432 = reflection_2;
        let _e1435 = unnamed.sun[3u];
        let _e1437 = view_1;
        param_387 = _e1437;
        let _e1438 = base_9;
        param_388 = _e1438.xyz;
        let _e1440 = n_21;
        param_389 = _e1440;
        let _e1441 = roughness_10;
        param_390 = _e1441;
        param_391 = ((_e1418 + _e1419) * _e1423);
        param_392 = ((_e1425 - _e1426) * _e1430);
        param_393 = (_e1432 * _e1435);
        let _e1442 = shadow_3;
        param_394 = _e1442;
        let _e1443 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_387), (&param_388), (&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394));
        return _e1443;
    }
    let _e1444 = flash_1;
    let _e1445 = ambient_1;
    ambient_1 = (_e1445 + _e1444);
    let _e1447 = direct_1;
    let _e1448 = ambient_1;
    let _e1450 = emission;
    param_395 = ((_e1447 + _e1448) + _e1450);
    let _e1452 = applyHaze_u0028_vf3_u003b((&param_395));
    let _e1455 = unnamed.sun[3u];
    radiance = (_e1452 * _e1455);
    let _e1457 = transmittedFraction;
    if (_e1457 > 0f) {
        let _e1459 = n_21;
        let _e1460 = v_13;
        fresnelLoss = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e1459, _e1460), 0f, 1f)), 5f))));
        let _e1468 = n_21;
        param_396 = _e1468;
        let _e1469 = v_13;
        param_397 = _e1469;
        let _e1470 = roughness_10;
        param_398 = _e1470;
        let _e1471 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_396), (&param_397), (&param_398));
        let _e1472 = base_9;
        let _e1475 = transmittedFraction;
        let _e1476 = fresnelLoss;
        let _e1480 = radiance;
        radiance = (_e1480 + ((_e1471 * _e1472.xyz) * (_e1475 * (1f - _e1476))));
    }
    let _e1483 = surfaceMode[1u];
    if (_e1483 > 0.5f) {
        let _e1485 = radiance;
        let _e1488 = clamp(_e1485, vec3(0f), vec3(65504f));
        let _e1490 = base_9[3u];
        return vec4<f32>(_e1488.x, _e1488.y, _e1488.z, _e1490);
    }
    let _e1495 = radiance;
    param_399 = _e1495;
    let _e1496 = linearToSrgb_u0028_vf3_u003b((&param_399));
    let _e1498 = base_9[3u];
    return vec4<f32>(_e1496.x, _e1496.y, _e1496.z, _e1498);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e316 = gl_FragCoord_1;
    let _e319 = unnamed.pixelToNdc;
    let _e323 = unnamed.pixelToNdc;
    let _e325 = ((_e316.xy * _e319.xy) + _e323.zw);
    let _e328 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e325.x, _e325.y, 1f, _e328);
    let _e333 = unnamed.drawMaterial;
    let _e334 = _e333.xy;
    let _e336 = unnamed.drawTransmission;
    let _e337 = _e336.yz;
    surfaceMode = vec4<f32>(_e334.x, _e334.y, _e337.x, _e337.y);
    let _e344 = unnamed.drawFactors;
    let _e345 = _e344.xyz;
    let _e348 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e345.x, _e345.y, _e345.z, _e348);
    let _e353 = physicalColor_u0028_();
    pixel = _e353;
    let _e354 = debugView_u0028_();
    if (_e354 == 0i) {
        let _e356 = softEdge_u0028_();
        let _e358 = pixel[3u];
        pixel[3u] = (_e358 * _e356);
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
