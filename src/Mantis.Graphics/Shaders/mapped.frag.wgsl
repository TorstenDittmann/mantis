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

    let _e324 = screenPosition[3u];
    reach = _e324;
    let _e325 = reach;
    if (_e325 <= 0f) {
        return 1f;
    }
    let _e327 = screenPosition;
    let _e330 = screenPosition[2u];
    ndc = (_e327.xy / vec2(_e330));
    let _e333 = ndc;
    uv = ((_e333 * 0.5f) + vec2(0.5f));
    let _e338 = uv[1u];
    uv[1u] = (1f - _e338);
    let _e341 = uv;
    let _e342 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e341, 0f);
    d = _e342.x;
    let _e344 = d;
    if (_e344 >= 0.9999998f) {
        return 1f;
    }
    let _e347 = unnamed_1.cameraInverse;
    let _e348 = ndc;
    let _e349 = d;
    hit = (_e347 * vec4<f32>(_e348.x, _e348.y, _e349, 1f));
    let _e355 = hit[3u];
    let _e356 = hit;
    let _e359 = (_e356.xyz / vec3(_e355));
    hit[0u] = _e359.x;
    hit[1u] = _e359.y;
    hit[2u] = _e359.z;
    let _e366 = hit;
    let _e368 = world_1;
    behind = (_e366.xyz - _e368);
    let _e370 = behind;
    let _e371 = world_1;
    let _e373 = unnamed.camera;
    if (dot(_e370, (_e371 - _e373.xyz)) > 0f) {
        let _e378 = behind;
        local = length(_e378);
    } else {
        local = 0f;
    }
    let _e380 = local;
    gap = _e380;
    let _e381 = reach;
    let _e382 = gap;
    return smoothstep(0f, _e381, _e382);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e316 = mapRegion_1[3u];
    return ((i32(_e316) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e316 = (*c);
    (*c) = clamp(_e316, vec3(0f), vec3(1f));
    let _e320 = (*c);
    let _e325 = (*c);
    let _e327 = (*c);
    return select(((pow(_e320, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e325 * 12.92f), (_e327 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e316 = (*c_1);
    let _e322 = (*c_1);
    let _e325 = (*c_1);
    return select(pow(((_e316 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e322 / vec3(12.92f)), (_e325 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_8073_: bool;

    let _e330 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e330));
    let _e333 = gl_FragCoord_1;
    let _e335 = size;
    uv_1 = (_e333.xy / _e335);
    let _e338 = surfaceMode[3u];
    if (_e338 > 0f) {
        let _e340 = (*v);
        let _e342 = (*n);
        let _e344 = surfaceMode[2u];
        ray = refract(-(_e340), _e342, (1f / max(_e344, 1f)));
        let _e349 = unnamed_1.cameraViewProjection;
        let _e350 = world_1;
        entry = (_e349 * vec4<f32>(_e350.x, _e350.y, _e350.z, 1f));
        let _e357 = unnamed_1.cameraViewProjection;
        let _e358 = world_1;
        let _e359 = ray;
        let _e361 = surfaceMode[3u];
        let _e363 = (_e358 + (_e359 * _e361));
        exitClip = (_e357 * vec4<f32>(_e363.x, _e363.y, _e363.z, 1f));
        let _e370 = entry[3u];
        let _e371 = (_e370 > 0f);
        phi_8073_ = _e371;
        if _e371 {
            let _e373 = exitClip[3u];
            phi_8073_ = (_e373 > 0f);
        }
        let _e376 = phi_8073_;
        if _e376 {
            let _e377 = exitClip;
            let _e380 = exitClip[3u];
            let _e383 = entry;
            let _e386 = entry[3u];
            screenShift = (((_e377.xy / vec2(_e380)) - (_e383.xy / vec2(_e386))) * 0.5f);
            let _e392 = screenShift[1u];
            screenShift[1u] = -(_e392);
            let _e395 = screenShift;
            let _e396 = uv_1;
            uv_1 = (_e396 + _e395);
        }
    }
    let _e398 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e398));
    let _e403 = uv_1;
    let _e404 = size;
    let _e407 = limit;
    let _e409 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e403, (vec2(0.5f) / _e404), _e407));
    c_2 = _e409.xyz;
    let _e411 = (*roughness);
    let _e412 = (*roughness);
    let _e416 = size[1u];
    blurTexels = (((_e411 * _e412) * 0.02f) * _e416);
    let _e418 = blurTexels;
    if (_e418 >= 1f) {
        let _e420 = blurTexels;
        let _e421 = size;
        step_ = (vec2(_e420) / _e421);
        let _e424 = uv_1;
        let _e426 = step_[0u];
        let _e428 = step_[1u];
        let _e431 = size;
        let _e434 = limit;
        let _e436 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e424 + vec2<f32>(_e426, _e428)), (vec2(0.5f) / _e431), _e434));
        let _e438 = c_2;
        c_2 = (_e438 + _e436.xyz);
        let _e440 = uv_1;
        let _e442 = step_[0u];
        let _e445 = step_[1u];
        let _e448 = size;
        let _e451 = limit;
        let _e453 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e440 + vec2<f32>(-(_e442), _e445)), (vec2(0.5f) / _e448), _e451));
        let _e455 = c_2;
        c_2 = (_e455 + _e453.xyz);
        let _e457 = uv_1;
        let _e459 = step_[0u];
        let _e461 = step_[1u];
        let _e465 = size;
        let _e468 = limit;
        let _e470 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e457 + vec2<f32>(_e459, -(_e461))), (vec2(0.5f) / _e465), _e468));
        let _e472 = c_2;
        c_2 = (_e472 + _e470.xyz);
        let _e474 = uv_1;
        let _e475 = step_;
        let _e477 = size;
        let _e480 = limit;
        let _e482 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e474 - _e475), (vec2(0.5f) / _e477), _e480));
        let _e484 = c_2;
        c_2 = (_e484 + _e482.xyz);
        let _e486 = c_2;
        c_2 = (_e486 * 0.2f);
    }
    let _e489 = surfaceMode[1u];
    if (_e489 > 0.5f) {
        let _e491 = c_2;
        local_1 = _e491;
    } else {
        let _e492 = c_2;
        param = _e492;
        let _e493 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e493;
    }
    let _e494 = local_1;
    return _e494;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e318 = unnamed_1.hazeColors[1i];
    let _e320 = (*light);
    let _e323 = (*light);
    return (_e318.xyz * ((0.42f * pow(_e320, 38f)) + (0.29f * pow(_e323, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e319 = unnamed.sun;
    let _e322 = unnamed.sun;
    if (dot(_e319.xyz, _e322.xyz) > 0.00000000000000000001f) {
        let _e326 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e326, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e330 = local_2;
    away = _e330;
    let _e332 = unnamed.fog;
    let _e336 = unnamed_1.hazeColors[0i];
    let _e338 = away;
    return mix(_e332.xyz, _e336.xyz, vec3(_e338));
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

    let _e326 = unnamed.fog[3u];
    if (_e326 <= 0f) {
        let _e328 = (*c_3);
        return _e328;
    }
    let _e329 = world_1;
    let _e331 = unnamed.camera;
    path = (_e329 - _e331.xyz);
    let _e334 = path;
    dist = length(_e334);
    let _e336 = path;
    let _e337 = dist;
    let _e342 = unnamed.sun;
    light_2 = max(0f, dot((_e336 / vec3(max(_e337, 0.001f))), _e342.xyz));
    let _e348 = unnamed.fog[3u];
    let _e350 = dist;
    let _e355 = world_1[1u];
    air = (1f - exp(((-(_e348) * max(0f, (_e350 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e355 * 0.05f)), 0f, 1f))))));
    let _e364 = light_2;
    param_1 = _e364;
    let _e365 = hazeColor_u0028_f1_u003b((&param_1));
    let _e366 = light_2;
    param_2 = _e366;
    let _e367 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e365 + _e367);
    let _e369 = (*c_3);
    let _e370 = airColor;
    param_3 = _e370;
    let _e371 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e372 = air;
    return mix(_e369, _e371, vec3(_e372));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e319 = unnamed_1.bakedLight[0i];
    let _e322 = (*x);
    let _e323 = (*y);
    let _e326 = textureLoad(environmentMapTexture, (vec2<i32>(_e319.xy) + vec2<i32>(_e322, _e323)), 0i);
    return _e326;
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
    var phi_5047_: bool;
    var phi_5054_: bool;

    let _e338 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e338.xyz);
    phi_5047_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e345 = unnamed_1.bakedLight[0i][2u];
        phi_5047_ = (_e345 < 0.5f);
    }
    let _e348 = phi_5047_;
    phi_5054_ = _e348;
    if !(_e348) {
        let _e351 = count[0u];
        phi_5054_ = (_e351 < 1i);
    }
    let _e354 = phi_5054_;
    if _e354 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e355 = world_1;
    let _e358 = unnamed_1.bakedLight[1i];
    let _e363 = unnamed_1.bakedLight[2i];
    cell = ((_e355 - _e358.xyz) / _e363.xyz);
    let _e366 = count;
    last = vec3<f32>((_e366 - vec3(1i)));
    let _e370 = cell;
    let _e372 = cell;
    let _e373 = last;
    beyond = max(-(_e370), (_e372 - _e373));
    let _e377 = beyond[0u];
    let _e379 = beyond[1u];
    let _e381 = beyond[2u];
    if (max(_e377, max(_e379, _e381)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e385 = cell;
    let _e389 = last;
    at = vec3<i32>(clamp(floor((_e385 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e389));
    let _e395 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e395) / 8i);
    let _e399 = at[2u];
    let _e401 = count[1u];
    let _e404 = at[1u];
    let _e407 = count[0u];
    let _e410 = at[0u];
    index = ((((_e399 * _e401) + _e404) * _e407) + _e410);
    let _e412 = index;
    let _e413 = columns;
    x_1 = ((_e412 - (i32(floor((f32(_e412) / f32(_e413)))) * _e413)) * 8i);
    let _e425 = unnamed_1.bakedLight[1i][3u];
    let _e427 = index;
    let _e428 = columns;
    y_1 = (i32(_e425) + ((_e427 / _e428) * 9i));
    let _e432 = x_1;
    param_4 = (_e432 + 3i);
    let _e434 = y_1;
    param_5 = _e434;
    let _e435 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e435.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e438 = (*n_1);
    across = vec4<f32>(1f, _e438.x, _e438.y, _e438.z);
    let _e443 = x_1;
    param_6 = _e443;
    let _e444 = y_1;
    param_7 = _e444;
    let _e445 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e446 = across;
    let _e448 = x_1;
    param_8 = (_e448 + 1i);
    let _e450 = y_1;
    param_9 = _e450;
    let _e451 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e452 = across;
    let _e454 = x_1;
    param_10 = (_e454 + 2i);
    let _e456 = y_1;
    param_11 = _e456;
    let _e457 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e458 = across;
    light_3 = vec3<f32>(dot(_e445, _e446), dot(_e451, _e452), dot(_e457, _e458));
    let _e461 = light_3;
    let _e465 = unnamed_1.skyLight[1i];
    let _e470 = unnamed.sun[3u];
    param_12 = ((max(_e461, vec3<f32>(0f, 0f, 0f)) * _e465.xyz) * _e470);
    let _e472 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e472;
}

fn debugDraw_u0028_() -> i32 {
    let _e316 = mapRegion_1[3u];
    return (i32(_e316) >> u32(10i));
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
    let _e330 = (*view);
    if (_e330 == 1i) {
        let _e332 = (*base);
        param_13 = _e332;
        let _e333 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e333;
    } else {
        let _e334 = (*view);
        if (_e334 == 2i) {
            let _e336 = (*n_2);
            c_4 = clamp(((_e336 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e343 = (*view);
            if (_e343 == 3i) {
                let _e345 = (*roughness_1);
                c_4 = vec3(_e345);
            } else {
                let _e347 = (*view);
                if (_e347 == 4i) {
                    let _e349 = world_1;
                    let _e351 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e349, _e351.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e360 = (*view);
                    if (_e360 == 5i) {
                        let _e362 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e362 + 1i)) * 10368889u) & 16777215u);
                        let _e367 = id;
                        let _e371 = id;
                        let _e376 = id;
                        c_4 = (vec3<f32>(f32((_e367 >> u32(16i))), f32(((_e371 >> u32(8i)) & 255u)), f32((_e376 & 255u))) / vec3(255f));
                    } else {
                        let _e382 = (*view);
                        if (_e382 == 6i) {
                            let _e384 = (*direct);
                            param_14 = _e384;
                            let _e385 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e385;
                        } else {
                            let _e386 = (*view);
                            if (_e386 == 7i) {
                                let _e388 = (*indirect);
                                param_15 = _e388;
                                let _e389 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e389;
                            } else {
                                let _e390 = (*view);
                                if (_e390 == 8i) {
                                    let _e392 = (*reflection);
                                    param_16 = _e392;
                                    let _e393 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e393;
                                } else {
                                    let _e394 = (*view);
                                    if (_e394 == 9i) {
                                        let _e396 = (*shadow);
                                        c_4 = vec3(_e396);
                                    } else {
                                        let _e398 = (*view);
                                        if (_e398 == 12i) {
                                            let _e400 = (*n_2);
                                            param_17 = _e400;
                                            let _e401 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e401;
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
    let _e402 = c_4;
    return vec4<f32>(_e402.x, _e402.y, _e402.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e321 = unnamed_1.rainMap[2i][1u];
    side = i32(_e321);
    let _e323 = side;
    let _e325 = (*at_1);
    (*at_1) = (_e325 & vec2((_e323 - 1i)));
    let _e328 = (*layer);
    let _e329 = side;
    let _e335 = (*at_1)[0u];
    let _e340 = (*at_1)[1u];
    let _e342 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e328 * (_e329 >> u32(2i)))) + (_e335 >> u32(2i))), _e340), 0i);
    let _e344 = (*at_1)[0u];
    let _e345 = (_e344 & 3i);
    return select(select(select(_e342[0i], _e342[1i], (1i == _e345)), _e342[2i], (2i == _e345)), _e342[3i], (3i == _e345));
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
    var phi_3286_: bool;

    let _e336 = (*layer_1);
    if (_e336 == 0i) {
        let _e341 = unnamed_1.rainMap[2i][2u];
        local_3 = _e341;
    } else {
        let _e345 = unnamed_1.rainMap[2i][3u];
        local_3 = _e345;
    }
    let _e346 = local_3;
    if (_e346 < 0.5f) {
        return 0f;
    }
    let _e348 = (*layer_1);
    let _e351 = unnamed_1.rainMap[_e348];
    window = _e351;
    let _e352 = (*p);
    let _e354 = window;
    let _e357 = (*p)[1u];
    let _e363 = unnamed_1.rainMap[2i][0u];
    let _e366 = (*n_3);
    at_2 = ((((_e352.xz + (_e354.zw * _e357)) / vec2(_e363)) + (_e366.xz * 1.5f)) - vec2(0.5f));
    let _e373 = (*p)[1u];
    let _e377 = unnamed_1.rainMap[2i][0u];
    let _e380 = (*n_3)[1u];
    height = (_e373 + ((1.5f * _e377) * _e380));
    let _e383 = at_2;
    first = floor(_e383);
    let _e385 = first;
    let _e386 = window;
    inside = (_e385 - _e386.xy);
    let _e389 = inside;
    let _e391 = any((_e389 < vec2<f32>(0f, 0f)));
    phi_3286_ = _e391;
    if !(_e391) {
        let _e393 = inside;
        let _e397 = unnamed_1.rainMap[2i][1u];
        phi_3286_ = any((_e393 >= vec2((_e397 - 1f))));
    }
    let _e403 = phi_3286_;
    if _e403 {
        return 0f;
    }
    let _e404 = first;
    texel = vec2<i32>(_e404);
    let _e406 = at_2;
    let _e407 = first;
    f = (_e406 - _e407);
    let _e409 = texel;
    param_18 = _e409;
    let _e410 = (*layer_1);
    param_19 = _e410;
    let _e411 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e412 = texel;
    param_20 = (_e412 + vec2<i32>(1i, 0i));
    let _e414 = (*layer_1);
    param_21 = _e414;
    let _e415 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e416 = texel;
    param_22 = (_e416 + vec2<i32>(0i, 1i));
    let _e418 = (*layer_1);
    param_23 = _e418;
    let _e419 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e420 = texel;
    param_24 = (_e420 + vec2<i32>(1i, 1i));
    let _e422 = (*layer_1);
    param_25 = _e422;
    let _e423 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e411, _e415, _e419, _e423);
    let _e425 = above;
    let _e426 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e425 > vec4(_e426)));
    let _e431 = covered[0u];
    let _e433 = covered[1u];
    let _e435 = f[0u];
    let _e438 = covered[2u];
    let _e440 = covered[3u];
    let _e442 = f[0u];
    let _e445 = f[1u];
    return mix(mix(_e431, _e433, _e435), mix(_e438, _e440, _e442), _e445);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e319 = (*v_1);
    let _e320 = (*v_1);
    length2_ = dot(_e319, _e320);
    let _e322 = length2_;
    if (_e322 > 0.00000000000000000001f) {
        let _e324 = (*v_1);
        let _e325 = length2_;
        local_4 = (_e324 * inverseSqrt(_e325));
    } else {
        let _e328 = (*fallback);
        local_4 = _e328;
    }
    let _e329 = local_4;
    return _e329;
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

    let _e329 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e329);
    let _e333 = unnamed_1.weatherData[2i];
    let _e338 = unnamed_1.weatherData[3i][3u];
    slant = (_e333.xy / vec2(max(_e338, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e342 = i;
        if (_e342 < 8i) {
            let _e344 = i;
            let _e345 = count_1;
            if (_e344 >= _e345) {
                break;
            }
            let _e347 = i;
            let _e352 = unnamed_1.weatherData[(4i + (2i * _e347))];
            lo = _e352.xyz;
            let _e354 = i;
            let _e359 = unnamed_1.weatherData[(5i + (2i * _e354))];
            hi = _e359.xyz;
            let _e362 = lo[1u];
            let _e364 = (*p_1)[1u];
            h = (_e362 - _e364);
            let _e366 = h;
            if (_e366 < 0f) {
                continue;
            }
            let _e368 = (*p_1);
            let _e370 = slant;
            let _e371 = h;
            q = (_e368.xz - (_e370 * _e371));
            let _e375 = q[0u];
            let _e377 = lo[0u];
            let _e380 = hi[0u];
            let _e382 = q[0u];
            let _e386 = q[1u];
            let _e388 = lo[2u];
            let _e391 = hi[2u];
            let _e393 = q[1u];
            inside_1 = min(min((_e375 - _e377), (_e380 - _e382)), min((_e386 - _e388), (_e391 - _e393)));
            let _e397 = h;
            edge = (0.08f + (0.03f * _e397));
            let _e400 = cover;
            let _e401 = edge;
            let _e403 = edge;
            let _e404 = inside_1;
            cover = max(_e400, smoothstep(-(_e401), _e403, _e404));
            continue;
        } else {
            break;
        }
        continuing {
            let _e407 = i;
            i = (_e407 + 1i);
        }
    }
    let _e409 = cover;
    return _e409;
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

    let _e331 = unnamed_1.weatherData[1i][2u];
    flash = _e331;
    let _e332 = flash;
    if (NO_WEATHER || (_e332 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e335 = world_1;
    param_26 = _e335;
    let _e336 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e337 = surfaceNormal_1;
    param_27 = _e337;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e338 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e339 = world_1;
    param_29 = _e339;
    param_30 = _e338;
    param_31 = 0i;
    let _e340 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e336, _e340);
    let _e342 = cover_1;
    open = (1f - (0.75f * _e342));
    let _e345 = flash;
    let _e346 = open;
    let _e350 = unnamed_1.weatherData[3i];
    let _e353 = (*base_1);
    let _e355 = (*metallic);
    let _e358 = (*ao);
    let _e361 = (*n_4)[1u];
    return (((((_e350.xyz * (_e345 * _e346)) * _e353) * (1f - _e355)) * _e358) * (0.35f + (0.65f * max(_e361, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e317 = (*uv_2);
    let _e318 = (*pitch);
    let _e323 = (*pitch);
    return ((vec2(1f) + (_e317 * (_e318 - 2f))) / vec2(_e323));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4105_: bool;

    let _e317 = (*ray_1);
    a = abs(_e317);
    let _e320 = a[0u];
    let _e322 = a[1u];
    let _e323 = (_e320 >= _e322);
    phi_4105_ = _e323;
    if _e323 {
        let _e325 = a[0u];
        let _e327 = a[2u];
        phi_4105_ = (_e325 >= _e327);
    }
    let _e330 = phi_4105_;
    if _e330 {
        let _e332 = (*ray_1)[0u];
        return select(1i, 0i, (_e332 >= 0f));
    }
    let _e336 = a[1u];
    let _e338 = a[2u];
    if (_e336 >= _e338) {
        let _e341 = (*ray_1)[1u];
        return select(3i, 2i, (_e341 >= 0f));
    }
    let _e345 = (*ray_1)[2u];
    return select(5i, 4i, (_e345 >= 0f));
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

    let _e325 = (*d_1);
    param_32 = _e325;
    let _e326 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e326;
    let _e327 = face;
    if (_e327 < 2i) {
        let _e329 = face;
        if (_e329 == 0i) {
            let _e332 = (*d_1)[2u];
            local_5 = -(_e332);
        } else {
            let _e335 = (*d_1)[2u];
            local_5 = _e335;
        }
        let _e336 = local_5;
        let _e338 = (*d_1)[1u];
        let _e342 = (*d_1)[0u];
        st = (vec2<f32>(_e336, -(_e338)) / vec2(abs(_e342)));
    } else {
        let _e346 = face;
        if (_e346 < 4i) {
            let _e349 = (*d_1)[0u];
            let _e350 = face;
            if (_e350 == 2i) {
                let _e353 = (*d_1)[2u];
                local_6 = _e353;
            } else {
                let _e355 = (*d_1)[2u];
                local_6 = -(_e355);
            }
            let _e357 = local_6;
            let _e360 = (*d_1)[1u];
            st = (vec2<f32>(_e349, _e357) / vec2(abs(_e360)));
        } else {
            let _e364 = face;
            if (_e364 == 4i) {
                let _e367 = (*d_1)[0u];
                local_7 = _e367;
            } else {
                let _e369 = (*d_1)[0u];
                local_7 = -(_e369);
            }
            let _e371 = local_7;
            let _e373 = (*d_1)[1u];
            let _e377 = (*d_1)[2u];
            st = (vec2<f32>(_e371, -(_e373)) / vec2(abs(_e377)));
        }
    }
    let _e381 = face;
    let _e384 = st;
    param_33 = ((_e384 * 0.5f) + vec2(0.5f));
    let _e388 = (*pitch_1);
    param_34 = _e388;
    let _e389 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e381), 0f) + _e389);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e324 = unnamed_1.localLights[0i][2u];
    c_5 = _e324;
    let _e328 = unnamed_1.localLights[0i][3u];
    s = _e328;
    let _e329 = c_5;
    let _e331 = (*direction)[0u];
    let _e333 = s;
    let _e335 = (*direction)[2u];
    let _e339 = (*direction)[1u];
    let _e340 = s;
    let _e342 = (*direction)[0u];
    let _e344 = c_5;
    let _e346 = (*direction)[2u];
    param_35 = vec3<f32>(((_e329 * _e331) - (_e333 * _e335)), _e339, ((_e340 * _e342) + (_e344 * _e346)));
    let _e350 = (*pitch_2);
    param_36 = _e350;
    let _e351 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e351;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e318 = (*face_1);
    let _e319 = (*layer_2);
    let _e324 = (*grid);
    let _e326 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e318 + vec2<f32>(0f, (6f + (8f * _e319)))) / _e324), 0f);
    return _e326.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e322 = (*roughness_2);
    row = (_e322 * 5f);
    let _e324 = (*face_2);
    let _e325 = row;
    let _e327 = (*layer_3);
    lo_1 = (_e324 + vec2<f32>(0f, (floor(_e325) + (8f * _e327))));
    let _e332 = (*face_2);
    let _e333 = row;
    let _e335 = (*layer_3);
    hi_1 = (_e332 + vec2<f32>(0f, (ceil(_e333) + (8f * _e335))));
    let _e340 = lo_1;
    let _e341 = (*grid_1);
    let _e343 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e340 / _e341), 0f);
    let _e345 = hi_1;
    let _e346 = (*grid_1);
    let _e348 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e345 / _e346), 0f);
    let _e350 = row;
    return mix(_e343.xyz, _e348.xyz, vec3(fract(_e350)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e325 = (*i_1);
    let _e330 = unnamed_1.reflectionData[(4i + (2i * _e325))];
    center = _e330.xyz;
    let _e332 = (*i_1);
    let _e337 = unnamed_1.reflectionData[(5i + (2i * _e332))];
    extents = _e337.xyz;
    let _e339 = center;
    let _e340 = extents;
    let _e342 = (*p_2);
    low = ((_e339 - _e340) - _e342);
    let _e344 = center;
    let _e345 = extents;
    let _e347 = (*p_2);
    high = ((_e344 + _e345) - _e347);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e349 = axis;
        if (_e349 < 3i) {
            let _e351 = axis;
            let _e353 = (*r)[_e351];
            if (abs(_e353) >= 0.000001f) {
                let _e356 = t;
                let _e357 = axis;
                let _e359 = low[_e357];
                let _e360 = axis;
                let _e362 = (*r)[_e360];
                let _e364 = axis;
                let _e366 = high[_e364];
                let _e367 = axis;
                let _e369 = (*r)[_e367];
                t = min(_e356, max((_e359 / _e362), (_e366 / _e369)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e373 = axis;
            axis = (_e373 + 1i);
        }
    }
    let _e375 = t;
    if (_e375 < 100000000000000000000000000000f) {
        let _e377 = (*p_2);
        let _e378 = (*r);
        let _e379 = t;
        let _e383 = center;
        local_8 = ((_e377 + (_e378 * max(_e379, 0f))) - _e383);
    } else {
        let _e385 = (*r);
        local_8 = _e385;
    }
    let _e386 = local_8;
    return _e386;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e322 = (*i_2);
    let _e327 = unnamed_1.reflectionData[(4i + (2i * _e322))];
    shape = _e327;
    let _e328 = (*i_2);
    let _e333 = unnamed_1.reflectionData[(5i + (2i * _e328))];
    size_1 = _e333;
    let _e334 = size_1;
    let _e336 = (*p_3);
    let _e337 = shape;
    inside_2 = (_e334.xyz - abs((_e336 - _e337.xyz)));
    let _e343 = inside_2[0u];
    let _e345 = inside_2[1u];
    let _e347 = inside_2[2u];
    margin = min(_e343, min(_e345, _e347));
    let _e350 = margin;
    if (_e350 <= 0f) {
        return 0f;
    }
    let _e353 = shape[3u];
    if (_e353 > 0f) {
        let _e355 = margin;
        let _e357 = shape[3u];
        local_9 = min((_e355 / _e357), 1f);
    } else {
        local_9 = 1f;
    }
    let _e360 = local_9;
    return _e360;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e318 = (*d_2);
    a_1 = abs(_e318);
    let _e320 = (*d_2);
    let _e323 = a_1[0u];
    let _e325 = a_1[1u];
    let _e328 = a_1[2u];
    p_4 = (_e320.xy / vec2(((_e323 + _e325) + _e328)));
    let _e333 = (*d_2)[2u];
    if (_e333 < 0f) {
        let _e335 = p_4;
        let _e341 = p_4[0u];
        let _e345 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e335.yx)) * vec2<f32>(select(-1f, 1f, (_e341 >= 0f)), select(-1f, 1f, (_e345 >= 0f))));
    }
    let _e350 = p_4;
    return ((_e350 * 0.5f) + vec2(0.5f));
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

    let _e363 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e363.xyz);
    let _e367 = count_2[0u];
    if (_e367 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e371 = unnamed_1.bakedLight[2i];
    spacing = _e371.xyz;
    let _e373 = count_2;
    last_1 = vec3<f32>((_e373 - vec3(1i)));
    let _e377 = world_1;
    let _e380 = unnamed_1.bakedLight[1i];
    let _e383 = spacing;
    cell_1 = ((_e377 - _e380.xyz) / _e383);
    let _e385 = cell_1;
    let _e387 = cell_1;
    let _e388 = last_1;
    beyond_1 = max(max(-(_e385), (_e387 - _e388)), vec3<f32>(0f, 0f, 0f));
    let _e393 = beyond_1[0u];
    let _e395 = beyond_1[1u];
    let _e397 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e393, max(_e395, _e397)))), 1f);
    let _e403 = inside_3;
    if (_e403 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e406 = spacing[0u];
    let _e408 = spacing[1u];
    let _e410 = spacing[2u];
    nearest = min(_e406, min(_e408, _e410));
    let _e413 = world_1;
    let _e414 = (*n_5);
    let _e416 = (*v_2);
    let _e420 = nearest;
    from_ = (_e413 + ((((_e414 * 0.6f) + (_e416 * 0.4f)) * 0.25f) * _e420));
    let _e423 = cell_1;
    let _e425 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e423), vec3<f32>(0f, 0f, 0f), _e425));
    let _e428 = cell_1;
    let _e429 = low_1;
    part = clamp((_e428 - vec3<f32>(_e429)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e436 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e436) / 8i);
    let _e439 = (*n_5);
    across_1 = vec4<f32>(1f, _e439.x, _e439.y, _e439.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e444 = i_3;
        if (_e444 < 8i) {
            let _e446 = i_3;
            let _e448 = i_3;
            let _e452 = i_3;
            corner = vec3<i32>((_e446 & 1i), ((_e448 >> u32(1i)) & 1i), (_e452 >> u32(2i)));
            let _e456 = part;
            let _e459 = part;
            let _e460 = corner;
            share = mix((vec3(1f) - _e456), _e459, vec3<f32>(_e460));
            let _e464 = share[0u];
            let _e466 = share[1u];
            let _e469 = share[2u];
            weight = ((_e464 * _e466) * _e469);
            let _e471 = weight;
            if (_e471 < 0.0001f) {
                continue;
            }
            let _e473 = low_1;
            let _e474 = corner;
            let _e476 = count_2;
            at_3 = min((_e473 + _e474), (_e476 - vec3(1i)));
            let _e481 = at_3[2u];
            let _e483 = count_2[1u];
            let _e486 = at_3[1u];
            let _e489 = count_2[0u];
            let _e492 = at_3[0u];
            index_1 = ((((_e481 * _e483) + _e486) * _e489) + _e492);
            let _e494 = index_1;
            let _e495 = columns_1;
            x_2 = ((_e494 - (i32(floor((f32(_e494) / f32(_e495)))) * _e495)) * 8i);
            let _e507 = unnamed_1.bakedLight[1i][3u];
            let _e509 = index_1;
            let _e510 = columns_1;
            y_2 = (i32(_e507) + ((_e509 / _e510) * 9i));
            let _e516 = unnamed_1.bakedLight[1i];
            let _e518 = at_3;
            let _e520 = spacing;
            probe = (_e516.xyz + (vec3<f32>(_e518) * _e520));
            let _e523 = probe;
            let _e524 = world_1;
            param_37 = (_e523 - _e524);
            let _e526 = (*n_5);
            param_38 = _e526;
            let _e527 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e528 = (*n_5);
            facing = ((0.5f * dot(_e527, _e528)) + 0.5f);
            let _e532 = facing;
            let _e533 = facing;
            let _e536 = weight;
            weight = (_e536 * ((_e532 * _e533) + 0.05f));
            let _e538 = from_;
            let _e539 = probe;
            away_1 = (_e538 - _e539);
            let _e541 = away_1;
            range = length(_e541);
            let _e543 = x_2;
            let _e545 = y_2;
            let _e551 = away_1;
            param_39 = _e551;
            let _e552 = (*n_5);
            param_40 = _e552;
            let _e553 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e553;
            let _e554 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e543), f32((_e545 + 1i))) + vec2(1f)) + (_e554 * 6f));
            let _e559 = unnamed_1.bakedLight[0i];
            let _e561 = tile;
            let _e563 = textureDimensions(environmentMapTexture, 0i);
            let _e567 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e559.xy + _e561) / vec2<f32>(vec2<i32>(_e563))), 0f);
            moments = _e567.xy;
            let _e569 = range;
            let _e571 = moments[0u];
            if (_e569 > _e571) {
                let _e574 = moments[1u];
                let _e576 = moments[0u];
                let _e578 = moments[0u];
                variance = abs((_e574 - (_e576 * _e578)));
                let _e582 = range;
                let _e584 = moments[0u];
                past = (_e582 - _e584);
                let _e586 = variance;
                let _e587 = variance;
                let _e588 = past;
                let _e589 = past;
                seen = (_e586 / max((_e587 + (_e588 * _e589)), 0.00000001f));
                let _e594 = seen;
                let _e595 = seen;
                let _e597 = seen;
                let _e600 = weight;
                weight = (_e600 * max(((_e594 * _e595) * _e597), 0.0001f));
            }
            let _e602 = x_2;
            param_42 = (_e602 + 3i);
            let _e604 = y_2;
            param_43 = _e604;
            let _e605 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e605.x < 0.5f) {
                let _e608 = weight;
                weight = (_e608 * 0.001f);
            }
            let _e610 = weight;
            let _e611 = x_2;
            param_44 = _e611;
            let _e612 = y_2;
            param_45 = _e612;
            let _e613 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e614 = across_1;
            let _e616 = x_2;
            param_46 = (_e616 + 1i);
            let _e618 = y_2;
            param_47 = _e618;
            let _e619 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e620 = across_1;
            let _e622 = x_2;
            param_48 = (_e622 + 2i);
            let _e624 = y_2;
            param_49 = _e624;
            let _e625 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e626 = across_1;
            let _e631 = light_4;
            light_4 = (_e631 + (max(vec3<f32>(dot(_e613, _e614), dot(_e619, _e620), dot(_e625, _e626)), vec3<f32>(0f, 0f, 0f)) * _e610));
            let _e633 = weight;
            let _e634 = total;
            total = (_e634 + _e633);
            continue;
        } else {
            break;
        }
        continuing {
            let _e636 = i_3;
            i_3 = (_e636 + 1i);
        }
    }
    let _e638 = light_4;
    let _e639 = total;
    let _e642 = (_e638 / vec3(max(_e639, 0.000000000001f)));
    let _e643 = inside_3;
    return vec4<f32>(_e642.x, _e642.y, _e642.z, _e643);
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

    let _e329 = lightmapCoord_1[2u];
    chart = i32((_e329 + 0.5f));
    let _e335 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e335);
    let _e337 = chart;
    let _e338 = width;
    let _e349 = unnamed_1.bakedLight[2i][3u];
    let _e351 = chart;
    let _e352 = width;
    param_50 = (_e337 - (i32(floor((f32(_e337) / f32(_e338)))) * _e338));
    param_51 = (i32(_e349) + (_e351 / _e352));
    let _e355 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e355;
    let _e358 = unnamed_1.bakedLight[0i];
    let _e360 = place;
    let _e365 = lightmapCoord_1;
    let _e368 = place;
    at_4 = (((_e358.xy + _e360.xy) + vec2(0.5f)) + (clamp(_e365.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e368.zw - vec2(1f))));
    let _e374 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e374));
    let _e377 = at_4;
    let _e378 = size_2;
    let _e380 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e377 / _e378), 0f);
    light_5 = _e380.xyz;
    let _e382 = at_4;
    let _e386 = unnamed_1.bakedLight[0i][3u];
    let _e389 = size_2;
    let _e391 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e382 + vec2<f32>(0f, _e386)) / _e389), 0f);
    from_1 = _e391.xyz;
    let _e393 = from_1;
    let _e394 = surfaceNormal_1;
    param_52 = _e394;
    let _e395 = (*n_6);
    param_53 = _e395;
    let _e396 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e393, _e396), 0f));
    let _e400 = light_5;
    let _e401 = from_1;
    let _e402 = (*n_6);
    let _e405 = flatLight;
    return (_e400 * clamp(((1f + dot(_e401, _e402)) / _e405), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_7492_: bool;

    phi_7492_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e325 = unnamed_1.bakedLight[0i][2u];
        phi_7492_ = (_e325 < 0.5f);
    }
    let _e328 = phi_7492_;
    if _e328 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e331 = unnamed_1.skyLight[1i];
    let _e332 = _e331.xyz;
    let _e338 = lightmapCoord_1[2u];
    if (_e338 > -0.5f) {
        let _e340 = (*n_7);
        param_54 = _e340;
        let _e341 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e341.x, _e341.y, _e341.z, 1f);
    } else {
        let _e346 = (*n_7);
        param_55 = _e346;
        let _e347 = (*v_3);
        param_56 = _e347;
        let _e348 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e348;
    }
    let _e349 = local_10;
    return (vec4<f32>(_e332.x, _e332.y, _e332.z, 1f) * _e349);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6977_: bool;

    phi_6977_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e319 = unnamed_1.reflectionData[3i][0u];
        phi_6977_ = (_e319 < 0.5f);
    }
    let _e322 = phi_6977_;
    if _e322 {
        return 1f;
    }
    let _e323 = gl_FragCoord_1;
    let _e326 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e323.xy), 0i);
    return _e326.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e317 = (*ndc_1);
    uv_3 = ((_e317.xy * 0.5f) + vec2(0.5f));
    let _e323 = uv_3[1u];
    uv_3[1u] = (1f - _e323);
    let _e326 = uv_3;
    return _e326;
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
    var phi_6353_: bool;
    var phi_6360_: bool;
    var phi_6368_: bool;
    var phi_6375_: bool;
    var phi_6533_: bool;
    var phi_6554_: bool;

    let _e374 = unnamed_1.reflectionData[0i];
    settings = _e374;
    let _e377 = unnamed_1.reflectionData[1i];
    history = _e377;
    phi_6353_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e382 = unnamed_1.reflectionData[3i][1u];
        phi_6353_ = (_e382 < 0.5f);
    }
    let _e385 = phi_6353_;
    phi_6360_ = _e385;
    if !(_e385) {
        let _e388 = history[2u];
        phi_6360_ = (_e388 < 0.5f);
    }
    let _e391 = phi_6360_;
    phi_6368_ = _e391;
    if !(_e391) {
        let _e393 = (*roughness_3);
        let _e395 = history[0u];
        phi_6368_ = (_e393 >= _e395);
    }
    let _e398 = phi_6368_;
    phi_6375_ = _e398;
    if !(_e398) {
        let _e401 = settings[0u];
        phi_6375_ = (_e401 <= 0f);
    }
    let _e404 = phi_6375_;
    if _e404 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e405 = (*v_4);
    let _e407 = (*n_8);
    r_1 = reflect(-(_e405), _e407);
    let _e410 = history[0u];
    let _e413 = history[0u];
    let _e414 = (*roughness_3);
    let _e417 = r_1;
    let _e418 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e410), _e413, _e414)) * (1f - smoothstep(0.55f, 0.9f, dot(_e417, _e418))));
    let _e423 = fade;
    if (_e423 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e426 = settings[1u];
    reach_1 = _e426;
    let _e428 = settings[3u];
    thickness = _e428;
    let _e430 = settings[2u];
    steps = i32(_e430);
    let _e433 = unnamed.camera;
    let _e435 = world_1;
    eyeDistance = distance(_e433.xyz, _e435);
    let _e437 = world_1;
    let _e438 = (*n_8);
    let _e439 = eyeDistance;
    start = (_e437 + (_e438 * max(0.01f, (0.002f * _e439))));
    let _e446 = unnamed_1.reflectionMatrices[0i];
    let _e447 = start;
    origin = (_e446 * vec4<f32>(_e447.x, _e447.y, _e447.z, 1f));
    let _e455 = unnamed_1.reflectionMatrices[0i];
    let _e456 = r_1;
    along = (_e455 * vec4<f32>(_e456.x, _e456.y, _e456.z, 0f));
    let _e463 = history[1u];
    if (_e463 < 0f) {
        local_11 = 0f;
    } else {
        let _e465 = gl_FragCoord_1;
        let _e468 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e465.xy + vec2((5.588238f * _e468))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e476 = local_11;
    early = _e476;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e477 = k;
        if (_e477 <= 64i) {
            let _e479 = k;
            let _e480 = steps;
            if (_e479 > _e480) {
                break;
            }
            let _e482 = k;
            let _e484 = early;
            let _e486 = steps;
            f_1 = ((f32(_e482) - _e484) / f32(_e486));
            let _e489 = reach_1;
            let _e490 = f_1;
            let _e492 = f_1;
            t_1 = ((_e489 * _e490) * _e492);
            let _e494 = origin;
            let _e495 = along;
            let _e496 = t_1;
            clip = (_e494 + (_e495 * _e496));
            let _e500 = clip[3u];
            if (_e500 <= 0f) {
                break;
            }
            let _e502 = clip;
            let _e505 = clip[3u];
            ndc_2 = (_e502.xyz / vec3(_e505));
            let _e508 = ndc_2;
            let _e512 = any((abs(_e508.xy) > vec2<f32>(1f, 1f)));
            phi_6533_ = _e512;
            if !(_e512) {
                let _e515 = ndc_2[2u];
                phi_6533_ = (_e515 > 1f);
            }
            let _e518 = phi_6533_;
            if _e518 {
                break;
            }
            let _e519 = ndc_2;
            param_57 = _e519;
            let _e520 = historyUV_u0028_vf3_u003b((&param_57));
            let _e521 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e520, 0f);
            d_3 = _e521.x;
            let _e523 = d_3;
            let _e524 = (_e523 < 0.9999998f);
            phi_6554_ = _e524;
            if _e524 {
                let _e525 = d_3;
                let _e527 = ndc_2[2u];
                phi_6554_ = (_e525 < _e527);
            }
            let _e530 = phi_6554_;
            if _e530 {
                let _e533 = unnamed_1.reflectionMatrices[1i];
                let _e534 = ndc_2;
                let _e535 = _e534.xy;
                let _e536 = d_3;
                h_1 = (_e533 * vec4<f32>(_e535.x, _e535.y, _e536, 1f));
                let _e542 = unnamed.camera;
                let _e544 = start;
                let _e545 = r_1;
                let _e546 = t_1;
                let _e551 = unnamed.camera;
                let _e553 = h_1;
                let _e556 = h_1[3u];
                gap_1 = (distance(_e542.xyz, (_e544 + (_e545 * _e546))) - distance(_e551.xyz, (_e553.xyz / vec3(_e556))));
                let _e561 = gap_1;
                let _e562 = thickness;
                let _e563 = t_1;
                let _e564 = last_2;
                if (_e561 < (_e562 + (_e563 - _e564))) {
                    let _e568 = t_1;
                    found = _e568;
                    break;
                }
            }
            let _e569 = t_1;
            last_2 = _e569;
            continue;
        } else {
            break;
        }
        continuing {
            let _e570 = k;
            k = (_e570 + 1i);
        }
    }
    let _e572 = found;
    if (_e572 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e574 = last_2;
    lo_2 = _e574;
    let _e575 = found;
    hi_2 = _e575;
    k_1 = 0i;
    loop {
        let _e576 = k_1;
        if (_e576 < 6i) {
            let _e578 = lo_2;
            let _e579 = hi_2;
            mid = (0.5f * (_e578 + _e579));
            let _e582 = origin;
            let _e583 = along;
            let _e584 = mid;
            clip_1 = (_e582 + (_e583 * _e584));
            let _e587 = clip_1;
            let _e590 = clip_1[3u];
            ndc_3 = (_e587.xyz / vec3(_e590));
            let _e593 = ndc_3;
            param_58 = _e593;
            let _e594 = historyUV_u0028_vf3_u003b((&param_58));
            let _e595 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e594, 0f);
            d_4 = _e595.x;
            let _e597 = d_4;
            let _e599 = ndc_3[2u];
            if (_e597 < _e599) {
                let _e601 = mid;
                hi_2 = _e601;
            } else {
                let _e602 = mid;
                lo_2 = _e602;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e603 = k_1;
            k_1 = (_e603 + 1i);
        }
    }
    let _e605 = origin;
    let _e606 = along;
    let _e607 = hi_2;
    clip_2 = (_e605 + (_e606 * _e607));
    let _e610 = clip_2;
    let _e613 = clip_2[3u];
    ndc_4 = (_e610.xyz / vec3(_e613));
    let _e616 = ndc_4;
    param_59 = _e616;
    let _e617 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e617;
    let _e618 = uv_4;
    let _e619 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e618, 0f);
    d_5 = _e619.x;
    let _e621 = d_5;
    if (_e621 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e625 = unnamed_1.reflectionMatrices[1i];
    let _e626 = ndc_4;
    let _e627 = _e626.xy;
    let _e628 = d_5;
    h_2 = (_e625 * vec4<f32>(_e627.x, _e627.y, _e628, 1f));
    let _e633 = h_2;
    let _e636 = h_2[3u];
    hit_1 = (_e633.xyz / vec3(_e636));
    let _e641 = unnamed_1.reflectionMatrices[2i];
    let _e642 = hit_1;
    before = (_e641 * vec4<f32>(_e642.x, _e642.y, _e642.z, 1f));
    let _e649 = before[3u];
    if (_e649 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e651 = before;
    let _e654 = before[3u];
    previous = (_e651.xyz / vec3(_e654));
    let _e657 = previous;
    if any((abs(_e657.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e662 = previous;
    param_60 = _e662;
    let _e663 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e663;
    let _e664 = back;
    let _e665 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e664, 0f);
    pd = _e665.x;
    let _e667 = pd;
    if (_e667 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e671 = unnamed_1.reflectionMatrices[3i];
    let _e672 = previous;
    let _e673 = _e672.xy;
    let _e674 = pd;
    ph = (_e671 * vec4<f32>(_e673.x, _e673.y, _e674, 1f));
    let _e679 = thickness;
    let _e682 = unnamed.camera;
    let _e684 = hit_1;
    tolerance = max((0.5f * _e679), (0.02f * distance(_e682.xyz, _e684)));
    let _e688 = ph;
    let _e691 = ph[3u];
    let _e694 = hit_1;
    let _e696 = tolerance;
    if (distance((_e688.xyz / vec3(_e691)), _e694) > _e696) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e698 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e698));
    let _e701 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e701));
    let _e706 = back;
    let _e707 = size_3;
    let _e710 = limit_1;
    let _e712 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e706, (vec2(0.5f) / _e707), _e710), 0f);
    c_6 = _e712.xyz;
    let _e714 = (*roughness_3);
    let _e715 = (*roughness_3);
    let _e717 = hi_2;
    let _e720 = unnamed.camera;
    let _e722 = hit_1;
    spread = min((((_e714 * _e715) * _e717) / max(distance(_e720.xyz, _e722), 0.1f)), 0.05f);
    let _e727 = spread;
    let _e729 = size_3[1u];
    if ((_e727 * _e729) >= 1f) {
        let _e732 = spread;
        let _e734 = size_3[1u];
        let _e737 = size_3[0u];
        let _e739 = spread;
        o = vec2<f32>(((_e732 * _e734) / _e737), _e739);
        let _e741 = back;
        let _e742 = o;
        let _e744 = size_3;
        let _e747 = limit_1;
        let _e749 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e741 + _e742), (vec2(0.5f) / _e744), _e747), 0f);
        let _e751 = c_6;
        c_6 = (_e751 + _e749.xyz);
        let _e753 = back;
        let _e754 = o;
        let _e756 = size_3;
        let _e759 = limit_1;
        let _e761 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e753 - _e754), (vec2(0.5f) / _e756), _e759), 0f);
        let _e763 = c_6;
        c_6 = (_e763 + _e761.xyz);
        let _e765 = back;
        let _e767 = o[0u];
        let _e769 = o[1u];
        let _e773 = size_3;
        let _e776 = limit_1;
        let _e778 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e765 + vec2<f32>(_e767, -(_e769))), (vec2(0.5f) / _e773), _e776), 0f);
        let _e780 = c_6;
        c_6 = (_e780 + _e778.xyz);
        let _e782 = back;
        let _e784 = o[0u];
        let _e787 = o[1u];
        let _e790 = size_3;
        let _e793 = limit_1;
        let _e795 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e782 + vec2<f32>(-(_e784), _e787)), (vec2(0.5f) / _e790), _e793), 0f);
        let _e797 = c_6;
        c_6 = (_e797 + _e795.xyz);
        let _e799 = c_6;
        c_6 = (_e799 * 0.2f);
    }
    let _e802 = surfaceMode[1u];
    if (_e802 < 0.5f) {
        let _e804 = c_6;
        param_61 = _e804;
        let _e805 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e805;
    }
    let _e808 = unnamed.sun[3u];
    let _e810 = c_6;
    c_6 = (_e810 / vec3(max(_e808, 0.000001f)));
    let _e813 = uv_4;
    let _e814 = uv_4;
    let _e818 = back;
    let _e819 = back;
    edge_1 = min(min(_e813, (vec2(1f) - _e814)), min(_e818, (vec2(1f) - _e819)));
    let _e824 = fade;
    let _e826 = edge_1[0u];
    let _e828 = edge_1[1u];
    confidence = (_e824 * smoothstep(0f, 0.06f, min(_e826, _e828)));
    let _e832 = hi_2;
    let _e833 = reach_1;
    let _e837 = confidence;
    confidence = (_e837 * (1f - smoothstep(0.75f, 1f, (_e832 / _e833))));
    let _e839 = c_6;
    let _e840 = max(_e839, vec3<f32>(0f, 0f, 0f));
    let _e841 = confidence;
    let _e843 = settings[0u];
    return vec4<f32>(_e840.x, _e840.y, _e840.z, (_e841 * _e843));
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

    let _e385 = unnamed_1.localLights[0i][1u];
    intensity = _e385;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e386 = (*n_9);
    param_62 = _e386;
    let _e387 = (*v_5);
    param_63 = _e387;
    let _e388 = (*roughness_4);
    param_64 = _e388;
    let _e389 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e389;
    let _e390 = screenOcclusion_u0028_();
    let _e391 = (*ao_1);
    (*ao_1) = (_e391 * _e390);
    let _e393 = (*n_9);
    param_65 = _e393;
    let _e394 = (*v_5);
    param_66 = _e394;
    let _e395 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e395;
    let _e396 = intensity;
    if (_e396 < 0f) {
        let _e398 = baked;
        let _e401 = baked[3u];
        let _e404 = (*base_2);
        let _e406 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e398.xyz, vec3(_e401)) * _e404) * (1f - _e406));
        let _e410 = traced[3u];
        if (_e410 > 0f) {
            let _e412 = (*n_9);
            let _e413 = (*v_5);
            nv = clamp(dot(_e412, _e413), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e416 = (*roughness_4);
            let _e417 = c0_;
            let _e419 = c1_;
            q_1 = ((_e417 * _e416) + _e419);
            let _e422 = q_1[0u];
            let _e424 = q_1[0u];
            let _e426 = nv;
            let _e431 = q_1[0u];
            let _e434 = q_1[1u];
            a004_ = ((min((_e422 * _e424), exp2((-9.28f * _e426))) * _e431) + _e434);
            let _e436 = a004_;
            let _e438 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e436) + _e438.zw);
            let _e441 = traced;
            let _e444 = traced[3u];
            let _e446 = (*base_2);
            let _e447 = (*metallic_1);
            let _e451 = ab[0u];
            let _e454 = ab[1u];
            let _e458 = (*ao_1);
            (*reflection_1) = (((_e441.xyz * _e444) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e446, vec3(_e447)) * _e451) + vec3(_e454))) * _e458);
        }
        let _e460 = ambient;
        let _e461 = (*ao_1);
        let _e463 = (*reflection_1);
        return ((_e460 * _e461) + _e463);
    }
    let _e468 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e468, 1f);
    let _e470 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e470));
    let _e473 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e473).x) / 6f);
    let _e481 = unnamed_1.bakedLight[3i][3u];
    if (_e481 > 0f) {
        let _e486 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e486;
        let _e487 = textureDimensions(environmentMapTexture, 0i);
        let _e490 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e487)) / vec2(_e490));
    }
    let _e493 = (*v_5);
    let _e495 = (*n_9);
    r_2 = reflect(-(_e493), _e495);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e500 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e500);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e502 = i_4;
        if (_e502 < 4i) {
            let _e504 = i_4;
            let _e505 = probes;
            let _e507 = rest;
            if ((_e504 >= _e505) || (_e507 <= 0f)) {
                break;
            }
            let _e510 = i_4;
            param_67 = _e510;
            let _e511 = world_1;
            param_68 = _e511;
            let _e512 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e513 = rest;
            w = min(_e512, _e513);
            let _e515 = w;
            if (_e515 <= 0f) {
                continue;
            }
            let _e517 = w;
            let _e518 = i_4;
            let _e524 = unnamed_1.reflectionData[(5i + (2i * _e518))][3u];
            scale = (_e517 * _e524);
            let _e526 = scale;
            let _e527 = i_4;
            param_69 = _e527;
            let _e528 = world_1;
            param_70 = _e528;
            let _e529 = r_2;
            param_71 = _e529;
            let _e530 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e530;
            let _e531 = pitch_3;
            param_73 = _e531;
            let _e532 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e533 = i_4;
            param_74 = _e532;
            param_75 = f32((_e533 + 1i));
            let _e536 = (*roughness_4);
            param_76 = _e536;
            let _e537 = grid_2;
            param_77 = _e537;
            let _e538 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e540 = prefiltered;
            prefiltered = (_e540 + (_e538 * _e526));
            let _e542 = scale;
            let _e543 = (*n_9);
            param_78 = _e543;
            let _e544 = pitch_3;
            param_79 = _e544;
            let _e545 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e546 = i_4;
            param_80 = _e545;
            param_81 = f32((_e546 + 1i));
            let _e549 = grid_2;
            param_82 = _e549;
            let _e550 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e552 = irradianceOverPi;
            irradianceOverPi = (_e552 + (_e550 * _e542));
            let _e554 = w;
            let _e555 = rest;
            rest = (_e555 - _e554);
            continue;
        } else {
            break;
        }
        continuing {
            let _e557 = i_4;
            i_4 = (_e557 + 1i);
        }
    }
    let _e559 = rest;
    if (_e559 > 0f) {
        let _e561 = rest;
        let _e562 = intensity;
        let _e564 = r_2;
        param_83 = _e564;
        let _e565 = pitch_3;
        param_84 = _e565;
        let _e566 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e566;
        param_86 = 0f;
        let _e567 = (*roughness_4);
        param_87 = _e567;
        let _e568 = grid_2;
        param_88 = _e568;
        let _e569 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e571 = prefiltered;
        prefiltered = (_e571 + (_e569 * (_e561 * _e562)));
        let _e573 = rest;
        let _e574 = intensity;
        let _e576 = (*n_9);
        param_89 = _e576;
        let _e577 = pitch_3;
        param_90 = _e577;
        let _e578 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e578;
        param_92 = 0f;
        let _e579 = grid_2;
        param_93 = _e579;
        let _e580 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e582 = irradianceOverPi;
        irradianceOverPi = (_e582 + (_e580 * (_e573 * _e574)));
    }
    let _e585 = baked[3u];
    if (_e585 > 0f) {
        let _e587 = baked;
        let _e590 = irradianceOverPi;
        dark = min(1f, (dot(_e587.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e590, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e595 = dark;
        let _e597 = baked[3u];
        let _e599 = prefiltered;
        prefiltered = (_e599 * mix(1f, _e595, _e597));
        let _e601 = irradianceOverPi;
        let _e602 = baked;
        let _e605 = baked[3u];
        irradianceOverPi = mix(_e601, _e602.xyz, vec3(_e605));
    }
    let _e608 = prefiltered;
    let _e609 = traced;
    let _e612 = traced[3u];
    prefiltered = mix(_e608, _e609.xyz, vec3(_e612));
    let _e615 = (*n_9);
    let _e616 = (*v_5);
    let _e619 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e615, _e616), 0f, 1f), _e619);
    let _e621 = pitch_3;
    param_95 = _e621;
    let _e622 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e622;
    let _e623 = lut;
    let _e625 = grid_2;
    let _e627 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e623 + vec2<f32>(0f, 7f)) / _e625), 0f);
    ab_1 = _e627.xy;
    let _e629 = (*base_2);
    let _e630 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e629, vec3(_e630));
    let _e633 = f0_;
    let _e635 = ab_1[0u];
    let _e638 = ab_1[1u];
    f_2 = ((_e633 * _e635) + vec3(_e638));
    let _e641 = (*ao_1);
    let _e642 = prefiltered;
    let _e644 = f_2;
    (*reflection_1) = ((_e642 * _e641) * _e644);
    let _e646 = (*reflection_1);
    let _e647 = (*ao_1);
    let _e648 = irradianceOverPi;
    let _e650 = (*base_2);
    let _e652 = (*metallic_1);
    let _e655 = f_2;
    return (_e646 + ((((_e648 * _e647) * _e650) * (1f - _e652)) * (vec3(1f) - _e655)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e322 = (*areaShare);
    (*areaShare) = clamp(_e322, 0.000001f, 0.9999f);
    let _e324 = (*upright);
    let _e325 = (*upright);
    let _e327 = (*areaShare);
    if ((_e324 * _e325) > _e327) {
        let _e329 = (*upright);
        return max(_e329, 0f);
    }
    let _e331 = (*upright);
    let _e332 = (*upright);
    areaSlope = sqrt(max((1f - (_e331 * _e332)), 0.000001f));
    let _e337 = (*areaShare);
    areaCot = sqrt(((1f / _e337) - 1f));
    let _e341 = areaCot;
    let _e343 = (*upright);
    let _e345 = areaSlope;
    areaCut = clamp(((-(_e341) * _e343) / _e345), -1f, 1f);
    let _e348 = areaSlope;
    let _e349 = areaCut;
    let _e350 = areaCut;
    areaChord = (_e348 * sqrt((1f - (_e349 * _e350))));
    let _e355 = (*upright);
    let _e356 = areaCut;
    let _e359 = areaCot;
    let _e360 = areaChord;
    let _e363 = (*areaShare);
    let _e365 = areaChord;
    let _e366 = areaCot;
    areaSum = ((((_e355 * acos(_e356)) - (_e359 * _e360)) * _e363) + atan2(_e365, _e366));
    let _e369 = areaSum;
    let _e370 = (*areaShare);
    return max(0f, (_e369 / (3.1415927f * _e370)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_12: f32;

    let _e320 = (*a_2);
    let _e321 = (*b);
    areaPerp = cross(_e320, _e321);
    let _e323 = areaPerp;
    areaSine = length(_e323);
    let _e325 = areaPerp;
    let _e326 = areaSine;
    if (_e326 > 0.0001f) {
        let _e328 = areaSine;
        let _e329 = (*a_2);
        let _e330 = (*b);
        let _e333 = areaSine;
        local_12 = (atan2(_e328, dot(_e329, _e330)) / _e333);
    } else {
        local_12 = 1f;
    }
    let _e335 = local_12;
    return (_e325 * _e335);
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

    let _e332 = (*areaCenter);
    let _e333 = (*areaSide);
    let _e335 = (*areaRise);
    a_3 = normalize(((_e332 - _e333) - _e335));
    let _e338 = (*areaCenter);
    let _e339 = (*areaSide);
    let _e341 = (*areaRise);
    b_1 = normalize(((_e338 + _e339) - _e341));
    let _e344 = (*areaCenter);
    let _e345 = (*areaSide);
    let _e347 = (*areaRise);
    c_7 = normalize(((_e344 + _e345) + _e347));
    let _e350 = (*areaCenter);
    let _e351 = (*areaSide);
    let _e353 = (*areaRise);
    d_6 = normalize(((_e350 - _e351) + _e353));
    let _e356 = a_3;
    param_96 = _e356;
    let _e357 = b_1;
    param_97 = _e357;
    let _e358 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    let _e359 = b_1;
    param_98 = _e359;
    let _e360 = c_7;
    param_99 = _e360;
    let _e361 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    let _e363 = c_7;
    param_100 = _e363;
    let _e364 = d_6;
    param_101 = _e364;
    let _e365 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    let _e367 = d_6;
    param_102 = _e367;
    let _e368 = a_3;
    param_103 = _e368;
    let _e369 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    total_1 = ((((_e358 + _e361) + _e365) + _e369) * 0.5f);
    let _e372 = total_1;
    let _e373 = (*areaCenter);
    if (dot(_e372, _e373) < 0f) {
        let _e376 = total_1;
        local_13 = -(_e376);
    } else {
        let _e378 = total_1;
        local_13 = _e378;
    }
    let _e379 = local_13;
    return _e379;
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

    let _e368 = (*v_6);
    let _e370 = (*n_10);
    areaMirror = reflect(-(_e368), _e370);
    let _e372 = areaMirror;
    let _e373 = (*areaFacing);
    slant_1 = dot(_e372, _e373);
    let _e375 = (*areaCenter_1);
    let _e376 = (*areaFacing);
    areaAhead = dot(_e375, _e376);
    let _e378 = slant_1;
    if (_e378 < -0.0001f) {
        let _e380 = areaAhead;
        let _e381 = slant_1;
        local_14 = (_e380 / _e381);
    } else {
        let _e383 = (*areaCenter_1);
        local_14 = (10000f * length(_e383));
    }
    let _e386 = local_14;
    reach_2 = _e386;
    let _e387 = areaMirror;
    let _e388 = reach_2;
    let _e390 = (*areaCenter_1);
    areaPoint = ((_e387 * _e388) - _e390);
    let _e392 = (*areaCenter_1);
    let _e393 = (*areaSide_1);
    let _e394 = areaPoint;
    let _e395 = (*areaSide_1);
    let _e397 = (*areaSide_1);
    let _e398 = (*areaSide_1);
    let _e404 = (*areaRise_1);
    let _e405 = areaPoint;
    let _e406 = (*areaRise_1);
    let _e408 = (*areaRise_1);
    let _e409 = (*areaRise_1);
    nearest_1 = ((_e392 + (_e393 * clamp((dot(_e394, _e395) / dot(_e397, _e398)), -1f, 1f))) + (_e404 * clamp((dot(_e405, _e406) / dot(_e408, _e409)), -1f, 1f)));
    let _e415 = nearest_1;
    l = normalize(_e415);
    let _e417 = (*v_6);
    let _e418 = l;
    param_104 = (_e417 + _e418);
    let _e420 = (*n_10);
    param_105 = _e420;
    let _e421 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    h_3 = _e421;
    let _e422 = (*n_10);
    let _e423 = l;
    nl = clamp(dot(_e422, _e423), 0f, 1f);
    let _e426 = (*n_10);
    let _e427 = (*v_6);
    nv_1 = clamp(dot(_e426, _e427), 0f, 1f);
    let _e430 = (*n_10);
    let _e431 = h_3;
    nh = clamp(dot(_e430, _e431), 0f, 1f);
    let _e434 = (*v_6);
    let _e435 = h_3;
    vh = clamp(dot(_e434, _e435), 0f, 1f);
    let _e438 = (*roughness_5);
    let _e439 = (*roughness_5);
    let _e441 = (*roughness_5);
    let _e443 = (*roughness_5);
    a2_ = (((_e438 * _e439) * _e441) * _e443);
    let _e445 = nh;
    let _e446 = nh;
    let _e449 = a2_;
    let _e450 = nh;
    let _e452 = nh;
    f_3 = ((1f - (_e445 * _e446)) + ((_e449 * _e450) * _e452));
    let _e455 = nl;
    let _e456 = nv_1;
    let _e457 = nv_1;
    let _e459 = a2_;
    let _e462 = a2_;
    let _e466 = nv_1;
    let _e467 = nl;
    let _e468 = nl;
    let _e470 = a2_;
    let _e473 = a2_;
    smith = ((_e455 * sqrt((((_e456 * _e457) * (1f - _e459)) + _e462))) + (_e466 * sqrt((((_e467 * _e468) * (1f - _e470)) + _e473))));
    let _e478 = smith;
    if (_e478 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e480 = a2_;
    let _e481 = f_3;
    let _e483 = f_3;
    let _e486 = smith;
    let _e489 = nl;
    areaLobe = (((_e480 / ((3.1415927f * _e481) * _e483)) * (0.5f / _e486)) * _e489);
    let _e491 = areaLobe;
    let _e492 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e491 * _e492), 50f))));
    let _e498 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e498);
    let _e500 = areaRough;
    if (_e500 < 1f) {
        let _e502 = (*v_6);
        let _e503 = (*n_10);
        let _e506 = (*n_10)[0u];
        if (abs(_e506) < 0.9f) {
            let _e509 = (*n_10);
            local_15 = normalize(cross(_e509, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e512 = (*n_10);
            local_15 = normalize(cross(_e512, vec3<f32>(0f, 1f, 0f)));
        }
        param_106 = cross(_e502, _e503);
        let _e515 = local_15;
        param_107 = _e515;
        let _e516 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
        areaAcross = _e516;
        let _e517 = (*roughness_5);
        let _e519 = (*roughness_5);
        areaWide = ((2f * _e517) * _e519);
        let _e521 = areaWide;
        let _e522 = nv_1;
        areaNarrow = (_e521 * max(_e522, 0.05f));
        let _e525 = areaAcross;
        let _e526 = areaWide;
        let _e528 = (_e525 / vec3(_e526));
        let _e529 = areaAcross;
        let _e530 = areaMirror;
        let _e532 = areaNarrow;
        let _e534 = (cross(_e529, _e530) / vec3(_e532));
        let _e535 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e528.x, _e528.y, _e528.z), vec3<f32>(_e534.x, _e534.y, _e534.z), vec3<f32>(_e535.x, _e535.y, _e535.z)));
        let _e550 = areaSqueeze;
        let _e551 = (*areaCenter_1);
        let _e553 = areaSqueeze;
        let _e554 = (*areaSide_1);
        let _e556 = areaSqueeze;
        let _e557 = (*areaRise_1);
        param_108 = (_e550 * _e551);
        param_109 = (_e553 * _e554);
        param_110 = (_e556 * _e557);
        let _e559 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_108), (&param_109), (&param_110));
        areaGathered = _e559;
        let _e560 = areaGathered;
        areaShare_1 = length(_e560);
        let _e562 = areaSqueeze;
        let _e563 = l;
        areaToward = (_e562 * _e563);
        let _e565 = areaToward;
        let _e566 = areaToward;
        areaSpread = dot(_e565, _e566);
        let _e569 = areaToward[2u];
        let _e571 = areaWide;
        let _e573 = areaNarrow;
        let _e575 = areaSpread;
        let _e577 = areaSpread;
        areaDensity = (max(_e569, 0f) / ((((3.1415927f * _e571) * _e573) * _e575) * _e577));
        let _e580 = areaShare_1;
        if (_e580 > 0.000000001f) {
            let _e582 = areaShare_1;
            let _e585 = areaGathered[2u];
            let _e586 = areaShare_1;
            let _e588 = areaShare_1;
            param_111 = (_e585 / _e586);
            param_112 = (_e588 / 3.1415927f);
            let _e590 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
            let _e592 = areaLobe;
            let _e593 = areaDensity;
            local_16 = (((_e582 / 3.1415927f) * _e590) * min((_e592 / max(_e593, 0.000000001f)), 1.5f));
        } else {
            local_16 = 0f;
        }
        let _e598 = local_16;
        areaInLobe = _e598;
        let _e599 = areaInLobe;
        let _e600 = areaFilled;
        let _e601 = areaRough;
        areaFilled = mix(_e599, _e600, _e601);
    }
    let _e603 = vh;
    schlick = pow((1f - _e603), 5f);
    let _e606 = schlick;
    let _e610 = (*base_3);
    let _e611 = schlick;
    let _e614 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e606))), mix(_e610, vec3<f32>(1f, 1f, 1f), vec3(_e611)), vec3(_e614));
    let _e617 = areaFresnel;
    let _e618 = (*highlight);
    let _e619 = areaFilled;
    let _e622 = (*solidAngle);
    return (_e617 * (((_e618 * _e619) * 3.1415927f) / max(_e622, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_5: ptr<function, f32>) -> f32 {
    var k_2: i32;
    var before_1: f32;
    var local_17: f32;
    var local_18: f32;
    var smokeAfter: f32;
    var local_19: f32;

    let _e324 = (*at_5);
    (*at_5) = clamp(_e324, 0f, 8f);
    let _e326 = (*at_5);
    k_2 = min(i32(_e326), 7i);
    let _e329 = k_2;
    if (_e329 == 0i) {
        local_17 = 0f;
    } else {
        let _e331 = k_2;
        if (_e331 <= 4i) {
            let _e333 = k_2;
            let _e336 = (*smokeNear)[(_e333 - 1i)];
            local_18 = _e336;
        } else {
            let _e337 = k_2;
            let _e340 = (*smokeFar)[(_e337 - 5i)];
            local_18 = _e340;
        }
        let _e341 = local_18;
        local_17 = _e341;
    }
    let _e342 = local_17;
    before_1 = _e342;
    let _e343 = k_2;
    if (_e343 < 4i) {
        let _e345 = k_2;
        let _e347 = (*smokeNear)[_e345];
        local_19 = _e347;
    } else {
        let _e348 = k_2;
        let _e351 = (*smokeFar)[(_e348 - 4i)];
        local_19 = _e351;
    }
    let _e352 = local_19;
    smokeAfter = _e352;
    let _e353 = before_1;
    let _e354 = smokeAfter;
    let _e355 = (*at_5);
    let _e356 = k_2;
    return exp(-(mix(_e353, _e354, (_e355 - f32(_e356)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e316 = (*index_2);
    let _e318 = (*index_2);
    let _e322 = textureLoad(localLightDataTexture, vec2<i32>((_e316 & 255i), (_e318 >> u32(8i))), 0i);
    return _e322;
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
    var phi_2825_: bool;
    var phi_2844_: bool;

    let _e343 = unnamed_1.localLights[1i][3u];
    let _e345 = (*i_5);
    let _e349 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e343) + (3i * (_e345 - i32(_e349))));
    let _e354 = (*ray_2);
    let _e356 = smokeMore;
    param_113 = (_e356 + 1i);
    let _e358 = lightTexel_u0028_i1_u003b((&param_113));
    let _e361 = smokeMore;
    param_114 = (_e361 + 2i);
    let _e363 = lightTexel_u0028_i1_u003b((&param_114));
    at_6 = ((length(_e354) - _e358.w) * _e363.w);
    let _e366 = at_6;
    if (_e366 <= 0f) {
        return 1f;
    }
    let _e368 = (*ray_2);
    let _e370 = (*ray_2)[0u];
    let _e373 = (*ray_2)[1u];
    let _e377 = (*ray_2)[2u];
    o_1 = (_e368 / vec3(max(((abs(_e370) + abs(_e373)) + abs(_e377)), 0.000000001f)));
    let _e384 = o_1[2u];
    if (_e384 >= 0f) {
        let _e386 = o_1;
        local_20 = _e386.xy;
    } else {
        let _e388 = o_1;
        let _e394 = o_1[0u];
        let _e398 = o_1[1u];
        local_20 = ((vec2(1f) - abs(_e388.yx)) * vec2<f32>(select(-1f, 1f, (_e394 >= 0f)), select(-1f, 1f, (_e398 >= 0f))));
    }
    let _e403 = local_20;
    q_2 = _e403;
    let _e404 = q_2;
    uv_5 = ((((_e404 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e411 = uv_5;
    first_1 = floor(_e411);
    let _e413 = uv_5;
    let _e414 = first_1;
    f_4 = (_e413 - _e414);
    let _e419 = unnamed_1.smokeMap[3i][0u];
    let _e421 = (*smokeSlot);
    let _e434 = unnamed_1.smokeMap[3i][1u];
    let _e436 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e419) + (128i * (_e421 - (i32(floor((f32(_e421) / f32(2i)))) * 2i)))), (i32(_e434) + (64i * (_e436 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e441 = n_11;
        if (_e441 < 4i) {
            let _e443 = n_11;
            let _e445 = n_11;
            smokeStep = vec2<i32>((_e443 & 1i), (_e445 >> u32(1i)));
            let _e449 = first_1;
            let _e451 = smokeStep;
            texel_1 = (vec2<i32>(_e449) + _e451);
            let _e454 = smokeStep[0u];
            if (_e454 == 1i) {
                let _e457 = f_4[0u];
                local_21 = _e457;
            } else {
                let _e459 = f_4[0u];
                local_21 = (1f - _e459);
            }
            let _e461 = local_21;
            let _e463 = smokeStep[1u];
            if (_e463 == 1i) {
                let _e466 = f_4[1u];
                local_22 = _e466;
            } else {
                let _e468 = f_4[1u];
                local_22 = (1f - _e468);
            }
            let _e470 = local_22;
            share_1 = (_e461 * _e470);
            let _e473 = texel_1[0u];
            let _e474 = (_e473 < 0i);
            phi_2825_ = _e474;
            if !(_e474) {
                let _e477 = texel_1[0u];
                phi_2825_ = (_e477 > 63i);
            }
            let _e480 = phi_2825_;
            if _e480 {
                let _e482 = texel_1[0u];
                let _e485 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e482, 0i, 63i), (63i - _e485));
            }
            let _e489 = texel_1[1u];
            let _e490 = (_e489 < 0i);
            phi_2844_ = _e490;
            if !(_e490) {
                let _e493 = texel_1[1u];
                phi_2844_ = (_e493 > 63i);
            }
            let _e496 = phi_2844_;
            if _e496 {
                let _e498 = texel_1[0u];
                let _e501 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e498), clamp(_e501, 0i, 63i));
            }
            let _e504 = origin_1;
            let _e505 = texel_1;
            texel_1 = (_e504 + (clamp(_e505, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e509 = share_1;
            let _e510 = texel_1;
            let _e511 = textureLoad(localLightDataTexture, _e510, 0i);
            let _e513 = smokeNear_1;
            smokeNear_1 = (_e513 + (_e511 * _e509));
            let _e515 = share_1;
            let _e516 = texel_1;
            let _e518 = textureLoad(localLightDataTexture, (_e516 + vec2<i32>(1i, 0i)), 0i);
            let _e520 = smokeFar_1;
            smokeFar_1 = (_e520 + (_e518 * _e515));
            continue;
        } else {
            break;
        }
        continuing {
            let _e522 = n_11;
            n_11 = (_e522 + 1i);
        }
    }
    let _e524 = smokeNear_1;
    param_115 = _e524;
    let _e525 = smokeFar_1;
    param_116 = _e525;
    let _e526 = at_6;
    param_117 = _e526;
    let _e527 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_115), (&param_116), (&param_117));
    return _e527;
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_23: f32;

    let _e317 = (*gap_2);
    if (_e317 <= 0f) {
        local_23 = 1f;
    } else {
        let _e319 = (*gap_2);
        let _e321 = lightDepth;
        local_23 = exp((-(_e319) / max(_e321, 0.000001f)));
    }
    let _e325 = local_23;
    return _e325;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e315 = lightDepth;
    return (_e315 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_7: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;
    var param_121: i32;

    let _e324 = unnamed_1.localLights[0i][0u];
    let _e327 = (*tile_1);
    at_7 = ((4i * i32(_e324)) + (4i * _e327));
    let _e330 = at_7;
    param_118 = _e330;
    let _e331 = lightTexel_u0028_i1_u003b((&param_118));
    let _e332 = at_7;
    param_119 = (_e332 + 1i);
    let _e334 = lightTexel_u0028_i1_u003b((&param_119));
    let _e335 = at_7;
    param_120 = (_e335 + 2i);
    let _e337 = lightTexel_u0028_i1_u003b((&param_120));
    let _e338 = at_7;
    param_121 = (_e338 + 3i);
    let _e340 = lightTexel_u0028_i1_u003b((&param_121));
    return mat4x4<f32>(vec4<f32>(_e331.x, _e331.y, _e331.z, _e331.w), vec4<f32>(_e334.x, _e334.y, _e334.z, _e334.w), vec4<f32>(_e337.x, _e337.y, _e337.z, _e337.w), vec4<f32>(_e340.x, _e340.y, _e340.z, _e340.w));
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
    var phi_4311_: bool;
    var phi_4322_: bool;

    let _e364 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e364));
    let _e368 = size_4[0u];
    tile_2 = vec2((_e368 / 6f));
    let _e371 = (*setting);
    slot = (i32(_e371) - 1i);
    let _e375 = size_4[1u];
    let _e377 = tile_2[1u];
    rows = i32(((_e375 / _e377) + 0.5f));
    let _e381 = (*distanceToLight);
    let _e384 = tile_2[0u];
    footprint = ((2f * _e381) / _e384);
    let _e386 = (*shadowSpread);
    let _e387 = footprint;
    footprint = (_e387 * _e386);
    let _e389 = surfaceNormal_1;
    param_122 = _e389;
    param_123 = vec3<f32>(0f, 1f, 0f);
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_122), (&param_123));
    normal = _e390;
    let _e391 = normal;
    let _e392 = (*l_1);
    nl_1 = dot(_e391, _e392);
    let _e394 = nl_1;
    if (_e394 < 0f) {
        let _e396 = normal;
        normal = -(_e396);
    }
    let _e398 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e398 > 1f));
    let _e401 = world_1;
    let _e402 = shadowOffset;
    let _e404 = footprint;
    let _e405 = normal;
    let _e406 = nl_1;
    let _e407 = nl_1;
    let _e413 = towardLight;
    let _e414 = (*l_1);
    receiver = ((_e401 + _e402) + (((_e405 * sqrt(max(0f, (1f - (_e406 * _e407))))) + (_e414 * _e413)) * _e404));
    let _e419 = (*spot);
    if _e419 {
        local_24 = 0i;
    } else {
        let _e420 = receiver;
        let _e421 = (*position);
        param_124 = (_e420 - _e421);
        let _e423 = pointFace_u0028_vf3_u003b((&param_124));
        local_24 = _e423;
    }
    let _e424 = local_24;
    face_3 = _e424;
    let _e425 = slot;
    let _e426 = rows;
    let _e428 = face_3;
    let _e430 = slot;
    let _e431 = rows;
    cell_2 = vec2<i32>(((_e425 / _e426) + _e428), (_e430 - (i32(floor((f32(_e430) / f32(_e431)))) * _e431)));
    let _e441 = cell_2[1u];
    let _e444 = cell_2[0u];
    param_125 = ((6i * _e441) + _e444);
    let _e446 = localShadowMatrix_u0028_i1_u003b((&param_125));
    let _e447 = receiver;
    clip_3 = (_e446 * vec4<f32>(_e447.x, _e447.y, _e447.z, 1f));
    let _e454 = clip_3[3u];
    if (_e454 <= 0f) {
        return 1f;
    }
    let _e456 = clip_3;
    let _e459 = clip_3[3u];
    p_5 = (_e456.xyz / vec3(_e459));
    let _e463 = p_5[2u];
    let _e464 = (_e463 < 0f);
    phi_4311_ = _e464;
    if !(_e464) {
        let _e467 = p_5[2u];
        phi_4311_ = (_e467 > 1f);
    }
    let _e470 = phi_4311_;
    phi_4322_ = _e470;
    if !(_e470) {
        let _e472 = p_5;
        phi_4322_ = any((abs(_e472.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e478 = phi_4322_;
    if _e478 {
        return 1f;
    }
    let _e479 = p_5;
    uv_6 = ((_e479.xy * 0.5f) + vec2(0.5f));
    let _e485 = uv_6[1u];
    uv_6[1u] = (1f - _e485);
    let _e488 = uv_6;
    let _e489 = tile_2;
    texel_2 = ((_e488 * _e489) - vec2(0.5f));
    let _e493 = texel_2;
    first_2 = (floor(_e493) + vec2(0.5f));
    let _e497 = tile_2;
    let _e498 = cell_2;
    origin_2 = (_e497 * vec2<f32>(_e498));
    let _e501 = origin_2;
    let _e502 = first_2;
    let _e503 = tile_2;
    let _e508 = size_4;
    lo_3 = ((_e501 + clamp(_e502, vec2<f32>(0.5f, 0.5f), (_e503 - vec2(0.5f)))) / _e508);
    let _e510 = origin_2;
    let _e511 = first_2;
    let _e514 = tile_2;
    let _e519 = size_4;
    hi_3 = ((_e510 + clamp((_e511 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e514 - vec2(0.5f)))) / _e519);
    let _e521 = texel_2;
    f_5 = fract(_e521);
    let _e524 = p_5[2u];
    z = (_e524 - 0.0000005f);
    let _e526 = lo_3;
    let _e527 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e526, 0f);
    let _e530 = hi_3[0u];
    let _e532 = lo_3[1u];
    let _e534 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e530, _e532), 0f);
    let _e537 = lo_3[0u];
    let _e539 = hi_3[1u];
    let _e541 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e537, _e539), 0f);
    let _e543 = hi_3;
    let _e544 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e543, 0f);
    storedDepth = vec4<f32>(_e527.x, _e534.x, _e541.x, _e544.x);
    let _e547 = entersSurface_u0028_();
    lightEnters = _e547;
    let _e548 = lightEnters;
    if _e548 {
        let _e550 = cell_2[1u];
        let _e553 = cell_2[0u];
        param_126 = ((6i * _e550) + _e553);
        let _e555 = localShadowMatrix_u0028_i1_u003b((&param_126));
        m = _e555;
        let _e558 = m[0][2u];
        let _e561 = m[1][2u];
        let _e564 = m[2][2u];
        alongZ = vec3<f32>(_e558, _e561, _e564);
        let _e568 = m[0][3u];
        let _e571 = m[1][3u];
        let _e574 = m[2][3u];
        alongW = vec3<f32>(_e568, _e571, _e574);
        let _e576 = alongZ;
        let _e577 = alongW;
        let _e579 = alongW;
        let _e580 = alongW;
        slope = (dot(_e576, _e577) / dot(_e579, _e580));
        let _e585 = m[3][2u];
        let _e586 = slope;
        let _e589 = m[3][3u];
        start_1 = (_e585 - (_e586 * _e589));
        let _e593 = clip_3[3u];
        let _e594 = start_1;
        let _e595 = storedDepth;
        let _e596 = slope;
        gap_3 = (vec4(_e593) - (vec4(_e594) / min((_e595 - vec4(_e596)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e605 = gap_3[0u];
        param_127 = _e605;
        let _e606 = pastOccluder_u0028_f1_u003b((&param_127));
        a_4 = _e606;
        let _e608 = gap_3[1u];
        param_128 = _e608;
        let _e609 = pastOccluder_u0028_f1_u003b((&param_128));
        b_2 = _e609;
        let _e611 = gap_3[2u];
        param_129 = _e611;
        let _e612 = pastOccluder_u0028_f1_u003b((&param_129));
        c_8 = _e612;
        let _e614 = gap_3[3u];
        param_130 = _e614;
        let _e615 = pastOccluder_u0028_f1_u003b((&param_130));
        d_7 = _e615;
    } else {
        let _e616 = z;
        let _e618 = storedDepth[0u];
        a_4 = step(_e616, _e618);
        let _e620 = z;
        let _e622 = storedDepth[1u];
        b_2 = step(_e620, _e622);
        let _e624 = z;
        let _e626 = storedDepth[2u];
        c_8 = step(_e624, _e626);
        let _e628 = z;
        let _e630 = storedDepth[3u];
        d_7 = step(_e628, _e630);
    }
    let _e632 = a_4;
    let _e633 = b_2;
    let _e635 = f_5[0u];
    let _e637 = c_8;
    let _e638 = d_7;
    let _e640 = f_5[0u];
    let _e643 = f_5[1u];
    let _e645 = (*setting);
    return mix(mix(mix(_e632, _e633, _e635), mix(_e637, _e638, _e640), _e643), 1f, fract(_e645));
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

    let _e339 = (*v_7);
    let _e340 = (*l_2);
    param_131 = (_e339 + _e340);
    let _e342 = (*n_12);
    param_132 = _e342;
    let _e343 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    h_4 = _e343;
    let _e344 = (*n_12);
    let _e345 = (*l_2);
    nl_2 = clamp(dot(_e344, _e345), 0f, 1f);
    let _e348 = (*n_12);
    let _e349 = (*v_7);
    nv_2 = clamp(dot(_e348, _e349), 0f, 1f);
    let _e352 = (*n_12);
    let _e353 = h_4;
    nh_1 = clamp(dot(_e352, _e353), 0f, 1f);
    let _e356 = (*v_7);
    let _e357 = h_4;
    vh_1 = clamp(dot(_e356, _e357), 0f, 1f);
    let _e360 = (*roughness_6);
    let _e361 = (*roughness_6);
    alpha = (_e360 * _e361);
    let _e363 = alpha;
    let _e364 = alpha;
    a2_1 = (_e363 * _e364);
    let _e366 = nh_1;
    let _e367 = nh_1;
    let _e370 = a2_1;
    let _e371 = nh_1;
    let _e373 = nh_1;
    f_6 = ((1f - (_e366 * _e367)) + ((_e370 * _e371) * _e373));
    let _e376 = a2_1;
    let _e377 = f_6;
    let _e379 = f_6;
    distribution = (_e376 / ((3.1415927f * _e377) * _e379));
    let _e382 = nl_2;
    let _e383 = nv_2;
    let _e384 = nv_2;
    let _e386 = a2_1;
    let _e389 = a2_1;
    let _e393 = nv_2;
    let _e394 = nl_2;
    let _e395 = nl_2;
    let _e397 = a2_1;
    let _e400 = a2_1;
    smith_1 = ((_e382 * sqrt((((_e383 * _e384) * (1f - _e386)) + _e389))) + (_e393 * sqrt((((_e394 * _e395) * (1f - _e397)) + _e400))));
    let _e405 = smith_1;
    if (_e405 > 0f) {
        let _e407 = (*highlight_1);
        let _e408 = distribution;
        let _e410 = smith_1;
        local_25 = ((_e407 * _e408) * (0.5f / _e410));
    } else {
        local_25 = 0f;
    }
    let _e413 = local_25;
    specular = _e413;
    let _e414 = vh_1;
    schlick_1 = pow((1f - _e414), 5f);
    let _e417 = (*base_4);
    let _e420 = specular;
    let _e422 = schlick_1;
    dielectric = mix((_e417 / vec3(3.1415927f)), vec3(_e420), vec3((0.04f + (0.96f * _e422))));
    let _e427 = (*base_4);
    let _e428 = schlick_1;
    let _e431 = specular;
    metal = (mix(_e427, vec3<f32>(1f, 1f, 1f), vec3(_e428)) * _e431);
    let _e433 = nl_2;
    let _e435 = dielectric;
    let _e436 = metal;
    let _e437 = (*metallic_3);
    return (mix(_e435, _e436, vec3(_e437)) * (3.1415927f * _e433));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e319 = (*scatter)[0u];
    let _e321 = (*scatter)[1u];
    let _e323 = (*scatter)[2u];
    mostScatter = max(_e319, max(_e321, _e323));
    let _e326 = (*shadow_1);
    let _e329 = mostScatter;
    let _e330 = (*scatter);
    return pow(vec3(max(_e326, 0.00001f)), clamp((vec3(_e329) / max(_e330, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e337 = (*v_8);
    let _e338 = (*l_3);
    param_133 = (_e337 + _e338);
    let _e340 = (*n_13);
    param_134 = _e340;
    let _e341 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
    h_5 = _e341;
    let _e342 = (*n_13);
    let _e343 = (*l_3);
    let _e346 = (*smoothNormal);
    let _e347 = (*l_3);
    let _e350 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e342, _e343)), vec3(dot(_e346, _e347)), min((_e350 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e354 = facing_1;
    let _e355 = (*scatter_1);
    let _e357 = (*scatter_1);
    wrapLight = clamp(((_e354 + _e355) / (vec3(1f) + _e357)), vec3(0f), vec3(1f));
    let _e364 = wrapLight;
    let _e366 = (*scatter_1);
    let _e370 = (*scatter_1);
    let _e374 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e364, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e366)) * (vec3(2f) + _e370)) / (vec3(2f) + (_e374 * 2f)));
    let _e379 = (*v_8);
    let _e380 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e379, _e380), 0f, 1f)), 5f)));
    let _e387 = (*base_5);
    let _e388 = fresnel;
    let _e391 = wrapDiffuse;
    param_135 = vec3<f32>(0f, 0f, 0f);
    param_136 = 0f;
    let _e393 = (*roughness_7);
    param_137 = _e393;
    let _e394 = (*highlight_2);
    param_138 = _e394;
    let _e395 = (*n_13);
    param_139 = _e395;
    let _e396 = (*v_8);
    param_140 = _e396;
    let _e397 = (*l_3);
    param_141 = _e397;
    let _e398 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_135), (&param_136), (&param_137), (&param_138), (&param_139), (&param_140), (&param_141));
    return (((_e387 * (1f - _e388)) * _e391) + _e398);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e317 = (*width_1);
    let _e319 = (*offset);
    let _e321 = (*offset);
    let _e323 = (*width_1);
    let _e324 = (*width_1);
    return ((0.3989423f / _e317) * exp((((-0.5f * _e319) * _e321) / (_e323 * _e324))));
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

    let _e351 = (*t_2);
    let _e352 = (*l_4);
    sinL = clamp(dot(_e351, _e352), -1f, 1f);
    let _e355 = (*t_2);
    let _e356 = (*v_9);
    sinV = clamp(dot(_e355, _e356), -1f, 1f);
    let _e359 = sinV;
    let _e361 = sinL;
    cosD = cos((0.5f * abs((asin(_e359) - asin(_e361)))));
    let _e367 = (*l_4);
    let _e368 = sinL;
    let _e369 = (*t_2);
    lAcross = (_e367 - (_e369 * _e368));
    let _e372 = (*v_9);
    let _e373 = sinV;
    let _e374 = (*t_2);
    vAcross = (_e372 - (_e374 * _e373));
    let _e377 = lAcross;
    let _e378 = vAcross;
    let _e380 = lAcross;
    let _e381 = lAcross;
    let _e383 = vAcross;
    let _e384 = vAcross;
    cosPhi = (dot(_e377, _e378) * inverseSqrt(((dot(_e380, _e381) * dot(_e383, _e384)) + 0.000001f)));
    let _e390 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e390)), 0f, 1f));
    let _e395 = (*roughness_8);
    let _e396 = (*roughness_8);
    width_2 = max((_e395 * _e396), 0.03f);
    let _e401 = unnamed.drawFiber[1u];
    scaleLean = _e401;
    let _e402 = sinL;
    let _e403 = sinV;
    sinSum = (_e402 + _e403);
    let _e405 = (*v_9);
    let _e406 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e405, _e406))), 0f, 1f))), 5f);
    let _e414 = (*base_6);
    hairPigment = clamp(_e414, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e416 = (*highlight_3);
    let _e417 = sinSum;
    let _e418 = scaleLean;
    let _e421 = width_2;
    param_142 = _e421;
    param_143 = (_e417 + (2f * _e418));
    let _e422 = strandLobe_u0028_f1_u003b_f1_u003b((&param_142), (&param_143));
    let _e425 = cosHalf;
    let _e427 = grazeWeight;
    light_6 = vec3(((((_e416 * _e422) * 0.25f) * _e425) * (0.0465f + (0.9535f * _e427))));
    let _e432 = cosD;
    let _e434 = cosD;
    bentIndex = ((1.19f / _e432) + (0.36f * _e434));
    let _e437 = cosPhi;
    let _e440 = bentIndex;
    let _e443 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e437)) / _e440)) * _e443);
    let _e445 = cosD;
    let _e446 = h_6;
    let _e447 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e445 * sqrt(clamp((1f - (_e446 * _e447)), 0f, 1f)))), 5f))));
    let _e458 = hairPigment;
    let _e459 = h_6;
    let _e460 = h_6;
    let _e462 = bentIndex;
    let _e463 = bentIndex;
    let _e470 = cosD;
    passOnce = pow(_e458, vec3(((0.5f * sqrt(clamp((1f - ((_e459 * _e460) / (_e462 * _e463))), 0f, 1f))) / _e470)));
    let _e476 = unnamed.drawFiber[0u];
    let _e477 = width_2;
    let _e479 = sinSum;
    let _e480 = scaleLean;
    param_144 = (0.5f * _e477);
    param_145 = (_e479 - _e480);
    let _e482 = strandLobe_u0028_f1_u003b_f1_u003b((&param_144), (&param_145));
    let _e484 = cosPhi;
    let _e489 = passIn;
    let _e491 = passIn;
    let _e493 = passOnce;
    let _e495 = light_6;
    light_6 = (_e495 + (_e493 * ((((_e476 * _e482) * exp(((-3.65f * _e484) - 3.98f))) * _e489) * _e491)));
    let _e497 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e497)), 5f))));
    let _e504 = (*highlight_3);
    let _e505 = width_2;
    let _e507 = sinSum;
    let _e508 = scaleLean;
    param_146 = (2f * _e505);
    param_147 = (_e507 - (4f * _e508));
    let _e511 = strandLobe_u0028_f1_u003b_f1_u003b((&param_146), (&param_147));
    let _e513 = cosPhi;
    let _e518 = edge_2;
    let _e520 = edge_2;
    let _e522 = edge_2;
    let _e525 = hairPigment;
    let _e526 = cosD;
    let _e531 = light_6;
    light_6 = (_e531 + (pow(_e525, vec3((0.8f / _e526))) * (((((_e504 * _e511) * exp(((17f * _e513) - 16.78f))) * _e518) * _e520) * (1f - _e522))));
    let _e533 = vAcross;
    param_148 = _e533;
    let _e534 = (*v_9);
    param_149 = _e534;
    let _e535 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    facing_2 = _e535;
    let _e536 = facing_2;
    let _e537 = (*l_4);
    wrapLight_1 = clamp(((dot(_e536, _e537) + 1f) * 0.25f), 0f, 1f);
    let _e542 = hairPigment;
    pigmentLuma = max(dot(_e542, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e545 = hairPigment;
    let _e547 = wrapLight_1;
    let _e551 = hairPigment;
    let _e552 = pigmentLuma;
    let _e555 = (*shadow_2);
    let _e560 = light_6;
    light_6 = (_e560 + (((sqrt(_e545) * _e547) / vec3(3.1415927f)) * pow((_e551 / vec3(_e552)), vec3((1f - _e555)))));
    let _e562 = light_6;
    return (max(_e562, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var phi_1856_: bool;
    var phi_1988_: bool;
    var phi_1995_: bool;

    let _e348 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e348;
    let _e349 = reach_3;
    let _e351 = (NO_CONTACT_SHADOWS || (_e349 <= 0f));
    phi_1810_ = _e351;
    if !(_e351) {
        let _e353 = (*n_14);
        let _e354 = (*l_5);
        phi_1810_ = (dot(_e353, _e354) <= 0f);
    }
    let _e358 = phi_1810_;
    if _e358 {
        return 1f;
    }
    let _e359 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e359));
    let _e363 = unnamed_1.cameraViewProjection;
    let _e364 = (*p_6);
    origin_3 = (_e363 * vec4<f32>(_e364.x, _e364.y, _e364.z, 1f));
    let _e371 = unnamed_1.cameraViewProjection;
    let _e372 = (*l_5);
    let _e373 = reach_3;
    let _e374 = (_e372 * _e373);
    delta = (_e371 * vec4<f32>(_e374.x, _e374.y, _e374.z, 0f));
    let _e380 = origin_3;
    let _e381 = delta;
    end = (_e380 + _e381);
    let _e384 = origin_3[3u];
    let _e385 = (_e384 <= 0f);
    phi_1856_ = _e385;
    if !(_e385) {
        let _e388 = end[3u];
        phi_1856_ = (_e388 <= 0f);
    }
    let _e391 = phi_1856_;
    if _e391 {
        return 1f;
    }
    let _e392 = origin_3;
    let _e395 = origin_3[3u];
    screen = (_e392.xy / vec2(_e395));
    let _e398 = end;
    let _e401 = end[3u];
    let _e404 = screen;
    let _e406 = size_5;
    pixels = length((((_e398.xy / vec2(_e401)) - _e404) * (_e406 * 0.5f)));
    let _e410 = pixels;
    if (_e410 <= 1f) {
        return 1f;
    }
    let _e412 = pixels;
    weight_1 = smoothstep(1f, 4f, _e412);
    let _e414 = (*dpdx_);
    let _e415 = (*dpdy_);
    plane = cross(_e414, _e415);
    let _e417 = plane;
    let _e418 = plane;
    area = dot(_e417, _e418);
    let _e420 = area;
    if (_e420 > 0.00000000000000000001f) {
        let _e422 = plane;
        let _e423 = area;
        local_26 = (_e422 * inverseSqrt(_e423));
    } else {
        let _e426 = (*n_14);
        local_26 = _e426;
    }
    let _e427 = local_26;
    plane = _e427;
    let _e428 = plane;
    let _e429 = (*l_5);
    if (dot(_e428, _e429) < 0f) {
        let _e432 = plane;
        plane = -(_e432);
    }
    let _e434 = reach_3;
    let _e436 = (*dpdx_);
    let _e438 = (*dpdy_);
    clearance = max((0.01f * _e434), (0.1f * min(length(_e436), length(_e438))));
    let _e443 = origin_3;
    let _e445 = unnamed_1.cameraViewProjection;
    let _e446 = plane;
    let _e447 = reach_3;
    let _e449 = (_e446 * (0.02f * _e447));
    start_2 = (_e443 + (_e445 * vec4<f32>(_e449.x, _e449.y, _e449.z, 0f)));
    k_3 = 1i;
    loop {
        let _e456 = k_3;
        if (_e456 <= 8i) {
            let _e458 = k_3;
            t_3 = (f32(_e458) / 8f);
            let _e461 = start_2;
            let _e462 = delta;
            let _e463 = t_3;
            clip_4 = (_e461 + (_e462 * _e463));
            let _e467 = clip_4[3u];
            if (_e467 <= 0f) {
                break;
            }
            let _e469 = clip_4;
            let _e472 = clip_4[3u];
            ndc_5 = (_e469.xyz / vec3(_e472));
            let _e475 = ndc_5;
            let _e479 = any((abs(_e475.xy) > vec2<f32>(1f, 1f)));
            phi_1988_ = _e479;
            if !(_e479) {
                let _e482 = ndc_5[2u];
                phi_1988_ = (_e482 < 0f);
            }
            let _e485 = phi_1988_;
            phi_1995_ = _e485;
            if !(_e485) {
                let _e488 = ndc_5[2u];
                phi_1995_ = (_e488 > 1f);
            }
            let _e491 = phi_1995_;
            if _e491 {
                break;
            }
            let _e492 = ndc_5;
            let _e497 = size_5;
            let _e499 = size_5;
            let _e506 = size_5;
            uv_7 = ((floor(clamp((((_e492.xy * 0.5f) + vec2(0.5f)) * _e497), vec2<f32>(0f, 0f), (_e499 - vec2(1f)))) + vec2(0.5f)) / _e506);
            let _e508 = uv_7;
            center_1 = ((_e508 * 2f) - vec2(1f));
            let _e513 = uv_7[1u];
            uv_7[1u] = (1f - _e513);
            let _e516 = uv_7;
            let _e517 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e516, 0f);
            d_8 = _e517.x;
            let _e519 = d_8;
            let _e521 = ndc_5[2u];
            if (_e519 >= _e521) {
                continue;
            }
            let _e523 = uv_7;
            let _e524 = size_5;
            let _e526 = gl_FragCoord_1;
            offset_1 = ((_e523 * _e524) - _e526.xy);
            let _e530 = gl_FragCoord_1[2u];
            let _e531 = (*depthSlope);
            let _e532 = offset_1;
            expected = (_e530 + dot(_e531, _e532));
            let _e535 = d_8;
            let _e536 = expected;
            let _e540 = offset_1[0u];
            let _e544 = offset_1[1u];
            if (abs((_e535 - _e536)) <= (0.0000004f * ((1f + abs(_e540)) + abs(_e544)))) {
                continue;
            }
            let _e550 = unnamed_1.cameraInverse;
            let _e551 = center_1;
            let _e552 = d_8;
            hit_2 = (_e550 * vec4<f32>(_e551.x, _e551.y, _e552, 1f));
            let _e558 = hit_2[3u];
            let _e559 = hit_2;
            let _e562 = (_e559.xyz / vec3(_e558));
            hit_2[0u] = _e562.x;
            hit_2[1u] = _e562.y;
            hit_2[2u] = _e562.z;
            let _e569 = hit_2;
            let _e571 = (*p_6);
            let _e573 = plane;
            let _e575 = clearance;
            if (dot((_e569.xyz - _e571), _e573) <= _e575) {
                continue;
            }
            let _e577 = (*p_6);
            let _e578 = plane;
            let _e580 = (*l_5);
            let _e581 = t_3;
            let _e584 = reach_3;
            q_3 = (_e577 + (((_e578 * 0.02f) + (_e580 * _e581)) * _e584));
            let _e588 = unnamed.camera;
            let _e590 = q_3;
            let _e593 = unnamed.camera;
            let _e595 = hit_2;
            gap_4 = (distance(_e588.xyz, _e590) - distance(_e593.xyz, _e595.xyz));
            let _e599 = gap_4;
            let _e600 = reach_3;
            let _e603 = gap_4;
            let _e604 = reach_3;
            if ((_e599 > (0.01f * _e600)) && (_e603 < _e604)) {
                let _e607 = k_3;
                let _e611 = weight_1;
                return mix(1f, (f32((_e607 - 1i)) / 8f), _e611);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e613 = k_3;
            k_3 = (_e613 + 1i);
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

    let _e412 = (*i_6);
    let _e415 = unnamed_1.cascadeTexels[_e412];
    texel_3 = _e415;
    let _e418 = unnamed_1.cascadeView[3u];
    count_3 = _e418;
    let _e419 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e419).y);
    let _e425 = unnamed_1.cascadeSettings[1u];
    let _e426 = texel_3;
    let _e427 = size_6;
    let _e430 = size_6;
    radius = max((_e425 / (_e426 * _e427)), (1.5f / _e430));
    let _e433 = (*i_6);
    let _e436 = unnamed_1.cascadeMatrices[_e433];
    m_1 = _e436;
    let _e437 = m_1;
    let _e438 = (*p_7);
    let _e439 = (*n_15);
    let _e440 = texel_3;
    let _e443 = (_e438 + (_e439 * (1.4f * _e440)));
    c_9 = (_e437 * vec4<f32>(_e443.x, _e443.y, _e443.z, 1f));
    let _e449 = m_1;
    let _e450 = (*dpdx_1);
    ex = (_e449 * vec4<f32>(_e450.x, _e450.y, _e450.z, 0f)).xyz;
    let _e457 = m_1;
    let _e458 = (*dpdy_1);
    ey = (_e457 * vec4<f32>(_e458.x, _e458.y, _e458.z, 0f)).xyz;
    let _e465 = ex;
    ux = (_e465.xy * 0.5f);
    let _e468 = ey;
    uy = (_e468.xy * 0.5f);
    let _e471 = c_9;
    uv_8 = ((_e471.xy * 0.5f) + vec2(0.5f));
    let _e477 = uv_8[1u];
    uv_8[1u] = (1f - _e477);
    let _e481 = ux[1u];
    ux[1u] = -(_e481);
    let _e485 = uy[1u];
    uy[1u] = -(_e485);
    let _e489 = ux[0u];
    let _e491 = uy[1u];
    let _e494 = ux[1u];
    let _e496 = uy[0u];
    det = ((_e489 * _e491) - (_e494 * _e496));
    let _e499 = det;
    if (abs(_e499) > 0.00000000000001f) {
        let _e503 = ex[2u];
        let _e505 = uy[1u];
        let _e508 = ey[2u];
        let _e510 = ux[1u];
        let _e514 = ey[2u];
        let _e516 = ux[0u];
        let _e519 = ex[2u];
        let _e521 = uy[0u];
        let _e525 = det;
        local_27 = (vec2<f32>(((_e503 * _e505) - (_e508 * _e510)), ((_e514 * _e516) - (_e519 * _e521))) / vec2(_e525));
    } else {
        local_27 = vec2<f32>(0f, 0f);
    }
    let _e528 = local_27;
    slope_1 = _e528;
    let _e529 = radius;
    let _e531 = texel_3;
    let _e533 = size_6;
    let _e535 = (*i_6);
    let _e538 = unnamed_1.cascadeDepths[_e535];
    limit_2 = ((((4f * _e529) * _e531) * _e533) / _e538);
    let _e541 = c_9[2u];
    let _e542 = texel_3;
    let _e544 = (*i_6);
    let _e547 = unnamed_1.cascadeDepths[_e544];
    let _e550 = slope_1;
    let _e552 = size_6;
    let _e554 = limit_2;
    z_1 = ((_e541 - ((0.6f * _e542) / _e547)) - min((length(_e550) / _e552), _e554));
    let _e557 = size_6;
    lo_4 = vec2((0.5f / _e557));
    let _e560 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e560);
    v_10 = 0f;
    let _e562 = entersSurface_u0028_();
    lightEnters_1 = _e562;
    let _e563 = radius;
    offset_2 = (vec2<f32>(-0.326f, -0.406f) * _e563);
    let _e565 = uv_8;
    let _e566 = offset_2;
    let _e568 = lo_4;
    let _e569 = hi_4;
    q_4 = clamp((_e565 + _e566), _e568, _e569);
    let _e571 = z_1;
    let _e572 = slope_1;
    let _e573 = offset_2;
    let _e575 = limit_2;
    let _e577 = limit_2;
    plane_1 = (_e571 + clamp(dot(_e572, _e573), -(_e575), _e577));
    let _e580 = (*i_6);
    let _e583 = q_4[0u];
    let _e585 = count_3;
    let _e588 = q_4[1u];
    let _e590 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e580) + _e583) / _e585), _e588), 0f);
    d_9 = _e590.x;
    let _e592 = lightEnters_1;
    if _e592 {
        let _e593 = plane_1;
        let _e594 = d_9;
        let _e596 = (*i_6);
        let _e599 = unnamed_1.cascadeDepths[_e596];
        param_150 = ((_e593 - _e594) * _e599);
        let _e601 = pastOccluder_u0028_f1_u003b((&param_150));
        local_28 = _e601;
    } else {
        let _e602 = plane_1;
        let _e603 = d_9;
        local_28 = step(_e602, _e603);
    }
    let _e605 = local_28;
    let _e606 = v_10;
    v_10 = (_e606 + _e605);
    let _e608 = radius;
    offset_3 = (vec2<f32>(-0.84f, -0.074f) * _e608);
    let _e610 = uv_8;
    let _e611 = offset_3;
    let _e613 = lo_4;
    let _e614 = hi_4;
    q_5 = clamp((_e610 + _e611), _e613, _e614);
    let _e616 = z_1;
    let _e617 = slope_1;
    let _e618 = offset_3;
    let _e620 = limit_2;
    let _e622 = limit_2;
    plane_2 = (_e616 + clamp(dot(_e617, _e618), -(_e620), _e622));
    let _e625 = (*i_6);
    let _e628 = q_5[0u];
    let _e630 = count_3;
    let _e633 = q_5[1u];
    let _e635 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e625) + _e628) / _e630), _e633), 0f);
    d_10 = _e635.x;
    let _e637 = lightEnters_1;
    if _e637 {
        let _e638 = plane_2;
        let _e639 = d_10;
        let _e641 = (*i_6);
        let _e644 = unnamed_1.cascadeDepths[_e641];
        param_151 = ((_e638 - _e639) * _e644);
        let _e646 = pastOccluder_u0028_f1_u003b((&param_151));
        local_29 = _e646;
    } else {
        let _e647 = plane_2;
        let _e648 = d_10;
        local_29 = step(_e647, _e648);
    }
    let _e650 = local_29;
    let _e651 = v_10;
    v_10 = (_e651 + _e650);
    let _e653 = radius;
    offset_4 = (vec2<f32>(-0.696f, 0.457f) * _e653);
    let _e655 = uv_8;
    let _e656 = offset_4;
    let _e658 = lo_4;
    let _e659 = hi_4;
    q_6 = clamp((_e655 + _e656), _e658, _e659);
    let _e661 = z_1;
    let _e662 = slope_1;
    let _e663 = offset_4;
    let _e665 = limit_2;
    let _e667 = limit_2;
    plane_3 = (_e661 + clamp(dot(_e662, _e663), -(_e665), _e667));
    let _e670 = (*i_6);
    let _e673 = q_6[0u];
    let _e675 = count_3;
    let _e678 = q_6[1u];
    let _e680 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e670) + _e673) / _e675), _e678), 0f);
    d_11 = _e680.x;
    let _e682 = lightEnters_1;
    if _e682 {
        let _e683 = plane_3;
        let _e684 = d_11;
        let _e686 = (*i_6);
        let _e689 = unnamed_1.cascadeDepths[_e686];
        param_152 = ((_e683 - _e684) * _e689);
        let _e691 = pastOccluder_u0028_f1_u003b((&param_152));
        local_30 = _e691;
    } else {
        let _e692 = plane_3;
        let _e693 = d_11;
        local_30 = step(_e692, _e693);
    }
    let _e695 = local_30;
    let _e696 = v_10;
    v_10 = (_e696 + _e695);
    let _e698 = radius;
    offset_5 = (vec2<f32>(-0.203f, 0.621f) * _e698);
    let _e700 = uv_8;
    let _e701 = offset_5;
    let _e703 = lo_4;
    let _e704 = hi_4;
    q_7 = clamp((_e700 + _e701), _e703, _e704);
    let _e706 = z_1;
    let _e707 = slope_1;
    let _e708 = offset_5;
    let _e710 = limit_2;
    let _e712 = limit_2;
    plane_4 = (_e706 + clamp(dot(_e707, _e708), -(_e710), _e712));
    let _e715 = (*i_6);
    let _e718 = q_7[0u];
    let _e720 = count_3;
    let _e723 = q_7[1u];
    let _e725 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e715) + _e718) / _e720), _e723), 0f);
    d_12 = _e725.x;
    let _e727 = lightEnters_1;
    if _e727 {
        let _e728 = plane_4;
        let _e729 = d_12;
        let _e731 = (*i_6);
        let _e734 = unnamed_1.cascadeDepths[_e731];
        param_153 = ((_e728 - _e729) * _e734);
        let _e736 = pastOccluder_u0028_f1_u003b((&param_153));
        local_31 = _e736;
    } else {
        let _e737 = plane_4;
        let _e738 = d_12;
        local_31 = step(_e737, _e738);
    }
    let _e740 = local_31;
    let _e741 = v_10;
    v_10 = (_e741 + _e740);
    let _e743 = radius;
    offset_6 = (vec2<f32>(0.962f, -0.195f) * _e743);
    let _e745 = uv_8;
    let _e746 = offset_6;
    let _e748 = lo_4;
    let _e749 = hi_4;
    q_8 = clamp((_e745 + _e746), _e748, _e749);
    let _e751 = z_1;
    let _e752 = slope_1;
    let _e753 = offset_6;
    let _e755 = limit_2;
    let _e757 = limit_2;
    plane_5 = (_e751 + clamp(dot(_e752, _e753), -(_e755), _e757));
    let _e760 = (*i_6);
    let _e763 = q_8[0u];
    let _e765 = count_3;
    let _e768 = q_8[1u];
    let _e770 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e760) + _e763) / _e765), _e768), 0f);
    d_13 = _e770.x;
    let _e772 = lightEnters_1;
    if _e772 {
        let _e773 = plane_5;
        let _e774 = d_13;
        let _e776 = (*i_6);
        let _e779 = unnamed_1.cascadeDepths[_e776];
        param_154 = ((_e773 - _e774) * _e779);
        let _e781 = pastOccluder_u0028_f1_u003b((&param_154));
        local_32 = _e781;
    } else {
        let _e782 = plane_5;
        let _e783 = d_13;
        local_32 = step(_e782, _e783);
    }
    let _e785 = local_32;
    let _e786 = v_10;
    v_10 = (_e786 + _e785);
    let _e788 = radius;
    offset_7 = (vec2<f32>(0.473f, -0.48f) * _e788);
    let _e790 = uv_8;
    let _e791 = offset_7;
    let _e793 = lo_4;
    let _e794 = hi_4;
    q_9 = clamp((_e790 + _e791), _e793, _e794);
    let _e796 = z_1;
    let _e797 = slope_1;
    let _e798 = offset_7;
    let _e800 = limit_2;
    let _e802 = limit_2;
    plane_6 = (_e796 + clamp(dot(_e797, _e798), -(_e800), _e802));
    let _e805 = (*i_6);
    let _e808 = q_9[0u];
    let _e810 = count_3;
    let _e813 = q_9[1u];
    let _e815 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e805) + _e808) / _e810), _e813), 0f);
    d_14 = _e815.x;
    let _e817 = lightEnters_1;
    if _e817 {
        let _e818 = plane_6;
        let _e819 = d_14;
        let _e821 = (*i_6);
        let _e824 = unnamed_1.cascadeDepths[_e821];
        param_155 = ((_e818 - _e819) * _e824);
        let _e826 = pastOccluder_u0028_f1_u003b((&param_155));
        local_33 = _e826;
    } else {
        let _e827 = plane_6;
        let _e828 = d_14;
        local_33 = step(_e827, _e828);
    }
    let _e830 = local_33;
    let _e831 = v_10;
    v_10 = (_e831 + _e830);
    let _e833 = radius;
    offset_8 = (vec2<f32>(0.519f, 0.767f) * _e833);
    let _e835 = uv_8;
    let _e836 = offset_8;
    let _e838 = lo_4;
    let _e839 = hi_4;
    q_10 = clamp((_e835 + _e836), _e838, _e839);
    let _e841 = z_1;
    let _e842 = slope_1;
    let _e843 = offset_8;
    let _e845 = limit_2;
    let _e847 = limit_2;
    plane_7 = (_e841 + clamp(dot(_e842, _e843), -(_e845), _e847));
    let _e850 = (*i_6);
    let _e853 = q_10[0u];
    let _e855 = count_3;
    let _e858 = q_10[1u];
    let _e860 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e850) + _e853) / _e855), _e858), 0f);
    d_15 = _e860.x;
    let _e862 = lightEnters_1;
    if _e862 {
        let _e863 = plane_7;
        let _e864 = d_15;
        let _e866 = (*i_6);
        let _e869 = unnamed_1.cascadeDepths[_e866];
        param_156 = ((_e863 - _e864) * _e869);
        let _e871 = pastOccluder_u0028_f1_u003b((&param_156));
        local_34 = _e871;
    } else {
        let _e872 = plane_7;
        let _e873 = d_15;
        local_34 = step(_e872, _e873);
    }
    let _e875 = local_34;
    let _e876 = v_10;
    v_10 = (_e876 + _e875);
    let _e878 = radius;
    offset_9 = (vec2<f32>(0.185f, -0.893f) * _e878);
    let _e880 = uv_8;
    let _e881 = offset_9;
    let _e883 = lo_4;
    let _e884 = hi_4;
    q_11 = clamp((_e880 + _e881), _e883, _e884);
    let _e886 = z_1;
    let _e887 = slope_1;
    let _e888 = offset_9;
    let _e890 = limit_2;
    let _e892 = limit_2;
    plane_8 = (_e886 + clamp(dot(_e887, _e888), -(_e890), _e892));
    let _e895 = (*i_6);
    let _e898 = q_11[0u];
    let _e900 = count_3;
    let _e903 = q_11[1u];
    let _e905 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e895) + _e898) / _e900), _e903), 0f);
    d_16 = _e905.x;
    let _e907 = lightEnters_1;
    if _e907 {
        let _e908 = plane_8;
        let _e909 = d_16;
        let _e911 = (*i_6);
        let _e914 = unnamed_1.cascadeDepths[_e911];
        param_157 = ((_e908 - _e909) * _e914);
        let _e916 = pastOccluder_u0028_f1_u003b((&param_157));
        local_35 = _e916;
    } else {
        let _e917 = plane_8;
        let _e918 = d_16;
        local_35 = step(_e917, _e918);
    }
    let _e920 = local_35;
    let _e921 = v_10;
    v_10 = (_e921 + _e920);
    let _e923 = radius;
    offset_10 = (vec2<f32>(0.507f, 0.064f) * _e923);
    let _e925 = uv_8;
    let _e926 = offset_10;
    let _e928 = lo_4;
    let _e929 = hi_4;
    q_12 = clamp((_e925 + _e926), _e928, _e929);
    let _e931 = z_1;
    let _e932 = slope_1;
    let _e933 = offset_10;
    let _e935 = limit_2;
    let _e937 = limit_2;
    plane_9 = (_e931 + clamp(dot(_e932, _e933), -(_e935), _e937));
    let _e940 = (*i_6);
    let _e943 = q_12[0u];
    let _e945 = count_3;
    let _e948 = q_12[1u];
    let _e950 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e940) + _e943) / _e945), _e948), 0f);
    d_17 = _e950.x;
    let _e952 = lightEnters_1;
    if _e952 {
        let _e953 = plane_9;
        let _e954 = d_17;
        let _e956 = (*i_6);
        let _e959 = unnamed_1.cascadeDepths[_e956];
        param_158 = ((_e953 - _e954) * _e959);
        let _e961 = pastOccluder_u0028_f1_u003b((&param_158));
        local_36 = _e961;
    } else {
        let _e962 = plane_9;
        let _e963 = d_17;
        local_36 = step(_e962, _e963);
    }
    let _e965 = local_36;
    let _e966 = v_10;
    v_10 = (_e966 + _e965);
    let _e968 = radius;
    offset_11 = (vec2<f32>(0.896f, 0.412f) * _e968);
    let _e970 = uv_8;
    let _e971 = offset_11;
    let _e973 = lo_4;
    let _e974 = hi_4;
    q_13 = clamp((_e970 + _e971), _e973, _e974);
    let _e976 = z_1;
    let _e977 = slope_1;
    let _e978 = offset_11;
    let _e980 = limit_2;
    let _e982 = limit_2;
    plane_10 = (_e976 + clamp(dot(_e977, _e978), -(_e980), _e982));
    let _e985 = (*i_6);
    let _e988 = q_13[0u];
    let _e990 = count_3;
    let _e993 = q_13[1u];
    let _e995 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e985) + _e988) / _e990), _e993), 0f);
    d_18 = _e995.x;
    let _e997 = lightEnters_1;
    if _e997 {
        let _e998 = plane_10;
        let _e999 = d_18;
        let _e1001 = (*i_6);
        let _e1004 = unnamed_1.cascadeDepths[_e1001];
        param_159 = ((_e998 - _e999) * _e1004);
        let _e1006 = pastOccluder_u0028_f1_u003b((&param_159));
        local_37 = _e1006;
    } else {
        let _e1007 = plane_10;
        let _e1008 = d_18;
        local_37 = step(_e1007, _e1008);
    }
    let _e1010 = local_37;
    let _e1011 = v_10;
    v_10 = (_e1011 + _e1010);
    let _e1013 = radius;
    offset_12 = (vec2<f32>(-0.322f, -0.933f) * _e1013);
    let _e1015 = uv_8;
    let _e1016 = offset_12;
    let _e1018 = lo_4;
    let _e1019 = hi_4;
    q_14 = clamp((_e1015 + _e1016), _e1018, _e1019);
    let _e1021 = z_1;
    let _e1022 = slope_1;
    let _e1023 = offset_12;
    let _e1025 = limit_2;
    let _e1027 = limit_2;
    plane_11 = (_e1021 + clamp(dot(_e1022, _e1023), -(_e1025), _e1027));
    let _e1030 = (*i_6);
    let _e1033 = q_14[0u];
    let _e1035 = count_3;
    let _e1038 = q_14[1u];
    let _e1040 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1030) + _e1033) / _e1035), _e1038), 0f);
    d_19 = _e1040.x;
    let _e1042 = lightEnters_1;
    if _e1042 {
        let _e1043 = plane_11;
        let _e1044 = d_19;
        let _e1046 = (*i_6);
        let _e1049 = unnamed_1.cascadeDepths[_e1046];
        param_160 = ((_e1043 - _e1044) * _e1049);
        let _e1051 = pastOccluder_u0028_f1_u003b((&param_160));
        local_38 = _e1051;
    } else {
        let _e1052 = plane_11;
        let _e1053 = d_19;
        local_38 = step(_e1052, _e1053);
    }
    let _e1055 = local_38;
    let _e1056 = v_10;
    v_10 = (_e1056 + _e1055);
    let _e1058 = radius;
    offset_13 = (vec2<f32>(-0.792f, -0.598f) * _e1058);
    let _e1060 = uv_8;
    let _e1061 = offset_13;
    let _e1063 = lo_4;
    let _e1064 = hi_4;
    q_15 = clamp((_e1060 + _e1061), _e1063, _e1064);
    let _e1066 = z_1;
    let _e1067 = slope_1;
    let _e1068 = offset_13;
    let _e1070 = limit_2;
    let _e1072 = limit_2;
    plane_12 = (_e1066 + clamp(dot(_e1067, _e1068), -(_e1070), _e1072));
    let _e1075 = (*i_6);
    let _e1078 = q_15[0u];
    let _e1080 = count_3;
    let _e1083 = q_15[1u];
    let _e1085 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1075) + _e1078) / _e1080), _e1083), 0f);
    d_20 = _e1085.x;
    let _e1087 = lightEnters_1;
    if _e1087 {
        let _e1088 = plane_12;
        let _e1089 = d_20;
        let _e1091 = (*i_6);
        let _e1094 = unnamed_1.cascadeDepths[_e1091];
        param_161 = ((_e1088 - _e1089) * _e1094);
        let _e1096 = pastOccluder_u0028_f1_u003b((&param_161));
        local_39 = _e1096;
    } else {
        let _e1097 = plane_12;
        let _e1098 = d_20;
        local_39 = step(_e1097, _e1098);
    }
    let _e1100 = local_39;
    let _e1101 = v_10;
    v_10 = (_e1101 + _e1100);
    let _e1103 = v_10;
    return (_e1103 / 12f);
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

    let _e339 = (*p_8);
    let _e341 = unnamed.camera;
    let _e345 = unnamed_1.cascadeView;
    depth = dot((_e339 - _e341.xyz), _e345.xyz);
    let _e350 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e350);
    let _e354 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e354;
    i_7 = 0i;
    loop {
        let _e355 = i_7;
        if (_e355 < 4i) {
            let _e357 = i_7;
            let _e358 = count_4;
            if (_e357 >= _e358) {
                break;
            }
            let _e360 = i_7;
            let _e363 = unnamed_1.cascadeSplits[_e360];
            split = _e363;
            let _e364 = depth;
            let _e365 = split;
            if (_e364 <= _e365) {
                let _e367 = i_7;
                param_162 = _e367;
                let _e368 = (*p_8);
                param_163 = _e368;
                let _e369 = (*n_16);
                param_164 = _e369;
                let _e370 = (*dpdx_2);
                param_165 = _e370;
                let _e371 = (*dpdy_2);
                param_166 = _e371;
                let _e372 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
                v_11 = _e372;
                let _e373 = split;
                let _e374 = previous_1;
                let _e378 = unnamed_1.cascadeSettings[0u];
                band = ((_e373 - _e374) * _e378);
                let _e380 = band;
                if (_e380 > 0f) {
                    let _e382 = split;
                    let _e383 = band;
                    let _e385 = split;
                    let _e386 = depth;
                    local_40 = smoothstep((_e382 - _e383), _e385, _e386);
                } else {
                    local_40 = 0f;
                }
                let _e388 = local_40;
                f_7 = _e388;
                let _e389 = f_7;
                if (_e389 > 0f) {
                    let _e391 = v_11;
                    let _e392 = i_7;
                    let _e394 = count_4;
                    if ((_e392 + 1i) < _e394) {
                        let _e396 = i_7;
                        param_167 = (_e396 + 1i);
                        let _e398 = (*p_8);
                        param_168 = _e398;
                        let _e399 = (*n_16);
                        param_169 = _e399;
                        let _e400 = (*dpdx_2);
                        param_170 = _e400;
                        let _e401 = (*dpdy_2);
                        param_171 = _e401;
                        let _e402 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171));
                        local_41 = _e402;
                    } else {
                        local_41 = 1f;
                    }
                    let _e403 = local_41;
                    let _e404 = f_7;
                    v_11 = mix(_e391, _e403, _e404);
                }
                let _e406 = v_11;
                return _e406;
            }
            let _e407 = split;
            previous_1 = _e407;
            continue;
        } else {
            break;
        }
        continuing {
            let _e408 = i_7;
            i_7 = (_e408 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_9: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_21: f32;
    var local_42: f32;
    var param_172: f32;

    let _e321 = (*uv_9);
    let _e322 = textureSample(shadowMapTexture, shadowMapSampler, _e321);
    d_21 = _e322.x;
    let _e324 = entersSurface_u0028_();
    if _e324 {
        let _e325 = (*z_2);
        let _e326 = d_21;
        let _e328 = (*range_1);
        param_172 = ((_e325 - _e326) * _e328);
        let _e330 = pastOccluder_u0028_f1_u003b((&param_172));
        local_42 = _e330;
    } else {
        let _e331 = (*z_2);
        let _e332 = d_21;
        local_42 = step(_e331, _e332);
    }
    let _e334 = local_42;
    return _e334;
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

    let _e339 = (*p_9);
    let _e341 = (*p_9);
    edge_3 = min(_e339.xy, (vec2(1f) - _e341.xy));
    let _e347 = edge_3[0u];
    let _e349 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e347, _e349));
    let _e352 = fade_1;
    let _e353 = (_e352 == 0f);
    phi_662_ = _e353;
    if !(_e353) {
        let _e356 = (*p_9)[2u];
        phi_662_ = (_e356 < 0f);
    }
    let _e359 = phi_662_;
    phi_669_ = _e359;
    if !(_e359) {
        let _e362 = (*p_9)[2u];
        phi_669_ = (_e362 > 1f);
    }
    let _e365 = phi_669_;
    if _e365 {
        return 1f;
    }
    let _e366 = textureDimensions(shadowMapTexture, 0i);
    d_22 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e366)));
    let _e372 = (*p_9)[2u];
    z_3 = (_e372 - 0.00024f);
    range_2 = 0f;
    let _e377 = unnamed.drawLightProjection[0][2u];
    let _e381 = unnamed.drawLightProjection[1][2u];
    let _e385 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e377, _e381, _e385)), 0.000001f));
    let _e390 = z_3;
    param_173 = _e390;
    let _e391 = (*p_9);
    param_174 = _e391.xy;
    let _e393 = range_2;
    param_175 = _e393;
    let _e394 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_173), (&param_174), (&param_175));
    v_12 = _e394;
    let _e395 = d_22;
    a_5 = (_e395 * vec2<f32>(0.53f, 1.23f));
    let _e397 = d_22;
    b_3 = (_e397 * vec2<f32>(1.23f, -0.53f));
    let _e399 = (*p_9);
    let _e401 = a_5;
    let _e403 = z_3;
    param_176 = _e403;
    param_177 = (_e399.xy + _e401);
    let _e404 = range_2;
    param_178 = _e404;
    let _e405 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
    let _e406 = (*p_9);
    let _e408 = a_5;
    let _e410 = z_3;
    param_179 = _e410;
    param_180 = (_e406.xy - _e408);
    let _e411 = range_2;
    param_181 = _e411;
    let _e412 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_179), (&param_180), (&param_181));
    let _e414 = v_12;
    v_12 = (_e414 + (_e405 + _e412));
    let _e416 = (*p_9);
    let _e418 = b_3;
    let _e420 = z_3;
    param_182 = _e420;
    param_183 = (_e416.xy + _e418);
    let _e421 = range_2;
    param_184 = _e421;
    let _e422 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_182), (&param_183), (&param_184));
    let _e423 = (*p_9);
    let _e425 = b_3;
    let _e427 = z_3;
    param_185 = _e427;
    param_186 = (_e423.xy - _e425);
    let _e428 = range_2;
    param_187 = _e428;
    let _e429 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_185), (&param_186), (&param_187));
    let _e431 = v_12;
    v_12 = (_e431 + (_e422 + _e429));
    let _e433 = v_12;
    let _e435 = fade_1;
    return mix(1f, (_e433 * 0.2f), _e435);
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
    var phi_2541_: bool;
    var phi_2552_: bool;

    let _e336 = unnamed_1.smokeMap[3i][2u];
    if (_e336 < 0.5f) {
        return 1f;
    }
    let _e340 = unnamed_1.smokeMap[2i];
    let _e341 = (*p_10);
    at_8 = dot(_e340, vec4<f32>(_e341.x, _e341.y, _e341.z, 1f));
    let _e349 = unnamed_1.smokeMap[0i];
    let _e350 = (*p_10);
    let _e358 = unnamed_1.smokeMap[1i];
    let _e359 = (*p_10);
    uv_10 = vec2<f32>(dot(_e349, vec4<f32>(_e350.x, _e350.y, _e350.z, 1f)), dot(_e358, vec4<f32>(_e359.x, _e359.y, _e359.z, 1f)));
    let _e366 = at_8;
    let _e367 = (_e366 <= 0f);
    phi_2541_ = _e367;
    if !(_e367) {
        let _e369 = uv_10;
        phi_2541_ = any((_e369 < vec2<f32>(0f, 0f)));
    }
    let _e373 = phi_2541_;
    phi_2552_ = _e373;
    if !(_e373) {
        let _e375 = uv_10;
        let _e379 = unnamed_1.smokeMap[3i][1u];
        phi_2552_ = any((_e375 >= vec2((_e379 - 1f))));
    }
    let _e385 = phi_2552_;
    if _e385 {
        return 1f;
    }
    let _e386 = uv_10;
    a_6 = vec2<i32>(_e386);
    side_1 = vec2<i32>(2i, 1i);
    let _e391 = unnamed_1.smokeMap[3i][0u];
    let _e394 = a_6;
    let _e395 = side_1;
    corner_1 = (vec2<i32>(i32(_e391), 0i) + (_e394 * _e395));
    let _e398 = uv_10;
    let _e399 = a_6;
    f_8 = (_e398 - vec2<f32>(_e399));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_17 = 0i;
    loop {
        let _e402 = n_17;
        if (_e402 < 4i) {
            let _e404 = n_17;
            let _e406 = n_17;
            smokeStep_1 = vec2<i32>((_e404 & 1i), (_e406 >> u32(1i)));
            let _e410 = corner_1;
            let _e411 = smokeStep_1;
            let _e412 = side_1;
            texel_4 = (_e410 + (_e411 * _e412));
            let _e416 = smokeStep_1[0u];
            if (_e416 == 1i) {
                let _e419 = f_8[0u];
                local_43 = _e419;
            } else {
                let _e421 = f_8[0u];
                local_43 = (1f - _e421);
            }
            let _e423 = local_43;
            let _e425 = smokeStep_1[1u];
            if (_e425 == 1i) {
                let _e428 = f_8[1u];
                local_44 = _e428;
            } else {
                let _e430 = f_8[1u];
                local_44 = (1f - _e430);
            }
            let _e432 = local_44;
            share_2 = (_e423 * _e432);
            let _e434 = share_2;
            let _e435 = texel_4;
            let _e436 = textureLoad(localLightDataTexture, _e435, 0i);
            let _e438 = smokeNear_2;
            smokeNear_2 = (_e438 + (_e436 * _e434));
            let _e440 = share_2;
            let _e441 = texel_4;
            let _e443 = textureLoad(localLightDataTexture, (_e441 + vec2<i32>(1i, 0i)), 0i);
            let _e445 = smokeFar_2;
            smokeFar_2 = (_e445 + (_e443 * _e440));
            continue;
        } else {
            break;
        }
        continuing {
            let _e447 = n_17;
            n_17 = (_e447 + 1i);
        }
    }
    let _e449 = smokeNear_2;
    param_188 = _e449;
    let _e450 = smokeFar_2;
    param_189 = _e450;
    let _e451 = at_8;
    param_190 = _e451;
    let _e452 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_188), (&param_189), (&param_190));
    return _e452;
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
    var phi_2243_: bool;
    var phi_2250_: bool;
    var phi_2257_: bool;

    phi_2243_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e331 = (*layer_4)[1u];
        phi_2243_ = (_e331 <= 0f);
    }
    let _e334 = phi_2243_;
    phi_2250_ = _e334;
    if !(_e334) {
        let _e337 = (*map)[3u];
        phi_2250_ = (_e337 <= 0f);
    }
    let _e340 = phi_2250_;
    phi_2257_ = _e340;
    if !(_e340) {
        let _e343 = (*l_6)[1u];
        phi_2257_ = (_e343 <= 0.01f);
    }
    let _e346 = phi_2257_;
    if _e346 {
        return 1f;
    }
    let _e348 = (*p_11)[1u];
    let _e350 = (*layer_4)[0u];
    let _e353 = (*layer_4)[1u];
    h_7 = max(((_e348 - _e350) / _e353), 0f);
    let _e356 = h_7;
    if (_e356 >= 1f) {
        return 1f;
    }
    let _e358 = (*p_11);
    let _e360 = (*l_6);
    let _e363 = (*layer_4)[0u];
    let _e365 = (*p_11)[1u];
    let _e368 = (*l_6)[1u];
    let _e372 = (*layer_4);
    let _e376 = (*map)[0u];
    at_9 = ((((_e358.xz + (_e360.xz * ((_e363 - _e365) / _e368))) - _e372.zw) * _e376) - vec2(0.5f));
    let _e380 = at_9;
    side_2 = abs(((_e380 / vec2(127.5f)) - vec2(1f)));
    let _e387 = side_2[0u];
    let _e389 = side_2[1u];
    inside_4 = (1f - smoothstep(0.85f, 0.99f, max(_e387, _e389)));
    let _e394 = (*map)[2u];
    light_7 = _e394;
    let _e395 = inside_4;
    if (_e395 > 0f) {
        let _e397 = at_9;
        let _e400 = (*map)[1u];
        texel_5 = (vec2<i32>(_e397) + vec2<i32>(i32(_e400), 0i));
        let _e404 = at_9;
        f_9 = fract(_e404);
        let _e406 = texel_5;
        let _e407 = textureLoad(localLightDataTexture, _e406, 0i);
        let _e408 = texel_5;
        let _e410 = textureLoad(localLightDataTexture, (_e408 + vec2<i32>(1i, 0i)), 0i);
        let _e412 = f_9[0u];
        let _e415 = texel_5;
        let _e417 = textureLoad(localLightDataTexture, (_e415 + vec2<i32>(0i, 1i)), 0i);
        let _e418 = texel_5;
        let _e420 = textureLoad(localLightDataTexture, (_e418 + vec2<i32>(1i, 1i)), 0i);
        let _e422 = f_9[0u];
        let _e426 = f_9[1u];
        depth_1 = mix(mix(_e407, _e410, vec4(_e412)), mix(_e417, _e420, vec4(_e422)), vec4(_e426));
        let _e429 = h_7;
        part_1 = i32((4f * _e429));
        let _e432 = light_7;
        let _e433 = part_1;
        let _e435 = depth_1[_e433];
        let _e436 = part_1;
        if (_e436 < 3i) {
            let _e438 = part_1;
            let _e441 = depth_1[(_e438 + 1i)];
            local_45 = _e441;
        } else {
            local_45 = 0f;
        }
        let _e442 = local_45;
        let _e443 = h_7;
        let _e449 = inside_4;
        light_7 = mix(_e432, exp(-(mix(_e435, _e442, fract((4f * _e443))))), _e449);
    }
    let _e451 = light_7;
    let _e453 = (*map)[3u];
    return mix(1f, _e451, _e453);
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
    var phi_2934_: bool;

    let _e356 = unnamed.sun;
    param_191 = _e356.xyz;
    param_192 = vec3<f32>(0f, 0f, 0f);
    let _e358 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_191), (&param_192));
    l_7 = _e358;
    let _e359 = world_1;
    param_193 = _e359;
    let _e360 = l_7;
    param_194 = _e360;
    let _e362 = unnamed_1.cloudLayer;
    param_195 = _e362;
    let _e364 = unnamed_1.cloudMap;
    param_196 = _e364;
    let _e365 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_193), (&param_194), (&param_195), (&param_196));
    clouds = _e365;
    let _e366 = world_1;
    let _e367 = smokeBall;
    let _e371 = smokeBall[3u];
    let _e372 = l_7;
    param_197 = ((_e366 + _e367.xyz) + (_e372 * _e371));
    let _e375 = smokeSun_u0028_vf3_u003b((&param_197));
    let _e376 = clouds;
    clouds = (_e376 * _e375);
    phi_2934_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e381 = unnamed_1.cascadeView[3u];
        phi_2934_ = (_e381 < 0.5f);
    }
    let _e384 = phi_2934_;
    if _e384 {
        let _e385 = entersSurface_u0028_();
        if _e385 {
            let _e387 = unnamed.drawLightProjection;
            let _e388 = world_1;
            let _e389 = shadowOffset;
            let _e390 = (_e388 + _e389);
            param_198 = (((_e387 * vec4<f32>(_e390.x, _e390.y, _e390.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e399 = visibility_u0028_vf3_u003b((&param_198));
            let _e400 = clouds;
            return (_e399 * _e400);
        }
        let _e402 = (*through);
        if (_e402 > 0f) {
            let _e404 = shadowCoord_1;
            let _e406 = unnamed.drawLightProjection;
            let _e407 = l_7;
            let _e408 = (*through);
            let _e409 = (_e407 * _e408);
            param_199 = (_e404 + ((_e406 * vec4<f32>(_e409.x, _e409.y, _e409.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e418 = visibility_u0028_vf3_u003b((&param_199));
            let _e419 = clouds;
            return (_e418 * _e419);
        }
        let _e421 = shadowCoord_1;
        param_200 = _e421;
        let _e422 = visibility_u0028_vf3_u003b((&param_200));
        let _e423 = clouds;
        return (_e422 * _e423);
    }
    let _e425 = (*n_18);
    let _e426 = l_7;
    if (dot(_e425, _e426) < 0f) {
        let _e429 = (*n_18);
        local_46 = -(_e429);
    } else {
        let _e431 = (*n_18);
        local_46 = _e431;
    }
    let _e432 = local_46;
    b_4 = _e432;
    let _e433 = entersSurface_u0028_();
    lightEnters_2 = _e433;
    let _e434 = lightEnters_2;
    if _e434 {
        let _e435 = world_1;
        let _e436 = shadowOffset;
        param_201 = (_e435 + _e436);
        let _e438 = l_7;
        param_202 = _e438;
        let _e439 = (*dpdx_3);
        param_203 = _e439;
        let _e440 = (*dpdy_3);
        param_204 = _e440;
        let _e441 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_201), (&param_202), (&param_203), (&param_204));
        let _e442 = clouds;
        return (_e441 * _e442);
    }
    let _e444 = (*through);
    if (_e444 > 0f) {
        let _e446 = world_1;
        let _e447 = l_7;
        let _e448 = (*through);
        param_205 = (_e446 + (_e447 * _e448));
        let _e451 = b_4;
        param_206 = _e451;
        let _e452 = (*dpdx_3);
        param_207 = _e452;
        let _e453 = (*dpdy_3);
        param_208 = _e453;
        let _e454 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208));
        let _e455 = clouds;
        return (_e454 * _e455);
    }
    let _e457 = world_1;
    param_209 = _e457;
    let _e458 = b_4;
    param_210 = _e458;
    let _e459 = (*dpdx_3);
    param_211 = _e459;
    let _e460 = (*dpdy_3);
    param_212 = _e460;
    let _e461 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_209), (&param_210), (&param_211), (&param_212));
    mapped = _e461;
    let _e462 = mapped;
    if (_e462 > 0f) {
        let _e464 = mapped;
        let _e465 = world_1;
        param_213 = _e465;
        let _e466 = b_4;
        param_214 = _e466;
        let _e467 = l_7;
        param_215 = _e467;
        let _e468 = (*dpdx_3);
        param_216 = _e468;
        let _e469 = (*dpdy_3);
        param_217 = _e469;
        let _e470 = (*depthSlope_1);
        param_218 = _e470;
        let _e471 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218));
        let _e473 = clouds;
        local_47 = ((_e464 * _e471) * _e473);
    } else {
        local_47 = 0f;
    }
    let _e475 = local_47;
    return _e475;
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

    let _e337 = unnamed_1.snowTracks[0i][3u];
    side_3 = _e337;
    let _e338 = (*p_12);
    let _e343 = unnamed_1.snowTracks[0i][2u];
    at_10 = (_e338.xz / vec2(_e343));
    let _e346 = at_10;
    let _e349 = unnamed_1.snowTracks[0i];
    inside_5 = (_e346 - _e349.xy);
    let _e352 = inside_5;
    let _e353 = side_3;
    let _e354 = inside_5;
    border = min(_e352, (vec2(_e353) - _e354));
    let _e359 = border[0u];
    let _e361 = border[1u];
    if (min(_e359, _e361) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e364 = at_10;
    center_2 = floor(_e364);
    let _e366 = at_10;
    let _e367 = center_2;
    f_10 = (_e366 - _e367);
    let _e370 = f_10[0u];
    let _e374 = f_10[0u];
    let _e378 = f_10[0u];
    let _e381 = f_10[0u];
    let _e383 = f_10[0u];
    let _e387 = f_10[0u];
    let _e390 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e370)) * (1f - _e374)), ((0.5f + _e378) - (_e381 * _e383)), ((0.5f * _e387) * _e390));
    let _e394 = f_10[1u];
    let _e398 = f_10[1u];
    let _e402 = f_10[1u];
    let _e405 = f_10[1u];
    let _e407 = f_10[1u];
    let _e411 = f_10[1u];
    let _e414 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e394)) * (1f - _e398)), ((0.5f + _e402) - (_e405 * _e407)), ((0.5f * _e411) * _e414));
    let _e418 = f_10[0u];
    let _e421 = f_10[0u];
    let _e425 = f_10[0u];
    dx = vec3<f32>((_e418 - 1f), (1f - (2f * _e421)), _e425);
    let _e428 = f_10[1u];
    let _e431 = f_10[1u];
    let _e435 = f_10[1u];
    dz = vec3<f32>((_e428 - 1f), (1f - (2f * _e431)), _e435);
    let _e437 = center_2;
    first_3 = (vec2<i32>(_e437) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e441 = z_4;
        if (_e441 < 3i) {
            x_3 = 0i;
            loop {
                let _e443 = x_3;
                if (_e443 < 3i) {
                    let _e445 = first_3;
                    let _e446 = x_3;
                    let _e447 = z_4;
                    let _e450 = side_3;
                    texel_6 = ((_e445 + vec2<i32>(_e446, _e447)) & vec2((i32(_e450) - 1i)));
                    let _e458 = unnamed_1.snowTracks[1i][1u];
                    let _e461 = texel_6[0u];
                    let _e466 = texel_6[1u];
                    let _e468 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e458) + (_e461 >> u32(1i))), _e466), 0i);
                    pair = _e468;
                    let _e470 = texel_6[0u];
                    if ((_e470 & 1i) == 0i) {
                        let _e473 = pair;
                        local_48 = _e473.xy;
                    } else {
                        let _e475 = pair;
                        local_48 = _e475.zw;
                    }
                    let _e477 = local_48;
                    level = _e477;
                    let _e479 = level[1u];
                    let _e481 = (*p_12)[1u];
                    if (abs((_e479 - _e481)) > 0.6f) {
                        continue;
                    }
                    let _e486 = level[0u];
                    let _e490 = unnamed_1.snowTracks[1i][0u];
                    let _e493 = x_3;
                    let _e495 = dx[_e493];
                    let _e496 = z_4;
                    let _e498 = wz[_e496];
                    let _e500 = x_3;
                    let _e502 = wx[_e500];
                    let _e503 = z_4;
                    let _e505 = dz[_e503];
                    let _e507 = x_3;
                    let _e509 = wx[_e507];
                    let _e510 = z_4;
                    let _e512 = wz[_e510];
                    let _e516 = track;
                    track = (_e516 + (vec3<f32>((_e495 * _e498), (_e502 * _e505), (_e509 * _e512)) * max((_e486 - _e490), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e518 = x_3;
                    x_3 = (_e518 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e520 = z_4;
            z_4 = (_e520 + 1i);
        }
    }
    let _e525 = unnamed_1.snowTracks[0i][2u];
    let _e526 = track;
    let _e529 = (_e526.xy / vec2(_e525));
    track[0u] = _e529.x;
    track[1u] = _e529.y;
    let _e534 = track;
    let _e535 = side_3;
    let _e538 = border[0u];
    let _e540 = border[1u];
    return (_e534 * smoothstep(2f, (0.1f * _e535), min(_e538, _e540)));
}

fn hash21_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e317 = (*p_13);
    a_7 = fract((_e317.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e321 = a_7;
    let _e322 = a_7;
    let _e327 = a_7;
    a_7 = (_e327 + vec3(dot(_e321, (_e322.yzx + vec3(33.33f)))));
    let _e331 = a_7[0u];
    let _e333 = a_7[1u];
    let _e336 = a_7[2u];
    return fract(((_e331 + _e333) * _e336));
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
        let _e331 = layer_5;
        if (_e331 < 2i) {
            let _e333 = (*xz);
            let _e335 = layer_5;
            let _e338 = layer_5;
            p_14 = ((_e333 * 3.1f) + vec2<f32>((f32(_e335) * 17.3f), (f32(_e338) * 7.9f)));
            let _e343 = p_14;
            cell_3 = floor(_e343);
            let _e345 = cell_3;
            let _e346 = layer_5;
            param_219 = (_e345 + vec2((f32(_e346) * 31f)));
            let _e351 = hash21_u0028_vf2_u003b((&param_219));
            seed = _e351;
            let _e352 = cell_3;
            let _e355 = seed;
            let _e356 = cell_3;
            param_220 = (_e356 + vec2(5.7f));
            let _e359 = hash21_u0028_vf2_u003b((&param_220));
            center_3 = ((_e352 + vec2(0.25f)) + (vec2<f32>(_e355, _e359) * 0.5f));
            let _e363 = (*time);
            let _e365 = seed;
            age = fract(((_e363 * 1.1f) + (_e365 * 7.3f)));
            let _e369 = p_14;
            let _e370 = center_3;
            d_23 = (_e369 - _e370);
            let _e372 = d_23;
            r_3 = length(_e372);
            let _e374 = r_3;
            let _e375 = age;
            ring = (_e374 - (_e375 * 0.45f));
            let _e378 = ring;
            let _e381 = ring;
            let _e383 = ring;
            let _e388 = age;
            wave = ((sin((_e378 * 42f)) * exp(((-(_e381) * _e383) * 160f))) * (1f - _e388));
            let _e391 = r_3;
            if (_e391 > 0.0001f) {
                let _e393 = d_23;
                let _e394 = r_3;
                let _e397 = wave;
                local_49 = ((_e393 / vec2(_e394)) * _e397);
            } else {
                local_49 = vec2<f32>(0f, 0f);
            }
            let _e399 = local_49;
            let _e400 = slope_2;
            slope_2 = (_e400 + _e399);
            continue;
        } else {
            break;
        }
        continuing {
            let _e402 = layer_5;
            layer_5 = (_e402 + 1i);
        }
    }
    let _e404 = slope_2;
    return (_e404 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_15: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_11: vec2<f32>;
    var param_221: vec2<f32>;
    var param_222: vec2<f32>;
    var param_223: vec2<f32>;
    var param_224: vec2<f32>;

    let _e322 = (*p_15);
    q_16 = floor(_e322);
    let _e324 = (*p_15);
    f_11 = fract(_e324);
    let _e326 = f_11;
    let _e327 = f_11;
    let _e329 = f_11;
    f_11 = ((_e326 * _e327) * (vec2(3f) - (_e329 * 2f)));
    let _e334 = q_16;
    param_221 = _e334;
    let _e335 = hash21_u0028_vf2_u003b((&param_221));
    let _e336 = q_16;
    param_222 = (_e336 + vec2<f32>(1f, 0f));
    let _e338 = hash21_u0028_vf2_u003b((&param_222));
    let _e340 = f_11[0u];
    let _e342 = q_16;
    param_223 = (_e342 + vec2<f32>(0f, 1f));
    let _e344 = hash21_u0028_vf2_u003b((&param_223));
    let _e345 = q_16;
    param_224 = (_e345 + vec2<f32>(1f, 1f));
    let _e347 = hash21_u0028_vf2_u003b((&param_224));
    let _e349 = f_11[0u];
    let _e352 = f_11[1u];
    return mix(mix(_e335, _e338, _e340), mix(_e344, _e347, _e349), _e352);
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

    let _e353 = world_1;
    param_225 = _e353;
    let _e354 = shelterCover_u0028_vf3_u003b((&param_225));
    boxes = _e354;
    let _e355 = boxes;
    let _e356 = world_1;
    param_226 = _e356;
    let _e357 = (*geometric);
    param_227 = _e357;
    param_228 = 0i;
    let _e358 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_226), (&param_227), (&param_228));
    cover_2 = max(_e355, _e358);
    let _e363 = unnamed_1.weatherData[0i][0u];
    let _e367 = unnamed_1.weatherData[1i][0u];
    let _e368 = cover_2;
    wet = mix(_e363, _e367, _e368);
    snow = 0f;
    let _e373 = unnamed_1.weatherData[0i][2u];
    let _e377 = unnamed_1.weatherData[1i][1u];
    if ((_e373 + _e377) > 0f) {
        let _e383 = unnamed_1.weatherData[0i][2u];
        let _e387 = unnamed_1.weatherData[1i][1u];
        let _e388 = boxes;
        let _e389 = world_1;
        param_229 = _e389;
        let _e390 = (*geometric);
        param_230 = _e390;
        param_231 = 1i;
        let _e391 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_229), (&param_230), (&param_231));
        snow = mix(_e383, _e387, max(_e388, _e391));
    }
    let _e397 = unnamed_1.weatherData[0i][1u];
    let _e398 = cover_2;
    puddles = (_e397 * (1f - _e398));
    let _e404 = unnamed_1.weatherData[20i][3u];
    let _e405 = cover_2;
    rings = (_e404 * (1f - _e405));
    let _e409 = (*geometric)[1u];
    up = clamp(_e409, 0f, 1f);
    let _e411 = world_1;
    let _e416 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e411.xz / vec2(max(_e416, 0.001f)));
    let _e420 = xz_1;
    param_232 = _e420;
    let _e421 = noise2_u0028_vf2_u003b((&param_232));
    let _e423 = xz_1;
    param_233 = ((_e423 * 2.7f) + vec2(3.1f));
    let _e427 = noise2_u0028_vf2_u003b((&param_233));
    let _e430 = xz_1;
    param_234 = ((_e430 * 7.3f) + vec2(1.7f));
    let _e434 = noise2_u0028_vf2_u003b((&param_234));
    pattern = (((0.62f * _e421) + (0.26f * _e427)) + (0.12f * _e434));
    let _e437 = wet;
    if (_e437 > 0f) {
        let _e439 = wet;
        let _e440 = up;
        let _e444 = pattern;
        w_1 = ((_e439 * (0.45f + (0.55f * _e440))) * (0.85f + (0.3f * _e444)));
        let _e448 = w_1;
        w_1 = clamp(_e448, 0f, 1f);
        let _e450 = w_1;
        let _e452 = (*metallic_4);
        let _e456 = (*base_7);
        (*base_7) = (_e456 * (1f - ((0.5f * _e450) * (1f - _e452))));
        let _e458 = (*roughness_9);
        let _e459 = (*roughness_9);
        let _e461 = w_1;
        (*roughness_9) = mix(_e458, min(_e459, 0.12f), _e461);
    }
    let _e463 = puddles;
    let _e465 = up;
    if ((_e463 > 0f) && (_e465 > 0.9f)) {
        let _e468 = puddles;
        let _e471 = puddles;
        let _e474 = pattern;
        let _e477 = up;
        water = (smoothstep(((1f - _e468) - 0.04f), ((1f - _e471) + 0.04f), (1f - _e474)) * smoothstep(0.9f, 0.97f, _e477));
        let _e480 = water;
        let _e482 = (*metallic_4);
        let _e486 = (*base_7);
        (*base_7) = (_e486 * (1f - ((0.35f * _e480) * (1f - _e482))));
        let _e488 = (*metallic_4);
        let _e489 = water;
        (*metallic_4) = mix(_e488, 0f, _e489);
        let _e491 = (*roughness_9);
        let _e492 = water;
        (*roughness_9) = mix(_e491, 0.02f, _e492);
        let _e494 = (*ao_2);
        let _e495 = water;
        (*ao_2) = mix(_e494, 1f, _e495);
        let _e497 = rings;
        if (_e497 > 0f) {
            let _e499 = rings;
            let _e500 = world_1;
            param_235 = _e500.xz;
            let _e504 = unnamed.camera[3u];
            param_236 = _e504;
            let _e505 = ripples_u0028_vf2_u003b_f1_u003b((&param_235), (&param_236));
            local_50 = (_e505 * _e499);
        } else {
            local_50 = vec2<f32>(0f, 0f);
        }
        let _e507 = local_50;
        slope_3 = _e507;
        let _e508 = (*n_19);
        let _e510 = slope_3[0u];
        let _e513 = slope_3[1u];
        let _e517 = water;
        (*n_19) = normalize(mix(_e508, normalize(vec3<f32>(-(_e510), 1f, -(_e513))), vec3(_e517)));
    }
    let _e521 = snow;
    if (_e521 > 0f) {
        let _e523 = up;
        level_1 = smoothstep(0.35f, 0.8f, _e523);
        let _e528 = unnamed_1.snowTracks[1i][3u];
        if (_e528 > 0.5f) {
            let _e530 = world_1;
            param_237 = _e530;
            let _e531 = snowTrack_u0028_vf3_u003b((&param_237));
            local_51 = _e531;
        } else {
            local_51 = vec3<f32>(0f, 0f, 0f);
        }
        let _e532 = local_51;
        track_1 = _e532;
        let _e533 = snow;
        let _e537 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e533 * _e537);
        let _e540 = track_1[2u];
        let _e543 = snow;
        snow = (_e543 * (1f - smoothstep(0.75f, 1f, _e540)));
        let _e545 = level_1;
        let _e546 = snow;
        let _e549 = snow;
        let _e552 = pattern;
        let _e555 = world_1;
        param_238 = (_e555.xz * 9.1f);
        let _e558 = noise2_u0028_vf2_u003b((&param_238));
        lying = (_e545 * smoothstep(((1f - _e546) - 0.1f), ((1f - _e549) + 0.1f), ((1f - (0.5f * _e552)) - (0.5f * _e558))));
        let _e563 = lying;
        snowCover = _e563;
        let _e564 = (*base_7);
        let _e566 = track_1[2u];
        let _e570 = lying;
        (*base_7) = mix(_e564, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e566))), vec3(_e570));
        let _e573 = (*metallic_4);
        let _e574 = lying;
        (*metallic_4) = mix(_e573, 0f, _e574);
        let _e576 = (*roughness_9);
        let _e577 = lying;
        (*roughness_9) = mix(_e576, 0.7f, _e577);
        let _e579 = (*ao_2);
        let _e580 = lying;
        let _e583 = track_1[2u];
        let _e585 = level_1;
        (*ao_2) = (mix(_e579, 1f, _e580) * (1f - ((0.45f * _e583) * _e585)));
        let _e589 = (*n_19);
        let _e590 = (*geometric);
        let _e591 = lying;
        let _e594 = level_1;
        let _e595 = thickness_1;
        let _e598 = track_1[0u];
        let _e600 = track_1[1u];
        (*n_19) = normalize((mix(_e589, _e590, vec3(_e591)) + (vec3<f32>(_e598, 0f, _e600) * (_e594 * _e595))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;

    let _e322 = coord_1;
    let _e324 = dpdx(_e322.xy);
    uvX = _e324;
    let _e325 = coord_1;
    let _e327 = dpdy(_e325.xy);
    uvY = _e327;
    let _e329 = uvX[0u];
    let _e331 = uvY[1u];
    let _e334 = uvX[1u];
    let _e336 = uvY[0u];
    det_1 = ((_e329 * _e331) - (_e334 * _e336));
    let _e339 = (*dpdy_4);
    let _e341 = uvX[0u];
    let _e343 = (*dpdx_4);
    let _e345 = uvY[0u];
    let _e348 = det_1;
    param_239 = (((_e339 * _e341) - (_e343 * _e345)) * select(1f, -1f, (_e348 < 0f)));
    param_240 = vec3<f32>(0f, 1f, 0f);
    let _e352 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_239), (&param_240));
    return _e352;
}

fn backFace_u0028_() -> bool {
    let _e315 = gl_FrontFacing_1;
    let _e317 = mapRegion_1[3u];
    return (_e315 == ((i32(_e317) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_52: vec2<f32>;

    let _e318 = mapRegion_1[1u];
    let _e320 = (*bit);
    if ((i32(_e318) & _e320) != 0i) {
        let _e323 = coord_1;
        local_52 = _e323.zw;
    } else {
        let _e325 = coord_1;
        local_52 = _e325.xy;
    }
    let _e327 = local_52;
    return _e327;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e317 = mapRegion_1[0u];
    let _e319 = (*bit_1);
    return ((i32(_e317) & _e319) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var param_241: i32;
    var param_242: i32;
    var flags: i32;
    var mode: i32;
    var phi_480_: bool;
    var phi_494_: bool;

    let _e321 = unnamed.baseFactor;
    let _e322 = albedo_1;
    base_8 = (_e321 * _e322);
    param_241 = 1i;
    let _e324 = hasMap_u0028_i1_u003b((&param_241));
    if _e324 {
        param_242 = 1i;
        let _e325 = mapUV_u0028_i1_u003b((&param_242));
        let _e326 = textureSample(baseMapTexture, baseMapSampler, _e325);
        let _e327 = base_8;
        base_8 = (_e327 * _e326);
    }
    let _e330 = mapRegion_1[3u];
    flags = i32(_e330);
    let _e332 = flags;
    mode = (_e332 & 3i);
    let _e334 = flags;
    let _e336 = ((_e334 & 4i) == 0i);
    phi_480_ = _e336;
    if _e336 {
        let _e337 = backFace_u0028_();
        phi_480_ = _e337;
    }
    let _e339 = phi_480_;
    if _e339 {
        discard;
    }
    let _e340 = mode;
    let _e341 = (_e340 == 1i);
    phi_494_ = _e341;
    if _e341 {
        let _e343 = base_8[3u];
        let _e345 = mapRegion_1[2u];
        phi_494_ = (_e343 < _e345);
    }
    let _e348 = phi_494_;
    if _e348 {
        discard;
    }
    let _e349 = mode;
    if (_e349 != 2i) {
        base_8[3u] = 1f;
    }
    let _e352 = base_8;
    return _e352;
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

    let _e332 = world_1;
    let _e333 = dpdx(_e332);
    dx_1 = _e333;
    let _e334 = world_1;
    let _e335 = dpdy(_e334);
    dy = _e335;
    param_243 = 2i;
    let _e336 = mapUV_u0028_i1_u003b((&param_243));
    normalUV = _e336;
    let _e337 = normalUV;
    let _e338 = dpdx(_e337);
    uvX_1 = _e338;
    let _e339 = normalUV;
    let _e340 = dpdy(_e339);
    uvY_1 = _e340;
    let _e342 = uvX_1[0u];
    let _e344 = uvY_1[1u];
    let _e347 = uvX_1[1u];
    let _e349 = uvY_1[0u];
    det_2 = ((_e342 * _e344) - (_e347 * _e349));
    let _e352 = det_2;
    let _e353 = det_2;
    let _e355 = uvX_1;
    let _e356 = uvX_1;
    let _e359 = uvY_1;
    let _e360 = uvY_1;
    if ((_e352 * _e353) <= ((0.0000000001f * dot(_e355, _e356)) * dot(_e359, _e360))) {
        let _e364 = (*n_20);
        return _e364;
    }
    let _e365 = dx_1;
    let _e367 = uvY_1[1u];
    let _e369 = dy;
    let _e371 = uvX_1[1u];
    let _e374 = det_2;
    du = (((_e365 * _e367) - (_e369 * _e371)) * sign(_e374));
    let _e377 = dy;
    let _e379 = uvX_1[0u];
    let _e381 = dx_1;
    let _e383 = uvY_1[0u];
    let _e386 = det_2;
    dv = (((_e377 * _e379) - (_e381 * _e383)) * sign(_e386));
    let _e389 = du;
    let _e390 = (*n_20);
    let _e391 = (*n_20);
    let _e392 = du;
    tangent = (_e389 - (_e390 * dot(_e391, _e392)));
    let _e396 = tangent;
    let _e397 = tangent;
    let _e399 = du;
    let _e400 = du;
    if (dot(_e396, _e397) <= (0.0000000001f * dot(_e399, _e400))) {
        let _e404 = (*n_20);
        return _e404;
    }
    let _e405 = tangent;
    tangent = normalize(_e405);
    let _e407 = (*n_20);
    let _e408 = tangent;
    bitangent = cross(_e407, _e408);
    let _e410 = bitangent;
    let _e411 = dv;
    handedness = dot(_e410, _e411);
    let _e413 = handedness;
    let _e414 = handedness;
    let _e416 = dv;
    let _e417 = dv;
    if ((_e413 * _e414) <= (0.0000000001f * dot(_e416, _e417))) {
        let _e421 = (*n_20);
        return _e421;
    }
    let _e422 = (*sampleRGB);
    local_53 = ((_e422 * 2f) - vec3(1f));
    let _e428 = unnamed.emissionNormal[3u];
    let _e429 = local_53;
    let _e431 = (_e429.xy * _e428);
    local_53[0u] = _e431.x;
    local_53[1u] = _e431.y;
    let _e436 = tangent;
    let _e438 = local_53[0u];
    let _e440 = bitangent;
    let _e441 = handedness;
    let _e445 = local_53[1u];
    let _e448 = (*n_20);
    let _e450 = local_53[2u];
    param_244 = (((_e436 * _e438) + ((_e440 * sign(_e441)) * _e445)) + (_e448 * _e450));
    let _e453 = (*n_20);
    param_245 = _e453;
    let _e454 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    return _e454;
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
    var local_60: f32;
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
    var phi_8417_: bool;
    var phi_8494_: bool;
    var phi_8604_: bool;
    var phi_8612_: bool;
    var phi_8624_: bool;
    var phi_8639_: bool;

    let _e558 = unnamed.emissionNormal;
    emission = _e558.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e560 = surfaceNormal_1;
    param_246 = _e560;
    param_247 = vec3<f32>(0f, 1f, 0f);
    let _e561 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    n_21 = _e561;
    let _e562 = world_1;
    let _e563 = dpdx(_e562);
    dpdx_5 = _e563;
    let _e564 = world_1;
    let _e565 = dpdy(_e564);
    dpdy_5 = _e565;
    let _e567 = gl_FragCoord_1[2u];
    let _e568 = dpdx(_e567);
    let _e570 = gl_FragCoord_1[2u];
    let _e571 = dpdy(_e570);
    depthSlope_2 = vec2<f32>(_e568, _e571);
    param_248 = 2i;
    let _e573 = hasMap_u0028_i1_u003b((&param_248));
    if _e573 {
        param_249 = 2i;
        let _e574 = mapUV_u0028_i1_u003b((&param_249));
        let _e575 = textureSample(normalMapTexture, normalMapSampler, _e574);
        encoded = _e575.xyz;
        let _e578 = mapRegion_1[3u];
        if ((i32(_e578) & 16i) != 0i) {
            let _e582 = encoded;
            xy = ((_e582.xy * 2f) - vec2(1f));
            let _e587 = xy;
            let _e588 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e587, _e588))))));
        }
        let _e596 = n_21;
        param_250 = _e596;
        let _e597 = encoded;
        param_251 = _e597;
        let _e598 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
        n_21 = _e598;
    }
    param_252 = 4i;
    let _e599 = hasMap_u0028_i1_u003b((&param_252));
    if _e599 {
        param_253 = 4i;
        let _e600 = mapUV_u0028_i1_u003b((&param_253));
        let _e601 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e600);
        let _e602 = _e601.yz;
        orm[1u] = _e602.x;
        orm[2u] = _e602.y;
    }
    param_254 = 8i;
    let _e607 = hasMap_u0028_i1_u003b((&param_254));
    if _e607 {
        param_255 = 8i;
        let _e608 = mapUV_u0028_i1_u003b((&param_255));
        let _e609 = textureSample(occlusionMapTexture, occlusionMapSampler, _e608);
        orm[0u] = _e609.x;
    }
    param_256 = 16i;
    let _e612 = hasMap_u0028_i1_u003b((&param_256));
    if _e612 {
        param_257 = 16i;
        let _e613 = mapUV_u0028_i1_u003b((&param_257));
        let _e614 = textureSample(emissiveMapTexture, emissiveMapSampler, _e613);
        let _e616 = emission;
        emission = (_e616 * _e614.xyz);
    }
    let _e618 = mappedBase_u0028_();
    base_9 = _e618;
    let _e619 = backFace_u0028_();
    if _e619 {
        let _e620 = n_21;
        n_21 = -(_e620);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e624 = unnamed.drawFiber[3u];
    isStrand = (_e624 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e626 = isStrand;
    if _e626 {
        let _e629 = unnamed.drawFiber[3u];
        if (_e629 > 1.5f) {
            let _e631 = surfaceNormal_1;
            param_258 = _e631;
            param_259 = vec3<f32>(0f, 1f, 0f);
            let _e632 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_258), (&param_259));
            local_54 = _e632;
        } else {
            let _e633 = dpdx_5;
            param_260 = _e633;
            let _e634 = dpdy_5;
            param_261 = _e634;
            let _e635 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_260), (&param_261));
            local_54 = _e635;
        }
        let _e636 = local_54;
        strand = _e636;
    }
    let _e638 = unnamed.drawScatter;
    scatter_2 = _e638.xyz;
    let _e641 = metalRoughOcclusion[0u];
    let _e643 = orm[2u];
    metallic_5 = clamp((_e641 * _e643), 0f, 1f);
    let _e647 = metalRoughOcclusion[1u];
    let _e649 = orm[1u];
    roughness_10 = clamp((_e647 * _e649), 0.045f, 1f);
    let _e653 = orm[0u];
    let _e655 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e653, _e655);
    let _e658 = unnamed.drawThin;
    thin = _e658.xyz;
    let _e663 = unnamed_1.weatherData[1i][3u];
    let _e664 = (_e663 > 0f);
    phi_8417_ = _e664;
    if !(_e664) {
        let _e668 = unnamed_1.weatherData[0i];
        let _e671 = unnamed_1.weatherData[0i];
        let _e676 = unnamed_1.weatherData[1i][0u];
        let _e681 = unnamed_1.weatherData[1i][1u];
        phi_8417_ = (((dot(_e668, _e671) + _e676) + _e681) > 0f);
    }
    let _e685 = phi_8417_;
    weather = _e685;
    if NO_WEATHER {
        weather = false;
    }
    let _e686 = weather;
    if _e686 {
        let _e687 = base_9;
        b_5 = _e687.xyz;
        let _e689 = surfaceNormal_1;
        param_262 = _e689;
        param_263 = vec3<f32>(0f, 1f, 0f);
        let _e690 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_262), (&param_263));
        let _e691 = b_5;
        param_264 = _e691;
        let _e692 = metallic_5;
        param_265 = _e692;
        let _e693 = roughness_10;
        param_266 = _e693;
        let _e694 = ao_3;
        param_267 = _e694;
        let _e695 = n_21;
        param_268 = _e695;
        param_269 = _e690;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_264), (&param_265), (&param_266), (&param_267), (&param_268), (&param_269));
        let _e696 = param_264;
        b_5 = _e696;
        let _e697 = param_265;
        metallic_5 = _e697;
        let _e698 = param_266;
        roughness_10 = _e698;
        let _e699 = param_267;
        ao_3 = _e699;
        let _e700 = param_268;
        n_21 = _e700;
        let _e701 = b_5;
        base_9[0u] = _e701.x;
        base_9[1u] = _e701.y;
        base_9[2u] = _e701.z;
    }
    let _e711 = unnamed_1.localLights[2i][3u];
    if (_e711 > 0.5f) {
        let _e714 = metalRoughOcclusion[3u];
        let _e716 = metallic_5;
        local_55 = (clamp(_e714, 0f, 1f) * (1f - _e716));
    } else {
        local_55 = 0f;
    }
    let _e719 = local_55;
    transmittedFraction = _e719;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e720 = base_9;
    let _e722 = transmittedFraction;
    shadedBase = (_e720.xyz * (1f - _e722));
    let _e725 = metallic_5;
    let _e727 = snowCover;
    let _e730 = scatter_2;
    scatter_2 = (_e730 * ((1f - _e725) * (1f - _e727)));
    let _e734 = unnamed.drawScatter[3u];
    let _e735 = (_e734 > 0f);
    phi_8494_ = _e735;
    if _e735 {
        let _e736 = scatter_2;
        phi_8494_ = any((_e736 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e740 = phi_8494_;
    isSoft = _e740;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e741 = surfaceNormal_1;
    param_270 = _e741;
    let _e742 = n_21;
    param_271 = _e742;
    let _e743 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
    smoothNormal_1 = _e743;
    let _e744 = backFace_u0028_();
    if _e744 {
        let _e745 = smoothNormal_1;
        smoothNormal_1 = -(_e745);
    }
    let _e747 = snowCover;
    if (_e747 > 0.5f) {
        isStrand = false;
    }
    let _e749 = isSoft;
    if _e749 {
        let _e752 = unnamed.drawScatter[3u];
        lightDepth = _e752;
        let _e753 = smoothNormal_1;
        let _e756 = unnamed.drawScatter[3u];
        shadowOffset = (_e753 * _e756);
    }
    let _e758 = isStrand;
    if _e758 {
        isSoft = false;
        let _e761 = unnamed.drawFiber[2u];
        lightDepth = _e761;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e762 = metallic_5;
    let _e764 = snowCover;
    let _e767 = thin;
    thin = (_e767 * ((1f - _e762) * (1f - _e764)));
    let _e769 = thin;
    translucent = any((_e769 > vec3<f32>(0f, 0f, 0f)));
    let _e772 = shadedBase;
    let _e773 = thin;
    let _e778 = shadedBase;
    shadedBase = (_e778 / max(vec3<f32>(1f, 1f, 1f), (_e772 * (vec3(1f) + _e773))));
    let _e780 = shadedBase;
    let _e781 = thin;
    farBase = (_e780 * _e781);
    let _e784 = unnamed.camera;
    let _e786 = world_1;
    param_272 = (_e784.xyz - _e786);
    let _e788 = n_21;
    param_273 = _e788;
    let _e789 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    v_13 = _e789;
    let _e791 = unnamed.sun;
    param_274 = _e791.xyz;
    param_275 = vec3<f32>(0f, 0f, 0f);
    let _e793 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    l_8 = _e793;
    let _e794 = isStrand;
    if _e794 {
        let _e797 = unnamed.drawFiber[3u];
        if (_e797 > 1.5f) {
            let _e799 = strand;
            let _e800 = v_13;
            param_276 = (_e799 + (_e800 * 0.5f));
            let _e803 = strand;
            param_277 = _e803;
            let _e804 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_276), (&param_277));
            local_56 = _e804;
        } else {
            let _e805 = v_13;
            let _e806 = strand;
            let _e807 = v_13;
            let _e808 = strand;
            param_278 = (_e805 - (_e806 * dot(_e807, _e808)));
            let _e812 = n_21;
            param_279 = _e812;
            let _e813 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
            local_56 = _e813;
        }
        let _e814 = local_56;
        n_21 = _e814;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8604_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e818 = unnamed_1.cascadeView[3u];
        phi_8604_ = (_e818 < 0.5f);
    }
    let _e821 = phi_8604_;
    phi_8612_ = _e821;
    if !(_e821) {
        let _e823 = n_21;
        let _e824 = l_8;
        phi_8612_ = (dot(_e823, _e824) > 0f);
    }
    let _e828 = phi_8612_;
    let _e829 = translucent;
    let _e831 = isSoft;
    let _e833 = isStrand;
    let _e834 = (((_e828 || _e829) || _e831) || _e833);
    phi_8624_ = _e834;
    if !(_e834) {
        let _e836 = debugView_u0028_();
        phi_8624_ = (_e836 == 9i);
    }
    let _e839 = phi_8624_;
    if _e839 {
        let _e840 = surfaceNormal_1;
        param_280 = _e840;
        let _e841 = n_21;
        param_281 = _e841;
        let _e842 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_280), (&param_281));
        let _e843 = translucent;
        phi_8639_ = _e843;
        if _e843 {
            let _e844 = n_21;
            let _e845 = l_8;
            phi_8639_ = (dot(_e844, _e845) < 0f);
        }
        let _e849 = phi_8639_;
        if _e849 {
            let _e852 = unnamed.drawThin[3u];
            local_57 = _e852;
        } else {
            local_57 = 0f;
        }
        param_282 = _e842;
        let _e853 = dpdx_5;
        param_283 = _e853;
        let _e854 = dpdy_5;
        param_284 = _e854;
        let _e855 = depthSlope_2;
        param_285 = _e855;
        let _e856 = local_57;
        param_286 = _e856;
        let _e857 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
        shadow_3 = _e857;
        let _e858 = shadow_3;
        if (_e858 > 0f) {
            let _e860 = isStrand;
            if _e860 {
                let _e861 = shadedBase;
                param_287 = _e861;
                let _e862 = roughness_10;
                param_288 = _e862;
                param_289 = 1f;
                let _e863 = strand;
                param_290 = _e863;
                let _e864 = v_13;
                param_291 = _e864;
                let _e865 = l_8;
                param_292 = _e865;
                let _e866 = shadow_3;
                param_293 = _e866;
                let _e867 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293));
                direct_1 = _e867;
            } else {
                let _e868 = isSoft;
                if _e868 {
                    let _e869 = shadedBase;
                    param_294 = _e869;
                    let _e870 = roughness_10;
                    param_295 = _e870;
                    param_296 = 1f;
                    let _e871 = scatter_2;
                    param_297 = _e871;
                    let _e872 = n_21;
                    param_298 = _e872;
                    let _e873 = smoothNormal_1;
                    param_299 = _e873;
                    let _e874 = v_13;
                    param_300 = _e874;
                    let _e875 = l_8;
                    param_301 = _e875;
                    let _e876 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301));
                    let _e877 = shadow_3;
                    param_302 = _e877;
                    let _e878 = scatter_2;
                    param_303 = _e878;
                    let _e879 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_302), (&param_303));
                    let _e880 = shadow_3;
                    direct_1 = (_e876 * (_e879 / vec3(_e880)));
                } else {
                    let _e884 = shadedBase;
                    param_304 = _e884;
                    let _e885 = metallic_5;
                    param_305 = _e885;
                    let _e886 = roughness_10;
                    param_306 = _e886;
                    param_307 = 1f;
                    let _e887 = n_21;
                    param_308 = _e887;
                    let _e888 = v_13;
                    param_309 = _e888;
                    let _e889 = l_8;
                    param_310 = _e889;
                    let _e890 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310));
                    direct_1 = _e890;
                }
            }
            let _e891 = translucent;
            if _e891 {
                let _e892 = farBase;
                let _e893 = n_21;
                let _e894 = l_8;
                let _e900 = direct_1;
                direct_1 = (_e900 + (_e892 * (0.96f * max(-(dot(_e893, _e894)), 0f))));
            }
            let _e904 = unnamed_1.skyLight[0i];
            let _e906 = shadow_3;
            let _e908 = direct_1;
            direct_1 = (_e908 * (_e904.xyz * _e906));
        }
    }
    first_4 = 0i;
    count_5 = 0i;
    let _e913 = unnamed_1.localLights[0i][0u];
    clustered = (_e913 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e915 = clustered;
    if _e915 {
        let _e918 = unnamed_1.localLights[1i];
        grid_3 = _e918;
        let _e921 = unnamed_1.localLights[2i];
        slices = _e921;
        let _e922 = screenPosition;
        let _e925 = screenPosition[2u];
        ndc_6 = (_e922.xy / vec2(_e925));
        let _e928 = ndc_6;
        let _e932 = grid_3;
        let _e936 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e928 * 0.5f) + vec2(0.5f)) * _e932.xy)), vec2<f32>(0f, 0f), (_e936.xy - vec2(1f))));
        let _e942 = world_1;
        let _e944 = unnamed.camera;
        range_3 = length((_e942 - _e944.xyz));
        let _e948 = range_3;
        let _e950 = slices[0u];
        if (_e948 <= _e950) {
            local_58 = 0i;
        } else {
            let _e952 = range_3;
            let _e954 = slices[0u];
            let _e958 = slices[1u];
            local_58 = i32(floor((log((_e952 / _e954)) * _e958)));
        }
        let _e962 = local_58;
        slice = _e962;
        let _e963 = slice;
        let _e965 = grid_3[2u];
        if (_e963 < i32(_e965)) {
            let _e968 = slice;
            let _e970 = grid_3[1u];
            let _e974 = tile_3[1u];
            let _e977 = grid_3[0u];
            let _e981 = tile_3[0u];
            cluster = ((((_e968 * i32(_e970)) + _e974) * i32(_e977)) + _e981);
            let _e984 = grid_3[3u];
            let _e986 = cluster;
            param_311 = (i32(_e984) + (_e986 / 2i));
            let _e989 = lightTexel_u0028_i1_u003b((&param_311));
            ranges = _e989;
            let _e990 = cluster;
            if ((_e990 & 1i) == 0i) {
                let _e993 = ranges;
                local_59 = _e993.xy;
            } else {
                let _e995 = ranges;
                local_59 = _e995.zw;
            }
            let _e997 = local_59;
            entry_1 = _e997;
            let _e999 = entry_1[0u];
            first_4 = i32(_e999);
            let _e1002 = entry_1[1u];
            count_5 = i32(_e1002);
        }
    }
    k_4 = 0i;
    loop {
        let _e1004 = k_4;
        let _e1005 = count_5;
        if (_e1004 < _e1005) {
            let _e1007 = first_4;
            let _e1008 = k_4;
            item = (_e1007 + _e1008);
            let _e1013 = unnamed_1.localLights[2i][2u];
            let _e1015 = item;
            param_312 = (i32(_e1013) + (_e1015 / 4i));
            let _e1018 = lightTexel_u0028_i1_u003b((&param_312));
            let _e1019 = item;
            let _e1020 = (_e1019 & 3i);
            i_8 = i32(select(select(select(_e1018[0i], _e1018[1i], (1i == _e1020)), _e1018[2i], (2i == _e1020)), _e1018[3i], (3i == _e1020)));
            let _e1036 = i_8;
            offset_14 = (4i * _e1036);
            let _e1038 = offset_14;
            param_313 = _e1038;
            let _e1039 = lightTexel_u0028_i1_u003b((&param_313));
            source = _e1039;
            let _e1040 = offset_14;
            param_314 = (_e1040 + 1i);
            let _e1042 = lightTexel_u0028_i1_u003b((&param_314));
            intensity_1 = _e1042;
            let _e1043 = intensity_1;
            if !(any((_e1043.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1048 = source;
            let _e1050 = world_1;
            delta_1 = (_e1048.xyz - _e1050);
            let _e1052 = delta_1;
            let _e1053 = delta_1;
            d2_ = dot(_e1052, _e1053);
            let _e1056 = source[3u];
            let _e1058 = source[3u];
            r2_ = (_e1056 * _e1058);
            let _e1060 = d2_;
            let _e1062 = d2_;
            let _e1063 = r2_;
            if ((_e1060 <= 0.00000000000000000001f) || (_e1062 >= _e1063)) {
                continue;
            }
            let _e1066 = delta_1;
            let _e1067 = d2_;
            toward = (_e1066 * inverseSqrt(_e1067));
            let _e1071 = intensity_1[3u];
            spot_1 = (_e1071 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1074 = intensity_1[3u];
            if (abs((_e1074 - 0.5f)) > 1f) {
                let _e1081 = unnamed_1.localLights[1i][3u];
                let _e1083 = i_8;
                let _e1087 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1081) + (3i * (_e1083 - i32(_e1087))));
                let _e1092 = moreAt;
                param_315 = _e1092;
                let _e1093 = lightTexel_u0028_i1_u003b((&param_315));
                lampMore = _e1093;
                let _e1095 = lampMore[0u];
                let _e1099 = unnamed.drawLayers[0u];
                if ((i32(_e1095) & i32(_e1099)) == 0i) {
                    continue;
                }
                let _e1104 = lampMore[2u];
                isArea = (_e1104 > 0f);
                let _e1106 = isArea;
                if _e1106 {
                    spot_1 = false;
                    let _e1107 = moreAt;
                    param_316 = (_e1107 + 1i);
                    let _e1109 = lightTexel_u0028_i1_u003b((&param_316));
                    areaSide_2 = _e1109;
                    let _e1110 = moreAt;
                    param_317 = (_e1110 + 2i);
                    let _e1112 = lightTexel_u0028_i1_u003b((&param_317));
                    areaRise_2 = _e1112;
                }
            }
            let _e1113 = translucent;
            let _e1114 = isSoft;
            let _e1116 = isStrand;
            litThrough = ((_e1113 || _e1114) || _e1116);
            let _e1118 = n_21;
            let _e1119 = toward;
            let _e1122 = litThrough;
            let _e1125 = isArea;
            if (((dot(_e1118, _e1119) <= 0f) && !(_e1122)) && !(_e1125)) {
                continue;
            }
            let _e1128 = d2_;
            let _e1129 = r2_;
            ratio = (_e1128 / _e1129);
            let _e1131 = ratio;
            let _e1132 = ratio;
            cutoff = max(0f, (1f - (_e1131 * _e1132)));
            let _e1136 = cutoff;
            let _e1137 = cutoff;
            let _e1139 = d2_;
            attenuation = ((_e1136 * _e1137) / max(_e1139, 0.0001f));
            let _e1143 = lampMore[1u];
            if (_e1143 != 0f) {
                let _e1145 = d2_;
                let _e1148 = lampMore[1u];
                let _e1150 = attenuation;
                attenuation = (_e1150 * pow(max(_e1145, 0.0001f), _e1148));
            }
            let _e1152 = offset_14;
            param_318 = (_e1152 + 2i);
            let _e1154 = lightTexel_u0028_i1_u003b((&param_318));
            cone = _e1154;
            let _e1155 = offset_14;
            param_319 = (_e1155 + 3i);
            let _e1157 = lightTexel_u0028_i1_u003b((&param_319));
            settings_1 = _e1157;
            shadowSpread_1 = 1f;
            let _e1158 = spot_1;
            if _e1158 {
                let _e1159 = cone;
                let _e1161 = toward;
                angle = dot(_e1159.xyz, -(_e1161));
                let _e1164 = angle;
                let _e1166 = cone[3u];
                if (_e1164 <= _e1166) {
                    continue;
                }
                let _e1169 = settings_1[0u];
                let _e1171 = cone[3u];
                if (_e1169 > _e1171) {
                    let _e1174 = cone[3u];
                    let _e1176 = settings_1[0u];
                    let _e1177 = angle;
                    let _e1179 = attenuation;
                    attenuation = (_e1179 * smoothstep(_e1174, _e1176, _e1177));
                }
                let _e1182 = cone[3u];
                let _e1184 = cone[3u];
                let _e1190 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1182 * _e1184)))) / max(0.001f, _e1190));
                let _e1193 = shadowSpread_1;
                if (_e1193 > 1f) {
                    let _e1195 = shadowSpread_1;
                    let _e1196 = angle;
                    shadowSpread_1 = max(1f, (_e1195 * _e1196));
                }
            }
            seen_1 = 1f;
            let _e1200 = settings_1[1u];
            if (_e1200 > 0.5f) {
                let _e1202 = d2_;
                let _e1205 = settings_1[1u];
                param_320 = _e1205;
                let _e1206 = spot_1;
                param_321 = _e1206;
                let _e1207 = source;
                param_322 = _e1207.xyz;
                let _e1209 = toward;
                param_323 = _e1209;
                param_324 = sqrt(_e1202);
                let _e1210 = shadowSpread_1;
                param_325 = _e1210;
                let _e1211 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_320), (&param_321), (&param_322), (&param_323), (&param_324), (&param_325));
                seen_1 = _e1211;
            }
            let _e1213 = lampMore[3u];
            if (_e1213 > 0.5f) {
                let _e1216 = lampMore[3u];
                let _e1219 = world_1;
                let _e1220 = smokeBall;
                let _e1224 = smokeBall[3u];
                let _e1225 = toward;
                let _e1228 = source;
                let _e1231 = i_8;
                param_326 = _e1231;
                param_327 = (i32(_e1216) - 1i);
                param_328 = (((_e1219 + _e1220.xyz) + (_e1225 * _e1224)) - _e1228.xyz);
                let _e1232 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_326), (&param_327), (&param_328));
                let _e1233 = seen_1;
                seen_1 = (_e1233 * _e1232);
            }
            let _e1235 = seen_1;
            let _e1236 = attenuation;
            attenuation = (_e1236 * _e1235);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1238 = isArea;
            if _e1238 {
                let _e1239 = cone;
                let _e1241 = toward;
                if (dot(_e1239.xyz, _e1241) >= 0f) {
                    continue;
                }
                let _e1244 = delta_1;
                param_329 = _e1244;
                let _e1245 = areaSide_2;
                param_330 = _e1245.xyz;
                let _e1247 = areaRise_2;
                param_331 = _e1247.xyz;
                let _e1249 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331));
                areaArriving = _e1249;
                let _e1250 = areaArriving;
                solidAngle_1 = length(_e1250);
                let _e1252 = solidAngle_1;
                if (_e1252 <= 0.000000001f) {
                    continue;
                }
                let _e1254 = areaArriving;
                let _e1255 = solidAngle_1;
                toward = (_e1254 / vec3(_e1255));
                let _e1258 = d2_;
                let _e1260 = solidAngle_1;
                let _e1263 = lampMore[2u];
                let _e1265 = attenuation;
                attenuation = (_e1265 * ((max(_e1258, 0.0001f) * _e1260) / _e1263));
                let _e1267 = n_21;
                let _e1268 = toward;
                areaUpright = dot(_e1267, _e1268);
                let _e1270 = litThrough;
                if !(_e1270) {
                    let _e1272 = solidAngle_1;
                    let _e1274 = areaUpright;
                    param_332 = _e1274;
                    param_333 = (_e1272 / 3.1415927f);
                    let _e1275 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_332), (&param_333));
                    areaRisen = _e1275;
                    let _e1276 = shadedBase;
                    param_334 = _e1276;
                    let _e1277 = metallic_5;
                    param_335 = _e1277;
                    let _e1278 = roughness_10;
                    param_336 = _e1278;
                    let _e1280 = settings_1[3u];
                    param_337 = _e1280;
                    let _e1281 = n_21;
                    param_338 = _e1281;
                    let _e1282 = v_13;
                    param_339 = _e1282;
                    let _e1283 = delta_1;
                    param_340 = _e1283;
                    let _e1284 = areaSide_2;
                    param_341 = _e1284.xyz;
                    let _e1286 = areaRise_2;
                    param_342 = _e1286.xyz;
                    let _e1288 = cone;
                    param_343 = _e1288.xyz;
                    let _e1290 = solidAngle_1;
                    param_344 = _e1290;
                    let _e1291 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344));
                    lampHighlight = _e1291;
                    let _e1292 = toward;
                    let _e1293 = n_21;
                    let _e1294 = areaUpright;
                    areaLeaning = (_e1292 - (_e1293 * _e1294));
                    let _e1297 = areaLeaning;
                    areaTilt = length(_e1297);
                    let _e1299 = areaTilt;
                    if (_e1299 > 0.00001f) {
                        let _e1301 = n_21;
                        let _e1302 = areaRisen;
                        let _e1304 = areaLeaning;
                        let _e1305 = areaRisen;
                        let _e1306 = areaRisen;
                        let _e1311 = areaTilt;
                        toward = ((_e1301 * _e1302) + (_e1304 * (sqrt(max(0f, (1f - (_e1305 * _e1306)))) / _e1311)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1316 = isStrand;
            if _e1316 {
                let _e1317 = shadedBase;
                param_345 = _e1317;
                let _e1318 = roughness_10;
                param_346 = _e1318;
                let _e1320 = settings_1[3u];
                param_347 = _e1320;
                let _e1321 = strand;
                param_348 = _e1321;
                let _e1322 = v_13;
                param_349 = _e1322;
                let _e1323 = toward;
                param_350 = _e1323;
                let _e1324 = seen_1;
                param_351 = _e1324;
                let _e1325 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351));
                reflected = _e1325;
            } else {
                let _e1326 = isSoft;
                if _e1326 {
                    let _e1327 = shadedBase;
                    param_352 = _e1327;
                    let _e1328 = roughness_10;
                    param_353 = _e1328;
                    let _e1330 = settings_1[3u];
                    param_354 = _e1330;
                    let _e1331 = scatter_2;
                    param_355 = _e1331;
                    let _e1332 = n_21;
                    param_356 = _e1332;
                    let _e1333 = smoothNormal_1;
                    param_357 = _e1333;
                    let _e1334 = v_13;
                    param_358 = _e1334;
                    let _e1335 = toward;
                    param_359 = _e1335;
                    let _e1336 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_352), (&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359));
                    let _e1337 = seen_1;
                    param_360 = _e1337;
                    let _e1338 = scatter_2;
                    param_361 = _e1338;
                    let _e1339 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_360), (&param_361));
                    let _e1340 = seen_1;
                    reflected = (_e1336 * (_e1339 / vec3(max(_e1340, 0.00001f))));
                } else {
                    let _e1345 = shadedBase;
                    param_362 = _e1345;
                    let _e1346 = metallic_5;
                    param_363 = _e1346;
                    let _e1347 = roughness_10;
                    param_364 = _e1347;
                    let _e1349 = settings_1[3u];
                    param_365 = _e1349;
                    let _e1350 = n_21;
                    param_366 = _e1350;
                    let _e1351 = v_13;
                    param_367 = _e1351;
                    let _e1352 = toward;
                    param_368 = _e1352;
                    let _e1353 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368));
                    reflected = _e1353;
                }
            }
            let _e1354 = lampHighlight;
            let _e1355 = reflected;
            reflected = (_e1355 + _e1354);
            let _e1357 = translucent;
            if _e1357 {
                let _e1358 = farBase;
                let _e1359 = n_21;
                let _e1360 = toward;
                let _e1366 = reflected;
                reflected = (_e1366 + (_e1358 * (0.96f * max(-(dot(_e1359, _e1360)), 0f))));
            }
            let _e1368 = reflected;
            let _e1369 = intensity_1;
            let _e1372 = attenuation;
            let _e1375 = direct_1;
            direct_1 = (_e1375 + ((_e1368 * _e1369.xyz) * (_e1372 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1377 = k_4;
            k_4 = (_e1377 + 1i);
        }
    }
    let _e1379 = isStrand;
    if _e1379 {
        let _e1380 = roughness_10;
        local_60 = max(_e1380, 0.8f);
    } else {
        let _e1382 = roughness_10;
        local_60 = _e1382;
    }
    let _e1383 = shadedBase;
    param_369 = _e1383;
    let _e1384 = metallic_5;
    param_370 = _e1384;
    let _e1385 = local_60;
    param_371 = _e1385;
    let _e1386 = ao_3;
    param_372 = _e1386;
    let _e1387 = n_21;
    param_373 = _e1387;
    let _e1388 = v_13;
    param_374 = _e1388;
    let _e1389 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
    let _e1390 = param_375;
    reflection_2 = _e1390;
    ambient_1 = _e1389;
    let _e1391 = translucent;
    if _e1391 {
        let _e1392 = n_21;
        let _e1394 = farBase;
        param_376 = _e1394;
        param_377 = 0f;
        param_378 = 1f;
        let _e1395 = ao_3;
        param_379 = _e1395;
        param_380 = -(_e1392);
        let _e1396 = v_13;
        param_381 = _e1396;
        let _e1397 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382));
        let _e1398 = param_382;
        mirrored = _e1398;
        behind_1 = _e1397;
        let _e1399 = behind_1;
        let _e1400 = mirrored;
        let _e1402 = ambient_1;
        ambient_1 = (_e1402 + (_e1399 - _e1400));
    }
    let _e1404 = shadedBase;
    param_383 = _e1404;
    let _e1405 = metallic_5;
    param_384 = _e1405;
    let _e1406 = ao_3;
    param_385 = _e1406;
    let _e1407 = n_21;
    param_386 = _e1407;
    let _e1408 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_383), (&param_384), (&param_385), (&param_386));
    flash_1 = _e1408;
    let _e1409 = debugView_u0028_();
    view_1 = _e1409;
    let _e1410 = view_1;
    if (_e1410 != 0i) {
        let _e1412 = direct_1;
        let _e1413 = flash_1;
        let _e1417 = unnamed.sun[3u];
        let _e1419 = ambient_1;
        let _e1420 = reflection_2;
        let _e1424 = unnamed.sun[3u];
        let _e1426 = reflection_2;
        let _e1429 = unnamed.sun[3u];
        let _e1431 = view_1;
        param_387 = _e1431;
        let _e1432 = base_9;
        param_388 = _e1432.xyz;
        let _e1434 = n_21;
        param_389 = _e1434;
        let _e1435 = roughness_10;
        param_390 = _e1435;
        param_391 = ((_e1412 + _e1413) * _e1417);
        param_392 = ((_e1419 - _e1420) * _e1424);
        param_393 = (_e1426 * _e1429);
        let _e1436 = shadow_3;
        param_394 = _e1436;
        let _e1437 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_387), (&param_388), (&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394));
        return _e1437;
    }
    let _e1438 = flash_1;
    let _e1439 = ambient_1;
    ambient_1 = (_e1439 + _e1438);
    let _e1441 = direct_1;
    let _e1442 = ambient_1;
    let _e1444 = emission;
    param_395 = ((_e1441 + _e1442) + _e1444);
    let _e1446 = applyHaze_u0028_vf3_u003b((&param_395));
    let _e1449 = unnamed.sun[3u];
    radiance = (_e1446 * _e1449);
    let _e1451 = transmittedFraction;
    if (_e1451 > 0f) {
        let _e1453 = n_21;
        let _e1454 = v_13;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1453, _e1454), 0f, 1f)), 5f)));
        let _e1461 = n_21;
        param_396 = _e1461;
        let _e1462 = v_13;
        param_397 = _e1462;
        let _e1463 = roughness_10;
        param_398 = _e1463;
        let _e1464 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_396), (&param_397), (&param_398));
        let _e1465 = base_9;
        let _e1468 = transmittedFraction;
        let _e1469 = fresnelLoss;
        let _e1473 = radiance;
        radiance = (_e1473 + ((_e1464 * _e1465.xyz) * (_e1468 * (1f - _e1469))));
    }
    let _e1476 = surfaceMode[1u];
    if (_e1476 > 0.5f) {
        let _e1478 = radiance;
        let _e1481 = clamp(_e1478, vec3(0f), vec3(65504f));
        let _e1483 = base_9[3u];
        return vec4<f32>(_e1481.x, _e1481.y, _e1481.z, _e1483);
    }
    let _e1488 = radiance;
    param_399 = _e1488;
    let _e1489 = linearToSrgb_u0028_vf3_u003b((&param_399));
    let _e1491 = base_9[3u];
    return vec4<f32>(_e1489.x, _e1489.y, _e1489.z, _e1491);
}

fn main_1() {
    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e315 = gl_FragCoord_1;
    let _e318 = unnamed.pixelToNdc;
    let _e322 = unnamed.pixelToNdc;
    let _e324 = ((_e315.xy * _e318.xy) + _e322.zw);
    let _e327 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e324.x, _e324.y, 1f, _e327);
    let _e332 = unnamed.drawMaterial;
    let _e333 = _e332.xy;
    let _e335 = unnamed.drawTransmission;
    let _e336 = _e335.yz;
    surfaceMode = vec4<f32>(_e333.x, _e333.y, _e336.x, _e336.y);
    let _e343 = unnamed.drawFactors;
    let _e344 = _e343.xyz;
    let _e347 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e344.x, _e344.y, _e344.z, _e347);
    let _e352 = physicalColor_u0028_();
    pixel = _e352;
    let _e353 = debugView_u0028_();
    if (_e353 == 0i) {
        let _e355 = softEdge_u0028_();
        let _e357 = pixel[3u];
        pixel[3u] = (_e357 * _e355);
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
