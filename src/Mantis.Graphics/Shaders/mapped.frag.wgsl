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
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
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

    let _e292 = screenPosition[3u];
    reach = _e292;
    let _e293 = reach;
    if (_e293 <= 0f) {
        return 1f;
    }
    let _e295 = screenPosition;
    let _e298 = screenPosition[2u];
    ndc = (_e295.xy / vec2(_e298));
    let _e301 = ndc;
    uv = ((_e301 * 0.5f) + vec2(0.5f));
    let _e306 = uv[1u];
    uv[1u] = (1f - _e306);
    let _e309 = uv;
    let _e310 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e309, 0f);
    d = _e310.x;
    let _e312 = d;
    if (_e312 >= 0.9999998f) {
        return 1f;
    }
    let _e315 = unnamed_1.cameraInverse;
    let _e316 = ndc;
    let _e317 = d;
    hit = (_e315 * vec4<f32>(_e316.x, _e316.y, _e317, 1f));
    let _e323 = hit[3u];
    let _e324 = hit;
    let _e327 = (_e324.xyz / vec3(_e323));
    hit[0u] = _e327.x;
    hit[1u] = _e327.y;
    hit[2u] = _e327.z;
    let _e334 = hit;
    let _e336 = world_1;
    behind = (_e334.xyz - _e336);
    let _e338 = behind;
    let _e339 = world_1;
    let _e341 = unnamed.camera;
    if (dot(_e338, (_e339 - _e341.xyz)) > 0f) {
        let _e346 = behind;
        local = length(_e346);
    } else {
        local = 0f;
    }
    let _e348 = local;
    gap = _e348;
    let _e349 = reach;
    let _e350 = gap;
    return smoothstep(0f, _e349, _e350);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e284 = mapRegion_1[3u];
    return ((i32(_e284) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e284 = (*c);
    (*c) = clamp(_e284, vec3(0f), vec3(1f));
    let _e288 = (*c);
    let _e293 = (*c);
    let _e295 = (*c);
    return select(((pow(_e288, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e293 * 12.92f), (_e295 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e284 = (*c_1);
    let _e290 = (*c_1);
    let _e293 = (*c_1);
    return select(pow(((_e284 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e290 / vec3(12.92f)), (_e293 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5754_: bool;

    let _e298 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e298));
    let _e301 = gl_FragCoord_1;
    let _e303 = size;
    uv_1 = (_e301.xy / _e303);
    let _e306 = surfaceMode[3u];
    if (_e306 > 0f) {
        let _e308 = (*v);
        let _e310 = (*n);
        let _e312 = surfaceMode[2u];
        ray = refract(-(_e308), _e310, (1f / max(_e312, 1f)));
        let _e317 = unnamed_1.cameraViewProjection;
        let _e318 = world_1;
        entry = (_e317 * vec4<f32>(_e318.x, _e318.y, _e318.z, 1f));
        let _e325 = unnamed_1.cameraViewProjection;
        let _e326 = world_1;
        let _e327 = ray;
        let _e329 = surfaceMode[3u];
        let _e331 = (_e326 + (_e327 * _e329));
        exitClip = (_e325 * vec4<f32>(_e331.x, _e331.y, _e331.z, 1f));
        let _e338 = entry[3u];
        let _e339 = (_e338 > 0f);
        phi_5754_ = _e339;
        if _e339 {
            let _e341 = exitClip[3u];
            phi_5754_ = (_e341 > 0f);
        }
        let _e344 = phi_5754_;
        if _e344 {
            let _e345 = exitClip;
            let _e348 = exitClip[3u];
            let _e351 = entry;
            let _e354 = entry[3u];
            screenShift = (((_e345.xy / vec2(_e348)) - (_e351.xy / vec2(_e354))) * 0.5f);
            let _e360 = screenShift[1u];
            screenShift[1u] = -(_e360);
            let _e363 = screenShift;
            let _e364 = uv_1;
            uv_1 = (_e364 + _e363);
        }
    }
    let _e366 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e366));
    let _e371 = uv_1;
    let _e372 = size;
    let _e375 = limit;
    let _e377 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e371, (vec2(0.5f) / _e372), _e375));
    c_2 = _e377.xyz;
    let _e379 = (*roughness);
    let _e380 = (*roughness);
    let _e384 = size[1u];
    blurTexels = (((_e379 * _e380) * 0.02f) * _e384);
    let _e386 = blurTexels;
    if (_e386 >= 1f) {
        let _e388 = blurTexels;
        let _e389 = size;
        step_ = (vec2(_e388) / _e389);
        let _e392 = uv_1;
        let _e394 = step_[0u];
        let _e396 = step_[1u];
        let _e399 = size;
        let _e402 = limit;
        let _e404 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e392 + vec2<f32>(_e394, _e396)), (vec2(0.5f) / _e399), _e402));
        let _e406 = c_2;
        c_2 = (_e406 + _e404.xyz);
        let _e408 = uv_1;
        let _e410 = step_[0u];
        let _e413 = step_[1u];
        let _e416 = size;
        let _e419 = limit;
        let _e421 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e408 + vec2<f32>(-(_e410), _e413)), (vec2(0.5f) / _e416), _e419));
        let _e423 = c_2;
        c_2 = (_e423 + _e421.xyz);
        let _e425 = uv_1;
        let _e427 = step_[0u];
        let _e429 = step_[1u];
        let _e433 = size;
        let _e436 = limit;
        let _e438 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e425 + vec2<f32>(_e427, -(_e429))), (vec2(0.5f) / _e433), _e436));
        let _e440 = c_2;
        c_2 = (_e440 + _e438.xyz);
        let _e442 = uv_1;
        let _e443 = step_;
        let _e445 = size;
        let _e448 = limit;
        let _e450 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e442 - _e443), (vec2(0.5f) / _e445), _e448));
        let _e452 = c_2;
        c_2 = (_e452 + _e450.xyz);
        let _e454 = c_2;
        c_2 = (_e454 * 0.2f);
    }
    let _e457 = surfaceMode[1u];
    if (_e457 > 0.5f) {
        let _e459 = c_2;
        local_1 = _e459;
    } else {
        let _e460 = c_2;
        param = _e460;
        let _e461 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e461;
    }
    let _e462 = local_1;
    return _e462;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e286 = unnamed_1.hazeColors[1i];
    let _e288 = (*light);
    let _e291 = (*light);
    return (_e286.xyz * ((0.42f * pow(_e288, 38f)) + (0.29f * pow(_e291, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e287 = unnamed.sun;
    let _e290 = unnamed.sun;
    if (dot(_e287.xyz, _e290.xyz) > 0.00000000000000000001f) {
        let _e294 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e294, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e298 = local_2;
    away = _e298;
    let _e300 = unnamed.fog;
    let _e304 = unnamed_1.hazeColors[0i];
    let _e306 = away;
    return mix(_e300.xyz, _e304.xyz, vec3(_e306));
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

    let _e294 = unnamed.fog[3u];
    if (_e294 <= 0f) {
        let _e296 = (*c_3);
        return _e296;
    }
    let _e297 = world_1;
    let _e299 = unnamed.camera;
    path = (_e297 - _e299.xyz);
    let _e302 = path;
    dist = length(_e302);
    let _e304 = path;
    let _e305 = dist;
    let _e310 = unnamed.sun;
    light_2 = max(0f, dot((_e304 / vec3(max(_e305, 0.001f))), _e310.xyz));
    let _e316 = unnamed.fog[3u];
    let _e318 = dist;
    let _e323 = world_1[1u];
    air = (1f - exp(((-(_e316) * max(0f, (_e318 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e323 * 0.05f)), 0f, 1f))))));
    let _e332 = light_2;
    param_1 = _e332;
    let _e333 = hazeColor_u0028_f1_u003b((&param_1));
    let _e334 = light_2;
    param_2 = _e334;
    let _e335 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e333 + _e335);
    let _e337 = (*c_3);
    let _e338 = airColor;
    param_3 = _e338;
    let _e339 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e340 = air;
    return mix(_e337, _e339, vec3(_e340));
}

fn debugDraw_u0028_() -> i32 {
    let _e284 = mapRegion_1[3u];
    return (i32(_e284) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e297 = (*view);
    if (_e297 == 1i) {
        let _e299 = (*base);
        param_4 = _e299;
        let _e300 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e300;
    } else {
        let _e301 = (*view);
        if (_e301 == 2i) {
            let _e303 = (*n_1);
            c_4 = clamp(((_e303 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e310 = (*view);
            if (_e310 == 3i) {
                let _e312 = (*roughness_1);
                c_4 = vec3(_e312);
            } else {
                let _e314 = (*view);
                if (_e314 == 4i) {
                    let _e316 = world_1;
                    let _e318 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e316, _e318.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e327 = (*view);
                    if (_e327 == 5i) {
                        let _e329 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e329 + 1i)) * 10368889u) & 16777215u);
                        let _e334 = id;
                        let _e338 = id;
                        let _e343 = id;
                        c_4 = (vec3<f32>(f32((_e334 >> u32(16i))), f32(((_e338 >> u32(8i)) & 255u)), f32((_e343 & 255u))) / vec3(255f));
                    } else {
                        let _e349 = (*view);
                        if (_e349 == 6i) {
                            let _e351 = (*direct);
                            param_5 = _e351;
                            let _e352 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e352;
                        } else {
                            let _e353 = (*view);
                            if (_e353 == 7i) {
                                let _e355 = (*indirect);
                                param_6 = _e355;
                                let _e356 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e356;
                            } else {
                                let _e357 = (*view);
                                if (_e357 == 8i) {
                                    let _e359 = (*reflection);
                                    param_7 = _e359;
                                    let _e360 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e360;
                                } else {
                                    let _e361 = (*view);
                                    if (_e361 == 9i) {
                                        let _e363 = (*shadow);
                                        c_4 = vec3(_e363);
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
    let _e365 = c_4;
    return vec4<f32>(_e365.x, _e365.y, _e365.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e289 = unnamed_1.rainMap[2i][1u];
    side = i32(_e289);
    let _e291 = side;
    let _e293 = (*at);
    (*at) = (_e293 & vec2((_e291 - 1i)));
    let _e296 = (*layer);
    let _e297 = side;
    let _e303 = (*at)[0u];
    let _e308 = (*at)[1u];
    let _e310 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e296 * (_e297 >> u32(2i)))) + (_e303 >> u32(2i))), _e308), 0i);
    let _e312 = (*at)[0u];
    let _e313 = (_e312 & 3i);
    return select(select(select(_e310[0i], _e310[1i], (1i == _e313)), _e310[2i], (2i == _e313)), _e310[3i], (3i == _e313));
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
    var phi_2365_: bool;

    let _e304 = (*layer_1);
    if (_e304 == 0i) {
        let _e309 = unnamed_1.rainMap[2i][2u];
        local_3 = _e309;
    } else {
        let _e313 = unnamed_1.rainMap[2i][3u];
        local_3 = _e313;
    }
    let _e314 = local_3;
    if (_e314 < 0.5f) {
        return 0f;
    }
    let _e316 = (*layer_1);
    let _e319 = unnamed_1.rainMap[_e316];
    window = _e319;
    let _e320 = (*p);
    let _e322 = window;
    let _e325 = (*p)[1u];
    let _e331 = unnamed_1.rainMap[2i][0u];
    let _e334 = (*n_2);
    at_1 = ((((_e320.xz + (_e322.zw * _e325)) / vec2(_e331)) + (_e334.xz * 1.5f)) - vec2(0.5f));
    let _e341 = (*p)[1u];
    let _e345 = unnamed_1.rainMap[2i][0u];
    let _e348 = (*n_2)[1u];
    height = (_e341 + ((1.5f * _e345) * _e348));
    let _e351 = at_1;
    first = floor(_e351);
    let _e353 = first;
    let _e354 = window;
    inside = (_e353 - _e354.xy);
    let _e357 = inside;
    let _e359 = any((_e357 < vec2<f32>(0f, 0f)));
    phi_2365_ = _e359;
    if !(_e359) {
        let _e361 = inside;
        let _e365 = unnamed_1.rainMap[2i][1u];
        phi_2365_ = any((_e361 >= vec2((_e365 - 1f))));
    }
    let _e371 = phi_2365_;
    if _e371 {
        return 0f;
    }
    let _e372 = first;
    texel = vec2<i32>(_e372);
    let _e374 = at_1;
    let _e375 = first;
    f = (_e374 - _e375);
    let _e377 = texel;
    param_8 = _e377;
    let _e378 = (*layer_1);
    param_9 = _e378;
    let _e379 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_8), (&param_9));
    let _e380 = texel;
    param_10 = (_e380 + vec2<i32>(1i, 0i));
    let _e382 = (*layer_1);
    param_11 = _e382;
    let _e383 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_10), (&param_11));
    let _e384 = texel;
    param_12 = (_e384 + vec2<i32>(0i, 1i));
    let _e386 = (*layer_1);
    param_13 = _e386;
    let _e387 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_12), (&param_13));
    let _e388 = texel;
    param_14 = (_e388 + vec2<i32>(1i, 1i));
    let _e390 = (*layer_1);
    param_15 = _e390;
    let _e391 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_14), (&param_15));
    above = vec4<f32>(_e379, _e383, _e387, _e391);
    let _e393 = above;
    let _e394 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e393 > vec4(_e394)));
    let _e399 = covered[0u];
    let _e401 = covered[1u];
    let _e403 = f[0u];
    let _e406 = covered[2u];
    let _e408 = covered[3u];
    let _e410 = f[0u];
    let _e413 = f[1u];
    return mix(mix(_e399, _e401, _e403), mix(_e406, _e408, _e410), _e413);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e287 = (*v_1);
    let _e288 = (*v_1);
    length2_ = dot(_e287, _e288);
    let _e290 = length2_;
    if (_e290 > 0.00000000000000000001f) {
        let _e292 = (*v_1);
        let _e293 = length2_;
        local_4 = (_e292 * inverseSqrt(_e293));
    } else {
        let _e296 = (*fallback);
        local_4 = _e296;
    }
    let _e297 = local_4;
    return _e297;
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

    let _e297 = unnamed_1.weatherData[1i][3u];
    count = i32(_e297);
    let _e301 = unnamed_1.weatherData[2i];
    let _e306 = unnamed_1.weatherData[3i][3u];
    slant = (_e301.xy / vec2(max(_e306, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e310 = i;
        if (_e310 < 8i) {
            let _e312 = i;
            let _e313 = count;
            if (_e312 >= _e313) {
                break;
            }
            let _e315 = i;
            let _e320 = unnamed_1.weatherData[(4i + (2i * _e315))];
            lo = _e320.xyz;
            let _e322 = i;
            let _e327 = unnamed_1.weatherData[(5i + (2i * _e322))];
            hi = _e327.xyz;
            let _e330 = lo[1u];
            let _e332 = (*p_1)[1u];
            h = (_e330 - _e332);
            let _e334 = h;
            if (_e334 < 0f) {
                continue;
            }
            let _e336 = (*p_1);
            let _e338 = slant;
            let _e339 = h;
            q = (_e336.xz - (_e338 * _e339));
            let _e343 = q[0u];
            let _e345 = lo[0u];
            let _e348 = hi[0u];
            let _e350 = q[0u];
            let _e354 = q[1u];
            let _e356 = lo[2u];
            let _e359 = hi[2u];
            let _e361 = q[1u];
            inside_1 = min(min((_e343 - _e345), (_e348 - _e350)), min((_e354 - _e356), (_e359 - _e361)));
            let _e365 = h;
            edge = (0.08f + (0.03f * _e365));
            let _e368 = cover;
            let _e369 = edge;
            let _e371 = edge;
            let _e372 = inside_1;
            cover = max(_e368, smoothstep(-(_e369), _e371, _e372));
            continue;
        } else {
            break;
        }
        continuing {
            let _e375 = i;
            i = (_e375 + 1i);
        }
    }
    let _e377 = cover;
    return _e377;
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

    let _e299 = unnamed_1.weatherData[1i][2u];
    flash = _e299;
    let _e300 = flash;
    if (NO_WEATHER || (_e300 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e303 = world_1;
    param_16 = _e303;
    let _e304 = shelterCover_u0028_vf3_u003b((&param_16));
    let _e305 = surfaceNormal_1;
    param_17 = _e305;
    param_18 = vec3<f32>(0f, 1f, 0f);
    let _e306 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_17), (&param_18));
    let _e307 = world_1;
    param_19 = _e307;
    param_20 = _e306;
    param_21 = 0i;
    let _e308 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_19), (&param_20), (&param_21));
    cover_1 = max(_e304, _e308);
    let _e310 = cover_1;
    open = (1f - (0.75f * _e310));
    let _e313 = flash;
    let _e314 = open;
    let _e318 = unnamed_1.weatherData[3i];
    let _e321 = (*base_1);
    let _e323 = (*metallic);
    let _e326 = (*ao);
    let _e329 = (*n_3)[1u];
    return (((((_e318.xyz * (_e313 * _e314)) * _e321) * (1f - _e323)) * _e326) * (0.35f + (0.65f * max(_e329, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e285 = (*uv_2);
    let _e286 = (*pitch);
    let _e291 = (*pitch);
    return ((vec2(1f) + (_e285 * (_e286 - 2f))) / vec2(_e291));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2901_: bool;

    let _e285 = (*ray_1);
    a = abs(_e285);
    let _e288 = a[0u];
    let _e290 = a[1u];
    let _e291 = (_e288 >= _e290);
    phi_2901_ = _e291;
    if _e291 {
        let _e293 = a[0u];
        let _e295 = a[2u];
        phi_2901_ = (_e293 >= _e295);
    }
    let _e298 = phi_2901_;
    if _e298 {
        let _e300 = (*ray_1)[0u];
        return select(1i, 0i, (_e300 >= 0f));
    }
    let _e304 = a[1u];
    let _e306 = a[2u];
    if (_e304 >= _e306) {
        let _e309 = (*ray_1)[1u];
        return select(3i, 2i, (_e309 >= 0f));
    }
    let _e313 = (*ray_1)[2u];
    return select(5i, 4i, (_e313 >= 0f));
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

    let _e293 = (*d_1);
    param_22 = _e293;
    let _e294 = pointFace_u0028_vf3_u003b((&param_22));
    face = _e294;
    let _e295 = face;
    if (_e295 < 2i) {
        let _e297 = face;
        if (_e297 == 0i) {
            let _e300 = (*d_1)[2u];
            local_5 = -(_e300);
        } else {
            let _e303 = (*d_1)[2u];
            local_5 = _e303;
        }
        let _e304 = local_5;
        let _e306 = (*d_1)[1u];
        let _e310 = (*d_1)[0u];
        st = (vec2<f32>(_e304, -(_e306)) / vec2(abs(_e310)));
    } else {
        let _e314 = face;
        if (_e314 < 4i) {
            let _e317 = (*d_1)[0u];
            let _e318 = face;
            if (_e318 == 2i) {
                let _e321 = (*d_1)[2u];
                local_6 = _e321;
            } else {
                let _e323 = (*d_1)[2u];
                local_6 = -(_e323);
            }
            let _e325 = local_6;
            let _e328 = (*d_1)[1u];
            st = (vec2<f32>(_e317, _e325) / vec2(abs(_e328)));
        } else {
            let _e332 = face;
            if (_e332 == 4i) {
                let _e335 = (*d_1)[0u];
                local_7 = _e335;
            } else {
                let _e337 = (*d_1)[0u];
                local_7 = -(_e337);
            }
            let _e339 = local_7;
            let _e341 = (*d_1)[1u];
            let _e345 = (*d_1)[2u];
            st = (vec2<f32>(_e339, -(_e341)) / vec2(abs(_e345)));
        }
    }
    let _e349 = face;
    let _e352 = st;
    param_23 = ((_e352 * 0.5f) + vec2(0.5f));
    let _e356 = (*pitch_1);
    param_24 = _e356;
    let _e357 = innerTile_u0028_vf2_u003b_f1_u003b((&param_23), (&param_24));
    return (vec2<f32>(f32(_e349), 0f) + _e357);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_25: vec3<f32>;
    var param_26: f32;

    let _e292 = unnamed_1.localLights[0i][2u];
    c_5 = _e292;
    let _e296 = unnamed_1.localLights[0i][3u];
    s = _e296;
    let _e297 = c_5;
    let _e299 = (*direction)[0u];
    let _e301 = s;
    let _e303 = (*direction)[2u];
    let _e307 = (*direction)[1u];
    let _e308 = s;
    let _e310 = (*direction)[0u];
    let _e312 = c_5;
    let _e314 = (*direction)[2u];
    param_25 = vec3<f32>(((_e297 * _e299) - (_e301 * _e303)), _e307, ((_e308 * _e310) + (_e312 * _e314)));
    let _e318 = (*pitch_2);
    param_26 = _e318;
    let _e319 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_25), (&param_26));
    return _e319;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e286 = (*face_1);
    let _e287 = (*layer_2);
    let _e292 = (*grid);
    let _e294 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e286 + vec2<f32>(0f, (6f + (8f * _e287)))) / _e292), 0f);
    return _e294.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e290 = (*roughness_2);
    row = (_e290 * 5f);
    let _e292 = (*face_2);
    let _e293 = row;
    let _e295 = (*layer_3);
    lo_1 = (_e292 + vec2<f32>(0f, (floor(_e293) + (8f * _e295))));
    let _e300 = (*face_2);
    let _e301 = row;
    let _e303 = (*layer_3);
    hi_1 = (_e300 + vec2<f32>(0f, (ceil(_e301) + (8f * _e303))));
    let _e308 = lo_1;
    let _e309 = (*grid_1);
    let _e311 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e308 / _e309), 0f);
    let _e313 = hi_1;
    let _e314 = (*grid_1);
    let _e316 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e313 / _e314), 0f);
    let _e318 = row;
    return mix(_e311.xyz, _e316.xyz, vec3(fract(_e318)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e293 = (*i_1);
    let _e298 = unnamed_1.reflectionData[(4i + (2i * _e293))];
    center = _e298.xyz;
    let _e300 = (*i_1);
    let _e305 = unnamed_1.reflectionData[(5i + (2i * _e300))];
    extents = _e305.xyz;
    let _e307 = center;
    let _e308 = extents;
    let _e310 = (*p_2);
    low = ((_e307 - _e308) - _e310);
    let _e312 = center;
    let _e313 = extents;
    let _e315 = (*p_2);
    high = ((_e312 + _e313) - _e315);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e317 = axis;
        if (_e317 < 3i) {
            let _e319 = axis;
            let _e321 = (*r)[_e319];
            if (abs(_e321) >= 0.000001f) {
                let _e324 = t;
                let _e325 = axis;
                let _e327 = low[_e325];
                let _e328 = axis;
                let _e330 = (*r)[_e328];
                let _e332 = axis;
                let _e334 = high[_e332];
                let _e335 = axis;
                let _e337 = (*r)[_e335];
                t = min(_e324, max((_e327 / _e330), (_e334 / _e337)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e341 = axis;
            axis = (_e341 + 1i);
        }
    }
    let _e343 = t;
    if (_e343 < 100000000000000000000000000000f) {
        let _e345 = (*p_2);
        let _e346 = (*r);
        let _e347 = t;
        let _e351 = center;
        local_8 = ((_e345 + (_e346 * max(_e347, 0f))) - _e351);
    } else {
        let _e353 = (*r);
        local_8 = _e353;
    }
    let _e354 = local_8;
    return _e354;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e290 = (*i_2);
    let _e295 = unnamed_1.reflectionData[(4i + (2i * _e290))];
    shape = _e295;
    let _e296 = (*i_2);
    let _e301 = unnamed_1.reflectionData[(5i + (2i * _e296))];
    size_1 = _e301;
    let _e302 = size_1;
    let _e304 = (*p_3);
    let _e305 = shape;
    inside_2 = (_e302.xyz - abs((_e304 - _e305.xyz)));
    let _e311 = inside_2[0u];
    let _e313 = inside_2[1u];
    let _e315 = inside_2[2u];
    margin = min(_e311, min(_e313, _e315));
    let _e318 = margin;
    if (_e318 <= 0f) {
        return 0f;
    }
    let _e321 = shape[3u];
    if (_e321 > 0f) {
        let _e323 = margin;
        let _e325 = shape[3u];
        local_9 = min((_e323 / _e325), 1f);
    } else {
        local_9 = 1f;
    }
    let _e328 = local_9;
    return _e328;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e287 = unnamed_1.bakedLight[0i];
    let _e290 = (*x);
    let _e291 = (*y);
    let _e294 = textureLoad(environmentMapTexture, (vec2<i32>(_e287.xy) + vec2<i32>(_e290, _e291)), 0i);
    return _e294;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e286 = (*d_2);
    a_1 = abs(_e286);
    let _e288 = (*d_2);
    let _e291 = a_1[0u];
    let _e293 = a_1[1u];
    let _e296 = a_1[2u];
    p_4 = (_e288.xy / vec2(((_e291 + _e293) + _e296)));
    let _e301 = (*d_2)[2u];
    if (_e301 < 0f) {
        let _e303 = p_4;
        let _e309 = p_4[0u];
        let _e313 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e303.yx)) * vec2<f32>(select(-1f, 1f, (_e309 >= 0f)), select(-1f, 1f, (_e313 >= 0f))));
    }
    let _e318 = p_4;
    return ((_e318 * 0.5f) + vec2(0.5f));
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

    let _e331 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e331.xyz);
    let _e335 = count_1[0u];
    if (_e335 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e339 = unnamed_1.bakedLight[2i];
    spacing = _e339.xyz;
    let _e341 = count_1;
    last = vec3<f32>((_e341 - vec3(1i)));
    let _e345 = world_1;
    let _e348 = unnamed_1.bakedLight[1i];
    let _e351 = spacing;
    cell = ((_e345 - _e348.xyz) / _e351);
    let _e353 = cell;
    let _e355 = cell;
    let _e356 = last;
    beyond = max(max(-(_e353), (_e355 - _e356)), vec3<f32>(0f, 0f, 0f));
    let _e361 = beyond[0u];
    let _e363 = beyond[1u];
    let _e365 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e361, max(_e363, _e365)))), 1f);
    let _e371 = inside_3;
    if (_e371 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e374 = spacing[0u];
    let _e376 = spacing[1u];
    let _e378 = spacing[2u];
    nearest = min(_e374, min(_e376, _e378));
    let _e381 = world_1;
    let _e382 = (*n_4);
    let _e384 = (*v_2);
    let _e388 = nearest;
    from_ = (_e381 + ((((_e382 * 0.6f) + (_e384 * 0.4f)) * 0.25f) * _e388));
    let _e391 = cell;
    let _e393 = last;
    low_1 = vec3<i32>(clamp(floor(_e391), vec3<f32>(0f, 0f, 0f), _e393));
    let _e396 = cell;
    let _e397 = low_1;
    part = clamp((_e396 - vec3<f32>(_e397)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e404 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e404) / 8i);
    let _e407 = (*n_4);
    across = vec4<f32>(1f, _e407.x, _e407.y, _e407.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e412 = i_3;
        if (_e412 < 8i) {
            let _e414 = i_3;
            let _e416 = i_3;
            let _e420 = i_3;
            corner = vec3<i32>((_e414 & 1i), ((_e416 >> u32(1i)) & 1i), (_e420 >> u32(2i)));
            let _e424 = part;
            let _e427 = part;
            let _e428 = corner;
            share = mix((vec3(1f) - _e424), _e427, vec3<f32>(_e428));
            let _e432 = share[0u];
            let _e434 = share[1u];
            let _e437 = share[2u];
            weight = ((_e432 * _e434) * _e437);
            let _e439 = weight;
            if (_e439 < 0.0001f) {
                continue;
            }
            let _e441 = low_1;
            let _e442 = corner;
            let _e444 = count_1;
            at_2 = min((_e441 + _e442), (_e444 - vec3(1i)));
            let _e449 = at_2[2u];
            let _e451 = count_1[1u];
            let _e454 = at_2[1u];
            let _e457 = count_1[0u];
            let _e460 = at_2[0u];
            index = ((((_e449 * _e451) + _e454) * _e457) + _e460);
            let _e462 = index;
            let _e463 = columns;
            x_1 = ((_e462 - (i32(floor((f32(_e462) / f32(_e463)))) * _e463)) * 8i);
            let _e475 = unnamed_1.bakedLight[1i][3u];
            let _e477 = index;
            let _e478 = columns;
            y_1 = (i32(_e475) + ((_e477 / _e478) * 9i));
            let _e484 = unnamed_1.bakedLight[1i];
            let _e486 = at_2;
            let _e488 = spacing;
            probe = (_e484.xyz + (vec3<f32>(_e486) * _e488));
            let _e491 = probe;
            let _e492 = world_1;
            param_27 = (_e491 - _e492);
            let _e494 = (*n_4);
            param_28 = _e494;
            let _e495 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
            let _e496 = (*n_4);
            facing = ((0.5f * dot(_e495, _e496)) + 0.5f);
            let _e500 = facing;
            let _e501 = facing;
            let _e504 = weight;
            weight = (_e504 * ((_e500 * _e501) + 0.05f));
            let _e506 = from_;
            let _e507 = probe;
            away_1 = (_e506 - _e507);
            let _e509 = away_1;
            range = length(_e509);
            let _e511 = x_1;
            let _e513 = y_1;
            let _e519 = away_1;
            param_29 = _e519;
            let _e520 = (*n_4);
            param_30 = _e520;
            let _e521 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
            param_31 = _e521;
            let _e522 = octahedral_u0028_vf3_u003b((&param_31));
            tile = ((vec2<f32>(f32(_e511), f32((_e513 + 1i))) + vec2(1f)) + (_e522 * 6f));
            let _e527 = unnamed_1.bakedLight[0i];
            let _e529 = tile;
            let _e531 = textureDimensions(environmentMapTexture, 0i);
            let _e535 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e527.xy + _e529) / vec2<f32>(vec2<i32>(_e531))), 0f);
            moments = _e535.xy;
            let _e537 = range;
            let _e539 = moments[0u];
            if (_e537 > _e539) {
                let _e542 = moments[1u];
                let _e544 = moments[0u];
                let _e546 = moments[0u];
                variance = abs((_e542 - (_e544 * _e546)));
                let _e550 = range;
                let _e552 = moments[0u];
                past = (_e550 - _e552);
                let _e554 = variance;
                let _e555 = variance;
                let _e556 = past;
                let _e557 = past;
                seen = (_e554 / max((_e555 + (_e556 * _e557)), 0.00000001f));
                let _e562 = seen;
                let _e563 = seen;
                let _e565 = seen;
                let _e568 = weight;
                weight = (_e568 * max(((_e562 * _e563) * _e565), 0.0001f));
            }
            let _e570 = x_1;
            param_32 = (_e570 + 3i);
            let _e572 = y_1;
            param_33 = _e572;
            let _e573 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_32), (&param_33));
            if (_e573.x < 0.5f) {
                let _e576 = weight;
                weight = (_e576 * 0.001f);
            }
            let _e578 = weight;
            let _e579 = x_1;
            param_34 = _e579;
            let _e580 = y_1;
            param_35 = _e580;
            let _e581 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_34), (&param_35));
            let _e582 = across;
            let _e584 = x_1;
            param_36 = (_e584 + 1i);
            let _e586 = y_1;
            param_37 = _e586;
            let _e587 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_36), (&param_37));
            let _e588 = across;
            let _e590 = x_1;
            param_38 = (_e590 + 2i);
            let _e592 = y_1;
            param_39 = _e592;
            let _e593 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_38), (&param_39));
            let _e594 = across;
            let _e599 = light_3;
            light_3 = (_e599 + (max(vec3<f32>(dot(_e581, _e582), dot(_e587, _e588), dot(_e593, _e594)), vec3<f32>(0f, 0f, 0f)) * _e578));
            let _e601 = weight;
            let _e602 = total;
            total = (_e602 + _e601);
            continue;
        } else {
            break;
        }
        continuing {
            let _e604 = i_3;
            i_3 = (_e604 + 1i);
        }
    }
    let _e606 = light_3;
    let _e607 = total;
    let _e610 = (_e606 / vec3(max(_e607, 0.000000000001f)));
    let _e611 = inside_3;
    return vec4<f32>(_e610.x, _e610.y, _e610.z, _e611);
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

    let _e297 = lightmapCoord_1[2u];
    chart = i32((_e297 + 0.5f));
    let _e303 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e303);
    let _e305 = chart;
    let _e306 = width;
    let _e317 = unnamed_1.bakedLight[2i][3u];
    let _e319 = chart;
    let _e320 = width;
    param_40 = (_e305 - (i32(floor((f32(_e305) / f32(_e306)))) * _e306));
    param_41 = (i32(_e317) + (_e319 / _e320));
    let _e323 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_40), (&param_41));
    place = _e323;
    let _e326 = unnamed_1.bakedLight[0i];
    let _e328 = place;
    let _e333 = lightmapCoord_1;
    let _e336 = place;
    at_3 = (((_e326.xy + _e328.xy) + vec2(0.5f)) + (clamp(_e333.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e336.zw - vec2(1f))));
    let _e342 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e342));
    let _e345 = at_3;
    let _e346 = size_2;
    let _e348 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e345 / _e346), 0f);
    light_4 = _e348.xyz;
    let _e350 = at_3;
    let _e354 = unnamed_1.bakedLight[0i][3u];
    let _e357 = size_2;
    let _e359 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e350 + vec2<f32>(0f, _e354)) / _e357), 0f);
    from_1 = _e359.xyz;
    let _e361 = from_1;
    let _e362 = surfaceNormal_1;
    param_42 = _e362;
    let _e363 = (*n_5);
    param_43 = _e363;
    let _e364 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    flatLight = (1f + max(dot(_e361, _e364), 0f));
    let _e368 = light_4;
    let _e369 = from_1;
    let _e370 = (*n_5);
    let _e373 = flatLight;
    return (_e368 * clamp(((1f + dot(_e369, _e370)) / _e373), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var phi_5169_: bool;

    phi_5169_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e293 = unnamed_1.bakedLight[0i][2u];
        phi_5169_ = (_e293 < 0.5f);
    }
    let _e296 = phi_5169_;
    if _e296 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e299 = unnamed_1.skyLight[1i];
    let _e300 = _e299.xyz;
    let _e306 = lightmapCoord_1[2u];
    if (_e306 > -0.5f) {
        let _e308 = (*n_6);
        param_44 = _e308;
        let _e309 = lightmapLight_u0028_vf3_u003b((&param_44));
        local_10 = vec4<f32>(_e309.x, _e309.y, _e309.z, 1f);
    } else {
        let _e314 = (*n_6);
        param_45 = _e314;
        let _e315 = (*v_3);
        param_46 = _e315;
        let _e316 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
        local_10 = _e316;
    }
    let _e317 = local_10;
    return (vec4<f32>(_e300.x, _e300.y, _e300.z, 1f) * _e317);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4651_: bool;

    phi_4651_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e287 = unnamed_1.reflectionData[3i][0u];
        phi_4651_ = (_e287 < 0.5f);
    }
    let _e290 = phi_4651_;
    if _e290 {
        return 1f;
    }
    let _e291 = gl_FragCoord_1;
    let _e294 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e291.xy), 0i);
    return _e294.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e285 = (*ndc_1);
    uv_3 = ((_e285.xy * 0.5f) + vec2(0.5f));
    let _e291 = uv_3[1u];
    uv_3[1u] = (1f - _e291);
    let _e294 = uv_3;
    return _e294;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_7: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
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
    var last_1: f32;
    var found: f32;
    var k: i32;
    var f_1: f32;
    var t_1: f32;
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
    var phi_4024_: bool;
    var phi_4031_: bool;
    var phi_4039_: bool;
    var phi_4046_: bool;
    var phi_4206_: bool;
    var phi_4227_: bool;

    let _e342 = unnamed_1.reflectionData[0i];
    settings = _e342;
    let _e345 = unnamed_1.reflectionData[1i];
    history = _e345;
    phi_4024_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e350 = unnamed_1.reflectionData[3i][1u];
        phi_4024_ = (_e350 < 0.5f);
    }
    let _e353 = phi_4024_;
    phi_4031_ = _e353;
    if !(_e353) {
        let _e356 = history[2u];
        phi_4031_ = (_e356 < 0.5f);
    }
    let _e359 = phi_4031_;
    phi_4039_ = _e359;
    if !(_e359) {
        let _e361 = (*roughness_3);
        let _e363 = history[0u];
        phi_4039_ = (_e361 >= _e363);
    }
    let _e366 = phi_4039_;
    phi_4046_ = _e366;
    if !(_e366) {
        let _e369 = settings[0u];
        phi_4046_ = (_e369 <= 0f);
    }
    let _e372 = phi_4046_;
    if _e372 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e373 = (*v_4);
    let _e375 = (*n_7);
    r_1 = reflect(-(_e373), _e375);
    let _e378 = history[0u];
    let _e381 = history[0u];
    let _e382 = (*roughness_3);
    let _e385 = r_1;
    let _e386 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e378), _e381, _e382)) * (1f - smoothstep(0.55f, 0.9f, dot(_e385, _e386))));
    let _e391 = fade;
    if (_e391 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e394 = settings[1u];
    reach_1 = _e394;
    let _e396 = settings[3u];
    thickness = _e396;
    let _e398 = settings[2u];
    steps = i32(_e398);
    let _e401 = unnamed.camera;
    let _e403 = world_1;
    eyeDistance = distance(_e401.xyz, _e403);
    let _e405 = world_1;
    let _e406 = (*n_7);
    let _e407 = eyeDistance;
    start = (_e405 + (_e406 * max(0.01f, (0.002f * _e407))));
    let _e414 = unnamed_1.reflectionMatrices[0i];
    let _e415 = start;
    origin = (_e414 * vec4<f32>(_e415.x, _e415.y, _e415.z, 1f));
    let _e423 = unnamed_1.reflectionMatrices[0i];
    let _e424 = r_1;
    along = (_e423 * vec4<f32>(_e424.x, _e424.y, _e424.z, 0f));
    let _e431 = history[1u];
    if (_e431 < 0f) {
        local_11 = 0f;
    } else {
        let _e433 = gl_FragCoord_1;
        let _e436 = history[1u];
        local_11 = fract((52.982918f * fract(dot((_e433.xy + vec2((5.588238f * _e436))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e444 = local_11;
    early = _e444;
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e445 = k;
        if (_e445 <= 64i) {
            let _e447 = k;
            let _e448 = steps;
            if (_e447 > _e448) {
                break;
            }
            let _e450 = k;
            let _e452 = early;
            let _e454 = steps;
            f_1 = ((f32(_e450) - _e452) / f32(_e454));
            let _e457 = reach_1;
            let _e458 = f_1;
            let _e460 = f_1;
            t_1 = ((_e457 * _e458) * _e460);
            let _e462 = origin;
            let _e463 = along;
            let _e464 = t_1;
            clip = (_e462 + (_e463 * _e464));
            let _e468 = clip[3u];
            if (_e468 <= 0f) {
                break;
            }
            let _e470 = clip;
            let _e473 = clip[3u];
            ndc_2 = (_e470.xyz / vec3(_e473));
            let _e476 = ndc_2;
            let _e480 = any((abs(_e476.xy) > vec2<f32>(1f, 1f)));
            phi_4206_ = _e480;
            if !(_e480) {
                let _e483 = ndc_2[2u];
                phi_4206_ = (_e483 > 1f);
            }
            let _e486 = phi_4206_;
            if _e486 {
                break;
            }
            let _e487 = ndc_2;
            param_47 = _e487;
            let _e488 = historyUV_u0028_vf3_u003b((&param_47));
            let _e489 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e488, 0f);
            d_3 = _e489.x;
            let _e491 = d_3;
            let _e492 = (_e491 < 0.9999998f);
            phi_4227_ = _e492;
            if _e492 {
                let _e493 = d_3;
                let _e495 = ndc_2[2u];
                phi_4227_ = (_e493 < _e495);
            }
            let _e498 = phi_4227_;
            if _e498 {
                let _e501 = unnamed_1.reflectionMatrices[1i];
                let _e502 = ndc_2;
                let _e503 = _e502.xy;
                let _e504 = d_3;
                h_1 = (_e501 * vec4<f32>(_e503.x, _e503.y, _e504, 1f));
                let _e510 = unnamed.camera;
                let _e512 = start;
                let _e513 = r_1;
                let _e514 = t_1;
                let _e519 = unnamed.camera;
                let _e521 = h_1;
                let _e524 = h_1[3u];
                gap_1 = (distance(_e510.xyz, (_e512 + (_e513 * _e514))) - distance(_e519.xyz, (_e521.xyz / vec3(_e524))));
                let _e529 = gap_1;
                let _e530 = thickness;
                let _e531 = t_1;
                let _e532 = last_1;
                if (_e529 < (_e530 + (_e531 - _e532))) {
                    let _e536 = t_1;
                    found = _e536;
                    break;
                }
            }
            let _e537 = t_1;
            last_1 = _e537;
            continue;
        } else {
            break;
        }
        continuing {
            let _e538 = k;
            k = (_e538 + 1i);
        }
    }
    let _e540 = found;
    if (_e540 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e542 = last_1;
    lo_2 = _e542;
    let _e543 = found;
    hi_2 = _e543;
    k_1 = 0i;
    loop {
        let _e544 = k_1;
        if (_e544 < 6i) {
            let _e546 = lo_2;
            let _e547 = hi_2;
            mid = (0.5f * (_e546 + _e547));
            let _e550 = origin;
            let _e551 = along;
            let _e552 = mid;
            clip_1 = (_e550 + (_e551 * _e552));
            let _e555 = clip_1;
            let _e558 = clip_1[3u];
            ndc_3 = (_e555.xyz / vec3(_e558));
            let _e561 = ndc_3;
            param_48 = _e561;
            let _e562 = historyUV_u0028_vf3_u003b((&param_48));
            let _e563 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e562, 0f);
            d_4 = _e563.x;
            let _e565 = d_4;
            let _e567 = ndc_3[2u];
            if (_e565 < _e567) {
                let _e569 = mid;
                hi_2 = _e569;
            } else {
                let _e570 = mid;
                lo_2 = _e570;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e571 = k_1;
            k_1 = (_e571 + 1i);
        }
    }
    let _e573 = origin;
    let _e574 = along;
    let _e575 = hi_2;
    clip_2 = (_e573 + (_e574 * _e575));
    let _e578 = clip_2;
    let _e581 = clip_2[3u];
    ndc_4 = (_e578.xyz / vec3(_e581));
    let _e584 = ndc_4;
    param_49 = _e584;
    let _e585 = historyUV_u0028_vf3_u003b((&param_49));
    uv_4 = _e585;
    let _e586 = uv_4;
    let _e587 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e586, 0f);
    d_5 = _e587.x;
    let _e589 = d_5;
    if (_e589 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e593 = unnamed_1.reflectionMatrices[1i];
    let _e594 = ndc_4;
    let _e595 = _e594.xy;
    let _e596 = d_5;
    h_2 = (_e593 * vec4<f32>(_e595.x, _e595.y, _e596, 1f));
    let _e601 = h_2;
    let _e604 = h_2[3u];
    hit_1 = (_e601.xyz / vec3(_e604));
    let _e609 = unnamed_1.reflectionMatrices[2i];
    let _e610 = hit_1;
    before = (_e609 * vec4<f32>(_e610.x, _e610.y, _e610.z, 1f));
    let _e617 = before[3u];
    if (_e617 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e619 = before;
    let _e622 = before[3u];
    previous = (_e619.xyz / vec3(_e622));
    let _e625 = previous;
    if any((abs(_e625.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e630 = previous;
    param_50 = _e630;
    let _e631 = historyUV_u0028_vf3_u003b((&param_50));
    back = _e631;
    let _e632 = back;
    let _e633 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e632, 0f);
    pd = _e633.x;
    let _e635 = pd;
    if (_e635 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e639 = unnamed_1.reflectionMatrices[3i];
    let _e640 = previous;
    let _e641 = _e640.xy;
    let _e642 = pd;
    ph = (_e639 * vec4<f32>(_e641.x, _e641.y, _e642, 1f));
    let _e647 = thickness;
    let _e650 = unnamed.camera;
    let _e652 = hit_1;
    tolerance = max((0.5f * _e647), (0.02f * distance(_e650.xyz, _e652)));
    let _e656 = ph;
    let _e659 = ph[3u];
    let _e662 = hit_1;
    let _e664 = tolerance;
    if (distance((_e656.xyz / vec3(_e659)), _e662) > _e664) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e666 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e666));
    let _e669 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e669));
    let _e674 = back;
    let _e675 = size_3;
    let _e678 = limit_1;
    let _e680 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e674, (vec2(0.5f) / _e675), _e678), 0f);
    c_6 = _e680.xyz;
    let _e682 = (*roughness_3);
    let _e683 = (*roughness_3);
    let _e685 = hi_2;
    let _e688 = unnamed.camera;
    let _e690 = hit_1;
    spread = min((((_e682 * _e683) * _e685) / max(distance(_e688.xyz, _e690), 0.1f)), 0.05f);
    let _e695 = spread;
    let _e697 = size_3[1u];
    if ((_e695 * _e697) >= 1f) {
        let _e700 = spread;
        let _e702 = size_3[1u];
        let _e705 = size_3[0u];
        let _e707 = spread;
        o = vec2<f32>(((_e700 * _e702) / _e705), _e707);
        let _e709 = back;
        let _e710 = o;
        let _e712 = size_3;
        let _e715 = limit_1;
        let _e717 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e709 + _e710), (vec2(0.5f) / _e712), _e715), 0f);
        let _e719 = c_6;
        c_6 = (_e719 + _e717.xyz);
        let _e721 = back;
        let _e722 = o;
        let _e724 = size_3;
        let _e727 = limit_1;
        let _e729 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e721 - _e722), (vec2(0.5f) / _e724), _e727), 0f);
        let _e731 = c_6;
        c_6 = (_e731 + _e729.xyz);
        let _e733 = back;
        let _e735 = o[0u];
        let _e737 = o[1u];
        let _e741 = size_3;
        let _e744 = limit_1;
        let _e746 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e733 + vec2<f32>(_e735, -(_e737))), (vec2(0.5f) / _e741), _e744), 0f);
        let _e748 = c_6;
        c_6 = (_e748 + _e746.xyz);
        let _e750 = back;
        let _e752 = o[0u];
        let _e755 = o[1u];
        let _e758 = size_3;
        let _e761 = limit_1;
        let _e763 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e750 + vec2<f32>(-(_e752), _e755)), (vec2(0.5f) / _e758), _e761), 0f);
        let _e765 = c_6;
        c_6 = (_e765 + _e763.xyz);
        let _e767 = c_6;
        c_6 = (_e767 * 0.2f);
    }
    let _e770 = surfaceMode[1u];
    if (_e770 < 0.5f) {
        let _e772 = c_6;
        param_51 = _e772;
        let _e773 = srgbToLinear_u0028_vf3_u003b((&param_51));
        c_6 = _e773;
    }
    let _e776 = unnamed.sun[3u];
    let _e778 = c_6;
    c_6 = (_e778 / vec3(max(_e776, 0.000001f)));
    let _e781 = uv_4;
    let _e782 = uv_4;
    let _e786 = back;
    let _e787 = back;
    edge_1 = min(min(_e781, (vec2(1f) - _e782)), min(_e786, (vec2(1f) - _e787)));
    let _e792 = fade;
    let _e794 = edge_1[0u];
    let _e796 = edge_1[1u];
    confidence = (_e792 * smoothstep(0f, 0.06f, min(_e794, _e796)));
    let _e800 = hi_2;
    let _e801 = reach_1;
    let _e805 = confidence;
    confidence = (_e805 * (1f - smoothstep(0.75f, 1f, (_e800 / _e801))));
    let _e807 = c_6;
    let _e808 = max(_e807, vec3<f32>(0f, 0f, 0f));
    let _e809 = confidence;
    let _e811 = settings[0u];
    return vec4<f32>(_e808.x, _e808.y, _e808.z, (_e809 * _e811));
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

    let _e353 = unnamed_1.localLights[0i][1u];
    intensity = _e353;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e354 = (*n_8);
    param_52 = _e354;
    let _e355 = (*v_5);
    param_53 = _e355;
    let _e356 = (*roughness_4);
    param_54 = _e356;
    let _e357 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_52), (&param_53), (&param_54));
    traced = _e357;
    let _e358 = screenOcclusion_u0028_();
    let _e359 = (*ao_1);
    (*ao_1) = (_e359 * _e358);
    let _e361 = (*n_8);
    param_55 = _e361;
    let _e362 = (*v_5);
    param_56 = _e362;
    let _e363 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
    baked = _e363;
    let _e364 = intensity;
    if (_e364 < 0f) {
        let _e366 = baked;
        let _e369 = baked[3u];
        let _e372 = (*base_2);
        let _e374 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e366.xyz, vec3(_e369)) * _e372) * (1f - _e374));
        let _e378 = traced[3u];
        if (_e378 > 0f) {
            let _e380 = (*n_8);
            let _e381 = (*v_5);
            nv = clamp(dot(_e380, _e381), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e384 = (*roughness_4);
            let _e385 = c0_;
            let _e387 = c1_;
            q_1 = ((_e385 * _e384) + _e387);
            let _e390 = q_1[0u];
            let _e392 = q_1[0u];
            let _e394 = nv;
            let _e399 = q_1[0u];
            let _e402 = q_1[1u];
            a004_ = ((min((_e390 * _e392), exp2((-9.28f * _e394))) * _e399) + _e402);
            let _e404 = a004_;
            let _e406 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e404) + _e406.zw);
            let _e409 = traced;
            let _e412 = traced[3u];
            let _e414 = (*base_2);
            let _e415 = (*metallic_1);
            let _e419 = ab[0u];
            let _e422 = ab[1u];
            let _e426 = (*ao_1);
            (*reflection_1) = (((_e409.xyz * _e412) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e414, vec3(_e415)) * _e419) + vec3(_e422))) * _e426);
        }
        let _e428 = ambient;
        let _e429 = (*ao_1);
        let _e431 = (*reflection_1);
        return ((_e428 * _e429) + _e431);
    }
    let _e436 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e436, 1f);
    let _e438 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e438));
    let _e441 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e441).x) / 6f);
    let _e449 = unnamed_1.bakedLight[3i][3u];
    if (_e449 > 0f) {
        let _e454 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e454;
        let _e455 = textureDimensions(environmentMapTexture, 0i);
        let _e458 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e455)) / vec2(_e458));
    }
    let _e461 = (*v_5);
    let _e463 = (*n_8);
    r_2 = reflect(-(_e461), _e463);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e468 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e468);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e470 = i_4;
        if (_e470 < 4i) {
            let _e472 = i_4;
            let _e473 = probes;
            let _e475 = rest;
            if ((_e472 >= _e473) || (_e475 <= 0f)) {
                break;
            }
            let _e478 = i_4;
            param_57 = _e478;
            let _e479 = world_1;
            param_58 = _e479;
            let _e480 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e481 = rest;
            w = min(_e480, _e481);
            let _e483 = w;
            if (_e483 <= 0f) {
                continue;
            }
            let _e485 = w;
            let _e486 = i_4;
            let _e492 = unnamed_1.reflectionData[(5i + (2i * _e486))][3u];
            scale = (_e485 * _e492);
            let _e494 = scale;
            let _e495 = i_4;
            param_59 = _e495;
            let _e496 = world_1;
            param_60 = _e496;
            let _e497 = r_2;
            param_61 = _e497;
            let _e498 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e498;
            let _e499 = pitch_3;
            param_63 = _e499;
            let _e500 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e501 = i_4;
            param_64 = _e500;
            param_65 = f32((_e501 + 1i));
            let _e504 = (*roughness_4);
            param_66 = _e504;
            let _e505 = grid_2;
            param_67 = _e505;
            let _e506 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e508 = prefiltered;
            prefiltered = (_e508 + (_e506 * _e494));
            let _e510 = scale;
            let _e511 = (*n_8);
            param_68 = _e511;
            let _e512 = pitch_3;
            param_69 = _e512;
            let _e513 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e514 = i_4;
            param_70 = _e513;
            param_71 = f32((_e514 + 1i));
            let _e517 = grid_2;
            param_72 = _e517;
            let _e518 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e520 = irradianceOverPi;
            irradianceOverPi = (_e520 + (_e518 * _e510));
            let _e522 = w;
            let _e523 = rest;
            rest = (_e523 - _e522);
            continue;
        } else {
            break;
        }
        continuing {
            let _e525 = i_4;
            i_4 = (_e525 + 1i);
        }
    }
    let _e527 = rest;
    if (_e527 > 0f) {
        let _e529 = rest;
        let _e530 = intensity;
        let _e532 = r_2;
        param_73 = _e532;
        let _e533 = pitch_3;
        param_74 = _e533;
        let _e534 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e534;
        param_76 = 0f;
        let _e535 = (*roughness_4);
        param_77 = _e535;
        let _e536 = grid_2;
        param_78 = _e536;
        let _e537 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e539 = prefiltered;
        prefiltered = (_e539 + (_e537 * (_e529 * _e530)));
        let _e541 = rest;
        let _e542 = intensity;
        let _e544 = (*n_8);
        param_79 = _e544;
        let _e545 = pitch_3;
        param_80 = _e545;
        let _e546 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e546;
        param_82 = 0f;
        let _e547 = grid_2;
        param_83 = _e547;
        let _e548 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e550 = irradianceOverPi;
        irradianceOverPi = (_e550 + (_e548 * (_e541 * _e542)));
    }
    let _e553 = baked[3u];
    if (_e553 > 0f) {
        let _e555 = baked;
        let _e558 = irradianceOverPi;
        dark = min(1f, (dot(_e555.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e558, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e563 = dark;
        let _e565 = baked[3u];
        let _e567 = prefiltered;
        prefiltered = (_e567 * mix(1f, _e563, _e565));
        let _e569 = irradianceOverPi;
        let _e570 = baked;
        let _e573 = baked[3u];
        irradianceOverPi = mix(_e569, _e570.xyz, vec3(_e573));
    }
    let _e576 = prefiltered;
    let _e577 = traced;
    let _e580 = traced[3u];
    prefiltered = mix(_e576, _e577.xyz, vec3(_e580));
    let _e583 = (*n_8);
    let _e584 = (*v_5);
    let _e587 = (*roughness_4);
    param_84 = vec2<f32>(clamp(dot(_e583, _e584), 0f, 1f), _e587);
    let _e589 = pitch_3;
    param_85 = _e589;
    let _e590 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e590;
    let _e591 = lut;
    let _e593 = grid_2;
    let _e595 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e591 + vec2<f32>(0f, 7f)) / _e593), 0f);
    ab_1 = _e595.xy;
    let _e597 = (*base_2);
    let _e598 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e597, vec3(_e598));
    let _e601 = f0_;
    let _e603 = ab_1[0u];
    let _e606 = ab_1[1u];
    f_2 = ((_e601 * _e603) + vec3(_e606));
    let _e609 = (*ao_1);
    let _e610 = prefiltered;
    let _e612 = f_2;
    (*reflection_1) = ((_e610 * _e609) * _e612);
    let _e614 = (*reflection_1);
    let _e615 = (*ao_1);
    let _e616 = irradianceOverPi;
    let _e618 = (*base_2);
    let _e620 = (*metallic_1);
    let _e623 = f_2;
    return (_e614 + ((((_e616 * _e615) * _e618) * (1f - _e620)) * (vec3(1f) - _e623)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e284 = (*index_1);
    let _e286 = (*index_1);
    let _e290 = textureLoad(localLightDataTexture, vec2<i32>((_e284 & 255i), (_e286 >> u32(8i))), 0i);
    return _e290;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;
    var param_89: i32;

    let _e292 = unnamed_1.localLights[0i][0u];
    let _e295 = (*tile_1);
    at_4 = ((4i * i32(_e292)) + (4i * _e295));
    let _e298 = at_4;
    param_86 = _e298;
    let _e299 = lightTexel_u0028_i1_u003b((&param_86));
    let _e300 = at_4;
    param_87 = (_e300 + 1i);
    let _e302 = lightTexel_u0028_i1_u003b((&param_87));
    let _e303 = at_4;
    param_88 = (_e303 + 2i);
    let _e305 = lightTexel_u0028_i1_u003b((&param_88));
    let _e306 = at_4;
    param_89 = (_e306 + 3i);
    let _e308 = lightTexel_u0028_i1_u003b((&param_89));
    return mat4x4<f32>(vec4<f32>(_e299.x, _e299.y, _e299.z, _e299.w), vec4<f32>(_e302.x, _e302.y, _e302.z, _e302.w), vec4<f32>(_e305.x, _e305.y, _e305.z, _e305.w), vec4<f32>(_e308.x, _e308.y, _e308.z, _e308.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_12: i32;
    var param_92: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_93: i32;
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
    var phi_3125_: bool;
    var phi_3136_: bool;

    let _e318 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e318));
    let _e322 = size_4[0u];
    tile_2 = vec2((_e322 / 6f));
    let _e325 = (*setting);
    slot = (i32(_e325) - 1i);
    let _e329 = size_4[1u];
    let _e331 = tile_2[1u];
    rows = i32(((_e329 / _e331) + 0.5f));
    let _e335 = (*distanceToLight);
    let _e338 = tile_2[0u];
    footprint = ((2f * _e335) / _e338);
    let _e340 = (*spot);
    if _e340 {
        let _e341 = (*outerCos);
        let _e342 = (*outerCos);
        let _e347 = (*outerCos);
        let _e351 = footprint;
        footprint = (_e351 * min(1f, (sqrt(max(0f, (1f - (_e341 * _e342)))) / max(0.001f, _e347))));
    }
    let _e353 = surfaceNormal_1;
    param_90 = _e353;
    param_91 = vec3<f32>(0f, 1f, 0f);
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_90), (&param_91));
    normal = _e354;
    let _e355 = normal;
    let _e356 = (*l);
    nl = dot(_e355, _e356);
    let _e358 = nl;
    if (_e358 < 0f) {
        let _e360 = normal;
        normal = -(_e360);
    }
    let _e362 = world_1;
    let _e363 = footprint;
    let _e364 = normal;
    let _e365 = nl;
    let _e366 = nl;
    let _e372 = (*l);
    receiver = (_e362 + (((_e364 * sqrt(max(0f, (1f - (_e365 * _e366))))) + (_e372 * 0.125f)) * _e363));
    let _e377 = (*spot);
    if _e377 {
        local_12 = 0i;
    } else {
        let _e378 = receiver;
        let _e379 = (*position);
        param_92 = (_e378 - _e379);
        let _e381 = pointFace_u0028_vf3_u003b((&param_92));
        local_12 = _e381;
    }
    let _e382 = local_12;
    face_3 = _e382;
    let _e383 = slot;
    let _e384 = rows;
    let _e386 = face_3;
    let _e388 = slot;
    let _e389 = rows;
    cell_1 = vec2<i32>(((_e383 / _e384) + _e386), (_e388 - (i32(floor((f32(_e388) / f32(_e389)))) * _e389)));
    let _e399 = cell_1[1u];
    let _e402 = cell_1[0u];
    param_93 = ((6i * _e399) + _e402);
    let _e404 = localShadowMatrix_u0028_i1_u003b((&param_93));
    let _e405 = receiver;
    clip_3 = (_e404 * vec4<f32>(_e405.x, _e405.y, _e405.z, 1f));
    let _e412 = clip_3[3u];
    if (_e412 <= 0f) {
        return 1f;
    }
    let _e414 = clip_3;
    let _e417 = clip_3[3u];
    p_5 = (_e414.xyz / vec3(_e417));
    let _e421 = p_5[2u];
    let _e422 = (_e421 < 0f);
    phi_3125_ = _e422;
    if !(_e422) {
        let _e425 = p_5[2u];
        phi_3125_ = (_e425 > 1f);
    }
    let _e428 = phi_3125_;
    phi_3136_ = _e428;
    if !(_e428) {
        let _e430 = p_5;
        phi_3136_ = any((abs(_e430.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e436 = phi_3136_;
    if _e436 {
        return 1f;
    }
    let _e437 = p_5;
    uv_5 = ((_e437.xy * 0.5f) + vec2(0.5f));
    let _e443 = uv_5[1u];
    uv_5[1u] = (1f - _e443);
    let _e446 = uv_5;
    let _e447 = tile_2;
    texel_1 = ((_e446 * _e447) - vec2(0.5f));
    let _e451 = texel_1;
    first_1 = (floor(_e451) + vec2(0.5f));
    let _e455 = tile_2;
    let _e456 = cell_1;
    origin_1 = (_e455 * vec2<f32>(_e456));
    let _e459 = origin_1;
    let _e460 = first_1;
    let _e461 = tile_2;
    let _e466 = size_4;
    lo_3 = ((_e459 + clamp(_e460, vec2<f32>(0.5f, 0.5f), (_e461 - vec2(0.5f)))) / _e466);
    let _e468 = origin_1;
    let _e469 = first_1;
    let _e472 = tile_2;
    let _e477 = size_4;
    hi_3 = ((_e468 + clamp((_e469 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e472 - vec2(0.5f)))) / _e477);
    let _e479 = texel_1;
    f_3 = fract(_e479);
    let _e482 = p_5[2u];
    z = (_e482 - 0.0000005f);
    let _e484 = z;
    let _e485 = lo_3;
    let _e486 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e485, 0f);
    a_2 = step(_e484, _e486.x);
    let _e489 = z;
    let _e491 = hi_3[0u];
    let _e493 = lo_3[1u];
    let _e495 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e491, _e493), 0f);
    b = step(_e489, _e495.x);
    let _e498 = z;
    let _e500 = lo_3[0u];
    let _e502 = hi_3[1u];
    let _e504 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e500, _e502), 0f);
    c_7 = step(_e498, _e504.x);
    let _e507 = z;
    let _e508 = hi_3;
    let _e509 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e508, 0f);
    d_6 = step(_e507, _e509.x);
    let _e512 = a_2;
    let _e513 = b;
    let _e515 = f_3[0u];
    let _e517 = c_7;
    let _e518 = d_6;
    let _e520 = f_3[0u];
    let _e523 = f_3[1u];
    let _e525 = (*setting);
    return mix(mix(mix(_e512, _e513, _e515), mix(_e517, _e518, _e520), _e523), 1f, fract(_e525));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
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

    let _e307 = (*v_6);
    let _e308 = (*l_1);
    param_94 = (_e307 + _e308);
    let _e310 = (*n_9);
    param_95 = _e310;
    let _e311 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_94), (&param_95));
    h_3 = _e311;
    let _e312 = (*n_9);
    let _e313 = (*l_1);
    nl_1 = clamp(dot(_e312, _e313), 0f, 1f);
    let _e316 = (*n_9);
    let _e317 = (*v_6);
    nv_1 = clamp(dot(_e316, _e317), 0f, 1f);
    let _e320 = (*n_9);
    let _e321 = h_3;
    nh = clamp(dot(_e320, _e321), 0f, 1f);
    let _e324 = (*v_6);
    let _e325 = h_3;
    vh = clamp(dot(_e324, _e325), 0f, 1f);
    let _e328 = (*roughness_5);
    let _e329 = (*roughness_5);
    alpha = (_e328 * _e329);
    let _e331 = alpha;
    let _e332 = alpha;
    a2_ = (_e331 * _e332);
    let _e334 = nh;
    let _e335 = nh;
    let _e338 = a2_;
    let _e339 = nh;
    let _e341 = nh;
    f_4 = ((1f - (_e334 * _e335)) + ((_e338 * _e339) * _e341));
    let _e344 = a2_;
    let _e345 = f_4;
    let _e347 = f_4;
    distribution = (_e344 / ((3.1415927f * _e345) * _e347));
    let _e350 = nl_1;
    let _e351 = nv_1;
    let _e352 = nv_1;
    let _e354 = a2_;
    let _e357 = a2_;
    let _e361 = nv_1;
    let _e362 = nl_1;
    let _e363 = nl_1;
    let _e365 = a2_;
    let _e368 = a2_;
    smith = ((_e350 * sqrt((((_e351 * _e352) * (1f - _e354)) + _e357))) + (_e361 * sqrt((((_e362 * _e363) * (1f - _e365)) + _e368))));
    let _e373 = smith;
    if (_e373 > 0f) {
        let _e375 = (*highlight);
        let _e376 = distribution;
        let _e378 = smith;
        local_13 = ((_e375 * _e376) * (0.5f / _e378));
    } else {
        local_13 = 0f;
    }
    let _e381 = local_13;
    specular = _e381;
    let _e382 = vh;
    schlick = pow((1f - _e382), 5f);
    let _e385 = (*base_3);
    let _e388 = specular;
    let _e390 = schlick;
    dielectric = mix((_e385 / vec3(3.1415927f)), vec3(_e388), vec3((0.04f + (0.96f * _e390))));
    let _e395 = (*base_3);
    let _e396 = schlick;
    let _e399 = specular;
    metal = (mix(_e395, vec3<f32>(1f, 1f, 1f), vec3(_e396)) * _e399);
    let _e401 = nl_1;
    let _e403 = dielectric;
    let _e404 = metal;
    let _e405 = (*metallic_2);
    return (mix(_e403, _e404, vec3(_e405)) * (3.1415927f * _e401));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_6: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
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
    var phi_1448_: bool;
    var phi_1494_: bool;
    var phi_1626_: bool;
    var phi_1633_: bool;

    let _e316 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e316;
    let _e317 = reach_2;
    let _e319 = (NO_CONTACT_SHADOWS || (_e317 <= 0f));
    phi_1448_ = _e319;
    if !(_e319) {
        let _e321 = (*n_10);
        let _e322 = (*l_2);
        phi_1448_ = (dot(_e321, _e322) <= 0f);
    }
    let _e326 = phi_1448_;
    if _e326 {
        return 1f;
    }
    let _e327 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e327));
    let _e331 = unnamed_1.cameraViewProjection;
    let _e332 = (*p_6);
    origin_2 = (_e331 * vec4<f32>(_e332.x, _e332.y, _e332.z, 1f));
    let _e339 = unnamed_1.cameraViewProjection;
    let _e340 = (*l_2);
    let _e341 = reach_2;
    let _e342 = (_e340 * _e341);
    delta = (_e339 * vec4<f32>(_e342.x, _e342.y, _e342.z, 0f));
    let _e348 = origin_2;
    let _e349 = delta;
    end = (_e348 + _e349);
    let _e352 = origin_2[3u];
    let _e353 = (_e352 <= 0f);
    phi_1494_ = _e353;
    if !(_e353) {
        let _e356 = end[3u];
        phi_1494_ = (_e356 <= 0f);
    }
    let _e359 = phi_1494_;
    if _e359 {
        return 1f;
    }
    let _e360 = origin_2;
    let _e363 = origin_2[3u];
    screen = (_e360.xy / vec2(_e363));
    let _e366 = end;
    let _e369 = end[3u];
    let _e372 = screen;
    let _e374 = size_5;
    pixels = length((((_e366.xy / vec2(_e369)) - _e372) * (_e374 * 0.5f)));
    let _e378 = pixels;
    if (_e378 <= 1f) {
        return 1f;
    }
    let _e380 = pixels;
    weight_1 = smoothstep(1f, 4f, _e380);
    let _e382 = (*dpdx_);
    let _e383 = (*dpdy_);
    plane = cross(_e382, _e383);
    let _e385 = plane;
    let _e386 = plane;
    area = dot(_e385, _e386);
    let _e388 = area;
    if (_e388 > 0.00000000000000000001f) {
        let _e390 = plane;
        let _e391 = area;
        local_14 = (_e390 * inverseSqrt(_e391));
    } else {
        let _e394 = (*n_10);
        local_14 = _e394;
    }
    let _e395 = local_14;
    plane = _e395;
    let _e396 = plane;
    let _e397 = (*l_2);
    if (dot(_e396, _e397) < 0f) {
        let _e400 = plane;
        plane = -(_e400);
    }
    let _e402 = reach_2;
    let _e404 = (*dpdx_);
    let _e406 = (*dpdy_);
    clearance = max((0.01f * _e402), (0.1f * min(length(_e404), length(_e406))));
    let _e411 = origin_2;
    let _e413 = unnamed_1.cameraViewProjection;
    let _e414 = plane;
    let _e415 = reach_2;
    let _e417 = (_e414 * (0.02f * _e415));
    start_1 = (_e411 + (_e413 * vec4<f32>(_e417.x, _e417.y, _e417.z, 0f)));
    k_2 = 1i;
    loop {
        let _e424 = k_2;
        if (_e424 <= 8i) {
            let _e426 = k_2;
            t_2 = (f32(_e426) / 8f);
            let _e429 = start_1;
            let _e430 = delta;
            let _e431 = t_2;
            clip_4 = (_e429 + (_e430 * _e431));
            let _e435 = clip_4[3u];
            if (_e435 <= 0f) {
                break;
            }
            let _e437 = clip_4;
            let _e440 = clip_4[3u];
            ndc_5 = (_e437.xyz / vec3(_e440));
            let _e443 = ndc_5;
            let _e447 = any((abs(_e443.xy) > vec2<f32>(1f, 1f)));
            phi_1626_ = _e447;
            if !(_e447) {
                let _e450 = ndc_5[2u];
                phi_1626_ = (_e450 < 0f);
            }
            let _e453 = phi_1626_;
            phi_1633_ = _e453;
            if !(_e453) {
                let _e456 = ndc_5[2u];
                phi_1633_ = (_e456 > 1f);
            }
            let _e459 = phi_1633_;
            if _e459 {
                break;
            }
            let _e460 = ndc_5;
            let _e465 = size_5;
            let _e467 = size_5;
            let _e474 = size_5;
            uv_6 = ((floor(clamp((((_e460.xy * 0.5f) + vec2(0.5f)) * _e465), vec2<f32>(0f, 0f), (_e467 - vec2(1f)))) + vec2(0.5f)) / _e474);
            let _e476 = uv_6;
            center_1 = ((_e476 * 2f) - vec2(1f));
            let _e481 = uv_6[1u];
            uv_6[1u] = (1f - _e481);
            let _e484 = uv_6;
            let _e485 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e484, 0f);
            d_7 = _e485.x;
            let _e487 = d_7;
            let _e489 = ndc_5[2u];
            if (_e487 >= _e489) {
                continue;
            }
            let _e491 = uv_6;
            let _e492 = size_5;
            let _e494 = gl_FragCoord_1;
            offset = ((_e491 * _e492) - _e494.xy);
            let _e498 = gl_FragCoord_1[2u];
            let _e499 = (*depthSlope);
            let _e500 = offset;
            expected = (_e498 + dot(_e499, _e500));
            let _e503 = d_7;
            let _e504 = expected;
            let _e508 = offset[0u];
            let _e512 = offset[1u];
            if (abs((_e503 - _e504)) <= (0.0000004f * ((1f + abs(_e508)) + abs(_e512)))) {
                continue;
            }
            let _e518 = unnamed_1.cameraInverse;
            let _e519 = center_1;
            let _e520 = d_7;
            hit_2 = (_e518 * vec4<f32>(_e519.x, _e519.y, _e520, 1f));
            let _e526 = hit_2[3u];
            let _e527 = hit_2;
            let _e530 = (_e527.xyz / vec3(_e526));
            hit_2[0u] = _e530.x;
            hit_2[1u] = _e530.y;
            hit_2[2u] = _e530.z;
            let _e537 = hit_2;
            let _e539 = (*p_6);
            let _e541 = plane;
            let _e543 = clearance;
            if (dot((_e537.xyz - _e539), _e541) <= _e543) {
                continue;
            }
            let _e545 = (*p_6);
            let _e546 = plane;
            let _e548 = (*l_2);
            let _e549 = t_2;
            let _e552 = reach_2;
            q_2 = (_e545 + (((_e546 * 0.02f) + (_e548 * _e549)) * _e552));
            let _e556 = unnamed.camera;
            let _e558 = q_2;
            let _e561 = unnamed.camera;
            let _e563 = hit_2;
            gap_2 = (distance(_e556.xyz, _e558) - distance(_e561.xyz, _e563.xyz));
            let _e567 = gap_2;
            let _e568 = reach_2;
            let _e571 = gap_2;
            let _e572 = reach_2;
            if ((_e567 > (0.01f * _e568)) && (_e571 < _e572)) {
                let _e575 = k_2;
                let _e579 = weight_1;
                return mix(1f, (f32((_e575 - 1i)) / 8f), _e579);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e581 = k_2;
            k_2 = (_e581 + 1i);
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

    let _e343 = (*i_5);
    let _e346 = unnamed_1.cascadeTexels[_e343];
    texel_2 = _e346;
    let _e349 = unnamed_1.cascadeView[3u];
    count_2 = _e349;
    let _e350 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e350).y);
    let _e356 = unnamed_1.cascadeSettings[1u];
    let _e357 = texel_2;
    let _e358 = size_6;
    let _e361 = size_6;
    radius = max((_e356 / (_e357 * _e358)), (1.5f / _e361));
    let _e364 = (*i_5);
    let _e367 = unnamed_1.cascadeMatrices[_e364];
    m = _e367;
    let _e368 = m;
    let _e369 = (*p_7);
    let _e370 = (*n_11);
    let _e371 = texel_2;
    let _e374 = (_e369 + (_e370 * (1.4f * _e371)));
    c_8 = (_e368 * vec4<f32>(_e374.x, _e374.y, _e374.z, 1f));
    let _e380 = m;
    let _e381 = (*dpdx_1);
    ex = (_e380 * vec4<f32>(_e381.x, _e381.y, _e381.z, 0f)).xyz;
    let _e388 = m;
    let _e389 = (*dpdy_1);
    ey = (_e388 * vec4<f32>(_e389.x, _e389.y, _e389.z, 0f)).xyz;
    let _e396 = ex;
    ux = (_e396.xy * 0.5f);
    let _e399 = ey;
    uy = (_e399.xy * 0.5f);
    let _e402 = c_8;
    uv_7 = ((_e402.xy * 0.5f) + vec2(0.5f));
    let _e408 = uv_7[1u];
    uv_7[1u] = (1f - _e408);
    let _e412 = ux[1u];
    ux[1u] = -(_e412);
    let _e416 = uy[1u];
    uy[1u] = -(_e416);
    let _e420 = ux[0u];
    let _e422 = uy[1u];
    let _e425 = ux[1u];
    let _e427 = uy[0u];
    det = ((_e420 * _e422) - (_e425 * _e427));
    let _e430 = det;
    if (abs(_e430) > 0.00000000000001f) {
        let _e434 = ex[2u];
        let _e436 = uy[1u];
        let _e439 = ey[2u];
        let _e441 = ux[1u];
        let _e445 = ey[2u];
        let _e447 = ux[0u];
        let _e450 = ex[2u];
        let _e452 = uy[0u];
        let _e456 = det;
        local_15 = (vec2<f32>(((_e434 * _e436) - (_e439 * _e441)), ((_e445 * _e447) - (_e450 * _e452))) / vec2(_e456));
    } else {
        local_15 = vec2<f32>(0f, 0f);
    }
    let _e459 = local_15;
    slope = _e459;
    let _e460 = radius;
    let _e462 = texel_2;
    let _e464 = size_6;
    let _e466 = (*i_5);
    let _e469 = unnamed_1.cascadeDepths[_e466];
    limit_2 = ((((4f * _e460) * _e462) * _e464) / _e469);
    let _e472 = c_8[2u];
    let _e473 = texel_2;
    let _e475 = (*i_5);
    let _e478 = unnamed_1.cascadeDepths[_e475];
    let _e481 = slope;
    let _e483 = size_6;
    let _e485 = limit_2;
    z_1 = ((_e472 - ((0.6f * _e473) / _e478)) - min((length(_e481) / _e483), _e485));
    let _e488 = size_6;
    lo_4 = vec2((0.5f / _e488));
    let _e491 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e491);
    v_7 = 0f;
    let _e493 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e493);
    let _e495 = uv_7;
    let _e496 = offset_1;
    let _e498 = lo_4;
    let _e499 = hi_4;
    q_3 = clamp((_e495 + _e496), _e498, _e499);
    let _e501 = z_1;
    let _e502 = slope;
    let _e503 = offset_1;
    let _e505 = limit_2;
    let _e507 = limit_2;
    plane_1 = (_e501 + clamp(dot(_e502, _e503), -(_e505), _e507));
    let _e510 = plane_1;
    let _e511 = (*i_5);
    let _e514 = q_3[0u];
    let _e516 = count_2;
    let _e519 = q_3[1u];
    let _e521 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e511) + _e514) / _e516), _e519), 0f);
    let _e524 = v_7;
    v_7 = (_e524 + step(_e510, _e521.x));
    let _e526 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e526);
    let _e528 = uv_7;
    let _e529 = offset_2;
    let _e531 = lo_4;
    let _e532 = hi_4;
    q_4 = clamp((_e528 + _e529), _e531, _e532);
    let _e534 = z_1;
    let _e535 = slope;
    let _e536 = offset_2;
    let _e538 = limit_2;
    let _e540 = limit_2;
    plane_2 = (_e534 + clamp(dot(_e535, _e536), -(_e538), _e540));
    let _e543 = plane_2;
    let _e544 = (*i_5);
    let _e547 = q_4[0u];
    let _e549 = count_2;
    let _e552 = q_4[1u];
    let _e554 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e544) + _e547) / _e549), _e552), 0f);
    let _e557 = v_7;
    v_7 = (_e557 + step(_e543, _e554.x));
    let _e559 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e559);
    let _e561 = uv_7;
    let _e562 = offset_3;
    let _e564 = lo_4;
    let _e565 = hi_4;
    q_5 = clamp((_e561 + _e562), _e564, _e565);
    let _e567 = z_1;
    let _e568 = slope;
    let _e569 = offset_3;
    let _e571 = limit_2;
    let _e573 = limit_2;
    plane_3 = (_e567 + clamp(dot(_e568, _e569), -(_e571), _e573));
    let _e576 = plane_3;
    let _e577 = (*i_5);
    let _e580 = q_5[0u];
    let _e582 = count_2;
    let _e585 = q_5[1u];
    let _e587 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e577) + _e580) / _e582), _e585), 0f);
    let _e590 = v_7;
    v_7 = (_e590 + step(_e576, _e587.x));
    let _e592 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e592);
    let _e594 = uv_7;
    let _e595 = offset_4;
    let _e597 = lo_4;
    let _e598 = hi_4;
    q_6 = clamp((_e594 + _e595), _e597, _e598);
    let _e600 = z_1;
    let _e601 = slope;
    let _e602 = offset_4;
    let _e604 = limit_2;
    let _e606 = limit_2;
    plane_4 = (_e600 + clamp(dot(_e601, _e602), -(_e604), _e606));
    let _e609 = plane_4;
    let _e610 = (*i_5);
    let _e613 = q_6[0u];
    let _e615 = count_2;
    let _e618 = q_6[1u];
    let _e620 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e610) + _e613) / _e615), _e618), 0f);
    let _e623 = v_7;
    v_7 = (_e623 + step(_e609, _e620.x));
    let _e625 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e625);
    let _e627 = uv_7;
    let _e628 = offset_5;
    let _e630 = lo_4;
    let _e631 = hi_4;
    q_7 = clamp((_e627 + _e628), _e630, _e631);
    let _e633 = z_1;
    let _e634 = slope;
    let _e635 = offset_5;
    let _e637 = limit_2;
    let _e639 = limit_2;
    plane_5 = (_e633 + clamp(dot(_e634, _e635), -(_e637), _e639));
    let _e642 = plane_5;
    let _e643 = (*i_5);
    let _e646 = q_7[0u];
    let _e648 = count_2;
    let _e651 = q_7[1u];
    let _e653 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e643) + _e646) / _e648), _e651), 0f);
    let _e656 = v_7;
    v_7 = (_e656 + step(_e642, _e653.x));
    let _e658 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e658);
    let _e660 = uv_7;
    let _e661 = offset_6;
    let _e663 = lo_4;
    let _e664 = hi_4;
    q_8 = clamp((_e660 + _e661), _e663, _e664);
    let _e666 = z_1;
    let _e667 = slope;
    let _e668 = offset_6;
    let _e670 = limit_2;
    let _e672 = limit_2;
    plane_6 = (_e666 + clamp(dot(_e667, _e668), -(_e670), _e672));
    let _e675 = plane_6;
    let _e676 = (*i_5);
    let _e679 = q_8[0u];
    let _e681 = count_2;
    let _e684 = q_8[1u];
    let _e686 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e676) + _e679) / _e681), _e684), 0f);
    let _e689 = v_7;
    v_7 = (_e689 + step(_e675, _e686.x));
    let _e691 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e691);
    let _e693 = uv_7;
    let _e694 = offset_7;
    let _e696 = lo_4;
    let _e697 = hi_4;
    q_9 = clamp((_e693 + _e694), _e696, _e697);
    let _e699 = z_1;
    let _e700 = slope;
    let _e701 = offset_7;
    let _e703 = limit_2;
    let _e705 = limit_2;
    plane_7 = (_e699 + clamp(dot(_e700, _e701), -(_e703), _e705));
    let _e708 = plane_7;
    let _e709 = (*i_5);
    let _e712 = q_9[0u];
    let _e714 = count_2;
    let _e717 = q_9[1u];
    let _e719 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e709) + _e712) / _e714), _e717), 0f);
    let _e722 = v_7;
    v_7 = (_e722 + step(_e708, _e719.x));
    let _e724 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e724);
    let _e726 = uv_7;
    let _e727 = offset_8;
    let _e729 = lo_4;
    let _e730 = hi_4;
    q_10 = clamp((_e726 + _e727), _e729, _e730);
    let _e732 = z_1;
    let _e733 = slope;
    let _e734 = offset_8;
    let _e736 = limit_2;
    let _e738 = limit_2;
    plane_8 = (_e732 + clamp(dot(_e733, _e734), -(_e736), _e738));
    let _e741 = plane_8;
    let _e742 = (*i_5);
    let _e745 = q_10[0u];
    let _e747 = count_2;
    let _e750 = q_10[1u];
    let _e752 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e742) + _e745) / _e747), _e750), 0f);
    let _e755 = v_7;
    v_7 = (_e755 + step(_e741, _e752.x));
    let _e757 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e757);
    let _e759 = uv_7;
    let _e760 = offset_9;
    let _e762 = lo_4;
    let _e763 = hi_4;
    q_11 = clamp((_e759 + _e760), _e762, _e763);
    let _e765 = z_1;
    let _e766 = slope;
    let _e767 = offset_9;
    let _e769 = limit_2;
    let _e771 = limit_2;
    plane_9 = (_e765 + clamp(dot(_e766, _e767), -(_e769), _e771));
    let _e774 = plane_9;
    let _e775 = (*i_5);
    let _e778 = q_11[0u];
    let _e780 = count_2;
    let _e783 = q_11[1u];
    let _e785 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e775) + _e778) / _e780), _e783), 0f);
    let _e788 = v_7;
    v_7 = (_e788 + step(_e774, _e785.x));
    let _e790 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e790);
    let _e792 = uv_7;
    let _e793 = offset_10;
    let _e795 = lo_4;
    let _e796 = hi_4;
    q_12 = clamp((_e792 + _e793), _e795, _e796);
    let _e798 = z_1;
    let _e799 = slope;
    let _e800 = offset_10;
    let _e802 = limit_2;
    let _e804 = limit_2;
    plane_10 = (_e798 + clamp(dot(_e799, _e800), -(_e802), _e804));
    let _e807 = plane_10;
    let _e808 = (*i_5);
    let _e811 = q_12[0u];
    let _e813 = count_2;
    let _e816 = q_12[1u];
    let _e818 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e808) + _e811) / _e813), _e816), 0f);
    let _e821 = v_7;
    v_7 = (_e821 + step(_e807, _e818.x));
    let _e823 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e823);
    let _e825 = uv_7;
    let _e826 = offset_11;
    let _e828 = lo_4;
    let _e829 = hi_4;
    q_13 = clamp((_e825 + _e826), _e828, _e829);
    let _e831 = z_1;
    let _e832 = slope;
    let _e833 = offset_11;
    let _e835 = limit_2;
    let _e837 = limit_2;
    plane_11 = (_e831 + clamp(dot(_e832, _e833), -(_e835), _e837));
    let _e840 = plane_11;
    let _e841 = (*i_5);
    let _e844 = q_13[0u];
    let _e846 = count_2;
    let _e849 = q_13[1u];
    let _e851 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e841) + _e844) / _e846), _e849), 0f);
    let _e854 = v_7;
    v_7 = (_e854 + step(_e840, _e851.x));
    let _e856 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e856);
    let _e858 = uv_7;
    let _e859 = offset_12;
    let _e861 = lo_4;
    let _e862 = hi_4;
    q_14 = clamp((_e858 + _e859), _e861, _e862);
    let _e864 = z_1;
    let _e865 = slope;
    let _e866 = offset_12;
    let _e868 = limit_2;
    let _e870 = limit_2;
    plane_12 = (_e864 + clamp(dot(_e865, _e866), -(_e868), _e870));
    let _e873 = plane_12;
    let _e874 = (*i_5);
    let _e877 = q_14[0u];
    let _e879 = count_2;
    let _e882 = q_14[1u];
    let _e884 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e874) + _e877) / _e879), _e882), 0f);
    let _e887 = v_7;
    v_7 = (_e887 + step(_e873, _e884.x));
    let _e889 = v_7;
    return (_e889 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_8: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_8: f32;
    var param_96: i32;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_16: f32;
    var local_17: f32;
    var param_101: i32;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;

    let _e307 = (*p_8);
    let _e309 = unnamed.camera;
    let _e313 = unnamed_1.cascadeView;
    depth = dot((_e307 - _e309.xyz), _e313.xyz);
    let _e318 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e318);
    let _e322 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e322;
    i_6 = 0i;
    loop {
        let _e323 = i_6;
        if (_e323 < 4i) {
            let _e325 = i_6;
            let _e326 = count_3;
            if (_e325 >= _e326) {
                break;
            }
            let _e328 = i_6;
            let _e331 = unnamed_1.cascadeSplits[_e328];
            split = _e331;
            let _e332 = depth;
            let _e333 = split;
            if (_e332 <= _e333) {
                let _e335 = i_6;
                param_96 = _e335;
                let _e336 = (*p_8);
                param_97 = _e336;
                let _e337 = (*n_12);
                param_98 = _e337;
                let _e338 = (*dpdx_2);
                param_99 = _e338;
                let _e339 = (*dpdy_2);
                param_100 = _e339;
                let _e340 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100));
                v_8 = _e340;
                let _e341 = split;
                let _e342 = previous_1;
                let _e346 = unnamed_1.cascadeSettings[0u];
                band = ((_e341 - _e342) * _e346);
                let _e348 = band;
                if (_e348 > 0f) {
                    let _e350 = split;
                    let _e351 = band;
                    let _e353 = split;
                    let _e354 = depth;
                    local_16 = smoothstep((_e350 - _e351), _e353, _e354);
                } else {
                    local_16 = 0f;
                }
                let _e356 = local_16;
                f_5 = _e356;
                let _e357 = f_5;
                if (_e357 > 0f) {
                    let _e359 = v_8;
                    let _e360 = i_6;
                    let _e362 = count_3;
                    if ((_e360 + 1i) < _e362) {
                        let _e364 = i_6;
                        param_101 = (_e364 + 1i);
                        let _e366 = (*p_8);
                        param_102 = _e366;
                        let _e367 = (*n_12);
                        param_103 = _e367;
                        let _e368 = (*dpdx_2);
                        param_104 = _e368;
                        let _e369 = (*dpdy_2);
                        param_105 = _e369;
                        let _e370 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105));
                        local_17 = _e370;
                    } else {
                        local_17 = 1f;
                    }
                    let _e371 = local_17;
                    let _e372 = f_5;
                    v_8 = mix(_e359, _e371, _e372);
                }
                let _e374 = v_8;
                return _e374;
            }
            let _e375 = split;
            previous_1 = _e375;
            continue;
        } else {
            break;
        }
        continuing {
            let _e376 = i_6;
            i_6 = (_e376 + 1i);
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
    var phi_512_: bool;
    var phi_519_: bool;

    let _e291 = (*p_9);
    let _e293 = (*p_9);
    edge_2 = min(_e291.xy, (vec2(1f) - _e293.xy));
    let _e299 = edge_2[0u];
    let _e301 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e299, _e301));
    let _e304 = fade_1;
    let _e305 = (_e304 == 0f);
    phi_512_ = _e305;
    if !(_e305) {
        let _e308 = (*p_9)[2u];
        phi_512_ = (_e308 < 0f);
    }
    let _e311 = phi_512_;
    phi_519_ = _e311;
    if !(_e311) {
        let _e314 = (*p_9)[2u];
        phi_519_ = (_e314 > 1f);
    }
    let _e317 = phi_519_;
    if _e317 {
        return 1f;
    }
    let _e318 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e318)));
    let _e324 = (*p_9)[2u];
    z_2 = (_e324 - 0.00024f);
    let _e326 = z_2;
    let _e327 = (*p_9);
    let _e329 = textureSample(shadowMapTexture, shadowMapSampler, _e327.xy);
    v_9 = step(_e326, _e329.x);
    let _e332 = d_8;
    a_3 = (_e332 * vec2<f32>(0.53f, 1.23f));
    let _e334 = d_8;
    b_1 = (_e334 * vec2<f32>(1.23f, -0.53f));
    let _e336 = z_2;
    let _e337 = (*p_9);
    let _e339 = a_3;
    let _e341 = textureSample(shadowMapTexture, shadowMapSampler, (_e337.xy + _e339));
    let _e344 = z_2;
    let _e345 = (*p_9);
    let _e347 = a_3;
    let _e349 = textureSample(shadowMapTexture, shadowMapSampler, (_e345.xy - _e347));
    let _e353 = v_9;
    v_9 = (_e353 + (step(_e336, _e341.x) + step(_e344, _e349.x)));
    let _e355 = z_2;
    let _e356 = (*p_9);
    let _e358 = b_1;
    let _e360 = textureSample(shadowMapTexture, shadowMapSampler, (_e356.xy + _e358));
    let _e363 = z_2;
    let _e364 = (*p_9);
    let _e366 = b_1;
    let _e368 = textureSample(shadowMapTexture, shadowMapSampler, (_e364.xy - _e366));
    let _e372 = v_9;
    v_9 = (_e372 + (step(_e355, _e360.x) + step(_e363, _e368.x)));
    let _e374 = v_9;
    let _e376 = fade_1;
    return mix(1f, (_e374 * 0.2f), _e376);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e285 = (*p_10);
    a_4 = fract((_e285.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e289 = a_4;
    let _e290 = a_4;
    let _e295 = a_4;
    a_4 = (_e295 + vec3(dot(_e289, (_e290.yzx + vec3(33.33f)))));
    let _e299 = a_4[0u];
    let _e301 = a_4[1u];
    let _e304 = a_4[2u];
    return fract(((_e299 + _e301) * _e304));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_6: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;
    var param_109: vec2<f32>;

    let _e290 = (*p_11);
    q_15 = floor(_e290);
    let _e292 = (*p_11);
    f_6 = fract(_e292);
    let _e294 = f_6;
    let _e295 = f_6;
    let _e297 = f_6;
    f_6 = ((_e294 * _e295) * (vec2(3f) - (_e297 * 2f)));
    let _e302 = q_15;
    param_106 = _e302;
    let _e303 = hash21_u0028_vf2_u003b((&param_106));
    let _e304 = q_15;
    param_107 = (_e304 + vec2<f32>(1f, 0f));
    let _e306 = hash21_u0028_vf2_u003b((&param_107));
    let _e308 = f_6[0u];
    let _e310 = q_15;
    param_108 = (_e310 + vec2<f32>(0f, 1f));
    let _e312 = hash21_u0028_vf2_u003b((&param_108));
    let _e313 = q_15;
    param_109 = (_e313 + vec2<f32>(1f, 1f));
    let _e315 = hash21_u0028_vf2_u003b((&param_109));
    let _e317 = f_6[0u];
    let _e320 = f_6[1u];
    return mix(mix(_e303, _e306, _e308), mix(_e312, _e315, _e317), _e320);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_13: f32;
    var param_110: vec2<f32>;
    var param_111: vec2<f32>;
    var param_112: vec2<f32>;

    let _e292 = (*xz);
    let _e293 = (*motion);
    let _e295 = (*time);
    let _e299 = (*motion)[2u];
    p_12 = ((_e292 - (_e293.xy * _e295)) / vec2(_e299));
    let _e302 = p_12;
    param_110 = _e302;
    let _e303 = noise2_u0028_vf2_u003b((&param_110));
    let _e305 = p_12;
    param_111 = ((_e305 * 2.03f) + vec2(7.1f));
    let _e309 = noise2_u0028_vf2_u003b((&param_111));
    let _e312 = p_12;
    param_112 = ((_e312 * 4.11f) + vec2(2.3f));
    let _e316 = noise2_u0028_vf2_u003b((&param_112));
    n_13 = (((0.5f * _e303) + (0.3f * _e309)) + (0.2f * _e316));
    let _e320 = (*layer_4)[2u];
    let _e324 = (*layer_4)[2u];
    let _e327 = n_13;
    return smoothstep(((1f - _e320) - 0.12f), ((1f - _e324) + 0.12f), _e327);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_113: vec2<f32>;
    var param_114: f32;
    var param_115: vec4<f32>;
    var param_116: vec4<f32>;
    var phi_1932_: bool;
    var phi_1939_: bool;
    var phi_1946_: bool;

    phi_1932_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e296 = (*layer_5)[1u];
        phi_1932_ = (_e296 <= 0f);
    }
    let _e299 = phi_1932_;
    phi_1939_ = _e299;
    if !(_e299) {
        let _e302 = (*motion_1)[3u];
        phi_1939_ = (_e302 <= 0f);
    }
    let _e305 = phi_1939_;
    phi_1946_ = _e305;
    if !(_e305) {
        let _e308 = (*l_3)[1u];
        phi_1946_ = (_e308 <= 0.01f);
    }
    let _e311 = phi_1946_;
    if _e311 {
        return 1f;
    }
    let _e313 = (*layer_5)[0u];
    let _e315 = (*layer_5)[1u];
    let _e319 = (*p_13)[1u];
    let _e322 = (*l_3)[1u];
    t_3 = (((_e313 + (0.5f * _e315)) - _e319) / _e322);
    let _e324 = t_3;
    if (_e324 <= 0f) {
        return 1f;
    }
    let _e326 = (*p_13);
    let _e328 = (*l_3);
    let _e330 = t_3;
    param_113 = (_e326.xz + (_e328.xz * _e330));
    let _e333 = (*time_1);
    param_114 = _e333;
    let _e334 = (*layer_5);
    param_115 = _e334;
    let _e335 = (*motion_1);
    param_116 = _e335;
    let _e336 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_113), (&param_114), (&param_115), (&param_116));
    let _e338 = (*layer_5)[3u];
    let _e341 = (*layer_5)[1u];
    let _e345 = (*l_3)[1u];
    depth_1 = ((((_e336 * _e338) * _e341) * 0.6f) / _e345);
    let _e347 = depth_1;
    let _e351 = (*motion_1)[3u];
    return mix(1f, exp(-(_e347)), _e351);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_14: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_4: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
    var clouds: f32;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var param_122: vec4<f32>;
    var param_123: vec4<f32>;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var b_2: vec3<f32>;
    var local_18: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var mapped: f32;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var local_19: f32;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec2<f32>;
    var phi_2052_: bool;

    let _e318 = unnamed.sun;
    param_117 = _e318.xyz;
    param_118 = vec3<f32>(0f, 0f, 0f);
    let _e320 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_117), (&param_118));
    l_4 = _e320;
    let _e321 = world_1;
    param_119 = _e321;
    let _e322 = l_4;
    param_120 = _e322;
    let _e325 = unnamed.camera[3u];
    param_121 = _e325;
    let _e327 = unnamed_1.cloudLayer;
    param_122 = _e327;
    let _e329 = unnamed_1.cloudMotion;
    param_123 = _e329;
    let _e330 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_119), (&param_120), (&param_121), (&param_122), (&param_123));
    clouds = _e330;
    phi_2052_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e334 = unnamed_1.cascadeView[3u];
        phi_2052_ = (_e334 < 0.5f);
    }
    let _e337 = phi_2052_;
    if _e337 {
        let _e338 = (*through);
        if (_e338 > 0f) {
            let _e340 = shadowCoord_1;
            let _e342 = unnamed.drawLightProjection;
            let _e343 = l_4;
            let _e344 = (*through);
            let _e345 = (_e343 * _e344);
            param_124 = (_e340 + ((_e342 * vec4<f32>(_e345.x, _e345.y, _e345.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e354 = visibility_u0028_vf3_u003b((&param_124));
            let _e355 = clouds;
            return (_e354 * _e355);
        }
        let _e357 = shadowCoord_1;
        param_125 = _e357;
        let _e358 = visibility_u0028_vf3_u003b((&param_125));
        let _e359 = clouds;
        return (_e358 * _e359);
    }
    let _e361 = (*n_14);
    let _e362 = l_4;
    if (dot(_e361, _e362) < 0f) {
        let _e365 = (*n_14);
        local_18 = -(_e365);
    } else {
        let _e367 = (*n_14);
        local_18 = _e367;
    }
    let _e368 = local_18;
    b_2 = _e368;
    let _e369 = (*through);
    if (_e369 > 0f) {
        let _e371 = world_1;
        let _e372 = l_4;
        let _e373 = (*through);
        param_126 = (_e371 + (_e372 * _e373));
        let _e376 = b_2;
        param_127 = _e376;
        let _e377 = (*dpdx_3);
        param_128 = _e377;
        let _e378 = (*dpdy_3);
        param_129 = _e378;
        let _e379 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_126), (&param_127), (&param_128), (&param_129));
        let _e380 = clouds;
        return (_e379 * _e380);
    }
    let _e382 = world_1;
    param_130 = _e382;
    let _e383 = b_2;
    param_131 = _e383;
    let _e384 = (*dpdx_3);
    param_132 = _e384;
    let _e385 = (*dpdy_3);
    param_133 = _e385;
    let _e386 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_130), (&param_131), (&param_132), (&param_133));
    mapped = _e386;
    let _e387 = mapped;
    if (_e387 > 0f) {
        let _e389 = mapped;
        let _e390 = world_1;
        param_134 = _e390;
        let _e391 = b_2;
        param_135 = _e391;
        let _e392 = l_4;
        param_136 = _e392;
        let _e393 = (*dpdx_3);
        param_137 = _e393;
        let _e394 = (*dpdy_3);
        param_138 = _e394;
        let _e395 = (*depthSlope_1);
        param_139 = _e395;
        let _e396 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_134), (&param_135), (&param_136), (&param_137), (&param_138), (&param_139));
        let _e398 = clouds;
        local_19 = ((_e389 * _e396) * _e398);
    } else {
        local_19 = 0f;
    }
    let _e400 = local_19;
    return _e400;
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_140: vec2<f32>;
    var center_2: vec2<f32>;
    var param_141: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_20: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e299 = layer_6;
        if (_e299 < 2i) {
            let _e301 = (*xz_1);
            let _e303 = layer_6;
            let _e306 = layer_6;
            p_14 = ((_e301 * 3.1f) + vec2<f32>((f32(_e303) * 17.3f), (f32(_e306) * 7.9f)));
            let _e311 = p_14;
            cell_2 = floor(_e311);
            let _e313 = cell_2;
            let _e314 = layer_6;
            param_140 = (_e313 + vec2((f32(_e314) * 31f)));
            let _e319 = hash21_u0028_vf2_u003b((&param_140));
            seed = _e319;
            let _e320 = cell_2;
            let _e323 = seed;
            let _e324 = cell_2;
            param_141 = (_e324 + vec2(5.7f));
            let _e327 = hash21_u0028_vf2_u003b((&param_141));
            center_2 = ((_e320 + vec2(0.25f)) + (vec2<f32>(_e323, _e327) * 0.5f));
            let _e331 = (*time_2);
            let _e333 = seed;
            age = fract(((_e331 * 1.1f) + (_e333 * 7.3f)));
            let _e337 = p_14;
            let _e338 = center_2;
            d_9 = (_e337 - _e338);
            let _e340 = d_9;
            r_3 = length(_e340);
            let _e342 = r_3;
            let _e343 = age;
            ring = (_e342 - (_e343 * 0.45f));
            let _e346 = ring;
            let _e349 = ring;
            let _e351 = ring;
            let _e356 = age;
            wave = ((sin((_e346 * 42f)) * exp(((-(_e349) * _e351) * 160f))) * (1f - _e356));
            let _e359 = r_3;
            if (_e359 > 0.0001f) {
                let _e361 = d_9;
                let _e362 = r_3;
                let _e365 = wave;
                local_20 = ((_e361 / vec2(_e362)) * _e365);
            } else {
                local_20 = vec2<f32>(0f, 0f);
            }
            let _e367 = local_20;
            let _e368 = slope_1;
            slope_1 = (_e368 + _e367);
            continue;
        } else {
            break;
        }
        continuing {
            let _e370 = layer_6;
            layer_6 = (_e370 + 1i);
        }
    }
    let _e372 = slope_1;
    return (_e372 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_142: vec3<f32>;
    var cover_2: f32;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: i32;
    var wet: f32;
    var snow: f32;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_149: vec2<f32>;
    var param_150: vec2<f32>;
    var param_151: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_21: vec2<f32>;
    var param_152: vec2<f32>;
    var param_153: f32;
    var level: f32;
    var lying: f32;
    var param_154: vec2<f32>;

    let _e317 = world_1;
    param_142 = _e317;
    let _e318 = shelterCover_u0028_vf3_u003b((&param_142));
    boxes = _e318;
    let _e319 = boxes;
    let _e320 = world_1;
    param_143 = _e320;
    let _e321 = (*geometric);
    param_144 = _e321;
    param_145 = 0i;
    let _e322 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_143), (&param_144), (&param_145));
    cover_2 = max(_e319, _e322);
    let _e327 = unnamed_1.weatherData[0i][0u];
    let _e331 = unnamed_1.weatherData[1i][0u];
    let _e332 = cover_2;
    wet = mix(_e327, _e331, _e332);
    snow = 0f;
    let _e337 = unnamed_1.weatherData[0i][2u];
    let _e341 = unnamed_1.weatherData[1i][1u];
    if ((_e337 + _e341) > 0f) {
        let _e347 = unnamed_1.weatherData[0i][2u];
        let _e351 = unnamed_1.weatherData[1i][1u];
        let _e352 = boxes;
        let _e353 = world_1;
        param_146 = _e353;
        let _e354 = (*geometric);
        param_147 = _e354;
        param_148 = 1i;
        let _e355 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_146), (&param_147), (&param_148));
        snow = mix(_e347, _e351, max(_e352, _e355));
    }
    let _e361 = unnamed_1.weatherData[0i][1u];
    let _e362 = cover_2;
    puddles = (_e361 * (1f - _e362));
    let _e368 = unnamed_1.weatherData[20i][3u];
    let _e369 = cover_2;
    rings = (_e368 * (1f - _e369));
    let _e373 = (*geometric)[1u];
    up = clamp(_e373, 0f, 1f);
    let _e375 = world_1;
    let _e380 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e375.xz / vec2(max(_e380, 0.001f)));
    let _e384 = xz_2;
    param_149 = _e384;
    let _e385 = noise2_u0028_vf2_u003b((&param_149));
    let _e387 = xz_2;
    param_150 = ((_e387 * 2.7f) + vec2(3.1f));
    let _e391 = noise2_u0028_vf2_u003b((&param_150));
    let _e394 = xz_2;
    param_151 = ((_e394 * 7.3f) + vec2(1.7f));
    let _e398 = noise2_u0028_vf2_u003b((&param_151));
    pattern = (((0.62f * _e385) + (0.26f * _e391)) + (0.12f * _e398));
    let _e401 = wet;
    if (_e401 > 0f) {
        let _e403 = wet;
        let _e404 = up;
        let _e408 = pattern;
        w_1 = ((_e403 * (0.45f + (0.55f * _e404))) * (0.85f + (0.3f * _e408)));
        let _e412 = w_1;
        w_1 = clamp(_e412, 0f, 1f);
        let _e414 = w_1;
        let _e416 = (*metallic_3);
        let _e420 = (*base_4);
        (*base_4) = (_e420 * (1f - ((0.5f * _e414) * (1f - _e416))));
        let _e422 = (*roughness_6);
        let _e423 = (*roughness_6);
        let _e425 = w_1;
        (*roughness_6) = mix(_e422, min(_e423, 0.12f), _e425);
    }
    let _e427 = puddles;
    let _e429 = up;
    if ((_e427 > 0f) && (_e429 > 0.9f)) {
        let _e432 = puddles;
        let _e435 = puddles;
        let _e438 = pattern;
        let _e441 = up;
        water = (smoothstep(((1f - _e432) - 0.04f), ((1f - _e435) + 0.04f), (1f - _e438)) * smoothstep(0.9f, 0.97f, _e441));
        let _e444 = water;
        let _e446 = (*metallic_3);
        let _e450 = (*base_4);
        (*base_4) = (_e450 * (1f - ((0.35f * _e444) * (1f - _e446))));
        let _e452 = (*metallic_3);
        let _e453 = water;
        (*metallic_3) = mix(_e452, 0f, _e453);
        let _e455 = (*roughness_6);
        let _e456 = water;
        (*roughness_6) = mix(_e455, 0.02f, _e456);
        let _e458 = (*ao_2);
        let _e459 = water;
        (*ao_2) = mix(_e458, 1f, _e459);
        let _e461 = rings;
        if (_e461 > 0f) {
            let _e463 = rings;
            let _e464 = world_1;
            param_152 = _e464.xz;
            let _e468 = unnamed.camera[3u];
            param_153 = _e468;
            let _e469 = ripples_u0028_vf2_u003b_f1_u003b((&param_152), (&param_153));
            local_21 = (_e469 * _e463);
        } else {
            local_21 = vec2<f32>(0f, 0f);
        }
        let _e471 = local_21;
        slope_2 = _e471;
        let _e472 = (*n_15);
        let _e474 = slope_2[0u];
        let _e477 = slope_2[1u];
        let _e481 = water;
        (*n_15) = normalize(mix(_e472, normalize(vec3<f32>(-(_e474), 1f, -(_e477))), vec3(_e481)));
    }
    let _e485 = snow;
    if (_e485 > 0f) {
        let _e487 = up;
        level = smoothstep(0.35f, 0.8f, _e487);
        let _e489 = level;
        let _e490 = snow;
        let _e493 = snow;
        let _e496 = pattern;
        let _e499 = world_1;
        param_154 = (_e499.xz * 9.1f);
        let _e502 = noise2_u0028_vf2_u003b((&param_154));
        lying = (_e489 * smoothstep(((1f - _e490) - 0.1f), ((1f - _e493) + 0.1f), ((1f - (0.5f * _e496)) - (0.5f * _e502))));
        let _e507 = lying;
        snowCover = _e507;
        let _e508 = (*base_4);
        let _e509 = lying;
        (*base_4) = mix(_e508, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e509));
        let _e512 = (*metallic_3);
        let _e513 = lying;
        (*metallic_3) = mix(_e512, 0f, _e513);
        let _e515 = (*roughness_6);
        let _e516 = lying;
        (*roughness_6) = mix(_e515, 0.7f, _e516);
        let _e518 = (*ao_2);
        let _e519 = lying;
        (*ao_2) = mix(_e518, 1f, _e519);
        let _e521 = (*n_15);
        let _e522 = (*geometric);
        let _e523 = lying;
        (*n_15) = normalize(mix(_e521, _e522, vec3(_e523)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e283 = gl_FrontFacing_1;
    let _e285 = mapRegion_1[3u];
    return (_e283 == ((i32(_e285) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_22: vec2<f32>;

    let _e286 = mapRegion_1[1u];
    let _e288 = (*bit);
    if ((i32(_e286) & _e288) != 0i) {
        let _e291 = coord_1;
        local_22 = _e291.zw;
    } else {
        let _e293 = coord_1;
        local_22 = _e293.xy;
    }
    let _e295 = local_22;
    return _e295;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e285 = mapRegion_1[0u];
    let _e287 = (*bit_1);
    return ((i32(_e285) & _e287) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_155: i32;
    var param_156: i32;
    var flags: i32;
    var mode: i32;
    var phi_385_: bool;
    var phi_399_: bool;

    let _e289 = unnamed.baseFactor;
    let _e290 = albedo_1;
    base_5 = (_e289 * _e290);
    param_155 = 1i;
    let _e292 = hasMap_u0028_i1_u003b((&param_155));
    if _e292 {
        param_156 = 1i;
        let _e293 = mapUV_u0028_i1_u003b((&param_156));
        let _e294 = textureSample(baseMapTexture, baseMapSampler, _e293);
        let _e295 = base_5;
        base_5 = (_e295 * _e294);
    }
    let _e298 = mapRegion_1[3u];
    flags = i32(_e298);
    let _e300 = flags;
    mode = (_e300 & 3i);
    let _e302 = flags;
    let _e304 = ((_e302 & 4i) == 0i);
    phi_385_ = _e304;
    if _e304 {
        let _e305 = backFace_u0028_();
        phi_385_ = _e305;
    }
    let _e307 = phi_385_;
    if _e307 {
        discard;
    }
    let _e308 = mode;
    let _e309 = (_e308 == 1i);
    phi_399_ = _e309;
    if _e309 {
        let _e311 = base_5[3u];
        let _e313 = mapRegion_1[2u];
        phi_399_ = (_e311 < _e313);
    }
    let _e316 = phi_399_;
    if _e316 {
        discard;
    }
    let _e317 = mode;
    if (_e317 != 2i) {
        base_5[3u] = 1f;
    }
    let _e320 = base_5;
    return _e320;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_16: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_157: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_23: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;

    let _e300 = world_1;
    let _e301 = dpdx(_e300);
    dx = _e301;
    let _e302 = world_1;
    let _e303 = dpdy(_e302);
    dy = _e303;
    param_157 = 2i;
    let _e304 = mapUV_u0028_i1_u003b((&param_157));
    normalUV = _e304;
    let _e305 = normalUV;
    let _e306 = dpdx(_e305);
    uvX = _e306;
    let _e307 = normalUV;
    let _e308 = dpdy(_e307);
    uvY = _e308;
    let _e310 = uvX[0u];
    let _e312 = uvY[1u];
    let _e315 = uvX[1u];
    let _e317 = uvY[0u];
    det_1 = ((_e310 * _e312) - (_e315 * _e317));
    let _e320 = det_1;
    let _e321 = det_1;
    let _e323 = uvX;
    let _e324 = uvX;
    let _e327 = uvY;
    let _e328 = uvY;
    if ((_e320 * _e321) <= ((0.0000000001f * dot(_e323, _e324)) * dot(_e327, _e328))) {
        let _e332 = (*n_16);
        return _e332;
    }
    let _e333 = dx;
    let _e335 = uvY[1u];
    let _e337 = dy;
    let _e339 = uvX[1u];
    let _e342 = det_1;
    du = (((_e333 * _e335) - (_e337 * _e339)) * sign(_e342));
    let _e345 = dy;
    let _e347 = uvX[0u];
    let _e349 = dx;
    let _e351 = uvY[0u];
    let _e354 = det_1;
    dv = (((_e345 * _e347) - (_e349 * _e351)) * sign(_e354));
    let _e357 = du;
    let _e358 = (*n_16);
    let _e359 = (*n_16);
    let _e360 = du;
    tangent = (_e357 - (_e358 * dot(_e359, _e360)));
    let _e364 = tangent;
    let _e365 = tangent;
    let _e367 = du;
    let _e368 = du;
    if (dot(_e364, _e365) <= (0.0000000001f * dot(_e367, _e368))) {
        let _e372 = (*n_16);
        return _e372;
    }
    let _e373 = tangent;
    tangent = normalize(_e373);
    let _e375 = (*n_16);
    let _e376 = tangent;
    bitangent = cross(_e375, _e376);
    let _e378 = bitangent;
    let _e379 = dv;
    handedness = dot(_e378, _e379);
    let _e381 = handedness;
    let _e382 = handedness;
    let _e384 = dv;
    let _e385 = dv;
    if ((_e381 * _e382) <= (0.0000000001f * dot(_e384, _e385))) {
        let _e389 = (*n_16);
        return _e389;
    }
    let _e390 = (*sampleRGB);
    local_23 = ((_e390 * 2f) - vec3(1f));
    let _e396 = unnamed.emissionNormal[3u];
    let _e397 = local_23;
    let _e399 = (_e397.xy * _e396);
    local_23[0u] = _e399.x;
    local_23[1u] = _e399.y;
    let _e404 = tangent;
    let _e406 = local_23[0u];
    let _e408 = bitangent;
    let _e409 = handedness;
    let _e413 = local_23[1u];
    let _e416 = (*n_16);
    let _e418 = local_23[2u];
    param_158 = (((_e404 * _e406) + ((_e408 * sign(_e409)) * _e413)) + (_e416 * _e418));
    let _e421 = (*n_16);
    param_159 = _e421;
    let _e422 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
    return _e422;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_17: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_162: i32;
    var encoded: vec3<f32>;
    var param_163: i32;
    var xy: vec2<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: i32;
    var param_167: i32;
    var param_168: i32;
    var param_169: i32;
    var param_170: i32;
    var param_171: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: f32;
    var param_176: f32;
    var param_177: f32;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var transmittedFraction: f32;
    var local_24: f32;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var l_5: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var local_25: f32;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec2<f32>;
    var param_190: f32;
    var param_191: vec3<f32>;
    var param_192: f32;
    var param_193: f32;
    var param_194: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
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
    var param_198: i32;
    var entry_1: vec2<f32>;
    var local_27: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_199: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_200: i32;
    var intensity_1: vec4<f32>;
    var param_201: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_202: i32;
    var settings_1: vec4<f32>;
    var param_203: i32;
    var angle: f32;
    var param_204: f32;
    var param_205: bool;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: f32;
    var param_209: f32;
    var reflected: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: f32;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: f32;
    var param_219: f32;
    var param_220: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: f32;
    var param_227: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: f32;
    var param_234: vec3<f32>;
    var view_1: i32;
    var param_235: i32;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: f32;
    var radiance: vec3<f32>;
    var param_243: vec3<f32>;
    var fresnelLoss: f32;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: f32;
    var param_247: vec3<f32>;
    var phi_6067_: bool;
    var phi_6177_: bool;
    var phi_6185_: bool;
    var phi_6193_: bool;
    var phi_6208_: bool;

    let _e437 = unnamed.emissionNormal;
    emission = _e437.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e439 = surfaceNormal_1;
    param_160 = _e439;
    param_161 = vec3<f32>(0f, 1f, 0f);
    let _e440 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    n_17 = _e440;
    let _e441 = world_1;
    let _e442 = dpdx(_e441);
    dpdx_4 = _e442;
    let _e443 = world_1;
    let _e444 = dpdy(_e443);
    dpdy_4 = _e444;
    let _e446 = gl_FragCoord_1[2u];
    let _e447 = dpdx(_e446);
    let _e449 = gl_FragCoord_1[2u];
    let _e450 = dpdy(_e449);
    depthSlope_2 = vec2<f32>(_e447, _e450);
    param_162 = 2i;
    let _e452 = hasMap_u0028_i1_u003b((&param_162));
    if _e452 {
        param_163 = 2i;
        let _e453 = mapUV_u0028_i1_u003b((&param_163));
        let _e454 = textureSample(normalMapTexture, normalMapSampler, _e453);
        encoded = _e454.xyz;
        let _e457 = mapRegion_1[3u];
        if ((i32(_e457) & 16i) != 0i) {
            let _e461 = encoded;
            xy = ((_e461.xy * 2f) - vec2(1f));
            let _e466 = xy;
            let _e467 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e466, _e467))))));
        }
        let _e475 = n_17;
        param_164 = _e475;
        let _e476 = encoded;
        param_165 = _e476;
        let _e477 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_164), (&param_165));
        n_17 = _e477;
    }
    param_166 = 4i;
    let _e478 = hasMap_u0028_i1_u003b((&param_166));
    if _e478 {
        param_167 = 4i;
        let _e479 = mapUV_u0028_i1_u003b((&param_167));
        let _e480 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e479);
        let _e481 = _e480.yz;
        orm[1u] = _e481.x;
        orm[2u] = _e481.y;
    }
    param_168 = 8i;
    let _e486 = hasMap_u0028_i1_u003b((&param_168));
    if _e486 {
        param_169 = 8i;
        let _e487 = mapUV_u0028_i1_u003b((&param_169));
        let _e488 = textureSample(occlusionMapTexture, occlusionMapSampler, _e487);
        orm[0u] = _e488.x;
    }
    param_170 = 16i;
    let _e491 = hasMap_u0028_i1_u003b((&param_170));
    if _e491 {
        param_171 = 16i;
        let _e492 = mapUV_u0028_i1_u003b((&param_171));
        let _e493 = textureSample(emissiveMapTexture, emissiveMapSampler, _e492);
        let _e495 = emission;
        emission = (_e495 * _e493.xyz);
    }
    let _e497 = mappedBase_u0028_();
    base_6 = _e497;
    let _e498 = backFace_u0028_();
    if _e498 {
        let _e499 = n_17;
        n_17 = -(_e499);
    }
    let _e502 = metalRoughOcclusion[0u];
    let _e504 = orm[2u];
    metallic_4 = clamp((_e502 * _e504), 0f, 1f);
    let _e508 = metalRoughOcclusion[1u];
    let _e510 = orm[1u];
    roughness_7 = clamp((_e508 * _e510), 0.045f, 1f);
    let _e514 = orm[0u];
    let _e516 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e514, _e516);
    let _e519 = unnamed.drawThin;
    thin = _e519.xyz;
    let _e524 = unnamed_1.weatherData[1i][3u];
    let _e525 = (_e524 > 0f);
    phi_6067_ = _e525;
    if !(_e525) {
        let _e529 = unnamed_1.weatherData[0i];
        let _e532 = unnamed_1.weatherData[0i];
        let _e537 = unnamed_1.weatherData[1i][0u];
        let _e542 = unnamed_1.weatherData[1i][1u];
        phi_6067_ = (((dot(_e529, _e532) + _e537) + _e542) > 0f);
    }
    let _e546 = phi_6067_;
    weather = _e546;
    if NO_WEATHER {
        weather = false;
    }
    let _e547 = weather;
    if _e547 {
        let _e548 = base_6;
        b_3 = _e548.xyz;
        let _e550 = surfaceNormal_1;
        param_172 = _e550;
        param_173 = vec3<f32>(0f, 1f, 0f);
        let _e551 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
        let _e552 = b_3;
        param_174 = _e552;
        let _e553 = metallic_4;
        param_175 = _e553;
        let _e554 = roughness_7;
        param_176 = _e554;
        let _e555 = ao_3;
        param_177 = _e555;
        let _e556 = n_17;
        param_178 = _e556;
        param_179 = _e551;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179));
        let _e557 = param_174;
        b_3 = _e557;
        let _e558 = param_175;
        metallic_4 = _e558;
        let _e559 = param_176;
        roughness_7 = _e559;
        let _e560 = param_177;
        ao_3 = _e560;
        let _e561 = param_178;
        n_17 = _e561;
        let _e562 = b_3;
        base_6[0u] = _e562.x;
        base_6[1u] = _e562.y;
        base_6[2u] = _e562.z;
    }
    let _e572 = unnamed_1.localLights[2i][3u];
    if (_e572 > 0.5f) {
        let _e575 = metalRoughOcclusion[3u];
        let _e577 = metallic_4;
        local_24 = (clamp(_e575, 0f, 1f) * (1f - _e577));
    } else {
        local_24 = 0f;
    }
    let _e580 = local_24;
    transmittedFraction = _e580;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e581 = base_6;
    let _e583 = transmittedFraction;
    shadedBase = (_e581.xyz * (1f - _e583));
    let _e586 = metallic_4;
    let _e588 = snowCover;
    let _e591 = thin;
    thin = (_e591 * ((1f - _e586) * (1f - _e588)));
    let _e593 = thin;
    translucent = any((_e593 > vec3<f32>(0f, 0f, 0f)));
    let _e596 = shadedBase;
    let _e597 = thin;
    let _e602 = shadedBase;
    shadedBase = (_e602 / max(vec3<f32>(1f, 1f, 1f), (_e596 * (vec3(1f) + _e597))));
    let _e604 = shadedBase;
    let _e605 = thin;
    farBase = (_e604 * _e605);
    let _e608 = unnamed.camera;
    let _e610 = world_1;
    param_180 = (_e608.xyz - _e610);
    let _e612 = n_17;
    param_181 = _e612;
    let _e613 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_180), (&param_181));
    v_10 = _e613;
    let _e615 = unnamed.sun;
    param_182 = _e615.xyz;
    param_183 = vec3<f32>(0f, 0f, 0f);
    let _e617 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_182), (&param_183));
    l_5 = _e617;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6177_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e621 = unnamed_1.cascadeView[3u];
        phi_6177_ = (_e621 < 0.5f);
    }
    let _e624 = phi_6177_;
    phi_6185_ = _e624;
    if !(_e624) {
        let _e626 = n_17;
        let _e627 = l_5;
        phi_6185_ = (dot(_e626, _e627) > 0f);
    }
    let _e631 = phi_6185_;
    let _e632 = translucent;
    let _e633 = (_e631 || _e632);
    phi_6193_ = _e633;
    if !(_e633) {
        let _e635 = debugView_u0028_();
        phi_6193_ = (_e635 == 9i);
    }
    let _e638 = phi_6193_;
    if _e638 {
        let _e639 = surfaceNormal_1;
        param_184 = _e639;
        let _e640 = n_17;
        param_185 = _e640;
        let _e641 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_184), (&param_185));
        let _e642 = translucent;
        phi_6208_ = _e642;
        if _e642 {
            let _e643 = n_17;
            let _e644 = l_5;
            phi_6208_ = (dot(_e643, _e644) < 0f);
        }
        let _e648 = phi_6208_;
        if _e648 {
            let _e651 = unnamed.drawThin[3u];
            local_25 = _e651;
        } else {
            local_25 = 0f;
        }
        param_186 = _e641;
        let _e652 = dpdx_4;
        param_187 = _e652;
        let _e653 = dpdy_4;
        param_188 = _e653;
        let _e654 = depthSlope_2;
        param_189 = _e654;
        let _e655 = local_25;
        param_190 = _e655;
        let _e656 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_186), (&param_187), (&param_188), (&param_189), (&param_190));
        shadow_1 = _e656;
        let _e657 = shadow_1;
        if (_e657 > 0f) {
            let _e659 = shadedBase;
            param_191 = _e659;
            let _e660 = metallic_4;
            param_192 = _e660;
            let _e661 = roughness_7;
            param_193 = _e661;
            param_194 = 1f;
            let _e662 = n_17;
            param_195 = _e662;
            let _e663 = v_10;
            param_196 = _e663;
            let _e664 = l_5;
            param_197 = _e664;
            let _e665 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197));
            direct_1 = _e665;
            let _e666 = translucent;
            if _e666 {
                let _e667 = farBase;
                let _e668 = n_17;
                let _e669 = l_5;
                let _e675 = direct_1;
                direct_1 = (_e675 + (_e667 * (0.96f * max(-(dot(_e668, _e669)), 0f))));
            }
            let _e679 = unnamed_1.skyLight[0i];
            let _e681 = shadow_1;
            let _e683 = direct_1;
            direct_1 = (_e683 * (_e679.xyz * _e681));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e688 = unnamed_1.localLights[0i][0u];
    clustered = (_e688 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e690 = clustered;
    if _e690 {
        let _e693 = unnamed_1.localLights[1i];
        grid_3 = _e693;
        let _e696 = unnamed_1.localLights[2i];
        slices = _e696;
        let _e697 = screenPosition;
        let _e700 = screenPosition[2u];
        ndc_6 = (_e697.xy / vec2(_e700));
        let _e703 = ndc_6;
        let _e707 = grid_3;
        let _e711 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e703 * 0.5f) + vec2(0.5f)) * _e707.xy)), vec2<f32>(0f, 0f), (_e711.xy - vec2(1f))));
        let _e717 = world_1;
        let _e719 = unnamed.camera;
        range_1 = length((_e717 - _e719.xyz));
        let _e723 = range_1;
        let _e725 = slices[0u];
        if (_e723 <= _e725) {
            local_26 = 0i;
        } else {
            let _e727 = range_1;
            let _e729 = slices[0u];
            let _e733 = slices[1u];
            local_26 = i32(floor((log((_e727 / _e729)) * _e733)));
        }
        let _e737 = local_26;
        slice = _e737;
        let _e738 = slice;
        let _e740 = grid_3[2u];
        if (_e738 < i32(_e740)) {
            let _e743 = slice;
            let _e745 = grid_3[1u];
            let _e749 = tile_3[1u];
            let _e752 = grid_3[0u];
            let _e756 = tile_3[0u];
            cluster = ((((_e743 * i32(_e745)) + _e749) * i32(_e752)) + _e756);
            let _e759 = grid_3[3u];
            let _e761 = cluster;
            param_198 = (i32(_e759) + (_e761 / 2i));
            let _e764 = lightTexel_u0028_i1_u003b((&param_198));
            ranges = _e764;
            let _e765 = cluster;
            if ((_e765 & 1i) == 0i) {
                let _e768 = ranges;
                local_27 = _e768.xy;
            } else {
                let _e770 = ranges;
                local_27 = _e770.zw;
            }
            let _e772 = local_27;
            entry_1 = _e772;
            let _e774 = entry_1[0u];
            first_2 = i32(_e774);
            let _e777 = entry_1[1u];
            count_4 = i32(_e777);
        }
    }
    k_3 = 0i;
    loop {
        let _e779 = k_3;
        let _e780 = count_4;
        if (_e779 < _e780) {
            let _e782 = first_2;
            let _e783 = k_3;
            item = (_e782 + _e783);
            let _e788 = unnamed_1.localLights[2i][2u];
            let _e790 = item;
            param_199 = (i32(_e788) + (_e790 / 4i));
            let _e793 = lightTexel_u0028_i1_u003b((&param_199));
            let _e794 = item;
            let _e795 = (_e794 & 3i);
            i_7 = i32(select(select(select(_e793[0i], _e793[1i], (1i == _e795)), _e793[2i], (2i == _e795)), _e793[3i], (3i == _e795)));
            let _e811 = i_7;
            offset_13 = (4i * _e811);
            let _e813 = offset_13;
            param_200 = _e813;
            let _e814 = lightTexel_u0028_i1_u003b((&param_200));
            source = _e814;
            let _e815 = offset_13;
            param_201 = (_e815 + 1i);
            let _e817 = lightTexel_u0028_i1_u003b((&param_201));
            intensity_1 = _e817;
            let _e818 = intensity_1;
            if !(any((_e818.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e823 = source;
            let _e825 = world_1;
            delta_1 = (_e823.xyz - _e825);
            let _e827 = delta_1;
            let _e828 = delta_1;
            d2_ = dot(_e827, _e828);
            let _e831 = source[3u];
            let _e833 = source[3u];
            r2_ = (_e831 * _e833);
            let _e835 = d2_;
            let _e837 = d2_;
            let _e838 = r2_;
            if ((_e835 <= 0.00000000000000000001f) || (_e837 >= _e838)) {
                continue;
            }
            let _e841 = delta_1;
            let _e842 = d2_;
            toward = (_e841 * inverseSqrt(_e842));
            let _e845 = n_17;
            let _e846 = toward;
            let _e849 = translucent;
            if ((dot(_e845, _e846) <= 0f) && !(_e849)) {
                continue;
            }
            let _e852 = d2_;
            let _e853 = r2_;
            ratio = (_e852 / _e853);
            let _e855 = ratio;
            let _e856 = ratio;
            cutoff = max(0f, (1f - (_e855 * _e856)));
            let _e860 = cutoff;
            let _e861 = cutoff;
            let _e863 = d2_;
            attenuation = ((_e860 * _e861) / max(_e863, 0.0001f));
            let _e867 = intensity_1[3u];
            spot_1 = (_e867 > 0.5f);
            let _e869 = offset_13;
            param_202 = (_e869 + 2i);
            let _e871 = lightTexel_u0028_i1_u003b((&param_202));
            cone = _e871;
            let _e872 = offset_13;
            param_203 = (_e872 + 3i);
            let _e874 = lightTexel_u0028_i1_u003b((&param_203));
            settings_1 = _e874;
            let _e875 = spot_1;
            if _e875 {
                let _e876 = cone;
                let _e878 = toward;
                angle = dot(_e876.xyz, -(_e878));
                let _e881 = angle;
                let _e883 = cone[3u];
                if (_e881 <= _e883) {
                    continue;
                }
                let _e886 = settings_1[0u];
                let _e888 = cone[3u];
                if (_e886 > _e888) {
                    let _e891 = cone[3u];
                    let _e893 = settings_1[0u];
                    let _e894 = angle;
                    let _e896 = attenuation;
                    attenuation = (_e896 * smoothstep(_e891, _e893, _e894));
                }
            }
            let _e899 = settings_1[1u];
            if (_e899 > 0.5f) {
                let _e901 = d2_;
                let _e904 = settings_1[1u];
                param_204 = _e904;
                let _e905 = spot_1;
                param_205 = _e905;
                let _e906 = source;
                param_206 = _e906.xyz;
                let _e908 = toward;
                param_207 = _e908;
                param_208 = sqrt(_e901);
                let _e910 = cone[3u];
                param_209 = _e910;
                let _e911 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                let _e912 = attenuation;
                attenuation = (_e912 * _e911);
            }
            let _e914 = shadedBase;
            param_210 = _e914;
            let _e915 = metallic_4;
            param_211 = _e915;
            let _e916 = roughness_7;
            param_212 = _e916;
            let _e918 = settings_1[3u];
            param_213 = _e918;
            let _e919 = n_17;
            param_214 = _e919;
            let _e920 = v_10;
            param_215 = _e920;
            let _e921 = toward;
            param_216 = _e921;
            let _e922 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
            reflected = _e922;
            let _e923 = translucent;
            if _e923 {
                let _e924 = farBase;
                let _e925 = n_17;
                let _e926 = toward;
                let _e932 = reflected;
                reflected = (_e932 + (_e924 * (0.96f * max(-(dot(_e925, _e926)), 0f))));
            }
            let _e934 = reflected;
            let _e935 = intensity_1;
            let _e938 = attenuation;
            let _e941 = direct_1;
            direct_1 = (_e941 + ((_e934 * _e935.xyz) * (_e938 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e943 = k_3;
            k_3 = (_e943 + 1i);
        }
    }
    let _e945 = shadedBase;
    param_217 = _e945;
    let _e946 = metallic_4;
    param_218 = _e946;
    let _e947 = roughness_7;
    param_219 = _e947;
    let _e948 = ao_3;
    param_220 = _e948;
    let _e949 = n_17;
    param_221 = _e949;
    let _e950 = v_10;
    param_222 = _e950;
    let _e951 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223));
    let _e952 = param_223;
    reflection_2 = _e952;
    ambient_1 = _e951;
    let _e953 = translucent;
    if _e953 {
        let _e954 = n_17;
        let _e956 = farBase;
        param_224 = _e956;
        param_225 = 0f;
        param_226 = 1f;
        let _e957 = ao_3;
        param_227 = _e957;
        param_228 = -(_e954);
        let _e958 = v_10;
        param_229 = _e958;
        let _e959 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230));
        let _e960 = param_230;
        mirrored = _e960;
        behind_1 = _e959;
        let _e961 = behind_1;
        let _e962 = mirrored;
        let _e964 = ambient_1;
        ambient_1 = (_e964 + (_e961 - _e962));
    }
    let _e966 = shadedBase;
    param_231 = _e966;
    let _e967 = metallic_4;
    param_232 = _e967;
    let _e968 = ao_3;
    param_233 = _e968;
    let _e969 = n_17;
    param_234 = _e969;
    let _e970 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_231), (&param_232), (&param_233), (&param_234));
    flash_1 = _e970;
    let _e971 = debugView_u0028_();
    view_1 = _e971;
    let _e972 = view_1;
    if (_e972 != 0i) {
        let _e974 = direct_1;
        let _e975 = flash_1;
        let _e979 = unnamed.sun[3u];
        let _e981 = ambient_1;
        let _e982 = reflection_2;
        let _e986 = unnamed.sun[3u];
        let _e988 = reflection_2;
        let _e991 = unnamed.sun[3u];
        let _e993 = view_1;
        param_235 = _e993;
        let _e994 = base_6;
        param_236 = _e994.xyz;
        let _e996 = n_17;
        param_237 = _e996;
        let _e997 = roughness_7;
        param_238 = _e997;
        param_239 = ((_e974 + _e975) * _e979);
        param_240 = ((_e981 - _e982) * _e986);
        param_241 = (_e988 * _e991);
        let _e998 = shadow_1;
        param_242 = _e998;
        let _e999 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_235), (&param_236), (&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242));
        return _e999;
    }
    let _e1000 = flash_1;
    let _e1001 = ambient_1;
    ambient_1 = (_e1001 + _e1000);
    let _e1003 = direct_1;
    let _e1004 = ambient_1;
    let _e1006 = emission;
    param_243 = ((_e1003 + _e1004) + _e1006);
    let _e1008 = applyHaze_u0028_vf3_u003b((&param_243));
    let _e1011 = unnamed.sun[3u];
    radiance = (_e1008 * _e1011);
    let _e1013 = transmittedFraction;
    if (_e1013 > 0f) {
        let _e1015 = n_17;
        let _e1016 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1015, _e1016), 0f, 1f)), 5f)));
        let _e1023 = n_17;
        param_244 = _e1023;
        let _e1024 = v_10;
        param_245 = _e1024;
        let _e1025 = roughness_7;
        param_246 = _e1025;
        let _e1026 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_244), (&param_245), (&param_246));
        let _e1027 = base_6;
        let _e1030 = transmittedFraction;
        let _e1031 = fresnelLoss;
        let _e1035 = radiance;
        radiance = (_e1035 + ((_e1026 * _e1027.xyz) * (_e1030 * (1f - _e1031))));
    }
    let _e1038 = surfaceMode[1u];
    if (_e1038 > 0.5f) {
        let _e1040 = radiance;
        let _e1043 = clamp(_e1040, vec3(0f), vec3(65504f));
        let _e1045 = base_6[3u];
        return vec4<f32>(_e1043.x, _e1043.y, _e1043.z, _e1045);
    }
    let _e1050 = radiance;
    param_247 = _e1050;
    let _e1051 = linearToSrgb_u0028_vf3_u003b((&param_247));
    let _e1053 = base_6[3u];
    return vec4<f32>(_e1051.x, _e1051.y, _e1051.z, _e1053);
}

fn main_1() {
    snowCover = 0f;
    let _e283 = gl_FragCoord_1;
    let _e286 = unnamed.pixelToNdc;
    let _e290 = unnamed.pixelToNdc;
    let _e292 = ((_e283.xy * _e286.xy) + _e290.zw);
    let _e295 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e292.x, _e292.y, 1f, _e295);
    let _e300 = unnamed.drawMaterial;
    let _e301 = _e300.xy;
    let _e303 = unnamed.drawTransmission;
    let _e304 = _e303.yz;
    surfaceMode = vec4<f32>(_e301.x, _e301.y, _e304.x, _e304.y);
    let _e311 = unnamed.drawFactors;
    let _e312 = _e311.xyz;
    let _e315 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e312.x, _e312.y, _e312.z, _e315);
    let _e320 = physicalColor_u0028_();
    pixel = _e320;
    let _e321 = debugView_u0028_();
    if (_e321 == 0i) {
        let _e323 = softEdge_u0028_();
        let _e325 = pixel[3u];
        pixel[3u] = (_e325 * _e323);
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
