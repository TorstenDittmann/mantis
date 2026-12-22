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

    let _e287 = screenPosition[3u];
    reach = _e287;
    let _e288 = reach;
    if (_e288 <= 0f) {
        return 1f;
    }
    let _e290 = screenPosition;
    let _e293 = screenPosition[2u];
    ndc = (_e290.xy / vec2(_e293));
    let _e296 = ndc;
    uv = ((_e296 * 0.5f) + vec2(0.5f));
    let _e301 = uv[1u];
    uv[1u] = (1f - _e301);
    let _e304 = uv;
    let _e305 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e304, 0f);
    d = _e305.x;
    let _e307 = d;
    if (_e307 >= 0.9999998f) {
        return 1f;
    }
    let _e310 = unnamed_1.cameraInverse;
    let _e311 = ndc;
    let _e312 = d;
    hit = (_e310 * vec4<f32>(_e311.x, _e311.y, _e312, 1f));
    let _e318 = hit[3u];
    let _e319 = hit;
    let _e322 = (_e319.xyz / vec3(_e318));
    hit[0u] = _e322.x;
    hit[1u] = _e322.y;
    hit[2u] = _e322.z;
    let _e329 = hit;
    let _e331 = world_1;
    behind = (_e329.xyz - _e331);
    let _e333 = behind;
    let _e334 = world_1;
    let _e336 = unnamed.camera;
    if (dot(_e333, (_e334 - _e336.xyz)) > 0f) {
        let _e341 = behind;
        local = length(_e341);
    } else {
        local = 0f;
    }
    let _e343 = local;
    gap = _e343;
    let _e344 = reach;
    let _e345 = gap;
    return smoothstep(0f, _e344, _e345);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e279 = mapRegion_1[3u];
    return ((i32(_e279) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e279 = (*c);
    (*c) = clamp(_e279, vec3(0f), vec3(1f));
    let _e283 = (*c);
    let _e288 = (*c);
    let _e290 = (*c);
    return select(((pow(_e283, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e288 * 12.92f), (_e290 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e279 = (*c_1);
    let _e285 = (*c_1);
    let _e288 = (*c_1);
    return select(pow(((_e279 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e285 / vec3(12.92f)), (_e288 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5718_: bool;

    let _e293 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e293));
    let _e296 = gl_FragCoord_1;
    let _e298 = size;
    uv_1 = (_e296.xy / _e298);
    let _e301 = surfaceMode[3u];
    if (_e301 > 0f) {
        let _e303 = (*v);
        let _e305 = (*n);
        let _e307 = surfaceMode[2u];
        ray = refract(-(_e303), _e305, (1f / max(_e307, 1f)));
        let _e312 = unnamed_1.cameraViewProjection;
        let _e313 = world_1;
        entry = (_e312 * vec4<f32>(_e313.x, _e313.y, _e313.z, 1f));
        let _e320 = unnamed_1.cameraViewProjection;
        let _e321 = world_1;
        let _e322 = ray;
        let _e324 = surfaceMode[3u];
        let _e326 = (_e321 + (_e322 * _e324));
        exitClip = (_e320 * vec4<f32>(_e326.x, _e326.y, _e326.z, 1f));
        let _e333 = entry[3u];
        let _e334 = (_e333 > 0f);
        phi_5718_ = _e334;
        if _e334 {
            let _e336 = exitClip[3u];
            phi_5718_ = (_e336 > 0f);
        }
        let _e339 = phi_5718_;
        if _e339 {
            let _e340 = exitClip;
            let _e343 = exitClip[3u];
            let _e346 = entry;
            let _e349 = entry[3u];
            screenShift = (((_e340.xy / vec2(_e343)) - (_e346.xy / vec2(_e349))) * 0.5f);
            let _e355 = screenShift[1u];
            screenShift[1u] = -(_e355);
            let _e358 = screenShift;
            let _e359 = uv_1;
            uv_1 = (_e359 + _e358);
        }
    }
    let _e361 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e361));
    let _e366 = uv_1;
    let _e367 = size;
    let _e370 = limit;
    let _e372 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e366, (vec2(0.5f) / _e367), _e370));
    c_2 = _e372.xyz;
    let _e374 = (*roughness);
    let _e375 = (*roughness);
    let _e379 = size[1u];
    blurTexels = (((_e374 * _e375) * 0.02f) * _e379);
    let _e381 = blurTexels;
    if (_e381 >= 1f) {
        let _e383 = blurTexels;
        let _e384 = size;
        step_ = (vec2(_e383) / _e384);
        let _e387 = uv_1;
        let _e389 = step_[0u];
        let _e391 = step_[1u];
        let _e394 = size;
        let _e397 = limit;
        let _e399 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e387 + vec2<f32>(_e389, _e391)), (vec2(0.5f) / _e394), _e397));
        let _e401 = c_2;
        c_2 = (_e401 + _e399.xyz);
        let _e403 = uv_1;
        let _e405 = step_[0u];
        let _e408 = step_[1u];
        let _e411 = size;
        let _e414 = limit;
        let _e416 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e403 + vec2<f32>(-(_e405), _e408)), (vec2(0.5f) / _e411), _e414));
        let _e418 = c_2;
        c_2 = (_e418 + _e416.xyz);
        let _e420 = uv_1;
        let _e422 = step_[0u];
        let _e424 = step_[1u];
        let _e428 = size;
        let _e431 = limit;
        let _e433 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e420 + vec2<f32>(_e422, -(_e424))), (vec2(0.5f) / _e428), _e431));
        let _e435 = c_2;
        c_2 = (_e435 + _e433.xyz);
        let _e437 = uv_1;
        let _e438 = step_;
        let _e440 = size;
        let _e443 = limit;
        let _e445 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e437 - _e438), (vec2(0.5f) / _e440), _e443));
        let _e447 = c_2;
        c_2 = (_e447 + _e445.xyz);
        let _e449 = c_2;
        c_2 = (_e449 * 0.2f);
    }
    let _e452 = surfaceMode[1u];
    if (_e452 > 0.5f) {
        let _e454 = c_2;
        local_1 = _e454;
    } else {
        let _e455 = c_2;
        param = _e455;
        let _e456 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e456;
    }
    let _e457 = local_1;
    return _e457;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e281 = unnamed_1.hazeColors[1i];
    let _e283 = (*light);
    let _e286 = (*light);
    return (_e281.xyz * ((0.42f * pow(_e283, 38f)) + (0.29f * pow(_e286, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e282 = unnamed.sun;
    let _e285 = unnamed.sun;
    if (dot(_e282.xyz, _e285.xyz) > 0.00000000000000000001f) {
        let _e289 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e289, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e293 = local_2;
    away = _e293;
    let _e295 = unnamed.fog;
    let _e299 = unnamed_1.hazeColors[0i];
    let _e301 = away;
    return mix(_e295.xyz, _e299.xyz, vec3(_e301));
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

    let _e289 = unnamed.fog[3u];
    if (_e289 <= 0f) {
        let _e291 = (*c_3);
        return _e291;
    }
    let _e292 = world_1;
    let _e294 = unnamed.camera;
    path = (_e292 - _e294.xyz);
    let _e297 = path;
    dist = length(_e297);
    let _e299 = path;
    let _e300 = dist;
    let _e305 = unnamed.sun;
    light_2 = max(0f, dot((_e299 / vec3(max(_e300, 0.001f))), _e305.xyz));
    let _e311 = unnamed.fog[3u];
    let _e313 = dist;
    let _e318 = world_1[1u];
    air = (1f - exp(((-(_e311) * max(0f, (_e313 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e318 * 0.05f)), 0f, 1f))))));
    let _e327 = light_2;
    param_1 = _e327;
    let _e328 = hazeColor_u0028_f1_u003b((&param_1));
    let _e329 = light_2;
    param_2 = _e329;
    let _e330 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e328 + _e330);
    let _e332 = (*c_3);
    let _e333 = airColor;
    param_3 = _e333;
    let _e334 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e335 = air;
    return mix(_e332, _e334, vec3(_e335));
}

fn debugDraw_u0028_() -> i32 {
    let _e279 = mapRegion_1[3u];
    return (i32(_e279) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e292 = (*view);
    if (_e292 == 1i) {
        let _e294 = (*base);
        param_4 = _e294;
        let _e295 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e295;
    } else {
        let _e296 = (*view);
        if (_e296 == 2i) {
            let _e298 = (*n_1);
            c_4 = clamp(((_e298 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e305 = (*view);
            if (_e305 == 3i) {
                let _e307 = (*roughness_1);
                c_4 = vec3(_e307);
            } else {
                let _e309 = (*view);
                if (_e309 == 4i) {
                    let _e311 = world_1;
                    let _e313 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e311, _e313.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e322 = (*view);
                    if (_e322 == 5i) {
                        let _e324 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e324 + 1i)) * 10368889u) & 16777215u);
                        let _e329 = id;
                        let _e333 = id;
                        let _e338 = id;
                        c_4 = (vec3<f32>(f32((_e329 >> u32(16i))), f32(((_e333 >> u32(8i)) & 255u)), f32((_e338 & 255u))) / vec3(255f));
                    } else {
                        let _e344 = (*view);
                        if (_e344 == 6i) {
                            let _e346 = (*direct);
                            param_5 = _e346;
                            let _e347 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e347;
                        } else {
                            let _e348 = (*view);
                            if (_e348 == 7i) {
                                let _e350 = (*indirect);
                                param_6 = _e350;
                                let _e351 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e351;
                            } else {
                                let _e352 = (*view);
                                if (_e352 == 8i) {
                                    let _e354 = (*reflection);
                                    param_7 = _e354;
                                    let _e355 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e355;
                                } else {
                                    let _e356 = (*view);
                                    if (_e356 == 9i) {
                                        let _e358 = (*shadow);
                                        c_4 = vec3(_e358);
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
    let _e360 = c_4;
    return vec4<f32>(_e360.x, _e360.y, _e360.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e284 = unnamed_1.rainMap[2i][1u];
    side = i32(_e284);
    let _e286 = side;
    let _e288 = (*at);
    (*at) = (_e288 & vec2((_e286 - 1i)));
    let _e291 = (*layer);
    let _e292 = side;
    let _e298 = (*at)[0u];
    let _e303 = (*at)[1u];
    let _e305 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e291 * (_e292 >> u32(2i)))) + (_e298 >> u32(2i))), _e303), 0i);
    let _e307 = (*at)[0u];
    let _e308 = (_e307 & 3i);
    return select(select(select(_e305[0i], _e305[1i], (1i == _e308)), _e305[2i], (2i == _e308)), _e305[3i], (3i == _e308));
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
    var phi_2356_: bool;

    let _e299 = (*layer_1);
    if (_e299 == 0i) {
        let _e304 = unnamed_1.rainMap[2i][2u];
        local_3 = _e304;
    } else {
        let _e308 = unnamed_1.rainMap[2i][3u];
        local_3 = _e308;
    }
    let _e309 = local_3;
    if (_e309 < 0.5f) {
        return 0f;
    }
    let _e311 = (*layer_1);
    let _e314 = unnamed_1.rainMap[_e311];
    window = _e314;
    let _e315 = (*p);
    let _e317 = window;
    let _e320 = (*p)[1u];
    let _e326 = unnamed_1.rainMap[2i][0u];
    let _e329 = (*n_2);
    at_1 = ((((_e315.xz + (_e317.zw * _e320)) / vec2(_e326)) + (_e329.xz * 1.5f)) - vec2(0.5f));
    let _e336 = (*p)[1u];
    let _e340 = unnamed_1.rainMap[2i][0u];
    let _e343 = (*n_2)[1u];
    height = (_e336 + ((1.5f * _e340) * _e343));
    let _e346 = at_1;
    first = floor(_e346);
    let _e348 = first;
    let _e349 = window;
    inside = (_e348 - _e349.xy);
    let _e352 = inside;
    let _e354 = any((_e352 < vec2<f32>(0f, 0f)));
    phi_2356_ = _e354;
    if !(_e354) {
        let _e356 = inside;
        let _e360 = unnamed_1.rainMap[2i][1u];
        phi_2356_ = any((_e356 >= vec2((_e360 - 1f))));
    }
    let _e366 = phi_2356_;
    if _e366 {
        return 0f;
    }
    let _e367 = first;
    texel = vec2<i32>(_e367);
    let _e369 = at_1;
    let _e370 = first;
    f = (_e369 - _e370);
    let _e372 = texel;
    param_8 = _e372;
    let _e373 = (*layer_1);
    param_9 = _e373;
    let _e374 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_8), (&param_9));
    let _e375 = texel;
    param_10 = (_e375 + vec2<i32>(1i, 0i));
    let _e377 = (*layer_1);
    param_11 = _e377;
    let _e378 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_10), (&param_11));
    let _e379 = texel;
    param_12 = (_e379 + vec2<i32>(0i, 1i));
    let _e381 = (*layer_1);
    param_13 = _e381;
    let _e382 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_12), (&param_13));
    let _e383 = texel;
    param_14 = (_e383 + vec2<i32>(1i, 1i));
    let _e385 = (*layer_1);
    param_15 = _e385;
    let _e386 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_14), (&param_15));
    above = vec4<f32>(_e374, _e378, _e382, _e386);
    let _e388 = above;
    let _e389 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e388 > vec4(_e389)));
    let _e394 = covered[0u];
    let _e396 = covered[1u];
    let _e398 = f[0u];
    let _e401 = covered[2u];
    let _e403 = covered[3u];
    let _e405 = f[0u];
    let _e408 = f[1u];
    return mix(mix(_e394, _e396, _e398), mix(_e401, _e403, _e405), _e408);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e282 = (*v_1);
    let _e283 = (*v_1);
    length2_ = dot(_e282, _e283);
    let _e285 = length2_;
    if (_e285 > 0.00000000000000000001f) {
        let _e287 = (*v_1);
        let _e288 = length2_;
        local_4 = (_e287 * inverseSqrt(_e288));
    } else {
        let _e291 = (*fallback);
        local_4 = _e291;
    }
    let _e292 = local_4;
    return _e292;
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

    let _e292 = unnamed_1.weatherData[1i][3u];
    count = i32(_e292);
    let _e296 = unnamed_1.weatherData[2i];
    let _e301 = unnamed_1.weatherData[3i][3u];
    slant = (_e296.xy / vec2(max(_e301, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e305 = i;
        if (_e305 < 8i) {
            let _e307 = i;
            let _e308 = count;
            if (_e307 >= _e308) {
                break;
            }
            let _e310 = i;
            let _e315 = unnamed_1.weatherData[(4i + (2i * _e310))];
            lo = _e315.xyz;
            let _e317 = i;
            let _e322 = unnamed_1.weatherData[(5i + (2i * _e317))];
            hi = _e322.xyz;
            let _e325 = lo[1u];
            let _e327 = (*p_1)[1u];
            h = (_e325 - _e327);
            let _e329 = h;
            if (_e329 < 0f) {
                continue;
            }
            let _e331 = (*p_1);
            let _e333 = slant;
            let _e334 = h;
            q = (_e331.xz - (_e333 * _e334));
            let _e338 = q[0u];
            let _e340 = lo[0u];
            let _e343 = hi[0u];
            let _e345 = q[0u];
            let _e349 = q[1u];
            let _e351 = lo[2u];
            let _e354 = hi[2u];
            let _e356 = q[1u];
            inside_1 = min(min((_e338 - _e340), (_e343 - _e345)), min((_e349 - _e351), (_e354 - _e356)));
            let _e360 = h;
            edge = (0.08f + (0.03f * _e360));
            let _e363 = cover;
            let _e364 = edge;
            let _e366 = edge;
            let _e367 = inside_1;
            cover = max(_e363, smoothstep(-(_e364), _e366, _e367));
            continue;
        } else {
            break;
        }
        continuing {
            let _e370 = i;
            i = (_e370 + 1i);
        }
    }
    let _e372 = cover;
    return _e372;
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

    let _e294 = unnamed_1.weatherData[1i][2u];
    flash = _e294;
    let _e295 = flash;
    if (NO_WEATHER || (_e295 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e298 = world_1;
    param_16 = _e298;
    let _e299 = shelterCover_u0028_vf3_u003b((&param_16));
    let _e300 = surfaceNormal_1;
    param_17 = _e300;
    param_18 = vec3<f32>(0f, 1f, 0f);
    let _e301 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_17), (&param_18));
    let _e302 = world_1;
    param_19 = _e302;
    param_20 = _e301;
    param_21 = 0i;
    let _e303 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_19), (&param_20), (&param_21));
    cover_1 = max(_e299, _e303);
    let _e305 = cover_1;
    open = (1f - (0.75f * _e305));
    let _e308 = flash;
    let _e309 = open;
    let _e313 = unnamed_1.weatherData[3i];
    let _e316 = (*base_1);
    let _e318 = (*metallic);
    let _e321 = (*ao);
    let _e324 = (*n_3)[1u];
    return (((((_e313.xyz * (_e308 * _e309)) * _e316) * (1f - _e318)) * _e321) * (0.35f + (0.65f * max(_e324, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e280 = (*uv_2);
    let _e281 = (*pitch);
    let _e286 = (*pitch);
    return ((vec2(1f) + (_e280 * (_e281 - 2f))) / vec2(_e286));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2892_: bool;

    let _e280 = (*ray_1);
    a = abs(_e280);
    let _e283 = a[0u];
    let _e285 = a[1u];
    let _e286 = (_e283 >= _e285);
    phi_2892_ = _e286;
    if _e286 {
        let _e288 = a[0u];
        let _e290 = a[2u];
        phi_2892_ = (_e288 >= _e290);
    }
    let _e293 = phi_2892_;
    if _e293 {
        let _e295 = (*ray_1)[0u];
        return select(1i, 0i, (_e295 >= 0f));
    }
    let _e299 = a[1u];
    let _e301 = a[2u];
    if (_e299 >= _e301) {
        let _e304 = (*ray_1)[1u];
        return select(3i, 2i, (_e304 >= 0f));
    }
    let _e308 = (*ray_1)[2u];
    return select(5i, 4i, (_e308 >= 0f));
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

    let _e288 = (*d_1);
    param_22 = _e288;
    let _e289 = pointFace_u0028_vf3_u003b((&param_22));
    face = _e289;
    let _e290 = face;
    if (_e290 < 2i) {
        let _e292 = face;
        if (_e292 == 0i) {
            let _e295 = (*d_1)[2u];
            local_5 = -(_e295);
        } else {
            let _e298 = (*d_1)[2u];
            local_5 = _e298;
        }
        let _e299 = local_5;
        let _e301 = (*d_1)[1u];
        let _e305 = (*d_1)[0u];
        st = (vec2<f32>(_e299, -(_e301)) / vec2(abs(_e305)));
    } else {
        let _e309 = face;
        if (_e309 < 4i) {
            let _e312 = (*d_1)[0u];
            let _e313 = face;
            if (_e313 == 2i) {
                let _e316 = (*d_1)[2u];
                local_6 = _e316;
            } else {
                let _e318 = (*d_1)[2u];
                local_6 = -(_e318);
            }
            let _e320 = local_6;
            let _e323 = (*d_1)[1u];
            st = (vec2<f32>(_e312, _e320) / vec2(abs(_e323)));
        } else {
            let _e327 = face;
            if (_e327 == 4i) {
                let _e330 = (*d_1)[0u];
                local_7 = _e330;
            } else {
                let _e332 = (*d_1)[0u];
                local_7 = -(_e332);
            }
            let _e334 = local_7;
            let _e336 = (*d_1)[1u];
            let _e340 = (*d_1)[2u];
            st = (vec2<f32>(_e334, -(_e336)) / vec2(abs(_e340)));
        }
    }
    let _e344 = face;
    let _e347 = st;
    param_23 = ((_e347 * 0.5f) + vec2(0.5f));
    let _e351 = (*pitch_1);
    param_24 = _e351;
    let _e352 = innerTile_u0028_vf2_u003b_f1_u003b((&param_23), (&param_24));
    return (vec2<f32>(f32(_e344), 0f) + _e352);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_25: vec3<f32>;
    var param_26: f32;

    let _e287 = unnamed_1.localLights[0i][2u];
    c_5 = _e287;
    let _e291 = unnamed_1.localLights[0i][3u];
    s = _e291;
    let _e292 = c_5;
    let _e294 = (*direction)[0u];
    let _e296 = s;
    let _e298 = (*direction)[2u];
    let _e302 = (*direction)[1u];
    let _e303 = s;
    let _e305 = (*direction)[0u];
    let _e307 = c_5;
    let _e309 = (*direction)[2u];
    param_25 = vec3<f32>(((_e292 * _e294) - (_e296 * _e298)), _e302, ((_e303 * _e305) + (_e307 * _e309)));
    let _e313 = (*pitch_2);
    param_26 = _e313;
    let _e314 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_25), (&param_26));
    return _e314;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e281 = (*face_1);
    let _e282 = (*layer_2);
    let _e287 = (*grid);
    let _e289 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e281 + vec2<f32>(0f, (6f + (8f * _e282)))) / _e287), 0f);
    return _e289.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e285 = (*roughness_2);
    row = (_e285 * 5f);
    let _e287 = (*face_2);
    let _e288 = row;
    let _e290 = (*layer_3);
    lo_1 = (_e287 + vec2<f32>(0f, (floor(_e288) + (8f * _e290))));
    let _e295 = (*face_2);
    let _e296 = row;
    let _e298 = (*layer_3);
    hi_1 = (_e295 + vec2<f32>(0f, (ceil(_e296) + (8f * _e298))));
    let _e303 = lo_1;
    let _e304 = (*grid_1);
    let _e306 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e303 / _e304), 0f);
    let _e308 = hi_1;
    let _e309 = (*grid_1);
    let _e311 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e308 / _e309), 0f);
    let _e313 = row;
    return mix(_e306.xyz, _e311.xyz, vec3(fract(_e313)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e288 = (*i_1);
    let _e293 = unnamed_1.reflectionData[(4i + (2i * _e288))];
    center = _e293.xyz;
    let _e295 = (*i_1);
    let _e300 = unnamed_1.reflectionData[(5i + (2i * _e295))];
    extents = _e300.xyz;
    let _e302 = center;
    let _e303 = extents;
    let _e305 = (*p_2);
    low = ((_e302 - _e303) - _e305);
    let _e307 = center;
    let _e308 = extents;
    let _e310 = (*p_2);
    high = ((_e307 + _e308) - _e310);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e312 = axis;
        if (_e312 < 3i) {
            let _e314 = axis;
            let _e316 = (*r)[_e314];
            if (abs(_e316) >= 0.000001f) {
                let _e319 = t;
                let _e320 = axis;
                let _e322 = low[_e320];
                let _e323 = axis;
                let _e325 = (*r)[_e323];
                let _e327 = axis;
                let _e329 = high[_e327];
                let _e330 = axis;
                let _e332 = (*r)[_e330];
                t = min(_e319, max((_e322 / _e325), (_e329 / _e332)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e336 = axis;
            axis = (_e336 + 1i);
        }
    }
    let _e338 = t;
    if (_e338 < 100000000000000000000000000000f) {
        let _e340 = (*p_2);
        let _e341 = (*r);
        let _e342 = t;
        let _e346 = center;
        local_8 = ((_e340 + (_e341 * max(_e342, 0f))) - _e346);
    } else {
        let _e348 = (*r);
        local_8 = _e348;
    }
    let _e349 = local_8;
    return _e349;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e285 = (*i_2);
    let _e290 = unnamed_1.reflectionData[(4i + (2i * _e285))];
    shape = _e290;
    let _e291 = (*i_2);
    let _e296 = unnamed_1.reflectionData[(5i + (2i * _e291))];
    size_1 = _e296;
    let _e297 = size_1;
    let _e299 = (*p_3);
    let _e300 = shape;
    inside_2 = (_e297.xyz - abs((_e299 - _e300.xyz)));
    let _e306 = inside_2[0u];
    let _e308 = inside_2[1u];
    let _e310 = inside_2[2u];
    margin = min(_e306, min(_e308, _e310));
    let _e313 = margin;
    if (_e313 <= 0f) {
        return 0f;
    }
    let _e316 = shape[3u];
    if (_e316 > 0f) {
        let _e318 = margin;
        let _e320 = shape[3u];
        local_9 = min((_e318 / _e320), 1f);
    } else {
        local_9 = 1f;
    }
    let _e323 = local_9;
    return _e323;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e282 = unnamed_1.bakedLight[0i];
    let _e285 = (*x);
    let _e286 = (*y);
    let _e289 = textureLoad(environmentMapTexture, (vec2<i32>(_e282.xy) + vec2<i32>(_e285, _e286)), 0i);
    return _e289;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e281 = (*d_2);
    a_1 = abs(_e281);
    let _e283 = (*d_2);
    let _e286 = a_1[0u];
    let _e288 = a_1[1u];
    let _e291 = a_1[2u];
    p_4 = (_e283.xy / vec2(((_e286 + _e288) + _e291)));
    let _e296 = (*d_2)[2u];
    if (_e296 < 0f) {
        let _e298 = p_4;
        let _e304 = p_4[0u];
        let _e308 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e298.yx)) * vec2<f32>(select(-1f, 1f, (_e304 >= 0f)), select(-1f, 1f, (_e308 >= 0f))));
    }
    let _e313 = p_4;
    return ((_e313 * 0.5f) + vec2(0.5f));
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

    let _e326 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e326.xyz);
    let _e330 = count_1[0u];
    if (_e330 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e334 = unnamed_1.bakedLight[2i];
    spacing = _e334.xyz;
    let _e336 = count_1;
    last = vec3<f32>((_e336 - vec3(1i)));
    let _e340 = world_1;
    let _e343 = unnamed_1.bakedLight[1i];
    let _e346 = spacing;
    cell = ((_e340 - _e343.xyz) / _e346);
    let _e348 = cell;
    let _e350 = cell;
    let _e351 = last;
    beyond = max(max(-(_e348), (_e350 - _e351)), vec3<f32>(0f, 0f, 0f));
    let _e356 = beyond[0u];
    let _e358 = beyond[1u];
    let _e360 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e356, max(_e358, _e360)))), 1f);
    let _e366 = inside_3;
    if (_e366 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e369 = spacing[0u];
    let _e371 = spacing[1u];
    let _e373 = spacing[2u];
    nearest = min(_e369, min(_e371, _e373));
    let _e376 = world_1;
    let _e377 = (*n_4);
    let _e379 = (*v_2);
    let _e383 = nearest;
    from_ = (_e376 + ((((_e377 * 0.6f) + (_e379 * 0.4f)) * 0.25f) * _e383));
    let _e386 = cell;
    let _e388 = last;
    low_1 = vec3<i32>(clamp(floor(_e386), vec3<f32>(0f, 0f, 0f), _e388));
    let _e391 = cell;
    let _e392 = low_1;
    part = clamp((_e391 - vec3<f32>(_e392)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e399 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e399) / 8i);
    let _e402 = (*n_4);
    across = vec4<f32>(1f, _e402.x, _e402.y, _e402.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e407 = i_3;
        if (_e407 < 8i) {
            let _e409 = i_3;
            let _e411 = i_3;
            let _e415 = i_3;
            corner = vec3<i32>((_e409 & 1i), ((_e411 >> u32(1i)) & 1i), (_e415 >> u32(2i)));
            let _e419 = part;
            let _e422 = part;
            let _e423 = corner;
            share = mix((vec3(1f) - _e419), _e422, vec3<f32>(_e423));
            let _e427 = share[0u];
            let _e429 = share[1u];
            let _e432 = share[2u];
            weight = ((_e427 * _e429) * _e432);
            let _e434 = weight;
            if (_e434 < 0.0001f) {
                continue;
            }
            let _e436 = low_1;
            let _e437 = corner;
            let _e439 = count_1;
            at_2 = min((_e436 + _e437), (_e439 - vec3(1i)));
            let _e444 = at_2[2u];
            let _e446 = count_1[1u];
            let _e449 = at_2[1u];
            let _e452 = count_1[0u];
            let _e455 = at_2[0u];
            index = ((((_e444 * _e446) + _e449) * _e452) + _e455);
            let _e457 = index;
            let _e458 = columns;
            x_1 = ((_e457 - (i32(floor((f32(_e457) / f32(_e458)))) * _e458)) * 8i);
            let _e470 = unnamed_1.bakedLight[1i][3u];
            let _e472 = index;
            let _e473 = columns;
            y_1 = (i32(_e470) + ((_e472 / _e473) * 9i));
            let _e479 = unnamed_1.bakedLight[1i];
            let _e481 = at_2;
            let _e483 = spacing;
            probe = (_e479.xyz + (vec3<f32>(_e481) * _e483));
            let _e486 = probe;
            let _e487 = world_1;
            param_27 = (_e486 - _e487);
            let _e489 = (*n_4);
            param_28 = _e489;
            let _e490 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
            let _e491 = (*n_4);
            facing = ((0.5f * dot(_e490, _e491)) + 0.5f);
            let _e495 = facing;
            let _e496 = facing;
            let _e499 = weight;
            weight = (_e499 * ((_e495 * _e496) + 0.05f));
            let _e501 = from_;
            let _e502 = probe;
            away_1 = (_e501 - _e502);
            let _e504 = away_1;
            range = length(_e504);
            let _e506 = x_1;
            let _e508 = y_1;
            let _e514 = away_1;
            param_29 = _e514;
            let _e515 = (*n_4);
            param_30 = _e515;
            let _e516 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
            param_31 = _e516;
            let _e517 = octahedral_u0028_vf3_u003b((&param_31));
            tile = ((vec2<f32>(f32(_e506), f32((_e508 + 1i))) + vec2(1f)) + (_e517 * 6f));
            let _e522 = unnamed_1.bakedLight[0i];
            let _e524 = tile;
            let _e526 = textureDimensions(environmentMapTexture, 0i);
            let _e530 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e522.xy + _e524) / vec2<f32>(vec2<i32>(_e526))), 0f);
            moments = _e530.xy;
            let _e532 = range;
            let _e534 = moments[0u];
            if (_e532 > _e534) {
                let _e537 = moments[1u];
                let _e539 = moments[0u];
                let _e541 = moments[0u];
                variance = abs((_e537 - (_e539 * _e541)));
                let _e545 = range;
                let _e547 = moments[0u];
                past = (_e545 - _e547);
                let _e549 = variance;
                let _e550 = variance;
                let _e551 = past;
                let _e552 = past;
                seen = (_e549 / max((_e550 + (_e551 * _e552)), 0.00000001f));
                let _e557 = seen;
                let _e558 = seen;
                let _e560 = seen;
                let _e563 = weight;
                weight = (_e563 * max(((_e557 * _e558) * _e560), 0.0001f));
            }
            let _e565 = x_1;
            param_32 = (_e565 + 3i);
            let _e567 = y_1;
            param_33 = _e567;
            let _e568 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_32), (&param_33));
            if (_e568.x < 0.5f) {
                let _e571 = weight;
                weight = (_e571 * 0.001f);
            }
            let _e573 = weight;
            let _e574 = x_1;
            param_34 = _e574;
            let _e575 = y_1;
            param_35 = _e575;
            let _e576 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_34), (&param_35));
            let _e577 = across;
            let _e579 = x_1;
            param_36 = (_e579 + 1i);
            let _e581 = y_1;
            param_37 = _e581;
            let _e582 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_36), (&param_37));
            let _e583 = across;
            let _e585 = x_1;
            param_38 = (_e585 + 2i);
            let _e587 = y_1;
            param_39 = _e587;
            let _e588 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_38), (&param_39));
            let _e589 = across;
            let _e594 = light_3;
            light_3 = (_e594 + (max(vec3<f32>(dot(_e576, _e577), dot(_e582, _e583), dot(_e588, _e589)), vec3<f32>(0f, 0f, 0f)) * _e573));
            let _e596 = weight;
            let _e597 = total;
            total = (_e597 + _e596);
            continue;
        } else {
            break;
        }
        continuing {
            let _e599 = i_3;
            i_3 = (_e599 + 1i);
        }
    }
    let _e601 = light_3;
    let _e602 = total;
    let _e605 = (_e601 / vec3(max(_e602, 0.000000000001f)));
    let _e606 = inside_3;
    return vec4<f32>(_e605.x, _e605.y, _e605.z, _e606);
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

    let _e292 = lightmapCoord_1[2u];
    chart = i32((_e292 + 0.5f));
    let _e298 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e298);
    let _e300 = chart;
    let _e301 = width;
    let _e312 = unnamed_1.bakedLight[2i][3u];
    let _e314 = chart;
    let _e315 = width;
    param_40 = (_e300 - (i32(floor((f32(_e300) / f32(_e301)))) * _e301));
    param_41 = (i32(_e312) + (_e314 / _e315));
    let _e318 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_40), (&param_41));
    place = _e318;
    let _e321 = unnamed_1.bakedLight[0i];
    let _e323 = place;
    let _e328 = lightmapCoord_1;
    let _e331 = place;
    at_3 = (((_e321.xy + _e323.xy) + vec2(0.5f)) + (clamp(_e328.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e331.zw - vec2(1f))));
    let _e337 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e337));
    let _e340 = at_3;
    let _e341 = size_2;
    let _e343 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e340 / _e341), 0f);
    light_4 = _e343.xyz;
    let _e345 = at_3;
    let _e349 = unnamed_1.bakedLight[0i][3u];
    let _e352 = size_2;
    let _e354 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e345 + vec2<f32>(0f, _e349)) / _e352), 0f);
    from_1 = _e354.xyz;
    let _e356 = from_1;
    let _e357 = surfaceNormal_1;
    param_42 = _e357;
    let _e358 = (*n_5);
    param_43 = _e358;
    let _e359 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    flatLight = (1f + max(dot(_e356, _e359), 0f));
    let _e363 = light_4;
    let _e364 = from_1;
    let _e365 = (*n_5);
    let _e368 = flatLight;
    return (_e363 * clamp(((1f + dot(_e364, _e365)) / _e368), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var phi_5133_: bool;

    phi_5133_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e288 = unnamed_1.bakedLight[0i][2u];
        phi_5133_ = (_e288 < 0.5f);
    }
    let _e291 = phi_5133_;
    if _e291 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e294 = unnamed_1.skyLight[1i];
    let _e295 = _e294.xyz;
    let _e301 = lightmapCoord_1[2u];
    if (_e301 > -0.5f) {
        let _e303 = (*n_6);
        param_44 = _e303;
        let _e304 = lightmapLight_u0028_vf3_u003b((&param_44));
        local_10 = vec4<f32>(_e304.x, _e304.y, _e304.z, 1f);
    } else {
        let _e309 = (*n_6);
        param_45 = _e309;
        let _e310 = (*v_3);
        param_46 = _e310;
        let _e311 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
        local_10 = _e311;
    }
    let _e312 = local_10;
    return (vec4<f32>(_e295.x, _e295.y, _e295.z, 1f) * _e312);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4615_: bool;

    phi_4615_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e282 = unnamed_1.reflectionData[3i][0u];
        phi_4615_ = (_e282 < 0.5f);
    }
    let _e285 = phi_4615_;
    if _e285 {
        return 1f;
    }
    let _e286 = gl_FragCoord_1;
    let _e289 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e286.xy), 0i);
    return _e289.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e280 = (*ndc_1);
    uv_3 = ((_e280.xy * 0.5f) + vec2(0.5f));
    let _e286 = uv_3[1u];
    uv_3[1u] = (1f - _e286);
    let _e289 = uv_3;
    return _e289;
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
    var phi_4015_: bool;
    var phi_4022_: bool;
    var phi_4030_: bool;
    var phi_4037_: bool;
    var phi_4170_: bool;
    var phi_4191_: bool;

    let _e335 = unnamed_1.reflectionData[0i];
    settings = _e335;
    let _e338 = unnamed_1.reflectionData[1i];
    history = _e338;
    phi_4015_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e343 = unnamed_1.reflectionData[3i][1u];
        phi_4015_ = (_e343 < 0.5f);
    }
    let _e346 = phi_4015_;
    phi_4022_ = _e346;
    if !(_e346) {
        let _e349 = history[2u];
        phi_4022_ = (_e349 < 0.5f);
    }
    let _e352 = phi_4022_;
    phi_4030_ = _e352;
    if !(_e352) {
        let _e354 = (*roughness_3);
        let _e356 = history[0u];
        phi_4030_ = (_e354 >= _e356);
    }
    let _e359 = phi_4030_;
    phi_4037_ = _e359;
    if !(_e359) {
        let _e362 = settings[0u];
        phi_4037_ = (_e362 <= 0f);
    }
    let _e365 = phi_4037_;
    if _e365 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e366 = (*v_4);
    let _e368 = (*n_7);
    r_1 = reflect(-(_e366), _e368);
    let _e371 = history[0u];
    let _e374 = history[0u];
    let _e375 = (*roughness_3);
    let _e378 = r_1;
    let _e379 = (*v_4);
    fade = ((1f - smoothstep((0.7f * _e371), _e374, _e375)) * (1f - smoothstep(0.55f, 0.9f, dot(_e378, _e379))));
    let _e384 = fade;
    if (_e384 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e387 = settings[1u];
    reach_1 = _e387;
    let _e389 = settings[3u];
    thickness = _e389;
    let _e391 = settings[2u];
    steps = i32(_e391);
    let _e394 = unnamed.camera;
    let _e396 = world_1;
    eyeDistance = distance(_e394.xyz, _e396);
    let _e398 = world_1;
    let _e399 = (*n_7);
    let _e400 = eyeDistance;
    start = (_e398 + (_e399 * max(0.01f, (0.002f * _e400))));
    let _e407 = unnamed_1.reflectionMatrices[0i];
    let _e408 = start;
    origin = (_e407 * vec4<f32>(_e408.x, _e408.y, _e408.z, 1f));
    let _e416 = unnamed_1.reflectionMatrices[0i];
    let _e417 = r_1;
    along = (_e416 * vec4<f32>(_e417.x, _e417.y, _e417.z, 0f));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e423 = k;
        if (_e423 <= 64i) {
            let _e425 = k;
            let _e426 = steps;
            if (_e425 > _e426) {
                break;
            }
            let _e428 = k;
            let _e430 = steps;
            f_1 = (f32(_e428) / f32(_e430));
            let _e433 = reach_1;
            let _e434 = f_1;
            let _e436 = f_1;
            t_1 = ((_e433 * _e434) * _e436);
            let _e438 = origin;
            let _e439 = along;
            let _e440 = t_1;
            clip = (_e438 + (_e439 * _e440));
            let _e444 = clip[3u];
            if (_e444 <= 0f) {
                break;
            }
            let _e446 = clip;
            let _e449 = clip[3u];
            ndc_2 = (_e446.xyz / vec3(_e449));
            let _e452 = ndc_2;
            let _e456 = any((abs(_e452.xy) > vec2<f32>(1f, 1f)));
            phi_4170_ = _e456;
            if !(_e456) {
                let _e459 = ndc_2[2u];
                phi_4170_ = (_e459 > 1f);
            }
            let _e462 = phi_4170_;
            if _e462 {
                break;
            }
            let _e463 = ndc_2;
            param_47 = _e463;
            let _e464 = historyUV_u0028_vf3_u003b((&param_47));
            let _e465 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e464, 0f);
            d_3 = _e465.x;
            let _e467 = d_3;
            let _e468 = (_e467 < 0.9999998f);
            phi_4191_ = _e468;
            if _e468 {
                let _e469 = d_3;
                let _e471 = ndc_2[2u];
                phi_4191_ = (_e469 < _e471);
            }
            let _e474 = phi_4191_;
            if _e474 {
                let _e477 = unnamed_1.reflectionMatrices[1i];
                let _e478 = ndc_2;
                let _e479 = _e478.xy;
                let _e480 = d_3;
                h_1 = (_e477 * vec4<f32>(_e479.x, _e479.y, _e480, 1f));
                let _e486 = unnamed.camera;
                let _e488 = start;
                let _e489 = r_1;
                let _e490 = t_1;
                let _e495 = unnamed.camera;
                let _e497 = h_1;
                let _e500 = h_1[3u];
                gap_1 = (distance(_e486.xyz, (_e488 + (_e489 * _e490))) - distance(_e495.xyz, (_e497.xyz / vec3(_e500))));
                let _e505 = gap_1;
                let _e506 = thickness;
                let _e507 = t_1;
                let _e508 = last_1;
                if (_e505 < (_e506 + (_e507 - _e508))) {
                    let _e512 = t_1;
                    found = _e512;
                    break;
                }
            }
            let _e513 = t_1;
            last_1 = _e513;
            continue;
        } else {
            break;
        }
        continuing {
            let _e514 = k;
            k = (_e514 + 1i);
        }
    }
    let _e516 = found;
    if (_e516 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e518 = last_1;
    lo_2 = _e518;
    let _e519 = found;
    hi_2 = _e519;
    k_1 = 0i;
    loop {
        let _e520 = k_1;
        if (_e520 < 6i) {
            let _e522 = lo_2;
            let _e523 = hi_2;
            mid = (0.5f * (_e522 + _e523));
            let _e526 = origin;
            let _e527 = along;
            let _e528 = mid;
            clip_1 = (_e526 + (_e527 * _e528));
            let _e531 = clip_1;
            let _e534 = clip_1[3u];
            ndc_3 = (_e531.xyz / vec3(_e534));
            let _e537 = ndc_3;
            param_48 = _e537;
            let _e538 = historyUV_u0028_vf3_u003b((&param_48));
            let _e539 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e538, 0f);
            d_4 = _e539.x;
            let _e541 = d_4;
            let _e543 = ndc_3[2u];
            if (_e541 < _e543) {
                let _e545 = mid;
                hi_2 = _e545;
            } else {
                let _e546 = mid;
                lo_2 = _e546;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e547 = k_1;
            k_1 = (_e547 + 1i);
        }
    }
    let _e549 = origin;
    let _e550 = along;
    let _e551 = hi_2;
    clip_2 = (_e549 + (_e550 * _e551));
    let _e554 = clip_2;
    let _e557 = clip_2[3u];
    ndc_4 = (_e554.xyz / vec3(_e557));
    let _e560 = ndc_4;
    param_49 = _e560;
    let _e561 = historyUV_u0028_vf3_u003b((&param_49));
    uv_4 = _e561;
    let _e562 = uv_4;
    let _e563 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e562, 0f);
    d_5 = _e563.x;
    let _e565 = d_5;
    if (_e565 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e569 = unnamed_1.reflectionMatrices[1i];
    let _e570 = ndc_4;
    let _e571 = _e570.xy;
    let _e572 = d_5;
    h_2 = (_e569 * vec4<f32>(_e571.x, _e571.y, _e572, 1f));
    let _e577 = h_2;
    let _e580 = h_2[3u];
    hit_1 = (_e577.xyz / vec3(_e580));
    let _e585 = unnamed_1.reflectionMatrices[2i];
    let _e586 = hit_1;
    before = (_e585 * vec4<f32>(_e586.x, _e586.y, _e586.z, 1f));
    let _e593 = before[3u];
    if (_e593 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e595 = before;
    let _e598 = before[3u];
    previous = (_e595.xyz / vec3(_e598));
    let _e601 = previous;
    if any((abs(_e601.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e606 = previous;
    param_50 = _e606;
    let _e607 = historyUV_u0028_vf3_u003b((&param_50));
    back = _e607;
    let _e608 = back;
    let _e609 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e608, 0f);
    pd = _e609.x;
    let _e611 = pd;
    if (_e611 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e615 = unnamed_1.reflectionMatrices[3i];
    let _e616 = previous;
    let _e617 = _e616.xy;
    let _e618 = pd;
    ph = (_e615 * vec4<f32>(_e617.x, _e617.y, _e618, 1f));
    let _e623 = thickness;
    let _e626 = unnamed.camera;
    let _e628 = hit_1;
    tolerance = max((0.5f * _e623), (0.02f * distance(_e626.xyz, _e628)));
    let _e632 = ph;
    let _e635 = ph[3u];
    let _e638 = hit_1;
    let _e640 = tolerance;
    if (distance((_e632.xyz / vec3(_e635)), _e638) > _e640) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e642 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e642));
    let _e645 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e645));
    let _e650 = back;
    let _e651 = size_3;
    let _e654 = limit_1;
    let _e656 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e650, (vec2(0.5f) / _e651), _e654), 0f);
    c_6 = _e656.xyz;
    let _e658 = (*roughness_3);
    let _e659 = (*roughness_3);
    let _e661 = hi_2;
    let _e664 = unnamed.camera;
    let _e666 = hit_1;
    spread = min((((_e658 * _e659) * _e661) / max(distance(_e664.xyz, _e666), 0.1f)), 0.05f);
    let _e671 = spread;
    let _e673 = size_3[1u];
    if ((_e671 * _e673) >= 1f) {
        let _e676 = spread;
        let _e678 = size_3[1u];
        let _e681 = size_3[0u];
        let _e683 = spread;
        o = vec2<f32>(((_e676 * _e678) / _e681), _e683);
        let _e685 = back;
        let _e686 = o;
        let _e688 = size_3;
        let _e691 = limit_1;
        let _e693 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e685 + _e686), (vec2(0.5f) / _e688), _e691), 0f);
        let _e695 = c_6;
        c_6 = (_e695 + _e693.xyz);
        let _e697 = back;
        let _e698 = o;
        let _e700 = size_3;
        let _e703 = limit_1;
        let _e705 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e697 - _e698), (vec2(0.5f) / _e700), _e703), 0f);
        let _e707 = c_6;
        c_6 = (_e707 + _e705.xyz);
        let _e709 = back;
        let _e711 = o[0u];
        let _e713 = o[1u];
        let _e717 = size_3;
        let _e720 = limit_1;
        let _e722 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e709 + vec2<f32>(_e711, -(_e713))), (vec2(0.5f) / _e717), _e720), 0f);
        let _e724 = c_6;
        c_6 = (_e724 + _e722.xyz);
        let _e726 = back;
        let _e728 = o[0u];
        let _e731 = o[1u];
        let _e734 = size_3;
        let _e737 = limit_1;
        let _e739 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e726 + vec2<f32>(-(_e728), _e731)), (vec2(0.5f) / _e734), _e737), 0f);
        let _e741 = c_6;
        c_6 = (_e741 + _e739.xyz);
        let _e743 = c_6;
        c_6 = (_e743 * 0.2f);
    }
    let _e746 = surfaceMode[1u];
    if (_e746 < 0.5f) {
        let _e748 = c_6;
        param_51 = _e748;
        let _e749 = srgbToLinear_u0028_vf3_u003b((&param_51));
        c_6 = _e749;
    }
    let _e752 = unnamed.sun[3u];
    let _e754 = c_6;
    c_6 = (_e754 / vec3(max(_e752, 0.000001f)));
    let _e757 = uv_4;
    let _e758 = uv_4;
    let _e762 = back;
    let _e763 = back;
    edge_1 = min(min(_e757, (vec2(1f) - _e758)), min(_e762, (vec2(1f) - _e763)));
    let _e768 = fade;
    let _e770 = edge_1[0u];
    let _e772 = edge_1[1u];
    confidence = (_e768 * smoothstep(0f, 0.06f, min(_e770, _e772)));
    let _e776 = hi_2;
    let _e777 = reach_1;
    let _e781 = confidence;
    confidence = (_e781 * (1f - smoothstep(0.75f, 1f, (_e776 / _e777))));
    let _e783 = c_6;
    let _e784 = max(_e783, vec3<f32>(0f, 0f, 0f));
    let _e785 = confidence;
    let _e787 = settings[0u];
    return vec4<f32>(_e784.x, _e784.y, _e784.z, (_e785 * _e787));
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

    let _e348 = unnamed_1.localLights[0i][1u];
    intensity = _e348;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e349 = (*n_8);
    param_52 = _e349;
    let _e350 = (*v_5);
    param_53 = _e350;
    let _e351 = (*roughness_4);
    param_54 = _e351;
    let _e352 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_52), (&param_53), (&param_54));
    traced = _e352;
    let _e353 = screenOcclusion_u0028_();
    let _e354 = (*ao_1);
    (*ao_1) = (_e354 * _e353);
    let _e356 = (*n_8);
    param_55 = _e356;
    let _e357 = (*v_5);
    param_56 = _e357;
    let _e358 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
    baked = _e358;
    let _e359 = intensity;
    if (_e359 < 0f) {
        let _e361 = baked;
        let _e364 = baked[3u];
        let _e367 = (*base_2);
        let _e369 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e361.xyz, vec3(_e364)) * _e367) * (1f - _e369));
        let _e373 = traced[3u];
        if (_e373 > 0f) {
            let _e375 = (*n_8);
            let _e376 = (*v_5);
            nv = clamp(dot(_e375, _e376), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e379 = (*roughness_4);
            let _e380 = c0_;
            let _e382 = c1_;
            q_1 = ((_e380 * _e379) + _e382);
            let _e385 = q_1[0u];
            let _e387 = q_1[0u];
            let _e389 = nv;
            let _e394 = q_1[0u];
            let _e397 = q_1[1u];
            a004_ = ((min((_e385 * _e387), exp2((-9.28f * _e389))) * _e394) + _e397);
            let _e399 = a004_;
            let _e401 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e399) + _e401.zw);
            let _e404 = traced;
            let _e407 = traced[3u];
            let _e409 = (*base_2);
            let _e410 = (*metallic_1);
            let _e414 = ab[0u];
            let _e417 = ab[1u];
            let _e421 = (*ao_1);
            (*reflection_1) = (((_e404.xyz * _e407) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e409, vec3(_e410)) * _e414) + vec3(_e417))) * _e421);
        }
        let _e423 = ambient;
        let _e424 = (*ao_1);
        let _e426 = (*reflection_1);
        return ((_e423 * _e424) + _e426);
    }
    let _e431 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e431, 1f);
    let _e433 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e433));
    let _e436 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e436).x) / 6f);
    let _e444 = unnamed_1.bakedLight[3i][3u];
    if (_e444 > 0f) {
        let _e449 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e449;
        let _e450 = textureDimensions(environmentMapTexture, 0i);
        let _e453 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e450)) / vec2(_e453));
    }
    let _e456 = (*v_5);
    let _e458 = (*n_8);
    r_2 = reflect(-(_e456), _e458);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e463 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e463);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e465 = i_4;
        if (_e465 < 4i) {
            let _e467 = i_4;
            let _e468 = probes;
            let _e470 = rest;
            if ((_e467 >= _e468) || (_e470 <= 0f)) {
                break;
            }
            let _e473 = i_4;
            param_57 = _e473;
            let _e474 = world_1;
            param_58 = _e474;
            let _e475 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e476 = rest;
            w = min(_e475, _e476);
            let _e478 = w;
            if (_e478 <= 0f) {
                continue;
            }
            let _e480 = w;
            let _e481 = i_4;
            let _e487 = unnamed_1.reflectionData[(5i + (2i * _e481))][3u];
            scale = (_e480 * _e487);
            let _e489 = scale;
            let _e490 = i_4;
            param_59 = _e490;
            let _e491 = world_1;
            param_60 = _e491;
            let _e492 = r_2;
            param_61 = _e492;
            let _e493 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e493;
            let _e494 = pitch_3;
            param_63 = _e494;
            let _e495 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e496 = i_4;
            param_64 = _e495;
            param_65 = f32((_e496 + 1i));
            let _e499 = (*roughness_4);
            param_66 = _e499;
            let _e500 = grid_2;
            param_67 = _e500;
            let _e501 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e503 = prefiltered;
            prefiltered = (_e503 + (_e501 * _e489));
            let _e505 = scale;
            let _e506 = (*n_8);
            param_68 = _e506;
            let _e507 = pitch_3;
            param_69 = _e507;
            let _e508 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e509 = i_4;
            param_70 = _e508;
            param_71 = f32((_e509 + 1i));
            let _e512 = grid_2;
            param_72 = _e512;
            let _e513 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e515 = irradianceOverPi;
            irradianceOverPi = (_e515 + (_e513 * _e505));
            let _e517 = w;
            let _e518 = rest;
            rest = (_e518 - _e517);
            continue;
        } else {
            break;
        }
        continuing {
            let _e520 = i_4;
            i_4 = (_e520 + 1i);
        }
    }
    let _e522 = rest;
    if (_e522 > 0f) {
        let _e524 = rest;
        let _e525 = intensity;
        let _e527 = r_2;
        param_73 = _e527;
        let _e528 = pitch_3;
        param_74 = _e528;
        let _e529 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e529;
        param_76 = 0f;
        let _e530 = (*roughness_4);
        param_77 = _e530;
        let _e531 = grid_2;
        param_78 = _e531;
        let _e532 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e534 = prefiltered;
        prefiltered = (_e534 + (_e532 * (_e524 * _e525)));
        let _e536 = rest;
        let _e537 = intensity;
        let _e539 = (*n_8);
        param_79 = _e539;
        let _e540 = pitch_3;
        param_80 = _e540;
        let _e541 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e541;
        param_82 = 0f;
        let _e542 = grid_2;
        param_83 = _e542;
        let _e543 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e545 = irradianceOverPi;
        irradianceOverPi = (_e545 + (_e543 * (_e536 * _e537)));
    }
    let _e548 = baked[3u];
    if (_e548 > 0f) {
        let _e550 = baked;
        let _e553 = irradianceOverPi;
        dark = min(1f, (dot(_e550.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e553, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e558 = dark;
        let _e560 = baked[3u];
        let _e562 = prefiltered;
        prefiltered = (_e562 * mix(1f, _e558, _e560));
        let _e564 = irradianceOverPi;
        let _e565 = baked;
        let _e568 = baked[3u];
        irradianceOverPi = mix(_e564, _e565.xyz, vec3(_e568));
    }
    let _e571 = prefiltered;
    let _e572 = traced;
    let _e575 = traced[3u];
    prefiltered = mix(_e571, _e572.xyz, vec3(_e575));
    let _e578 = (*n_8);
    let _e579 = (*v_5);
    let _e582 = (*roughness_4);
    param_84 = vec2<f32>(clamp(dot(_e578, _e579), 0f, 1f), _e582);
    let _e584 = pitch_3;
    param_85 = _e584;
    let _e585 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e585;
    let _e586 = lut;
    let _e588 = grid_2;
    let _e590 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e586 + vec2<f32>(0f, 7f)) / _e588), 0f);
    ab_1 = _e590.xy;
    let _e592 = (*base_2);
    let _e593 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e592, vec3(_e593));
    let _e596 = f0_;
    let _e598 = ab_1[0u];
    let _e601 = ab_1[1u];
    f_2 = ((_e596 * _e598) + vec3(_e601));
    let _e604 = (*ao_1);
    let _e605 = prefiltered;
    let _e607 = f_2;
    (*reflection_1) = ((_e605 * _e604) * _e607);
    let _e609 = (*reflection_1);
    let _e610 = (*ao_1);
    let _e611 = irradianceOverPi;
    let _e613 = (*base_2);
    let _e615 = (*metallic_1);
    let _e618 = f_2;
    return (_e609 + ((((_e611 * _e610) * _e613) * (1f - _e615)) * (vec3(1f) - _e618)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e279 = (*index_1);
    let _e281 = (*index_1);
    let _e285 = textureLoad(localLightDataTexture, vec2<i32>((_e279 & 255i), (_e281 >> u32(8i))), 0i);
    return _e285;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;
    var param_89: i32;

    let _e287 = unnamed_1.localLights[0i][0u];
    let _e290 = (*tile_1);
    at_4 = ((4i * i32(_e287)) + (4i * _e290));
    let _e293 = at_4;
    param_86 = _e293;
    let _e294 = lightTexel_u0028_i1_u003b((&param_86));
    let _e295 = at_4;
    param_87 = (_e295 + 1i);
    let _e297 = lightTexel_u0028_i1_u003b((&param_87));
    let _e298 = at_4;
    param_88 = (_e298 + 2i);
    let _e300 = lightTexel_u0028_i1_u003b((&param_88));
    let _e301 = at_4;
    param_89 = (_e301 + 3i);
    let _e303 = lightTexel_u0028_i1_u003b((&param_89));
    return mat4x4<f32>(vec4<f32>(_e294.x, _e294.y, _e294.z, _e294.w), vec4<f32>(_e297.x, _e297.y, _e297.z, _e297.w), vec4<f32>(_e300.x, _e300.y, _e300.z, _e300.w), vec4<f32>(_e303.x, _e303.y, _e303.z, _e303.w));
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
    var local_11: i32;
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
    var phi_3116_: bool;
    var phi_3127_: bool;

    let _e313 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e313));
    let _e317 = size_4[0u];
    tile_2 = vec2((_e317 / 6f));
    let _e320 = (*setting);
    slot = (i32(_e320) - 1i);
    let _e324 = size_4[1u];
    let _e326 = tile_2[1u];
    rows = i32(((_e324 / _e326) + 0.5f));
    let _e330 = (*distanceToLight);
    let _e333 = tile_2[0u];
    footprint = ((2f * _e330) / _e333);
    let _e335 = (*spot);
    if _e335 {
        let _e336 = (*outerCos);
        let _e337 = (*outerCos);
        let _e342 = (*outerCos);
        let _e346 = footprint;
        footprint = (_e346 * min(1f, (sqrt(max(0f, (1f - (_e336 * _e337)))) / max(0.001f, _e342))));
    }
    let _e348 = surfaceNormal_1;
    param_90 = _e348;
    param_91 = vec3<f32>(0f, 1f, 0f);
    let _e349 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_90), (&param_91));
    normal = _e349;
    let _e350 = normal;
    let _e351 = (*l);
    nl = dot(_e350, _e351);
    let _e353 = nl;
    if (_e353 < 0f) {
        let _e355 = normal;
        normal = -(_e355);
    }
    let _e357 = world_1;
    let _e358 = footprint;
    let _e359 = normal;
    let _e360 = nl;
    let _e361 = nl;
    let _e367 = (*l);
    receiver = (_e357 + (((_e359 * sqrt(max(0f, (1f - (_e360 * _e361))))) + (_e367 * 0.125f)) * _e358));
    let _e372 = (*spot);
    if _e372 {
        local_11 = 0i;
    } else {
        let _e373 = receiver;
        let _e374 = (*position);
        param_92 = (_e373 - _e374);
        let _e376 = pointFace_u0028_vf3_u003b((&param_92));
        local_11 = _e376;
    }
    let _e377 = local_11;
    face_3 = _e377;
    let _e378 = slot;
    let _e379 = rows;
    let _e381 = face_3;
    let _e383 = slot;
    let _e384 = rows;
    cell_1 = vec2<i32>(((_e378 / _e379) + _e381), (_e383 - (i32(floor((f32(_e383) / f32(_e384)))) * _e384)));
    let _e394 = cell_1[1u];
    let _e397 = cell_1[0u];
    param_93 = ((6i * _e394) + _e397);
    let _e399 = localShadowMatrix_u0028_i1_u003b((&param_93));
    let _e400 = receiver;
    clip_3 = (_e399 * vec4<f32>(_e400.x, _e400.y, _e400.z, 1f));
    let _e407 = clip_3[3u];
    if (_e407 <= 0f) {
        return 1f;
    }
    let _e409 = clip_3;
    let _e412 = clip_3[3u];
    p_5 = (_e409.xyz / vec3(_e412));
    let _e416 = p_5[2u];
    let _e417 = (_e416 < 0f);
    phi_3116_ = _e417;
    if !(_e417) {
        let _e420 = p_5[2u];
        phi_3116_ = (_e420 > 1f);
    }
    let _e423 = phi_3116_;
    phi_3127_ = _e423;
    if !(_e423) {
        let _e425 = p_5;
        phi_3127_ = any((abs(_e425.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e431 = phi_3127_;
    if _e431 {
        return 1f;
    }
    let _e432 = p_5;
    uv_5 = ((_e432.xy * 0.5f) + vec2(0.5f));
    let _e438 = uv_5[1u];
    uv_5[1u] = (1f - _e438);
    let _e441 = uv_5;
    let _e442 = tile_2;
    texel_1 = ((_e441 * _e442) - vec2(0.5f));
    let _e446 = texel_1;
    first_1 = (floor(_e446) + vec2(0.5f));
    let _e450 = tile_2;
    let _e451 = cell_1;
    origin_1 = (_e450 * vec2<f32>(_e451));
    let _e454 = origin_1;
    let _e455 = first_1;
    let _e456 = tile_2;
    let _e461 = size_4;
    lo_3 = ((_e454 + clamp(_e455, vec2<f32>(0.5f, 0.5f), (_e456 - vec2(0.5f)))) / _e461);
    let _e463 = origin_1;
    let _e464 = first_1;
    let _e467 = tile_2;
    let _e472 = size_4;
    hi_3 = ((_e463 + clamp((_e464 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e467 - vec2(0.5f)))) / _e472);
    let _e474 = texel_1;
    f_3 = fract(_e474);
    let _e477 = p_5[2u];
    z = (_e477 - 0.0000005f);
    let _e479 = z;
    let _e480 = lo_3;
    let _e481 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e480, 0f);
    a_2 = step(_e479, _e481.x);
    let _e484 = z;
    let _e486 = hi_3[0u];
    let _e488 = lo_3[1u];
    let _e490 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e486, _e488), 0f);
    b = step(_e484, _e490.x);
    let _e493 = z;
    let _e495 = lo_3[0u];
    let _e497 = hi_3[1u];
    let _e499 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e495, _e497), 0f);
    c_7 = step(_e493, _e499.x);
    let _e502 = z;
    let _e503 = hi_3;
    let _e504 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e503, 0f);
    d_6 = step(_e502, _e504.x);
    let _e507 = a_2;
    let _e508 = b;
    let _e510 = f_3[0u];
    let _e512 = c_7;
    let _e513 = d_6;
    let _e515 = f_3[0u];
    let _e518 = f_3[1u];
    let _e520 = (*setting);
    return mix(mix(mix(_e507, _e508, _e510), mix(_e512, _e513, _e515), _e518), 1f, fract(_e520));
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
    var local_12: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e302 = (*v_6);
    let _e303 = (*l_1);
    param_94 = (_e302 + _e303);
    let _e305 = (*n_9);
    param_95 = _e305;
    let _e306 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_94), (&param_95));
    h_3 = _e306;
    let _e307 = (*n_9);
    let _e308 = (*l_1);
    nl_1 = clamp(dot(_e307, _e308), 0f, 1f);
    let _e311 = (*n_9);
    let _e312 = (*v_6);
    nv_1 = clamp(dot(_e311, _e312), 0f, 1f);
    let _e315 = (*n_9);
    let _e316 = h_3;
    nh = clamp(dot(_e315, _e316), 0f, 1f);
    let _e319 = (*v_6);
    let _e320 = h_3;
    vh = clamp(dot(_e319, _e320), 0f, 1f);
    let _e323 = (*roughness_5);
    let _e324 = (*roughness_5);
    alpha = (_e323 * _e324);
    let _e326 = alpha;
    let _e327 = alpha;
    a2_ = (_e326 * _e327);
    let _e329 = nh;
    let _e330 = nh;
    let _e333 = a2_;
    let _e334 = nh;
    let _e336 = nh;
    f_4 = ((1f - (_e329 * _e330)) + ((_e333 * _e334) * _e336));
    let _e339 = a2_;
    let _e340 = f_4;
    let _e342 = f_4;
    distribution = (_e339 / ((3.1415927f * _e340) * _e342));
    let _e345 = nl_1;
    let _e346 = nv_1;
    let _e347 = nv_1;
    let _e349 = a2_;
    let _e352 = a2_;
    let _e356 = nv_1;
    let _e357 = nl_1;
    let _e358 = nl_1;
    let _e360 = a2_;
    let _e363 = a2_;
    smith = ((_e345 * sqrt((((_e346 * _e347) * (1f - _e349)) + _e352))) + (_e356 * sqrt((((_e357 * _e358) * (1f - _e360)) + _e363))));
    let _e368 = smith;
    if (_e368 > 0f) {
        let _e370 = (*highlight);
        let _e371 = distribution;
        let _e373 = smith;
        local_12 = ((_e370 * _e371) * (0.5f / _e373));
    } else {
        local_12 = 0f;
    }
    let _e376 = local_12;
    specular = _e376;
    let _e377 = vh;
    schlick = pow((1f - _e377), 5f);
    let _e380 = (*base_3);
    let _e383 = specular;
    let _e385 = schlick;
    dielectric = mix((_e380 / vec3(3.1415927f)), vec3(_e383), vec3((0.04f + (0.96f * _e385))));
    let _e390 = (*base_3);
    let _e391 = schlick;
    let _e394 = specular;
    metal = (mix(_e390, vec3<f32>(1f, 1f, 1f), vec3(_e391)) * _e394);
    let _e396 = nl_1;
    let _e398 = dielectric;
    let _e399 = metal;
    let _e400 = (*metallic_2);
    return (mix(_e398, _e399, vec3(_e400)) * (3.1415927f * _e396));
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
    var q_2: vec3<f32>;
    var gap_2: f32;
    var phi_1448_: bool;
    var phi_1494_: bool;
    var phi_1626_: bool;
    var phi_1633_: bool;

    let _e311 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e311;
    let _e312 = reach_2;
    let _e314 = (NO_CONTACT_SHADOWS || (_e312 <= 0f));
    phi_1448_ = _e314;
    if !(_e314) {
        let _e316 = (*n_10);
        let _e317 = (*l_2);
        phi_1448_ = (dot(_e316, _e317) <= 0f);
    }
    let _e321 = phi_1448_;
    if _e321 {
        return 1f;
    }
    let _e322 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e322));
    let _e326 = unnamed_1.cameraViewProjection;
    let _e327 = (*p_6);
    origin_2 = (_e326 * vec4<f32>(_e327.x, _e327.y, _e327.z, 1f));
    let _e334 = unnamed_1.cameraViewProjection;
    let _e335 = (*l_2);
    let _e336 = reach_2;
    let _e337 = (_e335 * _e336);
    delta = (_e334 * vec4<f32>(_e337.x, _e337.y, _e337.z, 0f));
    let _e343 = origin_2;
    let _e344 = delta;
    end = (_e343 + _e344);
    let _e347 = origin_2[3u];
    let _e348 = (_e347 <= 0f);
    phi_1494_ = _e348;
    if !(_e348) {
        let _e351 = end[3u];
        phi_1494_ = (_e351 <= 0f);
    }
    let _e354 = phi_1494_;
    if _e354 {
        return 1f;
    }
    let _e355 = origin_2;
    let _e358 = origin_2[3u];
    screen = (_e355.xy / vec2(_e358));
    let _e361 = end;
    let _e364 = end[3u];
    let _e367 = screen;
    let _e369 = size_5;
    pixels = length((((_e361.xy / vec2(_e364)) - _e367) * (_e369 * 0.5f)));
    let _e373 = pixels;
    if (_e373 <= 1f) {
        return 1f;
    }
    let _e375 = pixels;
    weight_1 = smoothstep(1f, 4f, _e375);
    let _e377 = (*dpdx_);
    let _e378 = (*dpdy_);
    plane = cross(_e377, _e378);
    let _e380 = plane;
    let _e381 = plane;
    area = dot(_e380, _e381);
    let _e383 = area;
    if (_e383 > 0.00000000000000000001f) {
        let _e385 = plane;
        let _e386 = area;
        local_13 = (_e385 * inverseSqrt(_e386));
    } else {
        let _e389 = (*n_10);
        local_13 = _e389;
    }
    let _e390 = local_13;
    plane = _e390;
    let _e391 = plane;
    let _e392 = (*l_2);
    if (dot(_e391, _e392) < 0f) {
        let _e395 = plane;
        plane = -(_e395);
    }
    let _e397 = reach_2;
    let _e399 = (*dpdx_);
    let _e401 = (*dpdy_);
    clearance = max((0.01f * _e397), (0.1f * min(length(_e399), length(_e401))));
    let _e406 = origin_2;
    let _e408 = unnamed_1.cameraViewProjection;
    let _e409 = plane;
    let _e410 = reach_2;
    let _e412 = (_e409 * (0.02f * _e410));
    start_1 = (_e406 + (_e408 * vec4<f32>(_e412.x, _e412.y, _e412.z, 0f)));
    k_2 = 1i;
    loop {
        let _e419 = k_2;
        if (_e419 <= 8i) {
            let _e421 = k_2;
            t_2 = (f32(_e421) / 8f);
            let _e424 = start_1;
            let _e425 = delta;
            let _e426 = t_2;
            clip_4 = (_e424 + (_e425 * _e426));
            let _e430 = clip_4[3u];
            if (_e430 <= 0f) {
                break;
            }
            let _e432 = clip_4;
            let _e435 = clip_4[3u];
            ndc_5 = (_e432.xyz / vec3(_e435));
            let _e438 = ndc_5;
            let _e442 = any((abs(_e438.xy) > vec2<f32>(1f, 1f)));
            phi_1626_ = _e442;
            if !(_e442) {
                let _e445 = ndc_5[2u];
                phi_1626_ = (_e445 < 0f);
            }
            let _e448 = phi_1626_;
            phi_1633_ = _e448;
            if !(_e448) {
                let _e451 = ndc_5[2u];
                phi_1633_ = (_e451 > 1f);
            }
            let _e454 = phi_1633_;
            if _e454 {
                break;
            }
            let _e455 = ndc_5;
            let _e460 = size_5;
            let _e462 = size_5;
            let _e469 = size_5;
            uv_6 = ((floor(clamp((((_e455.xy * 0.5f) + vec2(0.5f)) * _e460), vec2<f32>(0f, 0f), (_e462 - vec2(1f)))) + vec2(0.5f)) / _e469);
            let _e471 = uv_6;
            center_1 = ((_e471 * 2f) - vec2(1f));
            let _e476 = uv_6[1u];
            uv_6[1u] = (1f - _e476);
            let _e479 = uv_6;
            let _e480 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e479, 0f);
            d_7 = _e480.x;
            let _e482 = d_7;
            let _e484 = ndc_5[2u];
            if (_e482 >= _e484) {
                continue;
            }
            let _e486 = uv_6;
            let _e487 = size_5;
            let _e489 = gl_FragCoord_1;
            offset = ((_e486 * _e487) - _e489.xy);
            let _e493 = gl_FragCoord_1[2u];
            let _e494 = (*depthSlope);
            let _e495 = offset;
            expected = (_e493 + dot(_e494, _e495));
            let _e498 = d_7;
            let _e499 = expected;
            let _e503 = offset[0u];
            let _e507 = offset[1u];
            if (abs((_e498 - _e499)) <= (0.0000004f * ((1f + abs(_e503)) + abs(_e507)))) {
                continue;
            }
            let _e513 = unnamed_1.cameraInverse;
            let _e514 = center_1;
            let _e515 = d_7;
            hit_2 = (_e513 * vec4<f32>(_e514.x, _e514.y, _e515, 1f));
            let _e521 = hit_2[3u];
            let _e522 = hit_2;
            let _e525 = (_e522.xyz / vec3(_e521));
            hit_2[0u] = _e525.x;
            hit_2[1u] = _e525.y;
            hit_2[2u] = _e525.z;
            let _e532 = hit_2;
            let _e534 = (*p_6);
            let _e536 = plane;
            let _e538 = clearance;
            if (dot((_e532.xyz - _e534), _e536) <= _e538) {
                continue;
            }
            let _e540 = (*p_6);
            let _e541 = plane;
            let _e543 = (*l_2);
            let _e544 = t_2;
            let _e547 = reach_2;
            q_2 = (_e540 + (((_e541 * 0.02f) + (_e543 * _e544)) * _e547));
            let _e551 = unnamed.camera;
            let _e553 = q_2;
            let _e556 = unnamed.camera;
            let _e558 = hit_2;
            gap_2 = (distance(_e551.xyz, _e553) - distance(_e556.xyz, _e558.xyz));
            let _e562 = gap_2;
            let _e563 = reach_2;
            let _e566 = gap_2;
            let _e567 = reach_2;
            if ((_e562 > (0.01f * _e563)) && (_e566 < _e567)) {
                let _e570 = k_2;
                let _e574 = weight_1;
                return mix(1f, (f32((_e570 - 1i)) / 8f), _e574);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e576 = k_2;
            k_2 = (_e576 + 1i);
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

    let _e338 = (*i_5);
    let _e341 = unnamed_1.cascadeTexels[_e338];
    texel_2 = _e341;
    let _e344 = unnamed_1.cascadeView[3u];
    count_2 = _e344;
    let _e345 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e345).y);
    let _e351 = unnamed_1.cascadeSettings[1u];
    let _e352 = texel_2;
    let _e353 = size_6;
    let _e356 = size_6;
    radius = max((_e351 / (_e352 * _e353)), (1.5f / _e356));
    let _e359 = (*i_5);
    let _e362 = unnamed_1.cascadeMatrices[_e359];
    m = _e362;
    let _e363 = m;
    let _e364 = (*p_7);
    let _e365 = (*n_11);
    let _e366 = texel_2;
    let _e369 = (_e364 + (_e365 * (1.4f * _e366)));
    c_8 = (_e363 * vec4<f32>(_e369.x, _e369.y, _e369.z, 1f));
    let _e375 = m;
    let _e376 = (*dpdx_1);
    ex = (_e375 * vec4<f32>(_e376.x, _e376.y, _e376.z, 0f)).xyz;
    let _e383 = m;
    let _e384 = (*dpdy_1);
    ey = (_e383 * vec4<f32>(_e384.x, _e384.y, _e384.z, 0f)).xyz;
    let _e391 = ex;
    ux = (_e391.xy * 0.5f);
    let _e394 = ey;
    uy = (_e394.xy * 0.5f);
    let _e397 = c_8;
    uv_7 = ((_e397.xy * 0.5f) + vec2(0.5f));
    let _e403 = uv_7[1u];
    uv_7[1u] = (1f - _e403);
    let _e407 = ux[1u];
    ux[1u] = -(_e407);
    let _e411 = uy[1u];
    uy[1u] = -(_e411);
    let _e415 = ux[0u];
    let _e417 = uy[1u];
    let _e420 = ux[1u];
    let _e422 = uy[0u];
    det = ((_e415 * _e417) - (_e420 * _e422));
    let _e425 = det;
    if (abs(_e425) > 0.00000000000001f) {
        let _e429 = ex[2u];
        let _e431 = uy[1u];
        let _e434 = ey[2u];
        let _e436 = ux[1u];
        let _e440 = ey[2u];
        let _e442 = ux[0u];
        let _e445 = ex[2u];
        let _e447 = uy[0u];
        let _e451 = det;
        local_14 = (vec2<f32>(((_e429 * _e431) - (_e434 * _e436)), ((_e440 * _e442) - (_e445 * _e447))) / vec2(_e451));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e454 = local_14;
    slope = _e454;
    let _e455 = radius;
    let _e457 = texel_2;
    let _e459 = size_6;
    let _e461 = (*i_5);
    let _e464 = unnamed_1.cascadeDepths[_e461];
    limit_2 = ((((4f * _e455) * _e457) * _e459) / _e464);
    let _e467 = c_8[2u];
    let _e468 = texel_2;
    let _e470 = (*i_5);
    let _e473 = unnamed_1.cascadeDepths[_e470];
    let _e476 = slope;
    let _e478 = size_6;
    let _e480 = limit_2;
    z_1 = ((_e467 - ((0.6f * _e468) / _e473)) - min((length(_e476) / _e478), _e480));
    let _e483 = size_6;
    lo_4 = vec2((0.5f / _e483));
    let _e486 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e486);
    v_7 = 0f;
    let _e488 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e488);
    let _e490 = uv_7;
    let _e491 = offset_1;
    let _e493 = lo_4;
    let _e494 = hi_4;
    q_3 = clamp((_e490 + _e491), _e493, _e494);
    let _e496 = z_1;
    let _e497 = slope;
    let _e498 = offset_1;
    let _e500 = limit_2;
    let _e502 = limit_2;
    plane_1 = (_e496 + clamp(dot(_e497, _e498), -(_e500), _e502));
    let _e505 = plane_1;
    let _e506 = (*i_5);
    let _e509 = q_3[0u];
    let _e511 = count_2;
    let _e514 = q_3[1u];
    let _e516 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e506) + _e509) / _e511), _e514), 0f);
    let _e519 = v_7;
    v_7 = (_e519 + step(_e505, _e516.x));
    let _e521 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e521);
    let _e523 = uv_7;
    let _e524 = offset_2;
    let _e526 = lo_4;
    let _e527 = hi_4;
    q_4 = clamp((_e523 + _e524), _e526, _e527);
    let _e529 = z_1;
    let _e530 = slope;
    let _e531 = offset_2;
    let _e533 = limit_2;
    let _e535 = limit_2;
    plane_2 = (_e529 + clamp(dot(_e530, _e531), -(_e533), _e535));
    let _e538 = plane_2;
    let _e539 = (*i_5);
    let _e542 = q_4[0u];
    let _e544 = count_2;
    let _e547 = q_4[1u];
    let _e549 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e539) + _e542) / _e544), _e547), 0f);
    let _e552 = v_7;
    v_7 = (_e552 + step(_e538, _e549.x));
    let _e554 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e554);
    let _e556 = uv_7;
    let _e557 = offset_3;
    let _e559 = lo_4;
    let _e560 = hi_4;
    q_5 = clamp((_e556 + _e557), _e559, _e560);
    let _e562 = z_1;
    let _e563 = slope;
    let _e564 = offset_3;
    let _e566 = limit_2;
    let _e568 = limit_2;
    plane_3 = (_e562 + clamp(dot(_e563, _e564), -(_e566), _e568));
    let _e571 = plane_3;
    let _e572 = (*i_5);
    let _e575 = q_5[0u];
    let _e577 = count_2;
    let _e580 = q_5[1u];
    let _e582 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e572) + _e575) / _e577), _e580), 0f);
    let _e585 = v_7;
    v_7 = (_e585 + step(_e571, _e582.x));
    let _e587 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e587);
    let _e589 = uv_7;
    let _e590 = offset_4;
    let _e592 = lo_4;
    let _e593 = hi_4;
    q_6 = clamp((_e589 + _e590), _e592, _e593);
    let _e595 = z_1;
    let _e596 = slope;
    let _e597 = offset_4;
    let _e599 = limit_2;
    let _e601 = limit_2;
    plane_4 = (_e595 + clamp(dot(_e596, _e597), -(_e599), _e601));
    let _e604 = plane_4;
    let _e605 = (*i_5);
    let _e608 = q_6[0u];
    let _e610 = count_2;
    let _e613 = q_6[1u];
    let _e615 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e605) + _e608) / _e610), _e613), 0f);
    let _e618 = v_7;
    v_7 = (_e618 + step(_e604, _e615.x));
    let _e620 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e620);
    let _e622 = uv_7;
    let _e623 = offset_5;
    let _e625 = lo_4;
    let _e626 = hi_4;
    q_7 = clamp((_e622 + _e623), _e625, _e626);
    let _e628 = z_1;
    let _e629 = slope;
    let _e630 = offset_5;
    let _e632 = limit_2;
    let _e634 = limit_2;
    plane_5 = (_e628 + clamp(dot(_e629, _e630), -(_e632), _e634));
    let _e637 = plane_5;
    let _e638 = (*i_5);
    let _e641 = q_7[0u];
    let _e643 = count_2;
    let _e646 = q_7[1u];
    let _e648 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e638) + _e641) / _e643), _e646), 0f);
    let _e651 = v_7;
    v_7 = (_e651 + step(_e637, _e648.x));
    let _e653 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e653);
    let _e655 = uv_7;
    let _e656 = offset_6;
    let _e658 = lo_4;
    let _e659 = hi_4;
    q_8 = clamp((_e655 + _e656), _e658, _e659);
    let _e661 = z_1;
    let _e662 = slope;
    let _e663 = offset_6;
    let _e665 = limit_2;
    let _e667 = limit_2;
    plane_6 = (_e661 + clamp(dot(_e662, _e663), -(_e665), _e667));
    let _e670 = plane_6;
    let _e671 = (*i_5);
    let _e674 = q_8[0u];
    let _e676 = count_2;
    let _e679 = q_8[1u];
    let _e681 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e671) + _e674) / _e676), _e679), 0f);
    let _e684 = v_7;
    v_7 = (_e684 + step(_e670, _e681.x));
    let _e686 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e686);
    let _e688 = uv_7;
    let _e689 = offset_7;
    let _e691 = lo_4;
    let _e692 = hi_4;
    q_9 = clamp((_e688 + _e689), _e691, _e692);
    let _e694 = z_1;
    let _e695 = slope;
    let _e696 = offset_7;
    let _e698 = limit_2;
    let _e700 = limit_2;
    plane_7 = (_e694 + clamp(dot(_e695, _e696), -(_e698), _e700));
    let _e703 = plane_7;
    let _e704 = (*i_5);
    let _e707 = q_9[0u];
    let _e709 = count_2;
    let _e712 = q_9[1u];
    let _e714 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e704) + _e707) / _e709), _e712), 0f);
    let _e717 = v_7;
    v_7 = (_e717 + step(_e703, _e714.x));
    let _e719 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e719);
    let _e721 = uv_7;
    let _e722 = offset_8;
    let _e724 = lo_4;
    let _e725 = hi_4;
    q_10 = clamp((_e721 + _e722), _e724, _e725);
    let _e727 = z_1;
    let _e728 = slope;
    let _e729 = offset_8;
    let _e731 = limit_2;
    let _e733 = limit_2;
    plane_8 = (_e727 + clamp(dot(_e728, _e729), -(_e731), _e733));
    let _e736 = plane_8;
    let _e737 = (*i_5);
    let _e740 = q_10[0u];
    let _e742 = count_2;
    let _e745 = q_10[1u];
    let _e747 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e737) + _e740) / _e742), _e745), 0f);
    let _e750 = v_7;
    v_7 = (_e750 + step(_e736, _e747.x));
    let _e752 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e752);
    let _e754 = uv_7;
    let _e755 = offset_9;
    let _e757 = lo_4;
    let _e758 = hi_4;
    q_11 = clamp((_e754 + _e755), _e757, _e758);
    let _e760 = z_1;
    let _e761 = slope;
    let _e762 = offset_9;
    let _e764 = limit_2;
    let _e766 = limit_2;
    plane_9 = (_e760 + clamp(dot(_e761, _e762), -(_e764), _e766));
    let _e769 = plane_9;
    let _e770 = (*i_5);
    let _e773 = q_11[0u];
    let _e775 = count_2;
    let _e778 = q_11[1u];
    let _e780 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e770) + _e773) / _e775), _e778), 0f);
    let _e783 = v_7;
    v_7 = (_e783 + step(_e769, _e780.x));
    let _e785 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e785);
    let _e787 = uv_7;
    let _e788 = offset_10;
    let _e790 = lo_4;
    let _e791 = hi_4;
    q_12 = clamp((_e787 + _e788), _e790, _e791);
    let _e793 = z_1;
    let _e794 = slope;
    let _e795 = offset_10;
    let _e797 = limit_2;
    let _e799 = limit_2;
    plane_10 = (_e793 + clamp(dot(_e794, _e795), -(_e797), _e799));
    let _e802 = plane_10;
    let _e803 = (*i_5);
    let _e806 = q_12[0u];
    let _e808 = count_2;
    let _e811 = q_12[1u];
    let _e813 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e803) + _e806) / _e808), _e811), 0f);
    let _e816 = v_7;
    v_7 = (_e816 + step(_e802, _e813.x));
    let _e818 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e818);
    let _e820 = uv_7;
    let _e821 = offset_11;
    let _e823 = lo_4;
    let _e824 = hi_4;
    q_13 = clamp((_e820 + _e821), _e823, _e824);
    let _e826 = z_1;
    let _e827 = slope;
    let _e828 = offset_11;
    let _e830 = limit_2;
    let _e832 = limit_2;
    plane_11 = (_e826 + clamp(dot(_e827, _e828), -(_e830), _e832));
    let _e835 = plane_11;
    let _e836 = (*i_5);
    let _e839 = q_13[0u];
    let _e841 = count_2;
    let _e844 = q_13[1u];
    let _e846 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e836) + _e839) / _e841), _e844), 0f);
    let _e849 = v_7;
    v_7 = (_e849 + step(_e835, _e846.x));
    let _e851 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e851);
    let _e853 = uv_7;
    let _e854 = offset_12;
    let _e856 = lo_4;
    let _e857 = hi_4;
    q_14 = clamp((_e853 + _e854), _e856, _e857);
    let _e859 = z_1;
    let _e860 = slope;
    let _e861 = offset_12;
    let _e863 = limit_2;
    let _e865 = limit_2;
    plane_12 = (_e859 + clamp(dot(_e860, _e861), -(_e863), _e865));
    let _e868 = plane_12;
    let _e869 = (*i_5);
    let _e872 = q_14[0u];
    let _e874 = count_2;
    let _e877 = q_14[1u];
    let _e879 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e869) + _e872) / _e874), _e877), 0f);
    let _e882 = v_7;
    v_7 = (_e882 + step(_e868, _e879.x));
    let _e884 = v_7;
    return (_e884 / 12f);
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
    var local_15: f32;
    var local_16: f32;
    var param_101: i32;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;

    let _e302 = (*p_8);
    let _e304 = unnamed.camera;
    let _e308 = unnamed_1.cascadeView;
    depth = dot((_e302 - _e304.xyz), _e308.xyz);
    let _e313 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e313);
    let _e317 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e317;
    i_6 = 0i;
    loop {
        let _e318 = i_6;
        if (_e318 < 4i) {
            let _e320 = i_6;
            let _e321 = count_3;
            if (_e320 >= _e321) {
                break;
            }
            let _e323 = i_6;
            let _e326 = unnamed_1.cascadeSplits[_e323];
            split = _e326;
            let _e327 = depth;
            let _e328 = split;
            if (_e327 <= _e328) {
                let _e330 = i_6;
                param_96 = _e330;
                let _e331 = (*p_8);
                param_97 = _e331;
                let _e332 = (*n_12);
                param_98 = _e332;
                let _e333 = (*dpdx_2);
                param_99 = _e333;
                let _e334 = (*dpdy_2);
                param_100 = _e334;
                let _e335 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100));
                v_8 = _e335;
                let _e336 = split;
                let _e337 = previous_1;
                let _e341 = unnamed_1.cascadeSettings[0u];
                band = ((_e336 - _e337) * _e341);
                let _e343 = band;
                if (_e343 > 0f) {
                    let _e345 = split;
                    let _e346 = band;
                    let _e348 = split;
                    let _e349 = depth;
                    local_15 = smoothstep((_e345 - _e346), _e348, _e349);
                } else {
                    local_15 = 0f;
                }
                let _e351 = local_15;
                f_5 = _e351;
                let _e352 = f_5;
                if (_e352 > 0f) {
                    let _e354 = v_8;
                    let _e355 = i_6;
                    let _e357 = count_3;
                    if ((_e355 + 1i) < _e357) {
                        let _e359 = i_6;
                        param_101 = (_e359 + 1i);
                        let _e361 = (*p_8);
                        param_102 = _e361;
                        let _e362 = (*n_12);
                        param_103 = _e362;
                        let _e363 = (*dpdx_2);
                        param_104 = _e363;
                        let _e364 = (*dpdy_2);
                        param_105 = _e364;
                        let _e365 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105));
                        local_16 = _e365;
                    } else {
                        local_16 = 1f;
                    }
                    let _e366 = local_16;
                    let _e367 = f_5;
                    v_8 = mix(_e354, _e366, _e367);
                }
                let _e369 = v_8;
                return _e369;
            }
            let _e370 = split;
            previous_1 = _e370;
            continue;
        } else {
            break;
        }
        continuing {
            let _e371 = i_6;
            i_6 = (_e371 + 1i);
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

    let _e286 = (*p_9);
    let _e288 = (*p_9);
    edge_2 = min(_e286.xy, (vec2(1f) - _e288.xy));
    let _e294 = edge_2[0u];
    let _e296 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e294, _e296));
    let _e299 = fade_1;
    let _e300 = (_e299 == 0f);
    phi_512_ = _e300;
    if !(_e300) {
        let _e303 = (*p_9)[2u];
        phi_512_ = (_e303 < 0f);
    }
    let _e306 = phi_512_;
    phi_519_ = _e306;
    if !(_e306) {
        let _e309 = (*p_9)[2u];
        phi_519_ = (_e309 > 1f);
    }
    let _e312 = phi_519_;
    if _e312 {
        return 1f;
    }
    let _e313 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e313)));
    let _e319 = (*p_9)[2u];
    z_2 = (_e319 - 0.00024f);
    let _e321 = z_2;
    let _e322 = (*p_9);
    let _e324 = textureSample(shadowMapTexture, shadowMapSampler, _e322.xy);
    v_9 = step(_e321, _e324.x);
    let _e327 = d_8;
    a_3 = (_e327 * vec2<f32>(0.53f, 1.23f));
    let _e329 = d_8;
    b_1 = (_e329 * vec2<f32>(1.23f, -0.53f));
    let _e331 = z_2;
    let _e332 = (*p_9);
    let _e334 = a_3;
    let _e336 = textureSample(shadowMapTexture, shadowMapSampler, (_e332.xy + _e334));
    let _e339 = z_2;
    let _e340 = (*p_9);
    let _e342 = a_3;
    let _e344 = textureSample(shadowMapTexture, shadowMapSampler, (_e340.xy - _e342));
    let _e348 = v_9;
    v_9 = (_e348 + (step(_e331, _e336.x) + step(_e339, _e344.x)));
    let _e350 = z_2;
    let _e351 = (*p_9);
    let _e353 = b_1;
    let _e355 = textureSample(shadowMapTexture, shadowMapSampler, (_e351.xy + _e353));
    let _e358 = z_2;
    let _e359 = (*p_9);
    let _e361 = b_1;
    let _e363 = textureSample(shadowMapTexture, shadowMapSampler, (_e359.xy - _e361));
    let _e367 = v_9;
    v_9 = (_e367 + (step(_e350, _e355.x) + step(_e358, _e363.x)));
    let _e369 = v_9;
    let _e371 = fade_1;
    return mix(1f, (_e369 * 0.2f), _e371);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e280 = (*p_10);
    a_4 = fract((_e280.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e284 = a_4;
    let _e285 = a_4;
    let _e290 = a_4;
    a_4 = (_e290 + vec3(dot(_e284, (_e285.yzx + vec3(33.33f)))));
    let _e294 = a_4[0u];
    let _e296 = a_4[1u];
    let _e299 = a_4[2u];
    return fract(((_e294 + _e296) * _e299));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_6: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;
    var param_109: vec2<f32>;

    let _e285 = (*p_11);
    q_15 = floor(_e285);
    let _e287 = (*p_11);
    f_6 = fract(_e287);
    let _e289 = f_6;
    let _e290 = f_6;
    let _e292 = f_6;
    f_6 = ((_e289 * _e290) * (vec2(3f) - (_e292 * 2f)));
    let _e297 = q_15;
    param_106 = _e297;
    let _e298 = hash21_u0028_vf2_u003b((&param_106));
    let _e299 = q_15;
    param_107 = (_e299 + vec2<f32>(1f, 0f));
    let _e301 = hash21_u0028_vf2_u003b((&param_107));
    let _e303 = f_6[0u];
    let _e305 = q_15;
    param_108 = (_e305 + vec2<f32>(0f, 1f));
    let _e307 = hash21_u0028_vf2_u003b((&param_108));
    let _e308 = q_15;
    param_109 = (_e308 + vec2<f32>(1f, 1f));
    let _e310 = hash21_u0028_vf2_u003b((&param_109));
    let _e312 = f_6[0u];
    let _e315 = f_6[1u];
    return mix(mix(_e298, _e301, _e303), mix(_e307, _e310, _e312), _e315);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_13: f32;
    var param_110: vec2<f32>;
    var param_111: vec2<f32>;
    var param_112: vec2<f32>;

    let _e287 = (*xz);
    let _e288 = (*motion);
    let _e290 = (*time);
    let _e294 = (*motion)[2u];
    p_12 = ((_e287 - (_e288.xy * _e290)) / vec2(_e294));
    let _e297 = p_12;
    param_110 = _e297;
    let _e298 = noise2_u0028_vf2_u003b((&param_110));
    let _e300 = p_12;
    param_111 = ((_e300 * 2.03f) + vec2(7.1f));
    let _e304 = noise2_u0028_vf2_u003b((&param_111));
    let _e307 = p_12;
    param_112 = ((_e307 * 4.11f) + vec2(2.3f));
    let _e311 = noise2_u0028_vf2_u003b((&param_112));
    n_13 = (((0.5f * _e298) + (0.3f * _e304)) + (0.2f * _e311));
    let _e315 = (*layer_4)[2u];
    let _e319 = (*layer_4)[2u];
    let _e322 = n_13;
    return smoothstep(((1f - _e315) - 0.12f), ((1f - _e319) + 0.12f), _e322);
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
        let _e291 = (*layer_5)[1u];
        phi_1932_ = (_e291 <= 0f);
    }
    let _e294 = phi_1932_;
    phi_1939_ = _e294;
    if !(_e294) {
        let _e297 = (*motion_1)[3u];
        phi_1939_ = (_e297 <= 0f);
    }
    let _e300 = phi_1939_;
    phi_1946_ = _e300;
    if !(_e300) {
        let _e303 = (*l_3)[1u];
        phi_1946_ = (_e303 <= 0.01f);
    }
    let _e306 = phi_1946_;
    if _e306 {
        return 1f;
    }
    let _e308 = (*layer_5)[0u];
    let _e310 = (*layer_5)[1u];
    let _e314 = (*p_13)[1u];
    let _e317 = (*l_3)[1u];
    t_3 = (((_e308 + (0.5f * _e310)) - _e314) / _e317);
    let _e319 = t_3;
    if (_e319 <= 0f) {
        return 1f;
    }
    let _e321 = (*p_13);
    let _e323 = (*l_3);
    let _e325 = t_3;
    param_113 = (_e321.xz + (_e323.xz * _e325));
    let _e328 = (*time_1);
    param_114 = _e328;
    let _e329 = (*layer_5);
    param_115 = _e329;
    let _e330 = (*motion_1);
    param_116 = _e330;
    let _e331 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_113), (&param_114), (&param_115), (&param_116));
    let _e333 = (*layer_5)[3u];
    let _e336 = (*layer_5)[1u];
    let _e340 = (*l_3)[1u];
    depth_1 = ((((_e331 * _e333) * _e336) * 0.6f) / _e340);
    let _e342 = depth_1;
    let _e346 = (*motion_1)[3u];
    return mix(1f, exp(-(_e342)), _e346);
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
    var local_17: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec2<f32>;
    var phi_2052_: bool;

    let _e311 = unnamed.sun;
    param_117 = _e311.xyz;
    param_118 = vec3<f32>(0f, 0f, 0f);
    let _e313 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_117), (&param_118));
    l_4 = _e313;
    let _e314 = world_1;
    param_119 = _e314;
    let _e315 = l_4;
    param_120 = _e315;
    let _e318 = unnamed.camera[3u];
    param_121 = _e318;
    let _e320 = unnamed_1.cloudLayer;
    param_122 = _e320;
    let _e322 = unnamed_1.cloudMotion;
    param_123 = _e322;
    let _e323 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_119), (&param_120), (&param_121), (&param_122), (&param_123));
    clouds = _e323;
    phi_2052_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e327 = unnamed_1.cascadeView[3u];
        phi_2052_ = (_e327 < 0.5f);
    }
    let _e330 = phi_2052_;
    if _e330 {
        let _e331 = (*through);
        if (_e331 > 0f) {
            let _e333 = shadowCoord_1;
            let _e335 = unnamed.drawLightProjection;
            let _e336 = l_4;
            let _e337 = (*through);
            let _e338 = (_e336 * _e337);
            param_124 = (_e333 + ((_e335 * vec4<f32>(_e338.x, _e338.y, _e338.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e347 = visibility_u0028_vf3_u003b((&param_124));
            let _e348 = clouds;
            return (_e347 * _e348);
        }
        let _e350 = shadowCoord_1;
        param_125 = _e350;
        let _e351 = visibility_u0028_vf3_u003b((&param_125));
        let _e352 = clouds;
        return (_e351 * _e352);
    }
    let _e354 = (*n_14);
    let _e355 = l_4;
    if (dot(_e354, _e355) < 0f) {
        let _e358 = (*n_14);
        local_17 = -(_e358);
    } else {
        let _e360 = (*n_14);
        local_17 = _e360;
    }
    let _e361 = local_17;
    b_2 = _e361;
    let _e362 = (*through);
    if (_e362 > 0f) {
        let _e364 = world_1;
        let _e365 = l_4;
        let _e366 = (*through);
        param_126 = (_e364 + (_e365 * _e366));
        let _e369 = b_2;
        param_127 = _e369;
        let _e370 = (*dpdx_3);
        param_128 = _e370;
        let _e371 = (*dpdy_3);
        param_129 = _e371;
        let _e372 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_126), (&param_127), (&param_128), (&param_129));
        let _e373 = clouds;
        return (_e372 * _e373);
    }
    let _e375 = world_1;
    param_130 = _e375;
    let _e376 = b_2;
    param_131 = _e376;
    let _e377 = (*dpdx_3);
    param_132 = _e377;
    let _e378 = (*dpdy_3);
    param_133 = _e378;
    let _e379 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_130), (&param_131), (&param_132), (&param_133));
    let _e380 = world_1;
    param_134 = _e380;
    let _e381 = b_2;
    param_135 = _e381;
    let _e382 = l_4;
    param_136 = _e382;
    let _e383 = (*dpdx_3);
    param_137 = _e383;
    let _e384 = (*dpdy_3);
    param_138 = _e384;
    let _e385 = (*depthSlope_1);
    param_139 = _e385;
    let _e386 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_134), (&param_135), (&param_136), (&param_137), (&param_138), (&param_139));
    let _e388 = clouds;
    return ((_e379 * _e386) * _e388);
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
    var local_18: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e294 = layer_6;
        if (_e294 < 2i) {
            let _e296 = (*xz_1);
            let _e298 = layer_6;
            let _e301 = layer_6;
            p_14 = ((_e296 * 3.1f) + vec2<f32>((f32(_e298) * 17.3f), (f32(_e301) * 7.9f)));
            let _e306 = p_14;
            cell_2 = floor(_e306);
            let _e308 = cell_2;
            let _e309 = layer_6;
            param_140 = (_e308 + vec2((f32(_e309) * 31f)));
            let _e314 = hash21_u0028_vf2_u003b((&param_140));
            seed = _e314;
            let _e315 = cell_2;
            let _e318 = seed;
            let _e319 = cell_2;
            param_141 = (_e319 + vec2(5.7f));
            let _e322 = hash21_u0028_vf2_u003b((&param_141));
            center_2 = ((_e315 + vec2(0.25f)) + (vec2<f32>(_e318, _e322) * 0.5f));
            let _e326 = (*time_2);
            let _e328 = seed;
            age = fract(((_e326 * 1.1f) + (_e328 * 7.3f)));
            let _e332 = p_14;
            let _e333 = center_2;
            d_9 = (_e332 - _e333);
            let _e335 = d_9;
            r_3 = length(_e335);
            let _e337 = r_3;
            let _e338 = age;
            ring = (_e337 - (_e338 * 0.45f));
            let _e341 = ring;
            let _e344 = ring;
            let _e346 = ring;
            let _e351 = age;
            wave = ((sin((_e341 * 42f)) * exp(((-(_e344) * _e346) * 160f))) * (1f - _e351));
            let _e354 = r_3;
            if (_e354 > 0.0001f) {
                let _e356 = d_9;
                let _e357 = r_3;
                let _e360 = wave;
                local_18 = ((_e356 / vec2(_e357)) * _e360);
            } else {
                local_18 = vec2<f32>(0f, 0f);
            }
            let _e362 = local_18;
            let _e363 = slope_1;
            slope_1 = (_e363 + _e362);
            continue;
        } else {
            break;
        }
        continuing {
            let _e365 = layer_6;
            layer_6 = (_e365 + 1i);
        }
    }
    let _e367 = slope_1;
    return (_e367 * 0.5f);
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
    var local_19: vec2<f32>;
    var param_152: vec2<f32>;
    var param_153: f32;
    var level: f32;
    var lying: f32;
    var param_154: vec2<f32>;

    let _e312 = world_1;
    param_142 = _e312;
    let _e313 = shelterCover_u0028_vf3_u003b((&param_142));
    boxes = _e313;
    let _e314 = boxes;
    let _e315 = world_1;
    param_143 = _e315;
    let _e316 = (*geometric);
    param_144 = _e316;
    param_145 = 0i;
    let _e317 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_143), (&param_144), (&param_145));
    cover_2 = max(_e314, _e317);
    let _e322 = unnamed_1.weatherData[0i][0u];
    let _e326 = unnamed_1.weatherData[1i][0u];
    let _e327 = cover_2;
    wet = mix(_e322, _e326, _e327);
    snow = 0f;
    let _e332 = unnamed_1.weatherData[0i][2u];
    let _e336 = unnamed_1.weatherData[1i][1u];
    if ((_e332 + _e336) > 0f) {
        let _e342 = unnamed_1.weatherData[0i][2u];
        let _e346 = unnamed_1.weatherData[1i][1u];
        let _e347 = boxes;
        let _e348 = world_1;
        param_146 = _e348;
        let _e349 = (*geometric);
        param_147 = _e349;
        param_148 = 1i;
        let _e350 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_146), (&param_147), (&param_148));
        snow = mix(_e342, _e346, max(_e347, _e350));
    }
    let _e356 = unnamed_1.weatherData[0i][1u];
    let _e357 = cover_2;
    puddles = (_e356 * (1f - _e357));
    let _e363 = unnamed_1.weatherData[20i][3u];
    let _e364 = cover_2;
    rings = (_e363 * (1f - _e364));
    let _e368 = (*geometric)[1u];
    up = clamp(_e368, 0f, 1f);
    let _e370 = world_1;
    let _e375 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e370.xz / vec2(max(_e375, 0.001f)));
    let _e379 = xz_2;
    param_149 = _e379;
    let _e380 = noise2_u0028_vf2_u003b((&param_149));
    let _e382 = xz_2;
    param_150 = ((_e382 * 2.7f) + vec2(3.1f));
    let _e386 = noise2_u0028_vf2_u003b((&param_150));
    let _e389 = xz_2;
    param_151 = ((_e389 * 7.3f) + vec2(1.7f));
    let _e393 = noise2_u0028_vf2_u003b((&param_151));
    pattern = (((0.62f * _e380) + (0.26f * _e386)) + (0.12f * _e393));
    let _e396 = wet;
    if (_e396 > 0f) {
        let _e398 = wet;
        let _e399 = up;
        let _e403 = pattern;
        w_1 = ((_e398 * (0.45f + (0.55f * _e399))) * (0.85f + (0.3f * _e403)));
        let _e407 = w_1;
        w_1 = clamp(_e407, 0f, 1f);
        let _e409 = w_1;
        let _e411 = (*metallic_3);
        let _e415 = (*base_4);
        (*base_4) = (_e415 * (1f - ((0.5f * _e409) * (1f - _e411))));
        let _e417 = (*roughness_6);
        let _e418 = (*roughness_6);
        let _e420 = w_1;
        (*roughness_6) = mix(_e417, min(_e418, 0.12f), _e420);
    }
    let _e422 = puddles;
    let _e424 = up;
    if ((_e422 > 0f) && (_e424 > 0.9f)) {
        let _e427 = puddles;
        let _e430 = puddles;
        let _e433 = pattern;
        let _e436 = up;
        water = (smoothstep(((1f - _e427) - 0.04f), ((1f - _e430) + 0.04f), (1f - _e433)) * smoothstep(0.9f, 0.97f, _e436));
        let _e439 = water;
        let _e441 = (*metallic_3);
        let _e445 = (*base_4);
        (*base_4) = (_e445 * (1f - ((0.35f * _e439) * (1f - _e441))));
        let _e447 = (*metallic_3);
        let _e448 = water;
        (*metallic_3) = mix(_e447, 0f, _e448);
        let _e450 = (*roughness_6);
        let _e451 = water;
        (*roughness_6) = mix(_e450, 0.02f, _e451);
        let _e453 = (*ao_2);
        let _e454 = water;
        (*ao_2) = mix(_e453, 1f, _e454);
        let _e456 = rings;
        if (_e456 > 0f) {
            let _e458 = rings;
            let _e459 = world_1;
            param_152 = _e459.xz;
            let _e463 = unnamed.camera[3u];
            param_153 = _e463;
            let _e464 = ripples_u0028_vf2_u003b_f1_u003b((&param_152), (&param_153));
            local_19 = (_e464 * _e458);
        } else {
            local_19 = vec2<f32>(0f, 0f);
        }
        let _e466 = local_19;
        slope_2 = _e466;
        let _e467 = (*n_15);
        let _e469 = slope_2[0u];
        let _e472 = slope_2[1u];
        let _e476 = water;
        (*n_15) = normalize(mix(_e467, normalize(vec3<f32>(-(_e469), 1f, -(_e472))), vec3(_e476)));
    }
    let _e480 = snow;
    if (_e480 > 0f) {
        let _e482 = up;
        level = smoothstep(0.35f, 0.8f, _e482);
        let _e484 = level;
        let _e485 = snow;
        let _e488 = snow;
        let _e491 = pattern;
        let _e494 = world_1;
        param_154 = (_e494.xz * 9.1f);
        let _e497 = noise2_u0028_vf2_u003b((&param_154));
        lying = (_e484 * smoothstep(((1f - _e485) - 0.1f), ((1f - _e488) + 0.1f), ((1f - (0.5f * _e491)) - (0.5f * _e497))));
        let _e502 = lying;
        snowCover = _e502;
        let _e503 = (*base_4);
        let _e504 = lying;
        (*base_4) = mix(_e503, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e504));
        let _e507 = (*metallic_3);
        let _e508 = lying;
        (*metallic_3) = mix(_e507, 0f, _e508);
        let _e510 = (*roughness_6);
        let _e511 = lying;
        (*roughness_6) = mix(_e510, 0.7f, _e511);
        let _e513 = (*ao_2);
        let _e514 = lying;
        (*ao_2) = mix(_e513, 1f, _e514);
        let _e516 = (*n_15);
        let _e517 = (*geometric);
        let _e518 = lying;
        (*n_15) = normalize(mix(_e516, _e517, vec3(_e518)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e278 = gl_FrontFacing_1;
    let _e280 = mapRegion_1[3u];
    return (_e278 == ((i32(_e280) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_20: vec2<f32>;

    let _e281 = mapRegion_1[1u];
    let _e283 = (*bit);
    if ((i32(_e281) & _e283) != 0i) {
        let _e286 = coord_1;
        local_20 = _e286.zw;
    } else {
        let _e288 = coord_1;
        local_20 = _e288.xy;
    }
    let _e290 = local_20;
    return _e290;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e280 = mapRegion_1[0u];
    let _e282 = (*bit_1);
    return ((i32(_e280) & _e282) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_155: i32;
    var param_156: i32;
    var flags: i32;
    var mode: i32;
    var phi_385_: bool;
    var phi_399_: bool;

    let _e284 = unnamed.baseFactor;
    let _e285 = albedo_1;
    base_5 = (_e284 * _e285);
    param_155 = 1i;
    let _e287 = hasMap_u0028_i1_u003b((&param_155));
    if _e287 {
        param_156 = 1i;
        let _e288 = mapUV_u0028_i1_u003b((&param_156));
        let _e289 = textureSample(baseMapTexture, baseMapSampler, _e288);
        let _e290 = base_5;
        base_5 = (_e290 * _e289);
    }
    let _e293 = mapRegion_1[3u];
    flags = i32(_e293);
    let _e295 = flags;
    mode = (_e295 & 3i);
    let _e297 = flags;
    let _e299 = ((_e297 & 4i) == 0i);
    phi_385_ = _e299;
    if _e299 {
        let _e300 = backFace_u0028_();
        phi_385_ = _e300;
    }
    let _e302 = phi_385_;
    if _e302 {
        discard;
    }
    let _e303 = mode;
    let _e304 = (_e303 == 1i);
    phi_399_ = _e304;
    if _e304 {
        let _e306 = base_5[3u];
        let _e308 = mapRegion_1[2u];
        phi_399_ = (_e306 < _e308);
    }
    let _e311 = phi_399_;
    if _e311 {
        discard;
    }
    let _e312 = mode;
    if (_e312 != 2i) {
        base_5[3u] = 1f;
    }
    let _e315 = base_5;
    return _e315;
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
    var local_21: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;

    let _e295 = world_1;
    let _e296 = dpdx(_e295);
    dx = _e296;
    let _e297 = world_1;
    let _e298 = dpdy(_e297);
    dy = _e298;
    param_157 = 2i;
    let _e299 = mapUV_u0028_i1_u003b((&param_157));
    normalUV = _e299;
    let _e300 = normalUV;
    let _e301 = dpdx(_e300);
    uvX = _e301;
    let _e302 = normalUV;
    let _e303 = dpdy(_e302);
    uvY = _e303;
    let _e305 = uvX[0u];
    let _e307 = uvY[1u];
    let _e310 = uvX[1u];
    let _e312 = uvY[0u];
    det_1 = ((_e305 * _e307) - (_e310 * _e312));
    let _e315 = det_1;
    let _e316 = det_1;
    let _e318 = uvX;
    let _e319 = uvX;
    let _e322 = uvY;
    let _e323 = uvY;
    if ((_e315 * _e316) <= ((0.0000000001f * dot(_e318, _e319)) * dot(_e322, _e323))) {
        let _e327 = (*n_16);
        return _e327;
    }
    let _e328 = dx;
    let _e330 = uvY[1u];
    let _e332 = dy;
    let _e334 = uvX[1u];
    let _e337 = det_1;
    du = (((_e328 * _e330) - (_e332 * _e334)) * sign(_e337));
    let _e340 = dy;
    let _e342 = uvX[0u];
    let _e344 = dx;
    let _e346 = uvY[0u];
    let _e349 = det_1;
    dv = (((_e340 * _e342) - (_e344 * _e346)) * sign(_e349));
    let _e352 = du;
    let _e353 = (*n_16);
    let _e354 = (*n_16);
    let _e355 = du;
    tangent = (_e352 - (_e353 * dot(_e354, _e355)));
    let _e359 = tangent;
    let _e360 = tangent;
    let _e362 = du;
    let _e363 = du;
    if (dot(_e359, _e360) <= (0.0000000001f * dot(_e362, _e363))) {
        let _e367 = (*n_16);
        return _e367;
    }
    let _e368 = tangent;
    tangent = normalize(_e368);
    let _e370 = (*n_16);
    let _e371 = tangent;
    bitangent = cross(_e370, _e371);
    let _e373 = bitangent;
    let _e374 = dv;
    handedness = dot(_e373, _e374);
    let _e376 = handedness;
    let _e377 = handedness;
    let _e379 = dv;
    let _e380 = dv;
    if ((_e376 * _e377) <= (0.0000000001f * dot(_e379, _e380))) {
        let _e384 = (*n_16);
        return _e384;
    }
    let _e385 = (*sampleRGB);
    local_21 = ((_e385 * 2f) - vec3(1f));
    let _e391 = unnamed.emissionNormal[3u];
    let _e392 = local_21;
    let _e394 = (_e392.xy * _e391);
    local_21[0u] = _e394.x;
    local_21[1u] = _e394.y;
    let _e399 = tangent;
    let _e401 = local_21[0u];
    let _e403 = bitangent;
    let _e404 = handedness;
    let _e408 = local_21[1u];
    let _e411 = (*n_16);
    let _e413 = local_21[2u];
    param_158 = (((_e399 * _e401) + ((_e403 * sign(_e404)) * _e408)) + (_e411 * _e413));
    let _e416 = (*n_16);
    param_159 = _e416;
    let _e417 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
    return _e417;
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
    var local_22: f32;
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
    var local_23: f32;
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
    var local_24: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_198: i32;
    var entry_1: vec2<f32>;
    var local_25: vec2<f32>;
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
    var phi_6031_: bool;
    var phi_6141_: bool;
    var phi_6149_: bool;
    var phi_6157_: bool;
    var phi_6172_: bool;

    let _e432 = unnamed.emissionNormal;
    emission = _e432.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e434 = surfaceNormal_1;
    param_160 = _e434;
    param_161 = vec3<f32>(0f, 1f, 0f);
    let _e435 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    n_17 = _e435;
    let _e436 = world_1;
    let _e437 = dpdx(_e436);
    dpdx_4 = _e437;
    let _e438 = world_1;
    let _e439 = dpdy(_e438);
    dpdy_4 = _e439;
    let _e441 = gl_FragCoord_1[2u];
    let _e442 = dpdx(_e441);
    let _e444 = gl_FragCoord_1[2u];
    let _e445 = dpdy(_e444);
    depthSlope_2 = vec2<f32>(_e442, _e445);
    param_162 = 2i;
    let _e447 = hasMap_u0028_i1_u003b((&param_162));
    if _e447 {
        param_163 = 2i;
        let _e448 = mapUV_u0028_i1_u003b((&param_163));
        let _e449 = textureSample(normalMapTexture, normalMapSampler, _e448);
        encoded = _e449.xyz;
        let _e452 = mapRegion_1[3u];
        if ((i32(_e452) & 16i) != 0i) {
            let _e456 = encoded;
            xy = ((_e456.xy * 2f) - vec2(1f));
            let _e461 = xy;
            let _e462 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e461, _e462))))));
        }
        let _e470 = n_17;
        param_164 = _e470;
        let _e471 = encoded;
        param_165 = _e471;
        let _e472 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_164), (&param_165));
        n_17 = _e472;
    }
    param_166 = 4i;
    let _e473 = hasMap_u0028_i1_u003b((&param_166));
    if _e473 {
        param_167 = 4i;
        let _e474 = mapUV_u0028_i1_u003b((&param_167));
        let _e475 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e474);
        let _e476 = _e475.yz;
        orm[1u] = _e476.x;
        orm[2u] = _e476.y;
    }
    param_168 = 8i;
    let _e481 = hasMap_u0028_i1_u003b((&param_168));
    if _e481 {
        param_169 = 8i;
        let _e482 = mapUV_u0028_i1_u003b((&param_169));
        let _e483 = textureSample(occlusionMapTexture, occlusionMapSampler, _e482);
        orm[0u] = _e483.x;
    }
    param_170 = 16i;
    let _e486 = hasMap_u0028_i1_u003b((&param_170));
    if _e486 {
        param_171 = 16i;
        let _e487 = mapUV_u0028_i1_u003b((&param_171));
        let _e488 = textureSample(emissiveMapTexture, emissiveMapSampler, _e487);
        let _e490 = emission;
        emission = (_e490 * _e488.xyz);
    }
    let _e492 = mappedBase_u0028_();
    base_6 = _e492;
    let _e493 = backFace_u0028_();
    if _e493 {
        let _e494 = n_17;
        n_17 = -(_e494);
    }
    let _e497 = metalRoughOcclusion[0u];
    let _e499 = orm[2u];
    metallic_4 = clamp((_e497 * _e499), 0f, 1f);
    let _e503 = metalRoughOcclusion[1u];
    let _e505 = orm[1u];
    roughness_7 = clamp((_e503 * _e505), 0.045f, 1f);
    let _e509 = orm[0u];
    let _e511 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e509, _e511);
    let _e514 = unnamed.drawThin;
    thin = _e514.xyz;
    let _e519 = unnamed_1.weatherData[1i][3u];
    let _e520 = (_e519 > 0f);
    phi_6031_ = _e520;
    if !(_e520) {
        let _e524 = unnamed_1.weatherData[0i];
        let _e527 = unnamed_1.weatherData[0i];
        let _e532 = unnamed_1.weatherData[1i][0u];
        let _e537 = unnamed_1.weatherData[1i][1u];
        phi_6031_ = (((dot(_e524, _e527) + _e532) + _e537) > 0f);
    }
    let _e541 = phi_6031_;
    weather = _e541;
    if NO_WEATHER {
        weather = false;
    }
    let _e542 = weather;
    if _e542 {
        let _e543 = base_6;
        b_3 = _e543.xyz;
        let _e545 = surfaceNormal_1;
        param_172 = _e545;
        param_173 = vec3<f32>(0f, 1f, 0f);
        let _e546 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
        let _e547 = b_3;
        param_174 = _e547;
        let _e548 = metallic_4;
        param_175 = _e548;
        let _e549 = roughness_7;
        param_176 = _e549;
        let _e550 = ao_3;
        param_177 = _e550;
        let _e551 = n_17;
        param_178 = _e551;
        param_179 = _e546;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179));
        let _e552 = param_174;
        b_3 = _e552;
        let _e553 = param_175;
        metallic_4 = _e553;
        let _e554 = param_176;
        roughness_7 = _e554;
        let _e555 = param_177;
        ao_3 = _e555;
        let _e556 = param_178;
        n_17 = _e556;
        let _e557 = b_3;
        base_6[0u] = _e557.x;
        base_6[1u] = _e557.y;
        base_6[2u] = _e557.z;
    }
    let _e567 = unnamed_1.localLights[2i][3u];
    if (_e567 > 0.5f) {
        let _e570 = metalRoughOcclusion[3u];
        let _e572 = metallic_4;
        local_22 = (clamp(_e570, 0f, 1f) * (1f - _e572));
    } else {
        local_22 = 0f;
    }
    let _e575 = local_22;
    transmittedFraction = _e575;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e576 = base_6;
    let _e578 = transmittedFraction;
    shadedBase = (_e576.xyz * (1f - _e578));
    let _e581 = metallic_4;
    let _e583 = snowCover;
    let _e586 = thin;
    thin = (_e586 * ((1f - _e581) * (1f - _e583)));
    let _e588 = thin;
    translucent = any((_e588 > vec3<f32>(0f, 0f, 0f)));
    let _e591 = shadedBase;
    let _e592 = thin;
    let _e597 = shadedBase;
    shadedBase = (_e597 / max(vec3<f32>(1f, 1f, 1f), (_e591 * (vec3(1f) + _e592))));
    let _e599 = shadedBase;
    let _e600 = thin;
    farBase = (_e599 * _e600);
    let _e603 = unnamed.camera;
    let _e605 = world_1;
    param_180 = (_e603.xyz - _e605);
    let _e607 = n_17;
    param_181 = _e607;
    let _e608 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_180), (&param_181));
    v_10 = _e608;
    let _e610 = unnamed.sun;
    param_182 = _e610.xyz;
    param_183 = vec3<f32>(0f, 0f, 0f);
    let _e612 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_182), (&param_183));
    l_5 = _e612;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6141_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e616 = unnamed_1.cascadeView[3u];
        phi_6141_ = (_e616 < 0.5f);
    }
    let _e619 = phi_6141_;
    phi_6149_ = _e619;
    if !(_e619) {
        let _e621 = n_17;
        let _e622 = l_5;
        phi_6149_ = (dot(_e621, _e622) > 0f);
    }
    let _e626 = phi_6149_;
    let _e627 = translucent;
    let _e628 = (_e626 || _e627);
    phi_6157_ = _e628;
    if !(_e628) {
        let _e630 = debugView_u0028_();
        phi_6157_ = (_e630 == 9i);
    }
    let _e633 = phi_6157_;
    if _e633 {
        let _e634 = surfaceNormal_1;
        param_184 = _e634;
        let _e635 = n_17;
        param_185 = _e635;
        let _e636 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_184), (&param_185));
        let _e637 = translucent;
        phi_6172_ = _e637;
        if _e637 {
            let _e638 = n_17;
            let _e639 = l_5;
            phi_6172_ = (dot(_e638, _e639) < 0f);
        }
        let _e643 = phi_6172_;
        if _e643 {
            let _e646 = unnamed.drawThin[3u];
            local_23 = _e646;
        } else {
            local_23 = 0f;
        }
        param_186 = _e636;
        let _e647 = dpdx_4;
        param_187 = _e647;
        let _e648 = dpdy_4;
        param_188 = _e648;
        let _e649 = depthSlope_2;
        param_189 = _e649;
        let _e650 = local_23;
        param_190 = _e650;
        let _e651 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_186), (&param_187), (&param_188), (&param_189), (&param_190));
        shadow_1 = _e651;
        let _e652 = shadow_1;
        if (_e652 > 0f) {
            let _e654 = shadedBase;
            param_191 = _e654;
            let _e655 = metallic_4;
            param_192 = _e655;
            let _e656 = roughness_7;
            param_193 = _e656;
            param_194 = 1f;
            let _e657 = n_17;
            param_195 = _e657;
            let _e658 = v_10;
            param_196 = _e658;
            let _e659 = l_5;
            param_197 = _e659;
            let _e660 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197));
            direct_1 = _e660;
            let _e661 = translucent;
            if _e661 {
                let _e662 = farBase;
                let _e663 = n_17;
                let _e664 = l_5;
                let _e670 = direct_1;
                direct_1 = (_e670 + (_e662 * (0.96f * max(-(dot(_e663, _e664)), 0f))));
            }
            let _e674 = unnamed_1.skyLight[0i];
            let _e676 = shadow_1;
            let _e678 = direct_1;
            direct_1 = (_e678 * (_e674.xyz * _e676));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e683 = unnamed_1.localLights[0i][0u];
    clustered = (_e683 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e685 = clustered;
    if _e685 {
        let _e688 = unnamed_1.localLights[1i];
        grid_3 = _e688;
        let _e691 = unnamed_1.localLights[2i];
        slices = _e691;
        let _e692 = screenPosition;
        let _e695 = screenPosition[2u];
        ndc_6 = (_e692.xy / vec2(_e695));
        let _e698 = ndc_6;
        let _e702 = grid_3;
        let _e706 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e698 * 0.5f) + vec2(0.5f)) * _e702.xy)), vec2<f32>(0f, 0f), (_e706.xy - vec2(1f))));
        let _e712 = world_1;
        let _e714 = unnamed.camera;
        range_1 = length((_e712 - _e714.xyz));
        let _e718 = range_1;
        let _e720 = slices[0u];
        if (_e718 <= _e720) {
            local_24 = 0i;
        } else {
            let _e722 = range_1;
            let _e724 = slices[0u];
            let _e728 = slices[1u];
            local_24 = i32(floor((log((_e722 / _e724)) * _e728)));
        }
        let _e732 = local_24;
        slice = _e732;
        let _e733 = slice;
        let _e735 = grid_3[2u];
        if (_e733 < i32(_e735)) {
            let _e738 = slice;
            let _e740 = grid_3[1u];
            let _e744 = tile_3[1u];
            let _e747 = grid_3[0u];
            let _e751 = tile_3[0u];
            cluster = ((((_e738 * i32(_e740)) + _e744) * i32(_e747)) + _e751);
            let _e754 = grid_3[3u];
            let _e756 = cluster;
            param_198 = (i32(_e754) + (_e756 / 2i));
            let _e759 = lightTexel_u0028_i1_u003b((&param_198));
            ranges = _e759;
            let _e760 = cluster;
            if ((_e760 & 1i) == 0i) {
                let _e763 = ranges;
                local_25 = _e763.xy;
            } else {
                let _e765 = ranges;
                local_25 = _e765.zw;
            }
            let _e767 = local_25;
            entry_1 = _e767;
            let _e769 = entry_1[0u];
            first_2 = i32(_e769);
            let _e772 = entry_1[1u];
            count_4 = i32(_e772);
        }
    }
    k_3 = 0i;
    loop {
        let _e774 = k_3;
        let _e775 = count_4;
        if (_e774 < _e775) {
            let _e777 = first_2;
            let _e778 = k_3;
            item = (_e777 + _e778);
            let _e783 = unnamed_1.localLights[2i][2u];
            let _e785 = item;
            param_199 = (i32(_e783) + (_e785 / 4i));
            let _e788 = lightTexel_u0028_i1_u003b((&param_199));
            let _e789 = item;
            let _e790 = (_e789 & 3i);
            i_7 = i32(select(select(select(_e788[0i], _e788[1i], (1i == _e790)), _e788[2i], (2i == _e790)), _e788[3i], (3i == _e790)));
            let _e806 = i_7;
            offset_13 = (4i * _e806);
            let _e808 = offset_13;
            param_200 = _e808;
            let _e809 = lightTexel_u0028_i1_u003b((&param_200));
            source = _e809;
            let _e810 = offset_13;
            param_201 = (_e810 + 1i);
            let _e812 = lightTexel_u0028_i1_u003b((&param_201));
            intensity_1 = _e812;
            let _e813 = intensity_1;
            if !(any((_e813.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e818 = source;
            let _e820 = world_1;
            delta_1 = (_e818.xyz - _e820);
            let _e822 = delta_1;
            let _e823 = delta_1;
            d2_ = dot(_e822, _e823);
            let _e826 = source[3u];
            let _e828 = source[3u];
            r2_ = (_e826 * _e828);
            let _e830 = d2_;
            let _e832 = d2_;
            let _e833 = r2_;
            if ((_e830 <= 0.00000000000000000001f) || (_e832 >= _e833)) {
                continue;
            }
            let _e836 = delta_1;
            let _e837 = d2_;
            toward = (_e836 * inverseSqrt(_e837));
            let _e840 = n_17;
            let _e841 = toward;
            let _e844 = translucent;
            if ((dot(_e840, _e841) <= 0f) && !(_e844)) {
                continue;
            }
            let _e847 = d2_;
            let _e848 = r2_;
            ratio = (_e847 / _e848);
            let _e850 = ratio;
            let _e851 = ratio;
            cutoff = max(0f, (1f - (_e850 * _e851)));
            let _e855 = cutoff;
            let _e856 = cutoff;
            let _e858 = d2_;
            attenuation = ((_e855 * _e856) / max(_e858, 0.0001f));
            let _e862 = intensity_1[3u];
            spot_1 = (_e862 > 0.5f);
            let _e864 = offset_13;
            param_202 = (_e864 + 2i);
            let _e866 = lightTexel_u0028_i1_u003b((&param_202));
            cone = _e866;
            let _e867 = offset_13;
            param_203 = (_e867 + 3i);
            let _e869 = lightTexel_u0028_i1_u003b((&param_203));
            settings_1 = _e869;
            let _e870 = spot_1;
            if _e870 {
                let _e871 = cone;
                let _e873 = toward;
                angle = dot(_e871.xyz, -(_e873));
                let _e876 = angle;
                let _e878 = cone[3u];
                if (_e876 <= _e878) {
                    continue;
                }
                let _e881 = settings_1[0u];
                let _e883 = cone[3u];
                if (_e881 > _e883) {
                    let _e886 = cone[3u];
                    let _e888 = settings_1[0u];
                    let _e889 = angle;
                    let _e891 = attenuation;
                    attenuation = (_e891 * smoothstep(_e886, _e888, _e889));
                }
            }
            let _e894 = settings_1[1u];
            if (_e894 > 0.5f) {
                let _e896 = d2_;
                let _e899 = settings_1[1u];
                param_204 = _e899;
                let _e900 = spot_1;
                param_205 = _e900;
                let _e901 = source;
                param_206 = _e901.xyz;
                let _e903 = toward;
                param_207 = _e903;
                param_208 = sqrt(_e896);
                let _e905 = cone[3u];
                param_209 = _e905;
                let _e906 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                let _e907 = attenuation;
                attenuation = (_e907 * _e906);
            }
            let _e909 = shadedBase;
            param_210 = _e909;
            let _e910 = metallic_4;
            param_211 = _e910;
            let _e911 = roughness_7;
            param_212 = _e911;
            let _e913 = settings_1[3u];
            param_213 = _e913;
            let _e914 = n_17;
            param_214 = _e914;
            let _e915 = v_10;
            param_215 = _e915;
            let _e916 = toward;
            param_216 = _e916;
            let _e917 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
            reflected = _e917;
            let _e918 = translucent;
            if _e918 {
                let _e919 = farBase;
                let _e920 = n_17;
                let _e921 = toward;
                let _e927 = reflected;
                reflected = (_e927 + (_e919 * (0.96f * max(-(dot(_e920, _e921)), 0f))));
            }
            let _e929 = reflected;
            let _e930 = intensity_1;
            let _e933 = attenuation;
            let _e936 = direct_1;
            direct_1 = (_e936 + ((_e929 * _e930.xyz) * (_e933 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e938 = k_3;
            k_3 = (_e938 + 1i);
        }
    }
    let _e940 = shadedBase;
    param_217 = _e940;
    let _e941 = metallic_4;
    param_218 = _e941;
    let _e942 = roughness_7;
    param_219 = _e942;
    let _e943 = ao_3;
    param_220 = _e943;
    let _e944 = n_17;
    param_221 = _e944;
    let _e945 = v_10;
    param_222 = _e945;
    let _e946 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223));
    let _e947 = param_223;
    reflection_2 = _e947;
    ambient_1 = _e946;
    let _e948 = translucent;
    if _e948 {
        let _e949 = n_17;
        let _e951 = farBase;
        param_224 = _e951;
        param_225 = 0f;
        param_226 = 1f;
        let _e952 = ao_3;
        param_227 = _e952;
        param_228 = -(_e949);
        let _e953 = v_10;
        param_229 = _e953;
        let _e954 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230));
        let _e955 = param_230;
        mirrored = _e955;
        behind_1 = _e954;
        let _e956 = behind_1;
        let _e957 = mirrored;
        let _e959 = ambient_1;
        ambient_1 = (_e959 + (_e956 - _e957));
    }
    let _e961 = shadedBase;
    param_231 = _e961;
    let _e962 = metallic_4;
    param_232 = _e962;
    let _e963 = ao_3;
    param_233 = _e963;
    let _e964 = n_17;
    param_234 = _e964;
    let _e965 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_231), (&param_232), (&param_233), (&param_234));
    flash_1 = _e965;
    let _e966 = debugView_u0028_();
    view_1 = _e966;
    let _e967 = view_1;
    if (_e967 != 0i) {
        let _e969 = direct_1;
        let _e970 = flash_1;
        let _e974 = unnamed.sun[3u];
        let _e976 = ambient_1;
        let _e977 = reflection_2;
        let _e981 = unnamed.sun[3u];
        let _e983 = reflection_2;
        let _e986 = unnamed.sun[3u];
        let _e988 = view_1;
        param_235 = _e988;
        let _e989 = base_6;
        param_236 = _e989.xyz;
        let _e991 = n_17;
        param_237 = _e991;
        let _e992 = roughness_7;
        param_238 = _e992;
        param_239 = ((_e969 + _e970) * _e974);
        param_240 = ((_e976 - _e977) * _e981);
        param_241 = (_e983 * _e986);
        let _e993 = shadow_1;
        param_242 = _e993;
        let _e994 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_235), (&param_236), (&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242));
        return _e994;
    }
    let _e995 = flash_1;
    let _e996 = ambient_1;
    ambient_1 = (_e996 + _e995);
    let _e998 = direct_1;
    let _e999 = ambient_1;
    let _e1001 = emission;
    param_243 = ((_e998 + _e999) + _e1001);
    let _e1003 = applyHaze_u0028_vf3_u003b((&param_243));
    let _e1006 = unnamed.sun[3u];
    radiance = (_e1003 * _e1006);
    let _e1008 = transmittedFraction;
    if (_e1008 > 0f) {
        let _e1010 = n_17;
        let _e1011 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1010, _e1011), 0f, 1f)), 5f)));
        let _e1018 = n_17;
        param_244 = _e1018;
        let _e1019 = v_10;
        param_245 = _e1019;
        let _e1020 = roughness_7;
        param_246 = _e1020;
        let _e1021 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_244), (&param_245), (&param_246));
        let _e1022 = base_6;
        let _e1025 = transmittedFraction;
        let _e1026 = fresnelLoss;
        let _e1030 = radiance;
        radiance = (_e1030 + ((_e1021 * _e1022.xyz) * (_e1025 * (1f - _e1026))));
    }
    let _e1033 = surfaceMode[1u];
    if (_e1033 > 0.5f) {
        let _e1035 = radiance;
        let _e1038 = clamp(_e1035, vec3(0f), vec3(65504f));
        let _e1040 = base_6[3u];
        return vec4<f32>(_e1038.x, _e1038.y, _e1038.z, _e1040);
    }
    let _e1045 = radiance;
    param_247 = _e1045;
    let _e1046 = linearToSrgb_u0028_vf3_u003b((&param_247));
    let _e1048 = base_6[3u];
    return vec4<f32>(_e1046.x, _e1046.y, _e1046.z, _e1048);
}

fn main_1() {
    snowCover = 0f;
    let _e278 = gl_FragCoord_1;
    let _e281 = unnamed.pixelToNdc;
    let _e285 = unnamed.pixelToNdc;
    let _e287 = ((_e278.xy * _e281.xy) + _e285.zw);
    let _e290 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e287.x, _e287.y, 1f, _e290);
    let _e295 = unnamed.drawMaterial;
    let _e296 = _e295.xy;
    let _e298 = unnamed.drawTransmission;
    let _e299 = _e298.yz;
    surfaceMode = vec4<f32>(_e296.x, _e296.y, _e299.x, _e299.y);
    let _e306 = unnamed.drawFactors;
    let _e307 = _e306.xyz;
    let _e310 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e307.x, _e307.y, _e307.z, _e310);
    let _e315 = physicalColor_u0028_();
    pixel = _e315;
    let _e316 = debugView_u0028_();
    if (_e316 == 0i) {
        let _e318 = softEdge_u0028_();
        let _e320 = pixel[3u];
        pixel[3u] = (_e320 * _e318);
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
