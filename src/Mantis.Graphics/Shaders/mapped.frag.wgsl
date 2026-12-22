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

    let _e285 = screenPosition[3u];
    reach = _e285;
    let _e286 = reach;
    if (_e286 <= 0f) {
        return 1f;
    }
    let _e288 = screenPosition;
    let _e291 = screenPosition[2u];
    ndc = (_e288.xy / vec2(_e291));
    let _e294 = ndc;
    uv = ((_e294 * 0.5f) + vec2(0.5f));
    let _e299 = uv[1u];
    uv[1u] = (1f - _e299);
    let _e302 = uv;
    let _e303 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e302, 0f);
    d = _e303.x;
    let _e305 = d;
    if (_e305 >= 0.9999998f) {
        return 1f;
    }
    let _e308 = unnamed_1.cameraInverse;
    let _e309 = ndc;
    let _e310 = d;
    hit = (_e308 * vec4<f32>(_e309.x, _e309.y, _e310, 1f));
    let _e316 = hit[3u];
    let _e317 = hit;
    let _e320 = (_e317.xyz / vec3(_e316));
    hit[0u] = _e320.x;
    hit[1u] = _e320.y;
    hit[2u] = _e320.z;
    let _e327 = hit;
    let _e329 = world_1;
    behind = (_e327.xyz - _e329);
    let _e331 = behind;
    let _e332 = world_1;
    let _e334 = unnamed.camera;
    if (dot(_e331, (_e332 - _e334.xyz)) > 0f) {
        let _e339 = behind;
        local = length(_e339);
    } else {
        local = 0f;
    }
    let _e341 = local;
    gap = _e341;
    let _e342 = reach;
    let _e343 = gap;
    return smoothstep(0f, _e342, _e343);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e277 = mapRegion_1[3u];
    return ((i32(_e277) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e277 = (*c);
    (*c) = clamp(_e277, vec3(0f), vec3(1f));
    let _e281 = (*c);
    let _e286 = (*c);
    let _e288 = (*c);
    return select(((pow(_e281, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e286 * 12.92f), (_e288 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e277 = (*c_1);
    let _e283 = (*c_1);
    let _e286 = (*c_1);
    return select(pow(((_e277 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e283 / vec3(12.92f)), (_e286 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5665_: bool;

    let _e291 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e291));
    let _e294 = gl_FragCoord_1;
    let _e296 = size;
    uv_1 = (_e294.xy / _e296);
    let _e299 = surfaceMode[3u];
    if (_e299 > 0f) {
        let _e301 = (*v);
        let _e303 = (*n);
        let _e305 = surfaceMode[2u];
        ray = refract(-(_e301), _e303, (1f / max(_e305, 1f)));
        let _e310 = unnamed_1.cameraViewProjection;
        let _e311 = world_1;
        entry = (_e310 * vec4<f32>(_e311.x, _e311.y, _e311.z, 1f));
        let _e318 = unnamed_1.cameraViewProjection;
        let _e319 = world_1;
        let _e320 = ray;
        let _e322 = surfaceMode[3u];
        let _e324 = (_e319 + (_e320 * _e322));
        exitClip = (_e318 * vec4<f32>(_e324.x, _e324.y, _e324.z, 1f));
        let _e331 = entry[3u];
        let _e332 = (_e331 > 0f);
        phi_5665_ = _e332;
        if _e332 {
            let _e334 = exitClip[3u];
            phi_5665_ = (_e334 > 0f);
        }
        let _e337 = phi_5665_;
        if _e337 {
            let _e338 = exitClip;
            let _e341 = exitClip[3u];
            let _e344 = entry;
            let _e347 = entry[3u];
            screenShift = (((_e338.xy / vec2(_e341)) - (_e344.xy / vec2(_e347))) * 0.5f);
            let _e353 = screenShift[1u];
            screenShift[1u] = -(_e353);
            let _e356 = screenShift;
            let _e357 = uv_1;
            uv_1 = (_e357 + _e356);
        }
    }
    let _e359 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e359));
    let _e364 = uv_1;
    let _e365 = size;
    let _e368 = limit;
    let _e370 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e364, (vec2(0.5f) / _e365), _e368));
    c_2 = _e370.xyz;
    let _e372 = (*roughness);
    let _e373 = (*roughness);
    let _e377 = size[1u];
    blurTexels = (((_e372 * _e373) * 0.02f) * _e377);
    let _e379 = blurTexels;
    if (_e379 >= 1f) {
        let _e381 = blurTexels;
        let _e382 = size;
        step_ = (vec2(_e381) / _e382);
        let _e385 = uv_1;
        let _e387 = step_[0u];
        let _e389 = step_[1u];
        let _e392 = size;
        let _e395 = limit;
        let _e397 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e385 + vec2<f32>(_e387, _e389)), (vec2(0.5f) / _e392), _e395));
        let _e399 = c_2;
        c_2 = (_e399 + _e397.xyz);
        let _e401 = uv_1;
        let _e403 = step_[0u];
        let _e406 = step_[1u];
        let _e409 = size;
        let _e412 = limit;
        let _e414 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e401 + vec2<f32>(-(_e403), _e406)), (vec2(0.5f) / _e409), _e412));
        let _e416 = c_2;
        c_2 = (_e416 + _e414.xyz);
        let _e418 = uv_1;
        let _e420 = step_[0u];
        let _e422 = step_[1u];
        let _e426 = size;
        let _e429 = limit;
        let _e431 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e418 + vec2<f32>(_e420, -(_e422))), (vec2(0.5f) / _e426), _e429));
        let _e433 = c_2;
        c_2 = (_e433 + _e431.xyz);
        let _e435 = uv_1;
        let _e436 = step_;
        let _e438 = size;
        let _e441 = limit;
        let _e443 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e435 - _e436), (vec2(0.5f) / _e438), _e441));
        let _e445 = c_2;
        c_2 = (_e445 + _e443.xyz);
        let _e447 = c_2;
        c_2 = (_e447 * 0.2f);
    }
    let _e450 = surfaceMode[1u];
    if (_e450 > 0.5f) {
        let _e452 = c_2;
        local_1 = _e452;
    } else {
        let _e453 = c_2;
        param = _e453;
        let _e454 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e454;
    }
    let _e455 = local_1;
    return _e455;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e279 = unnamed_1.hazeColors[1i];
    let _e281 = (*light);
    let _e284 = (*light);
    return (_e279.xyz * ((0.42f * pow(_e281, 38f)) + (0.29f * pow(_e284, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e280 = unnamed.sun;
    let _e283 = unnamed.sun;
    if (dot(_e280.xyz, _e283.xyz) > 0.00000000000000000001f) {
        let _e287 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e287, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e291 = local_2;
    away = _e291;
    let _e293 = unnamed.fog;
    let _e297 = unnamed_1.hazeColors[0i];
    let _e299 = away;
    return mix(_e293.xyz, _e297.xyz, vec3(_e299));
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

    let _e287 = unnamed.fog[3u];
    if (_e287 <= 0f) {
        let _e289 = (*c_3);
        return _e289;
    }
    let _e290 = world_1;
    let _e292 = unnamed.camera;
    path = (_e290 - _e292.xyz);
    let _e295 = path;
    dist = length(_e295);
    let _e297 = path;
    let _e298 = dist;
    let _e303 = unnamed.sun;
    light_2 = max(0f, dot((_e297 / vec3(max(_e298, 0.001f))), _e303.xyz));
    let _e309 = unnamed.fog[3u];
    let _e311 = dist;
    let _e316 = world_1[1u];
    air = (1f - exp(((-(_e309) * max(0f, (_e311 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e316 * 0.05f)), 0f, 1f))))));
    let _e325 = light_2;
    param_1 = _e325;
    let _e326 = hazeColor_u0028_f1_u003b((&param_1));
    let _e327 = light_2;
    param_2 = _e327;
    let _e328 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e326 + _e328);
    let _e330 = (*c_3);
    let _e331 = airColor;
    param_3 = _e331;
    let _e332 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e333 = air;
    return mix(_e330, _e332, vec3(_e333));
}

fn debugDraw_u0028_() -> i32 {
    let _e277 = mapRegion_1[3u];
    return (i32(_e277) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e290 = (*view);
    if (_e290 == 1i) {
        let _e292 = (*base);
        param_4 = _e292;
        let _e293 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e293;
    } else {
        let _e294 = (*view);
        if (_e294 == 2i) {
            let _e296 = (*n_1);
            c_4 = clamp(((_e296 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e303 = (*view);
            if (_e303 == 3i) {
                let _e305 = (*roughness_1);
                c_4 = vec3(_e305);
            } else {
                let _e307 = (*view);
                if (_e307 == 4i) {
                    let _e309 = world_1;
                    let _e311 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e309, _e311.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e320 = (*view);
                    if (_e320 == 5i) {
                        let _e322 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e322 + 1i)) * 10368889u) & 16777215u);
                        let _e327 = id;
                        let _e331 = id;
                        let _e336 = id;
                        c_4 = (vec3<f32>(f32((_e327 >> u32(16i))), f32(((_e331 >> u32(8i)) & 255u)), f32((_e336 & 255u))) / vec3(255f));
                    } else {
                        let _e342 = (*view);
                        if (_e342 == 6i) {
                            let _e344 = (*direct);
                            param_5 = _e344;
                            let _e345 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e345;
                        } else {
                            let _e346 = (*view);
                            if (_e346 == 7i) {
                                let _e348 = (*indirect);
                                param_6 = _e348;
                                let _e349 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e349;
                            } else {
                                let _e350 = (*view);
                                if (_e350 == 8i) {
                                    let _e352 = (*reflection);
                                    param_7 = _e352;
                                    let _e353 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e353;
                                } else {
                                    let _e354 = (*view);
                                    if (_e354 == 9i) {
                                        let _e356 = (*shadow);
                                        c_4 = vec3(_e356);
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
    let _e358 = c_4;
    return vec4<f32>(_e358.x, _e358.y, _e358.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e282 = unnamed_1.rainMap[2i][1u];
    side = i32(_e282);
    let _e284 = side;
    let _e286 = (*at);
    (*at) = (_e286 & vec2((_e284 - 1i)));
    let _e289 = (*layer);
    let _e290 = side;
    let _e296 = (*at)[0u];
    let _e301 = (*at)[1u];
    let _e303 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e289 * (_e290 >> u32(2i)))) + (_e296 >> u32(2i))), _e301), 0i);
    let _e305 = (*at)[0u];
    let _e306 = (_e305 & 3i);
    return select(select(select(_e303[0i], _e303[1i], (1i == _e306)), _e303[2i], (2i == _e306)), _e303[3i], (3i == _e306));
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
    var phi_2309_: bool;

    let _e297 = (*layer_1);
    if (_e297 == 0i) {
        let _e302 = unnamed_1.rainMap[2i][2u];
        local_3 = _e302;
    } else {
        let _e306 = unnamed_1.rainMap[2i][3u];
        local_3 = _e306;
    }
    let _e307 = local_3;
    if (_e307 < 0.5f) {
        return 0f;
    }
    let _e309 = (*layer_1);
    let _e312 = unnamed_1.rainMap[_e309];
    window = _e312;
    let _e313 = (*p);
    let _e315 = window;
    let _e318 = (*p)[1u];
    let _e324 = unnamed_1.rainMap[2i][0u];
    let _e327 = (*n_2);
    at_1 = ((((_e313.xz + (_e315.zw * _e318)) / vec2(_e324)) + (_e327.xz * 1.5f)) - vec2(0.5f));
    let _e334 = (*p)[1u];
    let _e338 = unnamed_1.rainMap[2i][0u];
    let _e341 = (*n_2)[1u];
    height = (_e334 + ((1.5f * _e338) * _e341));
    let _e344 = at_1;
    first = floor(_e344);
    let _e346 = first;
    let _e347 = window;
    inside = (_e346 - _e347.xy);
    let _e350 = inside;
    let _e352 = any((_e350 < vec2<f32>(0f, 0f)));
    phi_2309_ = _e352;
    if !(_e352) {
        let _e354 = inside;
        let _e358 = unnamed_1.rainMap[2i][1u];
        phi_2309_ = any((_e354 >= vec2((_e358 - 1f))));
    }
    let _e364 = phi_2309_;
    if _e364 {
        return 0f;
    }
    let _e365 = first;
    texel = vec2<i32>(_e365);
    let _e367 = at_1;
    let _e368 = first;
    f = (_e367 - _e368);
    let _e370 = texel;
    param_8 = _e370;
    let _e371 = (*layer_1);
    param_9 = _e371;
    let _e372 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_8), (&param_9));
    let _e373 = texel;
    param_10 = (_e373 + vec2<i32>(1i, 0i));
    let _e375 = (*layer_1);
    param_11 = _e375;
    let _e376 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_10), (&param_11));
    let _e377 = texel;
    param_12 = (_e377 + vec2<i32>(0i, 1i));
    let _e379 = (*layer_1);
    param_13 = _e379;
    let _e380 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_12), (&param_13));
    let _e381 = texel;
    param_14 = (_e381 + vec2<i32>(1i, 1i));
    let _e383 = (*layer_1);
    param_15 = _e383;
    let _e384 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_14), (&param_15));
    above = vec4<f32>(_e372, _e376, _e380, _e384);
    let _e386 = above;
    let _e387 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e386 > vec4(_e387)));
    let _e392 = covered[0u];
    let _e394 = covered[1u];
    let _e396 = f[0u];
    let _e399 = covered[2u];
    let _e401 = covered[3u];
    let _e403 = f[0u];
    let _e406 = f[1u];
    return mix(mix(_e392, _e394, _e396), mix(_e399, _e401, _e403), _e406);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e280 = (*v_1);
    let _e281 = (*v_1);
    length2_ = dot(_e280, _e281);
    let _e283 = length2_;
    if (_e283 > 0.00000000000000000001f) {
        let _e285 = (*v_1);
        let _e286 = length2_;
        local_4 = (_e285 * inverseSqrt(_e286));
    } else {
        let _e289 = (*fallback);
        local_4 = _e289;
    }
    let _e290 = local_4;
    return _e290;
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

    let _e290 = unnamed_1.weatherData[1i][3u];
    count = i32(_e290);
    let _e294 = unnamed_1.weatherData[2i];
    let _e299 = unnamed_1.weatherData[3i][3u];
    slant = (_e294.xy / vec2(max(_e299, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e303 = i;
        if (_e303 < 8i) {
            let _e305 = i;
            let _e306 = count;
            if (_e305 >= _e306) {
                break;
            }
            let _e308 = i;
            let _e313 = unnamed_1.weatherData[(4i + (2i * _e308))];
            lo = _e313.xyz;
            let _e315 = i;
            let _e320 = unnamed_1.weatherData[(5i + (2i * _e315))];
            hi = _e320.xyz;
            let _e323 = lo[1u];
            let _e325 = (*p_1)[1u];
            h = (_e323 - _e325);
            let _e327 = h;
            if (_e327 < 0f) {
                continue;
            }
            let _e329 = (*p_1);
            let _e331 = slant;
            let _e332 = h;
            q = (_e329.xz - (_e331 * _e332));
            let _e336 = q[0u];
            let _e338 = lo[0u];
            let _e341 = hi[0u];
            let _e343 = q[0u];
            let _e347 = q[1u];
            let _e349 = lo[2u];
            let _e352 = hi[2u];
            let _e354 = q[1u];
            inside_1 = min(min((_e336 - _e338), (_e341 - _e343)), min((_e347 - _e349), (_e352 - _e354)));
            let _e358 = h;
            edge = (0.08f + (0.03f * _e358));
            let _e361 = cover;
            let _e362 = edge;
            let _e364 = edge;
            let _e365 = inside_1;
            cover = max(_e361, smoothstep(-(_e362), _e364, _e365));
            continue;
        } else {
            break;
        }
        continuing {
            let _e368 = i;
            i = (_e368 + 1i);
        }
    }
    let _e370 = cover;
    return _e370;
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

    let _e292 = unnamed_1.weatherData[1i][2u];
    flash = _e292;
    let _e293 = flash;
    if (NO_WEATHER || (_e293 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e296 = world_1;
    param_16 = _e296;
    let _e297 = shelterCover_u0028_vf3_u003b((&param_16));
    let _e298 = surfaceNormal_1;
    param_17 = _e298;
    param_18 = vec3<f32>(0f, 1f, 0f);
    let _e299 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_17), (&param_18));
    let _e300 = world_1;
    param_19 = _e300;
    param_20 = _e299;
    param_21 = 0i;
    let _e301 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_19), (&param_20), (&param_21));
    cover_1 = max(_e297, _e301);
    let _e303 = cover_1;
    open = (1f - (0.75f * _e303));
    let _e306 = flash;
    let _e307 = open;
    let _e311 = unnamed_1.weatherData[3i];
    let _e314 = (*base_1);
    let _e316 = (*metallic);
    let _e319 = (*ao);
    let _e322 = (*n_3)[1u];
    return (((((_e311.xyz * (_e306 * _e307)) * _e314) * (1f - _e316)) * _e319) * (0.35f + (0.65f * max(_e322, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e278 = (*uv_2);
    let _e279 = (*pitch);
    let _e284 = (*pitch);
    return ((vec2(1f) + (_e278 * (_e279 - 2f))) / vec2(_e284));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2842_: bool;

    let _e278 = (*ray_1);
    a = abs(_e278);
    let _e281 = a[0u];
    let _e283 = a[1u];
    let _e284 = (_e281 >= _e283);
    phi_2842_ = _e284;
    if _e284 {
        let _e286 = a[0u];
        let _e288 = a[2u];
        phi_2842_ = (_e286 >= _e288);
    }
    let _e291 = phi_2842_;
    if _e291 {
        let _e293 = (*ray_1)[0u];
        return select(1i, 0i, (_e293 >= 0f));
    }
    let _e297 = a[1u];
    let _e299 = a[2u];
    if (_e297 >= _e299) {
        let _e302 = (*ray_1)[1u];
        return select(3i, 2i, (_e302 >= 0f));
    }
    let _e306 = (*ray_1)[2u];
    return select(5i, 4i, (_e306 >= 0f));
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

    let _e286 = (*d_1);
    param_22 = _e286;
    let _e287 = pointFace_u0028_vf3_u003b((&param_22));
    face = _e287;
    let _e288 = face;
    if (_e288 < 2i) {
        let _e290 = face;
        if (_e290 == 0i) {
            let _e293 = (*d_1)[2u];
            local_5 = -(_e293);
        } else {
            let _e296 = (*d_1)[2u];
            local_5 = _e296;
        }
        let _e297 = local_5;
        let _e299 = (*d_1)[1u];
        let _e303 = (*d_1)[0u];
        st = (vec2<f32>(_e297, -(_e299)) / vec2(abs(_e303)));
    } else {
        let _e307 = face;
        if (_e307 < 4i) {
            let _e310 = (*d_1)[0u];
            let _e311 = face;
            if (_e311 == 2i) {
                let _e314 = (*d_1)[2u];
                local_6 = _e314;
            } else {
                let _e316 = (*d_1)[2u];
                local_6 = -(_e316);
            }
            let _e318 = local_6;
            let _e321 = (*d_1)[1u];
            st = (vec2<f32>(_e310, _e318) / vec2(abs(_e321)));
        } else {
            let _e325 = face;
            if (_e325 == 4i) {
                let _e328 = (*d_1)[0u];
                local_7 = _e328;
            } else {
                let _e330 = (*d_1)[0u];
                local_7 = -(_e330);
            }
            let _e332 = local_7;
            let _e334 = (*d_1)[1u];
            let _e338 = (*d_1)[2u];
            st = (vec2<f32>(_e332, -(_e334)) / vec2(abs(_e338)));
        }
    }
    let _e342 = face;
    let _e345 = st;
    param_23 = ((_e345 * 0.5f) + vec2(0.5f));
    let _e349 = (*pitch_1);
    param_24 = _e349;
    let _e350 = innerTile_u0028_vf2_u003b_f1_u003b((&param_23), (&param_24));
    return (vec2<f32>(f32(_e342), 0f) + _e350);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_25: vec3<f32>;
    var param_26: f32;

    let _e285 = unnamed_1.localLights[0i][2u];
    c_5 = _e285;
    let _e289 = unnamed_1.localLights[0i][3u];
    s = _e289;
    let _e290 = c_5;
    let _e292 = (*direction)[0u];
    let _e294 = s;
    let _e296 = (*direction)[2u];
    let _e300 = (*direction)[1u];
    let _e301 = s;
    let _e303 = (*direction)[0u];
    let _e305 = c_5;
    let _e307 = (*direction)[2u];
    param_25 = vec3<f32>(((_e290 * _e292) - (_e294 * _e296)), _e300, ((_e301 * _e303) + (_e305 * _e307)));
    let _e311 = (*pitch_2);
    param_26 = _e311;
    let _e312 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_25), (&param_26));
    return _e312;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e279 = (*face_1);
    let _e280 = (*layer_2);
    let _e285 = (*grid);
    let _e287 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e279 + vec2<f32>(0f, (6f + (8f * _e280)))) / _e285), 0f);
    return _e287.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e283 = (*roughness_2);
    row = (_e283 * 5f);
    let _e285 = (*face_2);
    let _e286 = row;
    let _e288 = (*layer_3);
    lo_1 = (_e285 + vec2<f32>(0f, (floor(_e286) + (8f * _e288))));
    let _e293 = (*face_2);
    let _e294 = row;
    let _e296 = (*layer_3);
    hi_1 = (_e293 + vec2<f32>(0f, (ceil(_e294) + (8f * _e296))));
    let _e301 = lo_1;
    let _e302 = (*grid_1);
    let _e304 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e301 / _e302), 0f);
    let _e306 = hi_1;
    let _e307 = (*grid_1);
    let _e309 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e306 / _e307), 0f);
    let _e311 = row;
    return mix(_e304.xyz, _e309.xyz, vec3(fract(_e311)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e286 = (*i_1);
    let _e291 = unnamed_1.reflectionData[(4i + (2i * _e286))];
    center = _e291.xyz;
    let _e293 = (*i_1);
    let _e298 = unnamed_1.reflectionData[(5i + (2i * _e293))];
    extents = _e298.xyz;
    let _e300 = center;
    let _e301 = extents;
    let _e303 = (*p_2);
    low = ((_e300 - _e301) - _e303);
    let _e305 = center;
    let _e306 = extents;
    let _e308 = (*p_2);
    high = ((_e305 + _e306) - _e308);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e310 = axis;
        if (_e310 < 3i) {
            let _e312 = axis;
            let _e314 = (*r)[_e312];
            if (abs(_e314) >= 0.000001f) {
                let _e317 = t;
                let _e318 = axis;
                let _e320 = low[_e318];
                let _e321 = axis;
                let _e323 = (*r)[_e321];
                let _e325 = axis;
                let _e327 = high[_e325];
                let _e328 = axis;
                let _e330 = (*r)[_e328];
                t = min(_e317, max((_e320 / _e323), (_e327 / _e330)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e334 = axis;
            axis = (_e334 + 1i);
        }
    }
    let _e336 = t;
    if (_e336 < 100000000000000000000000000000f) {
        let _e338 = (*p_2);
        let _e339 = (*r);
        let _e340 = t;
        let _e344 = center;
        local_8 = ((_e338 + (_e339 * max(_e340, 0f))) - _e344);
    } else {
        let _e346 = (*r);
        local_8 = _e346;
    }
    let _e347 = local_8;
    return _e347;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e283 = (*i_2);
    let _e288 = unnamed_1.reflectionData[(4i + (2i * _e283))];
    shape = _e288;
    let _e289 = (*i_2);
    let _e294 = unnamed_1.reflectionData[(5i + (2i * _e289))];
    size_1 = _e294;
    let _e295 = size_1;
    let _e297 = (*p_3);
    let _e298 = shape;
    inside_2 = (_e295.xyz - abs((_e297 - _e298.xyz)));
    let _e304 = inside_2[0u];
    let _e306 = inside_2[1u];
    let _e308 = inside_2[2u];
    margin = min(_e304, min(_e306, _e308));
    let _e311 = margin;
    if (_e311 <= 0f) {
        return 0f;
    }
    let _e314 = shape[3u];
    if (_e314 > 0f) {
        let _e316 = margin;
        let _e318 = shape[3u];
        local_9 = min((_e316 / _e318), 1f);
    } else {
        local_9 = 1f;
    }
    let _e321 = local_9;
    return _e321;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e280 = unnamed_1.bakedLight[0i];
    let _e283 = (*x);
    let _e284 = (*y);
    let _e287 = textureLoad(environmentMapTexture, (vec2<i32>(_e280.xy) + vec2<i32>(_e283, _e284)), 0i);
    return _e287;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e279 = (*d_2);
    a_1 = abs(_e279);
    let _e281 = (*d_2);
    let _e284 = a_1[0u];
    let _e286 = a_1[1u];
    let _e289 = a_1[2u];
    p_4 = (_e281.xy / vec2(((_e284 + _e286) + _e289)));
    let _e294 = (*d_2)[2u];
    if (_e294 < 0f) {
        let _e296 = p_4;
        let _e302 = p_4[0u];
        let _e306 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e296.yx)) * vec2<f32>(select(-1f, 1f, (_e302 >= 0f)), select(-1f, 1f, (_e306 >= 0f))));
    }
    let _e311 = p_4;
    return ((_e311 * 0.5f) + vec2(0.5f));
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

    let _e324 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e324.xyz);
    let _e328 = count_1[0u];
    if (_e328 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e332 = unnamed_1.bakedLight[2i];
    spacing = _e332.xyz;
    let _e334 = count_1;
    last = vec3<f32>((_e334 - vec3(1i)));
    let _e338 = world_1;
    let _e341 = unnamed_1.bakedLight[1i];
    let _e344 = spacing;
    cell = ((_e338 - _e341.xyz) / _e344);
    let _e346 = cell;
    let _e348 = cell;
    let _e349 = last;
    beyond = max(max(-(_e346), (_e348 - _e349)), vec3<f32>(0f, 0f, 0f));
    let _e354 = beyond[0u];
    let _e356 = beyond[1u];
    let _e358 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e354, max(_e356, _e358)))), 1f);
    let _e364 = inside_3;
    if (_e364 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e367 = spacing[0u];
    let _e369 = spacing[1u];
    let _e371 = spacing[2u];
    nearest = min(_e367, min(_e369, _e371));
    let _e374 = world_1;
    let _e375 = (*n_4);
    let _e377 = (*v_2);
    let _e381 = nearest;
    from_ = (_e374 + ((((_e375 * 0.6f) + (_e377 * 0.4f)) * 0.25f) * _e381));
    let _e384 = cell;
    let _e386 = last;
    low_1 = vec3<i32>(clamp(floor(_e384), vec3<f32>(0f, 0f, 0f), _e386));
    let _e389 = cell;
    let _e390 = low_1;
    part = clamp((_e389 - vec3<f32>(_e390)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e397 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e397) / 8i);
    let _e400 = (*n_4);
    across = vec4<f32>(1f, _e400.x, _e400.y, _e400.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e405 = i_3;
        if (_e405 < 8i) {
            let _e407 = i_3;
            let _e409 = i_3;
            let _e413 = i_3;
            corner = vec3<i32>((_e407 & 1i), ((_e409 >> u32(1i)) & 1i), (_e413 >> u32(2i)));
            let _e417 = part;
            let _e420 = part;
            let _e421 = corner;
            share = mix((vec3(1f) - _e417), _e420, vec3<f32>(_e421));
            let _e425 = share[0u];
            let _e427 = share[1u];
            let _e430 = share[2u];
            weight = ((_e425 * _e427) * _e430);
            let _e432 = weight;
            if (_e432 < 0.0001f) {
                continue;
            }
            let _e434 = low_1;
            let _e435 = corner;
            let _e437 = count_1;
            at_2 = min((_e434 + _e435), (_e437 - vec3(1i)));
            let _e442 = at_2[2u];
            let _e444 = count_1[1u];
            let _e447 = at_2[1u];
            let _e450 = count_1[0u];
            let _e453 = at_2[0u];
            index = ((((_e442 * _e444) + _e447) * _e450) + _e453);
            let _e455 = index;
            let _e456 = columns;
            x_1 = ((_e455 - (i32(floor((f32(_e455) / f32(_e456)))) * _e456)) * 8i);
            let _e468 = unnamed_1.bakedLight[1i][3u];
            let _e470 = index;
            let _e471 = columns;
            y_1 = (i32(_e468) + ((_e470 / _e471) * 9i));
            let _e477 = unnamed_1.bakedLight[1i];
            let _e479 = at_2;
            let _e481 = spacing;
            probe = (_e477.xyz + (vec3<f32>(_e479) * _e481));
            let _e484 = probe;
            let _e485 = world_1;
            param_27 = (_e484 - _e485);
            let _e487 = (*n_4);
            param_28 = _e487;
            let _e488 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
            let _e489 = (*n_4);
            facing = ((0.5f * dot(_e488, _e489)) + 0.5f);
            let _e493 = facing;
            let _e494 = facing;
            let _e497 = weight;
            weight = (_e497 * ((_e493 * _e494) + 0.05f));
            let _e499 = from_;
            let _e500 = probe;
            away_1 = (_e499 - _e500);
            let _e502 = away_1;
            range = length(_e502);
            let _e504 = x_1;
            let _e506 = y_1;
            let _e512 = away_1;
            param_29 = _e512;
            let _e513 = (*n_4);
            param_30 = _e513;
            let _e514 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
            param_31 = _e514;
            let _e515 = octahedral_u0028_vf3_u003b((&param_31));
            tile = ((vec2<f32>(f32(_e504), f32((_e506 + 1i))) + vec2(1f)) + (_e515 * 6f));
            let _e520 = unnamed_1.bakedLight[0i];
            let _e522 = tile;
            let _e524 = textureDimensions(environmentMapTexture, 0i);
            let _e528 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e520.xy + _e522) / vec2<f32>(vec2<i32>(_e524))), 0f);
            moments = _e528.xy;
            let _e530 = range;
            let _e532 = moments[0u];
            if (_e530 > _e532) {
                let _e535 = moments[1u];
                let _e537 = moments[0u];
                let _e539 = moments[0u];
                variance = abs((_e535 - (_e537 * _e539)));
                let _e543 = range;
                let _e545 = moments[0u];
                past = (_e543 - _e545);
                let _e547 = variance;
                let _e548 = variance;
                let _e549 = past;
                let _e550 = past;
                seen = (_e547 / max((_e548 + (_e549 * _e550)), 0.00000001f));
                let _e555 = seen;
                let _e556 = seen;
                let _e558 = seen;
                let _e561 = weight;
                weight = (_e561 * max(((_e555 * _e556) * _e558), 0.0001f));
            }
            let _e563 = x_1;
            param_32 = (_e563 + 3i);
            let _e565 = y_1;
            param_33 = _e565;
            let _e566 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_32), (&param_33));
            if (_e566.x < 0.5f) {
                let _e569 = weight;
                weight = (_e569 * 0.001f);
            }
            let _e571 = weight;
            let _e572 = x_1;
            param_34 = _e572;
            let _e573 = y_1;
            param_35 = _e573;
            let _e574 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_34), (&param_35));
            let _e575 = across;
            let _e577 = x_1;
            param_36 = (_e577 + 1i);
            let _e579 = y_1;
            param_37 = _e579;
            let _e580 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_36), (&param_37));
            let _e581 = across;
            let _e583 = x_1;
            param_38 = (_e583 + 2i);
            let _e585 = y_1;
            param_39 = _e585;
            let _e586 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_38), (&param_39));
            let _e587 = across;
            let _e592 = light_3;
            light_3 = (_e592 + (max(vec3<f32>(dot(_e574, _e575), dot(_e580, _e581), dot(_e586, _e587)), vec3<f32>(0f, 0f, 0f)) * _e571));
            let _e594 = weight;
            let _e595 = total;
            total = (_e595 + _e594);
            continue;
        } else {
            break;
        }
        continuing {
            let _e597 = i_3;
            i_3 = (_e597 + 1i);
        }
    }
    let _e599 = light_3;
    let _e600 = total;
    let _e603 = (_e599 / vec3(max(_e600, 0.000000000001f)));
    let _e604 = inside_3;
    return vec4<f32>(_e603.x, _e603.y, _e603.z, _e604);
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

    let _e290 = lightmapCoord_1[2u];
    chart = i32((_e290 + 0.5f));
    let _e296 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e296);
    let _e298 = chart;
    let _e299 = width;
    let _e310 = unnamed_1.bakedLight[2i][3u];
    let _e312 = chart;
    let _e313 = width;
    param_40 = (_e298 - (i32(floor((f32(_e298) / f32(_e299)))) * _e299));
    param_41 = (i32(_e310) + (_e312 / _e313));
    let _e316 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_40), (&param_41));
    place = _e316;
    let _e319 = unnamed_1.bakedLight[0i];
    let _e321 = place;
    let _e326 = lightmapCoord_1;
    let _e329 = place;
    at_3 = (((_e319.xy + _e321.xy) + vec2(0.5f)) + (clamp(_e326.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e329.zw - vec2(1f))));
    let _e335 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e335));
    let _e338 = at_3;
    let _e339 = size_2;
    let _e341 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e338 / _e339), 0f);
    light_4 = _e341.xyz;
    let _e343 = at_3;
    let _e347 = unnamed_1.bakedLight[0i][3u];
    let _e350 = size_2;
    let _e352 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e343 + vec2<f32>(0f, _e347)) / _e350), 0f);
    from_1 = _e352.xyz;
    let _e354 = from_1;
    let _e355 = surfaceNormal_1;
    param_42 = _e355;
    let _e356 = (*n_5);
    param_43 = _e356;
    let _e357 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    flatLight = (1f + max(dot(_e354, _e357), 0f));
    let _e361 = light_4;
    let _e362 = from_1;
    let _e363 = (*n_5);
    let _e366 = flatLight;
    return (_e361 * clamp(((1f + dot(_e362, _e363)) / _e366), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var phi_5079_: bool;

    phi_5079_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e286 = unnamed_1.bakedLight[0i][2u];
        phi_5079_ = (_e286 < 0.5f);
    }
    let _e289 = phi_5079_;
    if _e289 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e292 = unnamed_1.skyLight[1i];
    let _e293 = _e292.xyz;
    let _e299 = lightmapCoord_1[2u];
    if (_e299 > -0.5f) {
        let _e301 = (*n_6);
        param_44 = _e301;
        let _e302 = lightmapLight_u0028_vf3_u003b((&param_44));
        local_10 = vec4<f32>(_e302.x, _e302.y, _e302.z, 1f);
    } else {
        let _e307 = (*n_6);
        param_45 = _e307;
        let _e308 = (*v_3);
        param_46 = _e308;
        let _e309 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
        local_10 = _e309;
    }
    let _e310 = local_10;
    return (vec4<f32>(_e293.x, _e293.y, _e293.z, 1f) * _e310);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4561_: bool;

    phi_4561_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e280 = unnamed_1.reflectionData[3i][0u];
        phi_4561_ = (_e280 < 0.5f);
    }
    let _e283 = phi_4561_;
    if _e283 {
        return 1f;
    }
    let _e284 = gl_FragCoord_1;
    let _e287 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e284.xy), 0i);
    return _e287.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e278 = (*ndc_1);
    uv_3 = ((_e278.xy * 0.5f) + vec2(0.5f));
    let _e284 = uv_3[1u];
    uv_3[1u] = (1f - _e284);
    let _e287 = uv_3;
    return _e287;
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
    var phi_3965_: bool;
    var phi_3972_: bool;
    var phi_3980_: bool;
    var phi_3987_: bool;
    var phi_4091_: bool;
    var phi_4112_: bool;

    let _e331 = unnamed_1.reflectionData[0i];
    settings = _e331;
    let _e334 = unnamed_1.reflectionData[1i];
    history = _e334;
    phi_3965_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e339 = unnamed_1.reflectionData[3i][1u];
        phi_3965_ = (_e339 < 0.5f);
    }
    let _e342 = phi_3965_;
    phi_3972_ = _e342;
    if !(_e342) {
        let _e345 = history[2u];
        phi_3972_ = (_e345 < 0.5f);
    }
    let _e348 = phi_3972_;
    phi_3980_ = _e348;
    if !(_e348) {
        let _e350 = (*roughness_3);
        let _e352 = history[0u];
        phi_3980_ = (_e350 >= _e352);
    }
    let _e355 = phi_3980_;
    phi_3987_ = _e355;
    if !(_e355) {
        let _e358 = settings[0u];
        phi_3987_ = (_e358 <= 0f);
    }
    let _e361 = phi_3987_;
    if _e361 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e362 = (*v_4);
    let _e364 = (*n_7);
    r_1 = reflect(-(_e362), _e364);
    let _e367 = settings[1u];
    reach_1 = _e367;
    let _e369 = settings[3u];
    thickness = _e369;
    let _e371 = settings[2u];
    steps = i32(_e371);
    let _e374 = unnamed.camera;
    let _e376 = world_1;
    eyeDistance = distance(_e374.xyz, _e376);
    let _e378 = world_1;
    let _e379 = (*n_7);
    let _e380 = eyeDistance;
    start = (_e378 + (_e379 * max(0.01f, (0.002f * _e380))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e385 = k;
        if (_e385 <= 64i) {
            let _e387 = k;
            let _e388 = steps;
            if (_e387 > _e388) {
                break;
            }
            let _e390 = k;
            let _e392 = steps;
            f_1 = (f32(_e390) / f32(_e392));
            let _e395 = reach_1;
            let _e396 = f_1;
            let _e398 = f_1;
            t_1 = ((_e395 * _e396) * _e398);
            let _e400 = start;
            let _e401 = r_1;
            let _e402 = t_1;
            q_1 = (_e400 + (_e401 * _e402));
            let _e407 = unnamed_1.reflectionMatrices[0i];
            let _e408 = q_1;
            clip = (_e407 * vec4<f32>(_e408.x, _e408.y, _e408.z, 1f));
            let _e415 = clip[3u];
            if (_e415 <= 0f) {
                break;
            }
            let _e417 = clip;
            let _e420 = clip[3u];
            ndc_2 = (_e417.xyz / vec3(_e420));
            let _e423 = ndc_2;
            let _e427 = any((abs(_e423.xy) > vec2<f32>(1f, 1f)));
            phi_4091_ = _e427;
            if !(_e427) {
                let _e430 = ndc_2[2u];
                phi_4091_ = (_e430 > 1f);
            }
            let _e433 = phi_4091_;
            if _e433 {
                break;
            }
            let _e434 = ndc_2;
            param_47 = _e434;
            let _e435 = historyUV_u0028_vf3_u003b((&param_47));
            let _e436 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e435, 0f);
            d_3 = _e436.x;
            let _e438 = d_3;
            let _e439 = (_e438 < 0.9999998f);
            phi_4112_ = _e439;
            if _e439 {
                let _e440 = d_3;
                let _e442 = ndc_2[2u];
                phi_4112_ = (_e440 < _e442);
            }
            let _e445 = phi_4112_;
            if _e445 {
                let _e448 = unnamed_1.reflectionMatrices[1i];
                let _e449 = ndc_2;
                let _e450 = _e449.xy;
                let _e451 = d_3;
                h_1 = (_e448 * vec4<f32>(_e450.x, _e450.y, _e451, 1f));
                let _e457 = unnamed.camera;
                let _e459 = q_1;
                let _e462 = unnamed.camera;
                let _e464 = h_1;
                let _e467 = h_1[3u];
                gap_1 = (distance(_e457.xyz, _e459) - distance(_e462.xyz, (_e464.xyz / vec3(_e467))));
                let _e472 = gap_1;
                let _e473 = thickness;
                let _e474 = t_1;
                let _e475 = last_1;
                if (_e472 < (_e473 + (_e474 - _e475))) {
                    let _e479 = t_1;
                    found = _e479;
                    break;
                }
            }
            let _e480 = t_1;
            last_1 = _e480;
            continue;
        } else {
            break;
        }
        continuing {
            let _e481 = k;
            k = (_e481 + 1i);
        }
    }
    let _e483 = found;
    if (_e483 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e485 = last_1;
    lo_2 = _e485;
    let _e486 = found;
    hi_2 = _e486;
    k_1 = 0i;
    loop {
        let _e487 = k_1;
        if (_e487 < 6i) {
            let _e489 = lo_2;
            let _e490 = hi_2;
            mid = (0.5f * (_e489 + _e490));
            let _e495 = unnamed_1.reflectionMatrices[0i];
            let _e496 = start;
            let _e497 = r_1;
            let _e498 = mid;
            let _e500 = (_e496 + (_e497 * _e498));
            clip_1 = (_e495 * vec4<f32>(_e500.x, _e500.y, _e500.z, 1f));
            let _e506 = clip_1;
            let _e509 = clip_1[3u];
            ndc_3 = (_e506.xyz / vec3(_e509));
            let _e512 = ndc_3;
            param_48 = _e512;
            let _e513 = historyUV_u0028_vf3_u003b((&param_48));
            let _e514 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e513, 0f);
            d_4 = _e514.x;
            let _e516 = d_4;
            let _e518 = ndc_3[2u];
            if (_e516 < _e518) {
                let _e520 = mid;
                hi_2 = _e520;
            } else {
                let _e521 = mid;
                lo_2 = _e521;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e522 = k_1;
            k_1 = (_e522 + 1i);
        }
    }
    let _e526 = unnamed_1.reflectionMatrices[0i];
    let _e527 = start;
    let _e528 = r_1;
    let _e529 = hi_2;
    let _e531 = (_e527 + (_e528 * _e529));
    clip_2 = (_e526 * vec4<f32>(_e531.x, _e531.y, _e531.z, 1f));
    let _e537 = clip_2;
    let _e540 = clip_2[3u];
    ndc_4 = (_e537.xyz / vec3(_e540));
    let _e543 = ndc_4;
    param_49 = _e543;
    let _e544 = historyUV_u0028_vf3_u003b((&param_49));
    uv_4 = _e544;
    let _e545 = uv_4;
    let _e546 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e545, 0f);
    d_5 = _e546.x;
    let _e548 = d_5;
    if (_e548 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e552 = unnamed_1.reflectionMatrices[1i];
    let _e553 = ndc_4;
    let _e554 = _e553.xy;
    let _e555 = d_5;
    h_2 = (_e552 * vec4<f32>(_e554.x, _e554.y, _e555, 1f));
    let _e560 = h_2;
    let _e563 = h_2[3u];
    hit_1 = (_e560.xyz / vec3(_e563));
    let _e568 = unnamed_1.reflectionMatrices[2i];
    let _e569 = hit_1;
    before = (_e568 * vec4<f32>(_e569.x, _e569.y, _e569.z, 1f));
    let _e576 = before[3u];
    if (_e576 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e578 = before;
    let _e581 = before[3u];
    previous = (_e578.xyz / vec3(_e581));
    let _e584 = previous;
    if any((abs(_e584.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e589 = previous;
    param_50 = _e589;
    let _e590 = historyUV_u0028_vf3_u003b((&param_50));
    back = _e590;
    let _e591 = back;
    let _e592 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e591, 0f);
    pd = _e592.x;
    let _e594 = pd;
    if (_e594 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e598 = unnamed_1.reflectionMatrices[3i];
    let _e599 = previous;
    let _e600 = _e599.xy;
    let _e601 = pd;
    ph = (_e598 * vec4<f32>(_e600.x, _e600.y, _e601, 1f));
    let _e606 = thickness;
    let _e609 = unnamed.camera;
    let _e611 = hit_1;
    tolerance = max((0.5f * _e606), (0.02f * distance(_e609.xyz, _e611)));
    let _e615 = ph;
    let _e618 = ph[3u];
    let _e621 = hit_1;
    let _e623 = tolerance;
    if (distance((_e615.xyz / vec3(_e618)), _e621) > _e623) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e625 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e625));
    let _e628 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e628));
    let _e633 = back;
    let _e634 = size_3;
    let _e637 = limit_1;
    let _e639 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e633, (vec2(0.5f) / _e634), _e637), 0f);
    c_6 = _e639.xyz;
    let _e641 = (*roughness_3);
    let _e642 = (*roughness_3);
    let _e644 = hi_2;
    let _e647 = unnamed.camera;
    let _e649 = hit_1;
    spread = min((((_e641 * _e642) * _e644) / max(distance(_e647.xyz, _e649), 0.1f)), 0.05f);
    let _e654 = spread;
    let _e656 = size_3[1u];
    if ((_e654 * _e656) >= 1f) {
        let _e659 = spread;
        let _e661 = size_3[1u];
        let _e664 = size_3[0u];
        let _e666 = spread;
        o = vec2<f32>(((_e659 * _e661) / _e664), _e666);
        let _e668 = back;
        let _e669 = o;
        let _e671 = size_3;
        let _e674 = limit_1;
        let _e676 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e668 + _e669), (vec2(0.5f) / _e671), _e674), 0f);
        let _e678 = c_6;
        c_6 = (_e678 + _e676.xyz);
        let _e680 = back;
        let _e681 = o;
        let _e683 = size_3;
        let _e686 = limit_1;
        let _e688 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e680 - _e681), (vec2(0.5f) / _e683), _e686), 0f);
        let _e690 = c_6;
        c_6 = (_e690 + _e688.xyz);
        let _e692 = back;
        let _e694 = o[0u];
        let _e696 = o[1u];
        let _e700 = size_3;
        let _e703 = limit_1;
        let _e705 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e692 + vec2<f32>(_e694, -(_e696))), (vec2(0.5f) / _e700), _e703), 0f);
        let _e707 = c_6;
        c_6 = (_e707 + _e705.xyz);
        let _e709 = back;
        let _e711 = o[0u];
        let _e714 = o[1u];
        let _e717 = size_3;
        let _e720 = limit_1;
        let _e722 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e709 + vec2<f32>(-(_e711), _e714)), (vec2(0.5f) / _e717), _e720), 0f);
        let _e724 = c_6;
        c_6 = (_e724 + _e722.xyz);
        let _e726 = c_6;
        c_6 = (_e726 * 0.2f);
    }
    let _e729 = surfaceMode[1u];
    if (_e729 < 0.5f) {
        let _e731 = c_6;
        param_51 = _e731;
        let _e732 = srgbToLinear_u0028_vf3_u003b((&param_51));
        c_6 = _e732;
    }
    let _e735 = unnamed.sun[3u];
    let _e737 = c_6;
    c_6 = (_e737 / vec3(max(_e735, 0.000001f)));
    let _e740 = uv_4;
    let _e741 = uv_4;
    let _e745 = back;
    let _e746 = back;
    edge_1 = min(min(_e740, (vec2(1f) - _e741)), min(_e745, (vec2(1f) - _e746)));
    let _e752 = edge_1[0u];
    let _e754 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e752, _e754));
    let _e757 = hi_2;
    let _e758 = reach_1;
    let _e762 = confidence;
    confidence = (_e762 * (1f - smoothstep(0.75f, 1f, (_e757 / _e758))));
    let _e765 = history[0u];
    let _e768 = history[0u];
    let _e769 = (*roughness_3);
    let _e772 = confidence;
    confidence = (_e772 * (1f - smoothstep((0.7f * _e765), _e768, _e769)));
    let _e774 = r_1;
    let _e775 = (*v_4);
    let _e779 = confidence;
    confidence = (_e779 * (1f - smoothstep(0.55f, 0.9f, dot(_e774, _e775))));
    let _e781 = c_6;
    let _e782 = max(_e781, vec3<f32>(0f, 0f, 0f));
    let _e783 = confidence;
    let _e785 = settings[0u];
    return vec4<f32>(_e782.x, _e782.y, _e782.z, (_e783 * _e785));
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

    let _e346 = unnamed_1.localLights[0i][1u];
    intensity = _e346;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e347 = (*n_8);
    param_52 = _e347;
    let _e348 = (*v_5);
    param_53 = _e348;
    let _e349 = (*roughness_4);
    param_54 = _e349;
    let _e350 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_52), (&param_53), (&param_54));
    traced = _e350;
    let _e351 = screenOcclusion_u0028_();
    let _e352 = (*ao_1);
    (*ao_1) = (_e352 * _e351);
    let _e354 = (*n_8);
    param_55 = _e354;
    let _e355 = (*v_5);
    param_56 = _e355;
    let _e356 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
    baked = _e356;
    let _e357 = intensity;
    if (_e357 < 0f) {
        let _e359 = baked;
        let _e362 = baked[3u];
        let _e365 = (*base_2);
        let _e367 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e359.xyz, vec3(_e362)) * _e365) * (1f - _e367));
        let _e371 = traced[3u];
        if (_e371 > 0f) {
            let _e373 = (*n_8);
            let _e374 = (*v_5);
            nv = clamp(dot(_e373, _e374), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e377 = (*roughness_4);
            let _e378 = c0_;
            let _e380 = c1_;
            q_2 = ((_e378 * _e377) + _e380);
            let _e383 = q_2[0u];
            let _e385 = q_2[0u];
            let _e387 = nv;
            let _e392 = q_2[0u];
            let _e395 = q_2[1u];
            a004_ = ((min((_e383 * _e385), exp2((-9.28f * _e387))) * _e392) + _e395);
            let _e397 = a004_;
            let _e399 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e397) + _e399.zw);
            let _e402 = traced;
            let _e405 = traced[3u];
            let _e407 = (*base_2);
            let _e408 = (*metallic_1);
            let _e412 = ab[0u];
            let _e415 = ab[1u];
            let _e419 = (*ao_1);
            (*reflection_1) = (((_e402.xyz * _e405) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e407, vec3(_e408)) * _e412) + vec3(_e415))) * _e419);
        }
        let _e421 = ambient;
        let _e422 = (*ao_1);
        let _e424 = (*reflection_1);
        return ((_e421 * _e422) + _e424);
    }
    let _e429 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e429, 1f);
    let _e431 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e431));
    let _e434 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e434).x) / 6f);
    let _e442 = unnamed_1.bakedLight[3i][3u];
    if (_e442 > 0f) {
        let _e447 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e447;
        let _e448 = textureDimensions(environmentMapTexture, 0i);
        let _e451 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e448)) / vec2(_e451));
    }
    let _e454 = (*v_5);
    let _e456 = (*n_8);
    r_2 = reflect(-(_e454), _e456);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e461 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e461);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e463 = i_4;
        if (_e463 < 4i) {
            let _e465 = i_4;
            let _e466 = probes;
            let _e468 = rest;
            if ((_e465 >= _e466) || (_e468 <= 0f)) {
                break;
            }
            let _e471 = i_4;
            param_57 = _e471;
            let _e472 = world_1;
            param_58 = _e472;
            let _e473 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e474 = rest;
            w = min(_e473, _e474);
            let _e476 = w;
            if (_e476 <= 0f) {
                continue;
            }
            let _e478 = w;
            let _e479 = i_4;
            let _e485 = unnamed_1.reflectionData[(5i + (2i * _e479))][3u];
            scale = (_e478 * _e485);
            let _e487 = scale;
            let _e488 = i_4;
            param_59 = _e488;
            let _e489 = world_1;
            param_60 = _e489;
            let _e490 = r_2;
            param_61 = _e490;
            let _e491 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e491;
            let _e492 = pitch_3;
            param_63 = _e492;
            let _e493 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e494 = i_4;
            param_64 = _e493;
            param_65 = f32((_e494 + 1i));
            let _e497 = (*roughness_4);
            param_66 = _e497;
            let _e498 = grid_2;
            param_67 = _e498;
            let _e499 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e501 = prefiltered;
            prefiltered = (_e501 + (_e499 * _e487));
            let _e503 = scale;
            let _e504 = (*n_8);
            param_68 = _e504;
            let _e505 = pitch_3;
            param_69 = _e505;
            let _e506 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e507 = i_4;
            param_70 = _e506;
            param_71 = f32((_e507 + 1i));
            let _e510 = grid_2;
            param_72 = _e510;
            let _e511 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e513 = irradianceOverPi;
            irradianceOverPi = (_e513 + (_e511 * _e503));
            let _e515 = w;
            let _e516 = rest;
            rest = (_e516 - _e515);
            continue;
        } else {
            break;
        }
        continuing {
            let _e518 = i_4;
            i_4 = (_e518 + 1i);
        }
    }
    let _e520 = rest;
    if (_e520 > 0f) {
        let _e522 = rest;
        let _e523 = intensity;
        let _e525 = r_2;
        param_73 = _e525;
        let _e526 = pitch_3;
        param_74 = _e526;
        let _e527 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e527;
        param_76 = 0f;
        let _e528 = (*roughness_4);
        param_77 = _e528;
        let _e529 = grid_2;
        param_78 = _e529;
        let _e530 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e532 = prefiltered;
        prefiltered = (_e532 + (_e530 * (_e522 * _e523)));
        let _e534 = rest;
        let _e535 = intensity;
        let _e537 = (*n_8);
        param_79 = _e537;
        let _e538 = pitch_3;
        param_80 = _e538;
        let _e539 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e539;
        param_82 = 0f;
        let _e540 = grid_2;
        param_83 = _e540;
        let _e541 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e543 = irradianceOverPi;
        irradianceOverPi = (_e543 + (_e541 * (_e534 * _e535)));
    }
    let _e546 = baked[3u];
    if (_e546 > 0f) {
        let _e548 = baked;
        let _e551 = irradianceOverPi;
        dark = min(1f, (dot(_e548.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e551, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e556 = dark;
        let _e558 = baked[3u];
        let _e560 = prefiltered;
        prefiltered = (_e560 * mix(1f, _e556, _e558));
        let _e562 = irradianceOverPi;
        let _e563 = baked;
        let _e566 = baked[3u];
        irradianceOverPi = mix(_e562, _e563.xyz, vec3(_e566));
    }
    let _e569 = prefiltered;
    let _e570 = traced;
    let _e573 = traced[3u];
    prefiltered = mix(_e569, _e570.xyz, vec3(_e573));
    let _e576 = (*n_8);
    let _e577 = (*v_5);
    let _e580 = (*roughness_4);
    param_84 = vec2<f32>(clamp(dot(_e576, _e577), 0f, 1f), _e580);
    let _e582 = pitch_3;
    param_85 = _e582;
    let _e583 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e583;
    let _e584 = lut;
    let _e586 = grid_2;
    let _e588 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e584 + vec2<f32>(0f, 7f)) / _e586), 0f);
    ab_1 = _e588.xy;
    let _e590 = (*base_2);
    let _e591 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e590, vec3(_e591));
    let _e594 = f0_;
    let _e596 = ab_1[0u];
    let _e599 = ab_1[1u];
    f_2 = ((_e594 * _e596) + vec3(_e599));
    let _e602 = (*ao_1);
    let _e603 = prefiltered;
    let _e605 = f_2;
    (*reflection_1) = ((_e603 * _e602) * _e605);
    let _e607 = (*reflection_1);
    let _e608 = (*ao_1);
    let _e609 = irradianceOverPi;
    let _e611 = (*base_2);
    let _e613 = (*metallic_1);
    let _e616 = f_2;
    return (_e607 + ((((_e609 * _e608) * _e611) * (1f - _e613)) * (vec3(1f) - _e616)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e277 = (*index_1);
    let _e279 = (*index_1);
    let _e283 = textureLoad(localLightDataTexture, vec2<i32>((_e277 & 255i), (_e279 >> u32(8i))), 0i);
    return _e283;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;
    var param_89: i32;

    let _e285 = unnamed_1.localLights[0i][0u];
    let _e288 = (*tile_1);
    at_4 = ((4i * i32(_e285)) + (4i * _e288));
    let _e291 = at_4;
    param_86 = _e291;
    let _e292 = lightTexel_u0028_i1_u003b((&param_86));
    let _e293 = at_4;
    param_87 = (_e293 + 1i);
    let _e295 = lightTexel_u0028_i1_u003b((&param_87));
    let _e296 = at_4;
    param_88 = (_e296 + 2i);
    let _e298 = lightTexel_u0028_i1_u003b((&param_88));
    let _e299 = at_4;
    param_89 = (_e299 + 3i);
    let _e301 = lightTexel_u0028_i1_u003b((&param_89));
    return mat4x4<f32>(vec4<f32>(_e292.x, _e292.y, _e292.z, _e292.w), vec4<f32>(_e295.x, _e295.y, _e295.z, _e295.w), vec4<f32>(_e298.x, _e298.y, _e298.z, _e298.w), vec4<f32>(_e301.x, _e301.y, _e301.z, _e301.w));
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
    var origin: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_3: vec2<f32>;
    var z: f32;
    var a_2: f32;
    var b: f32;
    var c_7: f32;
    var d_6: f32;
    var phi_3066_: bool;
    var phi_3077_: bool;

    let _e311 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e311));
    let _e315 = size_4[0u];
    tile_2 = vec2((_e315 / 6f));
    let _e318 = (*setting);
    slot = (i32(_e318) - 1i);
    let _e322 = size_4[1u];
    let _e324 = tile_2[1u];
    rows = i32(((_e322 / _e324) + 0.5f));
    let _e328 = (*distanceToLight);
    let _e331 = tile_2[0u];
    footprint = ((2f * _e328) / _e331);
    let _e333 = (*spot);
    if _e333 {
        let _e334 = (*outerCos);
        let _e335 = (*outerCos);
        let _e340 = (*outerCos);
        let _e344 = footprint;
        footprint = (_e344 * min(1f, (sqrt(max(0f, (1f - (_e334 * _e335)))) / max(0.001f, _e340))));
    }
    let _e346 = surfaceNormal_1;
    param_90 = _e346;
    param_91 = vec3<f32>(0f, 1f, 0f);
    let _e347 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_90), (&param_91));
    normal = _e347;
    let _e348 = normal;
    let _e349 = (*l);
    nl = dot(_e348, _e349);
    let _e351 = nl;
    if (_e351 < 0f) {
        let _e353 = normal;
        normal = -(_e353);
    }
    let _e355 = world_1;
    let _e356 = footprint;
    let _e357 = normal;
    let _e358 = nl;
    let _e359 = nl;
    let _e365 = (*l);
    receiver = (_e355 + (((_e357 * sqrt(max(0f, (1f - (_e358 * _e359))))) + (_e365 * 0.125f)) * _e356));
    let _e370 = (*spot);
    if _e370 {
        local_11 = 0i;
    } else {
        let _e371 = receiver;
        let _e372 = (*position);
        param_92 = (_e371 - _e372);
        let _e374 = pointFace_u0028_vf3_u003b((&param_92));
        local_11 = _e374;
    }
    let _e375 = local_11;
    face_3 = _e375;
    let _e376 = slot;
    let _e377 = rows;
    let _e379 = face_3;
    let _e381 = slot;
    let _e382 = rows;
    cell_1 = vec2<i32>(((_e376 / _e377) + _e379), (_e381 - (i32(floor((f32(_e381) / f32(_e382)))) * _e382)));
    let _e392 = cell_1[1u];
    let _e395 = cell_1[0u];
    param_93 = ((6i * _e392) + _e395);
    let _e397 = localShadowMatrix_u0028_i1_u003b((&param_93));
    let _e398 = receiver;
    clip_3 = (_e397 * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f));
    let _e405 = clip_3[3u];
    if (_e405 <= 0f) {
        return 1f;
    }
    let _e407 = clip_3;
    let _e410 = clip_3[3u];
    p_5 = (_e407.xyz / vec3(_e410));
    let _e414 = p_5[2u];
    let _e415 = (_e414 < 0f);
    phi_3066_ = _e415;
    if !(_e415) {
        let _e418 = p_5[2u];
        phi_3066_ = (_e418 > 1f);
    }
    let _e421 = phi_3066_;
    phi_3077_ = _e421;
    if !(_e421) {
        let _e423 = p_5;
        phi_3077_ = any((abs(_e423.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e429 = phi_3077_;
    if _e429 {
        return 1f;
    }
    let _e430 = p_5;
    uv_5 = ((_e430.xy * 0.5f) + vec2(0.5f));
    let _e436 = uv_5[1u];
    uv_5[1u] = (1f - _e436);
    let _e439 = uv_5;
    let _e440 = tile_2;
    texel_1 = ((_e439 * _e440) - vec2(0.5f));
    let _e444 = texel_1;
    first_1 = (floor(_e444) + vec2(0.5f));
    let _e448 = tile_2;
    let _e449 = cell_1;
    origin = (_e448 * vec2<f32>(_e449));
    let _e452 = origin;
    let _e453 = first_1;
    let _e454 = tile_2;
    let _e459 = size_4;
    lo_3 = ((_e452 + clamp(_e453, vec2<f32>(0.5f, 0.5f), (_e454 - vec2(0.5f)))) / _e459);
    let _e461 = origin;
    let _e462 = first_1;
    let _e465 = tile_2;
    let _e470 = size_4;
    hi_3 = ((_e461 + clamp((_e462 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e465 - vec2(0.5f)))) / _e470);
    let _e472 = texel_1;
    f_3 = fract(_e472);
    let _e475 = p_5[2u];
    z = (_e475 - 0.0000005f);
    let _e477 = z;
    let _e478 = lo_3;
    let _e479 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e478, 0f);
    a_2 = step(_e477, _e479.x);
    let _e482 = z;
    let _e484 = hi_3[0u];
    let _e486 = lo_3[1u];
    let _e488 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e484, _e486), 0f);
    b = step(_e482, _e488.x);
    let _e491 = z;
    let _e493 = lo_3[0u];
    let _e495 = hi_3[1u];
    let _e497 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e493, _e495), 0f);
    c_7 = step(_e491, _e497.x);
    let _e500 = z;
    let _e501 = hi_3;
    let _e502 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e501, 0f);
    d_6 = step(_e500, _e502.x);
    let _e505 = a_2;
    let _e506 = b;
    let _e508 = f_3[0u];
    let _e510 = c_7;
    let _e511 = d_6;
    let _e513 = f_3[0u];
    let _e516 = f_3[1u];
    let _e518 = (*setting);
    return mix(mix(mix(_e505, _e506, _e508), mix(_e510, _e511, _e513), _e516), 1f, fract(_e518));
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

    let _e300 = (*v_6);
    let _e301 = (*l_1);
    param_94 = (_e300 + _e301);
    let _e303 = (*n_9);
    param_95 = _e303;
    let _e304 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_94), (&param_95));
    h_3 = _e304;
    let _e305 = (*n_9);
    let _e306 = (*l_1);
    nl_1 = clamp(dot(_e305, _e306), 0f, 1f);
    let _e309 = (*n_9);
    let _e310 = (*v_6);
    nv_1 = clamp(dot(_e309, _e310), 0f, 1f);
    let _e313 = (*n_9);
    let _e314 = h_3;
    nh = clamp(dot(_e313, _e314), 0f, 1f);
    let _e317 = (*v_6);
    let _e318 = h_3;
    vh = clamp(dot(_e317, _e318), 0f, 1f);
    let _e321 = (*roughness_5);
    let _e322 = (*roughness_5);
    alpha = (_e321 * _e322);
    let _e324 = alpha;
    let _e325 = alpha;
    a2_ = (_e324 * _e325);
    let _e327 = nh;
    let _e328 = nh;
    let _e331 = a2_;
    let _e332 = nh;
    let _e334 = nh;
    f_4 = ((1f - (_e327 * _e328)) + ((_e331 * _e332) * _e334));
    let _e337 = a2_;
    let _e338 = f_4;
    let _e340 = f_4;
    distribution = (_e337 / ((3.1415927f * _e338) * _e340));
    let _e343 = nl_1;
    let _e344 = nv_1;
    let _e345 = nv_1;
    let _e347 = a2_;
    let _e350 = a2_;
    let _e354 = nv_1;
    let _e355 = nl_1;
    let _e356 = nl_1;
    let _e358 = a2_;
    let _e361 = a2_;
    smith = ((_e343 * sqrt((((_e344 * _e345) * (1f - _e347)) + _e350))) + (_e354 * sqrt((((_e355 * _e356) * (1f - _e358)) + _e361))));
    let _e366 = smith;
    if (_e366 > 0f) {
        let _e368 = (*highlight);
        let _e369 = distribution;
        let _e371 = smith;
        local_12 = ((_e368 * _e369) * (0.5f / _e371));
    } else {
        local_12 = 0f;
    }
    let _e374 = local_12;
    specular = _e374;
    let _e375 = vh;
    schlick = pow((1f - _e375), 5f);
    let _e378 = (*base_3);
    let _e381 = specular;
    let _e383 = schlick;
    dielectric = mix((_e378 / vec3(3.1415927f)), vec3(_e381), vec3((0.04f + (0.96f * _e383))));
    let _e388 = (*base_3);
    let _e389 = schlick;
    let _e392 = specular;
    metal = (mix(_e388, vec3<f32>(1f, 1f, 1f), vec3(_e389)) * _e392);
    let _e394 = nl_1;
    let _e396 = dielectric;
    let _e397 = metal;
    let _e398 = (*metallic_2);
    return (mix(_e396, _e397, vec3(_e398)) * (3.1415927f * _e394));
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
    var phi_1445_: bool;
    var phi_1491_: bool;
    var phi_1623_: bool;
    var phi_1630_: bool;

    let _e309 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e309;
    let _e310 = reach_2;
    let _e312 = (NO_CONTACT_SHADOWS || (_e310 <= 0f));
    phi_1445_ = _e312;
    if !(_e312) {
        let _e314 = (*n_10);
        let _e315 = (*l_2);
        phi_1445_ = (dot(_e314, _e315) <= 0f);
    }
    let _e319 = phi_1445_;
    if _e319 {
        return 1f;
    }
    let _e320 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e320));
    let _e324 = unnamed_1.cameraViewProjection;
    let _e325 = (*p_6);
    origin_1 = (_e324 * vec4<f32>(_e325.x, _e325.y, _e325.z, 1f));
    let _e332 = unnamed_1.cameraViewProjection;
    let _e333 = (*l_2);
    let _e334 = reach_2;
    let _e335 = (_e333 * _e334);
    delta = (_e332 * vec4<f32>(_e335.x, _e335.y, _e335.z, 0f));
    let _e341 = origin_1;
    let _e342 = delta;
    end = (_e341 + _e342);
    let _e345 = origin_1[3u];
    let _e346 = (_e345 <= 0f);
    phi_1491_ = _e346;
    if !(_e346) {
        let _e349 = end[3u];
        phi_1491_ = (_e349 <= 0f);
    }
    let _e352 = phi_1491_;
    if _e352 {
        return 1f;
    }
    let _e353 = origin_1;
    let _e356 = origin_1[3u];
    screen = (_e353.xy / vec2(_e356));
    let _e359 = end;
    let _e362 = end[3u];
    let _e365 = screen;
    let _e367 = size_5;
    pixels = length((((_e359.xy / vec2(_e362)) - _e365) * (_e367 * 0.5f)));
    let _e371 = pixels;
    if (_e371 <= 1f) {
        return 1f;
    }
    let _e373 = pixels;
    weight_1 = smoothstep(1f, 4f, _e373);
    let _e375 = (*dpdx_);
    let _e376 = (*dpdy_);
    plane = cross(_e375, _e376);
    let _e378 = plane;
    let _e379 = plane;
    area = dot(_e378, _e379);
    let _e381 = area;
    if (_e381 > 0.00000000000000000001f) {
        let _e383 = plane;
        let _e384 = area;
        local_13 = (_e383 * inverseSqrt(_e384));
    } else {
        let _e387 = (*n_10);
        local_13 = _e387;
    }
    let _e388 = local_13;
    plane = _e388;
    let _e389 = plane;
    let _e390 = (*l_2);
    if (dot(_e389, _e390) < 0f) {
        let _e393 = plane;
        plane = -(_e393);
    }
    let _e395 = reach_2;
    let _e397 = (*dpdx_);
    let _e399 = (*dpdy_);
    clearance = max((0.01f * _e395), (0.1f * min(length(_e397), length(_e399))));
    let _e404 = origin_1;
    let _e406 = unnamed_1.cameraViewProjection;
    let _e407 = plane;
    let _e408 = reach_2;
    let _e410 = (_e407 * (0.02f * _e408));
    start_1 = (_e404 + (_e406 * vec4<f32>(_e410.x, _e410.y, _e410.z, 0f)));
    k_2 = 1i;
    loop {
        let _e417 = k_2;
        if (_e417 <= 8i) {
            let _e419 = k_2;
            t_2 = (f32(_e419) / 8f);
            let _e422 = start_1;
            let _e423 = delta;
            let _e424 = t_2;
            clip_4 = (_e422 + (_e423 * _e424));
            let _e428 = clip_4[3u];
            if (_e428 <= 0f) {
                break;
            }
            let _e430 = clip_4;
            let _e433 = clip_4[3u];
            ndc_5 = (_e430.xyz / vec3(_e433));
            let _e436 = ndc_5;
            let _e440 = any((abs(_e436.xy) > vec2<f32>(1f, 1f)));
            phi_1623_ = _e440;
            if !(_e440) {
                let _e443 = ndc_5[2u];
                phi_1623_ = (_e443 < 0f);
            }
            let _e446 = phi_1623_;
            phi_1630_ = _e446;
            if !(_e446) {
                let _e449 = ndc_5[2u];
                phi_1630_ = (_e449 > 1f);
            }
            let _e452 = phi_1630_;
            if _e452 {
                break;
            }
            let _e453 = ndc_5;
            let _e458 = size_5;
            let _e460 = size_5;
            let _e467 = size_5;
            uv_6 = ((floor(clamp((((_e453.xy * 0.5f) + vec2(0.5f)) * _e458), vec2<f32>(0f, 0f), (_e460 - vec2(1f)))) + vec2(0.5f)) / _e467);
            let _e469 = uv_6;
            center_1 = ((_e469 * 2f) - vec2(1f));
            let _e474 = uv_6[1u];
            uv_6[1u] = (1f - _e474);
            let _e477 = uv_6;
            let _e478 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e477, 0f);
            d_7 = _e478.x;
            let _e480 = d_7;
            let _e482 = ndc_5[2u];
            if (_e480 >= _e482) {
                continue;
            }
            let _e484 = uv_6;
            let _e485 = size_5;
            let _e487 = gl_FragCoord_1;
            offset = ((_e484 * _e485) - _e487.xy);
            let _e491 = gl_FragCoord_1[2u];
            let _e492 = (*depthSlope);
            let _e493 = offset;
            expected = (_e491 + dot(_e492, _e493));
            let _e496 = d_7;
            let _e497 = expected;
            let _e501 = offset[0u];
            let _e505 = offset[1u];
            if (abs((_e496 - _e497)) <= (0.0000004f * ((1f + abs(_e501)) + abs(_e505)))) {
                continue;
            }
            let _e511 = unnamed_1.cameraInverse;
            let _e512 = center_1;
            let _e513 = d_7;
            hit_2 = (_e511 * vec4<f32>(_e512.x, _e512.y, _e513, 1f));
            let _e519 = hit_2[3u];
            let _e520 = hit_2;
            let _e523 = (_e520.xyz / vec3(_e519));
            hit_2[0u] = _e523.x;
            hit_2[1u] = _e523.y;
            hit_2[2u] = _e523.z;
            let _e530 = hit_2;
            let _e532 = (*p_6);
            let _e534 = plane;
            let _e536 = clearance;
            if (dot((_e530.xyz - _e532), _e534) <= _e536) {
                continue;
            }
            let _e538 = (*p_6);
            let _e539 = plane;
            let _e541 = (*l_2);
            let _e542 = t_2;
            let _e545 = reach_2;
            q_3 = (_e538 + (((_e539 * 0.02f) + (_e541 * _e542)) * _e545));
            let _e549 = unnamed.camera;
            let _e551 = q_3;
            let _e554 = unnamed.camera;
            let _e556 = hit_2;
            gap_2 = (distance(_e549.xyz, _e551) - distance(_e554.xyz, _e556.xyz));
            let _e560 = gap_2;
            let _e561 = reach_2;
            let _e564 = gap_2;
            let _e565 = reach_2;
            if ((_e560 > (0.01f * _e561)) && (_e564 < _e565)) {
                let _e568 = k_2;
                let _e572 = weight_1;
                return mix(1f, (f32((_e568 - 1i)) / 8f), _e572);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e574 = k_2;
            k_2 = (_e574 + 1i);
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

    let _e336 = (*i_5);
    let _e339 = unnamed_1.cascadeTexels[_e336];
    texel_2 = _e339;
    let _e342 = unnamed_1.cascadeView[3u];
    count_2 = _e342;
    let _e343 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e343).y);
    let _e349 = unnamed_1.cascadeSettings[1u];
    let _e350 = texel_2;
    let _e351 = size_6;
    let _e354 = size_6;
    radius = max((_e349 / (_e350 * _e351)), (1.5f / _e354));
    let _e357 = (*i_5);
    let _e360 = unnamed_1.cascadeMatrices[_e357];
    m = _e360;
    let _e361 = m;
    let _e362 = (*p_7);
    let _e363 = (*n_11);
    let _e364 = texel_2;
    let _e367 = (_e362 + (_e363 * (1.4f * _e364)));
    c_8 = (_e361 * vec4<f32>(_e367.x, _e367.y, _e367.z, 1f));
    let _e373 = m;
    let _e374 = (*dpdx_1);
    ex = (_e373 * vec4<f32>(_e374.x, _e374.y, _e374.z, 0f)).xyz;
    let _e381 = m;
    let _e382 = (*dpdy_1);
    ey = (_e381 * vec4<f32>(_e382.x, _e382.y, _e382.z, 0f)).xyz;
    let _e389 = ex;
    ux = (_e389.xy * 0.5f);
    let _e392 = ey;
    uy = (_e392.xy * 0.5f);
    let _e395 = c_8;
    uv_7 = ((_e395.xy * 0.5f) + vec2(0.5f));
    let _e401 = uv_7[1u];
    uv_7[1u] = (1f - _e401);
    let _e405 = ux[1u];
    ux[1u] = -(_e405);
    let _e409 = uy[1u];
    uy[1u] = -(_e409);
    let _e413 = ux[0u];
    let _e415 = uy[1u];
    let _e418 = ux[1u];
    let _e420 = uy[0u];
    det = ((_e413 * _e415) - (_e418 * _e420));
    let _e423 = det;
    if (abs(_e423) > 0.00000000000001f) {
        let _e427 = ex[2u];
        let _e429 = uy[1u];
        let _e432 = ey[2u];
        let _e434 = ux[1u];
        let _e438 = ey[2u];
        let _e440 = ux[0u];
        let _e443 = ex[2u];
        let _e445 = uy[0u];
        let _e449 = det;
        local_14 = (vec2<f32>(((_e427 * _e429) - (_e432 * _e434)), ((_e438 * _e440) - (_e443 * _e445))) / vec2(_e449));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e452 = local_14;
    slope = _e452;
    let _e453 = radius;
    let _e455 = texel_2;
    let _e457 = size_6;
    let _e459 = (*i_5);
    let _e462 = unnamed_1.cascadeDepths[_e459];
    limit_2 = ((((4f * _e453) * _e455) * _e457) / _e462);
    let _e465 = c_8[2u];
    let _e466 = texel_2;
    let _e468 = (*i_5);
    let _e471 = unnamed_1.cascadeDepths[_e468];
    let _e474 = slope;
    let _e476 = size_6;
    let _e478 = limit_2;
    z_1 = ((_e465 - ((0.6f * _e466) / _e471)) - min((length(_e474) / _e476), _e478));
    let _e481 = size_6;
    lo_4 = vec2((0.5f / _e481));
    let _e484 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e484);
    v_7 = 0f;
    let _e486 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e486);
    let _e488 = uv_7;
    let _e489 = offset_1;
    let _e491 = lo_4;
    let _e492 = hi_4;
    q_4 = clamp((_e488 + _e489), _e491, _e492);
    let _e494 = z_1;
    let _e495 = slope;
    let _e496 = offset_1;
    let _e498 = limit_2;
    let _e500 = limit_2;
    plane_1 = (_e494 + clamp(dot(_e495, _e496), -(_e498), _e500));
    let _e503 = plane_1;
    let _e504 = (*i_5);
    let _e507 = q_4[0u];
    let _e509 = count_2;
    let _e512 = q_4[1u];
    let _e514 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e504) + _e507) / _e509), _e512), 0f);
    let _e517 = v_7;
    v_7 = (_e517 + step(_e503, _e514.x));
    let _e519 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e519);
    let _e521 = uv_7;
    let _e522 = offset_2;
    let _e524 = lo_4;
    let _e525 = hi_4;
    q_5 = clamp((_e521 + _e522), _e524, _e525);
    let _e527 = z_1;
    let _e528 = slope;
    let _e529 = offset_2;
    let _e531 = limit_2;
    let _e533 = limit_2;
    plane_2 = (_e527 + clamp(dot(_e528, _e529), -(_e531), _e533));
    let _e536 = plane_2;
    let _e537 = (*i_5);
    let _e540 = q_5[0u];
    let _e542 = count_2;
    let _e545 = q_5[1u];
    let _e547 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e537) + _e540) / _e542), _e545), 0f);
    let _e550 = v_7;
    v_7 = (_e550 + step(_e536, _e547.x));
    let _e552 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e552);
    let _e554 = uv_7;
    let _e555 = offset_3;
    let _e557 = lo_4;
    let _e558 = hi_4;
    q_6 = clamp((_e554 + _e555), _e557, _e558);
    let _e560 = z_1;
    let _e561 = slope;
    let _e562 = offset_3;
    let _e564 = limit_2;
    let _e566 = limit_2;
    plane_3 = (_e560 + clamp(dot(_e561, _e562), -(_e564), _e566));
    let _e569 = plane_3;
    let _e570 = (*i_5);
    let _e573 = q_6[0u];
    let _e575 = count_2;
    let _e578 = q_6[1u];
    let _e580 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e570) + _e573) / _e575), _e578), 0f);
    let _e583 = v_7;
    v_7 = (_e583 + step(_e569, _e580.x));
    let _e585 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e585);
    let _e587 = uv_7;
    let _e588 = offset_4;
    let _e590 = lo_4;
    let _e591 = hi_4;
    q_7 = clamp((_e587 + _e588), _e590, _e591);
    let _e593 = z_1;
    let _e594 = slope;
    let _e595 = offset_4;
    let _e597 = limit_2;
    let _e599 = limit_2;
    plane_4 = (_e593 + clamp(dot(_e594, _e595), -(_e597), _e599));
    let _e602 = plane_4;
    let _e603 = (*i_5);
    let _e606 = q_7[0u];
    let _e608 = count_2;
    let _e611 = q_7[1u];
    let _e613 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e603) + _e606) / _e608), _e611), 0f);
    let _e616 = v_7;
    v_7 = (_e616 + step(_e602, _e613.x));
    let _e618 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e618);
    let _e620 = uv_7;
    let _e621 = offset_5;
    let _e623 = lo_4;
    let _e624 = hi_4;
    q_8 = clamp((_e620 + _e621), _e623, _e624);
    let _e626 = z_1;
    let _e627 = slope;
    let _e628 = offset_5;
    let _e630 = limit_2;
    let _e632 = limit_2;
    plane_5 = (_e626 + clamp(dot(_e627, _e628), -(_e630), _e632));
    let _e635 = plane_5;
    let _e636 = (*i_5);
    let _e639 = q_8[0u];
    let _e641 = count_2;
    let _e644 = q_8[1u];
    let _e646 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e636) + _e639) / _e641), _e644), 0f);
    let _e649 = v_7;
    v_7 = (_e649 + step(_e635, _e646.x));
    let _e651 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e651);
    let _e653 = uv_7;
    let _e654 = offset_6;
    let _e656 = lo_4;
    let _e657 = hi_4;
    q_9 = clamp((_e653 + _e654), _e656, _e657);
    let _e659 = z_1;
    let _e660 = slope;
    let _e661 = offset_6;
    let _e663 = limit_2;
    let _e665 = limit_2;
    plane_6 = (_e659 + clamp(dot(_e660, _e661), -(_e663), _e665));
    let _e668 = plane_6;
    let _e669 = (*i_5);
    let _e672 = q_9[0u];
    let _e674 = count_2;
    let _e677 = q_9[1u];
    let _e679 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e669) + _e672) / _e674), _e677), 0f);
    let _e682 = v_7;
    v_7 = (_e682 + step(_e668, _e679.x));
    let _e684 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e684);
    let _e686 = uv_7;
    let _e687 = offset_7;
    let _e689 = lo_4;
    let _e690 = hi_4;
    q_10 = clamp((_e686 + _e687), _e689, _e690);
    let _e692 = z_1;
    let _e693 = slope;
    let _e694 = offset_7;
    let _e696 = limit_2;
    let _e698 = limit_2;
    plane_7 = (_e692 + clamp(dot(_e693, _e694), -(_e696), _e698));
    let _e701 = plane_7;
    let _e702 = (*i_5);
    let _e705 = q_10[0u];
    let _e707 = count_2;
    let _e710 = q_10[1u];
    let _e712 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e702) + _e705) / _e707), _e710), 0f);
    let _e715 = v_7;
    v_7 = (_e715 + step(_e701, _e712.x));
    let _e717 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e717);
    let _e719 = uv_7;
    let _e720 = offset_8;
    let _e722 = lo_4;
    let _e723 = hi_4;
    q_11 = clamp((_e719 + _e720), _e722, _e723);
    let _e725 = z_1;
    let _e726 = slope;
    let _e727 = offset_8;
    let _e729 = limit_2;
    let _e731 = limit_2;
    plane_8 = (_e725 + clamp(dot(_e726, _e727), -(_e729), _e731));
    let _e734 = plane_8;
    let _e735 = (*i_5);
    let _e738 = q_11[0u];
    let _e740 = count_2;
    let _e743 = q_11[1u];
    let _e745 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e735) + _e738) / _e740), _e743), 0f);
    let _e748 = v_7;
    v_7 = (_e748 + step(_e734, _e745.x));
    let _e750 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e750);
    let _e752 = uv_7;
    let _e753 = offset_9;
    let _e755 = lo_4;
    let _e756 = hi_4;
    q_12 = clamp((_e752 + _e753), _e755, _e756);
    let _e758 = z_1;
    let _e759 = slope;
    let _e760 = offset_9;
    let _e762 = limit_2;
    let _e764 = limit_2;
    plane_9 = (_e758 + clamp(dot(_e759, _e760), -(_e762), _e764));
    let _e767 = plane_9;
    let _e768 = (*i_5);
    let _e771 = q_12[0u];
    let _e773 = count_2;
    let _e776 = q_12[1u];
    let _e778 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e768) + _e771) / _e773), _e776), 0f);
    let _e781 = v_7;
    v_7 = (_e781 + step(_e767, _e778.x));
    let _e783 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e783);
    let _e785 = uv_7;
    let _e786 = offset_10;
    let _e788 = lo_4;
    let _e789 = hi_4;
    q_13 = clamp((_e785 + _e786), _e788, _e789);
    let _e791 = z_1;
    let _e792 = slope;
    let _e793 = offset_10;
    let _e795 = limit_2;
    let _e797 = limit_2;
    plane_10 = (_e791 + clamp(dot(_e792, _e793), -(_e795), _e797));
    let _e800 = plane_10;
    let _e801 = (*i_5);
    let _e804 = q_13[0u];
    let _e806 = count_2;
    let _e809 = q_13[1u];
    let _e811 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e801) + _e804) / _e806), _e809), 0f);
    let _e814 = v_7;
    v_7 = (_e814 + step(_e800, _e811.x));
    let _e816 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e816);
    let _e818 = uv_7;
    let _e819 = offset_11;
    let _e821 = lo_4;
    let _e822 = hi_4;
    q_14 = clamp((_e818 + _e819), _e821, _e822);
    let _e824 = z_1;
    let _e825 = slope;
    let _e826 = offset_11;
    let _e828 = limit_2;
    let _e830 = limit_2;
    plane_11 = (_e824 + clamp(dot(_e825, _e826), -(_e828), _e830));
    let _e833 = plane_11;
    let _e834 = (*i_5);
    let _e837 = q_14[0u];
    let _e839 = count_2;
    let _e842 = q_14[1u];
    let _e844 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e834) + _e837) / _e839), _e842), 0f);
    let _e847 = v_7;
    v_7 = (_e847 + step(_e833, _e844.x));
    let _e849 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e849);
    let _e851 = uv_7;
    let _e852 = offset_12;
    let _e854 = lo_4;
    let _e855 = hi_4;
    q_15 = clamp((_e851 + _e852), _e854, _e855);
    let _e857 = z_1;
    let _e858 = slope;
    let _e859 = offset_12;
    let _e861 = limit_2;
    let _e863 = limit_2;
    plane_12 = (_e857 + clamp(dot(_e858, _e859), -(_e861), _e863));
    let _e866 = plane_12;
    let _e867 = (*i_5);
    let _e870 = q_15[0u];
    let _e872 = count_2;
    let _e875 = q_15[1u];
    let _e877 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e867) + _e870) / _e872), _e875), 0f);
    let _e880 = v_7;
    v_7 = (_e880 + step(_e866, _e877.x));
    let _e882 = v_7;
    return (_e882 / 12f);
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

    let _e300 = (*p_8);
    let _e302 = unnamed.camera;
    let _e306 = unnamed_1.cascadeView;
    depth = dot((_e300 - _e302.xyz), _e306.xyz);
    let _e311 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e311);
    let _e315 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e315;
    i_6 = 0i;
    loop {
        let _e316 = i_6;
        if (_e316 < 4i) {
            let _e318 = i_6;
            let _e319 = count_3;
            if (_e318 >= _e319) {
                break;
            }
            let _e321 = i_6;
            let _e324 = unnamed_1.cascadeSplits[_e321];
            split = _e324;
            let _e325 = depth;
            let _e326 = split;
            if (_e325 <= _e326) {
                let _e328 = i_6;
                param_96 = _e328;
                let _e329 = (*p_8);
                param_97 = _e329;
                let _e330 = (*n_12);
                param_98 = _e330;
                let _e331 = (*dpdx_2);
                param_99 = _e331;
                let _e332 = (*dpdy_2);
                param_100 = _e332;
                let _e333 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100));
                v_8 = _e333;
                let _e334 = split;
                let _e335 = previous_1;
                let _e339 = unnamed_1.cascadeSettings[0u];
                band = ((_e334 - _e335) * _e339);
                let _e341 = band;
                if (_e341 > 0f) {
                    let _e343 = split;
                    let _e344 = band;
                    let _e346 = split;
                    let _e347 = depth;
                    local_15 = smoothstep((_e343 - _e344), _e346, _e347);
                } else {
                    local_15 = 0f;
                }
                let _e349 = local_15;
                f_5 = _e349;
                let _e350 = f_5;
                if (_e350 > 0f) {
                    let _e352 = v_8;
                    let _e353 = i_6;
                    let _e355 = count_3;
                    if ((_e353 + 1i) < _e355) {
                        let _e357 = i_6;
                        param_101 = (_e357 + 1i);
                        let _e359 = (*p_8);
                        param_102 = _e359;
                        let _e360 = (*n_12);
                        param_103 = _e360;
                        let _e361 = (*dpdx_2);
                        param_104 = _e361;
                        let _e362 = (*dpdy_2);
                        param_105 = _e362;
                        let _e363 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105));
                        local_16 = _e363;
                    } else {
                        local_16 = 1f;
                    }
                    let _e364 = local_16;
                    let _e365 = f_5;
                    v_8 = mix(_e352, _e364, _e365);
                }
                let _e367 = v_8;
                return _e367;
            }
            let _e368 = split;
            previous_1 = _e368;
            continue;
        } else {
            break;
        }
        continuing {
            let _e369 = i_6;
            i_6 = (_e369 + 1i);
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
    var phi_509_: bool;
    var phi_516_: bool;

    let _e284 = (*p_9);
    let _e286 = (*p_9);
    edge_2 = min(_e284.xy, (vec2(1f) - _e286.xy));
    let _e292 = edge_2[0u];
    let _e294 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e292, _e294));
    let _e297 = fade;
    let _e298 = (_e297 == 0f);
    phi_509_ = _e298;
    if !(_e298) {
        let _e301 = (*p_9)[2u];
        phi_509_ = (_e301 < 0f);
    }
    let _e304 = phi_509_;
    phi_516_ = _e304;
    if !(_e304) {
        let _e307 = (*p_9)[2u];
        phi_516_ = (_e307 > 1f);
    }
    let _e310 = phi_516_;
    if _e310 {
        return 1f;
    }
    let _e311 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e311)));
    let _e317 = (*p_9)[2u];
    z_2 = (_e317 - 0.00024f);
    let _e319 = z_2;
    let _e320 = (*p_9);
    let _e322 = textureSample(shadowMapTexture, shadowMapSampler, _e320.xy);
    v_9 = step(_e319, _e322.x);
    let _e325 = d_8;
    a_3 = (_e325 * vec2<f32>(0.53f, 1.23f));
    let _e327 = d_8;
    b_1 = (_e327 * vec2<f32>(1.23f, -0.53f));
    let _e329 = z_2;
    let _e330 = (*p_9);
    let _e332 = a_3;
    let _e334 = textureSample(shadowMapTexture, shadowMapSampler, (_e330.xy + _e332));
    let _e337 = z_2;
    let _e338 = (*p_9);
    let _e340 = a_3;
    let _e342 = textureSample(shadowMapTexture, shadowMapSampler, (_e338.xy - _e340));
    let _e346 = v_9;
    v_9 = (_e346 + (step(_e329, _e334.x) + step(_e337, _e342.x)));
    let _e348 = z_2;
    let _e349 = (*p_9);
    let _e351 = b_1;
    let _e353 = textureSample(shadowMapTexture, shadowMapSampler, (_e349.xy + _e351));
    let _e356 = z_2;
    let _e357 = (*p_9);
    let _e359 = b_1;
    let _e361 = textureSample(shadowMapTexture, shadowMapSampler, (_e357.xy - _e359));
    let _e365 = v_9;
    v_9 = (_e365 + (step(_e348, _e353.x) + step(_e356, _e361.x)));
    let _e367 = v_9;
    let _e369 = fade;
    return mix(1f, (_e367 * 0.2f), _e369);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e278 = (*p_10);
    a_4 = fract((_e278.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e282 = a_4;
    let _e283 = a_4;
    let _e288 = a_4;
    a_4 = (_e288 + vec3(dot(_e282, (_e283.yzx + vec3(33.33f)))));
    let _e292 = a_4[0u];
    let _e294 = a_4[1u];
    let _e297 = a_4[2u];
    return fract(((_e292 + _e294) * _e297));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_6: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;
    var param_109: vec2<f32>;

    let _e283 = (*p_11);
    q_16 = floor(_e283);
    let _e285 = (*p_11);
    f_6 = fract(_e285);
    let _e287 = f_6;
    let _e288 = f_6;
    let _e290 = f_6;
    f_6 = ((_e287 * _e288) * (vec2(3f) - (_e290 * 2f)));
    let _e295 = q_16;
    param_106 = _e295;
    let _e296 = hash21_u0028_vf2_u003b((&param_106));
    let _e297 = q_16;
    param_107 = (_e297 + vec2<f32>(1f, 0f));
    let _e299 = hash21_u0028_vf2_u003b((&param_107));
    let _e301 = f_6[0u];
    let _e303 = q_16;
    param_108 = (_e303 + vec2<f32>(0f, 1f));
    let _e305 = hash21_u0028_vf2_u003b((&param_108));
    let _e306 = q_16;
    param_109 = (_e306 + vec2<f32>(1f, 1f));
    let _e308 = hash21_u0028_vf2_u003b((&param_109));
    let _e310 = f_6[0u];
    let _e313 = f_6[1u];
    return mix(mix(_e296, _e299, _e301), mix(_e305, _e308, _e310), _e313);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_13: f32;
    var param_110: vec2<f32>;
    var param_111: vec2<f32>;
    var param_112: vec2<f32>;

    let _e285 = (*xz);
    let _e286 = (*motion);
    let _e288 = (*time);
    let _e292 = (*motion)[2u];
    p_12 = ((_e285 - (_e286.xy * _e288)) / vec2(_e292));
    let _e295 = p_12;
    param_110 = _e295;
    let _e296 = noise2_u0028_vf2_u003b((&param_110));
    let _e298 = p_12;
    param_111 = ((_e298 * 2.03f) + vec2(7.1f));
    let _e302 = noise2_u0028_vf2_u003b((&param_111));
    let _e305 = p_12;
    param_112 = ((_e305 * 4.11f) + vec2(2.3f));
    let _e309 = noise2_u0028_vf2_u003b((&param_112));
    n_13 = (((0.5f * _e296) + (0.3f * _e302)) + (0.2f * _e309));
    let _e313 = (*layer_4)[2u];
    let _e317 = (*layer_4)[2u];
    let _e320 = n_13;
    return smoothstep(((1f - _e313) - 0.12f), ((1f - _e317) + 0.12f), _e320);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_113: vec2<f32>;
    var param_114: f32;
    var param_115: vec4<f32>;
    var param_116: vec4<f32>;
    var phi_1930_: bool;
    var phi_1937_: bool;
    var phi_1944_: bool;

    phi_1930_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e289 = (*layer_5)[1u];
        phi_1930_ = (_e289 <= 0f);
    }
    let _e292 = phi_1930_;
    phi_1937_ = _e292;
    if !(_e292) {
        let _e295 = (*motion_1)[3u];
        phi_1937_ = (_e295 <= 0f);
    }
    let _e298 = phi_1937_;
    phi_1944_ = _e298;
    if !(_e298) {
        let _e301 = (*l_3)[1u];
        phi_1944_ = (_e301 <= 0.01f);
    }
    let _e304 = phi_1944_;
    if _e304 {
        return 1f;
    }
    let _e306 = (*layer_5)[0u];
    let _e308 = (*layer_5)[1u];
    let _e312 = (*p_13)[1u];
    let _e315 = (*l_3)[1u];
    t_3 = (((_e306 + (0.5f * _e308)) - _e312) / _e315);
    let _e317 = t_3;
    if (_e317 <= 0f) {
        return 1f;
    }
    let _e319 = (*p_13);
    let _e321 = (*l_3);
    let _e323 = t_3;
    param_113 = (_e319.xz + (_e321.xz * _e323));
    let _e326 = (*time_1);
    param_114 = _e326;
    let _e327 = (*layer_5);
    param_115 = _e327;
    let _e328 = (*motion_1);
    param_116 = _e328;
    let _e329 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_113), (&param_114), (&param_115), (&param_116));
    let _e331 = (*layer_5)[3u];
    let _e334 = (*layer_5)[1u];
    let _e338 = (*l_3)[1u];
    depth_1 = ((((_e329 * _e331) * _e334) * 0.6f) / _e338);
    let _e340 = depth_1;
    let _e344 = (*motion_1)[3u];
    return mix(1f, exp(-(_e340)), _e344);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_14: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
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
    var b_2: vec3<f32>;
    var local_17: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec2<f32>;
    var phi_2050_: bool;

    let _e303 = unnamed.sun;
    param_117 = _e303.xyz;
    param_118 = vec3<f32>(0f, 0f, 0f);
    let _e305 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_117), (&param_118));
    l_4 = _e305;
    let _e306 = world_1;
    param_119 = _e306;
    let _e307 = l_4;
    param_120 = _e307;
    let _e310 = unnamed.camera[3u];
    param_121 = _e310;
    let _e312 = unnamed_1.cloudLayer;
    param_122 = _e312;
    let _e314 = unnamed_1.cloudMotion;
    param_123 = _e314;
    let _e315 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_119), (&param_120), (&param_121), (&param_122), (&param_123));
    clouds = _e315;
    phi_2050_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e319 = unnamed_1.cascadeView[3u];
        phi_2050_ = (_e319 < 0.5f);
    }
    let _e322 = phi_2050_;
    if _e322 {
        let _e323 = shadowCoord_1;
        param_124 = _e323;
        let _e324 = visibility_u0028_vf3_u003b((&param_124));
        let _e325 = clouds;
        return (_e324 * _e325);
    }
    let _e327 = (*n_14);
    let _e328 = l_4;
    if (dot(_e327, _e328) < 0f) {
        let _e331 = (*n_14);
        local_17 = -(_e331);
    } else {
        let _e333 = (*n_14);
        local_17 = _e333;
    }
    let _e334 = local_17;
    b_2 = _e334;
    let _e335 = world_1;
    param_125 = _e335;
    let _e336 = b_2;
    param_126 = _e336;
    let _e337 = (*dpdx_3);
    param_127 = _e337;
    let _e338 = (*dpdy_3);
    param_128 = _e338;
    let _e339 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128));
    let _e340 = world_1;
    param_129 = _e340;
    let _e341 = b_2;
    param_130 = _e341;
    let _e342 = l_4;
    param_131 = _e342;
    let _e343 = (*dpdx_3);
    param_132 = _e343;
    let _e344 = (*dpdy_3);
    param_133 = _e344;
    let _e345 = (*depthSlope_1);
    param_134 = _e345;
    let _e346 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_129), (&param_130), (&param_131), (&param_132), (&param_133), (&param_134));
    let _e348 = clouds;
    return ((_e339 * _e346) * _e348);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_135: vec2<f32>;
    var center_2: vec2<f32>;
    var param_136: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_18: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e292 = layer_6;
        if (_e292 < 2i) {
            let _e294 = (*xz_1);
            let _e296 = layer_6;
            let _e299 = layer_6;
            p_14 = ((_e294 * 3.1f) + vec2<f32>((f32(_e296) * 17.3f), (f32(_e299) * 7.9f)));
            let _e304 = p_14;
            cell_2 = floor(_e304);
            let _e306 = cell_2;
            let _e307 = layer_6;
            param_135 = (_e306 + vec2((f32(_e307) * 31f)));
            let _e312 = hash21_u0028_vf2_u003b((&param_135));
            seed = _e312;
            let _e313 = cell_2;
            let _e316 = seed;
            let _e317 = cell_2;
            param_136 = (_e317 + vec2(5.7f));
            let _e320 = hash21_u0028_vf2_u003b((&param_136));
            center_2 = ((_e313 + vec2(0.25f)) + (vec2<f32>(_e316, _e320) * 0.5f));
            let _e324 = (*time_2);
            let _e326 = seed;
            age = fract(((_e324 * 1.1f) + (_e326 * 7.3f)));
            let _e330 = p_14;
            let _e331 = center_2;
            d_9 = (_e330 - _e331);
            let _e333 = d_9;
            r_3 = length(_e333);
            let _e335 = r_3;
            let _e336 = age;
            ring = (_e335 - (_e336 * 0.45f));
            let _e339 = ring;
            let _e342 = ring;
            let _e344 = ring;
            let _e349 = age;
            wave = ((sin((_e339 * 42f)) * exp(((-(_e342) * _e344) * 160f))) * (1f - _e349));
            let _e352 = r_3;
            if (_e352 > 0.0001f) {
                let _e354 = d_9;
                let _e355 = r_3;
                let _e358 = wave;
                local_18 = ((_e354 / vec2(_e355)) * _e358);
            } else {
                local_18 = vec2<f32>(0f, 0f);
            }
            let _e360 = local_18;
            let _e361 = slope_1;
            slope_1 = (_e361 + _e360);
            continue;
        } else {
            break;
        }
        continuing {
            let _e363 = layer_6;
            layer_6 = (_e363 + 1i);
        }
    }
    let _e365 = slope_1;
    return (_e365 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_137: vec3<f32>;
    var cover_2: f32;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: i32;
    var wet: f32;
    var snow: f32;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_144: vec2<f32>;
    var param_145: vec2<f32>;
    var param_146: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_19: vec2<f32>;
    var param_147: vec2<f32>;
    var param_148: f32;
    var lying: f32;
    var param_149: vec2<f32>;

    let _e309 = world_1;
    param_137 = _e309;
    let _e310 = shelterCover_u0028_vf3_u003b((&param_137));
    boxes = _e310;
    let _e311 = boxes;
    let _e312 = world_1;
    param_138 = _e312;
    let _e313 = (*geometric);
    param_139 = _e313;
    param_140 = 0i;
    let _e314 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_138), (&param_139), (&param_140));
    cover_2 = max(_e311, _e314);
    let _e319 = unnamed_1.weatherData[0i][0u];
    let _e323 = unnamed_1.weatherData[1i][0u];
    let _e324 = cover_2;
    wet = mix(_e319, _e323, _e324);
    snow = 0f;
    let _e329 = unnamed_1.weatherData[0i][2u];
    let _e333 = unnamed_1.weatherData[1i][1u];
    if ((_e329 + _e333) > 0f) {
        let _e339 = unnamed_1.weatherData[0i][2u];
        let _e343 = unnamed_1.weatherData[1i][1u];
        let _e344 = boxes;
        let _e345 = world_1;
        param_141 = _e345;
        let _e346 = (*geometric);
        param_142 = _e346;
        param_143 = 1i;
        let _e347 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_141), (&param_142), (&param_143));
        snow = mix(_e339, _e343, max(_e344, _e347));
    }
    let _e353 = unnamed_1.weatherData[0i][1u];
    let _e354 = cover_2;
    puddles = (_e353 * (1f - _e354));
    let _e360 = unnamed_1.weatherData[20i][3u];
    let _e361 = cover_2;
    rings = (_e360 * (1f - _e361));
    let _e365 = (*geometric)[1u];
    up = clamp(_e365, 0f, 1f);
    let _e367 = world_1;
    let _e372 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e367.xz / vec2(max(_e372, 0.001f)));
    let _e376 = xz_2;
    param_144 = _e376;
    let _e377 = noise2_u0028_vf2_u003b((&param_144));
    let _e379 = xz_2;
    param_145 = ((_e379 * 2.7f) + vec2(3.1f));
    let _e383 = noise2_u0028_vf2_u003b((&param_145));
    let _e386 = xz_2;
    param_146 = ((_e386 * 7.3f) + vec2(1.7f));
    let _e390 = noise2_u0028_vf2_u003b((&param_146));
    pattern = (((0.62f * _e377) + (0.26f * _e383)) + (0.12f * _e390));
    let _e393 = wet;
    if (_e393 > 0f) {
        let _e395 = wet;
        let _e396 = up;
        let _e400 = pattern;
        w_1 = ((_e395 * (0.45f + (0.55f * _e396))) * (0.85f + (0.3f * _e400)));
        let _e404 = w_1;
        w_1 = clamp(_e404, 0f, 1f);
        let _e406 = w_1;
        let _e408 = (*metallic_3);
        let _e412 = (*base_4);
        (*base_4) = (_e412 * (1f - ((0.5f * _e406) * (1f - _e408))));
        let _e414 = (*roughness_6);
        let _e415 = (*roughness_6);
        let _e417 = w_1;
        (*roughness_6) = mix(_e414, min(_e415, 0.12f), _e417);
    }
    let _e419 = puddles;
    let _e421 = up;
    if ((_e419 > 0f) && (_e421 > 0.9f)) {
        let _e424 = puddles;
        let _e427 = puddles;
        let _e430 = pattern;
        let _e433 = up;
        water = (smoothstep(((1f - _e424) - 0.04f), ((1f - _e427) + 0.04f), (1f - _e430)) * smoothstep(0.9f, 0.97f, _e433));
        let _e436 = water;
        let _e438 = (*metallic_3);
        let _e442 = (*base_4);
        (*base_4) = (_e442 * (1f - ((0.35f * _e436) * (1f - _e438))));
        let _e444 = (*metallic_3);
        let _e445 = water;
        (*metallic_3) = mix(_e444, 0f, _e445);
        let _e447 = (*roughness_6);
        let _e448 = water;
        (*roughness_6) = mix(_e447, 0.02f, _e448);
        let _e450 = (*ao_2);
        let _e451 = water;
        (*ao_2) = mix(_e450, 1f, _e451);
        let _e453 = rings;
        if (_e453 > 0f) {
            let _e455 = rings;
            let _e456 = world_1;
            param_147 = _e456.xz;
            let _e460 = unnamed.camera[3u];
            param_148 = _e460;
            let _e461 = ripples_u0028_vf2_u003b_f1_u003b((&param_147), (&param_148));
            local_19 = (_e461 * _e455);
        } else {
            local_19 = vec2<f32>(0f, 0f);
        }
        let _e463 = local_19;
        slope_2 = _e463;
        let _e464 = (*n_15);
        let _e466 = slope_2[0u];
        let _e469 = slope_2[1u];
        let _e473 = water;
        (*n_15) = normalize(mix(_e464, normalize(vec3<f32>(-(_e466), 1f, -(_e469))), vec3(_e473)));
    }
    let _e477 = snow;
    if (_e477 > 0f) {
        let _e479 = up;
        let _e481 = snow;
        let _e484 = snow;
        let _e487 = pattern;
        let _e490 = world_1;
        param_149 = (_e490.xz * 9.1f);
        let _e493 = noise2_u0028_vf2_u003b((&param_149));
        lying = (smoothstep(0.35f, 0.8f, _e479) * smoothstep(((1f - _e481) - 0.1f), ((1f - _e484) + 0.1f), ((1f - (0.5f * _e487)) - (0.5f * _e493))));
        let _e498 = (*base_4);
        let _e499 = lying;
        (*base_4) = mix(_e498, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e499));
        let _e502 = (*metallic_3);
        let _e503 = lying;
        (*metallic_3) = mix(_e502, 0f, _e503);
        let _e505 = (*roughness_6);
        let _e506 = lying;
        (*roughness_6) = mix(_e505, 0.7f, _e506);
        let _e508 = (*ao_2);
        let _e509 = lying;
        (*ao_2) = mix(_e508, 1f, _e509);
        let _e511 = (*n_15);
        let _e512 = (*geometric);
        let _e513 = lying;
        (*n_15) = normalize(mix(_e511, _e512, vec3(_e513)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e276 = gl_FrontFacing_1;
    let _e278 = mapRegion_1[3u];
    return (_e276 == ((i32(_e278) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_20: vec2<f32>;

    let _e279 = mapRegion_1[1u];
    let _e281 = (*bit);
    if ((i32(_e279) & _e281) != 0i) {
        let _e284 = coord_1;
        local_20 = _e284.zw;
    } else {
        let _e286 = coord_1;
        local_20 = _e286.xy;
    }
    let _e288 = local_20;
    return _e288;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e278 = mapRegion_1[0u];
    let _e280 = (*bit_1);
    return ((i32(_e278) & _e280) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_150: i32;
    var param_151: i32;
    var flags: i32;
    var mode: i32;
    var phi_381_: bool;
    var phi_395_: bool;

    let _e282 = unnamed.baseFactor;
    let _e283 = albedo_1;
    base_5 = (_e282 * _e283);
    param_150 = 1i;
    let _e285 = hasMap_u0028_i1_u003b((&param_150));
    if _e285 {
        param_151 = 1i;
        let _e286 = mapUV_u0028_i1_u003b((&param_151));
        let _e287 = textureSample(baseMapTexture, baseMapSampler, _e286);
        let _e288 = base_5;
        base_5 = (_e288 * _e287);
    }
    let _e291 = mapRegion_1[3u];
    flags = i32(_e291);
    let _e293 = flags;
    mode = (_e293 & 3i);
    let _e295 = flags;
    let _e297 = ((_e295 & 4i) == 0i);
    phi_381_ = _e297;
    if _e297 {
        let _e298 = backFace_u0028_();
        phi_381_ = _e298;
    }
    let _e300 = phi_381_;
    if _e300 {
        discard;
    }
    let _e301 = mode;
    let _e302 = (_e301 == 1i);
    phi_395_ = _e302;
    if _e302 {
        let _e304 = base_5[3u];
        let _e306 = mapRegion_1[2u];
        phi_395_ = (_e304 < _e306);
    }
    let _e309 = phi_395_;
    if _e309 {
        discard;
    }
    let _e310 = mode;
    if (_e310 != 2i) {
        base_5[3u] = 1f;
    }
    let _e313 = base_5;
    return _e313;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_16: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_152: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_21: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;

    let _e293 = world_1;
    let _e294 = dpdx(_e293);
    dx = _e294;
    let _e295 = world_1;
    let _e296 = dpdy(_e295);
    dy = _e296;
    param_152 = 2i;
    let _e297 = mapUV_u0028_i1_u003b((&param_152));
    normalUV = _e297;
    let _e298 = normalUV;
    let _e299 = dpdx(_e298);
    uvX = _e299;
    let _e300 = normalUV;
    let _e301 = dpdy(_e300);
    uvY = _e301;
    let _e303 = uvX[0u];
    let _e305 = uvY[1u];
    let _e308 = uvX[1u];
    let _e310 = uvY[0u];
    det_1 = ((_e303 * _e305) - (_e308 * _e310));
    let _e313 = det_1;
    let _e314 = det_1;
    let _e316 = uvX;
    let _e317 = uvX;
    let _e320 = uvY;
    let _e321 = uvY;
    if ((_e313 * _e314) <= ((0.0000000001f * dot(_e316, _e317)) * dot(_e320, _e321))) {
        let _e325 = (*n_16);
        return _e325;
    }
    let _e326 = dx;
    let _e328 = uvY[1u];
    let _e330 = dy;
    let _e332 = uvX[1u];
    let _e335 = det_1;
    du = (((_e326 * _e328) - (_e330 * _e332)) * sign(_e335));
    let _e338 = dy;
    let _e340 = uvX[0u];
    let _e342 = dx;
    let _e344 = uvY[0u];
    let _e347 = det_1;
    dv = (((_e338 * _e340) - (_e342 * _e344)) * sign(_e347));
    let _e350 = du;
    let _e351 = (*n_16);
    let _e352 = (*n_16);
    let _e353 = du;
    tangent = (_e350 - (_e351 * dot(_e352, _e353)));
    let _e357 = tangent;
    let _e358 = tangent;
    let _e360 = du;
    let _e361 = du;
    if (dot(_e357, _e358) <= (0.0000000001f * dot(_e360, _e361))) {
        let _e365 = (*n_16);
        return _e365;
    }
    let _e366 = tangent;
    tangent = normalize(_e366);
    let _e368 = (*n_16);
    let _e369 = tangent;
    bitangent = cross(_e368, _e369);
    let _e371 = bitangent;
    let _e372 = dv;
    handedness = dot(_e371, _e372);
    let _e374 = handedness;
    let _e375 = handedness;
    let _e377 = dv;
    let _e378 = dv;
    if ((_e374 * _e375) <= (0.0000000001f * dot(_e377, _e378))) {
        let _e382 = (*n_16);
        return _e382;
    }
    let _e383 = (*sampleRGB);
    local_21 = ((_e383 * 2f) - vec3(1f));
    let _e389 = unnamed.emissionNormal[3u];
    let _e390 = local_21;
    let _e392 = (_e390.xy * _e389);
    local_21[0u] = _e392.x;
    local_21[1u] = _e392.y;
    let _e397 = tangent;
    let _e399 = local_21[0u];
    let _e401 = bitangent;
    let _e402 = handedness;
    let _e406 = local_21[1u];
    let _e409 = (*n_16);
    let _e411 = local_21[2u];
    param_153 = (((_e397 * _e399) + ((_e401 * sign(_e402)) * _e406)) + (_e409 * _e411));
    let _e414 = (*n_16);
    param_154 = _e414;
    let _e415 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
    return _e415;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_17: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_157: i32;
    var encoded: vec3<f32>;
    var param_158: i32;
    var xy: vec2<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;
    var param_165: i32;
    var param_166: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: f32;
    var param_171: f32;
    var param_172: f32;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var transmittedFraction: f32;
    var local_22: f32;
    var shadedBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var l_5: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec2<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: f32;
    var param_188: f32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_23: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_192: i32;
    var entry_1: vec2<f32>;
    var local_24: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_193: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_194: i32;
    var intensity_1: vec4<f32>;
    var param_195: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_196: i32;
    var settings_1: vec4<f32>;
    var param_197: i32;
    var angle: f32;
    var param_198: f32;
    var param_199: bool;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: f32;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: f32;
    var param_207: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var param_213: f32;
    var param_214: f32;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: f32;
    var param_220: f32;
    var param_221: vec3<f32>;
    var view_1: i32;
    var param_222: i32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: f32;
    var radiance: vec3<f32>;
    var param_230: vec3<f32>;
    var fresnelLoss: f32;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: f32;
    var param_234: vec3<f32>;
    var phi_5974_: bool;
    var phi_6061_: bool;
    var phi_6069_: bool;
    var phi_6075_: bool;

    let _e415 = unnamed.emissionNormal;
    emission = _e415.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e417 = surfaceNormal_1;
    param_155 = _e417;
    param_156 = vec3<f32>(0f, 1f, 0f);
    let _e418 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
    n_17 = _e418;
    let _e419 = world_1;
    let _e420 = dpdx(_e419);
    dpdx_4 = _e420;
    let _e421 = world_1;
    let _e422 = dpdy(_e421);
    dpdy_4 = _e422;
    let _e424 = gl_FragCoord_1[2u];
    let _e425 = dpdx(_e424);
    let _e427 = gl_FragCoord_1[2u];
    let _e428 = dpdy(_e427);
    depthSlope_2 = vec2<f32>(_e425, _e428);
    param_157 = 2i;
    let _e430 = hasMap_u0028_i1_u003b((&param_157));
    if _e430 {
        param_158 = 2i;
        let _e431 = mapUV_u0028_i1_u003b((&param_158));
        let _e432 = textureSample(normalMapTexture, normalMapSampler, _e431);
        encoded = _e432.xyz;
        let _e435 = mapRegion_1[3u];
        if ((i32(_e435) & 16i) != 0i) {
            let _e439 = encoded;
            xy = ((_e439.xy * 2f) - vec2(1f));
            let _e444 = xy;
            let _e445 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e444, _e445))))));
        }
        let _e453 = n_17;
        param_159 = _e453;
        let _e454 = encoded;
        param_160 = _e454;
        let _e455 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
        n_17 = _e455;
    }
    param_161 = 4i;
    let _e456 = hasMap_u0028_i1_u003b((&param_161));
    if _e456 {
        param_162 = 4i;
        let _e457 = mapUV_u0028_i1_u003b((&param_162));
        let _e458 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e457);
        let _e459 = _e458.yz;
        orm[1u] = _e459.x;
        orm[2u] = _e459.y;
    }
    param_163 = 8i;
    let _e464 = hasMap_u0028_i1_u003b((&param_163));
    if _e464 {
        param_164 = 8i;
        let _e465 = mapUV_u0028_i1_u003b((&param_164));
        let _e466 = textureSample(occlusionMapTexture, occlusionMapSampler, _e465);
        orm[0u] = _e466.x;
    }
    param_165 = 16i;
    let _e469 = hasMap_u0028_i1_u003b((&param_165));
    if _e469 {
        param_166 = 16i;
        let _e470 = mapUV_u0028_i1_u003b((&param_166));
        let _e471 = textureSample(emissiveMapTexture, emissiveMapSampler, _e470);
        let _e473 = emission;
        emission = (_e473 * _e471.xyz);
    }
    let _e475 = mappedBase_u0028_();
    base_6 = _e475;
    let _e476 = backFace_u0028_();
    if _e476 {
        let _e477 = n_17;
        n_17 = -(_e477);
    }
    let _e480 = metalRoughOcclusion[0u];
    let _e482 = orm[2u];
    metallic_4 = clamp((_e480 * _e482), 0f, 1f);
    let _e486 = metalRoughOcclusion[1u];
    let _e488 = orm[1u];
    roughness_7 = clamp((_e486 * _e488), 0.045f, 1f);
    let _e492 = orm[0u];
    let _e494 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e492, _e494);
    let _e499 = unnamed_1.weatherData[1i][3u];
    let _e500 = (_e499 > 0f);
    phi_5974_ = _e500;
    if !(_e500) {
        let _e504 = unnamed_1.weatherData[0i];
        let _e507 = unnamed_1.weatherData[0i];
        let _e512 = unnamed_1.weatherData[1i][0u];
        let _e517 = unnamed_1.weatherData[1i][1u];
        phi_5974_ = (((dot(_e504, _e507) + _e512) + _e517) > 0f);
    }
    let _e521 = phi_5974_;
    weather = _e521;
    if NO_WEATHER {
        weather = false;
    }
    let _e522 = weather;
    if _e522 {
        let _e523 = base_6;
        b_3 = _e523.xyz;
        let _e525 = surfaceNormal_1;
        param_167 = _e525;
        param_168 = vec3<f32>(0f, 1f, 0f);
        let _e526 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_167), (&param_168));
        let _e527 = b_3;
        param_169 = _e527;
        let _e528 = metallic_4;
        param_170 = _e528;
        let _e529 = roughness_7;
        param_171 = _e529;
        let _e530 = ao_3;
        param_172 = _e530;
        let _e531 = n_17;
        param_173 = _e531;
        param_174 = _e526;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174));
        let _e532 = param_169;
        b_3 = _e532;
        let _e533 = param_170;
        metallic_4 = _e533;
        let _e534 = param_171;
        roughness_7 = _e534;
        let _e535 = param_172;
        ao_3 = _e535;
        let _e536 = param_173;
        n_17 = _e536;
        let _e537 = b_3;
        base_6[0u] = _e537.x;
        base_6[1u] = _e537.y;
        base_6[2u] = _e537.z;
    }
    let _e547 = unnamed_1.localLights[2i][3u];
    if (_e547 > 0.5f) {
        let _e550 = metalRoughOcclusion[3u];
        let _e552 = metallic_4;
        local_22 = (clamp(_e550, 0f, 1f) * (1f - _e552));
    } else {
        local_22 = 0f;
    }
    let _e555 = local_22;
    transmittedFraction = _e555;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e556 = base_6;
    let _e558 = transmittedFraction;
    shadedBase = (_e556.xyz * (1f - _e558));
    let _e562 = unnamed.camera;
    let _e564 = world_1;
    param_175 = (_e562.xyz - _e564);
    let _e566 = n_17;
    param_176 = _e566;
    let _e567 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    v_10 = _e567;
    let _e569 = unnamed.sun;
    param_177 = _e569.xyz;
    param_178 = vec3<f32>(0f, 0f, 0f);
    let _e571 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    l_5 = _e571;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6061_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e575 = unnamed_1.cascadeView[3u];
        phi_6061_ = (_e575 < 0.5f);
    }
    let _e578 = phi_6061_;
    phi_6069_ = _e578;
    if !(_e578) {
        let _e580 = n_17;
        let _e581 = l_5;
        phi_6069_ = (dot(_e580, _e581) > 0f);
    }
    let _e585 = phi_6069_;
    phi_6075_ = _e585;
    if !(_e585) {
        let _e587 = debugView_u0028_();
        phi_6075_ = (_e587 == 9i);
    }
    let _e590 = phi_6075_;
    if _e590 {
        let _e591 = surfaceNormal_1;
        param_179 = _e591;
        let _e592 = n_17;
        param_180 = _e592;
        let _e593 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
        param_181 = _e593;
        let _e594 = dpdx_4;
        param_182 = _e594;
        let _e595 = dpdy_4;
        param_183 = _e595;
        let _e596 = depthSlope_2;
        param_184 = _e596;
        let _e597 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_181), (&param_182), (&param_183), (&param_184));
        shadow_1 = _e597;
        let _e598 = shadow_1;
        if (_e598 > 0f) {
            let _e602 = unnamed_1.skyLight[0i];
            let _e604 = shadedBase;
            param_185 = _e604;
            let _e605 = metallic_4;
            param_186 = _e605;
            let _e606 = roughness_7;
            param_187 = _e606;
            param_188 = 1f;
            let _e607 = n_17;
            param_189 = _e607;
            let _e608 = v_10;
            param_190 = _e608;
            let _e609 = l_5;
            param_191 = _e609;
            let _e610 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
            let _e612 = shadow_1;
            direct_1 = ((_e602.xyz * _e610) * _e612);
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e617 = unnamed_1.localLights[0i][0u];
    clustered = (_e617 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e619 = clustered;
    if _e619 {
        let _e622 = unnamed_1.localLights[1i];
        grid_3 = _e622;
        let _e625 = unnamed_1.localLights[2i];
        slices = _e625;
        let _e626 = screenPosition;
        let _e629 = screenPosition[2u];
        ndc_6 = (_e626.xy / vec2(_e629));
        let _e632 = ndc_6;
        let _e636 = grid_3;
        let _e640 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e632 * 0.5f) + vec2(0.5f)) * _e636.xy)), vec2<f32>(0f, 0f), (_e640.xy - vec2(1f))));
        let _e646 = world_1;
        let _e648 = unnamed.camera;
        range_1 = length((_e646 - _e648.xyz));
        let _e652 = range_1;
        let _e654 = slices[0u];
        if (_e652 <= _e654) {
            local_23 = 0i;
        } else {
            let _e656 = range_1;
            let _e658 = slices[0u];
            let _e662 = slices[1u];
            local_23 = i32(floor((log((_e656 / _e658)) * _e662)));
        }
        let _e666 = local_23;
        slice = _e666;
        let _e667 = slice;
        let _e669 = grid_3[2u];
        if (_e667 < i32(_e669)) {
            let _e672 = slice;
            let _e674 = grid_3[1u];
            let _e678 = tile_3[1u];
            let _e681 = grid_3[0u];
            let _e685 = tile_3[0u];
            cluster = ((((_e672 * i32(_e674)) + _e678) * i32(_e681)) + _e685);
            let _e688 = grid_3[3u];
            let _e690 = cluster;
            param_192 = (i32(_e688) + (_e690 / 2i));
            let _e693 = lightTexel_u0028_i1_u003b((&param_192));
            ranges = _e693;
            let _e694 = cluster;
            if ((_e694 & 1i) == 0i) {
                let _e697 = ranges;
                local_24 = _e697.xy;
            } else {
                let _e699 = ranges;
                local_24 = _e699.zw;
            }
            let _e701 = local_24;
            entry_1 = _e701;
            let _e703 = entry_1[0u];
            first_2 = i32(_e703);
            let _e706 = entry_1[1u];
            count_4 = i32(_e706);
        }
    }
    k_3 = 0i;
    loop {
        let _e708 = k_3;
        let _e709 = count_4;
        if (_e708 < _e709) {
            let _e711 = first_2;
            let _e712 = k_3;
            item = (_e711 + _e712);
            let _e717 = unnamed_1.localLights[2i][2u];
            let _e719 = item;
            param_193 = (i32(_e717) + (_e719 / 4i));
            let _e722 = lightTexel_u0028_i1_u003b((&param_193));
            let _e723 = item;
            let _e724 = (_e723 & 3i);
            i_7 = i32(select(select(select(_e722[0i], _e722[1i], (1i == _e724)), _e722[2i], (2i == _e724)), _e722[3i], (3i == _e724)));
            let _e740 = i_7;
            offset_13 = (4i * _e740);
            let _e742 = offset_13;
            param_194 = _e742;
            let _e743 = lightTexel_u0028_i1_u003b((&param_194));
            source = _e743;
            let _e744 = offset_13;
            param_195 = (_e744 + 1i);
            let _e746 = lightTexel_u0028_i1_u003b((&param_195));
            intensity_1 = _e746;
            let _e747 = intensity_1;
            if !(any((_e747.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e752 = source;
            let _e754 = world_1;
            delta_1 = (_e752.xyz - _e754);
            let _e756 = delta_1;
            let _e757 = delta_1;
            d2_ = dot(_e756, _e757);
            let _e760 = source[3u];
            let _e762 = source[3u];
            r2_ = (_e760 * _e762);
            let _e764 = d2_;
            let _e766 = d2_;
            let _e767 = r2_;
            if ((_e764 <= 0.00000000000000000001f) || (_e766 >= _e767)) {
                continue;
            }
            let _e770 = delta_1;
            let _e771 = d2_;
            toward = (_e770 * inverseSqrt(_e771));
            let _e774 = n_17;
            let _e775 = toward;
            if (dot(_e774, _e775) <= 0f) {
                continue;
            }
            let _e778 = d2_;
            let _e779 = r2_;
            ratio = (_e778 / _e779);
            let _e781 = ratio;
            let _e782 = ratio;
            cutoff = max(0f, (1f - (_e781 * _e782)));
            let _e786 = cutoff;
            let _e787 = cutoff;
            let _e789 = d2_;
            attenuation = ((_e786 * _e787) / max(_e789, 0.0001f));
            let _e793 = intensity_1[3u];
            spot_1 = (_e793 > 0.5f);
            let _e795 = offset_13;
            param_196 = (_e795 + 2i);
            let _e797 = lightTexel_u0028_i1_u003b((&param_196));
            cone = _e797;
            let _e798 = offset_13;
            param_197 = (_e798 + 3i);
            let _e800 = lightTexel_u0028_i1_u003b((&param_197));
            settings_1 = _e800;
            let _e801 = spot_1;
            if _e801 {
                let _e802 = cone;
                let _e804 = toward;
                angle = dot(_e802.xyz, -(_e804));
                let _e807 = angle;
                let _e809 = cone[3u];
                if (_e807 <= _e809) {
                    continue;
                }
                let _e812 = settings_1[0u];
                let _e814 = cone[3u];
                if (_e812 > _e814) {
                    let _e817 = cone[3u];
                    let _e819 = settings_1[0u];
                    let _e820 = angle;
                    let _e822 = attenuation;
                    attenuation = (_e822 * smoothstep(_e817, _e819, _e820));
                }
            }
            let _e825 = settings_1[1u];
            if (_e825 > 0.5f) {
                let _e827 = d2_;
                let _e830 = settings_1[1u];
                param_198 = _e830;
                let _e831 = spot_1;
                param_199 = _e831;
                let _e832 = source;
                param_200 = _e832.xyz;
                let _e834 = toward;
                param_201 = _e834;
                param_202 = sqrt(_e827);
                let _e836 = cone[3u];
                param_203 = _e836;
                let _e837 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203));
                let _e838 = attenuation;
                attenuation = (_e838 * _e837);
            }
            let _e840 = shadedBase;
            param_204 = _e840;
            let _e841 = metallic_4;
            param_205 = _e841;
            let _e842 = roughness_7;
            param_206 = _e842;
            let _e844 = settings_1[3u];
            param_207 = _e844;
            let _e845 = n_17;
            param_208 = _e845;
            let _e846 = v_10;
            param_209 = _e846;
            let _e847 = toward;
            param_210 = _e847;
            let _e848 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
            let _e849 = intensity_1;
            let _e852 = attenuation;
            let _e855 = direct_1;
            direct_1 = (_e855 + ((_e848 * _e849.xyz) * (_e852 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e857 = k_3;
            k_3 = (_e857 + 1i);
        }
    }
    let _e859 = shadedBase;
    param_211 = _e859;
    let _e860 = metallic_4;
    param_212 = _e860;
    let _e861 = roughness_7;
    param_213 = _e861;
    let _e862 = ao_3;
    param_214 = _e862;
    let _e863 = n_17;
    param_215 = _e863;
    let _e864 = v_10;
    param_216 = _e864;
    let _e865 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
    let _e866 = param_217;
    reflection_2 = _e866;
    ambient_1 = _e865;
    let _e867 = shadedBase;
    param_218 = _e867;
    let _e868 = metallic_4;
    param_219 = _e868;
    let _e869 = ao_3;
    param_220 = _e869;
    let _e870 = n_17;
    param_221 = _e870;
    let _e871 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_218), (&param_219), (&param_220), (&param_221));
    flash_1 = _e871;
    let _e872 = debugView_u0028_();
    view_1 = _e872;
    let _e873 = view_1;
    if (_e873 != 0i) {
        let _e875 = direct_1;
        let _e876 = flash_1;
        let _e880 = unnamed.sun[3u];
        let _e882 = ambient_1;
        let _e883 = reflection_2;
        let _e887 = unnamed.sun[3u];
        let _e889 = reflection_2;
        let _e892 = unnamed.sun[3u];
        let _e894 = view_1;
        param_222 = _e894;
        let _e895 = base_6;
        param_223 = _e895.xyz;
        let _e897 = n_17;
        param_224 = _e897;
        let _e898 = roughness_7;
        param_225 = _e898;
        param_226 = ((_e875 + _e876) * _e880);
        param_227 = ((_e882 - _e883) * _e887);
        param_228 = (_e889 * _e892);
        let _e899 = shadow_1;
        param_229 = _e899;
        let _e900 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_222), (&param_223), (&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229));
        return _e900;
    }
    let _e901 = flash_1;
    let _e902 = ambient_1;
    ambient_1 = (_e902 + _e901);
    let _e904 = direct_1;
    let _e905 = ambient_1;
    let _e907 = emission;
    param_230 = ((_e904 + _e905) + _e907);
    let _e909 = applyHaze_u0028_vf3_u003b((&param_230));
    let _e912 = unnamed.sun[3u];
    radiance = (_e909 * _e912);
    let _e914 = transmittedFraction;
    if (_e914 > 0f) {
        let _e916 = n_17;
        let _e917 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e916, _e917), 0f, 1f)), 5f)));
        let _e924 = n_17;
        param_231 = _e924;
        let _e925 = v_10;
        param_232 = _e925;
        let _e926 = roughness_7;
        param_233 = _e926;
        let _e927 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_231), (&param_232), (&param_233));
        let _e928 = base_6;
        let _e931 = transmittedFraction;
        let _e932 = fresnelLoss;
        let _e936 = radiance;
        radiance = (_e936 + ((_e927 * _e928.xyz) * (_e931 * (1f - _e932))));
    }
    let _e939 = surfaceMode[1u];
    if (_e939 > 0.5f) {
        let _e941 = radiance;
        let _e944 = clamp(_e941, vec3(0f), vec3(65504f));
        let _e946 = base_6[3u];
        return vec4<f32>(_e944.x, _e944.y, _e944.z, _e946);
    }
    let _e951 = radiance;
    param_234 = _e951;
    let _e952 = linearToSrgb_u0028_vf3_u003b((&param_234));
    let _e954 = base_6[3u];
    return vec4<f32>(_e952.x, _e952.y, _e952.z, _e954);
}

fn main_1() {
    let _e276 = gl_FragCoord_1;
    let _e279 = unnamed.pixelToNdc;
    let _e283 = unnamed.pixelToNdc;
    let _e285 = ((_e276.xy * _e279.xy) + _e283.zw);
    let _e288 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e285.x, _e285.y, 1f, _e288);
    let _e293 = unnamed.drawMaterial;
    let _e294 = _e293.xy;
    let _e296 = unnamed.drawTransmission;
    let _e297 = _e296.yz;
    surfaceMode = vec4<f32>(_e294.x, _e294.y, _e297.x, _e297.y);
    let _e304 = unnamed.drawFactors;
    let _e305 = _e304.xyz;
    let _e308 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e305.x, _e305.y, _e305.z, _e308);
    let _e313 = physicalColor_u0028_();
    pixel = _e313;
    let _e314 = debugView_u0028_();
    if (_e314 == 0i) {
        let _e316 = softEdge_u0028_();
        let _e318 = pixel[3u];
        pixel[3u] = (_e318 * _e316);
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
