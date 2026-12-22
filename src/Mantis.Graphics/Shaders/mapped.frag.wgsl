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
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;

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

    let _e286 = screenPosition[3u];
    reach = _e286;
    let _e287 = reach;
    if (_e287 <= 0f) {
        return 1f;
    }
    let _e289 = screenPosition;
    let _e292 = screenPosition[2u];
    ndc = (_e289.xy / vec2(_e292));
    let _e295 = ndc;
    uv = ((_e295 * 0.5f) + vec2(0.5f));
    let _e300 = uv[1u];
    uv[1u] = (1f - _e300);
    let _e303 = uv;
    let _e304 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e303, 0f);
    d = _e304.x;
    let _e306 = d;
    if (_e306 >= 0.9999998f) {
        return 1f;
    }
    let _e309 = unnamed_1.cameraInverse;
    let _e310 = ndc;
    let _e311 = d;
    hit = (_e309 * vec4<f32>(_e310.x, _e310.y, _e311, 1f));
    let _e317 = hit[3u];
    let _e318 = hit;
    let _e321 = (_e318.xyz / vec3(_e317));
    hit[0u] = _e321.x;
    hit[1u] = _e321.y;
    hit[2u] = _e321.z;
    let _e328 = hit;
    let _e330 = world_1;
    behind = (_e328.xyz - _e330);
    let _e332 = behind;
    let _e333 = world_1;
    let _e335 = unnamed.camera;
    if (dot(_e332, (_e333 - _e335.xyz)) > 0f) {
        let _e340 = behind;
        local = length(_e340);
    } else {
        local = 0f;
    }
    let _e342 = local;
    gap = _e342;
    let _e343 = reach;
    let _e344 = gap;
    return smoothstep(0f, _e343, _e344);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e278 = mapRegion_1[3u];
    return ((i32(_e278) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e278 = (*c);
    (*c) = clamp(_e278, vec3(0f), vec3(1f));
    let _e282 = (*c);
    let _e287 = (*c);
    let _e289 = (*c);
    return select(((pow(_e282, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e287 * 12.92f), (_e289 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e278 = (*c_1);
    let _e284 = (*c_1);
    let _e287 = (*c_1);
    return select(pow(((_e278 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e284 / vec3(12.92f)), (_e287 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5590_: bool;

    let _e292 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e292));
    let _e295 = gl_FragCoord_1;
    let _e297 = size;
    uv_1 = (_e295.xy / _e297);
    let _e300 = surfaceMode[3u];
    if (_e300 > 0f) {
        let _e302 = (*v);
        let _e304 = (*n);
        let _e306 = surfaceMode[2u];
        ray = refract(-(_e302), _e304, (1f / max(_e306, 1f)));
        let _e311 = unnamed_1.cameraViewProjection;
        let _e312 = world_1;
        entry = (_e311 * vec4<f32>(_e312.x, _e312.y, _e312.z, 1f));
        let _e319 = unnamed_1.cameraViewProjection;
        let _e320 = world_1;
        let _e321 = ray;
        let _e323 = surfaceMode[3u];
        let _e325 = (_e320 + (_e321 * _e323));
        exitClip = (_e319 * vec4<f32>(_e325.x, _e325.y, _e325.z, 1f));
        let _e332 = entry[3u];
        let _e333 = (_e332 > 0f);
        phi_5590_ = _e333;
        if _e333 {
            let _e335 = exitClip[3u];
            phi_5590_ = (_e335 > 0f);
        }
        let _e338 = phi_5590_;
        if _e338 {
            let _e339 = exitClip;
            let _e342 = exitClip[3u];
            let _e345 = entry;
            let _e348 = entry[3u];
            screenShift = (((_e339.xy / vec2(_e342)) - (_e345.xy / vec2(_e348))) * 0.5f);
            let _e354 = screenShift[1u];
            screenShift[1u] = -(_e354);
            let _e357 = screenShift;
            let _e358 = uv_1;
            uv_1 = (_e358 + _e357);
        }
    }
    let _e360 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e360));
    let _e365 = uv_1;
    let _e366 = size;
    let _e369 = limit;
    let _e371 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e365, (vec2(0.5f) / _e366), _e369));
    c_2 = _e371.xyz;
    let _e373 = (*roughness);
    let _e374 = (*roughness);
    let _e378 = size[1u];
    blurTexels = (((_e373 * _e374) * 0.02f) * _e378);
    let _e380 = blurTexels;
    if (_e380 >= 1f) {
        let _e382 = blurTexels;
        let _e383 = size;
        step_ = (vec2(_e382) / _e383);
        let _e386 = uv_1;
        let _e388 = step_[0u];
        let _e390 = step_[1u];
        let _e393 = size;
        let _e396 = limit;
        let _e398 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e386 + vec2<f32>(_e388, _e390)), (vec2(0.5f) / _e393), _e396));
        let _e400 = c_2;
        c_2 = (_e400 + _e398.xyz);
        let _e402 = uv_1;
        let _e404 = step_[0u];
        let _e407 = step_[1u];
        let _e410 = size;
        let _e413 = limit;
        let _e415 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e402 + vec2<f32>(-(_e404), _e407)), (vec2(0.5f) / _e410), _e413));
        let _e417 = c_2;
        c_2 = (_e417 + _e415.xyz);
        let _e419 = uv_1;
        let _e421 = step_[0u];
        let _e423 = step_[1u];
        let _e427 = size;
        let _e430 = limit;
        let _e432 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e419 + vec2<f32>(_e421, -(_e423))), (vec2(0.5f) / _e427), _e430));
        let _e434 = c_2;
        c_2 = (_e434 + _e432.xyz);
        let _e436 = uv_1;
        let _e437 = step_;
        let _e439 = size;
        let _e442 = limit;
        let _e444 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e436 - _e437), (vec2(0.5f) / _e439), _e442));
        let _e446 = c_2;
        c_2 = (_e446 + _e444.xyz);
        let _e448 = c_2;
        c_2 = (_e448 * 0.2f);
    }
    let _e451 = surfaceMode[1u];
    if (_e451 > 0.5f) {
        let _e453 = c_2;
        local_1 = _e453;
    } else {
        let _e454 = c_2;
        param = _e454;
        let _e455 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e455;
    }
    let _e456 = local_1;
    return _e456;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e280 = unnamed_1.hazeColors[1i];
    let _e282 = (*light);
    let _e285 = (*light);
    return (_e280.xyz * ((0.42f * pow(_e282, 38f)) + (0.29f * pow(_e285, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e281 = unnamed.sun;
    let _e284 = unnamed.sun;
    if (dot(_e281.xyz, _e284.xyz) > 0.00000000000000000001f) {
        let _e288 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e288, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e292 = local_2;
    away = _e292;
    let _e294 = unnamed.fog;
    let _e298 = unnamed_1.hazeColors[0i];
    let _e300 = away;
    return mix(_e294.xyz, _e298.xyz, vec3(_e300));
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

    let _e288 = unnamed.fog[3u];
    if (_e288 <= 0f) {
        let _e290 = (*c_3);
        return _e290;
    }
    let _e291 = world_1;
    let _e293 = unnamed.camera;
    path = (_e291 - _e293.xyz);
    let _e296 = path;
    dist = length(_e296);
    let _e298 = path;
    let _e299 = dist;
    let _e304 = unnamed.sun;
    light_2 = max(0f, dot((_e298 / vec3(max(_e299, 0.001f))), _e304.xyz));
    let _e310 = unnamed.fog[3u];
    let _e312 = dist;
    let _e317 = world_1[1u];
    air = (1f - exp(((-(_e310) * max(0f, (_e312 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e317 * 0.05f)), 0f, 1f))))));
    let _e326 = light_2;
    param_1 = _e326;
    let _e327 = hazeColor_u0028_f1_u003b((&param_1));
    let _e328 = light_2;
    param_2 = _e328;
    let _e329 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e327 + _e329);
    let _e331 = (*c_3);
    let _e332 = airColor;
    param_3 = _e332;
    let _e333 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e334 = air;
    return mix(_e331, _e333, vec3(_e334));
}

fn debugDraw_u0028_() -> i32 {
    let _e278 = mapRegion_1[3u];
    return (i32(_e278) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e291 = (*view);
    if (_e291 == 1i) {
        let _e293 = (*base);
        param_4 = _e293;
        let _e294 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e294;
    } else {
        let _e295 = (*view);
        if (_e295 == 2i) {
            let _e297 = (*n_1);
            c_4 = clamp(((_e297 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e304 = (*view);
            if (_e304 == 3i) {
                let _e306 = (*roughness_1);
                c_4 = vec3(_e306);
            } else {
                let _e308 = (*view);
                if (_e308 == 4i) {
                    let _e310 = world_1;
                    let _e312 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e310, _e312.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e321 = (*view);
                    if (_e321 == 5i) {
                        let _e323 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e323 + 1i)) * 10368889u) & 16777215u);
                        let _e328 = id;
                        let _e332 = id;
                        let _e337 = id;
                        c_4 = (vec3<f32>(f32((_e328 >> u32(16i))), f32(((_e332 >> u32(8i)) & 255u)), f32((_e337 & 255u))) / vec3(255f));
                    } else {
                        let _e343 = (*view);
                        if (_e343 == 6i) {
                            let _e345 = (*direct);
                            param_5 = _e345;
                            let _e346 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e346;
                        } else {
                            let _e347 = (*view);
                            if (_e347 == 7i) {
                                let _e349 = (*indirect);
                                param_6 = _e349;
                                let _e350 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e350;
                            } else {
                                let _e351 = (*view);
                                if (_e351 == 8i) {
                                    let _e353 = (*reflection);
                                    param_7 = _e353;
                                    let _e354 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e354;
                                } else {
                                    let _e355 = (*view);
                                    if (_e355 == 9i) {
                                        let _e357 = (*shadow);
                                        c_4 = vec3(_e357);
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
    let _e359 = c_4;
    return vec4<f32>(_e359.x, _e359.y, _e359.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e283 = unnamed_1.rainMap[2i][1u];
    side = i32(_e283);
    let _e285 = side;
    let _e287 = (*at);
    (*at) = (_e287 & vec2((_e285 - 1i)));
    let _e290 = (*layer);
    let _e291 = side;
    let _e297 = (*at)[0u];
    let _e302 = (*at)[1u];
    let _e304 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e290 * (_e291 >> u32(2i)))) + (_e297 >> u32(2i))), _e302), 0i);
    let _e306 = (*at)[0u];
    let _e307 = (_e306 & 3i);
    return select(select(select(_e304[0i], _e304[1i], (1i == _e307)), _e304[2i], (2i == _e307)), _e304[3i], (3i == _e307));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_1: ptr<function, i32>) -> f32 {
    var local_3: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var above: vec4<f32>;
    var param_8: vec2<i32>;
    var param_9: i32;
    var param_10: vec2<i32>;
    var param_11: i32;
    var param_12: vec2<i32>;
    var param_13: i32;
    var param_14: vec2<i32>;
    var param_15: i32;
    var covered: vec4<f32>;
    var phi_2305_: bool;

    let _e298 = (*layer_1);
    if (_e298 == 0i) {
        let _e303 = unnamed_1.rainMap[2i][2u];
        local_3 = _e303;
    } else {
        let _e307 = unnamed_1.rainMap[2i][3u];
        local_3 = _e307;
    }
    let _e308 = local_3;
    if (_e308 < 0.5f) {
        return 0f;
    }
    let _e310 = (*layer_1);
    let _e313 = unnamed_1.rainMap[_e310];
    window = _e313;
    let _e314 = (*p);
    let _e316 = window;
    let _e319 = (*p)[1u];
    let _e325 = unnamed_1.rainMap[2i][0u];
    let _e328 = (*n_2);
    at_1 = ((((_e314.xz + (_e316.zw * _e319)) / vec2(_e325)) + (_e328.xz * 1.5f)) - vec2(0.5f));
    let _e335 = (*p)[1u];
    let _e339 = unnamed_1.rainMap[2i][0u];
    let _e342 = (*n_2)[1u];
    height = (_e335 + ((1.5f * _e339) * _e342));
    let _e345 = at_1;
    first = floor(_e345);
    let _e347 = first;
    let _e348 = window;
    inside = (_e347 - _e348.xy);
    let _e351 = inside;
    let _e353 = any((_e351 < vec2<f32>(0f, 0f)));
    phi_2305_ = _e353;
    if !(_e353) {
        let _e355 = inside;
        let _e359 = unnamed_1.rainMap[2i][1u];
        phi_2305_ = any((_e355 >= vec2((_e359 - 1f))));
    }
    let _e365 = phi_2305_;
    if _e365 {
        return 0f;
    }
    let _e366 = first;
    texel = vec2<i32>(_e366);
    let _e368 = at_1;
    let _e369 = first;
    f = (_e368 - _e369);
    let _e371 = texel;
    param_8 = _e371;
    let _e372 = (*layer_1);
    param_9 = _e372;
    let _e373 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_8), (&param_9));
    let _e374 = texel;
    param_10 = (_e374 + vec2<i32>(1i, 0i));
    let _e376 = (*layer_1);
    param_11 = _e376;
    let _e377 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_10), (&param_11));
    let _e378 = texel;
    param_12 = (_e378 + vec2<i32>(0i, 1i));
    let _e380 = (*layer_1);
    param_13 = _e380;
    let _e381 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_12), (&param_13));
    let _e382 = texel;
    param_14 = (_e382 + vec2<i32>(1i, 1i));
    let _e384 = (*layer_1);
    param_15 = _e384;
    let _e385 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_14), (&param_15));
    above = vec4<f32>(_e373, _e377, _e381, _e385);
    let _e387 = above;
    let _e388 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e387 > vec4(_e388)));
    let _e393 = covered[0u];
    let _e395 = covered[1u];
    let _e397 = f[0u];
    let _e400 = covered[2u];
    let _e402 = covered[3u];
    let _e404 = f[0u];
    let _e407 = f[1u];
    return mix(mix(_e393, _e395, _e397), mix(_e400, _e402, _e404), _e407);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e281 = (*v_1);
    let _e282 = (*v_1);
    length2_ = dot(_e281, _e282);
    let _e284 = length2_;
    if (_e284 > 0.00000000000000000001f) {
        let _e286 = (*v_1);
        let _e287 = length2_;
        local_4 = (_e286 * inverseSqrt(_e287));
    } else {
        let _e290 = (*fallback);
        local_4 = _e290;
    }
    let _e291 = local_4;
    return _e291;
}

fn shelterCover_u0028_vf3_u003b(p_1: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e291 = unnamed_1.weatherData[1i][3u];
    count = i32(_e291);
    let _e295 = unnamed_1.weatherData[2i];
    let _e300 = unnamed_1.weatherData[3i][3u];
    slant = (_e295.xy / vec2(max(_e300, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e304 = i;
        if (_e304 < 8i) {
            let _e306 = i;
            let _e307 = count;
            if (_e306 >= _e307) {
                break;
            }
            let _e309 = i;
            let _e314 = unnamed_1.weatherData[(4i + (2i * _e309))];
            lo = _e314.xyz;
            let _e316 = i;
            let _e321 = unnamed_1.weatherData[(5i + (2i * _e316))];
            hi = _e321.xyz;
            let _e324 = lo[1u];
            let _e326 = (*p_1)[1u];
            h = (_e324 - _e326);
            let _e328 = h;
            if (_e328 < 0f) {
                continue;
            }
            let _e330 = (*p_1);
            let _e332 = slant;
            let _e333 = h;
            q = (_e330.xz - (_e332 * _e333));
            let _e337 = q[0u];
            let _e339 = lo[0u];
            let _e342 = hi[0u];
            let _e344 = q[0u];
            let _e348 = q[1u];
            let _e350 = lo[2u];
            let _e353 = hi[2u];
            let _e355 = q[1u];
            inside_1 = min(min((_e337 - _e339), (_e342 - _e344)), min((_e348 - _e350), (_e353 - _e355)));
            let _e359 = h;
            edge = (0.08f + (0.03f * _e359));
            let _e362 = cover;
            let _e363 = edge;
            let _e365 = edge;
            let _e366 = inside_1;
            cover = max(_e362, smoothstep(-(_e363), _e365, _e366));
            continue;
        } else {
            break;
        }
        continuing {
            let _e369 = i;
            i = (_e369 + 1i);
        }
    }
    let _e371 = cover;
    return _e371;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_1: f32;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var param_18: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: vec3<f32>;
    var param_21: i32;
    var open: f32;

    let _e293 = unnamed_1.weatherData[1i][2u];
    flash = _e293;
    let _e294 = flash;
    if (NO_WEATHER || (_e294 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e297 = world_1;
    param_16 = _e297;
    let _e298 = shelterCover_u0028_vf3_u003b((&param_16));
    let _e299 = surfaceNormal_1;
    param_17 = _e299;
    param_18 = vec3<f32>(0f, 1f, 0f);
    let _e300 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_17), (&param_18));
    let _e301 = world_1;
    param_19 = _e301;
    param_20 = _e300;
    param_21 = 0i;
    let _e302 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_19), (&param_20), (&param_21));
    cover_1 = max(_e298, _e302);
    let _e304 = cover_1;
    open = (1f - (0.75f * _e304));
    let _e307 = flash;
    let _e308 = open;
    let _e312 = unnamed_1.weatherData[3i];
    let _e315 = (*base_1);
    let _e317 = (*metallic);
    let _e320 = (*ao);
    let _e323 = (*n_3)[1u];
    return (((((_e312.xyz * (_e307 * _e308)) * _e315) * (1f - _e317)) * _e320) * (0.35f + (0.65f * max(_e323, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e279 = (*uv_2);
    let _e280 = (*pitch);
    let _e285 = (*pitch);
    return ((vec2(1f) + (_e279 * (_e280 - 2f))) / vec2(_e285));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2838_: bool;

    let _e279 = (*ray_1);
    a = abs(_e279);
    let _e282 = a[0u];
    let _e284 = a[1u];
    let _e285 = (_e282 >= _e284);
    phi_2838_ = _e285;
    if _e285 {
        let _e287 = a[0u];
        let _e289 = a[2u];
        phi_2838_ = (_e287 >= _e289);
    }
    let _e292 = phi_2838_;
    if _e292 {
        let _e294 = (*ray_1)[0u];
        return select(1i, 0i, (_e294 >= 0f));
    }
    let _e298 = a[1u];
    let _e300 = a[2u];
    if (_e298 >= _e300) {
        let _e303 = (*ray_1)[1u];
        return select(3i, 2i, (_e303 >= 0f));
    }
    let _e307 = (*ray_1)[2u];
    return select(5i, 4i, (_e307 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_22: vec3<f32>;
    var st: vec2<f32>;
    var local_5: f32;
    var local_6: f32;
    var local_7: f32;
    var param_23: vec2<f32>;
    var param_24: f32;

    let _e287 = (*d_1);
    param_22 = _e287;
    let _e288 = pointFace_u0028_vf3_u003b((&param_22));
    face = _e288;
    let _e289 = face;
    if (_e289 < 2i) {
        let _e291 = face;
        if (_e291 == 0i) {
            let _e294 = (*d_1)[2u];
            local_5 = -(_e294);
        } else {
            let _e297 = (*d_1)[2u];
            local_5 = _e297;
        }
        let _e298 = local_5;
        let _e300 = (*d_1)[1u];
        let _e304 = (*d_1)[0u];
        st = (vec2<f32>(_e298, -(_e300)) / vec2(abs(_e304)));
    } else {
        let _e308 = face;
        if (_e308 < 4i) {
            let _e311 = (*d_1)[0u];
            let _e312 = face;
            if (_e312 == 2i) {
                let _e315 = (*d_1)[2u];
                local_6 = _e315;
            } else {
                let _e317 = (*d_1)[2u];
                local_6 = -(_e317);
            }
            let _e319 = local_6;
            let _e322 = (*d_1)[1u];
            st = (vec2<f32>(_e311, _e319) / vec2(abs(_e322)));
        } else {
            let _e326 = face;
            if (_e326 == 4i) {
                let _e329 = (*d_1)[0u];
                local_7 = _e329;
            } else {
                let _e331 = (*d_1)[0u];
                local_7 = -(_e331);
            }
            let _e333 = local_7;
            let _e335 = (*d_1)[1u];
            let _e339 = (*d_1)[2u];
            st = (vec2<f32>(_e333, -(_e335)) / vec2(abs(_e339)));
        }
    }
    let _e343 = face;
    let _e346 = st;
    param_23 = ((_e346 * 0.5f) + vec2(0.5f));
    let _e350 = (*pitch_1);
    param_24 = _e350;
    let _e351 = innerTile_u0028_vf2_u003b_f1_u003b((&param_23), (&param_24));
    return (vec2<f32>(f32(_e343), 0f) + _e351);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_25: vec3<f32>;
    var param_26: f32;

    let _e286 = unnamed_1.localLights[0i][2u];
    c_5 = _e286;
    let _e290 = unnamed_1.localLights[0i][3u];
    s = _e290;
    let _e291 = c_5;
    let _e293 = (*direction)[0u];
    let _e295 = s;
    let _e297 = (*direction)[2u];
    let _e301 = (*direction)[1u];
    let _e302 = s;
    let _e304 = (*direction)[0u];
    let _e306 = c_5;
    let _e308 = (*direction)[2u];
    param_25 = vec3<f32>(((_e291 * _e293) - (_e295 * _e297)), _e301, ((_e302 * _e304) + (_e306 * _e308)));
    let _e312 = (*pitch_2);
    param_26 = _e312;
    let _e313 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_25), (&param_26));
    return _e313;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e280 = (*face_1);
    let _e281 = (*layer_2);
    let _e286 = (*grid);
    let _e288 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e280 + vec2<f32>(0f, (6f + (8f * _e281)))) / _e286), 0f);
    return _e288.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e284 = (*roughness_2);
    row = (_e284 * 5f);
    let _e286 = (*face_2);
    let _e287 = row;
    let _e289 = (*layer_3);
    lo_1 = (_e286 + vec2<f32>(0f, (floor(_e287) + (8f * _e289))));
    let _e294 = (*face_2);
    let _e295 = row;
    let _e297 = (*layer_3);
    hi_1 = (_e294 + vec2<f32>(0f, (ceil(_e295) + (8f * _e297))));
    let _e302 = lo_1;
    let _e303 = (*grid_1);
    let _e305 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e302 / _e303), 0f);
    let _e307 = hi_1;
    let _e308 = (*grid_1);
    let _e310 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e307 / _e308), 0f);
    let _e312 = row;
    return mix(_e305.xyz, _e310.xyz, vec3(fract(_e312)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e287 = (*i_1);
    let _e292 = unnamed_1.reflectionData[(4i + (2i * _e287))];
    center = _e292.xyz;
    let _e294 = (*i_1);
    let _e299 = unnamed_1.reflectionData[(5i + (2i * _e294))];
    extents = _e299.xyz;
    let _e301 = center;
    let _e302 = extents;
    let _e304 = (*p_2);
    low = ((_e301 - _e302) - _e304);
    let _e306 = center;
    let _e307 = extents;
    let _e309 = (*p_2);
    high = ((_e306 + _e307) - _e309);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e311 = axis;
        if (_e311 < 3i) {
            let _e313 = axis;
            let _e315 = (*r)[_e313];
            if (abs(_e315) >= 0.000001f) {
                let _e318 = t;
                let _e319 = axis;
                let _e321 = low[_e319];
                let _e322 = axis;
                let _e324 = (*r)[_e322];
                let _e326 = axis;
                let _e328 = high[_e326];
                let _e329 = axis;
                let _e331 = (*r)[_e329];
                t = min(_e318, max((_e321 / _e324), (_e328 / _e331)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e335 = axis;
            axis = (_e335 + 1i);
        }
    }
    let _e337 = t;
    if (_e337 < 100000000000000000000000000000f) {
        let _e339 = (*p_2);
        let _e340 = (*r);
        let _e341 = t;
        let _e345 = center;
        local_8 = ((_e339 + (_e340 * max(_e341, 0f))) - _e345);
    } else {
        let _e347 = (*r);
        local_8 = _e347;
    }
    let _e348 = local_8;
    return _e348;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e284 = (*i_2);
    let _e289 = unnamed_1.reflectionData[(4i + (2i * _e284))];
    shape = _e289;
    let _e290 = (*i_2);
    let _e295 = unnamed_1.reflectionData[(5i + (2i * _e290))];
    size_1 = _e295;
    let _e296 = size_1;
    let _e298 = (*p_3);
    let _e299 = shape;
    inside_2 = (_e296.xyz - abs((_e298 - _e299.xyz)));
    let _e305 = inside_2[0u];
    let _e307 = inside_2[1u];
    let _e309 = inside_2[2u];
    margin = min(_e305, min(_e307, _e309));
    let _e312 = margin;
    if (_e312 <= 0f) {
        return 0f;
    }
    let _e315 = shape[3u];
    if (_e315 > 0f) {
        let _e317 = margin;
        let _e319 = shape[3u];
        local_9 = min((_e317 / _e319), 1f);
    } else {
        local_9 = 1f;
    }
    let _e322 = local_9;
    return _e322;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e281 = unnamed_1.bakedLight[0i];
    let _e284 = (*x);
    let _e285 = (*y);
    let _e288 = textureLoad(environmentMapTexture, (vec2<i32>(_e281.xy) + vec2<i32>(_e284, _e285)), 0i);
    return _e288;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e280 = (*d_2);
    a_1 = abs(_e280);
    let _e282 = (*d_2);
    let _e285 = a_1[0u];
    let _e287 = a_1[1u];
    let _e290 = a_1[2u];
    p_4 = (_e282.xy / vec2(((_e285 + _e287) + _e290)));
    let _e295 = (*d_2)[2u];
    if (_e295 < 0f) {
        let _e297 = p_4;
        let _e303 = p_4[0u];
        let _e307 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e297.yx)) * vec2<f32>(select(-1f, 1f, (_e303 >= 0f)), select(-1f, 1f, (_e307 >= 0f))));
    }
    let _e312 = p_4;
    return ((_e312 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_4: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_1: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_3: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns: i32;
    var across: vec4<f32>;
    var light_3: vec3<f32>;
    var total: f32;
    var i_3: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_2: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_32: i32;
    var param_33: i32;
    var param_34: i32;
    var param_35: i32;
    var param_36: i32;
    var param_37: i32;
    var param_38: i32;
    var param_39: i32;

    let _e325 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e325.xyz);
    let _e329 = count_1[0u];
    if (_e329 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e333 = unnamed_1.bakedLight[2i];
    spacing = _e333.xyz;
    let _e335 = count_1;
    last = vec3<f32>((_e335 - vec3(1i)));
    let _e339 = world_1;
    let _e342 = unnamed_1.bakedLight[1i];
    let _e345 = spacing;
    cell = ((_e339 - _e342.xyz) / _e345);
    let _e347 = cell;
    let _e349 = cell;
    let _e350 = last;
    beyond = max(max(-(_e347), (_e349 - _e350)), vec3<f32>(0f, 0f, 0f));
    let _e355 = beyond[0u];
    let _e357 = beyond[1u];
    let _e359 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e355, max(_e357, _e359)))), 1f);
    let _e365 = inside_3;
    if (_e365 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e368 = spacing[0u];
    let _e370 = spacing[1u];
    let _e372 = spacing[2u];
    nearest = min(_e368, min(_e370, _e372));
    let _e375 = world_1;
    let _e376 = (*n_4);
    let _e378 = (*v_2);
    let _e382 = nearest;
    from_ = (_e375 + ((((_e376 * 0.6f) + (_e378 * 0.4f)) * 0.25f) * _e382));
    let _e385 = cell;
    let _e387 = last;
    low_1 = vec3<i32>(clamp(floor(_e385), vec3<f32>(0f, 0f, 0f), _e387));
    let _e390 = cell;
    let _e391 = low_1;
    part = clamp((_e390 - vec3<f32>(_e391)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e398 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e398) / 8i);
    let _e401 = (*n_4);
    across = vec4<f32>(1f, _e401.x, _e401.y, _e401.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e406 = i_3;
        if (_e406 < 8i) {
            let _e408 = i_3;
            let _e410 = i_3;
            let _e414 = i_3;
            corner = vec3<i32>((_e408 & 1i), ((_e410 >> u32(1i)) & 1i), (_e414 >> u32(2i)));
            let _e418 = part;
            let _e421 = part;
            let _e422 = corner;
            share = mix((vec3(1f) - _e418), _e421, vec3<f32>(_e422));
            let _e426 = share[0u];
            let _e428 = share[1u];
            let _e431 = share[2u];
            weight = ((_e426 * _e428) * _e431);
            let _e433 = weight;
            if (_e433 < 0.0001f) {
                continue;
            }
            let _e435 = low_1;
            let _e436 = corner;
            let _e438 = count_1;
            at_2 = min((_e435 + _e436), (_e438 - vec3(1i)));
            let _e443 = at_2[2u];
            let _e445 = count_1[1u];
            let _e448 = at_2[1u];
            let _e451 = count_1[0u];
            let _e454 = at_2[0u];
            index = ((((_e443 * _e445) + _e448) * _e451) + _e454);
            let _e456 = index;
            let _e457 = columns;
            x_1 = ((_e456 - (i32(floor((f32(_e456) / f32(_e457)))) * _e457)) * 8i);
            let _e469 = unnamed_1.bakedLight[1i][3u];
            let _e471 = index;
            let _e472 = columns;
            y_1 = (i32(_e469) + ((_e471 / _e472) * 9i));
            let _e478 = unnamed_1.bakedLight[1i];
            let _e480 = at_2;
            let _e482 = spacing;
            probe = (_e478.xyz + (vec3<f32>(_e480) * _e482));
            let _e485 = probe;
            let _e486 = world_1;
            param_27 = (_e485 - _e486);
            let _e488 = (*n_4);
            param_28 = _e488;
            let _e489 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
            let _e490 = (*n_4);
            facing = ((0.5f * dot(_e489, _e490)) + 0.5f);
            let _e494 = facing;
            let _e495 = facing;
            let _e498 = weight;
            weight = (_e498 * ((_e494 * _e495) + 0.05f));
            let _e500 = from_;
            let _e501 = probe;
            away_1 = (_e500 - _e501);
            let _e503 = away_1;
            range = length(_e503);
            let _e505 = x_1;
            let _e507 = y_1;
            let _e513 = away_1;
            param_29 = _e513;
            let _e514 = (*n_4);
            param_30 = _e514;
            let _e515 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
            param_31 = _e515;
            let _e516 = octahedral_u0028_vf3_u003b((&param_31));
            tile = ((vec2<f32>(f32(_e505), f32((_e507 + 1i))) + vec2(1f)) + (_e516 * 6f));
            let _e521 = unnamed_1.bakedLight[0i];
            let _e523 = tile;
            let _e525 = textureDimensions(environmentMapTexture, 0i);
            let _e529 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e521.xy + _e523) / vec2<f32>(vec2<i32>(_e525))), 0f);
            moments = _e529.xy;
            let _e531 = range;
            let _e533 = moments[0u];
            if (_e531 > _e533) {
                let _e536 = moments[1u];
                let _e538 = moments[0u];
                let _e540 = moments[0u];
                variance = abs((_e536 - (_e538 * _e540)));
                let _e544 = range;
                let _e546 = moments[0u];
                past = (_e544 - _e546);
                let _e548 = variance;
                let _e549 = variance;
                let _e550 = past;
                let _e551 = past;
                seen = (_e548 / max((_e549 + (_e550 * _e551)), 0.00000001f));
                let _e556 = seen;
                let _e557 = seen;
                let _e559 = seen;
                let _e562 = weight;
                weight = (_e562 * max(((_e556 * _e557) * _e559), 0.0001f));
            }
            let _e564 = x_1;
            param_32 = (_e564 + 3i);
            let _e566 = y_1;
            param_33 = _e566;
            let _e567 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_32), (&param_33));
            if (_e567.x < 0.5f) {
                let _e570 = weight;
                weight = (_e570 * 0.001f);
            }
            let _e572 = weight;
            let _e573 = x_1;
            param_34 = _e573;
            let _e574 = y_1;
            param_35 = _e574;
            let _e575 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_34), (&param_35));
            let _e576 = across;
            let _e578 = x_1;
            param_36 = (_e578 + 1i);
            let _e580 = y_1;
            param_37 = _e580;
            let _e581 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_36), (&param_37));
            let _e582 = across;
            let _e584 = x_1;
            param_38 = (_e584 + 2i);
            let _e586 = y_1;
            param_39 = _e586;
            let _e587 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_38), (&param_39));
            let _e588 = across;
            let _e593 = light_3;
            light_3 = (_e593 + (max(vec3<f32>(dot(_e575, _e576), dot(_e581, _e582), dot(_e587, _e588)), vec3<f32>(0f, 0f, 0f)) * _e572));
            let _e595 = weight;
            let _e596 = total;
            total = (_e596 + _e595);
            continue;
        } else {
            break;
        }
        continuing {
            let _e598 = i_3;
            i_3 = (_e598 + 1i);
        }
    }
    let _e600 = light_3;
    let _e601 = total;
    let _e604 = (_e600 / vec3(max(_e601, 0.000000000001f)));
    let _e605 = inside_3;
    return vec4<f32>(_e604.x, _e604.y, _e604.z, _e605);
}

fn lightmapLight_u0028_vf3_u003b(n_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_40: i32;
    var param_41: i32;
    var at_3: vec2<f32>;
    var size_2: vec2<f32>;
    var light_4: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;

    let _e291 = lightmapCoord_1[2u];
    chart = i32((_e291 + 0.5f));
    let _e297 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e297);
    let _e299 = chart;
    let _e300 = width;
    let _e311 = unnamed_1.bakedLight[2i][3u];
    let _e313 = chart;
    let _e314 = width;
    param_40 = (_e299 - (i32(floor((f32(_e299) / f32(_e300)))) * _e300));
    param_41 = (i32(_e311) + (_e313 / _e314));
    let _e317 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_40), (&param_41));
    place = _e317;
    let _e320 = unnamed_1.bakedLight[0i];
    let _e322 = place;
    let _e327 = lightmapCoord_1;
    let _e330 = place;
    at_3 = (((_e320.xy + _e322.xy) + vec2(0.5f)) + (clamp(_e327.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e330.zw - vec2(1f))));
    let _e336 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e336));
    let _e339 = at_3;
    let _e340 = size_2;
    let _e342 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e339 / _e340), 0f);
    light_4 = _e342.xyz;
    let _e344 = at_3;
    let _e348 = unnamed_1.bakedLight[0i][3u];
    let _e351 = size_2;
    let _e353 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e344 + vec2<f32>(0f, _e348)) / _e351), 0f);
    from_1 = _e353.xyz;
    let _e355 = from_1;
    let _e356 = surfaceNormal_1;
    param_42 = _e356;
    let _e357 = (*n_5);
    param_43 = _e357;
    let _e358 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    flatLight = (1f + max(dot(_e355, _e358), 0f));
    let _e362 = light_4;
    let _e363 = from_1;
    let _e364 = (*n_5);
    let _e367 = flatLight;
    return (_e362 * clamp(((1f + dot(_e363, _e364)) / _e367), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var phi_5004_: bool;

    phi_5004_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e287 = unnamed_1.bakedLight[0i][2u];
        phi_5004_ = (_e287 < 0.5f);
    }
    let _e290 = phi_5004_;
    if _e290 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e293 = unnamed_1.skyLight[1i];
    let _e294 = _e293.xyz;
    let _e300 = lightmapCoord_1[2u];
    if (_e300 > -0.5f) {
        let _e302 = (*n_6);
        param_44 = _e302;
        let _e303 = lightmapLight_u0028_vf3_u003b((&param_44));
        local_10 = vec4<f32>(_e303.x, _e303.y, _e303.z, 1f);
    } else {
        let _e308 = (*n_6);
        param_45 = _e308;
        let _e309 = (*v_3);
        param_46 = _e309;
        let _e310 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
        local_10 = _e310;
    }
    let _e311 = local_10;
    return (vec4<f32>(_e294.x, _e294.y, _e294.z, 1f) * _e311);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4486_: bool;

    phi_4486_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e281 = unnamed_1.reflectionData[3i][0u];
        phi_4486_ = (_e281 < 0.5f);
    }
    let _e284 = phi_4486_;
    if _e284 {
        return 1f;
    }
    let _e285 = gl_FragCoord_1;
    let _e288 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e285.xy), 0i);
    return _e288.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e279 = (*ndc_1);
    uv_3 = ((_e279.xy * 0.5f) + vec2(0.5f));
    let _e285 = uv_3[1u];
    uv_3[1u] = (1f - _e285);
    let _e288 = uv_3;
    return _e288;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_7: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_1: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start: vec3<f32>;
    var last_1: f32;
    var found: f32;
    var k: i32;
    var f_1: f32;
    var t_1: f32;
    var q_1: vec3<f32>;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_3: f32;
    var param_47: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_48: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_49: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_50: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_51: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3890_: bool;
    var phi_3897_: bool;
    var phi_3905_: bool;
    var phi_3912_: bool;
    var phi_4016_: bool;
    var phi_4037_: bool;

    let _e332 = unnamed_1.reflectionData[0i];
    settings = _e332;
    let _e335 = unnamed_1.reflectionData[1i];
    history = _e335;
    phi_3890_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e340 = unnamed_1.reflectionData[3i][1u];
        phi_3890_ = (_e340 < 0.5f);
    }
    let _e343 = phi_3890_;
    phi_3897_ = _e343;
    if !(_e343) {
        let _e346 = history[2u];
        phi_3897_ = (_e346 < 0.5f);
    }
    let _e349 = phi_3897_;
    phi_3905_ = _e349;
    if !(_e349) {
        let _e351 = (*roughness_3);
        let _e353 = history[0u];
        phi_3905_ = (_e351 >= _e353);
    }
    let _e356 = phi_3905_;
    phi_3912_ = _e356;
    if !(_e356) {
        let _e359 = settings[0u];
        phi_3912_ = (_e359 <= 0f);
    }
    let _e362 = phi_3912_;
    if _e362 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e363 = (*v_4);
    let _e365 = (*n_7);
    r_1 = reflect(-(_e363), _e365);
    let _e368 = settings[1u];
    reach_1 = _e368;
    let _e370 = settings[3u];
    thickness = _e370;
    let _e372 = settings[2u];
    steps = i32(_e372);
    let _e375 = unnamed.camera;
    let _e377 = world_1;
    eyeDistance = distance(_e375.xyz, _e377);
    let _e379 = world_1;
    let _e380 = (*n_7);
    let _e381 = eyeDistance;
    start = (_e379 + (_e380 * max(0.01f, (0.002f * _e381))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e386 = k;
        if (_e386 <= 64i) {
            let _e388 = k;
            let _e389 = steps;
            if (_e388 > _e389) {
                break;
            }
            let _e391 = k;
            let _e393 = steps;
            f_1 = (f32(_e391) / f32(_e393));
            let _e396 = reach_1;
            let _e397 = f_1;
            let _e399 = f_1;
            t_1 = ((_e396 * _e397) * _e399);
            let _e401 = start;
            let _e402 = r_1;
            let _e403 = t_1;
            q_1 = (_e401 + (_e402 * _e403));
            let _e408 = unnamed_1.reflectionMatrices[0i];
            let _e409 = q_1;
            clip = (_e408 * vec4<f32>(_e409.x, _e409.y, _e409.z, 1f));
            let _e416 = clip[3u];
            if (_e416 <= 0f) {
                break;
            }
            let _e418 = clip;
            let _e421 = clip[3u];
            ndc_2 = (_e418.xyz / vec3(_e421));
            let _e424 = ndc_2;
            let _e428 = any((abs(_e424.xy) > vec2<f32>(1f, 1f)));
            phi_4016_ = _e428;
            if !(_e428) {
                let _e431 = ndc_2[2u];
                phi_4016_ = (_e431 > 1f);
            }
            let _e434 = phi_4016_;
            if _e434 {
                break;
            }
            let _e435 = ndc_2;
            param_47 = _e435;
            let _e436 = historyUV_u0028_vf3_u003b((&param_47));
            let _e437 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e436, 0f);
            d_3 = _e437.x;
            let _e439 = d_3;
            let _e440 = (_e439 < 0.9999998f);
            phi_4037_ = _e440;
            if _e440 {
                let _e441 = d_3;
                let _e443 = ndc_2[2u];
                phi_4037_ = (_e441 < _e443);
            }
            let _e446 = phi_4037_;
            if _e446 {
                let _e449 = unnamed_1.reflectionMatrices[1i];
                let _e450 = ndc_2;
                let _e451 = _e450.xy;
                let _e452 = d_3;
                h_1 = (_e449 * vec4<f32>(_e451.x, _e451.y, _e452, 1f));
                let _e458 = unnamed.camera;
                let _e460 = q_1;
                let _e463 = unnamed.camera;
                let _e465 = h_1;
                let _e468 = h_1[3u];
                gap_1 = (distance(_e458.xyz, _e460) - distance(_e463.xyz, (_e465.xyz / vec3(_e468))));
                let _e473 = gap_1;
                let _e474 = thickness;
                let _e475 = t_1;
                let _e476 = last_1;
                if (_e473 < (_e474 + (_e475 - _e476))) {
                    let _e480 = t_1;
                    found = _e480;
                    break;
                }
            }
            let _e481 = t_1;
            last_1 = _e481;
            continue;
        } else {
            break;
        }
        continuing {
            let _e482 = k;
            k = (_e482 + 1i);
        }
    }
    let _e484 = found;
    if (_e484 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e486 = last_1;
    lo_2 = _e486;
    let _e487 = found;
    hi_2 = _e487;
    k_1 = 0i;
    loop {
        let _e488 = k_1;
        if (_e488 < 6i) {
            let _e490 = lo_2;
            let _e491 = hi_2;
            mid = (0.5f * (_e490 + _e491));
            let _e496 = unnamed_1.reflectionMatrices[0i];
            let _e497 = start;
            let _e498 = r_1;
            let _e499 = mid;
            let _e501 = (_e497 + (_e498 * _e499));
            clip_1 = (_e496 * vec4<f32>(_e501.x, _e501.y, _e501.z, 1f));
            let _e507 = clip_1;
            let _e510 = clip_1[3u];
            ndc_3 = (_e507.xyz / vec3(_e510));
            let _e513 = ndc_3;
            param_48 = _e513;
            let _e514 = historyUV_u0028_vf3_u003b((&param_48));
            let _e515 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e514, 0f);
            d_4 = _e515.x;
            let _e517 = d_4;
            let _e519 = ndc_3[2u];
            if (_e517 < _e519) {
                let _e521 = mid;
                hi_2 = _e521;
            } else {
                let _e522 = mid;
                lo_2 = _e522;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e523 = k_1;
            k_1 = (_e523 + 1i);
        }
    }
    let _e527 = unnamed_1.reflectionMatrices[0i];
    let _e528 = start;
    let _e529 = r_1;
    let _e530 = hi_2;
    let _e532 = (_e528 + (_e529 * _e530));
    clip_2 = (_e527 * vec4<f32>(_e532.x, _e532.y, _e532.z, 1f));
    let _e538 = clip_2;
    let _e541 = clip_2[3u];
    ndc_4 = (_e538.xyz / vec3(_e541));
    let _e544 = ndc_4;
    param_49 = _e544;
    let _e545 = historyUV_u0028_vf3_u003b((&param_49));
    uv_4 = _e545;
    let _e546 = uv_4;
    let _e547 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e546, 0f);
    d_5 = _e547.x;
    let _e549 = d_5;
    if (_e549 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e553 = unnamed_1.reflectionMatrices[1i];
    let _e554 = ndc_4;
    let _e555 = _e554.xy;
    let _e556 = d_5;
    h_2 = (_e553 * vec4<f32>(_e555.x, _e555.y, _e556, 1f));
    let _e561 = h_2;
    let _e564 = h_2[3u];
    hit_1 = (_e561.xyz / vec3(_e564));
    let _e569 = unnamed_1.reflectionMatrices[2i];
    let _e570 = hit_1;
    before = (_e569 * vec4<f32>(_e570.x, _e570.y, _e570.z, 1f));
    let _e577 = before[3u];
    if (_e577 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e579 = before;
    let _e582 = before[3u];
    previous = (_e579.xyz / vec3(_e582));
    let _e585 = previous;
    if any((abs(_e585.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e590 = previous;
    param_50 = _e590;
    let _e591 = historyUV_u0028_vf3_u003b((&param_50));
    back = _e591;
    let _e592 = back;
    let _e593 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e592, 0f);
    pd = _e593.x;
    let _e595 = pd;
    if (_e595 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e599 = unnamed_1.reflectionMatrices[3i];
    let _e600 = previous;
    let _e601 = _e600.xy;
    let _e602 = pd;
    ph = (_e599 * vec4<f32>(_e601.x, _e601.y, _e602, 1f));
    let _e607 = thickness;
    let _e610 = unnamed.camera;
    let _e612 = hit_1;
    tolerance = max((0.5f * _e607), (0.02f * distance(_e610.xyz, _e612)));
    let _e616 = ph;
    let _e619 = ph[3u];
    let _e622 = hit_1;
    let _e624 = tolerance;
    if (distance((_e616.xyz / vec3(_e619)), _e622) > _e624) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e626 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e626));
    let _e629 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e629));
    let _e634 = back;
    let _e635 = size_3;
    let _e638 = limit_1;
    let _e640 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e634, (vec2(0.5f) / _e635), _e638), 0f);
    c_6 = _e640.xyz;
    let _e642 = (*roughness_3);
    let _e643 = (*roughness_3);
    let _e645 = hi_2;
    let _e648 = unnamed.camera;
    let _e650 = hit_1;
    spread = min((((_e642 * _e643) * _e645) / max(distance(_e648.xyz, _e650), 0.1f)), 0.05f);
    let _e655 = spread;
    let _e657 = size_3[1u];
    if ((_e655 * _e657) >= 1f) {
        let _e660 = spread;
        let _e662 = size_3[1u];
        let _e665 = size_3[0u];
        let _e667 = spread;
        o = vec2<f32>(((_e660 * _e662) / _e665), _e667);
        let _e669 = back;
        let _e670 = o;
        let _e672 = size_3;
        let _e675 = limit_1;
        let _e677 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e669 + _e670), (vec2(0.5f) / _e672), _e675), 0f);
        let _e679 = c_6;
        c_6 = (_e679 + _e677.xyz);
        let _e681 = back;
        let _e682 = o;
        let _e684 = size_3;
        let _e687 = limit_1;
        let _e689 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e681 - _e682), (vec2(0.5f) / _e684), _e687), 0f);
        let _e691 = c_6;
        c_6 = (_e691 + _e689.xyz);
        let _e693 = back;
        let _e695 = o[0u];
        let _e697 = o[1u];
        let _e701 = size_3;
        let _e704 = limit_1;
        let _e706 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e693 + vec2<f32>(_e695, -(_e697))), (vec2(0.5f) / _e701), _e704), 0f);
        let _e708 = c_6;
        c_6 = (_e708 + _e706.xyz);
        let _e710 = back;
        let _e712 = o[0u];
        let _e715 = o[1u];
        let _e718 = size_3;
        let _e721 = limit_1;
        let _e723 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e710 + vec2<f32>(-(_e712), _e715)), (vec2(0.5f) / _e718), _e721), 0f);
        let _e725 = c_6;
        c_6 = (_e725 + _e723.xyz);
        let _e727 = c_6;
        c_6 = (_e727 * 0.2f);
    }
    let _e730 = surfaceMode[1u];
    if (_e730 < 0.5f) {
        let _e732 = c_6;
        param_51 = _e732;
        let _e733 = srgbToLinear_u0028_vf3_u003b((&param_51));
        c_6 = _e733;
    }
    let _e736 = unnamed.sun[3u];
    let _e738 = c_6;
    c_6 = (_e738 / vec3(max(_e736, 0.000001f)));
    let _e741 = uv_4;
    let _e742 = uv_4;
    let _e746 = back;
    let _e747 = back;
    edge_1 = min(min(_e741, (vec2(1f) - _e742)), min(_e746, (vec2(1f) - _e747)));
    let _e753 = edge_1[0u];
    let _e755 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e753, _e755));
    let _e758 = hi_2;
    let _e759 = reach_1;
    let _e763 = confidence;
    confidence = (_e763 * (1f - smoothstep(0.75f, 1f, (_e758 / _e759))));
    let _e766 = history[0u];
    let _e769 = history[0u];
    let _e770 = (*roughness_3);
    let _e773 = confidence;
    confidence = (_e773 * (1f - smoothstep((0.7f * _e766), _e769, _e770)));
    let _e775 = r_1;
    let _e776 = (*v_4);
    let _e780 = confidence;
    confidence = (_e780 * (1f - smoothstep(0.55f, 0.9f, dot(_e775, _e776))));
    let _e782 = c_6;
    let _e783 = max(_e782, vec3<f32>(0f, 0f, 0f));
    let _e784 = confidence;
    let _e786 = settings[0u];
    return vec4<f32>(_e783.x, _e783.y, _e783.z, (_e784 * _e786));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: f32;
    var baked: vec4<f32>;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_2: vec4<f32>;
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
    var param_57: i32;
    var param_58: vec3<f32>;
    var scale: f32;
    var param_59: i32;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: f32;
    var param_64: vec2<f32>;
    var param_65: f32;
    var param_66: f32;
    var param_67: vec2<f32>;
    var param_68: vec3<f32>;
    var param_69: f32;
    var param_70: vec2<f32>;
    var param_71: f32;
    var param_72: vec2<f32>;
    var param_73: vec3<f32>;
    var param_74: f32;
    var param_75: vec2<f32>;
    var param_76: f32;
    var param_77: f32;
    var param_78: vec2<f32>;
    var param_79: vec3<f32>;
    var param_80: f32;
    var param_81: vec2<f32>;
    var param_82: f32;
    var param_83: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_84: vec2<f32>;
    var param_85: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e347 = unnamed_1.localLights[0i][1u];
    intensity = _e347;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e348 = (*n_8);
    param_52 = _e348;
    let _e349 = (*v_5);
    param_53 = _e349;
    let _e350 = (*roughness_4);
    param_54 = _e350;
    let _e351 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_52), (&param_53), (&param_54));
    traced = _e351;
    let _e352 = screenOcclusion_u0028_();
    let _e353 = (*ao_1);
    (*ao_1) = (_e353 * _e352);
    let _e355 = (*n_8);
    param_55 = _e355;
    let _e356 = (*v_5);
    param_56 = _e356;
    let _e357 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
    baked = _e357;
    let _e358 = intensity;
    if (_e358 < 0f) {
        let _e360 = baked;
        let _e363 = baked[3u];
        let _e366 = (*base_2);
        let _e368 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e360.xyz, vec3(_e363)) * _e366) * (1f - _e368));
        let _e372 = traced[3u];
        if (_e372 > 0f) {
            let _e374 = (*n_8);
            let _e375 = (*v_5);
            nv = clamp(dot(_e374, _e375), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e378 = (*roughness_4);
            let _e379 = c0_;
            let _e381 = c1_;
            q_2 = ((_e379 * _e378) + _e381);
            let _e384 = q_2[0u];
            let _e386 = q_2[0u];
            let _e388 = nv;
            let _e393 = q_2[0u];
            let _e396 = q_2[1u];
            a004_ = ((min((_e384 * _e386), exp2((-9.28f * _e388))) * _e393) + _e396);
            let _e398 = a004_;
            let _e400 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e398) + _e400.zw);
            let _e403 = traced;
            let _e406 = traced[3u];
            let _e408 = (*base_2);
            let _e409 = (*metallic_1);
            let _e413 = ab[0u];
            let _e416 = ab[1u];
            let _e420 = (*ao_1);
            (*reflection_1) = (((_e403.xyz * _e406) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e408, vec3(_e409)) * _e413) + vec3(_e416))) * _e420);
        }
        let _e422 = ambient;
        let _e423 = (*ao_1);
        let _e425 = (*reflection_1);
        return ((_e422 * _e423) + _e425);
    }
    let _e430 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e430, 1f);
    let _e432 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e432));
    let _e435 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e435).x) / 6f);
    let _e443 = unnamed_1.bakedLight[3i][3u];
    if (_e443 > 0f) {
        let _e448 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e448;
        let _e449 = textureDimensions(environmentMapTexture, 0i);
        let _e452 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e449)) / vec2(_e452));
    }
    let _e455 = (*v_5);
    let _e457 = (*n_8);
    r_2 = reflect(-(_e455), _e457);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e462 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e462);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e464 = i_4;
        if (_e464 < 4i) {
            let _e466 = i_4;
            let _e467 = probes;
            let _e469 = rest;
            if ((_e466 >= _e467) || (_e469 <= 0f)) {
                break;
            }
            let _e472 = i_4;
            param_57 = _e472;
            let _e473 = world_1;
            param_58 = _e473;
            let _e474 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e475 = rest;
            w = min(_e474, _e475);
            let _e477 = w;
            if (_e477 <= 0f) {
                continue;
            }
            let _e479 = w;
            let _e480 = i_4;
            let _e486 = unnamed_1.reflectionData[(5i + (2i * _e480))][3u];
            scale = (_e479 * _e486);
            let _e488 = scale;
            let _e489 = i_4;
            param_59 = _e489;
            let _e490 = world_1;
            param_60 = _e490;
            let _e491 = r_2;
            param_61 = _e491;
            let _e492 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e492;
            let _e493 = pitch_3;
            param_63 = _e493;
            let _e494 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e495 = i_4;
            param_64 = _e494;
            param_65 = f32((_e495 + 1i));
            let _e498 = (*roughness_4);
            param_66 = _e498;
            let _e499 = grid_2;
            param_67 = _e499;
            let _e500 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e502 = prefiltered;
            prefiltered = (_e502 + (_e500 * _e488));
            let _e504 = scale;
            let _e505 = (*n_8);
            param_68 = _e505;
            let _e506 = pitch_3;
            param_69 = _e506;
            let _e507 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e508 = i_4;
            param_70 = _e507;
            param_71 = f32((_e508 + 1i));
            let _e511 = grid_2;
            param_72 = _e511;
            let _e512 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e514 = irradianceOverPi;
            irradianceOverPi = (_e514 + (_e512 * _e504));
            let _e516 = w;
            let _e517 = rest;
            rest = (_e517 - _e516);
            continue;
        } else {
            break;
        }
        continuing {
            let _e519 = i_4;
            i_4 = (_e519 + 1i);
        }
    }
    let _e521 = rest;
    if (_e521 > 0f) {
        let _e523 = rest;
        let _e524 = intensity;
        let _e526 = r_2;
        param_73 = _e526;
        let _e527 = pitch_3;
        param_74 = _e527;
        let _e528 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e528;
        param_76 = 0f;
        let _e529 = (*roughness_4);
        param_77 = _e529;
        let _e530 = grid_2;
        param_78 = _e530;
        let _e531 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e533 = prefiltered;
        prefiltered = (_e533 + (_e531 * (_e523 * _e524)));
        let _e535 = rest;
        let _e536 = intensity;
        let _e538 = (*n_8);
        param_79 = _e538;
        let _e539 = pitch_3;
        param_80 = _e539;
        let _e540 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e540;
        param_82 = 0f;
        let _e541 = grid_2;
        param_83 = _e541;
        let _e542 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e544 = irradianceOverPi;
        irradianceOverPi = (_e544 + (_e542 * (_e535 * _e536)));
    }
    let _e547 = baked[3u];
    if (_e547 > 0f) {
        let _e549 = baked;
        let _e552 = irradianceOverPi;
        dark = min(1f, (dot(_e549.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e552, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e557 = dark;
        let _e559 = baked[3u];
        let _e561 = prefiltered;
        prefiltered = (_e561 * mix(1f, _e557, _e559));
        let _e563 = irradianceOverPi;
        let _e564 = baked;
        let _e567 = baked[3u];
        irradianceOverPi = mix(_e563, _e564.xyz, vec3(_e567));
    }
    let _e570 = prefiltered;
    let _e571 = traced;
    let _e574 = traced[3u];
    prefiltered = mix(_e570, _e571.xyz, vec3(_e574));
    let _e577 = (*n_8);
    let _e578 = (*v_5);
    let _e581 = (*roughness_4);
    param_84 = vec2<f32>(clamp(dot(_e577, _e578), 0f, 1f), _e581);
    let _e583 = pitch_3;
    param_85 = _e583;
    let _e584 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e584;
    let _e585 = lut;
    let _e587 = grid_2;
    let _e589 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e585 + vec2<f32>(0f, 7f)) / _e587), 0f);
    ab_1 = _e589.xy;
    let _e591 = (*base_2);
    let _e592 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e591, vec3(_e592));
    let _e595 = f0_;
    let _e597 = ab_1[0u];
    let _e600 = ab_1[1u];
    f_2 = ((_e595 * _e597) + vec3(_e600));
    let _e603 = (*ao_1);
    let _e604 = prefiltered;
    let _e606 = f_2;
    (*reflection_1) = ((_e604 * _e603) * _e606);
    let _e608 = (*reflection_1);
    let _e609 = (*ao_1);
    let _e610 = irradianceOverPi;
    let _e612 = (*base_2);
    let _e614 = (*metallic_1);
    let _e617 = f_2;
    return (_e608 + ((((_e610 * _e609) * _e612) * (1f - _e614)) * (vec3(1f) - _e617)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_11: i32;
    var param_88: vec3<f32>;
    var clip_3: vec4<f32>;
    var p_5: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_3: vec2<f32>;
    var z: f32;
    var a_2: f32;
    var b: f32;
    var c_7: f32;
    var d_6: f32;
    var phi_2991_: bool;
    var phi_3002_: bool;

    let _e308 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e308));
    let _e311 = size_4;
    tile_1 = (_e311 / vec2<f32>(6f, 4f));
    let _e313 = (*distanceToLight);
    let _e316 = tile_1[0u];
    footprint = ((2f * _e313) / _e316);
    let _e318 = (*spot);
    if _e318 {
        let _e319 = (*outerCos);
        let _e320 = (*outerCos);
        let _e325 = (*outerCos);
        let _e329 = footprint;
        footprint = (_e329 * min(1f, (sqrt(max(0f, (1f - (_e319 * _e320)))) / max(0.001f, _e325))));
    }
    let _e331 = surfaceNormal_1;
    param_86 = _e331;
    param_87 = vec3<f32>(0f, 1f, 0f);
    let _e332 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
    normal = _e332;
    let _e333 = normal;
    let _e334 = (*l);
    nl = dot(_e333, _e334);
    let _e336 = nl;
    if (_e336 < 0f) {
        let _e338 = normal;
        normal = -(_e338);
    }
    let _e340 = world_1;
    let _e341 = footprint;
    let _e342 = normal;
    let _e343 = nl;
    let _e344 = nl;
    let _e350 = (*l);
    receiver = (_e340 + (((_e342 * sqrt(max(0f, (1f - (_e343 * _e344))))) + (_e350 * 0.125f)) * _e341));
    let _e355 = (*spot);
    if _e355 {
        local_11 = 0i;
    } else {
        let _e356 = receiver;
        let _e357 = (*position);
        param_88 = (_e356 - _e357);
        let _e359 = pointFace_u0028_vf3_u003b((&param_88));
        local_11 = _e359;
    }
    let _e360 = local_11;
    face_3 = _e360;
    let _e361 = (*slot);
    let _e363 = face_3;
    let _e367 = unnamed_1.localMatrices[((6i * _e361) + _e363)];
    let _e368 = receiver;
    clip_3 = (_e367 * vec4<f32>(_e368.x, _e368.y, _e368.z, 1f));
    let _e375 = clip_3[3u];
    if (_e375 <= 0f) {
        return 1f;
    }
    let _e377 = clip_3;
    let _e380 = clip_3[3u];
    p_5 = (_e377.xyz / vec3(_e380));
    let _e384 = p_5[2u];
    let _e385 = (_e384 < 0f);
    phi_2991_ = _e385;
    if !(_e385) {
        let _e388 = p_5[2u];
        phi_2991_ = (_e388 > 1f);
    }
    let _e391 = phi_2991_;
    phi_3002_ = _e391;
    if !(_e391) {
        let _e393 = p_5;
        phi_3002_ = any((abs(_e393.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e399 = phi_3002_;
    if _e399 {
        return 1f;
    }
    let _e400 = p_5;
    uv_5 = ((_e400.xy * 0.5f) + vec2(0.5f));
    let _e406 = uv_5[1u];
    uv_5[1u] = (1f - _e406);
    let _e409 = uv_5;
    let _e410 = tile_1;
    texel_1 = ((_e409 * _e410) - vec2(0.5f));
    let _e414 = texel_1;
    first_1 = (floor(_e414) + vec2(0.5f));
    let _e418 = tile_1;
    let _e419 = face_3;
    let _e421 = (*slot);
    origin = (_e418 * vec2<f32>(f32(_e419), f32(_e421)));
    let _e425 = origin;
    let _e426 = first_1;
    let _e427 = tile_1;
    let _e432 = size_4;
    lo_3 = ((_e425 + clamp(_e426, vec2<f32>(0.5f, 0.5f), (_e427 - vec2(0.5f)))) / _e432);
    let _e434 = origin;
    let _e435 = first_1;
    let _e438 = tile_1;
    let _e443 = size_4;
    hi_3 = ((_e434 + clamp((_e435 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e438 - vec2(0.5f)))) / _e443);
    let _e445 = texel_1;
    f_3 = fract(_e445);
    let _e448 = p_5[2u];
    z = (_e448 - 0.0000005f);
    let _e450 = z;
    let _e451 = lo_3;
    let _e452 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e451, 0f);
    a_2 = step(_e450, _e452.x);
    let _e455 = z;
    let _e457 = hi_3[0u];
    let _e459 = lo_3[1u];
    let _e461 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e457, _e459), 0f);
    b = step(_e455, _e461.x);
    let _e464 = z;
    let _e466 = lo_3[0u];
    let _e468 = hi_3[1u];
    let _e470 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e466, _e468), 0f);
    c_7 = step(_e464, _e470.x);
    let _e473 = z;
    let _e474 = hi_3;
    let _e475 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e474, 0f);
    d_6 = step(_e473, _e475.x);
    let _e478 = a_2;
    let _e479 = b;
    let _e481 = f_3[0u];
    let _e483 = c_7;
    let _e484 = d_6;
    let _e486 = f_3[0u];
    let _e489 = f_3[1u];
    return mix(mix(_e478, _e479, _e481), mix(_e483, _e484, _e486), _e489);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e278 = (*index_1);
    let _e280 = (*index_1);
    let _e284 = textureLoad(localLightDataTexture, vec2<i32>((_e278 & 255i), (_e280 >> u32(8i))), 0i);
    return _e284;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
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
    var local_12: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e301 = (*v_6);
    let _e302 = (*l_1);
    param_89 = (_e301 + _e302);
    let _e304 = (*n_9);
    param_90 = _e304;
    let _e305 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    h_3 = _e305;
    let _e306 = (*n_9);
    let _e307 = (*l_1);
    nl_1 = clamp(dot(_e306, _e307), 0f, 1f);
    let _e310 = (*n_9);
    let _e311 = (*v_6);
    nv_1 = clamp(dot(_e310, _e311), 0f, 1f);
    let _e314 = (*n_9);
    let _e315 = h_3;
    nh = clamp(dot(_e314, _e315), 0f, 1f);
    let _e318 = (*v_6);
    let _e319 = h_3;
    vh = clamp(dot(_e318, _e319), 0f, 1f);
    let _e322 = (*roughness_5);
    let _e323 = (*roughness_5);
    alpha = (_e322 * _e323);
    let _e325 = alpha;
    let _e326 = alpha;
    a2_ = (_e325 * _e326);
    let _e328 = nh;
    let _e329 = nh;
    let _e332 = a2_;
    let _e333 = nh;
    let _e335 = nh;
    f_4 = ((1f - (_e328 * _e329)) + ((_e332 * _e333) * _e335));
    let _e338 = a2_;
    let _e339 = f_4;
    let _e341 = f_4;
    distribution = (_e338 / ((3.1415927f * _e339) * _e341));
    let _e344 = nl_1;
    let _e345 = nv_1;
    let _e346 = nv_1;
    let _e348 = a2_;
    let _e351 = a2_;
    let _e355 = nv_1;
    let _e356 = nl_1;
    let _e357 = nl_1;
    let _e359 = a2_;
    let _e362 = a2_;
    smith = ((_e344 * sqrt((((_e345 * _e346) * (1f - _e348)) + _e351))) + (_e355 * sqrt((((_e356 * _e357) * (1f - _e359)) + _e362))));
    let _e367 = smith;
    if (_e367 > 0f) {
        let _e369 = (*highlight);
        let _e370 = distribution;
        let _e372 = smith;
        local_12 = ((_e369 * _e370) * (0.5f / _e372));
    } else {
        local_12 = 0f;
    }
    let _e375 = local_12;
    specular = _e375;
    let _e376 = vh;
    schlick = pow((1f - _e376), 5f);
    let _e379 = (*base_3);
    let _e382 = specular;
    let _e384 = schlick;
    dielectric = mix((_e379 / vec3(3.1415927f)), vec3(_e382), vec3((0.04f + (0.96f * _e384))));
    let _e389 = (*base_3);
    let _e390 = schlick;
    let _e393 = specular;
    metal = (mix(_e389, vec3<f32>(1f, 1f, 1f), vec3(_e390)) * _e393);
    let _e395 = nl_1;
    let _e397 = dielectric;
    let _e398 = metal;
    let _e399 = (*metallic_2);
    return (mix(_e397, _e398, vec3(_e399)) * (3.1415927f * _e395));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_2: f32;
    var size_5: vec2<f32>;
    var origin_1: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_13: vec3<f32>;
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
    var q_3: vec3<f32>;
    var gap_2: f32;
    var phi_1441_: bool;
    var phi_1487_: bool;
    var phi_1619_: bool;
    var phi_1626_: bool;

    let _e310 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e310;
    let _e311 = reach_2;
    let _e313 = (NO_CONTACT_SHADOWS || (_e311 <= 0f));
    phi_1441_ = _e313;
    if !(_e313) {
        let _e315 = (*n_10);
        let _e316 = (*l_2);
        phi_1441_ = (dot(_e315, _e316) <= 0f);
    }
    let _e320 = phi_1441_;
    if _e320 {
        return 1f;
    }
    let _e321 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e321));
    let _e325 = unnamed_1.cameraViewProjection;
    let _e326 = (*p_6);
    origin_1 = (_e325 * vec4<f32>(_e326.x, _e326.y, _e326.z, 1f));
    let _e333 = unnamed_1.cameraViewProjection;
    let _e334 = (*l_2);
    let _e335 = reach_2;
    let _e336 = (_e334 * _e335);
    delta = (_e333 * vec4<f32>(_e336.x, _e336.y, _e336.z, 0f));
    let _e342 = origin_1;
    let _e343 = delta;
    end = (_e342 + _e343);
    let _e346 = origin_1[3u];
    let _e347 = (_e346 <= 0f);
    phi_1487_ = _e347;
    if !(_e347) {
        let _e350 = end[3u];
        phi_1487_ = (_e350 <= 0f);
    }
    let _e353 = phi_1487_;
    if _e353 {
        return 1f;
    }
    let _e354 = origin_1;
    let _e357 = origin_1[3u];
    screen = (_e354.xy / vec2(_e357));
    let _e360 = end;
    let _e363 = end[3u];
    let _e366 = screen;
    let _e368 = size_5;
    pixels = length((((_e360.xy / vec2(_e363)) - _e366) * (_e368 * 0.5f)));
    let _e372 = pixels;
    if (_e372 <= 1f) {
        return 1f;
    }
    let _e374 = pixels;
    weight_1 = smoothstep(1f, 4f, _e374);
    let _e376 = (*dpdx_);
    let _e377 = (*dpdy_);
    plane = cross(_e376, _e377);
    let _e379 = plane;
    let _e380 = plane;
    area = dot(_e379, _e380);
    let _e382 = area;
    if (_e382 > 0.00000000000000000001f) {
        let _e384 = plane;
        let _e385 = area;
        local_13 = (_e384 * inverseSqrt(_e385));
    } else {
        let _e388 = (*n_10);
        local_13 = _e388;
    }
    let _e389 = local_13;
    plane = _e389;
    let _e390 = plane;
    let _e391 = (*l_2);
    if (dot(_e390, _e391) < 0f) {
        let _e394 = plane;
        plane = -(_e394);
    }
    let _e396 = reach_2;
    let _e398 = (*dpdx_);
    let _e400 = (*dpdy_);
    clearance = max((0.01f * _e396), (0.1f * min(length(_e398), length(_e400))));
    let _e405 = origin_1;
    let _e407 = unnamed_1.cameraViewProjection;
    let _e408 = plane;
    let _e409 = reach_2;
    let _e411 = (_e408 * (0.02f * _e409));
    start_1 = (_e405 + (_e407 * vec4<f32>(_e411.x, _e411.y, _e411.z, 0f)));
    k_2 = 1i;
    loop {
        let _e418 = k_2;
        if (_e418 <= 8i) {
            let _e420 = k_2;
            t_2 = (f32(_e420) / 8f);
            let _e423 = start_1;
            let _e424 = delta;
            let _e425 = t_2;
            clip_4 = (_e423 + (_e424 * _e425));
            let _e429 = clip_4[3u];
            if (_e429 <= 0f) {
                break;
            }
            let _e431 = clip_4;
            let _e434 = clip_4[3u];
            ndc_5 = (_e431.xyz / vec3(_e434));
            let _e437 = ndc_5;
            let _e441 = any((abs(_e437.xy) > vec2<f32>(1f, 1f)));
            phi_1619_ = _e441;
            if !(_e441) {
                let _e444 = ndc_5[2u];
                phi_1619_ = (_e444 < 0f);
            }
            let _e447 = phi_1619_;
            phi_1626_ = _e447;
            if !(_e447) {
                let _e450 = ndc_5[2u];
                phi_1626_ = (_e450 > 1f);
            }
            let _e453 = phi_1626_;
            if _e453 {
                break;
            }
            let _e454 = ndc_5;
            let _e459 = size_5;
            let _e461 = size_5;
            let _e468 = size_5;
            uv_6 = ((floor(clamp((((_e454.xy * 0.5f) + vec2(0.5f)) * _e459), vec2<f32>(0f, 0f), (_e461 - vec2(1f)))) + vec2(0.5f)) / _e468);
            let _e470 = uv_6;
            center_1 = ((_e470 * 2f) - vec2(1f));
            let _e475 = uv_6[1u];
            uv_6[1u] = (1f - _e475);
            let _e478 = uv_6;
            let _e479 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e478, 0f);
            d_7 = _e479.x;
            let _e481 = d_7;
            let _e483 = ndc_5[2u];
            if (_e481 >= _e483) {
                continue;
            }
            let _e485 = uv_6;
            let _e486 = size_5;
            let _e488 = gl_FragCoord_1;
            offset = ((_e485 * _e486) - _e488.xy);
            let _e492 = gl_FragCoord_1[2u];
            let _e493 = (*depthSlope);
            let _e494 = offset;
            expected = (_e492 + dot(_e493, _e494));
            let _e497 = d_7;
            let _e498 = expected;
            let _e502 = offset[0u];
            let _e506 = offset[1u];
            if (abs((_e497 - _e498)) <= (0.0000004f * ((1f + abs(_e502)) + abs(_e506)))) {
                continue;
            }
            let _e512 = unnamed_1.cameraInverse;
            let _e513 = center_1;
            let _e514 = d_7;
            hit_2 = (_e512 * vec4<f32>(_e513.x, _e513.y, _e514, 1f));
            let _e520 = hit_2[3u];
            let _e521 = hit_2;
            let _e524 = (_e521.xyz / vec3(_e520));
            hit_2[0u] = _e524.x;
            hit_2[1u] = _e524.y;
            hit_2[2u] = _e524.z;
            let _e531 = hit_2;
            let _e533 = (*p_6);
            let _e535 = plane;
            let _e537 = clearance;
            if (dot((_e531.xyz - _e533), _e535) <= _e537) {
                continue;
            }
            let _e539 = (*p_6);
            let _e540 = plane;
            let _e542 = (*l_2);
            let _e543 = t_2;
            let _e546 = reach_2;
            q_3 = (_e539 + (((_e540 * 0.02f) + (_e542 * _e543)) * _e546));
            let _e550 = unnamed.camera;
            let _e552 = q_3;
            let _e555 = unnamed.camera;
            let _e557 = hit_2;
            gap_2 = (distance(_e550.xyz, _e552) - distance(_e555.xyz, _e557.xyz));
            let _e561 = gap_2;
            let _e562 = reach_2;
            let _e565 = gap_2;
            let _e566 = reach_2;
            if ((_e561 > (0.01f * _e562)) && (_e565 < _e566)) {
                let _e569 = k_2;
                let _e573 = weight_1;
                return mix(1f, (f32((_e569 - 1i)) / 8f), _e573);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e575 = k_2;
            k_2 = (_e575 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_7: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_2: f32;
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
    var local_14: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_7: f32;
    var offset_1: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var offset_2: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var offset_3: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var offset_4: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var offset_5: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var offset_6: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var offset_7: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var offset_8: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var offset_9: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var offset_10: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var offset_11: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var offset_12: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;

    let _e337 = (*i_5);
    let _e340 = unnamed_1.cascadeTexels[_e337];
    texel_2 = _e340;
    let _e343 = unnamed_1.cascadeView[3u];
    count_2 = _e343;
    let _e344 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e344).y);
    let _e350 = unnamed_1.cascadeSettings[1u];
    let _e351 = texel_2;
    let _e352 = size_6;
    let _e355 = size_6;
    radius = max((_e350 / (_e351 * _e352)), (1.5f / _e355));
    let _e358 = (*i_5);
    let _e361 = unnamed_1.cascadeMatrices[_e358];
    m = _e361;
    let _e362 = m;
    let _e363 = (*p_7);
    let _e364 = (*n_11);
    let _e365 = texel_2;
    let _e368 = (_e363 + (_e364 * (1.4f * _e365)));
    c_8 = (_e362 * vec4<f32>(_e368.x, _e368.y, _e368.z, 1f));
    let _e374 = m;
    let _e375 = (*dpdx_1);
    ex = (_e374 * vec4<f32>(_e375.x, _e375.y, _e375.z, 0f)).xyz;
    let _e382 = m;
    let _e383 = (*dpdy_1);
    ey = (_e382 * vec4<f32>(_e383.x, _e383.y, _e383.z, 0f)).xyz;
    let _e390 = ex;
    ux = (_e390.xy * 0.5f);
    let _e393 = ey;
    uy = (_e393.xy * 0.5f);
    let _e396 = c_8;
    uv_7 = ((_e396.xy * 0.5f) + vec2(0.5f));
    let _e402 = uv_7[1u];
    uv_7[1u] = (1f - _e402);
    let _e406 = ux[1u];
    ux[1u] = -(_e406);
    let _e410 = uy[1u];
    uy[1u] = -(_e410);
    let _e414 = ux[0u];
    let _e416 = uy[1u];
    let _e419 = ux[1u];
    let _e421 = uy[0u];
    det = ((_e414 * _e416) - (_e419 * _e421));
    let _e424 = det;
    if (abs(_e424) > 0.00000000000001f) {
        let _e428 = ex[2u];
        let _e430 = uy[1u];
        let _e433 = ey[2u];
        let _e435 = ux[1u];
        let _e439 = ey[2u];
        let _e441 = ux[0u];
        let _e444 = ex[2u];
        let _e446 = uy[0u];
        let _e450 = det;
        local_14 = (vec2<f32>(((_e428 * _e430) - (_e433 * _e435)), ((_e439 * _e441) - (_e444 * _e446))) / vec2(_e450));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e453 = local_14;
    slope = _e453;
    let _e454 = radius;
    let _e456 = texel_2;
    let _e458 = size_6;
    let _e460 = (*i_5);
    let _e463 = unnamed_1.cascadeDepths[_e460];
    limit_2 = ((((4f * _e454) * _e456) * _e458) / _e463);
    let _e466 = c_8[2u];
    let _e467 = texel_2;
    let _e469 = (*i_5);
    let _e472 = unnamed_1.cascadeDepths[_e469];
    let _e475 = slope;
    let _e477 = size_6;
    let _e479 = limit_2;
    z_1 = ((_e466 - ((0.6f * _e467) / _e472)) - min((length(_e475) / _e477), _e479));
    let _e482 = size_6;
    lo_4 = vec2((0.5f / _e482));
    let _e485 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e485);
    v_7 = 0f;
    let _e487 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e487);
    let _e489 = uv_7;
    let _e490 = offset_1;
    let _e492 = lo_4;
    let _e493 = hi_4;
    q_4 = clamp((_e489 + _e490), _e492, _e493);
    let _e495 = z_1;
    let _e496 = slope;
    let _e497 = offset_1;
    let _e499 = limit_2;
    let _e501 = limit_2;
    plane_1 = (_e495 + clamp(dot(_e496, _e497), -(_e499), _e501));
    let _e504 = plane_1;
    let _e505 = (*i_5);
    let _e508 = q_4[0u];
    let _e510 = count_2;
    let _e513 = q_4[1u];
    let _e515 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e505) + _e508) / _e510), _e513), 0f);
    let _e518 = v_7;
    v_7 = (_e518 + step(_e504, _e515.x));
    let _e520 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e520);
    let _e522 = uv_7;
    let _e523 = offset_2;
    let _e525 = lo_4;
    let _e526 = hi_4;
    q_5 = clamp((_e522 + _e523), _e525, _e526);
    let _e528 = z_1;
    let _e529 = slope;
    let _e530 = offset_2;
    let _e532 = limit_2;
    let _e534 = limit_2;
    plane_2 = (_e528 + clamp(dot(_e529, _e530), -(_e532), _e534));
    let _e537 = plane_2;
    let _e538 = (*i_5);
    let _e541 = q_5[0u];
    let _e543 = count_2;
    let _e546 = q_5[1u];
    let _e548 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e538) + _e541) / _e543), _e546), 0f);
    let _e551 = v_7;
    v_7 = (_e551 + step(_e537, _e548.x));
    let _e553 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e553);
    let _e555 = uv_7;
    let _e556 = offset_3;
    let _e558 = lo_4;
    let _e559 = hi_4;
    q_6 = clamp((_e555 + _e556), _e558, _e559);
    let _e561 = z_1;
    let _e562 = slope;
    let _e563 = offset_3;
    let _e565 = limit_2;
    let _e567 = limit_2;
    plane_3 = (_e561 + clamp(dot(_e562, _e563), -(_e565), _e567));
    let _e570 = plane_3;
    let _e571 = (*i_5);
    let _e574 = q_6[0u];
    let _e576 = count_2;
    let _e579 = q_6[1u];
    let _e581 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e571) + _e574) / _e576), _e579), 0f);
    let _e584 = v_7;
    v_7 = (_e584 + step(_e570, _e581.x));
    let _e586 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e586);
    let _e588 = uv_7;
    let _e589 = offset_4;
    let _e591 = lo_4;
    let _e592 = hi_4;
    q_7 = clamp((_e588 + _e589), _e591, _e592);
    let _e594 = z_1;
    let _e595 = slope;
    let _e596 = offset_4;
    let _e598 = limit_2;
    let _e600 = limit_2;
    plane_4 = (_e594 + clamp(dot(_e595, _e596), -(_e598), _e600));
    let _e603 = plane_4;
    let _e604 = (*i_5);
    let _e607 = q_7[0u];
    let _e609 = count_2;
    let _e612 = q_7[1u];
    let _e614 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e604) + _e607) / _e609), _e612), 0f);
    let _e617 = v_7;
    v_7 = (_e617 + step(_e603, _e614.x));
    let _e619 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e619);
    let _e621 = uv_7;
    let _e622 = offset_5;
    let _e624 = lo_4;
    let _e625 = hi_4;
    q_8 = clamp((_e621 + _e622), _e624, _e625);
    let _e627 = z_1;
    let _e628 = slope;
    let _e629 = offset_5;
    let _e631 = limit_2;
    let _e633 = limit_2;
    plane_5 = (_e627 + clamp(dot(_e628, _e629), -(_e631), _e633));
    let _e636 = plane_5;
    let _e637 = (*i_5);
    let _e640 = q_8[0u];
    let _e642 = count_2;
    let _e645 = q_8[1u];
    let _e647 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e637) + _e640) / _e642), _e645), 0f);
    let _e650 = v_7;
    v_7 = (_e650 + step(_e636, _e647.x));
    let _e652 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e652);
    let _e654 = uv_7;
    let _e655 = offset_6;
    let _e657 = lo_4;
    let _e658 = hi_4;
    q_9 = clamp((_e654 + _e655), _e657, _e658);
    let _e660 = z_1;
    let _e661 = slope;
    let _e662 = offset_6;
    let _e664 = limit_2;
    let _e666 = limit_2;
    plane_6 = (_e660 + clamp(dot(_e661, _e662), -(_e664), _e666));
    let _e669 = plane_6;
    let _e670 = (*i_5);
    let _e673 = q_9[0u];
    let _e675 = count_2;
    let _e678 = q_9[1u];
    let _e680 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e670) + _e673) / _e675), _e678), 0f);
    let _e683 = v_7;
    v_7 = (_e683 + step(_e669, _e680.x));
    let _e685 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e685);
    let _e687 = uv_7;
    let _e688 = offset_7;
    let _e690 = lo_4;
    let _e691 = hi_4;
    q_10 = clamp((_e687 + _e688), _e690, _e691);
    let _e693 = z_1;
    let _e694 = slope;
    let _e695 = offset_7;
    let _e697 = limit_2;
    let _e699 = limit_2;
    plane_7 = (_e693 + clamp(dot(_e694, _e695), -(_e697), _e699));
    let _e702 = plane_7;
    let _e703 = (*i_5);
    let _e706 = q_10[0u];
    let _e708 = count_2;
    let _e711 = q_10[1u];
    let _e713 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e703) + _e706) / _e708), _e711), 0f);
    let _e716 = v_7;
    v_7 = (_e716 + step(_e702, _e713.x));
    let _e718 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e718);
    let _e720 = uv_7;
    let _e721 = offset_8;
    let _e723 = lo_4;
    let _e724 = hi_4;
    q_11 = clamp((_e720 + _e721), _e723, _e724);
    let _e726 = z_1;
    let _e727 = slope;
    let _e728 = offset_8;
    let _e730 = limit_2;
    let _e732 = limit_2;
    plane_8 = (_e726 + clamp(dot(_e727, _e728), -(_e730), _e732));
    let _e735 = plane_8;
    let _e736 = (*i_5);
    let _e739 = q_11[0u];
    let _e741 = count_2;
    let _e744 = q_11[1u];
    let _e746 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e736) + _e739) / _e741), _e744), 0f);
    let _e749 = v_7;
    v_7 = (_e749 + step(_e735, _e746.x));
    let _e751 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e751);
    let _e753 = uv_7;
    let _e754 = offset_9;
    let _e756 = lo_4;
    let _e757 = hi_4;
    q_12 = clamp((_e753 + _e754), _e756, _e757);
    let _e759 = z_1;
    let _e760 = slope;
    let _e761 = offset_9;
    let _e763 = limit_2;
    let _e765 = limit_2;
    plane_9 = (_e759 + clamp(dot(_e760, _e761), -(_e763), _e765));
    let _e768 = plane_9;
    let _e769 = (*i_5);
    let _e772 = q_12[0u];
    let _e774 = count_2;
    let _e777 = q_12[1u];
    let _e779 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e769) + _e772) / _e774), _e777), 0f);
    let _e782 = v_7;
    v_7 = (_e782 + step(_e768, _e779.x));
    let _e784 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e784);
    let _e786 = uv_7;
    let _e787 = offset_10;
    let _e789 = lo_4;
    let _e790 = hi_4;
    q_13 = clamp((_e786 + _e787), _e789, _e790);
    let _e792 = z_1;
    let _e793 = slope;
    let _e794 = offset_10;
    let _e796 = limit_2;
    let _e798 = limit_2;
    plane_10 = (_e792 + clamp(dot(_e793, _e794), -(_e796), _e798));
    let _e801 = plane_10;
    let _e802 = (*i_5);
    let _e805 = q_13[0u];
    let _e807 = count_2;
    let _e810 = q_13[1u];
    let _e812 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e802) + _e805) / _e807), _e810), 0f);
    let _e815 = v_7;
    v_7 = (_e815 + step(_e801, _e812.x));
    let _e817 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e817);
    let _e819 = uv_7;
    let _e820 = offset_11;
    let _e822 = lo_4;
    let _e823 = hi_4;
    q_14 = clamp((_e819 + _e820), _e822, _e823);
    let _e825 = z_1;
    let _e826 = slope;
    let _e827 = offset_11;
    let _e829 = limit_2;
    let _e831 = limit_2;
    plane_11 = (_e825 + clamp(dot(_e826, _e827), -(_e829), _e831));
    let _e834 = plane_11;
    let _e835 = (*i_5);
    let _e838 = q_14[0u];
    let _e840 = count_2;
    let _e843 = q_14[1u];
    let _e845 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e835) + _e838) / _e840), _e843), 0f);
    let _e848 = v_7;
    v_7 = (_e848 + step(_e834, _e845.x));
    let _e850 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e850);
    let _e852 = uv_7;
    let _e853 = offset_12;
    let _e855 = lo_4;
    let _e856 = hi_4;
    q_15 = clamp((_e852 + _e853), _e855, _e856);
    let _e858 = z_1;
    let _e859 = slope;
    let _e860 = offset_12;
    let _e862 = limit_2;
    let _e864 = limit_2;
    plane_12 = (_e858 + clamp(dot(_e859, _e860), -(_e862), _e864));
    let _e867 = plane_12;
    let _e868 = (*i_5);
    let _e871 = q_15[0u];
    let _e873 = count_2;
    let _e876 = q_15[1u];
    let _e878 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e868) + _e871) / _e873), _e876), 0f);
    let _e881 = v_7;
    v_7 = (_e881 + step(_e867, _e878.x));
    let _e883 = v_7;
    return (_e883 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_8: f32;
    var param_91: i32;
    var param_92: vec3<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_15: f32;
    var local_16: f32;
    var param_96: i32;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;

    let _e301 = (*p_8);
    let _e303 = unnamed.camera;
    let _e307 = unnamed_1.cascadeView;
    depth = dot((_e301 - _e303.xyz), _e307.xyz);
    let _e312 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e312);
    let _e316 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e316;
    i_6 = 0i;
    loop {
        let _e317 = i_6;
        if (_e317 < 4i) {
            let _e319 = i_6;
            let _e320 = count_3;
            if (_e319 >= _e320) {
                break;
            }
            let _e322 = i_6;
            let _e325 = unnamed_1.cascadeSplits[_e322];
            split = _e325;
            let _e326 = depth;
            let _e327 = split;
            if (_e326 <= _e327) {
                let _e329 = i_6;
                param_91 = _e329;
                let _e330 = (*p_8);
                param_92 = _e330;
                let _e331 = (*n_12);
                param_93 = _e331;
                let _e332 = (*dpdx_2);
                param_94 = _e332;
                let _e333 = (*dpdy_2);
                param_95 = _e333;
                let _e334 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_91), (&param_92), (&param_93), (&param_94), (&param_95));
                v_8 = _e334;
                let _e335 = split;
                let _e336 = previous_1;
                let _e340 = unnamed_1.cascadeSettings[0u];
                band = ((_e335 - _e336) * _e340);
                let _e342 = band;
                if (_e342 > 0f) {
                    let _e344 = split;
                    let _e345 = band;
                    let _e347 = split;
                    let _e348 = depth;
                    local_15 = smoothstep((_e344 - _e345), _e347, _e348);
                } else {
                    local_15 = 0f;
                }
                let _e350 = local_15;
                f_5 = _e350;
                let _e351 = f_5;
                if (_e351 > 0f) {
                    let _e353 = v_8;
                    let _e354 = i_6;
                    let _e356 = count_3;
                    if ((_e354 + 1i) < _e356) {
                        let _e358 = i_6;
                        param_96 = (_e358 + 1i);
                        let _e360 = (*p_8);
                        param_97 = _e360;
                        let _e361 = (*n_12);
                        param_98 = _e361;
                        let _e362 = (*dpdx_2);
                        param_99 = _e362;
                        let _e363 = (*dpdy_2);
                        param_100 = _e363;
                        let _e364 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100));
                        local_16 = _e364;
                    } else {
                        local_16 = 1f;
                    }
                    let _e365 = local_16;
                    let _e366 = f_5;
                    v_8 = mix(_e353, _e365, _e366);
                }
                let _e368 = v_8;
                return _e368;
            }
            let _e369 = split;
            previous_1 = _e369;
            continue;
        } else {
            break;
        }
        continuing {
            let _e370 = i_6;
            i_6 = (_e370 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade: f32;
    var d_8: vec2<f32>;
    var z_2: f32;
    var v_9: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_505_: bool;
    var phi_512_: bool;

    let _e285 = (*p_9);
    let _e287 = (*p_9);
    edge_2 = min(_e285.xy, (vec2(1f) - _e287.xy));
    let _e293 = edge_2[0u];
    let _e295 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e293, _e295));
    let _e298 = fade;
    let _e299 = (_e298 == 0f);
    phi_505_ = _e299;
    if !(_e299) {
        let _e302 = (*p_9)[2u];
        phi_505_ = (_e302 < 0f);
    }
    let _e305 = phi_505_;
    phi_512_ = _e305;
    if !(_e305) {
        let _e308 = (*p_9)[2u];
        phi_512_ = (_e308 > 1f);
    }
    let _e311 = phi_512_;
    if _e311 {
        return 1f;
    }
    let _e312 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e312)));
    let _e318 = (*p_9)[2u];
    z_2 = (_e318 - 0.00024f);
    let _e320 = z_2;
    let _e321 = (*p_9);
    let _e323 = textureSample(shadowMapTexture, shadowMapSampler, _e321.xy);
    v_9 = step(_e320, _e323.x);
    let _e326 = d_8;
    a_3 = (_e326 * vec2<f32>(0.53f, 1.23f));
    let _e328 = d_8;
    b_1 = (_e328 * vec2<f32>(1.23f, -0.53f));
    let _e330 = z_2;
    let _e331 = (*p_9);
    let _e333 = a_3;
    let _e335 = textureSample(shadowMapTexture, shadowMapSampler, (_e331.xy + _e333));
    let _e338 = z_2;
    let _e339 = (*p_9);
    let _e341 = a_3;
    let _e343 = textureSample(shadowMapTexture, shadowMapSampler, (_e339.xy - _e341));
    let _e347 = v_9;
    v_9 = (_e347 + (step(_e330, _e335.x) + step(_e338, _e343.x)));
    let _e349 = z_2;
    let _e350 = (*p_9);
    let _e352 = b_1;
    let _e354 = textureSample(shadowMapTexture, shadowMapSampler, (_e350.xy + _e352));
    let _e357 = z_2;
    let _e358 = (*p_9);
    let _e360 = b_1;
    let _e362 = textureSample(shadowMapTexture, shadowMapSampler, (_e358.xy - _e360));
    let _e366 = v_9;
    v_9 = (_e366 + (step(_e349, _e354.x) + step(_e357, _e362.x)));
    let _e368 = v_9;
    let _e370 = fade;
    return mix(1f, (_e368 * 0.2f), _e370);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e279 = (*p_10);
    a_4 = fract((_e279.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e283 = a_4;
    let _e284 = a_4;
    let _e289 = a_4;
    a_4 = (_e289 + vec3(dot(_e283, (_e284.yzx + vec3(33.33f)))));
    let _e293 = a_4[0u];
    let _e295 = a_4[1u];
    let _e298 = a_4[2u];
    return fract(((_e293 + _e295) * _e298));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_6: vec2<f32>;
    var param_101: vec2<f32>;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;
    var param_104: vec2<f32>;

    let _e284 = (*p_11);
    q_16 = floor(_e284);
    let _e286 = (*p_11);
    f_6 = fract(_e286);
    let _e288 = f_6;
    let _e289 = f_6;
    let _e291 = f_6;
    f_6 = ((_e288 * _e289) * (vec2(3f) - (_e291 * 2f)));
    let _e296 = q_16;
    param_101 = _e296;
    let _e297 = hash21_u0028_vf2_u003b((&param_101));
    let _e298 = q_16;
    param_102 = (_e298 + vec2<f32>(1f, 0f));
    let _e300 = hash21_u0028_vf2_u003b((&param_102));
    let _e302 = f_6[0u];
    let _e304 = q_16;
    param_103 = (_e304 + vec2<f32>(0f, 1f));
    let _e306 = hash21_u0028_vf2_u003b((&param_103));
    let _e307 = q_16;
    param_104 = (_e307 + vec2<f32>(1f, 1f));
    let _e309 = hash21_u0028_vf2_u003b((&param_104));
    let _e311 = f_6[0u];
    let _e314 = f_6[1u];
    return mix(mix(_e297, _e300, _e302), mix(_e306, _e309, _e311), _e314);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_13: f32;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;

    let _e286 = (*xz);
    let _e287 = (*motion);
    let _e289 = (*time);
    let _e293 = (*motion)[2u];
    p_12 = ((_e286 - (_e287.xy * _e289)) / vec2(_e293));
    let _e296 = p_12;
    param_105 = _e296;
    let _e297 = noise2_u0028_vf2_u003b((&param_105));
    let _e299 = p_12;
    param_106 = ((_e299 * 2.03f) + vec2(7.1f));
    let _e303 = noise2_u0028_vf2_u003b((&param_106));
    let _e306 = p_12;
    param_107 = ((_e306 * 4.11f) + vec2(2.3f));
    let _e310 = noise2_u0028_vf2_u003b((&param_107));
    n_13 = (((0.5f * _e297) + (0.3f * _e303)) + (0.2f * _e310));
    let _e314 = (*layer_4)[2u];
    let _e318 = (*layer_4)[2u];
    let _e321 = n_13;
    return smoothstep(((1f - _e314) - 0.12f), ((1f - _e318) + 0.12f), _e321);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_108: vec2<f32>;
    var param_109: f32;
    var param_110: vec4<f32>;
    var param_111: vec4<f32>;
    var phi_1926_: bool;
    var phi_1933_: bool;
    var phi_1940_: bool;

    phi_1926_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e290 = (*layer_5)[1u];
        phi_1926_ = (_e290 <= 0f);
    }
    let _e293 = phi_1926_;
    phi_1933_ = _e293;
    if !(_e293) {
        let _e296 = (*motion_1)[3u];
        phi_1933_ = (_e296 <= 0f);
    }
    let _e299 = phi_1933_;
    phi_1940_ = _e299;
    if !(_e299) {
        let _e302 = (*l_3)[1u];
        phi_1940_ = (_e302 <= 0.01f);
    }
    let _e305 = phi_1940_;
    if _e305 {
        return 1f;
    }
    let _e307 = (*layer_5)[0u];
    let _e309 = (*layer_5)[1u];
    let _e313 = (*p_13)[1u];
    let _e316 = (*l_3)[1u];
    t_3 = (((_e307 + (0.5f * _e309)) - _e313) / _e316);
    let _e318 = t_3;
    if (_e318 <= 0f) {
        return 1f;
    }
    let _e320 = (*p_13);
    let _e322 = (*l_3);
    let _e324 = t_3;
    param_108 = (_e320.xz + (_e322.xz * _e324));
    let _e327 = (*time_1);
    param_109 = _e327;
    let _e328 = (*layer_5);
    param_110 = _e328;
    let _e329 = (*motion_1);
    param_111 = _e329;
    let _e330 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_108), (&param_109), (&param_110), (&param_111));
    let _e332 = (*layer_5)[3u];
    let _e335 = (*layer_5)[1u];
    let _e339 = (*l_3)[1u];
    depth_1 = ((((_e330 * _e332) * _e335) * 0.6f) / _e339);
    let _e341 = depth_1;
    let _e345 = (*motion_1)[3u];
    return mix(1f, exp(-(_e341)), _e345);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_14: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
    var l_4: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var clouds: f32;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: f32;
    var param_117: vec4<f32>;
    var param_118: vec4<f32>;
    var param_119: vec3<f32>;
    var b_2: vec3<f32>;
    var local_17: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec2<f32>;
    var phi_2046_: bool;

    let _e304 = unnamed.sun;
    param_112 = _e304.xyz;
    param_113 = vec3<f32>(0f, 0f, 0f);
    let _e306 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_112), (&param_113));
    l_4 = _e306;
    let _e307 = world_1;
    param_114 = _e307;
    let _e308 = l_4;
    param_115 = _e308;
    let _e311 = unnamed.camera[3u];
    param_116 = _e311;
    let _e313 = unnamed_1.cloudLayer;
    param_117 = _e313;
    let _e315 = unnamed_1.cloudMotion;
    param_118 = _e315;
    let _e316 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
    clouds = _e316;
    phi_2046_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e320 = unnamed_1.cascadeView[3u];
        phi_2046_ = (_e320 < 0.5f);
    }
    let _e323 = phi_2046_;
    if _e323 {
        let _e324 = shadowCoord_1;
        param_119 = _e324;
        let _e325 = visibility_u0028_vf3_u003b((&param_119));
        let _e326 = clouds;
        return (_e325 * _e326);
    }
    let _e328 = (*n_14);
    let _e329 = l_4;
    if (dot(_e328, _e329) < 0f) {
        let _e332 = (*n_14);
        local_17 = -(_e332);
    } else {
        let _e334 = (*n_14);
        local_17 = _e334;
    }
    let _e335 = local_17;
    b_2 = _e335;
    let _e336 = world_1;
    param_120 = _e336;
    let _e337 = b_2;
    param_121 = _e337;
    let _e338 = (*dpdx_3);
    param_122 = _e338;
    let _e339 = (*dpdy_3);
    param_123 = _e339;
    let _e340 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_120), (&param_121), (&param_122), (&param_123));
    let _e341 = world_1;
    param_124 = _e341;
    let _e342 = b_2;
    param_125 = _e342;
    let _e343 = l_4;
    param_126 = _e343;
    let _e344 = (*dpdx_3);
    param_127 = _e344;
    let _e345 = (*dpdy_3);
    param_128 = _e345;
    let _e346 = (*depthSlope_1);
    param_129 = _e346;
    let _e347 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_124), (&param_125), (&param_126), (&param_127), (&param_128), (&param_129));
    let _e349 = clouds;
    return ((_e340 * _e347) * _e349);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_130: vec2<f32>;
    var center_2: vec2<f32>;
    var param_131: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_18: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e293 = layer_6;
        if (_e293 < 2i) {
            let _e295 = (*xz_1);
            let _e297 = layer_6;
            let _e300 = layer_6;
            p_14 = ((_e295 * 3.1f) + vec2<f32>((f32(_e297) * 17.3f), (f32(_e300) * 7.9f)));
            let _e305 = p_14;
            cell_1 = floor(_e305);
            let _e307 = cell_1;
            let _e308 = layer_6;
            param_130 = (_e307 + vec2((f32(_e308) * 31f)));
            let _e313 = hash21_u0028_vf2_u003b((&param_130));
            seed = _e313;
            let _e314 = cell_1;
            let _e317 = seed;
            let _e318 = cell_1;
            param_131 = (_e318 + vec2(5.7f));
            let _e321 = hash21_u0028_vf2_u003b((&param_131));
            center_2 = ((_e314 + vec2(0.25f)) + (vec2<f32>(_e317, _e321) * 0.5f));
            let _e325 = (*time_2);
            let _e327 = seed;
            age = fract(((_e325 * 1.1f) + (_e327 * 7.3f)));
            let _e331 = p_14;
            let _e332 = center_2;
            d_9 = (_e331 - _e332);
            let _e334 = d_9;
            r_3 = length(_e334);
            let _e336 = r_3;
            let _e337 = age;
            ring = (_e336 - (_e337 * 0.45f));
            let _e340 = ring;
            let _e343 = ring;
            let _e345 = ring;
            let _e350 = age;
            wave = ((sin((_e340 * 42f)) * exp(((-(_e343) * _e345) * 160f))) * (1f - _e350));
            let _e353 = r_3;
            if (_e353 > 0.0001f) {
                let _e355 = d_9;
                let _e356 = r_3;
                let _e359 = wave;
                local_18 = ((_e355 / vec2(_e356)) * _e359);
            } else {
                local_18 = vec2<f32>(0f, 0f);
            }
            let _e361 = local_18;
            let _e362 = slope_1;
            slope_1 = (_e362 + _e361);
            continue;
        } else {
            break;
        }
        continuing {
            let _e364 = layer_6;
            layer_6 = (_e364 + 1i);
        }
    }
    let _e366 = slope_1;
    return (_e366 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_132: vec3<f32>;
    var cover_2: f32;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: i32;
    var wet: f32;
    var snow: f32;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_139: vec2<f32>;
    var param_140: vec2<f32>;
    var param_141: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_19: vec2<f32>;
    var param_142: vec2<f32>;
    var param_143: f32;
    var lying: f32;
    var param_144: vec2<f32>;

    let _e310 = world_1;
    param_132 = _e310;
    let _e311 = shelterCover_u0028_vf3_u003b((&param_132));
    boxes = _e311;
    let _e312 = boxes;
    let _e313 = world_1;
    param_133 = _e313;
    let _e314 = (*geometric);
    param_134 = _e314;
    param_135 = 0i;
    let _e315 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
    cover_2 = max(_e312, _e315);
    let _e320 = unnamed_1.weatherData[0i][0u];
    let _e324 = unnamed_1.weatherData[1i][0u];
    let _e325 = cover_2;
    wet = mix(_e320, _e324, _e325);
    snow = 0f;
    let _e330 = unnamed_1.weatherData[0i][2u];
    let _e334 = unnamed_1.weatherData[1i][1u];
    if ((_e330 + _e334) > 0f) {
        let _e340 = unnamed_1.weatherData[0i][2u];
        let _e344 = unnamed_1.weatherData[1i][1u];
        let _e345 = boxes;
        let _e346 = world_1;
        param_136 = _e346;
        let _e347 = (*geometric);
        param_137 = _e347;
        param_138 = 1i;
        let _e348 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_136), (&param_137), (&param_138));
        snow = mix(_e340, _e344, max(_e345, _e348));
    }
    let _e354 = unnamed_1.weatherData[0i][1u];
    let _e355 = cover_2;
    puddles = (_e354 * (1f - _e355));
    let _e361 = unnamed_1.weatherData[20i][3u];
    let _e362 = cover_2;
    rings = (_e361 * (1f - _e362));
    let _e366 = (*geometric)[1u];
    up = clamp(_e366, 0f, 1f);
    let _e368 = world_1;
    let _e373 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e368.xz / vec2(max(_e373, 0.001f)));
    let _e377 = xz_2;
    param_139 = _e377;
    let _e378 = noise2_u0028_vf2_u003b((&param_139));
    let _e380 = xz_2;
    param_140 = ((_e380 * 2.7f) + vec2(3.1f));
    let _e384 = noise2_u0028_vf2_u003b((&param_140));
    let _e387 = xz_2;
    param_141 = ((_e387 * 7.3f) + vec2(1.7f));
    let _e391 = noise2_u0028_vf2_u003b((&param_141));
    pattern = (((0.62f * _e378) + (0.26f * _e384)) + (0.12f * _e391));
    let _e394 = wet;
    if (_e394 > 0f) {
        let _e396 = wet;
        let _e397 = up;
        let _e401 = pattern;
        w_1 = ((_e396 * (0.45f + (0.55f * _e397))) * (0.85f + (0.3f * _e401)));
        let _e405 = w_1;
        w_1 = clamp(_e405, 0f, 1f);
        let _e407 = w_1;
        let _e409 = (*metallic_3);
        let _e413 = (*base_4);
        (*base_4) = (_e413 * (1f - ((0.5f * _e407) * (1f - _e409))));
        let _e415 = (*roughness_6);
        let _e416 = (*roughness_6);
        let _e418 = w_1;
        (*roughness_6) = mix(_e415, min(_e416, 0.12f), _e418);
    }
    let _e420 = puddles;
    let _e422 = up;
    if ((_e420 > 0f) && (_e422 > 0.9f)) {
        let _e425 = puddles;
        let _e428 = puddles;
        let _e431 = pattern;
        let _e434 = up;
        water = (smoothstep(((1f - _e425) - 0.04f), ((1f - _e428) + 0.04f), (1f - _e431)) * smoothstep(0.9f, 0.97f, _e434));
        let _e437 = water;
        let _e439 = (*metallic_3);
        let _e443 = (*base_4);
        (*base_4) = (_e443 * (1f - ((0.35f * _e437) * (1f - _e439))));
        let _e445 = (*metallic_3);
        let _e446 = water;
        (*metallic_3) = mix(_e445, 0f, _e446);
        let _e448 = (*roughness_6);
        let _e449 = water;
        (*roughness_6) = mix(_e448, 0.02f, _e449);
        let _e451 = (*ao_2);
        let _e452 = water;
        (*ao_2) = mix(_e451, 1f, _e452);
        let _e454 = rings;
        if (_e454 > 0f) {
            let _e456 = rings;
            let _e457 = world_1;
            param_142 = _e457.xz;
            let _e461 = unnamed.camera[3u];
            param_143 = _e461;
            let _e462 = ripples_u0028_vf2_u003b_f1_u003b((&param_142), (&param_143));
            local_19 = (_e462 * _e456);
        } else {
            local_19 = vec2<f32>(0f, 0f);
        }
        let _e464 = local_19;
        slope_2 = _e464;
        let _e465 = (*n_15);
        let _e467 = slope_2[0u];
        let _e470 = slope_2[1u];
        let _e474 = water;
        (*n_15) = normalize(mix(_e465, normalize(vec3<f32>(-(_e467), 1f, -(_e470))), vec3(_e474)));
    }
    let _e478 = snow;
    if (_e478 > 0f) {
        let _e480 = up;
        let _e482 = snow;
        let _e485 = snow;
        let _e488 = pattern;
        let _e491 = world_1;
        param_144 = (_e491.xz * 9.1f);
        let _e494 = noise2_u0028_vf2_u003b((&param_144));
        lying = (smoothstep(0.35f, 0.8f, _e480) * smoothstep(((1f - _e482) - 0.1f), ((1f - _e485) + 0.1f), ((1f - (0.5f * _e488)) - (0.5f * _e494))));
        let _e499 = (*base_4);
        let _e500 = lying;
        (*base_4) = mix(_e499, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e500));
        let _e503 = (*metallic_3);
        let _e504 = lying;
        (*metallic_3) = mix(_e503, 0f, _e504);
        let _e506 = (*roughness_6);
        let _e507 = lying;
        (*roughness_6) = mix(_e506, 0.7f, _e507);
        let _e509 = (*ao_2);
        let _e510 = lying;
        (*ao_2) = mix(_e509, 1f, _e510);
        let _e512 = (*n_15);
        let _e513 = (*geometric);
        let _e514 = lying;
        (*n_15) = normalize(mix(_e512, _e513, vec3(_e514)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e277 = gl_FrontFacing_1;
    let _e279 = mapRegion_1[3u];
    return (_e277 == ((i32(_e279) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_20: vec2<f32>;

    let _e280 = mapRegion_1[1u];
    let _e282 = (*bit);
    if ((i32(_e280) & _e282) != 0i) {
        let _e285 = coord_1;
        local_20 = _e285.zw;
    } else {
        let _e287 = coord_1;
        local_20 = _e287.xy;
    }
    let _e289 = local_20;
    return _e289;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e279 = mapRegion_1[0u];
    let _e281 = (*bit_1);
    return ((i32(_e279) & _e281) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_145: i32;
    var param_146: i32;
    var flags: i32;
    var mode: i32;
    var phi_377_: bool;
    var phi_391_: bool;

    let _e283 = unnamed.baseFactor;
    let _e284 = albedo_1;
    base_5 = (_e283 * _e284);
    param_145 = 1i;
    let _e286 = hasMap_u0028_i1_u003b((&param_145));
    if _e286 {
        param_146 = 1i;
        let _e287 = mapUV_u0028_i1_u003b((&param_146));
        let _e288 = textureSample(baseMapTexture, baseMapSampler, _e287);
        let _e289 = base_5;
        base_5 = (_e289 * _e288);
    }
    let _e292 = mapRegion_1[3u];
    flags = i32(_e292);
    let _e294 = flags;
    mode = (_e294 & 3i);
    let _e296 = flags;
    let _e298 = ((_e296 & 4i) == 0i);
    phi_377_ = _e298;
    if _e298 {
        let _e299 = backFace_u0028_();
        phi_377_ = _e299;
    }
    let _e301 = phi_377_;
    if _e301 {
        discard;
    }
    let _e302 = mode;
    let _e303 = (_e302 == 1i);
    phi_391_ = _e303;
    if _e303 {
        let _e305 = base_5[3u];
        let _e307 = mapRegion_1[2u];
        phi_391_ = (_e305 < _e307);
    }
    let _e310 = phi_391_;
    if _e310 {
        discard;
    }
    let _e311 = mode;
    if (_e311 != 2i) {
        base_5[3u] = 1f;
    }
    let _e314 = base_5;
    return _e314;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_16: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_147: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_21: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;

    let _e294 = world_1;
    let _e295 = dpdx(_e294);
    dx = _e295;
    let _e296 = world_1;
    let _e297 = dpdy(_e296);
    dy = _e297;
    param_147 = 2i;
    let _e298 = mapUV_u0028_i1_u003b((&param_147));
    normalUV = _e298;
    let _e299 = normalUV;
    let _e300 = dpdx(_e299);
    uvX = _e300;
    let _e301 = normalUV;
    let _e302 = dpdy(_e301);
    uvY = _e302;
    let _e304 = uvX[0u];
    let _e306 = uvY[1u];
    let _e309 = uvX[1u];
    let _e311 = uvY[0u];
    det_1 = ((_e304 * _e306) - (_e309 * _e311));
    let _e314 = det_1;
    let _e315 = det_1;
    let _e317 = uvX;
    let _e318 = uvX;
    let _e321 = uvY;
    let _e322 = uvY;
    if ((_e314 * _e315) <= ((0.0000000001f * dot(_e317, _e318)) * dot(_e321, _e322))) {
        let _e326 = (*n_16);
        return _e326;
    }
    let _e327 = dx;
    let _e329 = uvY[1u];
    let _e331 = dy;
    let _e333 = uvX[1u];
    let _e336 = det_1;
    du = (((_e327 * _e329) - (_e331 * _e333)) * sign(_e336));
    let _e339 = dy;
    let _e341 = uvX[0u];
    let _e343 = dx;
    let _e345 = uvY[0u];
    let _e348 = det_1;
    dv = (((_e339 * _e341) - (_e343 * _e345)) * sign(_e348));
    let _e351 = du;
    let _e352 = (*n_16);
    let _e353 = (*n_16);
    let _e354 = du;
    tangent = (_e351 - (_e352 * dot(_e353, _e354)));
    let _e358 = tangent;
    let _e359 = tangent;
    let _e361 = du;
    let _e362 = du;
    if (dot(_e358, _e359) <= (0.0000000001f * dot(_e361, _e362))) {
        let _e366 = (*n_16);
        return _e366;
    }
    let _e367 = tangent;
    tangent = normalize(_e367);
    let _e369 = (*n_16);
    let _e370 = tangent;
    bitangent = cross(_e369, _e370);
    let _e372 = bitangent;
    let _e373 = dv;
    handedness = dot(_e372, _e373);
    let _e375 = handedness;
    let _e376 = handedness;
    let _e378 = dv;
    let _e379 = dv;
    if ((_e375 * _e376) <= (0.0000000001f * dot(_e378, _e379))) {
        let _e383 = (*n_16);
        return _e383;
    }
    let _e384 = (*sampleRGB);
    local_21 = ((_e384 * 2f) - vec3(1f));
    let _e390 = unnamed.emissionNormal[3u];
    let _e391 = local_21;
    let _e393 = (_e391.xy * _e390);
    local_21[0u] = _e393.x;
    local_21[1u] = _e393.y;
    let _e398 = tangent;
    let _e400 = local_21[0u];
    let _e402 = bitangent;
    let _e403 = handedness;
    let _e407 = local_21[1u];
    let _e410 = (*n_16);
    let _e412 = local_21[2u];
    param_148 = (((_e398 * _e400) + ((_e402 * sign(_e403)) * _e407)) + (_e410 * _e412));
    let _e415 = (*n_16);
    param_149 = _e415;
    let _e416 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    return _e416;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_17: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_152: i32;
    var encoded: vec3<f32>;
    var param_153: i32;
    var xy: vec2<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: i32;
    var param_157: i32;
    var param_158: i32;
    var param_159: i32;
    var param_160: i32;
    var param_161: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: f32;
    var param_166: f32;
    var param_167: f32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var transmittedFraction: f32;
    var local_22: f32;
    var shadedBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var l_5: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec2<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var param_182: f32;
    var param_183: f32;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_2: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_23: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_187: i32;
    var entry_1: vec2<f32>;
    var local_24: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_188: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_189: i32;
    var intensity_1: vec4<f32>;
    var param_190: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_191: i32;
    var settings_1: vec4<f32>;
    var param_192: i32;
    var angle: f32;
    var param_193: i32;
    var param_194: bool;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var param_198: f32;
    var param_199: vec3<f32>;
    var param_200: f32;
    var param_201: f32;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: f32;
    var param_208: f32;
    var param_209: f32;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var param_215: f32;
    var param_216: vec3<f32>;
    var view_1: i32;
    var param_217: i32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: f32;
    var radiance: vec3<f32>;
    var param_225: vec3<f32>;
    var fresnelLoss: f32;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: f32;
    var param_229: vec3<f32>;
    var phi_5899_: bool;
    var phi_5986_: bool;
    var phi_5994_: bool;
    var phi_6000_: bool;

    let _e416 = unnamed.emissionNormal;
    emission = _e416.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e418 = surfaceNormal_1;
    param_150 = _e418;
    param_151 = vec3<f32>(0f, 1f, 0f);
    let _e419 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
    n_17 = _e419;
    let _e420 = world_1;
    let _e421 = dpdx(_e420);
    dpdx_4 = _e421;
    let _e422 = world_1;
    let _e423 = dpdy(_e422);
    dpdy_4 = _e423;
    let _e425 = gl_FragCoord_1[2u];
    let _e426 = dpdx(_e425);
    let _e428 = gl_FragCoord_1[2u];
    let _e429 = dpdy(_e428);
    depthSlope_2 = vec2<f32>(_e426, _e429);
    param_152 = 2i;
    let _e431 = hasMap_u0028_i1_u003b((&param_152));
    if _e431 {
        param_153 = 2i;
        let _e432 = mapUV_u0028_i1_u003b((&param_153));
        let _e433 = textureSample(normalMapTexture, normalMapSampler, _e432);
        encoded = _e433.xyz;
        let _e436 = mapRegion_1[3u];
        if ((i32(_e436) & 16i) != 0i) {
            let _e440 = encoded;
            xy = ((_e440.xy * 2f) - vec2(1f));
            let _e445 = xy;
            let _e446 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e445, _e446))))));
        }
        let _e454 = n_17;
        param_154 = _e454;
        let _e455 = encoded;
        param_155 = _e455;
        let _e456 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_154), (&param_155));
        n_17 = _e456;
    }
    param_156 = 4i;
    let _e457 = hasMap_u0028_i1_u003b((&param_156));
    if _e457 {
        param_157 = 4i;
        let _e458 = mapUV_u0028_i1_u003b((&param_157));
        let _e459 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e458);
        let _e460 = _e459.yz;
        orm[1u] = _e460.x;
        orm[2u] = _e460.y;
    }
    param_158 = 8i;
    let _e465 = hasMap_u0028_i1_u003b((&param_158));
    if _e465 {
        param_159 = 8i;
        let _e466 = mapUV_u0028_i1_u003b((&param_159));
        let _e467 = textureSample(occlusionMapTexture, occlusionMapSampler, _e466);
        orm[0u] = _e467.x;
    }
    param_160 = 16i;
    let _e470 = hasMap_u0028_i1_u003b((&param_160));
    if _e470 {
        param_161 = 16i;
        let _e471 = mapUV_u0028_i1_u003b((&param_161));
        let _e472 = textureSample(emissiveMapTexture, emissiveMapSampler, _e471);
        let _e474 = emission;
        emission = (_e474 * _e472.xyz);
    }
    let _e476 = mappedBase_u0028_();
    base_6 = _e476;
    let _e477 = backFace_u0028_();
    if _e477 {
        let _e478 = n_17;
        n_17 = -(_e478);
    }
    let _e481 = metalRoughOcclusion[0u];
    let _e483 = orm[2u];
    metallic_4 = clamp((_e481 * _e483), 0f, 1f);
    let _e487 = metalRoughOcclusion[1u];
    let _e489 = orm[1u];
    roughness_7 = clamp((_e487 * _e489), 0.045f, 1f);
    let _e493 = orm[0u];
    let _e495 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e493, _e495);
    let _e500 = unnamed_1.weatherData[1i][3u];
    let _e501 = (_e500 > 0f);
    phi_5899_ = _e501;
    if !(_e501) {
        let _e505 = unnamed_1.weatherData[0i];
        let _e508 = unnamed_1.weatherData[0i];
        let _e513 = unnamed_1.weatherData[1i][0u];
        let _e518 = unnamed_1.weatherData[1i][1u];
        phi_5899_ = (((dot(_e505, _e508) + _e513) + _e518) > 0f);
    }
    let _e522 = phi_5899_;
    weather = _e522;
    if NO_WEATHER {
        weather = false;
    }
    let _e523 = weather;
    if _e523 {
        let _e524 = base_6;
        b_3 = _e524.xyz;
        let _e526 = surfaceNormal_1;
        param_162 = _e526;
        param_163 = vec3<f32>(0f, 1f, 0f);
        let _e527 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_162), (&param_163));
        let _e528 = b_3;
        param_164 = _e528;
        let _e529 = metallic_4;
        param_165 = _e529;
        let _e530 = roughness_7;
        param_166 = _e530;
        let _e531 = ao_3;
        param_167 = _e531;
        let _e532 = n_17;
        param_168 = _e532;
        param_169 = _e527;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_164), (&param_165), (&param_166), (&param_167), (&param_168), (&param_169));
        let _e533 = param_164;
        b_3 = _e533;
        let _e534 = param_165;
        metallic_4 = _e534;
        let _e535 = param_166;
        roughness_7 = _e535;
        let _e536 = param_167;
        ao_3 = _e536;
        let _e537 = param_168;
        n_17 = _e537;
        let _e538 = b_3;
        base_6[0u] = _e538.x;
        base_6[1u] = _e538.y;
        base_6[2u] = _e538.z;
    }
    let _e548 = unnamed_1.localLights[2i][3u];
    if (_e548 > 0.5f) {
        let _e551 = metalRoughOcclusion[3u];
        let _e553 = metallic_4;
        local_22 = (clamp(_e551, 0f, 1f) * (1f - _e553));
    } else {
        local_22 = 0f;
    }
    let _e556 = local_22;
    transmittedFraction = _e556;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e557 = base_6;
    let _e559 = transmittedFraction;
    shadedBase = (_e557.xyz * (1f - _e559));
    let _e563 = unnamed.camera;
    let _e565 = world_1;
    param_170 = (_e563.xyz - _e565);
    let _e567 = n_17;
    param_171 = _e567;
    let _e568 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_170), (&param_171));
    v_10 = _e568;
    let _e570 = unnamed.sun;
    param_172 = _e570.xyz;
    param_173 = vec3<f32>(0f, 0f, 0f);
    let _e572 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
    l_5 = _e572;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5986_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e576 = unnamed_1.cascadeView[3u];
        phi_5986_ = (_e576 < 0.5f);
    }
    let _e579 = phi_5986_;
    phi_5994_ = _e579;
    if !(_e579) {
        let _e581 = n_17;
        let _e582 = l_5;
        phi_5994_ = (dot(_e581, _e582) > 0f);
    }
    let _e586 = phi_5994_;
    phi_6000_ = _e586;
    if !(_e586) {
        let _e588 = debugView_u0028_();
        phi_6000_ = (_e588 == 9i);
    }
    let _e591 = phi_6000_;
    if _e591 {
        let _e592 = surfaceNormal_1;
        param_174 = _e592;
        let _e593 = n_17;
        param_175 = _e593;
        let _e594 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
        param_176 = _e594;
        let _e595 = dpdx_4;
        param_177 = _e595;
        let _e596 = dpdy_4;
        param_178 = _e596;
        let _e597 = depthSlope_2;
        param_179 = _e597;
        let _e598 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_176), (&param_177), (&param_178), (&param_179));
        shadow_1 = _e598;
        let _e599 = shadow_1;
        if (_e599 > 0f) {
            let _e603 = unnamed_1.skyLight[0i];
            let _e605 = shadedBase;
            param_180 = _e605;
            let _e606 = metallic_4;
            param_181 = _e606;
            let _e607 = roughness_7;
            param_182 = _e607;
            param_183 = 1f;
            let _e608 = n_17;
            param_184 = _e608;
            let _e609 = v_10;
            param_185 = _e609;
            let _e610 = l_5;
            param_186 = _e610;
            let _e611 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185), (&param_186));
            let _e613 = shadow_1;
            direct_1 = ((_e603.xyz * _e611) * _e613);
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e618 = unnamed_1.localLights[0i][0u];
    clustered = (_e618 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e620 = clustered;
    if _e620 {
        let _e623 = unnamed_1.localLights[1i];
        grid_3 = _e623;
        let _e626 = unnamed_1.localLights[2i];
        slices = _e626;
        let _e627 = screenPosition;
        let _e630 = screenPosition[2u];
        ndc_6 = (_e627.xy / vec2(_e630));
        let _e633 = ndc_6;
        let _e637 = grid_3;
        let _e641 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e633 * 0.5f) + vec2(0.5f)) * _e637.xy)), vec2<f32>(0f, 0f), (_e641.xy - vec2(1f))));
        let _e647 = world_1;
        let _e649 = unnamed.camera;
        range_1 = length((_e647 - _e649.xyz));
        let _e653 = range_1;
        let _e655 = slices[0u];
        if (_e653 <= _e655) {
            local_23 = 0i;
        } else {
            let _e657 = range_1;
            let _e659 = slices[0u];
            let _e663 = slices[1u];
            local_23 = i32(floor((log((_e657 / _e659)) * _e663)));
        }
        let _e667 = local_23;
        slice = _e667;
        let _e668 = slice;
        let _e670 = grid_3[2u];
        if (_e668 < i32(_e670)) {
            let _e673 = slice;
            let _e675 = grid_3[1u];
            let _e679 = tile_2[1u];
            let _e682 = grid_3[0u];
            let _e686 = tile_2[0u];
            cluster = ((((_e673 * i32(_e675)) + _e679) * i32(_e682)) + _e686);
            let _e689 = grid_3[3u];
            let _e691 = cluster;
            param_187 = (i32(_e689) + (_e691 / 2i));
            let _e694 = lightTexel_u0028_i1_u003b((&param_187));
            ranges = _e694;
            let _e695 = cluster;
            if ((_e695 & 1i) == 0i) {
                let _e698 = ranges;
                local_24 = _e698.xy;
            } else {
                let _e700 = ranges;
                local_24 = _e700.zw;
            }
            let _e702 = local_24;
            entry_1 = _e702;
            let _e704 = entry_1[0u];
            first_2 = i32(_e704);
            let _e707 = entry_1[1u];
            count_4 = i32(_e707);
        }
    }
    k_3 = 0i;
    loop {
        let _e709 = k_3;
        let _e710 = count_4;
        if (_e709 < _e710) {
            let _e712 = first_2;
            let _e713 = k_3;
            item = (_e712 + _e713);
            let _e718 = unnamed_1.localLights[2i][2u];
            let _e720 = item;
            param_188 = (i32(_e718) + (_e720 / 4i));
            let _e723 = lightTexel_u0028_i1_u003b((&param_188));
            let _e724 = item;
            let _e725 = (_e724 & 3i);
            i_7 = i32(select(select(select(_e723[0i], _e723[1i], (1i == _e725)), _e723[2i], (2i == _e725)), _e723[3i], (3i == _e725)));
            let _e741 = i_7;
            offset_13 = (4i * _e741);
            let _e743 = offset_13;
            param_189 = _e743;
            let _e744 = lightTexel_u0028_i1_u003b((&param_189));
            source = _e744;
            let _e745 = offset_13;
            param_190 = (_e745 + 1i);
            let _e747 = lightTexel_u0028_i1_u003b((&param_190));
            intensity_1 = _e747;
            let _e748 = intensity_1;
            if !(any((_e748.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e753 = source;
            let _e755 = world_1;
            delta_1 = (_e753.xyz - _e755);
            let _e757 = delta_1;
            let _e758 = delta_1;
            d2_ = dot(_e757, _e758);
            let _e761 = source[3u];
            let _e763 = source[3u];
            r2_ = (_e761 * _e763);
            let _e765 = d2_;
            let _e767 = d2_;
            let _e768 = r2_;
            if ((_e765 <= 0.00000000000000000001f) || (_e767 >= _e768)) {
                continue;
            }
            let _e771 = delta_1;
            let _e772 = d2_;
            toward = (_e771 * inverseSqrt(_e772));
            let _e775 = n_17;
            let _e776 = toward;
            if (dot(_e775, _e776) <= 0f) {
                continue;
            }
            let _e779 = d2_;
            let _e780 = r2_;
            ratio = (_e779 / _e780);
            let _e782 = ratio;
            let _e783 = ratio;
            cutoff = max(0f, (1f - (_e782 * _e783)));
            let _e787 = cutoff;
            let _e788 = cutoff;
            let _e790 = d2_;
            attenuation = ((_e787 * _e788) / max(_e790, 0.0001f));
            let _e794 = intensity_1[3u];
            spot_1 = (_e794 > 0.5f);
            let _e796 = offset_13;
            param_191 = (_e796 + 2i);
            let _e798 = lightTexel_u0028_i1_u003b((&param_191));
            cone = _e798;
            let _e799 = offset_13;
            param_192 = (_e799 + 3i);
            let _e801 = lightTexel_u0028_i1_u003b((&param_192));
            settings_1 = _e801;
            let _e802 = spot_1;
            if _e802 {
                let _e803 = cone;
                let _e805 = toward;
                angle = dot(_e803.xyz, -(_e805));
                let _e808 = angle;
                let _e810 = cone[3u];
                if (_e808 <= _e810) {
                    continue;
                }
                let _e813 = settings_1[0u];
                let _e815 = cone[3u];
                if (_e813 > _e815) {
                    let _e818 = cone[3u];
                    let _e820 = settings_1[0u];
                    let _e821 = angle;
                    let _e823 = attenuation;
                    attenuation = (_e823 * smoothstep(_e818, _e820, _e821));
                }
            }
            let _e826 = settings_1[1u];
            if (_e826 > 0.5f) {
                let _e829 = settings_1[1u];
                let _e832 = d2_;
                param_193 = (i32(_e829) - 1i);
                let _e834 = spot_1;
                param_194 = _e834;
                let _e835 = source;
                param_195 = _e835.xyz;
                let _e837 = toward;
                param_196 = _e837;
                param_197 = sqrt(_e832);
                let _e839 = cone[3u];
                param_198 = _e839;
                let _e840 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
                let _e841 = attenuation;
                attenuation = (_e841 * _e840);
            }
            let _e843 = shadedBase;
            param_199 = _e843;
            let _e844 = metallic_4;
            param_200 = _e844;
            let _e845 = roughness_7;
            param_201 = _e845;
            let _e847 = settings_1[3u];
            param_202 = _e847;
            let _e848 = n_17;
            param_203 = _e848;
            let _e849 = v_10;
            param_204 = _e849;
            let _e850 = toward;
            param_205 = _e850;
            let _e851 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204), (&param_205));
            let _e852 = intensity_1;
            let _e855 = attenuation;
            let _e858 = direct_1;
            direct_1 = (_e858 + ((_e851 * _e852.xyz) * (_e855 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e860 = k_3;
            k_3 = (_e860 + 1i);
        }
    }
    let _e862 = shadedBase;
    param_206 = _e862;
    let _e863 = metallic_4;
    param_207 = _e863;
    let _e864 = roughness_7;
    param_208 = _e864;
    let _e865 = ao_3;
    param_209 = _e865;
    let _e866 = n_17;
    param_210 = _e866;
    let _e867 = v_10;
    param_211 = _e867;
    let _e868 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
    let _e869 = param_212;
    reflection_2 = _e869;
    ambient_1 = _e868;
    let _e870 = shadedBase;
    param_213 = _e870;
    let _e871 = metallic_4;
    param_214 = _e871;
    let _e872 = ao_3;
    param_215 = _e872;
    let _e873 = n_17;
    param_216 = _e873;
    let _e874 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_213), (&param_214), (&param_215), (&param_216));
    flash_1 = _e874;
    let _e875 = debugView_u0028_();
    view_1 = _e875;
    let _e876 = view_1;
    if (_e876 != 0i) {
        let _e878 = direct_1;
        let _e879 = flash_1;
        let _e883 = unnamed.sun[3u];
        let _e885 = ambient_1;
        let _e886 = reflection_2;
        let _e890 = unnamed.sun[3u];
        let _e892 = reflection_2;
        let _e895 = unnamed.sun[3u];
        let _e897 = view_1;
        param_217 = _e897;
        let _e898 = base_6;
        param_218 = _e898.xyz;
        let _e900 = n_17;
        param_219 = _e900;
        let _e901 = roughness_7;
        param_220 = _e901;
        param_221 = ((_e878 + _e879) * _e883);
        param_222 = ((_e885 - _e886) * _e890);
        param_223 = (_e892 * _e895);
        let _e902 = shadow_1;
        param_224 = _e902;
        let _e903 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        return _e903;
    }
    let _e904 = flash_1;
    let _e905 = ambient_1;
    ambient_1 = (_e905 + _e904);
    let _e907 = direct_1;
    let _e908 = ambient_1;
    let _e910 = emission;
    param_225 = ((_e907 + _e908) + _e910);
    let _e912 = applyHaze_u0028_vf3_u003b((&param_225));
    let _e915 = unnamed.sun[3u];
    radiance = (_e912 * _e915);
    let _e917 = transmittedFraction;
    if (_e917 > 0f) {
        let _e919 = n_17;
        let _e920 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e919, _e920), 0f, 1f)), 5f)));
        let _e927 = n_17;
        param_226 = _e927;
        let _e928 = v_10;
        param_227 = _e928;
        let _e929 = roughness_7;
        param_228 = _e929;
        let _e930 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_226), (&param_227), (&param_228));
        let _e931 = base_6;
        let _e934 = transmittedFraction;
        let _e935 = fresnelLoss;
        let _e939 = radiance;
        radiance = (_e939 + ((_e930 * _e931.xyz) * (_e934 * (1f - _e935))));
    }
    let _e942 = surfaceMode[1u];
    if (_e942 > 0.5f) {
        let _e944 = radiance;
        let _e947 = clamp(_e944, vec3(0f), vec3(65504f));
        let _e949 = base_6[3u];
        return vec4<f32>(_e947.x, _e947.y, _e947.z, _e949);
    }
    let _e954 = radiance;
    param_229 = _e954;
    let _e955 = linearToSrgb_u0028_vf3_u003b((&param_229));
    let _e957 = base_6[3u];
    return vec4<f32>(_e955.x, _e955.y, _e955.z, _e957);
}

fn main_1() {
    let _e277 = gl_FragCoord_1;
    let _e280 = unnamed.pixelToNdc;
    let _e284 = unnamed.pixelToNdc;
    let _e286 = ((_e277.xy * _e280.xy) + _e284.zw);
    let _e289 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e286.x, _e286.y, 1f, _e289);
    let _e294 = unnamed.drawMaterial;
    let _e295 = _e294.xy;
    let _e297 = unnamed.drawTransmission;
    let _e298 = _e297.yz;
    surfaceMode = vec4<f32>(_e295.x, _e295.y, _e298.x, _e298.y);
    let _e305 = unnamed.drawFactors;
    let _e306 = _e305.xyz;
    let _e309 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e306.x, _e306.y, _e306.z, _e309);
    let _e314 = physicalColor_u0028_();
    pixel = _e314;
    let _e315 = debugView_u0028_();
    if (_e315 == 0i) {
        let _e317 = softEdge_u0028_();
        let _e319 = pixel[3u];
        pixel[3u] = (_e319 * _e317);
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
