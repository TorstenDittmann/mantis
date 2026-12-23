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

    let _e293 = screenPosition[3u];
    reach = _e293;
    let _e294 = reach;
    if (_e294 <= 0f) {
        return 1f;
    }
    let _e296 = screenPosition;
    let _e299 = screenPosition[2u];
    ndc = (_e296.xy / vec2(_e299));
    let _e302 = ndc;
    uv = ((_e302 * 0.5f) + vec2(0.5f));
    let _e307 = uv[1u];
    uv[1u] = (1f - _e307);
    let _e310 = uv;
    let _e311 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e310, 0f);
    d = _e311.x;
    let _e313 = d;
    if (_e313 >= 0.9999998f) {
        return 1f;
    }
    let _e316 = unnamed_1.cameraInverse;
    let _e317 = ndc;
    let _e318 = d;
    hit = (_e316 * vec4<f32>(_e317.x, _e317.y, _e318, 1f));
    let _e324 = hit[3u];
    let _e325 = hit;
    let _e328 = (_e325.xyz / vec3(_e324));
    hit[0u] = _e328.x;
    hit[1u] = _e328.y;
    hit[2u] = _e328.z;
    let _e335 = hit;
    let _e337 = world_1;
    behind = (_e335.xyz - _e337);
    let _e339 = behind;
    let _e340 = world_1;
    let _e342 = unnamed.camera;
    if (dot(_e339, (_e340 - _e342.xyz)) > 0f) {
        let _e347 = behind;
        local = length(_e347);
    } else {
        local = 0f;
    }
    let _e349 = local;
    gap = _e349;
    let _e350 = reach;
    let _e351 = gap;
    return smoothstep(0f, _e350, _e351);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e285 = mapRegion_1[3u];
    return ((i32(_e285) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e285 = (*c);
    (*c) = clamp(_e285, vec3(0f), vec3(1f));
    let _e289 = (*c);
    let _e294 = (*c);
    let _e296 = (*c);
    return select(((pow(_e289, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e294 * 12.92f), (_e296 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e285 = (*c_1);
    let _e291 = (*c_1);
    let _e294 = (*c_1);
    return select(pow(((_e285 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e291 / vec3(12.92f)), (_e294 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5919_: bool;

    let _e299 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e299));
    let _e302 = gl_FragCoord_1;
    let _e304 = size;
    uv_1 = (_e302.xy / _e304);
    let _e307 = surfaceMode[3u];
    if (_e307 > 0f) {
        let _e309 = (*v);
        let _e311 = (*n);
        let _e313 = surfaceMode[2u];
        ray = refract(-(_e309), _e311, (1f / max(_e313, 1f)));
        let _e318 = unnamed_1.cameraViewProjection;
        let _e319 = world_1;
        entry = (_e318 * vec4<f32>(_e319.x, _e319.y, _e319.z, 1f));
        let _e326 = unnamed_1.cameraViewProjection;
        let _e327 = world_1;
        let _e328 = ray;
        let _e330 = surfaceMode[3u];
        let _e332 = (_e327 + (_e328 * _e330));
        exitClip = (_e326 * vec4<f32>(_e332.x, _e332.y, _e332.z, 1f));
        let _e339 = entry[3u];
        let _e340 = (_e339 > 0f);
        phi_5919_ = _e340;
        if _e340 {
            let _e342 = exitClip[3u];
            phi_5919_ = (_e342 > 0f);
        }
        let _e345 = phi_5919_;
        if _e345 {
            let _e346 = exitClip;
            let _e349 = exitClip[3u];
            let _e352 = entry;
            let _e355 = entry[3u];
            screenShift = (((_e346.xy / vec2(_e349)) - (_e352.xy / vec2(_e355))) * 0.5f);
            let _e361 = screenShift[1u];
            screenShift[1u] = -(_e361);
            let _e364 = screenShift;
            let _e365 = uv_1;
            uv_1 = (_e365 + _e364);
        }
    }
    let _e367 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e367));
    let _e372 = uv_1;
    let _e373 = size;
    let _e376 = limit;
    let _e378 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e372, (vec2(0.5f) / _e373), _e376));
    c_2 = _e378.xyz;
    let _e380 = (*roughness);
    let _e381 = (*roughness);
    let _e385 = size[1u];
    blurTexels = (((_e380 * _e381) * 0.02f) * _e385);
    let _e387 = blurTexels;
    if (_e387 >= 1f) {
        let _e389 = blurTexels;
        let _e390 = size;
        step_ = (vec2(_e389) / _e390);
        let _e393 = uv_1;
        let _e395 = step_[0u];
        let _e397 = step_[1u];
        let _e400 = size;
        let _e403 = limit;
        let _e405 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e393 + vec2<f32>(_e395, _e397)), (vec2(0.5f) / _e400), _e403));
        let _e407 = c_2;
        c_2 = (_e407 + _e405.xyz);
        let _e409 = uv_1;
        let _e411 = step_[0u];
        let _e414 = step_[1u];
        let _e417 = size;
        let _e420 = limit;
        let _e422 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e409 + vec2<f32>(-(_e411), _e414)), (vec2(0.5f) / _e417), _e420));
        let _e424 = c_2;
        c_2 = (_e424 + _e422.xyz);
        let _e426 = uv_1;
        let _e428 = step_[0u];
        let _e430 = step_[1u];
        let _e434 = size;
        let _e437 = limit;
        let _e439 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e426 + vec2<f32>(_e428, -(_e430))), (vec2(0.5f) / _e434), _e437));
        let _e441 = c_2;
        c_2 = (_e441 + _e439.xyz);
        let _e443 = uv_1;
        let _e444 = step_;
        let _e446 = size;
        let _e449 = limit;
        let _e451 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e443 - _e444), (vec2(0.5f) / _e446), _e449));
        let _e453 = c_2;
        c_2 = (_e453 + _e451.xyz);
        let _e455 = c_2;
        c_2 = (_e455 * 0.2f);
    }
    let _e458 = surfaceMode[1u];
    if (_e458 > 0.5f) {
        let _e460 = c_2;
        local_1 = _e460;
    } else {
        let _e461 = c_2;
        param = _e461;
        let _e462 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e462;
    }
    let _e463 = local_1;
    return _e463;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e287 = unnamed_1.hazeColors[1i];
    let _e289 = (*light);
    let _e292 = (*light);
    return (_e287.xyz * ((0.42f * pow(_e289, 38f)) + (0.29f * pow(_e292, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e288 = unnamed.sun;
    let _e291 = unnamed.sun;
    if (dot(_e288.xyz, _e291.xyz) > 0.00000000000000000001f) {
        let _e295 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e295, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e299 = local_2;
    away = _e299;
    let _e301 = unnamed.fog;
    let _e305 = unnamed_1.hazeColors[0i];
    let _e307 = away;
    return mix(_e301.xyz, _e305.xyz, vec3(_e307));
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

    let _e295 = unnamed.fog[3u];
    if (_e295 <= 0f) {
        let _e297 = (*c_3);
        return _e297;
    }
    let _e298 = world_1;
    let _e300 = unnamed.camera;
    path = (_e298 - _e300.xyz);
    let _e303 = path;
    dist = length(_e303);
    let _e305 = path;
    let _e306 = dist;
    let _e311 = unnamed.sun;
    light_2 = max(0f, dot((_e305 / vec3(max(_e306, 0.001f))), _e311.xyz));
    let _e317 = unnamed.fog[3u];
    let _e319 = dist;
    let _e324 = world_1[1u];
    air = (1f - exp(((-(_e317) * max(0f, (_e319 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e324 * 0.05f)), 0f, 1f))))));
    let _e333 = light_2;
    param_1 = _e333;
    let _e334 = hazeColor_u0028_f1_u003b((&param_1));
    let _e335 = light_2;
    param_2 = _e335;
    let _e336 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e334 + _e336);
    let _e338 = (*c_3);
    let _e339 = airColor;
    param_3 = _e339;
    let _e340 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e341 = air;
    return mix(_e338, _e340, vec3(_e341));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e288 = unnamed_1.bakedLight[0i];
    let _e291 = (*x);
    let _e292 = (*y);
    let _e295 = textureLoad(environmentMapTexture, (vec2<i32>(_e288.xy) + vec2<i32>(_e291, _e292)), 0i);
    return _e295;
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
    var phi_3294_: bool;
    var phi_3301_: bool;

    let _e307 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e307.xyz);
    phi_3294_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e314 = unnamed_1.bakedLight[0i][2u];
        phi_3294_ = (_e314 < 0.5f);
    }
    let _e317 = phi_3294_;
    phi_3301_ = _e317;
    if !(_e317) {
        let _e320 = count[0u];
        phi_3301_ = (_e320 < 1i);
    }
    let _e323 = phi_3301_;
    if _e323 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e324 = world_1;
    let _e327 = unnamed_1.bakedLight[1i];
    let _e332 = unnamed_1.bakedLight[2i];
    cell = ((_e324 - _e327.xyz) / _e332.xyz);
    let _e335 = count;
    last = vec3<f32>((_e335 - vec3(1i)));
    let _e339 = cell;
    let _e341 = cell;
    let _e342 = last;
    beyond = max(-(_e339), (_e341 - _e342));
    let _e346 = beyond[0u];
    let _e348 = beyond[1u];
    let _e350 = beyond[2u];
    if (max(_e346, max(_e348, _e350)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e354 = cell;
    let _e358 = last;
    at = vec3<i32>(clamp(floor((_e354 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e358));
    let _e364 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e364) / 8i);
    let _e368 = at[2u];
    let _e370 = count[1u];
    let _e373 = at[1u];
    let _e376 = count[0u];
    let _e379 = at[0u];
    index = ((((_e368 * _e370) + _e373) * _e376) + _e379);
    let _e381 = index;
    let _e382 = columns;
    x_1 = ((_e381 - (i32(floor((f32(_e381) / f32(_e382)))) * _e382)) * 8i);
    let _e394 = unnamed_1.bakedLight[1i][3u];
    let _e396 = index;
    let _e397 = columns;
    y_1 = (i32(_e394) + ((_e396 / _e397) * 9i));
    let _e401 = x_1;
    param_4 = (_e401 + 3i);
    let _e403 = y_1;
    param_5 = _e403;
    let _e404 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_4), (&param_5));
    if (_e404.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e407 = (*n_1);
    across = vec4<f32>(1f, _e407.x, _e407.y, _e407.z);
    let _e412 = x_1;
    param_6 = _e412;
    let _e413 = y_1;
    param_7 = _e413;
    let _e414 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_6), (&param_7));
    let _e415 = across;
    let _e417 = x_1;
    param_8 = (_e417 + 1i);
    let _e419 = y_1;
    param_9 = _e419;
    let _e420 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_8), (&param_9));
    let _e421 = across;
    let _e423 = x_1;
    param_10 = (_e423 + 2i);
    let _e425 = y_1;
    param_11 = _e425;
    let _e426 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_10), (&param_11));
    let _e427 = across;
    light_3 = vec3<f32>(dot(_e414, _e415), dot(_e420, _e421), dot(_e426, _e427));
    let _e430 = light_3;
    let _e434 = unnamed_1.skyLight[1i];
    let _e439 = unnamed.sun[3u];
    param_12 = ((max(_e430, vec3<f32>(0f, 0f, 0f)) * _e434.xyz) * _e439);
    let _e441 = linearToSrgb_u0028_vf3_u003b((&param_12));
    return _e441;
}

fn debugDraw_u0028_() -> i32 {
    let _e285 = mapRegion_1[3u];
    return (i32(_e285) >> u32(10i));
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
    let _e299 = (*view);
    if (_e299 == 1i) {
        let _e301 = (*base);
        param_13 = _e301;
        let _e302 = linearToSrgb_u0028_vf3_u003b((&param_13));
        c_4 = _e302;
    } else {
        let _e303 = (*view);
        if (_e303 == 2i) {
            let _e305 = (*n_2);
            c_4 = clamp(((_e305 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e312 = (*view);
            if (_e312 == 3i) {
                let _e314 = (*roughness_1);
                c_4 = vec3(_e314);
            } else {
                let _e316 = (*view);
                if (_e316 == 4i) {
                    let _e318 = world_1;
                    let _e320 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e318, _e320.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e329 = (*view);
                    if (_e329 == 5i) {
                        let _e331 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e331 + 1i)) * 10368889u) & 16777215u);
                        let _e336 = id;
                        let _e340 = id;
                        let _e345 = id;
                        c_4 = (vec3<f32>(f32((_e336 >> u32(16i))), f32(((_e340 >> u32(8i)) & 255u)), f32((_e345 & 255u))) / vec3(255f));
                    } else {
                        let _e351 = (*view);
                        if (_e351 == 6i) {
                            let _e353 = (*direct);
                            param_14 = _e353;
                            let _e354 = linearToSrgb_u0028_vf3_u003b((&param_14));
                            c_4 = _e354;
                        } else {
                            let _e355 = (*view);
                            if (_e355 == 7i) {
                                let _e357 = (*indirect);
                                param_15 = _e357;
                                let _e358 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                c_4 = _e358;
                            } else {
                                let _e359 = (*view);
                                if (_e359 == 8i) {
                                    let _e361 = (*reflection);
                                    param_16 = _e361;
                                    let _e362 = linearToSrgb_u0028_vf3_u003b((&param_16));
                                    c_4 = _e362;
                                } else {
                                    let _e363 = (*view);
                                    if (_e363 == 9i) {
                                        let _e365 = (*shadow);
                                        c_4 = vec3(_e365);
                                    } else {
                                        let _e367 = (*view);
                                        if (_e367 == 12i) {
                                            let _e369 = (*n_2);
                                            param_17 = _e369;
                                            let _e370 = nearestProbe_u0028_vf3_u003b((&param_17));
                                            c_4 = _e370;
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
    let _e371 = c_4;
    return vec4<f32>(_e371.x, _e371.y, _e371.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e290 = unnamed_1.rainMap[2i][1u];
    side = i32(_e290);
    let _e292 = side;
    let _e294 = (*at_1);
    (*at_1) = (_e294 & vec2((_e292 - 1i)));
    let _e297 = (*layer);
    let _e298 = side;
    let _e304 = (*at_1)[0u];
    let _e309 = (*at_1)[1u];
    let _e311 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e297 * (_e298 >> u32(2i)))) + (_e304 >> u32(2i))), _e309), 0i);
    let _e313 = (*at_1)[0u];
    let _e314 = (_e313 & 3i);
    return select(select(select(_e311[0i], _e311[1i], (1i == _e314)), _e311[2i], (2i == _e314)), _e311[3i], (3i == _e314));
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
    var phi_2368_: bool;

    let _e305 = (*layer_1);
    if (_e305 == 0i) {
        let _e310 = unnamed_1.rainMap[2i][2u];
        local_3 = _e310;
    } else {
        let _e314 = unnamed_1.rainMap[2i][3u];
        local_3 = _e314;
    }
    let _e315 = local_3;
    if (_e315 < 0.5f) {
        return 0f;
    }
    let _e317 = (*layer_1);
    let _e320 = unnamed_1.rainMap[_e317];
    window = _e320;
    let _e321 = (*p);
    let _e323 = window;
    let _e326 = (*p)[1u];
    let _e332 = unnamed_1.rainMap[2i][0u];
    let _e335 = (*n_3);
    at_2 = ((((_e321.xz + (_e323.zw * _e326)) / vec2(_e332)) + (_e335.xz * 1.5f)) - vec2(0.5f));
    let _e342 = (*p)[1u];
    let _e346 = unnamed_1.rainMap[2i][0u];
    let _e349 = (*n_3)[1u];
    height = (_e342 + ((1.5f * _e346) * _e349));
    let _e352 = at_2;
    first = floor(_e352);
    let _e354 = first;
    let _e355 = window;
    inside = (_e354 - _e355.xy);
    let _e358 = inside;
    let _e360 = any((_e358 < vec2<f32>(0f, 0f)));
    phi_2368_ = _e360;
    if !(_e360) {
        let _e362 = inside;
        let _e366 = unnamed_1.rainMap[2i][1u];
        phi_2368_ = any((_e362 >= vec2((_e366 - 1f))));
    }
    let _e372 = phi_2368_;
    if _e372 {
        return 0f;
    }
    let _e373 = first;
    texel = vec2<i32>(_e373);
    let _e375 = at_2;
    let _e376 = first;
    f = (_e375 - _e376);
    let _e378 = texel;
    param_18 = _e378;
    let _e379 = (*layer_1);
    param_19 = _e379;
    let _e380 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_18), (&param_19));
    let _e381 = texel;
    param_20 = (_e381 + vec2<i32>(1i, 0i));
    let _e383 = (*layer_1);
    param_21 = _e383;
    let _e384 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_20), (&param_21));
    let _e385 = texel;
    param_22 = (_e385 + vec2<i32>(0i, 1i));
    let _e387 = (*layer_1);
    param_23 = _e387;
    let _e388 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_22), (&param_23));
    let _e389 = texel;
    param_24 = (_e389 + vec2<i32>(1i, 1i));
    let _e391 = (*layer_1);
    param_25 = _e391;
    let _e392 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_24), (&param_25));
    above = vec4<f32>(_e380, _e384, _e388, _e392);
    let _e394 = above;
    let _e395 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e394 > vec4(_e395)));
    let _e400 = covered[0u];
    let _e402 = covered[1u];
    let _e404 = f[0u];
    let _e407 = covered[2u];
    let _e409 = covered[3u];
    let _e411 = f[0u];
    let _e414 = f[1u];
    return mix(mix(_e400, _e402, _e404), mix(_e407, _e409, _e411), _e414);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e288 = (*v_1);
    let _e289 = (*v_1);
    length2_ = dot(_e288, _e289);
    let _e291 = length2_;
    if (_e291 > 0.00000000000000000001f) {
        let _e293 = (*v_1);
        let _e294 = length2_;
        local_4 = (_e293 * inverseSqrt(_e294));
    } else {
        let _e297 = (*fallback);
        local_4 = _e297;
    }
    let _e298 = local_4;
    return _e298;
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

    let _e298 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e298);
    let _e302 = unnamed_1.weatherData[2i];
    let _e307 = unnamed_1.weatherData[3i][3u];
    slant = (_e302.xy / vec2(max(_e307, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e311 = i;
        if (_e311 < 8i) {
            let _e313 = i;
            let _e314 = count_1;
            if (_e313 >= _e314) {
                break;
            }
            let _e316 = i;
            let _e321 = unnamed_1.weatherData[(4i + (2i * _e316))];
            lo = _e321.xyz;
            let _e323 = i;
            let _e328 = unnamed_1.weatherData[(5i + (2i * _e323))];
            hi = _e328.xyz;
            let _e331 = lo[1u];
            let _e333 = (*p_1)[1u];
            h = (_e331 - _e333);
            let _e335 = h;
            if (_e335 < 0f) {
                continue;
            }
            let _e337 = (*p_1);
            let _e339 = slant;
            let _e340 = h;
            q = (_e337.xz - (_e339 * _e340));
            let _e344 = q[0u];
            let _e346 = lo[0u];
            let _e349 = hi[0u];
            let _e351 = q[0u];
            let _e355 = q[1u];
            let _e357 = lo[2u];
            let _e360 = hi[2u];
            let _e362 = q[1u];
            inside_1 = min(min((_e344 - _e346), (_e349 - _e351)), min((_e355 - _e357), (_e360 - _e362)));
            let _e366 = h;
            edge = (0.08f + (0.03f * _e366));
            let _e369 = cover;
            let _e370 = edge;
            let _e372 = edge;
            let _e373 = inside_1;
            cover = max(_e369, smoothstep(-(_e370), _e372, _e373));
            continue;
        } else {
            break;
        }
        continuing {
            let _e376 = i;
            i = (_e376 + 1i);
        }
    }
    let _e378 = cover;
    return _e378;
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

    let _e300 = unnamed_1.weatherData[1i][2u];
    flash = _e300;
    let _e301 = flash;
    if (NO_WEATHER || (_e301 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e304 = world_1;
    param_26 = _e304;
    let _e305 = shelterCover_u0028_vf3_u003b((&param_26));
    let _e306 = surfaceNormal_1;
    param_27 = _e306;
    param_28 = vec3<f32>(0f, 1f, 0f);
    let _e307 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    let _e308 = world_1;
    param_29 = _e308;
    param_30 = _e307;
    param_31 = 0i;
    let _e309 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_29), (&param_30), (&param_31));
    cover_1 = max(_e305, _e309);
    let _e311 = cover_1;
    open = (1f - (0.75f * _e311));
    let _e314 = flash;
    let _e315 = open;
    let _e319 = unnamed_1.weatherData[3i];
    let _e322 = (*base_1);
    let _e324 = (*metallic);
    let _e327 = (*ao);
    let _e330 = (*n_4)[1u];
    return (((((_e319.xyz * (_e314 * _e315)) * _e322) * (1f - _e324)) * _e327) * (0.35f + (0.65f * max(_e330, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e286 = (*uv_2);
    let _e287 = (*pitch);
    let _e292 = (*pitch);
    return ((vec2(1f) + (_e286 * (_e287 - 2f))) / vec2(_e292));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2904_: bool;

    let _e286 = (*ray_1);
    a = abs(_e286);
    let _e289 = a[0u];
    let _e291 = a[1u];
    let _e292 = (_e289 >= _e291);
    phi_2904_ = _e292;
    if _e292 {
        let _e294 = a[0u];
        let _e296 = a[2u];
        phi_2904_ = (_e294 >= _e296);
    }
    let _e299 = phi_2904_;
    if _e299 {
        let _e301 = (*ray_1)[0u];
        return select(1i, 0i, (_e301 >= 0f));
    }
    let _e305 = a[1u];
    let _e307 = a[2u];
    if (_e305 >= _e307) {
        let _e310 = (*ray_1)[1u];
        return select(3i, 2i, (_e310 >= 0f));
    }
    let _e314 = (*ray_1)[2u];
    return select(5i, 4i, (_e314 >= 0f));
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

    let _e294 = (*d_1);
    param_32 = _e294;
    let _e295 = pointFace_u0028_vf3_u003b((&param_32));
    face = _e295;
    let _e296 = face;
    if (_e296 < 2i) {
        let _e298 = face;
        if (_e298 == 0i) {
            let _e301 = (*d_1)[2u];
            local_5 = -(_e301);
        } else {
            let _e304 = (*d_1)[2u];
            local_5 = _e304;
        }
        let _e305 = local_5;
        let _e307 = (*d_1)[1u];
        let _e311 = (*d_1)[0u];
        st = (vec2<f32>(_e305, -(_e307)) / vec2(abs(_e311)));
    } else {
        let _e315 = face;
        if (_e315 < 4i) {
            let _e318 = (*d_1)[0u];
            let _e319 = face;
            if (_e319 == 2i) {
                let _e322 = (*d_1)[2u];
                local_6 = _e322;
            } else {
                let _e324 = (*d_1)[2u];
                local_6 = -(_e324);
            }
            let _e326 = local_6;
            let _e329 = (*d_1)[1u];
            st = (vec2<f32>(_e318, _e326) / vec2(abs(_e329)));
        } else {
            let _e333 = face;
            if (_e333 == 4i) {
                let _e336 = (*d_1)[0u];
                local_7 = _e336;
            } else {
                let _e338 = (*d_1)[0u];
                local_7 = -(_e338);
            }
            let _e340 = local_7;
            let _e342 = (*d_1)[1u];
            let _e346 = (*d_1)[2u];
            st = (vec2<f32>(_e340, -(_e342)) / vec2(abs(_e346)));
        }
    }
    let _e350 = face;
    let _e353 = st;
    param_33 = ((_e353 * 0.5f) + vec2(0.5f));
    let _e357 = (*pitch_1);
    param_34 = _e357;
    let _e358 = innerTile_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    return (vec2<f32>(f32(_e350), 0f) + _e358);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_35: vec3<f32>;
    var param_36: f32;

    let _e293 = unnamed_1.localLights[0i][2u];
    c_5 = _e293;
    let _e297 = unnamed_1.localLights[0i][3u];
    s = _e297;
    let _e298 = c_5;
    let _e300 = (*direction)[0u];
    let _e302 = s;
    let _e304 = (*direction)[2u];
    let _e308 = (*direction)[1u];
    let _e309 = s;
    let _e311 = (*direction)[0u];
    let _e313 = c_5;
    let _e315 = (*direction)[2u];
    param_35 = vec3<f32>(((_e298 * _e300) - (_e302 * _e304)), _e308, ((_e309 * _e311) + (_e313 * _e315)));
    let _e319 = (*pitch_2);
    param_36 = _e319;
    let _e320 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_35), (&param_36));
    return _e320;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e287 = (*face_1);
    let _e288 = (*layer_2);
    let _e293 = (*grid);
    let _e295 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e287 + vec2<f32>(0f, (6f + (8f * _e288)))) / _e293), 0f);
    return _e295.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e291 = (*roughness_2);
    row = (_e291 * 5f);
    let _e293 = (*face_2);
    let _e294 = row;
    let _e296 = (*layer_3);
    lo_1 = (_e293 + vec2<f32>(0f, (floor(_e294) + (8f * _e296))));
    let _e301 = (*face_2);
    let _e302 = row;
    let _e304 = (*layer_3);
    hi_1 = (_e301 + vec2<f32>(0f, (ceil(_e302) + (8f * _e304))));
    let _e309 = lo_1;
    let _e310 = (*grid_1);
    let _e312 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e309 / _e310), 0f);
    let _e314 = hi_1;
    let _e315 = (*grid_1);
    let _e317 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e314 / _e315), 0f);
    let _e319 = row;
    return mix(_e312.xyz, _e317.xyz, vec3(fract(_e319)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e294 = (*i_1);
    let _e299 = unnamed_1.reflectionData[(4i + (2i * _e294))];
    center = _e299.xyz;
    let _e301 = (*i_1);
    let _e306 = unnamed_1.reflectionData[(5i + (2i * _e301))];
    extents = _e306.xyz;
    let _e308 = center;
    let _e309 = extents;
    let _e311 = (*p_2);
    low = ((_e308 - _e309) - _e311);
    let _e313 = center;
    let _e314 = extents;
    let _e316 = (*p_2);
    high = ((_e313 + _e314) - _e316);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e318 = axis;
        if (_e318 < 3i) {
            let _e320 = axis;
            let _e322 = (*r)[_e320];
            if (abs(_e322) >= 0.000001f) {
                let _e325 = t;
                let _e326 = axis;
                let _e328 = low[_e326];
                let _e329 = axis;
                let _e331 = (*r)[_e329];
                let _e333 = axis;
                let _e335 = high[_e333];
                let _e336 = axis;
                let _e338 = (*r)[_e336];
                t = min(_e325, max((_e328 / _e331), (_e335 / _e338)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e342 = axis;
            axis = (_e342 + 1i);
        }
    }
    let _e344 = t;
    if (_e344 < 100000000000000000000000000000f) {
        let _e346 = (*p_2);
        let _e347 = (*r);
        let _e348 = t;
        let _e352 = center;
        local_8 = ((_e346 + (_e347 * max(_e348, 0f))) - _e352);
    } else {
        let _e354 = (*r);
        local_8 = _e354;
    }
    let _e355 = local_8;
    return _e355;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e291 = (*i_2);
    let _e296 = unnamed_1.reflectionData[(4i + (2i * _e291))];
    shape = _e296;
    let _e297 = (*i_2);
    let _e302 = unnamed_1.reflectionData[(5i + (2i * _e297))];
    size_1 = _e302;
    let _e303 = size_1;
    let _e305 = (*p_3);
    let _e306 = shape;
    inside_2 = (_e303.xyz - abs((_e305 - _e306.xyz)));
    let _e312 = inside_2[0u];
    let _e314 = inside_2[1u];
    let _e316 = inside_2[2u];
    margin = min(_e312, min(_e314, _e316));
    let _e319 = margin;
    if (_e319 <= 0f) {
        return 0f;
    }
    let _e322 = shape[3u];
    if (_e322 > 0f) {
        let _e324 = margin;
        let _e326 = shape[3u];
        local_9 = min((_e324 / _e326), 1f);
    } else {
        local_9 = 1f;
    }
    let _e329 = local_9;
    return _e329;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e287 = (*d_2);
    a_1 = abs(_e287);
    let _e289 = (*d_2);
    let _e292 = a_1[0u];
    let _e294 = a_1[1u];
    let _e297 = a_1[2u];
    p_4 = (_e289.xy / vec2(((_e292 + _e294) + _e297)));
    let _e302 = (*d_2)[2u];
    if (_e302 < 0f) {
        let _e304 = p_4;
        let _e310 = p_4[0u];
        let _e314 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e304.yx)) * vec2<f32>(select(-1f, 1f, (_e310 >= 0f)), select(-1f, 1f, (_e314 >= 0f))));
    }
    let _e319 = p_4;
    return ((_e319 * 0.5f) + vec2(0.5f));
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

    let _e332 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e332.xyz);
    let _e336 = count_2[0u];
    if (_e336 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e340 = unnamed_1.bakedLight[2i];
    spacing = _e340.xyz;
    let _e342 = count_2;
    last_1 = vec3<f32>((_e342 - vec3(1i)));
    let _e346 = world_1;
    let _e349 = unnamed_1.bakedLight[1i];
    let _e352 = spacing;
    cell_1 = ((_e346 - _e349.xyz) / _e352);
    let _e354 = cell_1;
    let _e356 = cell_1;
    let _e357 = last_1;
    beyond_1 = max(max(-(_e354), (_e356 - _e357)), vec3<f32>(0f, 0f, 0f));
    let _e362 = beyond_1[0u];
    let _e364 = beyond_1[1u];
    let _e366 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e362, max(_e364, _e366)))), 1f);
    let _e372 = inside_3;
    if (_e372 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e375 = spacing[0u];
    let _e377 = spacing[1u];
    let _e379 = spacing[2u];
    nearest = min(_e375, min(_e377, _e379));
    let _e382 = world_1;
    let _e383 = (*n_5);
    let _e385 = (*v_2);
    let _e389 = nearest;
    from_ = (_e382 + ((((_e383 * 0.6f) + (_e385 * 0.4f)) * 0.25f) * _e389));
    let _e392 = cell_1;
    let _e394 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e392), vec3<f32>(0f, 0f, 0f), _e394));
    let _e397 = cell_1;
    let _e398 = low_1;
    part = clamp((_e397 - vec3<f32>(_e398)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e405 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e405) / 8i);
    let _e408 = (*n_5);
    across_1 = vec4<f32>(1f, _e408.x, _e408.y, _e408.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e413 = i_3;
        if (_e413 < 8i) {
            let _e415 = i_3;
            let _e417 = i_3;
            let _e421 = i_3;
            corner = vec3<i32>((_e415 & 1i), ((_e417 >> u32(1i)) & 1i), (_e421 >> u32(2i)));
            let _e425 = part;
            let _e428 = part;
            let _e429 = corner;
            share = mix((vec3(1f) - _e425), _e428, vec3<f32>(_e429));
            let _e433 = share[0u];
            let _e435 = share[1u];
            let _e438 = share[2u];
            weight = ((_e433 * _e435) * _e438);
            let _e440 = weight;
            if (_e440 < 0.0001f) {
                continue;
            }
            let _e442 = low_1;
            let _e443 = corner;
            let _e445 = count_2;
            at_3 = min((_e442 + _e443), (_e445 - vec3(1i)));
            let _e450 = at_3[2u];
            let _e452 = count_2[1u];
            let _e455 = at_3[1u];
            let _e458 = count_2[0u];
            let _e461 = at_3[0u];
            index_1 = ((((_e450 * _e452) + _e455) * _e458) + _e461);
            let _e463 = index_1;
            let _e464 = columns_1;
            x_2 = ((_e463 - (i32(floor((f32(_e463) / f32(_e464)))) * _e464)) * 8i);
            let _e476 = unnamed_1.bakedLight[1i][3u];
            let _e478 = index_1;
            let _e479 = columns_1;
            y_2 = (i32(_e476) + ((_e478 / _e479) * 9i));
            let _e485 = unnamed_1.bakedLight[1i];
            let _e487 = at_3;
            let _e489 = spacing;
            probe = (_e485.xyz + (vec3<f32>(_e487) * _e489));
            let _e492 = probe;
            let _e493 = world_1;
            param_37 = (_e492 - _e493);
            let _e495 = (*n_5);
            param_38 = _e495;
            let _e496 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_37), (&param_38));
            let _e497 = (*n_5);
            facing = ((0.5f * dot(_e496, _e497)) + 0.5f);
            let _e501 = facing;
            let _e502 = facing;
            let _e505 = weight;
            weight = (_e505 * ((_e501 * _e502) + 0.05f));
            let _e507 = from_;
            let _e508 = probe;
            away_1 = (_e507 - _e508);
            let _e510 = away_1;
            range = length(_e510);
            let _e512 = x_2;
            let _e514 = y_2;
            let _e520 = away_1;
            param_39 = _e520;
            let _e521 = (*n_5);
            param_40 = _e521;
            let _e522 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_39), (&param_40));
            param_41 = _e522;
            let _e523 = octahedral_u0028_vf3_u003b((&param_41));
            tile = ((vec2<f32>(f32(_e512), f32((_e514 + 1i))) + vec2(1f)) + (_e523 * 6f));
            let _e528 = unnamed_1.bakedLight[0i];
            let _e530 = tile;
            let _e532 = textureDimensions(environmentMapTexture, 0i);
            let _e536 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e528.xy + _e530) / vec2<f32>(vec2<i32>(_e532))), 0f);
            moments = _e536.xy;
            let _e538 = range;
            let _e540 = moments[0u];
            if (_e538 > _e540) {
                let _e543 = moments[1u];
                let _e545 = moments[0u];
                let _e547 = moments[0u];
                variance = abs((_e543 - (_e545 * _e547)));
                let _e551 = range;
                let _e553 = moments[0u];
                past = (_e551 - _e553);
                let _e555 = variance;
                let _e556 = variance;
                let _e557 = past;
                let _e558 = past;
                seen = (_e555 / max((_e556 + (_e557 * _e558)), 0.00000001f));
                let _e563 = seen;
                let _e564 = seen;
                let _e566 = seen;
                let _e569 = weight;
                weight = (_e569 * max(((_e563 * _e564) * _e566), 0.0001f));
            }
            let _e571 = x_2;
            param_42 = (_e571 + 3i);
            let _e573 = y_2;
            param_43 = _e573;
            let _e574 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_42), (&param_43));
            if (_e574.x < 0.5f) {
                let _e577 = weight;
                weight = (_e577 * 0.001f);
            }
            let _e579 = weight;
            let _e580 = x_2;
            param_44 = _e580;
            let _e581 = y_2;
            param_45 = _e581;
            let _e582 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_44), (&param_45));
            let _e583 = across_1;
            let _e585 = x_2;
            param_46 = (_e585 + 1i);
            let _e587 = y_2;
            param_47 = _e587;
            let _e588 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_46), (&param_47));
            let _e589 = across_1;
            let _e591 = x_2;
            param_48 = (_e591 + 2i);
            let _e593 = y_2;
            param_49 = _e593;
            let _e594 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_48), (&param_49));
            let _e595 = across_1;
            let _e600 = light_4;
            light_4 = (_e600 + (max(vec3<f32>(dot(_e582, _e583), dot(_e588, _e589), dot(_e594, _e595)), vec3<f32>(0f, 0f, 0f)) * _e579));
            let _e602 = weight;
            let _e603 = total;
            total = (_e603 + _e602);
            continue;
        } else {
            break;
        }
        continuing {
            let _e605 = i_3;
            i_3 = (_e605 + 1i);
        }
    }
    let _e607 = light_4;
    let _e608 = total;
    let _e611 = (_e607 / vec3(max(_e608, 0.000000000001f)));
    let _e612 = inside_3;
    return vec4<f32>(_e611.x, _e611.y, _e611.z, _e612);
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

    let _e298 = lightmapCoord_1[2u];
    chart = i32((_e298 + 0.5f));
    let _e304 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e304);
    let _e306 = chart;
    let _e307 = width;
    let _e318 = unnamed_1.bakedLight[2i][3u];
    let _e320 = chart;
    let _e321 = width;
    param_50 = (_e306 - (i32(floor((f32(_e306) / f32(_e307)))) * _e307));
    param_51 = (i32(_e318) + (_e320 / _e321));
    let _e324 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_50), (&param_51));
    place = _e324;
    let _e327 = unnamed_1.bakedLight[0i];
    let _e329 = place;
    let _e334 = lightmapCoord_1;
    let _e337 = place;
    at_4 = (((_e327.xy + _e329.xy) + vec2(0.5f)) + (clamp(_e334.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e337.zw - vec2(1f))));
    let _e343 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e343));
    let _e346 = at_4;
    let _e347 = size_2;
    let _e349 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e346 / _e347), 0f);
    light_5 = _e349.xyz;
    let _e351 = at_4;
    let _e355 = unnamed_1.bakedLight[0i][3u];
    let _e358 = size_2;
    let _e360 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e351 + vec2<f32>(0f, _e355)) / _e358), 0f);
    from_1 = _e360.xyz;
    let _e362 = from_1;
    let _e363 = surfaceNormal_1;
    param_52 = _e363;
    let _e364 = (*n_6);
    param_53 = _e364;
    let _e365 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    flatLight = (1f + max(dot(_e362, _e365), 0f));
    let _e369 = light_5;
    let _e370 = from_1;
    let _e371 = (*n_6);
    let _e374 = flatLight;
    return (_e369 * clamp(((1f + dot(_e370, _e371)) / _e374), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_5334_: bool;

    phi_5334_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e294 = unnamed_1.bakedLight[0i][2u];
        phi_5334_ = (_e294 < 0.5f);
    }
    let _e297 = phi_5334_;
    if _e297 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e300 = unnamed_1.skyLight[1i];
    let _e301 = _e300.xyz;
    let _e307 = lightmapCoord_1[2u];
    if (_e307 > -0.5f) {
        let _e309 = (*n_7);
        param_54 = _e309;
        let _e310 = lightmapLight_u0028_vf3_u003b((&param_54));
        local_10 = vec4<f32>(_e310.x, _e310.y, _e310.z, 1f);
    } else {
        let _e315 = (*n_7);
        param_55 = _e315;
        let _e316 = (*v_3);
        param_56 = _e316;
        let _e317 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
        local_10 = _e317;
    }
    let _e318 = local_10;
    return (vec4<f32>(_e301.x, _e301.y, _e301.z, 1f) * _e318);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4819_: bool;

    phi_4819_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e288 = unnamed_1.reflectionData[3i][0u];
        phi_4819_ = (_e288 < 0.5f);
    }
    let _e291 = phi_4819_;
    if _e291 {
        return 1f;
    }
    let _e292 = gl_FragCoord_1;
    let _e295 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e292.xy), 0i);
    return _e295.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e286 = (*ndc_1);
    uv_3 = ((_e286.xy * 0.5f) + vec2(0.5f));
    let _e292 = uv_3[1u];
    uv_3[1u] = (1f - _e292);
    let _e295 = uv_3;
    return _e295;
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
    var phi_4192_: bool;
    var phi_4199_: bool;
    var phi_4207_: bool;
    var phi_4214_: bool;
    var phi_4374_: bool;
    var phi_4395_: bool;

    let _e343 = unnamed_1.reflectionData[0i];
    settings = _e343;
    let _e346 = unnamed_1.reflectionData[1i];
    history = _e346;
    phi_4192_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e351 = unnamed_1.reflectionData[3i][1u];
        phi_4192_ = (_e351 < 0.5f);
    }
    let _e354 = phi_4192_;
    phi_4199_ = _e354;
    if !(_e354) {
        let _e357 = history[2u];
        phi_4199_ = (_e357 < 0.5f);
    }
    let _e360 = phi_4199_;
    phi_4207_ = _e360;
    if !(_e360) {
        let _e362 = (*roughness_3);
        let _e364 = history[0u];
        phi_4207_ = (_e362 >= _e364);
    }
    let _e367 = phi_4207_;
    phi_4214_ = _e367;
    if !(_e367) {
        let _e370 = settings[0u];
        phi_4214_ = (_e370 <= 0f);
    }
    let _e373 = phi_4214_;
    if _e373 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e374 = (*v_4);
    let _e376 = (*n_8);
    r_1 = reflect(-(_e374), _e376);
    let _e379 = history[0u];
    let _e382 = history[0u];
    let _e383 = (*roughness_3);
    let _e386 = r_1;
    let _e387 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e379), _e382, _e383)) * (1f - smoothstep(0.55f, 0.9f, dot(_e386, _e387))));
    let _e392 = fade;
    if (_e392 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e395 = settings[1u];
    reach_1 = _e395;
    let _e397 = settings[3u];
    thickness = _e397;
    let _e399 = settings[2u];
    steps = i32(_e399);
    let _e402 = unnamed.camera;
    let _e404 = world_1;
    eyeDistance = distance(_e402.xyz, _e404);
    let _e406 = world_1;
    let _e407 = (*n_8);
    let _e408 = eyeDistance;
    start = (_e406 + (_e407 * max(0.01f, (0.002f * _e408))));
    let _e415 = unnamed_1.reflectionMatrices[0i];
    let _e416 = start;
    origin = (_e415 * vec4<f32>(_e416.x, _e416.y, _e416.z, 1f));
    let _e424 = unnamed_1.reflectionMatrices[0i];
    let _e425 = r_1;
    along = (_e424 * vec4<f32>(_e425.x, _e425.y, _e425.z, 0f));
    let _e432 = history[1u];
    if (_e432 < 0f) {
        local_11 = 0f;
    } else {
        let _e434 = gl_FragCoord_1;
        let _e437 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e434.xy + vec2((5.588238f * _e437))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e445 = local_11;
    early = _e445;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e446 = k;
        if (_e446 <= 64i) {
            let _e448 = k;
            let _e449 = steps;
            if (_e448 > _e449) {
                break;
            }
            let _e451 = k;
            let _e453 = early;
            let _e455 = steps;
            f_1 = ((f32(_e451) - _e453) / f32(_e455));
            let _e458 = reach_1;
            let _e459 = f_1;
            let _e461 = f_1;
            t_1 = ((_e458 * _e459) * _e461);
            let _e463 = origin;
            let _e464 = along;
            let _e465 = t_1;
            clip = (_e463 + (_e464 * _e465));
            let _e469 = clip[3u];
            if (_e469 <= 0f) {
                break;
            }
            let _e471 = clip;
            let _e474 = clip[3u];
            ndc_2 = (_e471.xyz / vec3(_e474));
            let _e477 = ndc_2;
            let _e481 = any((abs(_e477.xy) > vec2<f32>(1f, 1f)));
            phi_4374_ = _e481;
            if !(_e481) {
                let _e484 = ndc_2[2u];
                phi_4374_ = (_e484 > 1f);
            }
            let _e487 = phi_4374_;
            if _e487 {
                break;
            }
            let _e488 = ndc_2;
            param_57 = _e488;
            let _e489 = historyUV_u0028_vf3_u003b((&param_57));
            let _e490 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e489, 0f);
            d_3 = _e490.x;
            let _e492 = d_3;
            let _e493 = (_e492 < 0.9999998f);
            phi_4395_ = _e493;
            if _e493 {
                let _e494 = d_3;
                let _e496 = ndc_2[2u];
                phi_4395_ = (_e494 < _e496);
            }
            let _e499 = phi_4395_;
            if _e499 {
                let _e502 = unnamed_1.reflectionMatrices[1i];
                let _e503 = ndc_2;
                let _e504 = _e503.xy;
                let _e505 = d_3;
                h_1 = (_e502 * vec4<f32>(_e504.x, _e504.y, _e505, 1f));
                let _e511 = unnamed.camera;
                let _e513 = start;
                let _e514 = r_1;
                let _e515 = t_1;
                let _e520 = unnamed.camera;
                let _e522 = h_1;
                let _e525 = h_1[3u];
                gap_1 = (distance(_e511.xyz, (_e513 + (_e514 * _e515))) - distance(_e520.xyz, (_e522.xyz / vec3(_e525))));
                let _e530 = gap_1;
                let _e531 = thickness;
                let _e532 = t_1;
                let _e533 = last_2;
                if (_e530 < (_e531 + (_e532 - _e533))) {
                    let _e537 = t_1;
                    found = _e537;
                    break;
                }
            }
            let _e538 = t_1;
            last_2 = _e538;
            continue;
        } else {
            break;
        }
        continuing {
            let _e539 = k;
            k = (_e539 + 1i);
        }
    }
    let _e541 = found;
    if (_e541 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e543 = last_2;
    lo_2 = _e543;
    let _e544 = found;
    hi_2 = _e544;
    k_1 = 0i;
    loop {
        let _e545 = k_1;
        if (_e545 < 6i) {
            let _e547 = lo_2;
            let _e548 = hi_2;
            mid = (0.5f * (_e547 + _e548));
            let _e551 = origin;
            let _e552 = along;
            let _e553 = mid;
            clip_1 = (_e551 + (_e552 * _e553));
            let _e556 = clip_1;
            let _e559 = clip_1[3u];
            ndc_3 = (_e556.xyz / vec3(_e559));
            let _e562 = ndc_3;
            param_58 = _e562;
            let _e563 = historyUV_u0028_vf3_u003b((&param_58));
            let _e564 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e563, 0f);
            d_4 = _e564.x;
            let _e566 = d_4;
            let _e568 = ndc_3[2u];
            if (_e566 < _e568) {
                let _e570 = mid;
                hi_2 = _e570;
            } else {
                let _e571 = mid;
                lo_2 = _e571;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e572 = k_1;
            k_1 = (_e572 + 1i);
        }
    }
    let _e574 = origin;
    let _e575 = along;
    let _e576 = hi_2;
    clip_2 = (_e574 + (_e575 * _e576));
    let _e579 = clip_2;
    let _e582 = clip_2[3u];
    ndc_4 = (_e579.xyz / vec3(_e582));
    let _e585 = ndc_4;
    param_59 = _e585;
    let _e586 = historyUV_u0028_vf3_u003b((&param_59));
    uv_4 = _e586;
    let _e587 = uv_4;
    let _e588 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e587, 0f);
    d_5 = _e588.x;
    let _e590 = d_5;
    if (_e590 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e594 = unnamed_1.reflectionMatrices[1i];
    let _e595 = ndc_4;
    let _e596 = _e595.xy;
    let _e597 = d_5;
    h_2 = (_e594 * vec4<f32>(_e596.x, _e596.y, _e597, 1f));
    let _e602 = h_2;
    let _e605 = h_2[3u];
    hit_1 = (_e602.xyz / vec3(_e605));
    let _e610 = unnamed_1.reflectionMatrices[2i];
    let _e611 = hit_1;
    before = (_e610 * vec4<f32>(_e611.x, _e611.y, _e611.z, 1f));
    let _e618 = before[3u];
    if (_e618 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e620 = before;
    let _e623 = before[3u];
    previous = (_e620.xyz / vec3(_e623));
    let _e626 = previous;
    if any((abs(_e626.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e631 = previous;
    param_60 = _e631;
    let _e632 = historyUV_u0028_vf3_u003b((&param_60));
    back = _e632;
    let _e633 = back;
    let _e634 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e633, 0f);
    pd = _e634.x;
    let _e636 = pd;
    if (_e636 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e640 = unnamed_1.reflectionMatrices[3i];
    let _e641 = previous;
    let _e642 = _e641.xy;
    let _e643 = pd;
    ph = (_e640 * vec4<f32>(_e642.x, _e642.y, _e643, 1f));
    let _e648 = thickness;
    let _e651 = unnamed.camera;
    let _e653 = hit_1;
    tolerance = max((0.5f * _e648), (0.02f * distance(_e651.xyz, _e653)));
    let _e657 = ph;
    let _e660 = ph[3u];
    let _e663 = hit_1;
    let _e665 = tolerance;
    if (distance((_e657.xyz / vec3(_e660)), _e663) > _e665) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e667 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e667));
    let _e670 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e670));
    let _e675 = back;
    let _e676 = size_3;
    let _e679 = limit_1;
    let _e681 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e675, (vec2(0.5f) / _e676), _e679), 0f);
    c_6 = _e681.xyz;
    let _e683 = (*roughness_3);
    let _e684 = (*roughness_3);
    let _e686 = hi_2;
    let _e689 = unnamed.camera;
    let _e691 = hit_1;
    spread = min((((_e683 * _e684) * _e686) / max(distance(_e689.xyz, _e691), 0.1f)), 0.05f);
    let _e696 = spread;
    let _e698 = size_3[1u];
    if ((_e696 * _e698) >= 1f) {
        let _e701 = spread;
        let _e703 = size_3[1u];
        let _e706 = size_3[0u];
        let _e708 = spread;
        o = vec2<f32>(((_e701 * _e703) / _e706), _e708);
        let _e710 = back;
        let _e711 = o;
        let _e713 = size_3;
        let _e716 = limit_1;
        let _e718 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e710 + _e711), (vec2(0.5f) / _e713), _e716), 0f);
        let _e720 = c_6;
        c_6 = (_e720 + _e718.xyz);
        let _e722 = back;
        let _e723 = o;
        let _e725 = size_3;
        let _e728 = limit_1;
        let _e730 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e722 - _e723), (vec2(0.5f) / _e725), _e728), 0f);
        let _e732 = c_6;
        c_6 = (_e732 + _e730.xyz);
        let _e734 = back;
        let _e736 = o[0u];
        let _e738 = o[1u];
        let _e742 = size_3;
        let _e745 = limit_1;
        let _e747 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e734 + vec2<f32>(_e736, -(_e738))), (vec2(0.5f) / _e742), _e745), 0f);
        let _e749 = c_6;
        c_6 = (_e749 + _e747.xyz);
        let _e751 = back;
        let _e753 = o[0u];
        let _e756 = o[1u];
        let _e759 = size_3;
        let _e762 = limit_1;
        let _e764 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e751 + vec2<f32>(-(_e753), _e756)), (vec2(0.5f) / _e759), _e762), 0f);
        let _e766 = c_6;
        c_6 = (_e766 + _e764.xyz);
        let _e768 = c_6;
        c_6 = (_e768 * 0.2f);
    }
    let _e771 = surfaceMode[1u];
    if (_e771 < 0.5f) {
        let _e773 = c_6;
        param_61 = _e773;
        let _e774 = srgbToLinear_u0028_vf3_u003b((&param_61));
        c_6 = _e774;
    }
    let _e777 = unnamed.sun[3u];
    let _e779 = c_6;
    c_6 = (_e779 / vec3(max(_e777, 0.000001f)));
    let _e782 = uv_4;
    let _e783 = uv_4;
    let _e787 = back;
    let _e788 = back;
    edge_1 = min(min(_e782, (vec2(1f) - _e783)), min(_e787, (vec2(1f) - _e788)));
    let _e793 = fade;
    let _e795 = edge_1[0u];
    let _e797 = edge_1[1u];
    confidence = (_e793 * smoothstep(0f, 0.06f, min(_e795, _e797)));
    let _e801 = hi_2;
    let _e802 = reach_1;
    let _e806 = confidence;
    confidence = (_e806 * (1f - smoothstep(0.75f, 1f, (_e801 / _e802))));
    let _e808 = c_6;
    let _e809 = max(_e808, vec3<f32>(0f, 0f, 0f));
    let _e810 = confidence;
    let _e812 = settings[0u];
    return vec4<f32>(_e809.x, _e809.y, _e809.z, (_e810 * _e812));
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

    let _e354 = unnamed_1.localLights[0i][1u];
    intensity = _e354;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e355 = (*n_9);
    param_62 = _e355;
    let _e356 = (*v_5);
    param_63 = _e356;
    let _e357 = (*roughness_4);
    param_64 = _e357;
    let _e358 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_62), (&param_63), (&param_64));
    traced = _e358;
    let _e359 = screenOcclusion_u0028_();
    let _e360 = (*ao_1);
    (*ao_1) = (_e360 * _e359);
    let _e362 = (*n_9);
    param_65 = _e362;
    let _e363 = (*v_5);
    param_66 = _e363;
    let _e364 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_65), (&param_66));
    baked = _e364;
    let _e365 = intensity;
    if (_e365 < 0f) {
        let _e367 = baked;
        let _e370 = baked[3u];
        let _e373 = (*base_2);
        let _e375 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e367.xyz, vec3(_e370)) * _e373) * (1f - _e375));
        let _e379 = traced[3u];
        if (_e379 > 0f) {
            let _e381 = (*n_9);
            let _e382 = (*v_5);
            nv = clamp(dot(_e381, _e382), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e385 = (*roughness_4);
            let _e386 = c0_;
            let _e388 = c1_;
            q_1 = ((_e386 * _e385) + _e388);
            let _e391 = q_1[0u];
            let _e393 = q_1[0u];
            let _e395 = nv;
            let _e400 = q_1[0u];
            let _e403 = q_1[1u];
            a004_ = ((min((_e391 * _e393), exp2((-9.28f * _e395))) * _e400) + _e403);
            let _e405 = a004_;
            let _e407 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e405) + _e407.zw);
            let _e410 = traced;
            let _e413 = traced[3u];
            let _e415 = (*base_2);
            let _e416 = (*metallic_1);
            let _e420 = ab[0u];
            let _e423 = ab[1u];
            let _e427 = (*ao_1);
            (*reflection_1) = (((_e410.xyz * _e413) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e415, vec3(_e416)) * _e420) + vec3(_e423))) * _e427);
        }
        let _e429 = ambient;
        let _e430 = (*ao_1);
        let _e432 = (*reflection_1);
        return ((_e429 * _e430) + _e432);
    }
    let _e437 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e437, 1f);
    let _e439 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e439));
    let _e442 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e442).x) / 6f);
    let _e450 = unnamed_1.bakedLight[3i][3u];
    if (_e450 > 0f) {
        let _e455 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e455;
        let _e456 = textureDimensions(environmentMapTexture, 0i);
        let _e459 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e456)) / vec2(_e459));
    }
    let _e462 = (*v_5);
    let _e464 = (*n_9);
    r_2 = reflect(-(_e462), _e464);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e469 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e469);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e471 = i_4;
        if (_e471 < 4i) {
            let _e473 = i_4;
            let _e474 = probes;
            let _e476 = rest;
            if ((_e473 >= _e474) || (_e476 <= 0f)) {
                break;
            }
            let _e479 = i_4;
            param_67 = _e479;
            let _e480 = world_1;
            param_68 = _e480;
            let _e481 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_67), (&param_68));
            let _e482 = rest;
            w = min(_e481, _e482);
            let _e484 = w;
            if (_e484 <= 0f) {
                continue;
            }
            let _e486 = w;
            let _e487 = i_4;
            let _e493 = unnamed_1.reflectionData[(5i + (2i * _e487))][3u];
            scale = (_e486 * _e493);
            let _e495 = scale;
            let _e496 = i_4;
            param_69 = _e496;
            let _e497 = world_1;
            param_70 = _e497;
            let _e498 = r_2;
            param_71 = _e498;
            let _e499 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71));
            param_72 = _e499;
            let _e500 = pitch_3;
            param_73 = _e500;
            let _e501 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
            let _e502 = i_4;
            param_74 = _e501;
            param_75 = f32((_e502 + 1i));
            let _e505 = (*roughness_4);
            param_76 = _e505;
            let _e506 = grid_2;
            param_77 = _e506;
            let _e507 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
            let _e509 = prefiltered;
            prefiltered = (_e509 + (_e507 * _e495));
            let _e511 = scale;
            let _e512 = (*n_9);
            param_78 = _e512;
            let _e513 = pitch_3;
            param_79 = _e513;
            let _e514 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
            let _e515 = i_4;
            param_80 = _e514;
            param_81 = f32((_e515 + 1i));
            let _e518 = grid_2;
            param_82 = _e518;
            let _e519 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
            let _e521 = irradianceOverPi;
            irradianceOverPi = (_e521 + (_e519 * _e511));
            let _e523 = w;
            let _e524 = rest;
            rest = (_e524 - _e523);
            continue;
        } else {
            break;
        }
        continuing {
            let _e526 = i_4;
            i_4 = (_e526 + 1i);
        }
    }
    let _e528 = rest;
    if (_e528 > 0f) {
        let _e530 = rest;
        let _e531 = intensity;
        let _e533 = r_2;
        param_83 = _e533;
        let _e534 = pitch_3;
        param_84 = _e534;
        let _e535 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_83), (&param_84));
        param_85 = _e535;
        param_86 = 0f;
        let _e536 = (*roughness_4);
        param_87 = _e536;
        let _e537 = grid_2;
        param_88 = _e537;
        let _e538 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_85), (&param_86), (&param_87), (&param_88));
        let _e540 = prefiltered;
        prefiltered = (_e540 + (_e538 * (_e530 * _e531)));
        let _e542 = rest;
        let _e543 = intensity;
        let _e545 = (*n_9);
        param_89 = _e545;
        let _e546 = pitch_3;
        param_90 = _e546;
        let _e547 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_89), (&param_90));
        param_91 = _e547;
        param_92 = 0f;
        let _e548 = grid_2;
        param_93 = _e548;
        let _e549 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_91), (&param_92), (&param_93));
        let _e551 = irradianceOverPi;
        irradianceOverPi = (_e551 + (_e549 * (_e542 * _e543)));
    }
    let _e554 = baked[3u];
    if (_e554 > 0f) {
        let _e556 = baked;
        let _e559 = irradianceOverPi;
        dark = min(1f, (dot(_e556.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e559, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e564 = dark;
        let _e566 = baked[3u];
        let _e568 = prefiltered;
        prefiltered = (_e568 * mix(1f, _e564, _e566));
        let _e570 = irradianceOverPi;
        let _e571 = baked;
        let _e574 = baked[3u];
        irradianceOverPi = mix(_e570, _e571.xyz, vec3(_e574));
    }
    let _e577 = prefiltered;
    let _e578 = traced;
    let _e581 = traced[3u];
    prefiltered = mix(_e577, _e578.xyz, vec3(_e581));
    let _e584 = (*n_9);
    let _e585 = (*v_5);
    let _e588 = (*roughness_4);
    param_94 = vec2<f32>(clamp(dot(_e584, _e585), 0f, 1f), _e588);
    let _e590 = pitch_3;
    param_95 = _e590;
    let _e591 = innerTile_u0028_vf2_u003b_f1_u003b((&param_94), (&param_95));
    lut = _e591;
    let _e592 = lut;
    let _e594 = grid_2;
    let _e596 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e592 + vec2<f32>(0f, 7f)) / _e594), 0f);
    ab_1 = _e596.xy;
    let _e598 = (*base_2);
    let _e599 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e598, vec3(_e599));
    let _e602 = f0_;
    let _e604 = ab_1[0u];
    let _e607 = ab_1[1u];
    f_2 = ((_e602 * _e604) + vec3(_e607));
    let _e610 = (*ao_1);
    let _e611 = prefiltered;
    let _e613 = f_2;
    (*reflection_1) = ((_e611 * _e610) * _e613);
    let _e615 = (*reflection_1);
    let _e616 = (*ao_1);
    let _e617 = irradianceOverPi;
    let _e619 = (*base_2);
    let _e621 = (*metallic_1);
    let _e624 = f_2;
    return (_e615 + ((((_e617 * _e616) * _e619) * (1f - _e621)) * (vec3(1f) - _e624)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e285 = (*index_2);
    let _e287 = (*index_2);
    let _e291 = textureLoad(localLightDataTexture, vec2<i32>((_e285 & 255i), (_e287 >> u32(8i))), 0i);
    return _e291;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;
    var param_99: i32;

    let _e293 = unnamed_1.localLights[0i][0u];
    let _e296 = (*tile_1);
    at_5 = ((4i * i32(_e293)) + (4i * _e296));
    let _e299 = at_5;
    param_96 = _e299;
    let _e300 = lightTexel_u0028_i1_u003b((&param_96));
    let _e301 = at_5;
    param_97 = (_e301 + 1i);
    let _e303 = lightTexel_u0028_i1_u003b((&param_97));
    let _e304 = at_5;
    param_98 = (_e304 + 2i);
    let _e306 = lightTexel_u0028_i1_u003b((&param_98));
    let _e307 = at_5;
    param_99 = (_e307 + 3i);
    let _e309 = lightTexel_u0028_i1_u003b((&param_99));
    return mat4x4<f32>(vec4<f32>(_e300.x, _e300.y, _e300.z, _e300.w), vec4<f32>(_e303.x, _e303.y, _e303.z, _e303.w), vec4<f32>(_e306.x, _e306.y, _e306.z, _e306.w), vec4<f32>(_e309.x, _e309.y, _e309.z, _e309.w));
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
    var local_12: i32;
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
    var a_2: f32;
    var b: f32;
    var c_7: f32;
    var d_6: f32;
    var phi_3128_: bool;
    var phi_3139_: bool;

    let _e319 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e319));
    let _e323 = size_4[0u];
    tile_2 = vec2((_e323 / 6f));
    let _e326 = (*setting);
    slot = (i32(_e326) - 1i);
    let _e330 = size_4[1u];
    let _e332 = tile_2[1u];
    rows = i32(((_e330 / _e332) + 0.5f));
    let _e336 = (*distanceToLight);
    let _e339 = tile_2[0u];
    footprint = ((2f * _e336) / _e339);
    let _e341 = (*spot);
    if _e341 {
        let _e342 = (*outerCos);
        let _e343 = (*outerCos);
        let _e348 = (*outerCos);
        let _e352 = footprint;
        footprint = (_e352 * min(1f, (sqrt(max(0f, (1f - (_e342 * _e343)))) / max(0.001f, _e348))));
    }
    let _e354 = surfaceNormal_1;
    param_100 = _e354;
    param_101 = vec3<f32>(0f, 1f, 0f);
    let _e355 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    normal = _e355;
    let _e356 = normal;
    let _e357 = (*l);
    nl = dot(_e356, _e357);
    let _e359 = nl;
    if (_e359 < 0f) {
        let _e361 = normal;
        normal = -(_e361);
    }
    let _e363 = world_1;
    let _e364 = footprint;
    let _e365 = normal;
    let _e366 = nl;
    let _e367 = nl;
    let _e373 = (*l);
    receiver = (_e363 + (((_e365 * sqrt(max(0f, (1f - (_e366 * _e367))))) + (_e373 * 0.125f)) * _e364));
    let _e378 = (*spot);
    if _e378 {
        local_12 = 0i;
    } else {
        let _e379 = receiver;
        let _e380 = (*position);
        param_102 = (_e379 - _e380);
        let _e382 = pointFace_u0028_vf3_u003b((&param_102));
        local_12 = _e382;
    }
    let _e383 = local_12;
    face_3 = _e383;
    let _e384 = slot;
    let _e385 = rows;
    let _e387 = face_3;
    let _e389 = slot;
    let _e390 = rows;
    cell_2 = vec2<i32>(((_e384 / _e385) + _e387), (_e389 - (i32(floor((f32(_e389) / f32(_e390)))) * _e390)));
    let _e400 = cell_2[1u];
    let _e403 = cell_2[0u];
    param_103 = ((6i * _e400) + _e403);
    let _e405 = localShadowMatrix_u0028_i1_u003b((&param_103));
    let _e406 = receiver;
    clip_3 = (_e405 * vec4<f32>(_e406.x, _e406.y, _e406.z, 1f));
    let _e413 = clip_3[3u];
    if (_e413 <= 0f) {
        return 1f;
    }
    let _e415 = clip_3;
    let _e418 = clip_3[3u];
    p_5 = (_e415.xyz / vec3(_e418));
    let _e422 = p_5[2u];
    let _e423 = (_e422 < 0f);
    phi_3128_ = _e423;
    if !(_e423) {
        let _e426 = p_5[2u];
        phi_3128_ = (_e426 > 1f);
    }
    let _e429 = phi_3128_;
    phi_3139_ = _e429;
    if !(_e429) {
        let _e431 = p_5;
        phi_3139_ = any((abs(_e431.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e437 = phi_3139_;
    if _e437 {
        return 1f;
    }
    let _e438 = p_5;
    uv_5 = ((_e438.xy * 0.5f) + vec2(0.5f));
    let _e444 = uv_5[1u];
    uv_5[1u] = (1f - _e444);
    let _e447 = uv_5;
    let _e448 = tile_2;
    texel_1 = ((_e447 * _e448) - vec2(0.5f));
    let _e452 = texel_1;
    first_1 = (floor(_e452) + vec2(0.5f));
    let _e456 = tile_2;
    let _e457 = cell_2;
    origin_1 = (_e456 * vec2<f32>(_e457));
    let _e460 = origin_1;
    let _e461 = first_1;
    let _e462 = tile_2;
    let _e467 = size_4;
    lo_3 = ((_e460 + clamp(_e461, vec2<f32>(0.5f, 0.5f), (_e462 - vec2(0.5f)))) / _e467);
    let _e469 = origin_1;
    let _e470 = first_1;
    let _e473 = tile_2;
    let _e478 = size_4;
    hi_3 = ((_e469 + clamp((_e470 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e473 - vec2(0.5f)))) / _e478);
    let _e480 = texel_1;
    f_3 = fract(_e480);
    let _e483 = p_5[2u];
    z = (_e483 - 0.0000005f);
    let _e485 = z;
    let _e486 = lo_3;
    let _e487 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e486, 0f);
    a_2 = step(_e485, _e487.x);
    let _e490 = z;
    let _e492 = hi_3[0u];
    let _e494 = lo_3[1u];
    let _e496 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e492, _e494), 0f);
    b = step(_e490, _e496.x);
    let _e499 = z;
    let _e501 = lo_3[0u];
    let _e503 = hi_3[1u];
    let _e505 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e501, _e503), 0f);
    c_7 = step(_e499, _e505.x);
    let _e508 = z;
    let _e509 = hi_3;
    let _e510 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e509, 0f);
    d_6 = step(_e508, _e510.x);
    let _e513 = a_2;
    let _e514 = b;
    let _e516 = f_3[0u];
    let _e518 = c_7;
    let _e519 = d_6;
    let _e521 = f_3[0u];
    let _e524 = f_3[1u];
    let _e526 = (*setting);
    return mix(mix(mix(_e513, _e514, _e516), mix(_e518, _e519, _e521), _e524), 1f, fract(_e526));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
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
    var local_13: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e308 = (*v_6);
    let _e309 = (*l_1);
    param_104 = (_e308 + _e309);
    let _e311 = (*n_10);
    param_105 = _e311;
    let _e312 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    h_3 = _e312;
    let _e313 = (*n_10);
    let _e314 = (*l_1);
    nl_1 = clamp(dot(_e313, _e314), 0f, 1f);
    let _e317 = (*n_10);
    let _e318 = (*v_6);
    nv_1 = clamp(dot(_e317, _e318), 0f, 1f);
    let _e321 = (*n_10);
    let _e322 = h_3;
    nh = clamp(dot(_e321, _e322), 0f, 1f);
    let _e325 = (*v_6);
    let _e326 = h_3;
    vh = clamp(dot(_e325, _e326), 0f, 1f);
    let _e329 = (*roughness_5);
    let _e330 = (*roughness_5);
    alpha = (_e329 * _e330);
    let _e332 = alpha;
    let _e333 = alpha;
    a2_ = (_e332 * _e333);
    let _e335 = nh;
    let _e336 = nh;
    let _e339 = a2_;
    let _e340 = nh;
    let _e342 = nh;
    f_4 = ((1f - (_e335 * _e336)) + ((_e339 * _e340) * _e342));
    let _e345 = a2_;
    let _e346 = f_4;
    let _e348 = f_4;
    distribution = (_e345 / ((3.1415927f * _e346) * _e348));
    let _e351 = nl_1;
    let _e352 = nv_1;
    let _e353 = nv_1;
    let _e355 = a2_;
    let _e358 = a2_;
    let _e362 = nv_1;
    let _e363 = nl_1;
    let _e364 = nl_1;
    let _e366 = a2_;
    let _e369 = a2_;
    smith = ((_e351 * sqrt((((_e352 * _e353) * (1f - _e355)) + _e358))) + (_e362 * sqrt((((_e363 * _e364) * (1f - _e366)) + _e369))));
    let _e374 = smith;
    if (_e374 > 0f) {
        let _e376 = (*highlight);
        let _e377 = distribution;
        let _e379 = smith;
        local_13 = ((_e376 * _e377) * (0.5f / _e379));
    } else {
        local_13 = 0f;
    }
    let _e382 = local_13;
    specular = _e382;
    let _e383 = vh;
    schlick = pow((1f - _e383), 5f);
    let _e386 = (*base_3);
    let _e389 = specular;
    let _e391 = schlick;
    dielectric = mix((_e386 / vec3(3.1415927f)), vec3(_e389), vec3((0.04f + (0.96f * _e391))));
    let _e396 = (*base_3);
    let _e397 = schlick;
    let _e400 = specular;
    metal = (mix(_e396, vec3<f32>(1f, 1f, 1f), vec3(_e397)) * _e400);
    let _e402 = nl_1;
    let _e404 = dielectric;
    let _e405 = metal;
    let _e406 = (*metallic_2);
    return (mix(_e404, _e405, vec3(_e406)) * (3.1415927f * _e402));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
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
    var local_14: vec3<f32>;
    var clearance: f32;
    var start_1: vec4<f32>;
    var k_2: i32;
    var t_2: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var center_1: vec2<f32>;
    var d_7: f32;
    var offset: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_2: vec3<f32>;
    var gap_2: f32;
    var phi_1451_: bool;
    var phi_1497_: bool;
    var phi_1629_: bool;
    var phi_1636_: bool;

    let _e317 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e317;
    let _e318 = reach_2;
    let _e320 = (NO_CONTACT_SHADOWS || (_e318 <= 0f));
    phi_1451_ = _e320;
    if !(_e320) {
        let _e322 = (*n_11);
        let _e323 = (*l_2);
        phi_1451_ = (dot(_e322, _e323) <= 0f);
    }
    let _e327 = phi_1451_;
    if _e327 {
        return 1f;
    }
    let _e328 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e328));
    let _e332 = unnamed_1.cameraViewProjection;
    let _e333 = (*p_6);
    origin_2 = (_e332 * vec4<f32>(_e333.x, _e333.y, _e333.z, 1f));
    let _e340 = unnamed_1.cameraViewProjection;
    let _e341 = (*l_2);
    let _e342 = reach_2;
    let _e343 = (_e341 * _e342);
    delta = (_e340 * vec4<f32>(_e343.x, _e343.y, _e343.z, 0f));
    let _e349 = origin_2;
    let _e350 = delta;
    end = (_e349 + _e350);
    let _e353 = origin_2[3u];
    let _e354 = (_e353 <= 0f);
    phi_1497_ = _e354;
    if !(_e354) {
        let _e357 = end[3u];
        phi_1497_ = (_e357 <= 0f);
    }
    let _e360 = phi_1497_;
    if _e360 {
        return 1f;
    }
    let _e361 = origin_2;
    let _e364 = origin_2[3u];
    screen = (_e361.xy / vec2(_e364));
    let _e367 = end;
    let _e370 = end[3u];
    let _e373 = screen;
    let _e375 = size_5;
    pixels = length((((_e367.xy / vec2(_e370)) - _e373) * (_e375 * 0.5f)));
    let _e379 = pixels;
    if (_e379 <= 1f) {
        return 1f;
    }
    let _e381 = pixels;
    weight_1 = smoothstep(1f, 4f, _e381);
    let _e383 = (*dpdx_);
    let _e384 = (*dpdy_);
    plane = cross(_e383, _e384);
    let _e386 = plane;
    let _e387 = plane;
    area = dot(_e386, _e387);
    let _e389 = area;
    if (_e389 > 0.00000000000000000001f) {
        let _e391 = plane;
        let _e392 = area;
        local_14 = (_e391 * inverseSqrt(_e392));
    } else {
        let _e395 = (*n_11);
        local_14 = _e395;
    }
    let _e396 = local_14;
    plane = _e396;
    let _e397 = plane;
    let _e398 = (*l_2);
    if (dot(_e397, _e398) < 0f) {
        let _e401 = plane;
        plane = -(_e401);
    }
    let _e403 = reach_2;
    let _e405 = (*dpdx_);
    let _e407 = (*dpdy_);
    clearance = max((0.01f * _e403), (0.1f * min(length(_e405), length(_e407))));
    let _e412 = origin_2;
    let _e414 = unnamed_1.cameraViewProjection;
    let _e415 = plane;
    let _e416 = reach_2;
    let _e418 = (_e415 * (0.02f * _e416));
    start_1 = (_e412 + (_e414 * vec4<f32>(_e418.x, _e418.y, _e418.z, 0f)));
    k_2 = 1i;
    loop {
        let _e425 = k_2;
        if (_e425 <= 8i) {
            let _e427 = k_2;
            t_2 = (f32(_e427) / 8f);
            let _e430 = start_1;
            let _e431 = delta;
            let _e432 = t_2;
            clip_4 = (_e430 + (_e431 * _e432));
            let _e436 = clip_4[3u];
            if (_e436 <= 0f) {
                break;
            }
            let _e438 = clip_4;
            let _e441 = clip_4[3u];
            ndc_5 = (_e438.xyz / vec3(_e441));
            let _e444 = ndc_5;
            let _e448 = any((abs(_e444.xy) > vec2<f32>(1f, 1f)));
            phi_1629_ = _e448;
            if !(_e448) {
                let _e451 = ndc_5[2u];
                phi_1629_ = (_e451 < 0f);
            }
            let _e454 = phi_1629_;
            phi_1636_ = _e454;
            if !(_e454) {
                let _e457 = ndc_5[2u];
                phi_1636_ = (_e457 > 1f);
            }
            let _e460 = phi_1636_;
            if _e460 {
                break;
            }
            let _e461 = ndc_5;
            let _e466 = size_5;
            let _e468 = size_5;
            let _e475 = size_5;
            uv_6 = ((floor(clamp((((_e461.xy * 0.5f) + vec2(0.5f)) * _e466), vec2<f32>(0f, 0f), (_e468 - vec2(1f)))) + vec2(0.5f)) / _e475);
            let _e477 = uv_6;
            center_1 = ((_e477 * 2f) - vec2(1f));
            let _e482 = uv_6[1u];
            uv_6[1u] = (1f - _e482);
            let _e485 = uv_6;
            let _e486 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e485, 0f);
            d_7 = _e486.x;
            let _e488 = d_7;
            let _e490 = ndc_5[2u];
            if (_e488 >= _e490) {
                continue;
            }
            let _e492 = uv_6;
            let _e493 = size_5;
            let _e495 = gl_FragCoord_1;
            offset = ((_e492 * _e493) - _e495.xy);
            let _e499 = gl_FragCoord_1[2u];
            let _e500 = (*depthSlope);
            let _e501 = offset;
            expected = (_e499 + dot(_e500, _e501));
            let _e504 = d_7;
            let _e505 = expected;
            let _e509 = offset[0u];
            let _e513 = offset[1u];
            if (abs((_e504 - _e505)) <= (0.0000004f * ((1f + abs(_e509)) + abs(_e513)))) {
                continue;
            }
            let _e519 = unnamed_1.cameraInverse;
            let _e520 = center_1;
            let _e521 = d_7;
            hit_2 = (_e519 * vec4<f32>(_e520.x, _e520.y, _e521, 1f));
            let _e527 = hit_2[3u];
            let _e528 = hit_2;
            let _e531 = (_e528.xyz / vec3(_e527));
            hit_2[0u] = _e531.x;
            hit_2[1u] = _e531.y;
            hit_2[2u] = _e531.z;
            let _e538 = hit_2;
            let _e540 = (*p_6);
            let _e542 = plane;
            let _e544 = clearance;
            if (dot((_e538.xyz - _e540), _e542) <= _e544) {
                continue;
            }
            let _e546 = (*p_6);
            let _e547 = plane;
            let _e549 = (*l_2);
            let _e550 = t_2;
            let _e553 = reach_2;
            q_2 = (_e546 + (((_e547 * 0.02f) + (_e549 * _e550)) * _e553));
            let _e557 = unnamed.camera;
            let _e559 = q_2;
            let _e562 = unnamed.camera;
            let _e564 = hit_2;
            gap_2 = (distance(_e557.xyz, _e559) - distance(_e562.xyz, _e564.xyz));
            let _e568 = gap_2;
            let _e569 = reach_2;
            let _e572 = gap_2;
            let _e573 = reach_2;
            if ((_e568 > (0.01f * _e569)) && (_e572 < _e573)) {
                let _e576 = k_2;
                let _e580 = weight_1;
                return mix(1f, (f32((_e576 - 1i)) / 8f), _e580);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e582 = k_2;
            k_2 = (_e582 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_3: f32;
    var size_6: f32;
    var radius: f32;
    var m: mat4x4<f32>;
    var c_8: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_7: vec2<f32>;
    var det: f32;
    var slope: vec2<f32>;
    var local_15: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_7: f32;
    var offset_1: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_1: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_2: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_3: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_4: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_5: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_6: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_7: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_8: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_9: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_10: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_11: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_12: f32;

    let _e344 = (*i_5);
    let _e347 = unnamed_1.cascadeTexels[_e344];
    texel_2 = _e347;
    let _e350 = unnamed_1.cascadeView[3u];
    count_3 = _e350;
    let _e351 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e351).y);
    let _e357 = unnamed_1.cascadeSettings[1u];
    let _e358 = texel_2;
    let _e359 = size_6;
    let _e362 = size_6;
    radius = max((_e357 / (_e358 * _e359)), (1.5f / _e362));
    let _e365 = (*i_5);
    let _e368 = unnamed_1.cascadeMatrices[_e365];
    m = _e368;
    let _e369 = m;
    let _e370 = (*p_7);
    let _e371 = (*n_12);
    let _e372 = texel_2;
    let _e375 = (_e370 + (_e371 * (1.4f * _e372)));
    c_8 = (_e369 * vec4<f32>(_e375.x, _e375.y, _e375.z, 1f));
    let _e381 = m;
    let _e382 = (*dpdx_1);
    ex = (_e381 * vec4<f32>(_e382.x, _e382.y, _e382.z, 0f)).xyz;
    let _e389 = m;
    let _e390 = (*dpdy_1);
    ey = (_e389 * vec4<f32>(_e390.x, _e390.y, _e390.z, 0f)).xyz;
    let _e397 = ex;
    ux = (_e397.xy * 0.5f);
    let _e400 = ey;
    uy = (_e400.xy * 0.5f);
    let _e403 = c_8;
    uv_7 = ((_e403.xy * 0.5f) + vec2(0.5f));
    let _e409 = uv_7[1u];
    uv_7[1u] = (1f - _e409);
    let _e413 = ux[1u];
    ux[1u] = -(_e413);
    let _e417 = uy[1u];
    uy[1u] = -(_e417);
    let _e421 = ux[0u];
    let _e423 = uy[1u];
    let _e426 = ux[1u];
    let _e428 = uy[0u];
    det = ((_e421 * _e423) - (_e426 * _e428));
    let _e431 = det;
    if (abs(_e431) > 0.00000000000001f) {
        let _e435 = ex[2u];
        let _e437 = uy[1u];
        let _e440 = ey[2u];
        let _e442 = ux[1u];
        let _e446 = ey[2u];
        let _e448 = ux[0u];
        let _e451 = ex[2u];
        let _e453 = uy[0u];
        let _e457 = det;
        local_15 = (vec2<f32>(((_e435 * _e437) - (_e440 * _e442)), ((_e446 * _e448) - (_e451 * _e453))) / vec2(_e457));
    } else {
        local_15 = vec2<f32>(0f, 0f);
    }
    let _e460 = local_15;
    slope = _e460;
    let _e461 = radius;
    let _e463 = texel_2;
    let _e465 = size_6;
    let _e467 = (*i_5);
    let _e470 = unnamed_1.cascadeDepths[_e467];
    limit_2 = ((((4f * _e461) * _e463) * _e465) / _e470);
    let _e473 = c_8[2u];
    let _e474 = texel_2;
    let _e476 = (*i_5);
    let _e479 = unnamed_1.cascadeDepths[_e476];
    let _e482 = slope;
    let _e484 = size_6;
    let _e486 = limit_2;
    z_1 = ((_e473 - ((0.6f * _e474) / _e479)) - min((length(_e482) / _e484), _e486));
    let _e489 = size_6;
    lo_4 = vec2((0.5f / _e489));
    let _e492 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e492);
    v_7 = 0f;
    let _e494 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e494);
    let _e496 = uv_7;
    let _e497 = offset_1;
    let _e499 = lo_4;
    let _e500 = hi_4;
    q_3 = clamp((_e496 + _e497), _e499, _e500);
    let _e502 = z_1;
    let _e503 = slope;
    let _e504 = offset_1;
    let _e506 = limit_2;
    let _e508 = limit_2;
    plane_1 = (_e502 + clamp(dot(_e503, _e504), -(_e506), _e508));
    let _e511 = plane_1;
    let _e512 = (*i_5);
    let _e515 = q_3[0u];
    let _e517 = count_3;
    let _e520 = q_3[1u];
    let _e522 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e512) + _e515) / _e517), _e520), 0f);
    let _e525 = v_7;
    v_7 = (_e525 + step(_e511, _e522.x));
    let _e527 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e527);
    let _e529 = uv_7;
    let _e530 = offset_2;
    let _e532 = lo_4;
    let _e533 = hi_4;
    q_4 = clamp((_e529 + _e530), _e532, _e533);
    let _e535 = z_1;
    let _e536 = slope;
    let _e537 = offset_2;
    let _e539 = limit_2;
    let _e541 = limit_2;
    plane_2 = (_e535 + clamp(dot(_e536, _e537), -(_e539), _e541));
    let _e544 = plane_2;
    let _e545 = (*i_5);
    let _e548 = q_4[0u];
    let _e550 = count_3;
    let _e553 = q_4[1u];
    let _e555 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e545) + _e548) / _e550), _e553), 0f);
    let _e558 = v_7;
    v_7 = (_e558 + step(_e544, _e555.x));
    let _e560 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e560);
    let _e562 = uv_7;
    let _e563 = offset_3;
    let _e565 = lo_4;
    let _e566 = hi_4;
    q_5 = clamp((_e562 + _e563), _e565, _e566);
    let _e568 = z_1;
    let _e569 = slope;
    let _e570 = offset_3;
    let _e572 = limit_2;
    let _e574 = limit_2;
    plane_3 = (_e568 + clamp(dot(_e569, _e570), -(_e572), _e574));
    let _e577 = plane_3;
    let _e578 = (*i_5);
    let _e581 = q_5[0u];
    let _e583 = count_3;
    let _e586 = q_5[1u];
    let _e588 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e578) + _e581) / _e583), _e586), 0f);
    let _e591 = v_7;
    v_7 = (_e591 + step(_e577, _e588.x));
    let _e593 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e593);
    let _e595 = uv_7;
    let _e596 = offset_4;
    let _e598 = lo_4;
    let _e599 = hi_4;
    q_6 = clamp((_e595 + _e596), _e598, _e599);
    let _e601 = z_1;
    let _e602 = slope;
    let _e603 = offset_4;
    let _e605 = limit_2;
    let _e607 = limit_2;
    plane_4 = (_e601 + clamp(dot(_e602, _e603), -(_e605), _e607));
    let _e610 = plane_4;
    let _e611 = (*i_5);
    let _e614 = q_6[0u];
    let _e616 = count_3;
    let _e619 = q_6[1u];
    let _e621 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e611) + _e614) / _e616), _e619), 0f);
    let _e624 = v_7;
    v_7 = (_e624 + step(_e610, _e621.x));
    let _e626 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e626);
    let _e628 = uv_7;
    let _e629 = offset_5;
    let _e631 = lo_4;
    let _e632 = hi_4;
    q_7 = clamp((_e628 + _e629), _e631, _e632);
    let _e634 = z_1;
    let _e635 = slope;
    let _e636 = offset_5;
    let _e638 = limit_2;
    let _e640 = limit_2;
    plane_5 = (_e634 + clamp(dot(_e635, _e636), -(_e638), _e640));
    let _e643 = plane_5;
    let _e644 = (*i_5);
    let _e647 = q_7[0u];
    let _e649 = count_3;
    let _e652 = q_7[1u];
    let _e654 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e644) + _e647) / _e649), _e652), 0f);
    let _e657 = v_7;
    v_7 = (_e657 + step(_e643, _e654.x));
    let _e659 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e659);
    let _e661 = uv_7;
    let _e662 = offset_6;
    let _e664 = lo_4;
    let _e665 = hi_4;
    q_8 = clamp((_e661 + _e662), _e664, _e665);
    let _e667 = z_1;
    let _e668 = slope;
    let _e669 = offset_6;
    let _e671 = limit_2;
    let _e673 = limit_2;
    plane_6 = (_e667 + clamp(dot(_e668, _e669), -(_e671), _e673));
    let _e676 = plane_6;
    let _e677 = (*i_5);
    let _e680 = q_8[0u];
    let _e682 = count_3;
    let _e685 = q_8[1u];
    let _e687 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e677) + _e680) / _e682), _e685), 0f);
    let _e690 = v_7;
    v_7 = (_e690 + step(_e676, _e687.x));
    let _e692 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e692);
    let _e694 = uv_7;
    let _e695 = offset_7;
    let _e697 = lo_4;
    let _e698 = hi_4;
    q_9 = clamp((_e694 + _e695), _e697, _e698);
    let _e700 = z_1;
    let _e701 = slope;
    let _e702 = offset_7;
    let _e704 = limit_2;
    let _e706 = limit_2;
    plane_7 = (_e700 + clamp(dot(_e701, _e702), -(_e704), _e706));
    let _e709 = plane_7;
    let _e710 = (*i_5);
    let _e713 = q_9[0u];
    let _e715 = count_3;
    let _e718 = q_9[1u];
    let _e720 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e710) + _e713) / _e715), _e718), 0f);
    let _e723 = v_7;
    v_7 = (_e723 + step(_e709, _e720.x));
    let _e725 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e725);
    let _e727 = uv_7;
    let _e728 = offset_8;
    let _e730 = lo_4;
    let _e731 = hi_4;
    q_10 = clamp((_e727 + _e728), _e730, _e731);
    let _e733 = z_1;
    let _e734 = slope;
    let _e735 = offset_8;
    let _e737 = limit_2;
    let _e739 = limit_2;
    plane_8 = (_e733 + clamp(dot(_e734, _e735), -(_e737), _e739));
    let _e742 = plane_8;
    let _e743 = (*i_5);
    let _e746 = q_10[0u];
    let _e748 = count_3;
    let _e751 = q_10[1u];
    let _e753 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e743) + _e746) / _e748), _e751), 0f);
    let _e756 = v_7;
    v_7 = (_e756 + step(_e742, _e753.x));
    let _e758 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e758);
    let _e760 = uv_7;
    let _e761 = offset_9;
    let _e763 = lo_4;
    let _e764 = hi_4;
    q_11 = clamp((_e760 + _e761), _e763, _e764);
    let _e766 = z_1;
    let _e767 = slope;
    let _e768 = offset_9;
    let _e770 = limit_2;
    let _e772 = limit_2;
    plane_9 = (_e766 + clamp(dot(_e767, _e768), -(_e770), _e772));
    let _e775 = plane_9;
    let _e776 = (*i_5);
    let _e779 = q_11[0u];
    let _e781 = count_3;
    let _e784 = q_11[1u];
    let _e786 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e776) + _e779) / _e781), _e784), 0f);
    let _e789 = v_7;
    v_7 = (_e789 + step(_e775, _e786.x));
    let _e791 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e791);
    let _e793 = uv_7;
    let _e794 = offset_10;
    let _e796 = lo_4;
    let _e797 = hi_4;
    q_12 = clamp((_e793 + _e794), _e796, _e797);
    let _e799 = z_1;
    let _e800 = slope;
    let _e801 = offset_10;
    let _e803 = limit_2;
    let _e805 = limit_2;
    plane_10 = (_e799 + clamp(dot(_e800, _e801), -(_e803), _e805));
    let _e808 = plane_10;
    let _e809 = (*i_5);
    let _e812 = q_12[0u];
    let _e814 = count_3;
    let _e817 = q_12[1u];
    let _e819 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e809) + _e812) / _e814), _e817), 0f);
    let _e822 = v_7;
    v_7 = (_e822 + step(_e808, _e819.x));
    let _e824 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e824);
    let _e826 = uv_7;
    let _e827 = offset_11;
    let _e829 = lo_4;
    let _e830 = hi_4;
    q_13 = clamp((_e826 + _e827), _e829, _e830);
    let _e832 = z_1;
    let _e833 = slope;
    let _e834 = offset_11;
    let _e836 = limit_2;
    let _e838 = limit_2;
    plane_11 = (_e832 + clamp(dot(_e833, _e834), -(_e836), _e838));
    let _e841 = plane_11;
    let _e842 = (*i_5);
    let _e845 = q_13[0u];
    let _e847 = count_3;
    let _e850 = q_13[1u];
    let _e852 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e842) + _e845) / _e847), _e850), 0f);
    let _e855 = v_7;
    v_7 = (_e855 + step(_e841, _e852.x));
    let _e857 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e857);
    let _e859 = uv_7;
    let _e860 = offset_12;
    let _e862 = lo_4;
    let _e863 = hi_4;
    q_14 = clamp((_e859 + _e860), _e862, _e863);
    let _e865 = z_1;
    let _e866 = slope;
    let _e867 = offset_12;
    let _e869 = limit_2;
    let _e871 = limit_2;
    plane_12 = (_e865 + clamp(dot(_e866, _e867), -(_e869), _e871));
    let _e874 = plane_12;
    let _e875 = (*i_5);
    let _e878 = q_14[0u];
    let _e880 = count_3;
    let _e883 = q_14[1u];
    let _e885 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e875) + _e878) / _e880), _e883), 0f);
    let _e888 = v_7;
    v_7 = (_e888 + step(_e874, _e885.x));
    let _e890 = v_7;
    return (_e890 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_8: f32;
    var param_106: i32;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_16: f32;
    var local_17: f32;
    var param_111: i32;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;

    let _e308 = (*p_8);
    let _e310 = unnamed.camera;
    let _e314 = unnamed_1.cascadeView;
    depth = dot((_e308 - _e310.xyz), _e314.xyz);
    let _e319 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e319);
    let _e323 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e323;
    i_6 = 0i;
    loop {
        let _e324 = i_6;
        if (_e324 < 4i) {
            let _e326 = i_6;
            let _e327 = count_4;
            if (_e326 >= _e327) {
                break;
            }
            let _e329 = i_6;
            let _e332 = unnamed_1.cascadeSplits[_e329];
            split = _e332;
            let _e333 = depth;
            let _e334 = split;
            if (_e333 <= _e334) {
                let _e336 = i_6;
                param_106 = _e336;
                let _e337 = (*p_8);
                param_107 = _e337;
                let _e338 = (*n_13);
                param_108 = _e338;
                let _e339 = (*dpdx_2);
                param_109 = _e339;
                let _e340 = (*dpdy_2);
                param_110 = _e340;
                let _e341 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_106), (&param_107), (&param_108), (&param_109), (&param_110));
                v_8 = _e341;
                let _e342 = split;
                let _e343 = previous_1;
                let _e347 = unnamed_1.cascadeSettings[0u];
                band = ((_e342 - _e343) * _e347);
                let _e349 = band;
                if (_e349 > 0f) {
                    let _e351 = split;
                    let _e352 = band;
                    let _e354 = split;
                    let _e355 = depth;
                    local_16 = smoothstep((_e351 - _e352), _e354, _e355);
                } else {
                    local_16 = 0f;
                }
                let _e357 = local_16;
                f_5 = _e357;
                let _e358 = f_5;
                if (_e358 > 0f) {
                    let _e360 = v_8;
                    let _e361 = i_6;
                    let _e363 = count_4;
                    if ((_e361 + 1i) < _e363) {
                        let _e365 = i_6;
                        param_111 = (_e365 + 1i);
                        let _e367 = (*p_8);
                        param_112 = _e367;
                        let _e368 = (*n_13);
                        param_113 = _e368;
                        let _e369 = (*dpdx_2);
                        param_114 = _e369;
                        let _e370 = (*dpdy_2);
                        param_115 = _e370;
                        let _e371 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
                        local_17 = _e371;
                    } else {
                        local_17 = 1f;
                    }
                    let _e372 = local_17;
                    let _e373 = f_5;
                    v_8 = mix(_e360, _e372, _e373);
                }
                let _e375 = v_8;
                return _e375;
            }
            let _e376 = split;
            previous_1 = _e376;
            continue;
        } else {
            break;
        }
        continuing {
            let _e377 = i_6;
            i_6 = (_e377 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade_1: f32;
    var d_8: vec2<f32>;
    var z_2: f32;
    var v_9: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_515_: bool;
    var phi_522_: bool;

    let _e292 = (*p_9);
    let _e294 = (*p_9);
    edge_2 = min(_e292.xy, (vec2(1f) - _e294.xy));
    let _e300 = edge_2[0u];
    let _e302 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e300, _e302));
    let _e305 = fade_1;
    let _e306 = (_e305 == 0f);
    phi_515_ = _e306;
    if !(_e306) {
        let _e309 = (*p_9)[2u];
        phi_515_ = (_e309 < 0f);
    }
    let _e312 = phi_515_;
    phi_522_ = _e312;
    if !(_e312) {
        let _e315 = (*p_9)[2u];
        phi_522_ = (_e315 > 1f);
    }
    let _e318 = phi_522_;
    if _e318 {
        return 1f;
    }
    let _e319 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e319)));
    let _e325 = (*p_9)[2u];
    z_2 = (_e325 - 0.00024f);
    let _e327 = z_2;
    let _e328 = (*p_9);
    let _e330 = textureSample(shadowMapTexture, shadowMapSampler, _e328.xy);
    v_9 = step(_e327, _e330.x);
    let _e333 = d_8;
    a_3 = (_e333 * vec2<f32>(0.53f, 1.23f));
    let _e335 = d_8;
    b_1 = (_e335 * vec2<f32>(1.23f, -0.53f));
    let _e337 = z_2;
    let _e338 = (*p_9);
    let _e340 = a_3;
    let _e342 = textureSample(shadowMapTexture, shadowMapSampler, (_e338.xy + _e340));
    let _e345 = z_2;
    let _e346 = (*p_9);
    let _e348 = a_3;
    let _e350 = textureSample(shadowMapTexture, shadowMapSampler, (_e346.xy - _e348));
    let _e354 = v_9;
    v_9 = (_e354 + (step(_e337, _e342.x) + step(_e345, _e350.x)));
    let _e356 = z_2;
    let _e357 = (*p_9);
    let _e359 = b_1;
    let _e361 = textureSample(shadowMapTexture, shadowMapSampler, (_e357.xy + _e359));
    let _e364 = z_2;
    let _e365 = (*p_9);
    let _e367 = b_1;
    let _e369 = textureSample(shadowMapTexture, shadowMapSampler, (_e365.xy - _e367));
    let _e373 = v_9;
    v_9 = (_e373 + (step(_e356, _e361.x) + step(_e364, _e369.x)));
    let _e375 = v_9;
    let _e377 = fade_1;
    return mix(1f, (_e375 * 0.2f), _e377);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e286 = (*p_10);
    a_4 = fract((_e286.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e290 = a_4;
    let _e291 = a_4;
    let _e296 = a_4;
    a_4 = (_e296 + vec3(dot(_e290, (_e291.yzx + vec3(33.33f)))));
    let _e300 = a_4[0u];
    let _e302 = a_4[1u];
    let _e305 = a_4[2u];
    return fract(((_e300 + _e302) * _e305));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_6: vec2<f32>;
    var param_116: vec2<f32>;
    var param_117: vec2<f32>;
    var param_118: vec2<f32>;
    var param_119: vec2<f32>;

    let _e291 = (*p_11);
    q_15 = floor(_e291);
    let _e293 = (*p_11);
    f_6 = fract(_e293);
    let _e295 = f_6;
    let _e296 = f_6;
    let _e298 = f_6;
    f_6 = ((_e295 * _e296) * (vec2(3f) - (_e298 * 2f)));
    let _e303 = q_15;
    param_116 = _e303;
    let _e304 = hash21_u0028_vf2_u003b((&param_116));
    let _e305 = q_15;
    param_117 = (_e305 + vec2<f32>(1f, 0f));
    let _e307 = hash21_u0028_vf2_u003b((&param_117));
    let _e309 = f_6[0u];
    let _e311 = q_15;
    param_118 = (_e311 + vec2<f32>(0f, 1f));
    let _e313 = hash21_u0028_vf2_u003b((&param_118));
    let _e314 = q_15;
    param_119 = (_e314 + vec2<f32>(1f, 1f));
    let _e316 = hash21_u0028_vf2_u003b((&param_119));
    let _e318 = f_6[0u];
    let _e321 = f_6[1u];
    return mix(mix(_e304, _e307, _e309), mix(_e313, _e316, _e318), _e321);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_14: f32;
    var param_120: vec2<f32>;
    var param_121: vec2<f32>;
    var param_122: vec2<f32>;

    let _e293 = (*xz);
    let _e294 = (*motion);
    let _e296 = (*time);
    let _e300 = (*motion)[2u];
    p_12 = ((_e293 - (_e294.xy * _e296)) / vec2(_e300));
    let _e303 = p_12;
    param_120 = _e303;
    let _e304 = noise2_u0028_vf2_u003b((&param_120));
    let _e306 = p_12;
    param_121 = ((_e306 * 2.03f) + vec2(7.1f));
    let _e310 = noise2_u0028_vf2_u003b((&param_121));
    let _e313 = p_12;
    param_122 = ((_e313 * 4.11f) + vec2(2.3f));
    let _e317 = noise2_u0028_vf2_u003b((&param_122));
    n_14 = (((0.5f * _e304) + (0.3f * _e310)) + (0.2f * _e317));
    let _e321 = (*layer_4)[2u];
    let _e325 = (*layer_4)[2u];
    let _e328 = n_14;
    return smoothstep(((1f - _e321) - 0.12f), ((1f - _e325) + 0.12f), _e328);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_123: vec2<f32>;
    var param_124: f32;
    var param_125: vec4<f32>;
    var param_126: vec4<f32>;
    var phi_1935_: bool;
    var phi_1942_: bool;
    var phi_1949_: bool;

    phi_1935_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e297 = (*layer_5)[1u];
        phi_1935_ = (_e297 <= 0f);
    }
    let _e300 = phi_1935_;
    phi_1942_ = _e300;
    if !(_e300) {
        let _e303 = (*motion_1)[3u];
        phi_1942_ = (_e303 <= 0f);
    }
    let _e306 = phi_1942_;
    phi_1949_ = _e306;
    if !(_e306) {
        let _e309 = (*l_3)[1u];
        phi_1949_ = (_e309 <= 0.01f);
    }
    let _e312 = phi_1949_;
    if _e312 {
        return 1f;
    }
    let _e314 = (*layer_5)[0u];
    let _e316 = (*layer_5)[1u];
    let _e320 = (*p_13)[1u];
    let _e323 = (*l_3)[1u];
    t_3 = (((_e314 + (0.5f * _e316)) - _e320) / _e323);
    let _e325 = t_3;
    if (_e325 <= 0f) {
        return 1f;
    }
    let _e327 = (*p_13);
    let _e329 = (*l_3);
    let _e331 = t_3;
    param_123 = (_e327.xz + (_e329.xz * _e331));
    let _e334 = (*time_1);
    param_124 = _e334;
    let _e335 = (*layer_5);
    param_125 = _e335;
    let _e336 = (*motion_1);
    param_126 = _e336;
    let _e337 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_123), (&param_124), (&param_125), (&param_126));
    let _e339 = (*layer_5)[3u];
    let _e342 = (*layer_5)[1u];
    let _e346 = (*l_3)[1u];
    depth_1 = ((((_e337 * _e339) * _e342) * 0.6f) / _e346);
    let _e348 = depth_1;
    let _e352 = (*motion_1)[3u];
    return mix(1f, exp(-(_e348)), _e352);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_15: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_4: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var clouds: f32;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: f32;
    var param_132: vec4<f32>;
    var param_133: vec4<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var b_2: vec3<f32>;
    var local_18: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var mapped: f32;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var local_19: f32;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec2<f32>;
    var phi_2055_: bool;

    let _e319 = unnamed.sun;
    param_127 = _e319.xyz;
    param_128 = vec3<f32>(0f, 0f, 0f);
    let _e321 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    l_4 = _e321;
    let _e322 = world_1;
    param_129 = _e322;
    let _e323 = l_4;
    param_130 = _e323;
    let _e326 = unnamed.camera[3u];
    param_131 = _e326;
    let _e328 = unnamed_1.cloudLayer;
    param_132 = _e328;
    let _e330 = unnamed_1.cloudMotion;
    param_133 = _e330;
    let _e331 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_129), (&param_130), (&param_131), (&param_132), (&param_133));
    clouds = _e331;
    phi_2055_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e335 = unnamed_1.cascadeView[3u];
        phi_2055_ = (_e335 < 0.5f);
    }
    let _e338 = phi_2055_;
    if _e338 {
        let _e339 = (*through);
        if (_e339 > 0f) {
            let _e341 = shadowCoord_1;
            let _e343 = unnamed.drawLightProjection;
            let _e344 = l_4;
            let _e345 = (*through);
            let _e346 = (_e344 * _e345);
            param_134 = (_e341 + ((_e343 * vec4<f32>(_e346.x, _e346.y, _e346.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e355 = visibility_u0028_vf3_u003b((&param_134));
            let _e356 = clouds;
            return (_e355 * _e356);
        }
        let _e358 = shadowCoord_1;
        param_135 = _e358;
        let _e359 = visibility_u0028_vf3_u003b((&param_135));
        let _e360 = clouds;
        return (_e359 * _e360);
    }
    let _e362 = (*n_15);
    let _e363 = l_4;
    if (dot(_e362, _e363) < 0f) {
        let _e366 = (*n_15);
        local_18 = -(_e366);
    } else {
        let _e368 = (*n_15);
        local_18 = _e368;
    }
    let _e369 = local_18;
    b_2 = _e369;
    let _e370 = (*through);
    if (_e370 > 0f) {
        let _e372 = world_1;
        let _e373 = l_4;
        let _e374 = (*through);
        param_136 = (_e372 + (_e373 * _e374));
        let _e377 = b_2;
        param_137 = _e377;
        let _e378 = (*dpdx_3);
        param_138 = _e378;
        let _e379 = (*dpdy_3);
        param_139 = _e379;
        let _e380 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_136), (&param_137), (&param_138), (&param_139));
        let _e381 = clouds;
        return (_e380 * _e381);
    }
    let _e383 = world_1;
    param_140 = _e383;
    let _e384 = b_2;
    param_141 = _e384;
    let _e385 = (*dpdx_3);
    param_142 = _e385;
    let _e386 = (*dpdy_3);
    param_143 = _e386;
    let _e387 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_140), (&param_141), (&param_142), (&param_143));
    mapped = _e387;
    let _e388 = mapped;
    if (_e388 > 0f) {
        let _e390 = mapped;
        let _e391 = world_1;
        param_144 = _e391;
        let _e392 = b_2;
        param_145 = _e392;
        let _e393 = l_4;
        param_146 = _e393;
        let _e394 = (*dpdx_3);
        param_147 = _e394;
        let _e395 = (*dpdy_3);
        param_148 = _e395;
        let _e396 = (*depthSlope_1);
        param_149 = _e396;
        let _e397 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
        let _e399 = clouds;
        local_19 = ((_e390 * _e397) * _e399);
    } else {
        local_19 = 0f;
    }
    let _e401 = local_19;
    return _e401;
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_150: vec2<f32>;
    var center_2: vec2<f32>;
    var param_151: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_20: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e300 = layer_6;
        if (_e300 < 2i) {
            let _e302 = (*xz_1);
            let _e304 = layer_6;
            let _e307 = layer_6;
            p_14 = ((_e302 * 3.1f) + vec2<f32>((f32(_e304) * 17.3f), (f32(_e307) * 7.9f)));
            let _e312 = p_14;
            cell_3 = floor(_e312);
            let _e314 = cell_3;
            let _e315 = layer_6;
            param_150 = (_e314 + vec2((f32(_e315) * 31f)));
            let _e320 = hash21_u0028_vf2_u003b((&param_150));
            seed = _e320;
            let _e321 = cell_3;
            let _e324 = seed;
            let _e325 = cell_3;
            param_151 = (_e325 + vec2(5.7f));
            let _e328 = hash21_u0028_vf2_u003b((&param_151));
            center_2 = ((_e321 + vec2(0.25f)) + (vec2<f32>(_e324, _e328) * 0.5f));
            let _e332 = (*time_2);
            let _e334 = seed;
            age = fract(((_e332 * 1.1f) + (_e334 * 7.3f)));
            let _e338 = p_14;
            let _e339 = center_2;
            d_9 = (_e338 - _e339);
            let _e341 = d_9;
            r_3 = length(_e341);
            let _e343 = r_3;
            let _e344 = age;
            ring = (_e343 - (_e344 * 0.45f));
            let _e347 = ring;
            let _e350 = ring;
            let _e352 = ring;
            let _e357 = age;
            wave = ((sin((_e347 * 42f)) * exp(((-(_e350) * _e352) * 160f))) * (1f - _e357));
            let _e360 = r_3;
            if (_e360 > 0.0001f) {
                let _e362 = d_9;
                let _e363 = r_3;
                let _e366 = wave;
                local_20 = ((_e362 / vec2(_e363)) * _e366);
            } else {
                local_20 = vec2<f32>(0f, 0f);
            }
            let _e368 = local_20;
            let _e369 = slope_1;
            slope_1 = (_e369 + _e368);
            continue;
        } else {
            break;
        }
        continuing {
            let _e371 = layer_6;
            layer_6 = (_e371 + 1i);
        }
    }
    let _e373 = slope_1;
    return (_e373 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_16: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_152: vec3<f32>;
    var cover_2: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: i32;
    var wet: f32;
    var snow: f32;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_159: vec2<f32>;
    var param_160: vec2<f32>;
    var param_161: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_21: vec2<f32>;
    var param_162: vec2<f32>;
    var param_163: f32;
    var level: f32;
    var lying: f32;
    var param_164: vec2<f32>;

    let _e318 = world_1;
    param_152 = _e318;
    let _e319 = shelterCover_u0028_vf3_u003b((&param_152));
    boxes = _e319;
    let _e320 = boxes;
    let _e321 = world_1;
    param_153 = _e321;
    let _e322 = (*geometric);
    param_154 = _e322;
    param_155 = 0i;
    let _e323 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_153), (&param_154), (&param_155));
    cover_2 = max(_e320, _e323);
    let _e328 = unnamed_1.weatherData[0i][0u];
    let _e332 = unnamed_1.weatherData[1i][0u];
    let _e333 = cover_2;
    wet = mix(_e328, _e332, _e333);
    snow = 0f;
    let _e338 = unnamed_1.weatherData[0i][2u];
    let _e342 = unnamed_1.weatherData[1i][1u];
    if ((_e338 + _e342) > 0f) {
        let _e348 = unnamed_1.weatherData[0i][2u];
        let _e352 = unnamed_1.weatherData[1i][1u];
        let _e353 = boxes;
        let _e354 = world_1;
        param_156 = _e354;
        let _e355 = (*geometric);
        param_157 = _e355;
        param_158 = 1i;
        let _e356 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_156), (&param_157), (&param_158));
        snow = mix(_e348, _e352, max(_e353, _e356));
    }
    let _e362 = unnamed_1.weatherData[0i][1u];
    let _e363 = cover_2;
    puddles = (_e362 * (1f - _e363));
    let _e369 = unnamed_1.weatherData[20i][3u];
    let _e370 = cover_2;
    rings = (_e369 * (1f - _e370));
    let _e374 = (*geometric)[1u];
    up = clamp(_e374, 0f, 1f);
    let _e376 = world_1;
    let _e381 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e376.xz / vec2(max(_e381, 0.001f)));
    let _e385 = xz_2;
    param_159 = _e385;
    let _e386 = noise2_u0028_vf2_u003b((&param_159));
    let _e388 = xz_2;
    param_160 = ((_e388 * 2.7f) + vec2(3.1f));
    let _e392 = noise2_u0028_vf2_u003b((&param_160));
    let _e395 = xz_2;
    param_161 = ((_e395 * 7.3f) + vec2(1.7f));
    let _e399 = noise2_u0028_vf2_u003b((&param_161));
    pattern = (((0.62f * _e386) + (0.26f * _e392)) + (0.12f * _e399));
    let _e402 = wet;
    if (_e402 > 0f) {
        let _e404 = wet;
        let _e405 = up;
        let _e409 = pattern;
        w_1 = ((_e404 * (0.45f + (0.55f * _e405))) * (0.85f + (0.3f * _e409)));
        let _e413 = w_1;
        w_1 = clamp(_e413, 0f, 1f);
        let _e415 = w_1;
        let _e417 = (*metallic_3);
        let _e421 = (*base_4);
        (*base_4) = (_e421 * (1f - ((0.5f * _e415) * (1f - _e417))));
        let _e423 = (*roughness_6);
        let _e424 = (*roughness_6);
        let _e426 = w_1;
        (*roughness_6) = mix(_e423, min(_e424, 0.12f), _e426);
    }
    let _e428 = puddles;
    let _e430 = up;
    if ((_e428 > 0f) && (_e430 > 0.9f)) {
        let _e433 = puddles;
        let _e436 = puddles;
        let _e439 = pattern;
        let _e442 = up;
        water = (smoothstep(((1f - _e433) - 0.04f), ((1f - _e436) + 0.04f), (1f - _e439)) * smoothstep(0.9f, 0.97f, _e442));
        let _e445 = water;
        let _e447 = (*metallic_3);
        let _e451 = (*base_4);
        (*base_4) = (_e451 * (1f - ((0.35f * _e445) * (1f - _e447))));
        let _e453 = (*metallic_3);
        let _e454 = water;
        (*metallic_3) = mix(_e453, 0f, _e454);
        let _e456 = (*roughness_6);
        let _e457 = water;
        (*roughness_6) = mix(_e456, 0.02f, _e457);
        let _e459 = (*ao_2);
        let _e460 = water;
        (*ao_2) = mix(_e459, 1f, _e460);
        let _e462 = rings;
        if (_e462 > 0f) {
            let _e464 = rings;
            let _e465 = world_1;
            param_162 = _e465.xz;
            let _e469 = unnamed.camera[3u];
            param_163 = _e469;
            let _e470 = ripples_u0028_vf2_u003b_f1_u003b((&param_162), (&param_163));
            local_21 = (_e470 * _e464);
        } else {
            local_21 = vec2<f32>(0f, 0f);
        }
        let _e472 = local_21;
        slope_2 = _e472;
        let _e473 = (*n_16);
        let _e475 = slope_2[0u];
        let _e478 = slope_2[1u];
        let _e482 = water;
        (*n_16) = normalize(mix(_e473, normalize(vec3<f32>(-(_e475), 1f, -(_e478))), vec3(_e482)));
    }
    let _e486 = snow;
    if (_e486 > 0f) {
        let _e488 = up;
        level = smoothstep(0.35f, 0.8f, _e488);
        let _e490 = level;
        let _e491 = snow;
        let _e494 = snow;
        let _e497 = pattern;
        let _e500 = world_1;
        param_164 = (_e500.xz * 9.1f);
        let _e503 = noise2_u0028_vf2_u003b((&param_164));
        lying = (_e490 * smoothstep(((1f - _e491) - 0.1f), ((1f - _e494) + 0.1f), ((1f - (0.5f * _e497)) - (0.5f * _e503))));
        let _e508 = lying;
        snowCover = _e508;
        let _e509 = (*base_4);
        let _e510 = lying;
        (*base_4) = mix(_e509, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e510));
        let _e513 = (*metallic_3);
        let _e514 = lying;
        (*metallic_3) = mix(_e513, 0f, _e514);
        let _e516 = (*roughness_6);
        let _e517 = lying;
        (*roughness_6) = mix(_e516, 0.7f, _e517);
        let _e519 = (*ao_2);
        let _e520 = lying;
        (*ao_2) = mix(_e519, 1f, _e520);
        let _e522 = (*n_16);
        let _e523 = (*geometric);
        let _e524 = lying;
        (*n_16) = normalize(mix(_e522, _e523, vec3(_e524)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e284 = gl_FrontFacing_1;
    let _e286 = mapRegion_1[3u];
    return (_e284 == ((i32(_e286) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_22: vec2<f32>;

    let _e287 = mapRegion_1[1u];
    let _e289 = (*bit);
    if ((i32(_e287) & _e289) != 0i) {
        let _e292 = coord_1;
        local_22 = _e292.zw;
    } else {
        let _e294 = coord_1;
        local_22 = _e294.xy;
    }
    let _e296 = local_22;
    return _e296;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e286 = mapRegion_1[0u];
    let _e288 = (*bit_1);
    return ((i32(_e286) & _e288) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_165: i32;
    var param_166: i32;
    var flags: i32;
    var mode: i32;
    var phi_388_: bool;
    var phi_402_: bool;

    let _e290 = unnamed.baseFactor;
    let _e291 = albedo_1;
    base_5 = (_e290 * _e291);
    param_165 = 1i;
    let _e293 = hasMap_u0028_i1_u003b((&param_165));
    if _e293 {
        param_166 = 1i;
        let _e294 = mapUV_u0028_i1_u003b((&param_166));
        let _e295 = textureSample(baseMapTexture, baseMapSampler, _e294);
        let _e296 = base_5;
        base_5 = (_e296 * _e295);
    }
    let _e299 = mapRegion_1[3u];
    flags = i32(_e299);
    let _e301 = flags;
    mode = (_e301 & 3i);
    let _e303 = flags;
    let _e305 = ((_e303 & 4i) == 0i);
    phi_388_ = _e305;
    if _e305 {
        let _e306 = backFace_u0028_();
        phi_388_ = _e306;
    }
    let _e308 = phi_388_;
    if _e308 {
        discard;
    }
    let _e309 = mode;
    let _e310 = (_e309 == 1i);
    phi_402_ = _e310;
    if _e310 {
        let _e312 = base_5[3u];
        let _e314 = mapRegion_1[2u];
        phi_402_ = (_e312 < _e314);
    }
    let _e317 = phi_402_;
    if _e317 {
        discard;
    }
    let _e318 = mode;
    if (_e318 != 2i) {
        base_5[3u] = 1f;
    }
    let _e321 = base_5;
    return _e321;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_17: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_167: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_23: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;

    let _e301 = world_1;
    let _e302 = dpdx(_e301);
    dx = _e302;
    let _e303 = world_1;
    let _e304 = dpdy(_e303);
    dy = _e304;
    param_167 = 2i;
    let _e305 = mapUV_u0028_i1_u003b((&param_167));
    normalUV = _e305;
    let _e306 = normalUV;
    let _e307 = dpdx(_e306);
    uvX = _e307;
    let _e308 = normalUV;
    let _e309 = dpdy(_e308);
    uvY = _e309;
    let _e311 = uvX[0u];
    let _e313 = uvY[1u];
    let _e316 = uvX[1u];
    let _e318 = uvY[0u];
    det_1 = ((_e311 * _e313) - (_e316 * _e318));
    let _e321 = det_1;
    let _e322 = det_1;
    let _e324 = uvX;
    let _e325 = uvX;
    let _e328 = uvY;
    let _e329 = uvY;
    if ((_e321 * _e322) <= ((0.0000000001f * dot(_e324, _e325)) * dot(_e328, _e329))) {
        let _e333 = (*n_17);
        return _e333;
    }
    let _e334 = dx;
    let _e336 = uvY[1u];
    let _e338 = dy;
    let _e340 = uvX[1u];
    let _e343 = det_1;
    du = (((_e334 * _e336) - (_e338 * _e340)) * sign(_e343));
    let _e346 = dy;
    let _e348 = uvX[0u];
    let _e350 = dx;
    let _e352 = uvY[0u];
    let _e355 = det_1;
    dv = (((_e346 * _e348) - (_e350 * _e352)) * sign(_e355));
    let _e358 = du;
    let _e359 = (*n_17);
    let _e360 = (*n_17);
    let _e361 = du;
    tangent = (_e358 - (_e359 * dot(_e360, _e361)));
    let _e365 = tangent;
    let _e366 = tangent;
    let _e368 = du;
    let _e369 = du;
    if (dot(_e365, _e366) <= (0.0000000001f * dot(_e368, _e369))) {
        let _e373 = (*n_17);
        return _e373;
    }
    let _e374 = tangent;
    tangent = normalize(_e374);
    let _e376 = (*n_17);
    let _e377 = tangent;
    bitangent = cross(_e376, _e377);
    let _e379 = bitangent;
    let _e380 = dv;
    handedness = dot(_e379, _e380);
    let _e382 = handedness;
    let _e383 = handedness;
    let _e385 = dv;
    let _e386 = dv;
    if ((_e382 * _e383) <= (0.0000000001f * dot(_e385, _e386))) {
        let _e390 = (*n_17);
        return _e390;
    }
    let _e391 = (*sampleRGB);
    local_23 = ((_e391 * 2f) - vec3(1f));
    let _e397 = unnamed.emissionNormal[3u];
    let _e398 = local_23;
    let _e400 = (_e398.xy * _e397);
    local_23[0u] = _e400.x;
    local_23[1u] = _e400.y;
    let _e405 = tangent;
    let _e407 = local_23[0u];
    let _e409 = bitangent;
    let _e410 = handedness;
    let _e414 = local_23[1u];
    let _e417 = (*n_17);
    let _e419 = local_23[2u];
    param_168 = (((_e405 * _e407) + ((_e409 * sign(_e410)) * _e414)) + (_e417 * _e419));
    let _e422 = (*n_17);
    param_169 = _e422;
    let _e423 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    return _e423;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_18: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_172: i32;
    var encoded: vec3<f32>;
    var param_173: i32;
    var xy: vec2<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: i32;
    var param_177: i32;
    var param_178: i32;
    var param_179: i32;
    var param_180: i32;
    var param_181: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var param_187: f32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var transmittedFraction: f32;
    var local_24: f32;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var l_5: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var local_25: f32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec2<f32>;
    var param_200: f32;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: f32;
    var param_204: f32;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_26: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_208: i32;
    var entry_1: vec2<f32>;
    var local_27: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_209: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_210: i32;
    var intensity_1: vec4<f32>;
    var param_211: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_212: i32;
    var settings_1: vec4<f32>;
    var param_213: i32;
    var angle: f32;
    var param_214: f32;
    var param_215: bool;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: f32;
    var param_219: f32;
    var reflected: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: f32;
    var param_222: f32;
    var param_223: f32;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: f32;
    var param_229: f32;
    var param_230: f32;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var param_236: f32;
    var param_237: f32;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: f32;
    var param_243: f32;
    var param_244: vec3<f32>;
    var view_1: i32;
    var param_245: i32;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: f32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: f32;
    var radiance: vec3<f32>;
    var param_253: vec3<f32>;
    var fresnelLoss: f32;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: f32;
    var param_257: vec3<f32>;
    var phi_6232_: bool;
    var phi_6342_: bool;
    var phi_6350_: bool;
    var phi_6358_: bool;
    var phi_6373_: bool;

    let _e438 = unnamed.emissionNormal;
    emission = _e438.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e440 = surfaceNormal_1;
    param_170 = _e440;
    param_171 = vec3<f32>(0f, 1f, 0f);
    let _e441 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_170), (&param_171));
    n_18 = _e441;
    let _e442 = world_1;
    let _e443 = dpdx(_e442);
    dpdx_4 = _e443;
    let _e444 = world_1;
    let _e445 = dpdy(_e444);
    dpdy_4 = _e445;
    let _e447 = gl_FragCoord_1[2u];
    let _e448 = dpdx(_e447);
    let _e450 = gl_FragCoord_1[2u];
    let _e451 = dpdy(_e450);
    depthSlope_2 = vec2<f32>(_e448, _e451);
    param_172 = 2i;
    let _e453 = hasMap_u0028_i1_u003b((&param_172));
    if _e453 {
        param_173 = 2i;
        let _e454 = mapUV_u0028_i1_u003b((&param_173));
        let _e455 = textureSample(normalMapTexture, normalMapSampler, _e454);
        encoded = _e455.xyz;
        let _e458 = mapRegion_1[3u];
        if ((i32(_e458) & 16i) != 0i) {
            let _e462 = encoded;
            xy = ((_e462.xy * 2f) - vec2(1f));
            let _e467 = xy;
            let _e468 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e467, _e468))))));
        }
        let _e476 = n_18;
        param_174 = _e476;
        let _e477 = encoded;
        param_175 = _e477;
        let _e478 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
        n_18 = _e478;
    }
    param_176 = 4i;
    let _e479 = hasMap_u0028_i1_u003b((&param_176));
    if _e479 {
        param_177 = 4i;
        let _e480 = mapUV_u0028_i1_u003b((&param_177));
        let _e481 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e480);
        let _e482 = _e481.yz;
        orm[1u] = _e482.x;
        orm[2u] = _e482.y;
    }
    param_178 = 8i;
    let _e487 = hasMap_u0028_i1_u003b((&param_178));
    if _e487 {
        param_179 = 8i;
        let _e488 = mapUV_u0028_i1_u003b((&param_179));
        let _e489 = textureSample(occlusionMapTexture, occlusionMapSampler, _e488);
        orm[0u] = _e489.x;
    }
    param_180 = 16i;
    let _e492 = hasMap_u0028_i1_u003b((&param_180));
    if _e492 {
        param_181 = 16i;
        let _e493 = mapUV_u0028_i1_u003b((&param_181));
        let _e494 = textureSample(emissiveMapTexture, emissiveMapSampler, _e493);
        let _e496 = emission;
        emission = (_e496 * _e494.xyz);
    }
    let _e498 = mappedBase_u0028_();
    base_6 = _e498;
    let _e499 = backFace_u0028_();
    if _e499 {
        let _e500 = n_18;
        n_18 = -(_e500);
    }
    let _e503 = metalRoughOcclusion[0u];
    let _e505 = orm[2u];
    metallic_4 = clamp((_e503 * _e505), 0f, 1f);
    let _e509 = metalRoughOcclusion[1u];
    let _e511 = orm[1u];
    roughness_7 = clamp((_e509 * _e511), 0.045f, 1f);
    let _e515 = orm[0u];
    let _e517 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e515, _e517);
    let _e520 = unnamed.drawThin;
    thin = _e520.xyz;
    let _e525 = unnamed_1.weatherData[1i][3u];
    let _e526 = (_e525 > 0f);
    phi_6232_ = _e526;
    if !(_e526) {
        let _e530 = unnamed_1.weatherData[0i];
        let _e533 = unnamed_1.weatherData[0i];
        let _e538 = unnamed_1.weatherData[1i][0u];
        let _e543 = unnamed_1.weatherData[1i][1u];
        phi_6232_ = (((dot(_e530, _e533) + _e538) + _e543) > 0f);
    }
    let _e547 = phi_6232_;
    weather = _e547;
    if NO_WEATHER {
        weather = false;
    }
    let _e548 = weather;
    if _e548 {
        let _e549 = base_6;
        b_3 = _e549.xyz;
        let _e551 = surfaceNormal_1;
        param_182 = _e551;
        param_183 = vec3<f32>(0f, 1f, 0f);
        let _e552 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_182), (&param_183));
        let _e553 = b_3;
        param_184 = _e553;
        let _e554 = metallic_4;
        param_185 = _e554;
        let _e555 = roughness_7;
        param_186 = _e555;
        let _e556 = ao_3;
        param_187 = _e556;
        let _e557 = n_18;
        param_188 = _e557;
        param_189 = _e552;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189));
        let _e558 = param_184;
        b_3 = _e558;
        let _e559 = param_185;
        metallic_4 = _e559;
        let _e560 = param_186;
        roughness_7 = _e560;
        let _e561 = param_187;
        ao_3 = _e561;
        let _e562 = param_188;
        n_18 = _e562;
        let _e563 = b_3;
        base_6[0u] = _e563.x;
        base_6[1u] = _e563.y;
        base_6[2u] = _e563.z;
    }
    let _e573 = unnamed_1.localLights[2i][3u];
    if (_e573 > 0.5f) {
        let _e576 = metalRoughOcclusion[3u];
        let _e578 = metallic_4;
        local_24 = (clamp(_e576, 0f, 1f) * (1f - _e578));
    } else {
        local_24 = 0f;
    }
    let _e581 = local_24;
    transmittedFraction = _e581;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e582 = base_6;
    let _e584 = transmittedFraction;
    shadedBase = (_e582.xyz * (1f - _e584));
    let _e587 = metallic_4;
    let _e589 = snowCover;
    let _e592 = thin;
    thin = (_e592 * ((1f - _e587) * (1f - _e589)));
    let _e594 = thin;
    translucent = any((_e594 > vec3<f32>(0f, 0f, 0f)));
    let _e597 = shadedBase;
    let _e598 = thin;
    let _e603 = shadedBase;
    shadedBase = (_e603 / max(vec3<f32>(1f, 1f, 1f), (_e597 * (vec3(1f) + _e598))));
    let _e605 = shadedBase;
    let _e606 = thin;
    farBase = (_e605 * _e606);
    let _e609 = unnamed.camera;
    let _e611 = world_1;
    param_190 = (_e609.xyz - _e611);
    let _e613 = n_18;
    param_191 = _e613;
    let _e614 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    v_10 = _e614;
    let _e616 = unnamed.sun;
    param_192 = _e616.xyz;
    param_193 = vec3<f32>(0f, 0f, 0f);
    let _e618 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_192), (&param_193));
    l_5 = _e618;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6342_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e622 = unnamed_1.cascadeView[3u];
        phi_6342_ = (_e622 < 0.5f);
    }
    let _e625 = phi_6342_;
    phi_6350_ = _e625;
    if !(_e625) {
        let _e627 = n_18;
        let _e628 = l_5;
        phi_6350_ = (dot(_e627, _e628) > 0f);
    }
    let _e632 = phi_6350_;
    let _e633 = translucent;
    let _e634 = (_e632 || _e633);
    phi_6358_ = _e634;
    if !(_e634) {
        let _e636 = debugView_u0028_();
        phi_6358_ = (_e636 == 9i);
    }
    let _e639 = phi_6358_;
    if _e639 {
        let _e640 = surfaceNormal_1;
        param_194 = _e640;
        let _e641 = n_18;
        param_195 = _e641;
        let _e642 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_194), (&param_195));
        let _e643 = translucent;
        phi_6373_ = _e643;
        if _e643 {
            let _e644 = n_18;
            let _e645 = l_5;
            phi_6373_ = (dot(_e644, _e645) < 0f);
        }
        let _e649 = phi_6373_;
        if _e649 {
            let _e652 = unnamed.drawThin[3u];
            local_25 = _e652;
        } else {
            local_25 = 0f;
        }
        param_196 = _e642;
        let _e653 = dpdx_4;
        param_197 = _e653;
        let _e654 = dpdy_4;
        param_198 = _e654;
        let _e655 = depthSlope_2;
        param_199 = _e655;
        let _e656 = local_25;
        param_200 = _e656;
        let _e657 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
        shadow_1 = _e657;
        let _e658 = shadow_1;
        if (_e658 > 0f) {
            let _e660 = shadedBase;
            param_201 = _e660;
            let _e661 = metallic_4;
            param_202 = _e661;
            let _e662 = roughness_7;
            param_203 = _e662;
            param_204 = 1f;
            let _e663 = n_18;
            param_205 = _e663;
            let _e664 = v_10;
            param_206 = _e664;
            let _e665 = l_5;
            param_207 = _e665;
            let _e666 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_201), (&param_202), (&param_203), (&param_204), (&param_205), (&param_206), (&param_207));
            direct_1 = _e666;
            let _e667 = translucent;
            if _e667 {
                let _e668 = farBase;
                let _e669 = n_18;
                let _e670 = l_5;
                let _e676 = direct_1;
                direct_1 = (_e676 + (_e668 * (0.96f * max(-(dot(_e669, _e670)), 0f))));
            }
            let _e680 = unnamed_1.skyLight[0i];
            let _e682 = shadow_1;
            let _e684 = direct_1;
            direct_1 = (_e684 * (_e680.xyz * _e682));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e689 = unnamed_1.localLights[0i][0u];
    clustered = (_e689 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e691 = clustered;
    if _e691 {
        let _e694 = unnamed_1.localLights[1i];
        grid_3 = _e694;
        let _e697 = unnamed_1.localLights[2i];
        slices = _e697;
        let _e698 = screenPosition;
        let _e701 = screenPosition[2u];
        ndc_6 = (_e698.xy / vec2(_e701));
        let _e704 = ndc_6;
        let _e708 = grid_3;
        let _e712 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e704 * 0.5f) + vec2(0.5f)) * _e708.xy)), vec2<f32>(0f, 0f), (_e712.xy - vec2(1f))));
        let _e718 = world_1;
        let _e720 = unnamed.camera;
        range_1 = length((_e718 - _e720.xyz));
        let _e724 = range_1;
        let _e726 = slices[0u];
        if (_e724 <= _e726) {
            local_26 = 0i;
        } else {
            let _e728 = range_1;
            let _e730 = slices[0u];
            let _e734 = slices[1u];
            local_26 = i32(floor((log((_e728 / _e730)) * _e734)));
        }
        let _e738 = local_26;
        slice = _e738;
        let _e739 = slice;
        let _e741 = grid_3[2u];
        if (_e739 < i32(_e741)) {
            let _e744 = slice;
            let _e746 = grid_3[1u];
            let _e750 = tile_3[1u];
            let _e753 = grid_3[0u];
            let _e757 = tile_3[0u];
            cluster = ((((_e744 * i32(_e746)) + _e750) * i32(_e753)) + _e757);
            let _e760 = grid_3[3u];
            let _e762 = cluster;
            param_208 = (i32(_e760) + (_e762 / 2i));
            let _e765 = lightTexel_u0028_i1_u003b((&param_208));
            ranges = _e765;
            let _e766 = cluster;
            if ((_e766 & 1i) == 0i) {
                let _e769 = ranges;
                local_27 = _e769.xy;
            } else {
                let _e771 = ranges;
                local_27 = _e771.zw;
            }
            let _e773 = local_27;
            entry_1 = _e773;
            let _e775 = entry_1[0u];
            first_2 = i32(_e775);
            let _e778 = entry_1[1u];
            count_5 = i32(_e778);
        }
    }
    k_3 = 0i;
    loop {
        let _e780 = k_3;
        let _e781 = count_5;
        if (_e780 < _e781) {
            let _e783 = first_2;
            let _e784 = k_3;
            item = (_e783 + _e784);
            let _e789 = unnamed_1.localLights[2i][2u];
            let _e791 = item;
            param_209 = (i32(_e789) + (_e791 / 4i));
            let _e794 = lightTexel_u0028_i1_u003b((&param_209));
            let _e795 = item;
            let _e796 = (_e795 & 3i);
            i_7 = i32(select(select(select(_e794[0i], _e794[1i], (1i == _e796)), _e794[2i], (2i == _e796)), _e794[3i], (3i == _e796)));
            let _e812 = i_7;
            offset_13 = (4i * _e812);
            let _e814 = offset_13;
            param_210 = _e814;
            let _e815 = lightTexel_u0028_i1_u003b((&param_210));
            source = _e815;
            let _e816 = offset_13;
            param_211 = (_e816 + 1i);
            let _e818 = lightTexel_u0028_i1_u003b((&param_211));
            intensity_1 = _e818;
            let _e819 = intensity_1;
            if !(any((_e819.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e824 = source;
            let _e826 = world_1;
            delta_1 = (_e824.xyz - _e826);
            let _e828 = delta_1;
            let _e829 = delta_1;
            d2_ = dot(_e828, _e829);
            let _e832 = source[3u];
            let _e834 = source[3u];
            r2_ = (_e832 * _e834);
            let _e836 = d2_;
            let _e838 = d2_;
            let _e839 = r2_;
            if ((_e836 <= 0.00000000000000000001f) || (_e838 >= _e839)) {
                continue;
            }
            let _e842 = delta_1;
            let _e843 = d2_;
            toward = (_e842 * inverseSqrt(_e843));
            let _e846 = n_18;
            let _e847 = toward;
            let _e850 = translucent;
            if ((dot(_e846, _e847) <= 0f) && !(_e850)) {
                continue;
            }
            let _e853 = d2_;
            let _e854 = r2_;
            ratio = (_e853 / _e854);
            let _e856 = ratio;
            let _e857 = ratio;
            cutoff = max(0f, (1f - (_e856 * _e857)));
            let _e861 = cutoff;
            let _e862 = cutoff;
            let _e864 = d2_;
            attenuation = ((_e861 * _e862) / max(_e864, 0.0001f));
            let _e868 = intensity_1[3u];
            spot_1 = (_e868 > 0.5f);
            let _e870 = offset_13;
            param_212 = (_e870 + 2i);
            let _e872 = lightTexel_u0028_i1_u003b((&param_212));
            cone = _e872;
            let _e873 = offset_13;
            param_213 = (_e873 + 3i);
            let _e875 = lightTexel_u0028_i1_u003b((&param_213));
            settings_1 = _e875;
            let _e876 = spot_1;
            if _e876 {
                let _e877 = cone;
                let _e879 = toward;
                angle = dot(_e877.xyz, -(_e879));
                let _e882 = angle;
                let _e884 = cone[3u];
                if (_e882 <= _e884) {
                    continue;
                }
                let _e887 = settings_1[0u];
                let _e889 = cone[3u];
                if (_e887 > _e889) {
                    let _e892 = cone[3u];
                    let _e894 = settings_1[0u];
                    let _e895 = angle;
                    let _e897 = attenuation;
                    attenuation = (_e897 * smoothstep(_e892, _e894, _e895));
                }
            }
            let _e900 = settings_1[1u];
            if (_e900 > 0.5f) {
                let _e902 = d2_;
                let _e905 = settings_1[1u];
                param_214 = _e905;
                let _e906 = spot_1;
                param_215 = _e906;
                let _e907 = source;
                param_216 = _e907.xyz;
                let _e909 = toward;
                param_217 = _e909;
                param_218 = sqrt(_e902);
                let _e911 = cone[3u];
                param_219 = _e911;
                let _e912 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219));
                let _e913 = attenuation;
                attenuation = (_e913 * _e912);
            }
            let _e915 = shadedBase;
            param_220 = _e915;
            let _e916 = metallic_4;
            param_221 = _e916;
            let _e917 = roughness_7;
            param_222 = _e917;
            let _e919 = settings_1[3u];
            param_223 = _e919;
            let _e920 = n_18;
            param_224 = _e920;
            let _e921 = v_10;
            param_225 = _e921;
            let _e922 = toward;
            param_226 = _e922;
            let _e923 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226));
            reflected = _e923;
            let _e924 = translucent;
            if _e924 {
                let _e925 = farBase;
                let _e926 = n_18;
                let _e927 = toward;
                let _e933 = reflected;
                reflected = (_e933 + (_e925 * (0.96f * max(-(dot(_e926, _e927)), 0f))));
            }
            let _e935 = reflected;
            let _e936 = intensity_1;
            let _e939 = attenuation;
            let _e942 = direct_1;
            direct_1 = (_e942 + ((_e935 * _e936.xyz) * (_e939 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e944 = k_3;
            k_3 = (_e944 + 1i);
        }
    }
    let _e946 = shadedBase;
    param_227 = _e946;
    let _e947 = metallic_4;
    param_228 = _e947;
    let _e948 = roughness_7;
    param_229 = _e948;
    let _e949 = ao_3;
    param_230 = _e949;
    let _e950 = n_18;
    param_231 = _e950;
    let _e951 = v_10;
    param_232 = _e951;
    let _e952 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_227), (&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233));
    let _e953 = param_233;
    reflection_2 = _e953;
    ambient_1 = _e952;
    let _e954 = translucent;
    if _e954 {
        let _e955 = n_18;
        let _e957 = farBase;
        param_234 = _e957;
        param_235 = 0f;
        param_236 = 1f;
        let _e958 = ao_3;
        param_237 = _e958;
        param_238 = -(_e955);
        let _e959 = v_10;
        param_239 = _e959;
        let _e960 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_234), (&param_235), (&param_236), (&param_237), (&param_238), (&param_239), (&param_240));
        let _e961 = param_240;
        mirrored = _e961;
        behind_1 = _e960;
        let _e962 = behind_1;
        let _e963 = mirrored;
        let _e965 = ambient_1;
        ambient_1 = (_e965 + (_e962 - _e963));
    }
    let _e967 = shadedBase;
    param_241 = _e967;
    let _e968 = metallic_4;
    param_242 = _e968;
    let _e969 = ao_3;
    param_243 = _e969;
    let _e970 = n_18;
    param_244 = _e970;
    let _e971 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_241), (&param_242), (&param_243), (&param_244));
    flash_1 = _e971;
    let _e972 = debugView_u0028_();
    view_1 = _e972;
    let _e973 = view_1;
    if (_e973 != 0i) {
        let _e975 = direct_1;
        let _e976 = flash_1;
        let _e980 = unnamed.sun[3u];
        let _e982 = ambient_1;
        let _e983 = reflection_2;
        let _e987 = unnamed.sun[3u];
        let _e989 = reflection_2;
        let _e992 = unnamed.sun[3u];
        let _e994 = view_1;
        param_245 = _e994;
        let _e995 = base_6;
        param_246 = _e995.xyz;
        let _e997 = n_18;
        param_247 = _e997;
        let _e998 = roughness_7;
        param_248 = _e998;
        param_249 = ((_e975 + _e976) * _e980);
        param_250 = ((_e982 - _e983) * _e987);
        param_251 = (_e989 * _e992);
        let _e999 = shadow_1;
        param_252 = _e999;
        let _e1000 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251), (&param_252));
        return _e1000;
    }
    let _e1001 = flash_1;
    let _e1002 = ambient_1;
    ambient_1 = (_e1002 + _e1001);
    let _e1004 = direct_1;
    let _e1005 = ambient_1;
    let _e1007 = emission;
    param_253 = ((_e1004 + _e1005) + _e1007);
    let _e1009 = applyHaze_u0028_vf3_u003b((&param_253));
    let _e1012 = unnamed.sun[3u];
    radiance = (_e1009 * _e1012);
    let _e1014 = transmittedFraction;
    if (_e1014 > 0f) {
        let _e1016 = n_18;
        let _e1017 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1016, _e1017), 0f, 1f)), 5f)));
        let _e1024 = n_18;
        param_254 = _e1024;
        let _e1025 = v_10;
        param_255 = _e1025;
        let _e1026 = roughness_7;
        param_256 = _e1026;
        let _e1027 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_254), (&param_255), (&param_256));
        let _e1028 = base_6;
        let _e1031 = transmittedFraction;
        let _e1032 = fresnelLoss;
        let _e1036 = radiance;
        radiance = (_e1036 + ((_e1027 * _e1028.xyz) * (_e1031 * (1f - _e1032))));
    }
    let _e1039 = surfaceMode[1u];
    if (_e1039 > 0.5f) {
        let _e1041 = radiance;
        let _e1044 = clamp(_e1041, vec3(0f), vec3(65504f));
        let _e1046 = base_6[3u];
        return vec4<f32>(_e1044.x, _e1044.y, _e1044.z, _e1046);
    }
    let _e1051 = radiance;
    param_257 = _e1051;
    let _e1052 = linearToSrgb_u0028_vf3_u003b((&param_257));
    let _e1054 = base_6[3u];
    return vec4<f32>(_e1052.x, _e1052.y, _e1052.z, _e1054);
}

fn main_1() {
    snowCover = 0f;
    let _e284 = gl_FragCoord_1;
    let _e287 = unnamed.pixelToNdc;
    let _e291 = unnamed.pixelToNdc;
    let _e293 = ((_e284.xy * _e287.xy) + _e291.zw);
    let _e296 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e293.x, _e293.y, 1f, _e296);
    let _e301 = unnamed.drawMaterial;
    let _e302 = _e301.xy;
    let _e304 = unnamed.drawTransmission;
    let _e305 = _e304.yz;
    surfaceMode = vec4<f32>(_e302.x, _e302.y, _e305.x, _e305.y);
    let _e312 = unnamed.drawFactors;
    let _e313 = _e312.xyz;
    let _e316 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e313.x, _e313.y, _e313.z, _e316);
    let _e321 = physicalColor_u0028_();
    pixel = _e321;
    let _e322 = debugView_u0028_();
    if (_e322 == 0i) {
        let _e324 = softEdge_u0028_();
        let _e326 = pixel[3u];
        pixel[3u] = (_e326 * _e324);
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
