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

    let _e288 = screenPosition[3u];
    reach = _e288;
    let _e289 = reach;
    if (_e289 <= 0f) {
        return 1f;
    }
    let _e291 = screenPosition;
    let _e294 = screenPosition[2u];
    ndc = (_e291.xy / vec2(_e294));
    let _e297 = ndc;
    uv = ((_e297 * 0.5f) + vec2(0.5f));
    let _e302 = uv[1u];
    uv[1u] = (1f - _e302);
    let _e305 = uv;
    let _e306 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e305, 0f);
    d = _e306.x;
    let _e308 = d;
    if (_e308 >= 0.9999998f) {
        return 1f;
    }
    let _e311 = unnamed_1.cameraInverse;
    let _e312 = ndc;
    let _e313 = d;
    hit = (_e311 * vec4<f32>(_e312.x, _e312.y, _e313, 1f));
    let _e319 = hit[3u];
    let _e320 = hit;
    let _e323 = (_e320.xyz / vec3(_e319));
    hit[0u] = _e323.x;
    hit[1u] = _e323.y;
    hit[2u] = _e323.z;
    let _e330 = hit;
    let _e332 = world_1;
    behind = (_e330.xyz - _e332);
    let _e334 = behind;
    let _e335 = world_1;
    let _e337 = unnamed.camera;
    if (dot(_e334, (_e335 - _e337.xyz)) > 0f) {
        let _e342 = behind;
        local = length(_e342);
    } else {
        local = 0f;
    }
    let _e344 = local;
    gap = _e344;
    let _e345 = reach;
    let _e346 = gap;
    return smoothstep(0f, _e345, _e346);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e280 = mapRegion_1[3u];
    return ((i32(_e280) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e280 = (*c);
    (*c) = clamp(_e280, vec3(0f), vec3(1f));
    let _e284 = (*c);
    let _e289 = (*c);
    let _e291 = (*c);
    return select(((pow(_e284, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e289 * 12.92f), (_e291 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e280 = (*c_1);
    let _e286 = (*c_1);
    let _e289 = (*c_1);
    return select(pow(((_e280 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e286 / vec3(12.92f)), (_e289 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5637_: bool;

    let _e294 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e294));
    let _e297 = gl_FragCoord_1;
    let _e299 = size;
    uv_1 = (_e297.xy / _e299);
    let _e302 = surfaceMode[3u];
    if (_e302 > 0f) {
        let _e304 = (*v);
        let _e306 = (*n);
        let _e308 = surfaceMode[2u];
        ray = refract(-(_e304), _e306, (1f / max(_e308, 1f)));
        let _e313 = unnamed_1.cameraViewProjection;
        let _e314 = world_1;
        entry = (_e313 * vec4<f32>(_e314.x, _e314.y, _e314.z, 1f));
        let _e321 = unnamed_1.cameraViewProjection;
        let _e322 = world_1;
        let _e323 = ray;
        let _e325 = surfaceMode[3u];
        let _e327 = (_e322 + (_e323 * _e325));
        exitClip = (_e321 * vec4<f32>(_e327.x, _e327.y, _e327.z, 1f));
        let _e334 = entry[3u];
        let _e335 = (_e334 > 0f);
        phi_5637_ = _e335;
        if _e335 {
            let _e337 = exitClip[3u];
            phi_5637_ = (_e337 > 0f);
        }
        let _e340 = phi_5637_;
        if _e340 {
            let _e341 = exitClip;
            let _e344 = exitClip[3u];
            let _e347 = entry;
            let _e350 = entry[3u];
            screenShift = (((_e341.xy / vec2(_e344)) - (_e347.xy / vec2(_e350))) * 0.5f);
            let _e356 = screenShift[1u];
            screenShift[1u] = -(_e356);
            let _e359 = screenShift;
            let _e360 = uv_1;
            uv_1 = (_e360 + _e359);
        }
    }
    let _e362 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e362));
    let _e367 = uv_1;
    let _e368 = size;
    let _e371 = limit;
    let _e373 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e367, (vec2(0.5f) / _e368), _e371));
    c_2 = _e373.xyz;
    let _e375 = (*roughness);
    let _e376 = (*roughness);
    let _e380 = size[1u];
    blurTexels = (((_e375 * _e376) * 0.02f) * _e380);
    let _e382 = blurTexels;
    if (_e382 >= 1f) {
        let _e384 = blurTexels;
        let _e385 = size;
        step_ = (vec2(_e384) / _e385);
        let _e388 = uv_1;
        let _e390 = step_[0u];
        let _e392 = step_[1u];
        let _e395 = size;
        let _e398 = limit;
        let _e400 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e388 + vec2<f32>(_e390, _e392)), (vec2(0.5f) / _e395), _e398));
        let _e402 = c_2;
        c_2 = (_e402 + _e400.xyz);
        let _e404 = uv_1;
        let _e406 = step_[0u];
        let _e409 = step_[1u];
        let _e412 = size;
        let _e415 = limit;
        let _e417 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e404 + vec2<f32>(-(_e406), _e409)), (vec2(0.5f) / _e412), _e415));
        let _e419 = c_2;
        c_2 = (_e419 + _e417.xyz);
        let _e421 = uv_1;
        let _e423 = step_[0u];
        let _e425 = step_[1u];
        let _e429 = size;
        let _e432 = limit;
        let _e434 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e421 + vec2<f32>(_e423, -(_e425))), (vec2(0.5f) / _e429), _e432));
        let _e436 = c_2;
        c_2 = (_e436 + _e434.xyz);
        let _e438 = uv_1;
        let _e439 = step_;
        let _e441 = size;
        let _e444 = limit;
        let _e446 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e438 - _e439), (vec2(0.5f) / _e441), _e444));
        let _e448 = c_2;
        c_2 = (_e448 + _e446.xyz);
        let _e450 = c_2;
        c_2 = (_e450 * 0.2f);
    }
    let _e453 = surfaceMode[1u];
    if (_e453 > 0.5f) {
        let _e455 = c_2;
        local_1 = _e455;
    } else {
        let _e456 = c_2;
        param = _e456;
        let _e457 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e457;
    }
    let _e458 = local_1;
    return _e458;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e282 = unnamed_1.hazeColors[1i];
    let _e284 = (*light);
    let _e287 = (*light);
    return (_e282.xyz * ((0.42f * pow(_e284, 38f)) + (0.29f * pow(_e287, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e283 = unnamed.sun;
    let _e286 = unnamed.sun;
    if (dot(_e283.xyz, _e286.xyz) > 0.00000000000000000001f) {
        let _e290 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e290, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e294 = local_2;
    away = _e294;
    let _e296 = unnamed.fog;
    let _e300 = unnamed_1.hazeColors[0i];
    let _e302 = away;
    return mix(_e296.xyz, _e300.xyz, vec3(_e302));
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

    let _e290 = unnamed.fog[3u];
    if (_e290 <= 0f) {
        let _e292 = (*c_3);
        return _e292;
    }
    let _e293 = world_1;
    let _e295 = unnamed.camera;
    path = (_e293 - _e295.xyz);
    let _e298 = path;
    dist = length(_e298);
    let _e300 = path;
    let _e301 = dist;
    let _e306 = unnamed.sun;
    light_2 = max(0f, dot((_e300 / vec3(max(_e301, 0.001f))), _e306.xyz));
    let _e312 = unnamed.fog[3u];
    let _e314 = dist;
    let _e319 = world_1[1u];
    air = (1f - exp(((-(_e312) * max(0f, (_e314 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e319 * 0.05f)), 0f, 1f))))));
    let _e328 = light_2;
    param_1 = _e328;
    let _e329 = hazeColor_u0028_f1_u003b((&param_1));
    let _e330 = light_2;
    param_2 = _e330;
    let _e331 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e329 + _e331);
    let _e333 = (*c_3);
    let _e334 = airColor;
    param_3 = _e334;
    let _e335 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e336 = air;
    return mix(_e333, _e335, vec3(_e336));
}

fn debugDraw_u0028_() -> i32 {
    let _e280 = mapRegion_1[3u];
    return (i32(_e280) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e293 = (*view);
    if (_e293 == 1i) {
        let _e295 = (*base);
        param_4 = _e295;
        let _e296 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e296;
    } else {
        let _e297 = (*view);
        if (_e297 == 2i) {
            let _e299 = (*n_1);
            c_4 = clamp(((_e299 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e306 = (*view);
            if (_e306 == 3i) {
                let _e308 = (*roughness_1);
                c_4 = vec3(_e308);
            } else {
                let _e310 = (*view);
                if (_e310 == 4i) {
                    let _e312 = world_1;
                    let _e314 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e312, _e314.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e323 = (*view);
                    if (_e323 == 5i) {
                        let _e325 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e325 + 1i)) * 10368889u) & 16777215u);
                        let _e330 = id;
                        let _e334 = id;
                        let _e339 = id;
                        c_4 = (vec3<f32>(f32((_e330 >> u32(16i))), f32(((_e334 >> u32(8i)) & 255u)), f32((_e339 & 255u))) / vec3(255f));
                    } else {
                        let _e345 = (*view);
                        if (_e345 == 6i) {
                            let _e347 = (*direct);
                            param_5 = _e347;
                            let _e348 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e348;
                        } else {
                            let _e349 = (*view);
                            if (_e349 == 7i) {
                                let _e351 = (*indirect);
                                param_6 = _e351;
                                let _e352 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e352;
                            } else {
                                let _e353 = (*view);
                                if (_e353 == 8i) {
                                    let _e355 = (*reflection);
                                    param_7 = _e355;
                                    let _e356 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e356;
                                } else {
                                    let _e357 = (*view);
                                    if (_e357 == 9i) {
                                        let _e359 = (*shadow);
                                        c_4 = vec3(_e359);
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
    let _e361 = c_4;
    return vec4<f32>(_e361.x, _e361.y, _e361.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e285 = unnamed_1.rainMap[2i][1u];
    side = i32(_e285);
    let _e287 = side;
    let _e289 = (*at);
    (*at) = (_e289 & vec2((_e287 - 1i)));
    let _e292 = (*layer);
    let _e293 = side;
    let _e299 = (*at)[0u];
    let _e304 = (*at)[1u];
    let _e306 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e292 * (_e293 >> u32(2i)))) + (_e299 >> u32(2i))), _e304), 0i);
    let _e308 = (*at)[0u];
    let _e309 = (_e308 & 3i);
    return select(select(select(_e306[0i], _e306[1i], (1i == _e309)), _e306[2i], (2i == _e309)), _e306[3i], (3i == _e309));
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
    var phi_2352_: bool;

    let _e300 = (*layer_1);
    if (_e300 == 0i) {
        let _e305 = unnamed_1.rainMap[2i][2u];
        local_3 = _e305;
    } else {
        let _e309 = unnamed_1.rainMap[2i][3u];
        local_3 = _e309;
    }
    let _e310 = local_3;
    if (_e310 < 0.5f) {
        return 0f;
    }
    let _e312 = (*layer_1);
    let _e315 = unnamed_1.rainMap[_e312];
    window = _e315;
    let _e316 = (*p);
    let _e318 = window;
    let _e321 = (*p)[1u];
    let _e327 = unnamed_1.rainMap[2i][0u];
    let _e330 = (*n_2);
    at_1 = ((((_e316.xz + (_e318.zw * _e321)) / vec2(_e327)) + (_e330.xz * 1.5f)) - vec2(0.5f));
    let _e337 = (*p)[1u];
    let _e341 = unnamed_1.rainMap[2i][0u];
    let _e344 = (*n_2)[1u];
    height = (_e337 + ((1.5f * _e341) * _e344));
    let _e347 = at_1;
    first = floor(_e347);
    let _e349 = first;
    let _e350 = window;
    inside = (_e349 - _e350.xy);
    let _e353 = inside;
    let _e355 = any((_e353 < vec2<f32>(0f, 0f)));
    phi_2352_ = _e355;
    if !(_e355) {
        let _e357 = inside;
        let _e361 = unnamed_1.rainMap[2i][1u];
        phi_2352_ = any((_e357 >= vec2((_e361 - 1f))));
    }
    let _e367 = phi_2352_;
    if _e367 {
        return 0f;
    }
    let _e368 = first;
    texel = vec2<i32>(_e368);
    let _e370 = at_1;
    let _e371 = first;
    f = (_e370 - _e371);
    let _e373 = texel;
    param_8 = _e373;
    let _e374 = (*layer_1);
    param_9 = _e374;
    let _e375 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_8), (&param_9));
    let _e376 = texel;
    param_10 = (_e376 + vec2<i32>(1i, 0i));
    let _e378 = (*layer_1);
    param_11 = _e378;
    let _e379 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_10), (&param_11));
    let _e380 = texel;
    param_12 = (_e380 + vec2<i32>(0i, 1i));
    let _e382 = (*layer_1);
    param_13 = _e382;
    let _e383 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_12), (&param_13));
    let _e384 = texel;
    param_14 = (_e384 + vec2<i32>(1i, 1i));
    let _e386 = (*layer_1);
    param_15 = _e386;
    let _e387 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_14), (&param_15));
    above = vec4<f32>(_e375, _e379, _e383, _e387);
    let _e389 = above;
    let _e390 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e389 > vec4(_e390)));
    let _e395 = covered[0u];
    let _e397 = covered[1u];
    let _e399 = f[0u];
    let _e402 = covered[2u];
    let _e404 = covered[3u];
    let _e406 = f[0u];
    let _e409 = f[1u];
    return mix(mix(_e395, _e397, _e399), mix(_e402, _e404, _e406), _e409);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_4: vec3<f32>;

    let _e283 = (*v_1);
    let _e284 = (*v_1);
    length2_ = dot(_e283, _e284);
    let _e286 = length2_;
    if (_e286 > 0.00000000000000000001f) {
        let _e288 = (*v_1);
        let _e289 = length2_;
        local_4 = (_e288 * inverseSqrt(_e289));
    } else {
        let _e292 = (*fallback);
        local_4 = _e292;
    }
    let _e293 = local_4;
    return _e293;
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

    let _e293 = unnamed_1.weatherData[1i][3u];
    count = i32(_e293);
    let _e297 = unnamed_1.weatherData[2i];
    let _e302 = unnamed_1.weatherData[3i][3u];
    slant = (_e297.xy / vec2(max(_e302, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e306 = i;
        if (_e306 < 8i) {
            let _e308 = i;
            let _e309 = count;
            if (_e308 >= _e309) {
                break;
            }
            let _e311 = i;
            let _e316 = unnamed_1.weatherData[(4i + (2i * _e311))];
            lo = _e316.xyz;
            let _e318 = i;
            let _e323 = unnamed_1.weatherData[(5i + (2i * _e318))];
            hi = _e323.xyz;
            let _e326 = lo[1u];
            let _e328 = (*p_1)[1u];
            h = (_e326 - _e328);
            let _e330 = h;
            if (_e330 < 0f) {
                continue;
            }
            let _e332 = (*p_1);
            let _e334 = slant;
            let _e335 = h;
            q = (_e332.xz - (_e334 * _e335));
            let _e339 = q[0u];
            let _e341 = lo[0u];
            let _e344 = hi[0u];
            let _e346 = q[0u];
            let _e350 = q[1u];
            let _e352 = lo[2u];
            let _e355 = hi[2u];
            let _e357 = q[1u];
            inside_1 = min(min((_e339 - _e341), (_e344 - _e346)), min((_e350 - _e352), (_e355 - _e357)));
            let _e361 = h;
            edge = (0.08f + (0.03f * _e361));
            let _e364 = cover;
            let _e365 = edge;
            let _e367 = edge;
            let _e368 = inside_1;
            cover = max(_e364, smoothstep(-(_e365), _e367, _e368));
            continue;
        } else {
            break;
        }
        continuing {
            let _e371 = i;
            i = (_e371 + 1i);
        }
    }
    let _e373 = cover;
    return _e373;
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

    let _e295 = unnamed_1.weatherData[1i][2u];
    flash = _e295;
    let _e296 = flash;
    if (NO_WEATHER || (_e296 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e299 = world_1;
    param_16 = _e299;
    let _e300 = shelterCover_u0028_vf3_u003b((&param_16));
    let _e301 = surfaceNormal_1;
    param_17 = _e301;
    param_18 = vec3<f32>(0f, 1f, 0f);
    let _e302 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_17), (&param_18));
    let _e303 = world_1;
    param_19 = _e303;
    param_20 = _e302;
    param_21 = 0i;
    let _e304 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_19), (&param_20), (&param_21));
    cover_1 = max(_e300, _e304);
    let _e306 = cover_1;
    open = (1f - (0.75f * _e306));
    let _e309 = flash;
    let _e310 = open;
    let _e314 = unnamed_1.weatherData[3i];
    let _e317 = (*base_1);
    let _e319 = (*metallic);
    let _e322 = (*ao);
    let _e325 = (*n_3)[1u];
    return (((((_e314.xyz * (_e309 * _e310)) * _e317) * (1f - _e319)) * _e322) * (0.35f + (0.65f * max(_e325, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e281 = (*uv_2);
    let _e282 = (*pitch);
    let _e287 = (*pitch);
    return ((vec2(1f) + (_e281 * (_e282 - 2f))) / vec2(_e287));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2886_: bool;

    let _e281 = (*ray_1);
    a = abs(_e281);
    let _e284 = a[0u];
    let _e286 = a[1u];
    let _e287 = (_e284 >= _e286);
    phi_2886_ = _e287;
    if _e287 {
        let _e289 = a[0u];
        let _e291 = a[2u];
        phi_2886_ = (_e289 >= _e291);
    }
    let _e294 = phi_2886_;
    if _e294 {
        let _e296 = (*ray_1)[0u];
        return select(1i, 0i, (_e296 >= 0f));
    }
    let _e300 = a[1u];
    let _e302 = a[2u];
    if (_e300 >= _e302) {
        let _e305 = (*ray_1)[1u];
        return select(3i, 2i, (_e305 >= 0f));
    }
    let _e309 = (*ray_1)[2u];
    return select(5i, 4i, (_e309 >= 0f));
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

    let _e289 = (*d_1);
    param_22 = _e289;
    let _e290 = pointFace_u0028_vf3_u003b((&param_22));
    face = _e290;
    let _e291 = face;
    if (_e291 < 2i) {
        let _e293 = face;
        if (_e293 == 0i) {
            let _e296 = (*d_1)[2u];
            local_5 = -(_e296);
        } else {
            let _e299 = (*d_1)[2u];
            local_5 = _e299;
        }
        let _e300 = local_5;
        let _e302 = (*d_1)[1u];
        let _e306 = (*d_1)[0u];
        st = (vec2<f32>(_e300, -(_e302)) / vec2(abs(_e306)));
    } else {
        let _e310 = face;
        if (_e310 < 4i) {
            let _e313 = (*d_1)[0u];
            let _e314 = face;
            if (_e314 == 2i) {
                let _e317 = (*d_1)[2u];
                local_6 = _e317;
            } else {
                let _e319 = (*d_1)[2u];
                local_6 = -(_e319);
            }
            let _e321 = local_6;
            let _e324 = (*d_1)[1u];
            st = (vec2<f32>(_e313, _e321) / vec2(abs(_e324)));
        } else {
            let _e328 = face;
            if (_e328 == 4i) {
                let _e331 = (*d_1)[0u];
                local_7 = _e331;
            } else {
                let _e333 = (*d_1)[0u];
                local_7 = -(_e333);
            }
            let _e335 = local_7;
            let _e337 = (*d_1)[1u];
            let _e341 = (*d_1)[2u];
            st = (vec2<f32>(_e335, -(_e337)) / vec2(abs(_e341)));
        }
    }
    let _e345 = face;
    let _e348 = st;
    param_23 = ((_e348 * 0.5f) + vec2(0.5f));
    let _e352 = (*pitch_1);
    param_24 = _e352;
    let _e353 = innerTile_u0028_vf2_u003b_f1_u003b((&param_23), (&param_24));
    return (vec2<f32>(f32(_e345), 0f) + _e353);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_25: vec3<f32>;
    var param_26: f32;

    let _e288 = unnamed_1.localLights[0i][2u];
    c_5 = _e288;
    let _e292 = unnamed_1.localLights[0i][3u];
    s = _e292;
    let _e293 = c_5;
    let _e295 = (*direction)[0u];
    let _e297 = s;
    let _e299 = (*direction)[2u];
    let _e303 = (*direction)[1u];
    let _e304 = s;
    let _e306 = (*direction)[0u];
    let _e308 = c_5;
    let _e310 = (*direction)[2u];
    param_25 = vec3<f32>(((_e293 * _e295) - (_e297 * _e299)), _e303, ((_e304 * _e306) + (_e308 * _e310)));
    let _e314 = (*pitch_2);
    param_26 = _e314;
    let _e315 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_25), (&param_26));
    return _e315;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e282 = (*face_1);
    let _e283 = (*layer_2);
    let _e288 = (*grid);
    let _e290 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e282 + vec2<f32>(0f, (6f + (8f * _e283)))) / _e288), 0f);
    return _e290.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e286 = (*roughness_2);
    row = (_e286 * 5f);
    let _e288 = (*face_2);
    let _e289 = row;
    let _e291 = (*layer_3);
    lo_1 = (_e288 + vec2<f32>(0f, (floor(_e289) + (8f * _e291))));
    let _e296 = (*face_2);
    let _e297 = row;
    let _e299 = (*layer_3);
    hi_1 = (_e296 + vec2<f32>(0f, (ceil(_e297) + (8f * _e299))));
    let _e304 = lo_1;
    let _e305 = (*grid_1);
    let _e307 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e304 / _e305), 0f);
    let _e309 = hi_1;
    let _e310 = (*grid_1);
    let _e312 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e309 / _e310), 0f);
    let _e314 = row;
    return mix(_e307.xyz, _e312.xyz, vec3(fract(_e314)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_8: vec3<f32>;

    let _e289 = (*i_1);
    let _e294 = unnamed_1.reflectionData[(4i + (2i * _e289))];
    center = _e294.xyz;
    let _e296 = (*i_1);
    let _e301 = unnamed_1.reflectionData[(5i + (2i * _e296))];
    extents = _e301.xyz;
    let _e303 = center;
    let _e304 = extents;
    let _e306 = (*p_2);
    low = ((_e303 - _e304) - _e306);
    let _e308 = center;
    let _e309 = extents;
    let _e311 = (*p_2);
    high = ((_e308 + _e309) - _e311);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e313 = axis;
        if (_e313 < 3i) {
            let _e315 = axis;
            let _e317 = (*r)[_e315];
            if (abs(_e317) >= 0.000001f) {
                let _e320 = t;
                let _e321 = axis;
                let _e323 = low[_e321];
                let _e324 = axis;
                let _e326 = (*r)[_e324];
                let _e328 = axis;
                let _e330 = high[_e328];
                let _e331 = axis;
                let _e333 = (*r)[_e331];
                t = min(_e320, max((_e323 / _e326), (_e330 / _e333)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e337 = axis;
            axis = (_e337 + 1i);
        }
    }
    let _e339 = t;
    if (_e339 < 100000000000000000000000000000f) {
        let _e341 = (*p_2);
        let _e342 = (*r);
        let _e343 = t;
        let _e347 = center;
        local_8 = ((_e341 + (_e342 * max(_e343, 0f))) - _e347);
    } else {
        let _e349 = (*r);
        local_8 = _e349;
    }
    let _e350 = local_8;
    return _e350;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_9: f32;

    let _e286 = (*i_2);
    let _e291 = unnamed_1.reflectionData[(4i + (2i * _e286))];
    shape = _e291;
    let _e292 = (*i_2);
    let _e297 = unnamed_1.reflectionData[(5i + (2i * _e292))];
    size_1 = _e297;
    let _e298 = size_1;
    let _e300 = (*p_3);
    let _e301 = shape;
    inside_2 = (_e298.xyz - abs((_e300 - _e301.xyz)));
    let _e307 = inside_2[0u];
    let _e309 = inside_2[1u];
    let _e311 = inside_2[2u];
    margin = min(_e307, min(_e309, _e311));
    let _e314 = margin;
    if (_e314 <= 0f) {
        return 0f;
    }
    let _e317 = shape[3u];
    if (_e317 > 0f) {
        let _e319 = margin;
        let _e321 = shape[3u];
        local_9 = min((_e319 / _e321), 1f);
    } else {
        local_9 = 1f;
    }
    let _e324 = local_9;
    return _e324;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e283 = unnamed_1.bakedLight[0i];
    let _e286 = (*x);
    let _e287 = (*y);
    let _e290 = textureLoad(environmentMapTexture, (vec2<i32>(_e283.xy) + vec2<i32>(_e286, _e287)), 0i);
    return _e290;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e282 = (*d_2);
    a_1 = abs(_e282);
    let _e284 = (*d_2);
    let _e287 = a_1[0u];
    let _e289 = a_1[1u];
    let _e292 = a_1[2u];
    p_4 = (_e284.xy / vec2(((_e287 + _e289) + _e292)));
    let _e297 = (*d_2)[2u];
    if (_e297 < 0f) {
        let _e299 = p_4;
        let _e305 = p_4[0u];
        let _e309 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e299.yx)) * vec2<f32>(select(-1f, 1f, (_e305 >= 0f)), select(-1f, 1f, (_e309 >= 0f))));
    }
    let _e314 = p_4;
    return ((_e314 * 0.5f) + vec2(0.5f));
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

    let _e327 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e327.xyz);
    let _e331 = count_1[0u];
    if (_e331 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e335 = unnamed_1.bakedLight[2i];
    spacing = _e335.xyz;
    let _e337 = count_1;
    last = vec3<f32>((_e337 - vec3(1i)));
    let _e341 = world_1;
    let _e344 = unnamed_1.bakedLight[1i];
    let _e347 = spacing;
    cell = ((_e341 - _e344.xyz) / _e347);
    let _e349 = cell;
    let _e351 = cell;
    let _e352 = last;
    beyond = max(max(-(_e349), (_e351 - _e352)), vec3<f32>(0f, 0f, 0f));
    let _e357 = beyond[0u];
    let _e359 = beyond[1u];
    let _e361 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e357, max(_e359, _e361)))), 1f);
    let _e367 = inside_3;
    if (_e367 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e370 = spacing[0u];
    let _e372 = spacing[1u];
    let _e374 = spacing[2u];
    nearest = min(_e370, min(_e372, _e374));
    let _e377 = world_1;
    let _e378 = (*n_4);
    let _e380 = (*v_2);
    let _e384 = nearest;
    from_ = (_e377 + ((((_e378 * 0.6f) + (_e380 * 0.4f)) * 0.25f) * _e384));
    let _e387 = cell;
    let _e389 = last;
    low_1 = vec3<i32>(clamp(floor(_e387), vec3<f32>(0f, 0f, 0f), _e389));
    let _e392 = cell;
    let _e393 = low_1;
    part = clamp((_e392 - vec3<f32>(_e393)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e400 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e400) / 8i);
    let _e403 = (*n_4);
    across = vec4<f32>(1f, _e403.x, _e403.y, _e403.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e408 = i_3;
        if (_e408 < 8i) {
            let _e410 = i_3;
            let _e412 = i_3;
            let _e416 = i_3;
            corner = vec3<i32>((_e410 & 1i), ((_e412 >> u32(1i)) & 1i), (_e416 >> u32(2i)));
            let _e420 = part;
            let _e423 = part;
            let _e424 = corner;
            share = mix((vec3(1f) - _e420), _e423, vec3<f32>(_e424));
            let _e428 = share[0u];
            let _e430 = share[1u];
            let _e433 = share[2u];
            weight = ((_e428 * _e430) * _e433);
            let _e435 = weight;
            if (_e435 < 0.0001f) {
                continue;
            }
            let _e437 = low_1;
            let _e438 = corner;
            let _e440 = count_1;
            at_2 = min((_e437 + _e438), (_e440 - vec3(1i)));
            let _e445 = at_2[2u];
            let _e447 = count_1[1u];
            let _e450 = at_2[1u];
            let _e453 = count_1[0u];
            let _e456 = at_2[0u];
            index = ((((_e445 * _e447) + _e450) * _e453) + _e456);
            let _e458 = index;
            let _e459 = columns;
            x_1 = ((_e458 - (i32(floor((f32(_e458) / f32(_e459)))) * _e459)) * 8i);
            let _e471 = unnamed_1.bakedLight[1i][3u];
            let _e473 = index;
            let _e474 = columns;
            y_1 = (i32(_e471) + ((_e473 / _e474) * 9i));
            let _e480 = unnamed_1.bakedLight[1i];
            let _e482 = at_2;
            let _e484 = spacing;
            probe = (_e480.xyz + (vec3<f32>(_e482) * _e484));
            let _e487 = probe;
            let _e488 = world_1;
            param_27 = (_e487 - _e488);
            let _e490 = (*n_4);
            param_28 = _e490;
            let _e491 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
            let _e492 = (*n_4);
            facing = ((0.5f * dot(_e491, _e492)) + 0.5f);
            let _e496 = facing;
            let _e497 = facing;
            let _e500 = weight;
            weight = (_e500 * ((_e496 * _e497) + 0.05f));
            let _e502 = from_;
            let _e503 = probe;
            away_1 = (_e502 - _e503);
            let _e505 = away_1;
            range = length(_e505);
            let _e507 = x_1;
            let _e509 = y_1;
            let _e515 = away_1;
            param_29 = _e515;
            let _e516 = (*n_4);
            param_30 = _e516;
            let _e517 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
            param_31 = _e517;
            let _e518 = octahedral_u0028_vf3_u003b((&param_31));
            tile = ((vec2<f32>(f32(_e507), f32((_e509 + 1i))) + vec2(1f)) + (_e518 * 6f));
            let _e523 = unnamed_1.bakedLight[0i];
            let _e525 = tile;
            let _e527 = textureDimensions(environmentMapTexture, 0i);
            let _e531 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e523.xy + _e525) / vec2<f32>(vec2<i32>(_e527))), 0f);
            moments = _e531.xy;
            let _e533 = range;
            let _e535 = moments[0u];
            if (_e533 > _e535) {
                let _e538 = moments[1u];
                let _e540 = moments[0u];
                let _e542 = moments[0u];
                variance = abs((_e538 - (_e540 * _e542)));
                let _e546 = range;
                let _e548 = moments[0u];
                past = (_e546 - _e548);
                let _e550 = variance;
                let _e551 = variance;
                let _e552 = past;
                let _e553 = past;
                seen = (_e550 / max((_e551 + (_e552 * _e553)), 0.00000001f));
                let _e558 = seen;
                let _e559 = seen;
                let _e561 = seen;
                let _e564 = weight;
                weight = (_e564 * max(((_e558 * _e559) * _e561), 0.0001f));
            }
            let _e566 = x_1;
            param_32 = (_e566 + 3i);
            let _e568 = y_1;
            param_33 = _e568;
            let _e569 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_32), (&param_33));
            if (_e569.x < 0.5f) {
                let _e572 = weight;
                weight = (_e572 * 0.001f);
            }
            let _e574 = weight;
            let _e575 = x_1;
            param_34 = _e575;
            let _e576 = y_1;
            param_35 = _e576;
            let _e577 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_34), (&param_35));
            let _e578 = across;
            let _e580 = x_1;
            param_36 = (_e580 + 1i);
            let _e582 = y_1;
            param_37 = _e582;
            let _e583 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_36), (&param_37));
            let _e584 = across;
            let _e586 = x_1;
            param_38 = (_e586 + 2i);
            let _e588 = y_1;
            param_39 = _e588;
            let _e589 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_38), (&param_39));
            let _e590 = across;
            let _e595 = light_3;
            light_3 = (_e595 + (max(vec3<f32>(dot(_e577, _e578), dot(_e583, _e584), dot(_e589, _e590)), vec3<f32>(0f, 0f, 0f)) * _e574));
            let _e597 = weight;
            let _e598 = total;
            total = (_e598 + _e597);
            continue;
        } else {
            break;
        }
        continuing {
            let _e600 = i_3;
            i_3 = (_e600 + 1i);
        }
    }
    let _e602 = light_3;
    let _e603 = total;
    let _e606 = (_e602 / vec3(max(_e603, 0.000000000001f)));
    let _e607 = inside_3;
    return vec4<f32>(_e606.x, _e606.y, _e606.z, _e607);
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

    let _e293 = lightmapCoord_1[2u];
    chart = i32((_e293 + 0.5f));
    let _e299 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e299);
    let _e301 = chart;
    let _e302 = width;
    let _e313 = unnamed_1.bakedLight[2i][3u];
    let _e315 = chart;
    let _e316 = width;
    param_40 = (_e301 - (i32(floor((f32(_e301) / f32(_e302)))) * _e302));
    param_41 = (i32(_e313) + (_e315 / _e316));
    let _e319 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_40), (&param_41));
    place = _e319;
    let _e322 = unnamed_1.bakedLight[0i];
    let _e324 = place;
    let _e329 = lightmapCoord_1;
    let _e332 = place;
    at_3 = (((_e322.xy + _e324.xy) + vec2(0.5f)) + (clamp(_e329.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e332.zw - vec2(1f))));
    let _e338 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e338));
    let _e341 = at_3;
    let _e342 = size_2;
    let _e344 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e341 / _e342), 0f);
    light_4 = _e344.xyz;
    let _e346 = at_3;
    let _e350 = unnamed_1.bakedLight[0i][3u];
    let _e353 = size_2;
    let _e355 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e346 + vec2<f32>(0f, _e350)) / _e353), 0f);
    from_1 = _e355.xyz;
    let _e357 = from_1;
    let _e358 = surfaceNormal_1;
    param_42 = _e358;
    let _e359 = (*n_5);
    param_43 = _e359;
    let _e360 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    flatLight = (1f + max(dot(_e357, _e360), 0f));
    let _e364 = light_4;
    let _e365 = from_1;
    let _e366 = (*n_5);
    let _e369 = flatLight;
    return (_e364 * clamp(((1f + dot(_e365, _e366)) / _e369), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_10: vec4<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var phi_5052_: bool;

    phi_5052_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e289 = unnamed_1.bakedLight[0i][2u];
        phi_5052_ = (_e289 < 0.5f);
    }
    let _e292 = phi_5052_;
    if _e292 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e295 = unnamed_1.skyLight[1i];
    let _e296 = _e295.xyz;
    let _e302 = lightmapCoord_1[2u];
    if (_e302 > -0.5f) {
        let _e304 = (*n_6);
        param_44 = _e304;
        let _e305 = lightmapLight_u0028_vf3_u003b((&param_44));
        local_10 = vec4<f32>(_e305.x, _e305.y, _e305.z, 1f);
    } else {
        let _e310 = (*n_6);
        param_45 = _e310;
        let _e311 = (*v_3);
        param_46 = _e311;
        let _e312 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
        local_10 = _e312;
    }
    let _e313 = local_10;
    return (vec4<f32>(_e296.x, _e296.y, _e296.z, 1f) * _e313);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4534_: bool;

    phi_4534_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e283 = unnamed_1.reflectionData[3i][0u];
        phi_4534_ = (_e283 < 0.5f);
    }
    let _e286 = phi_4534_;
    if _e286 {
        return 1f;
    }
    let _e287 = gl_FragCoord_1;
    let _e290 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e287.xy), 0i);
    return _e290.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e281 = (*ndc_1);
    uv_3 = ((_e281.xy * 0.5f) + vec2(0.5f));
    let _e287 = uv_3[1u];
    uv_3[1u] = (1f - _e287);
    let _e290 = uv_3;
    return _e290;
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
    var phi_3938_: bool;
    var phi_3945_: bool;
    var phi_3953_: bool;
    var phi_3960_: bool;
    var phi_4064_: bool;
    var phi_4085_: bool;

    let _e334 = unnamed_1.reflectionData[0i];
    settings = _e334;
    let _e337 = unnamed_1.reflectionData[1i];
    history = _e337;
    phi_3938_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e342 = unnamed_1.reflectionData[3i][1u];
        phi_3938_ = (_e342 < 0.5f);
    }
    let _e345 = phi_3938_;
    phi_3945_ = _e345;
    if !(_e345) {
        let _e348 = history[2u];
        phi_3945_ = (_e348 < 0.5f);
    }
    let _e351 = phi_3945_;
    phi_3953_ = _e351;
    if !(_e351) {
        let _e353 = (*roughness_3);
        let _e355 = history[0u];
        phi_3953_ = (_e353 >= _e355);
    }
    let _e358 = phi_3953_;
    phi_3960_ = _e358;
    if !(_e358) {
        let _e361 = settings[0u];
        phi_3960_ = (_e361 <= 0f);
    }
    let _e364 = phi_3960_;
    if _e364 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e365 = (*v_4);
    let _e367 = (*n_7);
    r_1 = reflect(-(_e365), _e367);
    let _e370 = settings[1u];
    reach_1 = _e370;
    let _e372 = settings[3u];
    thickness = _e372;
    let _e374 = settings[2u];
    steps = i32(_e374);
    let _e377 = unnamed.camera;
    let _e379 = world_1;
    eyeDistance = distance(_e377.xyz, _e379);
    let _e381 = world_1;
    let _e382 = (*n_7);
    let _e383 = eyeDistance;
    start = (_e381 + (_e382 * max(0.01f, (0.002f * _e383))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e388 = k;
        if (_e388 <= 64i) {
            let _e390 = k;
            let _e391 = steps;
            if (_e390 > _e391) {
                break;
            }
            let _e393 = k;
            let _e395 = steps;
            f_1 = (f32(_e393) / f32(_e395));
            let _e398 = reach_1;
            let _e399 = f_1;
            let _e401 = f_1;
            t_1 = ((_e398 * _e399) * _e401);
            let _e403 = start;
            let _e404 = r_1;
            let _e405 = t_1;
            q_1 = (_e403 + (_e404 * _e405));
            let _e410 = unnamed_1.reflectionMatrices[0i];
            let _e411 = q_1;
            clip = (_e410 * vec4<f32>(_e411.x, _e411.y, _e411.z, 1f));
            let _e418 = clip[3u];
            if (_e418 <= 0f) {
                break;
            }
            let _e420 = clip;
            let _e423 = clip[3u];
            ndc_2 = (_e420.xyz / vec3(_e423));
            let _e426 = ndc_2;
            let _e430 = any((abs(_e426.xy) > vec2<f32>(1f, 1f)));
            phi_4064_ = _e430;
            if !(_e430) {
                let _e433 = ndc_2[2u];
                phi_4064_ = (_e433 > 1f);
            }
            let _e436 = phi_4064_;
            if _e436 {
                break;
            }
            let _e437 = ndc_2;
            param_47 = _e437;
            let _e438 = historyUV_u0028_vf3_u003b((&param_47));
            let _e439 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e438, 0f);
            d_3 = _e439.x;
            let _e441 = d_3;
            let _e442 = (_e441 < 0.9999998f);
            phi_4085_ = _e442;
            if _e442 {
                let _e443 = d_3;
                let _e445 = ndc_2[2u];
                phi_4085_ = (_e443 < _e445);
            }
            let _e448 = phi_4085_;
            if _e448 {
                let _e451 = unnamed_1.reflectionMatrices[1i];
                let _e452 = ndc_2;
                let _e453 = _e452.xy;
                let _e454 = d_3;
                h_1 = (_e451 * vec4<f32>(_e453.x, _e453.y, _e454, 1f));
                let _e460 = unnamed.camera;
                let _e462 = q_1;
                let _e465 = unnamed.camera;
                let _e467 = h_1;
                let _e470 = h_1[3u];
                gap_1 = (distance(_e460.xyz, _e462) - distance(_e465.xyz, (_e467.xyz / vec3(_e470))));
                let _e475 = gap_1;
                let _e476 = thickness;
                let _e477 = t_1;
                let _e478 = last_1;
                if (_e475 < (_e476 + (_e477 - _e478))) {
                    let _e482 = t_1;
                    found = _e482;
                    break;
                }
            }
            let _e483 = t_1;
            last_1 = _e483;
            continue;
        } else {
            break;
        }
        continuing {
            let _e484 = k;
            k = (_e484 + 1i);
        }
    }
    let _e486 = found;
    if (_e486 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e488 = last_1;
    lo_2 = _e488;
    let _e489 = found;
    hi_2 = _e489;
    k_1 = 0i;
    loop {
        let _e490 = k_1;
        if (_e490 < 6i) {
            let _e492 = lo_2;
            let _e493 = hi_2;
            mid = (0.5f * (_e492 + _e493));
            let _e498 = unnamed_1.reflectionMatrices[0i];
            let _e499 = start;
            let _e500 = r_1;
            let _e501 = mid;
            let _e503 = (_e499 + (_e500 * _e501));
            clip_1 = (_e498 * vec4<f32>(_e503.x, _e503.y, _e503.z, 1f));
            let _e509 = clip_1;
            let _e512 = clip_1[3u];
            ndc_3 = (_e509.xyz / vec3(_e512));
            let _e515 = ndc_3;
            param_48 = _e515;
            let _e516 = historyUV_u0028_vf3_u003b((&param_48));
            let _e517 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e516, 0f);
            d_4 = _e517.x;
            let _e519 = d_4;
            let _e521 = ndc_3[2u];
            if (_e519 < _e521) {
                let _e523 = mid;
                hi_2 = _e523;
            } else {
                let _e524 = mid;
                lo_2 = _e524;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e525 = k_1;
            k_1 = (_e525 + 1i);
        }
    }
    let _e529 = unnamed_1.reflectionMatrices[0i];
    let _e530 = start;
    let _e531 = r_1;
    let _e532 = hi_2;
    let _e534 = (_e530 + (_e531 * _e532));
    clip_2 = (_e529 * vec4<f32>(_e534.x, _e534.y, _e534.z, 1f));
    let _e540 = clip_2;
    let _e543 = clip_2[3u];
    ndc_4 = (_e540.xyz / vec3(_e543));
    let _e546 = ndc_4;
    param_49 = _e546;
    let _e547 = historyUV_u0028_vf3_u003b((&param_49));
    uv_4 = _e547;
    let _e548 = uv_4;
    let _e549 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e548, 0f);
    d_5 = _e549.x;
    let _e551 = d_5;
    if (_e551 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e555 = unnamed_1.reflectionMatrices[1i];
    let _e556 = ndc_4;
    let _e557 = _e556.xy;
    let _e558 = d_5;
    h_2 = (_e555 * vec4<f32>(_e557.x, _e557.y, _e558, 1f));
    let _e563 = h_2;
    let _e566 = h_2[3u];
    hit_1 = (_e563.xyz / vec3(_e566));
    let _e571 = unnamed_1.reflectionMatrices[2i];
    let _e572 = hit_1;
    before = (_e571 * vec4<f32>(_e572.x, _e572.y, _e572.z, 1f));
    let _e579 = before[3u];
    if (_e579 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e581 = before;
    let _e584 = before[3u];
    previous = (_e581.xyz / vec3(_e584));
    let _e587 = previous;
    if any((abs(_e587.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e592 = previous;
    param_50 = _e592;
    let _e593 = historyUV_u0028_vf3_u003b((&param_50));
    back = _e593;
    let _e594 = back;
    let _e595 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e594, 0f);
    pd = _e595.x;
    let _e597 = pd;
    if (_e597 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e601 = unnamed_1.reflectionMatrices[3i];
    let _e602 = previous;
    let _e603 = _e602.xy;
    let _e604 = pd;
    ph = (_e601 * vec4<f32>(_e603.x, _e603.y, _e604, 1f));
    let _e609 = thickness;
    let _e612 = unnamed.camera;
    let _e614 = hit_1;
    tolerance = max((0.5f * _e609), (0.02f * distance(_e612.xyz, _e614)));
    let _e618 = ph;
    let _e621 = ph[3u];
    let _e624 = hit_1;
    let _e626 = tolerance;
    if (distance((_e618.xyz / vec3(_e621)), _e624) > _e626) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e628 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e628));
    let _e631 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e631));
    let _e636 = back;
    let _e637 = size_3;
    let _e640 = limit_1;
    let _e642 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e636, (vec2(0.5f) / _e637), _e640), 0f);
    c_6 = _e642.xyz;
    let _e644 = (*roughness_3);
    let _e645 = (*roughness_3);
    let _e647 = hi_2;
    let _e650 = unnamed.camera;
    let _e652 = hit_1;
    spread = min((((_e644 * _e645) * _e647) / max(distance(_e650.xyz, _e652), 0.1f)), 0.05f);
    let _e657 = spread;
    let _e659 = size_3[1u];
    if ((_e657 * _e659) >= 1f) {
        let _e662 = spread;
        let _e664 = size_3[1u];
        let _e667 = size_3[0u];
        let _e669 = spread;
        o = vec2<f32>(((_e662 * _e664) / _e667), _e669);
        let _e671 = back;
        let _e672 = o;
        let _e674 = size_3;
        let _e677 = limit_1;
        let _e679 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e671 + _e672), (vec2(0.5f) / _e674), _e677), 0f);
        let _e681 = c_6;
        c_6 = (_e681 + _e679.xyz);
        let _e683 = back;
        let _e684 = o;
        let _e686 = size_3;
        let _e689 = limit_1;
        let _e691 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e683 - _e684), (vec2(0.5f) / _e686), _e689), 0f);
        let _e693 = c_6;
        c_6 = (_e693 + _e691.xyz);
        let _e695 = back;
        let _e697 = o[0u];
        let _e699 = o[1u];
        let _e703 = size_3;
        let _e706 = limit_1;
        let _e708 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e695 + vec2<f32>(_e697, -(_e699))), (vec2(0.5f) / _e703), _e706), 0f);
        let _e710 = c_6;
        c_6 = (_e710 + _e708.xyz);
        let _e712 = back;
        let _e714 = o[0u];
        let _e717 = o[1u];
        let _e720 = size_3;
        let _e723 = limit_1;
        let _e725 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e712 + vec2<f32>(-(_e714), _e717)), (vec2(0.5f) / _e720), _e723), 0f);
        let _e727 = c_6;
        c_6 = (_e727 + _e725.xyz);
        let _e729 = c_6;
        c_6 = (_e729 * 0.2f);
    }
    let _e732 = surfaceMode[1u];
    if (_e732 < 0.5f) {
        let _e734 = c_6;
        param_51 = _e734;
        let _e735 = srgbToLinear_u0028_vf3_u003b((&param_51));
        c_6 = _e735;
    }
    let _e738 = unnamed.sun[3u];
    let _e740 = c_6;
    c_6 = (_e740 / vec3(max(_e738, 0.000001f)));
    let _e743 = uv_4;
    let _e744 = uv_4;
    let _e748 = back;
    let _e749 = back;
    edge_1 = min(min(_e743, (vec2(1f) - _e744)), min(_e748, (vec2(1f) - _e749)));
    let _e755 = edge_1[0u];
    let _e757 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e755, _e757));
    let _e760 = hi_2;
    let _e761 = reach_1;
    let _e765 = confidence;
    confidence = (_e765 * (1f - smoothstep(0.75f, 1f, (_e760 / _e761))));
    let _e768 = history[0u];
    let _e771 = history[0u];
    let _e772 = (*roughness_3);
    let _e775 = confidence;
    confidence = (_e775 * (1f - smoothstep((0.7f * _e768), _e771, _e772)));
    let _e777 = r_1;
    let _e778 = (*v_4);
    let _e782 = confidence;
    confidence = (_e782 * (1f - smoothstep(0.55f, 0.9f, dot(_e777, _e778))));
    let _e784 = c_6;
    let _e785 = max(_e784, vec3<f32>(0f, 0f, 0f));
    let _e786 = confidence;
    let _e788 = settings[0u];
    return vec4<f32>(_e785.x, _e785.y, _e785.z, (_e786 * _e788));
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

    let _e349 = unnamed_1.localLights[0i][1u];
    intensity = _e349;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e350 = (*n_8);
    param_52 = _e350;
    let _e351 = (*v_5);
    param_53 = _e351;
    let _e352 = (*roughness_4);
    param_54 = _e352;
    let _e353 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_52), (&param_53), (&param_54));
    traced = _e353;
    let _e354 = screenOcclusion_u0028_();
    let _e355 = (*ao_1);
    (*ao_1) = (_e355 * _e354);
    let _e357 = (*n_8);
    param_55 = _e357;
    let _e358 = (*v_5);
    param_56 = _e358;
    let _e359 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
    baked = _e359;
    let _e360 = intensity;
    if (_e360 < 0f) {
        let _e362 = baked;
        let _e365 = baked[3u];
        let _e368 = (*base_2);
        let _e370 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e362.xyz, vec3(_e365)) * _e368) * (1f - _e370));
        let _e374 = traced[3u];
        if (_e374 > 0f) {
            let _e376 = (*n_8);
            let _e377 = (*v_5);
            nv = clamp(dot(_e376, _e377), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e380 = (*roughness_4);
            let _e381 = c0_;
            let _e383 = c1_;
            q_2 = ((_e381 * _e380) + _e383);
            let _e386 = q_2[0u];
            let _e388 = q_2[0u];
            let _e390 = nv;
            let _e395 = q_2[0u];
            let _e398 = q_2[1u];
            a004_ = ((min((_e386 * _e388), exp2((-9.28f * _e390))) * _e395) + _e398);
            let _e400 = a004_;
            let _e402 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e400) + _e402.zw);
            let _e405 = traced;
            let _e408 = traced[3u];
            let _e410 = (*base_2);
            let _e411 = (*metallic_1);
            let _e415 = ab[0u];
            let _e418 = ab[1u];
            let _e422 = (*ao_1);
            (*reflection_1) = (((_e405.xyz * _e408) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e410, vec3(_e411)) * _e415) + vec3(_e418))) * _e422);
        }
        let _e424 = ambient;
        let _e425 = (*ao_1);
        let _e427 = (*reflection_1);
        return ((_e424 * _e425) + _e427);
    }
    let _e432 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e432, 1f);
    let _e434 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e434));
    let _e437 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e437).x) / 6f);
    let _e445 = unnamed_1.bakedLight[3i][3u];
    if (_e445 > 0f) {
        let _e450 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e450;
        let _e451 = textureDimensions(environmentMapTexture, 0i);
        let _e454 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e451)) / vec2(_e454));
    }
    let _e457 = (*v_5);
    let _e459 = (*n_8);
    r_2 = reflect(-(_e457), _e459);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e464 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e464);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e466 = i_4;
        if (_e466 < 4i) {
            let _e468 = i_4;
            let _e469 = probes;
            let _e471 = rest;
            if ((_e468 >= _e469) || (_e471 <= 0f)) {
                break;
            }
            let _e474 = i_4;
            param_57 = _e474;
            let _e475 = world_1;
            param_58 = _e475;
            let _e476 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e477 = rest;
            w = min(_e476, _e477);
            let _e479 = w;
            if (_e479 <= 0f) {
                continue;
            }
            let _e481 = w;
            let _e482 = i_4;
            let _e488 = unnamed_1.reflectionData[(5i + (2i * _e482))][3u];
            scale = (_e481 * _e488);
            let _e490 = scale;
            let _e491 = i_4;
            param_59 = _e491;
            let _e492 = world_1;
            param_60 = _e492;
            let _e493 = r_2;
            param_61 = _e493;
            let _e494 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e494;
            let _e495 = pitch_3;
            param_63 = _e495;
            let _e496 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e497 = i_4;
            param_64 = _e496;
            param_65 = f32((_e497 + 1i));
            let _e500 = (*roughness_4);
            param_66 = _e500;
            let _e501 = grid_2;
            param_67 = _e501;
            let _e502 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e504 = prefiltered;
            prefiltered = (_e504 + (_e502 * _e490));
            let _e506 = scale;
            let _e507 = (*n_8);
            param_68 = _e507;
            let _e508 = pitch_3;
            param_69 = _e508;
            let _e509 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e510 = i_4;
            param_70 = _e509;
            param_71 = f32((_e510 + 1i));
            let _e513 = grid_2;
            param_72 = _e513;
            let _e514 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e516 = irradianceOverPi;
            irradianceOverPi = (_e516 + (_e514 * _e506));
            let _e518 = w;
            let _e519 = rest;
            rest = (_e519 - _e518);
            continue;
        } else {
            break;
        }
        continuing {
            let _e521 = i_4;
            i_4 = (_e521 + 1i);
        }
    }
    let _e523 = rest;
    if (_e523 > 0f) {
        let _e525 = rest;
        let _e526 = intensity;
        let _e528 = r_2;
        param_73 = _e528;
        let _e529 = pitch_3;
        param_74 = _e529;
        let _e530 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e530;
        param_76 = 0f;
        let _e531 = (*roughness_4);
        param_77 = _e531;
        let _e532 = grid_2;
        param_78 = _e532;
        let _e533 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e535 = prefiltered;
        prefiltered = (_e535 + (_e533 * (_e525 * _e526)));
        let _e537 = rest;
        let _e538 = intensity;
        let _e540 = (*n_8);
        param_79 = _e540;
        let _e541 = pitch_3;
        param_80 = _e541;
        let _e542 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e542;
        param_82 = 0f;
        let _e543 = grid_2;
        param_83 = _e543;
        let _e544 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e546 = irradianceOverPi;
        irradianceOverPi = (_e546 + (_e544 * (_e537 * _e538)));
    }
    let _e549 = baked[3u];
    if (_e549 > 0f) {
        let _e551 = baked;
        let _e554 = irradianceOverPi;
        dark = min(1f, (dot(_e551.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e554, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e559 = dark;
        let _e561 = baked[3u];
        let _e563 = prefiltered;
        prefiltered = (_e563 * mix(1f, _e559, _e561));
        let _e565 = irradianceOverPi;
        let _e566 = baked;
        let _e569 = baked[3u];
        irradianceOverPi = mix(_e565, _e566.xyz, vec3(_e569));
    }
    let _e572 = prefiltered;
    let _e573 = traced;
    let _e576 = traced[3u];
    prefiltered = mix(_e572, _e573.xyz, vec3(_e576));
    let _e579 = (*n_8);
    let _e580 = (*v_5);
    let _e583 = (*roughness_4);
    param_84 = vec2<f32>(clamp(dot(_e579, _e580), 0f, 1f), _e583);
    let _e585 = pitch_3;
    param_85 = _e585;
    let _e586 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e586;
    let _e587 = lut;
    let _e589 = grid_2;
    let _e591 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e587 + vec2<f32>(0f, 7f)) / _e589), 0f);
    ab_1 = _e591.xy;
    let _e593 = (*base_2);
    let _e594 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e593, vec3(_e594));
    let _e597 = f0_;
    let _e599 = ab_1[0u];
    let _e602 = ab_1[1u];
    f_2 = ((_e597 * _e599) + vec3(_e602));
    let _e605 = (*ao_1);
    let _e606 = prefiltered;
    let _e608 = f_2;
    (*reflection_1) = ((_e606 * _e605) * _e608);
    let _e610 = (*reflection_1);
    let _e611 = (*ao_1);
    let _e612 = irradianceOverPi;
    let _e614 = (*base_2);
    let _e616 = (*metallic_1);
    let _e619 = f_2;
    return (_e610 + ((((_e612 * _e611) * _e614) * (1f - _e616)) * (vec3(1f) - _e619)));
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
    var phi_3039_: bool;
    var phi_3050_: bool;

    let _e310 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e310));
    let _e313 = size_4;
    tile_1 = (_e313 / vec2<f32>(6f, 4f));
    let _e315 = (*distanceToLight);
    let _e318 = tile_1[0u];
    footprint = ((2f * _e315) / _e318);
    let _e320 = (*spot);
    if _e320 {
        let _e321 = (*outerCos);
        let _e322 = (*outerCos);
        let _e327 = (*outerCos);
        let _e331 = footprint;
        footprint = (_e331 * min(1f, (sqrt(max(0f, (1f - (_e321 * _e322)))) / max(0.001f, _e327))));
    }
    let _e333 = surfaceNormal_1;
    param_86 = _e333;
    param_87 = vec3<f32>(0f, 1f, 0f);
    let _e334 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
    normal = _e334;
    let _e335 = normal;
    let _e336 = (*l);
    nl = dot(_e335, _e336);
    let _e338 = nl;
    if (_e338 < 0f) {
        let _e340 = normal;
        normal = -(_e340);
    }
    let _e342 = world_1;
    let _e343 = footprint;
    let _e344 = normal;
    let _e345 = nl;
    let _e346 = nl;
    let _e352 = (*l);
    receiver = (_e342 + (((_e344 * sqrt(max(0f, (1f - (_e345 * _e346))))) + (_e352 * 0.125f)) * _e343));
    let _e357 = (*spot);
    if _e357 {
        local_11 = 0i;
    } else {
        let _e358 = receiver;
        let _e359 = (*position);
        param_88 = (_e358 - _e359);
        let _e361 = pointFace_u0028_vf3_u003b((&param_88));
        local_11 = _e361;
    }
    let _e362 = local_11;
    face_3 = _e362;
    let _e363 = (*slot);
    let _e365 = face_3;
    let _e369 = unnamed_1.localMatrices[((6i * _e363) + _e365)];
    let _e370 = receiver;
    clip_3 = (_e369 * vec4<f32>(_e370.x, _e370.y, _e370.z, 1f));
    let _e377 = clip_3[3u];
    if (_e377 <= 0f) {
        return 1f;
    }
    let _e379 = clip_3;
    let _e382 = clip_3[3u];
    p_5 = (_e379.xyz / vec3(_e382));
    let _e386 = p_5[2u];
    let _e387 = (_e386 < 0f);
    phi_3039_ = _e387;
    if !(_e387) {
        let _e390 = p_5[2u];
        phi_3039_ = (_e390 > 1f);
    }
    let _e393 = phi_3039_;
    phi_3050_ = _e393;
    if !(_e393) {
        let _e395 = p_5;
        phi_3050_ = any((abs(_e395.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e401 = phi_3050_;
    if _e401 {
        return 1f;
    }
    let _e402 = p_5;
    uv_5 = ((_e402.xy * 0.5f) + vec2(0.5f));
    let _e408 = uv_5[1u];
    uv_5[1u] = (1f - _e408);
    let _e411 = uv_5;
    let _e412 = tile_1;
    texel_1 = ((_e411 * _e412) - vec2(0.5f));
    let _e416 = texel_1;
    first_1 = (floor(_e416) + vec2(0.5f));
    let _e420 = tile_1;
    let _e421 = face_3;
    let _e423 = (*slot);
    origin = (_e420 * vec2<f32>(f32(_e421), f32(_e423)));
    let _e427 = origin;
    let _e428 = first_1;
    let _e429 = tile_1;
    let _e434 = size_4;
    lo_3 = ((_e427 + clamp(_e428, vec2<f32>(0.5f, 0.5f), (_e429 - vec2(0.5f)))) / _e434);
    let _e436 = origin;
    let _e437 = first_1;
    let _e440 = tile_1;
    let _e445 = size_4;
    hi_3 = ((_e436 + clamp((_e437 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e440 - vec2(0.5f)))) / _e445);
    let _e447 = texel_1;
    f_3 = fract(_e447);
    let _e450 = p_5[2u];
    z = (_e450 - 0.0000005f);
    let _e452 = z;
    let _e453 = lo_3;
    let _e454 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e453, 0f);
    a_2 = step(_e452, _e454.x);
    let _e457 = z;
    let _e459 = hi_3[0u];
    let _e461 = lo_3[1u];
    let _e463 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e459, _e461), 0f);
    b = step(_e457, _e463.x);
    let _e466 = z;
    let _e468 = lo_3[0u];
    let _e470 = hi_3[1u];
    let _e472 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e468, _e470), 0f);
    c_7 = step(_e466, _e472.x);
    let _e475 = z;
    let _e476 = hi_3;
    let _e477 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e476, 0f);
    d_6 = step(_e475, _e477.x);
    let _e480 = a_2;
    let _e481 = b;
    let _e483 = f_3[0u];
    let _e485 = c_7;
    let _e486 = d_6;
    let _e488 = f_3[0u];
    let _e491 = f_3[1u];
    return mix(mix(_e480, _e481, _e483), mix(_e485, _e486, _e488), _e491);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e280 = (*index_1);
    let _e282 = (*index_1);
    let _e286 = textureLoad(localLightDataTexture, vec2<i32>((_e280 & 255i), (_e282 >> u32(8i))), 0i);
    return _e286;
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

    let _e303 = (*v_6);
    let _e304 = (*l_1);
    param_89 = (_e303 + _e304);
    let _e306 = (*n_9);
    param_90 = _e306;
    let _e307 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    h_3 = _e307;
    let _e308 = (*n_9);
    let _e309 = (*l_1);
    nl_1 = clamp(dot(_e308, _e309), 0f, 1f);
    let _e312 = (*n_9);
    let _e313 = (*v_6);
    nv_1 = clamp(dot(_e312, _e313), 0f, 1f);
    let _e316 = (*n_9);
    let _e317 = h_3;
    nh = clamp(dot(_e316, _e317), 0f, 1f);
    let _e320 = (*v_6);
    let _e321 = h_3;
    vh = clamp(dot(_e320, _e321), 0f, 1f);
    let _e324 = (*roughness_5);
    let _e325 = (*roughness_5);
    alpha = (_e324 * _e325);
    let _e327 = alpha;
    let _e328 = alpha;
    a2_ = (_e327 * _e328);
    let _e330 = nh;
    let _e331 = nh;
    let _e334 = a2_;
    let _e335 = nh;
    let _e337 = nh;
    f_4 = ((1f - (_e330 * _e331)) + ((_e334 * _e335) * _e337));
    let _e340 = a2_;
    let _e341 = f_4;
    let _e343 = f_4;
    distribution = (_e340 / ((3.1415927f * _e341) * _e343));
    let _e346 = nl_1;
    let _e347 = nv_1;
    let _e348 = nv_1;
    let _e350 = a2_;
    let _e353 = a2_;
    let _e357 = nv_1;
    let _e358 = nl_1;
    let _e359 = nl_1;
    let _e361 = a2_;
    let _e364 = a2_;
    smith = ((_e346 * sqrt((((_e347 * _e348) * (1f - _e350)) + _e353))) + (_e357 * sqrt((((_e358 * _e359) * (1f - _e361)) + _e364))));
    let _e369 = smith;
    if (_e369 > 0f) {
        let _e371 = (*highlight);
        let _e372 = distribution;
        let _e374 = smith;
        local_12 = ((_e371 * _e372) * (0.5f / _e374));
    } else {
        local_12 = 0f;
    }
    let _e377 = local_12;
    specular = _e377;
    let _e378 = vh;
    schlick = pow((1f - _e378), 5f);
    let _e381 = (*base_3);
    let _e384 = specular;
    let _e386 = schlick;
    dielectric = mix((_e381 / vec3(3.1415927f)), vec3(_e384), vec3((0.04f + (0.96f * _e386))));
    let _e391 = (*base_3);
    let _e392 = schlick;
    let _e395 = specular;
    metal = (mix(_e391, vec3<f32>(1f, 1f, 1f), vec3(_e392)) * _e395);
    let _e397 = nl_1;
    let _e399 = dielectric;
    let _e400 = metal;
    let _e401 = (*metallic_2);
    return (mix(_e399, _e400, vec3(_e401)) * (3.1415927f * _e397));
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
    var phi_1444_: bool;
    var phi_1490_: bool;
    var phi_1622_: bool;
    var phi_1629_: bool;

    let _e312 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e312;
    let _e313 = reach_2;
    let _e315 = (NO_CONTACT_SHADOWS || (_e313 <= 0f));
    phi_1444_ = _e315;
    if !(_e315) {
        let _e317 = (*n_10);
        let _e318 = (*l_2);
        phi_1444_ = (dot(_e317, _e318) <= 0f);
    }
    let _e322 = phi_1444_;
    if _e322 {
        return 1f;
    }
    let _e323 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e323));
    let _e327 = unnamed_1.cameraViewProjection;
    let _e328 = (*p_6);
    origin_1 = (_e327 * vec4<f32>(_e328.x, _e328.y, _e328.z, 1f));
    let _e335 = unnamed_1.cameraViewProjection;
    let _e336 = (*l_2);
    let _e337 = reach_2;
    let _e338 = (_e336 * _e337);
    delta = (_e335 * vec4<f32>(_e338.x, _e338.y, _e338.z, 0f));
    let _e344 = origin_1;
    let _e345 = delta;
    end = (_e344 + _e345);
    let _e348 = origin_1[3u];
    let _e349 = (_e348 <= 0f);
    phi_1490_ = _e349;
    if !(_e349) {
        let _e352 = end[3u];
        phi_1490_ = (_e352 <= 0f);
    }
    let _e355 = phi_1490_;
    if _e355 {
        return 1f;
    }
    let _e356 = origin_1;
    let _e359 = origin_1[3u];
    screen = (_e356.xy / vec2(_e359));
    let _e362 = end;
    let _e365 = end[3u];
    let _e368 = screen;
    let _e370 = size_5;
    pixels = length((((_e362.xy / vec2(_e365)) - _e368) * (_e370 * 0.5f)));
    let _e374 = pixels;
    if (_e374 <= 1f) {
        return 1f;
    }
    let _e376 = pixels;
    weight_1 = smoothstep(1f, 4f, _e376);
    let _e378 = (*dpdx_);
    let _e379 = (*dpdy_);
    plane = cross(_e378, _e379);
    let _e381 = plane;
    let _e382 = plane;
    area = dot(_e381, _e382);
    let _e384 = area;
    if (_e384 > 0.00000000000000000001f) {
        let _e386 = plane;
        let _e387 = area;
        local_13 = (_e386 * inverseSqrt(_e387));
    } else {
        let _e390 = (*n_10);
        local_13 = _e390;
    }
    let _e391 = local_13;
    plane = _e391;
    let _e392 = plane;
    let _e393 = (*l_2);
    if (dot(_e392, _e393) < 0f) {
        let _e396 = plane;
        plane = -(_e396);
    }
    let _e398 = reach_2;
    let _e400 = (*dpdx_);
    let _e402 = (*dpdy_);
    clearance = max((0.01f * _e398), (0.1f * min(length(_e400), length(_e402))));
    let _e407 = origin_1;
    let _e409 = unnamed_1.cameraViewProjection;
    let _e410 = plane;
    let _e411 = reach_2;
    let _e413 = (_e410 * (0.02f * _e411));
    start_1 = (_e407 + (_e409 * vec4<f32>(_e413.x, _e413.y, _e413.z, 0f)));
    k_2 = 1i;
    loop {
        let _e420 = k_2;
        if (_e420 <= 8i) {
            let _e422 = k_2;
            t_2 = (f32(_e422) / 8f);
            let _e425 = start_1;
            let _e426 = delta;
            let _e427 = t_2;
            clip_4 = (_e425 + (_e426 * _e427));
            let _e431 = clip_4[3u];
            if (_e431 <= 0f) {
                break;
            }
            let _e433 = clip_4;
            let _e436 = clip_4[3u];
            ndc_5 = (_e433.xyz / vec3(_e436));
            let _e439 = ndc_5;
            let _e443 = any((abs(_e439.xy) > vec2<f32>(1f, 1f)));
            phi_1622_ = _e443;
            if !(_e443) {
                let _e446 = ndc_5[2u];
                phi_1622_ = (_e446 < 0f);
            }
            let _e449 = phi_1622_;
            phi_1629_ = _e449;
            if !(_e449) {
                let _e452 = ndc_5[2u];
                phi_1629_ = (_e452 > 1f);
            }
            let _e455 = phi_1629_;
            if _e455 {
                break;
            }
            let _e456 = ndc_5;
            let _e461 = size_5;
            let _e463 = size_5;
            let _e470 = size_5;
            uv_6 = ((floor(clamp((((_e456.xy * 0.5f) + vec2(0.5f)) * _e461), vec2<f32>(0f, 0f), (_e463 - vec2(1f)))) + vec2(0.5f)) / _e470);
            let _e472 = uv_6;
            center_1 = ((_e472 * 2f) - vec2(1f));
            let _e477 = uv_6[1u];
            uv_6[1u] = (1f - _e477);
            let _e480 = uv_6;
            let _e481 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e480, 0f);
            d_7 = _e481.x;
            let _e483 = d_7;
            let _e485 = ndc_5[2u];
            if (_e483 >= _e485) {
                continue;
            }
            let _e487 = uv_6;
            let _e488 = size_5;
            let _e490 = gl_FragCoord_1;
            offset = ((_e487 * _e488) - _e490.xy);
            let _e494 = gl_FragCoord_1[2u];
            let _e495 = (*depthSlope);
            let _e496 = offset;
            expected = (_e494 + dot(_e495, _e496));
            let _e499 = d_7;
            let _e500 = expected;
            let _e504 = offset[0u];
            let _e508 = offset[1u];
            if (abs((_e499 - _e500)) <= (0.0000004f * ((1f + abs(_e504)) + abs(_e508)))) {
                continue;
            }
            let _e514 = unnamed_1.cameraInverse;
            let _e515 = center_1;
            let _e516 = d_7;
            hit_2 = (_e514 * vec4<f32>(_e515.x, _e515.y, _e516, 1f));
            let _e522 = hit_2[3u];
            let _e523 = hit_2;
            let _e526 = (_e523.xyz / vec3(_e522));
            hit_2[0u] = _e526.x;
            hit_2[1u] = _e526.y;
            hit_2[2u] = _e526.z;
            let _e533 = hit_2;
            let _e535 = (*p_6);
            let _e537 = plane;
            let _e539 = clearance;
            if (dot((_e533.xyz - _e535), _e537) <= _e539) {
                continue;
            }
            let _e541 = (*p_6);
            let _e542 = plane;
            let _e544 = (*l_2);
            let _e545 = t_2;
            let _e548 = reach_2;
            q_3 = (_e541 + (((_e542 * 0.02f) + (_e544 * _e545)) * _e548));
            let _e552 = unnamed.camera;
            let _e554 = q_3;
            let _e557 = unnamed.camera;
            let _e559 = hit_2;
            gap_2 = (distance(_e552.xyz, _e554) - distance(_e557.xyz, _e559.xyz));
            let _e563 = gap_2;
            let _e564 = reach_2;
            let _e567 = gap_2;
            let _e568 = reach_2;
            if ((_e563 > (0.01f * _e564)) && (_e567 < _e568)) {
                let _e571 = k_2;
                let _e575 = weight_1;
                return mix(1f, (f32((_e571 - 1i)) / 8f), _e575);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e577 = k_2;
            k_2 = (_e577 + 1i);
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

    let _e339 = (*i_5);
    let _e342 = unnamed_1.cascadeTexels[_e339];
    texel_2 = _e342;
    let _e345 = unnamed_1.cascadeView[3u];
    count_2 = _e345;
    let _e346 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e346).y);
    let _e352 = unnamed_1.cascadeSettings[1u];
    let _e353 = texel_2;
    let _e354 = size_6;
    let _e357 = size_6;
    radius = max((_e352 / (_e353 * _e354)), (1.5f / _e357));
    let _e360 = (*i_5);
    let _e363 = unnamed_1.cascadeMatrices[_e360];
    m = _e363;
    let _e364 = m;
    let _e365 = (*p_7);
    let _e366 = (*n_11);
    let _e367 = texel_2;
    let _e370 = (_e365 + (_e366 * (1.4f * _e367)));
    c_8 = (_e364 * vec4<f32>(_e370.x, _e370.y, _e370.z, 1f));
    let _e376 = m;
    let _e377 = (*dpdx_1);
    ex = (_e376 * vec4<f32>(_e377.x, _e377.y, _e377.z, 0f)).xyz;
    let _e384 = m;
    let _e385 = (*dpdy_1);
    ey = (_e384 * vec4<f32>(_e385.x, _e385.y, _e385.z, 0f)).xyz;
    let _e392 = ex;
    ux = (_e392.xy * 0.5f);
    let _e395 = ey;
    uy = (_e395.xy * 0.5f);
    let _e398 = c_8;
    uv_7 = ((_e398.xy * 0.5f) + vec2(0.5f));
    let _e404 = uv_7[1u];
    uv_7[1u] = (1f - _e404);
    let _e408 = ux[1u];
    ux[1u] = -(_e408);
    let _e412 = uy[1u];
    uy[1u] = -(_e412);
    let _e416 = ux[0u];
    let _e418 = uy[1u];
    let _e421 = ux[1u];
    let _e423 = uy[0u];
    det = ((_e416 * _e418) - (_e421 * _e423));
    let _e426 = det;
    if (abs(_e426) > 0.00000000000001f) {
        let _e430 = ex[2u];
        let _e432 = uy[1u];
        let _e435 = ey[2u];
        let _e437 = ux[1u];
        let _e441 = ey[2u];
        let _e443 = ux[0u];
        let _e446 = ex[2u];
        let _e448 = uy[0u];
        let _e452 = det;
        local_14 = (vec2<f32>(((_e430 * _e432) - (_e435 * _e437)), ((_e441 * _e443) - (_e446 * _e448))) / vec2(_e452));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e455 = local_14;
    slope = _e455;
    let _e456 = radius;
    let _e458 = texel_2;
    let _e460 = size_6;
    let _e462 = (*i_5);
    let _e465 = unnamed_1.cascadeDepths[_e462];
    limit_2 = ((((4f * _e456) * _e458) * _e460) / _e465);
    let _e468 = c_8[2u];
    let _e469 = texel_2;
    let _e471 = (*i_5);
    let _e474 = unnamed_1.cascadeDepths[_e471];
    let _e477 = slope;
    let _e479 = size_6;
    let _e481 = limit_2;
    z_1 = ((_e468 - ((0.6f * _e469) / _e474)) - min((length(_e477) / _e479), _e481));
    let _e484 = size_6;
    lo_4 = vec2((0.5f / _e484));
    let _e487 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e487);
    v_7 = 0f;
    let _e489 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e489);
    let _e491 = uv_7;
    let _e492 = offset_1;
    let _e494 = lo_4;
    let _e495 = hi_4;
    q_4 = clamp((_e491 + _e492), _e494, _e495);
    let _e497 = z_1;
    let _e498 = slope;
    let _e499 = offset_1;
    let _e501 = limit_2;
    let _e503 = limit_2;
    plane_1 = (_e497 + clamp(dot(_e498, _e499), -(_e501), _e503));
    let _e506 = plane_1;
    let _e507 = (*i_5);
    let _e510 = q_4[0u];
    let _e512 = count_2;
    let _e515 = q_4[1u];
    let _e517 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e507) + _e510) / _e512), _e515), 0f);
    let _e520 = v_7;
    v_7 = (_e520 + step(_e506, _e517.x));
    let _e522 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e522);
    let _e524 = uv_7;
    let _e525 = offset_2;
    let _e527 = lo_4;
    let _e528 = hi_4;
    q_5 = clamp((_e524 + _e525), _e527, _e528);
    let _e530 = z_1;
    let _e531 = slope;
    let _e532 = offset_2;
    let _e534 = limit_2;
    let _e536 = limit_2;
    plane_2 = (_e530 + clamp(dot(_e531, _e532), -(_e534), _e536));
    let _e539 = plane_2;
    let _e540 = (*i_5);
    let _e543 = q_5[0u];
    let _e545 = count_2;
    let _e548 = q_5[1u];
    let _e550 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e540) + _e543) / _e545), _e548), 0f);
    let _e553 = v_7;
    v_7 = (_e553 + step(_e539, _e550.x));
    let _e555 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e555);
    let _e557 = uv_7;
    let _e558 = offset_3;
    let _e560 = lo_4;
    let _e561 = hi_4;
    q_6 = clamp((_e557 + _e558), _e560, _e561);
    let _e563 = z_1;
    let _e564 = slope;
    let _e565 = offset_3;
    let _e567 = limit_2;
    let _e569 = limit_2;
    plane_3 = (_e563 + clamp(dot(_e564, _e565), -(_e567), _e569));
    let _e572 = plane_3;
    let _e573 = (*i_5);
    let _e576 = q_6[0u];
    let _e578 = count_2;
    let _e581 = q_6[1u];
    let _e583 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e573) + _e576) / _e578), _e581), 0f);
    let _e586 = v_7;
    v_7 = (_e586 + step(_e572, _e583.x));
    let _e588 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e588);
    let _e590 = uv_7;
    let _e591 = offset_4;
    let _e593 = lo_4;
    let _e594 = hi_4;
    q_7 = clamp((_e590 + _e591), _e593, _e594);
    let _e596 = z_1;
    let _e597 = slope;
    let _e598 = offset_4;
    let _e600 = limit_2;
    let _e602 = limit_2;
    plane_4 = (_e596 + clamp(dot(_e597, _e598), -(_e600), _e602));
    let _e605 = plane_4;
    let _e606 = (*i_5);
    let _e609 = q_7[0u];
    let _e611 = count_2;
    let _e614 = q_7[1u];
    let _e616 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e606) + _e609) / _e611), _e614), 0f);
    let _e619 = v_7;
    v_7 = (_e619 + step(_e605, _e616.x));
    let _e621 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e621);
    let _e623 = uv_7;
    let _e624 = offset_5;
    let _e626 = lo_4;
    let _e627 = hi_4;
    q_8 = clamp((_e623 + _e624), _e626, _e627);
    let _e629 = z_1;
    let _e630 = slope;
    let _e631 = offset_5;
    let _e633 = limit_2;
    let _e635 = limit_2;
    plane_5 = (_e629 + clamp(dot(_e630, _e631), -(_e633), _e635));
    let _e638 = plane_5;
    let _e639 = (*i_5);
    let _e642 = q_8[0u];
    let _e644 = count_2;
    let _e647 = q_8[1u];
    let _e649 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e639) + _e642) / _e644), _e647), 0f);
    let _e652 = v_7;
    v_7 = (_e652 + step(_e638, _e649.x));
    let _e654 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e654);
    let _e656 = uv_7;
    let _e657 = offset_6;
    let _e659 = lo_4;
    let _e660 = hi_4;
    q_9 = clamp((_e656 + _e657), _e659, _e660);
    let _e662 = z_1;
    let _e663 = slope;
    let _e664 = offset_6;
    let _e666 = limit_2;
    let _e668 = limit_2;
    plane_6 = (_e662 + clamp(dot(_e663, _e664), -(_e666), _e668));
    let _e671 = plane_6;
    let _e672 = (*i_5);
    let _e675 = q_9[0u];
    let _e677 = count_2;
    let _e680 = q_9[1u];
    let _e682 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e672) + _e675) / _e677), _e680), 0f);
    let _e685 = v_7;
    v_7 = (_e685 + step(_e671, _e682.x));
    let _e687 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e687);
    let _e689 = uv_7;
    let _e690 = offset_7;
    let _e692 = lo_4;
    let _e693 = hi_4;
    q_10 = clamp((_e689 + _e690), _e692, _e693);
    let _e695 = z_1;
    let _e696 = slope;
    let _e697 = offset_7;
    let _e699 = limit_2;
    let _e701 = limit_2;
    plane_7 = (_e695 + clamp(dot(_e696, _e697), -(_e699), _e701));
    let _e704 = plane_7;
    let _e705 = (*i_5);
    let _e708 = q_10[0u];
    let _e710 = count_2;
    let _e713 = q_10[1u];
    let _e715 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e705) + _e708) / _e710), _e713), 0f);
    let _e718 = v_7;
    v_7 = (_e718 + step(_e704, _e715.x));
    let _e720 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e720);
    let _e722 = uv_7;
    let _e723 = offset_8;
    let _e725 = lo_4;
    let _e726 = hi_4;
    q_11 = clamp((_e722 + _e723), _e725, _e726);
    let _e728 = z_1;
    let _e729 = slope;
    let _e730 = offset_8;
    let _e732 = limit_2;
    let _e734 = limit_2;
    plane_8 = (_e728 + clamp(dot(_e729, _e730), -(_e732), _e734));
    let _e737 = plane_8;
    let _e738 = (*i_5);
    let _e741 = q_11[0u];
    let _e743 = count_2;
    let _e746 = q_11[1u];
    let _e748 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e738) + _e741) / _e743), _e746), 0f);
    let _e751 = v_7;
    v_7 = (_e751 + step(_e737, _e748.x));
    let _e753 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e753);
    let _e755 = uv_7;
    let _e756 = offset_9;
    let _e758 = lo_4;
    let _e759 = hi_4;
    q_12 = clamp((_e755 + _e756), _e758, _e759);
    let _e761 = z_1;
    let _e762 = slope;
    let _e763 = offset_9;
    let _e765 = limit_2;
    let _e767 = limit_2;
    plane_9 = (_e761 + clamp(dot(_e762, _e763), -(_e765), _e767));
    let _e770 = plane_9;
    let _e771 = (*i_5);
    let _e774 = q_12[0u];
    let _e776 = count_2;
    let _e779 = q_12[1u];
    let _e781 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e771) + _e774) / _e776), _e779), 0f);
    let _e784 = v_7;
    v_7 = (_e784 + step(_e770, _e781.x));
    let _e786 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e786);
    let _e788 = uv_7;
    let _e789 = offset_10;
    let _e791 = lo_4;
    let _e792 = hi_4;
    q_13 = clamp((_e788 + _e789), _e791, _e792);
    let _e794 = z_1;
    let _e795 = slope;
    let _e796 = offset_10;
    let _e798 = limit_2;
    let _e800 = limit_2;
    plane_10 = (_e794 + clamp(dot(_e795, _e796), -(_e798), _e800));
    let _e803 = plane_10;
    let _e804 = (*i_5);
    let _e807 = q_13[0u];
    let _e809 = count_2;
    let _e812 = q_13[1u];
    let _e814 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e804) + _e807) / _e809), _e812), 0f);
    let _e817 = v_7;
    v_7 = (_e817 + step(_e803, _e814.x));
    let _e819 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e819);
    let _e821 = uv_7;
    let _e822 = offset_11;
    let _e824 = lo_4;
    let _e825 = hi_4;
    q_14 = clamp((_e821 + _e822), _e824, _e825);
    let _e827 = z_1;
    let _e828 = slope;
    let _e829 = offset_11;
    let _e831 = limit_2;
    let _e833 = limit_2;
    plane_11 = (_e827 + clamp(dot(_e828, _e829), -(_e831), _e833));
    let _e836 = plane_11;
    let _e837 = (*i_5);
    let _e840 = q_14[0u];
    let _e842 = count_2;
    let _e845 = q_14[1u];
    let _e847 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e837) + _e840) / _e842), _e845), 0f);
    let _e850 = v_7;
    v_7 = (_e850 + step(_e836, _e847.x));
    let _e852 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e852);
    let _e854 = uv_7;
    let _e855 = offset_12;
    let _e857 = lo_4;
    let _e858 = hi_4;
    q_15 = clamp((_e854 + _e855), _e857, _e858);
    let _e860 = z_1;
    let _e861 = slope;
    let _e862 = offset_12;
    let _e864 = limit_2;
    let _e866 = limit_2;
    plane_12 = (_e860 + clamp(dot(_e861, _e862), -(_e864), _e866));
    let _e869 = plane_12;
    let _e870 = (*i_5);
    let _e873 = q_15[0u];
    let _e875 = count_2;
    let _e878 = q_15[1u];
    let _e880 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e870) + _e873) / _e875), _e878), 0f);
    let _e883 = v_7;
    v_7 = (_e883 + step(_e869, _e880.x));
    let _e885 = v_7;
    return (_e885 / 12f);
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

    let _e303 = (*p_8);
    let _e305 = unnamed.camera;
    let _e309 = unnamed_1.cascadeView;
    depth = dot((_e303 - _e305.xyz), _e309.xyz);
    let _e314 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e314);
    let _e318 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e318;
    i_6 = 0i;
    loop {
        let _e319 = i_6;
        if (_e319 < 4i) {
            let _e321 = i_6;
            let _e322 = count_3;
            if (_e321 >= _e322) {
                break;
            }
            let _e324 = i_6;
            let _e327 = unnamed_1.cascadeSplits[_e324];
            split = _e327;
            let _e328 = depth;
            let _e329 = split;
            if (_e328 <= _e329) {
                let _e331 = i_6;
                param_91 = _e331;
                let _e332 = (*p_8);
                param_92 = _e332;
                let _e333 = (*n_12);
                param_93 = _e333;
                let _e334 = (*dpdx_2);
                param_94 = _e334;
                let _e335 = (*dpdy_2);
                param_95 = _e335;
                let _e336 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_91), (&param_92), (&param_93), (&param_94), (&param_95));
                v_8 = _e336;
                let _e337 = split;
                let _e338 = previous_1;
                let _e342 = unnamed_1.cascadeSettings[0u];
                band = ((_e337 - _e338) * _e342);
                let _e344 = band;
                if (_e344 > 0f) {
                    let _e346 = split;
                    let _e347 = band;
                    let _e349 = split;
                    let _e350 = depth;
                    local_15 = smoothstep((_e346 - _e347), _e349, _e350);
                } else {
                    local_15 = 0f;
                }
                let _e352 = local_15;
                f_5 = _e352;
                let _e353 = f_5;
                if (_e353 > 0f) {
                    let _e355 = v_8;
                    let _e356 = i_6;
                    let _e358 = count_3;
                    if ((_e356 + 1i) < _e358) {
                        let _e360 = i_6;
                        param_96 = (_e360 + 1i);
                        let _e362 = (*p_8);
                        param_97 = _e362;
                        let _e363 = (*n_12);
                        param_98 = _e363;
                        let _e364 = (*dpdx_2);
                        param_99 = _e364;
                        let _e365 = (*dpdy_2);
                        param_100 = _e365;
                        let _e366 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100));
                        local_16 = _e366;
                    } else {
                        local_16 = 1f;
                    }
                    let _e367 = local_16;
                    let _e368 = f_5;
                    v_8 = mix(_e355, _e367, _e368);
                }
                let _e370 = v_8;
                return _e370;
            }
            let _e371 = split;
            previous_1 = _e371;
            continue;
        } else {
            break;
        }
        continuing {
            let _e372 = i_6;
            i_6 = (_e372 + 1i);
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
    var phi_508_: bool;
    var phi_515_: bool;

    let _e287 = (*p_9);
    let _e289 = (*p_9);
    edge_2 = min(_e287.xy, (vec2(1f) - _e289.xy));
    let _e295 = edge_2[0u];
    let _e297 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e295, _e297));
    let _e300 = fade;
    let _e301 = (_e300 == 0f);
    phi_508_ = _e301;
    if !(_e301) {
        let _e304 = (*p_9)[2u];
        phi_508_ = (_e304 < 0f);
    }
    let _e307 = phi_508_;
    phi_515_ = _e307;
    if !(_e307) {
        let _e310 = (*p_9)[2u];
        phi_515_ = (_e310 > 1f);
    }
    let _e313 = phi_515_;
    if _e313 {
        return 1f;
    }
    let _e314 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e314)));
    let _e320 = (*p_9)[2u];
    z_2 = (_e320 - 0.00024f);
    let _e322 = z_2;
    let _e323 = (*p_9);
    let _e325 = textureSample(shadowMapTexture, shadowMapSampler, _e323.xy);
    v_9 = step(_e322, _e325.x);
    let _e328 = d_8;
    a_3 = (_e328 * vec2<f32>(0.53f, 1.23f));
    let _e330 = d_8;
    b_1 = (_e330 * vec2<f32>(1.23f, -0.53f));
    let _e332 = z_2;
    let _e333 = (*p_9);
    let _e335 = a_3;
    let _e337 = textureSample(shadowMapTexture, shadowMapSampler, (_e333.xy + _e335));
    let _e340 = z_2;
    let _e341 = (*p_9);
    let _e343 = a_3;
    let _e345 = textureSample(shadowMapTexture, shadowMapSampler, (_e341.xy - _e343));
    let _e349 = v_9;
    v_9 = (_e349 + (step(_e332, _e337.x) + step(_e340, _e345.x)));
    let _e351 = z_2;
    let _e352 = (*p_9);
    let _e354 = b_1;
    let _e356 = textureSample(shadowMapTexture, shadowMapSampler, (_e352.xy + _e354));
    let _e359 = z_2;
    let _e360 = (*p_9);
    let _e362 = b_1;
    let _e364 = textureSample(shadowMapTexture, shadowMapSampler, (_e360.xy - _e362));
    let _e368 = v_9;
    v_9 = (_e368 + (step(_e351, _e356.x) + step(_e359, _e364.x)));
    let _e370 = v_9;
    let _e372 = fade;
    return mix(1f, (_e370 * 0.2f), _e372);
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e281 = (*p_10);
    a_4 = fract((_e281.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e285 = a_4;
    let _e286 = a_4;
    let _e291 = a_4;
    a_4 = (_e291 + vec3(dot(_e285, (_e286.yzx + vec3(33.33f)))));
    let _e295 = a_4[0u];
    let _e297 = a_4[1u];
    let _e300 = a_4[2u];
    return fract(((_e295 + _e297) * _e300));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_6: vec2<f32>;
    var param_101: vec2<f32>;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;
    var param_104: vec2<f32>;

    let _e286 = (*p_11);
    q_16 = floor(_e286);
    let _e288 = (*p_11);
    f_6 = fract(_e288);
    let _e290 = f_6;
    let _e291 = f_6;
    let _e293 = f_6;
    f_6 = ((_e290 * _e291) * (vec2(3f) - (_e293 * 2f)));
    let _e298 = q_16;
    param_101 = _e298;
    let _e299 = hash21_u0028_vf2_u003b((&param_101));
    let _e300 = q_16;
    param_102 = (_e300 + vec2<f32>(1f, 0f));
    let _e302 = hash21_u0028_vf2_u003b((&param_102));
    let _e304 = f_6[0u];
    let _e306 = q_16;
    param_103 = (_e306 + vec2<f32>(0f, 1f));
    let _e308 = hash21_u0028_vf2_u003b((&param_103));
    let _e309 = q_16;
    param_104 = (_e309 + vec2<f32>(1f, 1f));
    let _e311 = hash21_u0028_vf2_u003b((&param_104));
    let _e313 = f_6[0u];
    let _e316 = f_6[1u];
    return mix(mix(_e299, _e302, _e304), mix(_e308, _e311, _e313), _e316);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_13: f32;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;

    let _e288 = (*xz);
    let _e289 = (*motion);
    let _e291 = (*time);
    let _e295 = (*motion)[2u];
    p_12 = ((_e288 - (_e289.xy * _e291)) / vec2(_e295));
    let _e298 = p_12;
    param_105 = _e298;
    let _e299 = noise2_u0028_vf2_u003b((&param_105));
    let _e301 = p_12;
    param_106 = ((_e301 * 2.03f) + vec2(7.1f));
    let _e305 = noise2_u0028_vf2_u003b((&param_106));
    let _e308 = p_12;
    param_107 = ((_e308 * 4.11f) + vec2(2.3f));
    let _e312 = noise2_u0028_vf2_u003b((&param_107));
    n_13 = (((0.5f * _e299) + (0.3f * _e305)) + (0.2f * _e312));
    let _e316 = (*layer_4)[2u];
    let _e320 = (*layer_4)[2u];
    let _e323 = n_13;
    return smoothstep(((1f - _e316) - 0.12f), ((1f - _e320) + 0.12f), _e323);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_108: vec2<f32>;
    var param_109: f32;
    var param_110: vec4<f32>;
    var param_111: vec4<f32>;
    var phi_1928_: bool;
    var phi_1935_: bool;
    var phi_1942_: bool;

    phi_1928_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e292 = (*layer_5)[1u];
        phi_1928_ = (_e292 <= 0f);
    }
    let _e295 = phi_1928_;
    phi_1935_ = _e295;
    if !(_e295) {
        let _e298 = (*motion_1)[3u];
        phi_1935_ = (_e298 <= 0f);
    }
    let _e301 = phi_1935_;
    phi_1942_ = _e301;
    if !(_e301) {
        let _e304 = (*l_3)[1u];
        phi_1942_ = (_e304 <= 0.01f);
    }
    let _e307 = phi_1942_;
    if _e307 {
        return 1f;
    }
    let _e309 = (*layer_5)[0u];
    let _e311 = (*layer_5)[1u];
    let _e315 = (*p_13)[1u];
    let _e318 = (*l_3)[1u];
    t_3 = (((_e309 + (0.5f * _e311)) - _e315) / _e318);
    let _e320 = t_3;
    if (_e320 <= 0f) {
        return 1f;
    }
    let _e322 = (*p_13);
    let _e324 = (*l_3);
    let _e326 = t_3;
    param_108 = (_e322.xz + (_e324.xz * _e326));
    let _e329 = (*time_1);
    param_109 = _e329;
    let _e330 = (*layer_5);
    param_110 = _e330;
    let _e331 = (*motion_1);
    param_111 = _e331;
    let _e332 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_108), (&param_109), (&param_110), (&param_111));
    let _e334 = (*layer_5)[3u];
    let _e337 = (*layer_5)[1u];
    let _e341 = (*l_3)[1u];
    depth_1 = ((((_e332 * _e334) * _e337) * 0.6f) / _e341);
    let _e343 = depth_1;
    let _e347 = (*motion_1)[3u];
    return mix(1f, exp(-(_e343)), _e347);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_14: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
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
    var param_120: vec3<f32>;
    var b_2: vec3<f32>;
    var local_17: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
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
    var phi_2048_: bool;

    let _e312 = unnamed.sun;
    param_112 = _e312.xyz;
    param_113 = vec3<f32>(0f, 0f, 0f);
    let _e314 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_112), (&param_113));
    l_4 = _e314;
    let _e315 = world_1;
    param_114 = _e315;
    let _e316 = l_4;
    param_115 = _e316;
    let _e319 = unnamed.camera[3u];
    param_116 = _e319;
    let _e321 = unnamed_1.cloudLayer;
    param_117 = _e321;
    let _e323 = unnamed_1.cloudMotion;
    param_118 = _e323;
    let _e324 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
    clouds = _e324;
    phi_2048_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e328 = unnamed_1.cascadeView[3u];
        phi_2048_ = (_e328 < 0.5f);
    }
    let _e331 = phi_2048_;
    if _e331 {
        let _e332 = (*through);
        if (_e332 > 0f) {
            let _e334 = shadowCoord_1;
            let _e336 = unnamed.drawLightProjection;
            let _e337 = l_4;
            let _e338 = (*through);
            let _e339 = (_e337 * _e338);
            param_119 = (_e334 + ((_e336 * vec4<f32>(_e339.x, _e339.y, _e339.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e348 = visibility_u0028_vf3_u003b((&param_119));
            let _e349 = clouds;
            return (_e348 * _e349);
        }
        let _e351 = shadowCoord_1;
        param_120 = _e351;
        let _e352 = visibility_u0028_vf3_u003b((&param_120));
        let _e353 = clouds;
        return (_e352 * _e353);
    }
    let _e355 = (*n_14);
    let _e356 = l_4;
    if (dot(_e355, _e356) < 0f) {
        let _e359 = (*n_14);
        local_17 = -(_e359);
    } else {
        let _e361 = (*n_14);
        local_17 = _e361;
    }
    let _e362 = local_17;
    b_2 = _e362;
    let _e363 = (*through);
    if (_e363 > 0f) {
        let _e365 = world_1;
        let _e366 = l_4;
        let _e367 = (*through);
        param_121 = (_e365 + (_e366 * _e367));
        let _e370 = b_2;
        param_122 = _e370;
        let _e371 = (*dpdx_3);
        param_123 = _e371;
        let _e372 = (*dpdy_3);
        param_124 = _e372;
        let _e373 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_121), (&param_122), (&param_123), (&param_124));
        let _e374 = clouds;
        return (_e373 * _e374);
    }
    let _e376 = world_1;
    param_125 = _e376;
    let _e377 = b_2;
    param_126 = _e377;
    let _e378 = (*dpdx_3);
    param_127 = _e378;
    let _e379 = (*dpdy_3);
    param_128 = _e379;
    let _e380 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128));
    let _e381 = world_1;
    param_129 = _e381;
    let _e382 = b_2;
    param_130 = _e382;
    let _e383 = l_4;
    param_131 = _e383;
    let _e384 = (*dpdx_3);
    param_132 = _e384;
    let _e385 = (*dpdy_3);
    param_133 = _e385;
    let _e386 = (*depthSlope_1);
    param_134 = _e386;
    let _e387 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_129), (&param_130), (&param_131), (&param_132), (&param_133), (&param_134));
    let _e389 = clouds;
    return ((_e380 * _e387) * _e389);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_1: vec2<f32>;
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
        let _e295 = layer_6;
        if (_e295 < 2i) {
            let _e297 = (*xz_1);
            let _e299 = layer_6;
            let _e302 = layer_6;
            p_14 = ((_e297 * 3.1f) + vec2<f32>((f32(_e299) * 17.3f), (f32(_e302) * 7.9f)));
            let _e307 = p_14;
            cell_1 = floor(_e307);
            let _e309 = cell_1;
            let _e310 = layer_6;
            param_135 = (_e309 + vec2((f32(_e310) * 31f)));
            let _e315 = hash21_u0028_vf2_u003b((&param_135));
            seed = _e315;
            let _e316 = cell_1;
            let _e319 = seed;
            let _e320 = cell_1;
            param_136 = (_e320 + vec2(5.7f));
            let _e323 = hash21_u0028_vf2_u003b((&param_136));
            center_2 = ((_e316 + vec2(0.25f)) + (vec2<f32>(_e319, _e323) * 0.5f));
            let _e327 = (*time_2);
            let _e329 = seed;
            age = fract(((_e327 * 1.1f) + (_e329 * 7.3f)));
            let _e333 = p_14;
            let _e334 = center_2;
            d_9 = (_e333 - _e334);
            let _e336 = d_9;
            r_3 = length(_e336);
            let _e338 = r_3;
            let _e339 = age;
            ring = (_e338 - (_e339 * 0.45f));
            let _e342 = ring;
            let _e345 = ring;
            let _e347 = ring;
            let _e352 = age;
            wave = ((sin((_e342 * 42f)) * exp(((-(_e345) * _e347) * 160f))) * (1f - _e352));
            let _e355 = r_3;
            if (_e355 > 0.0001f) {
                let _e357 = d_9;
                let _e358 = r_3;
                let _e361 = wave;
                local_18 = ((_e357 / vec2(_e358)) * _e361);
            } else {
                local_18 = vec2<f32>(0f, 0f);
            }
            let _e363 = local_18;
            let _e364 = slope_1;
            slope_1 = (_e364 + _e363);
            continue;
        } else {
            break;
        }
        continuing {
            let _e366 = layer_6;
            layer_6 = (_e366 + 1i);
        }
    }
    let _e368 = slope_1;
    return (_e368 * 0.5f);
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

    let _e312 = world_1;
    param_137 = _e312;
    let _e313 = shelterCover_u0028_vf3_u003b((&param_137));
    boxes = _e313;
    let _e314 = boxes;
    let _e315 = world_1;
    param_138 = _e315;
    let _e316 = (*geometric);
    param_139 = _e316;
    param_140 = 0i;
    let _e317 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_138), (&param_139), (&param_140));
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
        param_141 = _e348;
        let _e349 = (*geometric);
        param_142 = _e349;
        param_143 = 1i;
        let _e350 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_141), (&param_142), (&param_143));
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
    param_144 = _e379;
    let _e380 = noise2_u0028_vf2_u003b((&param_144));
    let _e382 = xz_2;
    param_145 = ((_e382 * 2.7f) + vec2(3.1f));
    let _e386 = noise2_u0028_vf2_u003b((&param_145));
    let _e389 = xz_2;
    param_146 = ((_e389 * 7.3f) + vec2(1.7f));
    let _e393 = noise2_u0028_vf2_u003b((&param_146));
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
            param_147 = _e459.xz;
            let _e463 = unnamed.camera[3u];
            param_148 = _e463;
            let _e464 = ripples_u0028_vf2_u003b_f1_u003b((&param_147), (&param_148));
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
        let _e484 = snow;
        let _e487 = snow;
        let _e490 = pattern;
        let _e493 = world_1;
        param_149 = (_e493.xz * 9.1f);
        let _e496 = noise2_u0028_vf2_u003b((&param_149));
        lying = (smoothstep(0.35f, 0.8f, _e482) * smoothstep(((1f - _e484) - 0.1f), ((1f - _e487) + 0.1f), ((1f - (0.5f * _e490)) - (0.5f * _e496))));
        let _e501 = lying;
        snowCover = _e501;
        let _e502 = (*base_4);
        let _e503 = lying;
        (*base_4) = mix(_e502, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e503));
        let _e506 = (*metallic_3);
        let _e507 = lying;
        (*metallic_3) = mix(_e506, 0f, _e507);
        let _e509 = (*roughness_6);
        let _e510 = lying;
        (*roughness_6) = mix(_e509, 0.7f, _e510);
        let _e512 = (*ao_2);
        let _e513 = lying;
        (*ao_2) = mix(_e512, 1f, _e513);
        let _e515 = (*n_15);
        let _e516 = (*geometric);
        let _e517 = lying;
        (*n_15) = normalize(mix(_e515, _e516, vec3(_e517)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e279 = gl_FrontFacing_1;
    let _e281 = mapRegion_1[3u];
    return (_e279 == ((i32(_e281) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_20: vec2<f32>;

    let _e282 = mapRegion_1[1u];
    let _e284 = (*bit);
    if ((i32(_e282) & _e284) != 0i) {
        let _e287 = coord_1;
        local_20 = _e287.zw;
    } else {
        let _e289 = coord_1;
        local_20 = _e289.xy;
    }
    let _e291 = local_20;
    return _e291;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e281 = mapRegion_1[0u];
    let _e283 = (*bit_1);
    return ((i32(_e281) & _e283) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_150: i32;
    var param_151: i32;
    var flags: i32;
    var mode: i32;
    var phi_381_: bool;
    var phi_395_: bool;

    let _e285 = unnamed.baseFactor;
    let _e286 = albedo_1;
    base_5 = (_e285 * _e286);
    param_150 = 1i;
    let _e288 = hasMap_u0028_i1_u003b((&param_150));
    if _e288 {
        param_151 = 1i;
        let _e289 = mapUV_u0028_i1_u003b((&param_151));
        let _e290 = textureSample(baseMapTexture, baseMapSampler, _e289);
        let _e291 = base_5;
        base_5 = (_e291 * _e290);
    }
    let _e294 = mapRegion_1[3u];
    flags = i32(_e294);
    let _e296 = flags;
    mode = (_e296 & 3i);
    let _e298 = flags;
    let _e300 = ((_e298 & 4i) == 0i);
    phi_381_ = _e300;
    if _e300 {
        let _e301 = backFace_u0028_();
        phi_381_ = _e301;
    }
    let _e303 = phi_381_;
    if _e303 {
        discard;
    }
    let _e304 = mode;
    let _e305 = (_e304 == 1i);
    phi_395_ = _e305;
    if _e305 {
        let _e307 = base_5[3u];
        let _e309 = mapRegion_1[2u];
        phi_395_ = (_e307 < _e309);
    }
    let _e312 = phi_395_;
    if _e312 {
        discard;
    }
    let _e313 = mode;
    if (_e313 != 2i) {
        base_5[3u] = 1f;
    }
    let _e316 = base_5;
    return _e316;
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

    let _e296 = world_1;
    let _e297 = dpdx(_e296);
    dx = _e297;
    let _e298 = world_1;
    let _e299 = dpdy(_e298);
    dy = _e299;
    param_152 = 2i;
    let _e300 = mapUV_u0028_i1_u003b((&param_152));
    normalUV = _e300;
    let _e301 = normalUV;
    let _e302 = dpdx(_e301);
    uvX = _e302;
    let _e303 = normalUV;
    let _e304 = dpdy(_e303);
    uvY = _e304;
    let _e306 = uvX[0u];
    let _e308 = uvY[1u];
    let _e311 = uvX[1u];
    let _e313 = uvY[0u];
    det_1 = ((_e306 * _e308) - (_e311 * _e313));
    let _e316 = det_1;
    let _e317 = det_1;
    let _e319 = uvX;
    let _e320 = uvX;
    let _e323 = uvY;
    let _e324 = uvY;
    if ((_e316 * _e317) <= ((0.0000000001f * dot(_e319, _e320)) * dot(_e323, _e324))) {
        let _e328 = (*n_16);
        return _e328;
    }
    let _e329 = dx;
    let _e331 = uvY[1u];
    let _e333 = dy;
    let _e335 = uvX[1u];
    let _e338 = det_1;
    du = (((_e329 * _e331) - (_e333 * _e335)) * sign(_e338));
    let _e341 = dy;
    let _e343 = uvX[0u];
    let _e345 = dx;
    let _e347 = uvY[0u];
    let _e350 = det_1;
    dv = (((_e341 * _e343) - (_e345 * _e347)) * sign(_e350));
    let _e353 = du;
    let _e354 = (*n_16);
    let _e355 = (*n_16);
    let _e356 = du;
    tangent = (_e353 - (_e354 * dot(_e355, _e356)));
    let _e360 = tangent;
    let _e361 = tangent;
    let _e363 = du;
    let _e364 = du;
    if (dot(_e360, _e361) <= (0.0000000001f * dot(_e363, _e364))) {
        let _e368 = (*n_16);
        return _e368;
    }
    let _e369 = tangent;
    tangent = normalize(_e369);
    let _e371 = (*n_16);
    let _e372 = tangent;
    bitangent = cross(_e371, _e372);
    let _e374 = bitangent;
    let _e375 = dv;
    handedness = dot(_e374, _e375);
    let _e377 = handedness;
    let _e378 = handedness;
    let _e380 = dv;
    let _e381 = dv;
    if ((_e377 * _e378) <= (0.0000000001f * dot(_e380, _e381))) {
        let _e385 = (*n_16);
        return _e385;
    }
    let _e386 = (*sampleRGB);
    local_21 = ((_e386 * 2f) - vec3(1f));
    let _e392 = unnamed.emissionNormal[3u];
    let _e393 = local_21;
    let _e395 = (_e393.xy * _e392);
    local_21[0u] = _e395.x;
    local_21[1u] = _e395.y;
    let _e400 = tangent;
    let _e402 = local_21[0u];
    let _e404 = bitangent;
    let _e405 = handedness;
    let _e409 = local_21[1u];
    let _e412 = (*n_16);
    let _e414 = local_21[2u];
    param_153 = (((_e400 * _e402) + ((_e404 * sign(_e405)) * _e409)) + (_e412 * _e414));
    let _e417 = (*n_16);
    param_154 = _e417;
    let _e418 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
    return _e418;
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
    var thin: vec3<f32>;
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
    var translucent: bool;
    var farBase: vec3<f32>;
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
    var local_23: f32;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec2<f32>;
    var param_185: f32;
    var param_186: vec3<f32>;
    var param_187: f32;
    var param_188: f32;
    var param_189: f32;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_2: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_24: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_193: i32;
    var entry_1: vec2<f32>;
    var local_25: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_194: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_195: i32;
    var intensity_1: vec4<f32>;
    var param_196: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_197: i32;
    var settings_1: vec4<f32>;
    var param_198: i32;
    var angle: f32;
    var param_199: i32;
    var param_200: bool;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: f32;
    var param_204: f32;
    var reflected: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: f32;
    var param_208: f32;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: f32;
    var param_214: f32;
    var param_215: f32;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: f32;
    var param_222: f32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: f32;
    var param_228: f32;
    var param_229: vec3<f32>;
    var view_1: i32;
    var param_230: i32;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: f32;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: f32;
    var radiance: vec3<f32>;
    var param_238: vec3<f32>;
    var fresnelLoss: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: f32;
    var param_242: vec3<f32>;
    var phi_5950_: bool;
    var phi_6060_: bool;
    var phi_6068_: bool;
    var phi_6076_: bool;
    var phi_6091_: bool;

    let _e433 = unnamed.emissionNormal;
    emission = _e433.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e435 = surfaceNormal_1;
    param_155 = _e435;
    param_156 = vec3<f32>(0f, 1f, 0f);
    let _e436 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
    n_17 = _e436;
    let _e437 = world_1;
    let _e438 = dpdx(_e437);
    dpdx_4 = _e438;
    let _e439 = world_1;
    let _e440 = dpdy(_e439);
    dpdy_4 = _e440;
    let _e442 = gl_FragCoord_1[2u];
    let _e443 = dpdx(_e442);
    let _e445 = gl_FragCoord_1[2u];
    let _e446 = dpdy(_e445);
    depthSlope_2 = vec2<f32>(_e443, _e446);
    param_157 = 2i;
    let _e448 = hasMap_u0028_i1_u003b((&param_157));
    if _e448 {
        param_158 = 2i;
        let _e449 = mapUV_u0028_i1_u003b((&param_158));
        let _e450 = textureSample(normalMapTexture, normalMapSampler, _e449);
        encoded = _e450.xyz;
        let _e453 = mapRegion_1[3u];
        if ((i32(_e453) & 16i) != 0i) {
            let _e457 = encoded;
            xy = ((_e457.xy * 2f) - vec2(1f));
            let _e462 = xy;
            let _e463 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e462, _e463))))));
        }
        let _e471 = n_17;
        param_159 = _e471;
        let _e472 = encoded;
        param_160 = _e472;
        let _e473 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
        n_17 = _e473;
    }
    param_161 = 4i;
    let _e474 = hasMap_u0028_i1_u003b((&param_161));
    if _e474 {
        param_162 = 4i;
        let _e475 = mapUV_u0028_i1_u003b((&param_162));
        let _e476 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e475);
        let _e477 = _e476.yz;
        orm[1u] = _e477.x;
        orm[2u] = _e477.y;
    }
    param_163 = 8i;
    let _e482 = hasMap_u0028_i1_u003b((&param_163));
    if _e482 {
        param_164 = 8i;
        let _e483 = mapUV_u0028_i1_u003b((&param_164));
        let _e484 = textureSample(occlusionMapTexture, occlusionMapSampler, _e483);
        orm[0u] = _e484.x;
    }
    param_165 = 16i;
    let _e487 = hasMap_u0028_i1_u003b((&param_165));
    if _e487 {
        param_166 = 16i;
        let _e488 = mapUV_u0028_i1_u003b((&param_166));
        let _e489 = textureSample(emissiveMapTexture, emissiveMapSampler, _e488);
        let _e491 = emission;
        emission = (_e491 * _e489.xyz);
    }
    let _e493 = mappedBase_u0028_();
    base_6 = _e493;
    let _e494 = backFace_u0028_();
    if _e494 {
        let _e495 = n_17;
        n_17 = -(_e495);
    }
    let _e498 = metalRoughOcclusion[0u];
    let _e500 = orm[2u];
    metallic_4 = clamp((_e498 * _e500), 0f, 1f);
    let _e504 = metalRoughOcclusion[1u];
    let _e506 = orm[1u];
    roughness_7 = clamp((_e504 * _e506), 0.045f, 1f);
    let _e510 = orm[0u];
    let _e512 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e510, _e512);
    let _e515 = unnamed.drawThin;
    thin = _e515.xyz;
    let _e520 = unnamed_1.weatherData[1i][3u];
    let _e521 = (_e520 > 0f);
    phi_5950_ = _e521;
    if !(_e521) {
        let _e525 = unnamed_1.weatherData[0i];
        let _e528 = unnamed_1.weatherData[0i];
        let _e533 = unnamed_1.weatherData[1i][0u];
        let _e538 = unnamed_1.weatherData[1i][1u];
        phi_5950_ = (((dot(_e525, _e528) + _e533) + _e538) > 0f);
    }
    let _e542 = phi_5950_;
    weather = _e542;
    if NO_WEATHER {
        weather = false;
    }
    let _e543 = weather;
    if _e543 {
        let _e544 = base_6;
        b_3 = _e544.xyz;
        let _e546 = surfaceNormal_1;
        param_167 = _e546;
        param_168 = vec3<f32>(0f, 1f, 0f);
        let _e547 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_167), (&param_168));
        let _e548 = b_3;
        param_169 = _e548;
        let _e549 = metallic_4;
        param_170 = _e549;
        let _e550 = roughness_7;
        param_171 = _e550;
        let _e551 = ao_3;
        param_172 = _e551;
        let _e552 = n_17;
        param_173 = _e552;
        param_174 = _e547;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174));
        let _e553 = param_169;
        b_3 = _e553;
        let _e554 = param_170;
        metallic_4 = _e554;
        let _e555 = param_171;
        roughness_7 = _e555;
        let _e556 = param_172;
        ao_3 = _e556;
        let _e557 = param_173;
        n_17 = _e557;
        let _e558 = b_3;
        base_6[0u] = _e558.x;
        base_6[1u] = _e558.y;
        base_6[2u] = _e558.z;
    }
    let _e568 = unnamed_1.localLights[2i][3u];
    if (_e568 > 0.5f) {
        let _e571 = metalRoughOcclusion[3u];
        let _e573 = metallic_4;
        local_22 = (clamp(_e571, 0f, 1f) * (1f - _e573));
    } else {
        local_22 = 0f;
    }
    let _e576 = local_22;
    transmittedFraction = _e576;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e577 = base_6;
    let _e579 = transmittedFraction;
    shadedBase = (_e577.xyz * (1f - _e579));
    let _e582 = metallic_4;
    let _e584 = snowCover;
    let _e587 = thin;
    thin = (_e587 * ((1f - _e582) * (1f - _e584)));
    let _e589 = thin;
    translucent = any((_e589 > vec3<f32>(0f, 0f, 0f)));
    let _e592 = shadedBase;
    let _e593 = thin;
    let _e598 = shadedBase;
    shadedBase = (_e598 / max(vec3<f32>(1f, 1f, 1f), (_e592 * (vec3(1f) + _e593))));
    let _e600 = shadedBase;
    let _e601 = thin;
    farBase = (_e600 * _e601);
    let _e604 = unnamed.camera;
    let _e606 = world_1;
    param_175 = (_e604.xyz - _e606);
    let _e608 = n_17;
    param_176 = _e608;
    let _e609 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    v_10 = _e609;
    let _e611 = unnamed.sun;
    param_177 = _e611.xyz;
    param_178 = vec3<f32>(0f, 0f, 0f);
    let _e613 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    l_5 = _e613;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6060_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e617 = unnamed_1.cascadeView[3u];
        phi_6060_ = (_e617 < 0.5f);
    }
    let _e620 = phi_6060_;
    phi_6068_ = _e620;
    if !(_e620) {
        let _e622 = n_17;
        let _e623 = l_5;
        phi_6068_ = (dot(_e622, _e623) > 0f);
    }
    let _e627 = phi_6068_;
    let _e628 = translucent;
    let _e629 = (_e627 || _e628);
    phi_6076_ = _e629;
    if !(_e629) {
        let _e631 = debugView_u0028_();
        phi_6076_ = (_e631 == 9i);
    }
    let _e634 = phi_6076_;
    if _e634 {
        let _e635 = surfaceNormal_1;
        param_179 = _e635;
        let _e636 = n_17;
        param_180 = _e636;
        let _e637 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
        let _e638 = translucent;
        phi_6091_ = _e638;
        if _e638 {
            let _e639 = n_17;
            let _e640 = l_5;
            phi_6091_ = (dot(_e639, _e640) < 0f);
        }
        let _e644 = phi_6091_;
        if _e644 {
            let _e647 = unnamed.drawThin[3u];
            local_23 = _e647;
        } else {
            local_23 = 0f;
        }
        param_181 = _e637;
        let _e648 = dpdx_4;
        param_182 = _e648;
        let _e649 = dpdy_4;
        param_183 = _e649;
        let _e650 = depthSlope_2;
        param_184 = _e650;
        let _e651 = local_23;
        param_185 = _e651;
        let _e652 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_181), (&param_182), (&param_183), (&param_184), (&param_185));
        shadow_1 = _e652;
        let _e653 = shadow_1;
        if (_e653 > 0f) {
            let _e655 = shadedBase;
            param_186 = _e655;
            let _e656 = metallic_4;
            param_187 = _e656;
            let _e657 = roughness_7;
            param_188 = _e657;
            param_189 = 1f;
            let _e658 = n_17;
            param_190 = _e658;
            let _e659 = v_10;
            param_191 = _e659;
            let _e660 = l_5;
            param_192 = _e660;
            let _e661 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191), (&param_192));
            direct_1 = _e661;
            let _e662 = translucent;
            if _e662 {
                let _e663 = farBase;
                let _e664 = n_17;
                let _e665 = l_5;
                let _e671 = direct_1;
                direct_1 = (_e671 + (_e663 * (0.96f * max(-(dot(_e664, _e665)), 0f))));
            }
            let _e675 = unnamed_1.skyLight[0i];
            let _e677 = shadow_1;
            let _e679 = direct_1;
            direct_1 = (_e679 * (_e675.xyz * _e677));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e684 = unnamed_1.localLights[0i][0u];
    clustered = (_e684 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e686 = clustered;
    if _e686 {
        let _e689 = unnamed_1.localLights[1i];
        grid_3 = _e689;
        let _e692 = unnamed_1.localLights[2i];
        slices = _e692;
        let _e693 = screenPosition;
        let _e696 = screenPosition[2u];
        ndc_6 = (_e693.xy / vec2(_e696));
        let _e699 = ndc_6;
        let _e703 = grid_3;
        let _e707 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e699 * 0.5f) + vec2(0.5f)) * _e703.xy)), vec2<f32>(0f, 0f), (_e707.xy - vec2(1f))));
        let _e713 = world_1;
        let _e715 = unnamed.camera;
        range_1 = length((_e713 - _e715.xyz));
        let _e719 = range_1;
        let _e721 = slices[0u];
        if (_e719 <= _e721) {
            local_24 = 0i;
        } else {
            let _e723 = range_1;
            let _e725 = slices[0u];
            let _e729 = slices[1u];
            local_24 = i32(floor((log((_e723 / _e725)) * _e729)));
        }
        let _e733 = local_24;
        slice = _e733;
        let _e734 = slice;
        let _e736 = grid_3[2u];
        if (_e734 < i32(_e736)) {
            let _e739 = slice;
            let _e741 = grid_3[1u];
            let _e745 = tile_2[1u];
            let _e748 = grid_3[0u];
            let _e752 = tile_2[0u];
            cluster = ((((_e739 * i32(_e741)) + _e745) * i32(_e748)) + _e752);
            let _e755 = grid_3[3u];
            let _e757 = cluster;
            param_193 = (i32(_e755) + (_e757 / 2i));
            let _e760 = lightTexel_u0028_i1_u003b((&param_193));
            ranges = _e760;
            let _e761 = cluster;
            if ((_e761 & 1i) == 0i) {
                let _e764 = ranges;
                local_25 = _e764.xy;
            } else {
                let _e766 = ranges;
                local_25 = _e766.zw;
            }
            let _e768 = local_25;
            entry_1 = _e768;
            let _e770 = entry_1[0u];
            first_2 = i32(_e770);
            let _e773 = entry_1[1u];
            count_4 = i32(_e773);
        }
    }
    k_3 = 0i;
    loop {
        let _e775 = k_3;
        let _e776 = count_4;
        if (_e775 < _e776) {
            let _e778 = first_2;
            let _e779 = k_3;
            item = (_e778 + _e779);
            let _e784 = unnamed_1.localLights[2i][2u];
            let _e786 = item;
            param_194 = (i32(_e784) + (_e786 / 4i));
            let _e789 = lightTexel_u0028_i1_u003b((&param_194));
            let _e790 = item;
            let _e791 = (_e790 & 3i);
            i_7 = i32(select(select(select(_e789[0i], _e789[1i], (1i == _e791)), _e789[2i], (2i == _e791)), _e789[3i], (3i == _e791)));
            let _e807 = i_7;
            offset_13 = (4i * _e807);
            let _e809 = offset_13;
            param_195 = _e809;
            let _e810 = lightTexel_u0028_i1_u003b((&param_195));
            source = _e810;
            let _e811 = offset_13;
            param_196 = (_e811 + 1i);
            let _e813 = lightTexel_u0028_i1_u003b((&param_196));
            intensity_1 = _e813;
            let _e814 = intensity_1;
            if !(any((_e814.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e819 = source;
            let _e821 = world_1;
            delta_1 = (_e819.xyz - _e821);
            let _e823 = delta_1;
            let _e824 = delta_1;
            d2_ = dot(_e823, _e824);
            let _e827 = source[3u];
            let _e829 = source[3u];
            r2_ = (_e827 * _e829);
            let _e831 = d2_;
            let _e833 = d2_;
            let _e834 = r2_;
            if ((_e831 <= 0.00000000000000000001f) || (_e833 >= _e834)) {
                continue;
            }
            let _e837 = delta_1;
            let _e838 = d2_;
            toward = (_e837 * inverseSqrt(_e838));
            let _e841 = n_17;
            let _e842 = toward;
            let _e845 = translucent;
            if ((dot(_e841, _e842) <= 0f) && !(_e845)) {
                continue;
            }
            let _e848 = d2_;
            let _e849 = r2_;
            ratio = (_e848 / _e849);
            let _e851 = ratio;
            let _e852 = ratio;
            cutoff = max(0f, (1f - (_e851 * _e852)));
            let _e856 = cutoff;
            let _e857 = cutoff;
            let _e859 = d2_;
            attenuation = ((_e856 * _e857) / max(_e859, 0.0001f));
            let _e863 = intensity_1[3u];
            spot_1 = (_e863 > 0.5f);
            let _e865 = offset_13;
            param_197 = (_e865 + 2i);
            let _e867 = lightTexel_u0028_i1_u003b((&param_197));
            cone = _e867;
            let _e868 = offset_13;
            param_198 = (_e868 + 3i);
            let _e870 = lightTexel_u0028_i1_u003b((&param_198));
            settings_1 = _e870;
            let _e871 = spot_1;
            if _e871 {
                let _e872 = cone;
                let _e874 = toward;
                angle = dot(_e872.xyz, -(_e874));
                let _e877 = angle;
                let _e879 = cone[3u];
                if (_e877 <= _e879) {
                    continue;
                }
                let _e882 = settings_1[0u];
                let _e884 = cone[3u];
                if (_e882 > _e884) {
                    let _e887 = cone[3u];
                    let _e889 = settings_1[0u];
                    let _e890 = angle;
                    let _e892 = attenuation;
                    attenuation = (_e892 * smoothstep(_e887, _e889, _e890));
                }
            }
            let _e895 = settings_1[1u];
            if (_e895 > 0.5f) {
                let _e898 = settings_1[1u];
                let _e901 = d2_;
                param_199 = (i32(_e898) - 1i);
                let _e903 = spot_1;
                param_200 = _e903;
                let _e904 = source;
                param_201 = _e904.xyz;
                let _e906 = toward;
                param_202 = _e906;
                param_203 = sqrt(_e901);
                let _e908 = cone[3u];
                param_204 = _e908;
                let _e909 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204));
                let _e910 = attenuation;
                attenuation = (_e910 * _e909);
            }
            let _e912 = shadedBase;
            param_205 = _e912;
            let _e913 = metallic_4;
            param_206 = _e913;
            let _e914 = roughness_7;
            param_207 = _e914;
            let _e916 = settings_1[3u];
            param_208 = _e916;
            let _e917 = n_17;
            param_209 = _e917;
            let _e918 = v_10;
            param_210 = _e918;
            let _e919 = toward;
            param_211 = _e919;
            let _e920 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211));
            reflected = _e920;
            let _e921 = translucent;
            if _e921 {
                let _e922 = farBase;
                let _e923 = n_17;
                let _e924 = toward;
                let _e930 = reflected;
                reflected = (_e930 + (_e922 * (0.96f * max(-(dot(_e923, _e924)), 0f))));
            }
            let _e932 = reflected;
            let _e933 = intensity_1;
            let _e936 = attenuation;
            let _e939 = direct_1;
            direct_1 = (_e939 + ((_e932 * _e933.xyz) * (_e936 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e941 = k_3;
            k_3 = (_e941 + 1i);
        }
    }
    let _e943 = shadedBase;
    param_212 = _e943;
    let _e944 = metallic_4;
    param_213 = _e944;
    let _e945 = roughness_7;
    param_214 = _e945;
    let _e946 = ao_3;
    param_215 = _e946;
    let _e947 = n_17;
    param_216 = _e947;
    let _e948 = v_10;
    param_217 = _e948;
    let _e949 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218));
    let _e950 = param_218;
    reflection_2 = _e950;
    ambient_1 = _e949;
    let _e951 = translucent;
    if _e951 {
        let _e952 = n_17;
        let _e954 = farBase;
        param_219 = _e954;
        param_220 = 0f;
        param_221 = 1f;
        let _e955 = ao_3;
        param_222 = _e955;
        param_223 = -(_e952);
        let _e956 = v_10;
        param_224 = _e956;
        let _e957 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225));
        let _e958 = param_225;
        mirrored = _e958;
        behind_1 = _e957;
        let _e959 = behind_1;
        let _e960 = mirrored;
        let _e962 = ambient_1;
        ambient_1 = (_e962 + (_e959 - _e960));
    }
    let _e964 = shadedBase;
    param_226 = _e964;
    let _e965 = metallic_4;
    param_227 = _e965;
    let _e966 = ao_3;
    param_228 = _e966;
    let _e967 = n_17;
    param_229 = _e967;
    let _e968 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_226), (&param_227), (&param_228), (&param_229));
    flash_1 = _e968;
    let _e969 = debugView_u0028_();
    view_1 = _e969;
    let _e970 = view_1;
    if (_e970 != 0i) {
        let _e972 = direct_1;
        let _e973 = flash_1;
        let _e977 = unnamed.sun[3u];
        let _e979 = ambient_1;
        let _e980 = reflection_2;
        let _e984 = unnamed.sun[3u];
        let _e986 = reflection_2;
        let _e989 = unnamed.sun[3u];
        let _e991 = view_1;
        param_230 = _e991;
        let _e992 = base_6;
        param_231 = _e992.xyz;
        let _e994 = n_17;
        param_232 = _e994;
        let _e995 = roughness_7;
        param_233 = _e995;
        param_234 = ((_e972 + _e973) * _e977);
        param_235 = ((_e979 - _e980) * _e984);
        param_236 = (_e986 * _e989);
        let _e996 = shadow_1;
        param_237 = _e996;
        let _e997 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235), (&param_236), (&param_237));
        return _e997;
    }
    let _e998 = flash_1;
    let _e999 = ambient_1;
    ambient_1 = (_e999 + _e998);
    let _e1001 = direct_1;
    let _e1002 = ambient_1;
    let _e1004 = emission;
    param_238 = ((_e1001 + _e1002) + _e1004);
    let _e1006 = applyHaze_u0028_vf3_u003b((&param_238));
    let _e1009 = unnamed.sun[3u];
    radiance = (_e1006 * _e1009);
    let _e1011 = transmittedFraction;
    if (_e1011 > 0f) {
        let _e1013 = n_17;
        let _e1014 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e1013, _e1014), 0f, 1f)), 5f)));
        let _e1021 = n_17;
        param_239 = _e1021;
        let _e1022 = v_10;
        param_240 = _e1022;
        let _e1023 = roughness_7;
        param_241 = _e1023;
        let _e1024 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_239), (&param_240), (&param_241));
        let _e1025 = base_6;
        let _e1028 = transmittedFraction;
        let _e1029 = fresnelLoss;
        let _e1033 = radiance;
        radiance = (_e1033 + ((_e1024 * _e1025.xyz) * (_e1028 * (1f - _e1029))));
    }
    let _e1036 = surfaceMode[1u];
    if (_e1036 > 0.5f) {
        let _e1038 = radiance;
        let _e1041 = clamp(_e1038, vec3(0f), vec3(65504f));
        let _e1043 = base_6[3u];
        return vec4<f32>(_e1041.x, _e1041.y, _e1041.z, _e1043);
    }
    let _e1048 = radiance;
    param_242 = _e1048;
    let _e1049 = linearToSrgb_u0028_vf3_u003b((&param_242));
    let _e1051 = base_6[3u];
    return vec4<f32>(_e1049.x, _e1049.y, _e1049.z, _e1051);
}

fn main_1() {
    snowCover = 0f;
    let _e279 = gl_FragCoord_1;
    let _e282 = unnamed.pixelToNdc;
    let _e286 = unnamed.pixelToNdc;
    let _e288 = ((_e279.xy * _e282.xy) + _e286.zw);
    let _e291 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e288.x, _e288.y, 1f, _e291);
    let _e296 = unnamed.drawMaterial;
    let _e297 = _e296.xy;
    let _e299 = unnamed.drawTransmission;
    let _e300 = _e299.yz;
    surfaceMode = vec4<f32>(_e297.x, _e297.y, _e300.x, _e300.y);
    let _e307 = unnamed.drawFactors;
    let _e308 = _e307.xyz;
    let _e311 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e308.x, _e308.y, _e308.z, _e311);
    let _e316 = physicalColor_u0028_();
    pixel = _e316;
    let _e317 = debugView_u0028_();
    if (_e317 == 0i) {
        let _e319 = softEdge_u0028_();
        let _e321 = pixel[3u];
        pixel[3u] = (_e321 * _e319);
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
